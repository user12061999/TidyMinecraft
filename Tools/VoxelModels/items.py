"""The things to collect. Each fills the 12 x 12 x 12 grid, so pieces stack without gaps."""
import numpy as np

import voxels
from voxels import Grid


def apple():
    g = Grid()
    skin = lambda x, y, z: "F2614E" if y >= 8 else "E8483E" if y >= 5 else "D93A3A" if y >= 3 else "B92C38" if y >= 1 else "98232F"
    g.ellipsoid((6, 4.55, 6), (5.9, 4.9, 5.9), skin, 2.9)
    g.cut(5, 9, 5, 6, 9, 6)
    g.box(5, 8, 5, 6, 8, 6, "A82A35")
    g.box(5, 8, 6, 5, 11, 6, "6B4430")
    g.dot(5, 11, 6, "8A5A3C")
    for x, z in ((6, 6), (7, 6), (8, 6), (7, 5), (8, 5), (9, 5), (8, 4)):
        g.dot(x, 11 if x > 6 else 10, z, "8BD146" if (x + z) % 2 else "6FBE3C")
    g.paint(2, -1, ((2, 6), (2, 7), (3, 7)), "FFB7A3")
    g.paint(2, -1, ((3, 6),), "F98A76")
    return g


def log():
    g = Grid()
    bark = lambda x, y, z: ("7A4B30", "96613C", "A9744A", "8A5736")[((x if z in (0, 1, 10, 11) else z) * 5 + (y // 4) * 3 + (x * z) % 2) % 4]
    g.cylinder(6, 6, 0, 11, 5.75, bark, 3.2)
    g.cylinder(6, 6, 0, 0, 5.75, "5F3926", 3.2)
    # Sunken top with square rings.
    dx, y, dz = np.abs(g.index[..., 0] - 5.5), g.index[..., 1], np.abs(g.index[..., 2] - 5.5)
    ring, core = np.maximum(dx, dz), dx ** 3 + dz ** 3 < 4.9 ** 3
    g.solid &= ~((y >= 11) & (ring < 4.6) & core)
    for radius, color in ((9, "E9BE7C"), (3.6, "CF9A5B"), (2.6, "F1CD8E"), (1.6, "D9A566"), (.6, "A86E3E")):
        g.put(g.solid & (y == 10) & (ring <= radius) & core, color)
    g.box(0, 5, 5, 0, 7, 7, "7A4B30")
    g.dot(0, 6, 6, "F1CD8E")
    g.paint(2, -1, ((3, 3), (3, 4), (8, 7), (8, 8), (5, 1)), "5F3926")
    return g


def crystal():
    g = Grid()
    p = g.index + .5

    def spire(x, z, height, radius, tip, colors):
        dx, dz = np.abs(p[..., 0] - x), np.abs(p[..., 2] - z)
        r = np.where(p[..., 1] > height - tip, radius * np.ceil(height - p[..., 1]) / (tip + 1) + .35, radius)

        def shade(i, j, k):
            up = (j + .5) / height
            tone = 0 if j >= height - 1 else 1 if j >= height - tip else 2 if up > .42 else 3 if up > .16 else 4
            if i + .5 < x and k + .5 < z and tone > 1 and abs(abs(i + .5 - x) - abs(k + .5 - z)) < 1.1:
                tone -= 1  # Glint on the front edge.
            return colors[tone]
        g.put((np.maximum(dx, dz) <= r) & (dx + dz <= r * 1.52 + .2) & (p[..., 1] < height), shade)

    light = "F0FEFF", "86E8FB", "3FC4F1", "259FE0", "1B79C4"
    deep = "DDFBFF", "6FDDF8", "30B2EA", "1F8DD4", "1868B2"
    spire(7.5, 8, 12, 3.3, 4, light)
    spire(3, 6, 8, 2.2, 3, deep)
    spire(8.5, 2.6, 7, 2.2, 3, deep)
    spire(4.5, 2.5, 4, 1.4, 2, light)
    spire(3, 10.5, 4, 1.2, 2, light)
    return g


def gold():
    g = Grid()

    def bar(x, z, width, depth, y):
        for i, color in enumerate(("D98718", "E79A22", "F2AC2C", "FBBC38", "FFCB48", "FFE06A")):
            k = i // 3
            g.box(x + k, y + i, z + k, x + width - 1 - k, y + i, z + depth - 1 - k, color)
        for dx, dz in ((1, 1), (2, 1), (3, 1), (1, 2)):
            g.dot(x + dx, y + 5, z + dz, "FFF9D2")
        g.paint(2, -1, ((x + 1, y + 2), (x + 2, y + 2)), "FFE48A")

    bar(0, 0, 12, 6, 0)
    bar(0, 6, 12, 6, 0)
    bar(1, 3, 10, 6, 6)
    g.box(4, 11, 5, 7, 11, 6, "EFAF33")
    return g


def sprout():
    g = Grid()
    pot = lambda x, y, z: ("CDBFAE", "6A9FD6", "F1E8DA")[min(y, 2)]
    g.cylinder(6, 6, 0, 2, lambda y: 2.9 + .3 * y, pot, 3.4)
    g.cylinder(6, 6, 3, 4, 4.3, lambda x, y, z: "FFFAEC" if y > 3 else "E3D8C8", 3.4)
    g.cut(3, 4, 3, 8, 4, 8)
    g.cylinder(6, 6, 3, 3, 3.2, "5A3B2D", 3)
    g.box(5, 4, 5, 6, 8, 6, "4F9A3B")
    greens = "4FA23A", "66BA41", "86D24A", "B4EB62", "D8F98E"

    def leaf(axis, side, y, tone):
        """Grows out along x (axis 0) or z (axis 1)."""
        for out, width, up in ((1, 1, 0), (2, 2, 0), (3, 2, 1), (4, 2, 1), (5, 1, 1)):
            for across in range(5 - width, 7 + width):
                at = [across, across]
                at[axis] = 6 + out if side > 0 else 5 - out
                x, z = at
                g.dot(x, y + up, z, greens[min(4, tone + (across == 6) + (out == 5))])
                if out < 4:
                    g.dot(x, y + up - 1, z, greens[max(0, tone - 1)])

    leaf(0, 1, 6, 0)
    leaf(1, 1, 7, 0)
    leaf(0, -1, 7, 1)
    leaf(1, -1, 8, 2)
    g.box(4, 9, 4, 7, 9, 7, greens[3])
    g.box(5, 10, 5, 6, 10, 6, greens[4])
    g.dot(5, 11, 5, "F1FFC4")
    return g


def mushroom():
    g = Grid()
    stem = lambda x, y, z: "F6E6C8" if y > 2 else "E9CFA6"
    cap = lambda x, y, z: "F0566A" if y >= 10 else "E63E55" if y >= 8 else "D6304B" if y >= 6 else "A82544"
    g.cylinder(6, 6, 0, 1, 3.3, stem, 2.6)
    g.cylinder(6, 6, 2, 6, 2.6, stem, 2.6)
    g.ellipsoid((6, 5.2, 6), (6.05, 6.6, 6.05), cap, 2.5, lambda p: p[..., 1] >= 5)
    out = np.hypot(g.index[..., 0] - 5.5, g.index[..., 2] - 5.5)
    g.put(g.solid & (g.index[..., 1] == 5) & (out > 2.4) & (out < 4.4), "F0D3B4")
    dots = "FFF4E2"
    g.paint(1, 1, ((4, 4), (5, 4), (4, 5), (5, 5), (8, 7), (9, 7), (8, 8), (3, 8), (8, 3)), dots)
    g.paint(2, -1, ((3, 7), (4, 7), (3, 8), (4, 8), (8, 6), (9, 6), (8, 7)), dots)
    g.paint(0, -1, ((7, 4), (7, 5), (8, 4), (8, 5), (6, 8), (6, 9), (7, 9)), dots)
    return g


def carrot():
    g = Grid()
    skin = lambda x, y, z: "FFB04E" if y >= 8 else "FF9833" if y >= 6 else "FA8A27" if y >= 3 else "E8741C"
    for y, radius in enumerate((1.0, 1.6, 2.2, 2.7, 3.2, 3.7, 4.2, 4.5, 3.9)):
        g.cylinder(6, 6, y, y, radius, skin, 2.6)
    g.paint(2, -1, ((6, 6), (7, 6), (8, 6), (4, 4), (5, 4), (6, 2), (7, 2)), "D2600D")
    g.paint(0, -1, ((7, 6), (7, 7), (7, 8), (5, 4), (5, 5), (3, 6), (3, 7)), "BC530A")
    g.paint(2, -1, ((3, 7), (4, 7), (3, 6)), "FFDCA0")
    g.box(5, 9, 5, 6, 11, 6, "43993F")
    g.box(5, 11, 5, 6, 11, 6, "8AD65C")
    for x, z, dx, dz, color in ((3, 5, -1, 0, "5DB54A"), (5, 3, 0, -1, "5DB54A"), (7, 5, 1, 0, "43993F"), (5, 7, 0, 1, "2F7F38")):
        g.box(x, 9, z, x + 1, 9, z + 1, "2F7F38")  # Four sprigs that bend outwards.
        g.box(x + dx, 10, z + dz, x + dx + 1, 10, z + dz + 1, color)
    return g


def elixir():
    g = Grid()
    glass = "8E35DB", "9F42E6", "B152EF", "C565F6", "D97BFB", "FFC4FF", "9BE6F4", "B8F2FB", "B8F2FB", "E4FDFF"
    for y, radius in enumerate((5.4, 5.8, 5.5, 5.0, 4.4, 3.8, 3.1, 2.5, 2.2, 2.9)):
        g.cylinder(6, 6, y, y, radius, glass[y], 2.7)
    g.cylinder(6, 6, 10, 11, 2.1, lambda x, y, z: "D29A60" if y > 10 else "A9703F", 3.5)
    g.paint(2, -1, ((3, 3), (3, 2), (4, 4), (3, 1)), "FFE6FF")
    g.paint(2, -1, ((7, 2), (8, 1), (6, 3)), "E7A6FF")
    g.paint(0, -1, ((3, 7), (1, 4), (2, 8)), "C97DF7")
    g.paint(2, -1, ((5, 7), (4, 6)), "FFFFFF")
    return g


ALL = {f.__name__.capitalize(): lambda f=f: voxels.mesh(f()) for f in (apple, log, crystal, sprout, gold, mushroom, carrot, elixir)}
