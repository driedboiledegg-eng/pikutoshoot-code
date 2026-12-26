# 1 章 12 面のボス（半魔族の獣使いクルト）の姿の 3 案の、同じカメラの立体の下絵。上の段＝ふだん、下の段＝半魔の目覚め
#   使い方：python3 c1_12_figures.py → ArtSource/raw/figures/pose/tamer_guide.png・tamer_ref.png
import math,os,numpy as np
from PIL import Image
from c1_8_figures import G,V,P,bend,skirt,hand,WOOD,DARK,LINEN,ROPE,STONE,BLACK
BONE=np.array([196,186,160.]);FUR=np.array([104,102,112.]);BLANKET=np.array([112,96,84.]);PATCH=np.array([78,88,108.]);HORN=np.array([92,78,72.]);HIDE=np.array([122,84,54.]);COVER=np.array([74,92,48.]);PAGE=np.array([200,186,150.]);EYE=np.array([190,214,220.]);CROW=np.array([70,72,90.])
def book(v,p,open_=False):                                                         # 獣使いの手引書（落とす武器。手に持つのはこれだけ）
    x,y,z=p
    if open_:
        for s in(-1,1):v.quad((x,y,z),(x+s*15,y-3,z+4),(x+s*15,y-13,z-3),(x,y-10,z-7),PAGE,(0,-.4,1))
    else:v.quad((x-9,y,z+11),(x+9,y,z+11),(x+9,y-3,z-11),(x-9,y-3,z-11),COVER,(0,-1,.3));v.rod((x-9,y-1,z+11),(x-9,y-4,z-11),2,2,HIDE*.7);v.rod((x-9,y-4,z),(x+9,y-4,z),1,1,ROPE)
def horns(v,x,y,z,l,r=3.2):
    for s in(-1,1):bend(v,(x+s*6,y,z),(x+s*(10+l*.35),y,z+l*.5),(x+s*(7+l*.2),y-2,z+l),r,.8,HORN)
def head(v,x,y,z,s,col,up=0,open_=False):                                          # 獣の頭（鼻づらと耳）。目覚めると口が開き目がともる
    v.egg((x,y,z),(11*s,10*s,9*s),col,None,1);v.rod((x-4*s,y-6*s,z),(x-16*s,y-14*s,z-4*s+up),5.5*s,3.4*s,col*1.15)
    for e in(-1,1):v.rod((x+e*5*s,y,z+6*s),(x+e*8*s+3,y+2,z+16*s),3*s,.8,col*.9)
    if open_:v.rod((x-4*s,y-8*s,z-6*s),(x-13*s,y-14*s,z-13*s+up),3*s,1.8*s,col);v.egg((x-5*s,y-9*s,z+3*s),(2.2*s,1.4,2*s),EYE,None,2)
def pack(k,wake=0):                                                                # A 毛布と群れ：小さな毛布の子の後ろに、獣が溶け合った大きな影
    v=V(200,190,k,88,164,0);h=22 if wake else 0
    q=np.random.RandomState(4)
    for i in range(46):                                                           # 弓なりの毛の背。右奥へ引く
        a=i/45;x=-20+a*78;top=(96+h)*math.sin(.5+a*2.3)+8;v.rod((x*.75+4,14,top),(x*1.12+q.rand()*8,10-20*q.rand(),2),5.5,3,FUR*(.75+.14*(i%4)),False)
        if i%2:v.rod((x*.75+4,14,top),(x*.75+18,16,top+10+h*.3),3,.8,FUR*1.25)
    if wake:head(v,-6,-6,112,1.35,FUR*1.25,4,True);head(v,40,-4,92,1.15,FUR*1.15,6,True);head(v,62,-12,54,1,FUR*1.3,6,True);head(v,-40,-10,74,.95,FUR*1.2,8,True)
    else:head(v,24,0,98,1.1,FUR*1.2);head(v,52,-6,64,.95,FUR*1.25);head(v,34,-18,34,.8,FUR*1.3)
    skirt(v,52,2,12,21,BLANKET,26,-22,4,sd=2,w=3);v.egg((-22,-12,58),(14,12,13),BLANKET*1.05,None,1);v.egg((-26,-21,54),(8,5,9),BLACK,None,2);v.quad((-14,-22,40),(-3,-20,40),(-2,-23,26),(-13,-25,26),PATCH,(0,-1,.2))
    horns(v,-23,-12,66,34 if wake else 13)
    for i in range(5):v.rod((-34+i*7,-24,8),(-38+i*7,-30,1),3.4,2.6,FUR)             # 裾からのぞく獣の足
    if wake:bend(v,(-32,-16,46),(-56,-24,52),(-62,-30,40),2.6,2,DARK);book(v,(-62,-32,44),True)
    else:bend(v,(-32,-16,42),(-46,-26,32),(-44,-32,28),2.6,2,DARK);book(v,(-46,-33,26))
    return v
