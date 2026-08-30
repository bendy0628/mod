"""MKBF v2 writer.

The binary format HowToFish.MoreKnives.EmbeddedKnifeMesh reads. Layout, all
little-endian, no padding:

    'MKBF'                                   4 bytes
    int32   version (2)
    int32   partCount                        1..128
    vec3    gripSocketPosition
    vec3    gripSocketEuler
    vec3    canonicalBasisEuler
    float   intendedScale                    0 < s <= 1000
    vec3    mechanicalPivot.bite
    vec3    mechanicalPivot.blade
    vec3    mechanicalPivot.safe
    per part:
        int32 nameLen, name utf8             len 0..1024
        int32 groupLen, group utf8           empty for a knife with no mechanism
        int32 materialId                     0..4  Blade Edge Grip Accent Dark
        vec3  groupPivot
        int32 vertexCount                    1..500000
        int32 indexCount                     1..2000000, divisible by 3
        vertexCount * vec3 position
        vertexCount * vec3 normal
        indexCount  * int32 index

Coordinates go through unchanged: the model is authored in Unity's model space
already (X across, Y long, Z thickness) and the winding convention was read off
the shipped ButterflyV4 data - normal == cross(v1-v0, v2-v0), the same as
Blender's - so nothing needs flipping.

The loader rejects a file with trailing bytes, so the writer must not pad.
"""

import struct


class Part:
    def __init__(self, name, material, verts, normals, tris, group="", group_pivot=(0.0, 0.0, 0.0)):
        assert len(verts) == len(normals), (name, len(verts), len(normals))
        assert 0 < len(verts) <= 500000, (name, len(verts))
        assert 0 < len(tris) * 3 <= 2000000, (name, len(tris))
        assert 0 <= material <= 4, (name, material)
        for t in tris:
            for i in t:
                assert 0 <= i < len(verts), (name, i, len(verts))
        self.name = name
        self.material = material
        self.verts = verts
        self.normals = normals
        self.tris = tris
        self.group = group
        self.group_pivot = group_pivot


def _v3(f, v):
    f.write(struct.pack("<fff", float(v[0]), float(v[1]), float(v[2])))


def _s(f, text):
    raw = text.encode("utf-8")
    assert len(raw) <= 1024, text
    f.write(struct.pack("<i", len(raw)))
    f.write(raw)


def write(path, parts, grip_socket=(0, 0, 0), grip_euler=(0, 0, 0),
          basis_euler=(0, 0, 0), intended_scale=1.0,
          pivot_bite=(0, 0, 0), pivot_blade=(0, 0, 0), pivot_safe=(0, 0, 0)):
    assert 0 < len(parts) <= 128, len(parts)
    assert 0.0 < intended_scale <= 1000.0, intended_scale
    with open(path, "wb") as f:
        f.write(b"MKBF")
        f.write(struct.pack("<ii", 2, len(parts)))
        _v3(f, grip_socket)
        _v3(f, grip_euler)
        _v3(f, basis_euler)
        f.write(struct.pack("<f", float(intended_scale)))
        _v3(f, pivot_bite)
        _v3(f, pivot_blade)
        _v3(f, pivot_safe)
        for p in parts:
            _s(f, p.name)
            _s(f, p.group)
            f.write(struct.pack("<i", p.material))
            _v3(f, p.group_pivot)
            f.write(struct.pack("<ii", len(p.verts), len(p.tris) * 3))
            for v in p.verts:
                _v3(f, v)
            for n in p.normals:
                _v3(f, n)
            for t in p.tris:
                f.write(struct.pack("<iii", t[0], t[1], t[2]))
    return path
