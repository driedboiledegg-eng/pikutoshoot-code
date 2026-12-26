# 今のゲームに入っている名前の一覧をゲームのデータから書き出す（章・ステージ・ボス・敵・スキル・武器・アクセサリ）
#   python3 Tools/list_game_names.py   （リポジトリの一番上で実行。docs/GAME_NAMES_NOW.md を作り直す。手で直さない）
# スキル・ストーリーを話す専用チャットに渡す「正本」。ここに無い名前は今のゲームに無い（没案）として扱ってもらう。
# 文章（タップ詳細・図鑑のメモ・説明の全文）は docs/STORY_TEXT_LIST.md（Tools/list_story_texts.py）の方に出る。
import os, re, glob, json, datetime
RAR = ['C', 'R', 'SR', 'SSR', 'UR']
CLS = ['S', 'A', 'B', 'C', 'D', 'SSS']   # EnemyClass の並び（SSS は 12 章のラスボスだけ。最後に足した）
def dec(s):
    s = s.strip()
    if len(s) >= 2 and s[0] == '"' and s[-1] == '"':
        try: return json.loads(s)
        except Exception: return s[1:-1]
    if len(s) >= 2 and s[0] == "'" and s[-1] == "'": return s[1:-1].replace("''", "'")
    return s
def read(p): return open(p, encoding='utf-8', errors='ignore').read()
def top(t, key):
    """インデント 2 の「キー: 値」（続きの行もつなぐ）"""
    m = re.search(r'\n  %s: (.*(?:\n    .*)*)' % key, t)
    return dec(re.sub(r'\n\s+', ' ', m.group(1))) if m else ''
def cell(s): return (s or '').replace('|', '／').replace('\n', ' ／ ').strip() or '—'
def chap_of(path):
    m = re.search(r'Chapter(\d+)', path) or re.search(r'_C(\d+)', os.path.basename(path))
    return int(m.group(1)) if m else -1
def num(x):
    try: f = float(x); return str(int(f)) if f == int(f) else str(f)
    except Exception: return x

by_guid = {}; guid_of = {}
for meta in glob.glob('Assets/**/*.meta', recursive=True):
    if meta.endswith(('.prefab.meta', '.asset.meta')):
        m = re.search(r'guid: (\w+)', read(meta))
        if m: by_guid[m.group(1)] = meta[:-5]; guid_of[meta[:-5]] = m.group(1)

RC = read('Assets/Scripts/Core/RetiredContent.cs')
RETIRED = set(n for body in re.findall(r'new HashSet<string>\s*\{(.*?)\};', RC, re.S) for n in re.findall(r'"(\w+)"', re.sub(r'//.*', '', body)))
RENAMED = re.findall(r'case "([^"]+)":\s*return "([^"]+)";', RC.split('CurrentSkillName')[1].split('Replacement')[0]) if 'CurrentSkillName' in RC else []

# ---- スキル
skills = {}       # guid → dict
retired_skill_names = []
for p in sorted(glob.glob('Assets/Resources/SkillData/**/*.asset', recursive=True)):
    t = read(p); n = top(t, 'skillName')
    if not n: continue
    if os.path.basename(p)[:-6] in RETIRED: retired_skill_names.append(n); continue
    lv = []
    for blk in t.split('\n  - upgradeCost:')[1:6]:
        g = lambda k: (re.search(r'\n    %s: (.*)' % k, blk) or [None, ''])[1]
        lv.append((num(g('mpCost')), num(g('cooldown')), dec(g('levelDescription'))))
    r = top(t, 'rarity')
    # 章のフォルダに入っていない物で残っているのは 0 章の回復スキル（ヒール）だけ（RetiredContent の説明）
    skills[guid_of.get(p, p)] = dict(name=n, chap=chap_of(p) if chap_of(p) >= 0 else 0, rar=RAR[int(r)] if r.isdigit() and int(r) < 5 else '—', cost=num(top(t, 'skillCost')),
                                    desc=top(t, 'description'), lv=lv, holders=[])

