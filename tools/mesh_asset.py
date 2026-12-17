"""Write the project's Unity 6000.3 text mesh layout (position, normal, UV0)."""
from pathlib import Path
import math
import re
import struct

PROJECT = Path(__file__).resolve().parents[1] / "VesselExplorer" / "Assets" / "_Project"
MODELS = PROJECT / "Art/Models"
DISC = MODELS / "Cells/rbc_disc.mesh"


def bounds(points, indent):
    coords = list(zip(*points))
    center = [(min(c) + max(c)) / 2 for c in coords]
    extent = [(max(c) - min(c)) / 2 for c in coords]
    def xyz(v):
        return "{x: %.9g, y: %.9g, z: %.9g}" % tuple(v)
    return f"{indent}m_Center: {xyz(center)}\n{indent}m_Extent: {xyz(extent)}"


def write_asset(path, name, parts):
    # One disjoint index range per material. Unity's baseVertex keeps each range 16-bit.
    src = DISC.read_text()
    if 'serializedVersion: 12' not in src or 'm_IndexFormat: 0' not in src:
        raise ValueError("Expected a Unity 6000.3 16-bit mesh template")
    vertex_data, index_data = bytearray(), bytearray()
    submeshes, points = [], []
    for vertices, triangles, uv in parts:
        if not (0 < len(vertices) < 65536 and len(vertices) == len(uv) and triangles):
            raise ValueError("Invalid submesh sizes")
        base = len(points)
        points.extend(vertices)
        submeshes.append(f"""  - serializedVersion: 2
    firstByte: {len(index_data)}
    indexCount: {3 * len(triangles)}
    topology: 0
    baseVertex: {base}
    firstVertex: {base}
    vertexCount: {len(vertices)}
    localAABB:
{bounds(vertices, '      ')}
""")
        normals = [[0., 0., 0.] for v in vertices]
        for tri in triangles:
            if min(tri) < 0 or max(tri) >= len(vertices):
                raise ValueError("Bad triangle index")
            index_data.extend(struct.pack('<3H', *tri))
            a, b, c = (vertices[i] for i in tri)
            x,y,z = (p-q for p,q in zip(b,a))
            u,v,w = (p-q for p,q in zip(c,a))
            cross = (y*w-z*v, z*u-x*w, x*v-y*u)
            if math.hypot(*cross) < 1e-9:
                raise ValueError("Degenerate triangle")
            for i in tri:
                for j in range(3):
                    normals[i][j] += cross[j]
        for p, n, tex in zip(vertices, normals, uv):
            length = math.hypot(*n)
            vertex_data.extend(struct.pack('<8f', *p, *(f / length for f in n), *tex))
    src = re.sub('  m_Name: [^\n]*', '  m_Name: ' + name, src, count=1)
    src = src[:src.index('  m_SubMeshes:')] + '  m_SubMeshes:\n' + ''.join(submeshes) + src[src.index('  m_Shapes:'):]
    fields = {'m_IndexBuffer':index_data.hex(), 'm_VertexCount':len(points),
              'm_DataSize':len(vertex_data), '_typelessdata':vertex_data.hex()}
    for key, value in fields.items():
        src, count = re.subn(key + ': [^\n]*', key + ': ' + str(value), src)
        if count != 1:
            raise ValueError(key)
    src = src[:src.index('  m_LocalAABB:')] + '  m_LocalAABB:\n' + bounds(points, '    ') + '\n' + src[src.index('  m_MeshUsageFlags:'):]
    lod = src.index('    - serializedVersion: 2', src.index('  m_MeshLodInfo:'))
    src = src[:lod] + src[lod:] * len(parts)
    if not path.exists() or path.read_text() != src:
        path.write_text(src)
    print(name, len(points), 'vertices, triangles per material', [len(t) for _,t,_ in parts])
