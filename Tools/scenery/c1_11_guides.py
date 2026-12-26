# 1 章 11 面「森の奥深く」：きのこの生えた巨大な倒木・爪で裂かれた大きな折れ木と、森の奥の物 6 種の立体の下絵（同じカメラ）
#   使い方：python3 c1_11_guides.py → ArtSource/raw/ch1/pose/wild_{big,props}_guide.png
import math,numpy as np
import c1_7_guides as G
from c1_7_guides import V,STONE,WOOD,DARK,LINEN
from c1_10_guides import bend,BONE,BARK,MOSS
CAP=np.array([98,120,132.]);STEM=np.array([176,166,140.]);FERN=np.array([84,108,60.])
def cap(v,x,y,z,r,h,lean=0,seed=0):                                          # かさの大きいきのこ
    t=(x+lean,y-1,z+h);bend(v,[(x,y,z-1),(x+lean*.3,y,z+h*.5),t],r*.30,r*.20,STEM,6,seed);v.egg((t[0],t[1],t[2]+r*.12),(r,r*.96,r*.46),CAP*(.92+.05*(seed%4)),1,seed);v.egg((t[0]-r*.2,t[1]-r*.1,t[2]+r*.42),(r*.5,r*.5,r*.24),CAP*1.12,None,seed)
def log(k):                                                                  # 中がうろになった、巨大な倒木。棚のようなきのこと、背の高いきのこ
    v=V(300,180,k,150,104,14)
    bend(v,[(-112,4,19),(-60,2,22),(0,0,22),(60,0,20),(112,2,17)],24,18,BARK,26,1);v.rod((-113,4,19),(-116,4,19),23,21,WOOD*.8);v.rod((-116,4,19),(-116.6,4,19),16,16,DARK*.55)
    for P,a,b in(([(104,2,18),(126,12,30),(140,16,44)],9,3),([(106,0,16),(130,-6,18),(146,-14,28)],8,3),([(104,0,12),(124,-14,6),(136,-28,-2)],8,3),([(106,6,20),(122,22,18),(130,34,8)],7,3)):bend(v,P,a,b,BARK*.94,12,a)
    bend(v,[(-30,0,40),(-38,2,58),(-34,4,72)],6,3.4,BARK*.95,8,3)
    for i,(x,z,r) in enumerate(((-86,24,10),(-70,14,8),(-14,20,11),(2,30,8),(10,12,9),(60,18,10),(76,26,7))):v.egg((x,-19+abs(z-20)*.25,z),(r,8,3.2),CAP*(.9+.06*(i%3)),1,i)
    for i,(x,y,r,h) in enumerate(((30,2,13,20),(46,4,9,14),(18,5,7,11),(-92,4,8,12))):cap(v,x,y,40,r,h,3-i*2,i)
    for i,(x,r) in enumerate(((-60,16),(-8,13),(84,14))):v.egg((x,2,42-abs(x)*.03),(r,10,4),MOSS,1,i)
    return v
def snag(k):                                                                 # 爪で裂かれた、大きな折れ木
    v=V(180,230,k,90,190,-8);bend(v,[(0,0,0),(1,0,50),(-1,0,100),(2,0,136)],31,23,BARK,24,2)
    for i in range(9):a=i*.698;x,y=math.cos(a)*17,math.sin(a)*15;v.rod((x+1,y*.8,130),(x*.9+2,y*.7,146+(i*7%5)*7),7,.8,BARK*(.9+.05*(i%3)))          # 裂けた先
    for i in range(8):a=i*.785+.2;bend(v,[(math.cos(a)*22,math.sin(a)*20,20),(math.cos(a)*40,math.sin(a)*34,7),(math.cos(a)*(58+i%3*9),math.sin(a)*(48+i%2*9),-3)],11,3.4,BARK*.95,10,i)
    f=lambda x,z:(x,-math.sqrt(max(4,(34-z*.055)**2-x*x))-2,z)                # 幹の手前の面
    for i in range(4):
        x=-17+i*9
        for j in range(12):a,b=j/12,(j+1)/12;q=lambda t:f(x+t*13,112-t*72-i*3);w=3.4*math.sin(math.pi*min(.98,a+.06))+.6;v.rod(q(a),q(b),w,w,WOOD*1.28 if w>1.6 else WOOD,False)
    for x,z,r in((-20,118,9),(18,30,11),(-24,22,10)):p=f(x,z);v.egg((p[0],p[1]+4,z),(r,6,r*.7),MOSS,1,int(r))
    bend(v,[(24,0,92),(44,-4,104),(58,-6,122)],8,3,BARK*.95,9,3);return v
