# 1 章 1 面「砂浜」の見せ場：引き上げた漁の舟・網を干した竿・伏せた小舟・浮き玉と籠の立体の下絵（同じカメラ）
#   砂・影・足跡・すその埋まりはコード（c1_1_strip.py）
#   使い方：python3 c1_1_guides.py → ArtSource/raw/ch1/pose/shore_guide.png
import math,numpy as np
import c1_7_guides as G
from c1_7_guides import V,WOOD,DARK,LINEN,ROPE
from c1_10_guides import bend
HULL=np.array([128,104,78.]);NET=np.array([120,118,96.]);GLASS=np.array([112,150,142.])
def hull(v,cx,cy,L,Wd,Hh,yaw,roll,flip=0,n=16):                              # 舟：外板を 7 段の帯で。返り値＝舟の中の点を作る関数
    c,s=math.cos(yaw),math.sin(yaw);cr,sr=math.cos(roll),math.sin(roll)
    def T(a,b,h):
        if flip:h=Hh*1.15-h
        b,h=b*cr-h*sr,b*sr+h*cr;return (cx+a*c-b*s,cy+a*s+b*c,h+abs(sr)*Wd*.6)
    w=lambda t:Wd*max(0,1-abs(t)**2.6)**.8;z=lambda t:Hh*(1+.55*t*t)
    for j in range(8):
        f=j/7;P=lambda t,sd:T(t*L,sd*w(t)*math.sin(f*1.45)**.8,z(t)*(f**1.7)+(.34*Hh*t*t*(1-f)))
        for sd in(1,-1):
            q=[P(-1+2*i/n,sd) for i in range(n+1)]
            for i in range(n):v.rod(q[i],q[i+1],2.9 if j<7 else 2.5,col=HULL*((.70+.05*(j%3)) if j<7 else 1.12),m=False) if 0 else v.rod(q[i],q[i+1],2.9 if j<7 else 2.5,2.9 if j<7 else 2.5,HULL*((.72+.07*(j%3)) if j<7 else 1.14),False)
    return T
def boat(k):
    v=V(180,150,k,88,118,0);yaw=math.radians(24)
    for i in range(3):a=-38+i*36;v.rod((a*math.cos(yaw)+14,a*math.sin(yaw)-26,3),(a*math.cos(yaw)-16,a*math.sin(yaw)+26,3),3.6,3.6,WOOD*.8)      # 舟を引き上げた丸太のころ
    T=hull(v,0,0,62,22,18,yaw,.16)
    for a in(-36,-4,30):v.quad(T(a-4,-19,14),T(a+4,-19,14),T(a+4,19,14),T(a-4,19,14),WOOD*1.05,(0,-.2,1))
    v.rod(T(8,0,3),T(6,4,82),2.6,1.8,WOOD);v.rod(T(-20,2,70),T(34,2,58),1.6,1.4,WOOD*.95)                                                         # 帆柱と、巻いた帆
    for i in range(9):v.egg(T(-17+i*6,1,66.5-i*1.25),(4.6,4,4),LINEN*(.88+.07*(i%2)),1,i)
    for i in range(6):v.rod(T(-15+i*9.5,1,72-i*2),T(-15+i*9.5,1,59-i*2),.9,.9,ROPE)
    v.rod(T(-50,8,19),T(20,14,18),1.6,1.6,WOOD*1.1);v.rod(T(57,0,26),(72,14,2),1.1,1.1,ROPE);return v
def rack(k):                                                                 # 竿に掛けて干した網。すそが砂に垂れる
    v=V(150,110,k,75,88,0);X=(-52,0,50)
    for i,x in enumerate(X):
        for s_ in(-1,1):v.rod((x+s_*3,s_*13,-2),(x-s_*1.5,-s_*2,50+i%2*3),2.4,1.9,WOOD*(.92+.06*i))
        v.rod((x-3,0,43+i%2*2),(x+3,0,47),3.4,3.4,ROPE)
    v.rod((-66,0,46),(66,2,49),2.4,2.,WOOD*1.06);g=np.random.RandomState(4);n=22
    top=lambda i:(-58+i*5.0,-1,47+math.sin(i)*.6);low=lambda i:(-60+i*5.2+math.sin(i*1.3)*2,-9-3*math.sin(i*.8),10+7*math.sin(i*.55+.6)-(8 if 12<i<17 else 0))
    for i in range(n):v.quad(top(i),top(i+1),low(i+1),low(i),NET*(.74+.11*(i%2)),(0,-1,.3))
    for i in range(0,n+1,2):x,y,z=low(i);v.egg((x,y-1.5,z),(2.6,2.6,2.6),WOOD*1.25,None,i)
    for i in range(5):v.egg((30+i*5,-16-i%2*3,2),(6,5,3),NET*(.8+.06*(i%3)),1,i)
    return v
def cobble(k):                                                               # 伏せた小舟。櫂が立てかけてある
    v=V(130,90,k,65,66,0);T=hull(v,0,0,46,17,15,math.radians(-14),0.,1);v.rod(T(-42,0,1),T(42,0,1),1.8,1.8,HULL*1.16)
    v.rod((-34,-24,0),(14,-4,22),1.5,1.4,WOOD*1.15);v.egg((-38,-26,2),(7,3.4,1.8),WOOD*1.15,None,1);v.rod((48,-8,0),(52,6,3),3,3,WOOD*.8);return v
def gear(k):                                                                 # 浮き玉（ガラス）・縄の束・編み籠。海藻が掛かる
    v=V(100,70,k,50,50,0)
    for i in range(5):v.rod((-36+0*i,2,3+i*4),(-14,2,3+i*4),0.1,.1,ROPE)
    for i in range(6):
        r=10+i*.7
        for j in range(12):a=j*.5236;b=a+.5236;v.rod((-22+math.cos(a)*r,2+math.sin(a)*r,2+i*3),(-22+math.cos(b)*r,2+math.sin(b)*r,2+i*3),1.8,1.8,ROPE*(.80+.12*((i+j)%2)),False)
    v.egg((-22,2,17),(11,11,2.5),DARK*.7,None,1)
    for i,(x,y,r) in enumerate(((8,-2,8),(22,4,7),(18,-11,6),(35,-4,8),(4,-14,5))):
        v.egg((x,y,r),(r,r,r),GLASS*(.88+.06*(i%3)),None,i);v.rod((x-r*.9,y-r*.5,r),(x+r*.9,y-r*.5,r*1.1),.7,.7,ROPE);v.rod((x,y-r*.9,r*.3),(x,y-r*.3,r*1.95),.7,.7,ROPE)
    for i in range(4):v.egg((-28+i*5,-9-i%2,18-i*3.5),(5,2.4,3),np.array([92,100,58.]),1,i)
    return v
def job(_):G.sheet([boat(6),rack(6),cobble(6),gear(6)],2,2,1536,1024,.84,'shore')
if __name__=='__main__':job(0)
