"""Original Splat pixel atlas sources. Run with Pillow from repository root."""
from PIL import Image, ImageDraw
from random import Random
from math import hypot, sin, cos, pi

ink, deep, iron, steel, snow = '#100f1c','#29243b','#515470','#8895ab','#ffeecd'
rust, brass, gold = '#683744','#c27b45','#ffd481'
mint, sea, jade = '#9affed','#319c9d','#195368'
red, rose = '#be3543','#ff754c'
rng = Random(410)
def cell(w=32,h=40):
    global sprite,draw
    sprite=Image.new('RGBA',(w,h))
    draw=ImageDraw.Draw(sprite)
def box(x,y,r,b,c):
    draw.rectangle((x,y,r,b),c)
def line(points,c,n=1):
    draw.line(points,c,n)
def poly(points,c,edge=ink):
    draw.polygon(points,c,edge)
def orb(x,y,r,c,edge=ink):
    draw.ellipse((x-r,y-r,x+r,y+r),c,edge)
def gem(x,y,r,c):
    poly([(x,y-r),(x+r,y),(x,y+r),(x-r,y)],c)
    box(x,y-1,x,y,snow)
def flame(x,y):
    poly([(x-4,y),(x-2,y-7),(x,y-4),(x+2,y-11),(x+4,y),(x,y+3)],red,None)
    poly([(x-2,y),(x+1,y-6),(x+2,y),(x,y+2)],gold,None)
    box(x,y-2,x,y,snow)

# Rows 0-3 are directional hooded bodies. The lower rows share the feet pivot.
sheet=Image.new('RGBA',(128,440))
for row in range(11):
    for frame in range(4):
        cell()
        hero=row<4
        runner=row==5
        large=row in (6,9,10)
        king=row==10
        mage=row==8
        wind=frame==3 and not hero
        step=[0,2,-2,0][frame]
        y=15+(frame==0)+runner*6-large*3-wind*2
        w=6+4*large
        cloth=[red]*4+['#496476','#3b6fa3','#755360','#366952','#804997','#906039','#982c44']
        light=[rose]*4+['#88a592','#75deed','#bc8570','#93cf79','#eba7ff',gold,rose]
        c,l=cloth[row],light[row]
        if not hero: draw.ellipse((4,31,28,37),'#09071ba0')
        for sign in (-1,1):
            x=16+sign*4+step
            b=34-max(0,step*sign)
            box(x-2,24,x+2,b,ink)
            box(x-1,27,x+1,b-2,iron)
            box(x-1,b-2,x+2,b-2,brass)
        poly([(16-w,y),(16+w,y),(18+w+step,32),(19,29),(15,32),(11,29),(13-w+step,32)],deep)
        poly([(17-w,y),(15+w,y),(16+w,28),(18,24),(16,29),(11,25),(15-w,29)],c)
        line([(16-w,y+4),(15-w,26)],l)
        for sign in (-1,1):
            x=16+sign*w
            b=y+5-wind*6
            orb(x,b,5 if large else 3,iron if large else c)
            line([(x-2,b-1),(x-1,b-2),(x+2,b-2)],gold if large else l)
            box(x-1,b+3,x+1,b+5,deep)
        box(11,y+9,21,y+10,ink)
        box(15,y+9,17,y+10,brass)
        if king or mage:
            draw.arc((5,0,27,22),-66,230,gold if king else l,2)
        # Stepped hood, cheek plates and eye slits.
        x=16+([0,2,0,-2][row] if hero else runner*3)
        poly([(x-7,y+2),(x-6,y-6),(x-2,y-10),(x+4,y-9),(x+7,y-4),(x+7,y+2),(x,y+5)],c if hero or mage else steel)
        line([(x-5,y-5),(x-2,y-8),(x+3,y-8)],l if hero or mage else snow)
        if row!=2:
            face=x+(2 if row==1 else -2 if row==3 else 0)
            poly([(face-5,y),(face-4,y-3),(face,y-5),(face+5,y-2),(face+4,y+2),(face,y+4)],ink)
            for a in [-3,1]: box(face+a,y-1,face+a+1,y,gold if hero else '#ff613e')
        line([(10,y+2),(16,y+6),(22,y+2)],brass,2)
        gem(16,y+6,2,mint if hero else gold)
        if row in (9,10):
            poly([(8,1),(13,6),(16,0),(19,6),(24,1),(22,10),(10,10)],brass)
            line([(10,4),(12,8),(20,8),(22,4)],gold)
            gem(16,7,2,red)
        if row==7:
            draw.arc((0,y-5,30,y+19),-70,70,gold,2)
            line([(20,y-4),(20 if wind else 24,y+7),(20,y+18)],snow)
        if mage:
            line([(25,29),(26,10)],brass,2)
            gem(26,7-frame,4,l)
        if runner:
            for k in [0,4]: poly([(1,y-12+k),(13,y-6+k),(12,y-2+k)],c)
        if row in (6,9,10):
            b=3 if wind else 15
            box(2,b,4,b+18,ink)
            box(3,b,3,b+17,brass)
            poly([(0,b),(8,b),(8,b+6),(4,b+9),(0,b+6)],iron)
            box(1,b+1,7,b+2,l)
        if row==4:
            line([(21,y+9),(29,y-4-wind*5)],ink,3)
            line([(21,y+9),(29,y-4-wind*5)],steel)
        if row==5:
            for side in (-1,1):
                a=16+side*9
                poly([(a,y+3),(a+side*5,y+10),(a+side*4,y+13),(a-side*2,y+6)],steel)
        if row==6:
            for j in range(3): line([(13+j*3,y+1),(13+j*3,y+5)],brass,2)
        if row==8:
            poly([(11,6),(16,1),(22,6),(16,9)],deep)
            gem(16,5,3,l)
        if row==9:
            poly([(19,18),(30,16),(31,26),(24,31),(19,25)],iron)
            gem(25,23,4,gold)
        if king:
            for s in (-1,1):
                poly([(16+s*6,18),(16+s*12,10),(16+s*15,14),(16+s*13,22)],brass)
                line([(16+s*6,18),(16+s*12,12),(16+s*14,14)],gold)
                line([(16+s*6,21),(16+s*10,29),(16+s*12,32)],red,2)
            gem(16,21,4,rose)
        if row==4:
            # Burial mask and a riveted buckler.
            orb(7,y+9,5,deep)
            draw.arc((2,y+4,12,y+14),130,320,steel,2)
            gem(7,y+9,2,brass)
            for t in [-2,0,2]: line([(16+t,y+1),(16+t,y+3)],steel)
        if row==7:
            poly([(7,y),(1,y-8),(8,y-6),(13,y-9),(10,y-2)],c)
            for t in [0,3]: line([(3+t,12),(8+t,21)],brass)
            line([(17,y+6),(30,y+6)],snow)
            poly([(27,y+3),(31,y+6),(27,y+9)],gold)
        sheet.paste(sprite,(frame*32,row*40))
