#!/usr/bin/env python3
# ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
# ステージごとの背景（地面の層）・生成物（地上物）・生成割合の一覧（2026-12-20）
#   開発者「それぞれのステージの背景画像、生成物、生成割合…結構大事」。章を仕上げる手順の「背景・生成物の見直し」で使う。
#   StageData（Resources/StageData/C<章>_StageNN_Data）→ 地面の層（GroundLayerSet）・地上物（GroundObjectSet）を読み、
#     ・docs/STAGE_SCENERY_NOW.md：ステージ → 地面の層・地上物の種類・重み・割合・置く確率・中央から離す距離・置き物（setPieces）
#     ・ArtSource/work/scenery/ch<章>.png：ステージごとのおおよその見た目（地面を並べ、地上物を同じ決まりで散らした目安。ノイズは省く）
#   値の正本は各章の Setup メニュー（例：Assets/Editor/Chapter3SetupMenu.cs の Objects・Tune）。直したらメニューを実行してから作り直す。
#   使い方：python3 Tools/list_stage_scenery.py            （全部の章の一覧＋全部の章の見た目）
#           python3 Tools/list_stage_scenery.py 3          （一覧は全部、見た目は 3 章だけ）
# ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
import json, os, random, re, sys, glob
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PPU = 32


def guid_map():
    m = {}
    for meta in glob.glob(os.path.join(ROOT, "Assets", "**", "*.meta"), recursive=True):
        try:
            with open(meta, encoding="utf-8", errors="ignore") as f:
                for line in f:
                    if line.startswith("guid: "):
                        m[line[6:].strip()] = meta[:-5]
                        break
        except OSError:
            pass
    return m


def unesc(s):
    s = s.strip()
    if s.startswith('"') and s.endswith('"'):
        s = s[1:-1].encode("latin-1", "backslashreplace").decode("unicode_escape")
    return s


GUID = re.compile(r"guid: ([0-9a-f]{32})")


def parse_list(text, key):
    """key: の下の - の並び（2 段字下げ）を、項目ごとの行のまとまりに分ける"""
    m = re.search(rf"^  {key}:\n((?:  [- ].*\n|    .*\n)*)", text, re.M)
    if not m:
        return []
    items, cur = [], None
    for line in m.group(1).splitlines():
        if line.startswith("  - "):
            cur = [line[4:]]
            items.append(cur)
        elif cur is not None:
            cur.append(line[4:])
    return items


def field(lines, name):
    for i, l in enumerate(lines):
        if l.startswith(name + ":"):
            return l[len(name) + 1:].strip(), i
    return None, -1


def sprites_of(lines, gm):
    out, on = [], False
    for l in lines:
        if l.startswith("sprites:"):
            on = True
            continue
        if on:
            if l.startswith("- {"):
                g = GUID.search(l)
                if g and g.group(1) in gm:
                    out.append(gm[g.group(1)])
            else:
                break
    return out


def read_objects(path, gm):
    t = open(path, encoding="utf-8").read()
    g = lambda k, d=0.0: float(re.search(rf"^  {k}: (.*)$", t, re.M).group(1)) if re.search(rf"^  {k}: ", t, re.M) else d
    entries = []
    for lines in parse_list(t, "entries"):
        name, _ = field(lines, "name")
        if name is None:
            name = lines[0].split(":", 1)[1].strip()
        e = {"name": name.strip(), "sprites": sprites_of(lines, gm)}
        for k in ("weight", "minDistanceFromCenter", "noiseMin", "noiseMax"):
            v, _ = field(lines, k)
            e[k] = float(v) if v is not None else 0.0
        entries.append(e)
    return {"name": os.path.basename(path)[:-6], "seed": int(g("seed", 0)), "cell": g("cellSize", 1.5), "density": g("density", 0.18), "entries": entries}


def read_layers(path, gm):
    t = open(path, encoding="utf-8").read()
    layers = []
    for lines in parse_list(t, "layers"):
        name = lines[0].split(":", 1)[1].strip()
        d = {"name": name, "sprites": sprites_of(lines, gm)}
        for k in ("patternColumns", "patternRows", "useNoise", "noiseMin", "noiseMax", "density"):
            v, _ = field(lines, k)
            d[k] = float(v) if v is not None else 0.0
        layers.append(d)
    return {"name": os.path.basename(path)[:-6], "layers": layers}


def read_stage(path, gm):
    t = open(path, encoding="utf-8").read()
    def ref(k):
        m = re.search(rf"^  {k}: \{{fileID: \d+(?:, guid: ([0-9a-f]+))?", t, re.M)
        return gm.get(m.group(1)) if m and m.group(1) else None
    name = unesc(re.search(r"^  stageName: (.*)$", t, re.M).group(1))
    pieces = []
    for lines in parse_list(t, "setPieces"):
        g = GUID.search(lines[0])
        pos, _ = field(lines, "position")
        pm = re.search(r"x: ([-\d.]+), y: ([-\d.]+)", pos or "")
        pieces.append({"sprite": gm.get(g.group(1)) if g else None, "x": float(pm.group(1)) if pm else 0, "y": float(pm.group(2)) if pm else 0})
    return {"name": name, "layers": ref("groundLayerSet"), "objects": ref("groundObjectSet"),
            "ground_sprite": ref("groundBackgroundSprite"), "side": ref("sideDecorationSprite"), "pieces": pieces}


