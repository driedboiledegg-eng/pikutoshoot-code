# 自作の音を並べた試聴ページ（HTML・音はページの中に入れる）を作る（2026-11-09）
#   python3 Tools/audio/make_preview.py <出力先.html> [--extra <見出し> <wav のフォルダ>]（聞き比べ用の音を先頭に足す）[--no-bgm]（BGM の全体を入れない。ページの上限 16MB を超える時）
# スマホのブラウザでも聞けるように。make_se.py の各音の説明（関数の最初の行）を一緒に出す
import os, re, sys, base64, html, subprocess, tempfile

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
SE = os.path.join(ROOT, 'Assets', 'Resources', 'Audio', 'SE')
BGM = os.path.join(ROOT, 'Assets', 'Resources', 'Audio', 'BGM')


def docs_of(path):
    src = open(path, encoding='utf-8').read()
    out, group = [], ''
    for m in re.finditer(r"# ━+ ([^\n━]+?) *━+|@se\('(\w+)'[^\n]*\n[^\n]*\n\s+\"\"\"(.*?)\"\"\"", src, re.S):
        if m.group(1): group = m.group(1)
        else: out.append((group, m.group(2), m.group(3)))
    return out


def small(path):
    """長い音（BGM）は、スマホでも聞ける小さな形式（AAC）にして入れる（macOS の afconvert）"""
    if os.path.getsize(path) < 1_500_000 or not path.endswith('.wav'): return path, 'audio/wav' if path.endswith('.wav') else 'audio/mp4'
    out = os.path.join(tempfile.gettempdir(), 'preview_' + os.path.basename(path)[:-4] + '.m4a')
    subprocess.run(['afconvert', '-f', 'm4af', '-d', 'aac', '-b', '96000', path, out], check=True)
    return out, 'audio/mp4'


def row(name, desc, path):
    path, mime = small(path)
    b64 = base64.b64encode(open(path, 'rb').read()).decode()
    head, _, tail = desc.partition('：')
    return (f'<li class="row"><div class="txt"><code>{name}</code><span class="what">{html.escape(head)}</span>'
            f'<span class="how">{html.escape(tail)}</span></div>'
            f'<button class="play" data-src="data:{mime};base64,{b64}" aria-label="{name} を鳴らす">▶</button></li>')


def main():
    args = sys.argv[1:]
    out = args.pop(0)
    sections = {}
    no_bgm = '--no-bgm' in args
    if no_bgm: args.remove('--no-bgm')
    while '--extra' in args:
        i = args.index('--extra'); title, folder = args[i + 1], args[i + 2]; del args[i:i + 3]
        sections[title] = [row(os.path.splitext(f)[0], '', os.path.join(folder, f)) for f in sorted(os.listdir(folder)) if f.endswith(('.wav', '.m4a'))]
    for group, name, desc in docs_of(os.path.join(os.path.dirname(__file__), 'make_se.py')):
        p = os.path.join(SE, name + '.wav')
        if group != '書き出し' and os.path.exists(p):
            sections.setdefault(group, []).append(row(name, desc, p))
    bgm = [row(os.path.splitext(f)[0], '曲', os.path.join(BGM, f)) for f in sorted(os.listdir(BGM)) if f.endswith('.wav')] if os.path.isdir(BGM) and not no_bgm else []
    if bgm: sections['BGM'] = bgm
    total = sum(len(v) for v in sections.values())
    body = ''.join(f'<section><h2>{g}<small>{len(r)}</small></h2><ul>{"".join(r)}</ul></section>' for g, r in sections.items())
    page = TEMPLATE.replace('{{BODY}}', body).replace('{{TOTAL}}', str(total))
    open(out, 'w', encoding='utf-8').write(page)
    print(out, os.path.getsize(out) // 1024, 'KB', total, '個')


TEMPLATE = r'''<title>pikutoshoot 音の試聴</title>
<meta name="claude:viewport-fit-sides" content="cover">
<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=DotGothic16&display=swap">
<style>
/* 1列のリスト。名前と説明を左、大きな再生ボタンを右（スマホの親指で押しやすく） */
:root{--bg:#efece6;--card:#faf8f4;--fg:#26231f;--sub:#6d675d;--line:#d9d3c8;--accent:#9a5b22;
--dot:"DotGothic16",ui-monospace,"Hiragino Kaku Gothic ProN",monospace;--body:"Hiragino Sans","Noto Sans JP",system-ui,sans-serif}
@media (prefers-color-scheme:dark){:root:not([data-theme="light"]){--bg:#17161a;--card:#211f24;--fg:#ece7de;--sub:#a29a8c;--line:#35323a;--accent:#e0a35e;color-scheme:dark}}
:root[data-theme="dark"]{--bg:#17161a;--card:#211f24;--fg:#ece7de;--sub:#a29a8c;--line:#35323a;--accent:#e0a35e;color-scheme:dark}
body{background:var(--bg);color:var(--fg);font-family:var(--body);line-height:1.6;
padding-left:max(16px,env(safe-area-inset-left,0px));padding-right:max(16px,env(safe-area-inset-right,0px));padding-block:20px 40px}
main{max-width:640px;margin:0 auto;display:grid;gap:28px}
header{display:grid;gap:6px}
h1{font-family:var(--dot);font-weight:400;font-size:1.6rem;margin:0;text-wrap:balance}
header p{margin:0;color:var(--sub);font-size:.88rem}
h2{font-family:var(--dot);font-weight:400;font-size:1.05rem;margin:0 0 8px;display:flex;gap:8px;align-items:baseline;color:var(--accent);letter-spacing:.04em}
h2 small{font-family:var(--body);font-size:.75rem;color:var(--sub)}
ul{list-style:none;margin:0;padding:0;border-top:1px solid var(--line)}
.row{display:flex;gap:12px;align-items:center;padding:10px 0;border-bottom:1px solid var(--line)}
.txt{display:grid;min-width:0;flex:1}
code{font-family:var(--dot);font-size:.95rem}
.what{font-size:.9rem}
.how{font-size:.78rem;color:var(--sub)}
.play{flex:none;width:52px;height:52px;border-radius:50%;border:1.5px solid var(--accent);background:var(--card);color:var(--accent);font-size:1.1rem;cursor:pointer}
.play:focus-visible{outline:3px solid var(--accent);outline-offset:2px}
.play.on{background:var(--accent);color:var(--card)}
label{display:flex;gap:8px;align-items:center;font-size:.85rem;color:var(--sub)}
</style>
<main>
<header>
<h1>pikutoshoot 音の試聴</h1>
<p>自作の音 {{TOTAL}} 個。▶ で鳴ります。ゲームでは毎回少しだけ高さが変わって鳴ります。</p>
<label><input type="checkbox" id="jitter"> ゲームと同じように高さを少し変えて鳴らす（±6%）</label>
</header>
{{BODY}}
</main>
<script>
const audio = new Audio(); let cur = null;
document.addEventListener('click', e => {
  const b = e.target.closest('.play'); if (!b) return;
  if (cur) cur.classList.remove('on');
  audio.pause(); audio.src = b.dataset.src;
  audio.preservesPitch = false; audio.webkitPreservesPitch = false;
  audio.playbackRate = document.getElementById('jitter').checked ? 1 + (Math.random() * 2 - 1) * 0.06 : 1;
  audio.currentTime = 0; audio.play().catch(() => {});
  cur = b; b.classList.add('on');
});
audio.addEventListener('ended', () => { if (cur) cur.classList.remove('on'); });
</script>
'''

if __name__ == '__main__':
    main()
