# 1 章 1 面「砂浜」の見本（1 画面＝幅 7×高さ 15 ユニット、1 ユニット 32 ドット）。朝・左に海・右に浜の土手
#   出力 → ArtSource/work/c1_1/check.png（背景だけ／自機と仮の敵／白黒）
import math,numpy as np
from PIL import Image,ImageDraw,ImageFont
from scipy import ndimage as nd
import c0_seal as s
from c_ground import R,Nz,paste
O=R+'ArtSource/work/c1_1/';W,H=224,484;PX,PY=112,288
s.MOON=np.array([1.17,1.09,.96]);s.AMB=np.array([.56,.62,.74])
Y,X=np.mgrid[0:H,0:W]+.5;a,b,c,d=[Nz(i) for i in(5,13,29,41)]
rs=np.random.RandomState(4)
SRC={'pier':'beach_pier/pieces/beach_pier_00','net':'beach_net/pieces/beach_net_00','weed':'beach_seaweed/pieces/beach_seaweed_00','barrels':'barrels_group/pieces/barrels_group_00','rocks':'beach_rocks/pieces/beach_rocks_00'}
def art(n,w,sat,f):
    if n not in SRC:return s.art(n,w,sat,1.,f)
    i=Image.open(R+'ArtSource/work/'+SRC[n]+'.png').convert('RGBA');i=i.crop(i.getbbox());i=i.transpose(0) if f else i;p=np.array(i).astype(float);al=p[...,3:]/255;h=round(i.height*w/i.width)
    q=np.array(Image.fromarray(np.dstack([p[...,:3]*al,p[...,3:]]).astype('uint8')).resize((w,h),Image.BOX)).astype(float);t=np.maximum(q[...,3:]/255,.02);c_=np.clip(q[...,:3]/t,0,255);l=(c_@np.array([.3,.59,.11]))[...,None]
    return s.soft(np.dstack([np.clip(l+(c_-l)*sat,0,255),np.where(q[...,3]>118,255.,0)]),.2)
# ── 海岸線（左）と土手（右）。どちらもゆるく曲がる
sea=30+13*np.sin(Y/74+.6)+7*np.sin(Y/31)+(a.f(X/40,Y/36,3)-.5)*12-X     # 0 より上が海
bank=X-(W-34+9*np.sin(Y/62+2)+(b.f(X*0+3,Y/18,3)-.5)*20)                 # 0 より上が土手の上
g=c.f(X/60,Y/42,3)
# 砂：乾いた所と、波の届く湿った所
rip=np.sin((Y+X*.16+(a.f(X/46,Y/30,2)-.5)*40)/2.6)
v=150+np.sign(rip-.45)*3+rip*2+(d.f(X/5,Y/4,2)-.5)*9+(g-.5)*30
col=v[...,None]*np.array([1.05,.965,.80])
wet=np.clip((sea+26+(c.f(X/20,Y/12,2)-.5)*12)/9,0,1);wet=np.round(wet*3)/3
col=col*(1-wet[...,None]*.30)+np.array([92,104,108])*wet[...,None]*.18
line=np.abs(sea+31+(a.f(X/14,Y/9,2)-.5)*8)<1.0;col[line&(d(X/3,Y/3)>.38)]*=.80      # 満ち潮の跡
# 海：岸ほど明るい。段で塗る。朝日の照り返し
dep=np.clip(sea/34,0,1);dq=np.floor(np.clip(dep*5+(b.f(X/22,Y/9,3)-.5)*2.2,0,5))/5
w=np.array([124,166,160])*(1-dq[...,None])+np.array([58,104,122])*dq[...,None];wv=(np.abs(((Y+np.sin(X/9)*2+(a.f(X/16,Y/12,2)-.5)*16)%13)-6)<.6)&(c(X/8,Y/6)>.52);w[wv]=w[wv]*.5+np.array([214,222,204])*.5
m=sea>0;col=np.where(m[...,None],w,col)
for o,k,t in((0,2.4,.36),(9,1.2,.50),(19,1.0,.58)):
    fo=np.abs(sea-o+(d.f(X/9,Y/8,2)-.5)*5)<k;fo&=c(X/6+o,Y/5)>t;col[fo]=[226,226,208]
