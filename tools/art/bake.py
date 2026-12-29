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
# Twelve silhouettes per province, including the three service roles and two boss ranks.
host=Image.new('RGBA',(128,40*(11+6*12+6)))
host.paste(sheet)
for zone,accent in enumerate([snow,'#b8dc68',rose,'#9af8ff',gold,'#f598ff']):
    for role,base in enumerate([4,5,6,7,8,9,10,6,8,8,9,10]):
        for f in range(4):
            cell()
            sprite.paste(sheet.crop((32*f,40*base,32*f+32,40*base+40)))
            boss=role in (6,10,11)
            rise=[1,0,1,-2][f]
            y=10+rise
            for s in (-1,1):
                x=16+7*s
                if zone==0:
                    poly([(x,y),(x+s*4,y-2),(x+s*2,y+6),(x,y+8)],snow)
                    line([(x,y+2),(x+s,y+3)],iron)
                if zone==1:
                    t=x+s*(5+boss)
                    line([(x,y+5),(t,y-1),(t+s,1+f%2)],brass,2)
                    line([(t,y-2),(t-4*s,y-4),(t-4*s,y-7)],gold)
                    poly([(t,y),(t+3*s,y-4),(t+2*s,y+1)],accent)
                if zone==2:
                    poly([(x,y+6),(x+6*s,y-4),(x+7*s,y+5),(x+3*s,y+9)],rust)
                    line([(x+s,y+5),(x+5*s,y),(x+4*s,y+5)],rose)
                if zone==3:
                    poly([(x-s,y+8),(x+5*s,y-8),(x+7*s,y+2),(x+s,y+9)],jade)
                    line([(x,y+6),(x+5*s,y-5),(x+4*s,y+3)],accent)
                if zone==4:
                    poly([(x,y+8),(x+6*s,y+4),(x+6*s,y+15),(x+2*s,y+12)],red)
                    line([(x+s,y+8),(x+5*s,y+6),(x+5*s,y+10)],gold)
                if zone==5:
                    tail=[2,0,3,5][f]
                    pts=[(x,17),(x+s*6,23),(x+s*5,30),(x+s*tail,34),(x+s,30)]
                    line(pts,ink,5)
                    line(pts,'#8a539d',3)
                    line(pts,accent)
                    orb(x,y-2,3,deep)
                    gem(x,y-2,2,accent)
                if role==1:
                    line([(x,22),(x+6*s,26),(x+4*s,31)],accent,2)
                if role==5 or boss:
                    gem(x+4*s,16+rise,3,accent)
            if role==7:
                poly([(1,15+rise),(15,15+rise),(14,30),(8,34),(2,30)],iron)
                line([(3,29),(3,18+rise),(13,18+rise),(13,29)],gold)
                gem(8,24,5,accent)
            if role in (8,9):
                stroke=24 if role==9 else 6
                line([(stroke,30),(stroke,10+rise)],brass,2)
                orb(stroke,y,5,ink)
                if role==8:
                    box(stroke-1,y-4,stroke+1,y+4,mint)
                    box(stroke-4,y-1,stroke+4,y+1,mint)
                else:
                    orb(stroke,y,4,'#bd6aec')
                    orb(stroke+1,y-1,3,ink)
                    gem(stroke,y+1,2,snow)
            if boss:
                # Distinct faceplates and animated crests, common foot registration.
                if zone==0:
                    poly([(10,y),(22,y),(20,y+8),(16,y+11),(12,y+8)],snow)
                    for x in (13,19): orb(x,y+3,2,ink)
                    for x in (14,16,18): box(x,y+6,x,y+8,iron)
                elif zone==1:
                    for x in (12,16,20):
                        line([(16,21),(x,y),(x-3,3+f%3)],'#724636',3)
                        gem(x,y,3,accent)
                elif zone==2:
                    for x in (12,16,20): flame(x,12+rise+(x+f)%3)
                    box(10,13,22,16,ink)
                    box(12,14,20,14,gold)
                elif zone==3:
                    for x in (11,16,21): gem(x,7+rise+abs(16-x),6,accent)
                elif zone==4:
                    poly([(7,2),(13,8),(16,1),(19,8),(25,2),(22,13),(10,13)],brass)
                    line([(10,11),(22,11)],gold,2)
                    gem(16,10,4,red)
                else:
                    draw.ellipse((5,y-4,27,y+9),ink,accent,2)
                    orb(16,y+2,5,accent)
                    box(15,y-2,17,y+6,ink)
                if role==11:
                    for s in (-1,1):
                        poly([(16+s*6,22),(16+s*15,17),(16+s*12,32),(16+s*7,28)],deep)
                        line([(16+s*7,23),(16+s*13,20),(16+s*11,29)],accent,2)
                    gem(16,24+rise,6,accent)
                    # A suspended second mantle travels against the stride.
                    for sign in (-1,1):
                        a=16+sign*12
                        b=6+[0,2,1,-2][f]
                        gem(a,b,4,accent)
                        line([(a,b+4),(a+sign*2,b+9)],gold)
                    if zone==0: line([(11,14),(16,17),(21,14)],red,2)
                    if zone==1: orb(16,13,5,ink,accent)
                    if zone==2: gem(16,13,5,gold)
                    if zone==3: line([(9,17),(16,21),(23,17)],snow,2)
                    if zone==4: gem(16,16,4,gold)
                    if zone==5: draw.arc((6,1,26,25),20,310,gold,2)
            host.paste(sprite,(32*f,40*(11+12*zone+role)))
