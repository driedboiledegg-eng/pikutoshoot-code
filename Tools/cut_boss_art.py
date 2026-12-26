#!/usr/bin/env python3
# ボスの専用イラストの背景（マゼンタ）を抜いて、ゲームの置き場所へ入れる（2026-12-25。docs/BOSS_ART_PROMPTS.md）
#   使い方：python3 Tools/cut_boss_art.py <元の絵> <敵の名前>
import os, sys, unicodedata
import numpy as np
from PIL import Image

if len(sys.argv) != 3: sys.exit("使い方：python3 Tools/cut_boss_art.py <元の絵> <敵の名前>")
root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
out = os.path.join(root, "Assets", "Resources", "BossArt", unicodedata.normalize("NFC", sys.argv[2]) + ".png")
a = np.asarray(Image.open(sys.argv[1]).convert("RGB")).astype(float)
r, g, b = a[..., 0], a[..., 1], a[..., 2]
pink = np.clip((np.minimum(r, b) - g) / 255, 0, 1)          # 背景の色の混ざり具合
alpha = np.clip(1 - (pink - .12) / .6, 0, 1)
limit = g + 14                                              # ふちに残った桃色を抜く
a[..., 0] = np.where(pink > .04, np.minimum(r, limit), r)
a[..., 2] = np.where(pink > .04, np.minimum(b, limit + 6), b)
im = Image.fromarray(np.dstack([a, alpha * 255]).clip(0, 255).astype("uint8"))
im = im.crop(im.getchannel("A").point(lambda v: 255 if v > 20 else 0).getbbox())
im.save(out)
print("書き出した：", os.path.relpath(out, root), im.size)
