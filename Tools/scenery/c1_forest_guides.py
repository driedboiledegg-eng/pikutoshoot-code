# 1 章 2・3 面の森：生成に渡す下絵（同じカメラの立体）5 枚と、質感の見本 2 枚 → ArtSource/raw/forest/pose/
#   プロンプト＝docs/SCENERY_ART_PROMPTS.md「1 章 2・3 面の森」
import math,numpy as np
from PIL import Image
from c_ground import R
import c_view as c
from c_view import V,ROCK,WOOD,DARK,LEAF,GRASS
from c0_guides import sheet,rnd
O=R+'ArtSource/raw/forest/pose/';M=(255,0,255);MOSS=np.array([120,132,60.]);SOIL=np.array([110,84,60.]);HOLE=np.array([34,28,24.]);BONE=np.array([206,200,184.]);RK=ROCK*.92
def crown(v,x,y,z,q,seed,n=6,flat=.62):                               # 葉のかたまり：下の輪 → 上の輪 → てっぺん
    r=rnd(seed)
    for i in range(n):a=2*math.pi*(i+.3*r.rand())/n+.3;v.egg((x+math.cos(a)*q*.58,y+math.sin(a)*q*.55,z+r.rand()*q*.14),(q*.50,q*.46,q*.50*flat),LEAF*(.90+.06*(i%3)),None,i+seed)
    for i in range(3):a=2*math.pi*i/3+1.2+seed;v.egg((x+math.cos(a)*q*.30,y+math.sin(a)*q*.28,z+q*.36),(q*.46,q*.43,q*.46*flat),LEAF*(.97+.05*i),None,i*2+seed)
    v.egg((x-q*.04,y,z+q*.62),(q*.40,q*.38,q*.30),LEAF*1.08,None,seed+3)
def bent(v,P,r0,r1,col=WOOD):
    n=len(P)-1
    for i in range(n):a,b=r0+(r1-r0)*i/n,r0+(r1-r0)*(i+1)/n;v.rod(P[i],P[i+1],a,b,col,i in(0,n-1));v.egg(P[i+1],(b,b,b),col) if i<n-1 else None
def roots(v,x,y,r,l,n,seed,z=8):
    g=rnd(seed)
    for i in range(n):
        a=2*math.pi*(i+g.rand()*.5)/n;k=l*(.75+g.rand()*.5);d=np.array([math.cos(a),math.sin(a)]);e=np.array([math.cos(a+.35),math.sin(a+.35)])
        bent(v,[(x+d[0]*r*.4,y+d[1]*r*.4,z),(x+d[0]*r*1.3,y+d[1]*r*1.3,3),(*(np.array([x,y])+d*r*1.3+e*k*.6),0),(*(np.array([x,y])+d*r*1.3+e*k),-2)],r*.46,r*.12)
def tree(P,r0,r1,q,cr,seed,w=112,h=146,cx=0):
    def f():
        v=V(w,h,5,w/2-cx,h-22);bent(v,P,r0,r1);roots(v,P[0][0],P[0][1],r0,r0*1.7,6,seed);t=P[-1]
        for a,l in((.4,.5),(2.6,.55),(4.4,.4)):v.rod((t[0],t[1],t[2]-14),(cr[0]+math.cos(a)*q*l,cr[1]+math.sin(a)*q*l,cr[2]-2),r1*.6,r1*.3)
        crown(v,*cr,q,seed);return v
    return f
def twin():
    v=V(112,146,5,56,124);bent(v,[(-3,0,0),(-8,0,30),(-16,2,62)],6,4);bent(v,[(3,0,0),(9,0,28),(14,-2,54)],5,3.4);roots(v,0,0,7,11,6,4);crown(v,-17,2,64,24,4,5);crown(v,16,-3,56,20,7,5);return v
TREES=[tree([(0,0,0),(2,0,28),(-1,0,60)],8.5,6.5,37,(0,0,62),1),tree([(0,0,0),(-2,0,36),(2,0,78)],7.5,5,28,(2,0,80),2),tree([(8,0,0),(3,0,24),(-9,0,56)],8,6,33,(-13,0,60),3),
       tree([(-6,0,0),(-5,0,24),(4,0,50)],12,8,38,(6,0,56),5),twin,tree([(0,0,0),(1,0,20),(0,0,40)],8,6.5,41,(0,0,38),6)]
def bush(q,seed,n=6,sx=1.,h=.62):
    def f():
        v=V(100,72,6,50,52);g=rnd(seed)
        for i in range(n):a=2*math.pi*i/n+.4;k=q*(.42+.14*g.rand());v.egg((math.cos(a)*q*.62*sx,math.sin(a)*q*.5,k*.45),(k,k*.92,k*.8),LEAF*(.88+.07*(i%3)),None,i+seed)
        v.egg((0,1,q*.5),(q*.56*sx,q*.5,q*h),LEAF*1.04,None,seed);return v
    return f
