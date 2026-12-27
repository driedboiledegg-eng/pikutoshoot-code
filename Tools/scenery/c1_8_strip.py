# 1 章 8 面「村長の家の前」の背景：幅 20×長さ 48 ユニット（640×1536）を 1 枚。上下がつながる
#   進む順（下から上）は波の名前と合う：教会の前（7 面と同じ礼拝堂。灯りはもう掛かっていない）→ 村の衆（外へ出した机・農具）→ 村長と聖職者（戸の開いた村長の家）
#   村長の家と庭の物は開発者が生成する絵（下絵は c1_8_guides.py。GUIDE=1 で下絵を仮に置く）。ほかは 7 面の絵を使う
#   使い方：python3 c1_8_strip.py [出力フォルダー]（無ければ Assets/Resources/Scenery/C1_Stage08/）
import os,sys,math,numpy as np
from PIL import Image,ImageFilter
from scipy import ndimage as nd
from scipy.spatial import cKDTree
import c0_seal as s,land,softtree as T_
from c0_strip import N,X,J,SY,W,H,M,OX,J0,JH,D,GY,HZ,L3,tl_
from land import ss
from c_ground import R
import c1_6_props as G
OUT=(sys.argv[1].rstrip('/')+'/') if len(sys.argv)>1 else R+'Assets/Resources/Scenery/C1_Stage08/';os.makedirs(OUT,exist_ok=True);START=368;T=2*math.pi/H;U=X-OX
s.MOON=np.array([1.00,.86,.92]);s.AMB=np.array([.35,.34,.60])                # 日が沈んだ直後の青紫（6・7 面の夕日と見分ける。灯りだけが暖かい）
STEP=700                                                               # 村長の家の土台の前（割れ目はここで止まる）
HOUSES=[(-64,1330,'h2',1,1),(212,1176,'ch',0,0),(0,512,'cf',0,0),(286,470,'h2',0,1),(-58,330,'h1',0,0),(280,120,'h1',1,0)]   # (横, 手前の y, 絵, 何番目, 裏返すか)
# ── 石畳：ずらして並べた石を、いちばん近い中心で分ける（上下がつながる） ──
q=np.random.RandomState(47);SX,SJ=25.,JH/round(JH/21.);nr,nc=round(JH/SJ),int(W/SX)+4
P=np.array([((c_+.5*(r_%2)-1.5)*SX+(q.rand()-.5)*11,(r_+.5)*SJ+(q.rand()-.5)*8) for r_ in range(nr) for c_ in range(nc)]);n=len(P);PP=np.vstack([P,P-[0,JH],P+[0,JH]])
wx,wj=X+(N(13,9,9,2)-.5)*5,(J-J0)+(N(29,9,9,2)-.5)*5;d_,i_=cKDTree(PP*[1,1.12]).query(np.c_[wx.ravel()%1e9,(wj*1.12).ravel()],k=2);gapd=(d_[:,1]-d_[:,0]).reshape(D,W);ID=(i_[:,0]%n).reshape(D,W)
C=P[ID];dxs,djs=wx-C[...,0],((wj-C[...,1]+JH/2)%JH)-JH/2;rnd=q.rand(n,5)
cy_=(P[:,1]*GY)%H;cu_=P[:,0]-OX
WIDE=lambda y:44*np.exp(-((((y-600+H/2)%H)-H/2)/150.)**2)
edge=lambda u,y:np.abs(u-112)-(112+WIDE(y)+13*np.sin(y*T*3+np.sign(u-112))+9*np.sin(y*T*8+1))              # 0 より外は、敷石の無い草地
lv=lambda u,y:((y-(STEP+(u-112)*.16+7*np.sin(u*.045))+H/2)%H)-H/2      # 段差の線。負＝奥（高い側）
wd=lv(cu_,cy_);gone=(rnd[:,0]<.05)|(edge(cu_,cy_)+(rnd[:,1]-.5)*40>0);loose=np.clip((edge(cu_,cy_)+50)/50,0,1)
cov=ss((N(13,60,70,3,4.)+(N(41,12,12,2)-.5)*.35-.50)*7);st=~gone[ID];half=np.clip((gapd-(1.3+loose[ID]*2.+cov*1.3))/1.6,0,1);stone=st&(half>.0)      # cov＝土をかぶって、石がまばらに見える所
quiet=np.exp(-((U-112)/84)**4)
# ── 高さ：石は少し丸く、1 枚ずつ傾く。井戸の周りは丸ごと 1 段沈む ──
LV=lv(U,SY)+(N(41,14,14,2)-.5)*10;up=LV*0
z=(N(5,60,60,2,7.)-.5)*5+np.where(st,ss(half)*.7,(N(41,8,8,2)-.5)*1.4);z=nd.gaussian_filter(z,.4)+up*15
crk=np.zeros((D,W))                                                    # 下から走ってきた割れ目が、村長の家の土台の手前で止まる
def crack(pts,w0,w1,sd):
    q=np.random.RandomState(sd);p=np.array(pts,float);dl=np.r_[0,np.cumsum(np.hypot(*np.diff(p,axis=0).T))];t=np.arange(0,dl[-1],1.);n_=nd.gaussian_filter1d(q.randn(len(t)),2.2)*7+nd.gaussian_filter1d(q.randn(len(t)),9)*20
    for x_,y_,f in zip(np.interp(t,dl,p[:,0])+n_,np.interp(t,dl,p[:,1]),t/dl[-1]):
        w=w0+(w1-w0)*f;x0,y0=int(x_+OX),int(y_/GY+J0)
        for k in(-JH,0,JH):
            if 5<x0<W-6 and 5<y0+k<D-6:Yg,Xg=np.mgrid[-5:6,-5:6];crk[y0+k-5:y0+k+6,x0-5:x0+6]=np.maximum(crk[y0+k-5:y0+k+6,x0-5:x0+6],np.clip(w-np.hypot(Xg,Yg),0,1.5)/1.5)
