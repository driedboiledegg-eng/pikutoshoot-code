"""脅威D（名もなき民）の見た目を、ボス以外の敵の部品を組み合わせて作る。

・頭と胴を、ちがう敵どうしで組み合わせる（元と同じ頭と胴の組み合わせは出さない＝脅威Cと見分けがつくように）
・腕（上腕・手）・腰の小物・武器は付けない（脅威Dは武器もスキルも持たない。頭と服だけの殻が漂う。胴の絵には短い袖がある）
・ひと回り小さく（雑魚の高さ × scale）
出力：Assets/assets/enemies/nameless_parts/v00〜/（組み上げた姿・parts/・layout.json）と variants.json（一覧）。
Unity の「Tools/敵/部品の見た目をすべて取り込む」が、名もなき民に入れる（出てくるたびに1つ選ぶ）。

使い方：
    python3 Tools/build_nameless.py
"""
import json
import shutil
import sys
import tempfile
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import build_enemy_parts as bep  # noqa: E402

SOURCES = ["militia", "farmer_parts", "woodcutter_parts", "fortune_teller_parts", "hunter_parts", "fisher"]
SCALE = 0.85
OUT = bep.ROOT / "Assets/assets/enemies/nameless_parts"


def main():
    pool = {}
    for src in SOURCES:
        recipe = json.loads((bep.ROOT / "Tools/enemy_parts" / f"{src}.json").read_text(encoding="utf-8"))
        with tempfile.TemporaryDirectory() as tmp:
            parts, small = bep.load_parts(recipe, height=round(recipe["height"] * SCALE), tmp=Path(tmp))
        keep = [p for p in parts if not p.get("skip") and not p.get("weapon") and p["role"] in ("head", "body")]
        for p in keep:
            p.pop("cx", None); p.pop("top", None); p.pop("_keep", None)
        pool[src] = (recipe, keep, small)

    # 組み合わせ：頭ごとに、ちがう敵の胴を2つずつ（決まった順で、毎回同じ結果になる）
    combos = []
    n = len(SOURCES)
    for i, head_src in enumerate(SOURCES):
        for step in (1, 3):
            body_src = SOURCES[(i + step) % n]
            combos.append((head_src, body_src))

    # ★ フォルダごと消すと Unity の .meta（画像のID）も消えて、名もなき民の Prefab から外れてしまう。
    #   画像は同じ名前で上書きし、使わなくなった組（数を減らした時）のフォルダだけ消す
    if OUT.exists():
        for old in OUT.glob("v*"):
            if old.is_dir() and int(old.name[1:]) >= len(combos):
                shutil.rmtree(old)
                meta = old.with_name(old.name + ".meta")
                if meta.exists(): meta.unlink()
    variants = []
    for v, (head_src, body_src) in enumerate(combos):
        h_recipe, h_parts, h_small = pool[head_src]
        b_recipe, b_parts, b_small = pool[body_src]
        parts, small = [], {}
        for p in h_parts:
            if p["role"] == "head":
                q = dict(p); q["name"] = "head"; parts.append(q); small["head"] = h_small[p["name"]]
        for p in b_parts:
            if p["role"] != "head":
                q = dict(p); parts.append(q); small[q["name"]] = b_small[p["name"]]
        name = f"nameless_v{v:02d}"
        recipe = dict(b_recipe)
        recipe["height"] = round(b_recipe["height"] * SCALE)
        recipe.pop("layout_height", None)
        bep.compose(name, parts, small, OUT / f"v{v:02d}", recipe)
        variants.append({"folder": f"v{v:02d}", "name": name, "head": head_src, "body": body_src})

    (OUT / "variants.json").write_text(json.dumps({"variants": variants}, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"[build_nameless] {len(variants)}通り -> {OUT.relative_to(bep.ROOT)}")


if __name__ == "__main__":
    main()
