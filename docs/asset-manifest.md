# Asset Manifest

Every visual and audio asset the game needs, who made it, and what has to be declared to Steam.

Assets may be made by the developer, by Claude (on request), or come from a third-party library.
**Anything Claude makes is AI-generated content that players see or hear**, so it must be declared in
Steam's AI disclosure as pre-generated content. AI-assisted *code* doesn't need declaring (Steam's
January 2026 rules). Third-party assets must allow commercial use; note the source and licence.

When an asset moves past placeholder (🟨 or ✅), start its Notes with **Made by:** Claude / Developer /
*source (licence)*, and if Claude made it, add it to the Steam AI disclosure list at the end of this file.

Exported files are committed as normal git files (not LFS) and rebuilt by the scripts in `tools/`.
Regenerate all models and face textures with:

```
python tools/blender/export_assets.py      # needs: pip install bpy (Blender 5.x as a module), pillow
python tools/audio/turret_sounds.py        # needs: numpy
python tools/textures/splatter.py          # needs: pillow
```

## How placeholders work

3D assets are declared in `scripts/AssetManifest.cs`. At runtime, `Placeholder.Spawn()` checks
whether the file at **Path** exists:

- **Missing** → a grey block of **Placeholder size**, labelled with the ID and description.
- **Present** → your model is loaded instead. No code changes needed.

Units are metres. Godot is Y-up. Export from Blender as glTF binary (`.glb`) with **+Y Up** ticked
(the default). In this project, character and prop **fronts face +Z** (glTF/Godot "model front").

Status key: ⬜ placeholder · 🟨 in progress · ✅ final

## Environment

**The tavern** (ENV-ROOM, ENV-TABLE): **made by** the developer with **Meshy AI** (a complete Godot scene:
room, embedded textures, lights, 24 reference cameras; source in `art-source/tavern/`, LFS). **Made
game-ready by** Claude (`python3 tools/blender/tavern.py export`): reference cameras dropped, the four heavy
props (fireplace, chandelier, bar, barrel) cut to 15% of their triangles, textures at
most 1024 px JPEG, the whole room scaled by 0.84 so its table top is at the game's 0.75 m, with the table
centre at the origin (you sit on the south side, +Z, facing the door and the bar, with the fireplace behind you). Its lights and environment
go into `scripts/TavernLayout.cs` (generated; `GameTable` adds them plus one unseen light over the table).
Not cel-shaded: Meshy's own cartoon painting. Preview: `docs/previews/tavern.png`.

The older **tree bar** (`room.glb`, `table.glb`, `lamp.glb`; `tools/blender/environment.py`, made by Claude)
is no longer used in game; the files stay. The mushroom stools still are.

