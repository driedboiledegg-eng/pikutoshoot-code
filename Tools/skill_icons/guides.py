# スキルの絵を生成する時に渡す下絵（4×3。11 個＋何も描いていない台）と、質感の見本を作る
#   python3 Tools/skill_icons/guides.py <ゲームの画面写真（1080×2340）> <ArtSource/work/c1_12/animals_wild.png>
import os, sys, numpy as np
from PIL import Image, ImageDraw
H=os.path.dirname(os.path.abspath(__file__)); R=os.path.dirname(os.path.dirname(H)); sys.path.insert(0,H)
import shapes as sk
OUT=R+'/ArtSource/raw/ch1/pose/'; D=300; Z=3
def disc(fn,s):
    im=Image.new('RGB',(D*Z,D*Z),(0x4a,0x2f,0x1c) if s=='a' else (0x1b,0x35,0x36)); d=ImageDraw.Draw(im); k=D*Z/37
    if s=='a':
        for y in (12.5,25): d.line((0,y*k,D*Z,y*k),fill=(0x2c,0x1b,0x10),width=int(.5*k))
    else: d.ellipse((4*k,3*k,32*k,31*k),fill=(0xb7,0xcd,0xb6))
    C={'a':{'b':['8a6038','a87a4a','c99a62','dfb985'],'k':['1d120a','2a1a10'],'w':['fff6dd'],'m':['c4eefc','6fb8dc','8fd0ee']},
       'b':{'b':['0c1013','1a2329','2b373e','40525a'],'k':['050608','0b0e11'],'w':['f6fcf6'],'m':['c9f1ff','62b4dc','8ad2f0']}}[s]
    if fn:
        q=sk.SC.get(fn.__name__,.9)*.96
        for p,c,t in fn():
            pts=[((18.5+(x-18.5)*q)*k,(18.5+(y-18.5)*q)*k) for x,y in p]; col=C[c]; col='#'+col[min(t,len(col)-1)]
            d.polygon(pts,fill=col); d.line(pts+[pts[0]],fill='#120b07' if s=='a' else '#050608',width=int(.35*k))
    m=Image.new('L',(D*Z,D*Z),0); ImageDraw.Draw(m).ellipse((0,0,D*Z-1,D*Z-1),fill=255)
    return im.resize((D,D),Image.LANCZOS),m.resize((D,D),Image.LANCZOS)
for s in 'ab':
    o=Image.new('RGB',(1536,1024),(255,0,255))
    for i in range(12):
        im,m=disc(sk.ALL[i][1] if i<11 else None,s); o.paste(im,(i%4*384+42,int(i//4*341.3)+20),m)
    o.save(OUT+f'skill_icons_{s}_guide.png')
hud,ani=[Image.open(p).convert('RGB') for p in sys.argv[1:3]]
r=Image.new('RGB',(1536,1024),(40,44,40))
h=hud.crop((20,2060,480,2320)); r.paste(h.resize((740,418),0),(20,20)); r.paste(ani.crop((60,560,1130,800)).resize((740,166),0),(776,20)); r.paste(ani.crop((1320,560,1940,800)).resize((740,286),0),(776,200))
w=Image.open(R+'/ArtSource/raw/weapons/v2/ch1_old_wooden_sword.png').convert('RGB'); w=w.crop((w.width//3,0,w.width*2//3,w.height)); w.thumbnail((560,560)); r.paste(w,(20,450))
r.save(OUT+'skill_icons_ref.png')
