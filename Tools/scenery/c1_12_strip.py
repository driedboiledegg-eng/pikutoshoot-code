# 1 章 12 面「獣のねぐら」の背景：幅 20×長さ 48 ユニット（640×1536）を 2 枚
#   strip.png＝道の無い森（くり返す。木といばらの間をかき分けて進む）／last.png＝獣のねぐらの空き地（最後の波で着いて止まる。StageScrollManager）
#   last の上と下の端は strip と同じ絵にして、つなぎ目を合わせる（strip を先に書き出す）
#   洞窟・骨の山・ねぐらの物は開発者が生成する絵（下絵は c1_12_guides.py。GUIDE=1 で下絵を仮に置く）
#   使い方：python3 c1_12_strip.py strip|last [出力フォルダー]（無ければ Assets/Resources/Scenery/C1_Stage12/）
import os,sys,math,uuid,numpy as np
from PIL import Image
from scipy import ndimage as nd
import c0_seal as s,land,softtree as T_
from c0_strip import N,X,J,SY,W,H,M,OX,J0,JH,D,GY,HZ,L3,tl_
from land import ss
from c_ground import R
KIND=sys.argv[1];LAST=KIND=='last';OUT=(sys.argv[2].rstrip('/')+'/') if len(sys.argv)>2 else R+'Assets/Resources/Scenery/C1_Stage12/';os.makedirs(OUT,exist_ok=True)
START=368;T=2*math.pi/H;U=X-OX
s.MOON=np.array([.72,.84,1.02]);s.AMB=np.array([.27,.35,.52])      # 午前の森：日は暖かく、木陰は青緑
rs=np.random.RandomState(5)
# ── 高さ：道は低く、両わきは根と土で盛り上がる ──
wob=(N(13,40,50,4)-.5)*44
KEEP=((112,992,124),(112,930,90),(22,1126,40),(200,1100,54),(44,1212,74),(198,1196,40)) if LAST else ((34,1096,24),(196,1040,24),(120,1000,60),(196,1190,40),(36,1236,40),(54,716,66),(186,640,40),(150,850,60),(26,900,36))          # 置き物（x, y, 幅の半分）：この手前に木と茂みを置かない
MID=ss((SY-700)/110)*(1-ss((SY-1340)/90)) if LAST else 0*SY                 # 1＝ねぐらの空き地
wl=(1-MID)*(34+24*np.sin(SY*T*2+.5))+MID*22+9*np.sin(SY*T*2+2)+7*np.sin(SY*T*5+1)+wob*.7;wr=(1-MID)*(34+24*np.sin(SY*T*2+3.4))+MID*22+9*np.sin(SY*T*3+.4)+7*np.sin(SY*T*7+3)+wob*.6
e=np.maximum(wl-U,U-(224-wr))                                        # 0 より上が茂みの中
# けもの道：細く曲がる本道と、茂みへ抜ける横道
tcf=lambda y:112+24*np.sin(y*T*2+.6)+11*np.sin(y*T*5+2)
SIDE=();tc=tcf(SY);td=np.abs(U-tc)-(8+3*np.sin(SY*T*3+1));td=td+(N(13,15,16,3,2.)-.5)*17
sidem=np.zeros((D,W))
for y,o,sl in SIDE:
    v=((SY-y-(U-112)*sl+H/2)%H)-H/2;q=np.where((U-tc)*o>-6,np.abs(v)/GY-25+(N(13,15,16,3,6.)-.5)*14,99.);td=np.minimum(td,q);sidem=np.maximum(sidem,np.clip(.5-q/12,0,1))
tr=np.clip((1.15-np.hypot((U-112)/108,(SY-1080)/215)+(N(13,15,16,3,2.)-.5)*.9)*2.2,0,1)*MID          # 道は無い。ねぐらの前だけ、獣に踏み固められた土
z=ss((e+6)/30)*(10+(N(29,40,50,3)-.5)*14)*(1-tr*.85)+(N(5,46,56,3,7.)-.5)*5+(N(41,14,16,2)-.5)*1.6-nd.gaussian_filter(tr,3)*4
rut=0*np.exp(-((np.abs(U-tc-2*np.sin(SY*T*7))-19)/4.2)**2)*np.clip((N(13,16,40,3,3.)-.30)*5,0,1)*ss((SY-770)/50);z=z-rut*2.0     # 荷車のわだちは、割れ目の手前まで
# 足跡：狼（肉球と 4 本の指）と猪（二つに割れた蹄）。道に沿って続き、横道へそれる
pr=np.zeros((D,W));g=np.random.RandomState(8)
def print_(x,y,an,k_):                                              # 靴の跡：前の丸と、かかと。k_＝大きさ
    cx,cy=x+OX,(y+M)/GY;c,sn=math.cos(an),math.sin(an)
    for w_ in(-JH,0,JH):
        b=cy+w_;y0,y1,x0,x1=max(0,int(b)-14),min(D,int(b)+15),max(0,int(cx)-11),min(W,int(cx)+12)
        if y1<=y0 or x1<=x0:continue
        Y,X_=np.mgrid[y0:y1,x0:x1];dx,dy=X_+.5-cx,Y+.5-b;a,b_=dx*c+dy*sn,-dx*sn+dy*c
        for f,rf,ro in((2.6,4.6,2.1),(-5.0,2.4,1.7)):pr[y0:y1,x0:x1]=np.maximum(pr[y0:y1,x0:x1],np.clip((1-np.hypot((a-f*k_)/(rf*k_),b_/(ro*k_)))*2.5,0,1))
