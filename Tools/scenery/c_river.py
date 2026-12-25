# 2 章 4 面の背景（1 ユニット 32 ドット。画面＝幅 7×高さ 15 ユニット）を動かす
import sys,math,os,numpy as np
from PIL import Image
sys.path.insert(0,__file__.rsplit('/',1)[0])
import c_ground as g
from c_ground import C,ramp,n1,n2,n3,n4,WATER,STONE,MOSS,SAND,stone,load,paste,P,S,D
MODE=os.environ.get('MODE','now');VIEW=MODE=='V';NEW=MODE[1:] if MODE[0]=='G' else '';NEW_=MODE[0]=='G';MODE='M' if VIEW or NEW_ else MODE   # G：視点をそろえて作り直した絵（Glogs＝丸太の台、Gtree＝木の台の下絵、Gart＝木の台の絵）   # now：そのまま／A：置き物を簡単に／B：石と岸を生成した絵で細かく
W,H=224,484;X,Y=np.meshgrid(np.arange(W)+.5,np.arange(H)+.5);g.W,g.H=W,H
BARS=[(180,172,66,40),(20,262,54,34),(212,398,44,30),(44,66,38,22),(70,490,60,24),(226,44,34,28)]
STEPS=[(112,18),(104,52),(110,88),(102,124),(108,200),(116,236),(108,272),(114,308),(106,344),(112,382),(104,420),(112,458)]
POSTS=[(14,196),(52,203),(88,198),(134,208)]
JOIN=NEW=='join'   # 全体をつなげる版：続く岸・根・縄・足元の小物
if JOIN:
    STEPS=[(72,438),(89,420),(104,398),(117,372),(125,342),(117,309),(113,283),(123,259),(143,241),(138,170),(121,153),(103,134),(83,116)]
    POSTS=[(8,197),(41,208),(75,213),(109,212),(142,205)]
v=np.zeros((H,W))
for a,b,c,d in BARS:v=np.maximum(v,1.25-((X-a)/c)**2-((Y-b)/d)**2)
ht=v+(n1.f(X/26,Y/26,4)-.5)*1.1-.62;ht0=ht.copy()
if not JOIN:ht-=.9*np.clip(1-((X-108)/26)**2,0,1)*(Y<440)   # 飛び石の列は陸にしない
if JOIN:   # 両岸は画面の端に続く。広い所＝見張り台・石碑・積み石・流木
    gs=lambda c,s_,a:a*np.exp(-((Y-c)/s_)**2)
    wL=5+gs(74,32,54)+gs(262,36,44)+gs(470,40,64)+(n2(Y*0+5,Y/30)-.5)*10;wR=7+gs(206,46,60)+gs(20,34,12)+gs(440,30,36)+gs(318,34,8)+(n3(Y*0+8,Y/30)-.5)*10
    ht=np.clip(np.maximum(wL-X,X-(W-wR))/62,-.62,.6)+(n1.f(X/20,Y/17,4)-.5)*.42;ht0=ht.copy()
rnd=np.random.RandomState(5)
wat=ramp([0x2f4a50,0x37575c,0x416367,0x4b7070,0x587d79,0x678c83,0x789c8f],.7+np.clip(np.where(ht0>0,np.minimum(ht,0),ht0)+.62,-.3,.65)*5.4+(n2.f(X/34,Y/80,3)-.5)*3.6)
for i in range(420):
    x,y=rnd.rand()*W,rnd.rand()*H;r=2+rnd.rand()**2*7;q=float(n4(np.array(x/34),np.array(y/34)))
    if q>.52:stone(wat,x,y,r,r*.68,1,i,0,.25,.16+.3*(q-.5)*2)
full=wat.copy();land=ht>0
sv=1.5+np.clip(ht,0,.5)*3+(n3.f(X/9,Y/7,4)-.5)*3.2;sv=np.where(ht<.07,sv-1.3,sv);full[land]=ramp(SAND,sv)[land]
cs=[]
for i in range(1900):
    x,y=rnd.rand()*W,rnd.rand()*H;h=ht[int(y),int(x)]
    if h>.03:cs.append((y,x,(1.1+rnd.rand()**3*5.2)*(1.15 if h<.25 else .8),i))
for y,x,r,i in sorted(cs):stone(full,x,y,r,r*.72,1,i,1,.3)
m=land&(n4.f(X/20+9,Y/16,4)>.54)&(ht>.14);full[m]=ramp(MOSS,.6+n2.f(X/3.2,Y/2.6,2)*3)[m]
for i,(x,y) in enumerate(STEPS):stone(full,x,y-6,12.5+(i%3),7+(i%2)*.6,1,i+60,1,.42)
if MODE=='A':   # 石と岸にも、置き物と同じ深い色の縁を 1 ドット
    from scipy import ndimage as nd
    full[land&(ht<.03)]*=.8
