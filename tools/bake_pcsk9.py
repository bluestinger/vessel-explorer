"""Bake pdb_to_obj.py output into four CPK submeshes without Unity OBJ merging."""
from mesh_asset import MODELS, write_asset

FOLDER = MODELS / "Imported/PCSK9"


def read_groups(source):
    groups = {}
    total = 0
    for line in source.read_text().splitlines():
        if line.startswith("usemtl "):
            name = line.split()[1]
            if name in groups:
                raise ValueError("Expected one contiguous group per element")
            base = total + 1
            vertices, indices = [], []
            groups[name] = vertices, indices
        elif line.startswith("v "):
            x, y, z = map(float, line.split()[1:])
            vertices.append((-x, y, z))  # same mirror as the Unity OBJ importer
            total += 1
        elif line.startswith("f "):
            a, b, c = (int(index) - base for index in line.split()[1:])
            indices.append((a, c, b))
    if set(groups) != {"cpk_c", "cpk_n", "cpk_o", "cpk_s"}:
        raise ValueError("Expected C/N/O/S in the 2P4E model")
    return [(vs, ts, [(0., 0.)] * len(vs))
            for vs, ts in (groups['cpk_' + el] for el in 'cnos')]


if __name__ == "__main__":
    write_asset(FOLDER / 'pcsk9_cpk.mesh', 'pcsk9_cpk',
                read_groups(FOLDER / 'pcsk9_2p4e.obj'))
