# 効果音を作る（2026-11-09・シリアスなファンタジー向け。録音素材なし）
# 作り方：波を直接鳴らさず、ノイズで「響く物」（木・金属・水晶・体・石）を叩く・こすって鳴らす。風は乱れ、最後に小さな部屋の響き（sfxlib の「自然な音の部品」）
#   python3 Tools/audio/make_se.py            … まだファイルが無い音だけを Assets/Resources/Audio/SE に .wav で書き出す
#   python3 Tools/audio/make_se.py --all      … 全部作り直す（2026-11-09 より前に作った音は、乱数の直しで少し変わる）
#   python3 Tools/audio/make_se.py block gold … 名前を指定した物だけ
#   python3 Tools/audio/make_se.py --out <フォルダ>  … 別の場所へ（聞き比べ用）
# 音の名前と鳴る場面は docs/SOUND_LIST.md、作り方の方針は docs/AUDIO_PLAN.md
import os, sys
import numpy as np
from scipy.signal import lfilter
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
def nz(x):
    """混ぜる前に大きさを 1 に揃える"""
    return x / (np.abs(x).max() + 1e-9)


def hit_obj(d, f0, tau, mat, hard=0.6):
    """物を1回叩いた音"""
    return nz(resonate(pad(strike(hard), n_of(d)), f0, tau, mat))


def soft(x, fc=3500):
    """高い音を落として耳に刺さらないようにする（たくさん重なっても疲れない）"""
    return lp(x, fc, 4)


def note(name):
    """'A4' → 周波数"""
    names = {'C': -9, 'D': -7, 'E': -5, 'F': -4, 'G': -2, 'A': 0, 'B': 2}
    k = names[name[0]]; rest = name[1:]
    if rest.startswith('#'): k += 1; rest = rest[1:]
    elif rest.startswith('b'): k -= 1; rest = rest[1:]
    return 440.0 * 2 ** ((k + (int(rest) - 4) * 12) / 12)


def chimes(freqs, d, gap=0.06, tau=0.35, mat='crystal', hard=0.7, spread=0.3):
    """水晶を順に鳴らす（間合いと強さを少しずつ不規則に）"""
    parts, t = [], 0.0
    for i, f in enumerate(freqs):
        a = rng.uniform(1 - spread, 1)
        parts.append((t, hit_obj(d - t, f, tau, mat, hard) * a))
        t += gap * rng.uniform(0.75, 1.25)
    return mix(*parts, length=d)


def wind_swell(d, f0, f1, q=2.0, peak=0.6):
    """ふくらむ風（魔力が集まる・流れる）"""
    return nz(swish(d, f0, f1, q, peak, 0.6))


# ━━━━━━━━━━ 武器（よく重なるので、重く・短く・高すぎない）━━━━━━━━━━
@se('melee_swing', LOUD_RAPID)
def melee_swing():
    """振る：シュッ（乱れのある風切りに、刃がかすかに鳴る。魔力で動く武器の手応え）"""
    d = 0.16
    air = nz(swish(d, 450, 1800, 1.4, 0.35, 0.6))
    low = nz(swish(d, 180, 500, 1.0, 0.35, 0.5))
    blade = nz(resonate(air * 0.3, note('E5'), 0.08, 'metal', 0.02)) * 0.18   # 風で刃が鳴る
    return soft(room(fade(air + low * 0.7 + blade, 0.004, 0.03), 0.08), 3800)


@se('ranged_shot', LOUD_RAPID)
def ranged_shot():
    """撃つ：トッ（弦が弾けて、木の弓が鳴る。こもった軽い音）"""
    d = 0.14
    string = nz(lp(pluck(130, d, damp=0.985, bright=0.3), 1800)) * env_exp(n_of(d), 0.04)
    wood = hit_obj(d, 240, 0.03, 'wood', 0.5)
    air = nz(swish(0.1, 700, 1500, 1.5, 0.2, 0.5))
    return soft(room(fade(mix(wood * 0.8, string * 0.7, (0.008, air * 0.35), length=d), 0.001, 0.02), 0.08), 3200)


@se('throw', LOUD_OFTEN)
def throw():
    """投げる：フォッフォッ（回る武器が風を切る。乱れのある2回のリズム）"""
    d = 0.24
    n = n_of(d)
    w = nz(swish(d, 200, 600, 1.2, 0.4, 0.4))
    spin = np.clip(np.sin(2 * np.pi * phase(12 * (1 + 0.05 * rng.standard_normal()), n) - 0.4), 0, 1) ** 1.3
    return soft(room(fade(w * (0.25 + spin) * env_ad(n, 0.01, 0.8), 0.004, 0.03), 0.08), 2600)


@se('charge_full', LOUD_NORMAL)
def charge_full():
    """溜めが満タン：チャキッ（金具が噛み合う2つの音 ＋ 刃が澄んで鳴る）"""
    d = 0.5
    c1 = hit_obj(0.1, 800, 0.012, 'metal', 0.6)   # 2026-11-13 金具の音を低く柔らかく
    c2 = hit_obj(d, 650, 0.05, 'metal', 0.6)
    ring = hit_obj(d, note('E4'), 0.25, 'crystal', 0.35) * 0.4   # 2026-11-13 1オクターブ下・柔らかく（耳に刺さらない）
    return soft(room(fade(mix(c1 * 0.7, (0.05, c2), (0.05, ring), length=d), 0.001, 0.05), 0.12), 4500)


@se('release', LOUD_BIG)
def release():
    """溜めて放つ：ズォッ（重い風が一気に抜ける ＋ 地面が鳴る）"""
    d = 0.5
    air = nz(swish(d, 200, 1400, 1.1, 0.25, 0.7))
    air2 = nz(swish(d, 600, 2600, 1.6, 0.22, 0.6)) * 0.4
    boom = nz(body_thump(0.4, 75, 0.12, 0.2))
    return soft(room(fade(mix(air + air2, (0.05, boom * 0.9), length=d), 0.002, 0.05), 0.12), 4500)


@se('block', LOUD_OFTEN)
def block():
    """防ぐ：ゴンッ（金属の盾を叩く。木の裏板で響きが止まる）"""
    d = 0.3
    plate = hit_obj(d, 310, 0.09, 'metal', 0.7)
    back = hit_obj(d, 160, 0.03, 'wood', 0.4)
    return soft(room(fade(plate * 0.7 + back, 0.001, 0.05), 0.1), 3200)


@se('bullet_fall', LOUD_OFTEN-4)
def bullet_fall():
    """はじかれた弾が落ちる：コッ、コ、コ（小さな木が跳ねて止まる。間隔と強さが自然に縮む）"""
    d = 0.4
    parts, t, gap, a = [], 0.0, 0.11, 1.0
    for _ in range(5):
        parts.append((t, hit_obj(0.08, 470 * rng.uniform(0.97, 1.03), 0.02, 'hollow', 0.6) * a))
        t += gap; gap *= 0.68; a *= 0.55
    return soft(room(fade(mix(*parts, length=d)), 0.06), 3200)


# ━━━━━━━━━━ 当たる・倒す ━━━━━━━━━━
@se('enemy_hit', LOUD_OFTEN)
def enemy_hit():
    """当たる：コッ（堅い木を叩いたような音程のある音 ＋ 下に重さ。分かりやすく気持ちよく、高すぎない）"""
    d = 0.14
    knock = hit_obj(d, 880, 0.04, 'wood', 0.75)
    thud = nz(body_thump(d, 120, 0.035, 0.4))
    return soft(room(fade(knock * 0.8 + thud * 0.7, 0.0005, 0.02), 0.07), 3800)


@se('enemy_hit_crit', LOUD_OFTEN)
def enemy_hit_crit():
    """会心：ガコッ（同じ木の音を強く深く ＋ 低い重さ ＋ 少し響く。ふつうの当たりの強い版）"""
    d = 0.3
    knock = hit_obj(d, 660, 0.07, 'wood', 0.9)
    knock2 = hit_obj(d, 880, 0.03, 'wood', 0.8) * 0.5
    thud = nz(body_thump(d, 85, 0.07, 0.3))
    return soft(room(fade(mix(knock2, (0.012, knock), thud * 0.9, length=d), 0.0005, 0.04), 0.14, 0.3), 3800)


@se('enemy_death', LOUD_OFTEN)
def enemy_death():
    """敵が倒れる：ドサッ（体が地面に落ちる ＋ 布と土がこすれる）"""
    d = 0.4
    fall = nz(body_thump(0.3, 90, 0.07, 0.2))
    dirt = nz(swish(0.3, 300, 900, 0.9, 0.15, 0.8))
    settle = nz(body_thump(0.15, 120, 0.03, 0.3)) * 0.35
    return soft(room(fade(mix((0.0, dirt * 0.6), (0.02, fall), (0.15, settle), length=d), 0.002, 0.05), 0.1), 2600)


