"""仮スプライト（単色）を Assets/assets/ に生成する。

本番素材ができるまでの差し替え用。本番素材は同じファイル名で上書きすれば
Unity側の参照（GUID）が保たれたまま差し替わる。
既にファイルがある場合は上書きしない（--force で上書き）。

使い方：
    py -3 Tools/make_placeholders.py
"""
import argparse
import random
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent / "Assets" / "assets"
TILE = 32


def noisy_fill(img, base, jitter, seed):
    # 単色だと継ぎ目やスクロールが確認しづらいので、少しだけまだらにする
    rnd = random.Random(seed)
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            d = rnd.randint(-jitter, jitter)
            px[x, y] = tuple(max(0, min(255, c + d)) for c in base) + (255,)


def tile_base(color, seed):
    img = Image.new("RGBA", (TILE, TILE))
    noisy_fill(img, color, 6, seed)
    return img


def tile_patches(color, seed, count):
    # 透過タイル：小さな塊をいくつか置く（苔・草の代わり）
    rnd = random.Random(seed)
    img = Image.new("RGBA", (TILE, TILE), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    for _ in range(count):
        x, y = rnd.randint(2, TILE - 8), rnd.randint(2, TILE - 8)
        w, h = rnd.randint(3, 7), rnd.randint(2, 5)
        d.ellipse([x, y, x + w, y + h], fill=color + (255,))
    return img


def tree(trunk_w, trunk_h, crown_w, crown_h, crown_color, seed):
    # 足元（下端中央）がピボットになる前提で、下端に幹を置く
    w = max(trunk_w, crown_w) + 2
    h = trunk_h + crown_h
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx = w // 2
    d.rectangle([cx - trunk_w // 2, h - trunk_h - 2, cx + trunk_w // 2 - 1, h - 1],
                fill=(92, 72, 56, 255))
    d.ellipse([cx - crown_w // 2, 0, cx + crown_w // 2 - 1, crown_h], fill=crown_color + (255,))
    return img


def rock(w, h):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([0, h // 4, w - 1, h - 1], fill=(112, 112, 118, 255))
    d.ellipse([w // 5, h // 4 + 2, w // 2, h // 2 + 2], fill=(138, 138, 144, 255))
    return img


def enemy():
    # 単色化の確認用にフルカラー（シルエット化はシェーダー側で行う）
    img = Image.new("RGBA", (32, 48), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([10, 2, 22, 14], fill=(232, 196, 160, 255))      # 頭
    d.rectangle([9, 14, 23, 34], fill=(70, 110, 170, 255))      # 胴
    d.rectangle([10, 34, 15, 47], fill=(90, 70, 50, 255))       # 脚
    d.rectangle([17, 34, 22, 47], fill=(90, 70, 50, 255))
    d.rectangle([24, 10, 26, 40], fill=(150, 120, 80, 255))     # 鍬の柄（職業の手がかり）
    d.rectangle([22, 8, 30, 11], fill=(170, 170, 180, 255))     # 鍬の刃
    return img


def build():
    # 背景は彩度を低め（依頼書 2-4）
    return {
        "ground/L1_base/dirt_00.png": tile_base((104, 88, 70), 1),
        "ground/L1_base/dirt_01.png": tile_base((98, 84, 68), 2),
        **{f"ground/L2_moss/moss_{i:02}.png": tile_patches((84, 104, 70), 10 + i, 5)
           for i in range(4)},
        "objects/tree_giant_00.png": tree(12, 28, 60, 52, (58, 84, 60), 20),
        "objects/tree_broadleaf_00.png": tree(6, 16, 36, 32, (78, 104, 70), 21),
        "objects/rock_large_00.png": rock(40, 28),
        "enemies/villager/villager_00.png": enemy(),
    }


def main():
    ap = argparse.ArgumentParser(description="仮スプライトを生成する")
    ap.add_argument("--force", action="store_true", help="既存ファイルも上書きする")
    args = ap.parse_args()

    placeholders = build()
    for rel, img in placeholders.items():
        path = ROOT / rel
        if path.exists() and not args.force:
            print(f"[skip] {rel}（既にあります）")
            continue

        # ★ 同じフォルダに本番素材が入っていれば、仮スプライトは作らない（混ざらないように）
        own = {ROOT / r for r in placeholders}
        if any(p not in own for p in path.parent.glob("*.png")):
            print(f"[skip] {rel}（本番素材があります）")
            continue
        path.parent.mkdir(parents=True, exist_ok=True)
        img.save(path)
        print(f"[make] {rel} {img.width}x{img.height}")


if __name__ == "__main__":
    main()