def track(y0,y1,off,k_,step,sw=0.,ph=0.):
    y=y0;k=0;F=lambda t:tcf(t)+off+sw*np.sin(t*.021+ph)
    while y>y1:
        dx=(F(y-4)-F(y+4))/8;an=math.atan2(-1/GY,dx);print_(F(y)+(4.2 if k%2 else -4.2)*k_+(g.rand()-.5)*1.5,y,an+(g.rand()-.5)*.16,k_);y-=step*(.88+g.rand()*.24);k+=1
# 足跡は無い
pr=pr*np.clip((N(13,34,40,2,2.)-.24)*5,.5,1)*np.clip(.3+tr,0,1)                       # 所々うすくなるが、列はつながって見える
z=z-pr*.45
# 地割れ：左から道の真ん中まで走り、細くなって消える。奥の側が少し持ち上がる
gap=np.zeros((D,W))
for c,sl,x0,x1,w0,sd in((0,0,-208,-207,0,9),):
    ln=c+(U-112)*sl+(N(5,46,JH,4,sd,jn=np.zeros_like(J)+.3)-.5)*46;ln=nd.gaussian_filter1d(ln,2.6,axis=1);k=np.clip((U-x1)/(x0-x1),0,1);w=w0*np.minimum(1,k*2.2)**.7*(k>0)*(.75+.5*N(13,18,JH,2,sd,jn=np.zeros_like(J)+.3));v=((SY-ln+H/2)%H)-H/2
    g=np.clip((w-np.abs(v))/3.2,0,1);gap=np.maximum(gap,g);z+=5*(k>0)*np.clip(k*3,0,1)*1.3*np.clip(-v/2,0,1)*np.clip(1+(v+10)/90,0,1)
gap=nd.gaussian_filter(gap,(.8,2.6));gap=np.where(gap<.04,0,gap);hole=gap>.05;z=z-gap*20
z,isr,tone,rh=land.rocks(z,e-10,((90,18,.5),(800,20,.65)),hole|(tr>.25),side=70,seed=40,small=240)
# ── 倒木・根：地面と同じ高さの地図に、丸い木として置く ──
wood=np.full((D,W),-99.);wu=np.zeros((D,W));wv=np.zeros((D,W));moss=np.zeros((D,W))
base=nd.gaussian_filter(np.where(hole,0,z),3)
def tube(p,r0,r1,lift=.35,sd=0,ms=0.):                              # p＝(画面の x, 高さ 0 の時の画面の y) の点
    p=np.array([(x+OX,(y+M)/GY) for x,y in p],float);L=np.r_[0,np.cumsum(np.hypot(*np.diff(p,axis=0).T))];n=int(L[-1]/1.4)+2;q=np.linspace(0,L[-1],n);px=np.interp(q,L,p[:,0]);py=np.interp(q,L,p[:,1]);g=np.random.RandomState(sd)
    zc=nd.gaussian_filter1d(np.array([base[int((b-J0)%JH+J0)%D,int(np.clip(a,0,W-1))] for a,b in zip(px,py)]),6)
    for i in range(n):
        f=i/(n-1);r=(r0+(r1-r0)*f)*(1+.10*math.sin(q[i]*.21+sd)+.05*math.sin(q[i]*.6));R_=int(r)+2;a=px[i];d_=(px[min(n-1,i+1)]-px[max(0,i-1)],py[min(n-1,i+1)]-py[max(0,i-1)]);m=math.hypot(*d_) or 1;x0,x1=max(0,int(a)-R_),min(W,int(a)+R_+1)
        if x1<=x0:continue
        for w_ in(-JH,0,JH):
            b=py[i]+w_;y0,y1=max(0,int(b)-R_),min(D,int(b)+R_+1)
            if y1<=y0:continue
            Y,X_=np.mgrid[y0:y1,x0:x1];dx,dy=X_+.5-a,Y+.5-b;h=r*r-dx*dx-dy*dy;t=np.where(h>0,zc[i]+r*lift+np.sqrt(np.maximum(h,0)),-99);sl=(slice(y0,y1),slice(x0,x1));o=t>wood[sl];wood[sl]=np.where(o,t,wood[sl]);wu[sl]=np.where(o,q[i]+(dx*d_[0]+dy*d_[1])/m,wu[sl]);wv[sl]=np.where(o,(-dx*d_[1]+dy*d_[0])/m/r,wv[sl]);moss[sl]=np.where(o,ms,moss[sl])
