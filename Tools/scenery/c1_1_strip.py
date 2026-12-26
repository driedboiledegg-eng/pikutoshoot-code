# 1 章 1 面「砂浜」の背景をゲーム用に書き出す：幅 20×長さ 48 ユニット（640×1536）を 1 枚。上下がつながる
#   ★ 2026-12-26 描き直し：物を貼るのをやめ、海の底 → 砂 → 岩 → 草の丘を 1 つの高さの地図として描く（光・影・粒の細かさがそろう）
#     岩＝島の傾いた地層。同じ向きの板状の岩の帯が、海の中から砂の下をくぐって丘まで続く
#     水＝底を先に描き、深さの分だけ色を重ねる（浅い所は底の砂・石・海藻が見える）
#     草＝地面の色と、1 本ずつの葉。丘の光と影をそのまま受ける。人の物＝古い杭の列・舟だけ
#   透明度：海＝0.5 から小さいほど沖（岸からのドット数）／0.62〜0.98＝波が寄せる浜（岸からのドット数）／1＝そのほか
#   波は StageScenery.shader（layout.txt の sea）が動かす。出力 → Assets/Resources/Scenery/C1_Stage01/
import os,sys,math,uuid,numpy as np
from PIL import Image
from scipy import ndimage as nd
import c0_seal as s
from c0_strip import N,X,J,SY,W,H,M,OX,J0,JH,D,GY,HZ,L3,tl_
from c_ground import R,paste
import props
OUT=(sys.argv[1].rstrip('/')+'/') if len(sys.argv)>1 else R+'Assets/Resources/Scenery/C1_Stage01/';os.makedirs(OUT,exist_ok=True)
START=368;T=2*math.pi/H;U=X-OX;ss=lambda t:np.clip(t,0,1)**2*(3-2*np.clip(t,0,1))
s.MOON=np.array([1.16,1.07,.94]);s.AMB=np.array([.50,.55,.64])   # 朝：日は暖かく、影は青み
rs=np.random.RandomState(21)
# ── 高さ ──
shx=33+13*np.sin(SY*T*3+.9)+6*np.sin(SY*T*8+2)+(N(5,40,60,3)-.5)*20
d=shx-U                                                   # 0 より上が海（岸からのドット数）
z=np.where(d>0,-(1-np.exp(-np.maximum(d,0)/80))*25,np.minimum(-d,60)*.045)
z+=np.where(d>4,(N(13,34,40,3)-.5)*9*np.clip(d/40,0,1),0)
z+=1.5*ss((-d-25-(N(29,20,24,2)-.5)*16)/5)                # 満ち潮の跡の低い段
dn=178+9*np.sin(SY*T*4+2)+6*np.sin(SY*T*7)+(N(13,40,46,4,3.3)-.5)*46    # 丘のすそ
u=U-dn;hill=ss(u/40)*(13+(N(29,46,60,3,2.)-.5)*20)+ss((u-50)/60)*10
z=z+np.maximum(hill,0)
z+=(N(5,60,70,3,7.)-.5)*3
# 岩：平らな面を組み合わせた板状の石。全部の石が同じ向き（地層の傾き）
AN=math.radians(-24);ca,sa=math.cos(AN),math.sin(AN);rock=np.full((D,W),-99.);tone=np.zeros((D,W))
RN=N(41,5,7,2)-.5
def slab(x,sy,a,b,h,sd):
    q=np.random.RandomState(sd);yj=(sy%H+M)/GY;x+=OX;R_=int(max(a,b)*1.5)+4
    x0,x1=max(0,int(x-R_)),min(W,int(x+R_))
    if x1<=x0:return
    ds=((J[:,0]-yj+JH/2)%JH)-JH/2;rows=np.where(np.abs(ds)<R_*1.2)[0];sl=np.ix_(rows,range(x0,x1))
    dx=X[sl]-x;dy=ds[rows][:,None];p=(dx*ca+dy*sa)/a;r=(-dx*sa+dy*ca)/b;t=np.full(p.shape,1.)
    for k in range(7):
        g_=k*2*math.pi/7+q.rand()*.7;c=.82+q.rand()*.3;st=.55+q.rand()*.9;t=np.minimum(t,(c-(p*math.cos(g_)+r*math.sin(g_)))*st*2.2)
    t=t*h*np.clip(1-.16*r-.10*p,.6,1.4)+RN[sl];bz=z0[sl];cur=rock[sl];n=np.where(t>0,bz+t-1.2,-99.);m=n>cur;cur[m]=n[m];rock[sl]=cur;tt=tone[sl];tt[m]=(q.rand()-.5)*26;tone[sl]=tt
