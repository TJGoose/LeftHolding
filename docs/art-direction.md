# Left Holding — Art Direction (draft v0.1)

Status: **draft for approval.** Nothing here is final until the developer signs it off.

## The feel in one line

A sunny, squeaky-clean cartoon card game between cute chipmunks… right up until the last one left
holding cards gets a cannonball to the face.

## Pillars

1. **Happy first.** Bright, saturated, friendly. Round shapes, big eyes, bouncy motion, cheerful sounds.
   For almost the whole game nothing bad happens.
2. **Sudden slapstick gore at the end.** The contrast is the joke. The ending is quick, over the top and
   cartoony (bright red, splats, bits flying), never realistic or lingering.
3. **Readable at a glance.** The table, cards and cannon read clearly from the seated view; bold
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
- Small oval nose; puffy cheek pouches with a soft blush; small round ears.
- **Chipmunk stripes:** a dark stripe with light edging down the back and over the head; a light muzzle and belly.
- A short, bushy, upright tail.
- Expressions: big open smile (default), nervous grin, gulp, and a "dead" face (X-eyes) for the ending.

**Variants** (fur colour + accessory; names are placeholders)

| # | Name | Fur | Accessory |
|---|---|---|---|
| 1 | Chestnut | warm orange-brown | acorn-cap hat |
| 2 | Honey | golden yellow | red neckerchief |
| 3 | Cocoa | dark brown | round glasses |
| 4 | Peaches | peach / salmon | flower behind the ear |
| 5 | Pebble | soft grey | striped beanie |

## The table and room

A cosy den inside a hollow tree: warm wood walls, a **tree-stump table** with a polished top, mushroom
stools as seats, little hanging lights. Warm browns and greens with pops of red and yellow.

## The cannon (replaces the bomb)

- A chunky **toy-style cannon** (red barrel, gold bands, round wheels painted on as decoration) hangs
  from a **ceiling turret mount** above the middle of the table, on a short brass arm.
- It **swivels to aim at whoever's turn it is**, tilting down at them, with a little settle-wobble.
- **Tension:** a ratcheting *click-click* as it turns and a fuse that sizzles faster as the pile grows
  (replacing the beep). _(To confirm.)_
- **The ending:** it swings to the loser, the fuse burns down, then **BOOM**: muzzle flash, smoke ring,
  camera shake.

## The ending (gore)

- **Opponent loses:** cannonball to the face. Cartoon red splash, a few flying bits, the chipmunk goes
  stiff with X-eyes and topples off their stool. Everyone else freezes mid-smile for a beat.
- **You lose:** the cannon turns to your camera, BOOM, screen splatter that drips and fades.
- Bright cartoon red only, quick, no realism. _(Level to confirm.)_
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

- Tension sound: fuse sizzle + ratchet (proposed), or keep beeps?
- Gore level: as above, more, or less?
- Chipmunk names and accessories: keep, change?
- The player's own paws: show them holding the cards later?

## Previews

Preview renders live in `docs/previews/`, made by the scripts in `tools/blender/`.
