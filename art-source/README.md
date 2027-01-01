# Art sources

Original files that game assets are built from. Godot ignores this folder (`.gdignore`).
Big files (`.fbx`, `.blend`, `.psd`) go through Git LFS (see `.gitattributes`); Claude's
environment can't upload to LFS, so the developer commits those.

All made by the developer with **Meshy AI** (Pro plan: privately owned, no attribution needed;
AI-generated, so on the Steam AI disclosure list).

| Folder | What | Used by |
|---|---|---|
| `chipmunk_rigged/` | `Meshy_AI_Startled_Chipmunk_20261222_character_mixamo.fbx`: the startled low-poly (A-pose) rigged and skinned by Meshy (Mixamo-style skeleton). Also `..._animated_mixamo_Running.fbx` (not used). | `tools/blender/meshy_chipmunk.py` -> `assets/characters/chipmunk.glb` |
| `chipmunk_startled/` | `Meshy_AI_Startled_Chipmunk_20261222_texture.fbx` + textures: the same startled low-poly with its colour, normal, roughness maps. | `meshy_chipmunk.py`: colour + normal maps |
| `chipmunk_idles/` | `Meshy_AI_Startled_Chipmunk_20261222_animate{,_1,_2,_3}.fbx`: four Meshy idle animations on the same rig (Meshy's Idle_02, Idle_3, Idle_11, Idle_12). | `meshy_chipmunk.py` -> `idle_a`..`idle_d` |
| `chipmunk_cheerful/` | `Meshy_AI_Cheerful_Chipmunk_20261222_texture.fbx` + textures: cheerful low-poly (A-pose). | Not used yet (face morphs postponed) |
| `chipmunk_neutral/` | `..._generate_low_poly_1.fbx` (neutral low-poly, T-pose, no colour) and `texture/` (the same sculpt in high-poly with its colour texture). | Not used yet (face morphs postponed) |
| `chipmunk_meshy*/` | Earlier Meshy models (Cheerful, smile, startled high-poly). | Not used now |
| `tavern/` | `tavern.glb` + `tavern.tscn`: Meshy's Godot export of the tavern (room, embedded textures, lights, environment, 24 reference cameras). | `tools/blender/tavern.py` -> `assets/environment/tavern.glb`, `tavern_table.glb`, `scripts/TavernLayout.cs` |
| `menu/` | `background.png`, `chipmunk.png`, `title.png`: the developer's title screen art (AI image tool); `mockup.png`: the agreed layout. | `tools/textures/menu_art.py` -> `assets/ui/menu/` |
