"""Original white-mask damage stamps. Columns follow DamageType."""
from PIL import Image,ImageDraw
from math import pi,sin,cos
out=Image.new("RGBA",(192,96))
for f in range(4):
    for i in range(8):
        im=Image.new("RGBA",(24,24))
        d=ImageDraw.Draw(im)
        w="#ffffff"
        a="#ffffff99"
        def ray(t,r): return (round(12+r*cos(t)),round(12+r*sin(t)))
        if i==0:
            for j in range(5):
                t=j*2*pi/5
                d.polygon([ray(t,11),ray(t-.55,3+f),ray(t+.35,4)],w)
        if i==1:
            d.polygon([(5,19),(3,11),(9,14),(7+f,1),(15,11),(19,5+f),(21,16),(14,22),(9,22)],a)
            d.polygon([(7,19),(11+f,9),(17,18),(13,22)],w)
        if i==2:
            for j in range(6):
                t=j*pi/3
                d.line([(12,12),ray(t,11)],w,2)
                for s in (-1,1): d.line([ray(t,5),ray(t+s*.34,9)],w)
        if i==3:
            d.line([(1,17),(10,6+f),(9,15),(21,3+f)],w,3)
            d.line([(16,9),(20,13),(16,20)],a,2)
        if i==4:
            for x,y,r in [(9,14,6),(17,10-f,3),(5,6-f,2)]:
                d.ellipse((x-r,y-r,x+r,y+r),a,w)
                d.point((x-1,y-1),w)
        if i==5:
            d.arc((4,4,20,20),20+f*12,310+f*12,a,2)
            d.polygon([(12,1),(14,10),(21,12),(14,14),(12,23),(10,14),(3,12),(10,10)],w)
        if i==6:
            for j in range(3):
                t=j*2*pi/3+f*.35
                d.polygon([ray(t,11),ray(t+.65,8),ray(t+1.4,3),ray(t+.38,5)],w)
        if i==7:
            for j in range(2):
                d.polygon([ray(t*pi/2+f*.13+j*.78,10-j*3) for t in range(4)],outline=w,width=2)
        out.paste(im,(24*i,24*f))
out.save("Art/sigils.png")