| ID | Path | Size | Notes | Status |
|---|---|---|---|---|
| ENV-ROOM | `assets/environment/tavern.glb` | ~10 × 10 m, ceiling ~2.5 m | The tavern (v6, single storey), everything but the table: plank floor, timber walls with leaded windows and a door (the window between the door and the bar replaced with plain wall, and the two lanterns beside the door removed, at the developer's request; `tavern.py` REMOVE/FILL), a low oak-beam ceiling with dark joists, an enclosed staircase up to a landing door, stone fireplace with a chipmunk crest on the south wall (behind your seat), bar counter and back bar under a timber canopy with three amber pendants, acorn barrel, wall lanterns, the red rug, and the wagon-wheel chandelier hanging low over the far side of the table. Plus the developer's pub furniture (`art-source/pub_furniture/`: green leather straight and corner banquettes, a rectangular oak table, round pedestal tables, burgundy chairs, green stools), set out by `tavern.py` (FURNITURE): a corner banquette in the north-west and one in the south-east (extended up the east wall with two straight pieces; the north-west one with one more under the stair landing), each with tables and chairs. The acorn barrel moved to the bar's west end and the two posts under the stair landing (with their plinths and braces) and the bar canopy's mid-air supports removed, at the developer's request (MOVE, CUTS). The ceiling, canopy and chandelier are grouped under `OverheadHidden` (hidden in the Tab overhead view). The turret hangs from the ceiling above the table centre. ~11 MB, 1024 px JPEG textures. | 🟨 |
| ENV-TABLE | `assets/environment/tavern_table.glb` | Ø1.9, 0.75 high | The tavern's round oak table on its own. **Authored at Ø1.9 m, playing surface at y = 0.75** (Meshy's 2.47 m table squeezed to fit), origin at floor centre; scaled in X/Z only by player count (2p Ø1.3 … 6p Ø1.9, `TableLayout.RadiusFor`). | 🟨 |
| ENV-LAMP | `assets/environment/lamp.glb` | 0.35 × 0.25 × 0.35 | **Not placed:** the tavern has its chandelier and lanterns. The table light is an unseen OmniLight3D in `GameTable.cs` at y = 1.97. | ⬜ |
| PROP-CHAIR | `assets/environment/chair.glb` | 0.45 × 0.9 × 0.45 | Your seat, 0.4 m beyond the table edge: the mushroom stool for now. Origin at floor centre, front +Z. | 🟨 |
| PROP-STOOL | `assets/environment/stool.glb` | Ø0.48, 0.45 high | Mushroom stool (cream stem, red cap, white spots) under each chipmunk, cap top at 0.45 m (`TableLayout.StoolHeight`). Origin at floor centre. | 🟨 |

## Props

| ID | Path | Placeholder size | Notes | Status |
|---|---|---|---|---|
| PROP-TURRET | `assets/props/turret.glb` | own placeholder in `Turret.cs` | **Made by:** Claude (`tools/blender/turret.py`, exported by `export_assets.py`). Original realistic sentry turret; origin at the hanging point, hung from the tavern's ceiling above the table centre, about 2.55 m up (`TavernLayout.TurretMount`). Exported at 0.6 scale (`TURRET_SCALE`, on the root node): ~0.41 m tall, ~0.25 m wide. Nodes: `TurretMount` > `TurretSwivel` (yaws) > `TurretGun` (pitches; pivot 0.28 m below the origin, barrel along +Z, muzzle ~0.43 m from the pivot). Realistic materials, no outline, no cel shading. ~11.7k tris. Hidden from the overhead view; casts no shadow. | 🟨 |
| VFX-MUZZLE-FLASH | (light, in code) | n/a | Orange OmniLight3D flash at the muzzle + recoil, in `Turret.Fire`. | 🟨 |
| VFX-SPLASH | (particles, in code) | n/a | Cartoon red blobs from the loser's face (`Gore.Splash`). | 🟨 |

## Characters

**Current chipmunk (Dec 2026): CHAR-CHIPMUNK, used at every seat.** The older code-built chipmunks below are
kept in the repo but no longer used in game.

