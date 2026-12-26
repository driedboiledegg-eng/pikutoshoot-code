# 1 章 5 面「村の畑」の背景：幅 20×長さ 48 ユニット（640×1536）を 1 枚。上下がつながる
#   進む順（下から上）：畝の野菜 → 地震のずれ（畝も道も、線の先が横へずれている）→ 実った麦 → 刈りかけの畑・干し草
#   描き方は 4 面（c1_4_strip.py）と同じ筆・同じ日差し。木漏れ日の代わりに、雲の影がゆっくりした帯で落ちる
#   使い方：python3 c1_5_strip.py [出力フォルダー]（無ければ Assets/Resources/Scenery/C1_Stage05/）
import os,sys,math,numpy as np
from PIL import Image
from scipy import ndimage as nd
import c0_seal as s,land,softtree as T_,c_view
from c0_strip import N,X,J,SY,W,H,M,OX,J0,JH,D,GY,HZ,L3,tl_
from land import ss
from c_ground import R
import c1_5_guides as G_
OUT=(sys.argv[1].rstrip('/')+'/') if len(sys.argv)>1 else R+'Assets/Resources/Scenery/C1_Stage05/';os.makedirs(OUT,exist_ok=True);START=368;T=2*math.pi/H;U=X-OX
s.MOON=np.array([1.21,1.14,.97]);s.AMB=np.array([.39,.44,.46])
# ── 地震のずれ：斜めの線の先（上）だけ、横へずれている。先へ行くほど元の並びに戻る ──
FY,SH=690,38
fy=lambda x:FY-(x-112)*.20+7*np.sin(x*.045)+4*np.sin(x*.13+1)
def slip(x,y):d=(fy(x)-y)%H;return SH*np.exp(-d/190)*(d<H*.8)
V=U-slip(U,SY);fd=(fy(U)-SY)%H                                        # V＝ずれる前の横の位置
tcv=lambda y:112+7*np.sin(y*T*2+.6)+4*np.sin(y*T*5+2)
half=34+3*np.sin(SY*T*3+1);td=np.abs(V-tcv(SY))-half+(N(13,15,16,3,2.)-.5)*15;tr=np.clip(.5-td/6,0,1)
# ── 畑の区切り：(種類, 上の y, 下の y)。間は草の生えた土手（あぜ） ──
PL=[('veg',590,1290),('wheat',70,560),('stub',-216,40)];PR=[('wheat',800,1240),('stub',150,768),('veg',-266,120)]
def edge(x,y):o=np.where(x>112,1,-1);return y+np.abs(x-112)*(.10*o-.02)+4*np.sin(x*.05+y)                     # 区切りの線は少し斜め
def field(x,y,kind,pad=0.):                                          # その種類の畑の、縁からの深さ（0 より上が中）
    v=x-slip(x,y);side=np.abs(v-tcv(y))-half_(y)-13;r=np.full(np.shape(x),-99.)
    for o,P in((-1,PL),(1,PR)):
        for k,a,b in P:
            if k!=kind:continue
            for w in(-H,0,H):r=np.maximum(r,np.where((x>112)==(o>0),np.minimum(np.minimum(y-w-edge(x,a)-7,edge(x,b)-7-(y-w))/GY,side),-99.))
    return r-pad