@se('enemy_windup', LOUD_OFTEN)
def enemy_windup():
    """武器を持たない敵がためる：グルル（揺れる声帯の低いうなり）"""
    d = 0.4
    f = 85 * (1 + 0.15 * np.linspace(0, 1, n_of(d))) * turb(n_of(d), 8, 0.1)
    v = pulses(f, d, 0.06, 0.4) * turb(n_of(d), 25, 0.8)               # ざらついた揺れ
    v = formant(v, [450, 1000, 2300], [200, 300, 400], [1, 0.6, 0.2]) + bp(noise(d), 300, 1500) * 0.03
    return soft(room(fade(nz(v) * env_bell(n_of(d), 0.65, 1.2), 0.01, 0.04), 0.1), 3000)


# ━━━━━━━━━━ プレイヤー（クリスタルのコア）━━━━━━━━━━
@se('player_hurt', LOUD_BIG)
def player_hurt():
    """ダメージ：ガツッ（コアの水晶に重く当たる。鈍い衝撃 ＋ 水晶がきしむ）"""
    d = 0.3
    thud = nz(body_thump(d, 95, 0.06, 0.4))
    crack = hit_obj(d, 1250, 0.05, 'crystal', 0.8) * 0.35
    stone = hit_obj(d, 240, 0.03, 'stone', 0.6) * 0.6
    return soft(room(fade(thud + stone + crack, 0.0005, 0.04), 0.1), 4000)


@se('player_heal', LOUD_NORMAL)
def player_heal():
    """回復：上がっていく水晶の音色（やわらかく叩く）＋ やさしい風"""
    d = 1.0
    c = chimes([note(n) for n in ('D5', 'A5', 'D6', 'F#6')], d, 0.08, 0.4, 'crystal', 0.35)
    air = wind_swell(d, 600, 2500, 2.0, 0.35) * 0.15
    return room(fade(nz(c) + air, 0.005, 0.15), 0.2, 0.5)


def death_beats(crack_time=1.3):
    """コアの脈打ちが一番大きくなる時（PlayerDeathFx と同じ式：|sin(t × (7→22))|^6 の山）と、その強さ"""
    out = []
    ts = np.arange(0, crack_time, 1 / 2000)
    k = ts / crack_time
    b = np.abs(np.sin(ts * (7 + 15 * k))) ** 6
    for i in range(1, len(ts) - 1):
        if b[i] > 0.9 and b[i] >= b[i - 1] and b[i] > b[i + 1]:
            out.append((ts[i], 1 - k[i] * 0.5))
    return out


def shard_bounces(n=40, t0=1.3):
    """砕けたかけらが地面で跳ねる時と強さ（PlayerDeathFx.Fall と同じ動き：重力 9・跳ね返り 0.4・2回まで）"""
    ev = []
    for _ in range(n):
        x, y = rng.uniform(-0.3, 0.3), rng.uniform(-0.3, 0.3)
        d = np.hypot(x, y) + 1e-6
        vy = (y / d + rng.uniform(-0.4, 0.4)) * rng.uniform(1.2, 2.6) + 1.6
        ground, t, life, bounces = -0.45, 0.0, rng.uniform(1.4, 2.0), 0
        while t < life and bounces < 2:
            t += 1 / 120; vy -= 9 / 120; y += vy / 120
            if y < ground and vy < 0:
                ev.append((t0 + t, min(1.0, -vy / 4.5))); y = ground; vy = -vy * 0.4; bounces += 1
    return ev


@se('player_death', LOUD_BIG)
def player_death():
    """倒れた（PlayerDeathFx の演出に時間を合わせる）：とどめの一撃 → 1.3秒かけてコアの脈打ちが速くなり（鼓動と水晶のうなり）、ひびが増え、ガラスがきしんで高くなる → 一瞬静かになり → 1.3秒で砕ける → かけらが地面で跳ね、武器が落ちる"""
    d = 2.35
    crack = 1.3
    parts = []
    # とどめの一撃（画面が揺れる）
    parts.append((0.0, nz(body_thump(0.4, 90, 0.07, 0.5)) * 0.7))
    parts.append((0.0, hit_obj(0.3, 240, 0.03, 'stone', 0.6) * 0.5))
    parts.append((0.0, hit_obj(0.4, 1250, 0.08, 'crystal', 0.8) * 0.35))
    # 脈打ち：鼓動（低い体の音）＋ 水晶のうなり。だんだん速く、少し弱く
    for t0, a in death_beats(crack):
        if t0 > crack - 0.08: continue   # 砕ける直前は一瞬静かに（溜め）
        parts.append((t0, nz(body_thump(0.25, 65, 0.06, 0.25)) * 0.45 * a))
        hum = resonate(pad(lp(strike(0.2, 0.03), 900), n_of(0.3)), note('A3'), 0.12, 'crystal', 0.01)
        parts.append((t0, nz(hum) * 0.18 * a))
    # ひび：「ピキッ」がだんだん増える（GrowCracks と同じく、時間に比例して広がる）
    t = 0.15
    while t < crack - 0.07:
        k = t / crack
        parts.append((t, hit_obj(0.08, rng.uniform(2200, 4500), 0.015, 'crystal', 0.95) * rng.uniform(0.04, 0.1) * (0.4 + k)))
        t += rng.exponential(1 / (4 + 40 * k ** 1.5))
    # ガラスがきしむ：細い音が高く大きくなり、砕ける直前に一瞬止まる
    m = n_of(crack - 0.3)
    fc = 500 * (1800 / 500) ** (np.linspace(0, 1, m) ** 1.3)
    stress = sweep_bp(noise(crack - 0.3), fc, 9.0) * np.linspace(0, 1, m) ** 2 * turb(m, 18, 0.5)
    parts.append((0.25, fade(soft(nz(stress), 4000) * 0.22, 0.05, 0.02)))
    parts.append((0.0, nz(lp(pink(crack), 200, 4)) * np.linspace(0.3, 0.8, n_of(crack)) * 0.3))   # スローの間の低いうなり
    # 砕ける
    parts.append((crack, hit_obj(0.5, 1500, 0.08, 'crystal', 0.95) * 0.55))
    parts.append((crack, nz(lp(noise(0.5), 7000) * np.exp(-np.arange(n_of(0.5)) / SR / 0.07)) * 0.6))
    parts.append((crack, nz(body_thump(0.9, 58, 0.22, 0.3)) * 0.9))
    parts.append((crack, nz(swish(0.6, 2500, 300, 0.9, 0.05, 0.6)) * 0.3))
    # かけらが地面で跳ねる（コードと同じ動きで時間を出す）
    for t0, a in shard_bounces():
        if t0 < d - 0.1:
            parts.append((t0, hit_obj(0.15, rng.uniform(2500, 5000), 0.03, 'crystal', 0.9) * 0.12 * a))
    # 武器が落ちる（いつ落ちるかは持っている武器の位置で変わるので、だいたいの所に軽く）
    for t0 in (0.55, 0.68, 0.8):
        parts.append((t0 + rng.uniform(-0.04, 0.04), hit_obj(0.25, rng.uniform(150, 260), 0.04, rng.choice(['wood', 'metal']), 0.5) * 0.12))
    parts.append((crack, wind_swell(1.0, 400, 150, 1.5, 0.15) * 0.2))
    x = room(mix(*parts, length=d), 0.22, 0.6)[:n_of(d)]
    t = np.arange(len(x)) / SR
    return fade(x * np.clip((d - t) / 0.5, 0, 1), 0.001, 0.01)   # ゲームオーバーのジングル（2.4秒）の前に消える


# ━━━━━━━━━━ スキル（魔力：水晶の響きと流れる風）━━━━━━━━━━
@se('skill_cast', LOUD_NORMAL)
def skill_cast():
    """スキルを使う：魔法陣が広がる（風が渦を巻いて上がり、水晶の和音が鳴る）"""
    d = 0.9
    rise = wind_swell(d, 300, 3000, 2.5, 0.45)
    c = chimes([note(n) for n in ('A3', 'E4', 'A4', 'C#5')], d - 0.15, 0.035, 0.45, 'crystal', 0.35, 0.2)   # 2026-11-13 1オクターブ下・柔らかく
    return room(fade(mix(rise * 0.6, (0.15, nz(c) * 0.7), length=d), 0.01, 0.15), 0.2, 0.5)


@se('skill_auto', LOUD_OFTEN-2)
def skill_auto():
    """自動のスキル：小さく2回、水晶が鳴る（控えめ）"""
    d = 0.5
    c = chimes([note('E5'), note('B5')], d, 0.05, 0.18, 'crystal', 0.35)   # 2026-11-13 1オクターブ下・柔らかく
    return room(fade(nz(c), 0.002, 0.08), 0.18, 0.35)


@se('skill_charge', LOUD_NORMAL-2)
def skill_charge():
    """スキルのため：力がたまっていく（風が集まり、水晶がこすられて鳴り始める）"""
    d = 0.6
    n = n_of(d)
    air = wind_swell(d, 250, 1500, 3.0, 0.9)   # 2026-11-13 上がりきる高さを下げた
    rub = nz(resonate(noise(d) * turb(n, 30, 0.6) * 0.05, note('A3'), 0.3, 'crystal', 0.01))
    out = (air * 0.7 + rub * 0.5) * np.linspace(0.1, 1, n) ** 1.6
    return room(fade(out, 0.02, 0.03), 0.12)