| ID | Path | Placeholder size | Notes | Status |
|---|---|---|---|---|
| CHAR-CHIPMUNK | `assets/characters/chipmunk.glb` | ~0.5 × 0.91 × 0.4 | **v5 (Jan 2027). Model, textures, rig, skin, face morphs and the animations `Idle_Breathe`, `Idle_Alert`, `Play_Card` made by:** the developer (approved v5 package, AI-assisted; source and notes in `art-source/chipmunk_v5/`, LFS). 24-joint rig, ~32.5k triangles, relaxed Happy stance. Face morph targets on the face meshes: `Worried`, `OpenGrin`, `Dead` (X-eyes), `Blink`; Happy = all at 0 (`ChipmunkFace`: Happy by default, Grin just after the turret moves off, Worried after picking up the pile and while someone is shot, Dead when shot, blinks every few seconds). **Game preparation made by:** Claude (`tools/blender/chipmunk_v5.py export`): the card prop removed (the game moves its own cards), origin moved to between the feet, each eye's texture trimmed to a smooth eye shape with an even dark rim (a sliver of cream showed round the eyes and the drawn outline had gaps; outside is transparent), the smaller eye grown 4% to match the other, and both fitted inside the cream patches in the fur (13% smaller, 6 mm towards the nose, following the face's curve; before/after `docs/previews/chipmunk_v5_eyes.png`), the muzzle's and mouth's vertex colours baked into small textures (so they shade like the fur), the outline shell round the body, and two extra animations posed on top of the developer's stance: `nervous_loop` (turret on it) and `lose` (head snaps back, then flops forward; the game also tips the body 15° so the face lands on the table edge). `Play_Card` plays when a bot plays cards, at 1.5× (the cards fly to the pile as the paw lets go). Embedded PNG textures (body atlas, face art); 6.5 MB. Preview: `docs/previews/chipmunk_v5.png`. The previous Meshy chipmunk (`tools/blender/meshy_chipmunk.py`) is no longer used. | 🟨 |
| CHAR-CHIPMUNK-CHESTNUT | `assets/characters/chipmunk_chestnut.glb` | 0.45 × 1.0 × 0.4 | **Made by:** Claude (`tools/blender/chipmunk.py`). Seat 1. Acorn cap. | 🟨 |
| CHAR-CHIPMUNK-HONEY | `assets/characters/chipmunk_honey.glb` | 0.45 × 1.0 × 0.4 | **Made by:** Claude. Seat 2. Red neckerchief. | 🟨 |
| CHAR-CHIPMUNK-COCOA | `assets/characters/chipmunk_cocoa.glb` | 0.45 × 1.0 × 0.4 | **Made by:** Claude. Seat 3. Round glasses. | 🟨 |
| CHAR-CHIPMUNK-PEACHES | `assets/characters/chipmunk_peaches.glb` | 0.45 × 1.0 × 0.4 | **Made by:** Claude. Seat 4. Flower. | 🟨 |
| CHAR-CHIPMUNK-PEBBLE | `assets/characters/chipmunk_pebble.glb` | 0.45 × 1.0 × 0.4 | **Made by:** Claude. Seat 5. Striped beanie. | 🟨 |
| TEX-FACES | `assets/characters/textures/muzzle_{happy,smile,nervous,shocked,dead}.png`, `eye_{open,dead}.png`, `cheek_blush.png` | n/a | **Made by:** Claude (`tools/textures/mouths.py`, `eyes.py`, `blush.py`, baked by `export_assets.py`). Expressions are texture swaps (`ChipmunkFace.cs`) on the materials named `muzzle_*` and `eye_*`. | 🟨 |

Chipmunks: standing on a 0.45 m stool (PROP-STOOL), 0.4 m beyond the table edge, origin between the
feet, front +Z toward the table, ~1.0 m tall with a hat (the model has scale 0.9 on its root node), head
~0.53 m wide, face ~0.67 m above the feet (so ~1.12 m above the floor on the stool), ~7.6k tris each. Static
for now (no skeleton yet). In game `ToonStyle.cs` makes their materials cel-shaded and turns the
material named `Outline` (an inverted hull) into a flat dark outline, so keep those material names.
Faces: smile by default, nervous while the turret is on them, a big grin (happy) just after it moves off them, shocked when someone is shot, dead mouth +
X-eyes when they are shot.

Animations needed for the chipmunks later (names matter, code will call them):

| Animation | When |
|---|---|
| `idle_a`..`idle_d` | Idling (done: Meshy idles, chained in a random order) |
| `think` | Bot's turn, before acting |
| `play_card` | Plays from hand onto pile |
| `flip_card` | Blind face-down flip |
| `pick_up` | Takes the pile |
| `burn_react` | Pile burned |
| `win` | Gets out |
| `lose` | Left holding the cards: shot by the turret. Placeholder (whole model, tipping from the feet): snaps back from the hit, then slumps forward onto the table edge and stays there for the rest of the match (`GameDirector.SlumpDead`, `TableLayout.SlumpDegrees`). |