z0=z.copy()
for bi,(c,w,k) in enumerate(((120,30,1.),(430,20,.75),(655,34,1.05),(960,18,.7),(1190,32,1.),(1425,16,.65))):   # 地層の帯：海から丘へ、斜めに
    for i in range(int(150*k)):
        x=-200+rs.rand()*620;y=c+x*math.tan(AN)*GY*1.0+rs.randn()*w*.55;y+=0
        side=1. if x<10 else np.clip((x-165)/40,0,1) if x>150 else .0
        if 26<x<172:
            if rs.rand()>.16:continue
            a,b,h=7+rs.rand()*9,3+rs.rand()*3,1.6+rs.rand()*1.6              # 浜の真ん中は、砂から頭だけ出る
        else:a,b,h=9+rs.rand()*17,5+rs.rand()*7,(5+rs.rand()*13)*(.55+.45*side)*k
        slab(x,y,a,b,h,1000*bi+i)
for i in range(420):                                       # 小石：岩の近く・海の底・丘のすそ
    x=-200+rs.rand()*430 if i%3 else 176+rs.rand()*40;y=rs.rand()*H
    if 40<x<165 and rs.rand()<.8:continue
    q=1.8+rs.rand()**2*6;slab(x,y,q*1.3,q,q*.8,9000+i)
