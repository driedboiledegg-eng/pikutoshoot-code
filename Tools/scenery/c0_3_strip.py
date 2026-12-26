# 0 章 3 面「岸辺」の背景をゲーム用に書き出す：幅 20×長さ 48 ユニット（640×1536）を 2 枚
#   strip.png＝岸へ登る坂（くり返す。草と人の物が混ざる） last.png＝終わりの 1 枚（潮だまりの向こうの昔の岸の崖・見回りの小屋・飛び石と縄の手すり）
#   作り方は 2 面（c0_2_strip.py）と同じ。last は strip の上につながるだけで、その先は無い。出力 → Assets/Resources/Scenery/Stage0_3/
#   使い方：python3 cut_c0.py && python3 cut_c0_2.py && python3 cut_c0_3.py && python3 c0_3_strip.py
import os,sys,math,uuid,numpy as np
from PIL import Image
from scipy import ndimage as nd
import c0_seal as s,c0_strip as b,land
from c0_strip import N,gs,X,J,SY,W,H,M,OX,J0,JH,D,GY,HZ,L3,tl_
from c_ground import R,paste
OUT=R+'Assets/Resources/Scenery/Stage0_3/';os.makedirs(OUT,exist_ok=True)
START=368;PX,PY=320,H-START
s.MOON=np.array([1.20,1.03,.88]);s.AMB=np.array([.47,.45,.55])   # 夜明け：日は暖かく、影は青い
POOL=PY-132                         # 潮だまりの真ん中（自機の約 4.1 ユニット奥）
shore=lambda x:PY-246-(x-320)*.50   # 昔の岸（崖の足元の線）。左が手前、右が奥
def build(last):
    rs=np.random.RandomState(12)
    wob=(N(13,24,28,4)-.5)*34
    wl=15+gs(140,60,26)+gs(480,56,30)+gs(820,60,24)+gs(1180,44,12)+gs(1440,50,26)+wob
    wr=14+gs(60,54,24)+gs(360,60,28)+gs(700,56,20)+gs(1000,50,26)+gs(1330,50,22)+wob*.9
    e=np.maximum(OX+wl-X,X-(OX+224-wr));z=np.zeros((D,W));far_=(N(41,60,80,3)-.5)*40
    for t,q in((0,9),(17,12),(36,14)):z+=q*np.clip((e-t)/1.8,0,1)
    for t,q in((78,12),(122,14)):z+=q*np.clip((e+far_-t)/1.8,0,1)
    # 坂：低い段。last では、奥に昔の岸の崖（押し上げられて地層が見える）
    step=np.zeros((D,W));e0=e
    for c,h,sl,sd in(((640,10,-.12,9),(1330,8,.08,15)) if not last else ((1330,8,.08,15),)):
        ln=c+(X-PX)*sl+(N(5,34,JH,3,sd,jn=np.zeros_like(J)+.3)-.5)*62;u=(ln-SY)%H;step=np.maximum(step,h*np.clip(u/1.1,0,1)*np.clip(1-(u-60)/230,0,1)*(u<300))
    ln=shore(X)+(N(5,30,JH,3,4,jn=np.zeros_like(J)+.3)-.5)*46;up=ln-SY if last else np.full((D,W),-999.)
    if last:
        for t,q in((0,12),(6,11),(13,12)):step=step+q*np.clip((up-t)/1.6,0,1)
    z+=step*np.where(e<2,1,.7);z=nd.gaussian_filter(z,(1.1,.9));rough=N(13,13,16,2)-.5;z+=np.where(e>2,rough*2.2,0)
    keep=((np.hypot((X-PX)/124,(SY-POOL)/62)<1)|(up>-30)) if last else None;z,isr,tone,rh=land.rocks(z,e,((150,26,.9),(520,22,.7),(860,28,.9),(1190,20,.6),(1430,22,.7)),keep)
    sh=np.zeros((D,W))
    for k in range(2,110,2):q=nd.shift(z,(s.ly*k,s.lx*k),order=0,mode='nearest');sh=np.maximum(sh,(q>z+s.lz*k+.6)*1.)
    sh=nd.gaussian_filter(sh,1.2)
    pool=lambda x,y,a,h:1-((X-x)/a)**2-((SY-y)/h)**2+(N(29,9,12,3)-.5)*.9
    PL=[(278,330,40,17),(384,470,34,15),(262,800,44,18),(372,905,30,13),(300,60,30,13)]
    PL=[p for p in PL if p[1]<100 or not last and p[1] in(330,800)]+([] if last else [(330,1110,40,17)])
    PO=np.maximum.reduce([pool(*p) for p in PL]);stone=np.zeros((D,W),bool)
    if last:
        PO=np.maximum(PO,1.25-((X-PX+4)/104)**4-((SY-POOL)/44)**2+(N(29,14,18,3)-.5)*1.1)
        for k in range(6):y=POOL+38-k*15.5;q=np.hypot((X-PX-3-math.sin(k*2.1)*4)/(10.5+(k%3)*1.4),(SY-y)/6.2)+(N(41,6,8,2,k)-.5)*.35;stone|=q<1
    pw=(PO>.35)&(e<0)&(up<-3)&~stone&(step<(99 if last else 2.5));z=np.where(stone&(PO>.2),z+5,z);z=np.where(pw&(PO>.45),z-2,z)
    # 色：砂が多い（海の底だった年月）
    l=np.tile(tl_@L3,(10,3))[:JH];l=np.vstack([l[-J0:],l,l[:J0]])[:D,:W]
    rip=land.ripple();sand=N(29,56,64,3)
    v=124+(l-l.mean())*.45;sv=134+np.sign(rip-.5)*2+rip*2+(N(41,5,6,2)-.5)*7
    k=np.clip((sand-.36)*7+(N(41,4,5,2)-.5)*1.6,0,1);k=np.where(e>0,0,k);v=v*(1-k)+sv*k+(N(13,60,80,3)-.5)*40
    v=np.where(e>1,110+np.clip(z,0,40)*.95+(l-l.mean())*.34+rough*30,v);gz=np.gradient(nd.gaussian_filter(z,.8));v+=np.clip((gz[1]-gz[0]*.4)*9,-26,30)*((e>-3)|(step>1))
    tl=np.zeros((D,W),bool);wv=(N(5,20,20,2)-.5)*3
    for t_ in(5,17,31):tl|=(np.abs(z-t_-wv)<1.1)&(np.hypot(gz[0],gz[1])>.45)&(e>-2)
    v=np.where(tl,np.maximum(v+34,150),v);v=np.where(e>60,v*(1-np.clip((e-60)/150,0,1)*.35),v)
    col=v[...,None]*(np.array([.98,.99,.98])*(1-k[...,None])+np.array([1.10,1.01,.86])*k[...,None]);rock=e>0;col[rock]=v[rock][:,None]*np.array([.96,1.,.97])
    gr=np.clip((N(13,40,50,3)-.50)*7+(N(41,4,5,2)-.5)*2.2+(9 if False else 0),0,1);gr=np.where(up>24,np.clip(gr+1.1+(N(41,5,6,2)-.5)*1.4,0,1),gr*.75);gr=np.where(pw|isr|stone|((up>-26)&(up<=24)),0,gr)
    gl=np.floor(N(41,2.2,3.4,1,3)*4)/4;gc=np.stack([86+gl*34,98+gl*38,66+gl*22],-1);col=col*(1-gr[...,None]*.7)+gc*gr[...,None]*.7
    col[stone&(PO>.2)]=np.array([150,148,140])+((l-l.mean())*.5)[stone&(PO>.2)][:,None]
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
    for x,y,an,L_ in():crack(float(x),G(y),an,L_,1.3)
    ck&=(e<0)&~isr;lip=nd.shift(ck,(-2,-1),order=0)&~ck;col[lip]*=1.14;col[ck]*=.56
    sd_,nz=land.shade(z,isr);col=land.rockcol(col,isr,tone,l-l.mean(),z,nz,(1.06,1.,.90));col,pw=land.pool(col,PO,pw,rh*(~stone),(66,94,106))
    beam=np.clip((N(41,56,95)-.30)*2.2,0,1);beam=.45+.55*np.round(nd.gaussian_filter(beam,3)*5)/5
    lit=np.clip(.24+.40*beam+(.12*np.exp(-(((SY-PY)/190)**2+((X-PX)/130)**2)) if last else 0)+.04,0,1)*(1-sh*.8);lit=np.where(rock,lit*.62+.08,lit)*sd_;lit=np.where((up>-2)&(up<17),.40+.10*np.round(N(41,30,60)*3)/3,lit);top=np.dstack([s.light(col,lit),pw*1.,gr,lit])
    im=np.zeros((H+M*2+140,W,6));xs=np.arange(W);sy=SY-z*HZ+M+60;drop=nd.gaussian_filter(-np.gradient(z,axis=0),(1.6,1.6))>.75
    wv=N(5,30,JH,2,0,np.arange(W)[None,:]+.5,np.zeros((1,W))+.3)[0]
    for j in range(D-1):
        a=np.round(sy[j]).astype(int);n=np.maximum(np.round(sy[j+1]).astype(int)-a,1)
        for q in range(int(n.max())):
            yy=a+q;ok=(q<n)&(yy>=0)&(yy<im.shape[0]);hb=((yy-60.-M)+xs*.16+(wv-.5)*12)%12.8;st=np.where(hb<2.2,1.08,np.where(hb<7,.72,.54));c=top[j].copy();c[:,:3]=np.where(drop[j][:,None],c[:,:3]*st[:,None]*1.12,c[:,:3]);im[yy[ok],xs[ok]]=c[ok]
    im=im[60:60+H+M*2];pm=im[...,3]>.5;gm=im[...,4];lt=im[...,5];im=im[...,:3].copy();s.W,s.H=W,im.shape[0];V={}
    YY,XX=np.mgrid[0:im.shape[0],0:W]
    def o(n,w_,x,y,f=0,k=.66,sat=.45):
        key=(n,w_,f,k,sat)
        if key not in V:a=s.art(n,w_,sat,.95,f);a[...,:3]=s.light(a[...,:3],np.full(a.shape[:2],k));V[key]=a
        a=V[key];cp=0
        for yy in(y,y-H,y+H):
            Y=yy+M
            if Y<-40 or Y-a.shape[0]>im.shape[0]:continue
            land.prop(im,a,x,Y,w_)
            if n=='lantern':   # 村の人が置いた灯り：小さく、足元まで
                lx=x+w_*(-.28 if f else .28);ly=Y-a.shape[0]*.62;d=np.hypot(XX-lx,(YY-ly)/.8);g=np.round(np.clip(1-d/46,0,1)**1.7*7)/7;im[:]+=np.array([255,176,96])*(.30+im/300)*g[...,None]*.42
                im[int(ly)-2:int(ly)+3,int(lx)-1:int(lx)+2]=[255,214,140]
    def tuft(x,y,n,k=1.):   # 草の株：細い葉を扇に
        for yy in(y,y-H,y+H):
            Y=yy+M
            if Y<12 or Y>im.shape[0]-2:continue
            q=np.random.RandomState(int(x*7+y));im[int(Y)-1:int(Y)+2,max(0,int(x-n)):int(x+n)]*=.72
            for i in range(n*2):
                a_=(i/(n*2-1)-.5)*1.7;L=4+q.rand()*6;t_=q.rand();c=np.array([74,86,54])*(1-t_)+np.array([138,136,82])*t_
                for u in np.linspace(0,1,int(L)+1):
                    px=int(x+(i/(n*2-1)-.5)*n*.9+math.sin(a_)*L*u*u);py=int(Y-L*u*math.cos(a_))
                    if 0<=px<W and 0<=py<im.shape[0]:im[py,px]=c*(.62+.5*u)*k*np.array([1.06,1.,.94])
    def rail():   # 飛び石の両側の杭と、縄の手すり
        ps=[]
        for sd_ in(-1,1):
            q=[(PX+3+sd_*(21+(i%2)*2),POOL+44-i*30) for i in range(4)];ps.append([(x+1,y+M-13) for x,y in q])
            for i,(x,y) in enumerate(q):
                Y=int(y+M);x=int(x);im[Y-1:Y+2,x-2:x+8]*=.62
                for h_ in range(17):im[Y-h_,x:x+3]=np.array([[126,98,70],[104,80,58],[70,54,42]])*(1.05 if h_>14 else .86+.01*h_)
                im[Y-14:Y-11,x-1:x+4]=[160,140,104];im[Y-1,x-1:x+4]=[60,52,46]
        for q in ps:
            for a_,b_ in zip(q,q[1:]):
                for u in np.linspace(0,1,40):
                    x=a_[0]+(b_[0]-a_[0])*u;y=a_[1]+(b_[1]-a_[1])*u+math.sin(u*math.pi)*4;im[int(y),int(x):int(x)+2]=[168,146,106];im[int(y)+1,int(x):int(x)+2]*=.8
    edge=[('rock',40,236,60),('coral',18,254,40,1),('slab',46,414,150),('shells',13,300,120),('rock',36,410,1420,1),('coral',19,240,1476),('drift',42,384,1500,1),('rubble',28,250,1400)]
    mid=[('coral',20,244,300),('lantern',26,414,346,1),('drift',42,236,430),('rock',40,228,520),('slab',50,412,700,1),('lantern',26,234,790),('shells',13,330,850,1),] if not last else []
    near=[('lantern',26,412,1130,1),('boat',66,254,1210),('rock',40,414,1250),('shells',14,392,1290)] if not last else [('hut',94,254,shore(254)-40),('lantern',28,404,shore(404)-46,1),('rock',46,404,shore(404)+22),('slab',50,240,shore(240)+18,1),('rock',34,232,POOL+20,1),('coral',18,404,POOL+36),
        ('boat',68,250,1262),('lantern',26,410,1190,1),('shells',14,290,1300),('drift',42,384,1330),('rock',38,404,1080)]
    for i in range(60):
        x=rs.rand()*W;y=195+rs.rand()*1160
        if OX-14<x<OX+238 or(last and 150<x<490 and y<POOL+30):continue
        n=['rock','slab','coral','rock'][rs.randint(4)];near.append((n,rs.randint(14,24) if n=='coral' else rs.randint(24,46),x,y,rs.randint(2),.36))
    it=[(p[3],lambda p=p:o(*p)) for i,p in enumerate(edge+mid+near) if p[0] not in('rock','slab','rubble')]
    if last:it.append((POOL+46,rail))
    gs_=np.random.RandomState(21)
    for i in range(190):
        x=gs_.rand()*W;y=195+gs_.rand()*1160 if i>12 else (gs_.rand()*180-90)%H;q=last and y<shore(x)-34
        if (last and (shore(x)-50<y<shore(x)+8 or np.hypot((x-PX)/112,(y-POOL)/54)<1)) or np.hypot((x-PX)/60,(y-PY)/50)<1:continue
        if not q and OX+44<x<OX+180 and i%4:continue
        it.append((y,lambda x=x,y=y,n=3+i%4:tuft(x,y,n)))
    land.blades(im,gm,lt,pm,[(1,90000,lambda g,c:(g>.12)*g*(.25+.75*c)*.8,2,3),(2,26000,lambda g,c:(g>.4)*c*c*.7,4,5)],(78,84,56),(136,126,84))
    b0=im.copy()
    ov=np.zeros(im.shape[:2],bool)                                    # 小屋の屋根：頭の上に来るので、敵・自機・武器より手前に出す（last_over.png）
    for yy,f in sorted(it,key=lambda q:q[0]):
        b1=im.copy();f();ch=np.abs(im-b1).sum(2)>.5;ov&=~ch
        if last and yy==shore(254)-40:ch[int(yy-26)+M:]=False;ch[:,254+60:]=False;ov|=ch
    build.over=np.dstack([np.clip(im,0,255)*ov[...,None],ov*255.])[M:M+H]
    pm&=np.abs(im-b0).sum(2)<1.;im=np.clip(im,0,255);A=np.where(pm,.3,1.);return np.dstack([im,A*255])[M:M+H]
