# 1 章 4 面「村の大門」の背景：幅 20×長さ 48 ユニット（640×1536）を 3 枚。どの順でも上下がつながる
#   first.png＝森の外れ／strip.png＝柵の道（くり返す）／last.png＝大門の前（最後の波で着いて止まる。StageScrollManager）
#   それぞれの *_over.png ＝頭の上に来る所だけ（門の横木と屋根・木の葉）。敵・自機・武器より手前に出す（門の下をくぐって来るように見せる）
#   描き方は 3 面（c1_3_strip.py）と同じ。つなぎ目のまわり（EDGE）だけは 3 枚とも同じ物を同じ所に置く
#   使い方：python3 c1_4_strip.py first|strip|last [出力フォルダー]（無ければ Assets/Resources/Scenery/C1_Stage04/）。3 つ同時に動かしてよい
import os,sys,math,uuid,numpy as np
from PIL import Image
from scipy import ndimage as nd
import c0_seal as s,land,softtree as T_
from c0_strip import N,X,J,SY,W,H,M,OX,J0,JH,D,GY,HZ,L3,tl_
from land import ss
from c_ground import R
KIND=sys.argv[1];LAST,FIRST=KIND=='last',KIND=='first';OUT=(sys.argv[2].rstrip('/')+'/') if len(sys.argv)>2 else R+'Assets/Resources/Scenery/C1_Stage04/';os.makedirs(OUT,exist_ok=True)
OUT_W=R+'ArtSource/work/c1_4/';START=368;T=2*math.pi/H;U=X-OX
s.MOON=np.array([1.21,1.14,.97]);s.AMB=np.array([.39,.44,.46])      # 昼：日が高く、開けて明るい
EDGE=230;GATE=1018                                                    # GATE＝門の足元の y（自機の 4.7 ユニット先）
bump=np.clip((np.minimum(SY%H,H-SY%H)-EDGE*.55)/190,0,1);bump=bump*bump*(3-2*bump);gb=np.exp(-((SY-GATE-20)/150)**2)*LAST   # 0＝つなぎ目
rs=np.random.RandomState(5)
# ── 高さ：道は低く、両わきは根と土で盛り上がる ──
wob=(N(13,40,50,4)-.5)*44
OPEN=900;fw=1/(1+np.exp(-(SY-OPEN)/45))                                # 森の外れの 1 枚は、OPEN より上（先）で森が開けて柵の道になる（2 つ目の波「柵の前」に間に合わせる）
wide=(16*fw if FIRST else 0 if not LAST else -12)*bump;wl=26+wide+7*np.sin(SY*T*2+2)+6*np.sin(SY*T*5+1)+wob*.6;wr=26+wide+7*np.sin(SY*T*3+.4)+6*np.sin(SY*T*7+3)+wob*.5
wl=wl*(1-gb)-300*gb*(gb>.3);wr=wr*(1-gb)-300*gb*(gb>.3)
e=np.maximum(wl-U,U-(224-wr))                                        # 0 より上が茂みの中
# けもの道：細く曲がる本道と、茂みへ抜ける横道
tcf=lambda y:112+(9*np.sin(y*T*2+.6)+5*np.sin(y*T*5+2))*(1-np.exp(-((y-GATE)/260)**2)*LAST)
SIDE=();tc=tcf(SY);half=38+4*np.sin(SY*T*3+1)+(4-15*fw if FIRST else 4)*bump+gb*46;td=np.abs(U-tc)-half;td=td+(N(13,15,16,3,2.)-.5)*20
sidem=np.zeros((D,W))
for y,o,sl in SIDE:
    v=((SY-y-(U-112)*sl+H/2)%H)-H/2;q=np.where((U-tc)*o>-6,np.abs(v)/GY-25+(N(13,15,16,3,6.)-.5)*14,99.);td=np.minimum(td,q);sidem=np.maximum(sidem,np.clip(.5-q/12,0,1))