# ---- 敵（ステージに出る物だけ）
enemy_cache = {}
def enemy(g):
    if g in enemy_cache: return enemy_cache[g]
    p = by_guid.get(g); e = None
    if p and p.endswith('.prefab'):
        t = read(p)
        hp = re.search(r'\n  maxHP: ([\d.]+)', t); hp = float(hp.group(1)) if hp else 0
        pg = re.search(r'\n  profile: \{fileID: \d+, guid: (\w+)', t)
        cls = 3; job = true = title = ''
        if pg and pg.group(1) in by_guid:
            pt = read(by_guid[pg.group(1)])
            c = re.search(r'\n  enemyClass: (\d+)', pt); cls = int(c.group(1)) if c else 3
            job, true, title = top(pt, 'jobName'), top(pt, 'trueName'), top(pt, 'title')
        sk = [s for s in re.findall(r'skillData: \{fileID: \d+, guid: (\w+)', t) if s in skills]
        e = dict(prefab=os.path.basename(p)[:-7], hp=hp, cls=cls, job=job or os.path.basename(p)[:-7], true=true, title=title, skills=list(dict.fromkeys(sk)))
    enemy_cache[g] = e
    return e

chapters = {}   # 章 → dict(name, stages[])
for p in glob.glob('Assets/Resources/StageData/Continent_*_Data.asset') + glob.glob('Assets/Resources/Chapter0/Continent_*_Data.asset'):
    t = read(p); c = int(top(t, 'continentNumber') or -1)
    chapters[c] = dict(name=top(t, 'continentName'), stages=[], enemies={}, bosses=[])
def stage_key(f):
    n = [int(x) for x in re.findall(r'\d+', os.path.basename(f))]
    return (n + [1])[:2]          # 0 章は Stage0_Data（1 面）・Stage0_2_Data・Stage0_3_Data
stage_files = glob.glob('Assets/Resources/StageData/C*_Stage*_Data.asset') + glob.glob('Assets/Resources/Chapter0/Stage0*_Data.asset')
for f in sorted(stage_files, key=stage_key):
    c, s = stage_key(f)
    t = read(f); ch = chapters.setdefault(c, dict(name='', stages=[], enemies={}, bosses=[]))
    bosses = []
    for g in re.findall(r'enemyPrefab: \{fileID: \d+, guid: (\w+)', t):
        e = enemy(g)
        if not e: continue
        ch['enemies'].setdefault(e['prefab'], e)
        for sg in e['skills']:
            if e['job'] not in skills[sg]['holders']: skills[sg]['holders'].append(e['job'])
        # ボスの曲に切り替える敵と同じ決まり（格 S・A、または B で HP 200 以上。StageScrollManager.IsBossWave）
        if (e['cls'] in (0, 1) or (e['cls'] == 2 and e['hp'] >= 200)) and e not in bosses: bosses.append(e)
    ch['stages'].append((s, top(t, 'stageName'), bosses))

def items(folder, name_key, skip_dirs=()):
    out = {}
    for p in sorted(glob.glob(folder + '/**/*.asset', recursive=True)):
        if any(d in p for d in skip_dirs) or os.path.basename(p)[:-6] in RETIRED: continue
        t = read(p); n = top(t, name_key)
        if not n or n.endswith('（敵）'): continue
        r = top(t, 'rarity')
        out.setdefault(chap_of(p), []).append((n, RAR[int(r)] if r.isdigit() and int(r) < 5 else ''))
    return out
weapons = items('Assets/Resources/WeaponData', 'weaponName', ('EnemyWeapon', 'Prototype_Weapon', 'test_Weapon'))
accs = {}
for p in sorted(glob.glob('Assets/Resources/**/*.asset', recursive=True)):
    t = read(p); n = top(t, 'accessoryName')
    if n: accs.setdefault(chap_of(p), []).append(n)

L = ['# 今のゲームに入っている名前の一覧（正本）', '',
     f'`python3 Tools/list_game_names.py` でゲームのデータから作り直す（手で直さない）。最後に作った日：{datetime.date.today().isoformat()}。',
     'スキル・ストーリーを話す専用チャットに、プロンプトと一緒に渡す。', '',
     '## この一覧の使い方（チャットへの決まり）', '',
     '- **スキル・ボス・敵・武器・ステージの名前は、この一覧にある物だけを使う。** ここに無い名前（前の会話・古い下書き・計画の文書に出てくる物）は、今のゲームには無い没案として扱う。',
     '- 無い名前を見つけたら、勝手に使わず「この一覧に無い」と開発者に伝える。新しく作る案を出す時は「新しい案」とはっきり書く。',
     '- 「無くなった名前」の節にある物は、もう使わない。右に今の名前がある物は、今の名前で呼ぶ。',
     '- スキルの「持っている敵」が「—」の物は、敵が持っていない（ショップ・ごほうびなどで手に入る物か、まだ持たせていない物）。',
     '- 1〜3 章のスキルは作り直しが済んでいる。4 章から先のスキル・敵・ステージは作り込む前の物で、これから変わる。',
     '- 「ボス・中ボス」は、ゲームがボスの曲に切り替える敵（格 S・A、または格 B で HP 200 以上）。2 人組の相方や、ボスの動き・武器・立場は `docs/BOSS_LIST.md` にある。本名・二つ名が「—」の敵は、まだ決まっていない（勝手に付けない）。',
     '- 説明の全文・図鑑のメモ・敵の言葉は `docs/STORY_TEXT_LIST.md` にある。', '']
