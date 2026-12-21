"""Shared helpers for Left Holding asset scripts (Blender 5.x, run headless via the `bpy` module).

Look: cel-shaded flat colours (Toon BSDF + a little emission so colours stay bright) and bold dark
outlines made with an inverted hull (Solidify + a backface-only outline material, works in Cycles).

Blender axes: Z up, characters face -Y. glTF export converts to Godot's Y-up with fronts on +Z.
"""
import math

import bpy  # must come first: it makes bmesh / mathutils importable
import bmesh
from mathutils import Vector

OUTLINE_NAME = "Outline"

# Export mode (tools/blender/export_assets.py): materials become plain Principled BSDFs that glTF can
# carry (base colour, or a baked texture for the painted-on faces). The game applies its own cel
# shading and outline material in code, by material name.
EXPORT = {"enabled": False, "texture_dir": None, "detail": 1.0}


def _detail(count, minimum):
    """Scales mesh density for export (EXPORT['detail'], e.g. 0.35) to stay in the poly budget."""
    return max(minimum, int(round(count * EXPORT["detail"])))


def _plain_material(name, colour_rgba, roughness=0.9, metallic=0.0, image=None):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = colour_rgba
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if image is not None:
        tex = mat.node_tree.nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(str(image), check_existing=True)
        mat.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    mat.diffuse_color = colour_rgba
    return mat


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def hex_colour(value: str, alpha: float = 1.0):
    value = value.lstrip("#")
    r, g, b = (int(value[i:i + 2], 16) / 255.0 for i in (0, 2, 4))
    # sRGB -> linear
    lin = [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in (r, g, b)]
    return (*lin, alpha)


def toon_material(name: str, colour: str, glow: float = 0.6):
    """Cel-shaded material: Toon diffuse (hard light/shadow bands) mixed with flat emission."""
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    if EXPORT["enabled"]:
        return _plain_material(name, hex_colour(colour))
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    nodes.clear()
    out = nodes.new("ShaderNodeOutputMaterial")
    toon = nodes.new("ShaderNodeBsdfToon")
    toon.component = "DIFFUSE"
    toon.inputs["Size"].default_value = 0.7
    toon.inputs["Smooth"].default_value = 0.04
    toon.inputs["Color"].default_value = hex_colour(colour)
    emit = nodes.new("ShaderNodeEmission")
    emit.inputs["Color"].default_value = hex_colour(colour)
    emit.inputs["Strength"].default_value = 1.0
    mix = nodes.new("ShaderNodeMixShader")
    mix.inputs["Fac"].default_value = glow
    links.new(toon.outputs["BSDF"], mix.inputs[1])
    links.new(emit.outputs["Emission"], mix.inputs[2])
    links.new(mix.outputs["Shader"], out.inputs["Surface"])
    mat.diffuse_color = hex_colour(colour)  # also used as the glTF base colour fallback
    return mat


def metal_material(name: str, colour: str, metallic: float = 0.85, roughness: float = 0.45,
                   emission: str | None = None, emission_strength: float = 4.0):
    """Realistic (non-toon) material for the turret: deliberately clashes with the cartoon world."""
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = hex_colour(colour)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    if emission is not None:
        bsdf.inputs["Emission Color"].default_value = hex_colour(emission)
        bsdf.inputs["Emission Strength"].default_value = emission_strength
    mat.diffuse_color = hex_colour(colour)
    return mat


def hazard_material(name="hazard_stripes", scale=14.0):
    """Yellow/black diagonal warning stripes (procedural, from object coordinates)."""
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    bsdf = nodes.get("Principled BSDF")
    bsdf.inputs["Roughness"].default_value = 0.55
    coords = nodes.new("ShaderNodeTexCoord")
    wave = nodes.new("ShaderNodeTexWave")
    wave.wave_type = "BANDS"
    wave.bands_direction = "DIAGONAL"
    wave.inputs["Scale"].default_value = scale
    ramp = nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.interpolation = "CONSTANT"
    ramp.color_ramp.elements[0].color = hex_colour("1b1b1b")
    ramp.color_ramp.elements[1].position = 0.5
    ramp.color_ramp.elements[1].color = hex_colour("f2c230")
    links.new(coords.outputs["Object"], wave.inputs["Vector"])
    links.new(wave.outputs["Fac"], ramp.inputs["Fac"])
    links.new(ramp.outputs["Color"], bsdf.inputs["Base Color"])
    mat.diffuse_color = hex_colour("f2c230")
    return mat