tr=np.clip(.5-td/7,0,1)
z=ss((e+6)/30)*(10+(N(29,40,50,3)-.5)*14)*(1-tr*.85)+(N(5,46,56,3,7.)-.5)*5+(N(41,14,16,2)-.5)*1.6-nd.gaussian_filter(tr,3)*4
# 足跡：狼（肉球と 4 本の指）と猪（二つに割れた蹄）。道に沿って続き、横道へそれる
pr=np.zeros((D,W));g=np.random.RandomState(8)
def print_(x,y,an,boar):
    cx,cy=x+OX,(y+M)/GY;c,sn=math.cos(an),math.sin(an)
    K=1.45;P=[(0,-1.9,3.4,1.5),(0,1.9,3.4,1.5),(-5,-2.2,.9,.9),(-5,2.2,.9,.9)] if boar else [(-1.4,0,2.3,2.7),(2.5,-3.5,1.7,1.0),(5.0,-1.3,1.8,1.0),(5.0,1.3,1.8,1.0),(2.5,3.5,1.7,1.0)]
    for w_ in(-JH,0,JH):
        b=cy+w_;y0,y1,x0,x1=max(0,int(b)-13),min(D,int(b)+14),max(0,int(cx)-13),min(W,int(cx)+14)
        if y1<=y0 or x1<=x0:continue
        Y,X_=np.mgrid[y0:y1,x0:x1];dx,dy=X_+.5-cx,Y+.5-b;a,b_=dx*c+dy*sn,-dx*sn+dy*c
        for f,o,rf,ro in[[K*t_ for t_ in q_] for q_ in P]:pr[y0:y1,x0:x1]=np.maximum(pr[y0:y1,x0:x1],np.clip((1-np.hypot((a-f)/rf,(b_-o)/ro))*2.5,0,1))
rut=np.zeros((D,W))                                                   # 荷車のわだち：2 本。所々で消える
for o in(-13,13):rut=np.maximum(rut,np.exp(-((U-tc-o-(N(13,30,60,2,o)-.5)*7)/2.6)**2))
rut=rut*np.clip((N(29,60,50,2,3.)-.36)*5,0,1)*tr
for i in range(150):
    y=g.rand()*H;o=(g.rand()-.5)*58;print_(tcf(y)+o,y,-math.pi/2+(g.rand()-.5)*.5,False) if FIRST and OPEN<y<H-260 and i%2 else None
pr=pr*np.clip((N(41,5,6,2,4.)-.44)*7,0,1)*np.clip((N(13,40,46,2,2.)-.38)*6,.0,1)*.55
z=z-pr*.8-rut*1.5
# 地割れ：左から道の真ん中まで走り、細くなって消える。奥の側が少し持ち上がる
gap=np.zeros((D,W))
for c,sl,x0,x1,w0,sd in(((620,-.26,-208,34,10,9),) if KIND=='strip' else ()):
    ln=c+(U-112)*sl+(N(5,46,JH,4,sd,jn=np.zeros_like(J)+.3)-.5)*46;ln=nd.gaussian_filter1d(ln,2.6,axis=1);k=np.clip((U-x1)/(x0-x1),0,1);w=w0*np.minimum(1,k*2.2)**.7*(k>0)*(.75+.5*N(13,18,JH,2,sd,jn=np.zeros_like(J)+.3));v=((SY-ln+H/2)%H)-H/2
    g=np.clip((w-np.abs(v))/3.2,0,1);gap=np.maximum(gap,g);z+=5*(k>0)*np.clip(k*3,0,1)*np.clip(-v/2,0,1)*np.clip(1+(v+10)/90,0,1)
gap=nd.gaussian_filter(gap,(.8,2.6));gap=np.where(gap<.04,0,gap);hole=gap>.05;z=z-gap*20
z,isr,tone,rh=land.rocks(z,e-10,((700,20,.6),),hole|(tr>.25)|(bump<.5)|(gb>.05),side=70,seed=40,small=240)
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
if FIRST:fallen(262,1010,2.86,92,9.5,57,.9)
CLAW=();TREES=[];STUMP=[]
def spots(sd,lo,hi,kind):                                             # 木と切り株の置き場所。村に近いほど木が減り、切り株が増える
    g=np.random.RandomState(sd)
    for o in(-1,1):
        y=lo+g.rand()*30
        while y<hi:
            x,r,h,c,k=(-22-g.rand()*26) if o<0 else (246+g.rand()*26),8+g.rand()*4,74+g.rand()*24,40+g.rand()*17,g.rand()
            if kind=='gate':pass
            elif kind=='first' and k<.92 or kind=='road' and k<.42:TREES.append((x,y,r,h,c))
            else:STUMP.append((x+(56 if o<0 else -56)+(g.rand()-.5)*22,y,8+g.rand()*3))
            y+=(66 if kind=='first' else 78)+g.rand()*60
    for i in range(int(92*(hi-lo)/H)):
        x=g.rand()*W-OX;y=lo+g.rand()*(hi-lo);m=(-46,270) if kind!='road' else (-62,286)
        if m[0]<x<m[1] or kind=='gate' or g.rand()<(0 if kind=='first' else .25):continue
        TREES.append((x,y,8+g.rand()*5,72+g.rand()*30,42+g.rand()*20))
