# 0 章 1 面「封印跡」：生成に渡す下絵（同じカメラの立体）と、質感の見本
#   石柱 6 種（3 列×2 段）・小物 9 種（3 列×3 段）→ ArtSource/raw/seal/pose/
#   石柱は全部同じ縮尺で並べる（太さがそろうように）
import math,numpy as np
from PIL import Image,ImageDraw
from c_ground import R
import c_view as c
from c_view import V,ROCK,CLOTH,WOOD,DARK
O=R+'ArtSource/raw/seal/pose/';M=(255,0,255)
S=np.array([158,156,150.]);SD=S*.55;BONE=np.array([206,200,184.]);IRON=np.array([96,86,80.]);CORAL=np.array([196,190,178.])
def rnd(s):return np.random.RandomState(s)
def drum(v,p,q,r0,r1,n=12):   # 縦溝のある柱：丸い芯＋細い稜
    p,q=np.array(p,float),np.array(q,float);v.rod(p,q,r0,r1,S);w=(q-p)/np.linalg.norm(q-p);e1=np.cross(w,[0,1,.2]);e1/=np.linalg.norm(e1);e2=np.cross(w,e1)
    for i in range(n):a=i*2*math.pi/n+.13;d=math.cos(a)*e1+math.sin(a)*e2;v.rod(p+d*(r0-.2),q+d*(r1-.2),.75,.7,S*1.02,False)
def collar(v,p,r):   # 鉄の輪と、鎖をつなぐ環
    x,y,z=p;v.rod((x,y,z),(x,y,z+4),r+1.4,r+1.4,IRON)
    t=np.linspace(0,2*math.pi,13)
    for sx in(-1,1):
        for i in range(12):v.rod((x+sx*(r+3.6)+math.cos(t[i])*2.4,y-2,z+2+math.sin(t[i])*2.6),(x+sx*(r+3.6)+math.cos(t[i+1])*2.4,y-2,z+2+math.sin(t[i+1])*2.6),.7,col=IRON*1.1,cap=False)
def base(v,q,seed):
    v.box(-q-5,q+5,-q-5,q+5,-2,5,S*.94);v.rod((0,0,5),(0,0,9),q+3,q+2,S);r=rnd(seed)
    for i in range(3):a=2.7+r.rand()*3.4;k=2.4+r.rand()*3;v.egg((math.cos(a)*(q+9),math.sin(a)*(q+8),1),(k,k*.9,k*.7),S*.9,1,i)
def pillar(h,q,tilt,seed,cap):
    v=V(100,130,6,50,106);tp=(tilt*h/60,0,h);base(v,q,seed);drum(v,(0,0,9),tp,q,q*.93);collar(v,(tilt*h/60*.62,0,h*.62),q)
    if cap:v.rod((tp[0],0,h-1),(tp[0],0,h+5),q+2,q+4,S*1.03);v.box(tp[0]-q-4.5,tp[0]+q+4.5,-q-4.5,q+4.5,h+5,h+10,S*1.05)
    return v
def broken(h,q,seed):   # 折れた柱：斜めに欠けた上の面
    v=V(100,130,6,50,96);base(v,q,seed);drum(v,(0,0,9),(0,0,h),q,q*.96);r=rnd(seed);collar(v,(0,0,12),q)
    for i in range(6):a=i*1.05+r.rand()*.4;hh=3+(math.cos(a-.6)+1)*4.5;v.egg((math.cos(a)*q*.52,math.sin(a)*q*.52,h),(q*.42,q*.4,hh),S,1,i+seed)
    return v
def fallen():
    v=V(130,100,6,65,58);d=np.array([.9,-.42,0]);u=lambda t,z=11:(d[0]*t,d[1]*t,z)
    drum(v,u(-50),u(-16),10.5,10.5);drum(v,u(-10,10),u(22,10),10.5,10.3);drum(v,(38,2,9),(50,16,9),10,10)
    for i,(x,y,k) in enumerate(((-6,-14,4),(30,-24,5),(2,18,4),(14,-20,3),(54,-4,4))):v.egg((x,y,1),(k,k*.9,k*.7),S*.9,1,i)
    return v
def rock(k=6):
    v=V(90,70,k,45,46);v.egg((-6,2,6),(24,19,15),ROCK*.72,1,2);v.egg((19,-3,3),(14,12,9),ROCK*.72,1,4);v.egg((-26,-9,1),(9,8,6),ROCK*.72,1,6);r=rnd(3)
    f=lambda x,y:max([-9]+[c0+R2*math.sqrt(max(0,1-((x-a)/A)**2-((y-b)/B)**2)) for a,b,c0,A,B,R2 in((-6,2,6,24,19,15),(19,-3,3,14,12,9))])
    for cx,cy in((-16,-6),(4,-9),(20,-7),(-4,4)):   # フジツボの群れ（岩の表面に乗せる）
        for i in range(8):
            a=r.rand()*6.28;b=r.rand()**.6*6;x,y=cx+math.cos(a)*b,cy+math.sin(a)*b*.7;z=f(x,y)
            if z>2:v.rod((x,y,z-1),(x,y-.6,z+2.2),2,1.1,BONE*.95)
    return v
