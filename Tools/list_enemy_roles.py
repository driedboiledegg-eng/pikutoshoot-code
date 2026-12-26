# 章ごとに「出てくる敵・持っている武器・役割・持っているスキル」をゲームのデータから書き出す
#   python3 Tools/list_enemy_roles.py   （リポジトリの一番上で実行。docs/ENEMY_ROLES_NOW.md を作り直す。手で直さない）
# スキルの数と中身を決める時の元（docs/SKILL_COUNT_PLAN.md）。名前の正本は docs/GAME_NAMES_NOW.md。
# 役割は、敵のプレハブの「動き方」と「武器の種類」から機械で付けた物（人が決めた役割ではない）。
import os, re, glob, json, datetime, collections
RAR = ['C', 'R', 'SR', 'SSR', 'UR']
CLS = ['S', 'A', 'B', 'C', 'D', 'SSS']   # EnemyClass の並び（SSS は 12 章のラスボスだけ。最後に足した）
MOVE = ['まっすぐ近づく', '距離を取る', '揺れながら近づく', '突進する']
def dec(s):
    s = s.strip()
    if len(s) >= 2 and s[0] == '"' and s[-1] == '"':
        try: return json.loads(s)
        except Exception: return s[1:-1]
    if len(s) >= 2 and s[0] == "'" and s[-1] == "'": return s[1:-1].replace("''", "'")
    return s
def read(p): return open(p, encoding='utf-8', errors='ignore').read()
def top(t, key):
    m = re.search(r'\n  %s: (.*(?:\n    .*)*)' % key, t)
    return dec(re.sub(r'\n\s+', ' ', m.group(1))) if m else ''
def cell(s): return (s or '').replace('|', '／').replace('\n', ' ／ ').strip() or '—'
def chap_of(path):
    m = re.search(r'Chapter(\d+)', path) or re.search(r'_C(\d+)', os.path.basename(path))
    return int(m.group(1)) if m else -1
def num(x):
    try: f = float(x); return str(int(f)) if f == int(f) else str(f)
    except Exception: return x

by_guid = {}
for meta in glob.glob('Assets/**/*.meta', recursive=True):
    if meta.endswith(('.prefab.meta', '.asset.meta')):
        m = re.search(r'guid: (\w+)', read(meta))
        if m: by_guid[m.group(1)] = meta[:-5]
RC = read('Assets/Scripts/Core/RetiredContent.cs')
RETIRED = set(n for body in re.findall(r'new HashSet<string>\s*\{(.*?)\};', RC, re.S) for n in re.findall(r'"(\w+)"', re.sub(r'//.*', '', body)))

# スキルの種類（発動／自動／常時）は、スキルのプレハブに付いているスクリプトから読む（SkillBase.IsAuto・IsPassive と同じ答え）
cs_by_guid = {}; cs_by_class = {}
for meta in glob.glob('Assets/Scripts/**/*.cs.meta', recursive=True):
    m = re.search(r'guid: (\w+)', read(meta))
    if m: cs_by_guid[m.group(1)] = meta[:-5]
    cs_by_class[os.path.basename(meta)[:-8]] = meta[:-5]
def class_kind(path, prefab_text, depth=0):
    t = re.sub(r'//.*', '', read(path))
    if re.search(r'override bool IsPassive\s*=>\s*true', t): return '常時'
    if re.search(r'override bool IsAuto\s*=>\s*true', t): return '自動'
    # 「プレイヤーは常時（敵は使って呼ぶ）」の物は、プレイヤーの側の扱いで数える
    if re.search(r'override bool IsPassive\s*=>\s*!IsEnemyCast', t): return '常時'
    if re.search(r'override bool IsAuto\s*=>\s*!IsEnemyCast', t): return '自動'
    # プレハブの mode で決まる物（BlessingSkill：enum Mode の並びと、プレハブの mode: の数字を合わせる）
    em = re.search(r'enum Mode\s*\{([^}]*)\}', t); mv = re.search(r'\n  mode: (\d+)', prefab_text)
    if em and mv and re.search(r'override bool Is(Auto|Passive)\s*=>\s*mode == Mode\.', t):
        names = [x.strip().split('=')[0].strip() for x in em.group(1).split(',') if x.strip()]
        mode = names[int(mv.group(1))] if int(mv.group(1)) < len(names) else ''
        if re.search(r'override bool IsPassive\s*=>\s*mode == Mode\.%s\b' % mode, t): return '常時'
        if re.search(r'override bool IsAuto\s*=>\s*mode == Mode\.%s\b' % mode, t): return '自動'
        return '発動'
    m = re.search(r'class %s\s*:\s*(\w+)' % re.escape(os.path.basename(path)[:-3]), t)
    if m and m.group(1) in cs_by_class and depth < 6: return class_kind(cs_by_class[m.group(1)], prefab_text, depth + 1)
    return None
