# 1 章 8 面のボス 2 人（村長ガレス・妻ルチア）の姿の 3 案と、雑魚の聖職者の、同じカメラの立体の下絵
#   使い方：python3 c1_8_figures.py → ArtSource/raw/figures/pose/chief_pair_guide.png・cleric_guide.png・chief_pair_ref.png
import math,sys,numpy as np
from PIL import Image
import c1_7_guides as G
from c1_7_guides import V,WOOD,DARK,LINEN,ROPE,STONE
P=G.M.R+'ArtSource/raw/figures/pose/'
WAX=np.array([206,196,170.]);FIRE=np.array([255,206,120.]);COAT=[np.array(c,float) for c in((104,78,56),(82,84,92),(126,104,72),(78,64,54),(96,96,76))];BLACK=np.array([26,24,30.]);MOTH=np.array([176,166,146.])
def bend(v,a,b,c,r0,r1,col,n=6):                                                    # 折れた腕・袖（3 点を通る）
    a,b,c=(np.array(q,float) for q in(a,b,c));Q=[(1-t)**2*a+2*t*(1-t)*(2*b-(a+c)/2)+t*t*c for t in np.linspace(0,1,n+1)]
    for i in range(n):v.rod(Q[i],Q[i+1],r0+(r1-r0)*i/n,r0+(r1-r0)*(i+1)/n,col)
def skirt(v,z0,z1,r0,r1,col,n=34,lean=0,drag=0,sq=.62,sd=0,w=3.2,x0=0):          # 上の輪から裾の輪へ、布の筋を垂らす。drag＝右奥へ引く裾
    q=np.random.RandomState(sd)
    for i in range(n):
        a=2*math.pi*i/n;c,s=math.cos(a),math.sin(a);e=r1*(.92+.16*q.rand())+(drag*max(0,c)**1.5)
        v.rod((x0+lean+c*r0,s*r0*sq,z0),(x0+c*e,s*e*sq,z1+q.rand()*4),w*.8,w,col*(.78+.10*(i%3)),False)
def sword(v,a,b,col=WOOD*1.05):                                                    # 古木の木剣（柄頭 a → 剣先 b）
    a,b=np.array(a,float),np.array(b,float);g=a+(b-a)*.24;v.rod(a,g,1.9,1.9,ROPE);v.egg(a,(3,3,3),col,None,1);v.rod(g,b,4.4,3.2,col);v.rod(g+(-9,0,2),g+(9,0,-2),2,2,col*1.1)
def hand(v,p,d,col):
    for i in range(4):v.rod(p,(p[0]+d[0]*(1+.1*i)+i*2.4-3.6,p[1]+d[1],p[2]+d[2]),1.5,.8,col)
def coats(k):                                                                      # A 村長：すり減った石の日輪の顔・村じゅうの男の上着を重ねた巨体・空の袖
    v=V(190,190,k,84,164,0)
    skirt(v,60,2,34,50,COAT[3],40,-4,42,sd=1);skirt(v,82,30,34,46,COAT[1],34,-6,18,sd=2);skirt(v,100,56,26,44,COAT[0],30,-8,6,sd=3);skirt(v,108,80,18,40,COAT[2],26,-8,0,sd=4)
    for i,(x,y,z,l) in enumerate(((-38,-14,92,46),(-26,-24,84,52),(-8,-28,78,50),(12,-27,82,56),(28,-20,88,50),(38,-8,94,60),(-34,-20,60,38),(4,-30,54,40),(34,-20,56,42),(44,-6,62,44))):
        c=COAT[(i*2+1)%5]*1.12;bend(v,(x,y,z),(x+(3 if i%2 else -4),y-5,z-l*.5),(x+(6 if i%3 else -5),y-3,z-l),4.6,4.,c);v.egg((x+(6 if i%3 else -5),y-4,z-l-1),(3.8,3,2),BLACK,None,i)      # 空の袖口
    v.egg((-14,-8,124),(25,6,25),STONE*1.05,None,3);v.egg((-14,-13,124),(9,3,9),STONE*.72,None,4)
    for i in range(12):a=i*math.pi/6+.12;v.rod((-14+math.cos(a)*11,-14,124+math.sin(a)*11),(-14+math.cos(a)*21,-13,124+math.sin(a)*21),1.6,.8,STONE*.55)
    bend(v,(-34,-10,96),(-52,-24,72),(-46,-34,54),4.6,3.4,DARK);bend(v,(18,-14,96),(4,-34,74),(-34,-38,58),4.6,3.4,DARK);sword(v,(-42,-38,66),(-50,-42,-2));return v
