# Left Holding

A 3D card game for 2–6 players, based on the classic shedding game known as Shithead / Palace.
Built with Godot 4 (.NET) and C#.

Current state: **greybox**. The full rules engine works and is tested. The 3D table is playable
against bots, with every model replaced by a labelled grey placeholder (see `docs/asset-manifest.md`).

## Setup

1. Install **Godot 4.7 .NET edition** (the ".NET" download, not the standard one).
2. Install the **.NET 8 SDK** or newer.
3. Install **Git LFS** (`git lfs install`). Images, models and audio are stored in LFS.
4. Open `LeftHolding.sln` in Rider.
5. In Godot: *Project Manager → Import →* pick `project.godot`.
   - *Editor → Editor Settings → Dotnet → Editor → External Editor:* JetBrains Rider.
6. Press **Build** in Godot (hammer icon, top right), then **Run** (F5).

If your Godot version isn't 4.7.1, change the `Sdk="Godot.NET.Sdk/4.7.1"` line in
`LeftHolding.csproj` to match it.

## Running the tests

```
dotnet test tests/LeftHolding.Core.Tests
```

Or use Rider's unit test runner. The tests don't need Godot.

## Layout

```
LeftHolding.sln
LeftHolding.csproj            Godot game project (presentation only)
project.godot
scenes/Main.tscn              Entry scene: main menu, then the game table (built in code)
scripts/                      Godot C#: GameDirector, CardView, TableLayout, HUD, placeholders
src/LeftHolding.Core/         Rules engine: pure C#, no Godot references
tests/LeftHolding.Core.Tests/ xUnit tests incl. bot-vs-bot soak tests
assets/                       Your models/textures/audio go here (Git LFS)
docs/asset-manifest.md        Every asset the game needs, with sizes and pivots
```

## Architecture in one paragraph

`LeftHolding.Core` holds the whole game. A `GameEngine` takes **actions** (`PlayCards`,
`PickUpPile`, `PlayFaceDown`, `ChooseFaceUp`), validates them, updates `GameState`, and returns
**events** (`CardsPlayed`, `PileBurned`, …). Bots and the UI only ever see a `PlayerView`, so hidden
cards stay hidden. That's also the shape multiplayer will need. The Godot side (`GameDirector`) asks
bots or the player for actions, feeds them to the engine, and animates the result. Rules are
tunable through `RuleSet` (deck size per player count, burn behaviour, 2-player Reverse, etc.).

## Rules as implemented

- Number cards 1–10 (no suits) plus four power cards, all playable on anything:
  **Reset** (pile value back to 0), **See-through** (transparent, value stays what's underneath),
  **Reverse** (flips direction, transparent; with 2 players: play again), **Burn** (clears the pile, go again).
- Play a card equal to or higher than the pile, or pick up the pile. Several cards of the same value
  can be played together. All copies of a value in a row burn the pile (4 in a row with a 52-card
  deck, 5 with 66, 6 with 76/80); adjustable on the setup screen (Off, or 4 up to that).
- Hands refill to 3 while the draw pile lasts. Then play your face-up cards, then flip face-down
  cards blind. A failed flip picks up the pile plus that card.
- The last player holding cards loses the round. A sentry turret hangs over the table and swivels to
  aim at whoever's turn it is; when the last player gets out it turns on the loser and shoots them.
- A match goes on round after round: the cards are reshuffled and the survivors play again (with the
  standard deck for the players left) until one player is left standing. The dead stay at the table.
- Deck scales with players: 52 cards for 2–3 players, 66 for 4, 76 for 5, 80 for 6. It can be
  raised (never lowered) on the setup screen.
