# 届いた絵（マゼンタの地）を 1 つずつ切り出す → ArtSource/work/c2_river_v2/
import os,numpy as np
from PIL import Image
from scipy import ndimage as nd
R=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))+'/ArtSource/';O=R+'work/c2_river_v2/';os.makedirs(O,exist_ok=True)
def key(p):
    a=np.array(Image.open(p).convert('RGB')).astype(int);r,g,b=a[...,0],a[...,1],a[...,2];bg=(r-g>45)&(b-g>45);return np.dstack([a,np.where(bg,0,255)]).astype('uint8')
def save(a,n):i=Image.fromarray(a);i=i.crop(i.getbbox());i.save(O+n+'.png');print(n,i.size)
if __name__=="__main__":
    save(key(R+'raw/ch2/river_v2_watch_post_logs.png'),'tower_logs');save(key(R+'raw/ch2/river_v2_boat.png'),'boat')
    if os.path.exists(R+'raw/ch2/river_v2_watch_post.png'):save(key(R+'raw/ch2/river_v2_watch_post.png'),'tower')
    s=key(R+'raw/ch2/river_v2_props.png');h=s.shape[0]//3
    for i,n in enumerate('drift stack stele post reeds grass steps boulder pebbles'.split()):
        c=s[i//3*h:(i//3+1)*h,i%3*h:(i%3+1)*h]
        if n=='steps':
            l,k=nd.label(c[...,3]>0);z=nd.sum(c[...,3]>0,l,range(1,k+1))
            for j,q in enumerate(sorted(np.argsort(z)[-3:]+1)):d=c.copy();d[l!=q]=0;save(d,f'step{j}')
        else:save(c,n)
