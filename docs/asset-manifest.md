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

**Made by:** Claude (`tools/blender/environment.py`, textures from `tools/textures/wood.py`, exported by
`python3 tools/blender/export_assets.py environment`). The tree bar: inside a hollow tree, warm wood,
cel-shaded in game (`ToonStyle`), outlines on the props. Glowing parts (bulbs, lanterns, window sky) are
emissive and keep their glow. Previews: `docs/previews/tree_bar_seat.png`, `tree_bar_overview.png`.

| ID | Path | Size | Notes | Status |
|---|---|---|---|---|
| ENV-ROOM | `assets/environment/room.glb` | Ø8.4 m, walls 3.3 m, cone ceiling to 5 m | Nodes: **Room** (plank floor, bulging tree walls, ceiling, round red/yellow rug, curved bar on the far side (-Z in game) with jars, bottles and mugs, barrels, "THE NUT HOUSE" sign, two knot-hole windows with sky, fairy lights, bracket mushrooms, round door behind your seat), **Beam** (branch across the ceiling, bottom at y = 2.05: the turret hangs from it) and **Lanterns** (two, at x = ±0.8, glow at y = 1.8; `GameTable` adds warm lights there). Beam and Lanterns are hidden in the overhead view and cast no shadows. ~40k tris, 4 embedded 512 px textures, 1.6 MB. | 🟨 |
| ENV-TABLE | `assets/environment/table.glb` | Ø1.9, 0.75 high | Tree stump: bark sides flaring at the foot, growth rings on top (with a crack), seven roots. **Authored at Ø1.9 m, playing surface at y = 0.75**, origin at floor centre; scaled in X/Z only by player count (2p Ø1.3 … 6p Ø1.9, `TableLayout.RadiusFor`), roots stretch with it. ~4.4k tris. | 🟨 |
| ENV-LAMP | `assets/environment/lamp.glb` | 0.35 × 0.25 × 0.35 | **Not placed:** the turret hangs over the table centre and the room has lanterns. The main light is an OmniLight3D in `GameTable.cs` at y = 1.97, under the beam. | ⬜ |
| PROP-CHAIR | `assets/environment/chair.glb` | 0.45 × 0.9 × 0.45 | Your seat, 0.4 m beyond the table edge: the mushroom stool for now. Origin at floor centre, front +Z. | 🟨 |
| PROP-STOOL | `assets/environment/stool.glb` | Ø0.48, 0.45 high | Mushroom stool (cream stem, red cap, white spots) under each chipmunk, cap top at 0.45 m (`TableLayout.StoolHeight`). Origin at floor centre. | 🟨 |

## Props

| ID | Path | Placeholder size | Notes | Status |
|---|---|---|---|---|
| PROP-TURRET | `assets/props/turret.glb` | own placeholder in `Turret.cs` | **Made by:** Claude (`tools/blender/turret.py`, exported by `export_assets.py`). Original realistic sentry turret hanging over the table centre; origin at the ceiling point, hung at y = 2.05 (`TableLayout.TurretMount`). Exported at 0.6 scale (`TURRET_SCALE`, on the root node): ~0.41 m tall, ~0.25 m wide. Nodes: `TurretMount` > `TurretSwivel` (yaws) > `TurretGun` (pitches; pivot 0.28 m below the origin, barrel along +Z, muzzle ~0.43 m from the pivot). Realistic materials, no outline, no cel shading. ~11.7k tris. Hidden from the overhead view; casts no shadow. | 🟨 |
| VFX-MUZZLE-FLASH | (light, in code) | n/a | Orange OmniLight3D flash at the muzzle + recoil, in `Turret.Fire`. | 🟨 |
| VFX-SPLASH | (particles, in code) | n/a | Cartoon red blobs from the loser's face (`Gore.Splash`). | 🟨 |

## Characters

**Current chipmunk (Dec 2026): CHAR-CHIPMUNK, used at every seat.** The older code-built chipmunks below are
kept in the repo but no longer used in game.

