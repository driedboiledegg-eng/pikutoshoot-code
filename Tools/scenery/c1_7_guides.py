# 1 章 7 面「村の中心」：家 4 軒・礼拝堂・薪の山などの立体の下絵（同じカメラ）。向き・大きさ・形を 1 軒ずつ変える
#   使い方：python3 c1_7_guides.py → ArtSource/raw/ch1/pose/village_{houses1,houses2,chapel,props}_guide.png
#   建物の座標：X 右・Y 奥・Z 上。w＝間口の半分、d＝奥行きの半分、h＝壁の高さ、r＝屋根の高さ
import math,numpy as np
from PIL import Image
from c_ground import R
import c_view as c
from c_view import V,ROCK,WOOD,DARK
import c1_6_guides as M
from c1_6_guides import LOG,PLANK,ROPE,LAMP,OCHRE,INDIGO,FERN,LINEN
WALL=np.array([176,160,128.]);SHINGLE=WOOD*.70;THATCH=np.array([176,150,92.]);STONE=ROCK*np.array([1.02,.98,.88])
def face(v,w,d,f,u,z,a,b,col,out=.8,x=0,y=0):                                    # 壁に貼る板。f＝手前 f・左 l・右 r、u＝壁の上の横の位置
    if f=='f':P=lambda s,t:(x+u+s*a,y-d-out,z+t*b);n=(0,-1,0)
    else:q=-1 if f=='l' else 1;P=lambda s,t:(x+q*(w+out),y+u+s*a,z+t*b);n=(q,0,0)
    v.quad(P(-.5,0),P(.5,0),P(.5,1),P(-.5,1),col,n)
def bar(v,w,d,f,u,z,a,b,col,x=0,y=0):face(v,w,d,f,u,z,a,b,col,1.8,x,y)
def window(v,w,d,f,u,z,a=15,b=15,x=0,y=0,lit=True):                              # 板でふさいだ窓。すき間から灯りがもれる
    face(v,w,d,f,u,z-1.5,a+4,b+3.5,DARK*.9,.7,x,y);face(v,w,d,f,u,z,a,b,LAMP*1.5 if lit else DARK*.35,1.2,x,y)
    for i,(dz,t) in enumerate(((.02,.26),(.37,.24),(.70,.27))):bar(v,w,d,f,u+(i-1)*.8,z+b*dz,a+3,b*t,PLANK*(.80+.1*i),x,y)
def door(v,w,d,f,u,a=17,b=31,x=0,y=0,bars=True):
    face(v,w,d,f,u,0,a+5,b+3,DARK*.8,.7,x,y)
    for i in range(4):face(v,w,d,f,u+(i-1.5)*a/4,0,a/4-.5,b,PLANK*(.66+.07*(i%3)),1.2,x,y)
    if bars:[bar(v,w,d,f,u,z,a+6,3.4,LOG*1.1,x,y) for z in(9,20)]
def walls(v,w,d,h,col,x=0,y=0,base=9,frame=True,nx=3):
    v.box(x-w,x+w,y-d,y+d,0,h,col);v.box(x-w-1.5,x+w+1.5,y-d-1.5,y+d+1.5,0,base,STONE*.86)
    if frame:
        for i in range(nx+1):face(v,w,d,'f',-w+2+i*(2*w-4)/nx,base,4,h-base,LOG*.95,.9,x,y)
        for f in'lr':
            for u in(-d+2,0,d-2):face(v,w,d,f,u,base,4,h-base,LOG*.95,.9,x,y)
        for f,L in(('f',2*w),('l',2*d),('r',2*d)):face(v,w,d,f,0,h-5,L,5,LOG*.95,1.,x,y)
