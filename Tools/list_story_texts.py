# 文章を決める対象の一覧をゲームのデータから書き出す（敵・ボス・武器・スキル・アクセサリの名前と、今入っている文）
#   python3 Tools/list_story_texts.py   （リポジトリの一番上で実行。docs/STORY_TEXT_LIST.md を作り直す）
# チュートリアルとストーリー演出を話す専用チャット（docs/TUTORIAL_STORY_CHAT_PROMPT.md）に、プロンプトと一緒に渡す
import os, re, glob, json, statistics
RAR = ['C', 'R', 'SR', 'SSR', 'UR']
CLS = ['S', 'A', 'B', 'C', 'D', 'SSS']   # EnemyClass の並び（SSS は 12 章のラスボスだけ。最後に足した）
def dec(s):
    s = s.strip()
    if len(s) >= 2 and s[0] == '"' and s[-1] == '"':
        try: return json.loads(s)
        except Exception: return s[1:-1]
    if len(s) >= 2 and s[0] == "'" and s[-1] == "'": return s[1:-1].replace("''", "'")
    return s
def fields(path):
    """インデント 2 の「キー: 値」と、その下のリストを読む（Unity の YAML の、この用途に要る分だけ）"""
    out = {}; key = None
    for line in open(path, encoding='utf-8', errors='ignore').read().split('\n'):
        m = re.match(r'^  (\w+):\s?(.*)$', line)
        if m: key = m.group(1); out[key] = [m.group(2)] if m.group(2) not in ('', '[]') else []; continue
        if key is None: continue
        if re.match(r'^  - ', line): out[key].append(line[4:])
        elif line.startswith('    ') and out[key]: out[key][-1] += ' ' + line.strip()
        elif not line.startswith(' '): key = None
    return out
def one(f, k): return dec(f[k][0]) if f.get(k) else ''
def cell(s): return (s or '').replace('|', '／').replace('\n', ' ／ ').strip() or '（空）'
def chap_of(path):
    m = re.search(r'Chapter(\d+)', path) or re.search(r'_C(\d+)', os.path.basename(path))
    return int(m.group(1)) if m else -1

# ---- 敵：ステージのデータから、初めて出る章を調べる
by_guid = {}
for meta in glob.glob('Assets/**/*.meta', recursive=True):
    if meta.endswith(('.prefab.meta', '.asset.meta')):
        m = re.search(r'guid: (\w+)', open(meta, encoding='utf-8', errors='ignore').read())
        if m: by_guid[m.group(1)] = meta[:-5]
first = {}   # プロフィールのパス → (章, ステージ)
for f in sorted(glob.glob('Assets/Resources/StageData/C*_Stage*_Data.asset'), key=lambda f: [int(x) for x in re.findall(r'\d+', os.path.basename(f))]):
    c, s = [int(x) for x in re.findall(r'\d+', os.path.basename(f))][:2]
    for g in re.findall(r'enemyPrefab: \{fileID: \d+, guid: (\w+)', open(f, encoding='utf-8').read()):
        p = by_guid.get(g)
        if not p or not p.endswith('.prefab'): continue
        pg = re.search(r'\n  profile: \{fileID: \d+, guid: (\w+)', open(p, encoding='utf-8', errors='ignore').read())
        if pg and pg.group(1) in by_guid: first.setdefault(by_guid[pg.group(1)], (c, s, os.path.basename(p)[:-7]))
enemies = {}
for p in sorted(glob.glob('Assets/Resources/StoryData/Profile_*.asset')):
    f = fields(p)
    c, s, prefab = first.get(p, (chap_of(p), 0, ''))
    def memo_list(ff):   # 「（9 章で開く）」は、初めて出る章より後で開くメモにだけ付ける
        out = []
        for x in ff.get('memos', []):
            m = re.match(r'fromChapter:\s*(\d+)\s+text:\s*(.*)$', x)
            if not m: out.append(dec(re.sub(r'^.*?text:\s*', '', x))); continue
            out.append(dec(m.group(2)) + (f'（{m.group(1)} 章で開く）' if int(m.group(1)) > max(c, 1) else ''))
        return out
    tg = re.search(r'guid: (\w+)', f['memoTemplate'][0]) if f.get('memoTemplate') else None   # 共通のメモ（先に並ぶ）
    memos = (['共通：' + x for x in memo_list(fields(by_guid[tg.group(1)]))] if tg and tg.group(1) in by_guid else []) + memo_list(f)
    enemies.setdefault(c, []).append(dict(stage=s, cls=CLS[int(one(f, 'enemyClass') or 3)], job=one(f, 'jobName'), prefab=prefab,
        boss=one(f, 'entranceCinematic') == '1', name=one(f, 'trueName'), aff=one(f, 'affiliation'), title=one(f, 'title'),
        tap=[dec(x) for x in f.get('tapLines', [])], dying=one(f, 'dyingLine'), memos=memos, frag=[dec(x) for x in f.get('fragments', [])]))

