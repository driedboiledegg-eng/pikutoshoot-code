# スキルの絵（1 章）の下絵：「技が起きている瞬間」。開発者が選んだ 4 つ（化かし・突進・脱兎・群猟）は前の絵を手本にそのまま置き、
# 残り 7 つはおおまかな構図だけを描く。  python3 Tools/skill_icons/guides_scene.py
import os, sys, math, colorsys
from PIL import Image, ImageDraw
H=os.path.dirname(os.path.abspath(__file__)); R=os.path.dirname(os.path.dirname(H)); sys.path.insert(0,H)
import shapes as sk
OUT=R+'/ArtSource/raw/ch1/pose/'; I=R+'/Assets/assets/skills/icons/'; N=300; INK='#140d12'
def old(n,blue=False,k=4):
    a=Image.open(I+n+'.png').convert('RGBA'); p=a.load()
    for y in range(a.height):
        for x in range(a.width):
            r,g,b,al=p[x,y]
            if blue:
                h,s,v=colorsys.rgb_to_hsv(r/255,g/255,b/255); r,g,b=[int(c*255) for c in colorsys.hsv_to_rgb(.56,s*.75,v)]
            p[x,y]=(r,g,b,255 if al>127 else 0)
    return a.resize((a.width*k,a.height*k),0)
class Cell:
    def __init__(s): s.im=Image.new('RGBA',(N*3,N*3),(0,0,0,0)); s.d=ImageDraw.Draw(s.im)
    def p(s,c,*q): q=[(x*3,y*3) for x,y in q]; s.d.polygon(q,fill=c); s.d.line(q+[q[0]],fill=INK,width=9,joint='curve')
    def e(s,c,x,y,rx,ry=None): ry=ry or rx; s.d.ellipse([(x-rx)*3,(y-ry)*3,(x+rx)*3,(y+ry)*3],fill=c,outline=INK,width=9)
    def arc(s,c,x,y,r,a,b,w=9): s.d.arc([(x-r)*3,(y-r)*3,(x+r)*3,(y+r)*3],a,b,fill=c,width=w*3)
    def star(s,c,x,y,r,a=-90): s.p(c,*[(x+math.cos(math.radians(a+i*36))*(r if i%2==0 else r*.45),y+math.sin(math.radians(a+i*36))*(r if i%2==0 else r*.45)) for i in range(10)])
    def shape(s,fn,col,x,y,size,rot=0,flip=False):
        im=Image.new('RGBA',(900,900),(0,0,0,0)); d=ImageDraw.Draw(im); k=900/37
        for q,c,t in fn():
            f={'b':col[0],'k':col[1],'w':['#ffffff'],'m':col[2]}[c]; q=[(a*k,b*k) for a,b in q]
            d.polygon(q,fill=f[min(t,len(f)-1)]); d.line(q+[q[0]],fill=INK,width=14)
        if flip: im=im.transpose(0)
        im=im.resize((size*3,size*3)).rotate(rot,expand=True); s.im.alpha_composite(im,(max(0,int(x*3-im.width/2)),max(0,int(y*3-im.height/2)))); s.d=ImageDraw.Draw(s.im)
CROW=(['#40305c','#5c4682','#7a5cb0','#8a6cc0'],['#1c142c'],['#c488ff'])
WOLF=(['#4a5870','#6e7f9a','#96a8c0','#c8d6e6'],['#1a2030','#242c40'],['#78a8f0'])
BOAR=(['#4a2c1a','#70452a','#94623c','#b88454'],['#24140c','#321c10'],['#94623c'])
def crows(c):
    for x0,y0,x1,y1,w in ((20,30,205,205,26),(120,10,250,120,16),(10,130,105,245,16)): c.p('#8f5ae0',(x0,y0),(x1+w/2,y1-w/2),(x1-w/2,y1+w/2))
    c.shape(sk.crow,CROW,232,92,105,45); c.shape(sk.crow,CROW,88,226,105,45); c.shape(sk.crow,CROW,178,176,200,45)
def stars(c):
    for x,y,r in((52,70,20),(118,34,16),(250,120,20),(40,170,15)):
        c.p('#8f5ae0',(x+46,y-46),(x+r*.5,y+r*.3),(x-r*.4,y-r*.5)); c.star('#ffd766',x,y,r,-100)
    c.p('#6a3cc0',(285,8),(205,205),(110,140)); c.p('#c9a0ff',(280,14),(180,185),(135,155)); c.star('#ffd766',146,182,66,-110); c.star('#fffbe0',146,182,30,-110)
    c.p('#fff0a8',(30,270),(80,235),(100,262),(146,238),(190,262),(222,235),(265,270),(150,290))