crack([(236,1040),(178,985),(196,930),(120,862),(132,800),(96,730),(100,650),(72,580),(66,536)],4.6,1.3,1);crack([(120,862),(70,850),(30,872),(-30,858)],3.,1.,2);crack([(132,800),(190,772),(206,740)],2.6,.9,3)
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
E_=edge(U,SY);gm=np.clip((N(13,20,24,3,8.)-.5)*1.5+.10+np.clip((E_-58)/30+.4,0,1)*.70,0,.92);gm=np.where(stone,gm*np.clip((N(5,14,16,2,4.)-.70)*5,0,.5)*(1-quiet),gm*(1-.55*quiet)*np.where(st,.62,1.));gm=np.where(hole,0,gm)
gc=np.stack([104+f1*30+big*24,112+f1*34+big*24,58+f1*20+big*10],-1);col=col*(1-gm[...,None]*.85)+gc*gm[...,None]*.85
rim=0*LV*(.55+.6*(N(41,9,9,2,3.)-.5));col=col*(1-.62*np.clip(rim,0,1))[...,None]            # 段差の面は土の影
col=np.where(hole[...,None],np.array([62,52,44.]),col)
lit=(.20+.80*dif)*(1-sh*.60)-occ;lit*=(1-band*.24)*(1-np.clip((np.abs(U-112)-150)/160,0,1)*.24);lit=np.clip(lit,0,1)
JO=(st&~stone)|(st&(gapd<2.0))|hole;top=np.dstack([s.light(np.clip(col,0,255),lit),hole*1.,gm,lit,JO*1.])   # 7 枚目＝石の目地（村長の号令の灯が走る所）;top[...,:3]=land.flat(top[...,:3],7.,3,hole|stone)
im=np.zeros((H+M*2+140,W,7));nt=nd.gaussian_filter(np.random.RandomState(4).rand(im.shape[0]%H+H,W),(1.1,1.8),mode='wrap');nt=(nt-nt.min())/(nt.max()-nt.min())
xs=np.arange(W);sy=SY-z*HZ+M+60
for j in range(D-1):
    a=np.round(sy[j]).astype(int);n_=np.maximum(np.round(sy[j+1]).astype(int)-a,1)
    for q_ in range(int(n_.max())):
        yy=a+q_;ok=(q_<n_)&(yy>=0)&(yy<im.shape[0]);im[yy[ok],xs[ok]]=top[j][ok]
        cl=ok&(n_>4)&(q_>0)                                             # 段差の面：崩れた土に小石がまじる（上の色を縦に引き伸ばさない）
        if cl.any():
            v_=nt[(yy[cl]-60-M)%H,xs[cl]];f_=q_/n_[cl];g_=np.where(v_>.62,118.,64+44*v_)*(1.-.42*f_);im[yy[cl],xs[cl],:3]=np.round(g_/9)[:,None]*9*np.where(v_[:,None]>.62,np.array([.98,.93,.84]),np.array([1.05,.82,.62]))
