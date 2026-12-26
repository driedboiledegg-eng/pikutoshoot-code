# 1 章 6 面「市の立つ広場」の背景：幅 20×長さ 48 ユニット（640×1536）を 1 枚。上下がつながる
#   進む順（下から上）は波の名前と合う：屋台 → 井戸端（地震で足元が沈んだ井戸）→ 人だかり（倒れた長椅子と、灯がともったままの屋台）
#   描き方は 4・5 面と同じ筆。店・井戸・小物は開発者が生成した絵（下絵は c1_6_guides.py）。石畳はコードで、石 1 枚ずつに陰影を塗る
#   使い方：python3 c1_6_strip.py [出力フォルダー]（無ければ Assets/Resources/Scenery/C1_Stage06/）
import os,sys,math,numpy as np
from PIL import Image,ImageFilter
from scipy import ndimage as nd
from scipy.spatial import cKDTree
import c0_seal as s,land,softtree as T_
from c0_strip import N,X,J,SY,W,H,M,OX,J0,JH,D,GY,HZ,L3,tl_
from land import ss
from c_ground import R
import c1_6_props as G
OUT=(sys.argv[1].rstrip('/')+'/') if len(sys.argv)>1 else R+'Assets/Resources/Scenery/C1_Stage06/';os.makedirs(OUT,exist_ok=True);START=368;T=2*math.pi/H;U=X-OX
s.MOON=np.array([1.24,1.08,.85]);s.AMB=np.array([.40,.39,.47])
WX,WY=206,705;STALLS=[                                                 # (横, 手前の y, 斜めの店の絵, それが届くまでの代わり, 裏返すか)。向き・形・幅を 1 つずつ変える（開発者「均一すぎる」）
 (-4,1310,'n2','g',0),(234,1232,'n1','l',0),(0,1062,'x','x',0),(238,955,'n4','i',0),(-6,622,'n0','o',0),(234,452,'s','s',0),(-4,336,'n5','l',1),(248,205,'n3','g',1),(-10,92,'i','i',1)]
BACK=[(-128,1180,'s','s',1),(360,1340,'o2','o2',0),(-126,800,'l','l',0),(366,620,'g','g',1),(-128,215,'g','g',0),(364,330,'l','l',1)]   # iPad だけに見える奥の列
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
cov=ss((N(13,60,70,3,4.)+(N(41,12,12,2)-.5)*.35-.50)*7);st=~gone[ID];half=np.clip((gapd-(1.3+loose[ID]*2.+cov*1.3))/1.6,0,1);stone=st&(half>.0)      # cov＝土をかぶって、石がまばらに見える所
quiet=np.exp(-((U-112)/84)**4)
# ── 高さ：石は少し丸く、1 枚ずつ傾く。井戸の周りは丸ごと 1 段沈む ──
DW=dw(U,SY)+(N(41,10,10,2)-.5)*13;sink=ss((80-DW)/7);inside=wd<74
z=(N(5,60,60,2,7.)-.5)*5+np.where(st,ss(half)*.7,(N(41,8,8,2)-.5)*1.4);z-=sink*7
crk=np.zeros((D,W))                                                    # 沈んだ所から走る割れ目
for a0,l0,sd in((2.75,130,1),(3.85,105,2),(.5,110,3),(5.5,90,4)):
    t=np.arange(0,l0,1.);a=a0+np.cumsum((np.random.RandomState(sd).rand(len(t))-.5)*.34);px=WX+OX+math.cos(a0)*74+np.cumsum(np.cos(a));pj=(WY/GY)+J0+math.sin(a0)*74+np.cumsum(np.sin(a))
    for x_,j_,f in zip(px,pj,t/l0):
        w=4.2*(1-f)+1.1;y0,x0=int(j_),int(x_)
        if 5<x0<W-6 and 5<y0<D-6:Yg,Xg=np.mgrid[-5:6,-5:6];crk[y0-5:y0+6,x0-5:x0+6]=np.maximum(crk[y0-5:y0+6,x0-5:x0+6],np.clip(w-np.hypot(Xg,Yg),0,1.5)/1.5)
