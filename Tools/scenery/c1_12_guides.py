# 1 章 12 面「獣のねぐら」：根と岩の洞窟・骨の山と、ねぐらの物 6 種の立体の下絵（同じカメラ）
#   使い方：python3 c1_12_guides.py → ArtSource/raw/ch1/pose/lair_{big,props}_guide.png
import math,numpy as np
import c1_7_guides as G
from c1_7_guides import V,STONE,WOOD,DARK,LINEN,ROPE,INDIGO
from c1_10_guides import bend,BONE,BARK,MOSS
HAY=np.array([150,130,84.])
def bone(v,x,y,z,a,l,t=0.,r=1.9,c=1.):
    d=(math.cos(a)*math.cos(t)*l/2,math.sin(a)*math.cos(t)*l/2,math.sin(t)*l/2);p=(x-d[0],y-d[1],z-d[2]);q=(x+d[0],y+d[1],z+d[2]);v.rod(p,q,r,col=BONE*c)
    for e in(p,q):v.egg(e,(r*1.5,r*1.4,r*1.4),BONE*c*1.03,None,1)
def head(v,x,y,z,s=1.,c=1.,horn=0,yaw=0.):                                   # 獣の頭の骨
    co,si=math.cos(yaw),math.sin(yaw);T=lambda a,b,h:(x+(a*co-b*si)*s,y+(a*si+b*co)*s,z+h*s)
    v.egg(T(0,2,6),(8*s,7.4*s,6.4*s),BONE*c,1,2);v.egg(T(0,-9,3.6),(4.6*s,8*s,4*s),BONE*c*1.04,1,3)
    for o in(-1,1):
        v.egg(T(o*4.4,-4.6,8),(2*s,1.9*s,2.3*s),DARK*.6,None,4)
        if horn:bend(v,[T(o*6,3,10),T(o*13,4,15),T(o*17,1,21),T(o*15,-3,26)],2.2*s,.7*s,BONE*c*.82,9,1)
def cave(k):                                                                 # 傾いた大岩と古木の根のすき間にできた洞窟。前に骨が散る
    v=V(290,200,k,145,158,0)
    for i,(x,y,z,r) in enumerate(((-78,18,30,(42,30,42)),(80,16,32,(44,30,44)),(-28,30,66,(46,28,30)),(34,30,70,(48,28,30)),(4,34,86,(36,24,20)),(-112,4,12,(24,18,18)),(114,2,14,(24,18,20)),(-58,-12,8,(16,12,11)),(62,-14,8,(17,12,11)))):v.egg((x,y,z),r,STONE*(.70+.045*(i%4)),1,i)
    v.egg((2,-2,20),(38,16,36),DARK*.38,None,1)
    for i,(P,a,b) in enumerate((([(10,20,104),(-26,4,84),(-52,-10,48),(-60,-20,14),(-72,-28,-3)],10,5),([(14,20,104),(44,2,84),(58,-12,50),(60,-20,18),(76,-30,-3)],11,5),([(8,24,106),(-52,16,90),(-98,4,50),(-122,-8,10),(-134,-14,-3)],9,4),([(20,24,104),(70,16,90),(108,2,52),(126,-10,12),(138,-16,-3)],9,4),([(6,16,100),(2,-4,76),(-10,-14,60),(-14,-16,48)],6,2.4),([(24,16,98),(26,-6,72),(20,-14,56)],5,2))):bend(v,P,a,b,BARK*(.92+.05*(i%3)),18,i)
    for i,(x,y,z,r) in enumerate(((-30,14,96,20),(40,14,98,22),(6,18,108,18),(-90,0,64,14),(92,0,66,14),(-112,-6,28,10))):v.egg((x,y,z),(r,9,6),MOSS*(.86+.05*(i%3)),1,i)
    for i,(x,y,a,l) in enumerate(((-26,-30,.4,20),(20,-34,-.5,24),(-4,-40,.1,16),(44,-32,1.1,16))):bone(v,x,y,2.4,a,l)
    head(v,-44,-34,0,1.05,1.,1,-.5);head(v,8,-24,0,.8,.94,0,.4);return v
