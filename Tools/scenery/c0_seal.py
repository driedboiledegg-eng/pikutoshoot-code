# 0 章 1 面「封印跡」の背景（1 ユニット 32 ドット。画面＝幅 7×高さ 15 ユニット）。形と広さの見本
#   地面は高さの地図（z）を 1 つのカメラ（奥行き ×0.6・高さ ×0.8）で画面へ写す。月の影も高さから計算する
#   出力 → ArtSource/work/c0_1/
import math,numpy as np
from PIL import Image,ImageDraw,ImageFont
from scipy import ndimage as nd
import c_ground as g
from c_ground import R,C,ramp,Nz,paste
import c_view as cv
O=R+'ArtSource/work/c0_1/';W,H=224,484;GY,HZ=.6,.8
PX,PY=112,288                          # 自機（紋様の真ん中）
D=int((H+90)/GY);j0=int(40/GY)         # 奥行きの長さ（上に 40 ドット余分）
X,J=np.meshgrid(np.arange(W)+.5,np.arange(D)+.5);SY=J*GY-40   # SY＝高さ 0 の時の画面の y
a1,a2,a3,a4=[Nz(i) for i in(5,13,29,41)]
cy=(PY+40)/GY;RX=80                    # 紋様の真ん中（奥行きの座標）と半径
# ── 高さ：両端の干上がった岩棚。段は 3 つ。真ん中は平ら
gs=lambda c,s,a:a*np.exp(-((SY-c)/s)**2)
wob=(a1.f(X/22,J/26,4)-.5)*34
wl=16+gs(60,55,34)+gs(405,42,26)+gs(-30,40,30)+wob;wr=15+gs(150,48,30)+gs(20,36,20)+gs(470,40,38)+wob*.9
e=np.maximum(wl-X,X-(W-wr))            # 0 より上が岩棚の中
z=np.zeros((D,W))
for t,h in((0,11),(15,13),(31,15)):z+=h*np.clip((e-t)/1.6,0,1)
z=nd.gaussian_filter(z,(1.2,1.0));rough=(a2.f(X/13,J/16,2)-.5);z+=np.where(e>2,rough*2.2,0)
r=np.hypot(X-PX,J-cy);disc=r<RX
z=np.where((r<RX+7)&(e<2),np.clip((RX+7-r)/2,0,1)*2.2,z)   # 紋様の石の台は少し高い
fl=lambda x:PY-20-(x-PX)*.30+(a1.f(np.asarray(x,float)/26,np.asarray(x,float)*0+7.7,3)-.5)*26   # 断層の線（画面の y）
UP,SL=11,12                            # 持ち上がった高さ・横のずれ
far=SY<fl(X);z=z+np.where(far&(e<2),UP,0)+np.where(far&(e>=2),UP*.7,0)
pool=lambda x,y,a,b:1-((X-x)/a)**2-((SY-y)/b)**2+(a3.f(X/9,J/12,3)-.5)*.9
PO=np.maximum.reduce([pool(170,98,30,15),pool(48,176,24,11),pool(56,452,34,15),pool(196,392,20,10)]);pw=(PO>.35)&(e<0)&(r>RX+12)
# ── 石柱（奥行きの順は後で並べる）：角度・高さ・半径・傾き
PIL=[(-100,74,10,(9,0)),(-52,96,10.5,(11,0)),(-12,30,11,(3,0)),(30,30,10,(-2,0)),(150,24,10.5,(-2,0)),(186,86,10,(-9,0))]   # 奥の半分は右へ、手前の半分は左へ傾く
pos=[(PX+math.cos(math.radians(a))*(RX+13),cy+math.sin(math.radians(a))*(RX+13)) for a,*_ in PIL]
pz=[UP if y*GY-40<float(fl(x)) else 0 for x,y in pos];pos=[(x+(SL*.6 if u else 0)+q,y) for (x,y),u,q in zip(pos,pz,(-6,2,0,0,0,11))]
zs=z.copy()
for (x,y),(_,h,q,_t) in zip(pos,PIL):zs=np.where(np.hypot(X-x,J-y)<q,h+z,zs)
# ── 影：光は左の手前から（右の奥へ伸びる）
lx,ly,lz=.52,-.38,.60;sh=np.zeros((D,W))
for s in range(2,130,2):
    dx,dy=lx*s,ly*s;q=nd.shift(zs,(dy,dx),order=0,mode='nearest');sh=np.maximum(sh,(q>zs+lz*s+.6)*1.)
