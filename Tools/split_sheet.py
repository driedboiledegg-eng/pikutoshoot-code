"""透過済みの素材シートから、絵を1つずつ切り出す。

1枚の画像に草むら・根っこなどが並んでいる「シート」を、まとまりごとに別ファイルにする。
近くにある小さな葉っぱなどは、--merge の距離以内なら同じまとまりとして扱う。
1つしか描かれていない画像に使うと、余白を切り詰め、離れたゴミ（点）を取り除ける。

出力名は「接頭辞_番号.png」。番号は上の行から、左から順。

使い方：
    py -3 Tools/split_sheet.py ArtSource/alpha/ground/grass_sheet.png -o ArtSource/pieces/grass --prefix grass
"""
import argparse
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage


def main():
    ap = argparse.ArgumentParser(description="素材シートを1つずつ切り出す")
    ap.add_argument("input", type=Path, help="透過済みのシート画像")
    ap.add_argument("-o", "--out", type=Path, required=True, help="出力フォルダ")
    ap.add_argument("--prefix", required=True, help="出力ファイル名の接頭辞")
    ap.add_argument("--merge", type=int, default=12,
                    help="この距離（px）以内の破片は同じまとまりにする")
    ap.add_argument("--min-area", type=int, default=400,
                    help="これより小さい（px数）まとまりはゴミとして捨てる")
    ap.add_argument("--alpha-threshold", type=int, default=128)
    ap.add_argument("--padding", type=int, default=2, help="切り出す時の余白（px）")
    args = ap.parse_args()

    img = Image.open(args.input).convert("RGBA")
    data = np.asarray(img)
    solid = data[..., 3] >= args.alpha_threshold

    # 近くの破片をつなげてからラベル付けする
    grown = ndimage.binary_dilation(solid, iterations=args.merge) if args.merge > 0 else solid
    labels, count = ndimage.label(grown)

    boxes = []
    for index, slc in enumerate(ndimage.find_objects(labels), start=1):
        if slc is None:
            continue
        mask = (labels[slc] == index) & solid[slc]
        area = int(mask.sum())
        if area < args.min_area:
            continue
        ys, xs = np.nonzero(mask)
        y0, y1 = slc[0].start + ys.min(), slc[0].start + ys.max() + 1
        x0, x1 = slc[1].start + xs.min(), slc[1].start + xs.max() + 1
        boxes.append((index, y0, y1, x0, x1, area))

    # 上の行から・左から順に並べる（中心の高さが近いものは同じ行とみなす）
    boxes.sort(key=lambda b: (b[1] + b[2]) / 2)
    rows, current = [], []
    # ★ 2026-12-20 同じ行の部品は高さがばらばら（短い二の腕と長い胴）。中心の高さで分けると、短い部品の後で
    #   行が切れて順番が狂った（王子の分身）。上下に重なる所があれば同じ行とみなす
    for b in boxes:
        if current and b[1] >= max(c[2] for c in current):
            rows.append(current)
            current = []
        current.append(b)
    if current:
        rows.append(current)
    ordered = [b for row in rows for b in sorted(row, key=lambda b: b[3])]

    args.out.mkdir(parents=True, exist_ok=True)
    h, w = solid.shape
    p = args.padding
    for n, (index, y0, y1, x0, x1, area) in enumerate(ordered):
        y0, x0 = max(0, y0 - p), max(0, x0 - p)
        y1, x1 = min(h, y1 + p), min(w, x1 + p)
        piece = data[y0:y1, x0:x1].copy()
        # 隣のまとまりがはみ出して写り込まないよう、自分以外を透明にする
        own = labels[y0:y1, x0:x1] == index
        piece[~own] = 0
        dst = args.out / f"{args.prefix}_{n:02}.png"
        Image.fromarray(piece, "RGBA").save(dst)
        print(f"[split_sheet] {dst.name} {x1 - x0}x{y1 - y0}")
    print(f"[split_sheet] {args.input.name}：{len(ordered)}個を切り出しました（捨てた小片：{count - len(ordered)}）")


if __name__ == "__main__":
    main()