| ID | Path | Placeholder size | Notes | Status |
|---|---|---|---|---|
| CHAR-CHIPMUNK | `assets/characters/chipmunk.glb` | ~0.45 × 0.91 × 0.4 | **Model, textures, rig and skin made by:** the developer with **Meshy AI** (Pro plan: privately owned, no attribution needed; AI-generated): three low-poly faces (startled A-pose, cheerful A-pose, neutral T-pose), the startled one rigged and skinned by Meshy (Mixamo-style skeleton, 39 bones incl. collarbones, ears and tail). Sources in `art-source/` (not committed: LFS). **Face morphs, dead eyes, animations, outline and assembly made by:** Claude (`tools/blender/meshy_chipmunk.py export`, faces by `tools/blender/chipmunk_faces.py`). Base = startled (its A-pose keeps Meshy's own shoulders and neck with the arms down); blend shapes `neutral` and `cheerful` (startled = both 0; any mix works) and `dead_eyes` (closed lids with an X). Bones renamed without `mixamorig:`. Expressions (`ChipmunkFace`): smile = neutral, happy = cheerful, nervous / shocked / dead = startled (+ dead_eyes). Animations (`ChipmunkRig`): `idle_loop`, `nervous_loop`, `lose` (head snaps back, then flops forward; the game also tips the body 15° so the face lands on the table edge). Standing: arms lowered from the A-pose and the head brought level (the startled sculpt looks up). Outline: a flipped shell with the same skin and blend shapes. Embedded: the neutral face + normal map (JPEG). ~5.2k vertices; 1.1 MB. | 🟨 |
| CHAR-CHIPMUNK-FACES | `assets/characters/chipmunk_faces/{startled,neutral,cheerful}.jpg`, `normal.png` | 1024 px | **Painted by:** the developer's Meshy models (AI-generated). **Moved onto the base's UVs by:** Claude (`chipmunk_faces.py`): each face's texture follows the same mapping as its blend shape, so paint and shape stay together; the mouth's colours come from a front view of the face; grey eye whites made white. `normal.png` is the startled normal map with the face flattened (shared by all faces). The game blends the three with the blend-shape weights (shader in `ChipmunkFace`). | 🟨 |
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
| `idle` | Default loop |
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
| UI-MENU | `scripts/MainMenu.cs`, `scripts/MenuSky.cs` | Title screen. Light-blue sky drawn in code (gradient, slowly turning sun rays, drifting clouds), the logo, the five chipmunks posed around it (pop in, then sway and bob), and chunky yellow buttons (`MenuStyle.FancyButton`: thick outline, block edge, grow + wobble on hover, sink when pressed). | 🟨 |
| UI-MENU-LOGO | `assets/ui/menu/logo.png` | **Made by:** Claude (`tools/blender/render_menu.py logo`). "LEFT HOLDING" in extruded Archivo Black letters, each tilted a little, orange depth layer, red cartoon drips off the O and N; outlines drawn in 2D from an object-ID render. 1151×611, shown 700 px wide. | 🟨 |
| UI-MENU-CAST | `assets/ui/menu/chipmunk_{chestnut_wave,honey_cheer,cocoa_cards,peaches_point,pebble_stack}.png` | **Rendered by:** Claude (`tools/blender/meshy_chipmunk.py menu`) from CHAR-CHIPMUNK (the developer's Meshy model): waving and cheering (cheerful face), holding a hand of cards and pointing at the title (neutral), nervously clutching a huge pile (startled). Transparent, cropped. (File names are from the old cast so the menus pick them up unchanged.) | 🟨 |
| UI-FONT-TITLE | `assets/ui/fonts/ArchivoBlack-Regular.ttf` | **Third-party:** Archivo Black by the Archivo Black Project Authors, **SIL Open Font License 1.1** (`assets/ui/fonts/OFL-ArchivoBlack.txt`, keep it alongside). Logo, titles, buttons, tabs, headings. Not AI-generated. | ✅ |
| UI-FONT-BODY | `assets/ui/fonts/FiraSans-SemiBold.ttf` | **Third-party:** Fira Sans by The Mozilla Foundation and Telefonica S.A., **SIL Open Font License 1.1** (`assets/ui/fonts/OFL-FiraSans.txt`). Menu text (labels, notes, values). Not AI-generated. | ✅ |
| UI-SETUP | `scripts/SinglePlayerSetup.cs`, `scripts/SettingsMenu.cs`, `scripts/MenuStyle.cs` | Sub-menus in the same cartoon style as the title screen: sky backdrop, chunky yellow title, cream card with a thick outline, block buttons, and `MenuStyle.CartoonTheme` styling every control (drop-downs, on/off pill switches, sliders with round knobs, tabs, scroll bars, tooltips). Switch/knob/arrow icons are drawn in code. Setup has Chestnut waving and Honey cheering; Settings has Cocoa and Peaches pointing at the card. | 🟨 |
| UI-SPLATTER | `assets/ui/splatter.png` | **Made by:** Claude (`tools/textures/splatter.py`). 1600×900 transparent cartoon red splats with drips; slaps onto the screen when you're shot, slides down and fades (`Hud.Splatter`). | 🟨 |
| UI-FONT | `assets/ui/` | Title and body fonts (check the licence allows commercial use). | ⬜ |
| UI-POPUP | `scripts/PowerPopup.cs` | Centre-screen power-card notice (title + one line, pops in and fades in ~1 s). Currently a dark rounded panel with amber text; could become per-card artwork/icons. | ⬜ |
| UI-HUD | `scripts/Hud.cs`, `scripts/GameLogPanel.cs` | In-game HUD. Currently a debug overlay, plus a collapsible game log panel in the bottom-left corner (header bar + arrow, closed by default). | ⬜ |

## Steam AI disclosure

Steam asks about AI-generated content players see or hear ("pre-generated" content). Everything below
was made by Claude (an AI) from the developer's direction, using scripts in `tools/`, and must be declared.
The store-page note is written from this list.

- 3D models: the chipmunk (`assets/characters/chipmunk.glb`) and its face textures
  (`assets/characters/chipmunk_faces/`): generated, textured, rigged and skinned by the developer with
  Meshy AI; face morphs, texture transfer, dead eyes, animations and outline by Claude. Also the older
  code-built chipmunks (`assets/characters/chipmunk_<variant>.glb`, not used in game now) and the ceiling
  turret (`assets/props/turret.glb`).
- Textures: the old chipmunks' face textures (mouths, eyes, blush) in `assets/characters/textures/` (not used in game now).
- Environment: the tree bar room (incl. its wood, rug and sign), the stump table and the mushroom
  stools (`assets/environment/`).
- Card art: all number and power faces, the back and the hidden face (`assets/cards/`).
- UI art: the screen splatter (`assets/ui/splatter.png`), the main-menu logo and the posed chipmunk
  images (`assets/ui/menu/`). (The menu's sky, clouds, rays and buttons are drawn by code, and the font
  is a third-party OFL font: neither is AI-generated art.)
- Sound effects: turret servo, stop, click and shot (`assets/audio/turret_*.wav`).
- Concept/preview renders in `docs/previews/` (not shipped in the game).

Suggested store wording (draft): "Some 3D models, textures and sound effects were created with the
help of AI tools under the developer's direction."