def tunnel():                                                       # 獣が押し分けた抜け道：茂みの下の、低く暗い穴
    v=V(112,84,6,56,60)
    for i in range(7):a=math.pi*i/6;v.egg((math.cos(a)*30,4+math.sin(i)*2,8+math.sin(a)*22),(14,13,12),LEAF*(.88+.07*(i%3)),None,i)
    v.egg((0,6,8),(21,6,19),HOLE);v.egg((-36,-8,3),(10,8,7),LEAF*.9,None,3);v.egg((37,-7,3),(11,8,7),LEAF,None,5)
    for i,(p,q,e) in enumerate((((-24,-4,0),(-15,-6,12),(-3,-8,9)),((25,-4,0),(18,-6,14),(6,-9,10)))):v.rod(p,q,1.2,.9);v.rod(q,e,.9,.4)
    return v
def fern(n,l,seed):
    def f():
        v=V(80,60,7,40,44);g=rnd(seed)
        for i in range(n):
            a=2*math.pi*i/n+g.rand()*.3;d=np.array([math.cos(a),math.sin(a)]);k=l*(.8+g.rand()*.4);P=[(d[0]*k*t,d[1]*k*t,1+math.sin(t*2.6)*k*.55) for t in(0,.25,.5,.75,1)];s=np.array([-d[1],d[0]])
            for j in range(4):
                v.rod(P[j],P[j+1],.7,.5,GRASS*.8,False);b=(5.2,6.2,4.6,2.4)[j]*l/22
                for q in(-1,1):A,B=np.array(P[j]),np.array(P[j+1]);v.quad(A,B,B+np.array([*(s*q*b*.8),-1]),A+np.array([*(s*q*b),-1.4]),GRASS*(.95+.1*(i%2)),(0,0,1))
        return v
    return f
def grass(n,h,seed,sp=9):
    def f():
        v=V(68,64,7,34,50);g=rnd(seed)
        for i in range(n):a,d=g.rand()*6.28,g.rand()**.5*sp;x,y=math.cos(a)*d,math.sin(a)*d;k=h*(.6+g.rand()*.5);e=(x*2.1+(g.rand()-.5)*8,y*1.6,k);m=(x*1.3,y*1.2,k*.6);v.rod((x,y,0),m,1.1,.9,GRASS*(.85+.3*g.rand()),False);v.rod(m,e,.9,.25,GRASS*(.9+.3*g.rand()),False)
        for x,y,q in((-9,-7,4),(8,-8,5)):v.egg((x,y,1),(q,q*.9,q*.6),RK,1,q)
        return v
    return f
def litter():
    v=V(90,60,6,45,40);bent(v,[(-34,6,2),(-12,0,6),(10,3,4),(36,-6,0)],4,1.6);bent(v,[(-10,0,5),(-2,-12,3),(10,-18,0)],2.4,.8);g=rnd(5)
    for i in range(5):v.egg((-22+i*11,-3-(i%2)*6,2),(8,6,3.2),MOSS*(.9+.07*(i%3)),None,i)
    return v
UNDER=[bush(24,2),bush(20,5,7,1.5,.5),bush(15,8,5),tunnel,fern(11,24,1),fern(8,17,4),grass(34,30,2),grass(26,15,6,12),litter]
def snag(h,r,seed):
    def f():
        v=V(76,86,6,38,68);bent(v,[(0,0,0),(1,0,h*.5),(-1,0,h)],r,r*.86);roots(v,0,0,r,r*1.8,6,seed);g=rnd(seed)
        for i in range(8):a=i*.785;v.rod((-1+math.cos(a)*r*.6,math.sin(a)*r*.6,h-2),(-1+math.cos(a)*r*.62,math.sin(a)*r*.6,h+3+g.rand()*13),r*.26,.5,WOOD*1.15)
        return v
    return f
def log():
    v=V(120,70,6,60,46);bent(v,[(-44,8,8),(0,0,9),(44,-9,9)],8,10);v.rod((-16,2,14),(-26,14,30),2.8,1);v.rod((16,-3,15),(26,8,30),2.4,.9)
    for i in range(4):v.egg((-28+i*15,4-i*2.6,15),(9,6,4),MOSS*(.9+.08*(i%2)),None,i)
    return v
def tangle():                                                       # 地割れでむき出しになった根
    v=V(100,60,6,50,40);g=rnd(9)
    for i in range(8):y=-14+i*4;bent(v,[(-40+g.rand()*8,y,0),(-14,y+(g.rand()-.5)*12,5+g.rand()*4),(12,y*.7+(g.rand()-.5)*14,5),(38+g.rand()*6,y*.8,-1)],2.6+g.rand()*2,1)
    return v
