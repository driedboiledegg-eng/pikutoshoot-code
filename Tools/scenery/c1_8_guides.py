# 1 章 8 面「村長の家の前」：村長の家と、庭の物 6 種の立体の下絵（同じカメラ）
#   使い方：python3 c1_8_guides.py → ArtSource/raw/ch1/pose/village_{chief,chief_props}_guide.png
import math,numpy as np
import c1_7_guides as G
from c1_7_guides import V,STONE,WALL,SHINGLE,WOOD,DARK,LOG,PLANK,ROPE,LAMP,LINEN,ROCK,face,bar,walls,roof,chimney,lantern
IRON=np.array([84,82,88.])
def blocks(v,w,d,z0,rows,bh,L0,x=0,y=0,sd=0,k=1.):                          # 大きな古い石積み
    q=np.random.RandomState(sd)
    for f,L in(('f',2*w),('l',2*d),('r',2*d)):
        n=max(2,round(L/L0))
        for j in range(rows):
            for i in range(n):face(v,w,d,f,-L/2+(i+.5)*L/n,z0+j*bh+.5,L/n-1.3,bh-1.1,STONE*k*(.80+.30*q.rand()),.8,x,y)
def openwin(v,w,d,f,u,z,a=15,b=15,x=0,y=0):                                 # 板でふさいでいない、灯りの窓
    face(v,w,d,f,u,z-2,a+5,b+4,DARK*.9,.8,x,y);face(v,w,d,f,u,z,a,b,LAMP*1.5,1.3,x,y);bar(v,w,d,f,u,z,1.6,b,LOG,x,y);bar(v,w,d,f,u,z+b*.48,a,1.6,LOG,x,y);bar(v,w,d,f,u,z-3,a+7,2.6,LOG*1.1,x,y)
    for s in(-1,1):face(v,w,d,f,u+s*(a*.5+5.5),z-1,7,b+1.5,PLANK*.8,1.5,x,y)
def chief(k):                                                               # 村長の家：とても古い大きな石の土台・手前へ張り出した玄関・開いたままの両開きの戸。つっかえ棒も、窓をふさぐ板も無い
    v=V(430,390,k,205,265,27);w,d,h=74,40,58;wl=WALL*1.0
    v.box(-w-7,w+7,-d-7,d+7,0,8,STONE*.78);blocks(v,w+7,d+7,0,1,8,26,sd=5,k=.95)
    walls(v,w,d,h,wl,base=24,nx=5);blocks(v,w+1.5,d+1.5,8,2,8,17,sd=1);roof(v,w,d,h,50,'x',seed=11,rows=7,o=10,wall=wl,pw=8.5);chimney(v,-34,16,82,126,10)
    gx,g,e=30,28,20;gy=-d-20                                                 # 玄関
    v.box(gx-g-6,gx+g+6,gy-e-6,-d,0,8,STONE*.80);blocks(v,g+6,e+3,0,1,8,20,gx,gy-3,6,.95)
    walls(v,g,e,h,wl*1.02,gx,gy,24,True,2);blocks(v,g+1.5,e+1.5,8,2,8,14,gx,gy,2);roof(v,g,e+20,h,38,'y',seed=12,rows=6,o=8,x=gx,y=gy+20,wall=wl*1.02,pw=8.)
    F=lambda u,z,a,b,col,o:face(v,g,e,'f',u,z,a,b,col,o,gx,gy)
    F(0,8,34,42,LOG*.8,2.0);F(0,8,27,38,LAMP*2.3,2.6);F(0,8,27,5,PLANK*1.3,2.8);F(0,49,40,5,STONE*1.05,3.)     # 灯りのもれる戸口
    for s in(-1,1):                                                          # 外へ開いた戸
        x0,y0=gx+s*14,gy-e-2;x1,y1=x0+s*9,y0-15
        for i in range(3):
            a,b=i/3,(i+1)/3-.03;v.quad((x0+(x1-x0)*a,y0+(y1-y0)*a,9),(x0+(x1-x0)*b,y0+(y1-y0)*b,9),(x0+(x1-x0)*b,y0+(y1-y0)*b,46),(x0+(x1-x0)*a,y0+(y1-y0)*a,46),PLANK*(.80+.08*i),(-s*.8,-.6,0))
    for i,(r,o) in enumerate(((4,14),(8,7))):v.box(gx-19+i*2,gx+19-i*2,gy-e-6-o-1,gy-e-5,0,r,STONE*(.98+.06*i))                  # 石段
    t=np.linspace(0,2*math.pi,21);cz=h+13;yf=gy-e                             # 戸の上の、すり減った日の彫り物
    D=lambda r,o,col:[v.quad((gx,yf-o,cz),(gx+math.cos(t[i])*r,yf-o,cz+math.sin(t[i])*r),(gx+math.cos(t[i+1])*r,yf-o,cz+math.sin(t[i+1])*r),(gx,yf-o,cz),col,(0,-1,0)) for i in range(20)]
    D(11,1.4,STONE*.95);D(4.6,2.4,STONE*1.16)
    for i in range(8):
        if i==6:continue                                                     # 1 本は欠けている
        a=math.pi*2*i/8;v.rod((gx+math.cos(a)*6,yf-2.2,cz+math.sin(a)*6),(gx+math.cos(a)*9.6,yf-2.2,cz+math.sin(a)*9.6),.9,.7,STONE*1.16)
    openwin(v,w,d,'f',-50,29,17,17);openwin(v,w,d,'f',-18,29,15,17);openwin(v,w,d,'l',0,29,18,17);openwin(v,g,e,'r',0,29,12,16,gx,gy)
    return v
