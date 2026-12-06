"""Build the deterministic Phase A P11 derivative from tracked approved sources."""
import argparse
import hashlib
import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1] / "characters/yoko"
RAW = ROOT / "sprites/raw/P11-loaf-to-sleep.png"
OUTPUT = ROOT / "sprites/normalized/yoko-loaf-to-sleep.png"
FIRST = ROOT / "sprites/normalized/yoko-loaf-idle.png"
LAST = ROOT / "m1/sheets/sleeping-idle.png"
QA = ROOT / "p11-validation.json"
GRID = (3, 2)
CELL = (512, 512)
GROUND = 410
DURATIONS = [450, 160, 160, 140, 140, 450]
SOURCE_SHA256 = "51282644d3e3ba1db984dd8d4c97900b0b7b46039eea3c336e3ad2b929d27c6f"


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def frame(sheet, index):
    x, y = index % GRID[0] * CELL[0], index // GRID[0] * CELL[1]
    return sheet.crop((x, y, x + CELL[0], y + CELL[1]))


def threshold_bottom(image):
    mask = image.getchannel("A").point(lambda value: 255 if value >= 128 else 0)
    box = mask.getbbox()
    if box is None:
        raise ValueError("Empty visible frame")
    return box[3]


def prepare(output=OUTPUT, qa=QA):
    """Build the derivative at explicit destinations, defaulting to the archive paths."""
    if digest(RAW) != SOURCE_SHA256:
        raise ValueError("P11 source checksum mismatch")
    with Image.open(RAW) as source:
        if source.size != (1536, 1024) or source.mode != "RGBA":
            raise ValueError("P11 source must be 1536x1024 RGBA")
        frames = [frame(source, i) for i in range(6)]
    with Image.open(FIRST) as source:
        frames[0] = source.convert("RGBA").crop((0, 0, 512, 512))
    with Image.open(LAST) as source:
        frames[5] = source.convert("RGBA").crop((32, 0, 544, 512))

    shifts = []
    for index in range(1, 5):
        shift = GROUND - threshold_bottom(frames[index])
        shifted = Image.new("RGBA", CELL)
        shifted.paste(frames[index], (0, shift))
        frames[index] = shifted
        shifts.append(shift)

    result = Image.new("RGBA", (1536, 1024))
    for i, image in enumerate(frames):
        result.paste(image, (i % 3 * 512, i // 3 * 512))
    output = Path(output)
    qa = Path(qa)
    output.parent.mkdir(parents=True, exist_ok=True)
    result.save(output, format="PNG", optimize=False, compress_level=9)

    rows = []
    for i, image in enumerate(frames):
        alpha = image.getchannel("A")
        bbox = alpha.getbbox()
        threshold_bbox = alpha.point(lambda value: 255 if value >= 128 else 0).getbbox()
        rows.append({
            "frame": i + 1,
            "alpha_bbox": list(bbox),
            "alpha_threshold_128_bbox": list(threshold_bbox),
            "thresholded_silhouette_touches_cell_edge": bool(threshold_bbox and (
                threshold_bbox[0] == 0 or threshold_bbox[1] == 0
                or threshold_bbox[2] == 512 or threshold_bbox[3] == 512)),
            "duration_ms": DURATIONS[i],
        })
    if any(item["thresholded_silhouette_touches_cell_edge"] for item in rows):
        raise ValueError("Visible silhouette touches a cell edge")
    qa.parent.mkdir(parents=True, exist_ok=True)
    qa.write_text(json.dumps({
        "asset": "P11",
        "source_sha256": SOURCE_SHA256,
        "prepared_sha256": digest(output),
        "reference_sources": {
            "frame_1": "sprites/normalized/yoko-loaf-idle.png#(0,0,512,512)",
            "frame_6": "m1/sheets/sleeping-idle.png#(32,0,544,512)",
        },
        "intermediate_vertical_shifts_px": shifts,
        "threshold_ground_edge_y": GROUND,
        "frames": rows,
        "clipping": "none at alpha >=128: thresholded silhouettes are strictly inside every 512x512 cell; faint source antialias alpha is preserved",
        "reverse_durations_ms": list(reversed(DURATIONS)),
    }, indent=2) + "\n", encoding="utf-8")
    return result


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, default=OUTPUT,
                        help="prepared PNG destination (default: tracked archive derivative)")
    parser.add_argument("--qa", type=Path, default=QA,
                        help="QA JSON destination (default: tracked archive record)")
    args = parser.parse_args()
    prepare(output=args.output, qa=args.qa)