def short(p):
    return os.path.splitext(os.path.basename(p))[0] if p else "—"


def stages_of(ch, gm):
    files = sorted(glob.glob(os.path.join(ROOT, "Assets/Resources/StageData", f"C{ch}_Stage*_Data.asset")))
    if ch == 0 and not files:
        files = sorted(glob.glob(os.path.join(ROOT, "Assets/Resources/StageData", "C0*_Data.asset")))
    return [(os.path.basename(f), read_stage(f, gm)) for f in files]


def write_doc(gm, chapters):
    out = ["# ステージの背景・生成物・生成割合の一覧（今のゲーム）", "",
           "`python3 Tools/list_stage_scenery.py` で作り直す。手で直さない。値の正本は各章の Setup メニュー（`ChapterNSetupMenu.cs` の `Objects`・`Tune`、1 章は `Chapter1StagesMenu.cs`）。",
           "おおよその見た目は `ArtSource/work/scenery/ch<章>.png`（地面を並べ、地上物を同じ決まりで散らした目安。森の濃さのノイズは省いている）。", "",
           "- **置く確率**：画面をマス（cell）に分け、1 マスに地上物を置く確率（density）。",
           "- **割合**：置く時にどの種類になるか（重み ÷ 重みの合計）。**画面の目安**＝置く確率 × 割合（1 マスあたり）。",
           "- **中央から**：画面の中央からこの距離（ユニット）より内には置かない（敵とプレイヤーを隠さない）。", ""]
    for ch in chapters:
        st = stages_of(ch, gm)
        if not st:
            continue
        out += [f"## {ch} 章", ""]
        seen = set()
        out += ["| 面 | ステージ | 地面の層 | 地上物の組 | 置く確率 | 置き物 |", "|---|---|---|---|---|---|"]
        for f, s in st:
            n = re.search(r"Stage(\d+)", f)
            # ★ 2026-12-25 1 枚に描いた背景（StageScenery）がある面は、タイル・地上物・置き物の代わりにそれを使う
            strip = "Assets/Resources/Scenery/" + f.replace("_Data.asset", "")
            if os.path.exists(os.path.join(ROOT, strip, "layout.txt")):
                out.append(f"| {int(n.group(1)) if n else '?'} | {s['name']} | **1 枚に描いた背景**（`{strip}/strip.png`） | 絵の中 | — | 絵の中 |")
                continue
            obj = read_objects(s["objects"], gm) if s["objects"] else None
            lay = read_layers(s["layers"], gm) if s["layers"] else None
            pieces = "・".join(short(p["sprite"]) for p in s["pieces"]) or "—"
            ground = lay["name"] if lay else (short(s["ground_sprite"]) + "（1 枚絵）" if s["ground_sprite"] else "（シーンの既定）")
            out.append(f"| {int(n.group(1)) if n else '?'} | {s['name']} | {ground} | {obj['name'] if obj else '（シーンの既定）'} | {obj['density']:.0%} | {pieces} |" if obj else
                       f"| {int(n.group(1)) if n else '?'} | {s['name']} | {ground} | （シーンの既定） | — | {pieces} |")
        out.append("")
        for f, s in st:
            for key, kind in (("layers", "地面"), ("objects", "地上物")):
                p = s[key]
                if not p or p in seen:
                    continue
                seen.add(p)
                used = "・".join(x["name"] for _, x in st if x[key] == p)
                if kind == "地面":
                    lay = read_layers(p, gm)
                    out += [f"### 地面：{lay['name']}（{used}）", "", "| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |", "|---|---|---|---|---|"]
                    for L in lay["layers"]:
                        pat = f"{int(L['patternColumns'])}×{int(L['patternRows'])} の模様" if L["patternColumns"] * L["patternRows"] > 1 else "ばらばら"
                        noise = f"{L['noiseMin']:.2f}〜{L['noiseMax']:.2f}" if L["useNoise"] else "全面"
                        out.append(f"| {L['name']} | {len(L['sprites'])} | {pat} | {noise} | {L['density']:.0%} |")
                    out.append("")
                else:
                    o = read_objects(p, gm)
                    tw = sum(e["weight"] for e in o["entries"]) or 1
                    out += [f"### 地上物：{o['name']}（{used}）　置く確率 {o['density']:.0%}・マス {o['cell']} ユニット", "",
                            "| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |", "|---|---|---|---|---|---|---|"]
                    for e in sorted(o["entries"], key=lambda e: -e["weight"]):
                        r = e["weight"] / tw
                        out.append(f"| {e['name']} | {len(e['sprites'])} | {e['weight']:g} | {r:.0%} | {o['density'] * r:.1%} | {e['minDistanceFromCenter']:g} | {e['noiseMin']:.2f}〜{e['noiseMax']:.2f} |")
                    out.append("")
    path = os.path.join(ROOT, "docs", "STAGE_SCENERY_NOW.md")
    open(path, "w", encoding="utf-8").write("\n".join(out) + "\n")
    print("書き出した：", os.path.relpath(path, ROOT))


