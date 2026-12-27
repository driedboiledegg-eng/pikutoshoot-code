# 生成した 1 枚（4×3・マゼンタ）から 1 章のスキルの絵 11 個を切り出す。全部同じ大きさのマスで切り、縮めてから縁を固める
#   python3 Tools/skill_icons/cut.py <1 枚の絵> <出力フォルダ> [ドット数=74]
import sys, os, numpy as np
from PIL import Image
NAMES=['FoxTrick','BoarCharge','HareDodge','CrowFlock','StarFire','Howl','BearRage','Rally','PrayerLight','HalfDemon','BeastCall']
src,out,n=sys.argv[1],sys.argv[2],int(sys.argv[3]) if len(sys.argv)>3 else 74
os.makedirs(out,exist_ok=True); im=np.asarray(Image.open(src).convert('RGB')).astype(float)
def key(a,dome):
    r,g,b=a[...,0],a[...,1],a[...,2]; m=np.minimum(r,b)-g          # マゼンタの強さ
    al=np.clip((225-m)/110,0,1)
    if dome:                                                           # 祈りの灯：光の膜がマゼンタを透かして紫になった所は抜く
        al=np.where((m>45)&(np.abs(r-b)<60),0,al)
    c=a.copy(); s=np.clip(m,0,None)*(al<1)                             # ふちに混ざったマゼンタを引く
    c[...,0]-=s; c[...,2]-=s
    return np.clip(c,0,255),al
for i,name in enumerate(NAMES):
    x0,y0=i%4*384,int(i//4*341.33); a=im[y0:y0+341,x0:x0+384].copy()
    if name=='CrowFlock': a=a[34:304,46:352]                              # 小さい印でも読めるように、大きい 1 羽に寄せる
    if name=='HalfDemon':                                                  # 獣使いの姿で作り直した 1 枚（無ければ元の表のまま）
        p=os.path.join(os.path.dirname(src),'skill_icon_half_demon.png')
        if os.path.exists(p): a=np.asarray(Image.open(p).convert('RGB').crop((130,0,1254,1100))).astype(float)   # 顔と角を大きく（外套の裾は切る）
    c,al=key(a,name=='PrayerLight')
    ys,xs=np.where(al>.5); l,r,t,b=xs.min(),xs.max()+1,ys.min(),ys.max()+1
    side=max(r-l,b-t); q=np.zeros((side,side,4)); oy=(side-(b-t))//2; ox=(side-(r-l))//2
    q[oy:oy+b-t,ox:ox+r-l,:3]=c[t:b,l:r]*al[t:b,l:r,None]; q[oy:oy+b-t,ox:ox+r-l,3]=al[t:b,l:r]*255
    ch=[np.asarray(Image.fromarray(q[...,k].astype('float32')).resize((n,n),Image.BOX)) for k in range(4)]
    A=ch[3]/255; rgb=np.stack([ch[k]/np.maximum(A,.01) for k in range(3)],-1)
    r_,g_,b_=rgb[...,0],rgb[...,1],rgb[...,2]                              # 残った桃色・紫のにごりを消す（青い絵は青へ、ほかは暖かい色へ）
    if name in ('BoarCharge','Howl'): r_=np.minimum(r_,g_)
    elif name in ('CrowFlock','StarFire','HalfDemon'):
        cool=b_>r_; r_=np.where(cool,np.minimum(r_,g_+(b_-g_)*.45),r_); b_=np.where(~cool,np.minimum(b_,g_),b_)
    else: b_=np.where(r_>g_,np.minimum(b_,g_*(.86 if name=='FoxTrick' else .97)),b_)
    rgb=np.stack([r_,g_,b_],-1)
    if name=='CrowFlock':                                  # 暗いボタンの上で沈まないように、暗い紫だけ持ち上げる
        L=rgb.max(-1,keepdims=True); up=np.clip((130-L)/130,0,1)*(rgb[...,2:3]>rgb[...,0:1]*1.08)
        rgb=rgb+up*np.array([34,26,62])*(L>26)
    o=np.dstack([np.clip(rgb,0,255),np.where(A>.5,255,0)]).astype('uint8')
    Image.fromarray(o).save(f'{out}/{name}.png'); print(name,r-l,b-t)
