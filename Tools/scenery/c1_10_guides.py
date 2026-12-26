# 1 章 10 面「深い森」：持ち上がった大きな根・大きな獣の骨と、森の中の物 6 種の立体の下絵（同じカメラ）
#   使い方：python3 c1_10_guides.py → ArtSource/raw/ch1/pose/deep_{big,props}_guide.png
import math,numpy as np
import c1_7_guides as G
from c1_7_guides import V,STONE,WOOD,DARK,LOG,ROPE,LINEN,INDIGO,ROCK
BONE=np.array([196,184,156.]);BARK=np.array([104,88,68.]);MOSS=np.array([92,108,58.])
def bend(v,P,r0,r1,col,n=26,sd=0):                                           # 点をなめらかに通る、太さの変わる管
    P=np.array(P,float);q=np.linspace(0,len(P)-1,n+1);k=np.arange(len(P));c=np.array([np.interp(q,k,P[:,i]) for i in range(3)]).T
    for _ in range(3):c[1:-1]=(c[:-2]+2*c[1:-1]+c[2:])/4
    for i in range(n):f=lambda j:(r0+(r1-r0)*j/n)*(1+.09*math.sin(j*1.3+sd));v.rod(tuple(c[i]),tuple(c[i+1]),f(i),f(i+1),col*(.94+.08*math.sin(i*.9+sd)),False)
def arch(k):                                                                 # 地面が持ち上がり、道の上へ弧になって出た古木の根
    v=V(300,200,k,150,138,6)
    bend(v,[(-124,8,-6),(-112,5,22),(-88,0,52),(-44,-4,72),(8,-4,76),(56,0,62),(92,4,34),(110,8,-4)],15,9,BARK,34,1)
    bend(v,[(-128,-12,-4),(-104,-10,18),(-66,-9,46),(-14,-9,62),(34,-4,68),(66,0,56)],8,4,BARK*.9,28,2)          # からみつく細い根
    for P,a,b in(([(-112,4,22),(-124,-14,8),(-130,-30,-3)],8,4),([(-100,2,34),(-86,-14,12),(-80,-26,-3)],7,3),([(94,4,32),(108,-10,12),(122,-22,-3)],6,3),([(88,4,38),(80,-12,14),(82,-24,-3)],5,2.4),([(104,6,14),(124,8,4),(136,6,-3)],5,3)):bend(v,P,a,b,BARK*.95,12,a)
    for i,(x,z) in enumerate(((-58,60),(-30,66),(2,66),(30,62),(62,52))):bend(v,[(x,-6,z),(x+3,-8,z-9-i%3*3),(x-1,-8,z-20-i%2*8)],1.5,.6,BARK*.8,7,i)          # 垂れた細い根
    for i,(x,y,z,r) in enumerate(((-96,-2,56,10),(-62,-4,75,11),(-20,-5,86,12),(26,-4,82,9),(100,2,28,6))):v.egg((x,y,z),(r,7,4),MOSS,1,i)
    for i,(x,y) in enumerate(((-118,-22),(-98,-24),(96,-20),(114,-14),(-132,6))):v.egg((x,y,3),(8+i%3*2,6,5),STONE*(.8+.05*i),1,i)
    return v
def beast(k):                                                                # 苔に沈んだ、とても大きな獣の骨。あばらが爪のように地面から突き出す
    v=V(230,190,k,104,120,24)
    for i in range(13):x=-70+i*10;v.egg((x,0,2.5+2*math.sin(i*.8)),(5.6,5.4,5),BONE*(.90+.07*(i%2)),1,i)
    for i in range(7):
        x=-46+i*14.5;h=(34,46,54,57,54,46,36)[i];w=(17,22,25,26,25,22,18)[i]
        for s_ in(1,-1):
            if (i,s_)in((5,-1),):bend(v,[(x,s_*4,2),(x-1,s_*w,8),(x-2,s_*w*1.06,20)],3.2,2.4,BONE,8,i);continue          # 1 本は折れている
            bend(v,[(x,s_*4,2),(x-2,s_*w,10),(x-5,s_*w*1.08,h*.55),(x-7,s_*w*.72,h*.9),(x-8,s_*w*.28,h)],3.5,1.3,BONE*(1. if s_<0 else .80),13,i)
    v.egg((76,-4,11),(16,12,11),BONE,1,4);v.egg((95,-9,7),(14,8,6.6),BONE*1.03,1,5);v.egg((82,-15,13),(4,2.2,3.8),DARK*.7,None,6);v.egg((107,-13,8.4),(2.4,1.8,1.8),DARK*.7,None,7)
    for i in range(5):v.rod((87+i*4.4,-16+i*.3,4.6),(87.5+i*4.4,-16.6+i*.3,.2),1.3,.5,BONE*1.05)
    for i,(x,y,r) in enumerate(((-34,-24,15),(8,-27,13),(-78,2,12),(48,20,13),(62,-18,9))):v.egg((x,y,1),(r,9,4),MOSS*(.86+.05*i),1,i)
    return v