def roots(x,y,n,L,r,sd,a0=0.,a1=2*math.pi):                         # 木の根：曲がりながら、土の中へ細く消える
    g=np.random.RandomState(sd)
    for i in range(n):
        an=a0+(a1-a0)*(i+.5+(g.rand()-.5)*.6)/n;p=[(x,y)];l=L*(.6+g.rand()*.7)
        for k in range(6):an+=(g.rand()-.5)*.75;p.append((p[-1][0]+math.cos(an)*l/6,p[-1][1]+math.sin(an)*l/6*GY))
        tube(p,r*(.8+g.rand()*.4),.7,.10,sd+i,.5)
LOGS=[]
def fallen(x,y,an,L,r,sd,ms):                                       # 倒れた木：根元は土ごとめくれて、根が扇に開く
    c,sn=math.cos(an),math.sin(an);LOGS.append((x,y,an,L,r,sd,ms))
CLAW=((-34,880,23.,180),(258,890,23.,184),(-26,1060,21.,170),(252,1070,21.,170),(-22,1330,22.,176),(250,1350,22.,176),(-10,470,21.,176),(240,560,22.,180)) if LAST else ((-6,440,21.,176),(238,560,22.,180),(2,880,20.,176),(236,920,21.,176),(-10,1330,21.,170),(238,1310,20.,170));NEAR=lambda y,o:any(abs(y-c)<w_ for c,p,w_ in[(q[0],q[1],34) for q in SIDE]+[(b+34,-1 if a<112 else 1,46) for a,b,_ in KEEP]+[(q[1]-10,-1 if q[0]<112 else 1,62) for q in CLAW] if p==o)
for x,y,_,_ in CLAW:roots(x,y,7,46,4.6,int(x*7+y))
for i in range(24):                                                  # 道へ這い出す根。割れ目の所は、両岸をつなぐ
    g_=np.random.RandomState(500+i);o=1 if i%2 else -1;y=(i*64.+20)%H;x=112+o*(100+g_.rand()*18);roots(x,y,3,62+g_.rand()*44,6.2,900+i*7,(math.pi-.8) if o>0 else -.8,(math.pi+.8) if o>0 else .8)
for i,(x,y,an) in enumerate(q for q in((70,1150,.3),(168,1080,2.9),(96,940,.5),(150,800,2.6),(70,590,.2),(120,500,3.0),(100,380,.4),(130,150,2.8),(90,1400,.2),(60,290,.6),(160,240,2.7),(60,860,.1)) if not LAST or not 760<q[1]<1360):roots(x,y,1,96,5.2,1500+i*9,an-.2,an+.2)     # 地面を這う根
TREES=[];g=np.random.RandomState(29)                                 # 左右の木：(x, 足元の y, 幹の太さ, 高さ, 葉の広がり)
for sd_ in(-1,1):
    y=30.
    while y<H-40:
        q_=g.rand(6);x=(-10-q_[0]*28) if sd_<0 else (234+q_[0]*28)
        dp=1.
        if not any(NEAR(y,sd_) for c in(0,)) :TREES.append((x,y,14+q_[2]*6,132+q_[3]*30,52+q_[4]*16))
        y+=52+q_[5]*44
for i in range(92):
    x=g.rand()*W-OX;y=g.rand()*H
    dp=1.
    if -46<x<270 or g.rand()>.30+dp:continue
    TREES.append((x,y,8+g.rand()*5,72+g.rand()*30,42+g.rand()*20))
for i,(x,y,r,h,c) in enumerate(TREES):
    if -60<x<284:roots(x,y,7,40+c*.5,r*.42,300+i*11)
BUSH=[];g=np.random.RandomState(12)                                  # 深い茂み：道のきわに切れ目なく。横道の所だけ空く
for o in(-1,1):
    y=4.
    while y<H-6:
        row=e[int((y+M)/GY)%D,OX:OX+224];xs_=np.where(row<3)[0];ed=xs_[0] if o<0 else xs_[-1]
        for q in range(3):
            dp=1.
            q_=g.rand(6)
            if q==0 and q_[0]<.50 or q==1 and q_[0]<.25:continue
            x=ed+o*(5+q*17+q_[1]*12);yy=y+(q_[2]-.5)*12
            if not any(p==o and abs(yy-c-(x-112)*sl)<33 for c,p,sl in SIDE) and not any((x-a)**2<900 and -8<yy-b<26 for a,b,_,_ in CLAW) and not any(abs(x-a)<w_*.82+8 and -26<yy-b<(66 if LAST else 30) for a,b,w_ in KEEP):BUSH.append((x,yy%H,1.,2+q_[3]*5+q*3,8+q_[4]**1.5*12+q*4))
        y+=19+g.rand()*9
