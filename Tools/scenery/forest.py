# 森の面の共通の描き方（1 章 2・3 面〜）。大きい物＝開発者が生成した絵（ArtSource/raw/forest/）、地面・草の株・小石・落ち葉・影・木漏れ日＝コード
#   A(名前, 倍率)＝切り出した絵 ／ paint(...)＝高さの地図から 1 枚の背景を書き出す。面ごとの形（道・地割れ・置き場所）は c1_2_strip.py・c1_3_strip.py
import math,uuid,os,numpy as np
from PIL import Image
from scipy import ndimage as nd
import c0_seal as s
from c0_strip import N,X,J,SY,W,H,M,OX,J0,JH,D,GY,HZ,L3
from land import ss
from c_ground import R
F=R+'ArtSource/raw/forest/';U=X-OX;T=2*math.pi/H
SHEET={'forest_trees':(3,2,'round tall lean old twin low'),'forest_under':(3,3,'bushL bushW bushS tunnel fern fernS grass grassS branch'),'forest_wood_rock':(3,3,'log snag stump roots strata strataS boulder stones slabs'),'forest_fallen_giant':(1,1,'giant'),'forest_den_tree':(1,1,'den')}
SIZE=dict(round=.25,tall=.25,lean=.25,old=.27,twin=.25,low=.25,bushL=.185,bushW=.18,bushS=.17,tunnel=.21,fern=.125,fernS=.12,grass=.115,grassS=.115,branch=.125,log=.24,snag=.21,stump=.19,roots=.17,strata=.24,strataS=.21,boulder=.15,stones=.13,slabs=.16,giant=.128,den=.150)
_R={};_A={}
def _load():
    for f,(c,r,ns) in SHEET.items():
        a=np.array(Image.open(F+f+'.png').convert('RGB')).astype(float);h,w=a.shape[0]//r,a.shape[1]//c
        k=((a[...,0]-a[...,1]>60)&(a[...,2]-a[...,1]>60));al=~nd.binary_dilation(k,iterations=1)          # 地のマゼンタと、その 1 ドット内側のにじみを消す
        g=a[...,1];a[...,2]=np.minimum(a[...,2],g*1.0+2);a[...,0]=np.minimum(a[...,0],g*1.36+8)            # 桃色のにじみを、木や石の色へ戻す
        l,n=nd.label(al);z=np.bincount(l.ravel());al&=z[l]>60
        for i,nm in enumerate(ns.split()):
            y,x=i//c*h,i%c*w;q=np.dstack([a,al*255.])[y:y+h,x:x+w];ys,xs=np.where(q[...,3]>0);_R[nm]=q[ys.min():ys.max()+1,xs.min():xs.max()+1]
def A(n,k=1.,sat=.80,lit=.92):                                        # 決まった大きさのドット絵にする
    k=round(k*20)/20;key=(n,k)
    if not _R:_load()
    if key not in _A:
        q=_R[n];w,h=max(1,round(q.shape[1]*SIZE[n]*k)),max(1,round(q.shape[0]*SIZE[n]*k));al=q[...,3:]/255
        p=np.dstack([np.array(Image.fromarray((q[...,i]*al[...,0]).astype('float32')).resize((w,h),Image.BOX)) for i in range(3)]);t=np.array(Image.fromarray(al[...,0].astype('float32')).resize((w,h),Image.BOX));p=p/np.maximum(t,.02)[...,None]
        b=nd.gaussian_filter(p,(1,1,0));p=np.clip(p+(p-b)*.55,0,255);l=(p@L3)[...,None];p=(l+(p-l)*sat)*lit;m=t>.48;ed=m&~nd.binary_erosion(m,border_value=0);p[ed]*=.55;_A[key]=np.dstack([p,m*255.])
    return _A[key]
DIRT=np.array([(86,71,53),(102,85,63),(117,98,72),(131,110,80),(145,122,89)],float)   # 真ん中は静かに：段の差を小さく
GRASS=np.array([(49,58,36),(62,73,41),(76,88,47),(91,103,54),(112,123,66)],float)
def put(im,a,x,Y,k=1.,sink=0):                                       # x＝真ん中・Y＝足元
    h,w=a.shape[:2];x0,y0=int(round(x-w/2)),int(round(Y-h+sink));p,q,c,d=max(0,y0),min(im.shape[0],y0+h),max(0,x0),min(W,x0+w)
    if q<=p or d<=c:return
    t=a[p-y0:q-y0,c-x0:d-x0];m=t[...,3]>0;im[p:q,c:d][m]=np.minimum(t[...,:3][m]*np.asarray(k),255)
