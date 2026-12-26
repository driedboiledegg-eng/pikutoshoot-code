# 2 章 4 面の背景をゲーム用に書き出す：幅 20×長さ 48 ユニットの 1 枚絵（上下がつながる）＋揺れる物の絵＋並べ方
#   出力 → Assets/Resources/Scenery/C2_Stage04/（strip.png の透明度＝水の深さ。1＝水でない所）
import os,math;os.environ['MODE']='Gjoin'
import numpy as np
from PIL import Image
from scipy import ndimage as nd
import c_river as c
from c_ground import R,C,ramp,stone,paste,MOSS,Nz,n1,n2,n3,n4
OUT=R+'Assets/Resources/Scenery/C2_Stage04/';os.makedirs(OUT,exist_ok=True)
W,H=640,1536;OX,OY=208,300;START=256   # OX,OY＝見本の画面（224×484）を置く所。START＝自機が始まる高さ（下から）
X,Y=np.meshgrid(np.arange(W)+.5,np.arange(H)+.5);c.W,c.H,c.X,c.Y=W,H,X,Y
GR={i:np.random.RandomState(i).rand(256,256) for i in(3,11,23,37)}
def N(i,sx,sy,o=1,ox=0.,x=None,y=None):   # 上下がつながるノイズ
    x=X if x is None else x;y=Y if y is None else y;t=0;a=.5;n=0;P=max(1,round(H/sy))
    for k in range(o):
        u=x/sx*2**k+ox+k*17;v=y/H*P*2**k;q=P*2**k;I=np.floor(u).astype(int);J=np.floor(v).astype(int);fu=u-I;fv=v-J;fu=fu*fu*(3-2*fu);fv=fv*fv*(3-2*fv);g=lambda a_,b_:GR[i][(b_%q)%256,a_%256]
        t=t+a*((g(I,J)*(1-fu)+g(I+1,J)*fu)*(1-fv)+(g(I,J+1)*(1-fu)+g(I+1,J+1)*fu)*fv);n+=a;a/=2
    return t/n
def gs(cy,s,a):d=np.abs(Y-cy);d=np.minimum(d,H-d);return a*np.exp(-(d/s)**2)
o_=lambda y:y+OY
wL=5+gs(o_(74),32,54)+gs(o_(262),36,44)+gs(o_(470),40,64)+gs(1000,46,28)+gs(1190,40,52)+gs(1400,46,20)+gs(130,48,40)+(N(11,1e9,30)-.5)*12
wR=7+gs(o_(206),46,60)+gs(o_(20),34,12)+gs(o_(440),30,36)+gs(o_(318),34,8)+gs(930,44,22)+gs(1090,46,12)+gs(1345,42,58)+gs(130,40,30)+gs(1490,34,16)+(N(23,1e9,30)-.5)*12
raw=np.maximum(OX+wL-X,X-(OX+224-wR));ht=np.clip(raw/62,-.62,.6)+(N(3,20,17,4)-.5)*.42;land=ht>0
rr=np.random.RandomState(8)
def wp(im,a,x,y,al=1):   # 上下の端をまたいで貼る
    paste(im,a,x,y,al)
    if y<0:paste(im,a,x,y+H,al)
    if y+a.shape[0]>H:paste(im,a,x,y-H,al)
# ── 水
wat=ramp([0x2f4a50,0x37575c,0x416367,0x4b7070,0x587d79,0x678c83,0x789c8f],.7+np.clip(np.minimum(ht,0)+.62,-.3,.65)*5.4+(N(11,34,80,3)-.5)*3.6)
q4=N(37,34,34)
for i in range(1500):
    x,y=rr.randint(190,450),6+rr.rand()*(H-12);r=2+rr.rand()**2*7;q=q4[int(y),int(x)]
    if q>.52:stone(wat,x,y,r,r*.68,1,i,0,.25,.16+.3*(q-.5)*2)
