"""Builds the karambit and writes it out as MKBF v2.

Run headless:
    blender --background --python karambit.py -- [--preview out.png] [--export out.mkbf] [--save out.blend]

Authored directly in the game's model space so the exporter is a pass-through:
    X  across the knife
    Y  the long axis (blade up, ring down)
    Z  thickness, the thin one
That is the same convention the shipped ButterflyV4 mesh uses.

The knife is an ORIGINAL karambit - the shape is a real-world knife type, none of
it is imported from anywhere. Parts carry the game's five material slots:
    0 Blade   1 Edge   2 Grip   3 Accent   4 Dark
"""

import bpy, bmesh, math, sys, os
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mkbf

TAU = math.pi * 2.0

# ---------------------------------------------------------------- scene reset
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


# --------------------------------------------------------------- mesh helpers
def mesh_from(name, verts, faces):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], [tuple(f) for f in faces])
    me.validate(verbose=False)
    me.update()
    ob = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(ob)
    return ob


def loft(name, rings, cap_start=True, cap_end=True, closed_rings=True):
    """Bridge a list of equal-length point rings into a tube."""
    n = len(rings[0])
    verts, faces = [], []
    for r in rings:
        assert len(r) == n
        verts.extend(r)
    for s in range(len(rings) - 1):
        a, b = s * n, (s + 1) * n
        count = n if closed_rings else n - 1
        for i in range(count):
            j = (i + 1) % n
            faces.append((a + i, a + j, b + j, b + i))
    if cap_start:
        faces.append(tuple(range(n - 1, -1, -1)))
    if cap_end:
        base = (len(rings) - 1) * n
        faces.append(tuple(range(base, base + n)))
    return mesh_from(name, verts, faces)


def frame(tangent):
    """A stable frame for a mostly-planar sweep: u in the XY plane, w along Z."""
    t = Vector(tangent).normalized()
    w = Vector((0.0, 0.0, 1.0))
    u = t.cross(w).normalized()
    return u, w


def sweep(name, centres, section, widths, thicks, us=None):
    """section is (u, w) in unit terms, scaled per station by width/thick.

    us gives the across direction per station. Supply it whenever the section is
    one-sided - a blade runs 0 at the spine to 1 at the edge, so deriving u from
    the tangent puts the whole section on one side of where you meant it.
    """
    rings = []
    for i, c in enumerate(centres):
        if us is not None:
            u, w = Vector(us[i]).normalized(), Vector((0.0, 0.0, 1.0))
        else:
            if i == 0:
                tan = Vector(centres[1]) - Vector(centres[0])
            elif i == len(centres) - 1:
                tan = Vector(centres[-1]) - Vector(centres[-2])
            else:
                tan = Vector(centres[i + 1]) - Vector(centres[i - 1])
            u, w = frame(tan)
        c = Vector(c)
        rings.append([c + u * (su * widths[i]) + w * (sw * thicks[i]) for su, sw in section])
    return loft(name, rings)


def torus(name, centre, radius, tube, seg=48, sides=16):
    verts, faces = [], []
    for i in range(seg):
        a = TAU * i / seg
        ca, sa = math.cos(a), math.sin(a)
        for j in range(sides):
            b = TAU * j / sides
            r = radius + tube * math.cos(b)
            verts.append((centre[0] + r * ca, centre[1] + r * sa, centre[2] + tube * math.sin(b)))
    for i in range(seg):
        i2 = (i + 1) % seg
        for j in range(sides):
            j2 = (j + 1) % sides
            faces.append((i * sides + j, i2 * sides + j, i2 * sides + j2, i * sides + j2))
    return mesh_from(name, verts, faces)


def cylinder(name, centre, radius, half_depth, sides=24, axis=2):
    verts, faces = [], []
    for k, z in enumerate((-half_depth, half_depth)):
        for i in range(sides):
            a = TAU * i / sides
            p = [centre[0] + radius * math.cos(a), centre[1] + radius * math.sin(a), centre[2] + z]
            verts.append(tuple(p))
    for i in range(sides):
        j = (i + 1) % sides
        faces.append((i, j, sides + j, sides + i))
    faces.append(tuple(range(sides - 1, -1, -1)))
    faces.append(tuple(range(sides, sides * 2)))
    return mesh_from(name, verts, faces)