im=im[60:60+H+M*2];HH=im.shape[0];hs=im[...,3]>.5;gg=im[...,4];lt=im[...,5];JM=im[...,6]>.5;im=im[...,:3].copy();YY,XX=np.mgrid[0:HH,0:W]
land.blades(im,gg,lt,hs,[(1,120000,lambda g,c:(g>.15)*g*(.25+.75*c)*.80,2,4),(2,60000,lambda g,c:(g>.66)*(.25+c*c)*.7,5,8)],(68,78,42),(134,122,64))
T_.SUN=np.array([.92,.87,1.00])*(1-np.clip((np.abs(XX-OX-112)-150)/160,0,1)*.22)[...,None]
# ── 物 ──
it=[];add=lambda y,f:it.append((y,f));OV=[]
# 開発者が生成した絵（ArtSource/raw/ch1/market_*.png）を、下絵と同じ比で 32 ドットにする。per＝絵の何ドットが 1 ドットか、roof＝上から何割が頭の上に来るか
RAW=R+'ArtSource/raw/ch1/market_';ART={}
def art(f,cols,rows,i,per,roof=0.,flip=0,gain=1.,box=None,wide=0):     # box＝絵の中の切り出す所（0〜1）、wide＝出来上がりの横幅（ドット）
    if f not in ART:ART[f]=np.array(Image.open(RAW+f+'.png').convert('RGB')).astype(float)
    a=ART[f];h,w=a.shape[0]//rows,a.shape[1]//cols;a=a[i//cols*h:(i//cols+1)*h,i%cols*w:(i%cols+1)*w] if box is None else a[int(box[1]*a.shape[0]):int(box[3]*a.shape[0]),int(box[0]*a.shape[1]):int(box[2]*a.shape[1])];mg=np.minimum(a[...,0],a[...,2])-a[...,1];al=np.where(mg>60,0.,1.)
    al=al*(nd.uniform_filter(al,5)>.3);ys,xs_=np.where(al>0);y0,y1,x0,x1=ys.min(),ys.max()+1,xs_.min(),xs_.max()+1;a,al=a[y0:y1,x0:x1],al[y0:y1,x0:x1];per=(x1-x0)/wide if wide else per;tw,th=round((x1-x0)/per),round((y1-y0)/per)
    q=lambda m:np.array(Image.fromarray(m.astype('float32')).resize((tw,th),Image.BOX));A=q(al);C_=np.dstack([q(a[...,c]*al)/np.maximum(A,1e-3) for c in range(3)])
    C_=np.array(Image.fromarray(np.clip(C_,0,255).astype('uint8')).filter(ImageFilter.UnsharpMask(1,45,2))).astype(float);mg=np.minimum(C_[...,0],C_[...,2])-C_[...,1];C_[...,2]-=np.maximum(mg-4,0)*.9;C_[...,0]-=np.maximum(mg-14,0)*.5
    L=(C_@L3)[...,None];o=np.dstack([(L+(C_-L)*.86)*gain,(A>.5)*255.]);o=o[:,::-1].copy() if flip else o;T_.CROWN[id(o)]=(o[...,3]>0)&(np.arange(th)[:,None]<th*roof);return o,tw/2,th-1
GD=os.environ.get('GUIDE');GD=os.environ.get('GUIDE')
def pic(n,box,wide,roof,fl=0,gain=1.):                                          # 絵が無ければ下絵を仮に使う
    k='v:'+n
    if k not in ART:p=R+'ArtSource/raw/ch1/village_'+n+'.png';ART[k]=np.array(Image.open(p if os.path.exists(p) and not GD else R+'ArtSource/raw/ch1/pose/village_'+n+'_guide.png').convert('RGB')).astype(float)
    if n=='chapel' and ART[k].shape[0]==1254:ART[k][864:948,106:176]=(255,0,255)          # 掛け場所の最後の 1 つは、もう持ち出された
    return art(k,1,1,0,1,roof,fl,gain,box,wide)
