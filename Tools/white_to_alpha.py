"""白背景を透過に変換する。

AI生成素材は白背景で出力される前提。素材自体には白を使わない取り決めなので、
「白に近い色」を画像全体から透過にする（--mode all、既定）。
内側に白っぽい色がある素材は --mode edge で外周から繋がった白だけを消す。

輪郭の白フチ（ハロー）を消すため、半透明にした画素は白を混ぜる前の色へ戻す。

使い方：
    py -3 Tools/white_to_alpha.py 入力(ファイル or フォルダ) -o 出力フォルダ
    py -3 Tools/white_to_alpha.py ArtSource/raw/tree.png -o ArtSource/alpha --tolerance 24
"""
import argparse
from collections import deque
from pathlib import Path

from PIL import Image

IMAGE_EXTS = {".png", ".jpg", ".jpeg", ".webp", ".bmp"}


def whiteness_distance(r, g, b):
    # 白からの距離（0=真っ白）。一番暗いチャンネルで測る
    return 255 - min(r, g, b)


def alpha_for_distance(d, tolerance, feather):
    # tolerance以下は完全透過、そこからfeatherの幅でなめらかに不透明へ
    if d <= tolerance:
        return 0.0
    if feather <= 0 or d >= tolerance + feather:
        return 1.0
    return (d - tolerance) / feather


def unmix_white(c, a):
    # 「元の色 × a + 白 × (1-a)」から元の色を逆算して白フチを消す
    if a <= 0:
        return 0
    return max(0, min(255, round((c - 255 * (1 - a)) / a)))


def edge_connected_mask(px, w, h, tolerance, feather):
    # 外周から繋がった「白っぽい」画素だけを対象にする
    limit = tolerance + feather
    visited = bytearray(w * h)
    queue = deque()
    for x in range(w):
        queue.append((x, 0))
        queue.append((x, h - 1))
    for y in range(h):
        queue.append((0, y))
        queue.append((w - 1, y))

    while queue:
        x, y = queue.popleft()
        i = y * w + x
        if visited[i]:
            continue
        r, g, b, _ = px[x, y]
        if whiteness_distance(r, g, b) >= limit:
            continue
        visited[i] = 1
        if x > 0: queue.append((x - 1, y))
        if x < w - 1: queue.append((x + 1, y))
        if y > 0: queue.append((x, y - 1))
        if y < h - 1: queue.append((x, y + 1))
    return visited


def convert(src: Path, dst: Path, mode, tolerance, feather):
    img = Image.open(src).convert("RGBA")
    w, h = img.size
    px = img.load()
    mask = edge_connected_mask(px, w, h, tolerance, feather) if mode == "edge" else None

    for y in range(h):
        for x in range(w):
            if mask is not None and not mask[y * w + x]:
                continue
            r, g, b, a0 = px[x, y]
            a = alpha_for_distance(whiteness_distance(r, g, b), tolerance, feather)
            if a >= 1.0:
                continue
            px[x, y] = (unmix_white(r, a), unmix_white(g, a), unmix_white(b, a),
                        round(a0 * a))

    dst.parent.mkdir(parents=True, exist_ok=True)
    img.save(dst.with_suffix(".png"))
    print(f"[white_to_alpha] {src} -> {dst.with_suffix('.png')}")


def iter_inputs(path: Path):
    if path.is_dir():
        for p in sorted(path.rglob("*")):
            if p.suffix.lower() in IMAGE_EXTS:
                yield p, p.relative_to(path)
    else:
        yield path, Path(path.name)


def main():
    ap = argparse.ArgumentParser(description="白背景を透過に変換する")
    ap.add_argument("input", type=Path, help="入力画像 or フォルダ（フォルダは再帰処理）")
    ap.add_argument("-o", "--out", type=Path, required=True, help="出力フォルダ")
    ap.add_argument("--mode", choices=["all", "edge"], default="all",
                    help="all=画像全体の白を消す / edge=外周から繋がった白だけ消す")
    ap.add_argument("--tolerance", type=int, default=20,
                    help="白とみなす幅（0〜255）。大きいほど薄い灰色も消える")
    ap.add_argument("--feather", type=int, default=24,
                    help="透過→不透明へなめらかに変える幅。0で境界をくっきり")
    args = ap.parse_args()

    for src, rel in iter_inputs(args.input):
        convert(src, args.out / rel, args.mode, args.tolerance, args.feather)


if __name__ == "__main__":
    main()