def box(name, size, location=(0, 0, 0), material=None, rotation=(0, 0, 0), bevel=0.006,
        slope_front_top=0.0):
    """Bevelled box. `slope_front_top` pulls the top-front edge back (in metres) for an angled,
    armoured look. Front is -Y."""
    sx, sy, sz = size
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= sx
        v.co.y *= sy
        v.co.z *= sz
        if slope_front_top and v.co.y < 0 and v.co.z > 0:
            v.co.y += slope_front_top
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    if material is not None:
        mesh.materials.append(material)
    obj.location = location
    obj.rotation_euler = rotation
    if bevel:
        mod = obj.modifiers.new("Bevel", "BEVEL")
        mod.width = bevel
        mod.segments = 2
        mod.limit_method = "ANGLE"
    return obj


def apply_modifiers(objects):
    for obj in objects:
        bpy.context.view_layer.objects.active = obj
        for mod in list(obj.modifiers):
            bpy.ops.object.modifier_apply(modifier=mod.name)


def decal_material(name: str, base_hex: str, image_path, glow: float = 0.85):
    """Toon material whose colour is `base_hex` with an RGBA image laid over it by the image's alpha
    (uses the mesh's UV map). Used for the chipmunk muzzle + mouth expression texture."""
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    if EXPORT["enabled"]:
        baked = bake_decal(name, base_hex, image_path)
        return _plain_material(name, hex_colour(base_hex), image=baked)
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    nodes.clear()
    out = nodes.new("ShaderNodeOutputMaterial")
    tex = nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(str(image_path))
    tex.extension = "CLIP"
    mix_rgb = nodes.new("ShaderNodeMix")
    mix_rgb.data_type = "RGBA"
    mix_rgb.inputs["A"].default_value = hex_colour(base_hex)
    links.new(tex.outputs["Alpha"], mix_rgb.inputs["Factor"])
    links.new(tex.outputs["Color"], mix_rgb.inputs["B"])
    toon = nodes.new("ShaderNodeBsdfToon")
    toon.component = "DIFFUSE"
    toon.inputs["Size"].default_value = 0.7
    toon.inputs["Smooth"].default_value = 0.04
    emit = nodes.new("ShaderNodeEmission")
    mix = nodes.new("ShaderNodeMixShader")
    mix.inputs["Fac"].default_value = glow
    links.new(mix_rgb.outputs["Result"], toon.inputs["Color"])
    links.new(mix_rgb.outputs["Result"], emit.inputs["Color"])
    links.new(toon.outputs["BSDF"], mix.inputs[1])
    links.new(emit.outputs["Emission"], mix.inputs[2])
    links.new(mix.outputs["Shader"], out.inputs["Surface"])
    mat.diffuse_color = hex_colour(base_hex)
    return mat


def bake_decal(name, base_hex, image_path, out_dir=None):
    """Flattens a decal image onto its solid base colour -> opaque PNG (what the game uses)."""
    from pathlib import Path

    from PIL import Image
    out_dir = Path(out_dir or EXPORT["texture_dir"])
    out_dir.mkdir(parents=True, exist_ok=True)
    decal = Image.open(image_path).convert("RGBA")
    base = Image.new("RGBA", decal.size, tuple(int(base_hex[i:i + 2], 16) for i in (0, 2, 4)) + (255,))
    base.alpha_composite(decal)
    out = out_dir / f"{name}.png"
    base.convert("RGB").save(out)
    return out


def export_glb(path, objects=None):
    """Exports the scene (or the given objects and their children) to a binary glTF: Y up,
    modifiers applied (so the outline hull is included), materials and baked textures embedded."""
    bpy.ops.object.select_all(action="DESELECT")
    if objects:
        for obj in objects:
            obj.select_set(True)
            for child in obj.children_recursive:
                child.select_set(True)
    bpy.ops.export_scene.gltf(
        filepath=str(path),
        export_format="GLB",
        use_selection=bool(objects),
        export_apply=True,
        export_yup=True,
        export_materials="EXPORT",
    )


