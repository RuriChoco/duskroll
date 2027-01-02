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
def mask(name):
    start(40)
    if name=='moth':
        for side in (-1,1):
            def wing(x,y):return 20+x*side,y
            poly([wing(0,17),wing(18,3),wing(17,18),wing(10,22),wing(16,26),
                  wing(12,35),wing(4,29)],'69448d')
            poly([wing(1,18),wing(17,6),wing(13,17),wing(6,20)],'59e3ec')
            line([wing(0,21),wing(10,31),wing(13,27)],'df8afb',3)
            blob(*wing(11,14),3,3,K);blob(*wing(11,14),1,2,W)
            line([wing(1,15),wing(6,7),wing(8,6)],G,2)
        blob(20,22,4,10,K);blob(20,17,5,5,'cf75fa');box(17,16,7,3,W)
        box(19,23,3,7,G)
    elif name=='thorn':
        for dx in [0,19]:
            line([(11+dx,16),(5+dx,7),(6+dx,1)],'824438',4)
            line([(4+dx,8),(11+dx,6),(13+dx,2)],G,2)
        blob(19,19,14,11,'236052')
        for x in range(5,35,6):
            poly([(x-2,19),(x+1,7+x%4),(x+6,17),(x+1,21)],'80bf4a')
        box(9,18,22,7,K);box(12,19,5,3,'ff9246');box(23,19,5,3,'ff9246')
        poly([(20,10),(24,15),(20,21),(16,15)],W)
    elif name=='seer':
        poly([(2,27),(6,14),(19,1),(31,7),(37,28)],'453783')
        blob(20,19,13,9,'20174d')
        line([(5,27),(10,12),(19,5),(31,12),(36,27)],'a08bfa',3)
        poly([(9,18),(19,12),(30,18),(19,24)],'79efff')
        blob(20,18,3,5,K);box(20,15,2,3,W)
        box(18,3,4,6,G)
    elif name in ['guard','keeper']:
        boss=name=='keeper'
        metal='ad633d' if boss else '466393'
        edge='ffb83a' if boss else '92f4ff'
        blob(20,18,14,13,metal)
        box(6,14,28,15,metal);box(5,16,30,6,K);box(10,17,6,3,edge);box(24,17,6,3,edge)
        box(18,5,4,22,edge);box(4,12,32,3,edge)
        for x in [9,13,25,29]:box(x,24,2,6,K)
        for x in [3,30]:poly([(x,4),(x+6,10),(x+5,21),(x,12)],edge)
        if boss:
            poly([(9,3),(16,8),(20,0),(24,8),(32,3),(29,13),(11,13)],G)
            blob(20,9,3,3,'ff4545');box(19,7,2,2,W)
    return outlined()

names=['knight','mage','goblin','skull','slime','bat','loot','king','thorn','seer','guard','moth','keeper']
# Combat inserts: ready, coil, high cut, low guard, full reach, follow-through,
# landing and stagger. The last pair in each row is the glove pivot in Combat.cs.
#          head  dip  rear lead  hem      glove
poses = [(  0,   0,    16, 26,  39,    34, 28),
         ( -3,   4,    12, 28,  42,    31, 25),
         ( -2,   1,    12, 27,  37,    36, 15),
         ( -2,   5,    11, 29,  40,    35, 36),
         (  4,   1,     8, 32,  26,    42, 26),
         (  5,   4,     9, 32,  30,    40, 35),
         (  2,   3,    12, 30,  35,    38, 28),
         ( -5,   1,    13, 30,  33,    28, 37)]
