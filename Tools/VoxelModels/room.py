"""The two rooms and their furniture. The camera looks from -x, +y, -z, so walls stand at +x and +z.

Origins and the inner wall planes (x and z of 4.67) match the module positions saved in the levels.
The lantern glass sits where CabinLight.cs puts its light.
"""
import random

from boxes import Boxes

CEDAR = dict(
    floor=("F0C184", "EAB877", "F4C98E", "E7B271"), wall=("DDA468", "D69B5F", "E3AC71"),
    trim="8E5638", beam="A86948", post="673E36", dark="5B3A36", seam="8A5637",
    grass="79BF4C", drip=("62A83E", "6FB548", "559A38"), leaf=("4F9A46", "62B04E", "7CC75B"),
    dirt=("8D6046", "9A6B4D", "7F553E", "93674A"), rock=("7F7D8B", "8C8A97", "716F7E"))
WORKSHOP = dict(
    floor=("AFC3D6", "A5BACF", "B9CCDD", "9FB5CB"), wall=("6C93BD", "6389B4", "759BC4"),
    trim="3C5680", beam="4A6C9C", post="2F4468", dark="34466B", seam="54749B",
    grass="63B79C", drip=("4FA08A", "5AAE96", "45937E"), leaf=("3F8F84", "50A596", "67BBA8"),
    dirt=("6B5F86", "756992", "5F5478", "70648C"), rock=("5F6E96", "6A79A1", "546289"))
DARK, WOOD, SHELF, BROWN = "673E36", "A86948", "7A4837", "54332F"


def island(b, colors, rnd):
    """A floating piece of land under the room: grass edge, dirt, then rock with a little ore."""
    n, edge = 16, -3.82
    size, height = 8.84 / n, .34
    b.span(edge - .055, -.5, edge - .055, 5.075, -.34, 5.075, colors["grass"])
    for side in range(4):
        # Grass hanging over the edge. Odd sides are nudged so that corners do not flicker.
        nudge = .004 * (side % 2)
        x = edge - .07 + nudge
        while x < 5.0:
            end = min(5.09, x + rnd.uniform(.16, .42))
            y = -.5 - rnd.choice((.05, .1, .16, .24, .3))
            color = rnd.choice(colors["drip"])
            out = (edge - .07 if side < 2 else 5.09) + nudge
            back = out + (.1 if side < 2 else -.1)
            if side % 2:
                b.span(x, y, out, end, -.36, back, color, cell=1)
            else:
                b.span(out, y, x, back, -.36, end, color, cell=1)
            x = end
    depth = {}
    for i in range(n):
        for j in range(n):
            inset = min(i, j, n - 1 - i, n - 1 - j)
            depth[i, j] = 2 + int(1.55 * min(inset, 4) + .5) + rnd.choice((-1, 0, 0, 0, 1))
    for i in range(n):
        for j in range(n):
            around = min(depth.get((i + x, j + z), 0) for x, z in ((-1, 0), (1, 0), (0, -1), (0, 1)))
            for k in range(min(around, depth[i, j] - 1), depth[i, j]):  # Only blocks that show.
                rock = k >= 4 + (i * 5 + j * 3) % 3
                x, y, z = edge + size * i, -.5 - height * k, edge + size * j
                b.span(x, y - height, z, x + size, y, z + size, rnd.choice(colors["rock" if rock else "dirt"]), cell=1)
                if rock and rnd.random() < .2:
                    ore = rnd.choice(("FFD45A", "5FD8F2", "F0708A"))
                    for _ in range(4):
                        a, q = rnd.uniform(.08, size - .17), rnd.uniform(.05, height - .14)
                        b.span(x - .006, y - q - .09, z + a, x + .02, y - q, z + a + .1, ore, skip="+x+y-y+z-z")
                        b.span(x + a, y - q - .09, z - .006, x + a + .1, y - q, z + .02, ore, skip="+x-x+y-y+z")


def boards(rnd, rows, start, end, put, tones):
    """Rows of boards with uneven joints. Neighbours never share a tone."""
    last = None
    for row in range(rows):
        x = start + (0 if row % 2 else -rnd.uniform(.4, 1.6))
        while x < end - 1e-6:
            to = x + rnd.uniform(2.1, 3.4)
            to = end if end - to < .7 else to
            last = rnd.choice([t for t in tones if t != last])
            put(row, max(x, start) + .008, min(to, end) - .008, last)
            x = to


