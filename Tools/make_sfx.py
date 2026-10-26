# レトロなゲーム機風の効果音を作る（2026-10-26）。出力：44.1kHz・16bit・モノラルの wav
import numpy as np, wave, sys, os

SR = 44100
rng = np.random.default_rng(7)
OUT = sys.argv[1]


def t_of(d): return np.arange(int(SR * d)) / SR


def env(n, a=0.005, d=None, curve=3.0):
    """立ち上がり a 秒、そのあと curve 乗で減衰"""
    x = np.ones(n)
    na = max(1, int(SR * a))
    x[:na] = np.linspace(0, 1, na)
    rest = n - na
    if rest > 0:
        x[na:] = (1 - np.linspace(0, 1, rest)) ** curve
    return x


def phase(freq, n):
    f = np.broadcast_to(np.asarray(freq, dtype=float), (n,))
    return np.cumsum(f) / SR


def square(freq, d, duty=0.5):
    n = int(SR * d); p = phase(freq, n) % 1.0
    return np.where(p < duty, 1.0, -1.0)


def tri(freq, d):
    n = int(SR * d); p = phase(freq, n) % 1.0
    return 4 * np.abs(p - 0.5) - 1


def sine(freq, d):
    n = int(SR * d); return np.sin(2 * np.pi * phase(freq, n))


def noise(d): return rng.uniform(-1, 1, int(SR * d))


def lowpass(x, cutoff):
    c = np.broadcast_to(np.asarray(cutoff, dtype=float), x.shape)
    a = 1 - np.exp(-2 * np.pi * c / SR)
    y = np.zeros_like(x); acc = 0.0
    for i in range(len(x)):
        acc += a[i] * (x[i] - acc); y[i] = acc
    return y


def highpass(x, cutoff): return x - lowpass(x, cutoff)


def bandpass(x, lo, hi): return highpass(lowpass(x, hi), lo)


def sweep(f0, f1, d, shape=1.0):
    n = int(SR * d); k = np.linspace(0, 1, n) ** shape
    return f0 * (f1 / f0) ** k


def seq(*parts):
    return np.concatenate(parts)


def mix(*parts):
    n = max(len(p) for p in parts); y = np.zeros(n)
    for p in parts: y[:len(p)] += p
    return y


def at(x, start):
    return np.concatenate([np.zeros(int(SR * start)), x])


def note(f, d, wave_fn=square, a=0.003, curve=2.0, vol=1.0, duty=0.5):
    x = wave_fn(f, d, duty) if wave_fn is square else wave_fn(f, d)
    return x * env(len(x), a, curve=curve) * vol


def N(name):  # 音名 → 周波数（A4=440）
    names = {'C': -9, 'C#': -8, 'D': -7, 'D#': -6, 'E': -5, 'F': -4, 'F#': -3, 'G': -2, 'G#': -1, 'A': 0, 'A#': 1, 'B': 2}
    o = int(name[-1]); k = name[:-1]
    return 440.0 * 2 ** ((names[k] + 12 * (o - 4)) / 12)


def pluck(f, d, decay=0.996):
    n = int(SR * d); L = int(SR / f)
    buf = rng.uniform(-1, 1, L); y = np.zeros(n)
    for i in range(n):
        y[i] = buf[i % L]
        buf[i % L] = decay * 0.5 * (buf[i % L] + buf[(i + 1) % L])
    return y


def bell(f, d, partials=((1, 1), (2.76, 0.5), (5.4, 0.25), (8.93, 0.12))):
    return mix(*[sine(f * r, d) * env(int(SR * d), 0.002, curve=2 + r) * v for r, v in partials])


def save(name, x, peak=0.85, fade=0.01):
    x = lowpass(np.asarray(x, dtype=float), 9000)   # 矩形波の耳に痛い高音を少し丸める
    nf = int(SR * fade)
    if nf and len(x) > nf: x[-nf:] *= np.linspace(1, 0, nf)
    m = np.max(np.abs(x)) or 1.0
    x = x / m * peak
    pcm = (x * 32767).astype('<i2')
    with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())


