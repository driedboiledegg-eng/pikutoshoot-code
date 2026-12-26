# 生成した絵（赤紫の背景）を、背景の 1 枚に置く部品にする。まだ絵が無い時は pose/ の下絵を使う（c1_2_strip.py・c1_3_strip.py）
import os,numpy as np
from PIL import Image,ImageFilter
from scipy import ndimage as nd
import softtree as T_
from c0_strip import L3
from c_ground import R
RAW=R+'ArtSource/raw/ch1/';ART={}
def pic(n,box,wide,flip=0,cut=.5):                                                  # 切り出して幅 wide ドットに縮める。返り値＝(絵, 足元の x, 足元の y)
    if n not in ART:p=RAW+n+'.png';ART[n]=np.array(Image.open(p if os.path.exists(p) else RAW+'pose/'+n+'_guide.png').convert('RGB')).astype(float)
    a=ART[n];h,w=a.shape[:2];a=a[int(box[1]*h):int(box[3]*h),int(box[0]*w):int(box[2]*w)];al=np.where(np.minimum(a[...,0],a[...,2])-a[...,1]>60,0.,1.);al=al*(nd.uniform_filter(al,5)>.3)
    ys,xs=np.where(al>0);a,al=a[ys.min():ys.max()+1,xs.min():xs.max()+1],al[ys.min():ys.max()+1,xs.min():xs.max()+1];tw,th=wide,round(al.shape[0]*wide/al.shape[1])
    q=lambda m:np.array(Image.fromarray(m.astype('float32')).resize((tw,th),Image.BOX));A=q(al);c=np.dstack([q(a[...,i]*al)/np.maximum(A,1e-3) for i in range(3)])
    c=np.array(Image.fromarray(np.clip(c,0,255).astype('uint8')).filter(ImageFilter.UnsharpMask(1,45,2))).astype(float);mg=np.minimum(c[...,0],c[...,2])-c[...,1];c[...,2]-=np.maximum(mg-4,0)*.9;c[...,0]-=np.maximum(mg-14,0)*.5
    c[...,2]=np.where(c[...,0]>=c[...,1],np.minimum(c[...,2],c[...,1]*.98),c[...,2]);c[...,0]=np.minimum(c[...,0],c[...,1]*1.30+4)                               # 背景色の赤紫が残った、赤い縁を取る（赤は敵の攻撃の色）
    L=(c@L3)[...,None];o=np.dstack([L+(c-L)*.86,(A>cut)*255. if cut else np.where(A>.86,1,np.where(A>.06,np.round(A*5)/5,0))*255.]);o=o[:,::-1].copy() if flip else o;T_.CROWN[id(o)]=np.zeros((th,tw),bool);return o,tw/2,th-1
