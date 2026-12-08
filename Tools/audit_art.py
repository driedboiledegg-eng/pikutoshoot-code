#!/usr/bin/env python3
# ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
# 絵の外れを探す（2026-12-08。docs/ART_STYLE.md の手順 5）
#   フォルダの絵を、仲間（同じ種類：待機・弾・攻撃 など、ファイル名の後ろで分ける）と比べて、
#   明るさ・鮮やかさ・色の数・縁取りの暗さ・描き込みの細かさ が大きく外れている物を書き出す。
#   出力：ArtSource/work/audit/<フォルダ名>.md（外れの表）と <フォルダ名>.png（外れの大きい順に並べた一覧。赤枠＝外れ）
#   使い方：python3 Tools/audit_art.py Assets/assets/weapons/v2
# ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
import argparse, glob, os, re, colorsys
import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
NAMES = {"luma": "明るさ", "sat": "鮮やかさ", "edge": "縁の暗さ", "detail": "描き込み"}   # 色の数は効果（ぼかし・光）で大きく揺れるので比べない


def kind_of(name):
    # 待機（武器そのもの）・攻撃（開いた本など）・弾・部品や効果（鎖・環・残像・印など）で仲間を分ける
    n = name[:-4]
    if n.endswith("_idle") or n.endswith("_nostring"):
        return "idle"
    if "_bullet" in n:
        return "bullet"
    if n.endswith("_attack") or n.endswith("_open"):
        return "attack"
    return "part"


def metrics(path):
    a = np.array(Image.open(path).convert("RGBA")).astype(np.float32)
    m = a[..., 3] > 128
    if m.sum() < 8:
        return None
    rgb = a[..., :3][m] / 255.0
    luma = (0.299 * rgb[:, 0] + 0.587 * rgb[:, 1] + 0.114 * rgb[:, 2])
    mx, mn = rgb.max(1), rgb.min(1)
    sat = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
    colors = len(np.unique((a[..., :3][m]).astype(np.uint8).view([('', np.uint8)] * 3)))
    pad = np.pad(m, 1)
    inner = pad[:-2, 1:-1] & pad[2:, 1:-1] & pad[1:-1, :-2] & pad[1:-1, 2:]
    edge = m & ~inner
    L = 0.299 * a[..., 0] + 0.587 * a[..., 1] + 0.114 * a[..., 2]
    edge_dark = (L[inner].mean() - L[edge].mean()) / 255.0 if inner.any() and edge.any() else 0.0
    gy, gx = np.gradient(L)
    detail = float(np.hypot(gx, gy)[m].mean() / 255.0)
    return {"luma": float(luma.mean()), "sat": float(sat.mean()), "colors": float(colors) / m.sum() * 100, "edge": float(edge_dark), "detail": detail}


def main():
    ap = argparse.ArgumentParser(description="絵の外れを探す")
    ap.add_argument("folders", nargs="+")
    ap.add_argument("--top", type=int, default=30, help="表に出す数")
    args = ap.parse_args()
    files = []
    for f in args.folders:
        files += [p for p in glob.glob(os.path.join(f, "**", "*.png"), recursive=True) if not p.endswith(".orig.png")]
    rows = []
    for p in sorted(files):
        m = metrics(p)
        if m:
            rows.append((p, kind_of(os.path.basename(p)), m))
    out_dir = os.path.join(ROOT, "ArtSource", "work", "audit")
    os.makedirs(out_dir, exist_ok=True)
    tag = "_".join(os.path.basename(os.path.normpath(f)) for f in args.folders)
    scored = []
    for kind in sorted(set(k for _, k, _ in rows)):
        grp = [r for r in rows if r[1] == kind]
        if len(grp) < 4:
            continue
        for key in NAMES:
            v = np.array([r[2][key] for r in grp])
            med = np.median(v); mad = np.median(np.abs(v - med)) * 1.4826 + 1e-6
            for r in grp:
                r[2].setdefault("_z", {})[key] = (r[2][key] - med) / mad
    for p, kind, m in rows:
        z = m.get("_z", {})
        if not z:
            continue
        worst = max(z, key=lambda k: abs(z[k]))
        scored.append((abs(z[worst]), p, kind, worst, z[worst], m))
    scored.sort(reverse=True)
    with open(os.path.join(out_dir, tag + ".md"), "w", encoding="utf-8") as f:
        f.write(f"# 絵の外れ（{', '.join(args.folders)}。{len(rows)} 枚）\n\n外れの大きさ＝仲間（同じ種類）の真ん中から、ばらつきの何倍離れているか。3 以上は作り直しの候補。\n\n")
        f.write("| 外れ | 絵 | 種類 | 一番外れている所 |\n|---|---|---|---|\n")
        for s, p, kind, worst, zv, m in scored[:args.top]:
            way = "高い" if zv > 0 else "低い"
            f.write(f"| {s:.1f} | `{os.path.relpath(p, ROOT)}` | {kind} | {NAMES[worst]}が{way} |\n")
    # 一覧の絵（外れの大きい順）
    cell = 96
    n = len(scored); cols = 16; rows_n = (n + cols - 1) // cols
    sheet = Image.new("RGB", (cols * cell, rows_n * (cell + 14)), (40, 40, 48))
    d = ImageDraw.Draw(sheet)
    for i, (s, p, kind, worst, zv, m) in enumerate(scored):
        im = Image.open(p).convert("RGBA")
        k = min((cell - 8) / im.width, (cell - 8) / im.height)
        im = im.resize((max(1, int(im.width * k)), max(1, int(im.height * k))), Image.NEAREST)
        x = (i % cols) * cell; y = (i // cols) * (cell + 14)
        sheet.paste(im, (x + (cell - im.width) // 2, y + (cell - im.height) // 2), im)
        if s >= 3:
            d.rectangle([x + 1, y + 1, x + cell - 2, y + cell - 2], outline=(230, 60, 60), width=2)
        d.text((x + 3, y + cell), f"{s:.1f}", fill=(220, 220, 220))
    sheet.save(os.path.join(out_dir, tag + ".png"))
    print(f"{len(rows)} 枚を調べた。外れ 3 以上：{sum(1 for s in scored if s[0] >= 3)} 枚 → ArtSource/work/audit/{tag}.md / .png")


if __name__ == "__main__":
    main()