sh=nd.gaussian_filter(sh,1.0)
# ── 色（夜の色は最後に掛ける。ここは昼の明るさ 0〜1）
def tex(p,w,box=None):
    i=Image.open(R+p).convert('RGB');i=i.crop(box) if box else i;h=round(i.height*w/i.width*GY);return np.array(i.resize((w,h),Image.BOX)).astype(float)
def tiled(t):h,w=t.shape[:2];return t[((J*GY).astype(int))%h,X.astype(int)%w]
st=tiled(tex('ArtSource/raw/seal/salt_ground.png',250));l=(st@np.array([.3,.59,.11]))
rip=np.sin((J*.6+X*.14+(a1.f(X/44,J/44,2)-.5)*52)/2.5);sand=a2.f(X/46+3,J/56,3)      # 砂：波の跡
base=122+(l-l.mean())*.5;sv=130+np.sign(rip-.35)*5+rip*4+(a4.f(X/5,J/6,2)-.5)*7
k=np.clip((sand-.44)*7+(a4.f(X/4,J/5,2)-.5)*1.6,0,1);k=np.where(e>0,0,k);v=base*(1-k)+sv*k
v+= (a3.f(X/60,J/80,3)-.5)*46                                       # 大きな塊の明るさ
v=np.where(e>1,108+np.clip(z,0,40)*.95+(l-l.mean())*.34+rough*30,v)  # 岩棚の上
gz=np.gradient(nd.gaussian_filter(z,.8));v+=np.clip((-gz[1]*0+gz[1]*1.0-gz[0]*.4)*9,-26,30)*(e>-3)
tl=np.zeros((D,W),bool)
for t_ in(5,17,31):tl|=(np.abs(z-t_-(a1.f(X/20,J/20,2)-.5)*3)<1.1)&(np.hypot(gz[0],gz[1])>.45)&(e>-2)
v=np.where(tl,np.maximum(v+34,150),v)
hue=np.array([.98,.99,.98])*(1-k[...,None])+np.array([1.09,1.0,.86])*k[...,None]
rock=e>0;hue[rock]=np.array([.96,1.0,.97])
col=v[...,None]*hue
# 封印の紋様：元の絵を真上から見た円として敷く（奥行きの座標のまま貼るので、同じ角度になる）
s=Image.open(R+'ArtSource/raw/seal/seal_circle.png').convert('RGB');q=np.array(s).astype(float);mg=(q[...,0]>170)&(q[...,2]>170)&(q[...,1]<110)
al=nd.binary_erosion(~mg,iterations=2);al=nd.binary_opening(al,iterations=3)
q=np.dstack([q*al[...,None],al*255.]);n=int(RX*2.36)
s=np.array(Image.fromarray(q.astype('uint8')).resize((n,int(n*q.shape[0]/q.shape[1])),Image.BOX)).astype(float);aa=s[...,3]/255;s=s[...,:3]/np.maximum(aa,.05)[...,None]
y0=int(cy-s.shape[0]/2);x0=int(PX-n/2);S0,A0=s.copy(),aa.copy();fm=far[y0:y0+s.shape[0],np.clip(np.arange(x0,x0+n),0,W-1)]
s=np.where(fm[...,None],np.roll(S0,SL,1),S0);aa=np.where(fm,np.roll(A0,SL,1),A0)
p=col[y0:y0+s.shape[0],x0:x0+n];sl=(s@np.array([.3,.59,.11]))[...,None]
cxs=max(0,-x0);t=np.clip(68+sl*.62+(s-sl)*.3,0,200);m=(aa>.55)[...,None];h_,w_=p.shape[:2];p[:]=np.where(m[:h_,:w_],t[:h_,:w_],p)
ck=np.zeros((D,W));cr_=np.random.RandomState(8)
def crack(x,y,an,L_,w0,dep=0):   # 折れ線で進み、先ほど細い。途中で枝分かれ
    a0=an;n=0
    while n<L_:
        an=a0+(cr_.rand()-.5)*1.9;st=4+cr_.randint(7)
        for _ in range(st):
            x+=math.cos(an)*.8;y+=math.sin(an)*1.2;w_=max(.55,w0*(1-n/L_));m=(np.abs(X-x)<w_)&(np.abs(J-y)<w_*1.2);ck[m]=1;n+=1
        if dep<1 and cr_.rand()<.3:crack(x,y,a0+(1 if cr_.rand()<.5 else -1)*(.7+cr_.rand()*.5),L_*.35,w0*.6,1)