z-=crk*7;hole=crk>.45
# ── 影・光：物の影は、ほかの面と同じ柔らかい影（T_.shade）だけ ──
sh=np.zeros((D,W))
for k in range(2,16,2):sh=np.maximum(sh,(nd.shift(z,(s.ly*k,s.lx*k),order=0,mode='nearest')>z+.42*k+.5)*1.)
sh=nd.gaussian_filter(sh,.9);gy,gx=np.gradient(nd.gaussian_filter(z,.7));nz=1/np.sqrt(gx**2+gy**2+1);dif=np.clip((gx*.62-gy*.42+.70)*nz,0,1.12);occ=np.clip((nd.gaussian_filter(z,(7,5))-z)*.05,0,.34)
band=np.clip((N(29,170,150,3,2.)-.56)*8,0,1)                                                                       # 村の家並みの、ぼんやりした大きな影
# ── 色 ──
l=np.tile(tl_@L3,(10,3))[:JH];l=np.vstack([l[-J0:],l,l[:J0]])[:D,:W];l=l-l.mean();big=N(29,60,76,3)-.5;f1=N(41,3,3.6,2)-.5;f2=N(13,7,8,2,5.)-.5
tint=np.array([[.99,.98,.92],[.95,.97,.96],[1.04,.97,.86],[.93,.97,.98]])[(rnd[:,1]*3.99).astype(int)];v=134+big*22+(rnd[ID,0]-.5)*(20-9*quiet)+f1*20+f2*16+l*.14
# 石 1 枚ずつを塗る（開発者「情報量のある、陰影のついた塗り」）：左上の縁が光り、右下が影、面の折れ・割れ・欠け。色は 7 段で、影は冷たく光は暖かい
gd=nd.gaussian_filter(gapd,1.1);ey,ex=np.gradient(gd);en=np.hypot(ex,ey)+1e-6;e_=(ex*.55+ey*.83)/en;rw=np.exp(-np.clip(gapd-1.6-loose[ID]*2,0,99)/3.4)
th=rnd[ID,2]*math.pi*2;al_=dxs*np.cos(th)+djs*np.sin(th);wob=(N(41,7,7,2)-.5)*5;face=np.tanh((al_+wob+(rnd[ID,3]-.5)*7)/1.2)                            # 面の折れ
ck=np.where(rnd[ID,4]<.34,np.abs(dxs*np.sin(th*1.7)-djs*np.cos(th*1.7)+wob*1.1),9.);ck2=np.where(rnd[ID,4]<.34,dxs*np.sin(th*1.7)-djs*np.cos(th*1.7)+wob*1.1,9.)
pit=(N(41,2.4,2.4,1,3.)>.80)&(gapd>4);chip=(N(29,6,6,2,1.)>.66)&(gapd<5.5)
Lp=(rnd[ID,0]-.5)*.20+e_*rw*.34-(dxs*.55+djs*.83)*.0105+face*.050*np.sign(np.cos(th-.98)*-1)+f2*.20+f1*.10-.24*(ck<.75)+.13*((ck2>.75)&(ck2<1.9))-.15*pit-.13*chip
Lp=.55+big*.16+Lp*(1-.42*quiet);RP=np.array([(44,42,50),(69,67,72),(95,93,94),(121,118,113),(147,143,132),(174,168,151),(202,195,172)],float)
q7=np.round(np.clip(Lp,0,1)*6.99-.5+(N(41,2.2,2.2,1,5.)-.5)*.35).clip(0,6).astype(int);stc=RP[q7]*tint[ID]
soil=(100+big*20+f1*26+f2*18)[...,None]*np.array([1.09,.90,.70]);col=np.where(stone[...,None],stc,np.where(st[...,None],soil*(.60+.16*quiet[...,None]+.30*np.clip(gapd/3,0,1)[...,None]*0+.34*cov[...,None]),soil))
wear=ss((N(13,34,44,3,9.)-.52)*5)*(1-quiet*.4);k_=(wear*.10+cov*.20)[...,None];col=col*(1-k_)+soil*1.16*k_                                                       # 踏まれて土をかぶった石
E_=edge(U,SY);gm=np.clip((N(13,20,24,3,8.)-.5)*1.5+.10+np.clip(E_/26+.6,0,1)*.62,0,.92);gm=np.where(stone,gm*np.clip((N(5,14,16,2,4.)-.70)*5,0,.5)*(1-quiet),gm*(1-.55*quiet)*np.where(st,.62,1.));gm=np.where(hole|(np.abs(sink-.5)<.30),0,gm)
gc=np.stack([104+f1*30+big*24,112+f1*34+big*24,58+f1*20+big*10],-1);col=col*(1-gm[...,None]*.85)+gc*gm[...,None]*.85
back=np.clip((SY-WY+8)/-34+.45,0,1)+np.clip((WX-20-U)/60,0,1)*.5;rim=np.clip(1-np.abs(sink-.5)*2.2,0,1)*np.clip(back+(N(41,9,9,2,3.)-.5)*1.3,0,1);col=col*(1-.62*rim)[...,None];sk=(sink*.16*(DW>30))[...,None];col=col*(1-sk)+soil*.9*sk            # 沈んだ所：奥の縁だけ影になり、手前は土に溶ける
wetd=np.clip(1-np.abs(DW-30)/16,0,1)*.24;col=col*(1-wetd)[...,None];col=np.where(hole[...,None],np.array([62,52,44.]),col)
lit=(.20+.80*dif)*(1-sh*.60)-occ;lit*=(1-band*.24)*(1-np.clip((np.abs(U-112)-150)/160,0,1)*.24);lit=np.clip(lit,0,1)
top=np.dstack([s.light(np.clip(col,0,255),lit),hole*1.,gm,lit]);top[...,:3]=land.flat(top[...,:3],7.,3,hole|stone)
im=np.zeros((H+M*2+140,W,6));xs=np.arange(W);sy=SY-z*HZ+M+60
for j in range(D-1):
    a=np.round(sy[j]).astype(int);n_=np.maximum(np.round(sy[j+1]).astype(int)-a,1)
    for q_ in range(int(n_.max())):yy=a+q_;ok=(q_<n_)&(yy>=0)&(yy<im.shape[0]);im[yy[ok],xs[ok]]=top[j][ok]
