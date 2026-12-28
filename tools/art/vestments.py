"""Splat: original registered actor and wardrobe layers. Run at repo root."""
from PIL import Image, ImageDraw
ink='#100e1b'
dark='#302435'
brass='#b86d38'
gold='#ffd17a'
ice='#e1f5ff'
steel='#738198'
shade='#404861'
palette=[('#812036','#fa5942',gold),('#46388a','#9580ee','#8cf5ff'),('#30263c','#b94260','#ff9369'),
         ('#30553c','#9dc969','#e9ff96'),('#56375e','#b885bb','#74ffc5'),('#9a7755','#fff0be','#ffe79a')]
layers=Image.new('RGBA',(128,40*4*8))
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
            plate=k in (0,5)
            coat((shade if k==0 else steel) if plate else cloth,ice if plate else rim,8 if plate else 6)
            if k in (1,4):
                shape(cloth,(11,21),(21,21),(24-step,34),(16,32),(8-step,34))
                line(rim,(12,23),(11-step,32),(16,30),(21-step,32),(20,23))
                line(brass,(16,26),(16,31))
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
            helm(steel if plate else cloth,ice if plate else rim)
            if k==1:
                shape(cloth,(6,11),(10,8),(14,1),(23,2),(19,5),(23,9),(27,12),(20,11),(15,12))
                line(rim,(9,9),(14,2),(20,2))
                stone(16+side,9,eye)
            if k==2:
                shape(cloth,(8,12),(10,7),(16,3),(21,6),(24,13),(16,9))
                line('#665271',(10,10),(16,5),(21,8))
                shape('#922036',(3-step,20),(11,15),(23,15),(18,21),(9,18))
                line(rim,(4-step,19),(12,16),(19,17))
            if k==3:
                shape(rim,(19,9),(24,2),(29,1),(26,6))
                line(gold,(20,9),(26,4))
                for j in range(3):
                    line(brass,(6+j*2,9-j),(11+j*2,17))
                    slab(ice,5+j*2,8-j,6+j*2,10-j)
            if k==4:
                for sign in (-1,1):
                    x=16+sign*6
                    shape('#e2ceb4',(x,13),(x+sign*6,8),(x+sign*7,2),(x+sign*3,7),(x,7))
                    line('#f6e3ca',(x-sign*2,20),(x-sign*5,23))
                if not back:
                    for j in [-2,0,2]: line(ice,(16+j+side*2,16),(16+j+side*2,18))
            if k==5:
                for s in [-1,1]:
                    shape(ice,(16+s*6,15),(16+s*11,11),(16+s*12,3),(16+s*7,8))
                    line(gold,(16+s*6,12),(16+s*10,8))
                line(gold,(16+side,5),(16+side,11),n=2)
            if k==0:
                shape(cloth,(12,7),(8-step,5),(6-step,7),(7-step,3),(13,1),(17,3),(17,9))
                line(rim,(8-step,4),(12,2),(15,3))
            line(cloth,(10,17),(16,20),(22,17),n=2)
            stone(16,20,eye)
            sheet.paste(im,(frame*32,(k*4+face)*40))
            if k==0:
                for layer in range(8):
                    im=Image.new('RGBA',(32,40))
                    d=ImageDraw.Draw(im)
                    if layer<3: coat(['#345967','#844c37','#727d95'][layer],[ice, gold, ice][layer],6+layer)
                    if layer==3: helm(shade,gold)
                    if layer==4: arms(brass)
                    if layer==5: feet(steel)
                    if layer==6: stone(16,21,'#70ffff')
                    if layer==7:
                        slab(ink,9,24,22,27)
                        slab(brass,10,25,21,26)
                        slab(gold,15,24,17,27)
                    layers.paste(im,(frame*32,(layer*4+face)*40))
sheet.save('Art/vestments.png')
layers.save('Art/wardrobe.png')
