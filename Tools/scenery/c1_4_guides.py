# 1 章 4 面「村の大門」：生成に渡す下絵（同じカメラの立体）。大門と、知らせの鐘
#   使い方：python3 c1_4_guides.py → ArtSource/raw/ch1/pose/gate_guide.png・bell_guide.png
#   届いた絵は ArtSource/raw/ch1/village_gate.png・village_bell.png。この立体の大きさと足元に合わせて背景に置く（c1_4_strip.py の art）
import math,numpy as np
from PIL import Image
from c_ground import R
import c_view as c
from c_view import V,ROCK,CLOTH,WOOD,DARK
ROPE=np.array([186,164,118.]);BRONZE=np.array([128,116,78.]);LOG=WOOD*.86
def lash(v,x,y,z,r):                                                # 縄の巻き
    for i in range(4):v.rod((x,y,z+i*2.1),(x,y,z+i*2.1+1.7),r+1.2,col=ROPE*(1-.08*(i%2)),cap=False)
def gate(k=8):
    v=V(212,172,k,106,136);q=np.random.RandomState(4);P=64
    for s in(-1,1):                                                 # 門の柱（地震で右へ少し傾く）と、つっかえ棒
        v.rod((s*P,0,-2),(s*P+4,0,93),7.6,6.6,LOG);v.rod((s*(P+1),20,-2),(s*(P+1)+3,20,84),5,4.4,LOG*.9)
        v.rod((s*92,-34,0),(s*P+3,-4,70),3.6,3.2,LOG*1.05);v.rod((s*80,-40,0),(s*P+2,-6,46),3,2.8,LOG)
        lash(v,s*P+3,0,66,6.9);lash(v,s*P+2,0,40,7.1);lash(v,s*P+3.4,0,80,6.8)
        v.rod((s*P-10,-7.5,28),(s*P+12,-7.5,30),2.4,col=LOG*1.1);[v.egg((s*P+a,b,1),(r,r*.9,r*.7),ROCK,1,i) for i,(a,b,r) in enumerate(((-9,-9,6),(8,-10,7),(12,3,6)))]
        for i in range(9):                                          # 開いた扉：柱から奥へ、丸太を並べた板
            f=i/8;x=s*(P-9-f*17);y=6+f*50;v.rod((x,y,2),(x,y,66+(q.rand()-.5)*5),3.4,3.2,LOG*(.88+.16*q.rand()))
        for z in(18,50):v.rod((s*(P-6.5),4,z),(s*(P-28.5),57,z),2,col=DARK)
    v.rod((-84,-1,88),(88,-1,84),6,5.6,LOG*1.02);v.rod((-78,17,82),(82,17,78),4.4,col=LOG*.9)   # 横木。右が下がっている
    A=lambda x,y,z:(x,y,z-x*.024)
    for i in range(15):                                             # 板ぶきの小さな屋根（上の面が見える）
        x0,x1=-88+i*11.8,-88+i*11.8+11.7;j=(q.rand()-.5)*2.4;w=WOOD*(.80+.2*q.rand())
        if i==10:continue                                           # 1 枚抜け落ちている
        v.quad(A(x0,-15+j,97),A(x1,-15+j,97),A(x1,9,110),A(x0,9,110),w,(0,-.5,1));v.quad(A(x0,-15+j,95),A(x1,-15+j,95),A(x1,-15+j,97),A(x0,-15+j,97),w*.7,(0,-1,0));v.quad(A(x0,9,110),A(x1,9,110),A(x1,28,98),A(x0,28,98),w*.9,(0,.5,1))
    v.rod(A(-90,9,111),A(90,9,111),2.4,col=DARK)
    return v
def bell(k=8):
    v=V(72,84,k,36,68)
    for s in(-1,1):v.rod((s*20,0,-2),(s*16,0,62),3.4,3,LOG);v.rod((s*20,12,0),(s*17,1,44),2.4,2.2,LOG*.9);lash(v,s*16.4,0,52,3.1);v.egg((s*21,-4,1),(5,4.5,3.5),ROCK,1,s+2)
    v.rod((-24,0,58),(24,0,56),3.2,col=LOG*1.05)
    for i in range(6):x=-24+i*8.2;v.quad((x,-9,63),(x+7.6,-9,63),(x+7.6,2,70),(x,2,70),WOOD*(.84+.06*(i%3)),(0,-.5,1));v.quad((x,2,70),(x+7.6,2,70),(x+7.6,12,63),(x,12,63),WOOD*.8,(0,.5,1))
    v.rod((0,0,57),(0,0,48),1.2,col=ROPE)
    for a,b,r0,r1 in((24,28,10.5,10),(28,42,9.6,8),(42,47,8,4)):v.rod((0,0,a),(0,0,b),r0,r1,BRONZE)
    v.rod((0,0,24),(0,0,24.6),8.6,8.6,BRONZE*.3);v.rod((0,0,30),(0,0,19),.9,col=ROPE);v.rod((0,0,20),(0,0,14),1.5,col=ROPE)
    v.rod((13,-15,1),(21,-4,34),1.8,1.8,WOOD);return v
if __name__=='__main__':
    O=R+'ArtSource/raw/ch1/pose/'
    for n,f,w,h in(('gate',gate,1536,1024),('bell',bell,1024,1024)):
        p=c.pil(f().out());p=p.crop(p.getbbox());z=min((w-200)/p.width,(h-160)/p.height);p=p.resize((round(p.width*z),round(p.height*z)),Image.LANCZOS);a=np.array(p);a[...,3]=np.where(a[...,3]>128,255,0);p=Image.fromarray(a);o=Image.new('RGB',(w,h),(255,0,255));o.paste(p,((w-p.width)//2,(h-p.height)//2),p);o.save(O+n+'_guide.png')
