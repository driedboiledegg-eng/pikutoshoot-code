# 1 章 12 面のボス（半魔族の獣使いクルト）の姿の 3 案の、同じカメラの立体の下絵。上の段＝ふだん、下の段＝半魔の目覚め
#   使い方：python3 c1_12_figures.py → ArtSource/raw/figures/pose/tamer_guide.png・tamer_ref.png
import math,os,numpy as np
from PIL import Image
from c1_8_figures import G,V,P,bend,skirt,hand,WOOD,DARK,LINEN,ROPE,STONE,BLACK
BONE=np.array([196,186,160.]);FUR=np.array([104,102,112.]);BLANKET=np.array([134,116,100.]);PATCH=np.array([78,88,108.]);HORN=np.array([92,78,72.]);HIDE=np.array([122,84,54.]);COVER=np.array([74,92,48.]);PAGE=np.array([200,186,150.]);EYE=np.array([190,214,220.]);CROW=np.array([70,72,90.])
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
LEAF=np.array([96,116,70.]);BARK=np.array([140,108,74.]);PETAL=np.array([206,204,190.]);WOLF=np.array([132,128,130.])
def flute(v,a,b):v.rod(a,b,2.3,1.9,BONE);[v.egg(tuple(np.array(a)+(np.array(b)-a)*t+(0,-2.2,0)),(1,.8,1),BLACK,None,1) for t in(.35,.5,.65,.8)]   # 首からさげた木と骨の笛（獣使いの笛＝奪うスキル）
def youth(v,x=0,wide=0,hood=True):                                                # 細身の青年。毛布の外套で顔・肌・足は見せない。wide＝両腕を広げて道をふさぐ
    skirt(v,86,2,9,23,BLANKET,30,x-2,16,sd=2,w=3);skirt(v,96,56,8,18,BLANKET*1.1,24,x-2,0,sd=5,w=2.6);v.quad((x-2,-17,40),(x+11,-16,40),(x+12,-19,24),(x-1,-20,24),PATCH,(0,-1,.2))
    if hood:v.egg((x-3,0,108),(12,11,13),BLANKET*1.08,None,1);v.egg((x-7,-9,106),(7.5,4,9),BLACK,None,2)
    if wide:
        for s in(-1,1):
            e=(x+s*46,-12,104);bend(v,(x+s*8,-4,92),(x+s*28,-10,98),e,3.4,2.2,LINEN*.8)
            for i in range(16):a=i/15;v.rod((x+s*(8+38*a),-3-8*a,92+12*a),(x+s*(18+36*a),4-6*a,5+30*a+5*math.sin(a*11)),2.4,3,BLANKET*(.8+.1*(i%3)),False)
        return (x-46,-13,104),(x+46,-13,104)
    bend(v,(x-9,-5,90),(x-24,-16,72),(x-22,-24,54),3.2,2.2,LINEN*.8);bend(v,(x+9,-5,90),(x+16,-18,74),(x+2,-22,78),3.2,2.2,LINEN*.8);return (x-22,-26,50),(x+2,-22,78)
def mask(k,wake=0):                                                                # A 怪物ごっこの面：子どもたちが木の皮と枝で作った面。目覚めると半分割れ、片方だけ本物の角
    v=V(200,190,k,96,164,0);l,r=youth(v,0,wake);q=np.random.RandomState(3)
    for i in range(20):a=i*.314;d=17+q.rand()*8;v.rod((-4+math.cos(a)*10,-3,110+math.sin(a)*11),(-4+math.cos(a)*d,-1,110+math.sin(a)*d*1.05),2.8,.9,(LEAF if i%3 else BARK*.8))
    v.egg((-7,-10,109),(12,3.5,14),BARK,None,1)
    for x in(-12,-3):v.egg((x,-14,112),(2.6,1.2,3.2),BLACK,None,2)
    for i in range(4):v.rod((-13+i*4,-14,101+(i%2)*2),(-10+i*4,-14,101+((i+1)%2)*2),.9,.9,BLACK)
    bend(v,(-13,-6,121),(-20,-6,134),(-14,-7,146),2.2,1.2,BARK*.8)
    if wake:v.egg((1,-13,110),(7,2.5,13),BLACK,None,3);v.egg((-1,-16,112),(2,1,2.4),EYE,None,4);bend(v,(4,-4,120),(28,-4,142),(18,-6,174),4.4,.9,HORN)
    else:bend(v,(3,-6,121),(14,-6,130),(13,-7,142),2.2,1.2,BARK*.8)
    flute(v,(-8,-20,84),(10,-22,72));book(v,l,bool(wake));return v
