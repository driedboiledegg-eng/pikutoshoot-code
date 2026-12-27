#!/usr/bin/env python3
# ボスの本当の姿の仕上げ（2026-12-26 開発者「AI 感が強い。対策しておきたい」。docs/BOSS_ART_PROMPTS.md「AI らしさを減らす」）
#   生成した絵を、どのボスも同じ手つきにそろえてゲームへ入れる：
#     なだらかな塗り → 筆のかすれのある 5 段の面／影 → 左上の光 1 つから決めた大きな黒／暗い色 → ゲームの青緑／線 → 光の側で細く途切れ、影の側で太い
#   使い方：python3 Tools/finish_boss_art.py <元の絵> <敵の名前> [--flat] [--shadow 0〜1] [--face x,y] [--out 書き出す所]
import argparse, os, unicodedata
import numpy as np
from PIL import Image
from scipy import ndimage as nd

ap = argparse.ArgumentParser()
ap.add_argument("src"); ap.add_argument("name")
ap.add_argument("--shadow", type=float, default=1.0, help="大きな影の強さ")
ap.add_argument("--face", default="0.43,0.2", help="顔の場所（左から, 上から。0〜1）。ここは影を浅く、線を残す")
ap.add_argument("--flat", action="store_true", help="線と平らな色だけの絵（型で作った絵）。元の線と色を残し、影・色味・かすれだけを足す")
ap.add_argument("--earth", type=float, default=0, help="桃色に寄った茶色を、土の茶色へ直す強さ（0〜1。肌とはっきりした赤は変えない）")
ap.add_argument("--top", type=int, default=0, help="上に足す余白（ドット）。黒塗りの影のほうが絵より高い時に使う")
ap.add_argument("--out")
o = ap.parse_args()
root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
out = o.out or os.path.join(root, "Assets", "Resources", "BossArt", unicodedata.normalize("NFC", o.name) + ".png")
rng = np.random.default_rng(7)