def wax(k):                                                                        # A ルチア：溶けた蝋のヴェール・顔の所は空で灯だけ・背に戻らなかった空の灯籠
    v=V(150,190,k,70,166,0)
    skirt(v,70,1,14,24,WAX*.80,30,2,44,sd=1,w=3);skirt(v,112,40,9,20,WAX*.92,26,0,8,sd=2,w=2.8);skirt(v,136,84,7,17,WAX,22,-3,2,sd=3,w=2.6)
    v.egg((-5,0,138),(12,11,17),WAX*1.05,None,1);v.egg((-8,-9,135),(7,4,11),BLACK,None,2);v.egg((-8,-13,133),(2.6,1.5,5),FIRE,None,3)
    q=np.random.RandomState(3)
    for i in range(22):a=q.rand()*6.28;z=30+q.rand()*80;r=15+(112-z)*.09;x,y=math.cos(a)*r,math.sin(a)*r*.62-2;v.rod((x,y,z),(x,y-.5,z-8-q.rand()*16),1.8,1.2,WAX*1.1);
    bend(v,(-14,-6,112),(-22,-18,92),(-12,-22,108),3,2,WAX*.9);bend(v,(10,-8,110),(4,-22,90),(-10,-23,108),3,2,WAX*.9);v.rod((-11,-23,106),(-11,-22,122),1.8,1.,WAX*1.12)
    for i,(x,y,z) in enumerate(((20,6,104),(29,8,82),(25,-6,62),(38,4,48),(46,-2,24))):v.rod((x-8,y,z+18),(x,y,z+8),.8,.8,ROPE);v.rod((x,y,z-6),(x,y,z+5),4.6,4.6,BLACK*1.5);v.egg((x,y,z+7),(6,6,2.5),DARK*.8,None,i);v.egg((x,y,z-7),(5.5,5.5,2),DARK*.8,None,i)
    return v
def beams(k):                                                                      # B 村長：家の骨組み。背を曲げた梁の巨体・屋根板の外套・割れた石の楣が顔
    v=V(190,190,k,86,160,0)
    for i in range(9):x=-34+i*9;v.rod((x*.7-4,-4+(i%3)*5,92),(x+i*1.6,-10+(i%3)*7,0),5,5.6,WOOD*(.62+.08*(i%3)))
    for r in range(5):
        for i in range(9):x=(-44+i*11+(r%2)*5)*(.72+.13*r)+r*3;v.quad((x,-12-r*3,104-r*17),(x+9+r,-12-r*3,104-r*17),(x+10+r+i*.6,-19-r*3,84-r*17),(x-1+i*.6,-19-r*3,84-r*17),DARK*(.95+.14*((i+r)%3)),(0,-1,.5))
    v.rod((-58,0,112),(46,4,120),6,6,WOOD*.9);v.rod((-38,-8,112),(8,-8,118),12,12,STONE*.95);v.egg((-16,-20,115),(9,3,9),STONE*.6,None,1)
    bend(v,(-54,-4,108),(-64,-20,66),(-52,-32,46),6,5,WOOD*.8);bend(v,(42,-4,112),(56,-20,60),(50,-26,16),6,5,WOOD*.8);hand(v,(50,-26,18),(0,-3,-15),BLACK*2);sword(v,(-50,-34,58),(-58,-42,-4));return v
def chapel(k):                                                                     # B ルチア：礼拝堂の丸窓が顔。中に灯。祭壇の布の長い体
    v=V(150,190,k,70,162,0)
    skirt(v,108,1,12,26,STONE*.95,34,0,30,sd=5,w=3.4);skirt(v,112,54,14,22,LINEN*.92,24,0,4,sd=6)
    v.egg((-4,-4,128),(21,5,21),STONE*.75,None,1);v.egg((-4,-9,128),(16,2,16),FIRE,None,2)
    for i in range(6):a=i*math.pi/3+.5;v.rod((-4,-12,128),(-4+math.cos(a)*18,-11,128+math.sin(a)*18),1.7,1.7,DARK)
    bend(v,(-14,-6,106),(-24,-18,84),(-9,-22,94),3,2.2,STONE*.8);bend(v,(12,-6,106),(12,-22,82),(-6,-23,94),3,2.2,STONE*.8);return v
