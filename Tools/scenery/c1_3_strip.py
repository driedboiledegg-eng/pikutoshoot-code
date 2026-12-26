# 1 章 3 面「けもの道」の背景：幅 20×長さ 48 ユニット（640×1536）を 1 枚。上下がつながる
#   描き方は forest.py（大きい物＝生成した絵、地面と細かい物＝コード）。細く曲がる道・低い草の空き地・深い茂み・獣の跡
#   使い方：python3 c1_3_strip.py [出力フォルダー]（見本の間は、無ければ ArtSource/work/c1_3/）
import sys,math,forest as f,numpy as np
from scipy import ndimage as nd
from forest import N,SY,H,T,U,R,ss,W,D,GY,M,OX,JH
OUT=(sys.argv[1].rstrip('/')+'/') if len(sys.argv)>1 else R+'ArtSource/work/c1_3/'
wob=(N(13,40,50,4)-.5)*44
wl=30+8*np.sin(SY*T*2+2)+6*np.sin(SY*T*5+1)+wob*.6;wr=30+8*np.sin(SY*T*3+.4)+6*np.sin(SY*T*7+3)+wob*.5
e=np.maximum(wl-U,U-(224-wr))                                        # 0 より上が茂みの中
tcf=lambda y:114+27*np.sin(y*T*2+.6)+12*np.sin(y*T*5+2)              # 本道の真ん中。SIDE＝茂みへ抜ける横道（y, 側, 傾き）
SIDE=((640,-1,-.22),(930,1,-.18),(1420,-1,.20));tc=tcf(SY);td=np.abs(U-tc)-(24+4*np.sin(SY*T*3+1))
for y,o,sl in SIDE:v=((SY-y-(U-112)*sl+H/2)%H)-H/2;td=np.minimum(td,np.where((U-tc)*o>-6,np.abs(v)/GY-20,99.))
tr=np.clip(.5-(td+(N(13,15,16,3,2.)-.5)*16)/14,0,1)
z=ss((e+6)/30)*(8+(N(29,40,50,3)-.5)*12)*(1-tr*.85)+(N(5,46,56,3,7.)-.5)*5-nd.gaussian_filter(tr,3)*4
pr=np.zeros((D,W));g=np.random.RandomState(8)                        # 足跡：掠れて、所々だけ残る
for k in range(52):
    y=k*H/52;x=tcf(y)+(5 if k%2 else -5)
    if g.rand()<.45:continue
    for w_ in(-JH,0,JH):
        b=(y+M)/GY+w_;a=x+OX;y0,y1=max(0,int(b)-9),min(D,int(b)+9)
        if y1>y0:
            Y,X_=np.mgrid[y0:y1,int(a)-8:int(a)+9]
            for dx,dy,r in((0,2.6,3.4),(-4.,-2.6,1.9),(0,-5.,1.9),(4.,-2.6,1.9)):pr[y0:y1,int(a)-8:int(a)+9]=np.maximum(pr[y0:y1,int(a)-8:int(a)+9],np.hypot(X_-a-dx,Y-b-dy)<r)
wet=np.clip((N(5,20,26,2,3.)-.62)*4,0,1)*(tr>.5)*.4
z,hole,gap=f.cracks(z,((1190,-.26,-208,36,9,9),))
gm=(1-tr*1.4)*.95+(N(13,24,28,3,8.)-.5)*.5
BIG=[('den',27,1010,1.),('strataS',226,250,1.),('strata',-4,330,.95),('boulder',208,560,1.),('log',232,1262,.95),('roots',22,1190,.8),('strata',340,220,1.),('strata',-110,370,1.),('snag',214,800,.9)]
BIG+=[('tunnel',112+o*80,y+o*80*sl+4,1.05) for y,o,sl in SIDE]
near=lambda y,o:any((x<112)==(o<0) and -(46 if n=='tunnel' else 30)<y-b<(30 if n=='tunnel' else 96 if n=='den' else 36) for n,x,b,k in BIG if -40<x<262)
g=np.random.RandomState(12);SM=[]
for o in(-1,1):                                                      # 深い茂み：道のきわに大小を交ぜて続ける
    y=6.;i=0
    while y<H-6:
        if not near(y,o):
            n=('bushL','fern','bushW','grass','bushS','bushL','fernS','bushW')[i%8];ed=4 if o<0 else 220;SM.append((n,ed+o*(g.rand()*12+(10 if 'L' in n else 2))-o*(10 if n[0] in 'fg' else 0),y,.9+g.rand()*.25))
            if i%2:SM.append(('bushL',ed+o*(30+g.rand()*16),y-14,1.))
        y+=20+g.rand()*13;i+=1
SM+=[('fern',74,1030,.9),('grass',190,574,.9),('stones',70,344,.9),('branch',182,1010,1.),('branch',58,120,.9),('slabs',176,268,.8)]
for k in range(26):                                                  # 道のきわ：低い草の株と小石で、土と草の境をつなぐ
    y=(k+.5+g.rand()*.5)*H/26;o=-1 if g.rand()<.5 else 1
    if not any(o==p and abs(y-c)<40 for c,p,_ in SIDE):SM.append((('grassS','stones','fernS','grassS')[k%4],tcf(y)+o*(33+g.rand()*7),y,(.55,.5,.6,.65)[k%4]))
f.paint(OUT,z,hole,gap,gm,tr,BIG+SM+f.woods(29,near,(-30,254)),33,'170 196 150 0.12',wet=wet,marks=pr*(N(41,5,6,2,4.)>.40)*(tr>.5),leaves=.8,view=(760,440,150))
