#!/usr/bin/env python3
# ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
# 生成プロンプトを、別の端末から開けるページにまとめる（2026-12-08）
#   開発者は絵を 1 枚ずつ手で生成して確かめるので、プロンプト（<作風> を置き換えた全文）・置き場所・見本の絵を
#   1 枚のページに並べ、コピーのボタンを付ける。Claude が Artifact として公開する（URL はメモリ）。
#   使い方：python3 Tools/build_prompt_page.py（引数なしで 2章・1章の直しと武器の動きの文書）
#   出力：ArtSource/work/prompt_library.html
# ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
import base64, html, importlib.util, io, json, os, sys
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
spec = importlib.util.spec_from_file_location("ga", os.path.join(ROOT, "Tools", "generate_art.py"))
ga = importlib.util.module_from_spec(spec); spec.loader.exec_module(ga)

TITLES = {
    'SKILL_ICON_PROMPTS.md':
        '1 章のスキルの絵',
    'BOSS_ART_PROMPTS.md':
        '★ ボスの本当の姿（いま作る物は無し（1 章の 4 人はそろった）。黒塗りはゲームが付ける）',
    'SCENERY_ART_PROMPTS.md':
        '★ いま作る物：1 章の地図 1 枚（すぐ下）。ほかは作り終わった背景の置き物（1 章 1 面 舟と網・2・3 面 倒れた大木・水場の岩・12 面 洞窟・骨の山・ねぐら'
        'の物・1 章 11 面 倒木・折れ木・森の奥の物・1 章 10 面 大きな根・獣の骨・森の中の物・1 章 9 面 荷車・'
        '裏の門・道ばたの物・1 章 8 面 村長の家・庭の物・1 章 7 面 家・礼拝堂・庭の物・1 章 6 面 市の屋台・井戸'
        '・小物・1 章 4 面 村の大門・1 章 2・3 面の森・2 章 4 面・0 章 1 面 封印跡）',
    'FIGURE_ART_PROMPTS.md':
        '1 章 12 面 獣使いの仕上げ・村長とルチア・敵の衣装の元絵（まず弓長：基準 → 弓を引く → 歩'
        'く）',
    'CHAPTER1_ART_FIX.md':
        '1章の絵の直し',
    'WEAPON_MOTION_PROMPTS.md':
        '武器の動きで足す絵',
    'CHAPTER2_ART_FIX.md':
        '2章の絵の直し',
    'CHAPTER3_ART_FIX.md':
        '3章の絵の直し',
}


IMAGES = {}


def pose_images(refs):
    """★ 2026-12-25 姿勢の見本（コードで描いた絵）は、別の端末でも保存できるように、ページの中に絵ごと入れる"""
    out = []
    for r in refs:
        f = os.path.join(ROOT, r)
        if ("/pose/" in r or "/raw/bossart/" in r or "/raw/ch2/river_" in r) and os.path.exists(f):   # ★ 2026-12-25 背景の下絵（同じカメラの立体）と質感の見本も
            if r not in IMAGES:   # ★ 2026-12-26 同じ絵は 1 回だけ入れ、256 色の軽い PNG にする（ページは 16 MB まで）
                b = io.BytesIO(); Image.open(f).convert("RGB").quantize(256, dither=0).save(b, "PNG", optimize=True)
                IMAGES[r] = "data:image/png;base64," + base64.b64encode(b.getvalue()).decode()
            out.append(r)
    return out


def main():
    docs = sys.argv[1:] or ["docs/SCENERY_ART_PROMPTS.md", "docs/BOSS_ART_PROMPTS.md", "docs/SKILL_ICON_PROMPTS.md", "docs/FIGURE_ART_PROMPTS.md", "docs/CHAPTER3_ART_FIX.md", "docs/CHAPTER2_ART_FIX.md", "docs/CHAPTER1_ART_FIX.md", "docs/WEAPON_MOTION_PROMPTS.md"]
    groups = []
    for d in docs:
        jobs = ga.parse(os.path.join(ROOT, d))
        items = []
        for path, prompt, refs in jobs:
            name = os.path.basename(path)[:-4]
            done = os.path.exists(os.path.join(ROOT, path))
            # ★ 2026-12-20 今の絵を _old に残しただけ（同じ大きさ）なら、まだ描き直していない
            old = os.path.join(ROOT, path[:-4] + "_old.png")
            if done and os.path.exists(old) and os.path.getsize(old) == os.path.getsize(os.path.join(ROOT, path)):
                done = False
            # ★ 2026-12-26 もう絵が届いた物は、見本の画像を入れない（ページは 16 MB まで）
            items.append({"name": name, "path": path, "size": ga.size_for(path), "refs": refs, "pose": [] if done else pose_images(refs), "prompt": prompt, "done": done})
        items.sort(key=lambda it: it["done"])   # まだの物を上に
        groups.append({"doc": d, "title": TITLES.get(os.path.basename(d), os.path.basename(d)), "items": items})
    data = json.dumps(groups, ensure_ascii=False)
    page = TEMPLATE.replace("__DATA__", data.replace("</", "<\\/")).replace("__IMAGES__", json.dumps(IMAGES))
    out = os.path.join(ROOT, "ArtSource", "work", "prompt_library.html")
    os.makedirs(os.path.dirname(out), exist_ok=True)
    open(out, "w", encoding="utf-8").write(page)
    print("書き出した：", os.path.relpath(out, ROOT), sum(len(g["items"]) for g in groups), "枚")


