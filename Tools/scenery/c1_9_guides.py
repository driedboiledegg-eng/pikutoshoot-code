# 1 章 9 面「森へ続く道」：荷車・村の裏の門と、道ばたの物 6 種の立体の下絵（同じカメラ）
#   使い方：python3 c1_9_guides.py → ArtSource/raw/ch1/pose/road_{big,props}_guide.png
import math,numpy as np
import c1_7_guides as G
from c1_7_guides import V,STONE,WOOD,DARK,LOG,PLANK,ROPE,LAMP,LINEN,OCHRE,INDIGO,ROCK,lantern
def tb(v,T,x0,x1,y0,y1,z0,z1,col):                                           # 傾いた箱
    P=[np.array(T(x,y,z),float) for x in(x0,x1) for y in(y0,y1) for z in(z0,z1)];m=sum(P)/8
    for f in((0,1,3,2),(4,5,7,6),(0,1,5,4),(2,3,7,6),(0,2,6,4),(1,3,7,5)):
        q=[P[i] for i in f];n=np.cross(q[1]-q[0],q[2]-q[0]);n=n/(np.linalg.norm(n)+1e-9);n=n if np.dot(n,sum(q)/4-m)>0 else -n;v.quad(*[tuple(a) for a in q],col,tuple(n))
def wheel(v,P0,U,W_,r,seed=0):                                               # P0＝中心、U・W_＝輪の面の 2 方向
    t=np.linspace(0,2*math.pi,21);P=lambda a,k=1.:tuple(np.array(P0)+(np.array(U)*math.cos(a)+np.array(W_)*math.sin(a))*r*k)
    for i in range(20):v.rod(P(t[i]),P(t[i+1]),2.1,col=PLANK*.8,cap=False)
    for i in range(8):v.rod(tuple(P0),P(i*math.pi/4+.2),1.2,col=LOG,cap=False)
    v.egg(tuple(P0),(3,3,3),LOG*1.1,None,seed)
def cart(k):                                                                 # 積んだまま置いていかれた荷車。手前の車輪が外れて傾く
    v=V(260,220,k,122,140,46);a=math.radians(11);T=lambda x,y,z:(x,y*math.cos(a)+z*math.sin(a)*.0-z*math.sin(a)*-.0,z+(y+22)*math.sin(a)+4)
    tb(v,T,-40,40,-20,20,10,13,PLANK)
    for i in range(3):
        z=13+i*5.2
        for y in(-20,20):tb(v,T,-41,41,y-1.2,y+1.2,z+.3,z+4.8,PLANK*(.78+.1*i))
        for x in(-41,41):tb(v,T,x-1.2,x+1.2,-20,20,z+.3,z+4.8,PLANK*(.74+.1*i))
    for x in(-40,-13,13,40):
        for y in(-22,22):v.rod(T(x,y,9),T(x,y,31),1.6,col=LOG)
    wheel(v,T(0,27,12),(1,0,0),(0,.1,1),17,1);v.rod(T(0,-24,11),T(0,27,11),2,col=LOG)
    wheel(v,(-4,-42,3),(1,0,0),(0,1,.12),17,2)                               # 外れて倒れた車輪
    for y in(-13,13):v.rod(T(40,y,12),(84,y,3),2,col=LOG)
    v.rod((78,-15,4),(78,15,4),1.7,col=LOG)
    for x,y,z,r,c in((-26,-6,24,(12,11,10),LINEN*.92),(-7,6,25,(11,11,10),INDIGO),(-24,11,23,(9,8,9),OCHRE*.9)):p=T(x,y,z);v.egg(p,r,c,None,int(x)%7);v.egg((p[0],p[1],p[2]+r[2]),(3,3,3),c*.9,None,1)
    p=T(15,-8,14);v.rod(p,(p[0],p[1],p[2]+13),7,9,ROPE*.9);v.rod((p[0],p[1],p[2]+12.6),(p[0],p[1],p[2]+13.2),7.6,7.6,DARK)          # かご
    v.rod(T(6,12,37),T(38,12,31),5.4,5.4,LINEN*.8);[v.rod(T(6+f,12,37-f*.19),T(9+f,12,36.6-f*.19),5.9,5.9,ROPE) for f in(6,22)]           # 巻いた毛布
    q=T(30,-6,14)                                                            # 子どもの小さな椅子（横倒し）
    for dy in(-5,5):v.rod((q[0]-8,q[1]+dy,q[2]+4),(q[0]+9,q[1]+dy,q[2]+13),1.2,col=LOG*1.15)
    for f in(.1,.5,.9):v.rod((q[0]-8+17*f,q[1]-5,q[2]+4+9*f),(q[0]-8+17*f,q[1]+5,q[2]+4+9*f),1.1,col=LOG*1.15)
    for s in(0,1):v.rod(T(-34+s*18,-21,28),T(-34+s*18,21,32),.9,col=ROPE)
    return v