@se('skill_release', LOUD_NORMAL)
def skill_release():
    """スキルを放つ：たまった力がはじける（水晶の強い一打 ＋ 風が吹き抜ける ＋ 地面が鳴る）"""
    d = 0.6
    burst_ = nz(swish(0.45, 1500, 300, 1.0, 0.08, 0.7))   # 2026-11-13 吹き抜ける風の高さを下げた
    c = hit_obj(d, note('E4'), 0.15, 'crystal', 0.6) * 0.5   # 2026-11-13 1オクターブ下・柔らかく
    boom = nz(body_thump(0.4, 80, 0.1, 0.3)) * 0.8
    return room(fade(mix(burst_, c, boom, length=d), 0.001, 0.08), 0.18, 0.4)


@se('enemy_skill', LOUD_NORMAL)
def enemy_skill():
    """敵がスキルを使う：低い風がうなって沈む（大きな洞の響き。味方の水晶の音と聞き分けられる）"""
    d = 0.8
    n = n_of(d)
    roar = nz(swish(d, 900, 180, 1.8, 0.2, 0.7))
    pipe = nz(resonate(pink(d) * turb(n, 15, 0.7) * 0.05, 73, 0.4, 'stone', 0.02)) * env_bell(n, 0.25, 1.3)
    return room(fade(roar * 0.7 + pipe * 0.8, 0.01, 0.12), 0.22, 0.6)


# ━━━━━━━━━━ 戦闘の流れ（Wave・ボス・クリア）━━━━━━━━━━
MEMBRANE = [(1.0, 1.0, 1.0), (1.59, 0.6, 0.5), (2.14, 0.45, 0.35), (2.65, 0.3, 0.22), (3.5, 0.2, 0.12)]   # 張った皮の響き方


def drop_resonate(x, f0, tau, drop=0.2, drop_t=0.06, modes=MEMBRANE):
    """叩いた直後は皮が張って高く、すぐ少し下がる響き（大きな太鼓の「ドゥン」）"""
    n = len(x); t = np.arange(n) / SR
    bend = 1 + drop * np.exp(-t / drop_t)
    out = np.zeros(n)
    for ratio, dk, amp in modes:
        f = f0 * ratio * bend * rng.uniform(0.99, 1.01)
        r = np.exp(-1 / (SR * tau * dk))
        c1 = 2 * r * np.cos(2 * np.pi * f / SR); c2 = -r * r
        y = np.zeros(n); y1 = y2 = 0.0
        for i in range(n):
            v = x[i] * (1 - r) + c1[i] * y1 + c2 * y2
            y[i] = v; y2 = y1; y1 = v
        out += y * amp
    return out


def drum(d, f0=56, hard=0.55, tau=0.42):
    """大きく重い太鼓：柔らかいばちで、太い胴が「ドゥン」と鳴る。低音を少し歪ませて倍音を作り、スマホでも重さが聞こえるように"""
    hit = pad(lp(strike(hard * 0.5, 0.03), 700 + 900 * hard), n_of(d))   # 柔らかいばち
    shell = nz(drop_resonate(hit, f0, tau, 0.18 + 0.1 * hard))
    shell = lp(drive(shell * 1.6, 3.0), 1600)
    thud = nz(body_thump(d, f0 * 2.6, 0.07, 0.35)) * 0.5   # 胴の木が鳴る
    slap = pad(nz(lp(strike(hard * 0.6, 0.01), 1200)), n_of(d)) * 0.08
    return nz(shell + thud + slap)


def horn(d, f, bright=0.6, att=0.18, lpf=900, dips=()):
    """なめらかな角笛：息の揺れを小さく・出だしをゆっくり・少しずらした2本を重ねる。f は配列でもよい（途中で高さを変える）
    dips：音を変える時に少しだけ息を弱める所（秒）。区切りがはっきりする"""
    n = n_of(d); t = np.arange(n) / SR
    env = env_adsr(n, att, 0.15, 0.85, d * 0.4)
    for t0 in dips:
        env = env * (1 - 0.25 * np.exp(-((t - t0) / 0.03) ** 2))
    env = lp(env, 12)   # 大きさの変わり目を丸める
    vib = 1 + 0.003 * np.sin(2 * np.pi * 4.5 * t) * np.clip(t / 0.4, 0, 1)
    scoop = 1 - 0.015 * np.exp(-t / 0.12)
    out = 0
    for det in (0.997, 1.003):
        src = pulses(f * det * vib * scoop, d, 0.0015, 0.008)
        src = sweep_lp(src, 200 + lpf * bright * env, 0.7)
        out = out + formant(src, (480, 1050, 2300), (260, 380, 600), (1.0, 0.45, 0.08)) + src * 0.4
    return nz(lp(out + bp(pink(d), 400, 1500) * 0.015, 2600, 4) * env)


def step_pitch(d, f0, f1, at, glide=0.07):
    """f0 で始まり、at 秒で f1 へなめらかに移る高さの線"""
    t = np.arange(n_of(d)) / SR
    k = 0.5 + 0.5 * np.tanh((t - at - glide / 2) / (glide / 4))
    return f0 * (f1 / f0) ** k


def wave_call(up):
    d = 1.45
    hit2 = 0.32   # 「ドドン」の強い方で角笛が上がる
    lo, hi = note('A2'), note('A2') * up
    h = (horn(1.2, step_pitch(1.2, lo, hi, hit2), dips=(hit2,))
         + horn(1.2, step_pitch(1.2, lo * 1.5, hi * 1.5, hit2), 0.55, 0.2, dips=(hit2,)) * 0.35)   # 5度上を重ねて厚く
    drums = mix((0.0, drum(0.8, 58, 0.45) * 0.7), (0.24, drum(0.8, 58, 0.6) * 0.55), (hit2, drum(1.0, 56, 0.75)), length=d)
    return room(fade(mix(drums * 0.8, (0.03, nz(h) * 0.85), length=d), 0.001, 0.25), 0.3, 0.6)


@se('wave_start', LOUD_NORMAL+1)
def wave_start():
    """Wave の開始：太鼓「ドン・ドドン」＋ なめらかな角笛が「ドドン」で5度上がる（出陣の合図）"""
    return wave_call(1.5)


def pitch_steps(d, freqs, times, glide=0.08):
    """freqs[0] で始まり、times[i] 秒で freqs[i+1] へなめらかに移る高さの線（何段でも）"""
    t = np.arange(n_of(d)) / SR
    lf = np.full(len(t), np.log(freqs[0]))
    for i, at in enumerate(times):
        k = 0.5 + 0.5 * np.tanh((t - at - glide / 2) / (glide / 4))
        lf += k * (np.log(freqs[i + 1]) - np.log(freqs[i]))
    return np.exp(lf)


def boss_call(steps):
    """ボスの登場：太鼓の連打で溜める → 大きな「ドン」で角笛 → 2回高さが変わる → 長い余韻"""
    d = 3.2
    roll_end = 0.62
    parts = []
    # 連打：だんだん速く・強く（ドロロロ…）
    t, gap = 0.0, 0.11
    while t < roll_end - 0.03:
        a = 0.15 + 0.45 * (t / roll_end) ** 1.5
        parts.append((t, drum(0.45, 60, 0.3 + 0.3 * t / roll_end, 0.2) * a * rng.uniform(0.85, 1.0)))
        t += gap * rng.uniform(0.9, 1.1); gap = max(0.045, gap * 0.9)
    s1, s2 = roll_end + 0.5, roll_end + 1.0   # 高さが変わる時
    parts.append((roll_end, drum(1.5, 48, 0.8, 0.6) * 1.1))   # 大きな「ドン」
    parts.append((roll_end + s1 - roll_end - 0.08, drum(0.8, 58, 0.6) * 0.55))
    parts.append((s1, drum(1.1, 52, 0.75, 0.5) * 0.85))
    parts.append((s2 - 0.08, drum(0.8, 58, 0.65) * 0.6))
    parts.append((s2, drum(1.6, 45, 0.85, 0.7) * 1.1))
    hd = d - roll_end - 0.05
    tt = (s1 - roll_end, s2 - roll_end)
    f = [note('A2') * r for r in steps]
    h = (horn(hd, pitch_steps(hd, f, tt), 0.7, 0.15, 1000, dips=tt)
         + horn(hd, pitch_steps(hd, [x * 1.5 for x in f], tt), 0.6, 0.18, 1000, dips=tt) * 0.3
         + horn(hd, np.full(n_of(hd), note('A1')), 0.5, 0.3, 600) * 0.45)   # 下で低い角笛が支える（重さ）
    h = h * np.clip(np.linspace(0.75, 1.15, len(h)), 0, None)   # 後ろほど強く
    parts.append((roll_end + 0.02, nz(h) * 0.9))
    return room(fade(mix(*parts, length=d), 0.002, 0.6), 0.35, 0.9)


@se('boss_appear', LOUD_BIG)
def boss_appear():
    """ボス・中ボスの登場：太鼓の連打で溜め →「ドン」で角笛 → ラ→ミ→ファと上がり、最後に半音ぶつかって張りつめる（wave_start の長い版）"""
    return boss_call((1.0, 1.5, 1.6))


