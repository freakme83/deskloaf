import hashlib
import json
import tempfile
import unittest
from pathlib import Path

from PIL import Image

from tools.prepare_p11 import OUTPUT, QA, RAW, SOURCE_SHA256, digest, prepare

ROOT = Path(__file__).resolve().parents[1] / "characters/yoko"


class P11Tests(unittest.TestCase):
    def test_preparation_is_reproducible_and_preserves_source_archive(self):
        raw_hash = hashlib.sha256(RAW.read_bytes()).hexdigest()
        self.assertEqual(raw_hash, SOURCE_SHA256)
        with tempfile.TemporaryDirectory() as directory:
            output = Path(directory) / "normalized/yoko-loaf-to-sleep.png"
            qa = Path(directory) / "p11-validation.json"
            prepare(output=output, qa=qa)
            before = output.read_bytes()
            qa_before = qa.read_bytes()
            prepare(output=output, qa=qa)
            self.assertEqual(output.read_bytes(), before)
            self.assertEqual(qa.read_bytes(), qa_before)
            self.assertEqual(digest(output), hashlib.sha256(before).hexdigest())
        self.assertEqual(hashlib.sha256(RAW.read_bytes()).hexdigest(), raw_hash)

    def test_endpoints_timing_alignment_and_clipping(self):
        with tempfile.TemporaryDirectory() as directory:
            output = Path(directory) / "normalized/yoko-loaf-to-sleep.png"
            qa_path = Path(directory) / "p11-validation.json"
            prepare(output=output, qa=qa_path)
            with Image.open(output) as sheet:
                self.assertEqual((sheet.size, sheet.mode), ((1536, 1024), "RGBA"))
                generated_pixels = sheet.convert("RGBA").tobytes()
                frames = [sheet.crop((i % 3 * 512, i // 3 * 512,
                                      (i % 3 + 1) * 512, (i // 3 + 1) * 512)) for i in range(6)]
            with Image.open(OUTPUT) as approved:
                self.assertEqual((approved.size, approved.mode), ((1536, 1024), "RGBA"))
                self.assertEqual(generated_pixels, approved.convert("RGBA").tobytes(),
                                 "prepared P11 pixels differ from the approved normalized derivative")
            with Image.open(ROOT / "sprites/normalized/yoko-loaf-idle.png") as source:
                self.assertEqual(frames[0].tobytes(), source.crop((0, 0, 512, 512)).tobytes())
            with Image.open(ROOT / "m1/sheets/sleeping-idle.png") as source:
                self.assertEqual(frames[5].tobytes(), source.crop((32, 0, 544, 512)).tobytes())
            for i, image in enumerate(frames):
                bbox = image.getchannel("A").point(lambda value: 255 if value >= 128 else 0).getbbox()
                self.assertTrue(bbox and bbox[0] > 0 and bbox[1] > 0 and bbox[2] < 512 and bbox[3] < 512,
                                f"frame {i + 1} clipping")
                if 0 < i < 5:
                    threshold = image.getchannel("A").point(lambda value: 255 if value >= 128 else 0)
                    self.assertEqual(threshold.getbbox()[3], 410)
            qa = json.loads(qa_path.read_text())
            approved_qa = json.loads(QA.read_text())
            self.assertIn("prepared_sha256", qa)
            self.assertIn("prepared_sha256", approved_qa)
            self.assertEqual(qa["prepared_sha256"], hashlib.sha256(output.read_bytes()).hexdigest())
            self.assertEqual(approved_qa["prepared_sha256"], hashlib.sha256(OUTPUT.read_bytes()).hexdigest())
            qa.pop("prepared_sha256")
            approved_qa.pop("prepared_sha256")
            self.assertEqual(qa, approved_qa, "P11 QA metadata differs from the approved record")
            self.assertEqual(qa["reverse_durations_ms"], [450, 140, 140, 160, 160, 450])
            self.assertEqual([row["duration_ms"] for row in qa["frames"]],
                             [450, 160, 160, 140, 140, 450])


if __name__ == "__main__":
    unittest.main()
