"""From the repo root, run python3 Tools/WebGL/publish.py /path/to/Browser after CinderportWebBuild.Run."""
import hashlib
import json
from pathlib import Path
import shutil
import sys

source = Path(sys.argv[1])
site = Path("docs")
build = site / "Build"
build.mkdir(exist_ok=True)
data = source / "Build/Browser.data.unityweb"
assets = source / "StreamingAssets/Cinderport"
sheets = sorted(p.stem for p in assets.glob("*.png"))
assert "Harbor" in sheets and (assets / "Music").is_dir()
shutil.copytree(assets, site / "StreamingAssets/Cinderport", dirs_exist_ok=True, ignore=shutil.ignore_patterns("Music"))
for suffix in ["loader.js", "framework.js.unityweb", "wasm.unityweb"]:
    shutil.copy2(source / ("Build/Browser." + suffix), build)
parts = []
with data.open("rb") as f:
    while chunk := f.read(32 * 1024 * 1024):
        part = build / ("data-%02d.bin" % len(parts))
        part.write_bytes(chunk)
        parts.append(str(part.relative_to(site)))
for file in build.glob("data-*.bin"):
    if str(file.relative_to(site)) not in parts:
        file.unlink()
digest = hashlib.sha256()
for file in sorted(build.iterdir()):
    digest.update(file.read_bytes())
size = sum(f.stat().st_size for f in [*build.iterdir(), *assets.glob("*.png")])
manifest = dict(parts=parts, sheets=sheets, version=digest.hexdigest()[:12], mb=round(size / 1e6))
(site / "game.json").write_text(json.dumps(manifest, indent=2) + "\n")
print(manifest["mb"], "MB at startup")
