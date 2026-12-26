# 昼の森の木（2026-12-26〜。tree.py の置き換え）。地面の草と同じ筆・同じ色・同じ日差しで描く＝描き手を 1 人にする
#   葉：①丸いかたまりを集めた立体に、左上から滑らかに光を当てる ②その明るさのまま、草と同じ細かい筆を重ねる（葉 1 枚ごとに明るさを散らさない＝モザイクにしない）
#   幹・根・倒木：黒い縁は使わず、丸みの陰と、薄い樹皮のすじだけ。すそは草と土で隠す
#   get(種類…)＝部品の絵（使い回す）／put＝貼る（SUN＝日の帯を当てる）／shade＝柔らかい影／foot＝足元の草／log＝倒木
import math,numpy as np
from scipy import ndimage as nd
LV=np.array([0,.22,.45,.70,1.])
LEAF=[np.array(p,float) for p in(((31,39,28),(49,59,35),(74,85,44),(102,110,57),(132,134,76)),((30,38,28),(47,57,35),(71,82,44),(99,106,56),(129,129,74)),((29,37,29),(44,54,36),(65,76,45),(90,98,55),(118,121,71)))]
WOOD=np.array([(34,29,24),(60,50,39),(90,76,58),(120,102,77),(150,130,100)],float)
MOSS=np.array([(34,38,25),(52,57,33),(72,78,42),(92,97,53),(113,115,67)],float)
SUN=None                                                             # 日の帯（画面と同じ大きさ・3 色）。面の側で入れる
SHN=None
def ramp(P,v):v=np.clip(v,0,1);return np.stack([np.interp(v,LV,P[:,i]) for i in range(3)],-1)
def noise(q,h,w,sy,sx):n=nd.gaussian_filter(q.rand(h,w),(sy,sx),mode='wrap');return (n-n.mean())/(n.std()+1e-6)
SHN=noise(np.random.RandomState(4),256,256,2.2,3.2)
def leaves(A,L,M,pal,q,dens=.24):                                    # 草と同じ細かい筆：明るさ L の所に、2〜4 ドットの葉先を重ねる
    h,w=L.shape;ys,xs=np.where(nd.binary_dilation(M,iterations=2));n=int(len(ys)*dens);j=q.randint(len(ys),size=n);Y,X=ys[j],xs[j]
    LL=nd.maximum_filter(np.where(M,L,0),5);v=np.where(M[Y,X],L[Y,X],LL[Y,X]*.75)+(q.rand(n)-.5)*.17;o=np.argsort(v+q.rand(n)*.25);SH=(((0,0),(0,1),(1,1),(1,2)),((0,0),(1,0),(1,-1),(2,-1)),((0,0),(0,1),(1,0),(1,1),(2,1)),((0,0),(1,0),(0,1)),((0,0),(0,-1),(1,-1),(1,-2)))
    C=ramp(pal,v)
    for i in o:
        s=SH[q.randint(5)]
        for k,(a,b) in enumerate(s):
            y,x=Y[i]+a,X[i]+b
            if 0<=y<h and 0<=x<w:A[y,x]=(*(C[i]*(1.12 if k==0 else .98 if k<3 else .86)),255.)
        y,x=Y[i]+2,X[i]+s[-1][1]
        if 0<=y<h and 0<=x<w and A[y,x,3]:A[y,x,:3]*=.78