half_=lambda y:34+3*np.sin(y*T*3+1)
jag=(N(41,7,9,2)-.5)*7;F={k:field(U,SY,k)+jag for k in('veg','wheat','stub')};fi={k:np.clip(F[k]/5+.5,0,1) for k in F};fa=np.maximum.reduce(list(fi.values()))
# ── 高さ ──
z=(N(5,46,56,3,7.)-.5)*4+(N(41,14,16,2)-.5)*1.4-nd.gaussian_filter(tr,3)*3+(1-fa)*(1-tr)*4.5
RV,RS=27.,13.;rowv=np.cos(2*math.pi*(V-112)/RV);rows=np.cos(2*math.pi*(V-112)/RS);z+=fi['veg']*rowv*2.4+fi['stub']*rows*1.0
rut=np.zeros((D,W))
for o in(-13,13):rut=np.maximum(rut,np.exp(-((V-tcv(SY)-o-(N(13,30,60,2,o)-.5)*5)/2.6)**2))
rut=rut*np.clip((N(29,60,50,2,3.)-.28)*5,0,1)*tr;z-=rut*1.5
near=np.clip(1-np.maximum(0,np.abs(U-112)-170)/60,0,1);z+=6*np.exp(-fd/60)*near                       # 線の先は少し持ち上がる
q=((SY-fy(U)+H/2)%H)-H/2;w=(3.6+5*(N(13,18,JH,2,3.,jn=np.zeros_like(J)+.3)-.4))*near;gap=np.clip((np.maximum(w,0)-np.abs(q-2))/2.4,0,1);gap=nd.gaussian_filter(gap,(.6,1.6));gap=np.where(gap<.06,0,gap);hole=gap>.10;z-=gap*14
z,isr,tone,rh=land.rocks(z,np.full((D,W),-30.),(),hole|(tr>.25)|(fa>.4),side=0,seed=40,small=300)
# ── 影・光 ──
tall=z+nd.gaussian_filter((F['wheat']>0)*15.,1);sh=np.zeros((D,W))
for k in range(2,60,2):t_=nd.shift(tall,(s.ly*k,s.lx*k),order=0,mode='nearest');sh=np.maximum(sh,(t_>z+s.lz*k+.5)*1.)
sh=nd.gaussian_filter(sh,.8)*(F['wheat']<0);zs=np.where(isr|hole,z,nd.gaussian_filter(z,1.2));gy,gx=np.gradient(zs);nz=1/np.sqrt(gx**2+gy**2+1);dif=np.clip((gx*.56-gy*.40+.72)*nz,0,1.12);occ=np.clip((nd.gaussian_filter(z,(7,5))-z)*.045,0,.32)
cloud=lambda x=None,jn=None:np.clip((N(29,150,190,3,2.,x,jn)-.53)*9,0,1);cl=cloud()
# ── 色 ──
l=np.tile(tl_@L3,(10,3))[:JH];l=np.vstack([l[-J0:],l,l[:J0]])[:D,:W];l=l-l.mean();big=N(29,60,76,3)-.5;f1=N(41,3,3.6,2)-.5;clod=N(13,6,7,2,5.)-.5
v=148+big*24+f1*22+l*.16;col=v[...,None]*np.array([1.05,.93,.77])
soil=(104+big*22+f1*24+clod*34)[...,None]*np.array([1.10,.86,.66]);furrow=(fi['veg']*np.clip(-rowv,0,1)*.26+fi['stub']*np.clip(-rows,0,1)*.12);soil=soil*(1-furrow[...,None])
drys=(126+big*22+f1*26+clod*22)[...,None]*np.array([1.10,.90,.64]);soil=soil*(1-fi['stub'][...,None])+drys*fi['stub'][...,None];col=col*(1-fa[...,None])+soil*fa[...,None]
gm=np.clip(.62+(N(13,20,24,3,8.)-.5)*1.3,.25,.92)*(1-tr*.97)*(1-fa);gm+=fi['veg']*np.clip((N(41,9,11,2,3.)-.62)*5,0,.35);gm=np.where(isr|hole,0,gm);mid=np.exp(-((V-tcv(SY))/7)**2)*tr*np.clip((N(5,16,30,2,1.)-.42)*4,0,.55);gm=np.maximum(gm,mid*(1-rut))       # あぜの草・わだちの間に残る草
gc=np.stack([106+f1*32+big*26,122+f1*38+big*28,60+f1*20+big*10],-1);col=col*(1-gm[...,None]*.9)+gc*gm[...,None]*.9;col*=(1-.20*rut)[...,None]
st=(N(41,2.7,3.4,1,9)>.80)&(fi['stub']>.5)&~hole;col[st]=np.array([176,142,82])*(.86+.5*f1[st])[:,None]                                                                # 落ちた麦わら
col=land.rockcol(col,isr,tone,l,z,nz,(1.02,1.,.90),122.,.45)
dk=np.clip(-z/14,0,1)[...,None];col=np.where((gap>.10)[...,None],np.array([84,68,50.])*(1-dk*.5),col)
lit=(.24+.76*dif)*(1-sh*.52)-occ;lit=lit*(1-cl*.34)*(1-np.clip((np.abs(U-112)-150)/160,0,1)*.24);lit=np.clip(lit,0,1)
top=np.dstack([s.light(np.clip(col,0,255),lit),hole*1.,gm,lit]);top[...,:3]=land.flat(top[...,:3],10.,3,hole)
im=np.zeros((H+M*2+140,W,6));xs=np.arange(W);sy=SY-z*HZ+M+60
for j in range(D-1):
    a=np.round(sy[j]).astype(int);n=np.maximum(np.round(sy[j+1]).astype(int)-a,1)
    for q_ in range(int(n.max())):yy=a+q_;ok=(q_<n)&(yy>=0)&(yy<im.shape[0]);im[yy[ok],xs[ok]]=top[j][ok]
