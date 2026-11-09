# 効果音を作る（2026-11-09・シリアスなファンタジー向け。録音素材なし）
#   python3 Tools/audio/make_se.py            … 全部を Assets/Resources/Audio/SE に .wav で書き出す
#   python3 Tools/audio/make_se.py block gold … 名前を指定した物だけ
#   python3 Tools/audio/make_se.py --out <フォルダ>  … 別の場所へ（聞き比べ用）
# 音の名前と鳴る場面は docs/SOUND_LIST.md、作り方の方針は docs/AUDIO_PLAN.md
import os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from sfxlib import *
import sfxlib

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Audio', 'SE')

RECIPES = {}   # 名前 → (作る関数, 大きさ)
# 大きさ：一番大きい 50ミリ秒の平均（dB）。よく鳴る音は小さく、たまの出来事は大きく
LOUD_OFTEN, LOUD_NORMAL, LOUD_BIG = -17, -14, -11


def se(name, loud=LOUD_NORMAL):
    def deco(f):
        RECIPES[name] = (f, loud)
        return f
    return deco


# ━━━━━━━━━━ 部品 ━━━━━━━━━━
def whoosh(d, f0, f1, f2, q=1.6, peak=0.45, color='white'):
    """風切り：中心の高さが f0→f1→f2 と動く"""
    n = n_of(d)
    src = noise(d) if color == 'white' else pink(d)
    t = np.linspace(0, 1, n)
    fc = np.where(t < peak, f0 + (f1 - f0) * (t / peak), f1 + (f2 - f1) * ((t - peak) / (1 - peak)))
    return sweep_bp(src, fc, q) * env_bell(n, peak, 1.6)


def thump(d, f0, f1, tau, curve=3.0):
    """低いドン（高さが下がる）"""
    n = n_of(d)
    return sine(glide(f0, f1, d, curve), d) * env_exp(n, tau) * env_ad(n, 0.001, 0.5)


def burst(d, lo, hi, tau, color='white'):
    """短いザッ（帯域を絞ったノイズ）"""
    src = noise(d) if color == 'white' else pink(d)
    return bp(src, lo, hi) * env_exp(n_of(d), tau)


def click(lo=2000, hi=9000, d=0.006):
    return burst(d, lo, hi, d / 3)


def shimmer(freqs, d, tau=0.5, step=0.0, partial=BELL[1:4]):
    """きらめき：鈴のような音を順に"""
    parts = []
    for i, f in enumerate(freqs):
        m = modal(f, partial, [tau, tau * 0.5, tau * 0.3], d - i * step, amps=[1, 0.35, 0.2])
        parts.append((i * step, m * env_ad(len(m), 0.004, 0.2)))
    return mix(*parts, length=d)


def note(name):
    """'A4' → 周波数"""
    names = {'C': -9, 'D': -7, 'E': -5, 'F': -4, 'G': -2, 'A': 0, 'B': 2}
    k = names[name[0]]; rest = name[1:]
    if rest.startswith('#'): k += 1; rest = rest[1:]
    elif rest.startswith('b'): k -= 1; rest = rest[1:]
    return 440.0 * 2 ** ((k + (int(rest) - 4) * 12) / 12)


# ━━━━━━━━━━ 武器 ━━━━━━━━━━
@se('melee_swing', LOUD_OFTEN)
def melee_swing():
    """剣の素振り：短く鋭いヒュッ"""
    a = whoosh(0.22, 700, 2600, 1100, q=1.8, peak=0.38)
    b = whoosh(0.22, 300, 900, 400, q=1.2, peak=0.42, color='pink') * 0.5
    return fade(a + b)


@se('ranged_shot', LOUD_OFTEN)
def ranged_shot():
    """弓：弦のビンッ ＋ 矢が飛ぶシュッ"""
    s = pluck(98, 0.25, damp=0.990, bright=0.35)
    s = lp(s, 2200) * env_exp(n_of(0.25), 0.07)
    tw = sine(glide(260, 180, 0.25, 2), 0.25) * env_exp(n_of(0.25), 0.04) * 0.4
    air = whoosh(0.2, 2500, 5000, 3000, q=2.2, peak=0.15) * 0.45
    return fade(mix(click(1500, 6000) * 0.6, s + tw, (0.01, air), length=0.26))