if not LAST:BUSH+=[(84,1010,1.,2,15),(150,1016,1.,2,14),(74,930,1.,2,16),(128,962,1.,2,11),(100,800,1.,2,15),(140,786,1.,2,12),(88,520,1.,2,17),(134,506,1.,2,14),(160,560,1.,2,12),(110,330,1.,2,15)]      # 行く手をふさぐ低い茂み。波で止まる所は空ける
for c,o,sl in SIDE:
    for x,dy in((112+o*98,-20),(112+o*112,-24),(112+o*104,21),(112+o*124,17)):BUSH.append((x,(c+(x-112)*sl+dy)%H,1.,9 if dy<0 else 2,19 if dy<0 else 14))
isw=(wood>z+.4)&~((gap>.4)&(wood<3));z2=np.where(isw,wood,z);z2=np.where(~isw&~hole,z2+nd.gaussian_filter(isw*1.,(4,3))*2.2,z2);isr&=~isw;z=z2
# ── 影・光 ──
sh=np.zeros((D,W))
for k in range(2,80,2):q=nd.shift(z,(s.ly*k,s.lx*k),order=0,mode='nearest');sh=np.maximum(sh,(q>z+s.lz*k+.5)*1.)
sh=nd.gaussian_filter(sh,.8);zs=np.where(isr|isw|hole,z,nd.gaussian_filter(z,1.4));gy,gx=np.gradient(zs);nz=1/np.sqrt(gx**2+gy**2+1);dif=np.clip((gx*.56-gy*.40+.72)*nz,0,1.12);occ=np.clip((nd.gaussian_filter(z,(7,5))-z)*.045,0,.32)
# ── 色 ──
l=np.tile(tl_@L3,(10,3))[:JH];l=np.vstack([l[-J0:],l,l[:J0]])[:D,:W];l=l-l.mean();big=N(29,60,76,3)-.5;f1=N(41,3,3.6,2)-.5
v=122+big*30+f1*30+l*.16+tr*30;col=v[...,None]*(np.array([1.0,.93,.70])*(1-tr[...,None])+np.array([1.06,.92,.74])*tr[...,None])
gm=np.clip((e+22)/40+(N(13,30,36,4,1.5)-.5)*3.0-.28,0,1);lawn=np.clip(.30+(N(13,22,26,3,8.)-.5)*1.9,.04,.72)*(e<8);gm=np.maximum(gm,lawn)*(1-tr*.96);gm=np.where(isr|isw|hole,0,gm)                # 草：わきほど濃い
mo=np.clip((N(5,34,40,4,4.)-.45)*6+(N(41,4,5,2,6.)-.5)*2.4,0,1)*(1-gm)*.92;mc=np.stack([72+f1*28,94+f1*34,52+f1*18],-1);mo=mo*(1-tr*.35);wet=nd.gaussian_filter(pr,7)*2.2*tr;wet=np.clip(wet*.25,0,1);col=col*(1-.16*tr*0-.30*wet-.40*pr)[...,None];col=col*(1-mo[...,None])+mc*mo[...,None]          # 苔と落ち葉の混ざる土
md=(1-ss((e+14)/22))[...,None];gc=np.stack([72+f1*24,84+f1*30,44+f1*14],-1)*(1-md)+np.stack([108+f1*32+big*26,126+f1*38+big*28,62+f1*20+big*10],-1)*md;col=col*(1-gm[...,None]*.9)+gc*gm[...,None]*.9
lf=(N(41,2.7,3.4,1,9)>.76+tr*.10)&(N(13,24,30,2,5.)>.44)&~isr&~isw&~hole;pal=np.array([[108,92,58],[96,80,50],[116,102,66],[82,72,48]]);pi=(N(29,3,3.4,1,3.)*7.99).astype(int)%4;col[lf]=pal[pi][lf]                # 落ち葉
ld=nd.shift(lf,(1,1),order=0)&~lf;col[ld]*=.80
col=land.rockcol(col,isr,tone,l,z,nz,(1.02,1.,.88),112.,.45)
rm=np.clip((N(5,12,14,3,2.)-.46)*7,0,1)*np.clip((nz-.60)*4,0,1)*isr;col=col*(1-rm[...,None]*.7)+np.array([80,94,52])*(.85+f1*.6)[...,None]*rm[...,None]*.7        # 岩の苔
bark=np.sin(wv*7.5+np.sin(wu*.13)*1.4+(N(5,8,9,2)-.5)*3);bv=88+bark*13+(N(41,4,5,2)-.5)*26-np.abs(wv)*10;bc=bv[...,None]*np.array([1.10,.95,.76]);bm=np.clip((N(13,13,16,3,3.)-.60+moss*.24)*6,0,1)*np.clip((nz-.5)*3,0,1);bc=bc*(1-bm[...,None]*.8)+(np.stack([82+f1*36,98+f1*40,48+f1*18],-1))*bm[...,None]*.8;soil=(66+f1*44+big*10)[...,None]*np.array([1.12,.90,.70]);bc=np.where((moss<0)[...,None],soil,bc);col=np.where(isw[...,None],bc,col)
st=((-z)+(N(5,12,16,2)-.5)*5+X*.10)%6.;gcol=np.where(st<1.6,116,np.where(st<3.8,82,62))[...,None]*np.array([1.10,.94,.76]);dk=np.clip(-z/20,0,1)[...,None];col=np.where((gap>.05)[...,None],gcol*(1-dk*.62),col)
# 木漏れ日：左右は葉の影、真ん中は開けて明るい。斜めの光の帯が道を横切る
can=np.zeros((D,W))
for x,y,r,h,c in TREES+BUSH:
    dy=((SY-(y-h*.50)+H/2)%H)-H/2;can=np.maximum(can,1.25-np.hypot((U-x-h*.42)/(c*1.15),dy/(c*.80)))
