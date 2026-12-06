import hashlib
import tempfile
import unittest
from pathlib import Path

from PIL import Image, ImageDraw, ImageOps, ImageSequence

from sprites import (add_variants, assemble, build, extract, inspect_alpha, load_archive,
                     normalize, read_json, verify_file)

ROOT = Path(__file__).resolve().parents[1] / "characters/yoko"


class SpriteTests(unittest.TestCase):
    def test_variable_grid_and_explicit_rectangles(self):
        animal = Image.new("RGBA", (30, 20))
        ImageDraw.Draw(animal).rectangle((2, 3, 4, 6), fill="red")
        grid = dict(id="bird", columns=3, rows=2, frame_count=5,
                    cell_size_px=[10, 10], frame_order="row-major")
        frames = extract(animal, grid, {"1": [1, 1, 9, 10]})
        self.assertEqual(len(frames), 5)
        self.assertEqual(frames[0].getbbox(), (1, 2, 4, 6))
        with self.assertRaisesRegex(ValueError, "overlaps"):
            extract(animal, grid, {"1": [0, 0, 11, 10]})
        with self.assertRaisesRegex(ValueError, "Invalid grid"):
            extract(animal, dict(grid, frame_count=7), {})

    def test_conservative_alpha_cleanup_and_clipping(self):
        frame = Image.new("RGBA", (10, 10))
        ImageDraw.Draw(frame).rectangle((3, 3, 6, 7), fill="#447733")
        frame.putpixel((1, 1), (12, 4, 3, 100))
        clean, report = inspect_alpha(frame, 2)
        self.assertEqual((report["removed_pixels"], report["partial_alpha"]), (1, 1))
        self.assertEqual(clean.getbbox(), (3, 3, 7, 8))
        self.assertEqual(frame.getpixel((1, 1))[3], 100)
        frame.putpixel((0, 2), (1, 2, 3, 255))
        with self.assertRaisesRegex(ValueError, "cell boundary"):
            inspect_alpha(frame, 2)
        with self.assertRaisesRegex(ValueError, "transparent background"):
            inspect_alpha(Image.new("RGBA", (10, 10), "red"), 0)

    def test_anchor_mirror_reverse_and_frame_timing(self):
        source = Image.new("RGBA", (20, 20))
        ImageDraw.Draw(source).rectangle((9, 4, 12, 14), fill="red")
        frame = normalize(source, (40, 40), (10, 15), (20, 30), 2)
        self.assertEqual(frame.getbbox(), (18, 8, 26, 30))
        variant = add_variants({"arbitrary": [(source, 80), (frame, 230)]},
                               {"back": {"clip": "arbitrary", "mirror": True, "reverse": True}})
        result = variant["back"]
        self.assertEqual([d for _, d in result], [230, 80])
        self.assertEqual(result[0][0].tobytes(), ImageOps.mirror(frame).tobytes())

    def test_checksum_mismatch_is_rejected(self):
        with tempfile.TemporaryDirectory() as d:
            path = Path(d) / "arbitrary.png"
            Image.new("RGBA", (2, 2)).save(path)
            with self.assertRaisesRegex(ValueError, "Checksum mismatch"):
                verify_file(path.parent, {"path": path.name, "sha256": "wrong", "size_px": [2, 2]})

    def test_configuration_cannot_override_approved_timing(self):
        from sprites import load_animations
        path = ROOT / "manifest.json"
        spec = read_json(ROOT / "processing.json")
        spec["animations"] = {"example": dict(spec["animations"]["yawn"], durations_ms=[100] * 6)}
        with self.assertRaisesRegex(ValueError, "overrides approved timing"):
            load_animations(path, spec, load_archive(path))

    def test_yoko_build_timing_endpoints_and_reproducibility(self):
        path = ROOT / "manifest.json"
        config_path = ROOT / "processing.json"
        assets = load_archive(path)
        config = read_json(config_path)
        self.assertEqual(list(assets), [f"P{i:02}" for i in range(1, 12)])
        self.assertEqual([s["clip"] for s in config["sequence"] if "frame" not in s],
                         ["seated-idle", "stand-right", "walk-right", "sit-right",
                          "seated-idle", "yawn", "seated-idle", "stretch",
                          "seated-idle", "lie-down", "sleeping-idle", "wake-up",
                          "seated-idle", "stand-left", "walk-left", "sit-left", "seated-idle"])
        with tempfile.TemporaryDirectory() as d:
            first, second = Path(d) / "first", Path(d) / "second"
            build(path, config_path, first)
            build(path, config_path, second)
            for file in first.rglob("*"):
                if file.is_file():
                    self.assertEqual(hashlib.sha256(file.read_bytes()).digest(),
                                     hashlib.sha256((second / file.relative_to(first)).read_bytes()).digest())
            runtime = read_json(first / "runtime.json")
            def clip(name):
                item = runtime["animations"][name]
                with Image.open(first / item["path"]) as sheet:
                    return [(sheet.crop(f["rect"]), f["duration_ms"]) for f in item["frames"]]
            idle_frames = clip("seated-idle")
            with Image.open(ROOT / assets["P03"]["normalized"]["path"]) as source:
                original_blink = source.crop((512, 0, 1024, 512))
            original_blink, _ = inspect_alpha(original_blink, config["island_cleanup_max_pixels"])
            expected = Image.new("RGBA", idle_frames[0][0].size)
            expected.paste(original_blink, (46, 0))
            expected.paste(idle_frames[0][0].crop((0, 206, 576, 512)), (0, 206))
            self.assertEqual(idle_frames[1][0].tobytes(), expected.tobytes())
            self.assertEqual([ms for _, ms in idle_frames], [2000, 100, 120, 180])
            idle = clip("seated-idle")[0][0].tobytes()
            for name, i in [("stand-right", 0), ("stand-left", 0), ("sit-right", -1),
                            ("sit-left", -1), ("lie-down", 0), ("wake-up", -1),
                            ("stretch", 0), ("stretch", -1), ("yawn", 0), ("yawn", -1)]:
                self.assertEqual(clip(name)[i][0].tobytes(), idle, name)
            sleep = clip("sleeping-idle")[0][0].tobytes()
            self.assertEqual(clip("lie-down")[-1][0].tobytes(), sleep)
            self.assertEqual(clip("wake-up")[0][0].tobytes(), sleep)
            for key, name in [("P07", "stretch"), ("P08", "yawn")]:
                timing = assets[key]["frame_durations_ms"]
                self.assertEqual([t for _, t in clip(name)], timing)
                with Image.open(first / "previews" / f"{name}.gif") as gif:
                    self.assertEqual([f.info["duration"] for f in ImageSequence.Iterator(gif)], timing)
            clips = {name: clip(name) for name in runtime["animations"]}
            sequence = assemble(clips, config["sequence"], moving=True)
            self.assertGreater(max(x for _, _, x in sequence), 0)
            self.assertAlmostEqual(sequence[-1][2], 0)
            duration = sum(t for _, t, _ in sequence)
            for height in config["preview_heights"]:
                with Image.open(first / "previews" / f"combined-{height}.gif") as gif:
                    self.assertEqual(gif.size, tuple(round(n * height / config["reference_height"])
                                                     for n in config["canvas_size"]))
                    self.assertEqual(sum(f.info["duration"] for f in ImageSequence.Iterator(gif)), duration)
            moving_width = round(config["canvas_size"][0] * 96 / config["reference_height"])
            moving_width += max(round(x * 96 / config["reference_height"]) for _, _, x in sequence)
            for label in ("before", "after"):
                with Image.open(first / "previews" / f"{label}-moving-96.gif") as gif:
                    self.assertEqual(gif.width, moving_width)
                    self.assertEqual(sum(f.info["duration"] for f in ImageSequence.Iterator(gif)), duration)
        load_archive(path)


if __name__ == "__main__":
    unittest.main()