@se('throw', LOUD_OFTEN)
def throw():
    """投げる：回る重い武器のヒュンヒュン"""
    d = 0.34
    w = whoosh(d, 350, 1300, 600, q=1.3, peak=0.35)
    spin = 0.55 + 0.45 * np.sin(2 * np.pi * phase(glide(22, 14, d), n_of(d)))
    low = whoosh(d, 150, 400, 200, q=1.0, peak=0.3, color='pink') * 0.6
    return fade((w * spin + low))


@se('charge_full', LOUD_NORMAL)
def charge_full():
    """溜めが満タン：刃を構えるチャキッ ＋ 澄んだ響き"""
    c1 = modal(2400, BAR, [0.05, 0.03, 0.02, 0.01], 0.35) * 0.6
    c2 = modal(3300, BAR, [0.12, 0.08, 0.05, 0.03], 0.35)
    ring = sine(note('E6'), 0.35) * env_exp(n_of(0.35), 0.12) * 0.35
    out = mix(click(3000, 10000) * 0.8, c1, (0.045, click(3000, 10000) * 0.6), (0.045, c2), (0.045, ring), length=0.38)
    return fade(reverb(out, 0.3, 0.18), 0.001, 0.03)


@se('release', LOUD_BIG)
def release():
    """溜めて放つ：重い風切り ＋ 低い衝撃"""
    w = whoosh(0.4, 250, 1800, 500, q=1.4, peak=0.25)
    w2 = whoosh(0.4, 900, 4200, 1500, q=2.0, peak=0.22) * 0.5
    boom = thump(0.4, 140, 45, 0.12)
    out = mix(w + w2, (0.06, boom * 0.9), (0.06, burst(0.12, 100, 900, 0.04, 'pink') * 0.5), length=0.45)
    return fade(drive(reverb(out, 0.35, 0.15), 1.6), 0.001, 0.05)


@se('block', LOUD_NORMAL)
def block():
    """盾で防ぐ：金属のガキン（短く止まる）"""
    d = 0.3
    m = modal(470, METAL, [0.14, 0.09, 0.06, 0.04, 0.03, 0.02], d, detune=0.01)
    m2 = modal(1250, METAL, [0.06, 0.04, 0.03, 0.02], d) * 0.5
    hit = burst(0.05, 800, 7000, 0.008) * 1.2
    body = thump(d, 180, 90, 0.04) * 0.7
    return fade(drive(mix(hit, m + m2, body, length=d), 1.8), 0.0005, 0.04)


@se('bullet_fall', LOUD_OFTEN-3)
def bullet_fall():
    """はじかれた弾が床に落ちる：カラン、カン"""
    def tick(f, a):
        m = modal(f, WOOD + [8.1], [0.04, 0.02, 0.012, 0.008], 0.12, detune=0.03)
        return mix(click(1500, 6000, 0.004) * 0.5, m) * a
    return fade(mix(tick(1500, 1.0), (0.11, tick(1620, 0.55)), (0.18, tick(1580, 0.3)), (0.22, tick(1650, 0.15)), length=0.32))


# ━━━━━━━━━━ 当たる・倒す ━━━━━━━━━━
@se('enemy_hit', LOUD_OFTEN)
def enemy_hit():
    """当たる：ズバッ（何度も鳴るので短く、低音で重さ）"""
    d = 0.14
    slash = burst(d, 1200, 6500, 0.025) * 0.9
    body = thump(d, 170, 60, 0.04) * 0.6
    crunch = burst(d, 250, 1200, 0.018, 'pink') * 0.8
    return fade(drive(slash + body + crunch, 2.2), 0.0005, 0.02)


@se('enemy_hit_crit', LOUD_NORMAL)
def enemy_hit_crit():
    """会心：重いズバァッ ＋ 刃の残響"""
    d = 0.32
    slash = burst(d, 1000, 8000, 0.045) * 1.0
    slash2 = whoosh(0.12, 6000, 2500, 1500, q=1.5, peak=0.1) * 0.6
    body = thump(d, 150, 40, 0.08) * 1.2
    crunch = burst(d, 200, 1500, 0.035, 'pink') * 0.9
    ring = modal(1900, BAR, [0.2, 0.12, 0.07, 0.04], d) * 0.25
    out = mix(slash + body + crunch, slash2, (0.01, ring), length=d)
    return fade(reverb(drive(out, 2.5), 0.4, 0.2), 0.0005, 0.05)


