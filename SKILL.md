---
name: deskloaf
description: Create a personal desktop pet from private reference photos or a written description, or maintain the DeskLoaf app and asset pipeline.
---

# DeskLoaf production skill

Choose one route. A new-character job can start from private photos or a natural-language description; both routes converge on the same identity confirmation, approvals, and asset validation. It does not need `PROJECT_STATE.md`, Yoko identity or production history, or earlier chats. Follow the new-character route in [REPO_MAP](REPO_MAP.md) directly to intake/privacy and open templates or processing guidance only when needed. The maintainer route follows REPO_MAP to current project status and may consult history when the issue requires it.

## Route A: make a user's pet

### 1. Intake and privacy

Start from either of these routes:

- **Photos:** Ask for a few clear photos of the same animal. Include a full-body standing or natural resting view, a seated/loaf view, and front three-quarter and side views where practical. Use eye-level framing, diffuse daylight, sharp focus, and a plain background. Keep ears, tail, paws, and distinctive markings in frame; avoid filters, motion blur, harsh colored light, clothing, and strong perspective. If photos include more than one animal, confirm which one. Photos are private references: keep them in a local folder outside the repository, out of stored prompts and deliverables. Ask before sending any reference to a cloud service.
- **Written description:** Invite a concise natural-language description of the species and this individual's physical features: body and face shape; fur, feathers, scales, or skin; markings and which anatomical side each asymmetric marking is on; colors; silhouette; and personality. Do not ask the user to provide coordinates or JSON. Before animation, restate the identity in plain language and get confirmation.

For either route, ask which features must remain recognizable. When responding in Turkish, the optional question is: “Hayvanın kendine özgü fiziksel özellikleri, hareket biçimleri, engelleri veya alışkanlıkları var mı?” In English: “Does your animal have any distinctive physical features, ways of moving, disabilities, access needs, or habits?” Use the answer to confirm identity and choose suitable clips, prompts, and calibration. Ask for a short movement video only if a consequential ambiguity remains after the available description and references; keep it private and outside Git and public output.

Record species, this individual's body type, coat/skin/feather colors, eye color, proportions, asymmetric markings by side, accessories, identifying silhouette, movement, and relevant habits in a concise identity brief. Do not invent breed traits or assume standard anatomy or mobility. Explain when a requested action cannot be supported by the visible references, the animal's described movement, or the current animation set; agree on a supported alternative before production. Choose reference angles and master poses suitable to the species: e.g. quadrupeds need clear paws and torso; birds need wing/tail silhouette; reptiles need body and limb continuity. Ask the user to confirm identity and approve the brief before generation.

### 2. Master approval

The current app supports animals compatible with its required runtime repertoire (seated idle and walking in both directions are mandatory; other available clips are optional; see the runtime package guide). Do not assume an animal can sit or walk in a standard way. If a required action is unsuitable or a requested action is unsupported, describe the constraint and agree with the user on a feasible alternative; a broader behavior or runtime change needs separate approval before production.

Before producing, inspect the approved [Yoko master sheet](characters/yoko/sprites/raw/P01-master-character-sheet.png), [seated-idle runtime sheet](characters/yoko/m1/sheets/seated-idle.png), [walk-right runtime sheet](characters/yoko/m1/sheets/walk-right.png), [walk GIF](characters/yoko/previews/yoko_walk.gif), and [full-cycle GIF](characters/yoko/previews/yoko_full_cycle.gif) as quality references. Aim for comparable detail, anatomy coherence appropriate to the described animal, a readable silhouette, consistent animation, and polish. These are quality references only: do not copy Yoko's identity, markings, body proportions, or motions. Avoid overly simple geometric forms unless the user requests a minimal style or accepts a lower-fidelity fallback.

