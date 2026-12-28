"""Splat: original registered actor and wardrobe layers. Run at repo root."""
from PIL import Image, ImageDraw
ink='#100e1b'
dark='#302435'
brass='#b86d38'
gold='#ffd17a'
ice='#e1f5ff'
steel='#738198'
shade='#404861'
palette=[('#812036','#fa5942',gold)]
sheet=Image.new('RGBA',(128,40*4*len(palette)))
for k,(cloth,rim,eye) in enumerate(palette):
    for face in range(4):
        for frame in range(4):
            im=Image.new('RGBA',(32,40))
            d=ImageDraw.Draw(im)
            step=[0,2,0,-2][frame]
            y=[1,0,0,0][frame]
            side=[0,1,0,-1][face]
            back=face==2
            def line(c,*ps,n=1): d.line([(x,b+y) for x,b in ps],c,n)
            def shape(c,*ps): d.polygon([(x,b+y) for x,b in ps],c,ink)
            def slab(c,x,b,r,t): d.rectangle((x,b+y,r,t+y),c)
            def stone(x,b,c):
                shape(c,(x,b-3),(x+2,b),(x,b+3),(x-2,b))
                slab(ice,x,b-1,x,b)
            def feet(c):
                for s in (-1,1):
                    x=16+s*4+side*step*s
                    b=34-max(0,s*step)-y
                    slab(ink,x-3,26,x+3,b)
                    slab(c,x-2,28,x+2,b-1)
                    line(brass,(x-2,29),(x+2,29))
                    slab(steel,x-2,b-2,x,b-2)
            feet(dark)
            shape(cloth,(9,15),(23,15),(26-step,32),(18,28),(14,31),(6-step,32))
            line(rim,(9,21),(8-step,30),(12-step,29))
            def coat(c,l,w):
                shape(c,(9,17),(22,17),(22,26),(17,30),(10,27))
                line(l,(11,20),(16,23),(21,20))
                line(shade,(12,24),(16,26),(20,24))
                for s in (-1,1):
                    a=16+s*w
                    shape(c,(a-4,21),(a-3,16),(a,15),(a+3,16),(a+4,21),(a,23))
                    line(l,(a-3,18),(a-2,16),(a+1,16),(a+2,17))
                    line(brass,(a-3,20),(a,21),(a+3,20))
            coat(shade,ice,8)
            def arms(c):
                for s in [-1,1]:
                    x=16+s*9
                    b=23+s*step//2
                    slab(ink,x-2,b-1,x+2,b+4)
                    slab(c,x-1,b,x+1,b+3)
                    line(brass,(x-2,b),(x+2,b))
            arms(shade)
            slab(dark,10,25,21,26)
            slab(brass,15,25,17,26)
            def helm(c,l):
                x=16+side
                shape(c,(x-7,16),(x-6,8),(x-2,5),(x+3,5),(x+7,9),(x+7,17),(x,20))
                line(l,(x-5,9),(x-3,7),(x+2,6),(x+4,7))
                if not back:
                    a=x+side*2
                    shape(ink,(a-5,12),(a,10),(a+5,12),(a+4,16),(a,19),(a-4,16))
                    for i in (-3,2): slab(eye,a+i,13,a+i+1,14)
                    line(brass,(a,10),(a,16))
                    line(l,(a-5,11),(a-1,12),(a+5,11))
            helm(steel,ice)
            shape(cloth,(12,7),(8-step,5),(6-step,7),(7-step,3),(13,1),(17,3),(17,9))
            line(rim,(8-step,4),(12,2),(15,3))
            line(cloth,(10,17),(16,20),(22,17),n=2)
            stone(16,20,eye)
            sheet.paste(im,(frame*32,(k*4+face)*40))
sheet.save('Art/vestments.png')