@se('enemy_death', LOUD_NORMAL)
def enemy_death():
    """敵が倒れる：ドサッ（体が床に落ちる ＋ 装備がこすれる）"""
    fall = thump(0.35, 160, 60, 0.09) * 0.9
    dust = bp(pink(0.35), 180, 2200) * env_exp(n_of(0.35), 0.08) * 1.6
    rustle = bp(noise(0.25), 1500, 5000) * env_bell(n_of(0.25), 0.2, 1.5) * 0.25
    clank = modal(900, METAL, [0.05, 0.03, 0.02, 0.01], 0.12) * 0.25
    out = mix(rustle, (0.06, fall + dust), (0.09, clank), (0.2, thump(0.2, 80, 50, 0.05) * 0.4), length=0.5)
    return fade(reverb(drive(out, 1.5), 0.35, 0.12), 0.002, 0.06)


@se('enemy_windup', LOUD_OFTEN)
def enemy_windup():
    """武器を持たない敵がためる：低いうなり声"""
    d = 0.34
    f = glide(80, 105, d, 0.6) * (1 + 0.03 * np.sin(2 * np.pi * 7 * t_of(d)))
    v = saw(f, d)
    rough = 0.7 + 0.3 * lp(noise(d), 60) / 0.05
    v = v * np.clip(rough, 0.2, 1.4)
    v = bp(v, 150, 1400) + bp(noise(d), 300, 1200) * 0.25
    return fade(drive(v * env_bell(n_of(d), 0.65, 1.2), 2.0), 0.01, 0.04)


# ━━━━━━━━━━ プレイヤー ━━━━━━━━━━
@se('player_hurt', LOUD_BIG)
def player_hurt():
    """ダメージ：鈍く重いドスッ"""
    d = 0.24
    body = thump(d, 190, 70, 0.07) * 1.0
    body2 = drive(thump(d, 380, 140, 0.04), 3) * 0.35   # スマホでも聞こえる高さの芯
    smack = burst(d, 350, 2500, 0.025, 'pink') * 1.4
    crack = burst(0.03, 2000, 6000, 0.006) * 0.5
    return fade(drive(body + body2 + smack + pad(crack, n_of(d)), 2.8), 0.0005, 0.03)


@se('player_heal', LOUD_NORMAL)
def player_heal():
    """回復：上がっていく柔らかいきらめき"""
    d = 0.75
    notes = [note(n) for n in ('D5', 'A5', 'D6', 'F#6')]
    s = shimmer(notes, d, tau=0.35, step=0.07)
    pad_ = (sine(note('D4'), d) + 0.5 * sine(note('A4'), d)) * env_bell(n_of(d), 0.3, 1.5) * 0.15
    air = hp(pink(d), 3000) * env_bell(n_of(d), 0.35, 2) * 0.08
    return fade(reverb(s + pad_ + air, 0.8, 0.35, damp=7000), 0.005, 0.1)


@se('player_death', LOUD_BIG)
def player_death():
    """倒れた（コアが砕ける）：ひび → 砕ける → 欠片が散る → 低い余韻"""
    d = 1.6
    parts = []
    crack = burst(0.06, 1500, 9000, 0.01) * 0.8
    parts.append((0.0, crack))
    parts.append((0.0, modal(2100, GLASS, [0.15, 0.08, 0.05, 0.03], 0.3) * 0.3))
    shatter = burst(0.4, 2500, 12000, 0.09) * 1.0
    parts.append((0.14, shatter))
    parts.append((0.14, thump(0.8, 90, 30, 0.25) * 1.2))
    for _ in range(26):
        t0 = 0.15 + rng.exponential(0.18)
        if t0 > 1.2: continue
        f = rng.uniform(2500, 7000)
        a = rng.uniform(0.08, 0.3) * np.exp(-(t0 - 0.15) * 2)
        parts.append((t0, modal(f, GLASS, [0.08, 0.05, 0.03, 0.02], 0.2) * a))
    low = (sine(note('D2'), d) + 0.5 * sine(note('A2'), d)) * env_bell(n_of(d), 0.15, 1.5) * 0.3
    parts.append((0.14, low))
    out = mix(*parts, length=d)
    return fade(reverb(out, 1.2, 0.3), 0.001, 0.2)


