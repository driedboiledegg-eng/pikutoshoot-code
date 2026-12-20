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
from scipy import ndimage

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


def fill_holes(img):
    """部品の中にあいた小さな透明の穴を埋める（穴があると、敵の輪郭がそこにも描かれて点に見える）。
    埋める色は、まわりの不透明な画素のうち一番暗い色"""
    a = np.array(img)
    solid = a[:, :, 3] > 0
    holes = ndimage.binary_fill_holes(solid) & ~solid
    # 縁に開いた小さなくぼみ（上下左右のうち3方向が絵）も埋める。2回くり返す
    for _ in range(2):
        filled = solid | holes
        p = np.pad(filled, 1)
        around = p[:-2, 1:-1].astype(int) + p[2:, 1:-1] + p[1:-1, :-2] + p[1:-1, 2:]
        holes |= (~filled) & (around >= 3)
    if not holes.any():
        return img
    rgb = a[:, :, :3].astype(int)
    for y, x in zip(*np.nonzero(holes)):
        y0, y1, x0, x1 = max(0, y - 1), y + 2, max(0, x - 1), x + 2
        around = solid[y0:y1, x0:x1]
        if around.any():
            colors = rgb[y0:y1, x0:x1][around]
            a[y, x, :3] = colors[colors.sum(1).argmin()]
        else:
            a[y, x, :3] = rgb[solid][rgb[solid].sum(1).argmin()]
        a[y, x, 3] = 255
    return Image.fromarray(a)


GLOW_LIGHT = (255, 246, 192)   # 灯りのいちばん明るい所
GLOW_MAIN = (255, 214, 74)     # 灯りの黄色


def light_up(img):
    """灯りを入れる部品（"glow": true。ランタンなど）：明るい所（ガラス）を黄色く明るく塗り直し、
    本当の色で残す印（R＝本当の色で残す、G＝暖かく光らせる）を返す。印は Unity が _KeepMask として結びつける"""
    a = np.array(img).astype(int)
    solid = a[:, :, 3] > 0
    lum = a[:, :, 0] * 0.3 + a[:, :, 1] * 0.59 + a[:, :, 2] * 0.11
    glass = solid & (lum > 150)
    if glass.any():
        bright = glass & (lum >= np.percentile(lum[glass], 60))
        a[glass, :3] = GLOW_MAIN
        a[bright, :3] = GLOW_LIGHT
    mask = np.zeros_like(a)
    mask[solid, 0] = 255          # 持ち物の全体を本当の色で（魔物化の紫にしない）
    mask[glass, 1] = 255          # ガラスを暖かく光らせる
    mask[:, :, 3] = 255
    return Image.fromarray(a.astype(np.uint8)), Image.fromarray(mask.astype(np.uint8))


def keep_true_color(img):
    """本当の色で残す部品（"keep": true。水晶玉など）：色は変えず、全体を本当の色で残す印だけ作る"""
    a = np.array(img)
    mask = np.zeros_like(a)
    mask[a[:, :, 3] > 0, 0] = 255
    mask[:, :, 3] = 255
    return img, Image.fromarray(mask)


ROLE_ORDER = {"body": 2, "hang": 3, "arm": 4, "shoulder": 5, "head": 6, "hand": 7,
              "tail": 1, "leg_h": 1, "leg_f": 5, "wing": 4, "ear": 5}


def auto_place_bird(parts, small):
    """鳥（正面・やや上から、宙に浮く）：尾羽（体の奥＝上に広がる）→ 胴 → 翼（胴の両脇）→ 頭（胴の上に重ねる）"""
    def find(role, side=None):
        for p in parts:
            if p.get("skip") or p["role"] != role:
                continue
            if side and not p["name"].endswith("_" + side):
                continue
            return p
        return None
    size = lambda p: small[p["name"]].size if p else (0, 0)
    pos = {}
    tail, body, head = find("tail"), find("body"), find("head")
    tw, th = size(tail); bw, bh = size(body); hw, hh = size(head)
    body_top = round(th * 0.55) if tail else 0
    if tail: pos[tail["name"]] = (0, 0)
    if body: pos[body["name"]] = (0, body_top)
    if head: pos[head["name"]] = (0, body_top - round(hh * 0.15))
    for side, sign in (("l", -1), ("r", 1)):
        wing = find("wing", side)
        if wing:
            ww, wh = size(wing)
            pos[wing["name"]] = (sign * (bw / 2 - ww * 0.1), body_top + round(bh * 0.05))
    return pos


