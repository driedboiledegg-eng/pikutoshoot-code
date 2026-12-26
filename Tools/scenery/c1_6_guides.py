# 1 章 6 面「市の立つ広場」：屋台・傾いた井戸・樽などの立体（同じカメラ）。生成に替える時は、この形が下絵になる
#   使い方：python3 c1_6_guides.py → ArtSource/raw/ch1/pose/market_stalls_guide.png・market_well_guide.png・market_props_guide.png
import math,numpy as np
from PIL import Image
from c_ground import R
import c_view as c
from c_view import V,ROCK,WOOD,DARK
ROPE=np.array([186,164,118.]);LOG=WOOD*.80;PLANK=WOOD*.92;CLAY=np.array([172,116,78.]);LAMP=np.array([255,214,140.])
OCHRE,INDIGO,FERN,LINEN=[np.array(p,float) for p in((178,138,80),(92,106,122),(114,122,84),(200,186,156))]
def cloth(v,x0,x1,y0,z0,y1,z1,a,b,q,sw=9.5,sag=4.,hem=7,torn=None):                # 布の屋根：柱の間でたるみ、手前にすそが垂れる
    n=int((x1-x0)/2.4);S=[x0+(x1-x0)*i/n for i in range(n+1)];w=lambda x,f:sag*math.sin(math.pi*(x-x0)/(x1-x0))**2*(.35+.65*math.sin(math.pi*min(1,f+.15)))+1.3*math.sin((x-x0)*.42+f*2)*(1-f*.6)
    for i in range(n):
        xa,xb=S[i],S[i+1];k=a if int((xa-x0)/sw)%2==0 else b;k=k*(1+.05*math.sin(i*1.7))
        if torn and torn[0]<i/n<torn[1]:continue
        for j in range(6):
            f0,f1=j/6,(j+1)/6;p=lambda x,f:(x,y0+(y1-y0)*f,z0+(z1-z0)*f-w(x,f));A,B,C,D=p(xa,f0),p(xb,f0),p(xb,f1),p(xa,f1);v.quad(A,B,C,D,k)
        h=hem*(.72+.28*abs(math.sin((xa-x0)/sw*math.pi)));z=z0-w(xa,0);zb=z0-w(xb,0);v.quad((xa,y0-.4,z),(xb,y0-.4,zb),(xb,y0-1.2,zb-h),(xa,y0-1.2,z-h),k*.80,(0,-1,.1))
def basket(v,x,y,z,r,h=7):
    for i in range(3):v.rod((x,y,z+i*h/3),(x,y,z+(i+1)*h/3),r*(.84+.06*i),r*(.90+.06*i),ROPE*(.86-.14*(i%2)),False)
    v.rod((x,y,z+h-1.4),(x,y,z+h-1.2),r*.9,r*.9,DARK*.6)
def goods(v,kind,x,y,z,q):                                                       # 台の上の品物 1 山
    e=lambda a,b,c_,r,col,s=0:v.egg((x+a,y+b,z+c_),r,col*(.88+.24*q.rand()),None,s)
    if kind=='veg':
        basket(v,x,y,z,8);[e(a,b,9+(i==0)*3,(3.8,3.6,3.2),np.array([126,146,82.]),i) for i,(a,b) in enumerate(((0,0),(-4.4,-2),(4.4,-2),(0,-4.5),(-3,3.5),(3.4,3.4)))]
    elif kind=='pear':
        basket(v,x,y,z,8);[e(a,b,9+(i==0)*3,(3.1,3.1,3.),np.array([204,172,86.]),i) for i,(a,b) in enumerate(((0,0),(-4.6,-2),(4.6,-1.6),(0,-5),(-3,4),(3.4,4),(0,2)))]
    elif kind=='bread':
        v.box(x-9,x+9,y-6,y+6,z,z+1.4,PLANK*1.1);[e(a,b,4,(5,3.4,3.2),np.array([190,136,76.]),i) for i,(a,b) in enumerate(((-4.5,2),(4.8,2.4),(-3.6,-3),(5,-2.6)))]
    elif kind=='pot':
        for a,b,r in((-5,2,4.6),(5,1,5.2),(0,-4,3.8)):v.egg((x+a,y+b,z+r*.9),(r,r,r),CLAY*(.86+.2*q.rand()),None,0);v.rod((x+a,y+b,z+r*1.7),(x+a,y+b,z+r*2.2),r*.55,r*.66,CLAY*.95,False);v.rod((x+a,y+b,z+r*2.1),(x+a,y+b,z+r*2.15),r*.55,r*.55,DARK*.5)
    elif kind=='roll':
        for i,k in enumerate((INDIGO,LINEN,FERN,OCHRE)):v.rod((x-8+i*5.2,y-6,z+3),(x-8+i*5.2,y+7,z+3),2.7,2.7,k*.98)
