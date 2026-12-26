# 木の部品（2 章 4 面の見張り台の木を手本にした描き方）。葉は 1 枚ずつ形のある葉を重ね、幹は暗い縁取りと 5 段の色で描く
#   ぼかし・ノイズの色むらは使わない（モザイクに見えるため）。絵は小さな透明の絵（スプライト）で返す＝(画像 h×w×4, 足元の x, 足元の y)
#   crown(乱数の種, 広がり)＝葉の茂み／trunk(種, 太さ, 高さ)＝幹と根／tree(…)＝両方／bush(…)＝低い茂み／put(im, 絵, x, y, 明るさ)
import math,numpy as np
LEAF=[np.array(p,float) for p in(                                    # 暗い → 明るい（縁, 影, 中, 明, 日の当たる葉先）
 ((27,32,26),(46,54,34),(74,80,42),(110,110,56),(146,142,78)),       # 黄みの緑
 ((25,32,27),(40,53,35),(63,78,44),(92,106,57),(126,134,76)),        # 緑
 ((24,31,28),(37,50,38),(57,72,48),(82,97,61),(112,123,77)))]       # 深い緑
BARK=np.array([(30,25,22),(56,45,36),(84,68,51),(112,92,68),(142,118,86)],float)
MOSS=np.array([(30,34,24),(50,58,32),(76,86,42),(104,110,56),(130,132,72)],float)
def _leaf(a,l,w):                                                    # 1 枚の葉：a の向きに先がとがる。1=縁 2=暗い半分 3=明るい半分
    R=int(l)+2;Y,X=np.mgrid[-R:R+1,-R:R+1];c,s=math.cos(a),math.sin(a);u=(X*c+Y*s)/l;v=(-X*s+Y*c);f=np.where((u>-.35)&(u<1),np.sin(np.clip((u+.35)/1.35,0,1)**.72*math.pi)**.8*w,-1)
    k=np.zeros(X.shape,int);k[np.abs(v)<f+.95]=1;b=np.abs(v)<f;side=-(X*.5+Y*.85)+0*v;k[b]=np.where((v*(1 if (-s*.5-c*.85)*-1>0 else -1))[b]>.1,3,2);return k,R
_L={}
def leaf(i,l):
    if(i,l)not in _L:_L[i,l]=_leaf(i*math.pi/12,l,l*.46)
    return _L[i,l]
def _clump(A,cx,cy,r,pal,q,base,l):                                  # 葉のかたまり 1 つ：下・外の葉から順に、上の葉を重ねる
    h,w=A.shape[:2];Y,X=np.mgrid[0:h,0:w];an=np.arctan2(Y-cy,X-cx);m=np.hypot(X+.5-cx,(Y+.5-cy)/.80)<r*(.90+.07*np.sin(an*5+q.rand()*6));A[m]=(*pal[0],255.)
    P=[];n=int(r*r*4.0/(l*l))
    for i in range(n):
        t=(i+.5)/n;d=math.sqrt(t);a=i*2.39996+q.rand()*.5;P.append((math.cos(a)*d,math.sin(a)*d))
    P.sort(key=lambda p:-p[1]-abs(p[0])*.25)
    for u,v in P:
        x,y=int(round(cx+u*r*.93)),int(round(cy+v*r*.93*.80));o=math.atan2(v*.8+.55,u*1.25)+(q.rand()-.5)*.7;k,R=leaf(int(round(o/(math.pi/12)))%24,l+int(q.rand()*2))
        t=base+3.55-2.5*math.hypot(u+.28,v+.34)**1.25+(q.rand()-.5)*.55;t=int(np.clip(round(t),0,3))
        y0,x0=y-R,x-R
        if y0<0 or x0<0 or y0+k.shape[0]>h or x0+k.shape[1]>w:continue
        s=A[y0:y0+k.shape[0],x0:x0+k.shape[1]]
        for c,p in((1,pal[max(0,t-1)]),(2,pal[t]),(3,pal[t+1])):s[k==c]=(*p,255.)
def crown(sd,c,flat=.72,l=5,hue=None,n=None):                         # 茂み：大きなかたまりが奥から手前へ重なる
    q=np.random.RandomState(sd);pal=LEAF[(0,1,0,2,1)[sd%5] if hue is None else hue];S=int(c*2.7)+16;A=np.zeros((S,S,4));o=S/2;n=n or max(4,int(c/6.5));C=[]
    for i in range(n):
        a=2*math.pi*(i+q.rand()*.6)/n;d=c*(.54+.14*q.rand());C.append((math.cos(a)*d,math.sin(a)*d*flat,c*(.39+.13*q.rand())))
    C.append((-c*.05,-c*.20,c*.46));C.sort(key=lambda k:k[1])
    for x,y,r in C:_clump(A,o+x,o+y,r,pal,q,-(y/c)*.95-(x/c)*.55-.25,l)
    return A,o,o+c*flat*.9
