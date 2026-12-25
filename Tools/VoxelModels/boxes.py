"""Models made of boxes, with occlusion baked into the vertex colours."""
import math

import numba as nb
import numpy as np

from voxels import rgb, sphere, split


@nb.njit(parallel=True, cache=True)
def open_sky(points, normals, low, high, rays, reach, ground):
    """Share of the light that reaches each point, from 0 to 1."""
    out = np.ones(len(points))
    for i in nb.prange(len(points)):
        normal = normals[i]
        point = points[i] + normal * .004
        hidden = 0.
        total = 0.
        for ray in rays:
            weight = ray[0] * normal[0] + ray[1] * normal[1] + ray[2] * normal[2]
            if weight <= .03:
                continue
            total += weight
            nearest = reach
            if ground and ray[1] < -1e-6:
                nearest = min(nearest, max(0., -point[1] / ray[1]))
            for b in range(len(low)):
                enter = 0.
                leave = nearest
                for a in range(3):
                    if abs(ray[a]) < 1e-9:
                        if point[a] <= low[b, a] or point[a] >= high[b, a]:
                            enter = 1e9
                    else:
                        x = (low[b, a] - point[a]) / ray[a]
                        y = (high[b, a] - point[a]) / ray[a]
                        if x > y:
                            x, y = y, x
                        enter = max(enter, x)
                        leave = min(leave, y)
                    if enter >= leave:
                        break
                if enter < leave:
                    nearest = enter
            if nearest < reach:
                hidden += weight * (1 - nearest / reach)
        out[i] = 1 - hidden / total
    return out


def darken(color, light, darkest, rich):
    """Rich keeps the shade colourful instead of grey."""
    return np.power(np.maximum(color, 1e-3), 1 + rich * (1 - light)) * (darkest + (1 - darkest) * light)


class Boxes:
    def __init__(self):
        self.boxes = []

    def add(self, x, y, z, w, h, d, color, grain=0., cell=None, skip=""):
        """Centre and size. Grain: 0 flecks, 1 long boards. Cell overrides the face size. Skip drops faces, as "+x-y"."""
        self.boxes.append((x, y, z, w, h, d, color, grain, cell, skip))

    def span(self, x0, y0, z0, x1, y1, z1, color, grain=0., **more):
        """Two opposite corners."""
        self.add((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2, abs(x1 - x0), abs(y1 - y0), abs(z1 - z0), color, grain, **more)

    def mesh(self, cell=.22, reach=.9, ground=True, darkest=.55, rich=.75):
        """Positions, normals, colours (0 to 1, alpha is the grain) and triangles. Faces are cut into cells for smooth shade."""
        numbers = np.array([b[:6] for b in self.boxes], float)
        low, high = numbers[:, :3] - numbers[:, 3:] / 2, numbers[:, :3] + numbers[:, 3:] / 2
        faces = []
        for k, (*_, color, grain, own, skip) in enumerate(self.boxes):
            for axis in range(3):
                for side in (-1, 1):
                    if ("+" if side > 0 else "-") + "xyz"[axis] in skip:
                        continue
                    face = self.face(low, high, k, axis, side, own or cell, ground)
                    if face:
                        faces.append(face + (color, grain))
        points = np.concatenate([f[0] for f in faces])
        normals = np.concatenate([np.tile(f[1], (len(f[0]), 1)) for f in faces])
        # Sample slightly inside the face, so boxes that touch its edge are seen instead of started in.
        middle = np.concatenate([np.tile(f[0].mean(0), (len(f[0]), 1)) for f in faces])
        light = open_sky(points + (middle - points) * .02, normals, low, high, sphere(192), reach, ground)
        out, first, used = ([], [], [], []), 0, 0
        for p, normal, hidden, side, color, grain in faces:
            a = light[used:used + len(p)]
            used += len(p)
            nu, nv = hidden.shape
            if nu * nv > 1 and a.max() - a.min() < .07 and not hidden.any():
                # Evenly lit: one quad will do.
                corners = [0, 0, -1, -1], [0, -1, 0, -1]
                p = p.reshape(nu + 1, nv + 1, 3)[corners]
                a = np.full(4, a.mean()) if a.max() - a.min() > .02 else a.reshape(nu + 1, nv + 1)[corners]
                nu = nv = 1
                hidden = np.zeros((1, 1), bool)
            c = np.clip(darken(np.array(rgb(color))[None] / 255, a[:, None], darkest, rich), 0, 1)
            out[0].append(p)
            out[1].append(np.tile(normal, (len(p), 1)))
            out[2].append(np.concatenate([c, np.full((len(p), 1), grain)], 1))
            for i in range(nu):
                for j in range(nv):
                    if hidden[i, j]:
                        continue
                    row, next_ = i * (nv + 1) + j, (i + 1) * (nv + 1) + j
                    quad = [row, next_, next_ + 1, row + 1] if side > 0 else [row, row + 1, next_ + 1, next_]
                    out[3].extend(split(*(first + q for q in quad), a[quad[0]] + a[quad[2]] >= a[quad[1]] + a[quad[3]]))
            first += len(p)
        points, normals, colors, triangles = (np.concatenate(out[i]) if i < 3 else np.array(out[i]) for i in range(4))
        used = np.unique(triangles)
        renumber = np.full(len(points), -1)
        renumber[used] = np.arange(len(used))
        return points[used], normals[used], colors[used], renumber[triangles]

    @staticmethod
    def face(low, high, k, axis, side, step, ground):
        """Grid points of one face, and which of its cells are covered. None when nothing shows."""
        u, v = (axis + 1) % 3, (axis + 2) % 3
        plane = high[k, axis] if side > 0 else low[k, axis]
        if ground and axis == 1 and side < 0 and plane < .002:
            return None
        nu, nv = (max(1, math.ceil((high[k, a] - low[k, a]) / step - 1e-6)) for a in (u, v))
        gu, gv = np.linspace(low[k, u], high[k, u], nu + 1), np.linspace(low[k, v], high[k, v], nv + 1)
        points = np.zeros(((nu + 1) * (nv + 1), 3))
        points[:, axis], points[:, u], points[:, v] = plane, np.repeat(gu, nv + 1), np.tile(gv, nu + 1)
        # A cell is covered when one other box hides all of it.
        near, far = np.zeros((nu * nv, 3)), np.zeros((nu * nv, 3))
        near[:, axis] = far[:, axis] = plane + side * .003
        near[:, u], far[:, u] = np.repeat(gu[:-1], nv), np.repeat(gu[1:], nv)
        near[:, v], far[:, v] = np.tile(gv[:-1], nu), np.tile(gv[1:], nu)
        covered = ((near[:, None] >= low[None] - 1e-9) & (far[:, None] <= high[None] + 1e-9)).all(-1).any(1).reshape(nu, nv)
        if covered.all():
            return None
        normal = np.zeros(3)
        normal[axis] = side
        return points, normal, covered, side
