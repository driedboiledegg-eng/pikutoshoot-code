"""急降下の光の鷹（魂の鷹）の部品を、鷹のシート（ArtSource/raw/enemy_parts/hawk_v2_sheet.png）から切り出す。

2026-12-10 開発者「羽が内側と外側で関節で分かれていて、そこの動きが大事」。羽を内（腕：覆羽・次列風切）と外（手：初列風切）に分けて、
関節で動かす（LightHawk）。シートには右の羽の内・外がそろっているので、左の羽は右を左右反転して作る（開発者「左右反転で用意して」）。

シートの部品（切り出す四角は、シートのピクセル。シートを描き直したら直す）：
  見本（羽を広げた姿・羽をたたんだ姿）、頭、体、尾、足×2、右の内の羽、関節の重なり×2、右の外の羽、左の外の羽、ほか
出力：Assets/assets/enemies/hawk/spirit/<部品>.png（PPU 32・ドット）と rig.json（関節の位置。ドット）
  ★ 2026-12-10 敵の鷹（脅威 B）の部品も作る：Assets/assets/enemies/hawk/（hawk_00.png・parts/・layout.json）。
    敵の大きさに合わせて粗いドット（ENEMY_CELL）。羽は内（wing）と外（wing_tip）。jx・jy＝回る所（部品の足元から。肩・手首）。
    Unity の「Tools/敵/部品の見た目を取り込む（鷹）」で鷹の Prefab に入れる

使い方：python3 Tools/build_spirit_hawk.py
"""
import json
import subprocess
import sys
import tempfile
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
TOOLS = ROOT / "Tools"
sys.path.insert(0, str(TOOLS))
from build_enemy_parts import trim, fill_holes  # noqa: E402

SHEET = ROOT / "ArtSource/raw/enemy_parts/hawk_v2_sheet.png"
OUT = ROOT / "Assets/assets/enemies/hawk/spirit"
CELL = 6.0      # シートの何ピクセルを 1 ドットにするか（羽を広げた姿の幅 837 → 約 140 ドット。9 では羽の筋と輪郭がつぶれた）
COLORS = 24
ENEMY_CELL = 14.0   # 敵の鷹：羽を広げて約 65 ドット（前の正面の鷹は 66。10 では画面の幅の半分ほど、12 でも大きいと言われて一回り小さく）
PAD = 1             # 輪郭（シェーダー）を描くための透明な余白
ENEMY_FACE_DOWN = True   # ★ 2026-12-10 敵の鷹は頭をプレイヤー（画面の下）へ向ける（開発者「上向きで違和感。180 度回してプレイヤー向きに」）

BOXES = {
    "folded": (1097, 19, 1275, 371),     # 羽をたたんだ姿（突進）
    "head": (18, 383, 108, 518),
    "body": (124, 383, 274, 633),
    "tail": (10, 556, 148, 694),
    "wing_in_r": (313, 421, 588, 656),   # 右の内の羽（根もとが左＝体の側）
    "wing_out_r": (717, 427, 919, 658),  # 右の外の羽（根もと＝手首が左上）
}

# 組んだ時の位置（シートのピクセル。体の真ん中から。右が +x、上が +y）。試しに組んで見本の姿に合わせた値
SHOULDER = (50, 45)      # 肩（内の羽の回る所）
WRIST = (265, 65)        # 手首（外の羽の回る所）
CENTERS = {
    "head": (0, 117.5),
    "tail": (0, -174),
    "wing_in_r": (177.5, -32.5),
    "wing_out_r": (346, -20.5),
}


def snap(img, name, tmp, cell=CELL):
    src = tmp / f"{name}.png"
    img.save(src)
    out = tmp / f"small_{cell:g}"
    subprocess.run([sys.executable, str(TOOLS / "pixel_snap.py"), str(src), "-o", str(out), "--cell", f"{cell:.3f}", "--colors", str(COLORS)],
                   check=True, stdout=subprocess.DEVNULL)
    return fill_holes(trim(Image.open(out / src.name).convert("RGBA")))


def pad(img, p=PAD):
    out = Image.new("RGBA", (img.width + 2 * p, img.height + 2 * p), (0, 0, 0, 0))
    out.paste(img, (p, p))
    return out