def front_project_uvs(obj):
    """UVs as a straight front projection of the unit sphere: u = 0.5 + x/2, v = 0.5 + z/2
    (call before scaling is applied, i.e. right after `sphere()`)."""
    mesh = obj.data
    uv = mesh.uv_layers.new(name="UVMap")
    for loop in mesh.loops:
        co = mesh.vertices[loop.vertex_index].co
        uv.data[loop.index].uv = (0.5 + co.x * 0.5, 0.5 + co.z * 0.5)


def outline_material():
    """Black where the inverted hull faces the camera's side (its back faces), transparent elsewhere."""
    if OUTLINE_NAME in bpy.data.materials:
        return bpy.data.materials[OUTLINE_NAME]
    if EXPORT["enabled"]:
        # The game replaces this by name with an unshaded black material (back faces of the hull).
        return _plain_material(OUTLINE_NAME, hex_colour("1b120c"))
    mat = bpy.data.materials.new(OUTLINE_NAME)
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    nodes.clear()
    out = nodes.new("ShaderNodeOutputMaterial")
    geo = nodes.new("ShaderNodeNewGeometry")
    black = nodes.new("ShaderNodeEmission")
    black.inputs["Color"].default_value = hex_colour("1b120c")
    clear = nodes.new("ShaderNodeBsdfTransparent")
    mix = nodes.new("ShaderNodeMixShader")
    links.new(geo.outputs["Backfacing"], mix.inputs["Fac"])
    links.new(black.outputs["Emission"], mix.inputs[1])
    links.new(clear.outputs["BSDF"], mix.inputs[2])
    links.new(mix.outputs["Shader"], out.inputs["Surface"])
    mat.diffuse_color = (0.02, 0.01, 0.0, 1.0)
    return mat


def sphere(name, radius, location=(0, 0, 0), scale=(1, 1, 1), material=None, segments=48, rings=24,
           paint=None, rotation=(0, 0, 0), keep=None):
    """UV sphere. `paint(local_unit_position) -> material or None` assigns per-face materials
    (positions on the unit sphere, before scale), used for stripes and patches.
    `keep(local_unit_position) -> bool` deletes faces it rejects (e.g. a half sphere for a smile)."""
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=_detail(segments, 10), v_segments=_detail(rings, 6), radius=1.0)
    if keep is not None:
        doomed = [f for f in bm.faces if not keep(f.calc_center_median())]
        bmesh.ops.delete(bm, geom=doomed, context="FACES")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)

    materials = []

    def slot(mat):
        if mat not in materials:
            materials.append(mat)
            mesh.materials.append(mat)
        return materials.index(mat)

    if material is not None:
        slot(material)
    for poly in mesh.polygons:
        poly.use_smooth = True
        if paint is not None:
            mat = paint(Vector(poly.center))
            if mat is not None:
                poly.material_index = slot(mat)

    obj.scale = (radius * scale[0], radius * scale[1], radius * scale[2])
    obj.location = location
    obj.rotation_euler = rotation
    return obj


def cylinder(name, radius, depth, location=(0, 0, 0), rotation=(0, 0, 0), material=None,
             radius_top=None, vertices=40):
    """Cylinder / cone along local Z, centred on `location`."""
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=_detail(vertices, 8), radius1=radius,
                          radius2=radius if radius_top is None else radius_top, depth=depth)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    if material is not None:
        mesh.materials.append(material)
    # smooth the sides, keep caps flat-ish via auto smooth angle
    for poly in mesh.polygons:
        poly.use_smooth = abs(poly.normal.z) < 0.5
    obj.location = location
    obj.rotation_euler = rotation
    return obj


def limb(name, start, end, radius, material, radius_end=None):
    """Capsule from `start` to `end` (a tapered cylinder with rounded ends), for arms and fingers."""
    start, end = Vector(start), Vector(end)
    axis = end - start
    r_end = radius if radius_end is None else radius_end
    tube = cylinder(f"{name}_tube", radius, axis.length, (start + end) / 2,
                    axis.to_track_quat("Z", "Y").to_euler(), material, radius_top=r_end, vertices=24)
    return [
        tube,
        sphere(f"{name}_a", radius, tuple(start), material=material, segments=24, rings=12),
        sphere(f"{name}_b", r_end, tuple(end), material=material, segments=24, rings=12),
    ]


