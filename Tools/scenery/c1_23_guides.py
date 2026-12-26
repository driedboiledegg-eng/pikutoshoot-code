# 1 章 2・3 面の見せ場：根鉢ごと倒れた大木（day_fallen）と、水場の湧き水の岩・岸の石（day_spring）の立体の下絵（同じカメラ）
#   地割れ・水・岸の土はコードで描く（c1_2_strip.py・c1_3_strip.py）。生成するのは木と岩だけ
#   使い方：python3 c1_23_guides.py → ArtSource/raw/ch1/pose/day_{fallen,spring}_guide.png
import math,numpy as np
import c1_7_guides as G
from c1_7_guides import V,STONE,DARK
from c1_10_guides import bend,BARK,MOSS
SOIL=np.array([112,86,58.])
def fallen(k):                                                               # 左＝土ごと起き上がった根鉢、右奥へ倒れた太い幹。先は折れている
    v=V(300,200,k,128,132,0);g=np.random.RandomState(5)
    bend(v,[(-66,-6,40),(-20,4,33),(50,22,25),(142,48,21)],23,12,BARK,30,1)
    for i in range(16):a=i*.393+.1;r=30+7*math.sin(i*2.3);v.egg((-78+3*math.sin(i),-10+math.cos(a)*r*.62,43+math.sin(a)*r),(13,14,14),SOIL*(.74+.07*(i%4)),1,i)
    v.egg((-80,-12,42),(15,24,33),SOIL*.72,1,3)
    for i,(a,l) in enumerate(((.3,22),(.95,30),(1.5,19),(2.1,27),(2.75,18),(3.7,20),(4.5,14),(5.4,17))):        # 根は短く、長さと向きをばらす（放射状にそろえると蜘蛛に見える）
        y,z=math.cos(a),math.sin(a);bend(v,[(-84,-10+y*20,43+z*28),(-92-i%3*4,-12+y*32,43+z*40),(-90-(i*5%4)*5,-14+y*(32+l*.6)+g.rand()*8,43+z*(38+l*.8)-6)],5.2-i%3,1.5,BARK*.88,9,i)
    for P,a in(([(18,12,46),(26,8,66),(40,4,82)],6),([(66,24,38),(78,34,56),(96,38,66)],5),([(44,12,18),(52,-6,14),(64,-18,8)],5)):bend(v,P,a,2.4,BARK*.95,8,a)
    for i,(x,y,z,r) in enumerate(((-34,0,57,17),(4,8,53,15),(54,20,42,12),(104,36,35,12))):v.egg((x,y,z),(r,9,5),MOSS,1,i)
    for i,(x,y) in enumerate(((-108,-26),(-98,-34),(-62,-30),(-112,-8))):v.egg((x,y,4),(8+i%3*2,7,6),(SOIL if i%2 else STONE)*.85,1,i)
    return v
def spring(k):                                                               # 苔の大岩の割れ目から、水が細く落ちる。上に若い根
    v=V(150,140,k,75,106,0)
    for i,(x,y,z,r) in enumerate(((-30,10,20,(28,20,28)),(24,12,26,(32,22,34)),(-2,20,44,(28,18,20)),(52,2,11,(17,14,14)),(-54,0,9,(15,13,12)),(8,-8,8,(18,12,10)))):v.egg((x,y,z),r,STONE*(.78+.05*(i%4)),1,i)
    v.egg((-5,-1,33),(5,7,9),DARK*.5,None,2)
    bend(v,[(-5,-7,30),(-5,-13,22),(-4,-18,10),(-3,-21,0)],2.6,4,np.array([150,186,186.]),10,1)
    bend(v,[(30,16,62),(12,6,60),(2,-2,44),(12,-8,28),(30,-14,14),(38,-20,-2)],5,2,BARK,16,2)
    for i,(x,y,z,r) in enumerate(((-28,8,46,19),(28,10,59,22),(0,18,63,17),(52,0,24,11),(-54,-2,20,10))):v.egg((x,y,z),(r,11,5),MOSS,1,i)
    return v
def rim(k):                                                                  # 岸の石：低く弓なりに並ぶ。間に草の葉
    v=V(150,90,k,75,56,0)
    for i,(x,y,r) in enumerate(((-52,8,9),(-38,-4,12),(-20,-12,9),(-3,-15,14),(18,-13,8),(33,-6,12),(50,5,10),(60,16,7))):
        v.egg((x,y,r*.35),(r,r*.8,r*.62),STONE*(.78+.06*(i%4)),1,i)
        if i%2:v.egg((x-1,y+2,r*.82),(r*.75,r*.5,2.4),MOSS,1,i)
    for x,y in((-29,-12),(8,-18),(42,-8)):
        for j in range(5):bend(v,[(x,y,0),(x+(j-2)*3,y-1,9),(x+(j-2)*6,y-2,12-abs(j-2)*2)],1.2,.5,MOSS*1.1,5,j)
    return v
JOBS=dict(day_fallen=(lambda:[fallen(6)],1,1,1536,1024,.84),day_spring=(lambda:[spring(6),rim(6)],2,1,1536,1024,.80))
def job(n):f,c_,r,w,h,z=JOBS[n];G.sheet(f(),c_,r,w,h,z,n)
if __name__=='__main__':
    from multiprocessing import Pool
    with Pool(2) as p:p.map(job,JOBS)