def shell(colors):
    b, rnd = Boxes(), random.Random(7)
    start, end, width = -3.8, 5.0, .55
    b.span(-3.83, -.38, -3.83, 5.03, -.19, 5.03, colors["dark"])
    b.span(-3.835, -.26, -3.835, 5.035, -.14, 5.035, colors["beam"], 1)
    island(b, colors, rnd)
    b.span(start + .01, -.16, start + .01, end, -.015, end, colors["seam"])
    boards(rnd, 16, start, end, lambda i, x, to, c: b.span(
        x, -.15, start + width * i + .008, to, 0, start + width * (i + 1) - .008, c, 1), colors["floor"])
    b.span(4.84, 0, start, 5.0, 3.5, 5.0, colors["seam"])
    b.span(start, 0, 4.84, 5.0, 3.5, 5.0, colors["seam"])
    boards(rnd, 8, start, 4.9, lambda i, x, to, c: b.span(
        4.67, .44 * i + .008, x, 4.86, .44 * (i + 1) - .006, to, c, 1), colors["wall"])
    boards(rnd, 8, start, 4.9, lambda i, x, to, c: b.span(
        x, .44 * i + .008, 4.67, to, .44 * (i + 1) - .006, 4.86, c, 1), colors["wall"])
    b.span(4.6, 0, start + .2, 4.7, .27, 4.7, colors["trim"], .6)
    b.span(start + .2, 0, 4.6, 4.7, .27, 4.7, colors["trim"], .6)
    b.span(4.615, 3.45, -3.87, 5.045, 3.65, 5.07, colors["beam"])
    b.span(-3.87, 3.45, 4.615, 5.07, 3.65, 5.045, colors["beam"])
    for x, z in ((4.8, -3.65), (-3.65, 4.8), (4.8, 4.8)):
        b.span(x - .24, -.05, z - .24, x + .24, 3.72, z + .24, colors["post"])
    for along_x, at, count in ((0, -3.3, 5), (0, 3.2, 3), (1, -3.1, 4), (1, 1.7, 3)):
        for i in range(count):  # Vines over the beams.
            t = at + i * .21 + rnd.uniform(-.03, .03)
            y = 3.66 + .005 * (i % 3)
            for k in range(rnd.randint(1, 5 if i in (1, 2) else 3) + 1):
                q = .11 + .03 * rnd.random()
                color = rnd.choice(colors["leaf"])
                wall, sway = 4.60 if k else 4.66, .05 if k % 2 else -.02
                thick, wide = q * (1.1 if k else 2.6), q * 1.7
                if along_x:
                    b.add(t + sway, y - .17 * k, wall, wide, .15, thick, color)
                else:
                    b.add(wall, y - .17 * k, t + sway, thick, .15, wide, color)
    return b.mesh(cell=.45, reach=1.3, ground=False, darkest=.6, rich=.6)


def planter():
    b = Boxes()
    b.span(-.3, 0, -.3, .4, .14, .3, "B2583D")
    b.span(-.33, .14, -.33, .43, .5, .33, "C96A4B")
    b.span(-.37, .5, -.37, .47, .72, .37, "DB7F5B")
    b.span(-.3, .68, -.3, .4, .735, .3, "4F342B")
    b.span(-.03, .7, -.08, .13, 1.1, .08, "7A5138")
    greens = "3F7D4F", "4C9158", "5DA565", "72B865", "8CCB73"
    for x, y, z, size, tone in (
            (.05, 1.12, 0, .92, 1), (-.22, 1.2, -.24, .46, 2), (.32, 1.16, -.22, .44, 2), (-.24, 1.14, .24, .42, 0),
            (.33, 1.22, .26, .42, 1), (.05, 1.5, 0, .72, 2), (-.14, 1.58, -.17, .4, 3), (.24, 1.55, -.12, .38, 3),
            (.05, 1.8, .02, .42, 3), (-.02, 1.9, -.05, .24, 4), (-.38, 1.3, .02, .26, 3), (.05, 1.24, -.46, .28, 3),
            (.46, 1.4, -.02, .24, 3)):
        b.add(x, y, z, size, size * .72, size, greens[tone])
    return b.mesh(cell=.16, reach=.7)


