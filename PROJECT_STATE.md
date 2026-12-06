# DeskLoaf project state

DeskLoaf is a macOS AppKit desktop pet. This source tree includes a runnable Yoko demo and a character-independent production and packaging workflow. See [the app quick start](README.md#try-yoko) or [production skill](SKILL.md).

- Minimum runtime: seated idle and walks in both directions. Optional animation support is documented in the [runtime guide](docs/SPRITE_PROCESSING.md#runtime-package-and-build).
- Separate character bundles have separate preferences. The default bundle uses Yoko and its existing identity.
- Builds target macOS 13 or newer and use the current Mac architecture. No signed-and-notarized download or Windows/Linux desktop app is included.
- See [app verification](app/README.md#verification) for native and sprite regression checks.