spots(29,0,EDGE,'road');spots(30,H-EDGE,H,'road');inn=(EDGE,H-EDGE)
if LAST:spots(31,1180,inn[1],'road');spots(33,inn[0],700,'gate')
elif FIRST:spots(32,OPEN-20,inn[1],'first');spots(34,inn[0],OPEN-60,'road')
else:spots(32,*inn,'road')
for i,(x,y,r,h,c) in enumerate(TREES):
    if -60<x<284:roots(x,y,7,40+c*.5,r*.42,300+i*11)
BUSH=[]
def shrubs(sd,lo,hi,p):                                               # 茂み：つなぎ目は同じ。森の外れは濃く、柵の道はまばら
    g=np.random.RandomState(sd)
    for o in(-1,1):
        y=lo+4.
        while y<hi-6:
            row=e[int((y+M)/GY)%D,OX:OX+224];xs_=np.where(row<3)[0];ed=xs_[0] if o<0 else xs_[-1]
            for q in range(3):
                x=ed+o*(5+q*17+g.rand()*12);v=g.rand(4)
                if v[0]<p[q]:None if any(abs(x-a)<20 and -9<y-b<24 for a,b,_ in STUMP) else BUSH.append((x,(y+(v[1]-.5)*12)%H,1.,2+v[2]*5+q*3,8+v[3]**1.5*11+q*4))
            y+=19+g.rand()*9