Hand attachment: add a `BoneAttachment3D` (or a named bone) called `hand_r` so held cards can parent to it later.

Later: first-person paws for the local player (`CHAR-HANDS`).

## Cards

**Made by:** Claude (`tools/textures/cards.py`, drawn with Pillow; numbers in Archivo Black, SIL OFL).
504 × 704 px each (drawn for a 63 × 88 mm card; in game cards are 10% bigger, `CardView.SizeScale`), corners rounded to match the card mesh (radius 4 mm = 32 px).
`CardView` builds a rounded slab in code: face art on top (+Y; the top of the image is the card's -Z
end, the far edge for its owner), the back underneath, a dark edge, and a yellow (selected) or green
(playable) rim just outside the edge. Cards in the row you're playing from that are too low for the
pile get a red cartoon X, updated on every player's turn, (drawn in code) and a slight grey tint. Paths are in `AssetManifest.CardFacePath` / `CardBackPath` /
`CardHiddenFacePath`. Without the art, the old grey slab with printed values is used.

| ID | Path | Notes | Status |
|---|---|---|---|
| CARD-FACE-1 … CARD-FACE-10 | `assets/cards/face_01.png` … `face_10.png` | Cream face, thick outline, big chunky number in a colour that runs from cool green (1) to hot red (10), corner indices, acorn pips. | 🟨 |
| CARD-FACE-RESET | `assets/cards/face_reset.png` | Yellow sunburst, blue circular arrow around a 0, name banner. | 🟨 |
| CARD-FACE-SEETHROUGH | `assets/cards/face_seethrough.png` | Magnifying glass over a card. | 🟨 |
| CARD-FACE-REVERSE | `assets/cards/face_reverse.png` | Two purple curved arrows. | 🟨 |
| CARD-FACE-BURN | `assets/cards/face_burn.png` | Cartoon flame (red/orange/yellow). | 🟨 |
| CARD-BACK | `assets/cards/back.png` | Red, cream inner border, grid of acorns, acorn badge in the middle. | 🟨 |
| CARD-FACE-HIDDEN | `assets/cards/face_hidden.png` | Frosted pale-blue stripes and a "?". Shown on the face side of any card you're not allowed to see (opponents' hands, face-down cards, draw/burn piles). The real value is never put on hidden cards. | 🟨 |

## Audio

Sounds should be played through the `Effects`, `Music` or `Ambience` bus (`GameSettings.Buses`) so the
volume sliders apply.

| ID | Path | Notes | Status |
|---|---|---|---|
| SFX-TURRET-SERVO | `assets/audio/turret_servo.wav` | **Made by:** Claude (`tools/audio/turret_sounds.py`, synthesised). 1.6 s low motor drone (~62 Hz) played while the turret turns and faded out when it stops; pitch varied ±5% each time. | 🟨 |
| SFX-TURRET-STOP | `assets/audio/turret_stop.wav` | **Made by:** Claude (same script). 0.6 s wind-down + heavy metal clunk when the turret arrives. | 🟨 |
| SFX-TURRET-CLICK | `assets/audio/turret_click.wav` | **Made by:** Claude (same script). 40 ms dull gear tick, 1–3 per move. | 🟨 |
| SFX-TURRET-SHOT | `assets/audio/turret_shot.wav` | **Made by:** Claude (same script). 1.3 s gunshot with a tail. | 🟨 |

