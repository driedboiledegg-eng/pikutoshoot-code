"""4 面の説明（GateLesson）に使う実際の画面の絵を切り抜く。
使い方: python3 Tools/cut_guide_photos.py <弓の場面のフォルダ> <鍬の場面のフォルダ> <出す所>
元は 1080×2340 で撮った画面（f0000.jpg）。敵や画面の見た目を変えたら撮り直し、下の番号を合わせる。"""
import sys
from PIL import Image,ImageDraw
W,H=504,408; BW,BH=864,700                      # 出す大きさ・切り抜く大きさ
SHOT,SWEEP,OUT=sys.argv[1:4]
# 名前: (場面, 切り抜く左上, ゲージを撮る場面)
P={SHOT:{'shot_1a':(1204,(196,1040),0),'shot_1b':(1227,(196,1040),0),'shot_2a':(995,(90,560),0),'shot_2b':(1002,(90,560),0),'shot_3a':(1010,(30,400),1009),'shot_3b':(1275,(30,400),1257)},
   SWEEP:{'sweep_1a':(875,(108,1130),0),'sweep_1b':(915,(108,1130),0),'sweep_2a':(940,(108,540),0),'sweep_2b':(951,(108,680),0),'sweep_3a':(958,(108,560),958),'sweep_3b':(1215,(108,560),1202)}}
for d,t in P.items():
    for k,(f,(x,y),g) in t.items():
        im=Image.open(f'{d}/f{f:04d}.jpg').convert('RGB'); a=im.crop((x,y,x+BW,y+BH)).resize((W,H),Image.LANCZOS)
        if g:   # 左上に、ボスの名札とゲージを拡大して重ねる
            z=Image.open(f'{d}/f{g:04d}.jpg').convert('RGB'); w=440; s=Image.new('RGB',(w,104),(20,16,22))
            s.paste(z.crop((18,8,632,106)).resize((w,70),Image.LANCZOS),(0,0))
            s.paste(z.crop((14,121,531,130)).resize((w-12,22),Image.NEAREST),(6,76))   # ゲージは太く、名札と同じ幅に
            a.paste(Image.new('RGB',(s.width+8,s.height+8),(255,210,90)),(8,8)); a.paste(s,(12,12))
        a.save(f'{OUT}/{k}.png')