def skill_kind(asset_text):
    pg = re.search(r'\n  skillPrefab: \{fileID: \d+, guid: (\w+)', asset_text)
    if pg and pg.group(1) in by_guid:
        pt = read(by_guid[pg.group(1)])
        for g in re.findall(r'm_Script: \{fileID: \d+, guid: (\w+)', pt):
            if g in cs_by_guid:
                k = class_kind(cs_by_guid[g], pt)
                if k: return k
    return '発動'
skills = {}
for g, p in by_guid.items():
    if '/SkillData/' not in p or not p.endswith('.asset') or os.path.basename(p)[:-6] in RETIRED: continue
    t = read(p); n = top(t, 'skillName')
    if not n: continue
    r = top(t, 'rarity')
    skills[g] = dict(name=n, chap=max(chap_of(p), 0), rar=RAR[int(r)] if r.isdigit() and int(r) < 5 else '—',
                     kind=skill_kind(t), holders=[])

weapon_cache = {}
def weapon(g):
    if g in weapon_cache: return weapon_cache[g]
    p = by_guid.get(g); w = None
    if p and p.endswith('.asset'):
        t = read(p); n = top(t, 'weaponName')
        if n:
            mv = int(top(t, 'moveType') or 0); ty = int(top(t, 'weaponType') or 0); el = int(top(t, 'element') or 0)
            sg = re.search(r'\n  stealResult: \{fileID: \d+, guid: (\w+)', t)
            steal = top(read(by_guid[sg.group(1)]), 'weaponName') if sg and sg.group(1) in by_guid else ''
            w = dict(name=n.replace('（敵）', ''), reach=['遠距離', '近接', '光線'][mv] if mv < 3 else '?', guard=(ty == 1),
                     elem=['物理', '魔法', '血'][el] if el < 3 else '?', steal=steal, range=num(top(t, 'attackRange')))
    weapon_cache[g] = w
    return w

enemy_cache = {}
def enemy(g):
    if g in enemy_cache: return enemy_cache[g]
    p = by_guid.get(g); e = None
    if p and p.endswith('.prefab'):
        t = read(p)
        f = lambda k: float((re.search(r'\n  %s: ([\d.]+)' % k, t) or [0, 0])[1])
        pg = re.search(r'\n  profile: \{fileID: \d+, guid: (\w+)', t)
        cls = 3; job = ''
        if pg and pg.group(1) in by_guid:
            pt = read(by_guid[pg.group(1)])
            c = re.search(r'\n  enemyClass: (\d+)', pt); cls = int(c.group(1)) if c else 3
            job = top(pt, 'jobName')
        ws = [weapon(x) for x in re.findall(r'\n  weaponData: \{fileID: \d+, guid: (\w+)', t)]
        ag = re.search(r'\n  heldAccessory: \{fileID: \d+, guid: (\w+)', t)
        acc = top(read(by_guid[ag.group(1)]), 'accessoryName') if ag and ag.group(1) in by_guid else ''
        sk = [s for s in re.findall(r'skillData: \{fileID: \d+, guid: (\w+)', t) if s in skills]
        e = dict(prefab=os.path.basename(p)[:-7], hp=f('maxHP'), power=f('basePower'), speed=f('moveSpeed'), move=int(f('movementType')),
                 cls=cls, job=job or os.path.basename(p)[:-7], weapons=[w for w in ws if w], skills=list(dict.fromkeys(sk)), acc=acc, stages=[])
    enemy_cache[g] = e
    return e