isr=rock>z+.15;z=np.where(isr,rock,z);z=np.where(isr,z,nd.gaussian_filter(z,(1.,.8)))
# 岩のすそに砂がたまる（いきなり生えて見えないように）
near=nd.gaussian_filter(isr*1.,(5,4));z=np.where(~isr,z+near*2.6*(d<2),z)
# ── 影と光 ──
sh=np.zeros((D,W))
for k in range(2,90,2):q=nd.shift(z,(s.ly*k,s.lx*k),order=0,mode='nearest');sh=np.maximum(sh,(q>z+s.lz*k+.5)*1.)
sh=nd.gaussian_filter(sh,.9);gy,gx=np.gradient(np.where(isr,z,nd.gaussian_filter(z,1.6)));nz=1/np.sqrt(gx**2+gy**2+1);dif=np.clip((gx*.56-gy*.40+.72)*nz,0,1.1)
occ=nd.gaussian_filter(z,(7,5))-z;occ=np.clip(occ*.05,0,.32)
# ── 色 ──
l=np.tile(tl_@L3,(10,3))[:JH];l=np.vstack([l[-J0:],l,l[:J0]])[:D,:W];l=l-l.mean()
big=N(29,70,90,3)-.5;rp=np.sin(((J-J0)*2*math.pi*150/JH+X*.05)+(N(5,46,50,2)-.5)*17);cal=ss((N(13,60,80,3)-.42)*5)
v=176+(np.sign(rp-.5)*2.6+rp*2.2)*cal+(N(41,4,5,2)-.5)*13+big*40+l*.10
warm=N(5,80,110,2,4.)[...,None];col=v[...,None]*(np.array([1.10,.985,.80])*warm+np.array([1.04,.975,.87])*(1-warm))
wet=np.round(ss((d+25+(N(29,20,24,2)-.5)*18)/13)*3)/3;col*=(1-wet*.23)[...,None];col+=wet[...,None]*np.array([0,2,3])
tide=ss(1-np.abs(d+29+(N(5,16,20,3)-.5)*26)/4.5)*(N(41,4,5,2)>.50);col=col*(1-tide[...,None]*.42)+np.array([66,62,46])*tide[...,None]*.42   # 打ち上げられた海藻の屑
peb=(N(41,2.6,3.2,1,9)>.90)&(N(13,20,26,2,5.)>.60);col[peb]*=.86;peb2=nd.shift(peb,(-1,-1),order=0)&~peb;col[peb2]*=1.10
bed=np.clip(d/12,0,1)[...,None];col=col*(1-bed)+(col*np.array([.96,1.,.98])+4)*bed
weed=(ss((N(13,26,40,3,6.)-.53)*9)*np.clip((d-12)/16,0,1))[...,None];col=col*(1-weed*.62)+np.array([58,80,62])*weed*.62
sv=(-(X*sa)+(J-J0)*ca)+z*1.7+(N(5,30,40,2)-.5)*9;band=np.floor((sv%13)/13*4)
rc=122+tone+l*.42+np.array([10,-8,3,-14])[band.astype(int)]+(N(41,5,6,2)-.5)*20;rcol=rc[...,None]*np.array([1.09,1.,.88]);
low=ss((6-z)/7)*(d>-34);rcol=rcol*(1-low[...,None]*.30)+np.array([40,50,38])*low[...,None]*.22            # 潮のかかる所は暗い
dust=(ss((nz-.80)*8)*ss((N(29,12,15,3)-.46)*6)*(d<-20))[...,None];rcol=rcol*(1-dust*.55)+col*dust*.55      # 平らな所に砂が積もる
col=np.where(isr[...,None],rcol,col)
# 草：丘の上ほど濃い。砂との境目はまだら
gn=N(13,30,38,4,1.5)-.5;gv=np.clip((u-10)/34+gn*2.6+(N(41,5,6,2,3)-.5)*.9,0,1)*(U>140);gv=np.where(isr,gv*np.clip((nz-.86)*7,0,1)*.7,gv)
dry=np.clip(.5+(N(29,44,56,3,8.)-.5)*3.2-np.clip((u-30)/160,-.2,.35),0,1)
gb=np.stack([82+dry*38,88+dry*24,56+dry*10],-1)*(1+(N(41,3,4,1,5)-.5)*.30)[...,None]
col=col*(1-gv[...,None]*.88)+gb*gv[...,None]*.88
lit=(.10+.74*dif)*(1-sh*.66)-occ;beam=np.round(N(41,80,130,2)*5)/5;lit=lit*(.86+.28*beam)
lit=np.where(d>6,lit*.6+.30,lit);lit=np.where(U>262,lit*(1-np.clip((U-262)/170,0,1)*.30),lit);lit=np.clip(lit,0,1)
top=np.dstack([s.light(np.clip(col,0,255),lit),np.where(d>0,np.maximum(-z,0),0),isr*1.,gv,lit])
# ── 画面へ写す（奥行き ×0.6・高さ ×0.8）──
im=np.zeros((H+M*2+140,W,7));xs=np.arange(W);sy=SY-z*HZ+M+60
for j in range(D-1):
    a=np.round(sy[j]).astype(int);n=np.maximum(np.round(sy[j+1]).astype(int)-a,1)
    for q in range(int(n.max())):yy=a+q;ok=(q<n)&(yy>=0)&(yy<im.shape[0]);im[yy[ok],xs[ok]]=top[j][ok]
im=im[60:60+H+M*2];HH=im.shape[0];dep=im[...,3];rk=im[...,4]>.5;gm=im[...,5];lt=im[...,6];im=im[...,:3].copy();s.W,s.H=W,HH
YY,XX=np.mgrid[0:HH,0:W];Yp=(YY-M)%H
def P(a):return a[(Yp).astype(int),XX]                     # 画面の座標で上下がつながるノイズ
SN=lambda i,sx,sy_,o=1,ox=0.:N(i,sx,sy_/GY,o,ox,XX+.5,Yp/H)
# ── 水：底の色に、深さの分だけ色を重ねる ──
sea=dep>.05
e1=np.abs(SN(5,15,11,2)-SN(29,17,12,2,3.));cau=np.clip(1-e1/.045,0,1)*np.exp(-dep/17)*np.clip(dep/2.5,0,1);bedc=im*(1+.42*cau)[...,None]
k=np.exp(-dep[...,None]*np.array([.066,.019,.015]));DEEP=np.array([54,122,140.]);wc=bedc*k+DEEP*(1-k);wc=wc*np.array([.97,1.02,1.05])
sky=np.clip((SN(41,20,3.4,2)-.66)*7,0,1)*np.clip(dep/14,0,1);wc=wc+sky[...,None]*np.array([14,18,18]);im=np.where(sea[...,None],wc,im)
rim=nd.binary_dilation(rk&~sea&(XX-OX<70),iterations=2)&sea&~(rk&~sea)&(SN(41,4,3,1)>.42);im[rim]=im[rim]*.55+np.array([186,202,194])*.45
def px(y,x,h=1,w_=1):return slice(max(0,int(y)),max(0,int(y)+h)),slice(max(0,int(x)+OX),max(0,int(x)+OX+w_))
def wrap(y):return [y+M+k*H for k in(-1,0,1) if -90<y+M+k*H<HH+90]
solid=np.zeros((HH,W),bool)
BN=SN(41,4,3,2)
def blob(x,y,a,b,m,k):                                     # 地面に落ちる影・湿り（ふちはまだら）
    y0,y1=max(0,int(y-b*2)),min(HH,int(y+b*2)+1)
    if y1<=y0:return
    sl=slice(y0,y1);r=np.hypot((XX[sl]-OX-x)/a,(YY[sl]-y)/b)+(BN[sl]-.5)*m;im[sl]*=np.where(r<1,k,1.)[...,None]
