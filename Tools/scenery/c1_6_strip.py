# 1 章 6 面「市の立つ広場」の背景：幅 20×長さ 48 ユニット（640×1536）を 1 枚。上下がつながる
#   進む順（下から上）は波の名前と合う：屋台 → 井戸端（地震で足元が沈んだ井戸）→ 人だかり（倒れた長椅子と、灯がともったままの屋台）
#   描き方は 4・5 面と同じ筆。日は傾き、影が長い。石畳は石 1 枚ずつを形にし、真ん中は静かにする
#   使い方：python3 c1_6_strip.py [出力フォルダー]（無ければ Assets/Resources/Scenery/C1_Stage06/）
import os,sys,math,numpy as np
from PIL import Image
from scipy import ndimage as nd
from scipy.spatial import cKDTree
import c0_seal as s,land,softtree as T_
from c0_strip import N,X,J,SY,W,H,M,OX,J0,JH,D,GY,HZ,L3,tl_
from land import ss
from c_ground import R
import c1_6_guides as G
OUT=(sys.argv[1].rstrip('/')+'/') if len(sys.argv)>1 else R+'Assets/Resources/Scenery/C1_Stage06/';os.makedirs(OUT,exist_ok=True);START=368;T=2*math.pi/H;U=X-OX
s.MOON=np.array([1.24,1.08,.85]);s.AMB=np.array([.40,.39,.47])
WX,WY=200,705;STALLS=[                                                 # (横, 手前の y, 種類)
 (-2,1290,'a'),(226,1200,'b'),(-6,1010,'c'),(232,905,'d'),(-2,615,'lamp'),(-4,350,'e'),(228,425,'f'),(230,110,'g'),(-8,75,'h')]
BACK=[(-116,1160,'d'),(344,1330,'e'),(-112,800,'b'),(350,640,'a'),(-114,215,'g'),(346,270,'c')]   # iPad だけに見える奥の列
# ── 石畳：ずらして並べた石を、いちばん近い中心で分ける（上下がつながる） ──
q=np.random.RandomState(12);SX,SJ=25.,JH/round(JH/21.);nr,nc=round(JH/SJ),int(W/SX)+4
P=np.array([((c_+.5*(r_%2)-1.5)*SX+(q.rand()-.5)*11,(r_+.5)*SJ+(q.rand()-.5)*8) for r_ in range(nr) for c_ in range(nc)]);n=len(P);PP=np.vstack([P,P-[0,JH],P+[0,JH]])
wx,wj=X+(N(13,9,9,2)-.5)*5,(J-J0)+(N(29,9,9,2)-.5)*5;d_,i_=cKDTree(PP*[1,1.12]).query(np.c_[wx.ravel()%1e9,(wj*1.12).ravel()],k=2);gapd=(d_[:,1]-d_[:,0]).reshape(D,W);ID=(i_[:,0]%n).reshape(D,W)
C=P[ID];dxs,djs=wx-C[...,0],((wj-C[...,1]+JH/2)%JH)-JH/2;rnd=q.rand(n,5)
cy_=(P[:,1]*GY)%H;cu_=P[:,0]-OX
edge=lambda u,y:np.abs(u-112)-(196+16*np.sin(y*T*3+np.sign(u-112))+9*np.sin(y*T*8+1))              # 0 より外は、敷石の無い草地
dw=lambda u,y:np.hypot(u-WX,(((y-WY+8+H/2)%H)-H/2)/GY)
wd=dw(cu_,cy_);gone=(rnd[:,0]<.045)|(edge(cu_,cy_)+(rnd[:,1]-.5)*34>0)|((np.abs(wd-75)<9)&(rnd[:,1]<.60));loose=np.clip((edge(cu_,cy_)+60)/60,0,1)
gone&=~((np.abs(cu_-112)<62)&(rnd[:,1]>.35)&(np.abs(wd-75)>9))
st=~gone[ID];half=np.clip((gapd-(2.0+loose[ID]*2.2))/2.6,0,1);stone=st&(half>.0);quiet=np.exp(-((U-112)/84)**4)
# ── 高さ：石は少し丸く、1 枚ずつ傾く。井戸の周りは丸ごと 1 段沈む ──
DW=dw(U,SY)+(N(41,10,10,2)-.5)*13;sink=ss((80-DW)/7);inside=wd<74
til=(1.2-.80*quiet)*(1+inside[ID]*1.7);z=(N(5,60,60,2,7.)-.5)*5+np.where(st,ss(half)*(3.0-1.5*quiet)+(rnd[ID,2]-.5)*2.2*(1-.6*quiet)+(dxs*(rnd[ID,3]-.5)+djs*(rnd[ID,4]-.5))*.115*til,(N(41,8,8,2)-.5)*1.6);z-=sink*14
crk=np.zeros((D,W))                                                    # 沈んだ所から走る割れ目
for a0,l0,sd in((2.75,130,1),(3.85,105,2),(.5,110,3),(5.5,90,4)):
    t=np.arange(0,l0,1.);a=a0+np.cumsum((np.random.RandomState(sd).rand(len(t))-.5)*.34);px=WX+OX+math.cos(a0)*74+np.cumsum(np.cos(a));pj=(WY/GY)+J0+math.sin(a0)*74+np.cumsum(np.sin(a))
    for x_,j_,f in zip(px,pj,t/l0):
        w=4.2*(1-f)+1.1;y0,x0=int(j_),int(x_)
        if 5<x0<W-6 and 5<y0<D-6:Yg,Xg=np.mgrid[-5:6,-5:6];crk[y0-5:y0+6,x0-5:x0+6]=np.maximum(crk[y0-5:y0+6,x0-5:x0+6],np.clip(w-np.hypot(Xg,Yg),0,1.5)/1.5)