def is_boss(e): return e['cls'] in (0, 1) or (e['cls'] == 2 and e['hp'] >= 200)   # StageScrollManager.IsBossWave と同じ決まり
def role(e):
    """動き方と武器から付ける役割の言葉"""
    ws = e['weapons']
    if not ws: base = 'スキルだけで戦う（武器なし）' if e['skills'] else '体当たり（武器なし）'
    else:
        kinds = []
        if any(w['guard'] for w in ws): kinds.append('守る')
        if any(w['reach'] == '近接' and not w['guard'] for w in ws): kinds.append('近くで斬る')
        if any(w['reach'] != '近接' and not w['guard'] for w in ws): kinds.append('遠くから撃つ')
        base = '＋'.join(kinds)
    return base + '／' + (MOVE[e['move']] if e['move'] < 4 else '?')
def wtext(e):
    if not e['weapons']: return '（武器なし）'
    c = collections.Counter(); info = {}
    for w in e['weapons']: c[w['name']] += 1; info[w['name']] = w
    return '、'.join(f"{n}{'×%d' % k if k > 1 else ''}（{'守り・' if info[n]['guard'] else ''}{info[n]['reach']}・{info[n]['elem']}）" for n, k in c.items())
def stext(e): return '、'.join(f"{skills[g]['name']}（{skills[g]['kind']}・{skills[g]['rar']}）" for g in e['skills'])
def stages_text(ns):
    ns = sorted(set(ns)); out = []; i = 0
    while i < len(ns):
        j = i
        while j + 1 < len(ns) and ns[j + 1] == ns[j] + 1: j += 1
        out.append(str(ns[i]) if i == j else f'{ns[i]}〜{ns[j]}'); i = j + 1
    return '・'.join(out)

chapters = {}
for p in glob.glob('Assets/Resources/StageData/Continent_*_Data.asset') + glob.glob('Assets/Resources/Chapter0/Continent_*_Data.asset'):
    t = read(p); chapters[int(top(t, 'continentNumber') or -1)] = dict(name=top(t, 'continentName'), enemies={}, stages={})
def stage_key(f):
    n = [int(x) for x in re.findall(r'\d+', os.path.basename(f))]
    return (n + [1])[:2]
for f in sorted(glob.glob('Assets/Resources/StageData/C*_Stage*_Data.asset') + glob.glob('Assets/Resources/Chapter0/Stage0*_Data.asset'), key=stage_key):
    c, s = stage_key(f); t = read(f)
    ch = chapters.setdefault(c, dict(name='', enemies={}, stages={})); ch['stages'][s] = top(t, 'stageName')
    for g in re.findall(r'enemyPrefab: \{fileID: \d+, guid: (\w+)', t):
        e = enemy(g)
        if not e: continue
        # 同じプレハブが別の章にも出る時は、章ごとに出る面を分けて持つ
        rec = ch['enemies'].setdefault(e['prefab'], dict(e, stages=[]))
        rec['stages'].append(s)


# ★ 2026-11-17 スキルを載せない版（docs/ENEMY_WEAPONS_NO_SKILLS.md）。スキルを一から考えるチャットに渡す（docs/SKILL_PLAN_CHAT_PROMPT.md）
def role_plain(e):
    r = role(e)
    return r.replace('スキルだけで戦う（武器なし）', '武器なし').replace('体当たり（武器なし）', '武器なし')
