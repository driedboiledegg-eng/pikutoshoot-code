# 0 章 1 面「封印跡」の背景をゲーム用に書き出す：幅 20×長さ 48 ユニット（640×1536）を 2 枚。上下は、どちらの順でもつながる
#   first.png＝始まりの 1 枚（封印の紋様・石柱・断層） strip.png＝その先でくり返す 1 枚（海の底だけ）
#   形と色の決まりは見本 c0_seal.py と同じ。透明度＝水（潮だまり 0.3・水でない所 1）
#   出力 → Assets/Resources/Scenery/Stage0/ 。使い方：python3 cut_c0.py && python3 c0_strip.py
import os,math,uuid,glob,numpy as np
from PIL import Image
from scipy import ndimage as nd
import c0_seal as s
from c_ground import R,paste
GY,HZ=s.GY,s.HZ;W,H=640,1536;M=150;OX,OY=208,880;PX,PY=s.PX+OX,s.PY+OY;START=H-PY
OUT=R+'Assets/Resources/Scenery/Stage0/';os.makedirs(OUT,exist_ok=True)
JH=round(H/GY);J0=round(M/GY);D=JH+J0*2;X,J=np.meshgrid(np.arange(W)+.5,np.arange(D)+.5);SY=J*GY-M;Jn=(J-J0)/JH   # Jn＝0〜1 で 1 周
GR={i:np.random.RandomState(i).rand(256,256) for i in(5,13,29,41)}
def N(i,sx,sj,o=1,ox=0.,x=None,jn=None):   # 上下がつながるノイズ（sj＝奥行きの座標での大きさ）
    x=X if x is None else x;jn=Jn if jn is None else jn;t=0;a=.5;n=0;P=max(1,round(JH/sj))
    for k in range(o):
        u=x/sx*2**k+ox+k*17;q=P*2**k;v=jn*q;I=np.floor(u).astype(int);K=np.floor(v).astype(int);fu=u-I;fv=v-K;fu=fu*fu*(3-2*fu);fv=fv*fv*(3-2*fv);g=lambda a_,b_:GR[i][(b_%q)%256,a_%256]
        t=t+a*((g(I,K)*(1-fu)+g(I+1,K)*fu)*(1-fv)+(g(I,K+1)*(1-fu)+g(I+1,K+1)*fu)*fv);n+=a;a/=2
    return t/n