G=lambda sy:(sy+40)/GY
for sx_,off,an,L_ in((66,-3,-1.95,75),(138,-3,-1.2,90),(40,3,1.5,60),(182,4,1.35,70)):crack(float(sx_),G(float(fl(sx_))+off),an,L_,1.5)   # 断層から
crack(30.,G(372.),.35,80,1.3);crack(200.,G(330.),2.7,60,1.2);crack(196.,G(40.),2.6,70,1.2)                                       # 岩棚のすそから
ck=(ck>0)&(e<0)&(r>RX*.62);lip=nd.shift(ck,(-2,-1),order=0)&~ck;col[lip]*=1.12;col[ck]*=.46
# 潮だまり：空の月明かりを映す
col[pw]=np.array([112,122,122]);rim=nd.binary_dilation(pw,iterations=2)&~pw;col[rim]*=1.14
deep=(PO>.75)&pw;col[deep]=np.array([90,100,102]);gl=pw&(np.abs(((SY*1.0+X*.2)%9)-4)<.6)&(a2(X/9,J/5)>.55);col[gl]=np.array([210,214,205])
# ── 光：月明かり（青白い）と陰（藍）。左上ほど明るい筋
MOON=np.array([.82,.98,1.13]);AMB=np.array([.27,.345,.49])
beam=np.clip((a4(((X-J*.55)/52),X*0+3.3)-.30)*2.2,0,1);beam=.45+.55*np.round(nd.gaussian_filter(beam,3)*5)/5
near=np.exp(-((r/150)**2));lit=np.clip(.10+.52*beam+.46*near,0,1)*(1-sh*.86)
lit=np.where(rock,lit*.62+.10,lit);LIT=lit
def light(c,L):return c*(AMB+(MOON-AMB)*np.asarray(L)[...,None])
top=light(col,lit)
# ── 画面へ写す（奥から手前へ。段差の所は岩の面になる）
def project():
    im=np.zeros((H+120,W,3));zz=np.zeros((H+120,W));xs=np.arange(W)
    sy=SY-z*HZ+60;drop=nd.gaussian_filter(-np.gradient(z,axis=0),(1.6,1.6))>.75   # 手前へ落ちる所＝岩の面
    for j in range(D-1):
        a=np.round(sy[j]).astype(int);b=np.round(sy[j+1]).astype(int);n=np.maximum(b-a,1);face=drop[j]
        for q in range(int(n.max())):
            yy=a+q;ok=(q<n)&(yy>=0)&(yy<H+120);f=face
            hb=((yy-60.)+xs*.16+(a1.f((xs+.5)/30,np.full(W,2.2),2)-.5)*12)%13;strat=np.where(hb<2.2,1.08,np.where(hb<7,.72,.54))
            c=np.where(f[:,None],top[j]*strat[:,None]*.82,top[j]);im[yy[ok],xs[ok]]=c[ok]
    return im[60:60+H]