def bed():
    b = Boxes()
    for x in (-.56, .56):
        for z in (-1.5, 1.58):
            b.span(x - .09, 0, z - .09, x + .09, .62, z + .09, DARK)
    b.span(-.64, .2, -1.52, .64, .46, 1.6, "8A5339", .6)
    b.span(-.6, .4, -1.5, .6, .56, 1.56, "E9D9B4")
    b.span(-.62, .54, -1.48, .62, .76, 1.56, "FFF4DA")
    # Head and foot boards.
    b.span(-.66, .1, 1.52, .66, 1.3, 1.68, "A4683F", .6)
    b.span(-.7, 1.24, 1.49, .7, 1.36, 1.7, DARK)
    b.span(-.66, .1, -1.63, .66, .78, -1.5, "A4683F", .6)
    b.span(-.7, .74, -1.66, .7, .85, -1.47, DARK)
    for x in (-.4, 0, .4):
        b.span(x - .012, .8, 1.505, x + .012, 1.24, 1.53, DARK)
    # Blanket and pillows.
    b.span(-.68, .4, -1.45, .68, .84, .62, "2A979B")
    b.span(-.69, .5, .4, .69, .875, .74, "9BE3D3")
    b.span(-.7, .44, -1.0, .7, .85, -.86, "4FC0B0")
    b.span(-.7, .44, -.66, .7, .85, -.58, "4FC0B0")
    b.span(-.55, .76, .86, .02, .99, 1.44, "FFFBEF")
    b.span(.06, .76, .86, .57, .97, 1.44, "FFF2D2")
    b.span(-.47, .97, .94, -.06, 1.03, 1.36, "FFFFFF")
    b.span(.13, .95, .94, .49, 1.01, 1.36, "FFF9E6")
    return b.mesh(cell=.17, reach=.7)


def bookshelf():
    b, rnd = Boxes(), random.Random(11)
    b.span(.5, 0, -1.38, .625, 2.35, 1.30, BROWN)
    for z in (-1.39, 1.19):
        b.span(-.36, 0, z, .6, 2.36, z + .12, SHELF, .6)
    b.span(-.42, 2.3, -1.43, .625, 2.42, 1.35, WOOD, .6)
    b.span(-.35, 0, -1.28, .6, .1, 1.2, BROWN)
    boards_at = .1, .86, 1.6
    for y in boards_at:
        b.span(-.4, y, -1.29, .55, y + .09, 1.21, WOOD, .6)
    tones = "D46246", "E4A143", "43818D", "95B675", "F2E2B8", "B5546A", "5E6FA8", "D98C4E"
    for y in boards_at:
        z, last = -1.24, None
        while z < 1.12:
            if rnd.random() < .13 and z > -1:
                z += .16  # A gap between books.
                continue
            width = min(rnd.choice((.13, .16, .19, .22)), 1.17 - z)
            height = rnd.uniform(.38, .56)
            last = rnd.choice([t for t in tones if t != last])
            x = rnd.uniform(-.3, -.22)
            b.span(x, y + .09, z + .006, .34, y + .09 + height, z + width - .006, last)
            if width > .15 and rnd.random() < .7:
                label = "D46246" if last == "F2E2B8" else "FFE9B0"
                b.span(x - .012, y + .09 + height * .66, z + .01, x + .02, y + .09 + height * .8, z + width - .01, label)
            z += width
    # On top: a small plant and two lying books.
    b.span(-.12, 2.42, .62, .22, 2.62, .96, "E7D3B0")
    b.span(-.2, 2.6, .54, .3, 2.84, 1.04, "5DA565")
    b.span(-.08, 2.8, .66, .18, 3.02, .92, "8CCB73")
    b.span(-.22, 2.42, -1.05, .26, 2.54, -.35, "43818D")
    b.span(-.16, 2.54, -.98, .22, 2.65, -.42, "E4A143")
    return b.mesh(cell=.2, reach=.6)