def slab():   # 岩棚のかけら：斜めに持ち上がり、手前に地層の面が見える
    v=V(104,76,6,52,52,yaw=-24);r=rnd(5);z=0
    out=[(-32,-17),(-20,-21),(-4,-18),(12,-22),(27,-15),(33,2),(24,15),(2,19),(-22,17),(-34,3)]
    for i,h in enumerate((6,2.5,7,2,6)):   # 層ごとに少しずつ欠ける
        sh=[1-.05*i-r.rand()*.13*(i>0) for _ in out];pt=[(x*k+i*1.6,y*k+i*.8) for (x,y),k in zip(out,sh)];zz=lambda x,z:z+x*.13+4;c_=ROCK*(.7 if i%2==0 else 1.04)
        for a in range(10):
            p,q=pt[a],pt[(a+1)%10];v.quad((*p,zz(p[0],z)),(*q,zz(q[0],z)),(*q,zz(q[0],z+h)),(*p,zz(p[0],z+h)),c_,(q[1]-p[1],p[0]-q[0],0));v.quad((0,0,zz(0,z+h)),(*p,zz(p[0],z+h)),(*q,zz(q[0],z+h)),(0,0,zz(0,z+h)),c_,(-.13,0,1))
        z+=h
    for i,(x,y,k) in enumerate(((-34,-20,5),(8,-29,4),(36,-14,5))):v.egg((x,y,1),(k,k*.9,k*.7),ROCK*.75,1,i)
    return v
def coral():
    v=V(64,60,6,32,46);r=rnd(8)
    def br(p,a,l,q,n):
        e=(p[0]+math.cos(a)*l*.62,p[1]+(r.rand()-.5)*l*.7,p[2]+abs(math.sin(a))*l);v.rod(p,e,q,q*.75,CORAL);
        if n:[br(e,a+s*(.35+r.rand()*.4),l*.72,q*.72,n-1) for s in(-1,1)]
    for a in(.9,1.45,2.1):br((0,0,2),a,14,2.9,2)
    v.egg((0,0,1),(9,8,4),ROCK*.8,1,1);return v
def drift():return c.drift(6)
def bones():   # 大きな魚の骨：横たわり、半分は砂に埋もれる
    v=V(110,64,6,55,38);v.rod((-34,0,4),(38,4,3),1.8,1.1,BONE)
    v.egg((-42,-1,5),(10,7,6),BONE);v.egg((-45,-5,8),(2.6,2,2),BONE*.4)
    for i in range(10):
        x=-28+i*6;h=15*math.sin((i+1.5)/12*math.pi)+4
        for sy in(-1,1):v.rod((x,i*.3,4),(x+4,sy*h*.75,h*.55+3),1.1,.8,BONE);v.rod((x+4,sy*h*.75,h*.55+3),(x+7,sy*h*.95,1),.8,.5,BONE)
    v.quad((38,4,3),(50,16,3),(46,5,3),(50,-8,3),BONE*.95,(0,0,1));return v
def shells():
    v=V(60,46,6,30,28)
    for x,y,q,a in((-13,2,9,.4),(11,-6,7,2.2),(8,12,5,1)):
        for i in range(9):t=a+(i-4)*.3;v.rod((x,y,1.2),(x+math.cos(t)*q,y+math.sin(t)*q,2.6),1,1.9,BONE*(.92+.08*(i%2)))
    for i in range(6):f=i/6;v.rod((-2+i*2.2,-14+i*.5,2.5),(0+i*2.2,-13.6+i*.5,2.5),4*(1-f)+.5,3.6*(1-f)+.4,BONE)
    return v
def anchor():
    v=V(96,72,6,48,42);p=lambda a,b,z=3:(a*.92-b*.3,a*.38+b*.92,z);v.rod(p(-34,0,3),p(28,0,9),2.6,2.4,IRON);v.rod(p(20,-15,8),p(20,15,8),2,2,WOOD*.7)
    t=np.linspace(-1.15,1.15,15);a=[p(-34+22*(1-math.cos(x)),24*math.sin(x),3) for x in t]
    for i in range(14):v.rod(a[i],a[i+1],2.6,col=IRON,cap=False)
    for e,q in((a[0],-1),(a[-1],1)):v.egg(e,(5.5,5,2.6),IRON,1,1)
    t=np.linspace(0,6.283,13)
    for i in range(12):v.rod(p(32+math.cos(t[i])*4.6,math.sin(t[i])*4.6,9),p(32+math.cos(t[i+1])*4.6,math.sin(t[i+1])*4.6,9),1,col=IRON,cap=False)
    return v
