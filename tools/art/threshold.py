"""Splat's broken-halo inlay and votive sconce. Straight RGBA at 1x."""
from math import cos, sin, pi
from random import Random
from PIL import Image, ImageDraw

img = Image.new("RGBA", (224, 144))
d = ImageDraw.Draw(img)
ink, bronze, gold = "#101522ce", "#715445ce", "#b6925dcc"
jade, steel = "#499695bf", "#49566aba"


def point(i, radius):
    a = i*pi/12
    return round(96+radius*cos(a)), round(72+.70*radius*sin(a))


def band(radius, color, width=1):
    d.line([point(i, radius) for i in range(25)], color, width)


for r, c, w in [(93, ink, 5), (92, bronze, 2), (89, gold, 1), (84, ink, 4),
                (82, steel, 1), (68, bronze, 2), (64, ink, 3), (63, jade, 1)]:
    band(r, c, w)
for i in range(24):
    d.line((point(i, 69), point(i, 81)), ink, 2)
    d.line((point(i+.13, 71), point(i+.13, 79)), steel)
    d.line((point(i+.3, 76), point(i+.74, 76)), gold if i % 3 == 0 else bronze, 2)
    if i % 3 == 0:
        d.polygon([point(i, 96), point(i+.32, 85), point(i, 74), point(i-.32, 85)], ink, gold)
        d.line((point(i, 89), point(i, 81)), jade, 3)
        d.polygon([point(i, 61), point(i+1.5, 27), point(i, 12), point(i-1.5, 27)], "#1c233082", bronze)
        d.line((point(i, 49), point(i, 25)), steel, 2)
    if i % 6 != 0:
        d.line((point(i, 37), point(i+1, 37)), bronze, 2)
for x in (10, 182):
    for y in (10, 134):
        sx, sy = (1 if x < 96 else -1), (1 if y < 72 else -1)
        for length, c in [(42, bronze), (36, ink), (30, gold)]:
            a = (42-length)//2
            d.line([(x+sx*length, y+sy*a), (x+sx*a, y+sy*a), (x+sx*a, y+sy*length)], c)
        d.line((x+sx*10,y+sy*10,x+sx*21,y+sy*21), jade, 2)
rng = Random(83)
for _ in range(600):
    x, y = rng.randrange(192), rng.randrange(144)
    d.rectangle((x,y,x+rng.randrange(3),y), (0,0,0,0))

# A pair of bronze wings cradles spectral fire.
d.polygon([(208,9),(221,14),(218,30),(208,45),(198,30),(195,14)], "#302e3e", "#0a111f")
d.polygon([(208,11),(219,15),(208,41),(197,15)], "#674139", "#e09e54")
d.rectangle((205,14,211,36), "#261c2b")
for i in range(3):
    d.line((198+i,23+i*3,218-i,23+i*3), "#f6bb70", 2)
d.polygon([(199,21),(202,11),(205,16),(210,1),(214,17),(218,13),(215,22)], "#20acae")
d.polygon([(203,21),(208,7),(209,17),(213,13),(212,21)], "#a1fff2")
d.line((208,15,208,21), "white", 2)
img.save("Art/Environments/threshold.png")