def table(k):                                                                # 外へ出した長い机。さっきまで皆で食べていた椀とパン
    v=V(130,80,k,62,52,22);v.box(-40,40,-9,9,15,18,PLANK);[v.box(-40,40,y-.4,y+.4,18,18.2,DARK) for y in(-3,3)]
    for x in(-33,33):[v.rod((x,y,0),(x,-y*.5,15),1.8,col=LOG) for y in(-8,8)]
    for y in(-19,19):v.box(-34,34,y-3.5,y+3.5,7,9.4,PLANK*.86);[v.rod((x,y,0),(x,y,7),1.6,col=LOG) for x in(-27,27)]
    for i,(x,y) in enumerate(((-31,-4),(-17,4),(-3,-5),(12,4),(27,-4))):v.rod((x,y,18),(x,y,21.5),2.4,4,WOOD*(.72+.06*(i%3)));v.rod((x,y,21.4),(x,y,21.6),3,3,LINEN*.8)
    for x,y in((-9,1),(20,-1)):v.egg((x,y,20.5),(6,3.6,3),np.array([176,132,78.]),1,int(x)%5)
    v.rod((34,4,18),(34,4,27),3.6,2.8,STONE*.9);return v
def rack(k):                                                                 # 農具の掛け台。ほとんど持ち出されて、残りは 2 本
    v=V(110,100,k,52,82,-18)
    for x in(-34,34):v.rod((x,0,0),(x,0,42),2.4,col=LOG);v.rod((x,-10,0),(x,0,26),1.8,col=LOG)
    for z in(14,36):v.rod((-39,-1,z),(39,-1,z),1.9,col=LOG)
    for x in range(-26,30,10):v.rod((x,-2,37),(x,-6,40),1.,col=LOG)
    v.rod((-17,-13,0),(-15,-3,56),1.5,col=WOOD);[v.rod((-15+u,-3,56),(-15+u*1.1,-3,67),.8,.5,IRON) for u in(-4,0,4)];v.rod((-20,-3,56),(-10,-3,56),1.,col=IRON)      # 三つまたの干し草かき
    v.rod((19,-13,0),(15,-3,52),1.5,col=WOOD);v.quad((9,-4,50),(21,-4,54),(21,-7,46),(10,-7,43),IRON*1.1,(0,-1,.4));return v                           # 鍬