def shade(im,x,Y,rx,ry,k,n):                                         # 地面の影：2 段。ふちは葉の影のように欠ける
    a,b,c,d=max(0,int(Y-ry)),min(im.shape[0],int(Y+ry)+1),max(0,int(x-rx)),min(W,int(x+rx)+1)
    if b<=a or d<=c:return
    Yy,Xx=np.mgrid[a:b,c:d];e=np.hypot((Xx-x)/rx,(Yy-Y)/ry)+(n[a:b,c:d]-.5)*.5;im[a:b,c:d]*=np.where(e<.62,k,np.where(e<.9,(1+k)/2,1.))[...,None]
def tuft(im,x,y,h,c,q,n=5):                                          # 草の株：根元が暗く、先が明るい葉が扇に開く
    for i in range(n):
        a=(i-(n-1)/2)/max(1,(n-1)/2);l=h*(1-.35*abs(a))*(.8+.4*q.rand())
        for t in range(int(l)):
            f=t/l;yy,xx=int(y-t*(1-.30*f*abs(a))),int(round(x+a*(1.+h*.62*f**1.5)))
            if 0<=yy<im.shape[0] and 0<=xx<W:im[yy,xx]=GRASS[min(4,max(0,c-1+int(f*2.6)))]
def pebble(im,x,y,r,c,q):
    for yy in range(int(y-r*.7),int(y+r*.7)+2):
        for xx in range(int(x-r),int(x+r)+1):
            if not(0<=yy<im.shape[0] and 0<=xx<W):continue
            d=((xx-x)/r)**2+((yy-y)/(r*.68))**2
            if d<=1:im[yy,xx]=np.array(((84,78,70),(112,105,94),(142,134,119),(164,155,138)))[int(np.clip(1.6-(xx-x)/r-(yy-y)/r*1.2+c,0,3))]
            elif d<1.9 and yy>y:im[yy,xx]*=.62