# ── 草の葉：1 本ずつ。手前の葉が上に重なる ──
def blades(seed,n,dens,Lr):
    q=np.random.RandomState(seed);x=q.rand(n)*W;y=q.rand(n)*H;yi=(y+M).astype(int);xi=x.astype(int);keep=(q.rand(n)<dens(gm[yi,xi],XX[yi,xi]-OX,yi))&~sea[yi,xi];x,y,yi,xi=x[keep],y[keep],yi[keep],xi[keep]
    m=len(x);L=Lr[0]+q.rand(m)*Lr[1];ln=(q.rand(m)-.42)*1.5;b=lt[yi,xi];dr=np.clip(N(29,44,56,3,8.,x,((y%H)/H))*3-1.1+q.rand(m)*.45,0,1)[:,None]
    c=(np.array([70,84,46])*(1-dr)+np.array([148,136,86])*dr)*(.52+.72*b)[:,None]*(.86+q.rand(m)*.28)[:,None]
    A=[]
    for k in(-1,0,1):
        for t in range(int(L.max())+1):
            f=t/L;ok=f<=1;py=np.round(y+M+k*H-t*.86).astype(int);pxx=np.round(x+ln*L*f*f*.9).astype(int);ok&=(py>=0)&(py<HH)&(pxx>=0)&(pxx<W);A.append(np.column_stack([py[ok],pxx[ok],(y+k*H)[ok],c[ok]*(.66+.52*f[ok])[:,None]]))
    return np.vstack(A)
def draw(A):A=A[np.argsort(A[:,2],kind='stable')];im[A[:,0].astype(int),A[:,1].astype(int)]=A[:,3:]
clump=lambda x,y:np.clip((N(41,9,11,2,2.,x+.5,((y-M)%H)/H)-.42)*4.5,0,1)
draw(np.vstack([blades(1,110000,lambda g,x,y:g*.85*(.35+.65*clump(x+OX,y)),(3,4)),blades(2,34000,lambda g,x,y:(g>.35)*clump(x+OX,y)**2*.7,(5,6)),blades(3,30000,lambda g,x,y:((g>.10)&(g<.6))*(clump(x+OX,y)>.75)*.8,(3,5))]))
# ── 人の物 ──
def posts(x0,x1,y0):                                       # 古い桟橋の杭の列：板は流され、数枚だけ残る
    q=np.random.RandomState(5);it=[]
    for i,x in enumerate(np.arange(x1,x0,-17)):
        for sd in(0,1):it.append((y0+sd*19+(i%2)*1.5-(x-x1)*.05,x+q.rand()*3+sd*3,int(8+q.rand()*7-(4 if x<0 else 0)),q.rand()-.5,i,sd))
    pl=[(1,-3,.0),(1,4,.1),(2,1,-.1),(4,2,.16)]
    for y in wrap(0):
        for i,o_,tl in pl:                                 # 残った渡し板
            x=x1-i*17+o_;Y=y+y0+9-(x-x1)*.05
            for t in range(-13,14):
                xx=x+t*tl+(t*.12);c=np.array([112,104,90])*(1+.12*((t+i)%7==0)-.0*t);im[px(Y+t+7,xx+3,1,5)]*=.84;im[px(Y+t-4,xx,1,5)]=c*np.array([1.02,1.,.96]);im[px(Y+t-4,xx+4)]=c*.62;im[px(Y+t-4,xx)]=c*1.16;solid[px(Y+t-4,xx,1,5)]=True
        for yy,x,h,tl,i,sd in sorted(it):
            Y=y+yy
            if not 20<Y<HH-6:continue
            blob(x+7,Y,8,2.4,.5,.80);blob(x+2,Y+1,5,2.4,.5,.86)
            for t in range(h):
                f=t/h;xx=x+tl*t*.35;w_=np.array([[122,112,96],[104,95,80],[84,76,64],[58,52,46]])*(.50+.5*min(1,(t+2)/6))
                if t<4:w_=w_*.8+np.array([44,54,40])*.2
                a=im[px(Y-t,xx,1,4)];a[:]=w_[:a.shape[1]];solid[px(Y-t,xx,1,4)]=True
            xx=x+tl*h*.35;im[px(Y-h-1,xx,2,4)]=[146,136,118];im[px(Y-h,xx+1,1,2)]=[108,98,82];solid[px(Y-h-1,xx,2,4)]=True
