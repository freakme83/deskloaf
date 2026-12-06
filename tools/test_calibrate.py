import hashlib
import json
import shutil
import tempfile
import unittest
from pathlib import Path

from PIL import Image, ImageDraw, ImageSequence

from calibrate import analyze_frames, draft, extend_draft, guide_contact_sheet, register
from sprites import build, load_archive, read_json
from validate_runtime import validate


class CalibrationHelperTests(unittest.TestCase):
    def fixture(self, root):
        character = root / "character"
        character.mkdir()
        (character / "candidate.png").parent.mkdir(exist_ok=True)
        sheet = Image.new("RGBA", (24, 12))
        draw = ImageDraw.Draw(sheet)
        draw.rectangle((3, 2, 8, 8), fill=(210, 80, 40, 255))
        draw.rectangle((15, 3, 21, 10), fill=(40, 100, 210, 255))
        sheet.save(character / "candidate.png")
        manifest = {"character": "fixture", "normalization_status": "pending", "assets": []}
        path = character / "manifest.json"
        path.write_text(json.dumps(manifest), encoding="utf-8")
        return path

    def test_register_draft_review_and_candidate_pipeline(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            manifest = self.fixture(root)
            record = register(manifest, "C01", "synthetic", manifest.parent / "candidate.png",
                              "candidate.png", 2, 1, 2)
            self.assertEqual(record["status"], "candidate")
            self.assertEqual(record["raw"]["size_px"], [24, 12])
            self.assertEqual(record["raw"]["sha256"], hashlib.sha256((manifest.parent / "candidate.png").read_bytes()).hexdigest())
            with self.assertRaisesRegex(ValueError, "unapproved"):
                load_archive(manifest)
            load_archive(manifest, allow_candidates=True)
            for asset_id, filename, label in [("C02", "walk-right.png", "walk-right"),
                                                ("C03", "walk-left.png", "walk-left")]:
                shutil.copyfile(manifest.parent / "candidate.png", manifest.parent / filename)
                register(manifest, asset_id, label, manifest.parent / filename, filename, 2, 1, 2)
            config_path = root / "processing.json"
            config = draft(manifest, "C01", "seated-idle", config_path, 120)
            self.assertEqual(config["animations"]["seated-idle"]["scale"], 1)
            self.assertNotIn("landmarks", config["animations"]["seated-idle"])
            self.assertTrue(config["geometry_review"]["seated-idle"]["warnings"])
            extended_path = root / "processing-extended.json"
            with self.assertRaisesRegex(ValueError, "distinct"):
                extend_draft(manifest, config_path, config_path, [("walk-right", "C02")])
            with self.assertRaisesRegex(ValueError, "distinct"):
                extend_draft(manifest, config_path, extended_path, [("walk-right", "C02")],
                             contact_sheet=extended_path)
            extended = extend_draft(manifest, config_path, extended_path,
                                    [("walk-right", "C02"), ("walk-left", "C03")],
                                    references={"walk-left": "walk-right"},
                                    contact_sheet=root / "geometry-all.png")
            self.assertEqual(extended["canvas_size"], config["canvas_size"])
            self.assertEqual(extended["anchor"], config["anchor"])
            self.assertEqual([step["clip"] for step in extended["sequence"]],
                             ["seated-idle", "walk-right", "walk-left"])
            comparison = extended["geometry_review"]["walk-left"]["silhouette_scale_comparison"]
            self.assertTrue(comparison["review_only"])
            self.assertFalse(comparison["review_recommended"])
            first, second = root / "out1", root / "out2"
            build(manifest, extended_path, first, allow_candidates=True)
            build(manifest, extended_path, second, allow_candidates=True)
            self.assertFalse((first / "runtime.json").exists())
            self.assertTrue((first / "validation.json").is_file())
            for path in first.rglob("*"):
                if path.is_file():
                    self.assertEqual(path.read_bytes(), (second / path.relative_to(first)).read_bytes())
            report = read_json(first / "validation.json")
            self.assertEqual(set(report), {"seated-idle", "walk-right", "walk-left"})
            self.assertEqual(report["walk-left"]["geometry_review"], extended["geometry_review"]["walk-left"])
            self.assertIsNone(report["walk-left"]["landmark_span"])
            for clip in ("seated-idle", "walk-right", "walk-left"):
                with Image.open(first / f"previews/{clip}.gif") as gif:
                    self.assertEqual([f.info["duration"] for f in ImageSequence.Iterator(gif)], [120, 120])
            with Image.open(first / "previews/contact-sheet.png") as contact:
                guide_y = 16 + round(extended["anchor"][1] * 64 / extended["reference_height"])
                self.assertEqual(contact.getpixel((1, guide_y)), (224, 75, 53))

            with self.assertRaisesRegex(ValueError, "unapproved"):
                build(manifest, extended_path, root / "rejected")
            approved = read_json(manifest)
            for asset in approved["assets"]:
                asset["status"] = "accepted_for_prototype"
                asset["frame_durations_ms"] = [120, 120]
            manifest.write_text(json.dumps(approved), encoding="utf-8")
            packaged = root / "runtime-package"
            build(manifest, extended_path, packaged)
            shutil.copyfile(Path(__file__).resolve().parents[1] / "templates/new-character/behavior.json",
                            packaged / "behavior.json")
            self.assertEqual(validate(packaged), 3)

    def test_malformed_paths_alpha_and_no_overwrite(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            manifest = self.fixture(root)
            with self.assertRaisesRegex(ValueError, "stay inside"):
                register(manifest, "C01", "bad", manifest.parent / "candidate.png", "../escape.png", 2, 1, 2)
            with self.assertRaisesRegex(ValueError, "divide evenly"):
                register(manifest, "C01", "bad", manifest.parent / "candidate.png", "candidate.png", 5, 1, 2)
            approved_manifest = root / "approved-manifest.json"
            approved_manifest.write_text(json.dumps({"assets": [{"id": "A01", "status": "approved",
                                                                    "raw": {"path": "character/candidate.png"}}]}),
                                         encoding="utf-8")
            with self.assertRaisesRegex(ValueError, "already references"):
                register(approved_manifest, "C01", "bad", manifest.parent / "candidate.png",
                         "character/candidate.png", 2, 1, 2)
            alias_root = root / "alias-character"
            alias_root.mkdir()
            shutil.copyfile(manifest.parent / "candidate.png", alias_root / "approved.png")
            (alias_root / "alias.png").symlink_to("approved.png")
            alias_manifest = alias_root / "manifest.json"
            alias_manifest.write_text(json.dumps({"assets": [{"id": "A01", "status": "approved",
                                                                 "raw": {"path": "approved.png"}}]}),
                                      encoding="utf-8")
            with self.assertRaisesRegex(ValueError, "already references"):
                register(alias_manifest, "C01", "bad", alias_root / "alias.png", "alias.png", 2, 1, 2)
            register(manifest, "C01", "synthetic", manifest.parent / "candidate.png", "candidate.png", 2, 1, 2)
            with self.assertRaisesRegex(ValueError, "already exists"):
                register(manifest, "C01", "again", manifest.parent / "candidate.png", "candidate.png", 2, 1, 2)
            config = draft(manifest, "C01", "clip", root / "config.json", 120)
            with self.assertRaisesRegex(ValueError, "Refusing to overwrite"):
                draft(manifest, "C01", "clip", root / "config.json", 120)
            guide = root / "guide.png"
            guide_contact_sheet(manifest, "C01", guide)
            with self.assertRaisesRegex(ValueError, "Refusing to overwrite"):
                guide_contact_sheet(manifest, "C01", guide)
            edge = Image.new("RGBA", (24, 12))
            ImageDraw.Draw(edge).rectangle((0, 2, 5, 7), fill=(255, 20, 20, 128))
            ImageDraw.Draw(edge).rectangle((16, 2, 20, 7), fill=(255, 20, 20, 255))
            edge.save(manifest.parent / "edge.png")
            # Re-register in a fresh manifest to capture this synthetic clipping fixture.
            manifest2 = manifest.parent / "edge-manifest.json"
            manifest2.write_text(json.dumps({"character": "fixture", "assets": []}), encoding="utf-8")
            register(manifest2, "EDGE", "edge", manifest.parent / "edge.png", "edge.png", 2, 1, 2)
            _, _, measures = analyze_frames(manifest2, "EDGE")
            self.assertTrue(measures[0]["touches_cell_edge"])
            self.assertTrue(measures[0]["near_bottom_rows"])
            # Geometry and contact review both recheck the registered digest.
            edge_changed = Image.new("RGBA", (24, 12))
            ImageDraw.Draw(edge_changed).point((0, 4), fill=(255, 0, 0, 255))
            edge_changed.save(manifest.parent / "edge.png")
            with self.assertRaisesRegex(ValueError, "checksum mismatch"):
                draft(manifest2, "EDGE", "clip", root / "stale-draft.json", 120)
            with self.assertRaisesRegex(ValueError, "checksum mismatch"):
                guide_contact_sheet(manifest2, "EDGE", root / "bad-contact.png")
            changed = Image.new("RGBA", (24, 12))
            ImageDraw.Draw(changed).point((0, 4), fill=(255, 0, 0, 255))
            changed.save(manifest.parent / "candidate.png")
            with self.assertRaisesRegex(ValueError, "Checksum mismatch"):
                build(manifest, root / "config.json", root / "out", allow_candidates=True)


if __name__ == "__main__":
    unittest.main()
