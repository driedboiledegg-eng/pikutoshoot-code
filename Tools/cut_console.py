"""下の専用エリアの絵（AIの4枚）を部品に切り出し、マゼンタを抜いて、ドットの大きさへ縮める。
使い方：python3 cut_console.py 出力フォルダ 絵1 絵2 絵3 絵4"""
import sys, json
from pathlib import Path
import numpy as np
from PIL import Image

out = Path(sys.argv[1]); out.mkdir(parents=True, exist_ok=True)
sheets = [np.array(Image.open(p).convert("RGB")).astype(np.float32) for p in sys.argv[2:6]]

def key_color(a):
    c = np.concatenate([a[:8, :8].reshape(-1, 3), a[-8:, -8:].reshape(-1, 3), a[:8, -8:].reshape(-1, 3)])
    return np.median(c, axis=0)

def color_to_alpha(a, m):
    # 背景色 m からの距離で透明度を決める（近いほど透明）。縁・光のにじみは、混ざったマゼンタを取り除いた色にする
    dist = np.sqrt(((a - m) ** 2).sum(axis=2))
    alpha = np.clip((dist - LO) / (HI - LO), 0, 1)
    safe = np.maximum(alpha, 1e-3)[..., None]
    col = np.clip((a - (1 - safe) * m) / safe, 0, 255)
    col = np.where(alpha[..., None] >= 0.999, a, col)
    return np.dstack([col, alpha * 255]).astype(np.uint8)

LO, HI = 70.0, 190.0

# (名前, 絵の番号, 範囲 x0,y0,x1,y1, 1ドットのピクセル数)
B1 = 4.4; B = 5.4
pieces = [
    ("console_panel", 0, (225, 24, 1551, 570), B1),
    ("console_trim", 0, (72, 625, 1297, 725), B1),
    ("console_gem", 0, (1387, 629, 1483, 723), B1),
    ("console_gem_red", 0, (1549, 609, 1676, 740), B1),
    ("console_divider", 0, (181, 782, 1198, 845), B1),
    ("hp_frame", 1, (45, 41, 2117, 369), B),
    ("hp_heart", 1, (358, 446, 570, 651), B),
    ("hp_heart_glow", 1, (649, 415, 903, 660), B),
    ("hp_tick", 1, (1034, 467, 1070, 609), B),
    ("mp_orb", 2, (202, 60, 722, 668), B),
    ("mp_tick", 2, (1755, 339, 1835, 368), B),
    ("card_socket", 3, (196, 65, 565, 429), B),
    ("card_socket_on", 3, (670, 48, 1067, 445), B),
    ("auto_socket", 3, (1203, 81, 1542, 413), B),
    ("auto_socket_on", 3, (1621, 80, 1963, 414), B),
    ("status_groove", 3, (251, 514, 1921, 656), B),
]
info = {}
keys = [key_color(s) for s in sheets]

def save(name, rgba, block):
    im = Image.fromarray(rgba, "RGBA")
    w = max(1, round(im.width / block)); h = max(1, round(im.height / block))
    small = im.resize((w, h), Image.BOX)
    small.save(out / f"{name}.png")
    info[name] = (w, h)

for name, si, (x0, y0, x1, y1), block in pieces:
    pad = 6
    a = sheets[si][max(0, y0 - pad):y1 + pad, max(0, x0 - pad):x1 + pad]
    save(name, color_to_alpha(a, keys[si]), block)

# MPの球のハイライト：球の枠と同じ大きさの透明な絵に、ガラスの左上へ置いて重ねる
s = sheets[2]
frame = color_to_alpha(s[60 - 6:668 + 6, 202 - 6:722 + 6], keys[2])
shine = color_to_alpha(s[90:365, 880:1300], keys[2])
canvas = np.zeros_like(frame)
fa = frame[..., 3] > 40
# ガラスの縁（水色）の範囲を探す：青が強く赤が弱い所
blue = (frame[..., 2] > 170) & (frame[..., 0] < 170) & fa
ys, xs = np.nonzero(blue)
gx0, gx1, gy0, gy1 = xs.min(), xs.max(), ys.min(), ys.max()
ox, oy = gx0 + int((gx1 - gx0) * 0.03), gy0 + int((gy1 - gy0) * 0.05)
sh, sw = shine.shape[:2]
sh = min(sh, canvas.shape[0] - oy); sw = min(sw, canvas.shape[1] - ox)
canvas[oy:oy + sh, ox:ox + sw] = shine[:sh, :sw]
save("mp_orb_shine", canvas, B)
H, W = frame.shape[:2]
info["mp_orb_glass"] = [round(gx0 / W, 3), round(1 - gy1 / H, 3), round(gx1 / W, 3), round(1 - gy0 / H, 3)]  # 左・下・右・上（0〜1）
print(json.dumps(info, ensure_ascii=False, indent=1))