# Staff at the five stalls and the expedition gate.
for job,cloth in enumerate(['#af6089','#526099','#368273','#ae693d','#814044','#266478']):
    for f in range(4):
        cell()
        y=[1,0,1,2][f]
        poly([(10,15+y),(22,15+y),(27,33),(6,33)],cloth)
        line([(10,18),(8,31),(23,31)],gold)
        box(10,23,22,25,deep)
        orb(16,13+y,7,'#c68460')
        for x in (13,18): box(x,13+y,x+1,14+y,ink)
        poly([(7,11+y),(11,5+y),(20,4+y),(25,11+y)],cloth)
        line([(9,10+y),(22,9+y)],gold)
        if job==0:
            for x in (9,22):
                box(x,10+y,x+2,20+y,rust)
                box(x,16+y,x+2,17+y,gold)
            orb(10,5+y,4,rust)
            gem(10,5+y,2,gold)
        elif job==1:
            for x in (13,19): orb(x,13+y,3,jade,brass)
            line([(14,12+y),(18,12+y)],gold)
        elif job==2:
            poly([(6,11+y),(16,1+y),(21,2+y),(18,4+y),(25,11+y)],jade)
            line([(8,10+y),(19,8+y),(23,10+y)],mint)
        elif job==3:
            draw.arc((7,4+y,25,14+y),168,355,gold,3)
            gem(16,9+y,3,red)
        elif job==4:
            box(7,9+y,24,14+y,deep)
            box(10,11+y,21,11+y,rose)
            poly([(8,17+y),(13,21+y),(19,21+y),(24,17+y),(23,31),(9,31)],rust)
            line([(10,23+y),(21,23+y)],brass)
        else:
            poly([(8,12+y),(12,5+y),(18,3+y),(23,10+y)],iron)
            line([(10,10+y),(21,9+y)],steel,2)
        if job in (1,3,4):
            poly([(10,15+y),(16,17+y),(22,15+y),(16,24+y)],steel if job==1 else deep)
        h=[0,-2,-6,2][f]
        if job==0:
            for s in (-1,1):
                line([(24+s*3,15+h),(24-s*3,26+h)],snow)
                orb(24-s*3,26+h,2,gold)
        elif job==1:
            poly([(6,18+y),(15,21+y),(22,18+y),(22,26+y),(15,29+y),(6,26+y)],snow)
            line([(15,21+y),(15,28+y)],brass)
        elif job==2:
            orb(24,22+h,5,jade)
            box(22,15+h,25,19+h,steel)
            box(21,22+h,27,24+h,mint)
            orb(25,12+h,2,mint)
        elif job==3:
            orb(22,25+y,6,brass)
            gem(22,24+y,4,gold)
            orb(7,19+h,3,gold)
        elif job==4:
            line([(24,27+h),(24,16+h)],brass,2)
            box(18,13+h,30,19+h,ink)
            box(19,14+h,29,17+h,steel)
            if f==3: flame(26,31)
        else:
            line([(24,7),(24,34)],brass,2)
            poly([(24,5),(12+h,2),(15,9),(24,12)],sea)
            gem(19,7,3,gold)
        host.paste(sprite,(32*f,40*(83+job)))