z-=crk*7;hole=crk>.45
# ── 影・光：低い夕日。屋台と井戸の影は右の奥へ長く落ちる ──
tall=np.full((D,W),-99.)
for x,y,k in STALLS+BACK:
    if k=='c':continue
    for w in(-H,0,H):tall=np.where((np.abs(U-x)<41)&(np.abs((SY-y-w)/GY+4)<20),46.,tall)
for w in(-H,0,H):tall=np.where((np.abs(U-WX-5)<44)&(np.abs((SY-WY-w)/GY)<16),66.,tall)
sh=np.zeros((D,W));lz=.36;tz=np.maximum(z,-20)
for k in range(2,130,2):
    a=nd.shift(tall,(s.ly*k,s.lx*k),order=0,mode='nearest');sh=np.maximum(sh,((a>z+lz*k)&(a<z+lz*k+60))*1.)
    if k<24:sh=np.maximum(sh,(nd.shift(tz,(s.ly*k,s.lx*k),order=0,mode='nearest')>z+.42*k+.5)*1.)
sh=nd.gaussian_filter(sh,.9);gy,gx=np.gradient(nd.gaussian_filter(z,.7));nz=1/np.sqrt(gx**2+gy**2+1);dif=np.clip((gx*.62-gy*.42+.70)*nz,0,1.12);occ=np.clip((nd.gaussian_filter(z,(7,5))-z)*.05,0,.34)
band=np.clip((N(29,170,150,3,2.)-.56)*8,0,1)                                                                       # 村の家並みの、ぼんやりした大きな影
# ── 色 ──
l=np.tile(tl_@L3,(10,3))[:JH];l=np.vstack([l[-J0:],l,l[:J0]])[:D,:W];l=l-l.mean();big=N(29,60,76,3)-.5;f1=N(41,3,3.6,2)-.5;f2=N(13,7,8,2,5.)-.5
tint=np.array([[.99,.98,.92],[.95,.97,.96],[1.04,.97,.86],[.93,.97,.98]])[(rnd[:,1]*3.99).astype(int)];v=134+big*22+(rnd[ID,0]-.5)*(34-24*quiet)+f1*13+f2*14+l*.10+quiet*5
stc=v[...,None]*tint[ID];stc=stc*(1-(.20-.10*quiet)*(half<.42))[...,None]                                                   # 石の縁
soil=(92+big*20+f1*26+f2*20)[...,None]*np.array([1.09,.90,.70]);col=np.where(stone[...,None],stc,np.where(st[...,None],soil*(.74+.42*quiet[...,None]),soil))
wear=ss((N(13,34,44,3,9.)-.52)*5)*(1-quiet*.4);col=col*(1-wear[...,None]*.20)+soil*1.18*wear[...,None]*.20                                                       # 踏まれて土をかぶった石
E_=edge(U,SY);gm=np.clip((N(13,20,24,3,8.)-.5)*1.5+.10+np.clip(E_/26+.6,0,1)*.62,0,.92);gm=np.where(stone,gm*np.clip((N(5,14,16,2,4.)-.70)*5,0,.5)*(1-quiet),gm*(1-.55*quiet)*np.where(st,.62,1.));gm=np.where(hole|(np.abs(sink-.5)<.45),0,gm)
gc=np.stack([104+f1*30+big*24,112+f1*34+big*24,58+f1*20+big*10],-1);col=col*(1-gm[...,None]*.85)+gc*gm[...,None]*.85
rim=nd.maximum_filter(np.clip(1-np.abs(sink-.5)*2.4,0,1),(3,3));col=np.where((rim>.12)[...,None],np.array([84,66,50.])*(.80+.5*f1+.25*big)[...,None]*(1-.25*rim[...,None]),col)            # 沈んだ縁：土の断面
wetd=np.clip(1-np.abs(DW-30)/16,0,1)*.24;col=col*(1-wetd)[...,None];col=np.where(hole[...,None],np.array([62,52,44.]),col)
lit=(.20+.80*dif)*(1-sh*.60)-occ;lit*=(1-band*.24)*(1-np.clip((np.abs(U-112)-150)/160,0,1)*.24);lit=np.clip(lit,0,1)
top=np.dstack([s.light(np.clip(col,0,255),lit),hole*1.,gm,lit]);top[...,:3]=land.flat(top[...,:3],9.,3,hole)
im=np.zeros((H+M*2+140,W,6));xs=np.arange(W);sy=SY-z*HZ+M+60
for j in range(D-1):
    a=np.round(sy[j]).astype(int);n_=np.maximum(np.round(sy[j+1]).astype(int)-a,1)
    for q_ in range(int(n_.max())):yy=a+q_;ok=(q_<n_)&(yy>=0)&(yy<im.shape[0]);im[yy[ok],xs[ok]]=top[j][ok]