def load(p, cache={}):
    if p not in cache:
        try:
            cache[p] = Image.open(p).convert("RGBA")
        except Exception:
            cache[p] = None
    return cache[p]


def render_stage(s, gm, w_units=9, h_units=13):
    W, H = w_units * PPU, h_units * PPU
    img = Image.new("RGBA", (W, H), (40, 40, 40, 255))
    rnd = random.Random(1)
    lay = read_layers(s["layers"], gm) if s["layers"] else None
    if lay:
        for L in lay["layers"]:
            sp = [load(p) for p in L["sprites"]]
            sp = [x for x in sp if x is not None]
            if not sp:
                continue
            tw, th = sp[0].size
            cols, rows = int(L["patternColumns"]), int(L["patternRows"])
            for ty in range(0, H, th):
                for tx in range(0, W, tw):
                    if cols * rows > 1:
                        t = sp[((ty // th) % rows) * cols + (tx // tw) % cols] if len(sp) >= cols * rows else sp[0]
                    else:
                        if rnd.random() > (L["density"] if L["useNoise"] else 1.0) * (0.5 if L["useNoise"] else 1.0):
                            continue
                        t = rnd.choice(sp)
                    img.alpha_composite(t, (tx, ty))
    elif s["ground_sprite"] and load(s["ground_sprite"]):
        g = load(s["ground_sprite"]).resize((W, H))
        img.alpha_composite(g)
    o = read_objects(s["objects"], gm) if s["objects"] else None
    placed = []
    if o:
        cell = o["cell"] * PPU
        rnd = random.Random(o["seed"])
        tw = sum(e["weight"] for e in o["entries"])
        cy = 0
        while cy < H:
            cx = 0
            while cx < W:
                if rnd.random() < o["density"] and tw > 0:
                    r = rnd.random() * tw
                    for e in o["entries"]:
                        r -= e["weight"]
                        if r <= 0:
                            break
                    x = cx + cell / 2 + (rnd.random() - 0.5) * cell * 0.8
                    y = cy + cell / 2 + (rnd.random() - 0.5) * cell * 0.8
                    d = ((x - W / 2) ** 2 + (y - H / 2) ** 2) ** 0.5 / PPU
                    if d >= e["minDistanceFromCenter"] and e["sprites"]:
                        sp = load(rnd.choice(e["sprites"]))
                        if sp is not None:
                            if rnd.random() < 0.5:
                                sp = sp.transpose(Image.FLIP_LEFT_RIGHT)
                            placed.append((y, sp, x))
                cx += cell
            cy += cell
    for p in s["pieces"]:
        sp = load(p["sprite"]) if p["sprite"] else None
        if sp is not None:
            placed.append((H / 2 - p["y"] * PPU, sp, W / 2 + p["x"] * PPU))
    for y, sp, x in sorted(placed, key=lambda t: t[0]):
        img.alpha_composite(sp, (int(x - sp.width / 2), int(y - sp.height)))
    return img


def write_sheets(gm, chapters):
    os.makedirs(os.path.join(ROOT, "ArtSource/work/scenery"), exist_ok=True)
    try:
        font = ImageFont.truetype("/System/Library/Fonts/ヒラギノ角ゴシック W6.ttc", 18)
    except Exception:
        font = ImageFont.load_default()
    for ch in chapters:
        st = stages_of(ch, gm)
        if not st:
            continue
        tiles = [(s["name"], render_stage(s, gm)) for _, s in st]
        cols = 4
        tw, th = tiles[0][1].size
        rows = (len(tiles) + cols - 1) // cols
        sheet = Image.new("RGBA", (cols * (tw + 8), rows * (th + 30)), (20, 20, 20, 255))
        dr = ImageDraw.Draw(sheet)
        for i, (name, t) in enumerate(tiles):
            x, y = (i % cols) * (tw + 8), (i // cols) * (th + 30)
            dr.text((x + 4, y + 4), f"{i + 1} {name}", fill=(240, 230, 200), font=font)
            sheet.alpha_composite(t, (x, y + 28))
        path = os.path.join(ROOT, f"ArtSource/work/scenery/ch{ch}.png")
        sheet.convert("RGB").save(path)
        print("書き出した：", os.path.relpath(path, ROOT))


if __name__ == "__main__":
    gm = guid_map()
    all_ch = list(range(0, 13))
    write_doc(gm, all_ch)
    write_sheets(gm, [int(a) for a in sys.argv[1:]] or all_ch)
