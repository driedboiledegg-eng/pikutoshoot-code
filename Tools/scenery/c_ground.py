# 背景の細かさ比べ：同じ配置を 1 ユニット 32 / 64 ドットで描く（座標は 32 ドットの時の値）
import numpy as np,math,glob
from PIL import Image,ImageDraw,ImageFont,ImageFilter
import os
R=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))+'/';D=R+'ArtSource/work/world_c2_4/gif/';S=R+'ArtSource/work/scenery_tmp/';os.makedirs(S+'bw',exist_ok=True)
W,H,OY=180,240,62;F=ImageFont.truetype('/System/Library/Fonts/ヒラギノ角ゴシック W6.ttc',26)
class Nz:
    def __init__(s,seed):s.g=np.random.RandomState(seed).rand(256,256)
    def __call__(s,x,y):
        i=np.floor(x).astype(int);j=np.floor(y).astype(int);u=x-i;v=y-j;u=u*u*(3-2*u);v=v*v*(3-2*v);g=lambda a,b:s.g[b%256,a%256]
        return (g(i,j)*(1-u)+g(i+1,j)*u)*(1-v)+(g(i,j+1)*(1-u)+g(i+1,j+1)*u)*v
    def f(s,x,y,o=3):
        t=0;a=.5;n=0
        for k in range(o):t=t+a*s(x*2**k+k*17,y*2**k+k*31);n+=a;a/=2
        return t/n
n1,n2,n3,n4=[Nz(i) for i in (3,11,23,37)]
C=lambda h:np.array([h>>16,h>>8&255,h&255],float)
def ramp(cs,v):
    cs=np.array([C(c) for c in cs]);return cs[np.clip(np.round(v),0,len(cs)-1).astype(int)]
WATER=[0x2a434a,0x304e54,0x38595e,0x416567,0x4c7270,0x5a8079,0x6a9084]
STONE=[0x2c312f,0x3d4440,0x505852,0x676e65,0x7f8478,0x989a8a]
MOSS=[0x28341f,0x374628,0x495a33,0x5d6f40]
SAND=[0x3c3f36,0x4c4e42,0x5d5d4e,0x6d6b59]
def stone(im,cx,cy,rx,ry,k,seed,water=0,moss=.0,a=1):
    h,w=im.shape[:2];x0,x1=max(0,int((cx-rx-2)*k)),min(w,int((cx+rx+3)*k));y0,y1=max(0,int((cy-ry-2)*k)),min(h,int((cy+ry+3)*k))
    if x0>=x1 or y0>=y1:return
    X,Y=np.meshgrid((np.arange(x0,x1)+.5)/k,(np.arange(y0,y1)+.5)/k);dx=(X-cx)/rx;dy=(Y-cy)/ry
    ang=np.arctan2(dy,dx);r=np.hypot(dx,dy)/(1+.16*(n1(ang*1.3+seed*7,seed*3.1+0*ang)-.5)*2);m=r<1
    z=np.sqrt(np.clip(1-r*r,0,1));v=2.3-dx*.9-dy*1.7+z*.7+(n2.f(X*.22+seed,Y*.3,3)-.5)*3.0
    v=np.where((dy>.45)&(r>.55),v-1.1,v);c=ramp(STONE,v)
    g=(n3.f(X*.13+seed*5,Y*.16,3)>1-moss)&(dy<.5);c[g]=ramp(MOSS,v-1)[g]
    p=im[y0:y1,x0:x1];al=np.where(m,a,0)[...,None]
    if water:
        s=(np.hypot((X-cx-1)/(rx*1.12),(Y-cy-ry*.35)/(ry*1.0))<1)&~m;p[s]*=.72
    p[:]=p*(1-al)+c*al
