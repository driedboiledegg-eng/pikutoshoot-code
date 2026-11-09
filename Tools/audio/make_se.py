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
LOUD_RAPID, LOUD_OFTEN, LOUD_NORMAL, LOUD_BIG = -19, -17, -14, -11   # RAPID：振る・撃つ・当たる（何本もの武器で重なる）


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


def dum(f0, f1, d, tau, drv=2.0, curve=3.0):
    """音程のある重いドッ。低い基音に、歪みで倍音を足す（スマホのスピーカーでも重さが聞こえるように）"""
    n = n_of(d)
    x = sine(glide(f0, f1, d, curve), d) * env_exp(n, tau) * env_ad(n, 0.0015, 0.3)
    return drive(x, drv)


def soft(x, fc=3000):
    """高い音を落として耳に刺さらないようにする（たくさん重なっても疲れない）"""
    return lp(x, fc, 4)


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
# 2026-11-09 作り直し：武器を何本も持つので、振る・撃つ・当たる音はたくさん重なる。
# 現実の音に寄せず「重くて聞きやすい」音にする：高いシャー（ノイズ）を入れない・中低音の音程で重さ・短く切る
@se('melee_swing', LOUD_RAPID)
def melee_swing():
    """振る：シュバッ（鋭く立ち上がって一気に抜ける風切り。爽快感。4kHz より上は入れない）"""
    d = 0.12
    n = n_of(d)
    e = env_ad(n, 0.012, 3.5)                                   # すっと入って、すぐ抜ける
    cut = sweep_bp(noise(d), glide(900, 2600, d, 0.5), 2.2) * e   # 上がっていく風切り＝振り抜いた感じ
    body = sweep_bp(pink(d), glide(300, 900, d, 0.6), 1.2) * e * 0.8
    thud = dum(180, 110, d, 0.025, drv=1.5) * 0.25               # 手応えの重さを少しだけ
    return lp(fade(cut + body + thud, 0.003, 0.015), 4000, 4)


@se('ranged_shot', LOUD_RAPID)
def ranged_shot():
    """撃つ：トゥンッ（音程が素早く下がる弾き。四角い波で芯がある）"""
    d = 0.1
    f = glide(760, 230, d, 5)
    tone = sweep_lp(square(f, d, k=6), glide(2600, 700, d, 2), 1.0) * env_exp(n_of(d), 0.03) * 0.7
    body = dum(300, 150, d, 0.02, drv=1.6) * 0.5
    return soft(fade(tone + body, 0.0008, 0.015), 3000)


@se('throw', LOUD_OFTEN)
def throw():
    """投げる：フォッフォッ（回る武器が2回風を切る。リズムで聞き分ける）"""
    d = 0.22
    w = sweep_bp(pink(d), glide(180, 480, d, 0.7), 1.3)
    spin = np.clip(np.sin(2 * np.pi * phase(glide(13, 10, d), n_of(d)) - 0.3), 0, 1) ** 1.5
    tone = sine(glide(170, 130, d), d) * spin * 0.35
    return soft(fade((w * spin + tone) * env_ad(n_of(d), 0.01, 0.8), 0.004, 0.03), 2200)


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


@se('block', LOUD_OFTEN)
def block():
    """防ぐ：ゴワァン（低い金属がうなりながら少し響く。当たる音より長い）"""
    d = 0.3
    t = t_of(d)
    ring = (np.sin(2 * np.pi * 330 * t) + np.sin(2 * np.pi * 337 * t)) * np.exp(-t / 0.09) * 0.4   # 2つの近い音で揺れる
    m = modal(330, METAL[:4], [0.08, 0.05, 0.03, 0.02], d, amps=[0, 0.6, 0.35, 0.2]) * 0.6
    body = dum(200, 120, d, 0.03, drv=2.2)
    return soft(fade(body + ring + m, 0.001, 0.05), 2900)


@se('bullet_fall', LOUD_OFTEN-4)
def bullet_fall():
    """はじかれた弾が落ちる：コッ、コ、コ（中が空いた木の音で、跳ねて止まる）"""
    def tick(f, a):
        n = n_of(0.07)
        tone = sine(f, 0.07) * env_exp(n, 0.018) + sine(f * 2.3, 0.07) * env_exp(n, 0.008) * 0.4
        return drive(tone, 1.4) * a
    return soft(fade(mix(tick(470, 1.0), (0.09, tick(485, 0.5)), (0.15, tick(478, 0.25)), (0.19, tick(490, 0.12)), length=0.26)), 3000)


# ━━━━━━━━━━ 当たる・倒す ━━━━━━━━━━
@se('enemy_hit', LOUD_OFTEN)
def enemy_hit():
    """当たる：コッ（木琴のような音程のある短い音 ＋ 下に重さのドッ。分かりやすく気持ちよく、高すぎない）"""
    d = 0.11
    n = n_of(d)
    f = 880 * (1 + 0.12 * env_exp(n, 0.004))                      # 当たった瞬間だけ少し高い
    tone = sine(f, d) * env_exp(n, 0.035) + sine(f * 3.93, d) * env_exp(n, 0.008) * 0.35   # 木琴の倍音
    tone = drive(tone, 1.3) * 0.8
    thud = dum(210, 85, d, 0.025, drv=2.2) * 0.75
    tick = bp(noise(0.01), 900, 2800) * env_exp(n_of(0.01), 0.002) * 0.5   # 当たった瞬間の輪郭
    return lp(fade(mix(tone, thud, tick, length=d), 0.0005, 0.02), 3800, 4)


@se('enemy_hit_crit', LOUD_OFTEN)
def enemy_hit_crit():
    """会心：ドガッ（二段。先に鋭いガッ、すぐあとに低いドン ＋ 少し響く）"""
    d = 0.26
    crack = (modal(620, METAL[:3], [0.03, 0.02, 0.012], 0.08, amps=[1, 0.6, 0.4]) + bp(noise(0.08), 700, 2500) * env_exp(n_of(0.08), 0.008)) * 0.7
    boom = dum(150, 48, 0.22, 0.07, drv=3.0) * 1.0
    out = mix(drive(crack, 1.8), (0.028, boom), length=d)
    return fade(reverb(soft(out, 2800), 0.25, 0.14, damp=2500), 0.0008, 0.04)


@se('enemy_death', LOUD_OFTEN)
def enemy_death():
    """敵が倒れる：ボフゥ…（やわらかく崩れて、音程が下がって消える）"""
    d = 0.32
    poof = bp(pink(d), 150, 1100) * env_ad(n_of(d), 0.006, 2.5) * 1.0
    f = glide(330, 110, d, 1.4)
    fall = sweep_lp(square(f, d, k=5), glide(1400, 300, d), 0.9) * env_ad(n_of(d), 0.02, 1.6) * 0.35   # 下がっていく音で「消えた」と分かる
    body = dum(130, 60, d, 0.06, drv=1.8) * 0.6
    return soft(fade(poof + fall + body, 0.002, 0.05), 2000)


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