def gs(c,w,a):d=np.abs((SY-c)%H);d=np.minimum(d,H-d);return a*np.exp(-(d/w)**2)
L3=np.array([.3,.59,.11])
tl_=np.array(Image.open(R+'ArtSource/raw/seal/salt_ground.png').convert('RGB').resize((256,round(256/GY/1.25)//2*0+384),Image.BOX)).astype(float)   # 石畳の地。半分ずらした物を混ぜて、くり返しの線を消す
h,w=tl_.shape[:2];tx,ty=np.meshgrid(np.arange(w),np.arange(h));e_=np.minimum(np.minimum(tx,w-1-tx)/24,np.minimum(ty,h-1-ty)/24)+(np.random.RandomState(2).rand(h//4+1,w//4+1).repeat(4,0).repeat(4,1)[:h,:w]-.5)*.9
tl_=np.where((e_>.55)[...,None],tl_,np.roll(tl_,(h//2,w//2),(0,1)));tl_=np.array(Image.fromarray(tl_.astype('uint8')).resize((256,JH//10),Image.BOX)).astype(float)
def build(seal):
    rs=np.random.RandomState(8);o_=lambda y:y+OY
    # 高さ
    wob=(N(5,22,26,4)-.5)*34
    wl=16+gs(o_(60),55,34)+gs(o_(405),42,26)+gs(o_(-30),40,30)+gs(70,60,30)+gs(250,44,10)+gs(420,50,38)+gs(600,40,22)+gs(1440,46,30)+wob
    wr=15+gs(o_(150),48,30)+gs(o_(20),36,20)+gs(o_(470),40,38)+gs(170,50,36)+gs(330,40,16)+gs(520,54,40)+gs(690,46,24)+gs(1500,40,20)+wob*.9
    e=np.maximum(OX+wl-X,X-(OX+224-wr));z=np.zeros((D,W));far_=(N(41,60,80,3)-.5)*40
    for t,q in((0,11),(15,13),(31,15)):z+=q*np.clip((e-t)/1.6,0,1)
    for t,q in((74,12),(118,14)):z+=q*np.clip((e+far_-t)/1.8,0,1)
    z=nd.gaussian_filter(z,(1.2,1.));rough=N(13,13,16,2)-.5;z+=np.where(e>2,rough*2.2,0)
    cy=(PY+M)/GY;r=np.hypot(X-PX,J-cy) if seal else np.full((D,W),1e4);RX=s.RX;far=np.zeros((D,W),bool)
    fl=lambda x:s.fl(np.asarray(x,float)-OX)+OY   # 断層の線（見本と同じ）
    if seal:
        z=np.where((r<RX+7)&(e<2),np.clip((RX+7-r)/2,0,1)*2.2,z);f=fl(X[0])[None,:];far=(SY<f)&(SY>f-420);up=np.clip((SY-(f-380))/300,0,1)*(SY<f);z=z+up*np.where(e<2,s.UP,s.UP*.7)
    pool=lambda x,y,a,b:1-((X-x)/a)**2-((SY-y)/b)**2+(N(29,9,12,3)-.5)*.9
    PL=[(170+OX,o_(98),30,15),(48+OX,o_(176),24,11),(56+OX,o_(452),34,15),(196+OX,o_(392),20,10),(300,250,34,15),(382,440,26,12),(286,640,30,14),(352,820,20,9)]
    if not seal:PL+=[(330,1130,36,17)]
    PO=np.maximum.reduce([pool(*p) for p in PL]);pw=(PO>.35)&(e<0)&(r>RX+12)
    zs=z.copy();pos=[(x+OX,y+(OY*1.)/GY+(M-40)/GY) for x,y in s.pos] if seal else []
    for (x,y),(_,h_,q,_t) in zip(pos,s.PIL):zs=np.where(np.hypot(X-x,J-y)<q,h_+z,zs)
    # 影
    sh=np.zeros((D,W))
    for k in range(2,130,2):q=nd.shift(zs,(s.ly*k,s.lx*k),order=0,mode='nearest');sh=np.maximum(sh,(q>zs+s.lz*k+.6)*1.)
    sh=nd.gaussian_filter(sh,1.)
    # 色
    l=np.tile(tl_@L3,(10,3))[:JH];l=np.vstack([l[-J0:],l,l[:J0]])[:D,:W]
    rip=np.sin((J*.6+(N(5,44,44,2)-.5)*52)*2*math.pi*round(JH*.6/15.7)/(JH*.6)+X*.056);sand=N(13,46,56,3)
    v=122+(l-l.mean())*.5;sv=130+np.sign(rip-.35)*5+rip*4+(N(41,5,6,2)-.5)*7
    k=np.clip((sand-.44)*7+(N(41,4,5,2)-.5)*1.6,0,1);k=np.where(e>0,0,k);v=v*(1-k)+sv*k+(N(29,60,80,3)-.5)*46
    v=np.where(e>1,108+np.clip(z,0,40)*.95+(l-l.mean())*.34+rough*30,v);gz=np.gradient(nd.gaussian_filter(z,.8));v+=np.clip((gz[1]-gz[0]*.4)*9,-26,30)*(e>-3)
    tl=np.zeros((D,W),bool);wv=(N(5,20,20,2)-.5)*3
    for t_ in(5,17,31):tl|=(np.abs(z-t_-wv)<1.1)&(np.hypot(gz[0],gz[1])>.45)&(e>-2)
    v=np.where(tl,np.maximum(v+34,150),v);v=np.where(e>60,v*(1-np.clip((e-60)/150,0,1)*.35),v)
    col=v[...,None]*(np.array([.98,.99,.98])*(1-k[...,None])+np.array([1.09,1.,.86])*k[...,None]);rock=e>0;col[rock]=v[rock][:,None]*np.array([.96,1.,.97])
    if seal:   # 紋様
        S0,A0=s.S0,s.A0;y0=int(cy-S0.shape[0]/2);x0=int(PX-S0.shape[1]/2);sl_=(slice(y0,y0+S0.shape[0]),slice(x0,x0+S0.shape[1]));fm=far[sl_]
        q=np.where(fm[...,None],np.roll(S0,s.SL,1),S0);aa=np.where(fm,np.roll(A0,s.SL,1),A0);ql=(q@L3)[...,None];t=np.clip(68+ql*.62+(q-ql)*.3,0,200);m=(aa>.55)&(e[sl_]<4);p=col[sl_];p[m]=t[m]
    ck=np.zeros((D,W),bool)
    def crack(x,y,an,L_,w0,dep=0):
        a0=an;n=0
        while n<L_:
            an=a0+(rs.rand()-.5)*1.9
            for _ in range(4+rs.randint(7)):
                x+=math.cos(an)*.8;y+=math.sin(an)*1.2;w_=max(.55,w0*(1-n/L_));n+=1
                for yy in range(int(y-w_*1.2),int(y+w_*1.2)+1):
                    for xx in range(int(x-w_+.5),int(x+w_+.5)):
                        if 0<=yy<D and 0<=xx<W:ck[yy,xx]=True
            if dep<1 and rs.rand()<.3:crack(x,y,a0+(1 if rs.rand()<.5 else -1)*(.7+rs.rand()*.5),L_*.35,w0*.6,1)
    G=lambda sy:(sy+M)/GY
    if seal:
        for sx_,off,an,L_ in((66,-3,-1.95,75),(138,-3,-1.2,90),(40,3,1.5,60),(182,4,1.35,70)):crack(float(sx_+OX),G(float(fl(sx_+OX))+off),an,L_,1.5)
    for x,y,an,L_ in((238,o_(372),.35,80),(408,o_(330),2.7,60),(404,o_(40),2.6,70),(250,330,.5,90),(400,560,2.8,100),(262,760,.2,70)):crack(float(x),G(y),an,L_,1.3)
    ck&=(e<0)&(r>RX*.62);lip=nd.shift(ck,(-2,-1),order=0)&~ck;col[lip]*=1.12;col[ck]*=.46
    col[pw]=[112,122,122];rim=nd.binary_dilation(pw,iterations=2)&~pw;col[rim]*=1.14;deep=(PO>.75)&pw;col[deep]=[90,100,102]
    # 光
    beam=np.clip((N(41,52,95)-.30)*2.2,0,1);beam=.45+.55*np.round(nd.gaussian_filter(beam,3)*5)/5
    lit=np.clip(.10+.52*beam+.46*np.exp(-((r/150)**2))+(0 if seal else .10*np.exp(-(((SY-1100)/200)**2))),0,1)*(1-sh*.86);lit=np.where(rock,lit*.62+.10,lit);top=np.dstack([s.light(col,lit),pw*1.])
    # 画面へ写す
    im=np.zeros((H+M*2+140,W,4));xs=np.arange(W);sy=SY-z*HZ+M+60;drop=nd.gaussian_filter(-np.gradient(z,axis=0),(1.6,1.6))>.75
    # 地層のしま（見た目の高さで付ける。上下がつながるよう 1536 を割り切る 12.8）
    wv=N(5,30,JH,2,0,np.arange(W)[None,:]+.5,np.zeros((1,W))+.3)[0]
    for j in range(D-1):
        a=np.round(sy[j]).astype(int);n=np.maximum(np.round(sy[j+1]).astype(int)-a,1)
        for q in range(int(n.max())):
            yy=a+q;ok=(q<n)&(yy>=0)&(yy<im.shape[0]);hb=((yy-60.-M)+xs*.16+(wv-.5)*12)%12.8;st=np.where(hb<2.2,1.08,np.where(hb<7,.72,.54));c=top[j].copy();c[:,:3]=np.where(drop[j][:,None],c[:,:3]*st[:,None]*.82,c[:,:3]);im[yy[ok],xs[ok]]=c[ok]
    im=im[60:60+H+M*2];pm=im[...,3]>.5;im=im[...,:3].copy();s.W,s.H=W,im.shape[0]
    # 小物。上下の端は両方の絵で同じ物にする（y<190 と y>1370）
    V={}
    def o(n,w_,x,y,f=0,k=.72,sat=.4):
        key=(n,w_,f,k,sat)
        if key not in V:a=s.art(n,w_,sat,.95,f);a[...,:3]=s.light(a[...,:3],np.full(a.shape[:2],k));V[key]=a
        a=V[key];cp=im.copy()
        for yy in(y,y-H,y+H):
            Y=yy+M
            if Y<-40 or Y-a.shape[0]>im.shape[0]:continue
            y0,y1=int(max(0,Y-w_)),int(min(im.shape[0],Y+w_));ys,xx=np.mgrid[y0:max(y0,y1),0:W];m=np.hypot((xx-x-3)/(w_*.5),(ys-Y+3)/(w_*.17+1))<1;im[y0:max(y0,y1)][m]*=.66;paste(im,a,x-w_/2,Y-a.shape[0])
    edge=[('rock',40,236,60),('coral',18,254,40,1),('slab',46,414,150),('shells',13,300,120),('rock',36,410,1420,1),('coral',19,240,1476),('drift',42,384,1500,1),('rubble',28,250,1400)]
    mid=[('slab',50,230,300,1),('rock',42,424,330),('coral',20,404,352),('bones',36,338,372),('rock',44,226,520),('drift',44,262,560),('shells',14,390,500,1),('coral',18,412,600,1),('slab',48,420,700),('rubble',30,256,690),('shells',12,310,700),('rock',40,232,800,1),('coral',20,250,822)]
    near=[(n,w_,x+OX,y+OY,*f) for n,w_,x,y,*f in s.PROPS] if seal else [('rock',42,232,930),('shrine',26,404,968,1),('drift',42,392,1060),('rubble',32,248,1110,1),('coral',20,410,1180),('bones',32,300,1250),('slab',46,424,1300,1),('rock',38,228,1290)]
    for i in range(60):   # 岩棚の上：画面が広い時だけ見える所。暗くまばらに
        x=rs.rand()*W;y=195+rs.rand()*1160
        if OX-14<x<OX+238:continue
        near.append((['rock','slab','coral','rock'][rs.randint(4)],0,x,y,rs.randint(2),.42));q=near[-1];near[-1]=(q[0],rs.randint(14,24) if q[0]=='coral' else rs.randint(24,46),*q[2:])
    it=[(p[3],lambda p=p:o(*p)) for p in edge+mid+near]
    if seal:
        P=[s.pillar_art(i) for i in range(6)];anc=[];sc=lambda x,y,u=0:(x,y*GY-u*HZ)   # 広い絵の中の座標（上に M の余分）
        for i,((x,y),(a,g_,t)) in enumerate(zip(pos,P)):u,v_=sc(x,y,s.pz[i]);anc.append((u-g_[0]+t[0],v_-g_[1]+t[1]))
        for i,e2 in((1,(16,-10)),(5,(-22,4)),(3,(26,16))):
            q=np.array(sc(*pos[i],s.pz[i]));c=np.array([PX+e2[0],PY+M+e2[1]]);t=np.linspace(0,1,50)[:,None];pt=q*(1-t)+c*t;pt[:,0]+=np.sin(t[:,0]*7+i)*5;pt[:,1]+=np.cos(t[:,0]*5+i)*3;s.chain(im,pt[6:],i,True)
        def pil(i):
            a,g_,_=P[i];x,y=sc(*pos[i],s.pz[i]);w_=a.shape[1];ya,xa=np.mgrid[int(y-40):int(y+40),0:W];im[int(y-40):int(y+40)][np.hypot((xa-x-5)/(w_*.56),(ya-y-2)/(w_*.26))<1]*=.62;paste(im,a,x-g_[0],y-g_[1])
            for p,q,d in((5,0,20),(0,1,16),(1,2,12),(5,4,10)):
                if max(pos[p][1],pos[q][1])==pos[i][1]:s.chain(im,s.sag(anc[p],anc[q],d))
        it+=[(pos[i][1]*GY-M,lambda i=i:pil(i)) for i in range(6)]
    b=im.copy()
    for _,f in sorted(it,key=lambda q:q[0]):f()
    pm&=np.abs(im-b).sum(2)<1.;im=np.clip(im,0,255);A=np.where(pm,.3,1.);return np.dstack([im,A*255])[M:M+H]
if __name__=='__main__':
    f=build(True);g=build(False)
    for a in(f,g):a[...,3]=np.round(a[...,3])
    for n,a in(('first',f),('strip',g)):Image.fromarray(np.round(a).astype('uint8')).save(OUT+n+'.png')
    # つなぎ目：同じ絵の中での隣り合う行の差と比べる
    ds=lambda a,b:np.abs(a[-1,:,:3]-b[0,:,:3]).mean();nm=np.abs(np.diff(f[:60,:,:3],axis=0)).mean();print('つなぎ目（下→上）',[round(float(ds(a,b)),1) for a,b in((f,f),(g,f),(f,g),(g,g))],'ふつうの隣の行',round(float(nm),1))
    open(OUT+'layout.txt','w').write(f'strip {W} {H} {START}\nlight 150 186 226 0.10\nfog 84 104 142 0.20\nstill\nnodepth\n')
    TAIL='  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n';SC=R+'Assets/Resources/Scenery/'
    def meta(p,b):
        if not os.path.exists(p+'.meta'):open(p+'.meta','w').write(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n'+b)
    T=open(SC+'C2_Stage04/strip.png.meta').read().split('\n',2)[2];meta(OUT[:-1],'folderAsset: yes\nDefaultImporter:\n'+TAIL);meta(OUT+'layout.txt','TextScriptImporter:\n'+TAIL)
    for n in('first','strip'):meta(OUT+n+'.png',T)
    v=Image.new('RGB',(W*2+20,H*2//1));A=lambda a:Image.fromarray(a[...,:3].astype('uint8'))
    v.paste(A(g),(0,0));v.paste(A(f),(0,H));v.paste(A(g),(W+20,0));v.paste(A(g),(W+20,H));v.resize((v.width*5//8,v.height*5//8),1).save(s.O+'strip.png')
