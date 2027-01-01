# Left Holding — notes for Claude

A 3D card game for 2–6 players (you vs computer opponents for now; online later), based on the
shedding game known as Shithead / Palace. Seated first-person at a round table, in the spirit of
Buckshot Roulette. The last player holding cards loses, and the ceiling turret shoots them. Art style:
cheerful cartoon chipmunks, gory cartoon ending (`docs/art-direction.md`).

Solo developer (software + CGI background). Claude writes the code and, when asked, makes assets too
(models, textures, card art, UI, simple sound effects); the developer may make some himself.

## Hard rules

- `src/LeftHolding.Core` must never reference Godot. All game rules live there; the Godot project only presents.
- Every state change goes through `GameEngine.Apply` and is described by events. Bots and any
  decision-making get `PlayerView`, never `GameState`. (The local renderer reads `GameState` for card
  positions but only reveals faces the local seat may see; remote clients will get views/events only.)
- Hidden cards are never drawn with their value (`CardView.SetState(revealed: false)` blanks the face),
  so no camera angle can reveal them. Keep it that way.
- Add or update tests in `tests/LeftHolding.Core.Tests` for every rule change.

## Assets

Claude may create assets (art, textures, models, card faces, UI, sound effects) **when the developer
asks for them**. Rules:

- **Track who made what.** Every asset in `docs/asset-manifest.md` records *Made by*: Claude, the
  developer, or a named third-party source. Anything Claude makes is AI-generated content that players
  see or hear, so it must be declared in Steam's AI disclosure ("pre-generated" content). Keep the
  manifest's *Steam AI disclosure* list current; it's what the store-page note is written from.
- **Follow the art direction.** Work from the developer's references / `docs/art-direction.md` once it
  exists. Don't start making final assets without an agreed direction; ask.
- **Make assets reproducibly.** Build them with scripts committed to the repo (e.g. Blender Python in
  `tools/blender/`, texture/card/audio generators in `tools/`), and commit both the script and the
  exported result (`.glb`, `.png`, `.wav`), so they can be tweaked and regenerated.
- **Look before you commit.** Render previews and check them (e.g. Blender renders, in-engine
  screenshots); share previews with the developer for anything visible.
- **Fit the slots.** Export to the paths, sizes, pivots and facing in the manifest (`.glb`, Y-up,
  fronts +Z, metres) so they replace the placeholders automatically. Keep poly counts and texture
  sizes modest (it's a small table scene).
- **Third-party material** (fonts, CC0 sounds/textures): only licences that allow commercial use
  (e.g. SIL OFL, CC0); record source and licence in the manifest. Never copy or imitate another
  game's assets (including Buckshot Roulette's), real brands, logos, or real people.
- **Placeholders stay the fallback.** Anything without a real asset still uses the labelled grey
  placeholder (or the plain code-generated tone for sounds). Add every new asset to both
  `scripts/AssetManifest.cs` and `docs/asset-manifest.md`.
- Exported assets (`.glb`, `.png`, `.wav`, fonts) are committed as **normal git files, not LFS** (decided
  2026-12-16: they are small, and Claude's environment can't upload to LFS). Keep them small: no huge
  textures, re-export only when something changed. Big source files (`.blend`, `.psd`...) stay in LFS.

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
- Assets: Blender can run inside Claude's workspace as a Python module (`pip install bpy`, Blender 5.x)
  when network access is available, for scripted modelling, rendering previews and `.glb` export.

## Layout

