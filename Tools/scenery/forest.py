# 森の面の共通の描き方（1 章 2・3 面〜）。大きい物＝開発者が生成した絵（ArtSource/raw/forest/）、地面・草の株・小石・落ち葉・影・木漏れ日＝コード
#   A(名前, 倍率)＝切り出した絵 ／ paint(...)＝高さの地図から 1 枚の背景を書き出す。面ごとの形（道・地割れ・置き場所）は c1_2_strip.py・c1_3_strip.py
import math,uuid,os,numpy as np
SMALL=os.environ.get('LEAF','small')=='small'                      # 葉を小さく組み直す（LEAF=big で元の絵のまま。見比べる時だけ）
from PIL import Image
from scipy import ndimage as nd
import c0_seal as s,land
from c0_strip import N,X,J,SY,W,H,M,OX,J0,JH,D,GY,HZ,L3,tl_
from land import ss
from c_ground import R
F=R+'ArtSource/raw/forest/';U=X-OX;T=2*math.pi/H
s.MOON=np.array([1.17,1.09,.90]);s.AMB=np.array([.36,.43,.46])      # 午前の森：日は暖かく、木陰は青緑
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
def _fit(n,k):                                                       # 切り出した絵を、決まった大きさのドットにする（色はそのまま）
    q=_R[n];w,h=max(1,round(q.shape[1]*SIZE[n]*k)),max(1,round(q.shape[0]*SIZE[n]*k));al=q[...,3]/255
    p=np.dstack([np.array(Image.fromarray((q[...,i]*al).astype('float32')).resize((w,h),Image.BOX)) for i in range(3)]);t=np.array(Image.fromarray(al.astype('float32')).resize((w,h),Image.BOX));p=p/np.maximum(t,.02)[...,None]
    b=nd.gaussian_filter(p,(1,1,0));return np.clip(p+(p-b)*.45,0,255),t>.48
CROWN=dict(round=.66,tall=.46,lean=.62,old=.64,twin=.56,low=.88,den=.60,bushL=1.,bushW=1.,bushS=1.,tunnel=.62)      # 絵の上から何割までが葉か
def _crown(n,p,m,k):                                                 # 葉を小さく組み直す：元の葉のかたまりの形の中に、同じ絵の茂みを小さくして重ねる（草と縮尺をそろえる）
    h,w=m.shape;g=(p[...,1]>p[...,0]*.90)&(p[...,2]<p[...,1]*.86)&m&(np.arange(h)[:,None]<h*CROWN[n]);g=nd.binary_closing(np.pad(nd.binary_opening(g),12),iterations=6)[12:-12,12:-12]&m;l,c=nd.label(g)
    if c==0:return p,m
    g=np.isin(l,[i+1 for i,v in enumerate(np.bincount(l.ravel())[1:]) if v>60]);r=np.random.RandomState(len(n)*7+w);P=10;p=np.pad(p,((P,P),(P,P),(0,0)));m=np.pad(m,P);g=np.pad(g,P)
    p[g]=np.array([30,38,25]);m[g&~nd.binary_erosion(g,iterations=4)]=False;ys,xs=np.where(nd.binary_erosion(g,iterations=5));y0,y1,x0,x1=ys.min(),ys.max(),xs.min(),xs.max();R2=max(12.,min(20.,(x1-x0)*.20))
    def pick(gap,N_):
        o=[]
        for i in range(N_):
            j=r.randint(len(ys));q=(xs[j],ys[j])
            if all(((q[0]-a)/1.25)**2+(q[1]-b)**2>gap*gap for a,b in o):o.append(q)
        return o
    big=n not in('bushL','bushW','bushS','tunnel');W0=(30 if big else 22);C=pick(W0*.36,3000);cy=(y0+y1)/2;cx=(x0+x1)/2
    for x,y in sorted(C,key=lambda c:c[1]+3*r.rand()):                # 茂みの絵を丸ごと縮めて「葉のかたまり」にし、上（奥）から下（手前）へ重ねる
        f=W0*(.85+.4*r.rand())/(_R['bushL'].shape[1]*SIZE['bushL']);q,o=_fit('bushL',f);v=(y-cy)/max(1,(y1-y0)/2);u=(x-cx)/max(1,(x1-x0)/2);b_=1.06-.20*v-.14*u-.12*(u*u+v*v)+(r.rand()-.5)*.22
        if r.rand()<.5:q,o=q[:,::-1],o[:,::-1]
        a,b=o.shape;yy,xx=int(y-a*.5),int(x-b/2);c0,c1,d0,d1=max(0,yy),min(p.shape[0],yy+a),max(0,xx),min(p.shape[1],xx+b);oo=o[c0-yy:c1-yy,d0-xx:d1-xx];rim=np.zeros_like(m);rim[c0:c1,d0:d1]=oo;rim=nd.shift(rim*1.,(1,1),order=0)>0;p[rim]*=.72;p[c0:c1,d0:d1][oo]=(q*np.clip(b_,.6,1.25))[c0-yy:c1-yy,d0-xx:d1-xx][oo];m[c0:c1,d0:d1]|=oo
    return p,m