def crown(sd,c,flat=.80,hue=None,low=0.):                            # 葉の屋根：かたまり（玉）の集まり。上から見下ろす
    q=np.random.RandomState(sd);pal=LEAF[(0,1,0,2,1)[sd%5] if hue is None else hue];S=int(c*2.9)+16;o=S/2;Y,X=np.mgrid[0:S,0:S]+.5;wx,wy=noise(q,S,S,2,2)*1.7+noise(q,S,S,6,6)*c*.055,noise(q,S,S,2,2)*1.5+noise(q,S,S,6,6)*c*.055;x_,y_=X+wx-o,(Y+wy-o)/flat
    P=[(-c*.10,-c*.12,c*.34),(c*.16,-c*.02,c*.30)];n1=max(6,int(6+c/9))
    for ring,(rd,rr,m) in enumerate(((.44,.29,n1),(.76,.25,n1+6))):
        for i in range(m):a=2*math.pi*(i+q.rand()*.55)/m;d=c*(rd+(q.rand()-.5)*.26);P.append((math.cos(a)*d,math.sin(a)*d,c*rr*(.62+.72*q.rand())))
    H=np.full((S,S),-1e9);NX=np.zeros((S,S));NY=np.zeros((S,S))
    for a,b,r in P:
        d2=(x_-a)**2+(y_-b)**2;z0=math.sqrt(max(0,1-(a*a+b*b)/(c*c*1.05)))*c*.62+b*.30;z=np.where(d2<r*r,z0+np.sqrt(np.maximum(r*r-d2,0))*.95,-1e9);k=z>H;H=np.where(k,z,H);NX=np.where(k,(x_-a)/r,NX);NY=np.where(k,(y_-b)/r,NY)
    M=H>-1e8;dx,dy=x_/c,y_/c;nx,ny=NX*.50+dx*.52,NY*.56+dy*.52;nz=np.sqrt(np.clip(1-nx**2-ny**2,.02,1));L=np.clip(-.50*nx-.58*ny+.62*nz,0,1);Hf=np.where(M,H,np.where(M,H,0).min());occ=np.clip((nd.gaussian_filter(Hf,c*.075+1.2)-Hf)*.075,0,.42)*M
    L=np.clip(.04+.90*L+noise(q,S,S,2.4,2.8)*.045-occ-low*.18-.16*np.clip(dy,0,1),0.02,1);L=nd.gaussian_filter(np.where(M,L,.1),.8);A=np.zeros((S,S,4));A[M]=np.c_[ramp(pal,L[M]-.10),np.full(M.sum(),255.)];leaves(A,L,M,pal,q)
    return A,o,o+c*flat*.85
def _h(i,j,sd):v=np.sin(i*127.1+j*311.7+sd*74.7)*43758.5453;return v-np.floor(v)
def bark(w,t,r,sd,n=None):                                           # 樹皮：形のある割れ目。w＝幅の位置（-1〜1）、t＝長さの位置。明るさの増減を返す
    n=n or max(4,round(r*.44));s=(np.arcsin(np.clip(w,-1,1))/math.pi+.5)*n+.30*np.sin(t*.10+sd)+.16*np.sin(t*.27+sd*2.3+w*2);i=np.floor(s);f=s-i      # 縦の盛り上がり（丸いので端ほど細い）
    l=11+10*_h(i,0,sd);k=t/l+_h(i,1,sd)*3+f*.35;j=np.floor(k);g=(k-j)*l;c=_h(i,j,sd)                                                          # 盛り上がりは、所々で横に割れて板になる
    d=(c-.5)*.14+np.where(f<.52,.10,-.05);d=np.where(f>.80,-.15,d);d=np.where(f<.20,-.34,d);cut=(c>.30)&(f>=.20);d=np.where(cut&(g<1.1),-.27,d);return np.where(cut&(g>=1.1)&(g<2.2),d+.10,d)
def tone(L,n=7):return (np.floor(np.clip(L,0,.999)*n)+.5)/n           # 段の色：ぼかさない
def _tube(A,P,r0,r1,q,lt=0.):                                        # 丸い木：根・枝。丸みの陰だけ（縁は描かない）
    P=np.array(P,float);D=np.r_[0,np.cumsum(np.hypot(*np.diff(P,axis=0).T))];n=int(D[-1]*1.5)+2;t=np.linspace(0,D[-1],n);h,w=A.shape[:2]
    px,py=np.interp(t,D,P[:,0]),np.interp(t,D,P[:,1]);tx,ty=np.gradient(px),np.gradient(py);tn=np.hypot(tx,ty)+1e-6;tx,ty=tx/tn,ty/tn;sd=r0*3.7+P[-1][0]
    for a,b,f,ux,uy in zip(px,py,t/D[-1],tx,ty):
        r=max(.7,r0+(r1-r0)*f);y0,y1,x0,x1=max(0,int(b-r)),min(h,int(b+r)+2),max(0,int(a-r)),min(w,int(a+r)+2)
        if y1<=y0 or x1<=x0:continue
        Y,X=np.mgrid[y0:y1,x0:x1]+.5;u,v=(X-a)/r,(Y-b)/r;m=u*u+v*v<1;ac=np.clip(-u*uy+v*ux,-1,1);L=.52-.20*u-.36*v+lt+(bark(ac,np.full(u.shape,f*D[-1]),r,sd,3)*.8 if r>2 else 0);L=np.where((v>.45)&(u*u+v*v>.55),L-.16,L);L=tone(L);A[y0:y1,x0:x1][m]=np.c_[ramp(WOOD,L[m]),np.full(m.sum(),255.)]