def auto_place_hopper(parts, small):
    """うさぎ（正面・やや上から）：胴（上に丸い尻尾）→ 後ろ脚（胴の両脇）→ 頭（胴の下半分に重ねる）→ 耳（頭の上から立つ）"""
    def find(role, side=None):
        for p in parts:
            if p.get("skip") or p["role"] != role:
                continue
            if side and not p["name"].endswith("_" + side):
                continue
            return p
        return None
    size = lambda p: small[p["name"]].size if p else (0, 0)
    pos = {}
    body, head = find("body"), find("head")
    bw, bh = size(body); hw, hh = size(head)
    ear_h = max((size(find("ear", s))[1] for s in ("l", "r")), default=0)
    body_top = 0
    head_top = body_top + round(bh * 0.4)
    if body: pos[body["name"]] = (0, body_top)
    if head: pos[head["name"]] = (0, head_top)
    for side, sign in (("l", -1), ("r", 1)):
        ear, hind = find("ear", side), find("leg_h", side)
        if ear:
            ew, eh = size(ear)
            pos[ear["name"]] = (sign * (hw * 0.38), head_top - eh + 4)
        if hind:
            gw, gh = size(hind)
            pos[hind["name"]] = (sign * (bw / 2 - gw * 0.15), body_top + round(bh * 0.25))
    return pos


def auto_place_animal(parts, small):
    """四つ足の動物（正面・やや上から。頭が手前、胴が奥）：尻尾 → 胴 → 後ろ脚（胴の両脇） → 頭（胴の下半分に重ねる）
      → 前脚（頭の下の両脇）。名前の _l / _r で左右（_l が画面の左）"""
    def find(role, side=None):
        for p in parts:
            if p.get("skip") or p["role"] != role:
                continue
            if side and not p["name"].endswith("_" + side):
                continue
            return p
        return None

    def size(p):
        return small[p["name"]].size if p else (0, 0)

    pos = {}
    tail, body, head = find("tail"), find("body"), find("head")
    tw, th = size(tail)
    bw, bh = size(body)
    hw, hh = size(head)
    body_top = round(th * 0.55) if tail else 0
    if tail: pos[tail["name"]] = (0, 0)
    if body: pos[body["name"]] = (0, body_top)
    head_top = body_top + round(bh * 0.35)
    if head: pos[head["name"]] = (0, head_top)
    for side, sign in (("l", -1), ("r", 1)):
        hind, front = find("leg_h", side), find("leg_f", side)
        if hind:
            gw, gh = size(hind)
            pos[hind["name"]] = (sign * (bw / 2 - gw * 0.3), body_top + round(bh * 0.4))
        if front:
            fw, fh = size(front)
            # 前脚は頭の陰から出る（付け根は頭に隠れ、足先だけが頭の下にのぞく）
            pos[front["name"]] = (sign * (hw / 2 - fw * 0.35), head_top + round(hh * 0.2))
    return pos