def stall(k,ca,cb,kinds,seed=0,yaw=0,lamp=False,w=38,torn=None):
    v=V(130,120,k,62,88,yaw);q=np.random.RandomState(seed);D=17
    for x in(-w,w):v.rod((x,D,-2),(x,D,62),2.4,2.1,LOG);v.rod((x,-D,-2),(x,-D,45),2.4,2.1,LOG)
    v.rod((-w-3,-D,38),(w+3,-D,38),1.6,col=LOG);v.rod((-w-3,D,55),(w+3,D,55),1.6,col=LOG)
    for i in range(3):v.box(-w+2,w-2,-D-3+i*5.4,-D+2.0+i*5.4,17,19.5,PLANK*(.92+.14*q.rand()))    # 台の板
    for i in range(9):x=-w+3+i*(2*w-6)/9;v.quad((x,-D-1.5,1),(x+(2*w-6)/9-.7,-D-1.5,1),(x+(2*w-6)/9-.7,-D-1.5,17),(x,-D-1.5,17),PLANK*(.66+.16*q.rand()),(0,-1,0))
    v.box(-w,w,-D+.5,-D+2,1,17,PLANK*.45)                                    # 前板の裏（すき間から背景が抜けない）
    n=len(kinds)
    for i,g in enumerate(kinds):
        if g:goods(v,g,-w+11+i*(2*w-22)/max(1,n-1),-D+4,19.5,q)
    v.box(w-24,w-9,2,15,0,13,PLANK*.8);v.rod((-w+12,8,0),(-w+12,8,15),6,6.6,LOG)
    cloth(v,-w-5,w+5,-D-7,45,D+3,64,ca,cb,q,torn=torn)
    if lamp:v.rod((w-8,-D-8,40),(w-8,-D-8,34),.6,col=DARK);v.box(w-11.5,w-4.5,-D-11.5,-D-4.5,24,34,LAMP);v.box(w-12.5,w-3.5,-D-12.5,-D-3.5,34,36,DARK);v.box(w-12,w-4,-D-12,-D-4,22.6,24,DARK)
    return v
