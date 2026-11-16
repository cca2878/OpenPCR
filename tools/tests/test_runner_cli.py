"""Black-box Runner command-line tests without resources: usage, exit codes and error output."""
import json
from pathlib import Path
import subprocess
import tempfile
import unittest

REPO = Path(__file__).resolve().parents[2]
RUNNER = REPO / 'tools/OpenPCR.Runner/bin/Release/net10.0/OpenPCR.Runner.dll'
EXAMPLE = REPO / 'examples/battles/trial.json'


class RunnerCliTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        if not RUNNER.exists():
            raise RuntimeError(f'Build Release first: {RUNNER}')

    def invoke(self, *args):
        return subprocess.run(['dotnet', str(RUNNER), *map(str, args)], capture_output=True, text=True, cwd=REPO)

    def test_help_exits_0_on_stdout(self):
        for args in (('--help',), ('help',), ('run', '--help')):
            with self.subTest(args=args):
                result = self.invoke(*args)
                self.assertEqual(result.returncode, 0, result.stderr)
                self.assertIn('--max-engine-frames', result.stdout)
                self.assertEqual(result.stderr, '')

    def test_invalid_command_lines_exit_2(self):
        for args in ((), ('bogus',), ('worker', 'extra'), ('schema', '--check'), ('run',), ('run', '--resources'),
                     ('run', '--resources', 'r', '--request', EXAMPLE), ('run', '--resources', 'r', '--resources', 'r'),
                     ('run', '--resources', 'r', '--request', EXAMPLE, '--max-engine-frames', 'many'),
                     ('run', '--resources', 'r', '--request', EXAMPLE, '--max-engine-frames', '10', '--quiet', 'true')):
            with self.subTest(args=args):
                result = self.invoke(*args)
                self.assertEqual(result.returncode, 2, result.stdout + result.stderr)
                self.assertEqual(result.stdout, '')
                self.assertIn('OpenPCR.Runner', result.stderr)

    def test_rejections_exit_1_with_one_line(self):
        with tempfile.TemporaryDirectory(prefix='openpcr-runner-public-') as directory:
            root = Path(directory)
            unsupported = root / 'unsupported.json'
            unsupported.write_text(json.dumps({**json.loads(EXAMPLE.read_text()), 'Schema': 'openpcr-battle/v1'}))
            unrestored = root / 'unrestored'
            (unrestored / 'masterdata').mkdir(parents=True)
            (unrestored / 'masterdata' / '202611101034_unhashed.db').write_text('x' * 4096)
            cases = (
                (('--resources', root, '--request', root / 'absent.json'), 'absent.json'),
                (('--resources', root, '--request', unsupported), 'openpcr-battle/v1'),
                (('--resources', root / 'absent', '--request', EXAMPLE), '202611101034_unhashed.db'),
                (('--resources', unrestored, '--request', EXAMPLE), 'not a plain SQLite database'),
            )
            for args, expected in cases:
                with self.subTest(expected=expected):
                    result = self.invoke('run', *args, '--max-engine-frames', '10')
                    self.assertEqual(result.returncode, 1, result.stdout + result.stderr)
                    self.assertEqual(result.stdout, '')
                    self.assertIn(expected, result.stderr)
                    self.assertEqual(len(result.stderr.strip().splitlines()), 1, result.stderr)


if __name__ == '__main__':
    unittest.main()
