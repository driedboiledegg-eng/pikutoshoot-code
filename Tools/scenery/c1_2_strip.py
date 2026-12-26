# 1 章 2 面「荒れた森」の背景：幅 20×長さ 48 ユニット（640×1536）を 1 枚。上下がつながる
#   描き方は forest.py（大きい物＝生成した絵、地面と細かい物＝コード）。ここには、この面の形と置き場所だけを書く
#   使い方：python3 c1_2_strip.py [出力フォルダー]（無ければ Assets/Resources/Scenery/C1_Stage02/）
import sys,forest as f,numpy as np
from forest import N,SY,H,T,U,R,ss,W,D
OUT=(sys.argv[1].rstrip('/')+'/') if len(sys.argv)>1 else R+'Assets/Resources/Scenery/C1_Stage02/'
wob=(N(13,40,50,4)-.5)*44
wl=30+11*np.sin(SY*T*3+1)+8*np.sin(SY*T*5)+wob;wr=30+10*np.sin(SY*T*4+2.4)+7*np.sin(SY*T*7+1)+wob*.8
e=np.maximum(wl-U,U-(224-wr))                                        # 0 より上が森の中
z=ss((e+6)/34)*(9+(N(29,40,50,3)-.5)*12)+(N(5,46,56,3,7.)-.5)*5
z,hole,gap=f.cracks(z,((770,-.30,-208,128,15,3),(1395,.26,432,86,12,8),(300,-.24,432,140,9,6)))
gm=np.clip((e+16)/38,0,1)*.75+(N(13,30,36,4,1.5)-.5)*1.7;tr=np.clip(-e/20,0,1)
BIG=[('giant',232,1040,1.),('log',2,500,1.),('snag',206,846,1.),('snag',14,1290,.9),('stump',12,640,1.),('roots',196,322,1.),('boulder',210,612,1.),('boulder',16,210,.9),('stump',214,1330,.9),('roots',30,820,.9)]
for c in(150,560,1180):                                              # 傾いた地層の岩：砂浜から続く帯。右ほど高い
    BIG+=[('strata',-6,c+36,1.),('strataS',228,c-34,1.),('strata',330,c-70,1.),('strataS',-96,c+74,1.),('strata',400,c-104,1.),('strata',-170,c+100,1.)]
near=lambda y,o:any((x<112)==(o<0) and -34<y-b<(66 if n=='giant' else 40) for n,x,b,k in BIG if -40<x<262)
g=np.random.RandomState(5);SM=[]
for i in range(46):
    o=-1 if i%2 else 1;y=g.rand()*H;x=(8+g.rand()*20) if o<0 else 216-g.rand()*20
    if not near(y,o):SM.append((('fern','bushS','grass','fernS','bushW','grassS')[i%6],x-(14 if o<0 else -14)*(i%6 in(1,4)),y,.9+g.rand()*.2))
SM+=[('stones',176,628,1.),('slabs',50,226,1.),('branch',60,690,1.),('branch',168,1180,1.),('fern',150,1062,1.),('grass',40,512,1.),('stones',142,1050,.9)]
for i in range(22):                                                  # 道のきわ：低い草の株と小石で、土と草の境をつなぐ
    o=-1 if i%2 else 1;y=g.rand()*H
    if not near(y,o):SM.append((('grassS','stones','fernS','grass')[i%4],(34+g.rand()*18) if o<0 else 190-g.rand()*18,y,(.65,.55,.6,.6)[i%4]))
f.paint(OUT,z,hole,gap,gm,tr,BIG+SM+f.woods(17,near,(-22,246)),21,'176 196 160 0.12',leaves=1.2,view=(560,860,250))