Later:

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
| UI-MENU | `scripts/MainMenu.cs`, `scripts/MenuStyle.cs` | Title screen, laid out like the developer's mockup (`art-source/menu/mockup.png`): the scene (UI-MENU-BG, covers the window, crops at the edges), the chipmunk on the rock (UI-MENU-HERO, pops in), the sign top right (UI-MENU-SIGN, pops in), and pill buttons drawn in code (`MenuStyle.PillButton`: gold Single Player, navy Multi Player (disabled, "Coming soon") and Settings, with icons; grow + wobble on hover, sink when pressed). Bottom left: round quit and about buttons (about = a small credits panel). Everything placed as fractions of the window. Preview (approximate, drawn outside Godot): `docs/previews/menu.png`. | 🟨 |
| UI-MENU-BG | `assets/ui/menu/background.jpg` | **Made by:** the developer with an AI image tool (source `art-source/menu/background.png`). Treehouse, snowy mountain, pines, waterfall and lake, rock and fence. 1672×941 JPEG. | 🟨 |
| UI-MENU-HERO | `assets/ui/menu/chipmunk_hero.png` | **Made by:** the developer with an AI image tool (source `art-source/menu/chipmunk.png`). Hands-on-hips chipmunk, transparent, cropped by `tools/textures/menu_art.py` (839×1000). | 🟨 |
| UI-MENU-SIGN | `assets/ui/menu/title_sign.png` | **Made by:** the developer with an AI image tool (source `art-source/menu/title.png`). The "Left Holding" wooden sign with acorn and leaves, transparent, cropped (1200×611). | 🟨 |
| UI-MENU-PANES | `assets/ui/menu/pane_tabs.png`, `pane_single.png` | **Made by:** the developer with an AI image tool (sources `art-source/menu/pane_tabs.png`, `pane_single.png`, spare `plaque.png`; layout reference `settings_mockup.png`). Wooden frames with a blank title plaque: dark tab column + parchment (Settings), one big parchment (Single Player setup). Claude copied the leaves from the single frame onto the tabbed one, and cut the single frame into `frame_9.png` (corners and edges, drawn as a nine-patch at any shape) and `frame_plaque.png` (plaque and leaves) for the tall Single Player frame (`tools/textures/menu_art.py`). 1536×1024. | 🟨 |
| UI-MENU-ICONS | `assets/ui/menu/icons/{play,group,gear,power,info,back,reset,close,monitor,speaker,keyboard,cards,chevron_up,chevron_down}.png` | **Made by:** Claude (`tools/textures/menu_art.py`): plain white icons, 128 px, tinted in code. | 🟨 |
| UI-MENU-LOGO | `assets/ui/menu/logo.png` | **Made by:** Claude (`tools/blender/render_menu.py logo`). The old extruded "LEFT HOLDING" logo; no longer used (the sign replaces it). | ⬜ |
| UI-MENU-CAST | `assets/ui/menu/chipmunk_{chestnut_wave,honey_cheer,cocoa_cards,peaches_point,pebble_stack}.png` | **Rendered by:** Claude (`tools/blender/meshy_chipmunk.py menu`) from CHAR-CHIPMUNK (the developer's Meshy model, startled face): waving, cheering, holding a hand of cards, pointing at the title, nervously clutching a huge pile. Transparent, cropped. (File names are from the old cast so the menus pick them up unchanged.) | 🟨 |
| UI-FONT-TITLE | `assets/ui/fonts/ArchivoBlack-Regular.ttf` | **Third-party:** Archivo Black by the Archivo Black Project Authors, **SIL Open Font License 1.1** (`assets/ui/fonts/OFL-ArchivoBlack.txt`, keep it alongside). Logo, titles, buttons, tabs, headings. Not AI-generated. | ✅ |
| UI-FONT-BODY | `assets/ui/fonts/FiraSans-SemiBold.ttf` | **Third-party:** Fira Sans by The Mozilla Foundation and Telefonica S.A., **SIL Open Font License 1.1** (`assets/ui/fonts/OFL-FiraSans.txt`). Menu text (labels, notes, values). Not AI-generated. | ✅ |
| UI-SETUP | `scripts/MenuPanel.cs`, `scripts/SinglePlayerSetup.cs`, `scripts/SettingsMenu.cs`, `scripts/MenuStyle.cs` | Sub-menus laid out like the developer's settings mockup: the title screen's scene behind, a wooden frame (UI-MENU-PANES) with the screen's name and a gold icon on its plaque, a red close button on its corner, and pills under it (navy Back, green Reset Defaults). Single Player setup (laid out like the developer's `art-source/menu/setup_mockup.png`): a tall frame (the nine-patch), players 2–6, the advanced options in light boxes with the value in a cream box between − and +, and Start game / Back pills at the bottom of the parchment. Previews (approximate): `docs/previews/settings.png`, `single_player_setup.png`. Settings: General / Graphics / Audio / Controls tabs in the dark column (selected = gold), each setting a light rounded strip on the parchment. Other controls styled by `MenuStyle.CartoonTheme` (drop-downs, on/off pill switches, sliders, scroll bars, tooltips). | 🟨 |
| UI-SPLATTER | `assets/ui/splatter.png` | **Made by:** Claude (`tools/textures/splatter.py`). 1600×900 transparent cartoon red splats with drips; slaps onto the screen when you're shot, slides down and fades (`Hud.Splatter`). | 🟨 |
| UI-FONT | `assets/ui/` | Title and body fonts (check the licence allows commercial use). | ⬜ |
| UI-POPUP | `scripts/PowerPopup.cs` | Centre-screen power-card notice (title + one line, pops in and fades in ~1 s). Currently a dark rounded panel with amber text; could become per-card artwork/icons. | ⬜ |
| UI-HUD | `scripts/Hud.cs`, `scripts/GameLogPanel.cs` | In-game HUD. Currently a debug overlay, plus a collapsible game log panel in the bottom-left corner (header bar + arrow, closed by default). | ⬜ |