can=np.clip((can+(N(41,13,15,3)-.5)*1.5)*2.2,0,1);can=np.round(can*3)/3
rp=lambda a,b,c:np.sin(2*math.pi*(a*X/W-b*J/JH)+c);ray=np.clip((rp(4,10,.4)+.7*rp(6,15,2.)+.5*rp(10,25,1.)+(N(29,30,40,2,3.)-.5)*1.2)*.9+.35,0,1)
lit=(.20+.76*dif)*(1-sh*.62)-occ;lit=lit*(1-can*.38)*(.88+.16*ray);lit=lit*(1-np.clip((np.abs(U-112)-130)/140,0,1)*.40);lit=lit*(1-sidem*np.clip((np.abs(U-112)-76)/26,0,1)*.80);lit=lit*(1+MID*(.42*np.clip(1.25-np.hypot((U-112)/120,(SY-1070)/230),0,1)-.10)) if LAST else lit;lit=lit*(1+(1-MID)*.40*np.clip(1.25-np.abs(U-112)/78,0,1))              # 戦う真ん中の帯だけ月明かりを強く（暗い鴉がまぎれないよう）
lit=np.clip(lit,0,1)
top=np.dstack([s.light(np.clip(col,0,255),lit),hole*1.,np.maximum(gm,mo*.55*~(isr|isw|hole)),lit])
top[...,:3]=land.flat(top[...,:3],10.,3,isw|hole)
im=np.zeros((H+M*2+140,W,6));xs=np.arange(W);sy=SY-z*HZ+M+60
for j in range(D-1):
    a=np.round(sy[j]).astype(int);n=np.maximum(np.round(sy[j+1]).astype(int)-a,1)
    for q in range(int(n.max())):yy=a+q;ok=(q<n)&(yy>=0)&(yy<im.shape[0]);im[yy[ok],xs[ok]]=top[j][ok]
im=im[60:60+H+M*2];HH=im.shape[0];hs=im[...,3]>.5;gg=im[...,4];lt=im[...,5];im=im[...,:3].copy();YY,XX=np.mgrid[0:HH,0:W]
land.blades(im,gg,lt,hs,[(1,100000,lambda g,c:(g>.15)*g*(.25+.75*c)*.85,2,4),(2,70000,lambda g,c:(g>.82)*(.25+c*c)*.8,5,9)],(38,56,46),(60,80,62))
SN=lambda i,sx,sy_,o=1,ox=0.:N(i,sx,sy_/GY,o,ox,XX+.5,((YY-M)%H)/H)
rj=((YY-M)%H)/GY;rs_=lambda a,b,c:np.sin(2*math.pi*(a*XX/W-b*rj/JH)+c);bm=np.clip((rs_(4,10,.4)+.7*rs_(6,15,2.)+.5*rs_(10,25,1.))*.9+.35,0,1)[...,None];T_.SUN=np.array([.42,.52,.70])*(1-bm)+np.array([.52,.64,.82])*bm                     # 地面と同じ日の帯を、木にも当てる
LF=SN(41,3.4,2.8,1)-.5;LF2=SN(29,6,5,2,4.)-.5
def fern(x,Y,n,L,sd):                                               # シダ：弓なりの葉が輪に開く
    q=np.random.RandomState(sd)
    for i in range(n):
        a=math.pi*(-.08+1.16*(i+.5)/n)+(q.rand()-.5)*.2;l=L*(.75+q.rand()*.5);c0=np.array([70,92,46])*(.75+q.rand()*.5)
        for k in range(int(l)):
            f=k/l;px=x+math.cos(a)*l*f;py=Y-(math.sin(a)*l*.55*f+l*.55*f*(1-f)*1.6);w=(1-f)*3.2*min(1,f*5)
            for o in range(-int(w),int(w)+1):
                yy,xx=int(py+abs(o)*.6-(0 if o else 0)),int(px+o*(1 if abs(math.cos(a))<.7 else .5))
                if 0<=yy<HH and 0<=xx<W and(k+o)%2==0 or o==0 and 0<=yy<HH and 0<=xx<W:im[yy,xx]=s.light(c0*(1.25 if o<0 else .85 if o>0 else 1.05),np.array(.30+.5*f))