@se('boss_death', LOUD_BIG)
def boss_death():
    """ボス・中ボスが倒れた：重い一撃で崩れ落ち（土ぼこり・石の欠片）、角笛が登場の時の張りつめた音（ファ）からミ→低いラへ下がって落ち着く"""
    d = 2.8
    parts = [(0.0, drum(1.4, 45, 0.9, 0.6) * 1.0),
             (0.0, nz(body_thump(0.8, 55, 0.12, 0.5)) * 0.7),
             (0.02, nz(swish(0.7, 900, 200, 0.9, 0.12, 0.7)) * 0.35)]   # 土ぼこり
    for _ in range(14):   # 崩れた石の欠片（だんだんまばらに・小さく）
        t0 = 0.06 + rng.exponential(0.22)
        if t0 > 1.0: continue
        parts.append((t0, hit_obj(0.15, rng.uniform(260, 700), 0.02, 'stone', 0.6) * rng.uniform(0.08, 0.22) * np.exp(-t0 * 2.5)))
    rumble = lp(pink(1.6), 140, 4) * env_bell(n_of(1.6), 0.15, 1.2)   # 地面の揺れ
    parts.append((0.0, nz(rumble) * 0.45))
    hd, s1, s2 = 2.3, 0.45, 0.95
    a2 = note('A2'); f = [a2 * 1.6, a2 * 1.5, a2]   # ファ → ミ → ラ
    h = (horn(hd, pitch_steps(hd, f, (s1, s2), 0.18), 0.6, 0.2, 900, dips=(s1,))
         + horn(hd, pitch_steps(hd, [x * 1.5 for x in f], (s1, s2), 0.18), 0.5, 0.25, 900, dips=(s1,)) * 0.3
         + horn(hd, np.full(n_of(hd), note('A1')), 0.45, 0.4, 600) * 0.4)
    h = h * np.linspace(1.0, 0.7, len(h))   # 終わりに向かって静まる
    parts.append((0.2, nz(h) * 0.75))
    parts.append((0.2 + s2, drum(1.2, 48, 0.5, 0.6) * 0.5))   # 落ち着いた所でやわらかく一打
    return room(fade(mix(*parts, length=d), 0.001, 0.7), 0.35, 1.0)


def boss_intro(dur, major):
    """名前が出る演出（StageCinematics.BossRoutine）に合わせた音。前半と後半で音の性質を変える：
    前半＝魔法陣が出る（0〜0.53秒）：金属の響きと上がっていく風で張りつめながら溜める。3つの輪（0.1・0.2・0.3秒）は低く重い金属の「ゴォン」
    0.53秒＝判子がどんと押される（画面が揺れる）：太鼓2つ・体・低い銅鑼の一番重い一撃。上がっていた風はここで切れる
    後半＝名前が出ている間：深い角笛の和音（ラの短調）が鳴り続け、ゆっくりした太鼓が時間を刻む。0.6秒から墨の線
    最後の 0.45秒で画面と一緒に消える。複数のボスが続けて出る時は、終わるとすぐ次が始まるので、dur の中で消え切るように"""
    d = dur - 0.05
    hit = 0.53
    big = 1.0 if major else 0.7
    parts = []
    # ── 前半：魔法陣 ──
    n = n_of(hit)
    rise = nz(swish(hit, 120, 900, 1.6, 0.98, 0.4)) * np.linspace(0.2, 1, n) ** 2   # 判子に向かって上がりながら大きく
    parts.append((0.0, rise * 0.45 * big))
    rumble = nz(lp(pink(hit), 220, 4)) * (0.35 + 0.65 * np.linspace(0, 1, n) ** 1.5)   # 暗くなった瞬間から低い地鳴りが近づく
    parts.append((0.0, fade(rumble, 0.03, 0.005) * 0.4 * big))
    for i, f in enumerate((note('A1'), note('E2'), note('A2'))):   # 輪：低く重い金属が、叩くのではなく撫でられて鳴る
        dd = 0.9
        m = n_of(dd)
        exc = noise(dd) * turb(m, 20, 0.4) * np.clip(np.arange(m) / n_of(0.25), 0, 1) ** 1.5 * np.exp(-np.arange(m) / SR / 0.35) * 0.06
        ring = nz(resonate(exc, f, 0.6, 'metal', 0.01))
        parts.append((0.1 + 0.1 * i, lp(ring, 2200) * (0.35 + 0.1 * i) * big))
    # ── 判子 ──
    parts.append((hit, drum(1.3, 46 if major else 54, 0.9, 0.4) * 1.0 * big))
    parts.append((hit + 0.012, drum(1.0, 68, 0.8, 0.3) * 0.55 * big))   # もう1つの太鼓（厚み）
    parts.append((hit, nz(body_thump(0.6, 62, 0.1, 0.5)) * 0.6 * big))
    parts.append((hit, hit_obj(0.3, 190, 0.05, 'wood', 0.75) * 0.35))   # 判子の木の台
    gong = nz(lp(resonate(pad(strike(0.3), n_of(2.0)), note('A1') if major else note('A2'), 1.0 if major else 0.45, 'metal'), 2200))
    parts.append((hit, gong * (0.45 if major else 0.25)))
    # ── 後半：名前が出ている間 ──
    hd = d - hit - 0.02
    chord = (horn(hd, note('A1'), 0.5, 0.12, 700)
             + horn(hd, note('A2'), 0.55, 0.14, 800) * 0.7
             + horn(hd, note('E3'), 0.5, 0.18, 800) * 0.4
             + horn(hd, note('C3'), 0.45, 0.22, 800) * 0.28)   # 短調の色（重く、シリアスに）
    chord = nz(chord) * np.clip(np.linspace(0.6, 1.0, len(chord)), 0, 1)
    parts.append((hit + 0.02, chord * (0.55 if major else 0.4)))
    beat = 0.62 if major else 0.5   # ゆっくりした太鼓が時間を刻む（ドン…ドン）
    t = hit + beat
    while t < d - 0.5:
        parts.append((t, drum(0.9, 50, 0.45, 0.35) * 0.35 * big))
        t += beat
    parts.append((0.6, soft(nz(swish(0.4, 900, 2200, 1.0, 0.3, 0.3)), 3500) * 0.12))   # 墨の線（筆が紙を走る）
    x = room(mix(*parts, length=d), 0.32, 0.7)[:n_of(d)]
    x = hp(x, 90) + lp(x, 90) * 0.45   # 低すぎる響きがたまらないように
    t = np.arange(len(x)) / SR
    out = np.clip((d - t) / 0.45, 0, 1) ** 1.5   # 画面と一緒に消える（最後の 0.45秒）
    return fade(x * out, 0.002, 0.01)


@se('boss_name', LOUD_BIG)
def boss_name():
    """ボスの名前が出る（2.6秒の演出）：魔法陣＝重い金属の輪と上がる風で溜める → 0.53秒の判子で太鼓2つと銅鑼 → 名前の間＝深い角笛の和音とゆっくりした太鼓 → 画面と一緒に消える"""
    return boss_intro(2.6, True)


@se('boss_name_mid', LOUD_BIG - 1)
def boss_name_mid():
    """中ボスの名前が出る（1.7秒の演出）：ボスの短く少し軽い版（同じ流れ。判子は 0.53秒、銅鑼は少し高く短い）"""
    return boss_intro(1.7, False)


@se('jingle_clear', LOUD_BIG - 1)   # 鳴る時に他の音は小さくなる（Sound.cs）が、ボスが倒れる音の余韻と重なっても割れないよう少し控えめに
def jingle_clear():
    """ステージクリア：ラの長調の勝利のファンファーレ。角笛が「ミ・ラ・ド#・ミ」と上がって和音で伸び、太鼓「ドン・ドドン」、水晶のきらめき（プレイヤーのコア）。boss_death の角笛がラに落ち着いた流れを明るく受け継ぐ"""
    d = 3.4
    parts = [(0.0, drum(1.0, 52, 0.85, 0.4) * 0.6),   # 画面のフラッシュ・衝撃波と同時
             (0.0, nz(swish(0.5, 2000, 300, 0.9, 0.05, 0.6)) * 0.3)]
    seq = [(0.0, 'E3', 0.2), (0.16, 'A3', 0.2), (0.32, 'C#4', 0.2)]   # 上がっていく短い音
    for t0, nn, dd in seq:
        parts.append((t0, horn(dd + 0.1, note(nn), 0.9, 0.025, 1300) * 0.55))
        parts.append((t0, horn(dd + 0.1, note(nn) / 2, 0.7, 0.03, 900) * 0.3))   # 1オクターブ下で厚く
    top = 0.48   # 和音で伸ばす
    hd = d - top
    chord = (horn(hd, note('E4'), 0.9, 0.04, 1300, ) * 0.5
             + horn(hd, note('C#4'), 0.85, 0.05, 1200) * 0.4
             + horn(hd, note('A3'), 0.8, 0.05, 1100) * 0.55
             + horn(hd, note('E3'), 0.7, 0.06, 1000) * 0.45
             + horn(hd, note('A2'), 0.6, 0.06, 900) * 0.6)
    parts.append((top, nz(chord) * 0.85))
    parts.append((0.24, drum(0.8, 58, 0.6) * 0.5))
    parts.append((0.32, drum(0.8, 58, 0.7) * 0.6))
    parts.append((top, drum(1.4, 46, 0.9, 0.5) * 1.0))
    c = chimes([note(n) for n in ('A5', 'C#6', 'E6', 'A6', 'C#7')], 2.2, 0.07, 0.6, 'crystal', 0.5, 0.25)   # 水晶のきらめき
    parts.append((top + 0.05, nz(c) * 0.3))
    parts.append((top, wind_swell(1.6, 500, 2500, 2.0, 0.3) * 0.12))
    x = room(mix(*parts, length=d), 0.3, 0.9)[:n_of(d)]
    x = hp(x, 90) + lp(x, 90) * 0.5
    t = np.arange(len(x)) / SR
    return fade(x * np.clip((d - t) / 1.0, 0, 1) ** 1.3, 0.002, 0.01)   # 最後の 1秒でゆっくり消える