posts(-58,60,Q:=966)
def obj(n,w_,x,y0,f=0,sat=.40,k=.66,bury=5):               # 舟・流木：色を地面に寄せ、すそを砂に埋める
    a=s.art(n,w_,sat,.95,f);a[...,:3]=s.light(a[...,:3],np.full(a.shape[:2],k));h=a.shape[0];cu=np.arange(w_)
    cut=h-bury*(.55+.9*N(41,7,JH,2,x*.1,cu+.5,np.zeros(w_)+.2))*np.where(True,1,1)
    bot=np.array([np.max(np.where(a[:,i,3]>0)[0],initial=0) for i in cu]);cut=bot-bury*(.2+1.1*N(41,7,JH,2,x*.1,cu+.5,np.zeros(w_)+.2));a[...,3]=np.where(np.arange(h)[:,None]>cut[None,:],0,a[...,3])
    for y in wrap(y0):
        if not -5<y<HH+h:continue
        for i in range(w_):
            X_=int(x-w_/2+i)
            for t in range(int(h*.30)):                    # 影：右の奥へ
                yy=int(y-h+cut[i])+2-int(t*.35);im[px(yy,X_+int(t*.62)+3)]*=1.
        blob(x+w_*.10,y-h*.18,w_*.50,h*.30,.5,.72);paste(im,a,x+OX-w_/2,y-h)
        if 0<=y<HH:
            for i in range(w_):
                if a[...,3][:,i].any():
                    yy=int(y-h+cut[i])+1;im[px(yy,x-w_/2+i,1)]*=.72;im[px(yy+1,x-w_/2+i,2)]*=1.07
        m=np.zeros((HH,W),bool);q=np.ones((HH,W,3))*0;paste(q,np.dstack([np.ones_like(a[...,:3])*255,a[...,3]]),x+OX-w_/2,y-h);solid[q[...,0]>0]=True
def big(box,w_,x,y0,k,feet,bury=4,cut=.5):                                   # 見せ場の物（開発者が生成した絵 shore）。feet＝影の (x, 足元からの y, 横, 縦)。すそは砂に埋める
    a,_,_=props.pic('shore',box,w_,0,cut);a=a.copy();a[...,:3]=np.clip(a[...,:3]*np.asarray(k),0,255);h=a.shape[0];cu=np.arange(w_)
    bot=np.array([np.max(np.where(a[:,i,3]>0)[0],initial=0) for i in cu]);low=np.array([bot[max(0,i-9):i+10].max() for i in cu]);cut=bot-bury*(.2+1.1*N(41,7,JH,2,x*.1,cu+.5,np.zeros(w_)+.2))*(bot>=low-6);a[...,3]=np.where(np.arange(h)[:,None]>cut[None,:],0,a[...,3])
    for y in wrap(y0):
        if not -5<y<HH+h:continue
        for fx,fy,rx,ry in feet:blob(x+fx+3,y+fy,rx,ry,.5,.70);blob(x+fx+1,y+fy,rx*.8,ry*.7,.5,.82)
        paste(im,a,x+OX-w_/2,y-h);m=np.zeros((HH,W,3));paste(m,np.dstack([np.full(a.shape[:2]+(3,),255.),a[...,3]]),x+OX-w_/2,y-h);solid[m[...,0]>0]=True
        for i in cu[::1]:                                      # すそに砂が盛り上がる
            if a[:,i,3].any() and bot[i]>=low[i]-6 and 0<=y<HH:yy=int(y-h+cut[i])+1;im[px(yy,x-w_/2+i,1)]*=.74;im[px(yy+1,x-w_/2+i,2)]*=1.07
