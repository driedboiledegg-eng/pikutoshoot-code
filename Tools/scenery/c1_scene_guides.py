# 地面ごと 1 枚の絵として生成する時の下絵（2026-12-26〜。3 面「けもの道」のねぐらの所から試す）
#   1 枚＝背景の 幅 427×高さ 640 ドット（iPad の広さまで入る）を 1024×1536 で描く（1 ドット＝2.4 画素）。面 1 つは 3 枚（上下に 128 ドットずつ重ねる）
#   地面と道と日差し＝今のコードの背景から。木・倒木・岩＝見下ろす向きの単純な立体（葉は描かない）
#   使い方：python3 c1_scene_guides.py → ArtSource/raw/forest/pose/scene_*.png
import sys,os,math,tempfile,shutil,numpy as np
from PIL import Image
from scipy import ndimage as nd
import forest as f
from forest import R,OX
O=R+'ArtSource/raw/forest/pose/';K=2.4;X0,Y0,GW,GH=107,640,427,640
def ground():
    t=tempfile.mkdtemp()+'/';v=R+'ArtSource/work/c1_3/view.png';b=open(v,'rb').read() if os.path.exists(v) else None;p=f.paint
    f.paint=lambda OUT,z,hole,gap,e,tr,items,*a,**k:p(OUT,z*0+z,hole,gap,e,tr,[],*a,**k)
    sys.argv=['x',t];import c1_3_strip
    f.paint=p;im=Image.open(t+'strip.png').convert('RGB');im.load();shutil.rmtree(t)
    if b:open(v,'wb').write(b)
    return im
G=ground();a=np.array(G.crop((X0,Y0,X0+GW,Y0+GH)).resize((1024,1536),Image.BICUBIC)).astype(float);a=nd.gaussian_filter(a,(5,5,0));YY,XX=np.mgrid[0:1536,0:1024]
P=lambda u,y:((u+OX-X0)*K,(y-Y0)*K)
def ball(x,y,rx,ry,c):                                               # 左上から光の当たる玉（3 段）
    global a
    u,v=(XX-x)/rx,(YY-y)/ry;d=u*u+v*v;m=d<1;n=np.sqrt(np.clip(1-d,0,1));l=np.clip(.40*n-.50*u-.62*v+.18,0,1);l=np.array([.52,.74,.98,1.22])[np.clip((l*4).astype(int),0,3)];a[m]=(np.array(c)*l[...,None])[m]
def shadow(x,y,rx,ry,k=.58):
    d=np.hypot((XX-x)/rx,(YY-y)/ry);a[:]*=(1-(1-k)*np.clip((1.15-d)*3,0,1))[...,None]
def tube(pts,r0,r1,c):
    p=np.array(pts,float);L=np.r_[0,np.cumsum(np.hypot(*np.diff(p,axis=0).T))];n=int(L[-1]/3)+2;q=np.linspace(0,L[-1],n)
    for x,y,t in zip(np.interp(q,L,p[:,0]),np.interp(q,L,p[:,1]),q/L[-1]):
        r=r0+(r1-r0)*t;y0,y1,x0,x1=int(max(0,y-r)),int(min(1536,y+r+1)),int(max(0,x-r)),int(min(1024,x+r+1))
        if y1<=y0 or x1<=x0:continue
        u,v=(XX[y0:y1,x0:x1]-x)/r,(YY[y0:y1,x0:x1]-y)/r;m=u*u+v*v<1;l=np.where(u+v*1.3<-.35,1.22,np.where(u+v*1.3<.45,.92,.62));a[y0:y1,x0:x1][m]=(np.array(c)*l[...,None])[m]
LEAF=(96,103,52);BARK=(118,94,68);STONE=(132,128,116)
def tree(u,y,R_,sd,h=1.):                                            # 見下ろした木：葉のかたまりの丸い屋根が大きく、幹は根元だけ見える
    x,Y=P(u,y);R_*=K;q=np.random.RandomState(sd);shadow(x+R_*.75,Y+R_*.10,R_*1.25,R_*.72)
    for i in range(7):an=math.pi*(-.12+1.24*i/6);tube([(x,Y-R_*.25),(x+math.cos(an)*R_*.34,Y+math.sin(an)*R_*.12),(x+math.cos(an)*R_*.62,Y+math.sin(an)*R_*.34)],R_*.13,R_*.03,BARK)
    tube([(x,Y),(x,Y-R_*.6*h)],R_*.22,R_*.17,BARK);cy=Y-R_*(.52+.28*h);ball(x,cy,R_*.98,R_*.80,[c*.62 for c in LEAF])
    L=[(math.cos(t)*.58,math.sin(t)*.42,.46) for t in np.linspace(0,2*math.pi,7)[:-1]+q.rand()]+[(-.08,-.12,.52)]
    for i,(dx,dy,r) in enumerate(sorted(L[:-1],key=lambda v:-v[1])+L[-1:]):ball(x+dx*R_,cy+dy*R_,r*R_,r*R_*.86,LEAF)