# 土手：上は草、手前へ落ちる所は地層の見える低い崖。ひびと積み直した石
top=bank>0;face=(bank>-7)&(bank<=0)
gl=np.floor(d.f(X/2.4,Y/3.2,1)*4)/4;gr=np.stack([92+gl*34+(g-.5)*30,108+gl*36+(g-.5)*30,62+gl*20],-1);col=np.where(top[...,None],gr,col)
st=((Y*.0+bank+(a.f(X/9,Y/7,2)-.5)*2)%3.4);fc=np.where(st<1.1,132,np.where(st<2.2,104,82))[...,None]*np.array([1.02,.94,.82]);col=np.where(face[...,None],fc,col)
ed=np.abs(bank-.6)<1;col[ed]=[136,142,84]
sh=(bank<=-7)&(bank>-14);col[sh]*=.80
sp=(~m)&(~top)&(d.f(X/3,Y/2.4,1)>.90);col[sp]*=.86
lit=np.clip(.62+.30*np.round(np.clip((d.f(X/70-Y/110,Y/200,2)-.3)*2.4,0,1)*4)/4,0,1);im=s.light(col,lit)
def crack(x,y,an,L):
    for i in range(L):
        an+=(rs.rand()-.5)*.7;x+=math.cos(an);y+=math.sin(an)*.6;k=1 if i<L*.6 else 0
        if 0<x<W-2 and 0<y<H-2:im[int(y):int(y)+1+k,int(x):int(x)+2]*=.66;im[int(y)-1,int(x)]*=1.08
crack(196,128,2.75,70);crack(188,392,3.4,46)     # 土手から浜へ、地震のひび
def shade(x,y,w_):im[np.hypot((X-x-w_*.10)/(w_*.52),(Y-y+1)/(w_*.17+1))<1]*=.70
def o(n,w_,x,y,f=0,sat=.62,k=.86,al=1):
    q=art(n,w_,sat,f);q[...,:3]=s.light(q[...,:3],np.full(q.shape[:2],k));shade(x,y,w_);paste(im,q,x-w_/2,y-q.shape[0],al)