sheet.save('Art/procession.png')

# Inventory glyphs double as held props.
atlas=Image.new('RGBA',(24*8,24*3))
for i in range(24):
    cell(24,24)
    if i in (0,3):
        line([(4,20),(12,12)],rust,4)
        poly([(7,13),(17,3),(22,2),(21,7),(11,17)],steel)
        line([(9,14),(20,3)],snow,2)
        line([(4,11),(13,20)],gold,2)
        gem(5,19,2,brass)
    if i==1:
        draw.arc((0,2,19,22),-90,90,brass,3)
        line([(10,2),(4,12),(10,22)],snow)
        line([(3,12),(22,12)],gold)
    if i==2:
        line([(4,21),(17,8)],brass,3)
        orb(16,7,6,gold)
        gem(16,7,5,sea)
    if i==4:
        poly([(3,4),(12,1),(21,4),(19,15),(12,22),(5,15)],brass)
        poly([(5,6),(12,3),(19,6),(17,14),(12,19),(7,14)],jade)
        gem(12,10,4,mint)
    if i==5:
        poly([(2,8),(7,3),(12,7),(17,3),(22,8),(18,12),(18,20),(6,20),(6,12)],iron)
        line([(5,8),(12,12),(19,8)],gold,2)
        box(6,16,18,17,brass)
    if i==6:
        orb(12,11,9,steel)
        box(4,10,20,20,iron)
        box(4,11,20,13,ink)
        box(11,4,13,17,gold)
    if i==7:
        for x in (4,13):
            box(x,4,x+5,18,rust)
            box(x,14,x+8,19,iron)
            box(x,7,x+5,8,gold)
    if i==8:
        draw.ellipse((4,6,19,21),outline=brass,width=3)
        gem(12,6,5,mint)
    if i==9:
        poly([(2,14),(6,7),(18,6),(22,16),(17,20),(3,20)],iron)
        poly([(2,14),(6,7),(18,6),(14,14)],steel)
        line([(3,14),(14,14)],snow)
    if i==10:
        orb(9,15,7,red)
        poly([(3,13),(6,3),(9,8),(22,1),(15,17)],rose,None)
        orb(9,15,4,gold,None)
    if i in (11,13):
        for r in (6,10): draw.arc((12-r,12-r,12+r,12+r),r*21,r*21+270,mint if i==11 else gold,2)
        if i==13: gem(16,5,4,snow)
    if i==12: poly([(12,1),(19,1),(13,10),(19,9),(6,23),(10,14),(4,15)],gold)
    if i==14:
        for a in range(6): line([(12,12),(12+10*cos(a*pi/3),12+10*sin(a*pi/3))],mint,3)
        gem(12,12,5,sea)
    if i==15:
        orb(12,12,10,jade)
        box(10,5,14,19,mint)
        box(5,10,19,14,mint)
    if i==16:
        for h in (0,7): line([(4,12+h),(12,4+h),(20,12+h)],gold,3)
    if i==17:
        orb(12,12,9,brass)
        orb(12,12,6,rust)
        gem(12,12,4,gold)
    if i==18:
        for x in (5,9,13,17): box(x,4+(x%3),x+2,16,steel)
        box(5,11,19,19,iron)
        box(6,16,19,17,gold)
    if i==19: flame(12,16)
    if i==20:
        for x in (2,12): box(x,5,x+9,20,brass);box(x+1,6,x+8,18,snow)
        gem(12,12,4,red)
    if i==21:
        box(2,6,21,20,rust)
        box(2,11,21,13,brass)
        for x in (4,17): box(x,6,x+1,20,gold)
        gem(12,12,3,gold)
    if i==22:
        poly([(1,6),(22,6),(18,11),(14,12),(14,16),(20,20),(5,20),(9,16),(9,12),(4,11)],steel)
        box(2,6,21,7,snow)
    if i==23:
        draw.arc((2,2,22,22),-65,245,gold,2)
        gem(12,12,6,sea)
    atlas.paste(sprite,(24*(i%8),24*(i//8)))
atlas.save('Art/relics.png')

# Slate pavers, diamond inlays and architectural reliefs.
tiles=Image.new('RGBA',(256,64))
for i in range(8):
    cell(64,32)
    if i<4:
        poly([(0,16),(32,0),(64,16),(32,32)],['#323444','#303141','#323643','#343543'][i],'#202131')
        line([(2,16),(32,1),(61,16)],'#484958')
        for k in range(26):
            x,y=rng.randrange(6,56),rng.randrange(5,26)
            if abs(x-32)+2*abs(y-16)<27: box(x,y,x+rng.randrange(3),y,rng.choice(['#424253','#272839']))
        if i==2: line([(12,22),(22,17),(20,15),(27,13)],'#202334')
        if i==3:
            for r in (9,15): line([(32-r,16),(32,16-r//2),(32+r,16),(32,16+r//2),(32-r,16)],'#645048')
    else:
        box(0,0,23,23,'#151b29')
        for y in (0,12):
            for x in range(-7 if y else 0,24,16):
                box(x,y,x+14,y+10,rng.choice(['#2e394a','#30394b','#323d50']))
                line([(x,y+7),(x,y),(x+13,y)],'#404b5c')
        if i==5: line([(2,0),(7,6),(6,9),(14,15),(12,19)],deep)
        if i==6:
            for j in range(6):
                x,y=rng.randrange(3,19),rng.randrange(3,19)
                box(x,y,x+2,y+2,deep)
                box(x,y,x+1,y,'#657084')
        if i==7:
            box(0,0,23,23,ink)
            for y in (0,8,16):
                box(1,y,22,y+6,iron if y==0 else deep)
                box(1,y,22,y,steel if y==0 else iron)
                box((y+7)%21,y,(y+7)%21,y+6,ink)
            box(1,6,22,6,'#82614b')
    tiles.paste(sprite,(i%4*64,i//4*32))
tiles.save('Art/slate.png')
cell(64,64)
for x in range(64):
    for y in range(64):
        alpha=max(0,1-hypot(x-31.5,y-31.5)/32)**2
        draw.point((x,y),(255,255,255,int(alpha*255)))
sprite.save('Art/halo.png')
