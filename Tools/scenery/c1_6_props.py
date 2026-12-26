# 1 章 6 面「市の立つ広場」の物：屋台・井戸・樽・箱・長椅子。立体から起こさず、4・5 面の木や石積みと同じ筆（段の色・木目のすじ）で平たく描く
#   どれも (絵, 足元の x, 足元の y) を返す。softtree.put で貼る
import math,numpy as np
from scipy import ndimage as nd
import softtree as T_
WOOD=T_.WOOD*np.array([1.10,.98,.82]);STONE=np.array([(44,42,38),(76,73,66),(112,108,96),(146,141,124),(178,172,150)],float);IN=np.array([50,40,35.])
pal=lambda c:np.array([np.array(c)*k*t for k,t in((.40,(.96,.94,1.12)),(.60,(.98,.96,1.06)),(.80,(1,1,1)),(.98,(1,1,1)),(1.12,(1.02,1.,.96)))])
OCHRE,INDIGO,FERN,LINEN=[pal(c) for c in((180,142,84),(98,112,124),(118,126,86),(198,184,152))]
def px(A,x,y,c):
    x,y=int(round(x)),int(round(y))
    if 0<=y<A.shape[0] and 0<=x<A.shape[1]:A[y,x]=(*np.asarray(c)[:3],255.)
def edge(A,k=.58):                                                     # 縁：右と下だけ濃く、左上は弱く。黒い線で囲まない
    a=A[...,3]>0;P=np.pad(a,1);lo=a&~(P[2:,1:-1]&P[1:-1,2:]);hi=a&~(P[:-2,1:-1]&P[1:-1,:-2])&~lo;A[lo,:3]*=k;A[hi,:3]*=.80;return A
