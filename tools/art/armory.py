"""Held relics. Local grip (16, 26), blade up, bow fires right."""
from PIL import Image, ImageDraw
ink,shade,steel,edge,gold,wood,gem='#100f1c','#41405a','#8895ab','#e1f5ff','#ffd481','#a46442','#85ffe7'
sheet=Image.new('RGBA',(256,120))
for i,name in enumerate('sword greatsword dagger rapier axe greataxe mace hammer maul spear polearm halberd pike bow crossbow wand staff scepter shield tower orb book quiver guard'.split()):
    im=Image.new('RGBA',(32,40))
    d=ImageDraw.Draw(im)
    def stroke(points,c,w=1):
        d.line(points,ink,w+2)
        d.line(points,c,w)
    def plate(points,c=steel):
        d.polygon(points,c,ink)
    def jewel(x,y,r,c=gem):
        plate([(x,y-r),(x+r,y),(x,y+r),(x-r,y)],c)
        d.point((x-1,y),edge)
    if i<18 and i not in (13,14):
        stroke([(16,18 if i==2 else 9),(16,38 if i in (9,10,11,12,16) else 31)],wood,2)
        jewel(16,30,2,gold)
    if i<4 or 9<=i<=12:
        base=21 if i<4 else 12
        w=[3,5,3,2,0,0,0,0,0,3,4,3,2][i]
        tip=[4,0,11,3][i] if i<4 else 0
        plate([(16,tip),(16+w,tip+6),(18,base),(14,base),(16-w,tip+6)])
        d.line([(16,tip+2),(16,base-1)],edge)
        stroke([(16-w-2,base-2),(16,base),(18+w,base-2)],gold)
        jewel(16,base,2)
    if i in (4,5,11):
        for s in ([1,-1] if i==5 else [1]):
            plate([(15,6),(16+s*7,5),(16+s*10,2),(16+s*12,10),(16+s*9,17),(16+s*6,12),(15,11)])
            d.line([(16+s*9,6),(16+s*10,10),(16+s*9,14)],edge,2)
        jewel(16,9,3,gold)
    if i in (6,7,8,17):
        w=[6,8,11][i-6] if i!=17 else 5
        plate([(16-w,5),(16+w,5),(15+w,14),(17-w,14)],shade)
        for x in (17-w,14+w): d.rectangle((x,6,x+1,13),steel)
        d.line([(17-w,6),(15+w,6)],edge)
        jewel(16,9,5,gold)
        if i in (6,17): jewel(16,4,4,gem if i==17 else steel)
    if i in (13,14):
        h=13 if i==13 else 10
        stroke([(8,26-h),(17,20),(17,32),(8,26+h)],wood,2)
        if i==14: stroke([(5,26),(26,26)],shade,4)
    if i in (15,16):
        y=14 if i==15 else 7
        for s in (-1,1): stroke([(16,y+6),(16+5*s,y+1),(16+4*s,y-4)],gold)
        jewel(16,y,4)
    if i in (18,19):
        if i==18: d.ellipse((7,17,25,35),shade,ink)
        else: plate([(6,13),(26,13),(24,32),(16,39),(8,32)],shade)
        d.arc((9,19,23,33),-70,230,gold,2)
        jewel(16,26,5,steel)
    if i==20:
        d.ellipse((9,18,23,32),'#315890',ink)
        d.arc((11,20,21,30),120,300,gem,2)
        jewel(17,23,3)
    if i==21:
        d.rectangle((9,17,23,34),'#712745',ink)
        d.rectangle((11,18,12,33),gold)
        jewel(17,25,5,gold)
    if i==22:
        for x in (12,16,20):
            stroke([(x,6),(x,22)],wood)
            jewel(x,8,3,edge)
        d.rectangle((10,17,22,33),'#713d37',ink)
        d.line([(11,19),(21,19)],gold,2)
    if i==23:
        stroke([(16,25),(11,31),(15,37)],'#b83942',3)
        jewel(16,26,4,gold)
    sheet.paste(im,(i%8*32,i//8*40))
sheet.save('Art/armory.png')
