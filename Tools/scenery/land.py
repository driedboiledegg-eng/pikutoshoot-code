# 背景の共通の部品（2026-12-26。1 章 1 面「砂浜」の描き直しから。0 章の 3 面・1 章の面で使う）
#   岩＝同じ向きに傾いた地層の板。砂の下をくぐる帯で置く／潮だまり＝底が透ける水／草＝1 本ずつの葉／小物＝すそを砂に埋めて、まだらの影
#   どれも、上下がつながる高さの地図（c0_strip.py の X・J・SY）の上で働く
import math,numpy as np
from scipy import ndimage as nd
import c0_strip as b
from c_ground import paste
N,X,J,W,H,M,JH,D,GY=b.N,b.X,b.J,b.W,b.H,b.M,b.JH,b.D,b.GY
AN=math.radians(-24);ca,sa=math.cos(AN),math.sin(AN);RN=N(41,5,7,2)-.5
ss=lambda t:np.clip(t,0,1)**2*(3-2*np.clip(t,0,1))
ripple=lambda:np.sin((J*2*math.pi*150/JH+X*.05)+(N(5,46,50,2)-.5)*17)
def slab(rock,tone,z0,x,sy,a,b_,h,q):
    yj=(sy%H+M)/GY;R_=int(max(a,b_)*1.5)+4;x0,x1=max(0,int(x-R_)),min(W,int(x+R_))
    ang=[k*2*math.pi/7+q.rand()*.7 for k in range(7)];cc=[.82+q.rand()*.3 for _ in ang];st=[.55+q.rand()*.9 for _ in ang];tn=(q.rand()-.5)*26
    if x1<=x0:return
    ds=((J[:,0]-yj+JH/2)%JH)-JH/2;rows=np.where(np.abs(ds)<R_*1.2)[0];sl=np.ix_(rows,range(x0,x1));dx=X[sl]-x;dy=ds[rows][:,None];p=(dx*ca+dy*sa)/a;r=(-dx*sa+dy*ca)/b_;t=np.full(p.shape,1.)
    for g,c,k in zip(ang,cc,st):t=np.minimum(t,(c-(p*math.cos(g)+r*math.sin(g)))*k*2.2)
    t=t*h*np.clip(1-.16*r-.10*p,.6,1.4)+RN[sl];cur=rock[sl];n=np.where(t>0,z0[sl]+t-1.2,-99.);m=n>cur;cur[m]=n[m];rock[sl]=cur;tt=tone[sl];tt[m]=tn;tone[sl]=tt
def rocks(z,e,bands,keep=None,side=150,seed=0,small=260):   # e＝0 より上が両端の岩棚。keep＝岩を置かない所
    rock=np.full((D,W),-99.);tone=np.zeros((D,W));row=lambda sy:min(D-1,int((sy%H+M)/GY))
    def put(x,y,a,b_,h,q):
        if keep is not None and keep[row(y),int(np.clip(x,0,W-1))]:h=0
        slab(rock,tone,z,x,y,a,b_,h,q) if h>0 else q.rand(22)
    for bi,(c,w,k) in enumerate(bands):
        q=np.random.RandomState(seed+100*bi)
        for i in range(int(130*k)):
            x=q.rand()*W;y=c+(x-320)*math.tan(AN)*GY+q.randn()*w*.55;u=e[row(y),int(x)];r=q.rand(4)
            if u<-16:put(x,y,7+r[0]*9,3+r[1]*3,(1.6+r[2]*1.8)*(r[3]<.30),q)
            else:put(x,y,9+r[0]*16,5+r[1]*7,4+r[2]*10*k,q)
    q=np.random.RandomState(seed+7000)
    for i in range(side+small):
        x,y=q.rand()*W,q.rand()*H;u=e[row(y),int(x)];r=q.rand(4)
        if i<side:put(x,y,7+r[0]*13,4+r[1]*6,(3+r[2]*7)*(u>-7),q)                                # 岩棚とそのすそ
        else:k=1.6+r[0]**2*5;put(x,y,k*1.3,k,k*.8*((u>-22)|(r[1]<.22)),q)                        # 小石
    isr=rock>z+.15;z2=np.where(isr,rock,z);near=nd.gaussian_filter(isr*1.,(5,4));z2=np.where(~isr,z2+near*2.2,z2)
    return z2,isr,tone,np.where(isr,rock-z,0)
def shade(z,isr):                                          # 岩の面ごとの明るさ（平らな所＝1）
    gy,gx=np.gradient(z);nz=1/np.sqrt(gx**2+gy**2+1);d=np.clip((gx*.56-gy*.40+.72)*nz,0,1.1)/.72;return np.where(isr,.50+.55*d,1.),nz
def rockcol(col,isr,tone,l,z,nz,tint,base=118.,dust=.5):
    sv=(-(X*sa)+(J-b.J0)*ca)+z*1.7+(N(5,30,40,2)-.5)*9;band=np.floor((sv%13)/13*4).astype(int);v=base+tone+l*.42+np.array([10,-8,3,-14])[band]+RN*20
    c=v[...,None]*np.array(tint);k=(ss((nz-.80)*8)*ss((N(29,12,15,3)-.46)*6))[...,None]*dust;return np.where(isr[...,None],c*(1-k)+col*k,col)
