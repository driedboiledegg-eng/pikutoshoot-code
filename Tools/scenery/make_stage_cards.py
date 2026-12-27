#!/usr/bin/env python3
"""面の札の絵を、今の背景（Assets/Resources/Scenery/<面>/）から切り出す。
  Assets/Resources/UI/Stages/<名前>.png       … マップの札・図鑑（小さい）
  Assets/Resources/UI/Stages/Wide/<名前>.png  … ステージ詳細の横長の窓（StageDetailView）
使い方: python3 Tools/scenery/make_stage_cards.py [書き出す Resources/UI/Stages の場所]
背景を描き直したら、これも走らせる。"""
import os, sys
from PIL import Image, ImageEnhance

# 面: (名前, 使う絵, 横長の真ん中 x, y, 幅, 小さい絵の真ん中 x, y, 幅, 明るさ)
CARDS = {
    'C1_Stage01': ('beach', 'strip', 330, 520, 500, 330, 520, 320, 1.10),
    'C1_Stage02': ('wild_forest', 'strip', 336, 530, 500, 340, 535, 270, 1.15),
    'C1_Stage03': ('beast_trail', 'strip', 350, 530, 500, 365, 530, 260, 1.15),
    'C1_Stage04': ('village_gate', 'last', 320, 985, 500, 320, 985, 290, 1.12),
    'C1_Stage05': ('farm', 'strip', 330, 480, 556, 330, 480, 400, 1.05),
    'C1_Stage06': ('plaza', 'strip', 362, 635, 556, 410, 640, 300, 1.05),
    'C1_Stage07': ('village_center', 'strip', 340, 560, 600, 420, 565, 300, 1.05),
    'C1_Stage08': ('chief_house', 'strip', 290, 425, 556, 210, 425, 290, 1.12),
    'C1_Stage09': ('forest_road', 'strip', 360, 790, 520, 365, 785, 270, 1.10),
    'C1_Stage10': ('deep_forest', 'strip', 320, 1010, 500, 320, 1015, 290, 1.20),
    'C1_Stage11': ('forest_depths', 'strip', 340, 690, 500, 390, 690, 270, 1.20),
    'C1_Stage12': ('beast_lair', 'last', 320, 935, 460, 320, 960, 330, 1.35),
    'C2_Stage04': ('ch2_ford', 'strip', 335, 435, 520, 335, 435, 320, 1.35),
}
WIDE, SMALL = 926 / 348, 236 / 150
SMALL_W = 118   # マップの札の窓（236×150）で、1 ドットがちょうど 2 倍


def picture(stage, kind):
    d = f'Assets/Resources/Scenery/{stage}/{kind}'
    a = Image.open(d + '.png').convert('RGB').convert('RGBA')   # 透明度は水の深さなので捨てる
    if os.path.exists(d + '_over.png'):
        a.alpha_composite(Image.open(d + '_over.png').convert('RGBA'))
    return a.convert('RGB')


def crop(a, cx, cy, w, ratio):
    h = round(w / ratio)
    x = min(max(0, cx - w // 2), a.width - w)
    y = min(max(0, cy - h // 2), a.height - h)
    return a.crop((x, y, x + w, y + h))


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else 'Assets/Resources/UI/Stages'
    os.makedirs(out + '/Wide', exist_ok=True)
    for stage, (name, kind, wx, wy, ww, sx, sy, sw, light) in CARDS.items():
        a = ImageEnhance.Brightness(picture(stage, kind)).enhance(light)
        crop(a, wx, wy, ww, WIDE).save(f'{out}/Wide/{name}.png')
        # 倒した面は右下に「討伐済」の判子が重なるので、見せ場を少し左上に寄せる
        s = crop(a, sx + sw // 12, sy + sw // 16, sw, SMALL).resize((SMALL_W, round(SMALL_W / SMALL)), Image.LANCZOS)
        ImageEnhance.Contrast(s).enhance(1.12).save(f'{out}/{name}.png')


main()