MORN=(1.01,1.02,.91)
big((0,0,.5,.59),126,162,566,MORN,((-30,-16,40,9),(14,-26,44,9),(44,-38,22,7)));big((.5,0,1,.59),112,166,884,MORN,((-34,-8,16,4),(0,-7,46,5),(38,-8,18,5)),3,0)                 # 網は、目の向こうの砂が透ける（cut=0）
big((0,.59,.5,1),84,150,1230,MORN,((-14,-7,34,7),(18,-6,28,7)));big((.5,.59,1,1),56,86,1010,MORN,((-14,-5,15,5),(14,-5,18,5)),3)
obj('drift',34,84,1330,1,.22,.60,3);obj('drift',38,86,770,0,.22,.60,3)
def foot(x,y0,an,n):                                       # 走って逃げた足跡：舟から丘へ
    for y in wrap(y0):
        for i in range(n):
            q=1 if i%2 else -1;a,b=y+math.sin(an+.12*math.sin(i*.5))*i*4.2+q*1.5,x+math.cos(an)*i*7-math.sin(an)*q*2
            if im[px(a,b)].size and not solid[px(a,b)].any():im[px(a,b,2,3)]*=.80;im[px(a+2,b,1,3)]*=1.06
foot(112,1196,-.55,10);foot(92,1050,-.6,9);foot(92,600,-.5,5);foot(76,560,-.62,13)
# ── 透明度（波の動く所）──
main,_=nd.label(~sea);ids=np.unique(main[:,OX+150]);land=np.isin(main,ids[ids>0])
sm=nd.gaussian_filter(np.where(XX-OX<np.round(nd.gaussian_filter1d((shx*0+shx)[np.clip(((Yp+M)/GY).astype(int)[:,0],0,D-1)],3,axis=0)[:, :]),1.,0.),1.)>.5
do=nd.distance_transform_edt(sm);di=nd.distance_transform_edt(~sm)
a=np.where(sm,np.clip(.5-do/77.5,.012,.5),np.where(di<16,.62+di/16*.36,1.));stone=(rk&(dep<1.2))|solid;a=np.where(~sea&sm,.63,a);a=np.where(stone,1.,a)
out=np.round(np.dstack([np.clip(im,0,255),a*255])[M:M+H]);Image.fromarray(out.astype('uint8')).save(OUT+'strip.png')
print('つなぎ目',round(float(np.abs(out[-1,:,:3]-out[0,:,:3]).mean()),1),'ふつうの隣の行',round(float(np.abs(np.diff(out[:80,:,:3],axis=0)).mean()),1))
open(OUT+'layout.txt','w').write(f'strip {W} {H} {START}\nlight 255 238 204 0.12\nfog 206 214 210 0.06\nsea\nnodepth\n')
SC=R+'Assets/Resources/Scenery/'
def meta(p,src):
    if len(sys.argv)<2 and not os.path.exists(p+'.meta'):t=open(src).read().split('\n',2)[2];open(p+'.meta','w').write(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n'+t)
meta(OUT[:-1],SC+'Stage0.meta')
for n in('layout.txt','strip.png'):meta(OUT+n,SC+'Stage0/'+n+'.meta')
v_=np.vstack([out,out])[...,:3].astype('uint8');I=Image.fromarray(v_);c=Image.new('RGB',(1420,970),(20,20,26));c.paste(I.crop((0,0,W,H)).resize((400,960)),(0,0))
for i,y in enumerate((760,150)):c.paste(I.crop((OX,y,OX+224,y+430)).resize((500,960),0),(408+i*506,0))
len(sys.argv)<2 and c.save(R+'ArtSource/work/c1_1/strip.png')
