# 1 章 2 面「荒れた森」の背景：幅 20×長さ 48 ユニット（640×1536）を 1 枚。上下がつながる
#   砂浜（c1_1_strip.py）と同じ作り方：地面・岩・倒木・根・地割れを 1 つの高さの地図に描き、同じ光を当てる（部品＝land.py）
#   木は左右だけ。幹と葉の茂みもコードで描く（貼り絵は使わない）。真ん中は明るく開ける（敵と弾が葉に隠れない）
#   使い方：python3 c1_2_strip.py [出力フォルダー]（無ければ Assets/Resources/Scenery/C1_Stage02/）
import os,sys,math,uuid,numpy as np
from PIL import Image
from scipy import ndimage as nd
import c0_seal as s,land
from c0_strip import N,X,J,SY,W,H,M,OX,J0,JH,D,GY,HZ,L3,tl_
from land import ss
from c_ground import R
OUT=(sys.argv[1].rstrip('/')+'/') if len(sys.argv)>1 else R+'Assets/Resources/Scenery/C1_Stage02/';os.makedirs(OUT,exist_ok=True)
START=368;T=2*math.pi/H;U=X-OX
s.MOON=np.array([1.17,1.09,.90]);s.AMB=np.array([.36,.43,.46])      # 午前の森：日は暖かく、木陰は青緑
rs=np.random.RandomState(5)
# ── 高さ：道は低く、両わきは根と土で盛り上がる ──
wob=(N(13,40,50,4)-.5)*44
wl=34+12*np.sin(SY*T*3+1)+8*np.sin(SY*T*5)+wob;wr=32+11*np.sin(SY*T*4+2.4)+7*np.sin(SY*T*7+1)+wob*.8
e=np.maximum(wl-U,U-(224-wr))                                        # 0 より上が森の中
z=ss((e+6)/34)*(9+(N(29,40,50,3)-.5)*14)+(N(5,46,56,3,7.)-.5)*5+(N(41,14,16,2)-.5)*1.6
# 地割れ：左から道の真ん中まで走り、細くなって消える。奥の側が少し持ち上がる
gap=np.zeros((D,W))
for c,sl,x0,x1,w0,sd in((770,-.30,-208,128,15,3),(1395,.26,432,86,12,8),(300,-.24,432,140,9,6)):
    ln=c+(U-112)*sl+(N(5,46,JH,4,sd,jn=np.zeros_like(J)+.3)-.5)*46;k=np.clip((U-x1)/(x0-x1),0,1);w=w0*np.minimum(1,k*2.2)**.7*(k>0)*(.75+.5*N(13,18,JH,2,sd,jn=np.zeros_like(J)+.3));v=((SY-ln+H/2)%H)-H/2
    g=np.clip((w-np.abs(v))/3.2,0,1);gap=np.maximum(gap,g);z+=5*(k>0)*np.clip(k*3,0,1)*np.clip(-v/2,0,1)*np.clip(1+(v+10)/90,0,1)
hole=gap>.02;z=z-gap*20
z,isr,tone,rh=land.rocks(z,e-10,((210,20,.55),(560,22,.8),(960,18,.6),(1180,18,.45)),hole,side=70,seed=40,small=240)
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
PLATES=[]
def fallen(x,y,an,L,r,sd,ms):                                       # 倒れた木：根元は土ごとめくれて、根が扇に開く
    c,sn=math.cos(an),math.sin(an);g=np.random.RandomState(sd);tip=(x+c*L,y+sn*L*GY);tube([(x,y),(x+c*L*.5+sn*3,y+sn*L*.5*GY),tip],r,r*.62,.45,sd,ms)
    for k,(f,o_,l) in enumerate(((.55,1,.26),(.74,-1,.30),(.88,1,.20))):bx,by=x+c*L*f,y+sn*L*f*GY;a=an+o_*(.7+g.rand()*.3);tube([(bx,by),(bx+math.cos(a)*L*l*.6,by+math.sin(a)*L*l*.6*GY),(bx+math.cos(a+.3)*L*l,by+math.sin(a+.3)*L*l*GY)],r*.42,1.2,.9,sd+k,ms*.5)
    PLATES.append((x,y,an,r,sd))                                      # 根鉢（めくれ上がった土と根）は、画面に写した後で描く