def soft(a,k=.45):
    """A を少し：1 ドットだけ浮く点をならし、黒を深い水の色へ持ち上げ、色の段を減らす（形と模様は残す）"""
    from scipy import ndimage as nd
    a=a.copy();al=a[...,3]>0 if a.shape[2]==4 else np.ones(a.shape[:2],bool);idx=nd.distance_transform_edt(~al,return_distances=False,return_indices=True);c=a[...,:3][tuple(idx)]
    md=np.dstack([nd.median_filter(c[...,j],3) for j in range(3)]);c=c*(1-k)+md*k
    l=(c@np.array([.3,.59,.11]))[...,None];t=np.clip((62-l)/62,0,1);c=c+(C(0x33443f)-c)*t*.75
    l=(c@np.array([.3,.59,.11]))[...,None];q=np.round(l/11)*11;c=c*(q/np.maximum(l,1));a[...,:3]=c;return a
W2=g.R+'ArtSource/work/%s/pieces/%s.png'
def slab(w,h,i):   # 飛び石：形・厚み・苔はコード、表面のひびと粒は元絵
    im=Image.open(W2%('c2_river_l2','c2_river_l2_04')).convert('RGB');W_,H_=im.size;bx=[(.27,.21,.80,.48),(.27,.62,.80,.86)][i%2];tx=im.crop((int(bx[0]*W_),int(bx[1]*H_),int(bx[2]*W_),int(bx[3]*H_))).resize((w,h),Image.BOX)
    if i%3==1:tx=tx.transpose(0)
    tx=np.array(tx).astype(float);l=(tx@np.array([.3,.59,.11]))[...,None];tx=(l+(tx-l)*.45);tx=tx/l.mean()*84*np.array([.97,1.,.96])
    H2=h+4;o=np.zeros((H2,w,4));x,y=np.meshgrid((np.arange(w)+.5)/w*2-1,np.arange(H2)+.5);yy=(y-h/2)/(h/2);an=np.arctan2(yy,x);rad=np.hypot(x,yy)/(1+.16*(n1(an*1.3+i*7,i*3.1+0*an)-.5)*2)
    top=rad<.97;yd=(y-4-h/2)/(h/2);side=(np.hypot(x,yd)/(1+.16*(n1(np.arctan2(yd,x)*1.3+i*7,i*3.1+0*an)-.5)*2)<.97)&~top
    pad=np.vstack([tx,tx[-4:]]);sh=1.12-x*.13-yy*.2-(rad>.8)*.08+((rad>.84)&(yy<-.2))*.22;o[...,:3]=np.where(top[...,None],pad*sh[...,None],pad*.5);o[...,3]=(top|side)*255
    mo=top&(n3.f(x*2+i*5,y/5,3)>.57);gn=ramp(MOSS,1.7-yy+(n2(x*w/3.2,y/1.3)-.5)*2.6);o[mo,:3]=gn[mo];return soft(o,.25)
def v2(n,w,lit=.8,sat=.66):   # 作り直した絵を、幅 w ドットにして共通の仕上げをかける
    i=Image.open(g.R+f'ArtSource/work/c2_river_v2/{n}.png').convert('RGBA');p=np.array(i).astype(float);al=p[...,3:]/255;h=round(i.height*w/i.width)
    q=np.array(Image.fromarray((np.dstack([p[...,:3]*al,p[...,3:]])).astype('uint8')).resize((w,h),Image.BOX)).astype(float);t=np.maximum(q[...,3:]/255,.02);a=np.dstack([np.clip(q[...,:3]/t,0,255),np.where(q[...,3]>118,255.,0)])
    l=(a[...,:3]@np.array([.3,.59,.11]))[...,None];a[...,:3]=(l+(a[...,:3]-l)*sat)*lit;return soft(a,.35)
BARK=[0x25231c,0x373026,0x4c4133,0x635540,0x7a6a50]
def curve(ps,n=140):   # 点を滑らかにつなぐ
    ps=np.array(ps,float);q=np.vstack([2*ps[0]-ps[1],ps,2*ps[-1]-ps[-2]]);m=len(ps)-1;t=np.linspace(0,m-1e-6,n);i=t.astype(int);u=(t-i)[:,None];a,b,c,d=q[i],q[i+1],q[i+2],q[i+3]
    return .5*(2*b+(c-a)*u+(2*a-5*b+4*c-d)*u*u+(3*b-a-3*c+d)*u**3)
def rootmap(roots):   # 根の形：太さ・横の位置（光の当たり方）・先までの割合
    z=np.full((H,W),-9.);sd=np.zeros((H,W));fr=np.zeros((H,W))
    for ps,r0,r1 in roots:
        c=curve(ps);L=len(c);wv=(n1(np.arange(L)/9.,np.zeros(L)+ps[0][0])-.5)*9;tn=np.gradient(c,axis=0);tn/=np.hypot(*tn.T)[:,None]+1e-6;c=c+np.c_[-tn[:,1],tn[:,0]]*(wv*np.linspace(0,1,L))[:,None]
        for i,(x,y) in enumerate(c):
            f=i/(L-1);ra=(r0+(r1-r0)*f**.8)*(1+.13*math.sin(i*.1+ps[0][1]));x0,x1,y0,y1=max(0,int(x-ra-2)),min(W,int(x+ra+3)),max(0,int(y-ra-2)),min(H,int(y+ra+3))
            if x0>=x1 or y0>=y1:continue
            dx,dy=X[y0:y1,x0:x1]-x,(Y[y0:y1,x0:x1]-y)/.8;h=ra-np.hypot(dx,dy);m=(h>0)&(h>z[y0:y1,x0:x1]);z[y0:y1,x0:x1][m]=h[m];sd[y0:y1,x0:x1][m]=((dx*.75+dy*.65)/ra+np.clip(np.hypot(dx,dy)/ra-.62,0,1)*2.2)[m];fr[y0:y1,x0:x1][m]=f
    return z>0,sd,fr
