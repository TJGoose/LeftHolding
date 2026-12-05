# Asset Manifest

Every visual and audio asset the game needs. **All shipped assets are hand-made** (no generative AI),
so the Steam store page needs no AI-content disclosure. Code was written with AI assistance, which
Steam's January 2026 rules don't require disclosing.

## How placeholders work

3D assets are declared in `scripts/AssetManifest.cs`. At runtime, `Placeholder.Spawn()` checks
whether the file at **Path** exists:

- **Missing** → a grey block of **Placeholder size**, labelled with the ID and description.
- **Present** → your model is loaded instead. No code changes needed.

Units are metres. Godot is Y-up. Export from Blender as glTF binary (`.glb`) with **+Y Up** ticked
(the default). In this project, character and prop **fronts face +Z** (glTF/Godot "model front").

Status key: ⬜ placeholder · 🟨 in progress · ✅ final

## Environment

| ID | Path | Placeholder size (W×H×D) | Notes | Status |
|---|---|---|---|---|
| ENV-ROOM | `assets/environment/room.glb` | 8 × 0.02 × 8 | Floor/walls. Origin at floor centre, under the table. | ⬜ |
| ENV-TABLE | `assets/environment/table.glb` | Ø1.9, 0.75 high (cylinder) | Round table. **Author it at Ø1.9 m with the playing surface at y = 0.75.** Origin at floor centre. At runtime it's scaled in X/Z only, by player count: 2p Ø1.3, 3p Ø1.4, 4p Ø1.6, 5p Ø1.8, 6p Ø1.9 (`TableLayout.RadiusFor`). Keep details that would look wrong stretched (e.g. a central pedestal) roughly round, or we can switch to one model per size later. | ⬜ |
| ENV-LAMP | `assets/environment/lamp.glb` | 0.35 × 0.25 × 0.35 | Hangs over table centre. Origin at bottom of shade; placed at y = 1.9. The light itself is an OmniLight3D in `Main.cs`. | ⬜ |
| PROP-CHAIR | `assets/environment/chair.glb` | 0.45 × 0.9 × 0.45 | One per seat, 0.4 m beyond the table edge. Origin at floor centre, front +Z. | ⬜ |

## Characters

| ID | Path | Placeholder size | Notes | Status |
|---|---|---|---|---|
| CHAR-OPPONENT | `assets/characters/opponent.glb` | 0.5 × 1.25 × 0.4 | Seated opponent, placed 0.25 m beyond the table edge (1–5 of them). Origin at floor between feet, front +Z toward table. Needs a Skeleton3D + AnimationPlayer. | ⬜ |

Animations needed for CHAR-OPPONENT (names matter, code will call them):

| Animation | When |
|---|---|
| `idle` | Default loop |
| `think` | Bot's turn, before acting |
| `play_card` | Plays from hand onto pile |
| `flip_card` | Blind face-down flip |
| `pick_up` | Takes the pile |
| `burn_react` | Pile burned |
| `win` | Gets out |
| `lose` | Left holding the cards |

Hand attachment: add a `BoneAttachment3D` (or a named bone) called `hand_r` so held cards can parent to it later.

Later: variants (`opponent_a.glb`, `opponent_b.glb` …) so seats look different, and first-person hands for the local player (`CHAR-HANDS`).

## Cards

Cards are currently grey slabs with the value printed on them (`scripts/CardView.cs`).
Physical size: **63 × 88 mm** (standard poker), 2 mm thick placeholder.

| ID | Path | Notes | Status |
|---|---|---|---|
| CARD-FACE-1 … CARD-FACE-10 | `assets/cards/face_01.png` … `face_10.png` | Number faces. No suits. Suggested 630 × 880 px. | ⬜ |
| CARD-FACE-RESET | `assets/cards/face_reset.png` | Power card | ⬜ |
| CARD-FACE-SEETHROUGH | `assets/cards/face_seethrough.png` | Power card | ⬜ |
| CARD-FACE-REVERSE | `assets/cards/face_reverse.png` | Power card | ⬜ |
| CARD-FACE-BURN | `assets/cards/face_burn.png` | Power card | ⬜ |
| CARD-BACK | `assets/cards/back.png` | Shared back | ⬜ |
| CARD-FACE-HIDDEN | `assets/cards/face_hidden.png` | Shown on the face side of any card you're not allowed to see (opponents' hands, face-down cards, draw/burn piles), e.g. a frosted/blurred design. Purely decorative: the real value is never rendered on hidden cards. | ⬜ |
| CARD-MESH (optional) | `assets/cards/card.glb` | Rounded-corner card mesh, if wanted. UVs: top face = face texture, bottom = back. | ⬜ |

(Card textures aren't wired up yet; `CardView` will load these paths in the art-pass milestone.)

## Audio (later)

| ID | Notes |
|---|---|
| SFX-CARD-PLAY | Card slap on table |
| SFX-CARD-DRAW | Card slide |
| SFX-SHUFFLE | Shuffle/deal |
| SFX-PICKUP | Scooping up the pile |
| SFX-BURN | Burn |
| SFX-REVERSE | Reverse |
| MUS-AMBIENT | Background loop |

## UI

| ID | Where | Notes | Status |
|---|---|---|---|
| UI-MENU | `scripts/MainMenu.cs` | Title screen. Currently a flat grey background, plain "LEFT HOLDING" text and default Godot buttons (Single Player, Multi Player, Settings). Needs: background (or a 3D menu scene), logo/title art, button style. | ⬜ |
| UI-SETUP | `scripts/SinglePlayerSetup.cs` | Single-player setup screen (player count 2–6, deck size stepper with contents and estimated game length, Start game, Back). Same placeholder look as the menu, shared via `scripts/MenuStyle.cs`. | ⬜ |
| UI-FONT | `assets/ui/` | Title and body fonts (check the licence allows commercial use). | ⬜ |
| UI-POPUP | `scripts/PowerPopup.cs` | Centre-screen power-card notice (title + one line, pops in and fades in ~1 s). Currently a dark rounded panel with amber text; could become per-card artwork/icons. | ⬜ |
| UI-HUD | `scripts/Hud.cs` | In-game HUD. Currently a debug overlay. | ⬜ |