def gate(k):                                                                 # 村の裏の門。戸は外へ開いたまま。両側に短い柵
    v=V(300,200,k,150,140,9);w=50
    for s in(-1,1):
        v.rod((s*w,0,0),(s*w,0,66),5,4.4,LOG*.96);v.rod((s*(w+20),12,0),(s*w,1,44),2.8,2.4,LOG);[v.rod((s*w,0,z),(s*w,0,z+4),5.5,5.5,ROPE,False) for z in(52,)]
        for i in range(4):
            x=s*(w+13+i*12);h=30+(i*7%5);v.rod((x,0,0),(x,0,h),2.8,2.2,LOG*(.86+.06*(i%3)))
        for z in(11,23):v.rod((s*w,-1,z),(s*(w+54),-1,z+1.5),1.9,col=LOG)
        a=math.radians(62);cx,cy=math.cos(a),-math.sin(a)                    # 手前へ開いた戸
        for i in range(5):
            u0,u1=4+i*8,11.2+i*8;p=lambda u,z:(s*(w-u*cx),u*cy,z);v.quad(p(u0,5),p(u1,5),p(u1,36+(i%2)*2),p(u0,36+(i%2)*2),PLANK*(.76+.08*(i%3)),(-s*.8,-.5,0))
        for z in(12,29):v.rod((s*(w-4*cx),4*cy-1,z),(s*(w-43*cx),43*cy-1,z),1.7,col=LOG)
    v.rod((-w-12,0,62),(w+12,0,62),4,col=LOG);v.rod((14,-1,62),(14,-1,52),.7,col=DARK);lantern(v,14,-1,39,False);return v             # 灯りは消えている
def sign(k):                                                                 # 文字の無い道しるべ。森を指す板だけが、新しい縄で縛り直してある
    v=V(100,110,k,48,88,-14);v.rod((0,0,0),(2,0,64),3.4,2.8,LOG)
    for z,s,l,c in((50,1,34,1.),(35,-1,28,.82)):
        x0,x1=-s*9,s*l;v.quad((x0,-4,z-5),(x1,-4,z-4),(x1+s*7,-4,z),(x1,-4,z+5),PLANK*c,(0,-1,0));v.quad((x0,-4,z-5),(x1,-4,z+5),(x0,-4,z+4),(x0,-4,z-5),PLANK*c,(0,-1,0))
    v.rod((1,0,46),(1,0,53),4.2,4.2,ROPE,False)
    for i in range(6):a=i*1.05;v.egg((math.cos(a)*8,math.sin(a)*7,2),(5,4.4,3.6),STONE*(.82+.05*i),1,i)
    return v
def bridge(k):                                                               # 割れ目に渡した 3 枚の板（道の上へ向けて架ける）
    v=V(110,120,k,55,74,4)
    for i,(x,l,c) in enumerate(((-15,37,.9),(0,41,1.05),(15,36,.82))):v.box(x-6.6,x+6.6,-l,l,3,5.8,PLANK*c)
    for y in(-25,25):v.rod((-23,y,6.6),(23,y,6.6),1.9,col=LOG);[v.rod((x,y-2,7),(x,y+2,7),2.5,col=ROPE) for x in(-15,0,15)]
    return v
