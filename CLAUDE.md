# Notes for Claude

- `src/LeftHolding.Core` must never reference Godot. All game rules live there; the Godot project only presents.
- Every state change goes through `GameEngine.Apply` and is described by events. Bots and any decision-making get `PlayerView`, never `GameState`. (The local greybox renderer reads `GameState` for card positions but only reveals faces the local seat may see; remote clients will need views/events only.)
- Add or update tests in `tests/LeftHolding.Core.Tests` for every rule change.
- **Never generate or commit art, textures, models, audio or marketing images.** The developer makes all assets by hand (Steam AI disclosure). Use labelled grey placeholders and add an entry to both `scripts/AssetManifest.cs` and `docs/asset-manifest.md`.
- Keep `src/.gdignore` and `tests/.gdignore` so Godot doesn't import those folders.
- C#: file-scoped namespaces, nullable enabled. Godot node classes must be `partial`.
