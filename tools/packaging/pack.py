"""Pack a local WIP snapshot or an exact Git commit (--dev REV) in isolation."""
import argparse
from datetime import datetime, timezone
import io
from pathlib import Path
import shutil
import subprocess
import sys
import tarfile
import tempfile
from xml.etree import ElementTree
from zipfile import BadZipFile, ZipFile

INPUTS = ('src', 'tools/OpenPCR.Transcription', 'tools/packaging', 'Directory.Build.props',
          'Directory.Build.targets', 'Directory.Packages.props', 'global.json', 'LICENSE', 'NOTICE.md')
PROJECT = 'tools/packaging/OpenPCR.Host.Package.csproj'


def snapshot(repo, dest, revision=None):
    """Copy only build inputs. Keep uncommitted edits when no revision is given."""
    def git(*args):
        return subprocess.check_output(['git', '-C', str(repo), *args])

    if revision is not None:
        commit = git('rev-parse', '--verify', '--end-of-options', revision + '^{commit}').decode().strip()
        data = git('archive', '--format=tar', commit, '--', *INPUTS)
        with tarfile.open(fileobj=io.BytesIO(data)) as archive:
            for member in archive:
                if not (member.isfile() or member.isdir()):
                    raise ValueError('Not a regular file or directory: ' + member.name)
                archive.extract(member, dest, filter='data')
        return commit

    names = git('ls-files', '-z', '--cached', '--others', '--exclude-standard', '--', *INPUTS)
    for name in filter(None, names.decode().split('\0')):
        source = repo / name
        if source.is_symlink() or source.resolve() != source:
            raise ValueError('Symbolic links are not packing inputs: ' + name)
        if source.exists():
            (dest / name).parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(source, dest / name)


def pack(root, output, commit=None):
    suffix = ('dev.g' + commit if commit is not None else
              'wip.' + datetime.now(timezone.utc).strftime('%Y%m%d%H%M%S%f')[:-3])
    output.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=output) as stage:
        subprocess.run(['dotnet', 'pack', PROJECT, '-c', 'Release', '-o', stage, '--version-suffix', suffix,
                        '-p:OpenPcrAuditMode=Public', '--disable-build-servers'], cwd=root, check=True, stdout=sys.stderr)
        built, = Path(stage).glob('*.nupkg')
        with ZipFile(built) as package:
            metadata = ElementTree.fromstring(package.read('OpenPCR.Host.nuspec'))
            version = metadata.findtext('.//{*}version', '')
            if (metadata.findtext('.//{*}id') != 'OpenPCR.Host' or not version.endswith('-' + suffix)
                    or built.name != f'OpenPCR.Host.{version}.nupkg' or package.testzip() is not None):
                raise ValueError(f'Invalid local package: {built.name}')
        # Publish only the completed archive, and never replace a package on a timestamp collision.
        target = output / built.name
        target.hardlink_to(built)
        return target


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    source = parser.add_mutually_exclusive_group()
    source.add_argument('revision', nargs='?', help='Git revision for WIP (default: current working tree)')
    source.add_argument('--dev', metavar='REV', help='pack this exact Git commit as <version>-dev.g<full SHA>')
    parser.add_argument('--repo', type=Path, default=Path(__file__).resolve().parents[2])
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    with tempfile.TemporaryDirectory(prefix='openpcr-pack-') as temporary:
        root = Path(temporary)
        revision = args.dev if args.dev is not None else args.revision
        commit = snapshot(args.repo.resolve(), root, revision)
        print(pack(root, args.output.resolve(), commit if args.dev is not None else None))


if __name__ == '__main__':
    try:
        main()
    except (OSError, ValueError, KeyError, BadZipFile, ElementTree.ParseError, subprocess.CalledProcessError) as error:
        sys.exit(str(error))
