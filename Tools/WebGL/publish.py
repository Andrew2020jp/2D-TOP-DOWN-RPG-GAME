"""From the repo root, run python3 Tools/WebGL/publish.py /path/to/Browser after CinderportWebBuild.Run."""
import hashlib
import json
from pathlib import Path
import shutil
import sys
import subprocess

source = Path(sys.argv[1])
site = Path("docs")
build = site / "Build"
build.mkdir(exist_ok=True)
data = source / "Build/Browser.data.unityweb"
assets = source / "StreamingAssets/Cinderport"
images = site / "StreamingAssets/Cinderport"
subprocess.run(["node", "Tools/WebGL/encode.mjs", assets, images], check=True)
sheets = sorted(p.name for p in images.iterdir() if p.suffix in (".jpg", ".webp"))
assert sorted(Path(s).stem for s in sheets) == sorted(f.stem for f in assets.glob("*.png"))
tracks = site / "StreamingAssets/WebTracks"
tracks.mkdir(exist_ok=True)
for song in (assets / "Music").glob("*.ogg"):
    shutil.copy2(source.parent / "WebTracks" / (song.stem.lower()+".bundle"), tracks)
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
startup = [*sorted(build.iterdir()), *(images / name for name in sheets)]
for file in startup:
    digest.update(file.read_bytes())
# The main menu also requests its theme. Other songs load only when used.
size = sum(f.stat().st_size for f in startup) + (tracks / "beacon.bundle").stat().st_size
manifest = dict(parts=parts, sheets=sheets, version=digest.hexdigest()[:12], mb=round(size / 1e6))
(site / "game.json").write_text(json.dumps(manifest, indent=2) + "\n")
print(manifest["mb"], "MB at startup")
