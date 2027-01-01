"""Pack a Git commit: --release packs the tagged HEAD, --dev REV packs REV as <version>-dev.g<full SHA>."""
import argparse
import io
from pathlib import Path
import subprocess
import sys
import tarfile
import tempfile
from xml.etree import ElementTree

INPUTS = ('src', 'tools/OpenPCR.Transcription', 'tools/packaging', 'Directory.Build.props',
          'Directory.Build.targets', 'Directory.Packages.props', 'global.json', 'LICENSE', 'NOTICE.md', 'README.md')
PROJECT = 'tools/packaging/OpenPCR.Host.Package.csproj'


def git(repo, *args):
    return subprocess.check_output(['git', '-C', str(repo), *args])


def declared_version(root):
    return ElementTree.parse(root / 'Directory.Build.props').findtext('.//VersionPrefix')


def snapshot(repo, dest, revision):
    """Extract the build inputs of a commit and return its full SHA."""
    commit = git(repo, 'rev-parse', '--verify', '--end-of-options', revision + '^{commit}').decode().strip()
    data = git(repo, 'archive', '--format=tar', commit, '--', *INPUTS)
    with tarfile.open(fileobj=io.BytesIO(data)) as archive:
        for member in archive:
            if not (member.isfile() or member.isdir()):
                raise ValueError('Not a regular file or directory: ' + member.name)
            archive.extract(member, dest, filter='data')
    return commit


def check_release(repo):
    tag = 'v' + declared_version(repo)
    if git(repo, 'status', '--porcelain').strip():
        raise ValueError('A release needs a clean working tree')
    if tag not in git(repo, 'tag', '--points-at', 'HEAD').decode().split():
        raise ValueError('A release needs the tag ' + tag + ' on HEAD')


def pack(root, output, suffix='', commit=''):
    version = declared_version(root) + ('-' + suffix if suffix else '')
    output.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=output) as stage:
        subprocess.run(['dotnet', 'pack', PROJECT, '-c', 'Release', '-o', stage, '-p:VersionSuffix=' + suffix,
                        '-p:RepositoryCommit=' + commit, '-p:OpenPcrAuditMode=Public', '--disable-build-servers'],
                       cwd=root, check=True, stdout=sys.stderr)
        # A hard link publishes only the finished archive and fails if the package already exists.
        target = output / f'OpenPCR.Host.{version}.nupkg'
        target.hardlink_to(Path(stage) / target.name)
        return target


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    source = parser.add_mutually_exclusive_group(required=True)
    source.add_argument('--release', action='store_true', help='pack HEAD, which must be clean and tagged v<version>')
    source.add_argument('--dev', metavar='REV', help='pack this exact Git commit')
    parser.add_argument('--repo', type=Path, default=Path(__file__).resolve().parents[2])
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    repo = args.repo.resolve()
    if args.release:
        check_release(repo)
    with tempfile.TemporaryDirectory(prefix='openpcr-pack-') as temporary:
        root = Path(temporary)
        commit = snapshot(repo, root, 'HEAD' if args.release else args.dev)
        output = args.output.resolve()
        # The version of a dev package already names its commit, which may not exist in the public repository.
        print(pack(root, output, commit=commit) if args.release else pack(root, output, 'dev.g' + commit))


if __name__ == '__main__':
    try:
        main()
    except (OSError, ValueError, ElementTree.ParseError, tarfile.TarError, subprocess.CalledProcessError) as error:
        sys.exit(str(error))