def rubble():
    v=V(84,60,6,42,38);drum(v,(-24,2,8),(-10,-5,8),9,9,10);v.box(6,24,-6,8,0,10,S*.95);v.box(12,28,-1,11,10,16,S*1.02)
    for i,(x,y,k) in enumerate(((-2,-14,4.5),(2,8,5),(30,-12,4),(-32,-10,3.5),(14,-15,3))):v.egg((x,y,1),(k,k*.9,k*.75),S*.9,1,i)
    return v
def shrine():   # 見回りの村人が置いた、小さな石の祠と供え物
    v=V(64,72,6,32,56,yaw=-18);v.box(-14,14,-11,11,0,5,ROCK*.9);v.box(-9,9,-7,7,5,23,ROCK);v.box(-5,5,-7.4,-6.6,8,19,ROCK*.35)
    A=(0,0,33)
    for a,b in(((-14,-12),(14,-12)),((14,-12),(14,12)),((14,12),(-14,12)),((-14,12),(-14,-12))):v.quad((a[0],a[1],22),(b[0],b[1],22),A,A,ROCK*.82,np.cross(np.array([b[0]-a[0],b[1]-a[1],0.]),np.array([-a[0],-a[1],11.])))
    v.rod((-6,-15,0),(-6,-15,3.5),2.6,3.4,WOOD*.8);v.rod((5,-15,0),(5,-15,6),1.6,1.3,CLOTH*.8)
    for i in range(4):v.rod((5,-15,6),(5+(i-1.5)*2.4,-15,13-abs(i-1.5)),.6,.5,ROCK*.8)
    return v
def sheet(fs,cols,w,h,fit,scale=None):
    rows=math.ceil(len(fs)/cols);o=Image.new('RGB',(w,h),M);cw,ch=w//cols,h//rows
    for i,f in enumerate(fs):
        v=f();p=c.pil(v.out());p=p.crop(p.getbbox());q=scale/v.k if scale else min(fit/p.width,fit/p.height);p=p.resize((round(p.width*q),round(p.height*q)),Image.LANCZOS);a=np.array(p);a[...,3]=np.where(a[...,3]>128,255,0);p=Image.fromarray(a)
        if p.width>cw-40 or p.height>ch-40:print('はみ出し',i,p.size,(cw,ch))
        o.paste(p,(cw//2+i%cols*cw-p.width//2,ch//2+i//cols*ch-p.height//2),p)
    return o
if __name__=='__main__':
    pl=sheet([lambda:pillar(74,10,9,3,True),lambda:pillar(96,10.5,11,4,True),lambda:pillar(86,10,-9,8,True),lambda:broken(30,11,5),lambda:broken(24,10.5,7),fallen],3,1536,1024,0,3.9);pl.save(O+'seal_v2_pillars_guide.png')
    pr=sheet([rock,slab,coral,drift,bones,shells,rubble,anchor,shrine],3,1536,1536,410);pr.save(O+'seal_v2_props_guide.png')
    # 質感の見本：今の絵を灰色寄りにして 1 枚に
    def ref(ns,cols,w,h,out):
        o=Image.new('RGB',(w,h),M);cw,ch=w//cols,h//math.ceil(len(ns)/cols)
        for i,n in enumerate(ns):
            a=np.array(Image.open(R+f'ArtSource/raw/seal/{n}.png').convert('RGB')).astype(float);bg=(a[...,0]-a[...,1]>45)&(a[...,2]-a[...,1]>45);l=(a@np.array([.3,.59,.11]))[...,None];q=.35 if 'pillar' in n or 'shrine' in n else .6;b=np.clip(l+(a-l)*q,0,255);p=Image.fromarray(np.dstack([b,np.where(bg,0,255)]).astype('uint8'));p=p.crop(p.getbbox());p.thumbnail((cw-40,ch-40),0);o.paste(p,(cw//2+i%cols*cw-p.width//2,ch//2+i//cols*ch-p.height//2),p)
        o.save(O+out)
    ref(['pillar_standing','pillar_fallen'],2,1536,768,'seal_v2_pillars_ref.png');ref(['barnacle_rock','driftwood','fish_skeleton','coral','shrine','pillar_fallen'],3,1536,1024,'seal_v2_props_ref.png')
    t=Image.new('RGB',(1560,1000),(40,40,48));t.paste(pl.resize((768,512)),(0,0));t.paste(pr.resize((770,770)),(785,0));t.paste(Image.open(O+'seal_v2_pillars_ref.png').resize((440,220)),(0,530));t.paste(Image.open(O+'seal_v2_props_ref.png').resize((330,220)),(445,530));t.save(R+'ArtSource/work/c0_1/guides.png')