def tree(x,Y,r,h,c,sd,cs=0,claw=False,n=24):                         # 木と茂み（描き方は tree.py）。奥の森ほど暗い
    q=np.random.RandomState(sd);dim=(1-.30*min(1,max(0,abs(x-112)-125)/90))*np.array([1.09,1.08,1.0]);x+=OX
    if r<4:T_.shade(im,x+3,Y+1,c*1.05,c*.42);T_.put(im,T_.get('bush',sd,2,0,c),x,Y+2,dim);return
    T_.shade(im,x+4,Y+2,r*2.6,r*1.1);T_.put(im,T_.get('tree',sd,r,h*HZ,c,cs,int(claw)),x,Y,dim);T_.foot(im,x,Y,r,q,1.)
def snag(x,Y,r,h,sd):                                               # 途中で折れた幹
    q=np.random.RandomState(sd);x+=OX;T_.shade(im,x+4,Y+2,r*2.6,r*1.1);T_.put(im,T_.get('snag',sd,r,h*HZ+8,0),x,Y);T_.foot(im,x,Y,r,q,1.)
it=[];T_.OVER=np.zeros((HH,W),bool)                                 # 葉の屋根は strip_over.png にも書き出し、敵・自機・武器より手前に出す
for x,y,an,L,r,sd,ms in LOGS:it.append((y+(min(0,math.sin(an)*L*GY*.5)),lambda Y,a=(x,y+min(0,math.sin(an)*L*GY*.5),y,math.atan2(math.sin(an)*GY,math.cos(an)),L*math.hypot(math.cos(an),math.sin(an)*GY),r,sd,ms):T_.log(im,a[0]+OX,Y-(a[1]-a[2]),a[3],a[4],a[5]*1.20,a[6],a[7],(1.09,1.08,1.))))
for i,(x,y,r,h) in enumerate(CLAW):it.append((y,lambda Y,a=(x,r,h,i):tree(a[0],Y,a[1],a[2],78,700+a[3],-8 if a[0]<112 else 8,False)))
for i,(x,y,r,h,c) in enumerate(BUSH):it.append((y,lambda Y,a=(x,r,h,c,i):tree(a[0],Y,a[1],a[2],a[3],1300+a[4],n=11)))
for i,(x,y,r,h,c) in enumerate(TREES):it.append((y,lambda Y,a=(x,r,h,c,i):tree(a[0],Y,a[1],a[2],a[3],900+a[4])))
# ── 生成する絵 ──
from PIL import ImageFilter
RAW=R+'ArtSource/raw/ch1/';GD=os.environ.get('GUIDE');ART={}
def pic(n,box,wide,roof=0.,flip=0,gain=1.):
    if n not in ART:p=RAW+n+'.png';ART[n]=np.array(Image.open(p if os.path.exists(p) and not GD else RAW+'pose/'+n+'_guide.png').convert('RGB')).astype(float)
    a=ART[n];h,w=a.shape[:2];a=a[int(box[1]*h):int(box[3]*h),int(box[0]*w):int(box[2]*w)];mg=np.minimum(a[...,0],a[...,2])-a[...,1];al=np.where(mg>60,0.,1.);al=al*(nd.uniform_filter(al,5)>.3)
    ys,xs_=np.where(al>0);y0,y1,x0,x1=ys.min(),ys.max()+1,xs_.min(),xs_.max()+1;a,al=a[y0:y1,x0:x1],al[y0:y1,x0:x1];per=(x1-x0)/wide;tw,th=round((x1-x0)/per),round((y1-y0)/per)
    q=lambda m:np.array(Image.fromarray(m.astype('float32')).resize((tw,th),Image.BOX));A=q(al);C_=np.dstack([q(a[...,c]*al)/np.maximum(A,1e-3) for c in range(3)])
    C_=np.array(Image.fromarray(np.clip(C_,0,255).astype('uint8')).filter(ImageFilter.UnsharpMask(1,45,2))).astype(float);mg=np.minimum(C_[...,0],C_[...,2])-C_[...,1];C_[...,2]-=np.maximum(mg-4,0)*.9;C_[...,0]-=np.maximum(mg-14,0)*.5
    L=(C_@L3)[...,None];o=np.dstack([(L+(C_-L)*.86)*gain,(A>.5)*255.]);o=o[:,::-1].copy() if flip else o;T_.CROWN[id(o)]=(o[...,3]>0)&(np.arange(th)[:,None]<th*roof);return o,tw/2,th-1