def roof(v,w,d,h,r,axis='x',col=SHINGLE,o=8,x=0,y=0,seed=0,rows=5,stones=0,wall=WALL,gap=None,pw=8.):   # axis＝棟の向き。段に重ねた板か、かやの屋根
    q=np.random.RandomState(seed);L,D=(w,d) if axis=='x' else (d,w);T=(lambda a,b,z:(x+a,y+b,z)) if axis=='x' else (lambda a,b,z:(x+b,y+a,z));Z=lambda b:h+r*(1-abs(b)/D);n=max(3,int((2*L+2*o)/pw));e=1.7
    for s in(-1,1):                                                              # 妻の三角の壁
        v.quad(T(s*L,-D,h),T(s*L,D,h),T(s*L,0,h+r),T(s*L,0,h+r),wall*.96,(s,0,0) if axis=='x' else (0,s,0))
    for s in(-1,1):
        for j in range(rows):
            b0,b1=s*(D+o)*(1-j/rows),s*(D+o)*(1-(j+1)/rows)
            for i in range(n):
                if gap and gap==(s,j,i):continue
                a0=-L-o+i*(2*L+2*o)/n;a1=a0+(2*L+2*o)/n;u=(q.rand()-.5)*1.8;k=col*(.80+.30*q.rand());z0,z1=Z(b0)+e+1.3,Z(b1)+e+.2;m=(0,s*r,D) if axis=='x' else (s*r,0,D)
                v.quad(T(a0,b0+s*u,z0),T(a1,b0+s*u,z0),T(a1,b1,z1),T(a0,b1,z1),k,m);v.quad(T(a0,b0+s*u,z0-2.2),T(a1,b0+s*u,z0-2.2),T(a1,b0+s*u,z0),T(a0,b0+s*u,z0),k*.55,(0,s,0) if axis=='x' else (s,0,0))
    for s in(-1,1):
        for b in(-1,1):v.rod(T(s*(L+o),0,h+r+2),T(s*(L+o),b*(D+o),Z(D+o)+1.4),1.7,col=LOG*.9)
    v.rod(T(-L-o-2,0,h+r+3),T(L+o+2,0,h+r+3),2.6,col=LOG)
    for i in range(stones):a=-L+(i+.5)*2*L/stones+q.randn()*3;b=-(D)*(.35+.35*q.rand());t=T(a,b,Z(b)+4.4);v.egg(t,(4.6,4,3),STONE*(.9+.2*q.rand()),1,i)   # 屋根に載せた重しの石
def prop(v,x0,y0,x1,y1,z):v.rod((x0,y0,0),(x1,y1,z),2.8,2.4,LOG*1.05);v.egg((x0,y0-2,1),(5,4.5,3.2),STONE,1,int(x0)%7)
def chimney(v,x,y,z0,z1,r=8):
    q=np.random.RandomState(3)
    for j in range(int((z1-z0)/6)):
        for a in(-1,1):
            for b in(-1,1):v.egg((x+a*r*.5,y+b*r*.5,z0+j*6+3),(r*.66,r*.66,3.8),STONE*(.84+.24*q.rand()),1,j+a+b*2)
    v.box(x-r*.6,x+r*.6,y-r*.6,y+r*.6,z1-1,z1+.5,DARK*.4)
def lantern(v,x,y,z,on=True):v.box(x-3,x+3,y-3,y+3,z,z+8,LAMP if on else DARK*.7);v.box(x-3.8,x+3.8,y-3.8,y+3.8,z+8,z+9.6,DARK);v.box(x-3.6,x+3.6,y-3.6,y+3.6,z-1.2,z,DARK);v.rod((x,y,z+9),(x,y,z+13),.6,col=DARK)
N=(330,300,165,205)                                                              # 絵の枠と原点
def hang(v,x,y,z):v.rod((x,y,z+13),(x,y-9,z+13),1.2,col=LOG);lantern(v,x,y-8,z-1)      # 壁の腕木に吊るした灯り
def new(k,yaw):return V(N[0],N[1],k,N[2],N[3],yaw)
def house_a(k):                                                                  # 板ぶきの大きな家。右下を向く。屋根に重しの石、右の角につっかえ棒
    v=new(k,30);w,d,h=62,38,46;walls(v,w,d,h,WALL);roof(v,w,d,h,40,'x',seed=1,stones=4,gap=(-1,3,9));chimney(v,34,14,70,104);door(v,w,d,'f',6);window(v,w,d,'f',-36,17);window(v,w,d,'f',42,17);window(v,w,d,'l',0,18)
    prop(v,w+20,-d-14,w-1,-d,38);hang(v,24,-d,29);return v