def den(u,y):                                                        # ねぐらの老木：太い根が四方へ広がり、手前の根の下に低い穴
    x,Y=P(u,y);r=54*K;shadow(x+r*.7,Y+r*.05,r*1.35,r*.72)
    for an,l in((-.55,.9),(-.1,1.12),(.30,1.05),(2.85,1.05),(3.25,1.1),(3.7,.9)):tube([(x,Y-r*.42),(x+math.cos(an)*r*.45,Y-r*.30+math.sin(an)*r*.22),(x+math.cos(an)*r*l,Y-r*.12+math.sin(an)*r*.60)],r*.19,r*.035,BARK)
    ball(x,Y-r*.30,r*.56,r*.40,BARK);d=((XX-x)/(r*.34))**2+((YY-(Y-r*.02))/(r*.19))**2;a[d<1]=(26,22,18);a[(d<1)&(YY>Y+r*.08)]=(120,104,66)
    for s in(-1,1):tube([(x+s*r*.10,Y-r*.42),(x+s*r*.36,Y-r*.16),(x+s*r*.44,Y+r*.18),(x+s*r*.60,Y+r*.34)],r*.13,r*.04,BARK)
    tube([(x-r*.32,Y-r*.16),(x,Y-r*.27),(x+r*.32,Y-r*.16)],r*.09,r*.09,BARK);tube([(x,Y-r*.4),(x-r*.04,Y-r*.95)],r*.30,r*.24,BARK);cy=Y-r*1.20;ball(x,cy,r*1.02,r*.76,[c*.62 for c in LEAF])
    for dx,dy,q in((-.5,.34,.44),(.10,.42,.44),(.62,.24,.42),(-.66,-.08,.42),(.60,-.22,.44),(-.32,-.38,.44),(.18,-.42,.46),(0,-.04,.50)):ball(x+dx*r,cy+dy*r,q*r,q*r*.84,LEAF)
def bush(u,y,r,sd):
    x,Y=P(u,y);r*=K;shadow(x+r*.4,Y+r*.1,r*1.2,r*.6,.66)
    for dx,dy,q in((-.5,-.1,.55),(.5,-.1,.52),(0,-.42,.62)):ball(x+dx*r,Y+dy*r,q*r,q*r*.8,LEAF)
def log(u,y,u2,y2,r):
    x,Y=P(u,y);x2,Y2=P(u2,y2);r*=K;shadow((x+x2)/2+r*.6,(Y+Y2)/2+r*.9,abs(x2-x)*.62,r*1.9,.6);tube([(x2,Y2),(x,Y)],r*.9,r,BARK);d=((XX-x)/(r*.62))**2+((YY-Y)/(r*.95))**2;a[d<1]=(176,146,100);a[d<.45]=(70,54,40)
    for t in(.35,.7):q=(x+(x2-x)*t,Y+(Y2-Y)*t);tube([q,(q[0]-r*.6,q[1]-r*2.1)],r*.32,r*.14,BARK)
def rock(u,y,r):x,Y=P(u,y);r*=K;shadow(x+r*.5,Y+r*.1,r*1.3,r*.6,.6);ball(x,Y-r*.35,r,r*.62,STONE)
T=[(-104,640,42),(-60,668,36),(-34,790,34),(-104,830,42),(-46,850,36),(-104,980,42),(-50,985,36),(-104,1130,42),(-52,1160,36),(-100,1290,42),(-56,1300,38),(236,650,34),(300,745,42),(262,760,36),(268,905,38),(318,1030,42),(322,1196,36),(292,1240,34),(250,1300,36),(-62,760,40),(-20,705,30),(-78,900,42),(-88,1060,40),(-30,1150,33),(-72,1230,42),(-24,1275,32),(262,700,40),(306,800,42),(252,860,34),(300,960,42),(258,1020,36),(310,1110,42),(262,1262,40),(306,1290,42),(4,812,28)]
B=[(16,850,15),(-2,1090,15),(24,1222,15),(8,740,13),(214,730,15),(222,905,16),(206,948,12),(216,1068,15),(222,1222,14)]
it=[(y,lambda v=(u,y,r,i):tree(v[0],v[1],v[2],v[3])) for i,(u,y,r) in enumerate(T)]+[(y,lambda v=(u,y,r,i):bush(*v)) for i,(u,y,r) in enumerate(B)]+[(1010,lambda:den(40,1010)),(1150,lambda:log(186,1140,262,1168,11)),(800,lambda:rock(202,800,14)),(812,lambda:rock(182,812,6))]
for _,g in sorted(it,key=lambda v:v[0]):g()
Image.fromarray(np.clip(a,0,255).astype('uint8')).save(O+'scene_1_3_den_guide.png')
G.crop((190,40,190+256,40+256)).resize((1024,1024),0).save(O+'scene_1_3_ground_ref.png')              # 開発者が気に入った草と日差し
Image.open(R+'Assets/Resources/Scenery/C2_Stage04/strip.png').convert('RGB').crop((150,640,150+256,640+256)).resize((1024,1024),0).save(O+'scene_2_4_ref.png')      # 物が地面になじんでいる手本
o=Image.new('RGB',(1500,768));x=0
for n,w in(('scene_1_3_den_guide',512),('scene_1_3_ground_ref',480),('scene_2_4_ref',480)):i=Image.open(O+n+'.png');o.paste(i.resize((w,w*i.height//i.width)),(x,0));x+=w+8
o.save(R+'ArtSource/work/c1_3/scene_guides.png')