def strata(k_,seed,n=5):                                             # 傾いた地層の岩：上の面と、手前に層が見える
    def f():
        v=V(112,80,6,56,54,yaw=-24);g=rnd(seed);z=0;out=[(-32,-15),(-20,-19),(-4,-16),(12,-20),(28,-13),(34,2),(24,13),(2,17),(-22,15),(-34,3)]
        for i in range(n):
            h=(6,2.5,7,2,5)[i];pt=[(x*q*k_+i*1.6,y*q*k_+i*.8) for (x,y),q in zip(out,[1-.06*i-g.rand()*.14*(i>0) for _ in out])];zz=lambda x,z:z+x*.24+5;c_=RK*(.78 if i%2==0 else 1.06)
            for a in range(10):p,q=pt[a],pt[(a+1)%10];v.quad((*p,zz(p[0],z)),(*q,zz(q[0],z)),(*q,zz(q[0],z+h)),(*p,zz(p[0],z+h)),c_,(q[1]-p[1],p[0]-q[0],0));v.quad((0,0,zz(0,z+h)),(*p,zz(p[0],z+h)),(*q,zz(q[0],z+h)),(0,0,zz(0,z+h)),c_,(-.24,0,1))
            z+=h
        for i,(x,y,q) in enumerate(((-36*k_,-18,5),(6,-27*k_,4),(38*k_,-12,5))):v.egg((x,y,1),(q,q*.9,q*.7),RK,1,i)
        return v
    return f
def boulder():
    v=V(80,64,6,40,44);v.egg((0,0,8),(22,17,15),RK,1,3);v.egg((18,-10,2),(9,8,6),RK,1,5);v.egg((-20,-8,1),(7,6,5),RK,1,7);v.egg((-3,4,20),(16,11,5),MOSS,None,2);return v
def stones():
    v=V(90,56,6,45,32)
    for i,(x,y,q) in enumerate(((-26,6,8),(-10,-6,10),(9,8,7),(22,-4,11),(2,-15,5),(34,9,5),(-32,-10,4))):v.egg((x,y,1),(q,q*.88,q*.62),RK,1,i*2)
    return v
def slabs():
    v=V(100,60,6,50,38,yaw=-24)
    for i,(x,y,a,b,h) in enumerate(((-24,2,18,12,5),(10,-6,20,11,6),(34,8,11,9,4))):v.egg((x,y,2),(a,b,h),RK*(.94+.06*i),1,i*3)
    return v
WOODROCK=[log,snag(34,9,3),snag(18,10,6),tangle,strata(1.,5),strata(.62,8,4),boulder,stones,slabs]
def giant():                                                        # 2 面の見せ場：根ごと倒れた大木。根鉢が土の壁になって立つ
    v=V(236,136,5,82,102);bent(v,[(-16,0,24),(40,6,20),(92,14,15),(140,22,11)],17,8);g=rnd(4)
    for i,(p,q,e) in enumerate((((60,8,24),(72,24,52),(84,30,66)),((92,14,18),(108,-6,34),(122,-12,40)),((112,18,16),(128,36,40),(140,42,50)))):v.rod(p,q,4.6,2.6);v.rod(q,e,2.6,.9)
    for i in range(5):v.egg((14+i*22,4+i*3,36-i*2.6),(13,9,5),MOSS*(.9+.07*(i%3)),None,i)
    for i in range(9):a=2*math.pi*i/9;v.egg((-26+math.cos(i)*2,math.cos(a)*22,30+math.sin(a)*22),(9,13,13),SOIL*(.92+.06*(i%3)),None,i)
    v.egg((-29,0,30),(8,18,19),SOIL,None,2)
    for i in range(17):
        a=2*math.pi*i/17+g.rand()*.2;d=(math.cos(a),math.sin(a));k=10+g.rand()*20;q0=20+g.rand()*8;b=a+(g.rand()-.5)*1.1;p=(-32,d[0]*q0,30+d[1]*q0);m=(-38-g.rand()*8,d[0]*(q0+k*.6),max(1,30+d[1]*(q0+k*.6)));e=(-40-g.rand()*14,math.cos(b)*(q0+k),max(0,30+math.sin(b)*(q0+k)));w=2.2+g.rand()*2.6;v.rod(p,m,w,w*.7);v.rod(m,e,w*.7,.7)
    for i in range(7):a=2*math.pi*i/7;v.rod((-33,0,30),(-36,math.cos(a)*20,30+math.sin(a)*20),4.2,2)
    for i,(x,y,q) in enumerate(((-40,-26,8),(-54,-12,6),(-24,-32,5),(-46,-37,4))):v.egg((x,y,1),(q,q*.9,q*.7),RK,1,i)
    return v