def load(raw,size,k,lit=.84,sat=.62):
    i=Image.open(raw).convert('RGBA');full=i.crop(i.getbbox()).size
    if 'watch' not in raw:   # 元絵に描かれている水と紫の縁を外し、離れた小片も消す
        from scipy import ndimage as nd
        q=np.array(i);f=q.astype(int);wet=(f[...,2]>f[...,0]+3)|((f[...,2]>f[...,1]+3)&(f[...,2]>f[...,0]-12));wet=nd.binary_dilation(wet&(q[...,3]>0),iterations=2)
        q[...,3]=np.where(wet,0,q[...,3]);lb,n=nd.label(nd.binary_opening(q[...,3]>120,iterations=2));sz=nd.sum(lb>0,lb,range(1,n+1));keep=np.isin(lb,1+np.where(sz>sz.max()*.12)[0]);keep=nd.binary_dilation(keep,iterations=3);q[...,3]=np.where(keep,q[...,3],0);i=Image.fromarray(q)
    b=i.getbbox();size=(size[0]*(b[2]-b[0])/full[0],size[1]*(b[3]-b[1])/full[1]);i=i.crop(i.getbbox()).resize((round(size[0]*k),round(size[1]*k)),Image.BOX)
    a=np.array(i).astype(float);l=(a[...,:3]@np.array([.3,.59,.11]))[...,None];a[...,:3]=(l+(a[...,:3]-l)*sat)*lit;a[...,3]=np.where(a[...,3]>120,255,0);return a
def paste(im,a,x,y,al=1):
    x,y=round(x),round(y);h,w=a.shape[:2];X0,Y0=max(0,x),max(0,y);X1,Y1=min(im.shape[1],x+w),min(im.shape[0],y+h)
    if X0>=X1 or Y0>=Y1:return
    s=a[Y0-y:Y1-y,X0-x:X1-x];q=s[...,3:]/255*al;p=im[Y0:Y1,X0:X1];p[:]=p*(1-q)+s[...,:3]*q