@se('jingle_gameover', LOUD_BIG - 1)   # 鳴る時に他の音は小さくなる（Sound.cs）
def jingle_gameover():
    """ゲームオーバー：jingle_clear と対になる、ラの短調。低い角笛が「ミ・ド・シ・ラ」とゆっくり下がり、低いラが支え、暗い和音で消えていく。最初に弱い太鼓、消えかける水晶（砕けたコア）"""
    d = 3.8
    steps = (0.55, 1.1, 1.65)   # 音が変わる時（ゆっくり）
    a2 = note('A2')
    main = [note('E3'), note('C3'), note('B2'), a2]
    low = [note('C3'), a2, note('G#2'), note('E2')]
    hd = d - 0.05
    h = (horn(hd, pitch_steps(hd, main, steps, 0.1), 0.55, 0.08, 850, dips=steps)
         + horn(hd, pitch_steps(hd, low, steps, 0.1), 0.45, 0.1, 700, dips=steps) * 0.4
         + horn(hd, np.full(n_of(hd), note('A1')), 0.4, 0.3, 550) * 0.45)
    parts = [(0.05, nz(h) * 0.85)]
    color = horn(d - 1.7, note('C3'), 0.4, 0.4, 700)   # 最後の和音に短調の色
    parts.append((steps[2] + 0.05, nz(color) * 0.22))
    parts.append((0.0, drum(1.2, 48, 0.4, 0.5) * 0.55))   # 弱い太鼓（重く沈む）
    parts.append((steps[2], drum(1.4, 44, 0.35, 0.6) * 0.45))
    c = chimes([note(n) for n in ('A5', 'E5', 'C5')], 1.2, 0.14, 0.5, 'crystal', 0.3, 0.2)   # 消えかける水晶（下がっていく）
    parts.append((0.0, nz(c) * 0.18))
    parts.append((0.0, wind_swell(2.5, 400, 150, 1.5, 0.3) * 0.1))   # 冷たい風が沈む
    x = room(mix(*parts, length=d), 0.32, 1.0)[:n_of(d)]
    x = hp(x, 90) + lp(x, 90) * 0.5
    t = np.arange(len(x)) / SR
    return fade(x * np.clip((d - t) / 1.4, 0, 1) ** 1.3, 0.002, 0.01)   # 最後の 1.4秒でゆっくり消える


def steal_sound(semi):
    """steal の本体。semi：高さを何半音動かすか（音程の組み合わせはそのまま）"""
    k = 2 ** (semi / 12)
    d = 0.65
    parts = [(0.0, hit_obj(0.25, 880 * k, 0.035, 'metal', 0.75) * 0.35),          # 武器が当たる
             (0.0, hit_obj(0.35, note('A4') * k, 0.07, 'crystal', 0.65) * 0.4)]
    n = n_of(0.45)
    exc = pink(0.45) * env_bell(n, 0.35, 1.3) * turb(n, 30, 0.4) * 0.04
    absorb = sum(nz(resonate(exc, f * k, 0.17, 'crystal', 0.01)) * a for f, a in ((note('A4'), 1.0), (note('E5'), 0.6), (note('A5'), 0.35)))
    absorb = sweep_lp(absorb, np.geomspace(400, 4000, n), 0.8)   # 吸い込みながら明るくなる
    parts.append((0.02, nz(absorb) * 0.35))
    parts.append((0.02, nz(swish(0.3, 2000, 350, 1.4, 0.6, 0.5)) * 0.12))   # 内へ巻き込む風
    c = chimes([note('E5') * k, note('A5') * k], 0.5, 0.09, 0.26, 'crystal', 0.6, 0.1)
    parts.append((0.1, nz(c) * 0.45))
    parts.append((0.0, nz(body_thump(0.22, 95, 0.05, 0.4)) * 0.35))   # 届いた手応え
    x = room(mix(*parts, length=d), 0.15, 0.3)[:n_of(d)]
    return soft(fade(x, 0.001, 0.12), 5000)


@se('steal', LOUD_NORMAL - 1)
def steal():
    """敵から奪った（奪った物がコアに届いた瞬間・「奪取」の帯と同時）：武器がコアに当たる「カチン」→ コアが吸い込んで「フワーン」と共鳴 → 水晶が「ミ→ラ」と上がって手に入れた合図。最初の版より1オクターブ低く（2026-11-09）"""
    return steal_sound(-12)


@se('pickup', LOUD_NORMAL - 2)
def pickup():
    """落ちている武器を拾った（吸い寄せられてコアに届き、周りを回り始める瞬間）：柔らかい「コトン」→ くるりと一周する風 → 水晶が「ミ→ラ」と下がって収まる（steal は上がる。高さの帯は steal と同じ）"""
    d = 0.5
    parts = [(0.0, hit_obj(0.2, 330, 0.03, 'wood', 0.55) * 0.4),          # 届いた「コトン」
             (0.0, hit_obj(0.2, 440, 0.025, 'metal', 0.5) * 0.15),
             (0.0, nz(body_thump(0.2, 100, 0.04, 0.35)) * 0.3)]
    n = n_of(0.32)
    swirl = swish(0.32, 350, 1100, 1.6, 0.4, 0.3) * (0.55 + 0.45 * np.sin(2 * np.pi * 6 * np.arange(n) / SR - 1.2))   # 回りながら近づいて離れる
    parts.append((0.03, nz(swirl) * 0.2))
    c = chimes([note('E4'), note('A3')], 0.42, 0.11, 0.24, 'crystal', 0.5, 0.1)
    parts.append((0.06, nz(c) * 0.45))
    x = room(mix(*parts, length=d), 0.14, 0.25)[:n_of(d)]
    return soft(fade(x, 0.001, 0.1), 4500)


BEAD = [(1.0, 1.0, 1.0), (2.0, 0.5, 0.12), (3.0, 0.3, 0.04)]   # 丸いガラス玉（倍音が整っていて澄む。金属のようなきつさが無い）


def bead(d, f, tau, hard):
    """柔らかく叩いたガラス玉"""
    sfxlib.MAT['bead'] = BEAD
    return nz(resonate(pad(strike(hard), n_of(d)), f, tau, 'bead', 0.003))


@se('gold', LOUD_OFTEN - 3)
def gold():
    """お金が入った（敵を倒すたび・6章は当てるたびにも・ホームの分解や売却。とても多く鳴る。コード側で音量 0.6・0.08秒あける）：柔らかく叩いたガラス玉の澄んだ「ティン」（ミ ＋ かすかにラ）。何度聞いても疲れないよう、丸く控えめに"""
    d = 0.3
    parts = [(0.0, bead(d, note('E5'), 0.09, 0.3) * 0.8),
             (0.0, bead(d, note('A5'), 0.06, 0.25) * 0.25)]
    x = lp(room(mix(*parts, length=d), 0.1, 0.15)[:n_of(d)], 3500, 4)
    return fade(x, 0.001, 0.05)


# ━━━━━━━━━━ UI（ホームは紙・墨・判子の見た目。紙・木・布の音の仲間でそろえる）━━━━━━━━━━
MEMB_R = [1.0, 1.594, 2.136, 2.296, 2.653, 2.918, 3.156, 3.501, 3.600, 3.652, 4.060, 4.154, 4.601, 4.832, 4.903,
          5.131, 5.412, 5.651, 5.932, 6.064, 6.208, 6.416]   # 張った膜（傘の布・太鼓の皮）の振動の比（円い膜の理論値）


def dense(f0, ratios, tau, tilt=1.0, jit=0.02):
    """細かい振動をたくさん：高いほど速く消え・小さく、強さと高さは少しずつ不規則（少ない振動だと作り物っぽくなる）"""
    out = []
    for r in ratios:
        r = r * rng.uniform(1 - jit, 1 + jit)
        out.append((r, 1.0 / (1 + 0.6 * (r - 1)), rng.uniform(0.4, 1.0) / r ** tilt))
    return out