def rounded_box(name, cx, cy, hx, hy, hz, r=0.0, seg=4):
    """A box in XY extruded on Z, with optional rounded XY corners."""
    if r <= 1e-6:
        poly = [(cx - hx, cy - hy), (cx + hx, cy - hy), (cx + hx, cy + hy), (cx - hx, cy + hy)]
    else:
        poly = []
        corners = [(cx + hx - r, cy + hy - r, 0.0), (cx - hx + r, cy + hy - r, math.pi / 2),
                   (cx - hx + r, cy - hy + r, math.pi), (cx + hx - r, cy - hy + r, 3 * math.pi / 2)]
        for ox, oy, a0 in corners:
            for k in range(seg + 1):
                a = a0 + (math.pi / 2) * k / seg
                poly.append((ox + r * math.cos(a), oy + r * math.sin(a)))
    n = len(poly)
    verts = [(x, y, -hz) for x, y in poly] + [(x, y, hz) for x, y in poly]
    faces = []
    for i in range(n):
        j = (i + 1) % n
        faces.append((i, j, n + j, n + i))
    faces.append(tuple(range(n - 1, -1, -1)))
    faces.append(tuple(range(n, 2 * n)))
    return mesh_from(name, verts, faces)


# ------------------------------------------------------------------ the knife
# Blade spine: a circular arc. Everything about the claw comes from these four.
# 102 degrees of sweep, not 132: past about 110 the silhouette stops reading as a
# karambit claw and starts reading as a sickle.
BLADE_C = Vector((0.320, 0.130, 0.0))
BLADE_R = 0.330
BLADE_A0 = math.radians(178.0)     # at the guard
BLADE_A1 = math.radians(76.0)      # at the tip
BLADE_STATIONS = 30

HANDLE = [(0.000, 0.100), (-0.010, 0.015), (-0.016, -0.068), (-0.010, -0.150),
          (0.006, -0.226), (0.026, -0.292)]
RING_C = (0.048, -0.408, 0.0)
RING_R = 0.100
RING_TUBE = 0.026

# Cross-section of the blade, in (across, thickness) unit terms. Spine at 0,
# edge at 1: flats, then the bevel, then the edge itself.
BLADE_SECTION = [(-0.05, 0.00), (0.00, 0.50), (0.42, 0.50), (0.80, 0.17),
                 (1.00, 0.00), (0.80, -0.17), (0.42, -0.50), (0.00, -0.50)]
HANDLE_SECTION = [(-1.00, 0.00), (-0.86, 0.55), (-0.40, 0.86), (0.40, 0.86), (0.86, 0.55),
                  (1.00, 0.00), (0.86, -0.55), (0.40, -0.86), (-0.40, -0.86), (-0.86, -0.55)]


def blade_curve(t):
    a = BLADE_A0 + (BLADE_A1 - BLADE_A0) * t
    return BLADE_C + Vector((math.cos(a), math.sin(a), 0.0)) * BLADE_R


def blade_profile(t):
    """spine point, inward direction, width spine->edge, thickness."""
    spine = blade_curve(t)
    inward = (BLADE_C - spine).normalized()
    # One smooth expression all the way to the point. The old piecewise closure
    # multiplied a belly bulge by a separate tip fade, and the two crossed over
    # near t=0.9 and left a visible notch in the silhouette.
    w = 0.152 * (1.0 - t ** 1.85) ** 0.55 * (1.0 + 0.10 * math.sin(t * math.pi))
    th = 0.046 * (1.0 - t ** 2.2) ** 0.30
    return spine, inward, max(w, 0.0008), max(th, 0.0016)


def build_blade():
    centres, widths, thicks, us = [], [], [], []
    for i in range(BLADE_STATIONS):
        t = i / (BLADE_STATIONS - 1)
        spine, inward, w, th = blade_profile(t)
        centres.append(spine)
        us.append(inward)
        widths.append(w)
        thicks.append(th)
    return sweep("Blade_Body", centres, BLADE_SECTION, widths, thicks, us)


def build_edge():
    """A thin bright strip riding the cutting edge, on the Edge material."""
    centres, widths, thicks, us = [], [], [], []
    for i in range(BLADE_STATIONS):
        t = i / (BLADE_STATIONS - 1)
        spine, inward, w, th = blade_profile(t)
        centres.append(spine + inward * (w * 0.86))
        us.append(inward)
        widths.append(max(w * 0.15, 0.0015))
        thicks.append(max(th * 0.20, 0.0012))
    return sweep("Blade_Edge", centres, BLADE_SECTION, widths, thicks, us)


def build_fuller():
    """The ground hollow down the middle of the blade face."""
    centres, widths, thicks, us = [], [], [], []
    n = 22
    for i in range(n):
        t = 0.10 + (i / (n - 1)) * 0.58
        spine, inward, w, th = blade_profile(t)
        centres.append(spine + inward * (w * 0.34) + Vector((0.0, 0.0, th * 0.50)))
        us.append(inward)
        widths.append(w * 0.085)
        thicks.append(th * 0.075)
    return sweep("Blade_Fuller", centres, HANDLE_SECTION, widths, thicks, us)


