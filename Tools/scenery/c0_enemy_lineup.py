# 0 章（海の底）と 1 章（陸）の飾りの違い・1 体ずつの小さな差を並べた GIF。使い方：python3 c0_enemy_lineup.py <bin のあるフォルダー>
import sys,numpy as np
from PIL import Image,ImageDraw,ImageFont
D=sys.argv[1];O=__file__.rsplit('/Tools/',1)[0] if '/Tools/' in __file__ else '../..';O+='/ArtSource/work/c0_1/'
CW,CH=150,172;N=96;W,H=CW*8+20,CH*2;font=ImageFont.truetype('/System/Library/Fonts/ヒラギノ角ゴシック W6.ttc',15)
base=Image.new('RGB',(W,H));d=ImageDraw.Draw(base);r=np.random.RandomState(3)
for L,(c,n) in enumerate((((72,86,108),'0 章'),((92,106,78),'1 章'))):
    d.rectangle((0,L*CH,W,L*CH+CH),fill=c)
    for _ in range(260):x,y=r.randint(0,W//2)*2,L*CH+r.randint(0,CH//2)*2;k=r.randint(-7,8);d.rectangle((x,y,x+r.randint(3,14),y+1),fill=tuple(v+k for v in c))
    d.text((8,L*CH+6),n,font=font,fill=(235,235,235))
A=[[np.fromfile(f'{D}/{L}_{c}.bin','uint8').reshape(N,190,170,4)[:,::-1] for c in range(8)] for L in range(2)]
fr=[]
for n in range(N):
    im=base.copy();d=ImageDraw.Draw(im)
    for L in range(2):
        for c in range(8):
            x=10+c*CW;fy=L*CH+134;w=(32,32,30,30,30,42,42,42)[c];d.ellipse((x+88-w*.95,fy-9,x+88+w*.95,fy+11),fill=tuple(int(v*.6) for v in ((72,86,108),(92,106,78))[L])) 
            a=Image.fromarray(A[L][c][n]).crop((29,52,125,190)).resize((144,207),0);im.paste(a,(x,fy-147),a)
    fr.append(im)
p=np.concatenate([np.array(fr[k]).reshape(-1,3) for k in(10,50,75)]).astype(int);warm=p[p[:,0]-p[:,2]>60]
def tb(q,n):q=q[:len(q)//256*256].reshape(-1,256,3).astype('uint8');return Image.fromarray(q).quantize(n,dither=0).getpalette()[:n*3]
pal=Image.new('P',(1,1));pal.putpalette((tb(p,160)+tb(warm,95)+[0]*768)[:768])
q=[f.quantize(palette=pal,dither=0) for f in fr];q[0].save(O+'lineup.gif',save_all=True,append_images=q[1:],duration=67,loop=0);q[45].convert('RGB').save(O+'lineup.png')