im=im[60:60+H+M*2];HH=im.shape[0];hs=im[...,3]>.5;gg=im[...,4];lt=im[...,5];im=im[...,:3].copy();YY,XX=np.mgrid[0:HH,0:W]
land.blades(im,gg,lt,hs,[(1,150000,lambda g,c:(g>.15)*g*(.25+.75*c)*.85,2,4),(2,60000,lambda g,c:(g>.72)*(.25+c*c)*.8,5,8)],(66,82,42),(128,126,66))
T_.SUN=(np.array([1.08,1.06,.97])*(1-.27*cloud(XX+.5,((YY-M)%H)/H)[...,None]))*(1-np.clip((np.abs(XX-OX-112)-150)/160,0,1)*.20)[...,None]
# ── 物 ──
GOLD=np.array([(58,42,24),(104,76,38),(150,116,62),(188,154,88),(214,188,126)],float);LEAFV=[np.array(p,float) for p in(((33,41,28),(54,68,38),(82,99,51),(113,126,66),(146,154,92)),((36,41,31),(60,69,46),(90,100,63),(120,128,82),(152,156,110)))]
STONE=np.array([(44,42,38),(76,73,66),(112,108,96),(146,141,124),(178,172,150)],float)
it=[];add=lambda y,f:it.append((y,f));g0=np.random.RandomState(7)
def line(A,x0,y0,x1,y1,c,w=1):
    n=int(max(abs(x1-x0),abs(y1-y0)))+1
    for t in np.linspace(0,1,n+1):
        i,j=int(y0+(y1-y0)*t),int(x0+(x1-x0)*t)
        if 0<=i<A.shape[0] and 0<=j<A.shape[1]-w+1:A[i,j:j+w]=(*c,255.)
def cabbage(sd):                                                      # 葉物：外の葉が輪に開き、真ん中が巻く
    q=np.random.RandomState(sd);r=9.2+q.rand()*2.8;S=32;A=np.zeros((S,S,4));Y_,X_=np.mgrid[0:S,0:S]+.5;x,y=(X_-16),(Y_-17)/.72;P=LEAFV[sd%3==0]
    for ring,(n,d,k) in enumerate(((7,.62,.50),(5,.34,.42),(1,0,.46))):
        for i in sorted(range(n),key=lambda i:math.sin(2*math.pi*(i+sd*.37)/n)):
            a=2*math.pi*(i+sd*.37+q.rand()*.3)/n;cx,cy=math.cos(a)*r*d,math.sin(a)*r*d-ring*1.6;u,w_=(x-cx)/(r*k),(y-cy)/(r*k);m=u*u+w_*w_<1;L=.50+ring*.09-.24*u-.30*w_;vein=np.abs((x-cx)*math.sin(a)-(y-cy)*math.cos(a))<.55;L=np.where(vein&(ring<2),L+.16,L);L=np.where(u*u+w_*w_>.72,L-.13+.24*(w_+u<-.6),L);A[m]=np.c_[T_.ramp(P,T_.tone(L[m],6)),np.full(m.sum(),255.)]
    return A,16,21
CAB=[cabbage(i) for i in range(12)]
def turnip(sd):                                                       # 根菜：立った葉の株
    q=np.random.RandomState(sd);A=np.zeros((26,26,4))
    for i in range(9):
        a=math.pi*(.08+.84*((i*4)%9+.5)/9);l=9+q.rand()*6;c=T_.ramp(LEAFV[0],np.array(.38+.42*q.rand()-.12*math.cos(a)));line(A,13,20,13+math.cos(a)*l*.8,20-math.sin(a)*l,c*.72);x,y=13+math.cos(a)*l*.72,20-math.sin(a)*l*.85
        for k in range(-3,4):o=1.9*(1-(k/3.6)**2);px,py=x+math.cos(a)*k*.8,y-math.sin(a)*k*.8;line(A,px-o,py,px+o,py,c*(1.12 if k>0 else .96))
    return A,13,20