def touch(ms, soft=1.0):
    """丸い力の形（指先・雨粒が数ミリ秒かけて当たる）＋ 表面のかすかなざらつき"""
    n = max(4, n_of(ms / 1000))
    f = np.sin(np.linspace(0, np.pi, n)) ** 1.5
    return lp(f + rng.standard_normal(n) * f * 0.15 * soft, 1800 + 4000 / ms)


def membrane(d, f0, tau, ms, drop=0.04, n=22, tilt=0.8):
    """張った布・皮を指先で（叩いた直後に少し高さが下がる）"""
    return nz(drop_resonate(pad(touch(ms), n_of(d)), f0, tau, drop, 0.01, dense(f0, MEMB_R[:n], tau, tilt)))


def plate(d, f0, tau, ms, n=16, tilt=1.0):
    """小さな板（キーの頭・机）：膜より倍音の間が広い"""
    ratios = [1.0] + sorted(rng.uniform(1.8, 7.5, n - 1))
    return nz(drop_resonate(pad(touch(ms), n_of(d)), f0, tau, 0.015, 0.008, dense(f0, ratios, tau, tilt, 0.0)))


@se('ui_tap', LOUD_OFTEN - 2)
def ui_tap():
    """ボタンを押した（UI で一番よく鳴る。コード側で音量 0.8）：落ち着いたキーの「コッ」に、雨が傘を叩くような張った布の響き。こもって柔らかく、くり返しても気にならない"""
    d = 0.15
    x = plate(d, 360, 0.018, 2.0) * 0.6 + membrane(d, 300, 0.04, 1.5, 0.05, 18) * 0.6 + nz(body_thump(d, 150, 0.02, 0.2)) * 0.3
    return fade(lp(room(x, 0.06, 0.08)[:n_of(d)], 3800, 4), 0.0003, 0.02)


# ── ノイズ混じりの現実に近い音の部品（紙・木がこすれる・曲がる。2026-11-09）──
def env_curve(n, pts):
    """[(秒, 値), ...] をなめらかにつないだ線"""
    t = np.arange(n) / SR
    xs, ys = zip(*pts)
    return lp(np.interp(t, xs, ys), 60, 2)

def crackle(d, rate, amp=None, dur_ms=(0.2, 1.5), hi=7000, lo=700):
    """紙が曲がる時の細かい「パチパチ」：起きる数は rate（1秒あたり・配列）、強さはばらばら（大きいのはまれ）"""
    n = n_of(d)
    out = np.zeros(n)
    t = 0.0
    rate = np.broadcast_to(np.asarray(rate, float), (n,))
    amp = np.ones(n) if amp is None else np.broadcast_to(np.asarray(amp, float), (n,))
    while True:
        i = int(t * SR)
        if i >= n: break
        r = max(rate[i], 1.0)
        t += rng.exponential(1 / r)
        i = int(t * SR)
        if i >= n: break
        L = max(3, n_of(rng.uniform(*dur_ms) / 1000))
        a = (rng.pareto(2.2) + 0.2) * amp[i]
        k = rng.standard_normal(L) * np.exp(-np.arange(L) / (L / 3))
        j = min(n, i + L)
        out[i:j] += k[:j - i] * a
    return bp(out, lo, hi, 2)

def sheet_res(x, lo=500, hi=4500, nm=24, tau=(0.004, 0.012)):
    """紙1枚の響き（たくさんの、すぐ消える振動）を通す"""
    y = np.zeros(len(x))
    for _ in range(nm):
        f = np.exp(rng.uniform(np.log(lo), np.log(hi)))
        tt = rng.uniform(*tau)
        rr = np.exp(-1 / (SR * tt)); th = 2 * np.pi * f / SR
        y += lfilter([1 - rr], [1, -2 * rr * np.cos(th), rr * rr], x) * rng.uniform(0.3, 1.0)
    return y

def friction(d, speed, lo_hz, hi_hz, stick=35, q=0.8):
    """こすれ：速さ（0〜1 の配列）で高さと大きさが変わる。引っかかっては滑る細かいむら"""
    n = n_of(d)
    fc = lo_hz * (hi_hz / lo_hz) ** np.clip(speed, 0, 1)
    src = noise(d) * 0.6 + pink(d) * 0.8
    y = sweep_bp(src, fc, q)
    slip = 1 + 0.6 * lp(rng.standard_normal(n), stick) / 0.05 * 0.15
    return y * speed * np.clip(slip, 0.2, 2.0)

def air(d, peak, width, fc=350):
    """紙が動いて押された空気の「フワッ」"""
    n = n_of(d)
    t = np.arange(n) / SR
    e = np.exp(-0.5 * ((t - peak) / width) ** 2)
    return lp(pink(d), fc, 2) * e

def room_tone(d, level_db=-52):
    """部屋の空気の音（エアコン・外のかすかな音）。完全な無音にしない"""
    x = lp(pink(d), 6000, 2) + lp(noise(d), 120, 2) * 0.5
    x = x / (np.sqrt(np.mean(x ** 2)) + 1e-9)
    return x * 10 ** (level_db / 20)

def mic(x):
    """録音した音らしい減り方（ごく低い音・とても高い音がなだらかに減る）"""
    return lp(hp(x, 90, 2), 9000, 2)

def finish(x, d, tone_db=-50):
    """部屋の響き → 部屋の空気の音 → マイク → 端をなめらかに"""
    x = room(x, 0.07, 0.1)[:n_of(d)]
    x = nz(x)
    x = x + room_tone(d, tone_db)
    return fade(mic(x), 0.008, 0.04)


@se('ui_tab', LOUD_OFTEN - 2)
def ui_tab():
    """タブを切り替えた（ホームの下のタブ・情報パネルを開く・スキルのカードをつかむ）：紙の本のページをめくる「パラッ…パサ」。指で持ち上げ（小さなパチパチ）→ しなってめくる（パチパチ・紙の「サー」・めくる風）→ 置く（パチパチの束・空気・軽い重さ）。前後に部屋の空気の音、録音らしい減り方"""
    sfxlib.seed(sum(map(ord, '1_案A ページ_0')) * 7919)   # 試聴で選んだ案A と同じ音にする
    d = 0.45; n = n_of(d)
    rate = env_curve(n, [(0, 150), (0.04, 500), (0.1, 2200), (0.17, 2600), (0.24, 900), (0.27, 7000), (0.29, 400), (0.33, 60), (d, 20)])
    amp = env_curve(n, [(0, 0.15), (0.05, 0.3), (0.13, 0.7), (0.22, 0.45), (0.27, 1.0), (0.3, 0.25), (0.36, 0.05), (d, 0.0)])
    c = crackle(d, rate, amp, (0.3, 1.4), 3500, 700)   # 2026-11-13 紙のパチパチの高さを下げた
    cr = sheet_res(c, 600, 2800) * 0.7 + c * 0.5
    bend = bp(pink(d), 800, 2800) * env_curve(n, [(0, 0), (0.06, 0.15), (0.15, 0.4), (0.24, 0.1), (0.27, 0.3), (0.32, 0.0), (d, 0)])   # 紙がしなる「サー」（2026-11-13 高さを下げた）
    a = air(d, 0.16, 0.05, 380) * 0.9 + air(d, 0.272, 0.012, 700) * 0.6   # めくる風 ＋ 置いた時の空気
    thump = np.roll(pad(nz(body_thump(0.12, 190, 0.018, 0.15)), n), n_of(0.268)) * 0.25
    x = nz(cr) * 0.9 + nz(bend) * 0.35 + nz(a) * 0.55 + thump
    return finish(soft(x, 4000), d)   # 2026-11-13 高い所を丸めた


def creak(d, rate_env, amp_env, f_lo=250, f_hi=1400):
    """革のきしみ：引っかかっては滑る小さな「ギ」が速く並ぶ（間合いが不規則）。革の響きに通す"""
    n = n_of(d)
    out = np.zeros(n); t = 0.0
    while True:
        i = int(t * SR)
        if i >= n: break
        r = max(rate_env[i], 5.0)
        t += (1 / r) * rng.uniform(0.7, 1.3)
        i = int(t * SR)
        if i >= n: break
        L = n_of(0.0015)
        j = min(n, i + L)
        out[i:j] += rng.standard_normal(j - i) * np.exp(-np.arange(j - i) / (L / 3)) * amp_env[i] * rng.uniform(0.5, 1.0)
    return sheet_res(out, f_lo, f_hi, 18, (0.006, 0.02))


def metal_bit(d, f0, tau, ms, n=18):
    """小さな金具：高く密な振動がすぐ消える（きつくならないよう後で高い音を落とす）"""
    ratios = [1.0] + sorted(rng.uniform(1.3, 5.5, n - 1))
    exc = pad(touch(ms), n_of(d))
    modes = [(r, 1.0 / (1 + 0.4 * (r - 1)), rng.uniform(0.4, 1.0) / r ** 0.6) for r in ratios]
    sfxlib.MAT['_mb'] = modes
    return nz(resonate(exc, f0, tau, '_mb', 0.0))


def tame(x, cut_db=10):
    """耳が一番敏感な 2〜5kHz だけを抑える（ざらつきは残す）"""
    band = bp(x, 2000, 5000, 2)
    return x - band * (1 - 10 ** (-cut_db / 20))


