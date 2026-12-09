# DeskLoaf
DeskLoaf is a native macOS desktop pet and a toolkit for making your own. Try Yoko, the included demo cat, or use the production skill to build a separate character.

DeskLoaf was originally developed and tested for macOS. A community adaptation using C# and WPF has been reported to work on Windows 10 and 11. Character production methodology is platform-independent, but that Windows adaptation is experimental and is not an officially maintained runtime. See the [Windows packaging experience](docs/WINDOWS_PACKAGING.md) for its reported approach and limitations.

![Yoko the demo cat walking](characters/yoko/previews/yoko_walk.gif)

![Yoko and Molly sit above the Dock on a macOS desktop](docs/deskloaf-desktop.png)

*Yoko (left) is included. Molly (right) is a custom character shown as an example.*

## Try Yoko
Requires macOS 13 or newer, Xcode Command Line Tools, and Python 3.10 or newer. On a Mac with those prerequisites, open Terminal in this folder:

```sh
python3 -m venv .venv
.venv/bin/python -m pip install -r tools/requirements.txt
DESKLOAF_PYTHON="$PWD/.venv/bin/python" bash app/build.sh
open app/.build/DeskLoaf.app
```

Use **Demo Mode** in the menu bar to preview the included animations. This is a source build for the current Mac architecture, signed locally, not a notarized downloadable app. See [app controls and build details](app/README.md).

### Animations tested with Yoko

| Set | What's in the demo | For your own pet |
| --- | --- | --- |
| Core | Seated idle, walking left, walking right | Required |
| Sitting and walking transitions | Stand up before walking and sit down afterward, facing either direction | Optional |
| Resting poses and transitions | Loaf (paws tucked under), curled-up sleep, and transitions between sitting, loafing, and sleeping | Optional |
| Expressive movements | Stretch and yawn | Optional |

Try these in **Demo Mode**, or use the **Animation** menu to pick a pose or movement. When making your own pet, start with the three core clips and choose extras that suit how your animal actually moves. You can skip the transitions.

## Make your own pet
Start with [the production skill](SKILL.md). Use your own photos privately, or start from a written description. The minimum is seated idle and walking left/right. Stand-up and sit-down transitions are optional. Animation generation is a separate preparation step; the macOS app does not include an image generator or need an LLM to run. See the [repository map](REPO_MAP.md) for maintenance and production routes.

### Which setup should I use?

- **To build the app:** Run the build commands on a Mac. Use a Work or Codex session with Mac terminal access, or run Claude Code locally on your Mac. If you use Cowork or a cloud session, access to a Mac folder alone is not enough: check that it can run commands on your Mac. A Linux-only session cannot build the app. See the prerequisites under [Try Yoko](#try-yoko).
- **To design the character:** A regular chat can help with ideas and prompts. For artwork, use an agent with an image-generation tool or [generate the PNGs separately](SKILL.md#bring-your-own-artwork) and bring them back to the agent. Claude can review images, but don't assume it has a sprite-generation tool connected.
- **Which model?** Start with an economical coding model for setup, processing, and packaging. Move to a stronger model if it gets stuck. For artwork, access to a suitable image-generation tool matters more than the coding model.

### Starter prompt for an AI agent

**Quick start**

```text
Help me turn my pet into a macOS desktop companion using https://github.com/freakme83/deskloaf. Read SKILL.md and guide me through the process.
```

**Detailed starter prompt**

```text
Help me make a custom macOS desktop pet with DeskLoaf:
https://github.com/freakme83/deskloaf

Read SKILL.md and follow Route A. Start by asking for reference photos or a written description. Keep private photos, videos, and other inputs in a folder outside this repo. Ask before sharing them with any cloud service. Start with seated idle and walking in both directions; ask once whether I want optional stand-up and sit-down transitions. Show me the character design and a GIF for each animation, and wait for my approval at each stage. Before building, check that commands run on macOS and that python3 --version is 3.10 or newer. Ask before installing software or developer tools. Build a separate app without replacing an existing one. If you lack image generation or Mac access, tell me what you can complete and what you cannot.
```

## ☕ [Buy me a coffee](https://buymeacoffee.com/dizgioyunu)

If DeskLoaf made your desktop a little cozier, you can buy me a coffee to help cover the costs of building and maintaining it. DeskLoaf is free to use, and support is always optional.

## Feedback and contact

Questions, feedback, or bug reports? Email [dizgi.oyunu@gmail.com](mailto:dizgi.oyunu@gmail.com).

## Acknowledgments

Special thanks to:

- **Onur Öztürk and his cat Alex** — for pioneering the Windows adaptation of DeskLoaf, testing the workflow on a different platform, and sharing practical insights that helped improve the project.

<img src="docs/alex-pixel-art.jpg" alt="Pixel art of Alex the cat" width="128">

## Privacy and terms
Do not submit personal reference photos or videos to this repository. Keep reference files outside the repo checkout. If you share a reference with a cloud AI or image-generation tool, that service processes it. Check what the service uploads and retains before sharing. DeskLoaf is provided as-is; back up custom character inputs before rebuilding.

**AI results and local access.** The DeskLoaf app runs locally without AI. If you use an AI tool to create a character, results depend on the tool, your inputs, and how you review the output. A close likeness or a usable animation isn't guaranteed. Review an agent's commands and permissions before letting it make changes on your Mac.

[MIT applies to the source code](LICENSE). [Yoko's visual assets are a separate free demo](LICENSE-ASSETS.md), not MIT-licensed artwork.