TEMPLATE = r"""<!DOCTYPE html>
<html lang="ja"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>ピクトシュート 生成プロンプト</title>
<meta name="claude:search" content="ゲームの絵を生成するためのプロンプト集。文書ごとに並んだプロンプトをコピーし、置き場所と見本の絵を確かめられる。姿勢の見本の画像も保存できる。">
<style>body{margin:0}img{max-width:100%}*{box-sizing:border-box}</style>
<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=DotGothic16&family=M+PLUS+1+Code:wght@400;600&display=swap">
<style>
/* 作業台の帳面：暗い木の机に、写す紙が並ぶ。紙ごとにコピーのボタン */
:root{
  --bg:#efe7d8; --paper:#fbf6ec; --ink:#2b2118; --sub:#76664f; --line:#d8ccb6; --accent:#8a4b22; --good:#3e7a3a; --code:#f3ecdf;
  --display:"DotGothic16","Hiragino Sans",system-ui,sans-serif; --body:"Hiragino Sans","Noto Sans JP",system-ui,sans-serif; --mono:"M PLUS 1 Code",ui-monospace,Menlo,monospace;
}
@media (prefers-color-scheme: dark){:root:not([data-theme="light"]){--bg:#1b1612;--paper:#26201a;--ink:#efe6d6;--sub:#b3a38a;--line:#3b3229;--accent:#e0a36a;--good:#8fc48a;--code:#1f1a15;color-scheme:dark}}
:root[data-theme="dark"]{--bg:#1b1612;--paper:#26201a;--ink:#efe6d6;--sub:#b3a38a;--line:#3b3229;--accent:#e0a36a;--good:#8fc48a;--code:#1f1a15;color-scheme:dark}
body{background:var(--bg);color:var(--ink);font-family:var(--body);line-height:1.6}
.wrap{max-width:860px;margin:0 auto;padding-block:20px 48px;padding-left:max(16px,env(safe-area-inset-left,0px));padding-right:max(16px,env(safe-area-inset-right,0px));display:flex;flex-direction:column;gap:20px}
h1{font-family:var(--display);font-size:1.6rem;margin:0;text-wrap:balance}
.lead{color:var(--sub);margin:0;font-size:.92rem}
.bar{display:flex;flex-wrap:wrap;gap:8px;align-items:center}
.chip{border:1px solid var(--line);background:var(--paper);color:var(--ink);border-radius:999px;padding:4px 12px;font-size:.85rem;cursor:pointer}
.chip[aria-pressed="true"]{border-color:var(--accent);color:var(--accent);font-weight:600}
h2{font-family:var(--display);font-size:1.2rem;margin:8px 0 0}
.card{background:var(--paper);border:1px solid var(--line);border-radius:6px;padding:14px;display:flex;flex-direction:column;gap:10px;min-width:0}
.card.done{opacity:.55}
.head{display:flex;flex-wrap:wrap;gap:8px;align-items:baseline;justify-content:space-between}
.name{font-family:var(--mono);font-weight:600;font-size:1rem;word-break:break-all}
.meta{color:var(--sub);font-size:.8rem;font-family:var(--mono);word-break:break-all}
.pose{margin:10px 0}.pose img{display:block;width:100%;max-width:480px;height:auto;image-rendering:pixelated}.pose figcaption{font-size:.8rem;color:var(--sub)}
.refs{font-size:.8rem;color:var(--sub)} .refs code{font-family:var(--mono);background:var(--code);padding:1px 4px;border-radius:3px;word-break:break-all}
pre{margin:0;background:var(--code);border:1px solid var(--line);border-radius:4px;padding:10px;font-family:var(--mono);font-size:.78rem;white-space:pre-wrap;word-break:break-word;max-height:220px;overflow:auto}
.row{display:flex;gap:8px;flex-wrap:wrap}
button.copy{background:var(--accent);color:var(--paper);border:0;border-radius:4px;padding:8px 14px;font-weight:600;cursor:pointer;font-size:.9rem}
button.copy:focus-visible,.chip:focus-visible{outline:2px solid var(--ink);outline-offset:2px}
label.chk{display:flex;gap:6px;align-items:center;font-size:.85rem;color:var(--sub)}
.tag{font-size:.75rem;color:var(--good);border:1px solid var(--good);border-radius:3px;padding:0 6px}
</style>
<div class="wrap">
  <h1>生成プロンプト</h1>
  <p class="lead">1 枚ずつ生成して確かめる用。<b>コピー</b>で全文（作風の書き出しを含む）を写し、置き場所の名前で保存する。見本の絵がある物は、その絵も一緒に渡す。「済」は、この端末だけに覚える印。</p>
  <div class="bar" id="filters"></div>
  <div id="list"></div>
</div>
<script>
const DATA = __DATA__;
const IMAGES = __IMAGES__;
const KEY = "prompt-done";
let done = {}; try { done = JSON.parse(localStorage.getItem(KEY) || "{}"); } catch (e) {}
let filter = "all";
const save = () => { try { localStorage.setItem(KEY, JSON.stringify(done)); } catch (e) {} };
function esc(s){return s.replace(/[&<>"]/g,c=>({"&":"&amp;","<":"&lt;",">":"&gt;","\"":"&quot;"}[c]));}
function render(){
  const f = document.getElementById("filters");
  f.innerHTML = [["all","すべて"],["todo","まだ"],["done","済"]].map(([k,l])=>`<button class="chip" data-f="${k}" aria-pressed="${filter===k}">${l}</button>`).join("");
  const list = document.getElementById("list"); let h = "";
  for (const g of DATA){
    const items = g.items.filter(it=>{const d = done[it.name] || it.done; return filter==="all" || (filter==="done"?d:!d);});
    if (!items.length) continue;
    h += `<h2>${esc(g.title)}</h2><div style="display:flex;flex-direction:column;gap:12px;margin-top:8px">`;
    for (const it of items){
      const d = done[it.name] || it.done;
      h += `<div class="card ${d?"done":""}"><div class="head"><span class="name">${esc(it.name)}</span>${it.done?'<span class="tag">取り込み済み</span>':""}</div>
      <div class="meta">保存先：${esc(it.path)}　大きさ：${esc(it.size)}</div>
      ${it.refs.length?`<div class="refs">見本：${it.refs.map(r=>`<code>${esc(r)}</code>`).join(" ")}</div>`:""}
      ${(it.pose||[]).map((u,i)=>`<figure class="pose"><img src="${IMAGES[u]}" alt="見本の絵 ${i+1} 枚目"><figcaption>${i+1} 枚目：${esc(u.split("/").pop())}（この順に渡す。長押し・右クリックで保存して、一緒に渡す）</figcaption></figure>`).join("")}
      <pre id="p-${esc(it.name)}">${esc(it.prompt)}</pre>
      <div class="row"><button class="copy" data-n="${esc(it.name)}">コピー</button>
      <label class="chk"><input type="checkbox" id="c-${esc(it.name)}" data-c="${esc(it.name)}" ${done[it.name]?"checked":""}>済</label></div></div>`;
    }
    h += `</div>`;
  }
  list.innerHTML = h || '<p class="lead">この絞り込みの物はありません。</p>';
}
document.addEventListener("click", async e=>{
  const fb = e.target.closest("[data-f]"); if (fb){ filter = fb.dataset.f; render(); return; }
  const cb = e.target.closest("button.copy"); if (!cb) return;
  const it = DATA.flatMap(g=>g.items).find(x=>x.name===cb.dataset.n);
  try { await navigator.clipboard.writeText(it.prompt); cb.textContent = "コピーした"; }
  catch (err) { const pre = document.getElementById("p-"+it.name); const r = document.createRange(); r.selectNodeContents(pre); const s = getSelection(); s.removeAllRanges(); s.addRange(r); cb.textContent = "選んだ（長押しでコピー）"; }
  setTimeout(()=>cb.textContent="コピー",1600);
});
document.addEventListener("change", e=>{ const c = e.target.closest("[data-c]"); if (!c) return; done[c.dataset.c] = c.checked; save(); });
render();
</script>
"""

if __name__ == "__main__":
    main()