S = {}

# ━━━ 画面・操作 ━━━
S['ui_tap'] = (note(1320, 0.045, duty=0.25, curve=2), 0.35)
S['ui_tab'] = (seq(note(880, 0.04, duty=0.25), note(1320, 0.06, duty=0.25)), 0.38)
S['ui_equip'] = (seq(*[note(N(n), 0.05, duty=0.25) for n in ['C6', 'E6', 'G6']], note(N('C7'), 0.1, duty=0.25)), 0.42)
S['ui_unequip'] = (seq(note(N('G5'), 0.05, duty=0.25), note(N('C5'), 0.09, duty=0.25)), 0.38)
up = seq(*[note(N(n), 0.06, tri, curve=1.5) for n in ['C5', 'E5', 'G5', 'C6', 'E6', 'G6']])
shimmer = at(highpass(noise(0.5), 5000) * env(int(SR * 0.5), 0.05, curve=2) * 0.25, 0.25)
S['ui_upgrade'] = (mix(up, at(bell(N('C7'), 0.6) * 0.6, 0.36), shimmer), 0.85)
crunch = lowpass(noise(0.25), sweep(4000, 300, 0.25)) * env(int(SR * 0.25), 0.002, curve=2)
S['ui_decompose'] = (mix(crunch, square(sweep(500, 90, 0.25), 0.25) * env(int(SR * 0.25), 0.002, curve=2) * 0.4), 0.75)
S['ui_buy'] = (seq(note(N('B5'), 0.07, duty=0.5, curve=0.5), note(N('E6'), 0.28, duty=0.5, curve=2.5)), 0.45)
thump = sine(sweep(160, 55, 0.3, 0.5), 0.3) * env(int(SR * 0.3), 0.001, curve=3)
click = highpass(noise(0.03), 2000) * env(int(SR * 0.03), 0.0005, curve=2) * 0.6
S['ui_stamp'] = (mix(thump, click, lowpass(noise(0.12), 900) * env(int(SR * 0.12), 0.001, curve=3) * 0.5), 0.95)
S['ui_unlock'] = (mix(bell(N('E6'), 0.7) * 0.7, at(bell(N('B6'), 0.9), 0.1),
                      at(highpass(noise(0.6), 6000) * env(int(SR * 0.6), 0.02, curve=2) * 0.2, 0.1)), 0.8)

# ━━━ 武器 ━━━
def whoosh(d, f0, f1, vol=1.0):
    n = int(SR * d)
    e = np.sin(np.linspace(0, np.pi, n)) ** 1.5
    return bandpass(noise(d), sweep(f0 * 0.5, f1 * 0.5, d), sweep(f0, f1, d)) * e * vol


S['melee_swing'] = (whoosh(0.18, 800, 3500), 0.7)
S['ranged_shot'] = (mix(pluck(196, 0.25, 0.99) * env(int(SR * 0.25), 0.001, curve=2), at(whoosh(0.12, 2000, 5000, 0.5), 0.01)), 0.7)
S['throw'] = (whoosh(0.28, 400, 1600), 0.75)
S['charge_full'] = (mix(tri(sweep(600, 1800, 0.12), 0.12) * env(int(SR * 0.12), 0.002, curve=0.5),
                        at(bell(N('A6'), 0.3) * 0.6, 0.1)), 0.6)
S['release'] = (mix(whoosh(0.25, 300, 2500), at(sine(sweep(140, 50, 0.3), 0.3) * env(int(SR * 0.3), 0.001, curve=3), 0.08),
                    at(lowpass(noise(0.15), 1200) * env(int(SR * 0.15), 0.001, curve=3) * 0.5, 0.08)), 0.9)
clank = mix(*[sine(f, 0.3) * env(int(SR * 0.3), 0.0005, curve=c) * v for f, c, v in
              ((820, 4, 1), (1370, 5, 0.7), (2130, 6, 0.5), (3300, 7, 0.3))])
