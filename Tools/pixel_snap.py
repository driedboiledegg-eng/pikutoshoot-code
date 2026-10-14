"""AI生成のドット絵風画像を、本物のドット絵のマス目に揃える。

AI画像は「1ドット」が何ピクセルかが揃っておらず、境界もにじんでいる。
①色数を減らしてにじんだ中間色を整理する
②目標解像度（例：32×32）へ縮小する。各マスは「一番多い色」の多数決で決める
  （アルファも同時に0/255へ二値化し、半透明のフチを消す）
③（任意）ニアレストネイバーで整数倍に拡大する
霧・光など半透明を残したい素材は --keep-alpha（平均で縮小）を使う。

Unityへ取り込む素材は --scale 1（等倍）を推奨。PPU=32で1タイル=1ユニットになる。
確認用に大きく見たいときだけ --scale 4 などを使う。

使い方：
    py -3 Tools/pixel_snap.py 入力 -o 出力フォルダ --size 32x32
    py -3 Tools/pixel_snap.py ArtSource/alpha/tree.png -o Assets/assets/objects --width 64 --colors 24
"""
import argparse
from pathlib import Path

from PIL import Image

IMAGE_EXTS = {".png", ".jpg", ".jpeg", ".webp", ".bmp"}


def parse_size(text):
    w, h = text.lower().split("x")
    return int(w), int(h)


def target_size(img, size, width, cell, height=None):
    w, h = img.size
    if size:
        return size
    if width:
        # 横幅だけ指定した場合は縦横比を保つ
        return width, max(1, round(h * width / w))
    if height:
        # 高さだけ指定した場合も縦横比を保つ（キャラの身長を揃える時に使う）
        return max(1, round(w * height / h)), height
    if cell:
        # 「AI画像の1ドット≒cellピクセル」と見なして割る
        return max(1, round(w / cell)), max(1, round(h / cell))
    raise SystemExit("--size / --width / --height / --cell のどれかを指定してください")


def is_accent(rgb):
    # 鮮やか（最大と最小のチャンネル差が大きい）かつ明るい色。金の縁取り程度は含まない
    r, g, b = rgb
    return (max(r, g, b) - min(r, g, b)) >= 130 and max(r, g, b) >= 150


