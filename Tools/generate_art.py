#!/usr/bin/env python3
# ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
# 素材の生成を自動にする（2026-11-01）
#   プロンプトの文書（docs/CHAPTER4_PROMPTS.md など）を読み、
#   「→ `ArtSource/raw/...png`」の置き場所と、すぐ下のコードの枠のプロンプトを組にして、
#   OpenAI の画像API で生成して保存する。もう置いてある絵は飛ばす。
#
#   使い方（プロジェクトのルートで。Windows は python3 の代わりに py -3）：
#     python3 Tools/generate_art.py docs/CHAPTER4_PROMPTS.md --list          # 何が作られるかを見るだけ
#     python3 Tools/generate_art.py docs/CHAPTER4_PROMPTS.md --only weapons  # 置き場所に weapons を含む物だけ
#     python3 Tools/generate_art.py docs/CHAPTER4_PROMPTS.md                 # まだ無い絵を全部
#   2026-11-04：UI部品の一覧（docs/ui_prompts_build.txt。1行＝「名前 | 大きさ | プロンプト」）も読める。
#     python3 Tools/generate_art.py docs/ui_prompts_build.txt --list
#     → ArtSource/raw/ui_build/<名前>.png に出る。頭のコメントの共通の前置きを各行に付ける
#   ★ 2026-12-08 作風をそろえる（docs/ART_STYLE.md）：
#     ・プロンプトに <作風> と書くと、docs/ART_STYLE.md の「共通の書き出し」に置き換える
#     ・文書の節に「見本：パス, パス」の行を書くと、その節の絵は見本の絵を一緒に渡して作る（画像の編集の API）。--ref でも足せる
#     ・本番は --quality high
#   API キーは環境変数 OPENAI_API_KEY に入れておく（このファイルには書かない）
#   追加のライブラリは要らない（Python 3 の標準だけ）
# ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
import argparse
import base64
import json
import os
import re
import sys
import time
import urllib.error
import urllib.request

API_URL = "https://api.openai.com/v1/images/generations"
EDIT_URL = "https://api.openai.com/v1/images/edits"   # ★ 2026-12-08 見本の絵を渡す時
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

ARROW = re.compile(r"→\s*`([^`]+\.png)`")
LIST_ITEM = re.compile(r"^\s*\d+\.\s*`([^`]+)`[^：:]*[：:]\s*(.+)$")


REF_LINE = re.compile(r"^\s*見本[：:]\s*(.+)$")


def style_header():
    """docs/ART_STYLE.md の「共通の書き出し」（<作風> と置き換える）"""
    path = os.path.join(ROOT, "docs", "ART_STYLE.md")
    if not os.path.exists(path):
        return ""
    text = open(path, encoding="utf-8").read()
    m = re.search(r"## 共通の書き出し\s*\n```\n(.*?)\n```", text, re.S)
    return m.group(1).strip() if m else ""


def with_style(text):
    return text.replace("<作風>", style_header()) if "<作風>" in text else text


def parse(doc_path):
    """文書から (置き場所, プロンプト, 見本の絵) の組を順に取り出す"""
    jobs = []
    lines = open(doc_path, encoding="utf-8").read().splitlines()
    target = None        # 直前の → の置き場所
    prefix = None        # <名前> の入った置き場所の、共通の書き出し
    refs = []            # ★ 2026-12-08 この節の見本の絵
    i = 0
    while i < len(lines):
        line = lines[i]
        if line.startswith("## "):
            prefix = None
            refs = []
        rm = REF_LINE.match(line)
        if rm:
            refs = [r.strip().strip("`") for r in re.split(r"[,、]", rm.group(1)) if r.strip()]
        m = ARROW.search(line)
        if m:
            target = m.group(1)
            prefix = None
        if line.strip().startswith("```"):
            # コードの枠を読む
            block = []
            i += 1
            while i < len(lines) and not lines[i].strip().startswith("```"):
                block.append(lines[i])
                i += 1
            text = with_style("\n".join(block).strip())
            if target and text:
                if "<名前>" in target:
                    prefix = (target, text)      # 下の箇条書きと組み合わせる
                else:
                    jobs.append((target, text, list(refs)))
                    target = None
            i += 1
            continue
        if prefix:
            m = LIST_ITEM.match(line)
            if m:
                name, scene = m.group(1), m.group(2).strip()
                tpl = prefix[0]
                head = tpl[:tpl.index("<名前>")]
                lead = head[head.rfind("/") + 1:]          # 例：ch4_
                if lead and name.startswith(lead):          # 名前に ch4_ が付いていれば二重にしない
                    tpl = tpl.replace(lead + "<名前>", "<名前>")
                jobs.append((tpl.replace("<名前>", name), prefix[1] + "\n" + scene, list(refs)))
        i += 1
    return jobs


SIZE_HINT = {}   # txt の一覧で指定した大きさ（置き場所 → "幅x高さ"）。API の形に丸める