ROOTS=[]
if JOIN:
    main_=[([(166,203),(146,205),(122,218),(98,224),(76,240),(60,238)],6.2,1),([(170,207),(156,224),(150,252),(140,282),(146,306),(134,332)],6.6,1),([(180,209),(176,238),(188,272),(180,304),(194,336)],6.2,1.2),([(196,208),(210,236),(200,268),(216,296),(210,326)],5.6,1.4),([(164,196),(146,188),(120,186),(96,176),(66,178)],5.4,.9),([(204,188),(212,150),(204,112),(214,74),(206,34),(214,4)],4.6,1.4),([(172,192),(158,168),(162,142),(150,118)],4.6,.9)]
    rb=np.random.RandomState(12)
    for ps,a,b in main_:
        ps=[(x+9,y) for x,y in ps];ROOTS.append((ps,a,b));c=curve(ps)
        for k in range(5):   # 枝分かれ
            j=rb.randint(35,115);p0=c[j];d=c[j+4]-c[j-4];an=math.atan2(d[1],d[0])+rb.choice([-1,1])*(.55+rb.rand()*.5);l=18+rb.rand()*26;q=[p0,p0+np.array([math.cos(an),math.sin(an)*.7])*l*.5,p0+np.array([math.cos(an+.35),math.sin(an+.35)*.7])*l];ROOTS.append(([tuple(o) for o in q],a*(1-j/140)*.75+.6,.5))
    RM,RS,RF=rootmap(ROOTS)
def bark(k=0):
    c=ramp(BARK,2.9-RS*2.+(n2.f(X/2.,Y/6,2)-.5)*2.4+k);m=(n3.f(X/7+2,Y/6,3)>.64)&(RS<.1);c[m]=ramp(MOSS,2-RS+(n2(X/2,Y/2)-.5)*2)[m];return c
if MODE=='M':   # B 強め＋A 少し
    tl=np.array(Image.open(g.R+'ArtSource/raw/ch2/river_l1.png').convert('RGB').resize((250,150 if NEW_ else 250),Image.BOX)).astype(float);tl=np.tile(tl,(4,1,1))[:H,:W]   # 岸の模様も奥行き ×0.6
    l_=(tl@np.array([.3,.59,.11]))[...,None];t=(l_+(tl-l_)*.55);t=88+(t-88)*.8
    hs=np.gradient(ht);lt=1+np.clip((hs[1]*3+hs[0]*4)*np.clip(1-ht*2.2,0,1),-.35,.3)   # 岸の斜面に光と陰
    t=t*(.86*lt)[...,None];t=np.where((ht<.06)[...,None],t*.62,np.where((ht<.12)[...,None],t*.84,t));t=soft(t,.5)
    sb=np.clip((ht+.24)/.24,0,1)*(ht<=0)*.34;wat=wat*(1-sb[...,None])+(t*np.array([.72,.98,.95]))*sb[...,None]   # 浅い所は底の砂利が透ける
    if JOIN:   # 水の中の根：深い所・先の方ほど水の色に溶ける
        a=(np.clip(.8+ht*.9,.42,.8)*(1-RF*.4))*RM;sh=np.roll(RM,(2,1),(0,1))&~RM;wat[sh]*=.8;wat=wat*(1-a[...,None])+bark()*np.array([.66,.86,.82])*a[...,None]
    full=wat.copy();full[land]=t[land]
    gr=land&(n4.f(X/20+9,Y/16,4)>.52)&(ht>.16)if not JOIN else land&(n4.f(X/20+9,Y/16,4)>.60-np.clip(ht,0,.4)*.5)&(ht>.09);full[gr]=(full*.55+ramp(MOSS,1.2+(n2.f(X/3,Y/2.4,2)-.3)*2.4)*.5)[gr]
    rr=np.random.RandomState(8);pk=[('c2_river_l3','c2_river_l3_03',.72),('c2_river_l4','c2_river_l4_00',.7),('c2_river_l3','c2_river_l3_01',.8),('c2_river_l3','c2_river_l3_02',.7)]
    for y_,x_ in sorted((rr.rand()*H,rr.rand()*W) for _ in range(300)):
        if .08<ht[int(y_),int(x_)]<.6 and rr.rand()<.55:
            a_,b_,c_=pk[rr.choice(4,p=[.36,.34,.18,.12])];z_=9+rr.rand()**2*13;q_=v2(rr.choice(['boulder','pebbles','grass','pebbles']),max(8,round(z_*1.15))) if NEW_ else soft(load(W2%(a_,b_),(z_,z_*c_),1,.84,.6));q_=q_[:,::-1] if rr.rand()<.5 else q_;paste(full,q_,x_-z_/2,y_-z_*.6)
    if JOIN:
        up=RM&(ht>-.05);sh=np.roll(up,(2,1),(0,1))&~up;full[sh]*=.66;full[up]=bark()[up];ol=up&~(np.roll(up,1,0)&np.roll(up,-1,0)&np.roll(up,1,1)&np.roll(up,-1,1));full[ol]=full[ol]*.55+C(0x24291f)*.45   # 陸と波打ち際の根
        for y_,x_ in sorted((rr.rand()*H,rr.rand()*W) for _ in range(1500)):   # 岸の際：小石と草で境目をぼかす
            h_=ht[int(y_),int(x_)]
            if -.1<h_<.09 and rr.rand()<.42:
                k_='grass' if h_>.0 and rr.rand()<.42 else 'pebbles';q_=v2(k_,rr.randint(8,17),(.62 if k_=='grass' else .74) if h_>0 else .6);q_=q_[:,::-1] if rr.rand()<.5 else q_;paste(full,q_,x_-q_.shape[1]/2,y_-q_.shape[0],1 if h_>-.03 else .6)
        for i,(x,y) in enumerate(STEPS):   # 飛び石のまわりの沈んだ石
            for _ in range(3):
                a=rr.rand()*6.28;q_=v2('pebbles',rr.randint(9,16),.55);paste(full,q_,x+math.cos(a)*17-q_.shape[1]/2,y-4+math.sin(a)*9-q_.shape[0]/2,.55)
        e=np.hypot((X-191)/62,(Y-214)/26);full*=np.where(e<1,.8,1)[...,None]*np.where((e<1.12)&(n2(X/6,Y/5)>.5),.92,1)[...,None]   # 木陰
        for i in range(70):   # 落ち葉
            x,y=191+rr.randn()*34,216+rr.randn()*17
            if 0<=x<W-2 and 0<=y<H-1:full[int(y),int(x):int(x)+2]=C([0x7f8a4a,0x8d7a42,0x66733f][i%3])
    for i,(x,y) in enumerate(STEPS):
        if JOIN:
            q_=v2(f'step{(i*2)%3}',[31,24,28,22,30,26,20,29,32,28,23,27,31][i],.72);q_=q_[:,::-1] if i%2 else q_;e=np.hypot((X-x-1)/(q_.shape[1]*.54),(Y-y+2)/7.5)<1;full[e]*=.7;paste(full,q_,x-q_.shape[1]/2,y-q_.shape[0]+2);continue
        q_=v2(f'step{i%3}',27+i%3*2,.72) if NEW_ else slab(26+i%3*2,14+i%2,i);e=np.hypot((X-x-1)/15,(Y-y+2)/7.5)<1;full[e]*=.7;paste(full,q_,x-q_.shape[1]/2,y-q_.shape[0]+2)
