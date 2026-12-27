#!/usr/bin/env python3
# ボスの黒塗りの間だけの影（2026-12-27 開発者「B で行きます」。docs/BOSS_ART_PROMPTS.md「1 章の 4 人」）
#   本当の姿の絵は顔が出ているので、そのまま黒く塗ると頭の形で人だと分かる。頭を戦いの姿の覆いに替えた影を作る
#   使い方：python3 Tools/make_boss_shade.py <敵の名前> → Assets/Resources/BossArt/<敵の名前>_影.png（透け具合だけ使う）
#   形は下の SHAPES に、仕上げ済みの絵の点の位置で書く。remove＝消す所、add＝足す所（多角形）
import math, os, sys, unicodedata
import numpy as np
from scipy import ndimage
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

def curve(pts, wide):
    """だんだん細くなる曲がった形（角・触角）。pts＝通る点 3 つ、wide＝根もとの幅"""
    (x0, y0), (x1, y1), (x2, y2) = pts; left, right = [], []
    for i in range(41):
        t = i / 40; x = (1-t)**2*x0 + 2*t*(1-t)*x1 + t*t*x2; y = (1-t)**2*y0 + 2*t*(1-t)*y1 + t*t*y2
        dx = 2*(1-t)*(x1-x0) + 2*t*(x2-x1); dy = 2*(1-t)*(y1-y0) + 2*t*(y2-y1); n = math.hypot(dx, dy) or 1
        w = wide / 2 * (1 - t) ** .7
        left.append((x - dy/n*w, y + dx/n*w)); right.append((x + dy/n*w, y - dx/n*w))
    return left + right[::-1]

def tuft(pts, step=26, long=20):
    """毛の束のふち：線に沿って、下向きのとがった毛を並べる"""
    out = []; k = 0
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        n = max(1, int(math.hypot(x1-x0, y1-y0) / step))
        for i in range(n):
            t = i / n; x = x0 + (x1-x0)*t; y = y0 + (y1-y0)*t; out.append((x, y)); k += 1
            side = -1 if x < 512 else 1; g = long * (.6 + .4 * math.sin(k * 2.3))
            out.append((x + (x1-x0)/n*.55 + side * g, y + (y1-y0)/n*.55 + g * .7))
    return out + [pts[-1]]

def droop(x, y, long, w, side):
    """下へ垂れて外へはねる、とがった葉 1 枚"""
    a = math.radians(90 - side * 38); dx, dy = math.cos(a), math.sin(a)
    return [(x - dy*w*.5, y + dx*w*.5), (x + dx*long*.45 - dy*w, y + dy*long*.45 + dx*w), (x + dx*long, y + dy*long),
            (x + dx*long*.45 + dy*w, y + dy*long*.45 - dx*w), (x + dy*w*.5, y - dx*w*.5)]

SHAPES = {
    # 髪と首を隠し、割れた木の皮の面を縦に高く。両わきは葉が垂れて肩へつながる。角は絵より大きく描く（絵は --top 48 で仕上げる）
    "魔族の動物使い": dict(remove=[[(180, 50), (440, 50), (440, 150), (180, 340)], [(520, 208), (610, 208), (610, 335), (500, 335)], [(470, 20), (620, 20), (620, 215), (483, 116)]],
                    add=[[(262, 120), (268, 52), (290, 26), (306, 66), (324, 78), (338, 30), (372, 8), (398, 16), (408, 62), (424, 74), (440, 34), (462, 48), (482, 110), (512, 190), (530, 230), (562, 310), (610, 400), (560, 470), (200, 470), (130, 400), (178, 300), (222, 200), (246, 150)]]
                    + [droop(*p) for p in ((248, 150, 105, 20, -1), (220, 215, 120, 24, -1), (186, 290, 95, 20, -1), (160, 345, 115, 24, -1),
                                           (508, 196, 105, 22, 1), (530, 262, 125, 25, 1), (562, 318, 100, 21, 1), (596, 366, 110, 22, 1))]
                    + [curve([(450, 160), (678, 168), (506, 2)], 84)]),
    # 背中の鐘と角は消し、角の付いた鐘を頭から被らせる
    "村の門番": dict(remove=[[(520, 0), (560, 120), (590, 250), (640, 335), (700, 362), (790, 392), (872, 452), (905, 490), (930, 545), (1024, 600), (1024, 0)]],
                add=[[(400, 64), (524, 64), (556, 76), (584, 98), (604, 130), (616, 170), (624, 230), (634, 290), (650, 340), (676, 384), (704, 410), (700, 430), (650, 446), (560, 456), (462, 460), (364, 456), (274, 446), (224, 430), (220, 410), (248, 384), (274, 340), (290, 290), (300, 230), (308, 170), (320, 130), (340, 98), (368, 76)],
                     curve([(325, 190), (205, 190), (232, 25)], 74), curve([(600, 190), (800, 150), (795, 390)], 80)],
                ring=[(462, 45, 42, 16)]),
    # 髪と首を隠し、毛に埋もれた蛾の頭にする（触角は絵の草の穂がそのまま残る）
    "聖職者_礼拝堂": dict(remove=[], add=[tuft([(268, 500), (292, 400), (318, 300), (330, 200), (372, 118), (440, 62), (515, 44), (590, 62), (660, 118), (700, 200), (712, 300), (740, 400), (780, 500)])]),
    # 背中の石の板は消し（頭にあるはずなので）、頭を同じ板にする
    "村長": dict(remove=[[(640, 300), (735, 362), (800, 418), (845, 452), (905, 515), (985, 622), (1024, 640), (1024, 180), (640, 180)]],
               add=[slab(500, 212, 212)]),
}

DIR = sys.argv[2] if len(sys.argv) > 2 else None   # 試す時の置き場所
name = unicodedata.normalize("NFC", sys.argv[1])
root = DIR or os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets", "Resources", "BossArt")
a = Image.open(os.path.join(root, name + ".png")).getchannel("A").point(lambda v: 255 if v > 127 else 0)
d = ImageDraw.Draw(a)
for p in SHAPES[name]["remove"]: d.polygon(p, fill=0)
for p in SHAPES[name]["add"]: d.polygon(p, fill=255)
for x, y, big, thick in SHAPES[name].get("ring", []): d.ellipse((x-big, y-big, x+big, y+big), outline=255, width=thick)
a = a.resize((a.width // 2, a.height // 2), Image.LANCZOS)
lab, n = ndimage.label(np.asarray(a) > 0)   # 髪の先などの、離れた小さなかけらを消す
size = np.bincount(lab.ravel()); a = Image.fromarray(np.where((size[lab] < 40) & (lab > 0), 0, np.asarray(a)).astype("uint8"))
im = Image.new("RGBA", a.size, (0, 0, 0, 255)); im.putalpha(a)
out = os.path.join(root, name + "_影.png"); im.save(out, optimize=True)
print("書き出した：", os.path.relpath(out), im.size, os.path.getsize(out) // 1024, "KB")
