# docs/WEAPON_128_TALLY.md（128本の武器の台帳）を読んで、ROLES.xlsx 用の表にする（2026-11-09）。
#   武器の表はこの台帳が元（ここに書き足さず、台帳を直して build_roles_plan.py を実行する）
import re, os

TALLY = os.path.join(os.path.dirname(__file__), '..', '..', 'docs', 'WEAPON_128_TALLY.md')

# 台帳の出どころと実際に持たせた敵が違う物（敵の絵が無い等。Assets/Editor/ChapterNSetupMenu.cs が実際）
HOLDER_OVERRIDE = {
    '嵐羽の爪': '嵐を呼ぶ大鷲（竜の民の祈り手は絵が無く未作成）',
    '星屑の礫': '精霊の呼び手（星屑の精霊は未作成）',
    '流星の魔導書': '暴走の研究員（流星の精霊は未作成）',
    '月輪の魔盾': '癒しの精霊（月の精霊は未作成）',
    '土星の血環': '褐羽', '太陽の血爪': '白陽',
    '血星の護符': '術の精霊', '月蝕の短剣': '血の術の精霊',
    '岩壁の護符': '血の司祭',
    '英雄の血槍': '英霊の将軍（4ステージ）', '英霊の血輪': '英傑のエルフ（12ステージ）', '賢聖の血典': '大戦の大魔導士（8ステージ）',
    '不滅の血盾': '豪傑のドワーフ（12ステージ）', '救世の血剣': '勇者の英霊（12ステージ）',
    '天翔の風槍': '勇者の村の見張り役（槍）', '大地の守護盾': '精霊の守り手', '血盟の聖典': '精霊', '血盟の聖弓': '勇者の村の見張り役（弓）',
    '聖樹の木剣': '勇者の子孫（第2形態。倒すと手に入る）',
    '星光の魔杖': '持ち手なし（星輝の精霊ルミエルの絵ができてから）', '月影の魔盾': '持ち手なし（月影の精霊セレネアの絵ができてから）',
}

def _cells(line):
    return [x.strip() for x in line.strip().strip('|').split('|')]

def load():
    L = open(TALLY, encoding='utf-8').read().split('\n')
    def idx(prefix):
        for i, l in enumerate(L):
            if l.startswith(prefix): return i
        raise KeyError(prefix)
    a, b = idx('## 章ごとの記録'), idx('## 使った数')
    rows = []; ch = None
    for l in L[a:b]:
        m = re.match(r'### (\d+)章', l)
        if m: ch = int(m.group(1)); continue
        if ch and l.startswith('| ') and not l.startswith('| 武器') and not l.startswith('|---'):
            c = _cells(l)
            if len(c) >= 6: rows.append(dict(ch=ch, name=c[0].replace('（仮）', ''), holder=c[1], el=c[2], dist=c[3], ad=c[4], erase=c[5]))
    a, b = idx('## 属性・距離・攻防ごとの一覧'), idx('## 今ある武器との突き合わせ')
    sec = None; pers = {}
    for l in L[a:b]:
        m = re.match(r'### (.+?)（', l)
        if m: sec = m.group(1); continue
        if sec and re.match(r'\| \d+ \|', l):
            c = _cells(l); pers[c[1]] = c[4] if '防御' in sec else c[3]
    a, b = idx('## 今ある武器との突き合わせ'), idx('## 作業の順番')
    rename = {}; retired = []
    for l in L[a:b]:
        if re.match(r'\| [^—|]', l) and '今ある武器' not in l and not l.startswith('| 章'):
            c = _cells(l)
            if len(c) >= 3 and c[0] != '—':
                old = re.sub(r'（.*?）', '', c[0])
                if c[1].startswith('やめる'): retired.append(old)
                elif c[2] != '—': rename[old] = re.sub(r'^\d+章 ', '', c[2])
    for r in rows:
        r['pers'] = pers.get(r['name'], '')
        r['actual'] = HOLDER_OVERRIDE.get(r['name'], r['holder'])
    assert len(rows) == 128, len(rows)
    return rows, rename, retired

if __name__ == '__main__':
    rows, rename, retired = load()
    print(len(rows), len(rename), len(retired))
