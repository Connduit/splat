"""Check exported PNG contracts without importing or changing art."""
from pathlib import Path
import struct
import sys

errors = []
files = list(Path("Art").rglob("*.png"))
if not files:
    sys.exit("Run from the project root")
for path in sorted(files):
    sidecar = path.with_suffix(".png.import")
    if not sidecar.exists():
        errors.append(f"{path}: missing import settings")
        continue
    data = sidecar.read_text().splitlines()
    for setting in ("compress/mode=0", "mipmaps/generate=false",
                    "process/fix_alpha_border=true", "process/size_limit=0",
                    f'source_file="res://{path.as_posix()}"'):
        if setting not in data:
            errors.append(f"{path}: expected {setting}")
    if not path.stem.isascii() or not path.stem.replace("_", "").isalnum() or not path.stem.islower():
        errors.append(f"{path}: use lowercase ASCII snake_case")
    with path.open("rb") as stream:
        header = stream.read(26)
    if header[:8] != b"\x89PNG\r\n\x1a\n" or header[24:] != bytes([8, 6]):
        errors.append(f"{path}: expected 8-bit RGBA PNG")
    w, h = struct.unpack(">II", header[16:24])
    print(f"{path}   {w} x {h}")
if errors:
    sys.exit("\n".join(errors))
print(f"PASS {len(files)} texture imports")