Use the reusable prompt structure below. Request a clean pixel-art character reference sheet with neutral front/three-quarter/side views and useful natural poses, transparent or plain separable background, consistent scale, no labels or extra characters. Keep species anatomy and left/right markings explicit. When no photos are available and alternatives would help resolve a design choice, present two or three interpretations of the approved brief for identity review; treat them as choices, not claims of visual likeness. If the agent does not have an image-generation tool, use the [bring-your-own-artwork route](#bring-your-own-artwork) before offering a lower-fidelity fallback. Never claim visual quality or likeness that has not been verified. Save the exact prompt and untouched original output outside approved asset paths; record its private location only if safe, otherwise record a non-sensitive identifier and checksum in the local production record. Present the master image and identity checklist. Get explicit approval before animation work. If rejected, retain it as a rejected iteration and record the requested corrections; never overwrite it.

#### Bring your own artwork

If the agent has no image-generation tool, let the user generate the master or the next animation sheet in a tool they choose. Give them the prompt, the approved references needed for that step, and the PNG grid and frame count when applicable. Keep private reference photos outside the checkout. Explain that sharing them with a cloud tool sends them to that service for processing.

Ask the user to save the resulting PNG in a private working folder outside the repository. Keep its bytes unchanged, record its SHA-256 checksum alongside the prompt in the private production record, and write processing results separately. Use the same master approval, then the same per-animation validation, GIF, and approval steps. Do not generate or request the next clip before the current one is approved.

If neither the agent nor the user can use an image-generation tool, offer basic Pillow/code-created artwork only after the user accepts the lower fidelity. Use the existing pipeline and approval gates; do not add a new drawing engine.

### 3. Plan and produce one animation at a time

At animation planning, explain that direct switches between supported animation states can still look natural and visually satisfying. Our testing with Molly showed that a desktop pet can feel convincing without dedicated stand-up and sit-down animations. Transitions may improve fluidity and realism, but require additional sprite generation, token usage, validation, and approval time. Present them as an optional refinement, not a quality requirement; let the user weigh realism against production time.

Ask once: “Should your pet switch directly from sitting to walking, or would you like optional stand-up and sit-down animations for a smoother change?” If the user declines, has no preference, or skips this choice, proceed with the three core clips. Do not make a separate answer or transition approval a gate for the core clips. The optional set can be added later; if selected, produce all four clips (stand-up and sit-down in both directions), not a partial set.

Agree on the useful states and clip sets before generating. The runtime requires seated idle and walking in both directions; if these are unsuitable for the animal, explain the constraint and agree on a feasible plan before production. Display-size calibration uses **seated-idle**. Sleep and loaf can each be added as complete sets. Direct sleep/loaf transitions require both rest sets and both directions. Stretch and yawn can be added independently. Use the [runtime clip requirements](docs/SPRITE_PROCESSING.md#runtime-package-and-build) to check the plan. Select motions appropriate to species and temperament; do not force cat poses or feline anatomy onto another animal. Describe suitable contact points, weight shifts, natural joint motion, camera/view, framing, timing intent, and exact master identity cues. Reuse the master and approved neighboring endpoint images as references. If mirroring would reverse an asymmetric marking, explain that tradeoff and agree whether to create separate facing artwork; do not mirror identity markings silently.

Generate only the next agreed animation. Preserve the exact prompt and original output. Build a preview GIF and deterministic validation report, show both with the sheet, and request explicit approval for that animation before continuing. For a rejected clip, preserve the output and reason, then make a separately named revision. Never start the next creative stage without approval of the current one.

**Master prompt template**

> Create a clean pixel-art reference sheet of an individual [species/body type], based on this approved identity brief: [summary]. Use supplied private reference photos when available; otherwise treat the brief as the source of confirmed identity details. Preserve these asymmetric features exactly: [feature and anatomical side]. Show [species-appropriate views/poses] at one consistent pixel scale, with clear separated silhouettes, transparent background, no text, props, shadows, or extra subjects. Keep anatomy natural for [species], including [relevant joints/feet/wings/tail]. Match the confirmed face and markings across every view; do not invent unprovided identity details.

**Animation prompt template**

> Animate the approved [character ID/identity summary] in [clip/state], matching the approved master exactly. Preserve [asymmetric markings with left/right orientation], proportions, palette, camera angle, canvas, and ground contact. Show [ordered motion beats], with [species-specific anatomy and weight/contact cues]. Make [first pose] and [last pose] match the supplied approved endpoint frames exactly. Use [frame count/grid and intended cadence], transparent background, one character only, no text or effects. Do not redesign, recolor, mirror identity markings, or change scale.

### 4. Process, validate, package

Use the [candidate calibration helpers](docs/SPRITE_PROCESSING.md#candidate-calibration-helpers) to register clips, draft one shared working configuration without asking for coordinates, and create a guided visual preview. A candidate review does not create a packageable runtime. Treat automatic ground and scale estimates as review suggestions, not approval.

Copy the starter files under [templates/new-character](templates/new-character/) into a separate character directory; replace all placeholders and record checksums after saving originals. The [new-character processing guide](docs/SPRITE_PROCESSING.md#processing-a-new-character) documents the actual manifest/config schema and commands. Keep personal photos, private prompts, rejected drafts, and generated inputs out of Git unless the user explicitly approves a suitable private archive. Approved inputs remain immutable; corrections belong in versioned deterministic processing configuration and separate derivatives.

Validate transparent alpha and clipping, frame registration, stable anatomy-specific landmarks, ground/contact alignment, timing, transition endpoints, and identity after any mirroring. Review each clip at intended display size and both directions for pairs. Keep calibration's seated-idle frame and anchor stable. A runtime package contains `runtime.json`, `sheets/`, and its adjacent `behavior.json`; runtime clip requirements and behavior fields are in the [processing guide](docs/SPRITE_PROCESSING.md#runtime-package-and-build).

The user gates are: identity brief approval → master approval → each individual animation approval → package/launch review. Provide GIF and validation findings at each animation gate. For package review, record a stable character ID for rebuilds, build into an isolated output directory, launch the resulting app for the user, and explain how to copy the bundle to Applications only after their approval. Do not overwrite their installed app. Record approved/rejected decisions, source and derivative checksums, commands, and limitations. Deliver the app bundle, editable character data, previews, and a short setup note; remove private photo references from the delivered package.

#### Windows adaptation (optional)

When a Windows target is requested, consult the [Windows packaging experience](docs/WINDOWS_PACKAGING.md). It records a community experiment, not a supported build path. Prefer adapting a runtime to approved character assets rather than changing those assets to fit a platform runtime. Keep the existing sprite preparation, anatomical scale, ground alignment, GIF preview, deterministic validation, and human review and approval steps. Platform-specific techniques are optional experience, not production requirements. Read the Windows note only for a Windows target; it is not part of the normal macOS workflow.

## Route B: maintain DeskLoaf

Start with [AGENTS.md](AGENTS.md), [PROJECT_STATE.md](PROJECT_STATE.md), then follow the maintainer route in [REPO_MAP](REPO_MAP.md). Preserve approved assets, history, default Yoko build behavior, and M3.1 timing. Use focused checks and the documented sprite regression suite when pipeline or derivatives change. Keep changes isolated, verify the changed paths, and update project state for completed milestones or significant architecture changes. Do not merge without explicit approval.
