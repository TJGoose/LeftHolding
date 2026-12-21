# Left Holding — Art Direction (draft v0.1)

Status: **draft for approval.** Nothing here is final until the developer signs it off.

## The feel in one line

A sunny, squeaky-clean cartoon card game between cute chipmunks… watched over by a very real-looking
ceiling gun turret, which shoots the last one left holding cards in the face.

## Pillars

1. **Happy first.** Bright, saturated, friendly. Round shapes, big eyes, bouncy motion, cheerful sounds.
   For almost the whole game nothing bad happens.
2. **Sudden slapstick gore at the end.** The contrast is the joke. The ending is quick, over the top and
   cartoony (bright red, splats, bits flying), never realistic or lingering.
3. **Readable at a glance.** The table, cards and turret read clearly from the seated view; bold
   outlines and flat colour help.

## Originality

The tone is inspired by cute-but-gory web cartoons; **the cast and every design are our own.**
No existing characters, lookalikes, logos or recognisable signature features from other shows or games.
When in doubt, push a design further toward real chipmunk anatomy and our own accessories.

## Rendering style

- **Flat cel shading:** 2–3 tone bands per colour, minimal texture detail; colours come from materials.
- **Bold dark outlines** around characters, cards and props (inverted-hull outlines; a Godot outline
  shader later).
- **Bright, warm lighting:** strong key light from the lantern, high ambient so shadows stay soft and colourful.
- **Low poly, smooth silhouettes:** characters ~3–6k triangles, props under 2k.

## Cast: the chipmunks

Up to 5 opponents (plus the player's own paws later). One shared body, told apart by fur colour and an accessory.

**Shared anatomy**
- Big round head (about half their height), small pear-shaped body, short arms and legs.
- Large round eyes: white with a big round dark pupil and a white highlight.
- Small oval nose; puffy cheek pouches with a soft blush painted flush on them (`tools/textures/blush.py`);
  small round ears.
- **Chipmunk stripes:** a dark stripe with light edging down the back and over the head; a light muzzle and belly.
- A short, bushy, upright tail.
- **Mouths are textures, not geometry.** The muzzle carries a mouth image; swapping the image changes the
  expression (cheap, easy to animate). Expressions: **happy** (open grin, default), **smile**,
  **nervous** (wobbly line), **shocked** ("O"), **dead** (flat line, tongue out) for the ending.
  Drawn by `tools/textures/mouths.py`. Eyes work the same way: the pupil and highlights are painted on the eye whites
  (`tools/textures/eyes.py`: **open**, and **dead** X-eyes for the ending), so pupils never poke out.

**Variants** (fur colour + accessory; names are placeholders)

| # | Name | Fur | Accessory |
|---|---|---|---|
| 1 | Chestnut | warm orange-brown | acorn-cap hat |
| 2 | Honey | golden yellow | red neckerchief |
| 3 | Cocoa | dark brown | round glasses |
| 4 | Peaches | peach / salmon | flower behind the ear |
| 5 | Pebble | soft grey | striped beanie |

## The table and room

A cosy bar inside a hollow tree, **The Nut House** (an original name): warm wood walls, a curved bar with
jars and bottles, knot-hole windows, fairy lights, a round rug, a **tree-stump table** with growth rings,
mushroom stools as seats, lanterns hanging from the branch the turret hangs from. Warm browns with pops
of red and yellow. (Built: `tools/blender/environment.py`.)

## The ceiling turret (replaced the bomb)

- An original, **realistic-looking military sentry turret** hanging from the ceiling over the middle of
  the table: heavy ceiling plate, hydraulic mast, geared swivel ring, yoke, an armoured receiver with a
  sloped front, a long barrel with a muzzle brake, a side ammo box with yellow/black hazard stripes and
  a sensor pod with a **glowing red eye**.
- **Deliberately not cartoony:** realistic metal materials, hard bevelled edges, no outlines. The
  clash with the cute cel-shaded chipmunks is the joke.
- It **swivels to aim at whoever's turn it is**, tilting down at them (three moving parts: mount,
  swivel, gun).
- **Tension:** servo whirr + ratchet clicks as it tracks. No beeps (decided).
- **The ending:** it locks onto the loser, red eye flaring, then fires: muzzle flash, camera shake.

## The ending (gore)

- **Opponent loses:** shot in the face by the turret. Cartoon red splash, a few flying bits, the chipmunk goes
  stiff with X-eyes and topples off their stool. Everyone else freezes mid-smile for a beat.
- **You lose:** the turret turns to your camera, BANG, screen splatter that drips and fades.
- Bright cartoon red only, quick, no realism. (This level agreed for now.)
- Steam: needs the violence/gore mature-content answers in the content survey.

## Cards

- Chunky rounded cards with a cream face and thick outline.
- Numbers 1–10 in a bubbly, rounded typeface; small acorn pips.
- Power cards with big friendly icons: **Reset** (swirl), **See-through** (magnifying glass),
  **Reverse** (two curly arrows), **Burn** (cartoon flame).
- Card back: a cheerful acorn pattern.
- Hidden-card face (CARD-FACE-HIDDEN): a frosted cartoon pattern.

## UI

- Rounded, bubbly display font and a friendly readable body font (SIL OFL licensed, e.g. Fredoka /
  Baloo 2 class), chosen and licensed before use.
- Wooden sign panels and leaf accents; sunny yellow highlights; the red for danger (Pick up pile).

## Audio palette

- Cards: soft paper flicks and slaps. UI: pops, boings, wooden clacks.
- Chipmunks: tiny squeaks and giggles (no words).
- Music (later): light ukulele / whistling / glockenspiel loop.
- Ending: a record-scratch silence, then BOOM and a wet cartoon splat.

## Open questions

- Settled: servo + clicks only (no beeps); gore level as above for now; names and accessories kept for now.
- The player's own paws: show them holding the cards later?

## Previews

Preview renders live in `docs/previews/`, made by the scripts in `tools/blender/`
(`chipmunk.py`, `turret.py`, `render_previews.py`).
