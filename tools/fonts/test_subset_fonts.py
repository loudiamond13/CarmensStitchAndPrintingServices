"""Tests for subset_fonts.py: the stylesheet guards and what --check compares.

Run from the repository root with the pinned tool:

    tools/fonts/.venv/Scripts/python -I -B -m unittest discover -s tools/fonts
"""

import tempfile
import unittest
from pathlib import Path

import subset_fonts

ARCHIVO = subset_fonts.FACES[0]


def face_rule(source):
    return (
        "@font-face {\n"
        "  font-family: 'Archivo Variable';\n"
        "  font-style: normal;\n"
        "  font-display: swap;\n"
        "  font-weight: 100 900;\n"
        f"  src: url(./{source}) format('woff2-variations');\n"
        "  unicode-range: U+0000-00FF;\n"
        "}\n"
    )


class ReadStylesheetTests(unittest.TestCase):
    def setUp(self):
        self.folder = tempfile.TemporaryDirectory()
        self.saved = subset_fonts.NODE_MODULES
        subset_fonts.NODE_MODULES = Path(self.folder.name)
        (subset_fonts.NODE_MODULES / ARCHIVO["package"]).mkdir(parents=True)

    def tearDown(self):
        subset_fonts.NODE_MODULES = self.saved
        self.folder.cleanup()

    def write(self, css):
        (subset_fonts.NODE_MODULES / ARCHIVO["package"] / ARCHIVO["stylesheet"]).write_text(css, encoding="utf-8")

    def assert_clean_failure(self):
        with self.assertRaises(SystemExit) as raised:
            subset_fonts.read_stylesheet(ARCHIVO)
        self.assertTrue(str(raised.exception.code).startswith("subset_fonts: "), raised.exception.code)

    def test_the_three_faces_are_read(self):
        self.write(face_rule("files/archivo-vietnamese-wght-normal.woff2")
                   + face_rule("files/archivo-latin-ext-wght-normal.woff2")
                   + face_rule("files/archivo-latin-wght-normal.woff2"))
        roles = [rule["role"] for rule in subset_fonts.read_stylesheet(ARCHIVO)]
        self.assertEqual(roles, ["vietnamese", "latin-ext", "latin"])

    def test_a_face_without_a_woff2_file_fails_with_a_plain_message(self):
        self.write(face_rule("files/archivo-vietnamese-wght-normal.woff")
                   + face_rule("files/archivo-latin-ext-wght-normal.woff2")
                   + face_rule("files/archivo-latin-wght-normal.woff2"))
        self.assert_clean_failure()

    def test_a_face_without_a_unicode_range_fails_with_a_plain_message(self):
        self.write(face_rule("files/archivo-vietnamese-wght-normal.woff2")
                   + face_rule("files/archivo-latin-ext-wght-normal.woff2")
                   + face_rule("files/archivo-latin-wght-normal.woff2").replace("  unicode-range: U+0000-00FF;\n", ""))
        self.assert_clean_failure()

    def test_a_source_that_leaves_the_files_folder_fails(self):
        self.write(face_rule("files/archivo-vietnamese-wght-normal.woff2")
                   + face_rule("files/archivo-latin-ext-wght-normal.woff2")
                   + face_rule("files/../archivo-latin-wght-normal.woff2"))
        self.assert_clean_failure()


class StaleFilesTests(unittest.TestCase):
    def setUp(self):
        self.folder = tempfile.TemporaryDirectory()
        self.out = Path(self.folder.name)
        (self.out / "a.woff2").write_bytes(b"a")
        (self.out / "OFL.txt").write_bytes(b"license")
        (self.out / "fonts.json").write_bytes(b"{}\n")

    def tearDown(self):
        self.folder.cleanup()

    def test_matching_files_are_not_stale(self):
        files = {"a.woff2": b"a", "OFL.txt": b"license", "fonts.json": b"{}\n"}
        self.assertEqual(subset_fonts.stale_files(files, self.out), [])

    def test_a_stale_manifest_is_listed(self):
        files = {"a.woff2": b"a", "OFL.txt": b"license", "fonts.json": b'{"new": 1}\n'}
        self.assertEqual(subset_fonts.stale_files(files, self.out), ["fonts.json"])

    def test_a_missing_file_and_a_file_the_build_does_not_make_are_listed(self):
        (self.out / "stray.woff2").write_bytes(b"x")
        files = {"a.woff2": b"a", "b.woff2": b"b", "OFL.txt": b"license", "fonts.json": b"{}\n"}
        self.assertEqual(subset_fonts.stale_files(files, self.out), ["b.woff2", "stray.woff2"])


if __name__ == "__main__":
    unittest.main()
