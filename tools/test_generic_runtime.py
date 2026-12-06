"""Exercise generic source processing, native loading, and signed packaging."""
import hashlib
from itertools import combinations, product
import json
import os
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

from PIL import Image, ImageDraw

from validate_runtime import validate

ROOT = Path(__file__).resolve().parents[1]
CORE = ("seated-idle", "walk-right", "walk-left")
WALK_TRANSITIONS = ("stand-right", "stand-left", "sit-right", "sit-left")
SLEEP = ("sleeping-idle", "lie-down", "wake-up")
LOAF = ("loaf-idle", "seated-to-loaf", "loaf-to-seated")
SLEEP_LOAF = ("loaf-to-sleep", "sleep-to-loaf")
CLIPS = CORE + WALK_TRANSITIONS + SLEEP + ("stretch", "yawn")


def check_clip_contract(runtime, executable, original):
    metadata = runtime / "runtime.json"
    loop_ids = set(CORE) | {"sleeping-idle", "loaf-idle"}
    cases = 0

    def check(label, names, valid, change=None):
        nonlocal cases
        data = json.loads(original)
        prototype = data["animations"]["seated-idle"]
        clips = {name: {**prototype, "playback": "loop" if name in loop_ids else "once"}
                 for name in names}
        if change:
            change(clips)
        data["animations"] = clips
        metadata.write_text(json.dumps(data))
        python_error = None
        try:
            assert validate(runtime) == len(clips)
        except (ValueError, OSError) as error:
            python_error = error
        native = subprocess.run([str(executable), "--validate-character", str(metadata)],
                                capture_output=True, text=True)
        assert native.returncode in (0, 1), (label, native.returncode, native.stderr)
        assert (python_error is None) == (native.returncode == 0) == valid, (
            label, python_error, native.stderr)
        cases += 1

    try:
        optional = (WALK_TRANSITIONS, SLEEP, LOAF, SLEEP_LOAF, ("stretch",), ("yawn",))
        for enabled in product((False, True), repeat=len(optional)):
            present = tuple(clip for group, include in zip(optional, enabled) if include for clip in group)
            check(f"groups {enabled}", CORE + present, not enabled[3] or (enabled[1] and enabled[2]))
        for name in CORE:
            check(f"missing {name}", tuple(clip for clip in CORE if clip != name), False)
        for group in (WALK_TRANSITIONS, SLEEP, LOAF, SLEEP_LOAF):
            base = CORE + SLEEP + LOAF if group == SLEEP_LOAF else CORE
            for size in range(1, len(group)):
                for subset in combinations(group, size):
                    check(f"partial {subset}", base + subset, False)
        full = CLIPS + LOAF + SLEEP_LOAF
        for name in full:
            check(f"wrong playback for {name}", full, False, lambda clips:
                  clips[name].update(playback="once" if name in loop_ids else "loop"))
        for name, changes in (
            ("seated-idle", {"path": "../outside.png"}),
            ("sleeping-idle", {"path": "sheets/absent.png"}),
            ("loaf-to-seated", {"frames": []}),
            ("stand-left", {"frames": [{"rect": [0, 0, 10000, 10000], "duration_ms": 100}]}),
            ("yawn", {"frames": [{"rect": [0, 0, 64, 64], "duration_ms": 0}]}),
        ):
            check(f"malformed clip {name}", full, False, lambda clips: clips[name].update(changes))
    finally:
        metadata.write_bytes(original)
    print(f"PASS: Python and Swift agree on {cases} clip contract cases")