def auto_place(parts, small, arm_overlap=None, hand_overlap=3, head_lift=2, head_overlap=0.35):
    """置き場所（cx・top）が書かれていない部品を、大きさから決まった形に並べる（ドット。中心 x=0）
      頭（帽子・兜）を一番上に → 胴は頭の下3割に重ねる → 上腕は胴の肩の外側 → 手は上腕の下（上腕が無ければ胴の脇）
      → 肩当ては胴の上の角 → 腰の小物は胴の右下。名前の _l / _r で左右を決める（_l が画面の左）"""
    def find(role, side=None):
        for p in parts:
            if p.get("skip") or p.get("weapon") or p["role"] != role:
                continue
            if side and not p["name"].endswith("_" + side):
                continue
            return p
        return None

    def size(p):
        return small[p["name"]].size if p else (0, 0)

    pos = {}
    head, body = find("head"), find("body")
    hw, hh = size(head)
    bw, bh = size(body)
    # 胴は頭の下3割に重ねる。head_lift ドットだけ胴を下げて、頭が少し浮いて見えるようにする（中身の無い殻が浮いている）
    # head_overlap：頭の高さのうち胴に重ねる割合（ドワーフは長いひげが胸に垂れるので大きく。2026-10-30）
    torso_top = hh - round(hh * head_overlap) + head_lift if head else 0
    if head: pos[head["name"]] = (0, 0)
    if body: pos[body["name"]] = (0, torso_top)
    for side, sign in (("l", -1), ("r", 1)):
        arm, hand, shoulder = find("arm", side), find("hand", side), find("shoulder", side)
        aw, ah = size(arm)
        sw, sh = size(shoulder)
        nw, nh = size(hand)
        if arm:
            # 上腕を胴にどれだけ重ねるか：arm_overlap（上腕の幅に対する割合）。無ければ3ドット
            inset = aw * arm_overlap if arm_overlap is not None else 3
            arm_cx = sign * (bw / 2 + aw / 2 - inset)
            pos[arm["name"]] = (arm_cx, torso_top + 1)
        if shoulder:
            pos[shoulder["name"]] = (sign * (bw / 2 - 1), torso_top - 1)
        if hand:
            if arm:
                pos[hand["name"]] = (arm_cx, torso_top + 1 + ah - hand_overlap)
            elif shoulder:
                pos[hand["name"]] = (sign * (bw / 2 - 1), torso_top - 1 + sh - 1)
            else:
                pos[hand["name"]] = (sign * (bw / 2 + nw / 2 - 1), torso_top + 3)
    for p in parts:
        if p["role"] == "hang" and not p.get("skip") and not p.get("weapon"):
            pos[p["name"]] = (bw * 0.3, torso_top + round(bh * 0.5))
    return pos


def pad(img, p):
    out = Image.new("RGBA", (img.width + 2 * p, img.height + 2 * p), (0, 0, 0, 0))
    out.paste(img, (p, p))
    return out