def pool(col,PO,ok,rh,deep,k=(.115,.062,.050),mx=8.):      # 底が透ける潮だまり。返すのは色と、水の所
    dp=np.clip((PO-.35)*mx*1.5,0,mx)*ok-rh;pw=ok&(dp>.05);wet=np.clip(1-(.35-PO)/.42,0,1)*(PO<=.35);wet=np.round(wet*3)/3*nd.binary_dilation(pw,iterations=14)
    col=col*(1-wet*.26*(rh<=0))[...,None];dp=np.maximum(dp,0)[...,None];t=np.exp(-dp*np.array(k));w=col*np.array([.84,.93,.98])*t+np.array(deep)*(1-t)
    e1=np.abs(N(5,15,18,2)-N(29,17,20,2,3.));cau=np.clip(1-e1/.04,0,1)[...,None]*np.exp(-dp/7)*np.clip(dp/2,0,1);w=w*(1+.22*cau);edge=pw&~nd.binary_erosion(pw);w[edge]=w[edge]*1.06+3
    return np.where(pw[...,None],w,col),pw
BN=None
def prop(im,a,x,Y,w_,bury=3):                              # 小物：すそを砂に埋め、まだらの影を右の奥へ
    global BN
    if BN is None or BN.shape!=im.shape[:2]:yy,xx=np.mgrid[0:im.shape[0],0:W];BN=N(41,4,5,2,0.,xx+.5,((yy-M)%H)/H)-.5
    h=a.shape[0];y0,y1=int(max(0,Y-w_)),int(min(im.shape[0],Y+w_))
    if y1<=y0:return
    ys,xx=np.mgrid[y0:y1,0:W];r=np.hypot((xx-x-w_*.12)/(w_*.50),(ys-Y+h*.10+1)/(w_*.15+1))+BN[y0:y1]*.7;im[y0:y1]*=np.where(r<.8,.66,np.where(r<1.05,.84,1.))[...,None]
    a=a.copy();cu=np.arange(w_);al=a[...,3]>0;bot=np.where(al.any(0),h-1-np.argmax(al[::-1],0),0);cut=bot-np.where(bot>h*.62,bury*(.2+1.2*N(41,6,JH,2,x*.1,cu+.5,np.zeros(w_)+.2)),0);a[...,3]=np.where(np.arange(h)[:,None]>cut[None,:],0,a[...,3]);paste(im,a,x-w_/2,Y-h)
def blades(im,gm,lt,sea,groups,c0,c1):                     # 草：(種, 本数, 濃さの式(草の量, 株の濃さ), 長さの初め, 長さの幅) ごと
    A=[];HH=im.shape[0]
    for seed,n,dens,l0,l1 in groups:
        q=np.random.RandomState(seed);x=q.rand(n)*W;y=q.rand(n)*H;yi=(y+M).astype(int);xi=x.astype(int);cl=np.clip((N(41,9,18,2,2.,x,y/H)-.42)*4.5,0,1);k=(q.rand(n)<dens(gm[yi,xi],cl))&~sea[yi,xi];x,y,yi,xi=x[k],y[k],yi[k],xi[k];m=len(x)
        L=l0+q.rand(m)*l1;ln=(q.rand(m)-.42)*1.5;dr=np.clip(N(29,44,56,3,8.,x,y/H)*3-1.1+q.rand(m)*.45,0,1)[:,None];c=(np.array(c0)*(1-dr)+np.array(c1)*dr)*(.52+.72*lt[yi,xi])[:,None]*(.86+q.rand(m)*.28)[:,None]
        for w in(-1,0,1):
            for t in range(int(L.max())+1 if m else 0):
                f=t/L;py=np.round(y+M+w*H-t*.86).astype(int);px=np.round(x+ln*L*f*f*.9).astype(int);o=(f<=1)&(py>=0)&(py<HH)&(px>=0)&(px<W);A.append(np.column_stack([py[o],px[o],(y+w*H)[o],c[o]*(.66+.52*f[o])[:,None]]))
    A=np.vstack(A);A=A[np.argsort(A[:,2],kind='stable')];im[A[:,0].astype(int),A[:,1].astype(int)]=A[:,3:]
def flat(c,step=11.,size=3,keep=None):                               # 色の面をそろえる：細かなにじみを消し、明るさを段にする（2 章 4 面の水や岸と同じ、平らな面の見え方）
    from scipy import ndimage as nd
    m=np.dstack([nd.median_filter(c[...,i],size=size,mode='wrap') for i in range(3)]);v=m@np.array([.299,.587,.114]);q=np.round(v/step)*step;o=m*(q/np.maximum(v,1))[...,None]
    return o if keep is None else np.where(keep[...,None],c,o)
