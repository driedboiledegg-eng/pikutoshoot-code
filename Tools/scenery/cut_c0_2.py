# 0 章 2 面：難破船（ArtSource/raw/seal/shipwreck.png）を、地震で割れた前と後ろの 2 つに分ける。灯りの柱も切り出す
import numpy as np
from PIL import Image
from scipy import ndimage as nd
from c_ground import R
O=R+'ArtSource/work/c0_seal/'
def key(n):
    q=np.array(Image.open(R+f'ArtSource/raw/seal/{n}.png').convert('RGB')).astype(int);r,g,b=q[...,0],q[...,1],q[...,2]
    m=~((r-g>60)&(b-g>60)&(abs(r-b)<90));m=nd.binary_opening(m);return np.dstack([q,m*255]).astype('uint8')
def save(a,n):
    ys,xs=np.where(a[...,3]>0);a=a[ys.min():ys.max()+1,xs.min():xs.max()+1];Image.fromarray(a).save(O+n+'.png');print(n,a.shape)
a=key('shipwreck');H,W=a.shape[:2];rs=np.random.RandomState(4)
# 割れ目：板の幅（約 26）ごとに、ぎざぎざに折れる
ys=np.arange(H);st=np.repeat(rs.randint(-34,34,H//26+1),26)[:H];ln=W*.53+(ys-H*.5)*-.10+st
X=np.arange(W)[None,:];d=X-ln[:,None]
for n,m,e in(('ship_bow',d<0,-d),('ship_stern',d>=0,d)):
    b=a.copy();b[...,3]=np.where(m,b[...,3],0);lb,k=nd.label(b[...,3]>0);z=nd.sum(b[...,3]>0,lb,range(k+1));b[...,3]=np.where(z[lb]>4000,b[...,3],0)
    f=np.clip(e/70,0,1)[...,None]*.4+.6;b[...,:3]=(b[...,:3]*np.where(m[...,None],f,1)).astype('uint8')   # 割れ口は暗い
    save(b,n)
save(key('lantern_post'),'lantern')
