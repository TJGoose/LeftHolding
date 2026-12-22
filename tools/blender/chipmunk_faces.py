"""The chipmunk's faces: neutral and cheerful as shape keys on the rigged startled mesh, and each face's
colours on that mesh's UVs (so the game can blend between any of the three).

    python3 tools/blender/chipmunk_faces.py        (meshy_chipmunk.py runs it when needed)

Sources (the developer's Meshy models, art-source/; not in git):
  chipmunk_rigged/   ..._character_mixamo.fbx   startled, A-pose, rigged + skinned by Meshy   <- the base
  chipmunk_startled/ ..._texture.fbx + .png     the same startled low-poly, with its colour texture
  chipmunk_cheerful/ ..._texture.fbx + .png     cheerful low-poly (A-pose), with its colour texture
  chipmunk_neutral/texture/ ..._texture.fbx + .png   neutral (T-pose) high-poly with its colour texture

Writes assets/characters/chipmunk_faces/{startled,neutral,cheerful}.jpg (1024 px) and normal.png, and a cache
of the shape-key positions (WORK/faces.npz) that meshy_chipmunk.py turns into shape keys.

How a face is moved onto the base (per target face):
  1. front view of each face (colour + depth) -> landmarks: pupils, nose, nose bottom, mouth corners,
     mouth top and bottom (from the painted colours)
  2. the target model is moved/scaled into the base's frame (eyes + nose)
  3. thin-plate warp: base landmarks -> target's; a ring of points round the face stays put
  4. face vertices snap to the target's surface (nearest point); whiskers only follow the warp
  5. the mouth area is laid out fold-free (rim fixed, inside = average of neighbours) and dropped onto a
     smoothed copy of the target's surface seen from the front (the teeth and tongue come from the paint)
  6. colours: each base texel follows its own triangle, so the paint always moves with the geometry; the
     mouth takes its colour from the target's front view. Grey eye whites are made white.
The base's normal map is flattened over the face (each face's creases would show on the others).
"""
import json
import sys
from pathlib import Path

import numpy as np
import cv2

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent
ART = ROOT / "art-source"
OUT = ROOT / "assets" / "characters" / "chipmunk_faces"
WORK = Path("/tmp/lh_chipmunk")

BASE_FBX = ART / "chipmunk_rigged" / "Meshy_AI_Startled_Chipmunk_20261222_character_mixamo.fbx"
Z_SHIFT = 0.952        # the rigged export stands on z = 0; the source models are centred on it
SOURCES = {
    # face: (fbx whose surface and UVs go with the texture, colour texture)
    "startled": (ART / "chipmunk_startled" / "Meshy_AI_Startled_Chipmunk_20261222_texture.fbx",
                 ART / "chipmunk_startled" / "Meshy_AI_Startled_Chipmunk_20261222_texture.png"),
    "cheerful": (ART / "chipmunk_cheerful" / "Meshy_AI_Cheerful_Chipmunk_20261222_texture.fbx",
                 ART / "chipmunk_cheerful" / "Meshy_AI_Cheerful_Chipmunk_20261222_texture.png"),
    "neutral": (ART / "chipmunk_neutral" / "texture" / "Meshy_AI_Startled_Chipmunk_20261222_texture.fbx",
                ART / "chipmunk_neutral" / "texture" / "Meshy_AI_Startled_Chipmunk_20261222_texture.png"),
}
BASE_NORMAL = ART / "chipmunk_startled" / "Meshy_AI_Startled_Chipmunk_20261222_texture_normal.png"
BASE = "startled"
TARGETS = ("neutral", "cheerful")
LANDMARKS = ["eye_r", "eye_l", "nose", "nose_bottom", "mouth_r", "mouth_l", "mouth_top", "mouth_bottom"]
SIZE = 1024

# front views: x, z box (source units) and pixels per unit
FX0, FX1, FZ0, FZ1, FS = -0.5, 0.5, 0.05, 0.98, 1200