L += ['## 無くなった名前（没。使わない）', '', '| 無くなった名前 | 今の名前 |', '|---|---|']
# データの名前だけを書き換えた物（ファイルは同じなので RetiredContent には出ない）。名前を変えたらここに足す
OLD_NAMES = [('星読みの火', '星降り'), ('魔族の動物使い', '半魔族の獣使い')]
L += [f'| {a} | {b} |' for a, b in RENAMED + OLD_NAMES]
L += [f'| {n} | （無し） |' for n in sorted(set(retired_skill_names) - set(s["name"] for s in skills.values()))] + ['']
for c in sorted(chapters):
    ch = chapters[c]
    L += [f'## {c} 章' + (f'（{ch["name"]}）' if ch['name'] else ''), '']
    if ch['stages']:
        L += ['### ステージとボス', '', '| 面 | ステージの名前 | ボス・中ボス（呼び名／本名／二つ名／格） | ボスの持つスキル |', '|---|---|---|---|']
        for s, name, bosses in ch['stages']:
            b = ' ＋ '.join('／'.join([e['job'], e['true'] or '—', e['title'] or '—', CLS[e['cls']]]) for e in bosses)
            sk = '、'.join(dict.fromkeys(skills[g]['name'] for e in bosses for g in e['skills']))
            L.append(f'| {s} | {cell(name)} | {cell(b)} | {cell(sk)} |')
        L.append('')
    sk = [s for s in skills.values() if s['chap'] == c]
    if sk:
        L += ['### スキル', '', '| 名前 | レア度 | 装備コスト | MP（Lv1→5） | CT 秒（Lv1→5） | 持っている敵 | 説明 | Lv2〜5 で増える物 |', '|---|---|---|---|---|---|---|---|']
        for s in sorted(sk, key=lambda s: (RAR.index(s['rar']) if s['rar'] in RAR else 9, s['name'])):
            def span(i):
                v = [x[i] for x in s['lv']]
                return '—' if not v else (v[0] if len(set(v)) == 1 else '→'.join(v))
            ups = ' ／ '.join(f'Lv{i + 1}：{x[2]}' for i, x in enumerate(s['lv']) if i > 0 and x[2])
            L.append(f"| {cell(s['name'])} | {s['rar']} | {s['cost']} | {span(0)} | {span(1)} | {cell('、'.join(s['holders']))} | {cell(s['desc'])} | {cell(ups)} |")
        L.append('')
    if ch['enemies']:
        es = sorted(ch['enemies'].values(), key=lambda e: (e['cls'], e['job']))
        L += ['### 出てくる敵（呼び名。かっこは格と、持っているスキル）', '',
              '、'.join(dict.fromkeys(e['job'] + '（' + CLS[e['cls']] + (('・' + '・'.join(skills[g]['name'] for g in e['skills'])) if e['skills'] else '') + '）' for e in es)), '']
    if c in weapons: L += ['### 武器', '', '、'.join(f'{n}（{r}）' if r else n for n, r in weapons[c]), '']
    if c in accs: L += ['### アクセサリ', '', '、'.join(accs[c]), '']
rest = [s for s in skills.values() if s['chap'] not in chapters]
if rest or -1 in accs:
    L += ['## 章で分けていない物', '']
    if rest: L += ['スキル：' + '、'.join(s['name'] for s in rest), '']
    if -1 in accs: L += ['アクセサリ（敵が身に付けていて、倒すと手に入る物）：' + '、'.join(accs[-1]), '']
open('docs/GAME_NAMES_NOW.md', 'w', encoding='utf-8').write('\n'.join(L) + '\n')
print('docs/GAME_NAMES_NOW.md', len(L), '行／スキル', len(skills), '／章', len(chapters))