def tall(k):v=V(100,100,k,50,70,0);[cap(v,x,y,0,r,h,l,i) for i,(x,y,r,h,l) in enumerate(((-4,8,17,40,-3),(20,2,12,26,4),(-24,-2,11,20,-4),(6,-12,8,13,2),(32,-10,5,8,1)))];return v
def low(k):v=V(100,60,k,50,40,0);[cap(v,x,y,0,r,h,0,i) for i,(x,y,r,h) in enumerate(((-28,6,7,7),(-14,-6,9,9),(2,8,6,7),(13,-5,8,8),(28,4,6.5,6),(-36,-9,4,4),(35,-11,4,4)))];return v
def bramble(k):                                                              # いばらの茂み。枝の先に、目印の布が結んである
    v=V(120,90,k,58,62,0);C=np.array([96,82,58.])
    for i in range(9):
        a=(i-4)*13;h=22+(i*7%5)*4;P=[(a*.5,(i%3-1)*8,0),(a*.8,(i%3-1)*9-2,h),(a*1.15,(i%3-1)*8-6,h*.8),(a*1.4,(i%3-1)*9-12,2)];bend(v,P,2.2,1.1,C*(.85+.06*(i%4)),12,i)
        for j in range(5):t=(j+.7)/5.4*3;q=[np.interp(t,range(4),[p[n] for p in P]) for n in range(3)];v.rod(tuple(q),(q[0]+(2.8 if j%2 else -2.8),q[1]-2,q[2]+3),1,.3,C*1.2)
    v.rod((14,-4,0),(18,-6,44),2.2,1.4,BARK);v.rod((16.6,-6,37),(17.4,-6,41),2.9,2.9,LINEN,False);v.quad((17,-8.6,39),(27,-9,35),(31,-9,24),(24,-9,25),LINEN*.94,(0,-1,0));v.quad((17,-8.4,39),(20,-9,34),(18,-9,22),(13,-9,26),LINEN*.86,(0,-1,0));return v
def fern(k):                                                                 # 大きなシダ
    v=V(120,90,k,60,58,0)
    for i in range(11):
        a=i*.571;L=34+i%3*7;u=(math.cos(a),math.sin(a));P=lambda t:(u[0]*L*t,u[1]*L*t*.9,30*t*(1.5-t)*1.1+2)
        for j in range(9):
            t,t2=j/9,(j+1)/9;p,q=P(t),P(t2);w=8*(1-t)*min(1,t*4+.3);n=(-u[1]*w,u[0]*w);c=FERN*(.82+.05*(i%4)+.03*(j%2))
            for s_ in(-1,1):v.quad(p,(p[0]+n[0]*s_+u[0]*2,p[1]+n[1]*s_+u[1]*2,p[2]-2),(q[0]+n[0]*s_*.8,q[1]+n[1]*s_*.8,q[2]-2),q,c*(1.08 if s_<0 else .9),(0,0,1))
    return v
def den(k):                                                                  # 根の下の巣穴
    v=V(130,100,k,64,72,8);v.egg((0,12,12),(44,24,26),np.array([92,78,58.]),1,1);v.egg((-2,-9,9),(19,9,14),DARK*.42,None,2)
    for i,P in enumerate(([(-6,14,38),(-22,-6,30),(-30,-18,10),(-34,-26,-2)],[(4,14,38),(20,-8,30),(27,-18,10),(32,-26,-2)],[(-2,14,40),(-4,-8,31),(-9,-13,24),(-12,-17,18)],[(8,14,36),(36,2,22),(50,-6,6),(58,-10,-2)],[(-8,14,36),(-38,4,22),(-52,-4,6),(-58,-8,-2)])):bend(v,P,5.4,2.2,BARK,14,i)
    v.egg((8,12,39),(18,12,5),MOSS,1,4);v.rod((14,-24,1.6),(28,-27,1.6),1.4,1.4,BONE);v.egg((14,-24,2),(2.2,2.2,2),BONE,None,1);v.egg((28,-27,2),(2.2,2.2,2),BONE,None,1);return v
def prey(k):                                                                 # 獣の食べ跡：黒い羽と、細い骨
    v=V(100,60,k,50,36,0);C=np.array([62,62,74.])
    for i,(x,y,a) in enumerate(((-26,6,.4),(-10,-8,1.9),(8,10,-.5),(20,-6,.9),(32,8,2.4),(-34,-9,-.8),(2,-1,2.9))):
        c,s_=math.cos(a),math.sin(a);v.quad((x-c*9,y-s_*9,1),(x-s_*3,y+c*3,1.6),(x+c*9,y+s_*9,1),(x+s_*3,y-c*3,1.6),C*(.9+.08*(i%3)),(0,0,1));v.rod((x-c*11,y-s_*11,1.4),(x+c*8,y+s_*8,1.8),.6,.4,STEM)
    for i in range(4):bend(v,[(-6+i*5,2,1),(-7+i*5,-4,8),(-4+i*5,-9,6)],1.2,.7,BONE,6,i)
    v.rod((-10,2,1.6),(14,3,1.6),1.5,1.3,BONE);return v
JOBS=dict(wild_big=(lambda:[log(4),snag(4)],2,1,1536,1024,.62),wild_props=(lambda:[tall(6),low(6),bramble(5),fern(6),den(5),prey(6)],3,2,1536,1024,.72))
def job(n):f,c_,r,w,h,z=JOBS[n];G.sheet(f(),c_,r,w,h,z,n)
if __name__=='__main__':
    from multiprocessing import Pool
    with Pool(2) as p:p.map(job,JOBS)