def house_b(k):                                                                  # 2 階建ての細い家。妻をこちらへ向け、左下を向く。外の階段
    v=new(k,-28);w,d,h=36,44,78;walls(v,w,d,h,WALL*.96,nx=2);roof(v,w,d,h,40,'y',seed=2,wall=WALL*.96,rows=5);v.box(-w-2.4,w+2.4,-d-2.4,d,40,44,LOG)
    door(v,w,d,'f',-10);window(v,w,d,'f',19,16,14,14);window(v,w,d,'f',-13,52,14,15);window(v,w,d,'f',15,52,14,15);face(v,w,d,'f',0,90,11,11,DARK*.5,1.);window(v,w,d,'r',22,52)
    for i in range(9):v.box(w+1,w+17,-d+4+i*5.4,-d+9.4+i*5.4,i*4.5,i*4.5+2.6,PLANK*(.86+.03*(i%4)))
    v.rod((w+17,-d+5,0),(w+17,-d+5,16),1.6,col=LOG);v.rod((w+17,-d+50,0),(w+17,-d+50,54),1.8,col=LOG);v.rod((w+17,-d+5,16),(w+17,-d+50,54),1.4,col=LOG);v.box(w+1,w+18,-d+50,d,38,41,PLANK);hang(v,4,-d,28);return v
def house_c(k):                                                                  # かやぶきの低い家。間口が広く、ほぼ正面。片側に差しかけ小屋
    v=new(k,13);w,d,h=60,30,45;walls(v,w,d,h,WALL*1.02,nx=4);roof(v,w,d,h,34,'x',THATCH,o=6,seed=3,rows=7,wall=WALL,pw=6.);door(v,w,d,'f',-18,17,30);window(v,w,d,'f',16,16,15,14);window(v,w,d,'f',44,16,14,14)
    for x in(-w-26,-w-4):v.rod((x,-d+4,0),(x,-d+4,22),2.2,col=LOG)
    for i in range(6):v.quad((-w-30+i*5.3,-d-2,24),(-w-25+i*5.3,-d-2,24),(-w-25+i*5.3,d-8,34),(-w-30+i*5.3,d-8,34),SHINGLE*(.86+.05*(i%4)),(0,-.3,1))
    for j in range(4):[v.rod((-w-24+i*5.8+(j%2)*2,-d+2,4+j*5.4),(-w-24+i*5.8+(j%2)*2,d-14,4+j*5.4),3.1,col=LOG*(.9+.06*((i+j)%4))) for i in range(4)]
    prop(v,w+20,-d-12,w-1,-d,36);hang(v,-1,-d,29);return v
def house_d(k):                                                                  # 通りに沿って横を向いた、縁側のある家。ほぼ真横
    v=new(k,-56);w,d,h=58,32,44;walls(v,w,d,h,WALL*.94,nx=4);roof(v,w,d,h,34,'x',seed=5,stones=3,wall=WALL*.94);v.box(-w,w,-d-20,-d,0,7,PLANK*.9)
    for i in range(8):v.box(-w+i*2*w/8,-w+(i+1)*2*w/8-.6,-d-20,-d,7,8,PLANK*(.9+.04*(i%4)))
    for x in(-w+2,-18,18,w-2):v.rod((x,-d-18,7),(x,-d-18,37),2.2,col=LOG)
    for i in range(14):v.quad((-w-6+i*9.2,-d-26,36),(-w+3+i*9.2,-d-26,36),(-w+3+i*9.2,-d,46),(-w-6+i*9.2,-d,46),SHINGLE*(.84+.07*(i%4)),(0,-.3,1))
    door(v,w,d,'f',-8);window(v,w,d,'f',26,17);window(v,w,d,'f',-38,17);window(v,w,d,'r',0,17,18,16);chimney(v,30,12,66,94);lantern(v,14,-d-18,22);return v