def heap(k):                                                                 # 積み上がった骨の山
    v=V(200,150,k,100,112,0);g=np.random.RandomState(4);v.egg((0,8,8),(66,34,30),BONE*.52,1,1);v.egg((-6,10,26),(40,24,26),BONE*.56,1,2)
    E=lambda x,y,a,b,c0,A,B,C:c0+C*math.sqrt(max(0,1-((x-a)/A)**2-((y-b)/B)**2))
    for i in range(150):
        a=g.rand()*2*math.pi;d=g.rand()**.6;x,y=math.cos(a)*d*66,math.sin(a)*d*34;h=max(2,E(x,y,0,8,8,66,34,30),E(x,y,-6,10,26,40,24,26) if abs(x+6)<40 and abs(y-10)<24 else 0)+2
        if y>22:continue
        bone(v,x,y,h,g.rand()*math.pi,16+g.rand()*16,(g.rand()-.5)*.7,1.7+g.rand(),.80+g.rand()*.24)
    for s_ in range(5):bend(v,[(20+s_*8,2-s_,28-s_*3),(24+s_*8,-8-s_,44-s_*4),(20+s_*8,-18-s_,40-s_*4),(17+s_*8,-22-s_,24-s_*4)],2,1.1,BONE,9,s_)
    head(v,-22,-22,33,1.35,1.03,1,-.35);head(v,24,-30,8,1.05,.98,0,.5);head(v,-52,-22,4,.95,.95,0,-.7);head(v,4,-10,50,1.,1.,0,.1);return v
def mark(k):                                                                 # 縄張りの境の枝：獣の頭の骨を結び、細い骨を吊るす
    v=V(90,130,k,42,106,0);bend(v,[(0,0,-2),(2,0,34),(-2,0,66),(4,0,88)],3.4,2.2,BARK,14,1);bend(v,[(-1,0,58),(-14,-2,68),(-24,-2,80)],2.2,1,BARK,7,2);bend(v,[(0,0,64),(14,-3,72),(28,-3,72)],2.2,1.1,BARK,7,3)
    head(v,1,-6,66,1.15,1.03,1);v.rod((0,0,62),(0,0,66),4,4,ROPE,False)
    for x,z,l in((14,70,20),(21,71,15),(27,71,22),(-18,71,18)):v.rod((x,-3,z),(x,-3,z-6),.6,col=ROPE);bone(v,x,-3,z-6-l*.5,0,l*.7,1.57,1.1)
    for i in range(6):a=i*1.05;v.egg((math.cos(a)*8,math.sin(a)*7,2),(5,4.4,3.6),STONE*(.7+.05*i),1,i)
    return v
def bed(k):                                                                  # 獣の寝床：枯れ草の輪。まん中に、村の毛布が 1 枚
    v=V(110,80,k,55,48,0);g=np.random.RandomState(3)
    for i in range(26):a=i*.2417;v.egg((math.cos(a)*32,math.sin(a)*24,4),(8,7,5),HAY*(.72+.1*(i%3)),1,i)
    v.egg((0,0,1),(28,20,3),HAY*.6,1,2)
    for i in range(60):a=g.rand()*6.28;d=.8+g.rand()*.5;b=a+1.57+(g.rand()-.5);x,y=math.cos(a)*32*d,math.sin(a)*24*d;v.rod((x,y,6),(x+math.cos(b)*9,y+math.sin(b)*8,5+g.rand()*5),.8,.4,HAY*(.9+g.rand()*.3))
    P=lambda i,j:(-16+i*8+j*1.6,-10+j*6,8+2.4*math.sin(i*1.6+j*.9))
    for i in range(4):
        for j in range(3):v.quad(P(i,j),P(i+1,j),P(i+1,j+1),P(i,j+1),LINEN*(.92 if(i+j)%2 else .84),(0,-.2,1))
    return v
