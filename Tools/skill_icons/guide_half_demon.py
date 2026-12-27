# 半魔の目覚めだけ作り直す下絵：決まった獣使いの「目覚め」の姿の胸から上＋噴き上がる青紫の気＋割れた面のかけら
import os, numpy as np
from PIL import Image, ImageDraw
R=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
a=np.asarray(Image.open(R+'/ArtSource/raw/figures/tamer_final.png').convert('RGB').crop((995,486,1285,771))).astype(int)
m=np.minimum(a[...,0],a[...,2])-a[...,1]; al=np.where(m>90,0,255).astype('uint8'); al[:22,:170]=0; al[176:,176:]=0   # 上の姿の裾と、本は外す
f=Image.fromarray(np.dstack([a.astype('uint8'),al])).resize((928,912),0)
N=1024; o=Image.new('RGB',(N,N),(255,0,255)); d=ImageDraw.Draw(o)
def p(c,q): d.polygon(q,fill=c); d.line(q+[q[0]],fill='#140d1c',width=10,joint='curve')
p('#4a34a8',[(330,1000),(300,700),(380,560),(400,330),(470,420),(500,130),(590,300),(660,40),(720,250),(860,90),(850,330),(985,260),(930,520),(1005,560),(930,760),(990,1000)])
p('#7a68e8',[(480,1000),(450,640),(520,400),(570,480),(640,220),(700,420),(810,260),(800,480),(910,450),(850,660),(900,1000)])
o.paste(f,(20,88),f); d=ImageDraw.Draw(o)
for q in ([(690,590),(775,540),(790,640)],[(770,700),(880,690),(830,780)],[(620,800),(690,770),(690,860)]): p('#a87a50',q)
d.rectangle((0,1001,N,N),fill=(255,0,255)); o.save(R+'/ArtSource/raw/ch1/pose/skill_icon_half_demon_guide.png')