fallen(84,1016,math.pi+.42,150,11.,31,.45);fallen(240,470,2.80,98,10.5,57,.9);fallen(192,1236,.30,110,10.,77,.5)
for x,y in((20,640),(207,846),(12,1240)):roots(x,y,7,46,4.6,int(x*7+y))
TREES=[];g=np.random.RandomState(17)                                 # 左右の木：(x, 足元の y, 幹の太さ, 高さ, 葉の広がり)
for sd_ in(-1,1):
    y=30.
    while y<H-40:
        x=(-14-g.rand()*26) if sd_<0 else (238+g.rand()*26)
        if not any(abs(y-c)<(74 if c==985 else 52) for c in((985,) if sd_<0 else (470,1250))):TREES.append((x,y,8+g.rand()*4,74+g.rand()*24,42+g.rand()*17))
        y+=70+g.rand()*66
for i in range(92):
    x=g.rand()*W-OX;y=g.rand()*H
    if -46<x<270:continue
    TREES.append((x,y,8+g.rand()*5,72+g.rand()*30,42+g.rand()*20))
for i,(x,y,r,h,c) in enumerate(TREES):
    if -60<x<284:roots(x,y,7,40+c*.5,r*.42,300+i*11)
isw=(wood>z+.4)&~((gap>.4)&(wood<3));z2=np.where(isw,wood,z);z2=np.where(~isw&~hole,z2+nd.gaussian_filter(isw*1.,(4,3))*2.2,z2);isr&=~isw;z=z2
# ── 影・光 ──
sh=np.zeros((D,W))
for k in range(2,80,2):q=nd.shift(z,(s.ly*k,s.lx*k),order=0,mode='nearest');sh=np.maximum(sh,(q>z+s.lz*k+.5)*1.)
sh=nd.gaussian_filter(sh,.8);zs=np.where(isr|isw|hole,z,nd.gaussian_filter(z,1.4));gy,gx=np.gradient(zs);nz=1/np.sqrt(gx**2+gy**2+1);dif=np.clip((gx*.56-gy*.40+.72)*nz,0,1.12);occ=np.clip((nd.gaussian_filter(z,(7,5))-z)*.045,0,.32)
# ── 色 ──
l=np.tile(tl_@L3,(10,3))[:JH];l=np.vstack([l[-J0:],l,l[:J0]])[:D,:W];l=l-l.mean();big=N(29,60,76,3)-.5;f1=N(41,3,3.6,2)-.5
v=148+big*26+f1*24+l*.18;col=v[...,None]*np.array([1.05,.93,.77])
gm=np.clip((e+22)/40+(N(13,30,36,4,1.5)-.5)*3.0-.28,0,1);gm=np.where(isr|isw|hole,0,gm)                # 草：わきほど濃い
mo=np.clip((N(5,34,40,4,4.)-.50)*6+(N(41,4,5,2,6.)-.5)*2.4,0,1)*(1-gm)*.62;mc=np.stack([84+f1*30,92+f1*34,54+f1*16],-1);col=col*(1-mo[...,None])+mc*mo[...,None]          # 苔と落ち葉の混ざる土
gc=np.stack([72+f1*24,84+f1*30,44+f1*14],-1);col=col*(1-gm[...,None]*.9)+gc*gm[...,None]*.9
lf=(N(41,2.7,3.4,1,9)>.80)&(N(13,24,30,2,5.)+np.clip((e+30)/90,-.16,.2)>.52)&~isr&~isw&~hole;pal=np.array([[138,108,66],[122,90,56],[148,122,78],[104,80,52]]);pi=(N(29,3,3.4,1,3.)*7.99).astype(int)%4;col[lf]=pal[pi][lf]                # 落ち葉
ld=nd.shift(lf,(1,1),order=0)&~lf;col[ld]*=.80
col=land.rockcol(col,isr,tone,l,z,nz,(1.02,1.,.88),112.,.45)
rm=np.clip((N(5,12,14,3,2.)-.46)*7,0,1)*np.clip((nz-.60)*4,0,1)*isr;col=col*(1-rm[...,None]*.7)+np.array([80,94,52])*(.85+f1*.6)[...,None]*rm[...,None]*.7        # 岩の苔
bark=np.sin(wv*7.5+np.sin(wu*.13)*1.4+(N(5,8,9,2)-.5)*3);bv=88+bark*13+(N(41,4,5,2)-.5)*26-np.abs(wv)*10;bc=bv[...,None]*np.array([1.10,.95,.76]);bm=np.clip((N(13,13,16,3,3.)-.60+moss*.24)*6,0,1)*np.clip((nz-.5)*3,0,1);bc=bc*(1-bm[...,None]*.8)+(np.stack([82+f1*36,98+f1*40,48+f1*18],-1))*bm[...,None]*.8;soil=(66+f1*44+big*10)[...,None]*np.array([1.12,.90,.70]);bc=np.where((moss<0)[...,None],soil,bc);col=np.where(isw[...,None],bc,col)
st=((-z)+(N(5,12,16,2)-.5)*5+X*.10)%6.;gcol=np.where(st<1.6,116,np.where(st<3.8,82,62))[...,None]*np.array([1.10,.94,.76]);dk=np.clip(-z/20,0,1)[...,None];col=np.where((gap>.05)[...,None],gcol*(1-dk*.62),col)
# 木漏れ日：左右は葉の影、真ん中は開けて明るい。斜めの光の帯が道を横切る
can=np.zeros((D,W))
for x,y,r,h,c in TREES:
    dy=((SY-(y-h*.50)+H/2)%H)-H/2;can=np.maximum(can,1.25-np.hypot((U-x-h*.42)/(c*1.15),dy/(c*.80)))
