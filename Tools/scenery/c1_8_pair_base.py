# 選んだ 2 人（A の村長・C のルチア）を 1 枚に並べた手本。村長の剣は、柄を握って剣先が下に来るように直す
import numpy as np
from PIL import Image
R=__file__.rsplit('/Tools/',1)[0]+'/';a=np.array(Image.open(R+'ArtSource/raw/figures/chief_pair_sheet.png').convert('RGB'));M=np.array([255,0,255],'uint8')
g=a[:512,:512].copy();hand=g[212:268,44:120].copy()
for y0,y1,x in((100,215,100),(212,268,46),(268,345,94),(345,380,80),(380,512,68)):g[y0:y1,:x]=M
s=np.array(Image.open(R+'Assets/assets/weapons/v2/ch1_old_wooden_sword_idle.png').convert('RGBA').transpose(Image.FLIP_TOP_BOTTOM).resize((57,282),0));x,y=52,186;m=s[...,3]>0;g[y:y+282,x:x+57][m]=s[...,:3][m]
g[496:]=M
h=(np.minimum(hand[...,0].astype(int),hand[...,2])-hand[...,1])<70;g[212:268,44:120][h]=hand[h]
o=np.concatenate([g,a[504:1016,1024:]],1);Image.fromarray(o).resize((1536,768),0).save(R+'ArtSource/raw/figures/pose/chief_pair_base.png')