TUR=[turnip(i) for i in range(10)]
WL=['cab','tur']
for o,P in((-1,PL),(1,PR)):
    for k,a,b in P:
        if k!='veg':continue
        for r in range(-20,21):
            v0=112+r*RV;kind='tur' if r%4==0 else 'cab';y=a+g0.rand()*14
            while y<b+30:
                y+=21+g0.rand()*4;yy=y%H;x=v0+slip(np.array(v0),np.array(yy))+(g0.rand()-.5)*2.4
                if(x>112)!=(o>0) or field(np.array(x),np.array(yy),'veg')<5 or not -OX-8<x<W-OX+8 or g0.rand()<.05 or N(5,60,50,2,6.,np.array([x+OX]),np.array([yy/H]))[0]>.60 or min(fd_:=float((fy(x)-yy)%H),H-fd_)<9:continue
                sp=(CAB[g0.randint(12)] if kind=='cab' else TUR[g0.randint(10)]);add(yy,lambda Y,x=x,sp=sp:(T_.shade(im,x+OX+2,Y,8,4,.66),T_.put(im,sp,x+OX,Y-1)))
# 麦：4 ドットごとの横の帯で、手前ほど上に重ねる
def wheat(Y,y0,sd):
    q=np.random.RandomState(sd);n=int(W*.62);x=q.rand(n)*W-OX;y=y0+q.rand(n)*4;k=field(x,y%H,'wheat')+(N(41,7,9,2,0.,x+OX,(y%H)/H)-.5)*7>0;d_=(fy(x)-y)%H;k&=np.minimum(d_,H-d_)>7;x,y=x[k],y[k];m=len(x)
    if not m:return
    jn=(y%H)/H;wind=N(13,34,44,2,3.,x+OX,jn)-.5;cl_=N(41,8,9,2,6.,x+OX,jn)-.5;Lh=16+q.rand(m)*4+wind*9;ln=1.5+wind*13+(q.rand(m)-.5)*2;b=.60+wind*.55+cl_*.42+(q.rand(m)-.5)*.10;b=T_.tone(b,8);py0=Y+(y-y0)
    for t in range(26):
        f=t/Lh;o=f<=1;ear=(Lh-t<6)&o;v_=np.where(ear,b+.10-.04*(Lh-t<1.5),b*.35+.42*f*b);c=T_.ramp(GOLD,v_);i,j=np.round(py0-t*.92).astype(int),np.round(x+OX+ln*f*f).astype(int);ok=o&(i>=0)&(i<HH)&(j>=0)&(j<W-1);im[i[ok],j[ok]]=np.minimum(c[ok]*T_.SUN[i[ok],j[ok]],255);e_=ok&ear&((t%2==0)|(Lh-t<4));im[i[e_],j[e_]+1]=np.minimum(c[e_]*.80*T_.SUN[i[e_],j[e_]],255);T_.OVER[i[ok],j[ok]]=False
for y in range(0,H,4):add(y,lambda Y,y=y:wheat(Y,y,9000+y))
# 刈り株：短い株が列に並ぶ
def stubble(Y,y0,sd):
    q=np.random.RandomState(sd);v0=112+np.arange(-26,27)*RS;x=v0+slip(v0,np.full(v0.shape,y0+0.))+(q.rand(len(v0))-.5)*2;k=(field(x,np.full(x.shape,y0+0.),'stub')>3)&(q.rand(len(x))>.10)&(x+OX>4)&(x+OX<W-5)
    for a in x[k]:
        for i in range(5):
            l=3+q.randint(4);c=T_.ramp(GOLD,np.array(.42+.42*q.rand()));px=int(a+OX-3+i*1.5);w_=(i-2)*.22
            for t in range(l):
                yy,xx=int(Y-t+(i%2)),int(px+w_*t)
                if 0<=yy<HH:im[yy,xx]=c*(.62+.40*t/l)*T_.SUN[yy,xx]
