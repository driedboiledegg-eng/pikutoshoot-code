# 視点の決まり：斜め上からの平行なカメラ（地面の奥行き ×0.6、高さ ×0.8）。置き物を簡単な立体で組み、生成の下絵にする
#   座標：X 右、Y 奥、Z 上。長さは 32 ドット＝1 ユニット。光は左上の手前から
import math,sys,numpy as np
from PIL import Image,ImageDraw
GY,HZ=.6,.8;LT=np.array([-.52,-.38,.76]);LT=LT/np.linalg.norm(LT);np.seterr(all='ignore')
WOOD,DARK,LEAF,ROCK,CLOTH,GRASS,CAT=[np.array(c,float) for c in((158,126,84),(112,88,60),(108,136,66),(146,148,138),(208,200,176),(110,132,70),(120,84,50))]
class V:
    def __init__(s,w,h,k=8,ox=None,oy=None,yaw=0):
        c,q=math.cos(math.radians(yaw)),math.sin(math.radians(yaw));s.R=np.array([[c,q,0],[-q,c,0],[0,0,1.]])   # 行ベクトルに掛ける
          # ox,oy：地面の原点を置く所（ドット）
        s.k=k;s.w,s.h=w*k,h*k;s.ox=(w/2 if ox is None else ox)*k;s.oy=(h-10 if oy is None else oy)*k;s.c=np.zeros((s.h,s.w,4));s.z=np.full((s.h,s.w),-1e9)
    def pts(s,P,N,col):
        P=P.reshape(-1,3)@s.R;N=(np.broadcast_to(N,P.shape) if np.ndim(N)==1 else N.reshape(-1,3))@s.R;sx=(s.ox+P[:,0]*s.k).astype(int);sy=(s.oy-(P[:,1]*GY+P[:,2]*HZ)*s.k).astype(int);d=-P[:,1]*HZ+P[:,2]*GY
        ok=(sx>=0)&(sy>=0)&(sx<s.w)&(sy<s.h);sx,sy,d,N=sx[ok],sy[ok],d[ok],N[ok];o=np.argsort(d,kind='stable');sx,sy,d,N=sx[o],sy[o],d[o],N[o]
        b=np.zeros((s.h,s.w))-1e9;b[sy,sx]=d;q=np.zeros((s.h,s.w,3));q[sy,sx]=N;m=b>s.z;s.z[m]=b[m];l=np.clip(q@LT,0,1)*.78+.34;s.c[m,:3]=(col*l[...,None])[m];s.c[m,3]=255
    def quad(s,a,b,c,d,col,n=None):
        a,b,c,d=[np.array(p,float) for p in(a,b,c,d)];n=np.cross(b-a,d-a) if n is None else np.array(n,float);n=n/(np.linalg.norm(n)+1e-9)
        if (n@s.R)@np.array([0,-HZ,GY])<0:n=-n
        nu=int(max(np.linalg.norm(b-a),np.linalg.norm(c-d))*s.k*1.5)+2;nv=int(max(np.linalg.norm(d-a),np.linalg.norm(c-b))*s.k*1.5)+2
        u,v=np.meshgrid(np.linspace(0,1,nu),np.linspace(0,1,nv));u=u[...,None];v=v[...,None];s.pts((a*(1-u)+b*u)*(1-v)+(d*(1-u)+c*u)*v,n,col)
    def box(s,x0,x1,y0,y1,z0,z1,col):
        s.quad((x0,y0,z1),(x1,y0,z1),(x1,y1,z1),(x0,y1,z1),col,(0,0,1));s.quad((x0,y0,z0),(x1,y0,z0),(x1,y0,z1),(x0,y0,z1),col,(0,-1,0));s.quad((x0,y0,z0),(x0,y1,z0),(x0,y1,z1),(x0,y0,z1),col,(-1,0,0));s.quad((x1,y0,z0),(x1,y1,z0),(x1,y1,z1),(x1,y0,z1),col,(1,0,0))
    def rod(s,p,q,r0,r1=None,col=WOOD,cap=True):
        p,q=np.array(p,float),np.array(q,float);r1=r0 if r1 is None else r1;a=q-p;L=np.linalg.norm(a);a/=L;e=np.cross(a,[0,0,1] if abs(a[2])<.9 else [1,0,0]);e/=np.linalg.norm(e);f=np.cross(a,e)
        t,h=np.meshgrid(np.linspace(0,2*math.pi,int(max(r0,r1)*s.k*10)+12),np.linspace(0,1,int(L*s.k*1.5)+2));n=np.cos(t)[...,None]*e+np.sin(t)[...,None]*f;s.pts(p+a*(h*L)[...,None]+n*(r0+(r1-r0)*h)[...,None],n,col)
        if cap:
            for c,r,nn in((q,r1,a),(p,r0,-a)):
                t,h=np.meshgrid(np.linspace(0,2*math.pi,int(r*s.k*10)+12),np.linspace(0,1,int(r*s.k*1.6)+2));s.pts(c+(np.cos(t)[...,None]*e+np.sin(t)[...,None]*f)*(h*r)[...,None],nn,col*1.12)
    def egg(s,c,r,col,cut=None,seed=0):
        r=np.array(r,float);t,p=np.meshgrid(np.linspace(0,2*math.pi,int(max(r)*s.k*15)),np.linspace(-1.57,1.57,int(max(r)*s.k*9)));u=np.stack([np.cos(p)*np.cos(t),np.cos(p)*np.sin(t),np.sin(p)],-1);g=1+.07*np.sin(t*3+seed)+.05*np.sin(t*5+seed*2+p*2)
        q=np.sign(u)*np.abs(u)**(.75 if cut else 1);P=np.array(c)+q*r*g[...,None];n=u/r;n/=np.linalg.norm(n,axis=-1,keepdims=True);s.pts(P,n,col)
    def out(s,size=None,lines=True):
        a=s.c.copy()
        if lines:   # 面の境目に線（下絵で形が読めるように）
            z=np.where(s.z<-1e8,-999,s.z);e=np.zeros_like(z,bool);w=max(1,s.k//4)
            for dy,dx in((0,w),(w,0)):
                f=np.abs(z-np.roll(z,(dy,dx),(0,1)))>2.2;l=a[...,:3].mean(2);f|=(np.abs(l-np.roll(l,(dy,dx),(0,1)))>17)&(s.z>-1e8);e|=f
            e&=a[...,3]>0;a[e,:3]*=.38
        return a
def ground(v,r,col=(96,120,122)):
    t,h=np.meshgrid(np.linspace(0,2*math.pi,int(r*v.k*8)),np.linspace(0,1,int(r*v.k*1.5)));v.pts(np.stack([np.cos(t)*h*r,np.sin(t)*h*r,h*0-.3],-1),np.array([0,0,1.]),np.array(col,float))
def tower(k=8):
    v=V(116,176,k,58,142,yaw=-28);X,Y,Zf,Ze=24,21,46,90
    for x in(-X,X):
        for y in(Y,-Y):v.rod((x,y,0),(x,y,Ze+6),3.1,2.7)
    v.box(-X-7,X+7,-Y-6,Y+6,Zf,Zf+4,WOOD)
    for i in range(1,9):x=-X-7+i*(2*X+14)/9;v.box(x-.35,x+.35,-Y-6,Y+6,Zf+4,Zf+4.4,DARK)
    for z in(Zf+10,Zf+17):
        v.rod((-X-5,-Y-4,z),(X+5,-Y-4,z),1.2);v.rod((-X-5,Y+4,z),(X+5,Y+4,z),1.1)
        for sx in(-1,1):v.rod((sx*(X+5),-Y-4,z),(sx*(X+5),Y+4,z),1.1)
    for i in range(7):x=-X-5+i*(2*X+10)/6;v.rod((x,-Y-4,Zf+4),(x,-Y-4,Zf+18),1)
    for i in range(5):y=-Y-4+i*(2*Y+8)/4;[v.rod((sx*(X+5),y,Zf+4),(sx*(X+5),y,Zf+18),1) for sx in(-1,1)]
    v.rod((-X,-Y,4),(X,-Y,40),1.3,col=DARK);v.rod((X,-Y,4),(-X,-Y,40),1.3,col=DARK)
    for i in range(8):z=4+i*6;v.rod((X-14,-Y-12+i*.8,z),(X-3,-Y-12+i*.8,z),.9)
    v.rod((X-14,-Y-13,0),(X-14,-Y-6,54),1.2);v.rod((X-3,-Y-13,0),(X-3,-Y-6,54),1.2)
    a,b=X+9,Y+9;ap=(0,0,Ze+31);C_=[(-a,-b,Ze),(a,-b,Ze),(a,b,Ze),(-a,b,Ze)]
    for i in range(4):
        p,q=np.array(C_[i],float),np.array(C_[(i+1)%4],float);A=np.array(ap,float)
        for j in range(5):   # 葉ぶきの段
            f0,f1=j/5,(j+1)/5;d=np.array([0,0,1.6]);v.quad(A+(p-A)*f0+d,A+(q-A)*f0+d,A+(q-A)*f1,A+(p-A)*f1,LEAF,np.cross(q-p,A-p));v.quad(A+(p-A)*f1+d,A+(q-A)*f1+d,A+(q-A)*f1,A+(p-A)*f1,LEAF*.7)
    v.rod((0,0,Ze+29),(0,0,Ze+39),1.8,.6)
    v.quad((-13,-Y-7,Zf+2),(1,-Y-7,Zf+2),(1,-Y-7,18),(-13,-Y-7,18),LEAF*.86,(0,-1,0));v.quad((-9,-Y-7.4,36),(-6,-Y-7.4,45),(-3,-Y-7.4,36),(-6,-Y-7.4,25),CLOTH,(0,-1,0))
    for i,(x,y,r) in enumerate([(-34,-24,9),(-22,-32,6),(35,-27,8),(24,-34,5),(-38,-8,6),(39,-6,6)]):v.egg((x,y,1),(r,r*.9,r*.7),ROCK,1,i)
    return v
def tree(k=8):
    """生きた木を元にした見張り台：太い幹と枝が足場を抱え、葉の茂みが屋根になる。伐った柱は使わない"""
    v=V(124,180,k,62,146);r=np.random.RandomState(3);B=WOOD*.86;Z=50
    for a,l in((200,34),(245,30),(292,32),(338,36),(20,30),(150,30)):   # 根
        c,q=math.cos(math.radians(a)),math.sin(math.radians(a));v.rod((c*8,8+q*7,10),(c*l*.6,8+q*l*.55,3),6,4,B,False);v.rod((c*l*.6,8+q*l*.55,3),(c*l+3,8+q*l*.95,-1),4,1.2,B,False)
    v.rod((0,8,0),(-2,9,26),14,11,B,False);v.rod((-2,9,26),(1,10,Z+2),11,11.5,B,False)
    v.rod((1,10,Z),(-3,14,Z+36),9,7,B,False);v.rod((-3,14,Z+36),(4,16,Z+62),7,5,B,False)
    for x,y in((-31,-6),(30,-8),(-24,24),(26,22),(-9,-27)):v.rod((x*.18,9+y*.1,30),(x*.62,6+y*.5,42),5,4,B,False);v.rod((x*.62,6+y*.5,42),(x*.95,4+y*.9,Z),4,3,B,False)   # 足場を抱える枝
    for x0,y0,x1,y1,z in((-30,8,-33,14,42),(31,6,34,12,46)):v.rod((x0,y0,Z-3),(x1,y1,Z+24),3.4,2.6,B,False);v.rod((x1,y1,Z+24),(x1*.7,y1+4,Z+z+8),2.6,1.8,B,False)
    n=48;R=33;t=np.linspace(0,2*math.pi,n+1);P=lambda i,z,q=R:(math.cos(t[i])*q,2+math.sin(t[i])*q,z)
    for i in range(n):v.quad((0,2,Z+4),P(i,Z+4),P(i+1,Z+4),(0,2,Z+4),WOOD,(0,0,1));v.quad(P(i,Z),P(i+1,Z),P(i+1,Z+4),P(i,Z+4),WOOD*.9,(math.cos(t[i]),math.sin(t[i]),0))
    for x in range(-28,29,7):h=math.sqrt(R*R-x*x);v.box(x-.35,x+.35,2-h,2+h,Z+4,Z+4.4,DARK*.8)
    gap=range(38,42)
    for i in range(0,n,3):
        if i not in gap:v.rod(P(i,Z+3,R-1.5),P(i,Z+17,R-.5),1.3,.9,B)
    for i in range(n):
        if i not in gap:v.rod(P(i,Z+10+math.sin(i*1.3)*1.2,R-1),P(i+1,Z+10+math.sin(i*1.3+1.3)*1.2,R-1),1.1,col=B,cap=False);v.rod(P(i,Z+16,R-.6),P(i+1,Z+16,R-.6),1.3,col=B,cap=False)
    x=9
    for q in(x-5,x+5):v.rod((q,-R+1,Z+6),(q,-R-5,0),.8,col=CLOTH*.8)   # 縄ばしご
    for i in range(9):f=i/9;v.rod((x-5.5,-R-5+f*5.5,3+i*5.6),(x+5.5,-R-5+f*5.5,3+i*5.6),1.1)
    v.quad((-20,-R+4.6,Z+1),(-7,-R-.2,Z+1),(-7,-R-.2,Z-31),(-20,-R+4.6,Z-31),LEAF*.72,(0,-1,.1));v.quad((-16.6,-R+2.6,Z-14),(-13.5,-R+1.4,Z-5),(-10.4,-R+.4,Z-14),(-13.5,-R+1.4,Z-25),CLOTH,(0,-1,0))
    for i,(x,y,z,a,b,c) in enumerate([(2,24,Z+66,27,18,15),(-25,20,Z+54,18,14,11),(27,20,Z+56,19,14,12),(-12,17,Z+63,17,12,11),(15,16,Z+64,17,12,11),(3,26,Z+77,17,13,9)]):v.egg((x,y,z),(a,b,c),LEAF*(.94+.05*(i%3)),None,i*2)
    for i,(x,y,q) in enumerate([(-36,-16,7),(-27,-24,5),(34,-20,7)]):v.egg((x,y,1),(q,q*.9,q*.7),ROCK,1,i)
    return v
def boat(k=8,yaw=38,roll=9):
    v=V(128,104,k,64,62);T=np.linspace(-1,1,41);c,s_=math.cos(math.radians(yaw)),math.sin(math.radians(yaw));cr,sr=math.cos(math.radians(roll)),math.sin(math.radians(roll))
    def W(x,y,z):   # 舟の中の座標（長さ・幅・高さ）→ 世界。少し傾いて沈みかけ
        y,z=y*cr-z*sr,y*sr+z*cr;z=z+x*.05-3;return(x*c-y*s_,x*s_+y*c,z)
    w=lambda t:20*(1-abs(t)**2.6*(.42 if t<0 else 1))**.8 if abs(t)<1 else (20*.58**.8 if t<0 else 0);rim=lambda t:16+7*abs(t)**2.4
    for i in range(40):
        a,b=T[i],T[i+1]
        for sd in(-1,1):
            for j in range(3):   # 外板 3 枚
                g=lambda t,f:W(t*52*(1-.12*(1-f)*(t>0)),sd*w(t)*(.62+.38*f),2+(rim(t)-2)*f);f0,f1=j/3,(j+1)/3
                v.quad(g(a,f0),g(b,f0),g(b,f1),g(a,f1),WOOD*(.92-.07*(j%2)));
                if j:v.quad(g(a,f0),g(b,f0),W(b*52*(1-.12*(1-f0)*(b>0)),sd*w(b)*(.62+.38*f0),2+(rim(b)-2)*f0+.7),W(a*52*(1-.12*(1-f0)*(a>0)),sd*w(a)*(.62+.38*f0),2+(rim(a)-2)*f0+.7),DARK*.7)
        v.quad(W(a*50,-w(a)*.62,4),W(b*50,-w(b)*.62,4),W(b*50,w(b)*.62,4),W(a*50,w(a)*.62,4),DARK,(0,0,1))
        for sd in(-1,1):
            if w(a)+w(b)>1:v.rod(W(a*52,sd*w(a),rim(a)),W(b*52,sd*w(b),rim(b)),1.7,cap=False,col=WOOD*1.08)
    t=-.999;v.quad(W(-52,-w(t),rim(t)),W(-52,w(t),rim(t)),W(-50,w(t)*.62,2),W(-50,-w(t)*.62,2),WOOD*.9);v.rod(W(-52,-w(t),rim(t)),W(-52,w(t),rim(t)),1.7,col=WOOD*1.08)
    for x in(-30,-2,26):z=13;h=w(x/52)*.95;v.quad(W(x-4,-h,z),W(x+4,-h,z),W(x+4,h,z),W(x-4,h,z),WOOD*1.05,(0,0,1));v.quad(W(x-4,-h,z),W(x-4,h,z),W(x-4,h,z-2),W(x-4,-h,z-2),DARK)
    v.rod(W(51,0,14),W(54,0,31),2,1.6)
    return v
def drift(k=8):
    v=V(120,78,k,60,48);v.rod((-46,8,7),(44,-10,9),7,10);v.rod((-30,5,9),(-46,20,30),3.4,1.2);v.rod((-40,14,22),(-34,20,36),1.6,.7);v.rod((18,-4,14),(34,14,32),3,1.1);v.rod((29,9,26),(40,10,34),1.4,.6);v.rod((-44,8,6),(-56,-6,3),4,1.5);v.rod((-8,-2,6),(-14,-22,2),3,1.2);return v
def stack(k=8):
    v=V(60,62,k,30,48)
    for i,(x,y,z,r,h) in enumerate([(-15,-4,3,9,6),(15,-6,3,10,7),(0,2,5,17,8),(-1,1,15,13.5,5.5),(1,1,23.5,10.5,5),(-1,0,31,7.5,4),(0,0,37,4.6,3)]):v.egg((x,y,z),(r,r*.92,h),ROCK,1,i)
    return v
def stele(k=8):
    v=V(44,58,k,22,48,yaw=-20);v.box(-10,10,-4.5,4.5,0,35,ROCK);v.quad((-10,-4.5,35),(10,-4.5,35),(7,-4.5,40),(-7,-4.5,40),ROCK,(0,-1,0));v.box(-7,7,-4.5,4.5,35,40,ROCK)
    v.quad((0,-5,31),(5,-5,20),(0,-5,8),(-5,-5,20),ROCK*.72,(0,-1,0));v.quad((-.5,-5.3,31),(.5,-5.3,31),(.5,-5.3,8),(-.5,-5.3,8),ROCK*1.1,(0,-1,0));[v.egg((x,-6,0),(r,r,r*.6),ROCK,1,x) for x,r in((-12,5),(11,4))];return v
def post(k=8):
    v=V(32,46,k,16,38);v.rod((0,0,-3),(0,0,31),4.6,4.2);v.rod((0,0,19),(0,0,25),5.2,5.2,CLOTH,False);v.quad((2,-5.3,22),(5.4,-5,22),(7,-5.4,8),(4,-5.6,10),CLOTH*.95,(0,-1,.2));return v
def reeds(k=8,seed=2,n=26):
    v=V(68,78,k,34,66);r=np.random.RandomState(seed)
    for i in range(n):
        a,d=r.rand()*6.28,r.rand()**.5*9;x,y=math.cos(a)*d,math.sin(a)*d;h=34+r.rand()*30;ln=(x*.9+(r.rand()-.5)*12,y*1.3);p=(x,y,0);q=(x+ln[0]*.4,y+ln[1]*.4,h*.6);e=(x+ln[0]*1.3,y+ln[1]*1.3,h);col=GRASS*(.8+r.rand()*.4);v.rod(p,q,1.1,.9,col,False);v.rod(q,e,.9,.25,col,False)
        if i%5==0:v.rod(e,(e[0]+ln[0]*.12,e[1],e[2]+9),2,1.7,CAT)
    for i,(x,y,q) in enumerate([(-12,-6,5),(11,-8,6),(2,-11,4)]):v.egg((x,y,1),(q,q,q*.6),ROCK,1,i)
    return v
def step(k=8,i=0):
    v=V(44,32,k,22,20);v.egg((0,0,1),(14+i%2,13+(i%3)*.8,4.6),ROCK,1,i*2);return v
ALL=dict(tower=tower,boat=boat,drift=drift,stack=stack,stele=stele,post=post,reeds=reeds)
def pil(a):return Image.fromarray(np.clip(a,0,255).astype('uint8'))
def small(v,k=1):   # 32 ドットの絵にする
    a=v.out(lines=False);i=pil(a).resize((v.w//v.k*k,v.h//v.k*k),Image.BOX);q=np.array(i).astype(float);q[...,3]=np.where(q[...,3]>110,255,0);return q
if __name__=='__main__':
    import c_ground;S=c_ground.S+'bw/';o=Image.new('RGB',(1900,1250),(58,80,84));x=y=0
    for n,f in ALL.items():
        i=pil(f().out()).resize((lambda v:(v[0]//2,v[1]//2))((f(1).w*8,f(1).h*8)))
        if x+i.width>1900:x=0;y+=610
        o.paste(i,(x,y),i);x+=i.width
    o.save(S+'view.png')