def plank(A,x0,x1,y0,y1,q,w=8,L=.52,skew=0.):                          # 縦の板の並び。板ごとに少し色が違い、木目のすじが入る
    x=x0;b=.5
    for X in range(int(x0),int(x1)):
        if X>=x:x+=w*(.75+q.rand()*.5);b=L+(q.rand()-.5)*.16;cut=int(q.rand()*2.4);e=X
        for Y in range(int(y0+skew*(X-x0)+(cut if X>x0 else 0)*.5),int(y1+skew*(X-x0))):
            v=b-(.24 if X==e and X>x0 else 0)+(.07 if (X*7+Y//5*3)%6==0 else 0)-(.10 if (X*5+Y//4)%9==0 else 0);px(A,X,Y,T_.ramp(WOOD,T_.tone(np.array(v),7)))
def fruit(A,x,y,r,c,q):
    c=np.array(c)*(.92+.16*q.rand())
    for b in range(-r,r+1):
        for a in range(-r,r+1):
            if a*a+b*b<=r*r+1:px(A,x+a,y+b,c*(1.16 if a+b<=-r else .66 if a+b>=r else .92))
GOODS=dict(pear=((190,160,86),2),bread=((178,132,80),2),veg=((112,128,72),3),pot=((150,108,78),3))
def goods(A,k,x,y,q):
    if k=='roll':
        for i,p in enumerate((INDIGO,LINEN,FERN,OCHRE)):
            for a in range(3):
                for b in range(5+(i%2)):px(A,x-7+i*4+a,y-b,p[(3,2,1)[a]])
        return
    c,r=GOODS[k]
    if k!='pot':                                                       # 浅い籠
        for a in range(-8,9):
            for b in range(4):
                if abs(a)<=8-b*.6:px(A,x+a,y-b,T_.ramp(WOOD,np.array(.58 if (a//2+b)%2 else .40)))
        y-=4
    for a,b in ((-5,0),(0,0),(5,0),(-3,-3),(2,-3)) if r==2 else ((-5,0),(4,0),(-1,-2)):fruit(A,x+a,y+b,r,c,q)
    if k=='pot':[[px(A,x+a+d,y+b-r-1,np.array(c)*(.55 if d else .8)) for d in(-1,0,1)] for a,b in((-5,0),(4,0),(-1,-2))]
def roof(A,cx,y0,y1,w0,w1,ca,cb,q,n=9,drop=lambda t:0.,patch=None):     # 布の屋根：縞は手描きの幅、しわは縦の短いすじ、すそは波
    fd=T_.noise(q,1,140,0,1.6)[0];wv=T_.noise(q,1,140,0,7)[0]
    for X in range(int(cx-w1),int(cx+w1)+1):
        t=(X-cx+w1)/(2*w1);top=y0+drop(t)+wv[X%140]*.5;bot=y1+drop(t)+2.6*math.sin(math.pi*t)+wv[(X+40)%140]*.7
        for Y in range(int(top),int(bot)+8):
            f=(Y-top)/(bot-top);hw=w0+(w1-w0)*min(1,f);u=(X-cx)/hw
            if abs(u)>1:continue
            s=(u+1)/2*n;i=int(min(n-1,s));g=s-i;hem=Y>bot
            if hem and Y>bot+3.2+3.4*math.sin(math.pi*g)**.6:continue
            P=ca if i%2==0 else cb
            if patch and patch[0]<t<patch[1] and patch[2]<f<patch[3]:P=P*np.array([.80,.82,.88]);f=f+.0
            L=.80-.20*min(1,max(0,f))+.10*(fd[(X+int(f*5))%140]>.75)-.13*(fd[(X+int(f*4))%140]<-.85)-(.06 if g>.82 else 0)
            if f<.07:L=.95
            if hem:L=.44-.05*(g>.6)
            if 0<=Y-bot<1:L=.24
            px(A,X,Y,T_.ramp(P,T_.tone(np.array(L),7)))
def stall(sd,ca,cb,kinds,lamp=False,patch=None,fallen=False):
    q=np.random.RandomState(sd);A=np.zeros((92,108,4));cx,g=54,82
    for x in(18,90):
        if not(fallen and x>50):T_._tube(A,[(x,38),(x+(q.rand()-.5),62),(x,g)],1.9,2.1,q)
    x1=88 if not fallen else 62
    if not fallen:A[44:62,20:89]=(*IN,255.);A[44:47,20:89,:3]*=.8
    else:A[48:62,20:62]=(*IN,255.)
    plank(A,17,x1+3,64,79,q,8,.40);[px(A,X,64,T_.ramp(WOOD,np.array(.16))) for X in range(17,int(x1)+3)]
    for X in range(15,int(x1)+5):
        for Y in range(60,64):px(A,X,Y,T_.ramp(WOOD,T_.tone(np.array(.74-.10*(Y>62)-.12*((X*3+Y)%13==0)),7)))
    n=len(kinds)
    for i,k in enumerate(kinds):
        if k:goods(A,k,29+i*(x1-42)/max(1,n-1),60,q)
    if fallen:
        T_._tube(A,[(70,86),(98,80)],2.,1.7,q);roof(A,cx+1,20,42,40,44,ca,cb,q,9,lambda t:36*max(0,t-.12)**1.15);return edge(A),cx,g
    roof(A,cx,15,42,39,44,ca,cb,q,9,patch=patch)
    if lamp:
        for Y in range(48,53):px(A,84,Y,(60,46,36))
        for Y in range(53,62):
            for X in range(80,89):px(A,X,Y,(70,54,40) if Y in(53,61) or X in(80,88) else (250,216,146) if 82<X<86 and Y>55 else (222,162,84))
    A=edge(A);T_.CROWN[id(A)]=np.pad((A[:50,...,3]>0),((0,42),(0,0)));return A,cx,g
def stn(sd,r):                                                         # 5 面の石積みと同じ石
    S=int(r*3)+6;Y_,X_=np.mgrid[0:S,0:S]+.5;c_=S/2;x,y=(X_-c_)/r,(Y_-c_)/(r*.74);a=np.arctan2(y,x);d=np.hypot(x,y)*(1+.09*np.sin(a*3+sd)+.06*np.sin(a*5+sd*2));m=d<1;L=.56-.26*x-.36*y+T_.SHN[(Y_.astype(int)+sd*9)%256,(X_.astype(int)+sd*5)%256]*.05;L=np.where(d>.84,L-.20,L);A=np.zeros((S,S,4));A[m]=np.c_[T_.ramp(STONE,T_.tone(L[m],6)),np.full(m.sum(),255.)];return A,c_,c_+r*.6
STN=[stn(i,4.2+(i%5)*.8) for i in range(20)]
def lay(A,sp,x,Y,k=1.):
    B,ax,ay=sp;x0,y0=int(x-ax),int(Y-ay)
    for j in range(B.shape[0]):
        for i in range(B.shape[1]):
            if B[j,i,3] and 0<=y0+j<A.shape[0] and 0<=x0+i<A.shape[1]:A[y0+j,x0+i]=(*(B[j,i,:3]*k),255.)
BIG=[stn(40+i,6.4+(i%4)*.7) for i in range(12)]
def well():                                                            # 右へ傾いた井戸：石は石積みと同じ筆、柱は木と同じ筆
    q=np.random.RandomState(6);A=np.zeros((124,128,4));cx,cy=60,90;tl=.13;Y_,X_=np.mgrid[0:124,0:128]+.5;dy=(X_-cx)*tl
    for i in range(10):a=math.pi*(1.0+i/9);lay(A,BIG[q.randint(12)],cx+math.cos(a)*30,cy-7+math.sin(a)*13+math.cos(a)*4,.80)
    m=((X_-cx)/26)**2+((Y_-cy+4-dy)/11.5)**2<1;A[m]=(34,36,40,255.);w=m&(((X_-cx+2)/20)**2+((Y_-cy-1-dy)/6)**2<1);A[w]=(46,56,60,255.)
    up=np.zeros_like(A)
    for s in(-1,1):b=cx+s*30;T_._tube(up,[(b,cy+s*4+2),(b+3,cy-22+s*4),(b+6,cy-44+s*5)],2.8,2.5,q,.08)
    T_._tube(up,[(cx-26,cy-27),(cx+42,cy-18)],2.4,2.4,q,.10)
    for i in range(14):
        for y in range(-5,6):px(up,cx+1+i,cy-23+i*.13+y,np.array([166,144,102.])*(1.06 if y<-2 else .86 if y<3 else .60)*(.80 if (i+y//4)%3==0 else 1.))
    for y in range(int(cy-18),int(cy-1)):px(up,cx+8,y,(170,148,106));px(up,cx+9,y,(110,92,66))
    m=up[...,3]>0;A[m]=up[m]
    for row in range(3):
        for i in range(10):
            a=math.pi*(-.03+1.06*(i+.5*(row%2))/9.5)
            if row==2 and i in(5,6):continue                            # 欠けた所
            lay(A,BIG[q.randint(12)],cx+math.cos(a)*31,cy+math.sin(a)*14+math.cos(a)*4+13-row*7,(.74,.90,1.04)[row])
    B=np.zeros_like(A);y0=18;plank(B,cx-38,cx+50,y0,y0+27,q,10,.60,tl);h=int(cx+24);k=(X_>h)&(X_<h+6)&(Y_>y0+tl*(X_-cx+38)+7);B[k]=0                        # 板の屋根。1 枚が短く折れている
    for X in range(int(cx-39),int(cx+51)):
        y=y0+tl*(X-cx+38)
        for k in range(4):px(B,X,y+k-1,T_.ramp(WOOD,np.array((.24,.90,.80,.34)[k])))
        for k in range(2):
            if B[min(123,int(y+26-k)),X,3]:px(B,X,y+26-k,T_.ramp(WOOD,np.array((.14,.34)[k])))
    m=B[...,3]>0;sh=np.roll(m,5,0)&(A[...,3]>0)&~m;A[sh,:3]*=.62;A[m]=B[m];A=edge(A);C=np.zeros(m.shape,bool);C[m]=True;T_.CROWN[id(A)]=C;return A,cx,cy+22
def barrel(sd,open_=False):
    q=np.random.RandomState(sd);A=np.zeros((30,24,4));x=12
    for Y in range(5,27):
        w=7.2+1.5*math.sin(math.pi*(Y-5)/21)
        for X in range(int(x-w),int(x+w)+1):
            if Y>23.5+3*math.sqrt(max(0,1-((X-x)/w)**2)):continue
            v=.60-.24*(X-x)/w-(.16 if (X-x+20)%4==0 else 0);v=.20 if Y in(10,11,19,20) else v;px(A,X,Y,T_.ramp(WOOD,T_.tone(np.array(v),7)))
    Y_,X_=np.mgrid[0:30,0:24];d=((X_-x)/7.4)**2+((Y_-5.5)/3.)**2;m=d<1;A[m]=np.c_[T_.ramp(WOOD,np.where(d>.6,.80,.12 if open_ else .62)[m]),np.full(m.sum(),255.)];return edge(A),12,25
def crate(sd,k=None):
    q=np.random.RandomState(sd);A=np.zeros((30,32,4))
    for Y in range(12,26):
        for X in range(4,28):v=.52-(.26 if (Y-12)%5==4 else 0)+(.10 if (Y-12)%5==0 else 0)+(.08 if X in(4,5,26,27) else 0);px(A,X,Y,T_.ramp(WOOD,T_.tone(np.array(v),7)))
    for Y in range(7,12):
        for X in range(5,27):px(A,X,Y,T_.ramp(WOOD,np.array(.70 if (Y-7)%3 else .46)) if not k else IN)
    if k:
        c,r=GOODS[k]
        for a,b in((8,9),(13,8),(18,9),(23,8),(10,11),(15,11),(20,11)):fruit(A,a,b,2,c,q)
    return edge(A),16,24
def bench(sd,over=False):
    q=np.random.RandomState(sd);A=np.zeros((34,56,4));t=(lambda x:-.10*(x-28)) if not over else (lambda x:.20*(x-28))
    if not over:
        for x in(10,45):T_._tube(A,[(x,15+t(x)),(x,25+t(x))],1.9,1.7,q)
        for X in range(5,51):
            for Y in range(9):px(A,X,9+t(X)+Y,T_.ramp(WOOD,T_.tone(np.array((.74 if Y<6 else .34)-.14*(Y==3)-.08*((X+Y*9)%23<2)),7)))
    else:                                                              # 横倒し：座る板の面がこちらを向き、脚が上へ出る
        for x in(12,43):T_._tube(A,[(x,14+t(x)),(x+3,4+t(x))],1.7,1.5,q)
        for X in range(5,51):
            for Y in range(10):px(A,X,13+t(X)+Y,T_.ramp(WOOD,T_.tone(np.array((.80 if Y<2 else .52)-.26*(Y==6)-.10*((X*3+Y*2)%11==0)),7)))
    return edge(A,.6),28,24
def bucket():
    A=np.zeros((18,24,4))
    for X in range(3,19):
        w=4.5+(X-3)*.14
        for Y in range(int(9-w),int(9+w)+1):px(A,X,Y,T_.ramp(WOOD,np.array(.20 if X in(6,14) else .66-.05*(Y-9)-(.14 if (Y%3)==0 else 0))))
    Y_,X_=np.mgrid[0:18,0:24];m=((X_-18.5)/2.6)**2+((Y_-9)/6.6)**2<1;A[m]=(*(IN),255.);return edge(A),11,14
