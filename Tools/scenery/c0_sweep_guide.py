# 薙ぎ払いの範囲の見え方の見本（今／面で塗る／目盛りの輪／早く離した時／武器 3 本／敵の予告と重なった時）
#   使い方：python3 c0_sweep_guide.py <c0_enemy_lineup と同じ bin のフォルダー>
import sys,math,numpy as np
from PIL import Image,ImageDraw,ImageFont
from c_ground import R,slime,art,rotated
D=sys.argv[1];O=R+'ArtSource/work/c0_1/';N=150;K=3;C=75;CY=79;T=62;FPS=15;U=32
bg=np.array(Image.open(O+'bg.png').convert('RGB').crop((112-C,288-CY,112-C+N,288-CY+N))).astype(float)
yy,xx=np.mgrid[0:N,0:N];dx,dy=xx-C+.5,CY-yy-.5;rr=np.hypot(dx,dy)/U;th=np.degrees(np.arctan2(dy,dx))%360
V=np.fromfile(D+'/0_0.bin','uint8').reshape(-1,190,170,4)[:,::-1]
stick=art('ch0_stick_v2_idle.png');sl=np.array(Image.fromarray(np.clip(slime(1),0,255).astype('uint8')))
font=ImageFont.truetype('/System/Library/Fonts/ヒラギノ角ゴシック W6.ttc',17)
WHITE,GOLD,RED=np.array([226,236,240.]),np.array([255,206,84.]),np.array([255,72,51.])
E=[(20,1.35),(92,1.42),(160,1.38),(232,1.3),(305,1.36)]   # 敵の向きと遠さ
T0,FULL,REL,SW=.5,1.7,2.35,.34
def mix(im,m,c,a):im[m]=im[m]*(1-a)+c*a
def rel(a,s):return (a-s)%360
def stickpos(t,early,arc,off=0,spd=1):
    r_=T0+.62 if early else REL;a=40+off
    if t<T0:return a+120*t*spd,1.3,0,None
    if t<r_:q=min(1,(t-T0)/.45);q=q*q*(3-2*q);return a+(120*T0+200*(t-T0))*spd,1.3-.7*q,min(1,(t-T0)/(FULL-T0)),None
    s=a+(120*T0+200*(r_-T0))*spd;c=min(1,(r_-T0)/(FULL-T0));k=min(1,(t-r_)/SW);e=1-(1-k)**2;L=arc(c)
    return s+L*e+max(0,t-r_-SW)*120*spd,.6+.7*min(1,k*2.2),0,(s,L*e,L,k,t-r_)
def ticks(im,s,L,full,t,reach,w=1.6,al=1):   # 24 個の目盛り。溜まった分だけ点く
    n=24;g=(np.abs((th%(360/n))-360/n/2)<360/n/2-2.2);band=np.abs(rr*U-reach*U)<w
    mix(im,(np.abs(rr*U-reach*U)<w+1.2)&g,np.array([16,20,30.]),.5*al)
    mix(im,band&g,WHITE*.55,.35*al);on=rel(np.floor(th/(360/n))*(360/n)+360/n/2,s)<=L if not full else np.ones_like(g)
    p=.85+.15*math.sin(t*16) if full else .9;mix(im,band&g&on,GOLD if full else WHITE,p*al);return on