im=im[60:60+H+M*2];HH=im.shape[0];hs=im[...,3]>.5;gg=im[...,4];lt=im[...,5];im=im[...,:3].copy();YY,XX=np.mgrid[0:HH,0:W]
land.blades(im,gg,lt,hs,[(1,120000,lambda g,c:(g>.15)*g*(.25+.75*c)*.80,2,4),(2,60000,lambda g,c:(g>.66)*(.25+c*c)*.7,5,8)],(68,78,42),(134,122,64))
T_.SUN=np.array([1.10,1.00,.86])*(1-np.clip((np.abs(XX-OX-112)-150)/160,0,1)*.22)[...,None]
# ── 物 ──
it=[];add=lambda y,f:it.append((y,f));OV=[]
def sprite(v,cut=None):                                                # cut＝この高さ（画面の行）より上は、頭の上に来る所
    A,ax,ay=G.pic(v)
    if cut is not None:m=A[...,3]>0;m[max(0,int(ay-cut)):]=False;T_.CROWN[id(A)]=m
    return A,ax,ay
def big(v):v.k=4;v.w=v.w//4*4;v.h=v.h//4*4;return v
KIND=dict(a=lambda:G.stall(4,G.OCHRE,G.LINEN,('veg','bread','pear','pot'),1,8),b=lambda:G.stall(4,G.INDIGO,G.INDIGO*1.10,('roll','roll',None,'roll'),2,-9),d=lambda:G.stall(4,G.LINEN,G.LINEN*.93,('pot','pot','pot'),3,-7),
 e=lambda:G.stall(4,G.FERN,G.LINEN,('pear','veg','veg','bread'),4,9),f=lambda:G.stall(4,G.LINEN,G.INDIGO,('bread','bread',None,'pear'),6,-10),g=lambda:G.stall(4,G.FERN*1.02,G.FERN*.92,('veg','pot','veg'),7,-8),h=lambda:G.stall(4,G.OCHRE*.98,G.OCHRE*.88,('roll','pear','bread'),8,7,torn=(.58,.70)),
 lamp=lambda:G.stall(4,G.OCHRE,G.LINEN,('pear','bread',None,'bread'),9,7,True),c=lambda:G.fallen(4))
SP={k:sprite(f(),None if k=='c' else 25) for k,f in KIND.items()};WELL=sprite(big(G.well(5)),43)
BKT,BAR,BARO,BEN,BENO=[sprite(v) for v in(G.bucket(4),G.barrel(4),G.barrel(4,True),G.bench(4),G.bench(4,True))];CR=[sprite(G.crate(4,i,f)) for i,f in enumerate((None,(196,166,88),(122,140,82),None))]
def feet(x,Y,w,sd):                                                    # 足元：目地の草と、こぼれた砂
    q=np.random.RandomState(sd)
    for a in(-w,-w*.35,w*.4,w):T_.foot(im,x+OX+a+(q.rand()-.5)*6,Y+q.rand()*2,2.6,q,1.)
