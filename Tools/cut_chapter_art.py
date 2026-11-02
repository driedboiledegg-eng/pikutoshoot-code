"""章の地面と地上物のシートを、build_assets.py が読める形に切り分ける（4章から。5〜12章も CHAPTERS に足せば使える）。

  ground/chN_<地面>_l1.png     → raw/chN/<地面>_l1.png（そのまま写す）
  ground/chN_<地面>_sheet.png  → raw/chN/<地面>_l2/_l3/_l4.png（上・中・下の段で切る）
  objects/chN_<地面>_objects.png → raw/chN/<地面>_<名前>.png（1つずつ。隣の物は背景色で塗りつぶす）
  chN/weapons/sheet_a.png などのまとめたシート → raw/chN/<weapons|skills|special>/cut/<名前>.png（SHEETS）

地上物は、上の段から左→右の順に、CHAPTERS の名前を当てる（プロンプトの 1. 2. … の順）。
数が合わない時は止まるので、合わない絵だけ作り直すか、--merge を変える。

使い方：
    python3 Tools/cut_chapter_art.py 4             # 4章を全部
    python3 Tools/cut_chapter_art.py 4 --check     # 切らずに、見つかった数だけ表示
その後：
    python3 Tools/build_assets.py c4_              # 透過・ドットに揃えて Assets/assets へ
    python3 Tools/make_l1.py ...                   # L1（下の CHAPTERS を見て、build_assets の後に自動で実行される）
"""
import argparse
import subprocess
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = Path(__file__).resolve().parent.parent
RAW = ROOT / "ArtSource" / "raw"
ASSETS = ROOT / "Assets" / "assets"
MAGENTA = (255, 0, 255)

# 地面の名前 → 地上物の名前（プロンプトの 1〜7 の順）
CHAPTERS = {
    4: {
        "snowfield": ["pine", "boulder", "rock", "fence", "lamp_post", "cart", "snow_pile"],
        "steam_town": ["chimney", "street_lamp", "crates", "pressure_tank", "gear_sign", "house", "pipe_junction"],
        "railway": ["signal_post", "water_tower", "coal_pile", "snow_rock", "sleeper_stack", "pine", "switch_lever"],
        "factory": ["boiler", "conveyor", "crane", "iron_plates", "toolbox_cart", "giant_gear", "furnace"],
        "laboratory": ["tesla_coil", "glass_tank", "lab_desk", "crystal_pillar", "cable_spool", "broken_capsule", "telescope"],
    },
}


# 1枚にまとめたシート → 1つずつ（raw/chN/ からの相対パス, 出力フォルダ, 名前の並び（上の段から左→右）, merge）
SHEETS = {
    4: [
        ("weapons/sheet_a.png", "weapons", ["grapple_gun", "steam_pile", "chainsaw", "ram_cannon", "long_rifle",
         "gear_launcher", "lightning_coil", "frost_mine", "clockwork_soldier", "steam_vent", "lightning_rod",
         "alchemist_twin_swords*2", "great_pile_driver", "great_discharge"], 6),
        ("skills/sheet_a.png", "skills", ["OverheatFurnace", "BoilerDoll", "ScoutDrone", "BlizzardVeil",
         "RecoilCannon", "OrbitExpander", "MirrorCharge", "GrandExperiment"], 8),
        ("special_objects.png", "special", ["steam_valve", "steam_valve_broken", "lightning_pillar",
         "lightning_pillar_broken", "boiler_doll", "scout_drone", "steam_stake", "frost_mine_placed",
         "vial_burst", "aiming_goggles", "spare_gear"], 10),
    ],
}


def bg_mask(img):
    """背景（マゼンタに近い色）なら True。"""
    a = np.asarray(img.convert("RGB")).astype(int)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    return (r > 180) & (b > 180) & (g < 110)


def blobs(img, merge):
    """背景でない所を merge px 太らせてつなげ、まとまりごとの (箱, 元の画素の印) を返す。"""
    fg = ~bg_mask(img)
    fg = ndimage.binary_opening(fg, iterations=1)  # フチのにじみの点を消す
    grown = ndimage.binary_dilation(fg, iterations=merge)
    labels, n = ndimage.label(grown)
    out = []
    for i, sl in enumerate(ndimage.find_objects(labels), start=1):
        part = fg & (labels == i)
        area = int(part.sum())
        if area == 0:
            continue
        ys, xs = np.nonzero(part)
        box = (xs.min(), ys.min(), xs.max() + 1, ys.max() + 1)
        out.append(dict(box=box, mask=part, area=area))
    return out


def reading_order(items):
    """上の段から、左→右に並べる（中心の高さが近い物を同じ段とみなす）。"""
    items = sorted(items, key=lambda it: (it["box"][1] + it["box"][3]) / 2)
    rows, cur = [], []
    for it in items:
        cy = (it["box"][1] + it["box"][3]) / 2
        h = it["box"][3] - it["box"][1]
        if cur:
            prev = cur[-1]
            pcy = (prev["box"][1] + prev["box"][3]) / 2
            ph = prev["box"][3] - prev["box"][1]
            if abs(cy - pcy) > max(h, ph) * 0.5:
                rows.append(cur)
                cur = []
        cur.append(it)
    if cur:
        rows.append(cur)
    return [it for row in rows for it in sorted(row, key=lambda it: it["box"][0])]