def A(n,k=1.):                                                        # 仕上げ：地面の草と同じくすみ・明暗にそろえ、黒い縁を物の色の暗い線に替える
    k=round(k*20)/20;key=(n,k)
    if not _R:_load()
    if key not in _A:
        p,m=_fit(n,k)
        if SMALL and n in CROWN:p,m=_crown(n,p,m,k)
        l=(p@L3)[...,None];sat=np.where((p[...,1]>p[...,0])[...,None],.62,.72);p=l+(p-l)*sat;p=p*np.array([.98,1.,.92]);l=(p@L3)[...,None];p=p*(np.where(l<78,78-(78-l)*.80,78+(l-78)*.70)/np.maximum(l,1))*.88
        w=m*1.;inn=nd.binary_erosion(m,iterations=1,border_value=0);i3=nd.gaussian_filter(inn*1.,1.6)[...,None];soft=nd.gaussian_filter(p*inn[...,None],(1.6,1.6,0))/np.maximum(i3,.03);ed=m&~inn;p[ed]=np.where(i3[ed]>.03,soft[ed]*.70,p[ed]);j=np.where(m.any(1))[0][-1]+1;_A[key]=np.dstack([p,m*255.])[:j]
    return _A[key]
DIRT=np.array([(86,71,53),(102,85,63),(117,98,72),(131,110,80),(145,122,89)],float)   # 真ん中は静かに：段の差を小さく
GRASS=np.array([(44,54,32),(60,72,39),(78,90,46),(100,108,56),(126,126,68)],float)
def put(im,a,x,Y,k=1.,sink=0,sun=None):                                       # x＝真ん中・Y＝足元
    h,w=a.shape[:2];x0,y0=int(round(x-w/2)),int(round(Y-h+sink));p,q,c,d=max(0,y0),min(im.shape[0],y0+h),max(0,x0),min(W,x0+w)
    if q<=p or d<=c:return
    t=a[p-y0:q-y0,c-x0:d-x0];m=t[...,3]>0;g=np.ones((q-p,d-c,3)) if sun is None else sun[p:q,c:d];im[p:q,c:d][m]=np.minimum(t[...,:3][m]*np.asarray(k)*g[m],255)
