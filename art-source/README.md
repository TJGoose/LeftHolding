# Art sources

Original files that game assets are built from. Godot ignores this folder (`.gdignore`).
Big files (`.fbx`, `.blend`, `.psd`) go through Git LFS (see `.gitattributes`); Claude's
environment can't upload to LFS, so the developer commits those.

All made by the developer with **Meshy AI** (Pro plan: privately owned, no attribution needed;
AI-generated, so on the Steam AI disclosure list).

| Folder | What | Used by |
|---|---|---|
| `chipmunk_rigged/` | `Meshy_AI_Startled_Chipmunk_20261222_character_mixamo.fbx`: the startled low-poly (A-pose) rigged and skinned by Meshy (Mixamo-style skeleton). Also `..._animated_mixamo_Running.fbx` (not used). | `tools/blender/meshy_chipmunk.py` -> `assets/characters/chipmunk.glb` (the base) |
| `chipmunk_startled/` | `Meshy_AI_Startled_Chipmunk_20261222_texture.fbx` + textures: the same startled low-poly with its colour, normal, roughness maps. | `chipmunk_faces.py`: startled face, normal map |
| `chipmunk_cheerful/` | `Meshy_AI_Cheerful_Chipmunk_20261222_texture.fbx` + textures: cheerful low-poly (A-pose). | `chipmunk_faces.py`: cheerful face |
| `chipmunk_neutral/` | `..._generate_low_poly_1.fbx` (neutral low-poly, T-pose, no colour) and `texture/` (the same sculpt in high-poly with its colour texture). | `chipmunk_faces.py`: neutral face (from `texture/`) |
| `chipmunk_meshy*/` | Earlier Meshy models (Cheerful, smile, startled high-poly). | Not used now |