def smoothstep(e0, e1, x):
    t = np.clip((np.asarray(x, float) - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)


# ---- loading -------------------------------------------------------------------------------------------

def load(fbx, shift=0.0):
    """Vertex positions (world, source frame), triangles (loop ids), loop -> vertex, loop UVs."""
    import bpy
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(fbx))
    o = next(x for x in bpy.data.objects if x.type == "MESH")
    m = o.data
    mw = np.array(o.matrix_world)
    co = np.empty(len(m.vertices) * 3, np.float32); m.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    co = (np.c_[co, np.ones(len(co))] @ mw.T)[:, :3] - [0, 0, shift]
    m.calc_loop_triangles()
    lt = np.empty(len(m.loop_triangles) * 3, np.int32); m.loop_triangles.foreach_get("loops", lt); lt = lt.reshape(-1, 3)
    lv = np.empty(len(m.loops), np.int32); m.loops.foreach_get("vertex_index", lv)
    uv = np.empty(len(m.loops) * 2, np.float32); m.uv_layers.active.data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
    return co, lt, lv, uv


def remap(img, mx, my, row=4096):
    """Bilinear lookups (cv2.remap wants maps under 32k wide, so in rows)."""
    n = len(mx); rows = -(-n // row)
    fx = np.zeros(rows * row, np.float32); fx[:n] = mx
    fy = np.zeros(rows * row, np.float32); fy[:n] = my
    out = cv2.remap(img, fx.reshape(rows, row), fy.reshape(rows, row), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
    return out.reshape(rows * row, -1)[:n]


def texels(co, lt, lv, uv, size, region):
    """Every texel of the triangles whose centre is in region: (ys, xs, triangle vertex ids, barycentrics)."""
    vi = lv[lt]
    sel = np.nonzero(region(co[vi].mean(1)))[0]
    T = uv[lt[sel]] * [size, size]; T[..., 1] = size - T[..., 1]
    ids = np.zeros((size, size, 3), np.uint8)
    for k, t in enumerate(np.round(T * 16).astype(np.int32)):
        n = k + 1
        cv2.fillConvexPoly(ids, t, (n & 255, (n >> 8) & 255, (n >> 16) & 255), cv2.LINE_8, 4)
    n = ids[..., 0].astype(np.int64) | (ids[..., 1].astype(np.int64) << 8) | (ids[..., 2].astype(np.int64) << 16)
    ys, xs = np.nonzero(n); k = n[ys, xs] - 1
    a, b, c = T[k, 0], T[k, 1], T[k, 2]
    P = np.c_[xs + .5, ys + .5]; v0 = b - a; v1 = c - a; v2 = P - a
    den = v0[:, 0] * v1[:, 1] - v1[:, 0] * v0[:, 1]; den[np.abs(den) < 1e-12] = 1e-12
    w1 = (v2[:, 0] * v1[:, 1] - v1[:, 0] * v2[:, 1]) / den
    w2 = (v0[:, 0] * v2[:, 1] - v2[:, 0] * v0[:, 1]) / den
    w = np.clip(np.c_[1 - w1 - w2, w1, w2], 0, 1); w /= w.sum(1, keepdims=True)
    return ys, xs, vi[sel[k]], w


# ---- front views and landmarks ------------------------------------------------------------------------

def front_view(fbx, tex):
    """Colour and depth of a textured model seen straight from the front (front-most surface per pixel)."""
    from scipy.spatial import cKDTree
    co, lt, lv, uv = load(fbx)
    img = cv2.imread(str(tex))
    ys, xs, tv, w = texels(co, lt, lv, uv, img.shape[0],
                           lambda c: (np.abs(c[:, 0]) < 0.55) & (c[:, 1] < 0.1) & (c[:, 2] > 0.0))
    pos = (co[tv] * w[..., None]).sum(1)
    col = img[ys, xs]
    front = pos[:, 1] < 0.05
    p, c = pos[front], col[front]
    wd, ht = int((FX1 - FX0) * FS), int((FZ1 - FZ0) * FS)
    gx, gz = np.meshgrid(FX0 + (np.arange(wd) + .5) / FS, FZ1 - (np.arange(ht) + .5) / FS)
    dist, idx = cKDTree(p[:, [0, 2]]).query(np.c_[gx.ravel(), gz.ravel()], k=8)
    best = idx[np.arange(len(idx)), np.argmin(p[idx, 1], axis=1)]
    far = dist.min(1) > 3.0 / FS
    colour = c[best].reshape(ht, wd, 3).copy(); colour.reshape(-1, 3)[far] = (160, 200, 160)
    depth = p[best, 1].reshape(ht, wd).copy(); depth.reshape(-1)[far] = np.nan
    return colour, depth


def landmarks(img, depth):
    """Pupils, nose, nose bottom, mouth corners / top / bottom, from the painted colours (front view)."""
    hsv = cv2.cvtColor(img, cv2.COLOR_BGR2HSV).astype(int)
    luma = img.mean(2)
    h, w = luma.shape
    gx = FX0 + (np.arange(w) + .5) / FS; gz = FZ1 - (np.arange(h) + .5) / FS
    GX, GZ = np.meshgrid(gx, gz)

    def at(x, z):
        c, r = int((x - FX0) * FS), int((FZ1 - z) * FS)
        return [float(x), float(depth[r, c]), float(z)]

    dark = ((luma < 45) & (GZ > 0.45) & (GZ < 0.72)).astype(np.uint8)
    num, lab, stats, cent = cv2.connectedComponentsWithStats(dark)
    blobs = sorted([(stats[i, 4], i) for i in range(1, num)], reverse=True)[:2]
    eyes = sorted([(gx[int(cent[i][0])], gz[int(cent[i][1])]) for _, i in blobs])
    cx = (eyes[0][0] + eyes[1][0]) / 2
    brown = ((hsv[..., 0] < 16) & (hsv[..., 1] > 90) & (hsv[..., 2] > 70) & (hsv[..., 2] < 190)
             & (GZ > 0.36) & (GZ < 0.52) & (np.abs(GX - cx) < 0.12)).astype(np.uint8)
    num, lab, stats, cent = cv2.connectedComponentsWithStats(brown)
    i = 1 + np.argmax(stats[1:, 4])
    nose = (gx[int(cent[i][0])], gz[int(cent[i][1])])
    nose_bottom = gz[stats[i, 1] + stats[i, 3] - 1]
    cream = np.array([200, 228, 250])
    mouth = (np.linalg.norm(img.astype(float) - cream, axis=2) > 55) & (np.abs(GX - cx) < 0.2) \
        & (GZ < nose_bottom - 0.012) & (GZ > nose_bottom - 0.28)
    mouth = cv2.morphologyEx(mouth.astype(np.uint8), cv2.MORPH_OPEN, np.ones((9, 9), np.uint8))
    num, lab, stats, cent = cv2.connectedComponentsWithStats(mouth)
    target = np.array([(cx - FX0) * FS, (FZ1 - (nose_bottom - 0.07)) * FS])
    i = min([j for j in range(1, num) if stats[j, 4] > 100], key=lambda j: np.linalg.norm(cent[j] - target))
    ys, xs = np.nonzero(lab == i)
    mx, mz = gx[xs], gz[ys]
    centre = np.abs(mx - cx) < 0.015
    return {"eye_r": at(*eyes[0]), "eye_l": at(*eyes[1]), "nose": at(*nose), "nose_bottom": at(cx, nose_bottom),
            "mouth_r": at(mx.min(), mz[mx.argmin()]), "mouth_l": at(mx.max(), mz[mx.argmax()]),
            "mouth_top": at(cx, mz[centre].max()), "mouth_bottom": at(cx, mz[centre].min())}


# ---- mapping helpers ----------------------------------------------------------------------------------

def similarity(src, dst):
    """s, R, t with dst ~ s R src + t (Umeyama)."""
    mu_s, mu_d = src.mean(0), dst.mean(0)
    a, b = src - mu_s, dst - mu_d
    U, D, Vt = np.linalg.svd(b.T @ a / len(src))
    Sg = np.eye(3)
    if np.linalg.det(U @ Vt) < 0:
        Sg[2, 2] = -1
    R = U @ Sg @ Vt
    s = np.trace(np.diag(D) @ Sg) / (a ** 2).sum(1).mean()
    return s, R, mu_d - s * R @ mu_s


def adjacency(n, tris):
    from scipy.sparse import coo_matrix
    r = np.r_[tris[:, 0], tris[:, 1], tris[:, 2], tris[:, 1], tris[:, 2], tris[:, 0]]
    c = np.r_[tris[:, 1], tris[:, 2], tris[:, 0], tris[:, 0], tris[:, 1], tris[:, 2]]
    A = coo_matrix((np.ones(len(r)), (r, c)), shape=(n, n)).tocsr()
    A.data[:] = 1.0
    return A


def main_island(n, tris):
    """Vertices of the largest connected piece (drops the loose whisker strips)."""
    from scipy.sparse.csgraph import connected_components
    _, lab = connected_components(adjacency(n, tris), directed=False)
    return lab == np.argmax(np.bincount(lab))


def weld(co):
    """Unique positions: the rigged export splits vertices along UV seams."""
    key = np.round(co * 1e5).astype(np.int64)
    _, first, inverse = np.unique(key, axis=0, return_index=True, return_inverse=True)
    return first, inverse.ravel()


class Face:
    """The base's face region and mouth area, from the base's landmarks."""

    def __init__(self, lm):
        self.lm = np.array([lm[k] for k in LANDMARKS])
        self.x = self.lm[:2, 0].mean()
        self.mouth_z = (self.lm[6, 2] + self.lm[7, 2]) / 2

    def mouth(self, p):
        r = np.sqrt(((p[:, 0] - self.x) / 0.19) ** 2 + ((p[:, 2] - self.mouth_z) / 0.13) ** 2)
        return (1 - smoothstep(0.85, 1.0, r)) * smoothstep(-0.05, -0.2, p[:, 1])    # front of the head only

    def weight(self, p):
        """1 on the face (eyes, brows, nose, mouth, chin, inner cheeks), 0 on the rest of the head."""
        r = np.sqrt(((p[:, 0] - self.x) / 0.34) ** 2 + ((p[:, 2] - 0.45) / 0.38) ** 2)
        front = np.maximum(smoothstep(-0.22, -0.34, p[:, 1]), self.mouth(p))   # the mouth counts however deep
        return (1 - smoothstep(0.75, 1.0, r)) * front


class Target:
    """A target face's model in the base's frame, with lookups for its surface and colours."""

    def __init__(self, name, face, lm_target, front_colour):
        from mathutils import Vector
        from mathutils.bvhtree import BVHTree
        fbx, tex = SOURCES[name]
        co, lt, lv, uv = load(fbx)
        t_lm = np.array([lm_target[k] for k in LANDMARKS])
        s, R, t = similarity(t_lm[:4], face.lm[:4])
        self.scale = s
        self.inv = lambda p: (R.T @ ((p - t) / s).T).T          # base frame -> the target's own frame
        self.co = (s * (R @ co.T)).T + t
        self.lm = (s * (R @ t_lm.T)).T + t
        tris = lv[lt]
        keep = main_island(len(co), tris)[tris[:, 0]]
        self.tris, self.lt, self.uv = tris[keep], lt[keep], uv
        self.tree = BVHTree.FromPolygons([Vector(c) for c in self.co], self.tris.tolist(), all_triangles=True)
        self.img = cv2.imread(str(tex))
        self.front = front_colour
        self.Vector = Vector
        self.height = self._height_field(face)

    def _height_field(self, face, step=0.004, sigma=0.018):
        """The target's surface seen from the front over the mouth area, smoothed (so the mouth's
        geometry gets the target's overall shape; the teeth and tongue come from the paint)."""
        V = self.Vector
        x0, z1 = face.x - 0.3, face.mouth_z + 0.2
        xs = np.arange(x0, face.x + 0.3, step); zs = np.arange(z1, face.mouth_z - 0.2, -step)
        grid = np.full((len(zs), len(xs)), np.nan, np.float32)
        for i, z in enumerate(zs):
            for j, x in enumerate(xs):
                loc, *_ = self.tree.ray_cast(V((float(x), -3.0, float(z))), V((0.0, 1.0, 0.0)))
                if loc is not None:
                    grid[i, j] = loc.y
        raw = np.where(np.isnan(grid), np.nanmax(grid), grid)
        smooth = cv2.GaussianBlur(raw, (0, 0), sigma / step)

        def y(x, z, smoothed=True):
            g = smooth if smoothed else raw
            return remap(g, ((np.asarray(x) - x0) / step).astype(np.float32),
                         ((z1 - np.asarray(z)) / step).astype(np.float32))[:, 0]
        return y

    def nearest(self, p):
        loc, _, fi, _ = self.tree.find_nearest(self.Vector(p))
        return np.array(loc), fi

    def colours(self, hit, face_index):
        a, b, c = (self.co[self.tris[face_index, i]] for i in range(3))
        v0, v1, v2 = b - a, c - a, hit - a
        d00 = (v0 * v0).sum(1); d01 = (v0 * v1).sum(1); d11 = (v1 * v1).sum(1)
        d20 = (v2 * v0).sum(1); d21 = (v2 * v1).sum(1)
        den = d00 * d11 - d01 * d01; den[np.abs(den) < 1e-14] = 1e-14
        w1 = (d11 * d20 - d01 * d21) / den; w2 = (d00 * d21 - d01 * d20) / den
        u = self.uv[self.lt[face_index]]
        uv = (1 - w1 - w2)[:, None] * u[:, 0] + w1[:, None] * u[:, 1] + w2[:, None] * u[:, 2]
        h = self.img.shape[0]
        return remap(self.img, (uv[:, 0] * h - .5).astype(np.float32), ((1 - uv[:, 1]) * h - .5).astype(np.float32))

    def front_colours(self, p):
        own = self.inv(p)
        return remap(self.front, ((own[:, 0] - FX0) * FS - .5).astype(np.float32), ((FZ1 - own[:, 2]) * FS - .5).astype(np.float32))


def key_face(face, target, wco, wtris, main):
    """Keyed positions of the (welded) base vertices for one target face."""
    from scipy.interpolate import RBFInterpolator
    from scipy.sparse import diags
    from scipy.sparse.linalg import spsolve
    ring = wco[(face.weight(wco) == 0) & (np.abs(wco[:, 0] - face.x) < 0.6) & (wco[:, 2] > 0.1) & (wco[:, 2] < 0.9)]
    ring = ring[:: max(1, len(ring) // 150)]
    rbf = RBFInterpolator(np.vstack([face.lm, ring]), np.vstack([target.lm - face.lm, np.zeros_like(ring)]),
                          kernel="thin_plate_spline")
    w = face.weight(wco)
    keyed = wco.copy()
    idx = np.nonzero(w > 0)[0]
    warped = wco[idx] + rbf(wco[idx])
    for j, v in enumerate(idx):
        goal = warped[j] if not main[v] else target.nearest(warped[j])[0]   # whiskers: warp only
        keyed[v] = wco[v] + w[v] * (goal - wco[v])
    # the mouth: fold-free layout (rim fixed, inside = average of neighbours), onto the smoothed surface
    A = adjacency(len(wco), wtris)
    inside = (face.mouth(wco) > 0.5) & main
    rim = inside & (np.asarray(A @ (~inside).astype(float)).ravel() > 0)
    free = np.nonzero(inside & ~rim)[0]
    fixed = np.nonzero(~(inside & ~rim))[0]
    L = (diags(np.asarray(A[free].sum(1)).ravel()) - A[free][:, free]).tocsc()
    rhs = A[free][:, fixed] @ keyed[fixed][:, [0, 2]]
    xz = np.c_[spsolve(L, rhs[:, 0]), spsolve(L, rhs[:, 1])]
    keyed[free] = np.c_[xz[:, 0], target.height(xz[:, 0], xz[:, 1]), xz[:, 1]]
    return keyed


def whiten_eyes(col, pts, face):
    """Meshy paints the whites of the eyes grey: make them white (keeping a little of the shading)."""
    hsv = cv2.cvtColor(np.clip(col, 0, 255).astype(np.uint8)[None], cv2.COLOR_BGR2HSV)[0].astype(np.float32)
    for ec in face.lm[:2]:
        near = ((pts[:, 0] - ec[0]) / 0.15) ** 2 + ((pts[:, 2] - ec[2]) / 0.16) ** 2 < 1
        t = ((near & (hsv[:, 1] < 45)) * smoothstep(85, 140, hsv[:, 2]))[:, None]
        col = col * (1 - t) + np.repeat(255 - (255 - hsv[:, 2:3]) * 0.12, 3, axis=1) * t
    return col


def face_texture(face, target, keyed, tx, base_img):
    """The target's colours on the base's UVs: each texel where its own triangle's keyed vertices put it."""
    ys, xs, tv, ww, tpos = tx
    kpos = (keyed[tv] * ww[..., None]).sum(1)
    w = face.weight(tpos)
    idx = np.nonzero(w > 0)[0]
    hit = np.empty((len(idx), 3)); fi = np.empty(len(idx), int)
    for j, i in enumerate(idx):
        hit[j], fi[j] = target.nearest(kpos[i])
    col = target.colours(hit, fi).astype(np.float32)
    # the mouth: as seen from the front (clean teeth and tongue, no grazing hits on tooth edges)
    blend = smoothstep(0.5, 0.8, face.mouth(tpos[idx]))
    m = np.nonzero(blend > 0)[0]
    col[m] = col[m] * (1 - blend[m, None]) + target.front_colours(kpos[idx[m]]).astype(np.float32) * blend[m, None]
    col = whiten_eyes(col, kpos[idx], face)
    img = base_img.astype(np.float32).copy()
    img[ys[idx], xs[idx]] = img[ys[idx], xs[idx]] * (1 - w[idx, None]) + col * w[idx, None]
    return img


def pad(img, covered, iterations=8):
    """Grows painted texels into the empty ones round each UV island, so seams don't bleed."""
    img = img.copy(); have = covered.copy(); kernel = np.ones((3, 3), np.uint8)
    for _ in range(iterations):
        grown = cv2.dilate(np.where(have[..., None], img, 0).astype(np.uint8), kernel)
        ring = ~have & (cv2.dilate(have.astype(np.uint8), kernel) > 0)
        img[ring] = grown[ring]; have |= ring
    return img


def save_texture(img, path, covered):
    img = pad(np.clip(img, 0, 255).astype(np.uint8), covered)
    img = cv2.resize(img, (SIZE, SIZE), interpolation=cv2.INTER_AREA)
    if path.suffix == ".jpg":
        cv2.imwrite(str(path), img, [cv2.IMWRITE_JPEG_QUALITY, 90])
    else:
        cv2.imwrite(str(path), img)


def build():
    """Computes everything; writes the textures and WORK/faces.npz."""
    WORK.mkdir(parents=True, exist_ok=True); OUT.mkdir(parents=True, exist_ok=True)
    lms, fronts = {}, {}
    for name in (BASE,) + TARGETS:
        fronts[name], depth = front_view(*SOURCES[name])
        lms[name] = landmarks(fronts[name], depth)
        print("LANDMARKS", name, {k: [round(c, 3) for c in v] for k, v in lms[name].items()})
    (WORK / "landmarks.json").write_text(json.dumps(lms, indent=1))
    face = Face(lms[BASE])

    bco, blt, blv, buv = load(BASE_FBX, shift=Z_SHIFT)
    first, welded_of = weld(bco)
    wco = bco[first]
    wtris = welded_of[blv[blt]]
    main = main_island(len(wco), wtris)
    base_img = cv2.imread(str(SOURCES[BASE][1]))
    size = base_img.shape[0]
    ys, xs, tv, ww = texels(bco, blt, blv, buv, size, lambda c: face.weight(c) > 0)
    tpos = (bco[tv] * ww[..., None]).sum(1)
    tx = (ys, xs, tv, ww, tpos)
    _, _, all_tv, _ = texels(bco, blt, blv, buv, size, lambda c: np.ones(len(c), bool))
    covered = np.zeros((size, size), bool)
    cys, cxs, _, _ = texels(bco, blt, blv, buv, size, lambda c: np.ones(len(c), bool))
    covered[cys, cxs] = True

    keys = {"base": bco}
    for name in TARGETS:
        target = Target(name, face, lms[name], fronts[name])
        keyed = key_face(face, target, wco, wtris, main)[welded_of]
        keys[name] = keyed
        save_texture(face_texture(face, target, keyed, tx, base_img), OUT / f"{name}.jpg", covered)
        print(f"FACE {name}: target scaled {target.scale:.3f}, largest move {np.abs(keyed - bco).max():.3f}")
    img = base_img.astype(np.float32).copy()
    w = face.weight(tpos) > 0
    img[ys[w], xs[w]] = whiten_eyes(img[ys[w], xs[w]], tpos[w], face)
    save_texture(img, OUT / f"{BASE}.jpg", covered)
    normal = cv2.imread(str(BASE_NORMAL)).astype(np.float32)
    fw = face.weight(tpos)[:, None]
    normal[ys, xs] = normal[ys, xs] * (1 - fw) + np.array([255, 128, 128], np.float32) * fw
    save_texture(normal, OUT / "normal.png", covered)
    np.savez(WORK / "faces.npz", **keys)
    print("FACES written to", OUT)
    return keys


def cached():
    """The shape-key positions, building them first if needed."""
    path = WORK / "faces.npz"
    if not path.exists():
        build()
    return dict(np.load(path))


if __name__ == "__main__":
    sys.path.insert(0, str(HERE))
    build()