S['block'] = (mix(clank, highpass(noise(0.04), 3000) * env(int(SR * 0.04), 0.0005, curve=2) * 0.8), 0.75)
tick = lambda f: bandpass(noise(0.03), f * 0.7, f * 1.3) * env(int(SR * 0.03), 0.0005, curve=3)
S['bullet_fall'] = (mix(tick(2500), at(tick(2000) * 0.7, 0.12), at(tick(1800) * 0.45, 0.2)), 0.55)

# ━━━ 当たる・倒す ━━━
hit = mix(lowpass(noise(0.09), sweep(6000, 800, 0.09)) * env(int(SR * 0.09), 0.0005, curve=2),
          sine(sweep(220, 70, 0.1), 0.1) * env(int(SR * 0.1), 0.0005, curve=2) * 0.8)
S['enemy_hit'] = (hit, 0.7)
S['enemy_hit_crit'] = (mix(hit * 1.2, at(note(N('E7'), 0.12, square, duty=0.125, curve=2) * 0.35, 0.01),
                           at(lowpass(noise(0.12), 2500) * env(int(SR * 0.12), 0.001, curve=2) * 0.6, 0.03)), 0.85)
S['enemy_death'] = (mix(square(sweep(700, 120, 0.3), 0.3, 0.5) * env(int(SR * 0.3), 0.002, curve=1.5) * 0.5,
                        lowpass(noise(0.4), sweep(3000, 300, 0.4)) * env(int(SR * 0.4), 0.003, curve=2)), 0.75)
boom = lowpass(noise(1.6), sweep(1500, 120, 1.6, 0.6)) * env(int(SR * 1.6), 0.003, curve=2)
S['boss_death'] = (mix(boom, square(sweep(400, 40, 1.4, 0.7), 1.4) * env(int(SR * 1.4), 0.01, curve=2) * 0.35,
                       sine(sweep(90, 30, 1.6), 1.6) * env(int(SR * 1.6), 0.002, curve=2) * 0.8,
                       at(boom[:int(SR * 0.6)] * 0.6, 0.35)), 0.95)
vib = 1 + 0.06 * np.sin(2 * np.pi * 18 * t_of(0.32))
S['enemy_windup'] = (square(sweep(90, 160, 0.32) * vib, 0.32, 0.3) * env(int(SR * 0.32), 0.05, curve=0.7) * 0.6, 0.3)

# ━━━ プレイヤー ━━━
S['player_hurt'] = (mix(square(sweep(600, 150, 0.2), 0.2, 0.5) * env(int(SR * 0.2), 0.001, curve=1.5),
                        lowpass(noise(0.12), 2000) * env(int(SR * 0.12), 0.001, curve=2) * 0.6), 0.55)
S['player_heal'] = (mix(seq(*[note(N(n), 0.08, tri, a=0.01, curve=1.2) for n in ['G5', 'B5', 'D6', 'G6']]),
                        at(highpass(noise(0.5), 6000) * env(int(SR * 0.5), 0.05, curve=2) * 0.15, 0.1)), 0.6)
glitch = seq(*[square(f, 0.05, 0.5) * 0.4 for f in [880, 660, 990, 440, 520, 330, 260]])
shatter = mix(*[at(tick(rng.uniform(1500, 4000)) * rng.uniform(0.4, 1), 0.35 + rng.uniform(0, 0.5)) for _ in range(14)])
S['player_death'] = (mix(glitch * env(len(glitch), 0.002, curve=0.5), at(sine(sweep(300, 40, 0.9), 0.9) * env(int(SR * 0.9), 0.01, curve=1.5) * 0.7, 0.2),
                         shatter, at(lowpass(noise(0.5), 2000) * env(int(SR * 0.5), 0.002, curve=3) * 0.7, 0.35)), 0.9)