def lanterns():
    """Two lanterns with a painting between them."""
    b = Boxes()
    iron = "5B3732"
    for z in (-2.7, .45):
        b.span(-.07, .92, z - .075, .75, 1.05, z + .075, iron)
        b.span(.6, .72, z - .12, .75, 1.2, z + .12, SHELF)
        b.span(.3, .78, z - .05, .42, .94, z + .05, iron)
        b.span(.03, .64, z - .045, .09, .94, z + .045, iron)
        b.span(-.215, .54, z - .275, .335, .66, z + .275, iron)
        b.span(-.1, .64, z - .16, .22, .72, z + .16, iron)
        b.span(-.215, -.12, z - .275, .335, 0, z + .275, iron)
        b.span(-.13, 0, z - .19, .25, .55, z + .19, "FFC24A")
        for x in (-.16, .28):
            for q in (-.22, .22):
                b.span(x - .03, -.01, z + q - .03, x + .03, .56, z + q + .03, iron)
        b.span(-.02, .06, z - .08, .14, .34, z + .08, "FFF6C4")
    b.span(.62, .2, -1.75, .7, 1.24, -.35, SHELF)
    b.span(.6, .28, -1.675, .63, 1.16, -.425, "BFE6EE")
    for i, (z0, z1, y0, y1, color) in enumerate((
            (-1.67, -.43, .28, .56, "6FBE8F"), (-1.67, -1.2, .56, .7, "6FBE8F"), (-.78, -.43, .56, .66, "6FBE8F"),
            (-1.2, -.62, .28, .42, "4F9E78"), (-1.45, -1.13, .42, .72, "E9D3A6"), (-1.51, -1.07, .72, .84, "D9604F"),
            (-1.34, -1.24, .42, .58, SHELF), (-.74, -.56, .92, 1.08, "FFF3A8"))):
        b.span(.592 - .003 * i, y0, z0, .61, y1, z1, color)
    return b.mesh(cell=.25, reach=.35, ground=False, darkest=.75)


def window():
    b = Boxes()
    frame = "FFF2CA"
    b.span(-1.38, .02, .0, 1.48, 2.22, .21, DARK)
    # Sky, clouds, sun and two rows of hills.
    b.span(-1.22, .17, -.05, 1.32, 2.07, .06, "A6E6F2")
    b.span(-1.22, 1.25, -.06, 1.32, 2.07, .0, "8BD9EE")
    b.span(-1.0, 1.55, -.075, -.28, 1.68, -.05, "FFFFFF")
    b.span(-.82, 1.66, -.075, -.46, 1.8, -.05, "FFFFFF")
    b.span(.62, 1.46, -.075, 1.06, 1.86, -.05, "FFF3A8")
    b.span(.4, 1.36, -.08, .9, 1.47, -.05, "F4FDFF")
    for z, color, heights in ((-.07, "6FBE8F", (.52, .62, .7, .62, .5, .42, .36, .42, .56, .74, .86)),
                              (-.09, "4F9E78", (.3, .36, .44, .5, .44, .3, .2, .26, .34, .42, .36))):
        for i, height in enumerate(heights):
            x = -1.22 + i * 2.54 / 11
            b.span(x, .17, z, x + 2.54 / 11, .17 + height, -.05, color)
    b.span(-.005, .1, -.21, .105, 2.14, -.05, frame)
    b.span(-1.27, 1.05, -.205, 1.37, 1.16, -.05, frame)
    for x0, x1 in ((-1.3, -1.16), (1.26, 1.4)):
        b.span(x0, .08, -.2, x1, 2.16, .0, frame)
    b.span(-1.3, 2.02, -.2, 1.4, 2.16, 0, frame)
    b.span(-1.45, -.06, -.52, 1.55, .1, .2, WOOD, .6)
    # Curtains on a rail.
    b.span(-1.66, 2.26, -.3, 1.76, 2.33, -.23, DARK)
    for s in (-1, 1):
        for i in range(4):
            x, fold = .05 + s * (1.62 - i * .13), .05 * (i % 2)
            b.span(x - .066, .34 + .05 * i, -.33 + fold, x + .066, 2.28, -.2 + fold, ("D9604F", "E8745D")[i % 2])
        x = .05 + s * 1.42
        b.span(x - .28, .92, -.35, x + .28, 1.02, -.16, "FFE0A0")
    # Flower boxes.
    for x, color in ((-.86, "F58FA8"), (-.62, "FFD75E"), (.72, "F58FA8"), (.96, "FFF4DA")):
        b.span(x - .07, .27, -.46, x + .07, .4, -.32, color)
    for x0, x1 in ((-1.02, -.46), (.56, 1.12)):
        b.span(x0, .1, -.48, x1, .24, -.28, "C96A4B")
        b.span(x0 + .04, .22, -.45, x1 - .04, .3, -.31, "5DA565")
    return b.mesh(cell=.2, reach=.45, ground=False, darkest=.62)