im=project()
# ── 石柱（立体の下絵に、ざらつきとひびを足す）。鎖は柱から柱へ渡り、真ん中の 1 本が切れている
STONE=np.array([150,148,142.])
def pillar(h,q,tilt,seed):
    k=4;w,hh=74,int(h*HZ+54);v=cv.V(w,hh,k,w/2,hh-18);rnd=np.random.RandomState(seed)
    tp=(tilt[0]*h/60,tilt[1]*h/60,h)
    v.box(-q-5,q+5,-q-5,q+5,-2,5,STONE*.92);v.rod((0,0,5),(0,0,9),q+3,q+2,STONE)
    v.rod((0,0,9),tp,q,q*.93,STONE)
    if h>70:v.rod((tp[0],tp[1],h-9),(tp[0],tp[1],h),q+2.5,q+3,STONE*1.05)
    else:
        for i in range(3):a=rnd.rand()*6.28;v.egg((tp[0]+math.cos(a)*q*.45,tp[1]+math.sin(a)*q*.45,h),(q*.5,q*.45,3+rnd.rand()*5),STONE,1,i)
    v.rod((tp[0]*.62,tp[1]*.62,h*.62),(tp[0]*.67,tp[1]*.67,h*.62+4),q+1.2,q+1.2,STONE*.5)   # 鎖の留め輪
    for i in range(3):a=2.6+rnd.rand()*3.6;rr=2.5+rnd.rand()*3.5;v.egg((math.cos(a)*(q+9),math.sin(a)*(q+8),1),(rr,rr*.9,rr*.7),STONE*.9,1,i)
    a=v.out(lines=False);al=a[...,3:]/255;b=np.dstack([a[...,:3]*al,a[...,3:]]).reshape(hh,k,w,k,4).mean((1,3));t=np.maximum(b[...,3:]/255,.02);c=b[...,:3]/t
    xx,yy=np.meshgrid(np.arange(w)+.5,np.arange(hh)+.5);nz=a2.f(xx/4+seed*9,yy/6,3)-.5;cr=np.abs(a3.f(xx/9+seed*5,yy/15,2)-.5)<.022
    c=c*(1+nz[...,None]*.5);c[cr]*=.62;m=b[...,3]>120
    ht_=(hh-18-yy)/HZ;wob_=(a1.f(xx/9+seed,yy*0+1.5,2)-.5)*5
    for t_ in(24,40):c=np.where((np.abs(ht_+wob_-t_)<1.3)[...,None]&(ht_<h-10)[...,None],np.minimum(c+46,215),c)
    bn=(a3.f(xx/6+seed*3,yy/5,2)>.55)&(a4(xx/1.3,yy/1.3)>.38)&(ht_+wob_<22)&(ht_>1);c[bn]=np.minimum(c[bn]*.6+66,170);c[nd.shift(bn,(1,0),order=0)&~bn&(ht_<20)]*=.72
    lum=np.round((c@np.array([.3,.59,.11]))/12)*12;c=np.dstack([lum]*3)*np.array([1.,.99,.95]);out=light(c,np.clip(lum/175-.02,0,1))
    ed=m&~nd.binary_erosion(m);out[ed]*=.55
    return np.dstack([out,m*255.]),(w//2,hh-18),(tp[0]*.64,tp[1]*.64,h*.64)
from c_river import soft
def art(n,w,sat=.35,gain=1.,flip=0):   # 届いた絵を幅 w ドットへ。色を石の灰色に寄せる
    i=Image.open(R+f'ArtSource/work/c0_seal/{n}.png').convert('RGBA');i=i.transpose(0) if flip else i;p=np.array(i).astype(float);al=p[...,3:]/255;h=round(i.height*w/i.width)
    q=np.array(Image.fromarray(np.dstack([p[...,:3]*al,p[...,3:]]).astype('uint8')).resize((w,h),Image.BOX)).astype(float);t=np.maximum(q[...,3:]/255,.02);c=np.clip(q[...,:3]/t,0,255);l=(c@np.array([.3,.59,.11]))[...,None]
    return soft(np.dstack([np.clip((l+(c-l)*sat)*gain,0,255),np.where(q[...,3]>118,255.,0)]),.25)
# 柱ごとの絵：名前・幅・左右の反転・地面に付く点（幅と高さに対する割合）・鎖の輪の場所
ART=[('p_standing',58,0,(.5,.86),(.24,.34)),('p_leaning',72,0,(.42,.84),(.77,.40)),('p_stub',52,0,(.52,.80),(.88,.40)),('p_head',42,0,(.6,.74),(.25,.55)),('p_stub',50,1,(.48,.80),(.12,.40)),('p_leaning',64,1,(.72,.84),(.23,.40))]
def pillar_art(i):
    n,w,f,g_,c_=ART[i];a=art(n,w,.22,1.,f);h=a.shape[0];lb,k=nd.label(a[...,3]>0,np.ones((3,3)));z_=nd.sum(a[...,3]>0,lb,range(k+1));a[...,3]*=(z_>40)[lb]   # 離れた細かい破片は消す
    c=a[...,:3];md=np.dstack([nd.median_filter(c[...,q],3) for q in range(3)]);yy=(np.arange(h)/h)[:,None];dn=np.clip((yy-.42)/.35,0,1);c=c*(1-dn[...,None]*.75)+md*dn[...,None]*.75   # 足元ほど細かさを抑える
    l=c@np.array([.3,.59,.11]);xx=np.arange(w)/w;L=np.clip(.36+(l-60)/210,0,1)*(1.08-.26*xx[None,:])*(1-.16*dn);c=(l.mean()+(c-l.mean())*(1-.35*dn[...,None]))*(1-.02*dn[...,None])
    a[...,:3]=light(c*1.04+6,np.clip(L,0,1));m=a[...,3]>0;ed=m&~nd.binary_erosion(m);a[ed,:3]*=.6
    return a,(g_[0]*w,g_[1]*h),(c_[0]*w,c_[1]*h)
def chain(im,ps,seed=0,lay=False):   # 鎖：太い輪と細い輪を交互に
    ps=np.array(ps,float);d=np.r_[0,np.cumsum(np.hypot(*np.diff(ps,axis=0).T))];n=int(d[-1]/4)
    for i in range(n+1):
        x=np.interp(i*4,d,ps[:,0]);y=np.interp(i*4,d,ps[:,1]);xi,yi=int(round(x)),int(round(y))
        if not(2<xi<W-3 and 2<yi<H-3):continue
        if lay:im[yi+2,xi-1:xi+3]*=.55
        if i%2:im[yi-1:yi+2,xi-2:xi+3]=[27,31,44];im[yi-1,xi-1:xi+2]=[122,142,168];im[yi,xi-1:xi+2]=[60,72,96]
        else:im[yi-1:yi+2,xi-1:xi+1]=[36,42,58];im[yi-1,xi-1]=[98,116,144]
scr=lambda x,y,h=0:(x,y*GY-40-h*HZ)
def sag(p,q,s,n=40):t=np.linspace(0,1,n)[:,None];p,q=np.array(p),np.array(q);c=p*(1-t)+q*t;c[:,1]+=(4*t*(1-t)*s)[:,0];return c
def props(im,ch=True):
    P=[pillar_art(i) for i in range(6)];anc=[]
    for i,((x,y),(a,o,t)) in enumerate(zip(pos,P)):u,v_=scr(x,y,pz[i]);anc.append((u-o[0]+t[0],v_-o[1]+t[1]))
    order=sorted(range(6),key=lambda i:pos[i][1]);hang=[(5,0,20),(0,1,16),(1,2,12),(5,4,10)]
    def lay():
        for i,e_ in((1,(16,-10)),(5,(-22,4)),(3,(26,16))):   # 真ん中へ伸びて、切れた鎖（床に落ちている）
            x,y=pos[i];q=np.array(scr(x,y,pz[i]));c=np.array([PX+e_[0],PY+e_[1]]);t=np.linspace(0,1,50)[:,None];pt=q*(1-t)+c*t;pt[:,0]+=np.sin(t[:,0]*7+i)*5;pt[:,1]+=np.cos(t[:,0]*5+i)*3;chain(im,pt[6:],i,True)
    lay()
    for i in order:
        a,o,_=P[i];x,y=scr(*pos[i],pz[i]);w_=a.shape[1];ya,xa=np.mgrid[0:H,0:W];im[np.hypot((xa-x-5)/(w_*.56),(ya-y-2)/(w_*.26))<1]*=.62;paste(im,a,x-o[0],y-o[1])
        for p,q,s in hang:
            if max(pos[p][1],pos[q][1])==pos[i][1]:chain(im,sag(anc[p],anc[q],s))
    return im
def small(im):   # 小物（2026-12-26 に届いた絵）。色を夜へ
    def o(n,w,x,y,f=0,k=.72,sat=.4):
        a=art(n,w,sat,.95,f);h=a.shape[0];a[...,:3]=light(a[...,:3],np.full(a.shape[:2],k))
        yy,xx=np.mgrid[0:H,0:W];m=np.hypot((xx-x-3)/(w*.5),(yy-y+3)/(w*.17+1))<1;im[m]*=.66;paste(im,a,x-w/2,y-h)
    for q in PROPS:o(*q)
    return im
PROPS=[('anchor',38,176,60),('shrine',27,62,74),('coral',20,40,112),('rock',42,16,136),('rock',38,206,200,1),('coral',17,184,182,1),('drift',42,62,200),('shells',14,150,132),('rubble',30,54,372),('bones',34,164,430),('slab',48,24,448),('coral',18,206,446,1),('shells',12,86,410,1)]
def glow(im,x,y,r,c,a):
    yy,xx=np.mgrid[0:H,0:W];d=np.hypot(xx-x,(yy-y)/.75)/r;f=np.round(np.clip(1-d,0,1)**1.6*7)/7*a;im+= (np.array(c)*(.35+im/255)-im*.0)*f[...,None]*.8
def villager(im,x,y,s=1.,flip=1):   # 仮の敵：蓑と竿の灯り（大きさと光だけを見る）
    h,w=int(38*s),int(28*s);yy,xx=np.mgrid[0:h,0:w];u=(xx+.5-w/2)/(w/2);t=(yy+.5)/h;wd=.30+.62*np.clip(t,0,1)**.8;m=(np.abs(u)<wd+(a1(xx/2.2,yy/9)-.5)*.16)&(t>.04)
    q=1.6-u*flip*-1.1-t*.9+(a2(xx/1.6,yy/6)-.5)*2.6;c=ramp([0x17151d,0x2b2628,0x453b33,0x65553f,0x86704d],q);ed=m&~nd.binary_erosion(m);c[ed]=[16,14,22]
    glow(im,x+20*s*flip,y-24*s,64*s,(255,178,92),.55);yy2,xx2=np.mgrid[0:H,0:W];im[np.hypot((xx2-x)/(w*.5),(yy2-y)/(w*.16))<1]*=.55
    paste(im,np.dstack([c,m*255.]),x-w/2,y-h);px=int(x+20*s*flip);a=np.array([x+3*flip,y-h*.62]);b=np.array([px,y-h*1.04])
    for i in np.linspace(0,1,30):p=a*(1-i)+b*i;im[int(p[1]),int(p[0])]=[92,70,44]
    ly=int(y-h*1.04);im[ly:ly+5,px]=[70,56,40];im[ly+5:ly+13,px-3:px+4]=[46,32,26];im[ly+6:ly+12,px-2:px+3]=[255,190,96];im[ly+7:ly+11,px-1:px+2]=[255,236,178]
def hero(im,stick=True):
    s=g.slime(1);yy,xx=np.mgrid[0:H,0:W];im[np.hypot((xx-PX)/14,(yy-PY-5)/4.5)<1]*=.55;paste(im,s,PX-14,PY-13)
if __name__=='__main__':
    b=props(small(im.copy()));bg=np.clip(b,0,255);Image.fromarray(bg.astype('uint8')).save(O+'bg.png')
    f=b.copy();ps=[(143,226,1),(163,284,1),(146,345,1),(78,345,-1),(61,284,-1)]
    villager(f,120,60,1.)
    for x,y,fl in ps[:2]+[ps[4]]:villager(f,x,y,1.,fl)
    hero(f)
    for x,y,fl in ps[2:4]:villager(f,x,y,1.,fl)
    f=np.clip(f,0,255)
    fig=b.copy();hero(fig);fig=np.clip(fig,0,255);K=3;v2=Image.open(O+'check_v2.png');F=ImageFont.truetype('/System/Library/Fonts/ヒラギノ角ゴシック W6.ttc',26)
    old=v2.crop((W*K+20,56,W*K*2+20,56+H*K));gr=np.dstack([f@np.array([.3,.59,.11])]*3);Image.fromarray(gr.astype('uint8')).resize((W*2,H*2),0).save(O+'gray.png');o=Image.new('RGB',(W*K*3+40,H*K+56),(20,20,28));d=ImageDraw.Draw(o)
    for i,(n,a) in enumerate((('前の見本（柱も小物も仮）',np.array(old.resize((W,H),0))),('今回：前の柱と、新しい小物',fig),('囲まれる場面（敵は仮）',f))):x=i*(W*K+20);o.paste(Image.fromarray(a.astype('uint8')).resize((W*K,H*K),0),(x,56));d.text((x+8,10),n,font=F,fill=(235,235,245))
    o.save(O+'check_v3.png');print(o.size,'平均の明るさ',gr.mean()/255)
