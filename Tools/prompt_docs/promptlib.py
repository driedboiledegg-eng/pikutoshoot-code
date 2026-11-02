# 5〜12章の生成プロンプトの文書を作る共通の部品（docs/CHAPTER4_PROMPTS.md と同じ形）
SHEET_HEAD = "Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands."
TOP = "Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.\nBottom row, left to right, each part separated by wide gaps, parts must not touch:"
SHELL = {
 "human": "The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.",
 "elf": "The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood.",
 "dwarf": "The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).",
 "halfdemon": "The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Two short curved demon horns grow from the head.",
 "spirit": "The character is an artificial spirit: a humanoid made of glowing light and smooth porcelain-like plates, with a smooth blank faceless mask instead of a face (no eyes, no mouth), a soft glow at the joints.",
 "skeleton_human": "The character is a skeleton of an ancient warrior wrapped in a soft pale cyan ghostly glow: bare bones with dark empty eye sockets, wearing old rusted armor and torn cloth from a war long ago.",
 "skeleton_elf": "The character is a slender skeleton of an ancient elf warrior wrapped in a soft pale cyan ghostly glow: long thin bones, dark empty eye sockets, long pointed bone ears, old leaf-shaped ornaments and torn cloth from a war long ago.",
 "skeleton_dwarf": "The character is a short, stout, thick-boned skeleton of an ancient dwarf warrior wrapped in a soft pale cyan ghostly glow: dark empty eye sockets, remnants of a braided beard tied with rusted rings, old heavy armor from a war long ago.",
}
ANIMAL_HEAD = ("Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, realistic wild animal (not cute, no big shiny eyes), slightly fierce, muted natural colors.\n"
 "Viewed from high above at a steep angle: the animal walks straight toward the viewer, its face looking up at the viewer, the back and body seen from above as a rounded shape, legs sticking out at the sides of the body.")
GIANT_HEAD = ("Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, a huge majestic creature (not cute, no big shiny eyes), detailed, muted natural colors.\n"
 "Viewed from high above at a steep angle: the creature moves straight toward the viewer, its face looking up at the viewer, the back seen from above, limbs sticking out at the sides. It is drawn much larger than a normal enemy.")
L1_HEAD = "Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above."
DECAL_HEAD = "Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text."
OBJ_HEAD = "Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text."
PORTRAIT_HEAD = "Pixel art character portrait, upper body, three-quarter view, on a flat magenta (#FF00FF) background, 16-bit era, detailed, crisp outlines, no text."
MAP_HEAD = "Top-down fantasy continent map in detailed 16-bit pixel art, square image, framed by an old torn parchment border with ornate dark corners, no text, no letters, no labels."
STAGE_HEAD = "Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters."


