# ボス一覧をゲームのデータから出す（ボス曲を作る前に、名前・役職が変わっていないか確かめる）
#   python3 Tools/audio/list_bosses.py   （リポジトリの一番上で実行）
# ステージのデータ（Assets/Resources/StageData/C*_Stage*_Data.asset）の Wave にいる敵のうち、ゲームがボスの曲に切り替える敵
# （格付け S・A、または B で HP 200 以上。StageScrollManager.IsBossWave と同じ）を、ステージごとに出す
import os, re, glob, json
def dec(s):
    s = s.strip().strip('"')
    try: return json.loads('"' + s + '"')
    except Exception: return s
asset_by_guid = {}
for meta in glob.glob('Assets/**/*.meta', recursive=True):
    if not (meta.endswith('.prefab.meta') or meta.endswith('.asset.meta')): continue
    m = re.search(r'guid: (\w+)', open(meta, encoding='utf-8', errors='ignore').read())
    if m: asset_by_guid[m.group(1)] = meta[:-5]
info = {}
def enemy(g):
    if g in info: return info[g]
    p = asset_by_guid.get(g)
    if not p or not p.endswith('.prefab'): info[g] = None; return None
    t = open(p, encoding='utf-8', errors='ignore').read()
    hp = re.search(r'\n  maxHP: ([\d.]+)', t); hp = float(hp.group(1)) if hp else 0
    pg = re.search(r'\n  profile: \{fileID: \d+, guid: (\w+)', t)
    cls = None; title = ''
    if pg and pg.group(1) in asset_by_guid:
        pt = open(asset_by_guid[pg.group(1)], encoding='utf-8', errors='ignore').read()
        c = re.search(r'enemyClass: (\d+)', pt); cls = int(c.group(1)) if c else None
        for key in ('displayName', 'title', 'enemyName', 'nameText'):
            mm = re.search(r'\n  %s: (.*)' % key, pt)
            if mm: title += dec(mm.group(1)) + ' '
    info[g] = (os.path.basename(p)[:-7], hp, cls, title.strip())
    return info[g]
files = sorted(glob.glob('Assets/Resources/StageData/C*_Stage*_Data.asset'), key=lambda f: [int(x) for x in re.findall(r'\d+', os.path.basename(f))])
for f in files:
    t = open(f, encoding='utf-8').read()
    found = []
    for w in t.split('\n  - waveName:')[1:]:
        for g in re.findall(r'enemyPrefab: \{fileID: \d+, guid: (\w+)', w.split('reinforcements:')[0]):
            e = enemy(g)
            if e and (e[2] in (0, 1) or (e[2] == 2 and e[1] >= 200)): found.append(e)
    if found:
        print(os.path.basename(f)[:-11], '|', ' / '.join(dict.fromkeys(f'{n}（{"SAB"[c]}・HP{int(h)}）{(" "+tt) if tt and tt != n else ""}' for n, h, c, tt in found)))
