"""急降下の光の鷹（魂の鷹）の部品を、鷹のシート（ArtSource/raw/enemy_parts/hawk_v2_sheet.png）から切り出す。

2026-12-10 開発者「羽が内側と外側で関節で分かれていて、そこの動きが大事」。羽を内（腕：覆羽・次列風切）と外（手：初列風切）に分けて、
関節で動かす（LightHawk）。シートには右の羽の内・外がそろっているので、左の羽は右を左右反転して作る（開発者「左右反転で用意して」）。

シートの部品（切り出す四角は、シートのピクセル。シートを描き直したら直す）：
  見本（羽を広げた姿・羽をたたんだ姿）、頭、体、尾、足×2、右の内の羽、関節の重なり×2、右の外の羽、左の外の羽、ほか
出力：Assets/assets/enemies/hawk/spirit/<部品>.png（PPU 32・ドット）と rig.json（関節の位置。ドット）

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


def snap(img, name, tmp):
    src = tmp / f"{name}.png"
    img.save(src)
    subprocess.run([sys.executable, str(TOOLS / "pixel_snap.py"), str(src), "-o", str(tmp / "small"), "--cell", f"{CELL:.3f}", "--colors", str(COLORS)],
                   check=True, stdout=subprocess.DEVNULL)
    return fill_holes(trim(Image.open(tmp / "small" / src.name).convert("RGBA")))


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as t:
        tmp = Path(t)
        subprocess.run([sys.executable, str(TOOLS / "remove_bg.py"), str(SHEET), "-o", str(tmp / "alpha")], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        alpha = Image.open(next((tmp / "alpha").iterdir())).convert("RGBA")
        small = {}
        for name, box in BOXES.items():
            small[name] = snap(trim(alpha.crop(box)), name, tmp)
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