can=np.clip((can+(N(41,13,15,3)-.5)*1.5)*2.2,0,1);can=np.round(can*3)/3
rp=lambda a,b,c:np.sin(2*math.pi*(a*X/W-b*J/JH)+c);ray=np.clip((rp(4,10,.4)+.7*rp(6,15,2.)+.5*rp(10,25,1.)+(N(29,30,40,2,3.)-.5)*1.2)*.9+.35,0,1)
lit=(.20+.76*dif)*(1-sh*.62)-occ;lit=lit*(1-can*.46)*(.76+.46*ray);lit=lit*(1-np.clip((np.abs(U-112)-130)/140,0,1)*.40);lit=np.clip(lit,0,1)
top=np.dstack([s.light(np.clip(col,0,255),lit),hole*1.,np.maximum(gm,mo*.55*~(isr|isw|hole)),lit])
im=np.zeros((H+M*2+140,W,6));xs=np.arange(W);sy=SY-z*HZ+M+60
for j in range(D-1):
    a=np.round(sy[j]).astype(int);n=np.maximum(np.round(sy[j+1]).astype(int)-a,1)
    for q in range(int(n.max())):yy=a+q;ok=(q<n)&(yy>=0)&(yy<im.shape[0]);im[yy[ok],xs[ok]]=top[j][ok]
im=im[60:60+H+M*2];HH=im.shape[0];hs=im[...,3]>.5;gg=im[...,4];lt=im[...,5];im=im[...,:3].copy();YY,XX=np.mgrid[0:HH,0:W]
land.blades(im,gg,lt,hs,[(1,120000,lambda g,c:(g>.15)*g*(.25+.75*c)*.85,2,4),(2,40000,lambda g,c:(g>.5)*c*c*.75,5,6)],(66,82,42),(128,126,66))
SN=lambda i,sx,sy_,o=1,ox=0.:N(i,sx,sy_/GY,o,ox,XX+.5,((YY-M)%H)/H)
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
def tree(x,Y,r,h,c,sd):                                             # 幹 → 葉の茂み（奥・下から手前・上へ）。日は左の手前から
    q=np.random.RandomState(sd);ht=int(h*HZ);x+=OX;lean=(q.rand()-.5)*.16
    for t in range(ht+4):
        f=t/ht;rr=r*(1-.22*f)*(1+.9*math.exp(-t/5.));xc=x+lean*t;yy=Y-t
        if not 0<=yy<HH:continue
        a=np.arange(int(xc-rr),int(xc+rr)+1);a=a[(a>=0)&(a<W)]
        if not len(a):continue
        u=(a+.5-xc)/rr;b=np.sin(u*9+math.sin(t*.16+sd)*.8)*.10+(LF[int(yy),a])*.34;L=np.clip(.40-u*.34+b-.22*f,.03,1);cc=np.array([112,96,74.])*np.ones((len(a),1));mk=(LF2[int(yy),a]>.06)&(u<.3);cc[mk]=[84,98,52];im[int(yy),a]=s.light(cc,L);im[int(yy),a[[0,-1]]]*=.55
    CL=[]
    for i in range(24):
        a=q.rand()*6.28;d=math.sqrt(q.rand())*c*.92;CL.append((math.cos(a)*d,math.sin(a)*d,h+c*.30*(1-(d/c)**2)*2+q.rand()*8-6,c*(.24+q.rand()*.20)))
    CL.append((0,0,h+c*.66,c*.52));hue=q.rand()
    CL=sorted(CL,key=lambda k:k[1]*.8+k[2]*.9)
    for i,(dx,dy,hz,rr) in enumerate(CL):
        cx,cy=x+lean*h+dx,Y+dy*GY-hz*HZ;y0,y1=int(max(0,cy-rr*1.2)),int(min(HH,cy+rr*1.2));x0,x1=int(max(0,cx-rr*1.3)),int(min(W,cx+rr*1.3))
        if y1<=y0 or x1<=x0:continue
        sl=(slice(y0,y1),slice(x0,x1));u=(XX[sl]+.5-cx)/rr;w=(YY[sl]+.5-cy)/(rr*.86);d=np.hypot(u,w)+LF[sl]*.62+LF2[sl]*.5;m=d<1;hi=(i+1)/len(CL)
        L=.40-u*.30-w*.34+(LF[sl])*.95+LF2[sl]*.4+(hi-.6)*.34;L=np.clip(np.floor(L*6)/6,0,1);cc=np.array([62,84,40])*(1-L[...,None])+np.array([134,142,72])*L[...,None]+np.array([10,2,-2])*(hue-.5)*2
        p=im[sl];sh_=(np.hypot((XX[sl]+.5-cx-3)/rr,(YY[sl]+.5-cy-4)/(rr*.86))+LF[sl]*.6<1)&~m;p[sh_]*=.70;p[m]=s.light(cc,.10+L*.78)[m]