def chapel(k):                                                                   # 小さな礼拝堂：石の壁・急な屋根・灯りの丸窓・小さな鐘。扉の横の棚は、見回りに分ける灯りの掛け場所
    v=V(360,340,k,185,235,-24);w,d,h=42,64,54;S=STONE*1.04;v.box(-w,w,-d,d,0,h,S);v.box(-w-3,w+3,-d-3,d+3,0,8,STONE*.8);q=np.random.RandomState(4)
    for f,L in(('f',2*w),('l',2*d),('r',2*d)):                                    # 石積みの目
        for j in range(6):
            for i in range(int(L/13)+1):
                u=-L/2+6+i*13+(j%2)*5
                if abs(u)<L/2-4:face(v,w,d,f,u,9+j*7.4,11.6,6.4,S*(.84+.28*q.rand()),.7)
    roof(v,w,d,h,58,'y',seed=7,rows=8,o=8,wall=S);v.quad((-w,-d-.9,h),(w,-d-.9,h),(0,-d-.9,h+56),(0,-d-.9,h+56),S*.96,(0,-1,0))
    t=np.linspace(0,2*math.pi,25)
    for r0,col,o in((15,DARK*.9,1.3),(12.4,LAMP*1.5,1.8)):[v.quad((0,-d-o,h+18),(math.cos(t[i])*r0,-d-o,h+18+math.sin(t[i])*r0),(math.cos(t[i+1])*r0,-d-o,h+18+math.sin(t[i+1])*r0),(0,-d-o,h+18),col,(0,-1,0)) for i in range(24)]
    for a in(0,60,120):b=math.radians(a);v.rod((-math.cos(b)*12.4,-d-2.4,h+18-math.sin(b)*12.4),(math.cos(b)*12.4,-d-2.4,h+18+math.sin(b)*12.4),1.,col=DARK)
    door(v,w,d,'f',0,26,38,bars=False);v.rod((0,-d-2,0),(0,-d-2,38),.7,col=DARK);v.box(-20,20,-d-16,-d,0,3.4,STONE);v.box(-17,17,-d-10,-d,3.4,6,STONE*1.05)
    for u in(-38,0,38):                                                           # 横の細長い窓
        for f in'lr':face(v,w,d,f,u,20,10,28,DARK*.9,1.2);face(v,w,d,f,u,22,6.5,24,LAMP*1.5,1.7);bar(v,w,d,f,u,33,7,1.4,DARK)
    for x in(-9,9):v.rod((x,-d+12,h+44),(x,-d+12,h+84),2.4,col=LOG)
    v.rod((-11,-d+12,h+78),(11,-d+12,h+78),2.,col=LOG);v.rod((0,-d+12,h+72),(0,-d+12,h+62),3,6.4,np.array([140,120,78.]))
    for s in(-1,1):v.quad((s*15,-d,h+80),(s*15,-d+24,h+80),(0,-d+24,h+96),(0,-d,h+96),SHINGLE,(s,0,1))
    v.quad((-13,-d+.5,h+81),(13,-d+.5,h+81),(0,-d+.5,h+94),(0,-d+.5,h+94),PLANK*.7,(0,-1,0))
    x0,y0=-w-24,-d-6;v.rod((x0-17,y0,0),(x0-17,y0,34),2,col=LOG);v.rod((x0+17,y0,0),(x0+17,y0,34),2,col=LOG);v.rod((x0-20,y0,33),(x0+20,y0,33),1.8,col=LOG)   # 灯りの掛け場所。残っているのは 1 つだけ
    for i,x in enumerate((-11,-3.6,3.8,11)):v.rod((x0+x,y0-1,32),(x0+x,y0-4,28),.8,col=DARK)
    lantern(v,x0+3.8,y0-4,15);prop(v,w+24,-d+18,w,-d+18,42);prop(v,w+24,d-26,w,d-26,42);return v