def den():                                                          # 3 面の見せ場：根元に獣のねぐらがある、洞のある老木
    v=V(136,200,5,68,170);bent(v,[(0,0,0),(-3,2,34),(4,3,70),(-2,3,100)],23,13)
    for i,(p,q,e) in enumerate((((2,2,80),(28,0,98),(38,0,112)),((0,2,84),(-28,4,102),(-38,4,114)))):v.rod(p,q,8,5.4);v.rod(q,e,5.4,3)
    crown(v,0,4,122,50,9,8,.56);crown(v,40,0,112,22,12,5);crown(v,-40,4,112,23,14,5)
    for sx in(-1,1):bent(v,[(sx*4,-20,46),(sx*17,-27,27),(sx*25,-35,10),(sx*37,-44,0)],6.5,3)
    v.egg((0,-19,14),(17,9,21),HOLE)
    for a,l in((-.15,34),(.5,30),(2.6,32),(3.3,34),(4.05,30),(5.4,30)):d=(math.cos(a),math.sin(a));bent(v,[(d[0]*16,d[1]*14,14),(d[0]*28,d[1]*24,5),(d[0]*(24+l),d[1]*(20+l),-2)],8,2)
    for i,(x,y,q) in enumerate(((-50,-24,8),(-41,-38,5),(52,-22,9),(44,-48,5))):v.egg((x,y,1),(q,q*.9,q*.7),RK,1,i)
    v.rod((-14,-44,2),(-3,-47,2),1.3,1.1,BONE);v.rod((3,-41,2),(11,-46,2),1.1,.9,BONE)
    for sx in(-1,1):v.egg((sx*31,-31,15),(9,6,4),MOSS,None,sx)
    return v
def one(f,w,h):
    p=c.pil(f().out());p=p.crop(p.getbbox());q=min((w-150)/p.width,(h-150)/p.height);p=p.resize((round(p.width*q),round(p.height*q)),Image.LANCZOS);a=np.array(p);a[...,3]=np.where(a[...,3]>128,255,0);p=Image.fromarray(a);o=Image.new('RGB',(w,h),M);o.paste(p,((w-p.width)//2,(h-p.height)//2),p);return o
def ref(items,cols,w,h,out):                                         # 質感の見本：2 章 4 面の絵から、エルフの物（足場・印・布）を外して並べる
    o=Image.new('RGB',(w,h),M);n=math.ceil(len(items)/cols);cw,ch=w//cols,h//n
    for i,(p,b) in enumerate(items):
        k=Image.open(R+'ArtSource/raw/ch2/'+p).convert('RGB').crop(b);k.thumbnail((cw-30,ch-30),0);o.paste(k,(i%cols*cw+(cw-k.width)//2,i//cols*ch+(ch-k.height)//2))
    a=np.array(o).astype(int);a[(a[...,0]-a[...,1]>70)&(a[...,2]-a[...,1]>70)]=M;Image.fromarray(a.astype('uint8')).save(O+out)
if __name__=='__main__':
    A=dict(forest_trees_guide=sheet(TREES,3,1536,1024,0,4.2),forest_under_guide=sheet(UNDER,3,1536,1536,420),forest_wood_rock_guide=sheet(WOODROCK,3,1536,1536,420),forest_fallen_giant_guide=one(giant,1536,1024),forest_den_tree_guide=one(den,1024,1536))
    for n,i in A.items():i.save(O+n+'.png')
    P,W='river_v2_props.png','river_v2_watch_post.png'
    ref([(W,(70,30,960,480)),(W,(130,1252,552,1520))],2,1536,768,'forest_ref_tree.png');ref([(P,(20,30,430,400)),(P,(440,915,805,1195)),(P,(870,510,1190,800)),(P,(890,955,1195,1150))],2,1254,1000,'forest_ref_props.png')
    t=Image.new('RGB',(1900,1130),(40,40,48));x=0
    for n,w,h in(('forest_trees_guide',840,560),('forest_fallen_giant_guide',690,460)):t.paste(A[n].resize((w,h)),(x,0));x+=w+6
    t.paste(A['forest_den_tree_guide'].resize((354,531)),(1542,0));t.paste(A['forest_under_guide'].resize((560,560)),(0,566));t.paste(A['forest_wood_rock_guide'].resize((560,560)),(566,566));t.paste(Image.open(O+'forest_ref_tree.png').resize((500,250)),(1140,566));t.paste(Image.open(O+'forest_ref_props.png').resize((380,303)),(1140,822));t.save(R+'ArtSource/work/c1_3/guides.png')
