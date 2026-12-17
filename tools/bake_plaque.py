"""Illustrative cutaway: a cap with a beveled opening, lipid core and four nodules."""
import math
from mesh_asset import MODELS, write_asset


def surface(profiles, segments, transform):
    points, triangles, uv, prev = [], [], [], []
    for row, (z, radius) in enumerate(profiles):
        ring = []
        for j in range(segments if radius else 1):
            t = math.tau * j / segments
            ring.append(len(points))
            points.append(transform(radius * math.cos(t), radius * math.sin(t), z))
            uv.append((j / segments, row / (len(profiles) - 1)))
        if prev:
            for j in range(segments):
                a, b = prev[j % len(prev)], prev[(j + 1) % len(prev)]
                c, d = ring[(j + 1) % len(ring)], ring[j % len(ring)]
                if a != b:
                    triangles.append((a, b, c))
                if c != d:
                    triangles.append((a, c, d))
        prev = ring
    return points, triangles, uv


def lesion(x, y, z):
    # +Y faces the lumen, -Z faces approaching viewers. Use the same mapping
    # along both sides of the material seam to avoid holes in the cutaway.
    contour = (1 + 0.17*x*y + 0.085*math.sin(5*x + 3*y + z)
               + 0.072*math.sin(8*y - x) + 0.028*math.cos(13*x - 3*z))
    # Shift the section off-center and undulate its edges without moving the base.
    x = x + 0.17*z
    y = 0.86*y - 0.10*z + 0.06*math.sin(4*x)
    z = z + 0.042*math.cos(12*x + 5*y)*math.sin(8*y)
    return (0.88*x*contour, -0.12 + 0.78*(0.60*z - 0.80*y)*contour,
            1.16*(-0.80*z - 0.60*y)*contour)


def build():
    cap = [(-1.,0.),(-.92,.40),(-.70,.73),(-.38,.91),(-.05,1.),
           (.21,.99),(.44,.90),(.63,.79),(.72,.70),(.73,.65),(.64,.61),(.54,.595)]
    core = [cap[-1], (.55,.50),(.59,.37),(.57,.21),(.61,.095),(.62,0.)]
    deposits = ([], [], [])
    for x,y,z,r in [(-.33,.17,.534,.13),(-.18,.26,.55,.074),(.31,-.24,.55,.11),(.39,-.14,.535,.058)]:
        points, triangles, uv = surface([(-1,0),(-.6,.81),(.12,1),(.78,.62),(1,0)], 6,
                lambda a,b,c: lesion(x + r*a, y + r*b, z + r*c))
        base = len(deposits[0])
        deposits[0].extend(points)
        deposits[1].extend(tuple(i + base for i in tri) for tri in triangles)
        deposits[2].extend(uv)
    return [surface(cap, 32, lesion), surface(core, 32, lesion), deposits]


if __name__ == '__main__':
    write_asset(MODELS/'Plaque/plaque_section.mesh', 'plaque_section', build())
