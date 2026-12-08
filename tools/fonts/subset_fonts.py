"""Cut the @fontsource brand fonts down for the site (R-33, 14 D-81, D-120).

Run by hand from the repository root with the pinned tool (tools/fonts/requirements.txt):

    tools/fonts/.venv/Scripts/python -I tools/fonts/subset_fonts.py          write the files
    tools/fonts/.venv/Scripts/python -I tools/fonts/subset_fonts.py --check  rebuild in memory and compare

For each face the app uses, the latin file keeps the whole @fontsource latin range and drops the glyphs nothing can
reach. Archivo's peso sign moves out of its latin-ext file into a small file of its own, so a price no longer pulls
the whole latin-ext file. The latin-ext and vietnamese files stay the unchanged @fontsource files (base.css points
at them), without the peso sign. Before anything is written, every kept glyph is compared with its source: the same
outline, advance width and hinting at several weights. The output goes to web/src/assets/fonts with OFL.txt and the
fonts.json manifest that web/scripts/fonts-subset.test.ts checks.
"""

import hashlib
import io
import json
import re
import sys
from pathlib import Path

from fontTools import subset, version as fonttools_version
from fontTools.pens.recordingPen import DecomposingRecordingPen
from fontTools.ttLib import TTFont

import brotli

ROOT = Path(__file__).resolve().parents[2]
NODE_MODULES = ROOT / "web" / "node_modules"
OUT = ROOT / "web" / "src" / "assets" / "fonts"
PESO = 0x20B1
VARIABLE_WEIGHTS = (100, 300, 400, 600, 700, 800, 900)

FACES = [
    {"family": "Archivo Variable", "style": "normal", "weight": "100 900", "format": "woff2-variations",
     "package": "@fontsource-variable/archivo", "stylesheet": "index.css", "prefix": "archivo", "variant": "wght-normal"},
    {"family": "Barlow Condensed", "style": "normal", "weight": "600", "format": "woff2",
     "package": "@fontsource/barlow-condensed", "stylesheet": "600.css", "prefix": "barlow-condensed", "variant": "600-normal"},
    {"family": "Barlow Condensed", "style": "normal", "weight": "700", "format": "woff2",
     "package": "@fontsource/barlow-condensed", "stylesheet": "700.css", "prefix": "barlow-condensed", "variant": "700-normal"},
    {"family": "Barlow Condensed", "style": "normal", "weight": "800", "format": "woff2",
     "package": "@fontsource/barlow-condensed", "stylesheet": "800.css", "prefix": "barlow-condensed", "variant": "800-normal"},
    {"family": "Barlow Condensed", "style": "italic", "weight": "800", "format": "woff2",
     "package": "@fontsource/barlow-condensed", "stylesheet": "800-italic.css", "prefix": "barlow-condensed", "variant": "800-italic"},
]

FONT_FACE = re.compile(r"@font-face\s*\{([^}]*)\}")
# A face source is one file directly in the package's files folder, so the path cannot leave it.
FACE_SOURCE = re.compile(r"url\(\./(files/[a-z0-9-]+\.woff2)\)")


def fail(message):
    raise SystemExit(f"subset_fonts: {message}")


def sha256(data):
    return hashlib.sha256(data).hexdigest()


def code_points(css_range):
    points = set()
    for part in css_range.split(","):
        start, _, end = part.strip().upper().removeprefix("U+").partition("-")
        points.update(range(int(start, 16), int(end or start, 16) + 1))
    return points


def without_peso(css_range):
    """The range list with U+20B1 cut out of whichever item holds it; every other item is kept as written."""
    kept = []
    for part in (item.strip() for item in css_range.split(",")):
        start, _, end = part.upper().removeprefix("U+").partition("-")
        low, high = int(start, 16), int(end or start, 16)
        if not low <= PESO <= high:
            kept.append(part)
            continue
        if low < PESO:
            kept.append(f"U+{low:04X}" if low == PESO - 1 else f"U+{low:04X}-{PESO - 1:04X}")
        if high > PESO:
            kept.append(f"U+{high:04X}" if high == PESO + 1 else f"U+{PESO + 1:04X}-{high:04X}")
    return ",".join(kept)