def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def lum(c): return c[..., 0] * .3 + c[..., 1] * .59 + c[..., 2] * .11
def noise(h, w, sy, sx, turn=0):
    n = nd.gaussian_filter(rng.standard_normal((h * 2, w * 2)), (sy, sx))
    if turn: n = nd.rotate(n, turn, reshape=False, order=1, mode="wrap")
    n = n[h // 2:h // 2 + h, w // 2:w // 2 + w]
    return n / n.std()

# ── 背景を抜く ──
a = np.asarray(Image.open(o.src).convert("RGB")).astype(float)
H, W = a.shape[:2]
pink = np.clip((np.minimum(a[..., 0], a[..., 2]) - a[..., 1]) / 255, 0, 1)
alpha = np.clip(1 - (pink - .12) / .5, 0, 1)
g = a[..., 1]
a[..., 0] = np.where(pink > .05, np.minimum(a[..., 0], g + 12), a[..., 0])
a[..., 2] = np.where(pink > .05, np.minimum(a[..., 2], g + 16), a[..., 2])
if o.earth > 0:   # ★ 2026-12-27 村長の上着
    hi, lo = a.max(-1), a.min(-1)
    pick = o.earth * (a[..., 0] >= a[..., 1]) * smooth(8, 20, hi - lo) * (1 - smooth(70, 100, hi - lo)) * (1 - smooth(150, 185, hi)) * (a[..., 0] >= a[..., 2])
    a[..., 0] *= 1 - .05 * pick; a[..., 1] *= 1 + .07 * pick; a[..., 2] *= 1 - .13 * pick
# 背景だった所は、いちばん近い体の色で埋める（細い枝や髪の先に、背景の色が混ざらないように）
near = nd.distance_transform_edt(alpha < .9, return_distances=False, return_indices=True)
a = a[near[0], near[1]]

# ── 面にまとめる（桑原フィルター：まわり 4 つの四角のうち、いちばんむらの無い所の色） ──
def kuwahara(img, r):
    L = lum(img); s = r + 1
    mean = [nd.uniform_filter(img[..., k], s) for k in range(3)]; m = nd.uniform_filter(L, s); v = nd.uniform_filter(L * L, s) - m * m
    best = np.full(L.shape, 1e9); res = np.zeros_like(img)
    for dy in (-r // 2, r // 2):
        for dx in (-r // 2, r // 2):
            vv = np.roll(v, (dy, dx), (0, 1)); pick = vv < best
            best = np.where(pick, vv, best)
            for k in range(3): res[..., k] = np.where(pick, np.roll(mean[k], (dy, dx), (0, 1)), res[..., k])
    return res
base = kuwahara(kuwahara(a, 6), 6)
L0 = lum(a)
line = np.clip((nd.grey_closing(nd.gaussian_filter(L0, .6), 9) - L0) / 60, 0, 1)     # 描いてある線

y, x = np.mgrid[0:H, 0:W] / np.array([H, W]).reshape(2, 1, 1)
fx, fy = map(float, o.face.split(","))
face = np.exp(-(((x - fx) / .13) ** 2 + ((y - fy) / .085) ** 2) ** 1.5)

# ── 光は左上に 1 つ。輪郭のふくらみから向きを出し、右下へ大きな影を落とす ──
body = nd.gaussian_filter((alpha > .5).astype(float), 60)
gy, gx = np.gradient(body)
away = np.clip((gx + gy * .8) * -160, -1, 1) * smooth(.35, .8, body)   # 細い枝や杭の先は黒くつぶさない
#                    # 光と反対の縁ほど 1
brush = noise(H, W, 1.6, 22, 58) * .6 + noise(H, W, 9, 30, 58) * .4       # 斜めの筆のむら
dark = smooth(.35, .95, (x - .42) * .75 + (y - .30) * 1.05 + away * .28 + brush * .045)
dark = np.clip(dark, 0, 1) * o.shadow * (1 - face * .9)

# ── 5 段の塗り。境目は筆のむらで揺らす ──
L = lum(base) / 255
L = np.clip((L - .10) / .74, 0, 1) ** .95 * (1 - .74 * dark)
LEVELS = np.array([.035, .16, .33, .55, .76])
rough = brush * .028 * (1 - face * .8)
step = np.digitize(L + rough, [.10, .25, .45, .68])
tone = LEVELS[step]
tone = nd.gaussian_filter(tone, .7)                                # 境目のぎざぎざだけならす
hue = base / np.maximum(lum(base), 8)[..., None]
grey = np.ones(3)
hue = grey + (hue - grey) * 1.0
cool = np.array([.62, 1.08, 1.12]); warm = np.array([1.08, 1.0, .88])    # 影は青緑、光は霧の朝の薄い黄
neutral = np.exp(-(np.abs(base.max(-1) - base.min(-1)) / 46) ** 2)[..., None]   # 色のはっきりした物（葉・金茶の布）は元の色を残す
k = np.clip(tone / .6, 0, 1)[..., None]
tint = cool * (1 - k) + warm * k
hue = hue * (1 - neutral * .8) + tint * neutral * .8
c = np.clip(tone[..., None] * hue, 0, 1)

# ── 線：光の側は細く途切れ、影の側は太い ──
wide = nd.grey_dilation(line, 3)
w = np.clip(line * (.75 + .25 * face) * (.55 + .7 * smooth(-.9, .6, brush + dark * 2 + face * 2)) + wide * dark * .45, 0, 1)
c = c * (1 - w[..., None]) + np.array([.030, .050, .055]) * w[..., None]

if o.flat:
    v = lum(a) / 255
    t = a / np.maximum(lum(a), 8)[..., None]
    grey2 = np.exp(-(np.abs(a.max(-1) - a.min(-1)) / 34) ** 2)[..., None]            # 灰色・黒だけ青緑へ。肌・葉・布は元の色
    k2 = np.clip(v / .62, 0, 1)[..., None]
    t = t * (1 - grey2 * .85) + (cool * (1 - k2) + np.array([1.03, 1.0, .93]) * k2) * grey2 * .85
    fall = np.array([1.0, .66, .36])[np.digitize(dark + brush * .03 * (1 - face), [.22, .62])]   # 影は 2 段。境目は筆のかすれ
    fall = nd.gaussian_filter(fall, .7)
    v = np.clip(v * .90 * fall, .03, 1)
    c = np.clip(v[..., None] * t, 0, 1)

# ── 縁の細い光（左上だけ）と、紙のざらつき ──
rim = np.clip(alpha - np.roll(alpha, (3, 3), (0, 1)), 0, 1) * smooth(.1, -.6, away)
c = c + rim[..., None] * np.array([.30, .38, .37]) * .7
grain = noise(H, W, .7, .7) * .012 + noise(H, W, 1.0, 9, 58) * .012
c = np.clip(c + grain[..., None] * (.35 + tone[..., None]), 0, 1)

im = Image.fromarray((np.dstack([c, alpha]) * 255).clip(0, 255).astype("uint8"))
im = im.crop(im.getchannel("A").point(lambda v: 255 if v > 20 else 0).getbbox())
if o.top: im = im.crop((0, -o.top, im.width, im.height))
im.save(out)
print("書き出した：", out if o.out else os.path.relpath(out, root), im.size)