PR=(.30,.55,.8);shrubs(12,0,EDGE,PR);shrubs(13,H-EDGE,H,PR)
if LAST:shrubs(14,1190,inn[1],PR)
elif FIRST:shrubs(15,OPEN-10,inn[1],(.58,1,1));shrubs(16,inn[0],OPEN-10,PR)
else:shrubs(15,*inn,PR)
isw=(wood>z+.4)&~((gap>.4)&(wood<3));z2=np.where(isw,wood,z);z2=np.where(~isw&~hole,z2+nd.gaussian_filter(isw*1.,(4,3))*2.2,z2);isr&=~isw;z=z2
# ── 影・光 ──
sh=np.zeros((D,W))
for k in range(2,80,2):q=nd.shift(z,(s.ly*k,s.lx*k),order=0,mode='nearest');sh=np.maximum(sh,(q>z+s.lz*k+.5)*1.)
sh=nd.gaussian_filter(sh,.8);zs=np.where(isr|isw|hole,z,nd.gaussian_filter(z,1.4));gy,gx=np.gradient(zs);nz=1/np.sqrt(gx**2+gy**2+1);dif=np.clip((gx*.56-gy*.40+.72)*nz,0,1.12);occ=np.clip((nd.gaussian_filter(z,(7,5))-z)*.045,0,.32)
# ── 色 ──
l=np.tile(tl_@L3,(10,3))[:JH];l=np.vstack([l[-J0:],l,l[:J0]])[:D,:W];l=l-l.mean();big=N(29,60,76,3)-.5;f1=N(41,3,3.6,2)-.5
v=148+big*26+f1*24+l*.18;col=v[...,None]*np.array([1.05,.93,.77])
gm=np.clip((e+22)/40+(N(13,30,36,4,1.5)-.5)*3.0-.28,0,1);lawn=np.clip(.66+(N(13,22,26,3,8.)-.5)*1.1,.30,.80);gm=np.maximum(gm,lawn)*(1-tr*.96);gm=np.where(isr|isw|hole,0,gm)                # 草：わきほど濃い
mo=np.clip((N(5,34,40,4,4.)-.50)*6+(N(41,4,5,2,6.)-.5)*2.4,0,1)*(1-gm)*.62;mc=np.stack([84+f1*30,92+f1*34,54+f1*16],-1);mo=mo*(1-tr*.8);wet=nd.gaussian_filter(pr,7)*2.2*tr;wet=np.clip(wet+(N(5,20,26,2,3.)-.62)*4*(tr>.5),0,1);col=col*(1+.05*tr-.26*wet-.34*pr-.20*rut)[...,None];col=col*(1-mo[...,None])+mc*mo[...,None]          # 苔と落ち葉の混ざる土
md=(1-ss((e+14)/22))[...,None];gc=np.stack([72+f1*24,84+f1*30,44+f1*14],-1)*(1-md)+np.stack([108+f1*32+big*26,126+f1*38+big*28,62+f1*20+big*10],-1)*md;col=col*(1-gm[...,None]*.9)+gc*gm[...,None]*.9
lf=(N(41,2.7,3.4,1,9)>.80)&(N(13,24,30,2,5.)+np.clip((e+30)/90,-.16,.2)>.52)&~isr&~isw&~hole;pal=np.array([[138,108,66],[122,90,56],[148,122,78],[104,80,52]]);pi=(N(29,3,3.4,1,3.)*7.99).astype(int)%4;col[lf]=pal[pi][lf]                # 落ち葉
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
rp=lambda a,b,c:np.sin(2*math.pi*(a*X/W-b*J/JH)+c);ray=.30+.70*np.clip((rp(4,10,.4)+.7*rp(6,15,2.)+.5*rp(10,25,1.)+(N(29,30,40,2,3.)-.5)*1.2)*.9+.35,0,1)
lit=(.20+.76*dif)*(1-sh*.62)-occ;lit=lit*(1-can*.46)*(.76+.46*ray);lit=lit*(1-np.clip((np.abs(U-112)-130)/140,0,1)*.40);lit=np.clip(lit,0,1)
top=np.dstack([s.light(np.clip(col,0,255),lit),hole*1.,np.maximum(gm,mo*.55*~(isr|isw|hole)),lit])
top[...,:3]=land.flat(top[...,:3],10.,3,isw|hole)
im=np.zeros((H+M*2+140,W,6));xs=np.arange(W);sy=SY-z*HZ+M+60
for j in range(D-1):
    a=np.round(sy[j]).astype(int);n=np.maximum(np.round(sy[j+1]).astype(int)-a,1)
    for q in range(int(n.max())):yy=a+q;ok=(q<n)&(yy>=0)&(yy<im.shape[0]);im[yy[ok],xs[ok]]=top[j][ok]
im=im[60:60+H+M*2];HH=im.shape[0];hs=im[...,3]>.5;gg=im[...,4];lt=im[...,5];im=im[...,:3].copy();YY,XX=np.mgrid[0:HH,0:W]
land.blades(im,gg,lt,hs,[(1,150000,lambda g,c:(g>.15)*g*(.25+.75*c)*.85,2,4),(2,70000,lambda g,c:(g>.82)*(.25+c*c)*.8,5,9)],(66,82,42),(128,126,66))
SN=lambda i,sx,sy_,o=1,ox=0.:N(i,sx,sy_/GY,o,ox,XX+.5,((YY-M)%H)/H)
rj=((YY-M)%H)/GY;rs_=lambda a,b,c:np.sin(2*math.pi*(a*XX/W-b*rj/JH)+c);bm=np.clip((rs_(4,10,.4)+.7*rs_(6,15,2.)+.5*rs_(10,25,1.))*.9+.35,0,1)[...,None];T_.SUN=np.array([.86,.91,.92])*(1-bm)+np.array([1.10,1.08,.97])*bm                     # 地面と同じ日の帯を、木にも当てる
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
WD=T_.WOOD
def dab(x,y,c):
    if 0<=y<HH and 0<=x<W:im[int(y),int(x)]=np.minimum(c*T_.SUN[int(y),int(x)],255)