def panel(kind,n):
    t=n/FPS;im=bg.copy();early=kind==3;arc=(lambda c:46) if kind==0 else (lambda c:360*c);pre=None
    W=[(0,1.3,1)] if kind!=4 else [(0,1.3,1),(130,1.05,-.8),(235,1.3,1)]
    if kind==5:   # 敵の大技の予告（赤い円）
        q=min(1,t/2.6);d=np.hypot(xx-(C+24),(yy-(CY-30)))/U;mix(im,d<1.05,RED,.18);mix(im,d<1.05*q,RED,.2);mix(im,np.abs(d-1.05)*U<1.3,RED,.95)
    S=[stickpos(t,early,arc,o,sp) for o,_,sp in W];a,r,ch,sw=S[0];full=ch>=1;hold=T0<=t<(T0+.62 if early else REL)
    hit=np.zeros(5,bool);marks=np.zeros(5,bool);reach=1.75
    if hold:
        if kind==0:
            red=ch>=.3;m=(rel(th,a)<46+16)&(np.abs(rr-(.6+.7*np.clip(rel(th,a)/46,0,1)))<.45*(.75+.5*np.clip(rel(th,a)/46,0,1)));col=RED if red else GOLD
            mix(im,m,col,.3 if red else .1);ed=m&~(np.roll(m,1,0)&np.roll(m,-1,0)&np.roll(m,1,1)&np.roll(m,-1,1));mix(im,ed,col,.9 if red else .35)
            marks=np.array([red and (rel(e,a-14)<46+36) for e,_ in E])
        elif kind==1:
            m=(rel(th,a)<360*ch)&(rr<reach)&(rr>.42);mix(im,m,GOLD if full else WHITE,.42 if full else .26);mix(im,m&(np.abs(rr-reach)*U<1.5),GOLD if full else WHITE,.9);marks=np.array([rel(e,a)<360*ch for e,_ in E])
        else:
            m=(rel(th,a)<360*ch)&(rr<reach)&(rr>reach-.5);mix(im,m,GOLD if full else WHITE,(rr[m]-reach+.5)[:,None]*.36);ticks(im,a,360*ch,full,t,reach);marks=np.array([full or rel(e,a)<360*ch for e,_ in E])
            f=t-FULL
            if 0<=f<.2:mix(im,np.abs(rr-(reach+f*1.2))*U<2.2,np.array([255,250,220.]),.9*(1-f*5))
    if sw is not None:
        s,L,LL,k,dt=sw
        if k<1 or dt<SW+.2:   # 通った所の残像（根元が細く先が明るい）
            f=1 if k<1 else 1-(dt-SW)*5;q=np.clip(1-(L-rel(th,s))/200,0,1);m=(rel(th,s)<L)&(np.abs(rr-1.3)<.45*q);mix(im,m,np.array([255,240,200.]),(q[m]**2*.62*f)[:,None])
        if early and dt<.7:   # 足りなかった分の輪が欠けて残り、消える
            al=1-max(0,dt-.3)/.4;ticks(im,s,LL,False,t,reach,al=al)
    big=np.repeat(np.repeat(im,K,0),K,1);H=N*K
    def over(p,x,y,al=1):
        x,y=int(round(x)),int(round(y));h,w=p.shape[:2];X,Y=max(0,x),max(0,y);X1,Y1=min(H,x+w),min(H,y+h)
        if X1<=X or Y1<=Y:return
        q=p[Y-y:Y1-y,X-x:X1-x];m=q[...,3]>110;b=big[Y:Y1,X:X1];b[m]=b[m]*(1-al)+q[m][:,:3]*al
    def ell(x,y,w,c,al,ring=0):
        Yb,Xb=np.mgrid[0:H,0:H];d=np.hypot((Xb-x)/w,(Yb-y)/(w*.42));m=(d<1)&(d>ring);big[m]=big[m]*(1-al)+c*al
    P=[]
    for j,(e,d) in enumerate(E):
        kb=0;al=1;fr=(n+j*9)%30
        if sw is not None:
            s,L,LL,k,dt=sw;w0=rel(e,s-(14 if kind==0 or early else 0));need=w0
            if need<LL+(36 if kind==0 else 14 if early else 0):
                when=SW*min(1,need/max(LL,1))*.9;z=dt-when
                if z>=0:kb=1.0*(1-math.exp(-z*7));al=max(0,1-max(0,z-.35)*3);fr=60;hit[j]=z<.14
        x=C*K+math.cos(math.radians(e))*(d+kb)*U*K;y=CY*K-math.sin(math.radians(e))*(d+kb)*U*K;P.append((y,j,x,al,fr,marks[j],hit[j]))
    for y,j,x,al,fr,mk,ht in sorted(P):
        if al<=0:continue
        ell(x,y+12,30,np.array([20,24,34.]),.4*al)
        if mk:ell(x,y+12,42,GOLD if (kind>=1 and full) else RED if kind==0 else WHITE,.95,.84)
        p=np.array(Image.fromarray(V[fr]).resize((340,380),0)).astype(float)
        if x<C*K:p=p[:,::-1]
        if ht:p[...,:3]=p[...,:3]*.25+np.array([255,250,235])*.75
        over(p,x-(88 if x>=C*K else 82)*2,y+12-300,al)
    over(np.repeat(np.repeat(sl.astype(float),K,0),K,1),(C-14)*K,(CY-13)*K)
    for (o,_,sp),(a_,r_,c_,s_) in zip(W,S):
        p=rotated(stick,1.0,a_-90,K);
        if hold and c_>=1:   # 満タンの武器は金の縁
            m=p[...,3]>0;g=m.copy()
            for q in range(1,4):g|=np.roll(m,q,0)|np.roll(m,-q,0)|np.roll(m,q,1)|np.roll(m,-q,1)
            p[g&~m]=[*(GOLD if kind else RED),255]
        over(p,C*K+math.cos(math.radians(a_))*r_*U*K-p.shape[1]/2,CY*K-math.sin(math.radians(a_))*r_*U*K-p.shape[0]/2)
    i=Image.fromarray(np.clip(big,0,255).astype('uint8'));d=ImageDraw.Draw(i);d.rectangle((0,0,H,26),fill=(16,18,26));d.text((8,3),NAME[kind],font=font,fill=(240,240,240))
    if hold:d.ellipse((H-40,H-40,H-14,H-14),fill=(255,255,255));d.text((H-150,H-38),'押している',font=font,fill=(255,255,255),stroke_width=2,stroke_fill=(0,0,0))
    return i
NAME=['今','案1 面で塗る','案2 目盛りの輪','案2 早く離した時','案2 武器が 3 本の時','案2 敵の予告と重なった時']
F=[]
for n in range(T):
    o=Image.new('RGB',(N*K*3+12,N*K*2+6))
    for k in range(6):o.paste(panel(k,n),(k%3*(N*K+6),k//3*(N*K+6)))
    F.append(o)
px=np.concatenate([np.array(F[k]).reshape(-1,3)[::3] for k in(15,30,37)]).astype(int);warm=px[px[:,0]-px[:,2]>70];cool=px[(px[:,2]-px[:,0]>50)]
def tb(q,n):q=q[:len(q)//256*256].reshape(-1,256,3).astype('uint8');return Image.fromarray(q).quantize(n,dither=0).getpalette()[:n*3]
pal=Image.new('P',(1,1));pal.putpalette((tb(px,130)+tb(warm,95)+tb(cool,30)+[0]*768)[:768])
q=[f.quantize(palette=pal,dither=0) for f in F];q[0].save(O+'sweep_guide.gif',save_all=True,append_images=q[1:],duration=67,loop=0)
o=Image.new('RGB',(F[0].width,F[0].height*2+10));o.paste(q[16].convert('RGB'),(0,0));o.paste(q[31].convert('RGB'),(0,F[0].height+10));o.save(O+'sweep_guide.png');q[38].convert('RGB').save(O+'sweep_guide2.png')
