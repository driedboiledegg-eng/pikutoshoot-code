# 0 章 1 面「封印跡」：柱（前からある絵）と小物（2026-12-26 に届いた絵）を 1 つずつ切り出す → ArtSource/work/c0_seal/
import os,numpy as np
from PIL import Image
from scipy import ndimage as nd
from cut_v2 import key,R
O=R+'work/c0_seal/';os.makedirs(O,exist_ok=True);P=R+'raw/seal/'
def save(a,n):i=Image.fromarray(a);i=i.crop(i.getbbox());i.save(O+n+'.png');print(n,i.size)
def only(a,m):b=a.copy();b[~m]=0;return b
for n in('standing','leaning'):save(key(P+f'pillar_{n}.png'),'p_'+n)
a=key(P+'pillar_fallen.png');l,k=nd.label(a[...,3]>0);xx=np.arange(a.shape[1])[None,:]+np.zeros(a.shape[:2]);cx=nd.mean(xx,l,range(k+1));sp=np.ptp(np.where(l>0,xx,0),1)
m=np.where(np.array(nd.sum(l>0,l,range(k+1)))[l]>60000,xx<838,cx[l]<838)   # 大きくつながった塊だけ、縦の線で分ける
save(only(a,m),'p_stub');save(only(a,~m),'p_head')
s=key(P+'seal_v2_props.png');h=s.shape[0]//3
for i,n in enumerate('rock slab coral drift bones shells rubble anchor shrine'.split()):save(s[i//3*h:(i//3+1)*h,i%3*h:(i%3+1)*h],n)