im=im[60:60+H+M*2];HH=im.shape[0];hs=im[...,3]>.5;gg=im[...,4];lt=im[...,5];im=im[...,:3].copy();YY,XX=np.mgrid[0:HH,0:W]
land.blades(im,gg,lt,hs,[(1,120000,lambda g,c:(g>.15)*g*(.25+.75*c)*.80,2,4),(2,60000,lambda g,c:(g>.66)*(.25+c*c)*.7,5,8)],(68,78,42),(134,122,64))
T_.SUN=np.array([1.10,1.00,.86])*(1-np.clip((np.abs(XX-OX-112)-150)/160,0,1)*.22)[...,None]
# ── 物 ──
it=[];add=lambda y,f:it.append((y,f));OV=[]
# 開発者が生成した絵（ArtSource/raw/ch1/market_*.png）を、下絵と同じ比で 32 ドットにする。per＝絵の何ドットが 1 ドットか、roof＝上から何割が頭の上に来るか
RAW=R+'ArtSource/raw/ch1/market_';ART={}
def art(f,cols,rows,i,per,roof=0.,flip=0,gain=1.):
    if f not in ART:ART[f]=np.array(Image.open(RAW+f+'.png').convert('RGB')).astype(float)
    a=ART[f];h,w=a.shape[0]//rows,a.shape[1]//cols;a=a[i//cols*h:(i//cols+1)*h,i%cols*w:(i%cols+1)*w];mg=np.minimum(a[...,0],a[...,2])-a[...,1];al=np.where(mg>60,0.,1.)
    al=al*(nd.uniform_filter(al,5)>.3);ys,xs_=np.where(al>0);y0,y1,x0,x1=ys.min(),ys.max()+1,xs_.min(),xs_.max()+1;a,al=a[y0:y1,x0:x1],al[y0:y1,x0:x1];tw,th=round((x1-x0)/per),round((y1-y0)/per)
    q=lambda m:np.array(Image.fromarray(m.astype('float32')).resize((tw,th),Image.BOX));A=q(al);C_=np.dstack([q(a[...,c]*al)/np.maximum(A,1e-3) for c in range(3)])
    C_=np.array(Image.fromarray(np.clip(C_,0,255).astype('uint8')).filter(ImageFilter.UnsharpMask(1,45,2))).astype(float);mg=np.minimum(C_[...,0],C_[...,2])-C_[...,1];C_[...,2]-=np.maximum(mg-4,0)*.9;C_[...,0]-=np.maximum(mg-14,0)*.5
    L=(C_@L3)[...,None];o=np.dstack([(L+(C_-L)*.86)*gain,(A>.5)*255.]);o=o[:,::-1].copy() if flip else o;T_.CROWN[id(o)]=(o[...,3]>0)&(np.arange(th)[:,None]<th*roof);return o,tw/2,th-1