def skull(k):                                                                # 角のある獣の頭の骨
    v=V(90,80,k,44,50,-22);v.egg((0,4,12),(13,12,10),BONE,1,1);v.egg((0,-13,8),(8,13,6.6),BONE*1.03,1,2)
    for s_ in(-1,1):v.egg((s_*7.6,-6,13),(3.2,3,3.6),DARK*.7,None,3);v.egg((s_*2.8,-25,9),(1.6,1.4,1.8),DARK*.7,None,4);bend(v,[(s_*9,8,17),(s_*20,10,25),(s_*27,5,33),(s_*25,-1,41)],3.4,1,BONE*.82,12,1)
    return v
def bones(k):                                                                # 散った骨
    v=V(100,70,k,50,42,0)
    for x,y,a,l in((-14,8,.5,34),(12,-6,-.35,38),(-22,-12,-.1,24)):
        c,s_=math.cos(a)*l/2,math.sin(a)*l/2;v.rod((x-c,y-s_,3),(x+c,y+s_,3),2.1,col=BONE*.95)
        for q in(-1,1):[v.egg((x+q*c-s_*o*.12,y+q*s_+c*o*.12,3.2),(3.1,3.1,3),BONE,None,2) for o in(-1,1)]
    bend(v,[(20,14,2),(30,12,9),(38,4,9),(41,-5,2)],1.9,1.2,BONE*.9,9,2);return v
def camp(k):                                                                 # 子どもたちが夜を明かした跡：消えた焚き火と、小さな毛布
    v=V(110,80,k,54,46,-12)
    for i in range(9):a=i*.698;v.egg((-14+math.cos(a)*13,math.sin(a)*12,2.4),(4.4,4,3.4),STONE*(.8+.04*(i%5)),1,i)
    v.egg((-14,0,.6),(10,9,1.6),DARK*.9,1,2)
    for a in(.3,1.5,2.6):v.rod((-14-math.cos(a)*9,-math.sin(a)*8,2),(-14+math.cos(a)*9,math.sin(a)*8,4),1.7,col=DARK*1.25)
    P=lambda i,j:(8+i*7+j*.8,-14+j*7,2.2+2.2*math.sin(i*1.5+j*.7)+(2 if j==4 else 0))
    for i in range(4):
        for j in range(4):v.quad(P(i,j),P(i+1,j),P(i+1,j+1),P(i,j+1),INDIGO*(1.12 if (i+j)%2 else .96),(0,-.2,1))
    v.egg((12,10,5),(8,5,4),LINEN*.86,None,3);return v
def shoe(k):                                                                 # 片方だけの小さな靴と、木の器
    v=V(80,60,k,40,36,28);v.egg((-14,0,3.6),(9.6,4.6,3.6),ROPE*.62,None,1);v.egg((-20,0,7),(4.8,4.4,5),ROPE*.66,None,2);v.egg((-20.6,0,11.4),(3.3,3,1.2),DARK*.7,None,3);v.rod((-26,0,.8),(-6,0,.8),4,4,DARK)
    v.rod((13,2,0),(13,2,7),6,9,WOOD*.9);v.rod((13,2,6.8),(13,2,7.3),7.6,7.6,DARK);v.rod((24,-9,1.4),(34,-3,1.4),1.1,.9,WOOD);v.egg((23,-9.6,1.6),(3,2.2,1.2),WOOD,None,4);return v
def stump(k):                                                                # 苔ときのこの生えた古い切り株
    v=V(100,90,k,50,56,0);v.rod((0,0,-2),(1,0,22),15,12.5,BARK);v.rod((1,0,21.6),(1,0,22.4),11.4,11.4,WOOD*1.05)
    for i in range(6):a=i*1.047+.3;bend(v,[(math.cos(a)*10,math.sin(a)*9,7),(math.cos(a)*19,math.sin(a)*17,2),(math.cos(a)*27,math.sin(a)*24,-2)],4.6,2,BARK*.94,7,i)
    v.egg((-7,3,22),(8,7,3),MOSS,1,1);C=np.array([150,132,104.])
    for x,y,z,r in((12,-12,9,6),(17,-8,15,4.6),(-13,-11,8,5),(7,-15,3,4)):v.rod((x*.86,y*.86,z-4),(x,y,z),1.7,1.7,LINEN*.86);v.egg((x,y,z+1),(r,r,r*.5),C,None,2)
    return v
def mossrock(k):                                                             # 苔をかぶった、割れた大きな石
    v=V(110,90,k,54,58,10);v.egg((-12,2,13),(19,14,17),STONE*.9,1,1);v.egg((17,-1,9),(15,12,12),STONE*.82,1,2);v.egg((2,-15,4),(8,6,5),STONE*.96,1,3)
    v.egg((-13,5,27),(15,10,5),MOSS,1,4);v.egg((18,2,18),(11,8,4),MOSS*.92,1,5);v.egg((-26,-10,3),(8,6,3),MOSS*.9,1,6);return v
JOBS=dict(deep_big=(lambda:[arch(4),beast(4)],2,1,1536,1024,.62),deep_props=(lambda:[skull(6),bones(6),mossrock(6),camp(6),shoe(6),stump(6)],3,2,1536,1024,.72))
def job(n):f,c_,r,w,h,z=JOBS[n];G.sheet(f(),c_,r,w,h,z,n)
if __name__=='__main__':
    from multiprocessing import Pool
    with Pool(2) as p:p.map(job,JOBS)