def stake(x,Y,r,h,sd,tilt=0.,cut=True):                             # 先をとがらせた丸太を 1 本立てる
    q=np.random.RandomState(sd);x+=OX;y0,y1,x0,x1=int(Y-h-2),int(Y+r*.6)+1,int(x-r-abs(tilt)*h-2),int(x+r+abs(tilt)*h+3);Y_,X_=np.mgrid[y0:y1,x0:x1]+.5;t=Y-Y_;tip=np.clip((h-t)/(r*2.7),0,1) if cut else np.where(t<h,1.,0.);u=(X_-x-tilt*t)/np.maximum(r*(.94+.06*np.sin(t*.2+sd))*np.maximum(tip,.16),.5);m=(np.abs(u)<1)&(t<h)&(t>-r*.5*np.sqrt(np.clip(1-u*u,0,1)))
    L=.56+(q.rand()-.5)*.10-.26*u-.24*np.clip(np.abs(u)-.55,0,1)+T_.bark(u,t,r,sd,3)*.75-.16*np.exp(-np.maximum(t,0)/(r*.9));w=(t>h-r*2.7) if cut else (t<-9);L=np.where(w,.80-.30*(u>.1)+T_.SHN[Y_.astype(int)%256,X_.astype(int)%256]*.03,L);c=T_.ramp(WD,T_.tone(L));ok=m&(Y_>=0)&(Y_<HH)&(X_>=0)&(X_<W);a,b=Y_[ok].astype(int),X_[ok].astype(int);im[a,b]=np.minimum(c[ok]*T_.SUN[a,b],255);T_.OVER[a,b]=False
def beam(x0,y0,x1,y1,r,sd,lt=.04):                                           # 横木
    A=np.zeros((int(abs(y1-y0)+r*4)+6,int(abs(x1-x0)+r*4)+6,4));ox,oy=min(x0,x1)-r*2-2,min(y0,y1)-r*2-2;T_._tube(A,[(x0-ox,y0-oy),((x0+x1)/2-ox,(y0+y1)/2-oy+.6),(x1-ox,y1-oy)],r,r*.92,np.random.RandomState(sd),lt);T_.put(im,(A,0,0),ox+OX,oy)
def rope(x,y,w,n=4):                                                  # 縄の巻き
    for i in range(n):
        for k in range(int(w)):dab(x+OX-w/2+k,y+i*2+(k*.5)%2,np.array([170,148,104.])*(1.-.38*k/w));dab(x+OX-w/2+k,y+i*2+1+(k*.5)%2,np.array([104,86,58.])*(1.-.3*k/w))
def wall(x0,y0,x1,y1,h,sd,gaps=(),rails=True):                        # 丸太の柵：高さと傾きが少しずつ違う。地震で抜けた所がある
    q=np.random.RandomState(sd);L=abs(x1-x0)+abs(y1-y0)*.9;n=max(2,int(L/8.6));P=[]
    for i in range(n):
        f=(i+.5)/n;v=q.rand(5);P.append((x0+(x1-x0)*f,y0+(y1-y0)*f+v[4]*1.6,4.4+v[0]*.9,h*(.88+.2*v[1])*(.5 if i in gaps else 1),(v[2]-.5)*.07+(.16 if i+1 in gaps else 0)))
    for x,y,r,hh,t in P:T_.shade(im,x+OX+6,y+1,r*2.2,r*1.1,.7)
    for i,(x,y,r,hh,t) in enumerate(P):stake(x,y,r,hh,sd*17+i,t,i not in gaps)
    if rails:
        for f in(.34,.68):
            a,b=P[0],P[-1];beam(a[0],a[1]-h*f,b[0],b[1]-h*f+1,2.1,sd+3)
            for i in range(2,n-1,5):rope(P[i][0],P[i][1]-h*f-4,8)
    g=np.random.RandomState(sd+9)
    for i,(x,y,r,hh,t) in enumerate(P):
        if i%2:T_.foot(im,x+OX,y+1,r*.6,g,1.)
def spikes(x,Y,s_,sd):                                                # 逆茂木：とがらせた杭を斜めに組んだ低い柵
    q=np.random.RandomState(sd);A=np.zeros((58,84,4));bx,by=42,44;T_.shade(im,x+OX+3,Y+2,30,8,.62)
    for i in range(3):
        px=bx-23+i*23+(q.rand()-.5)*6
        for d in(1,-1):
            a,b=(px-d*9,by+4-(d<0)*4),(px+d*(9+q.rand()*4),by-24-q.rand()*7);T_._tube(A,[a,((a[0]+b[0])/2,(a[1]+b[1])/2),b],3.7,2.4,q,.16 if d>0 else .02)
            u=np.array([b[0]-a[0],b[1]-a[1]]);u=u/np.hypot(*u)
            for k in range(-4,5):
                w=2.6*(1-(k+4)/9);c_=np.array(b)+u*k
                for o in np.arange(-w,w+.1,.5):A[int(c_[1]+u[0]*o),int(c_[0]-u[1]*o)]=(*(WD[4]*(1. if o*d<.6 else .74)),255.)
    T_._tube(A,[(bx-34,by-7),(bx,by-8),(bx+34,by-6)],4.2,3.6,q,.10);T_.put(im,(A[:,::-1] if s_<0 else A,bx,by),x+OX,Y);T_.foot(im,x+OX-14,Y+4,7,q,1.);T_.foot(im,x+OX+16,Y+4,7,q,1.)
