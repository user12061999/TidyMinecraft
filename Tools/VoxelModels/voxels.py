"""Voxel items: a 12 x 12 x 12 grid standing on y = 0. One voxel is 1/15 unit, one grain cell of Cedar.shader.

Occlusion is baked into the vertex colours, so corners and undersides are dark without any light in the scene.
"""
import math

import numba as nb
import numpy as np

SIZE = 12
VOXEL = 1 / 15
DARKEST = .62  # Brightness of a fully hidden corner.
REACH = 5.5    # How far a voxel darkens others, in voxels.
LEVELS = 64    # Steps of brightness. Faces of equal colour and brightness are merged.


def rgb(color):
    return [int(color[i:i + 2], 16) for i in (0, 2, 4)]


def sphere(count):
    """Directions spread evenly over a sphere."""
    i = np.arange(count) + .5
    pitch = np.arccos(1 - 2 * i / count)
    turn = math.pi * (1 + 5 ** .5) * i
    return np.stack([np.cos(turn) * np.sin(pitch), np.cos(pitch), np.sin(turn) * np.sin(pitch)], -1)


class Grid:
    """A colour is a hex string, or a function of the voxel x, y, z that returns one. x and z of 0 face the player."""

    def __init__(self):
        self.solid = np.zeros((SIZE, SIZE, SIZE), bool)
        self.color = np.zeros((SIZE, SIZE, SIZE, 3), np.uint8)
        self.index = np.stack(np.meshgrid(*[np.arange(SIZE)] * 3, indexing="ij"), -1)

    def put(self, mask, color):
        self.solid |= mask
        for at in np.argwhere(mask):
            self.color[tuple(at)] = rgb(color(*at) if callable(color) else color)

    def inside(self, x0, y0, z0, x1, y1, z1):
        return ((self.index >= [x0, y0, z0]) & (self.index <= [x1, y1, z1])).all(-1)

    def box(self, x0, y0, z0, x1, y1, z1, color):
        """Both corners are included."""
        self.put(self.inside(x0, y0, z0, x1, y1, z1), color)

    def cut(self, *box):
        self.solid &= ~self.inside(*box)

    def dot(self, x, y, z, color):
        self.solid[x, y, z] = True
        self.color[x, y, z] = rgb(color)

    def ellipsoid(self, center, radius, color, power=2., keep=None):
        """A higher power gives a boxier shape."""
        mask = (np.abs((self.index + .5 - np.array(center, float)) / np.array(radius, float)) ** power).sum(-1) <= 1
        self.put(mask if keep is None else mask & keep(self.index), color)

    def cylinder(self, x, z, y0, y1, radius, color, power=2.):
        """The radius may be a function of y."""
        p = self.index + .5
        radius = np.maximum(np.broadcast_to(radius(p[..., 1] - .5) if callable(radius) else radius, self.solid.shape), 0)
        round_ = np.abs(p[..., 0] - x) ** power + np.abs(p[..., 2] - z) ** power <= radius ** power
        self.put(round_ & (p[..., 1] >= y0) & (p[..., 1] <= y1 + 1), color)

    def paint(self, axis, side, spots, color):
        """Recolours the first solid voxel seen along an axis. Spots give the other two coordinates in x, y, z order."""
        for spot in spots:
            at = list(spot)
            at.insert(axis, slice(None))
            hit = np.nonzero(self.solid[tuple(at)])[0]
            if len(hit):
                at[axis] = hit[0] if side < 0 else hit[-1]
                self.color[tuple(at)] = rgb(color)


@nb.njit(cache=True)
def open_sky(solid, point, normal, rays):
    """Share of the light that reaches a point, from 0 to 1."""
    hidden = 0.
    total = 0.
    for ray in rays:
        weight = ray[0] * normal[0] + ray[1] * normal[1] + ray[2] * normal[2]
        if weight <= .05:
            continue
        total += weight
        step = .35
        while step < REACH:
            p = point + normal * .12 + ray * step
            i, j, k = int(np.floor(p[0])), int(np.floor(p[1])), int(np.floor(p[2]))
            if j < 0 or (0 <= i < SIZE and j < SIZE and 0 <= k < SIZE and solid[i, j, k]):
                hidden += weight * (1 - step / REACH)
                break
            step += .35
    return 1 - hidden / total


