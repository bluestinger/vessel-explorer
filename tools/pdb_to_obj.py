#!/usr/bin/env python3
"""Convert a RCSB PDB file into a CPK-colored OBJ molecular mesh.

Usage: python3 -I pdb_to_obj.py <in.pdb> <out.obj> <out.mtl>
Space-filling representation: one subdivided octahedron per heavy atom,
CPK element radii/colors. Output units = Angstrom (normalized in Unity).
"""
import sys
import math

RADII = {"c": 1.70, "n": 1.55, "o": 1.52, "s": 1.80}
COLORS = {
    "c": (0.55, 0.55, 0.55),
    "n": (0.20, 0.35, 0.90),
    "o": (0.90, 0.20, 0.15),
    "s": (0.95, 0.85, 0.20),
}
SKIP_RES = {"HOH", "WAT", "SOL"}


def octahedron_faces():
    """Subdivided-once octahedron: 18 verts, 32 tris, unit radius."""
    base_v = [(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)]
    base_f = [(0, 2, 4), (2, 1, 4), (1, 3, 4), (3, 0, 4), (2, 0, 5), (1, 2, 5), (3, 1, 5), (0, 3, 5)]
    verts = [tuple(float(c) for c in v) for v in base_v]
    faces = [tuple(f) for f in base_f]
    # one subdivision pass
    mid_cache = {}

    def midpoint(a, b):
        key = (min(a, b), max(a, b))
        if key not in mid_cache:
            va, vb = verts[a], verts[b]
            m = tuple((va[i] + vb[i]) / 2 for i in range(3))
            norm = math.sqrt(sum(c * c for c in m)) or 1.0
            verts.append(tuple(c / norm for c in m))
            mid_cache[key] = len(verts) - 1
        return mid_cache[key]

    new_faces = []
    for a, b, c in faces:
        ab, bc, ca = midpoint(a, b), midpoint(b, c), midpoint(c, a)
        new_faces += [(a, ab, ca), (ab, b, bc), (ca, bc, c), (ab, bc, ca)]
    return verts, new_faces


def main():
    src, out_obj, out_mtl = sys.argv[1], sys.argv[2], sys.argv[3]
    atoms = []  # (element, (x,y,z))
    seen = set()
    for line in open(src, errors="replace"):
        rec = line[:6]
        if rec not in ("ATOM  ", "HETATM"):
            continue
        res = line[17:20].strip()
        alt = line[16]
        if res in SKIP_RES or (alt not in (" ", "A")):
            continue
        name = line[12:16].strip()
        try:
            pos = (float(line[30:38]), float(line[38:46]), float(line[46:54]))
        except ValueError:
            continue
        el = line[76:78].strip().lower()
        if not el or len(el) > 2:
            el = name[0].lower()
        if el not in RADII:  # skip H, Hg and exotic elements
            continue
        key = (el, pos)
        if key in seen:
            continue
        seen.add(key)
        atoms.append(key)

    if not atoms:
        sys.exit("no atoms parsed")

    # center at centroid
    cx = sum(p[0] for _, p in atoms) / len(atoms)
    cy = sum(p[1] for _, p in atoms) / len(atoms)
    cz = sum(p[2] for _, p in atoms) / len(atoms)

    sphere_v, sphere_f = octahedron_faces()
    tris_per_atom = len(sphere_f)

    obj = ["# PCSK9 space-filling mesh from PDB 2P4E (public domain, RCSB)",
           "# converted by pdb_to_obj.py; units: Angstrom", ""]
    mtl = ["# CPK element colors"]
    for el, col in COLORS.items():
        mtl.append(f"newmtl cpk_{el}\nKd {col[0]:.3f} {col[1]:.3f} {col[2]:.3f}\nKa 0 0 0\nNs 10\n")

    vcount = 0
    for el in RADII:
        group_atoms = [(p) for (e, p) in atoms if e == el]
        if not group_atoms:
            continue
        obj.append(f"usemtl cpk_{el}")
        obj.append(f"o atoms_{el}")
        for (x, y, z) in group_atoms:
            r = RADII[el]
            for (vx, vy, vz) in sphere_v:
                obj.append(f"v {x - cx + vx * r:.3f} {y - cy + vy * r:.3f} {z - cz + vz * r:.3f}")
            for (a, b, c) in sphere_f:
                obj.append(f"f {vcount + a + 1} {vcount + b + 1} {vcount + c + 1}")
            vcount += len(sphere_v)

    open(out_obj, "w").write("\n".join(obj) + "\n")
    open(out_mtl, "w").write("\n".join(mtl) + "\n")
    print(f"atoms: {len(atoms)}, tris: {len(atoms) * tris_per_atom}, verts: {vcount}")


if __name__ == "__main__":
    main()