def stall(x,Y,k,sd):T_.shade(im,x+OX+2,Y+4,46,17,.60);T_.put(im,SP[k],x+OX,Y);feet(x,Y+12,33,sd)
for i,(x,y,k) in enumerate(STALLS+BACK):add(y+11,lambda Y,x=x,k=k,i=i:stall(x,Y-11,k,i))
def small(sp,x,y,rx=11,ry=5,sd=0):add(y%H,lambda Y:(T_.shade(im,x+OX+5,Y,rx,ry,.58),T_.put(im,sp,x+OX,Y),feet(x,Y+2,rx*.6,int(x*7+y)) if rx<20 and int(x+y)%2 else None))
add(WY+14,lambda Y:(T_.shade(im,WX+OX+4,Y-10,48,25,.52),T_.put(im,WELL,WX+OX,Y-14),feet(WX,Y+2,22,77)))
for sp,x,y,rx in((BKT,150,752,9),(BAR,42,1262,9),(BARO,50,1276,9),(CR[1],176,1222,13),(CR[0],180,1238,13),(BAR,274,1010,9),(CR[2],52,1040,13),(BAR,182,930,9),(CR[3],47,634,13),(BARO,40,382,9),(CR[1],180,452,13),(CR[0],184,130,13),(BAR,176,120,9),(BAR,46,100,9),
 (BEN,54,520,22),(BENO,172,530,22),(BENO,48,452,22),(BEN,180,300,22),(BEN,40,1130,22),(BENO,180,1080,22),(BAR,-66,1180,9),(CR[0],-70,900,13),(CR[2],300,560,13),(BAR,300,1240,9),(BAR,-62,520,9),(CR[3],298,60,13)):small(sp,x,y,rx,5)
def dot(x,y,r,c_,sd):                                                 # 転がった実
    def f(Y):
        T_.shade(im,x+OX+1.5,Y+.5,r+1.5,r*.7+.6,.66)
        for a in range(-r,r+1):
            for b in range(-r,r+1):
                if a*a+b*b<=r*r+.6 and 0<=int(Y+b-r)<HH and 0<=int(x+OX+a)<W:im[int(Y+b-r),int(x+OX+a)]=np.array(c_)*(1.10 if a+b<-1 else .62 if a+b>1 else .88)*T_.SUN[int(Y+b-r),int(x+OX+a)]
    add(y%H,f)
g=np.random.RandomState(3)
for cx,cy,c_,m in((62,470,(204,170,88),7),(166,470,(196,140,80),4),(170,1250,(204,170,88),6),(56,1055,(120,140,82),5),(60,1306,(122,142,82),4),(54,645,(200,166,88),5),(188,1100,(196,140,80),3)):
    for i in range(m):dot(cx+g.randn()*13,cy+g.randn()*8,2,c_,i)
def rag(x,y,c_,sd):                                                   # 落とした布
    def f(Y):
        q=np.random.RandomState(sd);Yg,Xg=np.mgrid[-9:10,-17:18];a=np.arctan2(Yg*1.7,Xg);r=np.hypot(Xg,Yg*1.7)/(12.5*(1+.22*np.sin(a*3+sd)+.12*np.sin(a*5+sd*2)));m=r<1;L=.86+.22*np.sin(Xg*.55+Yg*.9+sd)-.10*(Yg>3);L=np.where(r>.86,L*.55,np.round(L*6)/6);A=np.zeros(Xg.shape+(4,));A[m]=np.c_[np.array(c_)*L[m][:,None],np.full(m.sum(),255.)];T_.shade(im,x+OX+3,Y+1,15,7,.62);T_.put(im,(A,17,9),x+OX,Y)
    add(y%H,f)
rag(150,408,G.INDIGO,1);rag(76,540,G.LINEN*.9,4);rag(158,1170,G.INDIGO*1.05,6)
def lamp(Y0):                                                          # 灯がともったままの屋台：布の下と石畳に、灯りの輪
    x0,y0=-2+7+30+OX,Y0-11;d=np.hypot((XX-x0)/88,(YY-y0-14)/50);w=np.clip(1-d,0,1)**1.5;w=np.round(w*9)/9;im[:]=np.clip(im*(1+np.array([.70,.45,.10])*w[...,None])+np.array([30,17,3])*w[...,None],0,255)