GD=os.environ.get('GUIDE');NEW=os.path.exists(RAW+'stalls2.png') or GD                   # GUIDE=1：斜めの店の絵が届く前に、下絵を仮に置いて並びを見る
if GD:ART['stalls2']=np.array(Image.open(R+'ArtSource/raw/ch1/pose/market_stalls2_guide.png').convert('RGB')).astype(float)
BIG=1.42                                    # 店の大きさ（下絵の 1.42 倍。横 122 ドットほど）
def shop(k,k0,fl):
    k=k if (NEW or k[0]!='n') else k0
    if k[0]=='n':return art('stalls2',3,2,int(k[1]),(3.6 if GD else 4.05)/BIG,(.50,.60,.52,.50,.62,.46)[int(k[1])],fl)
    return art('stalls',3,2,'ogsilx'.index(k[0]),5.04/BIG,.0 if k=='x' else .54,fl)
WELL=art('well',1,1,0,12.15/1.36,.40);PR=lambda i,fl=0:art('props',3,3,i,7.84/1.22,0.,fl);BAR,BARO,BKT,CR0,CR1,CR2,BEN,BENO,TIP=[PR(i) for i in range(9)];BEN2,BENO2,TIP2=PR(6,1),PR(7,1),PR(8,1)
def feet(x,Y,w,sd):                                                    # 足元：目地の草と、こぼれた砂
    q=np.random.RandomState(sd)
    for a in(-w,-w*.35,w*.4,w):T_.foot(im,x+OX+a+(q.rand()-.5)*6,Y+q.rand()*2,2.6,q,1.)
def stall(x,Y,sp,sd,k):
    w=sp[1]
    if k in('n0','n1','n2','n4','n5'):T_.shade(im,x+OX+5,Y-30,w*.86,32,.56);T_.shade(im,x+OX+2,Y-24,w*.62,22,.66);T_.put(im,sp,x+OX,Y);feet(x+(8 if k=='n2' else -12 if k=='n0' else 6),Y-3,w*.34,sd);return   # 斜めの店：床がひし形なので、影を奥へ寄せる
    T_.shade(im,x+OX+6,Y-9,w*1.02,17,.56);T_.shade(im,x+OX+3,Y-2,w*.92,6,.62);T_.put(im,sp,x+OX,Y);feet(x,Y+1,w*.8,sd)
for i,(x,y,k,k0,fl) in enumerate(STALLS+BACK):add(y+8,lambda Y,x=x,sp=shop(k,k0,fl),i=i,k=k:stall(x,Y,sp,i,k))
def small(sp,x,y,rx=11,ry=5,sd=0):add(y%H,lambda Y:(T_.shade(im,x+OX+3,Y-ry*.45,rx,ry,.58),T_.shade(im,x+OX+2,Y-ry*.9,rx*.8,ry*.8,.62),T_.put(im,sp,x+OX,Y),feet(x,Y+2,rx*.6,int(x*7+y)) if rx<20 and int(x+y)%2 else None))
add(WY+16,lambda Y:(T_.shade(im,WX+OX+2,Y-12,46,22,.54),T_.put(im,WELL,WX+OX+10,Y),feet(WX-4,Y-1,26,77)))
for sp,x,y,rx in((BKT,146,756,13),(BAR,66,1318,14),(BARO,82,1332,14),(CR1,160,1246,18),(CR0,150,1268,18),(CR2,74,1092,18),(BAR,166,966,14),(BARO,68,640,14),(CR0,88,356,18),(CR1,162,462,18),(BAR,160,196,14),(CR2,152,216,18),(BAR,62,86,14),
 (BEN,98,496,26),(BENO,164,548,26),(BENO2,54,436,26),(BEN2,152,300,26),(BEN,62,1168,26),(BENO,158,1100,26),(TIP,58,896,22),(TIP2,140,842,22),(TIP,84,30,22),(BAR,-86,1330,14),(CR0,-84,900,18),(CR2,310,560,18),(BAR,318,1246,14),(BARO,-82,520,14),(CR1,322,70,18)):small(sp,x,y,rx,7)