if MODE=='B':
    from scipy import ndimage as nd
    rk=g.R+'ArtSource/work/c2_meadow_rock/pieces/c2_meadow_rock_00.png';tl=np.array(Image.open(g.R+'ArtSource/raw/ch2/river_l1.png').convert('RGB').resize((256,256),Image.BOX)).astype(float)
    t=np.tile(tl,(2,1,1))[:H,:W];l_=(t@np.array([.3,.59,.11]))[...,None];t=(l_+(t-l_)*.6)*.8;t=np.where((ht<.07)[...,None],t*.72,t);full=wat.copy();full[land]=t[land]
    gr=land&(n4.f(X/20+9,Y/16,4)>.54)&(ht>.14);full[gr]=(full*np.array([.68,.86,.5]))[gr]
    rr=np.random.RandomState(8)
    for y_,x_ in sorted((rr.rand()*H,rr.rand()*W) for _ in range(420)):
        if ht[int(y_),int(x_)]>.05:
            z_=4+rr.rand()**2*9;q_=load(rk,(z_,z_*.7),1,.86,.6);q_=q_[:,::-1] if rr.rand()<.5 else q_;paste(full,q_,x_-z_/2,y_-z_*.6)
    for i,(x,y) in enumerate(STEPS):
        q_=load(rk,(27+i%3,17+i%2),1,.86,.6);q_=q_[:,::-1] if i%2 else q_;e=np.hypot((X-x-1)/14,(Y-y)/6.5)<1;full[e]*=.72;paste(full,q_,x-q_.shape[1]/2,y-q_.shape[0]+1)