def trunk(sd,r,h,claw=0,snag=False):
    q=np.random.RandomState(sd);W=int(r*9)+20;H=int(h+r*3.4)+18;A=np.zeros((H,W,4));x0=W/2;y0=int(h)+8;lean=(q.rand()-.5)*.12
    for a in sorted([v+(q.rand()-.5)*.3 for v in(-.15,.45,1.0,1.6,2.2,2.75,3.3)],key=math.sin):
        l=r*(2.0+q.rand()*1.5);c,s=math.cos(a),math.sin(a);b=a+(q.rand()-.5)*.7;_tube(A,[(x0+c*r*.35,y0-r*1.2),(x0+c*r*1.0,y0-r*.25+s*r*.30),(x0+c*r*.95+math.cos(b)*l*.45,y0-r*.05+s*r*.35+math.sin(b)*l*.26),(x0+c*l*1.15,y0+s*l*.66)],r*.50,.8,q,-.10*c-.04)
    top=nd.gaussian_filter1d(q.rand(W),1.)*22;top=np.maximum(top-top.min(),0);Y,X=np.mgrid[0:H,0:W]+.5;t=y0-Y;f=t/h;rr=r*(1-.18*f)*(1+.75*np.exp(-np.maximum(t,0)/(r*.75)));cx=x0+lean*t+np.sin(t*.06+sd)*.8;u=(X-cx)/rr;m=(np.abs(u)<1)&(t>-r*.42*np.sqrt(np.clip(1-u*u,0,1))-1)&(Y>(4 if not snag else 0))
    if snag:m&=t<h-14+top[None,:]
    g=bark(u,t,r,sd);L=.67-.24*u-.26*np.clip(np.abs(u)-.55,0,1)+g-.10*np.exp(-np.maximum(t,0)/(r*.5));L=tone(L);A[m]=np.c_[ramp(WOOD,L[m]),np.full(m.sum(),255.)]
    ms=(noise(q,H,W,3.,3.)+1.1*np.exp(-np.maximum(t,0)/(h*.30+4))-.35*u)>1.75;k=ms&(A[...,3]>0);A[k,:3]=ramp(MOSS,(L if True else 0)[k]+(q.rand(k.sum())-.5)*.12)                                                              # 苔：根元と日陰側にまとまって付く
    if snag:                                                         # 折れ口：裂けた木肌。明るさは控えめ
        for x in range(W):
            y=np.where(m[:,x])[0]
            if len(y):
                for k_ in range(int(4+top[x]*.45)):
                    if y[0]+k_<H and m[y[0]+k_,x]:A[y[0]+k_,x,:3]=ramp(WOOD,.92-.05*k_-.25*u[y[0]+k_,x]+(.0 if x%3 else -.22))*np.array([1.04,1.,.92])
    for i in range(claw):                                            # 爪跡：薄く浅い 3 本
        for k_ in range(3):
            for j in range((8,12,9)[k_]):
                x,y=int(x0-r*.4+k_*3+j*.3),int(y0-h*.34-j+(2,0,2)[k_])
                if A[y,x,3]:A[y,x,:3]=A[y,x,:3]*.55+np.array([150,130,100])*.45
    return A,x0,y0
def _over(A,ax,ay,B,bx,by):
    l,t=max(ax,bx),max(ay,by);r=max(A.shape[1]-ax,B.shape[1]-bx);b=max(A.shape[0]-ay,B.shape[0]-by);O=np.zeros((int(t+b)+1,int(l+r)+1,4))
    for I,x,y in((A,ax,ay),(B,bx,by)):j,i=int(t-y),int(l-x);s=O[j:j+I.shape[0],i:i+I.shape[1]];m=I[...,3]>0;s[m]=I[m]
    return O,l,t
