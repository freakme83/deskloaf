# DeskLoaf
DeskLoaf is a native macOS desktop pet and a toolkit for making your own. Try Yoko, the included demo cat, or use the production skill to build a separate character.

![Yoko and Molly sit above the Dock on a macOS desktop](docs/deskloaf-desktop.png)

*Yoko (left) is included. Molly (right) is a custom character shown as an example.* [See Yoko walk](characters/yoko/previews/yoko_walk.gif).

## Try Yoko
Requires macOS 13 or newer, Xcode Command Line Tools, and Python 3.10 or newer. On a Mac with those prerequisites, open Terminal in this folder:

```sh
python3 -m venv .venv
.venv/bin/python -m pip install -r tools/requirements.txt
DESKLOAF_PYTHON="$PWD/.venv/bin/python" bash app/build.sh
open app/.build/DeskLoaf.app
```

Use **Demo Mode** in the menu bar to preview the included animations. This is a source build for the current Mac architecture, signed locally, not a notarized downloadable app. See [app controls and build details](app/README.md).

## Make your own pet
Start with [the production skill](SKILL.md). Use your own photos privately, or start from a written description. The minimum is seated idle and walking left/right. Stand-up and sit-down transitions are optional. Animation generation is a separate preparation step; the macOS app does not include an image generator or need an LLM to run. See the [repository map](REPO_MAP.md) for maintenance and production routes.

### Which setup should I use?

- **To design and build on your Mac:** Use a Work or Codex session with access to your Mac's files and terminal. You'll need the macOS prerequisites listed under [Try Yoko](#try-yoko). To generate artwork in the same session, check that your agent also has an image-generation tool.
- **To explore the design first:** A regular chat can help with character ideas, prompts, and previews if it has an image tool. Without access to a Mac, it can't build or launch the macOS app.
- **Which model?** A lightweight coding model is usually enough for setup and packaging. If available, start with GPT-6 Luna at medium reasoning and switch to GPT-6.2 Sol at medium reasoning if you get stuck. For artwork, access to a suitable image tool matters more than the coding model.

### Starter prompt for an AI agent

Copy and paste this into your agent:

```text
Help me make a custom macOS desktop pet with DeskLoaf:
https://github.com/freakme83/deskloaf

Read SKILL.md and follow Route A. Start by asking for reference photos or a written description. Keep any photos out of Git and ask before sending them to an external service. Start with seated idle and walking in both directions; ask once whether I want optional stand-up and sit-down transitions. Show me the character design and a GIF for each animation, and wait for my approval at each stage. Then build a separate app without replacing an existing one. If you lack image generation or Mac access, tell me what you can complete and what you cannot.
```

## ☕ [Buy me a coffee](https://buymeacoffee.com/dizgioyunu)

If DeskLoaf made your desktop a little cozier, you can buy me a coffee to help cover the costs of building and maintaining it. DeskLoaf is free to use, and support is always optional.

## Feedback and contact

Questions, feedback, or bug reports? Email [dizgi.oyunu@gmail.com](mailto:dizgi.oyunu@gmail.com).

## Privacy and terms
Do not submit personal reference photos or videos to this repository. If using an external tool to generate artwork, check what it uploads and retains. DeskLoaf is provided as-is; back up custom character inputs before rebuilding.

**AI results and local access.** The DeskLoaf app runs locally without AI. If you use an AI tool to create a character, results depend on the tool, your inputs, and how you review the output. A close likeness or a usable animation isn't guaranteed. Review an agent's commands and permissions before letting it make changes on your Mac.

[MIT applies to the source code](LICENSE). [Yoko's visual assets are a separate free demo](LICENSE-ASSETS.md), not MIT-licensed artwork.
