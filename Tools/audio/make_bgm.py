# BGM を作る（2026-11-09・シリアスなファンタジー向け。録音素材なし）
# 作り方：倍音を1本ずつ重ねて楽器を作る（長い曲でも速い）。倍音ごとの減り方・少しのずれ・揺れ・息やはじく音・部屋の響きで、機械っぽさを減らす
#   python3 Tools/audio/make_bgm.py <名前> [--out <フォルダ>]   … 名前は SONGS の中の物（試作は sketch_ で始まる）
# 切れ目なくくり返すように作る（曲の終わりからはみ出した響きを、曲の頭に重ねる）。ステレオ・44.1kHz
# 音の名前と鳴る場面は docs/SOUND_LIST.md、方針は docs/AUDIO_PLAN.md
import os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import sfxlib
from sfxlib import SR, n_of, lp, hp, bp, pink, noise, write_wav, write_meta, limit

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Audio', 'BGM')
rng = sfxlib.rng   # sfxlib.seed で決め直される同じ乱数


def hz(name):
    """'A4' → 周波数（# と b も使える）"""
    k = {'C': -9, 'D': -7, 'E': -5, 'F': -4, 'G': -2, 'A': 0, 'B': 2}[name[0]]
    rest = name[1:]
    if rest.startswith('#'): k += 1; rest = rest[1:]
    elif rest.startswith('b'): k -= 1; rest = rest[1:]
    return 440.0 * 2 ** ((k + (int(rest) - 4) * 12) / 12)


# ━━━━━━━━━━ 楽器（1つの音を作る。戻り値はモノラル）━━━━━━━━━━
def harp(f, dur, vel=0.7):
    """竪琴：はじいた弦。高い倍音ほど早く消え、少しずれる（弦の硬さ）。はじいた瞬間の爪の音"""
    d = dur + 2.5
    n = n_of(d); t = np.arange(n) / SR
    out = np.zeros(n)
    tau0 = 2.2 * (220 / f) ** 0.4
    pos = rng.uniform(0.12, 0.2)   # はじく場所（倍音の強さが変わる）
    for k in range(1, 14):
        fk = f * k * np.sqrt(1 + 0.00025 * k * k)
        if fk > 7000: break
        a = vel * abs(np.sin(np.pi * k * pos)) / k ** 1.1
        tau = tau0 / (1 + 0.5 * (k - 1))
        out += a * np.sin(2 * np.pi * fk * t * rng.uniform(0.9995, 1.0005) + rng.uniform(0, 6.3)) * np.exp(-t / tau)
    out *= np.clip(t / 0.002, 0, 1)
    nail = bp(noise(0.015), 800, 3500) * np.exp(-np.arange(n_of(0.015)) / SR / 0.003) * vel * 0.15
    out[:len(nail)] += nail
    return out


def strings(f, dur, vel=0.5, att=0.5, rel=0.8):
    """弦の合奏：少しずつ音程のずれた3本、ゆるい揺れ（ビブラート）、ゆっくり立ち上がる"""
    d = dur + rel
    n = n_of(d); t = np.arange(n) / SR
    out = np.zeros(n)
    for v in range(3):
        det = 2 ** (rng.uniform(-7, 7) / 1200)
        vib = 1 + 0.004 * np.sin(2 * np.pi * rng.uniform(4.6, 5.6) * t + rng.uniform(0, 6.3)) * np.clip(t / 0.6, 0, 1)
        ph = 2 * np.pi * np.cumsum(f * det * vib) / SR
        for k in range(1, 30):
            if f * k > 4500: break
            a = (1 / k) * np.exp(-k * f / 2200)
            out += a * np.sin(k * ph + rng.uniform(0, 6.3))
    env = np.clip(t / att, 0, 1) ** 1.5 * np.clip((d - t) / rel, 0, 1)
    breath = lp(pink(d), 1800, 2) * 0.02   # 弓が弦をこする音
    return (out / 3 + breath) * env * vel


def flute(f, dur, vel=0.5):
    """笛：やわらかい倍音・遅れて入る揺れ・息の音・出だしの「フッ」"""
    d = dur + 0.25
    n = n_of(d); t = np.arange(n) / SR
    vib = 1 + 0.006 * np.sin(2 * np.pi * 5.0 * t + rng.uniform(0, 6.3)) * np.clip((t - 0.25) / 0.4, 0, 1)
    ph = 2 * np.pi * np.cumsum(f * vib) / SR
    tone = np.sin(ph) + 0.3 * np.sin(2 * ph + 0.4) + 0.1 * np.sin(3 * ph + 1.1) + 0.04 * np.sin(4 * ph)
    breath = bp(pink(d), f * 0.9, min(f * 4, 9000)) * 0.12
    chiff = bp(noise(0.04), f, min(f * 6, 9000)) * np.exp(-np.arange(n_of(0.04)) / SR / 0.012) * 0.6
    env = np.clip(t / 0.07, 0, 1) * np.clip((d - t) / 0.2, 0, 1) * (1 + 0.05 * np.sin(2 * np.pi * 0.7 * t))
    out = (tone + breath) * env
    out[:len(chiff)] += chiff
    return out * vel


def solo(f, dur, vel=0.5):
    """独奏の弦（ビオラくらい）：1本だけ・揺れが少し深い・弓の音・出だしは少しゆっくり"""
    d = dur + 0.5
    n = n_of(d); t = np.arange(n) / SR
    vib = 1 + 0.0055 * np.sin(2 * np.pi * rng.uniform(5.0, 5.6) * t + rng.uniform(0, 6.3)) * np.clip((t - 0.15) / 0.5, 0, 1)
    ph = 2 * np.pi * np.cumsum(f * vib) / SR
    out = np.zeros(n)
    for k in range(1, 24):
        if f * k > 5000: break
        # 胴の響き（450Hz・1kHz あたりが少し強い）で、ただの波に聞こえないように
        body = 1 + 0.6 * np.exp(-((f * k - 450) / 200) ** 2) + 0.4 * np.exp(-((f * k - 1000) / 300) ** 2)
        out += (1 / k ** 0.9) * np.exp(-k * f / 3000) * body * np.sin(k * ph + rng.uniform(0, 6.3))
    bow = lp(hp(pink(d), 500, 2), 3000, 2) * 0.05
    env = np.clip(t / 0.18, 0, 1) ** 1.3 * np.clip((d - t) / 0.45, 0, 1) * (1 + 0.06 * np.sin(2 * np.pi * 0.5 * t))
    return (out * 0.35 + bow) * env * vel


def cello(f, dur, vel=0.5):
    """低い弦：ゆっくりふくらんで支える"""
    return strings(f, dur, vel, att=0.8, rel=1.0) * 1.2


def pizz(f, vel=0.6):
    """はじく低い弦：竪琴より短く太い。胴の響き（220Hz あたり）"""
    d = 1.2
    n = n_of(d); t = np.arange(n) / SR
    tau0 = 0.45 * (110 / f) ** 0.3
    out = np.zeros(n)
    for k in range(1, 12):
        fk = f * k * np.sqrt(1 + 0.0004 * k * k)
        if fk > 4000: break
        body = 1 + 0.8 * np.exp(-((fk - 220) / 120) ** 2)
        out += (abs(np.sin(np.pi * k * 0.22)) / k) * body * np.sin(2 * np.pi * fk * t + rng.uniform(0, 6.3)) * np.exp(-t / (tau0 / (1 + 0.6 * (k - 1))))
    out *= np.clip(t / 0.003, 0, 1)
    thump = lp(noise(0.02), 600, 2) * np.exp(-np.arange(n_of(0.02)) / SR / 0.005) * 0.3
    out[:len(thump)] += thump
    return out * vel


def hand_drum(vel=0.6, low=True):
    """手で叩く太鼓（効果音の太鼓の部品）：low は胴を叩く「ドン」、そうでなければ縁の「タッ」"""
    import make_se
    if low:
        x = make_se.drum(0.6, 70, 0.45 * vel + 0.2, 0.22)
    else:
        x = make_se.plate(0.2, 330, 0.02, 2.0, 12) * 0.7 + make_se.membrane(0.2, 210, 0.03, 1.5, 0.03, 16) * 0.5
    return lp(x / (np.abs(x).max() + 1e-9), 5000, 2) * vel


def tremolo(f, dur, vel=0.4):
    """細かく刻む弦（弓を速く往復させる）：大きさが速く揺れる（揺れの間合いは少し不規則）"""
    x = strings(f, dur, 1.0, att=0.15, rel=0.4)
    t = np.arange(len(x)) / SR
    rate = 11 * (1 + 0.04 * np.sin(2 * np.pi * 0.7 * t + rng.uniform(0, 6.3)))
    am = 0.55 + 0.45 * np.abs(np.sin(np.pi * np.cumsum(rate) / SR))
    return x * am * vel


def low_horn(f, dur, vel=0.4):
    """低い角笛（Wave の角笛と同じ部品）"""
    import make_se
    return make_se.horn(dur, f, 0.5, 0.25, 700) * vel


def rumble(dur, vel=0.3):
    """地鳴り（地震の多い大陸）：とても低い音がふくらんで引く"""
    n = n_of(dur)
    x = lp(pink(dur), 110, 4) * np.sin(np.pi * np.arange(n) / n) ** 1.5
    x = x / (np.abs(x).max() + 1e-9)
    return (x + lp(noise(dur), 300, 2) * np.sin(np.pi * np.arange(n) / n) ** 2 * 0.05) * vel


def waves(dur, vel=0.2, period=7.5, edge=0.0):
    """打ち寄せる波：ノイズがゆっくりふくらんで引く（period 秒で1回）。
    edge 秒の頭と終わりをなめらかに出入りさせる（曲の長さ＋edge で置くと、はみ出した終わりが頭に重なり、切れ目なくつながる）"""
    n = n_of(dur); t = np.arange(n) / SR
    env = (0.35 + 0.65 * np.clip(np.sin(2 * np.pi * t / period + rng.uniform(0, 6.3)), 0, 1) ** 2)
    if edge > 0: env = env * np.clip(t / edge, 0, 1) ** 0.5 * np.clip((dur - t) / edge, 0, 1) ** 0.5
    x = lp(pink(dur), 1600, 2) * env + lp(hp(noise(dur), 2000, 2), 5000, 2) * env ** 3 * 0.15
    return x / (np.abs(x).max() + 1e-9) * vel


def leaves(dur, vel=0.1, edge=0.0):
    """葉ずれ：風が通るたびに、細かい葉の音（紙の音の部品）がふくらむ"""
    import make_se
    n = n_of(dur); t = np.arange(n) / SR
    gust = 0.25 + 0.75 * np.clip(lp(rng.standard_normal(n), 0.4, 2) / 0.02, 0, 1)
    c = make_se.crackle(dur, 900 * gust, gust, (0.3, 1.0), 3500, 700)
    x = lp(c, 3500, 2) + lp(pink(dur), 1200, 2) * gust * 0.3
    if edge > 0: x = x * np.clip(t / edge, 0, 1) ** 0.5 * np.clip((dur - t) / edge, 0, 1) ** 0.5
    return x / (np.abs(x).max() + 1e-9) * vel


def bird(vel=0.05):
    """遠くの小鳥：短い口笛のような音が上がって下がる（2〜4回さえずる）。遠いので小さく、高い音は落とす"""
    out = []
    f0 = rng.uniform(2200, 3000)
    for i in range(rng.integers(2, 5)):
        d = rng.uniform(0.05, 0.09)
        n = n_of(d); t = np.arange(n) / SR
        f = f0 * (1 + 0.25 * np.sin(np.pi * t / d)) * (1 + 0.01 * np.sin(2 * np.pi * 35 * t))
        ph = 2 * np.pi * np.cumsum(f) / SR
        out.append((np.sin(ph) + 0.15 * np.sin(2 * ph)) * np.sin(np.pi * t / d) ** 2)
        out.append(np.zeros(n_of(rng.uniform(0.04, 0.09))))
    x = np.concatenate(out)
    return lp(x, 3800, 2) * vel


def twig(vel=0.1):
    """枝が折れる「パキッ」（遠く・小さく）"""
    import make_se
    x = make_se.plate(0.1, rng.uniform(500, 800), 0.008, 1.2, 10)
    return lp(x / (np.abs(x).max() + 1e-9), 3000, 2) * vel


def beast_call(vel=0.08):
    """遠くの獣の鳴き声（鹿のような、下がっていく呼び声）。遠くの部屋の響きは曲の残響に任せる"""
    import make_se
    d = 1.2
    f = 330 * np.exp(-np.arange(n_of(d)) / SR / 0.9) + 140
    x = make_se.horn(d, f, 0.4, 0.15, 600)
    return lp(x, 1800, 2) * vel


def owl(vel=0.06):
    """遠くのふくろう「ホー…ホホー」（低い口笛のような音。遠いので小さく、こもらせる）"""
    out = []
    for d, f0 in ((0.45, 390), (0.12, 0), (0.18, 370), (0.08, 0), (0.5, 360)):
        n = n_of(d)
        if f0 == 0: out.append(np.zeros(n)); continue
        t = np.arange(n) / SR
        f = f0 * (1 + 0.03 * np.sin(np.pi * t / d)) * (1 - 0.03 * t / d)
        ph = 2 * np.pi * np.cumsum(f) / SR
        x = (np.sin(ph) + 0.08 * np.sin(2 * ph)) * np.sin(np.pi * t / d) ** 1.5 + bp(noise(d), f0, f0 * 3) * 0.08 * np.sin(np.pi * t / d)
        out.append(x)
    return lp(np.concatenate(out), 1500, 2) * vel


def growl(dur=1.2, vel=0.08):
    """獣の低いうなり声（敵の「ためる」効果音と同じ作り：揺れる声帯の低い音）。遠くにいるように小さく、こもらせる"""
    import make_se
    n = n_of(dur)
    f = rng.uniform(65, 85) * (1 + 0.1 * np.sin(np.pi * np.arange(n) / n)) * make_se.turb(n, 6, 0.1)
    v = make_se.pulses(f, dur, 0.06, 0.4) * make_se.turb(n, 20, 0.8)
    v = make_se.formant(v, [400, 900, 2000], [200, 300, 400], [1, 0.5, 0.15]) + bp(noise(dur), 250, 1200) * 0.04
    v = v * np.sin(np.pi * np.arange(n) / n) ** 1.2
    return lp(v / (np.abs(v).max() + 1e-9), 1800, 2) * vel


def breath(dur=1.0, vel=0.05):
    """大きな獣の息づかい（吸って吐く。こもったノイズ）"""
    n = n_of(dur); t = np.arange(n) / SR
    env = np.sin(np.pi * t / dur) ** 2
    x = lp(hp(pink(dur), 150, 2), 900, 2) * env
    return x / (np.abs(x).max() + 1e-9) * vel


def drip(vel=0.05):
    """しずくが落ちる「ポチャ」（高さが少し上がる水の音）"""
    d = 0.18
    n = n_of(d); t = np.arange(n) / SR
    f0 = rng.uniform(700, 1100)
    f = f0 * (1 + 0.6 * (1 - np.exp(-t / 0.03)))
    x = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.04)
    return lp(x, 2500, 2) * vel


def brook(dur, vel=0.1, edge=0.0):
    """川のせせらぎ：浅い流れのこもったざわめきに、小さな泡がはじける「ポコ」が細かく重なる（高い音は落として耳に刺さらないように）"""
    n = n_of(dur); t = np.arange(n) / SR
    swell = 0.7 + 0.3 * np.sin(2 * np.pi * t / rng.uniform(5, 8) + rng.uniform(0, 6.3))
    x = bp(pink(dur), 250, 2200) * swell * 0.5
    bub = np.zeros(n)
    for _ in range(int(dur * 28)):
        d = rng.uniform(0.015, 0.05)
        m = n_of(d); tt = np.arange(m) / SR
        f0 = rng.uniform(450, 1900)
        f = f0 * (1 + 0.7 * (1 - np.exp(-tt / 0.008)))
        i = rng.integers(0, max(1, n - m))
        bub[i:i + m] += np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-tt / (d * 0.35)) * rng.lognormal(0, 0.5)
    x = x / (np.abs(x).max() + 1e-9) + lp(bub / (np.abs(bub).max() + 1e-9), 2800, 2) * 0.6
    if edge > 0: x = x * np.clip(t / edge, 0, 1) ** 0.5 * np.clip((dur - t) / edge, 0, 1) ** 0.5
    return x / (np.abs(x).max() + 1e-9) * vel


def bell(f, dur, vel=0.4):
    """水晶の鐘（効果音の水晶と同じ仲間）"""
    d = 3.0
    x = sfxlib.resonate(sfxlib.pad(sfxlib.strike(0.35), n_of(d)), f, 1.2, 'crystal', 0.004)
    return lp(x / (np.abs(x).max() + 1e-9), 4000, 2) * vel


def wind(dur, vel=0.2):
    """ゆっくり流れる風"""
    n = n_of(dur)
    x = sfxlib.swish(dur, 300, 900, 1.2, 0.5, 0.6)
    return x / (np.abs(x).max() + 1e-9) * vel



# ── 2章（エルフの森）の楽器（2026-11-09）：1章の楽器（竪琴・手太鼓）と音色で分けるため ──
VOWELS = {'a': [(750, 1.0, 120), (1150, 0.5, 140), (2800, 0.1, 250)],   # 「アー」
          'o': [(450, 1.0, 90), (800, 0.45, 110), (2800, 0.06, 250)],   # 「オー」
          'u': [(320, 1.0, 80), (800, 0.25, 100), (2300, 0.04, 200)]}   # 「ウー」（3章のドワーフの低い声）


def choir(f, dur, vel=0.4, vowel='a', voices=5, att=0.35):
    """エルフの声（合唱）：のどの音の倍音を、口の形（母音の響き）で強めたり弱めたりする。少しずつずれた5人・遅れて入る揺れ・息の音"""
    d = dur + 0.9
    n = n_of(d); t = np.arange(n) / SR
    fm = VOWELS[vowel]
    out = np.zeros(n)
    for v in range(voices):
        det = 2 ** (rng.uniform(-9, 9) / 1200)
        vib = 1 + 0.005 * np.sin(2 * np.pi * rng.uniform(4.8, 5.6) * t + rng.uniform(0, 6.3)) * np.clip((t - 0.3) / 0.6, 0, 1)
        ph = 2 * np.pi * np.cumsum(f * det * vib) / SR
        drift = 1 + 0.12 * np.sin(2 * np.pi * rng.uniform(0.2, 0.5) * t + rng.uniform(0, 6.3))
        for k in range(1, 40):
            fk = f * k
            if fk > 4200: break
            a = sum(g * np.exp(-((fk - F) / bw) ** 2) for F, g, bw in fm) + 0.03
            out += a / k ** 0.6 * np.sin(k * ph + rng.uniform(0, 6.3)) * drift
    out /= voices
    air = bp(pink(d), fm[0][0] * 0.8, fm[1][0] * 2) * 0.04
    env = np.clip(t / att, 0, 1) ** 1.5 * np.clip((d - t) / 0.8, 0, 1)
    return lp((out * 0.6 + air) * env, 4500, 2) * vel * 6.0   # 6倍：弦の合奏と同じ vel で同じくらいの大きさ


def lute(f, vel=0.6):
    """リュート：指ではじく小さな弦の楽器。竪琴より短く、木の胴の響き（280Hz・550Hz あたり）がある"""
    d = 2.0
    n = n_of(d); t = np.arange(n) / SR
    tau0 = 0.9 * (220 / f) ** 0.3
    pos = rng.uniform(0.11, 0.16)
    out = np.zeros(n)
    for k in range(1, 15):
        fk = f * k * np.sqrt(1 + 0.0002 * k * k)
        if fk > 6000: break
        body = 1 + 0.7 * np.exp(-((fk - 280) / 120) ** 2) + 0.4 * np.exp(-((fk - 550) / 160) ** 2)
        out += abs(np.sin(np.pi * k * pos)) / k * np.exp(-fk / 3500) * body * np.sin(2 * np.pi * fk * t + rng.uniform(0, 6.3)) * np.exp(-t / (tau0 / (1 + 0.8 * (k - 1))))
    out *= np.clip(t / 0.0025, 0, 1)
    pick = bp(noise(0.012), 500, 2500) * np.exp(-np.arange(n_of(0.012)) / SR / 0.003) * 0.12
    out[:len(pick)] += pick
    import make_se
    return lp(make_se.tame(out, 10), 4500, 2) * vel * 1.4   # 竪琴と同じくらいの大きさに


def dulcimer(f, vel=0.5):
    """ハンマーダルシマー：2本1組の弦を小さな槌で叩く。2本のわずかなずれでうなり、きらきら長く残る（槌が当たる時間は2.5ミリ秒。耳に刺さる帯は抑える）"""
    d = 3.0
    n = n_of(d); t = np.arange(n) / SR
    tau0 = 1.6 * (440 / f) ** 0.4
    out = np.zeros(n)
    for c in (-3, 3):
        det = 2 ** (c / 1200)
        for k in range(1, 12):
            fk = f * det * k * np.sqrt(1 + 0.0003 * k * k)
            if fk > 6500: break
            a = abs(np.sin(np.pi * k * 0.11)) / k ** 0.8 * np.exp(-fk / 3000)
            out += a * np.sin(2 * np.pi * fk * t + rng.uniform(0, 6.3)) * np.exp(-t / (tau0 / (1 + 0.35 * (k - 1))))
    out *= np.clip(t / 0.0025, 0, 1) * 0.5
    thump = lp(noise(0.01), 1500, 2) * np.exp(-np.arange(n_of(0.01)) / SR / 0.002) * 0.08
    out[:len(thump)] += thump
    import make_se
    return lp(make_se.tame(out, 10), 6000, 2) * vel * 1.8   # 竪琴と同じくらいの大きさに


def shaker(vel=0.1, dur=0.12):
    """木の実の鳴子（シャカッ）：細かい粒がこすれる音。耳に刺さる帯は抑えて小さく"""
    import make_se
    n = n_of(dur); t = np.arange(n) / SR
    env = np.clip(t / 0.02, 0, 1) * np.exp(-np.clip(t - 0.02, 0, None) / 0.035)
    x = bp(noise(dur), 1500, 6000) * env * (0.6 + 0.4 * rng.random(n))
    x = lp(make_se.tame(x, 12), 6500, 2)
    return x / (np.abs(x).max() + 1e-9) * vel


def wood(vel=0.2):
    """木の拍子木（コッ）：小さな木の板を叩く"""
    import make_se
    x = make_se.plate(0.15, rng.uniform(720, 780), 0.025, 2.5, 10)
    return lp(x / (np.abs(x).max() + 1e-9), 4000, 2) * vel


def finger_drum(vel=0.3):
    """指で叩く小さな枠太鼓（トン）：手太鼓より高く軽い"""
    import make_se
    x = make_se.membrane(0.3, rng.uniform(230, 250), 0.06, 4, 0.03, 16)
    return lp(x / (np.abs(x).max() + 1e-9), 4000, 2) * vel



# ── 3章（ドワーフの鉱山）の楽器（2026-11-09）：金属・炉・力強さ。1・2章の楽器（竪琴・笛・ダルシマー・リュート）は使わない ──
def forge(vel=0.3, f0=None):
    """金床を金槌で打つ「カーン」：重い金属の響き。耳に刺さる帯は強く抑える"""
    import make_se
    x = make_se.anvil(1.2, f0 or rng.uniform(560, 640), 0.5, 2.5)
    x = lp(make_se.tame(x, 16), 3500, 2)
    return x / (np.abs(x).max() + 1e-9) * vel


def war_drum(vel=0.4):
    """大きな戦太鼓「ドォン」：手太鼓よりずっと低く重い"""
    import make_se
    x = make_se.drum(1.2, rng.uniform(42, 46), 0.7, 0.55)
    return x / (np.abs(x).max() + 1e-9) * vel


def dwarf_choir(f, dur, vel=0.4, vowel='o', att=0.2):
    """ドワーフの男声合唱：低い声が8人。揺れはゆっくり小さめ（力強く太い）"""
    return choir(f, dur, vel, vowel, 8, att)


def brass(f, dur, vel=0.4, att=0.08):
    """金管の角笛（ドワーフの戦の角笛）：吹き始めは柔らかく、音がふくらむと高い倍音が増えて明るく太くなる。唇の震える出だし"""
    import make_se
    d = dur + 0.4
    n = n_of(d); t = np.arange(n) / SR
    env = np.clip(t / att, 0, 1) ** 1.2 * np.clip((d - t) / 0.35, 0, 1)
    vib = 1 + 0.003 * np.sin(2 * np.pi * 4.8 * t + rng.uniform(0, 6.3)) * np.clip((t - 0.3) / 0.5, 0, 1)
    out = np.zeros(n)
    for v in range(2):
        ph = 2 * np.pi * np.cumsum(f * 2 ** (rng.uniform(-5, 5) / 1200) * vib) / SR
        for k in range(1, 30):
            if f * k > 4000: break
            out += (1 / k) * env ** (1 + 0.25 * (k - 1)) * np.sin(k * ph + rng.uniform(0, 6.3))   # 高い倍音ほど遅れてふくらむ
    buzz = bp(noise(0.04), f, min(f * 5, 3000)) * np.exp(-np.arange(n_of(0.04)) / SR / 0.012) * 0.15
    out[:len(buzz)] += buzz
    return lp(make_se.tame(out / 2, 8), 4000, 2) * vel


def drone(f, dur, vel=0.2):
    """うなる持続音（バグパイプ・ハーディガーディのような、葦の震える低い音）：細い脈の倍音を、胴の響きで色づける"""
    import make_se
    d = dur + 0.5
    n = n_of(d); t = np.arange(n) / SR
    wob = 1 + 0.002 * np.sin(2 * np.pi * 0.3 * t + rng.uniform(0, 6.3))
    ph = 2 * np.pi * np.cumsum(f * wob) / SR
    out = np.zeros(n)
    for k in range(1, 40):
        fk = f * k
        if fk > 3500: break
        body = 1 + 1.2 * np.exp(-((fk - 550) / 200) ** 2) + 0.4 * np.exp(-((fk - 1200) / 300) ** 2)
        out += body / k ** 0.6 * np.sin(k * ph + rng.uniform(0, 6.3))
    env = np.clip(t / 0.3, 0, 1) * np.clip((d - t) / 0.4, 0, 1)
    return lp(make_se.tame(out * env, 14), 2200, 2) * vel * 0.06   # 2026-11-09 大きいと言われたので半分以下に。曲の中でも控えめに（vel 0.5 前後）



# ── 4章（蒸気機関の雪国）の楽器（2026-11-09）：雪原の冷たさと、蒸気機関・歯車の工業。1〜3章の主役の楽器は使わない ──
def celesta(f, vel=0.2):
    """チェレスタ（オルゴールのような鍵盤の鈴）：雪の粒のように冷たく澄んだ音。高い倍音は少なく、耳に刺さる帯は抑える"""
    import make_se
    d = 2.2
    n = n_of(d); t = np.arange(n) / SR
    out = np.zeros(n)
    for k, a, tau in ((1, 1.0, 1.1), (2, 0.25, 0.5), (3, 0.08, 0.25), (4.2, 0.05, 0.12)):
        out += a * np.sin(2 * np.pi * f * k * t + rng.uniform(0, 6.3)) * np.exp(-t / tau)
    out *= np.clip(t / 0.003, 0, 1)
    tap = lp(noise(0.01), 2000, 2) * np.exp(-np.arange(n_of(0.01)) / SR / 0.002) * 0.05
    out[:len(tap)] += tap
    return lp(make_se.tame(out, 10), 5000, 2) * vel


def fiddle(f, dur, vel=0.4):
    """北の国のフィドル：明るく少しざらついた独奏の弦。響き弦（触れていない弦）がうっすら共鳴して、雪原のような冷たい広がり"""
    import make_se
    d = dur + 0.5
    n = n_of(d); t = np.arange(n) / SR
    vib = 1 + 0.006 * np.sin(2 * np.pi * rng.uniform(5.5, 6.2) * t + rng.uniform(0, 6.3)) * np.clip((t - 0.2) / 0.4, 0, 1)
    ph = 2 * np.pi * np.cumsum(f * vib) / SR
    out = np.zeros(n)
    for k in range(1, 28):
        if f * k > 5000: break
        body = 1 + 0.7 * np.exp(-((f * k - 600) / 250) ** 2) + 0.5 * np.exp(-((f * k - 1800) / 400) ** 2)
        out += (1 / k ** 0.85) * body * np.sin(k * ph + rng.uniform(0, 6.3))
    sym = sum(np.sin(2 * np.pi * fs * t + rng.uniform(0, 6.3)) * 0.04 for fs in (hz('D4'), hz('A4'), hz('D5')))   # 響き弦
    bow = lp(hp(pink(d), 800, 2), 4000, 2) * 0.06
    env = np.clip(t / 0.08, 0, 1) * np.clip((d - t) / 0.4, 0, 1)
    return lp(make_se.tame((out * 0.3 + bow) * env + sym * np.clip(t / 0.3, 0, 1) * np.clip((d - t) / 1.0, 0, 1), 8), 5000, 2) * vel


def organ(f, dur, vel=0.3):
    """蒸気オルガン（葦が鳴るふいごの鍵盤）：ふくらんで鳴り続ける、少しうなる和音の音。合唱の代わりに和音を支える"""
    import make_se
    d = dur + 0.4
    n = n_of(d); t = np.arange(n) / SR
    out = np.zeros(n)
    for det in (-4, 4):
        ph = 2 * np.pi * f * 2 ** (det / 1200) * t + rng.uniform(0, 6.3)
        for k in range(1, 20):
            if f * k > 3500: break
            reed = 1 + 0.8 * np.exp(-((f * k - 900) / 300) ** 2)
            out += reed / k * np.sin(k * ph)
    env = np.clip(t / 0.12, 0, 1) * np.clip((d - t) / 0.3, 0, 1) * (1 + 0.04 * np.sin(2 * np.pi * 5.5 * t))
    return lp(make_se.tame(out * env / 2, 8), 3500, 2) * vel * 0.2


def snare(vel=0.2, roll=False):
    """軍の小太鼓（陣形を組む兵の行進）：張った皮と響き線の「タッ」。耳に刺さる帯は強く抑える"""
    import make_se
    d = 0.25
    n = n_of(d); t = np.arange(n) / SR
    skin = make_se.membrane(d, rng.uniform(190, 210), 0.05, 2.5, 0.03, 14)
    wires = bp(noise(d), 1500, 6000) * np.exp(-t / 0.06)
    x = skin / (np.abs(skin).max() + 1e-9) * 0.7 + wires * 0.5
    x = lp(make_se.tame(x, 16), 4500, 2)
    return x / (np.abs(x).max() + 1e-9) * vel


def piston(vel=0.15):
    """蒸気機関の息「シュッ」：弁が開いて蒸気が吐き出る（こもった短い息）"""
    import make_se
    d = 0.22
    n = n_of(d); t = np.arange(n) / SR
    env = np.clip(t / 0.01, 0, 1) * np.exp(-t / 0.06)
    x = bp(noise(d), 400, 3000) * env + lp(noise(d), 200, 2) * env * 0.6
    x = lp(make_se.tame(x, 14), 3500, 2)
    return x / (np.abs(x).max() + 1e-9) * vel


def tick(vel=0.1, high=True):
    """歯車・時計の「チッ」「カッ」：小さな金具の短い音"""
    import make_se
    x = make_se.metal_bit(0.06, 1400 if high else 900, 0.012, 2.2, 10)
    x = lp(make_se.tame(x, 16), 3800, 2)
    return x / (np.abs(x).max() + 1e-9) * vel


def whistle(f=520, dur=1.2, vel=0.12):
    """汽笛（遠くの機関車）：息まじりの柔らかい笛。高さを少しずらした3つの管が重なる"""
    d = dur + 0.3
    n = n_of(d); t = np.arange(n) / SR
    env = np.clip(t / 0.15, 0, 1) * np.clip((d - t) / 0.3, 0, 1)
    out = sum(np.sin(2 * np.pi * f * r * t) + 0.15 * np.sin(4 * np.pi * f * r * t) for r in (1, 1.26, 1.5))
    breath_n = bp(pink(d), f * 0.8, f * 3) * 0.4
    return lp((out / 3 + breath_n) * env, 3000, 2) * vel


# ━━━━━━━━━━ 曲を組み立てる ━━━━━━━━━━
class Song:
    """拍で音を置いていき、最後に切れ目なくくり返す形にする"""
    def __init__(self, bpm, bars, beats=4):
        self.beat = 60 / bpm
        self.L = n_of(bars * beats * self.beat)
        self.tail = n_of(6.0)
        self.buf = np.zeros((self.L + self.tail, 2))

    def add(self, beat_pos, mono, pan=0.0, gain=1.0):
        """beat_pos 拍目に置く。pan：-1 左〜1 右"""
        i = int(beat_pos * self.beat * SR)
        m = mono[:max(0, len(self.buf) - i)]
        l = np.cos((pan + 1) * np.pi / 4); r = np.sin((pan + 1) * np.pi / 4)
        self.buf[i:i + len(m), 0] += m * l * gain
        self.buf[i:i + len(m), 1] += m * r * gain

    def render(self, wet=0.28, size=2.6):
        x = self.buf
        # 左右で少し違う残響（広がり）
        wl = sfxlib.reverb(x[:, 0], size, 1.0, 5000)[:len(x)]
        wr = sfxlib.reverb(x[:, 1], size, 1.0, 5000)[:len(x)]
        y = np.stack([x[:, 0] * (1 - wet * 0.5) + (wl - x[:, 0] * 0.5) * wet,
                      x[:, 1] * (1 - wet * 0.5) + (wr - x[:, 1] * 0.5) * wet], 1)
        y = np.stack([hp(y[:, 0], 40), hp(y[:, 1], 40)], 1)   # 低すぎる音を削る（つなぎ目を作る前に。後でやると頭で段差ができる）
        # 切れ目なくくり返す：曲の終わりからはみ出した分を、頭に重ねる
        out = y[:self.L].copy()
        out[:self.tail] += y[self.L:self.L + self.tail]
        return out


def master_gain(x, target_db=-16.0):
    """大きさを揃える倍率（BGM は効果音より小さめ）"""
    return 10 ** ((target_db - sfxlib.loudness(x.mean(1), win=0.4, phone=True)) / 20)


def master(x, target_db=-16.0, gain=None):
    """大きさを揃える。gain を渡すとその倍率を使う（重ねる音を元の曲と同じ倍率にする時）。上限 -1dB"""
    x = x * (master_gain(x, target_db) if gain is None else gain)
    pk = np.abs(x).max()
    if pk > 0.89: x = np.tanh(x / 0.89) * 0.89
    return x


SONGS = {}


def song(name):
    def deco(f):
        SONGS[name] = f
        return f
    return deco


def arp(s, start, chord, pattern, step, vel=0.5, pan=-0.3):
    """竪琴の分散和音：chord の音を pattern の順に step 拍ずつ"""
    for i, k in enumerate(pattern):
        s.add(start + i * step, harp(hz(chord[k]), step * 2, vel * rng.uniform(0.85, 1.0)), pan + rng.uniform(-0.1, 0.1))


# ━━━━━━━━━━ ホームの試作（2026-11-09）━━━━━━━━━━
@song('sketch_home_a')
def sketch_home_a():
    """A 静かな拠点：竪琴の分散和音と弦の和音、低い弦（ラの短調・72）"""
    s = Song(72, 8)
    prog = [('A2', 'E3', 'A3', 'C4', 'E4'), ('F2', 'C3', 'F3', 'A3', 'C4'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('G2', 'D3', 'G3', 'B3', 'D4'),
            ('A2', 'E3', 'A3', 'C4', 'E4'), ('F2', 'C3', 'F3', 'A3', 'C4'), ('E2', 'B2', 'E3', 'G#3', 'B3'), ('A2', 'E3', 'A3', 'C4', 'E4')]
    for b, ch in enumerate(prog):
        st = b * 4
        arp(s, st, ch, [1, 2, 3, 4, 3, 2, 3, 2], 0.5, 0.45)
        for k in (2, 3, 4):
            s.add(st, strings(hz(ch[k]), 4.0 * s.beat, 0.12), rng.uniform(0.2, 0.5))
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.25), -0.1)
    return s.render(0.3, 2.8)


@song('sketch_home_b')
def sketch_home_b():
    """B 温かい炉辺：竪琴の伴奏に笛のやさしい旋律（レのドリア・84）"""
    s = Song(84, 8)
    prog = [('D3', 'A3', 'D4', 'F4'), ('C3', 'G3', 'C4', 'E4'), ('D3', 'A3', 'D4', 'F4'), ('C3', 'G3', 'C4', 'E4'),
            ('Bb2', 'F3', 'Bb3', 'D4'), ('C3', 'G3', 'C4', 'E4'), ('D3', 'A3', 'D4', 'F4'), ('D3', 'A3', 'D4', 'F4')]
    for b, ch in enumerate(prog):
        st = b * 4
        arp(s, st, ch, [0, 1, 2, 3, 2, 1], 2 / 3, 0.4, -0.35)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.2), -0.1)
        s.add(st, strings(hz(ch[2]), 4.0 * s.beat, 0.06), 0.4)
    mel = [(0, 'A4', 1.5), (1.5, 'G4', 0.5), (2, 'F4', 1), (3, 'E4', 1), (4, 'D4', 2), (6, 'E4', 1), (7, 'F4', 1),
           (8, 'G4', 1.5), (9.5, 'A4', 0.5), (10, 'G4', 1), (11, 'E4', 1), (12, 'C4', 3), (15, 'D4', 1),
           (16, 'F4', 1.5), (17.5, 'G4', 0.5), (18, 'A4', 1), (19, 'C5', 1), (20, 'Bb4', 2), (22, 'A4', 1), (23, 'G4', 1),
           (24, 'E4', 1.5), (25.5, 'F4', 0.5), (26, 'E4', 1), (27, 'C4', 1), (28, 'D4', 4)]
    for p, nn, l in mel:
        s.add(p, flute(hz(nn), l * s.beat * 0.95, 0.22), 0.25)
    return s.render(0.3, 2.4)


@song('sketch_home_c')
def sketch_home_c():
    """C 神秘：低い持続音、水晶の鐘がまばらに、風、弦がふくらむ（ラ・60）"""
    s = Song(60, 8)
    for b in range(0, 8, 2):
        s.add(b * 4, cello(hz('A1'), 8.2 * s.beat, 0.28), -0.1)
        s.add(b * 4, cello(hz('E2'), 8.2 * s.beat, 0.18), 0.1)
    for b, ch in enumerate([('A3', 'C4', 'E4'), ('F3', 'A3', 'C4'), ('G3', 'B3', 'D4'), ('E3', 'G#3', 'B3')]):
        for k in ch:
            s.add(b * 8 + 1, strings(hz(k), 6.5 * s.beat, 0.07, att=2.0, rel=2.0), rng.uniform(-0.5, 0.5))
    scale = ['A4', 'C5', 'D5', 'E5', 'G5', 'A5', 'C6']
    t = 0.5
    while t < 31:
        s.add(t, bell(hz(scale[rng.integers(len(scale))]), 3.0, 0.16 * rng.uniform(0.6, 1.0)), rng.uniform(-0.7, 0.7))
        t += rng.choice([1.5, 2, 2.5, 3])
    for b in range(0, 32, 8):
        s.add(b, wind(8 * s.beat, 0.08), rng.uniform(-0.5, 0.5))
    return s.render(0.4, 3.5)


# ━━━━━━━━━━ ホーム（2026-11-09。試作 A「静かな拠点」から）━━━━━━━━━━
@song('bgm_home')
def bgm_home():
    """ホーム：静かな拠点。ラの短調・72・32小節（約1分47秒）で切れ目なくくり返す。
    1〜8 竪琴の分散和音・弦の和音・低い弦 → 9〜16 同じ和音に独奏の弦のゆっくりした旋律 →
    17〜24 和音が変わって少し開ける（竪琴は上へ広がる・弦がふくらむ・水晶の鐘）→ 25〜32 竪琴と低い弦だけで静かに。最後のミの和音から頭のラへ戻る"""
    s = Song(72, 32)
    A = [('A2', 'E3', 'A3', 'C4', 'E4'), ('F2', 'C3', 'F3', 'A3', 'C4'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('G2', 'D3', 'G3', 'B3', 'D4'),
         ('A2', 'E3', 'A3', 'C4', 'E4'), ('F2', 'C3', 'F3', 'A3', 'C4'), ('E2', 'B2', 'E3', 'G#3', 'B3'), ('A2', 'E3', 'A3', 'C4', 'E4')]
    B = [('D3', 'A3', 'D4', 'F4', 'A4'), ('A2', 'E3', 'A3', 'C4', 'E4'), ('F2', 'C3', 'F3', 'A3', 'C4'), ('E2', 'B2', 'E3', 'G#3', 'B3'),
         ('D3', 'A3', 'D4', 'F4', 'A4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('E2', 'B2', 'E3', 'G#3', 'B3')]
    prog = A + A + B + A
    for b, ch in enumerate(prog):
        st = b * 4
        sec = b // 8
        if sec == 2:   # 開ける所：竪琴は上へ広がる
            arp(s, st, ch, [0, 1, 2, 3, 4, 3, 2, 1], 0.5, 0.42)
        elif sec == 3:   # 静かに：竪琴は少なく
            arp(s, st, ch, [1, 2, 3, 4, 3, 2, 3, 2], 0.5, 0.36)
        else:
            arp(s, st, ch, [1, 2, 3, 4, 3, 2, 3, 2], 0.5, 0.45)
        if sec != 3:
            for k in (2, 3, 4):
                s.add(st, strings(hz(ch[k]), 4.0 * s.beat, 0.15 if sec == 2 else 0.12), rng.uniform(0.2, 0.5))
        else:
            s.add(st, strings(hz(ch[2]), 4.0 * s.beat, 0.07), 0.3)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.25), -0.1)
    # 9〜16 小節：独奏の弦（控えめ・ゆっくり）
    mel2 = [(0, 'E4', 2), (2, 'A4', 2), (4, 'C5', 3), (7, 'A4', 1), (8, 'G4', 2), (10, 'E4', 2), (12, 'D4', 3),
            (16, 'E4', 2), (18, 'A4', 1), (19, 'B4', 1), (20, 'C5', 2), (22, 'D5', 1), (23, 'C5', 1), (24, 'B4', 3), (27, 'G#4', 1), (28, 'A4', 4)]
    for p, nn, l in mel2:
        s.add(32 + p, solo(hz(nn), l * s.beat * 0.97, 0.2), 0.15)
    # 17〜24 小節：少し高く、気持ちが動く
    mel3 = [(0, 'F4', 2), (2, 'A4', 2), (4, 'C5', 2), (6, 'E5', 2), (8, 'D5', 2), (10, 'C5', 1), (11, 'A4', 1), (12, 'B4', 4),
            (16, 'A4', 2), (18, 'D5', 2), (20, 'D5', 2), (22, 'B4', 2), (24, 'C5', 2), (26, 'E5', 2), (28, 'D5', 2), (30, 'B4', 1), (31, 'G#4', 1)]
    for p, nn, l in mel3:
        s.add(64 + p, solo(hz(nn), l * s.beat * 0.97, 0.22), 0.15)
    # 水晶の鐘（開ける所と、静かな所の頭に少し）
    for p, nn in ((64, 'A5'), (72, 'E5'), (80, 'D5'), (88, 'E5'), (96, 'A5'), (112, 'E5')):
        s.add(p + 0.02, bell(hz(nn), 3.0, 0.1), rng.uniform(-0.6, 0.6))
    return s.render(0.3, 2.8)


# ━━━━━━━━━━ 0章の戦闘の試作（2026-11-09）━━━━━━━━━━
# 0章：主人公が封印されていた海の底が干上がった所。敵は見回りの村人（本当に目覚めるとは誰も思っていない）。地震の多い「地図のない大陸」
# 効果音（当たる音・水晶）はラとミに揃えてあるので、曲もラを中心にする
@song('sketch_ch0_a')
def sketch_ch0_a():
    """A 干上がった海の底：低い弦をはじく音型のくり返し・手で叩く太鼓・低い持続音・風・遠い鐘（ラの短調・96）"""
    s = Song(96, 8)
    roots = ['A2', 'A2', 'F2', 'G2', 'A2', 'A2', 'F2', 'E2']
    for b, r in enumerate(roots):
        st = b * 4
        f0 = hz(r)
        for i, (p, m) in enumerate([(0, 1), (0.75, 1), (1.5, 1.5), (2, 1), (2.75, 1), (3.5, 1.335)]):   # 同じ音型（根音・5度）
            s.add(st + p, pizz(f0 * m, 0.55 * (1.0 if i in (0, 3) else 0.75) * rng.uniform(0.9, 1.0)), -0.15)
        s.add(st, hand_drum(0.55, True), 0.0)
        s.add(st + 1.5, hand_drum(0.32, False), 0.2)
        s.add(st + 2.5, hand_drum(0.4, True), 0.0)
        s.add(st + 3.5, hand_drum(0.25, False), 0.2)
    for b in range(0, 8, 2):
        s.add(b * 4, cello(hz('A1'), 8.2 * s.beat, 0.22), -0.1)
        s.add(b * 4, strings(hz('E3'), 8.0 * s.beat, 0.06, att=1.5, rel=1.5), 0.4)
    for b in (0, 4):
        s.add(b * 4, wind(16 * s.beat, 0.07), rng.uniform(-0.5, 0.5))
    for p, nn in ((2, 'E5'), (18, 'A5'), (26, 'C5')):
        s.add(p, bell(hz(nn), 3.0, 0.08), rng.uniform(-0.7, 0.7))
    return s.render(0.3, 2.4)


@song('sketch_ch0_b')
def sketch_ch0_b():
    """B 目覚め：鼓動のような太鼓・刻む弦の和音が上がる・低い角笛の呼び声・地鳴り（ラのフリギア・100）"""
    s = Song(100, 8)
    chords = [('A2', 'E3', 'A3', 'C4'), ('Bb2', 'F3', 'Bb3', 'D4'), ('A2', 'E3', 'A3', 'C4'), ('G2', 'D3', 'G3', 'Bb3'),
              ('A2', 'E3', 'A3', 'C4'), ('Bb2', 'F3', 'Bb3', 'D4'), ('C3', 'G3', 'C4', 'E4'), ('Bb2', 'F3', 'Bb3', 'D4')]
    for b, ch in enumerate(chords):
        st = b * 4
        for beat in range(4):   # 鼓動：ドッ・クン
            s.add(st + beat, hand_drum(0.5 if beat % 2 == 0 else 0.38, True), 0.0)
            s.add(st + beat + 0.28, hand_drum(0.22, True), 0.0)
        for k in ch[1:]:
            s.add(st, tremolo(hz(k), 4.0 * s.beat, 0.09 + 0.012 * b), rng.uniform(-0.5, 0.5))
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.22), -0.1)
    s.add(0, low_horn(hz('A2'), 3.0, 0.3), 0.2)
    s.add(16, low_horn(hz('A2'), 1.4, 0.3), 0.2); s.add(18, low_horn(hz('Bb2'), 2.4, 0.3), 0.2)
    s.add(8, rumble(5.0, 0.35), 0.0); s.add(24, rumble(5.0, 0.35), 0.0)
    return s.render(0.32, 2.6)


@song('sketch_ch0_c')
def sketch_ch0_c():
    """C 村の見回り：手太鼓の民謡のリズム・独奏の弦の村の旋律・はじく低音・下に暗い持続音（ラのドリア・112）"""
    s = Song(112, 8)
    chords = [('A2', 'E3', 'A3', 'C4'), ('G2', 'D3', 'G3', 'B3'), ('A2', 'E3', 'A3', 'C4'), ('D3', 'A3', 'D4', 'F#4'),
              ('A2', 'E3', 'A3', 'C4'), ('G2', 'D3', 'G3', 'B3'), ('E2', 'B2', 'E3', 'G3'), ('A2', 'E3', 'A3', 'C4')]
    for b, ch in enumerate(chords):
        st = b * 4
        for p, low, v in ((0, True, 0.55), (1, False, 0.3), (1.5, False, 0.22), (2, True, 0.45), (3, False, 0.3), (3.5, False, 0.25)):
            s.add(st + p, hand_drum(v * rng.uniform(0.9, 1.0), low), 0.1 if low else 0.3)
        for p in (0, 2):
            s.add(st + p, pizz(hz(ch[0]), 0.5), -0.2)
            s.add(st + p + 1, pizz(hz(ch[1]), 0.35), -0.2)
        arp(s, st, ch, [1, 2, 3, 2], 1.0, 0.25, -0.4)
    for b in range(0, 8, 2):
        s.add(b * 4, cello(hz('A1'), 8.2 * s.beat, 0.15), -0.1)
    mel = [(0, 'A4', .5), (.5, 'C5', .5), (1, 'D5', 1), (2, 'E5', 1), (3, 'D5', .5), (3.5, 'C5', .5),
           (4, 'B4', 1), (5, 'A4', 1), (6, 'G4', 2),
           (8, 'A4', .5), (8.5, 'B4', .5), (9, 'C5', 1), (10, 'D5', 1), (11, 'E5', 1),
           (12, 'F#5', 1), (13, 'E5', 1), (14, 'D5', 2),
           (16, 'E5', .5), (16.5, 'D5', .5), (17, 'C5', 1), (18, 'B4', 1), (19, 'A4', 1),
           (20, 'G4', 1), (21, 'A4', .5), (21.5, 'B4', .5), (22, 'C5', 2),
           (24, 'B4', 1), (25, 'G4', 1), (26, 'E4', 1), (27, 'F#4', 1), (28, 'A4', 4)]
    for p, nn, l in mel:
        s.add(p, solo(hz(nn), l * s.beat * 0.92, 0.2), 0.2)
    return s.render(0.28, 2.2)


# ━━━━━━━━━━ 0章の戦闘（2026-11-09）━━━━━━━━━━
def seabed_bar(s, st, root, drums=1.0, octave=False):
    """干上がった海の底の1小節：低い弦をはじく音型（根音・5度）と手で叩く太鼓"""
    f0 = hz(root)
    pat = [(0, 1), (0.75, 1), (1.5, 1.5), (2, 1), (2.75, 2 if octave else 1), (3.5, 1.335)]
    for i, (p, m) in enumerate(pat):
        s.add(st + p, pizz(f0 * m, 0.55 * (1.0 if i in (0, 3) else 0.75) * rng.uniform(0.9, 1.0)), -0.15)
    s.add(st, hand_drum(0.55 * drums, True), 0.0)
    s.add(st + 1.5, hand_drum(0.32 * drums, False), 0.2)
    s.add(st + 2.5, hand_drum(0.4 * drums, True), 0.0)
    s.add(st + 3.5, hand_drum(0.25 * drums, False), 0.2)
    if drums > 1.0:   # 太鼓が増える
        s.add(st + 0.75, hand_drum(0.2, False), 0.3)
        s.add(st + 3.0, hand_drum(0.3, True), 0.0)


@song('bgm_battle_ch0_s1')
def bgm_battle_ch0_s1():
    """0章ステージ1「干上がった海の底」：ラの短調・96・32小節（約1分20秒）で切れ目なくくり返す。
    1〜8 低い弦をはじく音型・手で叩く太鼓・低い持続音・風・遠い鐘 → 9〜16 独奏の弦の寂しい旋律 →
    17〜24 太鼓が増え、シ♭の和音で張りつめる・地鳴り → 25〜32 静かに戻り、ミから頭のラへ"""
    s = Song(96, 32)
    R1 = ['A2', 'A2', 'F2', 'G2', 'A2', 'A2', 'F2', 'E2']
    R3 = ['A2', 'Bb2', 'A2', 'G2', 'A2', 'Bb2', 'C3', 'E2']
    roots = R1 + R1 + R3 + R1
    for b, r in enumerate(roots):
        sec = b // 8
        seabed_bar(s, b * 4, r, 1.3 if sec == 2 else (0.75 if sec == 3 else 1.0), octave=(sec == 2))
    for b in range(0, 32, 2):
        sec = b // 8
        s.add(b * 4, cello(hz('A1') if roots[b] != 'Bb2' else hz('Bb1'), 8.2 * s.beat, 0.22), -0.1)
        s.add(b * 4, strings(hz('E3') if roots[b] != 'Bb2' else hz('F3'), 8.0 * s.beat, 0.08 if sec == 2 else 0.06, att=1.5, rel=1.5), 0.4)
    for b in (0, 8, 24):
        s.add(b * 4, wind(16 * s.beat, 0.07), rng.uniform(-0.5, 0.5))
    mel = [(0, 'E4', 3), (3, 'C4', 1), (4, 'D4', 2), (6, 'E4', 2), (8, 'C4', 3), (11, 'B3', 1), (12, 'A3', 4),
           (16, 'E4', 2), (18, 'G4', 2), (20, 'F4', 3), (23, 'E4', 1), (24, 'D4', 2), (26, 'C4', 2), (28, 'B3', 4)]
    for p, nn, l in mel:
        s.add(32 + p, solo(hz(nn), l * s.beat * 0.95, 0.2), 0.2)
    s.add(64, rumble(5.0, 0.3), 0.0); s.add(80, rumble(5.0, 0.3), 0.0)
    for p, nn in ((2, 'E5'), (18, 'A5'), (26, 'C5'), (34, 'E5'), (50, 'A5'), (98, 'E5'), (114, 'C5')):
        s.add(p, bell(hz(nn), 3.0, 0.08), rng.uniform(-0.7, 0.7))
    return s.render(0.3, 2.4)


AWAKE_C1 = [('A2', 'E3', 'A3', 'C4'), ('Bb2', 'F3', 'Bb3', 'D4'), ('A2', 'E3', 'A3', 'C4'), ('G2', 'D3', 'G3', 'Bb3'),
            ('A2', 'E3', 'A3', 'C4'), ('Bb2', 'F3', 'Bb3', 'D4'), ('C3', 'G3', 'C4', 'E4'), ('Bb2', 'F3', 'Bb3', 'D4')]


@song('bgm_battle_ch0')
def bgm_battle_ch0():
    """0章ステージ2・3「目覚め」：ラのフリギア・100・32小節（約1分17秒）で切れ目なくくり返す。
    1〜8 鼓動の太鼓・刻む弦の和音・低い角笛の呼び声・地鳴り → 9〜16 太鼓が増え、角笛が5度で重なって強まる →
    17〜24 鼓動と地鳴りと水晶だけの不気味な静けさ（低い弦がふくらむ）→ 25〜32 ステージ1のはじく音型も入った一番強い所。シ♭からラへ戻る"""
    s = Song(100, 32)
    prog = AWAKE_C1 * 4
    for b, ch in enumerate(prog):
        st = b * 4; sec = b // 8
        for beat in range(4):   # 鼓動：ドッ・クン
            if sec == 2 and beat % 2 == 1: continue
            s.add(st + beat, hand_drum(0.5 if beat % 2 == 0 else 0.38, True), 0.0)
            s.add(st + beat + 0.28, hand_drum(0.22, True), 0.0)
        if sec in (1, 3):   # 縁を叩く音が増える
            for p in (0.5, 1.5, 2.5, 3.5):
                s.add(st + p, hand_drum(0.18 * rng.uniform(0.8, 1.0), False), 0.3)
        if sec != 2:
            for k in ch[1:]:
                s.add(st, tremolo(hz(k) * (2 if sec == 3 and k == ch[-1] else 1), 4.0 * s.beat, (0.09 + 0.012 * (b % 8)) * (1.15 if sec == 3 else 1.0)), rng.uniform(-0.5, 0.5))
        else:
            s.add(st, strings(hz(ch[1]), 4.0 * s.beat, 0.06, att=1.5, rel=1.5), -0.3)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.22), -0.1)
        if sec == 3:   # ステージ1のはじく音型
            f0 = hz(ch[0])
            for p, m in ((0, 1), (0.75, 1), (1.5, 1.5), (2, 1), (2.75, 1), (3.5, 1.335)):
                s.add(st + p, pizz(f0 * m, 0.4), -0.2)
    for base in (0, 32, 96):
        s.add(base, low_horn(hz('A2'), 3.0, 0.3), 0.2)
        s.add(base + 16, low_horn(hz('A2'), 1.4, 0.3), 0.2); s.add(base + 18, low_horn(hz('Bb2'), 2.4, 0.3), 0.2)
        if base != 0:   # 5度上を重ねて強める
            s.add(base, low_horn(hz('E3'), 3.0, 0.18), -0.2)
            s.add(base + 18, low_horn(hz('F3'), 2.4, 0.18), -0.2)
    for p in (8, 24, 64, 76, 88):
        s.add(p, rumble(5.0, 0.35), 0.0)
    for p, nn in ((64, 'A4'), (68, 'E5'), (72, 'C5'), (78, 'Bb4'), (84, 'A4'), (88, 'E5'), (92, 'D5')):   # 水晶（目覚めかけたコア）
        s.add(p, bell(hz(nn), 3.0, 0.11), rng.uniform(-0.6, 0.6))
    return s.render(0.32, 2.6)


@song('bgm_battle_ch0_boss')
def bgm_battle_ch0_boss():
    """0章のボス（見回り兵）の時に「目覚め」に重ねる音だけ（同じテンポ・同じ長さ。ゲームでは目覚めと同時に音量0で流しておき、ボスの Wave で上げる）：
    大太鼓の強拍と区切りの連打・低い角笛の持続音（根音）・高い所で刻む弦（ラにシ♭がぶつかる緊張）・はじく低い弦の音型・地鳴り"""
    s = Song(100, 32)
    prog = AWAKE_C1 * 4
    for b, ch in enumerate(prog):
        st = b * 4; sec = b // 8
        import make_se
        for beat in (0, 2):   # 大太鼓の強拍
            s.add(st + beat, make_se.drum(0.9, 48, 0.8, 0.4) * 0.5, 0.0)
        if b % 8 == 7:   # 区切りの連打
            for i in range(8):
                s.add(st + 2 + i * 0.25, hand_drum(0.25 + 0.04 * i, True), rng.uniform(-0.2, 0.2))
        f0 = hz(ch[0])
        for p, m in ((0, 1), (0.75, 1), (1.5, 1.5), (2, 1), (2.75, 2), (3.5, 1.335)):   # はじく低い弦（ずっと）
            s.add(st + p, pizz(f0 * m, 0.3), -0.25)
        if b % 2 == 0:   # 低い角笛の持続音（2小節ずつ、根音の1オクターブ下）
            s.add(st, low_horn(hz(ch[0]) / 2, 8.0 * s.beat, 0.22), 0.0)
        hi = 'Bb4' if sec == 2 else ('A4' if b % 2 == 0 else 'Bb4')
        s.add(st, tremolo(hz(hi), 4.0 * s.beat, 0.05 if sec != 2 else 0.07), 0.45)   # 高い所の刻み（ラとシ♭が行き来してぶつかる）
    for p in (40, 56, 104, 120):
        s.add(p, rumble(5.0, 0.3), 0.0)
    return s.render(0.32, 2.6)


# ━━━━━━━━━━ 1章の戦闘（2026-11-09）━━━━━━━━━━
# 1章：0章と同じ「地図のない大陸」。封印を見守るために作られた小さな村（言い伝えはおとぎ話になり、見回りと霊魂祭だけが風習として残る）
VILLAGE_MEL = [(0, 'A4', .5), (.5, 'C5', .5), (1, 'D5', 1), (2, 'E5', 1), (3, 'D5', .5), (3.5, 'C5', .5),
               (4, 'B4', 1), (5, 'A4', 1), (6, 'G4', 2),
               (8, 'A4', .5), (8.5, 'B4', .5), (9, 'C5', 1), (10, 'D5', 1), (11, 'E5', 1),
               (12, 'F#5', 1), (13, 'E5', 1), (14, 'D5', 2),
               (16, 'E5', .5), (16.5, 'D5', .5), (17, 'C5', 1), (18, 'B4', 1), (19, 'A4', 1),
               (20, 'G4', 1), (21, 'A4', .5), (21.5, 'B4', .5), (22, 'C5', 2),
               (24, 'B4', 1), (25, 'G4', 1), (26, 'E4', 1), (27, 'F#4', 1), (28, 'A4', 4)]
VILLAGE_A = [('A2', 'E3', 'A3', 'C4'), ('G2', 'D3', 'G3', 'B3'), ('A2', 'E3', 'A3', 'C4'), ('D3', 'A3', 'D4', 'F#4'),
             ('A2', 'E3', 'A3', 'C4'), ('G2', 'D3', 'G3', 'B3'), ('E2', 'B2', 'E3', 'G3'), ('A2', 'E3', 'A3', 'C4')]
VILLAGE_B = [('F2', 'C3', 'F3', 'A3'), ('G2', 'D3', 'G3', 'B3'), ('A2', 'E3', 'A3', 'C4'), ('E2', 'B2', 'E3', 'G3'),
             ('F2', 'C3', 'F3', 'A3'), ('G2', 'D3', 'G3', 'B3'), ('E2', 'B2', 'E3', 'G#3'), ('E2', 'B2', 'E3', 'G#3')]


@song('bgm_battle_ch1')
def bgm_battle_ch1():
    """1章の村（ステージ4〜8）「村の見回り」（0章の試作C から）。1章の基本の曲（荒れ地・森などの曲が無い時も、2〜4章の曲が無い時もこれ）。
    ラのドリア・112・40小節（約1分26秒）で切れ目なくくり返す。
    1〜8 手太鼓の民謡のリズム・独奏の弦の村の旋律・はじく低音・竪琴 → 9〜16 笛が1オクターブ上で重なる（明るい村の暮らし）→
    17〜24 和音が変わって少し陰る・低い弦の旋律・霊魂祭を思わせるやわらかい鐘 → 25〜32 旋律が休み、手太鼓とはじく弦の祭りのようなリズム →
    33〜40 旋律が戻り、弦と笛と太鼓が全部そろう。頭のラへ戻る"""
    s = Song(112, 40)
    prog = VILLAGE_A + VILLAGE_A + VILLAGE_B + VILLAGE_A + VILLAGE_A
    for b, ch in enumerate(prog):
        st = b * 4; sec = b // 8
        hits = ((0, True, 0.55), (1, False, 0.3), (1.5, False, 0.22), (2, True, 0.45), (3, False, 0.3), (3.5, False, 0.25))
        if sec == 2: hits = ((0, True, 0.45), (2, True, 0.35), (3, False, 0.2))   # 陰る所は太鼓を少なく
        if sec == 3: hits = hits + ((0.5, False, 0.18), (2.5, False, 0.2), (2.75, False, 0.15))   # 祭りのリズム
        for p, low, v in hits:
            s.add(st + p, hand_drum(v * rng.uniform(0.9, 1.0), low), 0.1 if low else 0.3)
        for p in (0, 2):
            s.add(st + p, pizz(hz(ch[0]), 0.5), -0.2)
            s.add(st + p + 1, pizz(hz(ch[1]), 0.35), -0.2)
        if sec == 3:   # 祭り：はじく弦が裏で跳ねる
            for p in (0.5, 1.5, 2.5, 3.5):
                s.add(st + p, pizz(hz(ch[2]), 0.25), 0.3)
        arp(s, st, ch, [1, 2, 3, 2], 1.0, 0.22 if sec != 2 else 0.18, -0.4)
        if sec == 2:
            s.add(st, strings(hz(ch[2]), 4.0 * s.beat, 0.07, att=0.8, rel=1.0), 0.4)
    for b in range(0, 40, 2):
        s.add(b * 4, cello(hz(prog[b][0]) if b // 8 == 2 else hz('A1'), 8.2 * s.beat, 0.15), -0.1)
    for base, fl in ((0, False), (32, True), (128, True)):   # 村の旋律（2回目と最後は笛が重なる）
        for p, nn, l in VILLAGE_MEL:
            s.add(base + p, solo(hz(nn), l * s.beat * 0.92, 0.2), 0.2)
            if fl:
                s.add(base + p, flute(hz(nn) * 2, l * s.beat * 0.9, 0.09 if base == 32 else 0.11), -0.25)
    melB = [(0, 'A3', 1.5), (1.5, 'G3', .5), (2, 'F3', 1), (3, 'A3', 1), (4, 'B3', 1.5), (5.5, 'A3', .5), (6, 'G3', 2),
            (8, 'C4', 1), (9, 'B3', .5), (9.5, 'A3', .5), (10, 'E4', 2), (12, 'D4', 1), (13, 'C4', 1), (14, 'B3', 2),
            (16, 'A3', 1), (17, 'C4', 1), (18, 'F4', 1), (19, 'E4', 1), (20, 'D4', 1), (21, 'B3', 1), (22, 'G3', 2),
            (24, 'G#3', 1), (25, 'B3', 1), (26, 'E4', 2), (28, 'D4', 1), (29, 'B3', 1), (30, 'G#3', 2)]
    for p, nn, l in melB:   # 陰る所：低い弦の旋律
        s.add(64 + p, solo(hz(nn), l * s.beat * 0.95, 0.22), 0.0)
    for p, nn in ((64, 'E5'), (70, 'A4'), (76, 'C5'), (82, 'E5'), (88, 'B4'), (94, 'G#4')):   # 霊魂祭の鐘（やわらかく）
        s.add(p, bell(hz(nn), 3.0, 0.08), rng.uniform(-0.7, 0.7))
    return s.render(0.28, 2.2)


# 1章ステージ1〜3（砂浜・荒れた森・けもの道）の試作：主人公が初めて外の世界に出て、地震の多い荒れた土地を進む
@song('sketch_ch1_wild_a')
def sketch_ch1_wild_a():
    """A 旅立ち：竪琴と低い弦の刻みが止まらず進み、角笛と笛が広い旋律。手太鼓は一定（ラの短調・104）"""
    s = Song(104, 8)
    prog = [('A2', 'E3', 'A3', 'C4', 'E4'), ('F2', 'C3', 'F3', 'A3', 'C4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('E2', 'B2', 'E3', 'G3', 'B3'),
            ('A2', 'E3', 'A3', 'C4', 'E4'), ('F2', 'C3', 'F3', 'A3', 'C4'), ('D3', 'A3', 'D4', 'F4', 'A4'), ('E2', 'B2', 'E3', 'G#3', 'B3')]
    for b, ch in enumerate(prog):
        st = b * 4
        for i in range(8):   # 低い弦の刻み（8分）
            s.add(st + i * 0.5, pizz(hz(ch[0]) * (2 if i % 4 == 2 else 1), 0.45 if i % 2 == 0 else 0.3), -0.2)
        arp(s, st, ch, [1, 2, 3, 4, 3, 2, 3, 4], 0.5, 0.3, -0.4)
        for p, low, v in ((0, True, 0.5), (1, False, 0.25), (2, True, 0.4), (2.5, True, 0.25), (3, False, 0.3)):
            s.add(st + p, hand_drum(v, low), 0.1 if low else 0.3)
        s.add(st, strings(hz(ch[2]), 4.0 * s.beat, 0.08), 0.4); s.add(st, strings(hz(ch[3]), 4.0 * s.beat, 0.06), 0.5)
    mel = [(0, 'E4', 2), (2, 'A4', 2), (4, 'C5', 3), (7, 'B4', 1), (8, 'D5', 2), (10, 'B4', 2), (12, 'G#4', 4),
           (16, 'E4', 2), (18, 'A4', 2), (20, 'C5', 2), (22, 'E5', 2), (24, 'D5', 2), (26, 'A4', 2), (28, 'B4', 4)]
    for p, nn, l in mel:
        s.add(p, low_horn(hz(nn) / 2, l * s.beat * 0.95, 0.22), 0.15)
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.12), -0.2)
    return s.render(0.3, 2.4)


@song('sketch_ch1_wild_b')
def sketch_ch1_wild_b():
    """B 荒野：低い太鼓・低い角笛・持続音・独奏の弦の古い旋律・時々地鳴り（ラのフリギア・92）"""
    s = Song(92, 8)
    import make_se
    for b in range(8):
        st = b * 4
        s.add(st, make_se.drum(0.9, 52, 0.7, 0.4) * 0.55, 0.0)
        s.add(st + 1.5, hand_drum(0.35, True), -0.1); s.add(st + 2, make_se.drum(0.9, 58, 0.6, 0.35) * 0.4, 0.0)
        s.add(st + 3, hand_drum(0.3, True), 0.1); s.add(st + 3.5, hand_drum(0.2, False), 0.3)
    for b in range(0, 8, 2):
        s.add(b * 4, cello(hz('A1'), 8.2 * s.beat, 0.25), -0.1)
        s.add(b * 4, low_horn(hz('A2') if b % 4 == 0 else hz('Bb2'), 8.0 * s.beat, 0.18), 0.2)
    mel = [(0, 'A3', 1.5), (1.5, 'Bb3', .5), (2, 'C4', 2), (4, 'D4', 1), (5, 'C4', 1), (6, 'Bb3', 2),
           (8, 'A3', 3), (11, 'G3', 1), (12, 'A3', 4),
           (16, 'E4', 1.5), (17.5, 'D4', .5), (18, 'C4', 2), (20, 'D4', 1), (21, 'Bb3', 1), (22, 'C4', 2),
           (24, 'Bb3', 2), (26, 'A3', 2), (28, 'A3', 4)]
    for p, nn, l in mel:
        s.add(p, solo(hz(nn), l * s.beat * 0.95, 0.24), 0.15)
    s.add(6, rumble(5.0, 0.3), 0.0); s.add(22, rumble(5.0, 0.3), 0.0)
    s.add(0, wind(20, 0.08), -0.4)
    return s.render(0.32, 2.8)


@song('sketch_ch1_wild_c')
def sketch_ch1_wild_c():
    """C 海辺から森へ：波の音・竪琴と笛・水晶の鐘・軽い手太鼓（ラのドリア・96）"""
    s = Song(96, 8)
    prog = [('A2', 'E3', 'A3', 'C4', 'E4'), ('D3', 'A3', 'D4', 'F#4', 'A4'), ('A2', 'E3', 'A3', 'C4', 'E4'), ('G2', 'D3', 'G3', 'B3', 'D4'),
            ('F2', 'C3', 'F3', 'A3', 'C4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C4', 'E4'), ('A2', 'E3', 'A3', 'C4', 'E4')]
    for b, ch in enumerate(prog):
        st = b * 4
        arp(s, st, ch, [0, 2, 3, 4, 3, 2], 2 / 3, 0.32, -0.35)
        for p, low, v in ((0, True, 0.35), (1.5, False, 0.2), (2, True, 0.25), (3, False, 0.2)):
            s.add(st + p, hand_drum(v, low), 0.1 if low else 0.3)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.15), -0.1)
    mel = [(0, 'E5', 1), (1, 'D5', .5), (1.5, 'C5', .5), (2, 'A4', 2), (4, 'F#5', 1), (5, 'E5', 1), (6, 'D5', 2),
           (8, 'C5', 1), (9, 'D5', 1), (10, 'E5', 2), (12, 'D5', 1.5), (13.5, 'B4', .5), (14, 'G4', 2),
           (16, 'A4', 1), (17, 'C5', 1), (18, 'F5', 2), (20, 'E5', 1), (21, 'D5', 1), (22, 'B4', 2), (24, 'C5', 1), (25, 'B4', 1), (26, 'A4', 2), (28, 'A4', 4)]
    for p, nn, l in mel:
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.14), 0.2)
    s.add(0, waves(20.0, 0.12), -0.5); s.add(0, waves(20.0, 0.1), 0.5)
    for p, nn in ((2, 'E6'), (10, 'A5'), (18, 'C6'), (26, 'E6')):
        s.add(p, bell(hz(nn), 3.0, 0.06), rng.uniform(-0.6, 0.6))
    return s.render(0.3, 2.4)


# ── 1章ステージ1（砂浜）：試作C「海辺から森へ」を仕上げる ──
SHORE_A = [('A2', 'E3', 'A3', 'C4', 'E4'), ('D3', 'A3', 'D4', 'F#4', 'A4'), ('A2', 'E3', 'A3', 'C4', 'E4'), ('G2', 'D3', 'G3', 'B3', 'D4'),
           ('F2', 'C3', 'F3', 'A3', 'C4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C4', 'E4'), ('A2', 'E3', 'A3', 'C4', 'E4')]
SHORE_B = [('F2', 'C3', 'F3', 'A3', 'C4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('E2', 'B2', 'E3', 'G3', 'B3'), ('A2', 'E3', 'A3', 'C4', 'E4'),
           ('D3', 'A3', 'D4', 'F4', 'A4'), ('E2', 'B2', 'E3', 'G3', 'B3'), ('F2', 'C3', 'F3', 'A3', 'C4'), ('E2', 'B2', 'E3', 'G#3', 'B3')]
SHORE_MEL = [(0, 'E5', 1), (1, 'D5', .5), (1.5, 'C5', .5), (2, 'A4', 2), (4, 'F#5', 1), (5, 'E5', 1), (6, 'D5', 2),
             (8, 'C5', 1), (9, 'D5', 1), (10, 'E5', 2), (12, 'D5', 1.5), (13.5, 'B4', .5), (14, 'G4', 2),
             (16, 'A4', 1), (17, 'C5', 1), (18, 'F5', 2), (20, 'E5', 1), (21, 'D5', 1), (22, 'B4', 2), (24, 'C5', 1), (25, 'B4', 1), (26, 'A4', 2), (28, 'A4', 4)]


def shore_bar(s, st, ch, drums=1.0):
    """海辺から森への1小節：竪琴の分散和音・軽い手太鼓・低い弦"""
    arp(s, st, ch, [0, 2, 3, 4, 3, 2], 2 / 3, 0.32, -0.35)
    for p, low, v in ((0, True, 0.35), (1.5, False, 0.2), (2, True, 0.25), (3, False, 0.2)):
        s.add(st + p, hand_drum(v * drums, low), 0.1 if low else 0.3)
    s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.15), -0.1)


@song('bgm_battle_ch1_s1')
def bgm_battle_ch1_s1():
    """1章ステージ1（砂浜）「海辺から森へ」（試作C から）：ラのドリア・96・32小節（約1分20秒）で切れ目なくくり返す。
    1〜8 波の音・竪琴の伴奏に笛の旋律・水晶の鐘・軽い手太鼓 → 9〜16 笛に独奏の弦が答える →
    17〜24 和音が変わり（ファ→ソ→ミ短→ラ短…）、笛が低く歌う・鐘が増える → 25〜32 旋律が戻り、竪琴が1オクターブ上で重なる。頭のラへ"""
    s = Song(96, 32)
    prog = SHORE_A + SHORE_A + SHORE_B + SHORE_A
    for b, ch in enumerate(prog):
        shore_bar(s, b * 4, ch, 0.8 if b // 8 == 2 else 1.0)
    for p, nn, l in SHORE_MEL:
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.14), 0.2)
        s.add(32 + p, flute(hz(nn), l * s.beat * 0.92, 0.13), 0.2)
        s.add(96 + p, flute(hz(nn), l * s.beat * 0.92, 0.15), 0.2)
        s.add(96 + p, harp(hz(nn) * 2, l * s.beat, 0.12), -0.3)
    answer = [(2, 'C4', 2), (6, 'B3', 2), (10, 'C4', 2), (14, 'D4', 2), (18, 'A3', 2), (22, 'G3', 2), (26, 'E4', 2), (30, 'C4', 2)]
    for p, nn, l in answer:   # 9〜16：独奏の弦が答える
        s.add(32 + p, solo(hz(nn), l * s.beat * 0.95, 0.16), -0.15)
    melB = [(0, 'A4', 2), (2, 'C5', 1), (3, 'A4', 1), (4, 'B4', 2), (6, 'D5', 2), (8, 'B4', 1), (9, 'G4', 1), (10, 'E4', 2), (12, 'A4', 4),
            (16, 'F4', 1), (17, 'A4', 1), (18, 'D5', 2), (20, 'B4', 1), (21, 'G4', 1), (22, 'E4', 2), (24, 'A4', 2), (26, 'C5', 2), (28, 'B4', 2), (30, 'G#4', 2)]
    for p, nn, l in melB:
        s.add(64 + p, flute(hz(nn), l * s.beat * 0.92, 0.13), 0.1)
    L = 32 * 4 * s.beat
    s.add(0, waves(L + 3.0, 0.12, L / 10, 3.0), -0.5); s.add(0, waves(L + 3.0, 0.1, L / 11, 3.0), 0.5)   # 波：曲の長さ＋3秒（終わりが頭に重なって切れ目なく）
    for p, nn in ((2, 'E6'), (10, 'A5'), (18, 'C6'), (26, 'E6'), (66, 'A5'), (70, 'E6'), (78, 'C6'), (86, 'A5'), (90, 'E6'), (98, 'E6'), (114, 'A5')):
        s.add(p, bell(hz(nn), 3.0, 0.06), rng.uniform(-0.6, 0.6))
    return s.render(0.3, 2.4)


# ── 1章ステージ2・3（荒れた森・けもの道）の試作：海辺から森へと同じ楽器で、波の代わりに森の音。野生動物の気配 ──
@song('sketch_ch1_forest_a')
def sketch_ch1_forest_a():
    """A 木漏れ日の森：竪琴と笛・葉ずれ・遠くの小鳥・水晶の鐘・軽い手太鼓（ラのドリア・96）"""
    s = Song(96, 8)
    prog = [('A2', 'E3', 'A3', 'C4', 'E4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('F2', 'C3', 'F3', 'A3', 'C4'), ('G2', 'D3', 'G3', 'B3', 'D4'),
            ('A2', 'E3', 'A3', 'C4', 'E4'), ('D3', 'A3', 'D4', 'F#4', 'A4'), ('F2', 'C3', 'F3', 'A3', 'C4'), ('E2', 'B2', 'E3', 'G3', 'B3')]
    for b, ch in enumerate(prog):
        shore_bar(s, b * 4, ch, 0.9)
    mel = [(0, 'A4', 1), (1, 'C5', 1), (2, 'E5', 2), (4, 'D5', 1), (5, 'B4', 1), (6, 'G4', 2),
           (8, 'A4', 1), (9, 'C5', .5), (9.5, 'D5', .5), (10, 'E5', 1), (11, 'G5', 1), (12, 'F#5', 2), (14, 'D5', 2),
           (16, 'E5', 1.5), (17.5, 'D5', .5), (18, 'C5', 2), (20, 'A4', 1), (21, 'C5', 1), (22, 'D5', 2), (24, 'C5', 1), (25, 'B4', 1), (26, 'G4', 2), (28, 'E4', 2), (30, 'B4', 2)]
    for p, nn, l in mel:
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.13), 0.2)
    L = 8 * 4 * s.beat
    s.add(0, leaves(L + 3.0, 0.07, 3.0), -0.4); s.add(0, leaves(L + 3.0, 0.06, 3.0), 0.4)
    for p in (3.5, 13, 21.5, 29):
        s.add(p, bird(0.035), rng.uniform(-0.8, 0.8))
    for p, nn in ((2, 'E6'), (18, 'A5')):
        s.add(p, bell(hz(nn), 3.0, 0.05), rng.uniform(-0.6, 0.6))
    return s.render(0.3, 2.4)


@song('sketch_ch1_forest_b')
def sketch_ch1_forest_b():
    """B 獣の気配：はじく低い弦が忍び足のように進み、低い弦が影の旋律。竪琴と笛・葉ずれ・枝の折れる音・遠くの獣の鳴き声（ラのドリア・96）"""
    s = Song(96, 8)
    prog = [('A2', 'E3', 'A3', 'C4', 'E4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('F2', 'C3', 'F3', 'A3', 'C4'), ('E2', 'B2', 'E3', 'G3', 'B3'),
            ('A2', 'E3', 'A3', 'C4', 'E4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('F2', 'C3', 'F3', 'A3', 'C4'), ('E2', 'B2', 'E3', 'G#3', 'B3')]
    for b, ch in enumerate(prog):
        st = b * 4
        arp(s, st, ch, [2, 3, 4, 3], 1.0, 0.25, -0.35)
        for p, m in ((0, 1), (1.5, 1), (2, 1.5), (3.5, 1)):   # 忍び足（はじく低い弦）
            s.add(st + p, pizz(hz(ch[0]) * m, 0.4), -0.15)
        for p, low, v in ((0, True, 0.3), (2.5, True, 0.22), (3, False, 0.15)):
            s.add(st + p, hand_drum(v, low), 0.1 if low else 0.3)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.13), -0.1)
    mel = [(0, 'E5', 2), (2, 'D5', 1), (3, 'C5', 1), (4, 'B4', 3), (7, 'A4', 1), (8, 'C5', 2), (10, 'B4', 1), (11, 'G4', 1), (12, 'E4', 4),
           (16, 'E5', 2), (18, 'D5', 1), (19, 'C5', 1), (20, 'D5', 2), (22, 'B4', 2), (24, 'C5', 2), (26, 'A4', 2), (28, 'G#4', 4)]
    for p, nn, l in mel:
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.12), 0.2)
    shadow = [(0, 'A3', 4), (4, 'G3', 4), (8, 'F3', 4), (12, 'E3', 4), (16, 'A3', 4), (20, 'B3', 4), (24, 'C4', 4), (28, 'B3', 4)]
    for p, nn, l in shadow:
        s.add(p, solo(hz(nn), l * s.beat * 0.95, 0.12), -0.2)
    L = 8 * 4 * s.beat
    s.add(0, leaves(L + 3.0, 0.07, 3.0), -0.4); s.add(0, leaves(L + 3.0, 0.06, 3.0), 0.4)
    s.add(6.5, twig(0.08), 0.6); s.add(22.7, twig(0.07), -0.5)
    s.add(13, beast_call(0.07), -0.7)
    s.add(27, bird(0.03), 0.7)
    return s.render(0.32, 2.6)


# ── 1章ステージ2・3（荒れた森・けもの道）：試作B「獣の気配」を仕上げる ──
BEAST_A = [('A2', 'E3', 'A3', 'C4', 'E4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('F2', 'C3', 'F3', 'A3', 'C4'), ('E2', 'B2', 'E3', 'G3', 'B3'),
           ('A2', 'E3', 'A3', 'C4', 'E4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('F2', 'C3', 'F3', 'A3', 'C4'), ('E2', 'B2', 'E3', 'G#3', 'B3')]
BEAST_C = [('D3', 'A3', 'D4', 'F4', 'A4'), ('A2', 'E3', 'A3', 'C4', 'E4'), ('D3', 'A3', 'D4', 'F4', 'A4'), ('E2', 'B2', 'E3', 'G3', 'B3'),
           ('F2', 'C3', 'F3', 'A3', 'C4'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('D3', 'A3', 'D4', 'F4', 'A4'), ('E2', 'B2', 'E3', 'G#3', 'B3')]
BEAST_MEL = [(0, 'E5', 2), (2, 'D5', 1), (3, 'C5', 1), (4, 'B4', 3), (7, 'A4', 1), (8, 'C5', 2), (10, 'B4', 1), (11, 'G4', 1), (12, 'E4', 4),
             (16, 'E5', 2), (18, 'D5', 1), (19, 'C5', 1), (20, 'D5', 2), (22, 'B4', 2), (24, 'C5', 2), (26, 'A4', 2), (28, 'G#4', 4)]
BEAST_SHADOW = [(0, 'A3', 4), (4, 'G3', 4), (8, 'F3', 4), (12, 'E3', 4), (16, 'A3', 4), (20, 'B3', 4), (24, 'C4', 4), (28, 'B3', 4)]


@song('bgm_battle_ch1_wild')
def bgm_battle_ch1_wild():
    """1章ステージ2・3（荒れた森・けもの道）「獣の気配」（試作B から。海辺から森へと同じ楽器・雰囲気で、波の代わりに森の音）：
    ラのドリア・96・32小節（約1分20秒）で切れ目なくくり返す。
    1〜8 はじく低い弦の忍び足・低い弦の影の旋律・竪琴と笛・葉ずれ → 9〜16 笛の旋律が変わり竪琴が少し上へ・遠くの小鳥 →
    17〜24 けもの道の緊張（低い弦が旋律を弾き、忍び足が増える・枝の折れる音・遠くの獣の鳴き声）→ 25〜32 旋律が戻り影の旋律と重なって頭へ"""
    s = Song(96, 32)
    prog = BEAST_A + BEAST_A + BEAST_C + BEAST_A
    for b, ch in enumerate(prog):
        st = b * 4; sec = b // 8
        arp(s, st, ch, [3, 4, 3, 2] if sec == 1 else [2, 3, 4, 3], 1.0, 0.22 if sec == 2 else 0.25, -0.35)
        steps = ((0, 1), (1.5, 1), (2, 1.5), (3.5, 1))
        if sec == 2: steps = steps + ((0.75, 1), (2.75, 1.5))   # 忍び足が増える
        for p, m in steps:
            s.add(st + p, pizz(hz(ch[0]) * m, 0.4), -0.15)
        for p, low, v in ((0, True, 0.3), (2.5, True, 0.22), (3, False, 0.15)):
            s.add(st + p, hand_drum(v, low), 0.1 if low else 0.3)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.13), -0.1)
    for base in (0, 96):   # 主な旋律（笛）と影の旋律（独奏の弦）
        for p, nn, l in BEAST_MEL:
            s.add(base + p, flute(hz(nn), l * s.beat * 0.92, 0.12), 0.2)
        for p, nn, l in BEAST_SHADOW:
            s.add(base + p, solo(hz(nn), l * s.beat * 0.95, 0.12 if base == 0 else 0.14), -0.2)
    mel2 = [(0, 'A4', 1), (1, 'C5', 1), (2, 'E5', 2), (4, 'D5', 1), (5, 'B4', 1), (6, 'G4', 2), (8, 'A4', 1), (9, 'B4', 1), (10, 'C5', 1), (11, 'E5', 1), (12, 'B4', 4),
            (16, 'C5', 1.5), (17.5, 'B4', .5), (18, 'A4', 2), (20, 'B4', 1), (21, 'D5', 1), (22, 'C5', 2), (24, 'A4', 2), (26, 'C5', 2), (28, 'B4', 4)]
    for p, nn, l in mel2:
        s.add(32 + p, flute(hz(nn), l * s.beat * 0.92, 0.12), 0.2)
    mel3 = [(0, 'D4', 2), (2, 'F4', 2), (4, 'E4', 2), (6, 'C4', 2), (8, 'D4', 2), (10, 'A4', 2), (12, 'G#4', 4),
            (16, 'A4', 2), (18, 'G4', 1), (19, 'F4', 1), (20, 'E4', 2), (22, 'G4', 2), (24, 'F4', 2), (26, 'D4', 2), (28, 'E4', 4)]
    for p, nn, l in mel3:   # けもの道：低い弦の旋律
        s.add(64 + p, solo(hz(nn), l * s.beat * 0.95, 0.18), 0.0)
    L = 32 * 4 * s.beat
    s.add(0, leaves(L + 3.0, 0.07, 3.0), -0.4); s.add(0, leaves(L + 3.0, 0.06, 3.0), 0.4)
    for p in (37, 45.5, 53, 59.5, 115):
        s.add(p, bird(0.03), rng.uniform(-0.8, 0.8))
    for p, v, pan in ((6.5, 0.08, 0.6), (22.7, 0.07, -0.5), (66.3, 0.09, 0.5), (73.8, 0.08, -0.6), (85.2, 0.09, 0.4), (110.5, 0.07, -0.4)):
        s.add(p, twig(v), pan)
    for p, pan in ((13, -0.7), (70, 0.7), (82, -0.6)):
        s.add(p, beast_call(0.07), pan)
    return s.render(0.32, 2.6)


# ── 1章ステージ4（村の大門）のボス「門番」の試作：村の曲（手太鼓・はじく弦・独奏の弦・ラのドリア）から登場で切り替わる ──
@song('sketch_ch1_gate_a')
def sketch_ch1_gate_a():
    """A 門の守り手：大太鼓の強拍と手太鼓の連打・低い角笛が村の旋律の頭を太く吹く・刻む弦（ラの短調・116）"""
    import make_se
    s = Song(116, 8)
    prog = [('A2', 'E3', 'A3', 'C4'), ('G2', 'D3', 'G3', 'B3'), ('F2', 'C3', 'F3', 'A3'), ('E2', 'B2', 'E3', 'G#3'),
            ('A2', 'E3', 'A3', 'C4'), ('G2', 'D3', 'G3', 'B3'), ('F2', 'C3', 'F3', 'A3'), ('E2', 'B2', 'E3', 'G#3')]
    for b, ch in enumerate(prog):
        st = b * 4
        for beat in (0, 2):
            s.add(st + beat, make_se.drum(0.8, 50, 0.85, 0.35) * 0.55, 0.0)
        for i in range(8):   # 手太鼓の行進（裏で連打）
            s.add(st + i * 0.5, hand_drum(0.28 if i % 2 else 0.18, False), 0.3)
        if b % 2 == 1:
            for i in range(4): s.add(st + 3 + i * 0.25, hand_drum(0.2 + 0.05 * i, True), 0.0)
        for k in ch[1:]:
            s.add(st, tremolo(hz(k), 4.0 * s.beat, 0.1), rng.uniform(-0.5, 0.5))
        for i in range(4):
            s.add(st + i, pizz(hz(ch[0]), 0.5), -0.2)
    motif = [(0, 'A3', 1.5), (1.5, 'C4', .5), (2, 'D4', 1), (3, 'E4', 1), (4, 'D4', 2), (6, 'C4', 1), (7, 'B3', 1),
             (8, 'A3', 1.5), (9.5, 'C4', .5), (10, 'D4', 1), (11, 'E4', 1), (12, 'G#3', 4),
             (16, 'A3', 1.5), (17.5, 'C4', .5), (18, 'D4', 1), (19, 'E4', 1), (20, 'F4', 2), (22, 'E4', 1), (23, 'D4', 1),
             (24, 'C4', 2), (26, 'B3', 2), (28, 'A3', 4)]
    for p, nn, l in motif:
        s.add(p, low_horn(hz(nn), l * s.beat * 0.95, 0.3), 0.15)
        s.add(p, low_horn(hz(nn) / 2, l * s.beat * 0.95, 0.15), -0.15)
    return s.render(0.3, 2.4)


@song('sketch_ch1_gate_b')
def sketch_ch1_gate_b():
    """B 立ちはだかる壁：少し遅め。はじく弦の重い8分・足踏みのような太鼓・角笛の和音（ラのフリギア・100）"""
    import make_se
    s = Song(100, 8)
    prog = [('A2', 'E3', 'A3', 'C4'), ('A2', 'E3', 'A3', 'C4'), ('Bb2', 'F3', 'Bb3', 'D4'), ('A2', 'E3', 'A3', 'C4'),
            ('G2', 'D3', 'G3', 'Bb3'), ('F2', 'C3', 'F3', 'A3'), ('Bb2', 'F3', 'Bb3', 'D4'), ('A2', 'E3', 'A3', 'C#4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for i in range(8):   # 重い8分（オクターブで）
            s.add(st + i * 0.5, pizz(hz(ch[0]) * (2 if i % 2 else 1), 0.55 if i % 2 == 0 else 0.35), -0.15)
        for p, v in ((0, 0.6), (1, 0.4), (2, 0.6), (2.5, 0.35), (3, 0.45)):   # 足踏み
            s.add(st + p, make_se.drum(0.7, 56, 0.6 + 0.3 * v, 0.3) * v * 0.7, 0.0)
        if b % 2 == 0:
            for k, pan in ((ch[0], 0.0), (ch[1], -0.3), (ch[2], 0.3)):
                s.add(st, low_horn(hz(k), 8.0 * s.beat * 0.97, 0.16), pan)
        s.add(st, tremolo(hz(ch[3]), 4.0 * s.beat, 0.07), 0.5)
    s.add(0, rumble(5.0, 0.3), 0.0); s.add(16, rumble(5.0, 0.3), 0.0)
    return s.render(0.32, 2.6)


@song('sketch_ch1_gate_c')
def sketch_ch1_gate_c():
    """C 村の意地：村の旋律を独奏の弦が速く激しく弾き、手太鼓が駆ける（ラのドリア・132）"""
    import make_se
    s = Song(132, 8)
    for b, ch in enumerate(VILLAGE_A):
        st = b * 4
        for p, low, v in ((0, True, 0.6), (0.5, False, 0.3), (1, False, 0.35), (1.5, True, 0.4), (2, True, 0.55), (2.5, False, 0.3), (3, False, 0.35), (3.5, False, 0.4)):
            s.add(st + p, hand_drum(v * rng.uniform(0.9, 1.0), low), 0.1 if low else 0.3)
        s.add(st, make_se.drum(0.6, 54, 0.8, 0.3) * 0.4, 0.0)
        for i in range(4):
            s.add(st + i, pizz(hz(ch[0]) * (1.5 if i % 2 else 1), 0.5), -0.2)
        for k in ch[1:]:
            s.add(st, tremolo(hz(k), 4.0 * s.beat, 0.08), rng.uniform(-0.5, 0.5))
    for p, nn, l in VILLAGE_MEL:
        s.add(p, solo(hz(nn), l * s.beat * 0.85, 0.26), 0.2)
        s.add(p, solo(hz(nn) / 2, l * s.beat * 0.85, 0.12), -0.2)
    return s.render(0.28, 2.0)


# ── 1章ステージ4のボス「門番」：試作B「立ちはだかる壁」を仕上げる ──
GATE_A = [('A2', 'E3', 'A3', 'C4'), ('A2', 'E3', 'A3', 'C4'), ('Bb2', 'F3', 'Bb3', 'D4'), ('A2', 'E3', 'A3', 'C4'),
          ('G2', 'D3', 'G3', 'Bb3'), ('F2', 'C3', 'F3', 'A3'), ('Bb2', 'F3', 'Bb3', 'D4'), ('A2', 'E3', 'A3', 'C#4')]


@song('bgm_boss_ch1_s4')
def bgm_boss_ch1_s4():
    """1章ステージ4（村の大門）のボス「門番」（試作B「立ちはだかる壁」から）：ラのフリギア・100・32小節（約1分17秒）で切れ目なくくり返す。
    1〜8 はじく弦の重い8分（オクターブ）・足踏みのような太鼓・角笛の和音 → 9〜16 角笛が村の旋律の頭を暗く変えた旋律・太鼓が強まる →
    17〜24 地鳴りと低い持続音・高い所で刻む弦・2拍ごとに門番の重い足音のような大太鼓 → 25〜32 一番強い所（旋律・和音・連打）。シ♭→ラで頭へ"""
    import make_se
    s = Song(100, 32)
    prog = GATE_A * 4
    for b, ch in enumerate(prog):
        st = b * 4; sec = b // 8
        if sec != 2:
            for i in range(8):   # 重い8分（オクターブで）
                s.add(st + i * 0.5, pizz(hz(ch[0]) * (2 if i % 2 else 1), (0.55 if i % 2 == 0 else 0.35) * (1.1 if sec == 3 else 1.0)), -0.15)
            stomp = ((0, 0.6), (1, 0.4), (2, 0.6), (2.5, 0.35), (3, 0.45))
            if sec >= 1: stomp = stomp + ((1.5, 0.3), (3.5, 0.35))
            for p, v in stomp:
                s.add(st + p, make_se.drum(0.7, 56, 0.6 + 0.3 * v, 0.3) * v * 0.7, 0.0)
            if sec == 3 and b % 2 == 1:   # 連打
                for i in range(8): s.add(st + 2 + i * 0.25, hand_drum(0.25 + 0.04 * i, True), rng.uniform(-0.2, 0.2))
        else:   # 足音（2拍ごと）と持続音
            for beat in (0, 2):
                s.add(st + beat, make_se.drum(1.0, 46, 0.9, 0.5) * 0.7, 0.0)
            s.add(st, cello(hz(ch[0]) / 2 if hz(ch[0]) > 100 else hz(ch[0]), 4.0 * s.beat, 0.3), -0.1)
            s.add(st, tremolo(hz(ch[3]) * 2, 4.0 * s.beat, 0.06), 0.5)
            s.add(st, tremolo(hz(ch[3]) * 2 * 2 ** (1 / 12), 4.0 * s.beat, 0.04), -0.5)   # 半音でぶつける（張りつめる）
        if b % 2 == 0 and sec != 2:
            for k, pan in ((ch[0], 0.0), (ch[1], -0.3), (ch[2], 0.3)):
                s.add(st, low_horn(hz(k), 8.0 * s.beat * 0.97, 0.16 if sec != 3 else 0.19), pan)
        if sec != 2:
            s.add(st, tremolo(hz(ch[3]), 4.0 * s.beat, 0.07), 0.5)
    mel = [(0, 'A3', 1.5), (1.5, 'Bb3', .5), (2, 'C4', 1), (3, 'D4', 1), (4, 'C4', 2), (6, 'Bb3', 1), (7, 'A3', 1),
           (8, 'G3', 1.5), (9.5, 'A3', .5), (10, 'Bb3', 1), (11, 'C4', 1), (12, 'A3', 4),
           (16, 'A3', 1.5), (17.5, 'Bb3', .5), (18, 'C4', 1), (19, 'E4', 1), (20, 'D4', 2), (22, 'C4', 1), (23, 'Bb3', 1),
           (24, 'D4', 2), (26, 'Bb3', 2), (28, 'C#4', 4)]
    for base in (32, 96):   # 村の旋律の頭を暗く変えた旋律（角笛）
        for p, nn, l in mel:
            s.add(base + p, low_horn(hz(nn), l * s.beat * 0.95, 0.26), 0.15)
            if base == 96: s.add(base + p, low_horn(hz(nn) / 2, l * s.beat * 0.95, 0.14), -0.15)
    for p in (0, 16, 64, 72, 80, 88):
        s.add(p, rumble(5.0, 0.3 if p < 64 else 0.36), 0.0)
    return s.render(0.32, 2.6)


# ── 1章ステージ8（村長の家の前）のボス「村長」の試作：村の曲（ステージ4〜8）から登場で切り替わる。封印を見守るために作られた村の長 ──
@song('sketch_ch1_chief_a')
def sketch_ch1_chief_a():
    """A 長の威厳：遅め。弦の和音と低い角笛・儀式の太鼓・村の旋律を短調で荘厳に（ラの短調・84）"""
    import make_se
    s = Song(84, 8)
    prog = [('A2', 'E3', 'A3', 'C4', 'E4'), ('F2', 'C3', 'F3', 'A3', 'C4'), ('D3', 'A3', 'D4', 'F4', 'A4'), ('E2', 'B2', 'E3', 'G#3', 'B3'),
            ('A2', 'E3', 'A3', 'C4', 'E4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('F2', 'C3', 'F3', 'A3', 'C4'), ('E2', 'B2', 'E3', 'G#3', 'B3')]
    for b, ch in enumerate(prog):
        st = b * 4
        s.add(st, make_se.drum(1.2, 46, 0.85, 0.5) * 0.6, 0.0)
        s.add(st + 2, make_se.drum(1.0, 52, 0.7, 0.4) * 0.45, 0.0)
        s.add(st + 3, hand_drum(0.3, True), 0.1); s.add(st + 3.5, hand_drum(0.25, True), -0.1)
        for k in ch[1:]:
            s.add(st, strings(hz(k), 4.0 * s.beat, 0.1, att=0.3, rel=0.8), rng.uniform(-0.5, 0.5))
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.3), -0.1)
        s.add(st, low_horn(hz(ch[0]), 4.0 * s.beat * 0.97, 0.16), 0.0)
    mel = [(0, 'A4', 1.5), (1.5, 'C5', .5), (2, 'D5', 1), (3, 'E5', 1), (4, 'F5', 2), (6, 'E5', 1), (7, 'D5', 1),
           (8, 'C5', 1.5), (9.5, 'B4', .5), (10, 'A4', 1), (11, 'B4', 1), (12, 'G#4', 4),
           (16, 'A4', 1.5), (17.5, 'C5', .5), (18, 'D5', 1), (19, 'E5', 1), (20, 'D5', 2), (22, 'B4', 2),
           (24, 'C5', 2), (26, 'B4', 1), (27, 'A4', 1), (28, 'G#4', 4)]
    for p, nn, l in mel:
        s.add(p, solo(hz(nn), l * s.beat * 0.95, 0.24), 0.2)
        s.add(p, low_horn(hz(nn) / 2, l * s.beat * 0.95, 0.14), -0.2)
    return s.render(0.34, 3.0)


@song('sketch_ch1_chief_b')
def sketch_ch1_chief_b():
    """B 霊魂祭の舞：3つずつ刻む儀式の手太鼓・笛の祭りの旋律・霊魂祭の鐘・暗い持続音（ラのフリギア・88、1拍を3つに分ける）"""
    import make_se
    s = Song(88, 8)
    for b in range(8):
        st = b * 4
        for beat in range(4):
            for j, (low, v) in enumerate(((True, 0.5), (False, 0.22), (False, 0.3))):   # ドン・タ・タ（1拍を3つに）
                s.add(st + beat + j / 3, hand_drum(v * (1.15 if beat == 0 and j == 0 else 1.0) * rng.uniform(0.9, 1.0), low), 0.1 if low else 0.3)
        s.add(st, make_se.drum(1.0, 50, 0.7, 0.45) * 0.45, 0.0)
        root = ['A2', 'A2', 'Bb2', 'A2', 'G2', 'A2', 'Bb2', 'A2'][b]
        for beat in range(4):
            s.add(st + beat, pizz(hz(root), 0.45), -0.2); s.add(st + beat + 2 / 3, pizz(hz(root) * 1.5, 0.3), -0.2)
    for b in range(0, 8, 2):
        s.add(b * 4, cello(hz('A1'), 8.2 * s.beat, 0.25), -0.1)
        s.add(b * 4, strings(hz('E3'), 8.0 * s.beat, 0.07, att=1.5, rel=1.5), 0.4)
    mel = [(0, 'E5', 2 / 3), (2 / 3, 'F5', 1 / 3), (1, 'E5', 1), (2, 'D5', 2 / 3), (8 / 3, 'C5', 1 / 3), (3, 'Bb4', 1), (4, 'A4', 3), (7, 'C5', 1),
           (8, 'D5', 2 / 3), (26 / 3, 'E5', 1 / 3), (9, 'F5', 1), (10, 'E5', 1), (11, 'D5', 1), (12, 'E5', 4),
           (16, 'A5', 2 / 3), (50 / 3, 'G5', 1 / 3), (17, 'F5', 1), (18, 'E5', 1), (19, 'D5', 1), (20, 'C5', 2 / 3), (62 / 3, 'Bb4', 1 / 3), (21, 'A4', 1), (22, 'Bb4', 2),
           (24, 'C5', 1), (25, 'Bb4', 1), (26, 'A4', 2), (28, 'A4', 4)]
    for p, nn, l in mel:
        s.add(p, flute(hz(nn), l * s.beat * 0.9, 0.14), 0.2)
    for p, nn in ((0, 'A5'), (4, 'E5'), (12, 'Bb4'), (16, 'A5'), (20, 'E5'), (28, 'A4')):
        s.add(p, bell(hz(nn), 3.0, 0.09), rng.uniform(-0.6, 0.6))
    return s.render(0.32, 2.6)


@song('sketch_ch1_chief_c')
def sketch_ch1_chief_c():
    """C 最後の守り人：速め。刻む弦・角笛の呼び声・駆けるはじく弦・村の旋律を悲壮に（ラの短調・126）"""
    import make_se
    s = Song(126, 8)
    prog = [('A2', 'E3', 'A3', 'C4'), ('F2', 'C3', 'F3', 'A3'), ('G2', 'D3', 'G3', 'B3'), ('E2', 'B2', 'E3', 'G#3'),
            ('A2', 'E3', 'A3', 'C4'), ('D3', 'A3', 'D4', 'F4'), ('F2', 'C3', 'F3', 'A3'), ('E2', 'B2', 'E3', 'G#3')]
    for b, ch in enumerate(prog):
        st = b * 4
        for i in range(8):
            s.add(st + i * 0.5, pizz(hz(ch[0]) * (2 if i in (2, 6) else 1), 0.5 if i % 2 == 0 else 0.32), -0.2)
        for p, v in ((0, 0.6), (1.5, 0.4), (2, 0.55), (3, 0.4), (3.5, 0.3)):
            s.add(st + p, make_se.drum(0.6, 54, 0.75, 0.3) * v * 0.7, 0.0)
        for i in range(4): s.add(st + i + 0.5, hand_drum(0.2, False), 0.3)
        for k in ch[1:]:
            s.add(st, tremolo(hz(k), 4.0 * s.beat, 0.1), rng.uniform(-0.5, 0.5))
    for p, nn, l in VILLAGE_MEL:   # 村の旋律を、短調に寄せて悲壮に（ファ#→ファ）
        nn = nn.replace('F#', 'F')
        s.add(p, solo(hz(nn), l * s.beat * 0.88, 0.25), 0.2)
    for p in (0, 16):
        s.add(p, low_horn(hz('A2'), 1.5, 0.3), -0.1); s.add(p + 1.5, low_horn(hz('E3'), 2.0, 0.3), -0.1)
    return s.render(0.3, 2.2)


# ── 1章ステージ8のボス「村長」：試作A「長の威厳」（ボスらしさ）と C「最後の守り人」（人物像）を合わせる ──
CHIEF_A = [('A2', 'E3', 'A3', 'C4', 'E4'), ('F2', 'C3', 'F3', 'A3', 'C4'), ('D3', 'A3', 'D4', 'F4', 'A4'), ('E2', 'B2', 'E3', 'G#3', 'B3'),
           ('A2', 'E3', 'A3', 'C4', 'E4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('F2', 'C3', 'F3', 'A3', 'C4'), ('E2', 'B2', 'E3', 'G#3', 'B3')]
CHIEF_C = [('A2', 'E3', 'A3', 'C4'), ('F2', 'C3', 'F3', 'A3'), ('G2', 'D3', 'G3', 'B3'), ('E2', 'B2', 'E3', 'G#3'),
           ('A2', 'E3', 'A3', 'C4'), ('D3', 'A3', 'D4', 'F4'), ('F2', 'C3', 'F3', 'A3'), ('E2', 'B2', 'E3', 'G#3')]
CHIEF_MEL = [(0, 'A4', 3), (3, 'C5', 1), (4, 'D5', 2), (6, 'E5', 2), (8, 'F5', 4), (12, 'E5', 2), (14, 'D5', 2),
             (16, 'C5', 3), (19, 'B4', 1), (20, 'A4', 2), (22, 'B4', 2), (24, 'G#4', 8)]   # 長の威厳の旋律を、半分の速さの長い音で


def chief_drive(s, st, ch, strong=1.0):
    """最後の守り人の駆ける刻み（はじく弦・太鼓・刻む弦）"""
    import make_se
    for i in range(8):
        s.add(st + i * 0.5, pizz(hz(ch[0]) * (2 if i in (2, 6) else 1), (0.5 if i % 2 == 0 else 0.32) * strong), -0.2)
    for p, v in ((0, 0.6), (1.5, 0.4), (2, 0.55), (3, 0.4), (3.5, 0.3)):
        s.add(st + p, make_se.drum(0.6, 54, 0.75, 0.3) * v * 0.7 * strong, 0.0)
    for i in range(4): s.add(st + i + 0.5, hand_drum(0.2 * strong, False), 0.3)
    for k in ch[1:4]:
        s.add(st, tremolo(hz(k), 4.0 * s.beat, 0.1 * strong), rng.uniform(-0.5, 0.5))


def chief_majesty(s, st, ch, vel=1.0):
    """長の威厳（半分の速さ）：2拍ごとの儀式の大太鼓・弦の和音・低い角笛"""
    import make_se
    s.add(st, make_se.drum(1.2, 46, 0.85, 0.5) * 0.6 * vel, 0.0)
    s.add(st + 2, make_se.drum(1.0, 52, 0.7, 0.4) * 0.45 * vel, 0.0)
    s.add(st + 3.5, hand_drum(0.3 * vel, True), 0.1)
    for k in ch[1:]:
        s.add(st, strings(hz(k), 4.0 * s.beat, 0.1 * vel, att=0.3, rel=0.8), rng.uniform(-0.5, 0.5))
    s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.3 * vel), -0.1)
    s.add(st, low_horn(hz(ch[0]), 4.0 * s.beat * 0.97, 0.16 * vel), 0.0)


@song('bgm_boss_ch1_s8')
def bgm_boss_ch1_s8():
    """1章ステージ8（村長の家の前）のボス「村長」：試作A「長の威厳」と C「最後の守り人」を合わせた（ボスの重みで、村を守る最後の人を包む）。
    ラの短調・120・32小節（約1分4秒）で切れ目なくくり返す。
    1〜8 威厳（半分の速さの大太鼓・弦の和音・低い角笛・荘厳な旋律）→ 9〜16 守り人（駆けるはじく弦・刻む弦・太鼓・村の旋律を悲壮に）→
    17〜24 見せ場（角笛が荘厳な旋律を堂々と、下で駆ける刻みが続く）→ 25〜32 一番激しい所（角笛の呼び声が加わる）。頭の威厳へ戻る"""
    s = Song(120, 32)
    for b in range(32):
        st = b * 4; sec = b // 8
        if sec == 0:   # 登場してすぐの所なので、しぼんで聞こえないよう強めに
            chief_majesty(s, st, CHIEF_A[b % 8], 1.35)
        elif sec == 1:
            chief_drive(s, st, CHIEF_C[b % 8])
        elif sec == 2:
            chief_majesty(s, st, CHIEF_A[b % 8], 0.8)
            chief_drive(s, st, CHIEF_A[b % 8][:4], 0.75)
        else:
            chief_drive(s, st, CHIEF_C[b % 8], 1.1)
    for p, nn, l in CHIEF_MEL:   # 1〜8：荘厳な旋律（独奏の弦＋低い角笛）
        s.add(p, solo(hz(nn), l * s.beat * 0.95, 0.3), 0.2)
        s.add(p, low_horn(hz(nn) / 2, l * s.beat * 0.95, 0.2), -0.2)
    for base in (32, 96):   # 9〜16・25〜32：村の旋律を短調に寄せて悲壮に
        for p, nn, l in VILLAGE_MEL:
            s.add(base + p, solo(hz(nn.replace('F#', 'F')), l * s.beat * 0.88, 0.25 if base == 32 else 0.27), 0.2)
    for p, nn, l in CHIEF_MEL:   # 17〜24：角笛が荘厳な旋律を堂々と
        s.add(64 + p, low_horn(hz(nn), l * s.beat * 0.95, 0.28), 0.15)
        s.add(64 + p, low_horn(hz(nn) / 2, l * s.beat * 0.95, 0.16), -0.15)
        s.add(64 + p, solo(hz(nn), l * s.beat * 0.95, 0.14), 0.3)
    for p in (32, 48, 96, 104, 112, 120):   # 角笛の呼び声
        s.add(p, low_horn(hz('A2'), 1.5, 0.26), -0.1); s.add(p + 1.5, low_horn(hz('E3'), 2.0, 0.26), -0.1)
    return s.render(0.32, 2.6)


# ── 1章ステージ9〜11（森へ続く道・深い森・森の奥深く）の試作：獣の気配（荒れた森）より深く暗い森。ステージ12 は獣のねぐら（魔族の獣使い） ──
DEEP_PROG = [('A2', 'E3', 'A3', 'C4', 'E4'), ('F2', 'C3', 'F3', 'A3', 'C4'), ('D3', 'A3', 'D4', 'F4', 'A4'), ('E2', 'B2', 'E3', 'G3', 'B3'),
             ('A2', 'E3', 'A3', 'C4', 'E4'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('D3', 'A3', 'D4', 'F4', 'A4'), ('E2', 'B2', 'E3', 'G#3', 'B3')]


@song('sketch_ch1_deep_a')
def sketch_ch1_deep_a():
    """A 森の奥へ：低い弦の持続音・竪琴の低い分散和音・低めの笛・まばらな鐘・葉ずれと遠くのふくろう（ラの短調・84）"""
    s = Song(84, 8)
    for b, ch in enumerate(DEEP_PROG):
        st = b * 4
        arp(s, st, (ch[0], ch[1], ch[2], ch[3], ch[2]), [0, 1, 2, 3, 2, 1], 2 / 3, 0.3, -0.3)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.22), -0.1)
        s.add(st, strings(hz(ch[2]), 4.0 * s.beat, 0.06, att=1.2, rel=1.2), 0.4)
        s.add(st, hand_drum(0.25, True), 0.0)
        s.add(st + 2.5, hand_drum(0.15, True), 0.0)
    mel = [(0, 'E4', 2), (2, 'A4', 2), (4, 'C5', 3), (7, 'A4', 1), (8, 'D5', 2), (10, 'C5', 1), (11, 'A4', 1), (12, 'B4', 4),
           (16, 'E4', 2), (18, 'A4', 1), (19, 'B4', 1), (20, 'C5', 2), (22, 'E5', 2), (24, 'D5', 2), (26, 'C5', 1), (27, 'B4', 1), (28, 'G#4', 4)]
    for p, nn, l in mel:
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.13), 0.2)
    L = 8 * 4 * s.beat
    s.add(0, leaves(L + 3.0, 0.06, 3.0), -0.4); s.add(0, leaves(L + 3.0, 0.05, 3.0), 0.4)
    s.add(9, owl(0.05), -0.7); s.add(25, owl(0.045), 0.6)
    for p, nn in ((4, 'E5'), (20, 'A5')):
        s.add(p, bell(hz(nn), 3.0, 0.06), rng.uniform(-0.6, 0.6))
    return s.render(0.36, 3.0)


@song('sketch_ch1_deep_b')
def sketch_ch1_deep_b():
    """B 獣たちの森：手太鼓の部族的なリズム・はじく低い弦の音型・遠くの獣の鳴き声が何度も・低い角笛（ラのフリギア・104）"""
    s = Song(104, 8)
    roots = ['A2', 'A2', 'Bb2', 'A2', 'G2', 'A2', 'Bb2', 'A2']
    for b, r in enumerate(roots):
        st = b * 4
        for p, low, v in ((0, True, 0.55), (0.75, False, 0.25), (1.5, True, 0.4), (2, False, 0.3), (2.5, True, 0.45), (3.25, False, 0.25), (3.5, False, 0.3)):
            s.add(st + p, hand_drum(v * rng.uniform(0.9, 1.0), low), 0.1 if low else 0.3)
        for p, m in ((0, 1), (0.5, 1), (1, 1.5), (1.5, 1), (2, 1), (2.5, 2), (3, 1.5), (3.5, 1.335)):
            s.add(st + p, pizz(hz(r) * m, 0.42 if p % 1 == 0 else 0.28), -0.2)
        s.add(st, cello(hz(r) / 2 if hz(r) > 100 else hz(r), 4.0 * s.beat, 0.2), -0.1)
    for p in (0, 16):
        s.add(p, low_horn(hz('A2'), 3.0, 0.22), 0.2); s.add(p + 8, low_horn(hz('Bb2'), 3.0, 0.2), 0.2)
    L = 8 * 4 * s.beat
    s.add(0, leaves(L + 3.0, 0.05, 3.0), -0.4)
    for p, pan in ((3, -0.7), (11, 0.6), (19.5, -0.5), (27, 0.7)):
        s.add(p, beast_call(0.07), pan)
    s.add(14.3, twig(0.08), 0.5); s.add(22.6, twig(0.07), -0.6)
    return s.render(0.32, 2.6)


@song('sketch_ch1_deep_c')
def sketch_ch1_deep_c():
    """C 古の樹々：合奏の弦がゆっくりふくらむ和音・水晶の鐘・低い太鼓がまれに・葉ずれ（ラのドリア・72）"""
    import make_se
    s = Song(72, 8)
    prog = [('A2', 'E3', 'A3', 'C4', 'E4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('F2', 'C3', 'F3', 'A3', 'C4'), ('D3', 'A3', 'D4', 'F#4', 'A4'),
            ('A2', 'E3', 'A3', 'C4', 'E4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('F2', 'C3', 'F3', 'A3', 'C4'), ('E2', 'B2', 'E3', 'G#3', 'B3')]
    for b, ch in enumerate(prog):
        st = b * 4
        for k in ch[1:]:
            s.add(st, strings(hz(k), 4.0 * s.beat, 0.1, att=1.4, rel=1.4), rng.uniform(-0.6, 0.6))
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.25), -0.1)
        arp(s, st, ch, [2, 3, 4, 3], 1.0, 0.18, -0.3)
        if b % 2 == 0: s.add(st, make_se.drum(1.4, 44, 0.6, 0.6) * 0.35, 0.0)
    mel = [(0, 'A4', 4), (4, 'B4', 2), (6, 'D5', 2), (8, 'C5', 4), (12, 'A4', 2), (14, 'F#4', 2),
           (16, 'E4', 2), (18, 'A4', 2), (20, 'B4', 2), (22, 'D5', 2), (24, 'C5', 2), (26, 'A4', 2), (28, 'G#4', 4)]
    for p, nn, l in mel:
        s.add(p, solo(hz(nn), l * s.beat * 0.95, 0.18), 0.15)
    L = 8 * 4 * s.beat
    s.add(0, leaves(L + 3.0, 0.06, 3.0), -0.4); s.add(0, leaves(L + 3.0, 0.05, 3.0), 0.4)
    for p, nn in ((0, 'A5'), (6, 'E5'), (12, 'C6'), (16, 'A5'), (22, 'D6'), (28, 'B5')):
        s.add(p + 0.02, bell(hz(nn), 3.0, 0.07), rng.uniform(-0.7, 0.7))
    return s.render(0.4, 3.4)


# ── 1章ステージ9〜11（森へ続く道・深い森・森の奥深く）：試作B「獣たちの森」を仕上げる。ステージ12（獣のねぐら・魔族の獣使い）へ近づく道 ──
BEASTS_ROOTS = ['A2', 'A2', 'Bb2', 'A2', 'G2', 'A2', 'Bb2', 'A2']
BEASTS_MEL = [(0, 'A4', 1), (1, 'Bb4', .5), (1.5, 'A4', .5), (2, 'G4', 1), (3, 'E4', 1), (4, 'F4', 1.5), (5.5, 'E4', .5), (6, 'D4', 2),
              (8, 'E4', 1), (9, 'F4', 1), (10, 'G4', 1), (11, 'A4', 1), (12, 'Bb4', 2), (14, 'A4', 2),
              (16, 'C5', 1), (17, 'Bb4', .5), (17.5, 'A4', .5), (18, 'G4', 1), (19, 'F4', 1), (20, 'E4', 2), (22, 'F4', 1), (23, 'G4', 1),
              (24, 'A4', 1.5), (25.5, 'G4', .5), (26, 'F4', 1), (27, 'E4', 1), (28, 'A4', 4)]


@song('bgm_battle_ch1_forest')
def bgm_battle_ch1_forest():
    """1章ステージ9〜11（森へ続く道・深い森・森の奥深く）「獣たちの森」（試作3つから。森の奥へ・古の樹々もあった）：ラのフリギア・104・32小節（約1分14秒）で切れ目なくくり返す。
    1〜8 部族的な手太鼓・はじく低い弦の音型・遠くの獣の声・低い角笛 → 9〜16 独奏の弦の荒々しい古い旋律 →
    17〜24 太鼓が減り、低い角笛の持続音と高い所の刻み・獣の声と枝の音が近づく（獣使いの気配）→ 25〜32 一番強い所（笛と弦の旋律・太鼓の追加・角笛の呼び声）"""
    s = Song(104, 32)
    for b in range(32):
        st = b * 4; sec = b // 8; r = BEASTS_ROOTS[b % 8]
        hits = ((0, True, 0.55), (0.75, False, 0.25), (1.5, True, 0.4), (2, False, 0.3), (2.5, True, 0.45), (3.25, False, 0.25), (3.5, False, 0.3))
        if sec == 2: hits = ((0, True, 0.45), (2.5, True, 0.3))
        if sec == 3: hits = hits + ((1, False, 0.22), (3, True, 0.35), (3.75, False, 0.2))
        for p, low, v in hits:
            s.add(st + p, hand_drum(v * rng.uniform(0.9, 1.0), low), 0.1 if low else 0.3)
        if sec != 2:
            for p, m in ((0, 1), (0.5, 1), (1, 1.5), (1.5, 1), (2, 1), (2.5, 2), (3, 1.5), (3.5, 1.335)):
                s.add(st + p, pizz(hz(r) * m, (0.42 if p % 1 == 0 else 0.28) * (1.1 if sec == 3 else 1.0)), -0.2)
        else:
            for p in (0, 2):
                s.add(st + p, pizz(hz(r), 0.35), -0.2)
            s.add(st, tremolo(hz(r) * 4, 4.0 * s.beat, 0.05), 0.5)
        s.add(st, cello(hz(r) / 2 if hz(r) > 100 else hz(r), 4.0 * s.beat, 0.2 if sec != 2 else 0.26), -0.1)
    for base in (0, 32, 96):   # 低い角笛の呼び声
        s.add(base, low_horn(hz('A2'), 3.0, 0.22), 0.2); s.add(base + 8, low_horn(hz('Bb2'), 3.0, 0.2), 0.2)
        s.add(base + 16, low_horn(hz('A2'), 3.0, 0.22), 0.2); s.add(base + 24, low_horn(hz('Bb2'), 3.0, 0.2), 0.2)
    for b in range(64, 96, 8):   # 獣使いの気配：低い角笛の持続音
        s.add(b, low_horn(hz('A1'), 8.0 * s.beat, 0.2), 0.0)
    for p, nn, l in BEASTS_MEL:
        s.add(32 + p, solo(hz(nn), l * s.beat * 0.9, 0.22), 0.2)
        s.add(96 + p, solo(hz(nn), l * s.beat * 0.9, 0.22), 0.2)
        s.add(96 + p, flute(hz(nn) * 2, l * s.beat * 0.88, 0.09), -0.25)
    L = 32 * 4 * s.beat
    s.add(0, leaves(L + 3.0, 0.05, 3.0), -0.4)
    for p, v, pan in ((3, 0.07, -0.7), (11, 0.07, 0.6), (19.5, 0.07, -0.5), (27, 0.07, 0.7), (43, 0.06, -0.6), (55, 0.06, 0.6),
                      (67, 0.09, -0.4), (74, 0.1, 0.35), (81, 0.1, -0.3), (88, 0.11, 0.3), (107, 0.07, -0.6), (119, 0.07, 0.6)):
        s.add(p, beast_call(v), pan)   # 17〜24 は近く（大きく・真ん中寄り）
    for p, v, pan in ((14.3, 0.08, 0.5), (22.6, 0.07, -0.6), (65.5, 0.1, 0.4), (70.2, 0.1, -0.3), (77.8, 0.11, 0.3), (85.1, 0.11, -0.4), (92.4, 0.1, 0.2)):
        s.add(p, twig(v), pan)
    return s.render(0.32, 2.6)


# ── 1章ステージ12（獣のねぐら）の試作：ボス「魔族の獣使い」の登場で、この曲からボス曲に切り替わる ──
@song('sketch_ch1_den_a')
def sketch_ch1_den_a():
    """A ねぐらの闇：低い持続音・ゆっくり重い手太鼓・低い角笛・獣の低いうなり声と息づかい・しずく（ラのフリギア・80）"""
    import make_se
    s = Song(80, 8)
    for b in range(8):
        st = b * 4
        s.add(st, make_se.drum(1.2, 48, 0.6, 0.5) * 0.4, 0.0)
        s.add(st + 1.5, hand_drum(0.3, True), -0.1); s.add(st + 2.5, hand_drum(0.25, True), 0.1)
        r = ['A1', 'A1', 'Bb1', 'A1', 'G1', 'A1', 'Bb1', 'A1'][b]
        s.add(st, cello(hz(r) * 2, 4.0 * s.beat, 0.26), -0.1)
        s.add(st, strings(hz(r) * 4, 4.0 * s.beat, 0.05, att=1.5, rel=1.5), 0.4)
    for p in (0, 16):
        s.add(p, low_horn(hz('A2'), 5.0, 0.2), 0.2); s.add(p + 8, low_horn(hz('Bb2'), 5.0, 0.18), 0.2)
    mel = [(4, 'E4', 2), (6, 'F4', 2), (8, 'E4', 4), (20, 'C4', 2), (22, 'Bb3', 2), (24, 'A3', 4)]
    for p, nn, l in mel:
        s.add(p, solo(hz(nn), l * s.beat * 0.95, 0.16), 0.15)
    for p, pan in ((2, -0.6), (13, 0.5), (26, -0.3)):
        s.add(p, growl(rng.uniform(1.0, 1.6), 0.08), pan)
    for p, pan in ((6, 0.6), (18, -0.5), (30, 0.4)):
        s.add(p, breath(1.4, 0.06), pan)
    t = 1.0
    while t < 31:
        s.add(t, drip(0.04), rng.uniform(-0.8, 0.8)); t += rng.uniform(2.5, 5.0)
    return s.render(0.42, 3.2)


@song('sketch_ch1_den_b')
def sketch_ch1_den_b():
    """B 獣の群れ：獣たちの森の旋律と音型を引き継いで速く・獣の声が多い（ラのフリギア・116）"""
    s = Song(116, 8)
    for b in range(8):
        st = b * 4; r = BEASTS_ROOTS[b]
        for p, low, v in ((0, True, 0.6), (0.5, False, 0.3), (0.75, False, 0.25), (1.5, True, 0.45), (2, False, 0.3), (2.5, True, 0.5), (3, False, 0.3), (3.25, False, 0.25), (3.5, True, 0.4)):
            s.add(st + p, hand_drum(v * rng.uniform(0.9, 1.0), low), 0.1 if low else 0.3)
        for p, m in ((0, 1), (0.5, 1), (1, 1.5), (1.5, 1), (2, 1), (2.5, 2), (3, 1.5), (3.5, 1.335)):
            s.add(st + p, pizz(hz(r) * m, 0.45 if p % 1 == 0 else 0.3), -0.2)
        s.add(st, tremolo(hz(r) * 2, 4.0 * s.beat, 0.07), 0.4)
        s.add(st, cello(hz(r) / 2 if hz(r) > 100 else hz(r), 4.0 * s.beat, 0.22), -0.1)
    for p, nn, l in BEASTS_MEL:
        s.add(p, solo(hz(nn), l * s.beat * 0.88, 0.24), 0.2)
    for p, pan in ((2, -0.7), (6.5, 0.6), (12, -0.5), (18, 0.7), (23, -0.6), (29, 0.5)):
        s.add(p, beast_call(0.08), pan)
    s.add(9, growl(1.2, 0.07), 0.3); s.add(25, growl(1.2, 0.07), -0.3)
    return s.render(0.3, 2.4)


@song('sketch_ch1_den_c')
def sketch_ch1_den_c():
    """C 魔の気配：半音でぶつかる弦の和音・鼓動の太鼓・不穏な鐘・低い弦がふくらむ（ラ・92）"""
    s = Song(92, 8)
    for b in range(8):
        st = b * 4
        for beat in range(4):   # 鼓動
            s.add(st + beat, hand_drum(0.45 if beat % 2 == 0 else 0.35, True), 0.0)
            s.add(st + beat + 0.28, hand_drum(0.2, True), 0.0)
        top = ['E4', 'F4', 'E4', 'Eb4', 'E4', 'F4', 'G4', 'F4'][b]
        s.add(st, tremolo(hz(top), 4.0 * s.beat, 0.07), 0.4)
        s.add(st, tremolo(hz(top) * 2 ** (1 / 12), 4.0 * s.beat, 0.05), -0.4)   # 半音上でぶつける
        s.add(st, strings(hz('A3'), 4.0 * s.beat, 0.06, att=1.0, rel=1.0), 0.2)
        s.add(st, cello(hz('A1') if b % 4 != 3 else hz('Bb1'), 4.0 * s.beat, 0.28), -0.1)
    for p, nn in ((0, 'A5'), (5, 'Eb5'), (12, 'Bb4'), (16, 'A5'), (21, 'Eb5'), (28, 'Bb4')):
        s.add(p, bell(hz(nn), 3.0, 0.09), rng.uniform(-0.6, 0.6))
    s.add(8, rumble(5.0, 0.28), 0.0); s.add(24, rumble(5.0, 0.28), 0.0)
    s.add(14, growl(1.4, 0.06), 0.5)
    return s.render(0.36, 3.0)


# ── 1章ステージ12（獣のねぐら）：試作B「獣の群れ」のリズムと曲調に、C「魔の気配」の不気味さを重ねる ──
DEN_TOP = ['E4', 'F4', 'E4', 'Eb4', 'E4', 'F4', 'G4', 'F4']   # 魔の気配の刻む弦（半音上と重ねてぶつける）


@song('bgm_battle_ch1_den')
def bgm_battle_ch1_den():
    """1章ステージ12（獣のねぐら）：試作B「獣の群れ」のリズム（部族的な手太鼓・はじく弦の音型・獣たちの森の旋律）に、C「魔の気配」（半音でぶつかる刻む弦・鼓動・不穏な鐘・地鳴り）を重ねた。
    ラのフリギア・116・32小節（約1分6秒）で切れ目なくくり返す。ボス「魔族の獣使い」の登場で bgm_boss_ch1_s12 に切り替わる。
    1〜8 群れのリズム・後ろにうっすらぶつかる弦 → 9〜16 旋律（独奏の弦）・不穏な鐘 → 17〜24 魔の気配が濃く（鼓動・強いぶつかり・うなり声・地鳴り。はじく弦は続く）→ 25〜32 全部そろう"""
    s = Song(116, 32)
    for b in range(32):
        st = b * 4; sec = b // 8; r = BEASTS_ROOTS[b % 8]
        tribal = ((0, True, 0.6), (0.5, False, 0.3), (0.75, False, 0.25), (1.5, True, 0.45), (2, False, 0.3), (2.5, True, 0.5), (3, False, 0.3), (3.25, False, 0.25), (3.5, True, 0.4))
        if sec == 2: tribal = ((0, True, 0.5), (1.5, True, 0.35), (2.5, True, 0.4), (3.5, False, 0.25))
        for p, low, v in tribal:
            s.add(st + p, hand_drum(v * rng.uniform(0.9, 1.0), low), 0.1 if low else 0.3)
        if sec >= 2:   # 鼓動
            for beat in range(4):
                s.add(st + beat, hand_drum(0.32 if beat % 2 == 0 else 0.24, True), -0.05)
                s.add(st + beat + 0.28, hand_drum(0.16, True), -0.05)
        for p, m in ((0, 1), (0.5, 1), (1, 1.5), (1.5, 1), (2, 1), (2.5, 2), (3, 1.5), (3.5, 1.335)):
            s.add(st + p, pizz(hz(r) * m, (0.45 if p % 1 == 0 else 0.3) * (0.8 if sec == 2 else 1.0)), -0.2)
        top = DEN_TOP[b % 8]
        clash = (0.035, 0.06, 0.09, 0.08)[sec]
        s.add(st, tremolo(hz(top), 4.0 * s.beat, clash), 0.4)
        s.add(st, tremolo(hz(top) * 2 ** (1 / 12), 4.0 * s.beat, clash * 0.75), -0.4)
        s.add(st, cello(hz(r) / 2 if hz(r) > 100 else hz(r), 4.0 * s.beat, 0.24), -0.1)
    for base in (32, 96):
        for p, nn, l in BEASTS_MEL:
            s.add(base + p, solo(hz(nn), l * s.beat * 0.88, 0.24 if base == 32 else 0.26), 0.2)
    for base in (32, 64, 96):   # 不穏な鐘
        for p, nn in ((0, 'A5'), (5, 'Eb5'), (12, 'Bb4'), (16, 'A5'), (21, 'Eb5'), (28, 'Bb4')):
            s.add(base + p, bell(hz(nn), 3.0, 0.08), rng.uniform(-0.6, 0.6))
    for p in (64, 80):
        s.add(p, rumble(5.0, 0.3), 0.0)
    for p, pan in ((66, -0.5), (74, 0.5), (84, -0.3), (90, 0.4)):
        s.add(p, growl(1.3, 0.08), pan)
    for p, pan in ((2, -0.7), (12, 0.6), (40, -0.5), (54, 0.6), (102, -0.6), (116, 0.6)):
        s.add(p, beast_call(0.07), pan)
    return s.render(0.32, 2.6)


# ── 1章ステージ12のボス「魔族の獣使い」の試作（1章の最後のボス）：獣のねぐらから登場で切り替わる。獣たちの森の旋律と、半音でぶつかる魔の気配を引き継ぐ ──
def roar(vel=0.12):
    """獣が吠える（うなり声の部品を短く強く。出だしが少し高く、下がる）"""
    import make_se
    d = 0.7
    n = n_of(d)
    f = rng.uniform(90, 120) * (1.4 - 0.5 * np.linspace(0, 1, n)) * make_se.turb(n, 8, 0.12)
    v = make_se.pulses(f, d, 0.08, 0.5) * make_se.turb(n, 30, 0.9)
    v = make_se.formant(v, [500, 1100, 2200], [250, 350, 450], [1, 0.6, 0.2]) + bp(noise(d), 300, 1800) * 0.08
    v = v * np.clip(np.arange(n) / n_of(0.04), 0, 1) * np.exp(-np.arange(n) / SR / 0.3)
    return lp(v / (np.abs(v).max() + 1e-9), 2200, 2) * vel


@song('sketch_ch1_tamer_a')
def sketch_ch1_tamer_a():
    """A 魔獣の主：大太鼓・低い角笛が号令のように吹く・強拍で獣が吠える・半音でぶつかる刻む弦（ラのフリギア・120）"""
    import make_se
    s = Song(120, 8)
    for b in range(8):
        st = b * 4; r = BEASTS_ROOTS[b]
        for beat, v in ((0, 0.65), (1.5, 0.4), (2, 0.6), (3, 0.45), (3.5, 0.35)):
            s.add(st + beat, make_se.drum(0.8, 50, 0.85, 0.35) * v * 0.8, 0.0)
        for i in range(8):
            s.add(st + i * 0.5, pizz(hz(r) * (2 if i % 2 else 1), 0.5 if i % 2 == 0 else 0.32), -0.2)
        top = DEN_TOP[b]
        s.add(st, tremolo(hz(top), 4.0 * s.beat, 0.09), 0.4); s.add(st, tremolo(hz(top) * 2 ** (1 / 12), 4.0 * s.beat, 0.07), -0.4)
        s.add(st, cello(hz(r) / 2 if hz(r) > 100 else hz(r), 4.0 * s.beat, 0.26), -0.1)
        if b % 2 == 0: s.add(st, roar(0.1), rng.choice([-0.5, 0.5]))
    call = [(0, 'A3', .75), (.75, 'A3', .25), (1, 'Bb3', 1), (2, 'A3', 2), (8, 'A3', .75), (8.75, 'A3', .25), (9, 'C4', 1), (10, 'Bb3', 2),
            (16, 'E4', .75), (16.75, 'E4', .25), (17, 'F4', 1), (18, 'E4', 2), (24, 'D4', 1), (25, 'C4', 1), (26, 'Bb3', 1), (27, 'A3', 1), (28, 'A3', 4)]
    for p, nn, l in call:
        s.add(p, low_horn(hz(nn), l * s.beat * 0.95, 0.3), 0.15); s.add(p, low_horn(hz(nn) / 2, l * s.beat * 0.95, 0.18), -0.15)
    return s.render(0.32, 2.6)


@song('sketch_ch1_tamer_b')
def sketch_ch1_tamer_b():
    """B 鞭と咆哮：手太鼓が倍の速さで駆け・はじく弦が細かく刻み・独奏の弦が旋律を荒々しく・獣の声がたくさん（ラのフリギア・138）"""
    import make_se
    s = Song(138, 8)
    for b in range(8):
        st = b * 4; r = BEASTS_ROOTS[b]
        for i in range(16):
            low = i % 4 == 0 or i in (6, 10)
            s.add(st + i * 0.25, hand_drum((0.5 if low else 0.22) * rng.uniform(0.85, 1.0), low), 0.1 if low else 0.3)
        s.add(st, make_se.drum(0.6, 52, 0.85, 0.3) * 0.5, 0.0); s.add(st + 2, make_se.drum(0.6, 56, 0.8, 0.3) * 0.4, 0.0)
        for i in range(8):
            s.add(st + i * 0.5, pizz(hz(r) * (1, 1, 1.5, 1, 2, 1, 1.5, 1.335)[i], 0.42), -0.2)
        top = DEN_TOP[b]
        s.add(st, tremolo(hz(top), 4.0 * s.beat, 0.07), 0.4); s.add(st, tremolo(hz(top) * 2 ** (1 / 12), 4.0 * s.beat, 0.05), -0.4)
    for p, nn, l in BEASTS_MEL:
        s.add(p, solo(hz(nn), l * s.beat * 0.85, 0.27), 0.2); s.add(p, solo(hz(nn) / 2, l * s.beat * 0.85, 0.13), -0.2)
    for p, pan in ((1, -0.6), (5.5, 0.6), (9, -0.4), (13.5, 0.5), (17, -0.6), (21.5, 0.6), (25, -0.4), (29.5, 0.5)):
        s.add(p, beast_call(0.08) if p % 2 else roar(0.09), pan)
    return s.render(0.28, 2.2)


@song('sketch_ch1_tamer_c')
def sketch_ch1_tamer_c():
    """C 魔族の儀式：鼓動から大きくふくらむ・弦の和音と短調の角笛・不穏な鐘・旋律を長い音で壮大に（ラのフリギア・100）"""
    import make_se
    s = Song(100, 8)
    chords = [('A2', 'E3', 'A3', 'C4', 'E4'), ('Bb2', 'F3', 'Bb3', 'D4', 'F4'), ('G2', 'D3', 'G3', 'Bb3', 'D4'), ('A2', 'E3', 'A3', 'C4', 'E4'),
              ('F2', 'C3', 'F3', 'A3', 'C4'), ('Bb2', 'F3', 'Bb3', 'D4', 'F4'), ('G2', 'D3', 'G3', 'Bb3', 'D4'), ('A2', 'E3', 'A3', 'C#4', 'E4')]
    for b, ch in enumerate(chords):
        st = b * 4
        for beat in range(4):
            s.add(st + beat, hand_drum(0.45 if beat % 2 == 0 else 0.35, True), 0.0); s.add(st + beat + 0.28, hand_drum(0.2, True), 0.0)
        s.add(st, make_se.drum(1.2, 44, 0.85, 0.5) * 0.55, 0.0)
        for k in ch[1:]:
            s.add(st, strings(hz(k), 4.0 * s.beat, 0.1 + 0.01 * b, att=0.4, rel=0.8), rng.uniform(-0.5, 0.5))
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.3), -0.1)
        s.add(st, low_horn(hz(ch[0]), 4.0 * s.beat * 0.97, 0.18), 0.0); s.add(st, low_horn(hz(ch[2]), 4.0 * s.beat * 0.97, 0.12), 0.25)
    mel = [(0, 'A4', 3), (3, 'Bb4', 1), (4, 'C5', 2), (6, 'D5', 2), (8, 'Bb4', 4), (12, 'A4', 4),
           (16, 'C5', 3), (19, 'D5', 1), (20, 'E5', 2), (22, 'F5', 2), (24, 'D5', 2), (26, 'Bb4', 2), (28, 'C#5', 4)]
    for p, nn, l in mel:
        s.add(p, solo(hz(nn), l * s.beat * 0.95, 0.26), 0.2); s.add(p, low_horn(hz(nn) / 2, l * s.beat * 0.95, 0.16), -0.2)
    for p, nn in ((0, 'A5'), (8, 'Eb5'), (16, 'A5'), (24, 'Eb5')):
        s.add(p, bell(hz(nn), 3.0, 0.1), rng.uniform(-0.6, 0.6))
    s.add(12, roar(0.08), 0.5); s.add(28, roar(0.08), -0.5)
    return s.render(0.36, 3.0)


# ── 1章ステージ12のボス「魔族の獣使い」：試作C「魔族の儀式」を仕上げる（1章の最後のボス）──
RITE_CHORDS = [('A2', 'E3', 'A3', 'C4', 'E4'), ('Bb2', 'F3', 'Bb3', 'D4', 'F4'), ('G2', 'D3', 'G3', 'Bb3', 'D4'), ('A2', 'E3', 'A3', 'C4', 'E4'),
               ('F2', 'C3', 'F3', 'A3', 'C4'), ('Bb2', 'F3', 'Bb3', 'D4', 'F4'), ('G2', 'D3', 'G3', 'Bb3', 'D4'), ('A2', 'E3', 'A3', 'C#4', 'E4')]
RITE_MEL = [(0, 'A4', 3), (3, 'Bb4', 1), (4, 'C5', 2), (6, 'D5', 2), (8, 'Bb4', 4), (12, 'A4', 4),
            (16, 'C5', 3), (19, 'D5', 1), (20, 'E5', 2), (22, 'F5', 2), (24, 'D5', 2), (26, 'Bb4', 2), (28, 'C#5', 4)]


@song('bgm_boss_ch1_s12')
def bgm_boss_ch1_s12():
    """1章ステージ12（獣のねぐら）のボス「魔族の獣使い」「魔族の儀式」（試作3つから。魔獣の主・鞭と咆哮もあった）：ラのフリギア・100・32小節（約1分17秒）で切れ目なくくり返す。
    1〜8 鼓動の太鼓・ふくらむ弦の和音・角笛の和音・壮大な旋律・不穏な鐘 → 9〜16 ねぐらの部族的な太鼓とはじく弦の音型が加わり動き出す・ぶつかる刻む弦 →
    17〜24 儀式の頂点（毎拍の大太鼓・角笛が旋律を堂々と・高い弦・獣の吠え声・地鳴り）→ 25〜32 鼓動と鐘とぶつかる弦に静まり、低い弦が旋律をつぶやく。頭へ"""
    import make_se
    s = Song(100, 32)
    for b in range(32):
        st = b * 4; sec = b // 8; ch = RITE_CHORDS[b % 8]; r = BEASTS_ROOTS[b % 8]
        for beat in range(4):   # 鼓動
            s.add(st + beat, hand_drum(0.45 if beat % 2 == 0 else 0.35, True), 0.0); s.add(st + beat + 0.28, hand_drum(0.2, True), 0.0)
        if sec != 3:
            s.add(st, make_se.drum(1.2, 44, 0.85, 0.5) * 0.55, 0.0)
            for k in ch[1:]:
                s.add(st, strings(hz(k), 4.0 * s.beat, (0.1 + 0.01 * (b % 8)) * (1.15 if sec == 2 else 1.35 if sec == 0 else 1.0), att=0.4, rel=0.8), rng.uniform(-0.5, 0.5))
            boost = 1.3 if sec == 0 else 1.0   # 登場してすぐの所は、しぼんで聞こえないよう強めに
            s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.3 * boost), -0.1)
            s.add(st, low_horn(hz(ch[0]), 4.0 * s.beat * 0.97, 0.18 * boost), 0.0); s.add(st, low_horn(hz(ch[2]), 4.0 * s.beat * 0.97, 0.12 * boost), 0.25)
        if sec == 1:   # ねぐらの部族的な太鼓とはじく弦
            for p, low, v in ((0.75, False, 0.25), (1.5, True, 0.4), (2, False, 0.3), (3.25, False, 0.25), (3.5, True, 0.35)):
                s.add(st + p, hand_drum(v, low), 0.1 if low else 0.3)
            for p, m in ((0, 1), (0.5, 1), (1, 1.5), (1.5, 1), (2, 1), (2.5, 2), (3, 1.5), (3.5, 1.335)):
                s.add(st + p, pizz(hz(r) * m, 0.4 if p % 1 == 0 else 0.26), -0.2)
        if sec == 2:   # 頂点：毎拍の大太鼓・高い弦
            for beat in (1, 2, 3):
                s.add(st + beat, make_se.drum(0.9, 48, 0.8, 0.4) * 0.4, 0.0)
            s.add(st, strings(hz(ch[3]) * 2, 4.0 * s.beat, 0.07, att=0.3, rel=0.8), 0.5)
            for p, m in ((0, 1), (1, 1.5), (2, 1), (3, 2)):
                s.add(st + p, pizz(hz(r) * m, 0.38), -0.2)
        if sec in (1, 3):   # 半音でぶつかる刻む弦
            top = DEN_TOP[b % 8]
            v = 0.08 if sec == 1 else 0.07
            s.add(st, tremolo(hz(top), 4.0 * s.beat, v), 0.4); s.add(st, tremolo(hz(top) * 2 ** (1 / 12), 4.0 * s.beat, v * 0.75), -0.4)
        if sec == 3:
            s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.24), -0.1)
            s.add(st, strings(hz(ch[1]), 4.0 * s.beat, 0.05, att=1.2, rel=1.2), 0.3)
    for p, nn, l in RITE_MEL:   # 1〜8：壮大な旋律（独奏の弦＋角笛）
        s.add(p, solo(hz(nn), l * s.beat * 0.95, 0.32), 0.2); s.add(p, low_horn(hz(nn) / 2, l * s.beat * 0.95, 0.2), -0.2)
    for p, nn, l in BEASTS_MEL:   # 9〜16：獣たちの森の旋律
        s.add(32 + p, solo(hz(nn), l * s.beat * 0.88, 0.24), 0.2)
    for p, nn, l in RITE_MEL:   # 17〜24：角笛が旋律を堂々と
        s.add(64 + p, low_horn(hz(nn), l * s.beat * 0.95, 0.28), 0.15); s.add(64 + p, low_horn(hz(nn) / 2, l * s.beat * 0.95, 0.18), -0.15)
        s.add(64 + p, solo(hz(nn), l * s.beat * 0.95, 0.16), 0.3)
    for p, nn, l in RITE_MEL:   # 25〜32：低い弦が旋律をつぶやく（1オクターブ下）
        s.add(96 + p, solo(hz(nn) / 2, l * s.beat * 0.95, 0.2), 0.0)
    for base in (0, 64, 96):
        for p, nn in ((0, 'A5'), (8, 'Eb5'), (16, 'A5'), (24, 'Eb5')):
            s.add(base + p, bell(hz(nn), 3.0, 0.1), rng.uniform(-0.6, 0.6))
    for p, pan in ((12, 0.5), (28, -0.5), (66, 0.5), (74, -0.4), (82, 0.4), (90, -0.5), (108, 0.3)):
        s.add(p, roar(0.09), pan)
    for p in (64, 80):
        s.add(p, rumble(5.0, 0.32), 0.0)
    return s.render(0.36, 3.0)


# ━━━━━━━━━━ 2章「エルフの森」（2026-11-09）━━━━━━━━━━
# 1〜4 草原と川（森の外の草原・花の丘・河原・浅瀬の渡し）／5〜7 エルフの森（章の基本）／8 樹上の里／9〜11 光る森／12 世界樹
# 1章（ラのドリア・野生の森）と分けるため、明るい調や、エルフの魔法らしい「リディア」（4番目の音が半音高い、浮かぶような響き）を使う
# ── 1〜4 草原と川の試作 ──
@song('sketch_ch2_meadow_a')
def sketch_ch2_meadow_a():
    """A 風の草原：竪琴の3連の分散和音が駆け、笛が明るく歌う。弦の和音・駆ける手太鼓・風と小鳥（レの長調・108）"""
    s = Song(108, 8)
    prog = [('D3', 'A3', 'D4', 'F#4', 'A4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('B2', 'F#3', 'B3', 'D4', 'F#4'), ('A2', 'E3', 'A3', 'C#4', 'E4'),
            ('D3', 'A3', 'D4', 'F#4', 'A4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('E3', 'B3', 'E4', 'G4', 'B4'), ('A2', 'E3', 'A3', 'C#4', 'E4')]
    for b, ch in enumerate(prog):
        st = b * 4
        arp(s, st, ch, [0, 2, 3, 4, 3, 2], 2 / 3, 0.3, -0.35)
        for p, low, v in ((0, True, 0.34), (0.67, False, 0.16), (1.33, False, 0.18), (2, True, 0.26), (2.67, False, 0.16), (3.33, False, 0.2)):
            s.add(st + p, hand_drum(v, low), 0.1 if low else 0.3)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.14), -0.1)
        s.add(st, strings(hz(ch[3]), 4.0 * s.beat, 0.05), 0.35)
    mel = [(0, 'F#5', 1), (1, 'E5', .67), (1.67, 'D5', .33), (2, 'A4', 2), (4, 'B4', 1), (5, 'D5', 1), (6, 'G5', 2),
           (8, 'F#5', 1.5), (9.5, 'E5', .5), (10, 'D5', 1), (11, 'B4', 1), (12, 'C#5', 2), (14, 'E5', 2),
           (16, 'F#5', 1), (17, 'A5', 1), (18, 'G5', 1), (19, 'F#5', 1), (20, 'E5', 1), (21, 'D5', 1), (22, 'B4', 2),
           (24, 'G4', 1), (25, 'B4', 1), (26, 'E5', 2), (28, 'C#5', 2), (30, 'E5', 2)]
    for p, nn, l in mel:
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.13), 0.2)
    L = 8 * 4 * s.beat
    s.add(0, wind(L + 3.0, 0.05), -0.3)
    s.add(0, leaves(L + 3.0, 0.04, 3.0), 0.4)
    for p in (5.5, 14, 23.5, 29):
        s.add(p, bird(0.035), rng.uniform(-0.8, 0.8))
    return s.render(0.28, 2.2)


@song('sketch_ch2_meadow_b')
def sketch_ch2_meadow_b():
    """B 花の丘：エルフの魔法の響き（ソのリディア。ド#が浮かぶ）。水晶の鐘がきらめき、はじく低い弦が跳ね、独奏の弦が歌う。竪琴の8分・葉ずれと小鳥（100）"""
    s = Song(100, 8)
    prog = [('G2', 'D3', 'G3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C#4', 'E4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C#4', 'E4'),
            ('E2', 'B2', 'E3', 'G3', 'B3'), ('F#2', 'C#3', 'F#3', 'A3', 'C#4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C#4', 'E4')]
    for b, ch in enumerate(prog):
        st = b * 4
        arp(s, st, ch, [2, 3, 4, 3, 2, 3, 4, 3], 0.5, 0.26, -0.3)
        for p, m in ((0, 1), (1, 2), (1.5, 1.5), (2.5, 2), (3, 1)):   # 跳ねる低い弦
            s.add(st + p, pizz(hz(ch[0]) * m, 0.36), -0.15)
        for p, low, v in ((0, True, 0.3), (1.5, False, 0.15), (2.5, True, 0.2), (3, False, 0.17)):
            s.add(st + p, hand_drum(v, low), 0.1 if low else 0.3)
        s.add(st, strings(hz(ch[2]), 4.0 * s.beat, 0.06, att=0.8), 0.3)
        s.add(st, strings(hz(ch[4]), 4.0 * s.beat, 0.04, att=0.8), -0.3)
    mel = [(0, 'D5', 1.5), (1.5, 'C#5', .5), (2, 'B4', 1), (3, 'A4', 1), (4, 'C#5', 2), (6, 'E5', 2),
           (8, 'D5', 1), (9, 'B4', 1), (10, 'G4', 1), (11, 'A4', 1), (12, 'E5', 4),
           (16, 'B4', 1.5), (17.5, 'A4', .5), (18, 'G4', 2), (20, 'C#5', 1), (21, 'A4', 1), (22, 'F#4', 2),
           (24, 'G4', 1), (25, 'B4', 1), (26, 'D5', 2), (28, 'C#5', 2), (30, 'E5', 2)]
    for p, nn, l in mel:
        s.add(p, solo(hz(nn), l * s.beat * 0.95, 0.17), 0.15)
    for p, nn in ((0, 'D6'), (4, 'C#6'), (8.5, 'B5'), (12, 'E6'), (16, 'G5'), (20, 'C#6'), (24.5, 'B5'), (28, 'E6')):
        s.add(p, bell(hz(nn), 3.0, 0.06), rng.uniform(-0.6, 0.6))
    L = 8 * 4 * s.beat
    s.add(0, leaves(L + 3.0, 0.05, 3.0), -0.4); s.add(0, leaves(L + 3.0, 0.045, 3.0), 0.4)
    for p in (7, 19.5, 27):
        s.add(p, bird(0.03), rng.uniform(-0.8, 0.8))
    return s.render(0.32, 2.6)


@song('sketch_ch2_meadow_c')
def sketch_ch2_meadow_c():
    """C 河原の流れ：竪琴が水のように細かく流れ（16分）、笛と独奏の弦がかけ合う。力強い手太鼓・川のせせらぎ（ミのドリア・112）"""
    s = Song(112, 8)
    prog = [('E2', 'B2', 'E3', 'G3', 'B3'), ('D3', 'A3', 'D4', 'F#4', 'A4'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('D3', 'A3', 'D4', 'F#4', 'A4'),
            ('E2', 'B2', 'E3', 'G3', 'B3'), ('A2', 'E3', 'A3', 'C#4', 'E4'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('B2', 'F#3', 'B3', 'D#4', 'F#4')]
    for b, ch in enumerate(prog):
        st = b * 4
        arp(s, st, ch, [1, 2, 3, 4, 3, 2, 3, 4, 2, 3, 4, 3, 4, 3, 2, 3], 0.25, 0.22, -0.3)
        for p, low, v in ((0, True, 0.36), (0.5, False, 0.13), (1, False, 0.18), (1.5, True, 0.22), (2, True, 0.3), (2.5, False, 0.13), (3, False, 0.2), (3.5, False, 0.15)):
            s.add(st + p, hand_drum(v, low), 0.1 if low else 0.3)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.16), -0.1)
    mel = [(0, 'B4', 1), (1, 'D5', 1), (2, 'E5', 2), (4, 'F#5', 1), (5, 'E5', .5), (5.5, 'D5', .5), (6, 'A4', 2),
           (8, 'G4', 1), (9, 'A4', 1), (10, 'B4', 1), (11, 'E5', 1), (12, 'D5', 2), (14, 'A4', 2)]
    ans = [(16, 'E4', 1), (17, 'G4', 1), (18, 'B4', 2), (20, 'C#5', 1), (21, 'B4', .5), (21.5, 'A4', .5), (22, 'E4', 2),
           (24, 'G4', 1), (25, 'E4', 1), (26, 'C4', 2), (28, 'D#4', 2), (30, 'F#4', 2)]
    for p, nn, l in mel:
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.13), 0.25)
    for p, nn, l in ans:   # 独奏の弦が答える
        s.add(p, solo(hz(nn), l * s.beat * 0.95, 0.18), -0.2)
    L = 8 * 4 * s.beat
    s.add(0, brook(L + 3.0, 0.07, 3.0), -0.45); s.add(0, brook(L + 3.0, 0.06, 3.0), 0.45)
    for p in (9, 25):
        s.add(p, bird(0.03), rng.uniform(-0.8, 0.8))
    return s.render(0.3, 2.4)



# ── 2章ステージ1〜4（草原と川）：試作C「河原の流れ」を仕上げる ──
RIVER_A = [('E2', 'B2', 'E3', 'G3', 'B3'), ('D3', 'A3', 'D4', 'F#4', 'A4'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('D3', 'A3', 'D4', 'F#4', 'A4'),
           ('E2', 'B2', 'E3', 'G3', 'B3'), ('A2', 'E3', 'A3', 'C#4', 'E4'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('B2', 'F#3', 'B3', 'D#4', 'F#4')]
RIVER_C = [('C3', 'G3', 'C4', 'E4', 'G4'), ('D3', 'A3', 'D4', 'F#4', 'A4'), ('B2', 'F#3', 'B3', 'D4', 'F#4'), ('E2', 'B2', 'E3', 'G3', 'B3'),
           ('A2', 'E3', 'A3', 'C4', 'E4'), ('D3', 'A3', 'D4', 'F#4', 'A4'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('B2', 'F#3', 'B3', 'D#4', 'F#4')]
RIVER_MEL = [(0, 'B4', 1), (1, 'D5', 1), (2, 'E5', 2), (4, 'F#5', 1), (5, 'E5', .5), (5.5, 'D5', .5), (6, 'A4', 2),
             (8, 'G4', 1), (9, 'A4', 1), (10, 'B4', 1), (11, 'E5', 1), (12, 'D5', 2), (14, 'A4', 2)]
RIVER_ANS = [(16, 'E4', 1), (17, 'G4', 1), (18, 'B4', 2), (20, 'C#5', 1), (21, 'B4', .5), (21.5, 'A4', .5), (22, 'E4', 2),
             (24, 'G4', 1), (25, 'E4', 1), (26, 'C4', 2), (28, 'D#4', 2), (30, 'F#4', 2)]
RIVER_ARP = [1, 2, 3, 4, 3, 2, 3, 4, 2, 3, 4, 3, 4, 3, 2, 3]


@song('bgm_battle_ch2_meadow')
def bgm_battle_ch2_meadow():
    """2章ステージ1〜4（森の外の草原・花の丘・河原・浅瀬の渡し）「河原の流れ」（試作C から。2026-11-09 2章の楽器で作り直し）：ミのドリア・112・32小節（約1分9秒）で切れ目なくくり返す。
    1〜8 ダルシマーが水のように細かく流れ（16分）・笛の旋律にエルフの声が答える・指の太鼓と鳴子・川のせせらぎ → 9〜16 声が旋律、笛が答える（リュートが重なる）・声の和音 →
    17〜24 和音が変わり（ド→レ→シ短→ミ短…）、太鼓が軽くなって声が低く歌う・小鳥 → 25〜32 旋律が戻り、笛と声が一緒に歌って頭へ"""
    s = Song(112, 32)
    prog = RIVER_A + RIVER_A + RIVER_C + RIVER_A
    for b, ch in enumerate(prog):
        st = b * 4; sec = b // 8
        for i, k in enumerate(RIVER_ARP):
            s.add(st + i * 0.25, dulcimer(hz(ch[k]) * (2 if k <= 2 else 1), (0.05 if sec == 2 else 0.06) * rng.uniform(0.85, 1.0)), -0.3 + 0.15 * (i % 4 - 1.5) / 1.5)
        hits = ((0, True, 0.36), (1, False, 0.18), (1.5, True, 0.22), (2, True, 0.3), (3, False, 0.2))
        if sec == 2: hits = ((0, True, 0.3), (2, True, 0.22), (3, False, 0.14))   # 太鼓が軽くなる
        elf_hits(s, st, hits, 0 if sec == 2 else 0.06)
        if b % 4 == 3 and sec != 2: s.add(st + 3.5, wood(0.13), -0.4)
        if b == 31:   # 頭へ戻る前の、たたみかける連打
            for p in (3.25, 3.75): s.add(st + p, finger_drum(0.16), 0.15)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.15), -0.1)
        if sec in (1, 3):
            s.add(st, choir(hz(ch[2]), 4.0 * s.beat, 0.045, 'a'), 0.35)
            s.add(st, choir(hz(ch[3]), 4.0 * s.beat, 0.035, 'a'), -0.35)
    for p, nn, l in RIVER_MEL:   # 1〜8：笛 → 声が答える
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.13), 0.25)
    for p, nn, l in RIVER_ANS:
        s.add(p, choir(hz(nn), l * s.beat * 0.95, 0.075, 'o', 4, 0.12), -0.2)
    for p, nn, l in RIVER_MEL:   # 9〜16：声が旋律（1オクターブ下）、笛が答える（リュートが重なる）
        s.add(32 + p, choir(hz(nn) / 2, l * s.beat * 0.95, 0.08, 'a', 4, 0.12), -0.2)
    for p, nn, l in RIVER_ANS:
        s.add(32 + p, flute(hz(nn) * 2, l * s.beat * 0.92, 0.11), 0.25)
        s.add(32 + p, lute(hz(nn) * 2, 0.1), -0.35)
    melC = [(0, 'G4', 2), (2, 'E4', 1), (3, 'G4', 1), (4, 'A4', 2), (6, 'F#4', 2), (8, 'D4', 1), (9, 'F#4', 1), (10, 'B4', 2), (12, 'G4', 2), (14, 'E4', 2),
            (16, 'E4', 1), (17, 'A4', 1), (18, 'C5', 2), (20, 'A4', 1), (21, 'F#4', 1), (22, 'D4', 2), (24, 'E4', 1), (25, 'G4', 1), (26, 'C5', 2), (28, 'B4', 4)]
    for p, nn, l in melC:   # 17〜24：声が低く歌い、笛が遠くで短く答える
        s.add(64 + p, choir(hz(nn), l * s.beat * 0.95, 0.08, 'o', 4, 0.15), 0.0)
    for p, nn, l in ((6, 'A5', 1.5), (14, 'G5', 1.5), (22, 'F#5', 1.5), (30, 'D#5', 1.5)):
        s.add(64 + p, flute(hz(nn), l * s.beat * 0.92, 0.09), 0.4)
    for p, nn, l in RIVER_MEL:   # 25〜32：笛と声が一緒に
        s.add(96 + p, flute(hz(nn), l * s.beat * 0.92, 0.14), 0.25)
        s.add(96 + p, lute(hz(nn), 0.08), -0.35)
    for p, nn, l in RIVER_ANS:
        s.add(96 + p, choir(hz(nn), l * s.beat * 0.95, 0.08, 'o', 4, 0.12), -0.2)
        s.add(96 + p, flute(hz(nn) * 2, l * s.beat * 0.92, 0.08), 0.3)
    L = 32 * 4 * s.beat
    s.add(0, brook(L + 3.0, 0.07, 3.0), -0.45); s.add(0, brook(L + 3.0, 0.06, 3.0), 0.45)
    for p in (9, 25, 67, 75.5, 83, 91, 105, 121):
        s.add(p, bird(0.03), rng.uniform(-0.8, 0.8))
    return s.render(0.3, 2.4)



# ── 2章ステージ5〜7（苔の森の入口・森の小道・樹上の見張り台）「エルフの森」の試作：章の基本の曲（bgm_battle_ch2）──
# 1章の森（野生の獣の森）と違い、エルフが手を入れた気品のある森。苔・木漏れ日・高い木の上の見張り
@song('sketch_ch2_elf_a')
def sketch_ch2_elf_a():
    """A 森の舞：3拍子の優雅な踊り。竪琴が1拍ずつ和音を鳴らし、はじく低い弦が1拍目、笛が舞うように歌う。弦の和音・葉ずれ（シの短調・138）"""
    s = Song(138, 16, beats=3)
    prog = [('B2', 'F#3', 'B3', 'D4', 'F#4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('D3', 'A3', 'D4', 'F#4', 'A4'), ('A2', 'E3', 'A3', 'C#4', 'E4'),
            ('B2', 'F#3', 'B3', 'D4', 'F#4'), ('E2', 'B2', 'E3', 'G3', 'B3'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('F#2', 'C#3', 'F#3', 'A#3', 'C#4')]
    for b in range(16):
        ch = prog[b // 2]; st = b * 3
        s.add(st, pizz(hz(ch[0]), 0.42), -0.15)
        for k, p in enumerate((1, 2)):
            for j in (2, 3, 4):
                s.add(st + p, harp(hz(ch[j]), s.beat * 1.5, 0.16 * rng.uniform(0.85, 1.0)), -0.35 + 0.1 * j)
        s.add(st, hand_drum(0.26, True), 0.1); s.add(st + 2, hand_drum(0.13, False), 0.3)
        if b % 2 == 0:
            s.add(st, strings(hz(ch[3]), 6.0 * s.beat, 0.05, att=0.8), 0.35)
            s.add(st, cello(hz(ch[0]), 6.0 * s.beat, 0.13), -0.1)
    mel = [(0, 'F#5', 2), (2, 'E5', 1), (3, 'D5', 2), (5, 'B4', 1), (6, 'A4', 2), (8, 'D5', 1), (9, 'C#5', 3),
           (12, 'D5', 2), (14, 'E5', 1), (15, 'F#5', 2), (17, 'G5', 1), (18, 'F#5', 2), (20, 'E5', 1), (21, 'C#5', 3),
           (24, 'B4', 2), (26, 'C#5', 1), (27, 'D5', 2), (29, 'F#5', 1), (30, 'E5', 2), (32, 'D5', 1), (33, 'B4', 3),
           (36, 'D5', 2), (38, 'B4', 1), (39, 'G4', 2), (41, 'B4', 1), (42, 'A#4', 3), (45, 'C#5', 3)]
    for p, nn, l in mel:
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.13), 0.2)
    L = 16 * 3 * s.beat
    s.add(0, leaves(L + 3.0, 0.05, 3.0), -0.4); s.add(0, leaves(L + 3.0, 0.045, 3.0), 0.4)
    for p in (10, 34):
        s.add(p, bird(0.03), rng.uniform(-0.8, 0.8))
    return s.render(0.32, 2.6)


@song('sketch_ch2_elf_b')
def sketch_ch2_elf_b():
    """B 苔の静けさ：レのリディア（ソ#が浮かぶ魔法の響き）。細かく刻む弦がきらめき、水晶の鐘・独奏の弦が気高く歌う。軽い手太鼓・苔から落ちるしずく（100）"""
    s = Song(100, 8)
    prog = [('D3', 'A3', 'D4', 'F#4', 'A4'), ('E3', 'B3', 'E4', 'G#4', 'B4'), ('D3', 'A3', 'D4', 'F#4', 'A4'), ('E3', 'B3', 'E4', 'G#4', 'B4'),
            ('B2', 'F#3', 'B3', 'D4', 'F#4'), ('C#3', 'G#3', 'C#4', 'E4', 'G#4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C#4', 'E4')]
    for b, ch in enumerate(prog):
        st = b * 4
        s.add(st, tremolo(hz(ch[3]), 4.0 * s.beat, 0.05), 0.4); s.add(st, tremolo(hz(ch[4]), 4.0 * s.beat, 0.04), -0.4)
        arp(s, st, ch, [0, 2, 4, 3, 2, 4, 3, 1], 0.5, 0.22, -0.3)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.15), -0.1)
        for p, low, v in ((0, True, 0.3), (1.5, False, 0.13), (2, True, 0.2), (2.75, False, 0.12), (3.5, False, 0.15)):
            s.add(st + p, hand_drum(v, low), 0.1 if low else 0.3)
    mel = [(0, 'A4', 2), (2, 'D5', 1), (3, 'E5', 1), (4, 'G#5', 2), (6, 'F#5', 2), (8, 'E5', 1), (9, 'D5', 1), (10, 'B4', 1), (11, 'D5', 1), (12, 'E5', 4),
           (16, 'F#5', 2), (18, 'D5', 1), (19, 'B4', 1), (20, 'C#5', 2), (22, 'G#4', 2), (24, 'B4', 1), (25, 'D5', 1), (26, 'G5', 2), (28, 'E5', 2), (30, 'C#5', 2)]
    for p, nn, l in mel:
        s.add(p, solo(hz(nn), l * s.beat * 0.95, 0.18), 0.15)
    for p, nn in ((0, 'A5'), (6, 'G#5'), (12, 'E6'), (18, 'F#5'), (24, 'D6'), (30, 'C#6')):
        s.add(p, bell(hz(nn), 3.0, 0.055), rng.uniform(-0.6, 0.6))
    L = 8 * 4 * s.beat
    s.add(0, leaves(L + 3.0, 0.04, 3.0), -0.4)
    for p in (3.3, 9.7, 15.2, 21.6, 27.1):
        s.add(p, drip(0.04), rng.uniform(-0.7, 0.7))
    s.add(17, bird(0.028), 0.7)
    return s.render(0.34, 2.8)


@song('sketch_ch2_elf_c')
def sketch_ch2_elf_c():
    """C 森の番人：樹上の見張りの凛とした行進。はじく弦の刻み・しっかりした手太鼓、笛と独奏の弦が3度で重なり、遠くのエルフの角笛がふくらむ。竪琴・小鳥（ソのドリア・116）"""
    s = Song(116, 8)
    prog = [('G2', 'D3', 'G3', 'Bb3', 'D4'), ('F2', 'C3', 'F3', 'A3', 'C4'), ('Eb3', 'Bb3', 'Eb4', 'G4', 'Bb4'), ('F2', 'C3', 'F3', 'A3', 'C4'),
            ('G2', 'D3', 'G3', 'Bb3', 'D4'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('Eb3', 'Bb3', 'Eb4', 'G4', 'Bb4'), ('D3', 'A3', 'D4', 'F#4', 'A4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for p, m in ((0, 1), (0.5, 1), (1, 2), (1.5, 1), (2, 1), (2.5, 1), (3, 1.5), (3.5, 2)):
            s.add(st + p, pizz(hz(ch[0]) * m, 0.3 if p % 1 else 0.38), -0.15)
        for p, low, v in ((0, True, 0.36), (1, False, 0.18), (2, True, 0.3), (2.5, True, 0.18), (3, False, 0.2), (3.75, False, 0.12)):
            s.add(st + p, hand_drum(v, low), 0.1 if low else 0.3)
        arp(s, st, ch, [2, 3, 4, 3], 1.0, 0.2, -0.35)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.15), -0.1)
    mel = [(0, 'D5', 1), (1, 'G5', 1), (2, 'F5', 1.5), (3.5, 'D5', .5), (4, 'C5', 2), (6, 'A4', 2),
           (8, 'Bb4', 1), (9, 'C5', 1), (10, 'D5', 1), (11, 'G5', 1), (12, 'F5', 4),
           (16, 'D5', 1), (17, 'G5', 1), (18, 'A5', 1.5), (19.5, 'G5', .5), (20, 'E5', 2), (22, 'C5', 2),
           (24, 'Eb5', 1), (25, 'D5', 1), (26, 'Bb4', 2), (28, 'A4', 2), (30, 'F#4', 2)]
    third = {'D5': 'Bb4', 'G5': 'D5', 'F5': 'C5', 'C5': 'A4', 'A4': 'F4', 'Bb4': 'G4', 'A5': 'F5', 'E5': 'C5', 'Eb5': 'Bb4', 'F#4': 'D4'}
    for p, nn, l in mel:
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.12), 0.25)
        s.add(p, solo(hz(third[nn]), l * s.beat * 0.95, 0.14), -0.2)
    for p, nn in ((0, 'G3'), (16, 'G3'), (24, 'Eb3')):
        s.add(p, low_horn(hz(nn), 6 * s.beat, 0.12), -0.4)
    L = 8 * 4 * s.beat
    s.add(0, leaves(L + 3.0, 0.045, 3.0), 0.4)
    for p in (7, 23.5):
        s.add(p, bird(0.03), rng.uniform(-0.8, 0.8))
    return s.render(0.3, 2.4)



# ── 2章ステージ5〜7（苔の森の入口・森の小道・樹上の見張り台）：試作A「森の舞」を仕上げる（章の基本の曲）──
ELF_A = [('B2', 'F#3', 'B3', 'D4', 'F#4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('D3', 'A3', 'D4', 'F#4', 'A4'), ('A2', 'E3', 'A3', 'C#4', 'E4'),
         ('B2', 'F#3', 'B3', 'D4', 'F#4'), ('E2', 'B2', 'E3', 'G3', 'B3'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('F#2', 'C#3', 'F#3', 'A#3', 'C#4')]
ELF_C = [('G2', 'D3', 'G3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C#4', 'E4'), ('F#2', 'C#3', 'F#3', 'A3', 'C#4'), ('B2', 'F#3', 'B3', 'D4', 'F#4'),
         ('E2', 'B2', 'E3', 'G3', 'B3'), ('A2', 'E3', 'A3', 'C#4', 'E4'), ('D3', 'A3', 'D4', 'F#4', 'A4'), ('F#2', 'C#3', 'F#3', 'A#3', 'C#4')]
ELF_MEL = [(0, 'F#5', 2), (2, 'E5', 1), (3, 'D5', 2), (5, 'B4', 1), (6, 'A4', 2), (8, 'D5', 1), (9, 'C#5', 3),
           (12, 'D5', 2), (14, 'E5', 1), (15, 'F#5', 2), (17, 'G5', 1), (18, 'F#5', 2), (20, 'E5', 1), (21, 'C#5', 3),
           (24, 'B4', 2), (26, 'C#5', 1), (27, 'D5', 2), (29, 'F#5', 1), (30, 'E5', 2), (32, 'D5', 1), (33, 'B4', 3),
           (36, 'D5', 2), (38, 'B4', 1), (39, 'G4', 2), (41, 'B4', 1), (42, 'A#4', 3), (45, 'C#5', 3)]


@song('bgm_battle_ch2')
def bgm_battle_ch2():
    """2章の基本の曲（ステージ5〜7：苔の森の入口・森の小道・樹上の見張り台。舞台の曲が無い2章のステージもこれ）「森の舞」（試作A から。2026-11-09 2章の楽器で作り直し）：
    シの短調・3拍子・138・64小節（約1分23秒）で切れ目なくくり返す。
    1〜16 ダルシマーがきらめき、リュートが2・3拍目・指の太鼓と鳴子・エルフの声の和音・笛が舞う → 17〜32 声が旋律を低く歌い、笛が高く飾る →
    33〜48 和音が変わり（ソ→ラ→ファ#短→シ短…）、太鼓が控えめになって声の新しい旋律と水晶の鐘 → 49〜64 笛とリュートが旋律を一緒に、声の和音が厚くなって頭へ"""
    s = Song(138, 64, beats=3)
    for b in range(64):
        sec = b // 16
        ch = (ELF_C if sec == 2 else ELF_A)[(b % 16) // 2]; st = b * 3
        s.add(st, pizz(hz(ch[0]), 0.38), -0.15)
        if sec == 2 and b % 2 == 1: s.add(st + 2, pizz(hz(ch[1]), 0.26), -0.15)   # 歩くような低い弦
        for p, j in ((0, 4), (0.5, 3), (1, 2), (1.5, 3), (2, 4), (2.5, 3)):
            s.add(st + p, dulcimer(hz(ch[j]) * 2, (0.07 if sec == 2 else 0.085) * rng.uniform(0.85, 1.0)), 0.3)
        if sec != 2:
            for p in (1, 2):
                for k, j in enumerate((2, 3, 4)):
                    s.add(st + p + k * 0.02, lute(hz(ch[j]), 0.12), -0.3)
        if sec == 2:
            s.add(st, finger_drum(0.3), 0.0)
        else:
            s.add(st, finger_drum(0.36), 0.0); s.add(st + 2, finger_drum(0.18), 0.15)
            for p in (0.5, 1.5, 2.5): s.add(st + p, shaker(0.055), 0.4)
            if sec == 3: s.add(st + 1, finger_drum(0.14), 0.15)
            if b % 4 == 3: s.add(st + 2.5, wood(0.12), -0.4)
        if b == 63:
            s.add(st + 1.5, finger_drum(0.16), 0.15); s.add(st + 2.5, finger_drum(0.2), 0.15)
        if b % 2 == 0:
            s.add(st, choir(hz(ch[3]), 6.0 * s.beat, 0.05 if sec == 3 else 0.04, 'a'), 0.35)
            s.add(st, choir(hz(ch[2]), 6.0 * s.beat, 0.04 if sec == 3 else 0.03, 'a'), -0.35)
            s.add(st, cello(hz(ch[0]), 6.0 * s.beat, 0.12), -0.1)
    for p, nn, l in ELF_MEL:   # 1〜16：笛
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.13), 0.2)
    for p, nn, l in ELF_MEL:   # 17〜32：声（1オクターブ下）
        s.add(48 + p, choir(hz(nn) / 2, l * s.beat * 0.95, 0.085, 'o', 4, 0.15), -0.15)
    for p, nn, l in ((3, 'B5', 3), (15, 'A5', 3), (27, 'F#5', 3), (39, 'E5', 3), (45, 'F#5', 3)):   # 笛が高く飾る
        s.add(48 + p, flute(hz(nn), l * s.beat * 0.92, 0.08), 0.35)
    melC = [(0, 'D5', 3), (3, 'B4', 2), (5, 'D5', 1), (6, 'E5', 3), (9, 'C#5', 3), (12, 'A4', 2), (14, 'C#5', 1), (15, 'F#5', 3), (18, 'F#5', 2), (20, 'D5', 1), (21, 'B4', 3),
            (24, 'G4', 2), (26, 'B4', 1), (27, 'E5', 3), (30, 'C#5', 2), (32, 'E5', 1), (33, 'A5', 3), (36, 'F#5', 3), (39, 'D5', 3), (42, 'C#5', 3), (45, 'A#4', 3)]
    for p, nn, l in melC:   # 33〜48：声の新しい旋律
        s.add(96 + p, choir(hz(nn), l * s.beat * 0.95, 0.07, 'a', 4, 0.2), 0.1)
    for p, nn in ((0, 'D6'), (9, 'C#6'), (18, 'F#5'), (27, 'B5'), (36, 'A5'), (45, 'C#6')):
        s.add(96 + p, bell(hz(nn), 3.0, 0.05), rng.uniform(-0.6, 0.6))
    for p, nn, l in ELF_MEL:   # 49〜64：笛とリュート
        s.add(144 + p, flute(hz(nn), l * s.beat * 0.92, 0.14), 0.2)
        s.add(144 + p, lute(hz(nn), 0.09), -0.3)
    L = 64 * 3 * s.beat
    s.add(0, leaves(L + 3.0, 0.05, 3.0), -0.4); s.add(0, leaves(L + 3.0, 0.045, 3.0), 0.4)
    for p in (10, 34, 58, 82, 100, 125, 160, 184):
        s.add(p, bird(0.03), rng.uniform(-0.8, 0.8))
    return s.render(0.32, 2.6)



# ── 2章ステージ8（樹上の里）の試作：エルフが暮らす高い木の上。守り人（ボス）が出るステージ ──
@song('sketch_ch2_village_a')
def sketch_ch2_village_a():
    """A 梢の暮らし：高い枝の上の明るい里。竪琴と笛の素朴な旋律、木を叩くような軽い縁打ち・跳ねる低い弦、風に鳴る水晶の鐘（風鈴のように）・梢の風（レの長調・104）"""
    s = Song(104, 8)
    prog = [('D3', 'A3', 'D4', 'F#4', 'A4'), ('A2', 'E3', 'A3', 'C#4', 'E4'), ('B2', 'F#3', 'B3', 'D4', 'F#4'), ('G2', 'D3', 'G3', 'B3', 'D4'),
            ('D3', 'A3', 'D4', 'F#4', 'A4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('E2', 'B2', 'E3', 'G3', 'B3'), ('A2', 'E3', 'A3', 'C#4', 'E4')]
    for b, ch in enumerate(prog):
        st = b * 4
        arp(s, st, ch, [0, 3, 2, 4, 3, 2, 4, 3], 0.5, 0.25, -0.3)
        for p, m in ((0, 1), (1.5, 2), (2, 1.5), (3, 2)):
            s.add(st + p, pizz(hz(ch[0]) * m, 0.34), -0.15)
        for p, low, v in ((0, True, 0.28), (0.5, False, 0.12), (1, False, 0.17), (2, True, 0.22), (2.5, False, 0.12), (3, False, 0.17), (3.5, False, 0.13)):
            s.add(st + p, hand_drum(v, low), 0.1 if low else 0.3)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.12), -0.1)
    mel = [(0, 'A4', 1), (1, 'D5', 1), (2, 'F#5', 1), (3, 'E5', 1), (4, 'C#5', 2), (6, 'A4', 2),
           (8, 'B4', 1), (9, 'D5', 1), (10, 'F#5', 1.5), (11.5, 'E5', .5), (12, 'D5', 2), (14, 'B4', 2),
           (16, 'A4', 1), (17, 'D5', 1), (18, 'F#5', 1), (19, 'A5', 1), (20, 'G5', 2), (22, 'D5', 2),
           (24, 'E5', 1), (25, 'G5', 1), (26, 'F#5', 1), (27, 'D5', 1), (28, 'C#5', 2), (30, 'E5', 2)]
    for p, nn, l in mel:
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.13), 0.2)
    for p in (1.3, 2.1, 9.6, 17.2, 17.9, 25.4, 30.8):   # 風鈴
        s.add(p, bell(hz(rng.choice(['D6', 'F#6', 'A6', 'E6'])), 3.0, 0.035), rng.uniform(-0.7, 0.7))
    L = 8 * 4 * s.beat
    s.add(0, wind(L + 3.0, 0.05), -0.3)
    s.add(0, leaves(L + 3.0, 0.04, 3.0), 0.4)
    s.add(13, bird(0.03), 0.6)
    return s.render(0.3, 2.4)


@song('sketch_ch2_village_b')
def sketch_ch2_village_b():
    """B 里の守り：よそ者に気づいた里の緊張。細かく刻む弦・速い手太鼓・見張りの角笛の呼びかけ、独奏の弦と笛が引き締まった旋律（シの短調・120）"""
    s = Song(120, 8)
    prog = [('B2', 'F#3', 'B3', 'D4', 'F#4'), ('B2', 'F#3', 'B3', 'D4', 'F#4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C#4', 'E4'),
            ('B2', 'F#3', 'B3', 'D4', 'F#4'), ('E2', 'B2', 'E3', 'G3', 'B3'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('F#2', 'C#3', 'F#3', 'A#3', 'C#4')]
    for b, ch in enumerate(prog):
        st = b * 4
        s.add(st, tremolo(hz(ch[2]), 4.0 * s.beat, 0.07), 0.35); s.add(st, tremolo(hz(ch[3]), 4.0 * s.beat, 0.06), -0.35)
        for p, low, v in ((0, True, 0.36), (0.75, True, 0.2), (1, False, 0.18), (2, True, 0.3), (2.5, True, 0.2), (3, False, 0.2), (3.5, False, 0.14), (3.75, False, 0.12)):
            s.add(st + p, hand_drum(v, low), 0.1 if low else 0.3)
        for p in (0, 1, 2, 3):
            s.add(st + p, pizz(hz(ch[0]), 0.34), -0.15)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.16), -0.1)
    mel = [(0, 'F#4', 1), (1, 'B4', 1), (2, 'C#5', 1), (3, 'D5', 1), (4, 'C#5', 1.5), (5.5, 'B4', .5), (6, 'F#4', 2),
           (8, 'G4', 1), (9, 'B4', 1), (10, 'E5', 2), (12, 'D5', 1), (13, 'C#5', 1), (14, 'A4', 2),
           (16, 'B4', 1), (17, 'D5', 1), (18, 'F#5', 2), (20, 'E5', 1), (21, 'D5', 1), (22, 'G4', 2),
           (24, 'B4', 1), (25, 'D5', 1), (26, 'C#5', 1), (27, 'B4', 1), (28, 'A#4', 4)]
    for p, nn, l in mel:
        s.add(p, solo(hz(nn), l * s.beat * 0.95, 0.19), 0.1)
        if p >= 16: s.add(p, flute(hz(nn) * 2, l * s.beat * 0.92, 0.08), 0.3)
    for p, nn in ((0, 'F#3'), (4, 'B3'), (16, 'F#3'), (20, 'D4')):   # 見張りの角笛
        s.add(p, low_horn(hz(nn), 2.5 * s.beat, 0.14), -0.4)
    L = 8 * 4 * s.beat
    s.add(0, leaves(L + 3.0, 0.04, 3.0), 0.4)
    return s.render(0.3, 2.4)


@song('sketch_ch2_village_c')
def sketch_ch2_village_c():
    """C 里の舞：章の曲「森の舞」の旋律を、里のにぎやかな踊りに。3拍子を速く（150）、レの長調に明るくして、手太鼓が踊り、竪琴と笛が重なる。水晶の鐘・風"""
    s = Song(150, 16, beats=3)
    prog = [('D3', 'A3', 'D4', 'F#4', 'A4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C#4', 'E4'), ('D3', 'A3', 'D4', 'F#4', 'A4'),
            ('B2', 'F#3', 'B3', 'D4', 'F#4'), ('E2', 'B2', 'E3', 'G3', 'B3'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C#4', 'E4')]
    for b in range(16):
        ch = prog[b // 2]; st = b * 3
        s.add(st, pizz(hz(ch[0]), 0.42), -0.15); s.add(st + 2, pizz(hz(ch[1]), 0.26), -0.15)
        for p in (1, 2):
            for j in (2, 3, 4):
                s.add(st + p, harp(hz(ch[j]), s.beat * 1.5, 0.15 * rng.uniform(0.85, 1.0)), -0.35 + 0.1 * j)
        for p, low, v in ((0, True, 0.3), (1, False, 0.15), (1.5, False, 0.1), (2, False, 0.17), (2.5, False, 0.11)):
            s.add(st + p, hand_drum(v, low), 0.1 if low else 0.3)
        if b % 2 == 0:
            s.add(st, strings(hz(ch[3]), 6.0 * s.beat, 0.05, att=0.6), 0.35)
            s.add(st, cello(hz(ch[0]), 6.0 * s.beat, 0.12), -0.1)
    mel = [(0, 'F#5', 2), (2, 'E5', 1), (3, 'D5', 2), (5, 'B4', 1), (6, 'A4', 2), (8, 'D5', 1), (9, 'E5', 3),
           (12, 'D5', 2), (14, 'E5', 1), (15, 'F#5', 2), (17, 'A5', 1), (18, 'F#5', 2), (20, 'E5', 1), (21, 'D5', 3),
           (24, 'B4', 2), (26, 'C#5', 1), (27, 'D5', 2), (29, 'F#5', 1), (30, 'E5', 2), (32, 'D5', 1), (33, 'B4', 3),
           (36, 'D5', 2), (38, 'B4', 1), (39, 'G4', 2), (41, 'B4', 1), (42, 'C#5', 3), (45, 'E5', 3)]
    for p, nn, l in mel:
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.13), 0.2)
        s.add(p, harp(hz(nn), l * s.beat, 0.07), -0.3)
    for p, nn in ((0, 'A5'), (12, 'D6'), (24, 'F#5'), (36, 'A5')):
        s.add(p, bell(hz(nn), 3.0, 0.045), rng.uniform(-0.6, 0.6))
    L = 16 * 3 * s.beat
    s.add(0, wind(L + 3.0, 0.04), -0.3)
    return s.render(0.3, 2.4)



# ── 2章ステージ8（樹上の里）：試作A「梢の暮らし」を仕上げる ──
TREE_A = [('D3', 'A3', 'D4', 'F#4', 'A4'), ('A2', 'E3', 'A3', 'C#4', 'E4'), ('B2', 'F#3', 'B3', 'D4', 'F#4'), ('G2', 'D3', 'G3', 'B3', 'D4'),
          ('D3', 'A3', 'D4', 'F#4', 'A4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('E2', 'B2', 'E3', 'G3', 'B3'), ('A2', 'E3', 'A3', 'C#4', 'E4')]
TREE_C = [('G2', 'D3', 'G3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C#4', 'E4'), ('F#2', 'C#3', 'F#3', 'A3', 'C#4'), ('B2', 'F#3', 'B3', 'D4', 'F#4'),
          ('G2', 'D3', 'G3', 'B3', 'D4'), ('E2', 'B2', 'E3', 'G3', 'B3'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C#4', 'E4')]
TREE_MEL = [(0, 'A4', 1), (1, 'D5', 1), (2, 'F#5', 1), (3, 'E5', 1), (4, 'C#5', 2), (6, 'A4', 2),
            (8, 'B4', 1), (9, 'D5', 1), (10, 'F#5', 1.5), (11.5, 'E5', .5), (12, 'D5', 2), (14, 'B4', 2),
            (16, 'A4', 1), (17, 'D5', 1), (18, 'F#5', 1), (19, 'A5', 1), (20, 'G5', 2), (22, 'D5', 2),
            (24, 'E5', 1), (25, 'G5', 1), (26, 'F#5', 1), (27, 'D5', 1), (28, 'C#5', 2), (30, 'E5', 2)]


@song('bgm_battle_ch2_village')
def bgm_battle_ch2_village():
    """2章ステージ8（樹上の里）「梢の暮らし」（試作A から。2026-11-09 2章の楽器で作り直し）：レの長調・104・32小節（約1分14秒）で切れ目なくくり返す。
    1〜8 リュートの分散和音と笛の素朴な旋律・木の拍子木と指の太鼓・跳ねる低い弦・風鈴のような水晶の鐘・梢の風 →
    9〜16 エルフの声が旋律を低く歌い、笛が合いの手（ダルシマーが和音をきらめかせる）→ 17〜24 和音が変わり（ソ→ラ→ファ#短→シ短…）、太鼓が軽くなって笛が新しい旋律・小鳥 →
    25〜32 旋律が戻り、笛とダルシマーが重なり、声の和音が支えて頭へ"""
    s = Song(104, 32)
    prog = TREE_A + TREE_A + TREE_C + TREE_A
    for b, ch in enumerate(prog):
        st = b * 4; sec = b // 8
        for i, k in enumerate([0, 3, 2, 4, 3, 2, 4, 3] if sec != 1 else [2, 4, 3, 4, 2, 4, 3, 4]):
            s.add(st + i * 0.5, lute(hz(ch[k]), (0.2 if sec == 2 else 0.23) * rng.uniform(0.85, 1.0)), -0.3)
        if sec == 1:
            for p, j in ((0, 4), (1.5, 3), (2, 4), (3, 2)): s.add(st + p, dulcimer(hz(ch[j]) * 2, 0.07), 0.35)
        for p, m in ((0, 1), (1.5, 2), (2, 1.5), (3, 2)):
            s.add(st + p, pizz(hz(ch[0]) * m, 0.32), -0.15)
        if sec == 2:
            elf_hits(s, st, ((0, True, 0.24), (2, True, 0.18)), 0)
            s.add(st + 3, wood(0.1), 0.3)
        else:
            elf_hits(s, st, ((0, True, 0.28), (2, True, 0.22)), 0.05)
            for p in (1, 3): s.add(st + p, wood(0.15), 0.3)   # 木を叩く
            s.add(st + 3.5, wood(0.09), -0.3)
        if b == 31:
            for p in (3.25, 3.75): s.add(st + p, finger_drum(0.15), 0.15)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.11), -0.1)
        if sec == 3:
            s.add(st, choir(hz(ch[3]), 4.0 * s.beat, 0.04, 'a'), 0.35)
            s.add(st, choir(hz(ch[2]), 4.0 * s.beat, 0.03, 'a'), -0.35)
    for p, nn, l in TREE_MEL:   # 1〜8：笛
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.13), 0.2)
    for p, nn, l in TREE_MEL:   # 9〜16：声（1オクターブ下）
        s.add(32 + p, choir(hz(nn) / 2, l * s.beat * 0.95, 0.085, 'o', 4, 0.12), -0.15)
    for p, nn in ((5, 'E5'), (7, 'C#5'), (13, 'F#5'), (15, 'D5'), (21, 'B5'), (23, 'A5'), (29, 'E5'), (31, 'A5')):   # 笛の合いの手
        s.add(32 + p, flute(hz(nn), 0.9 * s.beat, 0.09), 0.35)
    melC = [(0, 'B4', 1), (1, 'D5', 1), (2, 'G5', 2), (4, 'E5', 1), (5, 'C#5', 1), (6, 'A4', 2), (8, 'C#5', 1), (9, 'E5', 1), (10, 'A5', 2), (12, 'F#5', 4),
            (16, 'D5', 1), (17, 'B4', 1), (18, 'G4', 2), (20, 'B4', 1), (21, 'E5', 1), (22, 'G5', 2), (24, 'F#5', 1), (25, 'E5', 1), (26, 'D5', 2), (28, 'C#5', 2), (30, 'E5', 2)]
    for p, nn, l in melC:   # 17〜24：笛の新しい旋律
        s.add(64 + p, flute(hz(nn), l * s.beat * 0.92, 0.12), 0.2)
    for p, nn, l in TREE_MEL:   # 25〜32：笛とダルシマー
        s.add(96 + p, flute(hz(nn), l * s.beat * 0.92, 0.14), 0.2)
        s.add(96 + p, dulcimer(hz(nn), 0.08), -0.3)
    for p in (1.3, 2.1, 9.6, 17.2, 17.9, 25.4, 30.8, 41.5, 49.2, 57.7, 66.4, 75.1, 82.6, 90.3, 97.5, 98.2, 105.6, 113.4, 114.0, 121.7, 126.9):   # 風鈴
        s.add(p, bell(hz(rng.choice(['D6', 'F#6', 'A6', 'E6'])), 3.0, 0.035), rng.uniform(-0.7, 0.7))
    L = 32 * 4 * s.beat
    s.add(0, wind(L + 3.0, 0.05), -0.3)
    s.add(0, leaves(L + 3.0, 0.04, 3.0), 0.4)
    for p in (13, 45, 67, 78.5, 87, 117):
        s.add(p, bird(0.03), rng.uniform(-0.8, 0.8))
    return s.render(0.3, 2.4)



# ── 2章ステージ9〜11（巨木の回廊・光る苔の森・世界樹の根）「光る森」の試作：神秘的で少し怖い、奥へ進むほど静かな森 ──
@song('sketch_ch2_glow_a')
def sketch_ch2_glow_a():
    """A 巨木の回廊：見上げるほどの巨木。低い弦がゆっくりふくらみ、ゆったりした大太鼓、竪琴がまばらに・独奏の弦が遠くを見るように歌う。深い残響・水晶の鐘（ミの短調・92）"""
    import make_se
    s = Song(92, 8)
    prog = [('E2', 'B2', 'E3', 'G3', 'B3'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('D3', 'A3', 'D4', 'F#4', 'A4'), ('B2', 'F#3', 'B3', 'D4', 'F#4'),
            ('E2', 'B2', 'E3', 'G3', 'B3'), ('A2', 'E3', 'A3', 'C4', 'E4'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('B2', 'F#3', 'B3', 'D#4', 'F#4')]
    for b, ch in enumerate(prog):
        st = b * 4
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.2), -0.1)
        s.add(st, strings(hz(ch[2]), 4.0 * s.beat, 0.06, att=1.2, rel=1.2), 0.35)
        s.add(st, strings(hz(ch[3]), 4.0 * s.beat, 0.05, att=1.2, rel=1.2), -0.35)
        arp(s, st, ch, [2, 4, 3, 4], 1.0, 0.2, -0.3)
        for p, low, v in ((0, True, 0.4), (1.5, True, 0.2), (2, True, 0.3), (3, False, 0.15), (3.5, False, 0.12)):
            s.add(st + p, hand_drum(v, low), 0.1 if low else 0.3)
        if b % 2 == 0: s.add(st, make_se.drum(0.9, 55, 0.5, 0.35) * 0.18, 0.0)   # 遠くの大太鼓
    mel = [(0, 'B4', 3), (3, 'G4', 1), (4, 'E5', 2), (6, 'D5', 2), (8, 'C5', 1), (9, 'B4', 1), (10, 'A4', 2), (12, 'F#4', 4),
           (16, 'G4', 2), (18, 'B4', 2), (20, 'E5', 3), (23, 'D5', 1), (24, 'C5', 2), (26, 'E5', 2), (28, 'D#5', 4)]
    for p, nn, l in mel:
        s.add(p, solo(hz(nn), l * s.beat * 0.95, 0.19), 0.1)
    for p, nn in ((0, 'E6'), (8, 'B5'), (16, 'G5'), (24, 'E6')):
        s.add(p, bell(hz(nn), 3.0, 0.05), rng.uniform(-0.6, 0.6))
    L = 8 * 4 * s.beat
    s.add(0, leaves(L + 3.0, 0.035, 3.0), -0.4)
    s.add(14, beast_call(0.05), 0.7)
    return s.render(0.42, 3.4)


@song('sketch_ch2_glow_b')
def sketch_ch2_glow_b():
    """B 光る苔：苔がほのかに光る不思議な森。はじく弦の8分が静かに刻み、水晶の鐘が分散和音できらめく。弦が浮かぶ和音（ミのリディア＝ラ#が浮かぶ）、笛が低く・しずく（104）"""
    s = Song(104, 8)
    prog = [('E3', 'B3', 'E4', 'G#4', 'B4'), ('F#3', 'C#4', 'F#4', 'A#4', 'C#5'), ('E3', 'B3', 'E4', 'G#4', 'B4'), ('F#3', 'C#4', 'F#4', 'A#4', 'C#5'),
            ('C#3', 'G#3', 'C#4', 'E4', 'G#4'), ('D#3', 'A#3', 'D#4', 'F#4', 'A#4'), ('B2', 'F#3', 'B3', 'D#4', 'F#4'), ('C#3', 'G#3', 'C#4', 'E4', 'G#4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for i in range(8):
            s.add(st + i * 0.5, pizz(hz(ch[0]) * (1, 1.5, 2, 1.5)[i % 4], 0.3 if i % 2 else 0.36), -0.15)
        for i, k in enumerate((2, 3, 4, 3)):
            s.add(st + i, bell(hz(ch[k]) * 2, 3.0, 0.035), (-0.5, -0.15, 0.2, 0.5)[i])
        s.add(st, tremolo(hz(ch[3]), 4.0 * s.beat, 0.045), 0.4)
        s.add(st, strings(hz(ch[2]), 4.0 * s.beat, 0.05, att=1.0), -0.35)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.13), -0.1)
        for p, low, v in ((0, True, 0.28), (2, True, 0.2), (2.75, False, 0.11), (3.5, False, 0.13)):
            s.add(st + p, hand_drum(v, low), 0.1 if low else 0.3)
    mel = [(0, 'B4', 2), (2, 'A#4', 1), (3, 'G#4', 1), (4, 'C#5', 3), (7, 'A#4', 1), (8, 'B4', 2), (10, 'G#4', 2), (12, 'E4', 4),
           (16, 'G#4', 2), (18, 'A#4', 1), (19, 'B4', 1), (20, 'C#5', 2), (22, 'F#4', 2), (24, 'D#4', 2), (26, 'F#4', 2), (28, 'G#4', 4)]
    for p, nn, l in mel:
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.12), 0.2)
    L = 8 * 4 * s.beat
    for p in (2.3, 7.8, 13.1, 19.6, 24.4, 29.9):
        s.add(p, drip(0.04), rng.uniform(-0.7, 0.7))
    return s.render(0.38, 3.0)


@song('sketch_ch2_glow_c')
def sketch_ch2_glow_c():
    """C 根の奥：世界樹の根が絡む暗がり。低い弦の不穏な音型・刻む弦が半音でかすかにぶつかる・低い角笛・はっきりした手太鼓、独奏の弦の影の旋律。遠くのふくろう・しずく（レの短調・108）"""
    s = Song(108, 8)
    prog = [('D3', 'A3', 'D4', 'F4', 'A4'), ('D3', 'A3', 'D4', 'F4', 'A4'), ('Bb2', 'F3', 'Bb3', 'D4', 'F4'), ('A2', 'E3', 'A3', 'C#4', 'E4'),
            ('D3', 'A3', 'D4', 'F4', 'A4'), ('G2', 'D3', 'G3', 'Bb3', 'D4'), ('Bb2', 'F3', 'Bb3', 'D4', 'F4'), ('A2', 'E3', 'A3', 'C#4', 'E4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for p, m in ((0, 1), (0.75, 1), (1.5, 2 ** (1 / 12)), (2, 1), (2.75, 1.5), (3.5, 2 ** (1 / 12))):
            s.add(st + p, pizz(hz(ch[0]) * m, 0.36), -0.15)
        s.add(st, tremolo(hz(ch[3]), 4.0 * s.beat, 0.05), 0.4)
        if b % 2 == 1: s.add(st, tremolo(hz(ch[3]) * 2 ** (1 / 12), 4.0 * s.beat, 0.03), -0.4)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.17), -0.1)
        for p, low, v in ((0, True, 0.38), (1, False, 0.16), (2, True, 0.3), (2.5, True, 0.18), (3, False, 0.18), (3.5, False, 0.14)):
            s.add(st + p, hand_drum(v, low), 0.1 if low else 0.3)
    mel = [(0, 'A4', 2), (2, 'Bb4', 1), (3, 'A4', 1), (4, 'F4', 2), (6, 'D4', 2), (8, 'E4', 1), (9, 'F4', 1), (10, 'G4', 2), (12, 'C#4', 4),
           (16, 'D4', 1), (17, 'F4', 1), (18, 'A4', 2), (20, 'G4', 1), (21, 'Bb4', 1), (22, 'D5', 2), (24, 'C#5', 2), (26, 'Bb4', 2), (28, 'A4', 4)]
    for p, nn, l in mel:
        s.add(p, solo(hz(nn), l * s.beat * 0.95, 0.19), 0.1)
    for p, nn in ((0, 'D3'), (16, 'D3'), (24, 'Bb2')):
        s.add(p, low_horn(hz(nn), 5 * s.beat, 0.12), -0.4)
    L = 8 * 4 * s.beat
    s.add(10, owl(0.05), 0.7)
    for p in (5.3, 18.7, 27.2):
        s.add(p, drip(0.04), rng.uniform(-0.7, 0.7))
    return s.render(0.36, 3.0)



# ── 2章ステージ9〜11（巨木の回廊・光る苔の森・世界樹の根）：試作B「光る苔」を仕上げる ──
GLOW_A = [('E3', 'B3', 'E4', 'G#4', 'B4'), ('F#3', 'C#4', 'F#4', 'A#4', 'C#5'), ('E3', 'B3', 'E4', 'G#4', 'B4'), ('F#3', 'C#4', 'F#4', 'A#4', 'C#5'),
          ('C#3', 'G#3', 'C#4', 'E4', 'G#4'), ('D#3', 'A#3', 'D#4', 'F#4', 'A#4'), ('B2', 'F#3', 'B3', 'D#4', 'F#4'), ('C#3', 'G#3', 'C#4', 'E4', 'G#4')]
GLOW_C = [('C#3', 'G#3', 'C#4', 'E4', 'G#4'), ('A2', 'E3', 'A3', 'C#4', 'E4'), ('C#3', 'G#3', 'C#4', 'E4', 'G#4'), ('A2', 'E3', 'A3', 'C#4', 'E4'),
          ('G#2', 'D#3', 'G#3', 'B3', 'D#4'), ('A2', 'E3', 'A3', 'C#4', 'E4'), ('F#2', 'C#3', 'F#3', 'A#3', 'C#4'), ('B2', 'F#3', 'B3', 'D#4', 'F#4')]
GLOW_MEL = [(0, 'B4', 2), (2, 'A#4', 1), (3, 'G#4', 1), (4, 'C#5', 3), (7, 'A#4', 1), (8, 'B4', 2), (10, 'G#4', 2), (12, 'E4', 4),
            (16, 'G#4', 2), (18, 'A#4', 1), (19, 'B4', 1), (20, 'C#5', 2), (22, 'F#4', 2), (24, 'D#4', 2), (26, 'F#4', 2), (28, 'G#4', 4)]


@song('bgm_battle_ch2_glow')
def bgm_battle_ch2_glow():
    """2章ステージ9〜11（巨木の回廊・光る苔の森・世界樹の根）「光る苔」（試作B から。2026-11-09 2章の楽器で作り直し）：ミのリディア（ラ#が浮かぶ）・104・32小節（約1分14秒）で切れ目なくくり返す。
    1〜8 リュートの8分が静かに刻み、水晶の鐘が分散和音できらめく・エルフの声が「オー」と浮かぶ和音・指の太鼓・笛が低く・しずく →
    9〜16 声が旋律を歌い、笛が高く遠くで答える → 17〜24 森の奥（ド#短→ラ…）、刻みがまばらに、太鼓がほぼ消えて鐘としずくだけが光る・低い声の影の旋律 →
    25〜32 刻みと太鼓が戻り、笛と声が旋律を一緒に歌って頭へ"""
    s = Song(104, 32)
    prog = GLOW_A + GLOW_A + GLOW_C + GLOW_A
    for b, ch in enumerate(prog):
        st = b * 4; sec = b // 8
        for i in range(8):
            if sec == 2 and i % 2: continue   # 奥では刻みがまばらに
            s.add(st + i * 0.5, lute(hz(ch[(1, 2, 3, 2)[i % 4]]), (0.15 if i % 2 else 0.19) * (0.85 if sec == 2 else 1.0)), -0.2)
        s.add(st, pizz(hz(ch[0]), 0.3), -0.1)
        for i, k in enumerate((2, 3, 4, 3)):
            s.add(st + i, bell(hz(ch[k]) * 2, 3.0, 0.04 if sec == 2 else 0.035), (-0.5, -0.15, 0.2, 0.5)[i])
        s.add(st, choir(hz(ch[3]), 4.0 * s.beat, 0.045, 'o'), 0.4)
        s.add(st, choir(hz(ch[2]), 4.0 * s.beat, 0.035, 'o'), -0.35)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.12), -0.1)
        hits = ((0, True, 0.28), (2, True, 0.2), (2.75, False, 0.11), (3.5, False, 0.13))
        if sec == 2: hits = ((0, True, 0.2),) if b % 2 == 0 else ()
        if sec == 3: hits = hits + ((1, False, 0.1),)
        elf_hits(s, st, hits, 0 if sec == 2 else 0.04, (1.5, 3.5))
        if b == 31:
            for p in (3.25, 3.75): s.add(st + p, finger_drum(0.14), 0.15)
    for p, nn, l in GLOW_MEL:   # 1〜8：笛
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.12), 0.2)
    for p, nn, l in GLOW_MEL:   # 9〜16：声
        s.add(32 + p, choir(hz(nn), l * s.beat * 0.95, 0.075, 'a', 4, 0.15), -0.1)
    for p, nn in ((4, 'C#6'), (12, 'B5'), (20, 'G#5'), (28, 'B5')):   # 笛が高く遠くで答える
        s.add(32 + p, flute(hz(nn), 2.5 * s.beat, 0.07), 0.4)
    shadow = [(0, 'G#3', 4), (4, 'E3', 4), (8, 'G#3', 4), (12, 'A3', 4), (16, 'B3', 4), (20, 'C#4', 4), (24, 'A#3', 4), (28, 'B3', 4)]
    for p, nn, l in shadow:   # 17〜24：低い声の影の旋律
        s.add(64 + p, choir(hz(nn), l * s.beat * 0.95, 0.07, 'o', 4, 0.4), 0.0)
    for p, nn, l in GLOW_MEL:   # 25〜32：笛と声（1オクターブ下）
        s.add(96 + p, flute(hz(nn), l * s.beat * 0.92, 0.13), 0.2)
        s.add(96 + p, choir(hz(nn) / 2, l * s.beat * 0.95, 0.065, 'o', 4, 0.15), -0.2)
    for p in (2.3, 7.8, 13.1, 19.6, 24.4, 29.9, 37.2, 45.8, 53.3, 61.1, 65.4, 67.9, 70.6, 73.2, 76.8, 79.5, 82.1, 85.7, 88.3, 91.6, 94.4, 101.3, 110.7, 119.2, 125.6):
        s.add(p, drip(0.04), rng.uniform(-0.7, 0.7))
    return s.render(0.38, 3.0)



# ── 2章ステージ12（世界樹）の試作：章の最後の舞台。荘厳で大きく（このあと王子の分身が出る）──
@song('sketch_ch2_tree_a')
def sketch_ch2_tree_a():
    """A 世界樹の威容：章の曲「森の舞」の旋律を、ゆったりした3拍子で荘厳に。エルフの声の厚い和音・低い角笛・大太鼓、ダルシマーとリュート、旋律は声と笛（シの短調・108。2章の楽器）"""
    import make_se
    s = Song(108, 16, beats=3)
    for b in range(16):
        ch = ELF_A[b // 2]; st = b * 3
        s.add(st, pizz(hz(ch[0]), 0.4), -0.15)
        for p, j in ((0, 2), (0.5, 3), (1, 4), (1.5, 3), (2, 4), (2.5, 3)):
            s.add(st + p, dulcimer(hz(ch[j]) * 2, 0.07), 0.3)
        for p in (1, 2):
            for k, j in enumerate((2, 3, 4)): s.add(st + p + k * 0.025, lute(hz(ch[j]), 0.11), -0.3)
        s.add(st, finger_drum(0.42), 0.0); s.add(st + 2, finger_drum(0.2), 0.15)
        if b % 2 == 0:
            s.add(st, make_se.drum(0.9, 55, 0.5, 0.35) * 0.2, 0.0)
            s.add(st, cello(hz(ch[0]), 6.0 * s.beat, 0.18), -0.1)
            for k, pan, v in ((1, -0.4, 0.04), (2, 0.4, 0.05), (3, -0.2, 0.045), (4, 0.2, 0.035)):
                s.add(st, choir(hz(ch[k]), 6.0 * s.beat, v, 'a', 6), pan)
            s.add(st, low_horn(hz(ch[0]), 5.5 * s.beat, 0.1), -0.3)
    for p, nn, l in ELF_MEL:
        s.add(p, choir(hz(nn), l * s.beat * 0.95, 0.08, 'o', 6, 0.15), 0.15)
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.08), 0.3)
    for p in (0, 12, 24, 36):
        s.add(p, bell(hz(ELF_MEL[[q for q, _, _ in ELF_MEL].index(p)][1]) * 2, 3.0, 0.05), rng.uniform(-0.6, 0.6))
    L = 16 * 3 * s.beat
    s.add(0, wind(L + 3.0, 0.04), -0.3)
    return s.render(0.4, 3.2)


@song('sketch_ch2_tree_b')
def sketch_ch2_tree_b():
    """B 聖域：世界樹の聖なる静けさ。エルフの声が祈りの歌のような和音でゆっくり進み、ダルシマーと水晶の鐘が光の粒のように降る。ゆっくりした鼓動の太鼓、声の気高い旋律（ファのリディア＝シが浮かぶ・88。2章の楽器）"""
    s = Song(88, 8)
    prog = [('F2', 'C3', 'F3', 'A3', 'C4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C4', 'E4'), ('G2', 'D3', 'G3', 'B3', 'D4'),
            ('F2', 'C3', 'F3', 'A3', 'C4'), ('D3', 'A3', 'D4', 'F4', 'A4'), ('Bb2', 'F3', 'Bb3', 'D4', 'F4'), ('C3', 'G3', 'C4', 'E4', 'G4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for k, pan, v in ((1, -0.3, 0.04), (2, 0.35, 0.05), (3, -0.35, 0.045), (4, 0.25, 0.035)):
            s.add(st, choir(hz(ch[k]), 4.0 * s.beat, v, 'a', 6, 0.6), pan)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.16), -0.1)
        for i, k in enumerate([2, 3, 4, 3, 4, 3, 2, 3]):
            s.add(st + i * 0.5, dulcimer(hz(ch[k]) * 2, 0.06 * rng.uniform(0.8, 1.0)), 0.3 * (1 if i % 2 else -1))
        for p, v in ((0, 0.42), (1, 0.2), (2, 0.32), (3, 0.16)):
            s.add(st + p, finger_drum(v), 0.0)
        s.add(st + 2, pizz(hz(ch[1]), 0.26), -0.15)
    mel = [(0, 'C5', 2), (2, 'D5', 1), (3, 'E5', 1), (4, 'B4', 3), (7, 'D5', 1), (8, 'C5', 2), (10, 'E5', 2), (12, 'D5', 4),
           (16, 'F5', 2), (18, 'E5', 1), (19, 'C5', 1), (20, 'A4', 2), (22, 'D5', 2), (24, 'F5', 2), (26, 'D5', 2), (28, 'E5', 2), (30, 'G5', 2)]
    for p, nn, l in mel:
        s.add(p, choir(hz(nn), l * s.beat * 0.95, 0.09, 'o', 5, 0.2), 0.15)
        if p >= 16: s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.07), 0.35)
    for p in (0.5, 2.5, 5, 9, 12.5, 16.5, 20, 24.5, 27, 30.5):
        s.add(p, bell(hz(rng.choice(['C6', 'E6', 'G6', 'B5', 'A5'])), 3.0, 0.035), rng.uniform(-0.7, 0.7))
    return s.render(0.42, 3.4)


@song('sketch_ch2_tree_c')
def sketch_ch2_tree_c():
    """C 最後の道：世界樹を登る最後の戦い。ダルシマーとリュートが速く刻み、指の太鼓と鳴子・大太鼓が走り、低い角笛が「森の舞」の頭を4拍子で吹く。エルフの声の和音と笛が重なる（シの短調・120。2章の楽器）"""
    import make_se
    s = Song(120, 8)
    prog = [('B2', 'F#3', 'B3', 'D4', 'F#4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('D3', 'A3', 'D4', 'F#4', 'A4'), ('A2', 'E3', 'A3', 'C#4', 'E4'),
            ('B2', 'F#3', 'B3', 'D4', 'F#4'), ('E2', 'B2', 'E3', 'G3', 'B3'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('F#2', 'C#3', 'F#3', 'A#3', 'C#4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for i in range(16):
            s.add(st + i * 0.25, dulcimer(hz(ch[(2, 3, 4, 3)[i % 4]]) * 2, (0.06 if i % 2 else 0.075) * rng.uniform(0.85, 1.0)), 0.3)
        for i in range(8):
            s.add(st + i * 0.5, lute(hz(ch[0]) * (1, 1, 2, 1)[i % 4], 0.2 if i % 2 == 0 else 0.15), -0.25)
        elf_hits(s, st, ((0, True, 0.4), (0.75, True, 0.2), (1, False, 0.2), (2, True, 0.32), (2.5, True, 0.2), (3, False, 0.22)), 0.07)
        s.add(st, make_se.drum(0.9, 55, 0.5, 0.35) * 0.2, 0.0)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.18), -0.1)
        s.add(st, choir(hz(ch[2]), 4.0 * s.beat, 0.045, 'a', 6), 0.35); s.add(st, choir(hz(ch[3]), 4.0 * s.beat, 0.04, 'a', 6), -0.35)
    mel = [(0, 'F#4', 2), (2, 'E4', 1), (3, 'D4', 1), (4, 'B3', 1), (5, 'A3', 1), (6, 'D4', 1), (7, 'C#4', 1),
           (8, 'D4', 2), (10, 'E4', 1), (11, 'F#4', 1), (12, 'G4', 1), (13, 'F#4', 1), (14, 'E4', 1), (15, 'C#4', 1),
           (16, 'F#4', 2), (18, 'E4', 1), (19, 'D4', 1), (20, 'B3', 1), (21, 'D4', 1), (22, 'F#4', 2),
           (24, 'G4', 1), (25, 'F#4', 1), (26, 'E4', 1), (27, 'D4', 1), (28, 'C#4', 2), (30, 'A#3', 2)]
    for p, nn, l in mel:
        s.add(p, low_horn(hz(nn), l * s.beat * 0.95, 0.2), -0.15)
        if p >= 16: s.add(p, flute(hz(nn) * 2, l * s.beat * 0.92, 0.09), 0.35)
    return s.render(0.34, 2.8)



def elf_hits(s, st, hits, shake=0.06, offbeats=(0.5, 1.5, 2.5, 3.5)):
    """2章の打楽器：1章の手太鼓の打ち方（hits）を、指の太鼓に置き換え、裏拍に鳴子を足す"""
    for p, low, v in hits:
        s.add(st + p, finger_drum(v * 1.4 if low else v * 0.9), 0.0 if low else 0.15)
    if shake > 0:
        for p in offbeats: s.add(st + p, shaker(shake * rng.uniform(0.8, 1.0)), 0.4)


# ── 2章の楽器の聞き比べ（2026-11-09。2章の曲が1章の楽器と同じで似て聞こえたため）──
@song('sketch_ch2_instruments')
def sketch_ch2_instruments():
    """2章の新しい楽器を順に：エルフの声（アー・オー）→ リュート → ハンマーダルシマー → 軽い打楽器（鳴子・拍子木・指の太鼓）（シの短調・100）"""
    s = Song(100, 12)
    for i, (nn, v) in enumerate((('B3', 'a'), ('D4', 'a'), ('F#4', 'o'), ('A4', 'o'))):
        s.add(i * 2, choir(hz(nn), 6 * s.beat, 0.2, v), (-0.3, 0.3, -0.2, 0.2)[i])
    for i, nn in enumerate(['B3', 'F#4', 'D4', 'B4', 'A3', 'E4', 'C#4', 'A4']):
        s.add(16 + i, lute(hz(nn), 0.4), -0.2)
    for i, nn in enumerate(['B4', 'D5', 'F#5', 'D5', 'B4', 'D5', 'F#5', 'A5', 'G5', 'F#5', 'E5', 'D5', 'C#5', 'E5', 'F#5', 'A#4']):
        s.add(24 + i * 0.5, dulcimer(hz(nn), 0.3), 0.2)
    for b in range(4):
        st = 32 + b * 4
        for p in (0, 2): s.add(st + p, finger_drum(0.32), 0.0)
        for p in (1, 3, 3.5): s.add(st + p, finger_drum(0.18), 0.1)
        for p in (0.5, 1.5, 2.5, 3.5): s.add(st + p, shaker(0.1), 0.35)
        for p in (1, 2.75): s.add(st + p, wood(0.16), -0.35)
    return s.render(0.3, 2.4)


def elf_new_bar(s, st, ch, b):
    """2章の楽器での3拍子の1小節：ダルシマーがきらめき、リュートが2・3拍目、指の太鼓・鳴子・拍子木"""
    s.add(st, pizz(hz(ch[0]), 0.36), -0.15)
    for p, j in ((0, 4), (0.5, 3), (1, 2), (1.5, 3), (2, 4), (2.5, 3)):
        s.add(st + p, dulcimer(hz(ch[j]) * 2, 0.11), 0.3)
    for p in (1, 2):
        for k, j in enumerate((2, 3, 4)):
            s.add(st + p + k * 0.02, lute(hz(ch[j]), 0.17), -0.3)
    s.add(st, finger_drum(0.3), 0.0); s.add(st + 1, finger_drum(0.14), 0.1); s.add(st + 2, finger_drum(0.18), 0.1)
    for p in (0.5, 1.5, 2.5): s.add(st + p, shaker(0.07), 0.4)
    if b % 4 == 3: s.add(st + 2.5, wood(0.13), -0.4)
    if b % 2 == 0:
        s.add(st, choir(hz(ch[2]), 6 * s.beat, 0.1, 'a'), -0.35)
        s.add(st, choir(hz(ch[3]), 6 * s.beat, 0.08, 'a'), 0.35)
        s.add(st, cello(hz(ch[0]), 6.0 * s.beat, 0.12), -0.1)


@song('sketch_ch2_elf_new')
def sketch_ch2_elf_new():
    """「森の舞」を2章の楽器で：竪琴と手太鼓の代わりに、ダルシマーのきらめき・リュート・指の太鼓と鳴子、弦の和音の代わりにエルフの声。旋律は笛 → 後半はエルフの声（オー）が重なる（シの短調・3拍子・138）"""
    s = Song(138, 16, beats=3)
    for b in range(16):
        elf_new_bar(s, b * 3, ELF_A[b // 2], b)
    for p, nn, l in ELF_MEL:
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.12), 0.15)
        if p >= 24: s.add(p, choir(hz(nn) / 2, l * s.beat * 0.95, 0.12, 'o', 4), -0.1)
    L = 16 * 3 * s.beat
    s.add(0, leaves(L + 3.0, 0.04, 3.0), -0.4)
    return s.render(0.34, 2.8)



# ── 2章ステージ12（世界樹）：試作A「世界樹の威容」を仕上げる（2章の楽器）──
def tree_bar(s, st, ch, b, sec, big):
    """世界樹の3拍子の1小節：はじく低い弦・ダルシマーの分散和音・リュート・指の太鼓。2小節ごとに大太鼓・低い弦・エルフの声の和音・角笛（big で厚く）"""
    import make_se
    s.add(st, pizz(hz(ch[0]), 0.4), -0.15)
    for p, j in ((0, 2), (0.5, 3), (1, 4), (1.5, 3), (2, 4), (2.5, 3)):
        s.add(st + p, dulcimer(hz(ch[j]) * 2, (0.055 if sec == 1 else 0.07) * rng.uniform(0.85, 1.0)), 0.3)
    if sec != 1:
        for p in (1, 2):
            for k, j in enumerate((2, 3, 4)): s.add(st + p + k * 0.025, lute(hz(ch[j]), 0.11), -0.3)
    s.add(st, finger_drum(0.42 if sec != 1 else 0.3), 0.0)
    if sec != 1:
        s.add(st + 2, finger_drum(0.2), 0.15)
        for p in (1.5, 2.5): s.add(st + p, shaker(0.05), 0.4)
    if b % 2 == 0:
        if sec != 1: s.add(st, make_se.drum(0.9, 55, 0.5, 0.35) * (0.26 if big else 0.2), 0.0)
        s.add(st, cello(hz(ch[0]), 6.0 * s.beat, 0.18), -0.1)
        g = 1.25 if big else (0.75 if sec == 1 else 1.0)
        for k, pan, v in ((1, -0.4, 0.04), (2, 0.4, 0.05), (3, -0.2, 0.045), (4, 0.2, 0.035)):
            s.add(st, choir(hz(ch[k]), 6.0 * s.beat, v * g, 'a', 6), pan)
        if sec != 1: s.add(st, low_horn(hz(ch[0]), 5.5 * s.beat, 0.12 if big else 0.1), -0.3)


@song('bgm_battle_ch2_tree')
def bgm_battle_ch2_tree():
    """2章ステージ12（世界樹）「世界樹の威容」（試作A から）：章の曲「森の舞」の旋律を、ゆったりした3拍子で荘厳に。シの短調・3拍子・108・48小節（約1分20秒）で切れ目なくくり返す。
    1〜16 エルフの声の厚い和音・低い角笛・大太鼓、ダルシマーとリュート、旋律は声と笛・水晶の鐘 →
    17〜32 和音が変わり（ソ→ラ→ファ#短→シ短…）、大太鼓と角笛が退いて声が静かに新しい旋律を歌う（世界樹の静けさ）→
    33〜48 頂点：角笛が旋律を堂々と吹き、声と笛が1オクターブ上で重なり、和音が厚く・大太鼓が強く。頭へ"""
    s = Song(108, 48, beats=3)
    for b in range(48):
        sec = b // 16
        ch = (ELF_C if sec == 1 else ELF_A)[(b % 16) // 2]
        tree_bar(s, b * 3, ch, b, sec, sec == 2)
        if b == 47:
            for p in (1.5, 2, 2.5): s.add(b * 3 + p, finger_drum(0.2), 0.15)
    for p, nn, l in ELF_MEL:   # 1〜16：声と笛
        s.add(p, choir(hz(nn), l * s.beat * 0.95, 0.08, 'o', 6, 0.15), 0.15)
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.08), 0.3)
    melC = [(0, 'D5', 3), (3, 'B4', 2), (5, 'D5', 1), (6, 'E5', 3), (9, 'C#5', 3), (12, 'A4', 2), (14, 'C#5', 1), (15, 'F#5', 3), (18, 'F#5', 2), (20, 'D5', 1), (21, 'B4', 3),
            (24, 'G4', 2), (26, 'B4', 1), (27, 'E5', 3), (30, 'C#5', 2), (32, 'E5', 1), (33, 'A5', 3), (36, 'F#5', 3), (39, 'D5', 3), (42, 'C#5', 3), (45, 'A#4', 3)]
    for p, nn, l in melC:   # 17〜32：声が静かに
        s.add(48 + p, choir(hz(nn), l * s.beat * 0.95, 0.07, 'a', 5, 0.3), 0.1)
    for p, nn, l in ((6, 'B5', 3), (18, 'A5', 3), (30, 'G5', 3), (42, 'F#5', 3)):
        s.add(48 + p, flute(hz(nn), l * s.beat * 0.92, 0.06), 0.4)
    for p, nn, l in ELF_MEL:   # 33〜48：頂点
        s.add(96 + p, low_horn(hz(nn) / 2, l * s.beat * 0.95, 0.2), -0.15)
        s.add(96 + p, choir(hz(nn), l * s.beat * 0.95, 0.09, 'o', 6, 0.15), 0.15)
        s.add(96 + p, flute(hz(nn) * 2, l * s.beat * 0.92, 0.07), 0.3)
    starts = [q for q, _, _ in ELF_MEL]
    for base in (0, 96):
        for p in (0, 12, 24, 36):
            s.add(base + p, bell(hz(ELF_MEL[starts.index(p)][1]) * 2, 3.0, 0.05), rng.uniform(-0.6, 0.6))
    for p, nn in ((48, 'D6'), (66, 'F#5'), (84, 'A5')):
        s.add(p, bell(hz(nn), 3.0, 0.045), rng.uniform(-0.6, 0.6))
    L = 48 * 3 * s.beat
    s.add(0, wind(L + 3.0, 0.04), -0.3)
    return s.render(0.4, 3.2)



# ── 2章ステージ4（浅瀬の渡し）のボス「浅瀬の弓長」の試作：河原の流れ（ミのドリア・112）から登場で切り替わる。2章の楽器 ──
@song('sketch_ch2_archer_a')
def sketch_ch2_archer_a():
    """A 引き絞る弦：張りつめた弓のように、ダルシマーが同じ音を16分で刻み続け、大太鼓と指の太鼓が重く、低い角笛が呼ぶ。エルフの声の短調の和音・笛が矢のように駆け上がる（ミの短調・120）"""
    import make_se
    s = Song(120, 8)
    prog = [('E2', 'B2', 'E3', 'G3', 'B3'), ('E2', 'B2', 'E3', 'G3', 'B3'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('D3', 'A3', 'D4', 'F#4', 'A4'),
            ('E2', 'B2', 'E3', 'G3', 'B3'), ('A2', 'E3', 'A3', 'C4', 'E4'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('B2', 'F#3', 'B3', 'D#4', 'F#4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for i in range(16):
            s.add(st + i * 0.25, dulcimer(hz(ch[2]) * 2, (0.08 if i % 4 == 0 else 0.05) * rng.uniform(0.9, 1.0)), 0.3)
        elf_hits(s, st, ((0, True, 0.45), (0.75, True, 0.22), (1.5, True, 0.25), (2, True, 0.38), (3, False, 0.25), (3.5, True, 0.22)), 0.06)
        s.add(st, make_se.drum(0.9, 55, 0.5, 0.35) * 0.24, 0.0); s.add(st + 2, make_se.drum(0.9, 55, 0.5, 0.35) * 0.16, 0.0)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.2), -0.1)
        s.add(st, choir(hz(ch[3]), 4.0 * s.beat, 0.05, 'a', 6), 0.35); s.add(st, choir(hz(ch[4]), 4.0 * s.beat, 0.04, 'a', 6), -0.35)
        for p, m in ((0, 1), (1.5, 1), (2, 2), (3, 1.5)):
            s.add(st + p, pizz(hz(ch[0]) * m, 0.38), -0.15)
    for p, nn in ((0, 'E3'), (8, 'E3'), (16, 'C3'), (24, 'B2')):   # 弓長の角笛
        s.add(p, low_horn(hz(nn), 3 * s.beat, 0.16), -0.4)
    runs = [(3, ['E5', 'G5', 'B5', 'E6']), (11, ['B4', 'D5', 'F#5', 'A5']), (19, ['A4', 'C5', 'E5', 'A5']), (27, ['B4', 'D#5', 'F#5', 'B5'])]
    for p, notes in runs:   # 矢のように駆け上がる笛
        for i, nn in enumerate(notes): s.add(p + i * 0.25, flute(hz(nn), 0.25 * s.beat * (3 if i == 3 else 0.9), 0.1), 0.3)
    mel = [(4, 'B4', 2), (6, 'E5', 2), (12, 'D5', 1), (13, 'C5', 1), (14, 'B4', 2), (20, 'C5', 2), (22, 'E5', 2), (28, 'D#5', 4)]
    for p, nn, l in mel:
        s.add(p, choir(hz(nn), l * s.beat * 0.95, 0.09, 'o', 6, 0.12), 0.1)
    return s.render(0.32, 2.6)


@song('sketch_ch2_archer_b')
def sketch_ch2_archer_b():
    """B 矢の雨：空から降る矢のように、ダルシマーとリュートが高い所から細かく降りてくる。鳴子が雨のように走り、太鼓は激しく、エルフの声の和音が鋭く切る。声と角笛が勇ましい旋律（ミの短調・132）"""
    import make_se
    s = Song(132, 8)
    prog = [('E2', 'B2', 'E3', 'G3', 'B3'), ('D3', 'A3', 'D4', 'F#4', 'A4'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('B2', 'F#3', 'B3', 'D#4', 'F#4'),
            ('E2', 'B2', 'E3', 'G3', 'B3'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C4', 'E4'), ('B2', 'F#3', 'B3', 'D#4', 'F#4')]
    for b, ch in enumerate(prog):
        st = b * 4
        notes = [hz(ch[k]) * m for m in (4, 2) for k in (4, 3, 2)]
        for i, f in enumerate(notes + notes[:2]):   # 降りてくる矢
            s.add(st + i * 0.25, dulcimer(f / 2, 0.065 * rng.uniform(0.85, 1.0)), 0.35 - 0.08 * i)
        for i, k in enumerate((4, 3, 2, 1)):
            s.add(st + 2 + i * 0.25, lute(hz(ch[k]) * 2, 0.13), -0.3)
        elf_hits(s, st, ((0, True, 0.45), (0.5, True, 0.2), (1, False, 0.25), (1.75, True, 0.25), (2, True, 0.38), (2.5, False, 0.2), (3, False, 0.28), (3.5, True, 0.25), (3.75, True, 0.2)), 0.07, (0.25, 0.5, 0.75, 1.25, 1.5, 1.75, 2.25, 2.5, 2.75, 3.25, 3.5, 3.75))
        s.add(st, make_se.drum(0.9, 55, 0.5, 0.35) * 0.26, 0.0)
        for p in (0, 1.5, 2.5):   # 声の鋭い和音
            for k, pan in ((2, -0.35), (3, 0.35)):
                s.add(st + p, choir(hz(ch[k]), 0.45 * s.beat, 0.06, 'a', 5, 0.03), pan)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.2), -0.1)
    mel = [(0, 'E4', 1.5), (1.5, 'B4', .5), (2, 'B4', 1), (3, 'A4', 1), (4, 'G4', 1), (5, 'F#4', 1), (6, 'E4', 2),
           (8, 'G4', 1.5), (9.5, 'A4', .5), (10, 'B4', 1), (11, 'D5', 1), (12, 'D#5', 4),
           (16, 'E5', 1.5), (17.5, 'D5', .5), (18, 'B4', 1), (19, 'G4', 1), (20, 'D5', 1), (21, 'B4', 1), (22, 'G4', 2),
           (24, 'A4', 1), (25, 'B4', 1), (26, 'C5', 2), (28, 'B4', 4)]
    for p, nn, l in mel:
        s.add(p, choir(hz(nn), l * s.beat * 0.95, 0.085, 'o', 6, 0.08), 0.1)
        s.add(p, low_horn(hz(nn) / 2, l * s.beat * 0.95, 0.15), -0.2)
    return s.render(0.3, 2.4)


@song('sketch_ch2_archer_c')
def sketch_ch2_archer_c():
    """C 浅瀬の決闘：川のせせらぎがそのまま続き（ステージの曲から自然に入る）、リュートが低く8分で刻む。拍子木が弓の弦のように鳴り、しっかりした太鼓、エルフの声と笛が気高く勇ましい旋律（ミのドリア・116）"""
    import make_se
    s = Song(116, 8)
    prog = [('E2', 'B2', 'E3', 'G3', 'B3'), ('D3', 'A3', 'D4', 'F#4', 'A4'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('D3', 'A3', 'D4', 'F#4', 'A4'),
            ('E2', 'B2', 'E3', 'G3', 'B3'), ('A2', 'E3', 'A3', 'C#4', 'E4'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('B2', 'F#3', 'B3', 'D#4', 'F#4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for i in range(8):
            s.add(st + i * 0.5, lute(hz(ch[0]) * (1, 2, 1.5, 2)[i % 4], 0.22 if i % 2 == 0 else 0.16), -0.25)
        for p, j in ((0, 3), (1, 4), (2, 3), (3, 2)):
            s.add(st + p, dulcimer(hz(ch[j]) * 2, 0.06), 0.35)
        elf_hits(s, st, ((0, True, 0.42), (1, False, 0.22), (2, True, 0.34), (2.5, True, 0.2), (3, False, 0.24)), 0.055)
        for p in (1.5, 3.75): s.add(st + p, wood(0.16), 0.3)   # 弓の弦
        if b % 2 == 0: s.add(st, make_se.drum(0.9, 55, 0.5, 0.35) * 0.22, 0.0)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.18), -0.1)
        s.add(st, choir(hz(ch[2]), 4.0 * s.beat, 0.045, 'a', 6), 0.35); s.add(st, choir(hz(ch[3]), 4.0 * s.beat, 0.035, 'a', 6), -0.35)
    mel = [(0, 'B4', 1), (1, 'E5', 1), (2, 'F#5', 1.5), (3.5, 'E5', .5), (4, 'D5', 1), (5, 'A4', 1), (6, 'F#4', 2),
           (8, 'G4', 1), (9, 'B4', 1), (10, 'E5', 1), (11, 'G5', 1), (12, 'F#5', 4),
           (16, 'G5', 1.5), (17.5, 'F#5', .5), (18, 'E5', 1), (19, 'B4', 1), (20, 'C#5', 1), (21, 'E5', 1), (22, 'A5', 2),
           (24, 'G5', 1), (25, 'E5', 1), (26, 'C5', 2), (28, 'D#5', 4)]
    for p, nn, l in mel:
        s.add(p, choir(hz(nn) / 2, l * s.beat * 0.95, 0.085, 'o', 6, 0.1), -0.1)
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.11), 0.3)
    L = 8 * 4 * s.beat
    s.add(0, brook(L + 3.0, 0.06, 3.0), -0.45); s.add(0, brook(L + 3.0, 0.05, 3.0), 0.45)
    return s.render(0.3, 2.4)



# ── 2章ステージ4（浅瀬の渡し）のボス「浅瀬の弓長」：試作A「引き絞る弦」を仕上げる ──
ARCHER_A = [('E2', 'B2', 'E3', 'G3', 'B3'), ('E2', 'B2', 'E3', 'G3', 'B3'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('D3', 'A3', 'D4', 'F#4', 'A4'),
            ('E2', 'B2', 'E3', 'G3', 'B3'), ('A2', 'E3', 'A3', 'C4', 'E4'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('B2', 'F#3', 'B3', 'D#4', 'F#4')]
ARCHER_C = [('A2', 'E3', 'A3', 'C4', 'E4'), ('A2', 'E3', 'A3', 'C4', 'E4'), ('F2', 'C3', 'F3', 'A3', 'C4'), ('G2', 'D3', 'G3', 'B3', 'D4'),
            ('A2', 'E3', 'A3', 'C4', 'E4'), ('F2', 'C3', 'F3', 'A3', 'C4'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('B2', 'F#3', 'B3', 'D#4', 'F#4')]
ARCHER_RUNS = [(3, ['E5', 'G5', 'B5', 'E6']), (11, ['B4', 'D5', 'F#5', 'A5']), (19, ['A4', 'C5', 'E5', 'A5']), (27, ['B4', 'D#5', 'F#5', 'B5'])]
ARCHER_MEL = [(4, 'B4', 2), (6, 'E5', 2), (12, 'D5', 1), (13, 'C5', 1), (14, 'B4', 2), (20, 'C5', 2), (22, 'E5', 2), (28, 'D#5', 4)]


def archer_bar(s, st, ch, sec):
    """弓長の1小節：張りつめた弦（ダルシマーの同じ音の16分）・重い太鼓・はじく低い弦・声の和音。17〜24（矢雨）は太鼓が半分の速さで重く、高い音が降る"""
    import make_se
    rain = sec == 2
    if rain:
        notes = [hz(ch[k]) * m for m in (4, 2) for k in (4, 3, 2)]
        for i, f in enumerate(notes + notes[:2]):   # 降る矢
            s.add(st + i * 0.25, dulcimer(f / 2, 0.09 * rng.uniform(0.85, 1.0)), 0.35 - 0.08 * i)
        for i, f in enumerate(notes + notes[:2]):
            s.add(st + 2 + i * 0.25, dulcimer(f / 2, 0.08 * rng.uniform(0.85, 1.0)), -0.3 + 0.08 * i)
        elf_hits(s, st, ((0, True, 0.55), (2, True, 0.42), (3.5, True, 0.26)), 0.09, (0.25, 0.75, 1.25, 1.75, 2.25, 2.75, 3.25, 3.75))
        s.add(st, make_se.drum(0.9, 55, 0.5, 0.35) * 0.36, 0.0)
        for p, m in ((0, 1), (2, 1), (3, 2)):
            s.add(st + p, pizz(hz(ch[0]) * m, 0.42), -0.15)
    else:
        for i in range(16):
            s.add(st + i * 0.25, dulcimer(hz(ch[2]) * 2, (0.08 if i % 4 == 0 else 0.05) * (1.2 if sec == 0 else 1.0) * rng.uniform(0.9, 1.0)), 0.3)
        hits = ((0, True, 0.45), (0.75, True, 0.22), (1.5, True, 0.25), (2, True, 0.38), (3, False, 0.25), (3.5, True, 0.22))
        if sec == 3: hits = hits + ((1, False, 0.18), (2.75, True, 0.18))
        elf_hits(s, st, hits, 0.06)
        s.add(st, make_se.drum(0.9, 55, 0.5, 0.35) * 0.24, 0.0); s.add(st + 2, make_se.drum(0.9, 55, 0.5, 0.35) * 0.16, 0.0)
        for p, m in ((0, 1), (1.5, 1), (2, 2), (3, 1.5)):
            s.add(st + p, pizz(hz(ch[0]) * m, 0.38), -0.15)
    s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.2), -0.1)
    g = {0: 1.4, 1: 1.0, 2: 1.8, 3: 1.3}[sec]
    s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.08 * (sec == 2)), 0.1)
    s.add(st, choir(hz(ch[3]), 4.0 * s.beat, 0.05 * g, 'a', 6), 0.35); s.add(st, choir(hz(ch[4]), 4.0 * s.beat, 0.04 * g, 'a', 6), -0.35)


@song('bgm_boss_ch2_s4')
def bgm_boss_ch2_s4():
    """2章ステージ4（浅瀬の渡し）のボス「浅瀬の弓長」「引き絞る弦」（試作A から）：ミの短調・120・32小節（約1分4秒）で切れ目なくくり返す。河原の流れから登場で2秒かけて切り替わる。
    1〜8 張りつめた弓のように、ダルシマーが同じ音を16分で刻み続け、重い太鼓・弓長の角笛・笛が矢のように駆け上がる・声の旋律 →
    9〜16 エルフの声と笛が続く旋律を歌い、角笛が下で支える → 17〜24 矢雨（ラ短→ファ…）：高い音が左右から降り、太鼓は半分の速さで重く、鳴子が雨のように走る・角笛が長く →
    25〜32 頂点：張りつめた刻みが戻り、太鼓が増え、声・笛・角笛が旋律を一緒に。頭へ"""
    s = Song(120, 32)
    prog = ARCHER_A + ARCHER_A + ARCHER_C + ARCHER_A
    for b, ch in enumerate(prog):
        archer_bar(s, b * 4, ch, b // 8)
    for base in (0, 96):
        for p, nn in ((0, 'E3'), (8, 'E3'), (16, 'C3'), (24, 'B2')):   # 弓長の角笛
            s.add(base + p, low_horn(hz(nn), 3 * s.beat, 0.16), -0.4)
        for p, notes in ARCHER_RUNS:   # 矢のように駆け上がる笛
            for i, nn in enumerate(notes): s.add(base + p + i * 0.25, flute(hz(nn), 0.25 * s.beat * (3 if i == 3 else 0.9), 0.1), 0.3)
    for p, nn, l in ARCHER_MEL:
        s.add(p, choir(hz(nn), l * s.beat * 0.95, 0.13, 'o', 6, 0.12), 0.1)
    mel2 = [(0, 'E5', 1.5), (1.5, 'D5', .5), (2, 'B4', 1), (3, 'G4', 1), (4, 'A4', 1.5), (5.5, 'B4', .5), (6, 'E4', 2),
            (8, 'C5', 1.5), (9.5, 'B4', .5), (10, 'A4', 1), (11, 'E5', 1), (12, 'F#5', 4),
            (16, 'G5', 1.5), (17.5, 'F#5', .5), (18, 'E5', 1), (19, 'B4', 1), (20, 'C5', 1), (21, 'E5', 1), (22, 'A5', 2),
            (24, 'G5', 1), (25, 'E5', 1), (26, 'C5', 2), (28, 'B4', 2), (30, 'D#5', 2)]
    for p, nn, l in mel2:   # 9〜16：声と笛
        s.add(32 + p, choir(hz(nn) / 2, l * s.beat * 0.95, 0.1, 'o', 6, 0.1), -0.1)
        s.add(32 + p, flute(hz(nn), l * s.beat * 0.92, 0.11), 0.3)
    for p, nn in ((0, 'E3'), (16, 'C3')):
        s.add(32 + p, low_horn(hz(nn), 14 * s.beat, 0.1), -0.4)
    for p, nn in ((0, 'A2'), (8, 'F2'), (16, 'A2'), (24, 'C3')):   # 17〜24：角笛が長く
        s.add(64 + p, low_horn(hz(nn), 7 * s.beat, 0.22), -0.3)
    rainmel = [(0, 'E5', 4), (4, 'C5', 4), (8, 'D5', 4), (12, 'B4', 4), (16, 'E5', 4), (20, 'F5', 4), (24, 'E5', 4), (28, 'D#5', 4)]
    for p, nn, l in rainmel:
        s.add(64 + p, choir(hz(nn), l * s.beat * 0.95, 0.13, 'a', 6, 0.3), 0.15)
    for p, nn, l in mel2:   # 25〜32：声・笛・角笛が一緒に
        s.add(96 + p, choir(hz(nn) / 2, l * s.beat * 0.95, 0.1, 'o', 6, 0.1), -0.1)
        s.add(96 + p, flute(hz(nn), l * s.beat * 0.92, 0.12), 0.3)
        s.add(96 + p, low_horn(hz(nn) / 2, l * s.beat * 0.95, 0.13), -0.25)
    return s.render(0.32, 2.6)



# ── 2章ステージ8（樹上の里）のボス「守り人」（大樹薙ぎの大剣）と「樹の巫女」（朝露の祈り＝結界）の試作 ──
# 梢の暮らし（レの長調・4拍子・104）から登場で切り替わる。調は近く、リズムははっきり変える（2026-11-09 の方針）
@song('sketch_ch2_guard_a')
def sketch_ch2_guard_a():
    """A 大樹の守り人：重い6拍子（1拍目と4拍目に大太鼓）。大剣を振るような低い角笛のうねり、低いエルフの声、リュートの低い刻み、巫女の声が上で細く祈る（レの短調・8分＝210）"""
    import make_se
    s = Song(210, 8, beats=12)   # 12/8：1小節に8分12個（4つの大きな拍）
    prog = [('D3', 'A3', 'D4', 'F4', 'A4'), ('Bb2', 'F3', 'Bb3', 'D4', 'F4'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('A2', 'E3', 'A3', 'C#4', 'E4'),
            ('D3', 'A3', 'D4', 'F4', 'A4'), ('G2', 'D3', 'G3', 'Bb3', 'D4'), ('Bb2', 'F3', 'Bb3', 'D4', 'F4'), ('A2', 'E3', 'A3', 'C#4', 'E4')]
    for b, ch in enumerate(prog):
        st = b * 12
        for p in (0, 6):
            s.add(st + p, make_se.drum(0.9, 55, 0.5, 0.35) * 0.3, 0.0)
        elf_hits(s, st, ((0, True, 0.5), (3, True, 0.3), (5, True, 0.22), (6, True, 0.45), (9, True, 0.3), (10, False, 0.2), (11, True, 0.25)), 0.06, (1, 2, 4, 7, 8, 10))
        for i in range(12):
            if i % 3 != 1: s.add(st + i, lute(hz(ch[0]) * (1, 1, 2)[i % 3], 0.2 if i % 3 == 0 else 0.13), -0.25)
        s.add(st, cello(hz(ch[0]), 12 * s.beat, 0.2), -0.1)
        s.add(st, choir(hz(ch[1]), 12 * s.beat, 0.06, 'o', 6), -0.3); s.add(st, choir(hz(ch[2]), 12 * s.beat, 0.05, 'o', 6), 0.3)
    sweep = [(0, 'D3', 6), (6, 'F3', 3), (9, 'E3', 3), (12, 'D3', 6), (18, 'Bb2', 6), (24, 'C3', 6), (30, 'E3', 6), (36, 'A2', 12),
             (48, 'D3', 6), (54, 'F3', 3), (57, 'G3', 3), (60, 'A3', 6), (66, 'G3', 6), (72, 'F3', 6), (78, 'D3', 6), (84, 'E3', 6), (90, 'C#3', 6)]
    for p, nn, l in sweep:   # 大剣のうねり（角笛）
        s.add(p, low_horn(hz(nn), l * s.beat * 0.95, 0.2), -0.2)
    for b in (2, 6):   # 大剣を振る風
        s.add(b * 12 + 9, wind(0.8, 0.12), 0.5)
    pray = [(0, 'A5', 12), (12, 'F5', 12), (24, 'G5', 12), (36, 'E5', 12), (48, 'A5', 12), (60, 'Bb5', 12), (72, 'A5', 12), (84, 'C#6', 12)]
    for p, nn, l in pray:   # 巫女の祈り（高い声）
        s.add(p, choir(hz(nn), l * s.beat * 0.95, 0.045, 'a', 3, 0.6), 0.4)
    return s.render(0.34, 2.8)


@song('sketch_ch2_guard_b')
def sketch_ch2_guard_b():
    """B 巫女の結界：巫女の声が同じ祈りの節をくり返し、ダルシマーと水晶の鐘が結界のように光る。太鼓は裏拍を強く打つ速い4拍子、守り人の低い角笛と声が重く応える（シの短調・126）"""
    import make_se
    s = Song(126, 8)
    prog = [('B2', 'F#3', 'B3', 'D4', 'F#4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C#4', 'E4'), ('F#2', 'C#3', 'F#3', 'A#3', 'C#4'),
            ('B2', 'F#3', 'B3', 'D4', 'F#4'), ('E2', 'B2', 'E3', 'G3', 'B3'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('F#2', 'C#3', 'F#3', 'A#3', 'C#4')]
    chant = ['F#5', 'E5', 'D5', 'E5', 'F#5', 'A5', 'F#5', 'E5']
    for b, ch in enumerate(prog):
        st = b * 4
        for i, nn in enumerate(chant):   # 巫女の祈りの節（くり返し）
            s.add(st + i * 0.5, choir(hz(nn), 0.5 * s.beat, 0.05, 'a', 3, 0.04), 0.35)
        for i, k in enumerate((2, 4, 3, 4, 2, 4, 3, 4)):
            s.add(st + i * 0.5, dulcimer(hz(ch[k]) * 2, 0.06), -0.35)
        elf_hits(s, st, ((0, True, 0.45), (0.5, False, 0.25), (1.5, False, 0.28), (2, True, 0.35), (2.5, False, 0.25), (3.5, False, 0.3), (3.75, True, 0.2)), 0.06, (0.25, 1.25, 2.25, 3.25))
        s.add(st, make_se.drum(0.9, 55, 0.5, 0.35) * 0.22, 0.0)
        for p in (0, 1.5, 3):
            s.add(st + p, pizz(hz(ch[0]), 0.4), -0.15)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.2), -0.1)
        s.add(st, bell(hz(ch[4]) * 2, 3.0, 0.035), rng.uniform(-0.6, 0.6))
    answer = [(2, 'B2', 2), (6, 'D3', 2), (10, 'E3', 2), (14, 'C#3', 2), (18, 'B2', 2), (22, 'G2', 2), (26, 'D3', 2), (30, 'F#2', 2)]
    for p, nn, l in answer:   # 守り人が重く応える
        s.add(p, low_horn(hz(nn), l * s.beat * 0.95, 0.2), -0.2)
        s.add(p, choir(hz(nn) * 2, l * s.beat * 0.95, 0.07, 'o', 6, 0.1), -0.1)
    mel = [(0, 'B4', 2), (2, 'D5', 2), (4, 'C#5', 2), (6, 'A4', 2), (8, 'B4', 1), (9, 'C#5', 1), (10, 'D5', 1), (11, 'E5', 1), (12, 'C#5', 4),
           (16, 'D5', 2), (18, 'B4', 2), (20, 'E5', 2), (22, 'G5', 2), (24, 'F#5', 2), (26, 'D5', 2), (28, 'C#5', 2), (30, 'A#4', 2)]
    for p, nn, l in mel:
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.1), 0.15)
    return s.render(0.34, 2.8)


@song('sketch_ch2_guard_c')
def sketch_ch2_guard_c():
    """C 守り人と巫女：二人の旋律がかけ合う。太鼓は「3・3・2」でつんのめる速い刻み。守り人は低い角笛と声で太く、巫女は笛と高い声で細く、最後は二人が重なる。リュートとダルシマーの刻み（レのドリア・132）"""
    import make_se
    s = Song(132, 8)
    prog = [('D3', 'A3', 'D4', 'F4', 'A4'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('Bb2', 'F3', 'Bb3', 'D4', 'F4'), ('C3', 'G3', 'C4', 'E4', 'G4'),
            ('D3', 'A3', 'D4', 'F4', 'A4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('Bb2', 'F3', 'Bb3', 'D4', 'F4'), ('A2', 'E3', 'A3', 'C#4', 'E4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for p, v in ((0, 0.48), (1.5, 0.36), (3, 0.4)):   # 3・3・2
            s.add(st + p, finger_drum(v), 0.0)
        for p in (0.5, 1, 2, 2.5, 3.5): s.add(st + p, finger_drum(0.16), 0.15)
        for p in (0.25, 0.75, 1.25, 1.75, 2.25, 2.75, 3.25, 3.75): s.add(st + p, shaker(0.05), 0.4)
        s.add(st, make_se.drum(0.9, 55, 0.5, 0.35) * 0.24, 0.0); s.add(st + 1.5, make_se.drum(0.9, 55, 0.5, 0.35) * 0.14, 0.0)
        for p, m in ((0, 1), (1.5, 1), (3, 2)):
            s.add(st + p, lute(hz(ch[0]) * m, 0.24), -0.25)
        for i in range(8):
            s.add(st + i * 0.5, dulcimer(hz(ch[(3, 4)[i % 2]]) * 2, 0.05), 0.35)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.2), -0.1)
        s.add(st, choir(hz(ch[2]), 4.0 * s.beat, 0.04, 'a', 6), 0.3)
    guard = [(0, 'D4', 1.5), (1.5, 'F4', 1.5), (3, 'E4', 1), (4, 'C4', 2), (6, 'G3', 2), (16, 'D4', 1.5), (17.5, 'F4', 1.5), (19, 'G4', 1), (20, 'D4', 2), (22, 'B3', 2)]
    for p, nn, l in guard:   # 守り人（太く）
        s.add(p, low_horn(hz(nn) / 2, l * s.beat * 0.95, 0.2), -0.25)
        s.add(p, choir(hz(nn) / 2, l * s.beat * 0.95, 0.08, 'o', 6, 0.08), -0.15)
    maiden = [(8, 'A5', 1), (9, 'G5', 1), (10, 'F5', 1), (11, 'G5', 1), (12, 'E5', 4), (24, 'F5', 1), (25, 'G5', 1), (26, 'A5', 2), (28, 'C#6', 2), (30, 'E5', 2)]
    for p, nn, l in maiden:   # 巫女（細く）
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.11), 0.35)
        s.add(p, choir(hz(nn) / 2, l * s.beat * 0.95, 0.05, 'a', 3, 0.1), 0.25)
    for p, nn, l in ((28, 'A3', 4),):   # 最後は重なる
        s.add(p, low_horn(hz(nn) / 2, l * s.beat * 0.95, 0.18), -0.25)
    return s.render(0.32, 2.6)



# ── 2章ステージ8（樹上の里）のボス「守り人」と「樹の巫女」：試作B「巫女の結界」を仕上げる ──
SHRINE_A = [('B2', 'F#3', 'B3', 'D4', 'F#4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C#4', 'E4'), ('F#2', 'C#3', 'F#3', 'A#3', 'C#4'),
            ('B2', 'F#3', 'B3', 'D4', 'F#4'), ('E2', 'B2', 'E3', 'G3', 'B3'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('F#2', 'C#3', 'F#3', 'A#3', 'C#4')]
SHRINE_C = [('G2', 'D3', 'G3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C#4', 'E4'), ('F#2', 'C#3', 'F#3', 'A3', 'C#4'), ('B2', 'F#3', 'B3', 'D4', 'F#4'),
            ('E2', 'B2', 'E3', 'G3', 'B3'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C#4', 'E4'), ('F#2', 'C#3', 'F#3', 'A#3', 'C#4')]
SHRINE_CHANT = ['F#5', 'E5', 'D5', 'E5', 'F#5', 'A5', 'F#5', 'E5']
SHRINE_CHANT_C = ['D5', 'E5', 'F#5', 'A5', 'B5', 'A5', 'F#5', 'E5']
SHRINE_ANSWER = [(2, 'B2', 2), (6, 'D3', 2), (10, 'E3', 2), (14, 'C#3', 2), (18, 'B2', 2), (22, 'G2', 2), (26, 'D3', 2), (30, 'F#2', 2)]
SHRINE_MEL = [(0, 'B4', 2), (2, 'D5', 2), (4, 'C#5', 2), (6, 'A4', 2), (8, 'B4', 1), (9, 'C#5', 1), (10, 'D5', 1), (11, 'E5', 1), (12, 'C#5', 4),
              (16, 'D5', 2), (18, 'B4', 2), (20, 'E5', 2), (22, 'G5', 2), (24, 'F#5', 2), (26, 'D5', 2), (28, 'C#5', 2), (30, 'A#4', 2)]


@song('bgm_boss_ch2_s8')
def bgm_boss_ch2_s8():
    """2章ステージ8（樹上の里）のボス「守り人」と「樹の巫女」「巫女の結界」（試作B から）：シの短調・126・32小節（約1分1秒）で切れ目なくくり返す。梢の暮らしから登場で2秒かけて切り替わる。
    1〜8 巫女の声が祈りの節をくり返し、ダルシマーと水晶の鐘が結界のように光る・裏拍を強く打つ速い太鼓・守り人の角笛と声が重く応える・笛の旋律 →
    9〜16 守り人の番：大剣のように角笛が旋律を太く吹き、大太鼓が毎拍・祈りの節は小さく続く →
    17〜24 朝露の祈り（ソ→ラ→ファ#短…）：祈りの節が高く変わり、鐘が増え、太鼓は半分の速さ・エルフの声の和音が大きく広がる →
    25〜32 頂点：祈りの節・守り人の応え・笛の旋律・角笛が全部重なる。頭へ"""
    import make_se
    s = Song(126, 32)
    prog = SHRINE_A + SHRINE_A + SHRINE_C + SHRINE_A
    for b, ch in enumerate(prog):
        st = b * 4; sec = b // 8
        chant = SHRINE_CHANT_C if sec == 2 else SHRINE_CHANT
        cv = {0: 0.06, 1: 0.035, 2: 0.08, 3: 0.06}[sec]
        for i, nn in enumerate(chant):   # 巫女の祈りの節
            s.add(st + i * 0.5, choir(hz(nn), 0.5 * s.beat, cv, 'a', 3, 0.04), 0.35)
        for i, k in enumerate((2, 4, 3, 4, 2, 4, 3, 4)):
            s.add(st + i * 0.5, dulcimer(hz(ch[k]) * 2, 0.065), -0.35)
        if sec == 2:   # 太鼓は半分の速さ、声の和音が広がる
            elf_hits(s, st, ((0, True, 0.5), (2, True, 0.36)), 0.05, (1, 3))
            s.add(st, make_se.drum(0.9, 55, 0.5, 0.35) * 0.34, 0.0)
            for p in (0, 2): s.add(st + p, pizz(hz(ch[0]), 0.4), -0.15)
            for k, pan in ((1, -0.4), (2, 0.4), (3, -0.2)):
                s.add(st, choir(hz(ch[k]), 4.0 * s.beat, 0.08, 'o', 6, 0.5), pan)
            for i in range(4): s.add(st + i + 0.5, bell(hz(ch[(2, 3, 4, 3)[i]]) * 2, 3.0, 0.03), rng.uniform(-0.6, 0.6))
        else:
            hits = ((0, True, 0.45), (0.5, False, 0.25), (1.5, False, 0.28), (2, True, 0.35), (2.5, False, 0.25), (3.5, False, 0.3), (3.75, True, 0.2))
            if sec in (1, 3): hits = hits + ((1, True, 0.3), (3, True, 0.3))
            elf_hits(s, st, hits, 0.06, (0.25, 1.25, 2.25, 3.25))
            s.add(st, make_se.drum(0.9, 55, 0.5, 0.35) * 0.24, 0.0)
            if sec == 1:
                for p in (1, 2, 3): s.add(st + p, make_se.drum(0.9, 55, 0.5, 0.35) * 0.16, 0.0)
            for p in (0, 1.5, 3):
                s.add(st + p, pizz(hz(ch[0]), 0.4), -0.15)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.2), -0.1)
        s.add(st, bell(hz(ch[4]) * 2, 3.0, 0.035), rng.uniform(-0.6, 0.6))
    for base in (0, 96):   # 守り人が重く応える
        for p, nn, l in SHRINE_ANSWER:
            s.add(base + p, low_horn(hz(nn), l * s.beat * 0.95, 0.2), -0.2)
            s.add(base + p, choir(hz(nn) * 2, l * s.beat * 0.95, 0.07, 'o', 6, 0.1), -0.1)
        for p, nn, l in SHRINE_MEL:
            s.add(base + p, flute(hz(nn), l * s.beat * 0.92, 0.1 if base == 0 else 0.11), 0.15)
    guard = [(0, 'B3', 1.5), (1.5, 'D4', .5), (2, 'C#4', 2), (4, 'A3', 2), (6, 'F#3', 2), (8, 'G3', 1.5), (9.5, 'A3', .5), (10, 'B3', 2), (12, 'F#3', 4),
             (16, 'B3', 1.5), (17.5, 'D4', .5), (18, 'E4', 2), (20, 'D4', 1), (21, 'C#4', 1), (22, 'B3', 2), (24, 'G3', 2), (26, 'A3', 2), (28, 'A#3', 4)]
    for p, nn, l in guard:   # 9〜16：守り人の番
        s.add(32 + p, low_horn(hz(nn) / 2, l * s.beat * 0.95, 0.26), -0.15)
        s.add(32 + p, choir(hz(nn), l * s.beat * 0.95, 0.09, 'o', 6, 0.08), 0.0)
    for p, nn, l in [(0, 'F#5', 4), (4, 'E5', 4), (8, 'C#5', 4), (12, 'D5', 4), (16, 'B4', 4), (20, 'D5', 4), (24, 'E5', 4), (28, 'C#5', 4)]:   # 17〜24：笛が高く伸ばす
        s.add(64 + p, flute(hz(nn), l * s.beat * 0.92, 0.09), 0.2)
    for p, nn in ((0, 'G2'), (16, 'E2')):
        s.add(64 + p, low_horn(hz(nn), 14 * s.beat, 0.2), -0.3)
    for p, nn, l in guard:   # 25〜32：守り人の旋律も重なる
        s.add(96 + p, low_horn(hz(nn) / 2, l * s.beat * 0.95, 0.15), -0.25)
    return s.render(0.34, 2.8)



# ── 2章ステージ12（世界樹）のボス「エルフの王子の分身」の試作：曙光の王弓で戦い、HP が減ると対の近衛剣の分身を呼ぶ。章の最後のボス ──
# 世界樹の威容（シの短調・3拍子・108）から登場で切り替わる。3案とも「森の舞」の旋律の頭を使い、リズムは4拍子や速い6拍子に変える
PRINCE_HEAD = [(0, 'F#5', 1), (1, 'E5', .5), (1.5, 'D5', .5), (2, 'B4', 1), (3, 'A4', 1), (4, 'D5', 1), (5, 'C#5', 3)]   # 森の舞の頭を4拍子に


@song('sketch_ch2_prince_a')
def sketch_ch2_prince_a():
    """A 曙光の王子：王家の誇り。低い角笛が2本で森の舞の頭をファンファーレのように吹き、エルフの声の大きな和音・ダルシマーの16分・走る太鼓。最後は夜明けのように明るい和音へ（シの短調→ニの長調・138）"""
    import make_se
    s = Song(138, 8)
    prog = [('B2', 'F#3', 'B3', 'D4', 'F#4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('E2', 'B2', 'E3', 'G3', 'B3'), ('F#2', 'C#3', 'F#3', 'A#3', 'C#4'),
            ('B2', 'F#3', 'B3', 'D4', 'F#4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C#4', 'E4'), ('D3', 'A3', 'D4', 'F#4', 'A4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for i in range(16):
            s.add(st + i * 0.25, dulcimer(hz(ch[(2, 3, 4, 3)[i % 4]]) * 2, (0.07 if i % 2 == 0 else 0.05) * rng.uniform(0.85, 1.0)), 0.3)
        elf_hits(s, st, ((0, True, 0.5), (0.5, True, 0.22), (1, False, 0.28), (2, True, 0.4), (2.5, True, 0.22), (3, False, 0.3), (3.5, False, 0.2), (3.75, True, 0.2)), 0.07)
        s.add(st, make_se.drum(0.9, 55, 0.5, 0.35) * 0.28, 0.0); s.add(st + 2, make_se.drum(0.9, 55, 0.5, 0.35) * 0.18, 0.0)
        for p, m in ((0, 1), (1, 2), (2, 1), (3, 2)):
            s.add(st + p, pizz(hz(ch[0]) * m, 0.38), -0.15)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.2), -0.1)
        for k, pan, v in ((1, -0.4, 0.05), (2, 0.4, 0.06), (3, -0.2, 0.05), (4, 0.2, 0.04)):
            s.add(st, choir(hz(ch[k]), 4.0 * s.beat, v, 'a', 6), pan)
    for base in (0, 16):   # 2本の角笛のファンファーレ（3度で重ねる）
        for p, nn, l in PRINCE_HEAD:
            s.add(base + p, low_horn(hz(nn) / 2, l * s.beat * 0.95, 0.2), -0.25)
            s.add(base + p, low_horn(hz(nn) / 2 * 2 ** (-3 / 12) if nn != 'C#5' else hz('A#4') / 2, l * s.beat * 0.95, 0.15), 0.25)
    ans = [(8, 'D5', 1), (9, 'E5', 1), (10, 'F#5', 1), (11, 'G5', 1), (12, 'F#5', 4), (24, 'G5', 1), (25, 'F#5', 1), (26, 'E5', 1), (27, 'C#5', 1), (28, 'D5', 4)]
    for p, nn, l in ans:   # 声と笛が答える（最後はニの長調の明るい和音へ）
        s.add(p, choir(hz(nn) / 2, l * s.beat * 0.95, 0.09, 'o', 6, 0.08), 0.0)
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.11), 0.35)
    return s.render(0.34, 2.8)


@song('sketch_ch2_prince_b')
def sketch_ch2_prince_b():
    """B 幻の分身：王子の旋律を、少し遅れて反対側からもう一人がなぞる（分身）。浮かぶ響きのエルフの声・水晶の鐘・リュートの速い刻み・太鼓は3拍ずつずれるように（シの短調にリディアの響きを混ぜる・132）"""
    import make_se
    s = Song(132, 8)
    prog = [('B2', 'F#3', 'B3', 'D4', 'F#4'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('B2', 'F#3', 'B3', 'D4', 'F#4'), ('A2', 'E3', 'A3', 'C#4', 'E4'),
            ('G2', 'D3', 'G3', 'B3', 'D4'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('E2', 'B2', 'E3', 'G3', 'B3'), ('F#2', 'C#3', 'F#3', 'A#3', 'C#4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for i in range(8):
            s.add(st + i * 0.5, lute(hz(ch[(0, 2, 1, 2)[i % 4]]) * 2, 0.2 if i % 2 == 0 else 0.14), -0.25)
        for p in (0, 0.75, 1.5, 2.25, 3):   # 3つずつずれる太鼓
            s.add(st + p, finger_drum(0.42 if p == 0 else 0.26), 0.0)
        for p in (1, 2, 3.5): s.add(st + p, finger_drum(0.15), 0.15)
        for p in (0.25, 0.5, 1.25, 1.75, 2.5, 2.75, 3.25, 3.75): s.add(st + p, shaker(0.05), 0.4)
        s.add(st, make_se.drum(0.9, 55, 0.5, 0.35) * 0.26, 0.0)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.2), -0.1)
        s.add(st, choir(hz(ch[3]), 4.0 * s.beat, 0.05, 'o', 6), 0.35); s.add(st, choir(hz(ch[4]), 4.0 * s.beat, 0.04, 'o', 6), -0.35)
        s.add(st + 2, bell(hz(ch[4]) * 2, 3.0, 0.035), rng.uniform(-0.6, 0.6))
    mel = PRINCE_HEAD + [(8, 'B4', 1), (9, 'C5', 1), (10, 'E5', 1), (11, 'G5', 1), (12, 'F#5', 4)] + \
          [(16 + p, nn, l) for p, nn, l in PRINCE_HEAD] + [(24, 'E5', 1), (25, 'G5', 1), (26, 'F#5', 1), (27, 'E5', 1), (28, 'C#5', 2), (30, 'A#4', 2)]
    for p, nn, l in mel:
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.12), -0.4)   # 王子
        s.add(p, choir(hz(nn) / 2, l * s.beat * 0.95, 0.06, 'a', 4, 0.08), -0.3)
        s.add(p + 0.75, dulcimer(hz(nn), 0.1), 0.5)   # 分身が遅れてなぞる
        s.add(p + 0.75, choir(hz(nn) / 2, l * s.beat * 0.95, 0.04, 'o', 4, 0.08), 0.45)
    return s.render(0.38, 3.0)


@song('sketch_ch2_prince_c')
def sketch_ch2_prince_c():
    """C 対の近衛剣：二本の剣が交わるような速い6拍子（駆ける）。ダルシマーとリュートが打ち合うように交互に刻み、拍子木が剣の音。角笛とエルフの声が森の舞の頭を激しく（シの短調・8分＝300）"""
    import make_se
    s = Song(300, 8, beats=12)   # 12/8：1小節に8分12個
    prog = [('B2', 'F#3', 'B3', 'D4', 'F#4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('E2', 'B2', 'E3', 'G3', 'B3'), ('F#2', 'C#3', 'F#3', 'A#3', 'C#4'),
            ('B2', 'F#3', 'B3', 'D4', 'F#4'), ('D3', 'A3', 'D4', 'F#4', 'A4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('F#2', 'C#3', 'F#3', 'A#3', 'C#4')]
    for b, ch in enumerate(prog):
        st = b * 12
        for i in range(12):   # 打ち合う刻み（ダルシマーとリュートが交互）
            if i % 2 == 0: s.add(st + i, dulcimer(hz(ch[(2, 3, 4)[i % 3]]) * 2, 0.07), 0.35)
            else: s.add(st + i, lute(hz(ch[(2, 3, 4)[i % 3]]), 0.17), -0.35)
        elf_hits(s, st, ((0, True, 0.5), (2, True, 0.25), (3, True, 0.38), (5, False, 0.22), (6, True, 0.45), (8, True, 0.25), (9, True, 0.38), (11, False, 0.25)), 0.06, (1, 4, 7, 10))
        for p in (0, 6): s.add(st + p, make_se.drum(0.9, 55, 0.5, 0.35) * 0.26, 0.0)
        for p in (5, 11): s.add(st + p, wood(0.18), 0.4)   # 剣の音
        for p in (0, 3, 6, 9): s.add(st + p, pizz(hz(ch[0]), 0.38), -0.15)
        s.add(st, cello(hz(ch[0]), 12 * s.beat, 0.2), -0.1)
        s.add(st, choir(hz(ch[2]), 12 * s.beat, 0.05, 'a', 6), 0.3); s.add(st, choir(hz(ch[3]), 12 * s.beat, 0.04, 'a', 6), -0.3)
    head = [(0, 'F#5', 3), (3, 'E5', 1.5), (4.5, 'D5', 1.5), (6, 'B4', 3), (9, 'A4', 3), (12, 'D5', 3), (15, 'C#5', 9)]
    for base in (0, 48):
        for p, nn, l in head:
            s.add(base + p, low_horn(hz(nn) / 2, l * s.beat * 0.95, 0.2), -0.2)
            s.add(base + p, choir(hz(nn) / 2, l * s.beat * 0.95, 0.08, 'o', 6, 0.06), 0.1)
    run = [(24, 'B4', 3), (27, 'D5', 3), (30, 'F#5', 3), (33, 'G5', 3), (36, 'F#5', 6), (42, 'E5', 6), (72, 'G5', 3), (75, 'F#5', 3), (78, 'E5', 3), (81, 'D5', 3), (84, 'C#5', 6), (90, 'A#4', 6)]
    for p, nn, l in run:
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.11), 0.3)
    return s.render(0.32, 2.6)



# ── 2章ステージ12（世界樹）のボス「エルフの王子の分身」：試作C「対の近衛剣」を仕上げる ──
PRINCE_A = [('B2', 'F#3', 'B3', 'D4', 'F#4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('E2', 'B2', 'E3', 'G3', 'B3'), ('F#2', 'C#3', 'F#3', 'A#3', 'C#4'),
            ('B2', 'F#3', 'B3', 'D4', 'F#4'), ('D3', 'A3', 'D4', 'F#4', 'A4'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('F#2', 'C#3', 'F#3', 'A#3', 'C#4')]
PRINCE_C = [('G2', 'D3', 'G3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C#4', 'E4'), ('D3', 'A3', 'D4', 'F#4', 'A4'), ('B2', 'F#3', 'B3', 'D4', 'F#4'),
            ('E2', 'B2', 'E3', 'G3', 'B3'), ('G2', 'D3', 'G3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C#4', 'E4'), ('F#2', 'C#3', 'F#3', 'A#3', 'C#4')]
PRINCE_HEAD6 = [(0, 'F#5', 3), (3, 'E5', 1.5), (4.5, 'D5', 1.5), (6, 'B4', 3), (9, 'A4', 3), (12, 'D5', 3), (15, 'C#5', 9)]
PRINCE_RUN = [(24, 'B4', 3), (27, 'D5', 3), (30, 'F#5', 3), (33, 'G5', 3), (36, 'F#5', 6), (42, 'E5', 6), (72, 'G5', 3), (75, 'F#5', 3), (78, 'E5', 3), (81, 'D5', 3), (84, 'C#5', 6), (90, 'A#4', 6)]


def prince_bar(s, st, ch, sec):
    """王子の分身の1小節（12/8）：ダルシマーとリュートが打ち合う刻み・駆ける太鼓・剣の音。17〜24（曙光）は刻みがきらめきだけになり太鼓は大きな拍だけ"""
    import make_se
    dawn = sec == 2
    for i in range(12):
        if dawn:
            if i % 3 == 0: s.add(st + i, dulcimer(hz(ch[(2, 3, 4, 3)[i // 3]]) * 2, 0.11), 0.35)
        elif i % 2 == 0: s.add(st + i, dulcimer(hz(ch[(2, 3, 4)[i % 3]]) * 2, 0.07), 0.35)
        else: s.add(st + i, lute(hz(ch[(2, 3, 4)[i % 3]]), 0.17), -0.35)
    if dawn:
        elf_hits(s, st, ((0, True, 0.55), (6, True, 0.45), (9, True, 0.25)), 0.05, (3, 9))
        s.add(st, make_se.drum(0.9, 55, 0.5, 0.35) * 0.4, 0.0); s.add(st + 6, make_se.drum(0.9, 55, 0.5, 0.35) * 0.25, 0.0)
        for p in (0, 3, 6, 9): s.add(st + p, pizz(hz(ch[0]), 0.42), -0.15)
    else:
        hits = ((0, True, 0.5), (2, True, 0.25), (3, True, 0.38), (5, False, 0.22), (6, True, 0.45), (8, True, 0.25), (9, True, 0.38), (11, False, 0.25))
        if sec in (1, 3): hits = hits + ((1, True, 0.18), (4, True, 0.2), (7, True, 0.18), (10, True, 0.2))
        elf_hits(s, st, hits, 0.06, (1, 4, 7, 10))
        for p in (0, 6): s.add(st + p, make_se.drum(0.9, 55, 0.5, 0.35) * 0.26, 0.0)
        for p in ((5, 11) if sec == 0 else (2, 5, 8, 11)): s.add(st + p, wood(0.18), 0.4 if p % 2 else -0.4)   # 剣の音（分身が出ると増える）
        for p in (0, 3, 6, 9): s.add(st + p, pizz(hz(ch[0]), 0.38), -0.15)
    s.add(st, cello(hz(ch[0]), 12 * s.beat, 0.2), -0.1)
    g = {0: 1.4, 1: 1.0, 2: 2.4, 3: 0.9}[sec]
    s.add(st, choir(hz(ch[2]), 12 * s.beat, 0.05 * g, 'a', 6), 0.3); s.add(st, choir(hz(ch[3]), 12 * s.beat, 0.04 * g, 'a', 6), -0.3)
    if dawn: s.add(st, choir(hz(ch[4]), 12 * s.beat, 0.07, 'a', 6), 0.0)


@song('bgm_boss_ch2_s12')
def bgm_boss_ch2_s12():
    """2章ステージ12（世界樹）のボス「エルフの王子の分身」「対の近衛剣」（試作C から）：シの短調・駆ける速い6拍子（12/8・8分＝300）・32小節（約1分17秒）で切れ目なくくり返す。世界樹の威容から登場で2秒かけて切り替わる。
    1〜8 ダルシマーとリュートが打ち合うように交互に刻み、拍子木が剣の音・角笛とエルフの声が森の舞の頭を激しく・笛が駆ける →
    9〜16 対の近衛剣の分身：剣の音が増え、笛とダルシマーが3度で並んで（二本の剣）新しい旋律 →
    17〜24 曙光の王弓（ソ→ラ→レ…）：刻みがきらめきだけになり、太鼓は大きな拍だけ・声の和音が大きく、角笛が夜明けのように長い旋律 →
    25〜32 頂点：打ち合う刻みと剣の音が戻り、角笛・声・笛が森の舞の頭を全部で。頭へ"""
    s = Song(300, 32, beats=12)
    prog = PRINCE_A + PRINCE_A + PRINCE_C + PRINCE_A
    for b, ch in enumerate(prog):
        prince_bar(s, b * 12, ch, b // 8)
    for base in (0, 48, 288, 336):   # 森の舞の頭（1〜8・25〜32）
        for p, nn, l in PRINCE_HEAD6:
            s.add(base + p, low_horn(hz(nn) / 2, l * s.beat * 0.95, 0.26 if base < 96 else 0.18), -0.2)
            s.add(base + p, choir(hz(nn) / 2, l * s.beat * 0.95, 0.12 if base < 96 else 0.085, 'o', 6, 0.06), 0.1)
    for base in (0, 288):
        for p, nn, l in PRINCE_RUN:
            s.add(base + p, flute(hz(nn), l * s.beat * 0.92, 0.11 if base == 0 else 0.12), 0.3)
    twin = [(0, 'D5', 3), (3, 'F#5', 3), (6, 'E5', 6), (12, 'C#5', 3), (15, 'E5', 3), (18, 'D5', 6), (24, 'B4', 3), (27, 'D5', 3), (30, 'G5', 6), (36, 'F#5', 6), (42, 'A#4', 6),
            (48, 'D5', 3), (51, 'F#5', 3), (54, 'B5', 6), (60, 'A5', 3), (63, 'G5', 3), (66, 'F#5', 6), (72, 'E5', 3), (75, 'G5', 3), (78, 'F#5', 6), (84, 'E5', 6), (90, 'C#5', 6)]
    third = {'D5': 'B4', 'F#5': 'D5', 'E5': 'C#5', 'C#5': 'A#4', 'B4': 'G4', 'G5': 'E5', 'A#4': 'F#4', 'B5': 'G5', 'A5': 'F#5'}
    for p, nn, l in twin:   # 9〜16：二本の剣（3度で並ぶ）
        s.add(96 + p, flute(hz(nn), l * s.beat * 0.92, 0.11), 0.35)
        s.add(96 + p, dulcimer(hz(third[nn]), 0.09), -0.35)
        s.add(96 + p, choir(hz(third[nn]) / 2, l * s.beat * 0.95, 0.06, 'a', 4, 0.06), -0.2)
    dawn = [(0, 'D4', 12), (12, 'E4', 12), (24, 'F#4', 12), (36, 'D4', 12), (48, 'B3', 12), (60, 'D4', 12), (72, 'E4', 12), (84, 'C#4', 12)]
    for p, nn, l in dawn:   # 17〜24：夜明けの長い旋律（角笛）
        s.add(192 + p, low_horn(hz(nn), l * s.beat * 0.95, 0.3), -0.15)
        s.add(192 + p, low_horn(hz(nn) / 2, l * s.beat * 0.95, 0.16), 0.15)
    for p, nn, l in [(6, 'A5', 6), (18, 'C#6', 6), (30, 'A5', 6), (42, 'F#5', 6), (54, 'F#5', 6), (66, 'A5', 6), (78, 'G5', 6), (90, 'E5', 6)]:
        s.add(192 + p, flute(hz(nn), l * s.beat * 0.92, 0.08), 0.35)
    return s.render(0.32, 2.6)



# ━━━━━━━━━━ 3章「ドワーフの鉱山」（2026-11-09）━━━━━━━━━━
# 音のイメージ：金属（金床）・炉の熱・岩の重さ・力強い種族。低い男声合唱・金管の角笛・戦太鼓・うなる持続音・低い弦
# 和音は3度を抜いた「5度の重ね」を多く（古く、硬く、太い響き）。リズムは金槌を打つような重い行進
@song('sketch_ch3_instruments')
def sketch_ch3_instruments():
    """3章の楽器を順に：金床 → 戦太鼓 → ドワーフの男声合唱（オー・ウー）→ 金管の角笛 → うなる持続音（レの短調・100）"""
    s = Song(100, 12)
    for i, p in enumerate((0, 1, 2, 2.5, 3)):
        s.add(p, forge(0.3 if i != 3 else 0.2), 0.2)
    for p in (4, 5, 6, 6.5, 7):
        s.add(p, war_drum(0.4), 0.0)
    for i, (nn, v) in enumerate((('D3', 'o'), ('A3', 'o'), ('D3', 'u'), ('A2', 'u'))):
        s.add(8 + i * 2, dwarf_choir(hz(nn), 3 * s.beat, 0.12, v), 0.0)
    for i, (nn, l) in enumerate((('D3', 1), ('F3', 1), ('A3', 2), ('G3', 1), ('F3', 1), ('D3', 2))):
        s.add(16 + sum(x[1] for x in (('D3', 1), ('F3', 1), ('A3', 2), ('G3', 1), ('F3', 1), ('D3', 2))[:i]), brass(hz(nn), l * s.beat * 0.95, 0.2), 0.0)
    s.add(24, drone(hz('D2'), 8 * s.beat, 1.0), -0.2); s.add(26, drone(hz('A2'), 6 * s.beat, 0.8), 0.2)
    for b in range(4):
        st = 32 + b * 4
        s.add(st, war_drum(0.4), 0.0); s.add(st + 2, war_drum(0.3), 0.0)
        s.add(st + 1, forge(0.22), 0.3); s.add(st + 3, forge(0.22), 0.3)
    return s.render(0.36, 3.0)


@song('sketch_ch3_march')
def sketch_ch3_march():
    """ドワーフの行進（3章の音の見本）：戦太鼓が1・3拍目、金床が2・4拍目と金槌の3連。うなる持続音（レとラ）・低い弦の刻み・金管の角笛の5度の和音、男声合唱が旋律を力強く（レの短調・100）"""
    s = Song(100, 8)
    roots = ['D2', 'D2', 'C2', 'D2', 'Bb1', 'C2', 'D2', 'A1']
    s.add(0, drone(hz('D2'), 32 * s.beat + 1, 1.0), -0.15); s.add(0, drone(hz('A2'), 32 * s.beat + 1, 0.7), 0.15)
    for b, r in enumerate(roots):
        st = b * 4
        f = hz(r)
        s.add(st, war_drum(0.42), 0.0); s.add(st + 2, war_drum(0.32), 0.0)
        s.add(st + 1, forge(0.2), 0.35); s.add(st + 3, forge(0.2), 0.35)
        if b % 2 == 1:
            for p in (3 + 1 / 3, 3 + 2 / 3): s.add(st + p, forge(0.12), -0.3)   # 金槌の3連
        for p in (0, 0.5, 1, 1.5, 2, 2.5, 3, 3.5):   # 低い弦の刻み
            s.add(st + p, pizz(f * 2, 0.34 if p % 1 == 0 else 0.24), -0.1)
        s.add(st, cello(f * 2, 4.0 * s.beat, 0.18), -0.1)
        for m, pan in ((2, -0.3), (3, 0.3)):   # 金管の5度の和音
            s.add(st, brass(f * m, 1.8 * s.beat, 0.1), pan)
    mel = [(0, 'D3', 1.5), (1.5, 'E3', .5), (2, 'F3', 1), (3, 'G3', 1), (4, 'A3', 3), (7, 'F3', 1), (8, 'G3', 1.5), (9.5, 'F3', .5), (10, 'E3', 1), (11, 'C3', 1), (12, 'D3', 4),
           (16, 'A3', 1.5), (17.5, 'G3', .5), (18, 'F3', 1), (19, 'D3', 1), (20, 'Bb2', 2), (22, 'C3', 2), (24, 'D3', 1), (25, 'F3', 1), (26, 'E3', 1), (27, 'C#3', 1), (28, 'D3', 4)]
    for p, nn, l in mel:
        s.add(p, dwarf_choir(hz(nn), l * s.beat * 0.95, 0.11, 'o', 0.1), 0.0)
        s.add(p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.07, 'u', 0.1), 0.0)
        if p >= 16: s.add(p, brass(hz(nn) * 2, l * s.beat * 0.95, 0.12), 0.2)
    return s.render(0.36, 3.0)



# ── 3章ステージ1〜4・11（赤岩の渓谷・谷底の道・鉱山の入口・第一坑道・王の坑道）「渓谷と鉱山」の試作：章の基本の曲（bgm_battle_ch3）──
def pick(vel=0.2):
    """つるはしが岩を打つ「カッ」：金床より高く短い"""
    return forge(vel, rng.uniform(900, 1100)) * np.exp(-np.arange(n_of(1.2)) / SR / 0.12)


@song('sketch_ch3_mine_a')
def sketch_ch3_mine_a():
    """A 赤岩の行進：見本の行進を、谷を進む軍のように。戦太鼓と金床の行進、金管の角笛が5度の和音で吹き鳴らし、男声合唱が堂々と歌う。谷の風（レの短調・104）"""
    s = Song(104, 8)
    roots = ['D2', 'F2', 'C2', 'D2', 'Bb1', 'F2', 'C2', 'A1']
    s.add(0, drone(hz('D2'), 32 * s.beat + 1, 0.5), -0.15)
    for b, r in enumerate(roots):
        st = b * 4; f = hz(r)
        s.add(st, war_drum(0.42), 0.0); s.add(st + 2, war_drum(0.32), 0.0); s.add(st + 3.5, war_drum(0.18), 0.0)
        s.add(st + 1, forge(0.2), 0.35); s.add(st + 3, forge(0.2), 0.35)
        for p in (0, 0.5, 1, 1.5, 2, 2.5, 3, 3.5):
            s.add(st + p, pizz(f * 2, 0.34 if p % 1 == 0 else 0.22), -0.1)
        s.add(st, cello(f * 2, 4.0 * s.beat, 0.18), -0.1)
        for m, pan in ((2, -0.3), (3, 0.3), (4, 0.0)):
            s.add(st, brass(f * m, 1.5 * s.beat, 0.09), pan)
            s.add(st + 2.5, brass(f * m, 1.2 * s.beat, 0.07), pan)
    mel = [(0, 'A3', 1), (1, 'D4', 1), (2, 'C4', 1), (3, 'A3', 1), (4, 'F3', 2), (6, 'G3', 2), (8, 'A3', 1.5), (9.5, 'G3', .5), (10, 'F3', 1), (11, 'E3', 1), (12, 'D3', 4),
           (16, 'F3', 1), (17, 'A3', 1), (18, 'D4', 2), (20, 'C4', 1), (21, 'A3', 1), (22, 'F3', 2), (24, 'G3', 1), (25, 'A3', 1), (26, 'G3', 1), (27, 'E3', 1), (28, 'A3', 4)]
    for p, nn, l in mel:
        s.add(p, dwarf_choir(hz(nn), l * s.beat * 0.95, 0.12, 'o', 0.08), 0.0)
        s.add(p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.07, 'u', 0.08), 0.0)
    L = 8 * 4 * s.beat
    s.add(0, wind(L + 3.0, 0.05), -0.3)
    return s.render(0.34, 2.8)


@song('sketch_ch3_mine_b')
def sketch_ch3_mine_b():
    """B 坑道の労働歌：つるはしと金床が交互に岩を打つ働く拍子。一人が歌い（呼びかけ）、皆が低く応える。はじく低い弦の刻み・遠くの地鳴り（ミの短調・108）"""
    s = Song(108, 8)
    roots = ['E2', 'E2', 'D2', 'E2', 'C2', 'D2', 'E2', 'B1']
    s.add(0, drone(hz('E2'), 32 * s.beat + 1, 0.4), 0.0)
    for b, r in enumerate(roots):
        st = b * 4; f = hz(r)
        s.add(st, war_drum(0.38), 0.0); s.add(st + 2, war_drum(0.26), 0.0)
        for p in (0, 2): s.add(st + p, pick(0.2), -0.35)   # つるはし
        for p in (1, 3): s.add(st + p, forge(0.2), 0.35)   # 金床
        s.add(st + 3.5, pick(0.12), -0.35)
        for p, m in ((0, 1), (0.75, 1), (1.5, 1.5), (2, 1), (2.75, 1), (3.5, 2)):
            s.add(st + p, pizz(f * 2 * m, 0.36), -0.1)
        s.add(st, cello(f * 2, 4.0 * s.beat, 0.16), -0.1)
        s.add(st, brass(f * 3, 3.5 * s.beat, 0.05), 0.3)
    call = [(0, 'E3', 1), (1, 'G3', 1), (2, 'A3', 1.5), (3.5, 'G3', .5), (16, 'B3', 1), (17, 'A3', 1), (18, 'G3', 1.5), (19.5, 'E3', .5)]
    resp = [(4, 'E3', 1), (5, 'D3', 1), (6, 'E3', 2), (20, 'D3', 1), (21, 'C3', 1), (22, 'B2', 2)]
    call2 = [(8, 'G3', 1), (9, 'A3', 1), (10, 'B3', 1.5), (11.5, 'A3', .5), (24, 'C4', 1), (25, 'B3', 1), (26, 'A3', 1.5), (27.5, 'G3', .5)]
    resp2 = [(12, 'A3', 1), (13, 'G3', 1), (14, 'E3', 2), (28, 'F#3', 1), (29, 'D#3', 1), (30, 'E3', 2)]
    for p, nn, l in call + call2:   # 一人が歌う
        s.add(p, choir(hz(nn), l * s.beat * 0.95, 0.1, 'o', 2, 0.06), 0.25)
    for p, nn, l in resp + resp2:   # 皆が応える
        s.add(p, dwarf_choir(hz(nn), l * s.beat * 0.95, 0.12, 'o', 0.06), -0.1)
        s.add(p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.08, 'u', 0.06), -0.1)
    for p in (6, 22):
        s.add(p, rumble(4.0, 0.2), 0.0)
    return s.render(0.36, 3.0)


@song('sketch_ch3_mine_c')
def sketch_ch3_mine_c():
    """C 山の鼓動：地震の多い大陸の山の重さ。戦太鼓がつんのめるように打ち（1・1.75・2.5拍）、金管の角笛が勇ましい旋律、男声合唱が「ウー」と大きな和音で支える。地鳴り（ドの短調・92）"""
    s = Song(92, 8)
    roots = ['C2', 'C2', 'Ab1', 'Bb1', 'C2', 'Eb2', 'F2', 'G1']
    s.add(0, drone(hz('C2'), 32 * s.beat + 1, 0.45), 0.0)
    for b, r in enumerate(roots):
        st = b * 4; f = hz(r)
        for p, v in ((0, 0.45), (1.75, 0.3), (2.5, 0.38), (3.5, 0.2)):
            s.add(st + p, war_drum(v), 0.0)
        s.add(st + 1, forge(0.18), 0.35); s.add(st + 3, forge(0.22), 0.35)
        s.add(st, cello(f * 2, 4.0 * s.beat, 0.2), -0.1)
        for p in (0, 1.75, 2.5): s.add(st + p, pizz(f * 2, 0.4), -0.1)
        for m, pan in ((2, -0.35), (3, 0.35), (4, 0.0)):
            s.add(st, dwarf_choir(f * m, 4.0 * s.beat, 0.05, 'u', 0.4), pan)
    mel = [(0, 'G3', 1.5), (1.5, 'C4', .5), (2, 'C4', 1), (3, 'D4', 1), (4, 'Eb4', 2), (6, 'D4', 1), (7, 'C4', 1), (8, 'Bb3', 1.5), (9.5, 'C4', .5), (10, 'D4', 1), (11, 'F4', 1), (12, 'G4', 4),
           (16, 'G4', 1.5), (17.5, 'F4', .5), (18, 'Eb4', 1), (19, 'C4', 1), (20, 'Bb3', 1), (21, 'C4', 1), (22, 'Eb4', 2), (24, 'F4', 1), (25, 'Eb4', 1), (26, 'D4', 1), (27, 'B3', 1), (28, 'C4', 4)]
    for p, nn, l in mel:
        s.add(p, brass(hz(nn), l * s.beat * 0.95, 0.16), 0.1)
        s.add(p, brass(hz(nn) / 2, l * s.beat * 0.95, 0.1), -0.1)
    for p in (0, 16):
        s.add(p, rumble(5.0, 0.25), 0.0)
    return s.render(0.38, 3.2)



# ── 3章ステージ1〜4・11（渓谷と鉱山）：試作B「坑道の労働歌」を仕上げる（章の基本の曲）──
WORK_A = ['E2', 'E2', 'D2', 'E2', 'C2', 'D2', 'E2', 'B1']
WORK_C = ['C2', 'D2', 'E2', 'E2', 'A1', 'C2', 'D2', 'B1']
WORK_CALL = [(0, 'E3', 1), (1, 'G3', 1), (2, 'A3', 1.5), (3.5, 'G3', .5), (8, 'G3', 1), (9, 'A3', 1), (10, 'B3', 1.5), (11.5, 'A3', .5),
             (16, 'B3', 1), (17, 'A3', 1), (18, 'G3', 1.5), (19.5, 'E3', .5), (24, 'C4', 1), (25, 'B3', 1), (26, 'A3', 1.5), (27.5, 'G3', .5)]
WORK_RESP = [(4, 'E3', 1), (5, 'D3', 1), (6, 'E3', 2), (12, 'A3', 1), (13, 'G3', 1), (14, 'E3', 2),
             (20, 'D3', 1), (21, 'C3', 1), (22, 'B2', 2), (28, 'F#3', 1), (29, 'D#3', 1), (30, 'E3', 2)]


@song('bgm_battle_ch3')
def bgm_battle_ch3():
    """3章の基本の曲（ステージ1〜4・11：赤岩の渓谷・谷底の道・鉱山の入口・第一坑道・王の坑道。舞台の曲が無い3章のステージもこれ）「坑道の労働歌」（試作B から）：
    ミの短調・108・32小節（約1分11秒）で切れ目なくくり返す。
    1〜8 つるはしと金床が交互に岩を打つ働く拍子・一人が歌い（呼びかけ）皆が低く応える・はじく低い弦の刻み・遠くの地鳴り →
    9〜16 金管の角笛が呼びかけを吹き、皆の応えが大きく・戦太鼓が増える → 17〜24 坑道の奥（ド→レ→ミ…）：太鼓が減り、しずく・男声が「ウー」と低く和音、一人が長い歌 →
    25〜32 皆で呼びかけ、金管と皆が応える・太鼓が全部。頭へ"""
    s = Song(108, 32)
    roots = WORK_A + WORK_A + WORK_C + WORK_A
    L = 32 * 4 * s.beat
    s.add(0, drone(hz('E2'), L + 1, 0.4), 0.0)
    for b, r in enumerate(roots):
        st = b * 4; f = hz(r); sec = b // 8
        if sec == 2:
            s.add(st, war_drum(0.34), 0.0)
            s.add(st + 1, pick(0.14), -0.35); s.add(st + 3, forge(0.14), 0.35)
            for p, m in ((0, 1), (1.5, 1.5), (2.75, 1)):
                s.add(st + p, pizz(f * 2 * m, 0.34), -0.1)
            for m, pan in ((2, -0.35), (3, 0.35)):
                s.add(st, dwarf_choir(f * m, 4.0 * s.beat, 0.055, 'u', 0.5), pan)
        else:
            s.add(st, war_drum(0.38), 0.0); s.add(st + 2, war_drum(0.26), 0.0)
            if sec in (1, 3): s.add(st + 3.5, war_drum(0.2), 0.0); s.add(st + 1.5, war_drum(0.14), 0.0)
            for p in (0, 2): s.add(st + p, pick(0.2), -0.35)   # つるはし
            for p in (1, 3): s.add(st + p, forge(0.2), 0.35)   # 金床
            s.add(st + 3.5, pick(0.12), -0.35)
            for p, m in ((0, 1), (0.75, 1), (1.5, 1.5), (2, 1), (2.75, 1), (3.5, 2)):
                s.add(st + p, pizz(f * 2 * m, 0.36), -0.1)
            s.add(st, brass(f * 3, 3.5 * s.beat, 0.05 if sec == 0 else 0.07), 0.3)
            if sec == 3: s.add(st, brass(f * 2, 3.5 * s.beat, 0.06), -0.3)
        s.add(st, cello(f * 2, 4.0 * s.beat, 0.16), -0.1)
        if b == 31:
            for p in (3.25, 3.75): s.add(st + p, war_drum(0.18), 0.0)
    for base, lead, crowd in ((0, 'one', 1.0), (32, 'brass', 1.25), (96, 'all', 1.3)):
        for p, nn, l in WORK_CALL:
            if lead == 'one': s.add(base + p, choir(hz(nn), l * s.beat * 0.95, 0.1, 'o', 2, 0.06), 0.25)
            elif lead == 'brass': s.add(base + p, brass(hz(nn), l * s.beat * 0.95, 0.2), 0.25)
            else:
                s.add(base + p, dwarf_choir(hz(nn), l * s.beat * 0.95, 0.1, 'o', 0.06), 0.2)
                s.add(base + p, brass(hz(nn), l * s.beat * 0.95, 0.1), 0.3)
        for p, nn, l in WORK_RESP:
            s.add(base + p, dwarf_choir(hz(nn), l * s.beat * 0.95, 0.12 * crowd, 'o', 0.06), -0.1)
            s.add(base + p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.08 * crowd, 'u', 0.06), -0.1)
            if lead != 'one': s.add(base + p, brass(hz(nn) / 2, l * s.beat * 0.95, 0.08), -0.25)
    deep = [(0, 'E3', 3), (3, 'G3', 1), (4, 'A3', 4), (8, 'B3', 3), (11, 'A3', 1), (12, 'G3', 4),
            (16, 'A3', 3), (19, 'G3', 1), (20, 'E3', 4), (24, 'F#3', 2), (26, 'G3', 2), (28, 'D#3', 4)]
    for p, nn, l in deep:   # 17〜24：一人の長い歌
        s.add(64 + p, choir(hz(nn), l * s.beat * 0.95, 0.11, 'o', 2, 0.15), 0.2)
    for p in (65.3, 68.9, 72.4, 77.1, 81.6, 86.2, 90.8, 94.1):
        s.add(p, drip(0.04), rng.uniform(-0.7, 0.7))
    for p in (6, 22, 64, 80, 102):
        s.add(p, rumble(4.0, 0.2), 0.0)
    return s.render(0.36, 3.0)



# ── 3章ステージ5〜6（水晶の坑・地下水脈）「洞窟」の試作：光る水晶の洞窟・地底の川と水車。3章の楽器 ──
def echo(s, beat_pos, mono, pan=0.0, gain=1.0, taps=((0.75, 0.35), (1.5, 0.15))):
    """洞窟のこだま：少し遅れて、小さく反対側から返ってくる"""
    s.add(beat_pos, mono, pan, gain)
    for dt, g in taps:
        s.add(beat_pos + dt, lp(mono, 2500, 2), -pan * 0.8, gain * g)


@song('sketch_ch3_cave_a')
def sketch_ch3_cave_a():
    """A 水晶の坑：光る水晶がきらめく（水晶の鐘）。男声が「ウー」と低く和音を支え、重い戦太鼓はまばら、金床がこだまする。金管の角笛が静かに旋律（ド#の短調・96）"""
    s = Song(96, 8)
    roots = ['C#2', 'A1', 'B1', 'G#1', 'C#2', 'E2', 'F#2', 'G#1']
    L = 32 * s.beat
    s.add(0, drone(hz('C#2'), L + 1, 0.4), 0.0)
    for b, r in enumerate(roots):
        st = b * 4; f = hz(r)
        s.add(st, war_drum(0.4), 0.0); s.add(st + 2.5, war_drum(0.24), 0.0)
        echo(s, st + 1.5, forge(0.16), 0.35)
        for p, m in ((0, 1), (1, 1.5), (2, 1), (3, 2)):
            s.add(st + p, pizz(f * 2 * m, 0.32), -0.1)
        s.add(st, cello(f * 2, 4.0 * s.beat, 0.18), -0.1)
        for m, pan in ((2, -0.35), (3, 0.35), (4, 0.0)):
            s.add(st, dwarf_choir(f * m, 4.0 * s.beat, 0.05, 'u', 0.6), pan)
        for i in range(4):   # 水晶のきらめき
            s.add(st + i + rng.uniform(0, 0.5), bell(f * (8, 12, 16, 12)[i] * rng.choice([1, 1.5]), 3.0, 0.03), rng.uniform(-0.7, 0.7))
    mel = [(0, 'G#3', 2), (2, 'C#4', 2), (4, 'B3', 2), (6, 'G#3', 2), (8, 'A3', 1), (9, 'B3', 1), (10, 'C#4', 1), (11, 'E4', 1), (12, 'D#4', 4),
           (16, 'E4', 2), (18, 'C#4', 2), (20, 'B3', 1), (21, 'G#3', 1), (22, 'E3', 2), (24, 'F#3', 1), (25, 'G#3', 1), (26, 'A3', 2), (28, 'G#3', 4)]
    for p, nn, l in mel:
        s.add(p, brass(hz(nn), l * s.beat * 0.95, 0.13, 0.15), 0.1)
    return s.render(0.42, 3.4)


@song('sketch_ch3_cave_b')
def sketch_ch3_cave_b():
    """B 地下水脈：地底の川（せせらぎ）と、回り続ける水車（はじく低い弦の6拍子の刻み・木のきしみ）。男声合唱が流れるように歌い、金管が応える。戦太鼓は大きな拍だけ（ミの短調・8分＝240）"""
    s = Song(240, 8, beats=12)
    roots = ['E2', 'C2', 'D2', 'B1', 'E2', 'A1', 'C2', 'B1']
    L = 8 * 12 * s.beat
    s.add(0, drone(hz('E2'), L + 1, 0.35), 0.0)
    for b, r in enumerate(roots):
        st = b * 12; f = hz(r)
        for i in range(12):   # 水車の刻み
            s.add(st + i, pizz(f * 2 * (1, 1.5, 2)[i % 3], 0.34 if i % 3 == 0 else 0.22), -0.1)
        for p in (0, 6): s.add(st + p, war_drum(0.38 if p == 0 else 0.28), 0.0)
        s.add(st + 3, forge(0.15), 0.35); s.add(st + 9, forge(0.15), 0.35)
        s.add(st + 11, wood(0.1), -0.4)   # 水車の木の音
        s.add(st, cello(f * 2, 12 * s.beat, 0.17), -0.1)
        s.add(st, dwarf_choir(f * 3, 12 * s.beat, 0.045, 'u', 0.5), 0.3)
    mel = [(0, 'B3', 3), (3, 'E4', 3), (6, 'D4', 3), (9, 'B3', 3), (12, 'G3', 6), (18, 'A3', 6), (24, 'B3', 3), (27, 'C4', 3), (30, 'D4', 3), (33, 'E4', 3), (36, 'F#4', 12),
           (48, 'G4', 3), (51, 'F#4', 3), (54, 'E4', 6), (60, 'C4', 3), (63, 'D4', 3), (66, 'E4', 6), (72, 'D4', 3), (75, 'C4', 3), (78, 'A3', 6), (84, 'D#4', 12)]
    for p, nn, l in mel:
        s.add(p, dwarf_choir(hz(nn), l * s.beat * 0.95, 0.11, 'o', 0.1), 0.0)
        s.add(p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.06, 'u', 0.1), 0.0)
    for p, nn in ((18, 'A3'), (42, 'B3'), (66, 'E4'), (90, 'B3')):
        s.add(p, brass(hz(nn), 5 * s.beat, 0.1), 0.3)
    s.add(0, brook(L + 3.0, 0.07, 3.0), -0.45); s.add(0, brook(L + 3.0, 0.06, 3.0), 0.45)
    return s.render(0.4, 3.2)


@song('sketch_ch3_cave_c')
def sketch_ch3_cave_c():
    """C 洞窟の行軍：暗い洞窟を進むドワーフの隊。戦太鼓と金床が洞窟にこだまし、男声合唱が5度で重く唱える。しずく・遠くの地鳴り、金管の短い号令（レの短調・100）"""
    s = Song(100, 8)
    roots = ['D2', 'D2', 'Bb1', 'C2', 'D2', 'F2', 'C2', 'A1']
    L = 32 * s.beat
    s.add(0, drone(hz('D2'), L + 1, 0.4), 0.0)
    for b, r in enumerate(roots):
        st = b * 4; f = hz(r)
        echo(s, st, war_drum(0.4), 0.0, 1.0, ((0.75, 0.3),))
        echo(s, st + 2, war_drum(0.3), 0.0, 1.0, ((0.75, 0.25),))
        echo(s, st + 1, forge(0.17), 0.4); echo(s, st + 3, forge(0.17), 0.4)
        for p in (0, 1, 2, 3): s.add(st + p, pizz(f * 2, 0.34), -0.1)
        s.add(st, cello(f * 2, 4.0 * s.beat, 0.18), -0.1)
    chant = [(0, 'D3', 2), (2, 'D3', 1), (3, 'F3', 1), (4, 'E3', 2), (6, 'C3', 2), (8, 'D3', 2), (10, 'A3', 2), (12, 'G3', 2), (14, 'E3', 2),
             (16, 'F3', 2), (18, 'D3', 1), (19, 'F3', 1), (20, 'A3', 2), (22, 'G3', 2), (24, 'F3', 1), (25, 'E3', 1), (26, 'D3', 2), (28, 'C#3', 4)]
    for p, nn, l in chant:   # 5度で唱える
        s.add(p, dwarf_choir(hz(nn), l * s.beat * 0.95, 0.11, 'o', 0.08), -0.1)
        s.add(p, dwarf_choir(hz(nn) * 1.5, l * s.beat * 0.95, 0.06, 'o', 0.08), 0.15)
    for p in (7, 15, 23, 31):   # 号令
        s.add(p, brass(hz('A3'), 0.5 * s.beat, 0.13), 0.3); s.add(p + 0.5, brass(hz('D4'), 0.9 * s.beat, 0.13), 0.3)
    for p in (2.3, 9.7, 13.1, 18.8, 25.4, 29.6):
        s.add(p, drip(0.04), rng.uniform(-0.7, 0.7))
    s.add(16, rumble(4.0, 0.2), 0.0)
    return s.render(0.42, 3.4)



# ── 3章ステージ5〜6（水晶の坑・地下水脈）：試作B「地下水脈」を仕上げる ──
RIVERWAY_A = ['E2', 'C2', 'D2', 'B1', 'E2', 'A1', 'C2', 'B1']
RIVERWAY_C = ['A1', 'C2', 'G1', 'D2', 'A1', 'F2', 'D2', 'B1']
RIVERWAY_MEL = [(0, 'B3', 3), (3, 'E4', 3), (6, 'D4', 3), (9, 'B3', 3), (12, 'G3', 6), (18, 'A3', 6), (24, 'B3', 3), (27, 'C4', 3), (30, 'D4', 3), (33, 'E4', 3), (36, 'F#4', 12),
                (48, 'G4', 3), (51, 'F#4', 3), (54, 'E4', 6), (60, 'C4', 3), (63, 'D4', 3), (66, 'E4', 6), (72, 'D4', 3), (75, 'C4', 3), (78, 'A3', 6), (84, 'D#4', 12)]


@song('bgm_battle_ch3_cave')
def bgm_battle_ch3_cave():
    """3章ステージ5〜6（水晶の坑・地下水脈）「地下水脈」（試作B から）：ミの短調・6拍子（12/8・8分＝240）・24小節（約1分12秒）で切れ目なくくり返す。
    1〜8 地底の川のせせらぎ・水車のように回るはじく低い弦の刻み・木のきしみ・男声合唱が流れるように歌い、金管が応える →
    9〜16 水晶の坑（ラ短→ド→ソ…）：水車が軽くなり、水晶の鐘がきらめき、金管の角笛が旋律・男声が「ウー」と和音 →
    17〜24 旋律が戻り、男声合唱と金管が一緒に歌い、戦太鼓が増えて頭へ"""
    s = Song(240, 24, beats=12)
    roots = RIVERWAY_A + RIVERWAY_C + RIVERWAY_A
    L = 24 * 12 * s.beat
    s.add(0, drone(hz('E2'), L + 1, 0.35), 0.0)
    for b, r in enumerate(roots):
        st = b * 12; f = hz(r); sec = b // 8
        for i in range(12):   # 水車の刻み
            if sec == 1 and i % 3 == 2: continue
            s.add(st + i, pizz(f * 2 * (1, 1.5, 2)[i % 3], (0.34 if i % 3 == 0 else 0.22) * (0.85 if sec == 1 else 1.0)), -0.1)
        s.add(st, war_drum(0.38), 0.0); s.add(st + 6, war_drum(0.28), 0.0)
        if sec == 2: s.add(st + 9, war_drum(0.16), 0.0)
        s.add(st + 3, forge(0.15), 0.35); s.add(st + 9, forge(0.15), 0.35)
        s.add(st + 11, wood(0.1), -0.4)   # 水車の木の音
        s.add(st, cello(f * 2, 12 * s.beat, 0.17), -0.1)
        if sec == 1:
            for m, pan in ((2, -0.35), (3, 0.35), (4, 0.0)):
                s.add(st, dwarf_choir(f * m, 12 * s.beat, 0.08, 'u', 0.6), pan)
            for i in range(4):   # 水晶のきらめき
                s.add(st + i * 3 + rng.uniform(0, 1.5), bell(f * (8, 12, 16, 12)[i] * rng.choice([1, 1.5]), 3.0, 0.03), rng.uniform(-0.7, 0.7))
        else:
            s.add(st, dwarf_choir(f * 3, 12 * s.beat, 0.045, 'u', 0.5), 0.3)
    for base in (0, 192):
        for p, nn, l in RIVERWAY_MEL:
            s.add(base + p, dwarf_choir(hz(nn), l * s.beat * 0.95, 0.15 if base == 0 else 0.12, 'o', 0.1), 0.0)
            s.add(base + p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.08 if base == 0 else 0.06, 'u', 0.1), 0.0)
            if base == 192: s.add(base + p, brass(hz(nn), l * s.beat * 0.95, 0.05), 0.25)
        for p, nn in ((18, 'A3'), (42, 'B3'), (66, 'E4'), (90, 'B3')):
            s.add(base + p, brass(hz(nn), 5 * s.beat, 0.1), 0.3)
    crystal = [(0, 'E4', 6), (6, 'C4', 6), (12, 'D4', 6), (18, 'G3', 6), (24, 'A3', 3), (27, 'C4', 3), (30, 'E4', 6), (36, 'D4', 12),
               (48, 'E4', 6), (54, 'A4', 6), (60, 'F4', 6), (66, 'D4', 6), (72, 'E4', 3), (75, 'D4', 3), (78, 'C4', 6), (84, 'B3', 12)]
    for p, nn, l in crystal:   # 9〜16：金管の旋律
        s.add(96 + p, brass(hz(nn), l * s.beat * 0.95, 0.22, 0.15), 0.1)
        s.add(96 + p, brass(hz(nn) / 2, l * s.beat * 0.95, 0.1, 0.15), -0.1)
    s.add(0, brook(L + 3.0, 0.07, 3.0), -0.45); s.add(0, brook(L + 3.0, 0.06, 3.0), 0.45)
    return s.render(0.4, 3.2)



# ── 3章ステージ7〜8・10（鍛冶の街の門・炉の広場・職人通り）「鍛冶の街」の試作：石造りの街・煙突・炉と金床・酒場。3章の楽器 ──
@song('sketch_ch3_town_a')
def sketch_ch3_town_a():
    """A 槌の街：あちこちの工房で金槌が鳴る（高さの違う金床が組み合わさって一つのリズムに）。金管の角笛が明るく吹き、男声合唱が力強く、はじく低い弦が弾む（ソの短調・116）"""
    s = Song(116, 8)
    roots = ['G1', 'G1', 'Eb2', 'F2', 'G1', 'C2', 'D2', 'D2']
    s.add(0, drone(hz('G1') * 2, 32 * s.beat + 1, 0.35), 0.0)
    for b, r in enumerate(roots):
        st = b * 4; f = hz(r)
        s.add(st, war_drum(0.4), 0.0); s.add(st + 2, war_drum(0.3), 0.0)
        for p in (1, 3): s.add(st + p, forge(0.19, 600), 0.35)   # 工房1
        for p in (0.5, 2.5): s.add(st + p, forge(0.12, 820), -0.35)   # 工房2
        for p in (1.75, 3.75): s.add(st + p, pick(0.1), 0.1)   # 工房3
        for p, m in ((0, 1), (0.5, 2), (1, 1.5), (1.5, 2), (2, 1), (2.5, 2), (3, 1.5), (3.5, 2)):
            s.add(st + p, pizz(f * 2 * m, 0.32 if p % 1 == 0 else 0.2), -0.1)
        s.add(st, cello(f * 2, 4.0 * s.beat, 0.16), -0.1)
    mel = [(0, 'D4', 1), (1, 'G4', 1), (2, 'F4', .5), (2.5, 'G4', .5), (3, 'A4', 1), (4, 'Bb4', 2), (6, 'A4', 1), (7, 'F4', 1), (8, 'G4', 1), (9, 'F4', 1), (10, 'D4', 1), (11, 'C4', 1), (12, 'D4', 4),
           (16, 'Bb4', 1), (17, 'A4', 1), (18, 'G4', 1), (19, 'D4', 1), (20, 'Eb4', 1), (21, 'G4', 1), (22, 'C5', 2), (24, 'Bb4', 1), (25, 'A4', 1), (26, 'G4', 1), (27, 'F#4', 1), (28, 'G4', 4)]
    for p, nn, l in mel:
        s.add(p, brass(hz(nn), l * s.beat * 0.95, 0.15), 0.15)
        s.add(p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.09, 'o', 0.06), -0.1)
    return s.render(0.34, 2.8)


@song('sketch_ch3_town_b')
def sketch_ch3_town_b():
    """B 酒場の歌：ドワーフの酒場の、ジョッキを打ち鳴らすような3拍子の歌。太鼓と低い弦の「ドン・チャッ・チャッ」、男声合唱が陽気に大声で、金管が合いの手。拍子木の手拍子（レの長調・150）"""
    s = Song(150, 16, beats=3)
    prog = [('D2', 'A2'), ('D2', 'A2'), ('G1', 'D2'), ('A1', 'E2'), ('D2', 'A2'), ('B1', 'F#2'), ('G1', 'D2'), ('A1', 'E2'),
            ('D2', 'A2'), ('D2', 'A2'), ('G1', 'D2'), ('A1', 'E2'), ('B1', 'F#2'), ('G1', 'D2'), ('A1', 'E2'), ('D2', 'A2')]
    for b, (r, fifth) in enumerate(prog):
        st = b * 3; f = hz(r)
        s.add(st, war_drum(0.36), 0.0)
        s.add(st, pizz(f * 2, 0.4), -0.1)
        for p in (1, 2):
            s.add(st + p, pizz(hz(fifth) * 2, 0.26), -0.1); s.add(st + p, pizz(f * 4, 0.2), 0.1)
            s.add(st + p, wood(0.13), 0.4 if p == 1 else -0.4)   # 手拍子
        s.add(st + 1, forge(0.1, 700), 0.3)   # ジョッキ
        s.add(st, cello(f * 2, 3.0 * s.beat, 0.13), -0.1)
    mel = [(0, 'A3', 1), (1, 'D4', 1), (2, 'F#4', 1), (3, 'A4', 2), (5, 'F#4', 1), (6, 'G4', 1), (7, 'F#4', 1), (8, 'E4', 1), (9, 'C#4', 3),
           (12, 'D4', 1), (13, 'F#4', 1), (14, 'A4', 1), (15, 'B4', 2), (17, 'A4', 1), (18, 'G4', 2), (20, 'E4', 1), (21, 'A4', 3),
           (24, 'A4', 1), (25, 'B4', 1), (26, 'A4', 1), (27, 'F#4', 2), (29, 'D4', 1), (30, 'G4', 1), (31, 'F#4', 1), (32, 'E4', 1), (33, 'B3', 3),
           (36, 'D4', 1), (37, 'E4', 1), (38, 'F#4', 1), (39, 'G4', 1), (40, 'E4', 1), (41, 'C#4', 1), (42, 'D4', 3), (45, 'D4', 3)]
    for p, nn, l in mel:
        s.add(p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.13, 'a', 0.04), 0.0)
        s.add(p, dwarf_choir(hz(nn) / 4, l * s.beat * 0.95, 0.06, 'o', 0.04), 0.0)
    for p, nn in ((10, 'A3'), (22, 'A3'), (34, 'F#3'), (46, 'D4')):   # 金管の合いの手
        s.add(p, brass(hz(nn), 0.8 * s.beat, 0.13), 0.3); s.add(p + 1, brass(hz(nn) * 1.5, 0.8 * s.beat, 0.12), 0.3)
    return s.render(0.3, 2.4)


@song('sketch_ch3_town_c')
def sketch_ch3_town_c():
    """C 煙突の門：石造りの城門と煙突の並ぶ大きな街。ゆったり重い足取り、金管の角笛が和音で堂々と、金床が鐘のように1拍目に。男声合唱が「オー」と厚く（ハの短調・92）"""
    s = Song(92, 8)
    roots = ['C2', 'Ab1', 'Eb2', 'Bb1', 'C2', 'F2', 'G1', 'G1']
    thirds = {'C2': 'Eb', 'Ab1': 'C', 'Eb2': 'G', 'Bb1': 'D', 'F2': 'Ab', 'G1': 'B'}
    s.add(0, drone(hz('C2'), 32 * s.beat + 1, 0.4), 0.0)
    for b, r in enumerate(roots):
        st = b * 4; f = hz(r)
        s.add(st, war_drum(0.42), 0.0); s.add(st + 1.5, war_drum(0.2), 0.0); s.add(st + 2, war_drum(0.32), 0.0)
        s.add(st, forge(0.2, 520), 0.3)   # 鐘のような金床
        s.add(st + 3, forge(0.13, 650), -0.3)
        for p in (0, 2): s.add(st + p, pizz(f * 2, 0.38), -0.1)
        s.add(st, cello(f * 2, 4.0 * s.beat, 0.2), -0.1)
        third = hz(thirds[r] + '3')
        for ff, pan, v in ((f * 3, -0.35, 0.08), (third, 0.35, 0.07), (f * 4, 0.0, 0.07)):   # 金管の和音
            s.add(st, brass(ff, 3.6 * s.beat, v, 0.2), pan)
        s.add(st, dwarf_choir(f * 2, 4.0 * s.beat, 0.05, 'o', 0.4), -0.2)
    mel = [(0, 'G3', 2), (2, 'C4', 2), (4, 'Eb4', 3), (7, 'D4', 1), (8, 'C4', 2), (10, 'Bb3', 2), (12, 'G3', 4),
           (16, 'Ab3', 2), (18, 'C4', 2), (20, 'F4', 3), (23, 'Eb4', 1), (24, 'D4', 2), (26, 'B3', 2), (28, 'G3', 4)]
    for p, nn, l in mel:
        s.add(p, dwarf_choir(hz(nn), l * s.beat * 0.95, 0.13, 'o', 0.12), 0.1)
        s.add(p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.07, 'u', 0.12), 0.1)
    return s.render(0.4, 3.2)



# ── 3章ステージ7〜8・10（鍛冶の街の門・炉の広場・職人通り）：試作B「酒場の歌」を仕上げる ──
TAVERN_A = [('D2', 'A2'), ('D2', 'A2'), ('G1', 'D2'), ('A1', 'E2'), ('D2', 'A2'), ('B1', 'F#2'), ('G1', 'D2'), ('A1', 'E2'),
            ('D2', 'A2'), ('D2', 'A2'), ('G1', 'D2'), ('A1', 'E2'), ('B1', 'F#2'), ('G1', 'D2'), ('A1', 'E2'), ('D2', 'A2')]
TAVERN_C = [('B1', 'F#2'), ('B1', 'F#2'), ('G1', 'D2'), ('G1', 'D2'), ('D2', 'A2'), ('D2', 'A2'), ('A1', 'E2'), ('A1', 'E2'),
            ('B1', 'F#2'), ('B1', 'F#2'), ('E2', 'B2'), ('E2', 'B2'), ('G1', 'D2'), ('A1', 'E2'), ('F#1', 'C#2'), ('A1', 'E2')]
TAVERN_MEL = [(0, 'A3', 1), (1, 'D4', 1), (2, 'F#4', 1), (3, 'A4', 2), (5, 'F#4', 1), (6, 'G4', 1), (7, 'F#4', 1), (8, 'E4', 1), (9, 'C#4', 3),
              (12, 'D4', 1), (13, 'F#4', 1), (14, 'A4', 1), (15, 'B4', 2), (17, 'A4', 1), (18, 'G4', 2), (20, 'E4', 1), (21, 'A4', 3),
              (24, 'A4', 1), (25, 'B4', 1), (26, 'A4', 1), (27, 'F#4', 2), (29, 'D4', 1), (30, 'G4', 1), (31, 'F#4', 1), (32, 'E4', 1), (33, 'B3', 3),
              (36, 'D4', 1), (37, 'E4', 1), (38, 'F#4', 1), (39, 'G4', 1), (40, 'E4', 1), (41, 'C#4', 1), (42, 'D4', 3), (45, 'D4', 3)]


@song('bgm_battle_ch3_town')
def bgm_battle_ch3_town():
    """3章ステージ7〜8・10（鍛冶の街の門・炉の広場・職人通り）「酒場の歌」（試作B から）：レの長調・3拍子・150・64小節（約1分17秒）で切れ目なくくり返す。
    1〜16 ジョッキを打ち鳴らすような「ドン・チャッ・チャッ」・手拍子・男声合唱が陽気に大声で・金管の合いの手 →
    17〜32 金管の角笛が旋律を吹き、男声が下で歌い、ジョッキが増える → 33〜48 しんみりした節（シ短→ソ→レ…）：太鼓が軽く、一人が歌い皆が「オー」と支える →
    49〜64 全員で大声で、金管も一緒に。頭へ"""
    s = Song(150, 64, beats=3)
    prog = TAVERN_A + TAVERN_A + TAVERN_C + TAVERN_A
    for b, (r, fifth) in enumerate(prog):
        st = b * 3; f = hz(r); sec = b // 16
        s.add(st, war_drum(0.3 if sec == 2 else 0.36), 0.0)
        s.add(st, pizz(f * 2, 0.4), -0.1)
        for p in (1, 2):
            s.add(st + p, pizz(hz(fifth) * 2, 0.26), -0.1); s.add(st + p, pizz(f * 4, 0.2 if sec != 2 else 0.15), 0.1)
            if sec != 2 or p == 2: s.add(st + p, wood(0.13), 0.4 if p == 1 else -0.4)   # 手拍子
        if sec != 2: s.add(st + 1, forge(0.1, 700), 0.3)   # ジョッキ
        if sec in (1, 3) and b % 2 == 1: s.add(st + 2, forge(0.08, 760), -0.3)
        s.add(st, cello(f * 2, 3.0 * s.beat, 0.13), -0.1)
        if sec == 2 and b % 2 == 0:
            s.add(st, dwarf_choir(f * 2, 6 * s.beat, 0.05, 'o', 0.4), -0.3); s.add(st, dwarf_choir(hz(fifth) * 2, 6 * s.beat, 0.04, 'o', 0.4), 0.3)
        if b == 63:
            for p in (1.5, 2.5): s.add(st + p, wood(0.12), 0.0)
    def answers(base, v=0.13):
        for p, nn in ((10, 'A3'), (22, 'A3'), (34, 'F#3'), (46, 'D4')):   # 金管の合いの手
            s.add(base + p, brass(hz(nn), 0.8 * s.beat, v), 0.3); s.add(base + p + 1, brass(hz(nn) * 1.5, 0.8 * s.beat, v * 0.92), 0.3)
    for p, nn, l in TAVERN_MEL:   # 1〜16：男声合唱
        s.add(p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.13, 'a', 0.04), 0.0)
        s.add(p, dwarf_choir(hz(nn) / 4, l * s.beat * 0.95, 0.06, 'o', 0.04), 0.0)
    answers(0)
    for p, nn, l in TAVERN_MEL:   # 17〜32：金管が旋律、男声が下で
        s.add(48 + p, brass(hz(nn) / 2, l * s.beat * 0.95, 0.17), 0.15)
        s.add(48 + p, dwarf_choir(hz(nn) / 4, l * s.beat * 0.95, 0.08, 'o', 0.04), -0.1)
    verse = [(0, 'F#3', 2), (2, 'B3', 1), (3, 'D4', 2), (5, 'C#4', 1), (6, 'B3', 3), (9, 'F#3', 3), (12, 'A3', 2), (14, 'D4', 1), (15, 'F#4', 2), (17, 'E4', 1), (18, 'D4', 3), (21, 'C#4', 3),
             (24, 'D4', 2), (26, 'C#4', 1), (27, 'B3', 3), (30, 'G#3', 3), (33, 'B3', 3), (36, 'D4', 2), (38, 'C#4', 1), (39, 'A#3', 3), (42, 'C#4', 3), (45, 'E4', 3)]
    for p, nn, l in verse:   # 33〜48：一人が歌う
        s.add(96 + p, choir(hz(nn), l * s.beat * 0.95, 0.12, 'o', 2, 0.1), 0.2)
    for p, nn, l in TAVERN_MEL:   # 49〜64：全員で
        s.add(144 + p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.14, 'a', 0.04), 0.0)
        s.add(144 + p, dwarf_choir(hz(nn) / 4, l * s.beat * 0.95, 0.07, 'o', 0.04), 0.0)
        s.add(144 + p, brass(hz(nn) / 2, l * s.beat * 0.95, 0.08), 0.25)
    answers(144, 0.14)
    return s.render(0.3, 2.4)



# ── 3章ステージ9・12（溶鉱炉・山の王座）「溶鉱炉」の試作：溶けた鉄が流れる工房・地底の大広間と王座。熱と重さ。3章の楽器 ──
def fire(dur, vel=0.05, edge=3.0):
    """炉の火：ぱちぱちはぜる音と、ごうっと燃えるこもった音（高い音は落とす）"""
    import make_se
    n = n_of(dur); t = np.arange(n) / SR
    roar = lp(pink(dur), 500, 2) * (0.7 + 0.3 * np.sin(2 * np.pi * t / rng.uniform(3, 5)))
    c = make_se.crackle(dur, 6.0, 1.0, (0.3, 1.2), 2500, 400)
    x = roar / (np.abs(roar).max() + 1e-9) + lp(c, 2500, 2) / (np.abs(c).max() + 1e-9) * 0.5
    if edge > 0: x = x * np.clip(t / edge, 0, 1) ** 0.5 * np.clip((dur - t) / edge, 0, 1) ** 0.5
    return x / (np.abs(x).max() + 1e-9) * vel


def bellows(vel=0.06):
    """ふいご：大きく吸って、ごうっと吹き込む"""
    return breath(1.4, vel)


@song('sketch_ch3_furnace_a')
def sketch_ch3_furnace_a():
    """A 溶けた鉄：重くゆっくり進む溶けた鉄。とても重い戦太鼓と大きな金床の一撃、ふいごの息、炉の火、金管の角笛が低くうなる旋律。半音でぶつかる暗い響き（ドの短調・84）"""
    s = Song(84, 8)
    roots = ['C2', 'C2', 'Db2', 'C2', 'Ab1', 'Bb1', 'Db2', 'G1']
    L = 32 * s.beat
    s.add(0, drone(hz('C2'), L + 1, 0.45), 0.0)
    for b, r in enumerate(roots):
        st = b * 4; f = hz(r)
        s.add(st, war_drum(0.5), 0.0); s.add(st + 2.5, war_drum(0.3), 0.0)
        s.add(st + 1, forge(0.22, 480), 0.3)
        s.add(st + 3, bellows(0.07), -0.4)
        for p in (0, 1.5, 2.5): s.add(st + p, pizz(f * 2, 0.4), -0.1)
        s.add(st, cello(f * 2, 4.0 * s.beat, 0.22), -0.1)
        s.add(st, dwarf_choir(f * 2, 4.0 * s.beat, 0.06, 'u', 0.5), 0.2)
        s.add(st, dwarf_choir(f * 3, 4.0 * s.beat, 0.04, 'u', 0.5), -0.3)
    mel = [(0, 'G3', 3), (3, 'Ab3', 1), (4, 'G3', 2), (6, 'Eb3', 2), (8, 'F3', 2), (10, 'Db3', 2), (12, 'C3', 4),
           (16, 'Eb3', 2), (18, 'F3', 1), (19, 'G3', 1), (20, 'Ab3', 3), (23, 'G3', 1), (24, 'F3', 2), (26, 'Db3', 2), (28, 'B2', 4)]
    for p, nn, l in mel:
        s.add(p, brass(hz(nn), l * s.beat * 0.95, 0.17, 0.2), 0.1)
    s.add(0, fire(L + 3.0, 0.05), -0.4)
    for p in (0, 16): s.add(p, rumble(5.0, 0.22), 0.0)
    return s.render(0.38, 3.0)


@song('sketch_ch3_furnace_b')
def sketch_ch3_furnace_b():
    """B 炉の鼓動：休まず動く工房。はじく低い弦が16分で走り続け、金床が重く速く打ち、男声合唱が力強く唱える。金管の短い叫び・炉の火（レの短調・132）"""
    s = Song(132, 8)
    roots = ['D2', 'D2', 'Eb2', 'D2', 'Bb1', 'C2', 'Eb2', 'A1']
    L = 32 * s.beat
    s.add(0, drone(hz('D2'), L + 1, 0.4), 0.0)
    for b, r in enumerate(roots):
        st = b * 4; f = hz(r)
        for i in range(16):
            s.add(st + i * 0.25, pizz(f * 2 * (1, 1, 2, 1)[i % 4], 0.3 if i % 4 == 0 else 0.18), -0.1)
        s.add(st, war_drum(0.45), 0.0); s.add(st + 1.5, war_drum(0.25), 0.0); s.add(st + 2, war_drum(0.36), 0.0); s.add(st + 3.5, war_drum(0.22), 0.0)
        for p in (1, 3): s.add(st + p, forge(0.22, 560), 0.35)
        for p in (1.75, 3.75): s.add(st + p, forge(0.12, 700), -0.35)
        s.add(st, cello(f * 2, 4.0 * s.beat, 0.18), -0.1)
    chant = [(0, 'D3', 1), (1, 'D3', 1), (2, 'F3', 1), (3, 'E3', 1), (4, 'D3', 2), (6, 'A2', 2), (8, 'D3', 1), (9, 'F3', 1), (10, 'G3', 1), (11, 'A3', 1), (12, 'G3', 4),
             (16, 'A3', 1), (17, 'A3', 1), (18, 'Bb3', 1), (19, 'A3', 1), (20, 'G3', 2), (22, 'F3', 2), (24, 'G3', 1), (25, 'F3', 1), (26, 'E3', 1), (27, 'C#3', 1), (28, 'D3', 4)]
    for p, nn, l in chant:
        s.add(p, dwarf_choir(hz(nn), l * s.beat * 0.95, 0.12, 'o', 0.05), 0.0)
        s.add(p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.07, 'u', 0.05), 0.0)
    for p in (7, 15, 23, 31):   # 金管の叫び
        s.add(p, brass(hz('D4'), 0.4 * s.beat, 0.14), 0.3); s.add(p + 0.5, brass(hz('A3'), 0.4 * s.beat, 0.14), 0.3)
    s.add(0, fire(L + 3.0, 0.045), -0.4)
    return s.render(0.34, 2.8)


@song('sketch_ch3_furnace_c')
def sketch_ch3_furnace_c():
    """C 王座への道：溶けた鉄の光る地底の大広間を、王座へ進む。戦太鼓の行列の足取り、金管の角笛が和音で荘厳に、男声合唱が王をたたえるように厚く。炉の火と地鳴り（ミの短調・96）"""
    s = Song(96, 8)
    roots = ['E2', 'C2', 'D2', 'B1', 'E2', 'G2', 'A1', 'B1']
    thirds = {'E2': 'G3', 'C2': 'E3', 'D2': 'F#3', 'B1': 'D#3', 'G2': 'B3', 'A1': 'C3'}
    L = 32 * s.beat
    s.add(0, drone(hz('E2'), L + 1, 0.4), 0.0)
    for b, r in enumerate(roots):
        st = b * 4; f = hz(r)
        for p, v in ((0, 0.45), (1, 0.22), (2, 0.36), (3, 0.22), (3.5, 0.18)):
            s.add(st + p, war_drum(v), 0.0)
        s.add(st, forge(0.18, 500), 0.3)
        for p in (0, 2): s.add(st + p, pizz(f * 2, 0.4), -0.1)
        s.add(st, cello(f * 2, 4.0 * s.beat, 0.2), -0.1)
        for ff, pan, v in ((f * 3, -0.35, 0.08), (hz(thirds[r]), 0.35, 0.07), (f * 4, 0.0, 0.07)):
            s.add(st, brass(ff, 3.6 * s.beat, v, 0.25), pan)
    mel = [(0, 'B3', 2), (2, 'E4', 2), (4, 'D4', 1), (5, 'E4', 1), (6, 'F#4', 2), (8, 'G4', 2), (10, 'F#4', 1), (11, 'D4', 1), (12, 'E4', 4),
           (16, 'G4', 2), (18, 'B4', 2), (20, 'A4', 1), (21, 'G4', 1), (22, 'F#4', 2), (24, 'E4', 2), (26, 'C4', 2), (28, 'D#4', 4)]
    for p, nn, l in mel:
        s.add(p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.13, 'o', 0.12), 0.0)
        s.add(p, dwarf_choir(hz(nn) / 4, l * s.beat * 0.95, 0.07, 'u', 0.12), 0.0)
    s.add(0, fire(L + 3.0, 0.04), -0.4)
    s.add(16, rumble(5.0, 0.22), 0.0)
    return s.render(0.42, 3.4)



# ── 3章ステージ9・12（溶鉱炉・山の王座）：試作B「炉の鼓動」を仕上げる ──
FURN_A = ['D2', 'D2', 'Eb2', 'D2', 'Bb1', 'C2', 'Eb2', 'A1']
FURN_C = ['G1', 'G1', 'Ab1', 'G1', 'Eb2', 'D2', 'C2', 'A1']
FURN_CHANT = [(0, 'D3', 1), (1, 'D3', 1), (2, 'F3', 1), (3, 'E3', 1), (4, 'D3', 2), (6, 'A2', 2), (8, 'D3', 1), (9, 'F3', 1), (10, 'G3', 1), (11, 'A3', 1), (12, 'G3', 4),
              (16, 'A3', 1), (17, 'A3', 1), (18, 'Bb3', 1), (19, 'A3', 1), (20, 'G3', 2), (22, 'F3', 2), (24, 'G3', 1), (25, 'F3', 1), (26, 'E3', 1), (27, 'C#3', 1), (28, 'D3', 4)]


@song('bgm_battle_ch3_furnace')
def bgm_battle_ch3_furnace():
    """3章ステージ9・12（溶鉱炉・山の王座）「炉の鼓動」（試作B から）：レの短調・132・32小節（約58秒）で切れ目なくくり返す。
    1〜8 休まず動く工房：はじく低い弦が16分で走り続け、金床が重く速く打ち、男声合唱が力強く唱える・金管の短い叫び・炉の火 →
    9〜16 金管の角笛が旋律を吹き、男声が5度で重なる・太鼓が増える → 17〜24 溶けた鉄（ソ→ラ♭…）：刻みが8分に落ち、太鼓は半分の速さで重く、ふいごの息・金管が低くうなる →
    25〜32 唱えと金管が一緒に、全部の太鼓で頭へ"""
    s = Song(132, 32)
    roots = FURN_A + FURN_A + FURN_C + FURN_A
    L = 32 * 4 * s.beat
    s.add(0, drone(hz('D2'), L + 1, 0.4), 0.0)
    for b, r in enumerate(roots):
        st = b * 4; f = hz(r); sec = b // 8
        if sec == 2:
            for i in range(8): s.add(st + i * 0.5, pizz(f * 2 * (1, 2)[i % 2], 0.34 if i % 2 == 0 else 0.22), -0.1)
            s.add(st, war_drum(0.52), 0.0); s.add(st + 2.5, war_drum(0.32), 0.0)
            s.add(st + 1, forge(0.24, 480), 0.3)
            s.add(st + 3, bellows(0.07), -0.4)
            s.add(st, dwarf_choir(f * 2, 4.0 * s.beat, 0.07, 'u', 0.5), 0.2); s.add(st, dwarf_choir(f * 3, 4.0 * s.beat, 0.05, 'u', 0.5), -0.3)
        else:
            for i in range(16):
                s.add(st + i * 0.25, pizz(f * 2 * (1, 1, 2, 1)[i % 4], 0.3 if i % 4 == 0 else 0.18), -0.1)
            s.add(st, war_drum(0.45), 0.0); s.add(st + 1.5, war_drum(0.25), 0.0); s.add(st + 2, war_drum(0.36), 0.0); s.add(st + 3.5, war_drum(0.22), 0.0)
            if sec in (1, 3): s.add(st + 0.75, war_drum(0.16), 0.0); s.add(st + 2.75, war_drum(0.16), 0.0)
            for p in (1, 3): s.add(st + p, forge(0.22, 560), 0.35)
            for p in (1.75, 3.75): s.add(st + p, forge(0.12, 700), -0.35)
        s.add(st, cello(f * 2, 4.0 * s.beat, 0.18), -0.1)
        if b == 31:
            for p in (3.25, 3.5, 3.75): s.add(st + p, war_drum(0.2), 0.0)
    for base in (0, 96):
        for p, nn, l in FURN_CHANT:
            g = 1.0 if base == 0 else 1.5
            s.add(base + p, dwarf_choir(hz(nn), l * s.beat * 0.95, 0.12 * g, 'o', 0.05), 0.0)
            s.add(base + p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.07 * g, 'u', 0.05), 0.0)
            if base == 96:
                s.add(base + p, brass(hz(nn), l * s.beat * 0.95, 0.18), 0.25)
                s.add(base + p, brass(hz(nn) / 2, l * s.beat * 0.95, 0.1), -0.25)
        for p in (7, 15, 23, 31):   # 金管の叫び
            s.add(base + p, brass(hz('D4'), 0.4 * s.beat, 0.14), 0.3); s.add(base + p + 0.5, brass(hz('A3'), 0.4 * s.beat, 0.14), 0.3)
    melB = [(0, 'A3', 1.5), (1.5, 'D4', .5), (2, 'D4', 1), (3, 'E4', 1), (4, 'F4', 2), (6, 'E4', 1), (7, 'D4', 1), (8, 'C4', 1.5), (9.5, 'D4', .5), (10, 'E4', 1), (11, 'G4', 1), (12, 'A4', 4),
            (16, 'A4', 1.5), (17.5, 'G4', .5), (18, 'F4', 1), (19, 'D4', 1), (20, 'C4', 1), (21, 'D4', 1), (22, 'F4', 2), (24, 'G4', 1), (25, 'F4', 1), (26, 'E4', 1), (27, 'C#4', 1), (28, 'D4', 4)]
    for p, nn, l in melB:   # 9〜16：金管の旋律、男声が5度下で（25〜32 でも金管が重なる）
        s.add(32 + p, brass(hz(nn), l * s.beat * 0.95, 0.15), 0.15)
        s.add(32 + p, dwarf_choir(hz(nn) / 1.5, l * s.beat * 0.95, 0.08, 'o', 0.05), -0.1)
        s.add(96 + p, brass(hz(nn), l * s.beat * 0.95, 0.13), 0.35)
    groan = [(0, 'G3', 3), (3, 'Ab3', 1), (4, 'G3', 2), (6, 'D3', 2), (8, 'Eb3', 2), (10, 'C3', 2), (12, 'D3', 4),
             (16, 'Eb3', 2), (18, 'F3', 1), (19, 'G3', 1), (20, 'Ab3', 3), (23, 'G3', 1), (24, 'F3', 2), (26, 'Eb3', 2), (28, 'C#3', 4)]
    for p, nn, l in groan:   # 17〜24：金管が低くうなる
        s.add(64 + p, brass(hz(nn), l * s.beat * 0.95, 0.2, 0.2), 0.1)
    s.add(0, fire(L + 3.0, 0.045), -0.4)
    s.add(64, rumble(5.0, 0.22), 0.0)
    return s.render(0.34, 2.8)



# ── 3章ステージ4（第一坑道）のボス「鉱山の親方」の試作：大地砕き（地割れの戦鎚）・大落盤（岩が順に落ちる）。坑道の労働歌（ミの短調・108）から切り替わる ──
def rockfall(vel=0.3):
    """岩が崩れ落ちる「ゴロゴロ…ドン」：小さな岩が続けて当たり、最後に大きな岩"""
    n = n_of(1.6); out = np.zeros(n)
    for i in range(7):
        t = i * 0.12 + rng.uniform(0, 0.05)
        h = war_drum(rng.uniform(0.2, 0.45)) if i == 6 else pick(rng.uniform(0.15, 0.3)) * 0.8
        j = int(t * SR); m = h[:n - j]; out[j:j + len(m)] += m
    return lp(out / (np.abs(out).max() + 1e-9), 3000, 2) * vel


@song('sketch_ch3_foreman_a')
def sketch_ch3_foreman_a():
    """A 親方の号令：坑道を仕切る親方の2拍子の激しい行進。金管が号令のように鋭く、男声が「オウ！」と応え、戦鎚の一撃（戦太鼓と金床が同時に）（ミの短調・138）"""
    s = Song(138, 8)
    roots = ['E2', 'E2', 'G2', 'D2', 'E2', 'C2', 'D2', 'B1']
    s.add(0, drone(hz('E2'), 32 * s.beat + 1, 0.4), 0.0)
    for b, r in enumerate(roots):
        st = b * 4; f = hz(r)
        for p in (0, 1, 2, 3): s.add(st + p, war_drum(0.42 if p % 2 == 0 else 0.3), 0.0)
        s.add(st, forge(0.24, 520), 0.3); s.add(st + 2, forge(0.2, 520), 0.3)   # 戦鎚の一撃
        for p in (0.5, 1.5, 2.5, 3.5): s.add(st + p, pick(0.1), -0.35)
        for i in range(8): s.add(st + i * 0.5, pizz(f * 2 * (1, 2)[i % 2], 0.36 if i % 2 == 0 else 0.24), -0.1)
        s.add(st, cello(f * 2, 4.0 * s.beat, 0.2), -0.1)
    calls = [(0, ['E4', 'E4', 'B4']), (8, ['G4', 'G4', 'D5']), (16, ['E4', 'G4', 'B4']), (24, ['D4', 'F#4', 'B4'])]
    for p, notes in calls:   # 号令
        for i, nn in enumerate(notes): s.add(p + i * 0.5, brass(hz(nn), (0.4 if i < 2 else 1.4) * s.beat, 0.17), 0.25)
        for q in (2.5, 3.5): s.add(p + q, dwarf_choir(hz('E3'), 0.4 * s.beat, 0.14, 'a', 0.02), -0.15)   # 「オウ！」
    mel = [(4, 'B3', 1), (5, 'D4', 1), (6, 'E4', 2), (12, 'F#4', 1), (13, 'E4', 1), (14, 'D4', 2), (20, 'G4', 1), (21, 'F#4', 1), (22, 'E4', 2), (28, 'D#4', 4)]
    for p, nn, l in mel:
        s.add(p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.12, 'o', 0.06), 0.0)
        s.add(p, brass(hz(nn) / 2, l * s.beat * 0.95, 0.1), -0.2)
    return s.render(0.34, 2.8)


@song('sketch_ch3_foreman_b')
def sketch_ch3_foreman_b():
    """B 大落盤：岩が崩れ落ちる重い6拍子。戦太鼓が転がり落ちるように連なり、崩れる岩の音・地鳴り、金管の角笛が不吉に、男声が「ウー」と低く（ミの短調・8分＝216）"""
    s = Song(216, 8, beats=12)
    roots = ['E2', 'E2', 'C2', 'B1', 'E2', 'F2', 'D2', 'B1']
    s.add(0, drone(hz('E2'), 8 * 12 * s.beat + 1, 0.4), 0.0)
    for b, r in enumerate(roots):
        st = b * 12; f = hz(r)
        for p, v in ((0, 0.5), (6, 0.4), (9, 0.26), (10, 0.3), (11, 0.34)):   # 転がり落ちる太鼓
            s.add(st + p, war_drum(v), 0.0)
        s.add(st + 3, forge(0.2, 500), 0.3)
        for i in range(12):
            if i % 3 != 1: s.add(st + i, pizz(f * 2 * (1, 1, 1.5)[i % 3], 0.34 if i % 3 == 0 else 0.22), -0.1)
        s.add(st, cello(f * 2, 12 * s.beat, 0.2), -0.1)
        s.add(st, dwarf_choir(f * 2, 12 * s.beat, 0.06, 'u', 0.5), 0.2); s.add(st, dwarf_choir(f * 3, 12 * s.beat, 0.045, 'u', 0.5), -0.3)
        if b % 2 == 1: s.add(st + 5, rockfall(0.3), rng.uniform(-0.5, 0.5))
    mel = [(0, 'B3', 6), (6, 'C4', 3), (9, 'B3', 3), (12, 'G3', 6), (18, 'F#3', 6), (24, 'E3', 3), (27, 'G3', 3), (30, 'B3', 3), (33, 'C4', 3), (36, 'B3', 12),
           (48, 'E4', 6), (54, 'D4', 3), (57, 'C4', 3), (60, 'B3', 6), (66, 'A3', 3), (69, 'C4', 3), (72, 'B3', 6), (78, 'F4', 6), (84, 'D#4', 12)]
    for p, nn, l in mel:
        s.add(p, brass(hz(nn), l * s.beat * 0.95, 0.17, 0.15), 0.1)
    for p in (0, 48): s.add(p, rumble(5.0, 0.24), 0.0)
    return s.render(0.38, 3.0)


@song('sketch_ch3_foreman_c')
def sketch_ch3_foreman_c():
    """C 大地砕き：戦鎚で大地を叩き割る。「3・3・2」の重い打撃に、ぴたりと止まる間（地割れ）。金管の太い和音が打撃に合わせて鳴り、男声合唱が力強く歌う（ミの短調・120）"""
    s = Song(120, 8)
    roots = ['E2', 'E2', 'C2', 'D2', 'E2', 'A1', 'C2', 'B1']
    s.add(0, drone(hz('E2'), 32 * s.beat + 1, 0.4), 0.0)
    for b, r in enumerate(roots):
        st = b * 4; f = hz(r)
        stop = b % 4 == 3   # 4小節ごとに、地割れのように後半で止まる
        hits = (0, 1.5, 3) if not stop else (0, 1.5)
        for p in hits:   # 3・3・2 の打撃
            s.add(st + p, war_drum(0.5), 0.0); s.add(st + p, forge(0.18, 500), 0.3)
            for m, pan in ((2, -0.35), (3, 0.35)): s.add(st + p, brass(f * m, 0.9 * s.beat, 0.09), pan)
            s.add(st + p, pizz(f * 2, 0.42), -0.1)
        if not stop:
            for p in (0.5, 1, 2, 2.5, 3.5): s.add(st + p, pick(0.1), -0.35)
            s.add(st, cello(f * 2, 4.0 * s.beat, 0.18), -0.1)
        else:
            s.add(st + 2.5, rumble(2.5, 0.22), 0.0)
    mel = [(0, 'E3', 1.5), (1.5, 'G3', 1.5), (3, 'B3', 1), (4, 'A3', 1.5), (5.5, 'G3', 1.5), (7, 'F#3', 1), (8, 'G3', 1.5), (9.5, 'B3', 1.5), (11, 'E4', 1),
           (16, 'E4', 1.5), (17.5, 'D4', 1.5), (19, 'B3', 1), (20, 'A3', 1.5), (21.5, 'C4', 1.5), (23, 'E4', 1), (24, 'D4', 1.5), (25.5, 'B3', 1.5), (27, 'D#4', 1)]
    for p, nn, l in mel:
        s.add(p, dwarf_choir(hz(nn), l * s.beat * 0.95, 0.12, 'o', 0.05), 0.0)
        s.add(p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.07, 'u', 0.05), 0.0)
    return s.render(0.36, 3.0)



# ── 鉱山の親方：A「親方の号令」と C「大地砕き」を合わせた試作（2026-11-09）──
FOREMAN_ROOTS = ['E2', 'E2', 'G2', 'D2', 'E2', 'C2', 'D2', 'B1']
FOREMAN_CALLS = [(0, ['E4', 'E4', 'B4']), (8, ['G4', 'G4', 'D5']), (16, ['E4', 'G4', 'B4']), (24, ['D4', 'F#4', 'B4'])]
FOREMAN_SMASH_MEL = [(0, 'E3', 1.5), (1.5, 'G3', 1.5), (3, 'B3', 1), (4, 'A3', 1.5), (5.5, 'G3', 1.5), (7, 'F#3', 1), (8, 'G3', 1.5), (9.5, 'B3', 1.5), (11, 'E4', 1),
                     (16, 'E4', 1.5), (17.5, 'D4', 1.5), (19, 'B3', 1), (20, 'A3', 1.5), (21.5, 'C4', 1.5), (23, 'E4', 1), (24, 'D4', 1.5), (25.5, 'B3', 1.5), (27, 'D#4', 1)]


def foreman_march(s, st, f):
    """号令の行進の1小節：毎拍の戦太鼓・戦鎚の一撃（1・3拍目）・裏拍のつるはし・はじく低い弦の8分"""
    for p in (0, 1, 2, 3): s.add(st + p, war_drum(0.42 if p % 2 == 0 else 0.3), 0.0)
    s.add(st, forge(0.24, 520), 0.3); s.add(st + 2, forge(0.2, 520), 0.3)
    for p in (0.5, 1.5, 2.5, 3.5): s.add(st + p, pick(0.1), -0.35)
    for i in range(8): s.add(st + i * 0.5, pizz(f * 2 * (1, 2)[i % 2], 0.36 if i % 2 == 0 else 0.24), -0.1)
    s.add(st, cello(f * 2, 4.0 * s.beat, 0.2), -0.1)


def foreman_smash(s, st, f, stop):
    """大地砕きの1小節：「3・3・2」の重い打撃（金管の太い和音つき）。stop なら後半で止まる（地割れ）"""
    for p in ((0, 1.5, 3) if not stop else (0, 1.5)):
        s.add(st + p, war_drum(0.52), 0.0); s.add(st + p, forge(0.2, 500), 0.3)
        for m, pan in ((2, -0.35), (3, 0.35)): s.add(st + p, brass(f * m, 0.9 * s.beat, 0.1), pan)
        s.add(st + p, pizz(f * 2, 0.42), -0.1)
    if stop: s.add(st + 2.5, rumble(2.5, 0.22), 0.0)
    else:
        for p in (0.5, 1, 2, 2.5, 3.5): s.add(st + p, pick(0.1), -0.35)
        s.add(st, cello(f * 2, 4.0 * s.beat, 0.18), -0.1)


def foreman_calls(s, base=0, g=1.0):
    for p, notes in FOREMAN_CALLS:   # 号令と「オウ！」
        for i, nn in enumerate(notes): s.add(base + p + i * 0.5, brass(hz(nn), (0.4 if i < 2 else 1.4) * s.beat, 0.17 * g), 0.25)
        for q in (2.5, 3.5): s.add(base + p + q, dwarf_choir(hz('E3'), 0.4 * s.beat, 0.14 * g, 'a', 0.02), -0.15)


@song('sketch_ch3_foreman_ac1')
def sketch_ch3_foreman_ac1():
    """A＋C その1「号令と一撃」：号令の行進（2拍子・号令の金管・「オウ！」）を土台に、4小節ごとの終わりに大地砕きの「3・3・2」の打撃と、地割れのように止まる間（ミの短調・132）"""
    s = Song(132, 8)
    s.add(0, drone(hz('E2'), 32 * s.beat + 1, 0.4), 0.0)
    for b, r in enumerate(FOREMAN_ROOTS):
        f = hz(r)
        if b % 4 == 3: foreman_smash(s, b * 4, f, True)
        elif b % 4 == 2: foreman_smash(s, b * 4, f, False)
        else: foreman_march(s, b * 4, f)
    foreman_calls(s)
    for p, nn, l in [(4, 'B3', 1), (5, 'D4', 1), (6, 'E4', 2), (20, 'G4', 1), (21, 'F#4', 1), (22, 'E4', 2)]:
        s.add(p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.12, 'o', 0.06), 0.0); s.add(p, brass(hz(nn) / 2, l * s.beat * 0.95, 0.1), -0.2)
    for p, nn, l in FOREMAN_SMASH_MEL:   # 打撃の所は男声が力強く
        if 8 <= p % 16 < 16:
            s.add(p, dwarf_choir(hz(nn), l * s.beat * 0.95, 0.12, 'o', 0.05), 0.0); s.add(p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.07, 'u', 0.05), 0.0)
    return s.render(0.35, 2.9)


@song('sketch_ch3_foreman_ac2')
def sketch_ch3_foreman_ac2():
    """A＋C その2「大地を砕く号令」：大地砕きの「3・3・2」の重い打撃を土台に、男声合唱の力強い旋律、そのすき間に親方の号令（金管）と「オウ！」が入る。4小節ごとに地割れの間（ミの短調・126）"""
    s = Song(126, 8)
    s.add(0, drone(hz('E2'), 32 * s.beat + 1, 0.4), 0.0)
    for b, r in enumerate(FOREMAN_ROOTS):
        foreman_smash(s, b * 4, hz(r), b % 4 == 3)
        for p in (1, 2.5): s.add(b * 4 + p, war_drum(0.24), 0.0)   # 号令の行進の勢い
    for p, nn, l in FOREMAN_SMASH_MEL:
        s.add(p, dwarf_choir(hz(nn), l * s.beat * 0.95, 0.12, 'o', 0.05), 0.0); s.add(p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.07, 'u', 0.05), 0.0)
    for p, notes in ((12, ['E4', 'E4', 'B4']), (28, ['D4', 'F#4', 'B4'])):   # すき間の号令
        for i, nn in enumerate(notes): s.add(p + i * 0.5, brass(hz(nn), (0.4 if i < 2 else 1.4) * s.beat, 0.17), 0.25)
        for q in (2.5, 3.5): s.add(p + q, dwarf_choir(hz('E3'), 0.4 * s.beat, 0.14, 'a', 0.02), -0.15)
    return s.render(0.36, 3.0)



# ── 3章ステージ4（第一坑道）のボス「鉱山の親方」：A＋C その1「号令と一撃」を仕上げる ──
FOREMAN_C = ['C2', 'C2', 'D2', 'B1', 'C2', 'A1', 'D2', 'B1']


@song('bgm_boss_ch3_s4')
def bgm_boss_ch3_s4():
    """3章ステージ4（第一坑道）のボス「鉱山の親方」「号令と一撃」（試作A 親方の号令と C 大地砕きを合わせた その1 から）：ミの短調・132・32小節（約58秒）で切れ目なくくり返す。坑道の労働歌から登場で2秒かけて切り替わる。
    1〜8 号令の行進（毎拍の戦太鼓・戦鎚の一撃・号令の金管・「オウ！」）、4小節ごとの終わりに大地砕きの「3・3・2」の打撃と、地割れのように止まる間 →
    9〜16 男声合唱が力強い旋律、号令が応える → 17〜24 大落盤（ド→レ→シ…）：毎小節が重い打撃になり、岩が崩れ落ち、地鳴り・金管が不吉に長く →
    25〜32 号令・男声・金管が全部重なる。頭へ"""
    s = Song(132, 32)
    roots = FOREMAN_ROOTS + FOREMAN_ROOTS + FOREMAN_C + FOREMAN_ROOTS
    L = 32 * 4 * s.beat
    s.add(0, drone(hz('E2'), L + 1, 0.4), 0.0)
    for b, r in enumerate(roots):
        f = hz(r); st = b * 4; sec = b // 8
        if sec == 2:
            foreman_smash(s, st, f, b % 4 == 3)
            for p in (1, 2.5): s.add(st + p, war_drum(0.26), 0.0)
            if b % 2 == 0: s.add(st + 3.2, rockfall(0.32), rng.uniform(-0.5, 0.5))
            s.add(st, dwarf_choir(f * 2, 4.0 * s.beat, 0.07, 'u', 0.4), 0.2)
        elif b % 4 == 3: foreman_smash(s, st, f, True)
        elif b % 4 == 2: foreman_smash(s, st, f, False)
        else: foreman_march(s, st, f)
        if sec == 3 and b % 4 < 2: s.add(st, brass(f * 3, 3.5 * s.beat, 0.07), 0.3)
    for base, g in ((0, 1.3), (32, 1.0), (96, 1.0)):
        foreman_calls(s, base, g)
    for p, nn, l in [(4, 'B3', 1), (5, 'D4', 1), (6, 'E4', 2), (20, 'G4', 1), (21, 'F#4', 1), (22, 'E4', 2)]:
        s.add(p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.16, 'o', 0.06), 0.0); s.add(p, brass(hz(nn) / 2, l * s.beat * 0.95, 0.13), -0.2)
    for p, nn, l in FOREMAN_SMASH_MEL:
        if 8 <= p % 16 < 16:   # 1〜8：打撃の所は男声が力強く
            s.add(p, dwarf_choir(hz(nn), l * s.beat * 0.95, 0.15, 'o', 0.05), 0.0); s.add(p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.07, 'u', 0.05), 0.0)
        for base, g in ((32, 1.2), (96, 1.3)):   # 9〜16・25〜32：男声合唱の旋律
            s.add(base + p, dwarf_choir(hz(nn), l * s.beat * 0.95, 0.12 * g, 'o', 0.05), 0.0); s.add(base + p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.07 * g, 'u', 0.05), 0.0)
        s.add(96 + p, brass(hz(nn), l * s.beat * 0.95, 0.1), -0.25)
    omen = [(0, 'G3', 8), (8, 'A3', 8), (16, 'F#3', 6), (22, 'G3', 2), (24, 'F3', 4), (28, 'D#3', 4)]
    for p, nn, l in omen:   # 17〜24：金管が不吉に
        s.add(64 + p, brass(hz(nn), l * s.beat * 0.95, 0.2, 0.3), 0.1)
        s.add(64 + p, brass(hz(nn) / 2, l * s.beat * 0.95, 0.12, 0.3), -0.1)
    for p in (64, 80): s.add(p, rumble(5.0, 0.24), 0.0)
    return s.render(0.35, 2.9)



# ── 3章ステージ8（炉の広場）のボス「鍛冶の名工」＋弟子たちの試作：不壊の盾（飛んで回る盾）・焼き入れ。酒場の歌（レの長調・3拍子・150）から切り替わる ──
def steam(vel=0.08, dur=0.9):
    """焼き入れの湯気「ジュワッ」：赤い鉄を水に入れた時の、はじける泡とシューという息（耳に刺さる帯は強く抑える）"""
    import make_se
    n = n_of(dur); t = np.arange(n) / SR
    env = np.clip(t / 0.02, 0, 1) * np.exp(-t / (dur * 0.35))
    hiss = bp(noise(dur), 1200, 6000) * env
    c = make_se.crackle(dur, 400 * env + 20, env, (0.2, 0.8), 4000, 600)
    x = lp(make_se.tame(hiss * 0.6 + c * 0.5, 16), 4500, 2)
    return x / (np.abs(x).max() + 1e-9) * vel


@song('sketch_ch3_smith_a')
def sketch_ch3_smith_a():
    """A 名工の槌：名工が打ち、弟子たちが少し遅れて同じ形を打ち返す（高さの違う金床のかけ合い）。ぴたりと揃った4拍子・金管の角笛が誇り高く、男声合唱が支える（レの短調・120）"""
    s = Song(120, 8)
    roots = ['D2', 'D2', 'Bb1', 'C2', 'D2', 'F2', 'G1', 'A1']
    s.add(0, drone(hz('D2'), 32 * s.beat + 1, 0.4), 0.0)
    pat = (0, 0.75, 1.5, 2, 3)
    for b, r in enumerate(roots):
        st = b * 4; f = hz(r)
        for p in pat: s.add(st + p, forge(0.22 if p == 0 else 0.16, 540), 0.3)   # 名工
        for p in pat: s.add(st + p + 0.5, forge(0.1, 760), -0.35)   # 弟子たち
        s.add(st, war_drum(0.44), 0.0); s.add(st + 2, war_drum(0.34), 0.0); s.add(st + 3.5, war_drum(0.2), 0.0)
        for p in (0, 1, 2, 3): s.add(st + p, pizz(f * 2, 0.36 if p % 2 == 0 else 0.26), -0.1)
        s.add(st, cello(f * 2, 4.0 * s.beat, 0.18), -0.1)
        s.add(st, dwarf_choir(f * 3, 4.0 * s.beat, 0.05, 'o', 0.3), -0.25)
    mel = [(0, 'A3', 1.5), (1.5, 'D4', .5), (2, 'D4', 1), (3, 'E4', 1), (4, 'F4', 1), (5, 'G4', 1), (6, 'A4', 2), (8, 'G4', 1), (9, 'F4', 1), (10, 'E4', 1), (11, 'C4', 1), (12, 'D4', 4),
           (16, 'F4', 1.5), (17.5, 'G4', .5), (18, 'A4', 1), (19, 'D5', 1), (20, 'C5', 1), (21, 'A4', 1), (22, 'F4', 2), (24, 'G4', 1), (25, 'F4', 1), (26, 'E4', 1), (27, 'C#4', 1), (28, 'D4', 4)]
    for p, nn, l in mel:
        s.add(p, brass(hz(nn), l * s.beat * 0.95, 0.17), 0.1)
        s.add(p, brass(hz(nn) / 2, l * s.beat * 0.95, 0.09), -0.1)
    return s.render(0.34, 2.8)


@song('sketch_ch3_smith_b')
def sketch_ch3_smith_b():
    """B 焼き入れ：真っ赤な鉄を打ち、水に入れて「ジュワッ」と湯気が上がる。速く激しい4拍子、はじく低い弦の16分、金管の鋭い和音が打撃に合わせ、男声が唱える（ニの短調・144）"""
    s = Song(144, 8)
    roots = ['D2', 'D2', 'C2', 'D2', 'Bb1', 'C2', 'A1', 'A1']
    s.add(0, drone(hz('D2'), 32 * s.beat + 1, 0.4), 0.0)
    for b, r in enumerate(roots):
        st = b * 4; f = hz(r)
        for i in range(16): s.add(st + i * 0.25, pizz(f * 2 * (1, 2, 1.5, 2)[i % 4], 0.28 if i % 4 == 0 else 0.17), -0.1)
        for p, v in ((0, 0.46), (1, 0.28), (1.5, 0.22), (2, 0.38), (3, 0.28), (3.5, 0.24)): s.add(st + p, war_drum(v), 0.0)
        for p in (0, 1.5, 2, 3.5): s.add(st + p, forge(0.18, 600), 0.3)
        for p in (0, 1.5): 
            for m, pan in ((2, -0.35), (3, 0.35)): s.add(st + p, brass(f * m, 0.6 * s.beat, 0.1), pan)
        if b % 2 == 1: s.add(st + 2.5, steam(0.09), rng.uniform(-0.5, 0.5))   # 焼き入れ
        s.add(st, cello(f * 2, 4.0 * s.beat, 0.17), -0.1)
    chant = [(0, 'D3', 1), (1, 'F3', 1), (2, 'A3', 2), (4, 'G3', 1), (5, 'F3', 1), (6, 'E3', 2), (8, 'D3', 1), (9, 'F3', 1), (10, 'Bb3', 2), (12, 'A3', 4),
             (16, 'A3', 1), (17, 'C4', 1), (18, 'D4', 2), (20, 'C4', 1), (21, 'Bb3', 1), (22, 'A3', 2), (24, 'G3', 1), (25, 'F3', 1), (26, 'E3', 2), (28, 'C#3', 4)]
    for p, nn, l in chant:
        s.add(p, dwarf_choir(hz(nn), l * s.beat * 0.95, 0.12, 'o', 0.05), 0.0); s.add(p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.07, 'u', 0.05), 0.0)
    return s.render(0.32, 2.6)


@song('sketch_ch3_smith_c')
def sketch_ch3_smith_c():
    """C 不壊の盾：飛んで回る盾のように、はじく低い弦と金床が渦を巻く6拍子。金管の角笛と男声合唱が堂々と歌い、戦太鼓は大きな拍で重く（ニの短調・8分＝252）"""
    s = Song(252, 8, beats=12)
    roots = ['D2', 'Bb1', 'C2', 'A1', 'D2', 'G1', 'Bb1', 'A1']
    s.add(0, drone(hz('D2'), 8 * 12 * s.beat + 1, 0.4), 0.0)
    for b, r in enumerate(roots):
        st = b * 12; f = hz(r)
        for i in range(12):   # 渦を巻く刻み
            s.add(st + i, pizz(f * 2 * (1, 1.5, 2, 2.5, 2, 1.5)[i % 6], 0.32 if i % 3 == 0 else 0.2), -0.3 + 0.6 * ((i % 6) / 5))
        for p in (0, 6): s.add(st + p, war_drum(0.46 if p == 0 else 0.36), 0.0)
        s.add(st + 9, war_drum(0.22), 0.0)
        for p in (3, 9): s.add(st + p, forge(0.18, 560), 0.35)
        for p in (4.5, 10.5): s.add(st + p, forge(0.1, 780), -0.35)
        s.add(st, cello(f * 2, 12 * s.beat, 0.19), -0.1)
        s.add(st, dwarf_choir(f * 3, 12 * s.beat, 0.05, 'o', 0.4), 0.25)
    mel = [(0, 'A3', 6), (6, 'D4', 3), (9, 'E4', 3), (12, 'F4', 6), (18, 'E4', 3), (21, 'D4', 3), (24, 'C4', 3), (27, 'D4', 3), (30, 'E4', 3), (33, 'G4', 3), (36, 'A4', 12),
           (48, 'A4', 6), (54, 'G4', 3), (57, 'F4', 3), (60, 'G4', 6), (66, 'D4', 6), (72, 'F4', 3), (75, 'E4', 3), (78, 'D4', 6), (84, 'C#4', 12)]
    for p, nn, l in mel:
        s.add(p, brass(hz(nn), l * s.beat * 0.95, 0.16), 0.1)
        s.add(p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.1, 'o', 0.08), -0.1)
    return s.render(0.36, 3.0)



# ── 3章ステージ8（炉の広場）のボス「鍛冶の名工」＋弟子たち：試作A「名工の槌」を仕上げる ──
SMITH_A = ['D2', 'D2', 'Bb1', 'C2', 'D2', 'F2', 'G1', 'A1']
SMITH_C = ['G1', 'G1', 'Eb2', 'F2', 'G1', 'Bb1', 'C2', 'A1']
SMITH_PAT = (0, 0.75, 1.5, 2, 3)
SMITH_MEL = [(0, 'A3', 1.5), (1.5, 'D4', .5), (2, 'D4', 1), (3, 'E4', 1), (4, 'F4', 1), (5, 'G4', 1), (6, 'A4', 2), (8, 'G4', 1), (9, 'F4', 1), (10, 'E4', 1), (11, 'C4', 1), (12, 'D4', 4),
             (16, 'F4', 1.5), (17.5, 'G4', .5), (18, 'A4', 1), (19, 'D5', 1), (20, 'C5', 1), (21, 'A4', 1), (22, 'F4', 2), (24, 'G4', 1), (25, 'F4', 1), (26, 'E4', 1), (27, 'C#4', 1), (28, 'D4', 4)]


@song('bgm_boss_ch3_s8')
def bgm_boss_ch3_s8():
    """3章ステージ8（炉の広場）のボス「鍛冶の名工」＋弟子たち「名工の槌」（試作A から）：ニの短調・120・32小節（約1分4秒）で切れ目なくくり返す。酒場の歌（3拍子）から登場で2秒かけて切り替わる（ぴたりと揃った4拍子に変える）。
    1〜8 名工が金床を打ち、弟子たちが少し遅れて同じ形を打ち返す・金管の角笛が誇り高く旋律 →
    9〜16 弟子たちの打ち返しが大きく、男声合唱が旋律を歌い金管が応える → 17〜24 焼き入れ（ソ→ミ♭…）：太鼓が半分の速さで重く、赤い鉄を水に入れる湯気・男声の「ウー」・金管が低く →
    25〜32 名工と弟子たちが揃って打ち、金管と男声が一緒に。頭へ"""
    s = Song(120, 32)
    roots = SMITH_A + SMITH_A + SMITH_C + SMITH_A
    L = 32 * 4 * s.beat
    s.add(0, drone(hz('D2'), L + 1, 0.4), 0.0)
    for b, r in enumerate(roots):
        st = b * 4; f = hz(r); sec = b // 8
        if sec == 2:
            s.add(st, war_drum(0.5), 0.0); s.add(st + 2.5, war_drum(0.3), 0.0)
            s.add(st, forge(0.24, 520), 0.3); s.add(st + 2, forge(0.16, 520), 0.3); s.add(st + 2.5, forge(0.1, 760), -0.35)
            if b % 2 == 1: s.add(st + 3, steam(0.09), rng.uniform(-0.5, 0.5))   # 焼き入れ
            for p in (0, 2): s.add(st + p, pizz(f * 2, 0.4), -0.1)
            s.add(st, dwarf_choir(f * 2, 4.0 * s.beat, 0.08, 'u', 0.4), 0.2); s.add(st, dwarf_choir(f * 3, 4.0 * s.beat, 0.06, 'u', 0.4), -0.3)
        else:
            appr = {0: 0.1, 1: 0.15, 3: 0.14}[sec]
            for p in SMITH_PAT: s.add(st + p, forge(0.22 if p == 0 else 0.16, 540), 0.3)   # 名工
            for p in SMITH_PAT: s.add(st + p + 0.5, forge(appr, 760), -0.35)   # 弟子たち
            if sec == 3:
                for p in SMITH_PAT: s.add(st + p, forge(0.1, 680), -0.1)   # 揃って打つ
            s.add(st, war_drum(0.44), 0.0); s.add(st + 2, war_drum(0.34), 0.0); s.add(st + 3.5, war_drum(0.2), 0.0)
            if sec != 0: s.add(st + 1, war_drum(0.2), 0.0)
            for p in (0, 1, 2, 3): s.add(st + p, pizz(f * 2, 0.36 if p % 2 == 0 else 0.26), -0.1)
            s.add(st, dwarf_choir(f * 3, 4.0 * s.beat, 0.05, 'o', 0.3), -0.25)
        s.add(st, cello(f * 2, 4.0 * s.beat, 0.18), -0.1)
        if b == 31:
            for p in (3.25, 3.75): s.add(st + p, forge(0.12, 760), -0.35)
    for p, nn, l in SMITH_MEL:   # 1〜8：金管
        s.add(p, brass(hz(nn), l * s.beat * 0.95, 0.2), 0.1); s.add(p, brass(hz(nn) / 2, l * s.beat * 0.95, 0.11), -0.1)
    for p, nn, l in SMITH_MEL:   # 9〜16：男声合唱が旋律、金管が応える
        s.add(32 + p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.15, 'o', 0.05), 0.0); s.add(32 + p, dwarf_choir(hz(nn) / 4, l * s.beat * 0.95, 0.07, 'u', 0.05), 0.0)
    for p, nn in ((6, 'A4'), (14, 'D4'), (22, 'F4'), (30, 'A4')):
        s.add(32 + p, brass(hz(nn), 1.8 * s.beat, 0.14), 0.3)
    low = [(0, 'G3', 4), (4, 'D3', 4), (8, 'Eb3', 4), (12, 'F3', 4), (16, 'G3', 4), (20, 'Bb3', 4), (24, 'A3', 4), (28, 'C#3', 4)]
    for p, nn, l in low:   # 17〜24：金管が低く
        s.add(64 + p, brass(hz(nn), l * s.beat * 0.95, 0.2, 0.25), 0.1); s.add(64 + p, brass(hz(nn) / 2, l * s.beat * 0.95, 0.12, 0.25), -0.1)
    for p, nn, l in SMITH_MEL:   # 25〜32：金管と男声が一緒に
        s.add(96 + p, brass(hz(nn), l * s.beat * 0.95, 0.18), 0.15)
        s.add(96 + p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.12, 'o', 0.05), -0.1)
    return s.render(0.34, 2.8)



# ── 3章ステージ12（山の王座）のボス「ドワーフの王」の試作：王の両刃（2周の回転斬り）・王家の戦旗・山の守り・総掛かりの号令。章の最後のボス ──
# 炉の鼓動（レの短調・4拍子・132）から登場で切り替わる。リズムは3拍子・速い6拍子・7拍子に変える
KING_THEME = [(0, 'D4', 3), (3, 'F4', 1.5), (4.5, 'E4', 1.5), (6, 'D4', 3), (9, 'A3', 3), (12, 'Bb3', 2), (14, 'C4', 1), (15, 'D4', 3), (18, 'E4', 3), (21, 'A3', 3)]   # 王の旋律（3拍子で書く）


@song('sketch_ch3_king_a')
def sketch_ch3_king_a():
    """A 山の王：重く荘厳な3拍子の王の讃歌。金管の角笛が和音で王の旋律を、男声合唱が全員で厚く、金床が鐘のように、戦太鼓が大きな拍で（ニの短調・84）"""
    s = Song(84, 16, beats=3)
    roots = ['D2', 'D2', 'Bb1', 'Bb1', 'F2', 'C2', 'G1', 'A1', 'D2', 'D2', 'Bb1', 'G1', 'F2', 'C2', 'A1', 'A1']
    thirds = {'D2': 'F3', 'Bb1': 'D3', 'F2': 'A3', 'C2': 'E3', 'G1': 'Bb2', 'A1': 'C#3'}
    s.add(0, drone(hz('D2'), 48 * s.beat + 1, 0.45), 0.0)
    for b, r in enumerate(roots):
        st = b * 3; f = hz(r)
        s.add(st, war_drum(0.48), 0.0); s.add(st + 2, war_drum(0.22), 0.0)
        if b % 2 == 0: s.add(st, forge(0.2, 480), 0.3)
        s.add(st, pizz(f * 2, 0.42), -0.1)
        s.add(st, cello(f * 2, 3.0 * s.beat, 0.22), -0.1)
        for ff, pan, v in ((f * 3, -0.35, 0.07), (hz(thirds[r]), 0.35, 0.06), (f * 4, 0.0, 0.06)):
            s.add(st, brass(ff, 2.8 * s.beat, v, 0.25), pan)
    for base in (0, 24):
        for p, nn, l in KING_THEME:
            s.add(base + p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.15, 'o', 0.1), 0.0)
            s.add(base + p, dwarf_choir(hz(nn) / 4, l * s.beat * 0.95, 0.08, 'u', 0.1), 0.0)
            s.add(base + p, brass(hz(nn) / 2, l * s.beat * 0.95, 0.12 if base == 0 else 0.15), 0.15)
    s.add(0, fire(48 * s.beat + 3.0, 0.035), -0.4)
    return s.render(0.42, 3.4)


@song('sketch_ch3_king_b')
def sketch_ch3_king_b():
    """B 総掛かりの号令：王が斧を掲げ、全軍がいっせいに攻めかかる。金管の号令の後、駆ける速い6拍子・戦太鼓の連打・男声合唱が鬨の声、金管が王の旋律を激しく（ニの短調・8分＝312）"""
    s = Song(312, 8, beats=12)
    roots = ['D2', 'D2', 'Bb1', 'C2', 'D2', 'F2', 'G1', 'A1']
    s.add(0, drone(hz('D2'), 8 * 12 * s.beat + 1, 0.4), 0.0)
    for b, r in enumerate(roots):
        st = b * 12; f = hz(r)
        for p, v in ((0, 0.5), (2, 0.24), (3, 0.36), (5, 0.24), (6, 0.46), (8, 0.24), (9, 0.36), (10, 0.26), (11, 0.3)):
            s.add(st + p, war_drum(v), 0.0)
        for p in (3, 9): s.add(st + p, forge(0.2, 540), 0.35)
        for i in range(12):
            if i % 3 != 1: s.add(st + i, pizz(f * 2 * (1, 1, 2)[i % 3], 0.36 if i % 3 == 0 else 0.24), -0.1)
        s.add(st, cello(f * 2, 12 * s.beat, 0.2), -0.1)
        s.add(st, dwarf_choir(f * 3, 12 * s.beat, 0.05, 'a', 0.3), 0.25)
    for i, nn in enumerate(['A3', 'A3', 'D4']):   # 号令
        s.add(i * 1.5, brass(hz(nn), (1.2 if i < 2 else 4.0) * s.beat, 0.2), 0.2)
    theme6 = [(12 + p * 2, nn, l * 2) for p, nn, l in KING_THEME] + [(60 + p * 1.5, nn, l * 1.5) for p, nn, l in KING_THEME[:7]]
    for p, nn, l in theme6:
        s.add(p, brass(hz(nn) / 2, l * s.beat * 0.95, 0.17), 0.15)
        s.add(p, brass(hz(nn) / 4, l * s.beat * 0.95, 0.1), -0.15)
    for p in (6, 30, 54, 78):   # 鬨の声
        s.add(p, dwarf_choir(hz('D3'), 2 * s.beat, 0.16, 'a', 0.02), 0.0); s.add(p, dwarf_choir(hz('A3'), 2 * s.beat, 0.1, 'a', 0.02), 0.0)
    return s.render(0.34, 2.8)


@song('sketch_ch3_king_c')
def sketch_ch3_king_c():
    """C 王の両刃：大斧が2周する回転斬りのように、つんのめる7拍子（2・2・3）。重い戦太鼓と金床、金管と男声合唱が王の旋律を力強く。山の守りのように地鳴りが支える（ニの短調・8分＝260）"""
    s = Song(260, 8, beats=14)   # 7拍子を2つで1小節（8分14個）
    roots = ['D2', 'Bb1', 'C2', 'A1', 'D2', 'G1', 'Bb1', 'A1']
    s.add(0, drone(hz('D2'), 8 * 14 * s.beat + 1, 0.4), 0.0)
    for b, r in enumerate(roots):
        st = b * 14; f = hz(r)
        for p, v in ((0, 0.5), (2, 0.3), (4, 0.4), (7, 0.46), (9, 0.3), (11, 0.4), (13, 0.2)):   # 2・2・3 を2回
            s.add(st + p, war_drum(v), 0.0)
        for p in (4, 11): s.add(st + p, forge(0.2, 520), 0.35)
        for p in (0, 2, 4, 7, 9, 11): s.add(st + p, pizz(f * 2 * (2 if p in (2, 9) else 1), 0.38), -0.1)
        for p in (5, 6, 12, 13): s.add(st + p, pick(0.09), -0.35)
        s.add(st, cello(f * 2, 14 * s.beat, 0.2), -0.1)
        s.add(st, dwarf_choir(f * 3, 14 * s.beat, 0.05, 'u', 0.4), 0.25)
    theme7 = [(0, 'D4', 4), (4, 'F4', 3), (7, 'E4', 4), (11, 'D4', 3), (14, 'A3', 7), (21, 'Bb3', 4), (25, 'C4', 3), (28, 'D4', 7), (35, 'E4', 4), (39, 'A3', 3),
              (56, 'F4', 4), (60, 'G4', 3), (63, 'A4', 7), (70, 'G4', 4), (74, 'F4', 3), (77, 'E4', 7), (84, 'D4', 4), (88, 'C#4', 3), (91, 'D4', 7), (98, 'E4', 7), (105, 'C#4', 7)]
    for p, nn, l in theme7:
        s.add(p, brass(hz(nn) / 2, l * s.beat * 0.95, 0.16), 0.15)
        s.add(p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.11, 'o', 0.06), -0.1)
    for p in (0, 56): s.add(p, rumble(5.0, 0.22), 0.0)
    return s.render(0.36, 3.0)



# ── 3章ステージ12（山の王座）のボス「ドワーフの王」：試作B「総掛かりの号令」を仕上げる ──
KING_A = ['D2', 'D2', 'Bb1', 'C2', 'D2', 'F2', 'G1', 'A1']
KING_C = ['G1', 'G1', 'Eb2', 'D2', 'C2', 'Bb1', 'Eb2', 'A1']


def king_bar(s, st, f, sec):
    """王の1小節（12/8）：駆ける戦太鼓・金床・はじく低い弦。17〜24（王の両刃）は大きな拍だけの重い打撃"""
    if sec == 2:
        for p, v in ((0, 0.55), (6, 0.48), (9, 0.24)): s.add(st + p, war_drum(v), 0.0)
        for p in (0, 6): s.add(st + p, forge(0.24, 480), 0.3)
        for p in (0, 3, 6, 9): s.add(st + p, pizz(f * 2, 0.42), -0.1)
        s.add(st, dwarf_choir(f * 2, 12 * s.beat, 0.08, 'u', 0.4), 0.2); s.add(st, dwarf_choir(f * 3, 12 * s.beat, 0.06, 'u', 0.4), -0.3)
    else:
        hits = ((0, 0.5), (2, 0.24), (3, 0.36), (5, 0.24), (6, 0.46), (8, 0.24), (9, 0.36), (10, 0.26), (11, 0.3))
        if sec == 3: hits = hits + ((1, 0.18), (4, 0.2), (7, 0.18))
        for p, v in hits: s.add(st + p, war_drum(v), 0.0)
        for p in (3, 9): s.add(st + p, forge(0.2, 540), 0.35)
        for i in range(12):
            if i % 3 != 1: s.add(st + i, pizz(f * 2 * (1, 1, 2)[i % 3], 0.36 if i % 3 == 0 else 0.24), -0.1)
        s.add(st, dwarf_choir(f * 3, 12 * s.beat, 0.05, 'a', 0.3), 0.25)
    s.add(st, cello(f * 2, 12 * s.beat, 0.2), -0.1)


@song('bgm_boss_ch3_s12')
def bgm_boss_ch3_s12():
    """3章ステージ12（山の王座）のボス「ドワーフの王」「総掛かりの号令」（試作B から）：ニの短調・駆ける速い6拍子（12/8・8分＝312）・32小節（約1分14秒）で切れ目なくくり返す。炉の鼓動（4拍子）から登場で2秒かけて切り替わる。
    1〜8 金管の号令の後、駆ける6拍子・戦太鼓の連打・鬨の声・金管が王の旋律を激しく →
    9〜16 王家の戦旗：男声合唱が全員で王の旋律を歌い、金管が応える → 17〜24 王の両刃（ソ→ミ♭…）：太鼓は大きな拍だけの重い打撃、金床、男声の「ウー」、金管が低く長く・地鳴り →
    25〜32 総掛かり：号令・王の旋律（金管と男声）・鬨の声・全部の太鼓。頭へ"""
    s = Song(312, 32, beats=12)
    roots = KING_A + KING_A + KING_C + KING_A
    L = 32 * 12 * s.beat
    s.add(0, drone(hz('D2'), L + 1, 0.4), 0.0)
    for b, r in enumerate(roots):
        king_bar(s, b * 12, hz(r), b // 8)
        if b == 31:
            for p in (10.5, 11, 11.5): s.add(b * 12 + p, war_drum(0.24), 0.0)
    for base in (0, 288):   # 号令
        for i, nn in enumerate(['A3', 'A3', 'D4']):
            s.add(base + i * 1.5, brass(hz(nn), (1.2 if i < 2 else 4.0) * s.beat, 0.22), 0.2)
    theme6 = [(12 + p * 2, nn, l * 2) for p, nn, l in KING_THEME] + [(60 + p * 1.5, nn, l * 1.5) for p, nn, l in KING_THEME[:7]]
    for base in (0, 288):
        g = 1.3 if base == 0 else 1.0
        for p, nn, l in theme6:
            s.add(base + p, brass(hz(nn) / 2, l * s.beat * 0.95, 0.17 * g), 0.15)
            s.add(base + p, brass(hz(nn) / 4, l * s.beat * 0.95, 0.1 * g), -0.15)
            if base == 0: s.add(base + p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.08, 'o', 0.06), 0.0)
            if base == 288: s.add(base + p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.11, 'o', 0.06), 0.0)
        for p in (6, 30, 54, 78):   # 鬨の声
            s.add(base + p, dwarf_choir(hz('D3'), 2 * s.beat, 0.16, 'a', 0.02), 0.0); s.add(base + p, dwarf_choir(hz('A3'), 2 * s.beat, 0.1, 'a', 0.02), 0.0)
    banner = [(p * 4, nn, l * 4) for p, nn, l in KING_THEME]
    for p, nn, l in banner:   # 9〜16：王家の戦旗（男声合唱が全員で）
        s.add(96 + p, dwarf_choir(hz(nn) / 2, l * s.beat * 0.95, 0.17, 'o', 0.1), 0.0)
        s.add(96 + p, dwarf_choir(hz(nn) / 4, l * s.beat * 0.95, 0.09, 'u', 0.1), 0.0)
    for p, nn in ((12, 'D4'), (36, 'A3'), (60, 'F4'), (84, 'E4')):
        s.add(96 + p, brass(hz(nn), 6 * s.beat, 0.15), 0.3)
    axe = [(0, 'G3', 24), (24, 'Eb3', 24), (48, 'C3', 24), (72, 'A2', 24)]
    for p, nn, l in axe:   # 17〜24：金管が低く長く
        s.add(192 + p, brass(hz(nn), l * s.beat * 0.95, 0.22, 0.3), 0.1); s.add(192 + p, brass(hz(nn) * 1.5, l * s.beat * 0.95, 0.12, 0.3), -0.2)
    for p in (192, 240): s.add(p, rumble(5.0, 0.24), 0.0)
    return s.render(0.34, 2.8)



# ━━━━━━━━━━ 4章「蒸気機関の雪国」（2026-11-09）━━━━━━━━━━
# 音のイメージ：雪原の冷たさ（チェレスタ・北の国のフィドル・吹雪）と、蒸気機関と歯車の工業（蒸気の息・時計の刻み・汽笛・蒸気オルガン）。陣形を組む兵の小太鼓
@song('sketch_ch4_instruments')
def sketch_ch4_instruments():
    """4章の楽器を順に：チェレスタ → 北の国のフィドル → 蒸気オルガン → 軍の小太鼓 → 蒸気の息と歯車の刻み → 汽笛（ニの短調・100）"""
    s = Song(100, 12)
    for i, nn in enumerate(['D5', 'F5', 'A5', 'E5', 'D5', 'A4', 'C5', 'D5']):
        s.add(i * 0.5, celesta(hz(nn), 0.25), 0.2)
    for p, nn, l in ((4, 'D4', 1), (5, 'E4', .5), (5.5, 'F4', .5), (6, 'A4', 1.5), (7.5, 'G4', .5)):
        s.add(p, fiddle(hz(nn), l * s.beat, 0.3), 0.0)
    for k, nn in enumerate(('D3', 'A3', 'F4')):
        s.add(8, organ(hz(nn), 7 * s.beat, 0.6), (-0.3, 0.3, 0.0)[k])
    for p in (16, 17, 18, 18.5, 18.75, 19):
        s.add(p, snare(0.25), 0.1)
    for i in range(16):
        s.add(20 + i * 0.5, piston(0.2 if i % 2 == 0 else 0.13), -0.3)
        s.add(20 + i * 0.5 + 0.25, tick(0.12, i % 2 == 0), 0.35)
    s.add(28, whistle(520, 2.5, 0.15), 0.0)
    return s.render(0.36, 3.0)


@song('sketch_ch4_march')
def sketch_ch4_march():
    """雪原の蒸気行進（4章の音の見本）：吹雪の中、蒸気機関の息と歯車の刻みが一定に進み、陣形を組む兵の小太鼓。蒸気オルガンの和音、北の国のフィドルが旋律、チェレスタが雪のように（ニの短調・112）"""
    s = Song(112, 8)
    prog = [('D3', 'A3', 'E4'), ('Bb2', 'F3', 'C4'), ('C3', 'G3', 'D4'), ('A2', 'E3', 'B3'), ('D3', 'A3', 'E4'), ('F3', 'C4', 'G4'), ('G2', 'D3', 'A3'), ('A2', 'E3', 'C#4')]   # 9度を足した冷たい和音
    for b, ch in enumerate(prog):
        st = b * 4
        for i in range(8):
            s.add(st + i * 0.5, piston(0.17 if i % 2 == 0 else 0.11), -0.3)
            s.add(st + i * 0.5 + 0.25, tick(0.08, i % 2 == 0), 0.35)
        for p, v in ((0, 0.24), (1, 0.14), (1.75, 0.1), (2, 0.2), (3, 0.14), (3.5, 0.12), (3.75, 0.1)):
            s.add(st + p, snare(v), 0.1)
        for p in (0, 2): s.add(st + p, pizz(hz(ch[0]), 0.38), -0.1)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.16), -0.1)
        for k, nn in enumerate(ch[1:]):
            s.add(st, organ(hz(nn), 4.0 * s.beat, 0.45), (-0.3, 0.3)[k])
        for i in range(4):   # 雪
            s.add(st + i + 0.5, celesta(hz(ch[(1, 2, 1, 2)[i]]) * 2, 0.12), rng.uniform(-0.7, 0.7))
    mel = [(0, 'A4', 1.5), (1.5, 'D5', .5), (2, 'D5', 1), (3, 'E5', 1), (4, 'F5', 1.5), (5.5, 'E5', .5), (6, 'D5', 1), (7, 'C5', 1), (8, 'D5', 1), (9, 'E5', 1), (10, 'G5', 1), (11, 'F5', 1), (12, 'E5', 4),
           (16, 'F5', 1.5), (17.5, 'G5', .5), (18, 'A5', 1), (19, 'F5', 1), (20, 'D5', 2), (22, 'C5', 2), (24, 'D5', 1), (25, 'E5', 1), (26, 'F5', 1), (27, 'E5', 1), (28, 'C#5', 2), (30, 'E5', 2)]
    for p, nn, l in mel:
        s.add(p, fiddle(hz(nn) / 2, l * s.beat * 0.95, 0.24), 0.15)
    L = 32 * s.beat
    s.add(0, wind(L + 3.0, 0.07), -0.2)
    s.add(24, whistle(480, 2.0, 0.08), 0.6)
    return s.render(0.36, 3.0)



# ── 4章ステージ1〜2・9（吹雪の雪原・凍った運河・白熊の峠）「雪原」の試作：暗くしない・悲しくしない（長調・ミクソリディア・明るいドリア）。4章の楽器 ──
@song('sketch_ch4_snow_a')
def sketch_ch4_snow_a():
    """A 雪原の朝：晴れた雪原。北の国の3拍子の踊りをフィドルが弾み、チェレスタが雪のきらめき、蒸気オルガンが明るい和音、はじく低い弦（ニの長調・138）"""
    s = Song(138, 16, beats=3)
    prog = [('D3', 'A3', 'E4'), ('D3', 'A3', 'F#4'), ('G2', 'D3', 'A3'), ('A2', 'E3', 'B3'), ('B2', 'F#3', 'C#4'), ('G2', 'D3', 'A3'), ('E3', 'B3', 'F#4'), ('A2', 'E3', 'C#4')]
    for b in range(16):
        ch = prog[b // 2]; st = b * 3
        s.add(st, pizz(hz(ch[0]), 0.4), -0.1); s.add(st + 2, pizz(hz(ch[1]), 0.24), -0.1)
        s.add(st, snare(0.16), 0.1); s.add(st + 1.5, snare(0.08), 0.1); s.add(st + 2, snare(0.1), 0.1)
        s.add(st + 1, tick(0.06), 0.35); s.add(st + 2, tick(0.05, False), 0.35)
        if b % 2 == 0:
            for k, nn in enumerate(ch[1:]): s.add(st, organ(hz(nn), 6 * s.beat, 0.4), (-0.3, 0.3)[k])
            s.add(st, cello(hz(ch[0]), 6 * s.beat, 0.13), -0.1)
        for i, k in enumerate((1, 2, 1)):
            s.add(st + i + 0.5, celesta(hz(ch[k]) * 2, 0.1), rng.uniform(-0.7, 0.7))
    mel = [(0, 'A4', 1), (1, 'D5', 1), (2, 'E5', 1), (3, 'F#5', 2), (5, 'E5', 1), (6, 'D5', 1), (7, 'E5', .5), (7.5, 'F#5', .5), (8, 'G5', 1), (9, 'A5', 3),
           (12, 'B5', 1), (13, 'A5', 1), (14, 'F#5', 1), (15, 'G5', 2), (17, 'E5', 1), (18, 'F#5', 1), (19, 'D5', 1), (20, 'E5', 1), (21, 'C#5', 3),
           (24, 'D5', 1), (25, 'F#5', 1), (26, 'A5', 1), (27, 'B5', 2), (29, 'A5', 1), (30, 'G5', 1), (31, 'F#5', 1), (32, 'E5', 1), (33, 'D5', 3),
           (36, 'E5', 1), (37, 'G5', 1), (38, 'F#5', 1), (39, 'E5', 1), (40, 'D5', 1), (41, 'C#5', 1), (42, 'E5', 3), (45, 'A5', 3)]
    for p, nn, l in mel:
        s.add(p, fiddle(hz(nn) / 2, l * s.beat * 0.92, 0.24), 0.15)
    L = 48 * s.beat
    s.add(0, wind(L + 3.0, 0.04), -0.2)
    return s.render(0.34, 2.8)


@song('sketch_ch4_snow_b')
def sketch_ch4_snow_b():
    """B 凍った運河：氷の上をすべるような6拍子。チェレスタの分散和音が流れ、フィドルが伸びやかに、跳ね橋の歯車が刻む。蒸気オルガンの和音（トのミクソリディア＝明るく少し不思議・8分＝228）"""
    s = Song(228, 8, beats=12)
    prog = [('G2', 'D3', 'A3', 'B3'), ('F2', 'C3', 'G3', 'A3'), ('G2', 'D3', 'A3', 'B3'), ('C3', 'G3', 'D4', 'E4'),
            ('E2', 'B2', 'F#3', 'G3'), ('F2', 'C3', 'G3', 'A3'), ('C3', 'G3', 'D4', 'E4'), ('D3', 'A3', 'E4', 'F#4')]
    for b, ch in enumerate(prog):
        st = b * 12
        for i in range(12):   # すべるチェレスタ
            s.add(st + i, celesta(hz(ch[(1, 2, 3, 2)[i % 4]]) * 2, 0.09 * rng.uniform(0.85, 1.0)), -0.3 + 0.6 * (i / 11))
        s.add(st, pizz(hz(ch[0]), 0.4), -0.1); s.add(st + 6, pizz(hz(ch[1]), 0.3), -0.1)
        for p in (0, 6): s.add(st + p, snare(0.13), 0.1)
        for p in (3, 9): s.add(st + p, tick(0.07), 0.35)
        s.add(st + 10.5, tick(0.05, False), -0.35)
        s.add(st, cello(hz(ch[0]), 12 * s.beat, 0.13), -0.1)
        for k, nn in enumerate(ch[2:]): s.add(st, organ(hz(nn), 12 * s.beat, 0.35), (-0.3, 0.3)[k])
    mel = [(0, 'D5', 6), (6, 'B4', 3), (9, 'C5', 3), (12, 'D5', 6), (18, 'F5', 6), (24, 'E5', 3), (27, 'D5', 3), (30, 'C5', 3), (33, 'A4', 3), (36, 'G4', 12),
           (48, 'B4', 6), (54, 'C5', 3), (57, 'D5', 3), (60, 'E5', 6), (66, 'G5', 6), (72, 'F5', 3), (75, 'E5', 3), (78, 'D5', 6), (84, 'F#5', 12)]
    for p, nn, l in mel:
        s.add(p, fiddle(hz(nn) / 2, l * s.beat * 0.95, 0.22), 0.1)
    L = 96 * s.beat
    s.add(0, wind(L + 3.0, 0.035), -0.2)
    return s.render(0.36, 3.0)


@song('sketch_ch4_snow_c')
def sketch_ch4_snow_c():
    """C 雪原の行軍：吹雪をものともせず進む陣形の兵。小太鼓の行進と蒸気機関の刻みに、フィドルが勇ましく前向きな旋律、蒸気オルガン、遠くの汽笛（ホの明るいドリア・116）"""
    s = Song(116, 8)
    prog = [('E2', 'B2', 'F#3'), ('A2', 'E3', 'B3'), ('E2', 'B2', 'F#3'), ('D3', 'A3', 'E4'), ('C3', 'G3', 'D4'), ('D3', 'A3', 'E4'), ('A2', 'E3', 'B3'), ('B2', 'F#3', 'C#4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for p, v in ((0, 0.24), (0.75, 0.1), (1, 0.14), (2, 0.2), (2.5, 0.1), (2.75, 0.1), (3, 0.16), (3.5, 0.12)):
            s.add(st + p, snare(v), 0.1)
        for i in range(8):
            s.add(st + i * 0.5, piston(0.15 if i % 2 == 0 else 0.1), -0.3)
            if i % 2: s.add(st + i * 0.5, tick(0.06), 0.35)
        for p in (0, 1, 2, 3): s.add(st + p, pizz(hz(ch[0]) * (1, 1, 1.5, 2)[int(p)], 0.36), -0.1)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.15), -0.1)
        for k, nn in enumerate(ch[1:]): s.add(st, organ(hz(nn), 4.0 * s.beat, 0.4), (-0.3, 0.3)[k])
    mel = [(0, 'B4', 1), (1, 'E5', 1), (2, 'F#5', 1), (3, 'G5', 1), (4, 'A5', 2), (6, 'G5', 1), (7, 'F#5', 1), (8, 'E5', 1), (9, 'F#5', 1), (10, 'G5', 1), (11, 'B5', 1), (12, 'A5', 4),
           (16, 'G5', 1), (17, 'A5', 1), (18, 'B5', 2), (20, 'A5', 1), (21, 'F#5', 1), (22, 'D5', 2), (24, 'E5', 1), (25, 'F#5', 1), (26, 'G5', 1), (27, 'A5', 1), (28, 'F#5', 4)]
    for p, nn, l in mel:
        s.add(p, fiddle(hz(nn) / 2, l * s.beat * 0.92, 0.24), 0.15)
    for p in (3.5, 11.5, 19.5, 27.5):
        s.add(p, celesta(hz('B5'), 0.1), 0.5); s.add(p + 0.25, celesta(hz('E6'), 0.08), -0.5)
    L = 32 * s.beat
    s.add(0, wind(L + 3.0, 0.06), -0.2)
    s.add(14, whistle(560, 1.6, 0.07), 0.6)
    return s.render(0.34, 2.8)



# ── 4章ステージ1〜2・9（吹雪の雪原・凍った運河・白熊の峠）：試作C「雪原の行軍」を仕上げる ──
SNOWM_A = [('E2', 'B2', 'F#3'), ('A2', 'E3', 'B3'), ('E2', 'B2', 'F#3'), ('D3', 'A3', 'E4'), ('C3', 'G3', 'D4'), ('D3', 'A3', 'E4'), ('A2', 'E3', 'B3'), ('B2', 'F#3', 'C#4')]
SNOWM_C = [('G2', 'D3', 'A3'), ('D3', 'A3', 'E4'), ('A2', 'E3', 'B3'), ('E2', 'B2', 'F#3'), ('C3', 'G3', 'D4'), ('G2', 'D3', 'A3'), ('A2', 'E3', 'B3'), ('B2', 'F#3', 'D#4')]
SNOWM_MEL = [(0, 'B4', 1), (1, 'E5', 1), (2, 'F#5', 1), (3, 'G5', 1), (4, 'A5', 2), (6, 'G5', 1), (7, 'F#5', 1), (8, 'E5', 1), (9, 'F#5', 1), (10, 'G5', 1), (11, 'B5', 1), (12, 'A5', 4),
             (16, 'G5', 1), (17, 'A5', 1), (18, 'B5', 2), (20, 'A5', 1), (21, 'F#5', 1), (22, 'D5', 2), (24, 'E5', 1), (25, 'F#5', 1), (26, 'G5', 1), (27, 'A5', 1), (28, 'F#5', 4)]


@song('bgm_battle_ch4_snow')
def bgm_battle_ch4_snow():
    """4章ステージ1〜2・9（吹雪の雪原・凍った運河・白熊の峠）「雪原の行軍」（試作C から）：ホの明るいドリア・116・32小節（約1分6秒）で切れ目なくくり返す。
    1〜8 吹雪を進む陣形の兵：小太鼓の行進と蒸気機関の刻み、フィドルが勇ましく前向きな旋律、蒸気オルガン → 9〜16 チェレスタが雪のように旋律をなぞり、フィドルが答える →
    17〜24 白熊の峠（ソ→レ→ラ…）：吹雪が強まり、小太鼓は半分の速さ・刻みが軽く、フィドルが低く伸びやかに（暗くはしない）→ 25〜32 行進が戻り、フィドルとチェレスタが一緒に・汽笛。頭へ"""
    s = Song(116, 32)
    prog = SNOWM_A + SNOWM_A + SNOWM_C + SNOWM_A
    for b, ch in enumerate(prog):
        st = b * 4; sec = b // 8
        if sec == 2:
            for p, v in ((0, 0.22), (2, 0.18), (3.5, 0.1)): s.add(st + p, snare(v), 0.1)
            for i in range(4): s.add(st + i, piston(0.13), -0.3)
            for p in (0, 2): s.add(st + p, pizz(hz(ch[0]), 0.36), -0.1)
        else:
            for p, v in ((0, 0.24), (0.75, 0.1), (1, 0.14), (2, 0.2), (2.5, 0.1), (2.75, 0.1), (3, 0.16), (3.5, 0.12)):
                s.add(st + p, snare(v), 0.1)
            for i in range(8):
                s.add(st + i * 0.5, piston(0.15 if i % 2 == 0 else 0.1), -0.3)
                if i % 2: s.add(st + i * 0.5, tick(0.06), 0.35)
            for p in (0, 1, 2, 3): s.add(st + p, pizz(hz(ch[0]) * (1, 1, 1.5, 2)[int(p)], 0.36), -0.1)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.15), -0.1)
        g = 1.25 if sec in (1, 3) else (1.4 if sec == 2 else 1.0)
        for k, nn in enumerate(ch[1:]): s.add(st, organ(hz(nn), 4.0 * s.beat, 0.4 * g), (-0.3, 0.3)[k])
        if b == 31:
            for p in (3.25, 3.5, 3.75): s.add(st + p, snare(0.12), 0.1)
    for p, nn, l in SNOWM_MEL:   # 1〜8：フィドル
        s.add(p, fiddle(hz(nn) / 2, l * s.beat * 0.92, 0.25), 0.15)
    for p, nn, l in SNOWM_MEL:   # 9〜16：チェレスタがなぞり、フィドルが答える
        s.add(32 + p, celesta(hz(nn), 0.17), -0.25)
    for p, nn in ((5, 'E5'), (13, 'F#5'), (21, 'B4'), (29, 'D5')):
        s.add(32 + p, fiddle(hz(nn) / 2, 2.5 * s.beat, 0.2), 0.25)
    passm = [(0, 'D4', 3), (3, 'B3', 1), (4, 'A3', 4), (8, 'C#4', 3), (11, 'E4', 1), (12, 'F#4', 4), (16, 'E4', 3), (19, 'G4', 1), (20, 'D4', 4), (24, 'E4', 2), (26, 'F#4', 2), (28, 'D#4', 4)]
    for p, nn, l in passm:   # 17〜24：フィドルが低く伸びやかに
        s.add(64 + p, fiddle(hz(nn), l * s.beat * 0.95, 0.32), 0.0)
    for p, nn, l in SNOWM_MEL:   # 25〜32：フィドルとチェレスタ
        s.add(96 + p, fiddle(hz(nn) / 2, l * s.beat * 0.92, 0.25), 0.15)
        s.add(96 + p, celesta(hz(nn), 0.09), -0.3)
    for base in (0, 96):
        for p in (3.5, 11.5, 19.5, 27.5):
            s.add(base + p, celesta(hz('B5'), 0.1), 0.5); s.add(base + p + 0.25, celesta(hz('E6'), 0.08), -0.5)
    L = 32 * 4 * s.beat
    s.add(0, wind(L + 3.0, 0.06), -0.2)
    s.add(64, wind(16 * s.beat, 0.1), 0.3)   # 峠の吹雪
    for p in (14, 110): s.add(p, whistle(560, 1.6, 0.07), 0.6)
    return s.render(0.34, 2.8)



# ── 4章ステージ3〜5（蒸気の街の門・歯車の広場・工房通り）「蒸気の街」の試作：章の基本の曲（bgm_battle_ch4）。明るく、街のにぎわい ──
@song('sketch_ch4_city_a')
def sketch_ch4_city_a():
    """A 歯車の時計塔：大きな時計塔の広場。歯車の刻みがいくつも重なって一つの仕掛けのように動き、チェレスタがオルゴールのような旋律、蒸気オルガンとフィドルが応える（ニの長調・120）"""
    s = Song(120, 8)
    prog = [('D3', 'A3', 'E4'), ('A2', 'E3', 'B3'), ('B2', 'F#3', 'C#4'), ('G2', 'D3', 'A3'), ('D3', 'A3', 'E4'), ('G2', 'D3', 'A3'), ('E3', 'B3', 'F#4'), ('A2', 'E3', 'C#4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for i in range(16):   # 歯車の刻み（大・中・小の歯車）
            if i % 4 == 0: s.add(st + i * 0.25, tick(0.1, False), 0.0)
            if i % 2 == 1: s.add(st + i * 0.25, tick(0.06), 0.4)
            if i % 3 == 0: s.add(st + i * 0.25, tick(0.05), -0.4)
        for p in (0, 2): s.add(st + p, piston(0.15), -0.25)
        s.add(st, snare(0.14), 0.1); s.add(st + 2, snare(0.12), 0.1)
        for p in (0, 1, 2, 3): s.add(st + p, pizz(hz(ch[0]) * (1, 1.5, 2, 1.5)[int(p)], 0.34), -0.1)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.13), -0.1)
        for k, nn in enumerate(ch[1:]): s.add(st, organ(hz(nn), 4.0 * s.beat, 0.35), (-0.3, 0.3)[k])
    mel = [(0, 'F#5', .5), (.5, 'A5', .5), (1, 'D6', 1), (2, 'C#6', .5), (2.5, 'B5', .5), (3, 'A5', 1), (4, 'E5', .5), (4.5, 'G#5', .5), (5, 'B5', 1), (6, 'A5', 2),
           (8, 'F#5', .5), (8.5, 'A5', .5), (9, 'C#6', 1), (10, 'B5', 1), (11, 'F#5', 1), (12, 'G5', .5), (12.5, 'B5', .5), (13, 'D6', 1), (14, 'A5', 2)]
    for p, nn, l in mel:
        s.add(p, celesta(hz(nn) / 2, 0.2), -0.15)
        s.add(16 + p, celesta(hz(nn) / 2, 0.16), -0.15)
    ans = [(16, 'D4', 2), (18, 'E4', 2), (20, 'F#4', 2), (22, 'A4', 2), (24, 'B4', 2), (26, 'A4', 1), (27, 'G4', 1), (28, 'E4', 2), (30, 'C#4', 2)]
    for p, nn, l in ans:
        s.add(p, fiddle(hz(nn), l * s.beat * 0.92, 0.22), 0.2)
    return s.render(0.32, 2.6)


@song('sketch_ch4_city_b')
def sketch_ch4_city_b():
    """B 蒸気の広場の円舞曲：蒸気オルガンが「ブン・チャッ・チャッ」と弾む3拍子、蒸気機関の息が拍を刻み、フィドルが華やかに、チェレスタが飾る（ヘの長調・156）"""
    s = Song(156, 16, beats=3)
    prog = [('F2', 'C3', 'A3', 'F4'), ('F2', 'C3', 'A3', 'F4'), ('C3', 'G3', 'E4', 'Bb4'), ('C3', 'G3', 'E4', 'Bb4'), ('D3', 'A3', 'F4', 'A4'), ('Bb2', 'F3', 'D4', 'F4'), ('C3', 'G3', 'E4', 'G4'), ('F2', 'C3', 'A3', 'F4'),
            ('F2', 'C3', 'A3', 'F4'), ('A2', 'E3', 'C#4', 'A4'), ('D3', 'A3', 'F4', 'A4'), ('G2', 'D3', 'Bb3', 'G4'), ('Bb2', 'F3', 'D4', 'F4'), ('C3', 'G3', 'E4', 'G4'), ('C3', 'G3', 'E4', 'Bb4'), ('F2', 'C3', 'A3', 'F4')]
    for b, ch in enumerate(prog):
        st = b * 3
        s.add(st, pizz(hz(ch[0]), 0.42), -0.1)
        s.add(st, cello(hz(ch[0]), 3 * s.beat, 0.12), -0.1)
        for p in (1, 2):
            for k, nn in enumerate(ch[2:]): s.add(st + p, organ(hz(nn), 0.7 * s.beat, 0.45), (-0.3, 0.3)[k])
        s.add(st, piston(0.17), -0.3); s.add(st + 1, piston(0.1), -0.3); s.add(st + 2, piston(0.1), -0.3)
        s.add(st + 2.5, tick(0.06), 0.4)
        if b % 2 == 0: s.add(st, snare(0.12), 0.1)
    mel = [(0, 'C5', 1), (1, 'F5', 1), (2, 'A5', 1), (3, 'G5', 2), (5, 'F5', 1), (6, 'E5', 1), (7, 'G5', 1), (8, 'Bb5', 1), (9, 'A5', 3),
           (12, 'A5', 1), (13, 'Bb5', 1), (14, 'C6', 1), (15, 'D6', 2), (17, 'C6', 1), (18, 'Bb5', 1), (19, 'A5', 1), (20, 'G5', 1), (21, 'F5', 3),
           (24, 'C5', 1), (25, 'E5', 1), (26, 'A5', 1), (27, 'G5', 2), (29, 'F5', 1), (30, 'D5', 1), (31, 'F5', 1), (32, 'A5', 1), (33, 'G5', 3),
           (36, 'F5', 1), (37, 'G5', 1), (38, 'A5', 1), (39, 'Bb5', 1), (40, 'G5', 1), (41, 'E5', 1), (42, 'F5', 3), (45, 'C5', 3)]
    for p, nn, l in mel:
        s.add(p, fiddle(hz(nn) / 2, l * s.beat * 0.92, 0.23), 0.15)
    for p in (3, 15, 27, 39):
        for i, nn in enumerate(('F6', 'A6', 'C6')): s.add(p + i * 0.5, celesta(hz(nn) / 2, 0.08), 0.5)
    return s.render(0.32, 2.6)


@song('sketch_ch4_city_c')
def sketch_ch4_city_c():
    """C 工房通り：工房が並ぶにぎやかな通り。蒸気の息と歯車がシンコペーションで弾み、はじく低い弦が歩き、フィドルが北の国の速い踊り（リール）を弾く。蒸気オルガンの和音・汽笛（イのミクソリディア・132）"""
    s = Song(132, 8)
    prog = [('A2', 'E3', 'B3'), ('G2', 'D3', 'A3'), ('A2', 'E3', 'B3'), ('D3', 'A3', 'E4'), ('A2', 'E3', 'B3'), ('G2', 'D3', 'A3'), ('D3', 'A3', 'F#4'), ('E3', 'B3', 'F#4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for p, v in ((0, 0.17), (0.75, 0.12), (1.5, 0.15), (2.5, 0.12), (3, 0.16)): s.add(st + p, piston(v), -0.3)
        for p in (0.5, 1.25, 2, 2.75, 3.5): s.add(st + p, tick(0.07, p % 1 == 0), 0.35)
        for p, v in ((1, 0.16), (3, 0.16), (3.75, 0.08)): s.add(st + p, snare(v), 0.1)
        walk = [hz(ch[0]), hz(ch[0]) * 1.25, hz(ch[0]) * 1.5, hz(ch[0]) * 1.68]
        for i, f in enumerate(walk): s.add(st + i, pizz(f, 0.36), -0.1)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.12), -0.1)
        for k, nn in enumerate(ch[1:]): s.add(st, organ(hz(nn), 4.0 * s.beat, 0.35), (-0.3, 0.3)[k])
    reel = [(0, 'A4', .5), (.5, 'C#5', .5), (1, 'E5', .5), (1.5, 'A5', .5), (2, 'G5', .5), (2.5, 'E5', .5), (3, 'C#5', .5), (3.5, 'E5', .5),
            (4, 'D5', .5), (4.5, 'B4', .5), (5, 'G4', .5), (5.5, 'B4', .5), (6, 'D5', 1), (7, 'B4', 1)]
    for base in (0, 8, 16, 24):
        for p, nn, l in reel:
            f = hz(nn) * (2 ** (2 / 12) if base == 24 and p >= 4 else 1)
            s.add(base + p, fiddle(f / 2, l * s.beat * 0.9, 0.22), 0.15)
    s.add(15, whistle(600, 1.2, 0.07), 0.6)
    return s.render(0.32, 2.6)



# ── 4章ステージ3〜5（蒸気の街の門・歯車の広場・工房通り）：試作A「歯車の時計塔」を仕上げる（章の基本の曲）──
CLOCK_A = [('D3', 'A3', 'E4'), ('A2', 'E3', 'B3'), ('B2', 'F#3', 'C#4'), ('G2', 'D3', 'A3'), ('D3', 'A3', 'E4'), ('G2', 'D3', 'A3'), ('E3', 'B3', 'F#4'), ('A2', 'E3', 'C#4')]
CLOCK_C = [('G2', 'D3', 'A3'), ('A2', 'E3', 'B3'), ('F#2', 'C#3', 'G#3'), ('B2', 'F#3', 'C#4'), ('G2', 'D3', 'A3'), ('E3', 'B3', 'F#4'), ('G2', 'D3', 'A3'), ('A2', 'E3', 'C#4')]
CLOCK_MEL = [(0, 'F#5', .5), (.5, 'A5', .5), (1, 'D6', 1), (2, 'C#6', .5), (2.5, 'B5', .5), (3, 'A5', 1), (4, 'E5', .5), (4.5, 'G#5', .5), (5, 'B5', 1), (6, 'A5', 2),
             (8, 'F#5', .5), (8.5, 'A5', .5), (9, 'C#6', 1), (10, 'B5', 1), (11, 'F#5', 1), (12, 'G5', .5), (12.5, 'B5', .5), (13, 'D6', 1), (14, 'A5', 2)]
CLOCK_ANS = [(16, 'D4', 2), (18, 'E4', 2), (20, 'F#4', 2), (22, 'A4', 2), (24, 'B4', 2), (26, 'A4', 1), (27, 'G4', 1), (28, 'E4', 2), (30, 'C#4', 2)]


@song('bgm_battle_ch4')
def bgm_battle_ch4():
    """4章の基本の曲（ステージ3〜5：蒸気の街の門・歯車の広場・工房通り。舞台の曲が無い4章のステージもこれ）「歯車の時計塔」（試作A から）：ニの長調・120・32小節（約1分4秒）で切れ目なくくり返す。
    1〜8 大・中・小の歯車の刻みが重なって一つの仕掛けのように動き、チェレスタがオルゴールのような旋律、フィドルが応える・蒸気オルガン →
    9〜16 フィドルが旋律を弾き、チェレスタが上で飾る → 17〜24 時計塔の鐘（ソ→ラ→ファ#…）：歯車がゆっくりになり、チェレスタが鐘のように下りる・オルガンが伸ばす →
    25〜32 チェレスタとフィドルが一緒に旋律、歯車が全部・汽笛。頭へ"""
    s = Song(120, 32)
    prog = CLOCK_A + CLOCK_A + CLOCK_C + CLOCK_A
    for b, ch in enumerate(prog):
        st = b * 4; sec = b // 8
        for i in range(16):   # 歯車の刻み（大・中・小）
            if i % 4 == 0: s.add(st + i * 0.25, tick(0.1, False), 0.0)
            if i % 2 == 1 and sec != 2: s.add(st + i * 0.25, tick(0.06), 0.4)
            if i % 3 == 0 and sec != 2: s.add(st + i * 0.25, tick(0.05), -0.4)
        for p in ((0, 2) if sec != 2 else (0,)): s.add(st + p, piston(0.15), -0.25)
        s.add(st, snare(0.14 if sec != 2 else 0.1), 0.1); s.add(st + 2, snare(0.12 if sec != 2 else 0.08), 0.1)
        if sec == 3: s.add(st + 3.5, snare(0.08), 0.1)
        for p in (0, 1, 2, 3): s.add(st + p, pizz(hz(ch[0]) * (1, 1.5, 2, 1.5)[int(p)], 0.34), -0.1)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.13), -0.1)
        g = {0: 1.0, 1: 1.1, 2: 1.35, 3: 1.2}[sec]
        for k, nn in enumerate(ch[1:]): s.add(st, organ(hz(nn), 4.0 * s.beat, 0.35 * g), (-0.3, 0.3)[k])
        if b == 31:
            for p in (3.25, 3.5, 3.75): s.add(st + p, tick(0.08), 0.0)
    for base in (0, 16):   # 1〜8：チェレスタ
        for p, nn, l in CLOCK_MEL: s.add(base + p, celesta(hz(nn) / 2, 0.2 if base == 0 else 0.16), -0.15)
    for p, nn, l in CLOCK_ANS: s.add(p, fiddle(hz(nn), l * s.beat * 0.92, 0.22), 0.2)
    for base in (32, 48):   # 9〜16：フィドルが旋律、チェレスタが上で飾る
        for p, nn, l in CLOCK_MEL: s.add(base + p, fiddle(hz(nn) / 2, l * s.beat * 0.92, 0.23), 0.15)
    for p in range(0, 32, 2): s.add(32 + p + 1, celesta(hz(('A5', 'F#5', 'E5', 'C#6')[(p // 2) % 4]), 0.08), -0.4)
    chime = ['B5', 'A5', 'F#5', 'D5']
    for b in range(8):   # 17〜24：時計塔の鐘
        for i, nn in enumerate(chime): s.add(64 + b * 4 + i, celesta(hz(nn) / 2 * (1 if b % 2 == 0 else 2 ** (2 / 12)), 0.17), 0.0)
    for p, nn, l in [(0, 'D4', 8), (8, 'C#4', 8), (16, 'B3', 8), (24, 'C#4', 8)]:
        s.add(64 + p, fiddle(hz(nn), l * s.beat * 0.95, 0.2), 0.25)
    for base in (96, 112):   # 25〜32：チェレスタとフィドル
        for p, nn, l in CLOCK_MEL:
            s.add(base + p, celesta(hz(nn) / 2, 0.16), -0.2); s.add(base + p, fiddle(hz(nn) / 2, l * s.beat * 0.92, 0.2), 0.2)
    s.add(110, whistle(560, 1.6, 0.07), 0.6)
    return s.render(0.32, 2.6)



# ── 4章ステージ6〜8（雪山の鉄道・凍える工場・機関庫）「鉄道と工場」の試作：機関車・ベルトコンベア・車庫。明るく力強く ──
@song('sketch_ch4_rail_a')
def sketch_ch4_rail_a():
    """A 雪山の鉄道：雪山を走る機関車。蒸気の息が「シュッ・シュッ」と線路の拍子を刻み、継ぎ目の音（歯車）、汽笛が鳴る。フィドルが風を切るように明るく、オルガンとチェレスタ（ニのミクソリディア・138）"""
    s = Song(138, 8)
    prog = [('D3', 'A3', 'E4'), ('C3', 'G3', 'D4'), ('D3', 'A3', 'E4'), ('G2', 'D3', 'A3'), ('D3', 'A3', 'E4'), ('C3', 'G3', 'D4'), ('G2', 'D3', 'A3'), ('A2', 'E3', 'B3')]
    for b, ch in enumerate(prog):
        st = b * 4
        for i in range(8):   # 機関車の拍子（強・弱・強・弱）
            s.add(st + i * 0.5, piston(0.18 if i % 2 == 0 else 0.11), -0.3 if i % 2 == 0 else 0.3)
        for p in (1.75, 3.75): s.add(st + p, tick(0.08, False), 0.0); s.add(st + p + 0.12, tick(0.06, False), 0.0)   # 線路の継ぎ目「カタン」
        s.add(st, snare(0.16), 0.1); s.add(st + 2, snare(0.14), 0.1)
        for i in range(8): s.add(st + i * 0.5, pizz(hz(ch[0]) * (1, 2)[i % 2], 0.32 if i % 2 == 0 else 0.22), -0.1)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.13), -0.1)
        for k, nn in enumerate(ch[1:]): s.add(st, organ(hz(nn), 4.0 * s.beat, 0.35), (-0.3, 0.3)[k])
    mel = [(0, 'A4', 1), (1, 'D5', 1), (2, 'E5', 1), (3, 'F#5', 1), (4, 'G5', 1.5), (5.5, 'F#5', .5), (6, 'E5', 1), (7, 'C5', 1), (8, 'D5', 1), (9, 'E5', 1), (10, 'F#5', 1), (11, 'A5', 1), (12, 'G5', 4),
           (16, 'A5', 1), (17, 'G5', 1), (18, 'F#5', 1), (19, 'D5', 1), (20, 'C5', 1.5), (21.5, 'D5', .5), (22, 'E5', 2), (24, 'F#5', 1), (25, 'G5', 1), (26, 'A5', 1), (27, 'F#5', 1), (28, 'E5', 4)]
    for p, nn, l in mel:
        s.add(p, fiddle(hz(nn) / 2, l * s.beat * 0.92, 0.24), 0.15)
    for p in (0, 16): s.add(p, whistle(560, 1.8, 0.1), 0.5)
    for p in (13, 29): s.add(p, celesta(hz('D6'), 0.1), -0.5); s.add(p + 0.5, celesta(hz('A5'), 0.08), -0.5)
    L = 32 * s.beat
    s.add(0, wind(L + 3.0, 0.05), -0.2)
    return s.render(0.32, 2.6)


@song('sketch_ch4_rail_b')
def sketch_ch4_rail_b():
    """B 凍える工場：ベルトコンベアと機械が休まず動く。歯車と蒸気の息が16分で回り続け、チェレスタの短い節がくり返し少しずつ変わる。オルガンの短い和音、フィドルが伸びやかに上を歌う（ホの明るいドリア・126）"""
    s = Song(126, 8)
    prog = [('E2', 'B2', 'F#3'), ('E2', 'B2', 'F#3'), ('C3', 'G3', 'D4'), ('D3', 'A3', 'E4'), ('E2', 'B2', 'F#3'), ('A2', 'E3', 'B3'), ('C3', 'G3', 'D4'), ('B2', 'F#3', 'C#4')]
    cell = ['E5', 'B5', 'F#5', 'B5', 'G5', 'B5', 'A5', 'B5']
    for b, ch in enumerate(prog):
        st = b * 4
        for i in range(16):
            s.add(st + i * 0.25, tick(0.07 if i % 4 == 0 else 0.04, i % 2 == 0), 0.35)
            if i % 4 == 2: s.add(st + i * 0.25, piston(0.13), -0.3)
        s.add(st, snare(0.16), 0.1); s.add(st + 1.5, snare(0.1), 0.1); s.add(st + 2, snare(0.14), 0.1); s.add(st + 3.5, snare(0.1), 0.1)
        for i, nn in enumerate(cell):   # くり返して少しずつ変わる節
            f = hz(nn) * (2 ** (-2 / 12) if (b >= 4 and i == 6) else 1)
            s.add(st + i * 0.5, celesta(f / 2, 0.11), -0.2)
        for p in (0, 1.5, 3): s.add(st + p, pizz(hz(ch[0]), 0.38), -0.1)
        for p in (0, 1.5, 3):
            for k, nn in enumerate(ch[1:]): s.add(st + p, organ(hz(nn), 0.8 * s.beat, 0.4), (-0.3, 0.3)[k])
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.13), -0.1)
    mel = [(0, 'B4', 4), (4, 'D5', 2), (6, 'E5', 2), (8, 'F#5', 4), (12, 'E5', 4), (16, 'G5', 4), (20, 'F#5', 2), (22, 'D5', 2), (24, 'E5', 4), (28, 'D#5', 4)]
    for p, nn, l in mel:
        s.add(p, fiddle(hz(nn) / 2, l * s.beat * 0.95, 0.24), 0.2)
    return s.render(0.32, 2.6)


@song('sketch_ch4_rail_c')
def sketch_ch4_rail_c():
    """C 機関庫：機関車の並ぶ大きな車庫。重い6拍子で、蒸気の吹き出し（ジュワッ）と大きな蒸気の息、オルガンが堂々と、フィドルが力強い旋律。歯車の刻み（ロの明るいドリア・8分＝228）"""
    s = Song(228, 8, beats=12)
    prog = [('B2', 'F#3', 'C#4'), ('E3', 'B3', 'F#4'), ('B2', 'F#3', 'C#4'), ('A2', 'E3', 'B3'), ('G2', 'D3', 'A3'), ('A2', 'E3', 'B3'), ('E3', 'B3', 'F#4'), ('F#2', 'C#3', 'G#3')]
    for b, ch in enumerate(prog):
        st = b * 12
        for p, v in ((0, 0.2), (3, 0.12), (6, 0.18), (9, 0.12)): s.add(st + p, piston(v), -0.3)
        for p, v in ((0, 0.18), (6, 0.15), (10, 0.08), (11, 0.1)): s.add(st + p, snare(v), 0.1)
        for p in (2, 5, 8, 11): s.add(st + p, tick(0.06), 0.35)
        if b % 2 == 1: s.add(st + 7, steam(0.07), rng.uniform(-0.5, 0.5))
        for p in (0, 6): s.add(st + p, pizz(hz(ch[0]), 0.4), -0.1)
        for p in (3, 9): s.add(st + p, pizz(hz(ch[1]), 0.28), -0.1)
        s.add(st, cello(hz(ch[0]), 12 * s.beat, 0.15), -0.1)
        for k, nn in enumerate(ch[1:]): s.add(st, organ(hz(nn), 12 * s.beat, 0.42), (-0.3, 0.3)[k])
    mel = [(0, 'F#4', 3), (3, 'B4', 3), (6, 'C#5', 3), (9, 'D5', 3), (12, 'E5', 6), (18, 'D5', 3), (21, 'C#5', 3), (24, 'B4', 3), (27, 'C#5', 3), (30, 'D5', 3), (33, 'F#5', 3), (36, 'E5', 12),
           (48, 'D5', 3), (51, 'E5', 3), (54, 'F#5', 6), (60, 'E5', 3), (63, 'D5', 3), (66, 'B4', 6), (72, 'C#5', 3), (75, 'D5', 3), (78, 'E5', 6), (84, 'G#4', 12)]
    for p, nn, l in mel:
        s.add(p, fiddle(hz(nn), l * s.beat * 0.95, 0.24), 0.15)
    s.add(36, whistle(480, 2.0, 0.08), 0.6)
    return s.render(0.36, 3.0)



# ── 4章ステージ6〜8（雪山の鉄道・凍える工場・機関庫）：試作B「凍える工場」を仕上げる ──
FACT_A = [('E2', 'B2', 'F#3'), ('E2', 'B2', 'F#3'), ('C3', 'G3', 'D4'), ('D3', 'A3', 'E4'), ('E2', 'B2', 'F#3'), ('A2', 'E3', 'B3'), ('C3', 'G3', 'D4'), ('B2', 'F#3', 'C#4')]
FACT_C = [('C3', 'G3', 'D4'), ('D3', 'A3', 'E4'), ('G2', 'D3', 'A3'), ('A2', 'E3', 'B3'), ('C3', 'G3', 'D4'), ('D3', 'A3', 'E4'), ('E3', 'B3', 'F#4'), ('B2', 'F#3', 'D#4')]
FACT_CELL = ['E5', 'B5', 'F#5', 'B5', 'G5', 'B5', 'A5', 'B5']
FACT_MEL = [(0, 'B4', 4), (4, 'D5', 2), (6, 'E5', 2), (8, 'F#5', 4), (12, 'E5', 4), (16, 'G5', 4), (20, 'F#5', 2), (22, 'D5', 2), (24, 'E5', 4), (28, 'D#5', 4)]


@song('bgm_battle_ch4_rail')
def bgm_battle_ch4_rail():
    """4章ステージ6〜8（雪山の鉄道・凍える工場・機関庫）「凍える工場」（試作B から）：ホの明るいドリア・126・32小節（約1分1秒）で切れ目なくくり返す。
    1〜8 ベルトコンベアと機械が休まず動く：歯車と蒸気の息が16分で回り、チェレスタの短い節がくり返し少しずつ変わる・オルガンの短い和音・フィドルが伸びやかに上を歌う →
    9〜16 フィドルが高く新しい旋律、オルガンの和音が弾む → 17〜24 雪山の鉄道（ド→レ→ソ…）：蒸気の息が機関車の拍子になり、汽笛・線路の継ぎ目、フィドルが長く歌う →
    25〜32 工場に戻り、チェレスタの節とフィドルの旋律が一緒に。頭へ"""
    s = Song(126, 32)
    prog = FACT_A + FACT_A + FACT_C + FACT_A
    for b, ch in enumerate(prog):
        st = b * 4; sec = b // 8
        if sec == 2:
            for i in range(8): s.add(st + i * 0.5, piston(0.18 if i % 2 == 0 else 0.11), -0.3 if i % 2 == 0 else 0.3)
            for p in (1.75, 3.75): s.add(st + p, tick(0.08, False), 0.0); s.add(st + p + 0.12, tick(0.06, False), 0.0)
            for i, nn in enumerate(FACT_CELL[::2]): s.add(st + i, celesta(hz(nn) / 2, 0.14), -0.2)
            for k, nn in enumerate(ch[1:]): s.add(st, organ(hz(nn), 4.0 * s.beat, 0.4), (-0.3, 0.3)[k])
        else:
            for i in range(16):
                s.add(st + i * 0.25, tick(0.07 if i % 4 == 0 else 0.04, i % 2 == 0), 0.35)
                if i % 4 == 2: s.add(st + i * 0.25, piston(0.13), -0.3)
            for i, nn in enumerate(FACT_CELL):   # くり返して少しずつ変わる節
                f = hz(nn) * (2 ** (-2 / 12) if (b % 8 >= 4 and i == 6) else 1) * (2 ** (2 / 12) if (sec == 1 and b % 2 == 1 and i == 4) else 1)
                s.add(st + i * 0.5, celesta(f / 2, 0.11), -0.2)
        s.add(st, snare(0.16), 0.1); s.add(st + 1.5, snare(0.1), 0.1); s.add(st + 2, snare(0.14), 0.1); s.add(st + 3.5, snare(0.1), 0.1)
        for p in (0, 1.5, 3): s.add(st + p, pizz(hz(ch[0]), 0.38), -0.1)
        stabs = (0, 1.5, 3) if sec != 1 else (0, 0.75, 1.5, 2.5, 3)
        for p in stabs:
            for k, nn in enumerate(ch[1:]): s.add(st + p, organ(hz(nn), 0.8 * s.beat, 0.4), (-0.3, 0.3)[k])
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.13), -0.1)
        if b == 31:
            for p in (3.25, 3.75): s.add(st + p, snare(0.1), 0.1)
    for base in (0, 96):
        for p, nn, l in FACT_MEL: s.add(base + p, fiddle(hz(nn) / 2, l * s.beat * 0.95, 0.24 if base == 0 else 0.26), 0.2)
    hi = [(0, 'E5', 2), (2, 'F#5', 2), (4, 'G5', 2), (6, 'B5', 2), (8, 'A5', 4), (12, 'F#5', 4), (16, 'G5', 2), (18, 'A5', 2), (20, 'B5', 4), (24, 'A5', 2), (26, 'G5', 2), (28, 'F#5', 4)]
    for p, nn, l in hi:   # 9〜16：フィドルが高く
        s.add(32 + p, fiddle(hz(nn) / 2, l * s.beat * 0.95, 0.25), 0.15)
    rail = [(0, 'G4', 4), (4, 'A4', 4), (8, 'B4', 4), (12, 'D5', 4), (16, 'E5', 4), (20, 'D5', 4), (24, 'B4', 4), (28, 'D#5', 4)]
    for p, nn, l in rail:   # 17〜24：フィドルが長く
        s.add(64 + p, fiddle(hz(nn) / 2, l * s.beat * 0.95, 0.32), 0.15)
    for p in (64, 80): s.add(p, whistle(560, 1.8, 0.1), 0.5)
    return s.render(0.32, 2.6)



# ── 4章ステージ10〜12（研究所の外壁・実験棟・女王の研究塔）「研究所」の試作：氷の壁と雷の柱・ガラスの実験室・塔の頂上の実験装置。明るく、不思議で、前向き ──
def zap(vel=0.06, dur=0.35):
    """雷の柱の「バチバチ」：細かいはじける音が短く集まる（高い音は落として小さく）"""
    import make_se
    n = n_of(dur); t = np.arange(n) / SR
    env = np.exp(-t / (dur * 0.4))
    c = make_se.crackle(dur, 600 * env + 50, env, (0.1, 0.5), 4000, 800)
    hum = np.sin(2 * np.pi * 120 * t) * env * 0.3
    x = lp(make_se.tame(c, 16), 4000, 2) + hum
    return x / (np.abs(x).max() + 1e-9) * vel


@song('sketch_ch4_lab_a')
def sketch_ch4_lab_a():
    """A 雷の柱：雷の柱が並ぶ氷の外壁。チェレスタが電気のように細かく走り、雷の「バチバチ」、小太鼓と蒸気の息がきびきびと。フィドルが鋭く明るい旋律（ホのリディア＝明るく不思議・132）"""
    s = Song(132, 8)
    prog = [('E3', 'B3', 'F#4'), ('F#3', 'C#4', 'G#4'), ('E3', 'B3', 'F#4'), ('F#3', 'C#4', 'G#4'), ('C#3', 'G#3', 'D#4'), ('A2', 'E3', 'B3'), ('B2', 'F#3', 'C#4'), ('B2', 'F#3', 'D#4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for i in range(16):   # 電気のように走るチェレスタ
            s.add(st + i * 0.25, celesta(hz(ch[(1, 2, 1, 2, 0, 1, 2, 1)[i % 8]]) * 2, 0.07), 0.4 * (1 if i % 2 else -1))
        for p, v in ((0, 0.18), (1, 0.12), (2, 0.16), (2.75, 0.08), (3, 0.12), (3.5, 0.1)): s.add(st + p, snare(v), 0.1)
        for p in (0, 1.5, 2.5): s.add(st + p, piston(0.13), -0.3)
        if b % 2 == 1: s.add(st + 3, zap(0.07), rng.uniform(-0.6, 0.6))
        for p in (0, 2): s.add(st + p, pizz(hz(ch[0]), 0.38), -0.1)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.13), -0.1)
        for k, nn in enumerate(ch[1:]): s.add(st, organ(hz(nn), 4.0 * s.beat, 0.35), (-0.3, 0.3)[k])
    mel = [(0, 'B4', 1), (1, 'E5', 1), (2, 'F#5', 1), (3, 'G#5', 1), (4, 'A#5', 2), (6, 'G#5', 2), (8, 'F#5', 1), (9, 'G#5', 1), (10, 'B5', 1), (11, 'C#6', 1), (12, 'B5', 4),
           (16, 'G#5', 1), (17, 'F#5', 1), (18, 'E5', 2), (20, 'A5', 1), (21, 'G#5', 1), (22, 'F#5', 2), (24, 'G#5', 1), (25, 'A#5', 1), (26, 'B5', 1), (27, 'C#6', 1), (28, 'D#6', 4)]
    for p, nn, l in mel:
        s.add(p, fiddle(hz(nn) / 2, l * s.beat * 0.92, 0.23), 0.15)
    return s.render(0.32, 2.6)


@song('sketch_ch4_lab_b')
def sketch_ch4_lab_b():
    """B ガラスの実験室：試験管が並ぶガラスの部屋。チェレスタが繊細な仕掛けのような節、試験管の泡（ポコポコ）、歯車の刻み。オルガンとフィドルが好奇心あふれる明るい旋律（ヘのリディア・120）"""
    s = Song(120, 8)
    prog = [('F2', 'C3', 'G3', 'A3'), ('G2', 'D3', 'A3', 'B3'), ('F2', 'C3', 'G3', 'A3'), ('G2', 'D3', 'A3', 'B3'), ('D3', 'A3', 'E4', 'F4'), ('C3', 'G3', 'D4', 'E4'), ('Bb2', 'F3', 'C4', 'D4'), ('C3', 'G3', 'D4', 'E4')]
    cell = ['A5', 'C6', 'B5', 'G5', 'E5', 'G5', 'B5', 'C6']
    for b, ch in enumerate(prog):
        st = b * 4
        for i, nn in enumerate(cell): s.add(st + i * 0.5, celesta(hz(nn) / 2 * (2 ** (2 / 12) if b % 2 else 1), 0.11), -0.25)
        for p in (0, 1, 2, 3): s.add(st + p, tick(0.07, p % 2 == 0), 0.35)
        s.add(st, snare(0.13), 0.1); s.add(st + 2.5, snare(0.1), 0.1)
        s.add(st, piston(0.12), -0.3); s.add(st + 2, piston(0.12), -0.3)
        for k in range(3): s.add(st + rng.uniform(0.2, 3.8), drip(0.035), rng.uniform(-0.7, 0.7))   # 試験管の泡
        for p in (0, 1.5, 2): s.add(st + p, pizz(hz(ch[0]) * (1, 2, 1.5)[[0, 1.5, 2].index(p)], 0.34), -0.1)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.12), -0.1)
        for k, nn in enumerate(ch[2:]): s.add(st, organ(hz(nn), 4.0 * s.beat, 0.35), (-0.3, 0.3)[k])
    mel = [(0, 'C5', 1.5), (1.5, 'D5', .5), (2, 'E5', 1), (3, 'G5', 1), (4, 'F#5', 2), (6, 'D5', 2), (8, 'E5', 1), (9, 'G5', 1), (10, 'A5', 1), (11, 'B5', 1), (12, 'A5', 4),
           (16, 'F5', 1.5), (17.5, 'G5', .5), (18, 'A5', 1), (19, 'C6', 1), (20, 'B5', 2), (22, 'G5', 2), (24, 'F5', 1), (25, 'E5', 1), (26, 'D5', 1), (27, 'B4', 1), (28, 'C5', 4)]
    for p, nn, l in mel:
        s.add(p, fiddle(hz(nn) / 2, l * s.beat * 0.92, 0.22), 0.2)
    return s.render(0.32, 2.6)


@song('sketch_ch4_lab_c')
def sketch_ch4_lab_c():
    """C 研究塔を登る：女王の待つ塔の頂上へ。小太鼓の行進と蒸気の息、オルガンが堂々と和音を重ね、フィドルが誇り高く、チェレスタが上に光る。だんだん高みへ（イの長調・112）"""
    s = Song(112, 8)
    prog = [('A2', 'E3', 'B3'), ('D3', 'A3', 'E4'), ('F#2', 'C#3', 'G#3'), ('E3', 'B3', 'F#4'), ('A2', 'E3', 'B3'), ('B2', 'F#3', 'C#4'), ('C#3', 'G#3', 'D#4'), ('E3', 'B3', 'G#4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for p, v in ((0, 0.22), (0.75, 0.1), (1, 0.14), (2, 0.2), (2.75, 0.1), (3, 0.14), (3.5, 0.1), (3.75, 0.1)): s.add(st + p, snare(v * (1 + b * 0.04)), 0.1)
        for i in range(4): s.add(st + i, piston(0.15), -0.3)
        for p in (0, 1, 2, 3): s.add(st + p, pizz(hz(ch[0]) * (1, 1.5, 2, 1.5)[int(p)], 0.36), -0.1)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.15), -0.1)
        for k, nn in enumerate(ch[1:]): s.add(st, organ(hz(nn), 4.0 * s.beat, 0.38 + b * 0.02), (-0.3, 0.3)[k])
        s.add(st + 3.5, celesta(hz(ch[2]) * 2, 0.1), 0.5)
    mel = [(0, 'E5', 1.5), (1.5, 'A5', .5), (2, 'A5', 1), (3, 'B5', 1), (4, 'C#6', 2), (6, 'B5', 1), (7, 'A5', 1), (8, 'G#5', 1), (9, 'A5', 1), (10, 'B5', 1), (11, 'E5', 1), (12, 'F#5', 4),
           (16, 'A5', 1.5), (17.5, 'B5', .5), (18, 'C#6', 1), (19, 'D6', 1), (20, 'E6', 2), (22, 'D#6', 1), (23, 'C#6', 1), (24, 'B5', 1), (25, 'C#6', 1), (26, 'D#6', 1), (27, 'F#6', 1), (28, 'E6', 4)]
    for p, nn, l in mel:
        s.add(p, fiddle(hz(nn) / 2, l * s.beat * 0.92, 0.24), 0.15)
    return s.render(0.34, 2.8)



# ── 4章ステージ10〜12（研究所の外壁・実験棟・女王の研究塔）：試作B「ガラスの実験室」を仕上げる ──
LAB_A = [('F2', 'C3', 'G3', 'A3'), ('G2', 'D3', 'A3', 'B3'), ('F2', 'C3', 'G3', 'A3'), ('G2', 'D3', 'A3', 'B3'), ('D3', 'A3', 'E4', 'F4'), ('C3', 'G3', 'D4', 'E4'), ('Bb2', 'F3', 'C4', 'D4'), ('C3', 'G3', 'D4', 'E4')]
LAB_C = [('D3', 'A3', 'E4', 'F#4'), ('E3', 'B3', 'F#4', 'G#4'), ('D3', 'A3', 'E4', 'F#4'), ('E3', 'B3', 'F#4', 'G#4'), ('B2', 'F#3', 'C#4', 'D4'), ('A2', 'E3', 'B3', 'C#4'), ('Bb2', 'F3', 'C4', 'D4'), ('C3', 'G3', 'D4', 'E4')]
LAB_CELL = ['A5', 'C6', 'B5', 'G5', 'E5', 'G5', 'B5', 'C6']
LAB_MEL = [(0, 'C5', 1.5), (1.5, 'D5', .5), (2, 'E5', 1), (3, 'G5', 1), (4, 'F#5', 2), (6, 'D5', 2), (8, 'E5', 1), (9, 'G5', 1), (10, 'A5', 1), (11, 'B5', 1), (12, 'A5', 4),
           (16, 'F5', 1.5), (17.5, 'G5', .5), (18, 'A5', 1), (19, 'C6', 1), (20, 'B5', 2), (22, 'G5', 2), (24, 'F5', 1), (25, 'E5', 1), (26, 'D5', 1), (27, 'B4', 1), (28, 'C5', 4)]


@song('bgm_battle_ch4_lab')
def bgm_battle_ch4_lab():
    """4章ステージ10〜12（研究所の外壁・実験棟・女王の研究塔）「ガラスの実験室」（試作B から）：ヘのリディア・120・32小節（約1分4秒）で切れ目なくくり返す。
    1〜8 チェレスタが繊細な仕掛けのような節、試験管の泡、歯車の刻み、オルガンとフィドルが好奇心あふれる明るい旋律 →
    9〜16 チェレスタが旋律を高く、フィドルが下で応える → 17〜24 雷の柱（レ→ミ…）：チェレスタが電気のように細かく走り、雷のバチバチ、小太鼓がきびきびと →
    25〜32 フィドルとチェレスタが一緒に旋律、オルガンが厚く。頭へ"""
    s = Song(120, 32)
    prog = LAB_A + LAB_A + LAB_C + LAB_A
    for b, ch in enumerate(prog):
        st = b * 4; sec = b // 8
        if sec == 2:
            for i in range(16):   # 電気のように走るチェレスタ
                s.add(st + i * 0.25, celesta(hz(ch[(1, 2, 3, 2, 0, 1, 2, 3)[i % 8]]) * 2, 0.07), 0.4 * (1 if i % 2 else -1))
            for p, v in ((0, 0.18), (1, 0.12), (2, 0.16), (2.75, 0.08), (3, 0.12), (3.5, 0.1)): s.add(st + p, snare(v), 0.1)
            if b % 2 == 1: s.add(st + 3, zap(0.07), rng.uniform(-0.6, 0.6))
        else:
            for i, nn in enumerate(LAB_CELL): s.add(st + i * 0.5, celesta(hz(nn) / 2 * (2 ** (2 / 12) if b % 2 else 1), 0.11 if sec != 1 else 0.08), -0.25)
            s.add(st, snare(0.13), 0.1); s.add(st + 2.5, snare(0.1), 0.1)
            if sec == 3: s.add(st + 1.5, snare(0.08), 0.1)
            for k in range(3): s.add(st + rng.uniform(0.2, 3.8), drip(0.035), rng.uniform(-0.7, 0.7))   # 試験管の泡
        for p in (0, 1, 2, 3): s.add(st + p, tick(0.07, p % 2 == 0), 0.35)
        s.add(st, piston(0.12), -0.3); s.add(st + 2, piston(0.12), -0.3)
        for p, m in ((0, 1), (1.5, 2), (2, 1.5)): s.add(st + p, pizz(hz(ch[0]) * m, 0.34), -0.1)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.12), -0.1)
        g = 1.35 if sec in (2, 3) else 1.0
        for k, nn in enumerate(ch[2:]): s.add(st, organ(hz(nn), 4.0 * s.beat, 0.35 * g), (-0.3, 0.3)[k])
        if b == 31:
            for p in (3.25, 3.5, 3.75): s.add(st + p, tick(0.08), 0.0)
    for p, nn, l in LAB_MEL: s.add(p, fiddle(hz(nn) / 2, l * s.beat * 0.92, 0.23), 0.2)
    for p, nn, l in LAB_MEL:   # 9〜16：チェレスタが旋律、フィドルが下で
        s.add(32 + p, celesta(hz(nn), 0.17), -0.15)
    for p, nn in ((0, 'A3'), (4, 'D4'), (8, 'C4'), (12, 'F4'), (16, 'A3'), (20, 'G3'), (24, 'D4'), (28, 'E4')):
        s.add(32 + p, fiddle(hz(nn), 3.6 * s.beat, 0.2), 0.25)
    elec = [(0, 'A4', 2), (2, 'B4', 2), (4, 'C#5', 2), (6, 'D#5', 2), (8, 'E5', 4), (12, 'D#5', 4), (16, 'F#5', 2), (18, 'E5', 2), (20, 'C#5', 4), (24, 'D5', 2), (26, 'E5', 2), (28, 'G5', 4)]
    for p, nn, l in elec:   # 17〜24：フィドルが鋭く
        s.add(64 + p, fiddle(hz(nn) / 2, l * s.beat * 0.92, 0.27), 0.15)
    for p, nn, l in LAB_MEL:   # 25〜32：フィドルとチェレスタ
        s.add(96 + p, fiddle(hz(nn) / 2, l * s.beat * 0.92, 0.25), 0.2); s.add(96 + p, celesta(hz(nn), 0.1), -0.3)
    return s.render(0.32, 2.6)



# ── 4章ステージ4（歯車の広場）のボス「砲兵隊長」＋砲兵の陣形の試作：歯車の時計塔（ニの長調・4拍子・120）から切り替わる。リズムははっきり変える ──
def cannon(vel=0.3):
    """遠くの大砲「ドーン」：低くふくらむ爆発と、こもった余韻（高い音は落とす）"""
    d = 1.4
    n = n_of(d); t = np.arange(n) / SR
    boom = lp(noise(d), 180, 4) * np.exp(-t / 0.35) * np.clip(t / 0.005, 0, 1)
    thump = np.sin(2 * np.pi * 50 * t * (1 + 0.6 * np.exp(-t / 0.05))) * np.exp(-t / 0.25)
    crack = lp(bp(noise(0.05), 300, 1500), 1500, 2) * np.exp(-np.arange(n_of(0.05)) / SR / 0.012)
    x = boom / (np.abs(boom).max() + 1e-9) + thump * 0.8
    x[:len(crack)] += crack * 0.4
    return x / (np.abs(x).max() + 1e-9) * vel


@song('sketch_ch4_gunner_a')
def sketch_ch4_gunner_a():
    """A 砲兵隊の号令：速い2拍子の軍の行進。小太鼓の連打、拍の頭で大砲がドーン、蒸気オルガンが号令のように和音を吹き、フィドルがきびきびした旋律（ニのミクソリディア・146）"""
    s = Song(146, 8)
    prog = [('D3', 'A3', 'F#4'), ('D3', 'A3', 'F#4'), ('C3', 'G3', 'E4'), ('D3', 'A3', 'F#4'), ('G2', 'D3', 'B3'), ('C3', 'G3', 'E4'), ('D3', 'A3', 'F#4'), ('A2', 'E3', 'C#4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for p, v in ((0, 0.24), (0.5, 0.12), (1, 0.18), (1.5, 0.12), (1.75, 0.1), (2, 0.22), (2.5, 0.12), (3, 0.18), (3.25, 0.1), (3.5, 0.12), (3.75, 0.12)):
            s.add(st + p, snare(v), 0.1)
        if b % 2 == 0: s.add(st, cannon(0.3), rng.uniform(-0.4, 0.4))
        for p in (0, 1, 2, 3): s.add(st + p, pizz(hz(ch[0]) * (1, 1.5)[int(p) % 2], 0.38), -0.1)
        for p in (0, 2): s.add(st + p, piston(0.14), -0.3)
        for p in (0, 1.5, 2):
            for k, nn in enumerate(ch[1:]): s.add(st + p, organ(hz(nn), (1.2 if p == 0 else 0.4) * s.beat, 0.42), (-0.3, 0.3)[k])
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.15), -0.1)
    mel = [(0, 'A4', .5), (.5, 'A4', .5), (1, 'D5', 1), (2, 'F#5', 1), (3, 'E5', .5), (3.5, 'D5', .5), (4, 'C5', 1), (5, 'E5', 1), (6, 'G5', 2),
           (8, 'F#5', .5), (8.5, 'E5', .5), (9, 'D5', 1), (10, 'A4', 1), (11, 'D5', 1), (12, 'E5', 4),
           (16, 'B4', .5), (16.5, 'B4', .5), (17, 'D5', 1), (18, 'G5', 1), (19, 'F#5', .5), (19.5, 'E5', .5), (20, 'C5', 1), (21, 'E5', 1), (22, 'G5', 2),
           (24, 'F#5', 1), (25, 'A5', 1), (26, 'G5', 1), (27, 'E5', 1), (28, 'C#5', 2), (30, 'E5', 2)]
    for p, nn, l in mel:
        s.add(p, fiddle(hz(nn) / 2, l * s.beat * 0.9, 0.25), 0.15)
    return s.render(0.32, 2.6)


@song('sketch_ch4_gunner_b')
def sketch_ch4_gunner_b():
    """B 時計じかけの砲撃：時計塔の歯車に合わせて正確に撃つ5拍子。歯車の刻みが5つずつ回り、大砲が決まった所でドーン、チェレスタの機械のような節、オルガンとフィドル（トのリディア・132）"""
    s = Song(132, 8, beats=5)
    prog = [('G2', 'D3', 'A3'), ('A2', 'E3', 'B3'), ('G2', 'D3', 'A3'), ('A2', 'E3', 'B3'), ('E3', 'B3', 'F#4'), ('C3', 'G3', 'D4'), ('D3', 'A3', 'E4'), ('D3', 'A3', 'F#4')]
    for b, ch in enumerate(prog):
        st = b * 5
        for i in range(10): s.add(st + i * 0.5, tick(0.08 if i % 2 == 0 else 0.05, i % 2 == 0), 0.35)
        for p, v in ((0, 0.22), (1.5, 0.14), (3, 0.2), (4, 0.12)): s.add(st + p, snare(v), 0.1)
        s.add(st + 3, cannon(0.28), rng.uniform(-0.4, 0.4))
        for p in (0, 3): s.add(st + p, piston(0.15), -0.3)
        for p, m in ((0, 1), (1.5, 1.5), (3, 1), (4, 2)): s.add(st + p, pizz(hz(ch[0]) * m, 0.36), -0.1)
        for i, k in enumerate((1, 2, 1, 2, 0)): s.add(st + i, celesta(hz(ch[k]) * 2, 0.1), -0.25)
        s.add(st, cello(hz(ch[0]), 5 * s.beat, 0.14), -0.1)
        for k, nn in enumerate(ch[1:]): s.add(st, organ(hz(nn), 5 * s.beat, 0.38), (-0.3, 0.3)[k])
    mel = [(0, 'D5', 1.5), (1.5, 'E5', 1.5), (3, 'C#5', 2), (5, 'E5', 1.5), (6.5, 'F#5', 1.5), (8, 'B4', 2), (10, 'D5', 1.5), (11.5, 'E5', 1.5), (13, 'F#5', 2), (15, 'G5', 1.5), (16.5, 'A5', 1.5), (18, 'F#5', 2),
           (20, 'B5', 3), (23, 'G5', 2), (25, 'E5', 3), (28, 'C5', 2), (30, 'D5', 1.5), (31.5, 'E5', 1.5), (33, 'F#5', 2), (35, 'A5', 5)]
    for p, nn, l in mel:
        s.add(p, fiddle(hz(nn) / 2, l * s.beat * 0.92, 0.24), 0.15)
    return s.render(0.32, 2.6)


@song('sketch_ch4_gunner_c')
def sketch_ch4_gunner_c():
    """C 広場の砲撃戦：時計塔の広場で撃ち合う、駆ける6拍子。大砲が交互にドーン、蒸気の息が駆け、オルガンが大きな和音、フィドルが速く華やかに駆け回る（ホのドリア・8分＝276）"""
    s = Song(276, 8, beats=12)
    prog = [('E3', 'B3', 'G4'), ('D3', 'A3', 'F#4'), ('C3', 'G3', 'E4'), ('D3', 'A3', 'F#4'), ('E3', 'B3', 'G4'), ('A2', 'E3', 'C#4'), ('C3', 'G3', 'E4'), ('B2', 'F#3', 'D#4')]
    for b, ch in enumerate(prog):
        st = b * 12
        for i in range(12): s.add(st + i, piston(0.14 if i % 3 == 0 else 0.07), -0.3 if i % 2 else 0.3)
        for p, v in ((0, 0.22), (3, 0.14), (6, 0.2), (9, 0.14), (10, 0.1), (11, 0.12)): s.add(st + p, snare(v), 0.1)
        s.add(st + (0 if b % 2 == 0 else 6), cannon(0.3), -0.5 if b % 2 == 0 else 0.5)
        for p in (0, 3, 6, 9): s.add(st + p, pizz(hz(ch[0]) * (1, 1.5, 2, 1.5)[p // 3], 0.36), -0.1)
        s.add(st, cello(hz(ch[0]), 12 * s.beat, 0.15), -0.1)
        for k, nn in enumerate(ch[1:]): s.add(st, organ(hz(nn), 12 * s.beat, 0.42), (-0.3, 0.3)[k])
    run = []
    notes = ['B4', 'E5', 'G5', 'B5', 'A5', 'G5', 'F#5', 'E5', 'D5', 'F#5', 'A5', 'F#5']
    for bar in range(8):
        for i in range(12):
            if (bar % 2 == 1) and i >= 6: continue
            run.append((bar * 12 + i, notes[(i + bar * 2) % 12], 1))
    for p, nn, l in run:
        s.add(p, fiddle(hz(nn) / 2, l * s.beat * 0.85, 0.2), 0.15)
    for bar in (1, 3, 5, 7):
        s.add(bar * 12 + 6, fiddle(hz(('E5', 'F#5', 'G5', 'D#5')[bar // 2]) / 2, 5 * s.beat, 0.24), 0.15)
    return s.render(0.32, 2.6)



# ── 4章ステージ4（歯車の広場）のボス「砲兵隊長」：試作C「広場の砲撃戦」を仕上げる ──
GUN_A = [('E3', 'B3', 'G4'), ('D3', 'A3', 'F#4'), ('C3', 'G3', 'E4'), ('D3', 'A3', 'F#4'), ('E3', 'B3', 'G4'), ('A2', 'E3', 'C#4'), ('C3', 'G3', 'E4'), ('B2', 'F#3', 'D#4')]
GUN_C = [('C3', 'G3', 'E4'), ('D3', 'A3', 'F#4'), ('B2', 'F#3', 'D4'), ('E3', 'B3', 'G4'), ('A2', 'E3', 'C#4'), ('D3', 'A3', 'F#4'), ('G2', 'D3', 'B3'), ('B2', 'F#3', 'D#4')]
GUN_RUN = ['B4', 'E5', 'G5', 'B5', 'A5', 'G5', 'F#5', 'E5', 'D5', 'F#5', 'A5', 'F#5']


@song('bgm_boss_ch4_s4')
def bgm_boss_ch4_s4():
    """4章ステージ4（歯車の広場）のボス「砲兵隊長」＋砲兵の陣形「広場の砲撃戦」（試作C から）：ホのドリア・駆ける6拍子（12/8・8分＝276）・32小節（約1分23秒）で切れ目なくくり返す。歯車の時計塔（4拍子）から登場で2秒かけて切り替わる。
    1〜8 大砲が左右で交互にドーン、蒸気の息が駆け、オルガンの大きな和音、フィドルが速く華やかに駆け回る →
    9〜16 砲兵の陣形：小太鼓の連打、オルガンが旋律を堂々と、フィドルが答える・大砲が毎小節 → 17〜24 砲撃の合間（ド→レ→シ…）：太鼓は大きな拍だけ、チェレスタと歯車の刻み、フィドルが伸びやかに →
    25〜32 総攻撃：フィドルが駆け回り、オルガンの旋律と大砲が全部。頭へ"""
    s = Song(276, 32, beats=12)
    prog = GUN_A + GUN_A + GUN_C + GUN_A
    for b, ch in enumerate(prog):
        st = b * 12; sec = b // 8
        if sec == 2:
            for p in (0, 6): s.add(st + p, piston(0.15), -0.3)
            for p, v in ((0, 0.2), (6, 0.16)): s.add(st + p, snare(v), 0.1)
            for i in range(12): s.add(st + i, tick(0.06 if i % 3 == 0 else 0.035, i % 2 == 0), 0.35)
            for i, k in enumerate((1, 2, 1, 2)): s.add(st + i * 3, celesta(hz(ch[k]) * (2, 2, 4, 2)[i], 0.12), -0.3)
            if b % 4 == 3: s.add(st + 6, cannon(0.26), rng.uniform(-0.5, 0.5))
        else:
            for i in range(12): s.add(st + i, piston(0.14 if i % 3 == 0 else 0.07), -0.3 if i % 2 else 0.3)
            hits = ((0, 0.22), (3, 0.14), (6, 0.2), (9, 0.14), (10, 0.1), (11, 0.12))
            if sec >= 1: hits = hits + ((1, 0.1), (2, 0.12), (4, 0.1), (5, 0.12), (7, 0.1), (8, 0.12))
            for p, v in hits: s.add(st + p, snare(v), 0.1)
            s.add(st + (0 if b % 2 == 0 else 6), cannon(0.3), -0.5 if b % 2 == 0 else 0.5)
            if sec >= 1: s.add(st + (6 if b % 2 == 0 else 0), cannon(0.22), 0.5 if b % 2 == 0 else -0.5)
        for p in (0, 3, 6, 9): s.add(st + p, pizz(hz(ch[0]) * (1, 1.5, 2, 1.5)[p // 3], 0.36), -0.1)
        s.add(st, cello(hz(ch[0]), 12 * s.beat, 0.15), -0.1)
        g = {0: 1.3, 1: 1.0, 2: 1.3, 3: 1.1}[sec]
        for k, nn in enumerate(ch[1:]): s.add(st, organ(hz(nn), 12 * s.beat, 0.42 * g), (-0.3, 0.3)[k])
    def runs(base, v=0.2):
        for bar in range(8):
            for i in range(12):
                if (bar % 2 == 1) and i >= 6: continue
                s.add(base + bar * 12 + i, fiddle(hz(GUN_RUN[(i + bar * 2) % 12]) / 2, s.beat * 0.85, v), 0.15)
        for bar in (1, 3, 5, 7):
            s.add(base + bar * 12 + 6, fiddle(hz(('E5', 'F#5', 'G5', 'D#5')[bar // 2]) / 2, 5 * s.beat, v * 1.2), 0.15)
    runs(0, 0.26); runs(288, 0.21)
    org = [(0, 'E4', 6), (6, 'G4', 6), (12, 'F#4', 6), (18, 'D4', 6), (24, 'E4', 6), (30, 'G4', 6), (36, 'A4', 12),
           (48, 'B4', 6), (54, 'A4', 6), (60, 'G4', 6), (66, 'E4', 6), (72, 'C4', 6), (78, 'E4', 6), (84, 'D#4', 12)]
    for p, nn, l in org:   # 9〜16：オルガンが旋律、25〜32 も重なる
        s.add(96 + p, organ(hz(nn), l * s.beat * 0.95, 0.9), 0.0)
        s.add(288 + p, organ(hz(nn), l * s.beat * 0.95, 0.7), 0.0)
    for p, nn in ((10, 'B4'), (34, 'A4'), (58, 'D5'), (82, 'F#5')):
        s.add(96 + p, fiddle(hz(nn) / 2, 2 * s.beat, 0.24), 0.25)
    calm = [(0, 'G4', 12), (12, 'A4', 12), (24, 'F#4', 12), (36, 'B4', 12), (48, 'A4', 12), (60, 'F#4', 12), (72, 'G4', 12), (84, 'D#4', 12)]
    for p, nn, l in calm:   # 17〜24：フィドルが伸びやかに
        s.add(192 + p, fiddle(hz(nn) / 2, l * s.beat * 0.95, 0.3), 0.15)
    return s.render(0.32, 2.6)



# ── 4章ステージ8（機関庫）のボス「機関長」（ドワーフ）＋機械工の厚い陣形の試作：凍える工場（ホの明るいドリア・4拍子・126）から切り替わる ──
@song('sketch_ch4_engineer_a')
def sketch_ch4_engineer_a():
    """A 全速前進：機関長が機関車の釜を全開にする。蒸気の息が速い2拍子で駆け、汽笛が何度も鳴り、オルガンが力強く、フィドルが勢いよく（イのミクソリディア・152）"""
    s = Song(152, 8)
    prog = [('A2', 'E3', 'C#4'), ('A2', 'E3', 'C#4'), ('G2', 'D3', 'B3'), ('A2', 'E3', 'C#4'), ('D3', 'A3', 'F#4'), ('G2', 'D3', 'B3'), ('A2', 'E3', 'C#4'), ('E3', 'B3', 'G#4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for i in range(16): s.add(st + i * 0.25, piston(0.16 if i % 2 == 0 else 0.08), -0.3 if i % 4 < 2 else 0.3)
        for p, v in ((0, 0.24), (1, 0.18), (2, 0.22), (3, 0.18), (3.5, 0.12)): s.add(st + p, snare(v), 0.1)
        for p in (1.75, 3.75): s.add(st + p, tick(0.08, False), 0.0)
        for i in range(8): s.add(st + i * 0.5, pizz(hz(ch[0]) * (1, 2)[i % 2], 0.36 if i % 2 == 0 else 0.24), -0.1)
        s.add(st, cello(hz(ch[0]), 4.0 * s.beat, 0.15), -0.1)
        for p in (0, 2):
            for k, nn in enumerate(ch[1:]): s.add(st + p, organ(hz(nn), 1.8 * s.beat, 0.45), (-0.3, 0.3)[k])
    mel = [(0, 'E5', 1), (1, 'A5', 1), (2, 'C#6', 1), (3, 'B5', 1), (4, 'A5', 1), (5, 'G5', 1), (6, 'E5', 2), (8, 'F#5', 1), (9, 'G5', 1), (10, 'A5', 1), (11, 'B5', 1), (12, 'C#6', 4),
           (16, 'D6', 1), (17, 'C#6', 1), (18, 'B5', 1), (19, 'A5', 1), (20, 'G5', 1), (21, 'A5', 1), (22, 'B5', 2), (24, 'A5', 1), (25, 'G5', 1), (26, 'F#5', 1), (27, 'E5', 1), (28, 'G#5', 4)]
    for p, nn, l in mel:
        s.add(p, fiddle(hz(nn) / 2, l * s.beat * 0.9, 0.25), 0.15)
    for p in (0, 8, 16, 24): s.add(p, whistle(560 if p % 16 == 0 else 620, 1.2, 0.09), 0.5)
    return s.render(0.32, 2.6)


@song('sketch_ch4_engineer_b')
def sketch_ch4_engineer_b():
    """B 鉄の巨人たち：機械工の厚い陣形が、重い足取りで迫る3拍子。蒸気の吹き出し、低いオルガンと低い弦、小太鼓は重く、フィドルが太く誇り高い旋律（ハの長調・100）"""
    s = Song(100, 16, beats=3)
    prog = [('C3', 'G3', 'E4'), ('C3', 'G3', 'E4'), ('F2', 'C3', 'A3'), ('G2', 'D3', 'B3'), ('A2', 'E3', 'C4'), ('F2', 'C3', 'A3'), ('D3', 'A3', 'F4'), ('G2', 'D3', 'B3')]
    for b in range(16):
        ch = prog[b // 2]; st = b * 3
        s.add(st, snare(0.24), 0.1); s.add(st + 1, snare(0.1), 0.1); s.add(st + 2, snare(0.14), 0.1)
        s.add(st, piston(0.2), -0.3); s.add(st + 1.5, piston(0.1), 0.3)
        if b % 4 == 3: s.add(st + 1, steam(0.08), rng.uniform(-0.5, 0.5))
        s.add(st, pizz(hz(ch[0]), 0.42), -0.1); s.add(st + 2, pizz(hz(ch[1]), 0.3), -0.1)
        s.add(st + 1, tick(0.07, False), 0.35)
        if b % 2 == 0:
            s.add(st, cello(hz(ch[0]), 6 * s.beat, 0.2), -0.1)
            for k, nn in enumerate(ch): s.add(st, organ(hz(nn) / (2 if k == 0 else 1), 6 * s.beat, 0.45), (-0.3, 0.0, 0.3)[k])
    mel = [(0, 'G4', 2), (2, 'C5', 1), (3, 'E5', 3), (6, 'D5', 2), (8, 'C5', 1), (9, 'B4', 3), (12, 'A4', 2), (14, 'C5', 1), (15, 'F5', 3), (18, 'E5', 2), (20, 'D5', 1), (21, 'G4', 3),
           (24, 'E5', 2), (26, 'G5', 1), (27, 'E5', 3), (30, 'C5', 2), (32, 'E5', 1), (33, 'A5', 3), (36, 'F5', 2), (38, 'E5', 1), (39, 'D5', 3), (42, 'B4', 3), (45, 'D5', 3)]
    for p, nn, l in mel:
        s.add(p, fiddle(hz(nn) / 2, l * s.beat * 0.95, 0.26), 0.15)
    return s.render(0.36, 3.0)


@song('sketch_ch4_engineer_c')
def sketch_ch4_engineer_c():
    """C 鉄の歯車：大きな機械が噛み合って回る7拍子（2・2・3）。歯車の刻みと蒸気の息が組み合わさり、オルガンの短い和音、フィドルとチェレスタが機械の中を駆ける（ホのドリア・8分＝264）"""
    s = Song(264, 8, beats=14)
    prog = [('E3', 'B3', 'G4'), ('D3', 'A3', 'F#4'), ('C3', 'G3', 'E4'), ('D3', 'A3', 'F#4'), ('E3', 'B3', 'G4'), ('A2', 'E3', 'C#4'), ('C3', 'G3', 'E4'), ('B2', 'F#3', 'D#4')]
    for b, ch in enumerate(prog):
        st = b * 14
        for p, v in ((0, 0.24), (2, 0.14), (4, 0.2), (7, 0.22), (9, 0.14), (11, 0.2), (13, 0.1)): s.add(st + p, snare(v), 0.1)
        for p in (0, 2, 4, 7, 9, 11): s.add(st + p, piston(0.15 if p in (0, 7) else 0.09), -0.3)
        for i in range(14): s.add(st + i, tick(0.06 if i in (0, 4, 7, 11) else 0.035, i % 2 == 0), 0.35)
        for p in (0, 4, 7, 11):
            for k, nn in enumerate(ch[1:]): s.add(st + p, organ(hz(nn), 1.6 * s.beat, 0.42), (-0.3, 0.3)[k])
        for p in (0, 2, 4, 7, 9, 11): s.add(st + p, pizz(hz(ch[0]) * (2 if p in (2, 9) else 1), 0.36), -0.1)
        s.add(st, cello(hz(ch[0]), 14 * s.beat, 0.14), -0.1)
    mel = [(0, 'B4', 4), (4, 'E5', 3), (7, 'D5', 4), (11, 'B4', 3), (14, 'A4', 7), (21, 'B4', 4), (25, 'C5', 3), (28, 'E5', 7), (35, 'D5', 4), (39, 'F#5', 3),
           (56, 'G5', 4), (60, 'F#5', 3), (63, 'E5', 7), (70, 'D5', 4), (74, 'B4', 3), (77, 'C#5', 7), (84, 'E5', 4), (88, 'G5', 3), (91, 'F#5', 7), (98, 'E5', 7), (105, 'D#5', 7)]
    for p, nn, l in mel:
        s.add(p, fiddle(hz(nn) / 2, l * s.beat * 0.95, 0.25), 0.15)
    for p in range(0, 112, 7): s.add(p + 5, celesta(hz(('E6', 'B5', 'G5', 'D6')[(p // 7) % 4]) / 2, 0.08), -0.4)
    return s.render(0.32, 2.6)



# ── 4章ステージ8（機関庫）のボス「機関長」＋機械工の厚い陣形：試作C「鉄の歯車」を仕上げる ──
GEAR_A = [('E3', 'B3', 'G4'), ('D3', 'A3', 'F#4'), ('C3', 'G3', 'E4'), ('D3', 'A3', 'F#4'), ('E3', 'B3', 'G4'), ('A2', 'E3', 'C#4'), ('C3', 'G3', 'E4'), ('B2', 'F#3', 'D#4')]
GEAR_C = [('C3', 'G3', 'E4'), ('D3', 'A3', 'F#4'), ('B2', 'F#3', 'D4'), ('E3', 'B3', 'G4'), ('C3', 'G3', 'E4'), ('A2', 'E3', 'C#4'), ('D3', 'A3', 'F#4'), ('B2', 'F#3', 'D#4')]
GEAR_MEL = [(0, 'B4', 4), (4, 'E5', 3), (7, 'D5', 4), (11, 'B4', 3), (14, 'A4', 7), (21, 'B4', 4), (25, 'C5', 3), (28, 'E5', 7), (35, 'D5', 4), (39, 'F#5', 3),
            (56, 'G5', 4), (60, 'F#5', 3), (63, 'E5', 7), (70, 'D5', 4), (74, 'B4', 3), (77, 'C#5', 7), (84, 'E5', 4), (88, 'G5', 3), (91, 'F#5', 7), (98, 'E5', 7), (105, 'D#5', 7)]


@song('bgm_boss_ch4_s8')
def bgm_boss_ch4_s8():
    """4章ステージ8（機関庫）のボス「機関長」（ドワーフ）＋機械工の厚い陣形「鉄の歯車」（試作C から）：ホのドリア・7拍子（2・2・3。8分＝264）・24小節（約1分16秒）で切れ目なくくり返す。凍える工場（4拍子）から登場で2秒かけて切り替わる。
    1〜8 大きな機械が噛み合って回る：歯車の刻みと蒸気の息が組み合わさり、オルガンの短い和音、フィドルとチェレスタが機械の中を駆ける →
    9〜16 機械工の厚い陣形（ド→レ→シ…）：蒸気の吹き出し、小太鼓が重く、オルガンが低く旋律、フィドルが答える →
    17〜24 全開：フィドルの旋律とオルガン、チェレスタ、汽笛が全部重なる。頭へ"""
    s = Song(264, 24, beats=14)
    prog = GEAR_A + GEAR_C + GEAR_A
    for b, ch in enumerate(prog):
        st = b * 14; sec = b // 8
        hits = ((0, 0.24), (2, 0.14), (4, 0.2), (7, 0.22), (9, 0.14), (11, 0.2), (13, 0.1))
        if sec == 1: hits = ((0, 0.3), (4, 0.24), (7, 0.28), (11, 0.24), (12, 0.12), (13, 0.14))
        for p, v in hits: s.add(st + p, snare(v), 0.1)
        for p in (0, 2, 4, 7, 9, 11): s.add(st + p, piston(0.15 if p in (0, 7) else 0.09), -0.3)
        for i in range(14): s.add(st + i, tick(0.06 if i in (0, 4, 7, 11) else 0.035, i % 2 == 0), 0.35)
        if sec == 1 and b % 2 == 1: s.add(st + 9, steam(0.08), rng.uniform(-0.5, 0.5))
        for p in (0, 4, 7, 11):
            for k, nn in enumerate(ch[1:]): s.add(st + p, organ(hz(nn), 1.6 * s.beat, 0.42 * (1.2 if sec != 1 else 1.0)), (-0.3, 0.3)[k])
        for p in (0, 2, 4, 7, 9, 11): s.add(st + p, pizz(hz(ch[0]) * (2 if p in (2, 9) else 1), 0.36), -0.1)
        s.add(st, cello(hz(ch[0]), 14 * s.beat, 0.15 if sec != 1 else 0.2), -0.1)
        if b == 23:
            for p in (12, 12.5, 13, 13.5): s.add(st + p, snare(0.12), 0.1)
    for base, v in ((0, 0.33), (224, 0.27)):
        for p, nn, l in GEAR_MEL: s.add(base + p, fiddle(hz(nn) / 2, l * s.beat * 0.95, v), 0.15)
        for p in range(0, 112, 7): s.add(base + p + 5, celesta(hz(('E6', 'B5', 'G5', 'D6')[(p // 7) % 4]) / 2, 0.08 if base == 0 else 0.1), -0.4)
    low = [(0, 'G3', 7), (7, 'E3', 7), (14, 'A3', 7), (21, 'F#3', 7), (28, 'D3', 7), (35, 'F#3', 7), (42, 'G3', 7), (49, 'B3', 7),
           (56, 'C4', 7), (63, 'B3', 7), (70, 'A3', 7), (77, 'C#4', 7), (84, 'A3', 7), (91, 'F#3', 7), (98, 'B3', 7), (105, 'D#4', 7)]
    for p, nn, l in low:   # 9〜16：オルガンが低く旋律
        s.add(112 + p, organ(hz(nn), l * s.beat * 0.95, 1.0), 0.0)
        s.add(224 + p, organ(hz(nn), l * s.beat * 0.95, 0.6), 0.0)
    for p, nn in ((5, 'B4'), (19, 'C5'), (33, 'D5'), (47, 'E5'), (61, 'E5'), (75, 'D5'), (89, 'C5'), (103, 'F#5')):
        s.add(112 + p, fiddle(hz(nn) / 2, 2 * s.beat, 0.25), 0.25)
    for p in (224, 280): s.add(p, whistle(560, 1.6, 0.09), 0.5)
    return s.render(0.32, 2.6)



# ── 4章ステージ12（女王の研究塔）のボス「科学の女王」と「エルフの王子」（2人で戦う）の試作：章の最後のボス。ガラスの実験室（ヘのリディア・4拍子・120）から切り替わる ──
QUEEN_THEME = [(0, 'B4', 2), (2, 'E5', 1), (3, 'G#5', 2), (5, 'F#5', 1), (6, 'E5', 2), (8, 'B5', 1), (9, 'A5', 3)]   # 女王の旋律（3拍子で書く）


@song('sketch_ch4_queen_a')
def sketch_ch4_queen_a():
    """A 科学の女王：塔の頂上の、気高く華やかな大円舞曲。蒸気オルガンが大きな3拍子の和音、チェレスタがきらめき、フィドルが女王の旋律を優雅に、小太鼓と蒸気の息（ホの長調・138）"""
    s = Song(138, 16, beats=3)
    prog = [('E3', 'B3', 'G#4'), ('E3', 'B3', 'G#4'), ('A2', 'E3', 'C#4'), ('B2', 'F#3', 'D#4'), ('C#3', 'G#3', 'E4'), ('A2', 'E3', 'C#4'), ('F#2', 'C#3', 'A3'), ('B2', 'F#3', 'D#4'),
            ('E3', 'B3', 'G#4'), ('G#2', 'D#3', 'B3'), ('A2', 'E3', 'C#4'), ('A2', 'E3', 'C4'), ('E3', 'B3', 'G#4'), ('C#3', 'G#3', 'E4'), ('F#2', 'C#3', 'A3'), ('B2', 'F#3', 'D#4')]
    for b, ch in enumerate(prog):
        st = b * 3
        s.add(st, pizz(hz(ch[0]), 0.42), -0.1); s.add(st, cello(hz(ch[0]), 3 * s.beat, 0.14), -0.1)
        for p in (1, 2):
            for k, nn in enumerate(ch[1:]): s.add(st + p, organ(hz(nn), 0.8 * s.beat, 0.45), (-0.3, 0.3)[k])
        s.add(st, snare(0.18), 0.1); s.add(st + 2, snare(0.1), 0.1)
        s.add(st, piston(0.14), -0.3)
        for i, k in enumerate((1, 2, 1)): s.add(st + i + 0.5, celesta(hz(ch[k]) * 2, 0.09), rng.uniform(-0.7, 0.7))
    for base in (0, 24):
        for p, nn, l in QUEEN_THEME + [(12 + p, nn, l) for p, nn, l in ((0, 'C#6', 2), (2, 'B5', 1), (3, 'A5', 2), (5, 'G#5', 1), (6, 'F#5', 3), (9, 'D#5', 3))]:
            f = hz(nn) * (2 ** (-1 / 12) if base == 24 and p == 9 else 1)
            s.add(base + p, fiddle(f / 2, l * s.beat * 0.92, 0.25), 0.15)
    return s.render(0.36, 3.0)


@song('sketch_ch4_queen_b')
def sketch_ch4_queen_b():
    """B 雷の大実験：塔の頂上の巨大な実験装置が動き出す。速い6拍子で、チェレスタが電流のように駆け上がり、雷が何度もはじけ、蒸気オルガンが高まっていく。フィドルが鋭く（イの明るいドリア・8分＝288）"""
    s = Song(288, 8, beats=12)
    prog = [('A2', 'E3', 'C4'), ('G2', 'D3', 'B3'), ('F2', 'C3', 'A3'), ('G2', 'D3', 'B3'), ('A2', 'E3', 'C#4'), ('D3', 'A3', 'F#4'), ('F2', 'C3', 'A3'), ('E3', 'B3', 'G#4')]
    for b, ch in enumerate(prog):
        st = b * 12
        for i in range(12): s.add(st + i, celesta(hz(ch[(1, 2, 1, 2)[i % 4]]) * (2 if i < 6 else 4), 0.07), -0.4 + 0.8 * i / 11)   # 駆け上がる電流
        for p, v in ((0, 0.22), (3, 0.12), (6, 0.2), (9, 0.12), (10, 0.1), (11, 0.12)): s.add(st + p, snare(v), 0.1)
        for p in (0, 6): s.add(st + p, piston(0.16), -0.3)
        s.add(st + (9 if b % 2 == 0 else 4), zap(0.08), rng.uniform(-0.6, 0.6))
        for p in (0, 3, 6, 9): s.add(st + p, pizz(hz(ch[0]) * (1, 1.5, 2, 1.5)[p // 3], 0.36), -0.1)
        s.add(st, cello(hz(ch[0]), 12 * s.beat, 0.15), -0.1)
        for k, nn in enumerate(ch[1:]): s.add(st, organ(hz(nn), 12 * s.beat, 0.36 + b * 0.02), (-0.3, 0.3)[k])
    mel = [(0, 'E5', 3), (3, 'A5', 3), (6, 'G5', 3), (9, 'E5', 3), (12, 'D5', 6), (18, 'B4', 6), (24, 'C5', 3), (27, 'D5', 3), (30, 'E5', 3), (33, 'G5', 3), (36, 'A5', 12),
           (48, 'A5', 3), (51, 'B5', 3), (54, 'C6', 6), (60, 'B5', 3), (63, 'A5', 3), (66, 'F#5', 6), (72, 'A5', 3), (75, 'G5', 3), (78, 'E5', 6), (84, 'G#5', 12)]
    for p, nn, l in mel:
        s.add(p, fiddle(hz(nn) / 2, l * s.beat * 0.92, 0.25), 0.15)
    return s.render(0.32, 2.6)


@song('sketch_ch4_queen_c')
def sketch_ch4_queen_c():
    """C 女王と王子：2人の旋律がかけ合う5拍子。女王はチェレスタと蒸気オルガンで気高く、王子はフィドルで北の国の踊りのように。最後は2人が重なる。歯車と小太鼓（ホのリディア・132）"""
    s = Song(132, 8, beats=5)
    prog = [('E3', 'B3', 'G#4'), ('F#3', 'C#4', 'A#4'), ('E3', 'B3', 'G#4'), ('F#3', 'C#4', 'A#4'), ('C#3', 'G#3', 'E4'), ('A2', 'E3', 'C#4'), ('B2', 'F#3', 'D#4'), ('B2', 'F#3', 'D#4')]
    for b, ch in enumerate(prog):
        st = b * 5
        for i in range(10): s.add(st + i * 0.5, tick(0.07 if i % 2 == 0 else 0.04, i % 2 == 0), 0.35)
        for p, v in ((0, 0.22), (1.5, 0.12), (3, 0.2), (4, 0.12), (4.5, 0.1)): s.add(st + p, snare(v), 0.1)
        for p in (0, 3): s.add(st + p, piston(0.15), -0.3)
        for p, m in ((0, 1), (1.5, 1.5), (3, 1), (4, 2)): s.add(st + p, pizz(hz(ch[0]) * m, 0.36), -0.1)
        s.add(st, cello(hz(ch[0]), 5 * s.beat, 0.14), -0.1)
        for k, nn in enumerate(ch[1:]): s.add(st, organ(hz(nn), 5 * s.beat, 0.36), (-0.3, 0.3)[k])
    queen = [(0, 'B5', 1.5), (1.5, 'G#5', 1.5), (3, 'E5', 2), (5, 'A#5', 1.5), (6.5, 'F#5', 1.5), (8, 'C#5', 2), (20, 'G#5', 1.5), (21.5, 'E5', 1.5), (23, 'C#5', 2), (25, 'F#5', 1.5), (26.5, 'D#5', 1.5), (28, 'B4', 2)]
    for p, nn, l in queen:   # 女王
        s.add(p, celesta(hz(nn) / 2, 0.18), -0.3); s.add(p, organ(hz(nn) / 2, l * s.beat * 0.95, 0.5), -0.2)
    prince = [(10, 'E4', .5), (10.5, 'G#4', .5), (11, 'B4', 1), (12, 'A#4', .5), (12.5, 'B4', .5), (13, 'C#5', 1), (14, 'D#5', 1), (15, 'E5', 1.5), (16.5, 'C#5', 1.5), (18, 'B4', 2),
              (30, 'B4', .5), (30.5, 'C#5', .5), (31, 'D#5', 1), (32, 'E5', .5), (32.5, 'F#5', .5), (33, 'G#5', 1), (34, 'A#5', 1), (35, 'B5', 5)]
    for p, nn, l in prince:   # 王子
        s.add(p, fiddle(hz(nn) / 2 * 2, l * s.beat * 0.9, 0.24), 0.3)
    for p, nn, l in ((35, 'D#5', 5),):   # 最後は重なる
        s.add(p, celesta(hz(nn) / 2, 0.16), -0.3); s.add(p, organ(hz(nn) / 2, l * s.beat * 0.95, 0.5), -0.2)
    return s.render(0.34, 2.8)


# ── 女王と王子の試作（作り直し・2026-11-09）：前の3つは落ち着きすぎた。ボスらしい威風を出し、魔法を使うエルフ（王子＝2章の声・ダルシマー・リュート・笛）と、
#    魔法が使えず追い出されたエルフの子孫（女王＝4章のオルガン・フィドル・歯車・蒸気）が協力して戦う曲にする。王子の旋律は2章の「森の舞の頭」、女王の旋律は QUEEN_THEME ──
DUO_PRINCE = [(0, 'F#5', 1), (1, 'E5', .5), (1.5, 'D5', .5), (2, 'B4', 1), (3, 'A4', 1), (4, 'D5', 1), (5, 'C#5', 3)]   # 王子（ロの短調・4拍子）
DUO_QUEEN = [(0, 'A4', 1.5), (1.5, 'D5', .5), (2, 'F#5', 1.5), (3.5, 'E5', .5), (4, 'D5', 1.5), (5.5, 'A5', .5), (6, 'F#5', 2)]   # 女王（ニの長調・4拍子）


def war_hit(s, p, v, pan=0.0):
    """威風の大太鼓：戦太鼓とオルガンの低い音を一緒に"""
    s.add(p, war_drum(v), pan)


@song('sketch_ch4_duo_a')
def sketch_ch4_duo_a():
    """A 魔法と蒸気の共闘：速い4拍子（168）を3・3・2で強く刻む。魔法の打楽器（指の太鼓・鳴子）と機械の打楽器（小太鼓・ピストン）が一緒に駆け、戦太鼓が威風を出す。
    1〜2 王子の旋律（笛とエルフの声）→ 3〜4 女王の旋律（フィドルとオルガン）→ 5〜6 王子の旋律をフィドルと笛が一緒に → 7〜8 2人の旋律が同時に重なり汽笛 →
    9〜16 もう一度、こんどは2人の旋律がはじめから一緒に（ロの短調→ニの長調）"""
    s = Song(168, 16)
    prog = [('B2', 'F#3', 'B3', 'D4'), ('G2', 'D3', 'G3', 'B3'), ('D3', 'A3', 'D4', 'F#4'), ('A2', 'E3', 'A3', 'C#4'),
            ('B2', 'F#3', 'B3', 'D4'), ('G2', 'D3', 'G3', 'B3'), ('E2', 'B2', 'E3', 'G3'), ('F#2', 'C#3', 'F#3', 'A#3')]
    for b, ch in enumerate(prog + prog):
        st = b * 4
        for p in (0, 1.5, 3): s.add(st + p, organ(hz(ch[1]) / 2, 1.0 * s.beat, 0.5), 0.0)   # 低いオルガンの強拍
        war_hit(s, st, 0.42); war_hit(s, st + 1.5, 0.28); war_hit(s, st + 3, 0.32)
        for i in range(8):
            acc = i in (0, 3, 6)
            s.add(st + i * 0.5, snare(0.2 if acc else 0.08), 0.1)
        elf_hits(s, st, ((0, True, 0.4), (1.5, True, 0.34), (3, True, 0.34), (2.5, False, 0.2), (3.5, False, 0.22)), 0.06, (0.5, 1, 2, 2.5, 3.5))
        for p in (0, 1.5, 3): s.add(st + p, piston(0.15), -0.3)
        for i in range(8):   # 魔法（ダルシマー）と機械（歯車）が交互に
            if i % 2 == 0: s.add(st + i * 0.5, dulcimer(hz(ch[(1, 2, 3, 2)[i // 2]]) * 2, 0.06), 0.35)
            else: s.add(st + i * 0.5, tick(0.05, True), -0.35)
        for p, m in ((0, 1), (1, 2), (1.5, 1), (2.5, 2), (3, 1), (3.5, 2)): s.add(st + p, pizz(hz(ch[0]) * m, 0.38), -0.1)
        s.add(st, cello(hz(ch[0]), 4 * s.beat, 0.2), -0.1)
        for p in (0, 1.5, 3):
            for k, nn in enumerate(ch[2:]): s.add(st + p, organ(hz(nn), 0.9 * s.beat, 0.4), (-0.3, 0.3)[k])
        s.add(st, choir(hz(ch[2]), 4 * s.beat, 0.06, 'a', 6), 0.3); s.add(st, choir(hz(ch[3]), 4 * s.beat, 0.05, 'a', 6), -0.3)
    for base, g in ((0, 1.0), (16, 0.8), (24, 0.85), (32, 0.9), (40, 0.8), (56, 0.85)):   # 王子
        for p, nn, l in DUO_PRINCE:
            s.add(base + p, flute(hz(nn), l * s.beat * 0.92, 0.13 * g), 0.3)
            s.add(base + p, choir(hz(nn) / 2, l * s.beat * 0.95, 0.12 * g, 'o', 6, 0.06), 0.1)
    for base in (16, 40):
        for p, nn, l in DUO_PRINCE: s.add(base + p, fiddle(hz(nn) / 2, l * s.beat * 0.92, 0.25), -0.15)
    for base, g, low in ((8, 1.0, False), (24, 0.85, True), (32, 0.9, True), (48, 1.0, False), (56, 0.85, True)):   # 女王（low：王子の下で重なる）
        for p, nn, l in DUO_QUEEN:
            f = hz(nn) * (2 ** (-1 / 12) if base in (24, 56) else 1) * (0.5 if low else 1)
            s.add(base + p, fiddle(f / 2 * (2 if low else 1), l * s.beat * 0.92, 0.27 * g), -0.15)
            s.add(base + p, organ(f / 2, l * s.beat * 0.95, 0.55 * g), -0.2)
    for p in (24, 28, 56, 60): s.add(p, whistle(560 if p % 8 == 0 else 620, 1.2, 0.08), 0.5)
    return s.render(0.32, 2.6)


@song('sketch_ch4_duo_b')
def sketch_ch4_duo_b():
    """B 魔導の大機関：王子の魔法で女王の機関が動く。速い12/8（8分＝330）。1小節の前半はエルフの声とダルシマーの魔法の一撃、後半はオルガンと蒸気とピストンの機械の一撃が答える。
    1〜4 魔法と機械の打ち合い → 5〜8 王子の旋律（フィドルとエルフの声が一緒に。ホのドリア）→ 9〜12 ホの長調に開いて女王の旋律、雷と汽笛（2つの力が1つになる）"""
    s = Song(330, 12, beats=12)
    prog = [('E2', 'B2', 'E3', 'G3', 'B3'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('D3', 'A3', 'D4', 'F#4', 'A4'), ('A2', 'E3', 'A3', 'C#4', 'E4'),
            ('E2', 'B2', 'E3', 'G3', 'B3'), ('C3', 'G3', 'C4', 'E4', 'G4'), ('A2', 'E3', 'A3', 'C#4', 'E4'), ('B2', 'F#3', 'B3', 'D#4', 'F#4'),
            ('E2', 'B2', 'E3', 'G#3', 'B3'), ('C#3', 'G#3', 'C#4', 'E4', 'G#4'), ('A2', 'E3', 'A3', 'C#4', 'E4'), ('B2', 'F#3', 'B3', 'D#4', 'F#4')]
    for b, ch in enumerate(prog):
        st = b * 12; sec = b // 4; g0 = 2.3 if sec == 0 else 1.0   # 1〜4 は旋律がないので一撃を大きく
        war_hit(s, st, 0.45); war_hit(s, st + 6, 0.38)
        if sec == 2: war_hit(s, st + 9, 0.3)
        # 前半：魔法の一撃（声の和音・ダルシマーが駆け上がる・鳴子）
        for k, nn in enumerate(ch[2:]): s.add(st, choir(hz(nn), 3.5 * s.beat, 0.07 * g0, 'a', 6, 0.03), (-0.35, 0.0, 0.35)[k])
        for i in range(6): s.add(st + i, dulcimer(hz(ch[(2, 3, 4, 3, 4, 2)[i]]) * (2 if i < 3 else 4) / (2 if i >= 3 else 1), 0.06), -0.4 + 0.15 * i)
        for p in (1, 2, 4, 5): s.add(st + p, shaker(0.06), 0.4)
        for p, v in ((0, 0.4), (3, 0.32), (5, 0.18)): s.add(st + p, finger_drum(v), 0.0)
        # 後半：機械の一撃（オルガン・蒸気・ピストン・小太鼓）
        for k, nn in enumerate(ch[2:]): s.add(st + 6, organ(hz(nn), 3.5 * s.beat, 0.42 * g0), (-0.3, 0.0, 0.3)[k])
        s.add(st + 6, organ(hz(ch[1]) / 2, 3.5 * s.beat, 0.5 * g0), 0.0)
        for p in (6, 8, 9, 11): s.add(st + p, piston(0.16 if p in (6, 9) else 0.1), -0.3)
        for p, v in ((6, 0.22), (8, 0.1), (9, 0.18), (10, 0.1), (11, 0.14)): s.add(st + p, snare(v), 0.1)
        if b % 2 == 1 and sec == 0: s.add(st + 9, steam(0.07), rng.uniform(-0.5, 0.5))
        if sec == 2 and b % 2 == 0: s.add(st + 10, zap(0.07), rng.uniform(-0.6, 0.6))
        for p in (0, 3, 6, 9): s.add(st + p, pizz(hz(ch[0]) * (1, 2, 1, 1.5)[p // 3], 0.4), -0.1)
        s.add(st, cello(hz(ch[0]), 12 * s.beat, 0.2), -0.1)
        if sec >= 1:   # 5〜12：両方の和音が小節いっぱいに
            s.add(st, choir(hz(ch[3]), 12 * s.beat, 0.05, 'a', 6), 0.3)
            for i in range(0, 12, 3): s.add(st + i, celesta(hz(ch[(2, 3, 4, 3)[i // 3]]) * 2, 0.06), rng.uniform(-0.6, 0.6))
    prince = [(0, 'B4', 6), (6, 'A4', 3), (9, 'G4', 3), (12, 'E4', 6), (18, 'D4', 6), (24, 'G4', 6), (30, 'F#4', 18)]   # 王子の旋律（ホのドリア・12/8）
    for base in (48, 72):
        for p, nn, l in prince:
            f = hz(nn) * (2 ** (2 / 12) if base == 72 and p >= 24 else 1)
            s.add(base + p, fiddle(f, l * s.beat * 0.92, 0.27), -0.15)
            s.add(base + p, choir(f, l * s.beat * 0.95, 0.12, 'o', 6, 0.05), 0.15)
    for p, nn, l in [(0, 'B4', 6), (6, 'E5', 3), (9, 'G#5', 6), (15, 'F#5', 3), (18, 'E5', 6), (24, 'B5', 3), (27, 'A5', 9), (36, 'G#5', 6), (42, 'F#5', 6)]:   # 女王の旋律（ホの長調）
        s.add(96 + p, fiddle(hz(nn) / 2, l * s.beat * 0.92, 0.28), -0.15)
        s.add(96 + p, organ(hz(nn) / 2, l * s.beat * 0.95, 0.5), -0.2)
        s.add(96 + p, flute(hz(nn), l * s.beat * 0.92, 0.09), 0.3)   # 王子の笛が女王の旋律を一緒に
    s.add(96, whistle(560, 1.4, 0.08), 0.5)
    return s.render(0.32, 2.6)


@song('sketch_ch4_duo_c')
def sketch_ch4_duo_c():
    """C 黒髪と金の髪：9/8（2・2・2・3。8分＝300）。リュートとダルシマー（魔法）と歯車とピストン（機械）が8分ずつ噛み合う刻み。オルガンとエルフの声の大きな和音、戦太鼓。
    1〜4 王子の旋律（エルフの声と低いオルガンで重く）→ 5〜8 女王の旋律（フィドル。ダルシマーがこだまのように後を追う）→ 9〜12 2人の旋律を追いかけ合い、雷（嬰への短調→イの長調）"""
    s = Song(300, 12, beats=9)
    prog = [('F#2', 'C#3', 'F#3', 'A3', 'C#4'), ('D3', 'A3', 'D4', 'F#4', 'A4'), ('E2', 'B2', 'E3', 'G#3', 'B3'), ('C#3', 'G#3', 'C#4', 'E#4', 'G#4'),
            ('A2', 'E3', 'A3', 'C#4', 'E4'), ('E2', 'B2', 'E3', 'G#3', 'B3'), ('F#2', 'C#3', 'F#3', 'A3', 'C#4'), ('D3', 'A3', 'D4', 'F#4', 'A4'),
            ('F#2', 'C#3', 'F#3', 'A3', 'C#4'), ('D3', 'A3', 'D4', 'F#4', 'A4'), ('B2', 'F#3', 'B3', 'D4', 'F#4'), ('C#3', 'G#3', 'C#4', 'E#4', 'G#4')]
    for b, ch in enumerate(prog):
        st = b * 9; sec = b // 4
        for i in range(9):   # 魔法（偶数の8分）と機械（奇数の8分）が噛み合う
            if i % 2 == 0: s.add(st + i, (lute(hz(ch[(2, 3, 4, 3, 2)[i // 2]]), 0.17) if i in (0, 4, 8) else dulcimer(hz(ch[(2, 3, 4, 3, 2)[i // 2]]) * 2, 0.06)), -0.35)
            else: s.add(st + i, tick(0.06 if i != 7 else 0.04, True), 0.35)
        for p in (0, 2, 4, 6): s.add(st + p, piston(0.15 if p in (0, 6) else 0.09), -0.3)
        war_hit(s, st, 0.45); war_hit(s, st + 6, 0.36)
        if sec == 2: war_hit(s, st + 4, 0.28); war_hit(s, st + 8, 0.22)
        for p, v in ((0, 0.2), (2, 0.12), (4, 0.16), (6, 0.2), (7, 0.1), (8, 0.14)): s.add(st + p, snare(v), 0.1)
        elf_hits(s, st, ((0, True, 0.38), (4, True, 0.3), (6, True, 0.34)), 0.06, (1, 3, 5, 7.5))
        for p, m in ((0, 1), (2, 2), (4, 1), (6, 1.5), (7.5, 2)): s.add(st + p, pizz(hz(ch[0]) * m, 0.38), -0.1)
        s.add(st, cello(hz(ch[0]), 9 * s.beat, 0.2), -0.1)
        for k, nn in enumerate(ch[2:]):   # 大きな和音：オルガンとエルフの声
            s.add(st, organ(hz(nn), 5.8 * s.beat, 0.4), (-0.3, 0.0, 0.3)[k]); s.add(st + 6, organ(hz(nn), 2.8 * s.beat, 0.36), (-0.3, 0.0, 0.3)[k])
            s.add(st, choir(hz(nn), 9 * s.beat, 0.045, 'a', 6), (0.3, 0.0, -0.3)[k])
        if sec == 2 and b % 2 == 1: s.add(st + 7, zap(0.07), rng.uniform(-0.6, 0.6))
    prince = [(0, 'C#5', 2), (2, 'B4', 2), (4, 'A4', 2), (6, 'F#4', 3), (9, 'E4', 4), (13, 'A4', 2), (15, 'G#4', 3),
              (18, 'C#5', 2), (20, 'B4', 2), (22, 'A4', 2), (24, 'F#4', 3), (27, 'G#4', 4), (31, 'A4', 2), (33, 'E#4', 3)]   # 王子（2章の森の舞の頭を9/8に）
    queen = [(0, 'E4', 3), (3, 'A4', 1), (4, 'C#5', 3), (7, 'B4', 2), (9, 'A4', 3), (12, 'E5', 2), (14, 'D5', 4),
             (18, 'C#5', 3), (21, 'B4', 1), (22, 'A4', 3), (25, 'F#4', 2), (27, 'G#4', 4), (31, 'B4', 2), (33, 'C#5', 3)]   # 女王（イの長調）
    for p, nn, l in prince:   # 1〜4：エルフの声と低いオルガンで重く
        s.add(p, choir(hz(nn) / 2, l * s.beat * 0.95, 0.15, 'o', 8, 0.05), 0.1)
        s.add(p, organ(hz(nn) / 2, l * s.beat * 0.95, 0.55), -0.1)
        s.add(p, flute(hz(nn), l * s.beat * 0.92, 0.1), 0.3)
    for p, nn, l in queen:   # 5〜8：女王（フィドル）、ダルシマーがこだま
        s.add(36 + p, fiddle(hz(nn), l * s.beat * 0.92, 0.28), -0.15)
        s.add(36 + p + 1, dulcimer(hz(nn) * 2, 0.07), 0.4)
    for p, nn, l in prince:   # 9〜12：追いかけ合い
        s.add(72 + p, flute(hz(nn), l * s.beat * 0.92, 0.12), 0.3); s.add(72 + p, choir(hz(nn) / 2, l * s.beat * 0.95, 0.1, 'o', 6, 0.05), 0.1)
    for p, nn, l in queen:
        if p + 4.5 < 36: s.add(72 + p + 4.5, fiddle(hz(nn) / 2, l * s.beat * 0.92, 0.25), -0.2); s.add(72 + p + 4.5, organ(hz(nn) / 2, l * s.beat * 0.95, 0.4), -0.2)
    s.add(72, whistle(560, 1.4, 0.08), 0.5)
    return s.render(0.32, 2.6)


DUO_MAIN = [('B2', 'F#3', 'B3', 'D4'), ('G2', 'D3', 'G3', 'B3'), ('D3', 'A3', 'D4', 'F#4'), ('A2', 'E3', 'A3', 'C#4'),
            ('B2', 'F#3', 'B3', 'D4'), ('G2', 'D3', 'G3', 'B3'), ('E2', 'B2', 'E3', 'G3'), ('F#2', 'C#3', 'F#3', 'A#3')]
DUO_MAGIC = [('G2', 'D3', 'G3', 'B3'), ('A2', 'E3', 'A3', 'C#4'), ('F#2', 'C#3', 'F#3', 'A3'), ('B2', 'F#3', 'B3', 'D4'),
             ('G2', 'D3', 'G3', 'B3'), ('A2', 'E3', 'A3', 'C#4'), ('E2', 'B2', 'E3', 'G3'), ('F#2', 'C#3', 'F#3', 'A#3')]
DUO_MACHINE = [('D3', 'A3', 'D4', 'F#4'), ('A2', 'E3', 'A3', 'C#4'), ('B2', 'F#3', 'B3', 'D4'), ('G2', 'D3', 'G3', 'B3'),
               ('D3', 'A3', 'D4', 'F#4'), ('A2', 'E3', 'A3', 'C#4'), ('G2', 'D3', 'G3', 'B3'), ('A2', 'E3', 'A3', 'C#4')]
DUO_SPELL = [(0, 'D5', 2), (2, 'B4', 1), (3, 'D5', 1), (4, 'E5', 3), (7, 'C#5', 1), (8, 'F#5', 2), (10, 'E5', 1), (11, 'C#5', 1), (12, 'D5', 4),
             (16, 'B4', 2), (18, 'D5', 1), (19, 'G5', 1), (20, 'F#5', 2), (22, 'E5', 2), (24, 'G5', 2), (26, 'F#5', 1), (27, 'E5', 1), (28, 'F#5', 4)]   # 王子の魔法の歌
DUO_ENGINE = [(0, 'A4', 1.5), (1.5, 'D5', .5), (2, 'F#5', 1.5), (3.5, 'E5', .5), (4, 'D5', 1.5), (5.5, 'A5', .5), (6, 'F#5', 2),
              (8, 'B4', 1.5), (9.5, 'E5', .5), (10, 'G5', 1.5), (11.5, 'F#5', .5), (12, 'D5', 1.5), (13.5, 'B5', .5), (14, 'G5', 2),
              (16, 'A4', 1.5), (17.5, 'D5', .5), (18, 'F#5', 1.5), (19.5, 'E5', .5), (20, 'D5', 1.5), (21.5, 'A5', .5), (22, 'F#5', 2),
              (24, 'G5', 2), (26, 'F#5', 1), (27, 'E5', 1), (28, 'E5', 2), (30, 'C#5', 2)]   # 女王の機関の旋律


def duo_bar(s, st, ch, mode):
    """女王と王子の1小節（4拍子・3・3・2）。mode：main（2人）・magic（王子の魔法：声とダルシマーとリュート、機械は控えめ）・machine（女王の機関：ピストンと小太鼓と歯車、オルガン）・climax（全部）"""
    mg = mode in ('main', 'magic', 'climax'); mc = mode in ('main', 'machine', 'climax')
    big = 1.15 if mode == 'climax' else 1.0
    war_hit(s, st, 0.42 * big); war_hit(s, st + 1.5, 0.28 * big); war_hit(s, st + 3, 0.32 * big)
    if mode == 'climax': war_hit(s, st + 2.5, 0.2)
    for p in (0, 1.5, 3): s.add(st + p, organ(hz(ch[1]) / 2, 1.0 * s.beat, 0.5 if mode != 'magic' else 0.3), 0.0)
    if mc:
        for i in range(8): s.add(st + i * 0.5, snare(0.2 if i in (0, 3, 6) else 0.08), 0.1)
        if mode == 'machine':
            for i in range(16):
                if i % 2: s.add(st + i * 0.25, snare(0.05), 0.1)
        for p in ((0, 1.5, 3) if mode != 'machine' else (0, 0.5, 1, 1.5, 2, 2.5, 3, 3.5)): s.add(st + p, piston(0.15 if p in (0, 1.5, 3) else 0.08), -0.3)
    else:
        for p in (0, 1.5, 3): s.add(st + p, snare(0.12), 0.1)
    if mg:
        elf_hits(s, st, ((0, True, 0.4), (1.5, True, 0.34), (3, True, 0.34), (2.5, False, 0.2), (3.5, False, 0.22)), 0.06 if mode != 'magic' else 0.08, (0.5, 1, 2, 2.5, 3.5))
    if mode == 'magic':   # ダルシマーが16分で駆け、リュートが3・3・2
        for i in range(16): s.add(st + i * 0.25, dulcimer(hz(ch[(1, 2, 3, 2)[i % 4]]) * 2, 0.055 if i % 2 else 0.07), 0.35 * (1 if i % 2 else -1))
        for p in (0, 1.5, 3): s.add(st + p, lute(hz(ch[2]), 0.2), -0.35)
    elif mode == 'machine':   # 歯車が16分で回り、チェレスタが分散和音
        for i in range(16): s.add(st + i * 0.25, tick(0.05 if i % 4 == 0 else 0.03, i % 2 == 0), 0.35)
        for i in range(4): s.add(st + i + 0.5, celesta(hz(ch[(1, 2, 3, 2)[i]]) * 2, 0.08), rng.uniform(-0.6, 0.6))
    else:   # 魔法（ダルシマー）と機械（歯車）が交互に
        for i in range(8):
            if i % 2 == 0: s.add(st + i * 0.5, dulcimer(hz(ch[(1, 2, 3, 2)[i // 2]]) * 2, 0.06), 0.35)
            else: s.add(st + i * 0.5, tick(0.05, True), -0.35)
    for p, m in ((0, 1), (1, 2), (1.5, 1), (2.5, 2), (3, 1), (3.5, 2)): s.add(st + p, pizz(hz(ch[0]) * m, 0.38), -0.1)
    s.add(st, cello(hz(ch[0]), 4 * s.beat, 0.2), -0.1)
    if mode != 'magic':
        for p in (0, 1.5, 3):
            for k, nn in enumerate(ch[2:]): s.add(st + p, organ(hz(nn), 0.9 * s.beat, 0.4 * (1.25 if mode == 'machine' else big)), (-0.3, 0.3)[k])
    cg = {'main': 1.0, 'magic': 2.2, 'machine': 0.5, 'climax': 1.5}[mode]
    s.add(st, choir(hz(ch[2]), 4 * s.beat, 0.06 * cg, 'a', 6), 0.3); s.add(st, choir(hz(ch[3]), 4 * s.beat, 0.05 * cg, 'a', 6), -0.3)


@song('bgm_boss_ch4_s12')
def bgm_boss_ch4_s12():
    """4章ステージ12（女王の研究塔）のボス「科学の女王」と「エルフの王子」（2人で戦う。章の最後のボス）「魔法と蒸気の共闘」（作り直した試作A から）：
    魔法を使うエルフ（王子＝2章の声・ダルシマー・リュート・笛、旋律は2章の「森の舞の頭」）と、魔法が使えず追い出されたエルフの子孫（女王＝4章のオルガン・フィドル・歯車・蒸気）が協力して戦う。
    ロの短調・速い4拍子（168）を3・3・2で強く刻み、戦太鼓で威風。40小節（約57秒）で切れ目なくくり返す。ガラスの実験室（4拍子・120）から登場で2秒かけて切り替わる。
    1〜8 2人の登場：王子の旋律（笛と声）→ 女王の旋律（フィドルとオルガン）→ 王子の旋律をフィドルと笛が一緒に → 2人が重なり汽笛 →
    9〜16 王子の魔法：エルフの声の和音が大きく、ダルシマーが16分で駆け、リュート、声と笛が魔法の歌 →
    17〜24 女王の機関：ピストンと小太鼓が16分で、歯車とチェレスタ、オルガンとフィドルが機関の旋律を堂々と、蒸気 →
    25〜32 2人の旋律がはじめから一緒に → 33〜40 全開：魔法の歌（声と笛）と機関の旋律（フィドルとオルガン）が同時に、汽笛。頭へ"""
    s = Song(168, 40)
    secs = [(DUO_MAIN, 'main'), (DUO_MAGIC, 'magic'), (DUO_MACHINE, 'machine'), (DUO_MAIN, 'main'), (DUO_MAGIC, 'climax')]
    for k, (prog, mode) in enumerate(secs):
        for b, ch in enumerate(prog): duo_bar(s, (k * 8 + b) * 4, ch, mode)
    for i in range(8): s.add(156 + i * 0.5, snare(0.08 + i * 0.02), 0.1)   # 頭へ戻る前の連打
    s.add(94, steam(0.08), -0.4); s.add(80, steam(0.08), 0.4)   # 女王の機関の蒸気
    # 1〜8・25〜32：2人の旋律
    for base, g in ((0, 1.0), (16, 0.8), (24, 0.85), (96, 0.9), (104, 0.8), (120, 0.85)):   # 王子
        for p, nn, l in DUO_PRINCE:
            s.add(base + p, flute(hz(nn), l * s.beat * 0.92, 0.13 * g), 0.3)
            s.add(base + p, choir(hz(nn) / 2, l * s.beat * 0.95, 0.12 * g, 'o', 6, 0.06), 0.1)
    for base in (16, 104):
        for p, nn, l in DUO_PRINCE: s.add(base + p, fiddle(hz(nn) / 2, l * s.beat * 0.92, 0.25), -0.15)
    for base, g, low in ((8, 1.0, False), (24, 0.85, True), (96, 0.9, True), (112, 1.0, False), (120, 0.85, True)):   # 女王
        for p, nn, l in DUO_QUEEN:
            f = hz(nn) * (2 ** (-1 / 12) if base in (24, 120) else 1) * (0.5 if low else 1)
            s.add(base + p, fiddle(f / 2 * (2 if low else 1), l * s.beat * 0.92, 0.27 * g), -0.15)
            s.add(base + p, organ(f / 2, l * s.beat * 0.95, 0.55 * g), -0.2)
    for p in (24, 28, 120, 124): s.add(p, whistle(560 if p % 8 == 0 else 620, 1.2, 0.08), 0.5)
    # 9〜16：王子の魔法の歌
    for p, nn, l in DUO_SPELL:
        s.add(32 + p, choir(hz(nn) / 2, l * s.beat * 0.95, 0.15, 'o', 8, 0.05), 0.1)
        s.add(32 + p, flute(hz(nn), l * s.beat * 0.92, 0.13), 0.3)
    # 17〜24：女王の機関の旋律
    for p, nn, l in DUO_ENGINE:
        s.add(64 + p, fiddle(hz(nn) / 2, l * s.beat * 0.92, 0.28), -0.15)
        s.add(64 + p, organ(hz(nn) / 2, l * s.beat * 0.95, 0.6), -0.2)
    # 33〜40：全開（魔法の歌と機関の旋律を同時に。機関の旋律は下で魔法の和音に合わせる）
    eng = [(0, 'B4', 4), (4, 'C#5', 4), (8, 'A4', 4), (12, 'F#4', 4), (16, 'G4', 4), (20, 'A4', 4), (24, 'B4', 2), (26, 'C#5', 2), (28, 'A#4', 4)]
    for p, nn, l in DUO_SPELL:
        s.add(128 + p, choir(hz(nn) / 2, l * s.beat * 0.95, 0.12, 'o', 8, 0.05), 0.1)
        s.add(128 + p, flute(hz(nn), l * s.beat * 0.92, 0.13), 0.3)
    for p, nn, l in eng:
        s.add(128 + p, fiddle(hz(nn) / 2, l * s.beat * 0.92, 0.26), -0.15)
        s.add(128 + p, organ(hz(nn) / 2, l * s.beat * 0.95, 0.5), -0.2)
    for p in (128, 144): s.add(p, whistle(560, 1.6, 0.08), 0.5)
    return s.render(0.32, 2.6)



# ━━━━━━━━━━ 5章「学問の大陸」（2026-11-09）━━━━━━━━━━
# 人間が中心の、法と統治のしっかりした一番人口の多い王国。住みやすくのどか。王道ファンタジーの王国の楽団：
# トランペットのファンファーレ・騎士のホルンの合奏・のどかなオーボエ・学院のチェンバロ・ティンパニ・シンバル・城の鐘・宿場町のタンバリン。1〜4章の主役の楽器は使わない
def trumpet(f, dur, vel=0.4, att=0.035):
    """王国のトランペット（ファンファーレ）：3章の角笛より速く立ち上がり、高く輝く。吹き始めの唇の「パッ」。耳に刺さる帯は抑える"""
    import make_se
    d = dur + 0.3
    n = n_of(d); t = np.arange(n) / SR
    env = np.clip(t / att, 0, 1) * np.clip((d - t) / 0.25, 0, 1) * (1 + 0.15 * np.exp(-t / 0.08))
    vib = 1 + 0.004 * np.sin(2 * np.pi * 5.6 * t + rng.uniform(0, 6.3)) * np.clip((t - 0.35) / 0.4, 0, 1)
    ph = 2 * np.pi * np.cumsum(f * vib) / SR
    out = np.zeros(n)
    for k in range(1, 24):
        if f * k > 4500: break
        bell_ = 1 + 0.9 * np.exp(-((f * k - 1300) / 450) ** 2)   # ラッパの朝顔の響き
        out += bell_ / k ** 0.8 * env ** (1 + 0.12 * (k - 1)) * np.sin(k * ph + rng.uniform(0, 6.3))
    lip = bp(noise(0.03), f, min(f * 4, 3000)) * np.exp(-np.arange(n_of(0.03)) / SR / 0.008) * 0.3
    out[:len(lip)] += lip
    return lp(make_se.tame(out, 12), 4200, 2) * vel * 0.35


def horns(f, dur, vel=0.4, att=0.15):
    """騎士のホルンの合奏：4本が少しずつずれて重なる、温かく気高い音。高い倍音は少なく、丸い"""
    d = dur + 0.5
    n = n_of(d); t = np.arange(n) / SR
    env = np.clip(t / att, 0, 1) ** 1.3 * np.clip((d - t) / 0.4, 0, 1)
    out = np.zeros(n)
    for v in range(4):
        vib = 1 + 0.003 * np.sin(2 * np.pi * rng.uniform(4.5, 5.2) * t + rng.uniform(0, 6.3)) * np.clip((t - 0.3) / 0.5, 0, 1)
        ph = 2 * np.pi * np.cumsum(f * 2 ** (rng.uniform(-6, 6) / 1200) * vib) / SR
        for k in range(1, 16):
            if f * k > 2500: break
            out += np.exp(-k * f / 900) / k ** 0.5 * env ** (1 + 0.2 * (k - 1)) * np.sin(k * ph + rng.uniform(0, 6.3))
    return lp(out / 4, 2200, 2) * vel * 0.6


def oboe(f, dur, vel=0.4):
    """オーボエ：鼻にかかった細く甘い葦の音。麦畑ののどかさにも、悲しみにも。少し深い揺れ"""
    import make_se
    d = dur + 0.2
    n = n_of(d); t = np.arange(n) / SR
    vib = 1 + 0.005 * np.sin(2 * np.pi * 5.3 * t + rng.uniform(0, 6.3)) * np.clip((t - 0.2) / 0.3, 0, 1)
    ph = 2 * np.pi * np.cumsum(f * vib) / SR
    out = np.zeros(n)
    for k in range(1, 20):
        if f * k > 4500: break
        form = 0.3 + 1.0 * np.exp(-((f * k - 1100) / 350) ** 2) + 0.25 * np.exp(-((f * k - 2900) / 500) ** 2)   # 鼻にかかる響き
        out += form / k ** 0.5 * np.sin(k * ph + rng.uniform(0, 6.3))
    breath = bp(pink(d), 900, 3000) * 0.03
    env = np.clip(t / 0.05, 0, 1) * np.clip((d - t) / 0.15, 0, 1) * (1 + 0.04 * np.sin(2 * np.pi * 0.6 * t))
    return lp(make_se.tame((out * 0.18 + breath) * env, 12), 4000, 2) * vel * 1.8


def harpsichord(f, vel=0.3):
    """チェンバロ（学院の鍵盤）：爪で弦をはじく、細く明るい音。2本の弦が少しずれる。すぐ消える"""
    import make_se
    d = 1.6
    n = n_of(d); t = np.arange(n) / SR
    out = np.zeros(n)
    tau0 = 1.0 * (220 / f) ** 0.5
    for s_ in range(2):
        det = 2 ** (rng.uniform(-3, 3) / 1200)
        for k in range(1, 22):
            fk = f * k * det
            if fk > 5000: break
            out += abs(np.sin(np.pi * k * 0.1)) / k ** 0.7 * np.sin(2 * np.pi * fk * t + rng.uniform(0, 6.3)) * np.exp(-t / (tau0 / (1 + 0.25 * (k - 1))))
    out *= np.clip(t / 0.001, 0, 1)
    jack = lp(noise(0.01), 3000, 2) * np.exp(-np.arange(n_of(0.01)) / SR / 0.002) * 0.1
    out[:len(jack)] += jack
    return lp(make_se.tame(out / 2, 14), 4500, 2) * vel * 0.4


def timpani(f, vel=0.4):
    """ティンパニ：音程のある大きな釜の太鼓。柔らかいばちの「ドン」と、皮の倍音（1・1.5・2・2.5倍あたり）が長く響く"""
    d = 2.2
    n = n_of(d); t = np.arange(n) / SR
    out = np.zeros(n)
    for r, a, tau in ((1.0, 1.0, 0.9), (1.5, 0.5, 0.6), (1.98, 0.3, 0.45), (2.44, 0.15, 0.3), (2.9, 0.08, 0.2)):
        out += a * np.sin(2 * np.pi * f * r * t * (1 + 0.01 * np.exp(-t / 0.05)) + rng.uniform(0, 6.3)) * np.exp(-t / tau)
    thump = lp(noise(0.05), 400, 2) * np.exp(-np.arange(n_of(0.05)) / SR / 0.012) * 0.8
    out[:len(thump)] += thump
    out *= np.clip(t / 0.004, 0, 1)
    return lp(out, 2500, 2) / (np.abs(out).max() + 1e-9) * vel


def timp_roll(s, p, beats, f, v0=0.1, v1=0.35, rate=8):
    """ティンパニのロール（だんだん大きく）：1拍に rate 回打つ"""
    k = int(beats * rate)
    for i in range(k): s.add(p + i / rate, timpani(f, v0 + (v1 - v0) * i / max(1, k - 1)) * 0.7, rng.uniform(-0.1, 0.1))


def cymbal(vel=0.15, dur=2.5, swell=False):
    """シンバル：柔らかいばちで打つ（swell は消え入りからふくらむ）。シャーンと広がるが、耳に刺さる帯は強く抑える"""
    import make_se
    n = n_of(dur); t = np.arange(n) / SR
    x = bp(noise(dur), 2500, 12000) + bp(noise(dur), 600, 2500) * 0.4
    env = (np.clip(t / dur, 0, 1) ** 2 * np.clip((dur - t) / 0.05, 0, 1)) if swell else (np.clip(t / 0.003, 0, 1) * np.exp(-t / (dur * 0.35)))
    x = lp(make_se.tame(x * env, 20), 6500, 2)
    return x / (np.abs(x).max() + 1e-9) * vel


def church_bell(f, vel=0.3):
    """城の鐘：大きな青銅の鐘。うなり（0.5倍）・打った音・短3度（1.2倍）・5度・8度が、ずれながら長く響く"""
    d = 5.0
    n = n_of(d); t = np.arange(n) / SR
    out = np.zeros(n)
    for r, a, tau in ((0.5, 0.6, 3.5), (1.0, 1.0, 2.2), (1.19, 0.5, 1.6), (1.5, 0.3, 1.2), (2.0, 0.4, 0.9), (2.51, 0.15, 0.5), (3.0, 0.08, 0.35)):
        out += a * np.sin(2 * np.pi * f * r * 2 ** (rng.uniform(-4, 4) / 1200) * t + rng.uniform(0, 6.3)) * np.exp(-t / tau)
    out *= np.clip(t / 0.003, 0, 1)
    clang = lp(noise(0.03), 1500, 2) * np.exp(-np.arange(n_of(0.03)) / SR / 0.006) * 0.3
    out[:len(clang)] += clang
    return lp(out, 3500, 2) / (np.abs(out).max() + 1e-9) * vel


def tambourine(vel=0.1):
    """タンバリン（宿場町）：小さな鈴の「シャン」。高い音は抑えて柔らかく"""
    import make_se
    d = 0.3
    n = n_of(d); t = np.arange(n) / SR
    x = sum(make_se.metal_bit(d, rng.uniform(2200, 3200), 0.05, 1.0, 8) for _ in range(3)) + bp(noise(d), 3000, 8000) * np.exp(-t / 0.05) * 0.5
    x = lp(make_se.tame(x, 18), 5000, 2)
    return x / (np.abs(x).max() + 1e-9) * vel


@song('sketch_ch5_instruments')
def sketch_ch5_instruments():
    """5章の楽器を順に：トランペットのファンファーレ → 騎士のホルンの合奏 → オーボエ → チェンバロ → ティンパニのロール → シンバル → 城の鐘 → タンバリン（ニの長調・100）"""
    s = Song(100, 12)
    for p, nn, l in ((0, 'D4', .5), (.5, 'D4', .5), (1, 'D4', .5), (1.5, 'F#4', .5), (2, 'A4', 1), (3, 'D5', 1)):
        s.add(p, trumpet(hz(nn), l * s.beat * 0.9, 0.4), 0.1)
    for i, chd in enumerate((('D3', 'F#3', 'A3'), ('G3', 'B3', 'D4'), ('A3', 'C#4', 'E4'), ('D3', 'F#3', 'A3'))):
        for nn in chd: s.add(4 + i * 2, horns(hz(nn), 2 * s.beat * 0.95, 0.35), 0.0)
    for p, nn, l in ((12, 'A4', 1), (13, 'B4', .5), (13.5, 'C#5', .5), (14, 'D5', 1.5), (15.5, 'E5', .5), (16, 'F#5', 2), (18, 'E5', 2)):
        s.add(p, oboe(hz(nn), l * s.beat * 0.95, 0.3), 0.0)
    for i in range(16): s.add(20 + i * 0.25, harpsichord(hz(('D4', 'F#4', 'A4', 'D5', 'A4', 'F#4', 'G4', 'B4')[i % 8]), 0.5), 0.1)
    timp_roll(s, 24, 2, hz('D2') * 1.0, 0.08, 0.4); s.add(26, timpani(hz('D2'), 0.5), 0.0); s.add(27, timpani(hz('A1'), 0.45), 0.0)
    s.add(28, cymbal(0.12, 2.0 * s.beat, True), 0.0); s.add(30, cymbal(0.18), 0.0)
    for i, nn in enumerate(('D4', 'A3', 'F#3', 'D3')): s.add(32 + i * 1.5, church_bell(hz(nn), 0.35), (-0.2, 0.2, -0.1, 0.1)[i])
    for p in (40, 41, 41.5, 42, 43, 43.5): s.add(p, tambourine(0.3), 0.3)
    return s.render(0.34, 2.8)


@song('sketch_ch5_road')
def sketch_ch5_road():
    """見本1「王国の街道」（のどかな王道ファンタジー）：麦畑の間の石の街道。オーボエののどかな旋律、ホルンの温かい和音、はじく弦が歩き、最後にトランペットのファンファーレ（ニの長調・108）"""
    s = Song(108, 8)
    prog = [('D3', 'F#3', 'A3', 'D4'), ('G2', 'G3', 'B3', 'D4'), ('B2', 'F#3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C#4'),
            ('G2', 'D3', 'G3', 'B3'), ('D3', 'F#3', 'A3', 'D4'), ('E3', 'G3', 'B3', 'E4'), ('A2', 'E3', 'A3', 'C#4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for p, m in ((0, 1), (1, 1.5), (2, 1), (3, 1.5)): s.add(st + p, pizz(hz(ch[0]) * m, 0.4), -0.1)
        for nn in ch[1:]: s.add(st, horns(hz(nn), 4 * s.beat * 0.95, 0.22), rng.uniform(-0.3, 0.3))
        s.add(st, timpani(hz(ch[0]) * (1 if hz(ch[0]) < 120 else 0.5), 0.25), 0.0); s.add(st + 2, timpani(hz(ch[0]) * (1 if hz(ch[0]) < 120 else 0.5), 0.15), 0.0)
        for p in (1, 3): s.add(st + p, harpsichord(hz(ch[3]), 0.12), 0.35)
    mel = [(0, 'F#5', 1.5), (1.5, 'E5', .5), (2, 'D5', 1), (3, 'A4', 1), (4, 'B4', 1.5), (5.5, 'C#5', .5), (6, 'D5', 2), (8, 'D5', 1), (9, 'F#5', 1), (10, 'E5', 1), (11, 'D5', 1), (12, 'C#5', 3), (15, 'A4', 1),
           (16, 'B4', 1.5), (17.5, 'C#5', .5), (18, 'D5', 1), (19, 'G5', 1), (20, 'F#5', 1.5), (21.5, 'E5', .5), (22, 'D5', 2), (24, 'G5', 1), (25, 'F#5', 1), (26, 'E5', 1), (27, 'D5', 1), (28, 'E5', 4)]
    for p, nn, l in mel: s.add(p, oboe(hz(nn), l * s.beat * 0.95, 0.38), 0.05)
    for p, nn, l in ((28, 'A4', .33), (28.33, 'A4', .33), (28.67, 'A4', .33), (29, 'D5', 1), (30, 'C#5', .5), (30.5, 'E5', 1.5)):
        s.add(p, trumpet(hz(nn), l * s.beat * 0.9, 0.3), -0.2)
    s.add(28, cymbal(0.08, 4 * s.beat * 0.6, True), 0.0)
    return s.render(0.34, 2.8)


@song('sketch_ch5_capital')
def sketch_ch5_capital():
    """見本2「王都の緊張」（国に入ってから）：白い城壁と学院の塔。ティンパニが休まず刻み、チェンバロが16分で張りつめ、ホルンが短く鋭く、トランペットが低く警告する（ニの短調・132）"""
    s = Song(132, 8)
    prog = [('D3', 'A3', 'D4', 'F4'), ('D3', 'A3', 'D4', 'F4'), ('Bb2', 'F3', 'Bb3', 'D4'), ('A2', 'E3', 'A3', 'C#4'),
            ('D3', 'A3', 'D4', 'F4'), ('G2', 'D3', 'G3', 'Bb3'), ('E2', 'Bb2', 'E3', 'G3'), ('A2', 'E3', 'A3', 'C#4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for p, v in ((0, 0.4), (0.75, 0.2), (1.5, 0.3), (2, 0.25), (2.75, 0.2), (3, 0.3), (3.5, 0.22)):
            s.add(st + p, timpani(hz('D2') if p not in (1.5, 3.5) else hz('A1'), v), 0.0)
        for i in range(16): s.add(st + i * 0.25, harpsichord(hz(ch[(1, 2, 3, 2)[i % 4]]) * (2 if i % 8 >= 4 else 1), 0.22 if i % 4 == 0 else 0.15), 0.3)
        for p in (0, 1.5):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn), 0.6 * s.beat, 0.3, 0.04), rng.uniform(-0.3, 0.3))
        s.add(st, cello(hz(ch[0]), 4 * s.beat, 0.2), -0.1)
        s.add(st, tremolo(hz(ch[2]) * 2, 4 * s.beat, 0.08), 0.3)
    for p, nn, l in ((0, 'D4', 3), (3, 'E4', .5), (3.5, 'F4', .5), (4, 'E4', 4), (8, 'F4', 3), (11, 'G4', .5), (11.5, 'F4', .5), (12, 'E4', 4),
                     (16, 'D4', 3), (19, 'F4', 1), (20, 'G4', 2), (22, 'A4', 2), (24, 'Bb4', 2), (26, 'A4', 2), (28, 'C#4', 4)):
        s.add(p, trumpet(hz(nn), l * s.beat * 0.92, 0.32), -0.15)
    s.add(28, cymbal(0.1, 4 * s.beat * 0.6, True), 0.0)
    return s.render(0.3, 2.4)


@song('sketch_ch5_hope')
def sketch_ch5_hope():
    """見本3「凱旋を願う」（城下町）：英雄・兵・騎士を送り出し、勝って帰ることを願う。ホルンの讃歌、トランペットが答え、城の鐘が祝福のように鳴る。ティンパニとシンバルで送り出す（変ロの長調・84）"""
    s = Song(84, 8)
    prog = [('Bb2', 'F3', 'Bb3', 'D4'), ('F2', 'F3', 'A3', 'C4'), ('G2', 'D3', 'G3', 'Bb3'), ('Eb3', 'G3', 'Bb3', 'Eb4'),
            ('Bb2', 'F3', 'Bb3', 'D4'), ('Eb3', 'G3', 'Bb3', 'Eb4'), ('C3', 'G3', 'C4', 'Eb4'), ('F2', 'F3', 'A3', 'C4')]
    for b, ch in enumerate(prog):
        st = b * 4
        s.add(st, cello(hz(ch[0]), 4 * s.beat, 0.25), -0.1); s.add(st, pizz(hz(ch[0]), 0.4), -0.1); s.add(st + 2, pizz(hz(ch[0]) * 1.5, 0.3), -0.1)
        for nn in ch[1:]: s.add(st, horns(hz(nn), 4 * s.beat * 0.95, 0.2), rng.uniform(-0.3, 0.3))
        s.add(st, timpani(hz('Bb1') if b % 2 == 0 else hz('F2'), 0.3), 0.0)
        if b % 2 == 0: s.add(st, church_bell(hz(ch[2]), 0.18), rng.uniform(-0.4, 0.4))
    hymn = [(0, 'D4', 2), (2, 'F4', 1), (3, 'Bb4', 1), (4, 'A4', 2), (6, 'F4', 2), (8, 'G4', 1.5), (9.5, 'A4', .5), (10, 'Bb4', 1), (11, 'D5', 1), (12, 'C5', 4),
            (16, 'D5', 2), (18, 'C5', 1), (19, 'Bb4', 1), (20, 'G4', 2), (22, 'Bb4', 2), (24, 'C5', 1.5), (25.5, 'Bb4', .5), (26, 'G4', 1), (27, 'Eb4', 1), (28, 'F4', 4)]
    for p, nn, l in hymn: s.add(p, horns(hz(nn), l * s.beat * 0.95, 0.42), 0.0)
    for p, nn, l in ((14, 'F5', .5), (14.5, 'F5', .5), (15, 'C5', 1), (30, 'F5', .33), (30.33, 'F5', .33), (30.67, 'F5', .33), (31, 'A5', 1)):
        s.add(p, trumpet(hz(nn), l * s.beat * 0.9, 0.3), 0.2)
    s.add(28, cymbal(0.1, 4 * s.beat * 0.7, True), 0.0)
    return s.render(0.36, 3.0)


@song('sketch_ch5_siege')
def sketch_ch5_siege():
    """見本4「城まで攻められて」（悲壮）：城門・回廊・月見の塔。弔いの鐘がゆっくり鳴り、オーボエが悲しい旋律、ホルンが低く重く、ティンパニのロールが迫る（ニの短調・和声的短音階・3拍子・76）"""
    s = Song(76, 12, beats=3)
    prog = [('D3', 'A3', 'D4', 'F4'), ('Bb2', 'F3', 'Bb3', 'D4'), ('G2', 'D3', 'G3', 'Bb3'), ('A2', 'E3', 'A3', 'C#4'),
            ('D3', 'A3', 'D4', 'F4'), ('F2', 'C3', 'F3', 'A3'), ('G2', 'D3', 'G3', 'Bb3'), ('A2', 'E3', 'A3', 'C#4'),
            ('Bb2', 'F3', 'Bb3', 'D4'), ('G2', 'D3', 'G3', 'Bb3'), ('E2', 'Bb2', 'E3', 'G3'), ('A2', 'E3', 'A3', 'C#4')]
    for b, ch in enumerate(prog):
        st = b * 3
        s.add(st, cello(hz(ch[0]), 3 * s.beat, 0.28), -0.1)
        for nn in ch[1:]: s.add(st, horns(hz(nn) / (2 if nn[-1] == '4' else 1), 3 * s.beat * 0.95, 0.2), rng.uniform(-0.3, 0.3))
        s.add(st, timpani(hz('D2') if b % 4 != 3 else hz('A1'), 0.35), 0.0)
        if b % 2 == 0: s.add(st, church_bell(hz('D3'), 0.25), -0.25)   # 弔いの鐘
        s.add(st + 1, tremolo(hz(ch[2]), 2 * s.beat, 0.06), 0.3)
    timp_roll(s, 33, 3, hz('A1'), 0.06, 0.35)
    lament = [(0, 'A4', 2), (2, 'F4', 1), (3, 'Bb4', 2), (5, 'A4', 1), (6, 'G4', 1.5), (7.5, 'F4', .5), (8, 'E4', 1), (9, 'A4', 3),
              (12, 'D5', 2), (14, 'C5', 1), (15, 'A4', 2), (17, 'F4', 1), (18, 'Bb4', 1.5), (19.5, 'A4', .5), (20, 'G4', 1), (21, 'E4', 3),
              (24, 'F4', 1), (25, 'G4', 1), (26, 'A4', 1), (27, 'Bb4', 2), (29, 'D5', 1), (30, 'C#5', 1.5), (31.5, 'Bb4', .5), (32, 'A4', 1), (33, 'A4', 3)]
    for p, nn, l in lament: s.add(p, oboe(hz(nn), l * s.beat * 0.95, 0.4), 0.05)
    return s.render(0.4, 3.4)


# ── 5章ステージ1〜2（王国の街道・国境の関所）の試作：のどかな王道ファンタジー（戦闘なので歩く速さより前へ） ──
@song('sketch_ch5_road_a')
def sketch_ch5_road_a():
    """A 麦畑の街道：麦畑の間の石の街道を進む、のどかに揺れる6拍子。オーボエの旋律、ホルンの温かい和音、チェンバロが軽く、はじく弦とティンパニが弾む（ニの長調・8分＝228）"""
    s = Song(228, 12, beats=6)
    prog = [('D3', 'F#3', 'A3', 'D4'), ('G2', 'G3', 'B3', 'D4'), ('D3', 'F#3', 'A3', 'D4'), ('A2', 'E3', 'A3', 'C#4'),
            ('B2', 'F#3', 'B3', 'D4'), ('G2', 'G3', 'B3', 'D4'), ('E3', 'G3', 'B3', 'E4'), ('A2', 'E3', 'A3', 'C#4'),
            ('G2', 'G3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C#4'), ('F#2', 'F#3', 'A#3', 'C#4'), ('B2', 'F#3', 'B3', 'D4')]
    prog[11] = ('A2', 'E3', 'G3', 'C#4')
    for b, ch in enumerate(prog):
        st = b * 6
        for p, m in ((0, 1), (2, 1.5), (3, 1), (5, 1.5)): s.add(st + p, pizz(hz(ch[0]) * m, 0.4), -0.1)
        for nn in ch[1:]: s.add(st, horns(hz(nn), 6 * s.beat * 0.95, 0.2), rng.uniform(-0.3, 0.3))
        tf = hz(ch[0]) * (0.5 if hz(ch[0]) > 120 else 1)
        s.add(st, timpani(tf, 0.3), 0.0); s.add(st + 3, timpani(tf, 0.18), 0.0); s.add(st + 5, timpani(tf, 0.1), 0.0)
        for i, k in enumerate((1, 2, 3, 2, 3, 2)): s.add(st + i, harpsichord(hz(ch[k]) * 2, 0.13 if i % 3 == 0 else 0.09), 0.35)
        s.add(st, cello(hz(ch[0]), 6 * s.beat, 0.14), -0.1)
    mel = [(0, 'A4', 2), (2, 'D5', 1), (3, 'F#5', 2), (5, 'E5', 1), (6, 'D5', 3), (9, 'B4', 3), (12, 'A4', 2), (14, 'D5', 1), (15, 'F#5', 2), (17, 'G5', 1), (18, 'E5', 6),
           (24, 'F#5', 2), (26, 'E5', 1), (27, 'D5', 2), (29, 'F#5', 1), (30, 'G5', 3), (33, 'D5', 3), (36, 'E5', 2), (38, 'F#5', 1), (39, 'G5', 2), (41, 'F#5', 1), (42, 'E5', 6),
           (48, 'D5', 2), (50, 'E5', 1), (51, 'F#5', 2), (53, 'A5', 1), (54, 'A5', 3), (57, 'G5', 3), (60, 'F#5', 2), (62, 'E5', 1), (63, 'C#5', 3), (66, 'E5', 6)]
    for p, nn, l in mel: s.add(p, oboe(hz(nn), l * s.beat * 0.95, 0.38), 0.05)
    for p, nn, l in ((48, 'D4', 6), (54, 'C#4', 6), (60, 'A#3', 6), (66, 'A3', 6)): s.add(p, horns(hz(nn), l * s.beat * 0.95, 0.3), -0.2)   # 9〜12：ホルンが下で歌う
    for p, nn, l in ((66, 'A4', 1), (67, 'A4', 1), (68, 'A4', 1), (69, 'E5', 3)): s.add(p, trumpet(hz(nn), l * s.beat * 0.9, 0.26), -0.2)
    return s.render(0.34, 2.8)


@song('sketch_ch5_road_b')
def sketch_ch5_road_b():
    """B 騎士の行進：王国の兵と騎士が街道を進む、弾む4拍子の行進。トランペットが王国の旋律、ホルンが対旋律、オーボエが答える。ティンパニとシンバルの行進（トの長調・116）"""
    s = Song(116, 12)
    prog = [('G2', 'G3', 'B3', 'D4'), ('C3', 'G3', 'C4', 'E4'), ('G2', 'G3', 'B3', 'D4'), ('D3', 'F#3', 'A3', 'D4'),
            ('E3', 'G3', 'B3', 'E4'), ('C3', 'G3', 'C4', 'E4'), ('A2', 'E3', 'A3', 'C4'), ('D3', 'F#3', 'A3', 'C4'),
            ('G2', 'G3', 'B3', 'D4'), ('C3', 'G3', 'C4', 'E4'), ('D3', 'F#3', 'A3', 'D4'), ('D3', 'F#3', 'A3', 'C4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for p, m in ((0, 1), (1, 1.5), (2, 1), (3, 1.5)): s.add(st + p, pizz(hz(ch[0]) * m, 0.42), -0.1)
        for p, v in ((0, 0.4), (1, 0.15), (2, 0.3), (2.5, 0.12), (3, 0.18), (3.5, 0.12)): s.add(st + p, timpani(hz('G1') if p in (0, 2) else hz('D2'), v), 0.0)
        if b % 4 == 0: s.add(st, cymbal(0.12), 0.0)
        for p in (0.5, 1.5, 2.5, 3.5):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn), 0.4 * s.beat, 0.16, 0.03), rng.uniform(-0.3, 0.3))   # 後打ち
        s.add(st, cello(hz(ch[0]), 4 * s.beat, 0.16), -0.1)
    mel = [(0, 'D4', .75), (.75, 'D4', .25), (1, 'G4', 1), (2, 'B4', 1), (3, 'D5', 1), (4, 'C5', 1.5), (5.5, 'B4', .5), (6, 'A4', 1), (7, 'G4', 1),
           (8, 'B4', .75), (8.75, 'B4', .25), (9, 'D5', 1), (10, 'G5', 1.5), (11.5, 'F#5', .5), (12, 'E5', 1), (13, 'D5', 1), (14, 'A4', 2)]
    for p, nn, l in mel: s.add(p, trumpet(hz(nn), l * s.beat * 0.9, 0.36), 0.15)
    for p, nn, l in [(16, 'B4', 1.5), (17.5, 'C5', .5), (18, 'D5', 1), (19, 'B4', 1), (20, 'C5', 1.5), (21.5, 'B4', .5), (22, 'A4', 2), (24, 'A4', 1), (25, 'C5', 1), (26, 'E5', 1.5), (27.5, 'D5', .5), (28, 'C5', 2), (30, 'A4', 2)]:
        s.add(p, oboe(hz(nn), l * s.beat * 0.95, 0.38), 0.05)   # オーボエが答える
    for p, nn, l in mel:
        s.add(32 + p, trumpet(hz(nn), l * s.beat * 0.9, 0.34), 0.15)
    for p, nn, l in ((32, 'G3', 4), (36, 'E3', 4), (40, 'F#3', 4), (44, 'A3', 4)): s.add(p, horns(hz(nn) * 2, l * s.beat * 0.95, 0.32), -0.2)   # ホルンの対旋律
    return s.render(0.34, 2.8)


@song('sketch_ch5_road_c')
def sketch_ch5_road_c():
    """C 冒険の始まり：国境の関所へ向かう、王道の冒険の幕開け。ホルンが大きく伸びやかな旋律、チェンバロが8分で駆け、見張り塔からトランペットの合図、オーボエが中間で歌う（イの長調・108）"""
    s = Song(108, 12)
    prog = [('A2', 'E3', 'A3', 'C#4'), ('F#2', 'F#3', 'A3', 'C#4'), ('D3', 'F#3', 'A3', 'D4'), ('E3', 'G#3', 'B3', 'E4'),
            ('A2', 'E3', 'A3', 'C#4'), ('C#3', 'G#3', 'C#4', 'E4'), ('D3', 'F#3', 'A3', 'D4'), ('E3', 'G#3', 'B3', 'D4'),
            ('F#2', 'F#3', 'A3', 'C#4'), ('D3', 'F#3', 'A3', 'D4'), ('B2', 'F#3', 'B3', 'D4'), ('E3', 'G#3', 'B3', 'E4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for i in range(8): s.add(st + i * 0.5, harpsichord(hz(ch[(1, 2, 3, 2)[i % 4]]) * 2, 0.12 if i % 2 == 0 else 0.08), 0.35)
        for p, m in ((0, 1), (1.5, 1), (2, 1.5), (3, 2)): s.add(st + p, pizz(hz(ch[0]) * m, 0.4), -0.1)
        tf = hz(ch[0]) * (0.5 if hz(ch[0]) > 120 else 1)
        for p, v in ((0, 0.38), (1.5, 0.2), (2, 0.28), (3.5, 0.15)): s.add(st + p, timpani(tf, v), 0.0)
        s.add(st, cello(hz(ch[0]), 4 * s.beat, 0.18), -0.1)
        for nn in ch[2:]: s.add(st, horns(hz(nn), 4 * s.beat * 0.95, 0.12), rng.uniform(-0.3, 0.3))
    mel = [(0, 'E4', 1), (1, 'A4', 1), (2, 'C#5', 1.5), (3.5, 'B4', .5), (4, 'A4', 1), (5, 'F#4', 1), (6, 'E4', 2), (8, 'D4', 1), (9, 'F#4', 1), (10, 'A4', 1.5), (11.5, 'B4', .5), (12, 'B4', 4),
           (16, 'E4', 1), (17, 'A4', 1), (18, 'C#5', 1.5), (19.5, 'D5', .5), (20, 'E5', 2), (22, 'C#5', 2), (24, 'D5', 1), (25, 'C#5', 1), (26, 'B4', 1), (27, 'A4', 1), (28, 'B4', 4)]
    for p, nn, l in mel: s.add(p, horns(hz(nn), l * s.beat * 0.95, 0.45), 0.0)
    s.add(0, cymbal(0.1), 0.0); s.add(16, cymbal(0.1), 0.0)
    for p, nn, l in ((14, 'E5', .5), (14.5, 'E5', .5), (15, 'B5', 1), (30, 'E5', .33), (30.33, 'E5', .33), (30.67, 'E5', .33), (31, 'G#5', 1)):
        s.add(p, trumpet(hz(nn), l * s.beat * 0.9, 0.24), 0.4)   # 見張り塔の合図
    for p, nn, l in [(32, 'C#5', 2), (34, 'A4', 1), (35, 'F#4', 1), (36, 'A4', 2), (38, 'D5', 2), (40, 'F#5', 1.5), (41.5, 'E5', .5), (42, 'D5', 1), (43, 'B4', 1), (44, 'G#4', 4)]:
        s.add(p, oboe(hz(nn), l * s.beat * 0.95, 0.4), 0.05)
    return s.render(0.34, 2.8)


ROAD_A = [('A2', 'E3', 'A3', 'C#4'), ('F#2', 'F#3', 'A3', 'C#4'), ('D3', 'F#3', 'A3', 'D4'), ('E3', 'G#3', 'B3', 'E4'),
          ('A2', 'E3', 'A3', 'C#4'), ('C#3', 'G#3', 'C#4', 'E4'), ('D3', 'F#3', 'A3', 'D4'), ('E3', 'G#3', 'B3', 'D4')]
ROAD_B = [('F#2', 'F#3', 'A3', 'C#4'), ('D3', 'F#3', 'A3', 'D4'), ('B2', 'F#3', 'B3', 'D4'), ('E3', 'G#3', 'B3', 'E4'),
          ('F#2', 'F#3', 'A3', 'C#4'), ('D3', 'F#3', 'A3', 'D4'), ('B2', 'F#3', 'B3', 'D4'), ('E3', 'G#3', 'B3', 'E4')]
ROAD_C = [('D3', 'F#3', 'A3', 'D4'), ('E3', 'G#3', 'B3', 'E4'), ('C#3', 'G#3', 'C#4', 'E4'), ('F#2', 'F#3', 'A3', 'C#4'),
          ('D3', 'F#3', 'A3', 'D4'), ('E3', 'G#3', 'B3', 'E4'), ('F3', 'A3', 'C4', 'F4'), ('E3', 'G#3', 'B3', 'E4')]
ROAD_MEL = [(0, 'E4', 1), (1, 'A4', 1), (2, 'C#5', 1.5), (3.5, 'B4', .5), (4, 'A4', 1), (5, 'F#4', 1), (6, 'E4', 2), (8, 'D4', 1), (9, 'F#4', 1), (10, 'A4', 1.5), (11.5, 'B4', .5), (12, 'B4', 4),
            (16, 'E4', 1), (17, 'A4', 1), (18, 'C#5', 1.5), (19.5, 'D5', .5), (20, 'E5', 2), (22, 'C#5', 2), (24, 'D5', 1), (25, 'C#5', 1), (26, 'B4', 1), (27, 'A4', 1), (28, 'B4', 4)]
ROAD_OBOE = [(0, 'C#5', 2), (2, 'A4', 1), (3, 'F#4', 1), (4, 'A4', 2), (6, 'D5', 2), (8, 'F#5', 1.5), (9.5, 'E5', .5), (10, 'D5', 1), (11, 'B4', 1), (12, 'G#4', 4),
             (16, 'C#5', 2), (18, 'D5', 1), (19, 'E5', 1), (20, 'F#5', 2), (22, 'A5', 2), (24, 'G#5', 1.5), (25.5, 'F#5', .5), (26, 'E5', 1), (27, 'D5', 1), (28, 'B4', 2), (30, 'E5', 2)]


def road_bar(s, st, ch, sec):
    """5章の街道の1小節：チェンバロが8分で駆け、はじく弦、ティンパニ、低い弦とホルンの和音。sec 2（関所）はチェンバロが16分・ティンパニが強く"""
    if sec == 2:
        for i in range(16): s.add(st + i * 0.25, harpsichord(hz(ch[(1, 2, 3, 2)[i % 4]]) * 2, 0.11 if i % 4 == 0 else 0.07), 0.35)
    else:
        for i in range(8): s.add(st + i * 0.5, harpsichord(hz(ch[(1, 2, 3, 2)[i % 4]]) * 2, 0.12 if i % 2 == 0 else 0.08), 0.35)
    for p, m in ((0, 1), (1.5, 1), (2, 1.5), (3, 2)): s.add(st + p, pizz(hz(ch[0]) * m, 0.4), -0.1)
    tf = hz(ch[0]) * (0.5 if hz(ch[0]) > 120 else 1)
    hits = ((0, 0.38), (1.5, 0.2), (2, 0.28), (3.5, 0.15)) if sec != 2 else ((0, 0.42), (1, 0.18), (1.5, 0.25), (2, 0.3), (3, 0.2), (3.5, 0.22))
    for p, v in hits: s.add(st + p, timpani(tf, v), 0.0)
    s.add(st, cello(hz(ch[0]), 4 * s.beat, 0.18), -0.1)
    g = {0: 0.17, 1: 0.16, 2: 0.14, 3: 0.14}[sec]
    for nn in ch[2:]: s.add(st, horns(hz(nn), 4 * s.beat * 0.95, g), rng.uniform(-0.3, 0.3))


@song('bgm_battle_ch5_road')
def bgm_battle_ch5_road():
    """5章ステージ1〜2（王国の街道・国境の関所）「冒険の始まり」（試作C から）：イの長調・108・32小節（約1分11秒）で切れ目なくくり返す。
    1〜8 王道の冒険の幕開け：ホルンが大きく伸びやかな旋律、チェンバロが8分で駆け、見張り塔からトランペットの合図 →
    9〜16 オーボエが麦畑ののどかな旋律、ホルンが下で支える →
    17〜24 国境の関所（ニ→ホ…）：チェンバロが16分で張り、ティンパニが強く、トランペットとホルンが掛け合う（ヘの和音で一瞬かげる）→
    25〜32 一番大きく：ホルンの旋律にトランペットが重なり、オーボエが上で歌う。頭へ"""
    s = Song(108, 32)
    prog = ROAD_A + ROAD_B + ROAD_C + ROAD_A
    for b, ch in enumerate(prog): road_bar(s, b * 4, ch, b // 8)
    for p, nn, l in ROAD_MEL: s.add(p, horns(hz(nn), l * s.beat * 0.95, 0.45), 0.0)
    s.add(0, cymbal(0.1), 0.0); s.add(16, cymbal(0.1), 0.0)
    for p, nn, l in ((14, 'E5', .5), (14.5, 'E5', .5), (15, 'B5', 1), (30, 'E5', .33), (30.33, 'E5', .33), (30.67, 'E5', .33), (31, 'G#5', 1)):
        s.add(p, trumpet(hz(nn), l * s.beat * 0.9, 0.24), 0.4)   # 見張り塔の合図
    for p, nn, l in ROAD_OBOE: s.add(32 + p, oboe(hz(nn), l * s.beat * 0.95, 0.42), 0.05)
    for p, nn, l in ((32, 'A3', 4), (36, 'A3', 4), (40, 'F#3', 4), (44, 'G#3', 4), (48, 'A3', 4), (52, 'F#3', 4), (56, 'B3', 4), (60, 'G#3', 4)):
        s.add(p, horns(hz(nn), l * s.beat * 0.95, 0.25), -0.2)
    call = [(0, 'A4', .5), (0.5, 'A4', .5), (1, 'D5', 1), (2, 'F#5', 2), (8, 'B4', .5), (8.5, 'B4', .5), (9, 'E5', 1), (10, 'G#5', 2),
            (16, 'A4', .5), (16.5, 'A4', .5), (17, 'D5', 1), (18, 'F#5', 2), (24, 'C5', .5), (24.5, 'C5', .5), (25, 'F5', 1), (26, 'A5', 2)]
    for p, nn, l in call: s.add(64 + p, trumpet(hz(nn), l * s.beat * 0.9, 0.3), 0.3)   # 17〜24：関所のトランペット
    answer = [(4, 'F#4', 1), (5, 'E4', 1), (6, 'D4', 2), (12, 'G#4', 1), (13, 'F#4', 1), (14, 'E4', 2), (20, 'F#4', 1), (21, 'A4', 1), (22, 'C#5', 2), (28, 'B4', 2), (30, 'G#4', 2)]
    for p, nn, l in answer: s.add(64 + p, horns(hz(nn), l * s.beat * 0.95, 0.45), -0.1)   # ホルンが答える
    timp_roll(s, 94, 2, hz('E2'), 0.08, 0.32)
    s.add(96, cymbal(0.12), 0.0); s.add(112, cymbal(0.1), 0.0)
    for p, nn, l in ROAD_MEL:   # 25〜32
        s.add(96 + p, horns(hz(nn), l * s.beat * 0.95, 0.42), 0.0)
        s.add(96 + p, trumpet(hz(nn), l * s.beat * 0.9, 0.17), 0.25)
    for p, nn, l in ((4, 'E5', 4), (8, 'F#5', 4), (12, 'E5', 4), (20, 'A5', 4), (24, 'F#5', 4), (28, 'G#5', 4)):
        s.add(96 + p, oboe(hz(nn), l * s.beat * 0.95, 0.3), 0.1)
    return s.render(0.34, 2.8)


# ── 5章ステージ3〜4（宿場町の夜・冒険者ギルドの闘技場）の試作：冒険者の集まる宿場町。街道（イの長調・108・4拍子）の次 ──
@song('sketch_ch5_town_a')
def sketch_ch5_town_a():
    """A 灯りの宿場町：灯りの点いた宿場町の、酒場から聞こえるような速い6拍子の踊り。オーボエが踊りの旋律、タンバリンとはじく弦が弾み、チェンバロが刻み、ホルンが和音（ニのドリア・8分＝264）"""
    s = Song(264, 12, beats=6)
    prog = [('D3', 'A3', 'D4', 'F4'), ('C3', 'G3', 'C4', 'E4'), ('D3', 'A3', 'D4', 'F4'), ('A2', 'E3', 'A3', 'C4'),
            ('D3', 'A3', 'D4', 'F4'), ('C3', 'G3', 'C4', 'E4'), ('Bb2', 'F3', 'Bb3', 'D4'), ('A2', 'E3', 'A3', 'C#4'),
            ('F2', 'C3', 'F3', 'A3'), ('C3', 'G3', 'C4', 'E4'), ('G2', 'D3', 'G3', 'B3'), ('A2', 'E3', 'A3', 'C#4')]
    for b, ch in enumerate(prog):
        st = b * 6
        for p, m in ((0, 1), (2, 1.5), (3, 1), (5, 2)): s.add(st + p, pizz(hz(ch[0]) * m, 0.42), -0.1)
        for p, v in ((0, 0.14), (2, 0.08), (3, 0.12), (4, 0.06), (5, 0.08)): s.add(st + p, tambourine(v), 0.35)
        s.add(st, timpani(hz('D2') if ch[0][0] in 'DBF' else hz('A1'), 0.28), 0.0); s.add(st + 3, timpani(hz('A1'), 0.16), 0.0)
        for i in (1, 2, 4, 5):
            s.add(st + i, harpsichord(hz(ch[(1, 2, 3, 2, 3, 2)[i]]) * 2, 0.1), -0.35)
        for nn in ch[2:]: s.add(st, horns(hz(nn), 6 * s.beat * 0.95, 0.14), rng.uniform(-0.3, 0.3))
        s.add(st, cello(hz(ch[0]), 6 * s.beat, 0.15), -0.1)
    mel = [(0, 'A4', 1), (1, 'D5', 1), (2, 'E5', 1), (3, 'F5', 2), (5, 'E5', 1), (6, 'D5', 1), (7, 'C5', 1), (8, 'E5', 1), (9, 'G5', 3),
           (12, 'F5', 1), (13, 'E5', 1), (14, 'D5', 1), (15, 'A4', 2), (17, 'D5', 1), (18, 'C#5', 3), (21, 'A4', 3),
           (24, 'A4', 1), (25, 'D5', 1), (26, 'E5', 1), (27, 'F5', 2), (29, 'G5', 1), (30, 'A5', 1), (31, 'G5', 1), (32, 'E5', 1), (33, 'C5', 3),
           (36, 'D5', 1), (37, 'F5', 1), (38, 'E5', 1), (39, 'D5', 2), (41, 'C#5', 1), (42, 'D5', 3), (45, 'E5', 3),
           (48, 'F5', 2), (50, 'E5', 1), (51, 'C5', 3), (54, 'E5', 2), (56, 'D5', 1), (57, 'B4', 3), (60, 'C#5', 1), (61, 'D5', 1), (62, 'E5', 1), (63, 'A5', 3), (66, 'G5', 2), (68, 'E5', 1), (69, 'C#5', 3)]
    for p, nn, l in mel: s.add(p, oboe(hz(nn), l * s.beat * 0.92, 0.38), 0.05)
    for p, nn, l in ((48, 'A3', 6), (54, 'C4', 6), (60, 'B3', 6), (66, 'A3', 6)): s.add(p, horns(hz(nn), l * s.beat * 0.95, 0.3), -0.2)
    return s.render(0.34, 2.8)


@song('sketch_ch5_town_b')
def sketch_ch5_town_b():
    """B 夜襲の冒険者たち：宿場町を夜襲から守る冒険者たち。速く駆ける2拍子（152）。ティンパニが休まず、低いトランペットとホルンが勇ましく、チェンバロが16分で、タンバリンが裏拍。夜らしく少しかげる（ロのドリア）"""
    s = Song(152, 16)
    prog = [('B2', 'F#3', 'B3', 'D4'), ('B2', 'F#3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C#4'), ('A2', 'E3', 'A3', 'C#4'),
            ('G2', 'D3', 'G3', 'B3'), ('E2', 'B2', 'E3', 'G#3'), ('F#2', 'C#3', 'F#3', 'A#3'), ('F#2', 'C#3', 'F#3', 'A#3'),
            ('B2', 'F#3', 'B3', 'D4'), ('D3', 'A3', 'D4', 'F#4'), ('E2', 'B2', 'E3', 'G#3'), ('G2', 'D3', 'G3', 'B3'),
            ('A2', 'E3', 'A3', 'C#4'), ('E2', 'B2', 'E3', 'G#3'), ('F#2', 'C#3', 'F#3', 'A#3'), ('F#2', 'C#3', 'F#3', 'A#3')]
    for b, ch in enumerate(prog):
        st = b * 4
        for p, v in ((0, 0.38), (1, 0.2), (2, 0.3), (2.5, 0.15), (3, 0.22), (3.5, 0.15)): s.add(st + p, timpani(hz('B1') if p in (0, 2) else hz('F#1') * 2, v), 0.0)
        for i in range(16): s.add(st + i * 0.25, harpsichord(hz(ch[(1, 2, 3, 2)[i % 4]]) * 2, 0.1 if i % 4 == 0 else 0.065), 0.35)
        for p in (0.5, 1.5, 2.5, 3.5): s.add(st + p, tambourine(0.1), -0.35)
        for p, m in ((0, 1), (1, 2), (2, 1), (3, 2)): s.add(st + p, pizz(hz(ch[0]) * m, 0.4), -0.1)
        s.add(st, cello(hz(ch[0]), 4 * s.beat, 0.18), -0.1)
        for p in (0, 1.5):
            for nn in ch[2:]: s.add(st + p, horns(hz(nn), 0.8 * s.beat, 0.2, 0.04), rng.uniform(-0.3, 0.3))
        if b % 8 == 0: s.add(st, cymbal(0.1), 0.0)
    mel = [(0, 'F#4', 1.5), (1.5, 'B4', .5), (2, 'B4', 1), (3, 'C#5', 1), (4, 'D5', 2), (6, 'C#5', 1), (7, 'B4', 1), (8, 'A4', 1.5), (9.5, 'C#5', .5), (10, 'E5', 2), (12, 'E5', 4),
           (16, 'D5', 1.5), (17.5, 'B4', .5), (18, 'G4', 1), (19, 'B4', 1), (20, 'G#4', 2), (22, 'B4', 2), (24, 'A#4', 1), (25, 'C#5', 1), (26, 'F#5', 2), (28, 'F#5', 4)]
    for base in (0, 32):
        for p, nn, l in mel:
            f = hz(nn) * (2 ** (3 / 12) if base == 32 and 4 <= p < 16 else 1)
            s.add(base + p, trumpet(f / 2, l * s.beat * 0.9, 0.34), 0.15)
            if base == 32: s.add(base + p, oboe(f, l * s.beat * 0.92, 0.25), -0.1)
    return s.render(0.32, 2.6)


@song('sketch_ch5_town_c')
def sketch_ch5_town_c():
    """C 冒険者ギルドの闘技場：木の柵の闘技場で腕比べ。トランペットのファンファーレで始まり、ティンパニとシンバルが見世物のように盛り上げ、ホルンとオーボエが掛け合う、華やかな4拍子（ハの長調・126）"""
    s = Song(126, 12)
    prog = [('C3', 'G3', 'C4', 'E4'), ('F2', 'F3', 'A3', 'C4'), ('G2', 'G3', 'B3', 'D4'), ('C3', 'G3', 'C4', 'E4'),
            ('A2', 'E3', 'A3', 'C4'), ('F2', 'F3', 'A3', 'C4'), ('D3', 'F#3', 'A3', 'C4'), ('G2', 'G3', 'B3', 'D4'),
            ('C3', 'G3', 'C4', 'E4'), ('E3', 'G#3', 'B3', 'E4'), ('F2', 'F3', 'A3', 'C4'), ('G2', 'G3', 'B3', 'F4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for p, v in ((0, 0.4), (1, 0.15), (1.5, 0.22), (2, 0.3), (3, 0.18), (3.5, 0.2)): s.add(st + p, timpani(hz('C2') if p in (0, 2) else hz('G1'), v), 0.0)
        if b % 2 == 0: s.add(st, cymbal(0.11), 0.0)
        for p in (1, 3): s.add(st + p, tambourine(0.1), 0.35)
        for p, m in ((0, 1), (1, 1.5), (2, 1), (3, 1.5)): s.add(st + p, pizz(hz(ch[0]) * m, 0.42), -0.1)
        for i in range(8): s.add(st + i * 0.5, harpsichord(hz(ch[(1, 2, 3, 2)[i % 4]]) * 2, 0.1 if i % 2 == 0 else 0.07), -0.35)
        for p in (0, 2):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn), 1.8 * s.beat, 0.16), rng.uniform(-0.3, 0.3))
        s.add(st, cello(hz(ch[0]), 4 * s.beat, 0.18), -0.1)
    fan = [(0, 'G4', .33), (.33, 'G4', .33), (.67, 'G4', .33), (1, 'C5', 1), (2, 'E5', 1), (3, 'G5', 1), (4, 'F5', 1.5), (5.5, 'E5', .5), (6, 'D5', 1), (7, 'G4', 1),
           (8, 'A4', .33), (8.33, 'A4', .33), (8.67, 'A4', .33), (9, 'D5', 1), (10, 'F5', 1), (11, 'A5', 1), (12, 'G5', 4)]
    for base in (0, 32):
        for p, nn, l in fan: s.add(base + p, trumpet(hz(nn), l * s.beat * 0.9, 0.3), 0.15)
    for p, nn, l in [(16, 'E4', 2), (18, 'G4', 1), (19, 'C5', 1), (20, 'A4', 2), (22, 'F4', 2), (24, 'F#4', 2), (26, 'A4', 1), (27, 'D5', 1), (28, 'B4', 4)]:
        s.add(p, horns(hz(nn), l * s.beat * 0.95, 0.42), 0.0)
    for p, nn, l in [(18, 'E5', .5), (18.5, 'G5', .5), (22, 'F5', .5), (22.5, 'A5', .5), (26, 'A5', .5), (26.5, 'C6', .5), (30, 'D5', 1), (31, 'F5', 1)]:
        s.add(p, oboe(hz(nn) / 2 * 2, l * s.beat * 0.92, 0.32), -0.1)   # オーボエが合いの手
    for p, nn, l in ((44, 'C5', 4),): s.add(p, horns(hz(nn) / 2, l * s.beat * 0.95, 0.3), 0.0)
    return s.render(0.34, 2.8)


INN_A = [('B2', 'F#3', 'B3', 'D4'), ('B2', 'F#3', 'B3', 'D4'), ('A2', 'E3', 'A3', 'C#4'), ('A2', 'E3', 'A3', 'C#4'),
         ('G2', 'D3', 'G3', 'B3'), ('E2', 'B2', 'E3', 'G#3'), ('F#2', 'C#3', 'F#3', 'A#3'), ('F#2', 'C#3', 'F#3', 'A#3')]
INN_B = [('B2', 'F#3', 'B3', 'D4'), ('D3', 'A3', 'D4', 'F#4'), ('E2', 'B2', 'E3', 'G#3'), ('G2', 'D3', 'G3', 'B3'),
         ('A2', 'E3', 'A3', 'C#4'), ('E2', 'B2', 'E3', 'G#3'), ('F#2', 'C#3', 'F#3', 'A#3'), ('F#2', 'C#3', 'F#3', 'A#3')]
INN_C = [('G2', 'D3', 'G3', 'B3'), ('G2', 'D3', 'G3', 'B3'), ('F#2', 'C#3', 'F#3', 'A3'), ('F#2', 'C#3', 'F#3', 'A3'),
         ('E2', 'B2', 'E3', 'G3'), ('E2', 'B2', 'E3', 'G3'), ('F#2', 'C#3', 'F#3', 'A#3'), ('F#2', 'C#3', 'F#3', 'A#3')]
INN_D = [('D3', 'A3', 'D4', 'F#4'), ('A2', 'E3', 'A3', 'C#4'), ('B2', 'F#3', 'B3', 'D4'), ('G2', 'D3', 'G3', 'B3'),
         ('D3', 'A3', 'D4', 'F#4'), ('E2', 'B2', 'E3', 'G#3'), ('F#2', 'C#3', 'F#3', 'A#3'), ('F#2', 'C#3', 'F#3', 'A#3')]
INN_MEL = [(0, 'F#4', 1.5), (1.5, 'B4', .5), (2, 'B4', 1), (3, 'C#5', 1), (4, 'D5', 2), (6, 'C#5', 1), (7, 'B4', 1), (8, 'A4', 1.5), (9.5, 'C#5', .5), (10, 'E5', 2), (12, 'E5', 4),
           (16, 'D5', 1.5), (17.5, 'B4', .5), (18, 'G4', 1), (19, 'B4', 1), (20, 'G#4', 2), (22, 'B4', 2), (24, 'A#4', 1), (25, 'C#5', 1), (26, 'F#5', 2), (28, 'F#5', 4)]


def inn_bar(s, st, ch, sec):
    """宿場町の夜の1小節（駆ける2拍子）。sec 2（闇にまぎれる）はティンパニを減らし、チェンバロは8分、タンバリンは休み、刻む弦"""
    dark = sec == 2
    hits = ((0, 0.38), (1, 0.2), (2, 0.3), (2.5, 0.15), (3, 0.22), (3.5, 0.15)) if not dark else ((0, 0.34), (2, 0.24), (3.5, 0.14))
    for p, v in hits: s.add(st + p, timpani(hz('B1') if p in (0, 2) else hz('F#1') * 2, v), 0.0)
    if dark:
        for i in range(8): s.add(st + i * 0.5, harpsichord(hz(ch[(1, 2, 3, 2)[i % 4]]) * 2, 0.14), 0.35)
        s.add(st, tremolo(hz(ch[2]), 4 * s.beat, 0.14), 0.3); s.add(st, tremolo(hz(ch[3]), 4 * s.beat, 0.12), -0.3)
        for nn in ch[1:3]: s.add(st, horns(hz(nn), 4 * s.beat * 0.95, 0.16), rng.uniform(-0.3, 0.3))
    else:
        for i in range(16): s.add(st + i * 0.25, harpsichord(hz(ch[(1, 2, 3, 2)[i % 4]]) * 2, 0.1 if i % 4 == 0 else 0.065), 0.35)
        for p in (0.5, 1.5, 2.5, 3.5): s.add(st + p, tambourine(0.1), -0.35)
    for p, m in ((0, 1), (1, 2), (2, 1), (3, 2)): s.add(st + p, pizz(hz(ch[0]) * m, 0.4), -0.1)
    s.add(st, cello(hz(ch[0]), 4 * s.beat, 0.18 if not dark else 0.24), -0.1)
    if not dark:
        for p in (0, 1.5):
            for nn in ch[2:]: s.add(st + p, horns(hz(nn), 0.8 * s.beat, 0.2 if sec != 3 else 0.24, 0.04), rng.uniform(-0.3, 0.3))


@song('bgm_battle_ch5_town')
def bgm_battle_ch5_town():
    """5章ステージ3〜4（宿場町の夜・冒険者ギルドの闘技場）「夜襲の冒険者たち」（試作B から）：ロのドリア・速く駆ける2拍子（152）・32小節（約51秒）で切れ目なくくり返す。
    1〜8 夜襲を迎え撃つ冒険者たち：ティンパニが休まず、チェンバロが16分、タンバリンが裏拍、低いトランペットが勇ましい旋律 →
    9〜16 旋律が高くなり、オーボエが重なる → 17〜24 闇にまぎれる（ト→嬰ヘ…）：ティンパニが減り、刻む弦とホルンが低く忍び寄る旋律、チェンバロは8分 →
    25〜32 反撃（ニの長調へ明るく）：シンバル、トランペットとオーボエが新しい旋律を高らかに、ホルンが厚く。頭へ"""
    s = Song(152, 32)
    prog = INN_A + INN_B + INN_C + INN_D
    for b, ch in enumerate(prog): inn_bar(s, b * 4, ch, b // 8)
    for p in (0, 32, 96, 112): s.add(p, cymbal(0.11), 0.0)
    s.add(88, cymbal(0.1, 8 * s.beat * 0.6, True), 0.0); timp_roll(s, 92, 4, hz('F#1') * 2, 0.06, 0.32)
    for base in (0, 32):
        for p, nn, l in INN_MEL:
            f = hz(nn) * (2 ** (3 / 12) if base == 32 and 4 <= p < 16 else 1)
            s.add(base + p, trumpet(f / 2, l * s.beat * 0.9, 0.34), 0.15)
            if base == 32: s.add(base + p, oboe(f, l * s.beat * 0.92, 0.25), -0.1)
    shadow = [(0, 'B3', 3), (3, 'A3', 1), (4, 'B3', 4), (8, 'C#4', 3), (11, 'B3', 1), (12, 'A3', 4), (16, 'G3', 3), (19, 'A3', 1), (20, 'B3', 2), (22, 'D4', 2), (24, 'C#4', 4), (28, 'A#3', 4)]
    for p, nn, l in shadow: s.add(64 + p, horns(hz(nn), l * s.beat * 0.95, 0.7), 0.0)   # 17〜24：忍び寄る旋律
    for p, nn, l in ((8, 'F#5', 4), (24, 'E5', 4)): s.add(64 + p, oboe(hz(nn), l * s.beat * 0.92, 0.22), 0.3)
    counter = [(0, 'A4', 1), (1, 'D5', 1), (2, 'F#5', 2), (4, 'E5', 1.5), (5.5, 'C#5', .5), (6, 'A4', 2), (8, 'B4', 1), (9, 'D5', 1), (10, 'F#5', 1), (11, 'A5', 1), (12, 'G5', 4),
               (16, 'F#5', 1), (17, 'E5', 1), (18, 'D5', 2), (20, 'E5', 1), (21, 'G#5', 1), (22, 'B5', 2), (24, 'A#5', 2), (26, 'F#5', 2), (28, 'C#5', 2), (30, 'F#5', 2)]
    for p, nn, l in counter:   # 25〜32：反撃
        s.add(96 + p, trumpet(hz(nn) / 2, l * s.beat * 0.9, 0.32), 0.15)
        s.add(96 + p, oboe(hz(nn), l * s.beat * 0.92, 0.22), -0.1)
    return s.render(0.32, 2.6)


# ── 5章ステージ5〜8（王都の外壁・魔法学院の門・図書塔・騎士団の練兵場）の試作：章の基本の曲 bgm_battle_ch5。国に入ってからの、緊張感の高い曲 ──
@song('sketch_ch5_capital_a')
def sketch_ch5_capital_a():
    """A 白い城壁：白い城壁と跳ね橋の、張りつめた行進。ティンパニが休まず刻み、チェンバロが16分、ホルンが短く鋭く、低いトランペットが警告の旋律、刻む弦が緊張を保つ（ニの短調・132）"""
    s = Song(132, 16)
    prog = [('D3', 'A3', 'D4', 'F4'), ('D3', 'A3', 'D4', 'F4'), ('Bb2', 'F3', 'Bb3', 'D4'), ('A2', 'E3', 'A3', 'C#4'),
            ('D3', 'A3', 'D4', 'F4'), ('G2', 'D3', 'G3', 'Bb3'), ('E2', 'Bb2', 'E3', 'G3'), ('A2', 'E3', 'A3', 'C#4'),
            ('G2', 'D3', 'G3', 'Bb3'), ('A2', 'E3', 'A3', 'C4'), ('F2', 'C3', 'F3', 'A3'), ('Bb2', 'F3', 'Bb3', 'D4'),
            ('G2', 'D3', 'G3', 'Bb3'), ('E2', 'B2', 'E3', 'G#3'), ('A2', 'E3', 'A3', 'C#4'), ('A2', 'E3', 'A3', 'C#4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for p, v in ((0, 0.4), (0.75, 0.2), (1.5, 0.3), (2, 0.25), (2.75, 0.2), (3, 0.3), (3.5, 0.22)):
            s.add(st + p, timpani(hz('D2') if p not in (1.5, 3.5) else hz('A1'), v), 0.0)
        for i in range(16): s.add(st + i * 0.25, harpsichord(hz(ch[(1, 2, 3, 2)[i % 4]]) * (2 if i % 8 >= 4 else 1), 0.2 if i % 4 == 0 else 0.13), 0.3)
        for p in (0, 1.5):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn), 0.6 * s.beat, 0.28, 0.04), rng.uniform(-0.3, 0.3))
        s.add(st, cello(hz(ch[0]), 4 * s.beat, 0.2), -0.1)
        s.add(st, tremolo(hz(ch[2]) * 2, 4 * s.beat, 0.08), 0.3)
        if b % 8 == 0: s.add(st, cymbal(0.1), 0.0)
    warn = [(0, 'D4', 3), (3, 'E4', .5), (3.5, 'F4', .5), (4, 'E4', 4), (8, 'F4', 3), (11, 'G4', .5), (11.5, 'F4', .5), (12, 'E4', 4),
            (16, 'D4', 3), (19, 'F4', 1), (20, 'G4', 2), (22, 'A4', 2), (24, 'Bb4', 2), (26, 'A4', 2), (28, 'C#4', 4)]
    for p, nn, l in warn: s.add(p, trumpet(hz(nn), l * s.beat * 0.92, 0.32), -0.15)
    high = [(0, 'D5', 2), (2, 'C5', 1), (3, 'Bb4', 1), (4, 'C5', 2), (6, 'A4', 2), (8, 'A4', 2), (10, 'G4', 1), (11, 'F4', 1), (12, 'D5', 4),
            (16, 'Bb4', 2), (18, 'A4', 1), (19, 'G4', 1), (20, 'G#4', 2), (22, 'B4', 2), (24, 'C#5', 2), (26, 'E5', 2), (28, 'A4', 4)]
    for p, nn, l in high:
        s.add(32 + p, oboe(hz(nn), l * s.beat * 0.92, 0.36), 0.1); s.add(32 + p, trumpet(hz(nn) / 2, l * s.beat * 0.92, 0.22), -0.15)
    timp_roll(s, 60, 4, hz('A1'), 0.06, 0.34)
    return s.render(0.3, 2.4)


@song('sketch_ch5_capital_b')
def sketch_ch5_capital_b():
    """B 魔法学院の秘密：塔の並ぶ学院と本棚の図書塔。チェンバロが古い学問のように細かく絡み合い（下と上が追いかける）、オーボエが不安な旋律、ホルンが静かに重く、ティンパニが心臓のように（トの短調・126）"""
    s = Song(126, 16)
    prog = [('G2', 'D3', 'G3', 'Bb3'), ('G2', 'D3', 'G3', 'Bb3'), ('Eb3', 'Bb3', 'Eb4', 'G4'), ('D3', 'A3', 'D4', 'F#4'),
            ('G2', 'D3', 'G3', 'Bb3'), ('C3', 'G3', 'C4', 'Eb4'), ('A2', 'Eb3', 'A3', 'C4'), ('D3', 'A3', 'D4', 'F#4'),
            ('C3', 'G3', 'C4', 'Eb4'), ('D3', 'A3', 'D4', 'F4'), ('Bb2', 'F3', 'Bb3', 'D4'), ('Eb3', 'Bb3', 'Eb4', 'G4'),
            ('C3', 'G3', 'C4', 'Eb4'), ('A2', 'E3', 'A3', 'C#4'), ('D3', 'A3', 'D4', 'F#4'), ('D3', 'A3', 'D4', 'F#4')]
    for b, ch in enumerate(prog):
        st = b * 4
        low = (0, 1, 2, 3, 2, 1, 2, 3)
        for i in range(16):   # 下の声（ゆっくり）と上の声（細かく）が絡む
            if i % 2 == 0: s.add(st + i * 0.25, harpsichord(hz(ch[low[(i // 2) % 8]]), 0.2), -0.3)
            s.add(st + i * 0.25 + 0.125 * (i % 2), harpsichord(hz(ch[(3, 2, 1, 2)[i % 4]]) * 2 * (2 if i in (6, 14) else 1), 0.12), 0.35)
        for p, v in ((0, 0.34), (0.5, 0.2), (2, 0.28), (2.5, 0.18)): s.add(st + p, timpani(hz('G1') * (1 if p < 2 else 1.5), v), 0.0)   # 心臓のように
        s.add(st, cello(hz(ch[0]), 4 * s.beat, 0.22), -0.1)
        for nn in ch[1:3]: s.add(st, horns(hz(nn), 4 * s.beat * 0.95, 0.18), rng.uniform(-0.3, 0.3))
        for p in (1, 3): s.add(st + p, pizz(hz(ch[0]) * 2, 0.32), -0.1)
    mel = [(0, 'D5', 1.5), (1.5, 'Eb5', .5), (2, 'D5', 1), (3, 'Bb4', 1), (4, 'A4', 2), (6, 'G4', 2), (8, 'G4', 1), (9, 'Bb4', 1), (10, 'D5', 1), (11, 'G5', 1), (12, 'F#5', 4),
           (16, 'G5', 1.5), (17.5, 'F5', .5), (18, 'Eb5', 1), (19, 'D5', 1), (20, 'C5', 1.5), (21.5, 'Bb4', .5), (22, 'A4', 2), (24, 'Bb4', 1), (25, 'C5', 1), (26, 'Eb5', 1), (27, 'D5', 1), (28, 'D5', 4)]
    for base in (0, 32):
        for p, nn, l in mel: s.add(base + p, oboe(hz(nn), l * s.beat * 0.92, 0.36 if base == 0 else 0.3), 0.1)
    for p, nn, l in mel: s.add(32 + p, horns(hz(nn) / 2, l * s.beat * 0.95, 0.35), -0.15)   # 2回目はホルンが下で重く
    s.add(56, cymbal(0.09, 8 * s.beat * 0.6, True), 0.0)
    return s.render(0.32, 2.6)


@song('sketch_ch5_capital_c')
def sketch_ch5_capital_c():
    """C 張りつめた王都：5拍子（3・2）の落ち着かない刻み。ティンパニとはじく弦が休まず、トランペットが短く鋭い合図、オーボエが神経質な旋律、シンバルがふくらむ（ホの短調・150）"""
    s = Song(150, 16, beats=5)
    prog = [('E2', 'B2', 'E3', 'G3'), ('E2', 'B2', 'E3', 'G3'), ('C3', 'G3', 'C4', 'E4'), ('B2', 'F#3', 'B3', 'D#4'),
            ('E2', 'B2', 'E3', 'G3'), ('D3', 'A3', 'D4', 'F#4'), ('C3', 'G3', 'C4', 'E4'), ('B2', 'F#3', 'B3', 'D#4'),
            ('A2', 'E3', 'A3', 'C4'), ('C3', 'G3', 'C4', 'E4'), ('F#2', 'C#3', 'F#3', 'A3'), ('B2', 'F#3', 'B3', 'D#4'),
            ('A2', 'E3', 'A3', 'C4'), ('F2', 'C3', 'F3', 'A3'), ('B2', 'F#3', 'B3', 'D#4'), ('B2', 'F#3', 'B3', 'D#4')]
    for b, ch in enumerate(prog):
        st = b * 5
        for p, v in ((0, 0.4), (1, 0.18), (2, 0.24), (3, 0.34), (4, 0.2), (4.5, 0.14)): s.add(st + p, timpani(hz('E2') if p in (0, 3) else hz('B1'), v), 0.0)
        for p, m in ((0, 1), (1, 2), (2, 1.5), (3, 1), (4, 2)): s.add(st + p, pizz(hz(ch[0]) * m, 0.42), -0.1)
        for i in range(10): s.add(st + i * 0.5, harpsichord(hz(ch[(1, 2, 3, 2, 3, 1, 2, 3, 2, 3)[i]]) * 2, 0.13 if i in (0, 6) else 0.08), 0.35)
        for p in (0, 3):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn), (2.6 if p == 0 else 1.8) * s.beat, 0.18), rng.uniform(-0.3, 0.3))
        s.add(st, cello(hz(ch[0]), 5 * s.beat, 0.2), -0.1)
        if b % 4 == 3: s.add(st, cymbal(0.09, 5 * s.beat * 0.4, True), 0.0)
    for b in range(16):
        if b % 2 == 0:
            for p, nn in ((0, 'B4'), (0.5, 'B4'), (1, 'E5')): s.add(b * 5 + p, trumpet(hz(nn) / 2 * (1 if b < 8 else 1.122), 0.45 * s.beat, 0.26), -0.2)   # 鋭い合図
    mel = [(5, 'G5', 1), (6, 'F#5', 1), (7, 'E5', 1), (8, 'D#5', 2), (15, 'G5', 1), (16, 'A5', 1), (17, 'B5', 1), (18, 'F#5', 2), (25, 'E5', 1), (26, 'C5', 1), (27, 'E5', 1), (28, 'A5', 2), (35, 'G5', 1), (36, 'F#5', 1), (37, 'E5', 1), (38, 'D#5', 2),
           (45, 'A5', 1), (46, 'G5', 1), (47, 'E5', 1), (48, 'C5', 2), (55, 'C#5', 1), (56, 'E5', 1), (57, 'A5', 1), (58, 'F#5', 2), (65, 'C5', 1), (66, 'E5', 1), (67, 'A5', 1), (68, 'F5', 2), (75, 'D#5', 1), (76, 'F#5', 1), (77, 'B5', 3)]
    for p, nn, l in mel: s.add(p, oboe(hz(nn) / 2 * 2, l * s.beat * 0.9, 0.34), 0.1)
    return s.render(0.3, 2.4)


WALL_A = [('D3', 'A3', 'D4', 'F4'), ('D3', 'A3', 'D4', 'F4'), ('Bb2', 'F3', 'Bb3', 'D4'), ('A2', 'E3', 'A3', 'C#4'),
          ('D3', 'A3', 'D4', 'F4'), ('G2', 'D3', 'G3', 'Bb3'), ('E2', 'Bb2', 'E3', 'G3'), ('A2', 'E3', 'A3', 'C#4')]
WALL_B = [('G2', 'D3', 'G3', 'Bb3'), ('A2', 'E3', 'A3', 'C4'), ('F2', 'C3', 'F3', 'A3'), ('Bb2', 'F3', 'Bb3', 'D4'),
          ('G2', 'D3', 'G3', 'Bb3'), ('E2', 'B2', 'E3', 'G#3'), ('A2', 'E3', 'A3', 'C#4'), ('A2', 'E3', 'A3', 'C#4')]
WALL_C = [('Bb2', 'F3', 'Bb3', 'D4'), ('Bb2', 'F3', 'Bb3', 'D4'), ('G2', 'D3', 'G3', 'Bb3'), ('G2', 'D3', 'G3', 'Bb3'),
          ('C3', 'G3', 'C4', 'E4'), ('A2', 'E3', 'A3', 'C4'), ('Bb2', 'F3', 'Bb3', 'D4'), ('A2', 'E3', 'A3', 'C#4')]
WALL_WARN = [(0, 'D4', 3), (3, 'E4', .5), (3.5, 'F4', .5), (4, 'E4', 4), (8, 'F4', 3), (11, 'G4', .5), (11.5, 'F4', .5), (12, 'E4', 4),
             (16, 'D4', 3), (19, 'F4', 1), (20, 'G4', 2), (22, 'A4', 2), (24, 'Bb4', 2), (26, 'A4', 2), (28, 'C#4', 4)]
WALL_HIGH = [(0, 'D5', 2), (2, 'C5', 1), (3, 'Bb4', 1), (4, 'C5', 2), (6, 'A4', 2), (8, 'A4', 2), (10, 'G4', 1), (11, 'F4', 1), (12, 'D5', 4),
             (16, 'Bb4', 2), (18, 'A4', 1), (19, 'G4', 1), (20, 'G#4', 2), (22, 'B4', 2), (24, 'C#5', 2), (26, 'E5', 2), (28, 'A4', 4)]


def wall_bar(s, st, ch, sec):
    """白い城壁の1小節。sec 2（学院の塔）はティンパニが心臓のように少なく、チェンバロの上と下が絡み、刻む弦が厚い"""
    if sec == 2:
        for p, v in ((0, 0.34), (0.5, 0.2), (2, 0.28), (2.5, 0.18)): s.add(st + p, timpani(hz('D2') if p < 2 else hz('A1'), v), 0.0)
        for i in range(16):
            if i % 2 == 0: s.add(st + i * 0.25, harpsichord(hz(ch[(0, 1, 2, 3, 2, 1, 2, 3)[(i // 2) % 8]]), 0.22), -0.3)
            s.add(st + i * 0.25, harpsichord(hz(ch[(3, 2, 1, 2)[i % 4]]) * 2 * (2 if i in (6, 14) else 1), 0.14), 0.35)
        s.add(st, tremolo(hz(ch[2]), 4 * s.beat, 0.13), 0.3); s.add(st, tremolo(hz(ch[3]), 4 * s.beat, 0.11), -0.3)
        for nn in ch[1:3]: s.add(st, horns(hz(nn), 4 * s.beat * 0.95, 0.2), rng.uniform(-0.3, 0.3))
    else:
        for p, v in ((0, 0.4), (0.75, 0.2), (1.5, 0.3), (2, 0.25), (2.75, 0.2), (3, 0.3), (3.5, 0.22)):
            s.add(st + p, timpani(hz('D2') if p not in (1.5, 3.5) else hz('A1'), v), 0.0)
        for i in range(16): s.add(st + i * 0.25, harpsichord(hz(ch[(1, 2, 3, 2)[i % 4]]) * (2 if i % 8 >= 4 else 1), 0.2 if i % 4 == 0 else 0.13), 0.3)
        for p in (0, 1.5):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn), 0.6 * s.beat, 0.28 if sec != 3 else 0.32, 0.04), rng.uniform(-0.3, 0.3))
        s.add(st, tremolo(hz(ch[2]) * 2, 4 * s.beat, 0.08), 0.3)
    s.add(st, cello(hz(ch[0]), 4 * s.beat, 0.2), -0.1)


@song('bgm_battle_ch5')
def bgm_battle_ch5():
    """5章の基本の曲（ステージ5〜8：王都の外壁・魔法学院の門・図書塔・騎士団の練兵場。舞台の曲が無い5章のステージもこれ）「白い城壁」（試作A から）：
    ニの短調・132・32小節（約58秒）で切れ目なくくり返す。国に入ってからの、緊張感の高い曲。
    1〜8 張りつめた行進：ティンパニが休まず刻み、チェンバロが16分、ホルンが短く鋭く、低いトランペットが警告の旋律、刻む弦 →
    9〜16 オーボエが高く、トランペットが下で重なる → 17〜24 学院の塔（変ロ→ト…）：ティンパニが心臓のように少なく、チェンバロの上と下が絡み、刻む弦、ホルンが低く旋律、オーボエが不安に →
    25〜32 一番強く：警告の旋律をトランペットとホルンが一緒に、オーボエが上で。シンバル。頭へ"""
    s = Song(132, 32)
    prog = WALL_A + WALL_B + WALL_C + WALL_A
    for b, ch in enumerate(prog): wall_bar(s, b * 4, ch, b // 8)
    for p in (0, 32, 96, 112): s.add(p, cymbal(0.1), 0.0)
    for p, nn, l in WALL_WARN: s.add(p, trumpet(hz(nn), l * s.beat * 0.92, 0.32), -0.15)
    for p, nn, l in WALL_HIGH:
        s.add(32 + p, oboe(hz(nn), l * s.beat * 0.92, 0.36), 0.1); s.add(32 + p, trumpet(hz(nn) / 2, l * s.beat * 0.92, 0.22), -0.15)
    tower = [(0, 'F3', 4), (4, 'D3', 2), (6, 'F3', 2), (8, 'G3', 4), (12, 'Bb3', 4), (16, 'C4', 3), (19, 'Bb3', 1), (20, 'A3', 4), (24, 'Bb3', 2), (26, 'D4', 2), (28, 'C#4', 4)]
    for p, nn, l in tower: s.add(64 + p, horns(hz(nn), l * s.beat * 0.95, 0.6), 0.0)
    for p, nn, l in ((2, 'F5', 2), (10, 'D5', 2), (18, 'E5', 2), (26, 'G5', 1), (27, 'F5', 1), (28, 'E5', 4)): s.add(64 + p, oboe(hz(nn), l * s.beat * 0.92, 0.3), 0.15)
    s.add(88, cymbal(0.1, 8 * s.beat * 0.6, True), 0.0); timp_roll(s, 92, 4, hz('A1'), 0.06, 0.34)
    for p, nn, l in WALL_WARN:   # 25〜32
        s.add(96 + p, trumpet(hz(nn), l * s.beat * 0.92, 0.32), -0.15)
        s.add(96 + p, horns(hz(nn), l * s.beat * 0.95, 0.35), 0.1)
    for p, nn, l in ((4, 'A5', 4), (12, 'A5', 4), (20, 'D5', 2), (22, 'F5', 2), (24, 'G5', 2), (26, 'E5', 2), (28, 'E5', 4)):
        s.add(96 + p, oboe(hz(nn), l * s.beat * 0.92, 0.3), 0.15)
    return s.render(0.3, 2.4)


# ── 5章ステージ9（城下町の大通り）の試作：英雄・兵・騎士を送り出し、勝って帰ることを願う（凱旋を願う）。白い城壁（ニの短調・132）の次 ──
@song('sketch_ch5_city_a')
def sketch_ch5_city_a():
    """A 凱旋の讃歌：ホルンの讃歌が大通りに響く。戦いなので、ティンパニとはじく弦が前へ進み、チェンバロが8分で、城の鐘が祝福のように、トランペットが答える（変ロの長調・104）"""
    s = Song(104, 16)
    prog = [('Bb2', 'F3', 'Bb3', 'D4'), ('F2', 'F3', 'A3', 'C4'), ('G2', 'D3', 'G3', 'Bb3'), ('Eb3', 'G3', 'Bb3', 'Eb4'),
            ('Bb2', 'F3', 'Bb3', 'D4'), ('Eb3', 'G3', 'Bb3', 'Eb4'), ('C3', 'G3', 'C4', 'Eb4'), ('F2', 'F3', 'A3', 'C4'),
            ('G2', 'D3', 'G3', 'Bb3'), ('D3', 'F#3', 'A3', 'D4'), ('Eb3', 'G3', 'Bb3', 'Eb4'), ('Bb2', 'F3', 'Bb3', 'D4'),
            ('Eb3', 'G3', 'Bb3', 'Eb4'), ('F2', 'F3', 'A3', 'C4'), ('G2', 'D3', 'G3', 'Bb3'), ('F2', 'F3', 'A3', 'Eb4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for p, m in ((0, 1), (1, 1.5), (2, 1), (3, 1.5)): s.add(st + p, pizz(hz(ch[0]) * m, 0.42), -0.1)
        tf = hz(ch[0]) * (0.5 if hz(ch[0]) > 120 else 1)
        for p, v in ((0, 0.38), (1.5, 0.18), (2, 0.28), (3, 0.15), (3.5, 0.18)): s.add(st + p, timpani(tf, v), 0.0)
        for i in range(8): s.add(st + i * 0.5, harpsichord(hz(ch[(1, 2, 3, 2)[i % 4]]) * 2, 0.1 if i % 2 == 0 else 0.07), 0.35)
        s.add(st, cello(hz(ch[0]), 4 * s.beat, 0.2), -0.1)
        for nn in ch[1:3]: s.add(st, horns(hz(nn), 4 * s.beat * 0.95, 0.14), rng.uniform(-0.3, 0.3))
        if b % 2 == 0: s.add(st, church_bell(hz(ch[2]) * 2, 0.14), rng.uniform(-0.4, 0.4))
        if b % 8 == 0: s.add(st, cymbal(0.1), 0.0)
    hymn = [(0, 'D4', 2), (2, 'F4', 1), (3, 'Bb4', 1), (4, 'A4', 2), (6, 'F4', 2), (8, 'G4', 1.5), (9.5, 'A4', .5), (10, 'Bb4', 1), (11, 'D5', 1), (12, 'C5', 4),
            (16, 'D5', 2), (18, 'C5', 1), (19, 'Bb4', 1), (20, 'G4', 2), (22, 'Bb4', 2), (24, 'C5', 1.5), (25.5, 'Bb4', .5), (26, 'G4', 1), (27, 'Eb4', 1), (28, 'F4', 4)]
    for p, nn, l in hymn: s.add(p, horns(hz(nn), l * s.beat * 0.95, 0.45), 0.0)
    for p, nn, l in ((14, 'F5', .5), (14.5, 'F5', .5), (15, 'C5', 1), (30, 'F5', .33), (30.33, 'F5', .33), (30.67, 'F5', .33), (31, 'A5', 1)):
        s.add(p, trumpet(hz(nn), l * s.beat * 0.9, 0.28), 0.2)
    hymn2 = [(0, 'Bb4', 2), (2, 'A4', 1), (3, 'G4', 1), (4, 'F#4', 2), (6, 'A4', 2), (8, 'G4', 1.5), (9.5, 'Bb4', .5), (10, 'Eb5', 1), (11, 'D5', 1), (12, 'D5', 4),
             (16, 'Eb5', 2), (18, 'D5', 1), (19, 'C5', 1), (20, 'F5', 2), (22, 'D5', 2), (24, 'Eb5', 1.5), (25.5, 'D5', .5), (26, 'C5', 1), (27, 'Bb4', 1), (28, 'C5', 4)]
    for p, nn, l in hymn2:   # 9〜16：トランペットとオーボエが讃歌の続きを高く、ホルンが下で
        s.add(32 + p, trumpet(hz(nn), l * s.beat * 0.92, 0.26), 0.15); s.add(32 + p, oboe(hz(nn), l * s.beat * 0.92, 0.22), -0.15)
    for p, nn, l in ((32, 'D4', 8), (40, 'Eb4', 8), (48, 'G4', 8), (56, 'F4', 8)): s.add(p, horns(hz(nn), l * s.beat * 0.95, 0.3), 0.0)
    return s.render(0.36, 3.0)


@song('sketch_ch5_city_b')
def sketch_ch5_city_b():
    """B 送り出す鐘：市場の大通りで人々が手を振って兵を送り出す。城の鐘が順に鳴り続け、速い3拍子（1小節を1つに数える）で、トランペットとオーボエが明るく、タンバリンが市場のにぎわい（変ホの長調・176）"""
    s = Song(176, 24, beats=3)
    prog = [('Eb3', 'G3', 'Bb3', 'Eb4'), ('Eb3', 'G3', 'Bb3', 'Eb4'), ('Ab2', 'Ab3', 'C4', 'Eb4'), ('Ab2', 'Ab3', 'C4', 'Eb4'),
            ('Bb2', 'F3', 'Bb3', 'D4'), ('Bb2', 'F3', 'Bb3', 'D4'), ('Eb3', 'G3', 'Bb3', 'Eb4'), ('Bb2', 'F3', 'Bb3', 'D4'),
            ('C3', 'G3', 'C4', 'Eb4'), ('C3', 'G3', 'C4', 'Eb4'), ('Ab2', 'Ab3', 'C4', 'Eb4'), ('Ab2', 'Ab3', 'C4', 'Eb4'),
            ('Eb3', 'G3', 'Bb3', 'Eb4'), ('C3', 'G3', 'C4', 'Eb4'), ('F2', 'F3', 'A3', 'C4'), ('Bb2', 'F3', 'Bb3', 'D4'),
            ('Eb3', 'G3', 'Bb3', 'Eb4'), ('Eb3', 'G3', 'Bb3', 'Eb4'), ('Ab2', 'Ab3', 'C4', 'Eb4'), ('F2', 'F3', 'Ab3', 'C4'),
            ('Eb3', 'G3', 'Bb3', 'Eb4'), ('Bb2', 'F3', 'Bb3', 'D4'), ('Eb3', 'G3', 'Bb3', 'Eb4'), ('Bb2', 'F3', 'Bb3', 'D4')]
    peal = ['Eb5', 'D5', 'C5', 'Bb4', 'G4', 'Eb4']
    for b, ch in enumerate(prog):
        st = b * 3
        s.add(st, pizz(hz(ch[0]), 0.44), -0.1); s.add(st + 2, pizz(hz(ch[0]) * 1.5, 0.3), -0.1)
        tf = hz(ch[0]) * (0.5 if hz(ch[0]) > 120 else 1)
        s.add(st, timpani(tf, 0.34 if b % 2 == 0 else 0.22), 0.0)
        for p in (1, 2):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn), 0.7 * s.beat, 0.13, 0.03), rng.uniform(-0.3, 0.3))
        for p, v in ((0, 0.1), (1, 0.06), (2, 0.08)): s.add(st + p, tambourine(v), 0.35)
        s.add(st, church_bell(hz(peal[b % 6]), 0.13), -0.5 + (b % 6) * 0.2)   # 鐘が順に鳴る
        s.add(st, cello(hz(ch[0]), 3 * s.beat, 0.16), -0.1)
        if b % 8 == 0: s.add(st, cymbal(0.1), 0.0)
    mel = [(0, 'Bb4', 3), (3, 'Eb5', 2), (5, 'F5', 1), (6, 'G5', 3), (9, 'Ab5', 3), (12, 'F5', 3), (15, 'D5', 2), (17, 'Eb5', 1), (18, 'F5', 6),
           (24, 'G5', 3), (27, 'Eb5', 2), (29, 'G5', 1), (30, 'Bb5', 3), (33, 'Ab5', 3), (36, 'G5', 2), (38, 'F5', 1), (39, 'Eb5', 3), (42, 'F5', 6),
           (48, 'G5', 3), (51, 'F5', 2), (53, 'Eb5', 1), (54, 'D5', 3), (57, 'Eb5', 3), (60, 'F5', 2), (62, 'G5', 1), (63, 'Ab5', 3), (66, 'F5', 6),
           (72, 'Bb5', 3), (75, 'G5', 2), (77, 'Eb5', 1), (78, 'Ab5', 3), (81, 'C6', 3), (84, 'Bb5', 2), (86, 'G5', 1), (87, 'F5', 3), (90, 'Eb5', 6)]
    for p, nn, l in mel:
        if p < 48: s.add(p, oboe(hz(nn), l * s.beat * 0.92, 0.36), 0.1)
        else: s.add(p, trumpet(hz(nn) / 2, l * s.beat * 0.92, 0.32), 0.1); s.add(p, oboe(hz(nn), l * s.beat * 0.92, 0.24), -0.1)
    return s.render(0.36, 3.0)


@song('sketch_ch5_city_c')
def sketch_ch5_city_c():
    """C 勝利を祈る大通り：速い6拍子の行進（8分＝240）。トランペットが希望の旋律、ホルン、ティンパニとシンバル。中間はニの短調でオーボエが無事を祈るように、最後は長調に戻って高らかに（ヘの長調）"""
    s = Song(240, 16, beats=6)
    prog = [('F2', 'F3', 'A3', 'C4'), ('C3', 'G3', 'C4', 'E4'), ('D3', 'A3', 'D4', 'F4'), ('Bb2', 'F3', 'Bb3', 'D4'),
            ('F2', 'F3', 'A3', 'C4'), ('Bb2', 'F3', 'Bb3', 'D4'), ('G2', 'D3', 'G3', 'Bb3'), ('C3', 'G3', 'C4', 'E4'),
            ('D3', 'A3', 'D4', 'F4'), ('A2', 'E3', 'A3', 'C#4'), ('Bb2', 'F3', 'Bb3', 'D4'), ('A2', 'E3', 'A3', 'C#4'),
            ('Bb2', 'F3', 'Bb3', 'D4'), ('C3', 'G3', 'C4', 'E4'), ('F2', 'F3', 'A3', 'C4'), ('C3', 'G3', 'C4', 'E4')]
    for b, ch in enumerate(prog):
        st = b * 6; minor = 8 <= b < 12
        for p, m in ((0, 1), (2, 1.5), (3, 1), (5, 1.5)): s.add(st + p, pizz(hz(ch[0]) * m, 0.42), -0.1)
        tf = hz(ch[0]) * (0.5 if hz(ch[0]) > 120 else 1)
        for p, v in ((0, 0.38), (2, 0.14), (3, 0.28), (5, 0.16)) if not minor else ((0, 0.34), (3, 0.24)): s.add(st + p, timpani(tf, v), 0.0)
        for i, k in enumerate((1, 2, 3, 2, 3, 2)): s.add(st + i, harpsichord(hz(ch[k]) * 2, 0.11 if i % 3 == 0 else 0.07), 0.35)
        for p in ((1, 2, 4, 5) if not minor else ()):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn), 0.5 * s.beat, 0.11, 0.03), rng.uniform(-0.3, 0.3))
        if minor:
            for nn in ch[1:]: s.add(st, horns(hz(nn), 6 * s.beat * 0.95, 0.17), rng.uniform(-0.3, 0.3))
            s.add(st, tremolo(hz(ch[2]), 6 * s.beat, 0.08), 0.3)
        s.add(st, cello(hz(ch[0]), 6 * s.beat, 0.18), -0.1)
        if b in (0, 4, 12): s.add(st, cymbal(0.11), 0.0)
    hope = [(0, 'C5', 2), (2, 'F5', 1), (3, 'A5', 2), (5, 'G5', 1), (6, 'E5', 3), (9, 'C5', 3), (12, 'D5', 2), (14, 'F5', 1), (15, 'A5', 2), (17, 'C6', 1), (18, 'Bb5', 6),
            (24, 'A5', 2), (26, 'G5', 1), (27, 'F5', 2), (29, 'A5', 1), (30, 'Bb5', 2), (32, 'A5', 1), (33, 'G5', 3), (36, 'F5', 2), (38, 'E5', 1), (39, 'D5', 2), (41, 'E5', 1), (42, 'G5', 6)]
    for p, nn, l in hope: s.add(p, trumpet(hz(nn) / 2, l * s.beat * 0.9, 0.34), 0.15)
    pray = [(0, 'A4', 3), (3, 'D5', 2), (5, 'E5', 1), (6, 'C#5', 6), (12, 'D5', 2), (14, 'F5', 1), (15, 'E5', 2), (17, 'D5', 1), (18, 'C#5', 6)]
    for p, nn, l in pray: s.add(48 + p, oboe(hz(nn), l * s.beat * 0.92, 0.4), 0.05)   # 9〜12：無事を祈る
    for p, nn, l in [(0, 'D5', 2), (2, 'F5', 1), (3, 'Bb5', 2), (5, 'A5', 1), (6, 'G5', 3), (9, 'E5', 3), (12, 'F5', 2), (14, 'A5', 1), (15, 'C6', 3), (18, 'G5', 6)]:
        s.add(72 + p, trumpet(hz(nn) / 2, l * s.beat * 0.9, 0.34), 0.15); s.add(72 + p, horns(hz(nn) / 2, l * s.beat * 0.95, 0.3), -0.15)
    timp_roll(s, 66, 6, hz('A1'), 0.06, 0.3)
    return s.render(0.34, 2.8)


CITY_A = [('Bb2', 'F3', 'Bb3', 'D4'), ('F2', 'F3', 'A3', 'C4'), ('G2', 'D3', 'G3', 'Bb3'), ('Eb3', 'G3', 'Bb3', 'Eb4'),
          ('Bb2', 'F3', 'Bb3', 'D4'), ('Eb3', 'G3', 'Bb3', 'Eb4'), ('C3', 'G3', 'C4', 'Eb4'), ('F2', 'F3', 'A3', 'C4')]
CITY_B = [('G2', 'D3', 'G3', 'Bb3'), ('D3', 'F#3', 'A3', 'D4'), ('Eb3', 'G3', 'Bb3', 'Eb4'), ('Bb2', 'F3', 'Bb3', 'D4'),
          ('Eb3', 'G3', 'Bb3', 'Eb4'), ('F2', 'F3', 'A3', 'C4'), ('G2', 'D3', 'G3', 'Bb3'), ('F2', 'F3', 'A3', 'Eb4')]
CITY_C = [('G2', 'D3', 'G3', 'Bb3'), ('Eb3', 'G3', 'Bb3', 'Eb4'), ('C3', 'G3', 'C4', 'Eb4'), ('D3', 'F#3', 'A3', 'D4'),
          ('G2', 'D3', 'G3', 'Bb3'), ('Eb3', 'G3', 'Bb3', 'Eb4'), ('Ab2', 'Eb3', 'Ab3', 'C4'), ('F2', 'F3', 'A3', 'C4')]
CITY_HYMN = [(0, 'D4', 2), (2, 'F4', 1), (3, 'Bb4', 1), (4, 'A4', 2), (6, 'F4', 2), (8, 'G4', 1.5), (9.5, 'A4', .5), (10, 'Bb4', 1), (11, 'D5', 1), (12, 'C5', 4),
             (16, 'D5', 2), (18, 'C5', 1), (19, 'Bb4', 1), (20, 'G4', 2), (22, 'Bb4', 2), (24, 'C5', 1.5), (25.5, 'Bb4', .5), (26, 'G4', 1), (27, 'Eb4', 1), (28, 'F4', 4)]
CITY_HYMN2 = [(0, 'Bb4', 2), (2, 'A4', 1), (3, 'G4', 1), (4, 'F#4', 2), (6, 'A4', 2), (8, 'G4', 1.5), (9.5, 'Bb4', .5), (10, 'Eb5', 1), (11, 'D5', 1), (12, 'D5', 4),
              (16, 'Eb5', 2), (18, 'D5', 1), (19, 'C5', 1), (20, 'F5', 2), (22, 'D5', 2), (24, 'Eb5', 1.5), (25.5, 'D5', .5), (26, 'C5', 1), (27, 'Bb4', 1), (28, 'C5', 4)]


def city_bar(s, st, ch, sec):
    """城下町の1小節（讃歌を前へ進める）。sec 2（祈り）はティンパニとはじく弦を少なく、チェンバロは4分、刻む弦"""
    pray = sec == 2
    for p, m in (((0, 1), (1, 1.5), (2, 1), (3, 1.5)) if not pray else ((0, 1), (2, 1.5))): s.add(st + p, pizz(hz(ch[0]) * m, 0.42), -0.1)
    tf = hz(ch[0]) * (0.5 if hz(ch[0]) > 120 else 1)
    for p, v in (((0, 0.38), (1.5, 0.18), (2, 0.28), (3, 0.15), (3.5, 0.18)) if not pray else ((0, 0.32), (2, 0.2), (3.5, 0.12))): s.add(st + p, timpani(tf, v), 0.0)
    if pray:
        for i in range(4): s.add(st + i, harpsichord(hz(ch[(1, 2, 3, 2)[i]]) * 2, 0.12), 0.35)
        s.add(st, tremolo(hz(ch[2]), 4 * s.beat, 0.11), 0.3); s.add(st, tremolo(hz(ch[3]), 4 * s.beat, 0.1), -0.3)
    else:
        for i in range(8): s.add(st + i * 0.5, harpsichord(hz(ch[(1, 2, 3, 2)[i % 4]]) * 2, 0.1 if i % 2 == 0 else 0.07), 0.35)
    s.add(st, cello(hz(ch[0]), 4 * s.beat, 0.2 if not pray else 0.26), -0.1)
    for nn in ch[1:3]: s.add(st, horns(hz(nn), 4 * s.beat * 0.95, {0: 0.2, 1: 0.14, 2: 0.14, 3: 0.18}[sec]), rng.uniform(-0.3, 0.3))


@song('bgm_battle_ch5_city')
def bgm_battle_ch5_city():
    """5章ステージ9（城下町の大通り）「凱旋の讃歌」（試作A から）：英雄・兵・騎士を送り出し、勝って帰ることを願う。変ロの長調・104・32小節（約1分14秒）で切れ目なくくり返す。
    1〜8 ホルンの讃歌：ティンパニとはじく弦が前へ進み、チェンバロが8分、城の鐘が祝福のように、トランペットが答える →
    9〜16 トランペットとオーボエが讃歌の続きを高く、ホルンが下で → 17〜24 祈り（ト短調へかげる）：太鼓が少なく、刻む弦、オーボエが無事を祈る旋律、遠くの鐘 →
    25〜32 凱旋を願って一番大きく：ホルンとトランペットが讃歌を一緒に、オーボエが上で、鐘とシンバル。頭へ"""
    s = Song(104, 32)
    prog = CITY_A + CITY_B + CITY_C + CITY_A
    for b, ch in enumerate(prog):
        city_bar(s, b * 4, ch, b // 8)
        if b % 2 == 0: s.add(b * 4, church_bell(hz(ch[2]) * 2, 0.14 if b // 8 != 2 else 0.1), rng.uniform(-0.4, 0.4))
    for p in (0, 32, 96, 112): s.add(p, cymbal(0.1), 0.0)
    for p, nn, l in CITY_HYMN: s.add(p, horns(hz(nn), l * s.beat * 0.95, 0.62), 0.0)
    for p, nn, l in ((14, 'F5', .5), (14.5, 'F5', .5), (15, 'C5', 1), (30, 'F5', .33), (30.33, 'F5', .33), (30.67, 'F5', .33), (31, 'A5', 1)):
        s.add(p, trumpet(hz(nn), l * s.beat * 0.9, 0.28), 0.2)
    for p, nn, l in CITY_HYMN2:
        s.add(32 + p, trumpet(hz(nn), l * s.beat * 0.92, 0.26), 0.15); s.add(32 + p, oboe(hz(nn), l * s.beat * 0.92, 0.22), -0.15)
    for p, nn, l in ((32, 'D4', 8), (40, 'Eb4', 8), (48, 'G4', 8), (56, 'F4', 8)): s.add(p, horns(hz(nn), l * s.beat * 0.95, 0.3), 0.0)
    pray = [(0, 'D5', 2), (2, 'Bb4', 1), (3, 'G4', 1), (4, 'G5', 3), (7, 'F5', 1), (8, 'Eb5', 2), (10, 'D5', 1), (11, 'C5', 1), (12, 'D5', 4),
            (16, 'Bb4', 2), (18, 'D5', 1), (19, 'G5', 1), (20, 'F5', 2), (22, 'Eb5', 2), (24, 'Eb5', 1.5), (25.5, 'D5', .5), (26, 'C5', 1), (27, 'Bb4', 1), (28, 'A4', 4)]
    for p, nn, l in pray: s.add(64 + p, oboe(hz(nn), l * s.beat * 0.92, 0.42), 0.05)   # 17〜24：無事を祈る
    for p, nn, l in ((64, 'G3', 8), (72, 'Eb3', 8), (80, 'G3', 8), (88, 'C4', 4), (92, 'A3', 4)): s.add(p, horns(hz(nn), l * s.beat * 0.95, 0.3), -0.1)
    timp_roll(s, 94, 2, hz('F2'), 0.06, 0.32)
    for p, nn, l in CITY_HYMN:   # 25〜32
        s.add(96 + p, horns(hz(nn), l * s.beat * 0.95, 0.42), 0.0); s.add(96 + p, trumpet(hz(nn), l * s.beat * 0.92, 0.2), 0.2)
    for p, nn, l in ((4, 'F5', 4), (8, 'G5', 2), (10, 'F5', 2), (12, 'Eb5', 4), (20, 'D5', 2), (22, 'F5', 2), (24, 'G5', 2), (26, 'Eb5', 2), (28, 'F5', 4)):
        s.add(96 + p, oboe(hz(nn), l * s.beat * 0.92, 0.28), -0.15)
    return s.render(0.36, 3.0)


# ── 5章ステージ10〜12（城門・王城の回廊・月見の塔）の試作：城まで攻め込まれている。悲壮感を高く（戦闘なので前へ進む力は残す）。凱旋の讃歌（変ロの長調・104）の次 ──
@song('sketch_ch5_castle_a')
def sketch_ch5_castle_a():
    """A 落ちゆく城門：弔いの鐘が鳴り、重いティンパニが前へ迫り、チェンバロと刻む弦が切迫し、ホルンが大きく悲しい旋律、トランペットが叫ぶ（ニの短調・和声的短音階・120）"""
    s = Song(120, 16)
    prog = [('D3', 'A3', 'D4', 'F4'), ('Bb2', 'F3', 'Bb3', 'D4'), ('G2', 'D3', 'G3', 'Bb3'), ('A2', 'E3', 'A3', 'C#4'),
            ('D3', 'A3', 'D4', 'F4'), ('F2', 'C3', 'F3', 'A3'), ('G2', 'D3', 'G3', 'Bb3'), ('A2', 'E3', 'A3', 'C#4'),
            ('Bb2', 'F3', 'Bb3', 'D4'), ('G2', 'D3', 'G3', 'Bb3'), ('E2', 'Bb2', 'E3', 'G3'), ('A2', 'E3', 'A3', 'C#4'),
            ('D3', 'A3', 'D4', 'F4'), ('Bb2', 'F3', 'Bb3', 'D4'), ('E2', 'Bb2', 'E3', 'G3'), ('A2', 'E3', 'A3', 'C#4')]
    for b, ch in enumerate(prog):
        st = b * 4
        for p, v in ((0, 0.42), (1, 0.22), (2, 0.34), (3, 0.22), (3.5, 0.18)): s.add(st + p, timpani(hz('D2') if p in (0, 2) else hz('A1'), v), 0.0)
        for i in range(16): s.add(st + i * 0.25, harpsichord(hz(ch[(1, 2, 3, 2)[i % 4]]) * 2, 0.11 if i % 4 == 0 else 0.07), 0.35)
        s.add(st, tremolo(hz(ch[2]), 4 * s.beat, 0.1), 0.3); s.add(st, tremolo(hz(ch[3]), 4 * s.beat, 0.09), -0.3)
        s.add(st, cello(hz(ch[0]), 4 * s.beat, 0.26), -0.1)
        for p, m in ((0, 1), (1, 1), (2, 1), (3, 1)): s.add(st + p, pizz(hz(ch[0]), 0.36), -0.1)
        if b % 2 == 0: s.add(st, church_bell(hz('D4'), 0.2), -0.3)   # 弔いの鐘
        if b % 8 == 0: s.add(st, cymbal(0.11), 0.0)
    lament = [(0, 'A4', 3), (3, 'F4', 1), (4, 'Bb4', 3), (7, 'A4', 1), (8, 'G4', 2), (10, 'F4', 1), (11, 'E4', 1), (12, 'A4', 4),
              (16, 'D5', 3), (19, 'C5', 1), (20, 'A4', 3), (23, 'F4', 1), (24, 'Bb4', 2), (26, 'A4', 1), (27, 'G4', 1), (28, 'E4', 4)]
    for p, nn, l in lament: s.add(p, horns(hz(nn), l * s.beat * 0.95, 0.55), 0.0)
    cry = [(0, 'F5', 3), (3, 'E5', 1), (4, 'D5', 3), (7, 'C#5', 1), (8, 'D5', 2), (10, 'E5', 1), (11, 'F5', 1), (12, 'E5', 4),
           (16, 'F5', 2), (18, 'G5', 1), (19, 'A5', 1), (20, 'Bb5', 3), (23, 'A5', 1), (24, 'G5', 2), (26, 'F5', 1), (27, 'E5', 1), (28, 'A5', 4)]
    for p, nn, l in cry:   # 9〜16：トランペットとオーボエが叫ぶように高く、ホルンが嘆きの旋律を下で
        s.add(32 + p, trumpet(hz(nn) / 2, l * s.beat * 0.92, 0.3), 0.15); s.add(32 + p, oboe(hz(nn), l * s.beat * 0.92, 0.26), -0.15)
    for p, nn, l in lament: s.add(32 + p, horns(hz(nn) / 2, l * s.beat * 0.95, 0.4), 0.0)
    return s.render(0.36, 3.0)


@song('sketch_ch5_castle_b')
def sketch_ch5_castle_b():
    """B 王城の回廊：赤い絨毯と肖像画の回廊。速い3拍子の悲しい円舞曲（1小節を1つに数える）。オーボエが嘆き、チェンバロが冷たく、鐘が遠くで、ホルンとティンパニが重く（イの短調・168）"""
    s = Song(168, 24, beats=3)
    prog = [('A2', 'E3', 'A3', 'C4'), ('A2', 'E3', 'A3', 'C4'), ('D3', 'A3', 'D4', 'F4'), ('D3', 'A3', 'D4', 'F4'),
            ('G2', 'D3', 'G3', 'B3'), ('G2', 'D3', 'G3', 'B3'), ('C3', 'G3', 'C4', 'E4'), ('E3', 'B3', 'E4', 'G#4'),
            ('F2', 'C3', 'F3', 'A3'), ('F2', 'C3', 'F3', 'A3'), ('D3', 'A3', 'D4', 'F4'), ('D3', 'A3', 'D4', 'F4'),
            ('B2', 'F3', 'B3', 'D4'), ('B2', 'F3', 'B3', 'D4'), ('E3', 'B3', 'E4', 'G#4'), ('E3', 'B3', 'E4', 'G#4'),
            ('A2', 'E3', 'A3', 'C4'), ('F2', 'C3', 'F3', 'A3'), ('D3', 'A3', 'D4', 'F4'), ('B2', 'F3', 'B3', 'D4'),
            ('A2', 'E3', 'A3', 'C4'), ('E3', 'B3', 'E4', 'G#4'), ('A2', 'E3', 'A3', 'C4'), ('E3', 'B3', 'E4', 'G#4')]
    for b, ch in enumerate(prog):
        st = b * 3
        s.add(st, pizz(hz(ch[0]), 0.44), -0.1)
        tf = hz(ch[0]) * (0.5 if hz(ch[0]) > 120 else 1)
        s.add(st, timpani(tf, 0.34 if b % 2 == 0 else 0.22), 0.0)
        for p in (1, 2):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn), 0.7 * s.beat, 0.14, 0.03), rng.uniform(-0.3, 0.3))
            s.add(st + p, harpsichord(hz(ch[(2, 3)[p - 1]]) * 2, 0.11), 0.35)
        s.add(st, cello(hz(ch[0]), 3 * s.beat, 0.2), -0.1)
        if b % 4 == 0: s.add(st, church_bell(hz('A3'), 0.16), 0.4)
        if b % 8 == 7: s.add(st, cymbal(0.08, 3 * s.beat * 0.4, True), 0.0)
    mel = [(0, 'E5', 3), (3, 'C5', 2), (5, 'A4', 1), (6, 'F5', 3), (9, 'E5', 2), (11, 'D5', 1), (12, 'D5', 3), (15, 'B4', 2), (17, 'G4', 1), (18, 'E5', 3), (21, 'G#4', 3),
           (24, 'A4', 3), (27, 'C5', 2), (29, 'F5', 1), (30, 'A5', 3), (33, 'G5', 2), (35, 'F5', 1), (36, 'F5', 3), (39, 'D5', 2), (41, 'B4', 1), (42, 'G#4', 6),
           (48, 'C5', 3), (51, 'E5', 2), (53, 'A5', 1), (54, 'G#5', 3), (57, 'F5', 2), (59, 'D5', 1), (60, 'E5', 3), (63, 'C5', 2), (65, 'A4', 1), (66, 'B4', 6)]
    for p, nn, l in mel: s.add(p, oboe(hz(nn), l * s.beat * 0.92, 0.4), 0.05)
    for p, nn, l in mel[22:]: s.add(p, horns(hz(nn) / 2, l * s.beat * 0.95, 0.32), -0.15)
    return s.render(0.38, 3.2)


@song('sketch_ch5_castle_c')
def sketch_ch5_castle_c():
    """C 最後の守り：最後まで城を守る騎士たち。駆ける6拍子（8分＝252）で、ティンパニが休まず駆け、トランペットとホルンが勇ましいのに悲しい旋律、城の鐘が鳴り響く（ハの短調）"""
    s = Song(252, 16, beats=6)
    prog = [('C3', 'G3', 'C4', 'Eb4'), ('Ab2', 'Eb3', 'Ab3', 'C4'), ('F2', 'C3', 'F3', 'Ab3'), ('G2', 'D3', 'G3', 'B3'),
            ('C3', 'G3', 'C4', 'Eb4'), ('Eb3', 'Bb3', 'Eb4', 'G4'), ('F2', 'C3', 'F3', 'Ab3'), ('G2', 'D3', 'G3', 'B3'),
            ('Ab2', 'Eb3', 'Ab3', 'C4'), ('Bb2', 'F3', 'Bb3', 'D4'), ('Eb3', 'Bb3', 'Eb4', 'G4'), ('C3', 'G3', 'C4', 'Eb4'),
            ('Ab2', 'Eb3', 'Ab3', 'C4'), ('F2', 'C3', 'F3', 'Ab3'), ('G2', 'D3', 'G3', 'B3'), ('G2', 'D3', 'G3', 'B3')]
    for b, ch in enumerate(prog):
        st = b * 6
        for p, v in ((0, 0.42), (1, 0.14), (2, 0.2), (3, 0.34), (4, 0.14), (5, 0.2)): s.add(st + p, timpani(hz('C2') if p in (0, 3) else hz('G1'), v), 0.0)
        for i, k in enumerate((1, 2, 3, 2, 3, 2)): s.add(st + i, harpsichord(hz(ch[k]) * 2, 0.1 if i % 3 == 0 else 0.07), 0.35)
        for p, m in ((0, 1), (2, 1.5), (3, 1), (5, 2)): s.add(st + p, pizz(hz(ch[0]) * m, 0.42), -0.1)
        for p in (0, 3):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn), 2.6 * s.beat, 0.16), rng.uniform(-0.3, 0.3))
        s.add(st, cello(hz(ch[0]), 6 * s.beat, 0.22), -0.1)
        s.add(st, tremolo(hz(ch[3]) * 2, 6 * s.beat, 0.07), 0.3)
        if b % 2 == 0: s.add(st, church_bell(hz(('C4', 'G3')[b // 2 % 2]), 0.18), rng.uniform(-0.4, 0.4))
        if b % 8 == 0: s.add(st, cymbal(0.11), 0.0)
    mel = [(0, 'G4', 2), (2, 'C5', 1), (3, 'Eb5', 2), (5, 'D5', 1), (6, 'C5', 3), (9, 'Ab4', 3), (12, 'F4', 2), (14, 'Ab4', 1), (15, 'C5', 2), (17, 'Eb5', 1), (18, 'D5', 6),
           (24, 'G4', 2), (26, 'C5', 1), (27, 'Eb5', 2), (29, 'F5', 1), (30, 'G5', 3), (33, 'Eb5', 3), (36, 'F5', 2), (38, 'Eb5', 1), (39, 'D5', 2), (41, 'C5', 1), (42, 'B4', 6),
           (48, 'C5', 2), (50, 'Eb5', 1), (51, 'Ab5', 3), (54, 'G5', 2), (56, 'F5', 1), (57, 'D5', 3), (60, 'Eb5', 2), (62, 'G5', 1), (63, 'C6', 3), (66, 'Bb5', 2), (68, 'G5', 1), (69, 'Eb5', 3),
           (72, 'F5', 2), (74, 'Ab5', 1), (75, 'G5', 2), (77, 'F5', 1), (78, 'Eb5', 3), (81, 'D5', 3), (84, 'C5', 3), (87, 'D5', 3), (90, 'B4', 6)]
    for p, nn, l in mel:
        s.add(p, trumpet(hz(nn) / 2, l * s.beat * 0.9, 0.32), 0.15)
        if p >= 48: s.add(p, horns(hz(nn) / 2, l * s.beat * 0.95, 0.35), -0.15); s.add(p, oboe(hz(nn), l * s.beat * 0.92, 0.2), 0.3)
    return s.render(0.36, 3.0)


GATE_A = [('D3', 'A3', 'D4', 'F4'), ('Bb2', 'F3', 'Bb3', 'D4'), ('G2', 'D3', 'G3', 'Bb3'), ('A2', 'E3', 'A3', 'C#4'),
          ('D3', 'A3', 'D4', 'F4'), ('F2', 'C3', 'F3', 'A3'), ('G2', 'D3', 'G3', 'Bb3'), ('A2', 'E3', 'A3', 'C#4')]
GATE_B = [('Bb2', 'F3', 'Bb3', 'D4'), ('G2', 'D3', 'G3', 'Bb3'), ('E2', 'Bb2', 'E3', 'G3'), ('A2', 'E3', 'A3', 'C#4'),
          ('D3', 'A3', 'D4', 'F4'), ('Bb2', 'F3', 'Bb3', 'D4'), ('E2', 'Bb2', 'E3', 'G3'), ('A2', 'E3', 'A3', 'C#4')]
GATE_C = [('F2', 'C3', 'F3', 'A3'), ('C3', 'G3', 'C4', 'E4'), ('D3', 'A3', 'D4', 'F4'), ('A2', 'E3', 'A3', 'C4'),
          ('Bb2', 'F3', 'Bb3', 'D4'), ('F2', 'C3', 'F3', 'A3'), ('G2', 'D3', 'G3', 'Bb3'), ('A2', 'E3', 'A3', 'C#4')]
GATE_LAMENT = [(0, 'A4', 3), (3, 'F4', 1), (4, 'Bb4', 3), (7, 'A4', 1), (8, 'G4', 2), (10, 'F4', 1), (11, 'E4', 1), (12, 'A4', 4),
               (16, 'D5', 3), (19, 'C5', 1), (20, 'A4', 3), (23, 'F4', 1), (24, 'Bb4', 2), (26, 'A4', 1), (27, 'G4', 1), (28, 'E4', 4)]
GATE_CRY = [(0, 'F5', 3), (3, 'E5', 1), (4, 'D5', 3), (7, 'C#5', 1), (8, 'D5', 2), (10, 'E5', 1), (11, 'F5', 1), (12, 'E5', 4),
            (16, 'F5', 2), (18, 'G5', 1), (19, 'A5', 1), (20, 'Bb5', 3), (23, 'A5', 1), (24, 'G5', 2), (26, 'F5', 1), (27, 'E5', 1), (28, 'A5', 4)]


def gate_bar(s, st, ch, sec):
    """落ちゆく城門の1小節。sec 2（回廊の肖像画）は太鼓が少なく、チェンバロは8分、ホルンの和音が静かに"""
    hall = sec == 2
    hits = ((0, 0.42), (1, 0.22), (2, 0.34), (3, 0.22), (3.5, 0.18)) if not hall else ((0, 0.34), (2, 0.24))
    for p, v in hits: s.add(st + p, timpani(hz('D2') if p in (0, 2) else hz('A1'), v), 0.0)
    if hall:
        for i in range(8): s.add(st + i * 0.5, harpsichord(hz(ch[(1, 2, 3, 2)[i % 4]]) * 2, 0.12), 0.35)
        for nn in ch[1:]: s.add(st, horns(hz(nn), 4 * s.beat * 0.95, 0.17), rng.uniform(-0.3, 0.3))
    else:
        for i in range(16): s.add(st + i * 0.25, harpsichord(hz(ch[(1, 2, 3, 2)[i % 4]]) * 2, 0.11 if i % 4 == 0 else 0.07), 0.35)
        for p in range(4): s.add(st + p, pizz(hz(ch[0]), 0.36), -0.1)
    g = {0: 1.5, 1: 1.0, 2: 1.25, 3: 1.0}[sec]
    s.add(st, tremolo(hz(ch[2]), 4 * s.beat, 0.1 * g), 0.3); s.add(st, tremolo(hz(ch[3]), 4 * s.beat, 0.09 * g), -0.3)
    s.add(st, cello(hz(ch[0]), 4 * s.beat, 0.26), -0.1)


@song('bgm_battle_ch5_castle')
def bgm_battle_ch5_castle():
    """5章ステージ10〜12（城門・王城の回廊・月見の塔）「落ちゆく城門」（試作A から）：城まで攻め込まれている悲壮な曲。ニの短調（和声的短音階）・120・32小節（約1分4秒）で切れ目なくくり返す。
    1〜8 弔いの鐘が鳴り、重いティンパニが迫り、チェンバロと刻む弦が切迫し、ホルンが大きく悲しい旋律 →
    9〜16 トランペットとオーボエが叫ぶように高く、ホルンが嘆きの旋律を下で → 17〜24 王城の回廊（へ→ハ…）：太鼓が少なく、肖像画の前で鐘が遠く、オーボエが独りで嘆く →
    25〜32 一番悲壮に：ホルンとトランペットが嘆きの旋律を一緒に、オーボエが叫ぶ旋律を上で、鐘とシンバル。頭へ"""
    s = Song(120, 32)
    prog = GATE_A + GATE_B + GATE_C + GATE_A
    for b, ch in enumerate(prog):
        gate_bar(s, b * 4, ch, b // 8)
        if b % 2 == 0: s.add(b * 4, church_bell(hz('D4'), 0.2 if b // 8 != 2 else 0.13), -0.3)   # 弔いの鐘
    for p in (0, 32, 96, 112): s.add(p, cymbal(0.11), 0.0)
    for p, nn, l in GATE_LAMENT: s.add(p, horns(hz(nn), l * s.beat * 0.95, 0.8), 0.0)
    for p, nn, l in GATE_CRY:
        s.add(32 + p, trumpet(hz(nn) / 2, l * s.beat * 0.92, 0.3), 0.15); s.add(32 + p, oboe(hz(nn), l * s.beat * 0.92, 0.26), -0.15)
    for p, nn, l in GATE_LAMENT: s.add(32 + p, horns(hz(nn) / 2, l * s.beat * 0.95, 0.4), 0.0)
    alone = [(0, 'C5', 3), (3, 'A4', 1), (4, 'G4', 3), (7, 'E4', 1), (8, 'F4', 2), (10, 'A4', 1), (11, 'D5', 1), (12, 'C5', 4),
             (16, 'D5', 3), (19, 'F5', 1), (20, 'E5', 2), (22, 'D5', 1), (23, 'C5', 1), (24, 'Bb4', 2), (26, 'A4', 1), (27, 'G4', 1), (28, 'A4', 4)]
    for p, nn, l in alone: s.add(64 + p, oboe(hz(nn), l * s.beat * 0.92, 0.44), 0.05)
    timp_roll(s, 92, 4, hz('A1'), 0.06, 0.36)
    for p, nn, l in GATE_LAMENT:   # 25〜32
        s.add(96 + p, horns(hz(nn), l * s.beat * 0.95, 0.5), 0.0); s.add(96 + p, trumpet(hz(nn), l * s.beat * 0.92, 0.2), 0.2)
    for p, nn, l in GATE_CRY: s.add(96 + p, oboe(hz(nn), l * s.beat * 0.92, 0.24), -0.15)
    return s.render(0.36, 3.0)


# ── 5章ステージ4（冒険者ギルドの闘技場）のボス「冒険者パーティ」（剣士・魔法使い・僧侶・重装）の試作：夜襲の冒険者たち（ロのドリア・2拍子・152）から切り替わる。リズムははっきり変える ──
@song('sketch_ch5_party_a')
def sketch_ch5_party_a():
    """A 4人の冒険者：駆ける6拍子（12/8・8分＝276）で、4人それぞれの旋律が順に出る。剣士＝トランペットが速く駆ける、魔法使い＝チェンバロのきらめく分散和音、僧侶＝城の鐘とオーボエ、重装＝ホルンが低く重く。最後は4人がそろう（ホの短調）"""
    s = Song(276, 16, beats=12)
    prog = [('E2', 'B2', 'E3', 'G3'), ('C3', 'G3', 'C4', 'E4'), ('D3', 'A3', 'D4', 'F#4'), ('B2', 'F#3', 'B3', 'D#4')] * 4
    for b, ch in enumerate(prog):
        st = b * 12; who = b // 4
        for p, v in ((0, 0.42), (3, 0.22), (6, 0.34), (9, 0.22), (11, 0.16)): s.add(st + p, timpani(hz('E2') if p in (0, 6) else hz('B1'), v), 0.0)
        for p in (0, 3, 6, 9): s.add(st + p, pizz(hz(ch[0]) * (1, 1.5, 1, 2)[p // 3], 0.42), -0.1)
        for p in (2, 5, 8, 11): s.add(st + p, tambourine(0.07), 0.4)
        s.add(st, cello(hz(ch[0]), 12 * s.beat, 0.2), -0.1)
        for p in (0, 6):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn), 5.5 * s.beat, 0.14), rng.uniform(-0.3, 0.3))
        if who in (1, 3):   # 魔法使い：きらめく分散和音
            for i in range(12): s.add(st + i, harpsichord(hz(ch[(1, 2, 3, 2)[i % 4]]) * (2 if i < 6 else 4) / (1 if i < 6 else 2), 0.14), -0.4 + 0.07 * i)
        else:
            for i in range(0, 12, 2): s.add(st + i, harpsichord(hz(ch[(1, 2, 3)[i // 2 % 3]]) * 2, 0.09), 0.35)
        if who in (2, 3) and b % 2 == 0: s.add(st, church_bell(hz(ch[2]) * 2, 0.15), rng.uniform(-0.4, 0.4))   # 僧侶
        if b % 4 == 0: s.add(st, cymbal(0.11), 0.0)
    sword = [(0, 'B4', 1), (1, 'C5', 1), (2, 'D5', 1), (3, 'E5', 3), (6, 'G5', 2), (8, 'F#5', 1), (9, 'E5', 3), (12, 'E5', 1), (13, 'F#5', 1), (14, 'G5', 1), (15, 'A5', 3), (18, 'F#5', 6),
             (24, 'B4', 1), (25, 'C5', 1), (26, 'D5', 1), (27, 'E5', 3), (30, 'G5', 2), (32, 'A5', 1), (33, 'B5', 3), (36, 'A5', 2), (38, 'G5', 1), (39, 'F#5', 3), (42, 'D#5', 6)]
    for p, nn, l in sword: s.add(p, trumpet(hz(nn) / 2, l * s.beat * 0.9, 0.34), 0.15)   # 1〜4：剣士
    mage = [(0, 'E5', 6), (6, 'G5', 6), (12, 'F#5', 6), (18, 'D#5', 6), (24, 'E5', 6), (30, 'B5', 6), (36, 'A5', 6), (42, 'F#5', 6)]
    for p, nn, l in mage: s.add(48 + p, oboe(hz(nn), l * s.beat * 0.92, 0.46), 0.1); s.add(48 + p, horns(hz(nn) / 2, l * s.beat * 0.95, 0.3), -0.1)   # 5〜8：魔法使い（オーボエが長く）
    priest = [(0, 'G4', 3), (3, 'B4', 3), (6, 'E5', 6), (12, 'D5', 3), (15, 'C5', 3), (18, 'B4', 6), (24, 'C5', 3), (27, 'E5', 3), (30, 'G5', 6), (36, 'F#5', 6), (42, 'D#5', 6)]
    for p, nn, l in priest: s.add(96 + p, oboe(hz(nn), l * s.beat * 0.92, 0.4), 0.05)   # 9〜12：僧侶
    for p, nn, l in ((96, 'E3', 12), (108, 'C3', 12), (120, 'D3', 12), (132, 'B2', 12)): s.add(p, horns(hz(nn), l * s.beat * 0.95, 0.4), -0.1)   # 重装
    for p, nn, l in sword: s.add(144 + p, trumpet(hz(nn) / 2, l * s.beat * 0.9, 0.32), 0.15); s.add(144 + p, horns(hz(nn) / 4, l * s.beat * 0.95, 0.32), -0.15)   # 13〜16：4人そろう
    return s.render(0.32, 2.6)


@song('sketch_ch5_party_b')
def sketch_ch5_party_b():
    """B 闘技場の決闘：ファンファーレで幕が開く、速い3拍子（1小節を1つに数える）の決闘。トランペットとホルンが剣を打ち合うように交互に、シンバルとティンパニ、観客のようなタンバリン（嬰への短調・192）"""
    s = Song(192, 32, beats=3)
    prog = [('F#2', 'C#3', 'F#3', 'A3'), ('F#2', 'C#3', 'F#3', 'A3'), ('D3', 'A3', 'D4', 'F#4'), ('C#3', 'G#3', 'C#4', 'E#4')] * 4 + \
           [('B2', 'F#3', 'B3', 'D4'), ('B2', 'F#3', 'B3', 'D4'), ('C#3', 'G#3', 'C#4', 'E#4'), ('C#3', 'G#3', 'C#4', 'E#4'), ('A2', 'E3', 'A3', 'C#4'), ('D3', 'A3', 'D4', 'F#4'), ('C#3', 'G#3', 'C#4', 'E#4'), ('C#3', 'G#3', 'C#4', 'E#4')] * 2
    for b, ch in enumerate(prog):
        st = b * 3
        s.add(st, pizz(hz(ch[0]), 0.44), -0.1)
        tf = hz(ch[0]) * (0.5 if hz(ch[0]) > 120 else 1)
        s.add(st, timpani(tf, 0.4 if b % 2 == 0 else 0.26), 0.0); s.add(st + 2, timpani(tf, 0.14), 0.0)
        for p in (1, 2):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn), 0.6 * s.beat, 0.13, 0.03), rng.uniform(-0.3, 0.3))
        for p, v in ((0, 0.1), (1, 0.06), (2, 0.07)): s.add(st + p, tambourine(v), 0.4)
        for i in range(6): s.add(st + i * 0.5, harpsichord(hz(ch[(1, 2, 3, 2, 3, 2)[i]]) * 2, 0.09), -0.35)
        s.add(st, cello(hz(ch[0]), 3 * s.beat, 0.18), -0.1)
        if b % 8 == 0: s.add(st, cymbal(0.12), 0.0)
    duel = [(0, 'C#5', 3), (3, 'F#5', 2), (5, 'E5', 1), (6, 'D5', 3), (9, 'C#5', 3), (12, 'B4', 2), (14, 'C#5', 1), (15, 'D5', 3), (18, 'E#5', 6),
            (24, 'C#5', 3), (27, 'A5', 2), (29, 'G#5', 1), (30, 'F#5', 3), (33, 'E5', 3), (36, 'D5', 2), (38, 'E5', 1), (39, 'F#5', 3), (42, 'C#5', 6)]
    for base in (0, 48):
        for k, (p, nn, l) in enumerate(duel):
            if (k // 2) % 2 == 0 or base == 48: s.add(base + p, trumpet(hz(nn) / 2, l * s.beat * 0.9, 0.34), 0.25)
            if (k // 2) % 2 == 1 or base == 48: s.add(base + p, horns(hz(nn) / 2, l * s.beat * 0.95, 0.45), -0.25)   # 剣を打ち合うように交互に
    for p, nn, l in [(0, 'D5', 6), (6, 'C#5', 6), (12, 'E#5', 6), (18, 'G#5', 6), (24, 'E5', 6), (30, 'F#5', 6), (36, 'G#5', 12)]:
        s.add(48 + p, oboe(hz(nn), l * s.beat * 0.92, 0.26), 0.1)
    return s.render(0.32, 2.6)


@song('sketch_ch5_party_c')
def sketch_ch5_party_c():
    """C 腕比べ：7拍子（2・2・3。8分＝300）の落ち着かない打ち合い。剣士のトランペットと重装のホルンが打ち合い、魔法使いのチェンバロが走り、僧侶の鐘が鳴る（ロの短調）"""
    s = Song(300, 24, beats=7)
    prog = [('B2', 'F#3', 'B3', 'D4'), ('B2', 'F#3', 'B3', 'D4'), ('G2', 'D3', 'G3', 'B3'), ('A2', 'E3', 'A3', 'C#4'),
            ('B2', 'F#3', 'B3', 'D4'), ('E2', 'B2', 'E3', 'G3'), ('C#3', 'G#3', 'C#4', 'E4'), ('F#2', 'C#3', 'F#3', 'A#3')] * 3
    for b, ch in enumerate(prog):
        st = b * 7; sec = b // 8
        for p, v in ((0, 0.42), (2, 0.24), (4, 0.3), (6, 0.18)): s.add(st + p, timpani(hz('B1') if p in (0, 4) else hz('F#1') * 2, v), 0.0)
        for p, m in ((0, 1), (2, 2), (4, 1), (5.5, 1.5)): s.add(st + p, pizz(hz(ch[0]) * m, 0.42), -0.1)
        for i in range(7): s.add(st + i, harpsichord(hz(ch[(1, 2, 3, 2, 1, 2, 3)[i]]) * 2, 0.11 if i in (0, 2, 4) else 0.07), 0.35)
        for p in (0, 4):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn), (3.6 if p == 0 else 2.6) * s.beat, 0.15), rng.uniform(-0.3, 0.3))
        s.add(st, cello(hz(ch[0]), 7 * s.beat, 0.2), -0.1)
        if b % 2 == 0 and sec >= 1: s.add(st, church_bell(hz(ch[2]) * 2, 0.14), rng.uniform(-0.4, 0.4))
        if b % 8 == 0: s.add(st, cymbal(0.11), 0.0)
    calls = [(0, 'F#4', 2), (2, 'B4', 2), (4, 'D5', 3), (7, 'C#5', 2), (9, 'B4', 2), (11, 'A4', 3), (14, 'G4', 2), (16, 'B4', 2), (18, 'E5', 3), (21, 'C#5', 7),
             (28, 'F#4', 2), (30, 'B4', 2), (32, 'D5', 3), (35, 'E5', 2), (37, 'F#5', 2), (39, 'G5', 3), (42, 'E#5', 2), (44, 'C#5', 2), (46, 'G#4', 3), (49, 'A#4', 7)]
    for base in (0, 56, 112):
        for k, (p, nn, l) in enumerate(calls):
            if base == 0: s.add(base + p, trumpet(hz(nn), l * s.beat * 0.9, 0.32), 0.2)
            elif base == 56: s.add(base + p, horns(hz(nn), l * s.beat * 0.95, 0.5), -0.1); s.add(base + p, oboe(hz(nn) * 2, l * s.beat * 0.92, 0.2), 0.3)
            else: s.add(base + p, trumpet(hz(nn), l * s.beat * 0.9, 0.3), 0.2); s.add(base + p, horns(hz(nn) / 2, l * s.beat * 0.95, 0.38), -0.2)
    return s.render(0.32, 2.6)


# ── 冒険者パーティの試作（作り直し・2026-11-09）：前の3つはのんびりして緊張感がなかった。長年冒険した仲間が連携して敵を倒す、熱いけどピリついた曲に。
#    短調・速い・低い弦が休まず刻む・拍をずらした打撃。連携は、短い合図を剣士（トランペット）→魔法使い（チェンバロ）→僧侶（鐘）→重装（ホルン）と受け渡す ──
def spic(f, vel=0.3):
    """弓を弾ませて短く刻む低い弦（緊張の刻み）"""
    return strings(f, 0.1, vel, att=0.008, rel=0.08) * 1.4


def party_relay(s, p, notes, g=1.0):
    """仲間の連携：4つの音を剣士→魔法使い→僧侶→重装の順に受け渡す（1つ0.5拍）"""
    for k, nn in enumerate(notes):
        f = hz(nn); q = p + k * 0.5
        if k == 0: s.add(q, trumpet(f, 0.45 * s.beat, 0.3 * g), 0.35)
        elif k == 1:
            for d in (0, 0.125): s.add(q + d, harpsichord(f * (1 if d == 0 else 1.5), 0.2 * g), -0.35)
        elif k == 2: s.add(q, church_bell(f, 0.16 * g), 0.15)
        else: s.add(q, horns(f / 2, 0.9 * s.beat, 0.45 * g, 0.03), -0.15)


@song('sketch_ch5_party_d')
def sketch_ch5_party_d():
    """D 歴戦の連携：速い4拍子（176）を3・3・2でずらして強く打つ。低い弦が8分で休まず刻み、刻む弦が張りつめ、ティンパニが拍をずらして打つ。
    1〜4 連携の合図が4人の間を駆け回る → 5〜8 ホルンが仲間の熱い旋律を一斉に、トランペットが鋭く答える → 9〜12 半音ずつせり上がる和音で一番ピリつく → 13〜16 全員で旋律（ホの短調）"""
    s = Song(176, 16)
    prog = [('E2', 'B2', 'E3', 'G3'), ('E2', 'B2', 'E3', 'G3'), ('C3', 'G3', 'C4', 'E4'), ('D3', 'A3', 'D4', 'F#4'),
            ('E2', 'B2', 'E3', 'G3'), ('C3', 'G3', 'C4', 'E4'), ('A2', 'E3', 'A3', 'C4'), ('B2', 'F#3', 'B3', 'D#4'),
            ('C3', 'G3', 'C4', 'E4'), ('C#3', 'G#3', 'C#4', 'E4'), ('D3', 'A3', 'D4', 'F4'), ('D#3', 'A#3', 'D#4', 'F#4'),
            ('E2', 'B2', 'E3', 'G3'), ('C3', 'G3', 'C4', 'E4'), ('A2', 'E3', 'A3', 'C4'), ('B2', 'F#3', 'B3', 'D#4')]
    for b, ch in enumerate(prog):
        st = b * 4; sec = b // 4
        for i in range(8): s.add(st + i * 0.5, spic(hz(ch[0]) * (2 if i in (3, 6) else 1), 0.32 if i in (0, 3, 6) else 0.22), -0.15)
        s.add(st, tremolo(hz(ch[2]) * 2, 4 * s.beat, 0.1 if sec != 2 else 0.14), 0.3); s.add(st, tremolo(hz(ch[3]) * 2, 4 * s.beat, 0.08), -0.3)
        for p, v in ((0, 0.45), (1.5, 0.36), (3, 0.4), (3.5, 0.2)): s.add(st + p, timpani(hz('E2') if p != 1.5 else hz('B1'), v), 0.0)
        for p in (0, 1.5, 3):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn), 0.5 * s.beat, 0.22, 0.02), rng.uniform(-0.3, 0.3))
        for i in range(16): s.add(st + i * 0.25, harpsichord(hz(ch[(1, 2, 3, 2)[i % 4]]) * 2, 0.08 if i % 4 else 0.11), 0.4)
        s.add(st, cello(hz(ch[0]), 4 * s.beat, 0.22), -0.1)
        if b % 4 == 0: s.add(st, cymbal(0.12), 0.0)
        if b % 4 == 3: s.add(st, cymbal(0.09, 4 * s.beat * 0.9, True), 0.0)
    for b in range(4):   # 1〜4：連携の合図
        st = b * 4
        party_relay(s, st, ('B4', 'E5', 'G5', 'B4') if b % 2 == 0 else ('C5', 'E5', 'A5', 'B4'))
        party_relay(s, st + 2, ('D5', 'F#5', 'B5', 'D#5') if b == 3 else ('B4', 'D5', 'G5', 'E4'), 0.85)
    theme = [(0, 'E4', 1.5), (1.5, 'G4', 1.5), (3, 'B4', 1), (4, 'C5', 1.5), (5.5, 'B4', .5), (6, 'A4', 1), (7, 'G4', 1), (8, 'A4', 1.5), (9.5, 'C5', 1.5), (11, 'E5', 1), (12, 'D#5', 4)]
    for base in (16, 48):
        for p, nn, l in theme:
            s.add(base + p, horns(hz(nn), l * s.beat * 0.95, 0.55), 0.0)
            if base == 48: s.add(base + p, trumpet(hz(nn), l * s.beat * 0.9, 0.22), 0.2); s.add(base + p, oboe(hz(nn) * 2, l * s.beat * 0.92, 0.2), -0.3)
        for p, nn in ((3.5, 'B5'), (7.5, 'G5'), (11.5, 'E5')): s.add(base + p, trumpet(hz(nn) / 2, 0.45 * s.beat, 0.3), 0.3)   # 鋭く答える
    for b in range(4):   # 9〜12：せり上がる
        st = 32 + b * 4; ch = prog[8 + b]
        party_relay(s, st, (ch[3], ch[2], ch[3], ch[1]), 1.0)
        s.add(st + 2, trumpet(hz(ch[3]), 1.8 * s.beat, 0.28), 0.25); s.add(st + 2, horns(hz(ch[2]), 1.8 * s.beat, 0.45), -0.2)
    timp_roll(s, 46, 2, hz('B1'), 0.08, 0.4)
    return s.render(0.3, 2.4)


@song('sketch_ch5_party_e')
def sketch_ch5_party_e():
    """E 一瞬の隙：とても速い6拍子（12/8・8分＝360）。ティンパニと低い弦が8分で休まず追い立て、低音が半音ずつ下がって追い詰め、ホルンとトランペットが熱い旋律、合間に連携の合図が飛び交う（嬰への短調）"""
    s = Song(360, 16, beats=12)
    bass = ['F#2', 'F2', 'E2', 'D#2', 'D2', 'C#2', 'D2', 'C#2'] * 2
    tops = [('A3', 'C#4'), ('A3', 'C#4'), ('G#3', 'C#4'), ('A3', 'C4'), ('A3', 'D4'), ('G#3', 'C#4'), ('F#3', 'A3'), ('G#3', 'E#4')] * 2
    for b in range(16):
        st = b * 12; f0 = hz(bass[b]); hi = tops[b]
        for i in range(12): s.add(st + i, spic(f0 * (2 if i % 3 == 2 else 1), 0.3 if i % 3 == 0 else 0.2), -0.15)
        for p, v in ((0, 0.45), (3, 0.26), (5, 0.3), (6, 0.4), (9, 0.26), (11, 0.32)): s.add(st + p, timpani(hz('F#1') * 2 if p in (0, 6) else hz('C#2'), v), 0.0)
        for p in (0, 5, 6, 11):
            for nn in hi: s.add(st + p, horns(hz(nn), 0.9 * s.beat, 0.2, 0.02), rng.uniform(-0.3, 0.3))
        for i in range(12): s.add(st + i, harpsichord(hz(hi[i % 2]) * 2 * (2 if i % 6 == 5 else 1), 0.09), 0.4)
        s.add(st, tremolo(hz(hi[1]) * 2, 12 * s.beat, 0.1), 0.3)
        s.add(st, cello(f0, 12 * s.beat, 0.22), -0.1)
        if b % 4 == 0: s.add(st, cymbal(0.12), 0.0)
        if b % 2 == 1: party_relay(s, st + 6, (hi[1], hi[0], hi[1], hi[0]), 0.9)
    mel = [(0, 'C#5', 3), (3, 'F#5', 3), (6, 'E5', 2), (8, 'D#5', 1), (9, 'E5', 3), (12, 'D5', 3), (15, 'C#5', 3), (18, 'A4', 6),
           (24, 'C#5', 3), (27, 'F#5', 3), (30, 'G#5', 2), (32, 'A5', 1), (33, 'G#5', 3), (36, 'E#5', 6), (42, 'C#5', 6)]
    for base, g in ((0, 1.35), (48, 1.0), (96, 1.1), (144, 1.15)):
        for p, nn, l in mel:
            s.add(base + p, horns(hz(nn), l * s.beat * 0.95, 0.5 * g), -0.1)
            if base >= 48: s.add(base + p, trumpet(hz(nn), l * s.beat * 0.9, 0.2 * g), 0.2)
            if base >= 96: s.add(base + p, oboe(hz(nn) * 2, l * s.beat * 0.92, 0.18), 0.35)
    return s.render(0.3, 2.4)


@song('sketch_ch5_party_f')
def sketch_ch5_party_f():
    """F 背中を預けて：5拍子（3・2。176）。止まらない低い弦の刻みと、拍の頭を外すティンパニで落ち着かせない。トランペットとホルンが熱い旋律を交互に投げ合い（背中を預け合う仲間）、最後は重なる（嬰ハの短調）"""
    s = Song(176, 16, beats=5)
    prog = [('C#3', 'G#3', 'C#4', 'E4'), ('C#3', 'G#3', 'C#4', 'E4'), ('A2', 'E3', 'A3', 'C#4'), ('B2', 'F#3', 'B3', 'D#4'),
            ('C#3', 'G#3', 'C#4', 'E4'), ('F#2', 'C#3', 'F#3', 'A3'), ('D3', 'A3', 'D4', 'F#4'), ('G#2', 'D#3', 'G#3', 'B#3')] * 2
    for b, ch in enumerate(prog):
        st = b * 5
        for i in range(10): s.add(st + i * 0.5, spic(hz(ch[0]) * (2 if i in (2, 5, 8) else 1), 0.32 if i in (0, 6) else 0.21), -0.15)
        for p, v in ((0, 0.44), (1, 0.22), (2.5, 0.36), (3, 0.4), (4.5, 0.26)): s.add(st + p, timpani(hz('C#2') if p in (0, 3) else hz('G#1'), v), 0.0)
        for p in (0, 2.5, 3):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn), 0.45 * s.beat, 0.2, 0.02), rng.uniform(-0.3, 0.3))
        for i in range(20): s.add(st + i * 0.25, harpsichord(hz(ch[(1, 2, 3, 2)[i % 4]]) * 2, 0.1 if i % 4 == 0 else 0.065), 0.4)
        s.add(st, tremolo(hz(ch[2]) * 2, 5 * s.beat, 0.1), 0.3)
        s.add(st, cello(hz(ch[0]), 5 * s.beat, 0.22), -0.1)
        if b % 4 == 0: s.add(st, cymbal(0.12), 0.0)
        if b % 2 == 1: party_relay(s, st + 3, (ch[3], ch[2], ch[3], ch[1]), 0.85)
    mel = [(0, 'G#4', 1.5), (1.5, 'C#5', 1.5), (3, 'E5', 2), (5, 'D#5', 1.5), (6.5, 'C#5', 1.5), (8, 'B4', 2), (10, 'C#5', 1.5), (11.5, 'E5', 1.5), (13, 'A5', 2), (15, 'G#5', 3), (18, 'D#5', 2),
           (20, 'E5', 1.5), (21.5, 'F#5', 1.5), (23, 'G#5', 2), (25, 'A5', 1.5), (26.5, 'G#5', 1.5), (28, 'F#5', 2), (30, 'F#5', 1.5), (31.5, 'A5', 1.5), (33, 'D6', 2), (35, 'B#5', 5)]
    for base in (0, 40):
        for k, (p, nn, l) in enumerate(mel):
            t_on = base == 40 or (k // 3) % 2 == 0; h_on = base == 40 or (k // 3) % 2 == 1   # 1回目は交互に投げ合い、2回目は重なる
            if t_on: s.add(base + p, trumpet(hz(nn) / 2, l * s.beat * 0.9, 0.32), 0.25)
            if h_on: s.add(base + p, horns(hz(nn) / 2, l * s.beat * 0.95, 0.5), -0.25)
    return s.render(0.3, 2.4)


PARTY_A = [('E2', 'B2', 'E3', 'G3'), ('E2', 'B2', 'E3', 'G3'), ('C3', 'G3', 'C4', 'E4'), ('D3', 'A3', 'D4', 'F#4')]
PARTY_B = [('E2', 'B2', 'E3', 'G3'), ('C3', 'G3', 'C4', 'E4'), ('A2', 'E3', 'A3', 'C4'), ('B2', 'F#3', 'B3', 'D#4')]
PARTY_RISE = [('C3', 'G3', 'C4', 'E4'), ('C#3', 'G#3', 'C#4', 'E4'), ('D3', 'A3', 'D4', 'F4'), ('D#3', 'A#3', 'D#4', 'F#4')]
PARTY_PLAN = [('A2', 'E3', 'A3', 'C4'), ('A2', 'E3', 'A3', 'C4'), ('F2', 'C3', 'F3', 'A3'), ('F2', 'C3', 'F3', 'A3'),
              ('D3', 'A3', 'D4', 'F4'), ('D3', 'A3', 'D4', 'F4'), ('B2', 'F#3', 'B3', 'D#4'), ('B2', 'F#3', 'B3', 'D#4')]
PARTY_THEME = [(0, 'E4', 1.5), (1.5, 'G4', 1.5), (3, 'B4', 1), (4, 'C5', 1.5), (5.5, 'B4', .5), (6, 'A4', 1), (7, 'G4', 1), (8, 'A4', 1.5), (9.5, 'C5', 1.5), (11, 'E5', 1), (12, 'D#5', 4)]


def party_bar(s, st, ch, mode):
    """冒険者パーティの1小節（速い4拍子・3・3・2）。mode：main・rise（刻む弦を強く）・plan（作戦：ティンパニは1と3だけ、チェンバロは8分）"""
    plan = mode == 'plan'
    for i in range(8): s.add(st + i * 0.5, spic(hz(ch[0]) * (2 if i in (3, 6) else 1), 0.32 if i in (0, 3, 6) else 0.22), -0.15)
    s.add(st, tremolo(hz(ch[2]) * 2, 4 * s.beat, 0.14 if mode != 'main' else 0.1), 0.3); s.add(st, tremolo(hz(ch[3]) * 2, 4 * s.beat, 0.1 if plan else 0.08), -0.3)
    hits = ((0, 0.45), (1.5, 0.36), (3, 0.4), (3.5, 0.2)) if not plan else ((0, 0.4), (2, 0.3))
    for p, v in hits: s.add(st + p, timpani(hz('E2') if p not in (1.5, 2) else hz('B1'), v), 0.0)
    if plan:
        for nn in ch[1:]: s.add(st, horns(hz(nn), 4 * s.beat * 0.95, 0.18), rng.uniform(-0.3, 0.3))
        for i in range(8): s.add(st + i * 0.5, harpsichord(hz(ch[(1, 2, 3, 2)[i % 4]]) * 2, 0.12), 0.4)
    else:
        for p in (0, 1.5, 3):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn), 0.5 * s.beat, 0.22, 0.02), rng.uniform(-0.3, 0.3))
        for i in range(16): s.add(st + i * 0.25, harpsichord(hz(ch[(1, 2, 3, 2)[i % 4]]) * 2, 0.08 if i % 4 else 0.11), 0.4)
    s.add(st, cello(hz(ch[0]), 4 * s.beat, 0.22 if not plan else 0.28), -0.1)


@song('bgm_boss_ch5_s4')
def bgm_boss_ch5_s4():
    """5章ステージ4（冒険者ギルドの闘技場）のボス「冒険者パーティ」（剣士・魔法使い・僧侶・重装）「歴戦の連携」（作り直した試作D から）：長年冒険した仲間が連携して敵を倒そうとする、熱いけどピリついた曲。
    ホの短調・速い4拍子（176）を3・3・2でずらして強く打つ・40小節（約55秒）で切れ目なくくり返す。夜襲の冒険者たち（2拍子・152）から登場で2秒かけて切り替わる。
    連携は、短い合図を剣士（トランペット）→魔法使い（チェンバロ）→僧侶（鐘）→重装（ホルン）と受け渡す（party_relay）。
    1〜4 連携の合図が4人の間を駆け回る → 5〜8 ホルンが仲間の熱い旋律を一斉に、トランペットが鋭く答える → 9〜12 半音ずつせり上がる和音で一番ピリつく → 13〜16 全員で旋律 →
    17〜24 作戦（イ→ヘ→ニ→ロ）：ティンパニは1と3だけ、低い弦の刻みは止まらず、オーボエが張りつめた旋律、合図が小さく受け渡される →
    25〜32 連携の嵐：合図が毎拍飛び交い、ホルンが低く対旋律 → 33〜40 全員で旋律を一番大きく。頭へ"""
    s = Song(176, 40)
    secs = [(PARTY_A, 'main'), (PARTY_B, 'main'), (PARTY_RISE, 'rise'), (PARTY_B, 'main'), (PARTY_PLAN, 'plan'), (PARTY_A + PARTY_B, 'main'), (PARTY_A + PARTY_B, 'main')]
    b = 0
    for prog, mode in secs:
        for ch in prog:
            party_bar(s, b * 4, ch, mode)
            if b % 4 == 0 and mode != 'plan': s.add(b * 4, cymbal(0.12), 0.0)
            if b % 4 == 3 and mode != 'plan': s.add(b * 4, cymbal(0.09, 4 * s.beat * 0.9, True), 0.0)
            b += 1
    for k in range(4):   # 1〜4：連携の合図
        st = k * 4
        party_relay(s, st, ('B4', 'E5', 'G5', 'B4') if k % 2 == 0 else ('C5', 'E5', 'A5', 'B4'), 1.15)
        party_relay(s, st + 2, ('D5', 'F#5', 'B5', 'D#5') if k == 3 else ('B4', 'D5', 'G5', 'E4'), 1.0)
    for base, full in ((16, False), (48, True), (128, True)):
        for p, nn, l in PARTY_THEME:
            s.add(base + p, horns(hz(nn), l * s.beat * 0.95, 0.55), 0.0)
            if full: s.add(base + p, trumpet(hz(nn), l * s.beat * 0.9, 0.22), 0.2); s.add(base + p, oboe(hz(nn) * 2, l * s.beat * 0.92, 0.2), -0.3)
        for p, nn in ((3.5, 'B5'), (7.5, 'G5'), (11.5, 'E5')): s.add(base + p, trumpet(hz(nn) / 2, 0.45 * s.beat, 0.3), 0.3)
    for k in range(4):   # 9〜12：せり上がる
        st = 32 + k * 4; ch = PARTY_RISE[k]
        party_relay(s, st, (ch[3], ch[2], ch[3], ch[1]), 1.0)
        s.add(st + 2, trumpet(hz(ch[3]), 1.8 * s.beat, 0.28), 0.25); s.add(st + 2, horns(hz(ch[2]), 1.8 * s.beat, 0.45), -0.2)
    timp_roll(s, 46, 2, hz('B1'), 0.08, 0.4)
    plan = [(0, 'E5', 3), (3, 'C5', 1), (4, 'B4', 4), (8, 'C5', 3), (11, 'A4', 1), (12, 'F5', 4), (16, 'F5', 3), (19, 'E5', 1), (20, 'D5', 4), (24, 'D#5', 3), (27, 'F#5', 1), (28, 'B5', 4)]
    for p, nn, l in plan: s.add(64 + p, oboe(hz(nn), l * s.beat * 0.92, 0.42), 0.05)   # 17〜24：作戦
    for k in range(8): party_relay(s, 64 + k * 4 + 2, (PARTY_PLAN[k][3], PARTY_PLAN[k][2], PARTY_PLAN[k][3], PARTY_PLAN[k][1]), 0.6)
    timp_roll(s, 92, 4, hz('B1'), 0.06, 0.42)
    for k in range(8):   # 25〜32：連携の嵐
        st = 96 + k * 4; ch = (PARTY_A + PARTY_B)[k]
        for q in (0, 2): party_relay(s, st + q, (ch[3], ch[2], ch[3], ch[1]) if q == 0 else (ch[2], ch[3], ch[2], ch[0]), 1.0)
        s.add(st, horns(hz(ch[1]), 3.8 * s.beat, 0.4), -0.2)
    return s.render(0.3, 2.4)



def trombone(f, dur, vel=0.4, att=0.03):
    """騎士団のトロンボーン（3本）：低く重い金管。吹き始めに強い押し出し、強く吹くほど音がざらついて（ブレイ）威圧感が出る。トランペットより暗く、3章の角笛より鋭い"""
    import make_se
    d = dur + 0.3
    n = n_of(d); t = np.arange(n) / SR
    env = np.clip(t / att, 0, 1) * np.clip((d - t) / 0.2, 0, 1) * (1 + 0.35 * np.exp(-t / 0.1))   # 押し出す出だし
    out = np.zeros(n)
    for v in range(3):
        vib = 1 + 0.002 * np.sin(2 * np.pi * rng.uniform(4.5, 5.2) * t + rng.uniform(0, 6.3)) * np.clip((t - 0.4) / 0.4, 0, 1)
        ph = 2 * np.pi * np.cumsum(f * 2 ** (rng.uniform(-6, 6) / 1200) * vib) / SR
        for k in range(1, 30):
            if f * k > 3500: break
            form = 1 + 1.2 * np.exp(-((f * k - 650) / 300) ** 2) + 0.5 * np.exp(-((f * k - 1300) / 400) ** 2)
            out += form / k ** 0.75 * env ** (1 + 0.1 * (k - 1)) * np.sin(k * ph + rng.uniform(0, 6.3))
    out = out / 3
    out = np.tanh(out * 1.8) / 1.2   # ざらつき（強く吹いた金管の割れ）
    buzz = bp(noise(0.04), f, min(f * 6, 2500)) * np.exp(-np.arange(n_of(0.04)) / SR / 0.012) * 0.25
    out[:len(buzz)] += buzz
    return lp(make_se.tame(out, 14), 3800, 2) * vel * 0.62

# ── 5章ステージ8（騎士団の練兵場）のボス「騎士団長」＋騎士の隊列の試作：頼りになる王国の剣。騎士団を治める威厳と、くぐり抜けてきた死線。
#    団長の号令（トロンボーン。トランペットは平和的すぎたので変えた）に騎士たち（ホルンの合奏）が一糸乱れず答える。一騎打ちを好む騎士たちが、王国のために協力して戦う。白い城壁（ニの短調・4拍子・132）から切り替わる ──
@song('sketch_ch5_knight_a')
def sketch_ch5_knight_a():
    """A 団長の号令：重く大きな4拍子（96）。団長の号令（トロンボーン）に、騎士たちのホルンが一斉に同じ旋律で答える（統率）。ティンパニのロールと重い一撃、死線を思わせるぶつかる和音（ニの短調→ヘの長調）"""
    s = Song(96, 12)
    prog = [('D2', 'A2', 'D3', 'F3'), ('D2', 'A2', 'D3', 'F3'), ('Bb1', 'F2', 'Bb2', 'D3'), ('C2', 'G2', 'C3', 'E3'),
            ('F2', 'C3', 'F3', 'A3'), ('Bb1', 'F2', 'Bb2', 'D3'), ('G1', 'D2', 'G2', 'Bb2'), ('A1', 'E2', 'A2', 'C#3'),
            ('D2', 'A2', 'D3', 'F3'), ('Bb1', 'F2', 'Bb2', 'D3'), ('E2', 'Bb2', 'E3', 'G3'), ('A1', 'E2', 'A2', 'C#3')]
    for b, ch in enumerate(prog):
        st = b * 4
        for p, v in ((0, 0.48), (1.75, 0.2), (2, 0.4), (3.5, 0.24), (3.75, 0.28)): s.add(st + p, timpani(hz('D2') if p in (0, 2) else hz('A1'), v), 0.0)
        for i in range(8): s.add(st + i * 0.5, spic(hz(ch[0]) * 2, 0.3 if i % 2 == 0 else 0.2), -0.15)
        s.add(st, cello(hz(ch[0]) * 2, 4 * s.beat, 0.26), -0.1)
        for nn in ch[1:]: s.add(st, horns(hz(nn) * 2, 4 * s.beat * 0.95, 0.14), rng.uniform(-0.3, 0.3))
        s.add(st, tremolo(hz(ch[3]) * 4, 4 * s.beat, 0.08), 0.3)
        for i in range(8): s.add(st + i * 0.5, harpsichord(hz(ch[(1, 2, 3, 2)[i % 4]]) * 4, 0.08), 0.4)
        if b % 4 == 0: s.add(st, cymbal(0.13), 0.0)
    calls = [(0, ['A4', 'A4', 'D5'], [.5, .5, 1]), (8, ['C5', 'C5', 'F5'], [.5, .5, 1]), (16, ['F5', 'F5', 'A5'], [.5, .5, 1]), (24, ['E5', 'E5', 'C#5'], [.5, .5, 1]),
             (32, ['A4', 'A4', 'D5'], [.5, .5, 1]), (40, ['G5', 'G5', 'E5'], [.5, .5, 1])]
    for p, ns, ls in calls:   # 団長の号令
        t = p
        for nn, l in zip(ns, ls): s.add(t, trombone(hz(nn) / 2, l * s.beat * 0.9, 0.36), 0.25); t += l
    answer = [(2, 'D4', 1), (3, 'F4', 1), (4, 'A4', 2), (6, 'G4', 1), (7, 'E4', 1), (10, 'F4', 1), (11, 'A4', 1), (12, 'C5', 2), (14, 'Bb4', 1), (15, 'G4', 1),
              (18, 'A4', 1), (19, 'C5', 1), (20, 'D5', 2), (22, 'C5', 1), (23, 'Bb4', 1), (26, 'A4', 1), (27, 'G4', 1), (28, 'E4', 2), (30, 'C#4', 2),
              (34, 'D4', 1), (35, 'F4', 1), (36, 'A4', 2), (38, 'Bb4', 1), (39, 'D5', 1), (42, 'C#5', 1), (43, 'E5', 1), (44, 'A4', 4)]
    for p, nn, l in answer:   # 騎士たちが一斉に答える（統率：同じ旋律を厚く）
        s.add(p, horns(hz(nn), l * s.beat * 0.95, 0.55), -0.1); s.add(p, horns(hz(nn) / 2, l * s.beat * 0.95, 0.4), 0.1)
    timp_roll(s, 44, 4, hz('A1'), 0.08, 0.42)
    return s.render(0.36, 3.0)


@song('sketch_ch5_knight_b')
def sketch_ch5_knight_b():
    """B 死線を越えた剣：重い3拍子（138）。低いホルンが傷だらけの古い旋律を静かな威厳で、やがてトロンボーンが高く誇り高く受け継ぐ。ティンパニが一歩ずつ踏みしめ、騎士の隊列の刻む弦（ニの短調）"""
    s = Song(138, 16, beats=3)
    prog = [('D2', 'A2', 'D3', 'F3'), ('D2', 'A2', 'D3', 'F3'), ('C2', 'G2', 'C3', 'E3'), ('Bb1', 'F2', 'Bb2', 'D3'),
            ('G1', 'D2', 'G2', 'Bb2'), ('A1', 'E2', 'A2', 'C#3'), ('D2', 'A2', 'D3', 'F3'), ('A1', 'E2', 'A2', 'C#3'),
            ('Bb1', 'F2', 'Bb2', 'D3'), ('F2', 'C3', 'F3', 'A3'), ('G1', 'D2', 'G2', 'Bb2'), ('D2', 'A2', 'D3', 'F3'),
            ('Bb1', 'F2', 'Bb2', 'D3'), ('C2', 'G2', 'C3', 'E3'), ('A1', 'E2', 'A2', 'C#3'), ('A1', 'E2', 'A2', 'C#3')]
    for b, ch in enumerate(prog):
        st = b * 3
        for p, v in ((0, 0.46), (1, 0.18), (2, 0.28), (2.5, 0.2)): s.add(st + p, timpani(hz('D2') if p == 0 else hz('A1'), v), 0.0)
        for i in range(6): s.add(st + i * 0.5, spic(hz(ch[0]) * 2 * (1.5 if i == 3 else 1), 0.3 if i % 2 == 0 else 0.2), -0.15)
        s.add(st, cello(hz(ch[0]) * 2, 3 * s.beat, 0.26), -0.1)
        for p in (1, 2):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn) * 2, 0.8 * s.beat, 0.15, 0.03), rng.uniform(-0.3, 0.3))
        s.add(st, tremolo(hz(ch[2]) * 4, 3 * s.beat, 0.08), 0.3)
        if b % 4 == 0: s.add(st, cymbal(0.12), 0.0)
    old = [(0, 'A3', 2), (2, 'D4', 1), (3, 'F4', 2), (5, 'E4', 1), (6, 'D4', 2), (8, 'C4', 1), (9, 'Bb3', 2), (11, 'D4', 1), (12, 'G3', 3), (15, 'C#4', 3), (18, 'D4', 3), (21, 'E4', 3)]
    for p, nn, l in old: s.add(p, horns(hz(nn), l * s.beat * 0.95, 0.6), 0.0)   # 傷だらけの古い旋律
    proud = [(0, 'D5', 2), (2, 'F5', 1), (3, 'A5', 2), (5, 'G5', 1), (6, 'F5', 2), (8, 'E5', 1), (9, 'F5', 2), (11, 'D5', 1), (12, 'Bb4', 2), (14, 'D5', 1), (15, 'G5', 3), (18, 'E5', 3), (21, 'C#5', 3)]
    for p, nn, l in proud:   # 9〜16：トロンボーンが誇り高く受け継ぎ、ホルンが下で
        s.add(24 + p, trombone(hz(nn) / 2, l * s.beat * 0.9, 0.32), 0.2); s.add(24 + p, horns(hz(nn) / 2, l * s.beat * 0.95, 0.4), -0.15)
    timp_roll(s, 45, 3, hz('A1'), 0.08, 0.42)
    return s.render(0.36, 3.0)


@song('sketch_ch5_knight_c')
def sketch_ch5_knight_c():
    """C 一騎打ちから隊列へ：駆ける6拍子（12/8・8分＝264）の騎馬の突撃。始めは2人の騎士（トロンボーンとオーボエ）が一騎打ちのように別々の旋律でぶつかり合い、団長の号令で全員が同じ旋律にそろう（王国のための協力）（ニの短調→ニの長調）"""
    s = Song(264, 16, beats=12)
    prog = [('D2', 'A2', 'D3', 'F3'), ('C2', 'G2', 'C3', 'E3'), ('Bb1', 'F2', 'Bb2', 'D3'), ('A1', 'E2', 'A2', 'C#3'),
            ('D2', 'A2', 'D3', 'F3'), ('G1', 'D2', 'G2', 'Bb2'), ('E2', 'Bb2', 'E3', 'G3'), ('A1', 'E2', 'A2', 'C#3'),
            ('D2', 'A2', 'D3', 'F#3'), ('G1', 'D2', 'G2', 'B2'), ('A1', 'E2', 'A2', 'C#3'), ('D2', 'A2', 'D3', 'F#3'),
            ('B1', 'F#2', 'B2', 'D3'), ('G1', 'D2', 'G2', 'B2'), ('E2', 'B2', 'E3', 'G3'), ('A1', 'E2', 'A2', 'C#3')]
    for b, ch in enumerate(prog):
        st = b * 12
        for p, v in ((0, 0.46), (2, 0.18), (3, 0.3), (5, 0.2), (6, 0.4), (8, 0.18), (9, 0.3), (11, 0.22)): s.add(st + p, timpani(hz('D2') if p in (0, 6) else hz('A1'), v), 0.0)   # 蹄のように
        for i in range(12): s.add(st + i, spic(hz(ch[0]) * 2 * (2 if i % 3 == 2 else 1), 0.3 if i % 3 == 0 else 0.2), -0.15)
        for p in (0, 3, 6, 9):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn) * 2, 1.4 * s.beat, 0.15, 0.03), rng.uniform(-0.3, 0.3))
        s.add(st, cello(hz(ch[0]) * 2, 12 * s.beat, 0.24), -0.1)
        for i in range(0, 12, 2): s.add(st + i, harpsichord(hz(ch[(1, 2, 3)[i // 2 % 3]]) * 4, 0.09), 0.4)
        if b % 4 == 0: s.add(st, cymbal(0.12), 0.0)
    duel_a = [(0, 'D5', 3), (3, 'F5', 3), (6, 'E5', 6), (12, 'C5', 3), (15, 'E5', 3), (18, 'G5', 6), (24, 'F5', 6), (30, 'D5', 6), (36, 'C#5', 6), (42, 'E5', 6)]
    duel_b = [(1.5, 'A4', 1.5), (4.5, 'C5', 1.5), (9, 'G4', 3), (13.5, 'G4', 1.5), (16.5, 'Bb4', 1.5), (21, 'C5', 3), (25.5, 'Bb4', 1.5), (28.5, 'D5', 1.5), (33, 'A4', 3), (37.5, 'E4', 1.5), (40.5, 'G4', 1.5), (45, 'A4', 3)]
    for p, nn, l in duel_a: s.add(p, trombone(hz(nn) / 2, l * s.beat * 0.9, 0.3), 0.4)   # 1〜4：一騎打ちのようにぶつかり合う2人
    for p, nn, l in duel_b: s.add(p, oboe(hz(nn), l * s.beat * 0.92, 0.4), -0.4)
    for p, nn, l in [(48, 'A4', 1.5), (49.5, 'A4', 1.5), (51, 'D5', 3), (60, 'C5', 1.5), (61.5, 'C5', 1.5), (63, 'F5', 3), (72, 'Bb4', 1.5), (73.5, 'Bb4', 1.5), (75, 'E5', 3), (84, 'A4', 1.5), (85.5, 'C#5', 1.5), (87, 'E5', 3)]:
        s.add(p, trombone(hz(nn) / 2, l * s.beat * 0.9, 0.34), 0.25)   # 5〜8：団長の号令
    for p, nn, l in [(54, 'D4', 6), (66, 'F4', 6), (78, 'G4', 6), (90, 'A4', 6)]: s.add(p, horns(hz(nn), l * s.beat * 0.95, 0.5), -0.1)
    unity = [(0, 'D5', 3), (3, 'F#5', 3), (6, 'A5', 6), (12, 'G5', 3), (15, 'B5', 3), (18, 'D6', 6), (24, 'C#6', 3), (27, 'B5', 3), (30, 'A5', 6), (36, 'F#5', 3), (39, 'A5', 3), (42, 'D6', 6)]
    for p, nn, l in unity:   # 9〜12：全員が同じ旋律にそろう
        s.add(96 + p, trombone(hz(nn) / 4, l * s.beat * 0.9, 0.32), 0.2); s.add(96 + p, horns(hz(nn) / 2, l * s.beat * 0.95, 0.42), -0.15); s.add(96 + p, oboe(hz(nn), l * s.beat * 0.92, 0.2), 0.35)
    for p, nn, l in [(0, 'D5', 6), (6, 'B4', 6), (12, 'B4', 6), (18, 'D5', 6), (24, 'G5', 6), (30, 'E5', 6), (36, 'C#5', 6), (42, 'E5', 6)]:
        s.add(144 + p, horns(hz(nn) / 2, l * s.beat * 0.95, 0.5), 0.0); s.add(144 + p, trombone(hz(nn) / 2, l * s.beat * 0.9, 0.24), 0.25)
    return s.render(0.34, 2.8)


KNIGHT_A = [('D2', 'A2', 'D3', 'F3'), ('D2', 'A2', 'D3', 'F3'), ('C2', 'G2', 'C3', 'E3'), ('Bb1', 'F2', 'Bb2', 'D3'),
            ('G1', 'D2', 'G2', 'Bb2'), ('A1', 'E2', 'A2', 'C#3'), ('D2', 'A2', 'D3', 'F3'), ('A1', 'E2', 'A2', 'C#3')]
KNIGHT_B = [('Bb1', 'F2', 'Bb2', 'D3'), ('F2', 'C3', 'F3', 'A3'), ('G1', 'D2', 'G2', 'Bb2'), ('D2', 'A2', 'D3', 'F3'),
            ('Bb1', 'F2', 'Bb2', 'D3'), ('C2', 'G2', 'C3', 'E3'), ('A1', 'E2', 'A2', 'C#3'), ('A1', 'E2', 'A2', 'C#3')]
KNIGHT_C = [('F2', 'C3', 'F3', 'A3'), ('C2', 'G2', 'C3', 'E3'), ('D2', 'A2', 'D3', 'F3'), ('Bb1', 'F2', 'Bb2', 'D3'),
            ('F2', 'C3', 'F3', 'A3'), ('G1', 'D2', 'G2', 'Bb2'), ('E2', 'B2', 'E3', 'G#3'), ('A1', 'E2', 'A2', 'C#3')]
KNIGHT_D = [('D2', 'A2', 'D3', 'F3'), ('Eb2', 'Bb2', 'Eb3', 'G3'), ('D2', 'A2', 'D3', 'F3'), ('Eb2', 'Bb2', 'Eb3', 'G3'),
            ('C2', 'G2', 'C3', 'Eb3'), ('Bb1', 'F2', 'Bb2', 'D3'), ('E2', 'Bb2', 'E3', 'G3'), ('A1', 'E2', 'A2', 'C#3')]
KNIGHT_OLD = [(0, 'A3', 2), (2, 'D4', 1), (3, 'F4', 2), (5, 'E4', 1), (6, 'D4', 2), (8, 'C4', 1), (9, 'Bb3', 2), (11, 'D4', 1), (12, 'G3', 3), (15, 'C#4', 3), (18, 'D4', 3), (21, 'E4', 3)]
KNIGHT_PROUD = [(0, 'D5', 2), (2, 'F5', 1), (3, 'A5', 2), (5, 'G5', 1), (6, 'F5', 2), (8, 'E5', 1), (9, 'F5', 2), (11, 'D5', 1), (12, 'Bb4', 2), (14, 'D5', 1), (15, 'G5', 3), (18, 'E5', 3), (21, 'C#5', 3)]


def knight_bar(s, st, ch, mode):
    """騎士団長の1小節（重い3拍子）。mode：main・rank（隊列：ホルンとトロンボーンが一斉に同じ刻み）・scar（死線：太鼓は心臓のように、刻む弦が厚く）・climax"""
    scar = mode == 'scar'
    hits = ((0, 0.46), (1, 0.18), (2, 0.28), (2.5, 0.2)) if not scar else ((0, 0.4), (0.5, 0.22))
    if mode == 'climax': hits = hits + ((1.5, 0.2),)
    for p, v in hits: s.add(st + p, timpani(hz('D2') if p == 0 else hz('A1'), v), 0.0)
    for i in range(6): s.add(st + i * 0.5, spic(hz(ch[0]) * 2 * (1.5 if i == 3 else 1), (0.3 if i % 2 == 0 else 0.2) * (0.8 if scar else 1)), -0.15)
    s.add(st, cello(hz(ch[0]) * 2, 3 * s.beat, 0.26 if not scar else 0.32), -0.1)
    if mode == 'rank':   # 隊列：一糸乱れぬ刻み
        for p in (0, 1, 1.5, 2):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn) * 2, 0.4 * s.beat, 0.24, 0.02), 0.0)
            s.add(st + p, trombone(hz(ch[1]), 0.4 * s.beat, 0.3, 0.015), -0.2)
    elif scar:
        for nn in ch[1:]: s.add(st, horns(hz(nn) * 2, 3 * s.beat * 0.95, 0.2), rng.uniform(-0.3, 0.3))
    else:
        for p in (1, 2):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn) * 2, 0.8 * s.beat, 0.22 if mode == 'intro' else 0.15, 0.03), rng.uniform(-0.3, 0.3))
    s.add(st, tremolo(hz(ch[2]) * 4, 3 * s.beat, 0.08 if not scar else 0.13), 0.3)
    if scar: s.add(st, tremolo(hz(ch[3]) * 4, 3 * s.beat, 0.11), -0.3)


@song('bgm_boss_ch5_s8')
def bgm_boss_ch5_s8():
    """5章ステージ8（騎士団の練兵場）のボス「騎士団長」＋騎士の隊列「死線を越えた剣」（試作B から。号令はトランペットが平和的すぎたので騎士団のトロンボーンに変えた）：
    頼りになる王国の剣。騎士団を治める威厳と、くぐり抜けてきた死線。ニの短調・重い3拍子（138）・48小節（約1分3秒）で切れ目なくくり返す。白い城壁（4拍子・132）から登場で2秒かけて切り替わる。
    1〜8 低いホルンが傷だらけの古い旋律を静かな威厳で → 9〜16 トロンボーンが誇り高く受け継ぎ、ホルンが下で →
    17〜24 騎士の隊列（ヘの長調へ）：ホルンとトロンボーンが一糸乱れず同じ刻み、オーボエが騎士の誇りを高く →
    25〜32 死線（ニとホ♭がぶつかる）：太鼓は心臓のように、刻む弦が厚く、古い旋律のかけらが低く →
    33〜40 団長に率いられ、トロンボーンとホルンが古い旋律を一緒に → 41〜48 一番大きく：誇り高い旋律をトロンボーンとホルンとオーボエで、シンバル。頭へ"""
    s = Song(138, 48, beats=3)
    secs = [(KNIGHT_A, 'intro'), (KNIGHT_A, 'main'), (KNIGHT_C, 'rank'), (KNIGHT_D, 'scar'), (KNIGHT_A, 'main'), (KNIGHT_B, 'climax')]
    b = 0
    for prog, mode in secs:
        for ch in prog:
            knight_bar(s, b * 3, ch, mode)
            if b % 4 == 0 and mode != 'scar': s.add(b * 3, cymbal(0.12), 0.0)
            b += 1
    for p, nn, l in KNIGHT_OLD: s.add(p, horns(hz(nn), l * s.beat * 0.95, 1.0), 0.0); s.add(p, horns(hz(nn) / 2, l * s.beat * 0.95, 0.45), 0.1)
    for p, nn, l in KNIGHT_PROUD:
        s.add(24 + p, trombone(hz(nn) / 2, l * s.beat * 0.9, 0.32), 0.2); s.add(24 + p, horns(hz(nn) / 2, l * s.beat * 0.95, 0.4), -0.15)
    timp_roll(s, 45, 3, hz('A1'), 0.08, 0.42)
    rank = [(0, 'A4', 3), (3, 'G4', 2), (5, 'A4', 1), (6, 'F4', 3), (9, 'G4', 3), (12, 'A4', 2), (14, 'C5', 1), (15, 'D5', 3), (18, 'B4', 3), (21, 'C#5', 3)]
    for p, nn, l in rank: s.add(48 + p, oboe(hz(nn) * 2, l * s.beat * 0.92, 0.32), 0.25)   # 17〜24：騎士の誇り
    for p, nn, l in [(0, 'A3', 6), (6, 'G3', 6), (12, 'F3', 6), (18, 'E3', 6)]: s.add(72 + p, horns(hz(nn), l * s.beat * 0.95, 0.6), 0.0)   # 25〜32：古い旋律のかけら
    for p, nn in ((3, 'Eb5'), (9, 'Eb5'), (15, 'D5'), (21, 'C#5')): s.add(72 + p, oboe(hz(nn), 2.5 * s.beat, 0.26), 0.3)
    timp_roll(s, 93, 3, hz('A1'), 0.06, 0.4)
    for p, nn, l in KNIGHT_OLD:   # 33〜40
        s.add(96 + p, trombone(hz(nn), l * s.beat * 0.9, 0.34), 0.2); s.add(96 + p, horns(hz(nn), l * s.beat * 0.95, 0.5), -0.15)
    for p, nn, l in KNIGHT_PROUD:   # 41〜48
        s.add(120 + p, trombone(hz(nn) / 2, l * s.beat * 0.9, 0.34), 0.2); s.add(120 + p, horns(hz(nn) / 2, l * s.beat * 0.95, 0.42), -0.15); s.add(120 + p, oboe(hz(nn), l * s.beat * 0.92, 0.2), 0.35)
    timp_roll(s, 141, 3, hz('A1'), 0.08, 0.42)
    return s.render(0.36, 3.0)


# ── 5章ステージ12（月見の塔）のボス「教員」の試作（2026-11-09 開発者の説明：教え子たちが戦い散ったことに非常に怒っている。悲壮感と同時に、自分の命を犠牲にしてでも敵を討とうとする怒りと使命感）。
#    落ちゆく城門（ニの短調・4拍子・120）から切り替わる。教え子との思い出の旋律（学院の歌）を、悲しみではオーボエが長調で、怒りではトロンボーンが短調にゆがめて ──
SCHOOL_SONG = [(0, 'A4', 1), (1, 'D5', 1), (2, 'F#5', 1.5), (3.5, 'E5', .5), (4, 'D5', 1), (5, 'B4', 1), (6, 'A4', 2)]   # 学院の歌（長調・拍で）


def school(notes, minor=False, shift=0):
    """学院の歌を移す（minor：短調にゆがめる＝F#→F・B→Bb）"""
    out = []
    for p, nn, l in notes:
        if minor: nn = {'F#5': 'F5', 'B4': 'Bb4'}.get(nn, nn)
        out.append((p, nn, l))
    return [(p, hz(nn) * 2 ** (shift / 12), l) for p, nn, l in out]


@song('sketch_ch5_teacher_a')
def sketch_ch5_teacher_a():
    """A 散った教え子へ：駆ける6拍子（12/8・8分＝300）。小節の頭で弔いの鐘、チェンバロ（学院の魔法）が激しく駆け、トロンボーンが怒りの旋律、合間にオーボエが学院の歌を思い出すように（ハの短調）"""
    s = Song(300, 16, beats=12)
    prog = [('C2', 'G2', 'C3', 'Eb3'), ('Ab1', 'Eb2', 'Ab2', 'C3'), ('F1', 'C2', 'F2', 'Ab2'), ('G1', 'D2', 'G2', 'B2'),
            ('C2', 'G2', 'C3', 'Eb3'), ('Db2', 'Ab2', 'Db3', 'F3'), ('Bb1', 'F2', 'Bb2', 'D3'), ('G1', 'D2', 'G2', 'B2')] * 2
    for b, ch in enumerate(prog):
        st = b * 12
        for p, v in ((0, 0.48), (2, 0.2), (3, 0.32), (5, 0.24), (6, 0.42), (8, 0.2), (9, 0.32), (11, 0.28)): s.add(st + p, timpani(hz('C2') if p in (0, 6) else hz('G1'), v), 0.0)
        for i in range(12): s.add(st + i, spic(hz(ch[0]) * 2 * (2 if i % 3 == 2 else 1), 0.32 if i % 3 == 0 else 0.22), -0.15)
        for i in range(12): s.add(st + i, harpsichord(hz(ch[(1, 2, 3, 2)[i % 4]]) * (4 if i % 6 < 3 else 8) / 2, 0.12 if i % 3 == 0 else 0.08), 0.4 * (1 if i % 2 else -1))
        for p in (0, 6):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn) * 2, 5.5 * s.beat, 0.17), rng.uniform(-0.3, 0.3))
        s.add(st, tremolo(hz(ch[3]) * 4, 12 * s.beat, 0.1), 0.3)
        s.add(st, cello(hz(ch[0]) * 2, 12 * s.beat, 0.26), -0.1)
        s.add(st, church_bell(hz('C4'), 0.2), -0.3)   # 弔いの鐘
        if b % 4 == 0: s.add(st, cymbal(0.13), 0.0)
    rage = [(0, 'G4', 3), (3, 'C5', 3), (6, 'Eb5', 4), (10, 'D5', 2), (12, 'C5', 3), (15, 'Ab4', 3), (18, 'F4', 6), (24, 'G4', 3), (27, 'Db5', 3), (30, 'F5', 4), (34, 'Eb5', 2), (36, 'D5', 6), (42, 'B4', 6)]
    for base in (0, 96):
        for p, nn, l in rage:
            s.add(base + p, trombone(hz(nn) / 2, l * s.beat * 0.9, 0.36), 0.2); s.add(base + p, horns(hz(nn) / 2, l * s.beat * 0.95, 0.42), -0.15)
    for p, f, l in school(SCHOOL_SONG, shift=-2):   # 5〜8：学院の歌を思い出す（オーボエ。調を移して）
        s.add(48 + p * 3, oboe(f, l * 3 * s.beat * 0.92, 0.44), 0.05)
    for base in (48, 144):   # オーボエの下でホルンが低く怒りをためる
        for p, nn, l in [(0, 'C3', 12), (12, 'Ab2', 12), (24, 'Bb2', 12), (36, 'G2', 12)]:
            s.add(base + p, horns(hz(nn) * 2, l * s.beat * 0.95, 0.5), -0.1); s.add(base + p, trombone(hz(nn), l * s.beat * 0.9, 0.22), 0.1)
    for p, f, l in school(SCHOOL_SONG, minor=True, shift=-2):   # 13〜16：怒りで学院の歌がゆがむ
        s.add(144 + p * 3, oboe(f, l * 3 * s.beat * 0.92, 0.3), 0.3)
    return s.render(0.34, 2.8)


@song('sketch_ch5_teacher_b')
def sketch_ch5_teacher_b():
    """B 命を賭した最後の講義：始めは弔いの鐘とオーボエが学院の歌を長調で静かに悲しく。やがて7拍子（2・2・3。8分＝330）で怒りが噴き出し、トロンボーンが同じ歌を短調にゆがめて叩きつけ、チェンバロが激しく（ト短調）"""
    s = Song(330, 20, beats=7)
    calm = [('G2', 'D3', 'G3', 'B3'), ('E2', 'B2', 'E3', 'G3'), ('C3', 'G3', 'C4', 'E4'), ('D3', 'A3', 'D4', 'F#4')]
    prog = [('G1', 'D2', 'G2', 'Bb2'), ('G1', 'D2', 'G2', 'Bb2'), ('Eb2', 'Bb2', 'Eb3', 'G3'), ('D2', 'A2', 'D3', 'F#3'),
            ('G1', 'D2', 'G2', 'Bb2'), ('C2', 'G2', 'C3', 'Eb3'), ('Ab1', 'Eb2', 'Ab2', 'C3'), ('D2', 'A2', 'D3', 'F#3')] * 2
    for b in range(4):   # 1〜4：静かな悲しみ（長調）
        st = b * 7; ch = calm[b]
        for nn in ch[1:]: s.add(st, horns(hz(nn), 7 * s.beat * 0.95, 0.2), rng.uniform(-0.3, 0.3))
        s.add(st, cello(hz(ch[0]), 7 * s.beat, 0.26), -0.1)
        s.add(st, church_bell(hz('G3'), 0.24), -0.3); s.add(st, tremolo(hz(ch[2]) * 2, 7 * s.beat, 0.1), 0.3)
        s.add(st, timpani(hz('G1'), 0.26), 0.0)
    for p, f, l in school(SCHOOL_SONG, shift=-2): s.add(p * 3.5, oboe(f, l * 3.5 * s.beat * 0.92, 0.5), 0.05)
    timp_roll(s, 21, 7, hz('D2'), 0.06, 0.45)
    for b, ch in enumerate(prog):   # 5〜20：怒り
        st = 28 + b * 7
        for p, v in ((0, 0.5), (2, 0.28), (4, 0.36), (6, 0.24), (6.5, 0.22)): s.add(st + p, timpani(hz('G1') * (1 if p in (0, 4) else 1.5), v), 0.0)
        for i in range(7): s.add(st + i, spic(hz(ch[0]) * 2 * (2 if i in (2, 5) else 1), 0.32 if i in (0, 2, 4) else 0.22), -0.15)
        for i in range(14): s.add(st + i * 0.5, harpsichord(hz(ch[(1, 2, 3, 2)[i % 4]]) * 4, 0.1 if i % 2 == 0 else 0.07), 0.4)
        for p in (0, 4):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn) * 2, (3.6 if p == 0 else 2.6) * s.beat, 0.17), rng.uniform(-0.3, 0.3))
        s.add(st, cello(hz(ch[0]) * 2, 7 * s.beat, 0.26), -0.1); s.add(st, tremolo(hz(ch[3]) * 4, 7 * s.beat, 0.1), 0.3)
        if b % 2 == 0: s.add(st, church_bell(hz('G3'), 0.18), -0.3)
        if b % 4 == 0: s.add(st, cymbal(0.13), 0.0)
    for base, g in ((28, 1.0), (56, 0.9), (84, 1.1), (112, 1.15)):   # 学院の歌を短調にゆがめて叩きつける
        for p, f, l in school(SCHOOL_SONG, minor=True, shift=-2):
            s.add(base + p * 3.5, trombone(f / 2, l * 3.5 * s.beat * 0.9, 0.36 * g), 0.2); s.add(base + p * 3.5, horns(f / 2, l * 3.5 * s.beat * 0.95, 0.45 * g), -0.15)
        if base == 84:
            for p, f, l in school(SCHOOL_SONG, minor=True, shift=-2): s.add(base + p * 3.5, oboe(f, l * 3.5 * s.beat * 0.92, 0.22), 0.35)
    return s.render(0.34, 2.8)


@song('sketch_ch5_teacher_c')
def sketch_ch5_teacher_c():
    """C 怒りの鐘：速い3拍子（1小節を1つに数える。184）。警鐘のように城の鐘が毎小節鳴り、刻む弦とティンパニが激しく、トロンボーンとホルンが命を燃やすような大きな旋律、オーボエが高く嘆く（ニの短調）"""
    s = Song(184, 32, beats=3)
    prog = [('D2', 'A2', 'D3', 'F3'), ('D2', 'A2', 'D3', 'F3'), ('Bb1', 'F2', 'Bb2', 'D3'), ('Bb1', 'F2', 'Bb2', 'D3'),
            ('G1', 'D2', 'G2', 'Bb2'), ('G1', 'D2', 'G2', 'Bb2'), ('A1', 'E2', 'A2', 'C#3'), ('A1', 'E2', 'A2', 'C#3')] * 4
    for b, ch in enumerate(prog):
        st = b * 3
        s.add(st, timpani(hz('D2') if b % 2 == 0 else hz('A1'), 0.48 if b % 2 == 0 else 0.3), 0.0); s.add(st + 2, timpani(hz('A1'), 0.2), 0.0); s.add(st + 2.5, timpani(hz('A1'), 0.18), 0.0)
        for i in range(6): s.add(st + i * 0.5, spic(hz(ch[0]) * 2 * (2 if i in (2, 5) else 1), 0.32 if i == 0 else 0.22), -0.15)
        for i in range(6): s.add(st + i * 0.5, harpsichord(hz(ch[(1, 2, 3, 2, 3, 2)[i]]) * 4, 0.1), 0.4)
        for p in (1, 2):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn) * 2, 0.6 * s.beat, 0.15, 0.02), rng.uniform(-0.3, 0.3))
        s.add(st, church_bell(hz(('D4', 'A3')[b % 2]), 0.17), (-0.4, 0.4)[b % 2])   # 警鐘
        s.add(st, cello(hz(ch[0]) * 2, 3 * s.beat, 0.24), -0.1); s.add(st, tremolo(hz(ch[3]) * 4, 3 * s.beat, 0.1), 0.3)
        if b % 8 == 0: s.add(st, cymbal(0.13), 0.0)
    fire = [(0, 'A4', 6), (6, 'D5', 3), (9, 'F5', 3), (12, 'E5', 6), (18, 'D5', 3), (21, 'Bb4', 3), (24, 'D5', 6), (30, 'C#5', 3), (33, 'E5', 3), (36, 'A5', 12),
            (48, 'Bb5', 6), (54, 'A5', 3), (57, 'G5', 3), (60, 'F5', 6), (66, 'E5', 3), (69, 'D5', 3), (72, 'G5', 6), (78, 'F5', 3), (81, 'E5', 3), (84, 'E5', 6), (90, 'C#5', 6)]
    for p, nn, l in fire:
        s.add(p, trombone(hz(nn) / 2, l * s.beat * 0.9, 0.36), 0.2); s.add(p, horns(hz(nn) / 2, l * s.beat * 0.95, 0.42), -0.15)
    for p, f, l in school(SCHOOL_SONG, minor=True):   # 後半：オーボエが高く嘆く（学院の歌）
        s.add(48 + p * 6, oboe(f, l * 6 * s.beat * 0.92, 0.34), 0.35)
    return s.render(0.34, 2.8)


# ── 5章ステージ12のボス「教員」の試作 その2（2026-11-10 開発者の説明：月がモチーフのキャラクター。ヴァイオリンの音を使いたい）。
#    月の動機（昇って満ち、また降りて欠ける弧）と、学院の歌。ヴァイオリン＝悲しみ、トロンボーン＝怒り ──
def violin(f, dur, vel=0.4, att=0.06, vib=1.0):
    """ヴァイオリン（教員の独奏）：1本の弦を弓でこする、細く歌う音。指を置いた瞬間に少し下から音程が上がり、遅れて深い揺れ。
    胴の響き（290Hz・470Hz・1kHz・2.6kHz）を揺れに合わせて通るので、ただの波に聞こえない。弓の圧で音の途中が少しふくらむ。北の国のフィドル（4章）より細く澄んで、表情が大きい"""
    import make_se
    d = dur + 0.35
    n = n_of(d); t = np.arange(n) / SR
    rate = rng.uniform(5.6, 6.3) * (1 + 0.05 * np.sin(2 * np.pi * 0.9 * t + rng.uniform(0, 6.3)))
    depth = 0.0065 * vib * np.clip((t - 0.18) / 0.35, 0, 1)
    ff = f * (1 + depth * np.sin(2 * np.pi * np.cumsum(rate) / SR)) * (1 - 0.012 * np.exp(-t / 0.04))
    ph = 2 * np.pi * np.cumsum(ff) / SR
    out = np.zeros(n)
    for k in range(1, 40):
        if f * k > 7000: break
        fk = ff * k
        body = 0.35 + 1.0 * np.exp(-((fk - 290) / 90) ** 2) + 0.8 * np.exp(-((fk - 470) / 140) ** 2) + 0.9 * np.exp(-((fk - 1050) / 320) ** 2) + 0.45 * np.exp(-((fk - 2600) / 600) ** 2)
        out += body / k ** 0.95 * np.sin(k * ph + rng.uniform(0, 6.3))
    env = np.clip(t / att, 0, 1) ** 1.2 * np.clip((d - t) / 0.3, 0, 1) * (1 + 0.12 * np.sin(np.pi * np.clip(t / max(dur, 0.1), 0, 1)))
    bow = bp(pink(d), 1500, 6000) * 0.045 * (0.6 + 0.4 * np.exp(-t / 0.08))   # 弓の毛が弦をこする音
    return lp(make_se.tame((out * 0.22 + bow) * env, 10), 6500, 2) * vel


def moonglass(f, dur, vel=0.15):
    """月の光（グラスハーモニカ：濡れた指でガラスの器のふちをこする）：澄んで冷たく、ゆっくり揺れる音。2つの音がわずかにずれてうなる。高い倍音はほとんどない"""
    d = dur + 1.5
    n = n_of(d); t = np.arange(n) / SR
    out = np.zeros(n)
    for det in (-1.1, 1.3):
        out += np.sin(2 * np.pi * (f + det) * t + rng.uniform(0, 6.3)) + 0.18 * np.sin(2 * np.pi * (f * 2.003 + det) * t + rng.uniform(0, 6.3)) + 0.05 * np.sin(2 * np.pi * f * 3.01 * t)
    env = np.clip(t / 0.35, 0, 1) ** 2 * np.clip((d - t) / 1.4, 0, 1)
    rub = bp(pink(d), f * 0.95, f * 1.3) * 0.04
    return lp((out / 2 + rub) * env, 4000, 2) * vel


MOON = [(0, 'A4', 1), (1, 'E5', 1), (2, 'A5', 1), (3, 'B5', 1), (4, 'C6', 2), (6, 'B5', 1), (7, 'G5', 1),
        (8, 'A5', 3), (11, 'E5', 1), (12, 'F5', 2), (14, 'E5', 2)]   # 月の動機（イの短調・16拍）：昇って満ち、降りて欠ける


def moon(shift=0):
    return [(p, hz(nn) * 2 ** (shift / 12), l) for p, nn, l in MOON]


@song('sketch_ch5_teacher_d')
def sketch_ch5_teacher_d():
    """D 月下の誓い：始めは月の光（グラスハーモニカ）と、ゆっくり回るチェンバロの分散和音の中、ヴァイオリンが学院の歌を長調で静かに。
    やがて駆ける6拍子（12/8・8分＝288）で怒りが噴き出し、トロンボーンが月の動機を叩きつけ、ヴァイオリンがその上で学院の歌を短調で泣く。最後は2人で（ニの短調）"""
    s = Song(288, 16, beats=12)
    calm = [('D2', 'A2', 'D3', 'F#3'), ('B1', 'F#2', 'B2', 'D3'), ('G1', 'D2', 'G2', 'B2'), ('A1', 'E2', 'A2', 'C#3')]
    prog = [('D2', 'A2', 'D3', 'F3'), ('Bb1', 'F2', 'Bb2', 'D3'), ('G1', 'D2', 'G2', 'Bb2'), ('A1', 'E2', 'A2', 'C#3')] * 3
    for b, ch in enumerate(calm):   # 1〜4：月の下の静かな悲しみ
        st = b * 12
        for nn in ch[1:]: s.add(st, moonglass(hz(nn) * 4, 12 * s.beat, 0.13), rng.uniform(-0.4, 0.4))
        for i in range(12): s.add(st + i, harpsichord(hz(ch[1 + i % 3]) * (4 if i < 6 else 8), 0.1 if i % 3 == 0 else 0.07), 0.3 * (1 if (i // 3) % 2 else -1))
        s.add(st, cello(hz(ch[0]) * 2, 12 * s.beat, 0.24), -0.1)
        for nn in ch[1:]: s.add(st, horns(hz(nn), 12 * s.beat * 0.95, 0.14), rng.uniform(-0.3, 0.3))
        if b % 2 == 0: s.add(st, church_bell(hz('D4'), 0.2), -0.3)
    for p, f, l in school(SCHOOL_SONG): s.add(p * 6, violin(f, l * 6 * s.beat * 0.95, 0.44, att=0.12), 0.05)
    timp_roll(s, 38, 10, hz('A1'), 0.05, 0.42, rate=2)
    for b, ch in enumerate(prog):   # 5〜16：怒り
        st = 48 + b * 12
        for p, v in ((0, 0.48), (2, 0.2), (3, 0.32), (5, 0.24), (6, 0.42), (8, 0.2), (9, 0.32), (11, 0.28)): s.add(st + p, timpani(hz('D2') if p in (0, 6) else hz('A1'), v), 0.0)
        for i in range(12): s.add(st + i, spic(hz(ch[0]) * 2 * (2 if i % 3 == 2 else 1), 0.32 if i % 3 == 0 else 0.22), -0.15)
        for i in range(12): s.add(st + i, harpsichord(hz(ch[(1, 2, 3, 2)[i % 4]]) * (4 if i % 6 < 3 else 8) / 2, 0.11 if i % 3 == 0 else 0.07), 0.4 * (1 if i % 2 else -1))
        for p in (0, 6):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn) * 2, 5.5 * s.beat, 0.16), rng.uniform(-0.3, 0.3))
        s.add(st, cello(hz(ch[0]) * 2, 12 * s.beat, 0.26), -0.1); s.add(st, tremolo(hz(ch[3]) * 4, 12 * s.beat, 0.09), 0.3)
        s.add(st, moonglass(hz(ch[3]) * 8, 12 * s.beat, 0.05), -0.4)   # 月の光がうっすら残る
        if b % 2 == 0: s.add(st, church_bell(hz('D4'), 0.15), -0.3)
        if b % 4 == 0: s.add(st, cymbal(0.13), 0.0)
    for p, f, l in moon(-7):   # 5〜8：トロンボーンが月の動機を叩きつけ、ヴァイオリンが学院の歌（短調）で泣く
        s.add(48 + p * 3, trombone(f / 2, l * 3 * s.beat * 0.9, 0.36), 0.2); s.add(48 + p * 3, horns(f / 2, l * 3 * s.beat * 0.95, 0.4), -0.15)
    for p, f, l in school(SCHOOL_SONG, minor=True): s.add(48 + p * 6, violin(f, l * 6 * s.beat * 0.95, 0.3), 0.3)
    for p, f, l in moon(-7): s.add(96 + p * 3, violin(f * 2, l * 3 * s.beat * 0.95, 0.4), 0.1)   # 9〜12：ヴァイオリンが月の動機を高く
    for b in range(4):
        ch = prog[4 + b]; s.add(96 + b * 12, trombone(hz(ch[0]) * 2, 11 * s.beat, 0.3), 0.2); s.add(96 + b * 12, horns(hz(ch[1]) * 2, 11 * s.beat, 0.36), -0.15)
    for p, f, l in school(SCHOOL_SONG, minor=True):   # 13〜16：2人で学院の歌
        s.add(144 + p * 6, violin(f * 2, l * 6 * s.beat * 0.95, 0.36), 0.1)
        s.add(144 + p * 6, trombone(f / 2, l * 6 * s.beat * 0.9, 0.36), 0.2); s.add(144 + p * 6, horns(f / 2, l * 6 * s.beat * 0.95, 0.4), -0.15)
    s.add(180, cymbal(0.12, 12 * s.beat, swell=True), 0.0)
    return s.render(0.36, 3.0)


@song('sketch_ch5_teacher_e')
def sketch_ch5_teacher_e():
    """E 満ちて欠ける月：駆ける6拍子（6/8・8分＝300）。チェンバロの分散和音が4小節かけて高く昇り（満ちる月）、また降りる（欠ける月）。満月でグラスハーモニカの光とシンバル。
    ヴァイオリン（悲しみ）が月の動機を歌い、次にトロンボーン（怒り）が同じ動機を奪うように吹き、やがて2人で。最後は学院の歌（イの短調）"""
    s = Song(300, 32, beats=6)
    prog = [('A1', 'E2', 'A2', 'C3'), ('F1', 'C2', 'F2', 'A2'), ('D2', 'A2', 'D3', 'F3'), ('E2', 'B2', 'E3', 'G#3'),
            ('A1', 'E2', 'A2', 'C3'), ('G1', 'D2', 'G2', 'B2'), ('F1', 'C2', 'F2', 'A2'), ('E2', 'B2', 'E3', 'G#3')] * 4
    phase = [0, 1, 2, 3, 3, 2, 1, 0]   # 月の満ち欠け（分散和音の高さ）
    for b, ch in enumerate(prog):
        st = b * 6; ph_ = phase[b % 8]; mult = (2, 4, 4, 8)[ph_]
        for p, v in ((0, 0.46), (3, 0.3), (5, 0.2)): s.add(st + p, timpani(hz(ch[0]) * 2 if p == 0 else hz('E2'), v), 0.0)
        for i in range(6): s.add(st + i, spic(hz(ch[0]) * 2 * (2 if i % 3 == 2 else 1), 0.3 if i % 3 == 0 else 0.2), -0.15)
        for i in range(6): s.add(st + i, harpsichord(hz(ch[1 + i % 3]) * mult * (2 if i >= 3 and ph_ >= 2 else 1), 0.1 if i % 3 == 0 else 0.07), 0.35 * (1 if i % 2 else -1))
        for nn in ch[1:]: s.add(st, horns(hz(nn) * 2, 5.5 * s.beat, 0.15), rng.uniform(-0.3, 0.3))
        s.add(st, cello(hz(ch[0]) * 2, 6 * s.beat, 0.26), -0.1); s.add(st, tremolo(hz(ch[3]) * 4, 6 * s.beat, 0.08), 0.3)
        if b % 8 == 2: s.add(st, cymbal(0.12, 6 * s.beat, swell=True), 0.0)
        if b % 8 == 3:   # 満月
            for nn in ch[1:]: s.add(st, moonglass(hz(nn) * 4, 12 * s.beat, 0.12), rng.uniform(-0.4, 0.4))
            s.add(st, cymbal(0.11), 0.0)
        if b % 8 == 0: s.add(st, church_bell(hz('A3'), 0.18), -0.3)
    for p, f, l in moon(0): s.add(p * 3, violin(f, l * 3 * s.beat * 0.95, 0.5), 0.05)   # 1〜8：ヴァイオリンが月の動機
    for k in range(4): s.add(k * 12, trombone(hz(prog[k * 2][0]) * 2, 11 * s.beat, 0.22), 0.2)   # 低く怒りをためる
    for p, f, l in moon(0):   # 9〜16：トロンボーンが同じ動機を奪うように。ヴァイオリンは高く長い音で嘆く
        s.add(48 + p * 3, trombone(f / 4, l * 3 * s.beat * 0.9, 0.36), 0.2); s.add(48 + p * 3, horns(f / 4, l * 3 * s.beat * 0.95, 0.4), -0.15)
    for p, nn, l in [(0, 'E6', 12), (12, 'C6', 12), (24, 'D6', 12), (36, 'B5', 12)]: s.add(48 + p, violin(hz(nn), l * s.beat * 0.95, 0.24, att=0.3), 0.35)
    for p, f, l in moon(0):   # 17〜24：2人で
        s.add(96 + p * 3, violin(f, l * 3 * s.beat * 0.95, 0.38), 0.05)
        s.add(96 + p * 3, trombone(f / 4, l * 3 * s.beat * 0.9, 0.34), 0.2); s.add(96 + p * 3, horns(f / 4, l * 3 * s.beat * 0.95, 0.36), -0.15)
    for p, f, l in school(SCHOOL_SONG, minor=True, shift=-5):   # 25〜32：学院の歌（短調）
        s.add(144 + p * 6, violin(f * 2, l * 6 * s.beat * 0.95, 0.38), 0.1)
        s.add(144 + p * 6, trombone(f / 2, l * 6 * s.beat * 0.9, 0.34), 0.2); s.add(144 + p * 6, horns(f / 2, l * 6 * s.beat * 0.95, 0.38), -0.15)
    return s.render(0.36, 3.0)


@song('sketch_ch5_teacher_f')
def sketch_ch5_teacher_f():
    """F 紅い月：速い3拍子（180）。ヴァイオリンが休みなく駆け回り（月夜の死の舞のように）、グラスハーモニカが不気味にずれた和音（ロとヘ）でうっすら光る。
    トロンボーンが月の動機を怒りで吹き、後半はヴァイオリンが学院の歌を高く叫ぶ（ホの短調）"""
    s = Song(180, 32, beats=3)
    prog = [('E2', 'B2', 'E3', 'G3'), ('E2', 'B2', 'E3', 'G3'), ('C2', 'G2', 'C3', 'E3'), ('C2', 'G2', 'C3', 'E3'),
            ('A1', 'E2', 'A2', 'C3'), ('A1', 'E2', 'A2', 'C3'), ('B1', 'F#2', 'B2', 'D#3'), ('B1', 'F#2', 'B2', 'D#3')] * 4
    for b, ch in enumerate(prog):
        st = b * 3
        s.add(st, timpani(hz(ch[0]) * 2 if hz(ch[0]) < 70 else hz(ch[0]), 0.46), 0.0); s.add(st + 1.5, timpani(hz('B1'), 0.24), 0.0); s.add(st + 2.5, timpani(hz('B1'), 0.2), 0.0)
        for i in range(6): s.add(st + i * 0.5, spic(hz(ch[0]) * 2 * (2 if i in (2, 5) else 1), 0.3 if i == 0 else 0.2), -0.15)
        for p in (1, 2):
            for nn in ch[1:]: s.add(st + p, horns(hz(nn) * 2, 0.6 * s.beat, 0.14, 0.02), rng.uniform(-0.3, 0.3))
        s.add(st, cello(hz(ch[0]) * 2, 3 * s.beat, 0.24), -0.1)
        run = [ch[2], ch[3], ch[1], ch[3], ch[2], ch[3]]   # 休みなく駆けるヴァイオリン
        for i, nn in enumerate(run): s.add(st + i * 0.5, violin(hz(nn) * (8 if i == 2 else 4), 0.5 * s.beat * 0.9, (0.22 if b < 16 else 0.14) * (1.2 if i == 0 else 1), att=0.015, vib=0.3), -0.3)
        if b % 8 == 0:
            for nn in ('B5', 'F6'): s.add(st, moonglass(hz(nn), 24 * s.beat, 0.07), (-0.4, 0.4)[nn == 'F6'])   # 不気味な月の光
            s.add(st, church_bell(hz('E4'), 0.18), 0.3); s.add(st, cymbal(0.12), 0.0)
    for p, f, l in moon(-5):   # 1〜16：トロンボーンが月の動機を怒りで
        s.add(p * 3, trombone(f / 2, l * 3 * s.beat * 0.9, 0.36), 0.2); s.add(p * 3, horns(f / 2, l * 3 * s.beat * 0.95, 0.4), -0.15)
    for p, f, l in school(SCHOOL_SONG, minor=True, shift=2):   # 17〜32：ヴァイオリンが学院の歌を高く叫ぶ
        s.add(48 + p * 6, violin(f * 2, l * 6 * s.beat * 0.95, 0.38, att=0.08), 0.15)
    for b in range(16):
        ch = prog[16 + b]
        if b % 2 == 0: s.add(48 + b * 3, trombone(hz(ch[0]) * 2, 5.5 * s.beat, 0.3), 0.2); s.add(48 + b * 3, horns(hz(ch[1]) * 2, 5.5 * s.beat, 0.34), -0.15)
    return s.render(0.36, 3.0)


@song('sketch_ch5_violin')
def sketch_ch5_violin():
    """ヴァイオリンとグラスハーモニカの紹介：月の光（グラスハーモニカの和音）の上で、ヴァイオリンが月の動機をゆっくり歌い、次に速く駆ける（イの短調・4拍子・84）"""
    s = Song(84, 8)
    for b, ch in enumerate([('A3', 'C4', 'E4'), ('F3', 'A3', 'C4'), ('D3', 'F3', 'A3'), ('E3', 'G#3', 'B3')] * 2):
        for nn in ch: s.add(b * 4, moonglass(hz(nn) * 2, 4 * s.beat, 0.16), rng.uniform(-0.4, 0.4))
        s.add(b * 4, cello(hz(ch[0]) / 2, 4 * s.beat, 0.22), -0.1)
    for p, f, l in moon(0): s.add(p, violin(f, l * s.beat * 0.95, 0.5, att=0.1), 0.05)
    run = ['A4', 'C5', 'E5', 'A5', 'C6', 'B5', 'G#5', 'E5']
    for i in range(32): s.add(16 + i * 0.5, violin(hz(run[i % 8]), 0.45 * s.beat, 0.3, att=0.015, vib=0.3), -0.1)
    return s.render(0.4, 3.0)


# ── 5章ステージ12（月見の塔）のボス「教員」（2026-11-10 開発者が選んだ：案F 紅い月の壮大さに、案D 月下の誓いの怒りを合わせる）──
@song('bgm_boss_ch5_s12')
def bgm_boss_ch5_s12():
    """月下の最後の講義（教員）：速い3拍子（180・ホの短調・64小節）。ヴァイオリンが休みなく駆け、グラスハーモニカの月の光が不気味に光る（案F）。
    激しく刻むティンパニとチェンバロ、トロンボーンが月の動機を叩きつける（案D の怒り）。
    1〜8 登場：月の動機を叩きつける ／ 9〜16 ヴァイオリンが月の動機を高く ／ 17〜32 トロンボーンとホルンが月の動機を大きく ／
    33〜40 思い出（長調の学院の歌・心臓の鼓動）／ 41〜56 ヴァイオリンが学院の歌を短調で叫び、トロンボーンが共に ／ 57〜64 2人で月の動機（頂点）"""
    s = Song(180, 64, beats=3)
    base = [('E2', 'B2', 'E3', 'G3'), ('E2', 'B2', 'E3', 'G3'), ('C2', 'G2', 'C3', 'E3'), ('C2', 'G2', 'C3', 'E3'),
            ('A1', 'E2', 'A2', 'C3'), ('A1', 'E2', 'A2', 'C3'), ('B1', 'F#2', 'B2', 'D#3'), ('B1', 'F#2', 'B2', 'D#3')]
    memory = [('E2', 'B2', 'E3', 'G#3'), ('E2', 'B2', 'E3', 'G#3'), ('C#2', 'G#2', 'C#3', 'E3'), ('C#2', 'G#2', 'C#3', 'E3'),
              ('A1', 'E2', 'A2', 'C#3'), ('A1', 'E2', 'A2', 'C#3'), ('B1', 'F#2', 'B2', 'D#3'), ('B1', 'F#2', 'B2', 'D#3')]
    prog = base * 4 + memory + base * 3
    for b, ch in enumerate(prog):
        st = b * 3; mem = 32 <= b < 40
        root = hz(ch[0]) * (2 if hz(ch[0]) < 70 else 1)
        if mem:   # 思い出：心臓の鼓動だけ
            s.add(st, timpani(root, 0.34), 0.0); s.add(st + 0.5, timpani(root, 0.22), 0.0)
            for i in range(3): s.add(st + i, spic(hz(ch[0]) * 2, 0.2), -0.15)
            for nn in ch[1:]: s.add(st, horns(hz(nn) * 2, 3 * s.beat * 0.95, 0.17), rng.uniform(-0.3, 0.3))
            s.add(st, tremolo(hz(ch[3]) * 4, 3 * s.beat, 0.1), 0.3)
            if b % 2 == 0:
                for nn in ch[1:]: s.add(st, moonglass(hz(nn) * 4, 6 * s.beat, 0.1), rng.uniform(-0.4, 0.4))
        else:   # 怒り（案D の激しい刻み）
            for p, v in ((0, 0.48), (1, 0.24), (1.5, 0.3), (2, 0.26), (2.5, 0.22)): s.add(st + p, timpani(root if p in (0, 1.5) else hz('B1'), v), 0.0)
            for i in range(6): s.add(st + i * 0.5, spic(hz(ch[0]) * 2 * (2 if i in (2, 5) else 1), 0.3 if i == 0 else 0.2), -0.15)
            for i in range(6): s.add(st + i * 0.5, harpsichord(hz(ch[(1, 2, 3, 2, 3, 2)[i]]) * 4, 0.09 if i % 2 else 0.11), 0.4 * (1 if i % 2 else -1))
            for p in (1, 2):
                for nn in ch[1:]: s.add(st + p, horns(hz(nn) * 2, 0.6 * s.beat, 0.14, 0.02), rng.uniform(-0.3, 0.3))
            run = [ch[2], ch[3], ch[1], ch[3], ch[2], ch[3]]   # 休みなく駆けるヴァイオリン（案F）
            rv = 0.14 if 40 <= b < 56 else 0.2
            for i, nn in enumerate(run): s.add(st + i * 0.5, violin(hz(nn) * (8 if i == 2 else 4), 0.5 * s.beat * 0.9, rv * (1.2 if i == 0 else 1), att=0.015, vib=0.3), -0.3)
            if b % 2 == 0: s.add(st, church_bell(hz(('E4', 'B3')[b // 2 % 2]), 0.15), (-0.35, 0.35)[b // 2 % 2])
            if b % 8 == 0:
                for nn in ('B5', 'F6'): s.add(st, moonglass(hz(nn), 24 * s.beat, 0.07), (-0.4, 0.4)[nn == 'F6'])   # 不気味な月の光
                s.add(st, cymbal(0.13), 0.0)
        s.add(st, cello(hz(ch[0]) * 2, 3 * s.beat, 0.24), -0.1)
    timp_roll(s, 0, 1.5, hz('E2'), 0.2, 0.45)
    for p, f, l in moon(-5):   # 1〜8：登場。月の動機を叩きつける
        s.add(p * 1.5, trombone(f / 2, l * 1.5 * s.beat * 0.9, 0.38), 0.2); s.add(p * 1.5, horns(f / 2, l * 1.5 * s.beat * 0.95, 0.42), -0.15)
    for p, f, l in moon(-5): s.add(24 + p * 1.5, violin(f * 2, l * 1.5 * s.beat * 0.95, 0.4, att=0.04), 0.1)   # 9〜16：ヴァイオリンが高く
    for b in range(8):
        ch = prog[8 + b]
        if b % 2 == 0: s.add(24 + b * 3, trombone(hz(ch[0]) * 2, 5.5 * s.beat, 0.3), 0.2); s.add(24 + b * 3, horns(hz(ch[1]) * 2, 5.5 * s.beat, 0.34), -0.15)
    for p, f, l in moon(-5):   # 17〜32：トロンボーンとホルンが月の動機を大きく（案F の壮大さ）
        s.add(48 + p * 3, trombone(f / 2, l * 3 * s.beat * 0.9, 0.36), 0.2); s.add(48 + p * 3, horns(f / 2, l * 3 * s.beat * 0.95, 0.42), -0.15)
        s.add(48 + p * 3, horns(f, l * 3 * s.beat * 0.95, 0.2), 0.3)
    timp_roll(s, 93, 3, hz('B1'), 0.06, 0.32)
    for p, f, l in school(SCHOOL_SONG, shift=2): s.add(96 + p * 3, violin(f, l * 3 * s.beat * 0.95, 0.46, att=0.1), 0.05)   # 33〜40：思い出（長調）
    timp_roll(s, 117, 3, hz('B1'), 0.08, 0.45)
    for p, f, l in school(SCHOOL_SONG, minor=True, shift=2):   # 41〜56：ヴァイオリンが学院の歌を短調で叫び、トロンボーンが共に
        s.add(120 + p * 6, violin(f * 2, l * 6 * s.beat * 0.95, 0.38, att=0.08), 0.15)
        s.add(120 + p * 6, trombone(f / 2, l * 6 * s.beat * 0.9, 0.3), 0.2); s.add(120 + p * 6, horns(f / 2, l * 6 * s.beat * 0.95, 0.34), -0.15)
    for p, f, l in moon(-5):   # 57〜64：2人で月の動機（頂点）
        s.add(168 + p * 1.5, violin(f * 2, l * 1.5 * s.beat * 0.95, 0.38, att=0.04), 0.1)
        s.add(168 + p * 1.5, trombone(f / 2, l * 1.5 * s.beat * 0.9, 0.38), 0.2); s.add(168 + p * 1.5, horns(f / 2, l * 1.5 * s.beat * 0.95, 0.42), -0.15)
    s.add(180, cymbal(0.12, 12 * s.beat, swell=True), 0.0)
    return s.render(0.36, 3.0)


# ── 6章（商人の大陸）の楽器（2026-11-10）：海に面した商人の国。お金がすべてで、強い傭兵が多い。港 → 市場・倉庫 → 酒場 → 運河の街 → 裏通り・金庫 → 商会の屋敷。
#    1〜5章の主役の楽器は使わない。港と酒場のアコーディオン、運河のマンドリン、傭兵のギター、裏通りのクラリネット、交易の太鼓（ダルブッカ）、金貨の音 ──
def mandolin(f, vel=0.3):
    """マンドリン：金属の弦を2本ずつ組にして、硬い爪ではじく。明るく細い音で、すぐ減る。2本が少しずれてきらめく（リュートより鋭く、金属的）"""
    import make_se
    d = 1.4
    n = n_of(d); t = np.arange(n) / SR
    out = np.zeros(n)
    tau0 = 0.55 * (440 / f) ** 0.35
    for c in (-4, 4):
        det = 2 ** (c / 1200)
        for k in range(1, 20):
            fk = f * k * det * np.sqrt(1 + 0.0001 * k * k)
            if fk > 6000: break
            body = 1 + 0.6 * np.exp(-((fk - 500) / 200) ** 2)
            out += body * abs(np.sin(np.pi * k * 0.12)) / k ** 1.0 * np.sin(2 * np.pi * fk * t + rng.uniform(0, 6.3)) * np.exp(-t / (tau0 / (1 + 0.35 * (k - 1))))
    out *= np.clip(t / 0.001, 0, 1)
    pick = bp(noise(0.008), 1500, 5000) * np.exp(-np.arange(n_of(0.008)) / SR / 0.0015) * 0.15
    out[:len(pick)] += pick
    return lp(make_se.tame(out / 2, 17), 4200, 2) * vel * 0.5


def mando_trem(s, p, beats, f, vel=0.3, pan=0.0):
    """マンドリンのトレモロ（同じ音を速く往復ではじいて、伸ばした音にする）"""
    step = 0.075 / s.beat
    k = max(1, int(beats / step))
    for i in range(k): s.add(p + i * step, mandolin(f, vel * (1.0 if i % 2 == 0 else 0.8) * rng.uniform(0.9, 1.05)), pan)


def guitar(f, vel=0.3):
    """ギター（傭兵のギター）：ガット弦を指ではじく、太く温かい音。胴の響き（100Hz・200Hz あたり）で低く鳴る"""
    import make_se
    d = 2.2
    n = n_of(d); t = np.arange(n) / SR
    out = np.zeros(n)
    tau0 = 1.3 * (196 / f) ** 0.3
    for k in range(1, 18):
        fk = f * k * np.sqrt(1 + 0.00008 * k * k)
        if fk > 4500: break
        body = 1 + 0.8 * np.exp(-((fk - 105) / 40) ** 2) + 0.6 * np.exp(-((fk - 210) / 70) ** 2) + 0.3 * np.exp(-((fk - 450) / 150) ** 2)
        out += body * abs(np.sin(np.pi * k * 0.18)) / k ** 1.1 * np.sin(2 * np.pi * fk * t + rng.uniform(0, 6.3)) * np.exp(-t / (tau0 / (1 + 0.45 * (k - 1))))
    out *= np.clip(t / 0.002, 0, 1)
    return lp(make_se.tame(out, 8), 4000, 2) * vel * 0.6


def strum(s, p, notes, vel=0.3, down=True, pan=0.0, spread=0.014):
    """ギターをかき鳴らす（低い弦から順に少しずつずらす。up は高い方から）"""
    ns = list(notes) if down else list(notes)[::-1]
    for i, f in enumerate(ns): s.add(p + i * spread / s.beat, guitar(f, vel * (1 - 0.05 * i)), pan)


def accordion(f, dur, vel=0.3):
    """アコーディオン（港と酒場）：ふいごで鳴らす3枚の葉。1枚はまっすぐ、2枚はわざと少しずらして、ゆらゆら揺れる明るい音（ミュゼット）。蒸気オルガン（4章）より軽く、うなりが速い"""
    import make_se
    d = dur + 0.12
    n = n_of(d); t = np.arange(n) / SR
    out = np.zeros(n)
    for c in (0, 14, -12):
        ph = 2 * np.pi * f * 2 ** (c / 1200) * t + rng.uniform(0, 6.3)
        for k in range(1, 24):
            if f * k > 4500: break
            a = (1.0 if k % 2 else 0.6) / k ** 0.85
            out += a * np.sin(k * ph + rng.uniform(0, 6.3))
    env = np.clip(t / 0.03, 0, 1) * np.clip((d - t) / 0.08, 0, 1) * (1 + 0.08 * np.sin(2 * np.pi * 0.8 * t))
    hiss = bp(pink(d), 1000, 3000) * 0.02
    return lp(make_se.tame((out / 3 * 0.25 + hiss) * env, 12), 4500, 2) * vel


def clarinet(f, dur, vel=0.3):
    """クラリネット（裏通り）：木の筒で鳴る、奇数の倍音が強い太く暗い音。低い音はこもって怪しく、高い音はよく通る。揺れはほとんどない"""
    import make_se
    d = dur + 0.15
    n = n_of(d); t = np.arange(n) / SR
    ph = 2 * np.pi * np.cumsum(f * (1 + 0.0015 * np.sin(2 * np.pi * 4.8 * t))) / SR + rng.uniform(0, 6.3)
    out = np.zeros(n)
    for k in range(1, 20):
        if f * k > 4500: break
        a = (1.0 / k if k % 2 else 0.12 / k) * np.exp(-k * f / 3500)
        out += a * np.sin(k * ph + rng.uniform(0, 6.3))
    breath = bp(pink(d), f * 1.5, min(f * 5, 6000)) * 0.03
    env = np.clip(t / 0.04, 0, 1) * np.clip((d - t) / 0.12, 0, 1)
    return lp(make_se.tame((out * 0.5 + breath) * env, 12), 4000, 2) * vel


def darbuka(kind='doum', vel=0.3):
    """ダルブッカ（交易の太鼓。杯の形の太鼓）：doum は真ん中を叩く低い「ドゥム」、tek は縁の乾いた「テッ」、ka は反対の手の小さな「カ」"""
    import make_se
    if kind == 'doum':
        d = 0.5; n = n_of(d); t = np.arange(n) / SR
        f = 95 * (1 + 0.25 * np.exp(-t / 0.03))
        x = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.18) + 0.3 * np.sin(2 * np.pi * np.cumsum(f * 2.3) / SR) * np.exp(-t / 0.06)
        x[:n_of(0.01)] += lp(noise(0.01), 800, 2) * 0.3
    else:
        d = 0.15; n = n_of(d); t = np.arange(n) / SR
        r = 1.0 if kind == 'tek' else 0.8
        x = (np.sin(2 * np.pi * 620 * r * t) * 0.5 + np.sin(2 * np.pi * 1050 * r * t) * 0.3) * np.exp(-t / 0.035)
        x += bp(noise(d), 900, 3500) * np.exp(-t / 0.012) * 0.6
        x = make_se.tame(x, 12)
        if kind == 'ka': x *= 0.6
    x *= np.clip(t / 0.001, 0, 1)
    return lp(x, 5000, 2) / (np.abs(x).max() + 1e-9) * vel


def coins(vel=0.08, k=3):
    """金貨の音：何枚かの金貨が触れ合う「チャリッ」。耳に刺さらないよう、音程は低め・短め"""
    import make_se
    d = 0.35; n = n_of(d); t = np.arange(n) / SR
    out = np.zeros(n)
    for j in range(k):
        o = n_of(rng.uniform(0, 0.06))
        base = rng.uniform(1700, 2300)
        for r, a, tau in ((1.0, 1.0, 0.07), (1.47, 0.5, 0.05), (2.09, 0.25, 0.03)):
            seg = a * np.sin(2 * np.pi * base * r * t[:n - o]) * np.exp(-t[:n - o] / tau)
            out[o:] += seg * rng.uniform(0.6, 1.0)
    out = make_se.tame(out, 12)
    return lp(out, 5000, 2) / (np.abs(out).max() + 1e-9) * vel


def ch6_chord(names, mult=1):
    return [hz(nn) * mult for nn in names]


@song('sketch_ch6_instruments')
def sketch_ch6_instruments():
    """6章の楽器の紹介：マンドリン（トレモロ）→ アコーディオン → クラリネット → ギターとダルブッカ → 全部で速い踊り（ニの短調・132）"""
    s = Song(132, 14)
    prog = [('D3', 'F3', 'A3'), ('C3', 'E3', 'G3'), ('Bb2', 'D3', 'F3'), ('A2', 'C#3', 'E3')]
    mel = [(0, 'A4', 1), (1, 'D5', 1), (2, 'E5', 1), (3, 'F5', 1), (4, 'E5', 2), (6, 'D5', 1), (7, 'C#5', 1)]
    for p, nn, l in mel: mando_trem(s, p, l * 0.95, hz(nn), 0.46, 0.1)   # 1〜2 マンドリン
    for p, nn, l in mel: s.add(8 + p, accordion(hz(nn), l * s.beat * 0.92, 0.62), -0.1)   # 3〜4 アコーディオン
    for p, nn, l in mel: s.add(16 + p, clarinet(hz(nn) / 2, l * s.beat * 0.92, 0.62), 0.0)   # 5〜6 クラリネット（1オクターブ下）
    for b in range(2):   # 7〜8 ギターとダルブッカ
        ch = prog[b * 2]
        for q, dn in ((0, True), (1.5, True), (2, False), (3, True)): strum(s, 24 + b * 4 + q, ch6_chord(ch), 0.32, dn)
        for q, k in ((0, 'doum'), (1, 'tek'), (1.5, 'tek'), (2, 'doum'), (3, 'tek'), (3.5, 'ka')): s.add(24 + b * 4 + q, darbuka(k, 0.4 if k == 'doum' else 0.24), 0.15)
    s.add(31, coins(0.12), 0.3)
    for b in range(6):   # 9〜14 全部
        st = 32 + b * 4; ch = prog[b % 4]
        for q in range(8): s.add(st + q * 0.5, darbuka('doum' if q in (0, 3, 4) else ('tek' if q % 2 else 'ka'), 0.38 if q in (0, 3, 4) else 0.2), 0.15)
        for q, dn in ((0, True), (1, False), (1.5, True), (2, True), (3, False), (3.5, True)): strum(s, st + q, ch6_chord(ch), 0.24, dn, -0.3)
        s.add(st, accordion(hz(ch[0]), 3.8 * s.beat, 0.2), -0.2); s.add(st, accordion(hz(ch[2]), 3.8 * s.beat, 0.16), -0.2)
        s.add(st, pizz(hz(ch[0]) / 2, 0.5), 0.0); s.add(st + 2, pizz(hz(ch[2]) / 2, 0.4), 0.0)
        if b % 2 == 1: s.add(st + 3.5, coins(0.1), 0.35)
    for p, nn, l in mel * 1:
        mando_trem(s, 32 + p, l * 0.95, hz(nn) * 2, 0.26, 0.3); s.add(32 + p, clarinet(hz(nn), l * s.beat * 0.92, 0.26), -0.05)
    for p, nn, l in mel: s.add(40 + p, accordion(hz(nn), l * s.beat * 0.92, 0.32), 0.1); mando_trem(s, 40 + p, l * 0.95, hz(nn) * 2, 0.22, 0.3)
    return s.render(0.3, 2.2)


@song('sketch_ch6_port')
def sketch_ch6_port():
    """港の桟橋（見本）：揺れる6拍子（6/8・8分＝276）の船乗りの歌。アコーディオンの旋律、ギターのかき鳴らし、ダルブッカの低い「ドゥム」、波の音（ニの長調・ミクソリディア）"""
    s = Song(276, 12, beats=6)
    prog = [('D3', 'F#3', 'A3'), ('D3', 'F#3', 'A3'), ('C3', 'E3', 'G3'), ('D3', 'F#3', 'A3'), ('G2', 'B2', 'D3'), ('C3', 'E3', 'G3'), ('D3', 'F#3', 'A3'), ('A2', 'C#3', 'E3')]
    for b in range(12):
        st = b * 6; ch = prog[b % 8]
        strum(s, st, ch6_chord(ch), 0.3, True, -0.25); strum(s, st + 2, ch6_chord(ch), 0.18, False, -0.25); strum(s, st + 3, ch6_chord(ch), 0.26, True, -0.25); strum(s, st + 5, ch6_chord(ch), 0.18, False, -0.25)
        s.add(st, darbuka('doum', 0.42), 0.0); s.add(st + 3, darbuka('doum', 0.32), 0.0); s.add(st + 5, darbuka('tek', 0.16), 0.2)
        s.add(st, pizz(hz(ch[0]) / 2, 0.55), 0.0); s.add(st + 3, pizz(hz(ch[2]) / 2, 0.42), 0.0)
    mel = [(0, 'A4', 2), (2, 'D5', 1), (3, 'D5', 2), (5, 'E5', 1), (6, 'F#5', 3), (9, 'E5', 2), (11, 'D5', 1), (12, 'C5', 3), (15, 'D5', 2), (17, 'E5', 1), (18, 'D5', 6),
           (24, 'G5', 2), (26, 'F#5', 1), (27, 'E5', 3), (30, 'C5', 2), (32, 'D5', 1), (33, 'E5', 3), (36, 'F#5', 2), (38, 'E5', 1), (39, 'D5', 3), (42, 'C#5', 6)]
    for base in (0, 48):
        for p, nn, l in mel:
            if base + p >= 72: break
            s.add(base + p, accordion(hz(nn), l * s.beat * 0.92, 0.4), 0.1)
    for p, nn, l in mel[:11]: mando_trem(s, 48 + p, l * 0.95, hz(nn) * 2, 0.16, 0.35)
    s.add(0, waves(72 * s.beat, 0.1, 5.2), 0.0)
    return s.render(0.3, 2.2)


@song('sketch_ch6_market')
def sketch_ch6_market():
    """市場と倉庫（見本）：にぎやかな速い4拍子（152）。ダルブッカが「ドゥム・テッ・テッ・ドゥム・テッ」と刻み、マンドリンが交易の国の旋律（ホのフリギア・ドミナント＝ファとソ♯）、ギターが鋭くかき鳴らし、金貨がチャリッと"""
    s = Song(152, 12)
    prog = [('E3', 'G#3', 'B3'), ('E3', 'G#3', 'B3'), ('F3', 'A3', 'C4'), ('E3', 'G#3', 'B3'), ('D3', 'F3', 'A3'), ('C3', 'E3', 'G3'), ('F3', 'A3', 'C4'), ('E3', 'G#3', 'B3')]
    for b in range(12):
        st = b * 4; ch = prog[b % 8]
        for q, k in ((0, 'doum'), (1, 'tek'), (1.5, 'tek'), (2, 'doum'), (2.5, 'ka'), (3, 'tek'), (3.5, 'ka')): s.add(st + q, darbuka(k, 0.42 if k == 'doum' else 0.22), 0.15)
        for q, dn, v in ((0, True, 0.3), (0.75, False, 0.16), (1.5, True, 0.26), (2.5, True, 0.26), (3, False, 0.16), (3.5, True, 0.22)): strum(s, st + q, ch6_chord(ch), v, dn, -0.3, 0.008)
        s.add(st, pizz(hz(ch[0]) / 2, 0.55), 0.0); s.add(st + 1.5, pizz(hz(ch[0]) / 2, 0.4), 0.0); s.add(st + 2.5, pizz(hz(ch[2]) / 2, 0.4), 0.0)
        if b % 2 == 1: s.add(st + 3.5, coins(0.1), 0.35)
    mel = [(0, 'E5', 0.5), (0.5, 'F5', 0.5), (1, 'G#5', 1), (2, 'A5', 0.5), (2.5, 'G#5', 0.5), (3, 'F5', 1), (4, 'E5', 1.5), (5.5, 'D5', 0.5), (6, 'C5', 0.5), (6.5, 'D5', 0.5), (7, 'E5', 1),
           (8, 'F5', 0.5), (8.5, 'E5', 0.5), (9, 'F5', 0.5), (9.5, 'A5', 0.5), (10, 'G#5', 1), (11, 'F5', 0.5), (11.5, 'E5', 0.5), (12, 'D5', 1), (13, 'C5', 0.5), (13.5, 'B4', 0.5), (14, 'E5', 2)]
    for base in (0, 16, 32):
        for p, nn, l in mel:
            f = hz(nn) * (2 if base == 32 else 1)
            if l >= 1: mando_trem(s, base + p, l * 0.9, f, 0.3, 0.2)
            else: s.add(base + p, mandolin(f, 0.36), 0.2)
            if base == 16: s.add(base + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.24), -0.1)
            if base == 32: s.add(base + p, accordion(hz(nn), l * s.beat * 0.9, 0.24), -0.1)
    return s.render(0.28, 2.0)


@song('sketch_ch6_canal')
def sketch_ch6_canal():
    """運河の街（見本）：水に揺れる6拍子（6/8・8分＝228）の舟歌。ギターが分散和音で揺れ、マンドリンのトレモロが歌い、アコーディオンが和音を支える。傭兵の街らしく低い弦が少し不穏に（イの短調）"""
    s = Song(228, 12, beats=6)
    prog = [('A2', 'E3', 'A3', 'C4'), ('A2', 'E3', 'A3', 'C4'), ('D3', 'F3', 'A3', 'D4'), ('E2', 'B2', 'E3', 'G#3'), ('F2', 'C3', 'F3', 'A3'), ('D3', 'F3', 'A3', 'D4'), ('B2', 'F3', 'A3', 'D4'), ('E2', 'B2', 'E3', 'G#3')]
    for b in range(12):
        st = b * 6; ch = prog[b % 8]
        for i, j in enumerate((0, 1, 2, 3, 2, 1)): s.add(st + i, guitar(hz(ch[j]), 0.36 if i == 0 else 0.26), -0.25)
        s.add(st, accordion(hz(ch[1]), 5.8 * s.beat, 0.14), 0.25); s.add(st, accordion(hz(ch[3]), 5.8 * s.beat, 0.12), 0.25)
        s.add(st, darbuka('doum', 0.34), 0.0); s.add(st + 3, darbuka('ka', 0.16), 0.15); s.add(st + 5, darbuka('tek', 0.14), 0.15)
        s.add(st, tremolo(hz(ch[0]), 6 * s.beat, 0.12), -0.1)
    mel = [(0, 'E5', 3), (3, 'A5', 2), (5, 'G#5', 1), (6, 'A5', 3), (9, 'C6', 2), (11, 'B5', 1), (12, 'A5', 4), (16, 'F5', 2), (18, 'E5', 6),
           (24, 'F5', 3), (27, 'E5', 2), (29, 'D5', 1), (30, 'C5', 3), (33, 'D5', 2), (35, 'B4', 1), (36, 'C5', 3), (39, 'B4', 2), (41, 'A4', 1), (42, 'G#4', 6)]
    for p, nn, l in mel: mando_trem(s, p, l * 0.95, hz(nn), 0.28, 0.15)
    for p, nn, l in mel[:13]: s.add(48 + p, clarinet(hz(nn) / 2, l * s.beat * 0.92, 0.32), 0.0); mando_trem(s, 48 + p, l * 0.95, hz(nn), 0.2, 0.3)
    return s.render(0.34, 2.6)


@song('sketch_ch6_alley')
def sketch_ch6_alley():
    """裏通りと闇市（見本）：忍び足の4拍子（112）。はじく低い弦が歩き、クラリネットが低く怪しい旋律、ダルブッカは小さく、ときどき金貨の音。夜の広場や金庫の地下にも（ニの和声的短音階）"""
    s = Song(112, 10)
    walk = ['D2', 'F2', 'A2', 'C#3', 'D3', 'C#3', 'Bb2', 'A2', 'G2', 'Bb2', 'D3', 'E3', 'A2', 'C#3', 'E3', 'G3']
    for b in range(10):
        st = b * 4
        for q in range(4): s.add(st + q, pizz(hz(walk[(b * 4 + q) % 16]), 0.55 if q == 0 else 0.42), 0.0)
        s.add(st, darbuka('doum', 0.3), 0.1); s.add(st + 1.5, darbuka('ka', 0.14), 0.2); s.add(st + 2.75, darbuka('ka', 0.12), 0.2); s.add(st + 3, darbuka('tek', 0.16), 0.2)
        if b % 2 == 0: s.add(st + 2.5, coins(0.08, 2), (-0.4, 0.4)[b // 2 % 2])
        ch = [('D3', 'F3', 'A3'), ('Bb2', 'D3', 'F3'), ('G2', 'Bb2', 'D3'), ('A2', 'C#3', 'E3')][b % 4]
        s.add(st + 1, guitar(hz(ch[1]) * 2, 0.16), -0.3); s.add(st + 1.02, guitar(hz(ch[2]) * 2, 0.14), -0.3)
        s.add(st + 3, guitar(hz(ch[1]) * 2, 0.14), -0.3); s.add(st + 3.02, guitar(hz(ch[2]) * 2, 0.12), -0.3)
    mel = [(0, 'D4', 1.5), (1.5, 'E4', 0.5), (2, 'F4', 1), (3, 'G#4', 1), (4, 'A4', 3), (7, 'Bb4', 0.5), (7.5, 'A4', 0.5), (8, 'G#4', 1), (9, 'F4', 1), (10, 'E4', 1), (11, 'D4', 1), (12, 'C#4', 2), (14, 'E4', 2),
           (16, 'F4', 1.5), (17.5, 'G4', 0.5), (18, 'A4', 1), (19, 'C#5', 1), (20, 'D5', 2), (22, 'C#5', 0.5), (22.5, 'Bb4', 0.5), (23, 'A4', 1), (24, 'G4', 1), (25, 'F4', 1), (26, 'E4', 1), (27, 'C#4', 1), (28, 'D4', 4)]
    for p, nn, l in mel: s.add(4 + p, clarinet(hz(nn), l * s.beat * 0.85, 0.45), 0.05)
    for p, nn, l in mel[13:]: s.add(4 + p, accordion(hz(nn), l * s.beat * 0.85, 0.14), -0.2)
    return s.render(0.34, 2.4)


@song('sketch_ch6_mansion')
def sketch_ch6_mansion():
    """商会の屋敷（見本）：金の装飾の大広間の、きらびやかで張りつめた速い3拍子（168）。ギターとマンドリンが刻み、アコーディオンとクラリネットが豪華な旋律、金貨のきらめき。お金がすべての国の頂点（トの短調）"""
    s = Song(168, 16, beats=3)
    prog = [('G2', 'Bb2', 'D3', 'G3'), ('G2', 'Bb2', 'D3', 'G3'), ('Eb2', 'G2', 'Bb2', 'Eb3'), ('Eb2', 'G2', 'Bb2', 'Eb3'),
            ('C2', 'Eb2', 'G2', 'C3'), ('A1', 'C2', 'Eb2', 'F#2'), ('D2', 'F#2', 'A2', 'D3'), ('D2', 'F#2', 'A2', 'D3')]
    for b in range(16):
        st = b * 3; ch = prog[b % 8]
        s.add(st, pizz(hz(ch[0]), 0.55), 0.0); s.add(st, darbuka('doum', 0.34), 0.0)
        strum(s, st + 1, ch6_chord(ch[1:], 2), 0.2, True, -0.3, 0.006); strum(s, st + 2, ch6_chord(ch[1:], 2), 0.18, True, -0.3, 0.006)
        s.add(st + 1, darbuka('tek', 0.16), 0.15); s.add(st + 2, darbuka('tek', 0.14), 0.15); s.add(st + 2.5, darbuka('ka', 0.12), 0.15)
        for i in range(6): s.add(st + i * 0.5, mandolin(hz(ch[1 + i % 3]) * 4, 0.16 if i % 2 else 0.2), 0.35)
        if b % 4 == 0: s.add(st, coins(0.1, 5), -0.35)
        s.add(st, tremolo(hz(ch[3]) * 2, 3 * s.beat, 0.1), -0.1)
    mel = [(0, 'D5', 3), (3, 'G5', 2), (5, 'A5', 1), (6, 'Bb5', 3), (9, 'A5', 2), (11, 'G5', 1), (12, 'Eb5', 3), (15, 'F5', 2), (17, 'G5', 1), (18, 'F#5', 6),
           (24, 'G5', 2), (26, 'A5', 1), (27, 'Bb5', 2), (29, 'C6', 1), (30, 'D6', 3), (33, 'C6', 2), (35, 'Bb5', 1), (36, 'A5', 3), (39, 'G5', 2), (41, 'Eb5', 1), (42, 'D5', 6)]
    for p, nn, l in mel: s.add(p, accordion(hz(nn) / 2, l * s.beat * 0.92, 0.34), 0.1); s.add(p, clarinet(hz(nn) / 2, l * s.beat * 0.92, 0.24), -0.1)
    return s.render(0.34, 2.4)


# ── 6章ステージ1（港の桟橋）の試作：船の並ぶ板張りの桟橋。実力主義の傭兵（双剣）・港の番犬・かもめ。6章の始まり ──
@song('sketch_ch6_port_a')
def sketch_ch6_port_a():
    """A 出航の歌：揺れる6拍子（6/8・8分＝300）の船乗りの歌を、戦いの速さで。アコーディオンが力強く歌い、ギターのかき鳴らしとダルブッカが足を踏み鳴らすように。後半はマンドリンが重なる（ニのミクソリディア）"""
    s = Song(300, 16, beats=6)
    prog = [('D3', 'F#3', 'A3'), ('D3', 'F#3', 'A3'), ('C3', 'E3', 'G3'), ('D3', 'F#3', 'A3'), ('G2', 'B2', 'D3'), ('C3', 'E3', 'G3'), ('D3', 'F#3', 'A3'), ('A2', 'C#3', 'E3')]
    for b in range(16):
        st = b * 6; ch = prog[b % 8]
        for q, dn, v in ((0, True, 0.32), (2, False, 0.18), (3, True, 0.28), (4, False, 0.16), (5, False, 0.18)): strum(s, st + q, ch6_chord(ch), v, dn, -0.25, 0.01)
        for q, k, v in ((0, 'doum', 0.46), (2, 'tek', 0.18), (3, 'doum', 0.38), (4, 'ka', 0.14), (5, 'tek', 0.22)): s.add(st + q, darbuka(k, v), 0.05)
        s.add(st, pizz(hz(ch[0]) / 2, 0.6), 0.0); s.add(st + 3, pizz(hz(ch[2]) / 2, 0.46), 0.0)
        s.add(st, accordion(hz(ch[0]), 5.6 * s.beat, 0.12), -0.3)
        if b % 4 == 3: s.add(st + 5, coins(0.09), 0.35)
    mel = [(0, 'A4', 2), (2, 'D5', 1), (3, 'D5', 2), (5, 'E5', 1), (6, 'F#5', 3), (9, 'E5', 2), (11, 'D5', 1), (12, 'C5', 3), (15, 'D5', 2), (17, 'E5', 1), (18, 'D5', 6),
           (24, 'G5', 2), (26, 'F#5', 1), (27, 'E5', 3), (30, 'C5', 2), (32, 'D5', 1), (33, 'E5', 3), (36, 'F#5', 2), (38, 'E5', 1), (39, 'D5', 3), (42, 'C#5', 3), (45, 'E5', 3)]
    for base in (0, 48):
        for p, nn, l in mel: s.add(base + p, accordion(hz(nn), l * s.beat * 0.9, 0.42), 0.1)
    for p, nn, l in mel:   # 後半：マンドリンが上で
        if l >= 2: mando_trem(s, 48 + p, l * 0.9, hz(nn) * 2, 0.2, 0.35)
        else: s.add(48 + p, mandolin(hz(nn) * 2, 0.26), 0.35)
    s.add(0, waves(96 * s.beat, 0.07, 5.0), 0.0)
    return s.render(0.3, 2.2)


@song('sketch_ch6_port_b')
def sketch_ch6_port_b():
    """B 荒くれの桟橋：はねる速い4拍子（144）の水夫の踊り（付点のはずむ刻み）。実力主義の傭兵が肩で風を切るように、クラリネットとアコーディオンが同じ旋律を太く、ギターが鋭く刻む（イのドリア）"""
    s = Song(144, 16)
    prog = [('A2', 'C3', 'E3'), ('A2', 'C3', 'E3'), ('G2', 'B2', 'D3'), ('G2', 'B2', 'D3'), ('D3', 'F#3', 'A3'), ('A2', 'C3', 'E3'), ('G2', 'B2', 'D3'), ('E2', 'G#2', 'B2')]
    for b in range(16):
        st = b * 4; ch = prog[b % 8]
        for q, k, v in ((0, 'doum', 0.46), (0.75, 'ka', 0.14), (1, 'tek', 0.22), (1.5, 'doum', 0.34), (2, 'doum', 0.4), (2.75, 'ka', 0.14), (3, 'tek', 0.24), (3.5, 'tek', 0.16)): s.add(st + q, darbuka(k, v), 0.05)
        for q, dn, v in ((0, True, 0.3), (0.75, False, 0.14), (1, True, 0.22), (2, True, 0.3), (2.75, False, 0.14), (3, True, 0.22)): strum(s, st + q, ch6_chord(ch, 2), v, dn, -0.3, 0.007)
        for q, j in ((0, 0), (1, 2), (2, 0), (3, 1)): s.add(st + q, pizz(hz(ch[j]) / 2, 0.55 if q == 0 else 0.42), 0.0)
        if b % 2 == 1: s.add(st + 3.5, coins(0.09), 0.35)
    mel = [(0, 'E4', 0.75), (0.75, 'A4', 0.25), (1, 'A4', 0.5), (1.5, 'B4', 0.5), (2, 'C5', 0.75), (2.75, 'B4', 0.25), (3, 'A4', 1),
           (4, 'G4', 0.75), (4.75, 'A4', 0.25), (5, 'B4', 0.5), (5.5, 'D5', 0.5), (6, 'B4', 0.75), (6.75, 'A4', 0.25), (7, 'G4', 1),
           (8, 'F#4', 0.75), (8.75, 'A4', 0.25), (9, 'D5', 0.5), (9.5, 'E5', 0.5), (10, 'F#5', 0.75), (10.75, 'E5', 0.25), (11, 'C5', 1),
           (12, 'D5', 0.75), (12.75, 'C5', 0.25), (13, 'B4', 0.5), (13.5, 'A4', 0.5), (14, 'G#4', 1), (15, 'B4', 1)]
    for base in (0, 16, 32, 48):
        for p, nn, l in mel:
            f = hz(nn) * (2 if base == 48 else 1)
            s.add(base + p, clarinet(hz(nn), l * s.beat * 0.85, 0.36), 0.0)
            if base >= 16: s.add(base + p, accordion(f, l * s.beat * 0.85, 0.3 if base >= 32 else 0.22), 0.15)
            if base == 32: s.add(base + p, mandolin(hz(nn) * 2, 0.24), 0.35)
    return s.render(0.28, 2.0)


@song('sketch_ch6_port_c')
def sketch_ch6_port_c():
    """C 潮風と積み荷：駆ける速い6拍子（12/8・8分＝330）。ギターが休みなく分散和音で走り、マンドリンのトレモロが潮風のように旋律を歌い、アコーディオンが答える。波とかもめの港の明るさに、傭兵のいる緊張を少し（ロの短調→ニの長調）"""
    s = Song(330, 16, beats=12)
    prog = [('B2', 'F#3', 'B3', 'D4'), ('G2', 'D3', 'G3', 'B3'), ('D3', 'A3', 'D4', 'F#4'), ('A2', 'E3', 'A3', 'C#4'),
            ('B2', 'F#3', 'B3', 'D4'), ('E3', 'B3', 'E4', 'G4'), ('G2', 'D3', 'G3', 'B3'), ('F#2', 'C#3', 'F#3', 'A#3')]
    for b in range(16):
        st = b * 12; ch = prog[b % 8]
        for i in range(12): s.add(st + i, guitar(hz(ch[(0, 1, 2, 3, 2, 1)[i % 6]]), 0.3 if i % 3 == 0 else 0.22), -0.25)
        for q, k, v in ((0, 'doum', 0.44), (3, 'tek', 0.2), (5, 'ka', 0.14), (6, 'doum', 0.36), (8, 'tek', 0.16), (9, 'tek', 0.22), (11, 'ka', 0.14)): s.add(st + q, darbuka(k, v), 0.05)
        s.add(st, pizz(hz(ch[0]) / 2, 0.58), 0.0); s.add(st + 6, pizz(hz(ch[1]) / 2, 0.44), 0.0)
        s.add(st, tremolo(hz(ch[0]), 12 * s.beat, 0.1), -0.1)
        if b % 4 == 0: s.add(st + 11, coins(0.09), 0.35)
    mel = [(0, 'F#5', 6), (6, 'B5', 3), (9, 'A5', 3), (12, 'G5', 6), (18, 'F#5', 3), (21, 'E5', 3), (24, 'F#5', 6), (30, 'D5', 3), (33, 'E5', 3), (36, 'C#5', 12),
           (48, 'D5', 6), (54, 'F#5', 3), (57, 'B5', 3), (60, 'G5', 6), (66, 'E5', 3), (69, 'G5', 3), (72, 'B4', 6), (78, 'D5', 3), (81, 'G5', 3), (84, 'A#4', 6), (90, 'C#5', 6)]
    for base in (0, 96):
        for p, nn, l in mel: mando_trem(s, base + p, l * 0.92, hz(nn), 0.32, 0.15)
    ans = [(6, 'D5', 3), (9, 'C#5', 3), (18, 'B4', 3), (21, 'A4', 3), (30, 'B4', 3), (33, 'C#5', 3), (54, 'B4', 3), (57, 'D5', 3), (66, 'C#5', 3), (69, 'B4', 3), (78, 'G4', 3), (81, 'B4', 3)]
    for p, nn, l in ans: s.add(96 + p, accordion(hz(nn), l * s.beat * 0.9, 0.3), -0.15)
    for b in range(8): s.add(b * 12, accordion(hz(prog[b][2]), 11.5 * s.beat, 0.12), -0.3)
    s.add(0, waves(192 * s.beat, 0.06, 5.6), 0.0)
    return s.render(0.3, 2.2)


# ── 6章ステージ1（港の桟橋）の戦闘（2026-11-10 開発者が選んだ：案C 潮風と積み荷）──
PORT_PROG = [('B2', 'F#3', 'B3', 'D4'), ('G2', 'D3', 'G3', 'B3'), ('D3', 'A3', 'D4', 'F#4'), ('A2', 'E3', 'A3', 'C#4'),
             ('B2', 'F#3', 'B3', 'D4'), ('E3', 'B3', 'E4', 'G4'), ('G2', 'D3', 'G3', 'B3'), ('F#2', 'C#3', 'F#3', 'A#3')]
PORT_TRADE = [('D3', 'A3', 'D4', 'F#4'), ('A2', 'E3', 'A3', 'C#4'), ('G2', 'D3', 'G3', 'B3'), ('A2', 'E3', 'A3', 'C#4')]   # 交易の明るさ（ニの長調）
PORT_MEL = [(0, 'F#5', 6), (6, 'B5', 3), (9, 'A5', 3), (12, 'G5', 6), (18, 'F#5', 3), (21, 'E5', 3), (24, 'F#5', 6), (30, 'D5', 3), (33, 'E5', 3), (36, 'C#5', 12),
            (48, 'D5', 6), (54, 'F#5', 3), (57, 'B5', 3), (60, 'G5', 6), (66, 'E5', 3), (69, 'G5', 3), (72, 'B4', 6), (78, 'D5', 3), (81, 'G5', 3), (84, 'A#4', 6), (90, 'C#5', 6)]
PORT_ANS = [(6, 'D5', 3), (9, 'C#5', 3), (18, 'B4', 3), (21, 'A4', 3), (30, 'B4', 3), (33, 'C#5', 3), (54, 'B4', 3), (57, 'D5', 3), (66, 'C#5', 3), (69, 'B4', 3), (78, 'G4', 3), (81, 'B4', 3)]
PORT_SAIL = [(0, 'A4', 3), (3, 'D5', 3), (6, 'F#5', 4), (10, 'E5', 2), (12, 'E5', 6), (18, 'C#5', 3), (21, 'A4', 3),
             (24, 'B4', 3), (27, 'D5', 3), (30, 'G5', 4), (34, 'F#5', 2), (36, 'E5', 9), (45, 'C#5', 3)]   # 帆を上げる旋律（アコーディオン）


def port_bar(s, st, ch, drums=1.0):
    for i in range(12): s.add(st + i, guitar(hz(ch[(0, 1, 2, 3, 2, 1)[i % 6]]), 0.3 if i % 3 == 0 else 0.22), -0.25)
    for q, k, v in ((0, 'doum', 0.44), (3, 'tek', 0.2), (5, 'ka', 0.14), (6, 'doum', 0.36), (8, 'tek', 0.16), (9, 'tek', 0.22), (11, 'ka', 0.14)): s.add(st + q, darbuka(k, v * drums), 0.05)
    s.add(st, pizz(hz(ch[0]) / 2, 0.58), 0.0); s.add(st + 6, pizz(hz(ch[1]) / 2, 0.44), 0.0)
    s.add(st, tremolo(hz(ch[0]), 12 * s.beat, 0.1), -0.1)


@song('bgm_battle_ch6_port')
def bgm_battle_ch6_port():
    """潮風と積み荷（6章 港の桟橋）：駆ける速い6拍子（12/8・8分＝330・ロの短調→ニの長調・28小節）。ギターが休みなく分散和音で走り、マンドリンのトレモロが潮風のように歌い、アコーディオンが答える。波の音。
    1〜4 前奏（アコーディオンが低く帆を上げる旋律の頭）／ 5〜12 マンドリンの潮風の旋律 ／ 13〜16 交易の明るさ（ニの長調・アコーディオンが帆を上げる旋律、マンドリンが和音を）／ 17〜24 マンドリンとアコーディオンの掛け合い ／ 25〜28 頂点（マンドリンが高く、アコーディオンと一緒に）"""
    s = Song(330, 28, beats=12)
    plan = [PORT_PROG[k] for k in (0, 1, 2, 3)] + PORT_PROG + PORT_TRADE + PORT_PROG + [PORT_PROG[k] for k in (4, 5, 6, 7)]
    for b, ch in enumerate(plan):
        st = b * 12
        port_bar(s, st, ch, 0.8 if b < 4 else 1.0)
        if b % 4 == 0: s.add(st + 11, coins(0.09), 0.35)
        if b < 4 or 12 <= b < 16: s.add(st, accordion(hz(ch[2]), 11.5 * s.beat, 0.13), -0.3)
    for p, nn, l in PORT_SAIL[:7]: s.add(p, accordion(hz(nn) / 2, l * s.beat * 0.9, 0.4), -0.1)   # 1〜4：前奏
    for p, nn, l in PORT_SAIL[7:]: s.add(p, accordion(hz(nn) / 2, l * s.beat * 0.9, 0.4), -0.1)
    for p, nn, l in PORT_MEL: mando_trem(s, 48 + p, l * 0.92, hz(nn), 0.32, 0.15)   # 5〜12
    for p, nn, l in PORT_SAIL: s.add(144 + p, accordion(hz(nn), l * s.beat * 0.9, 0.42), 0.1)   # 13〜16：交易の明るさ
    for b in range(4):
        for i in range(4): mando_trem(s, 144 + b * 12 + i * 3, 2.7, hz(PORT_TRADE[b][(1, 2, 3, 2)[i]]) * 2, 0.14, 0.35)
    for p, nn, l in PORT_MEL: mando_trem(s, 192 + p, l * 0.92, hz(nn), 0.32, 0.15)   # 17〜24：掛け合い
    for p, nn, l in PORT_ANS: s.add(192 + p, accordion(hz(nn), l * s.beat * 0.9, 0.32), -0.15)
    for p, nn, l in PORT_MEL[10:]:   # 25〜28：頂点
        mando_trem(s, 288 + p - 48, l * 0.92, hz(nn) * 2, 0.24, 0.3)
        s.add(288 + p - 48, accordion(hz(nn), l * s.beat * 0.9, 0.36), -0.1)
    s.add(0, waves(336 * s.beat, 0.06, 5.6), 0.0)
    return s.render(0.3, 2.2)


# ── 6章ステージ2〜4（魚市場・倉庫街・傭兵の酒場）の試作＝6章の基本の曲 bgm_battle_ch6：屋台の並ぶ市場、密輸の木箱が並ぶ倉庫、樽と長机の酒場。実力主義と少数精鋭の傭兵の縄張り ──
@song('sketch_ch6_mkt_a')
def sketch_ch6_mkt_a():
    """A 金貨の市場：にぎやかな速い4拍子（156）。ダルブッカが市場の雑踏のように刻み、マンドリンが交易の国の旋律（ホのフリギア・ドミナント＝ファとソ♯）を駆け、ギターが鋭くかき鳴らし、金貨がチャリッと。後半はクラリネットとアコーディオンが重なる"""
    s = Song(156, 16)
    prog = [('E3', 'G#3', 'B3'), ('E3', 'G#3', 'B3'), ('F3', 'A3', 'C4'), ('E3', 'G#3', 'B3'), ('D3', 'F3', 'A3'), ('C3', 'E3', 'G3'), ('F3', 'A3', 'C4'), ('E3', 'G#3', 'B3')]
    for b in range(16):
        st = b * 4; ch = prog[b % 8]
        for q, k in ((0, 'doum'), (0.75, 'ka'), (1, 'tek'), (1.5, 'tek'), (2, 'doum'), (2.5, 'ka'), (3, 'tek'), (3.5, 'ka')): s.add(st + q, darbuka(k, 0.44 if k == 'doum' else 0.22), 0.15)
        for q, dn, v in ((0, True, 0.3), (0.75, False, 0.16), (1.5, True, 0.26), (2.5, True, 0.26), (3, False, 0.16), (3.5, True, 0.22)): strum(s, st + q, ch6_chord(ch), v, dn, -0.3, 0.008)
        s.add(st, pizz(hz(ch[0]) / 2, 0.58), 0.0); s.add(st + 1.5, pizz(hz(ch[0]) / 2, 0.42), 0.0); s.add(st + 2.5, pizz(hz(ch[2]) / 2, 0.42), 0.0)
        if b % 2 == 1: s.add(st + 3.5, coins(0.1), 0.35)
        s.add(st, accordion(hz(ch[0]), 3.8 * s.beat, 0.1), -0.3)
    mel = [(0, 'E5', 0.5), (0.5, 'F5', 0.5), (1, 'G#5', 1), (2, 'A5', 0.5), (2.5, 'G#5', 0.5), (3, 'F5', 1), (4, 'E5', 1.5), (5.5, 'D5', 0.5), (6, 'C5', 0.5), (6.5, 'D5', 0.5), (7, 'E5', 1),
           (8, 'F5', 0.5), (8.5, 'E5', 0.5), (9, 'F5', 0.5), (9.5, 'A5', 0.5), (10, 'G#5', 1), (11, 'F5', 0.5), (11.5, 'E5', 0.5), (12, 'D5', 1), (13, 'C5', 0.5), (13.5, 'B4', 0.5), (14, 'E5', 2)]
    for base in (0, 16, 32, 48):
        for p, nn, l in mel:
            f = hz(nn) * (2 if base == 48 else 1)
            if l >= 1: mando_trem(s, base + p, l * 0.9, f, 0.3, 0.2)
            else: s.add(base + p, mandolin(f, 0.36), 0.2)
            if base == 32: s.add(base + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.3), -0.1)
            if base == 48: s.add(base + p, accordion(hz(nn), l * s.beat * 0.9, 0.28), -0.1)
    for p, nn, l in [(0, 'B3', 4), (4, 'G#3', 4), (8, 'A3', 4), (12, 'G#3', 4)]: s.add(16 + p, clarinet(hz(nn), l * s.beat * 0.9, 0.28), -0.15)
    return s.render(0.28, 2.0)


@song('sketch_ch6_mkt_b')
def sketch_ch6_mkt_b():
    """B 傭兵の酒場：荒っぽい速い2拍子（1小節＝2拍・176）。アコーディオンとギターが「ズン・チャ」と跳ね、ダルブッカが机を叩くように。クラリネットとアコーディオンが酒場の歌を掛け合い、だんだん喧嘩のように速く細かく（ニの短調）"""
    s = Song(176, 32, beats=2)
    prog = [('D3', 'F3', 'A3'), ('D3', 'F3', 'A3'), ('A2', 'C#3', 'E3'), ('A2', 'C#3', 'E3'), ('G2', 'Bb2', 'D3'), ('D3', 'F3', 'A3'), ('A2', 'C#3', 'E3'), ('D3', 'F3', 'A3')]
    for b in range(32):
        st = b * 2; ch = prog[b % 8]
        s.add(st, pizz(hz(ch[0]) / 2 if b % 2 == 0 else hz(ch[2]) / 2, 0.6), 0.0)
        s.add(st, darbuka('doum', 0.44), 0.05); s.add(st + 1, darbuka('tek', 0.26), 0.1)
        if b >= 16: s.add(st + 0.5, darbuka('ka', 0.16), 0.1); s.add(st + 1.5, darbuka('ka', 0.18), 0.1)
        for q in (0.5, 1.5):
            strum(s, st + q, ch6_chord(ch, 2), 0.22, True, -0.3, 0.005)
            s.add(st + q, accordion(hz(ch[1]) * 2, 0.35 * s.beat, 0.12), 0.3); s.add(st + q, accordion(hz(ch[2]) * 2, 0.35 * s.beat, 0.1), 0.3)
        if b % 8 == 7: s.add(st + 1.5, coins(0.1), -0.35)
    song_ = [(0, 'A4', 0.5), (0.5, 'D5', 0.5), (1, 'D5', 0.5), (1.5, 'E5', 0.5), (2, 'F5', 1), (3, 'E5', 0.5), (3.5, 'D5', 0.5), (4, 'C#5', 0.5), (4.5, 'E5', 0.5), (5, 'A4', 1), (6, 'E5', 1.5), (7.5, 'C#5', 0.5),
             (8, 'Bb4', 0.5), (8.5, 'D5', 0.5), (9, 'G5', 1), (10, 'F5', 0.5), (10.5, 'E5', 0.5), (11, 'D5', 0.5), (11.5, 'F5', 0.5), (12, 'E5', 0.5), (12.5, 'D5', 0.5), (13, 'C#5', 0.5), (13.5, 'E5', 0.5), (14, 'D5', 2)]
    for p, nn, l in song_: s.add(p, clarinet(hz(nn), l * s.beat * 0.85, 0.34), -0.05)
    for p, nn, l in song_: s.add(16 + p, accordion(hz(nn), l * s.beat * 0.85, 0.36), 0.1)
    for p, nn, l in song_:   # 喧嘩のように：2人が交互に細かく
        s.add(32 + p, (clarinet if int(p) % 2 == 0 else accordion)(hz(nn), l * s.beat * 0.85, 0.4 if int(p) % 2 == 0 else 0.34), (-0.15, 0.15)[int(p) % 2])
    for p, nn, l in song_:
        s.add(48 + p, clarinet(hz(nn), l * s.beat * 0.85, 0.32), -0.1); s.add(48 + p, accordion(hz(nn), l * s.beat * 0.85, 0.3), 0.1)
        if l <= 0.5: s.add(48 + p, mandolin(hz(nn) * 2, 0.24), 0.35)
        else: mando_trem(s, 48 + p, l * 0.9, hz(nn) * 2, 0.2, 0.35)
    return s.render(0.3, 2.0)


@song('sketch_ch6_mkt_c')
def sketch_ch6_mkt_c():
    """C 密輸の倉庫：張りつめた7拍子（2・2・3。8分＝320）。クラリネットが低く同じ音型を回し、ダルブッカとはじく低い弦が忍び寄るように刻み、アコーディオンが鋭く突き、マンドリンのトレモロが不安に。後半は傭兵が躍り出るように全員で（イの和声的短音階）"""
    s = Song(320, 24, beats=7)
    prog = [('A2', 'C3', 'E3'), ('A2', 'C3', 'E3'), ('F2', 'A2', 'C3'), ('E2', 'G#2', 'B2'), ('A2', 'C3', 'E3'), ('D3', 'F3', 'A3'), ('Bb2', 'D3', 'F3'), ('E2', 'G#2', 'B2')]
    riff = ['A3', 'E4', 'A3', 'F4', 'A3', 'G#4', 'E4']
    for b in range(24):
        st = b * 7; ch = prog[b % 8]; full = b >= 8
        for q, k, v in ((0, 'doum', 0.44), (2, 'tek', 0.24), (4, 'doum', 0.36), (5, 'ka', 0.14), (6, 'tek', 0.22)): s.add(st + q, darbuka(k, v), 0.1)
        if full:
            for q in (1, 3): s.add(st + q, darbuka('ka', 0.14), 0.1)
        s.add(st, pizz(hz(ch[0]) / 2, 0.58), 0.0); s.add(st + 4, pizz(hz(ch[0]) / 2, 0.44), 0.0)
        shift = hz(ch[0]) / hz('A2')
        for i, nn in enumerate(riff): s.add(st + i, clarinet(hz(nn) * shift, 0.9 * s.beat, (0.24 if i in (0, 2, 4) else 0.18) * (1.0 if full else 1.4)), -0.15)
        for q in (0, 4): strum(s, st + q, ch6_chord(ch, 2), 0.26 if full else 0.18, True, 0.3, 0.006); s.add(st + q, accordion(hz(ch[2]) * 2, 0.5 * s.beat, 0.16), 0.3)
        if b % 4 == 3: s.add(st + 6, coins(0.09), -0.35)
        s.add(st, tremolo(hz(ch[0]), 7 * s.beat, 0.09), -0.1)
    for b in range(8): mando_trem(s, b * 7, 6.6, hz(prog[b][2]) * 4, 0.12, 0.35)
    mel = [(0, 'E5', 2), (2, 'F5', 2), (4, 'G#5', 3), (7, 'A5', 4), (11, 'G#5', 1), (12, 'F5', 2), (14, 'E5', 4), (18, 'D5', 1), (19, 'C5', 2), (21, 'D5', 3), (24, 'B4', 4),
           (28, 'C5', 2), (30, 'E5', 2), (32, 'A5', 3), (35, 'C6', 4), (39, 'B5', 1), (40, 'A5', 2), (42, 'D6', 4), (46, 'C6', 1), (47, 'Bb5', 2), (49, 'A5', 3), (52, 'G#5', 4)]
    for p, nn, l in mel: s.add(56 + p, accordion(hz(nn), l * s.beat * 0.9, 0.38), 0.1)
    for p, nn, l in mel:
        mando_trem(s, 112 + p, l * 0.9, hz(nn), 0.28, 0.25); s.add(112 + p, accordion(hz(nn) / 2, l * s.beat * 0.9, 0.3), -0.05)
    return s.render(0.3, 2.2)


# ── 6章の基本の曲（ステージ2〜4 魚市場・倉庫街・傭兵の酒場）の戦闘（2026-11-10 開発者が選んだ：案A 金貨の市場）──
MKT_PROG = [('E3', 'G#3', 'B3'), ('E3', 'G#3', 'B3'), ('F3', 'A3', 'C4'), ('E3', 'G#3', 'B3'), ('D3', 'F3', 'A3'), ('C3', 'E3', 'G3'), ('F3', 'A3', 'C4'), ('E3', 'G#3', 'B3')]
MKT_HAGGLE = [('A2', 'C3', 'E3'), ('A2', 'C3', 'E3'), ('D3', 'F3', 'A3'), ('E3', 'G#3', 'B3'), ('F3', 'A3', 'C4'), ('D3', 'F3', 'A3'), ('E3', 'G#3', 'B3'), ('E3', 'G#3', 'B3')]   # 値切り合い（イの和声的短音階）
MKT_MEL = [(0, 'E5', 0.5), (0.5, 'F5', 0.5), (1, 'G#5', 1), (2, 'A5', 0.5), (2.5, 'G#5', 0.5), (3, 'F5', 1), (4, 'E5', 1.5), (5.5, 'D5', 0.5), (6, 'C5', 0.5), (6.5, 'D5', 0.5), (7, 'E5', 1),
           (8, 'F5', 0.5), (8.5, 'E5', 0.5), (9, 'F5', 0.5), (9.5, 'A5', 0.5), (10, 'G#5', 1), (11, 'F5', 0.5), (11.5, 'E5', 0.5), (12, 'D5', 1), (13, 'C5', 0.5), (13.5, 'B4', 0.5), (14, 'E5', 2)]
MKT_CALL = [(0, 'A4', 0.5), (0.5, 'B4', 0.5), (1, 'C5', 1), (4, 'B4', 0.5), (4.5, 'C5', 0.5), (5, 'D5', 1), (8, 'D5', 0.5), (8.5, 'E5', 0.5), (9, 'F5', 1), (12, 'E5', 1), (13, 'G#4', 1),
            (16, 'C5', 0.5), (16.5, 'D5', 0.5), (17, 'E5', 1), (20, 'D5', 0.5), (20.5, 'E5', 0.5), (21, 'F5', 1)]   # 売り手（クラリネット）
MKT_ANSWER = [(2, 'E5', 0.5), (2.5, 'D5', 0.5), (3, 'C5', 1), (6, 'C5', 0.5), (6.5, 'B4', 0.5), (7, 'A4', 1), (10, 'A5', 0.5), (10.5, 'G#5', 0.5), (11, 'F5', 1), (14, 'B4', 1), (15, 'E5', 1),
              (18, 'F5', 0.5), (18.5, 'E5', 0.5), (19, 'C5', 1), (22, 'E5', 0.5), (22.5, 'D5', 0.5), (23, 'A4', 1)]   # 買い手（アコーディオン）
MKT_DEAL = [(24, 'B4', 1), (25, 'C5', 1), (26, 'D5', 1), (27, 'F5', 1), (28, 'E5', 4)]   # 話がまとまる（2人一緒に）


def mkt_bar(s, st, ch, drums=1.0, gtr=1.0):
    for q, k in ((0, 'doum'), (0.75, 'ka'), (1, 'tek'), (1.5, 'tek'), (2, 'doum'), (2.5, 'ka'), (3, 'tek'), (3.5, 'ka')): s.add(st + q, darbuka(k, (0.44 if k == 'doum' else 0.22) * drums), 0.15)
    for q, dn, v in ((0, True, 0.3), (0.75, False, 0.16), (1.5, True, 0.26), (2.5, True, 0.26), (3, False, 0.16), (3.5, True, 0.22)): strum(s, st + q, ch6_chord(ch), v * gtr, dn, -0.3, 0.008)
    s.add(st, pizz(hz(ch[0]) / 2, 0.58), 0.0); s.add(st + 1.5, pizz(hz(ch[0]) / 2, 0.42), 0.0); s.add(st + 2.5, pizz(hz(ch[2]) / 2, 0.42), 0.0)
    s.add(st, accordion(hz(ch[0]), 3.8 * s.beat, 0.1), -0.3)


def mkt_mel(s, base, mult=1, vel=0.3, pan=0.2):
    for p, nn, l in MKT_MEL:
        if l >= 1: mando_trem(s, base + p, l * 0.9, hz(nn) * mult, vel, pan)
        else: s.add(base + p, mandolin(hz(nn) * mult, vel * 1.2), pan)


@song('bgm_battle_ch6')
def bgm_battle_ch6():
    """金貨の市場（6章の基本の曲 ステージ2〜4 魚市場・倉庫街・傭兵の酒場）：にぎやかな速い4拍子（156・40小節）。ダルブッカが市場の雑踏のように刻み、ギターが鋭くかき鳴らし、金貨がチャリッと。マンドリンが交易の国の旋律（ホのフリギア・ドミナント）を駆ける。
    1〜4 前奏（クラリネットが低く呼び込み）／ 5〜12 マンドリンの旋律 ／ 13〜20 値切り合い（イの短調。売り手のクラリネットと買い手のアコーディオンが掛け合い、最後は話がまとまって一緒に）／ 21〜28 旋律が戻り、クラリネットが下で重なる ／ 29〜32 太鼓が畳みかけ、マンドリンが和音を駆け上がる ／ 33〜40 頂点（マンドリンが高く、アコーディオンと一緒に）"""
    s = Song(156, 40)
    plan = [MKT_PROG[k] for k in (0, 1, 2, 3)] + MKT_PROG + MKT_HAGGLE + MKT_PROG + [MKT_PROG[k] for k in (0, 2, 0, 2)] + MKT_PROG
    for b, ch in enumerate(plan):
        st = b * 4
        mkt_bar(s, st, ch, 0.85 if b < 4 else 1.0, 1.15 if 28 <= b < 32 else 1.0)
        if b % 2 == 1: s.add(st + 3.5, coins(0.1), 0.35)
        if 28 <= b < 32:   # 畳みかける太鼓と駆け上がる和音
            for q in (0.25, 1.25, 2.25, 3.25): s.add(st + q, darbuka('ka', 0.12 + 0.03 * (b - 28)), -0.15)
            for i in range(4): mando_trem(s, st + i, 0.9, hz(ch[i % 3]) * (2 if i < 3 else 4), 0.2 + 0.02 * (b - 28), 0.3)
    for p, nn, l in [(0, 'B3', 4), (4, 'G#3', 4), (8, 'A3', 4), (12, 'G#3', 2), (14, 'B3', 2)]: s.add(p, clarinet(hz(nn), l * s.beat * 0.9, 0.42), -0.15)   # 1〜4
    for p, nn, l in [(0, 'E4', 8), (8, 'F4', 4), (12, 'E4', 4)]: s.add(p, accordion(hz(nn), l * s.beat * 0.9, 0.16), 0.25)
    mkt_mel(s, 16); mkt_mel(s, 32)   # 5〜12
    for p, nn, l in MKT_CALL: s.add(48 + p, clarinet(hz(nn), l * s.beat * 0.85, 0.44), -0.2)   # 13〜20
    for p, nn, l in MKT_ANSWER: s.add(48 + p, accordion(hz(nn), l * s.beat * 0.85, 0.4), 0.2)
    for p, nn, l in MKT_DEAL:
        s.add(48 + p, clarinet(hz(nn), l * s.beat * 0.9, 0.36), -0.2); s.add(48 + p, accordion(hz(nn), l * s.beat * 0.9, 0.32), 0.2)
        mando_trem(s, 48 + p, l * 0.9, hz(nn) * 2, 0.18, 0.35)
    for base in (80, 96):   # 21〜28
        mkt_mel(s, base)
        for p, nn, l in MKT_MEL: s.add(base + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.28), -0.1)
    for p, nn, l in [(0, 'E4', 4), (4, 'F4', 4), (8, 'G#4', 4), (12, 'A4', 2), (14, 'B4', 2)]: s.add(112 + p, accordion(hz(nn), l * s.beat * 0.9, 0.3), -0.1)   # 29〜32
    for base in (128, 144):   # 33〜40：頂点
        mkt_mel(s, base, 2, 0.24, 0.3)
        for p, nn, l in MKT_MEL: s.add(base + p, accordion(hz(nn), l * s.beat * 0.9, 0.3), -0.1)
    return s.render(0.28, 2.0)

# ── 6章ステージ5〜6（運河の街・両替商の通り）の試作：水路と石橋の街、両替商と金貸しの通り。正義の団員と鼓手・少数精鋭の魔法剣士・懐を狙う隠密の団員 ──
@song('sketch_ch6_canal_a')
def sketch_ch6_canal_a():
    """A 石橋の舟歌：水に揺れる6拍子（6/8・8分＝252）の舟歌を戦いの速さで。ギターが分散和音で揺れ、マンドリンのトレモロが歌い、後半はクラリネットが下で、アコーディオンが答える（イの短調）"""
    s = Song(252, 16, beats=6)
    prog = [('A2', 'E3', 'A3', 'C4'), ('A2', 'E3', 'A3', 'C4'), ('D3', 'F3', 'A3', 'D4'), ('E2', 'B2', 'E3', 'G#3'), ('F2', 'C3', 'F3', 'A3'), ('D3', 'F3', 'A3', 'D4'), ('B2', 'F3', 'A3', 'D4'), ('E2', 'B2', 'E3', 'G#3')]
    for b in range(16):
        st = b * 6; ch = prog[b % 8]
        for i, j in enumerate((0, 1, 2, 3, 2, 1)): s.add(st + i, guitar(hz(ch[j]), 0.34 if i in (0, 3) else 0.24), -0.25)
        s.add(st, darbuka('doum', 0.42), 0.0); s.add(st + 2, darbuka('ka', 0.14), 0.15); s.add(st + 3, darbuka('tek', 0.24), 0.15); s.add(st + 5, darbuka('ka', 0.16), 0.15)
        if b >= 8: s.add(st + 4, darbuka('ka', 0.12), 0.15); s.add(st + 4.5, darbuka('ka', 0.1), 0.15)
        s.add(st, pizz(hz(ch[0]) / 2, 0.58), 0.0); s.add(st + 3, pizz(hz(ch[1]) / 2, 0.44), 0.0)
        s.add(st, tremolo(hz(ch[0]), 6 * s.beat, 0.12), -0.1)
        s.add(st, accordion(hz(ch[3]), 5.8 * s.beat, 0.11), 0.3)
        if b % 4 == 3: s.add(st + 5, coins(0.08), 0.35)
    mel = [(0, 'E5', 3), (3, 'A5', 2), (5, 'G#5', 1), (6, 'A5', 3), (9, 'C6', 2), (11, 'B5', 1), (12, 'A5', 4), (16, 'F5', 2), (18, 'E5', 6),
           (24, 'F5', 3), (27, 'E5', 2), (29, 'D5', 1), (30, 'C5', 3), (33, 'D5', 2), (35, 'B4', 1), (36, 'C5', 3), (39, 'B4', 2), (41, 'A4', 1), (42, 'G#4', 6)]
    for base in (0, 48):
        for p, nn, l in mel: mando_trem(s, base + p, l * 0.95, hz(nn), 0.3, 0.15)
    for p, nn, l in mel: s.add(48 + p, clarinet(hz(nn) / 2, l * s.beat * 0.92, 0.22), -0.1)
    for p, nn, l in [(3, 'C5', 3), (9, 'E5', 3), (16, 'D5', 2), (21, 'B4', 3), (27, 'A4', 3), (33, 'F4', 3), (39, 'E4', 3), (45, 'B4', 3)]: s.add(48 + p, accordion(hz(nn), l * s.beat * 0.9, 0.22), 0.25)
    return s.render(0.34, 2.6)


@song('sketch_ch6_canal_b')
def sketch_ch6_canal_b():
    """B 正義の鼓手：石橋を渡る行進の4拍子（132）。正義の傭兵団が鼓手を先頭に進むように、ダルブッカが小太鼓のように連打し、ギターが歯切れよく刻む。アコーディオンが誇り高い短調の旋律、後半はマンドリンのトレモロが上で（トの短調）"""
    s = Song(132, 16)
    prog = [('G2', 'Bb2', 'D3'), ('G2', 'Bb2', 'D3'), ('Eb3', 'G3', 'Bb3'), ('F3', 'A3', 'C4'), ('G2', 'Bb2', 'D3'), ('C3', 'Eb3', 'G3'), ('D3', 'F#3', 'A3'), ('D3', 'F#3', 'A3')]
    for b in range(16):
        st = b * 4; ch = prog[b % 8]
        for q, k, v in ((0, 'doum', 0.46), (1, 'tek', 0.26), (1.5, 'ka', 0.14), (1.75, 'ka', 0.16), (2, 'doum', 0.38), (3, 'tek', 0.26), (3.5, 'ka', 0.16)): s.add(st + q, darbuka(k, v), 0.05)
        if b % 4 == 3:
            for i in range(8): s.add(st + 2 + i * 0.25, darbuka('ka', 0.1 + 0.015 * i), -0.1)
        for q in range(4): strum(s, st + q, ch6_chord(ch, 2), 0.26 if q % 2 == 0 else 0.2, True, -0.3, 0.005)
        s.add(st, pizz(hz(ch[0]) / 2, 0.6), 0.0); s.add(st + 2, pizz(hz(ch[2]) / 2, 0.46), 0.0)
        s.add(st, tremolo(hz(ch[0]), 4 * s.beat, 0.1), -0.1)
        if b % 4 == 1: s.add(st + 3.5, coins(0.08), 0.35)
    mel = [(0, 'D5', 1.5), (1.5, 'G5', 0.5), (2, 'G5', 1), (3, 'A5', 1), (4, 'Bb5', 1.5), (5.5, 'A5', 0.5), (6, 'G5', 1), (7, 'F5', 1), (8, 'Eb5', 1.5), (9.5, 'F5', 0.5), (10, 'G5', 1), (11, 'Eb5', 1), (12, 'F5', 3), (15, 'D5', 1),
           (16, 'G5', 1.5), (17.5, 'F5', 0.5), (18, 'Eb5', 1), (19, 'D5', 1), (20, 'C5', 1.5), (21.5, 'D5', 0.5), (22, 'Eb5', 1), (23, 'G5', 1), (24, 'F#5', 2), (26, 'A5', 1), (27, 'F#5', 1), (28, 'D5', 4)]
    for base in (0, 32):
        for p, nn, l in mel: s.add(base + p, accordion(hz(nn), l * s.beat * 0.88, 0.42 if base == 0 else 0.34), 0.1)
    for p, nn, l in mel:
        if l >= 1: mando_trem(s, 32 + p, l * 0.9, hz(nn) * 2, 0.2, 0.35)
        else: s.add(32 + p, mandolin(hz(nn) * 2, 0.24), 0.35)
        s.add(32 + p, clarinet(hz(nn) / 2, l * s.beat * 0.88, 0.26), -0.15)
    return s.render(0.3, 2.2)


@song('sketch_ch6_canal_c')
def sketch_ch6_canal_c():
    """C 両替商の天秤：かたむく5拍子（3＋2・150）。両替商が金貨を天秤に載せるように、クラリネットとマンドリンが1小節ずつ値を言い合い、ときどき金貨がチャリッと。懐を狙う隠密の団員のすばしこさも（ニの短調）"""
    s = Song(150, 12, beats=5)
    prog = [('D3', 'F3', 'A3'), ('D3', 'F3', 'A3'), ('G2', 'Bb2', 'D3'), ('A2', 'C#3', 'E3')]
    for b in range(12):
        st = b * 5; ch = prog[b % 4]
        for q, k, v in ((0, 'doum', 0.44), (1, 'ka', 0.14), (2, 'tek', 0.24), (3, 'doum', 0.38), (4, 'tek', 0.22), (4.5, 'ka', 0.14)): s.add(st + q, darbuka(k, v), 0.05)
        if b >= 4: s.add(st + 1.5, darbuka('ka', 0.12), 0.1); s.add(st + 3.5, darbuka('ka', 0.12), 0.1)
        for q, v in ((0, 0.28), (1.5, 0.16), (3, 0.26), (4, 0.16)): strum(s, st + q, ch6_chord(ch), v, q in (0, 3), -0.3, 0.007)
        s.add(st, pizz(hz(ch[0]) / 2, 0.6), 0.0); s.add(st + 3, pizz(hz(ch[2]) / 2, 0.46), 0.0)
        if b % 2 == 1: s.add(st + 4.5, coins(0.1), (-0.35, 0.35)[b // 2 % 2])
        if b >= 4: s.add(st, accordion(hz(ch[1]) * 2, 4.8 * s.beat, 0.12), 0.3)
    clar = [(0, 'D5', 0.5), (0.5, 'E5', 0.5), (1, 'F5', 1), (2, 'A5', 1), (3, 'G5', 0.5), (3.5, 'F5', 0.5), (4, 'E5', 1),
            (10, 'G5', 0.5), (10.5, 'A5', 0.5), (11, 'Bb5', 1), (12, 'A5', 1), (13, 'G5', 0.5), (13.5, 'F5', 0.5), (14, 'E5', 1)]
    mand = [(5, 'F5', 0.5), (5.5, 'E5', 0.5), (6, 'D5', 1), (7, 'A4', 1), (8, 'C#5', 0.5), (8.5, 'D5', 0.5), (9, 'E5', 1),
            (15, 'C#5', 0.5), (15.5, 'E5', 0.5), (16, 'A5', 1), (17, 'G5', 0.5), (17.5, 'F5', 0.5), (18, 'E5', 2)]
    for k, base in enumerate((0, 20, 40)):
        for p, nn, l in clar:
            s.add(base + p, clarinet(hz(nn) / (1 if k < 2 else 2), l * s.beat * 0.85, 0.42 if k < 2 else 0.32), -0.2)
            if k == 2: s.add(base + p, accordion(hz(nn), l * s.beat * 0.85, 0.3), 0.1)
        for p, nn, l in mand:
            if l >= 1: mando_trem(s, base + p, l * 0.9, hz(nn) * (1 if k < 2 else 2), 0.3 if k < 2 else 0.24, 0.25)
            else: s.add(base + p, mandolin(hz(nn) * (1 if k < 2 else 2), 0.36 if k < 2 else 0.3), 0.25)
            if k == 2: s.add(base + p, clarinet(hz(nn) / 2, l * s.beat * 0.85, 0.28), -0.2)
    return s.render(0.3, 2.2)

# ── 6章ステージ5〜6（運河の街・両替商の通り）の戦闘（2026-11-10 開発者が選んだ：案C 両替商の天秤）──
CANAL_PROG = [('D3', 'F3', 'A3'), ('D3', 'F3', 'A3'), ('G2', 'Bb2', 'D3'), ('A2', 'C#3', 'E3')]
CANAL_TRADE = [('Bb2', 'D3', 'F3'), ('F2', 'A2', 'C3'), ('G2', 'Bb2', 'D3'), ('A2', 'C#3', 'E3')]   # 取引がまとまる明るさ
CANAL_CLAR = [(0, 'D5', 0.5), (0.5, 'E5', 0.5), (1, 'F5', 1), (2, 'A5', 1), (3, 'G5', 0.5), (3.5, 'F5', 0.5), (4, 'E5', 1),
              (10, 'G5', 0.5), (10.5, 'A5', 0.5), (11, 'Bb5', 1), (12, 'A5', 1), (13, 'G5', 0.5), (13.5, 'F5', 0.5), (14, 'E5', 1)]
CANAL_MAND = [(5, 'F5', 0.5), (5.5, 'E5', 0.5), (6, 'D5', 1), (7, 'A4', 1), (8, 'C#5', 0.5), (8.5, 'D5', 0.5), (9, 'E5', 1),
              (15, 'C#5', 0.5), (15.5, 'E5', 0.5), (16, 'A5', 1), (17, 'G5', 0.5), (17.5, 'F5', 0.5), (18, 'E5', 2)]
CANAL_DEAL = [(0, 'D5', 1.5), (1.5, 'F5', 1.5), (3, 'Bb5', 2), (5, 'A5', 1.5), (6.5, 'G5', 0.5), (7, 'F5', 1.5), (8.5, 'E5', 0.5), (9, 'F5', 1),
              (10, 'G5', 1.5), (11.5, 'Bb5', 1.5), (13, 'A5', 1), (14, 'G5', 1)]
CANAL_DEAL_END = ([(15, 'E5', 1.5), (16.5, 'C#5', 1.5), (18, 'E5', 2)], [(15, 'A5', 1.5), (16.5, 'G5', 0.5), (17, 'F5', 0.5), (17.5, 'E5', 0.5), (18, 'C#5', 2)])
CANAL_RUN = [['D5', 'E5', 'F5', 'A5', 'G5', 'F5', 'E5', 'C#5', 'D5', 'A4'], ['D5', 'F5', 'A5', 'D6', 'C#6', 'A5', 'F5', 'E5', 'D5', 'C#5'],
             ['G4', 'A4', 'Bb4', 'D5', 'C5', 'Bb4', 'A4', 'G4', 'F4', 'E4'], ['E5', 'C#5', 'A4', 'C#5', 'E5', 'G5', 'F5', 'E5', 'D5', 'C#5']]   # 懐を狙う隠密のすばしこさ


def canal_bar(s, st, ch, busy=False, pad=False):
    for q, k, v in ((0, 'doum', 0.44), (1, 'ka', 0.14), (2, 'tek', 0.24), (3, 'doum', 0.38), (4, 'tek', 0.22), (4.5, 'ka', 0.14)): s.add(st + q, darbuka(k, v), 0.05)
    if busy: s.add(st + 1.5, darbuka('ka', 0.12), 0.1); s.add(st + 3.5, darbuka('ka', 0.12), 0.1)
    for q, v in ((0, 0.28), (1.5, 0.16), (3, 0.26), (4, 0.16)): strum(s, st + q, ch6_chord(ch), v, q in (0, 3), -0.3, 0.007)
    s.add(st, pizz(hz(ch[0]) / 2, 0.6), 0.0); s.add(st + 3, pizz(hz(ch[2]) / 2, 0.46), 0.0)
    if pad: s.add(st, accordion(hz(ch[1]) * 2, 4.8 * s.beat, 0.12), 0.3)


def canal_haggle(s, base, high=False):
    m = 2 if high else 1
    for p, nn, l in CANAL_CLAR:
        s.add(base + p, clarinet(hz(nn) / m, l * s.beat * 0.85, 0.32 if high else 0.42), -0.2)
        if high: s.add(base + p, accordion(hz(nn), l * s.beat * 0.85, 0.3), 0.1)
    for p, nn, l in CANAL_MAND:
        if l >= 1: mando_trem(s, base + p, l * 0.9, hz(nn) * m, 0.24 if high else 0.3, 0.25)
        else: s.add(base + p, mandolin(hz(nn) * m, 0.3 if high else 0.36), 0.25)
        if high: s.add(base + p, clarinet(hz(nn) / 2, l * s.beat * 0.85, 0.28), -0.2)


@song('bgm_battle_ch6_canal')
def bgm_battle_ch6_canal():
    """両替商の天秤（6章 運河の街・両替商の通り）：かたむく5拍子（3＋2・150・ニの短調・32小節）。両替商が金貨を天秤に載せるように、クラリネットとマンドリンが1小節ずつ値を言い合い、ときどき金貨がチャリッと。
    1〜4 前奏（クラリネットが低く、マンドリンが和音をふるわせる）／ 5〜12 値の言い合い（2回目はアコーディオンが支える）／ 13〜20 取引がまとまる明るさ（変ロ長調寄り。アコーディオン、続いてマンドリン）／ 21〜24 懐を狙う隠密のすばしこさ（クラリネットが細かく駆け回る）／ 25〜32 頂点（言い合いが高く、全員で）"""
    s = Song(150, 32, beats=5)
    plan = CANAL_PROG + CANAL_PROG * 2 + CANAL_TRADE * 2 + CANAL_PROG + CANAL_PROG * 2
    for b, ch in enumerate(plan):
        st = b * 5
        canal_bar(s, st, ch, busy=b >= 4, pad=8 <= b < 12 or 16 <= b < 20 or b >= 24)
        if b % 2 == 1: s.add(st + 4.5, coins(0.1), (-0.35, 0.35)[b // 2 % 2])
    for k, (nn, l) in enumerate([('D4', 5), ('A3', 5), ('Bb3', 5), ('C#4', 5)]):   # 1〜4：前奏
        s.add(k * 5, clarinet(hz(nn), l * s.beat * 0.9, 0.44), -0.2)
        mando_trem(s, k * 5, 4.6, hz(CANAL_PROG[k][2]) * 4, 0.16, 0.3)
    canal_haggle(s, 20); canal_haggle(s, 40)   # 5〜12
    for base, end in ((60, 0), (80, 1)):   # 13〜20：取引がまとまる
        for p, nn, l in CANAL_DEAL + CANAL_DEAL_END[end]:
            if base == 60: s.add(base + p, accordion(hz(nn), l * s.beat * 0.88, 0.56), 0.1)
            else: mando_trem(s, base + p, l * 0.9, hz(nn), 0.38, 0.25); s.add(base + p, accordion(hz(nn) / 2, l * s.beat * 0.88, 0.4), -0.1)
    for b in range(8):   # 取引の和音をマンドリンが刻む
        for i in range(5): mando_trem(s, 60 + b * 5 + i, 0.9, hz(CANAL_TRADE[b % 4][(1, 2, 1, 2, 0)[i]]) * 2, 0.14, -0.35)
    for b in range(4):   # 21〜24：隠密のすばしこさ
        for i, nn in enumerate(CANAL_RUN[b]):
            s.add(100 + b * 5 + i * 0.5, clarinet(hz(nn), 0.4 * s.beat, 0.36 if i % 2 == 0 else 0.3), -0.2)
            if i % 2 == 1: s.add(100 + b * 5 + i * 0.5, darbuka('ka', 0.1), 0.2)
        for q in (1, 2.5, 4): s.add(100 + b * 5 + q, mandolin(hz(CANAL_PROG[b][1]) * 4, 0.26), 0.3)
    canal_haggle(s, 120, True); canal_haggle(s, 140, True)   # 25〜32：頂点
    return s.render(0.3, 2.2)

# ── 6章ステージ7〜9（金庫の地下・裁きの広場・闇市）の試作：地下の金庫室、絞首台のある夜の広場、灯りの暗い裏通りの市。正義の金庫番・4つの団の団員が混ざる ──
@song('sketch_ch6_alley_a')
def sketch_ch6_alley_a():
    """A 金庫破り：忍び足の4拍子（120）。はじく低い弦が忍び足で歩き、金庫の錠を回すようにダルブッカが小さく刻み、クラリネットが低く怪しい旋律。後半はアコーディオンが旋律を取り、マンドリンが高く不安にふるえる（ニの和声的短音階）"""
    s = Song(120, 16)
    walk = ['D2', 'F2', 'A2', 'C#3', 'D3', 'C#3', 'Bb2', 'A2', 'G2', 'Bb2', 'D3', 'E3', 'A2', 'C#3', 'E3', 'G3']
    chs = [('D3', 'F3', 'A3'), ('Bb2', 'D3', 'F3'), ('G2', 'Bb2', 'D3'), ('A2', 'C#3', 'E3')]
    for b in range(16):
        st = b * 4; ch = chs[b % 4]
        for q in range(4): s.add(st + q, pizz(hz(walk[(b * 4 + q) % 16]), 0.6 if q == 0 else 0.46), 0.0)
        s.add(st, darbuka('doum', 0.36), 0.1); s.add(st + 1.5, darbuka('ka', 0.16), 0.2); s.add(st + 2.75, darbuka('ka', 0.14), 0.2); s.add(st + 3, darbuka('tek', 0.2), 0.2)
        for i in range(8): s.add(st + i * 0.5, darbuka('ka', 0.06 if i % 2 else 0.08), -0.35)   # 錠を回す音
        for q in (1, 3): strum(s, st + q, ch6_chord(ch, 2), 0.18, True, -0.3, 0.004)
        if b % 2 == 0: s.add(st + 2.5, coins(0.08, 2), (-0.4, 0.4)[b // 2 % 2])
        s.add(st, tremolo(hz(ch[0]), 4 * s.beat, 0.1), -0.1)
    mel = [(0, 'D4', 1.5), (1.5, 'E4', 0.5), (2, 'F4', 1), (3, 'A4', 1), (4, 'G#4', 2), (6, 'A4', 2), (8, 'Bb4', 1.5), (9.5, 'A4', 0.5), (10, 'G4', 1), (11, 'F4', 1), (12, 'E4', 3), (15, 'A3', 1),
           (16, 'D4', 1.5), (17.5, 'F4', 0.5), (18, 'A4', 1), (19, 'D5', 1), (20, 'C#5', 2), (22, 'Bb4', 2), (24, 'A4', 1.5), (25.5, 'G4', 0.5), (26, 'F4', 1), (27, 'E4', 1), (28, 'D4', 4)]
    for p, nn, l in mel: s.add(p, clarinet(hz(nn), l * s.beat * 0.88, 0.4), -0.15)
    for p, nn, l in mel:
        s.add(32 + p, accordion(hz(nn) * 2, l * s.beat * 0.88, 0.46), 0.1); s.add(32 + p, clarinet(hz(nn), l * s.beat * 0.88, 0.36), -0.15)
    for k, nn in enumerate(['A5', 'Bb5', 'G5', 'C#6', 'A5', 'Bb5', 'E5', 'F5']): mando_trem(s, 32 + k * 4, 3.6, hz(nn), 0.12, 0.35)
    return s.render(0.34, 2.6)


@song('sketch_ch6_alley_b')
def sketch_ch6_alley_b():
    """B 闇市の灯り：暗いタンゴの4拍子（126・ハバネラの刻み）。灯りの暗い市で金と命が取り引きされるように、アコーディオンが情熱的で怪しい旋律、はじく低い弦とアコーディオンの和音が「ダン・ダダ・ダン」と刻む。後半はクラリネットが重なり、金貨が鳴る（ホの和声的短音階）"""
    s = Song(126, 16)
    prog = [('E2', 'G2', 'B2'), ('E2', 'G2', 'B2'), ('A2', 'C3', 'E3'), ('B2', 'D#3', 'F#3'), ('E2', 'G2', 'B2'), ('C3', 'E3', 'G3'), ('F#2', 'A2', 'C3'), ('B2', 'D#3', 'F#3')]
    for b in range(16):
        st = b * 4; ch = prog[b % 8]
        for q, v in ((0, 0.62), (1.5, 0.44), (2, 0.52), (3, 0.44)):
            s.add(st + q, pizz(hz(ch[0 if q != 3 else 2]) / 2, v), 0.0)
            s.add(st + q, accordion(hz(ch[1]) * 2, 0.3 * s.beat, 0.14), 0.3); s.add(st + q, accordion(hz(ch[2]) * 2, 0.3 * s.beat, 0.12), 0.3)
        for q, k, v in ((0, 'doum', 0.42), (1.5, 'tek', 0.2), (2, 'doum', 0.3), (3, 'tek', 0.22), (3.5, 'ka', 0.14)): s.add(st + q, darbuka(k, v), 0.1)
        for q in (0, 2): strum(s, st + q, ch6_chord(ch, 2), 0.2, True, -0.3, 0.012)
        if b % 4 == 3: s.add(st + 3.5, coins(0.09), -0.35)
    mel = [(0, 'B4', 1.5), (1.5, 'C5', 0.5), (2, 'B4', 1), (3, 'G4', 1), (4, 'E4', 2), (6, 'F#4', 0.5), (6.5, 'G4', 0.5), (7, 'A4', 1),
           (8, 'C5', 1.5), (9.5, 'B4', 0.5), (10, 'A4', 1), (11, 'G4', 1), (12, 'F#4', 2), (14, 'D#4', 1), (15, 'F#4', 1),
           (16, 'B4', 1.5), (17.5, 'C5', 0.5), (18, 'D#5', 1), (19, 'E5', 1), (20, 'G5', 2), (22, 'F#5', 1), (23, 'E5', 1),
           (24, 'C5', 1.5), (25.5, 'B4', 0.5), (26, 'A4', 1), (27, 'F#4', 1), (28, 'D#4', 2), (30, 'B3', 1), (31, 'D#4', 1)]
    for p, nn, l in mel: s.add(p, accordion(hz(nn), l * s.beat * 0.9, 0.46), 0.1)
    for p, nn, l in mel:
        s.add(32 + p, accordion(hz(nn), l * s.beat * 0.9, 0.36), 0.1); s.add(32 + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.32), -0.15)
        if l >= 2: mando_trem(s, 32 + p, l * 0.9, hz(nn) * 2, 0.16, 0.35)
    return s.render(0.32, 2.4)


@song('sketch_ch6_alley_c')
def sketch_ch6_alley_c():
    """C 裏通りの乱戦：追い詰める速い4拍子（144）。4つの団の団員が入り乱れるように、マンドリンが低く同じ音型を8分で回し、ダルブッカがせき立て、アコーディオンが鋭く突く。クラリネットとアコーディオンが重なって走る旋律（トの和声的短音階）"""
    s = Song(144, 16)
    prog = [('G2', 'Bb2', 'D3'), ('G2', 'Bb2', 'D3'), ('Eb3', 'G3', 'Bb3'), ('D3', 'F#3', 'A3'), ('C3', 'Eb3', 'G3'), ('G2', 'Bb2', 'D3'), ('D3', 'F#3', 'A3'), ('D3', 'F#3', 'A3')]
    ost = ['G4', 'A4', 'Bb4', 'A4', 'G4', 'F#4', 'G4', 'D4']
    for b in range(16):
        st = b * 4; ch = prog[b % 8]; shift = hz(ch[0]) / hz('G2')
        if shift > 1.4: shift /= 2
        for i, nn in enumerate(ost): s.add(st + i * 0.5, mandolin(hz(nn) * shift, 0.3 if i % 2 == 0 else 0.22), 0.3)
        for q, k, v in ((0, 'doum', 0.46), (0.5, 'ka', 0.14), (1, 'tek', 0.24), (1.5, 'ka', 0.14), (2, 'doum', 0.4), (2.5, 'doum', 0.3), (3, 'tek', 0.26), (3.5, 'ka', 0.16), (3.75, 'ka', 0.14)): s.add(st + q, darbuka(k, v), 0.05)
        for q in (0.5, 1.5, 2.5, 3.5): strum(s, st + q, ch6_chord(ch, 2), 0.18, True, -0.3, 0.004)
        for q in (0, 2.5): s.add(st + q, accordion(hz(ch[1]) * 2, 0.4 * s.beat, 0.18), -0.1); s.add(st + q, accordion(hz(ch[2]) * 2, 0.4 * s.beat, 0.16), -0.1)
        s.add(st, pizz(hz(ch[0]) / 2, 0.6), 0.0); s.add(st + 2.5, pizz(hz(ch[0]) / 2, 0.46), 0.0)
        s.add(st, tremolo(hz(ch[0]), 4 * s.beat, 0.12), -0.1)
        if b % 4 == 2: s.add(st + 3.5, coins(0.09), 0.4)
    mel = [(0, 'G5', 1), (1, 'D5', 1), (2, 'Eb5', 1.5), (3.5, 'D5', 0.5), (4, 'C5', 1), (5, 'Bb4', 1), (6, 'A4', 2),
           (8, 'Bb4', 1), (9, 'C5', 1), (10, 'D5', 1.5), (11.5, 'Eb5', 0.5), (12, 'F#5', 2), (14, 'D5', 2),
           (16, 'G5', 1), (17, 'A5', 1), (18, 'Bb5', 1.5), (19.5, 'A5', 0.5), (20, 'G5', 1), (21, 'F#5', 1), (22, 'Eb5', 2),
           (24, 'D5', 1), (25, 'C5', 1), (26, 'Bb4', 1), (27, 'A4', 1), (28, 'G4', 2), (30, 'F#4', 2)]
    for p, nn, l in mel: s.add(16 + p, clarinet(hz(nn) / 2, l * s.beat * 0.88, 0.42), -0.15); s.add(16 + p, accordion(hz(nn), l * s.beat * 0.88, 0.32), 0.1)
    for p, nn, l in mel[:13]:
        mando_trem(s, 48 + p, l * 0.9, hz(nn) * 2, 0.2, 0.3); s.add(48 + p, accordion(hz(nn), l * s.beat * 0.88, 0.34), 0.1)
    return s.render(0.3, 2.2)

# ── 6章ステージ7〜9（金庫の地下・裁きの広場・闇市）の戦闘（2026-11-10 開発者が選んだ：案B 闇市の灯り）──
ALLEY_PROG = [('E2', 'G2', 'B2'), ('E2', 'G2', 'B2'), ('A2', 'C3', 'E3'), ('B2', 'D#3', 'F#3'), ('E2', 'G2', 'B2'), ('C3', 'E3', 'G3'), ('F#2', 'A2', 'C3'), ('B2', 'D#3', 'F#3')]
ALLEY_TRIAL = [('A2', 'C3', 'E3'), ('A2', 'C3', 'E3'), ('E2', 'G2', 'B2'), ('E2', 'G2', 'B2'), ('C3', 'E3', 'G3'), ('A2', 'C3', 'E3'), ('B2', 'D#3', 'F#3'), ('B2', 'D#3', 'F#3')]   # 裁きの広場
ALLEY_MEL = [(0, 'B4', 1.5), (1.5, 'C5', 0.5), (2, 'B4', 1), (3, 'G4', 1), (4, 'E4', 2), (6, 'F#4', 0.5), (6.5, 'G4', 0.5), (7, 'A4', 1),
             (8, 'C5', 1.5), (9.5, 'B4', 0.5), (10, 'A4', 1), (11, 'G4', 1), (12, 'F#4', 2), (14, 'D#4', 1), (15, 'F#4', 1),
             (16, 'B4', 1.5), (17.5, 'C5', 0.5), (18, 'D#5', 1), (19, 'E5', 1), (20, 'G5', 2), (22, 'F#5', 1), (23, 'E5', 1),
             (24, 'C5', 1.5), (25.5, 'B4', 0.5), (26, 'A4', 1), (27, 'F#4', 1), (28, 'D#4', 2), (30, 'B3', 1), (31, 'D#4', 1)]
ALLEY_TRIAL_MEL = [(0, 'E5', 2), (2, 'C5', 1), (3, 'A4', 1), (4, 'B4', 1.5), (5.5, 'C5', 0.5), (6, 'D5', 1), (7, 'C5', 1),
                   (8, 'B4', 2), (10, 'G4', 1), (11, 'E4', 1), (12, 'F#4', 1.5), (13.5, 'G4', 0.5), (14, 'A4', 1), (15, 'B4', 1),
                   (16, 'C5', 2), (18, 'E5', 1), (19, 'G5', 1), (20, 'F#5', 1.5), (21.5, 'E5', 0.5), (22, 'C5', 1), (23, 'A4', 1),
                   (24, 'B4', 3), (27, 'D#5', 1), (28, 'F#5', 2), (30, 'D#5', 1), (31, 'B4', 1)]


def alley_bar(s, st, ch, stab=1.0):
    for q, v in ((0, 0.62), (1.5, 0.44), (2, 0.52), (3, 0.44)):   # ハバネラの「ダン・ダダ・ダン」
        s.add(st + q, pizz(hz(ch[0 if q != 3 else 2]) / 2, v), 0.0)
        s.add(st + q, accordion(hz(ch[1]) * 2, 0.3 * s.beat, 0.14 * stab), 0.3); s.add(st + q, accordion(hz(ch[2]) * 2, 0.3 * s.beat, 0.12 * stab), 0.3)
    for q, k, v in ((0, 'doum', 0.42), (1.5, 'tek', 0.2), (2, 'doum', 0.3), (3, 'tek', 0.22), (3.5, 'ka', 0.14)): s.add(st + q, darbuka(k, v), 0.1)
    for q in (0, 2): strum(s, st + q, ch6_chord(ch, 2), 0.2, True, -0.3, 0.012)


@song('bgm_battle_ch6_alley')
def bgm_battle_ch6_alley():
    """闇市の灯り（6章 金庫の地下・裁きの広場・闇市）：暗いタンゴの4拍子（126・ホの和声的短音階・32小節）。はじく低い弦とアコーディオンの和音がハバネラの「ダン・ダダ・ダン」を刻み、灯りの暗い市で金と命が取り引きされる。
    1〜4 前奏（クラリネットが低く、金貨の音）／ 5〜12 アコーディオンの情熱的で怪しい旋律 ／ 13〜20 裁きの広場（クラリネットが劇的に歌い、マンドリンのトレモロが答える）／ 21〜24 取引（アコーディオンが和音を叩きつけ、低い弦が半音で下る）／ 25〜32 頂点（アコーディオンとクラリネット、マンドリンが高く）"""
    s = Song(126, 32)
    plan = [ALLEY_PROG[k] for k in (0, 1, 2, 3)] + ALLEY_PROG + ALLEY_TRIAL + [ALLEY_PROG[k] for k in (0, 0, 5, 7)] + ALLEY_PROG
    for b, ch in enumerate(plan):
        st = b * 4
        alley_bar(s, st, ch, 1.5 if 20 <= b < 24 else 1.0)
        if b % 4 == 3: s.add(st + 3.5, coins(0.09), -0.35)
    for p, nn, l in [(0, 'E4', 4), (4, 'G4', 4), (8, 'A4', 4), (12, 'F#4', 3), (15, 'D#4', 1)]: s.add(p, clarinet(hz(nn), l * s.beat * 0.9, 0.4), -0.15)   # 1〜4
    for p, nn, l in ALLEY_MEL: s.add(16 + p, accordion(hz(nn), l * s.beat * 0.9, 0.82), 0.1)   # 5〜12
    for p, nn, l in ALLEY_TRIAL_MEL:   # 13〜20：裁きの広場
        s.add(48 + p, clarinet(hz(nn), l * s.beat * 0.9, 0.34), -0.15)
        if l >= 2: mando_trem(s, 48 + p + 1, (l - 1) * 0.9, hz(nn) * 2, 0.16, 0.35)
    for b in range(4):   # 21〜24：取引
        for q, nn in enumerate((('E3', 'D#3', 'D3', 'C#3'), ('C3', 'B2', 'A#2', 'A2'), ('G2', 'F#2', 'G2', 'A2'), ('B2', 'A2', 'G2', 'F#2'))[b]): s.add(80 + b * 4 + q, pizz(hz(nn), 0.5), -0.05)
        mando_trem(s, 80 + b * 4, 3.6, hz(('B4', 'C5', 'E5', 'F#5')[b]), 0.22, 0.35)
        s.add(80 + b * 4, clarinet(hz(('G4', 'G4', 'C5', 'D#5')[b]), 3.6 * s.beat, 0.32), -0.2)
    for p, nn, l in ALLEY_MEL:   # 25〜32：頂点
        s.add(96 + p, accordion(hz(nn), l * s.beat * 0.9, 0.64), 0.1); s.add(96 + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.32), -0.15)
        if l >= 1: mando_trem(s, 96 + p, l * 0.9, hz(nn) * 2, 0.18, 0.35)
    return s.render(0.32, 2.4)

# ── 6章ステージ10〜12（商会の庭・宝物庫の回廊・会長の大広間）の試作：噴水と生け垣の庭（警報の間60秒しのぐ）、金銀の飾りの回廊、金の装飾の大広間。4つの団の古参の団員 ──
@song('sketch_ch6_mansion_a')
def sketch_ch6_mansion_a():
    """A 金の大広間：きらびやかで張りつめた速い3拍子（176）。ギターが2拍目と3拍目を刻み、マンドリンが金銀の飾りのように細かくきらめき、アコーディオンとクラリネットが豪華な旋律。後半はマンドリンのトレモロが高く（トの短調）"""
    s = Song(176, 24, beats=3)
    prog = [('G2', 'Bb2', 'D3', 'G3'), ('G2', 'Bb2', 'D3', 'G3'), ('Eb2', 'G2', 'Bb2', 'Eb3'), ('Eb2', 'G2', 'Bb2', 'Eb3'),
            ('C2', 'Eb2', 'G2', 'C3'), ('A1', 'C2', 'Eb2', 'F#2'), ('D2', 'F#2', 'A2', 'D3'), ('D2', 'F#2', 'A2', 'D3')]
    for b in range(24):
        st = b * 3; ch = prog[b % 8]
        s.add(st, pizz(hz(ch[0]), 0.58), 0.0); s.add(st, darbuka('doum', 0.4), 0.0)
        strum(s, st + 1, ch6_chord(ch[1:], 2), 0.22, True, -0.3, 0.006); strum(s, st + 2, ch6_chord(ch[1:], 2), 0.2, True, -0.3, 0.006)
        s.add(st + 1, darbuka('tek', 0.2), 0.15); s.add(st + 2, darbuka('tek', 0.18), 0.15); s.add(st + 2.5, darbuka('ka', 0.14), 0.15)
        for i in range(6): s.add(st + i * 0.5, mandolin(hz(ch[1 + i % 3]) * 4, 0.16 if i % 2 else 0.2), 0.35)
        if b % 4 == 0: s.add(st, coins(0.1, 5), -0.35)
        s.add(st, tremolo(hz(ch[3]) * 2, 3 * s.beat, 0.1), -0.1)
    mel = [(0, 'D5', 3), (3, 'G5', 2), (5, 'A5', 1), (6, 'Bb5', 3), (9, 'A5', 2), (11, 'G5', 1), (12, 'Eb5', 3), (15, 'F5', 2), (17, 'G5', 1), (18, 'F#5', 6),
           (24, 'G5', 2), (26, 'A5', 1), (27, 'Bb5', 2), (29, 'C6', 1), (30, 'D6', 3), (33, 'C6', 2), (35, 'Bb5', 1), (36, 'A5', 3), (39, 'G5', 2), (41, 'Eb5', 1), (42, 'D5', 6)]
    for p, nn, l in mel: s.add(p, accordion(hz(nn), l * s.beat * 0.92, 0.4), 0.1); s.add(p, clarinet(hz(nn) / 2, l * s.beat * 0.92, 0.3), -0.1)
    for p, nn, l in mel[:10]:
        mando_trem(s, 48 + p, l * 0.92, hz(nn) * 2, 0.28, 0.3); s.add(48 + p, accordion(hz(nn), l * s.beat * 0.92, 0.48), 0.1); s.add(48 + p, clarinet(hz(nn) / 2, l * s.beat * 0.92, 0.3), -0.1)
    return s.render(0.34, 2.4)


@song('sketch_ch6_mansion_b')
def sketch_ch6_mansion_b():
    """B 警報の庭：せき立てる速い3拍子（192）。屋敷じゅうに警報が鳴るように、アコーディオンが高く2つの音を打ち鳴らし、ダルブッカが2小節で3つ打つ（ヘミオラ）。噴水のようにマンドリンが駆け、クラリネットとアコーディオンが旋律（ニの短調）"""
    s = Song(192, 24, beats=3)
    prog = [('D3', 'F3', 'A3'), ('D3', 'F3', 'A3'), ('Bb2', 'D3', 'F3'), ('Bb2', 'D3', 'F3'), ('G2', 'Bb2', 'D3'), ('A2', 'C#3', 'E3'), ('D3', 'F3', 'A3'), ('A2', 'C#3', 'E3')]
    for b in range(24):
        st = b * 3; ch = prog[b % 8]
        for q in range(3): strum(s, st + q, ch6_chord(ch, 2), 0.24 if q == 0 else 0.17, True, -0.3, 0.005)
        s.add(st, pizz(hz(ch[0]) / 2, 0.6), 0.0)
        for q in ((0, 2) if b % 2 == 0 else (1,)): s.add(st + q, darbuka('doum', 0.44), 0.05)   # 2小節で3つ
        for q in ((1,) if b % 2 == 0 else (0, 2)): s.add(st + q, darbuka('tek', 0.22), 0.05)
        for q in (0.5, 1.5, 2.5): s.add(st + q, darbuka('ka', 0.13), 0.1)
        for i, j in enumerate((0, 1, 2, 1, 2, 0)): s.add(st + i * 0.5, mandolin(hz(ch[j]) * 4 * (2 if i == 5 else 1), 0.15 if i % 2 else 0.19), 0.35)   # 噴水
        s.add(st, tremolo(hz(ch[0]), 3 * s.beat, 0.1), -0.1)
        if b < 4 or b >= 20:   # 警報
            for q in range(3): s.add(st + q, accordion(hz(('A5', 'Bb5')[q % 2]), 0.8 * s.beat, 0.36), -0.15)
            if b % 2 == 0: s.add(st, coins(0.1, 5), 0.35)
    mel = [(0, 'A5', 2), (2, 'F5', 1), (3, 'D5', 2), (5, 'E5', 1), (6, 'F5', 1), (7, 'G5', 1), (8, 'A5', 1), (9, 'Bb5', 3), (12, 'G5', 2), (14, 'E5', 1), (15, 'C#5', 2), (17, 'E5', 1), (18, 'D5', 3), (21, 'C#5', 3)]
    for p, nn, l in mel: s.add(12 + p, accordion(hz(nn), l * s.beat * 0.9, 0.34), 0.1); s.add(12 + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.26), -0.1)
    for p, nn, l in mel:
        mando_trem(s, 36 + p, l * 0.9, hz(nn), 0.3, 0.25); s.add(36 + p, accordion(hz(nn) / 2, l * s.beat * 0.9, 0.34), 0.1); s.add(36 + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.24), -0.1)
    return s.render(0.3, 2.2)


@song('sketch_ch6_mansion_c')
def sketch_ch6_mansion_c():
    """C 宝物庫の舞踏：ボレロの刻みの3拍子（138）。ダルブッカが「タン・タタタ・タン・タタタ・タン・タン」と休まず刻み、ギターとはじく低い弦が支える。クラリネットが妖しく旋律を歌い、続いてアコーディオンとマンドリンが重なる。金銀の財宝に囲まれた古参の団員（ハの和声的短音階）"""
    s = Song(138, 20, beats=3)
    prog = [('C3', 'Eb3', 'G3'), ('C3', 'Eb3', 'G3'), ('Ab2', 'C3', 'Eb3'), ('G2', 'B2', 'D3'), ('F2', 'Ab2', 'C3'), ('C3', 'Eb3', 'G3'), ('G2', 'B2', 'D3'), ('G2', 'B2', 'D3')]
    for b in range(20):
        st = b * 3; ch = prog[(b - 2) % 8]
        for q, k, v in ((0, 'doum', 0.42), (0.5, 'ka', 0.16), (0.75, 'ka', 0.14), (1, 'tek', 0.24), (1.5, 'ka', 0.16), (1.75, 'ka', 0.14), (2, 'tek', 0.26), (2.5, 'tek', 0.22)): s.add(st + q, darbuka(k, v), 0.05)
        s.add(st, pizz(hz(ch[0]) / 2, 0.6), 0.0); s.add(st + 2, pizz(hz(ch[2]) / 2, 0.46), 0.0)
        for q in (0, 1, 2): strum(s, st + q, ch6_chord(ch, 2), 0.24 if q == 0 else 0.18, True, -0.3, 0.008)
        s.add(st, accordion(hz(ch[1]) * 2, 2.8 * s.beat, 0.12), 0.3)
        s.add(st, tremolo(hz(ch[0]), 3 * s.beat, 0.1), -0.1)
        if b % 4 == 1: s.add(st + 2.5, coins(0.1, 5), -0.35)
        if b >= 18:
            for q in (0, 1, 2): s.add(st + q, accordion(hz(ch[2]) * 2, 0.4 * s.beat, 0.42), -0.1)
    mel = [(0, 'G4', 1.5), (1.5, 'Ab4', 0.5), (2, 'G4', 1), (3, 'C5', 2), (5, 'D5', 1), (6, 'Eb5', 1.5), (7.5, 'D5', 0.5), (8, 'C5', 1), (9, 'B4', 3),
           (12, 'Ab4', 1.5), (13.5, 'Bb4', 0.5), (14, 'C5', 1), (15, 'Eb5', 2), (17, 'D5', 1), (18, 'C5', 1), (19, 'B4', 1), (20, 'D5', 1), (21, 'G4', 3)]
    for p, nn, l in mel: s.add(6 + p, clarinet(hz(nn), l * s.beat * 0.9, 0.36), -0.15)
    for p, nn, l in mel:
        s.add(30 + p, accordion(hz(nn) * 2, l * s.beat * 0.9, 0.36), 0.1); s.add(30 + p, clarinet(hz(nn), l * s.beat * 0.9, 0.3), -0.15)
        if l >= 1: mando_trem(s, 30 + p, l * 0.9, hz(nn) * 2, 0.18, 0.35)
    return s.render(0.32, 2.4)

# ── 6章ステージ10〜12（商会の庭・宝物庫の回廊・会長の大広間）の戦闘（2026-11-10 開発者が選んだ：案B 警報の庭）──
MANSION_PROG = [('D3', 'F3', 'A3'), ('D3', 'F3', 'A3'), ('Bb2', 'D3', 'F3'), ('Bb2', 'D3', 'F3'), ('G2', 'Bb2', 'D3'), ('A2', 'C#3', 'E3'), ('D3', 'F3', 'A3'), ('A2', 'C#3', 'E3')]
MANSION_GARDEN = [('F2', 'A2', 'C3'), ('F2', 'A2', 'C3'), ('C3', 'E3', 'G3'), ('C3', 'E3', 'G3'), ('D3', 'F3', 'A3'), ('Bb2', 'D3', 'F3'), ('G2', 'Bb2', 'D3'), ('A2', 'C#3', 'E3')]   # 噴水の庭（ヘ長調寄り）
MANSION_MEL = [(0, 'A5', 2), (2, 'F5', 1), (3, 'D5', 2), (5, 'E5', 1), (6, 'F5', 1), (7, 'G5', 1), (8, 'A5', 1), (9, 'Bb5', 3), (12, 'G5', 2), (14, 'E5', 1), (15, 'C#5', 2), (17, 'E5', 1), (18, 'D5', 3), (21, 'C#5', 3)]
MANSION_GARDEN_MEL = [(0, 'C5', 2), (2, 'F5', 1), (3, 'A5', 2), (5, 'G5', 1), (6, 'F5', 1), (7, 'E5', 1), (8, 'D5', 1), (9, 'E5', 3), (12, 'F5', 2), (14, 'D5', 1), (15, 'Bb5', 2), (17, 'A5', 1), (18, 'G5', 1), (19, 'F5', 1), (20, 'E5', 1), (21, 'C#5', 3)]


def mansion_bar(s, st, b, ch, alarm=0.0):
    for q in range(3): strum(s, st + q, ch6_chord(ch, 2), 0.24 if q == 0 else 0.17, True, -0.3, 0.005)
    s.add(st, pizz(hz(ch[0]) / 2, 0.6), 0.0)
    for q in ((0, 2) if b % 2 == 0 else (1,)): s.add(st + q, darbuka('doum', 0.44), 0.05)   # 2小節で3つ（ヘミオラ）
    for q in ((1,) if b % 2 == 0 else (0, 2)): s.add(st + q, darbuka('tek', 0.22), 0.05)
    for q in (0.5, 1.5, 2.5): s.add(st + q, darbuka('ka', 0.13), 0.1)
    for i, j in enumerate((0, 1, 2, 1, 2, 0)): s.add(st + i * 0.5, mandolin(hz(ch[j]) * 4 * (2 if i == 5 else 1), 0.15 if i % 2 else 0.19), 0.35)   # 噴水
    s.add(st, tremolo(hz(ch[0]), 3 * s.beat, 0.1), -0.1)
    if alarm:   # 警報
        for q in range(3): s.add(st + q, accordion(hz(('A5', 'Bb5')[q % 2]), 0.8 * s.beat, alarm), -0.15)
        if b % 2 == 0: s.add(st, coins(0.1, 5), 0.35)


@song('bgm_battle_ch6_mansion')
def bgm_battle_ch6_mansion():
    """警報の庭（6章 商会の庭・宝物庫の回廊・会長の大広間）：せき立てる速い3拍子（192・ニの短調・64小節）。屋敷じゅうに警報が鳴るように、アコーディオンが高く2つの音を打ち鳴らし、ダルブッカが2小節で3つ打つ（ヘミオラ）。噴水のようにマンドリンが駆ける。
    1〜8 警報（クラリネットが低く）／ 9〜16 アコーディオンとクラリネットの旋律 ／ 17〜24 マンドリンのトレモロが旋律を ／ 25〜40 噴水の庭（ヘ長調寄り。クラリネット、続いてアコーディオンとマンドリン）／ 41〜48 警報がふたたび（アコーディオンが和音を突く）／ 49〜64 頂点（マンドリンが高く、全員で。最後の4小節は警報）"""
    s = Song(192, 64, beats=3)
    plan = MANSION_PROG * 3 + MANSION_GARDEN * 2 + MANSION_PROG * 3
    for b, ch in enumerate(plan):
        alarm = 0.36 if b < 8 or 40 <= b < 48 else (0.26 if b >= 60 else 0.0)
        mansion_bar(s, b * 3, b, ch, alarm)
        if 40 <= b < 48:
            for q in (0, 1.5): s.add(b * 3 + q, accordion(hz(ch[1]) * 2, 0.4 * s.beat, 0.2), 0.2); s.add(b * 3 + q, accordion(hz(ch[2]) * 2, 0.4 * s.beat, 0.18), 0.2)
    for k, nn in enumerate(['D4', 'Bb3', 'G3', 'A3']): s.add(k * 6, clarinet(hz(nn), 5.6 * s.beat, 0.36), -0.15)   # 1〜8
    for p, nn, l in MANSION_MEL: s.add(24 + p, accordion(hz(nn), l * s.beat * 0.9, 0.42), 0.1); s.add(24 + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.26), -0.1)   # 9〜16
    for p, nn, l in MANSION_MEL:   # 17〜24
        mando_trem(s, 48 + p, l * 0.9, hz(nn), 0.27, 0.25); s.add(48 + p, accordion(hz(nn) / 2, l * s.beat * 0.9, 0.36), 0.1); s.add(48 + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.24), -0.1)
    for p, nn, l in MANSION_GARDEN_MEL: s.add(72 + p, clarinet(hz(nn), l * s.beat * 0.9, 0.36), -0.15)   # 25〜32
    for p, nn, l in MANSION_GARDEN_MEL:   # 33〜40
        s.add(96 + p, accordion(hz(nn), l * s.beat * 0.9, 0.5), 0.1)
        if l >= 2: mando_trem(s, 96 + p, l * 0.9, hz(nn) * 2, 0.24, 0.35)
    for k, nn in enumerate(['D4', 'Bb3', 'G3', 'A3']): s.add(120 + k * 6, clarinet(hz(nn), 5.6 * s.beat, 0.3), -0.15)   # 41〜48
    for base in (144, 168):   # 49〜64：頂点
        for p, nn, l in MANSION_MEL:
            mando_trem(s, base + p, l * 0.9, hz(nn) * 2, 0.24, 0.3); s.add(base + p, accordion(hz(nn), l * s.beat * 0.9, 0.4), 0.1); s.add(base + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.26), -0.1)
    return s.render(0.3, 2.2)

# ── 6章ステージ4（傭兵の酒場）のボス「実力主義の幹部（人間・大剣）と少数精鋭の幹部（エルフ・長槍）」の試作：金貨の市場（4拍子・156）から2秒で入れ替わり、はっきり別のリズムに ──
@song('sketch_ch6_boss4_a')
def sketch_ch6_boss4_a():
    """A 力と技：重くつまずく7拍子（3＋2＋2・8分＝336）。頭の3つは大剣の力（重いダルブッカ・ギターの低いかき鳴らし・アコーディオンの低い和音）、残りの2＋2は長槍の技（マンドリンが素早く駆け上がる）。アコーディオンとクラリネットが2人の旋律（ホの短調）"""
    s = Song(336, 20, beats=7)
    prog = [('E2', 'G2', 'B2'), ('E2', 'G2', 'B2'), ('C3', 'E3', 'G3'), ('B2', 'D#3', 'F#3'), ('E2', 'G2', 'B2'), ('A2', 'C3', 'E3'), ('B2', 'D#3', 'F#3'), ('B2', 'D#3', 'F#3')]
    scale = ['E', 'F#', 'G', 'A', 'B', 'C', 'D#']
    for b in range(20):
        st = b * 7; ch = prog[b % 8]
        for q, k, v in ((0, 'doum', 0.5), (1, 'ka', 0.14), (2, 'ka', 0.14), (3, 'tek', 0.28), (4, 'ka', 0.14), (5, 'doum', 0.38), (6, 'ka', 0.16)): s.add(st + q, darbuka(k, v), 0.05)
        strum(s, st, ch6_chord(ch), 0.34, True, -0.3, 0.01); strum(s, st + 3, ch6_chord(ch, 2), 0.22, True, -0.3, 0.005); strum(s, st + 5, ch6_chord(ch, 2), 0.22, True, -0.3, 0.005)
        s.add(st, accordion(hz(ch[0]), 2.6 * s.beat, 0.26), -0.2); s.add(st, accordion(hz(ch[2]), 2.6 * s.beat, 0.2), -0.2)
        s.add(st, pizz(hz(ch[0]) / 2, 0.62), 0.0); s.add(st + 3, pizz(hz(ch[0]) / 2, 0.44), 0.0); s.add(st + 5, pizz(hz(ch[2]) / 2, 0.44), 0.0)
        s.add(st, tremolo(hz(ch[0]), 7 * s.beat, 0.12), -0.1)
        if b >= 4:   # 長槍の技：マンドリンが駆け上がる
            r = scale.index(ch[0][:-1])
            for i in range(4): s.add(st + 3 + i, mandolin(hz(scale[(r + i) % 7] + '5'), 0.24 + 0.03 * i), 0.35)
        if b % 4 == 3: s.add(st + 6, coins(0.09), -0.35)
    for k, nn in enumerate(['E3', 'E3', 'C3', 'B2']): s.add(k * 7, clarinet(hz(nn) * 2, 6.6 * s.beat, 0.44), -0.15)
    mel = [(0, 'B4', 3), (3, 'E5', 2), (5, 'F#5', 2), (7, 'G5', 3), (10, 'F#5', 2), (12, 'E5', 2), (14, 'C5', 3), (17, 'D5', 2), (19, 'E5', 2), (21, 'B4', 7),
           (28, 'E5', 3), (31, 'G5', 2), (33, 'A5', 2), (35, 'B5', 3), (38, 'A5', 2), (40, 'G5', 2), (42, 'F#5', 3), (45, 'D#5', 2), (47, 'F#5', 2), (49, 'B4', 7)]
    for p, nn, l in mel: s.add(28 + p, accordion(hz(nn), l * s.beat * 0.9, 0.4), 0.1); s.add(28 + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.3), -0.15)
    for p, nn, l in mel:
        mando_trem(s, 84 + p, l * 0.9, hz(nn) * 2, 0.22, 0.3); s.add(84 + p, accordion(hz(nn), l * s.beat * 0.9, 0.36), 0.1); s.add(84 + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.28), -0.15)
    return s.render(0.3, 2.2)


@song('sketch_ch6_boss4_b')
def sketch_ch6_boss4_b():
    """B 酒場の大立ち回り：荒っぽい速い2拍子（1小節＝2拍・184）。酒場の長机の上で暴れるように、アコーディオンとギターが「ズン・チャ」と跳ね、ダルブッカが机を叩く。クラリネットとアコーディオンが酒場の歌を奪い合い、最後はマンドリンも加わって大騒ぎ（ニの短調）"""
    s = Song(184, 32, beats=2)
    prog = [('D3', 'F3', 'A3'), ('D3', 'F3', 'A3'), ('A2', 'C#3', 'E3'), ('A2', 'C#3', 'E3'), ('G2', 'Bb2', 'D3'), ('D3', 'F3', 'A3'), ('A2', 'C#3', 'E3'), ('D3', 'F3', 'A3')]
    for b in range(32):
        st = b * 2; ch = prog[b % 8]
        s.add(st, pizz(hz(ch[0]) / 2 if b % 2 == 0 else hz(ch[2]) / 2, 0.62), 0.0)
        s.add(st, darbuka('doum', 0.48), 0.05); s.add(st + 1, darbuka('tek', 0.28), 0.1)
        s.add(st + 0.5, darbuka('ka', 0.16), 0.1); s.add(st + 1.5, darbuka('ka', 0.18), 0.1); s.add(st + 1.75, darbuka('ka', 0.12), 0.1)
        for q in (0.5, 1.5):
            strum(s, st + q, ch6_chord(ch, 2), 0.24, True, -0.3, 0.005)
            s.add(st + q, accordion(hz(ch[1]) * 2, 0.35 * s.beat, 0.13), 0.3); s.add(st + q, accordion(hz(ch[2]) * 2, 0.35 * s.beat, 0.11), 0.3)
        s.add(st, tremolo(hz(ch[0]), 2 * s.beat, 0.12), -0.1)
        if b % 8 == 7: s.add(st + 1.5, coins(0.1), -0.35)
    song_ = [(0, 'A4', 0.5), (0.5, 'D5', 0.5), (1, 'D5', 0.5), (1.5, 'E5', 0.5), (2, 'F5', 1), (3, 'E5', 0.5), (3.5, 'D5', 0.5), (4, 'C#5', 0.5), (4.5, 'E5', 0.5), (5, 'A4', 1), (6, 'E5', 1.5), (7.5, 'C#5', 0.5),
             (8, 'Bb4', 0.5), (8.5, 'D5', 0.5), (9, 'G5', 1), (10, 'F5', 0.5), (10.5, 'E5', 0.5), (11, 'D5', 0.5), (11.5, 'F5', 0.5), (12, 'E5', 0.5), (12.5, 'D5', 0.5), (13, 'C#5', 0.5), (13.5, 'E5', 0.5), (14, 'D5', 2)]
    for p, nn, l in song_: s.add(p, clarinet(hz(nn), l * s.beat * 0.85, 0.34), -0.1)
    for p, nn, l in song_: s.add(16 + p, accordion(hz(nn), l * s.beat * 0.85, 0.44), 0.1)
    for p, nn, l in song_:   # 奪い合い
        s.add(32 + p, (clarinet if int(p) % 2 == 0 else accordion)(hz(nn), l * s.beat * 0.85, 0.36 if int(p) % 2 == 0 else 0.42), (-0.2, 0.2)[int(p) % 2])
    for p, nn, l in song_:
        s.add(48 + p, clarinet(hz(nn), l * s.beat * 0.85, 0.28), -0.1); s.add(48 + p, accordion(hz(nn), l * s.beat * 0.85, 0.32), 0.1)
        if l <= 0.5: s.add(48 + p, mandolin(hz(nn) * 2, 0.26), 0.35)
        else: mando_trem(s, 48 + p, l * 0.9, hz(nn) * 2, 0.22, 0.35)
    return s.render(0.3, 2.0)


@song('sketch_ch6_boss4_c')
def sketch_ch6_boss4_c():
    """C 傭兵の誇り：どっしり構えた半分の速さの4拍子（88）。大剣を振り下ろすように重い頭、ダルブッカが16分で細かく刻み、長槍で突くようにアコーディオンの短い和音がずれて刺さる。アコーディオンとクラリネットが誇り高い旋律（ロの短調）"""
    s = Song(88, 12)
    prog = [('B2', 'D3', 'F#3'), ('B2', 'D3', 'F#3'), ('G2', 'B2', 'D3'), ('F#2', 'A#2', 'C#3'), ('B2', 'D3', 'F#3'), ('E2', 'G2', 'B2'), ('F#2', 'A#2', 'C#3'), ('F#2', 'A#2', 'C#3')]
    for b in range(12):
        st = b * 4; ch = prog[(b - 2) % 8 if b >= 2 else b]
        for i in range(16):
            q = i * 0.25
            if q in (0, 2.5): s.add(st + q, darbuka('doum', 0.5), 0.05)
            elif q in (1, 3): s.add(st + q, darbuka('tek', 0.28), 0.05)
            else: s.add(st + q, darbuka('ka', 0.1 if i % 2 else 0.13), 0.15)
        strum(s, st, ch6_chord(ch), 0.36, True, -0.3, 0.012); strum(s, st + 1.75, ch6_chord(ch, 2), 0.2, False, -0.3, 0.006); strum(s, st + 2.5, ch6_chord(ch), 0.3, True, -0.3, 0.01)
        for q in (0.75, 1.75, 3.5): s.add(st + q, accordion(hz(ch[1]) * 2, 0.25 * s.beat, 0.26), 0.3); s.add(st + q, accordion(hz(ch[2]) * 2, 0.25 * s.beat, 0.22), 0.3)   # 長槍の突き
        s.add(st, pizz(hz(ch[0]) / 2, 0.64), 0.0); s.add(st + 2.5, pizz(hz(ch[0]) / 2, 0.5), 0.0)
        s.add(st, tremolo(hz(ch[0]), 4 * s.beat, 0.14), -0.1)
        if b % 2 == 1: s.add(st + 3.75, coins(0.09), -0.35)
    mel = [(0, 'F#5', 2), (2, 'B5', 1), (3, 'A5', 1), (4, 'G5', 2), (6, 'F#5', 1), (7, 'E5', 1), (8, 'D5', 1.5), (9.5, 'E5', 0.5), (10, 'F#5', 1), (11, 'B4', 1), (12, 'C#5', 4),
           (16, 'D5', 2), (18, 'F#5', 1), (19, 'B5', 1), (20, 'G5', 2), (22, 'E5', 1), (23, 'G5', 1), (24, 'F#5', 1.5), (25.5, 'E5', 0.5), (26, 'D5', 1), (27, 'C#5', 1), (28, 'F#5', 4)]
    for p, nn, l in [(0, 'B3', 4), (4, 'A#3', 4)]: s.add(p, clarinet(hz(nn), l * s.beat * 0.9, 0.46), -0.15)
    for p, nn, l in mel: s.add(8 + p, accordion(hz(nn), l * s.beat * 0.9, 0.42), 0.1); s.add(8 + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.32), -0.15)
    for k, nn in enumerate(['B5', 'D6', 'C#6', 'F#6']): mando_trem(s, 24 + 8 + k * 4, 3.6, hz(nn), 0.14, 0.35)
    for k, nn in enumerate(['F#5', 'G5', 'A#5', 'C#6', 'B5', 'D6', 'C#6', 'F#5']): mando_trem(s, 40 + k, 0.9, hz(nn), 0.2, 0.3)
    for p, nn, l in [(0, 'B4', 4), (4, 'C#5', 4)]: s.add(40 + p, accordion(hz(nn), l * s.beat * 0.9, 0.4), 0.1)
    return s.render(0.32, 2.4)

# ── 6章ステージ4（傭兵の酒場）のボス「実力主義の幹部と少数精鋭の幹部」（2026-11-10 開発者が選んだ：案A 力と技）──
B64_PROG = [('E2', 'G2', 'B2'), ('E2', 'G2', 'B2'), ('C3', 'E3', 'G3'), ('B2', 'D#3', 'F#3'), ('E2', 'G2', 'B2'), ('A2', 'C3', 'E3'), ('B2', 'D#3', 'F#3'), ('B2', 'D#3', 'F#3')]
B64_DUEL = [('A2', 'C3', 'E3'), ('A2', 'C3', 'E3'), ('C3', 'E3', 'G3'), ('B2', 'D#3', 'F#3'), ('A2', 'C3', 'E3'), ('A2', 'C3', 'E3'), ('C3', 'E3', 'G3'), ('B2', 'D#3', 'F#3')]   # 一騎打ち
B64_BUILD = [('E2', 'G2', 'B2'), ('C3', 'E3', 'G3'), ('A2', 'C3', 'E3'), ('B2', 'D#3', 'F#3')]
B64_SCALE = ['E', 'F#', 'G', 'A', 'B', 'C', 'D#']
B64_MEL = [(0, 'B4', 3), (3, 'E5', 2), (5, 'F#5', 2), (7, 'G5', 3), (10, 'F#5', 2), (12, 'E5', 2), (14, 'C5', 3), (17, 'D5', 2), (19, 'E5', 2), (21, 'B4', 7),
           (28, 'E5', 3), (31, 'G5', 2), (33, 'A5', 2), (35, 'B5', 3), (38, 'A5', 2), (40, 'G5', 2), (42, 'F#5', 3), (45, 'D#5', 2), (47, 'F#5', 2), (49, 'B4', 7)]


def b64_bar(s, st, ch, run=True):
    for q, k, v in ((0, 'doum', 0.5), (1, 'ka', 0.14), (2, 'ka', 0.14), (3, 'tek', 0.28), (4, 'ka', 0.14), (5, 'doum', 0.38), (6, 'ka', 0.16)): s.add(st + q, darbuka(k, v), 0.05)
    strum(s, st, ch6_chord(ch), 0.34, True, -0.3, 0.01); strum(s, st + 3, ch6_chord(ch, 2), 0.22, True, -0.3, 0.005); strum(s, st + 5, ch6_chord(ch, 2), 0.22, True, -0.3, 0.005)
    s.add(st, accordion(hz(ch[0]), 2.6 * s.beat, 0.26), -0.2); s.add(st, accordion(hz(ch[2]), 2.6 * s.beat, 0.2), -0.2)   # 大剣の力
    s.add(st, pizz(hz(ch[0]) / 2, 0.62), 0.0); s.add(st + 3, pizz(hz(ch[0]) / 2, 0.44), 0.0); s.add(st + 5, pizz(hz(ch[2]) / 2, 0.44), 0.0)
    s.add(st, tremolo(hz(ch[0]), 7 * s.beat, 0.12), -0.1)
    if run:   # 長槍の技：マンドリンが駆け上がる
        r = B64_SCALE.index(ch[0][:-1])
        for i in range(4): s.add(st + 3 + i, mandolin(hz(B64_SCALE[(r + i) % 7] + '5'), 0.24 + 0.03 * i), 0.35)


@song('bgm_boss_ch6_s4')
def bgm_boss_ch6_s4():
    """力と技（6章ステージ4 傭兵の酒場のボス：実力主義の幹部（大剣）と少数精鋭の幹部（長槍））：重くつまずく7拍子（3＋2＋2・8分＝336・ホの短調・48小節）。金貨の市場（4拍子）から2秒で入れ替わり、はっきり別のリズムに。
    頭の3つは大剣の力（重いダルブッカ・ギター・アコーディオンの低い和音）、残りの2＋2は長槍の技（マンドリンが素早く駆け上がる）。
    1〜4 前奏（クラリネットが低く）／ 5〜12 アコーディオンとクラリネットの2人の旋律 ／ 13〜20 マンドリンのトレモロが高く重なる ／ 21〜28 一騎打ち（イの短調。大剣の小節＝アコーディオンが低く叩きつける、長槍の小節＝マンドリンが7つ駆ける、が交代）／ 29〜32 2人がそろって駆け上がる ／ 33〜48 頂点（全員で旋律を2回）"""
    s = Song(336, 48, beats=7)
    plan = B64_PROG[:4] + B64_PROG * 2 + B64_DUEL + B64_BUILD + B64_PROG * 2
    for b, ch in enumerate(plan):
        st = b * 7
        b64_bar(s, st, ch, run=b >= 4 and not 20 <= b < 32)
        if b % 4 == 3: s.add(st + 6, coins(0.09), -0.35)
    for k, nn in enumerate(['E3', 'E3', 'C3', 'B2']): s.add(k * 7, clarinet(hz(nn) * 2, 6.6 * s.beat, 0.44), -0.15)   # 1〜4
    for p, nn, l in B64_MEL: s.add(28 + p, accordion(hz(nn), l * s.beat * 0.9, 0.4), 0.1); s.add(28 + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.3), -0.15)   # 5〜12
    for p, nn, l in B64_MEL:   # 13〜20
        mando_trem(s, 84 + p, l * 0.9, hz(nn) * 2, 0.22, 0.3); s.add(84 + p, accordion(hz(nn), l * s.beat * 0.9, 0.36), 0.1); s.add(84 + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.28), -0.15)
    for k in range(8):   # 21〜28：一騎打ち
        st = 140 + k * 7; ch = B64_DUEL[k]
        if k % 2 == 0:   # 大剣
            for q in (0, 1, 2, 3, 5): s.add(st + q, accordion(hz(ch[0]), 0.8 * s.beat, 0.3), -0.2); s.add(st + q, accordion(hz(ch[1]), 0.8 * s.beat, 0.24), -0.2)
            s.add(st + 2, darbuka('doum', 0.4), 0.0)
        else:   # 長槍
            r = B64_SCALE.index(ch[0][:-1])
            for i in range(7): s.add(st + i, mandolin(hz(B64_SCALE[(r + i) % 7] + ('5' if r + i < 7 else '6')), 0.3 + 0.015 * i), 0.35)
        s.add(st, clarinet(hz(('E5', 'C5', 'G5', 'F#5', 'A5', 'E5', 'G5', 'D#5')[k]), 6.6 * s.beat, 0.26), -0.15)
    for k in range(4):   # 29〜32：2人がそろって駆け上がる
        st = 196 + k * 7; ch = B64_BUILD[k]; r = B64_SCALE.index(ch[0][:-1])
        for q in (0, 1, 2): s.add(st + q, accordion(hz(ch[q]) * 2, 0.8 * s.beat, 0.26), -0.2)
        for i in range(7): s.add(st + i, mandolin(hz(B64_SCALE[(r + i) % 7] + ('5' if r + i < 7 else '6')), 0.26 + 0.02 * k), 0.35)
        s.add(st, clarinet(hz(('B4', 'C5', 'E5', 'F#5')[k]), 6.6 * s.beat, 0.3), -0.15)
    for base in (224, 280):   # 33〜48：頂点
        for p, nn, l in B64_MEL:
            mando_trem(s, base + p, l * 0.9, hz(nn) * 2, 0.22, 0.3); s.add(base + p, accordion(hz(nn), l * s.beat * 0.9, 0.38), 0.1); s.add(base + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.3), -0.15)
    return s.render(0.3, 2.2)

# ── 6章ステージ8（裁きの広場）のボス「隠密の幹部（人間・隠し短剣）と正義の幹部（ドワーフ・捕縛の鎖）」の試作：闇市の灯り（タンゴ・4拍子）から2秒で入れ替わり、はっきり別のリズムに。絞首台のある夜の広場 ──
@song('sketch_ch6_boss8_a')
def sketch_ch6_boss8_a():
    """A 影と鎖：忍び寄る速い6拍子（6/8・8分＝288）。隠密の影のようにクラリネットが低く細かく刻み、正義の鎖を引きずるようにアコーディオンが重い和音を引く。アコーディオン、続いてマンドリンのトレモロが張りつめた旋律（トの和声的短音階）"""
    s = Song(288, 20, beats=6)
    prog = [('G2', 'Bb2', 'D3'), ('G2', 'Bb2', 'D3'), ('Eb3', 'G3', 'Bb3'), ('D3', 'F#3', 'A3'), ('C3', 'Eb3', 'G3'), ('G2', 'Bb2', 'D3'), ('D3', 'F#3', 'A3'), ('D3', 'F#3', 'A3')]
    shadow = [0, 1, 2, 1, 0, 2]
    for b in range(20):
        st = b * 6; ch = prog[b % 8]
        for q, k, v in ((0, 'doum', 0.46), (1, 'ka', 0.14), (2, 'ka', 0.14), (3, 'tek', 0.26), (4, 'ka', 0.14), (5, 'tek', 0.2)): s.add(st + q, darbuka(k, v), 0.05)
        s.add(st, pizz(hz(ch[0]) / 2, 0.62), 0.0); s.add(st + 3, pizz(hz(ch[0]) / 2, 0.46), 0.0)
        strum(s, st, ch6_chord(ch), 0.3, True, -0.3, 0.01); strum(s, st + 3, ch6_chord(ch, 2), 0.2, True, -0.3, 0.006)
        for i, j in enumerate(shadow): s.add(st + i, clarinet(hz(ch[j]) * 2, 0.35 * s.beat, (0.26 if i % 3 == 0 else 0.2) * (1.8 if b < 4 else 1.0)), -0.25)   # 影
        if b >= 4:   # 鎖を引きずる
            for q in (0, 3): s.add(st + q, accordion(hz(ch[0]), 2.6 * s.beat, 0.22), 0.2); s.add(st + q, accordion(hz(ch[1]), 2.6 * s.beat, 0.18), 0.2)
        s.add(st, tremolo(hz(ch[0]), 6 * s.beat, 0.12), -0.1)
        if b % 4 == 3: s.add(st + 5, coins(0.08, 2), 0.4)
    mel = [(0, 'G5', 3), (3, 'D5', 2), (5, 'Eb5', 1), (6, 'F#5', 3), (9, 'G5', 2), (11, 'A5', 1), (12, 'Bb5', 4), (16, 'A5', 1), (17, 'G5', 1), (18, 'F#5', 6),
           (24, 'Eb5', 3), (27, 'D5', 2), (29, 'C5', 1), (30, 'D5', 3), (33, 'Bb4', 2), (35, 'G4', 1), (36, 'A4', 3), (39, 'C5', 2), (41, 'Eb5', 1), (42, 'D5', 6)]
    for p, nn, l in mel: s.add(24 + p, accordion(hz(nn), l * s.beat * 0.9, 0.42), 0.1)
    for p, nn, l in mel: mando_trem(s, 72 + p, l * 0.92, hz(nn), 0.24, 0.3); s.add(72 + p, accordion(hz(nn) / 2, l * s.beat * 0.9, 0.3), 0.1)
    return s.render(0.3, 2.2)


@song('sketch_ch6_boss8_b')
def sketch_ch6_boss8_b():
    """B 裁きの踊り：ぐらつく9拍子（2＋2＋2＋3・8分＝360）。交易の国の荒々しい踊りのリズムで、クラリネットが速く装飾の多い旋律を吹きまくり、アコーディオンが裏で和音を突く。後半はアコーディオンとマンドリンが旋律を奪う（ハの和声的短音階）"""
    s = Song(360, 16, beats=9)
    prog = [('C3', 'Eb3', 'G3'), ('C3', 'Eb3', 'G3'), ('F3', 'Ab3', 'C4'), ('G2', 'B2', 'D3'), ('Ab2', 'C3', 'Eb3'), ('F2', 'Ab2', 'C3'), ('G2', 'B2', 'D3'), ('G2', 'B2', 'D3')]
    for b in range(16):
        st = b * 9; ch = prog[b % 8]
        for q, k, v in ((0, 'doum', 0.48), (1, 'ka', 0.14), (2, 'tek', 0.26), (3, 'ka', 0.14), (4, 'tek', 0.26), (5, 'ka', 0.14), (6, 'doum', 0.4), (7, 'ka', 0.14), (8, 'tek', 0.22)): s.add(st + q, darbuka(k, v), 0.05)
        for q in (0, 2, 4, 6): strum(s, st + q, ch6_chord(ch), 0.28 if q in (0, 6) else 0.2, True, -0.3, 0.006)
        for q in (1, 3, 5, 7.5): s.add(st + q, accordion(hz(ch[1]) * 2, 0.6 * s.beat, 0.16), 0.3); s.add(st + q, accordion(hz(ch[2]) * 2, 0.6 * s.beat, 0.14), 0.3)
        s.add(st, pizz(hz(ch[0]) / 2, 0.62), 0.0); s.add(st + 6, pizz(hz(ch[2]) / 2, 0.48), 0.0)
        s.add(st, tremolo(hz(ch[0]), 9 * s.beat, 0.12), -0.1)
        if b % 4 == 1: s.add(st + 8, coins(0.09), -0.35)
    mel = [(0, 'G5', 2), (2, 'Ab5', 2), (4, 'G5', 1), (5, 'F5', 1), (6, 'Eb5', 3), (9, 'D5', 2), (11, 'Eb5', 2), (13, 'F5', 2), (15, 'G5', 3),
           (18, 'Ab5', 2), (20, 'C6', 2), (22, 'Bb5', 1), (23, 'Ab5', 1), (24, 'G5', 3), (27, 'F5', 2), (29, 'Eb5', 2), (31, 'D5', 2), (33, 'B4', 3),
           (36, 'C5', 2), (38, 'Eb5', 2), (40, 'Ab5', 2), (42, 'G5', 3), (45, 'F5', 2), (47, 'Ab5', 2), (49, 'G5', 1), (50, 'F5', 1), (51, 'Eb5', 3),
           (54, 'D5', 2), (56, 'F5', 2), (58, 'Ab5', 2), (60, 'G5', 3), (63, 'B5', 2), (65, 'D6', 2), (67, 'B5', 2), (69, 'G5', 3)]
    for p, nn, l in mel:
        s.add(p, clarinet(hz(nn) / 2 * 2, l * s.beat * 0.85, 0.4), -0.15)
        if l >= 2: s.add(p + l - 1, clarinet(hz(nn) * 9 / 8, 0.4 * s.beat, 0.2), -0.15)   # 装飾
    for p, nn, l in mel:
        s.add(72 + p, accordion(hz(nn), l * s.beat * 0.85, 0.38), 0.1); s.add(72 + p, clarinet(hz(nn) / 2, l * s.beat * 0.85, 0.28), -0.15)
        if l >= 2: mando_trem(s, 72 + p, l * 0.9, hz(nn) * 2, 0.18, 0.35)
    return s.render(0.3, 2.2)


@song('sketch_ch6_boss8_c')
def sketch_ch6_boss8_c():
    """C 処刑台の夜：重く引きずる遅い4拍子（76）。3＋3＋2の刻みで、正義の鎖が鳴るようにダルブッカとギターが重く打ち、隠密の短剣のようにマンドリンが細かくふるえる。クラリネットが厳かに裁きの旋律、後半はアコーディオンが高く（ニの和声的短音階）"""
    s = Song(76, 10)
    prog = [('D3', 'F3', 'A3'), ('D3', 'F3', 'A3'), ('Bb2', 'D3', 'F3'), ('A2', 'C#3', 'E3'), ('G2', 'Bb2', 'D3'), ('D3', 'F3', 'A3'), ('A2', 'C#3', 'E3'), ('A2', 'C#3', 'E3')]
    for b in range(10):
        st = b * 4; ch = prog[(b - 2) % 8 if b >= 2 else 0]
        for i in range(16):
            q = i * 0.25
            if i in (0, 3, 6, 8, 11, 14): s.add(st + q, darbuka('doum' if i in (0, 8) else 'tek', 0.5 if i in (0, 8) else 0.28), 0.05); strum(s, st + q, ch6_chord(ch), 0.3 if i in (0, 8) else 0.2, True, -0.3, 0.008)
            else: s.add(st + q, darbuka('ka', 0.1 if i % 2 else 0.12), 0.15)
        for q in (0, 2): s.add(st + q, pizz(hz(ch[0]) / 2, 0.64), 0.0)
        s.add(st, accordion(hz(ch[0]), 3.8 * s.beat, 0.2), 0.2); s.add(st, accordion(hz(ch[2]), 3.8 * s.beat, 0.16), 0.2)
        s.add(st, tremolo(hz(ch[0]), 4 * s.beat, 0.14), -0.1)
        mando_trem(s, st, 3.8, hz(ch[2]) * 4, 0.1, 0.35)   # 短剣のふるえ
        if b % 2 == 1: s.add(st + 3.75, coins(0.08, 2), -0.35)
    mel = [(0, 'D5', 3), (3, 'F5', 1), (4, 'E5', 2), (6, 'C#5', 2), (8, 'D5', 3), (11, 'A4', 1), (12, 'Bb4', 4), (16, 'G5', 3), (19, 'F5', 1), (20, 'E5', 2), (22, 'D5', 2), (24, 'C#5', 3), (27, 'E5', 1), (28, 'A4', 4)]
    for p, nn, l in [(0, 'D4', 4), (4, 'C#4', 4)]: s.add(p, clarinet(hz(nn), l * s.beat * 0.9, 0.3), -0.15)
    for p, nn, l in mel[:7]: s.add(8 + p, clarinet(hz(nn), l * s.beat * 0.9, 0.42), -0.15)
    for p, nn, l in mel[7:]:
        s.add(8 + p, accordion(hz(nn) * 2, l * s.beat * 0.9, 0.34), 0.1); s.add(8 + p, clarinet(hz(nn), l * s.beat * 0.9, 0.32), -0.15)
        mando_trem(s, 8 + p, l * 0.9, hz(nn) * 2, 0.16, 0.3)
    return s.render(0.34, 2.6)

# ── 6章ステージ8（裁きの広場）のボス「隠密の幹部と正義の幹部」（2026-11-10 開発者が選んだ：案A 影と鎖）──
B68_PROG = [('G2', 'Bb2', 'D3'), ('G2', 'Bb2', 'D3'), ('Eb3', 'G3', 'Bb3'), ('D3', 'F#3', 'A3'), ('C3', 'Eb3', 'G3'), ('G2', 'Bb2', 'D3'), ('D3', 'F#3', 'A3'), ('D3', 'F#3', 'A3')]
B68_HUNT = [('C3', 'Eb3', 'G3'), ('C3', 'Eb3', 'G3'), ('D3', 'F#3', 'A3'), ('D3', 'F#3', 'A3'), ('Eb3', 'G3', 'Bb3'), ('C3', 'Eb3', 'G3'), ('D3', 'F#3', 'A3'), ('D3', 'F#3', 'A3')]   # 影と鎖の追いかけっこ
B68_BUILD = [('Eb3', 'G3', 'Bb3'), ('C3', 'Eb3', 'G3'), ('D3', 'F#3', 'A3'), ('D3', 'F#3', 'A3')]
B68_MEL = [(0, 'G5', 3), (3, 'D5', 2), (5, 'Eb5', 1), (6, 'F#5', 3), (9, 'G5', 2), (11, 'A5', 1), (12, 'Bb5', 4), (16, 'A5', 1), (17, 'G5', 1), (18, 'F#5', 6),
           (24, 'Eb5', 3), (27, 'D5', 2), (29, 'C5', 1), (30, 'D5', 3), (33, 'Bb4', 2), (35, 'G4', 1), (36, 'A4', 3), (39, 'C5', 2), (41, 'Eb5', 1), (42, 'D5', 6)]


def b68_bar(s, st, ch, shadow=1.0, chain=1.0):
    for q, k, v in ((0, 'doum', 0.46), (1, 'ka', 0.14), (2, 'ka', 0.14), (3, 'tek', 0.26), (4, 'ka', 0.14), (5, 'tek', 0.2)): s.add(st + q, darbuka(k, v), 0.05)
    s.add(st, pizz(hz(ch[0]) / 2, 0.62), 0.0); s.add(st + 3, pizz(hz(ch[0]) / 2, 0.46), 0.0)
    strum(s, st, ch6_chord(ch), 0.3, True, -0.3, 0.01); strum(s, st + 3, ch6_chord(ch, 2), 0.2, True, -0.3, 0.006)
    if shadow:   # 隠密の影
        for i, j in enumerate((0, 1, 2, 1, 0, 2)): s.add(st + i, clarinet(hz(ch[j]) * 2, 0.35 * s.beat, (0.26 if i % 3 == 0 else 0.2) * shadow), -0.25)
    if chain:   # 正義の鎖を引きずる
        for q in (0, 3): s.add(st + q, accordion(hz(ch[0]), 2.6 * s.beat, 0.22 * chain), 0.2); s.add(st + q, accordion(hz(ch[1]), 2.6 * s.beat, 0.18 * chain), 0.2)
    s.add(st, tremolo(hz(ch[0]), 6 * s.beat, 0.12), -0.1)


@song('bgm_boss_ch6_s8')
def bgm_boss_ch6_s8():
    """影と鎖（6章ステージ8 裁きの広場のボス：隠密の幹部（隠し短剣）と正義の幹部（捕縛の鎖））：忍び寄る速い6拍子（6/8・8分＝288・トの和声的短音階・48小節）。闇市の灯り（タンゴ）から2秒で入れ替わり、はっきり別のリズムに。
    隠密の影＝クラリネットが低く細かく刻む、正義の鎖＝アコーディオンが重い和音を引きずる。
    1〜4 前奏（影だけ）／ 5〜12 アコーディオンの張りつめた旋律 ／ 13〜20 マンドリンのトレモロが旋律を ／ 21〜28 影と鎖の追いかけっこ（2小節ずつ、影＝クラリネットが駆け回る、鎖＝アコーディオンが毎拍叩きつける）／ 29〜32 鎖が締まるように駆け上がる ／ 33〜48 頂点（全員で旋律を2回）"""
    s = Song(288, 48, beats=6)
    plan = B68_PROG[:4] + B68_PROG * 2 + B68_HUNT + B68_BUILD + B68_PROG * 2
    for b, ch in enumerate(plan):
        st = b * 6
        if b < 4: b68_bar(s, st, ch, 1.8, 0.0)
        elif 20 <= b < 28: b68_bar(s, st, ch, 0.0, 0.0)
        else: b68_bar(s, st, ch)
        if b % 4 == 3: s.add(st + 5, coins(0.08, 2), 0.4)
    for p, nn, l in B68_MEL: s.add(24 + p, accordion(hz(nn), l * s.beat * 0.9, 0.42), 0.1)   # 5〜12
    for p, nn, l in B68_MEL: mando_trem(s, 72 + p, l * 0.92, hz(nn), 0.24, 0.3); s.add(72 + p, accordion(hz(nn) / 2, l * s.beat * 0.9, 0.3), 0.1)   # 13〜20
    for k in range(8):   # 21〜28：追いかけっこ
        st = 120 + k * 6; ch = B68_HUNT[k]
        if k // 2 % 2 == 0:   # 影
            notes = [ch[0], ch[1], ch[2], ch[1], ch[2], ch[0]] if k % 2 == 0 else [ch[2], ch[1], ch[0], ch[1], ch[0], ch[2]]
            for i, nn in enumerate(notes):
                for h in (0, 0.5): s.add(st + i + h, clarinet(hz(nn) * (4 if h else 2), 0.3 * s.beat, 0.32 if h == 0 else 0.24), -0.25)
            for i in range(12): s.add(st + i * 0.5, darbuka('ka', 0.12), -0.2)
        else:   # 鎖
            for q in range(6): s.add(st + q, accordion(hz(ch[0]), 0.8 * s.beat, 0.3), 0.2); s.add(st + q, accordion(hz(ch[1]), 0.8 * s.beat, 0.24), 0.2)
            s.add(st + 3, darbuka('doum', 0.4), 0.0)
        mando_trem(s, st, 5.6, hz(ch[2]) * 4, 0.14, 0.35)
    for k in range(4):   # 29〜32：鎖が締まる
        st = 168 + k * 6; ch = B68_BUILD[k]
        for q in range(6): s.add(st + q, accordion(hz(ch[q % 3]) * 2, 0.8 * s.beat, 0.22 + 0.02 * k), 0.2)
        mando_trem(s, st, 5.6, hz(('Bb5', 'C6', 'D6', 'F#6')[k]), 0.2, 0.35)
    for base in (192, 240):   # 33〜48：頂点
        for p, nn, l in B68_MEL:
            mando_trem(s, base + p, l * 0.92, hz(nn) * 2, 0.2, 0.3); s.add(base + p, accordion(hz(nn), l * s.beat * 0.9, 0.36), 0.1)
    return s.render(0.3, 2.2)

# ── 6章ステージ12（会長の大広間）のボス「商会の会長と4人の団長」の試作：警報の庭（3拍子・192）から2秒で入れ替わり、はっきり別のリズムに。会長は後ろで味方を強くし、団長が2人ずつ交代で前に立つ。6章の最後 ──
def b126_acc(s, st, ch, drums=1.0):   # 堂々とした4拍子の伴奏
    for q, k, v in ((0, 'doum', 0.5), (0.5, 'ka', 0.14), (1, 'tek', 0.28), (1.5, 'ka', 0.14), (2, 'ka', 0.16), (2.5, 'doum', 0.4), (3, 'tek', 0.28), (3.5, 'ka', 0.16)): s.add(st + q, darbuka(k, v * drums), 0.05)
    for q in range(4): strum(s, st + q, ch6_chord(ch), 0.3 if q % 2 == 0 else 0.22, True, -0.3, 0.008)
    s.add(st, pizz(hz(ch[0]) / 2, 0.64), 0.0); s.add(st + 2, pizz(hz(ch[2]) / 2, 0.5), 0.0)
    s.add(st, accordion(hz(ch[1]), 3.8 * s.beat, 0.14), 0.3); s.add(st, accordion(hz(ch[2]), 3.8 * s.beat, 0.12), 0.3)
    s.add(st, tremolo(hz(ch[0]), 4 * s.beat, 0.14), -0.1)
    s.add(st + 3.5, coins(0.1, 4), (-0.35, 0.35)[int(st / 4) % 2])


@song('sketch_ch6_boss12_a')
def sketch_ch6_boss12_a():
    """A 黄金の玉座：堂々とした4拍子（138）。会長の尊大な主題（付点の重い旋律）で始まり、団長たちが2人ずつ前に出るように、ステージ4のボスの旋律（力と技）とステージ8のボスの旋律（影と鎖）が4拍子に姿を変えて現れる。最後は会長の主題を全員で（ハの短調）"""
    s = Song(138, 16)
    cm, bb, fm, g, ab = ('C3', 'Eb3', 'G3'), ('Bb2', 'D3', 'F3'), ('F2', 'Ab2', 'C3'), ('G2', 'B2', 'D3'), ('Ab2', 'C3', 'Eb3')
    plan = [cm, bb, fm, g, cm, cm, ab, g, cm, cm, ab, g, cm, bb, fm, g]
    for b, ch in enumerate(plan): b126_acc(s, b * 4, ch)
    boss = [(0, 'C5', 1.5), (1.5, 'G4', 0.5), (2, 'C5', 1), (3, 'Eb5', 1), (4, 'D5', 1.5), (5.5, 'C5', 0.5), (6, 'Bb4', 1), (7, 'Ab4', 1), (8, 'G4', 1.5), (9.5, 'Ab4', 0.5), (10, 'C5', 1), (11, 'F5', 1), (12, 'Eb5', 1), (13, 'D5', 1), (14, 'G5', 2)]
    might = list(zip([0, 1, 2, 3, 5, 6, 7, 8, 9, 10], ['G4', 'C5', 'D5', 'Eb5', 'D5', 'C5', 'Ab4', 'Bb4', 'C5', 'G4'], [1, 1, 1, 2, 1, 1, 1, 1, 1, 6]))   # 力と技の旋律
    shadow = list(zip([0, 1.5, 2, 3, 4, 5.5, 6, 8, 9, 10], ['C5', 'G4', 'Ab4', 'B4', 'C5', 'D5', 'Eb5', 'D5', 'C5', 'B4'], [1.5, 0.5, 1, 1, 1.5, 0.5, 2, 1, 1, 6]))   # 影と鎖の旋律
    for p, nn, l in boss: s.add(p, accordion(hz(nn) / 2, l * s.beat * 0.9, 0.5), 0.1); s.add(p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.34), -0.15)
    for p, nn, l in might: s.add(16 + p, accordion(hz(nn), l * s.beat * 0.9, 0.44), 0.1); [s.add(16 + p + i, mandolin(hz(nn) * 2, 0.22), 0.35) for i in range(int(l))]
    for p, nn, l in shadow: s.add(32 + p, clarinet(hz(nn), l * s.beat * 0.9, 0.28), -0.15); mando_trem(s, 32 + p, l * 0.9, hz(nn) * 2, 0.16, 0.35)
    for p, nn, l in boss:
        s.add(48 + p, accordion(hz(nn), l * s.beat * 0.9, 0.42), 0.1); s.add(48 + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.32), -0.15)
        mando_trem(s, 48 + p, l * 0.9, hz(nn) * 2, 0.2, 0.3)
    return s.render(0.32, 2.4)


@song('sketch_ch6_boss12_b')
def sketch_ch6_boss12_b():
    """B 金で買えぬもの：駆け抜ける速い12拍子（12/8・8分＝372）。お金がすべての国の頂点に挑むように、ギターが休みなく分散和音で走り、金貨が雨のように降る。マンドリンのトレモロとアコーディオンが英雄的な旋律、クラリネットが下で支える（ロの短調）"""
    s = Song(372, 14, beats=12)
    plan = [('B2', 'F#3', 'B3', 'D4')] * 2 + [('B2', 'F#3', 'B3', 'D4'), ('G2', 'D3', 'G3', 'B3'), ('D3', 'A3', 'D4', 'F#4'), ('F#2', 'C#3', 'F#3', 'A#3'),
                                               ('B2', 'F#3', 'B3', 'D4'), ('G2', 'D3', 'G3', 'B3'), ('F#2', 'C#3', 'F#3', 'A#3'), ('B2', 'F#3', 'B3', 'D4'),
                                               ('B2', 'F#3', 'B3', 'D4'), ('G2', 'D3', 'G3', 'B3'), ('D3', 'A3', 'D4', 'F#4'), ('F#2', 'C#3', 'F#3', 'A#3')]
    rng = np.random.default_rng(6)
    for b, ch in enumerate(plan):
        st = b * 12
        for i in range(12): s.add(st + i, guitar(hz(ch[(0, 1, 2, 3, 2, 1)[i % 6]]), 0.32 if i % 3 == 0 else 0.24), -0.25)
        for q, k, v in ((0, 'doum', 0.5), (2, 'ka', 0.14), (3, 'tek', 0.26), (5, 'ka', 0.14), (6, 'doum', 0.42), (8, 'ka', 0.14), (9, 'tek', 0.28), (10, 'ka', 0.14), (11, 'ka', 0.16)): s.add(st + q, darbuka(k, v), 0.05)
        s.add(st, pizz(hz(ch[0]) / 2, 0.64), 0.0); s.add(st + 6, pizz(hz(ch[1]) / 2, 0.5), 0.0)
        s.add(st, tremolo(hz(ch[0]), 12 * s.beat, 0.14), -0.1)
        for q in rng.choice(12, 3, replace=False): s.add(st + q + 0.5, coins(0.07, 3), float(rng.uniform(-0.5, 0.5)))   # 金貨の雨
    for p, nn, l in [(0, 'B3', 12), (12, 'F#3', 12)]: s.add(p, clarinet(hz(nn), l * s.beat * 0.9, 0.44), -0.15)
    ph1 = [(0, 'F#5', 6), (6, 'B5', 3), (9, 'C#6', 3), (12, 'D6', 6), (18, 'C#6', 3), (21, 'B5', 3), (24, 'A5', 6), (30, 'F#5', 3), (33, 'G5', 3), (36, 'F#5', 6), (42, 'E5', 3), (45, 'C#5', 3)]
    ph2 = [(0, 'D5', 6), (6, 'F#5', 3), (9, 'B5', 3), (12, 'A5', 6), (18, 'G5', 3), (21, 'E5', 3), (24, 'F#5', 9), (33, 'A#5', 3), (36, 'B5', 12)]
    for p, nn, l in ph1: mando_trem(s, 24 + p, l * 0.92, hz(nn), 0.3, 0.2); s.add(24 + p, accordion(hz(nn) / 2, l * s.beat * 0.9, 0.34), -0.05)
    for p, nn, l in ph2: mando_trem(s, 72 + p, l * 0.92, hz(nn), 0.3, 0.2); s.add(72 + p, accordion(hz(nn), l * s.beat * 0.9, 0.34), -0.05); s.add(72 + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.26), -0.15)
    for p, nn, l in ph1: mando_trem(s, 120 + p, l * 0.92, hz(nn), 0.26, 0.2); s.add(120 + p, accordion(hz(nn), l * s.beat * 0.9, 0.36), -0.05); s.add(120 + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.26), -0.15)
    return s.render(0.3, 2.2)


@song('sketch_ch6_boss12_c')
def sketch_ch6_boss12_c():
    """C 大盤振る舞い：3＋3＋2で押し出す4拍子（160）。会長が金をばらまいて味方を強くするように、金貨が滝のように降り、ダルブッカとアコーディオンの和音が3＋3＋2で叩く。6章の主題「金貨の市場」の旋律が、ボスの重さで低く、続いて高く戻ってくる（ホのフリギア・ドミナント）"""
    s = Song(160, 16)
    for b in range(16):
        st = b * 4; ch = MKT_PROG[b % 8]
        for i in range(8):
            q = i * 0.5
            if i in (0, 3, 6): s.add(st + q, darbuka('doum' if i == 0 else 'tek', 0.5 if i == 0 else 0.32), 0.05); strum(s, st + q, ch6_chord(ch), 0.32 if i == 0 else 0.26, True, -0.3, 0.008)
            else: s.add(st + q, darbuka('ka', 0.14), 0.15)
        for q in (0, 1.5, 3): s.add(st + q, accordion(hz(ch[1]) * 2, 0.4 * s.beat, 0.2), 0.3); s.add(st + q, accordion(hz(ch[2]) * 2, 0.4 * s.beat, 0.18), 0.3)
        s.add(st, pizz(hz(ch[0]) / 2, 0.64), 0.0); s.add(st + 1.5, pizz(hz(ch[0]) / 2, 0.5), 0.0); s.add(st + 3, pizz(hz(ch[2]) / 2, 0.5), 0.0)
        s.add(st, tremolo(hz(ch[0]), 4 * s.beat, 0.14), -0.1)
        if b % 4 == 3:   # 大盤振る舞い：金貨の滝
            for i in range(6): s.add(st + 1 + i * 0.5, coins(0.08 + 0.01 * i, 4), (-0.4, 0.4)[i % 2])
    for p, nn, l in [(0, 'E4', 8), (8, 'F4', 4), (12, 'E4', 4)]: s.add(p, clarinet(hz(nn), l * s.beat * 0.9, 0.44), -0.15)
    for p, nn, l in MKT_MEL: s.add(16 + p, accordion(hz(nn) / 2, l * s.beat * 0.9, 0.52), 0.1); s.add(16 + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.34), -0.15)
    for p, nn, l in MKT_MEL:
        if l >= 1: mando_trem(s, 32 + p, l * 0.9, hz(nn) * 2, 0.24, 0.3)
        else: s.add(32 + p, mandolin(hz(nn) * 2, 0.3), 0.3)
        s.add(32 + p, accordion(hz(nn), l * s.beat * 0.9, 0.38), 0.1)
    for p, nn, l in MKT_MEL:
        if l >= 1: mando_trem(s, 48 + p, l * 0.9, hz(nn) * 2, 0.22, 0.3)
        else: s.add(48 + p, mandolin(hz(nn) * 2, 0.28), 0.3)
        s.add(48 + p, accordion(hz(nn), l * s.beat * 0.9, 0.36), 0.1); s.add(48 + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.3), -0.15)
    return s.render(0.3, 2.2)

# ── 6章ステージ12 前半（実力主義の団長と少数精鋭の団長。後ろに商会の会長）の試作：警報の庭（3拍子）から2秒で入れ替わる。3段階の1つ目 ──
# 実力主義の団長＝筋骨隆々・二刀の大剣・力とスタミナで押し切る（堂々と自信のある音）。少数精鋭の団長＝頭脳派・しなやかな長槍で距離を取る（躍動感のある音）
CH6_CHAIRMAN = [(0, 'C5', 1.5), (1.5, 'G4', 0.5), (2, 'C5', 1), (3, 'Eb5', 1), (4, 'D5', 1.5), (5.5, 'C5', 0.5), (6, 'Bb4', 1), (7, 'Ab4', 1),
                (8, 'G4', 1.5), (9.5, 'Ab4', 0.5), (10, 'C5', 1), (11, 'F5', 1), (12, 'Eb5', 1), (13, 'D5', 1), (14, 'G5', 2)]   # 会長の尊大な主題（ハの短調・4拍で1小節）
CH6_CHAIRMAN_PROG = [('C3', 'Eb3', 'G3'), ('Bb2', 'D3', 'F3'), ('F2', 'Ab2', 'C3'), ('G2', 'B2', 'D3')]
CH6_MIGHT = [(0, 'Eb5', 1.5), (1.5, 'Bb4', 0.5), (2, 'Eb5', 1), (3, 'G5', 1), (4, 'F5', 1.5), (5.5, 'Eb5', 0.5), (6, 'D5', 1), (7, 'Bb4', 1), (8, 'C5', 1.5), (9.5, 'D5', 0.5), (10, 'Eb5', 1), (11, 'G5', 1), (12, 'Bb5', 3), (15, 'G5', 1),
             (16, 'Ab5', 1.5), (17.5, 'G5', 0.5), (18, 'F5', 1), (19, 'Eb5', 1), (20, 'D5', 1.5), (21.5, 'Eb5', 0.5), (22, 'F5', 1), (23, 'D5', 1), (24, 'Eb5', 1.5), (25.5, 'D5', 0.5), (26, 'C5', 1), (27, 'B4', 1), (28, 'C5', 4)]   # 実力主義の団長の堂々とした主題
CH6_MIGHT_PROG = [('Eb3', 'G3', 'Bb3'), ('Bb2', 'D3', 'F3'), ('C3', 'Eb3', 'G3'), ('Eb3', 'G3', 'Bb3'), ('Ab2', 'C3', 'Eb3'), ('Bb2', 'D3', 'F3'), ('G2', 'B2', 'D3'), ('C3', 'Eb3', 'G3')]


def spear_leaps(s, st, ch, beats, vel=0.24, pan=0.35):   # しなやかな長槍：マンドリンが2オクターブを跳ね回る
    pat = [hz(ch[0]) * 2, hz(ch[2]) * 4, hz(ch[1]) * 2, hz(ch[0]) * 8, hz(ch[2]) * 2, hz(ch[1]) * 4]
    for i in range(int(beats * 2)): s.add(st + i * 0.5, mandolin(pat[i % 6], vel * (1.15 if i % 2 else 0.9)), pan)


@song('sketch_ch6_boss12p1_a')
def sketch_ch6_boss12p1_a():
    """A 王者の行進：胸を張って進む4拍子（132）。二刀の大剣を振るうように、ダルブッカが「ドン・ドン」と2つずつ打ち、ギターが太くかき鳴らす。会長の主題で始まり、実力主義の団長の堂々とした長調寄りの主題をアコーディオンとクラリネットが朗々と。その上を少数精鋭の団長の長槍のように、マンドリンが2オクターブを跳ね回る（ハの短調〜変ホ長調）"""
    s = Song(132, 16)
    plan = CH6_CHAIRMAN_PROG + CH6_MIGHT_PROG + CH6_CHAIRMAN_PROG
    for b, ch in enumerate(plan):
        st = b * 4
        for q, k, v in ((0, 'doum', 0.5), (0.5, 'doum', 0.4), (1, 'tek', 0.28), (1.75, 'ka', 0.14), (2, 'doum', 0.5), (2.5, 'doum', 0.4), (3, 'tek', 0.28), (3.5, 'ka', 0.16)): s.add(st + q, darbuka(k, v), 0.05)
        for q, v in ((0, 0.36), (0.5, 0.26), (2, 0.36), (2.5, 0.26)): strum(s, st + q, ch6_chord(ch), v, True, -0.3, 0.01)   # 二刀
        s.add(st, pizz(hz(ch[0]) / 2, 0.64), 0.0); s.add(st + 2, pizz(hz(ch[0]) / 2, 0.54), 0.0)
        s.add(st, accordion(hz(ch[1]), 3.8 * s.beat, 0.12), 0.3)
        s.add(st, tremolo(hz(ch[0]), 4 * s.beat, 0.14), -0.1)
        if b >= 8: spear_leaps(s, st, ch, 4)
        if b % 2 == 1: s.add(st + 3.5, coins(0.1, 4), 0.4)
    for p, nn, l in CH6_CHAIRMAN: s.add(p, accordion(hz(nn) / 2, l * s.beat * 0.9, 0.5), 0.1); s.add(p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.36), -0.15)
    for p, nn, l in CH6_MIGHT: s.add(16 + p, accordion(hz(nn), l * s.beat * 0.9, 0.34), 0.1); s.add(16 + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.32), -0.15)
    for p, nn, l in CH6_CHAIRMAN: s.add(48 + p, accordion(hz(nn), l * s.beat * 0.9, 0.38), 0.1); s.add(48 + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.3), -0.15)
    return s.render(0.3, 2.2)


@song('sketch_ch6_boss12p1_b')
def sketch_ch6_boss12p1_b():
    """B 二刀と一槍：つまずく7拍子（3＋2＋2・8分＝360）。ステージ4の幹部の「力と技」を団長の格に上げた形。頭の3つは二刀の大剣（ダルブッカとギターが2度続けて叩きつける）、残りの2＋2は長槍（マンドリンが2オクターブを跳ね上がる）。会長の主題で始まり、力と技の旋律がハの短調で（ハの短調）"""
    s = Song(360, 20, beats=7)
    prog = [('C3', 'Eb3', 'G3'), ('C3', 'Eb3', 'G3'), ('Ab2', 'C3', 'Eb3'), ('G2', 'B2', 'D3'), ('C3', 'Eb3', 'G3'), ('F2', 'Ab2', 'C3'), ('G2', 'B2', 'D3'), ('G2', 'B2', 'D3')]
    plan = CH6_CHAIRMAN_PROG + prog * 2
    for b, ch in enumerate(plan):
        st = b * 7
        for q, k, v in ((0, 'doum', 0.52), (1, 'doum', 0.44), (2, 'ka', 0.14), (3, 'tek', 0.28), (4, 'ka', 0.14), (5, 'tek', 0.28), (6, 'ka', 0.16)): s.add(st + q, darbuka(k, v), 0.05)
        strum(s, st, ch6_chord(ch), 0.36, True, -0.3, 0.01); strum(s, st + 1, ch6_chord(ch), 0.3, True, -0.3, 0.01)   # 二刀
        s.add(st, accordion(hz(ch[0]), 1.8 * s.beat, 0.26), -0.2); s.add(st + 1, accordion(hz(ch[0]), 1.6 * s.beat, 0.22), -0.2)
        s.add(st, pizz(hz(ch[0]) / 2, 0.64), 0.0); s.add(st + 1, pizz(hz(ch[0]) / 2, 0.5), 0.0); s.add(st + 5, pizz(hz(ch[2]) / 2, 0.44), 0.0)
        s.add(st, tremolo(hz(ch[0]), 7 * s.beat, 0.12), -0.1)
        if b >= 4:   # 長槍
            for i, f in enumerate([hz(ch[0]) * 2, hz(ch[2]) * 2, hz(ch[1]) * 4, hz(ch[0]) * 8]): s.add(st + 3 + i, mandolin(f, 0.24 + 0.03 * i), 0.35)
        if b % 4 == 3: s.add(st + 6, coins(0.1, 4), -0.35)
    for k, (p, nn, l) in enumerate([(0, 'C5', 3), (3, 'G4', 2), (5, 'C5', 2), (7, 'Eb5', 3), (10, 'D5', 2), (12, 'C5', 2), (14, 'Bb4', 3), (17, 'Ab4', 2), (19, 'G4', 2), (21, 'G4', 7)]):
        s.add(p, accordion(hz(nn) / 2, l * s.beat * 0.9, 0.5), 0.1); s.add(p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.36), -0.15)
    sh = {'B4': 'G4', 'E5': 'C5', 'F#5': 'D5', 'G5': 'Eb5', 'C5': 'Ab4', 'D5': 'Bb4', 'B5': 'G5', 'A5': 'F5', 'D#5': 'B4'}
    mel = [(p, sh[nn], l) for p, nn, l in B64_MEL]
    for p, nn, l in mel: s.add(28 + p, accordion(hz(nn), l * s.beat * 0.9, 0.42), 0.1); s.add(28 + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.3), -0.15)
    for p, nn, l in mel: mando_trem(s, 84 + p, l * 0.9, hz(nn) * 2, 0.22, 0.3); s.add(84 + p, accordion(hz(nn), l * s.beat * 0.9, 0.38), 0.1); s.add(84 + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.28), -0.15)
    return s.render(0.3, 2.2)


@song('sketch_ch6_boss12p1_c')
def sketch_ch6_boss12p1_c():
    """C 読み切った戦場：2つの速さが重なる6拍子（6/8・8分＝396）。少数精鋭の団長の長槍のように、マンドリンが休まず駆け回り、ダルブッカが弾む。その下で実力主義の団長が動じずに、アコーディオンとクラリネットが堂々とした主題を大きく、ゆったり歌う（スタミナで押し切る）。最後は会長の主題を全員で（ハの短調〜変ホ長調）"""
    s = Song(396, 28, beats=6)
    plan = [CH6_CHAIRMAN_PROG[k // 2] for k in range(4)] + [CH6_MIGHT_PROG[k // 2] for k in range(16)] + [CH6_CHAIRMAN_PROG[k // 2] for k in range(8)]
    for b, ch in enumerate(plan):
        st = b * 6
        for q, k, v in ((0, 'doum', 0.5), (1, 'ka', 0.14), (2, 'ka', 0.16), (3, 'tek', 0.3), (4, 'ka', 0.14), (5, 'ka', 0.18)): s.add(st + q, darbuka(k, v), 0.05)
        if b % 2 == 0: strum(s, st, ch6_chord(ch), 0.36, True, -0.3, 0.012)
        strum(s, st + 3, ch6_chord(ch, 2), 0.22, True, -0.3, 0.006)
        s.add(st, pizz(hz(ch[0]) / 2, 0.64 if b % 2 == 0 else 0.5), 0.0)
        s.add(st, tremolo(hz(ch[0]), 6 * s.beat, 0.12), -0.1)
        pat = [hz(ch[0]) * 2, hz(ch[2]) * 2, hz(ch[1]) * 4, hz(ch[0]) * 8, hz(ch[1]) * 4, hz(ch[2]) * 2]   # 長槍
        for i, f in enumerate(pat): s.add(st + i, mandolin(f, 0.26 if i in (0, 3) else 0.2), 0.35)
        if b % 4 == 3: s.add(st + 5, coins(0.1, 4), -0.35)
    for p, nn, l in [(0, 'C5', 6), (6, 'G4', 6), (12, 'Bb4', 6), (18, 'B4', 6)]: s.add(p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.4), -0.15)
    for p, nn, l in CH6_MIGHT: s.add(24 + p * 3, accordion(hz(nn) / 2, l * 3 * s.beat * 0.92, 0.46), 0.1); s.add(24 + p * 3, clarinet(hz(nn) / 2, l * 3 * s.beat * 0.92, 0.3), -0.15)   # ゆったり大きく
    for p, nn, l in CH6_CHAIRMAN: s.add(120 + p * 3, accordion(hz(nn), l * 3 * s.beat * 0.92, 0.4), 0.1); s.add(120 + p * 3, clarinet(hz(nn) / 2, l * 3 * s.beat * 0.92, 0.3), -0.15); mando_trem(s, 120 + p * 3, l * 3 * 0.9, hz(nn) * 2, 0.14, 0.2)
    return s.render(0.3, 2.2)

# ── 6章ステージ12 前半「実力主義の団長と少数精鋭の団長」（2026-11-10 開発者が選んだ：案B 二刀と一槍）──
B12_PROG = [('C3', 'Eb3', 'G3'), ('C3', 'Eb3', 'G3'), ('Ab2', 'C3', 'Eb3'), ('G2', 'B2', 'D3'), ('C3', 'Eb3', 'G3'), ('F2', 'Ab2', 'C3'), ('G2', 'B2', 'D3'), ('G2', 'B2', 'D3')]
B12_DUEL = [('Eb3', 'G3', 'Bb3'), ('Bb2', 'D3', 'F3'), ('C3', 'Eb3', 'G3'), ('Eb3', 'G3', 'Bb3'), ('Ab2', 'C3', 'Eb3'), ('Bb2', 'D3', 'F3'), ('G2', 'B2', 'D3'), ('G2', 'B2', 'D3')]   # 二刀と長槍の打ち合い（変ホ長調寄り）
B12_BUILD = [('Ab2', 'C3', 'Eb3'), ('F2', 'Ab2', 'C3'), ('G2', 'B2', 'D3'), ('G2', 'B2', 'D3')]
B12_CHAIRMAN7 = [(0, 'C5', 3), (3, 'G4', 2), (5, 'C5', 2), (7, 'Eb5', 3), (10, 'D5', 2), (12, 'C5', 2), (14, 'Bb4', 3), (17, 'Ab4', 2), (19, 'G4', 2), (21, 'G4', 7)]   # 会長の主題（7拍子の形）
B12_MEL = [(p, {'B4': 'G4', 'E5': 'C5', 'F#5': 'D5', 'G5': 'Eb5', 'C5': 'Ab4', 'D5': 'Bb4', 'B5': 'G5', 'A5': 'F5', 'D#5': 'B4'}[nn], l) for p, nn, l in B64_MEL]   # 力と技の旋律（ハの短調）


def b12_bar(s, st, ch, spear=True):
    for q, k, v in ((0, 'doum', 0.52), (1, 'doum', 0.44), (2, 'ka', 0.14), (3, 'tek', 0.28), (4, 'ka', 0.14), (5, 'tek', 0.28), (6, 'ka', 0.16)): s.add(st + q, darbuka(k, v), 0.05)
    strum(s, st, ch6_chord(ch), 0.36, True, -0.3, 0.01); strum(s, st + 1, ch6_chord(ch), 0.3, True, -0.3, 0.01)   # 二刀の大剣
    s.add(st, accordion(hz(ch[0]), 1.8 * s.beat, 0.26), -0.2); s.add(st + 1, accordion(hz(ch[0]), 1.6 * s.beat, 0.22), -0.2)
    s.add(st, pizz(hz(ch[0]) / 2, 0.64), 0.0); s.add(st + 1, pizz(hz(ch[0]) / 2, 0.5), 0.0); s.add(st + 5, pizz(hz(ch[2]) / 2, 0.44), 0.0)
    s.add(st, tremolo(hz(ch[0]), 7 * s.beat, 0.12), -0.1)
    if spear:   # しなやかな長槍
        for i, f in enumerate([hz(ch[0]) * 2, hz(ch[2]) * 2, hz(ch[1]) * 4, hz(ch[0]) * 8]): s.add(st + 3 + i, mandolin(f, 0.24 + 0.03 * i), 0.35)


@song('bgm_boss_ch6_s12')
def bgm_boss_ch6_s12():
    """二刀と一槍（6章ステージ12 前半：実力主義の団長（二刀の大剣・力とスタミナ）と少数精鋭の団長（頭脳派・しなやかな長槍）。後ろに商会の会長）：つまずく7拍子（3＋2＋2・8分＝360・ハの短調・52小節）。警報の庭（3拍子）から2秒で入れ替わる。3段階の1つ目。
    ステージ4の幹部の「力と技」を団長の格に上げた形。頭の3つは二刀の大剣（ダルブッカとギターが2度続けて叩きつける）、残りの2＋2は長槍（マンドリンが2オクターブを跳ね上がる）。
    1〜4 会長の主題 ／ 5〜12 力と技の旋律（アコーディオンとクラリネット）／ 13〜20 マンドリンのトレモロが高く重なる ／ 21〜28 二刀と長槍の打ち合い（変ホ長調寄り。二刀の小節＝アコーディオンが2つずつ叩きつけ、長槍の小節＝マンドリンが7つ跳ね回る。上でクラリネットが実力主義の団長の堂々とした主題を大きく）／ 29〜32 会長の主題の頭で盛り上げ ／ 33〜48 頂点（全員で力と技の旋律を2回。2回目は会長の主題が低く重なる）／ 49〜52 会長の主題を全員で"""
    s = Song(360, 52, beats=7)
    plan = CH6_CHAIRMAN_PROG + B12_PROG * 2 + B12_DUEL + B12_BUILD + B12_PROG * 2 + CH6_CHAIRMAN_PROG
    for b, ch in enumerate(plan):
        st = b * 7
        b12_bar(s, st, ch, spear=b >= 4 and not 20 <= b < 28)
        if b % 4 == 3: s.add(st + 6, coins(0.1, 4), -0.35)
    for p, nn, l in B12_CHAIRMAN7: s.add(p, accordion(hz(nn) / 2, l * s.beat * 0.9, 0.5), 0.1); s.add(p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.36), -0.15)   # 1〜4
    for p, nn, l in B12_MEL: s.add(28 + p, accordion(hz(nn), l * s.beat * 0.9, 0.42), 0.1); s.add(28 + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.3), -0.15)   # 5〜12
    for p, nn, l in B12_MEL: mando_trem(s, 84 + p, l * 0.9, hz(nn) * 2, 0.22, 0.3); s.add(84 + p, accordion(hz(nn), l * s.beat * 0.9, 0.38), 0.1); s.add(84 + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.28), -0.15)   # 13〜20
    might = ['Eb5', 'F5', 'G5', 'Bb5', 'Ab5', 'F5', 'D5', 'B4']
    for k in range(8):   # 21〜28：二刀と長槍の打ち合い
        st = 140 + k * 7; ch = B12_DUEL[k]
        if k % 2 == 0:
            for q in (0, 1, 3, 4): s.add(st + q, accordion(hz(ch[0]), 0.8 * s.beat, 0.3), -0.2); s.add(st + q, accordion(hz(ch[1]), 0.8 * s.beat, 0.24), -0.2)
        else:
            pat = [hz(ch[0]) * 2, hz(ch[2]) * 2, hz(ch[1]) * 4, hz(ch[0]) * 8, hz(ch[1]) * 4, hz(ch[2]) * 4, hz(ch[0]) * 8]
            for i, f in enumerate(pat): s.add(st + i, mandolin(f, 0.3 if i % 2 == 0 else 0.26), 0.35)
        s.add(st, clarinet(hz(might[k]), 6.6 * s.beat, 0.28), -0.15)
    for k, (nn, l) in enumerate([('C5', 3), ('G4', 2), ('C5', 2)]):   # 29〜32：会長の主題の頭で盛り上げ
        for r in range(4): s.add(196 + r * 7 + (0, 3, 5)[k], accordion(hz(nn) * (1 + 0.0 * r) * (2 ** (r / 12 * 2)), l * s.beat * 0.9, 0.4 + 0.03 * r), 0.1)
    for r in range(4): mando_trem(s, 196 + r * 7, 6.4, hz(('Eb5', 'F5', 'G5', 'B5')[r]), 0.24, 0.3)
    for base in (224, 280):   # 33〜48：頂点
        for p, nn, l in B12_MEL:
            mando_trem(s, base + p, l * 0.9, hz(nn) * 2, 0.22, 0.3); s.add(base + p, accordion(hz(nn), l * s.beat * 0.9, 0.38), 0.1); s.add(base + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.28), -0.15)
    for p, nn, l in B12_CHAIRMAN7 + [(28 + p, nn, l) for p, nn, l in B12_CHAIRMAN7]: s.add(280 + p, accordion(hz(nn) / 2, l * s.beat * 0.9, 0.26), -0.2)
    for p, nn, l in B12_CHAIRMAN7:   # 49〜52：会長の主題を全員で
        s.add(336 + p, accordion(hz(nn), l * s.beat * 0.9, 0.42), 0.1); s.add(336 + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.32), -0.15); mando_trem(s, 336 + p, l * 0.9, hz(nn) * 2, 0.18, 0.3)
    return s.render(0.3, 2.2)

# ── 6章ステージ12 後半（隠密の団長と正義の団長。後ろに商会の会長）の試作：前半の「二刀と一槍」から2秒で入れ替わる。3段階の2つ目（トの短調）──
# 正義の団長＝歴史の長い大所帯の4代目・歪んだ正義・鎖で耐えて捕縛する（行進・歪んだ賛美歌・鎖）。隠密の団長＝潜む団の一番の実力者・薬草と毒・自分を囮にする度胸（半音でぬるりと動く毒・急に止まる間）
G_DOWN = 2 ** (-5 / 12)   # 会長の主題をハ→トへ
CH6_JUSTICE = [(0, 'D5', 2), (2, 'G5', 1), (3, 'F#5', 1), (4, 'E5', 1), (5, 'C#5', 1), (6, 'D5', 2), (8, 'B4', 1.5), (9.5, 'C5', 0.5), (10, 'E5', 1), (11, 'G5', 1), (12, 'F#5', 2), (14, 'D5', 2),
               (16, 'Eb5', 2), (18, 'G5', 1), (19, 'Ab5', 1), (20, 'G5', 1), (21, 'C#5', 1), (22, 'D5', 2), (24, 'Bb4', 1.5), (25.5, 'A4', 0.5), (26, 'G4', 1), (27, 'C#5', 1), (28, 'D5', 4)]   # 正義の団長の歪んだ賛美歌（ト長調にファ♯とド♯の歪み、後半は短調に沈む）
CH6_JUSTICE_PROG = [('G2', 'B2', 'D3'), ('E2', 'G2', 'B2'), ('C3', 'E3', 'G3'), ('A2', 'C#3', 'E3'), ('Eb3', 'G3', 'Bb3'), ('C3', 'Eb3', 'G3'), ('G2', 'Bb2', 'D3'), ('D3', 'F#3', 'A3')]
CH6_CHAIRMAN_G = [('G2', 'Bb2', 'D3'), ('F2', 'A2', 'C3'), ('C3', 'Eb3', 'G3'), ('D3', 'F#3', 'A3')]


def poison(s, st, f, n=6, step=0.25, vel=0.24, pan=-0.3):   # 毒：クラリネットが半音でぬるりと下りて戻る
    for i in range(n):
        k = (0, -1, -2, -3, -2, -1, 0, 1)[i % 8]
        s.add(st + i * step, clarinet(f * 2 ** (k / 12), step * 1.1 * s.beat, vel * (1.1 if i == 0 else 0.85)), pan)


@song('sketch_ch6_boss12p2_a')
def sketch_ch6_boss12p2_a():
    """A 歪んだ正義：揃って進む行進の4拍子（116）。大所帯の正義の傭兵団が隊列を組むように、ダルブッカが小太鼓のように連打し、ギターが歯切れよく刻む。会長の主題のあと、正義の団長の歪んだ賛美歌をアコーディオンが厳かに。続いて隠密の団長の影と鎖の旋律をクラリネットが吹き、すき間で毒がぬるりと滴る（トの短調）"""
    s = Song(116, 16)
    plan = CH6_CHAIRMAN_G + CH6_JUSTICE_PROG + CH6_CHAIRMAN_G
    for b, ch in enumerate(plan):
        st = b * 4
        for q, k, v in ((0, 'doum', 0.5), (1, 'tek', 0.26), (1.5, 'ka', 0.14), (1.75, 'ka', 0.16), (2, 'doum', 0.42), (3, 'tek', 0.26), (3.5, 'ka', 0.16), (3.75, 'ka', 0.14)): s.add(st + q, darbuka(k, v), 0.05)
        for q in range(4): strum(s, st + q, ch6_chord(ch, 2), 0.28 if q % 2 == 0 else 0.2, True, -0.3, 0.004)
        s.add(st, pizz(hz(ch[0]) / 2, 0.64), 0.0); s.add(st + 2, pizz(hz(ch[2]) / 2, 0.5), 0.0)
        s.add(st, accordion(hz(ch[0]), 3.8 * s.beat, 0.18), 0.25); s.add(st, accordion(hz(ch[1]), 3.8 * s.beat, 0.14), 0.25)   # 鎖
        s.add(st, tremolo(hz(ch[0]), 4 * s.beat, 0.14), -0.1)
        if b % 4 == 3: s.add(st + 3.5, coins(0.09, 3), 0.4)
    for p, nn, l in CH6_CHAIRMAN: s.add(p, accordion(hz(nn) * G_DOWN, l * s.beat * 0.9, 0.46), 0.1); s.add(p, clarinet(hz(nn) * G_DOWN / 2, l * s.beat * 0.9, 0.34), -0.15)
    for p, nn, l in CH6_JUSTICE: s.add(16 + p, accordion(hz(nn), l * s.beat * 0.9, 0.42), 0.1)
    for p, nn, l in B68_MEL[:10]: s.add(32 + p / 2, clarinet(hz(nn), l / 2 * s.beat * 0.9, 0.3), -0.15)
    for t in (34.5, 37.5, 40.5, 43): poison(s, t, hz('D5'), 6, 0.25, 0.22, -0.35)
    for p, nn, l in B68_MEL[10:]: s.add(44 + p / 2 - 12, accordion(hz(nn), l / 2 * s.beat * 0.9, 0.38), 0.1); mando_trem(s, 44 + p / 2 - 12, l / 2 * 0.9, hz(nn) * 2, 0.16, 0.35)
    for p, nn, l in CH6_CHAIRMAN[8:]: s.add(48 + p - 8, accordion(hz(nn) * G_DOWN, l * s.beat * 0.9, 0.42), 0.1); s.add(48 + p - 8, clarinet(hz(nn) * G_DOWN / 2, l * s.beat * 0.9, 0.3), -0.15)
    return s.render(0.3, 2.2)


@song('sketch_ch6_boss12p2_b')
def sketch_ch6_boss12p2_b():
    """B 毒と鎖：ステージ8の幹部の「影と鎖」を団長の格に上げた忍び寄る6拍子（6/8・8分＝300）。影の刻みは半音でぬるりと動く毒の音型に、鎖は大所帯の足並みのように2度続けて引きずる重い和音に。会長の主題で始まり、影と鎖の旋律をアコーディオン、続いてマンドリンが（トの短調）"""
    s = Song(300, 20, beats=6)
    plan = [CH6_CHAIRMAN_G[k // 1] for k in range(4)] + B68_PROG * 2
    for b, ch in enumerate(plan):
        st = b * 6
        for q, k, v in ((0, 'doum', 0.5), (1, 'doum', 0.36), (2, 'ka', 0.14), (3, 'tek', 0.28), (4, 'ka', 0.14), (5, 'tek', 0.22)): s.add(st + q, darbuka(k, v), 0.05)
        s.add(st, pizz(hz(ch[0]) / 2, 0.64), 0.0); s.add(st + 3, pizz(hz(ch[0]) / 2, 0.48), 0.0)
        strum(s, st, ch6_chord(ch), 0.32, True, -0.3, 0.01); strum(s, st + 3, ch6_chord(ch, 2), 0.2, True, -0.3, 0.006)
        for q in (0, 1, 3, 4): s.add(st + q, accordion(hz(ch[0]), (0.9 if q in (0, 3) else 1.8) * s.beat, 0.2), 0.2); s.add(st + q, accordion(hz(ch[1]), (0.9 if q in (0, 3) else 1.8) * s.beat, 0.16), 0.2)   # 鎖
        poison(s, st, hz(ch[2]) * 2, 6, 1.0, 0.24 if b >= 4 else 0.34, -0.3)   # 毒の影
        s.add(st, tremolo(hz(ch[0]), 6 * s.beat, 0.12), -0.1)
        if b % 4 == 3: s.add(st + 5, coins(0.08, 2), 0.4)
    for p, nn, l in CH6_CHAIRMAN[:7]: s.add(p * 3, accordion(hz(nn) * G_DOWN, l * 3 * s.beat * 0.9, 0.46), 0.1)
    for p, nn, l in B68_MEL: s.add(24 + p, accordion(hz(nn), l * s.beat * 0.9, 0.42), 0.1)
    for p, nn, l in B68_MEL: mando_trem(s, 72 + p, l * 0.92, hz(nn), 0.26, 0.3); s.add(72 + p, accordion(hz(nn) / 2, l * s.beat * 0.9, 0.3), 0.1)
    return s.render(0.3, 2.2)


@song('sketch_ch6_boss12p2_c')
def sketch_ch6_boss12p2_c():
    """C 囮と捕縛：急に止まる4拍子（150）。隠密の団長が自分を囮にするように、3小節駆けたあと4小節目で急に音が消え、毒の一刺し（クラリネット）と鎖の一撃（アコーディオンの和音）が飛び込む。旋律は正義の団長の歪んだ賛美歌をアコーディオンが、後半は影と鎖の旋律をクラリネットとマンドリンが（トの短調）"""
    s = Song(150, 20)
    plan = CH6_CHAIRMAN_G + CH6_JUSTICE_PROG + [B68_PROG[k] for k in range(8)]
    for b, ch in enumerate(plan):
        st = b * 4; trap = b % 4 == 3 and b >= 4
        hits = ((0, 'doum', 0.5), (0.5, 'ka', 0.14), (1, 'tek', 0.28), (1.5, 'ka', 0.14), (2, 'doum', 0.42), (2.5, 'ka', 0.14), (3, 'tek', 0.28), (3.5, 'ka', 0.16))
        for q, k, v in hits:
            if trap and 0.5 <= q < 3: continue
            s.add(st + q, darbuka(k, v), 0.05)
        for q in ((0, 3, 3.5) if trap else (0, 1, 2, 3)): strum(s, st + q, ch6_chord(ch, 2), 0.3 if q in (0, 3) else 0.2, True, -0.3, 0.004)
        s.add(st, pizz(hz(ch[0]) / 2, 0.64), 0.0)
        if not trap: s.add(st + 2, pizz(hz(ch[2]) / 2, 0.5), 0.0); s.add(st, tremolo(hz(ch[0]), 4 * s.beat, 0.13), -0.1); s.add(st, accordion(hz(ch[1]), 3.8 * s.beat, 0.12), 0.3)
        else:
            poison(s, st + 1, hz(ch[2]) * 2, 6, 0.25, 0.32, -0.35)   # 毒の一刺し
            for q in (3, 3.5): s.add(st + q, accordion(hz(ch[0]) * 2, 0.4 * s.beat, 0.34), 0.2); s.add(st + q, accordion(hz(ch[1]) * 2, 0.4 * s.beat, 0.3), 0.2)   # 鎖の一撃
            s.add(st + 3, darbuka('doum', 0.5), 0.0)
    for p, nn, l in CH6_CHAIRMAN: s.add(p, accordion(hz(nn) * G_DOWN, l * s.beat * 0.9, 0.46), 0.1); s.add(p, clarinet(hz(nn) * G_DOWN / 2, l * s.beat * 0.9, 0.34), -0.15)
    for p, nn, l in CH6_JUSTICE:
        if (16 + p) % 16 >= 12 and (16 + p) % 16 < 15: continue   # 囮の間は休む
        s.add(16 + p, accordion(hz(nn), l * s.beat * 0.9, 0.44), 0.1)
    for p, nn, l in B68_MEL:
        t = 48 + p / 2
        if t % 16 >= 12.5 and t % 16 < 15: continue
        s.add(t, clarinet(hz(nn), l / 2 * s.beat * 0.9, 0.33), -0.15); mando_trem(s, t, l / 2 * 0.9, hz(nn) * 2, 0.16, 0.35)
    return s.render(0.3, 2.2)

# ── 6章ステージ12 後半「隠密の団長と正義の団長」（2026-11-10 開発者が選んだ：案A 歪んだ正義）──
B122_SHADOW_PROG = [B68_PROG[k] for k in range(6)]


def b122_bar(s, st, ch, coin=False):
    for q, k, v in ((0, 'doum', 0.5), (1, 'tek', 0.26), (1.5, 'ka', 0.14), (1.75, 'ka', 0.16), (2, 'doum', 0.42), (3, 'tek', 0.26), (3.5, 'ka', 0.16), (3.75, 'ka', 0.14)): s.add(st + q, darbuka(k, v), 0.05)
    for q in range(4): strum(s, st + q, ch6_chord(ch, 2), 0.28 if q % 2 == 0 else 0.2, True, -0.3, 0.004)
    s.add(st, pizz(hz(ch[0]) / 2, 0.64), 0.0); s.add(st + 2, pizz(hz(ch[2]) / 2, 0.5), 0.0)
    s.add(st, accordion(hz(ch[0]), 3.8 * s.beat, 0.18), 0.25); s.add(st, accordion(hz(ch[1]), 3.8 * s.beat, 0.14), 0.25)   # 鎖
    s.add(st, tremolo(hz(ch[0]), 4 * s.beat, 0.14), -0.1)
    if coin: s.add(st + 3.5, coins(0.09, 3), 0.4)


@song('bgm_boss_ch6_s12_2')
def bgm_boss_ch6_s12_2():
    """歪んだ正義（6章ステージ12 後半：隠密の団長（潜む団の一番の実力者・薬草と毒・囮になる度胸）と正義の団長（大所帯の4代目・歪んだ正義・鎖で捕縛））：揃って進む行進の4拍子（116・トの短調・28小節）。前半の「二刀と一槍」から2秒で入れ替わる。3段階のうち2つ目で、会長だけになってもこの曲のまま。
    大所帯の正義の傭兵団が隊列を組むように、ダルブッカが小太鼓のように連打し、ギターが歯切れよく刻み、アコーディオンの和音が鎖のように引きずる。
    1〜4 会長の主題（トの短調）／ 5〜12 正義の団長の歪んだ賛美歌（アコーディオンが厳かに）／ 13〜18 隠密の団長の影と鎖の旋律（クラリネット。すき間で毒が半音でぬるりと滴る）／ 19〜20 毒と鎖がぶつかる ／ 21〜28 頂点（歪んだ賛美歌を全員で。マンドリンが高く、すき間に毒）"""
    s = Song(116, 28)
    plan = CH6_CHAIRMAN_G + CH6_JUSTICE_PROG + B122_SHADOW_PROG + [B68_PROG[6], B68_PROG[7]] + CH6_JUSTICE_PROG
    for b, ch in enumerate(plan): b122_bar(s, b * 4, ch, b % 4 == 3)
    for p, nn, l in CH6_CHAIRMAN: s.add(p, accordion(hz(nn) * G_DOWN, l * s.beat * 0.9, 0.46), 0.1); s.add(p, clarinet(hz(nn) * G_DOWN / 2, l * s.beat * 0.9, 0.34), -0.15)   # 1〜4
    for p, nn, l in CH6_JUSTICE: s.add(16 + p, accordion(hz(nn), l * s.beat * 0.9, 0.56), 0.1)   # 5〜12
    for p, nn, l in B68_MEL: s.add(48 + p / 2, clarinet(hz(nn), l / 2 * s.beat * 0.9, 0.27), -0.15)   # 13〜18
    for t in (50.5, 53.5, 56.5, 59, 62.5, 65.5, 68.5, 71): poison(s, t, hz('D5'), 6, 0.25, 0.15, -0.35)
    for p, nn, l in B68_MEL[10:]: mando_trem(s, 60 + p / 2 - 12, l / 2 * 0.9, hz(nn) * 2, 0.16, 0.35)
    for k in range(2):   # 19〜20：毒と鎖がぶつかる
        st = 72 + k * 4; ch = B68_PROG[6 + k]
        poison(s, st, hz(ch[2]) * 2, 8, 0.25, 0.3, -0.35); poison(s, st + 2, hz(ch[1]) * 2, 8, 0.25, 0.26, -0.35)
        for q in (0, 1, 2, 3, 3.5): s.add(st + q, accordion(hz(ch[0]) * 2, 0.4 * s.beat, 0.3), 0.2); s.add(st + q, accordion(hz(ch[1]) * 2, 0.4 * s.beat, 0.26), 0.2)
    for p, nn, l in CH6_JUSTICE:   # 21〜28：頂点
        s.add(80 + p, accordion(hz(nn), l * s.beat * 0.9, 0.38), 0.1); s.add(80 + p, clarinet(hz(nn) / 2, l * s.beat * 0.9, 0.28), -0.15)
        mando_trem(s, 80 + p, l * 0.9, hz(nn) * 2, 0.18, 0.3)
    for t in (95, 111): poison(s, t, hz('D5'), 4, 0.25, 0.2, -0.35)
    return s.render(0.3, 2.2)

# ━━━━━━━━━━ 7章（流刑の島）の楽器（2026-11-10）：過酷な島で生き抜く力強さ。流された人々の子孫が、木と骨と皮と弦で作った物 ━━━━━━━━━━
def logdrum(f, vel=0.3):
    """割れ目太鼓：くり抜いた丸太の割れ目を叩く、低く音程のある「ボコッ」。木の胴が鳴る"""
    import make_se
    d = 0.7; n = n_of(d); t = np.arange(n) / SR
    fb = f * (1 + 0.04 * np.exp(-t / 0.01))
    x = np.sin(2 * np.pi * np.cumsum(fb) / SR) * np.exp(-t / 0.2)
    x += 0.35 * np.sin(2 * np.pi * np.cumsum(fb * 2.32) / SR + 0.7) * np.exp(-t / 0.07)
    x += 0.12 * np.sin(2 * np.pi * np.cumsum(fb * 3.9) / SR + 1.9) * np.exp(-t / 0.03)
    x[:n_of(0.012)] += lp(noise(0.012), 900, 2) * 0.5
    x *= np.clip(t / 0.0015, 0, 1)
    x = make_se.tame(x, 10)
    return lp(x, 3500, 2) / (np.abs(x).max() + 1e-9) * vel


def balafon(f, vel=0.3):
    """木琴（バラフォン）：木の板を叩く硬い音。下に吊ったひょうたんの膜が「ビリッ」と震える"""
    import make_se
    d = 1.0; n = n_of(d); t = np.arange(n) / SR
    tau = 0.32 * (300 / f) ** 0.3
    x = np.sin(2 * np.pi * f * t) * np.exp(-t / tau)
    x += 0.3 * np.sin(2 * np.pi * f * 3.93 * t + 0.5) * np.exp(-t / (tau * 0.25))
    x += 0.07 * np.sin(2 * np.pi * f * 9.5 * t + 1.3) * np.exp(-t / (tau * 0.1))
    buzz = bp(np.tanh(9 * x) - np.tanh(x), 250, 1800) * np.exp(-t / (tau * 0.6)) * 0.35   # ひょうたんの膜
    click = np.zeros(n); click[:n_of(0.006)] = lp(noise(0.006), 2500, 2) * 0.35
    x = (x + buzz + click) * np.clip(t / 0.001, 0, 1)
    x = make_se.tame(x, 12)
    return lp(x, 4500, 2) / (np.abs(x).max() + 1e-9) * vel


def didgeridoo(f, dur, vel=0.3, rate=2.0, depth=1.0):
    """唸る木の筒（ディジュリドゥ）：唇の震え（少しずつ揺らぐパルス）を長い木の筒が響かせ、口の形で「ウォンウォン」と唸る持続音。口の動きは不規則、息の音と、ときどき息つぎで一瞬落ちる"""
    import make_se
    d = dur + 0.3; n = n_of(d); t = np.arange(n) / SR

    def wander(hz_, k=1.0):   # なめらかで不規則な揺れ（-1〜1）
        w = lp(rng.standard_normal(n), hz_, 2)
        return w / (np.abs(w).max() + 1e-9) * k
    pitch = f * (1 + 0.006 * wander(1.5) + 0.002 * wander(7))
    ph = np.cumsum(pitch) / SR
    pulse = (0.5 + 0.5 * np.cos(2 * np.pi * ph)) ** 40   # 唇が短く開いて閉じる（鋭いほど上の響きが出る）
    pulse = (pulse - pulse.mean()) * (1 + 0.08 * wander(9))
    mouth = np.clip(0.5 + 0.5 * (0.6 * np.sin(2 * np.pi * rate * t + rng.uniform(0, 6.3)) * depth + 0.5 * wander(rate * 1.3)), 0, 1)   # 口の形（拍に合わせつつ不規則）
    body = lp(pulse, 260, 2) * 0.5   # 筒の太い鳴り
    oo = bp(pulse, 380, 720, 2); aa = bp(pulse, 750, 1250, 2); ee = bp(pulse, 1300, 2000, 2) * 0.5   # 口の響き
    out = body + oo * (1 - mouth) * 1.3 + aa * mouth * 1.6 + ee * mouth ** 2
    out += bp(pink(d), 200, 1400) * 0.05 * (1 + 0.5 * mouth)   # 息
    out = np.tanh(out * 1.6) / 1.6   # 木の筒の少しのざらつき
    env = np.clip(t / 0.12, 0, 1) * np.clip((d - t) / 0.3, 0, 1)
    for tb in np.arange(rng.uniform(2.5, 4.0), d - 1.0, rng.uniform(3.5, 5.0)):   # 息つぎ
        env *= 1 - 0.55 * np.exp(-((t - tb) / 0.09) ** 2)
    out = make_se.tame(out * env, 12)
    out = lp(out, 2800, 2)
    return out / (np.percentile(np.abs(out), 99.5) + 1e-9) * vel * 0.9   # 唸りの芯が細いので、とがった山ではなく全体の大きさでそろえる


def berimbau(f, vel=0.3, kind='open'):
    """弓の弦（ビリンバウ）：1本の弦を張った弓を棒で打つ「ビョン」。ひょうたんを胸から離すと響きが開く。kind：open（開いた音）・press（石を当てて上がる音）・mute（石を軽く当てた「チッ」）"""
    import make_se
    if kind == 'mute':
        d = 0.12; n = n_of(d); t = np.arange(n) / SR
        x = bp(noise(d), 500, 1800) * np.exp(-t / 0.025) * 0.8 + np.sin(2 * np.pi * f * 1.12 * t) * np.exp(-t / 0.02) * 0.5
    else:
        if kind == 'press': f *= 2 ** (2 / 12)
        d = 1.1; n = n_of(d); t = np.arange(n) / SR
        fb = f * (1 + 0.012 * np.exp(-t / 0.03))
        ph = 2 * np.pi * np.cumsum(fb) / SR
        wah = 0.5 + 0.5 * np.sin(2 * np.pi * 3.0 * t - 1.6)   # ひょうたんの開け閉め
        x = np.zeros(n)
        for k in range(1, 16):
            if f * k > 4000: break
            a = 1 / k ** 0.8 * (1 + (wah * 1.2 if 3 <= k <= 8 else 0))
            x += a * np.sin(k * ph + rng.uniform(0, 6.3)) * np.exp(-t / (0.5 / (1 + 0.25 * k)))
        x[:n_of(0.008)] += lp(noise(0.008), 1500, 2) * 0.6
    x *= np.clip(t / 0.001, 0, 1)
    x = make_se.tame(x, 12)
    return lp(x, 4000, 2) / (np.abs(x).max() + 1e-9) * vel


def bone_rattle(vel=0.1, dur=0.14):
    """骨の鳴子：獣の骨を束ねて振る、乾いた「カラカラッ」（中が空洞の硬い板が何度もぶつかる）。2章の木の実の鳴子より低く硬い"""
    import make_se
    n = n_of(dur + 0.08)
    out = np.zeros(n)
    for j in range(6):
        o = n_of(rng.uniform(0, dur)); x = make_se.plate(0.07, rng.uniform(950, 1450), 0.009, 1.0, 10) * rng.uniform(0.5, 1.0)
        m = min(len(x), n - o); out[o:o + m] += x[:m]
    out = make_se.tame(out, 12)
    return lp(out, 3500, 2) / (np.abs(out).max() + 1e-9) * vel


def stomp(vel=0.4):
    """戦士の足踏み：大勢が地面を踏みしめる、重く大きな「ドッ」（地面が揺れる低い響きと、土を踏む音）"""
    d = 0.5; n = n_of(d); t = np.arange(n) / SR
    f = 48 * (1 + 0.6 * np.exp(-t / 0.025))
    x = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.18)
    x += 0.5 * np.sin(2 * np.pi * np.cumsum(f * 2.5) / SR) * np.exp(-t / 0.05)
    for j in range(4):   # 大勢の足が少しずれる
        o = n_of(rng.uniform(0, 0.02)); m = n - o
        x[o:] += lp(noise(d)[:m], 500, 2) * np.exp(-t[:m] / 0.025) * 0.35
    x *= np.clip(t / 0.002, 0, 1)
    return x / (np.abs(x).max() + 1e-9) * vel * 1.4


def clap(vel=0.2):
    """戦士の手拍子（クラップ）：大勢の手が少しずれて「パパパンッ」と重なり、広場に響きが残る。耳に刺さる帯は抑える"""
    import make_se
    d = 0.45; n = n_of(d); t = np.arange(n) / SR
    out = np.zeros(n)
    for j, o_ms in enumerate((0, 9, 17, 26)):   # 短い破裂を重ねる
        o = n_of(o_ms / 1000 + rng.uniform(0, 0.002)); m = n - o
        out[o:] += bp(noise(d)[:m], 750, 1900) * np.exp(-t[:m] / 0.006) * (0.8 if j < 3 else 1.0)
    o = n_of(0.026); m = n - o
    out[o:] += bp(noise(d)[:m], 700, 1700) * np.exp(-t[:m] / 0.07) * 0.6   # 響きの尾
    out += np.sin(2 * np.pi * 230 * t) * np.exp(-t / 0.02) * 0.25   # 手のひらの厚み
    out = sfxlib.room(out, 0.28, 0.3)[:n]
    out = make_se.tame(out, 14)
    return lp(out, 3200, 2) / (np.abs(out).max() + 1e-9) * vel * 1.6


BELL12 = (0, 2, 4, 5, 7, 9, 11)   # 12拍の決まった刻み（3と2が重なる）


@song('sketch_ch7_instruments')
def sketch_ch7_instruments():
    """7章の楽器の紹介：割れ目太鼓 → 木琴（バラフォン）→ 唸る木の筒 → 弓の弦 → 骨の鳴子・足踏み・手拍子 → 唸る木の筒と足踏み → 全部で（イの短い五音・120）"""
    s = Song(120, 16)
    for i, (q, f) in enumerate([(0, 110), (0.75, 147), (1.5, 110), (2, 165), (3, 147), (3.5, 110), (4, 110), (4.75, 147), (5.5, 196), (6, 165), (7, 110)]): s.add(q, logdrum(f * 2, 0.75), 0.0)   # 1〜2 割れ目太鼓
    mel = [(0, 'A4', 0.5), (0.5, 'C5', 0.5), (1, 'D5', 1), (2, 'E5', 0.5), (2.5, 'G5', 0.5), (3, 'E5', 1), (4, 'D5', 0.5), (4.5, 'C5', 0.5), (5, 'A4', 1), (6, 'G4', 1), (7, 'A4', 1)]
    for p, nn, l in mel: s.add(8 + p, balafon(hz(nn), 0.6), 0.0)   # 3〜4 木琴
    s.add(16, didgeridoo(hz('A1') * 2, 7.6 * s.beat, 0.9), 0.0)   # 5〜6 唸る木の筒
    for k, (q, kd) in enumerate([(0, 'open'), (0.5, 'mute'), (1, 'mute'), (1.5, 'press'), (2, 'open'), (3, 'mute'), (3.5, 'open')] * 2): s.add(24 + (k // 7) * 4 + q, berimbau(hz('A2'), 0.95, kd), 0.0)   # 7〜8 弓の弦
    for b in range(2):   # 9〜10 骨の鳴子・足踏み・手拍子
        st = 32 + b * 4
        for q in (0, 1): s.add(st + q, stomp(0.6), 0.0)
        s.add(st + 2, clap(0.72), 0.0); s.add(st + 3, stomp(0.5), 0.0); s.add(st + 3.5, clap(0.55), 0.0)
        for q in (0.5, 1.5, 2.5, 3.5): s.add(st + q, bone_rattle(0.9), 0.3)
    s.add(40, didgeridoo(hz('A1') * 2, 7.6 * s.beat, 0.7, 2.0), 0.0)   # 11〜12 唸る木の筒と足踏み
    for q in (0, 1, 3, 4, 5, 7): s.add(40 + q, stomp(0.5), 0.0)
    prog = [('A2', 'C3', 'E3'), ('G2', 'B2', 'D3'), ('F2', 'A2', 'C3'), ('G2', 'B2', 'D3')]
    for b in range(4):   # 13〜16 全部
        st = 48 + b * 4; ch = prog[b]
        for q in (0, 1): s.add(st + q, stomp(0.42), 0.0)
        s.add(st + 2, clap(0.26), 0.1); s.add(st + 3, stomp(0.36), 0.0)
        for q, f in ((0, 110), (0.75, 147), (1.5, 110), (2.5, 165), (3, 147)): s.add(st + q, logdrum(f, 0.34), -0.3)
        for q in (0.5, 1.5, 2.5, 3.5): s.add(st + q, bone_rattle(0.12), 0.35)
        for q, kd in ((0, 'open'), (1, 'mute'), (1.5, 'press'), (3, 'mute')): s.add(st + q, berimbau(hz(ch[0]), 0.26, kd), -0.2)
        s.add(st, pizz(hz(ch[0]) / 2, 0.5), 0.0)
    s.add(48, didgeridoo(hz('A1'), 15.6 * s.beat, 0.3), 0.0)
    for p, nn, l in mel * 1: s.add(48 + p, balafon(hz(nn), 0.42), 0.2); s.add(56 + p, balafon(hz(nn) * (2 if p >= 4 else 1), 0.42), 0.2)
    return s.render(0.26, 2.0)


@song('sketch_ch7_beach')
def sketch_ch7_beach():
    """流刑の浜（見本）：流刑船が着く黒い砂の浜。割れ目太鼓が12拍の決まった刻み（3と2が重なる）を打ち、足踏みが4つ、唸る木の筒が低く続き、木琴が五音の旋律。波の音（イの短い五音）"""
    s = Song(330, 8, beats=12)
    prog = [('A2', 'C3', 'E3'), ('A2', 'C3', 'E3'), ('G2', 'B2', 'D3'), ('E2', 'G2', 'B2')]
    for b in range(8):
        st = b * 12; ch = prog[b % 4]
        for q in BELL12: s.add(st + q, logdrum(hz(ch[0]) * 2 * (1.5 if q in (4, 9) else 1), 0.28), -0.25)
        for q in (0, 3, 6, 9): s.add(st + q, stomp(0.44 if q == 0 else 0.34), 0.0)
        s.add(st + 6, clap(0.2), 0.15)
        s.add(st, pizz(hz(ch[0]) / 2, 0.55), 0.0)
    s.add(0, didgeridoo(hz('A1'), 96 * s.beat, 0.26, 1.4), 0.0)
    mel = [(0, 'E5', 3), (3, 'D5', 2), (5, 'C5', 1), (6, 'A4', 6), (12, 'C5', 2), (14, 'D5', 1), (15, 'E5', 3), (18, 'G5', 3), (21, 'E5', 3),
           (24, 'D5', 3), (27, 'B4', 3), (30, 'D5', 3), (33, 'E5', 3), (36, 'B4', 6), (42, 'G4', 3), (45, 'A4', 3)]
    for base in (0, 48):
        for p, nn, l in mel:
            for r in range(max(1, l // 3)): s.add(base + p + r * 3, balafon(hz(nn) * (2 if base == 48 else 1), 0.42 if r == 0 else 0.3), 0.15)
    s.add(0, waves(96 * s.beat, 0.06, 6.0), 0.0)
    return s.render(0.3, 2.2)


@song('sketch_ch7_jungle')
def sketch_ch7_jungle():
    """密林と湿地（見本）：巨大なシダの密林・霧の湿地・濁った川。木琴が細かく同じ音型を回し、骨の鳴子がざわめき、割れ目太鼓が遠くの合図のように低く呼び交わす。唸る木の筒がうねり、ときどき鳥としずく（ニのドリア）"""
    s = Song(116, 8)
    prog = [('D3', 'F3', 'A3'), ('D3', 'F3', 'A3'), ('C3', 'E3', 'G3'), ('A2', 'C3', 'E3')]
    ost = ['D4', 'A4', 'F4', 'C5', 'A4', 'F4', 'E4', 'A4']
    for b in range(8):
        st = b * 4; ch = prog[b % 4]; sh = hz(ch[0]) / hz('D3')
        for i, nn in enumerate(ost): s.add(st + i * 0.5, balafon(hz(nn) * sh, 0.24 if i % 2 else 0.3), -0.2)
        for q in (0.25, 1.25, 2.25, 2.75, 3.25): s.add(st + q, bone_rattle(0.1), 0.35)
        for q, f in ((0, 1.0), (1.5, 1.0), (2, 1.33)): s.add(st + q, logdrum(hz(ch[0]) * f, 0.36), 0.25)   # 呼びかけ
        if b % 2 == 1:
            for q, f in ((2.5, 1.5), (3, 1.33), (3.5, 1.0)): s.add(st + q, logdrum(hz(ch[0]) * f, 0.3), -0.35)   # 答え
        s.add(st, pizz(hz(ch[0]) / 2, 0.5), 0.0)
        if b % 4 == 1: s.add(st + 2.5, bird(0.04), 0.5)
        if b % 4 == 3: s.add(st + 1, drip(0.05), -0.4)
    s.add(0, didgeridoo(hz('D2'), 32 * s.beat, 0.24, 0.8, 1.2), 0.0)
    mel = [(0, 'A4', 2), (2, 'C5', 1), (3, 'D5', 1), (4, 'E5', 3), (7, 'D5', 1), (8, 'C5', 2), (10, 'A4', 2), (12, 'G4', 2), (14, 'A4', 2)]
    for p, nn, l in mel: s.add(8 + p, berimbau(hz(nn) / 2, 0.3, 'open'), 0.1); s.add(8 + p + 0.5, berimbau(hz(nn) / 2, 0.16, 'mute'), 0.1)
    return s.render(0.32, 2.4)


@song('sketch_ch7_village')
def sketch_ch7_village():
    """戦士の村（見本・章の基本の曲の候補）：木の柵と見張り台の村。島の戦士たちが足踏み2つと手拍子で地面を揺らし、割れ目太鼓が力強く、弓の弦が刻む。木琴が太い旋律を打ち鳴らし、唸る木の筒が支える（ホの短い五音）"""
    s = Song(132, 8)
    prog = [('E2', 'G2', 'B2'), ('E2', 'G2', 'B2'), ('D3', 'F#3', 'A3'), ('C3', 'E3', 'G3')]
    for b in range(8):
        st = b * 4; ch = prog[b % 4]
        for q in (0, 1): s.add(st + q, stomp(0.5), 0.0)
        s.add(st + 2, clap(0.3), 0.1); s.add(st + 3, stomp(0.42), 0.0); s.add(st + 3.5, stomp(0.32), 0.0)
        for q, f in ((0, 1.0), (0.75, 1.5), (1.5, 1.0), (2, 1.33), (2.5, 1.5), (3, 1.0)): s.add(st + q, logdrum(hz(ch[0]) * 2 * f, 0.32), -0.3)
        for q, kd in ((0, 'open'), (0.5, 'mute'), (1, 'mute'), (1.5, 'press'), (2, 'open'), (3, 'mute'), (3.5, 'open')): s.add(st + q, berimbau(hz(ch[0]), 0.24, kd), 0.3)
        s.add(st, pizz(hz(ch[0]) / 2, 0.55), 0.0)
    s.add(0, didgeridoo(hz('E1') * 2, 32 * s.beat, 0.24, 2.2), 0.0)
    mel = [(0, 'E5', 1), (1, 'G5', 1), (2, 'A5', 1.5), (3.5, 'G5', 0.5), (4, 'E5', 1), (5, 'D5', 1), (6, 'E5', 2), (8, 'B4', 1), (9, 'D5', 1), (10, 'E5', 1.5), (11.5, 'D5', 0.5), (12, 'B4', 1), (13, 'A4', 1), (14, 'B4', 2)]
    for base in (0, 16):
        for p, nn, l in mel:
            for r in range(max(1, int(l))): s.add(base + p + r, balafon(hz(nn), 0.46 if r == 0 else 0.3), 0.1)
            s.add(base + p, balafon(hz(nn) / 2, 0.24), -0.1)
    return s.render(0.28, 2.0)


@song('sketch_ch7_volcano')
def sketch_ch7_volcano():
    """黒曜の崖と火山（見本）：黒く光る岩と溶岩の川。重い6拍子（6/8・8分＝228）で、足踏みと割れ目太鼓の低い音が地響きのように、唸る木の筒が低くうなり、木琴が暗い旋律。ときどき地鳴り（ハのフリギア）"""
    s = Song(228, 10, beats=6)
    prog = [('C3', 'Eb3', 'G3'), ('C3', 'Eb3', 'G3'), ('Db3', 'F3', 'Ab3'), ('C3', 'Eb3', 'G3'), ('Bb2', 'Db3', 'F3')]
    for b in range(10):
        st = b * 6; ch = prog[b % 5]
        s.add(st, stomp(0.55), 0.0); s.add(st + 3, stomp(0.44), 0.0); s.add(st + 5, stomp(0.3), 0.0)
        for q, f in ((0, 1.0), (2, 1.0), (3, 1.19), (4, 1.0)): s.add(st + q, logdrum(hz(ch[0]) * f, 0.4), -0.2)
        s.add(st + 1.5, bone_rattle(0.1), 0.35); s.add(st + 4.5, bone_rattle(0.1), 0.35)
        s.add(st, pizz(hz(ch[0]) / 2, 0.6), 0.0); s.add(st, tremolo(hz(ch[0]), 6 * s.beat, 0.14), -0.1)
        if b % 5 == 4: s.add(st, rumble(3.0, 0.3), 0.0)
    s.add(0, didgeridoo(hz('C2'), 60 * s.beat, 0.3, 1.2, 1.4), 0.0)
    mel = [(0, 'C5', 3), (3, 'Db5', 3), (6, 'C5', 2), (8, 'Bb4', 1), (9, 'G4', 3), (12, 'Ab4', 3), (15, 'G4', 2), (17, 'F4', 1), (18, 'Eb4', 3), (21, 'Db4', 3), (24, 'C4', 6)]
    for base in (0, 30):
        for p, nn, l in mel:
            for r in range(max(1, l // 2)): s.add(base + p + r * 2, balafon(hz(nn) * (2 if base else 1), 0.44 if r == 0 else 0.3), 0.1)
    return s.render(0.34, 2.6)


@song('sketch_ch7_prison')
def sketch_ch7_prison():
    """囚人の採石場と監獄の跡（見本）：石切り場と鎖、崩れた石の監獄。弓の弦が「ビョン・チッチッ・ビョン」と刻み、2拍目と4拍目で割れ目太鼓が石を打つように鳴り、足踏みが重く。はじく低い弦が歩き、木琴が低く暗い旋律（トの短調）"""
    s = Song(100, 8)
    walk = ['G2', 'Bb2', 'C3', 'D3', 'Eb3', 'D3', 'C3', 'A2']
    for b in range(8):
        st = b * 4
        for q, kd in ((0, 'open'), (0.5, 'mute'), (1, 'mute'), (1.5, 'press'), (2, 'open'), (2.75, 'mute'), (3, 'mute'), (3.5, 'open')): s.add(st + q, berimbau(hz('G2'), 0.32, kd), -0.2)
        for q in (1, 3): s.add(st + q, logdrum(hz('G2'), 0.3), 0.3)   # 石を打つように
        s.add(st, stomp(0.5), 0.0); s.add(st + 2, stomp(0.42), 0.0)
        for q in range(4): s.add(st + q, pizz(hz(walk[(b * 4 + q) % 8]) / 2, 0.55 if q == 0 else 0.42), 0.0)
        s.add(st + 2.5, logdrum(hz('G2') * 2, 0.28), 0.2)
    mel = [(0, 'G4', 1.5), (1.5, 'Bb4', 0.5), (2, 'C5', 1), (3, 'D5', 1), (4, 'Eb5', 2), (6, 'D5', 2), (8, 'C5', 1.5), (9.5, 'Bb4', 0.5), (10, 'A4', 1), (11, 'F#4', 1), (12, 'G4', 4)]
    for base in (0, 16):
        for p, nn, l in mel:
            for r in range(max(1, int(l))): s.add(base + p + r, balafon(hz(nn) * (1 if base == 0 else 2), 0.46 if r == 0 else 0.3), 0.1)
    s.add(0, didgeridoo(hz('G1'), 32 * s.beat, 0.2, 1.0, 0.8), 0.0)
    return s.render(0.32, 2.4)

# ── 7章ステージ1（流刑の浜）の試作：流刑船が着く黒い砂の浜。棍棒の戦士・投石の戦士。7章の始まり ──
@song('sketch_ch7_beach_a')
def sketch_ch7_beach_a():
    """A 流刑船の着く浜：12拍の決まった刻み（12/8・8分＝330）。割れ目太鼓が3と2の重なる刻みを打ち、足踏みが4つ、手拍子が後ろで。木琴が五音の旋律を歌い、後半は弓の弦が答え、最後は木琴が高く。唸る木の筒と波（イの短い五音）"""
    s = Song(330, 12, beats=12)
    prog = [('A2', 'C3', 'E3'), ('A2', 'C3', 'E3'), ('G2', 'B2', 'D3'), ('E2', 'G2', 'B2')]
    for b in range(12):
        st = b * 12; ch = prog[b % 4]
        for q in BELL12: s.add(st + q, logdrum(hz(ch[0]) * 2 * (1.5 if q in (4, 9) else 1), 0.3), -0.25)
        for q in (0, 3, 6, 9): s.add(st + q, stomp(0.46 if q in (0, 6) else 0.36), 0.0)
        for q in (3, 9): s.add(st + q, clap(0.3), 0.15)
        s.add(st, pizz(hz(ch[0]) / 2, 0.55), 0.0)
        if b >= 8:
            for q in (1, 5, 7, 11): s.add(st + q, bone_rattle(0.12), 0.35)
    s.add(0, didgeridoo(hz('A1') * 2, 144 * s.beat, 0.24, 1.4), 0.0)
    mel = [(0, 'E5', 3), (3, 'D5', 2), (5, 'C5', 1), (6, 'A4', 6), (12, 'C5', 2), (14, 'D5', 1), (15, 'E5', 3), (18, 'G5', 3), (21, 'E5', 3),
           (24, 'D5', 3), (27, 'B4', 3), (30, 'D5', 3), (33, 'E5', 3), (36, 'B4', 6), (42, 'G4', 3), (45, 'A4', 3)]
    for k, base in enumerate((0, 48, 96)):
        for p, nn, l in mel:
            for r in range(max(1, l // 3)): s.add(base + p + r * 3, balafon(hz(nn) * (2 if k == 2 else 1), 0.42 if r == 0 else 0.28), 0.15)
    for p, nn, l in [(3, 'A3', 3), (9, 'E3', 3), (15, 'C4', 3), (21, 'A3', 3), (27, 'G3', 3), (33, 'D3', 3), (39, 'E3', 3), (45, 'E3', 3)]:
        s.add(48 + p, berimbau(hz(nn), 0.34, 'open'), -0.2); s.add(48 + p + 1, berimbau(hz(nn), 0.18, 'mute'), -0.2)
    s.add(0, waves(144 * s.beat, 0.05, 6.0), 0.0)
    return s.render(0.3, 2.2)


@song('sketch_ch7_beach_b')
def sketch_ch7_beach_b():
    """B 棍棒の戦士：浜で待ち構える島の戦士たち。荒々しい4拍子（144）で、足踏み2つとクラップが砂を揺らし、割れ目太鼓が投げた石のように高く飛び、弓の弦が刻む。木琴が太く打ち鳴らす旋律、唸る木の筒が拍ごとに唸る（ホの短い五音）"""
    s = Song(144, 16)
    prog = [('E2', 'G2', 'B2'), ('E2', 'G2', 'B2'), ('D3', 'F#3', 'A3'), ('C3', 'E3', 'G3')]
    for b in range(16):
        st = b * 4; ch = prog[b % 4]
        for q in (0, 1): s.add(st + q, stomp(0.52), 0.0)
        s.add(st + 2, clap(0.36), 0.1); s.add(st + 3, stomp(0.44), 0.0); s.add(st + 3.5, stomp(0.32), 0.0)
        if b >= 12: s.add(st + 1.5, clap(0.24), -0.1); s.add(st + 3.5, clap(0.24), -0.1)
        for q, f in ((0, 1.0), (0.75, 1.0), (1.5, 1.5), (2.5, 2.0), (3, 1.0)): s.add(st + q, logdrum(hz(ch[0]) * 2 * f, 0.3 if f < 2 else 0.24), -0.3)   # 投石のように高く
        for q, kd in ((0, 'open'), (0.5, 'mute'), (1, 'mute'), (1.5, 'press'), (2, 'open'), (3, 'mute'), (3.5, 'open')): s.add(st + q, berimbau(hz(ch[0]), 0.22, kd), 0.3)
        s.add(st, pizz(hz(ch[0]) / 2, 0.58), 0.0)
        s.add(st, didgeridoo(hz(ch[0]) * 2, 3.8 * s.beat, 0.18, 2.4), 0.0)
    mel = [(0, 'E5', 1), (1, 'G5', 1), (2, 'A5', 1.5), (3.5, 'G5', 0.5), (4, 'E5', 1), (5, 'D5', 1), (6, 'E5', 2), (8, 'B4', 1), (9, 'D5', 1), (10, 'E5', 1.5), (11.5, 'D5', 0.5), (12, 'B4', 1), (13, 'A4', 1), (14, 'B4', 2)]
    for k, base in enumerate((16, 32, 48)):
        for p, nn, l in mel:
            for r in range(max(1, int(l))): s.add(base + p + r, balafon(hz(nn) * (2 if k == 2 else 1), 0.44 if r == 0 else 0.3), 0.1)
            s.add(base + p, balafon(hz(nn) / 2, 0.26), -0.1)
    for k, nn in enumerate(['E4', 'G4', 'A4', 'B4']):
        for q, v in ((0, 0.56), (1, 0.4), (2, 0.48), (2.5, 0.36), (3, 0.4)): s.add(k * 4 + q, balafon(hz(nn) * (2 if q == 2.5 else 1), v), 0.1)
    return s.render(0.28, 2.0)


@song('sketch_ch7_beach_c')
def sketch_ch7_beach_c():
    """C 黒い砂の呼び交わし：波打ち際を進む6拍子（6/8・8分＝300）。木琴が1小節で呼びかけると、戦士たちが足踏みとクラップをそろえて答える。唸る木の筒が拍ごとに脈打ち、割れ目太鼓が支え、後半は弓の弦も加わって呼びかけを2人で（ニの短い五音）"""
    s = Song(300, 20, beats=6)
    prog = [('D3', 'F3', 'A3'), ('D3', 'F3', 'A3'), ('C3', 'E3', 'G3'), ('A2', 'C3', 'E3')]
    calls = [[('D5', 0), ('F5', 1), ('G5', 2), ('A5', 3)], [('C6', 0), ('A5', 1.5), ('G5', 3)], [('F5', 0), ('G5', 1), ('A5', 2), ('C6', 3), ('A5', 4)], [('G5', 0), ('E5', 1.5), ('D5', 3)]]
    for b in range(20):
        st = b * 6; ch = prog[(b // 2) % 4]
        s.add(st, pizz(hz(ch[0]) / 2, 0.58), 0.0)
        for q in (0, 3): s.add(st + q, logdrum(hz(ch[0]), 0.34), -0.25)
        s.add(st, didgeridoo(hz(ch[0]), 5.6 * s.beat, 0.2, 2.0), 0.0)
        if b % 2 == 0 and b >= 2:   # 呼びかけ
            for nn, q in calls[(b // 2) % 4]:
                s.add(st + q, balafon(hz(nn) / (1 if b < 10 else 2) * (1 if b < 10 else 2), 0.46), 0.15)
                if b >= 10: s.add(st + q, berimbau(hz(nn) / 4, 0.3, 'open'), -0.2)
            s.add(st + 1.5, stomp(0.3), 0.0)
        elif b % 2 == 1:   # 戦士たちの答え
            for q, k in ((0, 's'), (1, 'c'), (2, 's'), (3, 's'), (4, 'c'), (5, 'c')): s.add(st + q, stomp(0.5) if k == 's' else clap(0.4), 0.0 if k == 's' else 0.1)
        else:
            for q in (0, 3): s.add(st + q, stomp(0.46), 0.0)
            for nn, q in [('D4', 0), ('A4', 3)]: s.add(st + q, balafon(hz(nn), 0.4), 0.15)
        if b >= 12:
            for q in (1.5, 4.5): s.add(st + q, bone_rattle(0.12), 0.35)
    s.add(0, waves(120 * s.beat, 0.05, 5.5), 0.0)
    return s.render(0.3, 2.2)

# ── 7章ステージ1（流刑の浜）の戦闘（2026-11-10 開発者が選んだ：案B 棍棒の戦士）──
BEACH_PROG = [('E2', 'G2', 'B2'), ('E2', 'G2', 'B2'), ('D3', 'F#3', 'A3'), ('C3', 'E3', 'G3')]
BEACH_BRIDGE = [('A2', 'C3', 'E3'), ('A2', 'C3', 'E3'), ('B2', 'D3', 'F#3'), ('B2', 'D#3', 'F#3')]   # 戦士の掛け声（イ → ロで浜へ戻る）
BEACH_MEL = [(0, 'E5', 1), (1, 'G5', 1), (2, 'A5', 1.5), (3.5, 'G5', 0.5), (4, 'E5', 1), (5, 'D5', 1), (6, 'E5', 2),
             (8, 'B4', 1), (9, 'D5', 1), (10, 'E5', 1.5), (11.5, 'D5', 0.5), (12, 'B4', 1), (13, 'A4', 1), (14, 'B4', 2)]
BEACH_MEL2 = [(0, 'B4', 1), (1, 'D5', 1), (2, 'E5', 1), (3, 'G5', 1), (4, 'A5', 1.5), (5.5, 'G5', 0.5), (6, 'F#5', 2),
              (8, 'D5', 1), (9, 'E5', 1), (10, 'G5', 1), (11, 'E5', 1), (12, 'D5', 1), (13, 'B4', 1), (14, 'E5', 2)]
BEACH_BOW = [(0, 'E3', 1.5), (1.5, 'G3', 0.5), (2, 'A3', 1), (3, 'B3', 1), (4, 'E3', 1.5), (5.5, 'D3', 0.5), (6, 'E3', 2),
             (8, 'D3', 1.5), (9.5, 'F#3', 0.5), (10, 'A3', 2), (12, 'C3', 1.5), (13.5, 'E3', 0.5), (14, 'G3', 1), (15, 'B3', 1)]


def beach_bar(s, st, ch, more=False, drums=1.0):
    for q in (0, 1): s.add(st + q, stomp(0.52 * drums), 0.0)
    s.add(st + 2, clap(0.36 * drums), 0.1); s.add(st + 3, stomp(0.44 * drums), 0.0); s.add(st + 3.5, stomp(0.32 * drums), 0.0)
    if more: s.add(st + 1.5, clap(0.24), -0.1); s.add(st + 3.5, clap(0.24), -0.1)
    for q, f in ((0, 1.0), (0.75, 1.0), (1.5, 1.5), (2.5, 2.0), (3, 1.0)): s.add(st + q, logdrum(hz(ch[0]) * 2 * f, 0.3 if f < 2 else 0.24), -0.3)   # 投石のように高く
    for q, kd in ((0, 'open'), (0.5, 'mute'), (1, 'mute'), (1.5, 'press'), (2, 'open'), (3, 'mute'), (3.5, 'open')): s.add(st + q, berimbau(hz(ch[0]), 0.22, kd), 0.3)
    s.add(st, pizz(hz(ch[0]) / 2, 0.58), 0.0)
    s.add(st, didgeridoo(hz(ch[0]) * 2, 3.8 * s.beat, 0.18, 2.4), 0.0)


def beach_mel(s, base, mel, octave=1, v=0.44, low=True):
    for p, nn, l in mel:
        for r in range(max(1, int(l))): s.add(base + p + r, balafon(hz(nn) * octave, v if r == 0 else v * 0.68), 0.1)
        if low: s.add(base + p, balafon(hz(nn) / 2, 0.26), -0.1)


@song('bgm_battle_ch7_beach')
def bgm_battle_ch7_beach():
    """棍棒の戦士（7章 流刑の浜）：浜で待ち構える島の戦士たち。荒々しい4拍子（144・ホの短い五音・36小節）。足踏み2つとクラップが砂を揺らし、割れ目太鼓が投げた石のように高く飛び、弓の弦が刻む。木琴が太く打ち鳴らす旋律、唸る木の筒が拍ごとに唸る。
    1〜4 前奏（木琴が打ち鳴らす合図）／ 5〜12 木琴の旋律と、その続き ／ 13〜16 弓の弦が低く旋律を、木琴が上で合いの手 ／ 17〜24 旋律を木琴の上下と弓の弦で ／ 25〜28 戦士の掛け声（木琴が呼び、足踏みとクラップが答える）／ 29〜36 頂点（木琴が高く、クラップが増える）"""
    s = Song(144, 36)
    plan = BEACH_PROG * 6 + BEACH_BRIDGE + BEACH_PROG * 2
    for b, ch in enumerate(plan):
        beach_bar(s, b * 4, ch, more=b >= 28)
    for k, nn in enumerate(['E4', 'G4', 'A4', 'B4']):   # 1〜4：前奏
        for q, v in ((0, 0.56), (1, 0.4), (2, 0.48), (2.5, 0.36), (3, 0.4)): s.add(k * 4 + q, balafon(hz(nn) * (2 if q == 2.5 else 1), v), 0.1)
    beach_mel(s, 16, BEACH_MEL); beach_mel(s, 32, BEACH_MEL2)   # 5〜12
    for p, nn, l in BEACH_BOW:   # 13〜16：弓の弦
        s.add(48 + p, berimbau(hz(nn), 0.5, 'open'), -0.15)
        if l >= 1: s.add(48 + p + 0.5, berimbau(hz(nn), 0.24, 'mute'), -0.15)
    for q, nn in ((2, 'B5'), (3.5, 'A5'), (6, 'G5'), (7.5, 'E5'), (10, 'A5'), (11.5, 'F#5'), (14, 'G5'), (15.5, 'B5')): s.add(48 + q, balafon(hz(nn), 0.38), 0.25)
    beach_mel(s, 64, BEACH_MEL, v=0.4); beach_mel(s, 64, BEACH_MEL, 2, 0.28, False)   # 17〜24
    beach_mel(s, 80, BEACH_MEL2, v=0.4)
    for p, nn, l in BEACH_BOW: s.add(80 + p, berimbau(hz(nn), 0.32, 'open'), -0.2)
    calls = [['A4', 'C5', 'E5'], ['A5', 'G5', 'E5'], ['B4', 'D5', 'F#5'], ['B5', 'A5', 'F#5']]   # 25〜28：掛け声
    for b, cl in enumerate(calls):
        st = 96 + b * 4
        for q, nn in zip((0, 0.5, 1), cl): s.add(st + q, balafon(hz(nn), 0.5), 0.1); s.add(st + q, balafon(hz(nn) / 2, 0.28), -0.1)
        for q in (2, 2.5): s.add(st + q, stomp(0.46), 0.0)
        s.add(st + 3, clap(0.42), 0.0); s.add(st + 2.5, clap(0.3), -0.15)
        s.add(st + 1.5, berimbau(hz(cl[0]) / 2, 0.36, 'press'), -0.2)
    beach_mel(s, 112, BEACH_MEL, 2, 0.4); beach_mel(s, 128, BEACH_MEL2, 2, 0.4)   # 29〜36：頂点
    for p, nn, l in BEACH_MEL + [(16 + p, nn, l) for p, nn, l in BEACH_MEL2]:
        s.add(112 + p, balafon(hz(nn), 0.26), -0.2)
    return s.render(0.28, 2.0)


# ── 7章ステージ2〜4・8（密林の入口・瘴気の湿地・大顎の川・毒沼の奥）の試作：巨大なシダの密林、霧と瘴気の湿地、濁った川、毒の沼。原生生物と、密林に潜む島の戦士 ──
@song('sketch_ch7_jungle_a')
def sketch_ch7_jungle_a():
    """A 密林の合図：進む4拍子（126）。木琴が細かく同じ音型を回し、割れ目太鼓が左右の木々の奥から呼び交わす（潜む戦士の合図）。弓の弦が低く旋律を歌い、後半は木琴が高く、足踏みが加わる。唸る木の筒がうねり、鳥としずく（ニのドリア）"""
    s = Song(126, 16)
    prog = [('D3', 'F3', 'A3'), ('D3', 'F3', 'A3'), ('C3', 'E3', 'G3'), ('G2', 'B2', 'D3')]
    ost = ['D4', 'A4', 'F4', 'C5', 'A4', 'F4', 'E4', 'A4']
    for b in range(16):
        st = b * 4; ch = prog[b % 4]; sh = hz(ch[0]) / hz('D3')
        for i, nn in enumerate(ost): s.add(st + i * 0.5, balafon(hz(nn) * sh, 0.26 if i % 2 else 0.32), -0.2)
        for q, f in ((0, 1.0), (1.5, 1.0), (2, 1.33)): s.add(st + q, logdrum(hz(ch[0]) * f, 0.4), 0.45)   # 右の木々から呼びかけ
        for q, f in ((2.5, 1.5), (3, 1.33), (3.5, 1.0)): s.add(st + q, logdrum(hz(ch[0]) * f * (1 if b % 2 else 2), 0.32), -0.45)   # 左から答え
        s.add(st, pizz(hz(ch[0]) / 2, 0.55), 0.0); s.add(st + 2.5, pizz(hz(ch[2]) / 2, 0.4), 0.0)
        s.add(st, stomp(0.44 if b < 4 else 0.36), 0.0); s.add(st + 2, stomp(0.36 if b < 4 else 0.3), 0.0)
        if b < 4: s.add(st + 3, clap(0.3), 0.1)
        if b >= 12: s.add(st + 1, clap(0.2), 0.1); s.add(st + 3, clap(0.2), 0.1)
        if b % 4 == 1: s.add(st + 2.5, bird(0.04), 0.5)
        if b % 4 == 3: s.add(st + 1, drip(0.05), -0.4)
    s.add(0, didgeridoo(hz('D2'), 64 * s.beat, 0.24, 0.9, 1.2), 0.0)
    mel = [(0, 'A3', 2), (2, 'C4', 1), (3, 'D4', 1), (4, 'E4', 3), (7, 'D4', 1), (8, 'C4', 2), (10, 'A3', 2), (12, 'B3', 2), (14, 'D4', 2)]
    for base in (16, 32):
        for p, nn, l in mel:
            s.add(base + p, berimbau(hz(nn), 0.5, 'open'), 0.1)
            for r in range(1, int(l)): s.add(base + p + r, berimbau(hz(nn), 0.22, 'mute'), 0.1)
    for p, nn, l in mel:
        for r in range(int(l)): s.add(48 + p + r, balafon(hz(nn) * 4, 0.34 if r == 0 else 0.22), 0.2)
        s.add(48 + p, berimbau(hz(nn), 0.3, 'open'), -0.1)
    return s.render(0.32, 2.4)


@song('sketch_ch7_jungle_b')
def sketch_ch7_jungle_b():
    """B 大顎の川を渡る：ぬかるみを踏みしめる6拍子（6/8・8分＝276）。弓の弦が「ビョン・チッチッ」と同じ音型を回し、割れ目太鼓が低く、足踏みが重い。唸る木の筒が太くうなり、木琴が暗くうねる旋律。後半はクラップが答え、しずくが落ちる（トの短い五音）"""
    s = Song(276, 16, beats=6)
    prog = [('G2', 'Bb2', 'D3'), ('G2', 'Bb2', 'D3'), ('Eb3', 'G3', 'Bb3'), ('F2', 'A2', 'C3')]
    for b in range(16):
        st = b * 6; ch = prog[b % 4]
        for q, kd in ((0, 'open'), (1, 'mute'), (2, 'mute'), (3, 'press'), (4, 'mute'), (5, 'open')): s.add(st + q, berimbau(hz(ch[0]), 0.3, kd), 0.3)
        for q, f, v in ((0, 1.0, 0.42), (2, 1.0, 0.3), (3, 1.5, 0.34), (4.5, 1.33, 0.3)): s.add(st + q, logdrum(hz(ch[0]) * f, v), -0.25)
        s.add(st, stomp(0.54), 0.0); s.add(st + 3, stomp(0.42), 0.0)
        s.add(st + 4, clap(0.36 if b < 4 else (0.26 if b >= 8 else 0.3)), 0.1)
        if b >= 12: s.add(st + 5, stomp(0.3), 0.0)
        s.add(st, pizz(hz(ch[0]) / 2, 0.6), 0.0)
        if b % 4 == 2: s.add(st + 1.5, drip(0.05), -0.45)
    s.add(0, didgeridoo(hz('G1') * 2, 96 * s.beat, 0.28, 1.2, 1.4), 0.0)
    mel = [(0, 'G4', 3), (3, 'Bb4', 2), (5, 'C5', 1), (6, 'D5', 4), (10, 'C5', 2), (12, 'Bb4', 3), (15, 'G4', 2), (17, 'F4', 1), (18, 'G4', 6),
           (24, 'D5', 3), (27, 'F5', 2), (29, 'D5', 1), (30, 'C5', 4), (34, 'Bb4', 2), (36, 'G4', 3), (39, 'Bb4', 2), (41, 'C5', 1), (42, 'D5', 6)]
    for k, base in enumerate((24, 48)):
        for p, nn, l in mel[:9] if k == 0 else mel:
            for r in range(max(1, l // 2)): s.add(base + p + r * 2, balafon(hz(nn) * (2 if k else 1), (0.4 if k else 0.46) if r == 0 else 0.26), 0.1)
            if k: s.add(base + p, balafon(hz(nn), 0.22), -0.15)
    for p, nn, l in [(0, 'D4', 6), (6, 'C4', 6), (12, 'Bb3', 6), (18, 'A3', 6)]:
        for q, v in ((0, 0.5), (1.5, 0.34), (3, 0.42), (4.5, 0.34)): s.add(p + q, balafon(hz(nn) * (1.5 if q == 3 else 1), v), 0.1)
    return s.render(0.34, 2.6)


@song('sketch_ch7_jungle_c')
def sketch_ch7_jungle_c():
    """C 密林の追跡：速い4拍子（160）の中で、木琴が3つずつの音型（付点8分）を回して拍とずれていく（4つの拍に3の重なり）。割れ目太鼓が細かく駆け、足踏みとクラップが追い立て、唸る木の筒が脈打つ。後半は弓の弦と木琴が旋律を（ホのドリア）"""
    s = Song(160, 16)
    prog = [('E2', 'G2', 'B2'), ('E2', 'G2', 'B2'), ('A2', 'C#3', 'E3'), ('D3', 'F#3', 'A3')]
    for b in range(16):
        st = b * 4; ch = prog[b % 4]
        for i in range(16):
            acc = i in (0, 3, 6, 10, 13)
            s.add(st + i * 0.25, logdrum(hz(ch[0]) * 2 * (1.5 if i in (6, 13) else 1), 0.3 if acc else 0.14), -0.3)
        s.add(st, stomp(0.5), 0.0); s.add(st + 1.5, stomp(0.34), 0.0); s.add(st + 2, stomp(0.44), 0.0)
        s.add(st + 1, clap(0.28), 0.1); s.add(st + 3, clap(0.3), 0.1)
        s.add(st, pizz(hz(ch[0]) / 2, 0.58), 0.0); s.add(st + 2.5, pizz(hz(ch[0]) / 2, 0.4), 0.0)
        s.add(st, didgeridoo(hz(ch[0]) * 2, 3.8 * s.beat, 0.18, 2.67), 0.0)
    trip = ['B4', 'E5', 'G5']   # 3つずつの音型（付点8分で拍とずれる）
    for i in range(int(64 / 0.75)):
        b = int(i * 0.75 // 4); sh = hz(prog[b % 4][0]) / hz('E2')
        sh = 1 if sh == 1 else (2 ** (5 / 12) if b % 4 == 2 else 2 ** (-2 / 12))
        s.add(i * 0.75, balafon(hz(trip[i % 3]) * sh, (0.44 if i * 0.75 < 16 else 0.26) if i % 3 == 0 else (0.34 if i * 0.75 < 16 else 0.18)), 0.2)
    mel = [(0, 'E4', 1.5), (1.5, 'G4', 1), (2.5, 'A4', 1.5), (4, 'B4', 2), (6, 'D5', 2), (8, 'C#5', 1.5), (9.5, 'A4', 2.5), (12, 'D5', 1.5), (13.5, 'F#4', 1), (14.5, 'A4', 1.5)]
    for p, nn, l in mel: s.add(16 + p, berimbau(hz(nn) / 2, 0.5, 'open'), -0.1); s.add(16 + p + 0.5, berimbau(hz(nn) / 2, 0.2, 'mute'), -0.1)
    for base, o in ((32, 1), (48, 2)):
        for p, nn, l in mel:
            s.add(base + p, balafon(hz(nn) * o, 0.38), 0.0)
            if l >= 1.5: s.add(base + p + 0.75, balafon(hz(nn) * o, 0.24), 0.0)
            if o == 2: s.add(base + p, berimbau(hz(nn) / 2, 0.26, 'open'), -0.2)
    return s.render(0.3, 2.2)


# ── 7章ステージ2〜4・8（密林の入口・瘴気の湿地・大顎の川・毒沼の奥）の戦闘（2026-11-10 開発者が選んだ：案A 密林の合図）──
JUNGLE_PROG = [('D3', 'F3', 'A3'), ('D3', 'F3', 'A3'), ('C3', 'E3', 'G3'), ('G2', 'B2', 'D3')]
JUNGLE_SWAMP = [('Bb2', 'D3', 'F3'), ('C3', 'E3', 'G3'), ('D3', 'F3', 'A3'), ('A2', 'C3', 'E3')]   # 瘴気の湿地（霧が濃くなる）
JUNGLE_OST = ['D4', 'A4', 'F4', 'C5', 'A4', 'F4', 'E4', 'A4']
JUNGLE_MEL = [(0, 'A3', 2), (2, 'C4', 1), (3, 'D4', 1), (4, 'E4', 3), (7, 'D4', 1), (8, 'C4', 2), (10, 'A3', 2), (12, 'B3', 2), (14, 'D4', 2)]
JUNGLE_MEL2 = [(0, 'D4', 2), (2, 'C4', 1), (3, 'A3', 1), (4, 'G3', 2), (6, 'A3', 2), (8, 'C4', 2), (10, 'D4', 1), (11, 'E4', 1), (12, 'F4', 2), (14, 'E4', 1), (15, 'D4', 1)]
JUNGLE_MIST = [(0, 'F4', 2), (2, 'D4', 2), (4, 'E4', 2), (6, 'G4', 2), (8, 'A4', 3), (11, 'F4', 1), (12, 'E4', 2), (14, 'C4', 2)]


def jungle_bar(s, b, ch, ost=1.0, calls=1.0, clap_=0.0):
    st = b * 4; sh = hz(ch[0]) / hz('D3')
    for i, nn in enumerate(JUNGLE_OST): s.add(st + i * 0.5, balafon(hz(nn) * sh, (0.26 if i % 2 else 0.32) * ost), -0.2)
    for q, f in ((0, 1.0), (1.5, 1.0), (2, 1.33)): s.add(st + q, logdrum(hz(ch[0]) * f, 0.4 * calls), 0.45)   # 右の木々から呼びかけ
    for q, f in ((2.5, 1.5), (3, 1.33), (3.5, 1.0)): s.add(st + q, logdrum(hz(ch[0]) * f * (1 if b % 2 else 2), 0.32 * calls), -0.45)   # 左から答え
    s.add(st, pizz(hz(ch[0]) / 2, 0.55), 0.0); s.add(st + 2.5, pizz(hz(ch[2]) / 2, 0.4), 0.0)
    s.add(st, stomp(0.36), 0.0); s.add(st + 2, stomp(0.3), 0.0)
    if clap_: s.add(st + 1, clap(clap_), 0.1); s.add(st + 3, clap(clap_), 0.1)
    if b % 4 == 1: s.add(st + 2.5, bird(0.04), 0.5)
    if b % 4 == 3: s.add(st + 1, drip(0.05), -0.4)


def jungle_bow(s, base, mel, v=0.5):
    for p, nn, l in mel:
        s.add(base + p, berimbau(hz(nn), v, 'open'), 0.1)
        for r in range(1, int(l)): s.add(base + p + r, berimbau(hz(nn), v * 0.44, 'mute'), 0.1)


def jungle_high(s, base, mel, v=0.34):
    for p, nn, l in mel:
        for r in range(int(l)): s.add(base + p + r, balafon(hz(nn) * 4, v if r == 0 else v * 0.65), 0.2)


@song('bgm_battle_ch7_jungle')
def bgm_battle_ch7_jungle():
    """密林の合図（7章 密林の入口・瘴気の湿地・大顎の川・毒沼の奥）：進む4拍子（126・ニのドリア・32小節）。木琴が細かく同じ音型を回し、割れ目太鼓が左右の木々の奥から呼び交わす（潜む戦士の合図）。唸る木の筒がうねり、鳥としずく。
    1〜4 前奏（音型と太鼓の呼び交わし、クラップ）／ 5〜12 弓の弦が低く旋律と、その続き ／ 13〜16 瘴気の湿地（霧が濃くなる：音型が薄く、木琴が中ほどで霧の旋律、唸る木の筒が強く）／ 17〜24 木琴が高く旋律、弓の弦が支える ／ 25〜28 呼び交わしが強まる（クラップ・木琴が答える）／ 29〜32 頂点（木琴が高く、弓の弦と一緒に）"""
    s = Song(126, 32)
    plan = JUNGLE_PROG * 3 + JUNGLE_SWAMP + JUNGLE_PROG * 4
    for b, ch in enumerate(plan):
        jungle_bar(s, b, ch, ost=0.75 if 12 <= b < 16 else (1.4 if b < 4 else 1.0), calls=1.05 if 24 <= b < 28 else (1.15 if b < 4 else 1.0),
                   clap_=0.3 if b < 4 else (0.2 if 24 <= b < 28 else (0.2 if b >= 28 else 0.0)))
        if b < 4: s.add(b * 4 + 3, clap(0.3), 0.1); s.add(b * 4 + 1.5, stomp(0.32), 0.0); s.add(b * 4, berimbau(hz(ch[0]), 0.4, 'open'), 0.1); s.add(b * 4 + 2, berimbau(hz(ch[0]), 0.3, 'press'), 0.1)
    for k in range(4):   # 唸る木の筒（8小節ずつ。湿地で強く）
        s.add(k * 32, didgeridoo(hz('D2'), 31.8 * s.beat, 0.3 if k == 1 else 0.24, 0.9, 1.4 if k == 1 else 1.2), 0.0)
    jungle_bow(s, 16, JUNGLE_MEL, 0.62); jungle_bow(s, 32, JUNGLE_MEL2, 0.56)   # 5〜12
    for p, nn, l in JUNGLE_MIST:   # 13〜16：瘴気の湿地
        for r in range(int(l)): s.add(48 + p + r, balafon(hz(nn), 0.46 if r == 0 else 0.3), 0.15)
        s.add(48 + p, berimbau(hz(nn) / 2, 0.3, 'press' if l >= 2 else 'open'), -0.15)
    jungle_high(s, 64, JUNGLE_MEL); jungle_bow(s, 64, JUNGLE_MEL, 0.3)   # 17〜24
    jungle_high(s, 80, JUNGLE_MEL2); jungle_bow(s, 80, JUNGLE_MEL2, 0.3)
    for b in range(4):   # 25〜28：木琴が呼び交わしに答える
        st = 96 + b * 4; root = hz(plan[24 + b][0])
        for q, f in ((2.5, 3.0), (3, 2.67), (3.5, 2.0)): s.add(st + q, balafon(root * f, 0.4), 0.25)
        for q, f in ((0, 2.0), (0.5, 2.4), (1, 3.0)): s.add(st + q, balafon(root * f, 0.32), -0.1)
    jungle_high(s, 112, JUNGLE_MEL, 0.3); jungle_bow(s, 112, JUNGLE_MEL, 0.3)   # 29〜32：頂点
    for p, nn, l in JUNGLE_MEL: s.add(112 + p, balafon(hz(nn) * 2, 0.2), -0.1)
    return s.render(0.32, 2.4)


# ── 7章ステージ5・11・12（戦士の村・族長たちの広場・対等の卓）の試作＝7章の基本の曲 bgm_battle_ch7：木の柵と見張り台の大きな村、族長たちが集まる広場、対等に向き合う卓。全員が強者の島の戦士たち ──
@song('sketch_ch7_village_a')
def sketch_ch7_village_a():
    """A 族長たちの広場：堂々とした12拍の刻み（12/8・8分＝324）。割れ目太鼓が3と2の重なる決まった刻みを打ち、足踏みが4つ。木琴の高い呼びかけに、低い木琴と弓の弦が答える（族長たちが言葉を交わすように）。後半は一緒に高く（イの短い五音）"""
    s = Song(324, 12, beats=12)
    prog = [('A2', 'C3', 'E3'), ('A2', 'C3', 'E3'), ('F2', 'A2', 'C3'), ('G2', 'B2', 'D3')]
    for b in range(12):
        st = b * 12; ch = prog[b % 4]
        for q in BELL12: s.add(st + q, logdrum(hz(ch[0]) * 2 * (1.5 if q in (4, 9) else 1), 0.3), -0.3)
        for q in (0, 3, 6, 9): s.add(st + q, stomp(0.5 if q in (0, 6) else 0.38), 0.0)
        for q in (3, 9): s.add(st + q, clap(0.32 if b < 2 else 0.26), 0.15)
        s.add(st, pizz(hz(ch[0]) / 2, 0.58), 0.0); s.add(st + 6, pizz(hz(ch[2]) / 2, 0.44), 0.0)
        s.add(st, didgeridoo(hz(ch[0]) * 2, 11.6 * s.beat, 0.2, 1.6), 0.0)
        if b < 2:
            for q in (0, 3, 6, 8, 9): s.add(st + q, balafon(hz(ch[0]) * 4 * (1.5 if q == 8 else 1), 0.6 if q in (0, 6) else 0.46), 0.1); s.add(st + q, balafon(hz(ch[0]) * 2, 0.36), -0.1)
            for q in (1, 7): s.add(st + q, berimbau(hz(ch[0]), 0.4, 'open'), -0.2)
    call = [[(0, 'E5'), (2, 'G5'), (3, 'A5'), (6, 'G5'), (8, 'E5')], [(0, 'C6'), (2, 'A5'), (3, 'G5'), (6, 'A5')],
            [(0, 'A5'), (2, 'G5'), (3, 'E5'), (6, 'C5'), (8, 'D5')], [(0, 'D5'), (2, 'E5'), (3, 'G5'), (6, 'B4'), (9, 'D5')]]
    resp = [[(0, 'A3'), (3, 'C4'), (6, 'E4'), (9, 'C4')], [(0, 'A3'), (3, 'E4'), (6, 'D4'), (9, 'C4')],
            [(0, 'F3'), (3, 'A3'), (6, 'C4'), (9, 'A3')], [(0, 'G3'), (3, 'B3'), (6, 'D4'), (9, 'G3')]]
    for b in range(2, 12):
        st = b * 12; k = b % 4
        if b < 6:
            if b % 2 == 0:
                for q, nn in call[k]: s.add(st + q, balafon(hz(nn), 0.42), 0.25)
            else:
                for q, nn in resp[k]: s.add(st + q, balafon(hz(nn), 0.56), -0.2); s.add(st + q, balafon(hz(nn) * 2, 0.24), 0.2); s.add(st + q, berimbau(hz(nn) / 2, 0.44, 'open'), -0.2)
        else:
            for q, nn in call[k]: s.add(st + q, balafon(hz(nn), 0.4), 0.25)
            for q, nn in resp[k]: s.add(st + q, balafon(hz(nn), 0.32), -0.2); s.add(st + q, berimbau(hz(nn) / 2, 0.26, 'open'), -0.2)
    return s.render(0.3, 2.2)


@song('sketch_ch7_village_b')
def sketch_ch7_village_b():
    """B 戦士の輪：はねる4拍子（132・3連のはずみ）。戦士たちが輪になって腕比べをするように、弓の弦が旋律を先導し、クラップが2拍目と4拍目ではねる。後半は弓の弦の呼びかけに、木琴の和音が皆の声のように答える（トのミクソリディア）"""
    s = Song(132, 16)
    prog = [('G2', 'B2', 'D3'), ('G2', 'B2', 'D3'), ('F2', 'A2', 'C3'), ('C3', 'E3', 'G3')]
    T = 2 / 3
    for b in range(16):
        st = b * 4; ch = prog[b % 4]
        for q, kd in ((0, 'open'), (T, 'mute'), (1, 'mute'), (1 + T, 'press'), (2, 'open'), (3, 'mute'), (3 + T, 'open')): s.add(st + q, berimbau(hz(ch[0]), 0.24, kd), 0.3)
        for q, f, v in ((0, 1.0, 0.36), (T, 1.5, 0.2), (1 + T, 1.0, 0.24), (2, 1.33, 0.32), (2 + T, 1.5, 0.2), (3 + T, 1.0, 0.24)): s.add(st + q, logdrum(hz(ch[0]) * 2 * f, v), -0.3)
        s.add(st, stomp(0.5), 0.0); s.add(st + 2, stomp(0.42), 0.0); s.add(st + 3 + T, stomp(0.28), 0.0)
        for q in (1, 3): s.add(st + q, clap(0.34), 0.1)
        if b >= 8: s.add(st + 3 + T, clap(0.2), -0.1)
        s.add(st, pizz(hz(ch[0]) / 2, 0.58), 0.0); s.add(st + 2 + T, pizz(hz(ch[2]) / 2, 0.42), 0.0)
        s.add(st, didgeridoo(hz(ch[0]) * 2, 3.8 * s.beat, 0.18, 2.2), 0.0)
    lead = [(0, 'D4'), (T, 'D4'), (1, 'F4'), (2, 'G4'), (2 + T, 'A4'), (3 + T, 'G4'), (4, 'F4'), (5, 'D4'), (6, 'C4'), (6 + T, 'D4'),
            (8, 'C4'), (8 + T, 'C4'), (9, 'F4'), (10, 'A4'), (10 + T, 'G4'), (11 + T, 'F4'), (12, 'E4'), (13, 'G4'), (14, 'C4'), (15, 'D4')]
    for base in (0, 16):
        for q, nn in lead: s.add(base + q, berimbau(hz(nn) / 2, 0.5 if base else 0.42, 'open'), -0.15)
    for b in range(8, 16):   # 呼びかけ（弓の弦）と答え（木琴の和音）
        st = b * 4; ch = prog[b % 4]
        for q, nn in [x for x in lead if (b % 4) * 4 <= x[0] < (b % 4) * 4 + 2]: s.add(st + q - (b % 4) * 4, berimbau(hz(nn) / 2, 0.46, 'open'), -0.15)
        for q in (2, 2 + T, 3 + T):
            for j, nn in enumerate(ch): s.add(st + q, balafon(hz(nn) * 4, 0.26 if j == 0 else 0.18), 0.2)
    return s.render(0.28, 2.0)


@song('sketch_ch7_village_c')
def sketch_ch7_village_c():
    """C 対等の卓：誇り高い5拍子（3＋2・150）。足踏みが「ドン・・ドン・」と重く、割れ目太鼓が低・中・高と駆け上がり、唸る木の筒が小節ごとにうねる。木琴が大きな旋律を打ち鳴らし、後半は弓の弦と一緒に高く。互いに譲らない力のぶつかり合い（ニの短い五音）"""
    s = Song(150, 16, beats=5)
    prog = [('D3', 'F3', 'A3'), ('D3', 'F3', 'A3'), ('Bb2', 'D3', 'F3'), ('C3', 'E3', 'G3')]
    for b in range(16):
        st = b * 5; ch = prog[b % 4]
        s.add(st, stomp(0.56), 0.0); s.add(st + 3, stomp(0.48), 0.0); s.add(st + 1.5, stomp(0.28), 0.0)
        s.add(st + 2, clap(0.3), 0.1); s.add(st + 4, clap(0.34), 0.1)
        for q, f, v in ((0, 1.0, 0.36), (1, 1.5, 0.26), (2, 2.0, 0.24), (3, 1.0, 0.34), (3.5, 1.33, 0.22), (4, 1.5, 0.26)): s.add(st + q, logdrum(hz(ch[0]) * f, v), -0.3)
        s.add(st, pizz(hz(ch[0]) / 2, 0.6), 0.0); s.add(st + 3, pizz(hz(ch[2]) / 2, 0.46), 0.0)
        s.add(st, didgeridoo(hz(ch[0]), 4.8 * s.beat, 0.22, 1.0), 0.0)
        if b < 4:
            for q, v in ((0, 0.56), (1, 0.36), (2, 0.4), (3, 0.5), (4, 0.4)): s.add(st + q, balafon(hz(ch[0]) * 2, v), 0.1); s.add(st + q, balafon(hz(ch[2]) * 2, v * 0.7), 0.1)
            s.add(st + 3.5, berimbau(hz(ch[0]), 0.4, 'press'), -0.2)
    mel = [(0, 'D5', 2), (2, 'F5', 1), (3, 'G5', 2), (5, 'A5', 3), (8, 'G5', 1), (9, 'F5', 1), (10, 'D5', 2), (12, 'C5', 1), (13, 'D5', 2),
           (15, 'F5', 2), (17, 'G5', 1), (18, 'A5', 2), (20, 'C6', 3), (23, 'A5', 2), (25, 'G5', 2), (27, 'F5', 1), (28, 'E5', 2), (30, 'G5', 2), (32, 'E5', 1), (33, 'D5', 2), (35, 'C5', 2), (37, 'E5', 3)]
    for p, nn, l in mel:
        for r in range(int(l)): s.add(20 + p + r, balafon(hz(nn), 0.38 if r == 0 else 0.24), 0.1)
        s.add(20 + p, balafon(hz(nn) / 2, 0.2), -0.1)
    for p, nn, l in mel:
        if 60 + p >= 80: break
        for r in range(int(l)): s.add(60 + p + r, balafon(hz(nn) * 2, 0.36 if r == 0 else 0.24), 0.15)
        s.add(60 + p, berimbau(hz(nn) / 4, 0.34, 'open'), -0.2); s.add(60 + p, balafon(hz(nn), 0.24), -0.1)
    return s.render(0.3, 2.2)


# ── 7章の基本の曲（ステージ5・11・12 戦士の村・族長たちの広場・対等の卓）の戦闘（2026-11-10 開発者が選んだ：案A 族長たちの広場）──
VIL_PROG = [('A2', 'C3', 'E3'), ('A2', 'C3', 'E3'), ('F2', 'A2', 'C3'), ('G2', 'B2', 'D3')]
VIL_CALL = [[(0, 'E5'), (2, 'G5'), (3, 'A5'), (6, 'G5'), (8, 'E5')], [(0, 'C6'), (2, 'A5'), (3, 'G5'), (6, 'A5')],
            [(0, 'A5'), (2, 'G5'), (3, 'E5'), (6, 'C5'), (8, 'D5')], [(0, 'D5'), (2, 'E5'), (3, 'G5'), (6, 'B4'), (9, 'D5')]]
VIL_RESP = [[(0, 'A3'), (3, 'C4'), (6, 'E4'), (9, 'C4')], [(0, 'A3'), (3, 'E4'), (6, 'D4'), (9, 'C4')],
            [(0, 'F3'), (3, 'A3'), (6, 'C4'), (9, 'A3')], [(0, 'G3'), (3, 'B3'), (6, 'D4'), (9, 'G3')]]
VIL_CALL2 = [[(0, 'A5'), (2, 'C6'), (3, 'D6'), (6, 'C6'), (8, 'A5'), (9, 'G5')], [(0, 'E5'), (3, 'G5'), (6, 'A5'), (9, 'E5')],
             [(0, 'F5'), (2, 'A5'), (3, 'C6'), (6, 'A5'), (8, 'G5')], [(0, 'G5'), (2, 'A5'), (3, 'B5'), (6, 'D6'), (9, 'B5')]]
VIL_BOW = [(0, 'F3'), (3, 'A3'), (5, 'C4'), (6, 'A3'), (9, 'G3'), (12, 'G3'), (15, 'B3'), (17, 'D4'), (18, 'B3'), (21, 'A3'),
           (24, 'A3'), (27, 'C4'), (29, 'E4'), (30, 'D4'), (33, 'C4'), (36, 'E4'), (39, 'D4'), (41, 'C4'), (42, 'B3'), (45, 'E3')]
VIL_TENSE = [('F2', 'A2', 'C3'), ('F2', 'A2', 'C3'), ('E2', 'G#2', 'B2'), ('E2', 'G#2', 'B2')]   # 対等の卓：互いに譲らない張りつめ


def vil_bar(s, st, ch, drum=1.0, clap_=0.26):
    for q in BELL12: s.add(st + q, logdrum(hz(ch[0]) * 2 * (1.5 if q in (4, 9) else 1), 0.3 * drum), -0.3)
    for q in (0, 3, 6, 9): s.add(st + q, stomp((0.5 if q in (0, 6) else 0.38) * drum), 0.0)
    for q in (3, 9): s.add(st + q, clap(clap_), 0.15)
    s.add(st, pizz(hz(ch[0]) / 2, 0.58), 0.0); s.add(st + 6, pizz(hz(ch[2]) / 2, 0.44), 0.0)
    s.add(st, didgeridoo(hz(ch[0]) * 2, 11.6 * s.beat, 0.2, 1.6), 0.0)


def vil_signal(s, st, ch):   # 前奏と終わりの、木琴の打ち鳴らす合図
    for q in (0, 3, 6, 8, 9): s.add(st + q, balafon(hz(ch[0]) * 4 * (1.5 if q == 8 else 1), 0.6 if q in (0, 6) else 0.46), 0.1); s.add(st + q, balafon(hz(ch[0]) * 2, 0.36), -0.1)
    for q in (1, 7): s.add(st + q, berimbau(hz(ch[0]), 0.4, 'open'), -0.2)


def vil_resp(s, st, notes, v=0.56):
    for q, nn in notes: s.add(st + q, balafon(hz(nn), v), -0.2); s.add(st + q, balafon(hz(nn) * 2, v * 0.43), 0.2); s.add(st + q, berimbau(hz(nn) / 2, v * 0.79, 'open'), -0.2)


@song('bgm_battle_ch7')
def bgm_battle_ch7():
    """族長たちの広場（7章の基本の曲：ステージ5・11・12 戦士の村・族長たちの広場・対等の卓。ほかの舞台の曲が無いステージも）：堂々とした12拍の刻み（12/8・8分＝324・イの短い五音・28小節）。割れ目太鼓が3と2の重なる決まった刻みを打ち、足踏みが4つ、唸る木の筒が小節ごとに。木琴の高い呼びかけに、低い木琴と弓の弦が答える（族長たちが言葉を交わすように）。
    1〜2 前奏（木琴の合図）／ 3〜6 呼びかけと答え ／ 7〜10 一緒に ／ 11〜14 弓の弦が語る（木琴は和音で合いの手）／ 15〜18 高い呼びかけと答え ／ 19〜22 対等の卓（張りつめた和音、木琴が同じ音を打ち続け、太鼓が強く）／ 23〜26 頂点（呼びかけと答えを一緒に、答えも高く）／ 27〜28 合図で頭へ"""
    s = Song(324, 28, beats=12)
    plan = VIL_PROG[:2] + VIL_PROG * 3 + [VIL_PROG[k] for k in (2, 3, 0, 0)] + VIL_PROG + VIL_TENSE + VIL_PROG + VIL_PROG[2:]
    for b, ch in enumerate(plan):
        vil_bar(s, b * 12, ch, 1.15 if 20 <= b < 22 else 1.0, 0.32 if b < 2 or b >= 26 else 0.26)
    for b in (0, 1, 26, 27): vil_signal(s, b * 12, plan[b])
    for b in range(2, 6):   # 3〜6：呼びかけと答え
        if b % 2 == 0:
            for q, nn in VIL_CALL[b % 4]: s.add(b * 12 + q, balafon(hz(nn), 0.42), 0.25)
        else: vil_resp(s, b * 12, VIL_RESP[b % 4])
    for b in range(6, 10):   # 7〜10：一緒に
        for q, nn in VIL_CALL[b % 4]: s.add(b * 12 + q, balafon(hz(nn), 0.4), 0.25)
        vil_resp(s, b * 12, VIL_RESP[b % 4], 0.32)
    for q, nn in VIL_BOW: s.add(120 + q, berimbau(hz(nn), 0.5, 'open'), -0.15); s.add(120 + q + 1, berimbau(hz(nn), 0.22, 'mute'), -0.15)   # 11〜14
    for b in range(10, 14):
        for q in (2, 8):
            for j, nn in enumerate(plan[b]): s.add(b * 12 + q, balafon(hz(nn) * 4, 0.3 if j == 0 else 0.2), 0.25)
    for b in range(14, 18):   # 15〜18：高い呼びかけと答え
        if b % 2 == 0:
            for q, nn in VIL_CALL2[b % 4]: s.add(b * 12 + q, balafon(hz(nn), 0.5), 0.25); s.add(b * 12 + q, balafon(hz(nn) / 2, 0.24), -0.1)
        else: vil_resp(s, b * 12, VIL_RESP[b % 4], 0.54)
    for b in range(18, 22):   # 19〜22：対等の卓
        ch = plan[b]; g = 0.85 if b < 20 else 1.3
        for q in range(0, 12, 2): s.add(b * 12 + q, balafon(hz(ch[0]) * 4, (0.48 if q % 6 == 0 else 0.36) * g), 0.2); s.add(b * 12 + q + 1, balafon(hz(ch[1]) * 2, 0.34 * g), -0.2)
        s.add(b * 12, berimbau(hz(ch[0]), 0.46, 'press'), -0.15); s.add(b * 12 + 6, berimbau(hz(ch[2]), 0.4, 'open'), -0.15)
    for b in range(22, 26):   # 23〜26：頂点
        for q, nn in VIL_CALL2[b % 4]: s.add(b * 12 + q, balafon(hz(nn), 0.36), 0.25)
        for q, nn in VIL_RESP[b % 4]: s.add(b * 12 + q, balafon(hz(nn) * 2, 0.32), -0.2); s.add(b * 12 + q, berimbau(hz(nn) / 2, 0.3, 'open'), -0.2)
    return s.render(0.3, 2.2)


# ── 7章ステージ6〜7（黒曜の崖・火山の麓）の試作：黒く光る岩の崖と、溶岩の流れる火山の麓。熱と地鳴りの中で戦う島の戦士 ──
@song('sketch_ch7_volcano_a')
def sketch_ch7_volcano_a():
    """A 溶岩の地響き：重い6拍子（6/8・8分＝240）。足踏みと割れ目太鼓の低い音が地響きのように、唸る木の筒が低く太くうなる。木琴が暗い旋律を打ち、後半は弓の弦が答え、木琴が高く。ときどき地鳴り（ハのフリギア）"""
    s = Song(240, 16, beats=6)
    prog = [('C3', 'Eb3', 'G3'), ('C3', 'Eb3', 'G3'), ('Db3', 'F3', 'Ab3'), ('C3', 'Eb3', 'G3'), ('Bb2', 'Db3', 'F3'), ('Ab2', 'C3', 'Eb3'), ('Db3', 'F3', 'Ab3'), ('C3', 'Eb3', 'G3')]
    for b in range(16):
        st = b * 6; ch = prog[b % 8]
        s.add(st, stomp(0.56), 0.0); s.add(st + 3, stomp(0.46), 0.0); s.add(st + 5, stomp(0.3), 0.0)
        for q, f, v in ((0, 1.0, 0.42), (2, 1.0, 0.28), (3, 1.19, 0.36), (4, 1.0, 0.28), (5, 1.5, 0.24)): s.add(st + q, logdrum(hz(ch[0]) * f, v), -0.2)
        s.add(st + 3, clap(0.3), 0.15)
        s.add(st, pizz(hz(ch[0]) / 2, 0.6), 0.0)
        if b % 8 == 7: s.add(st, rumble(3.0, 0.3), 0.0)
        if b < 4:
            for q, v in ((0, 0.5), (1.5, 0.34), (3, 0.44), (4.5, 0.34)): s.add(st + q, balafon(hz(ch[0]) * 2 * (1.19 if q == 3 else 1), v), 0.1)
    s.add(0, didgeridoo(hz('C2'), 96 * s.beat, 0.3, 1.2, 1.4), 0.0)
    mel = [(0, 'C5', 3), (3, 'Db5', 3), (6, 'C5', 2), (8, 'Bb4', 1), (9, 'G4', 3), (12, 'Ab4', 3), (15, 'G4', 2), (17, 'F4', 1), (18, 'Eb4', 3), (21, 'F4', 3), (24, 'G4', 6),
           (30, 'Eb5', 3), (33, 'F5', 3), (36, 'Db5', 3), (39, 'C5', 3), (42, 'Bb4', 2), (44, 'Ab4', 1), (45, 'G4', 3)]
    for k, base in enumerate((24, 48)):
        for p, nn, l in mel[:11] if k == 0 else mel:
            for r in range(max(1, l // 2)): s.add(base + p + r * 2, balafon(hz(nn) * (2 if k else 1), (0.4 if k else 0.48) if r == 0 else 0.28), 0.1)
            if k: s.add(base + p, berimbau(hz(nn) / 4, 0.3, 'open'), -0.2)
    return s.render(0.34, 2.6)


@song('sketch_ch7_volcano_b')
def sketch_ch7_volcano_b():
    """B 黒曜の刃：鋭い7拍子（2・2・3。8分＝330）。黒曜石を割るように、割れ目太鼓と弓の弦が硬く刻み、足踏みが「ドン・ドン・ドーン」。木琴が尖った音型を回し、後半は高い旋律が火花のように（ホのフリギア）"""
    s = Song(330, 20, beats=7)
    prog = [('E2', 'G2', 'B2'), ('E2', 'G2', 'B2'), ('F2', 'A2', 'C3'), ('E2', 'G2', 'B2'), ('D3', 'F3', 'A3'), ('C3', 'E3', 'G3'), ('F2', 'A2', 'C3'), ('E2', 'G2', 'B2')]
    riff = ['E4', 'B4', 'E4', 'C5', 'E4', 'B4', 'G4']
    for b in range(20):
        st = b * 7; ch = prog[b % 8]; sh = hz(ch[0]) / hz('E2')
        for q, v in ((0, 0.54), (2, 0.4), (4, 0.48)): s.add(st + q, stomp(v), 0.0)
        s.add(st + 6, clap(0.3), 0.1)
        for q, f, v in ((0, 1.0, 0.36), (1, 2.0, 0.2), (2, 1.0, 0.3), (3, 2.0, 0.2), (4, 1.0, 0.32), (5, 1.5, 0.24), (6, 2.0, 0.22)): s.add(st + q, logdrum(hz(ch[0]) * 2 * f, v), -0.3)
        for q, kd in ((0, 'open'), (1, 'mute'), (2, 'press'), (3, 'mute'), (4, 'open'), (5, 'mute'), (6, 'mute')): s.add(st + q, berimbau(hz(ch[0]), 0.24, kd), 0.3)
        for i, nn in enumerate(riff): s.add(st + i, balafon(hz(nn) * sh, (0.34 if i in (0, 2, 4) else 0.26) * (1.3 if b < 4 else 1.0)), -0.15)
        s.add(st, pizz(hz(ch[0]) / 2, 0.6), 0.0); s.add(st + 4, pizz(hz(ch[0]) / 2, 0.44), 0.0)
        s.add(st, didgeridoo(hz(ch[0]) * 2, 6.8 * s.beat, 0.18, 1.4), 0.0)
    mel = [(0, 'B5', 4), (4, 'C6', 3), (7, 'B5', 2), (9, 'A5', 2), (11, 'G5', 3), (14, 'F5', 4), (18, 'E5', 3), (21, 'G5', 2), (23, 'A5', 2), (25, 'B5', 3),
           (28, 'D6', 4), (32, 'C6', 3), (35, 'B5', 2), (37, 'A5', 2), (39, 'G5', 3), (42, 'A5', 4), (46, 'F5', 3), (49, 'G5', 2), (51, 'F5', 2), (53, 'E5', 3)]
    for k, base in enumerate((28, 84)):
        for p, nn, l in mel:
            for r in range(max(1, l // 2)): s.add(base + p + r * 2, balafon(hz(nn) / (2 if k == 0 else 1), (0.42 if k == 0 else 0.36) if r == 0 else 0.24), 0.2)
            if k: s.add(base + p, berimbau(hz(nn) / 8, 0.3, 'open'), -0.2)
    return s.render(0.3, 2.2)


@song('sketch_ch7_volcano_c')
def sketch_ch7_volcano_c():
    """C 火の山を登る：踏みしめる4拍子（150）。足踏みが4つ続き、一歩ずつ山を登るように、木琴の音型が小節ごとに上がっていく。割れ目太鼓が8分で駆け、唸る木の筒が脈打ち、後半は弓の弦と木琴が熱い旋律を（ヘの短い五音）"""
    s = Song(150, 16)
    prog = [('F2', 'Ab2', 'C3'), ('G2', 'Bb2', 'D3'), ('Ab2', 'C3', 'Eb3'), ('Bb2', 'Db3', 'F3')]   # 一歩ずつ上がる
    for b in range(16):
        st = b * 4; ch = prog[b % 4]
        for q in range(4): s.add(st + q, stomp(0.5 if q % 2 == 0 else 0.38), 0.0)
        for q in (1, 3): s.add(st + q, clap(0.28), 0.1)
        for i in range(8): s.add(st + i * 0.5, logdrum(hz(ch[0]) * 2 * (1.5 if i in (3, 6) else 1), 0.3 if i % 2 == 0 else 0.18), -0.3)
        arp = [ch[0], ch[1], ch[2], ch[1]]
        for i in range(8): s.add(st + i * 0.5, balafon(hz(arp[i % 4]) * 4, (0.32 if i % 2 == 0 else 0.24) * (1.3 if b < 4 else 1.0)), 0.2)
        s.add(st, pizz(hz(ch[0]) / 2, 0.58), 0.0); s.add(st + 2, pizz(hz(ch[2]) / 2, 0.44), 0.0)
        s.add(st, didgeridoo(hz(ch[0]) * 2, 3.8 * s.beat, 0.18, 2.5), 0.0)
        if b % 8 == 7: s.add(st + 3, rumble(2.0, 0.22), 0.0)
    mel = [(0, 'F4', 1.5), (1.5, 'Ab4', 0.5), (2, 'C5', 2), (4, 'Bb4', 1.5), (5.5, 'C5', 0.5), (6, 'D5', 2), (8, 'Eb5', 1.5), (9.5, 'C5', 0.5), (10, 'Ab4', 2), (12, 'F5', 2), (14, 'Eb5', 1), (15, 'Db5', 1)]
    for p, nn, l in mel: s.add(16 + p, berimbau(hz(nn) / 2, 0.5, 'open'), -0.15); s.add(16 + p + 0.5, berimbau(hz(nn) / 2, 0.2, 'mute'), -0.15)
    for base, o in ((32, 1), (48, 2)):
        for p, nn, l in mel:
            for r in range(max(1, int(l))): s.add(base + p + r, balafon(hz(nn) * o, 0.4 if r == 0 else 0.26), 0.0)
            if o == 2: s.add(base + p, berimbau(hz(nn) / 2, 0.3, 'open'), -0.2)
    return s.render(0.3, 2.2)


# ── 7章ステージ6〜7（黒曜の崖・火山の麓）の戦闘（2026-11-10 開発者が選んだ：案A 溶岩の地響き）──
VOL_PROG = [('C3', 'Eb3', 'G3'), ('C3', 'Eb3', 'G3'), ('Db3', 'F3', 'Ab3'), ('C3', 'Eb3', 'G3'), ('Bb2', 'Db3', 'F3'), ('Ab2', 'C3', 'Eb3'), ('Db3', 'F3', 'Ab3'), ('C3', 'Eb3', 'G3')]
VOL_MEL = [(0, 'C5', 3), (3, 'Db5', 3), (6, 'C5', 2), (8, 'Bb4', 1), (9, 'G4', 3), (12, 'Ab4', 3), (15, 'G4', 2), (17, 'F4', 1), (18, 'Eb4', 3), (21, 'F4', 3), (24, 'G4', 6),
           (30, 'Eb5', 3), (33, 'F5', 3), (36, 'Db5', 3), (39, 'C5', 3), (42, 'Bb4', 2), (44, 'Ab4', 1), (45, 'G4', 3)]
VOL_BOW = [(0, 'F3', 3), (3, 'Db3', 3), (6, 'Eb3', 3), (9, 'C3', 3), (12, 'Db3', 3), (15, 'F3', 3), (18, 'G3', 3), (21, 'Ab3', 2), (23, 'G3', 1)]   # 黒曜の崖（弓の弦が低く）


def vol_bar(s, b, ch, drum=1.0, clap_=0.3):
    st = b * 6
    s.add(st, stomp(0.56 * drum), 0.0); s.add(st + 3, stomp(0.46 * drum), 0.0); s.add(st + 5, stomp(0.3 * drum), 0.0)
    for q, f, v in ((0, 1.0, 0.42), (2, 1.0, 0.28), (3, 1.19, 0.36), (4, 1.0, 0.28), (5, 1.5, 0.24)): s.add(st + q, logdrum(hz(ch[0]) * f, v * drum), -0.2)
    s.add(st + 3, clap(clap_), 0.15)
    s.add(st, pizz(hz(ch[0]) / 2, 0.6), 0.0)


def vol_hits(s, b, ch, g=1.0):   # 木琴が地を打つ合図
    for q, v in ((0, 0.5), (1.5, 0.34), (3, 0.44), (4.5, 0.34)): s.add(b * 6 + q, balafon(hz(ch[0]) * 2 * (1.19 if q == 3 else 1), v * g), 0.1)


def vol_mel(s, base, mel, octave=1, v=0.46, bow=0.0):
    for p, nn, l in mel:
        for r in range(max(1, l // 2)): s.add(base + p + r * 2, balafon(hz(nn) * octave, v if r == 0 else v * 0.62), 0.1)
        if bow: s.add(base + p, berimbau(hz(nn) / 4, bow, 'open'), -0.2)


@song('bgm_battle_ch7_volcano')
def bgm_battle_ch7_volcano():
    """溶岩の地響き（7章 黒曜の崖・火山の麓）：重い6拍子（6/8・8分＝240・ハのフリギア・40小節）。足踏みと割れ目太鼓の低い音が地響きのように、唸る木の筒が低く太くうなる。木琴が暗い旋律を打ち、ときどき地鳴り。
    1〜4 前奏（木琴が地を打つ合図）／ 5〜12 木琴の暗い旋律 ／ 13〜16 黒曜の崖（弓の弦が低く語り、木琴が合図で答える）／ 17〜24 木琴が高く、弓の弦が支える ／ 25〜28 噴き上がる溶岩（地鳴り、木琴が同じ音を細かく打ち続け、太鼓が強く）／ 29〜36 頂点（木琴の上下で旋律）／ 37〜40 合図で頭へ"""
    s = Song(240, 40, beats=6)
    plan = VOL_PROG[:4] + VOL_PROG + VOL_PROG[4:] + VOL_PROG + [VOL_PROG[k] for k in (0, 2, 0, 2)] + VOL_PROG + VOL_PROG[4:]
    for b, ch in enumerate(plan):
        vol_bar(s, b, ch, 1.0, 0.3)
        if b % 8 == 7 or b == 24: s.add(b * 6, rumble(3.0, 0.3), 0.0)
    for k in range(5): s.add(k * 48, didgeridoo(hz('C2'), 47.8 * s.beat, 0.34 if k == 3 else 0.3, 1.2, 1.4), 0.0)
    for b in range(4): vol_hits(s, b, plan[b], 1.3); vol_hits(s, b, [plan[b][2]], 0.5); s.add(b * 6 + 3, berimbau(hz(plan[b][0]), 0.5, 'press'), -0.2)   # 1〜4
    vol_mel(s, 24, VOL_MEL, 1, 0.58); vol_mel(s, 24, VOL_MEL, 0.5, 0.26)   # 5〜12
    for p, nn, l in VOL_BOW: s.add(72 + p, berimbau(hz(nn), 0.68, 'press' if l == 3 and p % 6 == 3 else 'open'), -0.15); s.add(72 + p + 1, berimbau(hz(nn), 0.22, 'mute'), -0.15)   # 13〜16
    for b in range(12, 16): s.add(b * 6 + 4.5, balafon(hz(plan[b][2]) * 2, 0.4), 0.2); s.add(b * 6 + 5, balafon(hz(plan[b][0]) * 4, 0.34), 0.2)
    vol_mel(s, 96, VOL_MEL, 2, 0.44, 0.36); vol_mel(s, 96, VOL_MEL, 1, 0.3)   # 17〜24
    for b in range(24, 28):   # 25〜28：噴き上がる溶岩
        ch = plan[b]
        for q in range(6): s.add(b * 6 + q, balafon(hz(ch[0]) * 4, 0.4 if q % 3 == 0 else 0.28), 0.2); s.add(b * 6 + q + 0.5, balafon(hz(ch[2]) * 2, 0.2), -0.2)
    vol_mel(s, 168, VOL_MEL, 2, 0.44); vol_mel(s, 168, VOL_MEL, 1, 0.34, 0.32)   # 29〜36
    for b in range(36, 40): vol_hits(s, b, plan[b], 1.2); vol_hits(s, b, [plan[b][2]], 0.5); s.add(b * 6 + 3, berimbau(hz(plan[b][0]), 0.5, 'press'), -0.2)   # 37〜40
    return s.render(0.34, 2.6)


# ── 7章ステージ9〜10（囚人の採石場・監獄の跡）の試作：島に流された人々が石を切らされた採石場と、崩れた石の監獄。流刑の歴史の重さ ──
@song('sketch_ch7_prison_a')
def sketch_ch7_prison_a():
    """A 石切りの労働歌：重い4拍子（112）。2拍目と4拍目に割れ目太鼓が石を打つ槌のように鳴り、足踏みが重い。弓の弦が呼びかけると、皆が足踏みとクラップで答える労働歌。低い木琴が暗い旋律を、後半は高く（トの短調）"""
    s = Song(112, 16)
    prog = [('G2', 'Bb2', 'D3'), ('G2', 'Bb2', 'D3'), ('C3', 'Eb3', 'G3'), ('D3', 'F#3', 'A3')]
    for b in range(16):
        st = b * 4; ch = prog[b % 4]
        for q in (1, 3): s.add(st + q, logdrum(hz(ch[0]), 0.4), 0.3); s.add(st + q, logdrum(hz(ch[0]) * 2.5, 0.2), 0.3)   # 石を打つ槌
        s.add(st, stomp(0.56), 0.0); s.add(st + 2, stomp(0.46), 0.0)
        for q in range(4): s.add(st + q, pizz(hz(ch[0]) / 2 * (1.5 if q == 2 else 1), 0.55 if q == 0 else 0.4), 0.0)
        if b % 2 == 0:   # 弓の弦の呼びかけ
            for q, f in ((0, 1.0), (0.5, 1.2), (1, 1.33), (1.5, 1.5), (2, 1.33)): s.add(st + q, berimbau(hz(ch[0]) * f, 0.48, 'open'), -0.2)
        else:   # 皆の答え
            for q in (0, 0.5, 1.5): s.add(st + q, stomp(0.42), 0.0)
            for q in (1, 2, 3): s.add(st + q, clap(0.34), 0.1)
        s.add(st, didgeridoo(hz(ch[0]), 3.8 * s.beat, 0.2, 1.0), 0.0)
    mel = [(0, 'G4', 1.5), (1.5, 'Bb4', 0.5), (2, 'C5', 1), (3, 'D5', 1), (4, 'Eb5', 2), (6, 'D5', 2), (8, 'C5', 1.5), (9.5, 'Bb4', 0.5), (10, 'A4', 1), (11, 'F#4', 1), (12, 'G4', 4)]
    for base, o in ((16, 0.5), (32, 1), (48, 1)):
        for p, nn, l in mel:
            for r in range(max(1, int(l))): s.add(base + p + r, balafon(hz(nn) * o, (0.6 if o < 1 else 0.38) if r == 0 else (0.38 if o < 1 else 0.24)), 0.1)
            if o < 1: s.add(base + p, balafon(hz(nn), 0.3), 0.25)
            if base == 48: s.add(base + p, balafon(hz(nn) * 2, 0.22), 0.25)
    for b in range(4):
        for q, v in ((0, 0.6), (1, 0.4), (2, 0.5), (3, 0.4)): s.add(b * 4 + q, balafon(hz(prog[b][(0, 2, 0, 1)[q]]) * 2, v), 0.1)
    return s.render(0.32, 2.4)


@song('sketch_ch7_prison_b')
def sketch_ch7_prison_b():
    """B 崩れた監獄：不安な5拍子（3＋2・138）。弓の弦が同じ音型を回り続け、割れ目太鼓が崩れた石壁に響くように左右で鳴る。唸る木の筒が低く続き、木琴が途切れ途切れの旋律。後半は足踏みとクラップが加わり、旋律が高く（ニの短調）"""
    s = Song(138, 16, beats=5)
    prog = [('D3', 'F3', 'A3'), ('D3', 'F3', 'A3'), ('Bb2', 'D3', 'F3'), ('A2', 'C#3', 'E3')]
    for b in range(16):
        st = b * 5; ch = prog[b % 4]
        for q, kd in ((0, 'open'), (1, 'mute'), (1.5, 'mute'), (2, 'press'), (3, 'open'), (4, 'mute'), (4.5, 'press')): s.add(st + q, berimbau(hz(ch[0]), 0.3, kd), 0.2)
        for q, f, pan in ((0, 1.0, 0.45), (1.5, 1.5, -0.45), (3, 1.0, 0.45), (4, 1.33, -0.45)): s.add(st + q, logdrum(hz(ch[0]) * f, 0.36), pan)
        s.add(st, stomp(0.5), 0.0); s.add(st + 3, stomp(0.4), 0.0)
        if b >= 8: s.add(st + 2, clap(0.3), 0.1); s.add(st + 4, clap(0.3), 0.1); s.add(st + 4.5, stomp(0.3), 0.0)
        s.add(st, pizz(hz(ch[0]) / 2, 0.58), 0.0); s.add(st + 3, pizz(hz(ch[2]) / 2, 0.42), 0.0)
        if b < 4:
            for q, j, v in ((0, 0, 0.6), (1, 2, 0.4), (2, 1, 0.44), (3, 2, 0.52), (4, 1, 0.42)): s.add(st + q, balafon(hz(ch[j]) * 2, v), 0.1)
            s.add(st + 2, clap(0.26), 0.1)
    s.add(0, didgeridoo(hz('D2'), 80 * s.beat, 0.26, 0.9, 1.2), 0.0)
    mel = [(0, 'A4', 2), (3, 'D5', 1), (4, 'C5', 1), (5, 'Bb4', 2), (8, 'A4', 2), (10, 'F4', 2), (13, 'G4', 1), (14, 'A4', 1), (15, 'Bb4', 2), (18, 'A4', 1), (19, 'G4', 1),
           (20, 'A4', 2), (23, 'C#5', 2), (25, 'D5', 3), (28, 'E5', 1), (29, 'F5', 1), (30, 'E5', 2), (33, 'D5', 2), (35, 'C#5', 2), (37, 'A4', 3)]
    for base, o in ((20, 1), (60, 2)):
        for p, nn, l in mel:
            if base + p >= 80: break
            s.add(base + p, balafon(hz(nn) * o, 0.48 if o == 1 else 0.32), 0.15)
            if l >= 2: s.add(base + p + 1, balafon(hz(nn) * o, 0.28 if o == 1 else 0.2), 0.15)
            if o == 2: s.add(base + p, balafon(hz(nn), 0.2), -0.1)
    return s.render(0.34, 2.6)


@song('sketch_ch7_prison_c')
def sketch_ch7_prison_c():
    """C 脱獄の足音：駆ける3拍子（180）。足踏みが1拍目に、クラップが3拍目で追い立て、割れ目太鼓と弓の弦が交互に鳴って逃げる足音のように。木琴が速い旋律で駆け、後半は弓の弦と追いかけ合う（イの短調）"""
    s = Song(180, 24, beats=3)
    prog = [('A2', 'C3', 'E3'), ('A2', 'C3', 'E3'), ('F2', 'A2', 'C3'), ('E2', 'G#2', 'B2')]
    for b in range(24):
        st = b * 3; ch = prog[(b // 2) % 4]
        s.add(st, stomp(0.54 if b % 2 == 0 else 0.42), 0.0); s.add(st + 2, clap(0.3), 0.1)
        for q, f in ((0, 1.0), (1, 1.5), (2, 1.33)): s.add(st + q, logdrum(hz(ch[0]) * 2 * f, 0.3), -0.35)
        for q, kd in ((0.5, 'mute'), (1.5, 'press'), (2.5, 'mute')): s.add(st + q, berimbau(hz(ch[0]), 0.26, kd), 0.35)
        if b % 2 == 0: s.add(st, pizz(hz(ch[0]) / 2, 0.58), 0.0)
        s.add(st + 1.5, pizz(hz(ch[2]) / 2, 0.38), 0.0)
        if b % 2 == 0: s.add(st, didgeridoo(hz(ch[0]) * 2, 5.8 * s.beat, 0.18, 1.5), 0.0)
        if b < 4:
            for q in (0, 1, 2): s.add(st + q, balafon(hz(ch[q]) * 4, 0.24 if q == 0 else 0.18), 0.1)
    mel = [(0, 'E5', 1), (1, 'A5', 1), (2, 'C6', 1), (3, 'B5', 2), (5, 'A5', 1), (6, 'G#5', 1), (7, 'A5', 1), (8, 'B5', 1), (9, 'E5', 3),
           (12, 'F5', 1), (13, 'A5', 1), (14, 'C6', 1), (15, 'D6', 2), (17, 'C6', 1), (18, 'B5', 1), (19, 'A5', 1), (20, 'G#5', 1), (21, 'B5', 3)]
    for p, nn, l in mel: s.add(12 + p, balafon(hz(nn) / 2, 0.46), 0.1)
    for p, nn, l in mel: s.add(36 + p, balafon(hz(nn) / 2, 0.42), 0.1); s.add(36 + p + 1.5, berimbau(hz(nn) / 4, 0.36, 'open'), -0.2)
    for p, nn, l in mel: s.add(60 + p, balafon(hz(nn), 0.36), 0.1); s.add(60 + p, balafon(hz(nn) / 2, 0.26), -0.1)
    return s.render(0.3, 2.2)


# ── 7章ステージ9〜10（囚人の採石場・監獄の跡）の戦闘（2026-11-10 開発者が選んだ：案A 石切りの労働歌）──
PRI_PROG = [('G2', 'Bb2', 'D3'), ('G2', 'Bb2', 'D3'), ('C3', 'Eb3', 'G3'), ('D3', 'F#3', 'A3')]
PRI_HAUL = [('Eb3', 'G3', 'Bb3'), ('Eb3', 'G3', 'Bb3'), ('C3', 'Eb3', 'G3'), ('D3', 'F#3', 'A3')]   # 石を運ぶ
PRI_MEL = [(0, 'G4', 1.5), (1.5, 'Bb4', 0.5), (2, 'C5', 1), (3, 'D5', 1), (4, 'Eb5', 2), (6, 'D5', 2), (8, 'C5', 1.5), (9.5, 'Bb4', 0.5), (10, 'A4', 1), (11, 'F#4', 1), (12, 'G4', 4)]
PRI_MEL2 = [(0, 'D5', 1.5), (1.5, 'C5', 0.5), (2, 'Bb4', 1), (3, 'G4', 1), (4, 'C5', 2), (6, 'Bb4', 1), (7, 'A4', 1), (8, 'Bb4', 1.5), (9.5, 'C5', 0.5), (10, 'D5', 1), (11, 'Eb5', 1), (12, 'D5', 2), (14, 'F#4', 2)]
PRI_BOW = [(0, 'Eb3', 2), (2, 'G3', 1), (3, 'Bb3', 1), (4, 'G3', 2), (6, 'Eb3', 2), (8, 'C3', 1.5), (9.5, 'Eb3', 0.5), (10, 'G3', 2), (12, 'D3', 1), (13, 'F#3', 1), (14, 'A3', 2)]


def pri_bar(s, b, ch, work=True):
    st = b * 4
    for q in (1, 3): s.add(st + q, logdrum(hz(ch[0]), 0.4), 0.3); s.add(st + q, logdrum(hz(ch[0]) * 2.5, 0.2), 0.3)   # 石を打つ槌
    s.add(st, stomp(0.56), 0.0); s.add(st + 2, stomp(0.46), 0.0)
    for q in range(4): s.add(st + q, pizz(hz(ch[0]) / 2 * (1.5 if q == 2 else 1), 0.55 if q == 0 else 0.4), 0.0)
    if work:
        if b % 2 == 0:   # 弓の弦の呼びかけ
            for q, f in ((0, 1.0), (0.5, 1.2), (1, 1.33), (1.5, 1.5), (2, 1.33)): s.add(st + q, berimbau(hz(ch[0]) * f, 0.48, 'open'), -0.2)
        else:   # 皆の答え
            for q in (0, 0.5, 1.5): s.add(st + q, stomp(0.42), 0.0)
            for q in (1, 2, 3): s.add(st + q, clap(0.34), 0.1)
    s.add(st, didgeridoo(hz(ch[0]), 3.8 * s.beat, 0.2, 1.0), 0.0)


def pri_mel(s, base, mel, o=1.0, v=0.38, hi=0.0):
    for p, nn, l in mel:
        for r in range(max(1, int(l))): s.add(base + p + r, balafon(hz(nn) * o, v if r == 0 else v * 0.63), 0.1)
        if o < 1: s.add(base + p, balafon(hz(nn), 0.3), 0.25)
        if hi: s.add(base + p, balafon(hz(nn) * 2, hi), 0.25)


def pri_hits(s, b, ch):
    for q, v in ((0, 0.6), (1, 0.4), (2, 0.5), (3, 0.4)): s.add(b * 4 + q, balafon(hz(ch[(0, 2, 0, 1)[q]]) * 2, v), 0.1)


@song('bgm_battle_ch7_prison')
def bgm_battle_ch7_prison():
    """石切りの労働歌（7章 囚人の採石場・監獄の跡）：重い4拍子（112・トの短調・28小節）。2拍目と4拍目に割れ目太鼓が石を打つ槌のように鳴り、足踏みが重い。弓の弦が呼びかけると、皆が足踏みとクラップで答える労働歌。唸る木の筒が小節ごとに。
    1〜4 前奏（木琴の合図と労働の掛け合い）／ 5〜8 低い木琴の暗い旋律 ／ 9〜12 旋律を中ほどで ／ 13〜16 石を運ぶ（弓の弦が長く歌い、クラップが毎小節）／ 17〜20 旋律の続き ／ 21〜24 頂点（木琴が上下で）／ 25〜28 掛け合いだけで頭へ"""
    s = Song(112, 28)
    plan = PRI_PROG * 3 + PRI_HAUL + PRI_PROG * 3
    for b, ch in enumerate(plan):
        pri_bar(s, b, ch, work=not (12 <= b < 16))
    for b in list(range(4)) + list(range(24, 28)): pri_hits(s, b, plan[b])
    pri_mel(s, 16, PRI_MEL, 0.5, 0.6)   # 5〜8
    pri_mel(s, 32, PRI_MEL, 1, 0.44)   # 9〜12
    for p, nn, l in PRI_BOW: s.add(48 + p, berimbau(hz(nn), 0.6, 'open'), -0.15); s.add(48 + p + 0.5, berimbau(hz(nn), 0.24, 'mute'), -0.15)   # 13〜16
    for b in range(12, 16):
        st = b * 4
        for q in (1, 3): s.add(st + q, clap(0.32), 0.1)
        for q in (0.5, 2.5):
            for j, nn in enumerate(plan[b]): s.add(st + q, balafon(hz(nn) * 2, 0.26 if j == 0 else 0.18), 0.25)
    pri_mel(s, 64, PRI_MEL2, 1, 0.44)   # 17〜20
    pri_mel(s, 80, PRI_MEL, 1, 0.38, 0.24)   # 21〜24
    return s.render(0.32, 2.4)


# ── 7章ステージ4のボス「砂塵の狩人」と「砂漠の破壊者」（この大陸の、それぞれの分野の頂点）の試作。狩人＝何本もの弓を同時に放つ、どれも致命的で外さない。破壊者＝巨大な棍棒の重い一撃、どっしり構える頼もしさ。密林の合図（4拍子・126）から2秒で入れ替わり、7章のどの曲とも違う拍子と音階で、ボス戦の緊張を ──
def volley(s, t, root, v=0.36, gap=0.04):
    """狩人の一斉射：3本の弓の弦が左・中・右からほぼ同時に（少しずつずれて）鳴る"""
    for k, (f, pan) in enumerate(((2.0, -0.6), (3.0, 0.0), (4.0, 0.6))): s.add(t + k * gap, berimbau(root * f, v * (1.0 if k == 0 else 0.8), 'open'), pan)


def club(s, t, root, v=1.0):
    """破壊者の棍棒の一撃「ドォン」：重い足踏み・いちばん低い割れ目太鼓・木琴の低くぶつかる和音"""
    s.add(t, stomp(0.64 * v), 0.0); s.add(t, logdrum(root / 2, 0.5 * v), 0.0); s.add(t + 0.02, stomp(0.4 * v), 0.0)
    for f in (1.0, 1.06): s.add(t, balafon(root * f, 0.4 * v), 0.0)


def sandstorm(dur, vel=0.06):
    """砂塵：ざらついた風が巻き上がって引く"""
    n = n_of(dur); t = np.arange(n) / SR
    x = bp(pink(dur), 900, 3000) * (0.6 + 0.4 * np.sin(2 * np.pi * 0.7 * t)) * np.sin(np.pi * t / dur) ** 1.2
    return lp(x, 2500, 2) / (np.abs(x).max() + 1e-9) * vel


@song('sketch_ch7_boss4_a')
def sketch_ch7_boss4_a():
    """A 弓と棍棒：つまずく7拍子（2＋2＋3・8分＝350）。頭の2＋2で狩人が3本の弓を同時に放ち、残りの3で破壊者の棍棒が「ドォン」と振り下ろされる。木琴が半音でぶつかる緊張の音型、狩人の速い旋律と、破壊者の重い旋律（弓の弦と低い木琴）が後半で重なる（イのフリギア）"""
    s = Song(350, 16, beats=7)
    prog = [('A2', 'C3', 'E3'), ('A2', 'C3', 'E3'), ('Bb2', 'D3', 'F3'), ('A2', 'C3', 'E3'), ('G2', 'Bb2', 'D3'), ('F2', 'A2', 'C3'), ('Bb2', 'D3', 'F3'), ('E2', 'G#2', 'B2')]
    ost = ['A4', 'Bb4', 'A4', 'E5', 'F4', 'E4', 'Bb4']
    for b in range(16):
        st = b * 7; ch = prog[b % 8]; r = hz(ch[0])
        volley(s, st, r); volley(s, st + 2, r * (1.06 if b % 2 else 1), 0.3)
        club(s, st + 4, r, 0.9 if b % 2 == 0 else 1.0)
        for q, f, v in ((1, 1.5, 0.22), (3, 1.5, 0.24), (5, 1.0, 0.28), (6, 1.33, 0.26)): s.add(st + q, logdrum(r * 2 * f, v), -0.3)
        s.add(st + 6, clap(0.3), 0.1)
        for i, nn in enumerate(ost): s.add(st + i, balafon(hz(nn) * (r / hz('A2') if b % 8 in (2, 6) else 1), (0.3 if i in (0, 4) else 0.22) * (1.3 if b < 4 else 1.0)), 0.25)
        s.add(st, pizz(r / 2, 0.6), 0.0)
        s.add(st, didgeridoo(r, 6.8 * s.beat, 0.2, 2.2, 1.4), 0.0)
    hunt = [(0, 'E5'), (0.5, 'F5'), (1, 'E5'), (2, 'C5'), (2.5, 'D5'), (3, 'E5'), (4, 'A5'), (5, 'G5'), (6, 'F5'),
            (7, 'E5'), (7.5, 'F5'), (8, 'G5'), (9, 'A5'), (9.5, 'Bb5'), (10, 'A5'), (11, 'G5'), (12, 'F5'), (13, 'E5')]
    might = [(0, 'A3', 7), (7, 'G3', 4), (11, 'F3', 3), (14, 'Bb3', 7), (21, 'A3', 7)]
    for base in (28, 84):
        for q, nn in hunt + [(14 + q, nn) for q, nn in hunt]: s.add(base + q, balafon(hz(nn), 0.27 if base == 28 else 0.2), 0.3)
    for base in (56, 84):
        for p, nn, l in might:
            for k in range(0, l, 3 if l > 3 else l): s.add(base + p + k, berimbau(hz(nn), 0.56 if k == 0 else 0.36, 'press' if k else 'open'), -0.25)
            s.add(base + p, balafon(hz(nn), 0.52), -0.15); s.add(base + p + 3, balafon(hz(nn), 0.32), -0.15)
    return s.render(0.3, 2.2)


@song('sketch_ch7_boss4_b')
def sketch_ch7_boss4_b():
    """B 狙いと一撃：張りつめた速い4拍子（168）。1拍目と3拍目に狩人の3本の弓が3連で左・中・右から射ち込まれ、割れ目太鼓が8分で迫る。4小節ごとに音がぴたりと止まり、破壊者の棍棒が「ドォン」と2度。木琴が低くうなる旋律（ホのフリギア・ドミナント＝ファとソ♯）"""
    s = Song(168, 16)
    prog = [('E2', 'G#2', 'B2'), ('E2', 'G#2', 'B2'), ('F2', 'A2', 'C3'), ('E2', 'G#2', 'B2')]
    for b in range(16):
        st = b * 4; ch = prog[b % 4]; r = hz(ch[0]); stop = b % 4 == 3
        for q in ((0, 2) if not stop else (0,)):
            for k, (f, pan) in enumerate(((2.0, -0.6), (3.0, 0.0), (4.0, 0.6))): s.add(st + q + k / 3, berimbau(r * f, 0.34, 'open'), pan)
        for i in range(8 if not stop else 4): s.add(st + i * 0.5, logdrum(r * 2 * (1.5 if i in (3, 6) else 1), 0.3 if i % 2 == 0 else 0.18), -0.3)
        if not stop:
            s.add(st, stomp(0.54), 0.0); s.add(st + 2.5, stomp(0.4), 0.0)
            for q in (1, 3): s.add(st + q, clap(0.32), 0.1)
            s.add(st, didgeridoo(r * 2, 3.8 * s.beat, 0.2, 2.6), 0.0)
        else:   # 止まって、棍棒が2度
            s.add(st, stomp(0.5), 0.0); s.add(st + 1, clap(0.3), 0.1)
            club(s, st + 2, r * 2, 1.1); club(s, st + 3, r * 2, 1.2)
            s.add(st + 2, rumble(1.5, 0.22), 0.0)
        s.add(st, pizz(r / 2, 0.62), 0.0)
    mel = [(0, 'E4', 1), (1, 'F4', 0.5), (1.5, 'G#4', 0.5), (2, 'A4', 1), (3, 'G#4', 1), (4, 'F4', 1.5), (5.5, 'E4', 0.5), (6, 'D4', 1), (7, 'E4', 1),
           (8, 'B4', 1), (9, 'C5', 0.5), (9.5, 'B4', 0.5), (10, 'A4', 1), (11, 'G#4', 1)]
    for base, o, v in ((0, 1, 0.5), (16, 1, 0.46), (32, 2, 0.4), (48, 2, 0.36)):
        for p, nn, l in mel:
            s.add(base + p, balafon(hz(nn) * o, v), 0.15)
            if l >= 1: s.add(base + p + 0.5, balafon(hz(nn) * o, v * 0.55), 0.15)
            if o == 2: s.add(base + p, balafon(hz(nn), 0.26), -0.1)
    for b in range(4, 16, 4): s.add(b * 4, sandstorm(4 * 60 / 168 * 3, 0.05), 0.0)
    return s.render(0.3, 2.2)


@song('sketch_ch7_boss4_c')
def sketch_ch7_boss4_c():
    """C 砂塵の決闘：砂漠の風のような9拍子（2＋2＋2＋3・8分＝378）。2つずつの3回で狩人の弓が1本、2本、3本と増えて放たれ、最後の3で破壊者の棍棒。砂塵が巻き上がり、木琴が砂漠を思わせる音階（トのヒジャーズ＝ラ♭とシ）で緊張の旋律。後半は旋律が高く、棍棒が2度（トのヒジャーズ）"""
    s = Song(378, 16, beats=9)
    prog = [('G2', 'B2', 'D3'), ('G2', 'B2', 'D3'), ('Ab2', 'C3', 'Eb3'), ('G2', 'B2', 'D3'), ('F2', 'Ab2', 'C3'), ('Eb2', 'G2', 'Bb2'), ('Ab2', 'C3', 'Eb3'), ('G2', 'B2', 'D3')]
    for b in range(16):
        st = b * 9; ch = prog[b % 8]; r = hz(ch[0])
        for n_, q in ((1, 0), (2, 2), (3, 4)):   # 弓が1本、2本、3本
            for k, (f, pan) in enumerate(((2.0, -0.6), (3.0, 0.6), (4.0, 0.0))[:n_]): s.add(st + q + k * 0.04, berimbau(r * f, 0.34 if k == 0 else 0.28, 'open'), pan)
        club(s, st + 6, r * 2, 1.0)
        if b >= 8: club(s, st + 7.5, r * 2, 0.7)
        for q, f, v in ((1, 1.5, 0.22), (3, 1.5, 0.24), (5, 1.33, 0.26), (8, 1.5, 0.26)): s.add(st + q, logdrum(r * 2 * f, v), -0.3)
        s.add(st + 2, stomp(0.36), 0.0); s.add(st + 4, stomp(0.4), 0.0); s.add(st + 8, clap(0.3), 0.1)
        s.add(st, pizz(r / 2, 0.6), 0.0)
        s.add(st, didgeridoo(r, 8.8 * s.beat, 0.2, 1.6, 1.4), 0.0)
        if b < 4:
            for q, nn in ((0, 'G4'), (2, 'Ab4'), (4, 'B4'), (6, 'G4'), (8, 'Ab4')): s.add(st + q, balafon(hz(nn), 0.46), 0.2)
        if b % 4 == 0: s.add(st, sandstorm(9 * 4 * 60 / 378, 0.06), 0.0)
    mel = [(0, 'D5', 4), (4, 'Eb5', 2), (6, 'D5', 3), (9, 'C5', 2), (11, 'B4', 2), (13, 'Ab4', 2), (15, 'G4', 3), (18, 'Ab4', 2), (20, 'B4', 2), (22, 'C5', 2), (24, 'D5', 3),
           (27, 'G5', 4), (31, 'F5', 2), (33, 'Eb5', 3), (36, 'D5', 2), (38, 'C5', 2), (40, 'B4', 2), (42, 'Ab4', 3), (45, 'B4', 2), (47, 'C5', 2), (49, 'B4', 2), (51, 'G4', 3)]
    for k, base in enumerate((36, 90)):
        for p, nn, l in mel:
            if base + p >= 144: break
            for rr in range(max(1, l // 2)): s.add(base + p + rr * 2, balafon(hz(nn) * (1 if k == 0 else 2), (0.44 if k == 0 else 0.36) if rr == 0 else 0.26), 0.2)
            if k: s.add(base + p, balafon(hz(nn), 0.24), -0.1)
    return s.render(0.3, 2.2)


# ── 7章ステージ4のボス「砂塵の狩人」と「砂漠の破壊者」（2026-11-10 開発者が選んだ：案B 狙いと一撃。「音がそれぞれ独立しているので、もっと馴染ませて」）──
B74_PROG = [('E2', 'G#2', 'B2'), ('E2', 'G#2', 'B2'), ('F2', 'A2', 'C3'), ('E2', 'G#2', 'B2')]
B74_MIGHT = [('F2', 'A2', 'C3'), ('F2', 'A2', 'C3'), ('E2', 'G#2', 'B2'), ('E2', 'G#2', 'B2')]   # 破壊者がどっしり構える
B74_MEL = [(0, 'E4', 1), (1, 'F4', 0.5), (1.5, 'G#4', 0.5), (2, 'A4', 1), (3, 'G#4', 1), (4, 'F4', 1.5), (5.5, 'E4', 0.5), (6, 'D4', 1), (7, 'E4', 1),
           (8, 'B4', 1), (9, 'C5', 0.5), (9.5, 'B4', 0.5), (10, 'A4', 1), (11, 'G#4', 1)]
B74_MEL2 = [(0, 'B4', 1), (1, 'C5', 0.5), (1.5, 'B4', 0.5), (2, 'G#4', 1), (3, 'A4', 1), (4, 'F4', 1.5), (5.5, 'G#4', 0.5), (6, 'A4', 1), (7, 'B4', 1),
            (8, 'E5', 1), (9, 'F5', 0.5), (9.5, 'E5', 0.5), (10, 'D5', 1), (11, 'B4', 1)]
B74_MIGHT_MEL = [(0, 'C4', 3), (3, 'A3', 1), (4, 'F3', 4), (8, 'G#3', 3), (11, 'B3', 1)]


def b74_volley(s, t, ch, v=0.32, step=1 / 3):
    """狩人の3本の弓：和音の音で、左・中・右から3連で（旋律と同じ和音に馴染ませる）"""
    for k, (nn, pan) in enumerate(((ch[0], -0.35), (ch[1], 0.0), (ch[2], 0.35))): s.add(t + k * step, berimbau(hz(nn) * 2, v * (1.0 if k == 0 else 0.85), 'open'), pan)


def b74_club(s, t, ch, v=1.0):
    """破壊者の棍棒「ドォン」：重い足踏み・低い割れ目太鼓・木琴の和音（曲の和音で）"""
    r = hz(ch[0])
    s.add(t, stomp(0.46 * v), 0.0); s.add(t + 0.02, stomp(0.28 * v), 0.0); s.add(t, logdrum(r, 0.36 * v), 0.0)
    for nn, g in ((ch[0], 1.0), (ch[2], 0.8), (ch[1], 0.6)): s.add(t, balafon(hz(nn) * 2, 0.4 * v * g), 0.0)


def b74_mel(s, base, mel, o=1, v=0.46, low=0.0):
    for p, nn, l in mel:
        s.add(base + p, balafon(hz(nn) * o, v), 0.12)
        if l >= 1: s.add(base + p + 0.5, balafon(hz(nn) * o, v * 0.55), 0.12)
        s.add(base + p, berimbau(hz(nn) * o / 2, v * 0.4, 'open'), -0.12)   # 弓の弦を薄く重ねて馴染ませる
        if low: s.add(base + p, balafon(hz(nn) * o / 2, low), -0.1)


@song('bgm_boss_ch7_s4')
def bgm_boss_ch7_s4():
    """狙いと一撃（7章ステージ4のボス 砂塵の狩人と砂漠の破壊者）：張りつめた速い4拍子（168・ホのフリギア・ドミナント＝ファとソ♯・44小節）。1拍目と3拍目に狩人の3本の弓が和音の3連で射ち込まれ、割れ目太鼓が8分で迫る。4小節ごとに音が止まり、破壊者の棍棒が「ドォン」と2度。唸る木の筒が途切れず全体をつなぐ。
    1〜4 前奏（低い木琴の旋律）／ 5〜12 木琴の旋律とその続き ／ 13〜20 狩人（弓が拍ごとに、木琴が高く細かく）／ 21〜28 破壊者（どっしりした半分の速さ、棍棒が1拍目と3拍目、弓の弦と低い木琴の重い旋律）／ 29〜36 頂点（旋律を高く）／ 37〜44 2人が一緒に（狩人の弓と破壊者の棍棒が重なり）頭へ"""
    s = Song(168, 44)
    plan = B74_PROG * 5 + B74_MIGHT * 2 + B74_PROG * 4
    for b, ch in enumerate(plan):
        st = b * 4; r = hz(ch[0]); stop = b % 4 == 3; hunt = 12 <= b < 20; might = 20 <= b < 28
        if not stop:
            if might:
                b74_club(s, st, ch, 1.0); b74_club(s, st + 2, ch, 0.9)
                for q in (1, 2.5): s.add(st + q, balafon(hz(ch[2]) * 2, 0.3), 0.2); s.add(st + q, balafon(hz(ch[1]) * 2, 0.24), 0.2)
                b74_volley(s, st + 3, ch, 0.24, 0.25)
                for q in (1, 3): s.add(st + q, clap(0.3), 0.1)
                for i in range(4): s.add(st + i, logdrum(r * 2 * (1.5 if i == 3 else 1), 0.28 if i % 2 == 0 else 0.18), -0.25)
            else:
                for q in ((0, 1, 2, 3) if hunt else (0, 2)): b74_volley(s, st + q, ch, 0.28 if hunt else 0.32)
                for i in range(8): s.add(st + i * 0.5, logdrum(r * 2 * (1.5 if i in (3, 6) else 1), 0.28 if i % 2 == 0 else 0.16), -0.25)
                s.add(st, stomp(0.42), 0.0); s.add(st + 2.5, stomp(0.3), 0.0)
                for q in (1, 3): s.add(st + q, clap(0.3), 0.1)
                if b >= 36: b74_club(s, st + 2, ch, 0.6)
        else:   # 止まって、棍棒が2度
            s.add(st, stomp(0.5), 0.0); s.add(st + 1, clap(0.3), 0.1)
            for i in range(4): s.add(st + i * 0.5, logdrum(r * 2, 0.22 if i % 2 == 0 else 0.14), -0.25)
            b74_club(s, st + 2, ch, 1.05); b74_club(s, st + 3, ch, 1.15)
            s.add(st + 2, rumble(1.5, 0.2), 0.0)
        s.add(st, pizz(r / 2, 0.44), 0.0)
        if b % 4 == 0: s.add(st, didgeridoo(hz('E2'), 15.9 * s.beat, 0.24 if not might else 0.28, 1.4, 1.2), 0.0)   # 途切れずつなぐ
    for b in range(0, 44, 8): s.add(b * 4 + 16, sandstorm(4 * 60 / 168 * 3, 0.045), 0.0)
    b74_mel(s, 0, B74_MEL, 0.5, 0.76, 0.0); b74_mel(s, 0, B74_MEL, 1, 0.3)   # 1〜4
    for b in range(3): s.add(b * 4, balafon(hz(plan[b][0]) * 2, 0.36), 0.12)
    b74_mel(s, 16, B74_MEL, 1, 0.44); b74_mel(s, 32, B74_MEL2, 1, 0.38)   # 5〜12
    for b in range(12, 20):   # 13〜20：狩人（木琴が高く細かく）
        if b % 4 == 3: continue
        ch = plan[b]
        for i in range(8): s.add(b * 4 + i * 0.5, balafon(hz(ch[(0, 1, 2, 1)[i % 4]]) * 4, 0.26 if i % 2 == 0 else 0.18), 0.25)
    b74_mel(s, 48, B74_MEL, 1, 0.3); b74_mel(s, 64, B74_MEL2, 1, 0.3)
    for base in (80, 96):   # 21〜28：破壊者
        for p, nn, l in B74_MIGHT_MEL:
            s.add(base + p, berimbau(hz(nn), 0.7, 'press'), -0.2); s.add(base + p, balafon(hz(nn), 0.62), -0.1); s.add(base + p, balafon(hz(nn) * 2, 0.3), 0.1)
            if l >= 3: s.add(base + p + 2, balafon(hz(nn), 0.38), -0.1); s.add(base + p + 2, berimbau(hz(nn), 0.36, 'open'), -0.2)
    b74_mel(s, 112, B74_MEL, 2, 0.38, 0.26); b74_mel(s, 128, B74_MEL2, 2, 0.38, 0.26)   # 29〜36
    b74_mel(s, 144, B74_MEL, 1, 0.4); b74_mel(s, 160, B74_MEL2, 1, 0.4)   # 37〜44
    return s.render(0.38, 2.6)


# ── 7章ステージ8のボス「鉄破の鍛冶王」と「砂海の賢者」（この大陸の、それぞれの分野の頂点）の試作。2026-11-10 開発者の注文：ボスは楽器を変え、ドワーフらしい金属の音（鍛冶王＝3章の金床と金管の角笛）と、エルフらしい森の音（賢者＝2章の笛・ダルシマー・エルフの声）を、7章の土台（足踏み・クラップ・割れ目太鼓・唸る木の筒）の上で。密林の合図（4拍子・126）から2秒で入れ替わり、7章のどの曲とも違う拍子で ──
def anvil_f(ch):
    """金床の音程を和音の音（500〜800Hz）にそろえる"""
    f = hz(ch[0])
    while f < 500: f *= 2
    return f


def smith_strike(s, t, ch, v=1.0):
    """鍛冶王の槌：3章の金床（和音の音程）と重い足踏みと低い割れ目太鼓を一緒に"""
    s.add(t, forge(0.32 * v, anvil_f(ch)), 0.15); s.add(t, stomp(0.4 * v), 0.0); s.add(t, logdrum(hz(ch[0]), 0.3 * v), 0.0)


def smith_horn(s, t, ch, dur, v=0.14):
    """鍛冶王の角笛：ドワーフの金管で和音を太く"""
    for j, nn in enumerate(ch): s.add(t, brass(hz(nn), dur, v * (1.0 if j == 0 else 0.8)), (-0.15, 0.0, 0.15)[j])


@song('sketch_ch7_boss8_a')
def sketch_ch7_boss8_a():
    """A 鉄と砂：力強い5拍子（3＋2・8分＝312）。3の所で鍛冶王が金床を「カン・カン・カーン」と打ち、角笛が和音を吹き鳴らす。2の所で砂が流れるようにダルシマーが下る。賢者の旋律はエルフの笛が歌い、エルフの声が後ろで包む（ニのヒジャーズ＝ミ♭とファ♯）"""
    s = Song(312, 20, beats=5)
    prog = [('D3', 'F#3', 'A3'), ('D3', 'F#3', 'A3'), ('Eb3', 'G3', 'Bb3'), ('D3', 'F#3', 'A3'), ('C3', 'Eb3', 'G3'), ('Bb2', 'D3', 'F3'), ('Eb3', 'G3', 'Bb3'), ('D3', 'F#3', 'A3')]
    for b in range(20):
        st = b * 5; ch = prog[b % 8]; r = hz(ch[0])
        smith_strike(s, st, ch, 1.0); s.add(st + 1, forge(0.16, anvil_f(ch) * 1.5), 0.2); smith_strike(s, st + 2, ch, 0.8)
        smith_horn(s, st, ch, 2.8 * s.beat, 0.13 if b >= 4 else 0.17)
        for i, nn in enumerate((ch[2], ch[1], ch[0], ch[1])): s.add(st + 3 + i * 0.5, dulcimer(hz(nn) * 4, 0.3 if i == 0 else 0.22), -0.25)   # 砂が流れる
        s.add(st + 3, clap(0.3), 0.1); s.add(st + 4, stomp(0.32), 0.0)
        for q, f in ((1, 1.5), (3.5, 1.33), (4.5, 1.5)): s.add(st + q, logdrum(r * 2 * f, 0.22), -0.3)
        s.add(st, pizz(r / 2, 0.5), 0.0)
        if b % 4 == 0: s.add(st, didgeridoo(hz('D2'), 19.8 * s.beat, 0.22, 1.0, 1.3), 0.0)
    sage = [(0, 'A4', 5), (5, 'Bb4', 3), (8, 'A4', 2), (10, 'F#4', 5), (15, 'G4', 3), (18, 'Eb4', 2), (20, 'D4', 5), (25, 'Eb4', 3), (28, 'F#4', 2), (30, 'A4', 10)]
    for k, base in enumerate((20, 60)):
        for p, nn, l in sage:
            if base + p >= 100: break
            l2 = min(l, 100 - base - p)
            s.add(base + p, flute(hz(nn) * (1 if k == 0 else 2), l2 * s.beat * 0.92, 0.2 if k == 0 else 0.16), 0.15)
            if k: s.add(base + p, flute(hz(nn), l2 * s.beat * 0.92, 0.1), -0.1)
        for b in range(8): s.add(base + b * 5, choir(hz(prog[b][2]) * 2, 4.8 * s.beat, 0.1 if k == 0 else 0.12), -0.2)
    return s.render(0.38, 2.6)


@song('sketch_ch7_boss8_b')
def sketch_ch7_boss8_b():
    """B 鍛冶場の拍子：急き立てる7拍子（2＋2＋3・8分＝336）。鍛冶王の槌が2・2・3の頭で金床を打ち、角笛が低く同じ音型を吹き、足踏みと割れ目太鼓が火を吹くように。8小節目ごとに賢者が森の風を起こし、拍がゆるんでダルシマーと木の実の鳴子がきらめき、エルフの笛が不思議な旋律を（ハの短調・ラ♮）"""
    s = Song(336, 24, beats=7)
    prog = [('C3', 'Eb3', 'G3'), ('C3', 'Eb3', 'G3'), ('Ab2', 'C3', 'Eb3'), ('G2', 'B2', 'D3')]
    for b in range(24):
        st = b * 7; ch = prog[b % 4]; r = hz(ch[0]); sage = b % 8 >= 6
        if not sage:
            for q, v in ((0, 1.0), (2, 0.7), (4, 0.85)): smith_strike(s, st + q, ch, v)
            for q, f, v in ((1, 1.5, 0.22), (3, 1.5, 0.22), (5, 1.33, 0.26), (6, 1.5, 0.24)): s.add(st + q, logdrum(r * 2 * f, v), -0.3)
            s.add(st + 6, clap(0.3), 0.1); s.add(st + 3, clap(0.2), -0.1)
            g = (1.5, 1.5, 2.0, 2.0, 1.0, 1.0)[b % 8]
            for q, nn, l in ((0, ch[0], 1.6), (2, ch[2], 1.6), (4, ch[1], 0.8), (5, ch[2], 0.8), (6, ch[0], 0.8)): s.add(st + q, brass(hz(nn), l * s.beat, 0.13 * g), -0.1)   # 角笛の音型
        else:   # 賢者の森の風：拍がゆるむ
            s.add(st, wind(7 * 60 / 336 * 1.2, 0.08), 0.0); s.add(st, stomp(0.42), 0.0); s.add(st, forge(0.2, anvil_f(ch)), 0.15)
            for i, nn in enumerate(['G5', 'Eb5', 'D5', 'B4', 'C5', 'A4', 'G4']): s.add(st + i, dulcimer(hz(nn), 0.2 - 0.012 * i), 0.3 - 0.1 * i)
            for q in (0.5, 1.5, 2.5, 3.5, 4.5, 5.5): s.add(st + q, shaker(0.05), 0.35)
            s.add(st, choir(hz(ch[2]) * 2, 6.8 * s.beat, 0.11), -0.2)
            s.add(st + 4, clap(0.26), 0.1)
        s.add(st, pizz(r / 2, 0.5), 0.0)
        if b % 4 == 0: s.add(st, didgeridoo(hz('C2'), 27.8 * s.beat, 0.22, 1.2, 1.3), 0.0)
    mel = [(0, 'G4', 4), (4, 'Ab4', 3), (7, 'G4', 2), (9, 'F4', 2), (11, 'Eb4', 3), (14, 'D4', 4), (18, 'Eb4', 3), (21, 'F4', 2), (23, 'G4', 2), (25, 'B4', 3)]
    for base, o in ((28, 1), (84, 2), (140, 2)):
        for p, nn, l in mel:
            if base + p >= 168: break
            s.add(base + p, flute(hz(nn) * o, l * s.beat * 0.9, 0.1 if o == 1 else 0.085), 0.15)
            if base == 140: s.add(base + p, brass(hz(nn) / 2, l * s.beat * 0.9, 0.05), -0.15)   # 最後は角笛も一緒に
    return s.render(0.38, 2.6)


@song('sketch_ch7_boss8_c')
def sketch_ch7_boss8_c():
    """C 砂海の蜃気楼：うねる速い3拍子（192）。賢者が蜃気楼を立てるように、ダルシマーが3つ、リュートが2つのずれる音型でゆらめき（3拍子の上に2の重なり）、エルフの声が漂い、唸る木の筒が低くうねる。4小節ごとに鍛冶王が金床を3度打ち下ろし、角笛が吠えて空気が引き締まる（ロの短調・ドとミ♯の不思議な色）"""
    s = Song(192, 32, beats=3)
    prog = [('B2', 'D3', 'F#3'), ('B2', 'D3', 'F#3'), ('C3', 'E3', 'G3'), ('B2', 'D3', 'F#3'), ('A2', 'C#3', 'E3'), ('G2', 'B2', 'D3'), ('C3', 'E3', 'G3'), ('F#2', 'A#2', 'C#3')]
    for b in range(32):
        st = b * 3; ch = prog[(b // 2) % 8]; r = hz(ch[0]); g = 1.1 if b < 8 else 1.0
        s.add(st, stomp(0.46 if b % 2 == 0 else 0.34), 0.0); s.add(st + 2, clap(0.26), 0.1)
        for q, f, v in ((0, 1.0, 0.3), (1, 1.5, 0.2), (1.5, 1.33, 0.16), (2, 1.5, 0.22)): s.add(st + q, logdrum(r * 2 * f, v), -0.3)
        for i in range(3): s.add(st + i, dulcimer(hz(ch[(0, 2, 1)[i]]) * 4, (0.26 if i == 0 else 0.18) * g), 0.25)   # 3つ
        if b % 2 == 0:
            for i in range(4): s.add(st + i * 1.5, lute(hz(ch[(1, 2, 0, 2)[i]]) * 2, 0.3 * g), -0.25)   # 2つ（2小節に4つ）
            s.add(st, pizz(r / 2, 0.5), 0.0)
        if b % 4 == 3:   # 鍛冶王が3度
            smith_strike(s, st, ch, 0.8); smith_strike(s, st + 1, ch, 0.9); smith_strike(s, st + 2, ch, 1.15)
            smith_horn(s, st + 2, ch, 1.4 * s.beat, 0.16)
        if b % 8 == 0: s.add(st, didgeridoo(r, 23.8 * s.beat, 0.24, 1.0, 1.5), 0.0)
        if b % 4 == 0: s.add(st, choir(hz(ch[2]) * 2, 11.6 * s.beat, 0.14), -0.2)
    sage = [(0, 'F#5', 6), (6, 'G5', 3), (9, 'F#5', 3), (12, 'E#5', 6), (18, 'F#5', 6), (24, 'D5', 6), (30, 'E5', 3), (33, 'C#5', 3), (36, 'B4', 12)]
    for k, base in enumerate((24, 72)):
        for p, nn, l in sage:
            s.add(base + p, flute(hz(nn) / (2 if k == 0 else 1), l * s.beat * 0.92, 0.4 if k == 0 else 0.3), 0.1)
            if l >= 6: s.add(base + p + 3, dulcimer(hz(nn) / (2 if k == 0 else 1), 0.3), 0.1)
            if k: s.add(base + p, brass(hz(nn) / 4, l * s.beat * 0.9, 0.09), -0.15)
    return s.render(0.38, 2.6)


# ── 7章ステージ8のボス「鉄破の鍛冶王」と「砂海の賢者」（2026-11-10 開発者が選んだ：案C 砂海の蜃気楼。ドワーフの金属の音とエルフの森の音を7章の土台で）──
B78_PROG = [('B2', 'D3', 'F#3'), ('B2', 'D3', 'F#3'), ('C3', 'E3', 'G3'), ('B2', 'D3', 'F#3'), ('A2', 'C#3', 'E3'), ('G2', 'B2', 'D3'), ('C3', 'E3', 'G3'), ('F#2', 'A#2', 'C#3')]
B78_SAGE = [(0, 'F#5', 6), (6, 'G5', 3), (9, 'F#5', 3), (12, 'E#5', 6), (18, 'F#5', 6), (24, 'D5', 6), (30, 'E5', 3), (33, 'C#5', 3), (36, 'B4', 12)]
B78_SMITH = [(0, 'E4', 3), (3, 'C#4', 3), (6, 'D4', 3), (9, 'B3', 3), (12, 'E4', 3), (15, 'G4', 3), (18, 'F#4', 3), (21, 'C#4', 3)]   # 鍛冶王の角笛の旋律


def b78_bar(s, b, ch, g=1.0):
    st = b * 3; r = hz(ch[0])
    s.add(st, stomp(0.46 if b % 2 == 0 else 0.34), 0.0); s.add(st + 2, clap(0.26), 0.1)
    for q, f, v in ((0, 1.0, 0.3), (1, 1.5, 0.2), (1.5, 1.33, 0.16), (2, 1.5, 0.22)): s.add(st + q, logdrum(r * 2 * f, v), -0.3)
    for i in range(3): s.add(st + i, dulcimer(hz(ch[(0, 2, 1)[i]]) * 4, (0.26 if i == 0 else 0.18) * g), 0.25)   # 3つ
    if b % 2 == 0:
        for i in range(4): s.add(st + i * 1.5, lute(hz(ch[(1, 2, 0, 2)[i]]) * 2, 0.3 * g), -0.25)   # 2つ（2小節に4つ）
        s.add(st, pizz(r / 2, 0.5), 0.0)
    if b % 8 == 0: s.add(st, didgeridoo(r, 23.8 * s.beat, 0.24, 1.0, 1.5), 0.0)
    if b % 4 == 0: s.add(st, choir(hz(ch[2]) * 2, 11.6 * s.beat, 0.14), -0.2)


def b78_smith3(s, b, ch, v=1.0, horn=0.16):   # 鍛冶王が3度打ち下ろし、角笛が吠える
    st = b * 3
    smith_strike(s, st, ch, 0.8 * v); smith_strike(s, st + 1, ch, 0.9 * v); smith_strike(s, st + 2, ch, 1.15 * v)
    smith_horn(s, st + 2, ch, 1.4 * s.beat, horn)


def b78_sage(s, base, o=1.0, v=0.4, horn=0.0, dul=0.3):
    for p, nn, l in B78_SAGE:
        s.add(base + p, flute(hz(nn) * o, l * s.beat * 0.92, v), 0.1)
        if l >= 6: s.add(base + p + 3, dulcimer(hz(nn) * o, dul), 0.1)
        if horn: s.add(base + p, brass(hz(nn) * o / 2, l * s.beat * 0.9, horn), -0.15)


@song('bgm_boss_ch7_s8')
def bgm_boss_ch7_s8():
    """砂海の蜃気楼（7章ステージ8のボス 鉄破の鍛冶王と砂海の賢者）：うねる速い3拍子（192・ロの短調・ドとミ♯の不思議な色・64小節）。賢者が蜃気楼を立てるように、ダルシマーが3つ、リュートが2つのずれる音型でゆらめき（3拍子の上に2の重なり）、エルフの声が漂い、唸る木の筒が低くうねる。鍛冶王はドワーフの金床と角笛で打ち下ろす。7章の足踏み・クラップ・割れ目太鼓が土台。
    1〜8 前奏（ゆらめきと、4小節ごとに金床3度）／ 9〜24 賢者の旋律（エルフの笛が低く）／ 25〜32 鍛冶王（角笛が旋律を吹き、金床が2小節ごと）／ 33〜48 賢者の旋律を高く、角笛が下で支える ／ 49〜56 2人の掛け合い（笛と角笛）／ 57〜64 金床が2小節ごとに激しくなり頭へ"""
    s = Song(192, 64, beats=3)
    for b in range(64):
        ch = B78_PROG[(b // 2) % 8]
        b78_bar(s, b, ch, 1.4 if b < 8 else (1.3 if b >= 56 else 1.0))
        if 24 <= b < 32 or b >= 56:
            if b % 2 == 1: b78_smith3(s, b, ch, 1.0 if b < 56 else 1.1, 0.2)
        elif b % 4 == 3: b78_smith3(s, b, ch)
    b78_sage(s, 24, 0.5, 0.3, 0.0, 0.24)   # 9〜24
    for p, nn, l in B78_SMITH:   # 25〜32：鍛冶王
        s.add(72 + p, brass(hz(nn), l * s.beat * 0.92, 0.3), -0.1); s.add(72 + p, brass(hz(nn) / 2, l * s.beat * 0.92, 0.18), 0.1)
        s.add(72 + p, forge(0.14, hz(nn) * 2 if hz(nn) * 2 < 800 else hz(nn)), 0.25)
    b78_sage(s, 96, 1, 0.3, 0.09)   # 33〜48
    for k, (p, nn, l) in enumerate(B78_SAGE[:6]):   # 49〜56：掛け合い
        s.add(144 + k * 4, flute(hz(nn), 1.9 * s.beat, 0.3), 0.15)
        sm = B78_SMITH[k]; s.add(144 + k * 4 + 2, brass(hz(sm[1]), 1.9 * s.beat, 0.2), -0.15)
    return s.render(0.38, 2.6)


# ── 7章ステージ12（対等の卓）のボス「島のリーダー」の試作。島で一番強いわけではないが、カリスマと人柄で皆に慕われる中年の男（少し猫背）。彼の言う通りにして犯罪も飢餓も減った。他国との交渉役に選ばれるほど頭が回り、普段は子供に勉強を教えている。軽い双刃の手数で攻め、固有の領域「対等の卓」を開く。族長たちの広場（12拍）から2秒で入れ替わり、別の拍子で ──
def twin_blades(s, t, notes, step=0.5, v=0.2):
    """先読みの双刃：2台の木琴が左右で交互に細かく刻む（和音の音で）"""
    for i, nn in enumerate(notes): s.add(t + i * step, balafon(hz(nn) * 4, v * (1.15 if i % 2 == 0 else 1.0)), -0.35 if i % 2 == 0 else 0.35)


@song('sketch_ch7_boss12_a')
def sketch_ch7_boss12_a():
    """A 対等の卓：落ち着いて張りつめた5拍子（3＋2・160）。双刃の木琴が左右で休みなく刻み、割れ目太鼓と足踏みが3＋2で進む。リーダーの旋律は弓の弦と木琴が気高く歌い、後半は「対等の卓」が開いて、足踏みが全部の拍で同じ強さに（皆が対等に）、旋律が高く（イのドリア）"""
    s = Song(160, 16, beats=5)
    prog = [('A2', 'C3', 'E3'), ('A2', 'C3', 'E3'), ('G2', 'B2', 'D3'), ('D3', 'F#3', 'A3')]
    for b in range(16):
        st = b * 5; ch = prog[b % 4]; r = hz(ch[0]); table = b >= 12
        tones = [ch[0], ch[2], ch[1], ch[2], ch[0], ch[1], ch[2], ch[1], ch[0], ch[2]]
        twin_blades(s, st, tones, 0.5, 0.2 * (1.3 if b < 4 else 1.0))
        if table:
            for q in range(5): s.add(st + q, stomp(0.42), 0.0)
            for q in (1, 3): s.add(st + q, clap(0.28), 0.1)
        else:
            s.add(st, stomp(0.52), 0.0); s.add(st + 3, stomp(0.44), 0.0); s.add(st + 1.5, stomp(0.28), 0.0)
            s.add(st + 2, clap(0.3), 0.1); s.add(st + 4, clap(0.3), 0.1)
        for q, f, v in ((0, 1.0, 0.34), (1, 1.5, 0.22), (2, 1.33, 0.26), (3, 1.0, 0.32), (4, 1.5, 0.24)): s.add(st + q, logdrum(r * f, v), -0.25)
        s.add(st, pizz(r / 2, 0.55), 0.0); s.add(st + 3, pizz(hz(ch[2]) / 2, 0.42), 0.0)
        if b % 4 == 0: s.add(st, didgeridoo(hz('A1') * 2, 19.8 * s.beat, 0.22, 1.2, 1.2), 0.0)
    mel = [(0, 'E4', 3), (3, 'A4', 2), (5, 'G4', 2), (7, 'E4', 1), (8, 'D4', 2), (10, 'B3', 3), (13, 'D4', 2), (15, 'F#4', 3), (18, 'A4', 2),
           (20, 'C5', 3), (23, 'B4', 2), (25, 'A4', 2), (27, 'G4', 1), (28, 'E4', 2), (30, 'D4', 3), (33, 'G4', 2), (35, 'F#4', 3), (38, 'D4', 2)]
    for k, base in enumerate((20, 60)):
        for p, nn, l in mel:
            if base + p >= 80: break
            o = 1 if k == 0 else 2
            s.add(base + p, balafon(hz(nn) * o, 0.44 if k == 0 else 0.36), 0.1)
            if l >= 2: s.add(base + p + 1, balafon(hz(nn) * o, 0.24), 0.1)
            s.add(base + p, berimbau(hz(nn) * o / 2, 0.3, 'open'), -0.15)
    return s.render(0.36, 2.6)


@song('sketch_ch7_boss12_b')
def sketch_ch7_boss12_b():
    """B 慕われる者：駆ける速い2拍子（184）。リーダーが木琴で呼びかけると、島の皆が足踏み・クラップ・低い男たちの声で答える（皆に慕われる人柄）。双刃が合間を細かく埋め、だんだん呼びかけと答えが重なって一つに（ニの短調）"""
    s = Song(184, 32, beats=2)
    prog = [('D3', 'F3', 'A3'), ('D3', 'F3', 'A3'), ('Bb2', 'D3', 'F3'), ('C3', 'E3', 'G3'), ('D3', 'F3', 'A3'), ('G2', 'Bb2', 'D3'), ('A2', 'C#3', 'E3'), ('A2', 'C#3', 'E3')]
    calls = [['D5', 'F5', 'A5', 'G5'], ['F5', 'E5', 'D5', 'C5'], ['A5', 'G5', 'F5', 'E5'], ['D5', 'E5', 'C#5', 'A4']]
    for b in range(32):
        st = b * 2; ch = prog[(b // 2) % 8]; r = hz(ch[0]); late = b >= 16
        s.add(st, stomp(0.5), 0.0); s.add(st + 1, clap(0.28), 0.1)
        for q, f, v in ((0, 1.0, 0.32), (0.5, 1.5, 0.18), (1, 1.33, 0.26), (1.5, 1.5, 0.18)): s.add(st + q, logdrum(r * 2 * f, v), -0.3)
        s.add(st, pizz(r / 2, 0.55), 0.0)
        k = (b // 2) % 4
        if b % 2 == 0 or late:   # リーダーの呼びかけ
            for i, nn in enumerate(calls[k]): s.add(st + i * 0.5, balafon(hz(nn) / (1 if b >= 8 else 2), (0.42 if b < 16 else 0.36) if b % 2 == 0 else 0.2), 0.2)
        if b % 2 == 1:   # 皆の答え
            for q in (0, 0.5): s.add(st + q, stomp(0.42), 0.0)
            for q in (1, 1.5): s.add(st + q, clap(0.34), 0.0)
            s.add(st, dwarf_choir(hz(ch[0]), 1.8 * s.beat, 0.16, 'o'), -0.1); s.add(st, dwarf_choir(hz(ch[2]), 1.8 * s.beat, 0.12, 'o'), 0.1)
        else:
            twin_blades(s, st + 0.25, [ch[2], ch[1], ch[0], ch[1]], 0.5, 0.16)
        if b % 8 == 0: s.add(st, didgeridoo(r, 15.8 * s.beat, 0.22, 1.5, 1.2), 0.0)
    return s.render(0.36, 2.6)


@song('sketch_ch7_boss12_c')
def sketch_ch7_boss12_c():
    """C 先生の教え：引き締まった4拍子（152）。子供に教える素朴な歌（弓の弦がやさしく）が、双刃の16分の刻みと割れ目太鼓に乗って、和音を変えながら暗く鋭く展開していく（頭の回る交渉役）。最後は明るい和音で、彼が島にもたらした希望のように高らかに（ホの短調 → トの長調）"""
    s = Song(152, 16)
    prog = [('E2', 'G2', 'B2'), ('C3', 'E3', 'G3'), ('A2', 'C3', 'E3'), ('B2', 'D#3', 'F#3')]
    hope = [('G2', 'B2', 'D3'), ('D3', 'F#3', 'A3'), ('C3', 'E3', 'G3'), ('D3', 'F#3', 'A3')]
    for b in range(16):
        st = b * 4; ch = (prog if b < 12 else hope)[b % 4]; r = hz(ch[0])
        twin_blades(s, st, [ch[(0, 2, 1, 2)[i % 4]] for i in range(16)], 0.25, 0.13 * (1.3 if b < 4 else 1.0))
        s.add(st, stomp(0.5), 0.0); s.add(st + 1.5, stomp(0.34), 0.0); s.add(st + 2.5, stomp(0.4), 0.0)
        for q in (1, 3): s.add(st + q, clap(0.3), 0.1)
        for q, f, v in ((0, 1.0, 0.32), (0.75, 1.0, 0.2), (1.5, 1.5, 0.24), (2, 1.0, 0.3), (2.75, 1.33, 0.2), (3.5, 1.5, 0.22)): s.add(st + q, logdrum(r * 2 * f, v), -0.3)
        s.add(st, pizz(r / 2, 0.55), 0.0); s.add(st + 2, pizz(hz(ch[2]) / 2, 0.42), 0.0)
        s.add(st, didgeridoo(r * 2, 3.8 * s.beat, 0.16, 1.8), 0.0)
    lesson = [(0, 'E4', 1), (1, 'G4', 1), (2, 'A4', 1), (3, 'G4', 1), (4, 'E4', 1), (5, 'D4', 1), (6, 'E4', 2), (8, 'G4', 1), (9, 'A4', 1), (10, 'B4', 1), (11, 'A4', 1), (12, 'G4', 1), (13, 'F#4', 1), (14, 'B3', 2)]   # 子供に教える素朴な歌
    for p, nn, l in lesson: s.add(p, berimbau(hz(nn) / 2, 0.5, 'open'), 0.0); s.add(p, balafon(hz(nn), 0.3), 0.1)
    dev = [(0, 'E5', 1), (1, 'G5', 0.5), (1.5, 'A5', 0.5), (2, 'B5', 1), (3, 'A5', 1), (4, 'G5', 1), (5, 'E5', 0.5), (5.5, 'D5', 0.5), (6, 'E5', 2),
           (8, 'C5', 1), (9, 'E5', 0.5), (9.5, 'G5', 0.5), (10, 'A5', 1), (11, 'G5', 1), (12, 'F#5', 1), (13, 'D#5', 0.5), (13.5, 'E5', 0.5), (14, 'F#5', 2)]
    for base, v in ((16, 0.44), (32, 0.4)):
        for p, nn, l in dev:
            s.add(base + p, balafon(hz(nn) / (2 if base == 16 else 1), v), 0.1)
            if l >= 1: s.add(base + p + 0.5, balafon(hz(nn) / (2 if base == 16 else 1), v * 0.5), 0.1)
            s.add(base + p, berimbau(hz(nn) / 4, 0.24, 'open'), -0.15)
    for p, nn, l in lesson:   # 13〜16：希望（同じ素朴な歌を、トの長調で高らかに）
        f = hz(nn) * (2 ** (3 / 12))
        s.add(48 + p, balafon(f * 2, 0.36), 0.1); s.add(48 + p, balafon(f, 0.28), -0.1); s.add(48 + p, berimbau(f / 2, 0.32, 'open'), -0.15)
    return s.render(0.36, 2.6)


# ── 7章ステージ12のボス「島のリーダー」（2026-11-10 開発者が選んだ：案C 先生の教え）──
B712_PROG = [('E2', 'G2', 'B2'), ('C3', 'E3', 'G3'), ('A2', 'C3', 'E3'), ('B2', 'D#3', 'F#3')]
B712_HOPE = [('G2', 'B2', 'D3'), ('D3', 'F#3', 'A3'), ('C3', 'E3', 'G3'), ('D3', 'F#3', 'A3')]   # 彼が島にもたらした希望（トの長調）
B712_DARK = [('A2', 'C3', 'E3'), ('F2', 'A2', 'C3'), ('A2', 'C3', 'E3'), ('B2', 'D#3', 'F#3')]   # 交渉の駆け引き
B712_LESSON = [(0, 'E4', 1), (1, 'G4', 1), (2, 'A4', 1), (3, 'G4', 1), (4, 'E4', 1), (5, 'D4', 1), (6, 'E4', 2), (8, 'G4', 1), (9, 'A4', 1), (10, 'B4', 1), (11, 'A4', 1), (12, 'G4', 1), (13, 'F#4', 1), (14, 'B3', 2)]
B712_DEV = [(0, 'E5', 1), (1, 'G5', 0.5), (1.5, 'A5', 0.5), (2, 'B5', 1), (3, 'A5', 1), (4, 'G5', 1), (5, 'E5', 0.5), (5.5, 'D5', 0.5), (6, 'E5', 2),
            (8, 'C5', 1), (9, 'E5', 0.5), (9.5, 'G5', 0.5), (10, 'A5', 1), (11, 'G5', 1), (12, 'F#5', 1), (13, 'D#5', 0.5), (13.5, 'E5', 0.5), (14, 'F#5', 2)]


def b712_bar(s, b, ch, g=1.0, table=False):
    st = b * 4; r = hz(ch[0])
    twin_blades(s, st, [ch[(0, 2, 1, 2)[i % 4]] for i in range(16)], 0.25, 0.13 * g)
    if table:   # 対等の卓：全部の拍で同じ強さ
        for q in range(4): s.add(st + q, stomp(0.42), 0.0)
    else:
        s.add(st, stomp(0.5), 0.0); s.add(st + 1.5, stomp(0.34), 0.0); s.add(st + 2.5, stomp(0.4), 0.0)
    for q in (1, 3): s.add(st + q, clap(0.3), 0.1)
    for q, f, v in ((0, 1.0, 0.32), (0.75, 1.0, 0.2), (1.5, 1.5, 0.24), (2, 1.0, 0.3), (2.75, 1.33, 0.2), (3.5, 1.5, 0.22)): s.add(st + q, logdrum(r * 2 * f, v), -0.3)
    s.add(st, pizz(r / 2, 0.55), 0.0); s.add(st + 2, pizz(hz(ch[2]) / 2, 0.42), 0.0)
    s.add(st, didgeridoo(r * 2, 3.8 * s.beat, 0.16, 1.8), 0.0)


def b712_dev(s, base, o=1.0, v=0.4):
    for p, nn, l in B712_DEV:
        s.add(base + p, balafon(hz(nn) * o, v), 0.1)
        if l >= 1: s.add(base + p + 0.5, balafon(hz(nn) * o, v * 0.5), 0.1)
        s.add(base + p, berimbau(hz(nn) * o / 4, 0.24, 'open'), -0.15)


def b712_lesson(s, base, shift=0, o=1.0, v=0.36, bow=0.32, low=0.28):
    for p, nn, l in B712_LESSON:
        f = hz(nn) * 2 ** (shift / 12)
        s.add(base + p, balafon(f * o, v), 0.1)
        if low: s.add(base + p, balafon(f * o / 2, low), -0.1)
        s.add(base + p, berimbau(f / 2, bow, 'open'), -0.15)


@song('bgm_boss_ch7_s12')
def bgm_boss_ch7_s12():
    """先生の教え（7章ステージ12のボス 島のリーダー）：引き締まった4拍子（152・ホの短調 → トの長調・40小節）。子供に勉強を教える素朴な歌が、双刃の16分の刻み（2台の木琴が左右で交互に）と割れ目太鼓に乗って、和音を変えながら暗く鋭く展開していく（頭の回る交渉役）。最後は同じ歌を明るい和音で高らかに（彼が島にもたらした希望）。
    1〜4 前奏（素朴な歌を弓の弦がやさしく）／ 5〜12 歌が展開する（低く → 中ほど）／ 13〜16 交渉の駆け引き（暗い和音、双刃と弓の弦の掛け合い）／ 17〜20 素朴な歌を太く ／ 21〜28 対等の卓（足踏みが全部の拍で同じ強さ、展開を高く）／ 29〜32 張りつめる ／ 33〜40 希望（トの長調で素朴な歌を2度、2度目は皆で高らかに）"""
    s = Song(152, 40)
    plan = B712_PROG * 3 + B712_DARK + B712_PROG * 3 + B712_DARK + B712_HOPE * 2
    for b, ch in enumerate(plan):
        b712_bar(s, b, ch, 1.3 if b < 4 else 1.0, table=20 <= b < 28)
    for p, nn, l in B712_LESSON: s.add(p, berimbau(hz(nn) / 2, 0.56, 'open'), 0.0); s.add(p, balafon(hz(nn), 0.34), 0.1)   # 1〜4
    b712_dev(s, 16, 0.5, 0.48); b712_dev(s, 32, 1, 0.38)   # 5〜12
    for b in range(12, 16):   # 13〜16：駆け引き
        st = b * 4; ch = plan[b]
        for q, nn in ((0, ch[2]), (0.5, ch[1]), (1, ch[0])): s.add(st + q, berimbau(hz(nn), 0.5, 'press' if q == 1 else 'open'), -0.2)
        for q, nn in ((2, ch[0]), (2.5, ch[1]), (3, ch[2]), (3.5, ch[1])): s.add(st + q, balafon(hz(nn) * 2, 0.42), 0.2)
    b712_lesson(s, 64, 0, 1, 0.42, 0.36, 0.3)   # 17〜20
    b712_dev(s, 80, 2, 0.32); b712_dev(s, 96, 2, 0.32)   # 21〜28
    for b in range(28, 32):   # 29〜32：張りつめる
        st = b * 4; ch = plan[b]
        for q in range(0, 4): s.add(st + q, balafon(hz(ch[0]) * 4, 0.34), 0.2); s.add(st + q + 0.5, balafon(hz(ch[2]) * 2, 0.28), -0.2)
        s.add(st, berimbau(hz(ch[0]), 0.5, 'press'), -0.15); s.add(st + 2, berimbau(hz(ch[2]), 0.42, 'open'), -0.15)
    b712_lesson(s, 128, 3, 1, 0.36, 0.3, 0.26)   # 33〜36：希望
    b712_lesson(s, 144, 3, 2, 0.32, 0.3, 0.3)   # 37〜40：皆で高らかに
    for b in range(36, 40): s.add(b * 4, clap(0.28), -0.1); s.add(b * 4 + 2, clap(0.28), -0.1)
    return s.render(0.36, 2.6)


# ━━━━━━━━━━ 8章（教皇国の岩場）の楽器（2026-11-10）：武神を信仰する乾いた岩場の国。ずっしりした低い音、ゆっくり自信満々（過酷な環境で鍛えた自信）、賛美歌のような重厚な調和（讃えるのは筋肉）。7章までの楽器は使わない ━━━━━━━━━━
def monk_chant(f, dur, vel=0.3, vowel='o', voices=6, sub=0.3):
    """修行僧の詠唱：低い男たちの声が少しずつずれて重なる。のどの震え（声帯のパルス）を口の形（母音）で響かせ、1オクターブ下の太い響き（喉歌のような）を足す。母音：o・a・u・m（口を閉じたハミング）"""
    import make_se
    d = dur + 0.5; n = n_of(d); t = np.arange(n) / SR
    form = {'o': ((350, 650, 1.0), (700, 1100, 0.5)), 'a': ((600, 950, 1.0), (1000, 1400, 0.6)),
            'u': ((250, 500, 1.0), (600, 900, 0.3)), 'm': ((180, 380, 1.0), (900, 1300, 0.08))}[vowel]
    out = np.zeros(n)
    for v in range(voices):
        det = 2 ** (rng.uniform(-8, 8) / 1200)
        vib = 1 + 0.004 * np.sin(2 * np.pi * rng.uniform(4.2, 5.4) * t + rng.uniform(0, 6.3)) * np.clip((t - 0.4) / 0.6, 0, 1)
        ph = np.cumsum(f * det * vib) / SR
        p = (0.5 + 0.5 * np.cos(2 * np.pi * ph)) ** 8; p -= p.mean()
        x = lp(p, 260, 2) * 0.8
        for lo, hi, a in form: x += bp(p, lo, hi, 2) * a * 1.4
        o = n_of(rng.uniform(0, 0.08)); x = np.roll(x, o); x[:o] = 0
        out += x
    if sub:   # 1オクターブ下の太い響き
        ph = np.cumsum(np.full(n, f / 2)) / SR
        p = (0.5 + 0.5 * np.cos(2 * np.pi * ph)) ** 6; p -= p.mean()
        out += lp(p, 300, 2) * sub * voices * 0.6
    out += bp(pink(d), 200, 1200) * 0.02 * voices   # 息
    env = np.clip(t / 0.3, 0, 1) * np.clip((d - t) / 0.5, 0, 1)
    out = make_se.tame(out * env, 12)
    out = lp(out, 3000, 2)
    return out / (np.percentile(np.abs(out), 99.5) + 1e-9) * vel * 0.9


def dungchen(f, dur, vel=0.3):
    """大ラッパ：寺院の長い長い金属のラッパ。とても低く、ざらついた太い唸りが、ゆっくりふくらんで堂々と鳴る"""
    import make_se
    d = dur + 0.3; n = n_of(d); t = np.arange(n) / SR
    swell = np.clip(t / 0.25, 0, 1) * (0.75 + 0.25 * np.clip(t / 1.2, 0, 1))
    ph = 2 * np.pi * np.cumsum(f * (1 + 0.002 * np.sin(2 * np.pi * 0.7 * t))) / SR
    x = np.zeros(n)
    for k in range(1, 30):
        if f * k > 3000: break
        a = 1 / k ** (1.1 - 0.5 * swell)   # ふくらむほど上の倍音が出る
        x += a * np.sin(k * ph + 0.3 * k)
    x *= 1 + 0.12 * np.sin(2 * np.pi * 27 * t)   # 唇の唸り
    x = np.tanh(x * 1.3)
    env = swell * np.clip((d - t) / 0.3, 0, 1)
    x = make_se.tame(x * env, 12)
    return lp(x, 2600, 2) / (np.abs(x).max() + 1e-9) * vel


def gong(vel=0.4, f=68):
    """大銅鑼：打った後で中ほどの響きが「ワァーン」とふくらみ、長く低く残る青銅の音"""
    import make_se
    d = 5.0; n = n_of(d); t = np.arange(n) / SR
    x = np.zeros(n)
    for r, a, tau in ((1.0, 1.0, 3.5), (1.47, 0.6, 2.8), (2.09, 0.5, 2.2), (2.56, 0.4, 1.8), (3.2, 0.35, 1.4), (3.9, 0.3, 1.1), (4.6, 0.25, 0.9), (5.7, 0.2, 0.7), (7.1, 0.15, 0.5)):
        bloom = 1 - np.exp(-t / (0.08 * r))   # 中ほどの響きが遅れてふくらむ
        x += a * np.sin(2 * np.pi * f * r * t * (1 + 0.003 * np.exp(-t / 0.5)) + rng.uniform(0, 6.3)) * np.exp(-t / tau) * (bloom if r > 1.5 else 1)
    x[:n_of(0.02)] += lp(noise(0.02), 400, 2) * 1.2   # ばちの当たり
    x *= np.clip(t / 0.002, 0, 1)
    x = make_se.tame(x, 12)
    return lp(x, 3000, 2) / (np.abs(x).max() + 1e-9) * vel


def temple_drum(vel=0.4, f=52):
    """大太鼓：神殿の大きな胴の太鼓。「ドーン」と低く、胴が長く響く（7章の割れ目太鼓より皮の響き）"""
    d = 1.4; n = n_of(d); t = np.arange(n) / SR
    fb = f * (1 + 0.35 * np.exp(-t / 0.03))
    x = np.sin(2 * np.pi * np.cumsum(fb) / SR) * np.exp(-t / 0.55)
    x += 0.35 * np.sin(2 * np.pi * np.cumsum(fb * 1.59) / SR) * np.exp(-t / 0.25)
    x += 0.15 * np.sin(2 * np.pi * np.cumsum(fb * 2.14) / SR) * np.exp(-t / 0.12)
    x[:n_of(0.03)] += lp(noise(0.03), 700, 2) * np.exp(-t[:n_of(0.03)] / 0.008) * 0.8
    x *= np.clip(t / 0.002, 0, 1)
    x = sfxlib.room(x, 0.3, 0.5)[:n]
    return x / (np.abs(x).max() + 1e-9) * vel


def body_slap(vel=0.3, people=4):
    """胸を叩く音：鍛えた男たちが拳で胸板を叩く「ドッ」（厚い胸の低い響きと、皮を打つ音）。何人かが少しずれて"""
    import make_se
    d = 0.4; n = n_of(d); t = np.arange(n) / SR
    out = np.zeros(n)
    for j in range(people):
        o = n_of(rng.uniform(0, 0.018)); m = n - o
        x = np.sin(2 * np.pi * rng.uniform(120, 160) * t[:m]) * np.exp(-t[:m] / 0.05)
        x += bp(noise(d)[:m], 500, 1800) * np.exp(-t[:m] / 0.012) * 0.5
        out[o:] += x * rng.uniform(0.7, 1.0)
    out = sfxlib.room(out, 0.25, 0.3)[:n]
    out = make_se.tame(out, 12)
    return lp(out, 3000, 2) / (np.abs(out).max() + 1e-9) * vel


def duduk(f, dur, vel=0.3):
    """低い葦笛（ドゥドゥク）：乾いた土地の、太く鼻にかかった柔らかい笛。下からすくい上げる出だしと、遅れて入る揺れ、息の音"""
    import make_se
    d = dur + 0.25; n = n_of(d); t = np.arange(n) / SR
    scoop = 2 ** (-35 / 1200 * np.exp(-t / 0.08))
    vib = 1 + 0.005 * np.sin(2 * np.pi * 5.0 * t) * np.clip((t - 0.35) / 0.5, 0, 1)
    ph = np.cumsum(f * scoop * vib) / SR
    p = (0.5 + 0.5 * np.cos(2 * np.pi * ph)) ** 3; p -= p.mean()
    x = lp(p, 400, 2) * 0.6 + bp(p, 450, 900, 2) * 1.2 + bp(p, 1000, 1600, 2) * 0.5
    x += bp(pink(d), 400, 1600) * 0.04
    env = np.clip(t / 0.06, 0, 1) * np.clip((d - t) / 0.25, 0, 1)
    x = make_se.tame(x * env, 12)
    return lp(x, 3200, 2) / (np.abs(x).max() + 1e-9) * vel


def hymn(s, t, chord, dur, vel=0.22, vowel='o', pan=0.0):
    """修行僧の聖歌：和音の各音を詠唱で（低い音ほど太く）"""
    for j, nn in enumerate(chord): s.add(t, monk_chant(hz(nn), dur, vel * (1.0 if j == 0 else 0.8), vowel, 4, 0.3 if j == 0 else 0.0), pan + (-0.2, 0.0, 0.2, 0.1)[j % 4])


@song('sketch_ch8_instruments')
def sketch_ch8_instruments():
    """8章の楽器の紹介：大太鼓と胸を叩く音 → 大銅鑼と詠唱のハミング → 修行僧の聖歌（4つの声の和音）→ 大ラッパ → 低い葦笛 → 全部で（ニのドリア・72）"""
    s = Song(72, 16)
    for b in range(2):   # 1〜2 大太鼓と胸を叩く音
        st = b * 4
        s.add(st, temple_drum(0.8), 0.0); s.add(st + 2, temple_drum(0.65), 0.0)
        for q in (1, 3): s.add(st + q, body_slap(0.7), 0.1)
        s.add(st + 3.5, body_slap(0.5), -0.1)
    s.add(8, gong(0.8), 0.0); s.add(8, monk_chant(hz('D2'), 7.6 * s.beat, 0.6, 'm'), 0.0)   # 3〜4
    for k, ch in enumerate([('D2', 'A2', 'D3', 'F3'), ('G2', 'B2', 'D3', 'G3'), ('C2', 'G2', 'C3', 'E3'), ('D2', 'A2', 'D3', 'F#3')]):   # 5〜6 聖歌（最後は明るく「アーメン」の終わり）
        hymn(s, 16 + k * 2, ch, 1.9 * s.beat, 0.4, 'o')
    for p, nn, l in [(0, 'D2', 2), (2, 'A1', 2), (4, 'D2', 4)]: s.add(24 + p, dungchen(hz(nn), l * s.beat * 0.95, 0.8), 0.0)   # 7〜8 大ラッパ
    mel = [(0, 'A3', 1.5), (1.5, 'C4', 0.5), (2, 'D4', 2), (4, 'E4', 1), (5, 'F4', 1), (6, 'E4', 2)]
    for p, nn, l in mel: s.add(32 + p, duduk(hz(nn), l * s.beat * 0.95, 0.75), 0.0)   # 9〜10 葦笛
    s.add(36, monk_chant(hz('D2'), 3.8 * s.beat, 0.3, 'm'), 0.0)
    prog = [('D2', 'A2', 'D3', 'F3'), ('C2', 'G2', 'C3', 'E3'), ('Bb1', 'F2', 'Bb2', 'D3'), ('A1', 'E2', 'A2', 'C#3'), ('D2', 'A2', 'D3', 'F3'), ('G2', 'B2', 'D3', 'G3')]
    for b in range(6):   # 11〜16 全部
        st = 40 + b * 4; ch = prog[b]
        hymn(s, st, ch, 3.9 * s.beat, 0.2, 'o')
        s.add(st, temple_drum(0.5), 0.0); s.add(st + 2, temple_drum(0.4), 0.0)
        for q in (1, 3): s.add(st + q, body_slap(0.36), 0.1)
        if b % 2 == 0: s.add(st, dungchen(hz(ch[0]), 3.8 * s.beat, 0.26), 0.0)
    s.add(40, gong(0.4), 0.0)
    mel2 = mel + [(8, 'F4', 1), (9, 'E4', 1), (10, 'D4', 1), (11, 'C4', 1), (12, 'A3', 4)]
    for p, nn, l in mel2: s.add(44 + p, duduk(hz(nn), l * s.beat * 0.95, 0.4), 0.15)
    return s.render(0.36, 2.8)


@song('sketch_ch8_road')
def sketch_ch8_road():
    """巡礼の道（見本）：国境の岩の門・赤茶の峡谷・石の道標が続く荒野。ゆっくり重い足取りの4拍子（84）。大太鼓が一歩ずつ、胸を叩く音が2拍目と4拍目。詠唱が低く続き、葦笛が乾いた旋律を、砂嵐の風（ニのドリア）"""
    s = Song(84, 8)
    prog = [('D2', 'A2', 'D3'), ('D2', 'A2', 'D3'), ('C2', 'G2', 'C3'), ('D2', 'A2', 'D3')]
    for b in range(8):
        st = b * 4; ch = prog[b % 4]
        s.add(st, temple_drum(0.56), 0.0); s.add(st + 2, temple_drum(0.46), 0.0); s.add(st + 3.5, temple_drum(0.3), 0.0)
        for q in (1, 3): s.add(st + q, body_slap(0.36), 0.1)
        s.add(st, monk_chant(hz(ch[0]), 3.9 * s.beat, 0.26, 'm'), 0.0)
        s.add(st, pizz(hz(ch[0]), 0.5), 0.0)
    s.add(0, wind(8 * 4 * 60 / 84, 0.08), 0.0)
    mel = [(0, 'A3', 1.5), (1.5, 'C4', 0.5), (2, 'D4', 2), (4, 'E4', 1), (5, 'F4', 1), (6, 'E4', 2), (8, 'G4', 1.5), (9.5, 'F4', 0.5), (10, 'E4', 1), (11, 'C4', 1), (12, 'D4', 4)]
    for base in (0, 16):
        for p, nn, l in mel: s.add(base + p, duduk(hz(nn) * (1 if base == 0 else 2), l * s.beat * 0.95, 0.44), 0.15)
    return s.render(0.36, 2.8)


@song('sketch_ch8_training')
def sketch_ch8_training():
    """修練院と鍛冶の修練場（見本）：岩山の修行の院。鍛える掛け声のように、胸を叩く音が全部の拍で、大太鼓がどっしり。大ラッパが堂々と吹き、修行僧が5度の和音で力強く唱える（トのミクソリディア・92）"""
    s = Song(92, 8)
    prog = [('G2', 'D3', 'G3'), ('G2', 'D3', 'G3'), ('F2', 'C3', 'F3'), ('G2', 'D3', 'G3')]
    for b in range(8):
        st = b * 4; ch = prog[b % 4]
        for q in range(4): s.add(st + q, body_slap(0.4 if q % 2 == 0 else 0.32), 0.1)
        s.add(st, temple_drum(0.6), 0.0); s.add(st + 1.5, temple_drum(0.36), 0.0); s.add(st + 2, temple_drum(0.5), 0.0)
        hymn(s, st, ch, 3.9 * s.beat, 0.22, 'a')
        if b % 2 == 0: s.add(st, dungchen(hz(ch[0]), 1.8 * s.beat, 0.4), 0.0); s.add(st + 2, dungchen(hz(ch[1]) / 2, 1.8 * s.beat, 0.34), 0.0)
    s.add(0, gong(0.4), 0.0); s.add(16, gong(0.35), 0.0)
    mel = [(0, 'G3', 2), (2, 'B3', 1), (3, 'D4', 1), (4, 'C4', 2), (6, 'A3', 2), (8, 'F3', 2), (10, 'A3', 1), (11, 'C4', 1), (12, 'B3', 2), (14, 'G3', 2)]
    for base, v in ((0, 0.26), (16, 0.22)):
        for p, nn, l in mel: s.add(base + p, monk_chant(hz(nn), l * s.beat * 0.95, v, 'a', 5, 0.0), 0.0)
    return s.render(0.34, 2.6)


@song('sketch_ch8_town')
def sketch_ch8_town():
    """岩場の町と巨獣の骨の谷（見本・章の基本の曲の候補）：日干しレンガの町、巨大な骨の谷。肩で風を切って歩くような4拍子（96）。大太鼓と胸を叩く音が揺るがず、葦笛と詠唱が誇らしい旋律を一緒に、聖歌の和音が支える（ハのミクソリディア）"""
    s = Song(96, 8)
    prog = [('C2', 'G2', 'C3', 'E3'), ('Bb1', 'F2', 'Bb2', 'D3'), ('F1', 'C2', 'F2', 'A2'), ('C2', 'G2', 'C3', 'E3')]
    for b in range(8):
        st = b * 4; ch = prog[b % 4]
        s.add(st, temple_drum(0.56), 0.0); s.add(st + 2.5, temple_drum(0.4), 0.0)
        for q in (1, 3): s.add(st + q, body_slap(0.38), 0.1)
        s.add(st + 3.5, body_slap(0.24), -0.1)
        hymn(s, st, ch, 3.9 * s.beat, 0.18, 'o')
        s.add(st, pizz(hz(ch[0]), 0.5), 0.0)
    mel = [(0, 'G3', 1), (1, 'C4', 1), (2, 'E4', 1.5), (3.5, 'D4', 0.5), (4, 'D4', 1), (5, 'F4', 1), (6, 'D4', 2), (8, 'C4', 1), (9, 'A3', 1), (10, 'C4', 1.5), (11.5, 'F4', 0.5), (12, 'E4', 1), (13, 'D4', 1), (14, 'C4', 2)]
    for base in (0, 16):
        for p, nn, l in mel:
            s.add(base + p, duduk(hz(nn), l * s.beat * 0.95, 0.4), 0.15)
            if base == 16: s.add(base + p, monk_chant(hz(nn) / 2, l * s.beat * 0.95, 0.24, 'a', 4, 0.0), -0.15)
    return s.render(0.34, 2.6)


@song('sketch_ch8_cathedral')
def sketch_ch8_cathedral():
    """大聖堂（見本）：白い石と金の模様の前庭・武神の像が並ぶ回廊・武神の間。厳かな3拍子（72）の聖歌。修行僧が4つの声で重厚な和音を唱え、大ラッパが低く支え、大銅鑼と大太鼓が行進のように。最後は「アーメン」の明るい終わり（ニの短調 → ニの長調）"""
    s = Song(72, 12, beats=3)
    prog = [('D2', 'A2', 'D3', 'F3'), ('Bb1', 'F2', 'Bb2', 'D3'), ('G1', 'D2', 'G2', 'Bb2'), ('A1', 'E2', 'A2', 'C#3'),
            ('D2', 'A2', 'D3', 'F3'), ('F1', 'C2', 'F2', 'A2'), ('G1', 'D2', 'G2', 'Bb2'), ('A1', 'E2', 'A2', 'C#3'),
            ('Bb1', 'F2', 'Bb2', 'D3'), ('G1', 'D2', 'G2', 'B2'), ('A1', 'E2', 'A2', 'C#3'), ('D2', 'A2', 'D3', 'F#3')]
    for b in range(12):
        st = b * 3; ch = prog[b]
        hymn(s, st, ch, 2.9 * s.beat, 0.26, 'o' if b < 8 else 'a')
        s.add(st, temple_drum(0.5), 0.0); s.add(st + 2, temple_drum(0.3), 0.0)
        s.add(st + 1, body_slap(0.26), 0.1)
        s.add(st, dungchen(hz(ch[0]), 2.9 * s.beat, 0.24), 0.0)
        if b % 4 == 0: s.add(st, gong(0.42), 0.0)
    s.add(33, gong(0.5), 0.0)
    return s.render(0.42, 3.2)


@song('sketch_ch8_blood')
def sketch_ch8_blood():
    """血の泉と聖杯の間（見本）：赤い泉の湧く岩の洞、聖杯の台が並ぶ奥。心臓の鼓動のような大太鼓（ドッ・ドン）、詠唱が低く暗い和音を、葦笛が嘆くように。ときどき大銅鑼が遠く（ホの短調・増4度のぶつかり・80）"""
    s = Song(80, 8)
    prog = [('E2', 'B2', 'E3'), ('E2', 'B2', 'E3'), ('F2', 'C3', 'F3'), ('E2', 'Bb2', 'E3')]
    for b in range(8):
        st = b * 4; ch = prog[b % 4]
        for q, v in ((0, 0.56), (0.4, 0.4), (2, 0.5), (2.4, 0.36)): s.add(st + q, temple_drum(v, 48), 0.0)   # 心臓の鼓動
        s.add(st + 3, body_slap(0.24), 0.1)
        hymn(s, st, ch, 3.9 * s.beat, 0.2, 'u')
        if b % 4 == 2: s.add(st, gong(0.3, 58), 0.0)
    mel = [(0, 'B3', 2), (2, 'C4', 1), (3, 'B3', 1), (4, 'G3', 2), (6, 'F#3', 2), (8, 'E3', 1.5), (9.5, 'F3', 0.5), (10, 'G3', 1), (11, 'Bb3', 1), (12, 'B3', 4)]
    for base in (0, 16):
        for p, nn, l in mel:
            s.add(base + p, duduk(hz(nn) * 2, l * s.beat * 0.95, 0.42 if base == 0 else 0.36), 0.15)
            if base: s.add(base + p, monk_chant(hz(nn), l * s.beat * 0.95, 0.16, 'u', 4, 0.0), -0.15)
    return s.render(0.4, 3.0)


LAYER_OF = {'bgm_battle_ch0_boss': 'bgm_battle_ch0'}   # 重ねる音 → 元の曲（同じ倍率で大きさを揃える）
TARGET_DB = {'bgm_battle_ch1_den': -17.5}   # 音が詰まっていて大きく聞こえる曲は、揃える大きさを下げる（ふつうは -16）


def build(name, out_dir):
    gain = None
    if name in LAYER_OF:
        base = LAYER_OF[name]
        sfxlib.seed(sum(map(ord, base)) * 7919)
        gain = master_gain(SONGS[base]()) * 0.75   # 重ねる音は少し控えめに（少し重厚になる程度。重ねても割れにくい）
    sfxlib.seed(sum(map(ord, name)) * 7919)
    x = master(SONGS[name](), TARGET_DB.get(name, -16.0), gain=gain)
    path = os.path.join(out_dir, name + '.wav')
    write_wav(path, x, stereo=True)
    if out_dir == OUT: write_meta(path, bgm=True)
    print(f'{name:16s} {len(x) / SR:5.1f}秒  {os.path.getsize(path) // 1024}KB')
    return path


if __name__ == '__main__':
    args = sys.argv[1:]
    out_dir = OUT
    if '--out' in args:
        i = args.index('--out'); out_dir = args[i + 1]; del args[i:i + 2]
    os.makedirs(out_dir, exist_ok=True)
    for n in args:
        build(n, out_dir)