class Doc:
    def __init__(self, ch, title, plan):
        self.ch = ch
        self.out = [f"# {ch}章（{title}）の生成プロンプト（2026-11-01）\n",
                    f"計画は `{plan}`。**どのプロンプトも、コードの枠の中をそのまま貼れば使える全文**です。"
                    "`Tools/generate_art.py` でまとめて生成できます（README の「生成の自動化」）。\n",
                    "- 敵の部品は、取り込みの仕組みが「1枚に1人」なので、1人ずつ別の画像です",
                    "- 前の章の物を使い回す敵（武器・スキルだけ使い回す物も含む）でも、見た目が新しい敵は絵を作ります\n\n---\n"]
        self.n = 0

    def w(self, s=""):
        self.out.append(s)

    def sec(self, title):
        self.n += 1
        self.w(f"## {self.n}. {title}")

    def block(self, title, path, text):
        self.w(f"### {title}\n→ `{path}`\n```\n{text.strip()}\n```\n")

    def weapons(self, items, theme):
        rows = "one row" if len(items) <= 7 else "two rows"
        if len(items) == 1:
            head = "Pixel art weapon sprite on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, a single weapon drawn upright (blade or tip pointing up), centered, no text, no hands."
        else:
            head = (f"Pixel art weapon sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, {len(items)} weapons in {rows}, "
                    "each weapon drawn upright (blade, head or tip pointing up), wide gaps between weapons so they never touch, no text, no hands.")
        body = "\n".join(f"{i}. {t}" for i, t in enumerate(items, 1)) if len(items) > 1 else items[0]
        self.sec(f"武器（{len(items)}個・1枚）")
        self.block("武器", f"ArtSource/raw/ch{self.ch}/weapons/sheet_a.png", f"{head}\n{theme}\n{body}")

    def skills(self, items):
        rows = "one row" if len(items) <= 5 else "two rows"
        if len(items) == 1:
            head = "Pixel art skill icon on a flat magenta (#FF00FF) background, 16-bit era, crisp outlines, a dynamic emblem-like icon without a frame, about 70x70 pixels, centered, no text."
            body = items[0]
        else:
            head = (f"Pixel art skill icon sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp outlines, dynamic emblem-like icons without frames, {len(items)} icons in {rows}, "
                    "each about 70x70 pixels, wide gaps between icons so they never touch, no text.")
            body = "\n".join(f"{i}. {t}" for i, t in enumerate(items, 1))
        self.sec(f"スキルのアイコン（{len(items)}個・1枚）")
        self.block("スキルのアイコン", f"ArtSource/raw/ch{self.ch}/skills/sheet_a.png", f"{head}\n{body}")

    def people(self, title, list_, note="上の段に組み上げた見本、下の段に部品7つ（頭・胴・上腕2・手2・腰の小物）。武器は描かない。"):
        self.sec(f"{title}（{len(list_)}人・1人1枚）")
        self.w(note + "\n")
        for code, jp, race, key, dress, parts in list_:
            head, torso, arm, hand, item = parts
            txt = "\n".join([SHEET_HEAD, SHELL[race], dress, TOP,
                             f"1. head: {head}", f"2. torso: {torso}", f"3. upper arm (pointing down): {arm}",
                             "4. upper arm (mirror of 3)", f"5. hand: {hand}", "6. hand (mirror of 5)", f"7. {item}"])
            self.block(f"{code} {jp}", f"ArtSource/raw/enemy_parts/{key}_sheet.png", txt)

    def animals(self, title, list_, giant=False):
        self.sec(f"{title}（{len(list_)}体・1体1枚）")
        for code, jp, key, desc, parts in list_:
            txt = "\n".join([GIANT_HEAD if giant else ANIMAL_HEAD,
                             f"Top row (centered): the fully assembled creature: {desc}.",
                             "Bottom row, left to right, each part separated by wide gaps, parts must not touch:"]
                            + [f"{i}. {p}" for i, p in enumerate(parts, 1)])
            self.block(f"{code} {jp}", f"ArtSource/raw/enemy_parts/{key}_sheet.png", txt)

    def grounds(self, list_):
        self.sec(f"地面（{len(list_)}種類 × 下地1枚＋飾り1枚）")
        self.w("下地（L1）は不透明のシームレス（マゼンタは使わない）。飾り（L2〜L4）はマゼンタ背景のシート。\n")
        for jp, key, l1, decal in list_:
            self.block(f"{jp}・下地（L1）", f"ArtSource/raw/ground/ch{self.ch}_{key}_l1.png", f"{L1_HEAD}\n{l1}")
            self.block(f"{jp}・飾り（L2〜L4）", f"ArtSource/raw/ground/ch{self.ch}_{key}_sheet.png", f"{DECAL_HEAD}\n{decal}")

    def objects(self, list_):
        self.sec(f"地上物（{len(list_)}枚）")
        for jp, key, desc in list_:
            self.block(f"{jp}の地上物", f"ArtSource/raw/objects/ch{self.ch}_{key}_objects.png", f"{OBJ_HEAD}\nObjects for {desc}")

    def special(self, text):
        self.sec("壊す置物・技の見た目・アクセサリ（1枚にまとめた）")
        self.block("置物とアクセサリ", f"ArtSource/raw/ch{self.ch}/special_objects.png",
                   "Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, rows of objects, wide gaps between objects so they never touch, no text.\n" + text)

    def portraits(self, list_):
        self.sec(f"立ち絵（{len(list_)}枚。タップ詳細・図鑑で黒塗りで出す）")
        for jp, key, desc in list_:
            self.block(jp, f"ArtSource/raw/story/{key}_portrait.png", f"{PORTRAIT_HEAD}\n{desc}")

    def map(self, desc):
        self.sec("地図（大陸の地図）")
        self.w("1〜4章の地図と同じ形の正方形。地図の上の印・道の点はコードで付ける。")
        self.block("地図", f"ArtSource/raw/ui/map_ch{self.ch}.png", f"{MAP_HEAD}\n{desc}")

    def stages(self, list_):
        self.sec(f"ステージの詳細の絵（{len(list_)}枚）")
        self.w(f"→ `ArtSource/raw/stages/ch{self.ch}_<名前>.png`\n4章と同じ、横長の小さな風景（ゲームでは約100x80ドット）。共通の書き出し：\n```\n{STAGE_HEAD}\n```\n上の書き出しの後に、それぞれ次の1行を付ける：")
        for i, (k, note, sc) in enumerate(list_, 1):
            self.w(f"{i}. `ch{self.ch}_{k}`{note}：Scene: {sc}")
        self.w("")

    def save(self, path):
        open(path, "w", encoding="utf-8").write("\n".join(self.out) + "\n")
        return len(self.out)