HP={('h1',0):('houses1',(0,0,.585,1),238),('h1',1):('houses1',(.59,0,1,1),170),('h2',0):('houses2',(0,0,.5,1),234),('h2',1):('houses2',(.503,0,1,1),204),('ch',0):('chapel',(0,0,1,1),230),('cf',0):('chief',(0,0,1,1),240)}
house=lambda k,i,fl:pic(*HP[k,i],.60,fl)
PB=[((0,0,.31,.5),97),((.31,0,.665,.5),150),((.67,0,1,.5),118),((0,.5,.31,1),94),((.33,.5,.65,1),76),((.7,.5,1,1),36)];PR=lambda i,fl=0:pic('props',*PB[i],.0,fl,.76 if i==1 else 1.);WOODP,WASH,BARR,CART,CHOP,LAMPS=[PR(i) for i in range(6)];WOODP2,CHOP2,CART2=PR(0,1),PR(4,1),PR(3,1)
QB=[((0,0,.36,.5),104),((.36,0,.66,.5),88),((.68,0,1,.5),80),((0,.5,.36,1),86),((.40,.5,.60,1),38),((.70,.5,1,1),46)];QR=lambda i,fl=0:pic('chief_props',*QB[i],.0,fl)
TABLE,RACK,POSTS,CALL,FIRE,PILLAR=[QR(i) for i in range(6)];PILLAR2=QR(5,1)
MK=lambda i,fl=0:art('props',3,3,i,7.84/1.22,0.,fl);BAR,BARO,BKT,CR0=[MK(i) for i in range(4)]
def feet(x,Y,w,sd):                                                    # 足元：目地の草と、こぼれた砂
    q=np.random.RandomState(sd)
    for a in(-w,-w*.35,w*.4,w):T_.foot(im,x+OX+a+(q.rand()-.5)*6,Y+q.rand()*2,2.6,q,1.)
def house_(x,Y,sp,sd):w=sp[1];T_.shade(im,x+OX+8,Y-46,w*.98,54,.52);T_.shade(im,x+OX+2,Y-34,w*.78,38,.62);T_.put(im,sp,x+OX,Y);feet(x,Y-6,w*.5,sd)
for i,(x,y,k,j,fl) in enumerate(HOUSES):add(y+6,lambda Y,x=x,sp=house(k,j,fl),i=i:house_(x,Y,sp,i))
def small(sp,x,y,rx=11,ry=5,sd=0):add(y%H,lambda Y,b=(11 if rx in(36,40,44) else 0):(T_.shade(im,x+OX+3,Y-b-ry*.45,rx,ry,.58),T_.shade(im,x+OX+2,Y-b-ry*.9,rx*.8,ry*.8,.62),T_.put(im,sp,x+OX,Y),feet(x,Y+2,rx*.6,int(x*7+y)) if rx<20 and int(x+y)%2 else None))
for sp,x,y,rx in((BARR,14,1160,44),(BKT,64,1186,13),(LAMPS,190,1300,14),(CR0,48,1400,18),(PILLAR,22,918,18),(PILLAR2,206,900,18),(TABLE,22,816,46),(RACK,216,822,42),(BARO,176,868,14),(FIRE,184,566,13),(POSTS,208,662,34),(CALL,24,676,30),(WOODP,216,320,40),(CART2,28,190,36),(CHOP,180,216,26),(BAR,170,30,14),(LAMPS,60,40,14)):small(sp,x,y,rx,8)
def dot(x,y,r,c_,sd):                                                 # 転がった実
    def f(Y):
        T_.shade(im,x+OX+1.5,Y+.5,r+1.5,r*.7+.6,.66)
        for a in range(-r,r+1):
            for b in range(-r,r+1):
                if a*a+b*b<=r*r+.6 and 0<=int(Y+b-r)<HH and 0<=int(x+OX+a)<W:im[int(Y+b-r),int(x+OX+a)]=np.array(c_)*(1.10 if a+b<-1 else .62 if a+b>1 else .88)*T_.SUN[int(Y+b-r),int(x+OX+a)]
    add(y%H,f)
def lamp(x,Y0,r=84,k=1.):                                              # 灯りの輪
    d=np.hypot((XX-x-OX)/r,(YY-Y0)/(r*.55));w=np.clip(1-d,0,1)**1.4*k*1.25;w=np.round(w*9)/9;im[:]=np.clip(im*(1+np.array([.88,.46,-.34])*w[...,None])+np.array([36,19,0])*w[...,None],0,255)
def wall(x0,x1,y,sd):                                                  # 広場の縁の低い石積み
    q=np.random.RandomState(sd);x=x0
    while x<x1:
        yy=y+3*math.sin(x*.05+sd);sp=[STN[q.randint(20)] for _ in range(3)];j=q.rand(4)
        if j[2]<.88:add(yy%H,lambda Y,x=x,sp=sp,j=j:(T_.shade(im,x+OX+4,Y+2,8,4,.66),T_.put(im,sp[0],x+OX-2,Y-5,.92),T_.put(im,sp[1],x+OX,Y+j[0]*1.5),T_.put(im,sp[2],x+OX+3,Y-7+j[1]*2,1.06)))
        if j[3]<.45:add((yy+2)%H,lambda Y,x=x:T_.foot(im,x+OX,Y+2,4,np.random.RandomState(int(x)+999),1.))
        x+=7.5+q.rand()*2.5