def read_stylesheet(face):
    """The @font-face rules of an @fontsource stylesheet, in their order, checked against the face."""
    css = (NODE_MODULES / face["package"] / face["stylesheet"]).read_text(encoding="utf-8")
    rules = []
    for body in FONT_FACE.findall(css):
        props = dict(
            (key.strip(), value.strip())
            for key, _, value in (item.partition(":") for item in body.split(";"))
            if key.strip()
        )
        source_match = FACE_SOURCE.search(props.get("src", ""))
        if source_match is None:
            fail(f"{face['stylesheet']}: a face src is not url(./files/<name>.woff2): {props.get('src')}")
        if "unicode-range" not in props:
            fail(f"{face['stylesheet']}: a face has no unicode-range")
        source = source_match.group(1)
        role = Path(source).name.removeprefix(face["prefix"] + "-").removesuffix("-" + face["variant"] + ".woff2")
        expected = {"font-family": f"'{face['family']}'", "font-style": face["style"],
                    "font-weight": face["weight"], "font-display": "swap"}
        for key, value in expected.items():
            if props.get(key) != value:
                fail(f"{face['stylesheet']}: {key} is {props.get(key)}, expected {value}")
        if role not in ("latin", "latin-ext", "vietnamese"):
            fail(f"{face['stylesheet']}: unexpected subset file {source}")
        rules.append({"role": role, "source": source, "range": props["unicode-range"]})
    if [rule["role"] for rule in rules] != ["vietnamese", "latin-ext", "latin"]:
        fail(f"{face['stylesheet']}: expected the vietnamese, latin-ext and latin faces in that order")
    return rules


def load(data):
    return TTFont(io.BytesIO(data), recalcTimestamp=False)


def cut(source_bytes, unicodes):
    """A woff2 subset that keeps every layout feature, the hinting, the name records and the .notdef outline."""
    options = subset.Options()
    options.flavor = "woff2"
    options.layout_features = ["*"]
    options.name_IDs = ["*"]
    options.name_languages = ["*"]
    options.name_legacy = True
    options.hinting = True
    options.notdef_outline = True
    options.legacy_kern = True
    options.drop_tables = []
    font = load(source_bytes)
    subsetter = subset.Subsetter(options)
    subsetter.populate(unicodes=unicodes)
    subsetter.subset(font)
    buffer = io.BytesIO()
    font.flavor = "woff2"
    font.save(buffer)
    return buffer.getvalue()


def glyph_program(font, name):
    glyph = font["glyf"][name]
    program = getattr(glyph, "program", None)
    return program.getBytecode() if program is not None else b""


def check_glyphs(label, source_bytes, subset_bytes, unicodes, compare_features):
    """Fails unless every source glyph in the range is kept with the same outline, width and hinting."""
    source, cut_font = load(source_bytes), load(subset_bytes)
    source_cmap, cut_cmap = source.getBestCmap(), cut_font.getBestCmap()
    wanted = {point for point in source_cmap if point in unicodes}
    if set(cut_cmap) != wanted:
        fail(f"{label}: characters differ from the source ({sorted(set(cut_cmap) ^ wanted)[:10]})")
    locations = [{"wght": weight} for weight in VARIABLE_WEIGHTS] if "fvar" in source else [None]
    for location in locations:
        source_glyphs = source.getGlyphSet(location=location)
        cut_glyphs = cut_font.getGlyphSet(location=location)
        for point in sorted(wanted):
            before, after = source_glyphs[source_cmap[point]], cut_glyphs[cut_cmap[point]]
            pen_before, pen_after = DecomposingRecordingPen(source_glyphs), DecomposingRecordingPen(cut_glyphs)
            before.draw(pen_before)
            after.draw(pen_after)
            if before.width != after.width or pen_before.value != pen_after.value:
                fail(f"{label}: U+{point:04X} changed at {location}")
    for point in wanted:
        if glyph_program(source, source_cmap[point]) != glyph_program(cut_font, cut_cmap[point]):
            fail(f"{label}: U+{point:04X} lost its hinting")
    for tag in ("fpgm", "prep", "cvt ", "gasp", "OS/2", "hhea"):
        if (tag in source) != (tag in cut_font):
            fail(f"{label}: table {tag!r} was added or dropped")
    for tag in ("fpgm", "prep", "cvt "):
        if tag in source and source[tag].compile(source) != cut_font[tag].compile(cut_font):
            fail(f"{label}: table {tag!r} changed")
    metrics = lambda font: (font["head"].unitsPerEm, font["hhea"].ascent, font["hhea"].descent, font["hhea"].lineGap,
                            font["OS/2"].sTypoAscender, font["OS/2"].sTypoDescender, font["OS/2"].sTypoLineGap,
                            font["OS/2"].usWinAscent, font["OS/2"].usWinDescent, font["OS/2"].fsSelection)
    if metrics(source) != metrics(cut_font):
        fail(f"{label}: vertical metrics changed")
    if compare_features:
        tags = lambda font: sorted({record.FeatureTag for table in ("GSUB", "GPOS") if table in font
                                    for record in font[table].table.FeatureList.FeatureRecord})
        if tags(source) != tags(cut_font):
            fail(f"{label}: layout features changed ({tags(source)} -> {tags(cut_font)})")