def shade(im,x,Y,rx,ry,k,n):                                         # 地面の影：2 段。ふちは葉の影のように欠ける
    a,b,c,d=max(0,int(Y-ry)),min(im.shape[0],int(Y+ry)+1),max(0,int(x-rx)),min(W,int(x+rx)+1)
    if b<=a or d<=c:return
    Yy,Xx=np.mgrid[a:b,c:d];e=np.hypot((Xx-x)/rx,(Yy-Y)/ry)+(n[a:b,c:d]-.5)*.5;im[a:b,c:d]*=(1-(1-k)*np.round(np.clip(1.25-e*1.15,0,1)*5)/5)[...,None]*np.array([1.,1.02,1.03])**(e<.9)[...,None]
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
rp=lambda x,j,a,b,c:np.sin(2*math.pi*(a*x/W-b*j/JH)+c)
def beams(x,j,n):return np.clip((rp(x,j,4,10,.4)+.7*rp(x,j,6,15,2.)+.5*rp(x,j,10,25,1.)+(n-.5)*1.2)*.9+.35,0,1)          # 斜めに差す日の帯（0〜1）。地面にも絵にも同じ物を当てる
def paint(OUT,z,hole,gap,e,tr,items,seed,fog,lawn=False,wet=None,marks=None,START=368,view=None):
    # items＝(絵の名前, x, 足元の y, 倍率)。y の順に重ねる。e＝0 より上が森の中。tr＝道（0〜1）。lawn＝道の外も低い草にする
    # ★ 地面・草・日差しは、細かく混ざる柔らかい描き方（2026-12-26 開発者「草や日差しの雰囲気は前の方がいい」。平らな色の面にしない）
    z=z+(N(41,14,16,2)-.5)*1.6;sh=np.zeros((D,W))
    for k in range(2,80,2):q=nd.shift(z,(s.ly*k,s.lx*k),order=0,mode='nearest');sh=np.maximum(sh,(q>z+s.lz*k+.5)*1.)
    sh=nd.gaussian_filter(sh,.8);zs=np.where(hole,z,nd.gaussian_filter(z,1.4));gy,gx=np.gradient(zs);nz=1/np.sqrt(gx**2+gy**2+1);dif=np.clip((gx*.56-gy*.40+.72)*nz,0,1.12);occ=np.clip((nd.gaussian_filter(z,(7,5))-z)*.045,0,.32)
    l=np.tile(tl_@L3,(10,3))[:JH];l=np.vstack([l[-J0:],l,l[:J0]])[:D,:W];l=l-l.mean();big=N(29,60,76,3)-.5;f1=N(41,3,3.6,2)-.5
    v=148+big*26+f1*24+l*.18;col=v[...,None]*np.array([1.05,.93,.77])
    gm=np.clip((e+22)/40+(N(13,30,36,4,1.5)-.5)*3.0-.28,0,1)
    if lawn:gm=np.maximum(gm,np.clip(.62+(N(13,22,26,3,8.)-.5)*1.1,.30,.80)*(e<8))*(1-tr*.96)
    gm=np.where(hole,0,gm);mo=np.clip((N(5,34,40,4,4.)-.50)*6+(N(41,4,5,2,6.)-.5)*2.4,0,1)*(1-gm)*.62*(1-tr*.8*lawn);mc=np.stack([84+f1*30,92+f1*34,54+f1*16],-1)
    if wet is not None:col=col*(1-.30*wet)[...,None]
    if marks is not None:col=col*(1-.30*marks)[...,None]                                                  # 足跡：掠れて残る
    col=col*(1-mo[...,None])+mc*mo[...,None]                                                               # 苔と落ち葉の混ざる土
    md=((1-ss((e+14)/22)) if lawn else 0*e)[...,None];gc=np.stack([72+f1*24,84+f1*30,44+f1*14],-1)*(1-md)+np.stack([108+f1*32+big*26,126+f1*38+big*28,62+f1*20+big*10],-1)*md;col=col*(1-gm[...,None]*.9)+gc*gm[...,None]*.9
    lf=(N(41,2.7,3.4,1,9)>.80)&(N(13,24,30,2,5.)+np.clip((e+30)/90,-.16,.2)>.52)&~hole;pal=np.array([[138,108,66],[122,90,56],[148,122,78],[104,80,52]]);pi=(N(29,3,3.4,1,3.)*7.99).astype(int)%4;col[lf]=pal[pi][lf];ld=nd.shift(lf,(1,1),order=0)&~lf;col[ld]*=.80
    st=((-z)+(N(5,30,40,2)-.5)*5+X*.06)%6.;gcol=np.where(st<1.6,116,np.where(st<3.8,82,62))[...,None]*np.array([1.10,.94,.76]);dk=np.clip(-z/20,0,1)[...,None];col=np.where((gap>.05)[...,None],gcol*(1-dk*.62),col)
    can=np.zeros((D,W));CR=dict(round=(46,30),tall=(33,24),lean=(42,28),old=(52,32),twin=(44,26),low=(48,26),bushL=(33,14),bushW=(32,10),bushS=(21,9),tunnel=(38,12),den=(72,44))
    for n,x,y,k in items:
        if n in CR:
            a,b=CR[n];a*=k;b*=k;sy=y-(0 if n[0]=='b' or n=='tunnel' else 12);dy=((SY-sy+H/2)%H)-H/2;c0,c1=int(max(0,x+OX-a*2)),int(min(W,x+OX+a*2.6))
            if c1>c0:can[:,c0:c1]=np.maximum(can[:,c0:c1],1.25-np.hypot((U[:,c0:c1]-x-a*.45)/(a*1.1),dy[:,c0:c1]/(b*1.15)))
    can=np.clip((can+(N(41,13,15,3)-.5)*1.5)*2.2,0,1);can=np.round(can*3)/3;ray=beams(X,J,N(29,30,40,2,3.))
    lit=(.20+.76*dif)*(1-sh*.62)-occ;lit=lit*(1-can*.46)*(.76+.46*ray);lit=np.clip(lit*(1-np.clip((np.abs(U-112)-130)/140,0,1)*.40),0,1)
    top=np.dstack([s.light(np.clip(col,0,255),lit),hole*1.,np.maximum(gm,mo*.55*~hole),lit]);top[...,:3]=land.flat(top[...,:3],10.,3,hole)
    im=np.zeros((H+M*2+140,W,6));xs=np.arange(W);sy=SY-z*HZ+M+60
    for j in range(D-1):
        a=np.round(sy[j]).astype(int);n=np.maximum(np.round(sy[j+1]).astype(int)-a,1)
        for q in range(int(n.max())):yy=a+q;ok=(q<n)&(yy>=0)&(yy<im.shape[0]);im[yy[ok],xs[ok]]=top[j][ok]
    im=im[60:60+H+M*2];HH=im.shape[0];ho=im[...,3]>.5;gm_=im[...,4];gg=gm_>.5;lt=im[...,5];im=im[...,:3].copy()
    land.blades(im,gm_,lt,ho,[(1,150000,lambda g,c:(g>.15)*g*(.25+.75*c)*.85,2,4),(2,70000,lambda g,c:(g>(.82 if lawn else .5))*(.25*lawn+c*c)*.8,5,8)],(66,82,42),(128,126,66))
    YY,XX=np.mgrid[0:HH,0:W];jj=((YY-M)%H)/GY;bm=nd.gaussian_filter(beams(XX,jj,.5),3)[...,None];SUN=(np.array([.86,.90,.89])*(1-bm)+np.array([1.15,1.10,.94])*bm);DAP=np.clip((N(13,13,15,3,4.,XX+.5,jj*GY/H)-.45)*6,0,1)[...,None]          # 絵に当てる日：帯の中は暖かく明るい、外は青い木陰
    q=np.random.RandomState(seed);it=[]
    P2=np.mgrid[0:HH,0:W];nz2=N(13,5,4/GY,2,9.,P2[1]+.5,((P2[0]-M)%H)/H);cl=N(5,16,14/GY,3,3.,P2[1]+.5,((P2[0]-M)%H)/H);edge=gg&~nd.binary_erosion(gg,iterations=3)
    at=lambda a,x,y:a[int(y+M),int(x+OX)]
    for i in range(420):                                             # 小石：道のきわに寄る
        x,y=q.randint(-206,430),q.randint(0,H)
        ne=at(edge,x,y)
        if at(ho,x,y) or(not ne and q.rand()<(.88 if at(gg,x,y) else .72)):continue
        r=1.+q.rand()**3*(4.6 if ne else 2.);it.append((y,lambda Y,x=x,r=r:pebble(im,x+OX,Y,r,at(lt,x,(Y-M)%H)-.5,q)))
    BIG=('giant','den')
    for i,(n,x,y,k) in enumerate(items):
        def f(Y,n=n,x=x,k=k,i=i):
            a=A(n,k);h,w=a.shape[:2];r=np.random.RandomState(i*7+3);dim=1-.34*min(1,max(0,abs(x-112)-120)/90);t=dim*(.95+.10*r.rand());cx=x+OX
            tree=n in('round','tall','lean','old','twin','low','den');base=w*(.34 if tree else .50)
            if tree:shade(im,cx+w*.24,Y+h*.02,w*.62,max(8,w*.27),.60,nz2)                        # 葉の影が、右下の地面に落ちる
            shade(im,cx+(4 if tree else 3),Y-(6 if tree else 3),base*1.25,max(4,base*(.50 if tree else .34)),.55,nz2)
            if n=='giant':shade(im,cx+10,Y-h*.20,w*.46,h*.20,.55,nz2)
            put(im,a,cx,Y,t,2 if tree else 1,SUN*(.92+.14*DAP))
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
    a=(out[...,:3]@L3)/255;print('つなぎ目',round(float(np.abs(out[-1,:,:3]-out[0,:,:3]).mean()),1),'隣の行',round(float(np.abs(np.diff(out[:80,:,:3],axis=0)).mean()),1),'道の明るさ',a[:,280:360].mean().round(2),'森',a[:,150:215].mean().round(2))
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