def bundle(k):                                                               # ほどけた包み：パンと水の袋
    v=V(90,70,k,44,44,10);n=14
    for i in range(n):
        a,b=2*math.pi*i/n,2*math.pi*(i+1)/n;r=lambda t:22+5*math.sin(t*4+.6);v.quad((0,0,1.6),(math.cos(a)*r(a),math.sin(a)*r(a)*.8,.8),(math.cos(b)*r(b),math.sin(b)*r(b)*.8,.8),(0,0,1.6),INDIGO*(1+.12*math.sin(a*4)),(0,0,1))
    for x,y,r in((-7,2,(7,4.6,4)),(5,6,(6,4.4,3.8))):v.egg((x,y,4),r,np.array([176,132,78.]),1,int(r[0]))
    v.egg((9,-6,5),(5,4.4,5),np.array([120,92,62.]),None,2);v.rod((9,-6,9),(11,-7,13),1.4,1,LOG);v.egg((-26,-12,2.6),(3.4,3,3),np.array([176,132,78.]),1,3);return v
def toys(k):                                                                 # 石に寄りかかった布の人形と、置いていった小さな木剣
    v=V(100,80,k,50,54,-10);v.egg((6,8,9),(17,11,12),STONE,1,2);C=LINEN*.96
    v.egg((2,-5,9),(5.6,4.2,7),OCHRE*.86,None,1);v.egg((2.6,-5,20),(5.4,5,5.4),C,None,2)
    for s in(-1,1):v.rod((2+s*4,-6,12),(2+s*10,-9,5),1.9,1.6,C);v.rod((2+s*2.6,-8,4),(2+s*5,-17,2),2.2,1.9,C)
    for i in range(7):v.rod((2.6,-4,24),(2.6+math.cos(i*.52)*6.4,-5+math.sin(i*.9)*2,21-abs(i-3)*.8),1.1,.8,LOG)
    v.rod((-38,-9,2.4),(-29,-11,2.4),1.9,col=ROPE*.8);v.rod((-28,-17,2.6),(-27,-5,2.6),1.8,col=WOOD*.85);v.quad((-27,-14,2.8),(-3,-21,2.8),(-3,-16,2.8),(-27,-8.5,2.8),WOOD*1.2,(0,0,1));v.quad((-3,-21,2.8),(3,-20.5,2.8),(-3,-16,2.8),(-3,-21,2.8),WOOD*1.2,(0,0,1));return v
def cairn(k):                                                                # 道の無事を願って積んだ小石の山が 3 つ
    v=V(90,70,k,44,48,0)
    for x,y,n,r0 in((-14,4,5,8.4),(8,8,4,6.6),(14,-9,3,5.2)):
        z=0
        for i in range(n):r=r0*(1-.16*i);v.egg((x+math.sin(i*2.2)*1.1,y,z+r*.42),(r,r*.86,r*.5),STONE*(.84+.07*((i*3)%5)),1,i+int(r0));z+=r*.74
    return v
def post(k):                                                                 # 見回りの道の、最後の灯りの柱。灯りはまだ 1 つともっている
    v=V(70,120,k,32,96,-16);v.rod((0,0,0),(0,0,72),3.4,2.8,LOG);v.rod((-3,-1,64),(20,-3,66),2,1.7,LOG);v.rod((0,-1,52),(13,-2,65),1.5,col=LOG);v.rod((17,-3,65),(17,-3,56),.6,col=DARK);lantern(v,17,-3,43);v.rod((0,0,36),(0,0,42),4.2,4.2,ROPE,False)
    for i in range(7):a=i*.9;v.egg((math.cos(a)*7,math.sin(a)*6,2),(4.6,4,3.4),STONE*(.84+.04*i),1,i)
    return v
JOBS=dict(road_big=(lambda:[cart(4),gate(4)],2,1,1536,1024,.92),road_props=(lambda:[sign(6),bridge(6),bundle(6),toys(6),cairn(6),post(6)],3,2,1536,1024,.72))
def job(n):f,c_,r,w,h,z=JOBS[n];G.sheet(f(),c_,r,w,h,z,n)
if __name__=='__main__':
    from multiprocessing import Pool
    with Pool(2) as p:p.map(job,JOBS)
