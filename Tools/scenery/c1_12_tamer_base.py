# 獣使いクルト（A 怪物ごっこの面）を 1 本角に直した手本：枝の角 2 本を消し、本物の角 1 本だけに。角の無い側には子どもたちの花
#   python3 c1_12_tamer_base.py → ArtSource/raw/figures/pose/tamer_base.png
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
R='/Users/user/Projects/pikutoshoot/ArtSource/raw/figures/'
S=Image.open(R+'tamer_sheet.png').convert('RGB');M=(255,0,255)
def poly(p,blur=0):m=Image.new('L',S.size,0);ImageDraw.Draw(m).polygon(p,fill=255);return m
def key(im):q=np.array(im).astype(int);return Image.fromarray(((np.minimum(q[...,0],q[...,2])-q[...,1]<70)*255).astype('uint8'))
def cut(p):                                                                       # 囲んだ所だけを透ける絵で取り出す
    m=np.minimum(np.array(poly(p)),np.array(key(S)));a=S.convert('RGBA');a.putalpha(Image.fromarray(m));return a.crop(a.getbbox())
o=S.copy()
horn=cut([(300,494),(345,494),(362,530),(345,580),(318,602),(302,626),(290,636),(272,622),(255,622),(248,606),(262,585),(300,570),(322,540),(318,515)])
fl=cut([(752,158),(772,146),(800,160),(806,186),(790,200),(770,190),(756,178)])
leaf=cut([(214,96),(214,78),(219,64),(227,54),(231,70),(230,90),(224,98)])
o.paste(M,(0,0),poly([(168,20),(208,20),(208,62),(196,68),(199,82),(203,92),(196,104),(186,100),(170,80)]))
o.paste(M,(0,0),poly([(256,12),(310,12),(310,62),(294,84),(272,104),(262,109),(250,106),(244,98),(246,84),(262,74),(272,66)]))
o.paste(M,(0,0),poly([(168,550),(210,550),(210,572),(196,590),(199,601),(204,612),(196,624),(186,618),(172,600)]))
h=horn.resize((round(horn.width*.52),round(horn.height*.52)),Image.LANCZOS);o.paste(h,(241,102-h.height+15),h)
for x,y in((183,74),(176,592)):
    for a,dx,dy in((70,-8,6),(38,2,-6)):l=leaf.rotate(a,expand=True,resample=Image.BICUBIC);o.paste(l,(x+dx,y+dy),l)
    f=fl.resize((round(fl.width*.72),round(fl.height*.72)),Image.LANCZOS);o.paste(f,(x-2,y+4),f)
g=Image.new('RGB',(1024,1024),M);a=o.crop((150,0,425,485));b=o.crop((22,485,480,1005))
g=Image.new('RGB',(1536,1024),M);z=1.9;a=a.resize((round(a.width*z),round(a.height*z)),Image.LANCZOS);b=b.resize((round(b.width*z),round(b.height*z)),Image.LANCZOS)
g.paste(a,(60,50));g.paste(b,(640,20));g.save(R+'pose/tamer_base.png')