solid=(np.abs(full-wat).sum(2)>.5)|land
# 物
def simple(n,w,h,steps=5):
    """生成した絵を、コードの石と同じ「大きな面・少ない色」に描き直す：
    元の大きい絵で細かい模様をならす → 32 ドットへ → 素材（木・草・石・布）ごとに 5 段の色 → 1 ドットの点を消す → 縁は黒ではなく深い水の色"""
    from scipy import ndimage as nd
    i=Image.open(P%(n,n)).convert('RGBA');A0=load(P%(n,n),(w,h),1,1,1);hh,ww=A0.shape[:2]
    big=np.array(i.crop(i.getbbox()).resize((ww*4,hh*4),Image.BOX)).astype(float)
    if n in('boat','post','reeds'):big=load(P%(n,n),(w*4,h*4),1,1,1)
    al=big[...,3]>120;idx=nd.distance_transform_edt(~al,return_distances=False,return_indices=True);c=big[...,:3][tuple(idx)]
    q=5 if n!='reeds' else 3
    c=np.dstack([nd.median_filter(c[...,j],q) for j in range(3)]);c=np.dstack([nd.gaussian_filter(c[...,j],.9) for j in range(3)])
    sm=lambda z:np.array(Image.fromarray(z).resize((ww,hh),Image.BOX)).astype(float)
    c=np.dstack([sm(c[...,j].astype('float32')) for j in range(3)]);a=sm((al*255).astype('uint8'))>120
    R_,G_,B_=[c[...,j] for j in range(3)];l=c@np.array([.3,.59,.11]);sat=(c.max(2)-c.min(2))/(c.max(2)+1)
    mat=np.where(G_>=R_*1.0,1,np.where(sat<.24,2,0));mat=nd.median_filter(mat,3)          # 0 木 1 草・布 2 石
    lo,hi=np.percentile(l[a],[6,97]);v=np.clip((l-lo)/(hi-lo),0,1)**.85*(steps-1)
    base=nd.gaussian_filter(v,3);v=base+(v-base)*1.0;v=nd.median_filter(np.round(v),3) if n not in('reeds','post') else np.round(v)
    R0=[[0x3a3a32,0x4f4a3b,0x675d46,0x7f7253,0x978964],[0x2e3f2f,0x3f5233,0x54683c,0x6b7d48,0x86935a],STONE[1:]]
    o=np.zeros((hh,ww,4))
    for k in range(3):o[mat==k,:3]=ramp(R0[k],v)[mat==k]
    e=a&~nd.binary_erosion(a);o[e,:3]=o[e,:3]*.45+C(0x26383a)*.55
    if n=='watch_post':   # 旗の葉の紋は残す
        m=(l>np.percentile(l[a],90))&(np.abs(np.arange(ww)-ww*.43)<8)[None,:]&((np.arange(hh)>hh*.5)&(np.arange(hh)<hh*.76))[:,None]&a;o[m,:3]=C(0xaaa888)
    o[...,3]=a*255.;return o
def stele():
    x,y=np.meshgrid(np.arange(26)+.5-13,np.arange(40)+.5);wd=8.6+np.minimum(y,8)*.28+(n1(y/5,y*0)-.5)*2;m=(np.abs(x)<wd)&(y>np.abs(x+2)*.45+1)
    q=3.1-x/wd*1.1+(n2.f(x/4,y/5,4)-.5)*3.4;q=np.where(x>wd-3,q-1.4,q);q=np.where(x<-wd+2,q+.9,q);l=(1-((y-20)/10)**2)*5.2
    q=np.where((np.abs(x)<l)&((np.abs(x)>l-1.1)|(np.abs(x)<.6)),q-1.5,q);c=ramp(STONE,q);k=n3.f(x/6+9,y/7,3)+y/90>.78;c[k]=ramp(MOSS,q-1)[k];return np.dstack([c,m*255.])
pr=lambda n,w,h:simple(n,w,h) if MODE=='A' else soft(load(P%(n,n),(w,h),1)) if MODE=='M' else load(P%(n,n),(w,h),1)
if MODE=='C':
    import c_props as cp
    pr=lambda n,w,h:{'watch_post':cp.tower,'boat':cp.boat,'reeds':lambda:cp.reeds(1 if w>50 else 4,15 if w>50 else 12,w,h),'driftwood':cp.drift,'stone_stack':cp.stack,'post':cp.post}[n]()
post=pr('post',20,30);reA,reB=pr('reeds',54,70),pr('reeds',46,60)
reeds=lambda a:a.copy()
IT=[(pr('watch_post',88,127),178,186,'flag'),(reeds(reA),8,280,'reed'),(reeds(reB),216,196,'reed'),(stele(),44,264,''),(pr('boat',112,90),182,388,'boat'),(reeds(reA),214,412,'reed'),(pr('driftwood',112,72),36,466,''),(pr('stone_stack',48,48),46,74,''),(reeds(reB),214,58,'reed'),(reeds(reB),92,482,'reed')]+[(post.copy(),x,y,'post') for x,y in POSTS]
CALM={'flag':.34,'boat':.24} if MODE!='C' else {'flag':.12,'boat':.06}
if MODE=='M':CALM={'flag':.22,'boat':.12}   # 大きな置き物は霧の色を混ぜて明暗の差を縮める（敵より目立たせない）
for a_,x_,y_,k_ in IT:
    c_=CALM.get(k_,(.3 if a_.shape[1]>100 else .12) if MODE in 'nowAB' else .1 if NEW_ and a_.shape[1]>90 else .05);a_[...,:3]=a_[...,:3]*(1-c_)+C(0x58706c)*c_