def load_parts(recipe, height=None, tmp=None):
    """シートから部品を切り出し、仕上がりのドットに縮める。height を渡すと、その高さの見本に合わせる（脅威Dの小さい体など）。
    戻り値：部品の指定（コピー）と、名前 → 縮めた絵"""
    parts = [dict(p) for p in recipe["parts"]]
    height = height or recipe["height"]
    role_scale = recipe.get("role_scale", {})
    run(TOOLS / "remove_bg.py", ROOT / "ArtSource/raw" / recipe["raw"], "-o", tmp / "alpha")
    alpha = next((tmp / "alpha").iterdir())
    run(TOOLS / "split_sheet.py", alpha, "-o", tmp / "pieces", "--prefix", "p", "--merge", recipe.get("merge", 20))
    pieces = sorted((tmp / "pieces").glob("p_*.png"))
    if len(pieces) != len(parts) + 1:
        raise SystemExit(f"{recipe['name']}：切り出した数（{len(pieces)}）が、見本1つ＋部品{len(parts)}つと合いません。merge を変えるか、シートを確かめてください")

    reference = Image.open(pieces[0]).convert("RGBA")
    cell = reference.height / height
    part_cell = cell / recipe.get("part_scale", 1.0)
    colors = str(recipe.get("colors", 24))

    small = {}
    for spec, src in zip(parts, pieces[1:]):
        if spec.get("skip"):
            continue   # シートにはあるが使わない部品
        img = Image.open(src).convert("RGBA")
        if spec.get("weapon"):
            # 武器としてシートに描かれている物（釣り竿など）：武器の絵として保存する（部品にはしない）
            spec["_weapon_src"] = img
            continue
        if spec.get("flip"):
            img = img.transpose(Image.FLIP_LEFT_RIGHT)
        if spec.get("flip_v"):
            img = img.transpose(Image.FLIP_TOP_BOTTOM)   # 上下反転（鳥の尾羽：下向きに描かれたものを、体の奥へ広げる）
        if "keep_top" in spec:
            img = img.crop((0, 0, img.width, round(img.height * spec["keep_top"])))
        cut = tmp / f"{spec['name']}.png"
        img.save(cut)
        # 役割ごとの大きさ（上腕・手を胴より小さめに。role_scale）
        c = part_cell / role_scale.get(spec["role"], 1.0)
        run(TOOLS / "pixel_snap.py", cut, "-o", tmp / "small", "--cell", f"{c:.3f}", "--colors", colors)
        small[spec["name"]] = fill_holes(trim(Image.open(tmp / "small" / cut.name).convert("RGBA")))

    # 灯りを入れる部品・本当の色で残す部品
    for spec in parts:
        if spec.get("skip") or spec.get("weapon"):
            continue
        if spec.get("glow"):
            small[spec["name"]], spec["_keep"] = light_up(small[spec["name"]])
        elif spec.get("keep"):
            small[spec["name"]], spec["_keep"] = keep_true_color(small[spec["name"]])
    return parts, small


def save_weapons(parts, recipe, tmp):
    colors = str(recipe.get("colors", 24))
    for spec in parts:
        if not spec.get("weapon") or "_weapon_src" not in spec:
            continue
        cut = tmp / f"{spec['name']}.png"
        spec["_weapon_src"].save(cut)
        run(TOOLS / "pixel_snap.py", cut, "-o", tmp / "weapon", "--height", spec.get("weapon_height", 40), "--colors", colors)
        weapon = pad(fill_holes(trim(Image.open(tmp / "weapon" / cut.name).convert("RGBA"))), PAD)
        weapon.save(ROOT / "Assets/assets/weapons" / f"{spec['name']}_00.png")
        print(f"[build_enemy_parts] 武器の絵 {spec['name']}_00.png {weapon.width}x{weapon.height}")