if __name__=='__main__':
    f=build(True);over=build.over;g=build(False)
    Image.fromarray(np.round(over).astype('uint8')).save(OUT+'last_over.png')
    for a in(f,g):a[...,3]=np.round(a[...,3])
    for n,a in(('last',f),('strip',g)):Image.fromarray(np.round(a).astype('uint8')).save(OUT+n+'.png')
    ds=lambda a,b_:np.abs(a[-1,:,:3]-b_[0,:,:3]).mean();print('つなぎ目（下→上）',[round(float(ds(a,c)),1) for a,c in((f,g),(g,g))],'ふつうの隣の行',round(float(np.abs(np.diff(f[:60,:,:3],axis=0)).mean()),1))
    open(OUT+'layout.txt','w').write(f'strip {W} {H} {START}\nhome 544\nlight 255 214 160 0.12\nfog 196 164 160 0.16\nstill\nnodepth\n')
    SC=R+'Assets/Resources/Scenery/'
    def meta(p,src):
        if not os.path.exists(p+'.meta'):t=open(src).read().split('\n',2)[2];open(p+'.meta','w').write(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n'+t)
    meta(OUT[:-1],SC+'Stage0.meta')
    for n,q in(('last_over.png','first.png'),('layout.txt','layout.txt'),('last.png','first.png'),('strip.png','strip.png')):meta(OUT+n,SC+'Stage0/'+q+'.meta')
    O2=R+'ArtSource/work/c0_3/';os.makedirs(O2,exist_ok=True)
    v=Image.new('RGB',(W*2+20,H));v.paste(Image.fromarray(f[...,:3].astype('uint8')),(0,0));v.paste(Image.fromarray(g[...,:3].astype('uint8')),(W+20,0));v.save(O2+'strip.png')
    y=H-START-10*32;c=Image.fromarray(f[...,:3].astype('uint8')).crop((208,y,432,y+484)).resize((896,1936),0);c.save(O2+'start.png')