if VIEW:   # 同じカメラで組んだ立体の下絵に差し替える（形と向きの確かめ用）
    import c_view as cv
    q={n:cv.small(f()) for n,f in cv.ALL.items()}
    for a in q.values():   # 仮の質感
        h,w=a.shape[:2];x,y=np.meshgrid(np.arange(w)+.5,np.arange(h)+.5);a[...,:3]=np.round(a[...,:3]*(.8+(n3.f(x/5,y/2.2,3)-.5)*.42)[...,None]/9)*9
    IT=[(q['tower'],176,220,'t'),(q['reeds'],8,292,'reed'),(q['reeds'],218,206,'reed'),(q['stele'],44,274,''),(q['boat'],174,408,'boat'),(q['reeds'],212,424,'reed'),(q['drift'],38,484,''),(q['stack'],46,86,''),(q['reeds'],216,68,'reed'),(q['reeds'],92,494,'reed')]+[(q['post'],x,y+7,'post0') for x,y in POSTS]
if NEW_:
    import c_view as cv
    if NEW=='tree':
        T_=cv.small(cv.tree());h,w=T_.shape[:2];x,y=np.meshgrid(np.arange(w)+.5,np.arange(h)+.5);T_[...,:3]=np.round(T_[...,:3]*(.8+(n3.f(x/4,y/3,3)-.5)*.5)[...,None]/9)*9;T_=T_[:np.where(T_[...,3].any(1))[0][-1]+1]
    else:T_=v2('tower_logs' if NEW=='logs' else 'tower',98 if NEW=='logs' else 100,.8 if NEW=='logs' else .72,.66 if NEW=='logs' else .58)
    rA,rB=v2('reeds',46),v2('reeds',40);p_=v2('post',19)
    IT=[(T_,184 if NEW in('art','join') else 174,212,'t'),(rA,10,284,'reed'),(rB[:,::-1],216,204,'reed'),(v2('stele',36),46,268,''),(v2('boat',92,.74),184,394,'boat'),(rA[:,::-1],208,420,'reed'),(v2('drift',84),44,474,''),(v2('stack',48),46,80,''),(rB,212,62,'reed'),(rB,96,484,'reed'),(v2('grass',28),24,268,'reed'),(v2('boulder',34),190,428,'')]+[(p_,x,y+3,'post0') for x,y in POSTS]
if JOIN:
    w_=v2('tower',100)   # 茂み：見張り台の木と同じ葉
    def bush(w,lit=.62,fl=0):
        from scipy import ndimage as nd
        i=Image.open(g.R+'ArtSource/work/c2_river_v2/tower.png').convert('RGBA').crop((0,0,870,470));p=np.array(i);x,y=np.meshgrid(np.linspace(-1,1,870),np.linspace(-1,1,470));f=p[...,:3].astype(int);br=f[...,0]>f[...,1]-2
        p[...,3]=np.where((np.hypot(x,np.maximum(y,0))<1)&~nd.binary_opening(br,iterations=5),p[...,3],0);q=Image.fromarray(p);q.save(S+'bw/bush.png');h=round(w*.52);a=np.array(q.resize((w,h),Image.BOX)).astype(float);a[...,3]=np.where(a[...,3]>120,255,0);l=(a[...,:3]@np.array([.3,.59,.11]))[...,None];a[...,:3]=(l+(a[...,:3]-l)*.55)*lit;a=soft(a,.35);return a[:,::-1] if fl else a
    st=lambda n,w,x,y,k='',fl=0:(v2(n,w)[:,::-1] if fl else v2(n,w),x,y,k)
    st=lambda n,w,x,y,k='',fl=0:(lambda a:(a[:,::-1] if fl else a,x,y,k))(v2(n,w,.64 if n=='grass' else .8,.52 if n=='grass' else .66))
    IT=[(T_,184,212,'t'),(v2('boat',82,.72),176,400,'boat'),(v2('stele',34),50,262,''),(v2('stack',46),50,84,''),(v2('drift',84),40,470,''),
        (bush(56),214,34,'b'),(bush(46,.6,1),6,40,'b'),(bush(48,.6),4,232,'b'),(bush(44,.6,1),222,272,'b'),(bush(60,.6),4,424,'b'),(bush(58,.6,1),216,470,'b'),
        st('reeds',40,20,112,'reed'),st('reeds',34,70,96,'reed',1),st('reeds',44,16,294,'reed'),st('reeds',30,66,284,'reed',1),st('reeds',40,212,142,'reed',1),st('reeds',44,206,440,'reed',1),st('reeds',32,184,446,'reed'),st('reeds',36,92,478,'reed'),
        st('grass',26,70,266),st('grass',22,32,266,'',1),st('grass',24,30,88),st('grass',26,142,214),st('grass',24,216,226,'',1),st('boulder',30,212,330),st('boulder',26,12,170),st('boulder',30,170,458,'',1),st('grass',22,192,332),st('boulder',22,163,223),st('grass',24,178,223),st('boulder',20,190,221,'',1),st('grass',22,204,221,'',1),st('pebbles',20,176,227),st('post',17,203,322,'post0')]+[(p_,x,y+3,'post0') for x,y in POSTS]
if JOIN:
    k_=len(POSTS);IT=[(a,x+(9 if x>130 else -11),y,k) for a,x,y,k in IT[:-k_]]+IT[-k_:]
if VIEW:
    def cut(a,x,y,k):b=np.where(a[...,3].any(1))[0][-1]+1;return a[:b],x,y-(a.shape[0]-b),k
    IT=[cut(*o) for o in IT]