def wall(x0,x1,y,sd):                                                  # 広場の縁の低い石積み
    q=np.random.RandomState(sd);x=x0
    while x<x1:
        yy=y+3*math.sin(x*.05+sd);sp=[STN[q.randint(20)] for _ in range(3)];j=q.rand(4)
        if j[2]<.88:add(yy%H,lambda Y,x=x,sp=sp,j=j:(T_.shade(im,x+OX+4,Y+2,8,4,.66),T_.put(im,sp[0],x+OX-2,Y-5,.92),T_.put(im,sp[1],x+OX,Y+j[0]*1.5),T_.put(im,sp[2],x+OX+3,Y-7+j[1]*2,1.06)))
        if j[3]<.45:add((yy+2)%H,lambda Y,x=x:T_.foot(im,x+OX,Y+2,4,np.random.RandomState(int(x)+999),1.))
        x+=7.5+q.rand()*2.5
STONE=np.array([(44,42,38),(76,73,66),(112,108,96),(146,141,124),(178,172,150)],float)
def stn(sd,r):
    S=int(r*3)+6;Y_,X_=np.mgrid[0:S,0:S]+.5;c_=S/2;x,y=(X_-c_)/r,(Y_-c_)/(r*.74);a=np.arctan2(y,x);d=np.hypot(x,y)*(1+.09*np.sin(a*3+sd)+.06*np.sin(a*5+sd*2));m=d<1;L=.56-.26*x-.36*y+T_.SHN[(Y_.astype(int)+sd*9)%256,(X_.astype(int)+sd*5)%256]*.05;L=np.where(d>.84,L-.20,L);A=np.zeros((S,S,4));A[m]=np.c_[T_.ramp(STONE,T_.tone(L[m],6)),np.full(m.sum(),255.)];return A,c_,c_+r*.6
STN=[stn(i,4.2+(i%5)*.8) for i in range(20)]
for x0,x1,y,sd in((-206,-108,1010,1),(-206,-96,420,2),(322,430,980,3),(318,430,60,4),(-206,-120,1390,5),(330,430,480,6)):wall(x0,x1,y,sd)
g=np.random.RandomState(21)
for i in range(30):
    x=(-176-g.rand()*50) if i%2 else(400+g.rand()*50);y=g.rand()*H;r,h,c=8+g.rand()*4,72+g.rand()*24,(36+g.rand()*14 if g.rand()<.5 else 0)
    def tr_(Y,x=x,r=r,h=h,c=c,i=i):
        q=np.random.RandomState(i);dim=np.array([.92,.88,.84])
        if not c:T_.shade(im,x+OX+3,Y+1,22,8);T_.put(im,T_.get('bush',i,2,0,16+i%8),x+OX,Y+2,dim);return
        T_.shade(im,x+OX+4,Y+2,r*2.6,r*1.1);T_.put(im,T_.get('tree',i,r,h*HZ,c),x+OX,Y,dim);T_.foot(im,x+OX,Y,r,q,1.)
    add(y,tr_)
T_.OVER=np.zeros((HH,W),bool)
for y,f in sorted([(y+M+k*H,f) for y,f in it for k in(-1,0,1) if -20<y+M+k*H<HH+150],key=lambda q:q[0]):f(int(y))
ly_=[y for x,y,k in STALLS if k=='lamp'][0]
for k in(-1,0,1):
    if -120<ly_+M+k*H<HH+120:lamp(ly_+M+k*H)
out=np.round(np.dstack([np.clip(im,0,255),np.full((HH,W),255.)])[M:M+H]);Image.fromarray(out.astype('uint8')).save(OUT+'strip.png');T_.save_over(im,M,H,OUT+'strip_over.png')
open(OUT+'layout.txt','w').write(f'strip {W} {H} {START}\nlight 255 218 160 0.14\nfog 200 172 150 0.08\nnodepth\n')
a=(out[...,:3]@L3)/255;print('つなぎ目',round(float(np.abs(out[-1,:,:3]-out[0,:,:3]).mean()),1),'隣の行',round(float(np.abs(np.diff(out[:80,:,:3],axis=0)).mean()),1),'真ん中の明るさ',a[:,290:350].mean().round(2),'わき',a[:,215:255].mean().round(2))