def compose(name, parts, small, out_dir, recipe):
    """部品を並べて、組み上げた姿・部品の絵・layout.json を out_dir に書く"""
    (out_dir / "parts").mkdir(parents=True, exist_ok=True)

    # 置き場所が書かれていない部品は、大きさから自動で並べる（dx・dy で少しずらせる）
    roles = {p["role"] for p in parts if not p.get("skip")}
    if "wing" in roles:
        auto = auto_place_bird(parts, small)
    elif "ear" in roles:
        auto = auto_place_hopper(parts, small)
    elif roles & {"leg_f", "leg_h"}:
        auto = auto_place_animal(parts, small)
    else:
        auto = auto_place(parts, small, recipe.get("arm_overlap"), recipe.get("hand_overlap", 3), recipe.get("head_lift", 2),
                          recipe.get("head_overlap", 0.35))
    for spec in parts:
        if spec.get("skip") or spec.get("weapon"):
            continue
        if "cx" not in spec or "top" not in spec:
            cx, top = auto[spec["name"]]
            spec["cx"], spec["top"] = cx + spec.get("dx", 0), top + spec.get("dy", 0)
            spec["_auto"] = True
        spec.setdefault("order", ROLE_ORDER.get(spec["role"], 3))

    # 組み上げる（見本の格子：中心 cx・上端 top）
    #   置き場所は layout_height ドットの見本で書いておき、height に合わせて縮める（大きさだけ変えられるように）
    k = recipe["height"] / recipe.get("layout_height", recipe["height"])
    placed = []
    for spec in parts:
        if spec.get("skip") or spec.get("weapon"):
            continue
        img = small[spec["name"]]
        kk = 1 if spec.get("_auto") else k   # 自動の置き場所は、もう仕上がりのドットで出している
        left = round(spec["cx"] * kk - img.width / 2)
        placed.append((spec, img, left, round(spec["top"] * kk)))
    used = [p for p in parts if not p.get("skip") and not p.get("weapon")]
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
    if recipe.get("elbow"):
        layout["elbow"] = True   # ★ 2026-12-20 腕をひじで分けた絵（ボス）：二の腕＝arm・前腕＋こぶし＝hand。ひじを外へ曲げて持ち手へ届かせる
    for spec, img, left, top in sorted(placed, key=lambda p: p[0]["order"]):
        x, y = left - ox, top - oy
        assembled.alpha_composite(img, (x, y))
        tile = pad(img, PAD)
        tile.save(out_dir / "parts" / f"{spec['name']}.png")
        if "_keep" in spec:
            # 印も同じ余白にする（黒＝何も残さない）
            mask = Image.new("RGBA", tile.size, (0, 0, 0, 255))
            mask.paste(spec["_keep"], (PAD, PAD))
            mask.save(out_dir / "parts" / f"{spec['name']}_keep.png")
        # 部品の足元（下端中央）の位置。組み上げた絵の足元（下端中央）から、右・上がプラス
        layout["parts"].append({
            "name": spec["name"], "role": spec["role"], "order": spec["order"], "glow": bool(spec.get("glow")),
            "x": (x - PAD + tile.width / 2) - width / 2,
            "y": height - (y - PAD + tile.height),
        })

    # 目の位置（組み上げた絵に対する割合。左下が0）
    head = next(p for p in placed if p[0]["role"] == "head")
    h_img, hx, hy = head[1], head[2] - ox, head[3] - oy
    if "eye_in_head" in recipe:
        # 動物など、顔が描いてある頭：レシピで頭の中の目の位置を指定する（頭の絵に対する割合。左上が0）
        ex = hx + h_img.width * recipe["eye_in_head"][0]
        ey = hy + h_img.height * recipe["eye_in_head"][1]
        layout["eye"] = [ex / width, 1 - ey / height]
    else:
        # 兜・帽子の下の方の暗い所（中身の無い殻の顔）の中心
        a = np.array(h_img).astype(int)
        dark = (a[:, :, 3] > 0) & (a[:, :, :3].sum(2) < 90)
        dark[: h_img.height // 2] = False
        ys, xs = np.nonzero(dark)
        if len(xs):
            ex, ey = hx + xs.mean() + 0.5, hy + ys.mean() + 0.5
            layout["eye"] = [ex / width, 1 - ey / height]

    assembled.save(out_dir / f"{name}_00.png")
    (out_dir / "layout.json").write_text(json.dumps(layout, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"[build_enemy_parts] {name}：部品{len(used)}つ、組み上げた姿 {width}x{height} -> {out_dir.relative_to(ROOT)}")


def main():
    recipe_path = Path(sys.argv[1])
    recipe = json.loads(recipe_path.read_text(encoding="utf-8"))
    name = recipe["name"]
    out_dir = ROOT / "Assets/assets/enemies" / name
    # ★ もとからある敵の絵のフォルダ（このツールが作っていない＝layout.json が無い）には書かない（上書きして絵が消えるため）
    if (out_dir / f"{name}_00.png").exists() and not (out_dir / "layout.json").exists():
        raise SystemExit(f"{out_dir.relative_to(ROOT)} には、もとからある敵の絵があります。レシピの name を <名前>_parts などに変えてください")

    with tempfile.TemporaryDirectory() as tmp:
        tmp = Path(tmp)
        parts, small = load_parts(recipe, tmp=tmp)
        save_weapons(parts, recipe, tmp)
    compose(name, parts, small, out_dir, recipe)


if __name__ == "__main__":
    main()