def thing(sp,x,y,rx,ry=7,grass=True,k=1.,up=0):
    def f(Y):
        T_.shade(im,x+OX+3,Y-up-ry*.45,rx,ry,.56);T_.shade(im,x+OX+2,Y-up-ry*.9,rx*.8,ry*.8,.62);T_.put(im,sp,x+OX,Y,k)
        if grass:
            for i,a in enumerate((-rx*.7,-rx*.2,rx*.35,rx*.8)):T_.foot(im,x+OX+a,Y-up+(i%2)*2,2.4,np.random.RandomState(int(x*7+y)+i),1.)
    it.append((y,f))
def clean(q):                                                            # 背景色の赤紫のにじみを取る：赤みのある所だけ、青は緑まで（青いきのこは残す）、赤は緑の 1.3 倍まで
    c=q[0];c[...,2]=np.where(c[...,0]>=c[...,1],np.minimum(c[...,2],c[...,1]*.98),c[...,2]);c[...,0]=np.minimum(c[...,0],c[...,1]*1.30+4);return q
CAVE=pic('lair_big',(0,0,.535,1),224,.0);HEAP=pic('lair_big',(.535,0,1,1),132)
MARK,BED,PILE,BRUSH,HIDE,SLAB=[pic('lair_props',(c/3,r_/2,(c+1)/3,(r_+1)/2),w) for c,r_,w in((0,0,46),(1,0,72),(2,0,58),(0,1,92),(1,1,70),(2,1,60))]
_,_,BRAMBLE,FERN,_,PREY=[pic('wild_props',(c/3,r_/2,(c+1)/3,(r_+1)/2),w) for c,r_,w in((0,0,56),(1,0,48),(2,0,78),(0,1,64),(1,1,104),(2,1,46))]
SKULL,BONES,ROCK=[pic('deep_props',(c/3,0,(c+1)/3,.5),w) for c,w in((0,40),(1,46),(2,54))];LOG=pic('wild_big',(0,0,.635,1),200,0.,1)
_b=BRAMBLE[0];_b[:int(_b.shape[0]*.62),int(_b.shape[1]*.50):int(_b.shape[1]*.78),3]=0                       # 布の目印は 11 面だけ
[clean(q) for q in(CAVE,HEAP,MARK,BED,PILE,BRUSH,HIDE,SLAB,LOG,PREY,BRAMBLE,FERN,SKULL,BONES,ROCK)];WARM=np.array([1.42,1.34,1.16]);PALE=np.array([1.34,1.32,1.24])
if LAST:
    thing(CAVE,112,992,96,14,False,WARM);thing(HEAP,14,1122,56,13,True,PALE);thing(PILE,206,1112,26,8,True,PALE);thing(BED,176,1198,32,9,True,WARM);thing(HIDE,50,1204,30,9,True,WARM)
    thing(SLAB,184,1046,26,8,True,WARM);thing(BONES,84,1052,18,5,False,PALE);thing(BONES,146,1262,18,5,False,PALE);thing(FERN,226,1284,18,6,True,PALE);thing(FERN,6,1290,18,6,True,PALE)
else:
    thing(MARK,40,1096,12,6,True,PALE);thing(MARK,194,1040,12,6,True,PALE);thing(BRUSH,116,1004,36,8,True,WARM*1.28);thing(BRAMBLE,196,1190,32,8,True,WARM);thing(BRAMBLE,30,1240,32,8,True,WARM);thing(FERN,60,1168,20,6,True,PALE);thing(FERN,178,1110,20,6,True,PALE)
    thing(LOG,176,852,80,11,True,WARM*1.22);thing(BRAMBLE,30,906,32,8,True,WARM);thing(FERN,96,940,20,6,True,PALE);thing(FERN,70,820,20,6,True,PALE)
    thing(HEAP,52,712,56,13,True,PALE);thing(PILE,188,640,26,8,True,PALE);thing(SKULL,150,716,16,6,True,PALE);thing(BONES,112,600,18,5,False,PALE);thing(FERN,186,740,20,6,True,PALE);thing(FERN,40,590,20,6,True,PALE);thing(ROCK,200,480,24,8);thing(BRAMBLE,64,420,32,8,True,WARM);thing(FERN,150,380,20,6,True,PALE)