actors=Image.new('RGBA',(48*(16+len(poses)),48*len(names)*2))
for row,name in enumerate(names):
    head=mask(name) if row>=8 else Image.open(art/(name+'.png')).convert('RGBA')
    flying=name in ['slime','bat','moth']
    if not flying: head=head.crop((0,0,40,31))
    head=head.resize((31,31 if flying else 24),0)
    for back in range(2):
        for column in range(16+len(poses)):
            start(48)
            running=8<=column<16
            pose=poses[column-16] if column>=16 else None
            frame=5 if pose else 0 if running else column
            gait=column%8
            # Columns 4–7 are wind-up, extension, brace and recoil. The combat
            # renderer rotates a separate sword or staff about the glove.
            step=[0,2,3,2,0,-2,-3,-2][gait] if running else [0,2,0,-2,-2,3,1,-1][frame]
            bounce=1 if step else 0
            armor,trim={
                'knight':(F,A),'skull':('ccc2b4','853457'),'mage':('664198','be78ff'),
                'king':('7e326b',G),'loot':('ab4d2c','fdc53d'),
                'thorn':('217454','8fce51'),'seer':('372781','ad7bfa'),
                'guard':('355895','8aeafa'),'keeper':('7d3646',G),
                'goblin':('795040','a9c845')}.get(name,(F,L))
            if flying:
                h=[40,37,40,37,26,42,30,33][frame]
                if name in ['bat','moth'] and running:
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
                boots=[(16-stance,step),(26+stance,-step)]
                if pose:
                    dx,bounce,rear,lead,hem,hx,hy=pose
                    boots=[(rear, -3 if column==20 else 0),(lead,0)]
                if running:
                    # The far boot passes behind the planted foot on the return stride.
                    boots=[(20+[9,4,0,-5,-10,-7,-1,6][i],[0,0,0,0,-1,-5,-7,-4][i])
                           for i in (gait,(gait+4)%8)]
                    bounce=[0,1,2,1][gait%4]
                for leg,(x,dy) in enumerate(boots):
                    if running or pose:
                        line([(23,32),(x+3,38+dy)],'433458',6)
                    box(x,34+dy,6,8,'433458')
                    box(x-1,39+dy,8,4,K);box(x,39+dy,6,2,'945543')
                    box(x,35+dy,6,3,'474063' if running and leg==0 else armor)
                if pose or running:
                    tail=hem if pose else 29+step
                    end=3 if running or tail<36 else 9
                    poly([(19,21),(30,25),(26,36),(15,35),(end,tail),(end+3,tail-4),(end-1,tail-7)],'682849')
                    line([(19,25),(12,tail-6),(end-1,tail-7)],trim,3)
                    line([(17,29),(end+1,tail-1)],trim,2)
                else:
                    poly([(15,21),(30,23),(35+step,39),(21,37),(10+step,40)],'682849')
                box(15,23+bounce,17,12,armor)
                box(16,26+bounce,13,3,L if name=='knight' else trim)
                box(15,32+bounce,17,3,'4b293b');box(22,32+bounce,4,3,G)
                for x in [12,32] if frame<4 else [12]:
                    blob(x,27+bounce,4,4,'474063');blob(x,26+bounce,4,3,armor)
                    box(x-2,24+bounce,5,1,W);box(x-2,30+step,5,5,'95544a')
                if name in ['mage','seer']:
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
                if frame>=4 and not pose:
                    x,y=[(32,15),(41,27),(33,30),(30,36)][frame-4]
                    line([(29,28),(x,y)],'46335a',8);line([(29,27),(x,y)],armor,5)
                    blob(x,y,4,4,'95544a');box(x-2,y-2,5,2,W)
                if not back:
                    shift=dx if pose else [0,0,0,0,-3,3,0,-4][frame]
                    sprite.alpha_composite(head,(8+shift,2+bounce+(3 if frame==6 else 0)))
                    line([(15,24+bounce),(22,27+bounce),(31,24+bounce)],trim,3)
                    if pose:
                        shoulder=(29+dx,27+bounce)
                        line([shoulder,(hx,hy)],'382949',9)
                        line([shoulder,(hx,hy)],armor,5)
                        blob(hx,hy,4,4,'582b42');blob(hx,hy-1,3,3,'be7344')
                        box(hx-2,hy-3,4,2,W)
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

terrain=Image.new('RGBA',(8*32,11*32))
colors=[
    ['316653','39765a','376f54','428159','46865e','65a465'],
    ['956549','b67e56','b17a50','bf8559','cc9461','e3ac70'],
    ['1f4363','286084','296882','2f7494','4592a3','69c5c7'],
    ['395c55','416a54','446e59','4a7558','528465','699e69'],
    ['514160','62526a','67596e','75647e','796f86','8c829b'],
    ['63323d','8b403b','984c3a','a65638','e88532','ffc66c'],
    ['884234','a75839','b46541','c47642','df8d4e','fca951'],
    ['344566','516785','5d7a97','6f90a8','82afc1','c8fbff'],
    ['4d7295','6682a4','7192b6','85a2c0','a9d9e2','eeffff'],
    ['192448','213459','263b68','2d4773','356977','63e5d7'],
    ['233961','2a4674','365383','426398','5d8ab5','7fcfe2']]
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
        if y>=9:
            for j in (0,16):
                box(0,j,32,1,pal[0]);box(0,j+1,32,1,pal[4])
                box((j+8)%32,j,1,16,pal[0])
        if y==4:
            box(0,0,32,1,pal[4]);box(0,31,32,1,pal[0]);box(31,0,1,32,pal[0])
        terrain.paste(sprite,(32*x,32*y))
terrain.save(art/'terrain.png')