def _line(A,P,r0,r1,pal,lt=2.):                                      # 根・枝：縁取りのある先細り
    L=np.r_[0,np.cumsum(np.hypot(*np.diff(np.array(P,float),axis=0).T))];n=int(L[-1])+1;t=np.linspace(0,L[-1],n*2);px=np.interp(t,L,[p[0] for p in P]);py=np.interp(t,L,[p[1] for p in P]);h,w=A.shape[:2];Y,X=np.mgrid[0:h,0:w];B=np.full((h,w),-9.);Z=np.zeros((h,w))
    for a,b,f in zip(px,py,t/L[-1]):
        r=r0+(r1-r0)*f;d=np.hypot(X-a,Y-b);k=1-d/max(r,.6);o=k>B;B=np.where(o,k,B);Z=np.where(o,-(X-a)*.4-(Y-b)*.9,Z)/1.;E=0
        A_=d<r+.9;A[A_&(A[...,3]==0)]=(*pal[0],255.)
        m=d<r;A[m]=np.c_[pal[np.clip(np.round(lt+(-(X-a)*.4-(Y-b)*.9)[m]/max(r,1)*1.3),1,4).astype(int)],np.full(m.sum(),255.)]
def trunk(sd,r,h,claw=0,snag=False):                                 # 幹：縁取り・5 段の色・縦に割れた樹皮・地面をつかむ根
    q=np.random.RandomState(sd);W=int(r*6)+12;H=int(h+r*2.2)+14;A=np.zeros((H,W,4));x0=W/2;y0=int(h)+6;lean=(q.rand()-.5)*.10
    R=[(a+(q.rand()-.5)*.25) for a in(-.05,.55,1.15,1.95,2.55,3.2)]
    for a in sorted(R,key=lambda a:math.sin(a)):
        l=r*(1.5+q.rand()*1.3);sx,sy=math.cos(a),math.sin(a);_line(A,[(x0+sx*r*.45,y0-r*.75),(x0+sx*r*.95,y0-r*.10+sy*r*.25),(x0+sx*l,y0+sy*l*.62)],r*.44,.5,BARK,2.0-sx*.7)
    top=[int(5*math.sin(i*1.9+sd)+6*q.rand()) for i in range(W)]
    ed=[(q.rand()-.5)*.10 for _ in range(8)]
    for y in range(6 if not snag else 0,y0+1):
        t=y0-y;f=t/h;rr=r*(1-.20*f)*(1+.42*math.exp(-t/(r*.55)));cx=x0+lean*t+math.sin(t*.07+sd)*.6
        for x in range(int(cx-rr-1),int(cx+rr+2)):
            u=(x+.5-cx)/rr
            if not 0<=x<W or(snag and t>h-14+top[x]):continue
            if abs(u)<=1:
                k=3.35-2.0*(u*.5+.5)**1.15;k=int(np.clip(round(k),1,3));A[y,x]=(*BARK[k],255.)
            elif A[y,x,3]==0:A[y,x]=(*BARK[0],255.)
    n=max(3,int(r*.55))
    for i in range(n):                                               # 樹皮の割れ目：途切れる暗い線と、その右の明るい線
        u=-.86+1.72*(i+.5)/n;t=-2
        while t<h:
            l=int(9+q.rand()*22);ph=q.rand()*6
            for k in range(l):
                if t+k>h-(12 if snag else 0):break
                f=max(t+k,0)/h;rr=r*(1-.20*f)*(1+.42*math.exp(-max(0,t+k)/(r*.55)));x=int(x0+lean*(t+k)+math.sin((t+k)*.07+sd)*.6+(u+.045*math.sin(k*.35+ph))*rr);y=y0-(t+k)
                if 0<=y<H and 1<=x<W-1 and A[y,x,3]:
                    A[y,x,:3]=BARK[0 if u>.35 else 1 if u>-.7 else 2]
                    if A[y,x+1,3] and u<.2 and k%7<5:A[y,x+1,:3]=BARK[3 if u>-.3 else 4]
            t+=l+int(2+q.rand()*7)
    for i in range(int(r*.7)):                                       # 苔：根元と日の反対側に、小さなかたまり
        t=q.rand()**2*h*.5;u=-.9+q.rand()*1.1;cx=x0+u*r*(1+.4*math.exp(-t/(r*.55)));cy=y0-t+r*.2
        for k in range(int(8+q.rand()*16)):
            a,d=q.rand()*6.28,q.rand();x,y=int(cx+math.cos(a)*d*r*.34),int(cy+math.sin(a)*d*r*.26)
            if 0<=y<H and 0<=x<W and A[y,x,3]:j=int(np.argmin(np.abs(BARK-A[y,x,:3]).sum(1)));A[y,x,:3]=MOSS[max(1,min(4,j))]
    if snag:                                                         # 折れ口：裂けた木肌
        for x in range(W):
            ys=np.where(A[:,x,3]>0)[0]
            if len(ys) and ys[0]<20:
                for k in range(7+top[(x*3)%W]//2):
                    if ys[0]+k<H:A[ys[0]+k,x,:3]=(74,56,40) if k==0 or x%3==0 else ((178,148,104) if x<x0 else (142,114,80))
    for i in range(claw):                                            # 爪跡：樹皮より少し明るい、浅く短い 3 本
        for k in range(3):
            l=(9,13,10)[k]
            for t in range(l):
                x,y=int(x0-r*.45+k*3+t*.30),int(y0-h*.42-t+(2,0,2)[k])
                if A[y,x,3]:A[y,x,:3]=(156,134,100)
                if A[y,x+1,3]:A[y,x+1,:3]=BARK[0]
    return A,x0,y0
def _over(A,ax,ay,B,bx,by):                                          # A の上に B（足元の点をそろえて）
    l,t=max(ax,bx),max(ay,by);r=max(A.shape[1]-ax,B.shape[1]-bx);b=max(A.shape[0]-ay,B.shape[0]-by);O=np.zeros((int(t+b)+1,int(l+r)+1,4))
    for I,x,y in((A,ax,ay),(B,bx,by)):j,i=int(t-y),int(l-x);s=O[j:j+I.shape[0],i:i+I.shape[1]];m=I[...,3]>0;s[m]=I[m]
    return O,l,t
def tree(sd,r,h,c,cs=0,claw=0,hue=None):
    T,x,y=trunk(sd,r,h,claw);C,cx,cy=crown(sd+5,c,hue=hue);y1=int(max(0,y-h));sh=T[:y1+int(c*.32)+6];k=sh[...,3]>0;sh[k,:3]=sh[k,:3]*.62        # 葉のすぐ下の幹は影
    return _over(T,x,y,C,cx-cs,cy+h-c*.22)
def bush(sd,c,h=0,hue=None):
    C,x,y=crown(sd,c,.66,4,hue,max(3,int(c/5)));return C,x,y+h
def put(im,S,x,Y,k=1.):
    A,ax,ay=S;H,W=im.shape[:2];x0,y0=int(x-ax),int(Y-ay);a,b,c,d=max(0,y0),min(H,y0+A.shape[0]),max(0,x0),min(W,x0+A.shape[1])
    if b<=a or d<=c:return
    s=A[a-y0:b-y0,c-x0:d-x0];m=s[...,3]>0;im[a:b,c:d][m]=np.minimum(s[...,:3][m]*np.asarray(k),255)
_C={}
def get(kind,sd,r,h,c,cs=0,claw=0):                                   # 似た大きさの木は使い回す（描く時間を短く）
    k=(kind,sd%13,round(r),round(h/4)*4,round(c/3)*3,cs,claw)
    if k not in _C:_C[k]=trunk(k[1],k[2],k[3],snag=True) if kind=='snag' else bush(k[1]+50,max(8,k[4]),0) if kind=='bush' else tree(k[1]+7,k[2],k[3],k[4],cs,claw)
    return _C[k]
def foot(im,x,Y,r,q,light):                                          # 足元：根の下の影と、根を隠す草
    H,W=im.shape[:2]
    for k in range(int(r*5)):
        u=q.rand()*2-1;px=x+u*r*2.3;py=Y+math.sqrt(max(0,1-u*u))*r*.95+q.rand()*4-1;l=3+int(q.rand()*5);d=(q.rand()-.5)*.8;c=((58,72,40),(84,98,50),(118,122,64))[q.randint(3)]
        for t in range(l):
            a,b=int(py-t),int(px+d*t)
            if 0<=a<H and 0<=b<W:im[a,b]=np.array(c)*(.8+.35*t/l)
def shade(im,x,Y,rx,ry,k=.62):                                       # 地面に落ちる影（2 段）
    H,W=im.shape[:2];a,b,c,d=max(0,int(Y-ry)),min(H,int(Y+ry)+1),max(0,int(x-rx)),min(W,int(x+rx)+1)
    if b<=a or d<=c:return
    Yy,Xx=np.mgrid[a:b,c:d];e=np.hypot((Xx-x)/rx,(Yy-Y)/ry);im[a:b,c:d]*=np.where(e<.72,k,np.where(e<1,(1+k)/2,1.))[...,None]
def log(im,x,Y,a,L,r,sd,moss=.5,k=1.):                                # 倒木：幹と同じ縁取り・5 段の色。a＝画面の上での向き、(x,Y)＝根元の地面
    q=np.random.RandomState(sd);H,W=im.shape[:2];c,s=math.cos(a),math.sin(a);n=(s,-c) if c>0 else (-s,c)                    # n＝画面の上の向き（日の当たる側）
    y0,y1,x0,x1=max(0,int(min(Y,Y+s*L)-r*2.2)),min(H,int(max(Y,Y+s*L)+r*2.2)),max(0,int(min(x,x+c*L)-r*2)),min(W,int(max(x,x+c*L)+r*2))
    if y1<=y0 or x1<=x0:return
    A=np.zeros((y1-y0,x1-x0,4));Yy,Xx=np.mgrid[y0:y1,x0:x1];dx,dy=Xx+.5-x,Yy+.5-(Y-r*.75);u=dx*c+dy*s;v=dx*n[0]+dy*n[1];t=np.clip(u/L,0,1);rr=r*(1-.34*t)*(1+.05*np.sin(u*.13+sd))
    g=np.hypot((dx-L*.5*c-3)/1.,0)*0;sv=dx*n[0]+(dy-r*1.05)*n[1];m=(u>-2)&(u<L+2)&(np.abs(sv)<rr*.85);im[y0:y1,x0:x1][m]*=.62
    b=lambda f,o,l,w:_line(A,[(x+c*L*f-x0,Y-r*.75+s*L*f-y0),(x+c*L*f+math.cos(a+o)*l*.6-x0,Y-r*.75+s*L*f+math.sin(a+o)*l*.6-y0),(x+c*L*f+math.cos(a+o*.6)*l-x0,Y-r*.75+s*L*f+math.sin(a+o*.6)*l-y0)],w,.6,BARK,2.4)
    up=-1 if c>0 else 1;b(.58,up*1.0,r*2.6,r*.30);b(.80,up*.8,r*2.0,r*.22)
    w=v/np.maximum(rr,1);en=.22*(np.floor(q.rand(64)*3)/2)[(np.floor((w+1)*6)).astype(int)%64]*r;m=(u>-1)&(u<L-en)&(np.abs(w)<=1);o=(u>-2)&(u<L-en+1)&(np.abs(v)<rr+1)
    T=np.clip(np.round(2.0+1.7*w-.9*(w>.80)),1,4).astype(int);ph=np.floor((w+1)*3.6+.22*np.sin(u*.11));f=(w+1)*3.6+.22*np.sin(u*.11)-ph;cut=np.sin(u*(.16+.05*np.sin(ph*3.1))+ph*2.3+sd)>-.25;T2=np.where((f<.20)&cut,np.maximum(T-2,0),np.where((f<.38)&cut,np.minimum(T+1,4),T))
    A[o]=(*BARK[0],255.);A[m]=np.c_[BARK[T2[m]],np.full(m.sum(),255.)]
    for i in range(int(L*moss/7)):                                   # 苔：上の面に、かたまりで乗る
        uu=q.rand()**.8*L*.94;vv=(.30+.6*q.rand());R_=3+q.rand()*5;e=np.hypot((u-uu)/(R_*1.6),(v-vv*rr)/(R_*.62))+.22*np.sin(u*1.7+i)*np.cos(v*2.1);k_=(e<1)&m;A[k_,:3]=MOSS[np.clip(T[k_]-(e[k_]>.6),1,3)]
    p=A[...,3]>0;im[y0:y1,x0:x1][p]=np.minimum(A[p][:,:3]*np.asarray(k),255)
    for i in range(int(L*.8)):                                       # 下の草
        f=q.rand();px=x+c*L*f;py=Y+s*L*f+r*.35+q.rand()*3
        for t in range(2+int(q.rand()*5)):
            a_,b_=int(py-t),int(px+t*.2*(1 if i%2 else -1))
            if 0<=a_<H and 0<=b_<W:im[a_,b_]=np.array(((58,72,40),(84,98,50),(112,116,62))[i%3])*(.8+.08*t)
if __name__=='__main__':
    from PIL import Image
    R='/Users/user/Projects/pikutoshoot/'
    im=np.array(Image.open(R+'Assets/Resources/Scenery/C2_Stage04/strip.png').convert('RGB')).astype(float)[320:520,330:470].copy();o=np.full((200,460,3),(104,112,62.));o[:,:140]=im
    put(o,tree(3,12,86,40,claw=1),190,182);put(o,tree(11,9,60,32),262,176);put(o,trunk(20,10,40,snag=True),322,176)
    for i,x in enumerate((352,384,418)):put(o,bush(40+i,13+i*3),x,120-i*20)
    for i in range(3):put(o,bush(50+i,17,hue=i),350+i*38,185)
    Image.fromarray(np.clip(o,0,255).astype('uint8')).resize((1840,800),0).save(R+'ArtSource/work/tree.png')