def cut_objects(src, names, out_dir, prefix, merge, check):
    """名前の後ろに *2 と書くと、並びで続く2つのかけらを1つの絵にする（離して描かれた双剣など）。"""
    img = Image.open(src).convert("RGB")
    plan = []
    for n in names:
        base, _, k = n.partition("*")
        plan.append((base, int(k) if k else 1))
    need = sum(k for _, k in plan)
    found = [b for b in blobs(img, merge) if b["area"] >= 1500]
    found = sorted(found, key=lambda b: -b["area"])
    if len(found) < need:
        raise SystemExit(f"{src.name}：{need}個のはずが {len(found)}個しか見つからない（merge を下げる）")
    keep = reading_order(found[:need])
    extra = found[need:]
    print(f"  {src.name}：{len(plan)}個" + (f"（小さなかけら {len(extra)}個は捨てる）" if extra else ""))
    if check:
        return
    a = np.asarray(img)
    i = 0
    for name, k in plan:
        group = keep[i:i + k]
        i += k
        mask = np.zeros(a.shape[:2], bool)
        for it in group:
            mask |= it["mask"]
        x0 = min(it["box"][0] for it in group); y0 = min(it["box"][1] for it in group)
        x1 = max(it["box"][2] for it in group); y1 = max(it["box"][3] for it in group)
        pad = 12
        x0, y0 = max(0, x0 - pad), max(0, y0 - pad)
        x1, y1 = min(img.width, x1 + pad), min(img.height, y1 + pad)
        piece = a[y0:y1, x0:x1].copy()
        piece[~mask[y0:y1, x0:x1]] = MAGENTA  # 隣の物やかけらを消す
        Image.fromarray(piece).save(out_dir / (f"{prefix}_{name}.png" if prefix else f"{name}.png"))


def cut_bands(src, out_dir, prefix, check):
    """飾りのシートを、背景だけの横の帯で上・中・下の3段に切る。"""
    img = Image.open(src).convert("RGB")
    fg = ~bg_mask(img)
    rows = fg.sum(axis=1) > 2
    bands, start = [], None
    for y, on in enumerate(rows):
        if on and start is None:
            start = y
        elif not on and start is not None:
            bands.append([start, y])
            start = None
    if start is not None:
        bands.append([start, len(rows)])
    # 段の中の小さな隙間でつながりが切れた物を、近い段に合わせて3つにまとめる
    while len(bands) > 3:
        gaps = [bands[i + 1][0] - bands[i][1] for i in range(len(bands) - 1)]
        i = int(np.argmin(gaps))
        bands[i] = [bands[i][0], bands[i + 1][1]]
        del bands[i + 1]
    if len(bands) != 3:
        raise SystemExit(f"{src.name}：3段に分けられない（{len(bands)}段）")
    print(f"  {src.name}：3段（高さ {', '.join(str(b - a) for a, b in bands)}）")
    if check:
        return
    for (y0, y1), layer in zip(bands, ["l2", "l3", "l4"]):
        y0, y1 = max(0, y0 - 8), min(img.height, y1 + 8)
        img.crop((0, y0, img.width, y1)).save(out_dir / f"{prefix}_{layer}.png")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("chapter", type=int)
    ap.add_argument("--check", action="store_true", help="切らずに数だけ見る")
    ap.add_argument("--merge", type=int, default=20, help="地上物で、この距離(px)以内の破片を同じ物にする")
    ap.add_argument("--no-l1", action="store_true", help="L1 のタイルを作らない")
    args = ap.parse_args()

    ch = args.chapter
    if ch not in CHAPTERS:
        raise SystemExit(f"{ch}章の名前が CHAPTERS にない")
    out_dir = RAW / f"ch{ch}"
    out_dir.mkdir(exist_ok=True)

    for ground, names in CHAPTERS[ch].items():
        print(f"[{ground}]")
        l1 = RAW / "ground" / f"ch{ch}_{ground}_l1.png"
        if not args.check:
            Image.open(l1).convert("RGB").save(out_dir / f"{ground}_l1.png")
            if not args.no_l1:
                subprocess.run([sys.executable, str(ROOT / "Tools" / "make_l1.py"), str(l1),
                                str(ASSETS / f"ground_{ground}" / "L1_base"), f"{ground}_ground"], check=True)
        cut_bands(RAW / "ground" / f"ch{ch}_{ground}_sheet.png", out_dir, ground, args.check)
        cut_objects(RAW / "objects" / f"ch{ch}_{ground}_objects.png", names, out_dir, ground, args.merge, args.check)

    for src, sub, names, merge in SHEETS.get(ch, []):
        print(f"[{sub}]")
        dst = out_dir / sub / "cut"
        dst.mkdir(parents=True, exist_ok=True)
        cut_objects(out_dir / src, names, dst, "", merge, args.check)


if __name__ == "__main__":
    main()