def dot(x,y,r,c_,sd):                                                 # 転がった実
    def f(Y):
        T_.shade(im,x+OX+1.5,Y+.5,r+1.5,r*.7+.6,.66)
        for a in range(-r,r+1):
            for b in range(-r,r+1):
                if a*a+b*b<=r*r+.6 and 0<=int(Y+b-r)<HH and 0<=int(x+OX+a)<W:im[int(Y+b-r),int(x+OX+a)]=np.array(c_)*(1.10 if a+b<-1 else .62 if a+b>1 else .88)*T_.SUN[int(Y+b-r),int(x+OX+a)]
    add(y%H,f)
g=np.random.RandomState(3)
for cx,cy,c_,m in((150,478,(204,170,88),5),(140,1284,(204,170,88),4),(88,1106,(120,140,82),4),(76,658,(200,166,88),3)):
    for i in range(m):dot(cx+g.randn()*13,cy+g.randn()*8,2,c_,i)
def lamp(Y0):                                                          # 灯がともったままの屋台：布の下と石畳に、灯りの輪
    x0,y0=(-6+52+OX,Y0-58);d=np.hypot((XX-x0)/84,(YY-y0-20)/46);w=np.clip(1-d,0,1)**1.5;w=np.round(w*9)/9;im[:]=np.clip(im*(1+np.array([.70,.45,.10])*w[...,None])+np.array([30,17,3])*w[...,None],0,255)
def wall(x0,x1,y,sd):                                                  # 広場の縁の低い石積み
    q=np.random.RandomState(sd);x=x0
    while x<x1:
        yy=y+3*math.sin(x*.05+sd);sp=[STN[q.randint(20)] for _ in range(3)];j=q.rand(4)
        if j[2]<.88:add(yy%H,lambda Y,x=x,sp=sp,j=j:(T_.shade(im,x+OX+4,Y+2,8,4,.66),T_.put(im,sp[0],x+OX-2,Y-5,.92),T_.put(im,sp[1],x+OX,Y+j[0]*1.5),T_.put(im,sp[2],x+OX+3,Y-7+j[1]*2,1.06)))
        if j[3]<.45:add((yy+2)%H,lambda Y,x=x:T_.foot(im,x+OX,Y+2,4,np.random.RandomState(int(x)+999),1.))
        x+=7.5+q.rand()*2.5
STN=G.STN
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
ly_=[y for x,y,k,k0,fl in STALLS if k=='n0'][0]
for k in(-1,0,1):
    if -120<ly_+M+k*H<HH+120:lamp(ly_+M+k*H)
out=np.round(np.dstack([np.clip(im,0,255),np.full((HH,W),255.)])[M:M+H]);Image.fromarray(out.astype('uint8')).save(OUT+'strip.png');T_.save_over(im,M,H,OUT+'strip_over.png')
open(OUT+'layout.txt','w').write(f'strip {W} {H} {START}\nlight 255 218 160 0.14\nfog 200 172 150 0.08\nnodepth\n')
a=(out[...,:3]@L3)/255;print('つなぎ目',round(float(np.abs(out[-1,:,:3]-out[0,:,:3]).mean()),1),'隣の行',round(float(np.abs(np.diff(out[:80,:,:3],axis=0)).mean()),1),'真ん中の明るさ',a[:,290:350].mean().round(2),'わき',a[:,215:255].mean().round(2))