def parse_txt(doc_path):
    """UI部品の一覧（名前 | 大きさ | プロンプト）から (置き場所, プロンプト) を取り出す。
    頭のコメントのうち、日本語を含まない長い行を共通の前置きとして各行に付ける"""
    jobs = []
    prefix = ""
    for line in open(doc_path, encoding="utf-8").read().splitlines():
        t = line.strip()
        if not t:
            continue
        if t.startswith("#"):
            body = t.lstrip("#").strip()
            if len(body) > 80 and not re.search(r"[぀-ヿ一-鿿]", body):
                prefix = body
            continue
        parts = [x.strip() for x in t.split("|")]
        if len(parts) < 3:
            continue
        name, size, prompt = parts[0], parts[1], " | ".join(parts[2:])
        target = f"ArtSource/raw/ui_build/{name}.png"
        SIZE_HINT[target] = size
        jobs.append((target, (prefix + "\n" if prefix else "") + prompt))
    return jobs


def size_for(path):
    """置き場所から絵の形を決める（横長・縦長・正方形）"""
    hint = SIZE_HINT.get(path)
    if hint:
        m = re.match(r"(\d+)\s*[x×]\s*(\d+)", hint)
        if m:
            w, h = int(m.group(1)), int(m.group(2))
            if w > h * 1.2:
                return "1536x1024"
            if h > w * 1.2:
                return "1024x1536"
            return "1024x1024"
    p = path.lower()
    if "skill_icons_" in p:   # ★ 2026-12-26 スキルの絵（4×3 を 1 枚で）
        return "1536x1024"
    if "raw/bossart/" in p:   # ★ 2026-12-27 ボスの本当の姿（縦長）
        return "1024x1536"
    if "raw/forest/scene_" in p:   # ★ 2026-12-26 地面ごと 1 枚の背景（縦長）
        return "1024x1536"
    if "raw/forest/" in p:   # ★ 2026-12-26 1 章の森（下絵と同じ形）
        return "1536x1024" if "trees" in p or "giant" in p else "1024x1536" if "den" in p else "1024x1024"
    if "seal_v2_" in p:   # ★ 2026-12-26 0 章 1 面の置き物（下絵と同じ形）
        return "1536x1024" if "pillars" in p else "1024x1024"
    if "river_v2_" in p:   # ★ 2026-12-25 背景の置き物（下絵と同じ形）
        return "1024x1536" if "watch_post" in p else "1536x1024" if "boat" in p else "1024x1024"
    if "/figures/" in p and "base" not in p:   # ★ 2026-12-25 姿勢を 3×2 に並べたシート
        return "1536x1024"
    if "/stages/" in p or "/weapons/" in p or "/skills/" in p or "special_objects" in p or "/objects/" in p:
        return "1536x1024"
    if "portrait" in p:
        return "1024x1536"
    return "1024x1024"


def generate_with_refs(prompt, size, model, quality, key, refs):
    """★ 2026-12-08 見本の絵を一緒に渡して作る（画像の編集の API。multipart）"""
    prompt = ("Use the attached images ONLY as a style reference: match their pixel density, outline thickness, palette, lighting and level of hand-drawn detail exactly, "
              "but do not copy their objects or layout. ") + prompt
    boundary = "----pikutoshoot" + str(int(time.time() * 1000))
    parts = []
    def field(name, value):
        parts.append(("--" + boundary + "\r\n" + f'Content-Disposition: form-data; name="{name}"\r\n\r\n').encode("utf-8") + str(value).encode("utf-8") + b"\r\n")
    for k, v in (("model", model), ("prompt", prompt), ("size", size), ("quality", quality), ("n", 1)):
        field(k, v)
    for r in refs:
        path = r if os.path.isabs(r) else os.path.join(ROOT, r)
        with open(path, "rb") as f:
            data = f.read()
        head = ("--" + boundary + "\r\n" + f'Content-Disposition: form-data; name="image[]"; filename="{os.path.basename(path)}"\r\nContent-Type: image/png\r\n\r\n').encode("utf-8")
        parts.append(head + data + b"\r\n")
    body = b"".join(parts) + ("--" + boundary + "--\r\n").encode("utf-8")
    req = urllib.request.Request(EDIT_URL, data=body, headers={
        "Authorization": "Bearer " + key,
        "Content-Type": "multipart/form-data; boundary=" + boundary,
    })
    with urllib.request.urlopen(req, timeout=300) as res:
        data = json.loads(res.read().decode("utf-8"))
    item = data["data"][0]
    if "b64_json" in item:
        return base64.b64decode(item["b64_json"])
    raise RuntimeError("絵が返ってこなかった：" + json.dumps(item)[:200])


def generate(prompt, size, model, quality, key):
    body = json.dumps({"model": model, "prompt": prompt, "size": size, "quality": quality, "n": 1}).encode("utf-8")
    req = urllib.request.Request(API_URL, data=body, headers={
        "Authorization": "Bearer " + key,
        "Content-Type": "application/json",
    })
    with urllib.request.urlopen(req, timeout=300) as res:
        data = json.loads(res.read().decode("utf-8"))
    item = data["data"][0]
    if "b64_json" in item:
        return base64.b64decode(item["b64_json"])
    raise RuntimeError("絵が返ってこなかった：" + json.dumps(item)[:200])


