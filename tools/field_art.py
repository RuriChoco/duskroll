"""Draw Duskroll's original field sprites and terrain atlas with Pillow."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
import random
art = Path(__file__).resolve().parents[1] / 'art'
r = random.Random(8392)
pick, rand = r.choice, r.randint

def start(n=64):
    global sprite, pen
    sprite = Image.new('RGBA',(n,n))
    pen = ImageDraw.Draw(sprite)
def box(x,y,w,h,c): pen.rectangle((x,y,x+w-1,y+h-1),'#'+c)
def line(points,c,w=1): pen.line(points,'#'+c,width=w)
def poly(points,c): pen.polygon(points,'#'+c)
def blob(x,y,w,h,c): pen.ellipse((x-w,y-h,x+w,y+h),'#'+c)
def outlined():
    rim=Image.new('RGBA',sprite.size,'#15132b')
    rim.putalpha(sprite.getchannel('A').filter(ImageFilter.MaxFilter(3)))
    rim.alpha_composite(sprite)
    return rim
K='1a1730'; W='fff1c3'; G='ffc052'; D='73374a'; A='d8474e'; F='7d82a9'; L='cedcfa'
names=['knight','mage','goblin','skull','slime','bat','loot','king']
actors=Image.new('RGBA',(48*16,48*len(names)*2))
for row,name in enumerate(names):
    head=Image.open(art/(name+'.png')).convert('RGBA')
    flying=name in ['slime','bat']
    if not flying: head=head.crop((0,0,40,31))
    head=head.resize((31,31 if flying else 24),0)
    for back in range(2):
        for column in range(16):
            start(48)
            running=column>=8
            frame=0 if running else column
            gait=column%8
            # Columns 4–7 are wind-up, extension, brace and recoil. The combat
            # renderer rotates a separate sword or staff about the glove.
            step=[0,2,3,2,0,-2,-3,-2][gait] if running else [0,2,0,-2,-2,3,1,-1][frame]
            bounce=1 if step else 0
            armor,trim={
                'knight':(F,A),'skull':('ccc2b4','853457'),'mage':('664198','be78ff'),
                'king':('7e326b',G),'loot':('ab4d2c','fdc53d'),
                'goblin':('795040','a9c845')}.get(name,(F,L))
            if flying:
                h=[40,37,40,37,26,42,30,33][frame]
                if name=='bat' and running:
                    wings=head.resize((40,40),0)
                    for x in range(40):
                        flap=round([0,-4,-7,-4,0,4,7,4][gait]*max(0,(abs(20-x)-6)/14))
                        sprite.alpha_composite(wings.crop((x,0,x+1,40)),(x+4,5+flap))
                else:
                    sprite.alpha_composite(head.resize((40,h),0),(4,46-h))
            else:
                # Split boots, cloak, belt, gauntlets and the weapon arm.
                stance=[0,0,0,0,2,5,3,1][frame]
                if running: stance=[4,2,0,-1,4,2,0,-1][gait]
                for x,dy in [(16-stance,step),(26+stance,-step)]:
                    if running: dy=min(0,dy*2)
                    box(x,34+dy,6,8,'433458')
                    box(x-1,39+dy,8,4,K);box(x,39+dy,6,2,'945543')
                    box(x,35+dy,6,3,armor)
                poly([(15,21),(30,23),(35+step,39),(21,37),(3+step if running else 10+step,37 if running else 40)],'682849')
                box(15,23+bounce,17,12,armor)
                box(16,26+bounce,13,3,L if name=='knight' else trim)
                box(15,32+bounce,17,3,'4b293b');box(22,32+bounce,4,3,G)
                for x in [12,32] if frame<4 else [12]:
                    blob(x,27+bounce,4,4,'474063');blob(x,26+bounce,4,3,armor)
                    box(x-2,24+bounce,5,1,W);box(x-2,30+step,5,5,'95544a')
                if name=='mage':
                    poly([(17,28),(30,28),(35,40),(12,40)],armor)
                    line([(13,39),(34,39)],trim,2);box(20,32,3,7,G)
                    if frame<4:
                        line([(36,39),(39,12)],'bd7542',3)
                        blob(39,14,4,5,G);blob(39,13,3,4,'9e52f4');box(38,11,2,3,'9bfaff')
                else:
                    if name=='loot':
                        blob(12,31,9,9,'a66a32');blob(11,30,5,5,G);box(10,27,2,7,W)
                    else:
                        blob(12,31+step,6,7,'a55a36');blob(12,30+step,6,6,G)
                        blob(12,30+step,4,5,'375a9c' if name=='knight' else trim)
                        box(11,27+step,2,6,W)
                    if frame<4:
                        line([(33,36),(37,25)],'b25a3e',3)
                        poly([(34,27),(40,11+step),(43,8+step),(43,15+step),(38,29)],'879ccd')
                        line([(35,27),(42,10+step)],'f4faff',2)
                        line([(31,26),(41,30)],G,3)
                if frame>=4:
                    x,y=[(32,15),(41,27),(33,30),(30,36)][frame-4]
                    line([(29,28),(x,y)],'46335a',8);line([(29,27),(x,y)],armor,5)
                    blob(x,y,4,4,'95544a');box(x-2,y-2,5,2,W)
                if not back:
                    sprite.alpha_composite(head,(8+[0,0,0,0,-3,3,0,-4][frame],2+bounce+(3 if frame==6 else 0)))
                    line([(15,24+bounce),(22,27+bounce),(31,24+bounce)],trim,3)
                    if frame==6 and name!='mage':
                        blob(32,27,10,11,G);blob(32,27,8,9,'375a9c')
                        poly([(32,20),(37,26),(32,34),(27,26)],W)
                else:
                    poly([(15,21),(31,21),(33+step,37),(24,40),(12+step,37)],trim)
                    line([(21,27),(19+step,37)],D,2)
                    if name=='mage':
                        blob(23,18,10,9,'472b74')
                        poly([(8,16),(17,11),(21,4),(32,4),(28,8),(39,16)],'7e45bb')
                        box(10,15,28,3,'cd7bdb')
                    else:
                        blob(23,16+bounce,10,9,armor);box(14,16+bounce,20,3,'535479')
                        box(17,13,12,1,L)
                        if name=='knight':
                            line([(24,11),(21,5),(15,4),(11,9)],A,5)
                            line([(23,8),(19,3),(14,4)],'ff7a53',2)
            actors.alpha_composite(outlined(),(column*48,(row*2+back)*48))
actors.save(art/'actors.png')

terrain=Image.new('RGBA',(8*32,5*32))
colors=[
    ['316653','39765a','376f54','428159','46865e','65a465'],
    ['956549','b67e56','b17a50','bf8559','cc9461','e3ac70'],
    ['1f4363','286084','296882','2f7494','4592a3','69c5c7'],
    ['395c55','416a54','446e59','4a7558','528465','699e69'],
    ['514160','62526a','67596e','75647e','796f86','8c829b']]
for y,pal in enumerate(colors):
    for x in range(8):
        start(32); box(0,0,32,32,pal[2])
        for i in range(86):
            u,v=rand(-2,31),rand(-1,31)
            box(u,v,rand(2,9),rand(1,2 if y==2 else 5),pick(pal[1:4]))
        for i in range(23):
            u,v=rand(0,31),rand(0,31)
            box(u,v,rand(1,5 if y==2 else 3),1,pick(pal))
            if y in [0,3] and i%5==0:
                box(u,v-1,1,2,pal[4]);box(u+2,v-2,1,2,pal[5])
        if y==4:
            box(0,0,32,1,pal[4]);box(0,31,32,1,pal[0]);box(31,0,1,32,pal[0])
        terrain.paste(sprite,(32*x,32*y))
terrain.save(art/'terrain.png')

props=Image.new('RGBA',(64*12,64))
def store(i,outline=True):
    props.alpha_composite(outlined() if outline else sprite,(i*64,0))
for i in range(3):
    start()
    box(28,34,9,26,'542f37');box(29,42,2,18,'995139')
    line([(24,59),(32,53),(41,59)],'65323a',3)
    pal=[['122d3d','12443e','1f604c','31825a','5b9b60','96c963'],
         ['172542','223f51','215657','2a7564','429576','6dbb82'],
         ['402139','782f42','aa4140','ca513c','e17445','ffa753']][i]
    for level in range(3):
        h=49-10*level
        width=26-5*level
        poly([(32,h-26),(32-width,h),(32+width,h)],pal[0])
        for k in range(28):
            v=rand(0,24);u=rand(-v,v)*width//24
            blob(32+u,h-23+v,rand(3,5),rand(3,5),pal[0])
        for k in range(74):
            v=rand(0,23);u=rand(-v,v)*width//24
            n=max(1,min(4,3-(v+u)//15+rand(-1,0)))
            blob(32+u,h-27+v,rand(2,5),rand(2,5),pal[n])
            if k%2==0:box(31+u,h-30+v,3,2,pal[n+1])
    store(i)
start()
for x,y,w in [(20,54,10),(35,47,15),(49,55,7)]:
    poly([(x-w,y),(x-w+4,y-w),(x+3,y-w-3),(x+w,y-3),(x+w-2,y+5),(x-4,y+6)],'3c384f')
    poly([(x-w,y),(x-w+4,y-w),(x+3,y-w-3),(x+1,y+1),(x-4,y+3)],'71667c')
    line([(x-w+2,y-4),(x-w+4,y-w),(x+4,y-w-3)],'b1a0a0',2)
    box(x-3,y-w,7,2,'94a855')
store(3)
# Trader's awning
start()
box(9,27,46,29,'5d3434');box(13,31,38,19,'342036')
for x in (10,50):box(x,28,4,23,'c27545')
for x in range(4,60,7):
    dx=(32-x)//4;c= A if x%2 else W
    poly([(x+dx,14),(x+dx+6,14),(x+7,31),(x,31)],c)
    blob(x+3,31,3,4,c)
    box(x,30,7,2,D if c==A else 'd89356')
box(10,13,44,3,'e5a451')
box(7,48,50,11,'925139');box(6,47,52,3,'ffc76e')
for x in (17,42,49):
    box(x,39,2,6,W);blob(x,44,3,3,'43cada' if x==42 else 'ff6e63');box(x-1,42,1,2,W)
blob(29,39,6,6,'713682');box(26,39,7,4,K);box(27,40,1,2,G);box(31,40,1,2,G)
store(4)
# Forge
start()
box(18,7,16,28,'4c4359');box(16,6,20,4,'908097')
for j in range(6):
    for k in range(4):
        x=7+11*k+4*(j%2); y=25+j*5
        box(x,y,11,5,'382f4a');box(x+1,y,10,4,pick([F,'645779','877787']))
blob(29,43,13,13,K);box(16,41,27,13,K)
for x in range(18,41,2):box(x,rand(36,46),2,15,'ff6034')
blob(29,50,11,6,G);blob(29,52,8,4,W)
box(43,48,9,11,'514766');box(40,56,16,4,F)
poly([(31,40),(60,40),(53,49),(40,49)],'29243c');box(31,40,30,3,L)
store(5)
start()
for j in range(3):
    blob(32,55-j*5,21-j*4,6,'484267');blob(32,53-j*5,21-j*4,5,'857ead')
poly([(32,6),(45,24),(32,42),(19,24)],'3ebcec')
poly([(32,6),(32,39),(19,24)],'88ffec')
line([(22,24),(32,9)],W,2)
store(6)
start()
box(13,32,38,25,D);box(14,34,36,21,'bb6037')
for x in [15,42]:box(x,32,6,26,G)
box(12,41,40,4,'642937');box(13,39,38,2,G)
box(27,39,10,10,G);box(30,42,4,5,K);box(14,31,36,3,W)
store(7)
start()
box(13,24,38,33,'3c2541');box(15,21,34,4,'8b5c67')
for x in [10,45]:
    box(x,14,10,46,'605575');box(x,14,4,45,'97859a');box(x-2,13,14,5,G)
blob(32,32,10,9,W);box(26,36,12,9,W)
for x in [27,36]:blob(x,33,3,3,D)
box(30,39,2,6,K)
store(8)
start()
for y in range(4,64,6):
    box(0,y,64,6,'5d3736');box(0,y,64,4,pick(['b97647','a46a44','b67e53']))
    box(0,y,64,1,'ecad66')
    for x in (4,58):box(x,y+1,2,2,K)
store(9,False)
start()
for i in range(18):
    x,y=rand(6,56),rand(42,60)
    line([(x,y),(x-3,y-5)],'23533e',2);box(x,y-6,1,6,'95bd59')
    if i%3==0:blob(x,y-6,2,2,pick([W,'ff8395',G]));box(x,y-6,1,1,G)
store(10,False)
start()
box(30,23,4,35,'a86441');box(28,25,8,6,G)
poly([(26,27),(38,27),(41,16),(23,16)],'47344a')
blob(32,13,7,8,'ff5934');blob(32,15,5,6,G);blob(32,16,3,4,W)
store(11)
props.save(art/'props.png')
