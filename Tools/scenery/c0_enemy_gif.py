# 0 章の灯りの敵を、封印跡の見本（bg.png）の上で動かした GIF にする。敵の絵は、確認用の道具（mono）が書き出した rgba を読む
#   使い方：python3 c0_enemy_gif.py <rgba のあるフォルダー>
import sys,numpy as np
from PIL import Image
from c_ground import R,slime
D=sys.argv[1];O=R+'ArtSource/work/c0_1/';Y0,HH=108,250;K=3;PX,PY=112,288
bg=Image.open(O+'bg.png').convert('RGB').crop((0,Y0,224,Y0+HH)).resize((224*K,HH*K),0);bg=np.array(bg).astype(float);H,W=bg.shape[:2];yy,xx=np.mgrid[0:H,0:W]
def over(im,a,x,y):
    x,y=int(round(x)),int(round(y));h,w=a.shape[:2];X0,Y_=max(0,x),max(0,y);X1,Y1=min(W,x+w),min(H,y+h)
    if X1>X0 and Y1>Y_:s=a[Y_-y:Y1-y,X0-x:X1-x];m=s[...,3]>110;im[Y_:Y1,X0:X1][m]=s[m][:,:3]
def shadow(im,x,y,w):m=np.hypot((xx-x)/w,(yy-y)/(w*.36))<1;im[m]*=.58
s=np.array(Image.fromarray(np.clip(slime(1),0,255).astype('uint8')).resize((28*K,int(slime(1).shape[0]*K)),0)).astype(float)
# 種類（0 名もなき民・1 弓・2 槍）・歩き終わりの足元（見本の画面の座標）・向き（1＝左向き）
E=[(0,140,240,1),(1,52,252,-1),(2,178,304,1)];L={k:np.loadtxt(f'{D}/{k}.txt') for k in range(3)}
fr=[];still={}
for n in range(0,270,2):
    im=bg.copy();P=[]
    for k,x,y,f in E:
        t=L[k][n];e=L[k][140];fx=x*K+(t[0]-e[0])*2*f;fy=(y-Y0)*K+(t[1]-e[1])*2;P.append((fy,k,fx,f,t))
    for fy,k,fx,f,t in P:   # 地面を照らす灯り
        lx,ly=fx+(t[2]-88)*2*f,fy+2;d=np.hypot((xx-lx)/150,(yy-ly)/86);g=np.ceil(np.clip(1-d,0,1)**1.5*7)/7*t[4]*.5;im+=(np.array([255,176,92])*(.30+im/300))*g[...,None]*.62
        shadow(im,fx,fy,34 if k==0 else 38)
    shadow(im,PX*K,(PY-Y0+5)*K,40);P.append(((PY-Y0+4)*K,9,0,0,None))
    for fy,k,fx,f,t in sorted(P,key=lambda q:q[0]):
        if k==9:over(im,s,(PX-14)*K,(PY-Y0-13)*K);continue
        i=Image.frombytes('RGBA',(170,190),open(f'{D}/{k}_{n:03}.rgba','rb').read()).transpose(1);i=i.transpose(0) if f<0 else i;a=np.array(i.resize((340,380),0)).astype(float);over(im,a,fx-(88 if f>0 else 82)*2,fy-300)
    for fy,k,fx,f,t in P:
        if k==9:continue
        lx,ly=fx+(t[2]-88)*2*f,fy-(150-t[3])*2;d=np.hypot(xx-lx,yy-ly)/62;g=np.ceil(np.clip(1-d,0,1)**2*6)/6*t[4]*.42;im+=(np.array([255,190,110])-im*.4)*g[...,None]
    im=Image.fromarray(np.clip(im,0,255).astype('uint8'));fr.append(im)
    if n in(60,146,156,250):still[n]=im
# 色の表：面積の小さい灯りの橙と自機の水色が灰色に落ちないよう、鮮やかな所だけの表と、全体の表を合わせる
def table(px,n):
    px=px[:len(px)//256*256].reshape(-1,256,3).astype('uint8');return Image.fromarray(px).quantize(n,dither=0).getpalette()[:n*3]
px=np.concatenate([np.array(fr[k]).reshape(-1,3) for k in(20,73,78,125)]).astype(int);v=px.max(1)-px.min(1);warm=px[(px[:,0]-px[:,2]>45)];cool=px[(v>70)&(px[:,2]>px[:,0])]
pal=Image.new('P',(1,1));pal.putpalette((table(px,96)+table(warm,72)+table(cool,20)+[0]*768)[:768])
q=[f.quantize(palette=pal,dither=0) for f in fr];q[0].save(O+'enemies.gif',save_all=True,append_images=q[1:],duration=67,loop=0,optimize=False)
o=Image.new('RGB',(W*3+20,H));[o.paste(still[n],(j*(W+10),0)) for j,n in enumerate((60,146,250))];o.save(O+'enemies.png')
still[146].convert('L').save(O+'enemies_gray.png');import os;print(len(fr),W,H,os.path.getsize(O+'enemies.gif')//1024,'KB')