for y in range(0,H,7):add(y,lambda Y,y=y:stubble(Y,y,5000+y))
def sheaf(sd,lean=0.,h=27):                                           # 麦束：縄で締めた腰。上は穂が開き、下は切り口が広がる
    q=np.random.RandomState(sd);A=np.zeros((44,40,4));bx,by=20,40
    for i in q.permutation(64):
        u=(i/63-.5)*2;d=q.rand();b=T_.tone(np.array(.60-.26*u+.18*(q.rand()-.5)+.10*d),8);wx,wy=bx+u*3.2+lean*h*.55,by-h*.52;line(A,bx+u*5,by+math.sqrt(1-min(1,u*u))*2-d*1.5,wx,wy,T_.ramp(GOLD,b*.66));tx,ty=bx+u*(5.6+d*2.4)+lean*h,by-h+d*10+u*u*2;line(A,wx,wy,tx,ty,T_.ramp(GOLD,b*.80));line(A,tx,ty,tx+u*1.2+lean*2,ty-3.2,T_.ramp(GOLD,min(1,b+.10)))
    for k in range(3):line(A,bx+lean*h*.55-4,by-h*.52+k,bx+lean*h*.55+4,by-h*.52+k+.4,np.array([124,98,60.])*(1.15-.25*k))
    return A,bx,by
SHF=[sheaf(i,(i%3-1)*.16) for i in range(9)]
def stook(x,Y,sd):                                                    # 立てかけて干す麦束の組
    q=np.random.RandomState(sd);T_.shade(im,x+OX+8,Y+1,28,9,.58)
    for a,b,l in((-13,-5,2),(-3,-7,1),(8,-6,0),(16,-3,0),(-16,2,2),(-6,3,2),(5,4,0),(14,3,0)):T_.put(im,SHF[l+3*q.randint(3)],x+OX+a,Y+b)
    T_.foot(im,x+OX,Y+3,7,q,1.)
def hay(x,Y,r,h,sd):                                                  # 干し草の山：上から順に葺いた、流れる藁
    q=np.random.RandomState(sd);T_.shade(im,x+OX+r*.35,Y+1,r*1.25,r*.55,.52);S=int(r*2.6);A=np.zeros((S+int(h),S,4));cx,cy=S/2,h+r*.7;n=int(r*r*3.4);P=[]
    for i in range(n):
        a=q.rand()*2*math.pi;f=q.rand()**.7;rr=r*(1-(1-f)**2.0)**.5*(1+.05*math.sin(a*3+sd)+.04*math.sin(a*7));zz=h*(1-f**2.3);px,py=cx+math.cos(a)*rr,cy+math.sin(a)*rr*.6-zz*.8
        if math.sin(a)<-.25 and f>.72:continue
        P.append((py+zz*1.7*.0+math.sin(a)*rr*.6,zz,px,py,a,f))
    P.sort(key=lambda p:p[1])
    for _,zz,px,py,a,f in P:
        ny=math.sin(a)*f;nx=math.cos(a)*f;L=.56-.30*nx-.20*ny+.20*(1-f)+(q.rand()-.5)*.20;lay=math.sin(zz*.62+math.sin(a*2)*1.2);L+=.07*lay-(.12 if zz<4 else 0);l=4+q.rand()*4;line(A,px,py,px+math.cos(a)*l*.55*f+(q.rand()-.5)*2.4,py+l*(.35+.6*f),T_.ramp(GOLD,T_.tone(np.array(L),9)))
    T_.put(im,(A,cx,cy),x+OX,Y);T_.foot(im,x+OX,Y+r*.42,r*.45,q,1.)
def stone(sd,r):
    q=np.random.RandomState(sd);S=int(r*3)+6;Y_,X_=np.mgrid[0:S,0:S]+.5;c_=S/2;x,y=(X_-c_)/r,(Y_-c_)/(r*.74);a=np.arctan2(y,x);d=np.hypot(x,y)*(1+.09*np.sin(a*3+sd)+.06*np.sin(a*5+sd*2));m=d<1;L=.56-.26*x-.36*y+T_.SHN[(Y_.astype(int)+sd*9)%256,(X_.astype(int)+sd*5)%256]*.05;L=np.where(d>.84,L-.20,L);A=np.zeros((S,S,4));A[m]=np.c_[T_.ramp(STONE,T_.tone(L[m],6)),np.full(m.sum(),255.)];return A,c_,c_+r*.6
