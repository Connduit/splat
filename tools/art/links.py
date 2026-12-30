"""Linked support seals with different cores for each family."""
from PIL import Image,ImageDraw
sheet=Image.new("RGBA",(192,24))
for i in range(8):
    cell=Image.new("RGBA",(24,24))
    d=ImageDraw.Draw(cell)
    c=['#f1b060','#c3a1fa','#89c8ff','#80e1c7','#ffc589','#f48c78','#baeb88','#d8bfdc'][i]
    d.ellipse((2,2,21,21),'#17202a','#ae794a',2)
    for x in (1,18):
        d.rectangle((x,10,x+4,13),'#ffd481','#302435')
    if i==0:
        for y in (8,12,16): d.line([(7,12),(16,y)],c,2)
    if i==1:
        for x in (10,14): d.ellipse((x-3,x-3,x+3,x+3),outline=c,width=2)
    if i==2:
        d.polygon([(7,6),(17,6),(13,12),(17,17),(7,17),(11,12)],c)
    if i==3:
        d.polygon([(6,8),(12,6),(17,8),(16,14),(12,18),(7,14)],outline=c,width=2)
    if i==4:
        d.ellipse((8,6,16,14),c)
        for x in (10,14): d.rectangle((x-1,10,x,11),'#191326')
        d.rectangle((10,14,14,16),c)
    if i==5:
        d.line([(12,6),(12,18)],c,3)
        d.line([(7,12),(17,12)],c,3)
    if i==6:
        d.polygon([(12,5),(17,14),(15,17),(9,17),(7,14)],c)
    if i==7:
        d.regular_polygon((12,12,6),4,45,outline=c,width=2)
        d.rectangle((11,11,13,13),c)
    sheet.paste(cell,(24*i,0))
sheet.save('Art/UI/links.png')
