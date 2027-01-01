"""Test pack.py. Pass a release or dev nupkg to check its layout against its commit and consume it."""
import importlib.util
import os
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import unittest
from unittest import mock
import xml.etree.ElementTree as ET
from zipfile import ZipFile

REPO = Path(__file__).resolve().parents[2]
spec = importlib.util.spec_from_file_location('pack', REPO / 'tools/packaging/pack.py')
pack = importlib.util.module_from_spec(spec)
spec.loader.exec_module(pack)


class PackTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name).resolve()
        self.repo, self.output = self.root / 'repo', self.root / 'feed'
        self.repo.mkdir()
        self.git('init', '-q')
        for name in pack.INPUTS:
            path = self.repo / name
            if name == 'src' or name.startswith('tools/'):
                path.mkdir(parents=True)
                path /= 'file.cs'
            path.write_text('<Project><VersionPrefix>1.0.0</VersionPrefix></Project>')
        self.git('add', '.')
        self.git('commit', '-qm', 'inputs')

    def git(self, *args):
        return subprocess.check_output(['git', '-C', str(self.repo), '-c', 'user.name=test',
                                        '-c', 'user.email=test@example.invalid', *args], text=True).strip()

    def test_snapshot_reads_only_the_commit(self):
        (self.repo / 'src/file.cs').write_text('edited')
        (self.repo / 'unrelated').touch()
        head, edits = self.root / 'head', self.root / 'edits'
        self.assertEqual(pack.snapshot(self.repo, head, 'HEAD'), self.git('rev-parse', 'HEAD'))
        self.assertNotEqual((head / 'src/file.cs').read_text(), 'edited')
        # The documented way to pack uncommitted edits.
        pack.snapshot(self.repo, edits, self.git('stash', 'create'))
        self.assertEqual((edits / 'src/file.cs').read_text(), 'edited')
        self.assertFalse((edits / 'unrelated').exists())

    def test_symlink_is_rejected(self):
        (self.repo / 'src/link.cs').symlink_to(self.repo / 'LICENSE')
        self.git('add', 'src/link.cs')
        self.git('commit', '-qm', 'link')
        with self.assertRaises(ValueError):
            pack.snapshot(self.repo, self.root / 'snapshot', 'HEAD')

    def test_release_needs_a_clean_tagged_head(self):
        with self.assertRaisesRegex(ValueError, 'tag v1.0.0'):
            pack.check_release(self.repo)
        self.git('tag', 'v1.0.0')
        pack.check_release(self.repo)
        (self.repo / 'new.cs').touch()
        with self.assertRaisesRegex(ValueError, 'clean'):
            pack.check_release(self.repo)

    def test_pack_never_overwrites_or_renames(self):
        def fake(name):
            return lambda command, **kwargs: (Path(command[command.index('-o') + 1]) / name).write_text('package')

        for suffix, name in (('', 'OpenPCR.Host.1.0.0.nupkg'), ('dev.gabc', 'OpenPCR.Host.1.0.0-dev.gabc.nupkg')):
            with self.subTest(name), mock.patch.object(pack.subprocess, 'run', fake(name)):
                self.assertEqual(pack.pack(self.repo, self.output, suffix), self.output / name)
                with self.assertRaises(FileExistsError):
                    pack.pack(self.repo, self.output, suffix)
        with mock.patch.object(pack.subprocess, 'run', fake('OpenPCR.Host.9.9.9.nupkg')), self.assertRaises(FileNotFoundError):
            pack.pack(self.repo, self.root / 'empty')
        self.assertEqual(list((self.root / 'empty').iterdir()), [])