def snap_majority(img, tw, th, colors, alpha_threshold, accent_min=0.0):
    # ドット絵向け：各マスで「一番多い色」を採用する（多数決）。
    # 平均（BOX）だと黒い輪郭が周りに混ざって全体が暗く濁るため使わない。
    img = img.convert("RGBA")
    w, h = img.size

    # 先に元解像度で色数を絞り、多数決が同じ色として数えられるようにする
    pal = img.convert("RGB").quantize(
        colors=colors, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)
    palette = pal.getpalette()
    idx = pal.tobytes()                      # 1画素=1バイトのパレット番号
    alpha = img.getchannel("A").tobytes()
    rgb = img.convert("RGB").tobytes() if accent_min > 0 else b""

    TRANSPARENT = -1
    out = Image.new("RGBA", (tw, th), (0, 0, 0, 0))
    opx = out.load()
    for cy in range(th):
        y0, y1 = cy * h // th, max(cy * h // th + 1, (cy + 1) * h // th)
        for cx in range(tw):
            x0, x1 = cx * w // tw, max(cx * w // tw + 1, (cx + 1) * w // tw)
            counts = {}
            accent_n, accent_sum = 0, [0, 0, 0]
            for y in range(y0, y1):
                row = y * w
                for x in range(x0, x1):
                    i = row + x
                    key = idx[i] if alpha[i] >= alpha_threshold else TRANSPARENT
                    counts[key] = counts.get(key, 0) + 1
                    # ★ 鮮やかな色は、色数を減らす前の元の色で数える
                    #   （減色の段階で小さな赤い目が茶色にまとめられてしまうため）
                    if accent_min > 0 and key != TRANSPARENT:
                        c = rgb[i * 3: i * 3 + 3]
                        if is_accent(c):
                            accent_n += 1
                            accent_sum[0] += c[0]; accent_sum[1] += c[1]; accent_sum[2] += c[2]
            best = max(counts, key=counts.get)

            # ★ 目・宝石のような「鮮やかで明るい色」は、少数でもそのマスの色にする。
            #   多数決だけだと、小さな赤い目が周りの黒に負けて消えてしまう
            total = sum(counts.values())
            if accent_n > 0 and accent_n >= total * accent_min:
                opx[cx, cy] = (accent_sum[0] // accent_n, accent_sum[1] // accent_n,
                               accent_sum[2] // accent_n, 255)
                continue

            if best != TRANSPARENT:
                r, g, b = palette[best * 3: best * 3 + 3]
                opx[cx, cy] = (r, g, b, 255)
    return out


def despeckle(img):
    # 周り8マスに不透明な画素が1つもない「孤立した点」を消す。
    # 細い輪郭線が縮小で途切れ、黒い点だけがポツポツ残るのを防ぐ
    w, h = img.size
    px = img.load()
    removed = []
    for y in range(h):
        for x in range(w):
            if px[x, y][3] == 0:
                continue
            alone = True
            for dy in (-1, 0, 1):
                for dx in (-1, 0, 1):
                    if (dx or dy) and 0 <= x + dx < w and 0 <= y + dy < h and px[x + dx, y + dy][3] > 0:
                        alone = False
                        break
                if not alone:
                    break
            if alone:
                removed.append((x, y))
    for x, y in removed:
        px[x, y] = (0, 0, 0, 0)
    return len(removed)


def paint_accent_dots(src_img, out, alpha_threshold, min_area):
    # ★ 縮めると消えてしまう小さな「目」などを、後から1ドットで描き足す。
    #   元画像の鮮やかな色（赤い目・宝石）のまとまりを探し、その中心に当たる
    #   出力のマスを、まとまりの平均の色で塗る
    import numpy as np
    from scipy import ndimage

    data = np.asarray(src_img.convert("RGBA")).astype(int)
    rgb, alpha = data[..., :3], data[..., 3]
    vivid = (rgb.max(axis=2) - rgb.min(axis=2) >= 130) & (rgb.max(axis=2) >= 150) & (alpha >= alpha_threshold)
    labels, count = ndimage.label(vivid)
    if count == 0:
        return 0

    sh, sw = vivid.shape
    px = out.load()
    painted = 0
    for index in range(1, count + 1):
        mask = labels == index
        if mask.sum() < min_area:
            continue
        ys, xs = np.nonzero(mask)
        ox = min(out.width - 1, int(xs.mean() * out.width / sw))
        oy = min(out.height - 1, int(ys.mean() * out.height / sh))
        r, g, b = rgb[mask].mean(axis=0).astype(int)
        px[ox, oy] = (int(r), int(g), int(b), 255)
        painted += 1
    return painted


def pad_image(img, pad):
    # 外側の輪郭（シェーダーで描く）がはみ出せるよう、透明な余白を足す
    out = Image.new("RGBA", (img.width + pad * 2, img.height + pad * 2), (0, 0, 0, 0))
    out.paste(img, (pad, pad))
    return out


def snap_soft(img, tw, th):
    # 霧・光など半透明を残したい素材用：平均で縮小してアルファも保つ
    return img.convert("RGBA").resize((tw, th), Image.Resampling.BOX)


def process(src: Path, dst: Path, args):
    img = Image.open(src)
    tw, th = target_size(img, args.size, args.width, args.cell, args.height)
    if args.keep_alpha:
        out = snap_soft(img, tw, th)
    else:
        out = snap_majority(img, tw, th, args.colors, args.alpha_threshold, args.accent)
        if not args.keep_specks:
            despeckle(out)
        if args.accent_dots:
            n = paint_accent_dots(img, out, args.alpha_threshold, args.accent_dots)
            print(f"[pixel_snap] {src.name}：鮮やかな点を{n}か所描き足しました")
    if args.pad:
        out = pad_image(out, args.pad)
        tw, th = out.size
    dst = dst.with_suffix(".png")
    dst.parent.mkdir(parents=True, exist_ok=True)

    if args.split:
        save_split(out, dst, args.split)
        return

    if args.scale > 1:
        out = out.resize((tw * args.scale, th * args.scale), Image.Resampling.NEAREST)

    out.save(dst)
    print(f"[pixel_snap] {src} ({img.width}x{img.height}) -> {dst} ({out.width}x{out.height})")


def save_split(img, dst: Path, size):
    # 大きなシームレス画像を size×size のタイルに切り分ける。
    # 名前は「元の名前_r行_c列」（行は上から0）。Unity側はこの並びのまま敷き詰める
    if img.width % size or img.height % size:
        raise SystemExit(f"--split {size}：画像サイズ {img.width}x{img.height} が {size} で割り切れません")

    rows, cols = img.height // size, img.width // size
    for r in range(rows):
        for c in range(cols):
            tile = img.crop((c * size, r * size, (c + 1) * size, (r + 1) * size))
            tile.save(dst.with_name(f"{dst.stem}_r{r:02}_c{c:02}.png"))
    print(f"[pixel_snap] {dst.stem}：{img.width}x{img.height} を {cols}×{rows} 枚（{size}px）に分割 -> {dst.parent}")


def iter_inputs(path: Path):
    if path.is_dir():
        for p in sorted(path.rglob("*")):
            if p.suffix.lower() in IMAGE_EXTS:
                yield p, p.relative_to(path)
    else:
        yield path, Path(path.name)


def main():
    ap = argparse.ArgumentParser(description="AI画像をドット絵のマス目に揃える")
    ap.add_argument("input", type=Path, help="入力画像 or フォルダ（フォルダは再帰処理）")
    ap.add_argument("-o", "--out", type=Path, required=True, help="出力フォルダ")
    g = ap.add_mutually_exclusive_group()
    g.add_argument("--size", type=parse_size, help="目標解像度 例：32x32")
    g.add_argument("--width", type=int, help="目標の横幅（縦は比率で自動）")
    g.add_argument("--height", type=int, help="目標の高さ（横は比率で自動）。キャラの身長を揃える時に使う")
    g.add_argument("--cell", type=float, help="AI画像の1ドットが何ピクセルか 例：16")
    ap.add_argument("--colors", type=int, default=32,
                    help="色数の上限（多数決の前に色を整理する）。16〜48が目安")
    ap.add_argument("--alpha-threshold", type=int, default=128,
                    help="これ以上のアルファを不透明、未満を透明にする")
    ap.add_argument("--keep-alpha", action="store_true", help="アルファを二値化しない（霧・光など）")
    ap.add_argument("--accent", type=float, default=0.0,
                    help="鮮やかで明るい色（目・宝石など）が、マスのこの割合以上あれば優先する（例 0.12）")
    ap.add_argument("--accent-dots", type=int, default=0,
                    help="縮めて消えた目・宝石を1ドットで描き足す。元画像でこのpx数以上の鮮やかなまとまりが対象（例 40）")
    ap.add_argument("--pad", type=int, default=0,
                    help="出力の周りに付ける透明な余白（シェーダーの外側の輪郭用。例 1）")
    ap.add_argument("--keep-specks", action="store_true",
                    help="孤立した1ドットの点を消さない（既定では消す）")
    ap.add_argument("--scale", type=int, default=1, help="ニアレストネイバーでの整数倍拡大（Unity用は1）")
    ap.add_argument("--split", type=int, default=0,
                    help="揃えた画像をN×Nのタイルに切り分けて出力（L1の大きなシームレス画像用。例：32）")
    args = ap.parse_args()

    for src, rel in iter_inputs(args.input):
        process(src, args.out / rel, args)


if __name__ == "__main__":
    main()