## Steam AI disclosure

Steam asks about AI-generated content players see or hear ("pre-generated" content). Everything below
was made by Claude (an AI) from the developer's direction, using scripts in `tools/`, and must be declared.
The store-page note is written from this list.

- 3D models: the chipmunk (`assets/characters/chipmunk.glb`): the developer's v5 model (AI-assisted;
  model, textures, rig, face morphs and its three animations); the `nervous_loop` and `lose` animations and
  the outline by Claude. Also the older
  code-built chipmunks (`assets/characters/chipmunk_<variant>.glb`, not used in game now) and the ceiling
  turret (`assets/props/turret.glb`).
- Textures: the old chipmunks' face textures (mouths, eyes, blush) in `assets/characters/textures/` (not used in game now).
- Environment: the tavern (`assets/environment/tavern.glb`, `tavern_table.glb`): generated by the developer
  with Meshy AI, optimised and scaled by Claude. Its pub furniture by the developer too (tool to confirm), placed by Claude. The mushroom stools by Claude. Also the older tree bar room
  and stump table by Claude (not used in game now).
- Card art: all number and power faces, the back and the hidden face (`assets/cards/`).
- UI art: the title screen's scene, chipmunk and "Left Holding" sign, and the sub-menus' wooden frames
  (`assets/ui/menu/background.jpg`, `chipmunk_hero.png`, `title_sign.png`, `pane_tabs.png`,
  `pane_single.png`): generated by the developer with an AI image tool. The screen
  splatter (`assets/ui/splatter.png`), the menu icons (`assets/ui/menu/icons/`) and the posed chipmunk
  images (`assets/ui/menu/chipmunk_*.png`, no longer shown) by Claude. (The sub-menus' sky and all
  buttons are drawn by code, and the fonts are third-party OFL fonts: neither is AI-generated art.)
- Sound effects: turret servo, stop, click and shot (`assets/audio/turret_*.wav`).
- Concept/preview renders in `docs/previews/` (not shipped in the game).

Suggested store wording (draft): "Some 3D models, textures and sound effects were created with the
help of AI tools under the developer's direction."