```
src/LeftHolding.Core/     Rules engine (pure C#)
  GameEngine.cs           Start / Validate / Apply / ViewFor; turn order, burns, finishing, turn limit
  RuleSet.cs              Tunables: deck per player count, DeckOptions, SameRankBurnLength, 2p Reverse, MaxTurns...
  Match.cs                Rounds until one player is left: eliminates each round's loser, deals survivors
  GameState.cs, PlayerView.cs, Actions.cs, Events.cs, PlayRules.cs, Moves.cs, Deck.cs, Card.cs
  Bots/SimpleBot.cs, Simulation.cs   Baseline bot; headless bot-vs-bot games
scripts/                  Godot (presentation)
  Main.cs                 App root: MainMenu -> SinglePlayerSetup / SettingsMenu -> GameTable
  MainMenu.cs             Title screen from the developer's art (scene, chipmunk, sign; assets/ui/menu/, made
                          game-ready by tools/textures/menu_art.py), pill buttons, quit + about
  MenuPanel.cs            Sub-menu screen: scene behind, wooden frame (tabbed, single or tall nine-patch) with title plaque,
                          close button, Content / TabColumn / BottomLeft / BottomRight for the screen to fill
  MenuSky.cs              Sky drawn in code (fallback when the menu art is missing)
  SinglePlayerSetup.cs, SettingsMenu.cs   Sub-menus in MenuPanel (Settings: General/Graphics/Audio/Controls)
  MenuStyle.cs            Shared cartoon look: BuildScreen (sky, title, cream card), CartoonTheme for all
                          controls, FancyButton/MenuButton, PillButton/RoundIconButton (title screen),
                          AddCharacter (posed chipmunks). Colour text with
                          MenuStyle.Colour, not Modulate (Modulate darkens the ink).
  GameTable.cs            3D scene: tavern, table, lights (TavernLayout + a table light), camera, HUD, director; Esc -> "Are you sure?"
  TavernLayout.cs         Generated by tools/blender/tavern.py: the tavern's lights, environment, turret mount
  GameDirector.cs         Match <-> table glue: turn loop, bots, input, card layout, turret, shots, reshuffles
  TableLayout.cs          All positions; table radius scales with player count; camera poses
  CardView.cs             Card: rounded slab built in code, face/back art (assets/cards/), selected/playable rim
  Turret.cs               Ceiling turret: swivels to the current player (servo + clicks), fires at the end
  ToonStyle.cs, Gore.cs   Cel shading/outlines (+ rim) for chipmunks and the bar; red splash
  Lighting.cs             Lighting setup: chipmunks on their own layer with their own key (front, above, to one
                          side) and rim light each; the card lamp skips them; room lights at 70%, cooler
                          ambient; AgX tone mapping, SSAO. F3 (dev key,
                          not in Settings) toggles the old lighting to compare (temporary)
  ChipmunkFace.cs         Expressions from the v5 face morphs: Happy (default), Grin (turret moved off), Worried
                          (picked up / watching a shot), Dead; ChipmunkBlinker.cs blinks now and then
  ChipmunkRig.cs          Chipmunk animations: Idle_Breathe/Idle_Alert chained at random, Play_Card (bots playing
                          cards), nervous_loop, lose
  Hud.cs, PowerPopup.cs, EventText.cs   HUD, buttons under the hand, power-card popups, log text
  SeatedCamera.cs         Seated view (right-drag look), Tab overhead view, F2 admin free-look above the table
                          (dev tool: right-drag 360, wheel for height; not in Settings), shake
  GameSettings.cs, InputActions.cs      Saved settings (user://settings.cfg), rebindable keys
  Placeholder.cs, AssetManifest.cs      Grey placeholders that swap for real assets by path
docs/asset-manifest.md    Every asset needed, with sizes, pivots, animations, who made it, Steam AI disclosure
docs/art-direction.md     Agreed style (Happy Tree Friends-like vibe, original designs)
tools/blender/            Blender Python: chipmunk_v5.py (the game chipmunk: the developer's v5 model; drops the card
                          prop, origin to the feet, outline, adds nervous_loop + lose; export|preview|front),
                          meshy_chipmunk.py (the previous chipmunk: the developer's Meshy model and
                          Meshy's rig; animations, outline, menu poses; export|preview|idles|menu),
                          tavern.py (the developer's Meshy tavern: decimate, shrink textures, scale, split the
                          table, add the pub furniture (FURNITURE), write TavernLayout.cs; export|preview|plan), chipmunk.py (old code-built chipmunks),
                          turret.py, environment.py (old tree bar and stump table; the mushroom stool), common.py, export_assets.py [characters|turret|environment],
                          render_previews.py, render_menu.py (menu logo + posed cast -> assets/ui/menu/)
tools/textures/, tools/audio/   Face decals, splatter, card art (cards.py), wood (wood.py), turret sounds (numpy)
assets/                   Exported .glb/.png/.wav (plain git); regenerate with tools/blender/export_assets.py
art-source/               Original sources (Meshy FBX + textures, the tavern); .gdignore'd; big files go through LFS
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
- A game is a **match** (`Match`): each round's loser is shot and eliminated, the cards are reshuffled
  and the survivors play a new round, until one player is left (the winner). Seat numbers never change:
  eliminated seats stay at the table (`PlayerState.IsEliminated`: dealt nothing, always out, never in
  the finish order). Round 1 uses the setup screen's deck; later rounds the standard deck for the players
  left. A chosen same-rank burn length longer than the round's deck allows becomes "all copies".
  The table never resizes during a match.
- The table sits in the tavern (Meshy's room, scaled so its table top is at 0.75 m); the table itself still
  scales with the player count. Single storey, low beamed ceiling (~2.5 m): the turret hangs from the ceiling
  above the table; the ceiling, bar canopy and chandelier are hidden in the Tab overhead view.
- The turret is presentation only: it aims at whoever's turn it is (servo whirr + clicks; nervous animation
  while targeted; a relieved grin when it moves off) and at each round's end turns on the loser and fires (opponent: red splash,
  head snaps back then slumps onto the table edge for the rest of the match, blood decal on the table;
  you: screen splatter, then you watch the bots play it out).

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