STN=[stone(i,4.2+(i%5)*.8) for i in range(20)]
def wall(x0,x1,yf,sd,br=()):                                          # 石積み：低い 2 段。揺れで崩れた所は、石が手前に転がる
    q=np.random.RandomState(sd);x=x0
    while x<x1:
        y=float(yf(x));ok=not any(a<x<b for a,b in br);sp=[STN[q.randint(20)] for _ in range(3)];j=q.rand(4)
        if ok:add(y%H,lambda Y,x=x,sp=sp,j=j:(T_.shade(im,x+OX+4,Y+2,8,4,.66),T_.put(im,sp[0],x+OX-2,Y-5,.92),T_.put(im,sp[1],x+OX,Y+j[0]*1.5),T_.put(im,sp[2],x+OX+3,Y-7+j[1]*2,1.06)))
        elif j[2]<.75:add((y+j[3]*20)%H,lambda Y,x=x,sp=sp:(T_.shade(im,x+OX+2,Y+1,6,3,.7),T_.put(im,sp[0],x+OX,Y),T_.foot(im,x+OX,Y+2,3,np.random.RandomState(int(x)+999),1.)))
        if ok and j[3]<.45:add((y+2)%H,lambda Y,x=x:T_.foot(im,x+OX,Y+2,4,np.random.RandomState(int(x)+999),1.))
        x+=7.5+q.rand()*2.5
