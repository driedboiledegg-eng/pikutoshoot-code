"""部品に分けて生成した敵の絵（パーツシート）を、ゲームで動かせる部品に取り込む。

シートの決まり（docs/DESIGN.md「敵の部品」）：マゼンタ背景、上の段に組み上がった見本の姿、
下の段に部品を左から順に並べる。部品の順番・置き場所は Tools/enemy_parts/<名前>.json に書く。

やること：
  ①背景を透過（remove_bg）→ ②1つずつ切り出す（split_sheet）→ ③部品を切り詰める（keep_top：胴に描き込まれた腰の布を外す等）
  → ④見本の高さが height ドットになる倍率で、全部品を同じ倍率で縮める（pixel_snap。部品は見本より part_scale 倍大きく描かれがち）
  → ⑤レシピの置き場所で組み上げた姿（死んだ時の演出・目の位置に使う）を作る
  → ⑥部品の位置（組み上げた姿の足元からのドット）を layout.json に書く。Unity の「Tools/敵/部品の見た目を取り込む」が読む

出力：Assets/assets/enemies/<名前>/<名前>_00.png（組み上げた姿）、parts/<部品>.png、layout.json

使い方：
    python3 Tools/build_enemy_parts.py Tools/enemy_parts/patrol_guard.json
"""
import json
import subprocess
import sys
import tempfile
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
TOOLS = ROOT / "Tools"
PAD = 1   # 輪郭（シェーダー）を描くための透明な余白


def run(*args):
    subprocess.run([sys.executable, *map(str, args)], check=True, stdout=subprocess.DEVNULL)


def trim(img):
    a = np.array(img)
    ys, xs = np.nonzero(a[:, :, 3] > 0)
    if len(xs) == 0:
        return img
    return img.crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))


def pad(img, p):
    out = Image.new("RGBA", (img.width + 2 * p, img.height + 2 * p), (0, 0, 0, 0))
    out.paste(img, (p, p))
    return out


def main():
    recipe_path = Path(sys.argv[1])
    recipe = json.loads(recipe_path.read_text(encoding="utf-8"))
    name = recipe["name"]
    parts = recipe["parts"]
    out_dir = ROOT / "Assets/assets/enemies" / name
    (out_dir / "parts").mkdir(parents=True, exist_ok=True)

    with tempfile.TemporaryDirectory() as tmp:
        tmp = Path(tmp)
        run(TOOLS / "remove_bg.py", ROOT / "ArtSource/raw" / recipe["raw"], "-o", tmp / "alpha")
        alpha = next((tmp / "alpha").iterdir())
        run(TOOLS / "split_sheet.py", alpha, "-o", tmp / "pieces", "--prefix", "p", "--merge", recipe.get("merge", 20))
        pieces = sorted((tmp / "pieces").glob("p_*.png"))
        if len(pieces) != len(parts) + 1:
            raise SystemExit(f"切り出した数（{len(pieces)}）が、見本1つ＋部品{len(parts)}つと合いません。merge を変えるか、シートを確かめてください")

        reference = Image.open(pieces[0]).convert("RGBA")
        cell = reference.height / recipe["height"]
        part_cell = cell / recipe.get("part_scale", 1.0)
        colors = str(recipe.get("colors", 24))

        small = {}
        for spec, src in zip(parts, pieces[1:]):
            img = Image.open(src).convert("RGBA")
            if "keep_top" in spec:
                img = img.crop((0, 0, img.width, round(img.height * spec["keep_top"])))
            cut = tmp / f"{spec['name']}.png"
            img.save(cut)
            run(TOOLS / "pixel_snap.py", cut, "-o", tmp / "small", "--cell", f"{part_cell:.3f}", "--colors", colors)
            small[spec["name"]] = trim(Image.open(tmp / "small" / cut.name).convert("RGBA"))

    # ─── 組み上げる（見本の格子：中心 cx・上端 top） ───
    placed = []
    for spec in parts:
        img = small[spec["name"]]
        left = spec["cx"] - img.width // 2
        placed.append((spec, img, left, spec["top"]))
    min_x = min(l for _, _, l, _ in placed)
    max_x = max(l + i.width for _, i, l, _ in placed)
    min_y = min(t for _, _, _, t in placed)
    max_y = max(t + i.height for _, i, _, t in placed)
    center = recipe.get("center_x", (min_x + max_x) / 2)
    half = int(np.ceil(max(center - min_x, max_x - center)))
    width, height = half * 2 + 2 * PAD, (max_y - min_y) + 2 * PAD
    ox, oy = int(round(center - half)) - PAD, min_y - PAD   # 見本の格子 → 組み上げた絵の座標

    assembled = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    layout = {"name": name, "width": width, "height": height, "parts": []}
    for spec, img, left, top in sorted(placed, key=lambda p: p[0]["order"]):
        x, y = left - ox, top - oy
        assembled.alpha_composite(img, (x, y))
        tile = pad(img, PAD)
        tile.save(out_dir / "parts" / f"{spec['name']}.png")
        # 部品の足元（下端中央）の位置。組み上げた絵の足元（下端中央）から、右・上がプラス
        layout["parts"].append({
            "name": spec["name"], "role": spec["role"], "order": spec["order"],
            "x": (x - PAD + tile.width / 2) - width / 2,
            "y": height - (y - PAD + tile.height),
        })

    # 目の位置：兜の下の方の暗い所の中心（組み上げた絵に対する割合。左下が0）
    head = next(p for p in placed if p[0]["role"] == "head")
    h_img, hx, hy = head[1], head[2] - ox, head[3] - oy
    a = np.array(h_img).astype(int)
    dark = (a[:, :, 3] > 0) & (a[:, :, :3].sum(2) < 90)
    dark[: h_img.height // 2] = False
    ys, xs = np.nonzero(dark)
    if len(xs):
        ex, ey = hx + xs.mean() + 0.5, hy + ys.mean() + 0.5
        layout["eye"] = [ex / width, 1 - ey / height]

    assembled.save(out_dir / f"{name}_00.png")
    (out_dir / "layout.json").write_text(json.dumps(layout, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"[build_enemy_parts] {name}：部品{len(parts)}つ、組み上げた姿 {width}x{height} -> {out_dir.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