def rage(c):
    c.p('#ff7a28',(20,285),(10,150),(45,170),(50,70),(90,110),(120,15),(155,70),(195,10),(215,105),(255,65),(258,165),(292,140),(280,285))
    c.p('#70452a',(45,290),(60,190),(95,120),(205,120),(240,190),(255,290)); c.e('#70452a',92,102,24); c.e('#70452a',208,102,24); c.e('#94623c',150,160,72,66)
    c.p('#24140c',(110,165),(190,165),(196,235),(150,255),(104,235)); c.e('#24140c',150,160,20,13)
    c.p('#8c2c22',(122,190),(178,190),(174,232),(126,232))
    for x in(126,162): c.p('#f4e6c8',(x,188),(x+13,188),(x+6,210))
    for x in(132,158): c.p('#f4e6c8',(x,234),(x+11,234),(x+5,216))
    c.p('#ffffff',(98,140),(130,152),(104,156)); c.p('#ffffff',(202,140),(170,152),(196,156))
def rally(c):
    for a in range(-90,271,30): c.p('#f2b63a',*[(150+math.cos(math.radians(a+d))*r,165+math.sin(math.radians(a+d))*r) for d,r in((-9,85),(0,140),(9,85))])
    c.e('#ffd766',150,165,86)
    c.p('#6e4a2a',(40,262),(54,274),(116,96),(100,90)); c.p('#a8b8d0',(96,60),(128,82),(112,128),(78,112),(60,72))
    c.p('#6e4a2a',(260,262),(246,274),(186,96),(202,90)); c.p('#d4deec',(186,102),(208,96),(228,28),(176,60))
    c.p('#e4ecf8',(150,10),(168,40),(166,200),(134,200),(132,40)); c.p('#e8a838',(104,198),(196,198),(196,216),(104,216)); c.p('#6e4a2a',(141,216),(159,216),(159,268),(141,268)); c.e('#e8a838',150,274,13)
def prayer(c):
    c.arc('#ffd668',150,140,128,150,390,12); c.p('#ffb63c',(150,215),(92,150),(88,108),(118,88),(140,100),(150,40),(170,96),(192,92),(212,112),(206,152)); c.p('#fff0a0',(150,195),(116,150),(116,124),(134,116),(150,132),(166,116),(184,126),(182,152))
    for s in(1,-1):
        f=lambda x:150+s*(x-150); c.p('#eef0e4',(f(262),292),(f(292),220),(f(250),196),(f(204),252),(f(214),292)); c.p('#f0c8a0',(f(152),262),(f(200),206),(f(246),150),(f(262),160),(f(258),214),(f(210),268),(f(160),284))
def half(c):
    c.p('#6a2cb0',(150,285),(160,90),(172,20),(200,70),(232,12),(238,100),(284,70),(268,160),(296,190),(262,285))
    c.p('#c89c7c',(150,270),(96,220),(78,140),(98,72),(150,60)); c.p('#4c2070',(150,270),(204,220),(222,140),(202,72),(150,60))
    c.p('#5a3a24',(150,130),(118,112),(70,160),(68,86),(108,40),(150,38)); c.p('#24103a',(150,130),(184,112),(230,160),(232,86),(192,40),(150,38))
    c.p('#e8a8ff',(188,52),(222,58),(262,30),(262,-0),(244,18),(210,24)); c.p('#e8a8ff',(166,160),(208,146),(196,172)); c.arc(INK,116,150,18,20,160,5)
    c.p('#fff0a8',(146,30),(158,90),(144,130),(160,180),(146,225),(156,285),(136,225),(148,180),(132,130),(146,90))
    for q in(((20,60),(52,40),(56,78)),((14,150),(46,140),(36,184)),((24,236),(62,214),(62,252))): c.p('#fff0a8',*q)
def call(c):
    c.p('#6cc850',(70,235),(20,150),(60,40),(150,10),(262,40),(290,140),(250,215),(150,230)); c.p('#c8f8a8',(80,215),(52,150),(86,70),(150,42),(236,66),(256,140),(220,190),(150,200))
    c.shape(sk.wolf,WOLF,100,92,150); c.shape(sk.boar,BOAR,212,130,150)
    c.shape(sk.horn,(['#a08a68','#d8c49c','#efe2c0','#fff8e0'],['#5c3a20','#704a2a'],['#c8f8a8']),108,226,150)
def cell(f): c=Cell(); f(c); return c.im.resize((N,N),Image.LANCZOS)
if __name__=='__main__':
    o=Image.new('RGB',(1536,1024),(255,0,255))
    for i,a in enumerate((old('FoxTrick'),old('BoarCharge',True),old('HareDodge'),crows,stars,old('Howl'),rage,rally,prayer,half,call)):
        a=a if isinstance(a,Image.Image) else cell(a); o.paste(a,(i%4*384+192-a.width//2,int(i//4*341.3)+170-a.height//2),a)
    o.save(OUT+'skill_icons_d_guide.png')
    r=Image.new('RGB',(1536,1024),(34,38,44))
    for i,(n,b) in enumerate((('FoxTrick',0),('BoarCharge',1),('HareDodge',0),('Howl',0))):
        a=old(n,b,7); r.paste(a,(i%2*768+384-a.width//2,i//2*512+256-a.height//2),a)
    r.save(OUT+'skill_icons_d_ref.png')