host.save('Art/procession.png')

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

# Architecture. 64px square cells, grounded at (32,55).
props=Image.new('RGBA',(512,64))
for i in range(8):
    cell(64,64)
    draw.ellipse((4,44,60,61),'#100e1c90')
    if i in (0,1):  # shop and smithy
        box(7,22,56,53,ink)
        for x in range(9,55,5):
            box(x,22,x+3,51,'#643e37')
            box(x,23,x,52,'#956146')
        box(16,25,47,42,deep)
        for x in [10,49]:
            box(x,22,x+4,56,rust)
            box(x,23,x+1,54,brass)
            box(x-1,46,x+5,47,gold)
        box(6,41,57,45,ink)
        box(7,41,56,42,brass)
        if i:
            box(40,4,50,20,ink)
            for j in range(4): box(41,5+j*4,49,7+j*4,iron)
            draw.arc((18,24,43,54),180,360,steel,4)
            for x in [27,34,37,30]: flame(x,38)
            for x in (14,49): box(x,32,x+2,39,steel)
        else:
            for x in [16,21,26,41,46]:
                orb(x,37,3,rng.choice([sea,red,brass]))
                box(x-1,32,x+1,34,gold)
        for j in range(8):
            x=4+7*j
            c=(iron if j%2 else deep) if i else ('#6b2636' if j%2 else '#9e3f40')
            poly([(x,23),(x+4,11),(x+9,11),(x+7,23),(x+4,26)],c)
            line([(x+1,22),(x+6,22)],brass)
        line([(8,10),(55,10)],gold,2)
        gem(32,14,6,gold if i else mint)
        for x in (6,57):
            box(x,25,x,31,ink)
            box(x-2,30,x+2,37,brass)
            box(x-1,31,x+1,35,gold)
    if i==2: # sealed reliquary
        box(10,29,54,55,ink)
        for y in range(30,54,5): box(11,y,53,y+3,'#774338')
        for x in (14,46):
            box(x,29,x+4,54,brass)
            box(x,30,x+1,52,gold)
        box(10,38,54,41,brass)
        box(10,38,54,38,gold)
        gem(32,41,7,mint)
    if i==3:
        draw.ellipse((9,6,54,53),'#0c1728',ink,3)
        for r,c in [(24,iron),(21,brass),(19,jade),(14,sea),(9,mint)]:
            draw.arc((32-r,30-r,32+r,30+r),-55+r*7,260+r*7,c,3)
        for x in (7,51):
            box(x,33,x+6,55,deep)
            box(x,33,x+5,34,brass)
            gem(x+3,30,4,mint)
        gem(32,30,6,mint)
    if i in (4,5):
        poly([(10,18),(21,8),(43,8),(54,18),(48,56),(16,56)],deep)
        poly([(12,16),(22,6),(42,6),(52,16),(46,50),(18,50)],iron,brass)
        line([(15,16),(23,9),(41,9),(48,16)],steel,2)
        if i==4:
            line([(32,12),(32,40)],deep,5)
            line([(23,21),(41,21)],deep,5)
            gem(32,21,4,gold)
        else:
            orb(32,23,10,'#b0a799')
            for x in (28,36): orb(x,24,3,ink)
            box(29,30,35,35,'#b0a799')
            for x in (30,33): box(x,31,x,35,deep)
        for x in (13,49):
            box(x-2,39,x+2,49,'#c6ad81')
            flame(x,38)
    if i==6:
        for j in range(13):
            x,y=rng.randint(6,52),rng.randint(24,54)
            poly([(x,y),(x+2,y-5),(x+6,y-3),(x+7,y)],iron)
        for x,y in [(16,32),(24,48),(40,37)]:
            line([(x,y),(x+9,y-6)],'#afa392',3)
            for t,b in [(x,y),(x+9,y-6)]: orb(t,b,2,'#afa392')
    if i==7:
        for x,y in [(18,42),(30,36),(42,46)]:
            box(x-3,y,x+3,54,'#be906c')
            box(x-2,y,x-1,51,'#ffe4bf')
            flame(x,y-4)
    props.paste(sprite,(64*i,0))
