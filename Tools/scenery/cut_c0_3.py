# 0 章 3 面：見回りの小屋・舟（前からある 1 章の絵）を、0 章の部品の場所へ切り出す。小屋には、つっかえ棒と縄を足す（地震で傾いたのを直した跡）
import numpy as np
from PIL import Image,ImageDraw
from c_ground import R
O=R+'ArtSource/work/c0_seal/'
def load(p):i=Image.open(R+'ArtSource/work/'+p).convert('RGBA');return i.crop(i.getbbox())
def save(i,n):i=i.crop(i.getbbox());i.save(O+n+'.png');print(n,i.size)
h=load('house_thatched/house_thatched.png');c=Image.new('RGBA',(h.width+360,h.height+60));c.paste(h,(220,20),h);c=c.rotate(3,Image.BICUBIC)
d=ImageDraw.Draw(c);U=h.width/100;X=lambda x:220+x*U;Y=lambda y:20+y*h.height/100
def pole(a,b,w):
    for k,q in((w+14,(38,28,22,255)),(w,(112,84,56,255)),(w*.35,(150,116,78,255))):d.line([(X(a[0]),Y(a[1])),(X(b[0]),Y(b[1]))],fill=q,width=int(k))
pole((-13,86),(13,50),26);pole((-5,93),(17,60),24);pole((108,84),(93,50),26)          # つっかえ棒
for a,b in(((11,49),(17,55)),((91,49),(97,55))):
    for k in range(4):d.line([(X(a[0]),Y(a[1]+k*2)),(X(b[0]),Y(b[1]+k*2-4))],fill=(176,150,108,255),width=10)   # 縛った縄
save(c,'hut');save(load('beach_boat/boat.png'),'boat')