def main():
    ap = argparse.ArgumentParser(description="プロンプトの文書から素材を生成する")
    ap.add_argument("docs", nargs="+", help="プロンプトの文書（例：docs/CHAPTER4_PROMPTS.md。いくつでも並べられる。docs/CHAPTER*_PROMPTS.md も可）")
    ap.add_argument("--only", action="append", default=[], help="置き場所にこの文字を含む物だけ（何度でも指定できる）")
    ap.add_argument("--list", action="store_true", help="作る物を並べるだけ（生成しない）")
    ap.add_argument("--force", action="store_true", help="もう置いてある絵も作り直す（前の絵は .old.png に残す）")
    ap.add_argument("--limit", type=int, default=0, help="この枚数で止める（0＝止めない）")
    ap.add_argument("--model", default=os.environ.get("ART_MODEL", "gpt-image-2.5-flare"), help="モデル（既定 gpt-image-2.5-flare。細かさ重視なら gpt-image-2.5-sunburst。環境変数 ART_MODEL でも変えられる）")
    ap.add_argument("--ref", action="append", default=[], help="★ 見本の絵（何度でも。文書の「見本：」に足す）。docs/ART_STYLE.md の「章ごとの見本」から選ぶ")
    ap.add_argument("--quality", default="medium", choices=["low", "medium", "high", "xhigh", "max"], help="質（高いほどお金がかかる。xhigh・max は 2.5 のモデルだけ）")
    args = ap.parse_args()

    import glob
    paths = []
    for d in args.docs:
        d = d if os.path.isabs(d) else os.path.join(ROOT, d)
        hits = sorted(glob.glob(d), key=lambda x: [int(t) if t.isdigit() else t for t in re.split(r"(\d+)", x)])
        paths.extend(hits or [d])
    jobs = []
    for doc in paths:
        got = parse_txt(doc) if doc.lower().endswith(".txt") else parse(doc)
        jobs.extend([(j[0], j[1], (j[2] if len(j) > 2 else []) + args.ref) for j in got])
    if args.only:
        jobs = [j for j in jobs if any(o in j[0] for o in args.only)]

    todo = []
    for path, prompt, refs in jobs:
        full = os.path.join(ROOT, path)
        exists = os.path.exists(full)
        if exists and not args.force:
            continue
        missing = [r for r in refs if not os.path.exists(r if os.path.isabs(r) else os.path.join(ROOT, r))]
        if missing:
            print(f"  ！見本の絵が無い：{', '.join(missing)}（見本なしで作る）")
            refs = [r for r in refs if r not in missing]
        todo.append((path, prompt, full, refs))
    if args.limit > 0:
        todo = todo[:args.limit]

    print(f"文書：{', '.join(os.path.relpath(p, ROOT) for p in paths)}　見つけた絵：{len(jobs)}枚　これから作る：{len(todo)}枚（モデル {args.model}・質 {args.quality}）")
    for path, prompt, _, refs in todo:
        print(f"  {path}  [{size_for(path)}]  {prompt.splitlines()[0][:60]}…" + (f"  見本 {len(refs)}枚" if refs else ""))
    if args.list or not todo:
        return

    key = os.environ.get("OPENAI_API_KEY")
    if not key:
        sys.exit("環境変数 OPENAI_API_KEY がありません。キーを入れてからもう一度実行してください。")

    log_dir = os.path.join(ROOT, "ArtSource", "work", "prompts")
    os.makedirs(log_dir, exist_ok=True)
    done = failed = 0
    for n, (path, prompt, full, refs) in enumerate(todo, 1):
        print(f"[{n}/{len(todo)}] {path} …", flush=True)
        for attempt in range(3):
            try:
                png = generate_with_refs(prompt, size_for(path), args.model, args.quality, key, refs) if refs else generate(prompt, size_for(path), args.model, args.quality, key)
                os.makedirs(os.path.dirname(full), exist_ok=True)
                if os.path.exists(full):
                    os.replace(full, full[:-4] + ".old.png")
                with open(full, "wb") as f:
                    f.write(png)
                with open(os.path.join(log_dir, os.path.basename(full)[:-4] + ".txt"), "w", encoding="utf-8") as f:
                    f.write(prompt + "\n")
                done += 1
                print("    保存しました")
                break
            except urllib.error.HTTPError as e:
                msg = e.read().decode("utf-8", "replace")[:300]
                print(f"    失敗（{e.code}）：{msg}")
                if e.code in (400, 401, 403):    # プロンプト・キーの問題は、やり直しても同じ
                    failed += 1
                    break
                time.sleep(10 * (attempt + 1))
            except Exception as e:  # 通信の途切れなど
                print(f"    失敗：{e}")
                time.sleep(10 * (attempt + 1))
        else:
            failed += 1
    if any(t[0].startswith("ArtSource/raw/ui_build/") for t in todo):
        print(f"おわり：作った {done}枚・失敗 {failed}枚。次は Tools/key_magenta.py ArtSource/raw/ui_build でマゼンタを抜く")
    else:
        print(f"おわり：作った {done}枚・失敗 {failed}枚。次は Tools/build_assets.py などで切り出す")


if __name__ == "__main__":
    main()