def shift(a,o):   # 行ごとに横へずらす
    b=np.zeros_like(a)
    for r in range(a.shape[0]):
        d=int(o[r])
        if d>0:b[r,d:]=a[r,:-d]
        elif d<0:b[r,:d]=a[r,-d:]
        else:b[r]=a[r]
    return b
def moved(a,x,y,kind,t):
    h=a.shape[0];r=np.arange(h);u=1-r/h
    if kind=='reed':a=shift(np.pad(a,((0,0),(5,5),(0,0))),np.round((math.sin(t*1.05+x*.03)*.65+math.sin(t*2.1+x)*.35)*u*u*4.6))
    if kind=='flag':   # 旗：旗の色の所だけ揺らす
        a=a.copy();x0,x1,y0,y1=[round(q) for q in(a.shape[1]*.33,a.shape[1]*.52,h*.48,h*.80)];p=a[y0:y1,x0:x1].copy();k=np.arange(y1-y0)/(y1-y0);a[y0:y1,x0:x1]=np.where((s:=shift(p,np.round(np.sin(t*1.57-k*3)*k*1.5)))[...,3:]>0,s,p)
    if kind=='post':
        a=np.pad(a,((0,0),(4,8),(0,0)));w=a.shape[1];px,py=np.meshgrid(np.arange(w)+.5,np.arange(h)+.5);mid=w/2-2
        band=(py>6)&(py<10)&(a[...,3]>0);k=py-9;ox=mid+1.5+np.round(np.sin(t*2.36+x-k*.45)*k*.16+k*.18);tail=(k>=0)&(k<9)&(px>ox)&(px<ox+4-k*.16)
        q=2-(px-mid)*.2-k*.09*(k>0);m=band|tail;a[m]=np.dstack([ramp([0x6f6e60,0x8b8976,0xa8a48e],q),np.full(q.shape,255.)])[m]
    return a
