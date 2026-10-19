"""地面の L1（土台）を、大きなシームレス画像から作る（NEAREST で縮めてから 32px の 16 枚に分ける）。

草・石の細かい色が平均で消えないよう、最も近い画素で 128×128 に縮める（README「L1（ベースの土）」の NEAREST の手順）。
出力名は 名前_r行_c列.png（Unity の「レイヤーセットを作成」が模様モード（4×4）で敷き詰める）。

使い方：
    python3 Tools/make_l1.py ArtSource/raw/ground/beach_sand.png Assets/assets/ground_beach/L1_base beach_sand
"""
import sys
from pathlib import Path

from PIL import Image

SIZE = 128
TILE = 32


def main():
    if len(sys.argv) != 4:
        raise SystemExit(__doc__)
    src, out_dir, name = Path(sys.argv[1]), Path(sys.argv[2]), sys.argv[3]
    out_dir.mkdir(parents=True, exist_ok=True)

    small = Image.open(src).convert("RGB").resize((SIZE, SIZE), Image.NEAREST)
    count = SIZE // TILE
    for r in range(count):
        for c in range(count):
            tile = small.crop((c * TILE, r * TILE, (c + 1) * TILE, (r + 1) * TILE))
            tile.save(out_dir / f"{name}_r{r:02d}_c{c:02d}.png")
    print(f"[make_l1] {name}：{count * count}枚 -> {out_dir}")


if __name__ == "__main__":
    main()