def pipes(k,wake=0):                                                               # B 骨の笛：体が丸ごと笛。長さの違う中空の骨が並び、頭は無く角だけ
    v=V(200,190,k,92,164,0);q=np.random.RandomState(6)
    skirt(v,60,2,18,36,HIDE*.62,34,2,26,sd=3,w=3.2)
    for i in range(15):
        a=i/14;x=-30+a*62;l=34+62*math.sin(.35+a*2.1)+(q.rand()*8);t=(a-.5)*(46 if wake else 10);z0=46-8*abs(a-.5);y=6-10*math.sin(a*3.14)
        p=np.array((x+t,y,z0+l));v.rod((x*.55,y,z0-12),p,3.6,4.6,BONE*(.82+.09*(i%3)));v.egg(p+(0,-1,1),(3.6,3,2),BLACK,None,i);v.egg((x*.8+t*.5,y-4.6,z0+l*.5),(1.6,1.2,2.6),BLACK,None,i)
    for i in range(6):                                                            # あばら。目覚めると開く
        z=70-i*7;w=22-i;o=14 if wake else 0
        for s in(-1,1):bend(v,(s*4-2,-6,z),(s*(w+o)-2,-18-o*.3,z-3),(s*(6+o*1.5)-3,-28,z-9),2.2,1.3,BONE*1.05)
    v.egg((-2,-10,56),(10,5,14),BLACK if not wake else EYE*.8,None,4);horns(v,-4,-2,104 if not wake else 112,28 if not wake else 50,4)
    bend(v,(-22,-6,70),(-50,-16,56),(-46,-30,36),3,2.2,DARK);book(v,(-48,-32,34),bool(wake));bend(v,(22,-6,70),(48,-12,50 if not wake else 88),(46,-22,18 if not wake else 116),3,2.2,DARK)
    if not wake:hand(v,(46,-22,18),(2,-3,-13),DARK*.9)
    return v
def murder(k,wake=0):                                                              # C 鴉の止まり木：枯れ木の体に鴉が群がって外套になる。目覚めると一斉に飛び立ち、角と黒い芯が残る
    v=V(200,190,k,92,164,0);q=np.random.RandomState(9)
    for i in range(12):a=i*.5236;c,s=math.cos(a),math.sin(a);bend(v,(c*6,s*5,104),(c*8,s*7,50),(c*24+max(0,c)*14,s*18,1),3.4,2.2,DARK*(.7+.12*(i%3)))
    v.egg((-3,-3,116),(9,8,14),BLACK,None,1);horns(v,-3,-2,124,24 if not wake else 44,3.4)
    n=70
    for i in range(n):
        a=q.rand()*6.28;t=q.rand();c,s=math.cos(a),math.sin(a);z=16+t*92;r=(12+(1-t)*24)*(1 if not wake else 1.3+q.rand()*.75);x,y=c*r+(1-t)*max(0,c)*16,s*r*.62
        if wake:
            if i%2:continue
            z+=q.rand()*24-6
            for e in(-1,1):v.quad((x,y,z),(x+e*13,y,z+8),(x+e*11,y-2,z+1),(x+e*2,y-3,z-3),CROW*(.9+.2*(i%3)),(0,-1,.6))
            v.rod((x+4,y,z-3),(x-6,y-3,z+1),2.4,1.2,CROW)
        else:v.rod((x,y,z+5),(x+c*5,y+s*3-1,z-10),4.4,1.4,CROW*(.8+.2*(i%4)));v.egg((x-1,y-2,z+6),(3,3,3),CROW*1.2,None,i);v.rod((x-2,y-4,z+6),(x-6,y-6,z+4),1.2,.5,STONE*.7)
    bend(v,(-8,-4,96),(-44,-14,78),(-50,-28,46),2.6,1.9,DARK);book(v,(-50,-30,42),bool(wake));bend(v,(8,-4,96),(42,-8,76 if not wake else 116),(48,-18,30 if not wake else 140),2.6,1.7,DARK)
    if not wake:hand(v,(48,-18,30),(2,-3,-13),DARK*.9)
    return v
if __name__=='__main__':
    R=G.M.R;G.M.sheet([f(5,w) for w in(0,1) for f in(pack,pipes,murder)],3,2,1536,1024,.62,'tamer');os.replace(R+'ArtSource/raw/ch1/pose/tamer_guide.png',P+'tamer_guide.png')
    o=Image.new('RGB',(1536,1024),(74,68,96));a=Image.open(P+'../chief_pair_final.png').convert('RGB');w,h=a.size;a=a.crop((0,0,w//2,int(h*.44)));z=min(620/a.width,560/a.height);a=a.resize((round(a.width*z),round(a.height*z)),Image.LANCZOS)
    b=Image.open(P+'../gatekeeper_stand.png').convert('RGB');b=b.resize((round(b.width*470/b.height),470),Image.LANCZOS)
    for im,at in((a,(10,10)),(b,(150,545))):q=np.array(im).astype(int);m=(np.minimum(q[...,0],q[...,2])-q[...,1])<70;o.paste(im,at,Image.fromarray((m*255).astype('uint8')))
    for n,y in(('idle',90),('open',560)):
        w=Image.open(R+'Assets/assets/weapons/v2/ch1_beast_tamer_book_%s.png'%n).convert('RGBA');w=w.crop(w.getbbox());z=360/max(w.size);w=w.resize((round(w.width*z),round(w.height*z)),0);o.paste(w,(650+(380-w.width)//2,y+(360-w.height)//2),w)
    s=Image.open(R+'Assets/Resources/Scenery/C1_Stage12/last.png').convert('RGB');o.paste(s.crop((205,1050,445,1562 if s.height>1562 else 1536)).resize((480,1024),0),(1056,0));o.save(P+'tamer_ref.png')