LOOP=9.;leaves=[(60,.1,1.),(128,.45,.7),(82,.75,1.3)]
def frame(t):
    # 底：水のゆらぎで 1 ドットずつずれる
    dx=np.round((n1(X/15,Y/11-t*.9)-.5)*3.2).astype(int);dy=np.round((n2(X/17,Y/12-t*.7)-.5)*2.4).astype(int)
    xi,yi=X.astype(int),Y.astype(int);im=wat[np.clip(yi+dy,0,H-1),np.clip(xi+dx,0,W-1)].copy()
    # 映り込み
    mv=[(moved(a,x,y,k,t),x,y+(round(math.sin(t*.7)*.8) if k=='boat' else 0),k) for a,x,y,k in IT];ref=im.copy()
    for a,x,y,k in mv:
        f=a[::-1][:52].copy();f[...,:3]=f[...,:3]*.5+C(0x2c454a)*.5;n=f.shape[0];r=np.arange(n);f[...,3]*=np.linspace(1,0,n)[:,None]
        f=shift(np.pad(f,((0,0),(4,4),(0,0))),np.round(np.sin(r*.55-t*2.1)*(.5+r*.035)));paste(ref,f,x-f.shape[1]/2,y-2,.62)
    im=ref
    # 流れの筋・きらめき（上から下へ）
    f=n3(X/7+n1(X/40,Y/40)*3,Y/46-t*.26);l=(np.abs(f-.5)<.022)&(n2(X/22,Y/60-t*.2)>.6);im[l]=im[l]*.76+C(0x9dbbae)*.24
    gl=(n4(X/6.5,Y/2.2-t*2.2)>.9)&(n2(X/30,Y/40-t*.3)>.68);im[gl]=im[gl]*.7+C(0xa9c4b4)*.3
    # 岸の波
    b=.085+math.sin(t*2*math.pi/4.5)*.014;s=(ht>-.075)&~land;im[s]=im[s]*.6+C(0x7a9686)*.4
    e=(np.abs(ht+b+(n1(X/5,Y/5-t*.35)-.5)*.05)<.013)&(n2(X/9,Y/9-t*.2)>.42);im[e]=C(0xa4bcaf)
    for i,(x,y) in enumerate(STEPS+[(a,c+1) for a,c in POSTS]):
        o=i<len(STEPS);rx,ry=(15,8.6) if o else (7.5,4)
        for q in((t/3+i*.37)%1,(t/3+i*.37+.5)%1):
            d=np.hypot((X-x)/(rx+q*6),(Y-y+(4.5 if o else 1))/(ry+q*4));e=(np.abs(d-1)<.045)&(Y>y-5)&(n1(X/4+i,Y/4)>.38+q*.25);a=.55*(1-q);im[e]=im[e]*(1-a)+C(0xa6c0b3)*a
    im[solid]=full[solid]
    for i,(x,p,am) in enumerate(leaves):   # 流れる葉
        q=(t/LOOP+p)%1;ly=q*(H+20)-10;lx=x+math.sin(q*15+i)*7*am;w=(np.hypot((X-lx)/3.2,(Y-ly)/1.7)<1)&~solid;sh=(np.hypot((X-lx-1)/3.4,(Y-ly-2)/1.6)<1)&~solid;im[sh]*=.8;im[w]=np.where((Y[w]<ly)[:,None],C(0x8a9552),C(0x66733f))
    for a,x,y,k in sorted(mv,key=lambda o:o[2]):
        e=np.hypot((X-x-2)/(a.shape[1]*.44),(Y-y+2)/5.2)<1;im[e]*=.72;paste(im,a,x-a.shape[1]/2,y-a.shape[0])
    if JOIN:   # 境の縄（杭から杭へ）と、舟をつなぐ縄
        pts=[(x,y-18) for x,y in POSTS];sg=[((0,180),pts[0],4)]+[(a,b,5) for a,b in zip(pts,pts[1:])]+[(pts[-1],(169,184),3),((213,306),(221,337+round(math.sin(t*.7)*.8)),4)]
        for j,(a,b,d) in enumerate(sg):
            n=int(max(abs(b[0]-a[0]),abs(b[1]-a[1])))*2;f=np.linspace(0,1,n);x=a[0]+(b[0]-a[0])*f;y=a[1]+(b[1]-a[1])*f+4*d*f*(1-f)*(1+.12*math.sin(t*1.4+j));xi,yi=np.clip(np.round(x),0,W-1).astype(int),np.clip(np.round(y),0,H-2).astype(int)
            im[yi+1,xi]=C(0x463f31);im[yi,xi]=np.where((xi//2%2==0)[:,None],C(0xa39877),C(0x82785c))
    return im
def light(im,t,fog=1):
    r=np.clip(1-(X+Y*.62)/330,0,1)*np.round(np.clip((n2((X-Y*.45)/26+t*.05,X*0+3)-.33)*2,0,1)*5)/5;im=im+(C(0xe2d9b2)-im)*(r*.17)[...,None]
    f=np.clip((n1.f(X/62+t*.09,Y/24+3,3)-.44)*3,0,1)*(.25+.75*np.clip(1-Y/(H*.8),0,1));f=np.round(f*6)/6;return im+(C(0xa9bcb8)-im)*(f*.27*fog)[...,None]
def img(a):return Image.fromarray(np.clip(a,0,255).astype('uint8'))
def main():
    if sys.argv[1:]==['still']:img(light(frame(1.),1.)).resize((W*3,H*3),0).save(S+f'bw/still_{MODE}{int(VIEW)}{NEW}.png');sys.exit()
    from multiprocessing import Pool
    FPS=10;N=int(LOOP*FPS);B=12
    with Pool(6) as p:fr=p.map(__import__("c_river").render,[i/FPS for i in range(N+B)])
    for i in range(B):a=i/B;fr[i]=fr[i]*a+fr[N+i]*(1-a)
    ims=[img(f) for f in fr[:N]];pal=Image.new('RGB',(W*3,H))
    for i in range(3):pal.paste(ims[i*N//3],(i*W,0))
    pal=pal.quantize(200,dither=0);q=[i.quantize(palette=pal,dither=0).resize((W*2,H*2),0) for i in ims]
    q[0].save(D+('river_code.gif' if MODE=='C' else 'river_view.gif' if VIEW else 'river_join.gif' if JOIN else 'river_v2.gif' if NEW_ else 'river_mix.gif' if MODE=='M' else 'river_live.gif'),save_all=True,append_images=q[1:],duration=100,loop=0,disposal=1)
    o=Image.new('RGB',(W*6,H*2))
    for i,n in enumerate((0,30,60)):o.paste(ims[n].resize((W*2,H*2),0),(i*W*2,0))
    o.save(S+'bw/river3.png')
def render(t):return light(frame(t),t)

def crop():img(light(frame(1.),1.)).crop((94,48,224,404)).save(S+f'bw/m_{MODE}.png');print(MODE,[(n,info(a)) for a,_,_,n in IT if a.shape[1]>40][:3],info(np.dstack([full,solid*255.])))
def info(a):
    m=a[...,3]>0;l=a[...,:3]@np.array([.3,.59,.11]);return round(float(np.abs(np.diff(l,axis=1))[m[:,1:]&m[:,:-1]].mean()),1),len({tuple(x) for x in (a[m][:,:3]//8).astype(int)})
def check():   # 弓長（仮の色）と自機を置いて、色ありと白黒で見る
    im=light(frame(1.),1.);a=np.frombuffer(open(S+'h/h0.rgba','rb').read(),np.uint8).reshape(190,170,4)[::-1].astype(float);bb=Image.fromarray(a.astype('uint8')).getbbox();a=a[bb[1]:bb[3],bb[0]:bb[2]]
    e=np.hypot((X-104)/46,(Y-172)/9)<1;im[e]*=.7;paste(im,a,104-a.shape[1]/2,176-a.shape[0]);sl=g.slime(1);e=np.hypot((X-108)/14,(Y-306)/3.5)<1;im[e]*=.7;paste(im,sl,94,288)
    c=img(im).crop((0,24,224,314));o=Image.new('RGB',(224*6+12,290*3),(24,22,28));o.paste(c.resize((672,870),0),(0,0));o.paste(c.convert('L').convert('RGB').resize((672,870),0),(684,0));o.save(D+f'river_check_{MODE}{NEW}.png')
if __name__=='__main__':
    import os;getattr(__import__('c_river'),sys.argv[1])() if sys.argv[1:] in(['check'],['crop']) else __import__('c_river').main()