def fallen(k):                                                                   # 片側の柱が折れて、布が地面まで落ちた屋台
    v=V(130,104,k,62,74);q=np.random.RandomState(5);v.rod((-36,16,-2),(-34,16,54),2.4,2.1,LOG);v.rod((-36,-16,-2),(-35,-16,40),2.4,2.1,LOG);v.rod((36,16,-2),(37,15,13),2.4,2.2,LOG);v.rod((36,-16,-2),(36,-16,8),2.4,2.2,LOG)
    v.rod((40,-22,2),(8,-30,2),2.2,2,LOG)
    for i in range(3):v.box(-34,10,-20+i*5.4,-15+i*5.4,17,19.5,PLANK*(.9+.14*q.rand()))
    for i in range(6):x=-34+i*7.4;v.quad((x,-18,1),(x+6.7,-18,1),(x+6.7,-18,17),(x,-18,17),PLANK*(.66+.16*q.rand()),(0,-1,0))
    goods(v,'pot',-24,-13,19.5,q);n=34
    for i in range(n):                                                           # 左の柱から右の地面へ流れる布
        for j in range(8):
            def p(a,b):f=a/n;g=b/8;h=(42+15*g)*(1-f)**1.25+3+2.2*math.sin(a*.9+g*4)*f+1.3*math.sin(a*.5);return(-41+f*92,-23+g*42+5*math.sin(f*5+g*3)*f,h)
            v.quad(p(i,j),p(i+1,j),p(i+1,j+1),p(i,j+1),(FERN if (j//2)%2 else LINEN)*(.96+.05*math.sin(i*1.3)))
    return v
def well(k):                                                                     # 地震で足元が沈み、右へ傾いた井戸
    t=math.radians(11);c_,s_=math.cos(t),math.sin(t);v=V(130,140,k,60,104);q=np.random.RandomState(6);T=lambda x,y,z:(x*c_+z*s_,y,-x*s_+z*c_-1);n=13;R0=25
    for row in range(3):
        for i in range(n):
            a=2*math.pi*(i+.5*(row%2))/n;x,y=math.cos(a)*R0,math.sin(a)*R0
            if row==2 and i in(10,11):continue                                   # 手前の石が落ちている
            v.egg(T(x,y,3+row*7),(6.6,6.,4.3),ROCK*np.array([1.06,.99,.86])*(.80+.26*q.rand()),1,i+row*5)
    m=40
    for i in range(m):a,b=2*math.pi*i/m,2*math.pi*(i+1)/m;v.quad(T(0,0,15),T(math.cos(a)*19,math.sin(a)*19,15),T(math.cos(b)*19,math.sin(b)*19,15),T(0,0,15),np.array([30,36,42.]),(0,0,1))
    for x in(-27,27):v.rod(T(x,0,0),T(x,0,66),3,2.6,LOG);v.rod(T(x,-9,2),T(x,0,30),1.8,1.6,LOG*.95)
    v.rod(T(-30,0,46),T(33,0,46),2.6,2.6,LOG*1.1);v.rod(T(33,0,46),T(33,-7,41),1.3,col=DARK);v.rod(T(33,-7,41),T(39,-7,41),1.4,col=LOG)
    for i in range(6):v.rod(T(-7+i*2.4,0,46),T(-5+i*2.4,0,46),3.7,3.7,ROPE*(1-.12*(i%2)),False)
    v.rod(T(2,-3.5,46),(8,-3.5,21),.8,col=ROPE)
    for i in range(10):                                                          # 板ぶきの屋根。1 枚抜けている
        x0,x1=-37+i*7.4,-37+i*7.4+6.9;w=PLANK*(.78+.26*q.rand());j=(q.rand()-.5)*2.6
        if i!=7:v.quad(T(x0,-19+j,62),T(x1,-19+j,62),T(x1,0,76),T(x0,0,76),w,(0,-.6,1));v.quad(T(x0,-19+j,60.4),T(x1,-19+j,60.4),T(x1,-19+j,62),T(x0,-19+j,62),w*.6,(0,-1,0))
        v.quad(T(x0,0,76),T(x1,0,76),T(x1,17,63),T(x0,17,63),w*.86,(0,.6,1))
    v.rod(T(-39,0,76.5),T(39,0,76.5),2,col=DARK*1.1)
    return v
def bucket(k):v=V(34,28,k,16,20);v.rod((-7,0,6),(7,-3,5.4),5.4,6.8,PLANK,False);v.rod((6.8,-3,5.4),(7,-3,5.4),6.,6.,DARK*.5);v.rod((-3,0,5.9),(-2,0,5.9),6.3,6.4,DARK,False);v.rod((3,-2,5.6),(4,-2,5.6),6.8,6.9,DARK,False);return v
def barrel(k,open_=False):
    v=V(30,40,k,15,30)
    for a,b,r0,r1 in((0,7,7.4,8.8),(7,14,8.8,8.8),(14,21,8.8,7.4)):v.rod((0,0,a),(0,0,b),r0,r1,PLANK*.86,False)
    for z,r in((3,8.3),(17,8.5)):v.rod((0,0,z),(0,0,z+1.8),r+.4,r+.4,DARK*.9,False)
    v.rod((0,0,20.6),(0,0,20.9),7,7,DARK*.5 if open_ else PLANK*.98);return v
def crate(k,s=0,full=None):
    v=V(40,42,k,19,30);q=np.random.RandomState(s);v.box(-11,11,-8,8,0,14,PLANK*.55)
    for i in range(3):v.box(-11.6,11.6,-9,-8,i*4.8+.4,i*4.8+4.2,PLANK*(.86+.2*q.rand()))
    for x in(-11,9):v.box(x,x+2.4,-9.8,-8.8,0,15,LOG)
    if full:[v.egg((-7+i%4*4.6,-5+i//4*4.6,14.6+q.rand()),(2.9,2.8,2.7),np.array(full,float)*(.86+.26*q.rand()),None,i) for i in range(12)]
    else:[v.box(-11,11,-8+i*5.4,-3.2+i*5.4,14,15.4,PLANK*(.88+.2*q.rand())) for i in range(3)]
    return v
def bench(k,over=False):
    v=V(64,44,k,32,28,-24 if over else 16)
    if over:v.box(-22,22,-2,1,0,11,PLANK);[(v.rod((x,1,2),(x,13,1.5),1.6,col=LOG),v.rod((x,1,9),(x,13,9),1.6,col=LOG)) for x in(-17,17)]
    else:
        for x in(-17,17):v.rod((x,-3,0),(x,-3,10),1.8,col=LOG);v.rod((x,4,0),(x,4,10),1.8,col=LOG)
        v.box(-22,22,-5,6,10,12.4,PLANK)
    return v
def tipped(k):                                                                    # 倒れた籠と、こぼれた実
    v=V(56,40,k,24,26);q=np.random.RandomState(3)
    for i in range(4):v.rod((-12+i*4,3,6.5),(-8+i*4,2,6.5),5.4+i*.7,6.1+i*.7,ROPE*(.86-.14*(i%2)),False)
    v.rod((4,1.4,6.5),(4.3,1.4,6.5),7.4,7.4,DARK*.6)
    for i,(a,b) in enumerate(((7,-3),(12,1),(11,-7),(18,-4),(24,1),(3,-9))):v.egg((a,b,3),(3.1,3.1,3.),np.array([204,172,86.])*(.88+.2*q.rand()),None,i)
    return v
def sheet(vs,cols,rows,w,h,z,name):                                              # 同じ倍率でますに並べる（ドットの大きさをそろえるため）
    o=Image.new('RGB',(w,h),(255,0,255));cw,ch=w//cols,h//rows
    for i,v in enumerate(vs):
        p=c.pil(v.out());p=p.crop(p.getbbox());p=p.resize((round(p.width*z),round(p.height*z)),Image.LANCZOS);a=np.array(p);a[...,3]=np.where(a[...,3]>128,255,0);p=Image.fromarray(a);print(name,i,p.size,(cw,ch))
        o.paste(p,(i%cols*cw+(cw-p.width)//2,i//cols*ch+(ch-p.height)//2),p)
    o.save(R+'ArtSource/raw/ch1/pose/'+name+'_guide.png')
def stalls(k):return [stall(k,OCHRE,LINEN,('pear','bread',None),1,0,True),stall(k,FERN,LINEN,('veg','pear','veg'),2),stall(k,LINEN,INDIGO,('bread',None,'pear'),3),stall(k,INDIGO,INDIGO,('roll','roll'),4),stall(k,LINEN,LINEN,('pot','pot','bread'),5),fallen(k)]
def props(k):return [barrel(k),barrel(k,True),bucket(k),crate(k,1),crate(k,2,(204,172,86)),crate(k,3,(126,146,82)),bench(k),bench(k,True),tipped(k)]
if __name__=='__main__':
    sheet(stalls(6),3,2,1536,1024,.84,'market_stalls');sheet([well(8)],1,1,1024,1024,1.24,'market_well');sheet(props(8),3,3,1024,1024,.80,'market_props')