P=R+'ArtSource/work/c2_river_%s/pieces/c2_river_%s_00.png'
PROPS=[('watch_post',(88,127),140,132,0),('reeds',(54,70),4,220,1),('reeds',(46,60),172,150,1),('boat',(112,90),142,300,0),('reeds',(54,70),172,322,1)]
BARS=[(146,118,50,34),(22,205,40,30),(165,300,34,24)]
def ground(k):
    w,h=W*k,H*k;X,Y=np.meshgrid((np.arange(w)+.5)/k,(np.arange(h)+.5)/k+OY)
    v=np.zeros((h,w))
    for a,b,c,d in BARS:v=np.maximum(v,1.25-((X-a)/c)**2-((Y-b)/d)**2)
    ht=v+(n1.f(X/26,Y/26,4)-.5)*1.1-.62   # 0 より上が陸
    ht-=.5*np.clip(1-((X-98)/30)**2-((Y-150)/40)**2,0,1)
    im=np.zeros((h,w,3))
    # 水：大きな塊の色。深さで 1 段ずつ。流れに沿って縦に伸ばす
    dep=np.clip(ht+.62,-.3,.65);wv=.6+dep*6.2+(n2.f(X/30,Y/70,3)-.5)*3.4;im[:]=ramp(WATER,wv)
    rnd=np.random.RandomState(5)   # 沈んだ石：群れでまばらに。水の色に溶かす
    for i in range(190):
        x,y=rnd.rand()*W,rnd.rand()*H;r=2+rnd.rand()**2*7;q=n4(np.array(x/34),np.array((y+OY)/34))
        if q<.5:continue
        stone(im,x,y,r,r*.68,k,i,0,.25,.16+.3*(q-.5)*2)
    # 流れの筋
    fl=n3(X/7+n1(X/40,Y/40)*3,Y/46);t=n2(X/22,Y/60);ln=(np.abs(fl-.5)<.022)&(t>.56);im[ln]=im[ln]*.72+C(0x8fb0a6)*.28
    # 岸
    sh=(ht>-.075)&(ht<=0);im[sh]=im[sh]*.55+C(0x6e8a7c)*.45
    fo=(np.abs(ht+.085+(n1(X/5,Y/5)-.5)*.05)<.013)&(n2(X/9,Y/9)>.42);im[fo]=C(0x9fb8ac)
    L=ht>0;sv=1.5+np.clip(ht,0,.5)*3+(n3.f(X/9,Y/7,4)-.5)*3.2;sv=np.where(ht<.07,sv-1.3,sv);im[L]=ramp(SAND,sv)[L]
    cells=[]
    for i in range(900):
        x,y=rnd.rand()*W,rnd.rand()*H;hv=ht[int(y*k),int(x*k)]
        if hv>.03:cells.append((y,x,(1.1+rnd.rand()**3*5.2)*(1.15 if hv<.25 else .8),i))
    for y,x,r,i in sorted(cells):stone(im,x,y,r,r*.72,k,i,1,.3)
    mo=L&(n4.f(X/20+9,Y/16,4)>.56)&(ht>.14);im[mo]=ramp(MOSS,.6+(n2.f(X/3.2,Y/2.6,2))*3)[mo]
    for i,(x,y) in enumerate([(88,307),(95,275),(88,243),(97,210),(90,180),(84,110),(90,78)]):
        stone(im,x,y-OY-6,12.5,7,k,i+60,1,.42)
        e=(np.abs(np.hypot((X-x)/15.5,(Y-y+4.5)/9)-1)<.035)&(Y>y-3)&(n1(X/4,Y/4)>.4);im[e]=im[e]*.5+C(0xa2bbb0)*.5
    post=load(P%('post','post'),(20,30),k)
    ph,pw=post.shape[:2];px,py=np.meshgrid((np.arange(pw)+.5)/k,(np.arange(ph)+.5)/k);mid=pw/k/2   # 境の杭の白い布
    cl=((py>6)&(py<10)&(post[...,3]>0))|((px>mid)&(px<mid+3.2)&(py>=9)&(py<16-(px-mid)*.5)&(post[...,3]>0));post[cl,:3]=ramp([0x7d7b6a,0x9b9884,0xb7b39c],2-(px-mid)*.35-(py>9)*.4)[cl]
    items=[(load(P%(n,n),sz,k),x,y,r) for n,sz,x,y,r in PROPS]+[(post,x,y,0) for x,y in((8,150),(42,156),(76,153),(112,162))]
    st=np.zeros((40*k,26*k,4));sx,sy=np.meshgrid((np.arange(26*k)+.5)/k-13,(np.arange(40*k)+.5)/k)   # 石碑
    wd=8.6+np.minimum(sy,8)*.28+(n1(sy/5,sy*0)-.5)*2;m=(np.abs(sx)<wd)&(sy>np.abs(sx+2)*.45+1)
    q=3.1-(sx/wd)*1.1+(n2.f(sx/4,sy/5,4)-.5)*3.4;q=np.where(sx>wd-3,q-1.4,q);q=np.where(sx<-wd+2,q+.9,q);vv=(sy-20)/10;lw=(1-vv*vv)*5.2
    cut=(np.abs(sx)<lw)&((np.abs(sx)>lw-1.1)|(np.abs(sx)<.6));q=np.where(cut,q-1.5,q);c=ramp(STONE,q);g=n3.f(sx/6+9,sy/7,3)+sy/90>.78;c[g]=ramp(MOSS,q-1)[g];st[...,:3]=c;st[...,3]=m*255
    items.append((st,36,206,0))
    for a,x,y,_ in items:   # 映り込み（水の上だけ）
        f=a[::-1].copy();f[...,:3]=f[...,:3]*.45+C(0x24393d)*.55
        for r in range(f.shape[0]):f[r]=np.roll(f[r],int(round(math.sin(r/k*.5)*1.1*k*.6)),0)
        t=np.zeros((h,w,4));paste4=t.copy();
        xx,yy=round(x*k-a.shape[1]/2),round((y-OY)*k)
        f=f[:int(44*k)];f[...,3]*=np.linspace(1,0,f.shape[0])[:,None];l=im.copy();paste(l,f,xx,yy,.5);wm=(ht<-.02);im[wm]=l[wm]
    for a,x,y,_ in sorted(items,key=lambda o:o[2]):
        e=np.hypot((X-x-2)/(a.shape[1]/k*.46),(Y-y+2)/5.5)<1;im[e]*=.68
        paste(im,a,x*k-a.shape[1]/2,(y-OY)*k-a.shape[0])
    ray=np.clip(1-(X+(Y-OY)*.7)/260,0,1)*np.round(np.clip((n2((X-Y*.45)/26,X*0+3)-.35)*2,0,1)*5)/5;im+= (C(0xd8d2b0)-im)*(ray*.13)[...,None]
    return np.clip(im,0,255)
