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


def master(x, target_db=-16.0):
    """大きさを揃える（BGM は効果音より小さめ）。上限 -1dB"""
    mono = x.mean(1)
    cur = sfxlib.loudness(mono, win=0.4, phone=True)
    x = x * 10 ** ((target_db - cur) / 20)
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


def build(name, out_dir):
    sfxlib.seed(sum(map(ord, name)) * 7919)
    x = master(SONGS[name]())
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