# ── 岸の模様（元絵を、上下左右がつながるように混ぜる）
tl=np.array(Image.open(R+'ArtSource/raw/ch2/river_l1.png').convert('RGB').resize((320,192),Image.BOX)).astype(float);h,w=tl.shape[:2];tx,ty=np.meshgrid(np.arange(w),np.arange(h));e=np.minimum(np.minimum(tx,w-1-tx)/26,np.minimum(ty,h-1-ty)/18)+(np.random.RandomState(2).rand(h//4+1,w//4+1).repeat(4,0).repeat(4,1)[:h,:w]-.5)*.9
tl=np.where((e>.55)[...,None],tl,np.roll(tl,(h//2,w//2),(0,1)));tl=np.tile(tl,(H//h,W//w+1,1))[:H,:W]
l_=(tl@np.array([.3,.59,.11]))[...,None];t=(l_+(tl-l_)*.55);t=88+(t-88)*.8;hp=np.pad(ht,((1,1),(1,1)),'wrap');hs=np.gradient(hp);lt=1+np.clip((hs[1]*3+hs[0]*4)[1:-1,1:-1]*np.clip(1-ht*2.2,0,1),-.35,.3)
t=t*(.86*lt)[...,None];t=np.where((ht<.06)[...,None],t*.62,np.where((ht<.12)[...,None],t*.84,t));t=c.soft(t,.5)
sb=np.clip((ht+.24)/.24,0,1)*(ht<=0)*.34;wat=wat*(1-sb[...,None])+(t*np.array([.72,.98,.95]))*sb[...,None]
# ── 根（見本と同じ形を、見本の場所へ。start の岸の木の分も足す）
rt=[([(x+OX,y+OY) for x,y in ps],a,b) for ps,a,b in c.ROOTS]
RM,RS,RF=c.rootmap(rt);c.RS=RS;bk=c.bark()
a=(np.clip(.8+ht*.9,.42,.8)*(1-RF*.4))*RM;sh=np.roll(RM,(2,1),(0,1))&~RM;wat[sh]*=.8;wat=wat*(1-a[...,None])+bk*np.array([.66,.86,.82])*a[...,None]
s_=(ht>-.075)&~land;wat[s_]=wat[s_]*.6+C(0x7a9686)*.4   # 波打ち際
full=wat.copy();full[land]=t[land]
far=np.clip((raw-34)/70,0,1);gr=land&(N(37,20,16,4)>.60-np.clip(ht,0,.4)*.5-far*.3)&(ht>.09);full[gr]=(full*.55+ramp(MOSS,1.2+(N(11,3,2.4,2)-.3)*2.4)*.5)[gr];full*=(1-far*.22)[...,None]
up=RM&(ht>-.05);sh=np.roll(up,(2,1),(0,1))&~up;full[sh]*=.66;full[up]=bk[up];ol=up&~(np.roll(up,1,0)&np.roll(up,-1,0)&np.roll(up,1,1)&np.roll(up,-1,1));full[ol]=full[ol]*.55+C(0x24291f)*.45
V={}
def v2(n,w,lit=.8,sat=.66):
    k=(n,w,lit,sat)
    if k not in V:V[k]=c.v2(n,w,lit,sat)
    return V[k].copy()
def flip(a):return a[:,::-1] if rr.rand()<.5 else a
ln=land.copy()
for y_,x_ in sorted((rr.rand()*H,rr.rand()*W) for _ in range(2600)):   # 小石・草
    k=ht[int(y_),int(x_)]
    if .08<k and rr.rand()<.5:
        z=9+rr.rand()**2*13;g_=rr.rand()<.3+far[int(y_),int(x_)]*.4;q=flip(v2('grass' if g_ else rr.choice(['boulder','pebbles','pebbles']),max(8,round(z*1.15)),.62 if g_ else .8,.52 if g_ else .66));wp(full,q,x_-z/2,y_-z*.6)
for y_,x_ in sorted((rr.rand()*H,190+rr.rand()*260) for _ in range(5400)):   # 岸の際
    k=ht[int(y_),int(x_)]
    if -.1<k<.09 and rr.rand()<.42:
        n='grass' if k>0 and rr.rand()<.42 else 'pebbles';q=flip(v2(n,rr.randint(8,17),(.62 if n=='grass' else .74) if k>0 else .6));wp(full,q,x_-q.shape[1]/2,y_-q.shape[0],1 if k>-.03 else .6)
STEPS=[(x+OX,y+OY) for x,y in c.STEPS]
# 始まりの所：右岸から左岸へ渡る、所々欠けた古い渡り
STEPS+=[(372,1322),(354,1303),(338,1281),(327,1256),(306,1228),(290,1206),(268,1192)]
SZ=[31,24,28,22,30,26,20,29,32,28,23,27,31,29,22,27,20,26,30,28]
for x,y in STEPS:
    for _ in range(3):a=rr.rand()*6.28;q=v2('pebbles',rr.randint(9,16),.55);wp(full,q,x+math.cos(a)*17-q.shape[1]/2,y-4+math.sin(a)*9-q.shape[0]/2,.55)
e=np.hypot((X-191-OX)/62,(Y-214-OY)/26);full*=np.where(e<1,.8,1)[...,None]*np.where((e<1.12)&(N(11,6,5)>.5),.92,1)[...,None]
for i in range(70):
    x,y=191+OX+rr.randn()*34,216+OY+rr.randn()*17;full[int(y),int(x):int(x)+2]=C([0x7f8a4a,0x8d7a42,0x66733f][i%3])
for i,(x,y) in enumerate(STEPS):
    q=v2(f'step{(i*2)%3}',SZ[i],.72);q=q[:,::-1] if i%2 else q;e=np.hypot((X-x-1)/(q.shape[1]*.54),(Y-y+2)/7.5)<1;full[e]*=.7;wp(full,q,x-q.shape[1]/2,y-q.shape[0]+2)
# ── 置き物（絵, x, 足元 y, 種類, 名前）。種類 reed＝揺れる・boat＝上下に揺れる・''＝焼き込む
IT=[]
kinds={(v2('reeds',w).shape):w for w in(30,32,34,36,40,44)}
def reed(w,x,y,f=0):a=v2('reeds',w);IT.append([a[:,::-1] if f else a,x,y,'reed',f'reeds{w}',f])
def st(a,x,y):IT.append([a,x,y,'','b' if a.shape[0]==round(a.shape[1]*.52) else '',0])
gA=lambda w:v2('grass',w,.64,.52)
for a_,x_,y_,k_ in c.IT:   # 見本の画面の物。葦は幅で見分ける
    if k_=='reed':
        w=a_.shape[1];f=int(np.abs(a_[...,3]-v2('reeds',w)[...,3]).sum()>0);reed(w,x_+OX,y_+OY,f)
    elif k_=='boat':IT.append([a_,x_+OX,y_+OY,'boat','boat',0])
    else:IT.append([a_,x_+OX,y_+OY,'','b' if k_=='b' else '',0])
b=c.bush
for a_ in[(b(54),205,1010),(b(46,.6,1),438,935),(b(60,.6),212,1175),(b(50,.6,1),226,1236),(b(58),440,1312),(b(48,.6,1),430,1385),(b(50,.6),206,1420),(b(46),440,1090),(b(56,.6,1),206,130),(b(48),432,150),(b(50,.6),204,20),(b(44),438,1500),
          (v2('stele',30),405,1335),(v2('stack',34),232,1160),(v2('boulder',34),245,1010),(v2('boulder',28),398,1368),(v2('boulder',30),412,940),(v2('boulder',26),236,118),(v2('boulder',32),410,120),(gA(26),258,1204),(gA(24),384,1340),(gA(24),232,996),(gA(26),416,960),(gA(24),404,140),(gA(26),232,146),(gA(22),420,1100),(v2('boulder',24),222,1396)]:st(*a_)
d=v2('drift',66)[:,::-1];st(d,412,1040)
for a_ in[(44,236,1030),(36,262,1182),(40,220,1206,1),(44,418,1362,1),(34,384,1318),(38,414,926),(32,428,1106,1),(40,226,1432),(44,240,126,1),(36,252,150),(40,408,112),(34,422,1512,1),(32,222,1380,1)]:reed(*a_)
P_=v2('post',17);st(P_,361,1346);st(P_[:,::-1],250,1168)   # 渡りの両端の杭
# 岸の奥：草と茂み → 森の縁（木の葉の塊）
pt=[]
for _ in range(4000):
    x,y=rr.rand()*W,rr.rand()*H
    if raw[int(y),int(x)]<46+rr.rand()*14 or (x>340 and abs(y-OY-150)<95 and x<470):continue
    edge=raw[int(y),int(x)]>84;g_=30 if edge else 26
    if any(abs(x-a)<g_ and min(abs(y-b_),H-abs(y-b_))<g_*.62 for a,b_ in pt):continue
    pt.append((x,y));f=int(rr.rand()<.5);st(b(rr.randint(74,104) if edge else rr.randint(38,60),(.42 if edge else .55)+rr.rand()*.08,f),x,y+(16 if edge else 0))
IT.sort(key=lambda o:o[2])
def box(o):h,w=o[0].shape[:2];return o[1]-w/2,o[2]-h,o[1]+w/2,o[2]
for i,o in enumerate(IT):   # 手前に焼き込む物がある葦は、揺らさず焼き込む
    if o[3]!='reed':continue
    x0,y0,x1,y1=box(o)
    for p in IT[i+1:]:
        a0,b0,a1,b1=box(p)
        if p[3]=='' and min(x1,a1)-max(x0,a0)>5 and min(y1,b1)-max(y0,b0)>6:o[3]='';break
# 映り込み → 影 → 絵
wm=~((np.abs(full-wat).sum(2)>.5)|land)
for a,x,y,k,n,f in IT:
    if n=='b' or raw[min(H-1,max(0,int(y)))%H,min(W-1,max(0,int(x)))]>30:continue
    r=a[::-1][:52].copy();r[...,:3]=r[...,:3]*.5+C(0x2c454a)*.5;r[...,3]*=np.linspace(1,0,r.shape[0])[:,None];im=full.copy();wp(im,r,x-r.shape[1]/2,y-2,.62);full[wm]=im[wm]
sol=~wm;foot=sol.copy()   # foot＝水に触れている所（波はここから広がる。木の葉や杭の上には出さない）
def shade(x,y,w):
    y0,y1=int(y-10),int(y+8);ys=np.arange(y0,y1)%H;e=np.hypot((X[ys]-x-2)/(w*.44),((np.arange(y0,y1)+.5)[:,None]-y+2)/5.2)<1;s=full[ys];s[e]*=.72;full[ys]=s
for a,x,y,k,n,f in IT:
    if n!='b':shade(x,y,a.shape[1])
    if k=='':
        wp(full,a,x-a.shape[1]/2,y-a.shape[0]);m=np.zeros((H,W,3));q=a.copy();q[...,:3]=1;wp(m,q,x-a.shape[1]/2,y-a.shape[0]);sol|=m[...,0]>.5;foot|=(m[...,0]>.5)&(Y>y-8)&(Y<y+2)&(n!='b')
for a,x,y,k,n,f in IT:   # 上の端の物の頭は、下の端の物より手前
    if k=='' and y-a.shape[0]<0:paste(full,a,x-a.shape[1]/2,y-a.shape[0]+H)
for a,x,y,k,n,f in IT:   # 下の端からはみ出した足元（一番手前）
    if k=='' and y>H and y-H<a.shape[0]:
        paste(full,a,x-a.shape[1]/2,y-a.shape[0]-H)
        for o in IT:
            if o[3]=='' and o[2]>=y-H and o[2]<120:paste(full,o[0],o[1]-o[0].shape[1]/2,o[2]-o[0].shape[0])
# 境の縄
def rope(im,a,b,d):
    n=int(max(abs(b[0]-a[0]),abs(b[1]-a[1])))*2;f=np.linspace(0,1,n);x=np.round(a[0]+(b[0]-a[0])*f).astype(int);y=np.round(a[1]+(b[1]-a[1])*f+4*d*f*(1-f)).astype(int);m=(x>=0)&(x<im.shape[1])&(y>=0)&(y<im.shape[0]-1);x,y=x[m],y[m]
    im[y+1,x,:3]=C(0x463f31);im[y,x,:3]=np.where((x//2%2==0)[:,None],C(0xa39877),C(0x82785c))
    if im.shape[2]==4:im[y,x,3]=255;im[y+1,x,3]=255
    else:sol[y,x]=True;sol[y+1,x]=True
ps=[(x+OX,y+OY-18) for x,y in c.POSTS]
for a,b_,d in[((OX-40,OY+182),ps[0],6)]+[(a,b_,5) for a,b_ in zip(ps,ps[1:])]+[(ps[-1],(OX+169,OY+184),3)]:rope(full,a,b_,d)
# ── 透明度＝水の深さ（0.5＝岸の線）。石・杭のまわりにも波の線が出るよう、近さで底上げ
dist=nd.distance_transform_edt(~np.vstack([foot]*3))[H:2*H];hw=np.maximum(np.where(sol,0,ht),-dist/62-.012)
A=np.where(sol,1.,np.clip(.5+hw*.8,.02,.49));o=np.dstack([np.clip(full,0,255),A*255]);Image.fromarray(np.round(o).astype('uint8')).save(OUT+'strip.png')
# 木の見張り台の、足場から上（頭の上に来る所）：敵・自機・武器より手前に出す（strip_over.png）
i_=max((i for i,o_ in enumerate(IT) if o_[3]=='' and o_[4]!='b'),key=lambda i:IT[i][0].shape[0]);a,x,y=IT[i_][:3];ov=np.zeros((H,W,3));q=a.copy();q[int(a.shape[0]*.60):]=0;q[...,:3]=1;paste(ov,q,x-a.shape[1]/2,y-a.shape[0])
for a2,x2,y2,k2,n2,f2 in IT[i_+1:]:
    if k2=='':m=np.zeros((H,W,3));q=a2.copy();q[...,:3]=1;paste(m,q,x2-a2.shape[1]/2,y2-a2.shape[0]);ov[m[...,0]>.3]=0
ov=ov[...,0]>.5;print('見張り台',a.shape,x,y,ov.sum());Image.fromarray(np.round(np.dstack([np.clip(full,0,255)*ov[...,None],ov*255.])).astype('uint8')).save(OUT+'strip_over.png')
# ── 揺れる物
lines=[f'strip {W} {H} {START}','home 744'];PAD=6;done=set()
for a,x,y,k,n,f in IT:
    if k=='':continue
    if k=='boat':   # 舟は縄ごと揺らす
        h,w=a.shape[:2];e=np.zeros((h+34,w+20,4));e[34:,10:10+w]=a;tx=lambda px,py:(px-(x-w/2)+10,py-(y-h)+34);rope(e,tx(OX+213,OY+306),tx(OX+221,OY+337),4);Image.fromarray(e.astype('uint8')).save(OUT+'boat.png');lines.append(f'boat boat {round(x)} {round(y)} 0');continue
    if n not in done:
        q=v2('reeds',int(n[5:]));e=np.zeros((q.shape[0],q.shape[1]+PAD*2,4));e[:,PAD:-PAD]=q;Image.fromarray(e.astype('uint8')).save(OUT+n+'.png');done.add(n)
    lines.append(f'reed {n} {round(x)} {round(y)} {f}')
open(OUT+'layout.txt','w').write('\n'.join(lines)+'\n')
# ── 水の動きに使うノイズ（128 ドット。くり返せる）
g=np.random.RandomState(77).rand(128,128,3);Image.fromarray((g*255).astype('uint8')).save(R+'Assets/Resources/Scenery/noise.png')
print(len(lines)-1,'個が揺れる／焼き込み',sum(o[3]=='' for o in IT),os.path.getsize(OUT+'strip.png')//1024,'KB')
r=Image.fromarray(np.clip(full,0,255).astype('uint8'));z=Image.new('RGB',(1300,1536));z.paste(r,(0,0));z.paste(r.crop((0,1200,640,1536)),(660,0));z.paste(r.crop((0,0,640,1200)),(660,336));z.save(c.S+'bw/strip.png')

# ── 取り込み設定（無い時だけ作る。GUID を変えない）：ドットのまま・圧縮なし・色の変換なし
import uuid,glob
def meta(p,body):
    if not os.path.exists(p+'.meta'):open(p+'.meta','w').write(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n'+body)
TAIL='  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
T=open(R+'Assets/assets/enemies/gatekeeper/parts/lantern_keep.png.meta').read().split('\n',2)[2].replace('textureCompression: 1','textureCompression: 0')
SC=R+'Assets/Resources/Scenery'
for d in(SC,SC+'/C2_Stage04'):meta(d,'folderAsset: yes\nDefaultImporter:\n'+TAIL)
for f in glob.glob(SC+'/**/*',recursive=True):
    if f.endswith('noise.png'):meta(f,T.replace('filterMode: 0','filterMode: 1').replace('wrapU: 1','wrapU: 0').replace('wrapV: 1','wrapV: 0'))
    elif f.endswith('.png'):meta(f,T)
    elif f.endswith('.txt'):meta(f,'TextScriptImporter:\n'+TAIL)
    elif f.endswith('.shader'):meta(f,'ShaderImporter:\n  externalObjects: {}\n  defaultTextures: []\n  nonModifiableTextures: []\n'+TAIL.split('\n',1)[1])
meta(R+'Assets/Scripts/Stage/StageScenery.cs','MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n'+TAIL.split('\n',1)[1])