def paint(OUT,z,hole,gap,gm,tr,items,seed,fog,warm=(1.05,1.01,.93),wet=None,leaves=1.,START=368,view=None,marks=None):
    # items＝(絵の名前, x, 足元の y, 倍率)。y の順に重ねる。tr＝道（0〜1）。gm＝草の濃さ（0〜1）
    f1=N(41,2.6,3.,2)-.5;f2=N(13,9,11,3,6.)-.5;big=N(29,46,56,3)-.5
    zs=np.where(hole,z,nd.gaussian_filter(z,1.6));gy,gx=np.gradient(zs);nz=1/np.sqrt(gx**2+gy**2+1);dif=np.clip((gx*.56-gy*.40+.72)*nz,0,1.12)
    can=np.zeros((D,W));CR=dict(round=(46,30),tall=(33,24),lean=(42,28),old=(52,32),twin=(44,26),low=(48,26),bushL=(33,14),bushW=(32,10),bushS=(21,9),tunnel=(38,12),den=(72,44))
    for n,x,y,k in items:
        if n in CR:
            a,b=CR[n];a*=k;b*=k;sy=y-(0 if 'b' in n[:1] or n=='tunnel' else 12);dy=((SY-sy+H/2)%H)-H/2;c0,c1=int(max(0,x+OX-a*2)),int(min(W,x+OX+a*2.6))
            if c1>c0:can[:,c0:c1]=np.maximum(can[:,c0:c1],1.35-np.hypot((U[:,c0:c1]-x-a*.45)/(a*1.1),dy[:,c0:c1]/(b*1.15)))
    can=np.clip((can+f2*1.3)*2.4,0,1)
    rp=lambda a,b,c:np.sin(2*math.pi*(a*X/W-b*J/JH)+c);ray=np.clip((rp(4,10,.4)+.7*rp(6,15,2.)+.5*rp(10,25,1.)+(N(29,30,40,2,3.)-.5)*1.2)*.9+.35,0,1)*np.clip(1.3-np.abs(U-112)/150,.0,1)
    v=.55+(dif-.72)*.9+big*.60+f2*.05+ray*.24-can*.42-np.clip((np.abs(U-112)-120)/120,0,1)*.25
    if wet is not None:v=v-wet*.30
    gr=(gm+f2*.8+f1*.12)>.5;gr=nd.binary_opening(nd.binary_closing(gr,iterations=2),iterations=2)
    di=np.clip(np.floor((nd.gaussian_filter(v,(2.2,3.2))+f1*.02)*4.6),0,4).astype(int);gi=np.clip(np.floor((nd.gaussian_filter(v,(1.8,2.6))-.02+f1*.05)*4.4),0,4).astype(int);col=np.where(gr[...,None],GRASS[gi],DIRT[di])
    ed=~gr&(nd.shift(gr,(2,1),order=0)>0);col[ed]*=.80                                                    # 草のふちが土に落とす影
    st=((-z)+(N(5,30,40,2)-.5)*5+X*.06)%6.;gc=np.where(st<1.6,112,np.where(st<3.8,78,58))[...,None]*np.array([1.10,.94,.76]);dk=np.floor(np.clip(-z/20,0,1)*5)/5;col=np.where((gap>.05)[...,None],gc*(1-dk*.70)[...,None],col)
    lip=(gap<=.05)&(nd.shift(gap,(-3,0),order=0)>.05);col[lip]=np.minimum(col[lip]*1.16,255)
    
    if marks is not None:col=col*(1-marks*.20)[...,None]                                                  # 足跡：掠れて残る
    col=col*np.array(warm);top=np.dstack([col,hole*1.,np.where(hole,0,gr*1.),v])
    im=np.zeros((H+M*2+140,W,6));xs=np.arange(W);sy=SY-z*HZ+M+60
    for j in range(D-1):
        a=np.round(sy[j]).astype(int);n=np.maximum(np.round(sy[j+1]).astype(int)-a,1)
        for q in range(int(n.max())):yy=a+q;ok=(q<n)&(yy>=0)&(yy<im.shape[0]);im[yy[ok],xs[ok]]=top[j][ok]
    im=im[60:60+H+M*2];HH=im.shape[0];ho=im[...,3]>.5;gg=im[...,4]>.5;lt=im[...,5];im=im[...,:3].copy();q=np.random.RandomState(seed);it=[]
    P2=np.mgrid[0:HH,0:W];nz2=N(13,5,4/GY,2,9.,P2[1]+.5,((P2[0]-M)%H)/H);cl=N(5,16,14/GY,3,3.,P2[1]+.5,((P2[0]-M)%H)/H);edge=gg&~nd.binary_erosion(gg,iterations=3)
    at=lambda a,x,y:a[int(y+M),int(x+OX)]
    n0=0
    for i in range(26000):                                           # 草の株：群れて生える。道のきわは低く縁取る
        x,y=q.randint(-206,430),q.randint(0,H)
        if not at(gg,x,y) or at(ho,x,y):continue
        e=at(edge,x,y);c=at(cl,x,y)
        if q.rand()>(.60 if e else max(0,(c-.40)*2.6)):continue
        mid=30<x<194;h=(3+q.rand()*2.5) if e or mid else 4+q.rand()*5;c_=int(np.clip(np.floor(at(lt,x,y)*4.4)+(q.rand()<.4),1,4));it.append((y,lambda Y,x=x,h=h,c_=c_,n=3 if h<5 else 5:tuft(im,x+OX,Y,h,c_,q,n)));n0+=1
    for i in range(900):                                             # 小石：道のきわに寄る
        x,y=q.randint(-206,430),q.randint(0,H)
        ne=at(edge,x,y)
        if at(ho,x,y) or(not ne and q.rand()<(.88 if at(gg,x,y) else .72)):continue
        r=1.+q.rand()**3*(4.6 if ne else 2.);it.append((y,lambda Y,x=x,r=r:pebble(im,x+OX,Y,r,at(lt,x,(Y-M)%H)-.5,q)))
    LF=[np.array(c,float) for c in((132,96,58),(112,80,50),(146,118,72),(92,72,48))]
    def fall(x,Y,k):
        c=LF[k%4]*(.72+.5*at(lt,x,(Y-M)%H));sh=((0,0),(1,0),(2,0),(1,-1)) if k%3 else ((0,0),(1,-1),(2,-1),(1,0),(3,-2))
        for a,b in sh:
            if 0<=Y+b<HH and 0<=x+OX+a<W:im[Y+b,x+OX+a]=c*(1.15 if b<0 else 1.)
            if 0<=Y+b+1<HH and 0<=x+OX+a<W and(a,b+1) not in sh:im[Y+b+1,x+OX+a]*=.80
    for i in range(int(2600*leaves)):
        x,y=q.randint(-206,426),q.randint(0,H)
        if at(ho,x,y) or q.rand()>(.75 if not 40<x<184 else .22)*max(.1,(1-at(cl,x,y))*1.5):continue
        it.append((y-2,lambda Y,x=x,i=i:fall(x,int(Y),i)))
    BIG=('giant','den')
    for i,(n,x,y,k) in enumerate(items):
        def f(Y,n=n,x=x,k=k,i=i):
            a=A(n,k);h,w=a.shape[:2];r=np.random.RandomState(i*7+3);dim=1-.34*min(1,max(0,abs(x-112)-120)/90);t=np.array([1.05,1.02,.96])*dim*(.95+.10*r.rand());cx=x+OX
            tree=n in('round','tall','lean','old','twin','low','den');base=w*(.34 if tree else .50)
            shade(im,cx+(4 if tree else 3),Y-(6 if tree else 3),base*1.25,max(4,base*(.50 if tree else .34)),.55,nz2)
            if n=='giant':shade(im,cx+10,Y-h*.20,w*.46,h*.20,.55,nz2)
            put(im,a,cx,Y,t,2 if tree else 1)
            if n in('fern','fernS','grass','grassS','branch'):return
            for m in range(int(base*(.55 if n!='giant' else .30))):                                         # すそを隠す草：物と地面をつなぐ
                u=r.rand()*2-1;px=cx+u*base*1.05;py=Y-(6 if tree else 2)+math.sqrt(1-u*u)*base*(.42 if tree else .10)+r.rand()*2
                if n=='den' and abs(px-cx-2)<17:continue
                tuft(im,px,py,3+r.rand()*4,int(np.clip(1+r.rand()*2+(dim-.8)*3,1,3)),r,3+2*(r.rand()<.4))
        it.append((y,f))
    for y,f in sorted([(y+M+k*H,f) for y,f in it for k in(-1,0,1) if -20<y+M+k*H<HH+210],key=lambda p:p[0]):f(int(y))
    out=np.round(np.dstack([np.clip(im,0,255),np.full((HH,W),255.)])[M:M+H]);os.makedirs(OUT,exist_ok=True);Image.fromarray(out.astype('uint8')).save(OUT+'strip.png')
    open(OUT+'layout.txt','w').write(f'strip {W} {H} {START}\nlight 255 240 190 0.20\nfog {fog}\nnodepth\n')
    if 'Assets/Resources' in OUT:
        SC=R+'Assets/Resources/Scenery/'
        for p,q_ in((OUT[:-1]+'.meta','C1_Stage01.meta'),(OUT+'strip.png.meta','C1_Stage01/strip.png.meta'),(OUT+'layout.txt.meta','C1_Stage01/layout.txt.meta')):
            if not os.path.exists(p):open(p,'w').write(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n'+open(SC+q_).read().split('\n',2)[2])
    a=(out[...,:3]@L3)/255;print('つなぎ目',round(float(np.abs(out[-1,:,:3]-out[0,:,:3]).mean()),1),'隣の行',round(float(np.abs(np.diff(out[:80,:,:3],axis=0)).mean()),1),'道の明るさ',a[:,280:360].mean().round(2),'森',a[:,150:215].mean().round(2),'草の株',n0)
    I=Image.fromarray(np.vstack([out,out])[...,:3].astype('uint8'));c=Image.new('RGB',(1916,970));c.paste(I.crop((0,0,W,H)).resize((400,960)),(0,0))
    for i,y in enumerate(view or(100,560,1010)):c.paste(I.crop((OX,y,OX+224,y+430)).resize((500,960),0),(408+i*504,0))
    c.save(R+f'ArtSource/work/{"c1_2" if "02" in OUT or "c1_2" in OUT else "c1_3"}/view.png')
def cracks(z,L):                                                     # 地割れ：(中心の y, 傾き, 始まりの x, 終わりの x, 幅, 種)
    gap=np.zeros((D,W))
    for c,sl,x0,x1,w0,sd in L:
        ln=c+(U-112)*sl+(N(5,46,JH,4,sd,jn=np.zeros_like(J)+.3)-.5)*46;ln=nd.gaussian_filter1d(ln,2.2,axis=1);k=np.clip((U-x1)/(x0-x1),0,1);w=w0*np.minimum(1,k*2.2)**.7*(k>0)*(.75+.5*nd.gaussian_filter1d(N(13,18,JH,2,sd,jn=np.zeros_like(J)+.3),2.2,axis=1));v=((SY-ln+H/2)%H)-H/2
        g=np.clip((w-np.abs(v))/3.2,0,1);gap=np.maximum(gap,g);z=z+5*(k>0)*np.clip(k*3,0,1)*np.clip(-v/2,0,1)*np.clip(1+(v+10)/90,0,1)
    gap=nd.gaussian_filter(gap,(.8,2.6));gap=np.where(gap<.04,0,gap);hole=gap>.05;return z-gap*20,hole,gap
def woods(seed,keep,inner,step=(58,40),far=84):                      # 左右の木。keep(y, 側)＝木を置かない所。inner＝道ぎわの木の x（左, 右）
    g=np.random.RandomState(seed);I=[];K='round old low tall round lean low twin'.split();i=0
    for sd in(-1,1):
        y=20.
        while y<H-20:
            x=inner[0]-g.rand()*24 if sd<0 else inner[1]+g.rand()*24
            if not keep(y,sd):I.append((K[i%8],x,y,.95+g.rand()*.2))
            y+=step[0]+g.rand()*step[1];i+=1
    for j in range(far):
        x=g.rand()*W-OX;y=g.rand()*H
        if not -52<x<276:I.append((K[j%8],x,y,.95+g.rand()*.25))
    return I