def woodpile(k):
    v=V(110,80,k,55,58,-20);q=np.random.RandomState(1)
    for j in range(5):
        for i in range(9-j//2):
            r=3.7+q.rand()*1.1;x=-32+i*8+(j%2)*4;v.rod((x,-10,4+j*6.8),(x,11,4+j*6.8),r,r,WOOD*(.72+.3*q.rand()))
    for x in(-37,38):v.rod((x,-6,0),(x,-6,40),2,col=LOG);v.rod((x,8,0),(x,8,40),2,col=LOG)
    return v
def chop(k):
    v=V(70,60,k,34,44);v.rod((0,0,0),(0,0,13),9,8.4,WOOD*.8);v.rod((3,-2,15),(20,-6,30),1.2,col=WOOD);v.quad((-3,-3,13),(5,-3,13),(6,-3,20),(-2,-3,20),ROCK*.8,(0,-1,0))
    for i,(x,y,a) in enumerate(((-20,-6,20),(20,-14,-30),(-12,-16,70),(24,4,10))):b=math.radians(a);v.rod((x-math.cos(b)*7,y-math.sin(b)*7,3),(x+math.cos(b)*7,y+math.sin(b)*7,3),3,2.8,WOOD*(.8+.06*i))
    return v
def clothes(k):
    v=V(150,90,k,75,72,12)
    for x in(-58,58):v.rod((x,0,0),(x*1.03,0,50),2.3,2,LOG);v.rod((x-9,0,46),(x+9,0,46),1.4,col=LOG)
    Z=lambda x:46-7*(1-(x/58)**2);[v.rod((x,0,Z(x)),(x+5.8,0,Z(x+5.8)),.6,col=ROPE,cap=False) for x in np.arange(-58,58,5.8)]
    for x0,x1,l,col in((-50,-28,30,LINEN),(-22,-6,20,INDIGO),(0,24,34,LINEN*.94),(30,48,24,OCHRE)):
        n=8
        for i in range(n):a,b=x0+(x1-x0)*i/n,x0+(x1-x0)*(i+1)/n;v.quad((a,0,Z(a)),(b,0,Z(b)),(b,-4+1.4*math.sin(b*.7),Z(b)-l),(a,-4+1.4*math.sin(a*.7),Z(a)-l),col*(1+.07*math.sin(a*.9)),(0,-1,.1))
    return v
def barricade(k):                                                                # 戸口をふさぐ、ひっくり返した机と板と樽
    v=V(130,80,k,65,58,14);v.box(-30,20,-3,1,2,30,PLANK);[v.rod((x,1,z),(x,20,z+2),2,col=LOG) for x in(-25,15) for z in(6,26)]
    v.rod((-44,-8,2),(30,-10,26),2.4,col=LOG);v.rod((-20,-12,24),(44,-9,3),2.4,col=LOG)
    for a,b,r0,r1 in((0,7,7.4,8.8),(7,14,8.8,8.8),(14,21,8.8,7.4)):v.rod((36,2,a),(36,2,b),r0,r1,PLANK*.86,False)
    v.rod((36,2,20.6),(36,2,20.9),7,7,PLANK);v.box(-54,-34,-8,8,0,15,PLANK*.8);return v
def cart(k):
    v=V(110,80,k,52,56,30);v.box(-24,24,-13,13,13,15,PLANK);[v.box(-24,24,y-1,y+1,15,24,PLANK*.9) for y in(-13,13)];v.box(-25,-23,-13,13,15,24,PLANK*.8)
    for y in(-16,16):
        t=np.linspace(0,2*math.pi,17);P=lambda i:(2+math.cos(t[i])*12,y,12+math.sin(t[i])*12);[v.rod(P(i),P(i+1),1.8,col=DARK,cap=False) for i in range(16)];[v.rod((2,y,12),P(i),1,col=LOG,cap=False) for i in range(0,16,3)]
    for y in(-9,9):v.rod((24,y,14),(50,y,4),1.6,col=LOG)
    for i,(x,y,r) in enumerate(((-12,-3,8),(4,3,9),(14,-5,7))):v.egg((x,y,19+r*.4),(r,r*.9,r*.7),LINEN*(.86+.07*i),None,i)
    return v
def shrine(k):                                                                   # 道ばたの、灯りを置く石の台
    v=V(50,70,k,25,56,-16);v.box(-9,9,-8,8,0,6,STONE*.9);v.box(-6,6,-5,5,6,24,STONE);v.box(-9,9,-8,8,24,27,STONE*1.05);lantern(v,0,0,28);v.egg((-12,-8,2),(4,4,3),STONE,1,1);return v
def sheet(vs,cols,rows,w,h,z,name):M.sheet(vs,cols,rows,w,h,z,name)
JOBS=dict(village_houses1=(lambda:[house_a(4),house_b(4)],2,1,1536,1024,.98),village_houses2=(lambda:[house_c(4),house_d(4)],2,1,1536,1024,.98),village_chapel=(lambda:[chapel(5)],1,1,1024,1024,.9),village_props=(lambda:[woodpile(6),clothes(6),barricade(6),cart(6),chop(6),shrine(6)],3,2,1536,1024,.72))
def job(n):f,c_,r,w,h,z=JOBS[n];sheet(f(),c_,r,w,h,z,n)
if __name__=='__main__':
    from multiprocessing import Pool
    with Pool(4) as p:p.map(job,JOBS)