# ━━━ スキル ━━━
v = 1 + 0.03 * np.sin(2 * np.pi * 12 * t_of(0.45))
S['skill_cast'] = (mix(tri(sweep(300, 1400, 0.45, 0.7) * v, 0.45) * env(int(SR * 0.45), 0.02, curve=1.5),
                       at(highpass(noise(0.4), 4000) * env(int(SR * 0.4), 0.05, curve=2) * 0.3, 0.05),
                       at(bell(N('E6'), 0.4) * 0.4, 0.25)), 0.75)
S['skill_auto'] = (mix(tri(sweep(500, 1500, 0.25), 0.25) * env(int(SR * 0.25), 0.01, curve=1.5) * 0.8,
                       at(bell(N('B6'), 0.3) * 0.4, 0.12)), 0.6)
v2 = 1 + 0.05 * np.sin(2 * np.pi * 8 * t_of(0.5))
S['enemy_skill'] = (mix(square(sweep(140, 420, 0.5) * v2, 0.5, 0.3) * env(int(SR * 0.5), 0.03, curve=1.5) * 0.5,
                        square(sweep(148, 445, 0.5) * v2, 0.5, 0.3) * env(int(SR * 0.5), 0.03, curve=1.5) * 0.4), 0.65)

# ━━━ 戦闘の流れ ━━━
S['wave_start'] = (seq(note(N('G4'), 0.12, duty=0.5, curve=0.6), note(N('G4'), 0.06, duty=0.5), note(N('C5'), 0.4, duty=0.5, curve=1.5)), 0.45)
drum = lambda: mix(sine(sweep(120, 40, 0.4), 0.4) * env(int(SR * 0.4), 0.001, curve=3), lowpass(noise(0.15), 600) * env(int(SR * 0.15), 0.001, curve=3) * 0.6)
chord = mix(*[square(N(n), 1.2, 0.5) * env(int(SR * 1.2), 0.05, curve=1.5) * 0.18 for n in ['C3', 'F#3', 'C4', 'D#4']])
S['boss_appear'] = (mix(drum(), at(drum(), 0.25), at(drum(), 0.5), at(chord, 0.5), at(drum() * 1.2, 0.75)), 0.95)
S['steal'] = (mix(square(sweep(400, 2400, 0.25, 0.6), 0.25, 0.25) * env(int(SR * 0.25), 0.005, curve=0.8) * 0.6,
                  at(bell(N('C7'), 0.4) * 0.5, 0.22), at(bell(N('G7'), 0.35) * 0.35, 0.3)), 0.7)
S['pickup'] = (seq(note(N('E6'), 0.05, duty=0.25), note(N('A6'), 0.12, duty=0.25, curve=2)), 0.4)
S['gold'] = (seq(note(N('B6'), 0.04, duty=0.5, curve=0.5), note(N('E7'), 0.14, duty=0.5, curve=2.5)), 0.3)


def melody(notes, bpm, lead_duty=0.5, bass=None, tail=0.4):
    beat = 60 / bpm
    lead = seq(*[note(N(n), d * beat, square, a=0.005, curve=0.8 if d < 1 else 1.5, duty=lead_duty) if n != 'R' else np.zeros(int(SR * d * beat)) for n, d in notes])
    parts = [lead * 0.55]
    if bass:
        parts.append(seq(*[note(N(n), d * beat, tri, a=0.005, curve=0.6) for n, d in bass]) * 0.6)
    y = mix(*parts)
    return np.concatenate([y, np.zeros(int(SR * tail))])


S['jingle_clear'] = (melody([('G4', 0.5), ('C5', 0.5), ('E5', 0.5), ('G5', 1), ('E5', 0.5), ('G5', 3)], 150,
                            bass=[('C3', 1), ('C3', 1), ('G2', 1), ('C3', 3)]), 0.8)
S['jingle_gameover'] = (melody([('E5', 1), ('D#5', 1), ('D5', 1), ('C#5', 3)], 100, lead_duty=0.25,
                               bass=[('A2', 2), ('G#2', 2), ('A2', 2)]), 0.75)

for name, (x, peak) in S.items():
    save(name, x, peak)
print(len(S), 'sounds')