def stump(x,Y,r,sd):                                                  # 切り株：年輪の見える平らな切り口
    q=np.random.RandomState(sd);T_.shade(im,x+OX+4,Y+2,r*2.2,r*1.1,.6);A=np.zeros((int(r*5)+10,int(r*6)+10,4));cx,cy=A.shape[1]/2,A.shape[0]*.62;Y_,X_=np.mgrid[0:A.shape[0],0:A.shape[1]]+.5
    for a in(.1,.8,1.6,2.4,3.1):l=r*(1.6+q.rand()*.7);T_._tube(A,[(cx+math.cos(a)*r*.6,cy-r*.3),(cx+math.cos(a)*r*1.1,cy+math.sin(a)*r*.5),(cx+math.cos(a)*l,cy+math.sin(a)*l*.62)],r*.42,.8,q,-.06)
    h=r*.95;u=(X_-cx)/r;m=(np.abs(u)<1)&(Y_<cy+.6*r*np.sqrt(np.clip(1-u*u,0,1)))&(Y_>cy-h);L=.55-.24*u+T_.bark(u,cy-Y_,r,sd)*.9;A[m]=np.c_[T_.ramp(WD,T_.tone(L[m])),np.full(m.sum(),255.)]
    d=np.hypot((X_-cx)/r,(Y_-cy+h)/(r*.6))+(T_.noise(q,*u.shape,2,2)*.02);m=d<1;R_=.80-.10*(np.sin(d*r*2.1)>.45)-.22*(d>.86);A[m]=np.c_[T_.ramp(WD,R_[m]+.04*(X_[m]<cx)),np.full(m.sum(),255.)];T_.put(im,(A,cx,cy),x+OX,Y);T_.foot(im,x+OX,Y+2,r,q,1.)
def pile(x,Y,sd):                                                     # 薪の山：柵を直すための丸太
    q=np.random.RandomState(sd);A=np.zeros((64,84,4));T_.shade(im,x+OX+6,Y+2,34,12,.6)
    for row,n in enumerate((4,3,2)):
        for i in range(n):
            cx,cy=20+row*5.4+i*10.8,52-row*8.6;T_._tube(A,[(cx+18,cy-13),(cx+9,cy-6.5),(cx,cy)],5.2,5.2,q,(q.rand()-.5)*.1);Y_,X_=np.mgrid[0:64,0:84]+.5;d=np.hypot(X_-cx,Y_-cy)/5.;m=d<1;A[m]=np.c_[T_.ramp(WD,(.80-.10*(np.sin(d*9)>.4)-.2*(d>.82))[m]),np.full(m.sum(),255.)]
    T_.put(im,(A,38,56),x+OX,Y+3);T_.foot(im,x+OX-10,Y+4,8,q,1.)
it=[];T_.OVER=np.zeros((HH,W),bool)                                 # 頭の上に来る所（門の横木と屋根・鐘の屋根・木の葉）
def add(y,f):it.append((y,f))
SPOT=[]
def side(sd,lo,hi):                                                   # 道のわき：短い柵の切れ端・逆茂木
    q=np.random.RandomState(sd);y=lo;o=1 if q.rand()<.5 else -1;i=0
    while y<hi:
        n=q.rand();yy=y;ox=(lambda a:a if o<0 else 224-a)
        if n<.55:x0,x1,dy=ox(-34),ox(38+q.rand()*10),(q.rand()-.2)*30;add(max(yy,yy+dy)-2,lambda Y,a=(x0,yy,x1,yy+dy,sd*31+i,int(q.rand()*4)+1):wall(a[0],Y+2-(max(0,a[3]-a[1])),a[2],Y+2-(max(0,a[3]-a[1]))+a[3]-a[1],44,a[4],(a[5],)))
        else:x=ox(14+q.rand()*8);add(yy,lambda Y,a=(x,o,sd*31+i):spikes(a[0],Y,a[1],a[2]))
        SPOT.append((x if n>=.55 else (x0+x1)/2,y));y+=88+q.rand()*52;o=-o;i+=1