def torus(name, major, minor, location=(0, 0, 0), rotation=(0, 0, 0), material=None):
    bpy.ops.mesh.primitive_torus_add(major_radius=major, minor_radius=minor, major_segments=48,
                                     minor_segments=16, location=location, rotation=rotation)
    obj = bpy.context.active_object
    obj.name = name
    if material is not None:
        obj.data.materials.append(material)
    for poly in obj.data.polygons:
        poly.use_smooth = True
    return obj


def join(objects, name):
    """Applies transforms and joins into one mesh object."""
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.object.join()
    joined = bpy.context.active_object
    joined.name = name
    return joined


def add_outline(obj, thickness=0.012):
    """Inverted-hull outline: a Solidify shell pushed outward with flipped normals, outline material."""
    mats = obj.data.materials
    mats.append(outline_material())
    mod = obj.modifiers.new("Outline", "SOLIDIFY")
    mod.thickness = thickness
    mod.offset = 1.0
    mod.use_flip_normals = True
    mod.use_rim = False
    mod.material_offset = len(mats) - 1
    mod.use_quality_normals = True
    return mod


def setup_render(width, height, samples=48):
    scene = bpy.context.scene
    try:
        scene.render.engine = "CYCLES"
    except TypeError:
        import addon_utils
        addon_utils.enable("cycles", default_set=True)
        scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = samples
    scene.cycles.use_denoising = True
    scene.render.resolution_x = width
    scene.render.resolution_y = height
    scene.render.film_transparent = True
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"

    world = bpy.data.worlds.new("World")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    bg.inputs["Color"].default_value = hex_colour("fff3d6")
    bg.inputs["Strength"].default_value = 1.0


def add_sun(rotation_deg=(50, 0, 35), energy=3.0, colour="fff4e0"):
    light = bpy.data.lights.new("Sun", "SUN")
    light.energy = energy
    light.color = hex_colour(colour)[:3]
    light.angle = math.radians(8)
    obj = bpy.data.objects.new("Sun", light)
    bpy.context.scene.collection.objects.link(obj)
    obj.rotation_euler = tuple(math.radians(a) for a in rotation_deg)
    return obj


def add_camera(location, target, lens=50):
    cam_data = bpy.data.cameras.new("Camera")
    cam_data.lens = lens
    cam = bpy.data.objects.new("Camera", cam_data)
    bpy.context.scene.collection.objects.link(cam)
    cam.location = location
    direction = Vector(target) - Vector(location)
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.camera = cam
    return cam


def render(path):
    bpy.context.scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


# ---- textured / glowing materials and UV projections (environment) -------------------------------

def textured_material(name: str, image_path, glow: float = 0.55, tint: str | None = None):
    """Cel-shaded material coloured by an image (via the mesh's UVs), optionally tinted.
    Export: a plain Principled material with the image as base colour (embedded in the .glb)."""
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    if EXPORT["enabled"]:
        colour = hex_colour(tint) if tint else (1, 1, 1, 1)
        return _plain_material(name, colour, image=image_path)
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    nodes.clear()
    out = nodes.new("ShaderNodeOutputMaterial")
    tex = nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(str(image_path))
    colour = tex.outputs["Color"]
    if tint:
        mul = nodes.new("ShaderNodeMix")
        mul.data_type = "RGBA"
        mul.blend_type = "MULTIPLY"
        mul.inputs["Factor"].default_value = 1.0
        links.new(colour, mul.inputs["A"])
        mul.inputs["B"].default_value = hex_colour(tint)
        colour = mul.outputs["Result"]
    toon = nodes.new("ShaderNodeBsdfToon")
    toon.component = "DIFFUSE"
    toon.inputs["Size"].default_value = 0.7
    toon.inputs["Smooth"].default_value = 0.04
    emit = nodes.new("ShaderNodeEmission")
    mix = nodes.new("ShaderNodeMixShader")
    mix.inputs["Fac"].default_value = glow
    links.new(colour, toon.inputs["Color"])
    links.new(colour, emit.inputs["Color"])
    links.new(toon.outputs["BSDF"], mix.inputs[1])
    links.new(emit.outputs["Emission"], mix.inputs[2])
    links.new(mix.outputs["Shader"], out.inputs["Surface"])
    mat.diffuse_color = hex_colour(tint) if tint else (0.6, 0.4, 0.25, 1)
    return mat


