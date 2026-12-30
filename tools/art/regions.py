"""Original regional pixel tiles, masonry, landmarks and threshold lamps."""
from PIL import Image, ImageDraw
from random import Random
rng=Random(834)
atlas=Image.new("RGBA",(512,448))
ink="#100f1c"
gold="#ffd481"
for z,(base,edge,shadow,light) in enumerate([
    ("#303345","#45495e","#1b1f32","#84f5ec"),
    ("#223737","#38504a","#142527","#bcdf68"),
    ("#392932","#523a3d","#211822","#ff8242"),
    ("#304157","#3d526b","#202c43","#97ebff"),
    ("#393039","#51424a","#231a26","#f9bc69"),
    ("#29213f","#443461","#17142c","#d891ff"),
    ("#443738","#5a4841","#2d2530","#ffb652")]):
    y=z*64
    for k in range(4):
        tile=Image.new("RGBA",(24,24),shadow)
        d=ImageDraw.Draw(tile)
        def line(points,c,w=1): d.line(points,c,w)
        def poly(points,c): d.polygon(points,c,ink)
        if k==3 or z in (0,4,6):
            h=6 if k==3 else (8 if z==0 else 6 if z==6 else 12)
            for j in range(0,24,h):
                for i in range(-12+(j//h%2)*6,24,12):
                    d.rectangle((i,j,i+10,j+h-2),base if k!=3 else edge)
                    line([(i,j),(i+9,j)],edge if k!=3 else "#707184")
                    if z==4: line([(i+7,j),(i+4,j+4),(i+6,j+6)],shadow)
        else:
            d.rectangle((0,0,23,23),base)
            for j in range(4):
                x=rng.randrange(24)
                v=rng.randrange(24)
                if z==1:
                    line([(x-8,v),(x,v-2),(x+4,v),(x+13,v-1)],shadow,2)
                    line([(x,v),(x-2,v-4),(x-3,v-4)],edge)
                if z==2:
                    d.regular_polygon((x,v,7),6,rotation=30,fill=base,outline=shadow)
                    line([(x-5,v-4),(x,v-6),(x+5,v-4)],edge)
                if z==3 and j<=k:
                    d.polygon([(x,v),(x+6,v-13),(x-7,v+4)],edge)
                    line([(x-7,v+4),(x+2,v-7)],"#4f6681")
                if z==5:
                    d.polygon([(x,v-7),(x+10,v),(x,v+7),(x-10,v)],outline=shadow)
        for i in range(17):
            d.point((rng.randrange(24),rng.randrange(24)),rng.choice([edge,shadow]))
        if k==2:
            if z==2: line([(0,12),(9,15),(15,9),(23,11)],"#ae4931")
            elif z==5: d.arc((5,5,19,19),20,300,"#73569a")
            else: line([(4,0),(9,7),(7,11),(14,17),(13,23)],shadow)
        if k==3:
            d.rectangle((1,3,22,18),shadow)
            d.rectangle((3,4,20,17),base)
            line([(0,20),(23,20)],edge,2)
            for x in (4,18): line([(x,4),(x,17)],edge,2)
        atlas.paste(tile,(k*24,y))
        iso=Image.new("RGBA",(64,32))
        for a in range(64):
            for b in range(32):
                u,v=(a+.5)/64,(b+.5)/32
                i,j=int((u+v-.5)*24),int((v-u+.5)*24)
                if abs(u-.5)+abs(v-.5)<=.5:
                    iso.putpixel((a,b),tile.getpixel((i%24,j%24)))
        atlas.paste(iso,(96+k*64,y))
    for variant in range(2):
        im=Image.new("RGBA",(64,64))
        d=ImageDraw.Draw(im)
        d.ellipse((6,48,58,61),"#09081499")
        if z in (0,4,6,2):
            poly([(11,47),(29,36),(54,44),(37,57),(11,53)],edge)
            for i in range(3 if z!=4 else 2):
                b=47-9*i
                poly([(15,b),(15,b-8),(34,b-4),(34,b+5)],edge)
                poly([(34,b-4),(50,b-10),(50,b-1),(34,b+5)],shadow)
                line([(16,b-7),(32,b-4)],"#756572")
            poly([(14,b-8),(30,b-15),(51,b-10),(34,b-4)],"#70636a")
        if z==0:
            poly([(21,17),(25,9),(40,8),(46,16),(40,38),(25,36)],"#56566a")
            line([(26,17),(40,17)],gold)
            line([(33,13),(33,30)],gold,2)
            for x in (11,16,48):
                d.rectangle((x,36-x%5,x+2,46),"#d4b682")
                d.ellipse((x,31-x%5,x+2,35-x%5),light)
        if z==1:
            for x in (10,29,49):
                line([(31,41),(x,50),(x-6,56)],"#503834",5)
                line([(31,41),(x,50)],"#865748")
            for s in (-1,1):
                a=30+s*18
                line([(30,46),(26,30),(34,21),(a,13),(a+s*3,3)],"#63433b",8)
                line([(31,43),(28,30),(36,22),(a,13)],"#98705b",2)
                line([(a,15),(a-s*9,9),(a-s*7,4)],"#654839",3)
            for x in (11,19,44,51):
                b=41+x%7
                line([(x,b),(x,b+6)],gold,2)
                d.pieslice((x-5,b-5,x+5,b+4),180,360,light,ink)
        if z in (2,6):
            d.rectangle((19,28,33,46),ink)
            for x in (22,26,30):
                d.polygon([(x-2,44),(x,30+x%7),(x+3,44)],light)
                line([(x,39),(x,43)],gold)
            for x in (36,41,46): line([(x,30),(x,43)],light)
            if z==6:
                poly([(8,22),(23,6),(44,4),(56,21),(30,26)],"#854136")
                for i in range(4): line([(12+i*5,20),(23+i*5,7)],"#ac6041")
            else:
                for x in (19,30,41):
                    d.rectangle((x,4+x%9,x+6,17),shadow,ink)
                    line([(x,5+x%9),(x+5,5+x%9)],light)
        if z==3:
            for x,b in [(15,24),(30,2),(43,17),(51,32)]:
                poly([(x-8,50),(x-6,b+12),(x+3,b),(x+8,b+15),(x+4,55)],"#427599")
                d.polygon([(x-5,b+14),(x+3,b+1),(x,49)],light)
                line([(x-6,b+13),(x+2,b+2)],"#e9fafa",2)
            line([(6,52),(28,48),(54,54)],"#b4d2ec",3)
        if z==4:
            line([(24,39),(24,3)],gold,2)
            poly([(25,6),(51,9),(46,33),(40,27),(35,35),(25,30)],"#942e43")
            line([(28,10),(46,13)],gold)
            line([(36,14),(36,26)],gold,2)
            line([(31,18),(42,18)],gold)
        if z==5:
            for r,c in [(23,edge),(16,light),(10,shadow)]:
                poly([(32,28-r),(32+r,28),(32,28+r),(32-r,28)],c)
            d.ellipse((28,21,36,35),light)
            for x,b in ((6,10),(10,43),(52,7),(47,41)):
                d.rectangle((x,b,x+4,b+5),edge,light)
        atlas.paste(im if variant==0 else im.transpose(Image.Transpose.FLIP_LEFT_RIGHT),(352+variant*64,y))
    im=Image.new("RGBA",(32,48))
    d=ImageDraw.Draw(im)
    poly([(5,40),(11,35),(13,17),(19,17),(21,35),(27,40),(16,44)],edge)
    for b in (21,32,37): line([(10,b),(21,b)],gold)
    poly([(6,15),(16,6),(26,15),(21,23),(11,23)],shadow)
    d.polygon([(10,16),(16,3),(21,16),(16,20)],light)
    line([(16,11),(16,17)],"#fff6d1",2)
    atlas.paste(im,(480,y))
atlas.save("Art/Environments/provinces.png")
