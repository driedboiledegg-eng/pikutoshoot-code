# 世界観・ステージ・ボス・武器を決める専用チャットに渡す一覧を、ゲームのデータから書き出す
#   python3 Tools/list_world_sheet.py   （リポジトリの一番上で実行。docs/WORLD_SHEET_NOW.md を作り直す。手で直さない）
# 章ごとに：大陸の名前・ステージ（名前・ボス）・ボス（呼び名・本名・二つ名・格・持つ武器・スキル）・敵・武器（種類・属性・動き・説明・持つ敵）
# プロンプトは docs/WORLD_CHAT_PROMPT.md。武器・敵・ボス・ステージを足したり変えたりしたら作り直す。
import os, re, glob, datetime
src = open('Tools/list_enemy_roles.py', encoding='utf-8').read()
exec(src.split('def is_boss')[0])          # by_guid・skills・weapon()・enemy()・read/top/cell など（敵の一覧と同じ読み方）
def cellx(s): return (s or '').replace('|', '／').replace('\n', ' ').strip() or '—'
def is_boss(e): return e['cls'] in (0, 1) or (e['cls'] == 2 and e['hp'] >= 200)
CLS = ['S', 'A', 'B', 'C', 'D', 'SSS']   # EnemyClass の並び（SSS は 12 章のラスボスだけ。最後に足した）
MELEE = ['振り抜き', '突き', '叩きつけ', '押し出し', '以前の動き', '薙ぎ払い']
RANGED = ['引き絞る', '投げる', '念じる', '反動', '以前の動き', '投石紐']

def prof(e):
    p = by_guid.get(guid_of.get(f"{e['path']}", ''), '')
    return p
# 敵のプロファイル（本名・二つ名）
def names(prefab_path):
    t = read(prefab_path); pg = re.search(r'\n  profile: \{fileID: \d+, guid: (\w+)', t)
    if pg and pg.group(1) in by_guid:
        pt = read(by_guid[pg.group(1)]); return top(pt, 'trueName'), top(pt, 'title')
    return '', ''

chapters = {}
for p in glob.glob('Assets/Resources/StageData/Continent_*_Data.asset') + glob.glob('Assets/Resources/Chapter0/Continent_*_Data.asset'):
    t = read(p); c = int(top(t, 'continentNumber') or -1)
    chapters[c] = dict(name=top(t, 'continentName'), stages=[], enemies={})
def stage_key(f):
    n = [int(x) for x in re.findall(r'\d+', os.path.basename(f))]
    return (n + [1])[:2]
files = glob.glob('Assets/Resources/StageData/C*_Stage*_Data.asset') + glob.glob('Assets/Resources/Chapter0/Stage0*_Data.asset')
for f in sorted(files, key=stage_key):
    c, s = stage_key(f); t = read(f)
    ch = chapters.setdefault(c, dict(name='', stages=[], enemies={}))
    bosses = []
    for g in re.findall(r'enemyPrefab: \{fileID: \d+, guid: (\w+)', t):
        e = enemy(g)
        if not e: continue
        e.setdefault('path', by_guid[g])
        ch['enemies'].setdefault(e['prefab'], e)
        st = e.setdefault('stgc', {}).setdefault(c, [])   # 章ごとに分ける（同じ敵が複数の章に出る）
        if s not in st: st.append(s)
        if is_boss(e) and e not in bosses: bosses.append(e)
    ch['stages'].append((s, top(t, 'stageName'), bosses))

# プレイヤーの武器（章のフォルダ）と、それを持つ敵（敵の武器の「奪った時の武器」から逆に引く）
holders = {}
for ch in chapters.values():
    for e in ch['enemies'].values():
        for w in e['weapons']:
            if w['steal']: holders.setdefault(w['steal'], [])
            if w['steal'] and e['job'] not in holders[w['steal']]: holders[w['steal']].append(e['job'])
pw = {}
for p in sorted(glob.glob('Assets/Resources/WeaponData/**/*.asset', recursive=True)):
    if any(d in p for d in ('EnemyWeapon', 'Prototype_Weapon', 'test_Weapon')) or os.path.basename(p)[:-6] in RETIRED: continue
    t = read(p); n = top(t, 'weaponName')
    if not n or n.endswith('（敵）'): continue
    g = lambda k, d=0: int(top(t, k) or d)
    mv, ty, el, r = g('moveType'), g('weaponType'), g('element'), g('rarity')
    motion = MELEE[g('meleeMotion')] if mv == 1 and g('meleeMotion') < 6 else (RANGED[g('rangedMotion')] if g('rangedMotion') < 6 else '')
    pw.setdefault(chap_of(p), []).append(dict(name=n, rar=RAR[r] if r < 5 else '', guard='防' if ty == 1 else '攻',
        reach=['遠距離', '近接', '光線'][mv] if mv < 3 else '?', elem=['物理', '魔法', '血'][el] if el < 3 else '?',
        motion=motion, desc=top(t, 'description'), who='、'.join(holders.get(n, [])) or '—'))

