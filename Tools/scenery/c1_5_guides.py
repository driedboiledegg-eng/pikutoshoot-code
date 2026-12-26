# 1 章 5 面「村の畑」：荷車の立体（同じカメラ）。見本では仮の絵として、生成する時は下絵として使う
#   使い方：python3 c1_5_guides.py → ArtSource/raw/ch1/pose/cart_guide.png
import math,numpy as np
from PIL import Image
from c_ground import R
import c_view as c
from c_view import V,ROCK,WOOD,DARK
ROPE=np.array([186,164,118.]);LOG=WOOD*.86;STRAW=np.array([206,168,92.])
def cart(k=8,bare=False):                                                       # 麦の束を積みかけた荷車。揺れで片方の車輪が外れ、手前へ傾いている
    v=V(150,120,k,74,82);q=np.random.RandomState(3);T=lambda x,y,z:(x,y,z+x*.13+2)      # 左が下がる
    def wheel(x,y,z,r,flat=False):
        P=[(x,y+math.cos(a)*r,z+math.sin(a)*r) if not flat else (x+math.cos(a)*r,y+math.sin(a)*r,z) for a in np.linspace(0,2*math.pi,17)]
        for a,b in zip(P,P[1:]):v.rod(a,b,1.9,col=LOG*.95)
        for i in range(0,16,2):v.rod((x,y,z),P[i],1.1,col=LOG*1.08)
        v.egg((x,y,z),(2.8,3.,3.),DARK,1,1)
    wheel(33,2,17,16);wheel(-52,-26,2.5,15,True)
    for i in range(7):y=-15+i*5.2;v.quad(T(-34,y,15),T(34,y,15),T(34,y+4.7,15),T(-34,y+4.7,15),WOOD*(.80+.2*q.rand()),(0,0,1))
    for y in(-16,21):
        v.rod(T(-36,y,14),T(36,y,14),2.2,col=LOG)
        for x in(-32,-11,11,32):v.rod(T(x,y,14),T(x,y,29),1.7,col=LOG*.95)
        v.rod(T(-35,y,28),T(35,y,28),1.7,col=LOG*1.05)
    for y in(-9,14):v.rod(T(-34,y,14),(-70,y*.8,2),2.3,2.,LOG)
    v.rod((-66,-8,4),(-66,12,4),1.8,col=LOG)
    for i,(x,y,z) in enumerate(() if bare else ((18,-7,20),(18,5,20),(18,16,20),(-4,-6,20),(-4,8,20),(8,-1,30),(10,11,30))):
        a,b=T(x-17,y,z),T(x+17,y+(q.rand()-.5)*5,z+1);v.rod(a,b,6.4,4.6,STRAW*(.9+.16*q.rand()));m=[(p+r)/2 for p,r in zip(a,b)];v.rod((m[0]-1.4,m[1],m[2]),(m[0]+1.4,m[1],m[2]),6.3,6.1,ROPE*.72)
    for x,y,r in((-30,-6,6),(-27,10,5),(38,-14,4)):v.egg((x,y,1),(r,r*.9,r*.7),ROCK,1,int(r))
    return v
if __name__=='__main__':
    O=R+'ArtSource/raw/ch1/pose/';p=c.pil(cart().out());p=p.crop(p.getbbox());z=min(1336/p.width,864/p.height);p=p.resize((round(p.width*z),round(p.height*z)),Image.LANCZOS);a=np.array(p);a[...,3]=np.where(a[...,3]>128,255,0);p=Image.fromarray(a);o=Image.new('RGB',(1536,1024),(255,0,255));o.paste(p,((1536-p.width)//2,(1024-p.height)//2),p);o.save(O+'cart_guide.png')