g=np.random.RandomState(33);ez=lambda x,y:e[int((y+M)/GY),int(x+OX)]
for i in range(1300):
    q_=g.rand(4);x,y=q_[0]*W-OX,q_[1]*H;x=int(np.clip(x,-206,430))
    if ez(x,y)<-3-(q_[2]<.42)*60*(not(LAST and 780<y<1340)) or(x<0 or x>224)and q_[3]<.75 or hole[int((y+M)/GY),x+OX] or isw[int((y+M)/GY),x+OX]:continue
    it.append((y,lambda Y,x=x,i=i:fern(x+OX,Y-ez(x,(Y-M)%H)*0-6,8+i%4,11+i%8,i)))
it=[(y+(0 if y!=768 else -30),f) if False else (y,f) for y,f in it]
for y,f in sorted([(y+M+k*H,f) for y,f in it for k in(-1,0,1) if -20<y+M+k*H<HH+200],key=lambda q:q[0]):f(int(y))
def lamp(x,Y0,r=84,k=1.):                                              # 灯りの輪
    d=np.hypot((XX-x-OX)/r,(YY-Y0)/(r*.55));w=np.clip(1-d,0,1)**1.5*k;w=np.round(w*9)/9;im[:]=np.clip(im*(1+np.array([.70,.45,.10])*w[...,None])+np.array([30,17,3])*w[...,None],0,255)
EYES=((106,941,3),(126,950,2),(10,900,1),(214,930,1),(-4,1010,2),(232,1020,1),(228,1150,2),(-6,1150,1),(6,800,1),(222,806,2)) if LAST else ((10,560,1),(224,700,1),(6,1010,1),(228,1100,1),(220,420,2))          # 茂みの奥で光る、獣の目（赤・白・金は使わない）
for x,y,w_ in EYES:
    for q_ in(-1,0,1):
        Y=int(y+M+q_*H)
        if 6<Y<HH-6:
            q=np.clip(1.15-np.hypot((XX-x-OX-3-w_)/(9+w_*2),(YY-Y)/(6+w_)),0,1);im*=(1-.72*np.minimum(1,q*1.6))[...,None]
            for o in(0,4+w_*2):
                xx=x+OX+o;im[Y,xx:xx+w_+1]=(150,190,120);im[Y-1,xx+(1 if o else 0):xx+w_+(1 if o else 0)]=(196,216,150)
for x,y,r,k in():
    for q_ in(-1,0,1):
        if -120<y+M+q_*H<HH+120:lamp(x,y+M+q_*H,r,k)
out=np.dstack([np.clip(im,0,255),np.full((HH,W),255.)])[M:M+H];out=np.round(out);T_.save_over(im,M,H,OUT+KIND+'_over.png');ov=np.array(Image.open(OUT+KIND+'_over.png'))
if LAST:                                                                      # 端は strip と同じ絵。間は粒でまだらにつなぐ
    st_=np.array(Image.open(OUT+'strip.png').convert('RGBA')).astype(float);so=np.array(Image.open(OUT+'strip_over.png'));yy=np.arange(H)[:,None]+(N(13,30,30,3,5.)[:H,:W]-.5)*70;k_=(yy>1440)|(yy<110);out[k_]=st_[k_];ov[k_]=so[k_];Image.fromarray(ov).save(OUT+'last_over.png')
Image.fromarray(out.astype('uint8')).save(OUT+KIND+'.png')
KIND=='strip' and open(OUT+'layout.txt','w').write(f'strip {W} {H} {START}\nlight 160 190 236 0.13\nfog 84 106 136 0.18\nnodepth\n')
a=(out[...,:3]@L3)/255;print('つなぎ目',round(float(np.abs(out[-1,:,:3]-out[0,:,:3]).mean()),1),'隣の行',round(float(np.abs(np.diff(out[:80,:,:3],axis=0)).mean()),1),'道の明るさ',a[:,280:360].mean().round(2),'森',a[:,150:215].mean().round(2))
if len(sys.argv)<3:
    SC=R+'Assets/Resources/Scenery/'
    for p,q in((OUT[:-1]+'.meta','C1_Stage01.meta'),(OUT+KIND+'.png.meta','C1_Stage01/strip.png.meta'),(OUT+KIND+'_over.png.meta','C1_Stage01/strip.png.meta'),(OUT+'layout.txt.meta','C1_Stage01/layout.txt.meta')):
        if not os.path.exists(p):open(p,'w').write(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n'+open(SC+q).read().split('\n',2)[2])
