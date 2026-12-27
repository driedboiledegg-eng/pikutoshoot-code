#!/usr/bin/env python3
# ボスの黒塗りの間だけの影（2026-12-27 開発者「B で行きます」。docs/BOSS_ART_PROMPTS.md「1 章の 4 人」）
#   本当の姿の絵は顔が出ているので、そのまま黒く塗ると頭の形で人だと分かる。頭を戦いの姿の覆いに替えた影を作る
#   使い方：python3 Tools/make_boss_shade.py <敵の名前> → Assets/Resources/BossArt/<敵の名前>_影.png（透け具合だけ使う）
#   形は下の SHAPES に、仕上げ済みの絵の点の位置で書く。remove＝消す所、add＝足す所（多角形）
import math, os, sys, unicodedata
from PIL import Image, ImageDraw

def slab(cx, cy, r, gap=(-1.0, -.62), deep=.17):
    """欠けた石の板：ふちの小さなでこぼこと、大きな欠け 1 つ"""
    out = []
    for i in range(240):
        a = i / 240 * 2 * math.pi - math.pi
        k = 1 + .012 * math.sin(a * 17) + .01 * math.sin(a * 31 + 1)
        if gap[0] < a < gap[1]: k -= deep * math.sqrt(math.sin((a - gap[0]) / (gap[1] - gap[0]) * math.pi))
        out.append((cx + r * k * math.cos(a), cy + r * k * math.sin(a) * .97))
    return out

SHAPES = {
    # 背中の石の板は消し（頭にあるはずなので）、頭を同じ板にする
    "村長": dict(remove=[[(640, 300), (735, 362), (800, 418), (845, 452), (905, 515), (985, 622), (1024, 640), (1024, 180), (640, 180)]],
               add=[slab(500, 212, 212)]),
}

name = unicodedata.normalize("NFC", sys.argv[1])
root = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets", "Resources", "BossArt")
a = Image.open(os.path.join(root, name + ".png")).getchannel("A").point(lambda v: 255 if v > 127 else 0)
d = ImageDraw.Draw(a)
for p in SHAPES[name]["remove"]: d.polygon(p, fill=0)
for p in SHAPES[name]["add"]: d.polygon(p, fill=255)
a = a.resize((a.width // 2, a.height // 2), Image.LANCZOS)
im = Image.new("RGBA", a.size, (0, 0, 0, 255)); im.putalpha(a)
out = os.path.join(root, name + "_影.png"); im.save(out, optimize=True)
print("書き出した：", os.path.relpath(out), im.size, os.path.getsize(out) // 1024, "KB")
