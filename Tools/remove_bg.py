"""単色の背景（白・マゼンタなど）を透過に変換する。

AI生成素材は単色背景で出力する取り決め。背景色は画像の外周から自動で読み取る（--key auto）。
**マゼンタ（#FF00FF）背景を推奨**：自然物の絵にまず使わない色なので、白い花などが一緒に消えない。

・輪郭の背景色のフチ（ハロー）は、半透明にした画素を「背景色を混ぜる前の色」に戻して消す
・マゼンタ背景では、輪郭に残ったピンクの色かぶりも取り除く（despill）
・--mode edge にすると、外周から繋がった背景だけを消す（絵の内側に背景に近い色がある場合）

使い方：
    py -3 Tools/remove_bg.py 入力(ファイル or フォルダ) -o 出力フォルダ
    py -3 Tools/remove_bg.py ArtSource/raw/objects -o ArtSource/alpha/objects
    py -3 Tools/remove_bg.py tree.png -o out --key ffffff --tolerance 24
"""
import argparse
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

IMAGE_EXTS = {".png", ".jpg", ".jpeg", ".webp", ".bmp"}


def parse_key(text, rgb):
    if text == "auto":
        # 外周の画素の中央値を背景色とみなす
        border = np.concatenate([rgb[0], rgb[-1], rgb[:, 0], rgb[:, -1]])
        return np.median(border, axis=0)
    if text == "white":
        return np.array([255.0, 255.0, 255.0])
    if text == "magenta":
        return np.array([255.0, 0.0, 255.0])
    text = text.lstrip("#")
    return np.array([int(text[i:i + 2], 16) for i in (0, 2, 4)], dtype=float)


def auto_tolerance(rgb, key):
    # 背景のムラ（AI画像は単色でもノイズがある）を外周から測って、許容幅を決める
    border = np.concatenate([rgb[0], rgb[-1], rgb[:, 0], rgb[:, -1]])
    dist = np.abs(border - key).max(axis=1)
    return float(max(20.0, np.percentile(dist, 99) + 8.0))


def is_magenta_like(key):
    r, g, b = key
    return r > 150 and b > 150 and g < 100


def convert(src: Path, dst: Path, args):
    img = Image.open(src).convert("RGBA")
    data = np.asarray(img).astype(float)
    rgb, a0 = data[..., :3], data[..., 3] / 255.0

    key = parse_key(args.key, rgb)
    tol = args.tolerance if args.tolerance is not None else auto_tolerance(rgb, key)
    feather = args.feather

    # 背景色からの距離（一番離れたチャンネルで測る）
    dist = np.abs(rgb - key).max(axis=2)
    alpha = np.clip((dist - tol) / max(feather, 1e-6), 0.0, 1.0) if feather > 0 \
        else (dist > tol).astype(float)

    if args.mode == "edge":
        # 外周から繋がった「背景っぽい」領域だけを対象にする
        bg_like = alpha < 1.0
        labels, _ = ndimage.label(bg_like)
        edge_labels = np.unique(np.concatenate(
            [labels[0], labels[-1], labels[:, 0], labels[:, -1]]))
        edge_labels = edge_labels[edge_labels != 0]
        connected = np.isin(labels, edge_labels)
        alpha = np.where(connected, alpha, 1.0)

    # 背景色を混ぜる前の色へ戻す：元の色 = (色 - 背景 × (1-a)) / a
    a = alpha[..., None]
    safe = np.where(a > 0, a, 1.0)
    out = np.where(a > 0, (rgb - key * (1.0 - a)) / safe, 0.0)

    if not args.no_despill and is_magenta_like(key):
        # ★ ピンクの色かぶりを取る：赤と青の両方が緑より強い分を差し引く。
        #   茶色（赤>緑>青）や緑（緑>赤・青）は対象外なので、自然物の色は変わらない
        r, g, b = out[..., 0], out[..., 1], out[..., 2]
        excess = np.clip(np.minimum(r, b) - g, 0.0, None)
        out[..., 0] = r - excess
        out[..., 2] = b - excess

    result = np.dstack([np.clip(out, 0, 255), np.clip(alpha * a0 * 255.0, 0, 255)])
    dst = dst.with_suffix(".png")
    dst.parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray(result.round().astype(np.uint8), "RGBA").save(dst)
    print(f"[remove_bg] {src.name} -> {dst}（背景色 {tuple(int(v) for v in key)}、許容幅 {tol:.0f}）")


def iter_inputs(path: Path):
    if path.is_dir():
        for p in sorted(path.rglob("*")):
            if p.suffix.lower() in IMAGE_EXTS:
                yield p, p.relative_to(path)
    else:
        yield path, Path(path.name)


def main():
    ap = argparse.ArgumentParser(description="単色の背景を透過に変換する")
    ap.add_argument("input", type=Path, help="入力画像 or フォルダ（フォルダは再帰処理）")
    ap.add_argument("-o", "--out", type=Path, required=True, help="出力フォルダ")
    ap.add_argument("--key", default="auto",
                    help="背景色：auto（外周から自動）/ white / magenta / 16進数（例 ff00ff）")
    ap.add_argument("--mode", choices=["all", "edge"], default="all",
                    help="all=画像全体の背景色を消す / edge=外周から繋がった背景だけ消す")
    ap.add_argument("--tolerance", type=float, default=None,
                    help="背景とみなす幅（0〜255）。省略時は背景のムラから自動で決める")
    ap.add_argument("--feather", type=float, default=24,
                    help="透過→不透明へなめらかに変える幅。0で境界をくっきり")
    ap.add_argument("--no-despill", action="store_true", help="マゼンタの色かぶり除去をしない")
    args = ap.parse_args()

    for src, rel in iter_inputs(args.input):
        convert(src, args.out / rel, args)


if __name__ == "__main__":
    main()
