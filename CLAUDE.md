# Left Holding — notes for Claude

A 3D card game for 2–6 players (you vs computer opponents for now; online later), based on the
shedding game known as Shithead / Palace. Seated first-person at a round table, in the spirit of
Buckshot Roulette. The last player holding cards loses, and is left holding the bomb.

Solo developer (software + CGI background). He makes **all** art and audio himself; Claude writes code.

## Hard rules

- **Never generate or commit art, textures, models, audio, fonts or marketing images.** Steam requires
  disclosure of AI-generated player-facing content; code is exempt. Use labelled grey placeholders
  (and, for sound, a plain tone generated in code) that are replaced automatically when the real file
  exists. Add every new asset to both `scripts/AssetManifest.cs` and `docs/asset-manifest.md`.
- `src/LeftHolding.Core` must never reference Godot. All game rules live there; the Godot project only presents.
- Every state change goes through `GameEngine.Apply` and is described by events. Bots and any
  decision-making get `PlayerView`, never `GameState`. (The local renderer reads `GameState` for card
  positions but only reveals faces the local seat may see; remote clients will get views/events only.)
- Hidden cards are never drawn with their value (`CardView.SetState(revealed: false)` blanks the face),
  so no camera angle can reveal them. Keep it that way.
- Add or update tests in `tests/LeftHolding.Core.Tests` for every rule change.

## Workflow

**Developer preference: every change goes in a pull request on a new branch made from the latest
`main`, and he gets a link to it.** Never commit straight to `main`.

- Start from the latest `main`: `git fetch origin main`, then branch from it. One branch per feature.
- Push the branch and give him the link: open the PR with `gh pr create` if it's authenticated and
  send its URL; otherwise send the compare link
  (`https://github.com/TJGoose/LeftHolding/compare/main...<branch>`) for him to open it. He merges.
- If he asks for changes to a branch that isn't merged yet, commit to that same branch (same PR).
  If it was merged in the meantime, put the change on a fresh branch from `main`.
- Claude's cloud environment usually has **no .NET SDK or Godot and no network for installs**, so code
  can't be compiled or run there. Write carefully, say it's unbuilt, and ask for compiler errors or
  screenshots. The developer builds in Rider / Godot on Windows.
- When reviewing his PRs, check that new files were actually committed (a missing `git add` has
  happened before) and that Godot's `*.cs.uid` files come along with new scripts.
- Ask before big or ambiguous features; he likes a short "here's how I read it, here are the choices"
  first. Small, clear requests: just do them.

## Tech

- Godot **4.7 .NET** (`LeftHolding.csproj` pins `Godot.NET.Sdk/4.7.0`; match the installed editor), C# / .NET 8, Rider.
- `LeftHolding.sln` = Godot game project (repo root) + `src/LeftHolding.Core` + `tests/LeftHolding.Core.Tests` (xUnit).
- `src/` and `tests/` have `.gdignore` so Godot doesn't import them; the game csproj excludes them from compilation.
- Tests: `dotnet test tests/LeftHolding.Core.Tests` (no Godot needed).

## Layout

```
src/LeftHolding.Core/     Rules engine (pure C#)
  GameEngine.cs           Start / Validate / Apply / ViewFor; turn order, burns, finishing, turn limit
  RuleSet.cs              Tunables: deck per player count, DeckOptions, SameRankBurnLength, 2p Reverse, MaxTurns...
  GameState.cs, PlayerView.cs, Actions.cs, Events.cs, PlayRules.cs, Moves.cs, Deck.cs, Card.cs
  Bots/SimpleBot.cs, Simulation.cs   Baseline bot; headless bot-vs-bot games
scripts/                  Godot (presentation)
  Main.cs                 App root: MainMenu -> SinglePlayerSetup / SettingsMenu -> GameTable
  MainMenu.cs, SinglePlayerSetup.cs, SettingsMenu.cs, MenuStyle.cs   Menu screens (built in code)
  GameTable.cs            3D scene: room, table, lamp, camera, HUD, director; Esc -> "Are you sure?"
  GameDirector.cs         Engine <-> table glue: turn loop, bots, input, card layout, bomb, explosion
  TableLayout.cs          All positions; table radius scales with player count; camera poses
  CardView.cs, Bomb.cs    Card slab; the bomb (sphere placeholder, beeping, arc moves)
  Hud.cs, PowerPopup.cs, EventText.cs   HUD, buttons under the hand, power-card popups, log text
  SeatedCamera.cs         Seated view (right-drag look), Tab overhead view, shake
  GameSettings.cs, InputActions.cs      Saved settings (user://settings.cfg), rebindable keys
  Placeholder.cs, AssetManifest.cs      Grey placeholders that swap for real assets by path
docs/asset-manifest.md    Every asset needed, with sizes, pivots, animations
```

The claude.ai Project ("Left Holding") holds the original rules write-up, the architecture doc,
the deck proposal and the Python balancing sim.

## Rules (as implemented)

- Numbers 1–10 (no suits) + four power cards, all playable on anything: Reset (pile value 0),
  See-through (transparent), Reverse (flip direction; 2 players: play again), Burn (clear pile, go again).
- Play ≥ pile value, or pick up the pile (only when nothing is playable, by default). Same-value cards
  can be played together. All copies of a value in a row burn the pile (adjustable: Off or 4..copies).
- Hand refills to 3 while the draw pile lasts; then face-up cards; then face-down cards blind.
- Deck per players: 52 (2–3), 66 (4), 76 (5), 80 (6); can be raised on the setup screen, never lowered.
- The bomb is presentation only: it sits with whoever's turn it is (at the end, the last player out
  passes it to the one left holding cards), beeps faster as the
  pile grows (the rate never drops: it follows the biggest pile so far, so pickups/burns don't slow it;
  silent only before the first card), and explodes on the loser.

## UI / Godot conventions

- Screens and HUD are built in code, not .tscn files. Node classes must be `partial`.
- Settings: read from `GameSettings`; nodes that care subscribe to `GameSettings.Changed` and
  **unsubscribe in `_ExitTree`** (it's a static event).
- Keys: named actions in `InputActions` with physical keycodes (rebindable in Settings). In-game buttons
  use `FocusMode = None` so Space/Tab don't press them.
- Game timing uses game-time timers (`CreateTimer(seconds, processAlways: false)`) so pausing works;
  bot delays scale with `GameSettings.SpeedFactor`; bots wait for power popups to be read.
- Turn loops are `async` with a generation counter; check it after every await (new game / quit).
- Hover focus: `GameDirector` ray-casts under the mouse every physics frame. Focusable: your raised hand,
  any face-up card (opponents' zoom more), your face-down row when playing from it, and the play pile
  (its top 4 cards fan out; an invisible `PileHoverZone` keeps the fan open). Focused poses come from
  `TableLayout`; `CardView.SetFocused` enlarges the click area so lifting doesn't flicker. Hover is
  local only and never goes through the engine, so other players will never see it.

## Godot gotchas we've hit

- `Environment` is ambiguous with `System.Environment`: write `Godot.Environment`.
- Centring a control with a preset before it has a size leaves its top-left at the centre. Set anchors,
  offsets and `GrowDirection.Both` explicitly (see `Hud.CentreOnScreen`).
- `SetAnchorsAndOffsetsPreset`, not `SetAnchorsPreset`, when you want a control to fill its parent.
- Physics ray casts must run in `_PhysicsProcess` (clicks are queued and handled there).
- `Label3D` casts shadows by default; card labels turn it off.
- A container's `Visible` doesn't make hidden children visible; check both.
- Space and Tab are also GUI focus keys; see the FocusMode note above.
