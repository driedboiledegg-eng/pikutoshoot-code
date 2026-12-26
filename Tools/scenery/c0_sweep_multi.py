# 近距離武器を複数付けた時の、薙ぎ払いの範囲（目盛りの輪）の見本。届く距離と溜め時間はゲームの値
#   使い方：python3 c0_sweep_multi.py <c0_enemy_lineup と同じ bin のフォルダー>
import sys,math,numpy as np
from PIL import Image,ImageDraw,ImageFont
from c_ground import R,slime,art,rotated
D=sys.argv[1];O=R+'ArtSource/work/c0_1/';N=200;K=3;C=100;CY=104;FPS=15;U=32;T=78;H=N*K;SW=.36;T0=.4;HIT=.63
bg=np.array(Image.open(O+'bg.png').convert('RGB').crop((112-C,288-CY,112-C+N,288-CY+N))).astype(float)
yy,xx=np.mgrid[0:N,0:N];dx,dy=xx-C+.5,CY-yy-.5;rr=np.hypot(dx,dy)/U;th=np.degrees(np.arctan2(dy,dx))%360
V=np.fromfile(D+'/0_0.bin','uint8').reshape(-1,190,170,4)[:,::-1];sl=slime(1).astype(float)
font=ImageFont.truetype('/System/Library/Fonts/ヒラギノ角ゴシック W6.ttc',19)
WHITE,GOLD=np.array([226,236,240.]),np.array([255,206,84.])
# 名前：届く軌道・縮んだ軌道・溜め時間・絵・長さ
G=dict(枝=(1.3,.6,1.2,'ch0_stick_v2_idle.png',1.0),槍=(2.1,1.0,2.48,'ch0_crude_spear_v2_idle.png',1.7),鎌=(1.5,.55,1.2,'ch1_grass_sickle_idle.png',1.0),剣=(1.8,1.05,2.2,'ch1_old_wooden_sword_idle.png',1.2),鍬=(1.4,.95,3.0,'ch1_hoe_idle.png',1.3))
A={k:art(v[3]) for k,v in G.items()}
P_=[('枝だけ',['枝'],2.1),('枝 と 槍（2 つの輪）',['枝','槍'],3.4),('鎌 と 木剣 と 槍（距離が近いので 1 つの輪）',['鎌','剣','槍'],3.4),('枝 と 鎌（距離が近いので 1 つの輪）',['枝','鎌'],2.1)]
E=[(25,1.4),(150,1.45),(265,1.4),(68,2.45),(200,2.45),(325,2.5)]
def rel(a,s):return (a-s)%360
def groups(ws):   # 輪は最大 2 つ（近い・遠い）。届く距離の差が 0.35 未満の武器は 1 つにまとめ、いちばん届く武器の所に描く
    o=[[w] for w in sorted(ws,key=lambda w:G[w][0])];far=lambda g:max(G[w][0] for w in g)
    while len(o)>1:
        d,k=min((far(o[k+1])-far(o[k]),k) for k in range(len(o)-1))
        if len(o)<=2 and d>=.35:break
        o[k:k+2]=[o[k]+o[k+1]]
    return o