STN=G.STN
for x0,x1,y,sd in((-206,2,908,1),(228,430,892,2),(-206,-120,1100,3),(318,430,1000,4),(-206,-150,210,5),(360,430,330,6)):wall(x0,x1,y,sd)
g=np.random.RandomState(21)
for i in range(30):
    x=(-176-g.rand()*50) if i%2 else(400+g.rand()*50);y=g.rand()*H;r,h,c=8+g.rand()*4,72+g.rand()*24,(36+g.rand()*14 if g.rand()<.5 else 0)
    def tr_(Y,x=x,r=r,h=h,c=c,i=i):
        q=np.random.RandomState(i);dim=np.array([.92,.88,.84])
        if not c:T_.shade(im,x+OX+3,Y+1,22,8);T_.put(im,T_.get('bush',i,2,0,16+i%8),x+OX,Y+2,dim);return
        T_.shade(im,x+OX+4,Y+2,r*2.6,r*1.1);T_.put(im,T_.get('tree',i,r,h*HZ,c),x+OX,Y,dim);T_.foot(im,x+OX,Y,r,q,1.)
    add(y,tr_)
T_.OVER=np.zeros((HH,W),bool)
def put_(im,*a,_p=T_.put,**k):                                         # 物が載った所の目地は消す
    b=im.copy();r_=_p(im,*a,**k);JM[(np.abs(im-b).max(-1)>.5)]=False;return r_
T_.put=put_
for y,f in sorted([(y+M+k*H,f) for y,f in it for k in(-1,0,1) if -20<y+M+k*H<HH+150],key=lambda q:q[0]):f(int(y))
# 夕闇：灯り以外を青紫に沈める。明るい黄色（窓・戸・火）はそのまま残す
fire=np.clip((im[...,0]-im[...,2]-34)/26,0,1)*np.clip((im[...,0]-176)/24,0,1);fire=nd.gaussian_filter(fire,.6)[...,None];g_=(im@L3)[...,None]
im[:]=(g_+(im-g_)*.80)*np.array([.86,.90,1.13])*(1-fire)+im*np.array([1.08,1.02,.66])*fire
def flame(x,Y0,r=9):                                                   # 灯籠の紙に火をともす
    w=np.clip(1.25-np.hypot((XX-x-OX)/r,(YY-Y0)/r),0,1)*np.clip(((im@L3)-88)/30,0,1);im[:]=im*(1-w[...,None])+np.array([255,206,112.])*w[...,None]
for x,y in((22,860),(206,842),(190,1261),(60,1)):
    for q_ in(-1,0,1):
        if -20<y+M+q_*H<HH+20:flame(x,y+M+q_*H)
for x,y,r,k in((164,1174,100,.9),(193,1089,52,.7),(190,1298,56,.42),(190,1262,15,.8),(60,38,56,.42),(60,2,15,.8),   # 地面に落ちる灯り
 (18,526,130,1.2),(22,478,38,.6),(-70,462,40,.5),(-28,466,30,.5),(22,916,74,.85),(22,856,22,.8),(206,898,74,.85),(206,838,22,.8),(184,564,76,.85),(-50,318,60,.5),(250,108,60,.5),(256,462,60,.5)):
    for q_ in(-1,0,1):
        if -120<y+M+q_*H<HH+120:lamp(x,y+M+q_*H,r,k)
out=np.round(np.dstack([np.clip(im,0,255),np.full((HH,W),255.)])[M:M+H]);Image.fromarray(out.astype('uint8')).save(OUT+'strip.png');T_.save_over(im,M,H,OUT+'strip_over.png')
Image.fromarray((JM[M:M+H]*255).astype('uint8')).save(OUT+'strip_joint.png');open(OUT+'layout.txt','w').write(f'strip {W} {H} {START}\nlight 214 186 226 0.12\nfog 150 142 178 0.10\nnodepth\n')
a=(out[...,:3]@L3)/255;print('つなぎ目',round(float(np.abs(out[-1,:,:3]-out[0,:,:3]).mean()),1),'隣の行',round(float(np.abs(np.diff(out[:80,:,:3],axis=0)).mean()),1),'真ん中の明るさ',a[:,290:350].mean().round(2),'わき',a[:,215:255].mean().round(2))
