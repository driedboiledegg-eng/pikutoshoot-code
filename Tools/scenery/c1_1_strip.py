# 1 章 1 面「砂浜」の背景をゲーム用に書き出す：幅 20×長さ 48 ユニット（640×1536）を 1 枚。上下がつながる
#   見本＝c1_1_try.py。左に海・右に草の土手。真ん中の 224 ドットがふつうの画面、その外は iPad などの広い画面用
#   透明度：海＝0.5 から小さいほど沖（岸からのドット数）／0.62〜0.98＝波が寄せる浜（岸からのドット数）／1＝そのほか
#   波は StageScenery.shader（layout.txt の sea）が動かす。出力 → Assets/Resources/Scenery/C1_Stage01/
import os,math,uuid,numpy as np
from PIL import Image
from scipy import ndimage as nd
import c0_seal as s
from c_ground import R,paste
OUT=R+'Assets/Resources/Scenery/C1_Stage01/';os.makedirs(OUT,exist_ok=True)
W,H,M,OX,OY,START=640,1536,150,208,880,368;HH=H+M*2
s.MOON=np.array([1.17,1.09,.96]);s.AMB=np.array([.56,.62,.74])   # 朝：日は暖かく、影は青み
YY,XX=np.mgrid[0:HH,0:W];X=XX+.5-OX;Y=(YY+.5-M)%H;T=2*math.pi/H
GR={i:np.random.RandomState(i).rand(256,256) for i in(5,13,29,41)}
def N(i,sx,sy,o=1,ox=0.,x=None,y=None):   # 上下がつながるノイズ
    x=X+OX if x is None else x;y=Y if y is None else y;t=0;a=.5;n=0;P=max(1,round(H/sy))
    for k in range(o):
        u=x/sx*2**k+ox+k*17;q=P*2**k;v=y/H*q;I=np.floor(u).astype(int);K=np.floor(v).astype(int);fu=u-I;fv=v-K;fu=fu*fu*(3-2*fu);fv=fv*fv*(3-2*fv);g=lambda a_,b_:GR[i][(b_%q)%256,a_%256]
        t=t+a*((g(I,K)*(1-fu)+g(I+1,K)*fu)*(1-fv)+(g(I,K+1)*(1-fu)+g(I+1,K+1)*fu)*fv);n+=a;a/=2
    return t/n
sea=31+12*np.sin(Y*T*3+.9)+7*np.sin(Y*T*8+2)+(N(5,40,36,3)-.5)*12-X     # 0 より上が海
bank=X-(190+8*np.sin(Y*T*4+2)+5*np.sin(Y*T*7)+(N(13,1e6,18,3,3.3)-.5)*20) # 0 より上が土手の上
g=N(29,60,42,3)
rip=np.sin((Y*T*94+X*.06)+(N(5,46,30,2)-.5)*15);v=150+np.sign(rip-.45)*3+rip*2+(N(41,5,4,2)-.5)*9+(g-.5)*30
col=v[...,None]*np.array([1.05,.965,.80])
wet=np.round(np.clip((sea+26+(N(29,20,12,2)-.5)*12)/9,0,1)*3)/3;col=col*(1-wet[...,None]*.30)+np.array([92,104,108])*wet[...,None]*.18
line=(np.abs(sea+31+(N(5,14,9,2)-.5)*8)<1.)&(N(41,3,3)>.38);col[line]*=.80
dep=np.clip(sea/34,0,1);dq=np.floor(np.clip(dep*5+(N(13,22,9,3)-.5)*2.2,0,5))/5;w=np.array([124,166,160])*(1-dq[...,None])+np.array([58,104,122])*dq[...,None]
far=np.clip((sea-34)/170,0,1)[...,None];w=w*(1-far*.22);m=sea>0;col=np.where(m[...,None],w,col)
top=bank>0;face=(bank>-7)&(bank<=0);gl=np.floor(N(41,2.4,3.2)*4)/4
gr=np.stack([92+gl*34+(g-.5)*34,108+gl*36+(g-.5)*34,62+gl*20],-1);gr=gr*(1-np.clip((bank-30)/220,0,1)[...,None]*.25);col=np.where(top[...,None],gr,col)
st=(bank+(N(5,9,7,2)-.5)*2)%3.4;fc=np.where(st<1.1,132,np.where(st<2.2,104,82))[...,None]*np.array([1.02,.94,.82]);col=np.where(face[...,None],fc,col);col[np.abs(bank-.6)<1]=[136,142,84]
col[(bank<=-7)&(bank>-14)]*=.80;col[(~m)&(~top)&(N(41,3,2.4)>.90)]*=.86
lit=np.clip(.62+.30*np.round(np.clip((N(41,70,96,2)-.3)*2.4,0,1)*4)/4,0,1);im=s.light(col,lit)
SRC={'net':'beach_net/pieces/beach_net_00','weed':'beach_seaweed/pieces/beach_seaweed_00','barrels':'barrels_group/pieces/barrels_group_00','rocks':'beach_rocks/pieces/beach_rocks_00'}
def art(n,w_,sat,f):
    if n not in SRC:return s.art(n,w_,sat,1.,f)
    i=Image.open(R+'ArtSource/work/'+SRC[n]+'.png').convert('RGBA');i=i.crop(i.getbbox());i=i.transpose(0) if f else i;p=np.array(i).astype(float);al=p[...,3:]/255;h=round(i.height*w_/i.width)
    q=np.array(Image.fromarray(np.dstack([p[...,:3]*al,p[...,3:]]).astype('uint8')).resize((w_,h),Image.BOX)).astype(float);t=np.maximum(q[...,3:]/255,.02);c_=np.clip(q[...,:3]/t,0,255);l=(c_@np.array([.3,.59,.11]))[...,None]
    return s.soft(np.dstack([np.clip(l+(c_-l)*sat,0,255),np.where(q[...,3]>118,255.,0)]),.2)