# 退役した物（図鑑にも店にも出ない。Assets/Scripts/Core/RetiredContent.cs）は一覧に出さない
RETIRED = set(n for body in re.findall(r'new HashSet<string>\s*\{(.*?)\};', open('Assets/Scripts/Core/RetiredContent.cs', encoding='utf-8').read(), re.S)
              for n in re.findall(r'"(\w+)"', re.sub(r'//.*', '', body)))
def items(folder, name_key, skip_dirs=()):
    out = {}
    for p in sorted(glob.glob(folder + '/**/*.asset', recursive=True)):
        if any(d in p for d in skip_dirs) or os.path.basename(p)[:-6] in RETIRED: continue
        f = fields(p); n = one(f, name_key)
        if not n or n.endswith('（敵）'): continue
        r = one(f, 'rarity')
        out.setdefault(chap_of(p), []).append((n, RAR[int(r)] if r.isdigit() and int(r) < 5 else '', one(f, 'description')))
    return out
weapons = items('Assets/Resources/WeaponData', 'weaponName', ('EnemyWeapon', 'Prototype_Weapon', 'test_Weapon'))
skills = items('Assets/Resources/SkillData', 'skillName')
accs = {}
for p in sorted(glob.glob('Assets/Resources/**/*.asset', recursive=True)):
    f = fields(p)
    if one(f, 'accessoryName'): accs.setdefault(chap_of(p), []).append((one(f, 'accessoryName'), '', one(f, 'description')))

L = ['# 文章を決める対象の一覧（ゲームのデータから書き出した物）', '',
     '`python3 Tools/list_story_texts.py` で作り直す（手で直さない）。専用チャット用のプロンプト `docs/TUTORIAL_STORY_CHAT_PROMPT.md` と一緒に渡す。',
     '「今の文」は今ゲームに入っている文（多くは仮）。（空）は、まだ何も入っていない。', '']
def med(xs): return int(statistics.median(xs)) if xs else 0
wl = [len(d) for v in weapons.values() for _, _, d in v if d]; sl = [len(d) for v in skills.values() for _, _, d in v if d]
L += ['## 数と、今の文の長さ', '', '| 種類 | 数 | 今の説明の長さ（真ん中の値） |', '|---|---|---|',
      f'| 敵・ボス | {sum(len(v) for v in enemies.values())} | — |', f'| 武器 | {sum(len(v) for v in weapons.values())} | {med(wl)} 文字 |',
      f'| スキル | {sum(len(v) for v in skills.values())} | {med(sl)} 文字 |', f'| アクセサリ | {sum(len(v) for v in accs.values())} | — |', '']
chaps = sorted(set(enemies) | set(weapons) | set(skills) | set(accs))
for c in chaps:
    L += [f'## {c} 章' if c >= 0 else '## 章が決まっていない物（共通・ステージに出ていない物）', ''] + (['古い試作のデータも混ざっている。文章を書く対象にするかは開発者に確かめる。', ''] if c < 0 else [])
    if c in enemies:
        L += ['### 敵・ボス', '', '| 出る所 | 格 | 呼び名 | 名前 | 二つ名 | タップ詳細の言葉 | 倒れる時の一言 | 図鑑のメモ | 記録 |', '|---|---|---|---|---|---|---|---|---|']
        for e in sorted(enemies[c], key=lambda e: (e['stage'] or 99, CLS.index(e['cls']))):
            L.append('| ' + ' | '.join([f"{e['stage']}" if e['stage'] else '—', e['cls'] + ('・登場の演出' if e['boss'] else ''), cell(e['job'] or e['prefab']), cell(e['name']),
                cell(e['title']), cell(' ／ '.join(e['tap'])), cell(e['dying']), cell(' ／ '.join(e['memos'])), cell(' ／ '.join(e['frag']))]) + ' |')
        L.append('')
    for title, d in (('武器', weapons), ('スキル', skills), ('アクセサリ', accs)):
        if c in d:
            L += [f'### {title}', '', '| 名前 | レア度 | 今の文 |', '|---|---|---|'] + [f'| {cell(n)} | {r or "—"} | {cell(t)} |' for n, r, t in d[c]] + ['']
open('docs/STORY_TEXT_LIST.md', 'w', encoding='utf-8').write('\n'.join(L))
print('docs/STORY_TEXT_LIST.md', len(L), '行')