L = ['# 世界観・ステージ・ボス・武器の一覧（今のゲームのデータ）', '',
     f'`python3 Tools/list_world_sheet.py` でゲームのデータから作り直す（手で直さない）。最後に作った日：{datetime.date.today().isoformat()}。',
     '世界観・ステージ・ボス・武器を決める専用チャット（`docs/WORLD_CHAT_PROMPT.md`）に一緒に渡す。', '',
     '## 読み方', '',
     '- **ボス・中ボス**は、ゲームがボスの曲に切り替える敵（格 S・A、または格 B で HP 200 以上）。格は S が一番強い。',
     '- **武器の種類**：攻＝敵を攻撃する／防＝弾を防ぐ・受け止める（盾など）。**届き方**：近接・遠距離・光線（一瞬で届く）。**属性**：物理・魔法・血。',
     '- **動き**：近接は 振り抜き（剣）・突き（槍）・叩きつけ（棍棒・農具）・押し出し（盾）・薙ぎ払い（大剣）。遠距離は 引き絞る（弓）・投げる（石）・念じる（札・魔導書・杖）・反動（銃・光線）・投石紐。',
     '- **持つ敵**：その武器を持っていて、倒すと奪える敵。「—」は敵が持っていない（ショップ・ごほうび・ボスのスキルなど）。',
     '- 本名・二つ名が「—」の敵は、まだ決まっていない。', '- 4 章から先は作り込む前の物で、これから変わる。', '']
for c in sorted(chapters):
    ch = chapters[c]
    L += [f'## {c} 章' + (f'（{ch["name"]}）' if ch['name'] else ''), '']
    L += ['### ステージ', '', '| 面 | ステージの名前 | ボス・中ボス |', '|---|---|---|']
    for s, n, bs in ch['stages']: L.append(f"| {s} | {cellx(n)} | {cellx('、'.join(e['job'] for e in bs))} |")
    L.append('')
    for e in ch['enemies'].values(): e['stg'] = e['stgc'][c]
    bs = [e for e in ch['enemies'].values() if is_boss(e)]
    if bs:
        L += ['### ボス・中ボス', '', '| 呼び名 | 本名 | 二つ名 | 格 | 出る面 | 持つ武器（属性・届き方） | スキル |', '|---|---|---|---|---|---|---|']
        for e in sorted(bs, key=lambda e: (min(e['stg']), e['cls'])):
            tn, ti = names(e['path'])
            ws = '、'.join(dict.fromkeys(f"{w['name']}（{w['elem']}・{'守り' if w['guard'] else w['reach']}）" for w in e['weapons'])) or '武器なし'
            L.append(f"| {cellx(e['job'])} | {cellx(tn)} | {cellx(ti)} | {CLS[e['cls']]} | {'・'.join(map(str, sorted(e['stg'])))} | {cellx(ws)} | {cellx('、'.join(skills[g]['name'] for g in e['skills']))} |")
        L.append('')
    es = [e for e in ch['enemies'].values() if not is_boss(e)]
    if es:
        L += ['### ほかの敵', '', '| 呼び名 | 格 | 出る面 | 持つ武器 | スキル |', '|---|---|---|---|---|']
        for e in sorted(es, key=lambda e: (e['cls'], e['job'])):
            ws = '、'.join(dict.fromkeys(f"{w['name']}（{w['elem']}・{'守り' if w['guard'] else w['reach']}）" for w in e['weapons'])) or '武器なし'
            L.append(f"| {cellx(e['job'])} | {CLS[e['cls']]} | {'・'.join(map(str, sorted(e['stg'])))} | {cellx(ws)} | {cellx('、'.join(skills[g]['name'] for g in e['skills']))} |")
        L.append('')
    if c in pw:
        L += ['### 武器（プレイヤーが使う物）', '', '| 名前 | レア度 | 種類 | 届き方 | 属性 | 動き | 持つ敵 | 説明 |', '|---|---|---|---|---|---|---|---|']
        for w in pw[c]: L.append(f"| {cellx(w['name'])} | {w['rar']} | {w['guard']} | {w['reach']} | {w['elem']} | {w['motion'] or '—'} | {cellx(w['who'])} | {cellx(w['desc'])} |")
        L.append('')
open('docs/WORLD_SHEET_NOW.md', 'w', encoding='utf-8').write('\n'.join(L) + '\n')
print('docs/WORLD_SHEET_NOW.md', len(L), '行')
