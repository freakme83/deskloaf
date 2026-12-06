# Sprite processing: Yoko archive and current general workflow

**New character?** Start with [candidate calibration](#candidate-calibration-helpers), then skip to [processing your character](#processing-a-new-character) and [packaging](#runtime-package-and-build). The Yoko calibration notes are optional reference material.

The first sections document the historical Yoko/M1 calibration. The runtime package section at the end is the current character-generic packaging contract. Run from the repository root with Python 3.10 or newer. Use the pinned Pillow version to reproduce the checked-in PNGs and GIFs.

```sh
python -m pip install -r tools/requirements.txt
python tools/sprites.py characters/yoko/manifest.json characters/yoko/processing.json /tmp/deskloaf-m1
python -m unittest discover -s tools -v
```

Choose a fresh output directory for each run. The tool verifies archive checksums and dimensions before extraction. It processes the approved prepared sheets. The originals, including the P01 visual reference, stay in the archive. The outputs contain transparent PNG sheets, `runtime.json` with frame rectangles and timing, a per-frame alpha report, and inspection previews. The GIFs repeat for review. Use the runtime playback flag for one-shots.

## Candidate calibration helpers

`tools/calibrate.py` registers an already-copied candidate sheet without changing
its status to approved, records its SHA256 and actual dimensions, and drafts
geometry for review. The target must be an explicit path inside the character
directory and must not already be referenced by the manifest. Example:

```sh
python tools/calibrate.py register --manifest characters/fixture/manifest.json \
  --id C01 --name candidate-seated --source characters/fixture/sprites/candidate.png \
  --target sprites/candidate.png --columns 3 --rows 2 --frames 6
# Register the seated and opposite-direction sheets as C02 and C03 in the same way.
python tools/calibrate.py draft --manifest characters/fixture/manifest.json \
  --asset C01 --clip seated-idle --output /tmp/fixture-processing.json
python tools/calibrate.py extend --manifest characters/fixture/manifest.json \
  --input /tmp/fixture-processing.json --output /tmp/fixture-processing-all.json \
  --clip walk-right=C02 --clip walk-left=C03 \
  --compare walk-left=walk-right --contact-sheet /tmp/fixture-geometry.png
python tools/sprites.py characters/fixture/manifest.json \
  /tmp/fixture-processing-all.json /tmp/fixture-review --candidate-review
```

The geometry draft lists each cell's visible alpha bounds, near-bottom rows,
and edge contact. Its default scale is 1. The lowest visible row is only a
provisional anchor; variable or ambiguous bottom contact and possible clipping
are surfaced as warnings for visual review. The review contact sheet includes
a ground guide and anchor marker. `--candidate-review` only relaxes the local
review build's asset status check; it does not edit the manifest or approve the
artwork. Candidate-review outputs contain validation, sheets, and GIFs but no
`runtime.json`, so they cannot be mistaken for a packageable final runtime.
The regular build continues to reject candidates. Draft and contact outputs
must each be new, distinct files. `extend` takes a fresh prior draft and adds
clip/asset pairs while retaining its canvas, anchor, clips, sequence, and
reports. Optional `--compare CLIP=REFERENCE_CLIP` records a review-only ratio
of median visible silhouette heights; pose and viewpoint differences can
change those bounds, so the ratio never changes scale automatically.

## Configuration

The manifest defines the input files, row-major grids, and approved frame timings. The companion [processing configuration](../characters/yoko/processing.json) selects the assets and records landmark pairs, fixed scales, ground anchors, variants, and the preview sequence. Frame indexes are one-based. Coordinates are pixels from the top left. A source anchor is measured in extraction-box coordinates, with ground specified as a pixel edge. The output horizontal anchor lies on the mirror axis.

Use `boxes` to override individual extraction rectangles in full-sheet coordinates and `frame_anchors` for measured contact corrections. Use `landmarks` to record a comparable pair of points per animation, and `scale` to take precedence over the measured span ratio when viewpoint or posture affects the measurement. Use `target_anchor` to register an animation to its adjacent pose. Preserve shifts within the motion by default. For other characters, choose stable landmarks and motions appropriate to their anatomy.

Use `region_copies` for approved, local corrections to normalized output frames. Each entry names one-based source and target frames from the same clip and a half-open box in output canvas coordinates. P03 frame 2 uses the neutral shoulder and foreleg from frame 1 below y=206, preserving the blink and reducing the inhale.

For a new character, copy the starter manifest and processing configuration in [`templates/new-character/`](../templates/new-character/), then replace every example measurement, path, checksum, prompt, status, and timing with values measured from that character. The starter values are examples only. Every processor animation needs a manifest asset, stable anatomy-appropriate landmark pair, source anchor, timing source, and approved frame durations. Add animation entries as needed; do not reuse Yoko measurements by default.

The tool flags alpha that touches the extraction boundary, which can indicate clipping or overflow. It reports partial alpha and disconnected islands. The only visible cleanup enabled for Yoko removes disconnected islands of at most two pixels. No prepared frames needed that cleanup.

## Yoko calibration and timing

| Set | Calibration and continuity |
| --- | --- |
| P02 walk | At four pixels below the highest ear tip, the centers of the two ear silhouettes span 90.5 px in seated idle and 89 px in the first walk frame. Use a fixed scale of 90.5/89 and register the leading contact phase against the transition's near forepaw. The launch and return use the same walk phase. |
| P03 seated idle | Use frame 1 as the anatomical and neutral reference. Preserve the canonical orientation. |
| P04 stand and sit | Retain source scale. The opening frame already matches seated idle. Keep the last planted stance, as substituting the walk entry would remove the planted preparation pose. Reverse the timing with the frames for sit-down. |
| P05 and P06 sleep and transitions | Retain source scale and preserve the documented change in silhouette height. The ear span appears wider in the face-on curled pose and is unsuitable for normalization across viewpoints. The seated and sleeping endpoints already match and are preserved in both directions. |
| P07 stretch and P08 yawn | Preserve fixed scale and exact seated endpoints. Use approved timing from the manifest. |

All sets use the approved 410 px ground convention. Seated frames sometimes include tail pixels below the paw line. Aligning those silhouettes by their lowest visible pixel would move the paws. The left walk and standing transition mirror the calibrated right frames. Preserve exact unmirrored seated endpoints in the left stand and sit.

The archived walk GIF uses 140 ms per frame. M1 uses a provisional 100 ms target. The archived P04 preview establishes a 110 ms cadence and shows ten frames. M1 applies that cadence to the six approved source cells. The standalone P05 cadence is 900/850/900/850 ms. The combined preview uses a 2.8-second compressed presentation for P05, and holds seated idle and each walk for 2.4 and 2.5 seconds respectively. Blink scheduling and P06 timing are provisional. The moving comparison uses a provisional speed of 180 source pixels per second in each direction, about 49 display pixels per second at a 96 px seated height.

## P11 Phase A derivative

P11 preparation is deterministic and separate from the M1 player build. Run `python tools/prepare_p11.py` to recreate the prepared sheet and QA record; optional `--output` and `--qa` paths direct those files elsewhere while retaining the existing archive-based inputs. `tools/test_p11.py` always writes both generated files to a temporary directory, compares decoded pixels with the approved normalized sheet, and compares QA fields while checking each prepared checksum against its actual PNG. Run `bash tools/check_p11.sh` for the independent M3.1 packaging check, Python regression suite, available native app checks, and tracked status/diff-content guard. Without macOS app sources it skips the native AppKit/Swift check after running the platform-independent Python checks; without Git metadata it explicitly skips only the tracked-path guard. The raw sheet and both approved GIFs remain unchanged. The four intermediate frames retain their source pixels and are translated vertically by −6, −6, −5, and −6 px so the alpha≥128 bottom edge is y=410. Faint source alpha reaches cell boundaries; it is preserved, while the visible alpha≥128 silhouettes are verified clear of all cell edges. See [P11 validation](../characters/yoko/p11-validation.json).

## Visual review

- Moving at 96 px [calibrated preview](../characters/yoko/m1/previews/after-moving-96.gif)
- Stationary sequence at [64 px](../characters/yoko/m1/previews/combined-64.gif), [96 px](../characters/yoko/m1/previews/combined-96.gif), and [128 px](../characters/yoko/m1/previews/combined-128.gif)
- [Individual animation previews](../characters/yoko/m1/previews/)

Mirroring flips Yoko’s asymmetric fur when the left transition leaves the neutral seated pose. The return reverses that change. Standing and walking retain a small silhouette change at the handoff because the sources have different limb poses and body shapes. Walking speed is a starting point for judging foot slip and remains provisional. P07 still recovers slightly abruptly, as recorded at acceptance. These limitations were accepted for prototype development.

## Processing a new character

Work from the repository root on a Mac with Xcode Command Line Tools and Python 3.10+; activate a Python environment with the pinned requirements above. Use a private project directory outside the checkout for the character inputs. Copy `manifest.json`, `processing.json`, and `behavior.json` from [the starter directory](../templates/new-character/) and substitute actual asset paths, SHA-256 hashes, sizes, frame grids, landmarks, and timings. A `source` of `raw` reads the archived source; only use `normalized` when the manifest contains a separately prepared, checksum-verified sheet. Each preview sequence entry is an object such as `{"clip":"seated-idle"}`.

For initial candidate review, use `tools/calibrate.py` to make a draft and `tools/sprites.py --candidate-review` to generate QA GIFs and validation output. Candidate-review output deliberately omits `runtime.json`. Do not create a temporary manifest that changes candidate status. If the user rejects it, preserve the draft and do not admit it to the canonical manifest. For the final build the canonical manifest must contain only accepted inputs.

```sh
character=/absolute/path/to/private-character
python tools/sprites.py "$character/manifest.json" "$character/processing.json" "$character/runtime"
cp "$character/behavior.json" "$character/runtime/behavior.json"
```

Use a fresh runtime directory each time. Share the candidate clip’s GIF from `runtime/previews/` and the relevant findings from `runtime/validation.json`. Resolve the geometry and motion checks before asking for approval. For handoff, use the package command below only after all required clips pass.

## Runtime package and build

`runtime.json` uses `canvas_size`, `anchor`, and an `animations` map. Each clip has a path relative to the runtime directory, `frames` with pixel-edge `rect` values and positive `duration_ms`, and `playback` (`loop` or `once`). Runtime sheets are transparent PNGs. Sheet paths must stay inside the runtime directory.

| Support | Clip IDs | Requirement |
| --- | --- | --- |
| Core | `seated-idle`, `walk-right`, `walk-left` | All required. Seated idle calibrates display size. |
| Walk transitions | `stand-right`, `stand-left`, `sit-right`, `sit-left` | Optional, recommended as a complete set. Without them, the player switches directly between seated and walking. |
| Sleep | `sleeping-idle`, `lie-down`, `wake-up` | Optional complete set. |
| Loaf | `loaf-idle`, `seated-to-loaf`, `loaf-to-seated` | Optional complete set. Works independently of sleep. |
| Direct sleep/loaf transitions | `loaf-to-sleep`, `sleep-to-loaf` | Optional pair. Requires the sleep and loaf sets. |
| Expressions | `stretch`, `yawn` | Independently optional. |

Use `loop` for the core clips, `sleeping-idle`, and `loaf-idle`. Use `once` for transitions and expressions. An incomplete set or pair fails validation. With both rest sets and no direct pair, a manual switch between sleep and loaf goes through seated. The autonomous scheduler draws from eligible actions at the current state using their configured relative weights. It excludes direct sleep/loaf choices when their transitions are absent. If no seated action is eligible, the pet waits for another seated interval. Autonomous stretch can follow a wake to seated, while manual stretch and the demo can play it from seated whenever the clip is present. The menu and demo use the available animations.

The adjacent `behavior.json` configures the existing behavior scheduler. Required fields are `seatedSeconds`, `sleepSeconds`, `stretchAfterWakeChance`, `yawnCooldownSeconds`, `walkCycles`, `walkSourcePixelsPerSecond`, `walkWeight`, `sleepWeight`, and `yawnWeight`. Transition weights, `loafSeconds`, `sleepLoafRepeatWindow`, and `activityLevelMultipliers` are optional. Loaf seconds must be a finite ordered pair with lower bound ≥1; repeat window is an integer from 2 through 32; multiplier sections are only `seated`, `loaf`, and `sleep`, with finite `calm`, `normal`, and `active` values from 0.1 through 10. Omitted optional fields retain scheduler defaults. The native loader can fall back to engine defaults when a profile is absent, but a generic build requires an explicit profile. Start from [`templates/new-character/behavior.json`](../templates/new-character/behavior.json). Keep this profile next to `runtime.json`; `DESKLOAF_BEHAVIOR_FILE` may select another explicit profile.

Build the default Yoko app as before with `bash app/build.sh`. A different self-contained runtime directory may be built without changing source files or touching the installed app:

```sh
DESKLOAF_RUNTIME_DIR="/absolute/path/to/character/runtime" \
DESKLOAF_CHARACTER_ID="my-pet" \
DESKLOAF_OUTPUT_DIR="/tmp/deskloaf-new-character-build" \
DESKLOAF_PYTHON="/path/to/python" bash app/build.sh
```

The runtime directory must contain `runtime.json`, `sheets/`, and `behavior.json` for a generic package; alternatively, set `DESKLOAF_BEHAVIOR_FILE` to an existing profile. Generic mode requires `DESKLOAF_RUNTIME_DIR`, an explicit stable `DESKLOAF_CHARACTER_ID`, and an explicit isolated `DESKLOAF_OUTPUT_DIR`; the ID is 1–48 lowercase ASCII letters/digits with optional single hyphen separators and must be unique per character. It produces `DeskLoaf-<id>.app` with bundle ID `com.freakme83.deskloaf.character.<id>`, allowing distinct characters to coexist in one output directory and Applications. Rebuilding the same ID replaces that character's bundle. Generic preferences use that bundle ID's UserDefaults suite. Omitting generic settings preserves the Yoko `DeskLoaf.app`, `com.freakme83.deskloaf`, and standard defaults. The tracked `app/Info.plist` is not modified. Generic builds reject the default `app/.build` destination. The generic path runs [`tools/validate_runtime.py`](../tools/validate_runtime.py) and the native character check before returning the signed bundle. Its checks cover geometry and playback support. The production review covers character identity, anatomy, and animation quality. The following test exercises the three-clip build, optional-clip validation in both languages, and signed packaging:

```sh
python tools/test_generic_runtime.py
```