def snag(x,Y,r,h,sd):                                               # 途中で折れた幹：裂けた白い木肌が見える
    q=np.random.RandomState(sd);ht=int(h*HZ);x+=OX;sp=np.array([q.rand() for _ in range(40)])
    for t in range(ht+15):
        rr=r*(1+.9*math.exp(-t/5.));yy=Y-t
        if not 0<=yy<HH:continue
        a=np.arange(int(x-rr),int(x+rr)+1);a=a[(a>=0)&(a<W)];u=(a+.5-x)/rr;top_=ht+(sp[(np.arange(len(a))//2)%40]-.35)*18+u*5;m=t<top_;raw=t>top_-9;L=np.clip(.52-u*.36+np.sin(u*9+t*.2)*.08+LF[int(yy),a]*.3,.05,1);mk=(LF2[int(yy),a]+(sp[(np.arange(len(a))//3)%40]-.5)*.12>.05)&(u<.5)&~raw;cc=np.where(raw[:,None],np.array([184,152,106]),np.where(mk[:,None],np.array([86,100,54]),np.array([116,99,76])));L=np.clip(L+np.sign(np.sin(u*13+np.sin(t*.13)*1.3))*.07,.05,1);im[int(yy),a[m]]=s.light(cc,L)[m]
        if m.any():im[int(yy),a[m][[0,-1]]]*=.6
def plate(x,Y,an,r,sd):                                              # 根鉢：こちらを向いた土の円盤と、四方へ飛び出す根。前の地面に抜けた穴
    q=np.random.RandomState(sd);x+=OX;R_=r*2.0;sx=.80;f=1 if math.cos(an)<0 else -1;cx,cy=x+f*3,Y-R_*.62;y0,y1,x0,x1=max(0,int(cy-R_*2)),min(HH,int(cy+R_*2.4)),max(0,int(cx-R_*2.4)),min(W,int(cx+R_*2.4))
    if y1<=y0:return
    sl=(slice(y0,y1),slice(x0,x1));xx,yy=XX[sl]+.5,YY[sl]+.5;pt=np.hypot((xx-cx-f*R_*.55)/(R_*1.05),(yy-Y-1)/(R_*.46))+LF2[sl]*.9;im[sl]*=np.where(pt<.75,.50,np.where(pt<1,.74,1.))[...,None]
    ends=[]
    def root(a,l,w,front):
        t0=(.25+q.rand()*.5) if front else .8;px,py=cx+math.cos(a)*R_*sx*t0,cy+math.sin(a)*R_*t0;b=a+(q.rand()-.5)*(2.4 if front else 1.1);c0=np.array([134,106,74.]) if front else np.array([104,82,58.])
        for k in range(int(l)):
            b+=(q.rand()-.5)*.42;px+=math.cos(b);py+=math.sin(b)*.92+.10*k/l;ww=max(1,int(round(w*(1-k/l)+.5)))
            for o in range(ww):
                a_,c_=int(py)+o,int(px)
                if 0<=a_<HH and 0<=c_<W:im[a_,c_]=s.light(c0*(1.18 if o==0 else .72),np.array(.66-.25*k/l))
            if k==int(l*.55) and w>1.5:ends.append((px,py,b))
        
    for i in range(15):root(2*math.pi*(i+q.rand())/15,R_*(.22+q.rand()**3*.75),1.6+q.rand()*2.4,False)
    u,v=(xx-cx)/(R_*sx),(yy-cy)/R_;d=np.hypot(u,v)+LF[sl]*.42+LF2[sl]*.5;m=d<.93;L=np.clip(.44-u*.20-v*.24+LF[sl]*.6+LF2[sl]*.35,.02,1);L=np.floor(L*7)/7;cc=np.array([82,64,46])*(1-L[...,None])+np.array([150,118,80])*L[...,None];st=(LF2[sl]>.11)&(LF[sl]>-.08);cc[st]=np.array([128,124,110]);im[sl][m]=s.light(cc,.12+L*.75)[m]
    ed=m&~nd.binary_erosion(m);im[sl][ed]*=.62
    for i in range(9):root(2*math.pi*(i+q.rand())/9,R_*(.30+q.rand()*.45),1.4+q.rand()*2.2,True)
it=[(y+3,lambda Y,a=a_:plate(a[0],Y,a[2],a[3],a[4])) for a_ in PLATES for y in(a_[1],)]
for x,y,r,h in((20,640,10,30),(207,846,9,40),(12,1240,9,24)):it.append((y,lambda Y,a=(x,r,h):snag(a[0],Y,a[1],a[2],a[0])))
for i,(x,y,r,h,c) in enumerate(TREES):it.append((y,lambda Y,a=(x,r,h,c,i):tree(a[0],Y,a[1],a[2],a[3],900+a[4])))
g=np.random.RandomState(33);ez=lambda x,y:e[int((y+M)/GY),int(x+OX)]
for i in range(240):
    x,y=g.rand()*W-OX,g.rand()*H;x=int(np.clip(x,-206,430))
    if ez(x,y)<4 or hole[int((y+M)/GY),x+OX] or isw[int((y+M)/GY),x+OX]:continue
    it.append((y,lambda Y,x=x,i=i:fern(x+OX,Y-ez(x,(Y-M)%H)*0-6,7+i%4,9+i%6,i)))
for y,f in sorted([(y+M+k*H,f) for y,f in it for k in(-1,0,1) if -20<y+M+k*H<HH+130],key=lambda q:q[0]):f(int(y))
out=np.dstack([np.clip(im,0,255),np.full((HH,W),255.)])[M:M+H];out=np.round(out);Image.fromarray(out.astype('uint8')).save(OUT+'strip.png')
open(OUT+'layout.txt','w').write(f'strip {W} {H} {START}\nlight 255 240 190 0.20\nfog 176 196 160 0.12\nnodepth\n')
a=(out[...,:3]@L3)/255;print('つなぎ目',round(float(np.abs(out[-1,:,:3]-out[0,:,:3]).mean()),1),'隣の行',round(float(np.abs(np.diff(out[:80,:,:3],axis=0)).mean()),1),'道の明るさ',a[:,280:360].mean().round(2),'森',a[:,150:215].mean().round(2))
I=Image.fromarray(np.vstack([out,out])[...,:3].astype('uint8'));c=Image.new('RGB',(1420,970));c.paste(I.crop((0,0,W,H)).resize((400,960)),(0,0))
for i,y in enumerate((700,250)):c.paste(I.crop((OX,y,OX+224,y+430)).resize((500,960),0),(408+i*506,0))
c.save(R+'ArtSource/work/c1_2/view.png')
if len(sys.argv)<2:
    SC=R+'Assets/Resources/Scenery/'
    for p,q in((OUT[:-1]+'.meta','C1_Stage01.meta'),(OUT+'strip.png.meta','C1_Stage01/strip.png.meta'),(OUT+'layout.txt.meta','C1_Stage01/layout.txt.meta')):
        if not os.path.exists(p):open(p,'w').write(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n'+open(SC+q).read().split('\n',2)[2])