def workbench():
    b = Boxes()
    leg = "543956"
    for x in (-.5, .5):
        for z in (-1.22, 1.22):
            b.span(x - .1, 0, z - .1, x + .1, .92, z + .1, leg)
    b.span(-.5, .24, -1.2, .5, .34, 1.2, "835556", .5)
    b.span(-.56, .56, -1.28, .6, .92, 1.28, "35687B")
    for z in (-.86, 0, .86):  # Drawers.
        b.span(-.61, .6, z - .39, -.55, .88, z + .39, "4A9A9C")
        b.span(-.67, .7, z - .09, -.6, .79, z + .09, "FFCA65")
    b.span(-.67, .9, -1.47, .67, 1.02, 1.47, "B87445", .6)
    b.span(-.7, 1.0, -1.5, .67, 1.1, 1.5, "CC8651", .6)
    # Open book.
    b.span(-.42, 1.1, -1.18, .42, 1.16, -.22, "613E59")
    b.span(-.38, 1.15, -1.13, .38, 1.24, -.71, "FFF1B4")
    b.span(-.38, 1.15, -.69, .38, 1.24, -.27, "FFF6CB")
    for i in range(4):
        x = -.26 + .15 * i
        b.span(x, 1.235, -1.05, x + .06, 1.245, -.8, "C9A77A")
        b.span(x, 1.235, -.6, x + .06, 1.245, -.38, "C9A77A")
    # Two bottles and a candle.
    for z, glass, shoulder in ((.32, "5CD6E8", "A9F3FB"), (.98, "C465F6", "E9B4FF")):
        b.span(-.24, 1.1, z - .23, .24, 1.46, z + .23, glass)
        b.span(-.18, 1.46, z - .17, .18, 1.56, z + .17, shoulder)
        b.span(-.09, 1.54, z - .09, .09, 1.72, z + .09, "E2FCFF")
        b.span(-.11, 1.7, z - .11, .11, 1.84, z + .11, "C98C55")
        b.span(-.255, 1.2, z - .14, -.235, 1.38, z - .04, "FFFFFF")
    b.span(.3, 1.1, .56, .5, 1.34, .74, "E7D3B0")
    b.span(.36, 1.34, .62, .44, 1.56, .68, "D46246")
    return b.mesh(cell=.2, reach=.6)


def carpet(edge, line, field, mark, light, dark):
    """Thin layers. Everything stays below .058, where the shade under the pieces lies."""
    b = Boxes()
    for i in range(24):
        z = -2.4 + i * 4.8 / 23
        for s in (-1, 1):
            b.span(s * 2.5, 0, z - .05, s * 2.64, .014, z + .05, line)
    for half, y0, y1, color in ((2.5, 0, .024, edge), (2.36, .01, .034, line), (2.26, .02, .044, field),
                                (1.86, .03, .047, light), (1.8, .03, .050, field)):
        b.span(-half, y0, -half, half, y1, half, color)
    for i in range(9):
        t = -2.06 + 4.12 * i / 8
        for x, z in ((t, -2.06), (t, 2.06), (-2.06, t), (2.06, t)):
            b.span(x - .07, .03, z - .07, x + .07, .054, z + .07, mark)
    for ring, color in ((5, light), (4, field), (3, dark), (2, field), (1, mark)):  # Stepped medallion.
        for k in range(-ring, ring + 1):
            w = (ring - abs(k) + .5) * .17
            b.span(k * .17 - .085, .04, -w, k * .17 + .085, .0505 + .0006 * (5 - ring), w, color)
    return b.mesh(cell=9, reach=.05, darkest=1, rich=0)


ALL = dict(
    Shell=lambda: shell(CEDAR), WorkshopShell=lambda: shell(WORKSHOP),
    Carpet=lambda: carpet("2B5566", "F3DDB2", "3E7E88", "F6DDA6", "5A9DA3", "2F6773"),
    WorkshopCarpet=lambda: carpet("2E3158", "F2D9A0", "4A4F86", "F0CF8C", "6A70AE", "393D6C"),
    Planter=planter, Bed=bed, Bookshelf=bookshelf, Lanterns=lanterns, Window=window, Workbench=workbench)
