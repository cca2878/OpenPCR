"""Test local snapshots. Pass a release, dev or WIP nupkg to check its layout and consume it."""
from datetime import datetime, timezone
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


class SnapshotTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name).resolve()
        self.repo = self.root / 'repo'
        self.repo.mkdir()
        self.git('init', '-q')
        for name in pack.INPUTS:
            path = self.repo / name
            if name == 'src' or name.startswith('tools/'):
                path.mkdir(parents=True)
                path /= 'file.cs'
            path.write_text('committed')
        (self.repo / '.gitignore').write_text('bin/\n')
        self.git('add', '--', *pack.INPUTS, '.gitignore')
        self.git('commit', '-qm', 'inputs')

    def git(self, *args):
        return subprocess.check_output(['git', '-C', str(self.repo), '-c', 'user.name=test',
                                        '-c', 'user.email=test@example.invalid', *args], text=True).strip()

    def test_local_and_committed_sources(self):
        (self.repo / 'src/file.cs').write_text('edited')
        (self.repo / 'src/new.cs').touch()
        (self.repo / 'src/bin').mkdir()
        (self.repo / 'src/bin/old.dll').touch()
        (self.repo / 'unrelated').touch()
        (self.repo / 'tools/packaging/file.cs').unlink()
        before = self.git('status', '--porcelain')
        work, saved = self.root / 'work', self.root / 'saved'
        self.assertIsNone(pack.snapshot(self.repo, work))
        self.assertEqual(pack.snapshot(self.repo, saved, 'HEAD'), self.git('rev-parse', 'HEAD'))
        self.assertEqual((work / 'src/file.cs').read_text(), 'edited')
        self.assertTrue((work / 'src/new.cs').exists())
        self.assertFalse((work / 'tools/packaging/file.cs').exists())
        self.assertEqual((saved / 'src/file.cs').read_text(), 'committed')
        self.assertFalse((saved / 'src/new.cs').exists())
        self.assertFalse((work / 'src/bin').exists())
        self.assertFalse((work / 'unrelated').exists())
        self.assertEqual(before, self.git('status', '--porcelain'))

    def test_symlink_is_rejected_in_both_sources(self):
        (self.repo / 'src/link.cs').symlink_to(self.repo / 'LICENSE')
        self.git('add', '--', 'src/link.cs')
        self.git('commit', '-qm', 'link')
        for revision in (None, 'HEAD'):
            with self.subTest(revision=revision), self.assertRaises(ValueError):
                pack.snapshot(self.repo, self.root / 'snapshot', revision)

    @staticmethod
    def fake_pack(command, *, version=None, **kwargs):
        stage = Path(command[command.index('-o') + 1])
        version = version or '1.0.0-' + command[command.index('--version-suffix') + 1]
        with ZipFile(stage / f'OpenPCR.Host.{version}.nupkg', 'w') as package:
            package.writestr('OpenPCR.Host.nuspec',
                             f'<package><metadata><id>OpenPCR.Host</id><version>{version}</version></metadata></package>')

    def test_explicit_packs_use_utc_milliseconds_and_never_overwrite(self):
        output = self.root / 'feed'
        first = datetime(2026, 12, 14, 1, 2, 3, 456789, tzinfo=timezone.utc)
        with mock.patch.object(pack, 'datetime') as clock, mock.patch.object(pack.subprocess, 'run', self.fake_pack):
            clock.now.side_effect = [first, first.replace(microsecond=457000), first]
            a = pack.pack(self.repo, output)
            b = pack.pack(self.repo, output)
            self.assertEqual(a.name, 'OpenPCR.Host.1.0.0-wip.20261214010203456.nupkg')
            self.assertEqual(b.name, 'OpenPCR.Host.1.0.0-wip.20261214010203457.nupkg')
            original = a.stat().st_ino
            with self.assertRaises(FileExistsError):
                pack.pack(self.repo, output)
            self.assertEqual(a.stat().st_ino, original)
            self.assertEqual(set(output.iterdir()), {a, b})
            clock.now.assert_called_with(timezone.utc)

    def test_unexpected_version_never_enters_feed(self):
        output = self.root / 'feed'
        with mock.patch.object(pack.subprocess, 'run', lambda *a, **kw: self.fake_pack(*a, version='1.0.0', **kw)):
            with self.assertRaisesRegex(ValueError, 'Invalid local package'):
                pack.pack(self.repo, output)
        self.assertEqual(list(output.iterdir()), [])

    def test_dev_uses_the_resolved_commit_and_cannot_overwrite_it(self):
        output = self.root / 'feed'
        saved = self.root / 'saved'
        (self.repo / 'src/file.cs').write_text('dirty')
        commit = pack.snapshot(self.repo, saved, 'HEAD')
        self.assertEqual((saved / 'src/file.cs').read_text(), 'committed')
        with mock.patch.object(pack.subprocess, 'run', self.fake_pack):
            package = pack.pack(saved, output, commit)
            with self.assertRaises(FileExistsError):
                pack.pack(saved, output, commit)
        self.assertEqual(package.name, f'OpenPCR.Host.1.0.0-dev.g{self.git("rev-parse", "HEAD")}.nupkg')


class PackageTests(unittest.TestCase):
    package = None

    def test_package(self):
        if not self.package:
            self.skipTest('Pass the packaged nupkg to run the consumer test')
        root = REPO
        with ZipFile(self.package) as package:
            metadata = ET.fromstring(package.read('OpenPCR.Host.nuspec'))
            self.assertEqual(metadata.findtext('.//{*}id'), 'OpenPCR.Host')
            version = metadata.findtext('.//{*}version')
            dev = re.search(r'-dev\.g([0-9a-f]{40})$', version)
            if dev:
                temp = tempfile.TemporaryDirectory()
                self.addCleanup(temp.cleanup)
                root = Path(temp.name)
                self.assertEqual(pack.snapshot(REPO, root, dev[1]), dev[1])
            props = ET.parse(root / 'Directory.Build.props')
            prefix = props.findtext('.//VersionPrefix')
            self.assertRegex(version, rf'^{re.escape(prefix)}(-wip\.[0-9]{{17}}|-dev\.g[0-9a-f]{{40}})?$')
            self.assertEqual(self.package.name, f'OpenPCR.Host.{version}.nupkg')
            components = ('BattleInputs', 'Checkpoint', 'Engine', 'Growth', 'Host', 'Platform', 'Runtime', 'Support')
            files = {f'OpenPCR.{part}.{extension}' for part in components for extension in ('dll', 'pdb')}
            for folder in ('lib/net10.0/', 'reference/optimized/'):
                self.assertEqual({p.removeprefix(folder) for p in package.namelist() if p.startswith(folder)}, files)
            self.assertIn('buildTransitive/OpenPCR.Host.targets', package.namelist())
            # An exported source directory has no Git index.
            expected = set()
            for name in pack.INPUTS:
                path = root / name
                if path.is_dir():
                    expected.update(p.relative_to(root).as_posix() for p in path.rglob('*')
                                    if p.is_file() and not {'bin', 'obj', '__pycache__'}.intersection(p.relative_to(root).parts))
                else:
                    expected.add(name)
            self.assertEqual({p.removeprefix('reference/src/') for p in package.namelist()
                              if p.startswith('reference/src/')}, expected)
            for name in expected:
                source = root / name
                self.assertEqual(source.resolve(), source)
                self.assertEqual(package.read('reference/src/' + name), source.read_bytes(), name)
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
