# v1 decisions

- Build a native macOS application with no LLM dependency at runtime.
- Keep the runtime engine independent of any specific pet. Load animation and character data externally.
- Use seated idle as the central behavioral state. Route sleep to walk through waking to seated idle. Use stand/sit transitions when the [runtime supplies the complete set](SPRITE_PROCESSING.md#runtime-package-and-build).
- Use horizontal mirroring for left-facing walking. Yoko’s asymmetric markings will flip with the image.
- Reverse stand-up for sitting down and reverse lie-down for waking as appropriate.
- Target approximately 10 FPS for walking. Use slow, randomized seated blinks and gentle breathing during sleep.
- Play P08 as a seated, low-amplitude expressive one-shot. It begins and ends on the exact neutral seated idle frame. The behavior can run from seated idle and return directly to seated idle without a transition state.
- Keep the repository private. Defer selection of software and asset licenses.