def jetty(x0,x1,y,hw=9):    # 桟橋：浜から海へ。板を渡し、片側が揺れで沈んでいる
    for x in range(x1,x0-1,-1):
        t=(x0+30-x)/30 if x<x0+30 else 0;yy=int(y+max(0,t)*5);pl=(x//5)%2;q=np.array([152,120,84])*(1.0 if pl else .90)*(1 if x%5 else .62)
        if 0<=x<W:
            im[yy+hw:yy+hw+7,x]*=.62;im[yy-hw:yy+hw,x]=s.light(q[None]*(1+.10*(np.arange(hw*2)[:,None]%6==0)),np.full(hw*2,.9));im[yy+hw:yy+hw+3,x]=[84,62,44];im[yy-hw,x]=[70,52,38]
    for x in range(x0+6,x1,17):
        for sd in(-hw,hw+3):
            yy=int(y+sd+max(0,(x0+30-x)/30)*5);im[yy-9:yy+4,x:x+4]=[118,92,64];im[yy-9:yy+4,x+3]=[74,56,40];im[yy-10:yy-8,x:x+4]=[168,138,98]
def foot(x,y,an,n):         # 足跡：浜から土手へ、走った跡
    for i in range(n):
        q=1 if i%2 else -1;xx=x+math.cos(an)*i*7-math.sin(an)*q*2.4;yy=y+math.sin(an)*i*7*.6+math.cos(an)*q*1.6;im[int(yy):int(yy)+2,int(xx):int(xx)+3]*=.76
def groove(x0,y0,x1,y1):    # 舟を引いた跡
    for t in np.linspace(0,1,90):
        x=x0+(x1-x0)*t;y=y0+(y1-y0)*t
        for q in(-5,5):im[int(y+q*.6),int(x):int(x)+2]*=.90
def stones(x,y):            # 崩れた土手を、村の人が石で積み直した所
    for r in range(7):
        yy=int(y+r*5);e=[k for k in range(140,W-1) if -8<bank[yy,k]<=1]
        for k in range(e[0]-2,e[-1],6):q=5+rs.randint(2);im[yy-4:yy,k:k+q]=np.array([150,146,132])*(.84+rs.rand()*.26);im[yy-1,k:k+q]=[92,86,78];im[yy-4:yy,k]=[108,102,92]
def fence(ps):              # 縄でつないだ杭の柵。1 本はつっかえ棒
    for i,(x,y) in enumerate(ps):
        tl=[0,2,-2,1][i%4]
        for h in range(17):im[y-h,x+int(tl*h/17):x+3+int(tl*h/17)]=[[142,112,78],[118,90,62],[80,60,42]]
        if i:
            x0,y0=ps[i-1]
            for u in np.linspace(0,1,60):xx=x0+(x-x0)*u;yy=y0+(y-y0)*u-13+math.sin(u*math.pi)*4;im[int(yy),int(xx)+1]=[188,166,122]
def tuft(x,y,n):
    for i in range(n*2):
        an=(i/(n*2-1)-.5)*1.7;L=4+rs.rand()*5;c_=np.array([96,112,60])*(1-rs.rand()*.3)
        for u in np.linspace(0,1,int(L)+1):
            px,py=int(x+(i/(n*2-1)-.5)*n+math.sin(an)*L*u*u),int(y-L*u*math.cos(an))
            if 0<=px<W and 0<=py<H:im[py,px]=c_*(.7+.5*u)
foot(70,250,-.55,14);foot(82,262,-.62,13);foot(60,400,-.50,16);groove(34,420,64,404)
it=[(96,lambda:jetty(-4,74,86)),(150,lambda:stones(184,196)),(66,lambda:fence([(206,36),(207,62),(206,90),(210,116)])),(176,lambda:o('net',46,160,182,1)),(206,lambda:o('barrels',27,196,214)),
 (236,lambda:o('weed',18,56,236)),(330,lambda:o('weed',15,60,330,1)),(352,lambda:o('drift',36,164,352,1,.4)),(408,lambda:o('boat',66,72,412)),(150,lambda:o('shells',11,66,158)),(446,lambda:o('rocks',46,30,462)),(470,lambda:o('lantern',26,200,452,1)),(430,lambda:fence([(188,402),(196,430)])),(40,lambda:o('rocks',30,20,34,1))]
for i in range(40):x,y=196+rs.rand()*26,rs.rand()*H;it.append((y,lambda x=x,y=y,n=3+i%3:tuft(x,y,n)))
for i in range(5):x,y=150+rs.rand()*38,rs.rand()*H;it.append((y,lambda x=x,y=y:tuft(x,y,3)))
for _,f in sorted(it,key=lambda q:q[0]):f()
ray=np.round(np.clip((c((X+Y*.9)/70,X*0+5.5)-.42)*2.6,0,1)*4)/4;im+=(np.array([255,236,196])-im)*(ray*.13)[...,None]
bg=np.clip(im,0,255);Image.fromarray(bg.astype('uint8')).save(O+'bg.png')
f=bg.copy();glow=s.glow;s.glow=lambda *q:None   # 朝なので灯りは付いていない
for x,y,fl in((128,120,1),(92,160,1),(150,196,-1),(120,216,1)):s.villager(f,x,y,1.,fl)
s.hero(f);f=np.clip(f,0,255);gy=np.dstack([f@np.array([.3,.59,.11])]*3)
K=3;F=ImageFont.truetype('/System/Library/Fonts/ヒラギノ角ゴシック W6.ttc',26);o_=Image.new('RGB',(W*K*3+40,H*K+52),(22,24,30));dr=ImageDraw.Draw(o_)
for i,(n,q) in enumerate((('背景だけ',bg),('自機と敵を置いた所（敵は仮の形）',f),('白黒（敵が目立つかの確かめ）',gy))):x=i*(W*K+20);o_.paste(Image.fromarray(q.astype('uint8')).resize((W*K,H*K),0),(x,52));dr.text((x+W*K/2,26),n,font=F,fill=(240,232,210),anchor='mm')
o_.save(O+'check.png');L=lambda q:round(float(q.mean()/255),2);print('砂',L(gy[230:280,80:150]),'敵',L(gy[90:116,120:136]))