def mix(im,m,c,a):im[m]=im[m]*(1-a)+c*a
def panel(p,n):
    name,ws,rel_t=P_[p];t=n/FPS;im=bg.copy();hold=T0<=t<rel_t;ch={w:min(1,max(0,min(t,rel_t)-T0)/G[w][2]) for w in ws};gs=groups(ws);allfull=all(c>=1 for c in ch.values())
    ang={};rad={}
    for i,w in enumerate(ws):
        a0=40+i*360/len(ws);r0,r1,ct,_,_=G[w];spd=110+(i*17)
        if t<T0:a=a0+spd*t;r=r0
        elif hold:q=min(1,(t-T0)/.5);q=q*q*(3-2*q);a=a0+spd*T0+170*(t-T0);r=r0-(r0-r1)*q
        else:k=min(1,(t-rel_t)/SW);a=a0+spd*T0+170*(rel_t-T0)+360*(1-(1-k)**2)+max(0,t-rel_t-SW)*spd;r=r1+(r0-r1)*min(1,k*2.2)
        ang[w],rad[w]=a,r
    if hold:
        for g in reversed(gs):
            w=min(g,key=lambda w:ch[w]);reach=max(G[x][0] for x in g)+HIT;L=360*ch[w];full=ch[w]>=1;s=ang[w];seg=12 if reach<2 else 15 if reach<2.5 else 12
            seg=360/round(2*math.pi*reach/.42);cell=(np.abs(th%seg-seg/2)<seg/2-3.4/reach);b=np.abs(rr-reach)*U;on=rel(np.floor(th/seg)*seg+seg/2,s)<=L if not full else np.ones_like(cell)
            since=t-T0-max(G[x][2] for x in g);bright=allfull and g is gs[-1];ww=2.0 if (bright or not full) else 1
            mix(im,(b<ww+1.2)&cell,np.array([16,20,30.]),.5);mix(im,(b<ww)&cell,WHITE*.55,.35)
            inner=(rr<reach)&(rr>reach-.38)&(on|full);mix(im,inner,GOLD if full else WHITE,((rr[inner]-reach+.38)*(.8 if bright else .15 if full else .4))[:,None])
            mix(im,(b<ww)&cell&on,GOLD if full else WHITE,(.88+.12*math.sin(t*16)) if bright else .6 if full else .92)
            if full and 0<=since<.2:mix(im,np.abs(rr-(reach+since*.9))*U<2,np.array([255,250,220.]),.9*(1-since*5))
        ls=t-T0-max(G[x][2] for x in ws)
        if allfull and len(ws)>1 and 0<=ls<.3:mix(im,rr<max(G[x][0] for x in ws)+HIT+ls,np.array([255,240,190.]),.28*(1-ls/.3))
    dt=t-rel_t
    if 0<=dt<SW+.2:
        for w in ws:
            a=ang[w];q=np.clip(1-rel(a,th)/(200 if dt<SW else 90),0,1);f=1 if dt<SW else max(0,1-(dt-SW)*5);m=(np.abs(rr-rad[w])<.5*q)&(rel(a,th)<360*min(1,dt/SW));mix(im,m,np.array([255,240,200.]),(q[m]**2*.6*f)[:,None])
    big=np.repeat(np.repeat(im,K,0),K,1)
    def over(p,x,y,al=1):
        x,y=int(round(x)),int(round(y));h,w=p.shape[:2];X,Y=max(0,x),max(0,y);X1,Y1=min(H,x+w),min(H,y+h)
        if X1<=X or Y1<=Y:return
        q=p[Y-y:Y1-y,X-x:X1-x];m=q[...,3]>110;b=big[Y:Y1,X:X1];b[m]=b[m]*(1-al)+q[m][:,:3]*al
    def ell(x,y,w,c,al,ring=0):
        x0,x1,y0,y1=int(max(0,x-w)),int(min(H,x+w)),int(max(0,y-w*.45)),int(min(H,y+w*.45));Yb,Xb=np.mgrid[y0:y1,x0:x1];d=np.hypot((Xb-x)/w,(Yb-y)/(w*.42));m=(d<1)&(d>ring);b=big[y0:y1,x0:x1];b[m]=b[m]*(1-al)+c*al
    L_=[]
    for j,(e,d) in enumerate(E):
        reachers=[w for w in ws if d<=G[w][0]+HIT and d>=G[w][0]-HIT-.55];kb=0;al=1;fr=(n+j*9)%30;ht=False
        lit=[w for w in reachers if hold and (ch[w]>=1 or rel(e,ang[w])<360*ch[w])];gold=any(ch[w]>=1 for w in lit)
        if dt>=0 and reachers:
            z=dt-SW*.35-(j%3)*.07
            if z>=0:kb=(.8 if len(reachers)==1 else 1.1)*(1-math.exp(-z*7));al=max(0,1-max(0,z-.35)*3);fr=60;ht=z<.14
        L_.append((CY*K-math.sin(math.radians(e))*(d+kb)*U*K,j,C*K+math.cos(math.radians(e))*(d+kb)*U*K,al,fr,lit,gold,ht))
    for y,j,x,al,fr,lit,gold,ht in sorted(L_,key=lambda q:q[:2]):
        if al<=0:continue
        ell(x,y+12,30,np.array([20,24,34.]),.4*al)
        if lit:ell(x,y+12,42,GOLD if gold else WHITE,.95,.84)
        p=np.array(Image.fromarray(V[fr]).resize((340,380),0)).astype(float)
        if x<C*K:p=p[:,::-1]
        if ht:p[...,:3]=p[...,:3]*.25+np.array([255,250,235])*.75
        over(p,x-(88 if x>=C*K else 82)*2,y+12-300,al)
    over(np.repeat(np.repeat(sl,K,0),K,1),(C-14)*K,(CY-13)*K)
    for w in ws:
        q=rotated(A[w],G[w][4],ang[w]-90,K);q=np.pad(q,((4,4),(4,4),(0,0)))
        if hold and ch[w]>=1:
            m=q[...,3]>0;g=m.copy()
            for z in range(1,4):g|=np.roll(m,z,0)|np.roll(m,-z,0)|np.roll(m,z,1)|np.roll(m,-z,1)
            q[g&~m]=[*GOLD,255]
        over(q,C*K+math.cos(math.radians(ang[w]))*rad[w]*U*K-q.shape[1]/2,CY*K-math.sin(math.radians(ang[w]))*rad[w]*U*K-q.shape[0]/2)
    i=Image.fromarray(np.clip(big,0,255).astype('uint8'));d=ImageDraw.Draw(i);d.rectangle((0,0,H,30),fill=(16,18,26));d.text((8,4),name,font=font,fill=(240,240,240))
    if hold:d.ellipse((H-42,H-42,H-14,H-14),fill=(255,255,255));d.text((H-160,H-40),'押している',font=font,fill=(255,255,255),stroke_width=2,stroke_fill=(0,0,0))
    return i
F=[]
for n in range(T):
    o=Image.new('RGB',(H*2+6,H*2+6));[o.paste(panel(k,n),(k%2*(H+6),k//2*(H+6))) for k in range(4)];F.append(o)
px=np.concatenate([np.array(F[k]).reshape(-1,3)[::4] for k in(15,30,47)]).astype(int);warm=px[px[:,0]-px[:,2]>70];cool=px[(px[:,2]-px[:,0]>50)]
def tb(q,n):q=q[:len(q)//256*256].reshape(-1,256,3).astype('uint8');return Image.fromarray(q).quantize(n,dither=0).getpalette()[:n*3]
pal=Image.new('P',(1,1));pal.putpalette((tb(px,140)+tb(warm,85)+tb(cool,30)+[0]*768)[:768])
q=[f.quantize(palette=pal,dither=0) for f in F];q[0].save(O+'sweep_multi.gif',save_all=True,append_images=q[1:],duration=67,loop=0)
W2=F[0].width;o=Image.new('RGB',(W2*2+10,W2));o.paste(q[27].convert('RGB'),(0,0));o.paste(q[48].convert('RGB'),(W2+10,0));o.resize((o.width*3//4,o.height*3//4)).save(O+'sweep_multi.png')