class PackageTests(unittest.TestCase):
    package = None

    def test_package(self):
        if not self.package:
            self.skipTest('Pass the packaged nupkg to run the consumer test')
        with ZipFile(self.package) as package:
            metadata = ET.fromstring(package.read('OpenPCR.Host.nuspec'))
            self.assertEqual(metadata.findtext('.//{*}id'), 'OpenPCR.Host')
            version = metadata.findtext('.//{*}version')
            temp = tempfile.TemporaryDirectory()
            self.addCleanup(temp.cleanup)
            root = Path(temp.name)
            dev = re.search(r'-dev\.g([0-9a-f]{40})$', version)
            commit = pack.snapshot(REPO, root, dev[1] if dev else 'v' + version)
            self.assertEqual(metadata.find('.//{*}repository').get('commit'), None if dev else commit)
            props = ET.parse(root / 'Directory.Build.props')
            prefix = props.findtext('.//VersionPrefix')
            self.assertRegex(version, rf'^{re.escape(prefix)}(-dev\.g[0-9a-f]{{40}})?$')
            self.assertEqual(self.package.name, f'OpenPCR.Host.{version}.nupkg')
            components = ('BattleInputs', 'Checkpoint', 'Engine', 'Growth', 'Host', 'Platform', 'Runtime', 'Support')
            files = {f'OpenPCR.{part}.{extension}' for part in components for extension in ('dll', 'pdb')}
            for folder in ('lib/net10.0/', 'reference/optimized/'):
                self.assertEqual({p.removeprefix(folder) for p in package.namelist() if p.startswith(folder)}, files)
            self.assertIn('buildTransitive/OpenPCR.Host.targets', package.namelist())
            expected = {p.relative_to(root).as_posix() for p in root.rglob('*') if p.is_file()}
            self.assertEqual({p.removeprefix('reference/src/') for p in package.namelist()
                              if p.startswith('reference/src/')}, expected)
            for name in expected:
                self.assertEqual(package.read('reference/src/' + name), (root / name).read_bytes(), name)
        with tempfile.TemporaryDirectory() as temp:
            # Keep restored reference/src files outside the consumer's default **/*.cs glob.
            root = Path(temp) / 'app'
            root.mkdir()
            (root / 'Consumer.csproj').write_text(f'''<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework></PropertyGroup>
  <ItemGroup><PackageReference Include="OpenPCR.Host" Version="[{version}]" /></ItemGroup>
</Project>''')
            (root / 'Program.cs').write_text('''using System;
using System.IO;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

foreach (var directory in new[] { AppContext.BaseDirectory, args[0] })
{
    var assemblies = Directory.GetFiles(directory, "OpenPCR.*.dll");
    if (assemblies.Length != 8) throw new Exception($"Missing OpenPCR assemblies in {directory}");
    foreach (var dll in assemblies)
    {
        using var pe = new PEReader(File.OpenRead(dll));
        if (!pe.TryOpenAssociatedPortablePdb(dll, File.OpenRead, out var pdb, out var path)
            || path != Path.ChangeExtension(dll, ".pdb"))
            throw new Exception($"Missing or mismatched portable PDB for {dll}");
        using (pdb)
            if (pdb.GetMetadataReader().Documents.Count == 0) throw new Exception($"No source documents in {path}");
    }
}
Console.WriteLine(OpenPCR.Host.EngineBuild.Current);
''')
            # An existing same-version package in the dependency cache must not win the restore.
            cache = os.environ.get('NUGET_PACKAGES') or str(Path.home() / '.nuget' / 'packages')
            config = ET.Element('configuration')
            sources = ET.SubElement(config, 'packageSources')
            mapping = ET.SubElement(config, 'packageSourceMapping')
            for key, source, pattern in [('local', self.package.parent, 'OpenPCR.Host'), ('dependencies', cache, '*')]:
                ET.SubElement(sources, 'add', key=key, value=str(source))
                ET.SubElement(ET.SubElement(mapping, 'packageSource', key=key), 'package', pattern=pattern)
            ET.ElementTree(config).write(root / 'NuGet.Config', encoding='utf-8')
            packages = Path(temp) / 'packages'
            subprocess.run(['dotnet', 'restore', '--configfile', 'NuGet.Config', '--packages', str(packages)], cwd=root, check=True)
            optimized = packages / 'openpcr.host' / version / 'reference/optimized'
            run = subprocess.run(['dotnet', 'run', '--no-restore', '-c', 'Release', '--', str(optimized)],
                                 cwd=root, text=True, stdout=subprocess.PIPE)
            self.assertEqual(run.returncode, 0, run.stdout)
            self.assertIn(f"OpenPCR {version} ({props.findtext('.//OpenPcrGameTarget')})", run.stdout.splitlines())


if __name__ == '__main__':
    PackageTests.package = Path(sys.argv.pop(1)).resolve() if len(sys.argv) > 1 and sys.argv[1].endswith('.nupkg') else None
    unittest.main()