@se('ui_equip', LOUD_OFTEN - 1)
def ui_equip():
    """装備した（武器・スキル・アクセサリを装備・スキルの並びを入れ替え・保存した編成を呼び出す）：革が「ギギ」ときしんで、金具が「カチャッ」と留まる。耳に刺さらないよう、金具は当たる時間を長め（2.5ミリ秒）・音程を低め（950・1250Hz）にし、2〜5kHz を 10dB 抑える"""
    sfxlib.seed(sum(map(ord, '1_案A 留め具（カチャッ）')) * 7919)   # 試聴で選んだ案A と同じ音にする
    d = 0.32; n = n_of(d)
    cr = creak(d, env_curve(n, [(0, 40), (0.05, 90), (0.1, 140), (0.12, 30), (d, 10)]), env_curve(n, [(0, 0), (0.03, 0.5), (0.09, 0.8), (0.12, 0.0), (d, 0)]))
    snap1 = np.roll(pad(metal_bit(0.15, 950, 0.025, 2.5) * 0.7 + plate(0.15, 600, 0.012, 3.0, 10) * 0.4, n), n_of(0.12))
    snap2 = np.roll(pad(metal_bit(0.12, 1250, 0.02, 2.5) * 0.35, n), n_of(0.137))   # 留め具の2つ目の当たり（カチャの「チャ」）
    thud = np.roll(pad(nz(body_thump(0.12, 170, 0.02, 0.25)) * 0.35, n), n_of(0.12))
    x = nz(cr) * 0.45 + snap1 + snap2 + thud
    return finish(tame(soft(x, 6500)), d)


@se('ui_unequip', LOUD_OFTEN - 1)
def ui_unequip():
    """外した（装備を外す・まとめて外す）：ui_equip と同じ革と金具で逆の順番。金具が「カチッ」と外れ（装備より少し低く軽い）、持ち上げた物を机に「コト」と軽く置く"""
    sfxlib.seed(sum(map(ord, '2_案B 外して置く（カチッ→コト）')) * 7919)   # 試聴で選んだ案B と同じ音にする
    d = 0.4; n = n_of(d)
    snap = np.roll(pad(metal_bit(0.13, 820, 0.02, 2.8) * 0.55 + plate(0.13, 520, 0.012, 3.0, 10) * 0.3, n), n_of(0.015))
    cr = creak(d, env_curve(n, [(0, 10), (0.03, 110), (0.08, 60), (0.12, 10), (d, 5)]), env_curve(n, [(0, 0), (0.04, 0.5), (0.1, 0.2), (0.13, 0.0), (d, 0)]))
    put = np.roll(pad(plate(0.18, 330, 0.02, 4.0, 14) * 0.55 + nz(body_thump(0.18, 140, 0.025, 0.2)) * 0.45, n), n_of(0.24))   # 机に軽く置く
    x = snap + nz(cr) * 0.3 + put * 0.7
    return finish(tame(soft(x, 6000)), d)


def at(x, t, n):
    """x を t 秒の所に置いた、長さ n の音"""
    return np.roll(pad(x, n), n_of(t))


def anvil(d, f0, tau, ms, amp=1.0):
    """金床・金具を金槌で：重い金属の密な響き（音程は低め）＋ 柄の木の手応え"""
    return (metal_bit(d, f0, tau, ms, 22) * 0.8 + plate(d, f0 * 0.5, tau * 0.4, ms, 12) * 0.4 + nz(body_thump(d, 160, 0.03, 0.3)) * 0.4) * amp


def upgrade_sound(d, ring):
    """ui_upgrade の本体。d：長さ、ring：水晶の響く長さ（余韻）"""
    sfxlib.seed(sum(map(ord, '2_案B 魔力が宿る（キン→光る）')) * 7919)   # 試聴で選んだ案B と同じ「キン」・水晶の鳴り方にする
    n = n_of(d)
    inhale = at(nz(lp(swish(0.25, 300, 1000, 1.5, 0.85, 0.5), 1500, 4)) * 0.3, 0.0, n)   # 材料が吸い込まれる風（暗く）
    kin = at(anvil(0.5, 820, 0.12, 2.5, 0.8), 0.22, n)
    c = at(nz(chimes([note('A4'), note('E5'), note('A5')], d - 0.3, 0.07, ring, 'crystal', 0.35, 0.15)) * 0.45, 0.26, n)
    glow = at(wind_swell(d - 0.35, 500, 1500, 2.0, 0.25) * 0.12, 0.25, n)
    x = tame(soft(inhale + kin + c + glow, 6000), 15)
    x = room(x, 0.25, 0.8)[:n]   # 広めの響きで余韻を残す
    t = np.arange(n) / SR
    return finish(x * np.clip((d - t) / 0.5, 0, 1) ** 1.2, d)


@se('ui_upgrade', LOUD_NORMAL - 1)
def ui_upgrade():
    """強化できた（合成でレベルを上げる・まとめて強化・刻印の付け替え）：材料が吸い込まれる風 → 金属の「キン」→ 水晶が「ラ・ミ・ラ」と上がって光り、余韻が残る（広めの響き）。2〜5kHz を 15dB 抑える"""
    return upgrade_sound(1.5, 0.75)


def bits(n, t0, t1, f_lo, f_hi, mat, amp, decay=3.0):
    """小さなかけらが落ちて当たる音をまばらに（だんだん少なく小さく）"""
    out = np.zeros(n)
    for _ in range(40):
        t = t0 + rng.exponential((t1 - t0) / 3)
        if t > t1: continue
        a = amp * rng.uniform(0.3, 1.0) * np.exp(-(t - t0) * decay)
        hit = plate(0.08, rng.uniform(f_lo, f_hi), 0.01, rng.uniform(2.0, 3.5), 8) if mat == 'plate' else hit_obj(0.08, rng.uniform(f_lo, f_hi), 0.012, mat, 0.4)
        out += at(hit, t, n) * a
    return out


def decomp_crumble():
    """分解の前半（試聴の案A）：物が砕けて「ガラ…サラサラ」と崩れる"""
    sfxlib.seed(sum(map(ord, '1_案A 崩れる（ガラ…サラサラ）')) * 7919)   # 試聴で選んだ案A と同じ音
    d = 0.7; n = n_of(d)
    crack = at(plate(0.2, 260, 0.02, 3.0, 16) * 0.6 + nz(body_thump(0.2, 120, 0.03, 0.3)) * 0.6, 0.0, n)
    pieces = bits(n, 0.03, 0.4, 250, 700, 'plate', 0.45, 4.0)
    sand = lp(crackle(d, env_curve(n, [(0, 0), (0.05, 1500), (0.25, 900), (0.5, 200), (d, 0)]), env_curve(n, [(0, 0), (0.06, 0.6), (0.3, 0.35), (0.55, 0.05), (d, 0)]), (0.4, 1.2), 3000, 500), 2200, 4)
    x = crack + pieces + nz(sand) * 0.3 + nz(air(d, 0.08, 0.05, 300)) * 0.2
    return finish(tame(soft(x, 5000), 15), d)


def decomp_dissolve():
    """分解の後半（試聴の案C）：「ザッ」とほどけて、光の粒になって消える"""
    sfxlib.seed(sum(map(ord, '3_案C 魔力に還る（ザッ→消える）')) * 7919)   # 試聴で選んだ案C と同じ音
    d = 0.9; n = n_of(d)
    unravel = at(nz(lp(swish(0.35, 900, 250, 1.2, 0.15, 0.6), 1800, 4)) * 0.5, 0.0, n) + at(nz(body_thump(0.2, 110, 0.03, 0.25)) * 0.4, 0.0, n)
    grains = lp(crackle(d, env_curve(n, [(0, 0), (0.08, 900), (0.4, 400), (0.75, 50), (d, 0)]), env_curve(n, [(0, 0), (0.1, 0.5), (0.45, 0.25), (0.8, 0.0), (d, 0)]), (0.5, 1.5), 2500, 500), 2000, 4)
    c = at(nz(chimes([note('E5'), note('C5'), note('A4')], 0.7, 0.1, 0.3, 'crystal', 0.25, 0.2)) * 0.18, 0.12, n)   # 消えていく水晶（下がる）
    wind = at(wind_swell(0.75, 600, 200, 1.5, 0.3) * 0.18, 0.05, n)
    x = unravel + nz(grains) * 0.25 + c + wind
    return finish(tame(soft(x, 5000), 15), d)


@se('ui_decompose', LOUD_NORMAL - 2)
def ui_decompose():
    """分解した：重ねずに順番に鳴らす。物が砕けて「ガラ…サラサラ」と崩れる（案A）→ 崩れ終わったら「ザッ」とほどけて光の粒になって消える（案C）→ 消えたらお金の「ティン」。
    お金の音は、分解と同時に鳴らすとかぶるので、この音の最後に入れてある（同時に来るお金の音は Sound.cs が止める）"""
    a = nz(decomp_crumble()); c = nz(decomp_dissolve())
    t_c, t_coin = 0.5, 1.2   # 案C を始める時（案A が崩れ終わる所）・お金の時（光の粒が消える所）
    d = t_coin + 0.32; n = n_of(d)
    coin = bead(0.3, note('E5'), 0.09, 0.3) * 0.8 + bead(0.3, note('A5'), 0.06, 0.25) * 0.25   # お金の「ティン」（gold と同じ作り）
    coin = lp(room(coin, 0.1, 0.15)[:n_of(0.3)], 3500, 4)
    return at(a, 0.0, n) + at(c * 0.85, t_c, n) + at(nz(coin) * 0.42, t_coin, n)