def build_handle():
    pts = [Vector((x, y, 0.0)) for x, y in HANDLE]
    # resample to something smooth
    centres, widths, thicks = [], [], []
    n = 20
    for i in range(n):
        t = i / (n - 1) * (len(pts) - 1)
        k = min(int(t), len(pts) - 2)
        f = t - k
        c = pts[k].lerp(pts[k + 1], f)
        centres.append(c)
        s = i / (n - 1)
        widths.append(0.058 * (1.0 - 0.13 * math.sin(s * math.pi)))
        thicks.append(0.045 * (1.0 - 0.08 * math.sin(s * math.pi)))
    self_centres = centres
    return sweep("Handle_Body", centres, HANDLE_SECTION, widths, thicks), self_centres


def handle_point(s):
    pts = [Vector((x, y, 0.0)) for x, y in HANDLE]
    t = s * (len(pts) - 1)
    k = min(int(t), len(pts) - 2)
    return pts[k].lerp(pts[k + 1], t - k)


def build_scale(side, z):
    """A grip scale that follows the handle instead of sitting on it as a decal."""
    centres, widths, thicks, us = [], [], [], []
    n = 16
    for i in range(n):
        s = 0.06 + (i / (n - 1)) * 0.86
        c = handle_point(s)
        centres.append(Vector((c.x, c.y, z)))
        us.append(Vector((1.0, 0.0, 0.0)))
        e = math.sin((i / (n - 1)) * math.pi) ** 0.35
        widths.append(0.044 * e)
        thicks.append(0.009 * e)
    return sweep("Handle_Scale_" + side, centres, HANDLE_SECTION, widths, thicks, us)


def build():
    reset()
    parts = []           # (object, material id)

    parts.append((build_blade(), 0))
    parts.append((build_edge(), 1))
    parts.append((build_fuller(), 3))
    handle, _ = build_handle()
    parts.append((handle, 2))

    # choil where blade meets handle - small, it should read as part of the
    # silhouette rather than as a block bolted across it
    parts.append((rounded_box("Choil", 0.004, 0.108, 0.052, 0.030, 0.050, r=0.016), 3))

    # ring and the bridge that carries it
    parts.append((torus("FingerRing", RING_C, RING_R, RING_TUBE, 64, 20), 2))
    parts.append((torus("FingerRingInlay", (RING_C[0], RING_C[1], 0.029), RING_R, 0.008, 52, 12), 3))
    parts.append((rounded_box("RingBridge", 0.037, -0.333, 0.038, 0.045, 0.042, r=0.016), 2))

    for side, z in (("R", 0.038), ("L", -0.038)):
        parts.append((build_scale(side, z), 3))

    # jimping, cut into the spine just past the choil
    for i in range(7):
        t = 0.045 + i * 0.030
        spine, inward, w, th = blade_profile(t)
        tan = (blade_curve(t + 0.01) - blade_curve(t - 0.01)).normalized()
        c = spine + inward * 0.009
        ob = rounded_box("Jimp%d" % i, 0.0, 0.0, 0.007, 0.009, 0.024, r=0.003)
        ob.location = c
        ob.rotation_euler = (0.0, 0.0, math.atan2(tan.y, tan.x) - math.pi / 2)
        parts.append((ob, 4))

    # hardware
    parts.append((cylinder("PivotPin", (-0.004, 0.062, 0.0), 0.018, 0.052), 4))
    parts.append((torus("PivotRing", (-0.004, 0.062, 0.046), 0.018, 0.006, 24, 8), 1))
    parts.append((cylinder("ScalePinA", (-0.014, -0.060, 0.0), 0.011, 0.047), 4))
    parts.append((cylinder("ScalePinB", (0.000, -0.196, 0.0), 0.011, 0.047), 4))
    parts.append((cylinder("RingPin", (0.032, -0.322, 0.0), 0.010, 0.045), 4))

    return parts


# ------------------------------------------------------------------- finishing
def finish(ob, bevel=0.004, segments=2, angle=38.0):
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    if bevel > 0.0:
        m = ob.modifiers.new("Bevel", "BEVEL")
        m.width = bevel
        m.segments = segments
        m.limit_method = 'ANGLE'
        m.angle_limit = math.radians(30.0)
        m.harden_normals = False
    try:
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(angle))
    except Exception:
        bpy.ops.object.shade_smooth()
    ob.select_set(False)


def evaluated_mesh(ob):
    dg = bpy.context.evaluated_depsgraph_get()
    eval_ob = ob.evaluated_get(dg)
    me = eval_ob.to_mesh()
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bm.to_mesh(me)
    bm.free()
    me.update()
    return eval_ob, me


