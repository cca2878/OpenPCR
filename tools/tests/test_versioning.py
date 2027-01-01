"""Consistency of the declared version, the game target mapping in docs/versioning.md and the README."""
import re
import subprocess
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET

REPO = Path(__file__).resolve().parents[2]
ROW = re.compile(r'^\| (\d+) \| ([a-z]+)/(\d+(?:\.\d+)*) \|$')


def declared() -> tuple[str, str]:
    values = {element.tag: element.text or '' for element in ET.parse(REPO / 'Directory.Build.props').getroot().iter()}
    version, target = values.get('VersionPrefix', ''), values.get('OpenPcrGameTarget', '')
    if not version or not target:
        raise AssertionError('Directory.Build.props declares no VersionPrefix or OpenPcrGameTarget')
    return version, target


def mapping(text):
    """Rows of the table under '## 游戏目标' as (major, target) pairs."""
    section = text.split('## 游戏目标', 1)[1].split('\n## ', 1)[0]
    rows = []
    for line in section.splitlines():
        match = ROW.match(line.strip())
        if match:
            rows.append((int(match.group(1)), match.group(2) + '/' + match.group(3)))
    return rows


def game_version(target):
    return tuple(int(part) for part in target.split('/', 1)[1].split('.'))


class VersioningTests(unittest.TestCase):
    def test_declaration_matches_mapping_and_readme(self):
        version, target = declared()
        self.assertRegex(version, r'^[1-9]\d*\.\d+\.\d+$')
        rows = dict(mapping((REPO / 'docs/versioning.md').read_text(encoding='utf-8')))
        self.assertEqual(rows.get(int(version.split('.')[0])), target)
        self.assertIn('当前行为参考为 `' + target + '`。', (REPO / 'README.md').read_text(encoding='utf-8'))

    def test_mapping_is_contiguous_and_ascending(self):
        rows = mapping((REPO / 'docs/versioning.md').read_text(encoding='utf-8'))
        self.assertTrue(rows)
        self.assertEqual([major for major, _ in rows], list(range(1, len(rows) + 1)))
        versions = [game_version(target) for _, target in rows]
        self.assertEqual(versions, sorted(set(versions)))

    def test_mapping_only_appends_since_last_release(self):
        try:
            tags = subprocess.run(['git', 'tag', '--merged', 'HEAD', '--list', 'v*', '--sort=-v:refname'],
                                  cwd=REPO, capture_output=True, text=True, check=True).stdout.split()
        except (OSError, subprocess.CalledProcessError):
            self.skipTest('Not a Git checkout')
        # At a release tag, compare against the preceding release too. HEAD alone would compare the table with itself.
        releases = [tag for tag in tags if re.fullmatch(r'v[0-9]+\.[0-9]+\.[0-9]+', tag)]
        if not releases:
            self.skipTest('No release tag yet')
        current = mapping((REPO / 'docs/versioning.md').read_text(encoding='utf-8'))
        for tag in releases[:2]:
            released = subprocess.check_output(['git', 'show', f'refs/tags/{tag}:docs/versioning.md'], cwd=REPO, text=True)
            before = mapping(released)
            self.assertEqual(current[:len(before)], before, tag)

    def test_mapping_parser_rejects_malformed_rows(self):
        text = '## 游戏目标\n\n| 1 | cn/11.7.2 |\n| x | cn/11.8.0 |\n| 2 | 11.8.0 |\n\n## 其它\n| 3 | cn/12.0.0 |\n'
        self.assertEqual(mapping(text), [(1, 'cn/11.7.2')])


if __name__ == '__main__':
    unittest.main()