def slime(k):
    w,h=28*k,19*k;x,y=np.meshgrid((np.arange(w)+.5)/k-14,(np.arange(h)+.5)/k);a=np.zeros((h,w,4));r=np.hypot(x/13,(y-18.5)/17.6);m=(r<1)&(y<18.3)
    c=ramp([0x1f5467,0x2a6b80,0x358299,0x49a0b4],1.6-x*.07-(y-10)*.11);c[r>.9]=C(0x76e2e8);e=(np.abs(np.abs(x+1)-4)<1.5)&(np.abs(y-10)<2.5);c[e]=C(0xeefafa)
    s=np.hypot((x+6)/2.4,(y-5.5)/1.4)<1;c[s]=C(0xa8eef0);a[...,:3]=c;a[...,3]=m*255;return a
def art(n):
    i=Image.open(glob.glob(R+'Assets/assets/weapons/**/'+n,recursive=True)[0]).convert('RGBA');return i.crop(i.getbbox())
def rotated(im,u,deg,k,big=8):   # u＝高さ（ユニット）。回してから画面のドットへそろえる
    s=u*32*big/im.height;i=im.resize((max(1,round(im.width*s)),round(im.height*s)),0).rotate(deg,resample=0,expand=True);i=i.resize((round(i.width*k/big),round(i.height*k/big)),Image.BOX)
    a=np.array(i).astype(float);a[...,3]=np.where(a[...,3]>110,255,0);return a
bow=lambda i:(lambda t:t.crop(t.getbbox()))(Image.frombytes('RGBA',(170,190),open(f'{S}bw/r{i}.rgba','rb').read()).transpose(1))
PX,PY=92,232-OY;WP=[('sword',1.18*1.4,1.4,335),('staff',1.19*1.4,.95,215),('bow',2.3,1.35,115)]
def new(k):
    im=ground(k);s=slime(k);e=np.array(s);paste(im,s,PX*k-14*k,(PY-13)*k)
    for n,u,r,a in WP:
        i=bow(k//1-1) if n=='bow' else art({'sword':'c2_slender_sword_00.png','staff':'ch2_sapling_staff_idle.png'}[n]);t=rotated(i,u,a if n=='bow' else a-90,k)
        q=math.radians(a);paste(im,t,(PX+math.cos(q)*r*32)*k-t.shape[1]/2,(PY-6-math.sin(q)*r*32)*k-t.shape[0]/2)
    return Image.fromarray(im.astype('uint8')).resize((W*4,H*4),0)
def old():
    b=Image.open(S+'gif/bg/000.png').convert('RGB');sl=b.crop((40,210,68,228)).convert('RGBA');m=Image.new('L',sl.size,0);ImageDraw.Draw(m).pieslice((1,1,26,32),180,360,fill=255);m.paste(0,(0,17,28,18));sl.putalpha(m)
    b.paste(b.crop((92,226,124,248)),(40,226));u=b.crop((8,208,36,229));mm=Image.new('L',u.size,0);ImageDraw.Draw(mm).ellipse((0,1,27,27),fill=255);b.paste(u,(40,208),mm);c=b.crop((0,OY,W,OY+H)).resize((W*4,H*4),0);t=sl.resize((112,72),0);c.paste(t,(PX*4-56,PY*4-52),t)
    for n,u,r,a in WP:
        i=bow(0) if n=='bow' else art({'sword':'c2_slender_sword_00.png','staff':'ch2_sapling_staff_idle.png'}[n]);s=u*128/i.height;t=i.resize((round(i.width*s),round(i.height*s)),0).rotate(a if n=='bow' else a-90,resample=0,expand=True)
        q=math.radians(a);c.paste(t,(round((PX+math.cos(q)*r*32)*4-t.width/2),round((PY-6-math.sin(q)*r*32)*4-t.height/2)),t)
    return c
if __name__=='__main__':
    ps=[('今の見本（細かさがばらばら）',old()),('A　全部 32 ドット',new(1)),('B　全部 64 ドット',new(2))]
    o=Image.new('RGB',(W*4*3+24,H*4+52),(24,22,28));d=ImageDraw.Draw(o)
    for i,(n,p) in enumerate(ps):o.paste(p,(i*(W*4+12),52));d.text((i*(W*4+12)+W*2,26),n,font=F,fill=(240,228,204),anchor='mm')
    o.save(D+'ground_dots.png');print(o.size)