# ━━━━━━━━━━ スキル ━━━━━━━━━━
@se('skill_cast', LOUD_NORMAL)
def skill_cast():
    """スキルを使う：魔法陣が広がる（上がる光 ＋ 和音）"""
    d = 0.6
    rise = sweep_bp(noise(d), glide(400, 5000, d, 0.5), 3.0) * env_bell(n_of(d), 0.5, 1.2) * 0.6
    chord = sum(sine(note(n) * (1 + rng.uniform(-0.002, 0.002)), d) for n in ('A4', 'E5', 'A5', 'C#6'))
    trem = 0.75 + 0.25 * np.sin(2 * np.pi * 11 * t_of(d))
    chord = chord * trem * env_ad(n_of(d), 0.12, 1.5) * 0.18
    ping = modal(note('A6'), BELL[1:4], [0.3, 0.15, 0.1], d, amps=[1, 0.3, 0.2]) * 0.25
    out = mix(rise, chord, (0.18, ping), length=d)
    return fade(reverb(out, 0.7, 0.3, damp=6000), 0.005, 0.1)


@se('skill_auto', LOUD_OFTEN-2)
def skill_auto():
    """自動のスキル：小さなキラッ（邪魔にならないように控えめ）"""
    d = 0.4
    s = shimmer([note('E6'), note('B6')], d, tau=0.18, step=0.05)
    return fade(reverb(s, 0.4, 0.25, damp=8000), 0.002, 0.08)


@se('skill_charge', LOUD_NORMAL-2)
def skill_charge():
    """スキルのため：力がたまっていく上昇音"""
    d = 0.55
    f = glide(110, 330, d, 0.7)
    tone = sweep_lp(saw(f, d) + saw(f * 1.005, d), glide(300, 3500, d, 0.8), 1.4) * 0.5
    air = sweep_bp(noise(d), glide(800, 6000, d, 0.7), 2.5) * 0.35
    out = (tone + air) * np.linspace(0.1, 1, n_of(d)) ** 1.5
    return fade(out, 0.02, 0.03)


@se('skill_release', LOUD_NORMAL)
def skill_release():
    """スキルを放つ：たまった力がはじける"""
    d = 0.4
    blast = sweep_bp(noise(d), glide(4000, 500, d, 2.0), 1.2) * env_exp(n_of(d), 0.09)
    boom = thump(d, 160, 50, 0.1) * 0.9
    tone = sine(note('E5'), d) * env_exp(n_of(d), 0.08) * 0.2 + sine(note('B5'), d) * env_exp(n_of(d), 0.06) * 0.15
    return fade(reverb(drive(blast + boom + tone, 1.8), 0.5, 0.22), 0.0005, 0.06)


@se('enemy_skill', LOUD_NORMAL)
def enemy_skill():
    """敵がスキルを使う：暗く沈む響き（味方のスキルと聞き分けられるように短調・下がる）"""
    d = 0.6
    f = glide(220, 147, d, 0.8)
    drone = sweep_lp(saw(f, d) + saw(f * 1.19, d) * 0.7 + saw(f * 0.5, d) * 0.6, glide(2500, 500, d, 1.0), 1.2)
    drone = drone * env_ad(n_of(d), 0.05, 1.3) * 0.45
    swell = sweep_bp(pink(d), glide(3000, 300, d, 1.0), 2.0) * env_bell(n_of(d), 0.15, 1.2) * 0.5
    return fade(reverb(drone + swell, 0.6, 0.3, damp=3000), 0.01, 0.1)


# ━━━━━━━━━━ 書き出し ━━━━━━━━━━
def build(name, out_dir):
    f, loud = RECIPES[name]
    sfxlib.seed(sum(map(ord, name)) * 7919)   # 名前ごとに決まった乱数（作り直しても同じ音）
    x = f()
    x = hp(x, 50)   # スピーカーで出ない低すぎる音は切る
    x = trim_silence(normalize(x, 0))
    x = x * 10 ** ((loud - loudness(x)) / 20)
    x = limit(x, -1.0)
    path = os.path.join(out_dir, name + '.wav')
    write_wav(path, x)
    if out_dir == OUT: write_meta(path)
    pk = 20 * np.log10(np.abs(x).max() + 1e-9)
    print(f'{name:16s} {len(x) / SR:5.2f}秒  大きさ {loudness(x):5.1f}dB（目標 {loud}）  ピーク {pk:5.1f}dB  {os.path.getsize(path) // 1024}KB')


def main():
    args = sys.argv[1:]
    out_dir = OUT
    if '--out' in args:
        i = args.index('--out'); out_dir = args[i + 1]; del args[i:i + 2]
    os.makedirs(out_dir, exist_ok=True)
    names = args or list(RECIPES)
    for n in names:
        if n not in RECIPES: print('知らない名前:', n); continue
        build(n, out_dir)


if __name__ == '__main__':
    main()
