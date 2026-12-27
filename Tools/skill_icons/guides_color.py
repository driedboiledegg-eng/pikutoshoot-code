# カラフルなスキルの絵（1 章）の下絵と、前の絵の見本。色は技の演出の色に合わせる
#   python3 Tools/skill_icons/guides_color.py <ArtSource/work/c1_12/animals_wild.png>
import os, sys, glob
from PIL import Image, ImageDraw
H=os.path.dirname(os.path.abspath(__file__)); R=os.path.dirname(os.path.dirname(H)); sys.path.insert(0,H)
import shapes as sk
OUT=R+'/ArtSource/raw/ch1/pose/'; D=300; Z=3
# b＝体（暗い→明るい）・k＝黒い所・w＝白・m＝力の光（明るい→濃い）
C=dict(fox=(['8a3d14','c8611f','e88a35','f6b765'],['2a1510','3a1e14'],'fff6e0',['bfeaff','6cc4f2','8fd6fa']),
 boar=(['1f5c8c','3d8cc2','6fbbe4','b4e4fa'],['0f2e4c','17406a'],'ffffff',['e0f6ff','8fd0f0','b4e4fa']),
 hare=(['8f7a5e','cdb795','e8d8b8','f8efd8'],['5a4632','6e573f'],'ffffff',['c8ffd0','6fe08a','97f0a8']),
 crow=(['2c2140','40305c','5c4682','8a6cc0'],['140e20','1c142c'],'f0d8ff',['e0b0ff','a868e8','c488ff']),
 star=(['d98a1e','f2b63a','ffd766','fff0a8'],['4a2a80','5c3a9a'],'fffbe0',['c9a0ff','6a3cc0','8f5ae0']),
 wolf=(['4a5870','6e7f9a','96a8c0','c8d6e6'],['1a2030','242c40'],'eaf6ff',['c0dcff','78a8f0','98c0ff']),
 bear=(['4a2c1a','70452a','94623c','b88454'],['24140c','321c10'],'f4e6c8',['ffd090','ff7a28','ff9a40']),
 order=(['c07820','e8a838','ffd05c','ffe89c'],['7a3420','94442a'],'ffffff',['f4f8ff','a8b8d0','d4deec']),
 light=(['4c3c30','6e5844','94785a','bc9c74'],['2a1a10','3a2414'],'fffbe8',['fff0a0','ffb63c','ffd668']),
 half=(['c89c7c','e4bc9a','f4d6b8','ffeeda'],['3a1658','4c2070'],'f8d8ff',['e8a8ff','9a3ce0','bc64ff']),
 horn=(['a08a68','d8c49c','efe2c0','fff8e0'],['5c3a20','704a2a'],'ffffff',['d0ffb0','6cc850','98e47c']))
if __name__=='__main__':
    o=Image.new('RGB',(1536,1024),(255,0,255))
    for i,(_,fn) in enumerate(sk.ALL):
        im=Image.new('RGB',(D*Z,D*Z),(255,0,255)); d=ImageDraw.Draw(im); k=D*Z/37; b,kk,w,m=C[fn.__name__]
        for p,c,t in fn():
            q={'b':b,'k':kk,'w':[w],'m':m}[c]; pts=[(x*k*.96+.02*D*Z,y*k*.96+.02*D*Z) for x,y in p]
            d.polygon(pts,fill='#'+q[min(t,len(q)-1)]); d.line(pts+[pts[0]],fill='#140d12',width=int(.45*k))
        o.paste(im.resize((D,D),0),(i%4*384+42,int(i//4*341.3)+20))
    o.save(OUT+'skill_icons_c_guide.png')
    r=Image.new('RGB',(1536,1024),(34,38,44)); I=R+'/Assets/assets/skills/icons/'
    for i,n in enumerate(('FoxTrick','BoarCharge','HareDodge','Howl','BearRage','PrayerLight','HalfDemon','BeastCall')):
        a=Image.open(I+n+'.png').convert('RGBA'); a=a.resize((a.width*4,a.height*4),0); r.paste(a,(i%4*384+42,i//4*330+20),a)
    ani=Image.open(sys.argv[1]).convert('RGB'); r.paste(ani.crop((60,560,1960,800)).resize((1496,189),0),(20,800)); r.save(OUT+'skill_icons_c_ref.png')
