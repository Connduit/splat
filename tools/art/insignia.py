"""Original 24px glyphs. Run from the checkout root with Pillow."""
from PIL import Image, ImageDraw, ImageFilter

sheet = Image.new("RGBA", (192, 24))
ink, brass, gold, light = "#10121f", "#995130", "#ffbd55", "#fff3c2"
steel, silver, white = "#425778", "#90bdd8", "#ecffff"
blue, ice, teal = "#3460bf", "#88f8ff", "#1795a7"


def begin():
    global tile, draw
    tile = Image.new("RGBA", (24, 24))
    draw = ImageDraw.Draw(tile)


def finish(index):
    outline = tile.getchannel("A").filter(ImageFilter.MaxFilter(3))
    sheet.paste(ink, (index * 24, 0, index * 24 + 24, 24), outline)
    sheet.alpha_composite(tile, (index * 24, 0))


def gem(x, y, r, dark, bright):
    draw.polygon([(x, y-r), (x+r-1, y), (x, y+r), (x-r+1, y)], dark)
    draw.polygon([(x, y-r), (x, y+2), (x-r+1, y)], bright)
    draw.line((x, y-r+1, x, y), white)


begin()  # signet
draw.ellipse((4, 6, 19, 21), brass)
draw.ellipse((5, 6, 18, 19), gold)
draw.ellipse((7, 10, 16, 18), (0, 0, 0, 0))
draw.line((5, 13, 5, 16), light)
gem(12, 7, 6, brass, light)
gem(12, 7, 4, "#aa1746", "#ff6382")
finish(0)

begin()  # staff
draw.line((3, 21, 16, 8), brass, 3)
draw.line((2, 20, 15, 7), gold)
for x in (4, 8, 12):
    draw.line((x-1, 21-x, x+1, 23-x), light)
draw.arc((10, 1, 22, 13), -28, 207, gold, 2)
gem(16, 6, 5, blue, ice)
finish(1)

begin()  # sword
draw.polygon([(5, 15), (15, 4), (21, 2), (19, 8), (9, 18)], steel)
draw.polygon([(6, 14), (16, 4), (21, 2), (8, 16)], white)
draw.line((9, 16, 19, 6), silver)
draw.line((3, 21, 8, 16), brass, 3)
draw.line((3, 11, 12, 20), brass, 3)
draw.line((4, 11, 12, 19), gold, 2)
gem(8, 15, 2, teal, ice)
gem(3, 20, 2, brass, gold)
finish(2)

begin()  # shield
for d, c in [(0, brass), (1, gold), (3, steel)]:
    draw.polygon([(3+d, 5+d), (12, 2+d), (21-d, 5+d), (19-d, 15), (12, 22-d), (5+d, 15)], c)
draw.polygon([(6, 7), (12, 5), (12, 18), (7, 14)], silver)
gem(12, 11, 5, brass, gold)
finish(3)

begin()  # fireball
for x, y, r, c in [(9, 14, 7, "#b62237"), (9, 14, 5, "#ff6825"), (8, 15, 3, gold)]:
    draw.ellipse((x-r, y-r, x+r, y+r), c)
    draw.polygon([(x-r, y), (x+2, y-r-3), (x, y-r+1), (x+r+5, y-r-6),
                  (x+r-1, y-2), (x+r+4, y-4), (x+r-1, y+3)], c)
draw.arc((5, 11, 11, 18), 75, 194, light, 2)
finish(4)

begin()  # cleave
for x, c in [(0, "#b03638"), (3, "#f37942"), (6, light)]:
    draw.polygon([(2+x, 3), (7+x, 6), (13+x, 14), (15+x, 21),
                  (9+x, 13), (4+x, 10), (7+x, 10)], c)
finish(5)

begin()  # raise skeleton
draw.arc((2, 2, 21, 21), 185, 355, teal, 2)
draw.ellipse((5, 5, 18, 17), "#8ea595")
draw.ellipse((6, 5, 17, 14), "#f7e5ba")
for x in (8, 11, 14):
    draw.rectangle((x, 15, x+1, 19), light)
for x in (7, 13):
    draw.rectangle((x, 11, x+3, 14), ink)
    draw.line((x+1, 12, x+2, 12), ice)
draw.point((11, 15), ink)
finish(6)

begin()  # nova
draw.ellipse((3, 3, 20, 20), outline=blue, width=2)
for x, y in [(2, 2), (22, 2), (2, 22), (22, 22)]:
    draw.line((12, 12, x, y), silver)
draw.polygon([(12, 1), (15, 9), (22, 12), (15, 15), (12, 22), (9, 15), (1, 12), (9, 9)], ice)
gem(12, 12, 5, blue, white)
finish(7)
sheet.save("Art/UI/insignia.png")