def root(k):                                                                       # C 村長：古い根がからみ合った剣士。腕がそのまま木剣へ続く。日の形に開いた年輪の顔
    v=V(190,190,k,86,162,0);q=np.random.RandomState(8)
    for i in range(20):a=i*.314*2;c,s=math.cos(a),math.sin(a);v.rod((-6+c*18,s*12,102),(c*22-2,s*15,54),4.4,3.6,DARK*(.9+.1*(i%4)));bend(v,(c*22-2,s*15,56),(c*30,s*20,20),(c*(46+q.rand()*16)+max(0,c)*20,s*32,1),4.2,2,DARK*(.8+.1*(i%4)))
    v.egg((-10,-6,122),(20,6,18),WOOD*.8,None,1)
    for i in range(14):a=i*.449;l=26+q.rand()*12;v.rod((-10+math.cos(a)*15,-7,122+math.sin(a)*13),(-10+math.cos(a)*l,-5,122+math.sin(a)*l*.95),2.4,.8,DARK)
    for r in(12,8,4):v.egg((-10,-12-(12-r)*.3,122),(r,1.6,r),WOOD*(1.15 if r!=8 else .7),None,r)
    bend(v,(-22,-6,100),(-46,-18,80),(-50,-32,56),5,3.6,DARK);bend(v,(16,-6,100),(44,-10,70),(40,-20,24),5,3,DARK);hand(v,(40,-20,26),(2,-3,-17),DARK*.8);sword(v,(-48,-34,68),(-62,-44,2));return v
def moth(k):                                                                       # C ルチア：灯に寄る大きな白い蛾。たたんだ翅がヴェール、胸の奥に灯
    v=V(150,190,k,72,160,0)
    for s_ in(-1,1):
        for i in range(26):                                                       # 肩から裾まで、すき間なく垂れる翅。奥ほど長く引く
            a=i/25;v.rod((s_*(3+a*10)-2,3-a*5,120-a*4),(s_*(2+a*40)+(a*26 if s_>0 else 0),14-26*a,3+8*math.sin(a*9)**2),2.6,3.6,MOTH*((.62 if s_>0 else .74)+.09*(i%3)),False)
        v.egg((s_*27+(6 if s_>0 else 0),-18,52),(9,2,11),DARK*.8,None,1);v.egg((s_*27+(6 if s_>0 else 0),-20,52),(4.4,1.6,6),BLACK,None,2)
        for j in range(7):v.rod((s_*4-6,-6,136+j*2),(s_*(12+j*1.5)-6,-8,142+j*3.4),.9,.7,MOTH)
        v.rod((s_*4-6,-5,136),(s_*15-6,-6,164),1.2,.8,DARK)
    for i in range(12):v.egg((-3,-5,120-i*4),(12-abs(i-3),8,4.5),LINEN*(.95-.03*i),1,i)
    v.egg((-5,-4,131),(9,8,9),LINEN*.9,None,3);v.egg((-7,-11,130),(5,3,6),BLACK,None,4);v.egg((-3,-14,106),(5,2,7),FIRE,None,5);return v
def cleric(k):                                                                     # 雑魚の聖職者：溶け残りの蝋燭を頭と背に立てた、前かがみの布の塊
    v=V(80,90,k,38,74,0);skirt(v,36,1,10,18,LINEN*.72,24,-3,8,sd=1,w=2.8);v.egg((-3,0,36),(13,11,12),LINEN*.78,None,1);v.egg((-8,-9,33),(7,4,7.5),BLACK,None,2)
    for x,y,z,h in((-2,2,46,11),(6,3,42,8),(-9,3,43,5)):v.rod((x,y,z),(x,y,z+h),2.6,2.3,WAX);v.egg((x,y,z+h+3),(1.5,1.5,3.4),FIRE,None,1);v.rod((x-1.5,y-2.5,z+2),(x-1.8,y-4,z-7),1.2,.9,WAX)
    v.egg((-10,-14,17),(4,1.4,4),DARK*1.2,None,1);return v
def job(a):
    if a:return G.M.sheet([cleric(8)],1,1,512,512,.9,'cleric')
    G.M.sheet([f(5) for f in(coats,beams,root,wax,chapel,moth)],3,2,1536,1024,.62,'chief_pair')
if __name__=='__main__':
    import os
    job(0);job(1)
    o=Image.new('RGB',(1536,1024),(108,100,126));a=Image.open(P+'../gatekeeper_stand.png').convert('RGB');a=a.resize((round(a.width*.70),round(a.height*.70)),Image.LANCZOS);q=np.array(a).astype(int);m=(np.minimum(q[...,0],q[...,2])-q[...,1])<70;o.paste(a,(10,60),Image.fromarray((m*255).astype('uint8')))
    w=Image.open(G.M.R+'Assets/assets/weapons/v2/ch1_old_wooden_sword_idle.png').convert('RGBA').resize((156,768),0);o.paste(w,(880,130),w)
    o.paste(Image.open(G.M.R+'Assets/Resources/Scenery/C1_Stage08/strip.png').convert('RGB').crop((208,404,328,660)).resize((480,1024),0),(1056,0));o.save(P+'chief_pair_ref.png')      # 手本：門番の塗り・木剣・立つ場所の色
    for n in('chief_pair','cleric'):os.replace(G.M.R+'ArtSource/raw/ch1/pose/'+n+'_guide.png',P+n+'_guide.png')