def build_enemy(alpha, tmp):
    """敵の鷹：部品・組み上げた姿・layout.json（build_enemy_parts.py と同じ形。羽は wing と wing_tip、回る所 jx・jy）"""
    out = ROOT / "Assets/assets/enemies/hawk"
    (out / "parts").mkdir(parents=True, exist_ok=True)
    c = ENEMY_CELL
    img = {}
    for name in ("head", "body", "tail", "wing_in_r", "wing_out_r"):
        img[name] = pad(snap(trim(alpha.crop(BOXES[name])), "e_" + name, tmp, c))
    img["wing_in_l"] = img["wing_in_r"].transpose(Image.FLIP_LEFT_RIGHT)
    img["wing_out_l"] = img["wing_out_r"].transpose(Image.FLIP_LEFT_RIGHT)
    # 部品の真ん中（ドット。体の真ん中から。右・上が +）
    cen = {"body": (0, 0), "head": CENTERS["head"], "tail": CENTERS["tail"],
           "wing_in_r": CENTERS["wing_in_r"], "wing_out_r": CENTERS["wing_out_r"]}
    cen["wing_in_l"] = (-cen["wing_in_r"][0], cen["wing_in_r"][1])
    cen["wing_out_l"] = (-cen["wing_out_r"][0], cen["wing_out_r"][1])
    cen = {k: (v[0] / c, v[1] / c) for k, v in cen.items()}
    joints = {"wing_in_r": (SHOULDER[0] / c, SHOULDER[1] / c), "wing_out_r": (WRIST[0] / c, WRIST[1] / c)}
    joints["wing_in_l"] = (-joints["wing_in_r"][0], joints["wing_in_r"][1])
    joints["wing_out_l"] = (-joints["wing_out_r"][0], joints["wing_out_r"][1])
    if ENEMY_FACE_DOWN:
        # 180 度回す：絵を回し、位置は (x, y) → (-x, -y)（右の羽は左へ行く。名前はそのまま）
        img = {k: im.transpose(Image.ROTATE_180) for k, im in img.items()}
        cen = {k: (-v[0], -v[1]) for k, v in cen.items()}
        joints = {k: (-v[0], -v[1]) for k, v in joints.items()}
    roles = {"tail": ("tail", 1), "wing_in_r": ("wing", 2), "wing_in_l": ("wing", 2), "wing_out_r": ("wing_tip", 3), "wing_out_l": ("wing_tip", 3),
             "body": ("body", 5), "head": ("head", 6)}
    # 組み上げた絵の大きさ（体の真ん中から見た上下左右のはし）
    boxes = {}
    for k, im in img.items():
        cx, cy = cen[k]
        boxes[k] = (round(cx - im.width / 2), round(cy - im.height / 2))   # 左・下（ドット）
    min_x = min(b[0] for b in boxes.values()); max_x = max(b[0] + img[k].width for k, b in boxes.items())
    min_y = min(b[1] for b in boxes.values()); max_y = max(b[1] + img[k].height for k, b in boxes.items())
    half = max(-min_x, max_x)
    width, height = half * 2, max_y - min_y
    assembled = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    layout = {"name": "hawk", "width": width, "height": height, "parts": []}
    for k in sorted(img, key=lambda n: roles[n][1]):
        im = img[k]; left, bottom = boxes[k]
        x_img, y_img = left + half, height - (bottom - min_y) - im.height   # 組み上げた絵の左上から
        assembled.alpha_composite(im, (x_img, y_img))
        im.save(out / "parts" / f"{k}.png")
        foot_x, foot_y = left + im.width / 2, bottom - min_y            # 部品の足元（下端中央）。組み上げた絵の足元（下端中央）から
        part = {"name": k, "role": roles[k][0], "order": roles[k][1], "glow": False, "x": foot_x, "y": foot_y}
        if k in joints:
            part["jx"] = round(joints[k][0] - foot_x, 2)
            part["jy"] = round(joints[k][1] - min_y - foot_y, 2)
        layout["parts"].append(part)
    hx, hy = cen["head"]
    layout["eye"] = [(hx + half) / width, (hy - min_y) / height]
    assembled.save(out / "hawk_00.png")
    (out / "layout.json").write_text(json.dumps(layout, ensure_ascii=False, indent=2), encoding="utf-8")
    # 前の部品（正面の鷹）は使わないので消す
    for old in ("wing_l", "wing_r"):
        for ext in (".png", ".png.meta"):
            f = out / "parts" / (old + ext)
            if f.exists():
                f.unlink()
    print("敵の鷹：", width, "x", height, [(p["name"], p["x"], p["y"], p.get("jx"), p.get("jy")) for p in layout["parts"]])


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as t:
        tmp = Path(t)
        subprocess.run([sys.executable, str(TOOLS / "remove_bg.py"), str(SHEET), "-o", str(tmp / "alpha")], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        alpha = Image.open(next((tmp / "alpha").iterdir())).convert("RGBA")
        small = {}
        for name, box in BOXES.items():
            small[name] = snap(trim(alpha.crop(box)), name, tmp)
        build_enemy(alpha, tmp)
        small["wing_in_l"] = small["wing_in_r"].transpose(Image.FLIP_LEFT_RIGHT)
        small["wing_out_l"] = small["wing_out_r"].transpose(Image.FLIP_LEFT_RIGHT)
        for name, img in small.items():
            img.save(OUT / f"{name}.png")
            print(name, img.size)
    d = lambda p: [round(p[0] / CELL, 2), round(p[1] / CELL, 2)]
    rig = {"cell": CELL, "shoulder_r": d(SHOULDER), "wrist_r": d(WRIST), "centers": {k: d(v) for k, v in CENTERS.items()}}
    (OUT / "rig.json").write_text(json.dumps(rig, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(rig, ensure_ascii=False))


if __name__ == "__main__":
    main()
