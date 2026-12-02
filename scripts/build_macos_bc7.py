"""Prepare a macOS-only Unity import project from the verified shared HD cache."""
import hashlib
import io
import json
from pathlib import Path
import re
import subprocess
import sys

from PIL import Image


def replace_once(text, pattern, replacement):
    result, count = re.subn(pattern, replacement, text, flags=re.MULTILINE)
    if count != 1:
        raise ValueError(f"Expected one match for {pattern}, found {count}")
    return result


def write_changed(path, data):
    if path.is_file() and path.read_bytes() == data:
        return
    tmp = path.with_suffix(path.suffix + ".tmp")
    tmp.write_bytes(data)
    tmp.replace(path)


def mac_meta(text, source, width, height, padded):
    default = text.split("buildTarget: DefaultTexturePlatform\n", 1)[1]
    maximum = int(re.search(r"maxTextureSize: (\d+)", default)[1])
    if max(width, height) > maximum:
        raise ValueError(f"Unexpected texture downscale: {source}")
    pattern = r"(    buildTarget: Standalone\n)(?:    [^\n]*\n)+"
    def override(match):
        block = match[0]
        for key, value in (("maxTextureSize", maximum), ("textureFormat", 25),
                           ("compressionQuality", 100), ("overridden", 1)):
            block = replace_once(block, rf"^    {key}: .*", f"    {key}: {value}")
        return block
    text = replace_once(text, pattern, override)
    if not padded or "  spriteMode: 1\n" not in text:
        return text
    # Turn the generated single Sprite into one explicit rect. Retain the
    # Single importer's local file ID and the source's top-left pivot.
    if "  alignment: 9\n  spritePivot: {x: 0, y: 1}" not in text:
        raise ValueError(f"Unexpected single Sprite pivot: {source}")
    header, sheet = text.split("  spriteSheet:\n")
    if sheet.count("      name: ") != 1:
        raise ValueError(f"Expected one generated rect: {source}")
    for key, value in (("x", 0), ("y", 0), ("width", width), ("height", height)):
        if not re.search(rf"^        {key}: {value}$", sheet, re.M):
            raise ValueError(f"Unexpected single Sprite rect: {source}")
    name = source.stem
    header = replace_once(header, r"^  spriteMode: 1$", "  spriteMode: 2")
    header = replace_once(header, r"^      213: -?\d+\n    second: .*$",
                          f"      213: 21300000\n    second: {name}")
    for key, value in (("name", name), ("alignment", 9), ("pivot", "{x: 0, y: 1}"),
                       ("internalID", 21300000)):
        sheet = replace_once(sheet, rf"^      {key}: .*$", f"      {key}: {value}")
    sheet = replace_once(sheet, r"^    nameFileIdTable: \{\}$",
                         f"    nameFileIdTable:\n      {name}: 21300000")
    return header + "  spriteSheet:\n" + sheet


def prepare(root, project, listing):
    inventory = []
    cache = "Assets/SceneDependencyCacheSwordsmanHD/"
    padded_count = 0
    for line in listing.read_text().splitlines():
        asset, address, digest = line.split("\t")
        if not asset.startswith(cache) or ".." in Path(asset).parts:
            raise ValueError(asset)
        source = root / asset
        target = project / asset
        target.parent.mkdir(parents=True, exist_ok=True)
        raw = source.read_bytes()
        if hashlib.sha256(raw).hexdigest() != digest:
            raise ValueError(f"Unexpected HD pixels: {source}")
        with Image.open(source) as image:
            width, height = image.size
            w, h = (width + 3) & ~3, (height + 3) & ~3
            padded = (w, h) != image.size
            if padded:
                padded_count += 1
                # Keep the lower-left Unity origin. Duplicate edge texels to preserve Clamp.
                src = image.convert("RGBA" if "A" in image.getbands() or "transparency" in image.info else "RGB")
                canvas = Image.new(src.mode, (w, h))
                top = h - height
                canvas.paste(src, (0, top))
                if w > width:
                    canvas.paste(src.crop((width - 1, 0, width, height)).resize((w-width, height)), (width, top))
                if top:
                    canvas.paste(canvas.crop((0, top, w, top + 1)).resize((w, top)), (0, 0))
                buf = io.BytesIO()
                canvas.save(buf, format="PNG", compress_level=1)
                write_changed(target, buf.getvalue())
            else:
                write_changed(target, raw)
        meta = mac_meta(Path(str(source) + ".meta").read_text(), source, width, height, padded)
        write_changed(Path(str(target) + ".meta"), meta.encode())
        inventory.append("\t".join([asset, address, str(w), str(h)]))
    # Drop retired derived inputs only in this private project to avoid duplicate GUIDs.
    wanted = {line.split("\t")[0] for line in inventory}
    for old in (project / cache).rglob("*.png"):
        if old.relative_to(project).as_posix() not in wanted:
            old.unlink()
            Path(str(old) + ".meta").unlink(missing_ok=True)
    (project / "inventory.tsv").write_text("\n".join(inventory) + "\n")
    print(f"BC7 inputs={len(inventory)} padded={padded_count}", flush=True)


def main():
    root = Path(__file__).resolve().parents[1]
    project = root / "Library/SwordsmanMacBC7"
    for folder in ("Assets/Editor", "ProjectSettings", "Packages"):
        (project / folder).mkdir(parents=True, exist_ok=True)
    write_changed(project / "Packages/manifest.json", json.dumps({"dependencies": {
        "com.unity.modules.assetbundle": "1.0.0", "com.unity.modules.physics2d": "1.0.0"}}).encode())
    for source, dest in (("ProjectSettings/ProjectVersion.txt", "ProjectSettings/ProjectVersion.txt"),
                         ("scripts/SwordsmanMacBc7Bundle.cs", "Assets/Editor/SwordsmanMacBc7Bundle.cs")):
        write_changed(project / dest, (root / source).read_bytes())
    prepare(root, project, Path(sys.argv[2]))
    log = root / "Logs/macos-bc7-import.log"
    editor = Path(sys.argv[1]) / "Contents/MacOS/Unity"
    subprocess.run([str(editor), "-batchmode", "-quit", "-buildTarget", "StandaloneOSX",
                    "-projectPath", str(project), "-executeMethod", "SwordsmanMacBc7Bundle.Build",
                    "-logFile", str(log)], check=True, cwd=project)


if __name__ == "__main__":
    main()