N = ['# 章ごとの敵と武器の一覧（スキルを載せない版）', '',
     f'`python3 Tools/list_enemy_roles.py` でゲームのデータから作り直す（手で直さない）。最後に作った日：{datetime.date.today().isoformat()}。',
     'スキルを一から考えるチャットに渡す物（`docs/SKILL_PLAN_CHAT_PROMPT.md`）。今のスキルはわざと載せていない。スキルも載った版は `docs/ENEMY_ROLES_NOW.md`。', '',
     '## 読み方', '',
     '- ステージに出てくる敵だけを載せている。',
     '- **格**：S・A＝章のボス級、B＝中ボス・隊長級、C＝ふつうの敵、D＝武器もスキルも持たない群れ。',
     '- **役割**は、敵の「武器の種類」と「動き方」から機械で付けた言葉。',
     '- **武器**のかっこは「近接／遠距離／光線・属性」。「守り」は防の武器（盾など）。同じ武器を複数持つ時は ×数。',
     '- **奪える武器**は、その敵を倒した時にプレイヤーが手に入れられる武器。',
     '- ボス・中ボスは、ゲームがボスの曲に切り替える敵（格 S・A、または格 B で HP 200 以上）。',
     '- 4 章から先は作り込む前の物で、これから変わる。', '',
     '## 章ごとのまとめ', '', '| 章 | 名前 | 敵の種類 | 近くで斬る | 遠くから撃つ | 守る | 武器なし | ボス・中ボス | 武器なしのボス・中ボス |', '|---|---|---|---|---|---|---|---|---|']
for c in sorted(chapters):
    ch = chapters[c]; es = list(ch['enemies'].values())
    if not es: continue
    r = [role_plain(e) for e in es]
    nb = [e['job'] for e in es if is_boss(e) and not e['weapons']]
    N.append(f"| {c} | {cell(ch['name'])} | {len(es)} | {sum('近くで斬る' in x for x in r)} | {sum('遠くから撃つ' in x for x in r)} | {sum('守る' in x for x in r)} | {sum('武器なし' in x for x in r)} | "
             f"{sum(is_boss(e) for e in es)} | {cell('、'.join(dict.fromkeys(nb)))} |")
N.append('')
for c in sorted(chapters):
    ch = chapters[c]; es = list(ch['enemies'].values())
    if not es: continue
    N += [f'## {c} 章' + (f'（{ch["name"]}）' if ch['name'] else ''), '',
          'ステージ：' + '、'.join(f'{n} {ch["stages"][n]}' for n in sorted(ch['stages'])), '']
    for title, group in (('ボス・中ボス', [e for e in es if is_boss(e)]), ('ふつうの敵', [e for e in es if not is_boss(e)])):
        if not group: continue
        N += [f'### {title}', '', '| 呼び名 | 格 | 出る面 | HP | 攻撃 | 役割（武器／動き） | 持っている武器 | 奪える武器 |', '|---|---|---|---|---|---|---|---|']
        for e in sorted(group, key=lambda e: (min(e['stages']), e['cls'], e['job'])):
            steal = '、'.join(dict.fromkeys(w['steal'] for w in e['weapons'] if w['steal']))
            N.append(f"| {cell(e['job'])} | {CLS[e['cls']]} | {stages_text(e['stages'])} | {num(e['hp'])} | {num(e['power'])} | {role_plain(e)} | {cell(wtext(e))} | {cell(steal)} |")
        N.append('')
open('docs/ENEMY_WEAPONS_NO_SKILLS.md', 'w', encoding='utf-8').write('\n'.join(N) + '\n')
print('docs/ENEMY_WEAPONS_NO_SKILLS.md', len(N), '行')

L = ['# 章ごとの敵・武器・役割の一覧（今のゲームのデータ）', '',
     f'`python3 Tools/list_enemy_roles.py` でゲームのデータから作り直す（手で直さない）。最後に作った日：{datetime.date.today().isoformat()}。',
     'スキルの数と中身を決める時に見る（`docs/SKILL_COUNT_PLAN.md`）。名前の正本は `docs/GAME_NAMES_NOW.md`、ボスの立場は `docs/BOSS_LIST.md`。', '',
     '## 読み方', '',
     '- ステージに出てくる敵だけを載せている（スキルが呼び出す物・ボスが途中で呼ぶ仲間は、ステージのデータに無ければ載らない）。',
     '- **役割**は、敵のプレハブの「武器の種類」と「動き方」から機械で付けた言葉。人が決めた役割ではないので、合っていない物は元のデータ（動き方・武器）を直す。',
     '- **武器**のかっこは「近接／遠距離／光線・属性」。「守り」は防の武器（盾など）。同じ武器を複数持つ時は ×数。プレハブに付いている武器だけを読んでいる（戦闘中にコードで足す武器は出ない）。',
     '- **スキル**のかっこは「発動／自動／常時・レア度」。種類はスキルのスクリプトから読んでいる（ゲームの中の扱いと同じ）。',
     '- ボス・中ボスは、ゲームがボスの曲に切り替える敵（格 S・A、または格 B で HP 200 以上）。',
     '- 4 章から先は作り込む前の物で、これから変わる。', '']