if KIND=='strip':side(3,250,H-240);SPOT.append((200,930));add(930,lambda Y:pile(200,Y,5))
if FIRST:
    side(6,250,OPEN-240);SPOT+=[(196,OPEN-150),(26,OPEN-78)];add(OPEN-150,lambda Y:wall(172,Y,232,Y-8,44,88,(5,)));add(OPEN-78,lambda Y:spikes(26,Y,1,89))
hid=lambda x,y,d:FIRST and EDGE<y<OPEN+60 and any(abs(x-a)<58 and -14<y-b<d for a,b in SPOT)   # 柵を隠す木と茂みは置かない
if LAST:
    side(8,1215,H-240)
    add(GATE+1,lambda Y:wall(-208,Y-3,40,Y-1,54,41,(12,)));add(GATE+1.1,lambda Y:wall(184,Y-1,432,Y-4,54,42,(9,10)))
    import c1_4_guides as G_,c_view
    from PIL import ImageFilter
    def art(n,v,k,line):                                              # 生成した絵（ArtSource/raw/ch1）を、下絵と同じ大きさ・足元で 32 ドットにする。line＝この線（元の絵の x,y）より上が頭の上に来る所
        i=np.array(Image.open(R+'ArtSource/raw/ch1/'+n+'.png').convert('RGB')).astype(float);mg=np.minimum(i[...,0],i[...,2])-i[...,1];al=np.where(mg>18,0.,1.);ys,xs_=np.where(al>0);y0,y1,x0,x1=ys.min(),ys.max()+1,xs_.min(),xs_.max()+1
        X_,Y_=np.arange(i.shape[1])[None],np.arange(i.shape[0])[:,None];top=(Y_<np.interp(X_,*zip(*line)))*al
        g=c_view.small(v);gy,gx=np.where(g[...,3]>0);w,h=int(gx.max()-gx.min()+1),0;z=w/(x1-x0);h=round((y1-y0)*z)
        q=lambda m:np.array(Image.fromarray((m[y0:y1,x0:x1]).astype('float32')).resize((w,h),Image.BOX))
        A=q(al);C_=np.dstack([q(i[...,c]*al)/np.maximum(A,1e-3) for c in range(3)]);C_=np.array(Image.fromarray(np.clip(C_,0,255).astype('uint8')).filter(ImageFilter.UnsharpMask(1,40,2))).astype(float)
        mg=np.minimum(C_[...,0],C_[...,2])-C_[...,1];C_[...,2]-=np.maximum(mg-4,0)*.9;C_[...,0]-=np.maximum(mg-14,0)*.5
        L=(C_@L3)[...,None];C_=(L+(C_-L)*.74)*k                       # 柵の木と色みをそろえる
        o=np.dstack([C_,(A>.5)*255.]);return o,v.ox/v.k-gx.min(),(v.oy/v.k-gy.max())+h-1,(q(top)>.5*A)&(A>.5)
    def stamp(P_,x,Y):                                                # 置いて、頭の上に来る所に印を付ける
        A,ax,ay,tp=P_;T_.CROWN[id(A)]=tp;T_.put(im,(A,ax,ay),x+OX,Y)
    AG=art('village_gate',G_.gate(4),np.array([.97,.98,.92]),[(0,326),(385,336),(1000,364),(1536,380)]);AB=art('village_bell',G_.bell(4),np.array([.95,.96,.90]),[(0,392),(1254,414)])
    def gate_(Y):                                                     # 大門：地震で傾き、つっかえ棒と縄で支えている（開発者が生成した絵）
        im[int(Y-26):int(Y+16),OX+52:OX+176]*=(1-.30*np.clip(np.minimum(np.arange(42),41-np.arange(42))/14,0,1))[:,None,None]
        for sg in(-1,1):
            T_.shade(im,112+OX+sg*64+7,Y+3,22,9,.6)
            for x,y in((95,20),(81,24)):T_.shade(im,112+OX+sg*x+3,Y+y,8,4,.66)
        stamp(AG,112,Y);g=np.random.RandomState(5)
        for sg in(-1,1):
            for x,y,r in((95,21,4),(81,25,4),(66,6,9)):T_.foot(im,112+OX+sg*x,Y+y,r,g,1.)
    def bell_(x,Y):                                                   # 知らせの鐘（開発者が生成した絵）
        T_.shade(im,x+OX+5,Y+2,24,8,.62);stamp(AB,x,Y);g=np.random.RandomState(5)
        for sg in(-1,1):T_.foot(im,x+sg*20+OX,Y+3,5,g,1.)
    add(GATE+2,gate_);add(GATE+80,lambda Y:bell_(22,Y));add(GATE+92,lambda Y:spikes(204,Y,-1,77));add(GATE+150,lambda Y:spikes(14,Y,1,78));add(GATE+44,lambda Y:pile(222,Y,9))
