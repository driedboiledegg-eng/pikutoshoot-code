#!/usr/bin/env python3
"""章ごとの、自機が使う武器の性能を並べる（docs の見直しの元）。使い方：python3 Tools/list_weapon_stats.py 0 1"""
import glob, os, re, sys
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets')
KIND = {'0': '攻', '1': '守'}
SKIP = set('''rarity shopPrice projectileSpinSpeed element weaponType stealChance moveType targetPriority enemiesBeforeBullets blockOnly meleeMotion bladeOnLeft rangedMotion motionStyle bowString orbitSpeed orbitSpeedAtMax
defaultRadius altRadius radiusChangeTime orbitShape orbitEllipseRatio orbitPrecessionSpeed idleSpinSpeed idleSpinVariation idleSpinChangeInterval idleSpinAccel attackRange projectileSpeed burstCount burstInterval firingDuration
postFireDuration chargingDuration dashSpeed blockMultiplier slashCount slashRadius hitKnockback projectileSpriteScale'''.split())
src = open(os.path.join(R, 'Scripts/Data/WeaponData.cs')).read()
DEF = {m[0]: m[1] for m in re.findall(r'public (?:float|int|bool) (\w+)(?: = ([\w.]+?)f?)?;', src)}
def num(s):
    try: return float(s)
    except ValueError: return 0.0
def row(f):
    t = open(f).read(); top, lv = t.split('  levelData:', 1); lvs = re.split(r'(?m)^  - ', lv)[1:]
    g = lambda k, s=top: (re.search(rf'(?m)^\s*(?:- )?{k}: (.*)$', s) or [0, '0'])[1]
    q = re.search(r'weaponName: (?:"(.*?)"|(.*))\n', top); name = (q[1] or q[2] or '').encode().decode('unicode_escape') if q[1] else q[2]
    d = re.search(r'description: "((?:.|\n)*?)"\n  \w', top); desc = re.sub(r'\\\n\s*\\?', '', d[1]).encode('ascii', 'ignore').decode('unicode_escape') if d and '\\u' in d[1] else d[1] if d else ''
    L = lambda k, i: num((re.search(rf'{k}: (.*)', lvs[i]) or [0, '0'])[1])
    cyc = sum(num(g(k)) for k in ('firingDuration', 'postFireDuration', 'chargingDuration')); ex = []
    for m in re.finditer(r'(?m)^  (\w+): (-?[\d.]+)$', top):
        k, v = m[1], m[2]
        if k in SKIP or k not in DEF or num(v) == 0: continue
        dv = {'true': 1, 'false': 0, '': 0}.get(DEF[k], num(DEF[k]))
        if abs(num(v) - dv) > 1e-6: ex.append(f'{k}={v}')
    return dict(f=os.path.basename(f)[:-6], name=name, kind=KIND.get(g('weaponType'), g('weaponType')), move=g('moveType'), cyc=cyc, rng=num(g('attackRange')), spd=num(g('projectileSpeed')), burst=int(num(g('burstCount')) or 1), rad=num(g('slashRadius')),
                kb=num(g('hitKnockback')), blk=num(g('blockMultiplier')), slash=g('slashCount'), pw=[L('attackPower', i) for i in range(len(lvs))], ref=L('attackReferenceRate', 0), crit=L('criticalRate', 0), tgt=L('maxTargetCount', 0), dfp=L('defensePower', 0), ex=ex, desc=desc.replace('\n', ' / '))
if __name__ == '__main__':
    for c in sys.argv[1:] or ['0', '1']:
        print(f'\n## {c} 章\n| 武器 | 種 | 間隔 秒 | 射程 | Lv1 攻撃力 | 参照率 | 1 回の弾・振り | 参照率/秒 | 会心 | 体数 | 押し | 守り | 特徴の値 | 説明 |\n|---|---|---|---|---|---|---|---|---|---|---|---|---|')
        for f in sorted(glob.glob(os.path.join(R, f'Resources/WeaponData/Chapter{c}/P*.asset'))):
            r = row(f); n = r['burst']
            n = r['burst'] if r['move'] == '0' else max(1, int(num(r['slash'])))
            print(f"| {r['name']}（{r['f']}） | {r['kind']}・{'遠' if r['move'] == '0' else '近'} | {r['cyc']:.2f} | {r['rng']:g} | {r['pw'][0]:g} | {r['ref']:g} | {n} | {r['ref'] * n / max(.01, r['cyc']):.3f} | {r['crit']:g} | {r['tgt']:g} | {r['kb']:g} | {r['blk']:g} | {' '.join(r['ex'])} 半径{r['rad']:g} | {r['desc']} |")