def nest(k,wake=0):                                                                # B 花と鳥の角：片方だけの枝のような角に鳥の巣と花。目覚めると鳥を逃がし、花が散り、角だけが大きくなる
    v=V(200,190,k,92,164,0);l,r=youth(v,0,wake);n=1.55 if wake else 1
    bend(v,(4,-2,118),(16*n,-2,118+16*n),(12*n,-3,118+34*n),3.8,1.4,HORN*1.1)
    for a,b,c,d in((14,11,29,17),(16,20,30,33),(14,27,0,40)):v.rod((a*n,-3,118+b*n),(c*n,-4,118+d*n),2.4,.9,HORN*1.1)
    v.rod((-11,-3,118),(-14,-4,125),2.6,1.2,HORN*1.1);q=np.random.RandomState(7)
    if not wake:v.egg((20,-4,137),(8,6,4),DARK*1.1,None,1);v.egg((20,-6,142),(4,4,4),LINEN,None,2);v.rod((17,-9,142),(13,-10,141),1,.5,DARK)
    for i in range(18):
        a=q.rand()*6.28;p=(math.cos(a)*(13 if not wake else 34+q.rand()*46),-8-q.rand()*8,(92+q.rand()*8) if not wake else 30+q.rand()*120);v.egg(p,(2.2,1.5,2.2),PETAL if i%3 else LEAF*1.2,None,i)
    if wake:
        for x,z in((-34,140),(-56,156),(-18,162)):
            for e in(-1,1):v.quad((x,-6,z),(x+e*10,-6,z+7),(x+e*8,-8,z+1),(x+e*2,-9,z-2),LINEN,(0,-1,.6))
    else:v.egg((15,-22,7),(6,5,6),BARK,None,5);[v.rod((13+i*4,-22,11),(12+i*5,-21,20),1.4,.8,BARK) for i in(0,1)]
    flute(v,(-8,-20,84),(10,-22,72));book(v,l,bool(wake));return v
def wolf(k,wake=0):                                                                # C 老いた狼と二人：1 枚の毛布を分け合う。目覚めると狼が吠え、青年は前へ出て両腕を広げる
    v=V(200,190,k,84,164,0);x=32 if not wake else 34
    for i in range(24):a=i/23;v.rod((x-24+a*52,14,58+18*math.sin(a*2.6)),(x-26+a*60,4,20),5,4,WOLF*(.8+.09*(i%3)),False)
    for i,q in enumerate((-20,-12,24,32)):v.rod((x+q,2,34),(x+q-3,-6,2),5,3.6,WOLF*(.85+.08*(i%2)))
    bend(v,(x-20,8,66),(x-20,0,88),(x-22,-4,100 if not wake else 118),12,9,WOLF)
    head(v,x-24,-6,104 if not wake else 126,1.15,WOLF*1.12,16 if wake else -4,bool(wake));bend(v,(x+28,14,60),(x+38,14,40),(x+40,8,14),6,2,WOLF)
    l,r=youth(v,-16,wake);horns(v,-19,-2,117,12 if not wake else 40,2.8);flute(v,(-24,-20,84),(-6,-22,72));book(v,l,bool(wake));return v
def one(a):return a[0](5,a[1])
if __name__=='__main__':
    from multiprocessing import get_context;Pool=get_context('fork').Pool
    R=G.M.R;G.M.sheet(Pool(6).map(one,[(f,w) for w in(0,1) for f in(mask,nest,wolf)]),3,2,1536,1024,.62,'tamer');os.replace(R+'ArtSource/raw/ch1/pose/tamer_guide.png',P+'tamer_guide.png')
    o=Image.new('RGB',(1536,1024),(74,68,96));a=Image.open(P+'../chief_pair_final.png').convert('RGB');w,h=a.size;a=a.crop((0,0,w//2,int(h*.44)));z=min(620/a.width,560/a.height);a=a.resize((round(a.width*z),round(a.height*z)),Image.LANCZOS)
    b=Image.open(P+'../gatekeeper_stand.png').convert('RGB');b=b.resize((round(b.width*470/b.height),470),Image.LANCZOS)
    for im,at in((a,(10,10)),(b,(150,545))):q=np.array(im).astype(int);m=(np.minimum(q[...,0],q[...,2])-q[...,1])<70;o.paste(im,at,Image.fromarray((m*255).astype('uint8')))
    for n,y in(('idle',90),('open',560)):
        w=Image.open(R+'Assets/assets/weapons/v2/ch1_beast_tamer_book_%s.png'%n).convert('RGBA');w=w.crop(w.getbbox());z=360/max(w.size);w=w.resize((round(w.width*z),round(w.height*z)),0);o.paste(w,(650+(380-w.width)//2,y+(360-w.height)//2),w)
    s=Image.open(R+'Assets/Resources/Scenery/C1_Stage12/last.png').convert('RGB');o.paste(s.crop((205,1050,445,1562 if s.height>1562 else 1536)).resize((480,1024),0),(1056,0));o.save(P+'tamer_ref.png')
