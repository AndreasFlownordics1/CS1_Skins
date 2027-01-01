# Skins: a bridge in three stretches. The mouse has chosen the one in the middle, and only that one has other pillars, lights, trees and colors.
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

gold = shine('gold', '#ffa200', 1.5, 3.0)
blue, pink, green, violet = shine('cyan', CYAN[0], 1.7, 5.0), shine('pink', PINK[0], 1.9, 6.0), shine('green', '#12d67a', 1.5, 4.5), shine('violet', '#8a3cff', 1.9, 5.0)
white = shine('bulb', '#ffffff', 1.0)
concrete, dull, dim = material('concrete', '#8a8796', 0.8, glow=0.04), material('dull', '#8b8896', 0.7), shine('dim', '#c9b48c', 0.75)
deck = material('deck', '#26081c', 0.5, glow=0.4)

# The name

lit('First', 'SKINS', 7.7, *CYAN, (0, -0.35, 6.6), thick=0.06, spacing=1.1)
lit('First in water', 'SKINS', 7.7, *CYAN, (0, -0.9, 2.1), 0.0, 0.5, False)

EDGE, FLOOR, THICK = 2.75, 2.05, 0.42


def light(x, way, post, bulb, wide=0.04, high=1.75):
    """A post that bends over the road, with its lamp."""
    top = [(x + way * 0.42 * (1 - math.cos(t)), FLOOR + high - 0.42 + 0.42 * math.sin(t)) for t in (i / 12 * math.pi / 2 for i in range(13))]
    tube('Post', [(x, -0.45, FLOOR)] + [(u, -0.45, v) for u, v in top] + [(x + way * 0.62, -0.45, FLOOR + high)], wide, post)
    tube('Bulb', [(x + way * 0.6, -0.47, FLOOR + high - 0.03), (x + way * 0.98, -0.47, FLOOR + high - 0.03)], wide * 1.9, bulb)


# The two stretches that keep the look of the game

for s in (-1, 1):
    box('Deck', (4, 0.7, THICK), (s * (EDGE + 2.02), -0.4, FLOOR - THICK), concrete, 0.03)
    for i in range(2): tube('Rail', [(s * (EDGE + 0.06), -0.7, FLOOR + 0.13 + i * 0.13), (s * 6.5, -0.7, FLOOR + 0.13 + i * 0.13)], 0.018, dull)
    for i in range(9): tube('Rail', [(s * (EDGE + 0.1 + i * 0.42), -0.7, FLOOR), (s * (EDGE + 0.1 + i * 0.42), -0.7, FLOOR + 0.27)], 0.018, dull)
    box('Pillar', (0.5, 0.5, FLOOR - THICK - 0.12), (s * 4.2, -0.4, 0.13), concrete, 0.04)
    light(s * 4.2, -s, dull, dim, 0.05, 1.9)

# The stretch in the middle

box('Deck', (2 * EDGE - 0.08, 0.72, THICK), (0, -0.42, FLOOR - THICK), deck, 0.03)
for z in (FLOOR - THICK, FLOOR): tube('Deck edge', [(-EDGE + 0.05, -0.82, z), (EDGE - 0.05, -0.82, z)], 0.045, pink)
for s in (-1, 1):
    x = s * 1.6
    # A pillar that opens like a tree under the deck
    side = [(0.2, 0.14), (0.2, 0.7), (0.32, 1.05), (0.85, FLOOR - THICK - 0.07)]
    line = [(x + u, v) for u, v in side] + [(x - u, v) for u, v in reversed(side)]
    plate('Pillar', [line], (0, -0.5, 0), deck)
    tube('Pillar edge', [(u, -0.56, v) for u, v in line], 0.042, violet, True)
light(-0.16, -1, blue, white, 0.055, 2.65)
light(0.16, 1, blue, white, 0.055, 2.65)


def tree(x, k):
    base = FLOOR + 0.62 * k
    crown = []
    for u, v, q, a, b in ((0.34, 0.2, 0.3, -90, 50), (0.3, 0.68, 0.28, -30, 100), (0, 1.0, 0.31, 0, 180), (-0.3, 0.68, 0.28, 80, 210), (-0.34, 0.2, 0.3, 130, 270)):
        crown += [(x + p * k, base + w * k) for p, w in round_(u, v, q, a, b, 10)]
    plate('Tree', [crown], (0, -0.4, 0), material('leaves', '#06301e', 0.6, glow=0.5))
    tube('Tree edge', [(p, -0.46, w) for p, w in crown], 0.042, green, True)
    tube('Trunk', [(x, -0.5, FLOOR + 0.03), (x, -0.5, base + 0.62 * k)], 0.042, gold)
    for s in (-1, 1): tube('Trunk', [(x, -0.5, base + 0.12 * k), (x + s * 0.2 * k, -0.5, base + 0.36 * k)], 0.032, gold)


for x in (-1.8, 1.8): tree(x, 1.22)

# The road itself is lit where the mouse points, as in the game. It has no corners to pull, because nothing here changes its shape.

tube('Chosen', [(x, -0.95, z) for x, z in rect(-EDGE - 0.02, FLOOR - THICK - 0.17, EDGE + 0.02, FLOOR + 0.17, 0.16)], 0.05, gold, True)
mouse((2.3, -0.95, FLOOR - THICK / 2))

# The street would hide the lower end of the mouse. Closer to the camera, and smaller by as much, it looks the same and stands free of it.
eye = Vector((0.0, -16.5, 2.5))
bpy.context.view_layer.update()
for o in bpy.data.objects:
    if o.name.startswith('Mouse'): o.matrix_world = Matrix.Translation(eye) @ Matrix.Scale(0.62, 4) @ Matrix.Translation(-eye) @ o.matrix_world

draw(('Mouse',))