props.save('Art/cloister.png')

# Relic register. Skill and equipment emblems grouped by their actual effect.
for i in range(24,60):
    cell(24,24)
    c=(mint if i in (26,30,48) else '#ac85f5' if i in (29,35,37,38,40,41,46,47,49)
       else rose if i in (24,32,33,36,39,45) else '#82dcff' if i in (25,27,28,42,43,44)
       else gold)
    draw.ellipse((2,2,21,21),fill='#201b28',outline='#473442')
    def slash(x,y,u,v,col):
        line([(x,y),(u,v)],ink,5)
        line([(x,y),(u,v)],col,3)
        line([(x,y),(u,v)],snow)
    def target():
        draw.ellipse((4,4,20,20),outline=c,width=2)
        for p in [(12,1),(12,23),(1,12),(23,12)]:
            line([p,((p[0]+12)//2,(p[1]+12)//2)],snow)
    def skull(x,y):
        orb(x,y,6,'#dfd5b9')
        box(x-3,y+3,x+3,y+7,'#dfd5b9')
        for j in (-3,2): box(x+j,y,x+j+1,y+2,ink)
        for j in (-2,0,2): box(x+j,y+5,x+j,y+7,deep)
    if i==24:
        draw.arc((0,1,22,23),200,340,c,3)
        slash(4,20,18,6,gold)
        line([(4,12),(12,20)],brass,2)
    if i in (25,26,28):
        for j in (0,5,10):
            if i==28: slash(7+j,3,2+j,19,c);gem(3+j,18,3,c)
            else: slash(2+j,18-j//3,11+j,6-j//3,c)
        if i==26: orb(16,16,4,sea);orb(15,15,2,mint)
    if i in (27,35,42):
        for end in ([(3,4),(13,2),(21,8)] if i==42 else [(21,3)]):
            slash(6,20,*end,c)
            gem(*end,3,c)
        if i==35: draw.arc((3,4,18,20),45,236,c,2)
        if i==27: line([(3,11),(11,21)],gold,2)
    if i in (29,37,49):
        for x,y in ([(6,11),(17,8),(13,18)] if i==49 else [(12,12)]):
            orb(x,y,4 if i==49 else 7,deep,c)
            gem(x,y,3 if i==49 else 5,c)
        if i==29: line([(2,22),(9,11),(14,17),(20,6)],mint,2)
        if i==37: draw.ellipse((1,9,22,16),outline=snow)
    if i in (30,46,48):
        for j in range(8):
            t=j*pi/4
            line([(12,12),(12+11*cos(t),12+11*sin(t))],c,3)
        if i==48:
            for x,y in [(8,14),(16,14),(12,7)]: orb(x,y,4,jade,c)
        else: skull(12,10)
        if i==30: line([(2,21),(2,7),(5,3)],mint,2)
    if i in (31,39,54):
        slash(4,20,20,3,c)
        line([(3,11),(13,21)],brass,3)
        if i==39: slash(19,20,4,4,steel)
        else: gem(8,7,5,c)
    if i==32:
        for x in [3,9,15]: poly([(x,19),(x+2,8),(x+6,16),(x+6,22)],iron)
        line([(17,1),(10,9),(14,10),(9,18)],c,3)
    if i==33:
        poly([(2,4),(7,14),(19,9),(22,16),(11,21),(5,19)],brass)
        line([(3,4),(9,15),(20,11)],gold,2)
        draw.arc((7,1,21,14),270,350,c,2)
    if i in (34,51):
        poly([(3,4),(12,1),(21,4),(19,15),(12,22),(5,15)],iron,brass)
        if i==34:
            for j in [6,11,16]: line([(j,15),(j+2,6)],snow,2)
        else: box(11,5,13,17,gold);box(7,8,17,10,snow)
    if i==36:
        poly([(3,14),(20,1),(16,8),(23,5),(15,19)],rose)
        orb(9,15,7,brass); orb(9,15,5,iron,gold);orb(7,14,2,deep)
    if i in (38,40):
        for x in ([7,16] if i==40 else [15]):
            poly([(x-6,14),(x-4,7),(x,3),(x+6,9),(x+6,18),(x,21)],deep,c)
            line([(x-3,11),(x,12),(x+3,11)],snow)
        if i==38:
            for j in (7,12,17): line([(1,j),(10,j-3)],c,2)
    if i==41:
        for j in range(6): orb(5+3*j,14-j%3*3,4,iron,c)
        draw.arc((4,5,20,20),0,180,deep,3)
    if i in (43,53):
        target()
        if i==43: gem(12,12,3,rose)
        else: line([(8,10),(12,15),(16,10)],gold,2)
    if i==44:
        poly([(2,2),(9,7),(15,7),(22,2),(19,16),(12,22),(5,16)],steel)
        line([(4,8),(12,17),(20,8)],snow,2)
        box(10,16,14,18,ink)
    if i==45:
        flame(12,15)
        line([(2,12),(8,19),(17,19),(22,12)],steel,3)
        for x in [4,9,14,19]: line([(x,17),(x,13)],gold)
    if i==47:
        draw.arc((1,1,21,21),90,365,c,3)
        poly([(7,15),(12,3),(17,15),(12,20)],red)
        line([(10,15),(12,17)],rose)
    if i in (50,52):
        draw.ellipse((1,14,22,21),outline=c,width=2)
        if i==50: slash(12,2,12,18,gold);line([(5,7),(19,7)],snow,2)
        else:
            for j in [5,12,19]: gem(j,9+(j!=12)*4,4,c)
    if i==55:
        box(1,7,22,16,rust)
        box(8,6,16,17,gold);box(10,8,14,15,deep)
    if i==56: line([(3,2),(12,15),(21,2)],gold,2);gem(12,15,6,rose)
    if i==57: line([(3,9),(12,12),(21,9)],brass,4);line([(12,10),(6,21)],red,3)
    if i in (58,59):
        poly([(3,4),(9,2),(12,7),(16,2),(21,4),(18,19),(6,19)],rust if i==58 else jade)
        for y in [8,12,16]: line([(6,y),(12,y+2),(18,y)],gold if i==58 else mint)
    if i==24:
        codex=Image.new('RGBA',(192,192))
        codex.paste(atlas,(0,0))
    codex.paste(sprite,(24*(i%8),24*(i//8)))
codex.save('Art/relics.png')

# Single-texture combat stamps. Neutral white takes the damage type tint.
effects=Image.new('RGBA',(192,24))
for i in range(8):
    cell(24,24)
    if i==0:
        poly([(0,12),(16,6),(22,12),(16,18)],'#ffffff99',None)
        poly([(4,12),(16,9),(22,12),(16,15)],'white',None)
    if i==1:
        poly([(1,11),(13,10),(13,6),(23,12),(13,18),(13,14),(1,13)],'white')
    if i==2:
        for x in (5,12,19): poly([(x-3,13),(x,3),(x+3,13),(x,19)],'white')
    if i==3:
        poly([(0,12),(8,10),(12,0),(15,10),(23,12),(15,14),(12,23),(10,14)],'white',None)
    if i==4:
        skull(12,9);box(8,18,16,22,jade)
    if i==5:
        poly([(1,5),(10,11),(13,11),(22,5),(18,14),(12,17),(7,15)],gold)
        gem(12,13,3,snow)
    if i==6:
        poly([(3,18),(9,10),(21,3),(15,14)],steel)
        line([(6,17),(20,4)],snow,2)
        gem(5,18,3,gold)
    if i==7:
        poly([(2,11),(11,2),(21,11),(11,21)],'white',ink)
    effects.paste(sprite,(24*i,0))
effects.save('Art/sparks.png')