def pile(k):                                                                 # 小さな骨の山
    v=V(100,70,k,50,48,0);g=np.random.RandomState(8);v.egg((0,4,3),(30,16,10),BONE*.54,1,1)
    for i in range(44):a=g.rand()*6.28;d=g.rand()**.6;x,y=math.cos(a)*d*32,math.sin(a)*d*16;bone(v,x,y,3+10*math.sqrt(max(0,1-(x/30)**2-((y-4)/16)**2))+2,g.rand()*3.14,13+g.rand()*11,(g.rand()-.5)*.7,1.6,.82+g.rand()*.22)
    head(v,-8,-10,9,1.,1.02,0,-.3);return v
def brush(k):                                                                # 行く手をふさぐ、折れた枝のからまり。まん中だけ押し分けられている
    v=V(110,80,k,55,58,0);C=BARK*1.02
    for i in range(20):
        s_=-1 if i%2 else 1;x=s_*(10+(i*17%30));a=(.5+(i*7%10)*.09);h=18+(i*13%22);b=(x+s_*math.cos(a)*30*(.6+(i%3)*.2),(i%5-2)*5,h);bend(v,[(x-s_*4,(i*3%5-2)*6,0),((x+b[0])/2,(i%5-2)*5-2,h*.75),b],2.5-(i%3)*.4,.8,C*(.82+.07*(i%4)),8,i)
    for x in(-34,30):v.rod((x,-10,2),(x+22,-14,3),2.4,1.6,C*.9)
    for i,(x,y,z) in enumerate(((-6,-6,13),(7,-7,15),(-9,2,20))):v.egg((x,y,z),(1.6,1.6,1.6),WOOD*1.3,None,i)
    return v
def hide(k):                                                                 # 枝と葉で組んだ、子どもが入れる大きさの隠れ場所。もう誰も居ない
    v=V(110,100,k,55,74,16)
    v.egg((0,8,13),(21,14,14),DARK*.42,None,1);v.rod((-34,8,30),(34,8,33),2.2,1.8,BARK)
    for i in range(13):
        x=-32+i*5.4
        if abs(x-2)<11:continue
        v.rod((x,-14,0),(x+1,9,33),1.7,1.2,BARK*(.84+.07*(i%4)))
    for i in range(13):v.rod((-32+i*5.4,34,0),(-31+i*5.4,8,33),1.7,1.2,BARK*(.8+.07*(i%4)))
    for i in range(24):x=-32+(i*23%65);f=.25+(i*7%10)*.075
    for i in range(26):
        x=-33+(i*23%67);f=.22+(i*7%10)*.08
        if abs(x-2)<12 and f<.72:continue
        v.egg((x,-14+23*f-1.5,33*f+1.5),(7,4,3.4),MOSS*(.76+.08*(i%4)),1,i)
    v.egg((14,-22,2),(4,3.4,3),LINEN*.9,None,2);return v
def slab(k):                                                                 # 爪とぎの跡だらけの平たい岩
    v=V(110,70,k,55,46,0);v.egg((0,0,6),(38,22,11),STONE*.84,1,3);v.egg((-26,-12,3),(12,8,6),STONE*.76,1,4)
    for i,(x,y) in enumerate(((-14,-4),(-8,-5),(-2,-6),(4,-7),(14,4),(19,3),(24,2))):v.rod((x,y+7,17.4-abs(x)*.10),(x+7,y-7,15.4-abs(x)*.12),1,.5,STONE*1.36,False)
    v.egg((22,12,14),(12,7,4),MOSS,1,5);bone(v,-30,-18,3,.5,15);return v
JOBS=dict(lair_big=(lambda:[cave(4),heap(4)],2,1,1536,1024,.62),lair_props=(lambda:[mark(6),bed(6),pile(6),brush(6),hide(6),slab(6)],3,2,1536,1024,.72))
def job(n):f,c_,r,w,h,z=JOBS[n];G.sheet(f(),c_,r,w,h,z,n)
if __name__=='__main__':
    from multiprocessing import Pool
    with Pool(2) as p:p.map(job,JOBS)