props=Image.new('RGBA',(64*21,64))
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
# A greenhouse, a brass signal tower and the oracle's floating eye.
start()
for x in range(8,56,8):
    box(x,32,7,23,'216556');box(x,32,2,23,'6ee6ba')
poly([(4,33),(16,15),(33,6),(47,15),(60,33)],'34997a')
for x in range(4,61,14):line([(32,6),(x,32)],'b6f386',2)
box(4,32,56,4,G);box(24,37,16,21,'46253d');box(6,54,52,5,'81443c')
for x in (10,16,42,50):blob(x,49,5,5,'68af49');blob(x,45,3,3,'ff88b0')
store(12)
start()
poly([(9,59),(22,26),(42,26),(55,59)],'4b3853')
for y in range(30,60,8):box(23-(y-30)//3,y,18+(y-30)*2//3,3,'be7641')
box(10,53,44,6,G);box(15,22,34,7,'ab5b39');box(12,21,40,3,G)
for x in [21,31,39]:
    poly([(x-7,22),(x,4+x%7),(x+7,22)],'ff5c38');blob(x,18,4,5,G)
blob(32,15,4,7,W)
store(13)
start()
for y in [56,50,44]:blob(32,y,y-31,4,'8461aa');box(59-y,y-2,y*2-55,2,'df9dfc')
blob(32,24,19,19,'472b76');blob(32,24,16,16,'9263ca')
poly([(14,24),(32,13),(51,24),(32,35)],'74e4fc')
blob(32,24,5,10,K);box(33,17,3,5,W)
for x in [7,55]:blob(x,22,3,4,G)
store(14)
# Ice pines and branching corals for the submerged streets.
for i in (15,16):
    start()
    box(28,29,8,32,'3b3653')
    for y in [54,43,32]:
        w=y//2-3
        poly([(32,y-28),(32-w,y),(32+w,y)],'275276' if i==15 else '334873')
        poly([(32,y-29),(32-w,y-5),(28,y-10),(33,y-5),(37,y-9),(32+w,y-5)],
             'b3eaf3' if i==15 else '769ed4')
    store(i)
start()
for x,y in [(8,25),(17,11),(31,5),(44,16),(56,22)]:
    line([(31,59),(x,37),(x,y)],'14425d',9)
    line([(31,56),(x,37),(x,y)],'2a988f',5)
    line([(x,34),(x+5,y+10),(x+5,y+3)],'53d7be',3)
    blob(x,y,3,4,'97fff0')
for x in [16,27,36,49]:blob(x,53,7,5,'7847a5')
store(17)
# The old schoolhouse, a broken arch and glass anemones.
start()
box(10,26,43,34,'1c2446')
for x in (11,25,39):
    box(x,30,12,26,'394b75')
    box(x+2,34,8,14,'171839')
    box(x+3,35,6,11,'58c7c6' if x==11 else 'ffb464')
    box(x+5,34,2,14,'242454');box(x+2,39,8,2,'242454')
    box(x,48,12,3,'697fb2')
box(42,7,7,19,'373862');box(41,6,9,3,'6674a0')
poly([(3,30),(29,3),(59,30)],'202041')
for y in (11,16,21,26):
    box(33-y,y,2*y-6,4,'705084');box(33-y,y,2*y-6,1,'af7aae')
line([(4,29),(29,3),(58,29)],'498ca5',2)
box(5,29,54,3,'6289b0')
for x in (8,13,32,48,54):
    box(x,27,2,x%11+4,'3a998d')
for x in range(6,60,9):blob(x,56,6,4,'295977')
store(18)
start()
for x,h in [(10,14),(39,37)]:
    box(x,h,16,57-h,'3f547d')
    box(x+2,h,3,57-h,'799dba')
    box(x+11,h,3,57-h,'2b3861')
    for y in range(52,h,-11):box(x,y,16,2,'20345c')
    box(x-4,54,24,6,'354169');box(x-4,54,24,2,'6ebdcb')
    box(x-3,h,22,5,'557da0');box(x-3,h,22,2,'8bdfed')
for x,y in [(10,10),(16,5),(26,3)]:
    box(x,y,10,8,'4d7494');box(x,y,9,2,'81c6d8')
line([(13,8),(23,16),(18,29),(7,33)],'2ca394',3)
store(19)
start()
for x,y in [(17,45),(30,34),(45,41)]:
    line([(x-5,55),(x,y)],'56b6bd',2)
    blob(x,y,4,5,'7561cd');blob(x,y-2,3,3,'edadfd');box(x-1,y-4,2,2,W)
store(20,False)
props.save(art/'props.png')
