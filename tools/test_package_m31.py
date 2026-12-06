"""Verify deterministic M3.1 packaging, reversed timing, endpoints, and M1 bytes."""
import hashlib
import json
import shutil
import tempfile
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
M1 = ROOT / "characters/yoko/m1"


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def crop(runtime, root, name, index):
    metadata = runtime["animations"][name]
    frame = metadata["frames"][index]
    with Image.open(root / metadata["path"]) as sheet:
        return sheet.crop(tuple(frame["rect"]))


def run():
    with tempfile.TemporaryDirectory() as temp:
        outputs = []
        for name in ("a", "b"):
            output = Path(temp) / name
            output.mkdir()
            shutil.copy(M1 / "runtime.json", output / "runtime.json")
            shutil.copytree(M1 / "sheets", output / "sheets")
            before = {p.name: sha(p) for p in (output / "sheets").glob("*.png")}
            from package_m31 import package
            package(output, ROOT)
            data = json.loads((output / "runtime.json").read_text())
            manifest = json.loads((ROOT / "characters/yoko/manifest.json").read_text())
            for asset in (item for item in manifest["assets"] if item["id"] in ("P09", "P10", "P11")):
                source = ROOT / "characters/yoko" / asset["normalized"]["path"]
                assert sha(source) == asset["normalized"]["sha256"], f"Approved {asset['id']} normalized checksum changed."
            p09 = next(item for item in manifest["assets"] if item["id"] == "P09")
            cols, rows = p09["columns"], p09["rows"]
            cell_width, cell_height = p09["cell_size_px"]
            source = ROOT / "characters/yoko" / p09["normalized"]["path"]
            with Image.open(source) as sheet:
                assert sheet.size == (cols * cell_width, rows * cell_height)
                for index in range(p09["frame_count"]):
                    x, y = index % cols * cell_width, index // cols * cell_height
                    expected = Image.new("RGBA", (576, 512))
                    expected.paste(sheet.crop((x, y, x + cell_width, y + cell_height)).convert("RGBA"), (32, 0))
                    assert crop(data, output, "loaf-idle", index).tobytes() == expected.tobytes(), \
                        f"P09 frame {index + 1} differs from its manifest-positioned source cell."
            after = {p.name: sha(p) for p in (output / "sheets").glob("*.png") if p.name in before}
            assert before == after, "An existing M1 runtime sheet changed."
            for forward, reverse in (("seated-to-loaf", "loaf-to-seated"),
                                     ("loaf-to-sleep", "sleep-to-loaf")):
                a, b = data["animations"][forward], data["animations"][reverse]
                assert [f["duration_ms"] for f in b["frames"]] == [
                    f["duration_ms"] for f in reversed(a["frames"])]
                for index in range(len(a["frames"])):
                    assert crop(data, output, forward, index).tobytes() == crop(data, output, reverse, len(a["frames"]) - index - 1).tobytes()
            assert crop(data, output, "seated-to-loaf", 0).tobytes() == crop(data, output, "seated-idle", 0).tobytes()
            assert crop(data, output, "seated-to-loaf", 5).tobytes() == crop(data, output, "loaf-idle", 0).tobytes()
            assert crop(data, output, "loaf-to-sleep", 0).tobytes() == crop(data, output, "loaf-idle", 0).tobytes()
            assert crop(data, output, "loaf-to-sleep", 5).tobytes() == crop(data, output, "sleeping-idle", 0).tobytes()
            p11 = data["animations"]["sleep-to-loaf"]["frames"]
            assert [f["duration_ms"] for f in p11] == [450, 140, 140, 160, 160, 450]
            expected_widths = [329, 334, 335, 340, 333, 329]
            for i, width in enumerate(expected_widths):
                visible = crop(data, output, "sleep-to-loaf", i).getchannel("A").point(
                    lambda alpha: 255 if alpha >= 128 else 0
                )
                left, _, right, bottom = visible.getbbox()
                assert (right - left, bottom) == (width, 410), f"P11 frame {i + 1} scale/ground"
            assert (output / "m31-validation.json").exists()
            outputs.append(output)
        names = [p.name for p in outputs[0].iterdir() if p.is_file()]
        names += [f"sheets/{p.name}" for p in (outputs[0] / "sheets").glob("*.png")
                  if p.name in {"loaf-idle.png", "seated-to-loaf.png", "loaf-to-seated.png",
                                "loaf-to-sleep.png", "sleep-to-loaf.png"}]
        names += [f"previews/{name}.gif" for name in ("loaf-idle", "seated-to-loaf", "loaf-to-seated",
                                                        "loaf-to-sleep", "sleep-to-loaf")]
        for name in names:
            assert sha(outputs[0] / name) == sha(outputs[1] / name), f"Non-reproducible output: {name}"
    print("PASS: M3.1 exact reversal, endpoints, M1 sheet byte compatibility, and reproducible exports")


if __name__ == "__main__":
    run()