def run():
    with tempfile.TemporaryDirectory(prefix="deskloaf-generic-") as temp:
        root = Path(temp)
        char = root / "character"
        (char / "sprites/raw").mkdir(parents=True)
        (char / "prompts").mkdir()
        # One reusable two-cell geometry sheet deliberately stands in for every animation.
        sheet = Image.new("RGBA", (128, 64))
        draw = ImageDraw.Draw(sheet)
        for x in (0, 64):
            draw.ellipse((x + 15, 10, x + 49, 54), fill=(80, 130, 190, 255))
        source = char / "sprites/raw/fixture.png"
        sheet.save(source)
        digest = hashlib.sha256(source.read_bytes()).hexdigest()
        assets = []
        animations = {}
        for i, name in enumerate(CLIPS, 1):
            asset_id = f"P{i:02d}"
            assets.append({"id": asset_id, "name": name, "status": "approved",
                           "raw": {"path": "sprites/raw/fixture.png", "sha256": digest,
                                   "size_px": [128, 64]}, "columns": 2, "rows": 1,
                           "frame_count": 2, "cell_size_px": [64, 64], "frame_order": "row-major",
                           "playback": "loop" if name in {"seated-idle", "walk-right", "walk-left", "sleeping-idle"} else "once",
                           "frame_durations_ms": [400, 600]})
            animations[name] = {"asset": asset_id, "source": "raw", "landmarks": [[20, 20], [40, 20]],
                                "source_anchor": [32, 54], "target_anchor": [32, 54],
                                "timing_source": "synthetic fixture cadence", "durations_ms": [400, 600]}
        manifest = {"character": "geometry-fixture", "normalization_status": "approved", "assets": assets}
        (char / "manifest.json").write_text(json.dumps(manifest, indent=2) + "\n")
        template = json.loads((ROOT / "templates/new-character/processing.json").read_text())
        template["sequence"] = [{"clip": name} for name in CLIPS]
        template["reference_landmarks"] = [[20, 20], [40, 20]]
        template["reference_height"] = 44
        template["canvas_size"] = [64, 64]
        template["anchor"] = [32, 54]
        template["animations"] = animations
        template["preview_heights"] = [32]
        (char / "processing.json").write_text(json.dumps(template, indent=2) + "\n")
        shutil.copy(ROOT / "templates/new-character/behavior.json", char / "behavior.json")
        generated = root / "generated"
        python = os.environ.get("DESKLOAF_PYTHON", sys.executable)
        processed = subprocess.run([python, str(ROOT / "tools/sprites.py"), str(char / "manifest.json"),
                                    str(char / "processing.json"), str(generated)], cwd=ROOT,
                                   capture_output=True, text=True)
        assert processed.returncode == 0, processed.stderr
        assert (generated / "runtime.json").is_file()
        assert list(generated.glob("previews/*.gif"))
        # Include the adjacent profile and generated runtime in one package directory.
        shutil.copy(char / "behavior.json", generated / "behavior.json")
        output = root / "build"
        runtime_env = dict(os.environ, DESKLOAF_RUNTIME_DIR=str(generated),
                           DESKLOAF_OUTPUT_DIR=str(output), DESKLOAF_PYTHON=python,
                           DESKLOAF_CHARACTER_ID="fixture-one")
        runtime_env.pop("DESKLOAF_BEHAVIOR_FILE", None)
        metadata = generated / "runtime.json"
        original = metadata.read_bytes()
        profile = generated / "behavior.json"
        expected_profile = profile.read_bytes()
        assert validate(generated) == len(CLIPS)
        profile.unlink()
        missing = subprocess.run(["bash", str(ROOT / "app/build.sh")], cwd=ROOT,
                                 env=runtime_env, capture_output=True, text=True)
        assert missing.returncode != 0 and "behavior.json" in missing.stderr, missing.stderr
        profile.write_bytes(expected_profile)
        subprocess.run(["bash", str(ROOT / "app/build.sh")], cwd=ROOT, env=runtime_env, check=True)
        bundle = output / "DeskLoaf-fixture-one.app"
        subprocess.run(["codesign", "--verify", "--deep", "--strict", str(bundle)], check=True)
        packaged = bundle / "Contents/Resources/runtime"
        assert (packaged / "behavior.json").read_bytes() == (generated / "behavior.json").read_bytes()
        assert validate(packaged) == len(CLIPS)
        executable = bundle / "Contents/MacOS/DeskLoaf"
        plist = subprocess.run(["/usr/libexec/PlistBuddy", "-c", "Print :CFBundleIdentifier",
                                str(bundle / "Contents/Info.plist")], capture_output=True, text=True, check=True)
        assert plist.stdout.strip() == "com.freakme83.deskloaf.character.fixture-one"
        # Build the minimum runtime as a second character in the same destination.
        data = json.loads(original)
        data["animations"] = {name: data["animations"][name] for name in CORE}
        metadata.write_text(json.dumps(data))
        second_env = dict(runtime_env, DESKLOAF_CHARACTER_ID="fixture-two")
        subprocess.run(["bash", str(ROOT / "app/build.sh")], cwd=ROOT, env=second_env, check=True)
        second_bundle = output / "DeskLoaf-fixture-two.app"
        assert validate(second_bundle / "Contents/Resources/runtime") == len(CORE)
        metadata.write_bytes(original)
        assert second_bundle.is_dir() and bundle.is_dir()
        assert (bundle / "Contents/Info.plist").read_bytes() != (second_bundle / "Contents/Info.plist").read_bytes()
        subprocess.run(["codesign", "--verify", "--deep", "--strict", str(second_bundle)], check=True)
        second_info = subprocess.run(["/usr/libexec/PlistBuddy", "-c", "Print :CFBundleIdentifier",
                                      str(second_bundle / "Contents/Info.plist")], capture_output=True, text=True, check=True)
        assert second_info.stdout.strip() == "com.freakme83.deskloaf.character.fixture-two"
        subprocess.run(["codesign", "--verify", "--deep", "--strict", str(bundle)], check=True)
        profile_data = json.loads(expected_profile)
        profile_data["walkSourcePixelsPerSecond"] = 9999
        profile.write_text(json.dumps(profile_data))
        bad = subprocess.run([str(executable), "--validate-character", str(metadata)], capture_output=True, text=True)
        assert bad.returncode != 0 and "Native character validation failed" in bad.stderr
        # Semantic checks run through the authoritative native loader.
        for key, value, diagnostic in [
            ("loafSeconds", [0, 10], "loafSeconds"),
            ("loafSeconds", [20, 10], "loafSeconds"),
            ("sleepLoafRepeatWindow", 33, "sleepLoafRepeatWindow"),
            ("activityLevelMultipliers", {"walk": {"calm": 1, "normal": 1, "active": 1}}, "activityLevelMultipliers"),
            ("activityLevelMultipliers", {"sleep": {"calm": 0, "normal": 1, "active": 1}}, "activityLevelMultipliers"),
            ("loafSeconds", "bad", "loafSeconds"),
        ]:
            profile_data = json.loads(expected_profile)
            profile_data[key] = value
            profile.write_text(json.dumps(profile_data))
            invalid_profile = subprocess.run([str(executable), "--validate-character", str(metadata)], capture_output=True, text=True)
            assert invalid_profile.returncode != 0 and diagnostic in invalid_profile.stderr, invalid_profile.stderr
        profile.write_bytes(expected_profile)
        source_sheet = json.loads(original)["animations"]["seated-idle"]["path"]
        shutil.copy(generated / source_sheet, generated.parent / "outside.png")
        check_clip_contract(generated, executable, original)
        # Guard build-mode isolation and explicit profile failure.
        for extra, message in [({"DESKLOAF_RUNTIME_DIR": str(generated), "DESKLOAF_OUTPUT_DIR": str(ROOT / "app/.build"), "DESKLOAF_CHARACTER_ID": "fixture"}, "isolated DESKLOAF_OUTPUT_DIR"),
                               ({"DESKLOAF_RUNTIME_DIR": str(generated), "DESKLOAF_OUTPUT_DIR": ""}, "isolated DESKLOAF_OUTPUT_DIR")]:
            env = dict(os.environ, **extra)
            result = subprocess.run(["bash", str(ROOT / "app/build.sh")], cwd=ROOT,
                                    env=env, capture_output=True, text=True)
            assert result.returncode != 0 and message in result.stderr
    print("PASS: two distinct generic IDs coexist in one directory with valid signatures and native loading")


if __name__ == "__main__":
    run()
