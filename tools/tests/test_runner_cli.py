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

    def test_version_matches_sessionless_worker(self):
        cli = self.invoke('--version')
        self.assertEqual(cli.returncode, 0, cli.stderr)
        worker = subprocess.run(['dotnet', str(RUNNER), 'worker'], input='{"id":1,"command":"version"}\n',
                                capture_output=True, text=True, cwd=REPO, check=True)
        response = json.loads(worker.stdout)
        self.assertTrue(response['ok'], response)
        build = response['result']
        self.assertEqual(cli.stdout.strip(), f"OpenPCR {build['version']} ({build['gameTarget']})")

    def test_invalid_command_lines_exit_2(self):
        for args in ((), ('bogus',), ('--version', 'extra'), ('worker', 'extra'), ('schema', '--check'), ('run',), ('run', '--resources'),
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
            unrestored.mkdir(parents=True)
            (unrestored / 'masterdata_202612302145.db').write_text('x' * 4096)
            cases = (
                (('--resources', root, '--request', root / 'absent.json'), 'absent.json'),
                (('--resources', root, '--request', unsupported), 'openpcr-battle/v1'),
                (('--resources', root / 'absent', '--request', EXAMPLE), 'masterdata_202612302145.db'),
                (('--resources', unrestored, '--request', EXAMPLE), 'not a plain SQLite database'),
            )
            for args, expected in cases:
                with self.subTest(expected=expected):
                    result = self.invoke('run', *args, '--max-engine-frames', '10')
                    self.assertEqual(result.returncode, 1, result.stdout + result.stderr)
                    self.assertEqual(result.stdout, '')
                    self.assertIn(expected, result.stderr)
                    self.assertEqual(len(result.stderr.strip().splitlines()), 1, result.stderr)

    def test_validate_and_import_command_lines_exit_2(self):
        for args in (('validate',), ('validate', '--request', EXAMPLE), ('validate', '--resources', 'r', '--request', EXAMPLE, '--extra', '1'),
                     ('resolve',), ('resolve', '--resources', 'r'), ('resolve', '--resources', 'r', '--request', EXAMPLE, '--quiet', '1'),
                     ('import',), ('import', 'bogus', '--load', 'x'), ('import', 'account', '--load', 'x'),
                     ('import', 'seeds', '--battle-start', 'a', '--boss-battle-start', 'b'), ('import', 'arena', '--search', 'x', '--viewer-id', 'many')):
            with self.subTest(args=args):
                result = self.invoke(*args)
                self.assertEqual(result.returncode, 2, result.stdout + result.stderr)
                self.assertEqual(result.stdout, '')
                self.assertIn('OpenPCR.Runner', result.stderr)

    def test_import_rejects_responses_exit_1(self):
        with tempfile.TemporaryDirectory(prefix='openpcr-runner-import-') as directory:
            root = Path(directory)
            error = root / 'error.json'
            error.write_text(json.dumps({'data_headers': {'servertime': 1}, 'data': {'server_error': {'status': 3}}}))
            bare = root / 'bare.json'
            bare.write_text(json.dumps({'user_info': {'team_level': 1}, 'unit_list': [], 'read_story_ids': [], 'unit_role_list': [],
                                        'ini_setting': {'battle_log_type': {}, 'log_barrier': {'coefficient': 1, 'threshold': 1}}, 'errm': 0}))
            home = root / 'home.json'
            home.write_text(json.dumps({'data': {'quest_list': []}, 'data_headers': {'servertime': 1}}))
            cases = (
                (('account', '--load', root / 'absent.json', '--home', home), 'absent.json'),
                (('account', '--load', error, '--home', home), 'server answered with an error'),
                (('seeds', '--battle-start', home), 'seed'),
            )
            for args, expected in cases:
                with self.subTest(expected=expected):
                    result = self.invoke('import', *args)
                    self.assertEqual(result.returncode, 1, result.stdout + result.stderr)
                    self.assertEqual(result.stdout, '')
                    self.assertIn(expected, result.stderr)
            plain = self.invoke('import', 'account', '--load', bare, '--home', home)
            self.assertEqual(plain.returncode, 0, plain.stderr)
            self.assertIsNone(json.loads(plain.stdout).get('ServerTime'))
            explicit = self.invoke('import', 'account', '--load', bare, '--home', home, '--server-time', '5')
            self.assertEqual(explicit.returncode, 0, explicit.stderr)
            self.assertEqual(json.loads(explicit.stdout)['ServerTime'], 5)
            bare.write_text(json.dumps({**json.loads(bare.read_text()), 'crcb': 5}))
            missing = self.invoke('import', 'account', '--load', bare, '--home', home)
            self.assertEqual(missing.returncode, 1, missing.stderr)
            self.assertEqual(missing.stdout, '')
            self.assertIn('crcb', missing.stderr)
            for current, enabled in ((4, False), (5, True)):
                account = self.invoke('import', 'account', '--load', bare, '--home', home, '--server-time', str(current))
                self.assertEqual(account.returncode, 0, account.stderr)
                releases = json.loads(account.stdout)['Player']['Releases']
                self.assertIs(releases.get('ConnectRankForClanBattle', False), enabled)

    def test_resolve_rejects_requests_exit_1(self):
        with tempfile.TemporaryDirectory(prefix='openpcr-runner-resolve-') as directory:
            root = Path(directory)
            unsupported = root / 'unsupported.json'
            unsupported.write_text(json.dumps({**json.loads(EXAMPLE.read_text()), 'Schema': 'openpcr-battle/v1'}))
            # Reading a v3 request always opens its resource version first.
            cases = (((root / 'absent.json'), 'absent.json'), (unsupported, 'openpcr-battle/v1'), (EXAMPLE, 'masterdata_202612302145.db'))
            for request, expected in cases:
                with self.subTest(expected=expected):
                    result = self.invoke('resolve', '--resources', root, '--request', request)
                    self.assertEqual(result.returncode, 1, result.stdout + result.stderr)
                    self.assertEqual(result.stdout, '')
                    self.assertIn(expected, result.stderr)

    def test_upgrade_writes_the_example_from_its_v2_request(self):
        result = self.invoke('upgrade', REPO / 'tests/data/v2/trial.json')
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertEqual(result.stdout, EXAMPLE.read_text())
        rewritten = self.invoke('upgrade', EXAMPLE)
        self.assertEqual(rewritten.returncode, 1, rewritten.stdout + rewritten.stderr)
        self.assertEqual(rewritten.stdout, '')
        self.assertIn('resolve', rewritten.stderr)


if __name__ == '__main__':
    unittest.main()