@se('ui_buy', LOUD_NORMAL - 2)
def ui_buy():
    """ショップで買った（お金を払って品物を受け取る）：布の小銭袋を「ジャッ」と置き（中で硬貨がこもってこすれる。硬貨はお金の音と同じガラス玉の仲間）、受け取りの札が「パサ」"""
    sfxlib.seed(sum(map(ord, '2_案B 小銭袋（ジャッ→パサ）')) * 7919)   # 試聴で選んだ案B と同じ音にする
    d = 0.7; n = n_of(d)
    cloth = lp(pink(0.2), 1500, 4) * env_curve(n_of(0.2), [(0, 0), (0.02, 1), (0.08, 0.4), (0.2, 0)])
    x = at(nz(cloth) * 0.35, 0.0, n)
    for _ in range(12):   # 袋の中で硬貨がこすれる（こもった音）
        t0 = 0.02 + rng.exponential(0.04)
        if t0 < 0.2:
            x += at(lp(bead(0.1, rng.choice([note('A4'), note('C#5'), note('E5')]), 0.03, 0.3), 1600, 4) * rng.uniform(0.15, 0.4), t0, n)
    x += at(nz(body_thump(0.2, 140, 0.03, 0.3)) * 0.6, 0.03, n)
    slip = lp(crackle(0.12, 5000, 0.8, (0.3, 0.8), 3000, 600), 2200, 4)   # 受け取りの札
    x += at(nz(sheet_res(slip, 500, 2500)) * 0.3 + nz(air(0.12, 0.03, 0.012, 500)) * 0.2, 0.4, n)
    return finish(tame(soft(x, 5000), 15), d)


@se('ui_stamp', LOUD_NORMAL)
def ui_stamp():
    """判子が押された（ステージに「討伐済」・Wave の始まりの「勝利条件」・勝利条件を満たした。当たった瞬間に鳴る）：大太鼓の低く長い「ドォン」、机の板まで響く。
    Wave の始まりでは角笛と重なって埋もれるので、胴の音を角笛（110Hz）より低い 46Hz に置き、鳴る瞬間に他の音を少し下げる（Sound.cs）"""
    sfxlib.seed(sum(map(ord, '3_案C 大太鼓（ドォン）')) * 7919)   # 試聴で選んだ案C と同じ音にする
    d = 0.8; n = n_of(d)
    x = at(drum(0.8, 46, 0.9, 0.5), 0.0, n) + at(drum(0.6, 64, 0.8, 0.3) * 0.4, 0.008, n)
    x += at(membrane(0.6, 120, 0.12, 4.0, 0.03, 18) * 0.2, 0.0, n)   # 机の板
    return finish(tame(soft(x, 4000), 15), d)


@se('ui_unlock', LOUD_NORMAL - 1)
def ui_unlock():
    """ステージが解放される（StageCardUI の解放演出に時間を合わせる。鍵が震え始める時から鳴らす）：
    0〜0.35秒 札が板の上で小刻みに震える「カタカタ」→ 0.35〜0.67秒 紙がめくれる（端が持ち上がり・しなって返り・「パサ」）で終わる（光る音は入れない）"""
    d = 0.9; n = n_of(d)
    x = np.zeros(n)
    # 震える：札の端が板に当たる小さな「カタ」が小刻みに並び、紙もふるえる
    t = 0.0
    while t < 0.33:
        a = 0.3 + 0.25 * rng.uniform() * (1 - t / 0.5)
        x += at(plate(0.05, rng.uniform(280, 380), 0.008, 2.5, 10) * a, t, n)
        t += rng.uniform(0.03, 0.05)
    shiver = crackle(0.35, env_curve(n_of(0.35), [(0, 400), (0.15, 900), (0.33, 600), (0.35, 0)]), 0.35, (0.3, 0.8), 3000, 600)
    x += at(nz(lp(sheet_res(shiver, 500, 2500), 2200, 4)) * 0.18, 0.0, n)
    # めくれる：持ち上がる → しなって返る（パチパチ・紙の「サー」・風）→「パサ」
    fd = 0.36; m = n_of(fd)
    rate = env_curve(m, [(0, 300), (0.05, 1200), (0.2, 2500), (0.3, 6000), (0.33, 300), (fd, 50)])
    amp = env_curve(m, [(0, 0.2), (0.08, 0.5), (0.22, 0.6), (0.31, 1.0), (0.34, 0.2), (fd, 0.0)])
    c = crackle(fd, rate, amp, (0.3, 1.0), 3000, 600)
    c = lp(sheet_res(c, 500, 3000) * 0.7 + c * 0.3, 1900, 4)
    bend = lp(bp(pink(fd), 600, 2000), 1700, 4) * env_curve(m, [(0, 0), (0.08, 0.2), (0.2, 0.4), (0.3, 0.2), (0.33, 0), (fd, 0)])
    flip = nz(c) * 0.75 + nz(bend) * 0.3 + nz(air(fd, 0.2, 0.06, 380)) * 0.5 + nz(air(fd, 0.315, 0.012, 650)) * 0.35
    x += at(flip * 0.55, 0.35, n)
    x += at(nz(body_thump(0.12, 170, 0.018, 0.2)) * 0.15, 0.665, n)   # 着地した紙の軽い手応え
    return finish(tame(soft(room(x, 0.18, 0.45)[:n], 5000), 15), d)


# ━━━━━━━━━━ 書き出し ━━━━━━━━━━
BRIGHT = {'charge_full', 'ui_tab', 'skill_auto', 'skill_release', 'skill_cast', 'skill_charge', 'player_heal', 'player_death', 'ranged_shot', 'melee_swing', 'enemy_windup', 'jingle_clear'}   # 澄んだ高い音が芯の音：もう一段強く丸める


def polish(x, tail_db=-42.0, bright=False):
    """全部の音に通す仕上げ（2026-11-13 開発者「数値を見直して高い音は丸めて。音楽を作った後に聴くと安っぽい音が複数あるので、音を滑らかに」）：
    1. 高い倍音を丸める：7kHz より上をなだらかに落とす（BGM の「パチパチ」と同じ原因を作らない）
    2. 刺さる帯域（2.5〜5kHz）を少し下げ、強く出る瞬間だけさらに抑える
    3. なめらかに：短い自然な響きを薄く足して、生の電子音っぽさを消す
    4. 余韻が十分小さくなった所（tail_db）で切り、立ち上がり 1.5ミリ秒・終わり 25ミリ秒をなめらかに（急に切れて「パチッ」と鳴らない）"""
    from scipy.ndimage import uniform_filter1d
    x = lp(lp(x, 7000, 2), 7500, 2)
    if bright: x = lp(x, 4200, 2)   # 澄んだ高い音は芯の高い倍音から丸める
    b = bp(x, 2500, 5000, 2)
    env = np.sqrt(uniform_filter1d(b ** 2, n_of(0.005)) + 1e-12)
    thr = 10 ** (-20 / 20) * (np.abs(x).max() + 1e-9)
    g = np.minimum(1, thr / env)
    x = x - b * ((0.5 if bright else 0.3) + 0.5 * (1 - g))
    n0 = len(x)
    x = room(x, 0.06, 0.12)
    e = np.sqrt(uniform_filter1d(x ** 2, n_of(0.02)) + 1e-12)
    over = np.where(e > e.max() * 10 ** (tail_db / 20))[0]
    end = min(len(x), max(n0 // 3, (over[-1] if len(over) else len(x)) + n_of(0.03)))
    x = x[:end].copy()
    k = min(len(x), n_of(0.025)); x[-k:] *= np.linspace(1, 0, k)
    a_ = min(len(x), n_of(0.0015)); x[:a_] *= np.linspace(0, 1, a_)
    return x


def build(name, out_dir):
    f, loud = RECIPES[name]
    sfxlib.seed(sum(map(ord, name)) * 7919)   # 名前ごとに決まった乱数（作り直しても同じ音）
    x = f()
    x = hp(x, 50)   # スピーカーで出ない低すぎる音は切る
    x = polish(x, bright=name in BRIGHT)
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
    force = '--all' in args
    if force: args.remove('--all')
    if args: names = args
    elif force or out_dir != OUT: names = list(RECIPES)
    else:
        # 名前を指定しない時は、まだファイルが無い音だけ作る（耳で決めた音を上書きしないように）
        names = [n for n in RECIPES if not os.path.exists(os.path.join(OUT, n + '.wav'))]
        if not names: print('全部の音がもうある。作り直す時は名前を指定するか --all')
    for n in names:
        if n not in RECIPES: print('知らない名前:', n); continue
        build(n, out_dir)


if __name__ == '__main__':
    main()
