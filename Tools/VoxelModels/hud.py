"""Chest, lid, crate and shelf of the HUD. They face -z and stand on y = 0. CabinProps.cs places them."""
from boxes import Boxes

DARK, LINING, RIM, GOLD, GOLD_SHADE, SHINE = "54302F", "7A4431", "F0B56C", "EFA92A", "C97F1B", "FFE585"
PLANKS = "CC7F42", "B8662F", "D68F4C"
CHEST, CRATE = (2., .84, .92), (1.5, .56, 1.06)


def open_box(size, rows):
    """A wooden box without a top: planks outside, dark lining, dark corner posts and a light rim."""
    b = Boxes()
    w, h, d = size[0] / 2, size[1], size[2] / 2
    wall, grain = .1, .75
    b.span(-w + .03, 0, -d + .03, w - .03, .1, d - .03, DARK)
    b.span(-w + wall, .1, -d + wall, w - wall, .125, d - wall, "4A2A26")
    step = (h - .1) / rows
    for i in range(rows):
        y0, y1 = .1 + step * i + .012, .1 + step * i + step - .012
        b.span(-w + .05, y0, -d, w - .05, y1, -d + wall * .6, PLANKS[i % 3], grain)
        b.span(-w + .05, y0, d - wall * .6, w - .05, y1, d, PLANKS[i % 3], grain)
        for s in (-1, 1):
            b.span(s * w, y0, -d + .05, s * (w - wall * .6), y1, d - .05, PLANKS[(i + 1) % 3], grain)
    for s in (-1, 1):
        # Dark boards behind the planks show through as seams.
        b.span(-w + .04, .05, s * (d - .02), w - .04, h - .02, s * (d - wall * .6 - .01), DARK)
        b.span(s * (w - .02), .05, -d + .04, s * (w - wall * .6 - .01), h - .02, d - .04, DARK)
        b.span(-w + .06, .1, s * (d - wall * .6), w - .06, h - .02, s * (d - wall), LINING, grain)
        b.span(s * (w - wall * .6), .1, -d + .06, s * (w - wall), h - .02, d - .06, LINING, grain)
        for q in (-1, 1):
            b.span(s * (w + .02), 0, q * (d + .02), s * (w - .14), h - .02, q * (d - .14), DARK)
        b.span(-w - .02, h - .04, s * (d + .03), w + .02, h + .04, s * (d - .12), RIM)
        b.span(s * (w + .02), h - .04, -d + .1, s * (w - .12), h + .04, d - .1, RIM)
    return b


def chest():
    b = open_box(CHEST, 3)
    front = -CHEST[2] / 2
    for s in (-1, 1):
        b.add(s * .7, .42, front - .03, .2, .84, .07, GOLD)
        b.add(s * .7, .885, front + .045, .2, .035, .2, SHINE)
        b.add(s * .7, .42, front - .066, .1, .8, .01, "F8BE45")
        for y in (.15, .7):
            b.add(s * .7, y, front - .085, .085, .085, .04, SHINE)
    # The plate behind the count.
    b.add(0, .42, front - .022, 1.12, .6, .05, GOLD_SHADE)
    b.add(0, .42, front - .034, 1.06, .54, .05, "8E5420")
    b.add(0, .42, front - .040, 1.0, .48, .05, "33202A")
    return b.mesh(cell=.13, reach=.55, ground=False, darkest=.5)


def lid():
    """Shut, with the hinge along the back edge at the origin."""
    b = Boxes()
    w, d = CHEST[0], CHEST[2]
    middle, front = -d / 2, -d
    b.add(0, .085, middle, w, .1, d, PLANKS[1], .75)
    b.add(0, .17, middle, w - .02, .12, d - .1, PLANKS[0], .75)
    b.add(0, .265, middle, w - .12, .09, d - .3, PLANKS[2], .75)
    b.add(0, .02, middle, w - .2, .05, d - .2, "2F5F6B")
    b.add(0, -.008, middle, w - .62, .012, d - .42, "3B7482")
    for s in (-1, 1):
        b.add(0, 0, middle + s * (d - .1) / 2, w + .04, .07, .15, RIM)
        b.add(s * (w - .1) / 2, 0, middle, .15, .07, d - .1, RIM)
        b.add(s * (w - .12) / 2, .135, middle, .18, .2, d + .02, DARK)
        b.add(s * .7, .17, middle, .2, .29, d - .02, GOLD)
        b.add(s * .7, .32, middle, .2, .03, d - .28, SHINE)
        b.add(s * .7, .13, front - .01, .2, .2, .08, GOLD)
        b.add(s * .7, .13, front - .055, .085, .085, .03, SHINE)
    b.add(0, .01, front - .05, .36, .32, .1, GOLD)
    b.add(0, .04, front - .105, .26, .2, .03, SHINE)
    b.add(0, .02, front - .125, .08, .12, .02, DARK)
    return b.mesh(cell=.13, reach=.45, ground=False, darkest=.55)


def crate():
    b = open_box(CRATE, 2)
    for s in (-1, 1):
        for y in (.17, .42):
            b.add(s * (CRATE[0] / 2 - .06), y, -CRATE[2] / 2 - .026, .05, .05, .02, RIM)
    return b.mesh(cell=.13, reach=.5, ground=False, darkest=.5)


def shelf():
    """CabinProps stretches the middle to fit."""
    b = Boxes()
    w, d = 8.643 / 2, .625
    b.span(-w + .05, -.05, -d, w - .05, 0, d, "B06E45", .8)
    b.span(-w + .05, -.14, -d + .012, w - .05, -.05, d, "85492F", .8)
    b.span(-w + .05, -.158, -d + .03, w - .05, -.13, d, DARK)
    for s in (-1, 1):
        b.span(s * w, -.17, -d - .025, s * (w - .15), .06, d + .02, DARK)
        b.span(s * w, .06, -d - .025, s * (w - .15), .085, d + .02, "7A4837")
    return b.mesh(cell=.25, reach=.4, ground=False, darkest=.6)


ALL = dict(Chest=chest, ChestLid=lid, Crate=crate, Shelf=shelf)