def part_from(ob, name, material):
    """Split by corner normal so every exported vertex carries exactly one."""
    eval_ob, me = evaluated_mesh(ob)
    mat = ob.matrix_world
    try:
        normals = [tuple(n.vector) for n in me.corner_normals]
    except Exception:
        normals = None
    verts, norms, tris = [], [], []
    index = {}
    for poly in me.polygons:
        tri = []
        for li in poly.loop_indices:
            vi = me.loops[li].vertex_index
            co = mat @ me.vertices[vi].co
            if normals is not None:
                n = mat.to_3x3() @ Vector(normals[li])
            elif poly.use_smooth:
                n = mat.to_3x3() @ me.vertices[vi].normal
            else:
                n = mat.to_3x3() @ poly.normal
            n = n.normalized()
            key = (round(co.x, 6), round(co.y, 6), round(co.z, 6),
                   round(n.x, 3), round(n.y, 3), round(n.z, 3))
            k = index.get(key)
            if k is None:
                k = len(verts)
                index[key] = k
                verts.append((co.x, co.y, co.z))
                norms.append((n.x, n.y, n.z))
            tri.append(k)
        tris.append(tuple(tri))
    eval_ob.to_mesh_clear()
    return mkbf.Part(name, material, verts, norms, tris)


# --------------------------------------------------------------------- preview
PALETTE = {0: (0.62, 0.68, 0.74, 1), 1: (0.92, 0.94, 0.96, 1), 2: (0.16, 0.17, 0.19, 1),
           3: (0.42, 0.20, 0.62, 1), 4: (0.09, 0.09, 0.10, 1)}


def preview(parts, path, res=900):
    for ob, m in parts:
        mat = bpy.data.materials.get("mk%d" % m)
        if mat is None:
            mat = bpy.data.materials.new("mk%d" % m)
            mat.use_nodes = True
            b = mat.node_tree.nodes.get("Principled BSDF")
            b.inputs["Base Color"].default_value = PALETTE[m]
            b.inputs["Roughness"].default_value = 0.35 if m in (0, 1) else 0.6
            b.inputs["Metallic"].default_value = 0.9 if m in (0, 1, 4) else 0.1
        ob.data.materials.append(mat)

    xs, ys = [], []
    for ob, _ in parts:
        for c in ob.bound_box:
            w = ob.matrix_world @ Vector(c)
            xs.append(w.x); ys.append(w.y)
    cx, cy = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2
    span = max(max(xs) - min(xs), max(ys) - min(ys)) * 1.12

    cam_data = bpy.data.cameras.new("cam")
    cam_data.type = 'ORTHO'
    cam_data.ortho_scale = span
    cam = bpy.data.objects.new("cam", cam_data)
    cam.location = (cx, cy, 3.0)
    bpy.context.collection.objects.link(cam)
    bpy.context.scene.camera = cam

    for loc, energy in (((cx - 1.2, cy - 0.6, 2.4), 900), ((cx + 1.4, cy + 1.0, 1.8), 500),
                        ((cx, cy + 0.2, -2.5), 260)):
        l = bpy.data.lights.new("l", 'POINT')
        l.energy = energy
        lo = bpy.data.objects.new("l", l)
        lo.location = loc
        bpy.context.collection.objects.link(lo)

    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE'
    sc.render.resolution_x = sc.render.resolution_y = res
    sc.render.film_transparent = False
    sc.world = bpy.data.worlds.new("w")
    sc.world.use_nodes = True
    sc.world.node_tree.nodes["Background"].inputs[0].default_value = (0.05, 0.055, 0.07, 1)
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    return path


# ------------------------------------------------------------------------ main
def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    def opt(flag):
        return argv[argv.index(flag) + 1] if flag in argv else None

    parts = build()
    for ob, _ in parts:
        finish(ob)

    out_png = opt("--preview")
    if out_png:
        preview(parts, out_png)
        print("PREVIEW", out_png)

    out_blend = opt("--save")
    if out_blend:
        bpy.ops.wm.save_as_mainfile(filepath=out_blend)
        print("BLEND", out_blend)

    out_mkbf = opt("--export")
    if out_mkbf:
        built = [part_from(ob, ob.name, m) for ob, m in parts]
        xs = [v[0] for p in built for v in p.verts]
        ys = [v[1] for p in built for v in p.verts]
        zs = [v[2] for p in built for v in p.verts]
        mkbf.write(out_mkbf, built,
                   grip_socket=(0.0, 0.0, 0.0), basis_euler=(0.0, 90.0, 0.0),
                   intended_scale=9.43)
        print("EXPORT %s  parts=%d verts=%d tris=%d" %
              (out_mkbf, len(built), sum(len(p.verts) for p in built), sum(len(p.tris) for p in built)))
        print("BBOX x[%.3f,%.3f] y[%.3f,%.3f] z[%.3f,%.3f]" %
              (min(xs), max(xs), min(ys), max(ys), min(zs), max(zs)))


main()