# 全体の表
L += ['## 章ごとのまとめ', '', '| 章 | 敵の種類 | 近くで斬る | 遠くから撃つ | 守る | 武器なし | ボス・中ボス | 武器なしのボス | 敵が持つスキル（発動／自動／常時） |', '|---|---|---|---|---|---|---|---|---|']
for c in sorted(chapters):
    es = list(chapters[c]['enemies'].values())
    if not es: continue
    r = [role(e) for e in es]
    held = set(g for e in es for g in e['skills']); k = collections.Counter(skills[g]['kind'] for g in held)
    nb = [e['job'] for e in es if is_boss(e) and not e['weapons']]
    L.append(f"| {c} | {len(es)} | {sum('近くで斬る' in x for x in r)} | {sum('遠くから撃つ' in x for x in r)} | {sum('守る' in x for x in r)} | {sum('武器なし' in x for x in r)} | "
             f"{sum(is_boss(e) for e in es)} | {cell('、'.join(dict.fromkeys(nb)))} | {len(held)}（{k['発動']}／{k['自動']}／{k['常時']}） |")
L.append('')
for c in sorted(chapters):
    ch = chapters[c]; es = list(ch['enemies'].values())
    if not es: continue
    L += [f'## {c} 章' + (f'（{ch["name"]}）' if ch['name'] else ''), '']
    for title, group in (('ボス・中ボス', [e for e in es if is_boss(e)]), ('ふつうの敵', [e for e in es if not is_boss(e)])):
        if not group: continue
        L += [f'### {title}', '', '| 呼び名 | 格 | 出る面 | HP | 攻撃 | 役割（武器／動き） | 持っている武器 | 奪える武器 | 持っているスキル | アクセサリ |', '|---|---|---|---|---|---|---|---|---|---|']
        for e in sorted(group, key=lambda e: (min(e['stages']), e['cls'], e['job'])):
            steal = '、'.join(dict.fromkeys(w['steal'] for w in e['weapons'] if w['steal']))
            L.append(f"| {cell(e['job'])} | {CLS[e['cls']]} | {stages_text(e['stages'])} | {num(e['hp'])} | {num(e['power'])} | {role(e)} | {cell(wtext(e))} | {cell(steal)} | {cell(stext(e))} | {cell(e['acc'])} |")
        L.append('')
    # この章の敵が持つスキルを種類ごとに
    held = {}
    for e in es:
        for g in e['skills']: held.setdefault(g, []).append(e['job'])
    if held:
        L += ['### この章の敵が持っているスキル（種類ごと）', '']
        for kind in ('発動', '自動', '常時'):
            xs = [f"{skills[g]['name']}（{skills[g]['rar']}：{'、'.join(dict.fromkeys(h))}）" for g, h in held.items() if skills[g]['kind'] == kind]
            L.append(f'- {kind} {len(xs)}：' + ('、'.join(xs) if xs else '—'))
        L.append('')
    orphan = [s['name'] for g, s in skills.items() if s['chap'] == c and g not in held]
    if orphan: L += ['この章のスキルで、この章の敵が持っていない物：' + '、'.join(orphan), '']
open('docs/ENEMY_ROLES_NOW.md', 'w', encoding='utf-8').write('\n'.join(L) + '\n')
print('docs/ENEMY_ROLES_NOW.md', len(L), '行／敵', sum(len(ch['enemies']) for ch in chapters.values()), '／スキル', len(skills))