def glow_material(name: str, colour: str, strength: float = 3.0):
    """Self-lit (light bulbs, window sky). Export: Principled with emission, which the game keeps
    as-is (ToonStyle leaves emissive materials alone)."""
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    if EXPORT["enabled"]:
        bsdf = mat.node_tree.nodes.get("Principled BSDF")
        bsdf.inputs["Base Color"].default_value = hex_colour(colour)
        bsdf.inputs["Emission Color"].default_value = hex_colour(colour)
        bsdf.inputs["Emission Strength"].default_value = strength
    else:
        nodes, links = mat.node_tree.nodes, mat.node_tree.links
        nodes.clear()
        out = nodes.new("ShaderNodeOutputMaterial")
        emit = nodes.new("ShaderNodeEmission")
        emit.inputs["Color"].default_value = hex_colour(colour)
        emit.inputs["Strength"].default_value = strength
        links.new(emit.outputs["Emission"], out.inputs["Surface"])
    mat.diffuse_color = hex_colour(colour)
    return mat


def _uv_layer(mesh):
    return mesh.uv_layers.get("UVMap") or mesh.uv_layers.new(name="UVMap")


def planar_uvs(obj, scale=1.0, centre=(0.0, 0.0), axes=("x", "y")):
    """UVs from world-space coordinates on two axes: u = (a - centre) / scale + 0.5, same for v.
    For floors and tops: axes x/y. Call after transforms are applied (or on world positions)."""
    bpy.context.view_layer.update()
    mesh = obj.data
    uv = _uv_layer(mesh)
    mw = obj.matrix_world
    for loop in mesh.loops:
        co = mw @ mesh.vertices[loop.vertex_index].co
        a, b = getattr(co, axes[0]), getattr(co, axes[1])
        uv.data[loop.index].uv = ((a - centre[0]) / scale + 0.5, (b - centre[1]) / scale + 0.5)


def cylindrical_uvs(obj, repeats_around=4, height_scale=1.0, axis="z", centre=(0.0, 0.0)):
    """UVs wrapped round an axis: u = angle / 2pi * repeats (a whole number, so the seam matches),
    v = height / height_scale. Faces that straddle the seam get their u fixed so it doesn't smear."""
    bpy.context.view_layer.update()
    mesh = obj.data
    uv = _uv_layer(mesh)
    mw = obj.matrix_world
    for poly in mesh.polygons:
        us = []
        for li in poly.loop_indices:
            co = mw @ mesh.vertices[mesh.loops[li].vertex_index].co
            if axis == "z":
                a, b, h = co.x - centre[0], co.y - centre[1], co.z
            elif axis == "x":
                a, b, h = co.y - centre[0], co.z - centre[1], co.x
            else:
                a, b, h = co.x - centre[0], co.z - centre[1], co.y
            u = (math.atan2(b, a) / math.tau + 0.5) * repeats_around
            us.append((li, u, h / height_scale))
        top = max(u for _, u, _ in us)
        for li, u, v in us:
            if top - u > repeats_around / 2:   # wrapped round the seam
                u += repeats_around
            uv.data[li].uv = (u, v)


def spherical_uvs(obj):
    """Equirectangular UVs for a `sphere()` (call before scaling is applied): u = 0.5 at the front
    (-Y) with the seam at the back, v = 0..1 bottom to top. Matches tools/textures/fur.py."""
    mesh = obj.data
    uv = _uv_layer(mesh)
    for poly in mesh.polygons:
        coords = []
        for li in poly.loop_indices:
            co = mesh.vertices[mesh.loops[li].vertex_index].co.normalized()
            u = 0.5 + math.atan2(co.x, -co.y) / math.tau
            v = 0.5 + math.asin(max(-1.0, min(1.0, co.z))) / math.pi
            coords.append([li, u, v, co])
        # Faces straddling the seam at the back: keep their u on one side.
        us = [c[1] for c in coords]
        if max(us) - min(us) > 0.5:
            for c in coords:
                if c[1] < 0.5:
                    c[1] += 1.0
        # Pole vertices: use the face's average u, so the triangles there don't smear.
        for c in coords:
            if abs(c[3].z) > 0.9999:
                others = [d[1] for d in coords if abs(d[3].z) <= 0.9999]
                if others:
                    c[1] = sum(others) / len(others)
        for li, u, v, _ in coords:
            uv.data[li].uv = (u, v)