for i,(x,y,r) in enumerate(STUMP):
    if not any(abs(x-a)<56 and abs(y-b)<44 for a,b in SPOT):add(y,lambda Y,a=(x,r,i):stump(a[0],Y,a[1],60+a[2]))
for x,y,an,L,r,sd,ms in LOGS:it.append((y+(min(0,math.sin(an)*L*GY*.5)),lambda Y,a=(x,y+min(0,math.sin(an)*L*GY*.5),y,math.atan2(math.sin(an)*GY,math.cos(an)),L*math.hypot(math.cos(an),math.sin(an)*GY),r,sd,ms):T_.log(im,a[0]+OX,Y-(a[1]-a[2]),a[3],a[4],a[5]*1.20,a[6],a[7],(1.09,1.08,1.))))
for i,(x,y,r,h) in enumerate(CLAW):it.append((y,lambda Y,a=(x,r,h,i):tree(a[0],Y,a[1],a[2],46,700+a[3],-26 if a[0]<112 else 26,a[3]!=1)))
for i,(x,y,r,h,c) in enumerate(BUSH):hid(x,y,40) or it.append((y,lambda Y,a=(x,r,h,c,i):tree(a[0],Y,a[1],a[2],a[3],1300+a[4],n=11)))
for i,(x,y,r,h,c) in enumerate(TREES):hid(x,y,96) or it.append((y,lambda Y,a=(x,r,h,c,i):tree(a[0],Y,a[1],a[2],a[3],900+a[4])))
g=np.random.RandomState(33);ez=lambda x,y:e[int((y+M)/GY),int(x+OX)]
for i in range(700):
    x,y=g.rand()*W-OX,g.rand()*H;x=int(np.clip(x,-206,430))
    if ez(x,y)<-3 or LAST and y<GATE+20 or not FIRST and i%2 or(x<0 or x>224)and g.rand()<.75 or hole[int((y+M)/GY),x+OX] or isw[int((y+M)/GY),x+OX]:continue
    it.append((y,lambda Y,x=x,i=i:fern(x+OX,Y-ez(x,(Y-M)%H)*0-6,8+i%4,11+i%7,i)))
for y,f in sorted([(y+M+k*H,f) for y,f in it for k in(-1,0,1) if -20<y+M+k*H<HH+200],key=lambda q:q[0]):f(int(y))
out=np.dstack([np.clip(im,0,255),np.full((HH,W),255.)])[M:M+H];out=np.round(out);Image.fromarray(out.astype('uint8')).save(OUT+KIND+'.png')
T_.save_over(im,M,H,OUT+KIND+'_over.png')
if KIND=='strip':open(OUT+'layout.txt','w').write(f'strip {W} {H} {START}\nlight 255 244 206 0.14\nfog 190 204 170 0.08\nnodepth\ngate 1024 959\n')   # gate：大門の足元と軒下の y（門をくぐった背の高いボスを屋根より手前に出す）
a=(out[...,:3]@L3)/255;np.save(OUT_W+KIND+'_edge.npy',np.stack([out[0,:,:3],out[-1,:,:3]]));print(KIND,'つなぎ目',round(float(np.abs(out[-1,:,:3]-out[0,:,:3]).mean()),1),'隣の行',round(float(np.abs(np.diff(out[:80,:,:3],axis=0)).mean()),1),'道の明るさ',a[:,280:360].mean().round(2),'わき',a[:,215:255].mean().round(2))