def build():
    """Every output file (name to bytes) and the manifest, built in memory."""
    files, faces, licenses = {}, [], {}
    for face in FACES:
        package_dir = NODE_MODULES / face["package"]
        version = json.loads((package_dir / "package.json").read_text(encoding="utf-8"))["version"]
        licenses[face["package"]] = (version, (package_dir / "LICENSE").read_text(encoding="utf-8"))
        entries = []
        for rule in read_stylesheet(face):
            source_bytes = (package_dir / rule["source"]).read_bytes()
            source_info = {"source": rule["source"], "sourceSha256": sha256(source_bytes),
                           "sourceBytes": len(source_bytes)}
            label = f"{face['family']} {face['style']} {face['weight']} {rule['role']}"
            if rule["role"] == "latin":
                unicodes = code_points(rule["range"])
                data = cut(source_bytes, unicodes)
                check_glyphs(label, source_bytes, data, unicodes, compare_features=True)
                name = Path(rule["source"]).name
                files[name] = data
                entries.append({"role": "latin", "kind": "subset", "file": name, **source_info,
                                "unicodeRange": rule["range"], "sha256": sha256(data), "bytes": len(data)})
                continue
            entries.append({"role": rule["role"], "kind": "source", **source_info,
                            "unicodeRange": without_peso(rule["range"])})
            if rule["role"] == "latin-ext" and PESO in load(source_bytes).getBestCmap():
                data = cut(source_bytes, {PESO})
                check_glyphs(f"{label} peso", source_bytes, data, {PESO}, compare_features=False)
                name = f"{face['prefix']}-peso-{face['variant']}.woff2"
                files[name] = data
                entries.append({"role": "peso", "kind": "subset", "file": name, **source_info,
                                "unicodeRange": "U+20B1", "sha256": sha256(data), "bytes": len(data)})
        faces.append({"family": face["family"], "style": face["style"], "weight": face["weight"], "display": "swap",
                      "format": face["format"], "package": face["package"], "version": version,
                      "stylesheet": face["stylesheet"], "files": entries})
    parts = ["The brand fonts in this folder are cut down from the @fontsource packages named below (14 D-120).",
             "They stay under the SIL Open Font License 1.1. The copyright lines and the license text follow.", ""]
    for package, (version, text) in licenses.items():
        parts += [f"== {package} {version} ==", "", text.rstrip("\n"), ""]
    files["OFL.txt"] = ("\n".join(parts)).encode("utf-8")
    manifest = {
        "description": "Cut-down brand fonts (R-33, 14 D-81, D-120). Made by tools/fonts/subset_fonts.py; "
                       "checked by web/scripts/fonts-subset.test.ts. A 'subset' file is in this folder; a 'source' "
                       "file is the unchanged @fontsource file that web/src/ui/base.css points at.",
        "ruling": "D-120",
        "tool": {"fonttools": fonttools_version, "brotli": brotli.__version__, "script": "tools/fonts/subset_fonts.py"},
        "license": "OFL.txt",
        "faces": faces,
    }
    files["fonts.json"] = (json.dumps(manifest, indent=2, ensure_ascii=False) + "\n").encode("utf-8")
    return files


def stale_files(files, out):
    """The names that differ from a fresh build: a missing or changed file, then any file in the folder the build does not make."""
    changed = [name for name, data in files.items() if not (out / name).is_file() or (out / name).read_bytes() != data]
    extra = sorted(path.name for path in out.iterdir() if path.name not in files)
    return changed + extra


def main():
    files = build()
    if "--check" in sys.argv[1:]:
        stale = stale_files(files, OUT)
        if stale:
            fail(f"these files differ from a fresh build or are not part of it: {', '.join(stale)}")
        print(f"subset_fonts: all {len(files)} files, fonts.json included, match a fresh build and the folder holds nothing else")
        return
    OUT.mkdir(parents=True, exist_ok=True)
    for name, data in files.items():
        (OUT / name).write_bytes(data)
    for name, data in files.items():
        if name.endswith(".woff2"):
            print(f"{name}: {len(data)} bytes")


if __name__ == "__main__":
    main()
