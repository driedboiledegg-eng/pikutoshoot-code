#!/usr/bin/env python3
# ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
# 切り出した絵の色を、章の色の組にそろえる（2026-12-08。docs/ART_STYLE.md の手順 4）
#   ・半透明を消す（不透明 128 以上は不透明、未満は透明）
#   ・不透明な点の色を、Tools/art_palettes.json の章の 24 色の一番近い色へ寄せる（見た目に近い重み付きの距離）
#   ・--outline：絵のまわりに 1 ドットの暗い縁取りが無い所へ、色の組の一番暗い色で足す
#   ・--tone：色の組へは寄せず、色合い（赤・緑・紫…）は残したまま、明るさと鮮やかさだけを基準（今の武器の真ん中）へ寄せる。
#     スキルの印など、色で意味を分けている絵はこちら（色の組へ寄せると、回復の緑や魔族の紫が茶色になってしまう）
#   前の絵は <名前>.orig.png に残す（もう有ればそのまま）。--out を付けると別の場所へ書き出す
#   使い方：python3 Tools/normalize_art.py Assets/assets/weapons/v2/ch1_hunting_arrow_v3_bullet.png --chapter 1
#   追加のライブラリ：Pillow・numpy
# ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
import argparse, json, os, shutil
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def palette(ch):
    pal = json.load(open(os.path.join(ROOT, "Tools", "art_palettes.json"), encoding="utf-8"))
    cols = pal.get(f"ch{ch}") or pal.get("ch1")
    return np.array([[int(c[i:i + 2], 16) for i in (1, 3, 5)] for c in cols], dtype=np.float32)


def nearest(rgb, pal):
    # 赤みの平均で重みを変える距離（redmean）。人の見え方に近い
    r = (rgb[:, None, 0] + pal[None, :, 0]) / 2.0
    d = rgb[:, None, :] - pal[None, :, :]
    dist = (2 + r / 256) * d[..., 0] ** 2 + 4 * d[..., 1] ** 2 + (2 + (255 - r) / 256) * d[..., 2] ** 2
    return pal[np.argmin(dist, axis=1)]


TONE_TARGET = {"luma": 0.33, "sat": 0.50}   # 今の武器（v2）の真ん中（Tools/audit_art.py で調べた値）


def tone(rgb):
    """色合いは残し、明るさと鮮やかさの真ん中を基準へ寄せる"""
    import colorsys
    x = rgb / 255.0
    mx, mn = x.max(1), x.min(1)
    sat = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
    luma = 0.299 * x[:, 0] + 0.587 * x[:, 1] + 0.114 * x[:, 2]
    ks = np.clip(TONE_TARGET["sat"] / max(np.median(sat), 1e-3), 0.5, 1.2)
    kl = np.clip(TONE_TARGET["luma"] / max(np.median(luma), 1e-3), 0.6, 1.3)
    gray = luma[:, None]
    x = gray + (x - gray) * ks          # 鮮やかさ
    x = x * kl                          # 明るさ
    return np.clip(x * 255.0, 0, 255)


def normalize(path, ch, out=None, outline=False, threshold=128, tone_only=False):
    im = np.array(Image.open(path).convert("RGBA")).astype(np.float32)
    a = im[..., 3] >= threshold
    pal = palette(ch)
    rgb = im[..., :3][a]
    im[..., :3][a] = tone(rgb) if tone_only else nearest(rgb, pal)
    im[..., 3] = np.where(a, 255, 0)
    im[..., :3][~a] = 0
    if outline:
        dark = pal[0]
        h, w = a.shape
        pad = np.pad(a, 1)
        neigh = pad[:-2, 1:-1] | pad[2:, 1:-1] | pad[1:-1, :-2] | pad[1:-1, 2:]
        edge = neigh & ~a
        im[..., :3][edge] = dark
        im[..., 3][edge] = 255
    dst = out or path
    if out is None:
        orig = path[:-4] + ".orig.png"
        if not os.path.exists(orig):
            shutil.copyfile(path, orig)
    os.makedirs(os.path.dirname(os.path.abspath(dst)), exist_ok=True)
    Image.fromarray(im.astype(np.uint8)).save(dst)
    return dst


def main():
    ap = argparse.ArgumentParser(description="絵の色を章の色の組にそろえる")
    ap.add_argument("files", nargs="+")
    ap.add_argument("--chapter", type=int, default=1)
    ap.add_argument("--out", help="書き出す先のフォルダ（無ければ上書き。前の絵は .orig.png）")
    ap.add_argument("--outline", action="store_true", help="1 ドットの暗い縁取りを足す")
    ap.add_argument("--tone", action="store_true", help="色の組へは寄せず、明るさと鮮やかさだけ基準へ（スキルの印など）")
    args = ap.parse_args()
    for f in args.files:
        if f.endswith(".orig.png"):
            continue
        dst = os.path.join(args.out, os.path.basename(f)) if args.out else None
        print("そろえた：", normalize(f, args.chapter, dst, args.outline, tone_only=args.tone))


if __name__ == "__main__":
    main()
