# 0 章 2 面「封印跡の外れ」の背景をゲーム用に書き出す：幅 20×長さ 48 ユニット（640×1536）を 2 枚
#   first.png＝始まりの 1 枚（真ん中で割れた難破船。割れ目が狭い通り道） strip.png＝その先でくり返す 1 枚（段になった海の底と、村の人が置いた灯り）
#   作り方と、上下のつながり方は 1 面（c0_strip.py）と同じ。出力 → Assets/Resources/Scenery/Stage0_2/
#   使い方：python3 cut_c0.py && python3 cut_c0_2.py && python3 c0_2_strip.py
import os,sys,math,uuid,numpy as np
from PIL import Image
from scipy import ndimage as nd
import c0_seal as s,c0_strip as b
from c0_strip import N,gs,X,J,SY,W,H,M,OX,J0,JH,D,GY,HZ,L3,tl_
from c_ground import R,paste
OUT=R+'Assets/Resources/Scenery/Stage0_2/';os.makedirs(OUT,exist_ok=True)
START=368;PX,PY=320,H-START
s.MOON=np.array([.93,.98,1.06]);s.AMB=np.array([.35,.38,.50])   # 夜明け前：月明かりが弱まり、空の全体がほの明るい
SHIP=PY-84                          # 船の足元（画面の y）。自機の約 2.6 ユニット奥から
def build(ship):
    rs=np.random.RandomState(12)
    wob=(N(13,24,28,4)-.5)*34
    wl=15+gs(140,60,26)+gs(480,56,30)+gs(820,60,24)+gs(1180,44,12)+gs(1440,50,26)+wob
    wr=14+gs(60,54,24)+gs(360,60,28)+gs(700,56,20)+gs(1000,50,26)+gs(1330,50,22)+wob*.9
    e=np.maximum(OX+wl-X,X-(OX+224-wr));z=np.zeros((D,W));far_=(N(41,60,80,3)-.5)*40
    for t,q in((0,9),(17,12),(36,14)):z+=q*np.clip((e-t)/1.8,0,1)
    for t,q in((78,12),(122,14)):z+=q*np.clip((e+far_-t)/1.8,0,1)
    # 段になった海の底：手前から奥へ 1 段上がり、その先でゆっくり下がって戻る（奥へ登っているように見える）
    step=np.zeros((D,W))
    for c,h,sl,sd in((190,12,.10,3),(640,13,-.12,9),(1330,11,.08,15)):
        ln=c+(X-PX)*sl+(N(5,34,JH,3,sd,jn=np.zeros_like(J)+.3)-.5)*62;u=(ln-SY)%H;step=np.maximum(step,h*np.clip(u/1.1,0,1)*np.clip(1-(u-60)/230,0,1)*(u<300))
    z+=step*np.where(e<2,1,.7);z=nd.gaussian_filter(z,(1.1,.9));rough=N(13,13,16,2)-.5;z+=np.where(e>2,rough*2.2,0)
    sh=np.zeros((D,W))
    for k in range(2,110,2):q=nd.shift(z,(s.ly*k,s.lx*k),order=0,mode='nearest');sh=np.maximum(sh,(q>z+s.lz*k+.6)*1.)
    sh=nd.gaussian_filter(sh,1.2)
    pool=lambda x,y,a,h:1-((X-x)/a)**2-((SY-y)/h)**2+(N(29,9,12,3)-.5)*.9
    PL=[(278,330,40,17),(384,470,34,15),(262,800,44,18),(372,905,30,13),(300,60,30,13)]
    PL+=[(392,1290,26,11),(248,1240,24,10)] if ship else [(330,1110,48,20),(268,1240,26,11)]
    PO=np.maximum.reduce([pool(*p) for p in PL]);pw=(PO>.35)&(e<0)&(step<2.5)
    # 色：砂が多い（海の底だった年月）
    l=np.tile(tl_@L3,(10,3))[:JH];l=np.vstack([l[-J0:],l,l[:J0]])[:D,:W]
    rip=np.sin((J*.6+(N(5,44,44,2)-.5)*52)*2*math.pi*round(JH*.6/15.7)/(JH*.6)+X*.056);sand=N(29,56,64,3)
    v=124+(l-l.mean())*.45;sv=134+np.sign(rip-.35)*3+rip*3+(N(41,5,6,2)-.5)*7
    k=np.clip((sand-.36)*7+(N(41,4,5,2)-.5)*1.6,0,1);k=np.where(e>0,0,k);v=v*(1-k)+sv*k+(N(13,60,80,3)-.5)*40
    v=np.where(e>1,110+np.clip(z,0,40)*.95+(l-l.mean())*.34+rough*30,v);gz=np.gradient(nd.gaussian_filter(z,.8));v+=np.clip((gz[1]-gz[0]*.4)*9,-26,30)*((e>-3)|(step>1))
    tl=np.zeros((D,W),bool);wv=(N(5,20,20,2)-.5)*3
    for t_ in(5,17,31):tl|=(np.abs(z-t_-wv)<1.1)&(np.hypot(gz[0],gz[1])>.45)&(e>-2)
    v=np.where(tl,np.maximum(v+34,150),v);v=np.where(e>60,v*(1-np.clip((e-60)/150,0,1)*.35),v)
    col=v[...,None]*(np.array([.98,.99,.98])*(1-k[...,None])+np.array([1.10,1.01,.86])*k[...,None]);rock=e>0;col[rock]=v[rock][:,None]*np.array([.96,1.,.97])
    ck=np.zeros((D,W),bool);G=lambda sy:(sy+M)/GY
    def crack(x,y,an,L_,w0,dep=0):
        a0=an;n=0
        while n<L_:
            an=a0+(rs.rand()-.5)*1.7
            for _ in range(4+rs.randint(7)):
                x+=math.cos(an)*.8;y+=math.sin(an)*1.2;w_=max(.55,w0*(1-(n/L_)**2));n+=1
                for yy in range(int(y-w_*1.2),int(y+w_*1.2)+1):
                    for xx in range(int(x-w_+.5),int(x+w_+.5)):
                        if 0<=yy<D and 0<=xx<W:ck[yy,xx]=True
            if dep<1 and rs.rand()<.25:crack(x,y,a0+(1 if rs.rand()<.5 else -1)*(.7+rs.rand()*.5),L_*.3,w0*.5,1)
    if ship:   # 船を割った地割れ：割れ目の両側から、船の下を横へ走る（真ん中の道はふさがない）
        for x,y,an,L_,w0 in((292,SHIP-6,2.95,130,4.5),(350,SHIP-22,-.25,130,4.5),(304,SHIP-70,-1.9,70,2.),(340,SHIP+4,1.2,55,1.8)):crack(float(x),G(y),an,L_,w0)
    for x,y,an,L_ in((410,420,2.7,80),(240,700,.4,90),(400,250,2.6,70)):crack(float(x),G(y),an,L_,1.3)
    ck&=e<0;lip=nd.shift(ck,(-2,-1),order=0)&~ck;col[lip]*=1.14;col[ck]*=.38
    col[pw]=[118,124,130];rim=nd.binary_dilation(pw,iterations=2)&~pw;col[rim]*=1.14;deep=(PO>.75)&pw;col[deep]=[94,102,110]
    beam=np.clip((N(41,56,95)-.30)*2.2,0,1);beam=.45+.55*np.round(nd.gaussian_filter(beam,3)*5)/5
    lit=np.clip(.20+.40*beam+(.24*np.exp(-(((SY-PY)/190)**2+((X-PX)/130)**2)) if ship else 0),0,1)*(1-sh*.8);lit=np.where(rock,lit*.62+.08,lit);top=np.dstack([s.light(col,lit),pw*1.])
    im=np.zeros((H+M*2+140,W,4));xs=np.arange(W);sy=SY-z*HZ+M+60;drop=nd.gaussian_filter(-np.gradient(z,axis=0),(1.6,1.6))>.75
    wv=N(5,30,JH,2,0,np.arange(W)[None,:]+.5,np.zeros((1,W))+.3)[0]
    for j in range(D-1):
        a=np.round(sy[j]).astype(int);n=np.maximum(np.round(sy[j+1]).astype(int)-a,1)
        for q in range(int(n.max())):
            yy=a+q;ok=(q<n)&(yy>=0)&(yy<im.shape[0]);hb=((yy-60.-M)+xs*.16+(wv-.5)*12)%12.8;st=np.where(hb<2.2,1.08,np.where(hb<7,.72,.54));c=top[j].copy();c[:,:3]=np.where(drop[j][:,None],c[:,:3]*st[:,None]*.82,c[:,:3]);im[yy[ok],xs[ok]]=c[ok]
    im=im[60:60+H+M*2];pm=im[...,3]>.5;im=im[...,:3].copy();s.W,s.H=W,im.shape[0];V={}
    YY,XX=np.mgrid[0:im.shape[0],0:W]
    def o(n,w_,x,y,f=0,k=.66,sat=.45):
        key=(n,w_,f,k,sat)
        if key not in V:a=s.art(n,w_,sat,.95,f);a[...,:3]=s.light(a[...,:3],np.full(a.shape[:2],k));V[key]=a
        a=V[key];cp=0
        for yy in(y,y-H,y+H):
            Y=yy+M
            if Y<-40 or Y-a.shape[0]>im.shape[0]:continue
            y0,y1=int(max(0,Y-w_)),int(min(im.shape[0],Y+w_));ys,xx=np.mgrid[y0:max(y0,y1),0:W];m=np.hypot((xx-x-3)/(w_*.5),(ys-Y+3)/(w_*.17+1))<1;im[y0:max(y0,y1)][m]*=.66;paste(im,a,x-w_/2,Y-a.shape[0])
            if n=='lantern':   # 村の人が置いた灯り：小さく、足元まで
                lx=x+w_*(-.28 if f else .28);ly=Y-a.shape[0]*.62;d=np.hypot(XX-lx,(YY-ly)/.8);g=np.round(np.clip(1-d/46,0,1)**1.7*7)/7;im[:]+=np.array([255,176,96])*(.30+im/300)*g[...,None]*.42
                im[int(ly)-2:int(ly)+3,int(lx)-1:int(lx)+2]=[255,214,140]
    def wreck():   # 割れた船。手前の半分は左へ、奥の半分は右へ離れて傾く
        for n,w_,x,y,rot in(('ship_bow',124,PX-24-124,SHIP+M+16,3),('ship_stern',118,PX+25,SHIP+M+6,-7)):
            i=Image.open(R+f'ArtSource/work/c0_seal/{n}.png').convert('RGBA');q=np.array(i).astype(float);q[...,:3]*=q[...,3:]/255;i=Image.fromarray(q.astype('uint8')).rotate(rot,Image.BICUBIC,expand=True);i=i.crop(i.getbbox());h=round(i.height*w_/i.width);q=np.array(i.resize((w_,h),Image.BOX)).astype(float)
            t=np.maximum(q[...,3:]/255,.02);c=np.clip(q[...,:3]/t,0,255);lm=(c@L3)[...,None];c=np.clip((lm+(c-lm)*.5)*1.02,0,255);a=s.soft(np.dstack([c,np.where(q[...,3]>118,255.,0)]),.25)
            yy=np.arange(h)[:,None]/h;L=np.clip(.40+(a[...,:3]@L3-70)/230,0,1)*(1.02-.18*yy);a[...,:3]=s.light(a[...,:3],L);m=a[...,3]>0;ed=m&~nd.binary_erosion(m);a[ed,:3]*=.6
            # 影：船の形を低くして右の奥へ
            g=np.zeros(im.shape[:2]);sm=np.array(Image.fromarray((m*255).astype('uint8')).resize((w_,int(h*.45))))>0;yy0=int(y-h*.50);xx0=x+(12 if x<PX else 10);sl=g[yy0:yy0+sm.shape[0],xx0:xx0+w_];sl[:]=sm[:,:sl.shape[1]];g=nd.gaussian_filter(g,1.6);im[:]*=(1-.42*g)[...,None]
            paste(im,a,x,y-h)
    edge=[('rock',40,236,60),('coral',18,254,40,1),('slab',46,414,150),('shells',13,300,120),('rock',36,410,1420,1),('coral',19,240,1476),('drift',42,384,1500,1),('rubble',28,250,1400)]
    mid=[('coral',22,244,300),('coral',16,262,312,1),('lantern',26,414,346,1),('bones',38,318,410),('rock',42,228,470),('shells',15,300,520),('drift',46,392,590),('coral',20,240,610),('slab',50,412,700,1),('lantern',26,234,770),('coral',21,404,800),('shells',13,330,850,1),('rock',42,416,880,1),('bones',34,268,930,1)]
    near=[('rock',40,238,1262),('shells',14,286,1290),('coral',20,402,1236,1),('rock',32,254,1112),('coral',17,392,1118),('drift',38,384,1340),('anchor',38,250,1205)] if ship else [('coral',22,238,1010),('rock',44,410,1040),('anchor',38,254,1096),('lantern',26,412,1160,1),('shells',15,300,1180),('coral',18,392,1260),('drift',44,262,1300),('slab',46,408,1340,1)]
    for i in range(60):
        x=rs.rand()*W;y=195+rs.rand()*1160
        if OX-14<x<OX+238 or(ship and SHIP-130<y<SHIP+20 and 160<x<480):continue
        n=['rock','slab','coral','rock'][rs.randint(4)];near.append((n,rs.randint(14,24) if n=='coral' else rs.randint(24,46),x,y,rs.randint(2),.36))
    it=[(p[3],lambda p=p:o(*p)) for p in edge+mid+near]
    if ship:it.append((SHIP+10,wreck))
    b0=im.copy()
    for _,f in sorted(it,key=lambda q:q[0]):f()
    pm&=np.abs(im-b0).sum(2)<1.;im=np.clip(im,0,255);A=np.where(pm,.3,1.);return np.dstack([im,A*255])[M:M+H]