def tree(sd,r,h,c,cs=0,claw=0):                                      # 見下ろすので、葉の屋根が幹の上半分を隠す
    h=h*.66;T,x,y=trunk(sd,r,h,claw);C,cx,cy=crown(sd+5,c);t=y-np.arange(T.shape[0]);e=np.clip((t-(h*.20))/(h*.45),0,1)[:,None];k=T[...,3]>0;T[...,:3]*=(1-.52*e)[...,None];O,l,t_=_over(T,x,y,C,cx-cs,cy+h-c*.34);K=C.copy();K[...,:3]=0;Z=T*0;CROWN[id(O)]=_over(Z,x,y,K,cx-cs,cy+h-c*.34)[0][...,3]>0;return O,l,t_
def bush(sd,c):C,x,y=crown(sd,c,.66,low=.4);return C,x,y
OVER=None;CROWN={}                                                    # OVER＝頭の上に来る所の印（敵・自機・武器より手前に出す。面のスクリプトが np.zeros を入れると付ける）
def save_over(im,M,H,path):                                          # 印の所だけの絵を書き出す
    from PIL import Image
    o=np.dstack([np.clip(im,0,255),OVER*255.])[M:M+H];o[OVER[M:M+H]==0]=0;Image.fromarray(np.round(o).astype('uint8')).save(path)
def put(im,S,x,Y,k=1.):
    A,ax,ay=S;H,W=im.shape[:2];x0,y0=int(x-ax),int(Y-ay);a,b,c,d=max(0,y0),min(H,y0+A.shape[0]),max(0,x0),min(W,x0+A.shape[1])
    if b<=a or d<=c:return
    s=A[a-y0:b-y0,c-x0:d-x0];m=s[...,3]>0;g=1. if SUN is None else SUN[a:b,c:d][m];im[a:b,c:d][m]=np.minimum(s[...,:3][m]*np.asarray(k)*g,255)
    if OVER is not None:q=CROWN.get(id(A));OVER[a:b,c:d][m]=False if q is None else q[a-y0:b-y0,c-x0:d-x0][m]
_C={}
def get(kind,sd,r,h,c,cs=0,claw=0):
    k=(kind,sd%13,round(r),round(h/4)*4,round(c/3)*3,cs,claw)
    if k not in _C:_C[k]=trunk(k[1],k[2],k[3],snag=True) if kind=='snag' else bush(k[1]+50,max(9,k[4])) if kind=='bush' else tree(k[1]+7,k[2],k[3],k[4],cs,claw)
    return _C[k]
def foot(im,x,Y,r,q,light):                                          # 足元：土が盛り上がり、草が根の間から出て、すその線を消す
    H,W=im.shape[:2]
    for k in range(int(r*3.5)):
        a=q.rand()*2*math.pi;d=.55+q.rand()*.9;px=x+math.cos(a)*r*2.1*d;py=Y+math.sin(a)*r*.95*d+1
        if math.sin(a)<-.1 and abs(math.cos(a))<.6:continue
        l=3+int(q.rand()**1.5*6);w=(q.rand()-.5)*.8;v=.30+q.rand()*.42
        for t in range(l):
            i,j=int(py-t),int(px+w*t*t/l)
            if 0<=i<H and 0<=j<W:g=1. if SUN is None else SUN[i,j];im[i,j]=ramp(LEAF[0],np.array(v+.22*t/l))*g
def shade(im,x,Y,rx,ry,k=.62):                                       # 影：ふちが葉の形に溶ける
    H,W=im.shape[:2];rx,ry=rx*1.25,ry*1.25;a,b,c,d=max(0,int(Y-ry)),min(H,int(Y+ry)+1),max(0,int(x-rx)),min(W,int(x+rx)+1)
    if b<=a or d<=c:return
    Yy,Xx=np.mgrid[a:b,c:d];n=SHN[Yy%SHN.shape[0],Xx%256]*.09;e=np.hypot((Xx-x)/rx,(Yy-Y)/ry)+n;im[a:b,c:d]*=(1-(1-k)*np.clip((1.02-e)*2.2,0,1))[...,None]