for y,sd,br in((575,1,((22,44),)),(55,2,((-60,-34),))):wall(-206,52,lambda x,y=y:edge(np.array(x),y)+2,sd,br)
for y,sd,br in((784,3,((190,214),)),(135,4,((236,262),)),(1255,5,((174,192),))):wall(172,430,lambda x,y=y:edge(np.array(x),y)+2,sd,br)
for x,y,sd in((22,20,1),(-34,1500,2),(28,1440,3),(262,215,4),(222,362,5),(262,330,6),(178,250,7),(-70,1420,8),(300,560,9),(-120,1500,10),(340,240,11)):add(y%H,lambda Y,a=(x,sd):stook(a[0],Y,a[1]))
add(1360,lambda Y:hay(-6,Y,34,44,3));add(1395,lambda Y:hay(-62,Y,26,32,5));add(588,lambda Y:hay(214,Y,30,40,8));add(560,lambda Y:hay(330,Y,32,42,8))
def basket(x,Y,sd):                                                   # 置きっぱなしの籠と、こぼれた野菜
    q=np.random.RandomState(sd);T_.shade(im,x+OX+3,Y+1,11,5,.6);A=np.zeros((30,30,4));Y_,X_=np.mgrid[0:30,0:30]+.5
    u=(X_-15)/(8.5+.10*(22-Y_));m=(np.abs(u)<1)&(Y_<20+4*np.sqrt(np.clip(1-u*u,0,1)))&(Y_>11);wv=((X_//3+Y_//2)%2);L=.52-.26*u+.12*wv-.10*(Y_>20);A[m]=np.c_[T_.ramp(T_.WOOD*np.array([1.12,1.,.82]),T_.tone(L[m])),np.full(m.sum(),255.)]
    d=np.hypot((X_-15)/9.8,(Y_-11)/5.2);m=d<1;A[m]=np.c_[T_.ramp(T_.WOOD*np.array([1.12,1.,.82]),np.where(d>.80,.80,.10)[m]),np.full(m.sum(),255.)];T_.put(im,(A,15,24),x+OX,Y);T_.put(im,CAB[1],x+OX-1,Y-9);T_.put(im,CAB[4],x+OX+13,Y+4);T_.put(im,CAB[7],x+OX-13,Y+6)
    T_.foot(im,x+OX,Y+2,5,q,1.)
for x,y in((50,1090),(184,1420),(38,820)):add(y,lambda Y,x=x,y=y:basket(x,Y,y))
def naruko(x0,y0,x1,y1,n,sd):                                         # 鳥よけの鳴子：杭に張った縄と、下げた木の札
    q=np.random.RandomState(sd);P=[(x0+(x1-x0)*i/n+OX,y0+(y1-y0)*i/n,(q.rand()-.5)*5) for i in range(n+1)]
    for a,b,t in P:
        def post(Y,a=a,t=t):
            T_.shade(im,a+3,Y+1,5,2.4,.66);A=np.zeros((44,20,4));T_._tube(A,[(10+t,5),(10+t*.5,22),(10,40)],1.9,2.3,np.random.RandomState(int(a)),.08);T_.put(im,(A,10,40),a,Y);T_.foot(im,a,Y+1,3,np.random.RandomState(int(a)),1.)
        add(b%H,post)
    for (a,b,t),(c,d,u) in zip(P,P[1:]):
        def rp(Y,a=a,b=b,t=t,c=c,d=d,u=u):
            m=int(max(abs(c-a),abs(d-b)))+1;o=Y-max(b,d)
            for k in range(m+1):
                f=k/m;x,y=a+t+(c+u-a-t)*f,b+(d-b)*f+o-32+9*4*f*(1-f)
                if 0<=int(y)<HH-1 and 0<=int(x)<W:im[int(y),int(x)]=(176,152,108);im[int(y)+1,int(x)]=(96,78,54)
            for f in(.22,.5,.78):
                x,y=int(a+t+(c+u-a-t)*f),int(b+(d-b)*f+o-32+9*4*f*(1-f))+2
                if 8<y<HH-10 and 4<x<W-5:im[y:y+7,x-2:x+3]=np.array([150,124,86.]);im[y:y+7,x+2]=(92,72,50);im[y+6,x-2:x+3]=(82,64,46);im[y,x-2:x+3]=(182,156,112);im[y+2:y+5,x]=(100,80,56)
        add((max(b,d)+.5)%H,rp)
naruko(-60,1286,48,1284,3,3);naruko(186,1290,292,1300,3,5)
def cart_(x,Y):
    v=G_.cart(4,True);g=c_view.small(v).copy();T_.shade(im,x+OX+8,Y-4,46,20,.55);C_=g[...,:3];L=(C_@L3)[...,None];g[...,:3]=(L+(C_-L)*.86)*np.array([.98,.97,.92]);T_.put(im,(g,v.ox/v.k,v.oy/v.k),x+OX,Y);q=np.random.RandomState(4)
    q=np.random.RandomState(8);A=np.zeros((64,80,4))                       # 積みかけの麦：束ねる前の藁の山
    for i in range(1500):
        a=q.rand()*2*math.pi;f=q.rand()**.6;zz=17*(1-f*f)*(1-.25*math.cos(a));px,py=40+math.cos(a)*f*25,46+math.sin(a)*f*11-zz;L=.58-.24*math.cos(a)*f-.24*math.sin(a)*f+.14*(1-f)+(q.rand()-.5)*.26;l=5+q.rand()*6;t=(q.rand()-.5)*1.1;line(A,px-l*.5,py+t*2,px+l*.5,py-t*2+1.4*f,T_.ramp(GOLD,T_.tone(np.array(L),8)))
    T_.put(im,(A,40,46),x+OX+8,Y-19)
    for a,b in((-46,16),(33,2),(-8,14),(18,12)):T_.foot(im,x+OX+a,Y+b,6,q,1.)
add(452,lambda Y:cart_(206,Y))
# 畑の外れ：まばらな木と茂み（iPad の左右の端だけに見える）
g=np.random.RandomState(21)
for i in range(34):
    x=(-172-g.rand()*60) if i%2 else(396+g.rand()*60);y=g.rand()*H;r,h,c=8+g.rand()*4,72+g.rand()*24,(38+g.rand()*16 if g.rand()<.5 else 0)
    def tr_(Y,x=x,r=r,h=h,c=c,i=i):
        q=np.random.RandomState(i);dim=np.array([.94,.93,.86])
        if not c:T_.shade(im,x+OX+3,Y+1,22,8);T_.put(im,T_.get('bush',i,2,0,16+i%8),x+OX,Y+2,dim);return
        T_.shade(im,x+OX+4,Y+2,r*2.6,r*1.1);T_.put(im,T_.get('tree',i,r,h*HZ,c),x+OX,Y,dim);T_.foot(im,x+OX,Y,r,q,1.)
    add(y,tr_)
T_.OVER=np.zeros((HH,W),bool)
for y,f in sorted([(y+M+k*H,f) for y,f in it for k in(-1,0,1) if -20<y+M+k*H<HH+150],key=lambda q:q[0]):f(int(y))
out=np.round(np.dstack([np.clip(im,0,255),np.full((HH,W),255.)])[M:M+H]);Image.fromarray(out.astype('uint8')).save(OUT+'strip.png');T_.save_over(im,M,H,OUT+'strip_over.png')
open(OUT+'layout.txt','w').write(f'strip {W} {H} {START}\nlight 255 244 206 0.14\nfog 206 204 160 0.07\nnodepth\n')
a=(out[...,:3]@L3)/255;print('つなぎ目',round(float(np.abs(out[-1,:,:3]-out[0,:,:3]).mean()),1),'隣の行',round(float(np.abs(np.diff(out[:80,:,:3],axis=0)).mean()),1),'道の明るさ',a[:,290:350].mean().round(2),'わき',a[:,215:255].mean().round(2))