if __name__=='__main__':
    f=build(True);g=build(False)
    for a in(f,g):a[...,3]=np.round(a[...,3])
    for n,a in(('first',f),('strip',g)):Image.fromarray(np.round(a).astype('uint8')).save(OUT+n+'.png')
    ds=lambda a,b_:np.abs(a[-1,:,:3]-b_[0,:,:3]).mean();print('つなぎ目（下→上）',[round(float(ds(a,c)),1) for a,c in((f,f),(g,f),(f,g),(g,g))],'ふつうの隣の行',round(float(np.abs(np.diff(f[:60,:,:3],axis=0)).mean()),1))
    open(OUT+'layout.txt','w').write(f'strip {W} {H} {START}\nlight 176 186 220 0.10\nfog 128 136 168 0.30\nstill\nnodepth\n')
    SC=R+'Assets/Resources/Scenery/'
    def meta(p,src):
        if not os.path.exists(p+'.meta'):t=open(src).read().split('\n',2)[2];open(p+'.meta','w').write(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n'+t)
    meta(OUT[:-1],SC+'Stage0.meta')
    for n in('layout.txt','first.png','strip.png'):meta(OUT+n,SC+'Stage0/'+n+'.meta')
    O2=R+'ArtSource/work/c0_2/';os.makedirs(O2,exist_ok=True)
    v=Image.new('RGB',(W*2+20,H));v.paste(Image.fromarray(f[...,:3].astype('uint8')),(0,0));v.paste(Image.fromarray(g[...,:3].astype('uint8')),(W+20,0));v.save(O2+'strip.png')
    y=H-START-10*32;c=Image.fromarray(f[...,:3].astype('uint8')).crop((208,y,432,y+484)).resize((896,1936),0);c.save(O2+'start.png')