def posts(k):                                                                # 木剣の稽古の柱。大人用と子ども用
    v=V(100,90,k,46,70,16)
    for x,h,r,q in((-16,54,6.4,3),(20,32,5.2,5)):
        v.rod((x,0,0),(x,0,h),r*1.06,r,WOOD*.82);v.rod((x-r*2.3,0,h*.74),(x+r*2.3,0,h*.74),2.2,col=LOG)
        for z in(h*.42,h*.5,h*.58):v.rod((x,0,z-1.4),(x,0,z+1.4),r*1.16,r*1.16,ROPE,False)
        for i in range(3):v.quad((x-r*.7,-r-1,h*(.18+.07*i)),(x+r*.6,-r-1,h*(.22+.07*i)),(x+r*.6,-r-1,h*(.22+.07*i)+1.6),(x-r*.7,-r-1,h*(.18+.07*i)+1.4),DARK,(0,-1,0))
        for i in range(7):a=i*.9+q;v.egg((x+math.cos(a)*(r+3),math.sin(a)*(r+2),1.6),(3.4,3,2.4),STONE*(.84+.05*i),1,i)
    return v
def board(k):                                                                # 人を集める時に打つ、吊るした厚い板と槌
    v=V(90,90,k,44,72,-14)
    for x in(-24,24):v.rod((x,-7,0),(x*.9,0,50),2.3,col=LOG);v.rod((x,7,0),(x*.9,0,50),2.3,col=LOG)
    v.rod((-28,0,50),(28,0,50),2.4,col=LOG);v.box(-16,16,-2,2,19,38,PLANK*1.05);[v.rod((x,0,38),(x,0,50),.8,col=ROPE) for x in(-11,11)]
    v.egg((0,-2.4,28),(5,1,5),WOOD*.6,None,1);v.rod((26,-5,42),(26,-6,20),1.1,col=WOOD);v.rod((20,-6,19),(32,-6,19),3.4,col=LOG);return v
def fire(k):                                                                 # 熾火の残る鉄のかご
    v=V(70,80,k,34,62)
    for a in(90,210,330):b=math.radians(a);v.rod((math.cos(b)*13,math.sin(b)*13,0),(math.cos(b)*6,math.sin(b)*6,22),1.3,col=IRON)
    v.rod((0,0,18),(0,0,20),8,8,IRON)
    for z,r in((20,8),(27,10.5),(34,12.5)):t=np.linspace(0,2*math.pi,17);[v.rod((math.cos(t[i])*r,math.sin(t[i])*r,z),(math.cos(t[i+1])*r,math.sin(t[i+1])*r,z),1.,col=IRON,cap=False) for i in range(16)]
    for i in range(8):a=i*math.pi/4;v.rod((math.cos(a)*8,math.sin(a)*8,20),(math.cos(a)*12.5,math.sin(a)*12.5,34),.9,col=IRON)
    q=np.random.RandomState(2)
    for i in range(7):a=q.rand()*6.3;v.rod((math.cos(a)*7,math.sin(a)*7,24+i),(-math.cos(a)*6,-math.sin(a)*6,29+i),2.2,col=(LAMP*1.3 if i%2 else DARK*1.1))
    return v
def step(k):                                                                 # 庭の入口の石の柱。上に、礼拝堂から持ってきた最後の灯り
    v=V(60,90,k,29,72,-18);v.box(-11,11,-10,10,0,7,STONE*.86);q=np.random.RandomState(8)
    v.box(-8,8,-7,7,7,38,STONE*.8)
    for f in'flr':
        for j in range(4):
            for u in(-4,4):face(v,8,7,f,u,7.4+j*7.7,7.2,7,STONE*(.84+.28*q.rand()),.7)
    v.box(-10.5,10.5,-9.5,9.5,38,42,STONE*1.05);lantern(v,0,0,43);v.egg((-15,-9,2),(4.6,4,3.4),STONE,1,1);return v
JOBS=dict(village_chief=(lambda:[chief(4)],1,1,1024,1024,.925),village_chief_props=(lambda:[table(6),rack(6),posts(6),board(6),fire(6),step(6)],3,2,1536,1024,.76))
def job(n):f,c_,r,w,h,z=JOBS[n];G.sheet(f(),c_,r,w,h,z,n)
if __name__=='__main__':
    from multiprocessing import Pool
    with Pool(2) as p:p.map(job,JOBS)