@nb.njit(cache=True)
def visible_faces(solid, rays):
    """Voxel, axis, side and the light at the four corners of every face that can be seen."""
    faces = []
    for i in range(SIZE):
        for j in range(SIZE):
            for k in range(SIZE):
                if not solid[i, j, k]:
                    continue
                for axis in range(3):
                    for side in (-1, 1):
                        q = [i, j, k]
                        q[axis] += side
                        if 0 <= q[0] < SIZE and 0 <= q[1] < SIZE and 0 <= q[2] < SIZE and solid[q[0], q[1], q[2]]:
                            continue
                        if axis == 1 and side < 0 and j == 0:
                            continue
                        normal = np.zeros(3)
                        normal[axis] = side
                        light = np.zeros(4)
                        u, v = (axis + 1) % 3, (axis + 2) % 3
                        for c in range(4):
                            p = np.array([float(i), float(j), float(k)])
                            p[axis] += (side + 1) // 2
                            p[u] += c in (1, 2)
                            p[v] += c > 1
                            # Look from just inside the face, so light does not leak through the corner itself.
                            middle = np.array([i + .5, j + .5, k + .5])
                            middle[axis] = p[axis]
                            light[c] = open_sky(solid, p + (middle - p) * .12, normal, rays)
                        faces.append((i, j, k, axis, side, light[0], light[1], light[2], light[3]))
    return faces


def mesh(grid):
    """Positions, normals, colours (0 to 1, alpha is the grain) and triangles."""
    planes = {}
    for i, j, k, axis, side, *light in visible_faces(grid.solid, sphere(160)):
        at = [i, j, k]
        level = tuple(int(round((DARKEST + (1 - DARKEST) * min(1., x)) * LEVELS)) for x in light)
        cell = at[(axis + 1) % 3], at[(axis + 2) % 3]
        planes.setdefault((axis, side, at[axis]), {})[cell] = tuple(grid.color[i, j, k]), level
    positions, normals, colors, triangles = [], [], [], []
    for (axis, side, depth), cells in planes.items():
        done = set()
        for u, v in sorted(cells):
            if (u, v) in done:
                continue
            color, level = cells[u, v]
            w = h = 1
            if len(set(level)) == 1:
                def same(a, b):
                    return (a, b) not in done and cells.get((a, b)) == (color, level)
                while same(u + w, v):
                    w += 1
                while all(same(u + x, v + h) for x in range(w)):
                    h += 1
            done.update((u + x, v + y) for x in range(w) for y in range(h))
            corners = (u, v), (u + w, v), (u + w, v + h), (u, v + h)
            order = (0, 1, 2, 3) if side > 0 else (0, 3, 2, 1)
            first = len(positions)
            for c in order:
                p, n = np.zeros(3), np.zeros(3)
                p[axis] = depth + (side + 1) // 2
                p[(axis + 1) % 3], p[(axis + 2) % 3] = corners[c]
                n[axis] = side
                positions.append((p - (SIZE / 2, 0, SIZE / 2)) * VOXEL)
                normals.append(n)
                colors.append([min(1, x / 255 * (level[c] / LEVELS)) for x in color] + [0])
            a, b, c, d = (level[i] for i in order)
            triangles += split(first, first + 1, first + 2, first + 3, a + c >= b + d)
    return np.array(positions), np.array(normals), np.array(colors), np.array(triangles)


def split(a, b, c, d, along_ac):
    """Two triangles of a quad. The diagonal joins the brighter corners, so shading stays even."""
    return [[a, b, c], [a, c, d]] if along_ac else [[a, b, d], [b, c, d]]