def log(im,x,Y,a,L,r,sd,moss=.5,k=1.):                                # 倒木：丸みの陰と、木目に沿う薄いすじ。半分土に埋まる
    q=np.random.RandomState(sd);H,W=im.shape[:2];c,s=math.cos(a),math.sin(a);n=(s,-c) if c>0 else (-s,c);p=int(r*4)+8;y0,x0=int(min(Y,Y+s*L)-p),int(min(x,x+c*L)-p);h,w=int(abs(s*L)+p*2),int(abs(c*L)+p*2);A=np.zeros((h,w,4));Yy,Xx=np.mgrid[0:h,0:w]+.5;bx,by=x-x0,Y-r*.6-y0
    shade(im,x+c*L*.5+r*.8,Y+s*L*.5+r*.35,abs(c*L)*.5+r*1.4,abs(s*L)*.5+r*1.1,.52)
    up=-1 if c>0 else 1
    for f,o,l,rr in((.40,1.1,2.0,.30),(.66,.8,2.9,.34),(.86,.95,1.7,.24)):px,py=bx+c*L*f,by+s*L*f;_tube(A,[(px,py),(px+math.cos(a+up*o)*l*r*.55,py+math.sin(a+up*o)*l*r*.55),(px+math.cos(a+up*o*.6)*l*r,py+math.sin(a+up*o*.6)*l*r)],r*rr,r*.10,q,.06)
    dx,dy=Xx-bx,Yy-by;u=dx*c+dy*s;v=dx*n[0]+dy*n[1];t=np.clip(u/L,0,1);R=r*(1-.26*t)*(1+.05*np.sin(u*.11+sd));w_=v/R;ui=np.clip(u.astype(int),0,int(L)+20);wi=np.clip(((w_+1)*r).astype(int),0,int(r*2)+1)
    G=noise(q,int(r*2)+2,int(L)+21,.8,7)*.10+noise(q,int(r*2)+2,int(L)+21,1.5,16)*.085;br=noise(q,1,int(r*2)+2,0,1.2)[0]*r*.28;b0=np.abs(noise(q,1,int(r*2)+2,0,1.4)[0])*r*.34;m=(np.abs(w_)<1)&(u>b0[wi])&(u<L-np.abs(br[wi]))
    l_=tone(.52+.34*w_-.14*np.clip(-w_-.35,0,1)*2+bark(w_,u,r,sd));A[m]=np.c_[ramp(WOOD,l_[m]),np.full(m.sum(),255.)]
    e=m&((u>L-np.abs(br[wi])-r*.55)|(u<b0[wi]+r*.50));A[e,:3]=ramp(WOOD,l_[e]+.05+.10*np.sin(v[e]*2.1))*np.array([1.,.98,.94])                                  # 折れ口
    N_=noise(q,h,w,2.6,3.6)+w_*.9+noise(q,h,w,9,11)*.7;mm=m&(N_>1.75-moss*.55)&(w_>-.35);A[mm,:3]=A[mm,:3]*.25+ramp(MOSS,l_[mm]-.04+(q.rand(mm.sum())-.5)*.22)*.75                                       # 苔：上の面にまとまって乗る
    put(im,(A,0,0),x0,y0,k)
    GR=[(q.rand(),.4+q.rand()) for _ in range(int(L/9))]                       # 草は株ごとに集まる（等間隔に並べると櫛に見える）
    for i in range(int(L*1.7)):                                      # 前の草と土：すその線を消す
        f0,hh=GR[q.randint(len(GR))];f=f0+(q.rand()+q.rand()-1)*7/L;px,py=x+c*L*f+(q.rand()-.5)*2,Y+s*L*f+r*(.30+.35*q.rand())*(1-.2*f);l=2+int(q.rand()**1.3*8*hh);b=(q.rand()-.5)*1.3+(f-f0)*L*.10;vv=.26+q.rand()*.40
        for j in range(l):
            i_,j_=int(py-j),int(px+b*j*j/l)
            if 0<=i_<H and 0<=j_<W:g=1. if SUN is None else SUN[i_,j_];im[i_,j_]=ramp(LEAF[0],np.array(vv+.2*j/l))*g