def px(y,x,h=1,w_=1):return slice(max(0,int(y)),max(0,int(y)+h)),slice(max(0,int(x)+OX),max(0,int(x)+OX+w_))
def at(a,y,x):return a[int(y-M)%H+M,int(np.clip(x+OX,0,W-1))]
V={}
def o(n,w_,x,y,f=0,sat=.62,k=.86):
    if (n,w_,f,sat,k) not in V:q=art(n,w_,sat,f);q[...,:3]=s.light(q[...,:3],np.full(q.shape[:2],k));V[n,w_,f,sat,k]=q
    q=V[n,w_,f,sat,k];y0,y1=max(0,int(y-w_*.3)),min(HH,int(y+w_*.3)+2)
    if y1>y0 and not(n=='rocks' and x<40):sl=slice(y0,y1);im[sl][np.hypot((X[sl]-x-w_*.10)/(w_*.52),(YY[sl]-y+1)/(w_*.17+1))<1]*=.70
    paste(im,q,x+OX-w_/2,y-q.shape[0])
def jetty(x0,x1,y,hw=9):   # 桟橋：浜から海へ。先は揺れで沈み、板が水に消える
    for x in range(x1,x0-1,-1):
        d=5*max(0,(x0+44-x)/44);yy=y+d;pl=(x//5)%2;q=np.array([152,120,84])*(1. if pl else .9)*(1 if x%5 else .62);im[px(yy+hw,x,7)]*=.62
        im[px(yy-hw,x,hw*2)]=s.light(q[None]*(1+.10*(np.arange(hw*2)[:,None]%6==0)),np.full(hw*2,.9))[:im[px(yy-hw,x,hw*2)].shape[0],None];im[px(yy+hw,x,3)]=[84,62,44];im[px(yy-hw,x)]=[70,52,38]
    for x in range(x0+4,x1,17):
        for sd in(-hw,hw+3):yy=y+sd+5*max(0,(x0+44-x)/44);im[px(yy-9,x,13,4)]=[118,92,64];im[px(yy-9,x+3,13)]=[74,56,40];im[px(yy-10,x,2,4)]=[168,138,98]
def foot(x,y,an,n):
    for i in range(n):q=1 if i%2 else -1;im[px(y+math.sin(an)*i*4.2+math.cos(an)*q*1.6,x+math.cos(an)*i*7-math.sin(an)*q*2.4,2,3)]*=.76
def groove(x0,y0,x1,y1):
    for t in np.linspace(0,1,90):
        for q in(-5,5):im[px(y0+(y1-y0)*t+q*.6,x0+(x1-x0)*t,1,2)]*=.90
def crack(x,y,an,L):
    rs=np.random.RandomState(int(x)+L)
    b=an
    for i in range(L):an=b+(an-b)*.86+(rs.rand()-.5)*.8;x+=math.cos(an);y+=math.sin(an)*.6;im[px(y,x,2 if i<L*.6 else 1,2)]*=.66
def stones(y):             # 崩れた土手を石で積み直した所
    rs=np.random.RandomState(int(y)%H)
    for r in range(7):
        yy=y+r*5
        if not 6<yy<HH-6:continue
        e=[k for k in range(140,230) if -8<at(bank,yy,k)<=1]
        for k in range(e[0]-2,e[-1],6):q=5+rs.randint(2);im[px(yy-4,k,4,q)]=np.array([150,146,132])*(.84+rs.rand()*.26);im[px(yy-1,k,1,q)]=[92,86,78];im[px(yy-4,k,4)]=[108,102,92]
def fence(y,n,dx=15):      # 土手のふちに沿った杭と縄
    ps=[]
    for i in range(n):yy=y+i*28;ps.append((next(k for k in range(150,240) if at(bank,yy,k)>dx+(i%2)*4),yy))
    for i,(x,yy) in enumerate(ps):
        tl=[0,2,-2,1][i%4]
        for h in range(17):im[px(yy-h,x+int(tl*h/17),1,3)]=np.array([[142,112,78],[118,90,62],[80,60,42]])[:im[px(yy-h,x+int(tl*h/17),1,3)].shape[1]]
        if i:
            x0,y0=ps[i-1]
            for u in np.linspace(0,1,60):im[px(y0+(yy-y0)*u-13+math.sin(u*math.pi)*4,x0+(x-x0)*u+1)]=[188,166,122]
def tuft(x,y,n,sd):
    rs=np.random.RandomState(sd)
    for i in range(n*2):
        an=(i/(n*2-1)-.5)*1.7;L=4+rs.rand()*5;c_=np.array([96,112,60])*(1-rs.rand()*.3)
        for u in np.linspace(0,1,int(L)+1):im[px(y-L*u*math.cos(an),x+(i/(n*2-1)-.5)*n+math.sin(an)*L*u*u)]=c_*(.7+.5*u)
def bush(x,y,r,sd):        # 土手の奥の茂み（広い画面だけに見える）
    rs=np.random.RandomState(sd)
    for i in range(int(r*1.6)):
        a,q=rs.rand()*6.28,math.sqrt(rs.rand());cx,cy=x+math.cos(a)*q*r,y-r*.5+math.sin(a)*q*r*.5;t=np.clip((y-cy)/r,0,1);im[px(cy-2,cx-3,5,6)]=np.array([58,78,44])*(.75+.75*t)+rs.rand()*8
Q=lambda y:y+OY
flat=[(lambda y:foot(70,y,-.55,14),Q(250)),(lambda y:foot(82,y,-.62,13),Q(262)),(lambda y:foot(60,y,-.5,16),Q(400)),(lambda y:groove(26,y,64,y-18),Q(424)),(lambda y:foot(58,y,-.7,17),300),(lambda y:foot(76,y,-.6,14),318),(lambda y:foot(64,y,-.45,15),760),
 (lambda y:crack(196,y,2.75,70),Q(132)),(lambda y:crack(188,y,3.4,46),Q(392)),(lambda y:crack(190,y,2.9,84),210),(lambda y:crack(186,y,3.5,50),610)]
it=[(Q(86),lambda y:jetty(-34,76,y)),(Q(196),stones),(Q(40),lambda y:fence(y,4)),(Q(182),lambda y:o('net',46,160,y,1)),(Q(214),lambda y:o('barrels',27,204,y)),(Q(236),lambda y:o('weed',18,56,y)),(Q(330),lambda y:o('weed',15,60,y,1)),(Q(352),lambda y:o('drift',36,164,y,1,.4)),
 (Q(412),lambda y:o('boat',66,74,y)),(Q(158),lambda y:o('shells',11,66,y)),(Q(478),lambda y:o('rocks',46,14,y)),(Q(452),lambda y:o('lantern',26,206,y,1)),(Q(500),lambda y:fence(y,3)),(Q(16),lambda y:o('rocks',30,10,y,1)),
 # ここから、見本より先の浜
 (96,lambda y:o('drift',40,70,y,0,.4)),(150,lambda y:o('net',50,158,y)),(168,lambda y:o('barrels',24,206,y,1)),(120,lambda y:fence(y,3)),(236,lambda y:o('weed',17,66,y,1)),(270,lambda y:o('coral',18,172,y,0,.35)),(330,lambda y:o('rocks',38,8,y)),
 (392,lambda y:o('boat',58,150,y,1)),(372,lambda y:o('lantern',26,208,y,1)),(420,stones),(452,lambda y:fence(y,4)),(480,lambda y:o('shells',12,62,y,1)),(540,lambda y:o('weed',18,70,y)),(566,lambda y:o('rocks',44,168,y,1)),(640,lambda y:o('drift',34,160,y,1,.4)),
 (690,lambda y:o('rocks',50,6,y,1)),(712,lambda y:o('barrels',26,202,y)),(735,lambda y:o('net',48,160,y,1)),(800,lambda y:fence(y,2)),(830,lambda y:o('weed',16,64,y)),(1420,lambda y:o('shells',12,160,y))]
r0=np.random.RandomState(7)
for i in range(190):x,y=196+r0.rand()*236,r0.rand()*H;it.append((y,lambda y,x=x,i=i:tuft(x,y,3+i%3,i)))
for i in range(16):x,y=150+r0.rand()*38,r0.rand()*H;it.append((y,lambda y,x=x,i=i:tuft(x,y,3,i+500)))
for i in range(34):x,y=262+r0.rand()*160,r0.rand()*H;it.append((y,lambda y,x=x,i=i:bush(x,y,13+i%9,i)))
for i in range(12):x,y=-190+r0.rand()*165,r0.rand()*H;it.append((y,lambda y,x=x,i=i:o('rocks',28+i*2,x,y,i%2)))
b0=im.copy()
wrap=lambda l:sorted([(y+M+k*H,f) for y,f in l for k in(-1,0,1) if -60<y+M+k*H<HH+90],key=lambda q:q[0])
for y,f in wrap([(y,f) for f,y in flat]):f(y)
f0=im.copy()
for y,f in wrap(it):f(y)
solid=np.abs(im-f0).sum(2)>1.
a=np.where(sea>0,np.clip(.5-sea/77.5,.012,.5),np.where(sea>-16,.62-sea/16*.36,1.));a[solid]=1.
out=np.dstack([np.clip(im,0,255),a*255])[M:M+H];out=np.round(out);Image.fromarray(out.astype('uint8')).save(OUT+'strip.png')
print('つなぎ目',round(float(np.abs(out[-1,:,:3]-out[0,:,:3]).mean()),1),'ふつうの隣の行',round(float(np.abs(np.diff(out[:80,:,:3],axis=0)).mean()),1))
open(OUT+'layout.txt','w').write(f'strip {W} {H} {START}\nlight 255 236 196 0.13\nfog 206 214 206 0.12\nsea\nnodepth\n')
SC=R+'Assets/Resources/Scenery/'
def meta(p,src):
    if not os.path.exists(p+'.meta'):t=open(src).read().split('\n',2)[2];open(p+'.meta','w').write(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n'+t)
meta(OUT[:-1],SC+'Stage0.meta')
for n in('layout.txt','strip.png'):meta(OUT+n,SC+'Stage0/'+n+'.meta')
v_=np.vstack([out,out])[...,:3].astype('uint8');I=Image.fromarray(v_);c=Image.new('RGB',(W+3*250,H),(20,20,26));c.paste(I.crop((0,0,W,H)),(0,0))
for i in range(3):c.paste(I.crop((OX,H//2*0+i*512+200,OX+224,i*512+684)).resize((240,519)),(W+10+i*250,0))
c.save(R+'ArtSource/work/c1_1/strip.png')
