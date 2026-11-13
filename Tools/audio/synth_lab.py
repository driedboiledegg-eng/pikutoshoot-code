# -*- coding: utf-8 -*-
"""シンセで作る曲の試作（2026-11-10 開発者の注文で、作り方を見直した）

作り方：
1. 作曲：和音の進行で感情の流れを決め、旋律で物語を作る（曲ごとの関数の docstring に設計を書く）
2. 音色：三角波・矩形波・ノコギリ波・スーパーソウを、エンベロープ（ADSR）とフィルター（エンベロープで動く低域通過）で彫る
3. リズム：サイン波のキック、10ms ずつずらした4つのノイズのクラップ、ハイハット
4. 空間：パンで左右に置き、リバーブ（作った残響）とディレイ（付点8分のピンポン）、キックでほかの音を沈ませるサイドチェイン
5. 確認：スペクトラム・ラウドネス・ピーク・位相を1つずつ測る（analyze）

使い方：python3 synth_lab.py <曲の名前> [--out フォルダ] [--report]
"""
import os, sys
import numpy as np
from scipy.signal import lfilter, butter, sosfilt, sosfiltfilt, fftconvolve, resample_poly
from scipy.ndimage import minimum_filter1d, uniform_filter1d

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import sfxlib
from sfxlib import SR, write_wav, write_meta

rng = np.random.default_rng(20261110)
NAMES = {'C': 0, 'D': 2, 'E': 4, 'F': 5, 'G': 7, 'A': 9, 'B': 11}


def hz(name):
    """'A4' → 440。'C#5'・'Bb3' も"""
    k = NAMES[name[0]]; i = 1
    while i < len(name) and name[i] in '#b':
        k += 1 if name[i] == '#' else -1; i += 1
    return 440.0 * 2 ** ((k + 12 * (int(name[i:]) + 1) - 69) / 12)


# ━━━━━━━━━━ 発振器（折り返しノイズを抑える polyBLEP）━━━━━━━━━━
def _phase(f, n, ph0=0.0):
    f = np.broadcast_to(np.asarray(f, float), (n,))
    ph = (ph0 + np.cumsum(f) / SR) % 1.0
    return ph, f / SR


def _blep(ph, dt):
    y = np.zeros_like(ph)
    m = ph < dt; t = ph[m] / dt[m]; y[m] = t + t - t * t - 1
    m = ph > 1 - dt; t = (ph[m] - 1) / dt[m]; y[m] = t * t + t + t + 1
    return y


def saw(f, n, ph0=None):
    ph, dt = _phase(f, n, rng.uniform() if ph0 is None else ph0)
    return 2 * ph - 1 - _blep(ph, dt)


def square(f, n, pw=0.5, ph0=None):
    ph, dt = _phase(f, n, rng.uniform() if ph0 is None else ph0)
    y = np.where(ph < pw, 1.0, -1.0)
    return y + _blep(ph, dt) - _blep((ph - pw) % 1.0, dt)


def tri(f, n, ph0=None):
    ph, dt = _phase(f, n, rng.uniform() if ph0 is None else ph0)
    return 4 * np.abs(ph - 0.5) - 1   # 三角波は倍音が少ないので、そのままで折り返しがほとんど出ない


def supersaw(f, n, voices=7, detune=0.22, spread=0.8, mix=0.75):
    """スーパーソウ：少しずつ音程をずらしたノコギリ波を重ね、左右に広げる（戻り値は (L, R)）"""
    offs = np.linspace(-1, 1, voices) * detune * 0.06   # 中心から ±(detune×6%)・少し揺らす
    L = np.zeros(n); R = np.zeros(n)
    for k, o in enumerate(offs):
        g = (1 - mix) if k == voices // 2 else mix / (voices - 1) * 2
        x = saw(f * (1 + o * (1 + 0.1 * rng.standard_normal())), n) * g
        p = (k / (voices - 1) * 2 - 1) * spread
        L += x * np.sqrt((1 - p) / 2); R += x * np.sqrt((1 + p) / 2)
    return L, R


# ━━━━━━━━━━ エンベロープとフィルター ━━━━━━━━━━
def adsr(n, a, d, s, r, gate):
    """gate 秒だけ押して離す。a・d・r は秒、s は 0〜1"""
    t = np.arange(n) / SR
    env = np.where(t < a, t / max(a, 1e-4), s + (1 - s) * np.exp(-(t - a) / max(d, 1e-4)))
    rel = env[min(n - 1, int(gate * SR))] if gate * SR < n else env[-1]
    after = t >= gate
    env[after] = rel * np.exp(-(t[after] - gate) / max(r, 1e-4))
    return env


def lowpass(x, cutoff, q=0.707, block=64):
    """低域通過（RBJ の2次）。cutoff は数字か、サンプルごとの配列（エンベロープで動かす）"""
    cut = np.broadcast_to(np.asarray(cutoff, float), x.shape)
    y = np.empty_like(x); zi = np.zeros(2)
    for i in range(0, len(x), block):
        fc = np.clip(cut[i], 20, SR * 0.45)
        w = 2 * np.pi * fc / SR; al = np.sin(w) / (2 * q); c = np.cos(w)
        b = np.array([(1 - c) / 2, 1 - c, (1 - c) / 2]); a = np.array([1 + al, -2 * c, 1 - al])
        y[i:i + block], zi = lfilter(b / a[0], a / a[0], x[i:i + block], zi=zi)
    return y


def hp(x, f, order=2):
    return sosfilt(butter(order, f, 'highpass', fs=SR, output='sos'), x)


def lp(x, f, order=2):
    return sosfilt(butter(order, f, 'lowpass', fs=SR, output='sos'), x)


def bp(x, lo, hi, order=2):
    return sosfilt(butter(order, [lo, hi], 'bandpass', fs=SR, output='sos'), x)


def noise(n):
    return rng.uniform(-1, 1, n)


def tame(x, db=8):
    """耳が一番敏感な 2〜5kHz だけを db 下げる（ほかの帯はそのまま）"""
    return x - band0(x) * (1 - 10 ** (-db / 20))


def band0(x, lo=2000, hi=5000):
    """位相がずれない帯域通過（前後に2回かける）。元の音から引いても、その帯だけがきれいに減る"""
    if len(x) < 64: return np.zeros_like(x)
    return sosfiltfilt(butter(2, [lo, hi], 'bandpass', fs=SR, output='sos'), x)


# ━━━━━━━━━━ 音色（シンセの声）━━━━━━━━━━
def v_bass(f, dur, vel=0.5):
    """ベース：ノコギリ波＋1オクターブ下のサイン波。フィルターが弾いた瞬間だけ開いて閉じる（太く丸い）"""
    n = int((dur + 0.15) * SR); t = np.arange(n) / SR
    x = saw(f, n) * 0.6 + square(f, n, 0.5) * 0.25
    fenv = 180 + 900 * np.exp(-t / 0.08)
    x = lowpass(x, fenv, 0.9)
    x += np.sin(2 * np.pi * f * t) * 0.5   # 下の支え（同じ高さのサイン波。1オクターブ下は低すぎてスマホで出ず、濁るだけ）
    return x * adsr(n, 0.005, 0.2, 0.8, 0.08, dur) * vel


def v_pad(chord, dur, vel=0.3, cutoff=1600):
    """パッド：和音の各音をスーパーソウで。ゆっくり立ち上がり、フィルターがゆっくり揺れる（賛美歌の重なり）"""
    n = int((dur + 0.8) * SR); t = np.arange(n) / SR
    L = np.zeros(n); R = np.zeros(n)
    for nn in chord:
        l, r = supersaw(hz(nn), n, 7, 0.2, 0.9)
        L += l; R += r
    cut = cutoff * (1 + 0.25 * np.sin(2 * np.pi * 0.15 * t + rng.uniform(0, 6.3))) * (0.6 + 0.4 * np.clip(t / 0.8, 0, 1))
    env = adsr(n, 0.45, 1.0, 0.85, 0.7, dur) * vel / len(chord)
    return lowpass(L, cut, 0.6) * env, lowpass(R, cut, 0.6) * env


def v_lead(f, dur, vel=0.4, bright=1.0):
    """主旋律：細い矩形波とノコギリ波。フィルターが出だしで明るく開いて少し閉じ、遅れて揺れ（ビブラート）が入る"""
    n = int((dur + 0.3) * SR); t = np.arange(n) / SR
    vib = 1 + 0.005 * np.sin(2 * np.pi * 5.2 * t) * np.clip((t - 0.25) / 0.3, 0, 1)
    x = square(f * vib, n, 0.32) * 0.55 + saw(f * vib * 1.003, n) * 0.45
    fenv = (1300 + 2600 * np.exp(-t / 0.15) + 500 * np.clip(t / 1.0, 0, 1)) * bright
    x = tame(lowpass(x, fenv, 1.1), 4)
    return x * adsr(n, 0.012, 0.3, 0.75, 0.18, dur) * vel


def v_pluck(f, vel=0.3, bright=1.0):
    """細かい音型：三角波を短くはじく（フィルターが一瞬だけ開く）"""
    n = int(0.35 * SR); t = np.arange(n) / SR
    x = tri(f, n) * 0.7 + square(f, n, 0.5) * 0.3
    x = lowpass(x, (600 + 3500 * np.exp(-t / 0.03)) * bright, 1.0)
    return x * np.exp(-t / 0.09) * np.clip(t / 0.002, 0, 1) * vel


def v_choir(f, dur, vel=0.25):
    """声のようなパッド：ノコギリ波を母音「オ」の響き（2つの帯）で削る。賛美歌の聖歌隊の代わり"""
    n = int((dur + 0.6) * SR); t = np.arange(n) / SR
    L = np.zeros(n); R = np.zeros(n)
    for k in range(3):
        x = saw(f * (1 + (k - 1) * 0.004), n)
        x = bp(x, 380, 720) * 1.0 + bp(x, 800, 1150) * 0.45 + lp(x, 300) * 0.4
        p = (k - 1) * 0.6; L += x * np.sqrt((1 - p) / 2); R += x * np.sqrt((1 + p) / 2)
    env = adsr(n, 0.3, 0.5, 0.9, 0.5, dur) * vel / 3
    return L * env, R * env


# ━━━━━━━━━━ リズム ━━━━━━━━━━
def d_kick(vel=0.9):
    """キック：サイン波の音程が 150Hz から 45Hz へ一気に下がる。頭に短いクリック"""
    n = int(0.45 * SR); t = np.arange(n) / SR
    f = 45 + 105 * np.exp(-t / 0.035)
    x = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.28)
    x[:int(0.004 * SR)] += lp(noise(int(0.004 * SR)), 3000) * 0.4
    return np.tanh(x * 1.2) * vel


def d_clap(vel=0.5):
    """クラップ：帯を絞ったノイズを 10ms ずつずらして4つ重ね、最後に響きの尾"""
    n = int(0.5 * SR); t = np.arange(n) / SR
    x = np.zeros(n)
    for k in range(4):
        o = int(k * 0.010 * SR); m = n - o
        x[o:] += bp(noise(m), 800, 2000) * np.exp(-t[:m] / 0.008) * (0.8 if k < 3 else 1.0)
    o = int(0.03 * SR); x[o:] += bp(noise(n - o), 700, 1800) * np.exp(-t[:n - o] / 0.11) * 0.45
    x = lp(tame(x, 14), 2400, 4)   # 耳に刺さる帯は強く抑える（出だしの山が一番出やすい）
    return x / (np.abs(x).max() + 1e-9) * vel


def d_hat(vel=0.2, open_=False):
    """ハイハット：高い帯だけのノイズ。閉じは短く、開きは長く"""
    n = int((0.35 if open_ else 0.06) * SR); t = np.arange(n) / SR
    x = hp(noise(n), 7000, 4) * np.exp(-t / (0.12 if open_ else 0.018))
    return x / (np.abs(x).max() + 1e-9) * vel


def d_crash(vel=0.3):
    n = int(2.5 * SR); t = np.arange(n) / SR
    x = hp(noise(n), 6500, 3) * np.exp(-t / 0.9)
    x = lp(x, 9000)
    return x / (np.abs(x).max() + 1e-9) * vel


def d_tom(f=90, vel=0.5):
    n = int(0.5 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * np.cumsum(f * (1 + 0.5 * np.exp(-t / 0.04))) / SR) * np.exp(-t / 0.22)
    return x * vel


def d_riser(dur, vel=0.15):
    """場面の切り替えの前に、ノイズが下から上へ明るくなっていく"""
    n = int(dur * SR); t = np.arange(n) / SR
    x = tame(lowpass(noise(n), 300 * (40 ** (t / dur)), 1.5), 12)
    return x * (t / dur) ** 2 * vel


# ━━━━━━━━━━ 空間（リバーブ・ディレイ）━━━━━━━━━━
def make_ir(dur=2.6, predelay=0.02, damp=6000, seed=3):
    """リバーブの残響：左右で別のノイズを指数で減衰させ、時間がたつほど高い音を早く消す（部屋の壁が吸う）。最初に数本の早い反射"""
    r = np.random.default_rng(seed)
    n = int(dur * SR); t = np.arange(n) / SR
    out = []
    for ch in range(2):
        x = r.standard_normal(n) * np.exp(-t / (dur / 6.9))
        lo = lp(x, 800); mid = bp(x, 800, damp); hi = hp(x, damp)   # 高い帯ほど早く消す
        x = lo + mid * np.exp(-t / (dur / 9)) + hi * np.exp(-t / (dur / 18))
        x = np.concatenate([np.zeros(int(predelay * SR)), x])
        for d_ms, g in ((11, 0.5), (19, 0.4), (27, 0.3), (37, 0.25)):   # 早い反射（左右で少し違う）
            k = int((d_ms + ch * 3) * SR / 1000); x[k] += g * 20
        out.append(x / np.sqrt(np.sum(x ** 2)))
    return out


def reverb(L, R, ir):
    return fftconvolve(L, ir[0])[:len(L)], fftconvolve(R, ir[1])[:len(R)]


def pingpong(L, R, delay_s, fb=0.35, taps=6, tone=4000):
    """ピンポン・ディレイ：やまびこが左右交互に返り、返るたびに暗くなる"""
    n = len(L); d = int(delay_s * SR)
    src = (L + R) / 2
    oL = np.zeros(n); oR = np.zeros(n)
    x = src.copy()
    for k in range(1, taps + 1):
        x = lp(x, tone) * fb
        if k * d >= n: break
        (oL if k % 2 else oR)[k * d:] += x[:n - k * d]
    return oL, oR


# ━━━━━━━━━━ ミックス ━━━━━━━━━━
class Mix:
    """トラックごとに左右に置き、リバーブとディレイへ送る量を決める。キックの時刻でサイドチェイン"""
    def __init__(self, bpm, bars, beats=4, tail=4.0):
        self.bpm = bpm; self.beat = 60 / bpm; self.length = bars * beats * self.beat
        self.n = int((self.length + tail) * SR)
        self.tracks = {}; self.kicks = []

    def track(self, name, pan=0.0, rev=0.0, dly=0.0, duck=0.0, gain=1.0):
        self.tracks[name] = dict(L=np.zeros(self.n), R=np.zeros(self.n), pan=pan, rev=rev, dly=dly, duck=duck, gain=gain)

    def add(self, name, beat, x, pan=None):
        tr = self.tracks[name]; i = int(beat * self.beat * SR)
        if isinstance(x, tuple): l, r = x
        else:
            p = tr['pan'] if pan is None else pan
            l = x * np.sqrt((1 - p) / 2) * np.sqrt(2); r = x * np.sqrt((1 + p) / 2) * np.sqrt(2)   # 等パワーのパン（中央で 0dB）
        m = min(len(l), self.n - i)
        if m <= 0: return
        tr['L'][i:i + m] += l[:m]; tr['R'][i:i + m] += r[:m]

    def kick(self, name, beat, x):
        self.kicks.append(beat); self.add(name, beat, x)

    def sidechain(self, depth, release=0.22):
        """キックが鳴るたびに沈んで、release 秒でもとに戻る"""
        g = np.ones(self.n)
        if depth <= 0 or not self.kicks: return g
        t = np.arange(self.n) / SR
        env = np.zeros(self.n)
        for b in self.kicks:
            i = int(b * self.beat * SR); m = min(self.n - i, int(release * 6 * SR))
            seg = np.exp(-np.arange(m) / SR / release)
            seg[:int(0.004 * SR)] = np.linspace(0, 1, int(0.004 * SR))   # 4ms で沈む（プチッとしないように）
            env[i:i + m] = np.maximum(env[i:i + m], seg)
        return 1 - depth * env

    def render(self, ir, delay_beats=0.75, rev_duck=0.3, rev_level=1.0):
        L = np.zeros(self.n); R = np.zeros(self.n)
        sL = np.zeros(self.n); sR = np.zeros(self.n); dL = np.zeros(self.n); dR = np.zeros(self.n)
        self.stems = {}
        for name, tr in self.tracks.items():
            g = self.sidechain(tr['duck']) * tr['gain']
            l = tr['L'] * g; r = tr['R'] * g
            self.stems[name] = (l, r)
            L += l; R += r
            sL += l * tr['rev']; sR += r * tr['rev']
            dL += l * tr['dly']; dR += r * tr['dly']
        eL, eR = pingpong(dL, dR, delay_beats * self.beat)
        sL += eL * 0.4; sR += eR * 0.4   # ディレイの返りも少し響かせる
        rL, rR = reverb(hp(sL, 200), hp(sR, 200), ir)   # 低い音は響かせない（濁らないように）
        rg = self.sidechain(rev_duck, 0.3)
        L += eL + rL * rg * rev_level; R += eR + rR * rg * rev_level
        # ループの頭へ、はみ出た残りを重ねる（切れ目なく戻る）
        k = int(self.length * SR)
        L[:self.n - k] += L[k:]; R[:self.n - k] += R[k:]
        return np.stack([L[:k], R[:k]], 1)


# ━━━━━━━━━━ マスター（仕上げ）━━━━━━━━━━
def true_peak(x):
    """4倍に細かくして、サンプルの間の山まで測る（dBTP）"""
    up = resample_poly(x, 4, 1, axis=0)
    return 20 * np.log10(np.abs(up).max() + 1e-12)


def limiter(x, ceil_db=-1.0, look=0.005, release=0.08):
    """先読みのリミッター：山の手前から少しずつ下げ、上限を超えないように"""
    c = 10 ** (ceil_db / 20)
    up = np.abs(resample_poly(x, 4, 1, axis=0)).max(1)
    peak = up.reshape(-1, 4).max(1)[:len(x)] if len(up) >= 4 * len(x) else np.pad(up[::4], (0, len(x) - len(up[::4])))
    need = np.minimum(1, c / np.maximum(peak, 1e-9))
    w = int(look * SR)
    g = minimum_filter1d(need, 2 * w + 1)
    g = uniform_filter1d(g, w + 1)   # なめらかに
    a = np.exp(-1 / (release * SR))   # 戻りはゆっくり
    g = np.minimum(g, lfilter([1 - a], [1, -a], g, zi=[g[0] * a])[0])
    return x * g[:, None]


def deess(x, thr_db=-28.0, win=0.005, release=0.05):
    """2〜5kHz の山だけを、thr_db（5ms ごとの大きさ）を超えた瞬間に抑える。平均は削らないので、音はこもらない"""
    band = np.stack([band0(x[:, c]) for c in range(2)], 1)
    e = np.sqrt(uniform_filter1d((band ** 2).mean(1), int(win * SR)) + 1e-12)
    need = np.minimum(1, 10 ** (thr_db / 20) / e)
    g = minimum_filter1d(need, int(win * SR) + 1)
    a = np.exp(-1 / (release * SR))
    g = np.minimum(g, lfilter([1 - a], [1, -a], g, zi=[g[0] * a])[0])
    return x - band * (1 - g)[:, None]


def master(x, target_db=-16.0, ceil_db=-1.0):
    """ほかの曲と同じ物差し（スマホで出る帯の、一番大きい 0.4 秒）で -16 にそろえ、上限 -1 dBTP"""
    x = x - x.mean(0)
    x = np.stack([hp(x[:, 0], 28, 2), hp(x[:, 1], 28, 2)], 1)   # 仕上げの EQ：低すぎる音を切る（2〜5kHz の山は deess で）
    for _ in range(3):
        gain = 10 ** ((target_db - sfxlib.loudness(x.mean(1), win=0.4, phone=True)) / 20)
        x = limiter(deess(x * gain), ceil_db)
    return x


# ━━━━━━━━━━ 確認（スペクトラム・ラウドネス・ピーク・位相）━━━━━━━━━━
def _kfilter(x):
    """ITU-R BS.1770 の K 特性（耳の感じ方に近づける2段のフィルター）"""
    from scipy.signal import bilinear
    f0 = 1681.974450955533; G = 3.999843853973347; Q = 0.7071752369554196
    K = np.tan(np.pi * f0 / SR); Vh = 10 ** (G / 20); Vb = Vh ** 0.4996667741545416
    a0 = 1 + K / Q + K * K
    b1 = [(Vh + Vb * K / Q + K * K) / a0, 2 * (K * K - Vh) / a0, (Vh - Vb * K / Q + K * K) / a0]
    a1 = [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0]
    f0 = 38.13547087602444; Q = 0.5003270373238773; K = np.tan(np.pi * f0 / SR)
    a2 = [1, 2 * (K * K - 1) / (1 + K / Q + K * K), (1 - K / Q + K * K) / (1 + K / Q + K * K)]
    b2 = [1, -2, 1]
    return lfilter(b2, a2, lfilter(b1, a1, x))


def lufs(x):
    """積算ラウドネス（LUFS）と、3秒ごとの短い区間の一番大きい値"""
    k = np.stack([_kfilter(x[:, 0]), _kfilter(x[:, 1])], 1)
    blk = int(0.4 * SR); hop = int(0.1 * SR)
    ms = np.array([np.mean(k[i:i + blk] ** 2, 0).sum() for i in range(0, len(k) - blk, hop)])
    l = -0.691 + 10 * np.log10(ms + 1e-12)
    g = ms[l > -70]; rel = -0.691 + 10 * np.log10(g.mean()) - 10
    g2 = ms[(l > -70) & (l > rel)]
    integ = -0.691 + 10 * np.log10(g2.mean())
    blk3 = int(3 * SR)
    st = [-0.691 + 10 * np.log10(np.mean(k[i:i + blk3] ** 2, 0).sum() + 1e-12) for i in range(0, len(k) - blk3, int(SR))]
    return integ, max(st)


def analyze(x, label=''):
    """1つずつ確かめる：スペクトラム（帯ごとの大きさ）・ラウドネス・ピーク・位相（左右の相関）"""
    rep = {}
    m = x.mean(1); s = (x[:, 0] - x[:, 1]) / 2
    bands = [(20, 40), (40, 80), (80, 160), (160, 320), (320, 640), (640, 1250), (1250, 2500), (2500, 5000), (5000, 10000), (10000, 18000)]
    tot = np.mean(m ** 2)
    spec = []
    for lo, hi in bands:
        e = np.mean(bp(m, lo, hi, 4) ** 2)
        spec.append(round(10 * np.log10(e / tot + 1e-12), 1))
    rep['spectrum'] = dict(zip([f'{lo}-{hi}' for lo, hi in bands], spec))
    h25 = bp(m, 2000, 5000, 2)
    w = int(0.05 * SR); c = np.cumsum(np.concatenate([[0], h25 ** 2]))
    rep['2-5k_peak_db'] = round(10 * np.log10(((c[w:] - c[:-w]) / w).max() + 1e-12), 1)
    integ, st = lufs(x)
    rep['lufs_integrated'] = round(integ, 1); rep['lufs_short_max'] = round(st, 1)
    rep['phone_loudness'] = round(sfxlib.loudness(m, win=0.4, phone=True), 1)
    rep['true_peak_dbtp'] = round(true_peak(x), 2)
    rep['sample_peak_db'] = round(20 * np.log10(np.abs(x).max() + 1e-12), 2)
    rep['crest_db'] = round(rep['sample_peak_db'] - 10 * np.log10(np.mean(x ** 2) + 1e-12), 1)

    def corr(a, b):
        return float(np.sum(a * b) / np.sqrt(np.sum(a * a) * np.sum(b * b) + 1e-12))
    rep['correlation'] = round(corr(x[:, 0], x[:, 1]), 2)
    rep['correlation_low<150'] = round(corr(lp(x[:, 0], 150, 4), lp(x[:, 1], 150, 4)), 2)
    rep['correlation_high>2k'] = round(corr(hp(x[:, 0], 2000, 4), hp(x[:, 1], 2000, 4)), 2)
    rep['side_to_mid_db'] = round(10 * np.log10(np.mean(s ** 2) / (np.mean(m ** 2) + 1e-12) + 1e-12), 1)
    rep['mono_loss_db'] = round(10 * np.log10(np.mean(m ** 2) / (np.mean(x ** 2) + 1e-12)) + 3.01, 1)   # 片側に寄せずモノラルにした時に減る量
    print(f'--- {label}')
    for k, v in rep.items(): print(f'  {k}: {v}')
    return rep


SONGS = {}


def song(name):
    def deco(fn): SONGS[name] = fn; return fn
    return deco


# ━━━━━━━━━━ 曲 ━━━━━━━━━━
@song('lab_ch8_road')
def lab_ch8_road(p=None):
    """巡礼の道（8章ステージ1〜3の試し：新しい作り方の1曲目）

    【感情】過酷な荒野を、鍛えた体で一歩ずつ進む巡礼者の、ゆっくりとした揺るがない自信。賛美歌のような重い調和。
    【調・速さ・形】ニ短調・86bpm・4拍子・24小節（約67秒）でループ。
    【進行と感情】
      前奏 1〜4   Dm – B♭ – F – C（i–VI–III–VII）：決意して歩き出す、堂々とした下降と上昇
      A    5〜12  Dm – B♭maj7 – F – C ／ Dm – B♭maj7 – Gm – A：主題。後半の Gm（iv）→ A（V、和声的短音階の導音 C♯）で緊張
      B    13〜20 Gm – Dm/F – B♭ – F/A ／ Gm – B♭ – C – Asus4→A：低音が G→F→B♭→A と動き、苦しい道。旋律は音型を高さを変えて繰り返し登る。最後は属和音で溜める
      C    21〜24 B♭ – C – Gm – D：頂点。iv（Gm）→ I（D の長調）＝賛美歌の「アーメン」の終わり方（下属和音から主和音、しかも明るい3度）。そのまま Dm の前奏へ戻る
    【旋律の物語】主題は4度上がる「一歩踏み出す」動き（A4→D5）から始まり、2回目は A5 まで伸びる。B は2拍の音型を G5→A5→B♭5→D6 と登り、
      C で最高音 D6 に着き、最後は F♯5（明るい3度）で救われたように着地する。
    【音色】ベース＝ノコギリ波＋サイン波（フィルターが弾いた瞬間だけ開く）・パッド＝スーパーソウの4声（賛美歌の和音、サイドチェインで呼吸）
      主旋律＝細い矩形波＋ノコギリ波（フィルターのエンベロープ・遅れて揺れる）・細かい音型＝三角波のはじき・声のようなパッド＝ノコギリ波を母音で削る（C で旋律を重ねる）
    【リズム】サイン波のキック（1・3拍、B から 3.5 も、C は4つ打ち）、10ms ずつずらした4つのノイズのクラップ（2・4拍）、閉じたハイハットは8分（B から16分）、開いたハイハットは裏拍
    【空間】主旋律は中央、細かい音型は左右交互、パッドは左右に広く、ハイハットは少し右。リバーブ（2.6秒）とピンポン・ディレイ（付点8分）。キックでパッド・ベース・細かい音型・残響を沈ませる
    """
    p = p or {}
    m = Mix(86, 24)
    m.track('kick', 0.0, 0.0, 0.0, 0.0, p.get('kick', 0.68))
    m.track('clap', 0.0, 0.18, 0.0, 0.0, p.get('clap', 0.8))
    m.track('hat', 0.3, 0.06, 0.0, 0.0, p.get('hat', 0.45))
    m.track('fx', 0.0, 0.3, 0.0, 0.0, p.get('fx', 0.45))
    m.track('bass', 0.0, 0.0, 0.0, p.get('duck_bass', 0.5), p.get('bass', 0.4))
    m.track('pad', 0.0, 0.3, 0.0, p.get('duck_pad', 0.55), p.get('pad', 1.4))
    m.track('pluck', 0.0, 0.22, 0.18, p.get('duck_pluck', 0.35), p.get('pluck', 0.6))
    m.track('lead', 0.0, 0.22, 0.2, 0.12, p.get('lead', 0.27))
    m.track('choir', 0.0, 0.35, 0.0, 0.3, p.get('choir', 0.8))
    org = p.get('organic', False)   # これまでの楽器（make_bgm.py の8章の楽器）を組み合わせる
    if org:
        import make_bgm as OB
        m.track('duduk', -0.1, 0.25, 0.12, 0.1, p.get('duduk', 0.22))
        m.track('chant', 0.0, 0.35, 0.0, 0.25, p.get('chant', 0.5))
        m.track('tdrum', 0.0, 0.1, 0.0, 0.0, p.get('tdrum', 0.45))
        m.track('slap', 0.12, 0.15, 0.0, 0.0, p.get('slap', 0.45))
        m.track('gong', 0.0, 0.25, 0.0, 0.0, p.get('gong', 0.4))
        m.track('horn', 0.0, 0.15, 0.0, 0.3, p.get('horn', 0.35))

    V = {'Dm': ('A3', 'D4', 'F4', 'A4'), 'Bbmaj7': ('Bb3', 'D4', 'F4', 'A4'), 'Bb': ('Bb3', 'D4', 'F4', 'Bb4'), 'F': ('A3', 'C4', 'F4', 'A4'),
         'C': ('G3', 'C4', 'E4', 'G4'), 'Gm': ('G3', 'Bb3', 'D4', 'G4'), 'A': ('A3', 'C#4', 'E4', 'A4'), 'Asus4': ('A3', 'D4', 'E4', 'A4'), 'D': ('A3', 'D4', 'F#4', 'A4')}
    BASS = {'Dm': 'D2', 'Bbmaj7': 'Bb1', 'Bb': 'Bb1', 'F': 'F2', 'C': 'C2', 'Gm': 'G1', 'A': 'A1', 'Asus4': 'A1', 'D': 'D2', 'Dm/F': 'F2', 'F/A': 'A1'}
    plan = (['Dm', 'Bb', 'F', 'C'] + ['Dm', 'Bbmaj7', 'F', 'C', 'Dm', 'Bbmaj7', 'Gm', 'A'] +
            ['Gm', 'Dm/F', 'Bb', 'F/A', 'Gm', 'Bb', 'C', 'Asus4'] + ['Bb', 'C', 'Gm', 'D'])
    for b, c in enumerate(plan):
        st = b * 4; vo = V[c.split('/')[0]]
        sec = 'intro' if b < 4 else 'A' if b < 12 else 'B' if b < 20 else 'C'
        # パッド（賛美歌の4声）。前奏はフィルターが少しずつ開く
        cut = 500 + 300 * b if b < 4 else (1500 if sec == 'A' else 1900 if sec == 'B' else 2400)
        if c == 'Asus4':
            m.add('pad', st, v_pad(vo, 2 * m.beat * 0.98, 1.0, cut)); m.add('pad', st + 2, v_pad(V['A'], 2 * m.beat * 0.98, 1.0, cut))
        else:
            m.add('pad', st, v_pad(vo, 4 * m.beat * 0.98, 1.0, cut))
        # ベース：8分で刻む（前奏の頭2小節は全音符）
        bn = hz(BASS[c])
        if b < 2:
            m.add('bass', st, v_bass(bn, 4 * m.beat * 0.95, 0.8))
        else:
            for q in range(8):
                f = bn * (2 if q in (3, 7) and sec != 'intro' else 1)
                m.add('bass', st + q * 0.5, v_bass(f, 0.45 * m.beat, 0.9 if q % 2 == 0 else 0.7))
        # 細かい音型（A から）：和音の音を16分で上下、左右交互
        if b < 4:   # 前奏：声のようなパッドが和音を唱え、細かい音型が暗く始まる
            if org:   # 修行僧が低く和音をハミングで唱える
                for j, nn in enumerate(vo): m.add('chant', st, OB.monk_chant(hz(nn) / 2, 4 * m.beat * 0.98, 0.6 if j == 0 else 0.5, 'o', 4, 0.3 if j == 0 else 0.0), pan=(-0.3, -0.1, 0.1, 0.3)[j])
            else:
                for nn in vo[1:]: m.add('choir', st, v_choir(hz(nn), 4 * m.beat * 0.98, 0.75))
            tones = [hz(x) * 2 for x in vo]
            for i, k in enumerate([0, 1, 2, 3, 2, 1, 2, 3]):
                m.add('pluck', st + i * 0.5, v_pluck(tones[k], 0.6 + 0.15 * b, p.get('bright', 1.0)), pan=-0.45 if i % 2 == 0 else 0.45)
        if b >= 4:
            tones = [hz(x) * 2 for x in vo]
            order = [0, 1, 2, 3, 2, 1, 2, 3] * 2
            for i, k in enumerate(order):
                m.add('pluck', st + i * 0.25, v_pluck(tones[k], 1.0 if i % 4 == 0 else 0.7, p.get('bright', 1.0)), pan=-0.45 if i % 2 == 0 else 0.45)
        # リズム
        if b >= 2:
            kq = [0, 2] + ([2.75] if sec == 'A' else []) + ([2.75, 3.5] if sec == 'B' else []) + ([1, 3] if sec == 'C' else [])
            for q in kq: m.kick('kick', st + q, d_kick(1.0 if q in (0, 2) else 0.7))
            if org:   # 大太鼓がキックの頭に重なり、胸を叩く音がクラップに重なる
                for q in ((0, 2) if sec == 'C' else (0,)): m.add('tdrum', st + q, OB.temple_drum(1.0 if q == 0 else 0.8))
                if b >= 4:
                    for q in (1, 3): m.add('slap', st + q, OB.body_slap(1.0))
                    if sec == 'C': m.add('slap', st + 3.5, OB.body_slap(0.6))
            if b >= 4:
                for q in (1, 3): m.add('clap', st + q, d_clap(1.0))
            step = 0.25 if sec in ('B', 'C') else 0.5
            for i in range(int(4 / step)):
                q = i * step
                hp_ = 0.4 if i % 2 else -0.15   # 左右に少し振り分ける
                if q % 1 == 0.5 and sec != 'intro': m.add('hat', st + q, d_hat(0.7, True), pan=0.45)
                else: m.add('hat', st + q, d_hat(1.0 if q % 1 == 0.5 else 0.55), pan=hp_)
        if b in (4, 12, 20):
            m.add('fx', st, d_crash(0.6 if org else 1.0))
            if org:   # 場面の頭：大銅鑼と、ベースの下で大ラッパ
                m.add('gong', st, OB.gong(1.0)); m.add('horn', st, OB.dungchen(hz(BASS[c]), 7.8 * m.beat, 1.0))
        if b == 19: m.add('fx', st, d_riser(4 * m.beat, 1.0))
        if b == 11:
            for i, f in enumerate((110, 98, 82, 73)): m.add('kick', st + 3 + i * 0.25, d_tom(f, 0.7))
    # 主旋律（物語）
    A1 = [(0, 'A4', 1), (1, 'D5', 1), (2, 'E5', 1), (3, 'F5', 1), (4, 'F5', 1.5), (5.5, 'E5', 0.5), (6, 'D5', 2), (8, 'C5', 1), (9, 'D5', 0.5), (9.5, 'C5', 0.5), (10, 'A4', 2), (12, 'G4', 1), (13, 'A4', 1), (14, 'C5', 2)]
    A2 = [(16, 'A4', 1), (17, 'D5', 1), (18, 'F5', 1), (19, 'A5', 1), (20, 'A5', 1.5), (21.5, 'G5', 0.5), (22, 'F5', 2), (24, 'G5', 1), (25, 'F5', 1), (26, 'E5', 1), (27, 'D5', 1), (28, 'C#5', 2), (30, 'E5', 2)]
    B = [(0, 'D5', 0.5), (0.5, 'G5', 1), (1.5, 'F5', 0.5), (2, 'D5', 2), (4, 'F5', 0.5), (4.5, 'A5', 1), (5.5, 'G5', 0.5), (6, 'F5', 2), (8, 'F5', 0.5), (8.5, 'Bb5', 1), (9.5, 'A5', 0.5), (10, 'F5', 1), (11, 'D5', 1),
         (12, 'E5', 1), (13, 'F5', 1), (14, 'C5', 2), (16, 'D5', 0.5), (16.5, 'G5', 1), (17.5, 'A5', 0.5), (18, 'Bb5', 2), (20, 'Bb5', 0.5), (20.5, 'D6', 1), (21.5, 'C6', 0.5), (22, 'Bb5', 2),
         (24, 'C6', 1), (25, 'Bb5', 1), (26, 'A5', 1), (27, 'G5', 1), (28, 'A5', 2), (30, 'C#6', 2)]
    C = [(0, 'D6', 2), (2, 'C6', 1), (3, 'Bb5', 1), (4, 'C6', 2), (6, 'G5', 1), (7, 'C6', 1), (8, 'Bb5', 2), (10, 'A5', 1), (11, 'G5', 1), (12, 'F#5', 4)]
    for base, mel in ((16, A1 + A2), (48, B), (80, C)):
        for q, nn, l in mel:
            if org:   # A は葦笛だけ（巡礼者の声）、B からシンセの主旋律が加わり、葦笛は1オクターブ下で寄り添う
                m.add('duduk', base + q, OB.duduk(hz(nn) / 2, l * m.beat * 0.95, 1.0 if base == 16 else 0.7))
                if base != 16: m.add('lead', base + q, v_lead(hz(nn), l * m.beat * 0.92, 0.85 if base == 80 else 1.0, p.get('bright', 1.0)))
            else:
                m.add('lead', base + q, v_lead(hz(nn), l * m.beat * 0.92, 0.85 if base == 80 else 1.0, p.get('bright', 1.0)))
    if org:   # C：修行僧の聖歌（4声の和音）で皆が讃える
        for b in range(20, 24):
            vo = V[plan[b]]
            for j, nn in enumerate(vo): m.add('chant', b * 4, OB.monk_chant(hz(nn) / 2, 4 * m.beat * 0.98, 0.55 if j == 0 else 0.45, 'a', 4, 0.3 if j == 0 else 0.0), pan=(-0.35, -0.12, 0.12, 0.35)[j])
    else:
        for q, nn, l in C:   # C：声のようなパッドが1オクターブ下で旋律を重ねる（皆で讃える）
            m.add('choir', 80 + q, v_choir(hz(nn) / 2, l * m.beat * 0.95, 1.0))
    x = m.render(make_ir(2.6), 0.75, p.get('duck_rev', 0.3), p.get('rev_level', 1.8))
    return m, x



@song('lab_ch8_road_mix')
def lab_ch8_road_mix(p=None):
    """巡礼の道（これまでの楽器との組み合わせ）：lab_ch8_road と同じ作曲・ミックスに、8章の楽器（葦笛・修行僧の詠唱・大太鼓・胸を叩く音・大銅鑼・大ラッパ）を重ねる。
    A は葦笛が巡礼者の声として歌い、B からシンセの主旋律が加わり、C は修行僧の聖歌（4声）で皆が讃える"""
    q = dict(organic=True, pad=1.0, hat=0.4, bright=0.65, lead=0.22, pluck=0.5); q.update(p or {})   # シンセの高い音を抑える（2026-11-10 開発者「シンセの高い音が少し目立つ」）
    return lab_ch8_road(q)



@song('bgm_battle_ch8_road')
def bgm_battle_ch8_road(p=None):
    """巡礼の道（8章ステージ1〜3 砂の関門・乾いた峡谷・巡礼の道）：新しい作り方の試し lab_ch8_road_mix をそのまま完成版にした（2026-11-10 開発者「すごくいい感じ」）。
    ニの短調・86bpm・24小節。設計は lab_ch8_road の docstring。シンセ（ベース・スーパーソウのパッド・細かい音型・主旋律）に8章の楽器（葦笛・修行僧の詠唱・大太鼓・胸を叩く音・大銅鑼・大ラッパ）を重ねた"""
    return lab_ch8_road_mix(p)


# ━━━━━━━━━━ 12章の音のイメージ（2026-11-10。音の設計表は docs/AUDIO_PLAN.md「12章の音の設計表」）━━━━━━━━━━
CHQ = {'5': (0, 7), '': (0, 4, 7), 'm': (0, 3, 7), '7': (0, 4, 7, 10), 'maj7': (0, 4, 7, 11), 'm7': (0, 3, 7, 10), 'sus4': (0, 5, 7), 'sus2': (0, 2, 7),
       'dim': (0, 3, 6), 'aug': (0, 4, 8), 'add9': (0, 4, 7, 14), 'm9': (0, 3, 7, 10, 14), 'm7b5': (0, 3, 6, 10), 'madd9': (0, 3, 7, 14), '7b9': (0, 4, 7, 10, 13)}


def chord(name, octave=3):
    """'Dm' → 和音の各音の周波数（根音は octave）。'F#m7b5'・'Bbmaj7' なども"""
    i = 1
    while i < len(name) and name[i] in '#b': i += 1
    r = hz(name[:i] + str(octave))
    return [r * 2 ** (k / 12) for k in CHQ[name[i:]]]


def v_padf(freqs, dur, vel=1.0, cutoff=1600, wave='saw', att=0.45):
    """パッド：saw＝スーパーソウ（明るく厚い）・tri＝三角波の重なり（柔らかい）・sq＝矩形波の重なり（うつろ）"""
    n = int((dur + 0.8) * SR); t = np.arange(n) / SR
    L = np.zeros(n); R = np.zeros(n)
    for f in freqs:
        if wave == 'saw':
            l, r = supersaw(f, n, 7, 0.2, 0.9)
        else:
            l = np.zeros(n); r = np.zeros(n)
            for k, o in enumerate((-0.006, 0.0, 0.006)):
                x = tri(f * (1 + o), n) if wave == 'tri' else square(f * (1 + o), n, 0.5)
                p = (k - 1) * 0.8; l += x * np.sqrt((1 - p) / 2); r += x * np.sqrt((1 + p) / 2)
        L += l; R += r
    cut = cutoff * (1 + 0.2 * np.sin(2 * np.pi * 0.15 * t + rng.uniform(0, 6.3))) * (0.6 + 0.4 * np.clip(t / 0.8, 0, 1))
    env = adsr(n, att, 1.0, 0.85, 0.7, dur) * vel / len(freqs) * (1.0 if wave == 'saw' else 0.5)
    return hp(lowpass(L, cut, 0.6) * env, 150), hp(lowpass(R, cut, 0.6) * env, 150)   # パッドの低い所は切る（ベースと濁らず、低音を中央に保つ）


def v_lead2(f, dur, vel=1.0, kind='sqsaw', bright=1.0):
    """主旋律：sqsaw＝細い矩形波＋ノコギリ波・tri＝三角波（柔らかい笛のよう）・saw＝ノコギリ波3本（金管のよう）"""
    if kind == 'sqsaw': return v_lead(f, dur, vel, bright)
    n = int((dur + 0.3) * SR); t = np.arange(n) / SR
    vib = 1 + 0.005 * np.sin(2 * np.pi * 5.0 * t) * np.clip((t - 0.25) / 0.3, 0, 1)
    if kind == 'tri':
        x = tri(f * vib, n) * 0.8 + square(f * vib, n, 0.5) * 0.15
        x = tame(lowpass(x, (1800 + 1200 * np.exp(-t / 0.1)) * bright, 0.8), 4)
        return x * adsr(n, 0.03, 0.3, 0.85, 0.2, dur) * vel
    x = sum(saw(f * vib * (1 + o), n) for o in (-0.004, 0, 0.004)) / 3
    x = tame(lowpass(x, (700 + 2200 * np.clip(t / 0.08, 0, 1) * np.exp(-t / 0.4) + 600) * bright, 0.9), 4)
    return x * adsr(n, 0.04, 0.3, 0.8, 0.2, dur) * vel


def v_bass2(f, dur, vel=1.0, kind='saw'):
    if kind == 'saw': return v_bass(f, dur, vel)
    n = int((dur + 0.15) * SR); t = np.arange(n) / SR
    x = lowpass(square(f, n, 0.5) * 0.6, 160 + 700 * np.exp(-t / 0.06), 1.0) + np.sin(2 * np.pi * f * t) * 0.55
    return x * adsr(n, 0.005, 0.2, 0.8, 0.08, dur) * vel


# ── 9〜12章の「その章を代表する音」の試作（まだ専用の楽器が無いので、シンセで作る）──
def p_dragon_horn(f, dur, vel=1.0):
    """竜の角笛（9章）：ノコギリ波を3本とその1オクターブ下を重ね、下からゆっくり音程が上がって、フィルターがふくらむ。巨大な生き物の息"""
    n = int((dur + 0.4) * SR); t = np.arange(n) / SR
    bend = 2 ** (-60 / 1200 * np.exp(-t / 0.25))
    x = sum(saw(f * bend * (1 + o), n) for o in (-0.005, 0, 0.005)) / 3 + saw(f / 2 * bend, n) * 0.5
    x *= 1 + 0.08 * np.sin(2 * np.pi * 23 * t)   # 喉の唸り
    x = tame(lowpass(x, 300 + 1500 * np.clip(t / 0.8, 0, 1), 1.2), 6)
    return x * adsr(n, 0.25, 0.8, 0.85, 0.4, dur) * vel


def p_glass(f, vel=1.0):
    """ガラスの鈴（10章）：三角波の澄んだ音に、少しずれた高い音を重ね、ゆっくり揺れながら長く残る（人工の精霊の冷たさ）"""
    n = int(2.2 * SR); t = np.arange(n) / SR
    vib = 1 + 0.003 * np.sin(2 * np.pi * 6.5 * t)
    x = tri(f * vib, n) + tri(f * 2.01 * vib, n) * 0.35 + tri(f * 3.03, n) * 0.12
    x = tame(lowpass(x, 3500, 0.7), 8)
    return x * np.exp(-t / 0.8) * np.clip(t / 0.01, 0, 1) * vel


def p_ghost(f, dur, vel=1.0):
    """亡霊の合唱（11章）：母音「ウ」で削ったノコギリ波が、ゆっくり大きく揺れて、遠くから近づくように"""
    l, r = v_choir(f, dur, 1.0)
    n = len(l); t = np.arange(n) / SR
    g = (0.6 + 0.4 * np.sin(2 * np.pi * 0.35 * t)) * vel
    return lowpass(l, 1400) * g, lowpass(r, 1400) * g


def p_rust_bell(f, vel=1.0):
    """錆びた鐘（11章）：三角波の、ずれた倍音（2.4・3.7・5.1倍）が濁って長く残る、戦場に残った鐘"""
    n = int(3.0 * SR); t = np.arange(n) / SR
    x = tri(f, n) + tri(f * 2.4, n) * 0.5 * np.exp(-t / 0.6) + tri(f * 3.7, n) * 0.3 * np.exp(-t / 0.4) + tri(f * 5.1, n) * 0.15 * np.exp(-t / 0.25)
    x[:int(0.01 * SR)] += lp(noise(int(0.01 * SR)), 1500) * 0.5
    return tame(lowpass(x, 2800), 8) * np.exp(-t / 1.2) * vel


def p_wind_flute(f, dur, vel=1.0):
    """風の笛（12章）：三角波に息のノイズを多めに混ぜ、空を渡る風のように揺れる"""
    n = int((dur + 0.3) * SR); t = np.arange(n) / SR
    vib = 1 + 0.006 * np.sin(2 * np.pi * 5.5 * t) * np.clip((t - 0.2) / 0.3, 0, 1)
    x = tri(f * vib, n) * 0.8 + bp(noise(n), f * 0.8, min(f * 3, 9000)) * 0.25
    x = tame(lowpass(x, 3200), 6)
    return x * adsr(n, 0.06, 0.2, 0.9, 0.25, dur) * vel


def image(bpm, beats, prog, mel, cfg, extra=None):
    """章のイメージの曲を組み立てる共通の手順。cfg で音色・リズム・空間を、extra でその章の楽器を足す"""
    g = cfg.get
    m = Mix(bpm, len(prog), beats)
    m.track('kick', 0.0, 0.0, 0.0, 0.0, g('kick', 0.6))
    m.track('clap', 0.0, 0.18, 0.0, 0.0, g('clap', 0.6))
    m.track('hat', 0.3, 0.06, 0.0, 0.0, g('hat', 0.25))   # ハイハットは控えめ（軽くポップに聞こえないように）
    m.track('fx', 0.0, 0.3, 0.0, 0.0, g('fx', 0.4))
    m.track('bass', 0.0, 0.0, 0.0, g('duck_bass', 0.5), g('bass', 0.38))
    m.track('pad', 0.0, 0.3, 0.0, g('duck_pad', 0.5), g('pad', 1.0))
    m.track('pluck', 0.0, 0.22, 0.18, 0.35, g('pluck', 0.45))
    m.track('lead', 0.0, 0.22, g('lead_dly', 0.18), 0.12, g('lead', 0.22))
    m.track('org1', g('org1_pan', -0.15), g('org_rev', 0.25), 0.08, 0.1, g('org1', 0.4))
    m.track('org2', g('org2_pan', 0.2), g('org_rev', 0.25), 0.0, 0.2, g('org2', 0.4))
    m.track('orgd', 0.0, 0.12, 0.0, 0.0, g('orgd', 0.4))
    for b, cn in enumerate(prog):
        st = b * beats; cf = chord(cn, g('pad_oct', 3))
        m.add('pad', st, v_padf(cf, beats * m.beat * 0.98, 1.0, g('padcut', 1600), g('padwave', 'saw'), g('padatt', 0.45)))
        root = chord(cn, g('bass_oct', 2))[0]
        for q, l, mult in g('bass_pat', [(0, 1.8, 1), (2, 1.8, 1)]):
            m.add('bass', st + q, v_bass2(root * mult, l * m.beat, 0.9, g('basswave', 'saw')))
        arp = g('arp')
        if arp:
            step, order, octv = arp
            tones = [f * octv for f in cf]
            for i in range(int(beats / step)):
                m.add('pluck', st + i * step, v_pluck(tones[order[i % len(order)] % len(tones)], 1.0 if i % 4 == 0 else 0.7, g('bright', 0.8)), pan=-0.45 if i % 2 == 0 else 0.45)
        for q in g('kicks', [0, 2]): m.kick('kick', st + q, d_kick(1.0))
        for q in g('claps', [1, 3]): m.add('clap', st + q, d_clap(1.0))
        hs = g('hat_step', 0.5)
        if hs:
            for i in range(int(beats / hs)):
                q = i * hs
                if q in g('hat_open', ()): m.add('hat', st + q, d_hat(0.7, True), pan=0.45)
                else: m.add('hat', st + q, d_hat(1.0 if i % 2 else 0.55), pan=0.4 if i % 2 else -0.15)
        if b == 0 or b in g('crash_bars', ()): m.add('fx', st, d_crash(0.6))
        if extra: extra(m, b, st, cf, cn)
    for q, nn, l in mel:
        m.add('lead', q, v_lead2(hz(nn), l * m.beat * 0.92, 1.0, g('leadwave', 'sqsaw'), g('bright', 0.8)))
        if g('double'): g('double')(m, q, hz(nn), l)
    rev = g('rev', (2.4, 6000))
    if g('nofold'): m.length = m.n / SR   # 残響の尾を頭へ重ねずに返す（別の部分とつなぐ時。_join_parts）
    x = m.render(make_ir(rev[0], 0.02, rev[1]), g('dly_beats', 0.75 if beats % 3 else 1.5), 0.3, g('rev_level', 1.6))
    return m, x


@song('img_ch1')
def img_ch1(p=None):
    """1章「旅立ちの荒野」：ホの短調・112・4拍子。全部の章をシリアスに（2026-11-10 開発者）。i–VI–III–VII ／ i–VI–iv–V（長調の V＝B で緊張して戻る）。旋律は4度上がる「旅立ち」の動き（B4→E5）
    音色：三角波の柔らかい主旋律・三角波のパッド。1章の楽器：竪琴（分散和音）・笛（旋律を重ねる）・手太鼓。空間：広い野原の中くらいの響き（1.6秒）"""
    import make_bgm as OB
    prog = ['Em', 'C', 'G', 'D', 'Em', 'C', 'Am', 'B']
    mel = [(0, 'B4', 1), (1, 'E5', 1.5), (2.5, 'F#5', 0.5), (3, 'G5', 1), (4, 'G5', 1), (5, 'E5', 1), (6, 'C5', 2), (8, 'B4', 1), (9, 'D5', 1), (10, 'G5', 1.5), (11.5, 'F#5', 0.5),
           (12, 'F#5', 2), (14, 'D5', 1), (15, 'A4', 1), (16, 'B4', 1), (17, 'E5', 1.5), (18.5, 'F#5', 0.5), (19, 'G5', 1), (20, 'A5', 1), (21, 'G5', 1), (22, 'E5', 2),
           (24, 'C5', 1), (25, 'E5', 1), (26, 'A5', 1), (27, 'G5', 1), (28, 'F#5', 2), (30, 'D#5', 2)]

    def extra(m, b, st, cf, cn):
        for i in range(8): m.add('org2', st + i * 0.5, OB.harp(cf[(0, 1, 2, 1)[i % 4]] * 2, 0.9 * m.beat, 0.5 if i % 2 == 0 else 0.35), pan=0.35 if i % 2 else -0.35)
        for q in (0.5, 1.5, 2.5, 3.5): m.add('orgd', st + q, OB.hand_drum(0.5, False), pan=0.2)

    def double(m, q, f, l): m.add('org1', q, OB.flute(f, l * m.beat * 0.92, 0.5))
    cfg = dict(padwave='tri', padcut=1800, leadwave='tri', lead=0.18, bright=0.8, kicks=[0, 2], claps=[1, 3], hat_step=0.5, rev=(1.6, 6000), double=double, org1=0.45, org2=0.5, orgd=0.5, hat=0.22)
    cfg.update(p or {})
    return image(112, 4, prog, mel, cfg, extra)


@song('img_ch2')
def img_ch2(p=None):
    """2章「葉擦れの秘儀」：嬰ヘのドリア（レ♯の神秘的な色）・6拍子（8分＝216）。i–IV（ドリアの長調の IV）–i–IV ／ VI–VII–v–V（長調の V＝C♯ で緊張）。森の奥の、近寄りがたい神秘
    音色：三角波のパッドとはじき、長いディレイ。2章の楽器：ダルシマー（旋律を重ねる）・リュート（分散和音）・エルフの声（和音）・木の実の鳴子。空間：長い響き（3秒）"""
    import make_bgm as OB
    prog = ['F#m', 'B', 'F#m', 'B', 'D', 'E', 'C#m', 'C#'] * 2
    mel = [(0, 'C#5', 2), (2, 'A4', 1), (3, 'B4', 2), (5, 'C#5', 1), (6, 'D#5', 3), (9, 'B4', 3), (12, 'C#5', 2), (14, 'F#5', 1), (15, 'E5', 2), (17, 'C#5', 1), (18, 'D#5', 3), (21, 'F#5', 3),
           (24, 'F#5', 2), (26, 'A5', 1), (27, 'F#5', 2), (29, 'D5', 1), (30, 'E5', 3), (33, 'B4', 3), (36, 'C#5', 2), (38, 'E5', 1), (39, 'G#5', 3), (42, 'E#5', 3), (45, 'G#5', 3)]
    mel = mel + [(48 + q, nn, l) for q, nn, l in mel]

    def extra(m, b, st, cf, cn):
        for i in range(6): m.add('org2', st + i, OB.lute(cf[(0, 1, 2, 1, 2, 1)[i]] * 2, 0.4 if i in (0, 3) else 0.28), pan=0.35 if i % 2 else -0.3)
        if b % 2 == 0:
            for j, f in enumerate(cf): m.add('pad', st, OB.choir(f * 2, 11.6 * m.beat, 0.18, 'o'), pan=(-0.3, 0.0, 0.3)[j % 3])
        for q in (1, 2, 4, 5): m.add('orgd', st + q, OB.shaker(0.2), pan=0.3)

    def double(m, q, f, l):
        m.add('org1', q, OB.dulcimer(f, 0.4))
    cfg = dict(padwave='tri', padcut=2000, leadwave='tri', lead=0.2, bright=0.8, kicks=[0, 3], claps=[], hat_step=1, rev=(3.0, 7000), dly_beats=1.5,
               bass_pat=[(0, 2.8, 1), (3, 2.8, 1)], double=double, org1=0.6, org2=0.5, orgd=0.35, kick=0.5, pad=0.6, hat=0.22)
    cfg.update(p or {})
    return image(216, 6, prog, mel, cfg, extra)


@song('img_ch3')
def img_ch3(p=None):
    """3章「鉄と炉の行進」：ニの短調（エオリア）・100・4拍子の行進。i–i–VI–VII ／ i–iv–V。旋律は低く、4度と5度の力強い跳躍
    音色：ノコギリ波3本の金管のような主旋律・矩形波のうなるベース。3章の楽器：金床（2・4拍）・戦太鼓（1拍目）・ドワーフの男声合唱（和音）・金管の角笛（旋律を重ねる）。空間：暗い坑道の響き（2.4秒・高い音を早く吸う）"""
    import make_bgm as OB
    prog = ['Dm', 'Dm', 'Bb', 'C', 'Dm', 'Gm', 'A', 'A']
    mel = [(0, 'D4', 1.5), (1.5, 'D4', 0.5), (2, 'A4', 2), (4, 'G4', 1), (5, 'F4', 1), (6, 'E4', 1), (7, 'D4', 1), (8, 'F4', 1.5), (9.5, 'F4', 0.5), (10, 'Bb4', 2), (12, 'A4', 1), (13, 'G4', 1), (14, 'C5', 2),
           (16, 'D5', 1.5), (17.5, 'C5', 0.5), (18, 'A4', 2), (20, 'Bb4', 1), (21, 'A4', 1), (22, 'G4', 2), (24, 'A4', 1), (25, 'C#5', 1), (26, 'E5', 2), (28, 'D5', 2), (30, 'C#5', 2)]

    def extra(m, b, st, cf, cn):
        m.add('orgd', st, OB.war_drum(0.9))
        for q in (1, 3): m.add('orgd', st + q, OB.forge(0.5), pan=0.3)
        for j, f in enumerate(cf): m.add('org2', st, OB.dwarf_choir(f, 3.9 * m.beat, 0.3, 'o'), pan=(-0.3, 0.0, 0.3)[j % 3])

    def double(m, q, f, l): m.add('org1', q, OB.brass(f / 2, l * m.beat * 0.92, 0.35))
    cfg = dict(padwave='saw', padcut=1100, leadwave='saw', lead=0.2, bright=0.8, basswave='sq', bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)],
               kicks=[0, 2], claps=[1, 3], hat_step=0.5, rev=(2.4, 3500), double=double, org1=0.4, org2=0.4, orgd=0.5, pad=0.8)
    cfg.update(p or {})
    return image(100, 4, prog, mel, cfg, extra)


@song('img_ch4')
def img_ch4(p=None):
    """4章「蒸気と雪の歯車」：ロの短調・132・4拍子。機械のように休まない16分。i–VI–III–VII ／ i–VI–iv–V。旋律は短い音型を、歯車のように少しずつずらす
    音色：矩形波の16分のはじき（歯車）・細い矩形波の主旋律。4章の楽器：チェレスタ（旋律を高く重ねる）・フィドル（長い音）・ピストン（裏の16分）。空間：冷たく明るい響き（1.8秒）"""
    import make_bgm as OB
    prog = ['Bm', 'G', 'D', 'A', 'Bm', 'G', 'Em', 'F#']
    m1 = [(0, 'F#5', 1), (1, 'B5', 1), (2, 'A5', 0.5), (2.5, 'F#5', 0.5), (3, 'D5', 1), (4, 'E5', 1), (5, 'D5', 0.5), (5.5, 'B4', 0.5), (6, 'D5', 2),
          (8, 'F#5', 1), (9, 'A5', 1), (10, 'G5', 0.5), (10.5, 'F#5', 0.5), (11, 'E5', 1), (12, 'C#5', 2), (14, 'E5', 2)]
    mel = m1 + [(16 + q, nn, l) for q, nn, l in m1[:5]] + [(20, 'G5', 1), (21, 'F#5', 0.5), (21.5, 'E5', 0.5), (22, 'D5', 2), (24, 'E5', 1), (25, 'G5', 1), (26, 'B5', 1), (27, 'A5', 1), (28, 'A#5', 2), (30, 'C#6', 2)]

    def extra(m, b, st, cf, cn):
        for q in (0.25, 0.75, 1.25, 1.75, 2.25, 2.75, 3.25, 3.75): m.add('orgd', st + q, OB.piston(0.5), pan=-0.3)
        m.add('org2', st, OB.fiddle(cf[2] * 2, 3.9 * m.beat, 0.3), pan=0.3)

    def double(m, q, f, l): m.add('org1', q, OB.celesta(f * 2, 0.35))
    cfg = dict(padwave='sq', padcut=1800, leadwave='sqsaw', lead=0.18, bright=0.75, arp=(0.25, [0, 1, 2, 1, 2, 0, 1, 2], 2), basswave='sq',
               bass_pat=[(q * 0.5, 0.4, 1 if q % 2 == 0 else 2) for q in range(8)], kicks=[0, 1.5, 2, 3.5], claps=[1, 3], hat_step=0.25,
               rev=(1.8, 9000), double=double, org1=0.4, org2=0.4, orgd=0.4, pluck=0.4)
    cfg.update(p or {})
    return image(132, 4, prog, mel, cfg, extra)


@song('img_ch5')
def img_ch5(p=None):
    """5章「白き王国の誇り」：ト短調・3拍子（120）。気高いが悲壮（英雄を送り出し、凱旋を願う国を、敵の側から見る）。i–VI–III–VII ／ i–VI–iv–V（長調の D）／ VI–iv–V–i。旋律はファンファーレの4度・5度を短調で
    音色：スーパーソウの弦の合奏のようなパッド・ノコギリ波の金管のような主旋律。5章の楽器：トランペット（旋律を重ねる）・トロンボーン（低音を長く）・ティンパニ（1拍目と3拍目の打ち込み）。空間：大きな広間（2.4秒）"""
    import make_bgm as OB
    prog = ['Gm', 'Eb', 'Bb', 'F', 'Gm', 'Eb', 'Cm', 'D', 'Eb', 'Cm', 'D', 'Gm']
    mel = [(0, 'D4', 1), (1, 'G4', 1), (2, 'Bb4', 1), (3, 'Bb4', 2), (5, 'G4', 1), (6, 'F4', 1), (7, 'Bb4', 1), (8, 'D5', 1), (9, 'C5', 2), (11, 'A4', 1),
           (12, 'Bb4', 1), (13, 'D5', 1), (14, 'G5', 1), (15, 'G5', 2), (17, 'Eb5', 1), (18, 'C5', 1), (19, 'Eb5', 1), (20, 'G5', 1), (21, 'F#5', 2), (23, 'D5', 1),
           (24, 'Eb5', 1), (25, 'G5', 1), (26, 'Bb5', 1), (27, 'G5', 2), (29, 'Eb5', 1), (30, 'F#5', 2), (32, 'A5', 1), (33, 'G5', 3)]

    def extra(m, b, st, cf, cn):
        m.add('orgd', st, OB.timpani(cf[0], 0.6)); m.add('orgd', st + 2, OB.timpani(cf[0], 0.35))
        m.add('org2', st, OB.trombone(cf[0], 2.9 * m.beat, 0.3), pan=-0.25)

    def double(m, q, f, l): m.add('org1', q, OB.trumpet(f, l * m.beat * 0.92, 0.3))
    cfg = dict(padwave='saw', padcut=1700, leadwave='saw', lead=0.22, bright=0.8, bass_pat=[(0, 2.8, 1)], kicks=[0], claps=[], hat_step=0,
               rev=(2.4, 6500), double=double, org1=0.5, org2=0.4, orgd=0.5, crash_bars=(8,), bass=0.26)
    cfg.update(p or {})
    return image(120, 3, prog, mel, cfg, extra)


@song('img_ch6')
def img_ch6(p=None):
    """6章「金貨の港」：ホのフリギア・ドミナント（ファとソ♯の交易の国の色）・144・4拍子。跳ねずに、金がすべての国の油断ならない緊張（2026-11-10 シリアスに）。I–♭II–I–iv ／ iv–iv–♭VI–I
    音色：短くはじくノコギリ波（細かい音型）・跳ねる矩形波のベース。6章の楽器：マンドリン（旋律を重ねる）・アコーディオン（裏拍の和音）・ダルブッカ・金貨。空間：短く明るい響き（1秒）"""
    import make_bgm as OB
    prog = ['E', 'F', 'E', 'Dm', 'Am', 'Dm', 'F', 'E'] * 2
    mel = [(0, 'E5', 0.5), (0.5, 'F5', 0.5), (1, 'G#5', 1), (2, 'A5', 0.5), (2.5, 'G#5', 0.5), (3, 'F5', 1), (4, 'F5', 1), (5, 'A5', 1), (6, 'G#5', 0.5), (6.5, 'F5', 0.5), (7, 'E5', 1),
           (8, 'B5', 1), (9, 'A5', 0.5), (9.5, 'G#5', 0.5), (10, 'F5', 1), (11, 'E5', 1), (12, 'D5', 1), (13, 'F5', 1), (14, 'E5', 2),
           (16, 'A5', 0.5), (16.5, 'B5', 0.5), (17, 'C6', 1), (18, 'B5', 0.5), (18.5, 'A5', 0.5), (19, 'G#5', 1), (20, 'F5', 1), (21, 'A5', 1), (22, 'D6', 2),
           (24, 'C6', 1), (25, 'A5', 0.5), (25.5, 'F5', 0.5), (26, 'G#5', 1), (27, 'A5', 1), (28, 'G#5', 1), (29, 'F5', 1), (30, 'E5', 2)]
    mel = mel + [(32 + q, nn, l) for q, nn, l in mel]

    def extra(m, b, st, cf, cn):
        for q in (0.5, 1.5, 2.5, 3.5):
            for f in cf: m.add('org2', st + q, OB.accordion(f * 2, 0.35 * m.beat, 0.14), pan=0.3)
        for q, k in ((0, 'doum'), (0.75, 'ka'), (1, 'tek'), (2, 'doum'), (2.5, 'ka'), (3, 'tek'), (3.5, 'ka')): m.add('orgd', st + q, OB.darbuka(k, 0.5 if k == 'doum' else 0.3), pan=-0.15)
        if b % 2 == 1: m.add('orgd', st + 3.5, OB.coins(0.2), pan=0.4)

    def double(m, q, f, l): m.add('org1', q, OB.mandolin(f, 0.4))
    cfg = dict(padwave='saw', leadwave='sqsaw', lead=0.12, bright=0.75, arp=(0.5, [0, 2, 1, 2], 2), basswave='sq',
               bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], kicks=[0, 2], claps=[1, 3], hat_step=0.5,
               rev=(1.2, 7000), double=double, org1=1.1, org2=1.3, orgd=0.45, pad=0.7, padcut=1200, hat=0.22, bass=0.26)
    cfg.update(p or {})
    return image(144, 4, prog, mel, cfg, extra)


@song('img_ch7')
def img_ch7(p=None):
    """7章「流刑の島の呼び声」：ホの短い五音・12拍の刻み（12/8・8分＝324）。i–i–VI–VII。旋律は五音の呼びかけと答え
    音色：暗く共鳴するノコギリ波のパッド。7章の楽器：割れ目太鼓（3と2が重なる決まった刻み）・木琴（旋律を重ねる）・唸る木の筒・足踏み。空間：乾いた外の短い響き（1.2秒）"""
    import make_bgm as OB
    prog = ['Em', 'Em', 'C', 'D', 'Em', 'Em', 'C', 'D']
    m1 = [(0, 'E5', 3), (3, 'G5', 2), (5, 'A5', 1), (6, 'B5', 3), (9, 'A5', 3), (12, 'G5', 3), (15, 'E5', 3), (18, 'D5', 6),
          (24, 'E5', 2), (26, 'G5', 1), (27, 'A5', 3), (30, 'C6', 3), (33, 'B5', 3), (36, 'A5', 3), (39, 'G5', 3), (42, 'F#5', 3), (45, 'D5', 3)]
    mel = m1 + [(48 + q, nn, l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        for q in BELL12_: m.add('orgd', st + q, OB.logdrum(cf[0] * 2 * (1.5 if q in (4, 9) else 1), 0.5), pan=-0.3)
        for q in (0, 6): m.add('orgd', st + q, OB.stomp(0.5))
        if b % 4 == 0: m.add('org2', st, OB.didgeridoo(cf[0], 47.6 * m.beat, 0.35, 1.4), pan=0.0)

    def double(m, q, f, l):
        for r in range(max(1, int(l // 3))): m.add('org1', q + r * 3, OB.balafon(f, 0.5 if r == 0 else 0.35))
    cfg = dict(padwave='saw', padcut=900, leadwave='saw', lead=0.14, bright=0.7, bass_pat=[(0, 5.5, 1), (6, 5.5, 1)], kicks=[0, 6], claps=[3, 9], hat_step=2,
               rev=(1.2, 5000), dly_beats=3, double=double, org1=0.45, org2=0.4, orgd=0.45, pad=0.8)
    cfg.update(p or {})
    return image(324, 12, prog, mel, cfg, extra)


BELL12_ = (0, 2, 4, 5, 7, 9, 11)


@song('img_ch9')
def img_ch9(p=None):
    """9章「竜の大地」：ハの短調・70・4拍子（半分の速さの重さ）。i–♭VI–♭III–♭VII ／ i–♭VI–iv–V。旋律は1オクターブの大きな跳躍（巨大さ）
    音色：とても低いノコギリ波の重なり・巨大な低音。代表の音（試作）：竜の角笛（旋律を1オクターブ下で）。空間：果てしなく広い響き（4秒）"""
    prog = ['Cm', 'Ab', 'Eb', 'Bb', 'Cm', 'Ab', 'Fm', 'G']
    mel = [(0, 'G4', 2), (2, 'C5', 1), (3, 'G5', 1), (4, 'Ab5', 2), (6, 'G5', 1), (7, 'Eb5', 1), (8, 'Bb5', 2), (10, 'G5', 2), (12, 'F5', 2), (14, 'D5', 2),
           (16, 'C5', 1), (17, 'Eb5', 1), (18, 'G5', 1), (19, 'C6', 1), (20, 'C6', 2), (22, 'Bb5', 1), (23, 'Ab5', 1), (24, 'Ab5', 2), (26, 'F5', 1), (27, 'Ab5', 1), (28, 'G5', 4)]

    def extra(m, b, st, cf, cn):
        m.add('orgd', st, d_tom(55, 0.9)); m.add('orgd', st + 3.5, d_tom(70, 0.5))
        if b % 2 == 0: m.add('org2', st, p_dragon_horn(cf[0], 7.6 * m.beat, 0.8))

    def double(m, q, f, l): m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.5))
    cfg = dict(padwave='saw', padcut=1300, leadwave='saw', lead=0.2, bright=0.8, bass_pat=[(0, 3.8, 1)], kicks=[0, 2.5], claps=[2], hat_step=0.25,
               rev=(4.0, 5500), double=double, org1=0.35, org2=0.35, orgd=0.45, crash_bars=(4,), rev_level=2.0)
    cfg.update(p or {})
    return image(70, 4, prog, mel, cfg, extra)


@song('img_ch10')
def img_ch10(p=None):
    """10章「人工精霊の森」：嬰ヘの不気味な和音の動き（増4度離れた和音へ飛ぶ）・5拍子（3＋2・116）。全音音階のかけら
    音色：矩形波の揺れるパッド・ガラスの鈴（代表の音の試作）。長いディレイ。空間：不思議な長い響き（3.5秒）"""
    prog = ['F#m', 'G', 'F#m', 'Cm', 'D', 'C', 'F#m', 'C']
    mel = [(0, 'A5', 2), (2, 'G5', 1), (3, 'F#5', 2), (5, 'B5', 2), (7, 'G5', 1), (8, 'D5', 2), (10, 'C#6', 2), (12, 'A5', 1), (13, 'F#5', 2), (15, 'G5', 1), (16, 'Eb5', 2), (18, 'C5', 2),
           (20, 'D5', 2), (22, 'F#5', 1), (23, 'A5', 2), (25, 'G5', 2), (27, 'E5', 1), (28, 'C5', 2), (30, 'C#5', 1), (31, 'F#5', 1), (32, 'A5', 1), (33, 'C6', 2), (35, 'B5', 2), (37, 'G5', 1), (38, 'E5', 2)]

    def extra(m, b, st, cf, cn):
        for q, k in ((0, 2), (1.5, 1), (3, 0), (4, 1)): m.add('org2', st + q, p_glass(cf[k] * 4, 0.5), pan=(-0.5, 0.5, -0.2, 0.3)[int(q) % 4])

    def double(m, q, f, l): pass
    cfg = dict(padwave='sq', padcut=1400, leadwave='tri', bright=0.8, bass_pat=[(0, 2.8, 1), (3, 1.8, 1)], kicks=[0, 3], claps=[2, 4.5], hat_step=0.5,
               rev=(3.5, 6000), lead_dly=0.35, double=double, org2=0.5, orgd=0.4, rev_level=2.0, pad=0.5, lead=0.26)
    cfg.update(p or {})
    return image(116, 5, prog, mel, cfg, extra)


@song('img_ch11')
def img_ch11(p=None):
    """11章「英霊の戦場」：イの短調・ゆっくりした6拍子（8分＝210）。低音が A→G→F→E と下る嘆きの進行（ラメント）で、半終止（E）を何度も。旋律は嘆くように下り、最後は上へ
    音色：矩形波の低い持続・亡霊の合唱と錆びた鐘（代表の音の試作）。空間：暗く大きな響き（3秒・高い音を早く吸う）"""
    prog = ['Am', 'G', 'F', 'E', 'Am', 'G', 'F', 'E', 'Dm', 'Am', 'E', 'E']
    mel = [(0, 'E5', 3), (3, 'C5', 2), (5, 'A4', 1), (6, 'B4', 3), (9, 'D5', 3), (12, 'C5', 3), (15, 'A4', 2), (17, 'F4', 1), (18, 'G#4', 6),
           (24, 'A4', 2), (26, 'C5', 1), (27, 'E5', 3), (30, 'D5', 2), (32, 'B4', 1), (33, 'G5', 3), (36, 'F5', 2), (38, 'E5', 1), (39, 'D5', 2), (41, 'C5', 1), (42, 'B4', 6),
           (48, 'D5', 3), (51, 'F5', 3), (54, 'E5', 3), (57, 'A5', 3), (60, 'G#5', 3), (63, 'B5', 3), (66, 'E5', 6)]

    def extra(m, b, st, cf, cn):
        if b % 2 == 0: m.add('org2', st, p_ghost(cf[0] * 2, 11.6 * m.beat, 1.0))
        if b % 4 == 0: m.add('orgd', st, p_rust_bell(cf[0] * 2, 0.6), pan=0.3)

    def double(m, q, f, l): pass
    cfg = dict(padwave='sq', padcut=900, leadwave='saw', bright=0.7, bass_pat=[(0, 5.5, 1)], kicks=[0], claps=[3], hat_step=3,
               rev=(3.0, 3000), dly_beats=3, double=double, org2=1.1, orgd=0.45, crash_bars=(8,), pad=0.5, lead=0.24)
    cfg.update(p or {})
    return image(210, 6, prog, mel, cfg, extra)


@song('img_ch12')
def img_ch12(p=None):
    """12章「空の果ての聖域」：ニの短調・132・4拍子。最後の決戦の重さ（全部の章をシリアスに、2026-11-10）。i–VI–III–VII ／ i–VI–iv–V ／ VI–V。旋律は1章の「旅立ち」の動き（4度上がる）を高く呼び戻す（最後の章で旅の始まりを思い出す）
    音色：スーパーソウ・高い三角波の16分の分散和音（暗め）。代表の音（試作）：風の笛（旋律を重ねる）。1章の竪琴を呼び戻す。空間：果てしなく広い響き（3.5秒）"""
    import make_bgm as OB
    prog = ['Dm', 'Bb', 'F', 'C', 'Dm', 'Bb', 'Gm', 'A', 'Bb', 'A']
    mel = [(0, 'A4', 1), (1, 'D5', 1.5), (2.5, 'E5', 0.5), (3, 'F5', 1), (4, 'D5', 1), (5, 'F5', 1), (6, 'Bb5', 2), (8, 'A5', 1), (9, 'C6', 1.5), (10.5, 'Bb5', 0.5), (11, 'A5', 1), (12, 'G5', 2), (14, 'E5', 2),
           (16, 'A5', 1), (17, 'D6', 1.5), (18.5, 'E6', 0.5), (19, 'F6', 1), (20, 'D6', 2), (22, 'Bb5', 2), (24, 'Bb5', 1), (25, 'G5', 1), (26, 'D6', 2), (28, 'C#6', 2), (30, 'E6', 2),
           (32, 'D6', 2), (34, 'F6', 2), (36, 'E6', 2), (38, 'C#6', 2)]

    def extra(m, b, st, cf, cn):
        for i in range(8): m.add('org2', st + i * 0.5, OB.harp(cf[(0, 1, 2, 1)[i % 4]] * 4, 0.9 * m.beat, 0.4 if i % 2 == 0 else 0.3), pan=0.4 if i % 2 else -0.4)

    def double(m, q, f, l): m.add('org1', q, p_wind_flute(f, l * m.beat * 0.92, 0.6))
    cfg = dict(padwave='saw', padcut=2000, leadwave='sqsaw', lead=0.16, bright=0.65, arp=(0.25, [0, 1, 2, 1], 4), kicks=[0, 2, 2.75], claps=[1, 3], hat_step=0.25,
               rev=(3.5, 7000), double=double, org1=0.45, org2=0.4, crash_bars=(8,), pluck=0.3, hat=0.2)
    cfg.update(p or {})
    return image(132, 4, prog, mel, cfg, extra)



# ━━━━━━━━━━ 8章ステージ4・6（修練院・鍛冶の修練場）の試作（新しい作り方・組み合わせ・シリアス）：岩山に建つ修行の院、炉と金床の並ぶ修練場。体を鍛えることが信仰 ━━━━━━━━━━
def _ch8_slaps(m, st, beats, vel=1.0):
    import make_bgm as OB
    for q in beats: m.add('orgd', st + q, OB.body_slap(vel), pan=0.1)


@song('sketch_ch8_training_a')
def sketch_ch8_training_a(p=None):
    """A 鍛錬の掟：ト短調・92・4拍子・12小節。休まず刻む8分のベースの上で、胸を叩く音が全部の拍（鍛錬の反復）。
    【進行と感情】i–i–♭VII–♭VI ／ i–i–♭II の代わりに ♭VI（A♭）–V（D）／ iv–i–♭VI–V：容赦ない掟。後半の A♭→D（増4度離れた和音から長調の V）で厳しく張りつめる
    【旋律】低く始まり（G4）、3度ずつ積み上がって G5 に届き、最後は導音の F♯4 に下りて止まる（終わらない修行）
    【音色】矩形波のベース・暗いスーパーソウ・ノコギリ波3本の主旋律（暗め）。8章の楽器：胸を叩く音（全部の拍）・大太鼓（1拍目）・修行僧の詠唱（根音と5度の聖歌）・大ラッパ（2小節ごと）・葦笛（旋律を1オクターブ下で）"""
    import make_bgm as OB
    prog = ['Gm', 'Gm', 'F', 'Eb', 'Gm', 'Gm', 'Ab', 'D', 'Cm', 'Gm', 'Ab', 'D']
    mel = [(0, 'G4', 2), (2, 'Bb4', 1), (3, 'D5', 1), (4, 'D5', 1.5), (5.5, 'C5', 0.5), (6, 'Bb4', 2), (8, 'A4', 1), (9, 'C5', 1), (10, 'F5', 2), (12, 'Eb5', 1.5), (13.5, 'D5', 0.5), (14, 'Bb4', 2),
           (16, 'G4', 1), (17, 'Bb4', 1), (18, 'D5', 1), (19, 'G5', 1), (20, 'F5', 1), (21, 'D5', 1), (22, 'Bb4', 2), (24, 'C5', 1), (25, 'Eb5', 1), (26, 'Ab5', 2), (28, 'F#5', 2), (30, 'A5', 2),
           (32, 'G5', 1.5), (33.5, 'F5', 0.5), (34, 'Eb5', 2), (36, 'D5', 1), (37, 'Bb4', 1), (38, 'G4', 2), (40, 'Ab4', 1), (41, 'C5', 1), (42, 'Eb5', 2), (44, 'D5', 2), (46, 'F#4', 2)]

    def extra(m, b, st, cf, cn):
        _ch8_slaps(m, st, (0, 1, 2, 3), 0.9)
        m.add('orgd', st, OB.temple_drum(1.0))
        for j, f in enumerate((cf[0], cf[2])): m.add('org2', st, OB.monk_chant(f, 3.9 * m.beat, 0.5, 'a', 4, 0.3 if j == 0 else 0.0), pan=(-0.25, 0.25)[j])
        if b % 2 == 0: m.add('org2', st, OB.dungchen(cf[0] / 2, 1.9 * m.beat, 0.6), pan=0.0)

    def double(m, q, f, l): m.add('org1', q, OB.duduk(f / 2, l * m.beat * 0.92, 0.6))
    cfg = dict(padwave='saw', padcut=1700, leadwave='saw', lead=0.28, bright=0.85, basswave='sq', bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)],
               kicks=[0, 2], claps=[], hat_step=0.5, hat=0.2, rev=(2.4, 6500), double=double, org1=0.25, org2=0.45, orgd=0.45, pad=0.8, crash_bars=(8,), bass=0.26, arp=(0.25, [0, 1, 2, 1], 2), pluck=0.4)
    cfg.update(p or {})
    return image(92, 4, prog, mel, cfg, extra)


@song('sketch_ch8_training_b')
def sketch_ch8_training_b(p=None):
    """B 誓いの重み：ハの短調・96・3拍子・12小節。重い物を持ち上げるような、ゆっくり堂々とした3拍子。
    【進行と感情】i–i–♭VI–♭VI ／ iv–iv–V–V ／ i–♭VI–iv–V：一つの和音に2小節ずつ留まる重さ（一回ずつ確かめる鍛錬）。V は長調（G）で、厳しい緊張を毎回残す
    【旋律】葦笛が主役。上がるのは苦しく（G4→C5→E♭5）、下がる所は重い。最後は D5 に留まって次の反復へ
    【音色】三角波の柔らかいパッド・ノコギリ波のベースを長く・ハイハットは使わない。8章の楽器：葦笛（主旋律）・修行僧の聖歌（4声の和音）・大太鼓（1拍目）・胸を叩く音（2・3拍目）・大銅鑼（場面の頭）"""
    import make_bgm as OB
    prog = ['Cm', 'Cm', 'Ab', 'Ab', 'Fm', 'Fm', 'G', 'G', 'Cm', 'Ab', 'Fm', 'G']
    mel = [(0, 'G4', 2), (2, 'C5', 1), (3, 'Eb5', 3), (6, 'Eb5', 2), (8, 'D5', 1), (9, 'C5', 3), (12, 'F5', 2), (14, 'Eb5', 1), (15, 'C5', 2), (17, 'Ab4', 1),
           (18, 'B4', 2), (20, 'D5', 1), (21, 'G5', 3), (24, 'G5', 2), (26, 'Eb5', 1), (27, 'C5', 1), (28, 'Eb5', 1), (29, 'Ab5', 1), (30, 'G5', 2), (32, 'F5', 1), (33, 'D5', 3)]

    def extra(m, b, st, cf, cn):
        m.add('orgd', st, OB.temple_drum(1.0))
        _ch8_slaps(m, st, (1, 2), 0.85)
        for j, f in enumerate(cf): m.add('org2', st, OB.monk_chant(f, 2.9 * m.beat, 0.45, 'o', 4, 0.3 if j == 0 else 0.0), pan=(-0.3, 0.0, 0.3)[j % 3])
        if b in (0, 8): m.add('orgd', st, OB.gong(0.8))

    def double(m, q, f, l): m.add('org1', q, OB.duduk(f, l * m.beat * 0.95, 1.0))
    cfg = dict(padwave='saw', padcut=2200, leadwave='tri', lead=0.14, bright=0.85, bass_pat=[(0, 2.8, 1)], kicks=[0], claps=[], hat_step=1, hat=0.2,
               rev=(2.6, 6500), double=double, org1=0.32, org2=0.45, orgd=0.45, pad=0.7, arp=(0.5, [0, 1, 2, 1, 2, 1], 2), pluck=0.4)
    cfg.update(p or {})
    return image(96, 3, prog, mel, cfg, extra)


@song('sketch_ch8_training_c')
def sketch_ch8_training_c(p=None):
    """C 武神への献身：ニのフリギア（ミ♭の厳しい色）・100・5拍子（3＋2）・12小節。修練の厳しさと、武神に身を捧げる緊張。
    【進行と感情】i–♭II–i–♭VII ／ ♭VI–♭VII–i–♭II ／ iv–♭VI–♭II–i：フリギアの ♭II（E♭）が何度も重くのしかかり、最後は ♭II→i（フリギアの終わり方）で厳かに締める
    【旋律】3＋2の拍に合わせ、長・短・長の形をくり返す（祈りの言葉のように）。中ほどで B♭5 まで高く上がり、最後は A5 に長く留まる
    【音色】暗いスーパーソウ・ノコギリ波の主旋律（暗め）。8章の楽器：大ラッパ（ニの音を4小節ごとに長く）・胸を叩く音（3＋2の頭）・大太鼓・修行僧の聖歌（和音）・大銅鑼"""
    import make_bgm as OB
    prog = ['Dm', 'Eb', 'Dm', 'C', 'Bb', 'C', 'Dm', 'Eb', 'Gm', 'Bb', 'Eb', 'Dm']
    mel = [(0, 'D5', 2), (2, 'F5', 1), (3, 'A5', 2), (5, 'G5', 2), (7, 'Eb5', 1), (8, 'Bb4', 2), (10, 'A4', 2), (12, 'D5', 1), (13, 'F5', 2), (15, 'E5', 2), (17, 'G5', 1), (18, 'C5', 2),
           (20, 'D5', 2), (22, 'F5', 1), (23, 'Bb5', 2), (25, 'G5', 2), (27, 'E5', 1), (28, 'C5', 2), (30, 'D5', 2), (32, 'A5', 1), (33, 'F5', 2), (35, 'Eb5', 3), (38, 'G5', 2),
           (40, 'Bb5', 2), (42, 'A5', 1), (43, 'G5', 2), (45, 'F5', 2), (47, 'D5', 1), (48, 'Bb4', 2), (50, 'Eb5', 2), (52, 'G5', 1), (53, 'Bb5', 2), (55, 'A5', 5)]

    def extra(m, b, st, cf, cn):
        m.add('orgd', st, OB.temple_drum(1.0)); m.add('orgd', st + 3, OB.temple_drum(0.7))
        _ch8_slaps(m, st, (0, 3), 0.9); _ch8_slaps(m, st, (1.5, 4), 0.55)
        if b % 4 == 0: m.add('org2', st, OB.dungchen(hz('D2'), 19.6 * m.beat, 0.6), pan=0.0)
        for j, f in enumerate(cf): m.add('org2', st, OB.monk_chant(f, 4.9 * m.beat, 0.36, 'a', 4, 0.3 if j == 0 else 0.0), pan=(-0.3, 0.0, 0.3)[j % 3])
        if b in (0, 8): m.add('orgd', st, OB.gong(0.7))

    def double(m, q, f, l): pass
    cfg = dict(padwave='saw', padcut=1800, leadwave='saw', lead=0.3, bright=0.85, bass_pat=[(0, 2.8, 1), (3, 1.8, 1)], kicks=[0, 3], claps=[], hat_step=1, hat=0.22,
               rev=(2.6, 6500), double=double, org2=0.4, orgd=0.45, pad=0.8, crash_bars=(8,), arp=(0.5, [0, 2, 1, 2, 1], 2), pluck=0.4)
    cfg.update(p or {})
    return image(100, 5, prog, mel, cfg, extra)



# ── 8章ステージ4・6（修練院・鍛冶の修練場）の戦闘（2026-11-10 開発者が選んだ：案B 誓いの重み）──
TR8_THEME = [(0, 'G4', 2), (2, 'C5', 1), (3, 'Eb5', 3), (6, 'Eb5', 2), (8, 'D5', 1), (9, 'C5', 3), (12, 'F5', 2), (14, 'Eb5', 1), (15, 'C5', 2), (17, 'Ab4', 1),
             (18, 'B4', 2), (20, 'D5', 1), (21, 'G5', 3), (24, 'G5', 2), (26, 'Eb5', 1), (27, 'C5', 1), (28, 'Eb5', 1), (29, 'Ab5', 1), (30, 'G5', 2), (32, 'F5', 1), (33, 'D5', 3)]
TR8_DEV = [(0, 'G4', 2), (2, 'Bb4', 1), (3, 'Eb5', 3), (6, 'F5', 2), (8, 'D5', 1), (9, 'Bb4', 3), (12, 'C5', 2), (14, 'Eb5', 1), (15, 'Ab5', 3), (18, 'G5', 2), (20, 'F5', 1), (21, 'D5', 2), (23, 'B4', 1)]
TR8_THEME_PROG = ['Cm', 'Cm', 'Ab', 'Ab', 'Fm', 'Fm', 'G', 'G', 'Cm', 'Ab', 'Fm', 'G']
TR8_DEV_PROG = ['Eb', 'Eb', 'Bb', 'Bb', 'Ab', 'Ab', 'Fm', 'G']


@song('bgm_battle_ch8_training')
def bgm_battle_ch8_training(p=None):
    """誓いの重み（8章ステージ4・6 修練院・鍛冶の修練場）：ハの短調・96・3拍子・32小節（約60秒）。重い物を持ち上げるような、ゆっくり堂々とした3拍子。体を鍛えることが信仰の国の、誓いの重さ。
    【進行と感情】
      前奏 1〜4   i–i–♭VI–♭VI：修行僧が聖歌をハミングで唱え、大太鼓が一歩ずつ
      主題 5〜16  i–i–♭VI–♭VI ／ iv–iv–V–V ／ i–♭VI–iv–V：一つの和音に2小節ずつ留まる重さ（一回ずつ確かめる鍛錬）。V は長調（G）で、厳しい緊張を毎回残す
      展開 17〜24 ♭III–♭III–♭VII–♭VII–♭VI–♭VI–iv–V：変ホ長調の和音へ移るが明るくはせず、重い決意（葦笛とシンセ）。大ラッパと大銅鑼で場面が変わり、胸を叩く音が増える
      頂点 25〜32 主題の前半を、葦笛とシンセ（1オクターブ上）が重ねて歌い、聖歌が「ア」で厚く。最後は V（G）で張りつめたまま頭へ戻る
    【旋律】葦笛が主役。上がるのは苦しく（G4→C5→E♭5）、下がる所は重い。展開ではシンセが B♭→E♭→A♭ と積み上げ、導音の B4 で頂点へ渡す
    【音色】スーパーソウのパッド・三角波の細かい音型（8分）・ノコギリ波のベースを長く・控えめなハイハット。8章の楽器：葦笛・修行僧の聖歌（4声）・大太鼓（1拍目）・胸を叩く音（2・3拍目）・大銅鑼・大ラッパ"""
    import make_bgm as OB
    prog = TR8_THEME_PROG[:4] + TR8_THEME_PROG + TR8_DEV_PROG + TR8_THEME_PROG[:8]
    mel = [(48 + q, nn, l) for q, nn, l in TR8_DEV] + [(72 + q, n2, l) for q, nn, l in TR8_THEME if q < 24 for n2 in [nn[:-1] + str(int(nn[-1]) + 1)]]

    def extra(m, b, st, cf, cn):
        sec = 'intro' if b < 4 else 'theme' if b < 16 else 'dev' if b < 24 else 'top'
        m.add('orgd', st, OB.temple_drum(0.8 if sec == 'intro' else 1.0))
        if sec != 'intro':
            for q in (1, 2): m.add('orgd', st + q, OB.body_slap(0.85), pan=0.1)
            if sec in ('dev', 'top'): m.add('orgd', st + 2.5, OB.body_slap(0.5), pan=-0.1)
        vowel, v = {'intro': ('o', 1.0), 'theme': ('o', 0.42), 'dev': ('a', 0.42), 'top': ('a', 0.5)}[sec]
        for j, f in enumerate(cf): m.add('org2', st, OB.monk_chant(f, 2.9 * m.beat, v, vowel, 4, 0.3 if j == 0 else 0.0), pan=(-0.3, 0.0, 0.3)[j % 3])
        if b in (0, 16, 24): m.add('orgd', st, OB.gong(0.8))
        if b in (16, 24): m.add('org2', st, OB.dungchen(cf[0] / 2, 5.8 * m.beat, 0.6), pan=0.0)
        if b == 4:   # 主題：葦笛
            for q, nn, l in TR8_THEME: m.add('org1', st + q, OB.duduk(hz(nn), l * m.beat * 0.95, 1.0))
        if b == 16:   # 展開：葦笛が重い決意を歌い、シンセが寄り添う
            for q, nn, l in TR8_DEV: m.add('org1', st + q, OB.duduk(hz(nn), l * m.beat * 0.95, 0.9))
        if b == 24:   # 頂点：主題の前半を葦笛で
            for q, nn, l in TR8_THEME:
                if q < 24: m.add('org1', st + q, OB.duduk(hz(nn), l * m.beat * 0.95, 1.0))

    cfg = dict(padwave='saw', padcut=2200, leadwave='tri', lead=0.2, bright=0.85, bass_pat=[(0, 2.8, 1)], kicks=[0], claps=[], hat_step=1, hat=0.2,
               rev=(2.6, 6500), org1=0.32, org2=0.45, orgd=0.45, pad=0.7, arp=(0.5, [0, 1, 2, 1, 2, 1], 2), pluck=0.4, crash_bars=(16, 24))
    cfg.update(p or {})
    return image(96, 3, prog, mel, cfg, extra)



# ━━━━━━━━━━ 8章ステージ5・7（岩場の町・巨獣の骨の谷）の試作＝8章の基本の曲 bgm_battle_ch8（新しい作り方・組み合わせ・シリアス）：日干しレンガの町、巨大な骨が並ぶ聖なる谷。町の人まで全員が強い ━━━━━━━━━━
@song('sketch_ch8_town_a')
def sketch_ch8_town_a(p=None):
    """A 日干しレンガの町：ヘの短調・104・4拍子・12小節。シンコペーションで重く揺れる刻み（裏で入るベースと胸を叩く音）。全員が強い町の、肩で風を切るような自信。
    【進行と感情】i–i–♭VI–♭VII ／ i–i–iv–V ／ ♭VI–♭VII–V–V：堂々と進み、後半は長調の V（C）に2小節留まって張りつめたまま頭へ
    【旋律】葦笛と詠唱が同じ旋律（ユニゾン）。下りから始めて（C5→F4）、2回目は A♭5 まで上がり、B♭5 で頂点、最後は E5（導音）で止まる
    【音色】暗いスーパーソウ・三角波の8分のはじき・揺れるノコギリ波のベース。8章の楽器：葦笛（主旋律）・修行僧の詠唱（旋律を1オクターブ下で）・大太鼓（1・3拍）・胸を叩く音（2・4拍と裏）"""
    import make_bgm as OB
    prog = ['Fm', 'Fm', 'Db', 'Eb', 'Fm', 'Fm', 'Bbm', 'C', 'Db', 'Eb', 'C', 'C']
    mel = [(0, 'C5', 1.5), (1.5, 'Ab4', 0.5), (2, 'F4', 1), (3, 'Ab4', 1), (4, 'C5', 1), (5, 'Eb5', 1), (6, 'F5', 2), (8, 'F5', 1), (9, 'Eb5', 1), (10, 'Db5', 1), (11, 'C5', 1), (12, 'Bb4', 2), (14, 'G4', 2),
           (16, 'C5', 1.5), (17.5, 'Ab4', 0.5), (18, 'F4', 1), (19, 'C5', 1), (20, 'F5', 1), (21, 'G5', 1), (22, 'Ab5', 2), (24, 'Bb5', 1), (25, 'Ab5', 1), (26, 'F5', 1), (27, 'Db5', 1), (28, 'E5', 2), (30, 'G5', 2),
           (32, 'Ab5', 1.5), (33.5, 'G5', 0.5), (34, 'F5', 2), (36, 'G5', 1), (37, 'Eb5', 1), (38, 'Bb4', 2), (40, 'C5', 1), (41, 'E5', 1), (42, 'G5', 2), (44, 'E5', 4)]

    def extra(m, b, st, cf, cn):
        for q in (0, 2): m.add('orgd', st + q, OB.temple_drum(1.0 if q == 0 else 0.8))
        for q, v in ((1, 0.9), (3, 0.9), (3.5, 0.5)): m.add('orgd', st + q, OB.body_slap(v), pan=0.1)

    def double(m, q, f, l):
        m.add('org1', q, OB.duduk(f, l * m.beat * 0.92, 1.0))
        m.add('org2', q, OB.monk_chant(f / 2, l * m.beat * 0.95, 0.5, 'a', 4, 0.0))
    cfg = dict(padwave='saw', padcut=1800, leadwave='saw', lead=0.1, bright=0.85, bass_pat=[(0, 0.9, 1), (1.5, 0.45, 1), (2, 0.9, 1), (3.5, 0.45, 2)],
               kicks=[0, 2.5], claps=[], hat_step=0.5, hat=0.2, rev=(2.4, 6500), double=double, org1=0.3, org2=0.4, orgd=0.45, pad=0.7,
               arp=(0.5, [0, 1, 2, 1], 2), pluck=0.4, crash_bars=(8,), bass=0.3)
    cfg.update(p or {})
    return image(104, 4, prog, mel, cfg, extra)


@song('sketch_ch8_town_b')
def sketch_ch8_town_b(p=None):
    """B 巨獣の骨の谷：ロの短調・ゆっくりした6拍子（8分＝204）・12小節。巨大な骨が並ぶ聖なる谷への畏れ。
    【進行と感情】i–i–♭VI–♭VI–iv–iv–V–V ／ i–♭VI–iv–V：和音に2小節ずつ留まり、広さと時間の長さを感じさせる。V は長調（F♯）で畏れの緊張
    【旋律】シンセの主旋律が長い音で、ゆっくり上へ（F♯5→G5→B5）。葦笛が1オクターブ下で支える。最後は A♯5（導音）に長く留まる
    【音色】三角波の柔らかいパッド・ノコギリ波の主旋律（暗め）。8章の楽器：大銅鑼（4小節ごと）・大ラッパ（ロの音を長く）・修行僧の詠唱（「ウ」の和音）・大太鼓・胸を叩く音（控えめ）・葦笛"""
    import make_bgm as OB
    prog = ['Bm', 'Bm', 'G', 'G', 'Em', 'Em', 'F#', 'F#', 'Bm', 'G', 'Em', 'F#']
    mel = [(0, 'F#5', 3), (3, 'D5', 2), (5, 'B4', 1), (6, 'C#5', 3), (9, 'D5', 3), (12, 'B4', 2), (14, 'D5', 1), (15, 'G5', 3), (18, 'F#5', 3), (21, 'E5', 3),
           (24, 'G5', 2), (26, 'F#5', 1), (27, 'E5', 2), (29, 'D5', 1), (30, 'B4', 6), (36, 'A#4', 3), (39, 'C#5', 3), (42, 'F#5', 6),
           (48, 'D5', 2), (50, 'F#5', 1), (51, 'B5', 3), (54, 'A5', 2), (56, 'G5', 1), (57, 'D5', 3), (60, 'E5', 2), (62, 'G5', 1), (63, 'B5', 3), (66, 'A#5', 6)]

    def extra(m, b, st, cf, cn):
        m.add('orgd', st, OB.temple_drum(1.0)); m.add('orgd', st + 3, OB.temple_drum(0.6))
        m.add('orgd', st + 3, OB.body_slap(0.6), pan=0.1)
        for j, f in enumerate(cf): m.add('org2', st, OB.monk_chant(f, 5.8 * m.beat, 0.4, 'u', 4, 0.3 if j == 0 else 0.0), pan=(-0.3, 0.0, 0.3)[j % 3])
        if b % 4 == 0:
            m.add('orgd', st, OB.gong(0.8))
            m.add('org2', st, OB.dungchen(hz('B1'), 23.6 * m.beat, 0.5), pan=0.0)

    def double(m, q, f, l): m.add('org1', q, OB.duduk(f / 2, l * m.beat * 0.95, 0.8))
    cfg = dict(padwave='tri', padcut=2000, leadwave='saw', lead=0.24, bright=0.8, bass_pat=[(0, 5.5, 1)], kicks=[0], claps=[], hat_step=1.5, hat=0.18,
               rev=(3.2, 6000), dly_beats=3, double=double, org1=0.3, org2=0.45, orgd=0.45, pad=0.8, arp=(1, [0, 1, 2, 1, 2, 1], 2), pluck=0.35, crash_bars=(8,))
    cfg.update(p or {})
    return image(204, 6, prog, mel, cfg, extra)


@song('sketch_ch8_town_c')
def sketch_ch8_town_c(p=None):
    """C 信徒の呼びかけ：ホの短調・112・4拍子・12小節。1小節の前半で葦笛が呼びかけ、後半で信徒たち（修行僧の詠唱）が答える。答えるたびに胸を叩く（皆が同じ信仰で一つ）。
    【進行と感情】i–i–♭VI–♭VII ／ i–i–iv–V ／ ♭VI–♭VII–i–V：力強く進み、長調の V（B）で張りつめて頭へ
    【旋律】呼びかけは3つの音で上がる（B4→E5→G5）、答えは下りて受け止める。後半は呼びかけが高くなり（B5）、答えも上へ返す
    【音色】暗いスーパーソウ・三角波の8分のはじき・ノコギリ波のベース。8章の楽器：葦笛（呼びかけ）・修行僧の詠唱（答え）・胸を叩く音（2・4拍と、答えの頭）・大太鼓（1拍目）"""
    import make_bgm as OB
    prog = ['Em', 'Em', 'C', 'D', 'Em', 'Em', 'Am', 'B', 'C', 'D', 'Em', 'B']
    mel = [(0, 'B4', 0.5), (0.5, 'E5', 1), (1.5, 'G5', 0.5), (2, 'F#5', 1), (3, 'E5', 1), (4, 'B4', 0.5), (4.5, 'E5', 1), (5.5, 'A5', 0.5), (6, 'G5', 1), (7, 'F#5', 1),
           (8, 'C5', 0.5), (8.5, 'E5', 1), (9.5, 'G5', 0.5), (10, 'E5', 1), (11, 'C5', 1), (12, 'D5', 0.5), (12.5, 'F#5', 1), (13.5, 'A5', 0.5), (14, 'F#5', 1), (15, 'D5', 1),
           (16, 'E5', 0.5), (16.5, 'G5', 1), (17.5, 'B5', 0.5), (18, 'A5', 1), (19, 'G5', 1), (20, 'E5', 0.5), (20.5, 'G5', 1), (21.5, 'B5', 0.5), (22, 'G5', 1), (23, 'E5', 1),
           (24, 'A4', 0.5), (24.5, 'C5', 1), (25.5, 'E5', 0.5), (26, 'D5', 1), (27, 'C5', 1), (28, 'B4', 1), (29, 'D#5', 1), (30, 'F#5', 2),
           (32, 'G5', 0.5), (32.5, 'E5', 1), (33.5, 'C5', 0.5), (34, 'E5', 1), (35, 'G5', 1), (36, 'A5', 0.5), (36.5, 'F#5', 1), (37.5, 'D5', 0.5), (38, 'F#5', 1), (39, 'A5', 1),
           (40, 'B5', 0.5), (40.5, 'G5', 1), (41.5, 'E5', 0.5), (42, 'G5', 1), (43, 'B5', 1), (44, 'A5', 1), (45, 'F#5', 1), (46, 'D#5', 2)]

    def extra(m, b, st, cf, cn):
        m.add('orgd', st, OB.temple_drum(1.0))
        for q, v in ((1, 0.8), (2, 1.0), (3, 0.8)): m.add('orgd', st + q, OB.body_slap(v), pan=0.1)

    def double(m, q, f, l):
        if q % 4 < 2: m.add('org1', q, OB.duduk(f, l * m.beat * 0.92, 1.0))   # 呼びかけ
        else:
            m.add('org2', q, OB.monk_chant(f / 2, l * m.beat * 0.95, 0.6, 'a', 6, 0.3), pan=-0.15)   # 答え（信徒たち）
            m.add('org2', q, OB.monk_chant(f / 2 * 1.5, l * m.beat * 0.95, 0.35, 'a', 4, 0.0), pan=0.2)
    cfg = dict(padwave='saw', padcut=1800, leadwave='saw', lead=0.1, bright=0.85, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], kicks=[0, 2], claps=[], hat_step=0.5, hat=0.2,
               rev=(2.4, 6500), double=double, org1=0.32, org2=0.45, orgd=0.45, pad=0.7, arp=(0.5, [0, 2, 1, 2], 2), pluck=0.4, crash_bars=(8,), bass=0.28)
    cfg.update(p or {})
    return image(112, 4, prog, mel, cfg, extra)



# ── 8章の基本の曲（ステージ5・7 岩場の町・巨獣の骨の谷。舞台の曲が無いステージも）の戦闘（2026-11-10 開発者が選んだ：案C 信徒の呼びかけ）──
TW8_PROG = ['Em', 'Em', 'C', 'D', 'Em', 'Em', 'Am', 'B', 'C', 'D', 'Em', 'B']
SONGS_MEL_TW8 = [(0, 'B4', 0.5), (0.5, 'E5', 1), (1.5, 'G5', 0.5), (2, 'F#5', 1), (3, 'E5', 1), (4, 'B4', 0.5), (4.5, 'E5', 1), (5.5, 'A5', 0.5), (6, 'G5', 1), (7, 'F#5', 1),
                 (8, 'C5', 0.5), (8.5, 'E5', 1), (9.5, 'G5', 0.5), (10, 'E5', 1), (11, 'C5', 1), (12, 'D5', 0.5), (12.5, 'F#5', 1), (13.5, 'A5', 0.5), (14, 'F#5', 1), (15, 'D5', 1),
                 (16, 'E5', 0.5), (16.5, 'G5', 1), (17.5, 'B5', 0.5), (18, 'A5', 1), (19, 'G5', 1), (20, 'E5', 0.5), (20.5, 'G5', 1), (21.5, 'B5', 0.5), (22, 'G5', 1), (23, 'E5', 1),
                 (24, 'A4', 0.5), (24.5, 'C5', 1), (25.5, 'E5', 0.5), (26, 'D5', 1), (27, 'C5', 1), (28, 'B4', 1), (29, 'D#5', 1), (30, 'F#5', 2),
                 (32, 'G5', 0.5), (32.5, 'E5', 1), (33.5, 'C5', 0.5), (34, 'E5', 1), (35, 'G5', 1), (36, 'A5', 0.5), (36.5, 'F#5', 1), (37.5, 'D5', 0.5), (38, 'F#5', 1), (39, 'A5', 1),
                 (40, 'B5', 0.5), (40.5, 'G5', 1), (41.5, 'E5', 0.5), (42, 'G5', 1), (43, 'B5', 1), (44, 'A5', 1), (45, 'F#5', 1), (46, 'D#5', 2)]
TW8_BRIDGE = [(0, 'E5', 2), (2, 'C5', 2), (4, 'A4', 2), (6, 'C5', 2), (8, 'D#5', 2), (10, 'F#5', 2), (12, 'B5', 4)]


@song('bgm_battle_ch8')
def bgm_battle_ch8(p=None):
    """信徒の呼びかけ（8章の基本の曲：ステージ5・7 岩場の町・巨獣の骨の谷。舞台の曲が無いステージも）：ホの短調・112・4拍子・28小節（約60秒）。
    1小節の前半で葦笛が呼びかけ、後半で信徒たち（修行僧の詠唱）が答え、答えるたびに胸を叩く（皆が同じ信仰で一つ。町の人まで全員が強い国）。
    【進行と感情】
      前奏 1〜4   i–i–♭VI–♭VII：詠唱のハミング・大太鼓・胸を叩く音。まだ呼びかけは無い
      A    5〜16  i–i–♭VI–♭VII ／ i–i–iv–V ／ ♭VI–♭VII–i–V：呼びかけと答え。長調の V（B）で張りつめる
      高まり 17〜20 iv–iv–V–V：葦笛が長い音で歌い、聖歌が和音で厚く、大銅鑼と大ラッパ（信仰の高まり）
      頂点 21〜28 A の前半8小節をもう一度、答えの信徒の声を厚く。V（B）で頭へ
    【旋律】呼びかけは3つの音で上がり（B4→E5→G5）、答えは下りて受け止める。後半は呼びかけが B5 まで高くなり、答えも上へ返す。高まりでは導音 D♯5→F♯5→B5 と積み上げる
    【音色】暗いスーパーソウ・三角波の8分のはじき・ノコギリ波のベース（8分）。8章の楽器：葦笛（呼びかけ）・修行僧の詠唱（答え・ハミング・聖歌）・胸を叩く音（2・3・4拍）・大太鼓（1拍目）・大銅鑼・大ラッパ"""
    import make_bgm as OB
    prog = ['Em', 'Em', 'C', 'D'] + TW8_PROG + ['Am', 'Am', 'B', 'B'] + TW8_PROG[:8]
    base_mel = SONGS_MEL_TW8
    mel = [(16 + q, nn, l) for q, nn, l in base_mel] + [(80 + q, nn, l) for q, nn, l in base_mel if q < 32]

    def extra(m, b, st, cf, cn):
        sec = 'intro' if b < 4 else 'A' if b < 16 else 'bridge' if b < 20 else 'top'
        m.add('orgd', st, OB.temple_drum(1.0))
        for q, v in ((1, 0.8), (2, 1.0), (3, 0.8)): m.add('orgd', st + q, OB.body_slap(v * (0.8 if sec == 'intro' else 1.0)), pan=0.1)
        if sec == 'intro':
            for j, f in enumerate(cf): m.add('org2', st, OB.monk_chant(f, 3.9 * m.beat, 1.0, 'o', 4, 0.3 if j == 0 else 0.0), pan=(-0.3, 0.0, 0.3)[j % 3])
        if sec == 'bridge':
            for j, f in enumerate(cf): m.add('org2', st, OB.monk_chant(f, 3.9 * m.beat, 0.3, 'a', 4, 0.3 if j == 0 else 0.0), pan=(-0.3, 0.0, 0.3)[j % 3])
            if b == 16:
                m.add('orgd', st, OB.gong(0.7)); m.add('org2', st, OB.dungchen(hz('A1'), 7.8 * m.beat, 0.4))
                for q, nn, l in TW8_BRIDGE: m.add('org1', st + q, OB.duduk(hz(nn), l * m.beat * 0.95, 0.8))
            if b == 18: m.add('org2', st, OB.dungchen(hz('B1'), 7.8 * m.beat, 0.4))
        if b == 20: m.add('orgd', st, OB.gong(0.8))

    def double(m, q, f, l):
        top = q >= 80
        if q % 4 < 2: m.add('org1', q, OB.duduk(f, l * m.beat * 0.92, 1.0))   # 呼びかけ
        else:   # 答え（信徒たち）。頂点では厚く
            m.add('org2', q, OB.monk_chant(f / 2, l * m.beat * 0.95, 0.6, 'a', 6, 0.3), pan=-0.15)
            m.add('org2', q, OB.monk_chant(f / 2 * 1.5, l * m.beat * 0.95, 0.35, 'a', 4, 0.0), pan=0.2)
            if top: m.add('org2', q, OB.monk_chant(f, l * m.beat * 0.95, 0.3, 'a', 4, 0.0), pan=0.0)
    cfg = dict(padwave='saw', padcut=1800, leadwave='saw', lead=0.1, bright=0.85, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], kicks=[0, 2], claps=[], hat_step=0.5, hat=0.2,
               rev=(2.4, 6500), double=double, org1=0.32, org2=0.45, orgd=0.45, pad=0.7, arp=(0.5, [0, 2, 1, 2], 2), pluck=0.4, crash_bars=(4, 16, 20), bass=0.28)
    cfg.update(p or {})
    return image(112, 4, prog, mel, cfg, extra)



# ━━━━━━━━━━ 8章ステージ8・11・12（大聖堂の前庭・大聖堂の回廊・武神の間）の試作（新しい作り方・組み合わせ・シリアス）：白い石と金の模様、武神の像が並ぶ回廊、巨大な武神の像の前の広間 ━━━━━━━━━━
@song('sketch_ch8_cathedral_a')
def sketch_ch8_cathedral_a(p=None):
    """A 白き前庭の行進：変ロの短調・76・4拍子・12小節。ゆっくりした厳かな行進。修行僧の聖歌が4声で主旋律そのものを歌う（コラール）。
    【進行と感情】i–♭VI–♭III–♭VII ／ iv–i–♭VI–V ／ ♭VI–iv–V–i：コラールのように一つずつ和音を確かめて進む。V は長調（F）、最後は i に落ち着き、厳かに頭へ
    【旋律】聖歌の一番上の声。順次進行で大きく動かない（祈りの言葉）。中ほどで G♭5 まで上がって、導音 A4 から B♭4 へ解決
    【音色】暗いスーパーソウ・三角波の4分のはじき・ノコギリ波のベース（長く）。8章の楽器：修行僧の聖歌（4声のコラール）・大ラッパ（低い音を長く）・大太鼓（1・3拍の行進）・大銅鑼・胸を叩く音（控えめ）"""
    import make_bgm as OB
    prog = ['Bbm', 'Gb', 'Db', 'Ab', 'Ebm', 'Bbm', 'Gb', 'F', 'Gb', 'Ebm', 'F', 'Bbm']
    mel = [(0, 'F5', 2), (2, 'Db5', 2), (4, 'Db5', 2), (6, 'Bb4', 2), (8, 'Ab4', 2), (10, 'F5', 2), (12, 'Eb5', 2), (14, 'C5', 2),
           (16, 'Bb4', 2), (18, 'Gb5', 2), (20, 'F5', 2), (22, 'Db5', 2), (24, 'Db5', 2), (26, 'Bb4', 2), (28, 'C5', 2), (30, 'A4', 2),
           (32, 'Bb4', 2), (34, 'Db5', 2), (36, 'Eb5', 2), (38, 'Gb5', 2), (40, 'F5', 2), (42, 'Eb5', 1), (43, 'A4', 1), (44, 'Bb4', 4)]

    def extra(m, b, st, cf, cn):
        for q in (0, 2): m.add('orgd', st + q, OB.temple_drum(1.0 if q == 0 else 0.7))
        m.add('orgd', st + 3, OB.body_slap(0.5), pan=0.1)
        for j, f in enumerate(cf): m.add('org2', st, OB.monk_chant(f, 3.9 * m.beat, 0.4, 'o', 4, 0.3 if j == 0 else 0.0), pan=(-0.3, 0.0, 0.3)[j % 3])
        if b % 4 == 0: m.add('orgd', st, OB.gong(0.7)); m.add('org2', st, OB.dungchen(cf[0] / 2, 15.6 * m.beat, 0.5))

    def double(m, q, f, l): m.add('org1', q, OB.monk_chant(f, l * m.beat * 0.95, 0.7, 'a', 6, 0.0))   # 聖歌の一番上の声が主旋律
    cfg = dict(padwave='saw', padcut=1700, leadwave='tri', lead=0.1, bright=0.8, bass_pat=[(0, 3.8, 1)], kicks=[0], claps=[], hat_step=1, hat=0.15,
               rev=(3.2, 6000), double=double, org1=0.45, org2=0.4, orgd=0.45, pad=0.7, arp=(1, [0, 1, 2, 1], 2), pluck=0.4, crash_bars=(8,))
    cfg.update(p or {})
    return image(76, 4, prog, mel, cfg, extra)


@song('sketch_ch8_cathedral_b')
def sketch_ch8_cathedral_b(p=None):
    """B 武神の像の回廊：イの短調・6拍子（8分＝252）・12小節。武神の像が並ぶ回廊を進む、引き締まった6拍子。
    【進行と感情】i–♭VII–♭VI–V ／ i–iv–♭VI–V ／ iv–i–V–i：下りていく低音（A→G→F→E）を2度くり返し、像に見下ろされる重さ。最後は V→i で回廊の奥へ
    【旋律】葦笛（前半）とシンセ（後半）が受け渡す。1小節ずつ「長・短・長」の形で、2回目は高く
    【音色】暗いスーパーソウ・三角波の8分のはじき・ノコギリ波のベース。8章の楽器：葦笛・修行僧の詠唱（答え・和音）・大太鼓（1拍目と4拍目）・胸を叩く音（3拍目と6拍目）・大銅鑼"""
    import make_bgm as OB
    prog = ['Am', 'G', 'F', 'E', 'Am', 'Dm', 'F', 'E', 'Dm', 'Am', 'E', 'Am']
    mel = [(0, 'E5', 3), (3, 'C5', 2), (5, 'A4', 1), (6, 'D5', 3), (9, 'B4', 2), (11, 'G4', 1), (12, 'C5', 3), (15, 'A4', 2), (17, 'F4', 1), (18, 'G#4', 6),
           (24, 'A5', 3), (27, 'E5', 2), (29, 'C5', 1), (30, 'F5', 3), (33, 'D5', 2), (35, 'A4', 1), (36, 'C5', 3), (39, 'F5', 2), (41, 'A5', 1), (42, 'G#5', 6),
           (48, 'F5', 3), (51, 'D5', 2), (53, 'A4', 1), (54, 'C5', 3), (57, 'E5', 2), (59, 'A5', 1), (60, 'B5', 3), (63, 'G#5', 3), (66, 'A5', 6)]

    def extra(m, b, st, cf, cn):
        m.add('orgd', st, OB.temple_drum(1.0)); m.add('orgd', st + 3, OB.temple_drum(0.7))
        for q in (2, 5): m.add('orgd', st + q, OB.body_slap(0.8), pan=0.1)
        for j, f in enumerate(cf): m.add('org2', st, OB.monk_chant(f, 5.8 * m.beat, 0.36, 'o', 4, 0.3 if j == 0 else 0.0), pan=(-0.3, 0.0, 0.3)[j % 3])
        if b in (0, 8): m.add('orgd', st, OB.gong(0.7))

    def double(m, q, f, l):   # 前半は葦笛、後半はシンセが受け持つ
        if q < 24: m.add('org1', q, OB.duduk(f, l * m.beat * 0.92, 0.6))
        else: m.add('org2', q, v_lead2(f, l * m.beat * 0.92, 1.4, 'saw', 0.85))
    cfg = dict(padwave='saw', padcut=1800, leadwave='saw', lead=0.0, bright=0.85, bass_pat=[(0, 2.8, 1), (3, 2.8, 1)], kicks=[0, 3], claps=[], hat_step=1, hat=0.2,
               rev=(2.8, 6500), dly_beats=3, double=double, org1=0.32, org2=0.42, orgd=0.45, pad=0.7, arp=(1, [0, 1, 2, 1, 2, 1], 2), pluck=0.4, crash_bars=(8,))
    cfg.update(p or {})
    return image(252, 6, prog, mel, cfg, extra)


@song('sketch_ch8_cathedral_c')
def sketch_ch8_cathedral_c(p=None):
    """C 武神の間：嬰ヘの短調・132・4拍子・12小節。巨大な武神の像の前の広間。最も激しく神聖な場所。
    【進行と感情】i–♭VI–♭VII–i ／ iv–♭VI–♭VII–V ／ ♭VI–♭VII–iv–V：休まず進み、長調の V（C♯）で張りつめて頭へ。悲壮な決意
    【旋律】シンセの主旋律が、1小節ごとに高くなる音型（F♯5→A5→B5→C♯6）で上がり、頂点の D6 から導音 E♯5 へ落ちて止まる
    【音色】スーパーソウ・三角波の16分のはじき（暗め）・8分で刻むノコギリ波のベース。8章の楽器：修行僧の聖歌（大きな和音）・胸を叩く音（全部の拍）・大太鼓（1・3拍）・大銅鑼（4小節ごと）・大ラッパ・葦笛（旋律を1オクターブ下で）"""
    import make_bgm as OB
    prog = ['F#m', 'D', 'E', 'F#m', 'Bm', 'D', 'E', 'C#', 'D', 'E', 'Bm', 'C#']
    mel = [(0, 'C#5', 1), (1, 'F#5', 1), (2, 'E5', 1), (3, 'C#5', 1), (4, 'D5', 1), (5, 'A5', 1), (6, 'F#5', 2), (8, 'E5', 1), (9, 'B5', 1), (10, 'G#5', 2), (12, 'A5', 1), (13, 'C#6', 1), (14, 'F#5', 2),
           (16, 'F#5', 1), (17, 'B5', 1), (18, 'A5', 1), (19, 'F#5', 1), (20, 'F#5', 1), (21, 'A5', 1), (22, 'D6', 2), (24, 'B5', 1), (25, 'G#5', 1), (26, 'E5', 2), (28, 'E#5', 2), (30, 'G#5', 2),
           (32, 'A5', 1), (33, 'D6', 1), (34, 'C#6', 1), (35, 'A5', 1), (36, 'B5', 1), (37, 'E6', 1), (38, 'D6', 2), (40, 'D6', 1), (41, 'C#6', 1), (42, 'B5', 2), (44, 'E#5', 4)]

    def extra(m, b, st, cf, cn):
        for q in (0, 2): m.add('orgd', st + q, OB.temple_drum(1.0 if q == 0 else 0.8))
        for q in range(4): m.add('orgd', st + q, OB.body_slap(0.9 if q % 2 else 0.6), pan=0.1)
        for j, f in enumerate(cf): m.add('org2', st, OB.monk_chant(f, 3.9 * m.beat, 0.4, 'a', 4, 0.3 if j == 0 else 0.0), pan=(-0.3, 0.0, 0.3)[j % 3])
        if b % 4 == 0: m.add('orgd', st, OB.gong(0.7)); m.add('org2', st, OB.dungchen(cf[0] / 2, 3.8 * m.beat, 0.5))

    def double(m, q, f, l): m.add('org1', q, OB.duduk(f / 2, l * m.beat * 0.92, 0.7))
    cfg = dict(padwave='saw', padcut=2000, leadwave='saw', lead=0.24, bright=0.85, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], kicks=[0, 2], claps=[], hat_step=0.5, hat=0.2,
               rev=(2.8, 6500), double=double, org1=0.25, org2=0.42, orgd=0.45, pad=0.7, arp=(0.25, [0, 1, 2, 1], 2), pluck=0.35, crash_bars=(4, 8), bass=0.28)
    cfg.update(p or {})
    return image(132, 4, prog, mel, cfg, extra)



# ── 8章ステージ8・11・12（大聖堂の前庭・大聖堂の回廊・武神の間）の戦闘（2026-11-10 開発者が選んだ：案A 白き前庭の行進）──
CA8_CHORALE = [(0, 'F5', 2), (2, 'Db5', 2), (4, 'Db5', 2), (6, 'Bb4', 2), (8, 'Ab4', 2), (10, 'F5', 2), (12, 'Eb5', 2), (14, 'C5', 2),
               (16, 'Bb4', 2), (18, 'Gb5', 2), (20, 'F5', 2), (22, 'Db5', 2), (24, 'Db5', 2), (26, 'Bb4', 2), (28, 'C5', 2), (30, 'A4', 2),
               (32, 'Bb4', 2), (34, 'Db5', 2), (36, 'Eb5', 2), (38, 'Gb5', 2), (40, 'F5', 2), (42, 'Eb5', 1), (43, 'A4', 1), (44, 'Bb4', 4)]
CA8_PRAYER = [(0, 'Bb4', 2), (2, 'Db5', 2), (4, 'F5', 3), (7, 'Eb5', 1), (8, 'Gb5', 2), (10, 'F5', 1), (11, 'Eb5', 1), (12, 'E5', 2), (14, 'C5', 2)]   # 葦笛の祈り


@song('bgm_battle_ch8_cathedral')
def bgm_battle_ch8_cathedral(p=None):
    """白き前庭の行進（8章ステージ8・11・12 大聖堂の前庭・大聖堂の回廊・武神の間）：変ロの短調・76・4拍子・20小節（約63秒）。ゆっくりした厳かな行進。修行僧の聖歌が4声で主旋律そのものを歌う（コラール）。
    【進行と感情】
      前奏 1〜4      i–♭VI–♭III–♭VII：詠唱のハミング、大銅鑼と大ラッパ。旋律はまだ無い（大聖堂に入る）
      コラール 5〜12 i–♭VI–♭III–♭VII ／ iv–i–♭VI–V：一つずつ和音を確かめて進む。V は長調（F）
      祈り 13〜16    ♭VI–♭III–iv–V：葦笛が一人で嘆くように歌い、聖歌はハミングで支える
      終わりのコラール 17〜20 ♭VI–iv–V–i：聖歌が「ア」で厚く、導音 A4 から B♭4 へ解決して厳かに頭へ
    【旋律】聖歌の一番上の声。順次進行で大きく動かない（祈りの言葉）。祈りでは葦笛が B♭4→F5→G♭5 と上がって E5（導音の V）で問いかける
    【音色】暗いスーパーソウ・三角波の4分のはじき・ノコギリ波のベース（長く）。8章の楽器：修行僧の聖歌（4声のコラール）・大ラッパ（低い音を長く）・大太鼓（1・3拍の行進）・大銅鑼・胸を叩く音（控えめ）・葦笛（祈り）"""
    import make_bgm as OB
    prog = ['Bbm', 'Gb', 'Db', 'Ab'] + ['Bbm', 'Gb', 'Db', 'Ab', 'Ebm', 'Bbm', 'Gb', 'F'] + ['Gb', 'Db', 'Ebm', 'F'] + ['Gb', 'Ebm', 'F', 'Bbm']
    mel = [(16 + q, nn, l) for q, nn, l in CA8_CHORALE if q < 32] + [(32 + q, nn, l) for q, nn, l in CA8_CHORALE if q >= 32]

    def extra(m, b, st, cf, cn):
        sec = 'intro' if b < 4 else 'A' if b < 12 else 'prayer' if b < 16 else 'end'
        for q in (0, 2): m.add('orgd', st + q, OB.temple_drum((1.0 if q == 0 else 0.7) * (0.8 if sec in ('intro', 'prayer') else 1.0)))
        if sec != 'intro': m.add('orgd', st + 3, OB.body_slap(0.5), pan=0.1)
        vowel, v = {'intro': ('o', 0.75), 'A': ('o', 0.4), 'prayer': ('m', 0.45), 'end': ('a', 0.45)}[sec]
        for j, f in enumerate(cf): m.add('org2', st, OB.monk_chant(f, 3.9 * m.beat, v, vowel, 4, 0.3 if j == 0 else 0.0), pan=(-0.3, 0.0, 0.3)[j % 3])
        if b % 4 == 0: m.add('orgd', st, OB.gong(0.7)); m.add('org2', st, OB.dungchen(cf[0] / 2, 15.6 * m.beat, 0.5))
        if b == 12:
            for q, nn, l in CA8_PRAYER: m.add('org1', st + q, OB.duduk(hz(nn), l * m.beat * 0.95, 0.45))

    def double(m, q, f, l): m.add('org1', q, OB.monk_chant(f, l * m.beat * 0.95, 0.7 if q < 64 else 0.8, 'a', 6, 0.0))   # 聖歌の一番上の声が主旋律
    cfg = dict(padwave='saw', padcut=1700, leadwave='tri', lead=0.1, bright=0.8, bass_pat=[(0, 3.8, 1)], kicks=[0], claps=[], hat_step=1, hat=0.15,
               rev=(3.2, 6000), double=double, org1=0.45, org2=0.4, orgd=0.45, pad=0.7, arp=(1, [0, 1, 2, 1], 2), pluck=0.4, crash_bars=(4, 16))
    cfg.update(p or {})
    return image(76, 4, prog, mel, cfg, extra)



# ━━━━━━━━━━ 8章ステージ9〜10（血の泉・聖杯の間）の試作（新しい作り方・組み合わせ・シリアス）：赤い泉の湧く岩の洞、聖杯の台が並ぶ洞の奥。血の司祭・血の司教。代償は自分の体 ━━━━━━━━━━
@song('sketch_ch8_blood_a')
def sketch_ch8_blood_a(p=None):
    """A 赤い泉の鼓動：ト短調・80・4拍子・12小節。大太鼓が「ドッ・ドン」と心臓の鼓動。血を代償にする儀式の不穏さ。
    【進行と感情】i–i–♭II（増4度離れた D♭）–i ／ iv–♭VI–V–V ／ i–♭II–V–i：G と D♭（増4度＝最も不安定な距離）を行き来して、落ち着かない
    【旋律】葦笛が嘆くように半音で下りる（D5→C♯5→C5）。2回目は A♭5 まで上がり、最後は F♯（導音）から G へ
    【音色】三角波の暗いパッド・ノコギリ波のベース・三角波の8分のはじき（暗め）。8章の楽器：大太鼓（心臓の鼓動）・修行僧の詠唱（「ウ」の暗い和音）・葦笛・大銅鑼（遠く）・胸を叩く音（控えめ）"""
    import make_bgm as OB
    prog = ['Gm', 'Gm', 'Db', 'Gm', 'Cm', 'Eb', 'D', 'D', 'Gm', 'Db', 'D', 'Gm']
    mel = [(0, 'D5', 2), (2, 'C#5', 1), (3, 'C5', 1), (4, 'Bb4', 2), (6, 'A4', 1), (7, 'G4', 1), (8, 'Ab4', 2), (10, 'F4', 1), (11, 'Db5', 1), (12, 'D5', 4),
           (16, 'Eb5', 2), (18, 'D5', 1), (19, 'C5', 1), (20, 'Bb4', 2), (22, 'G5', 2), (24, 'F#5', 2), (26, 'A5', 1), (27, 'F#5', 1), (28, 'D5', 4),
           (32, 'G5', 2), (34, 'F5', 1), (35, 'D5', 1), (36, 'Ab5', 2), (38, 'F5', 1), (39, 'Db5', 1), (40, 'C5', 2), (42, 'A4', 1), (43, 'F#4', 1), (44, 'G4', 4)]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (0.4, 0.7), (2, 0.9), (2.4, 0.6)): m.add('orgd', st + q, OB.temple_drum(v, 48))   # 心臓の鼓動
        m.add('orgd', st + 3, OB.body_slap(0.4), pan=0.1)
        for j, f in enumerate(cf): m.add('org2', st, OB.monk_chant(f, 3.9 * m.beat, 0.42, 'u', 4, 0.3 if j == 0 else 0.0), pan=(-0.3, 0.0, 0.3)[j % 3])
        if b % 4 == 2: m.add('orgd', st, OB.gong(0.5, 58))

    def double(m, q, f, l): m.add('org1', q, OB.duduk(f, l * m.beat * 0.95, 1.0))
    cfg = dict(padwave='saw', padcut=2000, leadwave='saw', lead=0.12, bright=0.85, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], kicks=[], claps=[], hat_step=1, hat=0.2,
               rev=(3.0, 6000), double=double, org1=0.3, org2=0.45, orgd=0.45, pad=0.8, arp=(0.5, [0, 1, 2, 1], 2), pluck=0.4)
    cfg.update(p or {})
    return image(80, 4, prog, mel, cfg, extra)


@song('sketch_ch8_blood_b')
def sketch_ch8_blood_b(p=None):
    """B 血の契約：嬰ハの短調・7拍子（2＋2＋3。8分＝280）・16小節。儀式の拍子。修行僧が短い音で唱え続け、シンセの細かい音型が止まらずに回る。
    【進行と感情】i–i–♭VI–V ／ i–i–iv–V ／ ♭VI–♭VII–i–i ／ iv–♭VI–V–V：同じ型をくり返す儀式。V（G♯）で毎回締め付ける
    【旋律】シンセの主旋律（暗め）が、2＋2＋3の頭に合わせて動く。後半は葦笛が1オクターブ下で重なる
    【音色】暗いスーパーソウ・三角波の8分のはじき（2＋2＋3）・ノコギリ波のベース。8章の楽器：修行僧の詠唱（短い音で拍を唱える）・胸を叩く音（2＋2＋3の頭）・大太鼓・大銅鑼"""
    import make_bgm as OB
    prog = ['C#m', 'C#m', 'A', 'G#', 'C#m', 'C#m', 'F#m', 'G#', 'A', 'B', 'C#m', 'C#m', 'F#m', 'A', 'G#', 'G#']
    mel = []
    shape = [(0, 0, 2), (2, 1, 2), (4, 2, 3)]
    tops = [['G#4', 'C#5', 'E5'], ['E5', 'D#5', 'C#5'], ['C#5', 'E5', 'A5'], ['G#5', 'B#4', 'D#5'], ['G#4', 'C#5', 'E5'], ['G#5', 'E5', 'C#5'], ['A4', 'C#5', 'F#5'], ['F#5', 'D#5', 'B#4'],
            ['A5', 'E5', 'C#5'], ['B5', 'F#5', 'D#5'], ['E5', 'G#5', 'C#6'], ['B5', 'G#5', 'E5'], ['F#5', 'A5', 'C#6'], ['C#6', 'A5', 'E5'], ['D#5', 'G#5', 'B#5'], ['G#5', 'D#5', 'B#4']]
    for b in range(16):
        for (q, k, l) in shape: mel.append((b * 7 + q, tops[b][k], l))

    def extra(m, b, st, cf, cn):
        m.add('orgd', st, OB.temple_drum(1.0)); m.add('orgd', st + 4, OB.temple_drum(0.7))
        for q in (0, 2, 4): m.add('orgd', st + q, OB.body_slap(0.8 if q == 0 else 0.6), pan=0.1)
        for q in (0, 1, 2, 3, 4, 5, 6):   # 短い音で拍を唱える
            m.add('org2', st + q, OB.monk_chant(cf[0] if q in (0, 2, 4) else cf[2], 0.8 * m.beat, 0.4 if q in (0, 2, 4) else 0.25, 'a', 4, 0.0), pan=-0.15 if q % 2 else 0.15)
        if b in (0, 8): m.add('orgd', st, OB.gong(0.6))

    def double(m, q, f, l):
        m.add('org1', q, OB.duduk(f / 2, l * m.beat * 0.92, 0.45 if q < 56 else 0.6))
    cfg = dict(padwave='saw', padcut=1700, leadwave='saw', lead=0.22, bright=0.8, bass_pat=[(0, 1.8, 1), (2, 1.8, 1), (4, 2.8, 1)], kicks=[0, 4], claps=[], hat_step=1, hat=0.18,
               rev=(2.6, 6000), double=double, org1=0.3, org2=0.42, orgd=0.45, pad=0.7, arp=(1, [0, 2, 1, 2, 0, 1, 2], 2), pluck=0.4, crash_bars=(8,))
    cfg.update(p or {})
    return image(280, 7, prog, mel, cfg, extra)


@song('sketch_ch8_blood_c')
def sketch_ch8_blood_c(p=None):
    """C 聖杯の間：イの和声的短音階（ソ♯）・12拍（12/8・8分＝216）・8小節。聖杯の台が並ぶ洞の奥。重く揺れる12拍。
    【進行と感情】i–iv–♭VI–V ／ i–♭II（B♭）–iv–V：ゆっくり揺れながら、♭II（B♭）の暗い光で不気味に。最後は V（E）の導音 G♯ で張りつめる
    【旋律】葦笛とシンセが低く絡む（葦笛が主旋律、シンセが3度上で遅れて追う）。増2度（F→G♯）の妖しい動き
    【音色】三角波のパッド・ノコギリ波のベース・三角波のはじき（3つずつ）。8章の楽器：大銅鑼（2小節ごとにふくらむ）・修行僧の詠唱（「オ」の和音）・葦笛・大太鼓（1拍目と7拍目）・胸を叩く音（4拍目と10拍目）"""
    import make_bgm as OB
    prog = ['Am', 'Dm', 'F', 'E', 'Am', 'Bb', 'Dm', 'E']
    mel = [(0, 'E5', 3), (3, 'C5', 3), (6, 'B4', 3), (9, 'A4', 3), (12, 'D5', 3), (15, 'F5', 3), (18, 'E5', 3), (21, 'D5', 3), (24, 'C5', 3), (27, 'A4', 3), (30, 'F5', 6),
           (36, 'G#4', 3), (39, 'B4', 3), (42, 'E5', 6), (48, 'A5', 3), (51, 'E5', 3), (54, 'C5', 6), (60, 'D5', 3), (63, 'F5', 3), (66, 'Bb5', 6), (72, 'A5', 3), (75, 'F5', 3), (78, 'D5', 6),
           (84, 'F5', 3), (87, 'G#5', 3), (90, 'B5', 3), (93, 'G#5', 3)]

    def extra(m, b, st, cf, cn):
        m.add('orgd', st, OB.temple_drum(1.0)); m.add('orgd', st + 6, OB.temple_drum(0.7))
        for q in (3, 9): m.add('orgd', st + q, OB.body_slap(0.6), pan=0.1)
        for j, f in enumerate(cf): m.add('org2', st, OB.monk_chant(f, 11.6 * m.beat, 0.4, 'o', 4, 0.3 if j == 0 else 0.0), pan=(-0.3, 0.0, 0.3)[j % 3])
        if b % 2 == 0: m.add('orgd', st, OB.gong(0.6))

    def double(m, q, f, l):
        m.add('org1', q, OB.duduk(f, l * m.beat * 0.95, 1.0))
        m.add('org2', q + 1.5, v_lead2(f * 1.26, l * m.beat * 0.9, 0.5, 'saw', 0.75), pan=0.3)
    cfg = dict(padwave='tri', padcut=1800, leadwave='tri', lead=0.0, bright=0.8, bass_pat=[(0, 5.5, 1), (6, 5.5, 1)], kicks=[0, 6], claps=[], hat_step=3, hat=0.15,
               rev=(3.0, 5500), dly_beats=3, double=double, org1=0.32, org2=0.42, orgd=0.45, pad=0.8, arp=(1, [0, 1, 2], 2), pluck=0.35, crash_bars=(4,))
    cfg.update(p or {})
    return image(216, 12, prog, mel, cfg, extra)



# ── 8章ステージ9〜10（血の泉・聖杯の間）の戦闘（2026-11-10 開発者が選んだ：案B 血の契約）──
BL8_PROG = ['C#m', 'C#m', 'A', 'G#', 'C#m', 'C#m', 'F#m', 'G#', 'A', 'B', 'C#m', 'C#m', 'F#m', 'A', 'G#', 'G#']
BL8_TOPS = [['G#4', 'C#5', 'E5'], ['E5', 'D#5', 'C#5'], ['C#5', 'E5', 'A5'], ['G#5', 'B#4', 'D#5'], ['G#4', 'C#5', 'E5'], ['G#5', 'E5', 'C#5'], ['A4', 'C#5', 'F#5'], ['F#5', 'D#5', 'B#4'],
            ['A5', 'E5', 'C#5'], ['B5', 'F#5', 'D#5'], ['E5', 'G#5', 'C#6'], ['B5', 'G#5', 'E5'], ['F#5', 'A5', 'C#6'], ['C#6', 'A5', 'E5'], ['D#5', 'G#5', 'B#5'], ['G#5', 'D#5', 'B#4']]
BL8_DEEP_PROG = ['F#m', 'F#m', 'D', 'D', 'F#m', 'D', 'A', 'G#']   # 契約の深み（D＝嬰ハ短調の ♭II、いちばん暗い和音）
BL8_DEEP = [(0, 'C#5', 4), (4, 'A4', 3), (7, 'F#5', 7), (14, 'F#5', 4), (18, 'A5', 3), (21, 'D5', 7), (28, 'C#5', 4), (32, 'F#5', 3), (35, 'A5', 7), (42, 'E5', 4), (46, 'C#5', 3), (49, 'B#4', 4), (53, 'D#5', 3)]


@song('bgm_battle_ch8_blood')
def bgm_battle_ch8_blood(p=None):
    """血の契約（8章ステージ9〜10 血の泉・聖杯の間）：嬰ハの短調・7拍子（2＋2＋3。8分＝280）・40小節（約60秒）。血を代償にする儀式の拍子。修行僧が短い音で拍を唱え続け、シンセの細かい音型が止まらずに回る。
    【進行と感情】
      前奏 1〜4    i–i–♭VI–V：短く唱える詠唱と胸を叩く音。旋律はまだ無い
      A    5〜20   i–i–♭VI–V ／ i–i–iv–V ／ ♭VI–♭VII–i–i ／ iv–♭VI–V–V：同じ型をくり返す儀式。V（G♯）で毎回締め付ける
      深み 21〜28  iv–iv–♭II–♭II ／ iv–♭II–♭VI–V：♭II（D）の最も暗い響き。葦笛が高く長い音で歌い、詠唱は「ウ」で長く支える（契約の深み）
      A′  29〜40  A の後半12小節。V（G♯）で締め付けたまま頭へ
    【旋律】シンセの主旋律（暗め）が2＋2＋3の頭に合わせて動き、葦笛が1オクターブ下で寄り添う。深みでは葦笛が主役になり、F♯5→A5 と高く留まる
    【音色】暗いスーパーソウ・三角波の8分のはじき（2＋2＋3）・ノコギリ波のベース。8章の楽器：修行僧の詠唱（短い音で拍を唱える／深みは長く）・胸を叩く音（2＋2＋3の頭）・大太鼓・大銅鑼・葦笛"""
    import make_bgm as OB
    prog = BL8_PROG[:4] + BL8_PROG + BL8_DEEP_PROG + BL8_PROG[4:]
    shape = [(0, 0, 2), (2, 1, 2), (4, 2, 3)]
    mel = []
    for b in range(16):
        for (q, k, l) in shape: mel.append((28 + b * 7 + q, BL8_TOPS[b][k], l))
    for i, b in enumerate(range(4, 16)):
        for (q, k, l) in shape: mel.append((196 + i * 7 + q, BL8_TOPS[b][k], l))

    def extra(m, b, st, cf, cn):
        deep = 20 <= b < 28
        m.add('orgd', st, OB.temple_drum(1.0)); m.add('orgd', st + 4, OB.temple_drum(0.7))
        for q in (0, 2, 4): m.add('orgd', st + q, OB.body_slap((0.8 if q == 0 else 0.6) * (0.8 if b < 4 else 1.0)), pan=0.1)
        if deep:
            for j, f in enumerate(cf): m.add('org2', st, OB.monk_chant(f, 6.8 * m.beat, 0.28, 'u', 4, 0.3 if j == 0 else 0.0), pan=(-0.3, 0.0, 0.3)[j % 3])
        else:
            for q in range(7):   # 短い音で拍を唱える
                m.add('org2', st + q, OB.monk_chant(cf[0] if q in (0, 2, 4) else cf[2], 0.8 * m.beat, (0.4 if q in (0, 2, 4) else 0.25) * (1.8 if b < 4 else 1.0), 'a', 4, 0.0), pan=-0.15 if q % 2 else 0.15)
        if b in (0, 20, 28): m.add('orgd', st, OB.gong(0.6))
        if b == 20:
            for q, nn, l in BL8_DEEP: m.add('org1', st + q, OB.duduk(hz(nn), l * m.beat * 0.95, 0.5))

    def double(m, q, f, l): m.add('org1', q, OB.duduk(f / 2, l * m.beat * 0.92, 0.5))
    cfg = dict(padwave='saw', padcut=1700, leadwave='saw', lead=0.22, bright=0.8, bass_pat=[(0, 1.8, 1), (2, 1.8, 1), (4, 2.8, 1)], kicks=[0, 4], claps=[], hat_step=1, hat=0.18,
               rev=(2.6, 6000), double=double, org1=0.3, org2=0.42, orgd=0.45, pad=0.7, arp=(1, [0, 2, 1, 2, 0, 1, 2], 2), pluck=0.4, crash_bars=(4, 20, 28))
    cfg.update(p or {})
    return image(280, 7, prog, mel, cfg, extra)



# ━━━━━━━━━━ 8章ステージ4のボス「司祭2人」の試作（2026-11-10 開発者：信仰心のある、教会の雰囲気。男声合唱）。誓いの重み（3拍子・96）から2秒で入れ替わり、3拍子は使わない ━━━━━━━━━━
def v_organ(freqs, dur, vel=1.0):
    """パイプオルガン（シンセ）：矩形波（8フィート）・ノコギリ波を1オクターブ上（4フィート）・矩形波を1オクターブ下（16フィート）で重ね、息のように少し揺らす。出だしと終わりはパイプのように短く"""
    n = int((dur + 0.3) * SR); t = np.arange(n) / SR
    L = np.zeros(n); R = np.zeros(n)
    for k, f in enumerate(freqs):
        x = square(f, n, 0.5) * 0.45 + saw(f * 2, n) * 0.18 + square(f / 2, n, 0.5) * 0.3
        x *= 1 + 0.03 * np.sin(2 * np.pi * 5.8 * t + k)
        p = (k / max(1, len(freqs) - 1) * 2 - 1) * 0.5
        L += x * np.sqrt((1 - p) / 2); R += x * np.sqrt((1 + p) / 2)
    env = adsr(n, 0.04, 0.1, 1.0, 0.18, dur) * vel / len(freqs)
    return tame(lowpass(L * env, 2600, 0.7), 6), tame(lowpass(R * env, 2600, 0.7), 6)


def p_church_bell(f, vel=1.0):
    """教会の鐘：三角波の、短3度（1.2倍）の鳴りが目立つ鐘の響き。長く残る"""
    n = int(3.5 * SR); t = np.arange(n) / SR
    x = tri(f, n) + tri(f * 1.2, n) * 0.6 * np.exp(-t / 1.4) + tri(f * 1.5, n) * 0.3 * np.exp(-t / 0.9) + tri(f * 2.0, n) * 0.4 * np.exp(-t / 0.7) + tri(f * 2.6, n) * 0.15 * np.exp(-t / 0.3)
    x[:int(0.01 * SR)] += lp(noise(int(0.01 * SR)), 2000) * 0.4
    return tame(lowpass(x, 3000), 8) * np.exp(-t / 1.6) * vel


def male_choir(m, track, q, f, dur, vel=1.0, vowel='a', parts=(1.0, 0.5), pan=0.0):
    """男声合唱：同じ旋律を、テノール（f）とバス（f の 1/2）など指定の高さで重ねて唱える（修行僧の詠唱の声を合唱に）"""
    import make_bgm as OB
    for k, r in enumerate(parts):
        m.add(track, q, OB.monk_chant(f * r, dur, vel * (1.0 if k == 0 else 0.8), vowel, 6, 0.0), pan=pan + (-0.2, 0.2, 0.0)[k % 3])


@song('sketch_ch8_boss4_a')
def sketch_ch8_boss4_a(p=None):
    """A 二人の司祭の聖歌：イの短調・132・4拍子・12小節。男声合唱がテノールとバスのオクターブで、力強く聖歌を唱える。下で止まらないベースの8分と大太鼓、オルガンが和音を支える。
    【進行と感情】i–i–♭VI–♭VII ／ i–i–iv–V ／ ♭VI–♭VII–i–V：教会の厳しさと、信仰の揺るがなさ。V は長調（E）で毎回張りつめる
    【旋律】4分音符で同じ音を2つ唱えてから動く（聖歌の唱え方）。2回目は1つ上から（C5）、最後は E5 へ跳ね上がって頭へ
    【音色】パイプオルガン（シンセ）・ノコギリ波のベースの8分・三角波の8分のはじき（暗め）。8章の楽器：男声合唱（修行僧の声）・大太鼓（1・3拍）・胸を叩く音（2・4拍）・大銅鑼・大ラッパ"""
    import make_bgm as OB
    prog = ['Am', 'Am', 'F', 'G', 'Am', 'Am', 'Dm', 'E', 'F', 'G', 'Am', 'E']
    mel = [(0, 'A4', 1), (1, 'A4', 1), (2, 'C5', 1), (3, 'B4', 1), (4, 'A4', 2), (6, 'E4', 2), (8, 'F4', 1), (9, 'A4', 1), (10, 'C5', 1), (11, 'D5', 1), (12, 'B4', 2), (14, 'G4', 2),
           (16, 'C5', 1), (17, 'C5', 1), (18, 'E5', 1), (19, 'D5', 1), (20, 'C5', 2), (22, 'A4', 2), (24, 'D5', 1), (25, 'F5', 1), (26, 'E5', 1), (27, 'D5', 1), (28, 'B4', 2), (30, 'G#4', 2),
           (32, 'A4', 1), (33, 'C5', 1), (34, 'F5', 2), (36, 'D5', 1), (37, 'G5', 1), (38, 'F5', 1), (39, 'D5', 1), (40, 'E5', 2), (42, 'C5', 2), (44, 'B4', 2), (46, 'E5', 2)]

    def extra(m, b, st, cf, cn):
        m.add('pad', st, v_organ([f * 2 for f in cf], 3.9 * m.beat, 1.0))
        for q in (0, 2): m.add('orgd', st + q, OB.temple_drum(1.0 if q == 0 else 0.8))
        for q in (1, 3): m.add('orgd', st + q, OB.body_slap(0.8), pan=0.1)
        if b % 4 == 0: m.add('orgd', st, OB.gong(0.7)); m.add('org2', st, OB.dungchen(cf[0] / 2, 3.8 * m.beat, 0.5))

    def double(m, q, f, l): male_choir(m, 'org1', q, f / 2, l * m.beat * 0.95, 1.0, 'a', (1.0, 0.5))
    cfg = dict(padwave='saw', padcut=1500, leadwave='saw', lead=0.08, bright=0.8, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], kicks=[0, 2], claps=[], hat_step=0.5, hat=0.18,
               rev=(3.0, 6000), double=double, org1=0.5, org2=0.4, orgd=0.45, pad=0.55, duck_pad=0.15, arp=(0.5, [0, 1, 2, 1], 2), pluck=0.35, crash_bars=(4, 8), bass=0.28)
    cfg.update(p or {})
    return image(132, 4, prog, mel, cfg, extra)


@song('sketch_ch8_boss4_b')
def sketch_ch8_boss4_b(p=None):
    """B 祈りと裁き：ホの短調・6拍子（8分＝288）・12小節。二人の司祭の掛け合い：1小節ごとに、テノールの合唱（一人目）とバスの合唱（二人目）が交互に唱える。オルガンが和音を長く。
    【進行と感情】i–i–♭VI–♭VII ／ i–i–iv–V ／ ♭VI–♭VII–i–V：祈る声と裁く声。V（B）で張りつめて頭へ
    【旋律】テノールは「長・短・長」で上から下り（祈り）、バスは低く上がって答える（裁き）。後半はテノールが E5 まで上がる
    【音色】パイプオルガン（シンセ）・暗いスーパーソウ・三角波のはじき・ノコギリ波のベース。8章の楽器：男声合唱（テノール・バス）・大太鼓（1・4拍）・胸を叩く音（3・6拍）・大銅鑼"""
    import make_bgm as OB
    prog = ['Em', 'Em', 'C', 'D', 'Em', 'Em', 'Am', 'B', 'C', 'D', 'Em', 'B']
    ten = [['B4', 'G4', 'E4'], ['B4', 'C5', 'A4'], ['G4', 'B4', 'E5'], ['C5', 'B4', 'A4'], ['G4', 'C5', 'E5'], ['G4', 'B4', 'E5']]
    bas = [['E3', 'G3', 'B3'], ['D3', 'F#3', 'A3'], ['E3', 'D3', 'B2'], ['B2', 'D#3', 'F#3'], ['F#3', 'A3', 'D3'], ['F#3', 'D#3', 'B2']]
    shape = [(0, 2), (2, 1), (3, 3)]
    mel = []

    def extra(m, b, st, cf, cn):
        m.add('pad', st, v_organ([f * 2 for f in cf], 5.9 * m.beat, 1.0))
        m.add('orgd', st, OB.temple_drum(1.0)); m.add('orgd', st + 3, OB.temple_drum(0.75))
        for q in (2, 5): m.add('orgd', st + q, OB.body_slap(0.75), pan=0.1)
        notes = (ten if b % 2 == 0 else bas)[b // 2]
        for (q, l), nn in zip(shape, notes):
            if b % 2 == 0: male_choir(m, 'org1', st + q, hz(nn), l * m.beat * 0.95, 1.0, 'a', (0.5, 0.25), pan=-0.15)   # 一人目：テノール
            else: male_choir(m, 'org2', st + q, hz(nn), l * m.beat * 0.95, 1.1, 'o', (1.0, 0.5), pan=0.15)   # 二人目：バス
        if b in (0, 8): m.add('orgd', st, OB.gong(0.7))
    cfg = dict(padwave='saw', padcut=1500, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 2.8, 1), (3, 2.8, 1)], kicks=[0, 3], claps=[], hat_step=1, hat=0.18,
               rev=(3.0, 6000), dly_beats=3, org1=0.5, org2=0.5, orgd=0.45, pad=0.55, duck_pad=0.15, arp=(1, [0, 1, 2, 1, 2, 1], 2), pluck=0.35, crash_bars=(8,))
    cfg.update(p or {})
    return image(288, 6, prog, mel, cfg, extra)


@song('sketch_ch8_boss4_c')
def sketch_ch8_boss4_c(p=None):
    """C 祭壇の誓い：トの短調・5拍子（3＋2・144）・12小節。合唱が旋律と、その5度下・1オクターブ下を重ねて唱える（中世の聖歌の、うつろで厳かな響き）。下で8分のベースが止まらず、小節の頭で教会の鐘。
    【進行と感情】i–i–♭VI–♭VII ／ i–iv–V–V ／ ♭VI–♭VII–i–V：祭壇の前での誓いの厳しさ。V（D）に留まって張りつめる
    【旋律】3＋2に合わせた「長・短・長」。少しずつ高くなり（D5→F5→A5）、後半で B♭5 に届いて F♯5（導音）に長く留まる
    【音色】パイプオルガン（シンセ）・ノコギリ波のベースの8分・三角波のはじき。教会の鐘（シンセの試作）。8章の楽器：男声合唱（5度と1オクターブの重ね）・大太鼓（3＋2の頭）・胸を叩く音・大銅鑼・大ラッパ"""
    import make_bgm as OB
    prog = ['Gm', 'Gm', 'Eb', 'F', 'Gm', 'Cm', 'D', 'D', 'Eb', 'F', 'Gm', 'D']
    mel = [(0, 'G4', 2), (2, 'Bb4', 1), (3, 'D5', 2), (5, 'C5', 2), (7, 'Bb4', 1), (8, 'A4', 2), (10, 'Bb4', 2), (12, 'G4', 1), (13, 'Eb5', 2), (15, 'D5', 2), (17, 'C5', 1), (18, 'F5', 2),
           (20, 'D5', 2), (22, 'G5', 1), (23, 'F5', 2), (25, 'Eb5', 2), (27, 'D5', 1), (28, 'C5', 2), (30, 'D5', 2), (32, 'F#5', 1), (33, 'A5', 2), (35, 'F#5', 5),
           (40, 'G5', 2), (42, 'Eb5', 1), (43, 'Bb4', 2), (45, 'C5', 2), (47, 'F5', 1), (48, 'A5', 2), (50, 'Bb5', 2), (52, 'A5', 1), (53, 'G5', 2), (55, 'F#5', 5)]

    def extra(m, b, st, cf, cn):
        m.add('pad', st, v_organ([f * 2 for f in cf], 4.9 * m.beat, 1.0))
        m.add('orgd', st, OB.temple_drum(1.0)); m.add('orgd', st + 3, OB.temple_drum(0.75))
        for q in (2, 4): m.add('orgd', st + q, OB.body_slap(0.7), pan=0.1)
        m.add('org2', st, p_church_bell(cf[0] * 2, 0.6), pan=0.35)
        if b % 4 == 0: m.add('orgd', st, OB.gong(0.6)); m.add('org2', st, OB.dungchen(cf[0] / 2, 4.8 * m.beat, 0.45))

    def double(m, q, f, l): male_choir(m, 'org1', q, f / 2, l * m.beat * 0.95, 1.0, 'a', (1.0, 2 / 3, 0.5))   # 旋律・5度下・1オクターブ下
    cfg = dict(padwave='saw', padcut=1500, leadwave='saw', lead=0.08, bright=0.8, bass_pat=[(q * 0.5, 0.45, 1) for q in range(10)], kicks=[0, 3], claps=[], hat_step=1, hat=0.18,
               rev=(3.0, 6000), double=double, org1=0.45, org2=0.4, orgd=0.45, pad=0.55, duck_pad=0.15, arp=(0.5, [0, 1, 2, 1, 2], 2), pluck=0.35, crash_bars=(4, 8), bass=0.28)
    cfg.update(p or {})
    return image(144, 5, prog, mel, cfg, extra)



# ── 8章ステージ4のボス「司祭2人」（2026-11-10 開発者が選んだ：案A 二人の司祭の聖歌）──
B84_CHANT = [(0, 'A4', 1), (1, 'A4', 1), (2, 'C5', 1), (3, 'B4', 1), (4, 'A4', 2), (6, 'E4', 2), (8, 'F4', 1), (9, 'A4', 1), (10, 'C5', 1), (11, 'D5', 1), (12, 'B4', 2), (14, 'G4', 2),
             (16, 'C5', 1), (17, 'C5', 1), (18, 'E5', 1), (19, 'D5', 1), (20, 'C5', 2), (22, 'A4', 2), (24, 'D5', 1), (25, 'F5', 1), (26, 'E5', 1), (27, 'D5', 1), (28, 'B4', 2), (30, 'G#4', 2),
             (32, 'A4', 1), (33, 'C5', 1), (34, 'F5', 2), (36, 'D5', 1), (37, 'G5', 1), (38, 'F5', 1), (39, 'D5', 1), (40, 'E5', 2), (42, 'C5', 2), (44, 'B4', 2), (46, 'E5', 2)]
B84_PROG = ['Am', 'Am', 'F', 'G', 'Am', 'Am', 'Dm', 'E', 'F', 'G', 'Am', 'E']
B84_DUO_PROG = ['Dm', 'Dm', 'Am', 'Am', 'F', 'G', 'E', 'E']
B84_DUO = [('t', [(0, 'D5', 1), (1, 'F5', 1), (2, 'A5', 2)]), ('b', [(0, 'A3', 1), (1, 'F3', 1), (2, 'D3', 2)]), ('t', [(0, 'C6', 1), (1, 'B5', 1), (2, 'A5', 2)]), ('b', [(0, 'E3', 1), (1, 'A3', 1), (2, 'C4', 2)]),
           ('t', [(0, 'A5', 1), (1, 'C6', 1), (2, 'F5', 2)]), ('b', [(0, 'D3', 1), (1, 'B2', 1), (2, 'G2', 2)]), ('t', [(0, 'G#5', 1), (1, 'B5', 1), (2, 'E6', 2)]), ('b', [(0, 'E3', 1), (1, 'G#3', 1), (2, 'B3', 2)])]


@song('bgm_boss_ch8_s4')
def bgm_boss_ch8_s4(p=None):
    """二人の司祭の聖歌（8章ステージ4のボス 司祭2人）：イの短調・132・4拍子・32小節（約58秒）。信仰心のある教会の雰囲気。男声合唱がテノールとバスのオクターブで力強く聖歌を唱え、下で止まらないベースの8分と大太鼓、パイプオルガンが和音を支える。
    誓いの重み（3拍子・96）から2秒で入れ替わり、4拍子の速い刻みに変わる。
    【進行と感情】
      前奏 1〜4      i–i–♭VI–♭VII：オルガンと合唱のハミング、大太鼓（司祭が現れる）
      聖歌 5〜16     i–i–♭VI–♭VII ／ i–i–iv–V ／ ♭VI–♭VII–i–V：教会の厳しさと、信仰の揺るがなさ。V は長調（E）で毎回張りつめる
      二人の司祭 17〜24 iv–iv–i–i–♭VI–♭VII–V–V：1小節ごとに一人目（テノール）が問い、二人目（バス）が答える（二人の連携）
      頂点 25〜32    聖歌の前半8小節を、合唱が5度も重ねて厚く、シンセも重ねる。V（E）から頭へ
    【旋律】4分音符で同じ音を2つ唱えてから動く（聖歌の唱え方）。2回目は1つ上から（C5）、最後は E5 へ跳ね上がる。二人の司祭では、テノールが上へ、バスが下へ
    【音色】パイプオルガン（シンセ）・ノコギリ波のベースの8分・三角波の8分のはじき（暗め）。8章の楽器：男声合唱（修行僧の声）・大太鼓（1・3拍）・胸を叩く音（2・4拍）・大銅鑼・大ラッパ。教会の鐘（二人の司祭）"""
    import make_bgm as OB
    prog = B84_PROG[:4] + B84_PROG + B84_DUO_PROG + B84_PROG[:8]
    mel = [(80 + q, nn, l) for q, nn, l in B84_CHANT if q < 32]   # 頂点だけシンセも重ねる

    def extra(m, b, st, cf, cn):
        sec = 'intro' if b < 4 else 'chant' if b < 16 else 'duo' if b < 24 else 'top'
        m.add('pad', st, v_organ([f * 2 for f in cf], 3.9 * m.beat, 1.0))
        for q in (0, 2): m.add('orgd', st + q, OB.temple_drum((1.0 if q == 0 else 0.8) * (0.85 if sec == 'intro' else 1.0)))
        for q in (1, 3): m.add('orgd', st + q, OB.body_slap(0.8), pan=0.1)
        if b in (0, 4, 16, 24): m.add('orgd', st, OB.gong(0.7)); m.add('org2', st, OB.dungchen(cf[0] / 2, 3.8 * m.beat, 0.5))
        if sec == 'intro':
            for j, f in enumerate(cf): m.add('org1', st, OB.monk_chant(f, 3.9 * m.beat, 0.7, 'o', 4, 0.3 if j == 0 else 0.0), pan=(-0.3, 0.0, 0.3)[j % 3])
        if sec == 'duo':
            who, notes = B84_DUO[b - 16]
            for q, nn, l in notes:
                if who == 't': male_choir(m, 'org1', st + q, hz(nn) / 2, l * m.beat * 0.95, 0.75, 'a', (1.0, 0.5), pan=-0.2)   # 一人目：テノール
                else: male_choir(m, 'org2', st + q, hz(nn), l * m.beat * 0.95, 1.2, 'o', (1.0, 0.5), pan=0.2)   # 二人目：バス
            if b % 2 == 0: m.add('org2', st, p_church_bell(cf[0] * 2, 0.5), pan=0.35)
        if b == 4:
            for q, nn, l in B84_CHANT: male_choir(m, 'org1', st + q, hz(nn) / 2, l * m.beat * 0.95, 1.0, 'a', (1.0, 0.5))
        if b == 24:
            for q, nn, l in B84_CHANT:
                if q < 32: male_choir(m, 'org1', st + q, hz(nn) / 2, l * m.beat * 0.95, 1.0, 'a', (1.0, 2 / 3, 0.5))

    cfg = dict(padwave='saw', padcut=1500, leadwave='saw', lead=0.12, bright=0.8, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], kicks=[0, 2], claps=[], hat_step=0.5, hat=0.18,
               rev=(3.0, 6000), org1=0.5, org2=0.4, orgd=0.45, pad=0.55, duck_pad=0.15, arp=(0.5, [0, 1, 2, 1], 2), pluck=0.35, crash_bars=(4, 16, 24), bass=0.28)
    cfg.update(p or {})
    return image(132, 4, prog, mel, cfg, extra)



# ━━━━━━━━━━ 8章ステージ8のボス「大司教と枢機卿」の試作（2026-11-10 開発者：力強い連携と、神への冒涜への怒り。力を持つ者が多くの信徒や弱き者を一方的に倒すことがこの宗教の大いなるタブーで、虐殺を止める覚悟と力強さ。楽器は章にとらわれず増やしてよい）。
#   白き前庭の行進（ゆっくりした4拍子・76）から2秒で入れ替わる ━━━━━━━━━━
@song('sketch_ch8_boss8_a')
def sketch_ch8_boss8_a(p=None):
    """A 怒りの日：ニの短調・152・4拍子・12小節。中世から伝わる聖歌「怒りの日（ディエス・イレ）」の旋律（ファ・ミ・ファ・レ・ミ・ド・レ・レ）を主題にした、冒涜への怒り。
    【進行と感情】i–♭VII–i–V ／ ♭VI–♭VII–iv–V ／ i–♭VII–i–V：怒りの主題を、V（A）の長調で何度も突きつける
    【旋律】前半は「怒りの日」の旋律そのもの。続きは B♭5 まで上がって怒りを広げ、最後に主題を1オクターブ上で叫ぶ
    【音色】パイプオルガン（シンセ）・三角波の16分のはじき（止まらない）・ノコギリ波のベース。男声合唱（主題）・トロンボーン（5章・主題を1オクターブ下で）・ティンパニ（5章・1と3拍）・戦太鼓（3章・1拍目）・小太鼓（4章・場面の前の連打）・大銅鑼"""
    import make_bgm as OB
    prog = ['Dm', 'C', 'Dm', 'A', 'Bb', 'C', 'Gm', 'A', 'Dm', 'C', 'Dm', 'A']
    m1 = [(0, 'F5', 1), (1, 'E5', 1), (2, 'F5', 1), (3, 'D5', 1), (4, 'E5', 1), (5, 'C5', 1), (6, 'D5', 2), (8, 'F5', 1), (9, 'F5', 1), (10, 'G5', 1), (11, 'F5', 1), (12, 'E5', 1), (13, 'D5', 1), (14, 'C#5', 1), (15, 'E5', 1)]
    mel = m1 + [(16, 'D5', 1), (17, 'F5', 1), (18, 'Bb5', 2), (20, 'A5', 1), (21, 'G5', 1), (22, 'E5', 2), (24, 'G5', 1), (25, 'F5', 1), (26, 'E5', 1), (27, 'D5', 1), (28, 'C#5', 2), (30, 'A5', 2)]
    mel += [(32 + q, nn[:-1] + str(int(nn[-1]) + 1), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        m.add('pad', st, v_organ([f * 2 for f in cf], 3.9 * m.beat, 1.0))
        for q in (0, 2): m.add('orgd', st + q, OB.timpani(cf[0], 0.7 if q == 0 else 0.55))
        m.add('orgd', st, OB.war_drum(0.7))
        for q in (1, 3): m.add('orgd', st + q, OB.body_slap(0.8), pan=0.1)
        if b in (3, 7): m.add('orgd', st + 3, OB.snare(0.35, True), pan=-0.2)
        if b in (0, 4, 8): m.add('orgd', st, OB.gong(0.7))

    def double(m, q, f, l):
        hi = q >= 32
        male_choir(m, 'org1', q, f / (4 if hi else 2), l * m.beat * 0.92, 1.0, 'a', (1.0, 0.5) if not hi else (2.0, 1.0, 0.5))
        m.add('org2', q, OB.trombone(f / (4 if hi else 2), l * m.beat * 0.92, 0.5), pan=-0.2)
    cfg = dict(padwave='saw', padcut=1700, leadwave='saw', lead=0.1, bright=0.8, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], kicks=[0, 2], claps=[], hat_step=0.5, hat=0.2,
               rev=(2.8, 6500), double=double, org1=0.45, org2=0.4, orgd=0.45, pad=0.5, duck_pad=0.15, arp=(0.25, [0, 1, 2, 1], 2), pluck=0.32, crash_bars=(4, 8), bass=0.28)
    cfg.update(p or {})
    return image(152, 4, prog, mel, cfg, extra)


@song('sketch_ch8_boss8_b')
def sketch_ch8_boss8_b(p=None):
    """B 二人の連携：トの短調・7拍子（2＋2＋3。8分＝336）・16小節。2＋2を大司教（トロンボーンとバスの合唱）が力強く打ち込み、残りの3で枢機卿（トランペット）が上へ返す。2人で1つの音型になる連携。
    【進行と感情】i–i–♭VI–♭VII ／ i–iv–V–V をくり返し、後半は ♭VI–♭VII–i–V で高く：揺るがない2人の力
    【旋律】大司教は根音と5度で打ち込み、枢機卿は和音を3つ駆け上がる。後半はシンセの主旋律が上に乗る
    【音色】パイプオルガン（シンセ）・暗いスーパーソウ・ノコギリ波のベース。トロンボーン・トランペット・ティンパニ（5章）・男声合唱（バス）・大太鼓・胸を叩く音・大銅鑼"""
    import make_bgm as OB
    prog = ['Gm', 'Gm', 'Eb', 'F', 'Gm', 'Cm', 'D', 'D'] * 2
    prog[8:] = ['Eb', 'F', 'Gm', 'D', 'Eb', 'F', 'Gm', 'D']
    mel = [(56 + b * 7 + q, nn, l) for b, row in enumerate([['G5', 'Bb5', 'D6'], ['C6', 'Bb5', 'A5'], ['Bb5', 'D6', 'G5'], ['F#5', 'A5', 'D6'], ['G5', 'Eb6', 'D6'], ['C6', 'A5', 'F5'], ['G5', 'Bb5', 'D6'], ['D6', 'A5', 'F#5']])
           for q, nn, l in zip((0, 2, 4), row, (2, 2, 3))]

    def extra(m, b, st, cf, cn):
        m.add('pad', st, v_organ([f * 2 for f in cf], 6.8 * m.beat, 1.0))
        for q, f in ((0, cf[0]), (2, cf[2] / 2)):   # 大司教：2＋2
            m.add('org1', st + q, OB.trombone(f, 1.8 * m.beat, 0.5), pan=-0.3)
            male_choir(m, 'org1', st + q, f, 1.8 * m.beat, 0.8, 'o', (1.0, 0.5), pan=-0.2)
            m.add('orgd', st + q, OB.temple_drum(1.0 if q == 0 else 0.8))
        for k, q in enumerate((4, 5, 6)):   # 枢機卿：3で上へ返す
            m.add('org2', st + q, OB.trumpet(cf[k] * 4, 0.9 * m.beat, 0.4), pan=0.3)
        m.add('orgd', st + 4, OB.body_slap(0.9), pan=0.1)
        m.add('orgd', st, OB.timpani(cf[0], 0.6))
        if b in (0, 8): m.add('orgd', st, OB.gong(0.7))
    cfg = dict(padwave='saw', padcut=1700, leadwave='saw', lead=0.22, bright=0.8, bass_pat=[(0, 1.8, 1), (2, 1.8, 1), (4, 2.8, 1)], kicks=[0, 4], claps=[], hat_step=1, hat=0.18,
               rev=(2.6, 6500), org1=0.4, org2=0.4, orgd=0.45, pad=0.5, duck_pad=0.15, crash_bars=(8,))
    cfg.update(p or {})
    return image(336, 7, prog, mel, cfg, extra)


@song('sketch_ch8_boss8_c')
def sketch_ch8_boss8_c(p=None):
    """C 虐殺を止める覚悟：ホの短調・6拍子（8分＝300）・12小節。悲壮で力強い賛歌。弱き者を守るために立つ二人の覚悟。
    【進行と感情】i–♭VI–♭III–♭VII ／ i–♭VI–iv–V ／ ♭VI–♭VII–i–V：短調の中の気高さ。V（B）で張りつめて頭へ
    【旋律】男声合唱が大きく歌う。上へ広がる（E5→G5→B5→C6）覚悟の線、最後は D♯5（導音）に長く留まる
    【音色】パイプオルガン（シンセ）・暗いスーパーソウ・ノコギリ波のベース。男声合唱（主旋律）・金管の角笛（3章・対旋律の長い音）・弦のトレモロ（1章）・ティンパニ（5章・1と4拍）・戦太鼓（3章）・大銅鑼"""
    import make_bgm as OB
    prog = ['Em', 'C', 'G', 'D', 'Em', 'C', 'Am', 'B', 'C', 'D', 'Em', 'B']
    mel = [(0, 'E5', 3), (3, 'G5', 2), (5, 'F#5', 1), (6, 'E5', 3), (9, 'C5', 3), (12, 'D5', 2), (14, 'G5', 1), (15, 'B5', 3), (18, 'A5', 3), (21, 'F#5', 3),
           (24, 'G5', 3), (27, 'B5', 2), (29, 'A5', 1), (30, 'G5', 3), (33, 'E5', 3), (36, 'C6', 2), (38, 'B5', 1), (39, 'A5', 3), (42, 'F#5', 3), (45, 'D#5', 3),
           (48, 'E5', 2), (50, 'G5', 1), (51, 'C6', 3), (54, 'B5', 2), (56, 'A5', 1), (57, 'F#5', 3), (60, 'G5', 2), (62, 'F#5', 1), (63, 'E5', 3), (66, 'D#5', 6)]

    def extra(m, b, st, cf, cn):
        m.add('pad', st, v_organ([f * 2 for f in cf], 5.9 * m.beat, 1.0))
        m.add('org2', st, OB.tremolo(cf[2] * 2, 5.9 * m.beat, 0.3), pan=0.3)
        m.add('org2', st, OB.brass(cf[1] * 2, 5.8 * m.beat, 0.25), pan=-0.3)
        m.add('orgd', st, OB.timpani(cf[0], 0.7)); m.add('orgd', st + 3, OB.timpani(cf[0], 0.5))
        m.add('orgd', st, OB.war_drum(0.6))
        for q in (2, 5): m.add('orgd', st + q, OB.body_slap(0.7), pan=0.1)
        if b in (0, 8): m.add('orgd', st, OB.gong(0.7))

    def double(m, q, f, l): male_choir(m, 'org1', q, f / 2, l * m.beat * 0.95, 1.0, 'a', (1.0, 0.5))
    cfg = dict(padwave='saw', padcut=1700, leadwave='saw', lead=0.12, bright=0.8, bass_pat=[(0, 2.8, 1), (3, 2.8, 1)], kicks=[0, 3], claps=[], hat_step=1, hat=0.18,
               rev=(3.0, 6500), dly_beats=3, double=double, org1=0.5, org2=0.4, orgd=0.45, pad=0.5, duck_pad=0.15, arp=(1, [0, 1, 2, 1, 2, 1], 2), pluck=0.35, crash_bars=(8,))
    cfg.update(p or {})
    return image(300, 6, prog, mel, cfg, extra)



# ── 8章ステージ8のボス「大司教と枢機卿」（2026-11-10 開発者が選んだ：案B 二人の連携）──
B88_ROWS = [['G5', 'Bb5', 'D6'], ['C6', 'Bb5', 'A5'], ['Bb5', 'D6', 'G5'], ['F#5', 'A5', 'D6'], ['G5', 'Eb6', 'D6'], ['C6', 'A5', 'F5'], ['G5', 'Bb5', 'D6'], ['D6', 'A5', 'F#5']]
B88_P1 = ['Gm', 'Gm', 'Eb', 'F', 'Gm', 'Cm', 'D', 'D']
B88_P2 = ['Eb', 'F', 'Gm', 'D', 'Eb', 'F', 'Gm', 'D']
B88_RAGE_PROG = ['Cm', 'Cm', 'Ab', 'Ab', 'Eb', 'Eb', 'D', 'D']
B88_RAGE = ['G5', 'Ab5', 'C6', 'Bb5', 'G5', 'Bb5', 'A5', 'F#5']   # 怒りの長い叫び（1小節に1音）


@song('bgm_boss_ch8_s8')
def bgm_boss_ch8_s8(p=None):
    """二人の連携（8章ステージ8のボス 大司教と枢機卿）：トの短調・7拍子（2＋2＋3。8分＝336）・48小節（約60秒）。2＋2を大司教（トロンボーンとバスの合唱）が力強く打ち込み、残りの3で枢機卿（トランペット）が上へ返す。2人で1つの音型になる連携。
    力を持つ者が信徒や弱き者を一方的に倒すことへの怒りと、虐殺を止める覚悟。白き前庭の行進（ゆっくりした4拍子）から2秒で入れ替わる。
    【進行と感情】
      前奏 1〜4    i–i–♭VI–♭VII：大司教だけが打ち込む
      連携 5〜20   i–i–♭VI–♭VII–i–iv–V–V ／ ♭VI–♭VII–i–V…：枢機卿のトランペットが加わり、シンセの主旋律が乗る
      怒り 21〜28  iv–iv–♭II の代わりの ♭VI（A♭）–♭VI–♭III–♭III–V–V：合唱が「ア」で怒りの和音を長く叫び、ティンパニが連打（冒涜への怒り）
      頂点 29〜44  連携と主旋律に、合唱も主旋律で重なる（虐殺を止める覚悟）
      45〜48       連携だけに戻って頭へ
    【旋律】大司教は根音と5度で打ち込み、枢機卿は和音を3つ駆け上がる。主旋律は2＋2＋3の頭で動き、D6 へ届く。怒りでは1小節に1音の長い叫び（G5→A♭5→C6）
    【音色】パイプオルガン（シンセ）・暗いスーパーソウ・ノコギリ波のベース。トロンボーン・トランペット・ティンパニ（5章）・男声合唱・大太鼓・胸を叩く音・大銅鑼"""
    import make_bgm as OB
    prog = B88_P1[:4] + B88_P1 + B88_P2 + B88_RAGE_PROG + B88_P2 + B88_P2 + B88_P1[:2] + ['D', 'D']
    mel = []
    for base_bar, rows in ((4, B88_ROWS), (12, B88_ROWS), (28, B88_ROWS), (36, B88_ROWS), (44, B88_ROWS[:4])):
        for i, row in enumerate(rows):
            for q, nn, l in zip((0, 2, 4), row, (2, 2, 3)): mel.append(((base_bar + i) * 7 + q, nn, l))

    def extra(m, b, st, cf, cn):
        sec = 'intro' if b < 4 else 'duo' if b < 20 else 'rage' if b < 28 else 'top' if b < 44 else 'out'
        m.add('pad', st, v_organ([f * 2 for f in cf], 6.8 * m.beat, 1.0))
        g = 0.75 if sec == 'rage' else (1.5 if sec == 'intro' else 1.0)
        for q, f in ((0, cf[0]), (2, cf[2] / 2)):   # 大司教：2＋2
            m.add('org1', st + q, OB.trombone(f, 1.8 * m.beat, 0.5 * g), pan=-0.3)
            male_choir(m, 'org1', st + q, f, 1.8 * m.beat, 0.8 * g, 'o', (1.0, 0.5), pan=-0.2)
            m.add('orgd', st + q, OB.temple_drum(1.0 if q == 0 else 0.8))
        if sec != 'intro':
            for k, q in enumerate((4, 5, 6)):   # 枢機卿：3で上へ返す
                m.add('org2', st + q, OB.trumpet(cf[k] * 4, 0.9 * m.beat, 0.4 * g), pan=0.3)
                if sec == 'top': m.add('org2', st + q, OB.trumpet(cf[k] * 8, 0.9 * m.beat, 0.18), pan=0.4)
        m.add('orgd', st + 4, OB.body_slap(0.9), pan=0.1)
        m.add('orgd', st, OB.timpani(cf[0], 0.6))
        if sec == 'rage':
            for q in range(7): m.add('orgd', st + q, OB.timpani(cf[0], 0.35 + 0.05 * (q % 2)))   # 連打
            male_choir(m, 'org1', st, hz(B88_RAGE[b - 20]) / 2, 6.6 * m.beat, 0.6, 'a', (1.0, 0.5, 2 / 3), pan=0.0)
        if b in (0, 4, 20, 28, 44): m.add('orgd', st, OB.gong(0.7))

    def double(m, q, f, l):
        if 28 * 7 <= q < 44 * 7: male_choir(m, 'org1', q, f / 2, l * m.beat * 0.92, 0.45, 'a', (1.0, 0.5))   # 頂点：合唱も主旋律で
    cfg = dict(padwave='saw', padcut=1700, leadwave='saw', lead=0.22, bright=0.8, bass_pat=[(0, 1.8, 1), (2, 1.8, 1), (4, 2.8, 1)], kicks=[0, 4], claps=[], hat_step=1, hat=0.18,
               rev=(2.6, 6500), double=double, org1=0.4, org2=0.4, orgd=0.45, pad=0.5, duck_pad=0.15, crash_bars=(4, 20, 28, 44))
    cfg.update(p or {})
    return image(336, 7, prog, mel, cfg, extra)



# ━━━━━━━━━━ 8章ステージ12のボス「教皇」の試作（2026-11-10 開発者：教皇を讃えるような、合唱感の強い曲。残りの信者を逃がし、1人と少数で戦う。自身が強大なダメージを負っても止まらず攻め続ける強靭な精神）。
#   白き前庭の行進（ゆっくりした4拍子・76）から2秒で入れ替わる ━━━━━━━━━━
def full_choir(m, track, q, f, dur, vel=1.0, vowel='a', pan=0.0):
    """全員の合唱：旋律の高さを2章の合唱（高い声）で、1オクターブ下と2オクターブ下を男声合唱で。教皇を讃える大きな合唱"""
    import make_bgm as OB
    m.add(track, q, OB.choir(f, dur, 0.5 * vel, vowel), pan=pan)
    male_choir(m, track, q, f / 2, dur, vel, vowel, (1.0, 0.5), pan=pan)


@song('sketch_ch8_boss12_a')
def sketch_ch8_boss12_a(p=None):
    """A 教皇讃歌：ハの短調・120・4拍子・12小節。全員の合唱が教皇を讃える堂々とした賛歌を和音で歌う。オルガン・金管・ティンパニ・教会の鐘、ベースの8分は止まらない。
    【進行と感情】i–♭VI–♭III–♭VII ／ i–iv–V–V ／ ♭VI–♭VII–i–V：短調の中の威厳。V（G）に2小節留まり、讃える声を張りつめる
    【旋律】4度上がって（G4→C5）始まり、2回目は C6 まで上がる。最後は導音 B4 に下りて頭へ
    【音色】パイプオルガン（シンセ）・ノコギリ波のベースの8分・三角波のはじき。全員の合唱（主旋律）・金管の角笛（3章・和音）・トロンボーン（5章・低音）・ティンパニ（5章）・戦太鼓（3章）・教会の鐘・大銅鑼"""
    import make_bgm as OB
    prog = ['Cm', 'Ab', 'Eb', 'Bb', 'Cm', 'Fm', 'G', 'G', 'Ab', 'Bb', 'Cm', 'G']
    mel = [(0, 'G4', 1), (1, 'C5', 1), (2, 'Eb5', 1.5), (3.5, 'D5', 0.5), (4, 'C5', 2), (6, 'Ab4', 2), (8, 'Bb4', 1), (9, 'Eb5', 1), (10, 'G5', 1.5), (11.5, 'F5', 0.5), (12, 'F5', 2), (14, 'D5', 2),
           (16, 'Eb5', 1), (17, 'G5', 1), (18, 'C6', 2), (20, 'Ab5', 1), (21, 'G5', 1), (22, 'F5', 2), (24, 'D5', 1), (25, 'F5', 1), (26, 'B5', 2), (28, 'G5', 4),
           (32, 'C6', 2), (34, 'Ab5', 2), (36, 'Bb5', 1), (37, 'D6', 1), (38, 'F5', 2), (40, 'G5', 2), (42, 'Eb5', 2), (44, 'D5', 2), (46, 'B4', 2)]

    def extra(m, b, st, cf, cn):
        m.add('pad', st, v_organ([f * 2 for f in cf], 3.9 * m.beat, 1.0))
        for j, f in enumerate(cf): m.add('org2', st, OB.brass(f * 2, 3.8 * m.beat, 0.18), pan=(-0.3, 0.0, 0.3)[j % 3])
        m.add('org2', st, OB.trombone(cf[0], 3.8 * m.beat, 0.3), pan=-0.2)
        for q in (0, 2): m.add('orgd', st + q, OB.timpani(cf[0], 0.7 if q == 0 else 0.5))
        m.add('orgd', st, OB.war_drum(0.6))
        for q in (1, 3): m.add('orgd', st + q, OB.body_slap(0.7), pan=0.1)
        if b % 4 == 0: m.add('org2', st, p_church_bell(cf[0] * 2, 0.5), pan=0.35); m.add('orgd', st, OB.gong(0.6))

    def double(m, q, f, l): full_choir(m, 'org1', q, f, l * m.beat * 0.95, 1.0, 'a')
    cfg = dict(padwave='saw', padcut=1700, leadwave='saw', lead=0.08, bright=0.8, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], kicks=[0, 2], claps=[], hat_step=0.5, hat=0.18,
               rev=(3.0, 6500), double=double, org1=0.5, org2=0.4, orgd=0.45, pad=0.5, duck_pad=0.15, arp=(0.5, [0, 1, 2, 1], 2), pluck=0.32, crash_bars=(4, 8), bass=0.28)
    cfg.update(p or {})
    return image(120, 4, prog, mel, cfg, extra)


@song('sketch_ch8_boss12_b')
def sketch_ch8_boss12_b(p=None):
    """B 不屈の聖者：ヘの短調・12拍（12/8・8分＝360）・12小節。同じ音型を2小節ごとに高く積み上げていく（傷を負っても止まらず攻め続ける）。全員の合唱が音型を歌い、小太鼓の連打とトランペットのファンファーレが煽る。
    【進行と感情】i–i–♭VI–♭VII ／ i–i–iv–V ／ ♭VI–♭VII–V–V：止まらない前進。最後は長調の V（C）に2小節留まって張りつめる
    【旋律】「長・長・短・短・長」の音型を、F5→G5→A♭5…と2小節ごとに高く。頂点で E♭6 に届き、C5 まで一気に下りて、また登り始める
    【音色】パイプオルガン（シンセ）・暗いスーパーソウ・三角波の8分のはじき・ノコギリ波のベース。全員の合唱・トランペット（5章・ファンファーレ）・小太鼓（4章・連打）・ティンパニ・大太鼓・大銅鑼"""
    import make_bgm as OB
    prog = ['Fm', 'Fm', 'Db', 'Eb', 'Fm', 'Fm', 'Bbm', 'C', 'Db', 'Eb', 'C', 'C']
    rows = [['C5', 'F5', 'Ab5', 'G5', 'F5'], ['Eb5', 'F5', 'G5', 'Ab5', 'C6'], ['Db5', 'F5', 'Ab5', 'Bb5', 'Ab5'], ['Eb5', 'G5', 'Bb5', 'C6', 'Bb5'], ['F5', 'Ab5', 'C6', 'Bb5', 'Ab5'], ['G5', 'Ab5', 'Bb5', 'C6', 'Db6'],
            ['Db6', 'C6', 'Bb5', 'Ab5', 'F5'], ['E5', 'G5', 'Bb5', 'C6', 'E5'], ['F5', 'Ab5', 'Db6', 'C6', 'Ab5'], ['G5', 'Bb5', 'Eb6', 'Db6', 'Bb5'], ['C6', 'Bb5', 'G5', 'E5', 'C5'], ['E5', 'G5', 'C6', 'Bb5', 'G5']]
    mel = [(b * 12 + q, nn, l) for b, row in enumerate(rows) for q, nn, l in zip((0, 3, 6, 8, 9), row, (3, 3, 2, 1, 3))]

    def extra(m, b, st, cf, cn):
        m.add('pad', st, v_organ([f * 2 for f in cf], 11.8 * m.beat, 1.0))
        for q in (0, 6): m.add('orgd', st + q, OB.temple_drum(1.0 if q == 0 else 0.8)); m.add('orgd', st + q, OB.timpani(cf[0], 0.5))
        for q in (3, 9): m.add('orgd', st + q, OB.body_slap(0.8), pan=0.1)
        if b % 2 == 1: m.add('orgd', st + 9, OB.snare(0.35, True), pan=-0.2)
        if b % 2 == 0:
            for q, k in ((0, 0), (1.5, 1), (3, 2)): m.add('org2', st + q, OB.trumpet(cf[k] * 4, 1.4 * m.beat, 0.3), pan=0.3)
        if b in (0, 4, 8): m.add('orgd', st, OB.gong(0.6))

    def double(m, q, f, l): full_choir(m, 'org1', q, f, l * m.beat * 0.92, 0.9, 'a')
    cfg = dict(padwave='saw', padcut=1700, leadwave='saw', lead=0.1, bright=0.8, bass_pat=[(0, 2.8, 1), (3, 2.8, 1), (6, 2.8, 1), (9, 2.8, 1)], kicks=[0, 6], claps=[], hat_step=2, hat=0.18,
               rev=(2.8, 6500), dly_beats=3, double=double, org1=0.45, org2=0.4, orgd=0.45, pad=0.5, duck_pad=0.15, arp=(1, [0, 1, 2], 2), pluck=0.32, crash_bars=(4, 8))
    cfg.update(p or {})
    return image(360, 12, prog, mel, cfg, extra)


@song('sketch_ch8_boss12_c')
def sketch_ch8_boss12_c(p=None):
    """C 最後の祈り：ニの短調・140・4拍子・12小節。全員の合唱が2拍に1音の大きな賛歌を歌い、その下で戦太鼓が重く打ち、弦が細かく震える。後半ほど太鼓が増える（傷を負っても止まらない精神）。
    【進行と感情】i–♭VI–♭III–♭VII ／ i–♭VI–iv–V ／ ♭VI–♭VII–i–V：大きく、ゆっくり歌う合唱と、速く止まらない下の刻みの対比
    【旋律】2拍に1音。A4→D5 の4度から始まり、後半は D6 まで上がって、E5（V の音）に長く留まって頭へ
    【音色】パイプオルガン（シンセ）・三角波の16分のはじき（弦の刻みのように）・ノコギリ波のベース。全員の合唱（主旋律）・弦のトレモロ（1章）・戦太鼓（3章・後半ほど増える）・トロンボーン（5章・和音の裏）・ティンパニ・大銅鑼"""
    import make_bgm as OB
    prog = ['Dm', 'Bb', 'F', 'C', 'Dm', 'Bb', 'Gm', 'A', 'Bb', 'C', 'Dm', 'A']
    mel = [(0, 'A4', 2), (2, 'D5', 2), (4, 'F5', 2), (6, 'D5', 2), (8, 'C5', 2), (10, 'F5', 2), (12, 'E5', 2), (14, 'G5', 2), (16, 'A5', 2), (18, 'F5', 2), (20, 'F5', 2), (22, 'Bb5', 2),
           (24, 'G5', 2), (26, 'D5', 2), (28, 'C#5', 2), (30, 'E5', 2), (32, 'F5', 2), (34, 'D6', 2), (36, 'C6', 2), (38, 'G5', 2), (40, 'A5', 2), (42, 'F5', 2), (44, 'E5', 4)]

    def extra(m, b, st, cf, cn):
        m.add('pad', st, v_organ([f * 2 for f in cf], 3.9 * m.beat, 1.0))
        m.add('org2', st, OB.tremolo(cf[2] * 2, 3.9 * m.beat, 0.3), pan=0.3); m.add('org2', st, OB.tremolo(cf[0] * 2, 3.9 * m.beat, 0.25), pan=-0.3)
        hits = [0, 2.5] if b < 4 else [0, 1.5, 2.5] if b < 8 else [0, 0.75, 1.5, 2.5, 3.25, 3.5]   # 後半ほど増える
        for q in hits: m.add('orgd', st + q, OB.war_drum(0.8 if q == 0 else 0.55))
        for q in (1, 3): m.add('orgd', st + q, OB.body_slap(0.7), pan=0.1)
        for q in (0.5, 2.5): m.add('org2', st + q, OB.trombone(cf[0], 0.4 * m.beat, 0.3), pan=-0.2)
        m.add('orgd', st, OB.timpani(cf[0], 0.6))
        if b in (0, 4, 8): m.add('orgd', st, OB.gong(0.7))

    def double(m, q, f, l): full_choir(m, 'org1', q, f, l * m.beat * 0.97, 1.0, 'a')
    cfg = dict(padwave='saw', padcut=1700, leadwave='saw', lead=0.08, bright=0.8, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], kicks=[0, 2.5], claps=[], hat_step=0.5, hat=0.18,
               rev=(3.0, 6500), double=double, org1=0.5, org2=0.4, orgd=0.45, pad=0.5, duck_pad=0.15, arp=(0.25, [0, 1, 2, 1], 2), pluck=0.3, crash_bars=(4, 8), bass=0.28)
    cfg.update(p or {})
    return image(140, 4, prog, mel, cfg, extra)



# ── 8章ステージ12のボス「教皇」（2026-11-10 開発者が選んだ：案C 最後の祈り。「合唱をもう少しハモり感を。今は楽器感が強くオルガン系に感じる」）──
def _tone_below(f, tones, min_semi=2):
    """和音の音（tones の周波数）の中で、f より min_semi 半音以上低い、いちばん近い音"""
    cands = [t * 2 ** k for t in tones for k in range(-5, 4)]
    lim = f * 2 ** (-min_semi / 12)
    return max(c for c in cands if c < lim)


def harm_choir(m, track, q, f, tones, dur, vel=1.0, vowel='a'):
    """ハモる合唱（4声）：ソプラノ＝旋律、アルト＝そのすぐ下の和音の音、テノール＝さらに下の和音の音、バス＝根音。
    上の3声は揺れのある声（2章の合唱）、バスだけ男声合唱。声部ごとに左右と歌い出しを少しずつずらし、人が集まって歌う感じにする（オクターブだけ重ねるとオルガンのように聞こえるため）"""
    import make_bgm as OB
    a = _tone_below(f, tones); t = _tone_below(a, tones)
    b = tones[0]
    while b >= hz('D3'): b /= 2
    while b < hz('D2'): b *= 2
    sec = 1 / m.beat
    m.add(track, q, OB.choir(f, dur, 0.42 * vel, vowel, 6), pan=0.25)                                   # ソプラノ
    m.add(track, q + 0.012 * sec, OB.choir(a, dur, 0.36 * vel, vowel, 6), pan=-0.25)                    # アルト
    m.add(track, q + 0.02 * sec, OB.choir(t, dur, 0.36 * vel, 'o' if vowel == 'a' else vowel, 6), pan=0.12)   # テノール
    m.add(track, q + 0.008 * sec, OB.monk_chant(b, dur, 0.5 * vel, 'o', 6, 0.2), pan=-0.1)               # バス


POPE_PROG = ['Dm', 'Bb', 'F', 'C', 'Dm', 'Bb', 'Gm', 'A', 'Bb', 'C', 'Dm', 'A']
POPE_HYMN = [(0, 'A4', 2), (2, 'D5', 2), (4, 'F5', 2), (6, 'D5', 2), (8, 'C5', 2), (10, 'F5', 2), (12, 'E5', 2), (14, 'G5', 2), (16, 'A5', 2), (18, 'F5', 2), (20, 'F5', 2), (22, 'Bb5', 2),
             (24, 'G5', 2), (26, 'D5', 2), (28, 'C#5', 2), (30, 'E5', 2), (32, 'F5', 2), (34, 'D6', 2), (36, 'C6', 2), (38, 'G5', 2), (40, 'A5', 2), (42, 'F5', 2), (44, 'E5', 4)]
POPE_WOUND_PROG = ['Gm', 'Gm', 'Dm', 'Dm', 'Bb', 'C', 'A', 'A']
POPE_WOUND = ['D5', 'G5', 'F5', 'A5', 'Bb5', 'C6', 'C#6', 'E5']   # 傷を負っても：1小節に1音ずつ高く


@song('bgm_boss_ch8_s12')
def bgm_boss_ch8_s12(p=None):
    """最後の祈り（8章ステージ12のボス 教皇）：ニの短調・140・4拍子・36小節（約62秒）。教皇を讃える合唱。残りの信者を逃がし、1人と少数で戦う。傷を負っても止まらず攻め続ける強靭な精神。
    ハモる4声の合唱（ソプラノ＝旋律・アルト・テノール・バス）が2拍に1音の大きな賛歌を歌い、その下で戦太鼓が重く打ち、弦が細かく震える。太鼓は進むほど増える。白き前庭の行進（ゆっくりした4拍子）から2秒で入れ替わる。
    【進行と感情】
      前奏 1〜4      i–♭VI–♭III–♭VII：合唱が和音をハミングで、弦が震える
      賛歌 5〜16     i–♭VI–♭III–♭VII ／ i–♭VI–iv–V ／ ♭VI–♭VII–i–V：大きく、ゆっくり歌う合唱と、速く止まらない下の刻みの対比
      傷を負っても 17〜24 iv–iv–i–i–♭VI–♭VII–V–V：1小節に1音ずつ長く高く（D5→G5→…→C♯6）。戦太鼓が激しくなる
      賛歌 25〜36    もう一度、太鼓は最大のまま。V（A）から頭へ
    【旋律】2拍に1音。A4→D5 の4度から始まり、後半は D6 まで上がって、E5（V の音）に長く留まる
    【音色】暗いスーパーソウのパッド（控えめ）・三角波の16分のはじき（弦の刻みのように）・ノコギリ波のベース。ハモる合唱（上の3声は揺れのある声、バスは男声合唱）・弦のトレモロ（1章）・戦太鼓（3章・進むほど増える）・トロンボーン（5章・裏拍）・ティンパニ・大銅鑼。オルガンは使わない（合唱が楽器のように聞こえないように）"""
    import make_bgm as OB
    prog = POPE_PROG[:4] + POPE_PROG + POPE_WOUND_PROG + POPE_PROG
    mel = [(16 + q, nn, l) for q, nn, l in POPE_HYMN] + [(64 + i * 4, nn, 4) for i, nn in enumerate(POPE_WOUND)] + [(96 + q, nn, l) for q, nn, l in POPE_HYMN]

    def extra(m, b, st, cf, cn):
        sec = 'intro' if b < 4 else 'hymn' if b < 16 else 'wound' if b < 24 else 'hymn2'
        m.add('org2', st, OB.tremolo(cf[2] * 2, 3.9 * m.beat, 0.3), pan=0.3); m.add('org2', st, OB.tremolo(cf[0] * 2, 3.9 * m.beat, 0.25), pan=-0.3)
        hits = {'intro': [0, 2.5], 'hymn': [0, 1.5, 2.5], 'wound': [0, 0.75, 1.5, 2.5, 3.25, 3.5], 'hymn2': [0, 0.75, 1.5, 2.5, 3.25, 3.5]}[sec]
        for q in hits: m.add('orgd', st + q, OB.war_drum(0.8 if q == 0 else 0.55))
        for q in (1, 3): m.add('orgd', st + q, OB.body_slap(0.7), pan=0.1)
        if sec != 'intro':
            for q in (0.5, 2.5): m.add('org2', st + q, OB.trombone(cf[0], 0.4 * m.beat, 0.3), pan=-0.2)
        m.add('orgd', st, OB.timpani(cf[0], 0.6))
        if b in (0, 4, 16, 24): m.add('orgd', st, OB.gong(0.7))
        if sec == 'intro': harm_choir(m, 'org1', st, cf[2] * 4 if cf[2] * 4 < hz('A5') else cf[2] * 2, cf, 3.9 * m.beat, 1.15, 'o')   # 和音のハミング

    def double(m, q, f, l):
        b = int(q // 4); cf = chord(prog[b], 3)
        harm_choir(m, 'org1', q, f, cf, l * m.beat * 0.97, ((1.0 if q < 80 else 1.4) if 64 <= q < 96 else (1.3 if (q - (16 if q < 64 else 96)) < 16 else 1.0)), 'a')   # 低い所は声が細いので少し大きく
    cfg = dict(padwave='saw', padcut=1500, leadwave='saw', lead=0.06, bright=0.8, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], kicks=[0, 2.5], claps=[], hat_step=0.5, hat=0.18,
               rev=(3.0, 6500), double=double, org1=0.55, org2=0.4, orgd=0.45, pad=0.35, arp=(0.25, [0, 1, 2, 1], 2), pluck=0.3, crash_bars=(4, 16, 24), bass=0.28)
    cfg.update(p or {})
    return image(140, 4, prog, mel, cfg, extra)



# ━━━━━━━━━━ 9章（巨大生物の大陸）の楽器（2026-11-10）：とにかく巨大な木々と渓谷。知能の高いドラゴンと強大な種族が住む、昔からある大陸。8章までの楽器は使わない。シリアス（竜と巨大な種族への畏れ、古い大陸の時間の長さ）━━━━━━━━━━
#   竜の角笛は p_dragon_horn（12章の音のイメージの試作を、9章の楽器として使う）
def p_giant_drum(vel=1.0, f=46):
    """大地の太鼓：巨獣の足音のような、とても低い太鼓。音程が一気に下がり、地面が長く震える（8章の大太鼓よりずっと低く長い）"""
    n = int(1.8 * SR); t = np.arange(n) / SR
    fb = f * (1 + 1.2 * np.exp(-t / 0.04))
    x = np.sin(2 * np.pi * np.cumsum(fb) / SR) * np.exp(-t / 0.7)
    x += np.sin(2 * np.pi * np.cumsum(fb * 1.5) / SR) * np.exp(-t / 0.25) * 0.3
    x[:int(0.05 * SR)] += lp(noise(int(0.05 * SR)), 250) * np.exp(-t[:int(0.05 * SR)] / 0.015) * 1.2   # 皮を打つ重い音
    x += lp(noise(n), 120) * np.exp(-t / 0.5) * 0.4   # 地面の震え
    x = hp(np.tanh(x * 1.3), 32, 2)   # スマホで出ない低すぎる所は切る（音量の余裕を食うだけ）
    return x / (np.abs(x).max() + 1e-9) * vel


def p_bass_flute(f, dur, vel=1.0):
    """巨木の笛：巨木をくり抜いたような、低く太い木の笛。息の音が多く、ゆっくり揺れる"""
    n = int((dur + 0.4) * SR); t = np.arange(n) / SR
    vib = 1 + 0.006 * np.sin(2 * np.pi * 4.3 * t) * np.clip((t - 0.3) / 0.5, 0, 1)
    x = tri(f * vib, n) * 0.75 + square(f * vib, n, 0.5) * 0.08
    x += bp(noise(n), f * 1.5, min(f * 7, 6000)) * 0.18 * (0.6 + 0.4 * np.exp(-t / 0.3))   # 息
    x = tame(lowpass(x, 1700, 0.7), 6)
    return x * adsr(n, 0.12, 0.3, 0.9, 0.3, dur) * vel


def v_low_strings(f, dur, vel=1.0):
    """低い弦の合奏（シンセ）：ノコギリ波3本を少しずつずらし、弓の擦れる音を足して、ゆっくり立ち上がる。巨大な木の幹のような太さ"""
    n = int((dur + 0.4) * SR); t = np.arange(n) / SR
    vib = 1 + 0.004 * np.sin(2 * np.pi * 5.2 * t + rng.uniform(0, 6.3)) * np.clip((t - 0.2) / 0.4, 0, 1)
    x = sum(saw(f * vib * (1 + o), n) for o in (-0.005, 0.0, 0.006)) / 3
    x += bp(noise(n), 1500, 4500) * 0.03   # 弓の擦れ
    x = tame(lowpass(x, 700 + 500 * np.clip(t / 0.3, 0, 1), 0.8), 6)
    return x * adsr(n, 0.15, 0.4, 0.85, 0.3, dur) * vel


def p_dragon_breath(dur=2.5, vel=1.0):
    """竜の息：大きな生き物の深い息。低いうなりと、ふくらんで引く風"""
    n = int(dur * SR); t = np.arange(n) / SR
    sw = np.sin(np.pi * t / dur)
    x = lowpass(noise(n), 200 + 900 * sw ** 2, 0.8) * sw
    x += saw(38, n) * (0.3 + 0.2 * np.sin(2 * np.pi * 7 * t)) * sw ** 1.5 * 0.4   # 喉のうなり
    x = tame(lp(x, 1500), 8)
    return x / (np.abs(x).max() + 1e-9) * vel


def p_thunder(vel=1.0):
    """雷：最初に裂ける音（耳に刺さる帯は抑える）、そのあと低い轟きが長く転がる"""
    n = int(4.0 * SR); t = np.arange(n) / SR
    crack = bp(noise(n), 700, 2500) * np.exp(-t / 0.06) * 0.5
    roll = lp(noise(n), 260, 4) * (np.exp(-t / 1.4) * (1 + 0.5 * np.sin(2 * np.pi * 1.3 * t))) * 1.5
    x = tame(crack + roll, 14)
    return x / (np.abs(x).max() + 1e-9) * vel


@song('sketch_ch9_instruments')
def sketch_ch9_instruments(p=None):
    """9章の楽器の紹介：大地の太鼓 → 巨木の笛 → 低い弦の合奏 → 竜の角笛 → 竜の息と雷 → 全部で（ハの短調・70）"""
    prog = ['Cm', 'Cm', 'Ab', 'Ab', 'Fm', 'Fm', 'G', 'G', 'Cm', 'Ab', 'Eb', 'Bb', 'Cm', 'Ab', 'Fm', 'G']
    mel = [(48 + q, nn, l) for q, nn, l in [(0, 'G4', 2), (2, 'C5', 1), (3, 'G5', 1), (4, 'Ab5', 2), (6, 'G5', 1), (7, 'Eb5', 1), (8, 'F5', 2), (10, 'Ab5', 2), (12, 'G5', 4)]]

    def extra(m, b, st, cf, cn):
        if b < 2:
            for q, v in ((0, 1.0), (1.5, 0.6), (2, 0.85), (3.5, 0.5)): m.add('orgd', st + q, p_giant_drum(v))
        elif b < 4:
            for q, nn, l in ([(0, 'G3', 2), (2, 'C4', 2)] if b == 2 else [(0, 'Eb4', 3), (3, 'C4', 1)]): m.add('org1', st + q, p_bass_flute(hz(nn), l * m.beat * 0.95, 1.0))
        elif b < 6:
            for j, f in enumerate(cf): m.add('org2', st, v_low_strings(f, 3.9 * m.beat, 0.8), pan=(-0.3, 0.0, 0.3)[j % 3])
        elif b < 8:
            if b == 6: m.add('org1', st, p_dragon_horn(hz('G2'), 3.6 * m.beat, 1.0)); m.add('org1', st + 2, p_dragon_horn(hz('D3'), 1.8 * m.beat, 0.8))
            else: m.add('org1', st, p_dragon_horn(hz('B2'), 3.8 * m.beat, 1.0))
        elif b < 12:
            if b == 8: m.add('orgd', st, p_dragon_breath(4 * m.beat, 1.0))
            if b == 10: m.add('orgd', st, p_thunder(1.0))
        else:
            m.add('orgd', st, p_giant_drum(1.0)); m.add('orgd', st + 2, p_giant_drum(0.7))
            for j, f in enumerate(cf): m.add('org2', st, v_low_strings(f, 3.9 * m.beat, 0.5), pan=(-0.3, 0.0, 0.3)[j % 3])

    def double(m, q, f, l):
        m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.7)); m.add('org1', q, p_bass_flute(f / 2, l * m.beat * 0.95, 0.6), pan=0.3)
    cfg = dict(padwave='saw', padcut=1200, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[], kicks=[], claps=[], hat_step=0, double=double,
               rev=(4.0, 5500), org1=0.5, org2=0.45, orgd=0.5, pad=0.0, crash_bars=(), rev_level=2.0)
    cfg.update(p or {})
    return image(70, 4, prog, mel, cfg, extra)


@song('sketch_ch9_forest')
def sketch_ch9_forest(p=None):
    """巨木の森（見本・ステージ1〜2 巨木の森・獣道の草原）：イの短調・6拍子（8分＝228）。家より大きな木々の間を進む。巨木の笛が低く旋律を、低い弦が支え、大地の太鼓が1拍目に。三角波のはじきが葉のきらめき"""
    import make_bgm as OB
    prog = ['Am', 'F', 'C', 'G', 'Am', 'F', 'C', 'G'] * 2
    mel = [(0, 'E5', 3), (3, 'C5', 2), (5, 'B4', 1), (6, 'A4', 6), (12, 'G4', 2), (14, 'C5', 1), (15, 'E5', 3), (18, 'D5', 3), (21, 'B4', 3),
           (24, 'C5', 2), (26, 'E5', 1), (27, 'A5', 3), (30, 'G5', 2), (32, 'F5', 1), (33, 'C5', 3), (36, 'E5', 3), (39, 'G5', 3), (42, 'D5', 6)]
    mel = mel + [(48 + q, nn, l) for q, nn, l in mel]

    def extra(m, b, st, cf, cn):
        m.add('orgd', st, p_giant_drum(0.9)); m.add('orgd', st + 3, p_giant_drum(0.5))
        for j, f in enumerate(cf): m.add('org2', st, v_low_strings(f * 2, 5.9 * m.beat, 0.4), pan=(-0.3, 0.0, 0.3)[j % 3])
        if b % 4 == 1: m.add('orgd', st + 2, OB.bird(0.04), pan=0.5)

    def double(m, q, f, l): m.add('org1', q, p_bass_flute(f / 2, l * m.beat * 0.95, 1.0))
    cfg = dict(padwave='saw', padcut=2000, leadwave='tri', lead=0.08, bright=0.85, bass_pat=[(0, 5.5, 1)], kicks=[0], claps=[], hat_step=1, hat=0.18,
               rev=(3.5, 6500), dly_beats=3, double=double, org1=0.45, org2=0.4, orgd=0.5, pad=0.6, arp=(1, [0, 1, 2, 1, 2, 1], 4), pluck=0.3, crash_bars=())
    cfg.update(p or {})
    return image(228, 6, prog, mel, cfg, extra)


@song('sketch_ch9_canyon')
def sketch_ch9_canyon(p=None):
    """巨岩の谷（見本・ステージ3・5 角の谷・大猿の岩山）：ホの短調・84・4拍子（半分の速さの重さ）。大きな角の跡が残る谷、岩の柱。竜の角笛が呼び、谷にこだまする（長いディレイ）。低い弦が8分で刻み、大地の太鼓が重く"""
    prog = ['Em', 'C', 'Am', 'B', 'Em', 'C', 'Am', 'B']
    mel = [(0, 'B4', 2), (2, 'E5', 2), (4, 'G5', 3), (7, 'E5', 1), (8, 'C5', 2), (10, 'E5', 1), (11, 'A5', 1), (12, 'F#5', 4),
           (16, 'G5', 2), (18, 'B5', 2), (20, 'C6', 2), (22, 'G5', 2), (24, 'A5', 2), (26, 'E5', 1), (27, 'C5', 1), (28, 'D#5', 4)]

    def extra(m, b, st, cf, cn):
        m.add('orgd', st, p_giant_drum(1.0)); m.add('orgd', st + 2.5, p_giant_drum(0.6)); m.add('orgd', st + 3.5, p_giant_drum(0.45))
        for i in range(8): m.add('org2', st + i * 0.5, v_low_strings(cf[0] * (2 if i % 4 == 3 else 1), 0.45 * m.beat, 0.6 if i % 2 == 0 else 0.45), pan=-0.2)

    def double(m, q, f, l): m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.8))
    cfg = dict(padwave='saw', padcut=1400, leadwave='saw', lead=0.1, bright=0.75, bass_pat=[(0, 3.8, 1)], kicks=[0, 2.5], claps=[], hat_step=0.5, hat=0.15,
               rev=(4.0, 5500), lead_dly=0.4, double=double, org1=0.4, org2=0.45, orgd=0.5, pad=0.6, crash_bars=(4,))
    cfg.update(p or {})
    return image(84, 4, prog, mel, cfg, extra)


@song('sketch_ch9_storm')
def sketch_ch9_storm(p=None):
    """嵐の高原（見本・ステージ6・8 雷の高原・嵐の断崖）：嬰ヘの短調・7拍子（2＋2＋3。8分＝320）。雷の落ちる高原と風の吹き荒れる断崖。低い弦が8分で駆け、竜の角笛が鋭く、雷が轟く"""
    prog = ['F#m', 'D', 'E', 'C#', 'F#m', 'D', 'E', 'C#'] * 2
    rows = [['C#5', 'F#5', 'A5'], ['F#5', 'D5', 'A4'], ['B4', 'E5', 'G#5'], ['E#5', 'G#5', 'C#6'], ['A5', 'C#6', 'F#5'], ['D6', 'A5', 'F#5'], ['E5', 'G#5', 'B5'], ['C#6', 'G#5', 'E#5']]
    mel = [(b * 7 + q, nn, l) for b, row in enumerate(rows * 2) for q, nn, l in zip((0, 2, 4), row, (2, 2, 3))]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (2, 0.7), (4, 0.8)): m.add('orgd', st + q, p_giant_drum(v))
        for i in range(7): m.add('org2', st + i, v_low_strings(cf[(0, 0, 2, 0, 1, 2, 0)[i]], 0.9 * m.beat, 0.55), pan=-0.2)
        if b in (0, 4, 8, 12): m.add('orgd', st, p_thunder(0.8))

    def double(m, q, f, l): m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.92, 0.7))
    cfg = dict(padwave='saw', padcut=1500, leadwave='saw', lead=0.16, bright=0.8, bass_pat=[(0, 1.8, 1), (2, 1.8, 1), (4, 2.8, 1)], kicks=[0, 4], claps=[], hat_step=1, hat=0.18,
               rev=(3.0, 6000), double=double, org1=0.4, org2=0.45, orgd=0.5, pad=0.6, crash_bars=())
    cfg.update(p or {})
    return image(320, 7, prog, mel, cfg, extra)


@song('sketch_ch9_dragon')
def sketch_ch9_dragon(p=None):
    """竜の領域（見本・ステージ7・10・11 竜の民の村・竜の参道・竜の門）：ハの短調・3拍子（84）。竜の像と山を削った巨大な門。竜の角笛が堂々と旋律を、竜に仕える民の合唱（人間・ドワーフ・エルフの声）が和音で、竜の息がふくらむ"""
    prog = ['Cm', 'Ab', 'Fm', 'G', 'Cm', 'Ab', 'Fm', 'G']
    mel = [(0, 'G4', 2), (2, 'C5', 1), (3, 'Eb5', 3), (6, 'F5', 2), (8, 'Ab5', 1), (9, 'G5', 3), (12, 'C6', 2), (14, 'Bb5', 1), (15, 'Ab5', 2), (17, 'G5', 1), (18, 'F5', 2), (20, 'D5', 1), (21, 'B4', 3)]

    def extra(m, b, st, cf, cn):
        m.add('orgd', st, p_giant_drum(1.0)); m.add('orgd', st + 2, p_giant_drum(0.5))
        harm_choir(m, 'org2', st, cf[2] * 2, cf, 2.9 * m.beat, 0.7, 'o')
        if b in (0, 4): m.add('orgd', st, p_dragon_breath(3 * m.beat, 0.7))

    def double(m, q, f, l): m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.9))
    cfg = dict(padwave='saw', padcut=1400, leadwave='saw', lead=0.08, bright=0.75, bass_pat=[(0, 2.8, 1)], kicks=[0], claps=[], hat_step=1, hat=0.15,
               rev=(4.0, 5500), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.5, crash_bars=(4,))
    cfg.update(p or {})
    return image(84, 3, prog, mel, cfg, extra)


@song('sketch_ch9_ancient')
def sketch_ch9_ancient(p=None):
    """巨大生物の大陸（見本・章の基本の曲の候補・ステージ4・9 古亀の湖・巨獣の墓場など）：ニの短調・72・4拍子。島のような亀が眠る湖、巨大な骨の谷。低い弦が旋律を、巨木の笛が遅れて1オクターブ下で答える（古い大陸の長い時間）。大地の太鼓がゆっくり"""
    prog = ['Dm', 'Bb', 'Gm', 'A', 'Dm', 'Bb', 'Gm', 'A']
    mel = [(0, 'A4', 2), (2, 'D5', 2), (4, 'F5', 3), (7, 'E5', 1), (8, 'D5', 2), (10, 'Bb4', 2), (12, 'C#5', 4), (16, 'F5', 2), (18, 'A5', 2), (20, 'Bb5', 2), (22, 'F5', 2), (24, 'G5', 2), (26, 'E5', 1), (27, 'D5', 1), (28, 'C#5', 4)]

    def extra(m, b, st, cf, cn):
        m.add('orgd', st, p_giant_drum(1.0)); m.add('orgd', st + 3, p_giant_drum(0.45))

    def double(m, q, f, l):
        m.add('org2', q, v_low_strings(f / 2, l * m.beat * 0.95, 0.9), pan=-0.15)
        m.add('org1', q + 1, p_bass_flute(f / 4, l * m.beat * 0.9, 0.8), pan=0.25)   # 遅れて答える
    cfg = dict(padwave='saw', padcut=1900, leadwave='saw', lead=0.0, bright=0.85, bass_pat=[(0, 3.8, 1)], kicks=[0], claps=[], hat_step=1, hat=0.18,
               rev=(4.0, 6000), double=double, org1=0.45, org2=0.5, orgd=0.5, pad=0.55, arp=(0.5, [0, 1, 2, 1], 2), pluck=0.4, crash_bars=())
    cfg.update(p or {})
    return image(72, 4, prog, mel, cfg, extra)



# ━━━━━━━━━━ 9章ステージ1〜2（巨木の森・獣道の草原）の試作（2026-11-10 開発者：「楽器紹介の全部鳴らしているところの壮大さが、この章では必要」）：家より大きな木の森、背の高い草の草原 ━━━━━━━━━━
def ch9_grand(m, st, cf, beats, strings=0.55, drums=((0, 1.0), (2, 0.7))):
    """9章の壮大さの土台：低い弦の合奏が太い和音を長く、大地の太鼓が重く（楽器紹介の最後の組み方）"""
    for j, f in enumerate(cf): m.add('org2', st, v_low_strings(f, (beats - 0.1) * m.beat, strings), pan=(-0.3, 0.0, 0.3)[j % 3])
    for q, v in drums: m.add('orgd', st + q, p_giant_drum(v))


@song('sketch_ch9_forest_a')
def sketch_ch9_forest_a(p=None):
    """A 巨木の森の行進：イの短調・76・4拍子・12小節。楽器紹介の最後と同じ組み方：竜の角笛と巨木の笛が、4度・5度の大きな跳躍で旋律を1オクターブずらして重ね、低い弦が太い和音、大地の太鼓が重い足取り。
    【進行と感情】i–♭VI–♭III–♭VII ／ i–♭VI–iv–V ／ ♭VI–♭VII–i–V：巨大な木々を見上げる畏れ。V は長調（E）
    【旋律】E→A→E の4度・5度の跳躍で始まり、2回目は A5 まで上がる。最後は導音 G♯ で頭へ
    【音色】暗いスーパーソウ・三角波のはじき（葉のきらめき）。竜の角笛・巨木の笛・低い弦の合奏・大地の太鼓・鳥（遠く）"""
    import make_bgm as OB
    prog = ['Am', 'F', 'C', 'G', 'Am', 'F', 'Dm', 'E', 'F', 'G', 'Am', 'E']
    mel = [(0, 'E4', 2), (2, 'A4', 1), (3, 'E5', 1), (4, 'F5', 2), (6, 'E5', 1), (7, 'C5', 1), (8, 'G5', 2), (10, 'E5', 2), (12, 'D5', 2), (14, 'B4', 2),
           (16, 'A4', 1), (17, 'C5', 1), (18, 'E5', 1), (19, 'A5', 1), (20, 'A5', 2), (22, 'G5', 1), (23, 'F5', 1), (24, 'F5', 2), (26, 'D5', 1), (27, 'F5', 1), (28, 'E5', 4),
           (32, 'C5', 2), (34, 'F5', 2), (36, 'D5', 2), (38, 'G5', 2), (40, 'A5', 2), (42, 'E5', 2), (44, 'G#4', 2), (46, 'B4', 2)]

    def extra(m, b, st, cf, cn):
        ch9_grand(m, st, cf, 4)
        if b % 4 == 1: m.add('orgd', st + 2, OB.bird(0.04), pan=0.5)

    def double(m, q, f, l):
        m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.75)); m.add('org1', q, p_bass_flute(f / 2, l * m.beat * 0.95, 0.6), pan=0.3)
    cfg = dict(padwave='saw', padcut=1700, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 3.8, 1)], kicks=[], claps=[], hat_step=1, hat=0.15,
               rev=(4.0, 6000), double=double, org1=0.5, org2=0.45, orgd=0.5, pad=0.4, arp=(0.5, [0, 1, 2, 1], 4), pluck=0.3, crash_bars=(), rev_level=2.0)
    cfg.update(p or {})
    return image(76, 4, prog, mel, cfg, extra)


@song('sketch_ch9_forest_b')
def sketch_ch9_forest_b(p=None):
    """B 森の巨人の歩み：ホの短調・6拍子（8分＝216）・12小節。低い弦が8分で歩くように刻み、巨木の笛が旋律を、竜の角笛が2小節ごとに和音でふくらむ。巨大な生き物が木々の間をゆっくり歩く。
    【進行と感情】i–i–♭VI–♭VI–iv–iv–V–V ／ i–♭VI–iv–V：和音に2小節ずつ留まる大きな歩幅。V は長調（B）
    【旋律】B4→E5 の4度で始まり、C6 まで上がって、導音 D♯5 に長く留まる
    【音色】暗いスーパーソウ・三角波のはじき。巨木の笛（主旋律）・低い弦の合奏（8分の刻みと和音）・竜の角笛（和音）・大地の太鼓（1・4拍）"""
    prog = ['Em', 'Em', 'C', 'C', 'Am', 'Am', 'B', 'B', 'Em', 'C', 'Am', 'B']
    mel = [(0, 'B4', 3), (3, 'E5', 3), (6, 'G5', 2), (8, 'F#5', 1), (9, 'E5', 3), (12, 'G5', 3), (15, 'C6', 3), (18, 'B5', 2), (20, 'A5', 1), (21, 'G5', 3),
           (24, 'A5', 3), (27, 'E5', 3), (30, 'C6', 2), (32, 'B5', 1), (33, 'A5', 3), (36, 'F#5', 3), (39, 'D#5', 3), (42, 'B4', 6),
           (48, 'E5', 2), (50, 'G5', 1), (51, 'B5', 3), (54, 'C6', 2), (56, 'B5', 1), (57, 'G5', 3), (60, 'A5', 3), (63, 'E5', 3), (66, 'D#5', 6)]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (3, 0.65)): m.add('orgd', st + q, p_giant_drum(v))
        for i in range(6): m.add('org2', st + i, v_low_strings(cf[(0, 2, 1, 2, 0, 2)[i]], 0.9 * m.beat, 0.55 if i % 3 == 0 else 0.42), pan=-0.2)   # 歩く刻み
        for j, f in enumerate(cf): m.add('org2', st, v_low_strings(f * 2, 5.9 * m.beat, 0.3), pan=(-0.3, 0.0, 0.3)[j % 3])
        if b % 2 == 0:
            for j, f in enumerate(cf): m.add('org1', st, p_dragon_horn(f, 11.6 * m.beat, 0.35), pan=(-0.25, 0.0, 0.25)[j % 3])

    def double(m, q, f, l): m.add('org1', q, p_bass_flute(f / 2, l * m.beat * 0.95, 1.0), pan=0.15)
    cfg = dict(padwave='saw', padcut=1700, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 5.5, 1)], kicks=[], claps=[], hat_step=1, hat=0.15,
               rev=(4.0, 6000), dly_beats=3, double=double, org1=0.5, org2=0.45, orgd=0.5, pad=0.4, arp=(1, [0, 1, 2, 1, 2, 1], 4), pluck=0.3, crash_bars=(), rev_level=2.0)
    cfg.update(p or {})
    return image(216, 6, prog, mel, cfg, extra)


@song('sketch_ch9_forest_c')
def sketch_ch9_forest_c(p=None):
    """C 獣道の草原を渡る：トの短調・92・4拍子・12小節。低い弦の合奏が旋律を歌い、竜の角笛が長い音で対旋律を。大地の太鼓が少し前のめりの刻みで、背の高い草の草原を渡る。風の音。
    【進行と感情】i–♭VI–♭III–♭VII ／ i–♭VI–iv–V ／ ♭VI–♭VII–i–V：遠くまで続く草原と、そこに住む巨大な種族の気配
    【旋律】付点のはずみで下りて（D5→G4）、上がって戻る。2回目は B♭5 まで上がり、導音 F♯4 から頭へ
    【音色】暗いスーパーソウ・三角波のはじき。低い弦の合奏（主旋律と和音）・竜の角笛（対旋律の長い音）・大地の太鼓（1・2.5・3拍と裏）・風"""
    import make_bgm as OB
    prog = ['Gm', 'Eb', 'Bb', 'F', 'Gm', 'Eb', 'Cm', 'D', 'Eb', 'F', 'Gm', 'D']
    mel = [(0, 'D5', 1.5), (1.5, 'Bb4', 0.5), (2, 'G4', 2), (4, 'G4', 1), (5, 'Bb4', 1), (6, 'Eb5', 2), (8, 'D5', 1.5), (9.5, 'C5', 0.5), (10, 'Bb4', 2), (12, 'A4', 2), (14, 'C5', 2),
           (16, 'D5', 1), (17, 'G5', 1), (18, 'Bb5', 2), (20, 'G5', 1.5), (21.5, 'F5', 0.5), (22, 'Eb5', 2), (24, 'C5', 1), (25, 'Eb5', 1), (26, 'G5', 2), (28, 'F#5', 4),
           (32, 'G5', 2), (34, 'Bb5', 2), (36, 'A5', 2), (38, 'F5', 2), (40, 'G5', 2), (42, 'D5', 2), (44, 'F#4', 2), (46, 'A4', 2)]

    def extra(m, b, st, cf, cn):
        ch9_grand(m, st, cf, 4, 0.4, ((0, 1.0), (1.5, 0.5), (2, 0.75), (3.5, 0.45)))
        m.add('org1', st, p_dragon_horn(cf[1] * 2, 3.8 * m.beat, 0.45), pan=-0.25)   # 対旋律の長い音
        if b == 0: m.add('orgd', st, OB.wind(12 * 4 * 60 / 92, 0.08))

    def double(m, q, f, l): m.add('org2', q, v_low_strings(f / 2, l * m.beat * 0.95, 1.0), pan=0.15)
    cfg = dict(padwave='saw', padcut=1700, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], kicks=[], claps=[], hat_step=0.5, hat=0.15,
               rev=(3.5, 6000), double=double, org1=0.45, org2=0.5, orgd=0.5, pad=0.4, arp=(0.5, [0, 1, 2, 1], 4), pluck=0.3, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(92, 4, prog, mel, cfg, extra)



# ── 9章ステージ1〜2（巨木の森・獣道の草原）の戦闘（2026-11-10 開発者が選んだ：案A 巨木の森の行進）──
F9_PROG = ['Am', 'F', 'C', 'G', 'Am', 'F', 'Dm', 'E', 'F', 'G', 'Am', 'E']
F9_MEL = [(0, 'E4', 2), (2, 'A4', 1), (3, 'E5', 1), (4, 'F5', 2), (6, 'E5', 1), (7, 'C5', 1), (8, 'G5', 2), (10, 'E5', 2), (12, 'D5', 2), (14, 'B4', 2),
          (16, 'A4', 1), (17, 'C5', 1), (18, 'E5', 1), (19, 'A5', 1), (20, 'A5', 2), (22, 'G5', 1), (23, 'F5', 1), (24, 'F5', 2), (26, 'D5', 1), (27, 'F5', 1), (28, 'E5', 4),
          (32, 'C5', 2), (34, 'F5', 2), (36, 'D5', 2), (38, 'G5', 2), (40, 'A5', 2), (42, 'E5', 2), (44, 'G#4', 2), (46, 'B4', 2)]
F9_LOOKUP = [(0, 'A5', 2), (2, 'F5', 2), (4, 'D5', 2), (6, 'F5', 2), (8, 'E5', 4), (12, 'G#5', 2), (14, 'B5', 2)]   # 見上げる


@song('bgm_battle_ch9_forest')
def bgm_battle_ch9_forest(p=None):
    """巨木の森の行進（9章ステージ1〜2 巨木の森・獣道の草原）：イの短調・76・4拍子・20小節（約63秒）。家より大きな木々の森。竜の角笛と巨木の笛が4度・5度の大きな跳躍で旋律を1オクターブずらして重ね、低い弦の合奏が太い和音、大地の太鼓が重い足取り（楽器紹介の最後の壮大さ）。
    【進行と感情】
      前奏 1〜4    i–♭VI–♭III–♭VII：低い弦の太い和音・大地の太鼓・葉のきらめき（三角波のはじき）。旋律はまだ無い
      主題 5〜16   i–♭VI–♭III–♭VII ／ i–♭VI–iv–V ／ ♭VI–♭VII–i–V：巨大な木々を見上げる畏れ。V は長調（E）
      見上げる 17〜20 iv–iv–V–V：角笛と笛が高く長い音で（A5→F5→D5→E5→G♯5→B5）、太鼓が強く。V から頭へ
    【旋律】E→A→E の4度・5度の跳躍で始まり、2回目は A5 まで上がる。主題の終わりは導音 G♯4
    【音色】暗いスーパーソウ・三角波のはじき（葉のきらめき）。竜の角笛・巨木の笛・低い弦の合奏・大地の太鼓・鳥（遠く）"""
    import make_bgm as OB
    prog = F9_PROG[:4] + F9_PROG + ['Dm', 'Dm', 'E', 'E']
    mel = [(16 + q, nn, l) for q, nn, l in F9_MEL] + [(64 + q, nn, l) for q, nn, l in F9_LOOKUP]

    def extra(m, b, st, cf, cn):
        look = b >= 16
        ch9_grand(m, st, cf, 4, 0.9 if b < 4 else 0.55, ((0, 1.0), (2, 0.7)) if not look else ((0, 1.0), (1.5, 0.6), (2, 0.85), (3.5, 0.6)))
        if b % 4 == 1: m.add('orgd', st + 2, OB.bird(0.04), pan=0.5)
        if b < 4:   # 前奏：低い角笛が和音で
            for j, f in enumerate(cf): m.add('org1', st, p_dragon_horn(f, 3.8 * m.beat, 0.55 if j == 0 else 0.45), pan=(-0.25, 0.0, 0.25)[j % 3])

    def double(m, q, f, l):
        m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.75)); m.add('org1', q, p_bass_flute(f / 2, l * m.beat * 0.95, 0.6), pan=0.3)
    cfg = dict(padwave='saw', padcut=1700, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 3.8, 1)], kicks=[], claps=[], hat_step=1, hat=0.15,
               rev=(4.0, 6000), double=double, org1=0.5, org2=0.45, orgd=0.5, pad=0.4, arp=(0.5, [0, 1, 2, 1], 4), pluck=0.3, crash_bars=(), rev_level=2.0)
    cfg.update(p or {})
    return image(76, 4, prog, mel, cfg, extra)



# ━━━━━━━━━━ 9章ステージ3・5（角の谷・大猿の岩山）の試作：大きな角の跡が残る谷（群れの暴走を45秒しのぐ）、岩の柱が並ぶ山（群れの長の大猿）━━━━━━━━━━
@song('sketch_ch9_canyon_a')
def sketch_ch9_canyon_a(p=None):
    """A 角の谷の轟き：ホの短調・84・4拍子・12小節。竜の角笛の旋律が、谷の左右から少し遅れて何度も返ってくる（こだま）。低い弦が8分で刻み、大地の太鼓が重く。
    【進行と感情】i–♭VI–iv–V ／ i–♭VI–♭VII–V ／ ♭VI–♭VII–i–V：深い谷の底から見上げる岩壁。V は長調（B）
    【旋律】B4→E5 の4度で始まり、C6 まで上がって、導音 D♯5 で止まる。こだまは1拍半あとと3拍あとに、左右に分かれて小さく返る
    【音色】暗いスーパーソウ。竜の角笛（旋律とこだま）・低い弦の合奏（8分の刻みと太い和音）・大地の太鼓（1・2.5・3.5拍）"""
    prog = ['Em', 'C', 'Am', 'B', 'Em', 'C', 'D', 'B', 'C', 'D', 'Em', 'B']
    mel = [(0, 'B4', 2), (2, 'E5', 2), (4, 'G5', 3), (7, 'E5', 1), (8, 'C5', 2), (10, 'E5', 1), (11, 'A5', 1), (12, 'F#5', 4),
           (16, 'G5', 2), (18, 'B5', 2), (20, 'C6', 2), (22, 'G5', 2), (24, 'A5', 2), (26, 'F#5', 1), (27, 'D5', 1), (28, 'D#5', 4),
           (32, 'E5', 2), (34, 'G5', 2), (36, 'F#5', 2), (38, 'A5', 2), (40, 'B5', 2), (42, 'G5', 2), (44, 'F#5', 2), (46, 'D#5', 2)]

    def extra(m, b, st, cf, cn):
        ch9_grand(m, st, cf, 4, 0.35, ((0, 1.0), (2.5, 0.6), (3.5, 0.45)))
        for i in range(8): m.add('org2', st + i * 0.5, v_low_strings(cf[0] * (2 if i % 4 == 3 else 1), 0.45 * m.beat, 0.55 if i % 2 == 0 else 0.4), pan=-0.15)

    def double(m, q, f, l):
        m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.85))
        m.add('org1', q + 1.5, p_dragon_horn(f / 2, l * m.beat * 0.9, 0.3), pan=-0.6)   # こだま（左）
        m.add('org1', q + 3, p_dragon_horn(f / 2, l * m.beat * 0.9, 0.15), pan=0.6)     # こだま（右）
    cfg = dict(padwave='saw', padcut=1600, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 3.8, 1)], kicks=[], claps=[], hat_step=0.5, hat=0.15,
               rev=(4.0, 5500), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.45, crash_bars=(), rev_level=2.0)
    cfg.update(p or {})
    return image(84, 4, prog, mel, cfg, extra)


@song('sketch_ch9_canyon_b')
def sketch_ch9_canyon_b(p=None):
    """B 群れの暴走：ニの短調・速い12拍（12/8・8分＝330）・12小節。ステージ3の「群れの暴走を45秒しのげ」。大地の太鼓が駆け足（ドン・ド・ドン）で打ち、低い弦が休みなく走り、竜の角笛が長く叫ぶ。
    【進行と感情】i–i–♭VI–♭VII ／ i–i–iv–V ／ ♭VI–♭VII–i–V：押し寄せる巨獣の群れ。止まらない緊張
    【旋律】角笛は1音を長く（付点2分）叫ぶ。A4→D5→F5 と上がり、C6 で頂点、最後は E5（V の音）に長く留まって頭へ
    【音色】暗いスーパーソウ。竜の角笛（長い叫び）・低い弦の合奏（休まない8分）・大地の太鼓（駆け足）・竜の息（場面の頭）"""
    prog = ['Dm', 'Dm', 'Bb', 'C', 'Dm', 'Dm', 'Gm', 'A', 'Bb', 'C', 'Dm', 'A']
    mel = [(0, 'A4', 6), (6, 'D5', 6), (12, 'F5', 6), (18, 'E5', 3), (21, 'D5', 3), (24, 'D5', 6), (30, 'F5', 6), (36, 'G5', 6), (42, 'E5', 6),
           (48, 'A5', 6), (54, 'F5', 6), (60, 'D5', 6), (66, 'A5', 6), (72, 'Bb5', 6), (78, 'G5', 6), (84, 'E5', 6), (90, 'C#5', 6),
           (96, 'D5', 3), (99, 'F5', 3), (102, 'Bb5', 6), (108, 'C6', 6), (114, 'G5', 6), (120, 'A5', 6), (126, 'F5', 6), (132, 'E5', 12)]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (2, 0.5), (3, 0.8), (6, 0.9), (8, 0.5), (9, 0.8)): m.add('orgd', st + q, p_giant_drum(v))   # 駆け足
        for i in range(12): m.add('org2', st + i, v_low_strings(cf[(0, 1, 2, 1)[i % 4]] * (2 if i % 6 == 5 else 1), 0.9 * m.beat, 0.5 if i % 3 == 0 else 0.38), pan=-0.15)
        if b in (0, 8): m.add('orgd', st, p_dragon_breath(6 * m.beat, 0.6))

    def double(m, q, f, l): m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.85))
    cfg = dict(padwave='saw', padcut=1600, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 5.5, 1), (6, 5.5, 1)], kicks=[], claps=[], hat_step=2, hat=0.15,
               rev=(3.0, 6000), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.45, crash_bars=(), rev_level=1.6)
    cfg.update(p or {})
    return image(330, 12, prog, mel, cfg, extra)


@song('sketch_ch9_canyon_c')
def sketch_ch9_canyon_c(p=None):
    """C 大猿の岩山：ハの短調・5拍子（3＋2・112）・12小節。岩の柱が並ぶ山。1小節ごとに、巨木の笛と竜の角笛が旋律を受け渡す（岩の柱の間で呼び合う）。低い弦が短く打ち込み、大地の太鼓が3＋2の頭で。
    【進行と感情】i–i–♭VI–♭VII ／ i–iv–V–V ／ ♭VI–♭VII–i–V：重い岩と、群れの長の威圧
    【旋律】3＋2の「長・短・長」。笛（偶数の小節）と角笛（奇数の小節）が交互に。C6 まで上がって、最後は D5（V の音）
    【音色】暗いスーパーソウ・三角波のはじき。巨木の笛と竜の角笛（受け渡し）・低い弦の合奏（短い打ち込みと和音）・大地の太鼓"""
    prog = ['Cm', 'Cm', 'Ab', 'Bb', 'Cm', 'Fm', 'G', 'G', 'Ab', 'Bb', 'Cm', 'G']
    rows = [['G4', 'C5', 'Eb5'], ['D5', 'C5', 'G4'], ['Ab4', 'C5', 'Eb5'], ['F5', 'D5', 'Bb4'], ['C5', 'Eb5', 'G5'], ['Ab5', 'F5', 'C5'],
            ['B4', 'D5', 'G5'], ['F5', 'D5', 'B4'], ['C5', 'Eb5', 'Ab5'], ['Bb5', 'F5', 'D5'], ['Eb5', 'G5', 'C6'], ['B5', 'G5', 'D5']]
    mel = [(b * 5 + q, nn, l) for b, row in enumerate(rows) for q, nn, l in zip((0, 2, 3), row, (2, 1, 2))]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (3, 0.8), (4, 0.5)): m.add('orgd', st + q, p_giant_drum(v))
        for q in (0, 3):
            for j, f in enumerate(cf): m.add('org2', st + q, v_low_strings(f, 0.6 * m.beat, 0.5), pan=(-0.3, 0.0, 0.3)[j % 3])   # 短い打ち込み
        for j, f in enumerate(cf): m.add('org2', st, v_low_strings(f * 2, 4.9 * m.beat, 0.25), pan=(-0.3, 0.0, 0.3)[j % 3])

    def double(m, q, f, l):
        if int(q // 5) % 2 == 0: m.add('org1', q, p_bass_flute(f / 2, l * m.beat * 0.95, 1.0), pan=0.25)
        else: m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.8), pan=-0.25)
    cfg = dict(padwave='saw', padcut=1600, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 2.8, 1), (3, 1.8, 1)], kicks=[], claps=[], hat_step=1, hat=0.15,
               rev=(3.5, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.45, arp=(0.5, [0, 1, 2, 1, 2], 4), pluck=0.3, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(112, 5, prog, mel, cfg, extra)


# ── 9章ステージ3・5（角の谷・大猿の岩山）の戦闘（2026-11-11 開発者が選んだ：案C 大猿の岩山）──
C9_ROWS = [['G4', 'C5', 'Eb5'], ['D5', 'C5', 'G4'], ['Ab4', 'C5', 'Eb5'], ['F5', 'D5', 'Bb4'], ['C5', 'Eb5', 'G5'], ['Ab5', 'F5', 'C5'],
           ['B4', 'D5', 'G5'], ['F5', 'D5', 'B4'], ['C5', 'Eb5', 'Ab5'], ['Bb5', 'F5', 'D5'], ['Eb5', 'G5', 'C6'], ['B5', 'G5', 'D5']]
C9_CHIEF = [['C6', 'Bb5', 'Ab5'], ['Bb5', 'F5', 'D5'], ['Eb5', 'G5', 'C6'], ['C6'], ['Ab5', 'F5', 'C5'], ['C5', 'F5', 'Ab5'], ['B5', 'G5', 'D5'], ['D5', 'B4']]   # 長の威圧


def _c9_bar(b, row):
    if len(row) == 1: return [(b * 5, row[0], 5)]
    if len(row) == 2: return [(b * 5, row[0], 3), (b * 5 + 3, row[1], 2)]
    return [(b * 5 + q, nn, l) for q, nn, l in zip((0, 2, 3), row, (2, 1, 2))]


@song('bgm_battle_ch9_canyon')
def bgm_battle_ch9_canyon(p=None):
    """大猿の岩山（9章ステージ3・5 角の谷・大猿の岩山）：ハの短調・5拍子（3＋2）・112・24小節（約64秒）。岩の柱が並ぶ山と、大きな角の跡が残る谷。巨木の笛と竜の角笛が1小節ずつ旋律を受け渡し（岩の柱の間で呼び合う）、低い弦の合奏が短く打ち込み、大地の太鼓が3＋2の頭で。
    【進行と感情】
      前奏 1〜4      i–i–♭VI–♭VII：低い弦の打ち込みと太鼓、低い角笛の和音。旋律はまだ無い
      主題 5〜16     i–i–♭VI–♭VII ／ i–iv–V–V ／ ♭VI–♭VII–i–V：重い岩と、群れの長の威圧。V は長調（G）
      長の威圧 17〜24 ♭VI–♭VII–i–i ／ iv–iv–V–V：笛と角笛が一緒に高く（C6 を1小節のばす）、太鼓が3＋2のすべての拍で。導音 B4 から頭へ
    【旋律】3＋2の「長・短・長」。笛（偶数の小節）と角笛（奇数の小節）が交互に
    【音色】暗いスーパーソウ・三角波のはじき。巨木の笛と竜の角笛（受け渡し）・低い弦の合奏（短い打ち込みと和音）・大地の太鼓"""
    prog = ['Cm', 'Cm', 'Ab', 'Bb'] + ['Cm', 'Cm', 'Ab', 'Bb', 'Cm', 'Fm', 'G', 'G', 'Ab', 'Bb', 'Cm', 'G'] + ['Ab', 'Bb', 'Cm', 'Cm', 'Fm', 'Fm', 'G', 'G']
    mel = [n for b, row in enumerate(C9_ROWS) for n in _c9_bar(b + 4, row)] + [n for b, row in enumerate(C9_CHIEF) for n in _c9_bar(b + 16, row)]

    def extra(m, b, st, cf, cn):
        chief = b >= 16
        drums = ((0, 1.0), (3, 0.8), (4, 0.5)) if not chief else ((0, 0.9), (1, 0.35), (2, 0.5), (3, 0.8), (4, 0.5))
        for q, v in drums: m.add('orgd', st + q, p_giant_drum(v))
        for q in (0, 3):
            for j, f in enumerate(cf): m.add('org2', st + q, v_low_strings(f, 0.6 * m.beat, 0.5), pan=(-0.3, 0.0, 0.3)[j % 3])   # 短い打ち込み
        for j, f in enumerate(cf): m.add('org2', st, v_low_strings(f * 2, 4.9 * m.beat, 0.5 if b < 4 else 0.25), pan=(-0.3, 0.0, 0.3)[j % 3])
        if b < 4:   # 前奏：低い角笛の和音
            for j, f in enumerate(cf): m.add('org1', st, p_dragon_horn(f, 4.8 * m.beat, 0.55 if j == 0 else 0.45), pan=(-0.25, 0.0, 0.25)[j % 3])

    def double(m, q, f, l):
        if q >= 80:   # 長の威圧：一緒に
            m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.5), pan=-0.25); m.add('org1', q, p_bass_flute(f / 2, l * m.beat * 0.95, 0.55), pan=0.25)
        elif int(q // 5) % 2 == 0: m.add('org1', q, p_bass_flute(f / 2, l * m.beat * 0.95, 1.0), pan=0.25)
        else: m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.8), pan=-0.25)
    cfg = dict(padwave='saw', padcut=1600, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 2.8, 1), (3, 1.8, 1)], kicks=[], claps=[], hat_step=1, hat=0.15,
               rev=(3.5, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.45, arp=(0.5, [0, 1, 2, 1, 2], 4), pluck=0.3, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(112, 5, prog, mel, cfg, extra)


# ━━━━━━━━━━ 9章ステージ6・8（雷の高原・嵐の断崖）の試作：雷の落ちる高原（雷を集める石柱を3つ壊す。雷を呼ぶ大鹿）、風の吹き荒れる断崖（嵐を呼ぶ大鷲が待つ）━━━━━━━━━━
def _grp(b, beats, row, starts, lens):
    """1小節の旋律：row の音を starts・lens の拍に置く（変わった拍子の区切り用）"""
    return [(b * beats + q, nn, l) for q, nn, l in zip(starts, row, lens)]


@song('sketch_ch9_storm_a')
def sketch_ch9_storm_a(p=None):
    """A 雷の高原：トの短調・7拍子（2＋2＋3）・132・12小節。低い弦が8分で休まず震え、竜の角笛が旋律を、4小節ごとに雷が落ちる。前のめりの7拍子で、落雷の続く高原を走る。
    【進行と感情】i–i–♭VI–♭VII ／ i–i–iv–V ／ ♭VI–♭VII–i–V：いつ落ちるか分からない雷の緊張。V は長調（D）
    【旋律】2＋2＋3の「短・短・長」。D5→G5→B♭5 と上がり、C6 で頂点。最後は F♯5（導音）にのばして頭へ
    【音色】暗いスーパーソウ。竜の角笛（旋律）・低い弦の合奏（8分の震え）・大地の太鼓（2＋2＋3の頭）・雷"""
    prog = ['Gm', 'Gm', 'Eb', 'F', 'Gm', 'Gm', 'Cm', 'D', 'Eb', 'F', 'Gm', 'D']
    rows = [['D5', 'G5', 'Bb5'], ['A5', 'G5', 'D5'], ['Eb5', 'G5', 'Bb5'], ['C6', 'A5', 'F5'], ['Bb5', 'A5', 'G5'], ['D5', 'F5', 'G5'],
            ['Eb5', 'G5', 'C6'], ['A5', 'F#5', 'D5'], ['Bb5', 'G5', 'Eb5'], ['A5', 'C6', 'F5'], ['G5', 'D5', 'Bb4'], ['A5', 'F#5']]
    mel = [n for b, row in enumerate(rows) for n in (_grp(b, 7, row, (0, 2, 4), (2, 2, 3)) if len(row) == 3 else _grp(b, 7, row, (0, 4), (4, 3)))]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (2, 0.6), (4, 0.8), (5.5, 0.4)): m.add('orgd', st + q, p_giant_drum(v))
        for i in range(14): m.add('org2', st + i * 0.5, v_low_strings(cf[(0, 0, 1, 1, 2, 2, 1)[i % 7]], 0.45 * m.beat, 0.5 if i in (0, 4, 8) else 0.36), pan=-0.15)   # 8分の震え
        for j, f in enumerate(cf): m.add('org2', st, v_low_strings(f * 2, 6.9 * m.beat, 0.22), pan=(-0.3, 0.0, 0.3)[j % 3])
        if b % 4 == 0: m.add('fx', st + 4, p_thunder(0.55), pan=(-0.4, 0.4)[b // 4 % 2])

    def double(m, q, f, l): m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.85))
    cfg = dict(padwave='saw', padcut=1600, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 1.8, 1), (2, 1.8, 1), (4, 2.8, 1)], kicks=[], claps=[], hat_step=1, hat=0.15,
               rev=(3.0, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.4, crash_bars=(), rev_level=1.6)
    cfg.update(p or {})
    return image(132, 7, prog, mel, cfg, extra)


@song('sketch_ch9_storm_b')
def sketch_ch9_storm_b(p=None):
    """B 嵐の断崖：ヘの短調・速い7拍子（7/8 を2つで1小節・8分＝300）・12小節。巨木の笛が8分で吹き荒れる風のように駆け、竜の角笛が2小節ごとに長く叫ぶ。低い弦が8分で走り、風の音。
    【進行と感情】i–♭VI–♭VII–V ／ i–♭VI–iv–V ／ ♭VI–♭VII–i–V：風に押される断崖の縁。V は長調（C）
    【旋律】2＋2＋3を2回。分散和音で上下に吹き抜け、C6 で頂点。最後は E5（導音）にのばして頭へ
    【音色】暗いスーパーソウ。巨木の笛（駆ける旋律）・竜の角笛（長い叫び）・低い弦の合奏（8分の走り）・大地の太鼓・風"""
    import make_bgm as OB
    prog = ['Fm', 'Db', 'Eb', 'C', 'Fm', 'Db', 'Bbm', 'C', 'Db', 'Eb', 'Fm', 'C']
    rows = [['C5', 'F5', 'Ab5', 'G5', 'F5', 'C5'], ['Db5', 'F5', 'Ab5', 'Bb5', 'Ab5', 'F5'], ['Eb5', 'G5', 'Bb5', 'C6', 'Bb5', 'G5'], ['E5', 'G5', 'C6', 'Bb5', 'G5', 'E5'],
            ['F5', 'Ab5', 'C6', 'Ab5', 'F5', 'C5'], ['Ab5', 'F5', 'Db5', 'Eb5', 'F5', 'Ab5'], ['Bb4', 'Db5', 'F5', 'Bb5', 'F5', 'Db5'], ['C5', 'E5', 'G5', 'Bb5', 'G5', 'E5'],
            ['Db5', 'F5', 'Ab5', 'C6', 'Ab5', 'F5'], ['Eb5', 'G5', 'Bb5', 'G5', 'Eb5', 'Bb4'], ['C5', 'F5', 'Ab5', 'C6', 'Ab5', 'F5'], ['G5', 'Bb5', 'G5', 'E5']]
    mel = [n for b, row in enumerate(rows) for n in (_grp(b, 14, row, (0, 2, 4, 7, 9, 11), (2, 2, 3, 2, 2, 3)) if len(row) == 6 else _grp(b, 14, row, (0, 2, 4, 7), (2, 2, 3, 7)))]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (4, 0.6), (7, 0.85), (11, 0.6)): m.add('orgd', st + q, p_giant_drum(v))
        for i in range(14): m.add('org2', st + i, v_low_strings(cf[(0, 1, 2, 1, 0, 1, 2)[i % 7]], 0.9 * m.beat, 0.48 if i % 7 in (0, 2, 4) else 0.34), pan=-0.15)
        if b % 2 == 0: m.add('org1', st, p_dragon_horn(cf[0], 13 * m.beat, 0.5), pan=-0.3)   # 長い叫び
        if b == 0: m.add('fx', st, OB.wind(12 * 14 * 60 / 300, 0.12))

    def double(m, q, f, l): m.add('org1', q, p_bass_flute(f / 2, l * m.beat * 0.95, 1.0), pan=0.25)
    cfg = dict(padwave='saw', padcut=1600, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 6.5, 1), (7, 6.5, 1)], kicks=[], claps=[], hat_step=2, hat=0.15,
               rev=(3.0, 6000), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.4, crash_bars=(), rev_level=1.6)
    cfg.update(p or {})
    return image(300, 14, prog, mel, cfg, extra)


@song('sketch_ch9_storm_c')
def sketch_ch9_storm_c(p=None):
    """C 雷を呼ぶ大鹿：ロの短調・ゆっくりの7拍子（3＋2＋2）・96・12小節。竜の角笛が和音で3＋2＋2の頭を打ち（雷鳴のように）、低い弦の合奏が旋律を歌う。太鼓の連打のあとに雷。重く、威圧的。
    【進行と感情】i–i–♭VI–♭VII ／ i–iv–V–V ／ ♭VI–♭VII–i–V：雷を呼ぶ巨大な鹿の威圧。V は長調（F♯）
    【旋律】3＋2＋2の「長・短・短」。F♯4→B4→D5 と上がり、B5 で頂点。最後は A♯5（導音）から頭へ
    【音色】暗いスーパーソウ・三角波のはじき。低い弦の合奏（旋律）・竜の角笛（和音の打ち込み）・大地の太鼓（連打）・雷"""
    prog = ['Bm', 'Bm', 'G', 'A', 'Bm', 'Em', 'F#', 'F#', 'G', 'A', 'Bm', 'F#']
    rows = [['F#4', 'B4', 'D5'], ['C#5', 'B4', 'F#4'], ['G4', 'B4', 'D5'], ['E5', 'C#5', 'A4'], ['B4', 'D5', 'F#5'], ['G5', 'E5', 'B4'],
            ['A#4', 'C#5', 'F#5'], ['E5', 'C#5', 'A#4'], ['B4', 'D5', 'G5'], ['A5', 'E5', 'C#5'], ['D5', 'F#5', 'B5'], ['A#5', 'F#5', 'C#5']]
    mel = [n for b, row in enumerate(rows) for n in _grp(b, 7, row, (0, 3, 5), (3, 2, 2))]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (3, 0.75), (5, 0.6)): m.add('orgd', st + q, p_giant_drum(v))
        if b % 4 == 3:
            for i, q in enumerate((5.5, 6, 6.25, 6.5, 6.75)): m.add('orgd', st + q, p_giant_drum(0.35 + 0.1 * i))   # 連打
        if b % 4 == 0 and b > 0 or b == 0: m.add('fx', st, p_thunder(0.5), pan=(-0.35, 0.35)[b // 4 % 2])
        for q, v in ((0, 0.55), (3, 0.4), (5, 0.4)):
            for j, f in enumerate(cf): m.add('org1', st + q, p_dragon_horn(f, 0.8 * m.beat, v), pan=(-0.3, 0.0, 0.3)[j % 3])   # 和音の打ち込み
        for j, f in enumerate(cf): m.add('org2', st, v_low_strings(f, 6.9 * m.beat, 0.25), pan=(-0.3, 0.0, 0.3)[j % 3])

    def double(m, q, f, l): m.add('org2', q, v_low_strings(f / 2, l * m.beat * 0.95, 1.0), pan=0.15); m.add('org2', q, v_low_strings(f, l * m.beat * 0.95, 0.4), pan=-0.15)
    cfg = dict(padwave='saw', padcut=1600, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 2.8, 1), (3, 1.8, 1), (5, 1.8, 1)], kicks=[], claps=[], hat_step=1, hat=0.15,
               rev=(3.5, 6000), double=double, org1=0.45, org2=0.5, orgd=0.5, pad=0.4, arp=(0.5, [0, 1, 2, 1, 2, 1, 0], 4), pluck=0.25, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(96, 7, prog, mel, cfg, extra)


# ── 9章ステージ6・8（雷の高原・嵐の断崖）の戦闘（2026-11-11 開発者が選んだ：案C 雷を呼ぶ大鹿）──
@song('bgm_battle_ch9_storm')
def bgm_battle_ch9_storm(p=None):
    """雷を呼ぶ大鹿（9章ステージ6・8 雷の高原・嵐の断崖）：ロの短調・ゆっくりの7拍子（3＋2＋2）・96・14小節（約61秒）。雷の落ちる高原と、風の吹き荒れる断崖。竜の角笛が和音で3＋2＋2の頭を雷鳴のように打ち、低い弦の合奏が旋律を歌う。太鼓の連打のあとに雷。
    【進行と感情】
      前奏 1〜2     i–V：角笛の和音の打ち込みと太鼓、雷。旋律はまだ無い
      主題 3〜14    i–i–♭VI–♭VII ／ i–iv–V–V ／ ♭VI–♭VII–i–V：雷を呼ぶ巨大な鹿の威圧。V は長調（F♯）。最後の4小節は太鼓の連打が毎小節に
    【旋律】3＋2＋2の「長・短・短」。F♯4→B4→D5 と上がり、B5 で頂点。最後は A♯5（導音）から頭へ
    【音色】暗いスーパーソウ・三角波のはじき。低い弦の合奏（旋律）・竜の角笛（和音の打ち込み）・大地の太鼓（連打）・雷"""
    prog = ['Bm', 'F#'] + ['Bm', 'Bm', 'G', 'A', 'Bm', 'Em', 'F#', 'F#', 'G', 'A', 'Bm', 'F#']
    rows = [['F#4', 'B4', 'D5'], ['C#5', 'B4', 'F#4'], ['G4', 'B4', 'D5'], ['E5', 'C#5', 'A4'], ['B4', 'D5', 'F#5'], ['G5', 'E5', 'B4'],
            ['A#4', 'C#5', 'F#5'], ['E5', 'C#5', 'A#4'], ['B4', 'D5', 'G5'], ['A5', 'E5', 'C#5'], ['D5', 'F#5', 'B5'], ['A#5', 'F#5', 'C#5']]
    mel = [n for b, row in enumerate(rows) for n in _grp(b + 2, 7, row, (0, 3, 5), (3, 2, 2))]

    def extra(m, b, st, cf, cn):
        top = b >= 10
        for q, v in ((0, 1.0), (3, 0.75), (5, 0.6)): m.add('orgd', st + q, p_giant_drum(v))
        if b % 4 == 1 or top:
            for i, q in enumerate((5.5, 6, 6.25, 6.5, 6.75)): m.add('orgd', st + q, p_giant_drum(0.3 + 0.08 * i))   # 連打
        if b in (0, 2, 6, 10): m.add('fx', st, p_thunder(0.5), pan=(-0.35, 0.35)[b // 4 % 2])
        for q, v in ((0, 0.55), (3, 0.4), (5, 0.4)):
            for j, f in enumerate(cf): m.add('org1', st + q, p_dragon_horn(f, 0.8 * m.beat, v * (1.5 if b < 2 else 1)), pan=(-0.3, 0.0, 0.3)[j % 3])   # 和音の打ち込み
        for j, f in enumerate(cf): m.add('org2', st, v_low_strings(f, 6.9 * m.beat, 0.6 if b < 2 else 0.25), pan=(-0.3, 0.0, 0.3)[j % 3])

    def double(m, q, f, l): m.add('org2', q, v_low_strings(f / 2, l * m.beat * 0.95, 1.0), pan=0.15); m.add('org2', q, v_low_strings(f, l * m.beat * 0.95, 0.4), pan=-0.15)
    cfg = dict(padwave='saw', padcut=1600, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 2.8, 1), (3, 1.8, 1), (5, 1.8, 1)], kicks=[], claps=[], hat_step=1, hat=0.15,
               rev=(3.5, 6000), double=double, org1=0.45, org2=0.5, orgd=0.5, pad=0.4, arp=(0.5, [0, 1, 2, 1, 2, 1, 0], 4), pluck=0.25, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(96, 7, prog, mel, cfg, extra)


# ━━━━━━━━━━ 9章ステージ7・10・11（竜の民の村・竜の参道・竜の門）の試作：竜の像のある村（竜に仕える民が初めて出る）、竜の像が並ぶ石の参道、山を削った巨大な門。竜の領域は3拍子、竜に仕える民の合唱を少し ━━━━━━━━━━
@song('sketch_ch9_dragon_a')
def sketch_ch9_dragon_a(p=None):
    """A 竜の民の祈り：ニの短調・3拍子・84・12小節。竜に仕える民の合唱が2小節ごとに和音をハミングし、竜の角笛が祈りの旋律を。低い弦の合奏と、1拍目の大地の太鼓。竜を敬う民の、静かで揺るがない信仰。
    【進行と感情】i–♭VI–iv–V ／ i–♭III–iv–V ／ ♭VI–♭VII–i–V：古くから竜に仕えてきた民の重さ。V は長調（A）
    【旋律】A4→D5→F5 と上がる祈り。2回目は A5、最後は C6 まで上がり、導音 C♯5 から頭へ
    【音色】暗いスーパーソウ。竜の角笛（旋律）・竜に仕える民の合唱（4声のハミング）・低い弦の合奏・大地の太鼓（1拍目）"""
    prog = ['Dm', 'Bb', 'Gm', 'A', 'Dm', 'F', 'Gm', 'A', 'Bb', 'C', 'Dm', 'A']
    mel = [(0, 'A4', 2), (2, 'D5', 1), (3, 'F5', 2), (5, 'E5', 1), (6, 'D5', 2), (8, 'Bb4', 1), (9, 'A4', 3),
           (12, 'A4', 1), (13, 'D5', 1), (14, 'F5', 1), (15, 'A5', 2), (17, 'G5', 1), (18, 'F5', 2), (20, 'G5', 1), (21, 'E5', 3),
           (24, 'F5', 2), (26, 'G5', 1), (27, 'G5', 2), (29, 'C6', 1), (30, 'A5', 3), (33, 'C#5', 3)]

    def extra(m, b, st, cf, cn):
        ch9_grand(m, st, cf, 3, 0.4, ((0, 1.0), (2, 0.4)))
        if b % 2 == 0: harm_choir(m, 'org2', st, cf[2] * 2, cf, 5.8 * m.beat, 0.8, 'o')   # 民の合唱（ハミング）

    def double(m, q, f, l): m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.85))
    cfg = dict(padwave='saw', padcut=1600, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 2.8, 1)], kicks=[], claps=[], hat_step=1, hat=0.12,
               rev=(4.0, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.4, arp=(0.5, [0, 1, 2, 1, 2, 1], 4), pluck=0.25, crash_bars=(), rev_level=2.0)
    cfg.update(p or {})
    return image(84, 3, prog, mel, cfg, extra)


@song('sketch_ch9_dragon_b')
def sketch_ch9_dragon_b(p=None):
    """B 竜の参道：ホの短調・3拍子・108・12小節。竜の像が並ぶ石の参道を進む行進。大地の太鼓が1・3拍で重く、低い弦が8分で歩き、竜の角笛と巨木の笛が旋律を重ねる。4小節目ごとの長い音で、民の合唱が加わる。
    【進行と感情】i–♭VI–♭VII–V ／ i–♭VI–iv–V ／ ♭VI–♭VII–i–V：竜の巣へ近づく畏れと、門を守る民の気配。V は長調（B）
    【旋律】E5→B4 で始まり、分散和音で C6 まで上がる。4小節目ごとに導音 D♯5 や F♯5 に長く留まる（そこで合唱）
    【音色】暗いスーパーソウ。竜の角笛と巨木の笛（旋律）・竜に仕える民の合唱（長い音）・低い弦の合奏（8分の歩み）・大地の太鼓"""
    prog = ['Em', 'C', 'D', 'B', 'Em', 'C', 'Am', 'B', 'C', 'D', 'Em', 'B']
    mel = [(0, 'E5', 2), (2, 'B4', 1), (3, 'C5', 1), (4, 'E5', 1), (5, 'G5', 1), (6, 'F#5', 2), (8, 'D5', 1), (9, 'D#5', 3),
           (12, 'G5', 2), (14, 'E5', 1), (15, 'E5', 1), (16, 'G5', 1), (17, 'C6', 1), (18, 'B5', 2), (20, 'A5', 1), (21, 'F#5', 3),
           (24, 'G5', 1), (25, 'E5', 1), (26, 'C5', 1), (27, 'A5', 1), (28, 'F#5', 1), (29, 'D5', 1), (30, 'E5', 1), (31, 'G5', 1), (32, 'B5', 1), (33, 'D#5', 3)]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (2, 0.65)): m.add('orgd', st + q, p_giant_drum(v))
        for i in range(6): m.add('org2', st + i * 0.5, v_low_strings(cf[(0, 2, 1, 2, 0, 2)[i]], 0.45 * m.beat, 0.5 if i % 2 == 0 else 0.36), pan=-0.15)   # 8分の歩み
        for j, f in enumerate(cf): m.add('org2', st, v_low_strings(f * 2, 2.9 * m.beat, 0.22), pan=(-0.3, 0.0, 0.3)[j % 3])

    def double(m, q, f, l):
        m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.75)); m.add('org1', q, p_bass_flute(f / 2, l * m.beat * 0.95, 0.6), pan=0.3)
        if l >= 3: harm_choir(m, 'org1', q, f, chord(['Em', 'C', 'D', 'B', 'Em', 'C', 'Am', 'B', 'C', 'D', 'Em', 'B'][int(q // 3)]), l * m.beat * 0.95, 0.9, 'a')   # 長い音で民の合唱
    cfg = dict(padwave='saw', padcut=1600, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 1.8, 1), (2, 0.9, 1)], kicks=[], claps=[], hat_step=1, hat=0.12,
               rev=(3.5, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.4, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(108, 3, prog, mel, cfg, extra)


@song('sketch_ch9_dragon_c')
def sketch_ch9_dragon_c(p=None):
    """C 竜の門：変ロの短調・ゆっくりの3拍子・72・12小節。山を削った巨大な門。竜に仕える民の合唱が4声で旋律を歌い、竜の角笛が1オクターブ下で重ねる。低い弦の合奏が長く、4小節ごとに竜の息。とても大きく、ゆっくり。
    【進行と感情】i–i–♭VI–♭VII ／ i–iv–V–V ／ ♭VI–♭VII–i–V：門の向こうにいる竜への畏れ。V は長調（F）
    【旋律】F4→B♭4→D♭5 と上がる長い音。G♭5 で頂点、最後は導音 A4 から頭へ
    【音色】暗いスーパーソウ。竜に仕える民の合唱（4声の旋律）・竜の角笛（1オクターブ下）・低い弦の合奏・大地の太鼓・竜の息"""
    prog = ['Bbm', 'Bbm', 'Gb', 'Ab', 'Bbm', 'Ebm', 'F', 'F', 'Gb', 'Ab', 'Bbm', 'F']
    mel = [(0, 'F4', 3), (3, 'Bb4', 2), (5, 'Db5', 1), (6, 'Db5', 2), (8, 'Eb5', 1), (9, 'C5', 3), (12, 'Db5', 2), (14, 'F5', 1), (15, 'Gb5', 2), (17, 'Eb5', 1), (18, 'F5', 3), (21, 'A4', 3),
           (24, 'Bb4', 2), (26, 'Db5', 1), (27, 'Eb5', 2), (29, 'F5', 1), (30, 'F5', 2), (32, 'Db5', 1), (33, 'A4', 3)]

    def extra(m, b, st, cf, cn):
        ch9_grand(m, st, cf, 3, 0.75 if b < 4 else 0.5, ((0, 1.0), (2, 0.45)))
        if b % 4 == 0: m.add('fx', st, p_dragon_breath(3 * m.beat, 0.5), pan=(-0.3, 0.3)[b // 4 % 2])

    def double(m, q, f, l):
        harm_choir(m, 'org1', q, f, chord(['Bbm', 'Bbm', 'Gb', 'Ab', 'Bbm', 'Ebm', 'F', 'F', 'Gb', 'Ab', 'Bbm', 'F'][int(q // 3)]), l * m.beat * 0.95, 1.2 * (1.6 if f < hz('C5') else 1.25 if f < hz('E5') else 1.0), 'a')   # 低い所は声が細いので大きく
        m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.6), pan=-0.2)
    cfg = dict(padwave='saw', padcut=1600, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 2.8, 1)], kicks=[], claps=[], hat_step=1, hat=0.1,
               rev=(4.5, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.4, crash_bars=(), rev_level=2.2)
    cfg.update(p or {})
    return image(72, 3, prog, mel, cfg, extra)


# ── 9章ステージ7・10・11（竜の民の村・竜の参道・竜の門）の戦闘（2026-11-11 開発者が選んだ：案B 竜の参道）──
D9_PROG = ['Em', 'C', 'D', 'B', 'Em', 'C', 'Am', 'B', 'C', 'D', 'Em', 'B']
D9_MEL = [(0, 'E5', 2), (2, 'B4', 1), (3, 'C5', 1), (4, 'E5', 1), (5, 'G5', 1), (6, 'F#5', 2), (8, 'D5', 1), (9, 'D#5', 3),
          (12, 'G5', 2), (14, 'E5', 1), (15, 'E5', 1), (16, 'G5', 1), (17, 'C6', 1), (18, 'B5', 2), (20, 'A5', 1), (21, 'F#5', 3),
          (24, 'G5', 1), (25, 'E5', 1), (26, 'C5', 1), (27, 'A5', 1), (28, 'F#5', 1), (29, 'D5', 1), (30, 'E5', 1), (31, 'G5', 1), (32, 'B5', 1), (33, 'D#5', 3)]
D9_GATE = [(0, 'G5', 2), (2, 'E5', 1), (3, 'C6', 3), (6, 'A5', 2), (8, 'F#5', 1), (9, 'D5', 3), (12, 'C5', 2), (14, 'E5', 1), (15, 'A5', 3), (18, 'B5', 3), (21, 'D#5', 3)]   # 門の前


@song('bgm_battle_ch9_dragon')
def bgm_battle_ch9_dragon(p=None):
    """竜の参道（9章ステージ7・10・11 竜の民の村・竜の参道・竜の門）：ホの短調・3拍子・108・36小節（約60秒）。竜の像が並ぶ石の参道を進む行進。大地の太鼓が1・3拍で重く、低い弦が8分で歩き、竜の角笛と巨木の笛が旋律を重ね、長い音で竜に仕える民の合唱が加わる。
    【進行と感情】
      前奏 1〜4      i–♭VI–♭VII–V：低い弦の歩みと太鼓、民の合唱のハミング。旋律はまだ無い
      主題 5〜16     i–♭VI–♭VII–V ／ i–♭VI–iv–V ／ ♭VI–♭VII–i–V：竜の巣へ近づく畏れ。4小節目ごとの長い音で合唱
      主題2 17〜28   同じ旋律に、2小節ごとの合唱のハミングと3拍目の太鼓を足す：門を守る民の気配が濃くなる
      門の前 29〜36  ♭VI–♭VI–♭VII–♭VII–iv–iv–V–V：長い音ごとに合唱。C6・B5 の高い音から導音 D♯5 へ、V から頭へ
    【旋律】E5→B4 で始まり、分散和音で C6 まで上がる
    【音色】暗いスーパーソウ。竜の角笛と巨木の笛（旋律）・竜に仕える民の合唱（4声）・低い弦の合奏（8分の歩み）・大地の太鼓"""
    gate_prog = ['C', 'C', 'D', 'D', 'Am', 'Am', 'B', 'B']
    prog = D9_PROG[:4] + D9_PROG + D9_PROG + gate_prog
    mel = [(12 + q, nn, l) for q, nn, l in D9_MEL] + [(48 + q, nn, l) for q, nn, l in D9_MEL] + [(84 + q, nn, l) for q, nn, l in D9_GATE]

    def extra(m, b, st, cf, cn):
        second = 16 <= b < 28
        for q, v in ((0, 1.0), (2, 0.65)) + (((1, 0.35),) if second or b >= 28 else ()): m.add('orgd', st + q, p_giant_drum(v))
        for i in range(6): m.add('org2', st + i * 0.5, v_low_strings(cf[(0, 2, 1, 2, 0, 2)[i]], 0.45 * m.beat, 0.5 if i % 2 == 0 else 0.36), pan=-0.15)   # 8分の歩み
        for j, f in enumerate(cf): m.add('org2', st, v_low_strings(f * 2, 2.9 * m.beat, 0.35 if b < 4 else 0.22), pan=(-0.3, 0.0, 0.3)[j % 3])
        if (b < 4 or second) and b % 2 == 0: harm_choir(m, 'org2', st, cf[2] * 2, cf, 5.8 * m.beat, 0.9 if b < 4 else 0.45, 'o')   # 民の合唱（ハミング）

    def double(m, q, f, l):
        k = 1.3 if f < hz('D5') else 1.0   # 低い音は細いので少し大きく
        m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.75 * k)); m.add('org1', q, p_bass_flute(f / 2, l * m.beat * 0.95, 0.6 * k), pan=0.3)
        if l >= 3: harm_choir(m, 'org1', q, f, chord(prog[int(q // 3)]), l * m.beat * 0.95, 0.65 if f >= hz('F#5') else 0.9, 'a')   # 長い音で民の合唱（高い音は目立つので小さく）
    cfg = dict(padwave='saw', padcut=1600, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 1.8, 1), (2, 0.9, 1)], kicks=[], claps=[], hat_step=1, hat=0.12,
               rev=(3.5, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.4, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(108, 3, prog, mel, cfg, extra)


# ━━━━━━━━━━ 9章の基本の曲（ステージ4・9・12 古亀の湖・巨獣の墓場・竜の巣）の試作：島のような亀が眠る湖、巨大な骨が眠る谷、山の頂の巨大な巣 ━━━━━━━━━━
@song('sketch_ch9_base_a')
def sketch_ch9_base_a(p=None):
    """A 古き大陸の主題：ニの短調・80・4拍子・12小節。9章の主題。楽器紹介の最後のように全部の楽器が一緒に鳴る：竜の角笛と巨木の笛の旋律、低い弦の太い和音、大地の太鼓、後半は民の合唱のハミングと竜の息、雷。
    【進行と感情】i–♭VI–♭III–♭VII ／ i–♭VI–iv–V ／ ♭VI–♭VII–i–V：人より古い大陸と、そこに住む強大な種族への畏れ。V は長調（A）
    【旋律】D5→A4→D5→F5 の主題。3回目は B♭5→C6 まで上がり、導音 C♯5 から頭へ
    【音色】暗いスーパーソウ・三角波のはじき。竜の角笛・巨木の笛・低い弦の合奏・大地の太鼓・竜に仕える民の合唱（ハミング）・竜の息・雷"""
    prog = ['Dm', 'Bb', 'F', 'C', 'Dm', 'Bb', 'Gm', 'A', 'Bb', 'C', 'Dm', 'A']
    mel = [(0, 'D5', 2), (2, 'A4', 1), (3, 'D5', 1), (4, 'F5', 2), (6, 'E5', 1), (7, 'D5', 1), (8, 'C5', 2), (10, 'F5', 2), (12, 'E5', 2), (14, 'G5', 2),
           (16, 'A5', 2), (18, 'F5', 1), (19, 'D5', 1), (20, 'F5', 2), (22, 'D5', 1), (23, 'Bb4', 1), (24, 'D5', 2), (26, 'G5', 2), (28, 'E5', 2), (30, 'C#5', 2),
           (32, 'D5', 1), (33, 'F5', 1), (34, 'Bb5', 2), (36, 'A5', 1), (37, 'G5', 1), (38, 'C6', 2), (40, 'A5', 3), (43, 'F5', 1), (44, 'E5', 2), (46, 'C#5', 2)]

    def extra(m, b, st, cf, cn):
        ch9_grand(m, st, cf, 4, 0.85 if b < 4 else 0.5, ((0, 1.0), (2, 0.7)) if b < 8 else ((0, 1.0), (1.5, 0.5), (2, 0.8), (3.5, 0.5)))
        if b % 2 == 0: harm_choir(m, 'org2', st, cf[2] * 2, cf, 7.8 * m.beat, 0.7 if b < 4 else 0.55, 'o')   # 民の合唱（ハミング）
        if b == 4: m.add('fx', st, p_dragon_breath(4 * m.beat, 0.45), pan=-0.3)
        if b == 8: m.add('fx', st, p_thunder(0.45), pan=0.35)

    def double(m, q, f, l):
        m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.75)); m.add('org1', q, p_bass_flute(f / 2, l * m.beat * 0.95, 0.6), pan=0.3)
    cfg = dict(padwave='saw', padcut=1700, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 3.8, 1)], kicks=[], claps=[], hat_step=1, hat=0.12,
               rev=(4.0, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.4, arp=(0.5, [0, 1, 2, 1], 4), pluck=0.25, crash_bars=(), rev_level=2.0)
    cfg.update(p or {})
    return image(80, 4, prog, mel, cfg, extra)


@song('sketch_ch9_base_b')
def sketch_ch9_base_b(p=None):
    """B 巨獣の墓場：嬰ヘの短調・ゆっくりの6拍子（8分＝150）・12小節。巨大な骨が眠る谷。巨木の笛がひとりで長く歌い、低い弦の合奏が低く長く、大地の太鼓は遠く。4小節ごとに竜の息、遠くで竜の角笛。
    【進行と感情】i–i–♭VI–♭VI ／ iv–iv–V–V ／ ♭VI–♭VII–i–V：大陸に生きた巨獣たちの長い時間と、その終わり。V は長調（C♯）
    【旋律】C♯5→F♯5 の4度で始まり、和音に2小節ずつ留まって長くのばす。B5 まで上がり、最後は E♯5（導音）にのばして頭へ
    【音色】暗いスーパーソウ。巨木の笛（ひとりの旋律）・低い弦の合奏（低く長い和音）・大地の太鼓（遠く）・竜の角笛（遠く）・竜の息・風"""
    import make_bgm as OB
    prog = ['F#m', 'F#m', 'D', 'D', 'Bm', 'Bm', 'C#', 'C#', 'D', 'E', 'F#m', 'C#']
    mel = [(0, 'C#5', 3), (3, 'F#5', 2), (5, 'E5', 1), (6, 'C#5', 6), (12, 'D5', 3), (15, 'F#5', 2), (17, 'A5', 1), (18, 'F#5', 6),
           (24, 'B4', 3), (27, 'D5', 2), (29, 'F#5', 1), (30, 'E5', 3), (33, 'D5', 3), (36, 'C#5', 3), (39, 'E#5', 2), (41, 'G#5', 1), (42, 'G#5', 6),
           (48, 'A5', 3), (51, 'F#5', 3), (54, 'G#5', 3), (57, 'B5', 3), (60, 'A5', 3), (63, 'F#5', 3), (66, 'E#5', 6)]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 0.8), (3, 0.4)): m.add('orgd', st + q, p_giant_drum(v))
        for j, f in enumerate(cf): m.add('org2', st, v_low_strings(f, 5.9 * m.beat, 0.6), pan=(-0.3, 0.0, 0.3)[j % 3])
        if b % 4 == 0: m.add('fx', st, p_dragon_breath(6 * m.beat, 0.4), pan=(-0.4, 0.4)[b // 4 % 2])
        if b % 4 == 2: m.add('org1', st, p_dragon_horn(cf[0], 11 * m.beat, 0.3), pan=-0.5)   # 遠くの角笛
        if b == 0: m.add('fx', st, OB.wind(12 * 6 * 60 / 150, 0.08))

    def double(m, q, f, l): m.add('org1', q, p_bass_flute(f / 2, l * m.beat * 0.95, 1.1), pan=0.15)
    cfg = dict(padwave='saw', padcut=1500, leadwave='saw', lead=0.0, bright=0.75, bass_pat=[(0, 5.5, 1)], kicks=[], claps=[], hat_step=3, hat=0.1,
               rev=(4.5, 6000), dly_beats=3, double=double, org1=0.5, org2=0.45, orgd=0.5, pad=0.4, crash_bars=(), rev_level=2.2)
    cfg.update(p or {})
    return image(150, 6, prog, mel, cfg, extra)


@song('sketch_ch9_base_c')
def sketch_ch9_base_c(p=None):
    """C 山頂の巣へ：嬰ハの短調・72・4拍子・12小節。低音が i–♭VII–♭VI–V と一段ずつ下りる嘆きの進行を繰り返し、低い弦が8分で刻み、竜の角笛が旋律を、長い音で民の合唱が重なる。山の頂へ登りつめる重さ。
    【進行と感情】i–♭VII–♭VI–V を2回、♭VI–♭VII–i–V：下りる低音と、上へ向かう旋律のぶつかり。V は長調（G♯）
    【旋律】G♯5→E5→F♯5 と下りてくる嘆き。2回目は B5 まで上がり、最後は導音 B♯4（C5）に長く留まって頭へ
    【音色】暗いスーパーソウ。竜の角笛（旋律）・竜に仕える民の合唱（長い音）・低い弦の合奏（8分の刻み）・大地の太鼓"""
    prog = ['C#m', 'B', 'A', 'G#', 'C#m', 'B', 'A', 'G#', 'A', 'B', 'C#m', 'G#']
    mel = [(0, 'G#5', 3), (3, 'E5', 1), (4, 'F#5', 3), (7, 'D#5', 1), (8, 'E5', 2), (10, 'C#5', 2), (12, 'C5', 4),
           (16, 'C#5', 1), (17, 'E5', 1), (18, 'G#5', 2), (20, 'F#5', 1), (21, 'A5', 1), (22, 'B5', 2), (24, 'A5', 2), (26, 'E5', 2), (28, 'G#5', 4),
           (32, 'A5', 2), (34, 'E5', 2), (36, 'F#5', 2), (38, 'B5', 2), (40, 'G#5', 3), (43, 'E5', 1), (44, 'C5', 4)]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (2, 0.7), (3.5, 0.4)): m.add('orgd', st + q, p_giant_drum(v))
        for i in range(8): m.add('org2', st + i * 0.5, v_low_strings(cf[0] * (2 if i % 4 == 2 else 1), 0.45 * m.beat, 0.5 if i % 2 == 0 else 0.36), pan=-0.15)   # 8分の刻み
        for j, f in enumerate(cf): m.add('org2', st, v_low_strings(f * 2, 3.9 * m.beat, 0.25), pan=(-0.3, 0.0, 0.3)[j % 3])

    def double(m, q, f, l):
        m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.85))
        if l >= 3: harm_choir(m, 'org1', q, f, chord(prog[int(q // 4)]), l * m.beat * 0.95, 0.7 if f >= hz('F#5') else 1.0, 'a')   # 長い音で民の合唱
    cfg = dict(padwave='saw', padcut=1600, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 3.8, 1)], kicks=[], claps=[], hat_step=1, hat=0.12,
               rev=(4.0, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.4, crash_bars=(), rev_level=2.0)
    cfg.update(p or {})
    return image(72, 4, prog, mel, cfg, extra)


# ── 9章の基本の曲（ステージ4・9・12 古亀の湖・巨獣の墓場・竜の巣）（2026-11-11 開発者が選んだ：案C 山頂の巣へ）──
B9_PROG = ['C#m', 'B', 'A', 'G#', 'C#m', 'B', 'A', 'G#', 'A', 'B', 'C#m', 'G#']
B9_MEL = [(0, 'G#5', 3), (3, 'E5', 1), (4, 'F#5', 3), (7, 'D#5', 1), (8, 'E5', 2), (10, 'C#5', 2), (12, 'C5', 4),
          (16, 'C#5', 1), (17, 'E5', 1), (18, 'G#5', 2), (20, 'F#5', 1), (21, 'A5', 1), (22, 'B5', 2), (24, 'A5', 2), (26, 'E5', 2), (28, 'G#5', 4),
          (32, 'A5', 2), (34, 'E5', 2), (36, 'F#5', 2), (38, 'B5', 2), (40, 'G#5', 3), (43, 'E5', 1), (44, 'C5', 4)]
B9_SUMMIT = [(0, 'A5', 4), (4, 'B5', 4), (8, 'G#5', 3), (11, 'D#5', 1), (12, 'C5', 4)]   # 頂へ


@song('bgm_battle_ch9')
def bgm_battle_ch9(p=None):
    """山頂の巣へ（9章の基本の曲。ステージ4・9・12 古亀の湖・巨獣の墓場・竜の巣）：嬰ハの短調・72・4拍子・18小節（約60秒）。低音が i–♭VII–♭VI–V と一段ずつ下りる嘆きの進行を繰り返し、低い弦が8分で刻み、竜の角笛が旋律を、長い音で竜に仕える民の合唱が重なる。山の頂へ登りつめる重さ。
    【進行と感情】
      前奏 1〜2   i–V：低い弦の刻みと太鼓、民の合唱のハミング。旋律はまだ無い
      主題 3〜14  i–♭VII–♭VI–V を2回、♭VI–♭VII–i–V：下りる低音と、上へ向かう旋律のぶつかり。V は長調（G♯）
      頂へ 15〜18 ♭VI–♭VII–V–V：角笛と合唱が A5→B5→G♯5 と高く長く、太鼓が強く。導音 B♯4（C5）から頭へ
    【旋律】G♯5→E5→F♯5 と下りてくる嘆き。2回目は B5 まで上がる
    【音色】暗いスーパーソウ。竜の角笛（旋律）・竜に仕える民の合唱（長い音）・低い弦の合奏（8分の刻み）・大地の太鼓"""
    prog = ['C#m', 'G#'] + B9_PROG + ['A', 'B', 'G#', 'G#']
    mel = [(8 + q, nn, l) for q, nn, l in B9_MEL] + [(56 + q, nn, l) for q, nn, l in B9_SUMMIT]

    def extra(m, b, st, cf, cn):
        top = b >= 14
        for q, v in ((0, 1.0), (2, 0.7), (3.5, 0.4)) if not top else ((0, 1.0), (1, 0.45), (2, 0.8), (3, 0.5), (3.5, 0.6)): m.add('orgd', st + q, p_giant_drum(v))
        for i in range(8): m.add('org2', st + i * 0.5, v_low_strings(cf[0] * (2 if i % 4 == 2 else 1), 0.45 * m.beat, 0.5 if i % 2 == 0 else 0.36), pan=-0.15)   # 8分の刻み
        for j, f in enumerate(cf): m.add('org2', st, v_low_strings(f * 2, 3.9 * m.beat, 0.3 if b < 2 else 0.25), pan=(-0.3, 0.0, 0.3)[j % 3])
        if b < 2: harm_choir(m, 'org2', st, cf[2] * 2, cf, 3.9 * m.beat, 0.55, 'o')   # 前奏：民の合唱のハミング

    def double(m, q, f, l):
        m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.85))
        if l >= 3: harm_choir(m, 'org1', q, f, chord(prog[int(q // 4)]), l * m.beat * 0.95, 0.5 if f >= hz('F#5') else 1.3 if f < hz('D5') else 1.0, 'a')   # 長い音で民の合唱
    cfg = dict(padwave='saw', padcut=1600, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 3.8, 1)], kicks=[], claps=[], hat_step=1, hat=0.12,
               rev=(4.0, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.4, crash_bars=(), rev_level=2.0)
    cfg.update(p or {})
    return image(72, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 9章ステージ4のボス（山のような大亀）の試作：島のような亀が眠る湖。甲羅にこもる・踏みつけ（山崩し）。章の基本の曲（山頂の巣へ・72・ゆっくり）から2秒で切り替わり、はっきり速いリズムへ ━━━━━━━━━━
@song('sketch_ch9_boss4_a')
def sketch_ch9_boss4_a(p=None):
    """A 山崩し：ヘの短調・120・4拍子・12小節。大地の太鼓が4拍すべてで踏みつけ（大亀の足音）、低い弦が8分で刻み、竜の角笛が旋律を。4小節目ごとに太鼓の連打から雷のような地響き（山崩し）。
    【進行と感情】i–i–♭VI–♭VII ／ i–i–iv–V ／ ♭VI–♭VII–i–V：山のような巨体が迫る圧。V は長調（C）
    【旋律】C5 を2回打ってから F5 へ。2回目は C6 まで上がり、最後は E5→G5（V の音）で頭へ
    【音色】暗いスーパーソウ・サイン波のキック。竜の角笛（旋律）・低い弦の合奏（8分の刻み）・大地の太鼓（4拍の踏みつけと連打）・雷（山崩し）"""
    prog = ['Fm', 'Fm', 'Db', 'Eb', 'Fm', 'Fm', 'Bbm', 'C', 'Db', 'Eb', 'Fm', 'C']
    mel = [(0, 'C5', 1), (1, 'C5', 1), (2, 'F5', 2), (4, 'Eb5', 1), (5, 'C5', 1), (6, 'Ab4', 2), (8, 'Db5', 2), (10, 'F5', 2), (12, 'G5', 2), (14, 'Eb5', 2),
           (16, 'F5', 1), (17, 'Ab5', 1), (18, 'C6', 2), (20, 'Bb5', 1), (21, 'Ab5', 1), (22, 'F5', 2), (24, 'Db5', 1), (25, 'F5', 1), (26, 'Bb5', 2), (28, 'G5', 2), (30, 'E5', 2),
           (32, 'F5', 1), (33, 'Ab5', 1), (34, 'C6', 2), (36, 'Bb5', 1), (37, 'G5', 1), (38, 'Eb5', 2), (40, 'F5', 2), (42, 'C5', 2), (44, 'E5', 2), (46, 'G5', 2)]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (1, 0.55), (2, 0.85), (3, 0.55)): m.add('orgd', st + q, p_giant_drum(v))   # 踏みつけ
        for i in range(8): m.add('org2', st + i * 0.5, v_low_strings(cf[(0, 0, 2, 0, 1, 0, 2, 0)[i]], 0.45 * m.beat, 0.5 if i % 2 == 0 else 0.36), pan=-0.15)
        if b % 4 == 3:
            for i, q in enumerate((2.5, 2.75, 3, 3.25, 3.5, 3.75)): m.add('orgd', st + q, p_giant_drum(0.3 + 0.08 * i))   # 連打
            m.add('fx', st + 4, p_thunder(0.5), pan=(-0.3, 0.3)[b // 4 % 2])   # 山崩し

    def double(m, q, f, l): m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.85))
    cfg = dict(padwave='saw', padcut=1600, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], kicks=[0, 2], claps=[], hat_step=0.5, hat=0.15,
               rev=(3.0, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.4, duck_pad=0.15, crash_bars=(), rev_level=1.6, bass=0.28)
    cfg.update(p or {})
    return image(120, 4, prog, mel, cfg, extra)


@song('sketch_ch9_boss4_b')
def sketch_ch9_boss4_b(p=None):
    """B 甲羅の鼓動：トの短調・速い6拍子（6/8 を2つで1小節・8分＝264）・12小節。甲羅にこもった大亀の、重い心臓のような太鼓（ドン・・ドド）。低い弦が8分で走り、竜の角笛が長い音から駆け下りる。2小節ごとに角笛の和音、4小節ごとに竜の息（甲羅の中の息）。
    【進行と感情】i–i–♭VI–♭VII ／ i–i–iv–V ／ ♭VI–♭VII–i–V：硬い甲羅と、その中で脈打つ巨大な命。V は長調（D）
    【旋律】「長（付点2分）・中・短」。D5→G5→A5 と上がり、C6 で頂点。最後は F♯5（導音）で頭へ
    【音色】暗いスーパーソウ・サイン波のキック。竜の角笛（旋律と和音）・低い弦の合奏（8分の走り）・大地の太鼓（鼓動）・竜の息"""
    prog = ['Gm', 'Gm', 'Eb', 'F', 'Gm', 'Gm', 'Cm', 'D', 'Eb', 'F', 'Gm', 'D']
    rows = [['D5', 'G5', 'A5'], ['Bb5', 'A5', 'G5'], ['G5', 'Eb5', 'Bb4'], ['C5', 'F5', 'A5'], ['Bb5', 'G5', 'D5'], ['G5', 'Bb5', 'C6'],
            ['C6', 'G5', 'Eb5'], ['D5', 'F#5', 'A5'], ['Bb5', 'G5', 'Eb5'], ['A5', 'C6', 'F5'], ['G5', 'D5', 'Bb4'], ['A4', 'D5', 'F#5']]
    mel = [n for b, row in enumerate(rows) for n in _grp(b, 12, row, (0, 6, 10), (6, 4, 2))]

    def extra(m, b, st, cf, cn):
        for h in (0, 6):
            for q, v in ((0, 1.0), (3, 0.5), (4, 0.8)): m.add('orgd', st + h + q, p_giant_drum(v * (1.0 if h == 0 else 0.85)))   # 鼓動
        for i in range(12): m.add('org2', st + i, v_low_strings(cf[(0, 1, 2, 1, 0, 2)[i % 6]], 0.9 * m.beat, 0.48 if i % 3 == 0 else 0.34), pan=-0.15)
        if b % 2 == 0:
            for j, f in enumerate(cf): m.add('org1', st, p_dragon_horn(f, 2.5 * m.beat, 0.5), pan=(-0.3, 0.0, 0.3)[j % 3])
        if b % 4 == 0: m.add('fx', st, p_dragon_breath(12 * m.beat, 0.4), pan=(-0.3, 0.3)[b // 4 % 2])

    def double(m, q, f, l): m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.85))
    cfg = dict(padwave='saw', padcut=1600, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 2.8, 1), (3, 1.8, 1), (6, 2.8, 1), (9, 1.8, 1)], kicks=[0, 6], claps=[], hat_step=1, hat=0.15,
               rev=(3.0, 6000), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.4, duck_pad=0.15, crash_bars=(), rev_level=1.6)
    cfg.update(p or {})
    return image(264, 12, prog, mel, cfg, extra)


@song('sketch_ch9_boss4_c')
def sketch_ch9_boss4_c(p=None):
    """C 島のような大亀：変ロの短調・5拍子（3＋2）・150・12小節。竜に仕える民の合唱（4声）が旋律を力強く歌い、竜の角笛が1オクターブ下で重ねる。キックと大地の太鼓が3＋2の頭で前へ押し、低い弦が短く打ち込む。湖に浮かぶ島そのものと戦う大きさ。
    【進行と感情】i–i–♭VI–♭VII ／ i–iv–V–V ／ ♭VI–♭VII–i–V：島のような巨体への畏れ。V は長調（F）
    【旋律】3＋2の「長・短・長」。F4→B♭4→D♭5 と上がり、B♭5 で頂点。最後は A5（導音）から頭へ
    【音色】暗いスーパーソウ・サイン波のキック・三角波のはじき。竜に仕える民の合唱（4声の旋律）・竜の角笛（1オクターブ下）・低い弦の合奏（打ち込み）・大地の太鼓"""
    prog = ['Bbm', 'Bbm', 'Gb', 'Ab', 'Bbm', 'Ebm', 'F', 'F', 'Gb', 'Ab', 'Bbm', 'F']
    rows = [['F4', 'Bb4', 'Db5'], ['C5', 'Bb4', 'F4'], ['Gb4', 'Bb4', 'Db5'], ['Eb5', 'C5', 'Ab4'], ['Bb4', 'Db5', 'F5'], ['Gb5', 'Eb5', 'Bb4'],
            ['A4', 'C5', 'F5'], ['Eb5', 'C5', 'A4'], ['Bb4', 'Db5', 'Gb5'], ['Ab5', 'Eb5', 'C5'], ['Db5', 'F5', 'Bb5'], ['A5', 'F5', 'C5']]
    mel = [n for b, row in enumerate(rows) for n in _grp(b, 5, row, (0, 2, 3), (2, 1, 2))]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (3, 0.8)): m.add('orgd', st + q, p_giant_drum(v))
        for q in (0, 3):
            for j, f in enumerate(cf): m.add('org2', st + q, v_low_strings(f, 0.6 * m.beat, 0.5), pan=(-0.3, 0.0, 0.3)[j % 3])

    def double(m, q, f, l):
        harm_choir(m, 'org1', q, f, chord(prog[int(q // 5)]), l * m.beat * 0.95, 1.4 if f < hz('C5') else 1.1 if f < hz('F5') else 0.85, 'a')
        m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.6), pan=-0.2)
    cfg = dict(padwave='saw', padcut=1600, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 1.4, 1), (1.5, 0.45, 1), (3, 0.9, 1), (4, 0.45, 1)], kicks=[0, 3], claps=[], hat_step=0.5, hat=0.15,
               rev=(3.0, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.4, duck_pad=0.15, arp=(0.5, [0, 1, 2, 1, 2], 4), pluck=0.3, crash_bars=(), rev_level=1.6)
    cfg.update(p or {})
    return image(150, 5, prog, mel, cfg, extra)


# ── 9章ステージ4のボス（山のような大亀）（2026-11-11 開発者が選んだ：案C 島のような大亀）──
T9_ROWS = [['F4', 'Bb4', 'Db5'], ['C5', 'Bb4', 'F4'], ['Gb4', 'Bb4', 'Db5'], ['Eb5', 'C5', 'Ab4'], ['Bb4', 'Db5', 'F5'], ['Gb5', 'Eb5', 'Bb4'],
           ['A4', 'C5', 'F5'], ['Eb5', 'C5', 'A4'], ['Bb4', 'Db5', 'Gb5'], ['Ab5', 'Eb5', 'C5'], ['Db5', 'F5', 'Bb5'], ['A5', 'F5', 'C5']]
T9_QUAKE = [['Db5', 'Gb5', 'Bb5'], ['Ab5', 'Gb5', 'Db5'], ['C5', 'Eb5', 'Ab5'], ['Bb5', 'Ab5', 'Eb5'], ['Eb5', 'Gb5', 'Bb5'], ['Bb5', 'Gb5', 'Eb5'], ['C5', 'F5', 'A5'], ['C6', 'A5', 'F5']]   # 山崩し
T9_END = [['Db5'], ['Eb5'], ['F5'], ['C5', 'A4']]   # 終わり：合唱が長く


@song('bgm_boss_ch9_s4')
def bgm_boss_ch9_s4(p=None):
    """島のような大亀（9章ステージ4のボス 山のような大亀）：変ロの短調・5拍子（3＋2）・150・28小節（約56秒）。湖に浮かぶ島そのものと戦う大きさ。竜に仕える民の合唱（4声）が旋律を力強く歌い、竜の角笛が1オクターブ下で重ねる。キックと大地の太鼓が3＋2の頭で前へ押し、低い弦が短く打ち込む。章の基本の曲（山頂の巣へ・72）から2秒で切り替わる。
    【進行と感情】
      前奏 1〜4     i–i–♭VI–V：角笛の和音の打ち込みとキック・太鼓
      主題 5〜16    i–i–♭VI–♭VII ／ i–iv–V–V ／ ♭VI–♭VII–i–V：島のような巨体への畏れ。合唱が旋律
      山崩し 17〜24 ♭VI–♭VI–♭VII–♭VII–iv–iv–V–V：踏みつけ。角笛と巨木の笛が旋律、合唱はハミング、太鼓が5拍すべてで。C6 で頂点
      終わり 25〜28 ♭VI–♭VII–V–V：合唱が1小節ずつ長くのばし、導音 A4 から頭へ
    【旋律】3＋2の「長・短・長」。F4→B♭4→D♭5 と上がり、B♭5 で頂点
    【音色】暗いスーパーソウ・サイン波のキック・三角波のはじき。竜に仕える民の合唱（4声）・竜の角笛・巨木の笛・低い弦の合奏（打ち込み）・大地の太鼓"""
    prog = ['Bbm', 'Bbm', 'Gb', 'F'] + ['Bbm', 'Bbm', 'Gb', 'Ab', 'Bbm', 'Ebm', 'F', 'F', 'Gb', 'Ab', 'Bbm', 'F'] + ['Gb', 'Gb', 'Ab', 'Ab', 'Ebm', 'Ebm', 'F', 'F'] + ['Gb', 'Ab', 'F', 'F']
    mel = [n for b, row in enumerate(T9_ROWS + T9_QUAKE + T9_END) for n in _c9_bar(b + 4, row)]

    def extra(m, b, st, cf, cn):
        quake = 16 <= b < 24
        for q, v in ((0, 1.0), (3, 0.8)) if not quake else ((0, 1.0), (1, 0.45), (2, 0.6), (3, 0.85), (4, 0.55)): m.add('orgd', st + q, p_giant_drum(v))
        for q in (0, 3):
            for j, f in enumerate(cf): m.add('org2', st + q, v_low_strings(f, 0.6 * m.beat, 0.5), pan=(-0.3, 0.0, 0.3)[j % 3])
        if b < 4:   # 前奏：角笛の和音の打ち込み
            for q, v, l in ((0, 1.0, 2.8), (3, 0.8, 1.8)):
                for j, f in enumerate(cf): m.add('org1', st + q, p_dragon_horn(f, l * m.beat, v), pan=(-0.3, 0.0, 0.3)[j % 3])
            for j, f in enumerate(cf): m.add('org2', st, v_low_strings(f * 2, 4.9 * m.beat, 0.6), pan=(-0.3, 0.0, 0.3)[j % 3])
        if quake and b % 2 == 0: harm_choir(m, 'org2', st, cf[2] * 2, cf, 9.6 * m.beat, 0.5, 'o')   # 合唱のハミング
        if b == 16: m.add('fx', st, p_thunder(0.45), pan=0.3)

    def double(m, q, f, l):
        if 80 <= q < 120:   # 山崩し：角笛と笛
            m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.75), pan=-0.2); m.add('org1', q, p_bass_flute(f / 2, l * m.beat * 0.95, 0.6), pan=0.25)
            return
        harm_choir(m, 'org1', q, f, chord(prog[int(q // 5)]), l * m.beat * 0.95, 1.4 if f < hz('C5') else 1.1 if f < hz('F5') else 0.85, 'a')
        m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.6), pan=-0.2)
    cfg = dict(padwave='saw', padcut=1600, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 1.4, 1), (1.5, 0.45, 1), (3, 0.9, 1), (4, 0.45, 1)], kicks=[0, 3], claps=[], hat_step=0.5, hat=0.15,
               rev=(3.0, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.4, duck_pad=0.15, arp=(0.5, [0, 1, 2, 1, 2], 4), pluck=0.3, crash_bars=(), rev_level=1.6)
    cfg.update(p or {})
    return image(150, 5, prog, mel, cfg, extra)


# ━━━━━━━━━━ 9章ステージ8のボス（嵐を呼ぶ大鷲）の試作：風の吹き荒れる断崖。風で武器を押し広げる・急降下（嵐）。雷を呼ぶ大鹿（96・ゆっくり7拍子）から2秒で切り替わり、はっきり速いリズムへ ━━━━━━━━━━
@song('sketch_ch9_boss8_a')
def sketch_ch9_boss8_a(p=None):
    """A 急降下：ホの短調・152・4拍子・12小節。竜の角笛が高い音から一気に駆け下りる（大鷲の急降下）。低い弦が16分で震え、キックと大地の太鼓が前のめりに。4小節ごとに風がふくらみ、後半の頭で雷。
    【進行と感情】i–i–♭VI–♭VII ／ i–i–iv–V ／ ♭VI–♭VII–i–V：空から襲いかかる速さ。V は長調（B）
    【旋律】B5→G5→E5→B4 と1拍で駆け下り、上がって戻る。C6 からも駆け下りる。最後は D♯5（導音）で頭へ
    【音色】暗いスーパーソウ・サイン波のキック。竜の角笛（駆け下りる旋律）・低い弦の合奏（16分の震え）・大地の太鼓・風・雷"""
    import make_bgm as OB
    prog = ['Em', 'Em', 'C', 'D', 'Em', 'Em', 'Am', 'B', 'C', 'D', 'Em', 'B']
    mel = [(0, 'B5', 1), (1, 'G5', 0.5), (1.5, 'E5', 0.5), (2, 'B4', 2), (4, 'E5', 1), (5, 'F#5', 1), (6, 'G5', 1), (7, 'A5', 1),
           (8, 'C6', 1), (9, 'G5', 0.5), (9.5, 'E5', 0.5), (10, 'C5', 2), (12, 'D5', 1), (13, 'F#5', 1), (14, 'A5', 2),
           (16, 'B5', 1), (17, 'G5', 0.5), (17.5, 'E5', 0.5), (18, 'B4', 2), (20, 'E5', 1), (21, 'G5', 1), (22, 'B5', 2),
           (24, 'C6', 1), (25, 'A5', 0.5), (25.5, 'E5', 0.5), (26, 'C5', 2), (28, 'D#5', 2), (30, 'F#5', 2),
           (32, 'G5', 1), (33, 'C6', 1), (34, 'G5', 1), (35, 'E5', 1), (36, 'A5', 1), (37, 'F#5', 1), (38, 'D5', 2), (40, 'E5', 1), (41, 'G5', 1), (42, 'B5', 2), (44, 'F#5', 2), (46, 'D#5', 2)]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (2, 0.8), (3.5, 0.5)): m.add('orgd', st + q, p_giant_drum(v))
        for i in range(16): m.add('org2', st + i * 0.25, v_low_strings(cf[0 if i % 2 == 0 else 2], 0.22 * m.beat, 0.42 if i % 4 == 0 else 0.3), pan=(-0.2, 0.2)[i % 2])   # 16分の震え
        if b % 4 == 0: m.add('fx', st, OB.wind(4 * 4 * 60 / 152, 0.12), pan=(-0.4, 0.4)[b // 4 % 2])
        if b == 8: m.add('fx', st, p_thunder(0.45), pan=-0.3)

    def double(m, q, f, l): m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.85))
    cfg = dict(padwave='saw', padcut=1600, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], kicks=[0, 2, 2.5], claps=[], hat_step=0.5, hat=0.15,
               rev=(3.0, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.4, duck_pad=0.15, crash_bars=(), rev_level=1.6, bass=0.28)
    cfg.update(p or {})
    return image(152, 4, prog, mel, cfg, extra)


@song('sketch_ch9_boss8_b')
def sketch_ch9_boss8_b(p=None):
    """B 嵐の翼：イの短調・速い6拍子（6/8 を2つで1小節・8分＝330）・12小節。大地の太鼓が羽ばたきのように「ドン・・ドン」と打ち、巨木の笛が8分の分散和音で風のように巻き、竜の角笛が半小節ずつ長く叫ぶ（大鷲の鳴き声）。
    【進行と感情】i–i–♭VI–♭VII ／ i–i–iv–V ／ ♭VI–♭VII–i–V：嵐を起こす巨大な翼。V は長調（E）
    【旋律】角笛は付点2分で E5→A5→C6 と上がって叫び、最後は G♯5（導音）にのばして頭へ
    【音色】暗いスーパーソウ・サイン波のキック。竜の角笛（叫び）・巨木の笛（8分の巻く風）・低い弦の合奏・大地の太鼓（羽ばたき）・風"""
    import make_bgm as OB
    prog = ['Am', 'Am', 'F', 'G', 'Am', 'Am', 'Dm', 'E', 'F', 'G', 'Am', 'E']
    rows = [['E5', 'A5'], ['C6', 'B5'], ['A5', 'F5'], ['G5', 'D5'], ['E5', 'C6'], ['B5', 'A5'], ['F5', 'A5'], ['G#5', 'B5'], ['C6', 'A5'], ['B5', 'G5'], ['A5', 'E5'], ['G#5']]
    mel = [n for b, row in enumerate(rows) for n in (_grp(b, 12, row, (0, 6), (6, 6)) if len(row) == 2 else _grp(b, 12, row, (0,), (12,)))]

    def extra(m, b, st, cf, cn):
        for h in (0, 6):
            for q, v in ((0, 1.0), (3, 0.6)): m.add('orgd', st + h + q, p_giant_drum(v * (1.0 if h == 0 else 0.85)))   # 羽ばたき
        for i in range(12): m.add('org1', st + i, p_bass_flute(cf[(0, 1, 2, 1)[i % 4]] * 2, 0.9 * m.beat, 0.5 if i % 3 == 0 else 0.38), pan=(0.35, -0.35)[i // 3 % 2])   # 巻く風
        for j, f in enumerate(cf): m.add('org2', st, v_low_strings(f, 11.8 * m.beat, 0.35), pan=(-0.3, 0.0, 0.3)[j % 3])
        if b % 4 == 0: m.add('fx', st, OB.wind(4 * 12 * 60 / 330, 0.12), pan=(-0.4, 0.4)[b // 4 % 2])

    def double(m, q, f, l): m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.85), pan=-0.1)
    cfg = dict(padwave='saw', padcut=1600, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 2.8, 1), (3, 2.8, 1), (6, 2.8, 1), (9, 2.8, 1)], kicks=[0, 6], claps=[], hat_step=1, hat=0.15,
               rev=(3.0, 6000), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.4, duck_pad=0.15, crash_bars=(), rev_level=1.6)
    cfg.update(p or {})
    return image(330, 12, prog, mel, cfg, extra)


@song('sketch_ch9_boss8_c')
def sketch_ch9_boss8_c(p=None):
    """C 風切り羽：ニの短調・9拍子（2＋2＋2＋3。8分＝300）・12小節。最後の3で「ため」て急降下する、つんのめる拍子。竜の角笛と巨木の笛が分散和音で上下に吹き抜け、低い弦が8分で走る。4小節ごとに雷。
    【進行と感情】i–i–♭VI–♭VII ／ i–i–iv–V ／ ♭VI–♭VII–i–V：風に押し戻されながら踏みとどまる。V は長調（A）
    【旋律】2＋2＋2＋3。A4→D5→F5→A5 と上がり、下りる。C6 で頂点、最後は C♯5（導音）で頭へ
    【音色】暗いスーパーソウ・サイン波のキック。竜の角笛と巨木の笛（旋律）・低い弦の合奏（8分の走り）・大地の太鼓（2＋2＋2＋3の頭）・雷・風"""
    import make_bgm as OB
    prog = ['Dm', 'Dm', 'Bb', 'C', 'Dm', 'Dm', 'Gm', 'A', 'Bb', 'C', 'Dm', 'A']
    rows = [['A4', 'D5', 'F5', 'A5'], ['G5', 'F5', 'D5', 'A4'], ['Bb4', 'D5', 'F5', 'Bb5'], ['A5', 'G5', 'E5', 'C5'], ['D5', 'F5', 'A5', 'C6'], ['A5', 'F5', 'D5', 'F5'],
            ['G5', 'Bb5', 'D5', 'G5'], ['A5', 'E5', 'C#5', 'E5'], ['F5', 'Bb5', 'D5', 'F5'], ['G5', 'C6', 'E5', 'G5'], ['A5', 'F5', 'D5', 'A4'], ['A4', 'C#5', 'E5', 'C#5']]
    mel = [n for b, row in enumerate(rows) for n in _grp(b, 9, row, (0, 2, 4, 6), (2, 2, 2, 3))]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (2, 0.5), (4, 0.6), (6, 0.9)): m.add('orgd', st + q, p_giant_drum(v))
        for i in range(9): m.add('org2', st + i, v_low_strings(cf[(0, 1, 2, 1, 0, 1, 2, 1, 2)[i]], 0.9 * m.beat, 0.48 if i in (0, 6) else 0.34), pan=-0.15)
        if b % 4 == 0: m.add('fx', st, p_thunder(0.45), pan=(-0.35, 0.35)[b // 4 % 2])
        if b == 2: m.add('fx', st, OB.wind(10 * 9 * 60 / 300, 0.1))

    def double(m, q, f, l):
        m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.75), pan=-0.2); m.add('org1', q, p_bass_flute(f / 2, l * m.beat * 0.95, 0.6), pan=0.25)
    cfg = dict(padwave='saw', padcut=1600, leadwave='saw', lead=0.0, bright=0.8, bass_pat=[(0, 1.8, 1), (2, 1.8, 1), (4, 1.8, 1), (6, 2.8, 1)], kicks=[0, 6], claps=[], hat_step=1, hat=0.15,
               rev=(3.0, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.4, duck_pad=0.15, crash_bars=(), rev_level=1.6)
    cfg.update(p or {})
    return image(300, 9, prog, mel, cfg, extra)


# ━━━━━━━━━━ 9章ステージ8のボス（嵐を呼ぶ大鷲）の試作・2回目（2026-11-11 開発者：「もう少し優雅に。道中曲の印象を超えない」）：5度ずつ巡る和音の進行と長7の和音、長くなめらかな旋律、弦の内声とはじきの流れ、後半で1音上へ転調して大きくする ━━━━━━━━━━
@song('sketch_ch9_boss8_d')
def sketch_ch9_boss8_d(p=None):
    """D 天空の円舞：ニの短調→ホの短調・3拍子（ワルツ）・132・16小節。嵐の上を大きな円を描いて舞う大鷲。はじきの分散和音がワルツで流れ、柔らかいシンセと竜の角笛が長い旋律を、弦の内声が和音の間をなめらかに動く。9小節目で1音上へ転調し、シンバル。
    【進行と感情】i–iv7–♭VII–♭IIImaj7–♭VImaj7–ii°7–V7–V7（5度ずつ巡る）→ 同じ進行をホの短調で、最後は A7 でニの短調へ戻る：優雅で、空の高みの王の気品
    【旋律】A5→F5、B♭5→A5 と大きく弧を描き、2回目は1音上で C6 まで。最後は E5→C♯5 で頭へ
    【音色】三角波の柔らかい主旋律・暗いスーパーソウ・三角波のはじき（ワルツの分散和音）・サイン波のキック。竜の角笛（旋律）・低い弦の合奏（内声と和音）・大地の太鼓（1拍目）・風"""
    import make_bgm as OB
    prog = ['Dm', 'Gm7', 'C', 'Fmaj7', 'Bbmaj7', 'Em7b5', 'A7', 'A7', 'Em', 'Am7', 'D', 'Gmaj7', 'Cmaj7', 'F#m7b5', 'B7', 'A7']
    mel = [(0, 'A5', 2), (2, 'F5', 1), (3, 'Bb5', 2), (5, 'A5', 1), (6, 'G5', 2), (8, 'E5', 1), (9, 'A5', 3), (12, 'F5', 1), (13, 'A5', 1), (14, 'C6', 1), (15, 'Bb5', 2), (17, 'G5', 1),
           (18, 'E5', 1), (19, 'G5', 1), (20, 'A5', 1), (21, 'E5', 2), (23, 'C#5', 1),
           (24, 'B5', 2), (26, 'G5', 1), (27, 'C6', 2), (29, 'B5', 1), (30, 'A5', 2), (32, 'F#5', 1), (33, 'B5', 3), (36, 'G5', 1), (37, 'B5', 1), (38, 'C6', 1), (39, 'C6', 2), (41, 'A5', 1),
           (42, 'F#5', 1), (43, 'A5', 1), (44, 'B5', 1), (45, 'E5', 2), (47, 'C#5', 1)]

    def extra(m, b, st, cf, cn):
        m.add('orgd', st, p_giant_drum(1.0 if b % 8 == 0 else 0.7))
        m.add('org2', st, v_low_strings(cf[1] * 2, 2.95 * m.beat, 0.45), pan=0.3)   # 内声（3度の音が和音ごとに動く）
        m.add('org2', st, v_low_strings(cf[0], 2.95 * m.beat, 0.4), pan=-0.2)
        if b % 8 == 0: m.add('fx', st, OB.wind(8 * 3 * 60 / 132, 0.08), pan=(-0.4, 0.4)[b // 8])

    def double(m, q, f, l): m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.7))
    cfg = dict(padwave='saw', padcut=1800, leadwave='tri', lead=0.2, bright=0.65, bass_pat=[(0, 2.8, 1)], kicks=[0], claps=[], hat_step=1, hat=0.1,
               rev=(3.5, 6000), double=double, org1=0.45, org2=0.45, orgd=0.45, pad=0.4, duck_pad=0.15, arp=(0.5, [0, 1, 2, 3, 2, 1], 4), pluck=0.35, crash_bars=(8,), rev_level=1.8)
    cfg.update(p or {})
    return image(132, 3, prog, mel, cfg, extra)


@song('sketch_ch9_boss8_e')
def sketch_ch9_boss8_e(p=None):
    """E 嵐の女王の舞：トの短調→イの短調・12/8（付点4分の4拍子・8分＝330）・16小節。大きな翼でゆったり羽ばたく流れ。はじきが8分で途切れず流れ、柔らかいシンセと巨木の笛が付点のなめらかな旋律を、竜の角笛が2小節ごとに和音でふくらむ。後半は1音上へ転調し、民の合唱のハミングが加わる。
    【進行と感情】i–♭VI–iv7–V ／ i–♭VImaj7–ii°7–V7 → 同じ進行をイの短調で（最後は D7 でトの短調へ戻る）：嵐を従える気高さ
    【旋律】付点4分の長い弧。D5→G5→A5→B♭5、後半は1音上で C6 まで。V7 の F♯5 から頭へ
    【音色】三角波の柔らかい主旋律・暗いスーパーソウ・三角波のはじき（流れる8分）・サイン波のキック。巨木の笛・竜の角笛（和音）・低い弦の合奏・大地の太鼓（羽ばたき）・民の合唱（後半）"""
    prog = ['Gm', 'Eb', 'Cm7', 'D', 'Gm', 'Ebmaj7', 'Am7b5', 'D7', 'Am', 'F', 'Dm7', 'E', 'Am', 'Fmaj7', 'Bm7b5', 'D7']
    rows = [[('D5', 6), ('G5', 3), ('A5', 3)], [('Bb5', 6), ('G5', 3), ('Eb5', 3)], [('Eb5', 6), ('G5', 3), ('Bb5', 3)], [('A5', 9), ('F#5', 3)],
            [('G5', 3), ('Bb5', 3), ('C6', 3), ('Bb5', 3)], [('G5', 6), ('Bb5', 3), ('D5', 3)], [('C5', 3), ('Eb5', 3), ('G5', 6)], [('F#5', 6), ('A5', 3), ('D5', 3)],
            [('E5', 6), ('A5', 3), ('B5', 3)], [('C6', 6), ('A5', 3), ('F5', 3)], [('F5', 6), ('A5', 3), ('C6', 3)], [('B5', 9), ('G#5', 3)],
            [('A5', 3), ('C6', 3), ('B5', 3), ('A5', 3)], [('A5', 6), ('C6', 3), ('E5', 3)], [('D5', 3), ('F5', 3), ('A5', 6)], [('F#5', 6), ('A5', 3), ('D5', 3)]]
    mel = []
    for b, row in enumerate(rows):
        q = b * 12
        for nn, l in row: mel.append((q, nn, l)); q += l

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (6, 0.6)): m.add('orgd', st + q, p_giant_drum(v))   # 羽ばたき
        m.add('org2', st, v_low_strings(cf[1] * 2, 11.8 * m.beat, 0.4), pan=0.3); m.add('org2', st, v_low_strings(cf[0], 11.8 * m.beat, 0.4), pan=-0.2)
        if b % 2 == 0:
            for j, f in enumerate(cf[:3]): m.add('org1', st, p_dragon_horn(f, 11 * m.beat, 0.3), pan=(-0.3, 0.0, 0.3)[j])
        if b >= 8 and b % 2 == 0: harm_choir(m, 'org2', st, cf[2] * 2, cf, 23 * m.beat, 0.45, 'o')

    def double(m, q, f, l): m.add('org1', q, p_bass_flute(f / 2, l * m.beat * 0.95, 0.75), pan=0.2)
    cfg = dict(padwave='saw', padcut=1800, leadwave='tri', lead=0.2, bright=0.65, bass_pat=[(0, 5.5, 1), (6, 5.5, 1)], kicks=[0, 6], claps=[], hat_step=3, hat=0.1,
               rev=(3.5, 6000), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.45, pad=0.4, duck_pad=0.15, arp=(1, [0, 1, 2, 3, 2, 1], 4), pluck=0.35, crash_bars=(8,), rev_level=1.8)
    cfg.update(p or {})
    return image(330, 12, prog, mel, cfg, extra)


@song('sketch_ch9_boss8_f')
def sketch_ch9_boss8_f(p=None):
    """F 天を統べる翼：ハの短調→ニの短調・138・4拍子（半分の速さの重さ）・16小節。旋律をノコギリ波のシンセ・竜の角笛・低い弦で3重に重ねて堂々と歌い、巨木の笛が対旋律、はじきが16分で流れる。キックと3拍目の手拍子で前へ。9小節目で1音上へ転調し、シンバル。
    【進行と感情】i–iv–♭VII–♭III–♭VImaj7–ii°7–V–V（5度ずつ巡る）→ 同じ進行をニの短調で、最後は G でハの短調へ戻る：空を統べる王の威厳と気品
    【旋律】G5→C6、A♭5→F5 と大きく、長く。2回目は1音上で D6 まで。V の D5→F5 から頭へ
    【音色】ノコギリ波の主旋律（明るさは抑える）・暗いスーパーソウ・三角波のはじき（16分）・サイン波のキックと手拍子。竜の角笛・低い弦の合奏（旋律の重ね）・巨木の笛（対旋律）・大地の太鼓"""
    prog = ['Cm', 'Fm', 'Bb', 'Eb', 'Abmaj7', 'Dm7b5', 'G', 'G', 'Dm', 'Gm', 'C', 'F', 'Bbmaj7', 'Em7b5', 'A', 'G']
    mel = [(0, 'G5', 3), (3, 'C6', 1), (4, 'Ab5', 2), (6, 'F5', 2), (8, 'F5', 3), (11, 'D5', 1), (12, 'G5', 4), (16, 'C6', 2), (18, 'G5', 1), (19, 'Ab5', 1), (20, 'F5', 3), (23, 'Ab5', 1),
           (24, 'D5', 2), (26, 'G5', 2), (28, 'F5', 4),
           (32, 'A5', 3), (35, 'D6', 1), (36, 'Bb5', 2), (38, 'G5', 2), (40, 'G5', 3), (43, 'E5', 1), (44, 'A5', 4), (48, 'D6', 2), (50, 'A5', 1), (51, 'Bb5', 1), (52, 'G5', 3), (55, 'Bb5', 1),
           (56, 'E5', 2), (58, 'A5', 2), (60, 'D5', 2), (62, 'F5', 2)]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (2.5, 0.5)): m.add('orgd', st + q, p_giant_drum(v))
        m.add('org1', st, p_bass_flute(cf[1] * 4, 1.9 * m.beat, 0.5), pan=0.35); m.add('org1', st + 2, p_bass_flute(cf[2] * 2, 1.9 * m.beat, 0.45), pan=0.35)   # 対旋律
        m.add('org2', st, v_low_strings(cf[1] * 2, 3.9 * m.beat, 0.3), pan=-0.3)

    def double(m, q, f, l):
        m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.7), pan=-0.15); m.add('org2', q, v_low_strings(f / 2, l * m.beat * 0.95, 0.55), pan=0.15)
    cfg = dict(padwave='saw', padcut=1800, leadwave='saw', lead=0.16, bright=0.65, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], kicks=[0, 2.5], claps=[2], clap=0.35, hat_step=0.5, hat=0.12,
               rev=(3.0, 6000), double=double, org1=0.45, org2=0.45, orgd=0.45, pad=0.4, duck_pad=0.15, arp=(0.25, [0, 1, 2, 1], 4), pluck=0.3, crash_bars=(8,), rev_level=1.6, bass=0.28)
    cfg.update(p or {})
    return image(138, 4, prog, mel, cfg, extra)


# ── 9章ステージ8のボス（嵐を呼ぶ大鷲）（2026-11-11 開発者：「D と F がすごくいい。尊大な優雅さが D、ボス戦らしさが F。うまく掛け合わせて」）──
E9_PROG = ['Dm', 'Gm7', 'C', 'Fmaj7', 'Bbmaj7', 'Em7b5', 'A7', 'A7', 'Em', 'Am7', 'D', 'Gmaj7', 'Cmaj7', 'F#m7b5', 'B7', 'A7']
E9_MEL = [(0, 'A5', 2), (2, 'F5', 1), (3, 'Bb5', 2), (5, 'A5', 1), (6, 'G5', 2), (8, 'E5', 1), (9, 'A5', 3), (12, 'F5', 1), (13, 'A5', 1), (14, 'C6', 1), (15, 'Bb5', 2), (17, 'G5', 1),
          (18, 'E5', 1), (19, 'G5', 1), (20, 'A5', 1), (21, 'E5', 2), (23, 'C#5', 1),
          (24, 'B5', 2), (26, 'G5', 1), (27, 'C6', 2), (29, 'B5', 1), (30, 'A5', 2), (32, 'F#5', 1), (33, 'B5', 3), (36, 'G5', 1), (37, 'B5', 1), (38, 'C6', 1), (39, 'C6', 2), (41, 'A5', 1),
          (42, 'F#5', 1), (43, 'A5', 1), (44, 'B5', 1), (45, 'E5', 2), (47, 'C#5', 1)]
E9_CODA = [(0, 'A5', 2), (2, 'D5', 1), (3, 'Bb5', 2), (5, 'G5', 1), (6, 'E5', 3), (9, 'C#5', 3)]


@song('bgm_boss_ch9_s8')
def bgm_boss_ch9_s8(p=None):
    """天空の円舞（9章ステージ8のボス 嵐を呼ぶ大鷲）：ニの短調↔ホの短調・3拍子（ワルツ）・132・40小節（約55秒）。案D「天空の円舞」の尊大な優雅さと、案F「天を統べる翼」のボス戦らしさを掛け合わせた。雷を呼ぶ大鹿（96・ゆっくり7拍子）から2秒で切り替わる。
    【進行と感情】i–iv7–♭VII–♭IIImaj7–♭VImaj7–ii°7–V7–V7（5度ずつ巡る）→ 同じ進行をホの短調で（最後は A7 でニの短調へ戻る）
      前奏 1〜4       i–i–♭VImaj7–V7：ワルツのはじきと角笛の和音
      優雅な舞 5〜20  柔らかいシンセと竜の角笛が大きな弧を描く。弦の内声、1拍目の太鼓（案D）
      天を統べる 21〜36 同じ旋律を、ノコギリ波のシンセ・角笛・低い弦の3重で堂々と。巨木の笛の対旋律、キック（1・2.5拍）と3拍目の手拍子、ベースの刻み（案F）
      終わり 37〜40   ♭VImaj7–ii°7–V7–V7：A5→B♭5→E5→C♯5 と降りて頭へ
    【音色】三角波の柔らかい主旋律・ノコギリ波の主旋律（後半）・暗いスーパーソウ・三角波のはじき・サイン波のキックと手拍子。竜の角笛・低い弦の合奏・巨木の笛・大地の太鼓・風"""
    import make_bgm as OB
    prog = ['Dm', 'Dm', 'Bbmaj7', 'A7'] + E9_PROG + E9_PROG + ['Bbmaj7', 'Em7b5', 'A7', 'A7']
    mel = [(12 + q, nn, l) for q, nn, l in E9_MEL] + [(60 + q, nn, l) for q, nn, l in E9_MEL] + [(108 + q, nn, l) for q, nn, l in E9_CODA]

    def extra(m, b, st, cf, cn):
        bold = 20 <= b < 36
        m.add('orgd', st, p_giant_drum(1.0 if b % 8 == 4 else 0.75))
        m.add('org2', st, v_low_strings(cf[1] * 2, 2.95 * m.beat, 0.4 if bold else 0.45), pan=0.3)   # 内声
        m.add('org2', st, v_low_strings(cf[0], 2.95 * m.beat, 0.4), pan=-0.2)
        if b < 4:   # 前奏：角笛の和音
            for j, f in enumerate(cf[:3]): m.add('org1', st, p_dragon_horn(f, 2.9 * m.beat, 0.9), pan=(-0.3, 0.0, 0.3)[j])
        if b in (4, 20): m.add('fx', st, OB.wind(8 * 3 * 60 / 132, 0.08), pan=(-0.4, 0.4)[b // 20])
        if bold:   # 案F の勢い
            m.kick('kick', st + 1.5, d_kick(0.8)); m.add('clap', st + 2, d_clap(1.0))
            m.add('orgd', st + 2, p_giant_drum(0.45))
            root = chord(cn, 2)[0]
            m.add('bass', st + 1, v_bass2(root, 0.45 * m.beat, 0.8, 'saw')); m.add('bass', st + 2, v_bass2(root, 0.45 * m.beat, 0.8, 'saw'))
            m.add('org1', st, p_bass_flute(cf[1] * 4, 1.4 * m.beat, 0.45), pan=0.35); m.add('org1', st + 1.5, p_bass_flute(cf[2] * 2, 1.4 * m.beat, 0.4), pan=0.35)   # 対旋律
            for i in range(6): m.add('pluck', st + 0.25 + i * 0.5, v_pluck(cf[(2, 1, 3, 2, 1, 0)[i] % len(cf)] * 4, 0.55, 0.65), pan=(0.45, -0.45)[i % 2])   # 16分の流れ

    def double(m, q, f, l):
        bold = 60 <= q < 108
        m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.65 if bold else 0.7), pan=-0.15 if bold else 0.0)
        if bold:   # 3重：ノコギリ波のシンセと低い弦
            m.add('lead', q, v_lead2(f, l * m.beat * 0.92, 0.4, 'saw', 0.65)); m.add('org2', q, v_low_strings(f / 2, l * m.beat * 0.95, 0.38), pan=0.15)
    cfg = dict(padwave='saw', padcut=1800, leadwave='tri', lead=0.2, bright=0.65, bass_pat=[(0, 2.8, 1)], kicks=[0], claps=[], clap=0.35, hat_step=1, hat=0.1,
               rev=(3.5, 6000), double=double, org1=0.45, org2=0.45, orgd=0.45, pad=0.4, duck_pad=0.15, arp=(0.5, [0, 1, 2, 3, 2, 1], 4), pluck=0.35, crash_bars=(4, 12, 20, 28), rev_level=1.8, bass=0.3)
    cfg.update(p or {})
    return image(132, 3, prog, mel, cfg, extra)


# ━━━━━━━━━━ 9章ステージ12のボス（ドラゴン）の試作：山の頂の巨大な巣。ドラゴン＋竜に仕える民が無限に湧く。竜の大息・竜の叡智。物語の転換点（倒れると人間の敵の黒い影が薄くなる）。大鷲で好評だった作り方（5度で巡る豊かな和音・旋律の3重・後半の転調）を引き継ぐ。山頂の巣へ（72・4拍子）から2秒で切り替わる ━━━━━━━━━━
def _rows12(rows):
    """12拍の小節ごとに（音, 長さ）を並べた旋律"""
    mel = []
    for b, row in enumerate(rows):
        q = b * 12
        for nn, l in row: mel.append((q, nn, l)); q += l
    return mel


def _choir_vel(f):
    return 1.4 if f < hz('C5') else 1.1 if f < hz('F5') else 0.8 if f < hz('A5') else 0.6   # 低い所は声が細いので大きく、高い所は小さく


@song('sketch_ch9_boss12_a')
def sketch_ch9_boss12_a(p=None):
    """A 竜の叡智：ロの短調→嬰ハの短調・100・4拍子（半分の速さの重さ）・16小節。竜に仕える民の合唱（4声）が旋律を歌い、竜の角笛とノコギリ波のシンセが重なる。ナポリの和音（♭II）が古い叡智の深さを出す。8小節ごとに竜の息、9小節目で1音上へ転調し、シンバル。
    【進行と感情】i–♭VI–iv7–V ／ i–♭VImaj7–♭II–V7 → 同じ進行を嬰ハの短調で（最後は F♯7 でロの短調へ戻る）：人に叡智を与えてきた古き竜の威厳
    【旋律】F♯5→B5 の4度で始まり、ゆっくり下りる。2回目は1音上で C♯6 まで。V7 の A♯4→C♯5→E5 から頭へ
    【音色】ノコギリ波の主旋律（明るさは抑える）・暗いスーパーソウ・三角波のはじき・サイン波のキック。竜に仕える民の合唱（4声の旋律）・竜の角笛・低い弦の合奏（内声）・大地の太鼓・竜の息"""
    prog = ['Bm', 'G', 'Em7', 'F#', 'Bm', 'Gmaj7', 'C', 'F#7', 'C#m', 'A', 'F#m7', 'G#', 'C#m', 'Amaj7', 'D', 'F#7']
    mel = [(0, 'F#5', 3), (3, 'B5', 1), (4, 'G5', 2), (6, 'F#5', 1), (7, 'E5', 1), (8, 'D5', 2), (10, 'G5', 2), (12, 'F#5', 3), (15, 'A#4', 1),
           (16, 'B4', 1), (17, 'D5', 1), (18, 'F#5', 2), (20, 'B5', 3), (23, 'A5', 1), (24, 'G5', 2), (26, 'E5', 1), (27, 'C5', 1), (28, 'A#4', 2), (30, 'C#5', 1), (31, 'E5', 1),
           (32, 'G#5', 3), (35, 'C#6', 1), (36, 'A5', 2), (38, 'G#5', 1), (39, 'F#5', 1), (40, 'E5', 2), (42, 'A5', 2), (44, 'G#5', 3), (47, 'C5', 1),
           (48, 'C#5', 1), (49, 'E5', 1), (50, 'G#5', 2), (52, 'C#6', 3), (55, 'B5', 1), (56, 'A5', 2), (58, 'F#5', 1), (59, 'D5', 1), (60, 'A#4', 2), (62, 'C#5', 1), (63, 'E5', 1)]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (2.5, 0.6)): m.add('orgd', st + q, p_giant_drum(v))
        m.add('org2', st, v_low_strings(cf[1] * 2, 3.9 * m.beat, 0.4), pan=0.3); m.add('org2', st, v_low_strings(cf[0], 3.9 * m.beat, 0.4), pan=-0.2)
        if b % 8 == 0: m.add('fx', st, p_dragon_breath(4 * m.beat, 0.5), pan=(-0.3, 0.3)[b // 8])

    def double(m, q, f, l):
        harm_choir(m, 'org1', q, f, chord(prog[int(q // 4)]), l * m.beat * 0.95, _choir_vel(f), 'a')
        m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.6), pan=-0.15)
    cfg = dict(padwave='saw', padcut=1800, leadwave='saw', lead=0.12, bright=0.65, bass_pat=[(0, 2.3, 1), (2.5, 1.3, 1)], kicks=[0, 2.5], claps=[], hat_step=0.5, hat=0.1,
               rev=(3.5, 6000), double=double, org1=0.45, org2=0.45, orgd=0.45, pad=0.4, duck_pad=0.15, arp=(0.5, [0, 1, 2, 3, 2, 1], 4), pluck=0.3, crash_bars=(8,), rev_level=1.8)
    cfg.update(p or {})
    return image(100, 4, prog, mel, cfg, extra)


@song('sketch_ch9_boss12_b')
def sketch_ch9_boss12_b(p=None):
    """B 竜の大息：ホの短調→嬰ヘの短調・150・4拍子・16小節。低い弦が8分で休まず刻み、旋律をノコギリ波のシンセ・竜の角笛・低い弦の3重で堂々と。民の合唱が2小節ごとに和音をハミングで支え、キックと3拍目の手拍子で攻める。8小節ごとに雷、転調の前に竜の大息。
    【進行と感情】i–♭VI–iv7–V ／ i–♭VImaj7–ii°7–V7 → 同じ進行を嬰ヘの短調で（最後は B7 でホの短調へ戻る）：無限に湧く民を従える竜との決戦
    【旋律】B5→G5→E5 と駆け下りて、長く上がる（大鷲の F の形）。2回目は1音上で D6 まで。V7 の D♯5→F♯5 から頭へ
    【音色】ノコギリ波の主旋律（明るさは抑える）・暗いスーパーソウ・三角波のはじき・サイン波のキックと手拍子。竜の角笛・低い弦の合奏（刻みと旋律の重ね）・民の合唱（ハミング）・大地の太鼓・雷・竜の息"""
    prog = ['Em', 'C', 'Am7', 'B', 'Em', 'Cmaj7', 'F#m7b5', 'B7', 'F#m', 'D', 'Bm7', 'C#', 'F#m', 'Dmaj7', 'G#m7b5', 'B7']
    mel = [(0, 'B5', 2), (2, 'G5', 1), (3, 'E5', 1), (4, 'G5', 3), (7, 'C6', 1), (8, 'B5', 2), (10, 'A5', 1), (11, 'E5', 1), (12, 'F#5', 2), (14, 'D#5', 2),
           (16, 'E5', 1), (17, 'G5', 1), (18, 'B5', 2), (20, 'C6', 3), (23, 'B5', 1), (24, 'A5', 2), (26, 'E5', 1), (27, 'C5', 1), (28, 'D#5', 2), (30, 'F#5', 2),
           (32, 'C#6', 2), (34, 'A5', 1), (35, 'F#5', 1), (36, 'A5', 3), (39, 'D6', 1), (40, 'C#6', 2), (42, 'B5', 1), (43, 'F#5', 1), (44, 'G#5', 2), (46, 'E#5', 2),
           (48, 'F#5', 1), (49, 'A5', 1), (50, 'C#6', 2), (52, 'D6', 3), (55, 'C#6', 1), (56, 'B5', 2), (58, 'F#5', 1), (59, 'D5', 1), (60, 'D#5', 2), (62, 'F#5', 2)]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (2, 0.6), (3.5, 0.45)): m.add('orgd', st + q, p_giant_drum(v))
        for i in range(8): m.add('org2', st + i * 0.5, v_low_strings(cf[0] * (2 if i % 4 == 3 else 1), 0.45 * m.beat, 0.45 if i % 2 == 0 else 0.32), pan=-0.2)   # 8分の刻み
        if b % 2 == 0: harm_choir(m, 'org2', st, cf[2] * 2, cf, 7.8 * m.beat, 0.45, 'o')
        if b % 8 == 0: m.add('fx', st, p_thunder(0.45), pan=(-0.3, 0.3)[b // 8])
        if b == 7: m.add('fx', st, p_dragon_breath(4 * m.beat, 0.55))

    def double(m, q, f, l):
        m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.65), pan=-0.15); m.add('org2', q, v_low_strings(f / 2, l * m.beat * 0.95, 0.4), pan=0.15)
    cfg = dict(padwave='saw', padcut=1800, leadwave='saw', lead=0.14, bright=0.65, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], kicks=[0, 2.5], claps=[2], clap=0.35, hat_step=0.5, hat=0.12,
               rev=(3.0, 6000), double=double, org1=0.45, org2=0.45, orgd=0.45, pad=0.4, duck_pad=0.15, arp=(0.25, [0, 1, 2, 1], 4), pluck=0.28, crash_bars=(8,), rev_level=1.6, bass=0.28)
    cfg.update(p or {})
    return image(150, 4, prog, mel, cfg, extra)


@song('sketch_ch9_boss12_c')
def sketch_ch9_boss12_c(p=None):
    """C 古き王の黄昏：ニの短調→ホの短調・12/8（付点4分の4拍子・8分＝300）・16小節。大地の太鼓が駆ける3連の足取り、はじきが8分で流れる。前半は竜の角笛と巨木の笛が付点の長い旋律を、9小節目で1音上へ転調すると民の合唱が4声で旋律を引き継ぐ。倒れれば世界が変わる、気高く悲しい最後の竜。
    【進行と感情】i–♭VI–iv7–V ／ i–♭VImaj7–ii°7–V7 → 同じ進行をホの短調で（最後は A7 でニの短調へ戻る）：古き王の気高さと、終わりの予感
    【旋律】A5→F5→D5 と下りる長い弧。2回目は1音上で、合唱が D6 まで。V7 の C♯5→E5→G5 から頭へ
    【音色】三角波の柔らかい主旋律・暗いスーパーソウ・三角波のはじき（流れる8分）・サイン波のキック。竜の角笛・巨木の笛（前半の旋律）・民の合唱（後半の旋律）・低い弦の合奏（内声）・大地の太鼓（3連の足取り）"""
    prog = ['Dm', 'Bb', 'Gm7', 'A', 'Dm', 'Bbmaj7', 'Em7b5', 'A7', 'Em', 'C', 'Am7', 'B', 'Em', 'Cmaj7', 'F#m7b5', 'A7']
    mel = _rows12([[('A5', 6), ('F5', 3), ('D5', 3)], [('Bb5', 6), ('A5', 3), ('F5', 3)], [('G5', 3), ('Bb5', 3), ('F5', 6)], [('E5', 9), ('C#5', 3)],
                   [('D5', 3), ('F5', 3), ('A5', 3), ('C6', 3)], [('A5', 6), ('F5', 3), ('D5', 3)], [('Bb5', 6), ('G5', 3), ('E5', 3)], [('C#5', 6), ('E5', 3), ('G5', 3)],
                   [('B5', 6), ('G5', 3), ('E5', 3)], [('C6', 6), ('B5', 3), ('G5', 3)], [('A5', 3), ('C6', 3), ('G5', 6)], [('F#5', 9), ('D#5', 3)],
                   [('E5', 3), ('G5', 3), ('B5', 3), ('D6', 3)], [('B5', 6), ('G5', 3), ('E5', 3)], [('C6', 6), ('A5', 3), ('F#5', 3)], [('C#5', 6), ('E5', 3), ('G5', 3)]])

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (2, 0.4), (3, 0.7), (6, 0.9), (8, 0.4), (9, 0.7)): m.add('orgd', st + q, p_giant_drum(v))   # 3連の足取り
        m.add('org2', st, v_low_strings(cf[1] * 2, 11.8 * m.beat, 0.4), pan=0.3); m.add('org2', st, v_low_strings(cf[0], 11.8 * m.beat, 0.4), pan=-0.2)

    def double(m, q, f, l):
        if q < 96:
            m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.7), pan=-0.15); m.add('org1', q, p_bass_flute(f / 2, l * m.beat * 0.95, 0.55), pan=0.25)
        else:
            harm_choir(m, 'org1', q, f, chord(prog[int(q // 12)]), l * m.beat * 0.95, _choir_vel(f), 'a'); m.add('org1', q, p_dragon_horn(f / 2, l * m.beat * 0.95, 0.5), pan=-0.15)
    cfg = dict(padwave='saw', padcut=1800, leadwave='tri', lead=0.2, bright=0.65, bass_pat=[(0, 5.5, 1), (6, 5.5, 1)], kicks=[0, 6], claps=[], hat_step=3, hat=0.1,
               rev=(3.5, 6000), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.45, pad=0.4, duck_pad=0.15, arp=(1, [0, 1, 2, 3, 2, 1], 4), pluck=0.35, crash_bars=(8,), rev_level=1.8)
    cfg.update(p or {})
    return image(300, 12, prog, mel, cfg, extra)


# ━━━━━━━━━━ 9章ステージ12のボス（ドラゴン）の試作・2回目（2026-11-11 開発者：「かつての大戦争を生き抜いた英雄らしい曲に。踏んだ場数の違いがわかる威圧感と、叡智としての畏れ多さ。全生物の王。楽器は増やしていい」）
# 増やした楽器（make_bgm）：ホルンの合奏・トロンボーン・トランペット・ティンパニ・軍の小太鼓・戦太鼓・トレモロの弦・銅鑼・男声の唱え。後半で1音上へ転調（大鷲で好評だった形）━━━━━━━━━━
def _brass_chord(m, st, cf, dur, vel=0.5):
    """低い金管の和音：トロンボーンが根音と5度、ホルンが3度"""
    import make_bgm as OB
    m.add('org2', st, OB.trombone(cf[0], dur, vel), pan=-0.25); m.add('org2', st, OB.trombone(cf[2], dur, vel * 0.8), pan=0.1)
    m.add('org2', st, OB.horns(cf[1] * 2, dur, vel * 0.8), pan=0.3)


@song('sketch_ch9_boss12_d')
def sketch_ch9_boss12_d(p=None):
    """D 全生物の王：ニの短調→ホの短調・88・4拍子・16小節。王の行進。ホルンとトロンボーンが「レ–ラ–レ」の5度・8度で上がる竜の動機を堂々と吹き、低い金管の和音が1・3拍で重く、ティンパニが根音と5度を打つ。4小節目ごとにトランペットのかつての戦の呼び声（3連）と小太鼓の連打。後半は1音上へ転調して、民の合唱が和音で加わる。
    【進行と感情】i–♭VI–♭III–♭VII ／ i–♭VI–iv–V → 同じ形をホの短調で（最後は A でニの短調へ戻る）：全ての生き物を従える王の歩み
    【旋律】D5–A4–D5–F5 の竜の動機（付点のはずみ）。A5・B♭5 まで上がり、2回目は1音上で C6 まで。V の C♯5→E5 から頭へ
    【音色】暗いスーパーソウ（下支え）・竜の角笛。増やした楽器：ホルンの合奏・トロンボーン（旋律と和音）・トランペット（戦の呼び声）・ティンパニ・軍の小太鼓・トレモロの弦・民の合唱・大地の太鼓"""
    import make_bgm as OB
    prog = ['Dm', 'Bb', 'F', 'C', 'Dm', 'Bb', 'Gm', 'A', 'Em', 'C', 'G', 'D', 'Em', 'C', 'Am', 'A']
    mel = [(0, 'D5', 1.5), (1.5, 'A4', 0.5), (2, 'D5', 1), (3, 'F5', 1), (4, 'F5', 1.5), (5.5, 'E5', 0.5), (6, 'D5', 2), (8, 'C5', 1), (9, 'F5', 1), (10, 'A5', 2), (12, 'G5', 3), (15, 'E5', 1),
           (16, 'D5', 1.5), (17.5, 'A4', 0.5), (18, 'D5', 1), (19, 'A5', 1), (20, 'Bb5', 2), (22, 'A5', 1), (23, 'G5', 1), (24, 'G5', 1.5), (25.5, 'F5', 0.5), (26, 'D5', 1), (27, 'Bb4', 1), (28, 'C#5', 2), (30, 'E5', 2),
           (32, 'E5', 1.5), (33.5, 'B4', 0.5), (34, 'E5', 1), (35, 'G5', 1), (36, 'G5', 1.5), (37.5, 'F#5', 0.5), (38, 'E5', 2), (40, 'D5', 1), (41, 'G5', 1), (42, 'B5', 2), (44, 'A5', 3), (47, 'F#5', 1),
           (48, 'E5', 1.5), (49.5, 'B4', 0.5), (50, 'E5', 1), (51, 'B5', 1), (52, 'C6', 2), (54, 'B5', 1), (55, 'A5', 1), (56, 'A5', 1.5), (57.5, 'G5', 0.5), (58, 'E5', 1), (59, 'C5', 1), (60, 'C#5', 2), (62, 'E5', 2)]

    def extra(m, b, st, cf, cn):
        for q in (0, 2): _brass_chord(m, st + q, cf, 1.8 * m.beat, 0.45 if q == 0 else 0.35)
        m.add('orgd', st, OB.timpani(cf[0], 0.6)); m.add('orgd', st + 2, OB.timpani(cf[2] / 2 if cf[2] > hz('A3') else cf[2], 0.45))
        m.add('orgd', st, p_giant_drum(0.6))
        for q in (1, 3): m.add('orgd', st + q, OB.snare(0.25), pan=0.15)
        for f in cf[:3]: m.add('fx', st, OB.tremolo(f * 2, 3.9 * m.beat, 0.3), pan=0.35)
        if b % 4 == 3:
            for i, q in enumerate((2, 2.333, 2.667, 3)): m.add('org1', st + q, OB.trumpet(cf[0] * 2 if i < 3 else cf[0] * 4 if cf[0] * 4 < hz('A5') else cf[0] * 2, 0.3 * m.beat if i < 3 else 0.9 * m.beat, 0.35), pan=0.4)   # 戦の呼び声
            m.add('orgd', st + 3, OB.snare(0.3, True), pan=0.15)
        if b >= 8 and b % 2 == 0: harm_choir(m, 'org2', st, cf[2] * 2, cf, 7.8 * m.beat, 0.5, 'a')

    def double(m, q, f, l):
        m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.6), pan=-0.1); m.add('org1', q, OB.trombone(f / 4, l * m.beat * 0.95, 0.4), pan=-0.2)
    cfg = dict(padwave='saw', padcut=1400, leadwave='saw', lead=0.0, bright=0.6, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 6000), double=double, org1=0.5, org2=0.45, orgd=0.5, pad=0.25, fx=0.4, crash_bars=(8,), rev_level=1.8)
    cfg.update(p or {})
    return image(88, 4, prog, mel, cfg, extra)


@song('sketch_ch9_boss12_e')
def sketch_ch9_boss12_e(p=None):
    """E 歴戦の覇者：ハの短調→ニの短調・128・4拍子・16小節。かつての大戦争の進軍。弦が8分で休まず刻む上を、トランペットとホルンが付点の戦の旋律を、低い金管が裏拍で重く打ち込む（2.5・3.5拍）。軍の小太鼓が16分の進軍の型、ティンパニが1拍目と2拍半。ナポリの和音（♭II）と、後半の1音上への転調。
    【進行と感情】i–♭VI–iv–V ／ i–♭VI–♭II–V → 同じ形をニの短調で（最後は G でハの短調へ戻る）：数えきれない戦を越えてきた者の、揺るがない圧
    【旋律】G4–G4–C5–E♭5–G5 の付点の戦の呼び声で始まり、C6 まで。2回目は1音上で D6 まで。V の B4→D5→F5→G5 から頭へ
    【音色】暗いスーパーソウ（下支え）。増やした楽器：トランペット・ホルンの合奏（旋律）・トロンボーン（裏拍の打ち込み）・軍の小太鼓（進軍）・ティンパニ・刻む弦・戦太鼓・男声の唱え（後半）"""
    import make_bgm as OB
    prog = ['Cm', 'Ab', 'Fm', 'G', 'Cm', 'Ab', 'Db', 'G', 'Dm', 'Bb', 'Gm', 'A', 'Dm', 'Bb', 'Eb', 'G']
    mel = [(0, 'G4', 0.75), (0.75, 'G4', 0.25), (1, 'C5', 1), (2, 'Eb5', 1), (3, 'G5', 1), (4, 'Ab5', 2), (6, 'G5', 1), (7, 'Eb5', 1), (8, 'F5', 0.75), (8.75, 'F5', 0.25), (9, 'Ab5', 1), (10, 'C6', 2),
           (12, 'B5', 2), (14, 'G5', 1), (15, 'D5', 1), (16, 'C5', 0.75), (16.75, 'C5', 0.25), (17, 'Eb5', 1), (18, 'G5', 1), (19, 'C6', 1), (20, 'C6', 2), (22, 'Ab5', 1), (23, 'Eb5', 1),
           (24, 'F5', 1), (25, 'Ab5', 1), (26, 'Db5', 2), (28, 'B4', 1), (29, 'D5', 1), (30, 'F5', 1), (31, 'G5', 1),
           (32, 'A4', 0.75), (32.75, 'A4', 0.25), (33, 'D5', 1), (34, 'F5', 1), (35, 'A5', 1), (36, 'Bb5', 2), (38, 'A5', 1), (39, 'F5', 1), (40, 'G5', 0.75), (40.75, 'G5', 0.25), (41, 'Bb5', 1), (42, 'D6', 2),
           (44, 'C#6', 2), (46, 'A5', 1), (47, 'E5', 1), (48, 'D5', 0.75), (48.75, 'D5', 0.25), (49, 'F5', 1), (50, 'A5', 1), (51, 'D6', 1), (52, 'D6', 2), (54, 'Bb5', 1), (55, 'F5', 1),
           (56, 'G5', 1), (57, 'Bb5', 1), (58, 'Eb5', 2), (60, 'B4', 1), (61, 'D5', 1), (62, 'F5', 1), (63, 'G5', 1)]

    def extra(m, b, st, cf, cn):
        for i in range(8): m.add('org2', st + i * 0.5, OB.cello(cf[(0, 0, 1, 0, 2, 0, 1, 2)[i]], 0.4 * m.beat, 0.4 if i % 2 == 0 else 0.3), pan=-0.3)   # 刻む弦
        for q in (2.5, 3.5): _brass_chord(m, st + q, cf, 0.45 * m.beat, 0.5)   # 裏拍の打ち込み
        m.add('orgd', st, OB.timpani(cf[0], 0.6)); m.add('orgd', st + 1.5, OB.timpani(cf[0], 0.4))
        m.add('orgd', st, OB.war_drum(0.5))
        for i, v in enumerate((0.3, 0.12, 0.15, 0.12, 0.3, 0.12, 0.2, 0.15, 0.3, 0.12, 0.15, 0.12, 0.3, 0.2, 0.25, 0.2)): m.add('orgd', st + i * 0.25, OB.snare(v), pan=0.15)   # 進軍の型
        if b >= 8 and b % 2 == 0: m.add('org2', st, OB.monk_chant(cf[0], 7.8 * m.beat, 0.35, 'o', 6, 0.2), pan=0.0)

    def double(m, q, f, l):
        m.add('org1', q, OB.trumpet(f / 2, l * m.beat * 0.95, 0.4), pan=0.15); m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.5), pan=-0.15)
    cfg = dict(padwave='saw', padcut=1400, leadwave='saw', lead=0.0, bright=0.6, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.8, 6000), double=double, org1=0.5, org2=0.45, orgd=0.5, pad=0.25, bass=0.25, crash_bars=(8,), rev_level=1.5)
    cfg.update(p or {})
    return image(128, 4, prog, mel, cfg, extra)


@song('sketch_ch9_boss12_f')
def sketch_ch9_boss12_f(p=None):
    """F 叡智の王座：ホの短調→嬰ヘの短調・72・4拍子・16小節。畏れ多い賛歌。民の合唱が4声で長い旋律を歌い、ホルンが1オクターブ下で重ね、トロンボーンが和音を厚く。男声の低い唱えが根音で唸り、8小節ごとに銅鑼、4小節目ごとにティンパニの連打が盛り上がる。後半は1音上へ転調し、戦太鼓と低い金管が拍ごとに打ち込んで威圧する。
    【進行と感情】i–♭VI–iv–♭II（ナポリ）／ i–iv–♭II–V → 同じ形を嬰ヘの短調で（最後は B でホの短調へ戻る）：言葉を失うほどの叡智と、その底にある力
    【旋律】B4→E5→G5 と長く上がる賛歌。C6 まで、2回目は1音上で D6 まで。V の D♯5 に長く留まって頭へ
    【音色】暗いスーパーソウ（下支え）。増やした楽器：民の合唱（4声の旋律）・ホルンの合奏・トロンボーン（和音と打ち込み）・男声の唱え・ティンパニ（連打）・戦太鼓（後半）・銅鑼・トレモロの弦"""
    import make_bgm as OB
    prog = ['Em', 'C', 'Am', 'F', 'Em', 'Am', 'F', 'B', 'F#m', 'D', 'Bm', 'G', 'F#m', 'Bm', 'G', 'B']
    mel = [(0, 'B4', 2), (2, 'E5', 2), (4, 'G5', 3), (7, 'E5', 1), (8, 'A5', 2), (10, 'C6', 2), (12, 'A5', 2), (14, 'F5', 2), (16, 'G5', 2), (18, 'B5', 2), (20, 'C6', 3), (23, 'A5', 1), (24, 'A5', 2), (26, 'F5', 2), (28, 'D#5', 4),
           (32, 'C#5', 2), (34, 'F#5', 2), (36, 'A5', 3), (39, 'F#5', 1), (40, 'B5', 2), (42, 'D6', 2), (44, 'B5', 2), (46, 'G5', 2), (48, 'A5', 2), (50, 'C#6', 2), (52, 'D6', 3), (55, 'B5', 1), (56, 'B5', 2), (58, 'G5', 2), (60, 'D#5', 4)]

    def extra(m, b, st, cf, cn):
        second = b >= 8
        _brass_chord(m, st, cf, 3.9 * m.beat, 0.35)
        m.add('org2', st, OB.monk_chant(cf[0], 3.9 * m.beat, 0.3, 'o', 6, 0.2))
        for f in cf[:3]: m.add('fx', st, OB.tremolo(f * 2, 3.9 * m.beat, 0.25), pan=0.35)
        if b % 8 == 0: m.add('orgd', st, OB.gong(0.6))
        m.add('orgd', st, OB.timpani(cf[0], 0.55))
        if b % 4 == 3:
            for i in range(8): m.add('orgd', st + 2 + i * 0.25, OB.timpani(cf[0], 0.2 + 0.05 * i))   # 連打
        if second:   # 威圧：拍ごとの打ち込み
            for q in (1, 2, 3): m.add('orgd', st + q, OB.war_drum(0.4 if q != 2 else 0.5))
            for q in (1.5, 3): _brass_chord(m, st + q, cf, 0.45 * m.beat, 0.4)

    def double(m, q, f, l):
        harm_choir(m, 'org1', q, f, chord(prog[int(q // 4)]), l * m.beat * 0.95, _choir_vel(f), 'a')
        m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.5), pan=-0.15)
    cfg = dict(padwave='saw', padcut=1400, leadwave='saw', lead=0.0, bright=0.6, bass_pat=[(0, 3.8, 1)], kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(4.0, 6000), double=double, org1=0.5, org2=0.45, orgd=0.5, pad=0.25, fx=0.4, crash_bars=(8,), rev_level=2.0)
    cfg.update(p or {})
    return image(72, 4, prog, mel, cfg, extra)


# ── 9章ステージ12のボス（ドラゴン）（2026-11-11 開発者：「F の合唱と E を合わせて。E メインの F の合唱」）──
G9_PROG = ['Cm', 'Ab', 'Fm', 'G', 'Cm', 'Ab', 'Db', 'G', 'Dm', 'Bb', 'Gm', 'A', 'Dm', 'Bb', 'Eb', 'G']
G9_MEL = [(0, 'G4', 0.75), (0.75, 'G4', 0.25), (1, 'C5', 1), (2, 'Eb5', 1), (3, 'G5', 1), (4, 'Ab5', 2), (6, 'G5', 1), (7, 'Eb5', 1), (8, 'F5', 0.75), (8.75, 'F5', 0.25), (9, 'Ab5', 1), (10, 'C6', 2),
          (12, 'B5', 2), (14, 'G5', 1), (15, 'D5', 1), (16, 'C5', 0.75), (16.75, 'C5', 0.25), (17, 'Eb5', 1), (18, 'G5', 1), (19, 'C6', 1), (20, 'C6', 2), (22, 'Ab5', 1), (23, 'Eb5', 1),
          (24, 'F5', 1), (25, 'Ab5', 1), (26, 'Db5', 2), (28, 'B4', 1), (29, 'D5', 1), (30, 'F5', 1), (31, 'G5', 1),
          (32, 'A4', 0.75), (32.75, 'A4', 0.25), (33, 'D5', 1), (34, 'F5', 1), (35, 'A5', 1), (36, 'Bb5', 2), (38, 'A5', 1), (39, 'F5', 1), (40, 'G5', 0.75), (40.75, 'G5', 0.25), (41, 'Bb5', 1), (42, 'D6', 2),
          (44, 'C#6', 2), (46, 'A5', 1), (47, 'E5', 1), (48, 'D5', 0.75), (48.75, 'D5', 0.25), (49, 'F5', 1), (50, 'A5', 1), (51, 'D6', 1), (52, 'D6', 2), (54, 'Bb5', 1), (55, 'F5', 1),
          (56, 'G5', 1), (57, 'Bb5', 1), (58, 'Eb5', 2), (60, 'B4', 1), (61, 'D5', 1), (62, 'F5', 1), (63, 'G5', 1)]
G9_HYMN = [(0, 'A4', 2), (2, 'D5', 2), (4, 'F5', 3), (7, 'D5', 1), (8, 'G5', 2), (10, 'Bb5', 2), (12, 'G5', 2), (14, 'Eb5', 2),
           (16, 'F5', 2), (18, 'A5', 2), (20, 'Bb5', 3), (23, 'G5', 1), (24, 'G5', 2), (26, 'Eb5', 2), (28, 'C#5', 4)]   # 賛歌（案F の旋律をニの短調で）
G9_END = [(0, 'F5', 2), (2, 'D5', 2), (4, 'Eb5', 2), (6, 'C5', 2), (8, 'D5', 1), (9, 'F5', 1), (10, 'G5', 2), (12, 'B4', 1), (13, 'D5', 1), (14, 'F5', 1), (15, 'G5', 1)]


@song('bgm_boss_ch9_s12')
def bgm_boss_ch9_s12(p=None):
    """歴戦の覇者（9章ステージ12のボス ドラゴン）：ハの短調→ニの短調・128・4拍子・32小節（約60秒）。かつての大戦争を生き抜いた英雄、全生物の王。案E「歴戦の覇者」の進軍を土台に、案F「叡智の王座」の民の合唱（4声）を乗せた。山頂の巣へ（72・4拍子）から2秒で切り替わる。
    【進行と感情】
      前奏 1〜4      i–i–♭VI–V：刻む弦・軍の小太鼓・ティンパニの上で、民の合唱が和音を長く。銅鑼
      進軍 5〜20     i–♭VI–iv–V ／ i–♭VI–♭II–V → 同じ形をニの短調で：トランペットとホルンの付点の戦の旋律、裏拍の低い金管。長い音は合唱も一緒に歌う
      賛歌 21〜28    i–♭VI–iv–♭II ／ i–iv–♭II–V（ニの短調）：進軍のリズムのまま、合唱が案F の賛歌を4声で。ホルンが1オクターブ下
      終わり 29〜32  ♭VII–♭VI–V–V（ハの短調へ戻る）：金管の呼び声から頭へ
    【旋律】G4–G4–C5–E♭5–G5 の付点の戦の呼び声。2回目は1音上で D6 まで
    【音色】暗いスーパーソウ（下支え）。トランペット・ホルンの合奏・トロンボーン・軍の小太鼓・ティンパニ・刻む弦・戦太鼓・銅鑼・男声の唱え・民の合唱（4声）"""
    import make_bgm as OB
    prog = ['Cm', 'Cm', 'Ab', 'G'] + G9_PROG + ['Dm', 'Bb', 'Gm', 'Eb', 'Dm', 'Gm', 'Eb', 'A'] + ['Bb', 'Ab', 'G', 'G']
    mel = [(16 + q, nn, l) for q, nn, l in G9_MEL] + [(80 + q, nn, l) for q, nn, l in G9_HYMN] + [(112 + q, nn, l) for q, nn, l in G9_END]

    def extra(m, b, st, cf, cn):
        hymn = 20 <= b < 28
        for i in range(8): m.add('org2', st + i * 0.5, OB.cello(cf[(0, 0, 1, 0, 2, 0, 1, 2)[i]], 0.4 * m.beat, 0.4 if i % 2 == 0 else 0.3), pan=-0.3)   # 刻む弦
        if b >= 4: 
            for q in (2.5, 3.5): _brass_chord(m, st + q, cf, 0.45 * m.beat, 0.4 if hymn else 0.5)   # 裏拍の打ち込み
        m.add('orgd', st, OB.timpani(cf[0], 0.6)); m.add('orgd', st + 1.5, OB.timpani(cf[0], 0.4))
        m.add('orgd', st, OB.war_drum(0.5))
        k = 0.7 if hymn else 1.0
        for i, v in enumerate((0.3, 0.12, 0.15, 0.12, 0.3, 0.12, 0.2, 0.15, 0.3, 0.12, 0.15, 0.12, 0.3, 0.2, 0.25, 0.2)): m.add('orgd', st + i * 0.25, OB.snare(v * k), pan=0.15)   # 進軍の型
        if b < 4:   # 前奏：合唱の和音
            harm_choir(m, 'org1', st, cf[2] * 2, cf, 3.9 * m.beat, 0.7, 'a')
            _brass_chord(m, st, cf, 3.8 * m.beat, 0.2)
        if b in (0, 20): m.add('orgd', st, OB.gong(0.6))
        if hymn or b >= 12 and b % 2 == 0: m.add('org2', st, OB.monk_chant(cf[0], (3.9 if hymn else 7.8) * m.beat, 0.35, 'o', 6, 0.2))

    def double(m, q, f, l):
        hymn = 80 <= q < 112
        if hymn:   # 賛歌：合唱が旋律、ホルンが1オクターブ下
            harm_choir(m, 'org1', q, f, chord(prog[int(q // 4)]), l * m.beat * 0.95, _choir_vel(f) * 0.55, 'a'); m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.45), pan=-0.15)
            return
        m.add('org1', q, OB.trumpet(f / 2, l * m.beat * 0.95, 0.4), pan=0.15); m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.5), pan=-0.15)
        if l >= 2 and q < 112: harm_choir(m, 'org1', q, f, chord(prog[int(q // 4)]), l * m.beat * 0.95, _choir_vel(f) * 0.75, 'a')   # 長い音は合唱も
    cfg = dict(padwave='saw', padcut=1400, leadwave='saw', lead=0.0, bright=0.6, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 6000), double=double, org1=0.5, org2=0.45, orgd=0.5, pad=0.25, bass=0.25, crash_bars=(4, 12, 20), rev_level=1.6)
    cfg.update(p or {})
    return image(128, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 10章（魔力の大陸・人工精霊）の楽器（2026-11-11）：戦争のために作られた種族。魔力そのものが血。太陽系・宇宙の星々。不思議で不気味、どこか神秘的。9章までの楽器（角笛・巨木の笛・大地の太鼓・低い弦・金管など）は使わない ━━━━━━━━━━
def p_star_bell(f, vel=1.0, dur=3.5):
    """星の鐘：FM の鐘。倍音が整数倍から少しずれて（3.5倍で揺らす）、人の楽器ではない冷たい光。長く尾を引く。
    （2026-11-11 開発者：「金の音だけ目立ちすぎる。一つだけ高いとかなり浮く」→ 揺らしを弱め、高い帯を切り、G5 より高い音は1オクターブずつ下げる）"""
    while f > hz('G5'): f /= 2
    n = int(dur * SR); t = np.arange(n) / SR
    idx = 1.3 * np.exp(-t / 0.3) + 0.15
    x = np.sin(2 * np.pi * f * t + idx * np.sin(2 * np.pi * f * 3.5 * t)) * np.exp(-t / (dur * 0.35))
    x += np.sin(2 * np.pi * f * 2.76 * t) * np.exp(-t / 0.4) * 0.06
    x = tame(lowpass(x, 2600, 0.7), 10)
    x[:256] *= np.linspace(0, 1, 256)
    return x * vel


def v_ether_voice(f, dur, vel=1.0, vowel='u'):
    """魔力の声：人工の合唱。人の声に似ているが、音程がゆっくり漂い、かすかに金属のように鳴る（リング変調）。言葉の無い「ウー」「オー」"""
    n = int((dur + 0.6) * SR); t = np.arange(n) / SR
    drift = 1 + 0.005 * np.sin(2 * np.pi * 0.23 * t + rng.uniform(0, 6.3))
    x = (saw(f * drift * 0.997, n) + saw(f * drift * 1.004, n)) / 2
    fm = {'u': ((250, 420), (600, 900)), 'o': ((380, 560), (750, 1050)), 'a': ((650, 900), (1050, 1350))}[vowel]
    y = bp(x, *fm[0]) * 1.0 + bp(x, *fm[1]) * 0.45
    y = y * (1 - 0.12 + 0.12 * np.sin(2 * np.pi * f * 1.5 * t))   # かすかな金属の鳴り
    y *= 1 + 0.08 * np.sin(2 * np.pi * 5.5 * t)
    y = tame(y, 6)
    return y / (np.abs(y).max() + 1e-9) * adsr(n, 0.6, 0.5, 0.9, 0.6, dur) * vel


def p_blood_pulse(vel=1.0, f=52):
    """血の脈：魔力の血が流れる鼓動。「ドク・ドクン」の2打。低い膨らみに、濡れたようにこもった音が重なる"""
    n = int(0.9 * SR); t = np.arange(n) / SR
    x = np.zeros(n)
    for d, a in ((0.0, 0.7), (0.17, 1.0)):
        k = int(d * SR); tt = t[:n - k]
        fb = f * (1 + 0.8 * np.exp(-tt / 0.03))
        x[k:] += np.sin(2 * np.pi * np.cumsum(fb) / SR) * np.exp(-tt / 0.16) * a
        x[k:] += lowpass(noise(n - k), 300 + 900 * np.exp(-tt / 0.04), 2.5) * np.exp(-tt / 0.06) * 0.25 * a   # 濡れた音
    x = hp(np.tanh(x * 1.4), 32, 2)
    return x / (np.abs(x).max() + 1e-9) * vel


def p_orbit(f, vel=1.0):
    """軌道の粒：ガラスのような短い粒。正弦波と三角波に少しだけ FM。軌道を回る小さな星（はじきより冷たい）"""
    n = int(0.9 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * f * t + 0.6 * np.exp(-t / 0.05) * np.sin(2 * np.pi * f * 2 * t)) + tri(f * 2.001, n) * 0.15 * np.exp(-t / 0.08)
    x *= np.exp(-t / 0.22)
    x[:32] *= np.linspace(0, 1, 32)
    return tame(lowpass(x, 3500, 0.7), 6) * vel


def v_theremin(f, dur, vel=1.0, slide=0.0):
    """星のテルミン：正弦波の歌。前の音から滑るように音程が移り（slide＝半音いくつ下から）、大きくゆっくり揺れる。宇宙の不気味な声"""
    n = int((dur + 0.3) * SR); t = np.arange(n) / SR
    g = f * 2 ** (slide / 12 * np.exp(-t / 0.08))
    vib = 1 + 0.011 * np.sin(2 * np.pi * 5.3 * t) * np.clip((t - 0.15) / 0.4, 0, 1)
    ph = 2 * np.pi * np.cumsum(g * vib) / SR
    x = np.sin(ph) + 0.12 * np.sin(2 * ph) + 0.05 * np.sin(3 * ph)
    return x * adsr(n, 0.08, 0.2, 0.92, 0.25, dur) * vel


def p_rev_swell(dur, vel=1.0):
    """逆回しの風：明るくなりながら膨らみ、ふっと消える（星が近づく）。次の小節の頭へつなぐ"""
    n = int(dur * SR); t = np.arange(n) / SR
    env = (t / dur) ** 2.5
    x = lowpass(noise(n), 300 + 2500 * env, 0.9) * env
    x = tame(x, 10)
    x[-64:] *= np.linspace(1, 0, 64)
    return x / (np.abs(x).max() + 1e-9) * vel


def p_tick(vel=1.0):
    """星の時計：小さな金属の「チッ」。乾いて短い（耳に刺さる帯は抑える）"""
    n = int(0.12 * SR); t = np.arange(n) / SR
    x = bp(noise(n), 900, 2600) * np.exp(-t / 0.012) + np.sin(2 * np.pi * 1900 * t) * np.exp(-t / 0.02) * 0.4
    return tame(x, 8) * vel


@song('sketch_ch10_instruments')
def sketch_ch10_instruments(p=None):
    """10章の楽器の紹介：ニの短調・84・4拍子・16小節。2小節ずつ、星の鐘 → 魔力の声 → 血の脈 → 軌道の粒（3つずつの粒が4拍子とずれて回る）→ 星のテルミン → 星の時計と逆回しの風、最後の4小節で全部が一緒に。
    和音は長3度ずつ離れた和音へ動く（Dm→B♭m→F♯m）：人の音楽の決まりから外れた、不思議な動き"""
    prog = ['Dm', 'Bbm', 'Dm', 'Bbm', 'Dm', 'F#m', 'Dm', 'F#m', 'Dm', 'Bbm', 'F#m', 'A', 'Dm', 'Bbm', 'F#m', 'A']
    mel = [(32, 'A5', 2), (34, 'F5', 1), (35, 'G#5', 1), (36, 'F5', 3), (39, 'D5', 1), (48, 'A5', 2), (50, 'Db6', 2), (52, 'Bb5', 2), (54, 'F5', 2), (56, 'C#6', 3), (59, 'A5', 1), (60, 'E5', 2), (62, 'C#5', 2)]

    def extra(m, b, st, cf, cn):
        allx = b >= 12
        if b < 2 or allx:
            for q, k in ((0, 0), (1.5, 2), (3, 1)): m.add('org2', st + q, p_star_bell(cf[k] * 2, 0.5), pan=(-0.4, 0.4, 0.0)[k % 3])
        if 2 <= b < 4 or allx: m.add('org2', st, v_ether_voice(cf[2] * 2, 3.9 * m.beat, 0.7, 'u'), pan=0.25); m.add('org2', st, v_ether_voice(cf[0] * 2, 3.9 * m.beat, 0.6, 'o'), pan=-0.25)
        if 4 <= b < 6 or b >= 6 and b != 8 and b != 9:
            for q in (0, 2): m.add('orgd', st + q, p_blood_pulse(0.9 if q == 0 else 0.7))
        if 6 <= b < 8 or allx:
            for i in range(10): m.add('pluck', st + i * 0.4, p_orbit((cf + [cf[0] * 2])[(0, 1, 2)[i % 3]] * 4, 0.5 if i % 3 == 0 else 0.35), pan=(-0.5, 0.5)[i % 2])   # 3つずつ（4拍子とずれる）
        if 10 <= b < 12 or allx:
            for i in range(8): m.add('orgd', st + i * 0.5, p_tick(0.8 if i % 2 else 0.5), pan=(0.4, -0.4)[i % 2])
            if b % 2 == 1: m.add('fx', st + 2, p_rev_swell(2 * m.beat, 0.4))

    def double(m, q, f, l): m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.5, slide=-2 if l >= 2 else 0))
    cfg = dict(padwave='sq', padcut=1200, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(0, 3.8, 1)], bass=0.2, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 5500), double=double, org1=0.4, org2=0.45, orgd=0.5, pad=0.2, pluck=0.4, crash_bars=(), rev_level=2.0, lead_dly=0.3)
    cfg.update(p or {})
    return image(84, 4, prog, mel, cfg, extra)


# ── 10章の舞台ごとの見本（音のイメージ。開発者の確認待ち）──
@song('sketch_ch10_forest')
def sketch_ch10_forest(p=None):
    """見本1 魔力の森（ステージ1・6・9 魔力の森の入口・星降る湿原・星の小道）：嬰ヘの短調・84・4拍子・8小節。長3度ずつ離れた和音を巡る（F♯m→Dm→B♭m）。軌道の粒が3つずつ回って4拍子とずれ、魔力の声が漂い、星のテルミンが滑る旋律。光る木と茸の、きれいで不気味な森"""
    prog = ['F#m', 'Dm', 'Bbm', 'F#m', 'D', 'Bbm', 'C#', 'C#']
    mel = [(0, 'C#5', 2), (2, 'F#5', 1), (3, 'A5', 1), (4, 'A5', 2), (6, 'F5', 2), (8, 'F5', 1), (9, 'Db6', 1), (10, 'Bb5', 2), (12, 'A5', 3), (15, 'G#5', 1),
           (16, 'F#5', 2), (18, 'A5', 2), (20, 'Bb5', 2), (22, 'F5', 1), (23, 'Db5', 1), (24, 'E#5', 3), (27, 'G#5', 1), (28, 'C#5', 4)]

    def extra(m, b, st, cf, cn):
        for i in range(10): m.add('pluck', st + i * 0.4, p_orbit((cf + [cf[0] * 2])[i % 3] * 4, 0.5 if i % 3 == 0 else 0.33), pan=(-0.5, 0.5)[i % 2])
        m.add('org2', st, v_ether_voice(cf[2] * 2, 3.9 * m.beat, 0.6, 'u'), pan=0.25)
        if b % 2 == 0: m.add('org2', st + 2.5, p_star_bell(cf[1] * 2, 0.35), pan=-0.4)
        for q in (0, 2.5): m.add('orgd', st + q, p_blood_pulse(0.6 if q else 0.8))

    def double(m, q, f, l): m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.55, slide=-2 if l >= 2 else 0))
    cfg = dict(padwave='sq', padcut=1200, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(0, 3.8, 1)], bass=0.22, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 5500), double=double, org1=0.4, org2=0.45, orgd=0.45, pad=0.25, pluck=0.4, crash_bars=(), rev_level=2.0)
    cfg.update(p or {})
    return image(84, 4, prog, mel, cfg, extra)


@song('sketch_ch10_village')
def sketch_ch10_village(p=None):
    """見本2 朽ちた集落（ステージ2・5 朽ちた集落の外れ・集落の広場）：ニの短調・6拍子（8分＝168）・8小節。大戦の前の、人の住まなくなった集落。軌道の粒が少し音程の狂ったオルゴールのように回り、増三和音（B♭+）が不安を、魔力の声が低くハミング、星の時計が水のしたたり。テルミンが低く歌う"""
    prog = ['Dm', 'Bb+', 'Gm', 'A', 'Dm', 'Bb+', 'Eb', 'A']
    CHQ['+'] = (0, 4, 8)
    mel = [(0, 'A4', 3), (3, 'D5', 2), (5, 'F5', 1), (6, 'F#5', 3), (9, 'D5', 3), (12, 'Bb4', 3), (15, 'D5', 2), (17, 'G5', 1), (18, 'E5', 3), (21, 'C#5', 3),
           (24, 'F5', 3), (27, 'A5', 2), (29, 'F5', 1), (30, 'F#5', 3), (33, 'D5', 3), (36, 'Eb5', 3), (39, 'G5', 2), (41, 'Bb5', 1), (42, 'A5', 6)]

    def extra(m, b, st, cf, cn):
        for i in range(6): m.add('pluck', st + i, p_orbit(cf[(0, 1, 2, 1, 2, 1)[i]] * 4 * (1.006 if i % 2 else 0.996), 0.45 if i % 3 == 0 else 0.3), pan=(-0.4, 0.4)[i % 2])   # 少し狂ったオルゴール
        m.add('org2', st, v_ether_voice(cf[0] * 2, 5.9 * m.beat, 0.6, 'o'), pan=-0.2)
        for q in (1.5, 4.5): m.add('orgd', st + q, p_tick(0.4), pan=(0.3, -0.3)[int(q) % 2])
        m.add('orgd', st, p_blood_pulse(0.6))
        if b == 4: m.add('fx', st + 3, p_rev_swell(3 * m.beat, 0.35))

    def double(m, q, f, l): m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.55, slide=-1 if l >= 2 else 0))
    cfg = dict(padwave='sq', padcut=1100, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(0, 5.5, 1)], bass=0.2, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5000), dly_beats=3, double=double, org1=0.4, org2=0.45, orgd=0.45, pad=0.25, pluck=0.45, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(168, 6, prog, mel, cfg, extra)


@song('sketch_ch10_roots')
def sketch_ch10_roots(p=None):
    """見本3 根の洞・研究所（ステージ3・7・10 繭の洞・根の炉・古い研究所跡）：ハの短調・5拍子（3＋2・100）・8小節。魔力の根を流れる血。血の脈が3＋2で重く、ハの短調と増4度離れた嬰ヘの短調が入れ替わる（人に作られた歪み）。星の時計が機械のように刻み、魔力の声が低く唸る。星の鐘は精霊の繭"""
    prog = ['Cm', 'F#m', 'Cm', 'Ab', 'Cm', 'F#m', 'Db', 'G']
    mel = [(0, 'G5', 2), (2, 'Eb5', 1), (3, 'C5', 2), (5, 'C#5', 2), (7, 'F#5', 1), (8, 'A5', 2), (10, 'G5', 2), (12, 'Eb5', 1), (13, 'D5', 2), (15, 'Ab5', 2), (17, 'F5', 1), (18, 'C5', 2),
           (20, 'C5', 2), (22, 'Eb5', 1), (23, 'G5', 2), (25, 'A5', 2), (27, 'F#5', 1), (28, 'C#5', 2), (30, 'Db5', 2), (32, 'F5', 1), (33, 'Ab5', 2), (35, 'B4', 2), (37, 'D5', 1), (38, 'F5', 2)]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (3, 0.75)): m.add('orgd', st + q, p_blood_pulse(v))
        for i in range(10): m.add('orgd', st + i * 0.5, p_tick(0.5 if i in (0, 6) else 0.28), pan=(0.35, -0.35)[i % 2])
        m.add('org2', st, v_ether_voice(cf[0], 4.9 * m.beat, 0.7, 'o'), pan=0.0)
        if b % 2 == 0: m.add('org2', st + 3, p_star_bell(cf[2] * 2, 0.35), pan=0.4)

    def double(m, q, f, l): m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.5, slide=-3 if l >= 2 else 0))
    cfg = dict(padwave='sq', padcut=1000, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(0, 2.8, 1), (3, 1.8, 1)], bass=0.28, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.6, 5000), double=double, org1=0.4, org2=0.45, orgd=0.5, pad=0.25, crash_bars=(), rev_level=1.6)
    cfg.update(p or {})
    return image(100, 5, prog, mel, cfg, extra)


@song('sketch_ch10_shrine')
def sketch_ch10_shrine(p=None):
    """見本4 日の社（ステージ11〜12 日の社の参道・日の社）：ホの短調・ゆっくりの3拍子・66・8小節。古い太陽の社。魔力の声が5度で重なる祈りを、星の鐘が社の鐘のように。テルミンの旋律に、増4度（A♯）が混じる（リディアの響き＝太陽の光の不思議さ）"""
    prog = ['Em', 'C', 'Em', 'F#', 'Em', 'C', 'Am', 'B']
    mel = [(0, 'B4', 2), (2, 'E5', 1), (3, 'F#5', 2), (5, 'G5', 1), (6, 'A#5', 3), (9, 'G5', 2), (11, 'F#5', 1), (12, 'B5', 3), (15, 'A5', 2), (17, 'E5', 1), (18, 'C6', 3), (21, 'D#5', 3)]

    def extra(m, b, st, cf, cn):
        m.add('org2', st, v_ether_voice(cf[0] * 2, 2.9 * m.beat, 0.65, 'a'), pan=-0.25); m.add('org2', st, v_ether_voice(cf[0] * 3, 2.9 * m.beat, 0.45, 'u'), pan=0.25)   # 5度の祈り
        m.add('org2', st, p_star_bell(cf[0] * 2, 0.6 if b % 2 == 0 else 0.4, 5.0), pan=0.0)
        m.add('orgd', st, p_blood_pulse(0.7))

    def double(m, q, f, l): m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.55, slide=-2 if l >= 2 else 0))
    cfg = dict(padwave='sq', padcut=1200, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(0, 2.8, 1)], bass=0.2, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(4.5, 5500), double=double, org1=0.4, org2=0.45, orgd=0.45, pad=0.25, arp=(1, [0, 1, 2], 4), pluck=0.25, crash_bars=(), rev_level=2.2)
    cfg.update(p or {})
    return image(66, 3, prog, mel, cfg, extra)


@song('sketch_ch10_orbit')
def sketch_ch10_orbit(p=None):
    """見本5 天体の運行（戦いの基本の形・全部鳴らし）：イの短調（ハンガリーの短調のかけら：D♯）・120・4拍子・8小節。軌道が3つ・4つ・5つの粒で同時に回り（ずれては重なる太陽系）、血の脈とサイン波のキック、3拍目の手拍子。テルミンと星の鐘が旋律、魔力の声が和音、星の時計が16分。戦いの時の10章の形"""
    prog = ['Am', 'F', 'Dm', 'E', 'Am', 'F', 'B7', 'E']
    mel = [(0, 'E5', 1), (1, 'A5', 1), (2, 'C6', 1.5), (3.5, 'B5', 0.5), (4, 'A5', 2), (6, 'F5', 2), (8, 'D5', 1), (9, 'F5', 1), (10, 'A5', 1), (11, 'D#5', 1), (12, 'E5', 4),
           (16, 'E5', 1), (17, 'A5', 1), (18, 'C6', 1.5), (19.5, 'B5', 0.5), (20, 'A5', 2), (22, 'C6', 2), (24, 'D#6', 2), (26, 'B5', 2), (28, 'G#5', 4)]

    def extra(m, b, st, cf, cn):
        tones = cf + [cf[0] * 2, cf[1] * 2]
        for per, step, vel, pan in ((3, 0.5, 0.35, -0.5), (5, 0.25 * 1.6, 0.25, 0.5)):
            for i in range(int(4 / step)): m.add('pluck', st + i * step, p_orbit(tones[i % per] * (4 if per == 3 else 8), vel * (1.4 if i % per == 0 else 1)), pan=pan)
        for q in (0, 1.5): m.add('orgd', st + q, p_blood_pulse(0.7))
        for i in range(16): m.add('orgd', st + i * 0.25, p_tick(0.3 if i % 4 == 2 else 0.15), pan=(0.3, -0.3)[i % 2])
        m.add('org2', st, v_ether_voice(cf[1] * 2, 3.9 * m.beat, 0.5, 'o'), pan=0.25)
        if b % 4 == 3: m.add('fx', st + 2, p_rev_swell(2 * m.beat, 0.45))

    def double(m, q, f, l):
        m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.5, slide=-2 if l >= 2 else 0))
        if l >= 2: m.add('org2', q, p_star_bell(f / 2, 0.3), pan=0.3)
    cfg = dict(padwave='sq', padcut=1300, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.26, kicks=[0, 2.5], claps=[2], clap=0.35, hat_step=0, hat=0.0,
               rev=(3.0, 5500), double=double, org1=0.4, org2=0.45, orgd=0.45, pad=0.25, duck_pad=0.15, pluck=0.4, crash_bars=(4,), rev_level=1.8)
    cfg.update(p or {})
    return image(120, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 10章ステージ1・6・9（魔力の森の入口・星降る湿原・星の小道）の試作：魔力で巨大に育った光る木と茸の森、星が映る湿原（流星群を45秒しのぐ）、光る胞子が星のように舞う道 ━━━━━━━━━━
@song('sketch_ch10_forest_a')
def sketch_ch10_forest_a(p=None):
    """A 光る茸の森：嬰ヘの短調・84・4拍子・12小節。長3度ずつ離れた和音を巡り（F♯m→Dm→B♭m）、軌道の粒が3つずつ回って4拍子とずれる。魔力の声が漂い、星のテルミンが滑るように歌う。きれいで、どこか不気味な森。
    【進行と感情】i–♭VI(m)–iv♯(m)–i ／ VI–iv♯(m)–V–V ／ i–♭VI(m)–iv–V：人の決まりから外れた和音の巡り。V は長調（C♯）
    【旋律】C♯5→F♯5→A5 と上がり、D♭6（=C♯6）で光る。最後は E♯5（導音）から頭へ
    【音色】矩形波のパッド。10章の楽器：星のテルミン（旋律）・軌道の粒（3つずつ）・魔力の声・星の鐘（低く）・血の脈"""
    prog = ['F#m', 'Dm', 'Bbm', 'F#m', 'D', 'Bbm', 'C#', 'C#', 'F#m', 'Dm', 'Bm', 'C#']
    mel = [(0, 'C#5', 2), (2, 'F#5', 1), (3, 'A5', 1), (4, 'A5', 2), (6, 'F5', 2), (8, 'F5', 1), (9, 'Db6', 1), (10, 'Bb5', 2), (12, 'A5', 3), (15, 'G#5', 1),
           (16, 'F#5', 2), (18, 'A5', 2), (20, 'Bb5', 2), (22, 'F5', 1), (23, 'Db5', 1), (24, 'E#5', 3), (27, 'G#5', 1), (28, 'C#5', 4),
           (32, 'A5', 2), (34, 'C#6', 2), (36, 'A5', 2), (38, 'F5', 2), (40, 'D5', 1), (41, 'F#5', 1), (42, 'B5', 2), (44, 'G#5', 2), (46, 'E#5', 2)]

    def extra(m, b, st, cf, cn):
        for i in range(10): m.add('pluck', st + i * 0.4, p_orbit((cf + [cf[0] * 2])[i % 3] * 4, 0.5 if i % 3 == 0 else 0.33), pan=(-0.5, 0.5)[i % 2])
        m.add('org2', st, v_ether_voice(cf[2] * 2, 3.9 * m.beat, 0.6, 'u'), pan=0.25)
        if b % 2 == 0: m.add('org2', st + 2.5, p_star_bell(cf[1] * 2, 0.35), pan=-0.4)
        for q in (0, 2.5): m.add('orgd', st + q, p_blood_pulse(0.6 if q else 0.8))

    def double(m, q, f, l): m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.55, slide=-2 if l >= 2 else 0))
    cfg = dict(padwave='sq', padcut=1200, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(0, 3.8, 1)], bass=0.22, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 5500), double=double, org1=0.4, org2=0.45, orgd=0.45, pad=0.25, pluck=0.4, crash_bars=(), rev_level=2.0)
    cfg.update(p or {})
    return image(84, 4, prog, mel, cfg, extra)


@song('sketch_ch10_forest_b')
def sketch_ch10_forest_b(p=None):
    """B 星降る湿原：トの短調・104・4拍子・12小節。ステージ6の「流星群を45秒しのげ」。小節の頭ごとに逆回しの風が膨らんで星が落ち、星の鐘（低く）が着地。テルミンが高い所から滑り落ちる旋律。軌道の粒が5つずつ速く回り、血の脈とキックが前へ押す。
    【進行と感情】i–vi♭(m)–iii(m)–i ／ ♭VI–iii(m)–V–V ／ i–vi♭(m)–iv–V：長3度ずつ下りる和音（Gm→E♭m→Bm）で、空が落ちてくる不安。V は長調（D）
    【旋律】B♭5→G5→D5 と滑り落ちる。C6 まで上がって、最後は F♯5（導音）にのばして頭へ
    【音色】矩形波のパッド・サイン波のキック。10章の楽器：星のテルミン（落ちる旋律）・逆回しの風（流星）・星の鐘・軌道の粒（5つずつ）・血の脈・星の時計"""
    prog = ['Gm', 'Ebm', 'Bm', 'Gm', 'Eb', 'Bm', 'D', 'D', 'Gm', 'Ebm', 'Cm', 'D']
    mel = [(0, 'Bb5', 2), (2, 'G5', 1), (3, 'D5', 1), (4, 'Bb5', 2), (6, 'Gb5', 1), (7, 'Eb5', 1), (8, 'B5', 2), (10, 'F#5', 1), (11, 'D5', 1), (12, 'G5', 3), (15, 'A5', 1),
           (16, 'Bb5', 2), (18, 'G5', 1), (19, 'Eb5', 1), (20, 'F#5', 2), (22, 'B5', 2), (24, 'A5', 3), (27, 'F#5', 1), (28, 'C6', 2), (30, 'A5', 2),
           (32, 'Bb5', 1), (33, 'A5', 1), (34, 'G5', 2), (36, 'Gb5', 2), (38, 'Bb5', 2), (40, 'Eb5', 1), (41, 'G5', 1), (42, 'C6', 2), (44, 'F#5', 4)]

    def extra(m, b, st, cf, cn):
        m.add('fx', st - 1.5 if b else st, p_rev_swell(1.5 * m.beat, 0.35), pan=(-0.4, 0.4)[b % 2])   # 流星
        m.add('org2', st, p_star_bell(cf[0] * 2, 0.35), pan=(0.4, -0.4)[b % 2])
        for i in range(10): m.add('pluck', st + i * 0.4, p_orbit((cf + [cf[0] * 2, cf[1] * 2])[i % 5] * 4, 0.45 if i % 5 == 0 else 0.3), pan=(-0.5, 0.5)[i % 2])   # 5つずつ
        for q in (0, 1.5): m.add('orgd', st + q, p_blood_pulse(0.7))
        for i in range(8): m.add('orgd', st + i * 0.5, p_tick(0.35 if i % 2 else 0.2), pan=(0.35, -0.35)[i % 2])
        m.add('org2', st, v_ether_voice(cf[1] * 2, 3.9 * m.beat, 0.45, 'o'), pan=0.2)

    def double(m, q, f, l): m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.55, slide=3 if l >= 2 else 0))   # 上から滑り落ちる
    cfg = dict(padwave='sq', padcut=1200, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.24, kicks=[0, 2.5], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5500), double=double, org1=0.4, org2=0.45, orgd=0.45, pad=0.25, duck_pad=0.15, pluck=0.4, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(104, 4, prog, mel, cfg, extra)


@song('sketch_ch10_forest_c')
def sketch_ch10_forest_c(p=None):
    """C 胞子の小道：嬰ハの短調・6拍子（8分＝192）・12小節。光る胞子が星のように舞う道。魔力の声が言葉の無い旋律を歌い、星のテルミンが1オクターブ上でかすかに重なる。軌道の粒が4つずつ回って6拍子とずれる。夢の中のような、不気味な美しさ。
    【進行と感情】i–♭VI(m)–iv(m♭)–i ／ VI–♭VI(F)–V+（増三和音）–V ／ i–♭VI(m)–iv–V：長3度ずつ巡る和音と増三和音の揺らぎ。V は長調（G♯）
    【旋律】E5→G♯5 と上がって、ゆっくり下りる子守歌のような形。C6 まで上がり、最後は導音 B♯4（C5）で頭へ
    【音色】矩形波のパッド。10章の楽器：魔力の声（旋律）・星のテルミン（1オクターブ上でかすかに）・軌道の粒（4つずつ）・星の鐘・血の脈（遠く）"""
    prog = ['C#m', 'Am', 'Fm', 'C#m', 'A', 'F', 'G#aug', 'G#', 'C#m', 'Am', 'F#m', 'G#']
    mel = [(0, 'E5', 3), (3, 'G#5', 2), (5, 'F#5', 1), (6, 'E5', 3), (9, 'C5', 2), (11, 'A4', 1), (12, 'Ab4', 3), (15, 'C5', 2), (17, 'F5', 1), (18, 'E5', 6),
           (24, 'C#5', 3), (27, 'E5', 2), (29, 'A5', 1), (30, 'A5', 3), (33, 'F5', 2), (35, 'C5', 1), (36, 'C5', 3), (39, 'E5', 2), (41, 'G#5', 1), (42, 'G#5', 3), (45, 'D#5', 3),
           (48, 'E5', 3), (51, 'G#5', 2), (53, 'B5', 1), (54, 'C6', 3), (57, 'A5', 2), (59, 'E5', 1), (60, 'F#5', 3), (63, 'A5', 2), (65, 'C#5', 1), (66, 'D#5', 3), (69, 'C5', 3)]

    def extra(m, b, st, cf, cn):
        for i in range(6): m.add('pluck', st + i, p_orbit((cf + [cf[0] * 2])[i % 4] * 4, 0.45 if i % 4 == 0 else 0.3), pan=(-0.5, 0.5)[i % 2])   # 4つずつ（6拍子とずれる）
        if b % 2 == 0: m.add('org2', st, p_star_bell(cf[0] * 2, 0.35), pan=0.4)
        m.add('orgd', st, p_blood_pulse(0.55))

    def double(m, q, f, l):
        m.add('org1', q, v_ether_voice(f / 2, l * m.beat * 0.95, 0.75, 'u' if f < hz('E5') else 'o'), pan=-0.1)
        m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.25, slide=-1 if l >= 3 else 0), pan=0.25)
    cfg = dict(padwave='sq', padcut=1200, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(0, 5.5, 1)], bass=0.2, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 5500), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.45, pad=0.25, pluck=0.4, crash_bars=(), rev_level=2.0)
    cfg.update(p or {})
    return image(192, 6, prog, mel, cfg, extra)


# ── 10章ステージ1・6・9（魔力の森の入口・星降る湿原・星の小道）の戦闘（2026-11-11 開発者が選んだ：案C 胞子の小道）──
F10_PROG = ['C#m', 'Am', 'Fm', 'C#m', 'A', 'F', 'G#aug', 'G#', 'C#m', 'Am', 'F#m', 'G#']
F10_MEL = [(0, 'E5', 3), (3, 'G#5', 2), (5, 'F#5', 1), (6, 'E5', 3), (9, 'C5', 2), (11, 'A4', 1), (12, 'Ab4', 3), (15, 'C5', 2), (17, 'F5', 1), (18, 'E5', 6),
           (24, 'C#5', 3), (27, 'E5', 2), (29, 'A5', 1), (30, 'A5', 3), (33, 'F5', 2), (35, 'C5', 1), (36, 'C5', 3), (39, 'E5', 2), (41, 'G#5', 1), (42, 'G#5', 3), (45, 'D#5', 3),
           (48, 'E5', 3), (51, 'G#5', 2), (53, 'B5', 1), (54, 'C6', 3), (57, 'A5', 2), (59, 'E5', 1), (60, 'F#5', 3), (63, 'A5', 2), (65, 'C#5', 1), (66, 'D#5', 3), (69, 'C5', 3)]
F10_END = [(0, 'E5', 3), (3, 'C#5', 3), (6, 'F5', 3), (9, 'A5', 3), (12, 'C5', 6), (18, 'D#5', 3), (21, 'C5', 3)]


@song('bgm_battle_ch10_forest')
def bgm_battle_ch10_forest(p=None):
    """胞子の小道（10章ステージ1・6・9 魔力の森の入口・星降る湿原・星の小道）：嬰ハの短調・6拍子（8分＝192）・32小節（約60秒）。光る胞子が星のように舞う、魔力で育った森。軌道の粒が4つずつ回って6拍子とずれ、夢の中のような不気味な美しさ。
    【進行と感情】i–♭VI(m)–iv(m♭)–i ／ VI–♭VI(F)–V+（増三和音）–V ／ i–♭VI(m)–iv–V：長3度ずつ巡る和音と増三和音の揺らぎ。V は長調（G♯）
      前奏 1〜4     i–♭VI(m)–iv(m♭)–V：軌道の粒と、魔力の声の和音のハミング
      主題 5〜16    魔力の声が言葉の無い旋律を歌い、星のテルミンが1オクターブ上でかすかに
      主題2 17〜28  星のテルミンが旋律を受け持ち、魔力の声は和音に。粒が5つずつも回り、血の脈が増える
      終わり 29〜32 VI–♭VI–V+–V：長い音で漂い、導音 B♯4（C5）から頭へ
    【旋律】E5→G♯5 と上がって、ゆっくり下りる子守歌のような形。C6 まで
    【音色】矩形波のパッド。10章の楽器：魔力の声・星のテルミン・軌道の粒・星の鐘（低く）・血の脈・逆回しの風"""
    prog = ['C#m', 'Am', 'Fm', 'G#'] + F10_PROG + F10_PROG + ['A', 'F', 'G#aug', 'G#']
    mel = [(24 + q, nn, l) for q, nn, l in F10_MEL] + [(96 + q, nn, l) for q, nn, l in F10_MEL] + [(168 + q, nn, l) for q, nn, l in F10_END]

    def extra(m, b, st, cf, cn):
        second = 16 <= b < 28
        tones = cf + [cf[0] * 2]
        for i in range(6): m.add('pluck', st + i, p_orbit(tones[i % 4] * 4, 0.45 if i % 4 == 0 else 0.3), pan=(-0.5, 0.5)[i % 2])   # 4つずつ
        if second:
            for i in range(5): m.add('pluck', st + 0.5 + i * 1.2, p_orbit((tones + [cf[1] * 2])[i % 5] * 2, 0.3), pan=(0.3, -0.3)[i % 2])   # 5つずつ（低く）
        if b % 2 == 0: m.add('org2', st, p_star_bell(cf[0] * 2, 0.35), pan=0.4)
        m.add('orgd', st, p_blood_pulse(0.55))
        if second: m.add('orgd', st + 3, p_blood_pulse(0.4))
        if b < 4 or second or b >= 28: m.add('org2', st, v_ether_voice(cf[2] * 2 if cf[2] * 2 < hz('E5') else cf[2], 5.9 * m.beat, 0.45 if second else 1.0 if b < 4 else 0.6, 'o'), pan=-0.25)   # 和音のハミング
        if b in (3, 15, 27): m.add('fx', st + 3, p_rev_swell(3 * m.beat, 0.35))

    def double(m, q, f, l):
        second = 96 <= q < 168
        m.add('org1', q, v_ether_voice(f / 2, l * m.beat * 0.95, 0.45 if second else 0.75, 'u' if f < hz('E5') else 'o'), pan=-0.1)
        m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.32 if second else 0.25, slide=-1 if l >= 3 else 0), pan=0.25 if not second else 0.1)
    cfg = dict(padwave='sq', padcut=1200, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(0, 5.5, 1)], bass=0.2, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 5500), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.45, pad=0.25, pluck=0.4, crash_bars=(), rev_level=2.0)
    cfg.update(p or {})
    return image(192, 6, prog, mel, cfg, extra)


# ━━━━━━━━━━ 10章ステージ2・5（朽ちた集落の外れ・集落の広場）の試作：大戦の前の軽い集落を人工精霊が使っている。根に飲まれた小屋と崩れた柵、苔むした広場と古い井戸 ━━━━━━━━━━
@song('sketch_ch10_village_a')
def sketch_ch10_village_a(p=None):
    """A 根に飲まれた家：ニの短調・92・4拍子・12小節。少し音程の狂ったオルゴールのように軌道の粒が回り、増三和音（B♭+）が不安を、星の時計が水のしたたり。星のテルミンが低く歌い、魔力の声がハミング。人がいなくなった家に、別のものが住んでいる。
    【進行と感情】i–♭VI+–iv–V ／ i–♭VI+–♭II(E♭)–V ／ iv–♭II–♭VI+–V：増三和音とナポリの和音の、ねじれた懐かしさ。V は長調（A）
    【旋律】A4→D5→F5→F♯5（増三和音の音）と上がる。B♭5 まで、最後は C♯5→E5 で頭へ
    【音色】矩形波のパッド。10章の楽器：星のテルミン・軌道の粒（狂ったオルゴール）・魔力の声・星の時計（したたり）・血の脈・星の鐘（低く）"""
    prog = ['Dm', 'Bbaug', 'Gm', 'A', 'Dm', 'Bbaug', 'Eb', 'A', 'Gm', 'Eb', 'Bbaug', 'A']
    mel = [(0, 'A4', 2), (2, 'D5', 1), (3, 'F5', 1), (4, 'F#5', 3), (7, 'D5', 1), (8, 'Bb4', 2), (10, 'D5', 1), (11, 'G5', 1), (12, 'E5', 3), (15, 'C#5', 1),
           (16, 'F5', 2), (18, 'A5', 1), (19, 'F5', 1), (20, 'F#5', 3), (23, 'D5', 1), (24, 'Eb5', 2), (26, 'G5', 1), (27, 'Bb5', 1), (28, 'A5', 4),
           (32, 'Bb5', 2), (34, 'G5', 1), (35, 'D5', 1), (36, 'Eb5', 2), (38, 'G5', 2), (40, 'F#5', 2), (42, 'D5', 2), (44, 'C#5', 2), (46, 'E5', 2)]

    def extra(m, b, st, cf, cn):
        for i in range(8): m.add('pluck', st + i * 0.5, p_orbit(cf[(0, 1, 2, 1)[i % 4]] * 4 * (1.006 if i % 2 else 0.995), 0.45 if i % 4 == 0 else 0.3), pan=(-0.4, 0.4)[i % 2])   # 狂ったオルゴール
        m.add('org2', st, v_ether_voice(cf[0] * 2, 3.9 * m.beat, 0.55, 'o'), pan=-0.2)
        for q in (1.5, 3.25): m.add('orgd', st + q, p_tick(0.45), pan=(0.3, -0.3)[int(q) % 2])   # したたり
        m.add('orgd', st, p_blood_pulse(0.65))
        if b % 4 == 0: m.add('org2', st, p_star_bell(cf[0] * 2, 0.3), pan=0.4)

    def double(m, q, f, l): m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.55, slide=-1 if l >= 2 else 0))
    cfg = dict(padwave='sq', padcut=1100, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], bass=0.2, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5000), double=double, org1=0.4, org2=0.45, orgd=0.45, pad=0.25, pluck=0.45, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(92, 4, prog, mel, cfg, extra)


@song('sketch_ch10_village_b')
def sketch_ch10_village_b(p=None):
    """B 古い井戸の底：変ロの短調・3拍子・100・12小節。苔むした広場の古い井戸。星のテルミンが短く呼びかけると、1小節後に井戸の底から魔力の声が同じ形で返ってくる（こだま）。和音は長3度ずつ離れた和音（B♭m→G♭m→Dm）を2小節ずつ。
    【進行と感情】i–i–♭vi–♭vi ／ iii–iii–V–V ／ ♭VI–♭VI–V–V：深く暗い井戸と、そこに潜むもの
    【旋律】3つの音の呼びかけ（F5→D♭5→B♭4 と下りる、A4→D♭5→G♭5 と上がる…）。最後は C5→E5→A5（V の和音）で頭へ
    【音色】矩形波のパッド。10章の楽器：星のテルミン（呼びかけ）・魔力の声（井戸のこだま）・軌道の粒・星の鐘（低く）・血の脈"""
    prog = ['Bbm', 'Bbm', 'Gbm', 'Gbm', 'Dm', 'Dm', 'F', 'F', 'Gb', 'Gb', 'F', 'F']
    mel = [(0, 'F5', 1), (1, 'Db5', 1), (2, 'Bb4', 1), (6, 'A4', 1), (7, 'Db5', 1), (8, 'Gb5', 1), (12, 'A5', 1), (13, 'F5', 1), (14, 'D5', 1),
           (18, 'C5', 1), (19, 'F5', 1), (20, 'A5', 1), (24, 'Bb5', 1), (25, 'Gb5', 1), (26, 'Db5', 1), (30, 'C5', 1), (31, 'E5', 1), (32, 'A5', 1)]

    def extra(m, b, st, cf, cn):
        for i in range(6): m.add('pluck', st + i * 0.5, p_orbit((cf + [cf[0] * 2])[i % 4] * 4, 0.4 if i == 0 else 0.28), pan=(-0.4, 0.4)[i % 2])
        m.add('orgd', st, p_blood_pulse(0.7 if b % 2 == 0 else 0.5))
        if b % 2 == 0: m.add('org2', st, p_star_bell(cf[0] * 2, 0.3), pan=-0.4)
        m.add('org2', st, v_ether_voice(cf[0] * 2, 2.9 * m.beat, 0.35, 'u'), pan=0.2)

    def double(m, q, f, l):
        m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.6), pan=0.2)
        m.add('org1', q + 3, v_ether_voice(f / 2, l * m.beat * 1.2, 0.75, 'o'), pan=-0.35)   # 井戸のこだま
    cfg = dict(padwave='sq', padcut=1000, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(0, 2.8, 1)], bass=0.22, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(4.0, 4500), double=double, org1=0.45, org2=0.45, orgd=0.45, pad=0.25, pluck=0.4, crash_bars=(), rev_level=2.2)
    cfg.update(p or {})
    return image(100, 3, prog, mel, cfg, extra)


@song('sketch_ch10_village_c')
def sketch_ch10_village_c(p=None):
    """C 衛星の踊り：ホの短調（ハンガリーの短調：A♯・D♯）・116・4拍子・12小節。ステージ5の衛星の精霊。2つの軌道の粒が同じ形を少しずらして追いかけ合い（2つの衛星）、血の脈とキック、3拍目の手拍子で不気味に踊る。星のテルミンが増4度（A♯）を含む旋律。
    【進行と感情】i–♭VI–iv–V ／ i–♭VI–ii°7–V7 ／ ♭VI–♯iv°（A♯dim）–i–V：ハンガリーの短調の妖しさ。V は長調（B）
    【旋律】B4→E5→G5→A♯5→B5 と増4度を通って上がる。C6 まで、最後は D♯5（導音）で頭へ
    【音色】矩形波のパッド・サイン波のキックと手拍子。10章の楽器：星のテルミン・軌道の粒（2つの衛星）・血の脈・星の時計・魔力の声"""
    prog = ['Em', 'C', 'Am', 'B', 'Em', 'C', 'F#m7b5', 'B7', 'C', 'A#dim', 'Em', 'B']
    mel = [(0, 'B4', 1), (1, 'E5', 1), (2, 'G5', 1), (3, 'A#5', 1), (4, 'B5', 2), (6, 'G5', 1), (7, 'E5', 1), (8, 'A5', 1), (9, 'C6', 1), (10, 'B5', 1), (11, 'A5', 1), (12, 'F#5', 2), (14, 'D#5', 2),
           (16, 'E5', 1), (17, 'G5', 1), (18, 'B5', 1), (19, 'A#5', 1), (20, 'G5', 2), (22, 'E5', 2), (24, 'C5', 1), (25, 'E5', 1), (26, 'A5', 1), (27, 'F#5', 1), (28, 'D#5', 4),
           (32, 'E5', 1), (33, 'G5', 1), (34, 'C6', 2), (36, 'A#5', 1), (37, 'G5', 1), (38, 'E5', 1), (39, 'C#5', 1), (40, 'B4', 1), (41, 'E5', 1), (42, 'G5', 2), (44, 'F#5', 2), (46, 'D#5', 2)]

    def extra(m, b, st, cf, cn):
        for i in range(8):
            f = cf[(0, 1, 2, 1)[i % 4]] * 4
            m.add('pluck', st + i * 0.5, p_orbit(f, 0.42 if i % 4 == 0 else 0.3), pan=-0.5)
            m.add('pluck', st + i * 0.5 + 0.75, p_orbit(f * 1.5 if f * 1.5 < hz('E6') else f * 0.75, 0.25), pan=0.5)   # もう1つの衛星
        for q in (0, 1.5): m.add('orgd', st + q, p_blood_pulse(0.65))
        for i in range(8): m.add('orgd', st + i * 0.5, p_tick(0.3 if i % 2 else 0.15), pan=(0.3, -0.3)[i % 2])
        m.add('org2', st, v_ether_voice(cf[1] * 2, 3.9 * m.beat, 0.45, 'o'), pan=0.2)

    def double(m, q, f, l): m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.5, slide=-1 if l >= 2 else 0))
    cfg = dict(padwave='sq', padcut=1200, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.24, kicks=[0, 2.5], claps=[2], clap=0.3, hat_step=0, hat=0.0,
               rev=(2.8, 5500), double=double, org1=0.4, org2=0.45, orgd=0.45, pad=0.25, duck_pad=0.15, pluck=0.4, crash_bars=(), rev_level=1.6)
    cfg.update(p or {})
    return image(116, 4, prog, mel, cfg, extra)


# ── 10章ステージ2・5（朽ちた集落の外れ・集落の広場）の戦闘（2026-11-11 開発者が選んだ：案C 衛星の踊り）──
V10_PROG = ['Em', 'C', 'Am', 'B', 'Em', 'C', 'F#m7b5', 'B7', 'C', 'A#dim', 'Em', 'B']
V10_MEL = [(0, 'B4', 1), (1, 'E5', 1), (2, 'G5', 1), (3, 'A#5', 1), (4, 'B5', 2), (6, 'G5', 1), (7, 'E5', 1), (8, 'A5', 1), (9, 'C6', 1), (10, 'B5', 1), (11, 'A5', 1), (12, 'F#5', 2), (14, 'D#5', 2),
           (16, 'E5', 1), (17, 'G5', 1), (18, 'B5', 1), (19, 'A#5', 1), (20, 'G5', 2), (22, 'E5', 2), (24, 'C5', 1), (25, 'E5', 1), (26, 'A5', 1), (27, 'F#5', 1), (28, 'D#5', 4),
           (32, 'E5', 1), (33, 'G5', 1), (34, 'C6', 2), (36, 'A#5', 1), (37, 'G5', 1), (38, 'E5', 1), (39, 'C#5', 1), (40, 'B4', 1), (41, 'E5', 1), (42, 'G5', 2), (44, 'F#5', 2), (46, 'D#5', 2)]
V10_RING = [(0, 'C5', 2), (2, 'E5', 2), (4, 'A5', 3), (7, 'G5', 1), (8, 'G5', 2), (10, 'B5', 2), (12, 'E5', 4),
            (16, 'E5', 2), (18, 'G5', 2), (20, 'A#5', 2), (22, 'E5', 2), (24, 'F#5', 2), (26, 'D#5', 2), (28, 'B4', 4)]   # 広場の輪
V10_END = [(0, 'E5', 2), (2, 'G5', 2), (4, 'E5', 2), (6, 'C#5', 2), (8, 'D#5', 4), (12, 'F#5', 2), (14, 'D#5', 2)]


@song('bgm_battle_ch10_village')
def bgm_battle_ch10_village(p=None):
    """衛星の踊り（10章ステージ2・5 朽ちた集落の外れ・集落の広場）：ホの短調（ハンガリーの短調：A♯・D♯）・116・4拍子・28小節（約58秒）。大戦の前の集落を人工精霊が使っている。2つの軌道の粒が同じ形を少しずらして追いかけ合い（2つの衛星）、血の脈とキック、3拍目の手拍子で不気味に踊る。
    【進行と感情】
      前奏 1〜4     i–♭VI–iv–V：2つの衛星と血の脈。旋律はまだ無い
      主題 5〜16    i–♭VI–iv–V ／ i–♭VI–ii°7–V7 ／ ♭VI–♯iv°（A♯dim）–i–V：星のテルミンが増4度（A♯）を通って上がる
      広場の輪 17〜24 iv–iv–i–i–♭VI–♯iv°–V–V：魔力の声が新しい旋律を歌い、テルミンはかすかに。輪になって回るような長い音
      終わり 25〜28 ♭VI–♯iv°–V7–V：導音 D♯5 から頭へ
    【旋律】B4→E5→G5→A♯5→B5 と増4度を通って上がる。C6 まで
    【音色】矩形波のパッド・サイン波のキックと手拍子。10章の楽器：星のテルミン・魔力の声・軌道の粒（2つの衛星）・血の脈・星の時計・逆回しの風"""
    prog = ['Em', 'C', 'Am', 'B'] + V10_PROG + ['Am', 'Am', 'Em', 'Em', 'C', 'A#dim', 'B', 'B'] + ['C', 'A#dim', 'B7', 'B']
    mel = [(16 + q, nn, l) for q, nn, l in V10_MEL] + [(64 + q, nn, l) for q, nn, l in V10_RING] + [(96 + q, nn, l) for q, nn, l in V10_END]

    def extra(m, b, st, cf, cn):
        for i in range(8):
            f = cf[(0, 1, 2, 1)[i % 4]] * 4
            m.add('pluck', st + i * 0.5, p_orbit(f, 0.42 if i % 4 == 0 else 0.3), pan=-0.5)
            m.add('pluck', st + i * 0.5 + 0.75, p_orbit(f * 1.5 if f * 1.5 < hz('E6') else f * 0.75, 0.25), pan=0.5)   # もう1つの衛星
        for q in (0, 1.5): m.add('orgd', st + q, p_blood_pulse(0.65))
        for i in range(8): m.add('orgd', st + i * 0.5, p_tick(0.3 if i % 2 else 0.15), pan=(0.3, -0.3)[i % 2])
        m.add('org2', st, v_ether_voice(cf[1] * 2, 3.9 * m.beat, 1.2 if b < 4 else 0.45, 'o'), pan=0.2)
        if b in (3, 15, 23): m.add('fx', st + 2, p_rev_swell(2 * m.beat, 0.35))

    def double(m, q, f, l):
        if 64 <= q < 96:   # 広場の輪：魔力の声が旋律
            m.add('org1', q, v_ether_voice(f / 2, l * m.beat * 0.95, 1.05, 'u' if f < hz('E5') else 'o'), pan=-0.1); m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.22), pan=0.25)
        else: m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.5, slide=-1 if l >= 2 else 0))
    cfg = dict(padwave='sq', padcut=1200, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.24, kicks=[0, 2.5], claps=[2], clap=0.3, hat_step=0, hat=0.0,
               rev=(2.8, 5500), double=double, org1=0.4, org2=0.45, orgd=0.45, pad=0.25, duck_pad=0.15, pluck=0.4, crash_bars=(), rev_level=1.6)
    cfg.update(p or {})
    return image(116, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 10章ステージ3・7・10（繭の洞・根の炉・古い研究所跡）の試作：巨木の根の洞に精霊の繭（3つ壊す）、根に取り込まれた古い炉（暴走の研究員）、根に割られた研究所（魔力の根を3つ壊す）。人工精霊が人に作られた場所 ━━━━━━━━━━
@song('sketch_ch10_roots_a')
def sketch_ch10_roots_a(p=None):
    """A 繭の洞：ハの短調・5拍子（3＋2・100）・12小節。魔力の根を流れる血。血の脈が3＋2で重く、ハの短調と増4度離れた嬰ヘの短調が入れ替わる（人に作られた歪み）。星の時計が機械のように刻み、魔力の声が低く唸り、星の鐘（低く）が精霊の繭。
    【進行と感情】i–♯iv(m)–i–♭VI ／ i–♯iv(m)–♭II–V ／ ♭VI–♯iv(m)–i–V：増4度で揺れる不安定さ。V は長調（G）
    【旋律】G5→E♭5→C5 と下りて、C♯5→F♯5→A5（嬰ヘの短調）へずれる。C6 まで、最後は B5→G5→D5 で頭へ
    【音色】矩形波のパッド。10章の楽器：星のテルミン・血の脈（3＋2）・星の時計・魔力の声（低い唸り）・星の鐘（繭）"""
    prog = ['Cm', 'F#m', 'Cm', 'Ab', 'Cm', 'F#m', 'Db', 'G', 'Ab', 'F#m', 'Cm', 'G']
    mel = [(0, 'G5', 2), (2, 'Eb5', 1), (3, 'C5', 2), (5, 'C#5', 2), (7, 'F#5', 1), (8, 'A5', 2), (10, 'G5', 2), (12, 'Eb5', 1), (13, 'D5', 2), (15, 'Ab5', 2), (17, 'F5', 1), (18, 'C5', 2),
           (20, 'C5', 2), (22, 'Eb5', 1), (23, 'G5', 2), (25, 'A5', 2), (27, 'F#5', 1), (28, 'C#5', 2), (30, 'Db5', 2), (32, 'F5', 1), (33, 'Ab5', 2), (35, 'B4', 2), (37, 'D5', 1), (38, 'F5', 2),
           (40, 'C5', 2), (42, 'Eb5', 1), (43, 'Ab5', 2), (45, 'A5', 2), (47, 'F#5', 1), (48, 'C#5', 2), (50, 'Eb5', 2), (52, 'G5', 1), (53, 'C6', 2), (55, 'B5', 2), (57, 'G5', 1), (58, 'D5', 2)]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (3, 0.75)): m.add('orgd', st + q, p_blood_pulse(v))
        for i in range(10): m.add('orgd', st + i * 0.5, p_tick(0.5 if i in (0, 6) else 0.28), pan=(0.35, -0.35)[i % 2])
        m.add('org2', st, v_ether_voice(cf[0], 4.9 * m.beat, 0.7, 'o'), pan=0.0)
        if b % 2 == 0: m.add('org2', st + 3, p_star_bell(cf[2] * 2, 0.35), pan=0.4)

    def double(m, q, f, l): m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.5, slide=-3 if l >= 2 else 0))
    cfg = dict(padwave='sq', padcut=1000, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(0, 2.8, 1), (3, 1.8, 1)], bass=0.28, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.6, 5000), double=double, org1=0.4, org2=0.45, orgd=0.5, pad=0.25, crash_bars=(), rev_level=1.6)
    cfg.update(p or {})
    return image(100, 5, prog, mel, cfg, extra)


@song('sketch_ch10_roots_b')
def sketch_ch10_roots_b(p=None):
    """B 研究所の記録：イの短調・126・4拍子・12小節。戦争のために精霊を作った研究所の跡。軌道の粒が16分で機械のように正確に刻み、星の時計も16分。血の脈とキックが前へ。和音は長3度離れた和音（Am→Fm→C♯m）へ冷たく移る。星のテルミンが8分の旋律を冷たく。
    【進行と感情】i–iv(m♭)–i–iii♯(m) ／ i–iv(m♭)–iv–V ／ ♭VI–iii♯(m)–ii°–V：作られた者の記憶。V は長調（E）
    【旋律】E5→A5→C6 の分散和音で上がって下りる、機械のような8分。最後は G♯5→E5（V）で頭へ
    【音色】矩形波のパッド・サイン波のキックと手拍子。10章の楽器：星のテルミン・軌道の粒（16分の機械）・星の時計（16分）・血の脈・魔力の声・逆回しの風"""
    prog = ['Am', 'Fm', 'Am', 'C#m', 'Am', 'Fm', 'Dm', 'E', 'F', 'C#m', 'Bdim', 'E']
    mel = [(0, 'E5', 0.5), (0.5, 'A5', 0.5), (1, 'C6', 1), (2, 'B5', 0.5), (2.5, 'A5', 0.5), (3, 'E5', 1), (4, 'F5', 0.5), (4.5, 'Ab5', 0.5), (5, 'C6', 1), (6, 'Ab5', 1), (7, 'F5', 1),
           (8, 'E5', 1), (9, 'A5', 1), (10, 'G#5', 2), (12, 'G#5', 1), (13, 'E5', 1), (14, 'C#5', 2), (16, 'A5', 0.5), (16.5, 'C6', 0.5), (17, 'B5', 1), (18, 'A5', 1), (19, 'E5', 1),
           (20, 'Ab5', 1), (21, 'F5', 1), (22, 'C5', 2), (24, 'D5', 1), (25, 'F5', 1), (26, 'A5', 1), (27, 'G#5', 1), (28, 'B5', 2), (30, 'G#5', 2),
           (32, 'A5', 1), (33, 'C6', 1), (34, 'A5', 1), (35, 'F5', 1), (36, 'G#5', 1), (37, 'E5', 1), (38, 'C#5', 2), (40, 'D5', 1), (41, 'F5', 1), (42, 'B5', 2), (44, 'G#5', 2), (46, 'E5', 2)]

    def extra(m, b, st, cf, cn):
        m.add('orgd', st, p_blood_pulse(0.7))
        for i in range(16): m.add('orgd', st + i * 0.25, p_tick(0.3 if i % 4 == 0 else 0.14), pan=(0.3, -0.3)[i % 2])
        m.add('org2', st, v_ether_voice(cf[2] * 2 if cf[2] * 2 < hz('E5') else cf[2], 3.9 * m.beat, 0.45, 'o'), pan=0.25)
        if b % 4 == 3: m.add('fx', st + 2, p_rev_swell(2 * m.beat, 0.35))

    def double(m, q, f, l): m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.45))
    cfg = dict(padwave='sq', padcut=1200, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.24, kicks=[0, 1.5, 2.5], claps=[2], clap=0.3, hat_step=0, hat=0.0,
               rev=(2.4, 5500), double=double, org1=0.4, org2=0.45, orgd=0.45, pad=0.25, duck_pad=0.15, arp=(0.25, [0, 1, 2, 1], 4), pluck=0.35, crash_bars=(), rev_level=1.5)
    cfg.update(p or {})
    return image(126, 4, prog, mel, cfg, extra)


@song('sketch_ch10_roots_c')
def sketch_ch10_roots_c(p=None):
    """C 根の炉：ヘの短調・重い3拍子・80・12小節。根に取り込まれた古い炉。血の脈が1拍ずつ重く打ち（炉の鼓動）、逆回しの風が毎小節ふいごのように膨らむ。魔力の声が低く唸り、星のテルミンが増4度の大きな跳躍で滑る。暴走する魔力。
    【進行と感情】i–♯iv(m)（Bm）–i–♭VI ／ i–♯iv(m)–♭II(G♭)–V ／ ♭VI–♯iv(m)–i–V：増4度離れた和音の重い揺れ。V は長調（C）
    【旋律】C5→F5、F♯5→D5 と増4度でずれる跳躍。C6 まで、最後は E5（導音）に長く留まって頭へ
    【音色】矩形波のパッド。10章の楽器：星のテルミン（大きな跳躍）・血の脈（炉の鼓動）・逆回しの風（ふいご）・魔力の声（低い唸り）・軌道の粒・星の鐘（低く）"""
    prog = ['Fm', 'Bm', 'Fm', 'Db', 'Fm', 'Bm', 'Gb', 'C', 'Db', 'Bm', 'Fm', 'C']
    mel = [(0, 'C5', 2), (2, 'F5', 1), (3, 'F#5', 2), (5, 'D5', 1), (6, 'Ab5', 3), (9, 'F5', 2), (11, 'Db5', 1), (12, 'C5', 1), (13, 'F5', 1), (14, 'Ab5', 1), (15, 'B5', 2), (17, 'F#5', 1),
           (18, 'Gb5', 2), (20, 'Bb5', 1), (21, 'E5', 3), (24, 'F5', 2), (26, 'Ab5', 1), (27, 'F#5', 2), (29, 'B5', 1), (30, 'C6', 2), (32, 'Ab5', 1), (33, 'E5', 3)]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (1, 0.5), (2, 0.65)): m.add('orgd', st + q, p_blood_pulse(v))   # 炉の鼓動
        m.add('fx', st + 1, p_rev_swell(2 * m.beat, 0.3), pan=(-0.3, 0.3)[b % 2])   # ふいご
        m.add('org2', st, v_ether_voice(cf[0], 2.9 * m.beat, 0.75, 'o'), pan=0.0)
        for i in range(3): m.add('pluck', st + i, p_orbit(cf[i] * 4, 0.35 if i == 0 else 0.25), pan=(-0.4, 0.0, 0.4)[i])
        if b % 4 == 0: m.add('org2', st, p_star_bell(cf[0] * 2, 0.3), pan=-0.4)

    def double(m, q, f, l): m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.55, slide=-6 if l >= 2 else -2))
    cfg = dict(padwave='sq', padcut=1000, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(0, 2.8, 1)], bass=0.28, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5000), double=double, org1=0.4, org2=0.45, orgd=0.5, pad=0.25, pluck=0.35, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(80, 3, prog, mel, cfg, extra)


# ── 10章ステージ3・7・10（繭の洞・根の炉・古い研究所跡）の戦闘（2026-11-11 開発者が選んだ：案B 研究所の記録）──
R10_PROG = ['Am', 'Fm', 'Am', 'C#m', 'Am', 'Fm', 'Dm', 'E', 'F', 'C#m', 'Bdim', 'E']
R10_MEL = [(0, 'E5', 0.5), (0.5, 'A5', 0.5), (1, 'C6', 1), (2, 'B5', 0.5), (2.5, 'A5', 0.5), (3, 'E5', 1), (4, 'F5', 0.5), (4.5, 'Ab5', 0.5), (5, 'C6', 1), (6, 'Ab5', 1), (7, 'F5', 1),
           (8, 'E5', 1), (9, 'A5', 1), (10, 'G#5', 2), (12, 'G#5', 1), (13, 'E5', 1), (14, 'C#5', 2), (16, 'A5', 0.5), (16.5, 'C6', 0.5), (17, 'B5', 1), (18, 'A5', 1), (19, 'E5', 1),
           (20, 'Ab5', 1), (21, 'F5', 1), (22, 'C5', 2), (24, 'D5', 1), (25, 'F5', 1), (26, 'A5', 1), (27, 'G#5', 1), (28, 'B5', 2), (30, 'G#5', 2),
           (32, 'A5', 1), (33, 'C6', 1), (34, 'A5', 1), (35, 'F5', 1), (36, 'G#5', 1), (37, 'E5', 1), (38, 'C#5', 2), (40, 'D5', 1), (41, 'F5', 1), (42, 'B5', 2), (44, 'G#5', 2), (46, 'E5', 2)]
R10_MEMORY = [(0, 'A5', 3), (3, 'C6', 1), (4, 'Ab5', 4), (8, 'E5', 2), (10, 'A5', 2), (12, 'G#5', 4), (16, 'F5', 2), (18, 'A5', 2), (20, 'D5', 2), (22, 'F5', 2), (24, 'G#5', 4), (28, 'B5', 2), (30, 'G#5', 2)]   # 記録の断片


@song('bgm_battle_ch10_roots')
def bgm_battle_ch10_roots(p=None):
    """研究所の記録（10章ステージ3・7・10 繭の洞・根の炉・古い研究所跡）：イの短調・126・4拍子・32小節（約61秒）。戦争のために精霊を作った研究所の跡と、根に飲まれたその周り。軌道の粒が16分で機械のように正確に刻み、星の時計も16分。血の脈とキックが前へ。和音は長3度離れた和音（Am→Fm→C♯m）へ冷たく移る。
    【進行と感情】
      前奏 1〜4      i–iv(m♭)–i–V：機械の刻みと血の脈、魔力の声。旋律はまだ無い
      主題 5〜16     i–iv(m♭)–i–iii♯(m) ／ i–iv(m♭)–iv–V ／ ♭VI–iii♯(m)–ii°–V：星のテルミンが8分の冷たい旋律
      記録の断片 17〜24 ♭VI–iv(m♭)–i–iii♯(m)–iv–ii°–V–V：魔力の声が長い旋律（作られた記憶）、テルミンはかすかに。時計が8分に減る
      主題の戻り 25〜32 主題の前半4小節と後半4小節を縮めて、V から頭へ
    【旋律】E5→A5→C6 の分散和音で上がって下りる、機械のような8分
    【音色】矩形波のパッド・サイン波のキックと手拍子。10章の楽器：星のテルミン・軌道の粒（16分の機械）・星の時計・血の脈・魔力の声・逆回しの風"""
    prog = ['Am', 'Fm', 'Am', 'E'] + R10_PROG + ['F', 'Fm', 'Am', 'C#m', 'Dm', 'Bdim', 'E', 'E'] + R10_PROG[:4] + R10_PROG[8:]
    mel = ([(16 + q, nn, l) for q, nn, l in R10_MEL] + [(64 + q, nn, l) for q, nn, l in R10_MEMORY]
           + [(96 + q, nn, l) for q, nn, l in R10_MEL if q < 16] + [(80 + q, nn, l) for q, nn, l in R10_MEL if q >= 32])

    def extra(m, b, st, cf, cn):
        mem = 16 <= b < 24
        m.add('orgd', st, p_blood_pulse(0.7))
        if mem: m.add('orgd', st + 2, p_blood_pulse(0.5))
        for i in range(8 if mem else 16): m.add('orgd', st + i * (0.5 if mem else 0.25), p_tick(0.3 if i % (2 if mem else 4) == 0 else 0.14), pan=(0.3, -0.3)[i % 2])
        m.add('org2', st, v_ether_voice(cf[2] * 2 if cf[2] * 2 < hz('E5') else cf[2], 3.9 * m.beat, 1.3 if b < 4 else 0.45, 'o'), pan=0.25)
        if b in (3, 15, 23, 31): m.add('fx', st + 2, p_rev_swell(2 * m.beat, 0.35))

    def double(m, q, f, l):
        if 64 <= q < 96:   # 記録の断片：魔力の声が旋律
            m.add('org1', q, v_ether_voice(f / 2, l * m.beat * 0.95, 1.0, 'u' if f < hz('E5') else 'o'), pan=-0.1); m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.2), pan=0.25)
        else: m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.45))
    cfg = dict(padwave='sq', padcut=1200, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.24, kicks=[0, 1.5, 2.5], claps=[2], clap=0.3, hat_step=0, hat=0.0,
               rev=(2.4, 5500), double=double, org1=0.4, org2=0.45, orgd=0.45, pad=0.25, duck_pad=0.15, arp=(0.25, [0, 1, 2, 1], 4), pluck=0.35, crash_bars=(), rev_level=1.5)
    cfg.update(p or {})
    return image(126, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 10章ステージ11（日の社の参道）の試作：苔の石段と倒れた灯籠の参道。精霊の精鋭。ボス（白陽・太陽）の前。
# 太陽の動機：5章ボス（月の教員）の月の動機「昇って満ち、降りて欠ける」を逆さにした「降りて、増4度（リディア）を通って昇り直す」（5–3–1–2–♯4–5）。兄弟のつながり ━━━━━━━━━━
@song('sketch_ch10_shrine_a')
def sketch_ch10_shrine_a(p=None):
    """A 参道の祈り：ホの短調・ゆっくりの3拍子・72・12小節。魔力の声が5度で重なる祈りを、星の鐘（低く）が社の鐘のように。星のテルミンが太陽の動機（B5–G5–E5–F♯5–A♯5–B5）から歌い出す。古い太陽の社の静けさ。
    【進行と感情】i–♭VI–i–II（F♯）／ i–♭VI–iv–V ／ ♭VI–II–i–V：II（長調）の明るさが、太陽の光の不思議さ。V は長調（B）
    【旋律】太陽の動機（降りて、A♯ を通って昇り直す）。C6 まで、最後は D♯5（導音）に長く留まって頭へ
    【音色】矩形波のパッド・三角波のはじき。10章の楽器：星のテルミン・魔力の声（5度の祈り）・星の鐘・血の脈"""
    prog = ['Em', 'C', 'Em', 'F#', 'Em', 'C', 'Am', 'B', 'C', 'F#', 'Em', 'B']
    mel = [(0, 'B5', 1), (1, 'G5', 1), (2, 'E5', 1), (3, 'F#5', 1), (4, 'A#5', 1), (5, 'B5', 1), (6, 'G5', 3), (9, 'F#5', 2), (11, 'E5', 1),
           (12, 'B4', 2), (14, 'E5', 1), (15, 'F#5', 2), (17, 'G5', 1), (18, 'A5', 3), (21, 'D#5', 3),
           (24, 'E5', 1), (25, 'G5', 1), (26, 'C6', 1), (27, 'A#5', 2), (29, 'F#5', 1), (30, 'G5', 1), (31, 'B5', 2), (33, 'D#5', 3)]

    def extra(m, b, st, cf, cn):
        m.add('org2', st, v_ether_voice(cf[0] * 2, 2.9 * m.beat, 0.65, 'a'), pan=-0.25); m.add('org2', st, v_ether_voice(cf[0] * 3, 2.9 * m.beat, 0.45, 'u'), pan=0.25)   # 5度の祈り
        if b % 2 == 0: m.add('org2', st, p_star_bell(cf[0] * 2, 0.4, 5.0), pan=0.0)
        m.add('orgd', st, p_blood_pulse(0.7))

    def double(m, q, f, l): m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.55, slide=-2 if l >= 2 else 0))
    cfg = dict(padwave='sq', padcut=1200, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(0, 2.8, 1)], bass=0.2, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(4.5, 5500), double=double, org1=0.4, org2=0.45, orgd=0.45, pad=0.25, arp=(1, [0, 1, 2], 4), pluck=0.25, crash_bars=(), rev_level=2.2)
    cfg.update(p or {})
    return image(72, 3, prog, mel, cfg, extra)


@song('sketch_ch10_shrine_b')
def sketch_ch10_shrine_b(p=None):
    """B 精鋭の参道：ロの短調・132・4拍子・12小節。社を守る精霊の精鋭。血の脈とキック、3拍目の手拍子が前へ押し、軌道の粒が8分で4つずつ回る。魔力の声が5度で和音を、星のテルミンが太陽の動機（F♯5–D5–B4–C♯5–E♯5–F♯5）を繰り返して迫る。
    【進行と感情】i–♭VI–i–II（C♯）／ i–♭VI–iv–V ／ ♭VI–II–i–V：太陽の社へ近づく緊張。V は長調（F♯）
    【旋律】太陽の動機を2回（2回目は B5 まで昇る）。最後は A♯5→F♯5 で頭へ
    【音色】矩形波のパッド・サイン波のキックと手拍子。10章の楽器：星のテルミン・軌道の粒・魔力の声（5度）・血の脈・星の時計・星の鐘（低く）"""
    prog = ['Bm', 'G', 'Bm', 'C#', 'Bm', 'G', 'Em', 'F#', 'G', 'C#', 'Bm', 'F#']
    mel = [(0, 'F#5', 1), (1, 'D5', 1), (2, 'B4', 1), (3, 'C#5', 1), (4, 'E#5', 1), (5, 'F#5', 3), (8, 'F#5', 0.5), (8.5, 'G5', 0.5), (9, 'A5', 1), (10, 'B5', 2), (12, 'G#5', 2), (14, 'E#5', 2),
           (16, 'F#5', 1), (17, 'D5', 1), (18, 'B4', 1), (19, 'C#5', 1), (20, 'E#5', 1), (21, 'F#5', 1), (22, 'B5', 2), (24, 'G5', 1), (25, 'B5', 1), (26, 'E5', 2), (28, 'C#5', 2), (30, 'A#4', 2),
           (32, 'B4', 1), (33, 'D5', 1), (34, 'G5', 2), (36, 'G#5', 1), (37, 'E#5', 1), (38, 'C#5', 2), (40, 'D5', 1), (41, 'F#5', 1), (42, 'B5', 2), (44, 'A#5', 2), (46, 'F#5', 2)]

    def extra(m, b, st, cf, cn):
        for i in range(8): m.add('pluck', st + i * 0.5, p_orbit((cf + [cf[0] * 2])[i % 4] * 4, 0.42 if i % 4 == 0 else 0.3), pan=(-0.5, 0.5)[i % 2])
        m.add('orgd', st, p_blood_pulse(0.7))
        for i in range(8): m.add('orgd', st + i * 0.5, p_tick(0.28 if i % 2 else 0.14), pan=(0.3, -0.3)[i % 2])
        m.add('org2', st, v_ether_voice(cf[0] * 2, 3.9 * m.beat, 0.5, 'a'), pan=-0.25); m.add('org2', st, v_ether_voice(cf[0] * 3, 3.9 * m.beat, 0.35, 'u'), pan=0.25)
        if b % 2 == 0: m.add('org2', st, p_star_bell(cf[0] * 2, 0.3), pan=0.4)

    def double(m, q, f, l): m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.5, slide=-1 if l >= 2 else 0))
    cfg = dict(padwave='sq', padcut=1200, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.24, kicks=[0, 1.5, 2.5], claps=[2], clap=0.3, hat_step=0, hat=0.0,
               rev=(3.0, 5500), double=double, org1=0.4, org2=0.45, orgd=0.45, pad=0.25, duck_pad=0.15, pluck=0.4, crash_bars=(), rev_level=1.6)
    cfg.update(p or {})
    return image(132, 4, prog, mel, cfg, extra)


@song('sketch_ch10_shrine_c')
def sketch_ch10_shrine_c(p=None):
    """C 日へ昇る石段：ニの短調・7拍子（3＋2＋2・112）・12小節。苔の石段を一段ずつ昇る。和音の根が一音ずつ上がり（Dm→E♭→F→G→Am→B♭→C♯dim→A）、血の脈が3＋2＋2の頭で、魔力の声が5度で祈る。星のテルミンが太陽の動機の形で各段を歌う。
    【進行と感情】i–♭II–♭III–IV（G・長調）–v–♭VI–vii°–V ／ i–♭II–iv–V：一段ずつ昇る緊張と、上にある日の社
    【旋律】3＋2＋2の「長・短・短」。A4→D5→F5 から段ごとに上がり、B♭5 まで。最後は A5→E5→C♯5 で頭へ
    【音色】矩形波のパッド。10章の楽器：星のテルミン・魔力の声（5度）・血の脈（3＋2＋2）・軌道の粒・星の時計・星の鐘（低く）"""
    prog = ['Dm', 'Eb', 'F', 'G', 'Am', 'Bb', 'C#dim', 'A', 'Dm', 'Eb', 'Gm', 'A']
    rows = [['A4', 'D5', 'F5'], ['G5', 'Eb5', 'Bb4'], ['A4', 'C5', 'F5'], ['B4', 'D5', 'G5'], ['C5', 'E5', 'A5'], ['D5', 'F5', 'Bb5'],
            ['C#5', 'E5', 'G5'], ['A5', 'E5', 'C#5'], ['D5', 'F5', 'A5'], ['Bb5', 'G5', 'Eb5'], ['Bb4', 'D5', 'G5'], ['A5', 'E5', 'C#5']]
    mel = [n for b, row in enumerate(rows) for n in _grp(b, 7, row, (0, 3, 5), (3, 2, 2))]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 0.9), (3, 0.6), (5, 0.6)): m.add('orgd', st + q, p_blood_pulse(v))
        for i in range(7): m.add('pluck', st + i, p_orbit(cf[i % 3] * 4, 0.4 if i in (0, 3, 5) else 0.25), pan=(-0.5, 0.5)[i % 2])
        for i in range(7): m.add('orgd', st + i + 0.5, p_tick(0.2), pan=(0.3, -0.3)[i % 2])
        m.add('org2', st, v_ether_voice(cf[0] * 2, 6.9 * m.beat, 0.55, 'a'), pan=-0.25); m.add('org2', st, v_ether_voice(cf[0] * 3, 6.9 * m.beat, 0.4, 'u'), pan=0.25)
        if b % 4 == 0: m.add('org2', st, p_star_bell(cf[0] * 2, 0.35), pan=0.4)

    def double(m, q, f, l): m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.5, slide=-2 if l >= 3 else 0))
    cfg = dict(padwave='sq', padcut=1200, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(0, 2.8, 1), (3, 1.8, 1), (5, 1.8, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 5500), double=double, org1=0.4, org2=0.45, orgd=0.45, pad=0.25, pluck=0.35, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(112, 7, prog, mel, cfg, extra)


# ── 10章ステージ11（日の社の参道）の戦闘（2026-11-11 開発者が選んだ：案B 精鋭の参道）──
S10_PROG = ['Bm', 'G', 'Bm', 'C#', 'Bm', 'G', 'Em', 'F#', 'G', 'C#', 'Bm', 'F#']
S10_MEL = [(0, 'F#5', 1), (1, 'D5', 1), (2, 'B4', 1), (3, 'C#5', 1), (4, 'E#5', 1), (5, 'F#5', 3), (8, 'F#5', 0.5), (8.5, 'G5', 0.5), (9, 'A5', 1), (10, 'B5', 2), (12, 'G#5', 2), (14, 'E#5', 2),
           (16, 'F#5', 1), (17, 'D5', 1), (18, 'B4', 1), (19, 'C#5', 1), (20, 'E#5', 1), (21, 'F#5', 1), (22, 'B5', 2), (24, 'G5', 1), (25, 'B5', 1), (26, 'E5', 2), (28, 'C#5', 2), (30, 'A#4', 2),
           (32, 'B4', 1), (33, 'D5', 1), (34, 'G5', 2), (36, 'G#5', 1), (37, 'E#5', 1), (38, 'C#5', 2), (40, 'D5', 1), (41, 'F#5', 1), (42, 'B5', 2), (44, 'A#5', 2), (46, 'F#5', 2)]
S10_SUN = [(0, 'F#5', 2), (2, 'D5', 2), (4, 'B4', 2), (6, 'C#5', 2), (8, 'E#5', 2), (10, 'F#5', 6),
           (16, 'B5', 2), (18, 'G5', 2), (20, 'E5', 2), (22, 'F#5', 2), (24, 'A#5', 2), (26, 'B5', 6)]   # 太陽の気配（太陽の動機を倍の長さで）


@song('bgm_battle_ch10_shrine')
def bgm_battle_ch10_shrine(p=None):
    """精鋭の参道（10章ステージ11 日の社の参道）：ロの短調・132・4拍子・32小節（約58秒）。苔の石段と倒れた灯籠の参道を守る精霊の精鋭。血の脈とキック、3拍目の手拍子が前へ押し、軌道の粒が8分で4つずつ回る。星のテルミンが太陽の動機（5章の月の動機を逆さにした、降りて増4度を通って昇り直す形）を繰り返して迫る。
    【進行と感情】
      前奏 1〜4       i–♭VI–i–II（C♯）：粒と血の脈、魔力の声の5度。旋律はまだ無い
      主題 5〜16      i–♭VI–i–II ／ i–♭VI–iv–V ／ ♭VI–II–i–V：太陽の社へ近づく緊張。V は長調（F♯）
      太陽の気配 17〜24 i–i–II–V ／ iv–iv–V/V–V/iv（B）：魔力の声が太陽の動機を倍の長さで、ロとホの2回。社の上の大きな日（ボスの予告）
      主題の前半 25〜32 主題の1〜8小節。V（F♯）から頭へ
    【旋律】太陽の動機 F♯5–D5–B4–C♯5–E♯5–F♯5。B5 まで
    【音色】矩形波のパッド・サイン波のキックと手拍子。10章の楽器：星のテルミン・魔力の声（5度・太陽の動機）・軌道の粒・血の脈・星の時計・星の鐘（低く）・逆回しの風"""
    prog = ['Bm', 'G', 'Bm', 'F#'] + S10_PROG + ['Bm', 'Bm', 'C#', 'F#', 'Em', 'Em', 'F#', 'B'] + S10_PROG[:8]
    mel = [(16 + q, nn, l) for q, nn, l in S10_MEL] + [(64 + q, nn, l) for q, nn, l in S10_SUN] + [(96 + q, nn, l) for q, nn, l in S10_MEL if q < 32]

    def extra(m, b, st, cf, cn):
        sun = 16 <= b < 24
        for i in range(8): m.add('pluck', st + i * 0.5, p_orbit((cf + [cf[0] * 2])[i % 4] * 4, 0.42 if i % 4 == 0 else 0.3), pan=(-0.5, 0.5)[i % 2])
        m.add('orgd', st, p_blood_pulse(0.7))
        if sun: m.add('orgd', st + 2, p_blood_pulse(0.5))
        for i in range(8): m.add('orgd', st + i * 0.5, p_tick(0.28 if i % 2 else 0.14), pan=(0.3, -0.3)[i % 2])
        k = 1.5 if b < 4 else 0.6 if sun else 1.0
        m.add('org2', st, v_ether_voice(cf[0] * 2, 3.9 * m.beat, 0.5 * k, 'a'), pan=-0.25); m.add('org2', st, v_ether_voice(cf[0] * 3, 3.9 * m.beat, 0.35 * k, 'u'), pan=0.25)
        if b % 2 == 0 or sun: m.add('org2', st, p_star_bell(cf[0] * 2, 0.3), pan=0.4)
        if b in (3, 15, 23, 31): m.add('fx', st + 2, p_rev_swell(2 * m.beat, 0.35))

    def double(m, q, f, l):
        if 64 <= q < 96:   # 太陽の気配：魔力の声が太陽の動機
            m.add('org1', q, v_ether_voice(f / 2, l * m.beat * 0.95, 1.0, 'a'), pan=-0.1); m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.22), pan=0.25)
        else: m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.5, slide=-1 if l >= 2 else 0))
    cfg = dict(padwave='sq', padcut=1200, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.24, kicks=[0, 1.5, 2.5], claps=[2], clap=0.3, hat_step=0, hat=0.0,
               rev=(3.0, 5500), double=double, org1=0.4, org2=0.45, orgd=0.45, pad=0.25, duck_pad=0.15, pluck=0.4, crash_bars=(16,), rev_level=1.6)
    cfg.update(p or {})
    return image(132, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 10章の基本の曲（ステージ4・8・12 双子の沼・環の庭・日の社。ボスが出る前の道中）の試作 ━━━━━━━━━━
@song('sketch_ch10_base_a')
def sketch_ch10_base_a(p=None):
    """A 天体の運行：イの短調（ハンガリーの短調のかけら：D♯）・120・4拍子・12小節。音のイメージの見本「天体の運行」を伸ばした。軌道が3つと5つの粒で同時に回り（ずれては重なる太陽系）、血の脈とサイン波のキック、3拍目の手拍子。星のテルミンが旋律、魔力の声が和音、星の時計が16分。
    【進行と感情】i–♭VI–iv–V ／ i–♭VI–V/V–V ／ ♭VI–♯iv°（D♯dim）–i–V：天体が決まった軌道を回る、逃れられない運命。V は長調（E）
    【旋律】E5→A5→C6 と上がり、D♯5（ハンガリーの短調の増4度）を通る。最後は B5→G♯5 で頭へ
    【音色】矩形波のパッド・サイン波のキックと手拍子。10章の楽器：星のテルミン・軌道の粒（3つと5つ）・血の脈・星の時計・魔力の声・星の鐘（低く）・逆回しの風"""
    prog = ['Am', 'F', 'Dm', 'E', 'Am', 'F', 'B7', 'E', 'F', 'D#dim', 'Am', 'E']
    mel = [(0, 'E5', 1), (1, 'A5', 1), (2, 'C6', 1.5), (3.5, 'B5', 0.5), (4, 'A5', 2), (6, 'F5', 2), (8, 'D5', 1), (9, 'F5', 1), (10, 'A5', 1), (11, 'D#5', 1), (12, 'E5', 4),
           (16, 'E5', 1), (17, 'A5', 1), (18, 'C6', 1.5), (19.5, 'B5', 0.5), (20, 'A5', 2), (22, 'C6', 2), (24, 'D#5', 2), (26, 'F#5', 2), (28, 'G#5', 4),
           (32, 'A5', 1), (33, 'C6', 1), (34, 'A5', 1), (35, 'F5', 1), (36, 'D#5', 2), (38, 'F#5', 2), (40, 'E5', 1), (41, 'A5', 1), (42, 'C6', 2), (44, 'B5', 2), (46, 'G#5', 2)]

    def extra(m, b, st, cf, cn):
        tones = cf + [cf[0] * 2, cf[1] * 2]
        for per, step, vel, pan in ((3, 0.5, 0.35, -0.5), (5, 0.4, 0.25, 0.5)):
            for i in range(int(4 / step)): m.add('pluck', st + i * step, p_orbit(tones[i % per] * (4 if per == 3 else 8), vel * (1.4 if i % per == 0 else 1)), pan=pan)
        for q in (0, 1.5): m.add('orgd', st + q, p_blood_pulse(0.7))
        for i in range(16): m.add('orgd', st + i * 0.25, p_tick(0.3 if i % 4 == 2 else 0.15), pan=(0.3, -0.3)[i % 2])
        m.add('org2', st, v_ether_voice(cf[1] * 2, 3.9 * m.beat, 0.5, 'o'), pan=0.25)
        if b % 4 == 3: m.add('fx', st + 2, p_rev_swell(2 * m.beat, 0.45))

    def double(m, q, f, l):
        m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.5, slide=-2 if l >= 2 else 0))
        if l >= 2: m.add('org2', q, p_star_bell(f / 2, 0.3), pan=0.3)
    cfg = dict(padwave='sq', padcut=1300, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.26, kicks=[0, 2.5], claps=[2], clap=0.35, hat_step=0, hat=0.0,
               rev=(3.0, 5500), double=double, org1=0.4, org2=0.45, orgd=0.45, pad=0.25, duck_pad=0.15, pluck=0.4, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(120, 4, prog, mel, cfg, extra)


@song('sketch_ch10_base_b')
def sketch_ch10_base_b(p=None):
    """B 惑星の環：ニの短調・5拍子（3＋2・120）・12小節。惑星が太陽の周りを回るように、5拍子の上で軌道の粒が1拍ずつ5つ、もう1つが3つずつ回って、15拍ごとに揃う。血の脈とキックが3＋2の頭、星の時計が8分。和音は長3度離れた和音（Dm→B♭m→F♯m）を巡る。
    【進行と感情】i–♭vi(m)–i–iii♯(m) ／ i–♭vi(m)–iv–V ／ ♭VI–iii♯(m)–i–V：決まった周期でめぐり、ずれては揃う天体。V は長調（A）
    【旋律】3＋2の「長・短・長」。D5→F5→A5 から、B♭m の D♭5 へずれる。C6 まで、最後は C♯5→E5→A5（V）で頭へ
    【音色】矩形波のパッド・サイン波のキック。10章の楽器：星のテルミン・軌道の粒（5つと3つ）・血の脈・星の時計・魔力の声・星の鐘（低く）"""
    prog = ['Dm', 'Bbm', 'Dm', 'F#m', 'Dm', 'Bbm', 'Gm', 'A', 'Bb', 'F#m', 'Dm', 'A']
    rows = [['D5', 'F5', 'A5'], ['Db5', 'F5', 'Bb5'], ['A5', 'F5', 'D5'], ['C#5', 'F#5', 'A5'], ['D5', 'A5', 'F5'], ['F5', 'Db5', 'Bb4'],
            ['G5', 'Bb5', 'D5'], ['E5', 'C#5', 'A4'], ['D5', 'F5', 'Bb5'], ['A5', 'F#5', 'C#5'], ['F5', 'A5', 'C6'], ['C#5', 'E5', 'A5']]
    mel = [n for b, row in enumerate(rows) for n in _c9_bar(b, row)]

    def extra(m, b, st, cf, cn):
        tones = cf + [cf[0] * 2, cf[1] * 2]
        for i in range(5): m.add('pluck', st + i, p_orbit(tones[i] * 4, 0.42 if i == 0 else 0.3), pan=-0.45)
        for i in range(7): m.add('pluck', st + 0.5 + i * (5 / 7), p_orbit(tones[(b * 7 + i) % 3] * 8, 0.22), pan=0.45)   # もう1つの軌道
        for q, v in ((0, 0.8), (3, 0.6)): m.add('orgd', st + q, p_blood_pulse(v))
        for i in range(10): m.add('orgd', st + i * 0.5, p_tick(0.28 if i % 2 else 0.14), pan=(0.3, -0.3)[i % 2])
        m.add('org2', st, v_ether_voice(cf[2] * 2 if cf[2] * 2 < hz('E5') else cf[2], 4.9 * m.beat, 0.5, 'o'), pan=0.25)
        if b % 2 == 0: m.add('org2', st, p_star_bell(cf[0] * 2, 0.3), pan=-0.4)

    def double(m, q, f, l): m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.5, slide=-1 if l >= 2 else 0))
    cfg = dict(padwave='sq', padcut=1200, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(0, 2.8, 1), (3, 1.8, 1)], bass=0.24, kicks=[0, 3], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5500), double=double, org1=0.4, org2=0.45, orgd=0.45, pad=0.25, duck_pad=0.15, pluck=0.4, crash_bars=(), rev_level=1.7)
    cfg.update(p or {})
    return image(120, 5, prog, mel, cfg, extra)


@song('sketch_ch10_base_c')
def sketch_ch10_base_c(p=None):
    """C 魔力の血潮：ホの短調・100・4拍子（半分の速さの重さ）・12小節。魔力そのものが血。血の脈が1拍目と2拍半で重く、魔力の声が和音を厚く歌い、旋律を魔力の声と星のテルミンが1オクターブで重ねる。和音は長3度ずつ下りる（Em→Cm→A♭m）。
    【進行と感情】i–♭vi(m)–♭iv(m)–i ／ VI–♭iv(m)–V–V ／ i–♭vi(m)–iv–V：自分の血を燃やして魔法を放つ種族の、重く暗い力。V は長調（B）
    【旋律】B4→E5→G5 と上がる長い音。C6 まで、最後は F♯5→D♯5 で頭へ
    【音色】矩形波のパッド・サイン波のキックと手拍子。10章の楽器：魔力の声（和音と旋律）・星のテルミン・血の脈（重く）・軌道の粒・星の鐘（低く）・逆回しの風"""
    prog = ['Em', 'Cm', 'Abm', 'Em', 'C', 'Abm', 'B', 'B', 'Em', 'Cm', 'Am', 'B']
    mel = [(0, 'B4', 2), (2, 'E5', 2), (4, 'G5', 3), (7, 'Eb5', 1), (8, 'Eb5', 2), (10, 'B4', 2), (12, 'E5', 4), (16, 'G5', 2), (18, 'C6', 2), (20, 'B5', 3), (23, 'Ab5', 1),
           (24, 'F#5', 2), (26, 'D#5', 2), (28, 'B4', 4), (32, 'G5', 2), (34, 'B5', 2), (36, 'C6', 2), (38, 'G5', 2), (40, 'A5', 2), (42, 'E5', 2), (44, 'F#5', 2), (46, 'D#5', 2)]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (2.5, 0.75)): m.add('orgd', st + q, p_blood_pulse(v))
        for i in range(8): m.add('pluck', st + i * 0.5, p_orbit((cf + [cf[0] * 2])[i % 4] * 4, 0.35 if i % 4 == 0 else 0.25), pan=(-0.5, 0.5)[i % 2])
        m.add('org2', st, v_ether_voice(cf[0] * 2, 3.9 * m.beat, 0.5, 'a'), pan=-0.3); m.add('org2', st, v_ether_voice(cf[1] * 2, 3.9 * m.beat, 0.4, 'o'), pan=0.3)
        if b % 2 == 0: m.add('org2', st, p_star_bell(cf[0] * 2, 0.3), pan=0.0)
        if b % 4 == 3: m.add('fx', st + 2, p_rev_swell(2 * m.beat, 0.4))

    def double(m, q, f, l):
        m.add('org1', q, v_ether_voice(f / 2, l * m.beat * 0.95, 0.7, 'u' if f < hz('E5') else 'o'), pan=-0.1); m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.35, slide=-2), pan=0.2)
    cfg = dict(padwave='sq', padcut=1200, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(0, 2.3, 1), (2.5, 1.3, 1)], bass=0.26, kicks=[0, 2.5], claps=[2], clap=0.3, hat_step=0, hat=0.0,
               rev=(3.0, 5500), double=double, org1=0.45, org2=0.45, orgd=0.45, pad=0.25, duck_pad=0.15, pluck=0.35, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(100, 4, prog, mel, cfg, extra)


# ── 10章の基本の曲（ステージ4・8・12 双子の沼・環の庭・日の社）（2026-11-11 開発者が選んだ：案A 天体の運行。「キラキラした軌道の音を低く抑えめに」→ 軌道の粒を1オクターブ下げて小さく）──
B10_PROG = ['Am', 'F', 'Dm', 'E', 'Am', 'F', 'B7', 'E', 'F', 'D#dim', 'Am', 'E']
B10_MEL = [(0, 'E5', 1), (1, 'A5', 1), (2, 'C6', 1.5), (3.5, 'B5', 0.5), (4, 'A5', 2), (6, 'F5', 2), (8, 'D5', 1), (9, 'F5', 1), (10, 'A5', 1), (11, 'D#5', 1), (12, 'E5', 4),
           (16, 'E5', 1), (17, 'A5', 1), (18, 'C6', 1.5), (19.5, 'B5', 0.5), (20, 'A5', 2), (22, 'C6', 2), (24, 'D#5', 2), (26, 'F#5', 2), (28, 'G#5', 4),
           (32, 'A5', 1), (33, 'C6', 1), (34, 'A5', 1), (35, 'F5', 1), (36, 'D#5', 2), (38, 'F#5', 2), (40, 'E5', 1), (41, 'A5', 1), (42, 'C6', 2), (44, 'B5', 2), (46, 'G#5', 2)]
B10_RING = [(0, 'A5', 3), (3, 'C6', 1), (4, 'A5', 2), (6, 'F5', 2), (8, 'D5', 2), (10, 'F5', 2), (12, 'A5', 4), (16, 'D#5', 2), (18, 'F#5', 2), (20, 'A5', 4), (24, 'G#5', 4), (28, 'B5', 2), (30, 'G#5', 2)]   # 運命の環


@song('bgm_battle_ch10')
def bgm_battle_ch10(p=None):
    """天体の運行（10章の基本の曲。ステージ4・8・12 双子の沼・環の庭・日の社）：イの短調（ハンガリーの短調のかけら：D♯）・120・4拍子・32小節（約64秒）。軌道が3つと5つの粒で同時に回り（ずれては重なる太陽系。粒は低く抑えめ）、血の脈とサイン波のキック、3拍目の手拍子。星のテルミンが旋律、魔力の声が和音、星の時計が16分。
    【進行と感情】
      前奏 1〜4      i–♭VI–iv–V：軌道と血の脈、魔力の声
      主題 5〜16     i–♭VI–iv–V ／ i–♭VI–V/V–V ／ ♭VI–♯iv°（D♯dim）–i–V：天体が決まった軌道を回る、逃れられない運命。V は長調（E）
      運命の環 17〜24 ♭VI–♭VI–iv–iv–V/V–V/V–V–V：魔力の声が長い旋律、テルミンはかすかに。血の脈が増える
      主題の後半 25〜32 主題の5〜12小節。V から頭へ
    【旋律】E5→A5→C6 と上がり、D♯5（ハンガリーの短調の増4度）を通る
    【音色】矩形波のパッド・サイン波のキックと手拍子。10章の楽器：星のテルミン・魔力の声・軌道の粒（3つと5つ・低く）・血の脈・星の時計・星の鐘（低く）・逆回しの風"""
    prog = ['Am', 'F', 'Dm', 'E'] + B10_PROG + ['F', 'F', 'Dm', 'Dm', 'B7', 'B7', 'E', 'E'] + B10_PROG[4:]
    mel = [(16 + q, nn, l) for q, nn, l in B10_MEL] + [(64 + q, nn, l) for q, nn, l in B10_RING] + [(96 - 16 + q, nn, l) for q, nn, l in B10_MEL if q >= 16]

    def extra(m, b, st, cf, cn):
        ring = 16 <= b < 24
        tones = cf + [cf[0] * 2, cf[1] * 2]
        for per, step, vel, pan in ((3, 0.5, 0.25, -0.45), (5, 0.4, 0.17, 0.45)):
            for i in range(int(4 / step)): m.add('pluck', st + i * step, p_orbit(tones[i % per] * (2 if per == 3 else 4), vel * (1.4 if i % per == 0 else 1)), pan=pan)   # 低く抑えめ
        for q in (0, 1.5): m.add('orgd', st + q, p_blood_pulse(0.7))
        if ring: m.add('orgd', st + 3, p_blood_pulse(0.5))
        for i in range(16): m.add('orgd', st + i * 0.25, p_tick(0.3 if i % 4 == 2 else 0.15), pan=(0.3, -0.3)[i % 2])
        m.add('org2', st, v_ether_voice(cf[1] * 2, 3.9 * m.beat, 1.0 if b < 4 else 0.5, 'o'), pan=0.25)
        if b % 4 == 3: m.add('fx', st + 2, p_rev_swell(2 * m.beat, 0.45))

    def double(m, q, f, l):
        if 64 <= q < 96:   # 運命の環：魔力の声が旋律
            m.add('org1', q, v_ether_voice(f / 2, l * m.beat * 0.95, 1.0, 'u' if f < hz('E5') else 'o'), pan=-0.1); m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.2), pan=0.25)
            return
        m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.5, slide=-2 if l >= 2 else 0))
        if l >= 2: m.add('org2', q, p_star_bell(f / 2, 0.3), pan=0.3)
    cfg = dict(padwave='sq', padcut=1300, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.26, kicks=[0, 2.5], claps=[2], clap=0.35, hat_step=0, hat=0.0,
               rev=(3.0, 5500), double=double, org1=0.4, org2=0.45, orgd=0.45, pad=0.25, duck_pad=0.15, pluck=0.3, crash_bars=(16,), rev_level=1.8)
    cfg.update(p or {})
    return image(120, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 10章ステージ4のボス（海王星の精霊・天王星の精霊）の試作：二つで一つのボス（片方だけ先に倒すと、もう片方が蘇る）。全てを飲み込む海（海王星）と、全てを見通す空（天王星）。
# 対立派の中でも血気盛んな2人。感情的だが、高い戦闘能力を自覚し、模範たれと互いを律する。冷静でいようとする反面、仲間を守れず決定打もない焦りと怒り（2026-11-11 開発者）。
# 道中曲を超える作り方（5度で巡る和音・旋律の重ね・後半の転調）。章の外から：トレモロの弦・チェロ・ティンパニ（make_bgm）━━━━━━━━━━
@song('sketch_ch10_boss4_a')
def sketch_ch10_boss4_a(p=None):
    """A 海と空の双子：ニの短調→ホの短調・148・4拍子・16小節。天王星（空）の星のテルミンが高く跳ねる旋律を、海王星（海）の魔力の声とチェロが2拍遅れて1オクターブ下で追いかける（二つで一つ）。トレモロの弦が休まず刻み（焦り）、血の脈とキック。9小節目で1音上へ転調。
    【進行と感情】i–iv–♭VII–♭III–♭VI–ii°–V–V（5度ずつ巡る）→ 同じ形をホの短調で（最後は A でニの短調へ戻る）：互いを律しながら、抑えきれない怒り
    【旋律】A4→D5→A5 と5度・8度で跳ね上がり、すぐ下りる（見通す空）。追う声は2拍遅れて低く（飲み込む海）。C6 まで
    【音色】矩形波のパッド・サイン波のキックと手拍子。10章の楽器：星のテルミン（空）・魔力の声（海）・血の脈・軌道の粒（低く）。章の外から：トレモロの弦・チェロ（海）・ティンパニ"""
    import make_bgm as OB
    prog = ['Dm', 'Gm', 'C', 'F', 'Bb', 'Em7b5', 'A', 'A', 'Em', 'Am', 'D', 'G', 'C', 'F#m7b5', 'B', 'A']
    mel = [(0, 'A4', 0.5), (0.5, 'D5', 0.5), (1, 'A5', 1), (2, 'F5', 1), (3, 'E5', 1), (4, 'D5', 0.5), (4.5, 'G5', 0.5), (5, 'Bb5', 1), (6, 'A5', 1), (7, 'G5', 1),
           (8, 'E5', 0.5), (8.5, 'G5', 0.5), (9, 'C6', 1), (10, 'Bb5', 1), (11, 'G5', 1), (12, 'A5', 2), (14, 'F5', 2),
           (16, 'D5', 0.5), (16.5, 'F5', 0.5), (17, 'Bb5', 1), (18, 'A5', 1), (19, 'F5', 1), (20, 'G5', 1), (21, 'Bb5', 1), (22, 'E5', 2), (24, 'C#5', 1), (25, 'E5', 1), (26, 'A5', 1), (27, 'G5', 1), (28, 'E5', 2), (30, 'C#5', 2),
           (32, 'B4', 0.5), (32.5, 'E5', 0.5), (33, 'B5', 1), (34, 'G5', 1), (35, 'F#5', 1), (36, 'E5', 0.5), (36.5, 'A5', 0.5), (37, 'C6', 1), (38, 'B5', 1), (39, 'A5', 1),
           (40, 'F#5', 0.5), (40.5, 'A5', 0.5), (41, 'C6', 1), (42, 'A5', 1), (43, 'F#5', 1), (44, 'B5', 2), (46, 'G5', 2),
           (48, 'E5', 0.5), (48.5, 'G5', 0.5), (49, 'C6', 1), (50, 'B5', 1), (51, 'G5', 1), (52, 'A5', 1), (53, 'C6', 1), (54, 'F#5', 2), (56, 'D#5', 1), (57, 'F#5', 1), (58, 'B5', 1), (59, 'A5', 1), (60, 'E5', 2), (62, 'C#5', 2)]

    def extra(m, b, st, cf, cn):
        for f in cf[:3]: m.add('org2', st, OB.tremolo(f * 2, 3.9 * m.beat, 0.3), pan=0.3)   # 休まない刻み（焦り）
        for q in (0, 1.5): m.add('orgd', st + q, p_blood_pulse(0.7))
        m.add('orgd', st + 2.5, OB.timpani(cf[0], 0.45))
        if b % 4 == 3:
            for i in range(6): m.add('orgd', st + 2.5 + i * 0.25, OB.timpani(cf[0], 0.2 + 0.06 * i))
        for i in range(8): m.add('pluck', st + i * 0.5, p_orbit(cf[i % 3] * 2, 0.25), pan=(-0.4, 0.4)[i % 2])

    def double(m, q, f, l):
        m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.5, slide=-2 if l >= 1 else 0), pan=0.3)   # 空
        m.add('org1', q + 2, v_ether_voice(f / 2, l * m.beat * 0.95, 0.6, 'o'), pan=-0.3); m.add('org1', q + 2, OB.cello(f / 4, l * m.beat * 0.95, 0.4), pan=-0.3)   # 海が追う
    cfg = dict(padwave='sq', padcut=1300, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.26, kicks=[0, 1.5, 2.5], claps=[2], clap=0.3, hat_step=0, hat=0.0,
               rev=(2.8, 5500), double=double, org1=0.45, org2=0.4, orgd=0.45, pad=0.2, duck_pad=0.15, pluck=0.3, crash_bars=(8,), rev_level=1.6)
    cfg.update(p or {})
    return image(148, 4, prog, mel, cfg, extra)


@song('sketch_ch10_boss4_b')
def sketch_ch10_boss4_b(p=None):
    """B 抑えた怒り：ハの短調→ニの短調・7拍子（2＋2＋3・150）・16小節。チェロが8分で休まず刻む。前半は血の脈だけで抑え（冷静でいようとする）、最後の3拍のまとまりでティンパニと低い音が爆ぜる（抑えきれない怒り）。9小節目で1音上へ転調するとキックとトレモロの弦が加わって、怒りがあふれる。星のテルミン（空）と魔力の声（海）が1オクターブで同じ旋律を（二人で一つ）。
    【進行と感情】i–♭VI–iv–V ／ i–♭VI–♭II–V → 同じ形をニの短調で（最後は G でハの短調へ戻る）：模範たれと律する心と、焦り
    【旋律】2＋2＋3の「短・短・長」。最後の長い音で跳ね上がる。C6 まで
    【音色】矩形波のパッド・サイン波のキック。10章の楽器：星のテルミン（空）・魔力の声（海）・血の脈。章の外から：チェロ（刻み）・ティンパニ（爆ぜる）・トレモロの弦（後半）"""
    import make_bgm as OB
    prog = ['Cm', 'Ab', 'Fm', 'G', 'Cm', 'Ab', 'Db', 'G', 'Dm', 'Bb', 'Gm', 'A', 'Dm', 'Bb', 'Eb', 'G']
    rows = [['G4', 'C5', 'Eb5'], ['Eb5', 'C5', 'Ab5'], ['F5', 'Ab5', 'C6'], ['B5', 'G5', 'D5'], ['C5', 'Eb5', 'G5'], ['C6', 'Ab5', 'Eb5'], ['Db5', 'F5', 'Ab5'], ['G5', 'D5', 'B4'],
            ['A4', 'D5', 'F5'], ['F5', 'D5', 'Bb5'], ['G5', 'Bb5', 'C6'], ['A5', 'E5', 'C#5'], ['D5', 'F5', 'A5'], ['Bb5', 'F5', 'D5'], ['G5', 'Bb5', 'Eb5'], ['G5', 'D5', 'B4']]
    mel = [n for b, row in enumerate(rows) for n in _grp(b, 7, row, (0, 2, 4), (2, 2, 3))]

    def extra(m, b, st, cf, cn):
        second = b >= 8
        for i in range(14): m.add('org2', st + i * 0.5, OB.cello(cf[(0, 0, 2, 0)[i % 4]] if i < 8 else cf[(0, 1, 2)[i % 3]], 0.42 * m.beat, 0.42 if i in (0, 4, 8) else 0.3), pan=-0.3)   # 刻み
        for q in (0, 2): m.add('orgd', st + q, p_blood_pulse(0.6))
        m.add('orgd', st + 4, OB.timpani(cf[0], 0.6)); m.add('orgd', st + 4, p_blood_pulse(0.9))   # 爆ぜる
        if b % 4 == 3:
            for i in range(6): m.add('orgd', st + 5.5 + i * 0.25, OB.timpani(cf[0], 0.2 + 0.06 * i))
        if second:
            for f in cf[:3]: m.add('fx', st, OB.tremolo(f * 2, 6.9 * m.beat, 0.28), pan=0.3)
            m.kick('kick', st + 2, d_kick(0.8)); m.kick('kick', st + 4, d_kick(1.0))

    def double(m, q, f, l):
        m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.45, slide=-3 if l >= 3 else 0), pan=0.25)
        m.add('org1', q, v_ether_voice(f / 2, l * m.beat * 0.95, 0.6, 'o'), pan=-0.25)
    cfg = dict(padwave='sq', padcut=1200, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(0, 1.8, 1), (2, 1.8, 1), (4, 2.8, 1)], bass=0.26, kicks=[0], claps=[], hat_step=0, hat=0.0,
               rev=(2.6, 5500), double=double, org1=0.45, org2=0.45, orgd=0.45, pad=0.2, duck_pad=0.15, fx=0.4, crash_bars=(8,), rev_level=1.5)
    cfg.update(p or {})
    return image(150, 7, prog, mel, cfg, extra)


@song('sketch_ch10_boss4_c')
def sketch_ch10_boss4_c(p=None):
    """C 二つの心臓：トの短調→イの短調・12/8（付点4分の4拍子・8分＝330）・16小節。二人の命がつながっている：血の脈が左（海王星）と右（天王星）で交互に打つ。魔力の声が和音を厚く歌い、星のテルミンが怒りの跳躍で付点の旋律を、トレモロの弦が休まず刻む。9小節目で1音上へ転調。
    【進行と感情】i–♭VI–iv–V ／ i–♭VI–ii°7–V → 同じ形をイの短調で（最後は D でトの短調へ戻る）：片方が倒れれば、もう片方が呼び戻す。焦りと怒り
    【旋律】付点4分の「D5–G5–B♭5」と上がる長い弧。C6 まで、最後は F♯5→A5 で頭へ
    【音色】矩形波のパッド・サイン波のキック。10章の楽器：星のテルミン・魔力の声（和音）・血の脈（左右交互の二つの心臓）・軌道の粒（低く）。章の外から：トレモロの弦・ティンパニ"""
    import make_bgm as OB
    prog = ['Gm', 'Eb', 'Cm', 'D', 'Gm', 'Eb', 'Am7b5', 'D', 'Am', 'F', 'Dm', 'E', 'Am', 'F', 'Bm7b5', 'D']
    mel = _rows12([[('D5', 3), ('G5', 3), ('Bb5', 6)], [('Bb5', 3), ('G5', 3), ('Eb5', 6)], [('C5', 3), ('Eb5', 3), ('G5', 3), ('C6', 3)], [('A5', 6), ('F#5', 6)],
                   [('G5', 3), ('Bb5', 3), ('D5', 6)], [('Eb5', 3), ('G5', 3), ('Bb5', 6)], [('C6', 6), ('A5', 3), ('Eb5', 3)], [('F#5', 6), ('D5', 6)],
                   [('E5', 3), ('A5', 3), ('C6', 6)], [('C6', 3), ('A5', 3), ('F5', 6)], [('D5', 3), ('F5', 3), ('A5', 3), ('C6', 3)], [('B5', 6), ('G#5', 6)],
                   [('A5', 3), ('C6', 3), ('E5', 6)], [('F5', 3), ('A5', 3), ('C6', 6)], [('A5', 6), ('F5', 3), ('D5', 3)], [('F#5', 6), ('A5', 6)]])

    def extra(m, b, st, cf, cn):
        for q, v, pan in ((0, 0.8, -0.6), (3, 0.6, 0.6), (6, 0.75, -0.6), (9, 0.6, 0.6)): m.add('orgd', st + q, p_blood_pulse(v), pan=pan)   # 二つの心臓
        for f in cf[:3]: m.add('fx', st, OB.tremolo(f * 2, 11.8 * m.beat, 0.28), pan=0.3)
        m.add('org2', st, v_ether_voice(cf[0] * 2, 11.8 * m.beat, 0.5, 'a'), pan=-0.3); m.add('org2', st, v_ether_voice(cf[1] * 2, 11.8 * m.beat, 0.4, 'o'), pan=0.3)
        if b % 2 == 0: m.add('orgd', st, OB.timpani(cf[0], 0.55))
        if b % 4 == 3:
            for i in range(8): m.add('orgd', st + 8 + i * 0.5, OB.timpani(cf[0], 0.2 + 0.05 * i))
        for i in range(12): m.add('pluck', st + i, p_orbit((cf + [cf[0] * 2])[i % 4] * 2, 0.25), pan=(-0.4, 0.4)[i % 2])

    def double(m, q, f, l): m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.5, slide=-3 if l >= 6 else -1))
    cfg = dict(padwave='sq', padcut=1200, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(0, 5.5, 1), (6, 5.5, 1)], bass=0.24, kicks=[0, 6], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5500), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.45, pad=0.2, duck_pad=0.15, fx=0.4, pluck=0.3, crash_bars=(8,), rev_level=1.7)
    cfg.update(p or {})
    return image(330, 12, prog, mel, cfg, extra)


# ━━━━━━━━━━ 10章ステージ4のボス（海王星の精霊・天王星の精霊）の完成版（2026-11-11 開発者が案A を選んだ）━━━━━━━━━━
@song('bgm_boss_ch10_s4')
def bgm_boss_ch10_s4(p=None):
    """海と空の双子（10章ステージ4のボス 海王星の精霊・天王星の精霊）：ニの短調→ホの短調・148・4拍子・36小節（約58秒）。二つで一つのボス。案A「海と空の双子」を土台にした。天体の運行（120・4拍子）から2秒で切り替わる。
    【進行と感情】
      前奏 1〜4      i–i–♭VI–V：トレモロの弦と血の脈、魔力の声の和音。ティンパニが高まる
      主題 5〜12     i–iv–♭VII–♭III–♭VI–ii°–V–V（5度ずつ巡る）：空のテルミンが跳ね、海の声とチェロが2拍遅れて低く追う
      交代 13〜20    i–♭VI–iv–♭II–i–iv–♭II–V：今度は海が長い旋律で先に歌い、空が2拍遅れて高く答える。ナポリの♭II（E♭）で焦り
      転調 21〜28    主題を1音上（ホの短調）で
      共闘 29〜36    i–♭VI–iv–♭II–i–iv–V–♭VII♯（A でニの短調へ戻る）：二人が初めて同じ拍で同じ旋律を。ホルンも重なり、決定打の無い怒りが頂点へ
    【旋律】A4→D5→A5 と5度・8度で跳ね上がり、すぐ下りる（見通す空）。追う声は2拍遅れて低く（飲み込む海）。C6 まで
    【音色】矩形波のパッド・サイン波のキックと手拍子。10章の楽器：星のテルミン（空）・魔力の声（海）・血の脈・軌道の粒（低く）。章の外から：トレモロの弦・チェロ（海）・ティンパニ・ホルン（共闘）"""
    import make_bgm as OB
    prog = (['Dm', 'Dm', 'Bb', 'A'] + ['Dm', 'Gm', 'C', 'F', 'Bb', 'Em7b5', 'A', 'A'] + ['Dm', 'Bb', 'Gm', 'Eb', 'Dm', 'Gm', 'Eb', 'A']
            + ['Em', 'Am', 'D', 'G', 'C', 'F#m7b5', 'B', 'B'] + ['Em', 'C', 'Am', 'F', 'Em', 'Am', 'B', 'A'])
    theme = [(0, 'A4', 0.5), (0.5, 'D5', 0.5), (1, 'A5', 1), (2, 'F5', 1), (3, 'E5', 1), (4, 'D5', 0.5), (4.5, 'G5', 0.5), (5, 'Bb5', 1), (6, 'A5', 1), (7, 'G5', 1),
             (8, 'E5', 0.5), (8.5, 'G5', 0.5), (9, 'C6', 1), (10, 'Bb5', 1), (11, 'G5', 1), (12, 'A5', 2), (14, 'F5', 2),
             (16, 'D5', 0.5), (16.5, 'F5', 0.5), (17, 'Bb5', 1), (18, 'A5', 1), (19, 'F5', 1), (20, 'G5', 1), (21, 'Bb5', 1), (22, 'E5', 2), (24, 'C#5', 1), (25, 'E5', 1), (26, 'A5', 1), (27, 'G5', 1), (28, 'E5', 2), (30, 'C#5', 2)]
    theme_e = [(0, 'B4', 0.5), (0.5, 'E5', 0.5), (1, 'B5', 1), (2, 'G5', 1), (3, 'F#5', 1), (4, 'E5', 0.5), (4.5, 'A5', 0.5), (5, 'C6', 1), (6, 'B5', 1), (7, 'A5', 1),
               (8, 'F#5', 0.5), (8.5, 'A5', 0.5), (9, 'C6', 1), (10, 'A5', 1), (11, 'F#5', 1), (12, 'B5', 2), (14, 'G5', 2),
               (16, 'E5', 0.5), (16.5, 'G5', 0.5), (17, 'C6', 1), (18, 'B5', 1), (19, 'G5', 1), (20, 'A5', 1), (21, 'C6', 1), (22, 'F#5', 2), (24, 'D#5', 1), (25, 'F#5', 1), (26, 'B5', 1), (27, 'A5', 1), (28, 'F#5', 2), (30, 'D#5', 2)]
    swap = [(0, 'F5', 2), (2, 'E5', 1), (3, 'D5', 1), (4, 'D5', 3), (7, 'F5', 1), (8, 'Bb5', 2), (10, 'A5', 1), (11, 'G5', 1), (12, 'Eb5', 2), (14, 'G5', 2),
            (16, 'A5', 2), (18, 'F5', 1), (19, 'D5', 1), (20, 'G5', 2), (22, 'Bb5', 2), (24, 'Bb5', 2), (26, 'G5', 1), (27, 'Eb5', 1), (28, 'E5', 2), (30, 'C#5', 2)]
    unite = [(0, 'B5', 2), (2, 'G5', 1), (3, 'E5', 1), (4, 'C6', 2), (6, 'B5', 1), (7, 'G5', 1), (8, 'E5', 1), (9, 'A5', 1), (10, 'C6', 2), (12, 'C6', 2), (14, 'A5', 1), (15, 'F5', 1),
             (16, 'G5', 1), (17, 'B5', 1), (18, 'E5', 2), (20, 'A5', 1), (21, 'C6', 1), (22, 'B5', 1), (23, 'A5', 1), (24, 'F#5', 2), (26, 'D#5', 2), (28, 'E5', 2), (30, 'C#5', 2)]
    mel = ([(16 + q, nn, l) for q, nn, l in theme] + [(48 + q, nn, l) for q, nn, l in swap]
           + [(80 + q, nn, l) for q, nn, l in theme_e] + [(112 + q, nn, l) for q, nn, l in unite])

    def extra(m, b, st, cf, cn):
        intro, uni = b < 4, b >= 28
        for f in cf[:3]: m.add('org2', st, OB.tremolo(f * 2, 3.9 * m.beat, 0.3 if not uni else 0.36), pan=0.3)   # 休まない刻み（焦り）
        for q in (0, 1.5): m.add('orgd', st + q, p_blood_pulse(0.7))
        m.add('orgd', st + 2.5, OB.timpani(cf[0], 0.45))
        if uni: m.add('orgd', st, OB.timpani(cf[0], 0.5))
        if b % 4 == 3 or b == 1:
            for i in range(6): m.add('orgd', st + 2.5 + i * 0.25, OB.timpani(cf[0], 0.2 + 0.06 * i))
        for i in range(8): m.add('pluck', st + i * 0.5, p_orbit(cf[i % 3] * 2, 0.25), pan=(-0.4, 0.4)[i % 2])
        if intro:   # 前奏：魔力の声の和音（海）と、空の長い音
            m.add('org1', st, v_ether_voice(cf[0], 3.9 * m.beat, 0.8, 'o'), pan=-0.3); m.add('org1', st, v_ether_voice(cf[2], 3.9 * m.beat, 0.6, 'o'), pan=-0.1)
            m.add('org1', st, v_theremin(cf[2] * 4 if b < 2 else cf[1] * 4, 3.8 * m.beat, 0.4, slide=-2), pan=0.3)
            if b == 3: m.add('fx', st + 2, p_rev_swell(2 * m.beat, 0.5))

    def double(m, q, f, l):
        if 48 <= q < 80:   # 交代：海が先に長く歌い、空が2拍遅れて答える
            m.add('org1', q, v_ether_voice(f / 2, l * m.beat * 0.95, 0.8, 'o'), pan=-0.3); m.add('org1', q, OB.cello(f / 4, l * m.beat * 0.95, 0.5), pan=-0.3)
            m.add('org1', q + 2, v_theremin(f, l * m.beat * 0.9, 0.3, slide=-2), pan=0.3)
            return
        if q >= 112:   # 共闘：二人が同じ拍で
            m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.42, slide=-2 if l >= 2 else 0), pan=0.3)
            m.add('org1', q, v_ether_voice(f / 2, l * m.beat * 0.95, 0.5, 'o'), pan=-0.3); m.add('org1', q, OB.cello(f / 4, l * m.beat * 0.95, 0.35), pan=-0.3)
            m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.32), pan=0.0)
            return
        m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.5, slide=-2 if l >= 1 else 0), pan=0.3)   # 空
        m.add('org1', q + 2, v_ether_voice(f / 2, l * m.beat * 0.95, 0.6, 'o'), pan=-0.3); m.add('org1', q + 2, OB.cello(f / 4, l * m.beat * 0.95, 0.4), pan=-0.3)   # 海が追う
    cfg = dict(padwave='sq', padcut=1300, leadwave='tri', lead=0.0, bright=0.65, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.26, kicks=[0, 1.5, 2.5], claps=[2], clap=0.3, hat_step=0, hat=0.0,
               rev=(2.8, 5500), double=double, org1=0.45, org2=0.4, orgd=0.45, pad=0.2, duck_pad=0.15, fx=0.4, pluck=0.3, crash_bars=(4, 20, 28), rev_level=1.6)
    cfg.update(p or {})
    return image(148, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 10章ステージ8のボス（褐羽：土星の精霊）の試作：島では珍しい和解派。白陽（太陽）に想いを寄せながら何も言わず、5章の教員とも信頼し合っていた。
# 和解派なのに対立派を演じ、ずっと受け身だったが、この戦いだけは自分の意志で単騎で挑む：周りのあらゆる物を土星の環のように引き寄せ、自分ごと閉じ込めて圧縮し、敵もろとも自爆する（ステージ8は自爆の前に倒す、時間との勝負）。
# これ以上の犠牲を出したくない悲願、初めての使命感、達観（2026-11-11 開発者）。道中曲を超える作り方（5度で巡る和音・maj7・ナポリの♭II・旋律の重ね・後半の転調）。章の外から：竪琴・弦の合奏・チェロ・ティンパニ・ホルン（make_bgm）━━━━━━━━━━
_TP_NAMES = ['C', 'C#', 'D', 'D#', 'E', 'F', 'F#', 'G', 'G#', 'A', 'A#', 'B']


def _tpn(name, semis):
    """音名を半音いくつ移す（'Bb5'・2 → 'C6'）"""
    k = NAMES[name[0]]; i = 1
    while i < len(name) and name[i] in '#b':
        k += 1 if name[i] == '#' else -1; i += 1
    v = k + 12 * int(name[i:]) + semis
    return _TP_NAMES[v % 12] + str(v // 12)


@song('sketch_ch10_boss8_a')
def sketch_ch10_boss8_a(p=None):
    """A 環の祈り：ニの短調→ホの短調・100・4拍子・16小節。竪琴が和音を環のように回り続け（引き寄せられて回る物たち）、星の時計が8分で時を刻む（自爆までの時間）。魔力の声が長い祈りの旋律を、星のテルミンが1オクターブ上で薄く、チェロが1オクターブ下で支える。9小節目で1音上へ転調し、ティンパニとホルンが加わる。
    【進行と感情】♭VImaj7–ii°7–V7–i7–iv7–♭VII7–♭IIImaj7–V7（5度ずつ巡る）→ 同じ形をホの短調で（最後は A7 でニの短調へ戻る）：もう誰も失わせないという静かな悲願。達観した長調の光が差す
    【旋律】D5→F5→A5 と和音を昇り、長い音で留まる祈り。C6 まで、最後は C♯5→E5 で頭へ
    【音色】矩形波のパッド・サイン波のキック。10章の楽器：魔力の声（旋律）・星のテルミン（薄く）・星の時計・血の脈・逆回しの風。章の外から：竪琴（環）・弦の合奏・チェロ・ティンパニ・ホルン（後半）"""
    import make_bgm as OB
    half = ['Bbmaj7', 'Em7b5', 'A7', 'Dm7', 'Gm7', 'C7', 'Fmaj7', 'A7']
    prog = half + ['Cmaj7', 'F#m7b5', 'B7', 'Em7', 'Am7', 'D7', 'Gmaj7', 'A7']
    m1 = [(0, 'D5', 2), (2, 'F5', 1), (3, 'A5', 1), (4, 'G5', 3), (7, 'Bb5', 1), (8, 'A5', 2), (10, 'G5', 1), (11, 'E5', 1), (12, 'F5', 4),
          (16, 'Bb4', 1), (17, 'D5', 1), (18, 'G5', 2), (20, 'E5', 1), (21, 'G5', 1), (22, 'Bb5', 2), (24, 'A5', 3), (27, 'C6', 1), (28, 'C#5', 2), (30, 'E5', 2)]
    mel = m1 + [(32 + q, _tpn(nn, 2) if q < 28 else nn, l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        second = b >= 8
        tones = cf + [cf[0] * 2, cf[1] * 2, cf[2] * 2]
        for i in range(8): m.add('pluck', st + i * 0.5, OB.harp(tones[(0, 1, 2, 3, 4, 3, 2, 1)[i]] * 2, 1.2, 0.35 if i % 4 == 0 else 0.25), pan=(-0.35, 0.35)[i % 2])   # 環
        for i in range(8): m.add('orgd', st + i * 0.5, p_tick(0.25 if i % 2 == 0 else 0.15), pan=(0.3, -0.3)[i % 2])   # 自爆までの時
        m.add('orgd', st, p_blood_pulse(0.6))
        m.add('org2', st, OB.strings(cf[1] * 2, 3.9 * m.beat, 0.35), pan=0.3); m.add('org2', st, OB.strings(cf[2] * 2, 3.9 * m.beat, 0.3), pan=-0.3)
        if second:
            m.add('orgd', st, OB.timpani(cf[0], 0.5)); m.add('orgd', st + 2, OB.timpani(cf[0], 0.35))
            m.kick('kick', st + 2, d_kick(0.7))
        if b % 4 == 3: m.add('fx', st + 2, p_rev_swell(2 * m.beat, 0.45))

    def double(m, q, f, l):
        m.add('org1', q, v_ether_voice(f / 2, l * m.beat * 0.95, 0.8, 'u' if f < hz('E5') else 'o'), pan=-0.1)
        m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.25, slide=-1 if l >= 2 else 0), pan=0.25)
        m.add('org1', q, OB.cello(f / 4, l * m.beat * 0.95, 0.35), pan=-0.3)
        if q >= 32: m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.3), pan=0.1)
    cfg = dict(padwave='sq', padcut=1200, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], bass=0.24, kicks=[0], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 5500), double=double, org1=0.45, org2=0.4, orgd=0.45, pad=0.2, duck_pad=0.1, fx=0.4, pluck=0.35, crash_bars=(8,), rev_level=1.9)
    cfg.update(p or {})
    return image(100, 4, prog, mel, cfg, extra)


@song('sketch_ch10_boss8_b')
def sketch_ch10_boss8_b(p=None):
    """B 環のワルツ：トの短調→イの短調・3拍子・138・24小節。土星の環がゆっくり回るワルツ。チェロが1拍目、竪琴と軌道の粒が2・3拍目。星のテルミンが一人きりの旋律を、魔力の声が和音で寄り添う。13小節目で1音上へ転調すると環が締まる：粒が3連に細かくなり、ティンパニと弦のトレモロが加わる（引き寄せて圧縮する）。
    【進行と感情】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–i ／ ♭VI–iv–V–V → 同じ形をイの短調で（最後は D7 でトの短調へ戻る）：ずっと受け身だった彼女が、初めて自分の意志で回り出す
    【旋律】付点2分と「2拍＋1拍」の、静かで長いワルツ。C6 まで、最後は F♯5→A5 で頭へ
    【音色】矩形波のパッド。10章の楽器：星のテルミン（旋律）・魔力の声（和音）・軌道の粒（低く）・血の脈・星の鐘（低く）。章の外から：竪琴・チェロ・ティンパニ・トレモロの弦（後半）"""
    import make_bgm as OB
    half = ['Gm', 'Cm7', 'F7', 'Bbmaj7', 'Ebmaj7', 'Am7b5', 'D7', 'Gm', 'Eb', 'Cm', 'D', 'D']
    prog = half + ['Am', 'Dm7', 'G7', 'Cmaj7', 'Fmaj7', 'Bm7b5', 'E7', 'Am', 'F', 'Dm', 'E', 'D7']
    rows = [[('D5', 2), ('G5', 1)], [('Bb5', 3)], [('A5', 2), ('F5', 1)], [('D5', 3)], [('G5', 2), ('Bb5', 1)], [('C6', 2), ('Eb5', 1)], [('F#5', 3)], [('G5', 2), ('D5', 1)],
            [('Eb5', 2), ('G5', 1)], [('C6', 2), ('Bb5', 1)], [('A5', 3)], [('F#5', 2), ('A5', 1)]]
    mel = []
    for half_i in range(2):
        for b, row in enumerate(rows):
            q = (half_i * 12 + b) * 3
            for nn, l in row:
                mel.append((q, _tpn(nn, 2) if half_i and b < 11 else nn, l)); q += l

    def extra(m, b, st, cf, cn):
        second = b >= 12
        m.add('org2', st, OB.cello(cf[0] / 2, 0.9 * m.beat, 0.5), pan=-0.25)
        for q in (1, 2):
            for j, f in enumerate(cf[1:3]): m.add('pluck', st + q, OB.harp(f * 2, 1.0, 0.25), pan=(-0.3, 0.3)[j])
        n, step = (9, 1 / 3) if second else (6, 0.5)
        tones = cf + [cf[0] * 2]
        for i in range(n): m.add('pluck', st + i * step, p_orbit(tones[i % 4] * 2, 0.2), pan=(-0.45, 0.45)[i % 2])   # 環（後半は締まる）
        m.add('orgd', st, p_blood_pulse(0.55))
        m.add('org2', st, v_ether_voice(cf[1] * 2, 2.9 * m.beat, 0.45, 'o'), pan=0.3)
        if b % 4 == 0: m.add('org2', st, p_star_bell(cf[0] * 2, 0.25), pan=-0.3)
        if second:
            m.add('orgd', st, OB.timpani(cf[0], 0.45))
            for f in cf[:3]: m.add('fx', st, OB.tremolo(f * 2, 2.9 * m.beat, 0.25), pan=0.3)
        if b in (10, 22):
            for i in range(6): m.add('orgd', st + 3 + i * 0.5, OB.timpani(cf[0], 0.2 + 0.06 * i))

    def double(m, q, f, l):
        m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.5, slide=-2 if l >= 3 else 0), pan=0.2)
        m.add('org1', q, v_ether_voice(f / 2, l * m.beat * 0.95, 0.5, 'u'), pan=-0.2)
        m.add('org1', q, OB.strings(f / 2, l * m.beat * 0.95, 0.3), pan=-0.1)
    cfg = dict(padwave='sq', padcut=1200, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(0, 2.8, 1)], bass=0.22, kicks=[0], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 5500), dly_beats=3, double=double, org1=0.45, org2=0.4, orgd=0.45, pad=0.2, duck_pad=0.1, fx=0.4, pluck=0.35, crash_bars=(12,), rev_level=1.9)
    cfg.update(p or {})
    return image(138, 3, prog, mel, cfg, extra)


@song('sketch_ch10_boss8_c')
def sketch_ch10_boss8_c(p=None):
    """C 告げない想い：ニの短調→ホの短調・112・4拍子・16小節。魔力の声と低い星の鐘が、白陽の太陽の動機（A5–F5–D5–E5–G♯5–A5）をそっと歌い、彼女の星のテルミンが言えない想いのように下りて答える。チェロが8分で休まず刻み（引き寄せられる物）、血の脈とキック、星の時計。9小節目で1音上へ転調し、ホルンとティンパニが加わって、最後の使命へ。
    【進行と感情】i–V/V–iv7–V7 ／ i–♭II（ナポリ）–♭VImaj7–V7 → 同じ形をホの短調で（最後は A7 でニの短調へ戻る）：想いを告げないまま、皆を守るために散る覚悟
    【旋律】各半分の頭は太陽の動機（降りて、増4度を通って昇り直す）。答えは B♭5→A5→G5 と静かに下りる
    【音色】矩形波のパッド・サイン波のキック。10章の楽器：魔力の声と星の鐘（太陽の動機）・星のテルミン（彼女）・血の脈・星の時計・逆回しの風。章の外から：チェロ（刻み）・弦の合奏・ホルン・ティンパニ（後半）"""
    import make_bgm as OB
    half = ['Dm', 'E7', 'Gm7', 'A7', 'Dm', 'Eb', 'Bbmaj7', 'A7']
    prog = half + ['Em', 'F#7', 'Am7', 'B7', 'Em', 'F', 'Cmaj7', 'A7']
    m1 = [(0, 'A5', 1), (1, 'F5', 1), (2, 'D5', 1), (3, 'E5', 1), (4, 'G#5', 1), (5, 'A5', 3),
          (8, 'Bb5', 2), (10, 'A5', 1), (11, 'G5', 1), (12, 'E5', 2), (14, 'C#5', 2),
          (16, 'D5', 1), (17, 'F5', 1), (18, 'A5', 2), (20, 'G5', 2), (22, 'Bb5', 2), (24, 'A5', 2), (26, 'F5', 1), (27, 'D5', 1), (28, 'E5', 2), (30, 'C#5', 2)]
    mel = m1 + [(32 + q, _tpn(nn, 2) if q < 28 else nn, l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        second = b >= 8
        for i in range(8): m.add('org2', st + i * 0.5, OB.cello(cf[(0, 0, 2, 0, 1, 0, 2, 0)[i]], 0.42 * m.beat, 0.4 if i % 2 == 0 else 0.3), pan=-0.3)   # 引き寄せられる物
        for q in (0, 1.5): m.add('orgd', st + q, p_blood_pulse(0.6))
        for i in range(8): m.add('orgd', st + i * 0.5, p_tick(0.22 if i % 2 == 0 else 0.13), pan=(0.3, -0.3)[i % 2])
        m.add('org2', st, OB.strings(cf[1] * 2, 3.9 * m.beat, 0.3), pan=0.3)
        if second:
            m.add('orgd', st, OB.timpani(cf[0], 0.5))
            if b % 2 == 1: m.add('org2', st, OB.horns(cf[0] * 2, 3.8 * m.beat, 0.25), pan=0.15)
        if b % 4 == 3: m.add('fx', st + 2, p_rev_swell(2 * m.beat, 0.45))

    def double(m, q, f, l):
        if q % 32 < 8:   # 太陽の動機：魔力の声と低い星の鐘
            m.add('org1', q, v_ether_voice(f / 2, l * m.beat * 0.95, 0.85, 'o'), pan=-0.2); m.add('org2', q, p_star_bell(f / 2, 0.3), pan=0.3)
            return
        m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.5, slide=-2 if l >= 2 else 0), pan=0.2)   # 彼女
        m.add('org1', q, OB.cello(f / 4, l * m.beat * 0.95, 0.35), pan=-0.3)
        m.add('org1', q, v_ether_voice(f / 2, l * m.beat * 0.95, 0.35, 'u'), pan=-0.1)
        if q >= 32: m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.3), pan=0.1)
    cfg = dict(padwave='sq', padcut=1200, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.24, kicks=[0, 2.5], claps=[], hat_step=0, hat=0.0,
               rev=(3.2, 5500), double=double, org1=0.45, org2=0.4, orgd=0.45, pad=0.2, duck_pad=0.15, fx=0.4, crash_bars=(8,), rev_level=1.8)
    cfg.update(p or {})
    return image(112, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 10章ステージ8のボス（褐羽：土星の精霊）の完成版（2026-11-11 開発者が案B を選んだ）━━━━━━━━━━
S10W_ROWS = [[('D5', 2), ('G5', 1)], [('Bb5', 3)], [('A5', 2), ('F5', 1)], [('D5', 3)], [('G5', 2), ('Bb5', 1)], [('C6', 2), ('Eb5', 1)], [('F#5', 3)], [('G5', 2), ('D5', 1)],
             [('Eb5', 2), ('G5', 1)], [('C6', 2), ('Bb5', 1)], [('A5', 3)], [('F#5', 2), ('A5', 1)]]
S10W_MEMORY = [[('G5', 2), ('Bb5', 1)], [('Eb5', 3)], [('F5', 2), ('A5', 1)], [('D5', 3)], [('G5', 2), ('Eb5', 1)], [('E5', 2), ('G5', 1)], [('D5', 2), ('F5', 1)], [('G#5', 2), ('B5', 1)]]
S10W_LAST = [[('E5', 2), ('A5', 1)], [('C6', 3)], [('A5', 2), ('F5', 1)], [('Bb5', 3)], [('A5', 2), ('E5', 1)], [('F5', 2), ('A5', 1)], [('G#5', 3)], [('A5', 2), ('C6', 1)],
             [('C6', 2), ('A5', 1)], [('Bb5', 2), ('F5', 1)], [('G#5', 2), ('B5', 1)], [('F#5', 2), ('A5', 1)]]


def _waltz_mel(rows, bar0, semis=0, keep_last=False):
    out = []
    for b, row in enumerate(rows):
        q = (bar0 + b) * 3
        for nn, l in row:
            out.append((q, nn if semis == 0 or (keep_last and b == len(rows) - 1) else _tpn(nn, semis), l)); q += l
    return out


@song('bgm_boss_ch10_s8')
def bgm_boss_ch10_s8(p=None):
    """環のワルツ（10章ステージ8のボス 褐羽・土星の精霊）：トの短調→イの短調・3拍子・138・48小節（約63秒）。案B「環のワルツ」を土台にした。天体の運行（120・4拍子）から2秒で切り替わる。
    島では珍しい和解派。白陽への想いを告げず、ずっと受け身だった彼女が、初めて自分の意志で単騎で挑む。あらゆる物を土星の環のように引き寄せ、自分ごと圧縮して自爆する。これ以上の犠牲を出したくない悲願と達観。
    【進行と感情】
      前奏 1〜4       i–i–♭VI–V：竪琴とチェロのワルツ、魔力の声、低い星の鐘
      主題 5〜16      i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–i ／ ♭VI–iv–V–V：一人きりのテルミン。軌道の粒は8分でゆっくり回る
      想い 17〜24     ♭VImaj7–iv7–♭VII7–♭IIImaj7–♭VImaj7–IV7–vii°（Bm7♭5）–V/ii（E7）：粒が止まり、魔力の声と弦が告げなかった想いを歌う（長調の光）。E7 でイの短調へ
      主題 25〜36     主題を1音上（イの短調）で。粒が3連に締まり、ティンパニとトレモロの弦（引き寄せる）
      圧縮 37〜48     i–♭VImaj7–iv7–♭II（ナポリ）–i–iv7–V7–i ／ ♭VI–♭II–V–IV7（D7 でトの短調へ戻る）：粒が16分まで締まり、ホルンが旋律に重なる。自爆へ向かう覚悟
    【旋律】付点2分と「2拍＋1拍」の、静かで長いワルツ。C6 まで、最後は F♯5→A5 で頭へ
    【音色】矩形波のパッド。10章の楽器：星のテルミン（旋律）・魔力の声（和音と想い）・軌道の粒（低く）・血の脈・星の鐘（低く）・逆回しの風。章の外から：竪琴・チェロ・弦の合奏・ティンパニ・トレモロの弦・ホルン（圧縮）"""
    import make_bgm as OB
    g = ['Gm', 'Cm7', 'F7', 'Bbmaj7', 'Ebmaj7', 'Am7b5', 'D7', 'Gm', 'Eb', 'Cm', 'D', 'D']
    a = ['Am', 'Dm7', 'G7', 'Cmaj7', 'Fmaj7', 'Bm7b5', 'E7', 'Am', 'F', 'Dm', 'E', 'E']
    prog = (['Gm', 'Gm', 'Eb', 'D'] + g + ['Ebmaj7', 'Cm7', 'F7', 'Bbmaj7', 'Ebmaj7', 'C7', 'Bm7b5', 'E7'] + a
            + ['Am', 'Fmaj7', 'Dm7', 'Bb', 'Am', 'Dm7', 'E7', 'Am', 'F', 'Bb', 'E', 'D7'])
    mel = _waltz_mel(S10W_ROWS, 4) + _waltz_mel(S10W_MEMORY, 16) + _waltz_mel(S10W_ROWS, 24, 2) + _waltz_mel(S10W_LAST, 36)

    def extra(m, b, st, cf, cn):
        intro, memory, tight, last = b < 4, 16 <= b < 24, 24 <= b < 36, b >= 36
        m.add('org2', st, OB.cello(cf[0] / 2, 0.9 * m.beat, 0.5), pan=-0.25)
        for q in (1, 2):
            for j, f in enumerate(cf[1:3]): m.add('pluck', st + q, OB.harp(f * 2, 1.0, 0.3 if memory else 0.25), pan=(-0.3, 0.3)[j])
        if not memory:
            n, step = (12, 0.25) if last else (9, 1 / 3) if tight else (6, 0.5)
            tones = cf + [cf[0] * 2]
            for i in range(n): m.add('pluck', st + i * step, p_orbit(tones[i % 4] * 2, 0.17 if last else 0.2), pan=(-0.45, 0.45)[i % 2])   # 環（だんだん締まる）
        m.add('orgd', st, p_blood_pulse(0.45 if memory else 0.55))
        m.add('org2', st, v_ether_voice(cf[1] * 2, 2.9 * m.beat, 0.9 if intro else 0.45, 'o'), pan=0.3)
        if intro: m.add('org2', st, v_ether_voice(cf[2] * 2, 2.9 * m.beat, 0.7, 'o'), pan=-0.3)
        if b % 4 == 0: m.add('org2', st, p_star_bell(cf[0] * 2, 0.25), pan=-0.3)
        if tight or last:
            m.add('orgd', st, OB.timpani(cf[0], 0.45 if tight else 0.55))
            for f in cf[:3]: m.add('fx', st, OB.tremolo(f * 2, 2.9 * m.beat, 0.25 if tight else 0.3), pan=0.3)
        if b in (3, 15, 23, 35, 46):
            for i in range(6): m.add('orgd', st + i * 0.5, OB.timpani(cf[0], 0.2 + 0.06 * i))
        if b in (15, 23, 47): m.add('fx', st + 1, p_rev_swell(2 * m.beat, 0.45))

    def double(m, q, f, l):
        if 48 <= q < 72:   # 想い：魔力の声と弦が歌い、テルミンはかすかに
            m.add('org1', q, v_ether_voice(f / 2, l * m.beat * 0.95, 0.9, 'a' if f >= hz('E5') else 'o'), pan=-0.15)
            m.add('org1', q, OB.strings(f / 2, l * m.beat * 0.95, 0.4), pan=0.15); m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.18), pan=0.3)
            return
        m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.5 if q < 108 else 0.42, slide=-2 if l >= 3 else 0), pan=0.2)
        m.add('org1', q, v_ether_voice(f / 2, l * m.beat * 0.95, 0.5, 'u'), pan=-0.2)
        m.add('org1', q, OB.strings(f / 2, l * m.beat * 0.95, 0.3), pan=-0.1)
        if q >= 108: m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.3), pan=0.1)
    cfg = dict(padwave='sq', padcut=1200, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(0, 2.8, 1)], bass=0.22, kicks=[0], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 5500), dly_beats=3, double=double, org1=0.45, org2=0.4, orgd=0.45, pad=0.2, duck_pad=0.1, fx=0.4, pluck=0.35, crash_bars=(4, 24, 36), rev_level=1.9)
    cfg.update(p or {})
    return image(138, 3, prog, mel, cfg, extra)


# ━━━━━━━━━━ 10章ステージ12のボス（白陽：太陽の精霊）の試作：集落のリーダー。人間との和解を拒む対立派。姉の玲月（5章の月の少女）はサピエンティア大陸にいる。
# 海王星と天王星、そして側近の褐羽を失った後の、日の社での最後の戦い。日輪の大剣（太陽の血爪）、熱が満ちると日輪が周りを焼く。
# 太陽の動機（5章の月の動機を逆さにした、降りて増4度を通って昇り直す形：5–3–1–2–♯4–5）を中心に。章の最後のボスなので、9章のドラゴンと同じく金管・ティンパニ・合唱（make_bgm）も使う ━━━━━━━━━━
@song('sketch_ch10_boss12_a')
def sketch_ch10_boss12_a(p=None):
    """A 正午の陽光：ロの短調→ハ♯の短調・136・4拍子・16小節。ホルンとトロンボーンとトランペットが、星のテルミンと同じ音で太陽の動機（F♯5–D5–B4–C♯5–E♯5–F♯5）を高らかに吹く。大剣の一撃のように1拍目と2拍半に低い金管とティンパニ、血の脈とキック。トレモロの弦が熱のように昇り、魔力の声の合唱が和音を。9小節目で1音上へ転調。
    【進行と感情】i–V/V（C♯7）–iv7–V7 ／ i–♭II（ナポリ）–♭VImaj7–V7 → 同じ形をハ♯の短調で（最後は F♯7 でロの短調へ戻る）：日の社の上の大きな日。仲間を失った若いリーダーの、誇りと怒り
    【旋律】太陽の動機（降りて、E♯ を通って昇り直す）。答えは B5→A5→G5 と下り、ナポリの C6 で頂点
    【音色】暗いスーパーソウ（下支え）・サイン波のキック。10章の楽器：星のテルミン・魔力の声（合唱）・血の脈・逆回しの風。章の外から：ホルン・トロンボーン・トランペット・ティンパニ・トレモロの弦・銅鑼"""
    import make_bgm as OB
    prog = ['Bm', 'C#7', 'Em7', 'F#7', 'Bm', 'C', 'Gmaj7', 'F#7', 'C#m', 'D#7', 'F#m7', 'G#7', 'C#m', 'D', 'Amaj7', 'F#7']
    m1 = [(0, 'F#5', 1), (1, 'D5', 1), (2, 'B4', 1), (3, 'C#5', 1), (4, 'E#5', 1), (5, 'F#5', 3), (8, 'B5', 2), (10, 'A5', 1), (11, 'G5', 1), (12, 'A#5', 2), (14, 'F#5', 2),
          (16, 'D5', 1), (17, 'F#5', 1), (18, 'B5', 2), (20, 'C6', 2), (22, 'G5', 1), (23, 'E5', 1), (24, 'F#5', 2), (26, 'D5', 1), (27, 'B4', 1), (28, 'C#5', 2), (30, 'A#4', 2)]
    mel = m1 + [(32 + q, _tpn(nn, 2) if q < 28 else nn, l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        second = b >= 8
        for q, v in ((0, 0.55), (2.5, 0.45)): _brass_chord(m, st + q, cf, 0.5 * m.beat, v); m.add('orgd', st + q, OB.timpani(cf[0], v + 0.05))   # 大剣の一撃
        for q in (0, 1.5): m.add('orgd', st + q, p_blood_pulse(0.6))
        for j, f in enumerate(cf[:3]): m.add('org2', st, OB.tremolo(f * 2, 3.9 * m.beat, 0.25 if not second else 0.3), pan=0.3)
        harm_choir(m, 'org2', st, cf[1] * 2, cf, 3.9 * m.beat, 0.35, 'a')
        if b % 4 == 3:
            m.add('fx', st + 2, p_rev_swell(2 * m.beat, 0.5))
            for i in range(6): m.add('orgd', st + 2.5 + i * 0.25, OB.timpani(cf[0], 0.2 + 0.06 * i))
        if b in (0, 8): m.add('orgd', st, OB.gong(0.5))

    def double(m, q, f, l):
        m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.35, slide=-2 if l >= 2 else 0), pan=0.2)
        m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.5), pan=-0.15); m.add('org1', q, OB.trumpet(f / 2, l * m.beat * 0.95, 0.35), pan=0.15)
        m.add('org1', q, OB.trombone(f / 4, l * m.beat * 0.95, 0.35), pan=-0.25)
    cfg = dict(padwave='saw', padcut=1400, leadwave='saw', lead=0.0, bright=0.6, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.25, kicks=[0, 2.5], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 6000), double=double, org1=0.45, org2=0.4, orgd=0.5, pad=0.22, fx=0.4, crash_bars=(8,), rev_level=1.6)
    cfg.update(p or {})
    return image(136, 4, prog, mel, cfg, extra)


@song('sketch_ch10_boss12_b')
def sketch_ch10_boss12_b(p=None):
    """B 二つの光：ニの短調→ホの短調・112・4拍子・16小節。遠い大陸の姉（玲月）の月の動機を、魔力の声がかすかに歌い出す（1〜4）。それを打ち消すように、金管が弟の太陽の動機を叩きつける（5〜8）。9小節目で1音上へ転調すると、二つの動機が同時に重なる：月は星のテルミンが高く、太陽は金管が低く長く。最後の4小節は合唱と金管で頂点へ。
    【進行と感情】i–♭III–♭VImaj7–V7 ／ i–V–♭VI–V7 → i–♭VImaj7（リディアの♯4 が響く）–V/V–V7 ／ i–♭VI–iv7–V7（最後は A7 でニの短調へ戻る）：同じ血を分けた月と太陽。和解を選んだ姉と、拒んだ弟
    【旋律】月の動機（昇って満ち、降りて欠ける）と、それを逆さにした太陽の動機（降りて、増4度を通って昇り直す）
    【音色】暗いスーパーソウ（下支え）・サイン波のキック。10章の楽器：魔力の声（月）・星のテルミン（月）・血の脈・星の鐘（低く）。章の外から：ホルン・トロンボーン・トランペット（太陽）・ティンパニ・トレモロの弦・合唱"""
    import make_bgm as OB
    prog = ['Dm', 'F', 'Bbmaj7', 'A7', 'Dm', 'A', 'Bb', 'A7', 'Em', 'Cmaj7', 'F#7', 'B7', 'Em', 'C', 'Am7', 'A7']
    moon_d = [(q, _tpn(nn, -7), l) for q, nn, l in [(0, 'A4', 1), (1, 'E5', 1), (2, 'A5', 1), (3, 'B5', 1), (4, 'C6', 2), (6, 'B5', 1), (7, 'G5', 1), (8, 'A5', 3), (11, 'E5', 1), (12, 'F5', 2), (14, 'E5', 2)]]
    sun_d = [(16, 'A5', 1), (17, 'F5', 1), (18, 'D5', 1), (19, 'E5', 1), (20, 'G#5', 1), (21, 'A5', 3), (24, 'F5', 2), (26, 'D5', 2), (28, 'E5', 2), (30, 'C#5', 2)]
    climax = [(48, 'B5', 2), (50, 'G5', 1), (51, 'E5', 1), (52, 'C6', 2), (54, 'B5', 1), (55, 'G5', 1), (56, 'A5', 2), (58, 'C6', 2), (60, 'E5', 2), (62, 'C#5', 2)]
    moon_e = [(32 + q, _tpn(nn, 2 + 12), l) for q, nn, l in moon_d]                            # 月：テルミンが高く
    sun_e = [(32, 'B4', 2), (34, 'G4', 2), (36, 'E4', 2), (38, 'F#4', 2), (40, 'A#4', 2), (42, 'B4', 6)]   # 太陽：金管が低く長く
    mel = moon_d + sun_d + moon_e + climax

    def extra(m, b, st, cf, cn):
        for q in (0, 1.5): m.add('orgd', st + q, p_blood_pulse(0.6 if b >= 4 else 0.45))
        if b >= 4:
            m.add('orgd', st, OB.timpani(cf[0], 0.5)); m.add('orgd', st + 2.5, OB.timpani(cf[0], 0.35))
            for f in cf[:3]: m.add('org2', st, OB.tremolo(f * 2, 3.9 * m.beat, 0.25), pan=0.3)
        else:
            m.add('org2', st, OB.strings(cf[1] * 2, 3.9 * m.beat, 0.35), pan=0.3); m.add('org2', st, OB.strings(cf[2] * 2, 3.9 * m.beat, 0.3), pan=-0.3)
            if b == 0: m.add('org2', st, p_star_bell(cf[0] * 2, 0.3), pan=-0.3)
        if b >= 12: harm_choir(m, 'org2', st, cf[1] * 2, cf, 3.9 * m.beat, 0.4, 'a')
        if b % 4 == 3:
            m.add('fx', st + 2, p_rev_swell(2 * m.beat, 0.45))
            for i in range(6): m.add('orgd', st + 2.5 + i * 0.25, OB.timpani(cf[0], 0.2 + 0.06 * i))
        if b in (4, 8): m.add('orgd', st, OB.gong(0.5))
        if b == 8:
            for q, nn, l in sun_e:   # 太陽：金管が低く長く
                f = hz(nn); m.add('org1', q, OB.horns(f, l * m.beat * 0.95, 0.35), pan=-0.15); m.add('org1', q, OB.trombone(f / 2, l * m.beat * 0.95, 0.3), pan=-0.25)

    def double(m, q, f, l):
        if q < 16:   # 月（姉）：魔力の声がかすかに
            m.add('org1', q, v_ether_voice(f, l * m.beat * 0.95, 0.9, 'u' if f < hz('C5') else 'o'), pan=0.2); m.add('org1', q, v_theremin(f * 2, l * m.beat * 0.95, 0.18), pan=0.3)
        elif q < 32 or q >= 48:   # 太陽（弟）：金管が叩きつける
            m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.5), pan=-0.15); m.add('org1', q, OB.trumpet(f / 2, l * m.beat * 0.95, 0.35), pan=0.15)
            m.add('org1', q, OB.trombone(f / 4, l * m.beat * 0.95, 0.35), pan=-0.25); m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.25), pan=0.2)
        else:   # 月：テルミンが高く（太陽の金管と重なる）
            m.add('org1', q, v_theremin(f / 2, l * m.beat * 0.95, 0.4, slide=-2 if l >= 2 else 0), pan=0.3); m.add('org1', q, v_ether_voice(f / 4, l * m.beat * 0.95, 0.3, 'o'), pan=0.2)
    cfg = dict(padwave='saw', padcut=1400, leadwave='saw', lead=0.0, bright=0.6, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.24, kicks=[0, 2.5], claps=[], hat_step=0, hat=0.0,
               rev=(3.2, 6000), double=double, org1=0.45, org2=0.4, orgd=0.5, pad=0.22, fx=0.4, crash_bars=(4, 8, 12), rev_level=1.7)
    cfg.update(p or {})
    return image(112, 4, prog, mel, cfg, extra)


@song('sketch_ch10_boss12_c')
def sketch_ch10_boss12_c(p=None):
    """C 灼熱の日輪：嬰ヘの短調→嬰トの短調・12/8（付点4分の4拍子・8分＝330）・16小節。熱が満ちていく：血の脈が付点4分で休まず打ち、トロンボーンが付点のリズムで和音を叩き、2小節ごとに逆回しの風が膨らんで日輪が燃え上がる。トランペットとホルンと星のテルミンが太陽の動機を付点4分で（C♯6–A5–F♯5–G♯5–B♯5–C♯6）。9小節目で1音上へ転調し、合唱が加わる。
    【進行と感情】i–V/V（G♯7）–iv7–V7 ／ i–♭II（ナポリ）–♭VImaj7–V7 → 同じ形を嬰トの短調で（最後は C♯7 で嬰ヘの短調へ戻る）：仲間を全て失い、日輪の大剣で全てを焼き尽くそうとする若いリーダー
    【旋律】付点4分の太陽の動機、答えは長く下りる。C♯6 まで
    【音色】暗いスーパーソウ（下支え）・サイン波のキック。10章の楽器：星のテルミン・魔力の声・血の脈・逆回しの風。章の外から：トランペット・ホルン・トロンボーン・ティンパニ・トレモロの弦・合唱（後半）・銅鑼"""
    import make_bgm as OB
    prog = ['F#m', 'G#7', 'Bm7', 'C#7', 'F#m', 'G', 'Dmaj7', 'C#7', 'G#m', 'A#7', 'C#m7', 'D#7', 'G#m', 'A', 'Emaj7', 'C#7']
    r1 = [[('C#6', 3), ('A5', 3), ('F#5', 3), ('G#5', 3)], [('B#5', 3), ('C#6', 9)], [('B5', 3), ('A5', 3), ('F#5', 6)], [('E#5', 6), ('G#5', 6)],
          [('F#5', 3), ('A5', 3), ('C#6', 6)], [('B5', 6), ('G5', 3), ('D5', 3)], [('A5', 6), ('F#5', 3), ('C#5', 3)], [('E#5', 6), ('C#5', 6)]]
    rows = r1 + [[(_tpn(nn, 2), l) for nn, l in row] for row in r1[:7]] + [r1[7]]
    rows[9] = [('B5', 3), ('C#6', 9)]   # 頂点は C♯6 で止める（高すぎない）
    mel = _rows12(rows)

    def extra(m, b, st, cf, cn):
        second = b >= 8
        for q in (0, 3, 6, 9): m.add('orgd', st + q, p_blood_pulse(0.7 if q in (0, 6) else 0.5))
        for q, v in ((0, 0.5), (4.5, 0.35), (6, 0.45), (10.5, 0.35)): _brass_chord(m, st + q, cf, 1.2 * m.beat, v)   # 付点のリズムで叩く
        m.add('orgd', st, OB.timpani(cf[0], 0.55)); m.add('orgd', st + 6, OB.timpani(cf[0], 0.4))
        for f in cf[:3]: m.add('fx', st, OB.tremolo(f * 2, 11.8 * m.beat, 0.25 if not second else 0.3), pan=0.3)
        m.add('org2', st, v_ether_voice(cf[1] * 2, 11.8 * m.beat, 0.4, 'o'), pan=-0.3)
        if second: harm_choir(m, 'org2', st, cf[1] * 2, cf, 11.8 * m.beat, 0.35, 'a')
        if b % 2 == 1: m.add('fx', st + 6, p_rev_swell(6 * m.beat, 0.5))   # 日輪が燃え上がる
        if b in (0, 8): m.add('orgd', st, OB.gong(0.5))

    def double(m, q, f, l):
        m.add('org1', q, OB.trumpet(f / 2, l * m.beat * 0.95, 0.35), pan=0.15); m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.5), pan=-0.15)
        m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.3, slide=-2 if l >= 6 else 0), pan=0.25)
    cfg = dict(padwave='saw', padcut=1400, leadwave='saw', lead=0.0, bright=0.6, bass_pat=[(0, 2.8, 1), (3, 2.8, 1), (6, 2.8, 1), (9, 2.8, 1)], bass=0.24, kicks=[0, 6], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 6000), dly_beats=3, double=double, org1=0.45, org2=0.4, orgd=0.5, pad=0.22, fx=0.4, crash_bars=(8,), rev_level=1.6)
    cfg.update(p or {})
    return image(330, 12, prog, mel, cfg, extra)


# ━━━━━━━━━━ 10章ステージ12のボス（白陽）の試作・2回目（2026-11-11 開発者：「もっと怒りに満ちた感じに。対立派といえど実力行使や戦争を起こさなかったのに、今はただ理性を欠いて攻撃だけを行うような」）
# 甘い maj7 を外し、ナポリの♭II・3全音（♭V）・減和音でぶつける。休まない刻み、叫ぶように滑るテルミン、断片で何度も叩きつける太陽の動機。後半は半音上へ（息苦しさ）━━━━━━━━━━
@song('sketch_ch10_boss12_d')
def sketch_ch10_boss12_d(p=None):
    """D 理性の決壊：ホの短調→ヘの短調・168・4拍子・16小節。8分の「3＋3＋2」で、低い金管・ティンパニ・キック・血の脈が同時に叩きつける。チェロが8分で休まず刻み、トレモロの弦が途切れない。太陽の動機は最初の3音（B–G–E）だけを何度も叩きつけ、増4度（A♯）で叫ぶ。星のテルミンは大きく滑り上がる（叫び）。9小節目で半音上へ転調し、合唱が叫ぶ。
    【進行と感情】i–♭II–i–♭V（3全音）／ i–♭II–♭VI–V7 → 同じ形をヘの短調で（最後は B7 でホの短調へ戻る）：戦を起こさなかった者が、理性を失って攻撃だけを続ける
    【旋律】B5–G5–E5 の断片を2度、3度と。ナポリの F で下り、C6 で叫ぶ。最後は D♯5（導音）で頭へ
    【音色】暗いスーパーソウ（下支え）・サイン波のキック。10章の楽器：星のテルミン（叫び）・魔力の声・血の脈・逆回しの風。章の外から：トランペット・ホルン・トロンボーン・ティンパニ・戦太鼓・チェロ・トレモロの弦・合唱（後半）・銅鑼"""
    import make_bgm as OB
    prog = ['Em', 'F', 'Em', 'Bb', 'Em', 'F', 'C', 'B7', 'Fm', 'Gb', 'Fm', 'B', 'Fm', 'Gb', 'Db', 'B7']
    m1 = [(0, 'B5', 0.5), (0.5, 'G5', 0.5), (1, 'E5', 1), (2, 'B5', 0.5), (2.5, 'G5', 0.5), (3, 'E5', 1),
          (4, 'A5', 1), (5, 'G5', 0.5), (5.5, 'F5', 0.5), (6, 'E5', 2),
          (8, 'B5', 0.5), (8.5, 'G5', 0.5), (9, 'E5', 0.5), (9.5, 'F#5', 0.5), (10, 'A#5', 1), (11, 'B5', 1),
          (12, 'Bb5', 1.5), (13.5, 'A5', 0.5), (14, 'F5', 2),
          (16, 'B5', 0.5), (16.5, 'G5', 0.5), (17, 'E5', 1), (18, 'B5', 0.5), (18.5, 'G5', 0.5), (19, 'E5', 1),
          (20, 'C6', 1), (21, 'B5', 0.5), (21.5, 'A5', 0.5), (22, 'F5', 2), (24, 'E5', 1), (25, 'G5', 1), (26, 'C6', 2), (28, 'B5', 1), (29, 'A5', 0.5), (29.5, 'F#5', 0.5), (30, 'D#5', 2)]
    mel = m1 + [(32 + q, _tpn(nn, 1) if q < 28 else nn, l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        second = b >= 8
        for q, v in ((0, 0.6), (1.5, 0.5), (3, 0.5)):   # 3＋3＋2 で叩きつける
            _brass_chord(m, st + q, cf, 0.6 * m.beat, v); m.add('orgd', st + q, OB.timpani(cf[0], v)); m.add('orgd', st + q, p_blood_pulse(0.6))
        m.add('orgd', st, OB.war_drum(0.5))
        for i in range(8): m.add('org2', st + i * 0.5, OB.cello(cf[0] if i % 2 == 0 else cf[0] * 2, 0.42 * m.beat, 0.45 if i in (0, 3, 6) else 0.32), pan=-0.3)
        for f in cf[:3]: m.add('fx', st, OB.tremolo(f * 2, 3.9 * m.beat, 0.3), pan=0.3)
        if second: harm_choir(m, 'org2', st, cf[2] * 2, cf, 3.9 * m.beat, 0.4, 'a')
        if b % 4 == 3: m.add('fx', st + 2, p_rev_swell(2 * m.beat, 0.5))
        if b in (0, 8): m.add('orgd', st, OB.gong(0.55))

    def double(m, q, f, l):
        m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.35, slide=-5 if l >= 1 else -1), pan=0.25)   # 叫び
        m.add('org1', q, OB.trumpet(f / 2, l * m.beat * 0.95, 0.4), pan=0.1); m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.45), pan=-0.15)
        m.add('org1', q, OB.trombone(f / 4, l * m.beat * 0.95, 0.35), pan=-0.25)
    cfg = dict(padwave='saw', padcut=1500, leadwave='saw', lead=0.0, bright=0.65, bass_pat=[(0, 1.3, 1), (1.5, 1.3, 1), (3, 0.9, 1)], bass=0.27, kicks=[0, 1.5, 3], claps=[], hat_step=0, hat=0.0,
               rev=(2.4, 6000), double=double, org1=0.45, org2=0.4, orgd=0.5, pad=0.22, fx=0.4, crash_bars=(8,), rev_level=1.4)
    cfg.update(p or {})
    return image(168, 4, prog, mel, cfg, extra)


@song('sketch_ch10_boss12_e')
def sketch_ch10_boss12_e(p=None):
    """E 灼けつく咆哮：ハの短調→嬰ハの短調・12/8（付点4分の4拍子・8分＝360）・16小節。低音が半音ずつ沈み続ける（C–B–B♭–A–A♭–G：嘆きの低音）上で、戦太鼓とティンパニが付点4分ごとに打ち、金管の和音に半音ぶつかるトロンボーンが混じる（濁った怒り）。トランペットとホルンと星のテルミンが太陽の動機を吠え、長い音で叫ぶ。9小節目で半音上へ。
    【進行と感情】i–V–♭VII–vi°–♭VI–V–♭II（ナポリ）–V → 同じ形を嬰ハの短調で（最後は G でハの短調へ戻る）：沈んでいく理性。失った仲間への嘆きが、ただの怒りに焼けていく
    【旋律】付点4分の太陽の動機（G5–E♭5–C5–D5–F♯5–G5）。ナポリの D♭6 で叫ぶ
    【音色】暗いスーパーソウ（下支え）・サイン波のキック。10章の楽器：星のテルミン・魔力の声・血の脈・逆回しの風。章の外から：トランペット・ホルン・トロンボーン（濁り）・ティンパニ・戦太鼓・トレモロの弦・合唱（後半）・銅鑼"""
    import make_bgm as OB
    prog = ['Cm', 'G', 'Bb', 'Adim', 'Ab', 'G', 'Db', 'G', 'C#m', 'G#', 'B', 'A#dim', 'A', 'G#', 'D', 'G']
    r1 = [[('G5', 3), ('Eb5', 3), ('C5', 3), ('D5', 3)], [('F#5', 3), ('G5', 9)], [('F5', 3), ('D5', 3), ('Bb5', 6)], [('A5', 3), ('C6', 3), ('Eb5', 6)],
          [('Ab5', 6), ('G5', 3), ('Eb5', 3)], [('G5', 3), ('B5', 3), ('D5', 6)], [('Db6', 6), ('Ab5', 3), ('F5', 3)], [('B5', 6), ('G5', 6)]]
    rows = r1 + [[(_tpn(nn, 1), l) for nn, l in row] for row in r1[:7]] + [r1[7]]
    mel = _rows12(rows)

    def extra(m, b, st, cf, cn):
        second = b >= 8
        for q in (0, 3, 6, 9):
            m.add('orgd', st + q, OB.war_drum(0.5 if q in (0, 6) else 0.35)); m.add('orgd', st + q, p_blood_pulse(0.6))
            _brass_chord(m, st + q, cf, 1.2 * m.beat, 0.5 if q in (0, 6) else 0.38)
            if q in (0, 6): m.add('org2', st + q, OB.trombone(cf[0] * 2 ** (1 / 12), 1.2 * m.beat, 0.22), pan=0.25)   # 半音の濁り
        m.add('orgd', st, OB.timpani(cf[0], 0.6)); m.add('orgd', st + 6, OB.timpani(cf[0], 0.5))
        for i in range(12): m.add('org2', st + i, OB.cello(cf[0], 0.9 * m.beat, 0.4 if i % 3 == 0 else 0.28), pan=-0.3)
        for f in cf[:3]: m.add('fx', st, OB.tremolo(f * 2, 11.8 * m.beat, 0.3), pan=0.3)
        if second: harm_choir(m, 'org2', st, cf[2] * 2, cf, 11.8 * m.beat, 0.38, 'a')
        else: m.add('org2', st, v_ether_voice(cf[1] * 2, 11.8 * m.beat, 0.4, 'o'), pan=-0.3)
        if b % 2 == 1: m.add('fx', st + 6, p_rev_swell(6 * m.beat, 0.45))
        if b in (0, 8): m.add('orgd', st, OB.gong(0.55))

    def double(m, q, f, l):
        m.add('org1', q, OB.trumpet(f / 2, l * m.beat * 0.95, 0.4), pan=0.15); m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.5), pan=-0.15)
        m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.3, slide=-5 if l >= 6 else -1), pan=0.25)
    cfg = dict(padwave='saw', padcut=1500, leadwave='saw', lead=0.0, bright=0.65, bass_pat=[(0, 2.8, 1), (3, 2.8, 1), (6, 2.8, 1), (9, 2.8, 1)], bass=0.26, kicks=[0, 6], claps=[], hat_step=0, hat=0.0,
               rev=(2.6, 6000), dly_beats=3, double=double, org1=0.45, org2=0.4, orgd=0.5, pad=0.22, fx=0.4, crash_bars=(8,), rev_level=1.4)
    cfg.update(p or {})
    return image(360, 12, prog, mel, cfg, extra)


@song('sketch_ch10_boss12_f')
def sketch_ch10_boss12_f(p=None):
    """F 暴走する日輪：ニの短調→変ホの短調・176・4拍子・16小節。チェロと低い軌道の粒が16分で狂ったように回り、キックが4つ打ち、ティンパニと戦太鼓が1・3拍。和音は3全音（D→A♭）とナポリ（E♭）でぶつかり続ける。合唱と金管が太陽の動機を倍の長さで叫び、星のテルミンが大きく滑る。9小節目で半音上へ。
    【進行と感情】i–i–♭V–V7 ／ ♭II–♭vii（B♭m）–i–V7 → 同じ形を変ホの短調で（最後は A7 でニの短調へ戻る）：止まらない日輪。焼くことしか考えられない
    【旋律】太陽の動機を倍の長さで（A5–F5–D5–E5–G♯5–A5）。G♯ は ♭V（A♭）の根と重なってぶつかる。C♯6 で叫ぶ
    【音色】暗いスーパーソウ（下支え）・サイン波のキック。10章の楽器：星のテルミン（叫び）・軌道の粒（低く・16分）・血の脈・逆回しの風。章の外から：ホルン・トロンボーン・トランペット・合唱・チェロ（16分）・ティンパニ・戦太鼓・銅鑼"""
    import make_bgm as OB
    prog = ['Dm', 'Dm', 'Ab', 'A7', 'Eb', 'Bbm', 'Dm', 'A7', 'Ebm', 'Ebm', 'A', 'A#7', 'E', 'Bm', 'Ebm', 'A7']
    m1 = [(0, 'A5', 2), (2, 'F5', 2), (4, 'D5', 2), (6, 'E5', 2), (8, 'G#5', 2), (10, 'A5', 2), (12, 'A5', 4),
          (16, 'Bb5', 2), (18, 'G5', 2), (20, 'F5', 2), (22, 'C#5', 2), (24, 'D5', 1), (25, 'F5', 1), (26, 'A5', 2), (28, 'C#6', 2), (30, 'A5', 2)]
    mel = m1 + [(32 + q, _tpn(nn, 1) if q < 28 else nn, l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        second = b >= 8
        for i in range(16): m.add('org2', st + i * 0.25, OB.cello(cf[(0, 0, 2, 0)[i % 4]] * (2 if i % 8 == 6 else 1), 0.22 * m.beat, 0.38 if i % 4 == 0 else 0.26), pan=-0.3)   # 狂った刻み
        for i in range(16): m.add('pluck', st + i * 0.25, p_orbit(cf[i % 3] * 2, 0.15), pan=(-0.45, 0.45)[i % 2])
        for q in (0, 2): m.add('orgd', st + q, OB.timpani(cf[0], 0.55)); m.add('orgd', st + q, OB.war_drum(0.45))
        for q in (0, 1.5): m.add('orgd', st + q, p_blood_pulse(0.55))
        harm_choir(m, 'org2', st, cf[2] * 2, cf, 3.9 * m.beat, 0.3 if not second else 0.4, 'a')
        _brass_chord(m, st, cf, 1.8 * m.beat, 0.4); _brass_chord(m, st + 2, cf, 1.8 * m.beat, 0.35)
        if b % 4 == 3: m.add('fx', st + 2, p_rev_swell(2 * m.beat, 0.5))
        if b in (0, 8): m.add('orgd', st, OB.gong(0.55))

    def double(m, q, f, l):
        m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.35, slide=-7), pan=0.25)   # 大きく滑る叫び
        m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.5), pan=-0.15); m.add('org1', q, OB.trumpet(f / 2, l * m.beat * 0.95, 0.35), pan=0.15)
        harm_choir(m, 'org1', q, f, chord(prog[int(q // 4)]), l * m.beat * 0.95, _choir_vel(f) * 0.5, 'a')
    cfg = dict(padwave='saw', padcut=1500, leadwave='saw', lead=0.0, bright=0.65, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.26, kicks=[0, 1, 2, 3], claps=[], hat_step=0, hat=0.0,
               rev=(2.4, 6000), double=double, org1=0.45, org2=0.4, orgd=0.5, pad=0.22, fx=0.4, pluck=0.3, crash_bars=(8,), rev_level=1.4)
    cfg.update(p or {})
    return image(176, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 10章ステージ12のボス（白陽：太陽の精霊）の完成版（2026-11-11 開発者：「A（正午の陽光）の曲にハモリの合唱と月の雰囲気を足して」）━━━━━━━━━━
S12_SUN = [(0, 'F#5', 1), (1, 'D5', 1), (2, 'B4', 1), (3, 'C#5', 1), (4, 'E#5', 1), (5, 'F#5', 3), (8, 'B5', 2), (10, 'A5', 1), (11, 'G5', 1), (12, 'A#5', 2), (14, 'F#5', 2),
           (16, 'D5', 1), (17, 'F#5', 1), (18, 'B5', 2), (20, 'C6', 2), (22, 'G5', 1), (23, 'E5', 1), (24, 'F#5', 2), (26, 'D5', 1), (27, 'B4', 1), (28, 'C#5', 2), (30, 'A#4', 2)]
S12_MOON = [(0, 'A4', 1), (1, 'E5', 1), (2, 'A5', 1), (3, 'B5', 1), (4, 'C6', 2), (6, 'B5', 1), (7, 'G5', 1), (8, 'A5', 3), (11, 'E5', 1), (12, 'F5', 2), (14, 'E5', 2)]   # 5章の月の動機（イの短調）


@song('bgm_boss_ch10_s12')
def bgm_boss_ch10_s12(p=None):
    """正午の陽光（10章ステージ12のボス 白陽・太陽の精霊）：ロの短調→嬰ハの短調・136・4拍子・36小節（約64秒）。案A「正午の陽光」に、ハモリの合唱と、姉の玲月（5章の月の少女）の月の動機を足した。天体の運行（120）から2秒で切り替わる。
    【進行と感情】
      前奏 1〜4      i–i–♭VI–V7：大剣の一撃（低い金管とティンパニ）、合唱の和音、銅鑼
      太陽 5〜12     i–V/V（C♯7）–iv7–V7 ／ i–♭II（ナポリ）–♭VImaj7–V7：金管とテルミンが太陽の動機を高らかに。合唱が3声でハモる
      月 13〜20      i–IIImaj7–i–iv ／ i–IIImaj7–V/V–V7：打ち込みが引き、低い星の鐘。合唱（ウー）と弦が姉の月の動機を（昇って満ち、降りて欠ける）。2回目は金管が低く太陽の動機を重ねる（同じ血を分けた月と太陽）
      太陽 21〜28    太陽の主題を1音上（嬰ハの短調）で
      月と太陽 29〜36 i–IIImaj7–V/V–V7 ／ i–IIImaj7–V/V–IV7（F♯7 でロの短調へ戻る）：合唱（アー）が月の動機を全ての声で、金管が太陽の動機を重ねて頂点へ
    【旋律】太陽の動機（5–3–1–2–♯4–5：降りて、増4度を通って昇り直す）と、それを逆さにした姉の月の動機
    【音色】暗いスーパーソウ（下支え）・サイン波のキック。10章の楽器：星のテルミン・魔力の声・血の脈・星の鐘（低く）・逆回しの風。章の外から：ホルン・トロンボーン・トランペット・ティンパニ・トレモロの弦・弦の合奏・合唱・銅鑼"""
    import make_bgm as OB
    prog = (['Bm', 'Bm', 'G', 'F#7'] + ['Bm', 'C#7', 'Em7', 'F#7', 'Bm', 'C', 'Gmaj7', 'F#7'] + ['Bm', 'Dmaj7', 'Bm', 'Em', 'Bm', 'Dmaj7', 'C#7', 'F#7']
            + ['C#m', 'D#7', 'F#m7', 'G#7', 'C#m', 'D', 'Amaj7', 'F#7'] + ['C#m', 'Emaj7', 'D#7', 'G#7', 'C#m', 'Emaj7', 'D#7', 'F#7'])
    moon_b = [(q, _tpn(nn, 2), l) for q, nn, l in S12_MOON]
    moon_c = [(q, _tpn(nn, 4), l) for q, nn, l in S12_MOON]
    moon_c_end = moon_c[:-2] + [(12, 'C#6', 2), (14, 'A#5', 2)]   # 最後は F♯7 に合わせてロの短調へ
    mel = ([(16 + q, nn, l) for q, nn, l in S12_SUN] + [(48 + q, nn, l) for q, nn, l in moon_b] + [(64 + q, nn, l) for q, nn, l in moon_b]
           + [(80 + q, _tpn(nn, 2) if q < 28 else nn, l) for q, nn, l in S12_SUN] + [(112 + q, nn, l) for q, nn, l in moon_c] + [(128 + q, nn, l) for q, nn, l in moon_c_end])
    sun_low = [(0, 7, 2), (2, 3, 2), (4, 0, 2), (6, 2, 2), (8, 6, 2), (10, 7, 6)]   # 太陽の動機（根からの半音）：金管が低く長く

    def extra(m, b, st, cf, cn):
        moon, last = 12 <= b < 20, b >= 28
        if moon:   # 月：打ち込みが引く
            m.add('orgd', st, OB.timpani(cf[0], 0.4)); m.add('orgd', st, p_blood_pulse(0.5))
            for j, f in enumerate(cf[:3]): m.add('org2', st, OB.strings(f * 2, 3.9 * m.beat, 0.3), pan=(-0.3, 0.0, 0.3)[j])
            if b % 2 == 0: m.add('org2', st, p_star_bell(cf[0] * 2, 0.3), pan=-0.3)
        else:
            for q, v in ((0, 0.55), (2.5, 0.45)): _brass_chord(m, st + q, cf, 0.5 * m.beat, v * (0.85 if last else 1)); m.add('orgd', st + q, OB.timpani(cf[0], v + 0.05))   # 大剣の一撃
            for q in (0, 1.5): m.add('orgd', st + q, p_blood_pulse(0.6))
            for f in cf[:3]: m.add('fx', st, OB.tremolo(f * 2, 3.9 * m.beat, 0.28), pan=0.3)
        if b < 4: harm_choir(m, 'org1', st, cf[2] * 2, cf, 3.9 * m.beat, 0.7, 'a')
        if b in (16, 28, 32):   # 太陽の動機を金管が低く（月と重なる）
            root = hz(('B3', 'C#4', 'C#4')[(16, 28, 32).index(b)])
            for q, k, l in sun_low:
                f = root * 2 ** (k / 12); m.add('org2', st + q, OB.horns(f, l * m.beat * 0.95, 0.38), pan=-0.15); m.add('org2', st + q, OB.trombone(f / 2, l * m.beat * 0.95, 0.32), pan=-0.25)
        if b % 4 == 3 and not moon:
            m.add('fx', st + 2, p_rev_swell(2 * m.beat, 0.5))
            for i in range(6): m.add('orgd', st + 2.5 + i * 0.25, OB.timpani(cf[0], 0.2 + 0.06 * i))
        if b in (0, 20, 28): m.add('orgd', st, OB.gong(0.5))

    def double(m, q, f, l):
        tones = chord(prog[int(q // 4)])
        if 48 <= q < 80 or q >= 112:   # 月の動機：合唱と弦（1オクターブ下）
            first = q < 64
            harm_choir(m, 'org1', q, f / 2, tones, l * m.beat * 0.95, _choir_vel(f / 2) * (0.55 if first else 0.5 if q < 112 else 0.6), 'u' if q < 112 else 'a')
            m.add('org1', q, OB.strings(f / 2, l * m.beat * 0.95, 0.35), pan=0.2); m.add('org1', q, v_ether_voice(f / 2, l * m.beat * 0.95, 0.4, 'u'), pan=-0.2)
            return
        m.add('org1', q, v_theremin(f, l * m.beat * 0.95, 0.3, slide=-2 if l >= 2 else 0), pan=0.2)
        m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.45), pan=-0.15); m.add('org1', q, OB.trumpet(f / 2, l * m.beat * 0.95, 0.32), pan=0.15)
        m.add('org1', q, OB.trombone(f / 4, l * m.beat * 0.95, 0.3), pan=-0.25)
        harm_choir(m, 'org1', q, f / 2, tones, l * m.beat * 0.95, _choir_vel(f / 2) * 0.4, 'a')   # ハモリの合唱
    cfg = dict(padwave='saw', padcut=1400, leadwave='saw', lead=0.0, bright=0.6, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.25, kicks=[0, 2.5], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 6000), double=double, org1=0.45, org2=0.4, orgd=0.5, pad=0.22, fx=0.4, crash_bars=(4, 20, 28), rev_level=1.6)
    cfg.update(p or {})
    return image(136, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 11章（大戦跡地・英霊）の楽器（2026-11-11 案）：昔の大戦の跡。英霊（水色の光をまとった骸骨）が、倒れても魂が残って起き上がる。死者を操る半魔族の宰相、呼び出される三英傑。
# 古い時代の楽器（手回しの弦）と、鎮魂（鐘・葬送の小太鼓）と、亡霊（合唱・遠いラッパ・骨）。10章（テルミン・魔力の声・星の鐘・軌道の粒・血の脈）と9章（角笛・巨木の笛・大地の太鼓・低い弦）の楽器は使わない ━━━━━━━━━━
def v_hurdy(f, dur, vel=1.0, drone=True):
    """手回しの弦（ハーディ・ガーディ）：木の輪が弦をこする、鼻にかかったざらつく音。大戦の頃の古い楽器。drone で下に5度の持続音（低い弦2本）"""
    n = int((dur + 0.4) * SR); t = np.arange(n) / SR
    wob = 1 + 0.003 * np.sin(2 * np.pi * 5.0 * t) * np.clip((t - 0.2) / 0.5, 0, 1) + 0.0015 * np.sin(2 * np.pi * 0.7 * t)
    x = saw(f * wob, n) * 0.6 + square(f * wob * 1.002, n, 0.3) * 0.25
    y = bp(x, 600, 1100) * 1.0 + bp(x, 1400, 2300) * 0.35 + lowpass(x, 450, 0.7) * 0.6
    rasp = bp(noise(n), f * 3, min(f * 9, 4000)) * (0.5 + 0.5 * np.abs(np.sin(2 * np.pi * 9 * t)))   # 輪がこする音
    y = y + rasp * 0.06
    if drone:
        d = f
        while d > hz('D3'): d /= 2
        y = y + lowpass(saw(d * 0.999, n) + saw(d * 1.5, n) * 0.7, 900, 0.7) * 0.35
    y = tame(y, 6)
    return y / (np.abs(y).max() + 1e-9) * adsr(n, 0.05, 0.3, 0.9, 0.3, dur) * vel


def v_specter_choir(f, dur, vel=1.0, vowel='o'):
    """英霊の合唱：低い男声の亡霊。息の多い冷たい声で、歌い終わりに音程がわずかに沈む（ため息）。歌い出しは逆回しの息から"""
    n = int((dur + 0.8) * SR); t = np.arange(n) / SR
    sag = 1 - 0.012 * np.clip((t - dur) / 0.6, 0, 1)
    x = sum(saw(f * sag * d, n) for d in (0.994, 1.0, 1.005)) / 3
    fm = {'u': ((220, 380), (550, 800)), 'o': ((330, 520), (700, 950)), 'a': ((550, 800), (1000, 1250))}[vowel]
    y = bp(x, *fm[0]) * 1.0 + bp(x, *fm[1]) * 0.4
    breath = bp(noise(n), fm[0][0], fm[1][1]) * 0.18
    y = (y + breath) * (1 + 0.1 * np.sin(2 * np.pi * 0.35 * t + rng.uniform(0, 6.3)))
    y = tame(y, 6)
    return y / (np.abs(y).max() + 1e-9) * adsr(n, 0.7, 0.5, 0.85, 0.7, dur) * vel


def p_requiem_bell(f, vel=1.0, dur=5.0):
    """鎮魂の鐘：低い教会の大鐘。うなり（0.5倍）・短3度（1.2倍）・5度・8度の、鐘らしい倍音。高い音は鳴らさない（G4 まで。高い鐘は浮く）"""
    while f > hz('G4'): f /= 2
    n = int(dur * SR); t = np.arange(n) / SR
    x = np.zeros(n)
    for r, a, d in ((0.5, 0.6, 0.5), (1.0, 1.0, 0.35), (1.2, 0.5, 0.25), (1.5, 0.3, 0.2), (2.0, 0.35, 0.15), (2.51, 0.12, 0.08)):
        x += np.sin(2 * np.pi * f * r * t * rng.uniform(0.999, 1.001)) * np.exp(-t / (dur * d)) * a
    x += bp(noise(n), 300, 1500) * np.exp(-t / 0.02) * 0.3   # 打つ音
    x = tame(lowpass(x, 2400, 0.7), 8)
    x[:128] *= np.linspace(0, 1, 128)
    return x / (np.abs(x).max() + 1e-9) * vel


def p_rust_drum(vel=1.0, roll=False):
    """錆びた軍鼓：響き線のゆるんだ、こもった葬送の小太鼓。roll で短い連打（ザラッ）"""
    def hit(v):
        n = int(0.35 * SR); t = np.arange(n) / SR
        x = np.sin(2 * np.pi * 170 * (1 + 0.3 * np.exp(-t / 0.01)) * t) * np.exp(-t / 0.06) * 0.8
        x += bp(noise(n), 700, 2600) * np.exp(-t / 0.11) * 0.55   # ゆるんだ響き線
        return lowpass(x, 2200, 0.7) * v
    if not roll: return tame(hit(1.0), 6) * vel
    n = int(0.5 * SR); x = np.zeros(n)
    for i in range(8):
        k = int(i * 0.045 * SR); h = hit(0.4 + 0.08 * i); x[k:k + len(h)] += h[:n - k]
    return tame(x, 6) / (np.abs(x).max() + 1e-9) * vel


def p_funeral_drum(vel=1.0):
    """葬送の大太鼓：布をかぶせた低い太鼓。ドン、と重く短く"""
    n = int(0.9 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * np.cumsum(58 * (1 + 0.6 * np.exp(-t / 0.02))) / SR) * np.exp(-t / 0.28)
    x += lowpass(noise(n), 400, 0.7) * np.exp(-t / 0.03) * 0.3
    return hp(np.tanh(x * 1.3), 30, 2) / 1.0 * vel


def p_ghost_bugle(f, dur, vel=1.0):
    """亡霊のラッパ：遠くで鳴る古い軍のラッパ。少し低くずれて揺れ、息の音が混じる（倍音の音だけで吹く呼び声に）"""
    n = int((dur + 0.5) * SR); t = np.arange(n) / SR
    g = f * (1 - 0.01 * np.exp(-t / 0.06)) * (1 + 0.004 * np.sin(2 * np.pi * 4.2 * t) * np.clip((t - 0.25) / 0.4, 0, 1)) * 0.997
    x = saw(g, n)
    env = adsr(n, 0.04, 0.3, 0.8, 0.35, dur)
    y = lowpass(x, 700 + 1600 * env, 0.9) * env
    y += bp(noise(n), 900, 2500) * env * 0.05
    y = tame(y, 8)
    return y / (np.abs(y).max() + 1e-9) * vel


def p_bones(vel=1.0, n_hits=3):
    """骨の鳴子：乾いた骨がカタカタと（英霊が起き上がる音）。低めの木のような鳴りで、耳に刺さる帯は抑える（2026-11-11 開発者：「目立つので、ちょうど良い低さに」）"""
    n = int(0.4 * SR); x = np.zeros(n)
    for i in range(n_hits):
        k = int((i * 0.05 + rng.uniform(0, 0.01)) * SR); m = int(0.05 * SR); t = np.arange(m) / SR
        h = (bp(noise(m), 250, 900) * 0.6 + np.sin(2 * np.pi * rng.uniform(330, 440) * t) * 0.7) * np.exp(-t / 0.012) * (1 - 0.2 * i)
        x[k:k + m] += h[:n - k]
    return tame(lowpass(x, 1500, 0.7), 8) / (np.abs(x).max() + 1e-9) * vel * 0.7


def harm_specter(m, track, q, f, tones, dur, vel=1.0, vowel='o'):
    """英霊の合唱を3声でハモらせる：上＝f、その下に和音の音を2つ。声ごとに左右と歌い出しを少しずらす"""
    a = _tone_below(f, tones); t = _tone_below(a, tones); sec = 1 / m.beat
    m.add(track, q, v_specter_choir(f, dur, 0.55 * vel, vowel), pan=0.25)
    m.add(track, q + 0.015 * sec, v_specter_choir(a, dur, 0.5 * vel, vowel), pan=-0.25)
    m.add(track, q + 0.025 * sec, v_specter_choir(t, dur, 0.5 * vel, 'u' if vowel != 'u' else 'o'), pan=0.05)


@song('sketch_ch11_instruments')
def sketch_ch11_instruments(p=None):
    """11章の楽器の紹介：ニのドリア・72・4拍子・16小節。2小節ずつ、手回しの弦（5度の持続音と旋律）→ 英霊の合唱 → 鎮魂の鐘と葬送の太鼓 → 錆びた軍鼓の行進 → 亡霊のラッパの呼び声 → 骨の鳴子（起き上がる）、最後の4小節で全部が一緒に（死者の行進）。
    和音は空5度と古い旋法（ドリア：明るい6度 B と、暗い短3度）。半音で沈む動きを時々"""
    prog = ['Dm', 'C', 'Dm', 'Am', 'Dm', 'C', 'Bb', 'A', 'Dm', 'G', 'Dm', 'A', 'Dm', 'C', 'Bb', 'A']
    mel = [(0, 'D5', 1), (1, 'E5', 1), (2, 'F5', 1.5), (3.5, 'E5', 0.5), (4, 'G5', 2), (6, 'E5', 1), (7, 'C5', 1),
           (48, 'D5', 1), (49, 'E5', 1), (50, 'F5', 1.5), (51.5, 'G5', 0.5), (52, 'A5', 2), (54, 'B5', 1), (55, 'A5', 1),
           (56, 'Bb5', 1.5), (57.5, 'A5', 0.5), (58, 'G5', 1), (59, 'F5', 1), (60, 'E5', 2), (62, 'C#5', 2)]

    def extra(m, b, st, cf, cn):
        allx = b >= 12
        k = 1.0 if allx else 2.2   # 1つずつ鳴らす所は大きく
        if 2 <= b < 4 or allx: harm_specter(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 1.2, 'o')   # 3声でハモる（上の声は D5 あたり）
        if 4 <= b < 6 or allx:
            m.add('org2', st, p_requiem_bell(cf[0], 0.5 * k), pan=-0.3)
            if not allx: m.add('org2', st + 2, p_requiem_bell(cf[2], 0.8), pan=0.3); m.add('org2', st, v_specter_choir(cf[0], 3.9 * m.beat, 0.3, 'u'), pan=0.0)
            m.add('orgd', st, p_funeral_drum(0.9 * min(k, 1.5))); m.add('orgd', st + 2, p_funeral_drum(0.7 * min(k, 1.5)))
        if 6 <= b < 8 or allx:
            for q, v in ((0, 0.8), (1, 0.5), (1.5, 0.4), (2, 0.7), (3, 0.5)): m.add('orgd', st + q, p_rust_drum(v * k), pan=0.15)
            m.add('orgd', st + 3.5, p_rust_drum(0.5 * k, roll=True), pan=0.15)
        if 8 <= b < 10:
            for q, nn, l in ((0, 'D4', 1), (1, 'A4', 1), (2, 'D5', 2)) if b == 8 else ((0, 'F#4', 0.5), (0.5, 'A4', 0.5), (1, 'D5', 1), (2, 'A4', 2)):
                m.add('org1', st + q, p_ghost_bugle(hz(nn), l * m.beat * 0.95, 0.6), pan=0.35)
        if 10 <= b < 12 or allx:
            for q in (1, 2.5, 3.25): m.add('orgd', st + q, p_bones(0.5 * k), pan=(-0.4, 0.4, 0.0)[int(q) % 3])

    def double(m, q, f, l): m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.55), pan=0.1)
    cfg = dict(padwave='saw', padcut=900, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 3.8, 1)], bass=0.2, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 5000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.15, crash_bars=(), rev_level=2.0)
    cfg.update(p or {})
    return image(72, 4, prog, mel, cfg, extra)


# ── 11章の舞台ごとの見本（音のイメージ。開発者の確認待ち）──
@song('sketch_ch11_field')
def sketch_ch11_field(p=None):
    """見本1 戦跡の野（ステージ1・2・9 錆びた剣の野・骨の原・封印の戦場）：ホのエオリア・112・6/8（付点4分＝112）・8小節。死者の行進：葬送の大太鼓と錆びた軍鼓が付点のはずみで、手回しの弦が5度の持続音の上で古い戦の歌を。英霊の合唱が空5度で、骨の鳴子が時々（起き上がる）"""
    prog = ['Em', 'D', 'Em', 'Bm', 'C', 'D', 'Em', 'B']
    mel = [(0, 'B4', 1), (1, 'E5', 0.5), (1.5, 'F#5', 0.5), (2, 'G5', 1), (3, 'F#5', 1), (4, 'D5', 1), (5, 'E5', 0.5), (5.5, 'F#5', 0.5), (6, 'A5', 2),
           (8, 'G5', 1), (9, 'F#5', 0.5), (9.5, 'E5', 0.5), (10, 'D5', 1), (11, 'B4', 1), (12, 'E5', 1.5), (13.5, 'G5', 0.5), (14, 'F#5', 2)]
    mel = mel + [(16 + q, nn, l) for q, nn, l in mel[:9]] + [(26, 'B5', 1), (27, 'A5', 1), (28, 'G5', 1.5), (29.5, 'F#5', 0.5), (30, 'D#5', 2)]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 0.9), (2, 0.6)): m.add('orgd', st + q, p_funeral_drum(v))
        for q, v in ((0, 0.6), (1, 0.35), (1.5, 0.45), (2, 0.55), (3, 0.35), (3.5, 0.45)): m.add('orgd', st + q, p_rust_drum(v), pan=0.15)
        harm_specter(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 0.9, 'o')
        if b % 2 == 1: m.add('orgd', st + 3, p_bones(0.45), pan=(-0.4, 0.4)[b // 2 % 2])

    def double(m, q, f, l): m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.6), pan=0.1)
    cfg = dict(padwave='saw', padcut=900, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 1.4, 1), (2, 1.4, 1)], bass=0.22, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.15, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(112, 4, prog, mel, cfg, extra)


@song('sketch_ch11_grave')
def sketch_ch11_grave(p=None):
    """見本2 霧の墓地・呪いの鐘楼（ステージ6・10）：ハの短調・66・3拍子・8小節。霧の中の鎮魂歌：鎮魂の鐘が小節の頭で低く、英霊の合唱が長く歌い、遠くで亡霊のラッパが倍音だけの呼び声。低音が半音ずつ沈む（死者を操る力）"""
    prog = ['Cm', 'G', 'Bb', 'F', 'Ab', 'Fm', 'G', 'G']
    mel = [(0, 'G5', 2), (2, 'Eb5', 1), (3, 'D5', 3), (6, 'F5', 2), (8, 'D5', 1), (9, 'C5', 3), (12, 'Eb5', 2), (14, 'Ab5', 1), (15, 'G5', 2), (17, 'F5', 1), (18, 'D5', 3), (21, 'B4', 3)]

    def extra(m, b, st, cf, cn):
        m.add('org2', st, p_requiem_bell(cf[0], 0.5), pan=-0.3)
        m.add('orgd', st, p_funeral_drum(0.6))
        if b in (1, 5):
            for q, nn, l in ((0, 'G4', 1), (1, 'C5', 1), (2, 'G4', 2)): m.add('org2', st + 1 + q, p_ghost_bugle(hz(nn), l * m.beat * 0.95, 0.35), pan=0.45)

    def double(m, q, f, l):
        harm_specter(m, 'org1', q, f / 2, chord(prog[int(q // 3)]), l * m.beat * 0.95, 1.3, 'o' if f < hz('F5') else 'a')
        m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.25, drone=False), pan=0.2)
    cfg = dict(padwave='saw', padcut=800, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 2.8, 1)], bass=0.22, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(4.0, 5000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, crash_bars=(), rev_level=2.2)
    cfg.update(p or {})
    return image(66, 3, prog, mel, cfg, extra)


# ━━━━━━━━━━ 11章ステージ1・2・9（錆びた剣の野・骨の原・封印の戦場）の試作：錆びた剣と鎧が散らばる野、白い骨が埋まった原、巨大なクレーターの戦場。
# 11章の決まり（2026-11-11 開発者）：全員がそろって鳴る統率のとれた合奏（過去の英雄の軍）。曲の中で楽器が少しずつ加わる（倒れた英霊が蘇って増える）━━━━━━━━━━
@song('sketch_ch11_field_a')
def sketch_ch11_field_a(p=None):
    """A 死者の行進：ホのエオリア・100・4拍子・16小節。錆びた軍鼓だけの行進から始まり、2小節ごとに蘇るように楽器が加わる：葬送の大太鼓と手回しの弦の5度の持続音 → 手回しの弦の古い戦の歌 → 骨の鳴子 → 英霊の合唱（3声）→ 亡霊のラッパの答えと鎮魂の鐘。最後は全員がそろって行進する。
    【進行と感情】i–♭VII–i–v ／ ♭VI–♭VII–i–V ／ i–♭VII–♭VI–v ／ iv–V–i–V：錆びた剣の野を、昔の軍が隊列を組んで進む
    【旋律】B4→E5→G5 の付点の戦の歌（見本「戦跡の野」の旋律）。後半は C6 まで上がり、D♯5→B4 で頭へ
    【音色】手回しの弦（旋律と持続音）・英霊の合唱（3声）・錆びた軍鼓・葬送の大太鼓・骨の鳴子・亡霊のラッパ・鎮魂の鐘"""
    prog = ['Em', 'D', 'Em', 'Bm', 'C', 'D', 'Em', 'B', 'Em', 'D', 'C', 'Bm', 'Am', 'B', 'Em', 'B']
    mel = [(16, 'B4', 1), (17, 'E5', 0.5), (17.5, 'F#5', 0.5), (18, 'G5', 1), (19, 'F#5', 1), (20, 'D5', 1), (21, 'E5', 0.5), (21.5, 'F#5', 0.5), (22, 'A5', 2),
           (24, 'G5', 1), (25, 'F#5', 0.5), (25.5, 'E5', 0.5), (26, 'D5', 1), (27, 'B4', 1), (28, 'E5', 1.5), (29.5, 'G5', 0.5), (30, 'F#5', 2),
           (32, 'E5', 1), (33, 'G5', 1), (34, 'B5', 2), (36, 'A5', 1), (37, 'F#5', 1), (38, 'D5', 2), (40, 'E5', 1), (41, 'G5', 1), (42, 'C6', 2), (44, 'B5', 1.5), (45.5, 'A5', 0.5), (46, 'F#5', 2),
           (48, 'A5', 1), (49, 'G5', 0.5), (49.5, 'F#5', 0.5), (50, 'E5', 2), (52, 'D#5', 1), (53, 'F#5', 1), (54, 'B5', 2), (56, 'G5', 1.5), (57.5, 'F#5', 0.5), (58, 'E5', 2), (60, 'F#5', 1), (61, 'D#5', 1), (62, 'B4', 2)]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 0.6), (1, 0.35), (1.5, 0.45), (2, 0.55), (3, 0.35), (3.5, 0.45)): m.add('orgd', st + q, p_rust_drum(v * (2.2 if b < 4 else 1.3 if b < 8 else 0.9)), pan=0.15)
        if b < 4: m.add('org2', st, v_hurdy(cf[0], 3.9 * m.beat, 1.2), pan=-0.1)
        if b >= 2:
            for q, v in ((0, 0.9), (2, 0.6)): m.add('orgd', st + q, p_funeral_drum(v * (1.4 if b < 8 else 1)))
        if b >= 6 and b % 2 == 1: m.add('orgd', st + 3, p_bones(0.5), pan=(-0.4, 0.4)[b // 2 % 2])
        if b >= 8: harm_specter(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 0.6 if b < 12 else 0.45, 'o')
        if b >= 12:
            for q, k, l in ((2, 0, 0.5), (2.5, 2, 0.5), (3, 0, 1)): m.add('org2', st + q, p_ghost_bugle(cf[k] * 2 if cf[k] * 2 < hz('E5') else cf[k], l * m.beat * 0.95, 0.3), pan=0.4)   # ラッパの答え
            m.add('org2', st, p_requiem_bell(cf[0], 0.3), pan=-0.35)

    def double(m, q, f, l): m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.8 if q < 32 else 0.6 if q < 48 else 0.5), pan=0.1)
    cfg = dict(padwave='saw', padcut=900, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 1.4, 1), (2, 1.4, 1)], bass=0.22, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.15, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(100, 4, prog, mel, cfg, extra)


@song('sketch_ch11_field_b')
def sketch_ch11_field_b(p=None):
    """B 号令と応答：ハの短調・12/8（付点4分の4拍子・8分＝300）・16小節。亡霊のラッパが号令を吹き、英霊の合唱が全員そろって同じリズムで答える（統率のとれた軍）。4小節ごとに加わる：大太鼓と軍鼓の付点の行進 → 手回しの弦の旋律 → 骨の鳴子と鎮魂の鐘 → 合唱が旋律を3声でハモる。
    【進行と感情】i–♭VII–♭VI–V ／ i–♭VII–iv–V ／ ♭VI–♭VII–i–V ／ iv–♭II（ナポリ）–V–V：骨の原に眠っていた軍勢が、号令で起き上がる
    【旋律】付点4分の「長・短」で上がる戦の歌。C6 まで、最後は B4（導音）で頭へ
    【音色】亡霊のラッパ（号令）・英霊の合唱（応答と3声）・手回しの弦・葬送の大太鼓・錆びた軍鼓・骨の鳴子・鎮魂の鐘"""
    prog = ['Cm', 'Bb', 'Ab', 'G', 'Cm', 'Bb', 'Fm', 'G', 'Ab', 'Bb', 'Cm', 'G', 'Fm', 'Db', 'G', 'G']
    r = [[('G4', 3), ('C5', 3), ('Eb5', 6)], [('D5', 3), ('F5', 3), ('Bb4', 6)], [('C5', 3), ('Eb5', 3), ('Ab5', 6)], [('G5', 9), ('D5', 3)],
         [('Eb5', 3), ('G5', 3), ('C6', 6)], [('Bb5', 3), ('F5', 3), ('D5', 6)], [('C5', 3), ('F5', 3), ('Ab5', 6)], [('G5', 6), ('B4', 6)],
         [('C5', 3), ('Eb5', 3), ('Ab5', 6)], [('Bb5', 3), ('F5', 3), ('D5', 6)], [('Eb5', 3), ('G5', 3), ('C6', 6)], [('B5', 6), ('G5', 6)],
         [('Ab5', 3), ('F5', 3), ('C5', 6)], [('Db5', 3), ('F5', 3), ('Ab5', 6)], [('G5', 6), ('F5', 3), ('D5', 3)], [('D5', 6), ('B4', 6)]]
    mel = [n for n in _rows12(r) if n[0] >= 48]

    def extra(m, b, st, cf, cn):
        for q, nn in ((0, 0), (1.5, 2), (3, 0), (4.5, 0)):   # 号令（小節の前半）
            f = cf[nn] * 2
            while f > hz('C5'): f /= 2
            m.add('org2', st + q, p_ghost_bugle(f * 2 if q == 3 else f, 1.3 * m.beat, 0.6 if b < 4 else 0.4), pan=0.4)
        for q in (6, 7.5, 9):   # 全員そろって応答
            for j, f in enumerate(cf): m.add('org2', st + q, v_specter_choir(f * 2 if j else f, 1.3 * m.beat, 0.6 if b < 4 else 0.4, 'a'), pan=(-0.3, 0.0, 0.3)[j])
        for q, v in ((0, 0.9), (6, 0.7)): m.add('orgd', st + q, p_funeral_drum(v))
        for q, v in ((0, 0.55), (2, 0.3), (3, 0.45), (5, 0.3), (6, 0.55), (8, 0.3), (9, 0.45), (10, 0.35), (11, 0.3)): m.add('orgd', st + q, p_rust_drum(v), pan=0.15)
        if b >= 8:
            if b % 2 == 1: m.add('orgd', st + 9, p_bones(0.5), pan=(-0.4, 0.4)[b // 2 % 2])
            if b % 2 == 0: m.add('org2', st, p_requiem_bell(cf[0], 0.4), pan=-0.35)

    def double(m, q, f, l):
        m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.6), pan=0.1)
        if q >= 144: harm_specter(m, 'org1', q, f / 2, chord(prog[int(q // 12)]), l * m.beat * 0.95, 0.5, 'o')
    cfg = dict(padwave='saw', padcut=900, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 2.8, 1), (6, 2.8, 1)], bass=0.22, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5000), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.15, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(300, 12, prog, mel, cfg, extra)


@song('sketch_ch11_field_c')
def sketch_ch11_field_c(p=None):
    """C 封印の戦場の輪唱：イの短調・116・4拍子・16小節。低音が A→G→F→E と沈む嘆き（ラメント）の上で、手回しの弦が4小節の戦の歌を、5小節目から英霊の合唱が2拍遅れの輪唱で同じ歌を追う（次々と蘇る英霊）。太鼓も大太鼓 → 軍鼓 → 骨の鳴子と鐘の順に加わり、13小節目から全員で同じ歌をそろえて（3声の合唱とラッパ）。
    【進行と感情】i–♭VII–♭VI–V（ラメント）×2 ／ iv–i–♭II（ナポリ）–V ／ i–♭VII–♭VI–V：巨大なクレーターの戦場に、昔の軍が次々と蘇って並ぶ
    【旋律】E5→A5→C6 と昇り、G♯5→E5 で下りる戦の歌。9〜12小節は B♭（ナポリ）を通る別の歌
    【音色】手回しの弦（歌）・英霊の合唱（輪唱と3声）・亡霊のラッパ（最後）・葬送の大太鼓・錆びた軍鼓・骨の鳴子・鎮魂の鐘"""
    prog = ['Am', 'G', 'F', 'E', 'Am', 'G', 'F', 'E', 'Dm', 'Am', 'Bb', 'E', 'Am', 'G', 'F', 'E']
    theme = [(0, 'E5', 1), (1, 'A5', 1), (2, 'C6', 2), (4, 'B5', 1), (5, 'G5', 1), (6, 'D5', 2), (8, 'C5', 1), (9, 'F5', 1), (10, 'A5', 1.5), (11.5, 'G5', 0.5), (12, 'G#5', 2), (14, 'E5', 2)]
    other = [(32, 'D5', 1), (33, 'F5', 1), (34, 'A5', 2), (36, 'C6', 1.5), (37.5, 'B5', 0.5), (38, 'A5', 2), (40, 'Bb5', 1), (41, 'A5', 1), (42, 'F5', 2), (44, 'G#5', 2), (46, 'B5', 2)]
    mel = theme + [(16 + q, nn, l) for q, nn, l in theme] + other + [(48 + q, nn, l) for q, nn, l in theme]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 0.9), (2, 0.6)): m.add('orgd', st + q, p_funeral_drum(v))
        if b >= 4:
            for q, v in ((0, 0.5), (1, 0.3), (1.5, 0.4), (2, 0.5), (3, 0.3), (3.5, 0.4)): m.add('orgd', st + q, p_rust_drum(v), pan=0.15)
        if b >= 8:
            if b % 2 == 1: m.add('orgd', st + 3, p_bones(0.5), pan=(-0.4, 0.4)[b // 2 % 2])
            if b % 2 == 0: m.add('org2', st, p_requiem_bell(cf[0], 0.4), pan=-0.35)
            if b < 12: harm_specter(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 0.8, 'o')
        if b < 4: m.add('org2', st, v_hurdy(cf[0], 3.9 * m.beat, 0.8), pan=-0.2)

    def double(m, q, f, l):
        m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.9 if q < 16 else 0.6), pan=0.1)
        if 16 <= q < 32: m.add('org1', q + 2, v_specter_choir(f / 2, l * m.beat * 0.95, 0.7, 'o'), pan=-0.3)   # 輪唱
        if q >= 48:
            harm_specter(m, 'org1', q, f / 2, chord(prog[int(q // 4)]), l * m.beat * 0.95, 0.6, 'o')
            if l >= 2: m.add('org1', q, p_ghost_bugle(f / 2, l * m.beat * 0.95, 0.3), pan=0.4)
    cfg = dict(padwave='saw', padcut=900, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.15, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(116, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 11章ステージ1・2・9（戦跡の野）の完成版（2026-11-11 開発者が案A を選んだ）━━━━━━━━━━
F11_PROG = ['Em', 'D', 'Em', 'Bm', 'C', 'D', 'Em', 'B', 'Em', 'D', 'C', 'Bm', 'Am', 'B', 'Em', 'B']
F11_THEME = [(0, 'B4', 1), (1, 'E5', 0.5), (1.5, 'F#5', 0.5), (2, 'G5', 1), (3, 'F#5', 1), (4, 'D5', 1), (5, 'E5', 0.5), (5.5, 'F#5', 0.5), (6, 'A5', 2),
             (8, 'G5', 1), (9, 'F#5', 0.5), (9.5, 'E5', 0.5), (10, 'D5', 1), (11, 'B4', 1), (12, 'E5', 1.5), (13.5, 'G5', 0.5), (14, 'F#5', 2)]
F11_SECOND = [(0, 'E5', 1), (1, 'G5', 1), (2, 'B5', 2), (4, 'A5', 1), (5, 'F#5', 1), (6, 'D5', 2), (8, 'E5', 1), (9, 'G5', 1), (10, 'C6', 2), (12, 'B5', 1.5), (13.5, 'A5', 0.5), (14, 'F#5', 2),
              (16, 'A5', 1), (17, 'G5', 0.5), (17.5, 'F#5', 0.5), (18, 'E5', 2), (20, 'D#5', 1), (21, 'F#5', 1), (22, 'B5', 2), (24, 'G5', 1.5), (25.5, 'F#5', 0.5), (26, 'E5', 2), (28, 'F#5', 1), (29, 'D#5', 1), (30, 'B4', 2)]


@song('bgm_battle_ch11_field')
def bgm_battle_ch11_field(p=None):
    """死者の行進（11章ステージ1・2・9 錆びた剣の野・骨の原・封印の戦場）：ホのエオリア・100・4拍子・28小節（約67秒）。案A「死者の行進」。錆びた軍鼓だけの行進から始まり、蘇るように楽器が加わって、最後は全員がそろって行進する（倒れた英霊が蘇って増える）。頭へ戻ると、また軍鼓から蘇り直す。
    【進行と感情】i–♭VII–i–v ／ ♭VI–♭VII–i–V ／ i–♭VII–♭VI–v ／ iv–V–i–V：昔の軍が隊列を組んで、錆びた剣の野を進む
    【区切り】
      蘇り 1〜4     錆びた軍鼓と手回しの弦の5度の持続音 → 葬送の大太鼓
      戦の歌 5〜8   手回しの弦が古い戦の歌（B4→E5→G5 の付点）
      隊列 9〜16    骨の鳴子（起き上がる）、英霊の合唱（3声）の和音。13小節目から亡霊のラッパの答えと鎮魂の鐘
      全軍 17〜28   合唱も戦の歌を3声で、ラッパと鐘も一緒に。全員がそろって行進し、D♯5→B4 で頭へ
    【音色】手回しの弦（旋律と持続音）・英霊の合唱（3声）・錆びた軍鼓・葬送の大太鼓・骨の鳴子・亡霊のラッパ・鎮魂の鐘"""
    prog = F11_PROG + F11_PROG[4:8] + F11_PROG[8:]
    mel = ([(16 + q, nn, l) for q, nn, l in F11_THEME] + [(32 + q, nn, l) for q, nn, l in F11_SECOND]
           + [(64 + q, nn, l) for q, nn, l in F11_THEME] + [(80 + q, nn, l) for q, nn, l in F11_SECOND])

    def extra(m, b, st, cf, cn):
        allx = b >= 16
        for q, v in ((0, 0.6), (1, 0.35), (1.5, 0.45), (2, 0.55), (3, 0.35), (3.5, 0.45)): m.add('orgd', st + q, p_rust_drum(v * (2.2 if b < 4 else 1.3 if b < 8 else 0.9)), pan=0.15)
        if b < 4: m.add('org2', st, v_hurdy(cf[0], 3.9 * m.beat, 1.2), pan=-0.1)
        if b >= 2:
            for q, v in ((0, 0.9), (2, 0.6)): m.add('orgd', st + q, p_funeral_drum(v * (1.4 if b < 8 else 1)))
        if b >= 6 and b % 2 == 1: m.add('orgd', st + 3, p_bones(0.5), pan=(-0.4, 0.4)[b // 2 % 2])
        if 8 <= b < 16: harm_specter(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 0.6 if b < 12 else 0.45, 'o')
        if b >= 12:
            for q, k, l in ((2, 0, 0.5), (2.5, 2, 0.5), (3, 0, 1)): m.add('org2', st + q, p_ghost_bugle(cf[k] * 2 if cf[k] * 2 < hz('E5') else cf[k], l * m.beat * 0.95, 0.3), pan=0.4)   # ラッパの答え
            if b % 2 == 0 or not allx: m.add('org2', st, p_requiem_bell(cf[0], 0.3), pan=-0.35)

    def double(m, q, f, l):
        m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.8 if q < 32 else 0.6 if q < 48 else 0.5), pan=0.1)
        if q >= 64: harm_specter(m, 'org1', q, f / 2, chord(prog[int(q // 4)]), l * m.beat * 0.95, 0.45, 'o')   # 全軍：合唱も戦の歌を
    cfg = dict(padwave='saw', padcut=900, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 1.4, 1), (2, 1.4, 1)], bass=0.22, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.15, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(100, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 11章ステージ3・5（崩れた砦・塹壕の跡）の試作：半分崩れた石の砦（死者を呼ぶ灯籠を3つ壊すまで英霊が湧き続ける）、土の塹壕と木の杭。
# 11章の決まり：統率のとれた合奏、楽器が少しずつ加わる（蘇って増える）━━━━━━━━━━
@song('sketch_ch11_fort_a')
def sketch_ch11_fort_a(p=None):
    """A 砦の守り：ニの短調・120・4拍子・16小節。手回しの弦が低く1小節の刻み（同じ形を繰り返す守りの陣）を弾き、錆びた軍鼓が16分の連打で攻め寄せる。4小節ごとに加わる：英霊の合唱の短い掛け声（1拍目と2拍半に全員そろって）とラッパの号令 → 手回しの弦の旋律と骨の鳴子 → 合唱が旋律を3声で、鎮魂の鐘。
    【進行と感情】i–i–♭VI–♭VII ／ i–i–iv–V ／ ♭VI–♭VII–i–V ／ iv–♭II（ナポリ）–V–V：崩れた砦を、昔の兵が今も守り続ける
    【旋律】A5→G5→F5→D5 と下りて G5 へ。C6 まで、最後は E5（V の音）で頭へ
    【音色】手回しの弦（刻みと旋律）・英霊の合唱（掛け声と3声）・亡霊のラッパ・錆びた軍鼓（連打）・葬送の大太鼓・骨の鳴子・鎮魂の鐘"""
    prog = ['Dm', 'Dm', 'Bb', 'C', 'Dm', 'Dm', 'Gm', 'A', 'Bb', 'C', 'Dm', 'A', 'Gm', 'Eb', 'A', 'A']
    mel = [(32, 'A5', 1.5), (33.5, 'G5', 0.5), (34, 'F5', 1), (35, 'D5', 1), (36, 'E5', 1), (37, 'F5', 1), (38, 'G5', 2),
           (40, 'A5', 1), (41, 'C6', 1), (42, 'A5', 2), (44, 'G5', 1), (45, 'E5', 1), (46, 'C#5', 2),
           (48, 'D5', 1), (49, 'F5', 1), (50, 'Bb5', 2), (52, 'A5', 1), (53, 'G5', 1), (54, 'Eb5', 2), (56, 'E5', 1), (57, 'G5', 1), (58, 'C#6', 2), (60, 'A5', 2), (62, 'E5', 2)]

    def extra(m, b, st, cf, cn):
        for i, k in enumerate((0, 0, 2, 0, 1, 0, 2, 1)): m.add('org2', st + i * 0.5, v_hurdy(cf[k], 0.45 * m.beat, (0.7 if i % 4 == 0 else 0.5) * (1.7 if b < 4 else 1.3 if b < 8 else 1), drone=(i == 0)), pan=-0.15)   # 守りの刻み
        for q, v in ((0, 0.9), (2, 0.6)): m.add('orgd', st + q, p_funeral_drum(v))
        for i in range(16): m.add('orgd', st + i * 0.25, p_rust_drum((0.45 if i % 4 == 0 else 0.22 if i % 2 == 0 else 0.15) * (1.5 if b < 8 else 1)), pan=0.15)   # 攻め寄せる連打
        if b >= 4:
            for q in (0, 2.5):
                for j, f in enumerate(cf): m.add('org2', st + q, v_specter_choir(f * 2 if j else f, 0.5 * m.beat, 0.45, 'a'), pan=(-0.3, 0.0, 0.3)[j])   # 全員そろった掛け声
            if b % 2 == 1:
                for q, nn, l in ((2, 'D4', 0.5), (2.5, 'A4', 0.5), (3, 'D5', 1)): m.add('org2', st + q, p_ghost_bugle(hz(nn), l * m.beat * 0.95, 0.35), pan=0.4)
        if b >= 8 and b % 2 == 1: m.add('orgd', st + 3.5, p_bones(0.5), pan=(-0.4, 0.4)[b // 2 % 2])
        if b >= 12: m.add('org2', st, p_requiem_bell(cf[0], 0.3), pan=-0.35)

    def double(m, q, f, l):
        m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.5), pan=0.1)
        if q >= 48: harm_specter(m, 'org1', q, f / 2, chord(prog[int(q // 4)]), l * m.beat * 0.95, 0.35, 'o')
    cfg = dict(padwave='saw', padcut=900, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 0.9, 1), (1, 0.9, 1), (2, 0.9, 1), (3, 0.9, 1)], bass=0.22, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.6, 5000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.15, crash_bars=(), rev_level=1.6)
    cfg.update(p or {})
    return image(120, 4, prog, mel, cfg, extra)


@song('sketch_ch11_fort_b')
def sketch_ch11_fort_b(p=None):
    """B 灯籠の呼び声：ロの短調・12/8（付点4分の4拍子・8分＝270）・16小節。死者を呼ぶ3つの灯籠：鎮魂の鐘が小節の中で3つ鳴り、4つ目の拍は黙る（呼ばれて英霊が湧く）。4小節ごとに加わる：手回しの弦の旋律 → 英霊の合唱が3拍遅れの輪唱で → 錆びた軍鼓・骨の鳴子・ラッパ、合唱が3声で。
    【進行と感情】i–♭VI–iv–V ／ i–♭VI–♭II（ナポリ）–V ／ i–♭III–♭VI–V ／ iv–♭II–V–V：壊すまで止まない呼び声
    【旋律】付点4分の「F♯5–B5–A5–F♯5」。C♯6 まで、最後は A♯5（導音）で頭へ
    【音色】鎮魂の鐘（3つの灯籠）・手回しの弦（旋律と持続音）・英霊の合唱（輪唱と3声）・葬送の大太鼓・錆びた軍鼓・骨の鳴子・亡霊のラッパ"""
    prog = ['Bm', 'G', 'Em', 'F#', 'Bm', 'G', 'C', 'F#', 'Bm', 'D', 'G', 'F#', 'Em', 'C', 'F#', 'F#']
    rows = [[('F#5', 3), ('B5', 3), ('A5', 3), ('F#5', 3)], [('G5', 6), ('D5', 6)], [('E5', 3), ('G5', 3), ('C6', 6)], [('A#5', 6), ('F#5', 6)],
            [('B5', 3), ('A5', 3), ('F#5', 6)], [('A5', 3), ('F#5', 3), ('D5', 6)], [('B5', 3), ('D5', 3), ('G5', 6)], [('C#6', 6), ('A#5', 6)],
            [('G5', 3), ('B5', 3), ('E5', 6)], [('G5', 3), ('C6', 3), ('E5', 6)], [('F#5', 6), ('A#5', 6)], [('C#6', 6), ('A#5', 6)]]
    mel = [(48 + q, nn, l) for q, nn, l in _rows12(rows)]

    def extra(m, b, st, cf, cn):
        for q, k in ((0, 0), (3, 2), (6, 1)): m.add('org2', st + q, p_requiem_bell(cf[k], 0.7 if b < 4 else 0.35), pan=(-0.35, 0.0, 0.35)[k])   # 3つの灯籠
        for q, v in ((0, 0.9), (6, 0.6)): m.add('orgd', st + q, p_funeral_drum(v))
        m.add('org2', st, v_hurdy(cf[0], 11.8 * m.beat, 1.3 if b < 4 else 0.5), pan=-0.15)
        if b >= 12:
            for q, v in ((0, 0.55), (2, 0.3), (3, 0.45), (5, 0.3), (6, 0.55), (8, 0.3), (9, 0.45), (11, 0.3)): m.add('orgd', st + q, p_rust_drum(v), pan=0.15)
            if b % 2 == 1: m.add('orgd', st + 9, p_bones(0.5), pan=(-0.4, 0.4)[b // 2 % 2])
            for q, nn, l in ((9, 0, 1), (10, 2, 1), (11, 0, 1)):
                f = cf[nn] * 2
                while f > hz('D5'): f /= 2
                m.add('org2', st + q, p_ghost_bugle(f, l * m.beat * 0.9, 0.3), pan=0.4)

    def double(m, q, f, l):
        m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.85 if q < 96 else 0.65), pan=0.1)
        if 96 <= q < 144: m.add('org1', q + 3, v_specter_choir(f / 2, l * m.beat * 0.95, 0.35, 'o'), pan=-0.3)   # 輪唱
        if q >= 144: harm_specter(m, 'org1', q, f / 2, chord(prog[int(q // 12)]), l * m.beat * 0.95, 0.45, 'o')
    cfg = dict(padwave='saw', padcut=900, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 2.8, 1), (6, 2.8, 1)], bass=0.22, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5000), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.15, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(270, 12, prog, mel, cfg, extra)


@song('sketch_ch11_fort_c')
def sketch_ch11_fort_c(p=None):
    """C 塹壕の跡：トの短調・92・4拍子・16小節。低音が G→F→E♭→D と沈む嘆き。最初は塹壕で息をひそめる：手回しの弦の持続音、英霊の合唱の低いハミング、大太鼓が心臓のようにまばらに。4小節ごとに加わる：手回しの弦の旋律と軍鼓 → 合唱が旋律を3声で、骨の鳴子 → 突撃の行進（軍鼓の付点・ラッパが長い音を重ねる・鎮魂の鐘）。
    【進行と感情】i–♭VII–♭VI–V（ラメント）×2 ／ iv–i–♭II（ナポリ）–V ／ i–♭VII–♭VI–V：土の塹壕で待ち続け、号令で一斉に飛び出す
    【旋律】D5–E♭5–D5–B♭4 と低くつぶやき、F5・G5 へ。9〜12小節は C6 まで
    【音色】手回しの弦（旋律と持続音）・英霊の合唱（ハミングと3声）・葬送の大太鼓・錆びた軍鼓・骨の鳴子・亡霊のラッパ・鎮魂の鐘"""
    prog = ['Gm', 'F', 'Eb', 'D', 'Gm', 'F', 'Eb', 'D', 'Cm', 'Gm', 'Ab', 'D', 'Gm', 'F', 'Eb', 'D']
    theme = [(0, 'D5', 1.5), (1.5, 'Eb5', 0.5), (2, 'D5', 1), (3, 'Bb4', 1), (4, 'C5', 1), (5, 'D5', 1), (6, 'F5', 2), (8, 'G5', 1.5), (9.5, 'F5', 0.5), (10, 'Eb5', 1), (11, 'C5', 1), (12, 'D5', 3), (15, 'A4', 1)]
    other = [(0, 'Eb5', 1), (1, 'G5', 1), (2, 'C6', 2), (4, 'Bb5', 1), (5, 'G5', 1), (6, 'D5', 2), (8, 'Eb5', 1), (9, 'Ab5', 1), (10, 'C6', 2), (12, 'A5', 2), (14, 'F#5', 2)]
    mel = [(16 + q, nn, l) for q, nn, l in theme] + [(32 + q, nn, l) for q, nn, l in other] + [(48 + q, nn, l) for q, nn, l in theme]

    def extra(m, b, st, cf, cn):
        march = b >= 12
        m.add('orgd', st, p_funeral_drum(1.0 if b < 4 else 0.8)); m.add('orgd', st + (2 if march else 0.4), p_funeral_drum(0.6))   # 心臓のように → 行進
        if b < 4:
            m.add('org2', st, v_hurdy(cf[0], 3.9 * m.beat, 0.7), pan=-0.15)
            harm_specter(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 0.5, 'u')   # 低いハミング
        if 4 <= b < 12:
            for q, v in ((0, 0.4), (2, 0.35), (3, 0.25)): m.add('orgd', st + q, p_rust_drum(v), pan=0.15)
        if b >= 8 and b % 2 == 1: m.add('orgd', st + 3, p_bones(0.5), pan=(-0.4, 0.4)[b // 2 % 2])
        if march:
            for q, v in ((0, 0.55), (1, 0.3), (1.5, 0.45), (2, 0.5), (3, 0.3), (3.5, 0.45)): m.add('orgd', st + q, p_rust_drum(v), pan=0.15)
            m.add('org2', st, p_requiem_bell(cf[0], 0.3), pan=-0.35)

    def double(m, q, f, l):
        m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.8 if q < 32 else 0.6), pan=0.1)
        if q >= 32: harm_specter(m, 'org1', q, f / 2, chord(prog[int(q // 4)]), l * m.beat * 0.95, 0.5 if q < 48 else 0.4, 'o')
        if q >= 48 and l >= 1.5: m.add('org1', q, p_ghost_bugle(f / 2, l * m.beat * 0.95, 0.3), pan=0.4)
    cfg = dict(padwave='saw', padcut=900, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 3.8, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.15, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(92, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 11章ステージ3・5（崩れた砦・塹壕の跡）の完成版（2026-11-11 開発者が案A を選んだ）━━━━━━━━━━
@song('bgm_battle_ch11_fort')
def bgm_battle_ch11_fort(p=None):
    """砦の守り（11章ステージ3・5 崩れた砦・塹壕の跡）：ニの短調・120・4拍子・32小節（約64秒）。案A「砦の守り」。手回しの弦が低く1小節の刻み（同じ形を繰り返す守りの陣）を弾き続け、錆びた軍鼓が16分の連打で攻め寄せる。楽器が少しずつ加わる（蘇って増える）。
    【進行と感情】i–i–♭VI–♭VII ／ i–i–iv–V ／ ♭VI–♭VII–i–V ／ iv–♭II（ナポリ）–V–V：崩れた砦を、昔の兵が今も守り続ける
    【区切り】
      守りの陣 1〜4   手回しの弦の刻み、軍鼓の連打、葬送の大太鼓
      掛け声 5〜8     英霊の合唱が全員そろって短い掛け声（1拍目と2拍半）、亡霊のラッパの号令
      戦の歌 9〜16    手回しの弦の旋律（A5→G5→F5→D5）と骨の鳴子。13小節目から合唱が3声でハモる
      誓い 17〜24     ♭III–♭VII–i–V ／ ♭VI–♭VII–iv–V：合唱が長い旋律を3声で（砦を守る誓い）。鎮魂の鐘
      全軍 25〜32     戦の歌を全員で。E5（V の音）から頭へ
    【音色】手回しの弦（刻みと旋律）・英霊の合唱（掛け声と3声）・亡霊のラッパ・錆びた軍鼓（連打）・葬送の大太鼓・骨の鳴子・鎮魂の鐘"""
    a = ['Dm', 'Dm', 'Bb', 'C', 'Dm', 'Dm', 'Gm', 'A', 'Bb', 'C', 'Dm', 'A', 'Gm', 'Eb', 'A', 'A']
    prog = a + ['F', 'C', 'Dm', 'A', 'Bb', 'C', 'Gm', 'A'] + a[8:]
    song_ = [(0, 'A5', 1.5), (1.5, 'G5', 0.5), (2, 'F5', 1), (3, 'D5', 1), (4, 'E5', 1), (5, 'F5', 1), (6, 'G5', 2),
             (8, 'A5', 1), (9, 'C6', 1), (10, 'A5', 2), (12, 'G5', 1), (13, 'E5', 1), (14, 'C#5', 2),
             (16, 'D5', 1), (17, 'F5', 1), (18, 'Bb5', 2), (20, 'A5', 1), (21, 'G5', 1), (22, 'Eb5', 2), (24, 'E5', 1), (25, 'G5', 1), (26, 'C#6', 2), (28, 'A5', 2), (30, 'E5', 2)]
    vow = [(0, 'A5', 2), (2, 'G5', 1), (3, 'F5', 1), (4, 'E5', 3), (7, 'G5', 1), (8, 'F5', 2), (10, 'D5', 2), (12, 'E5', 2), (14, 'C#5', 2),
           (16, 'D5', 2), (18, 'F5', 1), (19, 'Bb5', 1), (20, 'A5', 2), (22, 'G5', 1), (23, 'E5', 1), (24, 'Bb5', 2), (26, 'G5', 1), (27, 'D5', 1), (28, 'E5', 2), (30, 'A4', 2)]
    mel = [(32 + q, nn, l) for q, nn, l in song_] + [(64 + q, nn, l) for q, nn, l in vow] + [(96 + q, nn, l) for q, nn, l in song_]

    def extra(m, b, st, cf, cn):
        vowsec = 16 <= b < 24
        for i, k in enumerate((0, 0, 2, 0, 1, 0, 2, 1)): m.add('org2', st + i * 0.5, v_hurdy(cf[k], 0.45 * m.beat, (0.7 if i % 4 == 0 else 0.5) * (1.7 if b < 4 else 1.3 if b < 8 else 1), drone=(i == 0)), pan=-0.15)   # 守りの刻み
        for q, v in ((0, 0.9), (2, 0.6)): m.add('orgd', st + q, p_funeral_drum(v))
        for i in range(16): m.add('orgd', st + i * 0.25, p_rust_drum((0.45 if i % 4 == 0 else 0.22 if i % 2 == 0 else 0.15) * (1.5 if b < 8 else 0.8 if vowsec else 1)), pan=0.15)   # 攻め寄せる連打
        if b >= 4 and not vowsec:
            for q in (0, 2.5):
                for j, f in enumerate(cf): m.add('org2', st + q, v_specter_choir(f * 2 if j else f, 0.5 * m.beat, 0.45, 'a'), pan=(-0.3, 0.0, 0.3)[j])   # 全員そろった掛け声
            if b % 2 == 1:
                for q, nn, l in ((2, 'D4', 0.5), (2.5, 'A4', 0.5), (3, 'D5', 1)): m.add('org2', st + q, p_ghost_bugle(hz(nn), l * m.beat * 0.95, 0.35), pan=0.4)
        if b >= 8 and b % 2 == 1: m.add('orgd', st + 3.5, p_bones(0.5), pan=(-0.4, 0.4)[b // 2 % 2])
        if vowsec and b % 2 == 0 or b >= 24: m.add('org2', st, p_requiem_bell(cf[0], 0.3), pan=-0.35)

    def double(m, q, f, l):
        tones = chord(prog[int(q // 4)])
        if 64 <= q < 96:   # 誓い：合唱が旋律
            harm_specter(m, 'org1', q, f / 2, tones, l * m.beat * 0.95, 0.75, 'a'); m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.3, drone=False), pan=0.1)
            return
        m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.5), pan=0.1)
        if q >= 48: harm_specter(m, 'org1', q, f / 2, tones, l * m.beat * 0.95, 0.35, 'o')
    cfg = dict(padwave='saw', padcut=900, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 0.9, 1), (1, 0.9, 1), (2, 0.9, 1), (3, 0.9, 1)], bass=0.22, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.6, 5000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.15, crash_bars=(), rev_level=1.6)
    cfg.update(p or {})
    return image(120, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 11章ステージ6・10（霧の墓地・呪いの鐘楼）の試作：霧の立つ墓地（霧の中を60秒しのぐ）、傾いた鐘楼（呪いの鐘を2つ壊す。鳴っている間、英霊がすぐ起き上がる）。
# 11章の決まり：統率のとれた合奏、楽器が少しずつ加わる（蘇って増える）━━━━━━━━━━
def _bar3_mel(rows, bar0=0):
    out = []
    for b, row in enumerate(rows):
        q = (bar0 + b) * 3
        for nn, l in row: out.append((q, nn, l)); q += l
    return out


@song('sketch_ch11_grave_a')
def sketch_ch11_grave_a(p=None):
    """A 霧の鎮魂歌：ハの短調・108・3拍子・24小節。見本「霧の墓地」の鎮魂歌を戦いの速さに。鎮魂の鐘が小節の頭で低く鳴り、手回しの弦が鎮魂の旋律を。8小節ごとに加わる：英霊の合唱が旋律を3声でハモり、葬送の大太鼓 → 錆びた軍鼓の3拍子の行進、骨の鳴子、ラッパの呼び声。
    【進行と感情】i–V–♭VII–IV ／ ♭VI–iv–V–V → i–♭VII–♭VI–V ／ iv–♭II（ナポリ）–V–V → ♭VI–♭VII–i–V ／ iv–♭II–V–V：霧の墓地に、鎮魂歌に呼ばれた英霊が並ぶ
    【旋律】G5–E♭5–D5 と下りる鎮魂の旋律。C6 まで、最後は B4（導音）で頭へ
    【音色】鎮魂の鐘・手回しの弦（旋律と持続音）・英霊の合唱（3声）・葬送の大太鼓・錆びた軍鼓・骨の鳴子・亡霊のラッパ"""
    prog = ['Cm', 'G', 'Bb', 'F', 'Ab', 'Fm', 'G', 'G', 'Cm', 'Bb', 'Ab', 'G', 'Fm', 'Db', 'G', 'G', 'Ab', 'Bb', 'Cm', 'G', 'Fm', 'Db', 'G', 'G']
    rows = [[('G5', 2), ('Eb5', 1)], [('D5', 3)], [('F5', 2), ('D5', 1)], [('C5', 3)], [('Eb5', 2), ('Ab5', 1)], [('G5', 2), ('F5', 1)], [('D5', 3)], [('B4', 3)],
            [('C5', 1), ('Eb5', 1), ('G5', 1)], [('Bb5', 2), ('F5', 1)], [('Ab5', 2), ('Eb5', 1)], [('D5', 3)], [('F5', 1), ('Ab5', 1), ('C6', 1)], [('Ab5', 2), ('F5', 1)], [('G5', 3)], [('B4', 2), ('D5', 1)],
            [('Eb5', 2), ('C5', 1)], [('D5', 2), ('F5', 1)], [('G5', 2), ('C6', 1)], [('B5', 3)], [('Ab5', 2), ('F5', 1)], [('Db5', 2), ('F5', 1)], [('D5', 3)], [('B4', 3)]]
    mel = _bar3_mel(rows)

    def extra(m, b, st, cf, cn):
        m.add('org2', st, p_requiem_bell(cf[0], 0.6 if b < 8 else 0.4), pan=-0.3)
        if b < 8: m.add('org2', st, v_hurdy(cf[0], 2.9 * m.beat, 0.9), pan=-0.15)
        if b >= 8: m.add('orgd', st, p_funeral_drum(0.8))
        if b >= 16:
            for q, v in ((0, 0.5), (1, 0.35), (1.5, 0.3), (2, 0.4)): m.add('orgd', st + q, p_rust_drum(v), pan=0.15)
            if b % 2 == 1: m.add('orgd', st + 2, p_bones(0.5), pan=(-0.4, 0.4)[b // 2 % 2])
            if b in (17, 21):
                for q, nn, l in ((0, 'G4', 1), (1, 'C5', 1), (2, 'G4', 2)): m.add('org2', st + 1 + q, p_ghost_bugle(hz(nn), l * m.beat * 0.95, 0.3), pan=0.45)

    def double(m, q, f, l):
        m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.8 if q < 24 else 0.5, drone=False), pan=0.15)
        if q >= 24: harm_specter(m, 'org1', q, f / 2, chord(prog[int(q // 3)]), l * m.beat * 0.95, 0.8 if q < 48 else 0.65, 'o' if f < hz('F5') else 'a')
    cfg = dict(padwave='saw', padcut=800, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 2.8, 1)], bass=0.22, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 5000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, crash_bars=(), rev_level=2.0)
    cfg.update(p or {})
    return image(108, 3, prog, mel, cfg, extra)


@song('sketch_ch11_grave_b')
def sketch_ch11_grave_b(p=None):
    """B 呪いの鐘楼：ヘの短調・112・4拍子・16小節。呪いの鐘が2つ、左と右で交互に鳴る（根の音と、半音上のフリギアの♭II）。鳴っている間、英霊はすぐ起き上がる：英霊の合唱が8分で同じ音を唱え続ける（呪いの唱え）。4小節ごとに加わる：合唱の唱えと手回しの弦の刻み → 手回しの弦の旋律と錆びた軍鼓 → 合唱が旋律を3声で、骨の鳴子、ラッパ。
    【進行と感情】i–♭II–i–♭II ／ i–♭VI–iv–V ／ ♭VI–♭VII–i–V ／ iv–♭II–V–V：傾いた鐘楼で鳴り止まない呪い
    【旋律】D♭5–F5–A♭5 と昇り、G♭5（♭II）で沈む。D♭6 まで、最後は E5（導音）で頭へ
    【音色】鎮魂の鐘（呪いの鐘2つ）・英霊の合唱（唱えと3声）・手回しの弦・葬送の大太鼓・錆びた軍鼓・骨の鳴子・亡霊のラッパ"""
    prog = ['Fm', 'Gb', 'Fm', 'Gb', 'Fm', 'Db', 'Bbm', 'C', 'Db', 'Eb', 'Fm', 'C', 'Bbm', 'Gb', 'C', 'C']
    mel = [(32, 'Db5', 1), (33, 'F5', 1), (34, 'Ab5', 1.5), (35.5, 'Bb5', 0.5), (36, 'G5', 2), (38, 'Eb5', 2), (40, 'Ab5', 1), (41, 'C6', 1), (42, 'Bb5', 1), (43, 'Ab5', 1), (44, 'G5', 2), (46, 'E5', 2),
           (48, 'F5', 1), (49, 'Bb5', 1), (50, 'Db6', 2), (52, 'Bb5', 1), (53, 'Gb5', 1), (54, 'Db5', 2), (56, 'E5', 2), (58, 'G5', 2), (60, 'C6', 2), (62, 'E5', 2)]

    def extra(m, b, st, cf, cn):
        root = hz('F3')
        for q, r, pan in ((0, 1, -0.4), (1, 2 ** (1 / 12), 0.4), (2, 1, -0.4), (3, 2 ** (1 / 12), 0.4)): m.add('org2', st + q, p_requiem_bell(root * r, 0.5 if b < 4 else 0.35), pan=pan)   # 呪いの鐘2つ
        if b < 4: m.add('org2', st, v_hurdy(cf[0], 3.9 * m.beat, 1.0), pan=-0.15); harm_specter(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 0.5, 'u')
        for q, v in ((0, 0.9), (2, 0.6)): m.add('orgd', st + q, p_funeral_drum(v))
        if b >= 4:
            for i in range(8): m.add('org2', st + i * 0.5, v_specter_choir(cf[0], 0.4 * m.beat, 0.6 if i % 2 == 0 else 0.45, 'a'), pan=0.0)   # 呪いの唱え
            if b < 8:
                for i, k in enumerate((0, 2, 0, 1, 0, 2, 0, 1)): m.add('org1', st + i * 0.5, v_hurdy(cf[k], 0.45 * m.beat, 0.95, drone=(i == 0)), pan=-0.15)
        if b >= 8:
            for q, v in ((0, 0.5), (1, 0.3), (1.5, 0.4), (2, 0.5), (3, 0.3), (3.5, 0.4)): m.add('orgd', st + q, p_rust_drum(v), pan=0.15)
        if b >= 12:
            if b % 2 == 1: m.add('orgd', st + 3, p_bones(0.5), pan=(-0.4, 0.4)[b // 2 % 2])
            for q, nn, l in ((2, 'F4', 0.5), (2.5, 'C5', 0.5), (3, 'F4', 1)): m.add('org2', st + q, p_ghost_bugle(hz(nn), l * m.beat * 0.95, 0.3), pan=0.45)

    def double(m, q, f, l):
        m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.8), pan=0.1)
        if q >= 48: harm_specter(m, 'org1', q, f / 2, chord(prog[int(q // 4)]), l * m.beat * 0.95, 0.3, 'o')
    cfg = dict(padwave='saw', padcut=800, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], bass=0.22, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.15, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(112, 4, prog, mel, cfg, extra)


@song('sketch_ch11_grave_c')
def sketch_ch11_grave_c(p=None):
    """C 霧の中の60秒：イの短調・12/8（付点4分の4拍子・8分＝252）・16小節。最初は霧の中：手回しの弦の持続音、英霊の合唱の低い「ウー」、遠くの亡霊のラッパが鳴って小さく木霊が返る。霧の奥から軍が近づくように加わる：手回しの弦の旋律と葬送の大太鼓 → 合唱が3声でハモり、軍鼓が小さく → 骨の鳴子・鎮魂の鐘・軍鼓の行進。
    【進行と感情】i–♭VI–iv–V ／ i–♭VI–♭II（ナポリ）–V ／ iv–i–♭VI–V ／ iv–♭II–V–V：霧の中をしのぐ。何かが近づいてくる
    【旋律】付点2分の E5 から A5 へ、長くゆったり。C6 まで、最後は G♯5→E5 で頭へ
    【音色】手回しの弦（持続音と旋律）・英霊の合唱（ウーと3声）・亡霊のラッパ（木霊）・葬送の大太鼓・錆びた軍鼓・骨の鳴子・鎮魂の鐘"""
    prog = ['Am', 'F', 'Dm', 'E', 'Am', 'F', 'Bb', 'E', 'Dm', 'Am', 'F', 'E', 'Dm', 'Bb', 'E', 'E']
    rows = [[('E5', 6), ('A5', 3), ('G5', 3)], [('F5', 6), ('C5', 6)], [('D5', 3), ('F5', 3), ('Bb5', 6)], [('G#5', 6), ('E5', 6)],
            [('A5', 6), ('F5', 3), ('D5', 3)], [('E5', 3), ('A5', 3), ('C6', 6)], [('A5', 6), ('F5', 3), ('C5', 3)], [('B5', 6), ('G#5', 6)],
            [('A5', 3), ('F5', 3), ('D5', 6)], [('F5', 3), ('Bb5', 3), ('D5', 6)], [('E5', 6), ('G#5', 3), ('B5', 3)], [('G#5', 6), ('E5', 6)]]
    mel = [(48 + q, nn, l) for q, nn, l in _rows12(rows)]

    def extra(m, b, st, cf, cn):
        m.add('org2', st, v_hurdy(cf[0], 11.8 * m.beat, 1.0 if b < 4 else 0.4), pan=-0.15)
        if b < 8: harm_specter(m, 'org2', st, cf[0] * 2, cf, 11.8 * m.beat, 0.7 if b < 4 else 0.45, 'u')
        if b % 2 == 0:   # 遠いラッパと木霊
            for d, v, pan in ((0, 0.4, 0.4), (3, 0.15, -0.5)):
                for q, nn, l in ((0, 0, 1.5), (1.5, 2, 1.5), (3, 0, 3)):
                    f = cf[nn] * 2
                    while f > hz('D5'): f /= 2
                    m.add('org2', st + 6 + d + q, p_ghost_bugle(f, l * m.beat * 0.9, v * (1.3 if b < 4 else 0.8)), pan=pan)
        if b >= 4:
            for q, v in ((0, 0.9), (6, 0.6)): m.add('orgd', st + q, p_funeral_drum(v))
        if 8 <= b < 12:
            for q in (0, 3, 6, 9): m.add('orgd', st + q, p_rust_drum(0.3), pan=0.15)
        if b >= 12:
            for q, v in ((0, 0.55), (2, 0.3), (3, 0.45), (5, 0.3), (6, 0.55), (8, 0.3), (9, 0.45), (11, 0.3)): m.add('orgd', st + q, p_rust_drum(v), pan=0.15)
            if b % 2 == 1: m.add('orgd', st + 9, p_bones(0.5), pan=(-0.4, 0.4)[b // 2 % 2])
            m.add('org2', st, p_requiem_bell(cf[0], 0.3), pan=-0.35)

    def double(m, q, f, l):
        m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.8 if q < 96 else 0.55), pan=0.1)
        if q >= 96: harm_specter(m, 'org1', q, f / 2, chord(prog[int(q // 12)]), l * m.beat * 0.95, 0.5, 'o')
    cfg = dict(padwave='saw', padcut=800, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 5.8, 1), (6, 5.8, 1)], bass=0.22, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 5000), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.15, crash_bars=(), rev_level=2.0)
    cfg.update(p or {})
    return image(252, 12, prog, mel, cfg, extra)


# ━━━━━━━━━━ 11章ステージ6・10（霧の墓地・呪いの鐘楼）の完成版（2026-11-11 開発者：「A で、合唱をもう少し大きく」）━━━━━━━━━━
G11_PROG = ['Cm', 'G', 'Bb', 'F', 'Ab', 'Fm', 'G', 'G', 'Cm', 'Bb', 'Ab', 'G', 'Fm', 'Db', 'G', 'G', 'Ab', 'Bb', 'Cm', 'G', 'Fm', 'Db', 'G', 'G']
G11_ROWS = [[('G5', 2), ('Eb5', 1)], [('D5', 3)], [('F5', 2), ('D5', 1)], [('C5', 3)], [('Eb5', 2), ('Ab5', 1)], [('G5', 2), ('F5', 1)], [('D5', 3)], [('B4', 3)],
            [('C5', 1), ('Eb5', 1), ('G5', 1)], [('Bb5', 2), ('F5', 1)], [('Ab5', 2), ('Eb5', 1)], [('D5', 3)], [('F5', 1), ('Ab5', 1), ('C6', 1)], [('Ab5', 2), ('F5', 1)], [('G5', 3)], [('B4', 2), ('D5', 1)],
            [('Eb5', 2), ('C5', 1)], [('D5', 2), ('F5', 1)], [('G5', 2), ('C6', 1)], [('B5', 3)], [('Ab5', 2), ('F5', 1)], [('Db5', 2), ('F5', 1)], [('D5', 3)], [('B4', 3)]]


@song('bgm_battle_ch11_grave')
def bgm_battle_ch11_grave(p=None):
    """霧の鎮魂歌（11章ステージ6・10 霧の墓地・呪いの鐘楼）：ハの短調・108・3拍子・36小節（約60秒）。案A「霧の鎮魂歌」。鎮魂の鐘が小節の頭で低く鳴り、鎮魂歌に呼ばれた英霊が並んでいく。合唱は大きめ（開発者の注文）。
    【進行と感情】i–V–♭VII–IV ／ ♭VI–iv–V–V → i–♭VII–♭VI–V ／ iv–♭II（ナポリ）–V–V → ♭VI–♭VII–i–V ／ iv–♭II–V–V：霧の墓地の鎮魂歌
    【区切り】
      鐘 1〜8        鎮魂の鐘と手回しの弦の鎮魂の旋律（G5–E♭5–D5）、持続音
      合唱 9〜16     英霊の合唱が旋律を3声でハモり、葬送の大太鼓
      行進 17〜24    錆びた軍鼓の3拍子の行進、骨の鳴子、亡霊のラッパの呼び声
      大合唱 25〜36  最初の旋律を全員で。合唱がいちばん大きく、ナポリの♭II を通って B4（導音）で頭へ
    【音色】鎮魂の鐘・手回しの弦（旋律と持続音）・英霊の合唱（3声）・葬送の大太鼓・錆びた軍鼓・骨の鳴子・亡霊のラッパ"""
    prog = G11_PROG + G11_PROG[0:8] + G11_PROG[20:24]
    mel = _bar3_mel(G11_ROWS) + _bar3_mel(G11_ROWS[0:8], 24) + _bar3_mel(G11_ROWS[20:24], 32)

    def extra(m, b, st, cf, cn):
        m.add('org2', st, p_requiem_bell(cf[0], 0.6 if b < 8 else 0.4), pan=-0.3)
        if b < 8: m.add('org2', st, v_hurdy(cf[0], 2.9 * m.beat, 0.9), pan=-0.15)
        if b >= 8: m.add('orgd', st, p_funeral_drum(0.8))
        if b >= 16:
            for q, v in ((0, 0.5), (1, 0.35), (1.5, 0.3), (2, 0.4)): m.add('orgd', st + q, p_rust_drum(v), pan=0.15)
            if b % 2 == 1: m.add('orgd', st + 2, p_bones(0.5), pan=(-0.4, 0.4)[b // 2 % 2])
            if b in (17, 21, 29):
                for q, nn, l in ((0, 'G4', 1), (1, 'C5', 1), (2, 'G4', 2)): m.add('org2', st + 1 + q, p_ghost_bugle(hz(nn), l * m.beat * 0.95, 0.3), pan=0.45)

    def double(m, q, f, l):
        m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.8 if q < 24 else 0.45, drone=False), pan=0.15)
        if q >= 24: harm_specter(m, 'org1', q, f / 2, chord(prog[int(q // 3)]), l * m.beat * 0.95, 1.15 if q < 48 else 1.0 if q < 72 else 1.25, 'o' if f < hz('F5') else 'a')
    cfg = dict(padwave='saw', padcut=800, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 2.8, 1)], bass=0.22, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 5000), double=double, org1=0.5, org2=0.45, orgd=0.5, pad=0.18, crash_bars=(), rev_level=2.0)
    cfg.update(p or {})
    return image(108, 3, prog, mel, cfg, extra)


# ━━━━━━━━━━ 11章ステージ7（廃墟の村）の試作：焼け落ちた村（1章の村の家の廃墟の版）。英霊の魔術師・鐘撞きの英霊（鎮魂の鐘）。
# 1章の村の曲「村の見回り」の村の旋律（ラのドリア）を、明るい F♯ を F に変えて（ドリア→エオリア）焼け落ちた響きにして使う。11章の決まり：統率のとれた合奏、楽器が少しずつ加わる ━━━━━━━━━━
CH1_VILLAGE_MEL = [(0, 'A4', .5), (.5, 'C5', .5), (1, 'D5', 1), (2, 'E5', 1), (3, 'D5', .5), (3.5, 'C5', .5), (4, 'B4', 1), (5, 'A4', 1), (6, 'G4', 2),
                   (8, 'A4', .5), (8.5, 'B4', .5), (9, 'C5', 1), (10, 'D5', 1), (11, 'E5', 1), (12, 'F#5', 1), (13, 'E5', 1), (14, 'D5', 2),
                   (16, 'E5', .5), (16.5, 'D5', .5), (17, 'C5', 1), (18, 'B4', 1), (19, 'A4', 1), (20, 'G4', 1), (21, 'A4', .5), (21.5, 'B4', .5), (22, 'C5', 2),
                   (24, 'B4', 1), (25, 'G4', 1), (26, 'E4', 1), (27, 'F#4', 1), (28, 'A4', 4)]   # 1章の村の旋律（make_bgm.py の VILLAGE_MEL と同じ）
RUIN_MEL = [(q, nn.replace('F#', 'F'), l) for q, nn, l in CH1_VILLAGE_MEL]   # 焼け落ちた村：F♯ を F に（ドリア→エオリア）
RUIN_PROG = ['Am', 'G', 'Am', 'Dm', 'Am', 'G', 'Em', 'Am']
CH1_PROG = ['Am', 'G', 'Am', 'D', 'Am', 'G', 'Em', 'Am']


@song('sketch_ch11_ruins_a')
def sketch_ch11_ruins_a(p=None):
    """A 焼け落ちた村の歌：イのエオリア・96・4拍子・16小節。1章の村の旋律を、F♯ を F に変えて（明るさが焼け落ちる）手回しの弦が弾く。4小節ごとに加わる：葬送の大太鼓 → 英霊の合唱が村の旋律を3声で、錆びた軍鼓 → 骨の鳴子とラッパ。鐘撞きの英霊の鐘が小節の頭で。
    【進行と感情】i–♭VII–i–iv（1章では IV（D）だった所が iv（Dm）に）／ i–♭VII–v–i：見覚えのある村の、焼け落ちた姿
    【旋律】1章の村の旋律（A4–C5–D5–E5…）。F♯ だった所が F になる
    【音色】手回しの弦（旋律と持続音）・英霊の合唱（3声）・鎮魂の鐘（鐘撞き）・葬送の大太鼓・錆びた軍鼓・骨の鳴子・亡霊のラッパ"""
    prog = RUIN_PROG * 2
    mel = RUIN_MEL + [(32 + q, nn, l) for q, nn, l in RUIN_MEL]

    def extra(m, b, st, cf, cn):
        m.add('org2', st, p_requiem_bell(cf[0], 0.45 if b < 8 else 0.3), pan=-0.3)
        if b < 4: m.add('org2', st, v_hurdy(cf[0], 3.9 * m.beat, 0.8), pan=-0.15)
        if b >= 4:
            for q, v in ((0, 0.9), (2, 0.6)): m.add('orgd', st + q, p_funeral_drum(v))
        if b >= 8:
            for q, v in ((0, 0.5), (1, 0.3), (1.5, 0.4), (2, 0.5), (3, 0.3), (3.5, 0.4)): m.add('orgd', st + q, p_rust_drum(v), pan=0.15)
        if b >= 12:
            if b % 2 == 1: m.add('orgd', st + 3, p_bones(0.5), pan=(-0.4, 0.4)[b // 2 % 2])
            if b % 2 == 0:
                for q, nn, l in ((2, 'E4', 0.5), (2.5, 'A4', 0.5), (3, 'E4', 1)): m.add('org2', st + q, p_ghost_bugle(hz(nn), l * m.beat * 0.95, 0.3), pan=0.45)

    def double(m, q, f, l):
        m.add('org1', q, v_hurdy(f, l * m.beat * 0.95, 0.85 if q < 32 else 0.5, drone=q < 16), pan=0.1)
        if q >= 32: harm_specter(m, 'org1', q, f, chord(prog[int(q // 4)]), l * m.beat * 0.95, 0.75, 'o' if f < hz('D5') else 'a')
    cfg = dict(padwave='saw', padcut=800, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], bass=0.22, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.15, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(96, 4, prog, mel, cfg, extra)


@song('sketch_ch11_ruins_b')
def sketch_ch11_ruins_b(p=None):
    """B 鐘撞きの弔い：イのエオリア・72・4拍子・16小節。1章の村の旋律を倍の長さにして、英霊の合唱が弔いの歌として3声で歌う。鐘撞きの英霊の鐘が1拍目と3拍目で交互に。4小節ごとに加わる：手回しの弦が8分で和音を巡る → 葬送の大太鼓と錆びた軍鼓 → 骨の鳴子とラッパ。
    【進行と感情】i–i–♭VII–♭VII–i–i–iv–iv ／ i–i–♭VII–♭VII–v–v–i–i：焼けた村を弔う、ゆっくりした行列
    【旋律】1章の村の旋律を倍の長さで（F♯ を F に）
    【音色】英霊の合唱（旋律・3声）・鎮魂の鐘（鐘撞き）・手回しの弦（8分の和音）・葬送の大太鼓・錆びた軍鼓・骨の鳴子・亡霊のラッパ"""
    prog = [c for c in RUIN_PROG for _ in range(2)]
    mel = [(q * 2, nn, l * 2) for q, nn, l in RUIN_MEL]

    def extra(m, b, st, cf, cn):
        for q, k in ((0, 0), (2, 2)): m.add('org2', st + q, p_requiem_bell(cf[k], 0.5 if b < 4 else 0.35), pan=(-0.35, 0.35)[k // 2])   # 鐘撞き
        if b < 4: m.add('org2', st, v_hurdy(cf[0], 3.9 * m.beat, 0.7), pan=-0.15)
        if b >= 4:
            tones = cf + [cf[0] * 2]
            for i, k in enumerate((0, 1, 2, 3, 2, 1, 0, 1)): m.add('org2', st + i * 0.5, v_hurdy(tones[k], 0.45 * m.beat, 0.5 if i % 4 == 0 else 0.38, drone=(i == 0)), pan=-0.15)
        if b >= 8:
            for q, v in ((0, 0.9), (2, 0.6)): m.add('orgd', st + q, p_funeral_drum(v))
            for q, v in ((0, 0.45), (1, 0.25), (1.5, 0.35), (2, 0.45), (3, 0.25), (3.5, 0.35)): m.add('orgd', st + q, p_rust_drum(v), pan=0.15)
        if b >= 12:
            if b % 2 == 1: m.add('orgd', st + 3, p_bones(0.5), pan=(-0.4, 0.4)[b // 2 % 2])
            if b % 2 == 0:
                for q, nn, l in ((2, 'E4', 0.5), (2.5, 'A4', 0.5), (3, 'E4', 1)): m.add('org2', st + q, p_ghost_bugle(hz(nn), l * m.beat * 0.95, 0.3), pan=0.45)

    def double(m, q, f, l): harm_specter(m, 'org1', q, f, chord(prog[int(q // 4)]), l * m.beat * 0.95, 1.0 if q < 16 else 0.85, 'o' if f < hz('D5') else 'a')
    cfg = dict(padwave='saw', padcut=800, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 3.8, 1)], bass=0.22, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 5000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.15, crash_bars=(), rev_level=2.0)
    cfg.update(p or {})
    return image(72, 4, prog, mel, cfg, extra)


@song('sketch_ch11_ruins_c')
def sketch_ch11_ruins_c(p=None):
    """C 記憶と今：イの短調・104・4拍子・16小節。4小節ずつ、昔の村の記憶と今の廃墟が入れ替わる。記憶（1〜4・9〜12）：1章のままの村の旋律（F♯・D の長和音）を手回しの弦がやわらかく、英霊の合唱の「ウー」と鐘だけ。今（5〜8・13〜16）：同じ旋律が F に焼け落ち、軍鼓・大太鼓・合唱の3声・骨の鳴子・ラッパがそろう。
    【進行と感情】記憶 i–♭VII–i–IV（ドリア）／ 今 i–♭VII–i–iv（エオリア）：思い出の村と、焼けた今
    【旋律】1章の村の旋律の前半（記憶と今で1回ずつ）、後半（記憶と今で1回ずつ）
    【音色】手回しの弦・英霊の合唱（ウーと3声）・鎮魂の鐘・葬送の大太鼓・錆びた軍鼓・骨の鳴子・亡霊のラッパ"""
    prog = CH1_PROG[:4] + RUIN_PROG[:4] + CH1_PROG[4:] + RUIN_PROG[4:]
    mel = ([(q, nn, l) for q, nn, l in CH1_VILLAGE_MEL if q < 16] + [(16 + q, nn, l) for q, nn, l in RUIN_MEL if q < 16]
           + [(16 + q, nn, l) for q, nn, l in CH1_VILLAGE_MEL if q >= 16] + [(32 + q, nn, l) for q, nn, l in RUIN_MEL if q >= 16])

    def extra(m, b, st, cf, cn):
        now = (b // 4) % 2 == 1
        if not now:   # 記憶
            harm_specter(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 0.7, 'u')
            if b % 2 == 0: m.add('org2', st, p_requiem_bell(cf[0], 0.45), pan=-0.3)
        else:   # 今
            for q, v in ((0, 0.9), (2, 0.6)): m.add('orgd', st + q, p_funeral_drum(v))
            for q, v in ((0, 0.55), (1, 0.3), (1.5, 0.45), (2, 0.5), (3, 0.3), (3.5, 0.45)): m.add('orgd', st + q, p_rust_drum(v), pan=0.15)
            if b % 2 == 1: m.add('orgd', st + 3, p_bones(0.5), pan=(-0.4, 0.4)[b // 2 % 2])
            if b >= 12 and b % 2 == 0:
                for q, nn, l in ((2, 'E4', 0.5), (2.5, 'A4', 0.5), (3, 'E4', 1)): m.add('org2', st + q, p_ghost_bugle(hz(nn), l * m.beat * 0.95, 0.3), pan=0.45)
            m.add('org2', st, p_requiem_bell(cf[0], 0.3), pan=-0.3)

    def double(m, q, f, l):
        now = (int(q // 16)) % 2 == 1
        if not now: m.add('org1', q, v_hurdy(f, l * m.beat * 0.95, 0.9, drone=True), pan=0.1)
        else:
            m.add('org1', q, v_hurdy(f, l * m.beat * 0.95, 0.5, drone=False), pan=0.1)
            harm_specter(m, 'org1', q, f, chord(prog[int(q // 4)]), l * m.beat * 0.95, 0.75, 'o' if f < hz('D5') else 'a')
    cfg = dict(padwave='saw', padcut=800, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], bass=0.22, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.15, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(104, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 11章ステージ7（廃墟の村）の完成版（2026-11-11 開発者が案C を選んだ）━━━━━━━━━━
@song('bgm_battle_ch11_ruins')
def bgm_battle_ch11_ruins(p=None):
    """記憶と今（11章ステージ7 廃墟の村）：イの短調・104・4拍子・28小節（約65秒）。案C「記憶と今」。1章の村の曲「村の見回り」の村の旋律を使い、昔の村の記憶（1章のまま：F♯・D の長和音）と、今の廃墟（F♯ が F に焼け落ち、D が Dm に）が入れ替わる。
    【区切り】
      記憶 1〜4     村の旋律の前半（1章のまま）を手回しの弦がやわらかく。英霊の合唱の「ウー」と鐘
      今 5〜8       同じ前半が焼け落ちて、軍鼓・大太鼓・合唱の3声・骨の鳴子
      記憶 9〜12    村の旋律の後半（1章のまま）
      今 13〜16     後半が焼け落ちて
      廃墟 17〜24   焼け落ちた村の旋律を通して全員で。合唱がいちばん大きく、亡霊のラッパが長い音を重ねる
      灰 25〜28     v–iv–i–i：焼け落ちた最後の句（B–G–E–F–A）を倍の長さで、合唱の「ウー」が静かに。記憶の頭へ戻る
    【音色】手回しの弦・英霊の合唱（ウーと3声）・鎮魂の鐘・葬送の大太鼓・錆びた軍鼓・骨の鳴子・亡霊のラッパ"""
    prog = CH1_PROG[:4] + RUIN_PROG[:4] + CH1_PROG[4:] + RUIN_PROG[4:] + RUIN_PROG + ['Em', 'Dm', 'Am', 'Am']
    mel = ([(q, nn, l) for q, nn, l in CH1_VILLAGE_MEL if q < 16] + [(16 + q, nn, l) for q, nn, l in RUIN_MEL if q < 16]
           + [(16 + q, nn, l) for q, nn, l in CH1_VILLAGE_MEL if q >= 16] + [(32 + q, nn, l) for q, nn, l in RUIN_MEL if q >= 16]
           + [(64 + q, nn, l) for q, nn, l in RUIN_MEL] + [(96 + (q - 24) * 2, nn, l * 2) for q, nn, l in RUIN_MEL if q >= 24])

    def section(b):
        if b < 4 or 8 <= b < 12: return 'mem'
        if b >= 24: return 'ash'
        return 'full' if b >= 16 else 'now'

    def extra(m, b, st, cf, cn):
        s = section(b)
        if s == 'mem':
            harm_specter(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 0.7, 'u')
            if b % 2 == 0: m.add('org2', st, p_requiem_bell(cf[0], 0.45), pan=-0.3)
        elif s == 'ash':
            harm_specter(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 0.6, 'u')
            m.add('org2', st, p_requiem_bell(cf[0], 0.45), pan=-0.3); m.add('orgd', st, p_funeral_drum(0.8))
            m.add('org2', st, v_hurdy(cf[0], 3.9 * m.beat, 0.6), pan=-0.15)
        else:
            for q, v in ((0, 0.9), (2, 0.6)): m.add('orgd', st + q, p_funeral_drum(v))
            for q, v in ((0, 0.55), (1, 0.3), (1.5, 0.45), (2, 0.5), (3, 0.3), (3.5, 0.45)): m.add('orgd', st + q, p_rust_drum(v * (0.85 if s == 'full' else 1)), pan=0.15)
            if b % 2 == 1: m.add('orgd', st + 3, p_bones(0.5), pan=(-0.4, 0.4)[b // 2 % 2])
            if b >= 12 and b % 2 == 0 and s == 'now':
                for q, nn, l in ((2, 'E4', 0.5), (2.5, 'A4', 0.5), (3, 'E4', 1)): m.add('org2', st + q, p_ghost_bugle(hz(nn), l * m.beat * 0.95, 0.3), pan=0.45)
            m.add('org2', st, p_requiem_bell(cf[0], 0.3), pan=-0.3)

    def double(m, q, f, l):
        s = section(int(q // 4)); tones = chord(prog[int(q // 4)])
        if s == 'mem': m.add('org1', q, v_hurdy(f, l * m.beat * 0.95, 0.9, drone=True), pan=0.1)
        elif s == 'ash':
            m.add('org1', q, v_hurdy(f, l * m.beat * 0.95, 0.45, drone=False), pan=0.1); harm_specter(m, 'org1', q, f, tones, l * m.beat * 0.95, 0.7, 'o')
        else:
            m.add('org1', q, v_hurdy(f, l * m.beat * 0.95, 0.5 if s == 'now' else 0.4, drone=False), pan=0.1)
            harm_specter(m, 'org1', q, f, tones, l * m.beat * 0.95, 0.75 if s == 'now' else 0.85, 'o' if f < hz('D5') else 'a')
            if s == 'full' and l >= 2: m.add('org1', q, p_ghost_bugle(f, l * m.beat * 0.95, 0.28), pan=0.4)
    cfg = dict(padwave='saw', padcut=800, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], bass=0.22, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.15, crash_bars=(), rev_level=1.8)
    cfg.update(p or {})
    return image(104, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 11章ステージ11（英雄の霊廟）の試作：石の棺が並ぶ霊廟。英霊の精鋭（高いレベル）。最後のボス（半魔族の宰相 → 三英傑）の直前。
# 三英傑の動機（1–5–8 と昇り、♭6 から 5 へ下りる英雄の形）を作って入れる（ボス曲へつなぐ）。11章の決まり：統率のとれた合奏、楽器が少しずつ加わる ━━━━━━━━━━
@song('sketch_ch11_tomb_a')
def sketch_ch11_tomb_a(p=None):
    """A 精鋭の霊廟：ニの短調・112・4拍子・16小節。英霊の精鋭の堂々とした行進。手回しの弦が三英傑の動機（D–A–D、B♭–A）から歌い出し、2小節ごとに加わる：5度の持続音 → 合唱の和音 → 骨の鳴子 → 合唱が旋律を3声で → ラッパが長い音を重ねる → 鎮魂の鐘。
    【進行と感情】i–♭VI–iv–V ／ i–♭VI–♭II（ナポリ）–V ／ ♭VI–♭VII–i–V ／ iv–♭II–V–V：石の棺の間を進む、選ばれた英霊の隊列
    【旋律】三英傑の動機を2回、後半は高く。最後は E5（V の音）で頭へ
    【音色】手回しの弦（旋律と持続音）・英霊の合唱（和音と3声）・亡霊のラッパ・葬送の大太鼓・錆びた軍鼓・骨の鳴子・鎮魂の鐘"""
    prog = ['Dm', 'Bb', 'Gm', 'A', 'Dm', 'Bb', 'Eb', 'A', 'Bb', 'C', 'Dm', 'A', 'Gm', 'Eb', 'A', 'A']
    mel = [(0, 'D5', 1), (1, 'A5', 1), (2, 'D6', 2), (4, 'Bb5', 1.5), (5.5, 'A5', 0.5), (6, 'F5', 2), (8, 'G5', 1), (9, 'Bb5', 1), (10, 'D6', 1), (11, 'C6', 1), (12, 'A5', 2), (14, 'E5', 1), (15, 'C#5', 1),
           (16, 'D5', 1), (17, 'A5', 1), (18, 'D6', 2), (20, 'Bb5', 1), (21, 'A5', 1), (22, 'G5', 2), (24, 'G5', 1), (25, 'Bb5', 1), (26, 'Eb6', 2), (28, 'C#6', 2), (30, 'A5', 2),
           (32, 'D6', 1.5), (33.5, 'C6', 0.5), (34, 'Bb5', 2), (36, 'C6', 1), (37, 'G5', 1), (38, 'E5', 2), (40, 'F5', 1), (41, 'A5', 1), (42, 'D6', 2), (44, 'C#6', 1.5), (45.5, 'B5', 0.5), (46, 'A5', 2),
           (48, 'Bb5', 1), (49, 'D6', 1), (50, 'G5', 2), (52, 'G5', 1), (53, 'Bb5', 1), (54, 'Eb6', 2), (56, 'E6', 2), (58, 'C#6', 2), (60, 'A5', 2), (62, 'E5', 2)]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 0.9), (2, 0.6)): m.add('orgd', st + q, p_funeral_drum(v))
        for q, v in ((0, 0.55), (1, 0.3), (1.5, 0.45), (2, 0.5), (3, 0.3), (3.5, 0.45)): m.add('orgd', st + q, p_rust_drum(v * (1.3 if b < 4 else 1)), pan=0.15)
        if b >= 2: m.add('org2', st, v_hurdy(cf[0], 3.9 * m.beat, 0.6 if b < 8 else 0.35), pan=-0.15)
        if 4 <= b < 8: harm_specter(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 0.45, 'o')
        if b >= 6 and b % 2 == 1: m.add('orgd', st + 3, p_bones(0.5), pan=(-0.4, 0.4)[b // 2 % 2])
        if b >= 12: m.add('org2', st, p_requiem_bell(cf[0], 0.3), pan=-0.35)

    def double(m, q, f, l):
        m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.9 if q < 32 else 0.65, drone=False), pan=0.1)
        if q >= 32: harm_specter(m, 'org1', q, f / 2, chord(prog[int(q // 4)]), l * m.beat * 0.95, 0.85, 'o' if f < hz('D6') else 'a')
        if q >= 40 and l >= 2: m.add('org1', q, p_ghost_bugle(f / 2, l * m.beat * 0.95, 0.3), pan=0.4)
    cfg = dict(padwave='saw', padcut=900, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.2, 5000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.15, crash_bars=(), rev_level=1.9)
    cfg.update(p or {})
    return image(112, 4, prog, mel, cfg, extra)


@song('sketch_ch11_tomb_b')
def sketch_ch11_tomb_b(p=None):
    """B 石の棺のサラバンド：トの短調・84・3拍子・24小節。2拍目に重みのある古い舞曲（サラバンド）：大太鼓が1拍目、錆びた軍鼓が2拍目を強く。手回しの弦が三英傑の動機（G–D–G、E♭–D）から気高い旋律を。6小節ごとに加わる：合唱が3声で → 軍鼓と骨の鳴子 → ラッパが重なる。
    【進行と感情】i–V–i–iv ／ i–♭VI–♭II（ナポリ）–V ／ i–♭VII–♭VI–V ／ iv–i–♭II–V ／ ♭VI–♭VII–i–V ／ iv–♭II–V–V：石の棺に眠る英雄たちへの敬意
    【旋律】三英傑の動機。C6 まで、最後は D5（V の音）で頭へ
    【音色】手回しの弦（旋律と持続音）・英霊の合唱（3声）・鎮魂の鐘・葬送の大太鼓・錆びた軍鼓・骨の鳴子・亡霊のラッパ"""
    prog = ['Gm', 'D', 'Gm', 'Cm', 'Gm', 'Eb', 'Ab', 'D', 'Gm', 'F', 'Eb', 'D', 'Cm', 'Gm', 'Ab', 'D', 'Eb', 'F', 'Gm', 'D', 'Cm', 'Ab', 'D', 'D']
    rows = [[('G4', 1), ('D5', 1), ('G5', 1)], [('Eb5', 2), ('D5', 1)], [('Bb4', 2), ('C5', 1)], [('Eb5', 3)], [('D5', 1), ('G5', 1), ('Bb5', 1)], [('G5', 2), ('F5', 1)], [('Eb5', 2), ('C5', 1)], [('D5', 3)],
            [('G4', 1), ('D5', 1), ('G5', 1)], [('A5', 2), ('F5', 1)], [('G5', 2), ('Eb5', 1)], [('F#5', 3)], [('G5', 1), ('Eb5', 1), ('C5', 1)], [('D5', 2), ('Bb4', 1)], [('C5', 2), ('Eb5', 1)], [('D5', 3)],
            [('Bb5', 2), ('G5', 1)], [('A5', 2), ('C6', 1)], [('Bb5', 2), ('G5', 1)], [('F#5', 3)], [('Eb5', 2), ('G5', 1)], [('C6', 2), ('Ab5', 1)], [('A5', 2), ('F#5', 1)], [('D5', 3)]]
    mel = _bar3_mel(rows)

    def extra(m, b, st, cf, cn):
        m.add('orgd', st, p_funeral_drum(0.9))
        if b % 2 == 0: m.add('org2', st, p_requiem_bell(cf[0], 0.5 if b < 6 else 0.3), pan=-0.3)
        m.add('org2', st, v_hurdy(cf[0], 2.9 * m.beat, 0.8 if b < 6 else 0.35), pan=-0.15)
        if b >= 12:
            m.add('orgd', st + 1, p_rust_drum(0.6), pan=0.15); m.add('orgd', st + 1.5, p_rust_drum(0.3), pan=0.15); m.add('orgd', st + 2, p_rust_drum(0.35), pan=0.15)
            if b % 2 == 1: m.add('orgd', st + 2, p_bones(0.5), pan=(-0.4, 0.4)[b // 2 % 2])

    def double(m, q, f, l):
        m.add('org1', q, v_hurdy(f, l * m.beat * 0.95, 0.85 if q < 18 else 0.5, drone=False), pan=0.1)
        if q >= 18: harm_specter(m, 'org1', q, f, chord(prog[int(q // 3)]), l * m.beat * 0.95, 0.75, 'o' if f < hz('D5') else 'a')
        if q >= 54 and l >= 2: m.add('org1', q, p_ghost_bugle(f, l * m.beat * 0.95, 0.28), pan=0.4)
    cfg = dict(padwave='saw', padcut=800, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 2.8, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 5000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.15, crash_bars=(), rev_level=2.0)
    cfg.update(p or {})
    return image(84, 3, prog, mel, cfg, extra)


@song('sketch_ch11_tomb_c')
def sketch_ch11_tomb_c(p=None):
    """C 三英傑の予告：ホの短調・12/8（付点4分の4拍子・8分＝288）・16小節。三英傑の動機を、4小節ずつ3人の楽器が受け渡す：亡霊のラッパ（勇者・人間）→ 手回しの弦（豪傑・ドワーフ）→ 英霊の合唱（英傑・エルフ）。最後の4小節で3人がそろって同じ動機をハモる（ボスの予告）。太鼓も少しずつ加わる。
    【進行と感情】i–♭VI–iv–V ／ i–♭VI–♭II（ナポリ）–V ／ i–♭III–iv–V ／ ♭VI–♭II–V–V：霊廟の奥で、三英傑の名が呼ばれる
    【旋律】三英傑の動機（E4–B4–E5、C5–B4）。3人目は G5・A5 まで、最後に C6
    【音色】亡霊のラッパ・手回しの弦・英霊の合唱（3声）・葬送の大太鼓・錆びた軍鼓・骨の鳴子・鎮魂の鐘"""
    prog = ['Em', 'C', 'Am', 'B', 'Em', 'C', 'F', 'B', 'Em', 'G', 'Am', 'B', 'C', 'F', 'B', 'B']
    rows = [[('E4', 3), ('B4', 3), ('E5', 6)], [('C5', 6), ('B4', 6)], [('A4', 3), ('C5', 3), ('E5', 6)], [('D#5', 6), ('B4', 6)],
            [('E5', 3), ('G5', 3), ('B5', 6)], [('C6', 3), ('B5', 3), ('G5', 6)], [('A5', 3), ('F5', 3), ('C5', 6)], [('D#5', 6), ('F#5', 6)],
            [('B4', 3), ('E5', 3), ('G5', 6)], [('D5', 3), ('G5', 3), ('B5', 6)], [('C5', 3), ('E5', 3), ('A5', 6)], [('B5', 6), ('F#5', 6)],
            [('E5', 3), ('G5', 3), ('C6', 6)], [('C6', 3), ('A5', 3), ('F5', 6)], [('F#5', 6), ('A5', 3), ('B5', 3)], [('D#5', 6), ('B4', 6)]]
    mel = _rows12(rows)

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 0.9), (6, 0.6)): m.add('orgd', st + q, p_funeral_drum(v))
        m.add('org2', st, v_hurdy(cf[0], 11.8 * m.beat, 0.6 if b < 4 else 0.3), pan=-0.15)
        if b >= 4:
            for q, v in ((0, 0.5), (3, 0.4), (6, 0.5), (9, 0.4), (11, 0.3)): m.add('orgd', st + q, p_rust_drum(v), pan=0.15)
        if b >= 8 and b % 2 == 1: m.add('orgd', st + 9, p_bones(0.5), pan=(-0.4, 0.4)[b // 2 % 2])
        if b >= 12:
            for q in (2, 8): m.add('orgd', st + q, p_rust_drum(0.3), pan=0.15)
            m.add('org2', st, p_requiem_bell(cf[0], 0.3), pan=-0.35)

    def double(m, q, f, l):
        who = int(q // 48)
        if who == 0: m.add('org1', q, p_ghost_bugle(f, l * m.beat * 0.95, 0.5), pan=0.3)                       # 勇者（ラッパ）
        elif who == 1: m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.85, drone=False), pan=-0.1)      # 豪傑（手回しの弦）
        elif who == 2: harm_specter(m, 'org1', q, f / 2, chord(prog[int(q // 12)]), l * m.beat * 0.95, 1.35, 'a')   # 英傑（合唱）
        else:   # 3人がそろって
            m.add('org1', q, p_ghost_bugle(f / 2, l * m.beat * 0.95, 0.35), pan=0.3); m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.45, drone=False), pan=-0.1)
            harm_specter(m, 'org1', q, f / 2, chord(prog[int(q // 12)]), l * m.beat * 0.95, 0.6, 'a')
    cfg = dict(padwave='saw', padcut=800, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 5.8, 1), (6, 5.8, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.2, 5000), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.15, crash_bars=(), rev_level=1.9)
    cfg.update(p or {})
    return image(288, 12, prog, mel, cfg, extra)


# ━━━━━━━━━━ 11章ステージ11（英雄の霊廟）の完成版（2026-11-11 開発者が案A を選んだ）━━━━━━━━━━
H3_PROG = ['Dm', 'Bb', 'Gm', 'A', 'Dm', 'Bb', 'Eb', 'A', 'Bb', 'C', 'Dm', 'A', 'Gm', 'Eb', 'A', 'A']
H3_MEL = [(0, 'D5', 1), (1, 'A5', 1), (2, 'D6', 2), (4, 'Bb5', 1.5), (5.5, 'A5', 0.5), (6, 'F5', 2), (8, 'G5', 1), (9, 'Bb5', 1), (10, 'D6', 1), (11, 'C6', 1), (12, 'A5', 2), (14, 'E5', 1), (15, 'C#5', 1),
          (16, 'D5', 1), (17, 'A5', 1), (18, 'D6', 2), (20, 'Bb5', 1), (21, 'A5', 1), (22, 'G5', 2), (24, 'G5', 1), (25, 'Bb5', 1), (26, 'Eb6', 2), (28, 'C#6', 2), (30, 'A5', 2),
          (32, 'D6', 1.5), (33.5, 'C6', 0.5), (34, 'Bb5', 2), (36, 'C6', 1), (37, 'G5', 1), (38, 'E5', 2), (40, 'F5', 1), (41, 'A5', 1), (42, 'D6', 2), (44, 'C#6', 1.5), (45.5, 'B5', 0.5), (46, 'A5', 2),
          (48, 'Bb5', 1), (49, 'D6', 1), (50, 'G5', 2), (52, 'G5', 1), (53, 'Bb5', 1), (54, 'Eb6', 2), (56, 'E6', 2), (58, 'C#6', 2), (60, 'A5', 2), (62, 'E5', 2)]   # 三英傑の動機（D–A–D、B♭–A）から


@song('bgm_battle_ch11_tomb')
def bgm_battle_ch11_tomb(p=None):
    """精鋭の霊廟（11章ステージ11 英雄の霊廟）：ニの短調・112・4拍子・28小節（約60秒）。案A「精鋭の霊廟」。石の棺の間を進む、選ばれた英霊の精鋭の堂々とした行進。三英傑の動機（1–5–8 と昇り、♭6 から 5 へ下りる英雄の形）で、最後のボスへつなぐ。
    【進行と感情】i–♭VI–iv–V ／ i–♭VI–♭II（ナポリ）–V ／ ♭VI–♭VII–i–V ／ iv–♭II–V–V
    【区切り】
      動機 1〜8      手回しの弦が三英傑の動機から。2小節ごとに加わる（5度の持続音 → 合唱の和音 → 骨の鳴子）
      精鋭 9〜16     合唱が旋律を3声で、ラッパが長い音を重ねる、鎮魂の鐘
      棺の前 17〜20  i–♭VI–♭II–V：合唱が三英傑の動機を倍の長さで（棺に眠る3人の名）
      全軍 21〜28    動機の旋律を全員で。C♯5 から頭へ
    【音色】手回しの弦（旋律と持続音）・英霊の合唱（和音と3声）・亡霊のラッパ・葬送の大太鼓・錆びた軍鼓・骨の鳴子・鎮魂の鐘"""
    prog = H3_PROG + ['Dm', 'Bb', 'Eb', 'A'] + H3_PROG[:8]
    coffin = [(0, 'D5', 2), (2, 'A5', 2), (4, 'D6', 3), (7, 'C6', 1), (8, 'Bb5', 2), (10, 'G5', 2), (12, 'A5', 2), (14, 'C#6', 2)]
    mel = H3_MEL + [(64 + q, nn, l) for q, nn, l in coffin] + [(80 + q, nn, l) for q, nn, l in H3_MEL if q < 32]

    def extra(m, b, st, cf, cn):
        cof = 16 <= b < 20
        for q, v in ((0, 0.9), (2, 0.6)): m.add('orgd', st + q, p_funeral_drum(v * (0.8 if cof else 1)))
        if not cof:
            for q, v in ((0, 0.55), (1, 0.3), (1.5, 0.45), (2, 0.5), (3, 0.3), (3.5, 0.45)): m.add('orgd', st + q, p_rust_drum(v * (1.3 if b < 4 else 1)), pan=0.15)
        if b >= 2: m.add('org2', st, v_hurdy(cf[0], 3.9 * m.beat, 0.6 if b < 8 else 0.5 if cof else 0.35), pan=-0.15)
        if 4 <= b < 8: harm_specter(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 0.45, 'o')
        if b >= 6 and b % 2 == 1 and not cof: m.add('orgd', st + 3, p_bones(0.5), pan=(-0.4, 0.4)[b // 2 % 2])
        if b >= 12: m.add('org2', st, p_requiem_bell(cf[0], 0.45 if cof else 0.3), pan=-0.35)

    def double(m, q, f, l):
        tones = chord(prog[int(q // 4)])
        if 64 <= q < 80:   # 棺の前：合唱が動機を倍の長さで
            harm_specter(m, 'org1', q, f / 2, tones, l * m.beat * 0.95, 1.2, 'a'); m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.35, drone=False), pan=0.1)
            return
        m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.9 if q < 32 else 0.65, drone=False), pan=0.1)
        if q >= 32: harm_specter(m, 'org1', q, f / 2, tones, l * m.beat * 0.95, 0.85, 'o' if f < hz('D6') else 'a')
        if q >= 40 and l >= 2: m.add('org1', q, p_ghost_bugle(f / 2, l * m.beat * 0.95, 0.3), pan=0.4)
    cfg = dict(padwave='saw', padcut=900, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.2, 5000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.15, crash_bars=(), rev_level=1.9)
    cfg.update(p or {})
    return image(112, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 11章の基本の曲（ステージ4・8・12 将軍の陣跡・魔導士の塔跡・大戦の中心）の試作：中ボス・ボスの前に流れる、章の顔の曲。昔の大戦そのもの。
# 11章の決まり：統率のとれた合奏、楽器が少しずつ加わる ━━━━━━━━━━
@song('sketch_ch11_base_a')
def sketch_ch11_base_a(p=None):
    """A 大戦の嘆き：イの短調・12/8（付点4分の4拍子・8分＝210）・16小節。低音が A→G→F→E と沈む嘆き（ラメント）の、ゆっくりした6拍子（11章の計画の最初の案）。手回しの弦が大戦の嘆きの旋律を。4小節ごとに加わる：合唱が3声で・錆びた軍鼓 → ラッパの呼び声・骨の鳴子 → 鎮魂の鐘と全員。
    【進行と感情】i–♭VII–♭VI–V（ラメント）×2 ／ iv–i–♭II（ナポリ）–V ／ ♭VI–iv–V–V：かつてこの地で多くの者が死んだ
    【旋律】E5→A5→C6 と昇り、G♯5 で長く留まる。最後は B4 で頭へ
    【音色】手回しの弦（旋律と持続音）・英霊の合唱（3声）・亡霊のラッパ・葬送の大太鼓・錆びた軍鼓・骨の鳴子・鎮魂の鐘"""
    prog = ['Am', 'G', 'F', 'E', 'Am', 'G', 'F', 'E', 'Dm', 'Am', 'Bb', 'E', 'F', 'Dm', 'E', 'E']
    rows = [[('E5', 6), ('A5', 3), ('C6', 3)], [('B5', 6), ('G5', 3), ('D5', 3)], [('A5', 6), ('F5', 3), ('C5', 3)], [('G#5', 9), ('B4', 3)],
            [('C5', 3), ('E5', 3), ('A5', 6)], [('G5', 3), ('B5', 3), ('D5', 6)], [('F5', 3), ('A5', 3), ('C6', 6)], [('B5', 6), ('G#5', 6)],
            [('A5', 3), ('F5', 3), ('D5', 6)], [('E5', 3), ('A5', 3), ('C6', 6)], [('Bb5', 6), ('F5', 6)], [('G#5', 6), ('E5', 6)],
            [('A5', 3), ('C6', 3), ('F5', 6)], [('D5', 3), ('F5', 3), ('A5', 6)], [('B5', 6), ('G#5', 3), ('E5', 3)], [('G#5', 6), ('B4', 6)]]
    mel = _rows12(rows)

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 0.9), (6, 0.6)): m.add('orgd', st + q, p_funeral_drum(v))
        m.add('org2', st, v_hurdy(cf[0], 11.8 * m.beat, 0.8 if b < 4 else 0.35), pan=-0.15)
        if b >= 4:
            for q, v in ((0, 0.5), (2, 0.25), (3, 0.4), (5, 0.25), (6, 0.5), (8, 0.25), (9, 0.4), (11, 0.3)): m.add('orgd', st + q, p_rust_drum(v), pan=0.15)
        if b >= 8:
            if b % 2 == 1: m.add('orgd', st + 9, p_bones(0.5), pan=(-0.4, 0.4)[b // 2 % 2])
            if b % 2 == 0:
                for q, nn, l in ((6, 'E4', 1.5), (7.5, 'A4', 1.5), (9, 'E4', 3)): m.add('org2', st + q, p_ghost_bugle(hz(nn), l * m.beat * 0.95, 0.3), pan=0.45)
        if b >= 12: m.add('org2', st, p_requiem_bell(cf[0], 0.3), pan=-0.35)

    def double(m, q, f, l):
        m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.9 if q < 48 else 0.55, drone=False), pan=0.1)
        if q >= 48: harm_specter(m, 'org1', q, f / 2, chord(prog[int(q // 12)]), l * m.beat * 0.95, 0.8, 'o' if f < hz('A5') else 'a')
    cfg = dict(padwave='saw', padcut=800, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 5.8, 1), (6, 5.8, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 5000), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.15, crash_bars=(), rev_level=2.0)
    cfg.update(p or {})
    return image(210, 12, prog, mel, cfg, extra)


@song('sketch_ch11_base_b')
def sketch_ch11_base_b(p=None):
    """B 英霊の軍勢：ニのドリア・100・4拍子・16小節。楽器の紹介の最後（全員がそろった死者の行進）の旋律を、章の顔の行進に広げた。錆びた軍鼓と手回しの弦から始まり、2小節ごとに加わる：大太鼓と持続音 → 合唱の和音 → 骨の鳴子 → 合唱が旋律を3声で → ラッパの答え → 鎮魂の鐘。
    【進行と感情】i–♭VII–♭VI–V ／ i–♭VII–IV（ドリアの明るい B）–V ／ ♭VI–♭VII–i–V ／ iv–♭II（ナポリ）–V–V：昔の大戦を戦った英雄の軍が、統率を保ったまま蘇る
    【旋律】D5–E5–F5–G5–A5 と昇り、ドリアの B5 を通る（楽器の紹介の旋律）。D6 まで、最後は E5 で頭へ
    【音色】手回しの弦（旋律と持続音）・英霊の合唱（和音と3声）・亡霊のラッパ・葬送の大太鼓・錆びた軍鼓・骨の鳴子・鎮魂の鐘"""
    prog = ['Dm', 'C', 'Bb', 'A', 'Dm', 'C', 'G', 'A', 'Bb', 'C', 'Dm', 'A', 'Gm', 'Eb', 'A', 'A']
    mel = [(0, 'D5', 1), (1, 'E5', 1), (2, 'F5', 1.5), (3.5, 'G5', 0.5), (4, 'A5', 2), (6, 'G5', 1), (7, 'A5', 1), (8, 'Bb5', 1.5), (9.5, 'A5', 0.5), (10, 'G5', 1), (11, 'F5', 1), (12, 'E5', 2), (14, 'C#5', 2),
           (16, 'D5', 1), (17, 'E5', 1), (18, 'F5', 1.5), (19.5, 'G5', 0.5), (20, 'A5', 2), (22, 'C6', 2), (24, 'B5', 1.5), (25.5, 'A5', 0.5), (26, 'G5', 1), (27, 'D5', 1), (28, 'E5', 2), (30, 'A4', 2),
           (32, 'F5', 1), (33, 'Bb5', 1), (34, 'D6', 2), (36, 'C6', 1), (37, 'G5', 1), (38, 'E5', 2), (40, 'F5', 1), (41, 'A5', 1), (42, 'D6', 2), (44, 'C#6', 1.5), (45.5, 'B5', 0.5), (46, 'A5', 2),
           (48, 'Bb5', 1), (49, 'G5', 1), (50, 'D5', 2), (52, 'Eb5', 1), (53, 'G5', 1), (54, 'Bb5', 2), (56, 'A5', 2), (58, 'C#6', 2), (60, 'A5', 2), (62, 'E5', 2)]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 0.6), (1, 0.35), (1.5, 0.45), (2, 0.55), (3, 0.35), (3.5, 0.45)): m.add('orgd', st + q, p_rust_drum(v * (1.8 if b < 2 else 1.2 if b < 6 else 0.9)), pan=0.15)
        if b >= 2:
            for q, v in ((0, 0.9), (2, 0.6)): m.add('orgd', st + q, p_funeral_drum(v))
            m.add('org2', st, v_hurdy(cf[0], 3.9 * m.beat, 0.6 if b < 8 else 0.3), pan=-0.15)
        if 4 <= b < 8: harm_specter(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 0.5, 'o')
        if b >= 6 and b % 2 == 1: m.add('orgd', st + 3, p_bones(0.5), pan=(-0.4, 0.4)[b // 2 % 2])
        if b >= 10:
            for q, k, l in ((2, 0, 0.5), (2.5, 2, 0.5), (3, 0, 1)):
                f = cf[k] * 2
                while f > hz('D5'): f /= 2
                m.add('org2', st + q, p_ghost_bugle(f, l * m.beat * 0.95, 0.3), pan=0.4)
        if b >= 12: m.add('org2', st, p_requiem_bell(cf[0], 0.3), pan=-0.35)

    def double(m, q, f, l):
        m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.9 if q < 32 else 0.6), pan=0.1)
        if q >= 32: harm_specter(m, 'org1', q, f / 2, chord(prog[int(q // 4)]), l * m.beat * 0.95, 0.7, 'o' if f < hz('D6') else 'a')
    cfg = dict(padwave='saw', padcut=900, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.2, 5000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.15, crash_bars=(), rev_level=1.9)
    cfg.update(p or {})
    return image(100, 4, prog, mel, cfg, extra)


@song('sketch_ch11_base_c')
def sketch_ch11_base_c(p=None):
    """C 英霊の突撃：ホの短調・12/8（付点4分の4拍子・8分＝360）・16小節。騎馬の突撃：錆びた軍鼓が駆け足（タタタン）で、亡霊のラッパが突撃の号令（和音を駆け上がる）。手回しの弦が戦の旋律を。4小節ごとに加わる：ラッパの号令と大太鼓 → 合唱が3声で → 骨の鳴子と鎮魂の鐘。
    【進行と感情】i–♭VI–♭VII–V ／ i–♭VI–iv–V ／ ♭VI–♭VII–i–V ／ iv–♭II（ナポリ）–V–V：大戦の中心へ、英霊の騎馬隊が突き進む
    【旋律】B4–E5–G5 と昇る付点4分の戦の旋律。C6 まで、最後は B4 で頭へ
    【音色】手回しの弦（旋律と持続音）・亡霊のラッパ（突撃の号令）・英霊の合唱（3声）・錆びた軍鼓（駆け足）・葬送の大太鼓・骨の鳴子・鎮魂の鐘"""
    prog = ['Em', 'C', 'D', 'B', 'Em', 'C', 'Am', 'B', 'C', 'D', 'Em', 'B', 'Am', 'F', 'B', 'B']
    rows = [[('B4', 3), ('E5', 3), ('G5', 6)], [('E5', 3), ('G5', 3), ('C6', 6)], [('A5', 3), ('F#5', 3), ('D5', 6)], [('D#5', 6), ('F#5', 6)],
            [('G5', 3), ('B5', 3), ('E5', 6)], [('C6', 6), ('G5', 6)], [('A5', 3), ('C6', 3), ('E5', 6)], [('B5', 6), ('F#5', 6)],
            [('G5', 3), ('E5', 3), ('C5', 6)], [('D5', 3), ('F#5', 3), ('A5', 6)], [('B5', 3), ('G5', 3), ('E5', 6)], [('F#5', 6), ('D#5', 6)],
            [('E5', 3), ('A5', 3), ('C6', 6)], [('C6', 3), ('A5', 3), ('F5', 6)], [('F#5', 6), ('A5', 3), ('B5', 3)], [('D#5', 6), ('B4', 6)]]
    mel = _rows12(rows)

    def extra(m, b, st, cf, cn):
        for g in (0, 3, 6, 9):
            for d, v in ((0, 0.5), (1, 0.25), (2, 0.38)): m.add('orgd', st + g + d, p_rust_drum(v * (1.4 if b < 4 else 1)), pan=0.15)   # 駆け足
        m.add('org2', st, v_hurdy(cf[0], 11.8 * m.beat, 0.7 if b < 4 else 0.3), pan=-0.15)
        if b >= 4:
            for q, v in ((0, 0.9), (6, 0.6)): m.add('orgd', st + q, p_funeral_drum(v))
            if b % 2 == 0:   # 突撃の号令：和音を駆け上がる
                tones = [cf[0], cf[1], cf[2], cf[0] * 2]
                for i, f in enumerate(tones):
                    while f > hz('E5'): f /= 2
                    while f < hz('A3'): f *= 2
                    m.add('org2', st + 6 + i * 1.5, p_ghost_bugle(f, (1.4 if i < 3 else 2.8) * m.beat, 0.35), pan=0.4)
        if b >= 12:
            if b % 2 == 1: m.add('orgd', st + 9, p_bones(0.5), pan=(-0.4, 0.4)[b // 2 % 2])
            m.add('org2', st, p_requiem_bell(cf[0], 0.3), pan=-0.35)

    def double(m, q, f, l):
        m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.85 if q < 96 else 0.55, drone=False), pan=0.1)
        if q >= 96: harm_specter(m, 'org1', q, f / 2, chord(prog[int(q // 12)]), l * m.beat * 0.95, 0.75, 'o' if f < hz('A5') else 'a')
    cfg = dict(padwave='saw', padcut=900, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 2.8, 1), (3, 2.8, 1), (6, 2.8, 1), (9, 2.8, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.8, 5000), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.15, crash_bars=(), rev_level=1.7)
    cfg.update(p or {})
    return image(360, 12, prog, mel, cfg, extra)


# ━━━━━━━━━━ 11章の基本の曲（ステージ4・8・12）の完成版（2026-11-11 開発者が案B を選んだ）━━━━━━━━━━
B11_PROG = ['Dm', 'C', 'Bb', 'A', 'Dm', 'C', 'G', 'A', 'Bb', 'C', 'Dm', 'A', 'Gm', 'Eb', 'A', 'A']
B11_MEL = [(0, 'D5', 1), (1, 'E5', 1), (2, 'F5', 1.5), (3.5, 'G5', 0.5), (4, 'A5', 2), (6, 'G5', 1), (7, 'A5', 1), (8, 'Bb5', 1.5), (9.5, 'A5', 0.5), (10, 'G5', 1), (11, 'F5', 1), (12, 'E5', 2), (14, 'C#5', 2),
           (16, 'D5', 1), (17, 'E5', 1), (18, 'F5', 1.5), (19.5, 'G5', 0.5), (20, 'A5', 2), (22, 'C6', 2), (24, 'B5', 1.5), (25.5, 'A5', 0.5), (26, 'G5', 1), (27, 'D5', 1), (28, 'E5', 2), (30, 'A4', 2),
           (32, 'F5', 1), (33, 'Bb5', 1), (34, 'D6', 2), (36, 'C6', 1), (37, 'G5', 1), (38, 'E5', 2), (40, 'F5', 1), (41, 'A5', 1), (42, 'D6', 2), (44, 'C#6', 1.5), (45.5, 'B5', 0.5), (46, 'A5', 2),
           (48, 'Bb5', 1), (49, 'G5', 1), (50, 'D5', 2), (52, 'Eb5', 1), (53, 'G5', 1), (54, 'Bb5', 2), (56, 'A5', 2), (58, 'C#6', 2), (60, 'A5', 2), (62, 'E5', 2)]


@song('bgm_battle_ch11')
def bgm_battle_ch11(p=None):
    """英霊の軍勢（11章の基本の曲。ステージ4・8・12 将軍の陣跡・魔導士の塔跡・大戦の中心）：ニのドリア・100・4拍子・28小節（約67秒）。案B「英霊の軍勢」。楽器の紹介の最後（全員がそろった死者の行進）の旋律を章の顔の行進に広げた。昔の大戦を戦った英雄の軍が、統率を保ったまま蘇る。
    【進行と感情】i–♭VII–♭VI–V ／ i–♭VII–IV（ドリアの明るい B）–V ／ ♭VI–♭VII–i–V ／ iv–♭II（ナポリ）–V–V
    【区切り】
      蘇り 1〜16    錆びた軍鼓と手回しの弦から、2小節ごとに加わる：大太鼓と持続音 → 合唱の和音 → 骨の鳴子 → 合唱が旋律を3声で → ラッパの答え → 鎮魂の鐘
      大戦の記憶 17〜20  i–♭VII–♭III–V：軍鼓が止み、合唱が長い句を。遠くでラッパ
      全軍 21〜28   行進の旋律の前半を全員で。A4 から頭へ
    【旋律】D5–E5–F5–G5–A5 と昇り、ドリアの B5 を通る。D6 まで
    【音色】手回しの弦（旋律と持続音）・英霊の合唱（和音と3声）・亡霊のラッパ・葬送の大太鼓・錆びた軍鼓・骨の鳴子・鎮魂の鐘"""
    prog = B11_PROG + ['Dm', 'C', 'F', 'A'] + B11_PROG[:8]
    memory = [(0, 'F5', 2), (2, 'E5', 1), (3, 'D5', 1), (4, 'E5', 2), (6, 'G5', 2), (8, 'A5', 3), (11, 'G5', 1), (12, 'E5', 2), (14, 'C#5', 2)]
    mel = B11_MEL + [(64 + q, nn, l) for q, nn, l in memory] + [(80 + q, nn, l) for q, nn, l in B11_MEL if q < 32]

    def extra(m, b, st, cf, cn):
        mem = 16 <= b < 20
        if not mem:
            for q, v in ((0, 0.6), (1, 0.35), (1.5, 0.45), (2, 0.55), (3, 0.35), (3.5, 0.45)): m.add('orgd', st + q, p_rust_drum(v * (1.8 if b < 2 else 1.2 if b < 6 else 0.9)), pan=0.15)
        if b >= 2:
            for q, v in ((0, 0.9), (2, 0.6)): m.add('orgd', st + q, p_funeral_drum(v))
            m.add('org2', st, v_hurdy(cf[0], 3.9 * m.beat, 0.6 if b < 8 else 0.55 if mem else 0.3), pan=-0.15)
        if 4 <= b < 8: harm_specter(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 0.5, 'o')
        if b >= 6 and b % 2 == 1 and not mem: m.add('orgd', st + 3, p_bones(0.5), pan=(-0.4, 0.4)[b // 2 % 2])
        if b >= 10:
            for q, k, l in ((2, 0, 0.5), (2.5, 2, 0.5), (3, 0, 1)):
                f = cf[k] * 2
                while f > hz('D5'): f /= 2
                m.add('org2', st + q, p_ghost_bugle(f, l * m.beat * 0.95, 0.2 if mem else 0.3), pan=0.5 if mem else 0.4)
        if b >= 12: m.add('org2', st, p_requiem_bell(cf[0], 0.45 if mem else 0.3), pan=-0.35)

    def double(m, q, f, l):
        tones = chord(prog[int(q // 4)])
        if 64 <= q < 80:   # 大戦の記憶：合唱が長い句
            harm_specter(m, 'org1', q, f / 2, tones, l * m.beat * 0.95, 0.85, 'a'); m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.35, drone=False), pan=0.1)
            return
        m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.9 if q < 32 else 0.6), pan=0.1)
        if q >= 32: harm_specter(m, 'org1', q, f / 2, tones, l * m.beat * 0.95, 0.7, 'o' if f < hz('D6') else 'a')
    cfg = dict(padwave='saw', padcut=900, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.2, 5000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.15, crash_bars=(), rev_level=1.9)
    cfg.update(p or {})
    return image(100, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 11章ステージ4のボス（英霊の将軍と旗手）の試作：破れた天幕と旗の陣跡。旗手→将軍の順に倒す。将軍は双覇の大剣と号令、旗手は王家の戦旗。
# ボス曲の決まり：5度ずつ巡る和音（maj7・m7♭5）・旋律を3つで重ねる・後半で1音上へ転調・章の外の金管と打楽器（make_bgm）。旗手＝トランペットの号令、将軍＝低い金管 ━━━━━━━━━━
@song('sketch_ch11_boss4_a')
def sketch_ch11_boss4_a(p=None):
    """A 将軍の号令：ハの短調→ニの短調・132・4拍子・16小節。軍の小太鼓が16分で行進を刻み、ティンパニと戦太鼓。将軍の旋律をホルン・トロンボーン・手回しの弦の3つで重ね、英霊の合唱が3声でハモる。旗手のトランペットが、偶数の小節で3連の号令を吹く。9小節目で1音上へ。
    【進行と感情】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7（Dm7♭5）–V7–V7（5度ずつ巡る）→ 同じ形をニの短調で（最後は G7 でハの短調へ戻る）：大戦を指揮した将軍の、揺るがない号令
    【旋律】G4–G4–C5–E♭5–G5 の付点の号令で上がり、A♭5 で張る。C6 まで、最後は B4（導音）
    【音色】ホルン・トロンボーン・トランペット（旗手）・軍の小太鼓・ティンパニ・戦太鼓・銅鑼（章の外）。手回しの弦・英霊の合唱（3声）・鎮魂の鐘（11章）"""
    import make_bgm as OB
    prog = ['Cm', 'Fm7', 'Bb7', 'Ebmaj7', 'Abmaj7', 'Dm7b5', 'G7', 'G7', 'Dm', 'Gm7', 'C7', 'Fmaj7', 'Bbmaj7', 'Em7b5', 'A7', 'G7']
    m1 = [(0, 'G4', 0.75), (0.75, 'G4', 0.25), (1, 'C5', 1), (2, 'Eb5', 1), (3, 'G5', 1), (4, 'Ab5', 2), (6, 'G5', 1), (7, 'F5', 1),
          (8, 'D5', 0.75), (8.75, 'D5', 0.25), (9, 'F5', 1), (10, 'Ab5', 1), (11, 'Bb5', 1), (12, 'G5', 3), (15, 'D5', 1),
          (16, 'C5', 1), (17, 'Eb5', 1), (18, 'G5', 1), (19, 'C6', 1), (20, 'Ab5', 2), (22, 'F5', 1), (23, 'D5', 1), (24, 'B4', 1), (25, 'D5', 1), (26, 'F5', 1), (27, 'Ab5', 1), (28, 'G5', 2), (30, 'D5', 1), (31, 'B4', 1)]
    mel = m1 + [(32 + q, _tpn(nn, 2) if q < 28 else nn, l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        for i, v in enumerate((0.3, 0.1, 0.15, 0.1, 0.25, 0.1, 0.15, 0.12, 0.3, 0.1, 0.15, 0.1, 0.25, 0.15, 0.2, 0.18)): m.add('orgd', st + i * 0.25, OB.snare(v), pan=0.15)   # 行進
        m.add('orgd', st, OB.timpani(cf[0], 0.55)); m.add('orgd', st + 2, OB.timpani(cf[0], 0.4)); m.add('orgd', st, OB.war_drum(0.45))
        m.add('org2', st, v_hurdy(cf[0], 3.9 * m.beat, 0.35), pan=-0.2)
        for q in (2.5, 3.5): _brass_chord(m, st + q, cf, 0.45 * m.beat, 0.35)
        if b % 2 == 1:   # 旗手の号令
            f = cf[0] * 2
            while f > hz('C5'): f /= 2
            for q, k in ((2, 1), (2 + 1 / 3, 1), (2 + 2 / 3, 1), (3, 1.5)): m.add('org2', st + q, OB.trumpet(f * k, (0.3 if q < 3 else 0.9) * m.beat, 0.3), pan=0.4)
        if b in (0, 8): m.add('orgd', st, OB.gong(0.5))
        if b >= 8: m.add('org2', st, p_requiem_bell(cf[0], 0.25), pan=-0.35)

    def double(m, q, f, l):
        m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.45), pan=-0.15); m.add('org1', q, OB.trombone(f / 4, l * m.beat * 0.95, 0.35), pan=-0.3)
        m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.35, drone=False), pan=0.15)
        harm_specter(m, 'org1', q, f / 2, chord(prog[int(q // 4)]), l * m.beat * 0.95, 0.5, 'o' if f < hz('A5') else 'a')
    cfg = dict(padwave='saw', padcut=1200, leadwave='saw', lead=0.0, bright=0.55, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5500), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, crash_bars=(8,), rev_level=1.6)
    cfg.update(p or {})
    return image(132, 4, prog, mel, cfg, extra)


@song('sketch_ch11_boss4_b')
def sketch_ch11_boss4_b(p=None):
    """B 旗と剣：トの短調→イの短調・12/8（付点4分の4拍子・8分＝330）・16小節。二人の連携：旗手のトランペットが毎小節の後半で3連の号令を高く、将軍のトロンボーンとチェロが「タッ・タン」の付点で低く刻む。英霊の合唱とホルンと手回しの弦が長い賛歌を3つで重ねる。9小節目で1音上へ。
    【進行と感情】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7 → 同じ形をイの短調で（最後は D7 でトの短調へ戻る）：旗が掲げられる限り、軍は崩れない
    【旋律】付点2分の D5→G5→B♭5 と昇る賛歌。D6 まで、最後は F♯5（導音）
    【音色】トランペット（旗手）・トロンボーン・チェロ（将軍）・ホルン・ティンパニ・軍の小太鼓（章の外）。英霊の合唱（3声）・手回しの弦・葬送の大太鼓（11章）"""
    import make_bgm as OB
    prog = ['Gm', 'Cm7', 'F7', 'Bbmaj7', 'Ebmaj7', 'Am7b5', 'D7', 'D7', 'Am', 'Dm7', 'G7', 'Cmaj7', 'Fmaj7', 'Bm7b5', 'E7', 'D7']
    r1 = [[('D5', 6), ('G5', 3), ('Bb5', 3)], [('Bb5', 6), ('G5', 3), ('Eb5', 3)], [('A5', 6), ('F5', 3), ('C5', 3)], [('D5', 9), ('F5', 3)],
          [('G5', 6), ('Bb5', 3), ('D6', 3)], [('C6', 6), ('Eb5', 6)], [('F#5', 6), ('A5', 3), ('C6', 3)], [('A5', 6), ('F#5', 6)]]
    rows = r1 + [[(_tpn(nn, 2), l) for nn, l in row] for row in r1[:7]] + [r1[7]]
    mel = _rows12(rows)

    def extra(m, b, st, cf, cn):
        for q in (0, 3, 6, 9):   # 将軍の付点の刻み
            m.add('org2', st + q, OB.trombone(cf[0], 1.4 * m.beat, 0.35), pan=-0.3); m.add('org2', st + q + 2, OB.cello(cf[0], 0.9 * m.beat, 0.35), pan=-0.3)
        f = cf[0] * 2
        while f > hz('D5'): f /= 2
        for i, k in enumerate((1, 1, 1, 1.5, 1.5, 1.5, 2)): m.add('org2', st + 6 + i, OB.trumpet(f * k, (0.8 if i < 6 else 2.5) * m.beat, 0.28), pan=0.4)   # 旗手の号令
        m.add('orgd', st, OB.timpani(cf[0], 0.55)); m.add('orgd', st + 6, OB.timpani(cf[0], 0.4)); m.add('orgd', st, p_funeral_drum(0.6))
        for q, v in ((9, 0.2), (10, 0.25), (11, 0.3)): m.add('orgd', st + q, OB.snare(v), pan=0.15)
        if b in (0, 8): m.add('orgd', st, OB.gong(0.5))

    def double(m, q, f, l):
        harm_specter(m, 'org1', q, f / 2, chord(prog[int(q // 12)]), l * m.beat * 0.95, 0.6, 'a')
        m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.4), pan=-0.15); m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.35, drone=False), pan=0.15)
    cfg = dict(padwave='saw', padcut=1200, leadwave='saw', lead=0.0, bright=0.55, bass_pat=[(0, 2.8, 1), (6, 2.8, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5500), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, crash_bars=(8,), rev_level=1.6)
    cfg.update(p or {})
    return image(330, 12, prog, mel, cfg, extra)


@song('sketch_ch11_boss4_c')
def sketch_ch11_boss4_c(p=None):
    """C 不敗の将軍：ホの短調→嬰ヘの短調・5拍子（3＋2・150）・16小節。重い足踏み：ティンパニと戦太鼓と低い金管の和音が3＋2の頭で叩き、英霊の合唱が低く唱え続ける。旋律はトロンボーン・ホルン・合唱の3つで重ね、旗手のトランペットが2小節ごとに号令。9小節目で1音上へ。
    【進行と感情】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7 → 同じ形を嬰ヘの短調で（最後は B7 でホの短調へ戻る）：一度も負けなかった将軍の、重い歩み
    【旋律】3＋2の「長・短・長」。B4–E5–G5 と昇り、C6 まで。最後は D♯5（導音）
    【音色】トロンボーン・ホルン・トランペット（旗手）・ティンパニ・戦太鼓・銅鑼（章の外）。英霊の合唱（唱えと3声）・手回しの弦・骨の鳴子（11章）"""
    import make_bgm as OB
    prog = ['Em', 'Am7', 'D7', 'Gmaj7', 'Cmaj7', 'F#m7b5', 'B7', 'B7', 'F#m', 'Bm7', 'E7', 'Amaj7', 'Dmaj7', 'G#m7b5', 'C#7', 'B7']
    r1 = [['B4', 'E5', 'G5'], ['A5', 'G5', 'E5'], ['F#5', 'A5', 'C6'], ['B5', 'F#5', 'D5'], ['E5', 'G5', 'B5'], ['C6', 'A5', 'F#5'], ['D#5', 'F#5', 'A5'], ['B5', 'F#5', 'D#5']]
    rows = r1 + [[_tpn(nn, 2) for nn in row] for row in r1[:7]] + [r1[7]]
    mel = [n for b, row in enumerate(rows) for n in _grp(b, 5, row, (0, 2, 3), (2, 1, 2))]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 0.6), (3, 0.45)):
            m.add('orgd', st + q, OB.timpani(cf[0], v)); m.add('orgd', st + q, OB.war_drum(v)); _brass_chord(m, st + q, cf, 0.8 * m.beat, v * 0.8)
        m.add('org2', st, v_specter_choir(cf[0], 4.9 * m.beat, 0.5, 'o'), pan=-0.2)   # 低い唱え
        m.add('org2', st, v_hurdy(cf[0], 4.9 * m.beat, 0.3), pan=0.2)
        if b % 2 == 1:
            f = cf[0] * 2
            while f > hz('D5'): f /= 2
            for q, k, l in ((3, 1, 0.33), (3.33, 1, 0.33), (3.67, 1, 0.33), (4, 1.5, 0.9)): m.add('org2', st + q, OB.trumpet(f * k, l * m.beat, 0.3), pan=0.4)
        if b % 2 == 0: m.add('orgd', st + 4, p_bones(0.45), pan=(-0.4, 0.4)[b // 2 % 2])
        if b in (0, 8): m.add('orgd', st, OB.gong(0.5))

    def double(m, q, f, l):
        m.add('org1', q, OB.trombone(f / 4, l * m.beat * 0.95, 0.35), pan=-0.3); m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.45), pan=-0.1)
        harm_specter(m, 'org1', q, f / 2, chord(prog[int(q // 5)]), l * m.beat * 0.95, 0.5, 'o' if f < hz('A5') else 'a')
    cfg = dict(padwave='saw', padcut=1200, leadwave='saw', lead=0.0, bright=0.55, bass_pat=[(0, 2.8, 1), (3, 1.8, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5500), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, crash_bars=(8,), rev_level=1.6)
    cfg.update(p or {})
    return image(150, 5, prog, mel, cfg, extra)


# ━━━━━━━━━━ 11章ステージ4のボス（英霊の将軍と旗手）の完成版（2026-11-11 開発者が案A を選んだ）━━━━━━━━━━
@song('bgm_boss_ch11_s4')
def bgm_boss_ch11_s4(p=None):
    """将軍の号令（11章ステージ4のボス 英霊の将軍と旗手）：ハの短調→ニの短調・132・4拍子・36小節（約65秒）。案A「将軍の号令」。英霊の軍勢（100・4拍子）から2秒で切り替わる（軍の小太鼓の16分の行進で、はっきり違うリズムに）。
    【進行と感情】
      前奏 1〜4      i–i–♭VI–V：銅鑼、低い金管の和音、合唱の和音、旗手のトランペットの号令、小太鼓の連打
      将軍 5〜12     i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7（5度ずつ巡る）：将軍の旋律をホルン・トロンボーン・手回しの弦の3つで重ね、合唱が3声でハモる
      旗手 13〜20    i–♭VI–iv–♭II（ナポリ）／ i–iv–♭II–V：旗手のトランペットが旋律を高く掲げ、合唱が支える
      将軍 21〜28    将軍の主題を1音上（ニの短調）で
      一騎打ち 29〜36 i–♭VI–iv–♭II ／ i–iv–V7–IV7（G7 でハの短調へ戻る）：金管3つと合唱の全員で頂点へ
    【旋律】G4–G4–C5–E♭5–G5 の付点の号令。旗手は G5→A♭5→D♭6、一騎打ちは D6 まで
    【音色】ホルン・トロンボーン・トランペット（旗手）・軍の小太鼓・ティンパニ・戦太鼓・銅鑼（章の外）。手回しの弦・英霊の合唱（3声）・鎮魂の鐘（11章）"""
    import make_bgm as OB
    gen = ['Cm', 'Fm7', 'Bb7', 'Ebmaj7', 'Abmaj7', 'Dm7b5', 'G7', 'G7']
    prog = (['Cm', 'Cm', 'Ab', 'G'] + gen + ['Cm', 'Ab', 'Fm', 'Db', 'Cm', 'Fm', 'Db', 'G'] + ['Dm', 'Gm7', 'C7', 'Fmaj7', 'Bbmaj7', 'Em7b5', 'A7', 'A7']
            + ['Dm', 'Bb', 'Gm', 'Eb', 'Dm', 'Gm', 'A7', 'G7'])
    m1 = [(0, 'G4', 0.75), (0.75, 'G4', 0.25), (1, 'C5', 1), (2, 'Eb5', 1), (3, 'G5', 1), (4, 'Ab5', 2), (6, 'G5', 1), (7, 'F5', 1),
          (8, 'D5', 0.75), (8.75, 'D5', 0.25), (9, 'F5', 1), (10, 'Ab5', 1), (11, 'Bb5', 1), (12, 'G5', 3), (15, 'D5', 1),
          (16, 'C5', 1), (17, 'Eb5', 1), (18, 'G5', 1), (19, 'C6', 1), (20, 'Ab5', 2), (22, 'F5', 1), (23, 'D5', 1), (24, 'B4', 1), (25, 'D5', 1), (26, 'F5', 1), (27, 'Ab5', 1), (28, 'G5', 2), (30, 'D5', 1), (31, 'B4', 1)]
    flag = [(0, 'G5', 1.5), (1.5, 'Eb5', 0.5), (2, 'C5', 1), (3, 'Eb5', 1), (4, 'Ab5', 3), (7, 'G5', 1), (8, 'F5', 1), (9, 'Ab5', 1), (10, 'C6', 2), (12, 'Db6', 2), (14, 'Ab5', 2),
            (16, 'G5', 1), (17, 'C6', 1), (18, 'G5', 2), (20, 'Ab5', 1), (21, 'F5', 1), (22, 'C5', 2), (24, 'F5', 1), (25, 'Ab5', 1), (26, 'Db6', 2), (28, 'B5', 2), (30, 'G5', 1), (31, 'D5', 1)]
    duel = [(0, 'D5', 0.75), (0.75, 'D5', 0.25), (1, 'A5', 1), (2, 'D6', 2), (4, 'C6', 1), (5, 'Bb5', 1), (6, 'F5', 2), (8, 'G5', 1), (9, 'Bb5', 1), (10, 'D6', 1), (11, 'C6', 1), (12, 'Bb5', 2), (14, 'G5', 2),
            (16, 'F5', 1), (17, 'A5', 1), (18, 'D6', 2), (20, 'D6', 1.5), (21.5, 'C6', 0.5), (22, 'Bb5', 2), (24, 'C#6', 2), (26, 'A5', 1), (27, 'E5', 1), (28, 'D5', 1), (29, 'F5', 1), (30, 'G5', 1), (31, 'B4', 1)]
    mel = ([(16 + q, nn, l) for q, nn, l in m1] + [(48 + q, nn, l) for q, nn, l in flag] + [(80 + q, _tpn(nn, 2), l) for q, nn, l in m1] + [(112 + q, nn, l) for q, nn, l in duel])

    def extra(m, b, st, cf, cn):
        intro, flg, duel_ = b < 4, 12 <= b < 20, b >= 28
        k = 0.7 if flg else 1.0
        for i, v in enumerate((0.3, 0.1, 0.15, 0.1, 0.25, 0.1, 0.15, 0.12, 0.3, 0.1, 0.15, 0.1, 0.25, 0.15, 0.2, 0.18)): m.add('orgd', st + i * 0.25, OB.snare(v * k), pan=0.15)   # 行進
        m.add('orgd', st, OB.timpani(cf[0], 0.55)); m.add('orgd', st + 2, OB.timpani(cf[0], 0.4)); m.add('orgd', st, OB.war_drum(0.45))
        m.add('org2', st, v_hurdy(cf[0], 3.9 * m.beat, 0.35), pan=-0.2)
        if intro:
            _brass_chord(m, st, cf, 3.8 * m.beat, 0.35); harm_specter(m, 'org1', st, cf[0] * 2, cf, 3.9 * m.beat, 0.8, 'a')
        else:
            for q in (2.5, 3.5): _brass_chord(m, st + q, cf, 0.45 * m.beat, 0.35 * k)
        if (b % 2 == 1 and not flg) or intro:   # 旗手の号令
            f = cf[0] * 2
            while f > hz('C5'): f /= 2
            for q, kk in ((2, 1), (2 + 1 / 3, 1), (2 + 2 / 3, 1), (3, 1.5)): m.add('org2', st + q, OB.trumpet(f * kk, (0.3 if q < 3 else 0.9) * m.beat, 0.3), pan=0.4)
        if b == 3:
            for i in range(8): m.add('orgd', st + 2 + i * 0.25, OB.snare(0.15 + 0.03 * i), pan=0.15)
        if b in (0, 12, 20, 28): m.add('orgd', st, OB.gong(0.5))
        if b >= 20: m.add('org2', st, p_requiem_bell(cf[0], 0.25), pan=-0.35)

    def double(m, q, f, l):
        tones = chord(prog[int(q // 4)])
        if 48 <= q < 80:   # 旗手：トランペットが旋律を掲げる
            m.add('org1', q, OB.trumpet(f / 2, l * m.beat * 0.95, 0.45), pan=0.3); m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.25), pan=-0.15)
            harm_specter(m, 'org1', q, f / 2, tones, l * m.beat * 0.95, 0.6, 'a')
            return
        m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.45), pan=-0.15); m.add('org1', q, OB.trombone(f / 4, l * m.beat * 0.95, 0.35), pan=-0.3)
        if q >= 112: m.add('org1', q, OB.trumpet(f / 2, l * m.beat * 0.95, 0.3), pan=0.3)
        else: m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.35, drone=False), pan=0.15)
        harm_specter(m, 'org1', q, f / 2, tones, l * m.beat * 0.95, 0.5 if q < 112 else 0.55, 'o' if f < hz('A5') else 'a')
    cfg = dict(padwave='saw', padcut=1200, leadwave='saw', lead=0.0, bright=0.55, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5500), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, crash_bars=(4, 20, 28), rev_level=1.6)
    cfg.update(p or {})
    return image(132, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 11章ステージ8のボス（大戦の大魔導士）の試作：崩れた魔導の塔。結界の柱を3本立てる（柱を壊してから本人を倒す）。星詠みの魔導書・沈黙・連唱。
# ボス曲の決まり：5度ずつ巡る和音（maj7・m7♭5）・旋律を3つで重ねる・後半で1音上へ転調・章の外の楽器（make_bgm）━━━━━━━━━━
@song('sketch_ch11_boss8_a')
def sketch_ch11_boss8_a(p=None):
    """A 三本の結界柱：ヘの短調→トの短調・128・4拍子・16小節。結界の柱が3本、左・中・右で唸る：英霊の合唱が和音の3つの音をそれぞれ持続し、鎮魂の鐘が3拍・4拍・5拍ごとにずれて打つ（3本の柱がそれぞれの周期で脈打つ）。トレモロの弦が魔力の張りつめた空気を。旋律はトロンボーン・ホルン・手回しの弦の3つで重ね、合唱がハモる。9小節目で1音上へ。
    【進行と感情】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7 → 同じ形をトの短調で（最後は C7 でヘの短調へ戻る）：大戦で恐れられた魔導の極み
    【旋律】C5–F5–A♭5 と昇り、D♭6 で張る。最後は E5（導音）
    【音色】トロンボーン・ホルン・トレモロの弦・ティンパニ・戦太鼓・銅鑼（章の外）。英霊の合唱（3本の柱と3声）・鎮魂の鐘（3つの周期）・手回しの弦（11章）"""
    import make_bgm as OB
    prog = ['Fm', 'Bbm7', 'Eb7', 'Abmaj7', 'Dbmaj7', 'Gm7b5', 'C7', 'C7', 'Gm', 'Cm7', 'F7', 'Bbmaj7', 'Ebmaj7', 'Am7b5', 'D7', 'C7']
    m1 = [(0, 'C5', 1), (1, 'F5', 1), (2, 'Ab5', 1.5), (3.5, 'G5', 0.5), (4, 'F5', 1), (5, 'Db5', 1), (6, 'Bb4', 2), (8, 'Eb5', 1), (9, 'G5', 1), (10, 'Bb5', 1.5), (11.5, 'Ab5', 0.5), (12, 'G5', 3), (15, 'Eb5', 1),
          (16, 'F5', 1), (17, 'Ab5', 1), (18, 'C6', 2), (20, 'Bb5', 1), (21, 'Db6', 1), (22, 'G5', 2), (24, 'E5', 1), (25, 'G5', 1), (26, 'Bb5', 1), (27, 'Db6', 1), (28, 'C6', 2), (30, 'G5', 1), (31, 'E5', 1)]
    mel = m1 + [(32 + q, _tpn(nn, 2) if q < 28 else nn, l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        for j, (f, pan) in enumerate(zip(cf[:3], (-0.6, 0.0, 0.6))): m.add('org2', st, v_specter_choir(f, 3.9 * m.beat, 0.35, 'u'), pan=pan)   # 3本の柱
        for per, k, pan in ((3, 0, -0.6), (4, 1, 0.0), (5, 2, 0.6)):   # 3つの周期で脈打つ
            for q in range(4):
                if (b * 4 + q) % per == 0: m.add('org2', st + q, p_requiem_bell(cf[k], 0.3), pan=pan)
        for f in cf[:3]: m.add('fx', st, OB.tremolo(f * 2, 3.9 * m.beat, 0.25), pan=0.3)
        m.add('orgd', st, OB.timpani(cf[0], 0.55)); m.add('orgd', st + 2.5, OB.timpani(cf[0], 0.4)); m.add('orgd', st, OB.war_drum(0.45))
        for q, v in ((1, 0.15), (3, 0.2), (3.5, 0.15)): m.add('orgd', st + q, OB.snare(v), pan=0.15)
        if b % 4 == 3:
            for i in range(6): m.add('orgd', st + 2.5 + i * 0.25, OB.timpani(cf[0], 0.2 + 0.06 * i))
        if b in (0, 8): m.add('orgd', st, OB.gong(0.5))

    def double(m, q, f, l):
        m.add('org1', q, OB.trombone(f / 4, l * m.beat * 0.95, 0.35), pan=-0.3); m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.45), pan=-0.1)
        m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.35, drone=False), pan=0.15)
        harm_specter(m, 'org1', q, f / 2, chord(prog[int(q // 4)]), l * m.beat * 0.95, 0.45, 'o' if f < hz('A5') else 'a')
    cfg = dict(padwave='saw', padcut=1100, leadwave='saw', lead=0.0, bright=0.55, bass_pat=[(0, 1.8, 1), (2.5, 1.3, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 5500), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, fx=0.4, crash_bars=(8,), rev_level=1.8)
    cfg.update(p or {})
    return image(128, 4, prog, mel, cfg, extra)


@song('sketch_ch11_boss8_b')
def sketch_ch11_boss8_b(p=None):
    """B 連唱：ニの短調→ホの短調・7拍子（2＋2＋3・140）・16小節。呪文を連ねて唱える：英霊の合唱が和音の音を1拍ずつずらして次々に唱え（根→3度→5度→8度→…の鎖）、ティンパニと戦太鼓が2＋2＋3の頭で。旋律はホルン・トランペット・手回しの弦の3つで重ねる。9小節目で1音上へ。
    【進行と感情】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7 → 同じ形をホの短調で（最後は A7 でニの短調へ戻る）：途切れない詠唱、次々に放たれる魔法
    【旋律】2＋2＋3の「短・短・長」。A4–D5–F5 と昇り、B♭5 で張る。最後は C♯5（導音）
    【音色】ホルン・トランペット・トロンボーン・ティンパニ・戦太鼓・銅鑼（章の外）。英霊の合唱（連唱と3声）・手回しの弦・骨の鳴子（11章）"""
    import make_bgm as OB
    prog = ['Dm', 'Gm7', 'C7', 'Fmaj7', 'Bbmaj7', 'Em7b5', 'A7', 'A7', 'Em', 'Am7', 'D7', 'Gmaj7', 'Cmaj7', 'F#m7b5', 'B7', 'A7']
    r1 = [['A4', 'D5', 'F5'], ['Bb5', 'G5', 'D5'], ['E5', 'G5', 'Bb5'], ['A5', 'F5', 'C5'], ['D5', 'F5', 'A5'], ['Bb5', 'G5', 'E5'], ['C#5', 'E5', 'G5'], ['A5', 'E5', 'C#5']]
    rows = r1 + [[_tpn(nn, 2) for nn in row] for row in r1[:7]] + [r1[7]]
    mel = [n for b, row in enumerate(rows) for n in _grp(b, 7, row, (0, 2, 4), (2, 2, 3))]

    def extra(m, b, st, cf, cn):
        chain = cf + [cf[0] * 2, cf[1] * 2, cf[2] * 2, cf[0] * 4]
        for i in range(7): m.add('org2', st + i, v_specter_choir(chain[i] / 2 if chain[i] > hz('E4') else chain[i], 0.9 * m.beat, 0.4, 'a'), pan=(-0.5, -0.25, 0.0, 0.25, 0.5, 0.25, 0.0)[i])   # 連唱
        for q, v in ((0, 0.55), (2, 0.4), (4, 0.5)): m.add('orgd', st + q, OB.timpani(cf[0], v)); m.add('orgd', st + q, OB.war_drum(v * 0.8))
        _brass_chord(m, st + 4, cf, 1.2 * m.beat, 0.35)
        if b % 2 == 1: m.add('orgd', st + 6, p_bones(0.45), pan=(-0.4, 0.4)[b // 2 % 2])
        if b % 4 == 3:
            for i in range(6): m.add('orgd', st + 5.5 + i * 0.25, OB.timpani(cf[0], 0.2 + 0.06 * i))
        if b in (0, 8): m.add('orgd', st, OB.gong(0.5))

    def double(m, q, f, l):
        m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.45), pan=-0.15); m.add('org1', q, OB.trumpet(f / 2, l * m.beat * 0.95, 0.3), pan=0.2)
        m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.4, drone=False), pan=0.1)
    cfg = dict(padwave='saw', padcut=1100, leadwave='saw', lead=0.0, bright=0.55, bass_pat=[(0, 1.8, 1), (2, 1.8, 1), (4, 2.8, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5500), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, crash_bars=(8,), rev_level=1.6)
    cfg.update(p or {})
    return image(140, 7, prog, mel, cfg, extra)


@song('sketch_ch11_boss8_c')
def sketch_ch11_boss8_c(p=None):
    """C 星詠みの魔導書：ロの短調→嬰ハの短調・3拍子・144・24小節。魔導書の頁がめくれるように、竪琴が8分で和音を流れ続け、ティンパニが1拍目。英霊の合唱が賛歌のような旋律を3声で、ホルンと手回しの弦が重なる（3つ）。鎮魂の鐘が低く星を詠む。13小節目で1音上へ。
    【進行と感情】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7 ／ i–♭VI–♭II（ナポリ）–V7 → 同じ形を嬰ハの短調で（最後は F♯7 でロの短調へ戻る）：大戦の頃の知の極み、気高い魔導
    【旋律】付点2分と「2拍＋1拍」の賛歌。D6 まで、最後は A♯5（導音）
    【音色】竪琴・ホルン・ティンパニ・トレモロの弦・銅鑼（章の外）。英霊の合唱（3声）・手回しの弦・鎮魂の鐘（11章）"""
    import make_bgm as OB
    prog = ['Bm', 'Em7', 'A7', 'Dmaj7', 'Gmaj7', 'C#m7b5', 'F#7', 'F#7', 'Bm', 'G', 'C', 'F#7',
            'C#m', 'F#m7', 'B7', 'Emaj7', 'Amaj7', 'D#m7b5', 'G#7', 'G#7', 'C#m', 'A', 'D', 'F#7']
    r1 = [[('F#5', 2), ('B5', 1)], [('G5', 3)], [('A5', 2), ('G5', 1)], [('F#5', 3)], [('B5', 2), ('D6', 1)], [('G5', 2), ('E5', 1)], [('A#5', 2), ('C#6', 1)], [('F#5', 3)],
          [('D5', 1), ('F#5', 1), ('B5', 1)], [('D6', 2), ('B5', 1)], [('C6', 2), ('G5', 1)], [('A#5', 3)]]
    rows = r1 + [[(_tpn(nn, 2), l) for nn, l in row] for row in r1[:11]] + [r1[11]]
    mel = _bar3_mel(rows)

    def extra(m, b, st, cf, cn):
        tones = cf + [cf[0] * 2, cf[1] * 2]
        for i, k in enumerate((0, 1, 2, 3, 4, 3)): m.add('pluck', st + i * 0.5, OB.harp(tones[k] * 2, 1.2, 0.35 if i == 0 else 0.25), pan=(-0.35, 0.35)[i % 2])   # 頁をめくる竪琴
        m.add('orgd', st, OB.timpani(cf[0], 0.5)); m.add('orgd', st, p_funeral_drum(0.5))
        for f in cf[:3]: m.add('fx', st, OB.tremolo(f * 2, 2.9 * m.beat, 0.2), pan=0.3)
        if b % 2 == 0: m.add('org2', st, p_requiem_bell(cf[0], 0.3), pan=-0.35)
        if b % 6 == 5:
            for i in range(6): m.add('orgd', st + i * 0.5, OB.timpani(cf[0], 0.2 + 0.06 * i))
        if b in (0, 12): m.add('orgd', st, OB.gong(0.5))

    def double(m, q, f, l):
        harm_specter(m, 'org1', q, f / 2, chord(prog[int(q // 3)]), l * m.beat * 0.95, 0.7, 'a')
        m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.4), pan=-0.15); m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.35, drone=False), pan=0.15)
    cfg = dict(padwave='saw', padcut=1100, leadwave='saw', lead=0.0, bright=0.55, bass_pat=[(0, 2.8, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 5500), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, fx=0.4, pluck=0.35, crash_bars=(12,), rev_level=1.8)
    cfg.update(p or {})
    return image(144, 3, prog, mel, cfg, extra)


# ━━━━━━━━━━ 11章ステージ8のボス（大戦の大魔導士）の完成版（2026-11-11 開発者が案C を選んだ）━━━━━━━━━━
@song('bgm_boss_ch11_s8')
def bgm_boss_ch11_s8(p=None):
    """星詠みの魔導書（11章ステージ8のボス 大戦の大魔導士）：ロの短調→嬰ハの短調・3拍子・144・48小節（約60秒）。案C「星詠みの魔導書」。英霊の軍勢（100・4拍子）から2秒で切り替わる（竪琴の流れる3拍子で、はっきり違うリズムに）。
    【進行と感情】
      前奏 1〜4      i–i–♭VI–V7：銅鑼、竪琴、合唱の和音、ティンパニの連打
      魔導書 5〜16   i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7 ／ i–♭VI–♭II（ナポリ）–V7：竪琴が頁をめくるように流れ、合唱の賛歌をホルンと手回しの弦が重ねる
      詠唱 17〜24    ♭VI–iv7–♭II–V7 ×2：打ち込みが引き、合唱（ウー）が長い詠唱を。鎮魂の鐘が星を詠む
      魔導書 25〜36  魔導書の主題を1音上（嬰ハの短調）で
      極み 37〜48    i–♭VI–iv7–V7 ／ i–♭II–♭VImaj7–V7 ／ i–♭VI–♭II（ロの短調の）–V7：合唱（アー）・ホルン・トランペットの全員で、大戦の魔導の極みへ。F♯7 でロの短調へ戻る
    【旋律】付点2分と「2拍＋1拍」の気高い賛歌。D6 まで
    【音色】竪琴・ホルン・トランペット・ティンパニ・トレモロの弦・銅鑼（章の外）。英霊の合唱（3声）・手回しの弦・鎮魂の鐘・葬送の大太鼓（11章）"""
    import make_bgm as OB
    th = ['Bm', 'Em7', 'A7', 'Dmaj7', 'Gmaj7', 'C#m7b5', 'F#7', 'F#7', 'Bm', 'G', 'C', 'F#7']
    prog = (['Bm', 'Bm', 'G', 'F#7'] + th + ['G', 'Em7', 'C', 'F#7', 'G', 'Em7', 'C', 'F#7']
            + ['C#m', 'F#m7', 'B7', 'Emaj7', 'Amaj7', 'D#m7b5', 'G#7', 'G#7', 'C#m', 'A', 'D', 'G#7']
            + ['C#m', 'A', 'F#m7', 'G#7', 'C#m', 'D', 'Amaj7', 'G#7', 'C#m', 'A', 'D', 'F#7'])
    r1 = [[('F#5', 2), ('B5', 1)], [('G5', 3)], [('A5', 2), ('G5', 1)], [('F#5', 3)], [('B5', 2), ('D6', 1)], [('G5', 2), ('E5', 1)], [('A#5', 2), ('C#6', 1)], [('F#5', 3)],
          [('D5', 1), ('F#5', 1), ('B5', 1)], [('D6', 2), ('B5', 1)], [('C6', 2), ('G5', 1)], [('A#5', 3)]]
    chant = [[('B5', 3)], [('G5', 2), ('E5', 1)], [('E5', 3)], [('F#5', 2), ('A#5', 1)], [('D6', 3)], [('B5', 2), ('G5', 1)], [('C6', 2), ('G5', 1)], [('A#5', 2), ('C#6', 1)]]
    peak = [[('G#5', 2), ('C#6', 1)], [('C#6', 2), ('A5', 1)], [('A5', 2), ('F#5', 1)], [('G#5', 2), ('B#5', 1)], [('C#6', 3)], [('D6', 2), ('A5', 1)], [('C#6', 2), ('G#5', 1)], [('B#5', 3)],
            [('C#5', 1), ('E5', 1), ('G#5', 1)], [('C#6', 2), ('A5', 1)], [('D6', 2), ('F#5', 1)], [('A#5', 3)]]
    mel = _bar3_mel(r1, 4) + _bar3_mel(chant, 16) + _bar3_mel([[(_tpn(nn, 2), l) for nn, l in row] for row in r1], 24) + _bar3_mel(peak, 36)

    def extra(m, b, st, cf, cn):
        intro, ch = b < 4, 16 <= b < 24
        tones = cf + [cf[0] * 2, cf[1] * 2]
        for i, k in enumerate((0, 1, 2, 3, 4, 3)): m.add('pluck', st + i * 0.5, OB.harp(tones[k] * 2, 1.2, (0.35 if i == 0 else 0.25) * (0.8 if ch else 1)), pan=(-0.35, 0.35)[i % 2])   # 頁をめくる竪琴
        m.add('orgd', st, OB.timpani(cf[0], 0.4 if ch else 0.5))
        if not ch:
            m.add('orgd', st, p_funeral_drum(0.5))
            for f in cf[:3]: m.add('fx', st, OB.tremolo(f * 2, 2.9 * m.beat, 0.2), pan=0.3)
        if b % 2 == 0 or ch: m.add('org2', st, p_requiem_bell(cf[0], 0.4 if ch else 0.3), pan=-0.35)
        if intro: harm_specter(m, 'org1', st, cf[0] * 2, cf, 2.9 * m.beat, 0.9, 'a')
        if b in (3, 15, 23, 35, 46):
            for i in range(6): m.add('orgd', st + i * 0.5, OB.timpani(cf[0], 0.2 + 0.06 * i))
        if b in (0, 24, 36): m.add('orgd', st, OB.gong(0.5))

    def double(m, q, f, l):
        tones = chord(prog[int(q // 3)])
        if 48 <= q < 72:   # 詠唱：合唱（ウー）
            harm_specter(m, 'org1', q, f / 2, tones, l * m.beat * 0.95, 1.0, 'u'); m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.3, drone=False), pan=0.15)
            return
        harm_specter(m, 'org1', q, f / 2, tones, l * m.beat * 0.95, 0.7 if q < 108 else 0.75, 'a')
        m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.4), pan=-0.15)
        if q >= 108: m.add('org1', q, OB.trumpet(f / 2, l * m.beat * 0.95, 0.28), pan=0.3)
        else: m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.35, drone=False), pan=0.15)
    cfg = dict(padwave='saw', padcut=1100, leadwave='saw', lead=0.0, bright=0.55, bass_pat=[(0, 2.8, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 5500), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, fx=0.4, pluck=0.35, crash_bars=(4, 24, 36), rev_level=1.8)
    cfg.update(p or {})
    return image(144, 3, prog, mel, cfg, extra)


# ━━━━━━━━━━ 11章ステージ12のボス（半魔族の宰相 → 三英傑）の試作：封印の戦いがあった中心の祭壇。王家の宰相（ネクロマンサー）が、忠誠を誓った国王の命令に背いてでも王国の仇を取るため、禁忌として自身を代償に三英傑（勇者・豪傑のドワーフ・英傑のエルフ）を蘇らせる。
# かつて国を守るために命を散らす覚悟で戦った三英傑の、意志の強さ（2026-11-11 開発者）。三英傑の動機（1–5–8 と昇り、♭6 から 5 へ：霊廟の曲と同じ）。勇者＝トランペット、豪傑＝手回しの弦とトロンボーン、英傑＝合唱。
# ボス曲の決まり：5度ずつ巡る和音・旋律を3つで重ねる・後半で1音上へ転調・章の外の金管と打楽器 ━━━━━━━━━━
def _hero_trio(m, q, f, l, tones, k=1.0, vowel='a'):
    """三英傑が同じ旋律を重ねる：勇者（トランペット）・豪傑（手回しの弦とトロンボーン）・英傑（合唱3声）"""
    import make_bgm as OB
    m.add('org1', q, OB.trumpet(f / 2, l * m.beat * 0.95, 0.32 * k), pan=0.3)
    m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.35 * k, drone=False), pan=-0.1); m.add('org1', q, OB.trombone(f / 4, l * m.beat * 0.95, 0.3 * k), pan=-0.3)
    harm_specter(m, 'org1', q, f / 2, tones, l * m.beat * 0.95, 0.55 * k, vowel)


def _ritual_bar(m, st, cf, dur):
    """宰相の禁忌の儀式：低い亡霊の唱え・鎮魂の鐘・骨の鳴子（死者が起き上がる）"""
    harm_specter(m, 'org2', st, cf[0], cf, dur, 1.5, 'u')
    m.add('org2', st, v_hurdy(cf[0], dur, 1.1), pan=-0.2)
    m.add('org2', st, p_requiem_bell(cf[0], 0.7), pan=-0.35)
    m.add('orgd', st, p_funeral_drum(0.9))
    for q in (1.5, 3.25): m.add('orgd', st + q, p_bones(0.45), pan=(-0.4, 0.4)[int(q) % 2])


@song('sketch_ch11_boss12_a')
def sketch_ch11_boss12_a(p=None):
    """A 三英傑の誓い：ニの短調→ホの短調・120・4拍子・20小節。1〜4小節は宰相の禁忌の儀式（低い亡霊の唱え・鐘・骨の鳴子、和音が半音でずれる）。5小節目で三英傑の動機が3人の楽器で一斉に響き、軍の小太鼓とティンパニの行進に。13小節目で1音上へ。
    【進行と感情】儀式 i–vii°–♭iii（B♭m）–V ／ 誓い i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7（5度ずつ巡る）→ ホの短調で（最後は A7 でニの短調へ戻る）：命を散らす覚悟で国を守った英雄の、揺るがない意志
    【旋律】三英傑の動機（D5–A5–D6、B♭5–A5）から。最後は C♯5（導音）
    【音色】トランペット（勇者）・トロンボーン・ホルン・軍の小太鼓・ティンパニ・戦太鼓・銅鑼（章の外）。手回しの弦（豪傑）・英霊の合唱（英傑・3声）・鎮魂の鐘・骨の鳴子・葬送の大太鼓（11章）"""
    import make_bgm as OB
    prog = ['Dm', 'C#dim', 'Bbm', 'A', 'Dm', 'Gm7', 'C7', 'Fmaj7', 'Bbmaj7', 'Em7b5', 'A7', 'A7', 'Em', 'Am7', 'D7', 'Gmaj7', 'Cmaj7', 'F#m7b5', 'B7', 'A7']
    m1 = [(0, 'D5', 1), (1, 'A5', 1), (2, 'D6', 2), (4, 'Bb5', 1.5), (5.5, 'A5', 0.5), (6, 'G5', 2), (8, 'E5', 1), (9, 'G5', 1), (10, 'C6', 1.5), (11.5, 'Bb5', 0.5), (12, 'A5', 3), (15, 'F5', 1),
          (16, 'D6', 1.5), (17.5, 'C6', 0.5), (18, 'Bb5', 1), (19, 'F5', 1), (20, 'G5', 1), (21, 'Bb5', 1), (22, 'E5', 2), (24, 'C#5', 1), (25, 'E5', 1), (26, 'A5', 1), (27, 'C#6', 1), (28, 'A5', 2), (30, 'E5', 1), (31, 'C#5', 1)]
    mel = [(16 + q, nn, l) for q, nn, l in m1] + [(48 + q, _tpn(nn, 2) if q < 28 else nn, l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        if b < 4: _ritual_bar(m, st, cf, 3.9 * m.beat); return
        for i, v in enumerate((0.3, 0.1, 0.15, 0.1, 0.25, 0.1, 0.15, 0.12, 0.3, 0.1, 0.15, 0.1, 0.25, 0.15, 0.2, 0.18)): m.add('orgd', st + i * 0.25, OB.snare(v), pan=0.15)
        m.add('orgd', st, OB.timpani(cf[0], 0.55)); m.add('orgd', st + 2, OB.timpani(cf[0], 0.4)); m.add('orgd', st, OB.war_drum(0.45))
        for q in (2.5, 3.5): _brass_chord(m, st + q, cf, 0.45 * m.beat, 0.3)
        if b % 4 == 3:
            for i in range(6): m.add('orgd', st + 2.5 + i * 0.25, OB.timpani(cf[0], 0.2 + 0.06 * i))
        if b in (4, 12): m.add('orgd', st, OB.gong(0.55))
        if b >= 12: m.add('org2', st, p_requiem_bell(cf[0], 0.25), pan=-0.35)

    def double(m, q, f, l): _hero_trio(m, q, f, l, chord(prog[int(q // 4)]))
    cfg = dict(padwave='saw', padcut=1100, leadwave='saw', lead=0.0, bright=0.55, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5500), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, crash_bars=(4, 12), rev_level=1.7)
    cfg.update(p or {})
    return image(120, 4, prog, mel, cfg, extra)


@song('sketch_ch11_boss12_b')
def sketch_ch11_boss12_b(p=None):
    """B 意志の行進：ロの短調→嬰ハの短調・12/8（付点4分の4拍子・8分＝300）・16小節。気高い6拍子の進軍。三英傑の動機を2小節ずつ、勇者（トランペット）→ 豪傑（手回しの弦とトロンボーン）→ 英傑（合唱）が受け継ぎ、7小節目から3人がそろう。9小節目で1音上へ、ずっと3人で。軍の小太鼓が付点の行進、ティンパニ。
    【進行と感情】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7 → 同じ形を嬰ハの短調で（最後は F♯7 でロの短調へ戻る）：三人で並び立ち、もう一度国を守る
    【旋律】三英傑の動機（B4–F♯5–B5、G5–F♯5）を付点4分で。D6 まで、最後は C♯5
    【音色】トランペット（勇者）・トロンボーン・ホルン・軍の小太鼓・ティンパニ・戦太鼓・銅鑼（章の外）。手回しの弦（豪傑）・英霊の合唱（英傑・3声）・鎮魂の鐘（11章）"""
    import make_bgm as OB
    prog = ['Bm', 'Em7', 'A7', 'Dmaj7', 'Gmaj7', 'C#m7b5', 'F#7', 'F#7', 'C#m', 'F#m7', 'B7', 'Emaj7', 'Amaj7', 'D#m7b5', 'G#7', 'F#7']
    r1 = [[('B4', 3), ('F#5', 3), ('B5', 6)], [('G5', 6), ('F#5', 3), ('E5', 3)], [('C#5', 3), ('E5', 3), ('A5', 6)], [('F#5', 9), ('D5', 3)],
          [('B5', 3), ('G5', 3), ('D6', 6)], [('G5', 6), ('E5', 6)], [('A#5', 3), ('C#6', 3), ('F#5', 6)], [('F#5', 6), ('C#5', 6)]]
    rows = r1 + [[(_tpn(nn, 2), l) for nn, l in row] for row in r1[:7]] + [r1[7]]
    mel = _rows12(rows)

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 0.3), (2, 0.15), (3, 0.25), (5, 0.15), (6, 0.3), (8, 0.15), (9, 0.25), (10, 0.18), (11, 0.22)): m.add('orgd', st + q, OB.snare(v), pan=0.15)
        m.add('orgd', st, OB.timpani(cf[0], 0.55)); m.add('orgd', st + 6, OB.timpani(cf[0], 0.4)); m.add('orgd', st, OB.war_drum(0.45))
        for q in (3, 9): _brass_chord(m, st + q, cf, 1.3 * m.beat, 0.3)
        m.add('org2', st, v_hurdy(cf[0], 11.8 * m.beat, 0.3), pan=-0.2)
        if b in (0, 8): m.add('orgd', st, OB.gong(0.55))
        if b >= 8: m.add('org2', st, p_requiem_bell(cf[0], 0.25), pan=-0.35)

    def double(m, q, f, l):
        import make_bgm as OB
        tones = chord(prog[int(q // 12)]); who = int(q // 24)
        if who == 0: m.add('org1', q, OB.trumpet(f / 2, l * m.beat * 0.95, 0.55), pan=0.3); m.add('org1', q, OB.horns(f / 2, l * m.beat * 0.95, 0.3), pan=-0.1)
        elif who == 1: m.add('org1', q, v_hurdy(f / 2, l * m.beat * 0.95, 0.6, drone=False), pan=-0.1); m.add('org1', q, OB.trombone(f / 4, l * m.beat * 0.95, 0.45), pan=-0.3)
        elif who == 2: harm_specter(m, 'org1', q, f / 2, tones, l * m.beat * 0.95, 1.0, 'a')
        else: _hero_trio(m, q, f, l, tones)
    cfg = dict(padwave='saw', padcut=1100, leadwave='saw', lead=0.0, bright=0.55, bass_pat=[(0, 2.8, 1), (6, 2.8, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5500), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, crash_bars=(8,), rev_level=1.7)
    cfg.update(p or {})
    return image(300, 12, prog, mel, cfg, extra)


@song('sketch_ch11_boss12_c')
def sketch_ch11_boss12_c(p=None):
    """C 禁忌と誓い：ニの短調／ニ長調→ホ長調・108・4拍子・24小節。宰相の禁忌（ニの短調の儀式）と、三英傑の誓い（ニ長調の賛歌）が向き合う。1〜4 儀式 → 5〜12 三英傑の賛歌（長調。動機の ♭6（B♭）だけを借りて、悲しみを含んだ覚悟に）→ 13〜16 戦い（ニの短調、ナポリの♭II）→ 17〜24 賛歌を1音上（ホ長調）で、全員と鐘。
    【進行と感情】儀式 i–vii°–♭iii–V ／ 賛歌 I–V–vi–IV ／ I–♭VI–♭VII–V（英雄の終止）／ 戦い i–iv7–♭II–V7 ／ 賛歌（ホ長調、最後は A7 でニの短調へ戻る）：国のために命を散らした覚悟が、死してなお揺るがない
    【旋律】三英傑の動機を長調で（D5–A5–D6、C♯6–B5–A5）。♭VI の所で B♭5
    【音色】トランペット（勇者）・トロンボーン・ホルン・ティンパニ・軍の小太鼓・銅鑼（章の外）。手回しの弦（豪傑）・英霊の合唱（英傑・3声）・鎮魂の鐘・骨の鳴子・葬送の大太鼓（11章）"""
    import make_bgm as OB
    hymn = ['D', 'A', 'Bm', 'G', 'D', 'Bb', 'C', 'A']
    prog = ['Dm', 'C#dim', 'Bbm', 'A'] + hymn + ['Dm', 'Gm7', 'Eb', 'A7'] + ['E', 'B', 'C#m', 'A', 'E', 'C', 'D', 'A7']
    h = [(0, 'D5', 1), (1, 'A5', 1), (2, 'D6', 2), (4, 'C#6', 1.5), (5.5, 'B5', 0.5), (6, 'A5', 2), (8, 'B5', 1), (9, 'D6', 1), (10, 'F#5', 2), (12, 'G5', 3), (15, 'B5', 1),
         (16, 'A5', 1), (17, 'F#5', 1), (18, 'D6', 2), (20, 'D6', 1.5), (21.5, 'C6', 0.5), (22, 'Bb5', 2), (24, 'C6', 1), (25, 'G5', 1), (26, 'E5', 2), (28, 'C#6', 2), (30, 'A5', 2)]
    fight = [(0, 'D5', 1), (1, 'A5', 1), (2, 'D6', 2), (4, 'Bb5', 1.5), (5.5, 'A5', 0.5), (6, 'G5', 2), (8, 'G5', 1), (9, 'Bb5', 1), (10, 'Eb6', 2), (12, 'C#6', 2), (14, 'A5', 2)]
    mel = [(16 + q, nn, l) for q, nn, l in h] + [(48 + q, nn, l) for q, nn, l in fight] + [(64 + q, _tpn(nn, 2) if q < 28 else nn, l) for q, nn, l in h]

    def extra(m, b, st, cf, cn):
        if b < 4: _ritual_bar(m, st, cf, 3.9 * m.beat); return
        fight_ = 12 <= b < 16
        m.add('orgd', st, OB.timpani(cf[0], 0.55)); m.add('orgd', st + 2, OB.timpani(cf[0], 0.4))
        if fight_:
            for i, v in enumerate((0.3, 0.1, 0.15, 0.1, 0.25, 0.1, 0.15, 0.12, 0.3, 0.1, 0.15, 0.1, 0.25, 0.15, 0.2, 0.18)): m.add('orgd', st + i * 0.25, OB.snare(v), pan=0.15)
            m.add('orgd', st, OB.war_drum(0.5)); _brass_chord(m, st + 2.5, cf, 0.45 * m.beat, 0.35)
        else:
            for q, v in ((0, 0.25), (1, 0.12), (2, 0.2), (3, 0.12), (3.5, 0.15)): m.add('orgd', st + q, OB.snare(v), pan=0.15)
            _brass_chord(m, st, cf, 1.8 * m.beat, 0.28)
        m.add('org2', st, v_hurdy(cf[0], 3.9 * m.beat, 0.3), pan=-0.2)
        if b >= 16: m.add('org2', st, p_requiem_bell(cf[0], 0.25), pan=-0.35)
        if b in (4, 12, 16): m.add('orgd', st, OB.gong(0.55))

    def double(m, q, f, l): _hero_trio(m, q, f, l, chord(prog[int(q // 4)]), 1.1 if q < 48 or q >= 64 else 1.0)
    cfg = dict(padwave='saw', padcut=1100, leadwave='saw', lead=0.0, bright=0.55, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.2, 5500), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, crash_bars=(4, 16), rev_level=1.8)
    cfg.update(p or {})
    return image(108, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 11章ステージ12のボス（宰相→三英傑）の試作・2回目（2026-11-11 開発者：「もう少し英雄感を。過去の勇者って感じに」）
# 長調と古い旋法（ミクソリディア・ドリア）、英雄の終止（♭VI–♭VII–I）、4度・5度で跳ぶ金管の呼び声と付点、大きな合唱（2章の合唱）も重ねる ━━━━━━━━━━
def _hero_brass(m, q, f, l, tones, k=1.0):
    """伝説の英雄の旋律：トランペット（勇者）・ホルン・トロンボーン・大きな合唱と英霊の合唱・手回しの弦"""
    import make_bgm as OB
    d = l * m.beat * 0.95
    m.add('org1', q, OB.trumpet(f / 2, d, 0.4 * k), pan=0.25); m.add('org1', q, OB.horns(f / 2, d, 0.45 * k), pan=-0.15)
    m.add('org1', q, OB.trombone(f / 4, d, 0.28 * k), pan=-0.3); m.add('org1', q, v_hurdy(f / 2, d, 0.22 * k, drone=False), pan=0.1)
    harm_choir(m, 'org1', q, f / 2, tones, d, _choir_vel(f / 2) * 0.35 * k, 'a')


@song('sketch_ch11_boss12_d')
def sketch_ch11_boss12_d(p=None):
    """D 伝説の勇者：ニ長調（ミクソリディア）→ホ長調・112・4拍子・20小節。1〜4小節は宰相の禁忌の儀式（ニの短調）。5小節目で夜が明けるようにニ長調へ開け、三英傑の動機（D5–A5–D6）を長調で、トランペット・ホルン・大きな合唱が高らかに。ミクソリディアの C（♭VII）が古い時代の響き。13小節目で1音上へ。
    【進行と感情】儀式 i–vii°–♭iii–V ／ 伝説 I–♭VII–IV–I ／ vi–IV–ii7–V → ホ長調で（最後は A でニの短調の儀式へ戻る）：語り継がれる勇者たちが、もう一度剣を取る
    【旋律】三英傑の動機を長調で。付点のはずみで G5–B5–D6 と駆け上がり、E6 で張る
    【音色】トランペット（勇者）・ホルン・トロンボーン・大きな合唱・ティンパニ・軍の小太鼓・弦の合奏・銅鑼（章の外）。手回しの弦・英霊の合唱・鎮魂の鐘・骨の鳴子（11章）"""
    import make_bgm as OB
    prog = ['Dm', 'C#dim', 'Bbm', 'A', 'D', 'C', 'G', 'D', 'Bm', 'G', 'Em7', 'A', 'E', 'D', 'A', 'E', 'C#m', 'A', 'F#m7', 'A']
    m1 = [(0, 'D5', 1), (1, 'A5', 1), (2, 'D6', 2), (4, 'C6', 1.5), (5.5, 'G5', 0.5), (6, 'E5', 2), (8, 'D5', 0.75), (8.75, 'D5', 0.25), (9, 'G5', 1), (10, 'B5', 1), (11, 'D6', 1), (12, 'A5', 3), (15, 'F#5', 1),
          (16, 'B5', 1), (17, 'D6', 1), (18, 'F#5', 2), (20, 'G5', 1), (21, 'B5', 1), (22, 'E6', 2), (24, 'D6', 1.5), (25.5, 'B5', 0.5), (26, 'G5', 2), (28, 'A5', 2), (30, 'C#6', 1), (31, 'E5', 1)]
    mel = [(16 + q, nn, l) for q, nn, l in m1] + [(48 + q, _tpn(nn, 2) if q < 28 else nn, l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        if b < 4: _ritual_bar(m, st, cf, 3.9 * m.beat); return
        m.add('orgd', st, OB.timpani(cf[0], 0.55)); m.add('orgd', st + 2, OB.timpani(cf[0], 0.4)); m.add('orgd', st, OB.war_drum(0.4))
        for q, v in ((0, 0.25), (1, 0.12), (1.5, 0.15), (2, 0.2), (3, 0.12), (3.5, 0.18)): m.add('orgd', st + q, OB.snare(v), pan=0.15)
        for j, f in enumerate(cf[:3]): m.add('org2', st, OB.strings(f * 2, 3.9 * m.beat, 0.3), pan=(-0.3, 0.0, 0.3)[j])
        _brass_chord(m, st + 2.5, cf, 0.5 * m.beat, 0.3)
        if b % 2 == 1:   # 勇者の呼び声（4度・5度）
            f = cf[0]
            while f > hz('A4'): f /= 2
            while f < hz('D4'): f *= 2
            for q, kk, l in ((2, 1, 0.33), (2.33, 1, 0.33), (2.67, 1, 0.33), (3, 1.5, 1)): m.add('org2', st + q, OB.trumpet(f * kk, l * m.beat, 0.25), pan=0.45)
        if b % 4 == 3:
            for i in range(6): m.add('orgd', st + 2.5 + i * 0.25, OB.timpani(cf[0], 0.2 + 0.06 * i))
        if b in (4, 12): m.add('orgd', st, OB.gong(0.55))
        if b >= 12: m.add('org2', st, p_requiem_bell(cf[0], 0.22), pan=-0.35)

    def double(m, q, f, l): _hero_brass(m, q, f, l, chord(prog[int(q // 4)]))
    cfg = dict(padwave='saw', padcut=1200, leadwave='saw', lead=0.0, bright=0.6, bass_pat=[(0, 1.8, 1), (2, 1.3, 1), (3.5, 0.45, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.2, 5500), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, crash_bars=(4, 12), rev_level=1.8)
    cfg.update(p or {})
    return image(112, 4, prog, mel, cfg, extra)


@song('sketch_ch11_boss12_e')
def sketch_ch11_boss12_e(p=None):
    """E 英雄の凱歌：ハ長調→ニ長調・12/8（付点4分の4拍子・8分＝324）・16小節。古い英雄譚の凱歌：軍の小太鼓が付点のはずみで駆け、ティンパニ。トランペット・ホルン・大きな合唱が付点4分の凱歌を、ホルンが4度・5度の呼び声で答える。♭VII（B♭）の古い響きと、英雄の終止（♭VI–♭VII–I）。9小節目で1音上へ。
    【進行と感情】I–V–vi–IV ／ I–♭VII–IV–V → ニ長調で（最後は G でハ長調へ戻る）：昔、国を救った勇者たちの凱旋の歌
    【旋律】G4–C5–G5 と4度・5度で跳ね上がる凱歌。D6 まで
    【音色】トランペット（勇者）・ホルン・トロンボーン・大きな合唱・ティンパニ・軍の小太鼓・弦の合奏・銅鑼（章の外）。手回しの弦・英霊の合唱（11章）"""
    import make_bgm as OB
    prog = ['C', 'G', 'Am', 'F', 'C', 'Bb', 'F', 'G', 'D', 'A', 'Bm', 'G', 'D', 'C', 'G', 'G']
    r1 = [[('G4', 3), ('C5', 3), ('G5', 6)], [('B5', 3), ('A5', 3), ('G5', 6)], [('E5', 3), ('A5', 3), ('C6', 6)], [('A5', 9), ('F5', 3)],
          [('G5', 3), ('E5', 3), ('C6', 6)], [('D6', 6), ('Bb5', 6)], [('A5', 3), ('C6', 3), ('F5', 6)], [('G5', 6), ('D5', 6)]]
    rows = r1 + [[(_tpn(nn, 2), l) for nn, l in row] for row in r1[:7]] + [r1[7]]
    mel = _rows12(rows)

    def extra(m, b, st, cf, cn):
        for g in (0, 3, 6, 9):
            for d, v in ((0, 0.28), (2, 0.18)): m.add('orgd', st + g + d, OB.snare(v), pan=0.15)
        m.add('orgd', st, OB.timpani(cf[0], 0.55)); m.add('orgd', st + 6, OB.timpani(cf[0], 0.4)); m.add('orgd', st, OB.war_drum(0.4))
        for j, f in enumerate(cf[:3]): m.add('org2', st, OB.strings(f * 2, 11.8 * m.beat, 0.28), pan=(-0.3, 0.0, 0.3)[j])
        f = cf[0]
        while f > hz('G4'): f /= 2
        while f < hz('C4'): f *= 2
        for q, kk, l in ((9, 1, 1.4), (10.5, 1.5, 1.4)): m.add('org2', st + q, OB.horns(f * kk, l * m.beat, 0.3), pan=0.4)   # ホルンの呼び声
        if b in (0, 8): m.add('orgd', st, OB.gong(0.55))

    def double(m, q, f, l): _hero_brass(m, q, f, l, chord(prog[int(q // 12)]))
    cfg = dict(padwave='saw', padcut=1200, leadwave='saw', lead=0.0, bright=0.6, bass_pat=[(0, 2.8, 1), (6, 2.8, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5500), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, crash_bars=(8,), rev_level=1.7)
    cfg.update(p or {})
    return image(324, 12, prog, mel, cfg, extra)


@song('sketch_ch11_boss12_f')
def sketch_ch11_boss12_f(p=None):
    """F 封印の英雄：ニのドリア→ホのドリア・84・4拍子・16小節。大きくゆったりした英雄の賛歌（半分の速さの壮大さ）。トランペット・ホルン・大きな合唱が2分音符の長い旋律を、トレモロの弦とティンパニの連打が下で燃える。英雄の終止（♭VI–♭VII–i）を何度も。9小節目で1音上へ。
    【進行と感情】i–♭VI–♭III–♭VII ／ i–♭VI–♭VII–V → ホのドリアで（最後は A でニへ戻る）：魔を封じた勇者たちの、伝説の一戦
    【旋律】D5→A5→D6 と大きく昇り、C6・E6 まで長く。最後は C♯6→A5
    【音色】トランペット（勇者）・ホルン・トロンボーン・大きな合唱・ティンパニ・トレモロの弦・軍の小太鼓・銅鑼（章の外）。手回しの弦・英霊の合唱・鎮魂の鐘（11章）"""
    import make_bgm as OB
    prog = ['Dm', 'Bb', 'F', 'C', 'Dm', 'Bb', 'C', 'A', 'Em', 'C', 'G', 'D', 'Em', 'C', 'D', 'A']
    m1 = [(0, 'D5', 2), (2, 'A5', 2), (4, 'D6', 3), (7, 'C6', 1), (8, 'C6', 2), (10, 'A5', 2), (12, 'G5', 3), (15, 'E5', 1),
          (16, 'F5', 2), (18, 'A5', 2), (20, 'Bb5', 2), (22, 'D6', 2), (24, 'C6', 2), (26, 'E6', 2), (28, 'C#6', 2), (30, 'A5', 2)]
    mel = m1 + [(32 + q, _tpn(nn, 2) if q < 28 else nn, l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        for f in cf[:3]: m.add('fx', st, OB.tremolo(f * 2, 3.9 * m.beat, 0.28), pan=0.3)
        m.add('orgd', st, OB.timpani(cf[0], 0.6)); m.add('orgd', st + 2, OB.timpani(cf[0], 0.45))
        for i in range(4): m.add('orgd', st + 3 + i * 0.25, OB.timpani(cf[0], 0.2 + 0.06 * i))
        for q, v in ((0, 0.25), (1.5, 0.15), (2, 0.2), (3.5, 0.15)): m.add('orgd', st + q, OB.snare(v), pan=0.15)
        _brass_chord(m, st, cf, 1.8 * m.beat, 0.3); _brass_chord(m, st + 2, cf, 1.8 * m.beat, 0.25)
        m.add('org2', st, v_hurdy(cf[0], 3.9 * m.beat, 0.25), pan=-0.2)
        if b % 2 == 0: m.add('org2', st, p_requiem_bell(cf[0], 0.22), pan=-0.35)
        if b in (0, 8): m.add('orgd', st, OB.gong(0.55))

    def double(m, q, f, l): _hero_brass(m, q, f, l, chord(prog[int(q // 4)]))
    cfg = dict(padwave='saw', padcut=1200, leadwave='saw', lead=0.0, bright=0.6, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 5500), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, fx=0.4, crash_bars=(8,), rev_level=1.9)
    cfg.update(p or {})
    return image(84, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 11章ステージ12のボス（宰相→三英傑）の試作・3回目（2026-11-11 開発者：「3人の個性を出せますか。豪傑のドワーフ、賢聖のエルフ、救世の勇者」）
# 豪傑のドワーフ＝3章のドワーフの鍛冶の槌（低く柔らかく）・ドワーフの男声合唱・低いトロンボーン、どっしりした付点の足踏み（ミクソリディアの ♭7）
# 賢聖のエルフ＝竪琴・笛・高い合唱、神聖で知的な響き（リディアの ♯4）。救世の勇者＝トランペットの付点の号令と明るい長調、三英傑の動機 ━━━━━━━━━━
def _dwarf_hit(m, st, cf, v=1.0):
    """豪傑のドワーフ：鍛冶の槌（低く柔らかく）と戦太鼓"""
    import make_bgm as OB
    m.add('orgd', st, OB.forge(0.18 * v, 300), pan=-0.35); m.add('orgd', st, OB.war_drum(0.45 * v))


def _elf_harp(m, st, cf, beats, step=0.5, v=1.0):
    """賢聖のエルフ：竪琴が和音を流れる（リディアの ♯4 を混ぜる）"""
    import make_bgm as OB
    tones = [cf[0], cf[1], cf[0] * 2 ** (6 / 12), cf[2], cf[0] * 2]
    for i in range(int(beats / step)): m.add('pluck', st + i * step, OB.harp(tones[(0, 1, 2, 3, 4, 3, 2, 1)[i % 8]] * 2, 1.2, (0.3 if i % 4 == 0 else 0.22) * v), pan=(0.3, 0.5)[i % 2])


def _hero_call(m, st, cf, q0=2, v=1.0):
    """救世の勇者：トランペットの3連の号令（根→5度）"""
    import make_bgm as OB
    f = cf[0]
    while f > hz('A4'): f /= 2
    while f < hz('D4'): f *= 2
    for q, kk, l in ((q0, 1, 0.33), (q0 + 1 / 3, 1, 0.33), (q0 + 2 / 3, 1, 0.33), (q0 + 1, 1.5, 1)): m.add('org2', st + q, OB.trumpet(f * kk, l * m.beat, 0.3 * v), pan=0.15)


@song('sketch_ch11_boss12_g')
def sketch_ch11_boss12_g(p=None):
    """G 三人の名乗り：ニ長調→ホ長調・112・4拍子・24小節。宰相の禁忌の儀式（1〜4）のあと、三英傑が4小節ずつ名乗りを上げる：豪傑のドワーフ（5〜8：低い金管とドワーフの合唱、鍛冶の槌、ミクソリディアの C）→ 賢聖のエルフ（9〜12：笛と竪琴と高い合唱、リディアの G♯）→ 救世の勇者（13〜16：トランペットの号令、小太鼓、英雄の終止 ♭VI–♭VII）。17小節目で1音上へ、3人がそろう（勇者の旋律の下でドワーフの足踏みとエルフの竪琴が同時に）。
    【進行と感情】儀式 i–vii°–♭iii–V ／ ドワーフ I–♭VII–IV–I ／ エルフ I–II（リディア）–vi–V ／ 勇者 I–♭VI–♭VII–V ／ 3人 I–♭VII–IV–I–vi–IV–ii7–V（ホ長調、最後は A でニの短調の儀式へ）
    【旋律】ドワーフ D5–D5–A4–C5 のどっしりした付点（1オクターブ下で）。エルフ A5–G♯5–F♯5 と流れる。勇者 D5–A5–D6 の三英傑の動機
    【音色】ドワーフ：トロンボーン・ドワーフの合唱・鍛冶の槌・戦太鼓。エルフ：笛・竪琴・合唱（高く）。勇者：トランペット・ホルン・軍の小太鼓。ティンパニ・大きな合唱・銅鑼（章の外）。英霊の合唱・手回しの弦・鎮魂の鐘（11章）"""
    import make_bgm as OB
    prog = ['Dm', 'C#dim', 'Bbm', 'A', 'D', 'C', 'G', 'D', 'D', 'E', 'Bm', 'A', 'D', 'Bb', 'C', 'A', 'E', 'D', 'A', 'E', 'C#m', 'A', 'F#m7', 'A']
    dwarf = [(0, 'D5', 1.5), (1.5, 'D5', 0.5), (2, 'A4', 1), (3, 'C5', 1), (4, 'C5', 1.5), (5.5, 'C5', 0.5), (6, 'G4', 2), (8, 'G4', 1), (9, 'B4', 1), (10, 'D5', 1), (11, 'G5', 1), (12, 'F#5', 2), (14, 'D5', 2)]
    elf = [(0, 'A5', 2), (2, 'G#5', 1), (3, 'F#5', 1), (4, 'E5', 1), (5, 'F#5', 1), (6, 'G#5', 1), (7, 'B5', 1), (8, 'D6', 2), (10, 'C#6', 1), (11, 'B5', 1), (12, 'C#6', 2), (14, 'A5', 2)]
    hero = [(0, 'D5', 0.75), (0.75, 'D5', 0.25), (1, 'A5', 1), (2, 'D6', 2), (4, 'D6', 1.5), (5.5, 'C6', 0.5), (6, 'Bb5', 2), (8, 'C6', 1), (9, 'E6', 1), (10, 'G5', 2), (12, 'A5', 2), (14, 'C#6', 2)]
    unite = [(0, 'D5', 1), (1, 'A5', 1), (2, 'D6', 2), (4, 'C6', 1.5), (5.5, 'G5', 0.5), (6, 'E5', 2), (8, 'D5', 0.75), (8.75, 'D5', 0.25), (9, 'G5', 1), (10, 'B5', 1), (11, 'D6', 1), (12, 'A5', 3), (15, 'F#5', 1),
             (16, 'B5', 1), (17, 'D6', 1), (18, 'F#5', 2), (20, 'G5', 1), (21, 'B5', 1), (22, 'E6', 2), (24, 'D6', 1.5), (25.5, 'B5', 0.5), (26, 'G5', 2)]
    mel = ([(16 + q, nn, l) for q, nn, l in dwarf] + [(32 + q, nn, l) for q, nn, l in elf] + [(48 + q, nn, l) for q, nn, l in hero]
           + [(64 + q, _tpn(nn, 2), l) for q, nn, l in unite] + [(92, 'A5', 2), (94, 'C#6', 1), (95, 'E5', 1)])

    def extra(m, b, st, cf, cn):
        if b < 4: _ritual_bar(m, st, cf, 3.9 * m.beat); return
        who = (b - 4) // 4 if b < 16 else 3   # 0 ドワーフ・1 エルフ・2 勇者・3 3人
        m.add('orgd', st, OB.timpani(cf[0], 0.5 if who != 1 else 0.35))
        if who in (0, 3):
            for q in (0, 2): _dwarf_hit(m, st + q, cf, 1.0 if who == 0 else 0.7)
            for q, f in ((0, cf[0]), (1.5, cf[0]), (2, cf[2])): m.add('org2', st + q, OB.trombone(f / 2, (1.3 if q < 1.5 else 0.45 if q < 2 else 1.8) * m.beat, 0.35 if who == 0 else 0.25), pan=-0.35)
        if who in (1, 3):
            _elf_harp(m, st, cf, 4, 0.5, 0.8 if who == 1 else 0.7)
            if who == 1: harm_specter(m, 'org2', st, cf[2] * 2, cf, 3.9 * m.beat, 0.4, 'a')
        if who in (2, 3):
            for i, v in enumerate((0.28, 0.1, 0.14, 0.1, 0.22, 0.1, 0.14, 0.12, 0.28, 0.1, 0.14, 0.1, 0.22, 0.14, 0.18, 0.16)): m.add('orgd', st + i * 0.25, OB.snare(v * (1 if who == 2 else 0.8)), pan=0.15)
            if b % 2 == 1: _hero_call(m, st, cf, 2, 1.0 if who == 2 else 0.8)
        if who == 3:
            for j, f in enumerate(cf[:3]): m.add('org2', st, OB.strings(f * 2, 3.9 * m.beat, 0.25), pan=(-0.3, 0.0, 0.3)[j])
            m.add('org2', st, p_requiem_bell(cf[0], 0.2), pan=-0.35)
        if b in (4, 8, 12, 16): m.add('orgd', st, OB.gong(0.45 if b != 16 else 0.6))

    def double(m, q, f, l):
        tones = chord(prog[int(q // 4)]); d = l * m.beat * 0.95
        if q < 32:   # ドワーフ：1オクターブ下でどっしり
            m.add('org1', q, OB.dwarf_choir(f / 2, d, 0.5), pan=-0.2); m.add('org1', q, OB.trombone(f / 4, d, 0.4), pan=-0.3); m.add('org1', q, OB.horns(f / 2, d, 0.3), pan=0.0)
        elif q < 48:   # エルフ：笛と高い合唱
            m.add('org1', q, OB.flute(f, d, 0.28), pan=0.3); harm_choir(m, 'org1', q, f / 2, tones, d, _choir_vel(f / 2) * 0.32, 'a')
        elif q < 64:   # 勇者：トランペットとホルン
            m.add('org1', q, OB.trumpet(f / 2, d, 0.7), pan=0.15); m.add('org1', q, OB.horns(f / 2, d, 0.55), pan=-0.15)
        else:   # 3人：勇者の旋律に、エルフの笛とドワーフの合唱も重なる
            _hero_brass(m, q, f, l, tones, 0.9); m.add('org1', q, OB.flute(f, d, 0.2), pan=0.4); m.add('org1', q, OB.dwarf_choir(f / 4, d, 0.25), pan=-0.3)
    cfg = dict(padwave='saw', padcut=1200, leadwave='saw', lead=0.0, bright=0.6, bass_pat=[(0, 1.8, 1), (2, 1.3, 1), (3.5, 0.45, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.2, 5500), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, pluck=0.35, crash_bars=(4, 16), rev_level=1.8)
    cfg.update(p or {})
    return image(112, 4, prog, mel, cfg, extra)


@song('sketch_ch11_boss12_h')
def sketch_ch11_boss12_h(p=None):
    """H 三重奏の決戦：ハ長調→ニ長調・120・4拍子・16小節。3人の音型が重なっていく：ドワーフの足踏み（低いトロンボーンとドワーフの合唱が「ドーン・ド・ドン・ドン」、鍛冶の槌）→ 5小節目からエルフの竪琴の流れ（リディアの ♯4）→ 9小節目から勇者のトランペットの号令と小太鼓、1音上へ → 13小節目から大きな合唱も。同じ英雄の旋律を、ドワーフの合唱 → エルフの笛 → 勇者のトランペット → 全員が受け継ぐ。
    【進行と感情】I–♭VII–IV–I ／ vi–IV–V–V → ニ長調で（最後は G でハ長調へ戻る）：三人がそれぞれの力で、一つの戦いに並び立つ
    【旋律】G4–C5–G5 と4度・5度で昇る英雄の旋律。C6・D6 まで
    【音色】ドワーフ：トロンボーン・ドワーフの合唱・鍛冶の槌・戦太鼓。エルフ：竪琴・笛。勇者：トランペット・ホルン・軍の小太鼓。ティンパニ・大きな合唱・銅鑼（章の外）。英霊の合唱・手回しの弦（11章）"""
    import make_bgm as OB
    prog = ['C', 'Bb', 'F', 'C', 'Am', 'F', 'G', 'G', 'D', 'C', 'G', 'D', 'Bm', 'G', 'A', 'G']
    t = [(0, 'G4', 1), (1, 'C5', 1), (2, 'G5', 2), (4, 'F5', 1.5), (5.5, 'D5', 0.5), (6, 'Bb4', 2), (8, 'A4', 1), (9, 'C5', 1), (10, 'F5', 2), (12, 'E5', 3), (15, 'G4', 1),
         (16, 'A4', 1), (17, 'C5', 1), (18, 'E5', 2), (20, 'F5', 1), (21, 'A5', 1), (22, 'C6', 2), (24, 'B5', 1.5), (25.5, 'A5', 0.5), (26, 'G5', 2), (28, 'D5', 2), (30, 'B4', 2)]
    mel = t + [(32 + q, _tpn(nn, 2) if q < 28 else nn, l) for q, nn, l in t]

    def extra(m, b, st, cf, cn):
        for q, f, l in ((0, cf[0], 1.4), (1.5, cf[0], 0.45), (2, cf[2], 0.9), (3, cf[0] * 2 ** (10 / 12), 0.9)):   # ドワーフの足踏み（♭7）
            m.add('org2', st + q, OB.trombone(f / 2, l * m.beat, 0.35), pan=-0.35); m.add('org2', st + q, OB.dwarf_choir(f, l * m.beat, 0.3, 'o'), pan=-0.25)
        for q in (0, 2): _dwarf_hit(m, st + q, cf, 0.9)
        m.add('orgd', st, OB.timpani(cf[0], 0.5))
        if b >= 4: _elf_harp(m, st, cf, 4, 0.5, 0.9)
        if b >= 8:
            for i, v in enumerate((0.28, 0.1, 0.14, 0.1, 0.22, 0.1, 0.14, 0.12, 0.28, 0.1, 0.14, 0.1, 0.22, 0.14, 0.18, 0.16)): m.add('orgd', st + i * 0.25, OB.snare(v * 0.85), pan=0.15)
            if b % 2 == 1: _hero_call(m, st, cf, 2, 0.8)
        if b in (0, 4, 8, 12): m.add('orgd', st, OB.gong(0.45))

    def double(m, q, f, l):
        tones = chord(prog[int(q // 4)]); d = l * m.beat * 0.95
        if q < 16: m.add('org1', q, OB.dwarf_choir(f, d, 0.55), pan=-0.2); m.add('org1', q, OB.horns(f / 2, d, 0.3), pan=0.0)
        elif q < 32: m.add('org1', q, OB.flute(f, d, 0.6), pan=0.3); harm_specter(m, 'org1', q, f, tones, d, 0.6, 'a')
        elif q < 48: m.add('org1', q, OB.trumpet(f, d, 0.8), pan=0.15); m.add('org1', q, OB.horns(f / 2, d, 0.55), pan=-0.15)
        else: _hero_brass(m, q, f * 2, l, tones, 1.1); m.add('org1', q, OB.flute(f, d, 0.25), pan=0.4)
    cfg = dict(padwave='saw', padcut=1200, leadwave='saw', lead=0.0, bright=0.6, bass_pat=[(0, 1.4, 1), (1.5, 0.45, 1), (2, 0.9, 1), (3, 0.9, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 5500), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, pluck=0.35, crash_bars=(8,), rev_level=1.7)
    cfg.update(p or {})
    return image(120, 4, prog, mel, cfg, extra)


@song('sketch_ch11_boss12_i')
def sketch_ch11_boss12_i(p=None):
    """I 三位一体の行進：イのミクソリディア→ロ・3拍子・132・24小節。1小節の3つの拍を3人が受け持つ：1拍目＝豪傑のドワーフ（低いトロンボーンとドワーフの合唱、鍛冶の槌）、2拍目＝賢聖のエルフ（竪琴の和音と笛）、3拍目＝救世の勇者（トランペットの和音）。その上で大きな合唱とホルンが英雄の旋律を。13小節目で1音上へ。
    【進行と感情】I–♭VII–IV–I ／ vi–IV–V–V ／ ♭VI–♭VII–I–V（英雄の終止）→ ロで（最後は E でイへ戻る）：三人で一つの、揺るがない意志
    【旋律】E5–A5 と4度で跳ね、D6・C♯6 で張る。最後は G♯5（導音）
    【音色】ドワーフ：トロンボーン・ドワーフの合唱・鍛冶の槌。エルフ：竪琴・笛。勇者：トランペット。ホルン・大きな合唱・ティンパニ・軍の小太鼓・銅鑼（章の外）。英霊の合唱・手回しの弦・鎮魂の鐘（11章）"""
    import make_bgm as OB
    p1 = ['A', 'G', 'D', 'A', 'F#m', 'D', 'E', 'E', 'F', 'G', 'A', 'E']
    prog = p1 + ['B', 'A', 'E', 'B', 'G#m', 'E', 'F#', 'F#', 'G', 'A', 'B', 'E']
    r1 = [[('E5', 1), ('A5', 2)], [('B5', 2), ('G5', 1)], [('F#5', 1), ('A5', 1), ('D6', 1)], [('C#6', 3)], [('A5', 2), ('F#5', 1)], [('F#5', 1), ('A5', 1), ('D6', 1)], [('B5', 2), ('G#5', 1)], [('E5', 3)],
          [('A5', 2), ('C6', 1)], [('D6', 2), ('B5', 1)], [('C#6', 2), ('A5', 1)], [('G#5', 3)]]
    rows = r1 + [[(_tpn(nn, 2), l) for nn, l in row] for row in r1[:11]] + [r1[11]]
    mel = _bar3_mel(rows)

    def extra(m, b, st, cf, cn):
        m.add('org2', st, OB.trombone(cf[0] / 2, 0.9 * m.beat, 0.4), pan=-0.35); m.add('org2', st, OB.dwarf_choir(cf[0], 0.9 * m.beat, 0.35, 'o'), pan=-0.3); _dwarf_hit(m, st, cf, 0.9)   # 1拍目：ドワーフ
        for j, f in enumerate(cf[:3]): m.add('pluck', st + 1, OB.harp(f * 2, 1.0, 0.28), pan=0.35 + 0.05 * j)   # 2拍目：エルフ
        m.add('org2', st + 1, OB.flute(cf[2] * 2, 0.8 * m.beat, 0.25), pan=0.4)
        for j, f in enumerate(cf[:3]):   # 3拍目：勇者
            g = f
            while g > hz('A4'): g /= 2
            while g < hz('D4'): g *= 2
            m.add('org2', st + 2, OB.trumpet(g, 0.8 * m.beat, 0.2), pan=0.1)
        m.add('orgd', st, OB.timpani(cf[0], 0.5))
        for q, v in ((1, 0.15), (2, 0.2), (2.5, 0.15)): m.add('orgd', st + q, OB.snare(v), pan=0.15)
        if b % 2 == 0: m.add('org2', st, p_requiem_bell(cf[0], 0.2), pan=-0.35)
        if b in (0, 12): m.add('orgd', st, OB.gong(0.5))
        if b % 6 == 5:
            for i in range(6): m.add('orgd', st + i * 0.5, OB.timpani(cf[0], 0.2 + 0.06 * i))

    def double(m, q, f, l):
        tones = chord(prog[int(q // 3)]); d = l * m.beat * 0.95
        m.add('org1', q, OB.horns(f / 2, d, 0.45), pan=-0.1); harm_choir(m, 'org1', q, f / 2, tones, d, _choir_vel(f / 2) * 0.4, 'a')
        harm_specter(m, 'org1', q, f / 2, tones, d, 0.35, 'o')
    cfg = dict(padwave='saw', padcut=1200, leadwave='saw', lead=0.0, bright=0.6, bass_pat=[(0, 2.8, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.2, 5500), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, pluck=0.35, crash_bars=(12,), rev_level=1.8)
    cfg.update(p or {})
    return image(132, 3, prog, mel, cfg, extra)


# ━━━━━━━━━━ 11章ステージ12のボス（宰相→三英傑）の完成版（2026-11-11 開発者：「それぞれの特徴を F（封印の英雄）に混ぜて、3人が協力している感じに。ドワーフの男声の合唱はもっとハモらせて。G はそれぞれの雰囲気はいいがバラバラ。共闘している感じにしたい」）━━━━━━━━━━
def harm_dwarf(m, track, q, f, tones, dur, vel=1.0):
    """ドワーフの男声合唱を4声でハモらせる：上＝f、その下に和音の音を2つ、いちばん下に根音。声ごとに左右と歌い出しを少しずらす"""
    import make_bgm as OB
    a = _tone_below(f, tones); t = _tone_below(a, tones)
    b = tones[0]
    while b >= hz('D3'): b /= 2
    while b < hz('D2'): b *= 2
    sec = 1 / m.beat
    for k, (g, pan, v) in enumerate(((f, -0.15, 0.4), (a, -0.4, 0.36), (t, 0.1, 0.36), (b, -0.25, 0.45))):
        m.add(track, q + k * 0.01 * sec, OB.dwarf_choir(g, dur, v * vel, 'o' if k else 'a'), pan=pan)


@song('bgm_boss_ch11_s12')
def bgm_boss_ch11_s12(p=None):
    """封印の英雄（11章ステージ12のボス 半魔族の宰相 → 三英傑）：ニのドリア→ホのドリア・84・4拍子・24小節（約69秒）。案F「封印の英雄」の大きくゆったりした英雄の賛歌に、三英傑それぞれの特徴を同時に重ねて共闘させた（案G の3人の音色）。
    王家の宰相（ネクロマンサー）が国王の命令に背いてでも王国の仇を取るため、禁忌として自身を代償に、かつて国を守るため命を散らす覚悟で戦った三英傑を蘇らせる。英霊の軍勢（100）から2秒で切り替わる。
    【三人の音】豪傑のドワーフ＝ドワーフの男声合唱（4声でハモる）・低いトロンボーン・鍛冶の槌（低く柔らかく）、1・3拍目のどっしりした足踏み ／ 賢聖のエルフ＝竪琴の流れと、笛の高い対旋律 ／ 救世の勇者＝トランペットが旋律と3連の号令
    【進行と感情】
      儀式 1〜4      i–vii°–♭iii–V：宰相の禁忌の儀式（低い亡霊の唱え・鐘・骨の鳴子）
      共闘 5〜12     i–♭VI–♭III–♭VII ／ i–♭VI–♭VII–V（英雄の終止）：英雄の賛歌（トランペット・ホルン・大きな合唱）の下で、ドワーフの足踏みとハモる合唱、エルフの竪琴と笛が同時に鳴り続ける
      連携 13〜16    i–♭VI–♭VII–V：賛歌の後半を1小節ずつ受け渡す（ドワーフの合唱 → エルフの笛 → 勇者のトランペット → 全員）。3人の伴奏はそのまま
      共闘 17〜24    1音上（ホのドリア）で全員。A でニの短調の儀式へ戻る
    【音色】トランペット・ホルン・トロンボーン・大きな合唱・ドワーフの合唱・笛・竪琴・ティンパニ・トレモロの弦・軍の小太鼓・銅鑼（章の外）。手回しの弦・英霊の合唱・鎮魂の鐘・骨の鳴子・葬送の大太鼓（11章）"""
    import make_bgm as OB
    prog = ['Dm', 'C#dim', 'Bbm', 'A'] + ['Dm', 'Bb', 'F', 'C', 'Dm', 'Bb', 'C', 'A'] + ['Dm', 'Bb', 'C', 'A'] + ['Em', 'C', 'G', 'D', 'Em', 'C', 'D', 'A']
    m1 = [(0, 'D5', 2), (2, 'A5', 2), (4, 'D6', 3), (7, 'C6', 1), (8, 'C6', 2), (10, 'A5', 2), (12, 'G5', 3), (15, 'E5', 1),
          (16, 'F5', 2), (18, 'A5', 2), (20, 'Bb5', 2), (22, 'D6', 2), (24, 'C6', 2), (26, 'E6', 2), (28, 'C#6', 2), (30, 'A5', 2)]
    mel = ([(16 + q, nn, l) for q, nn, l in m1] + [(48 + q - 16, nn, l) for q, nn, l in m1 if q >= 16]
           + [(64 + q, _tpn(nn, 2) if q < 28 else nn, l) for q, nn, l in m1])

    def extra(m, b, st, cf, cn):
        if b < 4:
            _ritual_bar(m, st, cf, 3.9 * m.beat); harm_dwarf(m, 'org2', st, cf[0], cf, 3.9 * m.beat, 0.9); harm_specter(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 0.8, 'u')   # 儀式（眠る英雄たちの声も）
            return
        # 豪傑のドワーフ：1・3拍目のどっしりした足踏みと、4声でハモる男声合唱
        for q, v in ((0, 1.0), (2, 0.75)):
            _dwarf_hit(m, st + q, cf, v); m.add('org2', st + q, OB.trombone(cf[0] / 2, 1.8 * m.beat, 0.3 * v), pan=-0.35)
            harm_dwarf(m, 'org2', st + q, cf[2] if cf[2] < hz('A3') else cf[2] / 2, cf, 1.8 * m.beat, 0.8 * v)
        m.add('org2', st + 1.5, OB.trombone(cf[0] / 2, 0.45 * m.beat, 0.2), pan=-0.35)
        # 賢聖のエルフ：竪琴の流れと、笛の高い対旋律
        tones = cf + [cf[0] * 2, cf[1] * 2]
        for i, k in enumerate((0, 1, 2, 3, 4, 3, 2, 1)): m.add('pluck', st + i * 0.5, OB.harp(tones[k] * 2, 1.2, 0.26 if i % 4 == 0 else 0.19), pan=(0.35, 0.5)[i % 2])
        g = cf[1] * 4
        while g > hz('A5'): g /= 2
        m.add('org2', st, OB.flute(g, 3.8 * m.beat, 0.16), pan=0.45)
        # 救世の勇者：3連の号令と小太鼓
        if b % 2 == 1: _hero_call(m, st, cf, 3, 0.8)
        for q, v in ((0, 0.22), (1.5, 0.12), (2, 0.18), (3.5, 0.12)): m.add('orgd', st + q, OB.snare(v), pan=0.15)
        # 全体：トレモロの弦・ティンパニ
        for f in cf[:3]: m.add('fx', st, OB.tremolo(f * 2, 3.9 * m.beat, 0.22), pan=0.3)
        m.add('orgd', st, OB.timpani(cf[0], 0.55)); m.add('orgd', st + 2, OB.timpani(cf[0], 0.4))
        if b % 4 == 3:
            for i in range(4): m.add('orgd', st + 3 + i * 0.25, OB.timpani(cf[0], 0.2 + 0.06 * i))
        if b >= 16 and b % 2 == 0: m.add('org2', st, p_requiem_bell(cf[0], 0.2), pan=-0.35)
        if b in (4, 12, 16): m.add('orgd', st, OB.gong(0.55))

    def double(m, q, f, l):
        tones = chord(prog[int(q // 4)]); d = l * m.beat * 0.95
        if 48 <= q < 64:   # 連携：1小節ずつ受け渡す
            who = int((q - 48) // 4)
            if who == 0: harm_dwarf(m, 'org1', q, f / 4, tones, d, 0.9); m.add('org1', q, OB.horns(f / 2, d, 0.3), pan=0.0)
            elif who == 1: m.add('org1', q, OB.flute(f / 2, d, 0.55), pan=0.35); harm_choir(m, 'org1', q, f / 2, tones, d, _choir_vel(f / 2) * 0.3, 'a')
            elif who == 2: m.add('org1', q, OB.trumpet(f / 2, d, 0.6), pan=0.15); m.add('org1', q, OB.horns(f / 2, d, 0.35), pan=-0.15)
            else: _hero_brass(m, q, f, l, tones, 0.8); m.add('org1', q, OB.flute(f / 2, d, 0.2), pan=0.4); harm_dwarf(m, 'org1', q, f / 4, tones, d, 0.5)
            return
        _hero_brass(m, q, f, l, tones, 0.95)
        m.add('org1', q, OB.flute(f / 2, d, 0.18), pan=0.4)   # エルフの笛も旋律に
    cfg = dict(padwave='saw', padcut=1200, leadwave='saw', lead=0.0, bright=0.6, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 5500), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, fx=0.4, pluck=0.35, crash_bars=(4, 16), rev_level=1.9)
    cfg.update(p or {})
    return image(84, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 12章（空島・最後の章）の楽器（2026-11-11 案）：雲の上に浮かぶ島。昔、勇者と共に封印をした精霊が住む。ラスボスは勇者の子孫（1章の村の村長の息子）＋精霊。
# 空と光と風：雲の笛・精霊の歌声・天空の弦・風のうねり・雲の大太鼓。10章（テルミン・魔力の声など）・11章（手回しの弦・英霊の合唱など）の主役の楽器は使わない（総力戦の曲で前の章の楽器を呼び出す時だけ使う）━━━━━━━━━━
def v_cloud_flute(f, dur, vel=1.0):
    """雲の笛：息の多い、柔らかく澄んだ笛。ゆっくり揺れ、出だしに息が先に鳴る（高すぎる音は1オクターブ下げる：C6 まで）"""
    while f > hz('C6'): f /= 2
    n = int((dur + 0.4) * SR); t = np.arange(n) / SR
    vib = 1 + 0.006 * np.sin(2 * np.pi * 4.8 * t) * np.clip((t - 0.3) / 0.5, 0, 1)
    ph = 2 * np.pi * np.cumsum(f * vib) / SR
    x = np.sin(ph) + 0.18 * np.sin(2 * ph) + 0.05 * np.sin(3 * ph)
    breath = bp(noise(n), f * 0.9, min(f * 3, 5000)) * (0.25 * np.exp(-t / 0.12) + 0.08)
    y = lowpass(x + breath, 3200, 0.7)
    return tame(y, 6) * adsr(n, 0.09, 0.2, 0.9, 0.3, dur) * vel


def v_spirit_voice(f, dur, vel=1.0, vowel='a'):
    """精霊の歌声：明るく澄んだ高い女声の合唱。声がやわらかく揺れて重なり、光がさすよう（亡霊や魔力の声と違い、金属の鳴りも沈みも無い）"""
    n = int((dur + 0.6) * SR); t = np.arange(n) / SR
    x = sum(saw(f * d * (1 + 0.004 * np.sin(2 * np.pi * (5.2 + i * 0.4) * t + i)), n) for i, d in enumerate((0.995, 1.0, 1.004, 1.008))) / 4
    fm = {'u': ((300, 450), (700, 950)), 'o': ((450, 650), (850, 1150)), 'a': ((750, 1100), (1200, 1600))}[vowel]
    y = bp(x, *fm[0]) * 1.0 + bp(x, *fm[1]) * 0.5 + bp(x, 2600, 3400) * 0.05
    y += bp(noise(n), fm[0][0], fm[1][1]) * 0.06
    y = tame(y, 7)
    return y / (np.abs(y).max() + 1e-9) * adsr(n, 0.45, 0.4, 0.9, 0.6, dur) * vel


def harm_spirit(m, track, q, f, tones, dur, vel=1.0, vowel='a'):
    """精霊の歌声を3声でハモらせる"""
    a = _tone_below(f, tones); t = _tone_below(a, tones); sec = 1 / m.beat
    m.add(track, q, v_spirit_voice(f, dur, 0.5 * vel, vowel), pan=0.25)
    m.add(track, q + 0.012 * sec, v_spirit_voice(a, dur, 0.45 * vel, vowel), pan=-0.25)
    m.add(track, q + 0.02 * sec, v_spirit_voice(t, dur, 0.45 * vel, 'o'), pan=0.05)


def v_sky_strings(f, dur, vel=1.0):
    """天空の弦：大きく広がる弦の合奏。5本が少しずつずれ、1オクターブ下が支える。ゆっくり立ち上がり、空へ昇るよう"""
    n = int((dur + 0.8) * SR); t = np.arange(n) / SR
    x = sum(saw(f * 2 ** (c / 1200) * (1 + 0.003 * np.sin(2 * np.pi * (4.6 + c * 0.03) * t)), n) for c in (-9, -4, 0, 4, 9)) / 5
    x += saw(f / 2, n) * 0.55
    y = lowpass(x, 3000, 0.7)
    y = tame(y, 6)
    return y / (np.abs(y).max() + 1e-9) * adsr(n, 0.5, 0.5, 0.9, 0.8, dur) * vel


def p_wind_swell(dur, vel=1.0):
    """風のうねり：雲の間を吹き抜ける風。音の高さが上がって下がる"""
    n = int(dur * SR); t = np.arange(n) / SR
    env = np.sin(np.pi * t / dur) ** 1.5
    x = noise(n)
    lo = lowpass(x, 500 + 1000 * env, 1.5) * env
    return tame(lo, 8) / (np.abs(lo).max() + 1e-9) * vel


def p_cloud_drum(vel=1.0):
    """雲の大太鼓：遠くまで響く、深く柔らかい大太鼓（雷よりやわらかい）。2026-11-11 開発者「低音が少ない」→ 低く深く（48Hz の胴鳴り）"""
    n = int(1.8 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * np.cumsum(48 * (1 + 0.5 * np.exp(-t / 0.03))) / SR) * np.exp(-t / 0.55)
    x += np.sin(2 * np.pi * 96 * t) * np.exp(-t / 0.18) * 0.25
    x += lowpass(noise(n), 600, 0.7) * np.exp(-t / 0.05) * 0.25
    return hp(np.tanh(x * 1.2), 30, 2) * vel


def v_bastion_bass(f, dur, vel=1.0):
    """砦の低弦：コントラバスの合奏。人類最後の砦を支える太い低音。弓のこすれ、ゆっくり立ち上がる（E1〜A2 に収める）"""
    while f > hz('A2'): f /= 2
    while f < hz('E1'): f *= 2
    n = int((dur + 0.6) * SR); t = np.arange(n) / SR
    x = sum(saw(f * 2 ** (c / 1200) * (1 + 0.002 * np.sin(2 * np.pi * 4.3 * t + c)), n) for c in (-6, 0, 6)) / 3
    x += np.sin(2 * np.pi * f * t) * 0.6
    y = lowpass(x, 700, 0.7) + bp(noise(n), 150, 600) * 0.02
    y = tame(y, 4)
    return y / (np.abs(y).max() + 1e-9) * adsr(n, 0.25, 0.4, 0.9, 0.5, dur) * vel


def harm_human(m, track, q, f, tones, dur, vel=1.0):
    """人の合唱：人類の側の、低く力強い男声の合唱（4声。高い精霊の歌声と上下で支え合う）"""
    import make_bgm as OB
    a = _tone_below(f, tones); t = _tone_below(a, tones)
    b = tones[0]
    while b >= hz('D3'): b /= 2
    while b < hz('D2'): b *= 2
    sec = 1 / m.beat
    for k, (g, pan, v) in enumerate(((f, 0.15, 0.38), (a, -0.3, 0.34), (t, 0.3, 0.34), (b, -0.1, 0.5))):
        m.add(track, q + k * 0.01 * sec, OB.choir(g, dur, v * vel, 'o' if k else 'a', 6) if k < 3 else OB.monk_chant(g, dur, v * vel, 'o', 6, 0.2), pan=pan)


@song('sketch_ch12_instruments')
def sketch_ch12_instruments(p=None):
    """12章の楽器の紹介（2回目。2026-11-11 開発者「低音が少ない。天空の精霊が住まう空島で、人類最後の希望、砦って感じに」）：ニ長調・84・4拍子・20小節。2小節ずつ、雲の笛 → 精霊の歌声（3声）→ 天空の弦 → 風のうねりと雲の大太鼓（深く）→ 砦の低弦と人の合唱（4声の低い男声）→ 雲の笛が1章の村の旋律（子孫は村長の息子）→ 精霊の歌声と人の合唱が11章の三英傑の動機（勇者の血）、最後の4小節で全部（空の上の、人類最後の砦）。
    砦の低弦は5小節目からずっと根音を支える。和音はニ長調とリディアの明るい空、最後の決戦の重さの ♭VI–♭VII"""
    prog = ['D', 'E', 'D', 'E', 'Bm', 'G', 'A', 'A', 'D', 'A', 'Am', 'G', 'D', 'A', 'D', 'Bb', 'D', 'Bb', 'C', 'D']
    mel = [(0, 'A5', 2), (2, 'F#5', 1), (3, 'G#5', 1), (4, 'A5', 3), (7, 'E5', 1),
           (40, 'A4', 0.5), (40.5, 'C5', 0.5), (41, 'D5', 1), (42, 'E5', 1), (43, 'D5', 0.5), (43.5, 'C5', 0.5), (44, 'B4', 1), (45, 'A4', 1), (46, 'G4', 2),
           (48, 'A4', 0.5), (48.5, 'B4', 0.5), (49, 'C#5', 1), (50, 'D5', 1), (51, 'E5', 1), (52, 'F#5', 1), (53, 'E5', 1), (54, 'D5', 2),
           (56, 'D5', 1), (57, 'A5', 1), (58, 'D6', 2), (60, 'D6', 1.5), (61.5, 'C6', 0.5), (62, 'Bb5', 2),
           (64, 'D5', 1), (65, 'A5', 1), (66, 'D6', 2), (68, 'D6', 1.5), (69.5, 'C6', 0.5), (70, 'Bb5', 2), (72, 'C6', 1), (73, 'E6', 1), (74, 'G5', 2), (76, 'A5', 2), (78, 'D5', 2)]

    def extra(m, b, st, cf, cn):
        allx = b >= 16
        if 2 <= b < 4: harm_spirit(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 1.7, 'a')
        if 4 <= b < 6 or allx:
            for j, f in enumerate(cf[:3]): m.add('org2', st, v_sky_strings(f * 2, 3.9 * m.beat, 0.8 if not allx else 0.3), pan=(-0.35, 0.0, 0.35)[j])
        if 6 <= b < 8 or allx:
            if b % 2 == 0: m.add('fx', st, p_wind_swell(8 * m.beat, 1.0 if not allx else 0.5))
            for q, v in ((0, 1.0), (2.5, 0.6), (3, 0.7)): m.add('orgd', st + q, p_cloud_drum(v))
        if b >= 8: m.add('org2', st, v_bastion_bass(cf[0], 3.9 * m.beat, 0.9 if b < 10 else 0.6), pan=0.0)   # 砦の低弦（ここからずっと）
        if 8 <= b < 10: harm_human(m, 'org2', st, cf[0] * 2 if cf[0] * 2 < hz('A4') else cf[0], cf, 3.9 * m.beat, 1.3)
        if allx: harm_spirit(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 0.45, 'a'); harm_human(m, 'org2', st, cf[0], cf, 3.9 * m.beat, 0.6)

    def double(m, q, f, l):
        d = l * m.beat * 0.95; tones = chord(prog[int(q // 4)])
        if q >= 56:   # 三英傑の動機：精霊の歌声と人の合唱
            harm_spirit(m, 'org1', q, f / 2 if f > hz('A5') else f, tones, d, 0.85, 'a'); harm_human(m, 'org1', q, f / 4, tones, d, 0.7); m.add('org1', q, v_cloud_flute(f, d, 0.35), pan=0.3)
        else: m.add('org1', q, v_cloud_flute(f, d, 0.7), pan=0.2)
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(0, 3.8, 1)], bass=0.3, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(4.0, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, fx=0.4, crash_bars=(), rev_level=2.2)
    cfg.update(p or {})
    return image(84, 4, prog, mel, cfg, extra)


@song('sketch_ch12_road')
def sketch_ch12_road(p=None):
    """見本 雲の古道（ステージ1：1〜11章の強い敵が混ざる総力戦）・2回目：ニの短調・126・4拍子・12小節。砦の低弦が8分で刻み、深い雲の大太鼓、天空の弦。同じ戦の旋律を前の章の楽器が1小節ずつ受け継ぐ（1章の独奏の弦 → 9章の竜の角笛 → 10章の星のテルミン → 11章の手回しの弦）。最後の4小節は精霊の歌声と人の合唱が上下で支え合い、全部で（人類最後の砦）。最後の決戦の重さ i–♭VI–♭III–♭VII"""
    import make_bgm as OB
    prog = ['Dm', 'Bb', 'F', 'C', 'Dm', 'Bb', 'F', 'C', 'Dm', 'Bb', 'C', 'A']
    row = [(0, 'D5', 1), (1, 'F5', 1), (2, 'A5', 1.5), (3.5, 'G5', 0.5)]
    mel = [(b * 4 + q, _tpn(nn, (0, 5, 3, 2, 0, 5, 3, 2)[b]), l) for b in range(8) for q, nn, l in row]
    mel += [(32, 'D6', 2), (34, 'A5', 2), (36, 'Bb5', 1.5), (37.5, 'A5', 0.5), (38, 'F5', 2), (40, 'G5', 1), (41, 'A5', 1), (42, 'C6', 2), (44, 'C#6', 2), (46, 'A5', 2)]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (1.5, 0.5), (2, 0.8), (3, 0.5), (3.5, 0.6)): m.add('orgd', st + q, p_cloud_drum(v))
        for i in range(8): m.add('org2', st + i * 0.5, v_bastion_bass(cf[0] if i % 4 != 3 else cf[2], 0.45 * m.beat, 0.7 if i % 2 == 0 else 0.5), pan=0.0)   # 砦の刻み
        for j, f in enumerate(cf[:3]): m.add('org2', st, v_sky_strings(f * 2, 3.9 * m.beat, 0.3), pan=(-0.35, 0.0, 0.35)[j])
        if b % 4 == 3: m.add('fx', st, p_wind_swell(4 * m.beat, 0.4))
        if b >= 8: harm_spirit(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 0.45, 'a'); harm_human(m, 'org2', st, cf[0], cf, 3.9 * m.beat, 0.6)

    def double(m, q, f, l):
        import make_bgm as OB
        d = l * m.beat * 0.95; k = int(q // 4) % 4
        if q >= 32: harm_spirit(m, 'org1', q, f / 2, chord(prog[int(q // 4)]), d, 0.8, 'a'); m.add('org1', q, v_cloud_flute(f, d, 0.4), pan=0.3); m.add('org1', q, OB.horns(f / 2, d, 0.35), pan=-0.15); return
        if k == 0: m.add('org1', q, OB.solo(f / 2, d, 0.45), pan=0.1)              # 1章の独奏の弦
        elif k == 1: m.add('org1', q, p_dragon_horn(f / 2, d, 0.8), pan=-0.1)     # 9章の竜の角笛
        elif k == 2: m.add('org1', q, v_theremin(f, d, 0.45), pan=0.15)           # 10章の星のテルミン
        else: m.add('org1', q, v_hurdy(f / 2, d, 0.6, drone=False), pan=-0.1)     # 11章の手回しの弦
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.28, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, fx=0.4, crash_bars=(8,), rev_level=1.7)
    cfg.update(p or {})
    return image(126, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 12章ステージ1（雲の古道）の試作：雲の上の古い石の道と浮かぶ岩。勇者の村の見張り役と、1〜11章の強い敵が混ざる総力戦。
# 12章の決まり（2026-11-11 開発者）：前の章の楽器が同じ旋律を受け継ぐが、急に切り替えない（次の楽器が少しずつ大きく・前の楽器が少しずつ消える）。天空の弦がずっと旋律を薄くなぞる。低音（砦の低弦・深い雲の大太鼓）でしっかり支える ━━━━━━━━━━
def _past_inst(m, k, q, f, d, w):
    """前の章の楽器（k 番目）で旋律を1音：1章の独奏の弦・2章の笛・9章の竜の角笛・10章の星のテルミン・11章の手回しの弦"""
    import make_bgm as OB
    if k == 0: m.add('org1', q, OB.solo(f / 2, d, 0.45 * w), pan=0.15)
    elif k == 1: m.add('org1', q, OB.flute(f, d, 0.38 * w), pan=0.3)
    elif k == 2: m.add('org1', q, p_dragon_horn(f / 2, d, 0.8 * w), pan=-0.15)
    elif k == 3: m.add('org1', q, v_theremin(f, d, 0.5 * w), pan=0.2)
    elif k == 4: m.add('org1', q, v_hurdy(f / 2, d, 0.75 * w, drone=False), pan=-0.1)


PAST_NAMES = ['1章の独奏の弦', '2章の笛', '9章の竜の角笛', '10章の星のテルミン', '11章の手回しの弦']


def _relay(m, q, f, l, seg, start=0.0):
    """前の章の楽器が旋律を受け継ぐ：位置によって、今の楽器と次の楽器を等パワーで重ねる（急に切り替えない）。天空の弦がずっと薄くなぞる"""
    d = l * m.beat * 0.95
    pos = max(0.0, (q - start) / seg); i = int(pos); fr = pos - i
    for k, w in ((i, np.cos(fr * np.pi / 2)), (i + 1, np.sin(fr * np.pi / 2))):
        if 0 <= k < len(PAST_NAMES) and w > 0.08: _past_inst(m, k, q, f, d, w)
    m.add('org1', q, v_sky_strings(f / 2, d, 0.16), pan=0.0)


@song('sketch_ch12_road_a')
def sketch_ch12_road_a(p=None):
    """A 総力戦の古道：ニの短調・126・4拍子・20小節。砦の低弦が8分で刻み、深い雲の大太鼓、天空の弦の和音。1〜16小節で、同じ戦の旋律を前の章の楽器がなめらかに受け継ぐ（1章の独奏の弦 → 2章の笛 → 9章の竜の角笛 → 10章の星のテルミン → 11章の手回しの弦。2つずつ重なって移る）。17小節目から精霊の歌声と人の合唱が上下で支え合い、雲の笛とホルンも（人類最後の砦）。
    【進行と感情】i–♭VI–♭III–♭VII ／ i–♭VI–iv–V ／ ♭VI–♭VII–i–V ／ iv–♭II（ナポリ）–V–V ／ i–♭VI–♭VII–V：これまでのすべての戦いを越えて、空の頂へ
    【旋律】D5–F5–A5 と昇り、D6・E♭6 で張る戦の旋律
    【音色】12章：砦の低弦・雲の大太鼓・天空の弦・精霊の歌声・人の合唱・雲の笛・風のうねり。前の章：1章の独奏の弦・2章の笛・9章の竜の角笛・10章の星のテルミン・11章の手回しの弦。ホルン"""
    import make_bgm as OB
    prog = ['Dm', 'Bb', 'F', 'C', 'Dm', 'Bb', 'Gm', 'A', 'Bb', 'C', 'Dm', 'A', 'Gm', 'Eb', 'A', 'A', 'Dm', 'Bb', 'C', 'A']
    mel = [(0, 'D5', 1), (1, 'F5', 1), (2, 'A5', 1.5), (3.5, 'G5', 0.5), (4, 'F5', 1), (5, 'D5', 1), (6, 'Bb4', 2), (8, 'C5', 1), (9, 'F5', 1), (10, 'A5', 2), (12, 'G5', 3), (15, 'E5', 1),
           (16, 'D5', 1), (17, 'F5', 1), (18, 'A5', 1.5), (19.5, 'Bb5', 0.5), (20, 'D6', 2), (22, 'Bb5', 2), (24, 'G5', 1), (25, 'Bb5', 1), (26, 'D6', 1.5), (27.5, 'C6', 0.5), (28, 'C#6', 2), (30, 'A5', 2),
           (32, 'F5', 1), (33, 'Bb5', 1), (34, 'D6', 2), (36, 'E5', 1), (37, 'G5', 1), (38, 'C6', 2), (40, 'A5', 1), (41, 'D6', 1), (42, 'F5', 2), (44, 'E5', 1.5), (45.5, 'G5', 0.5), (46, 'C#5', 2),
           (48, 'G5', 1), (49, 'Bb5', 1), (50, 'D6', 2), (52, 'Eb6', 2), (54, 'Bb5', 2), (56, 'A5', 1), (57, 'C#6', 1), (58, 'E6', 2), (60, 'C#6', 2), (62, 'A5', 2),
           (64, 'D6', 2), (66, 'A5', 2), (68, 'Bb5', 1.5), (69.5, 'A5', 0.5), (70, 'F5', 2), (72, 'G5', 1), (73, 'A5', 1), (74, 'C6', 2), (76, 'C#6', 2), (78, 'A5', 2)]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (1.5, 0.5), (2, 0.8), (3, 0.5), (3.5, 0.6)): m.add('orgd', st + q, p_cloud_drum(v))
        for i in range(8): m.add('org2', st + i * 0.5, v_bastion_bass(cf[0] if i % 4 != 3 else cf[2], 0.45 * m.beat, 0.7 if i % 2 == 0 else 0.5), pan=0.0)
        for j, f in enumerate(cf[:3]): m.add('org2', st, v_sky_strings(f * 2, 3.9 * m.beat, 0.28), pan=(-0.35, 0.0, 0.35)[j])
        if b % 4 == 3: m.add('fx', st, p_wind_swell(4 * m.beat, 0.4))
        if b >= 16: harm_spirit(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 0.4, 'a'); harm_human(m, 'org2', st, cf[0], cf, 3.9 * m.beat, 0.55)

    def double(m, q, f, l):
        import make_bgm as OB
        d = l * m.beat * 0.95
        if q >= 64: harm_spirit(m, 'org1', q, f / 2, chord(prog[int(q // 4)]), d, 0.75, 'a'); m.add('org1', q, v_cloud_flute(f, d, 0.35), pan=0.3); m.add('org1', q, OB.horns(f / 2, d, 0.35), pan=-0.15); return
        _relay(m, q, f, l, 14)
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.28, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, fx=0.4, crash_bars=(16,), rev_level=1.7)
    cfg.update(p or {})
    return image(126, 4, prog, mel, cfg, extra)


@song('sketch_ch12_road_b')
def sketch_ch12_road_b(p=None):
    """B 雲を越えて：ニ長調（リディアの E）・12/8（付点4分の4拍子・8分＝288）・16小節。雲の上を駆け上がる明るい6拍子。砦の低弦が付点で、雲の大太鼓、精霊の歌声が和音を薄く。1〜12小節で前の章の楽器がなめらかに旋律を受け継ぎ、13小節目から英雄の終止（♭VI–♭VII–I）で精霊の歌声・人の合唱・雲の笛・ホルンの全員に。
    【進行と感情】I–V–vi–IV ／ I–II（リディア）–IV–V ／ vi–IV–I–V ／ ♭VI–♭VII–I–V：雲を越えて、最後の希望へ
    【旋律】A4–D5–F♯5 と昇る付点4分の旋律。E6 まで
    【音色】12章：砦の低弦・雲の大太鼓・天空の弦・精霊の歌声・人の合唱・雲の笛・風のうねり。前の章：1章の独奏の弦・2章の笛・9章の竜の角笛・10章の星のテルミン・11章の手回しの弦。ホルン"""
    import make_bgm as OB
    prog = ['D', 'A', 'Bm', 'G', 'D', 'E', 'G', 'A', 'Bm', 'G', 'D', 'A', 'Bb', 'C', 'D', 'A']
    rows = [[('A4', 3), ('D5', 3), ('F#5', 6)], [('E5', 3), ('A5', 3), ('C#6', 6)], [('B5', 6), ('F#5', 6)], [('G5', 3), ('B5', 3), ('D6', 6)],
            [('F#5', 6), ('A5', 3), ('D6', 3)], [('G#5', 6), ('B5', 6)], [('B5', 3), ('G5', 3), ('D5', 6)], [('E5', 6), ('C#5', 6)],
            [('D5', 3), ('F#5', 3), ('B5', 6)], [('D6', 6), ('B5', 6)], [('A5', 3), ('F#5', 3), ('D5', 6)], [('E5', 6), ('A5', 6)],
            [('D6', 6), ('F5', 6)], [('C6', 3), ('E5', 3), ('G5', 6)], [('F#5', 3), ('A5', 3), ('D6', 6)], [('C#6', 6), ('A5', 6)]]
    mel = _rows12(rows)

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (6, 0.7), (9, 0.4)): m.add('orgd', st + q, p_cloud_drum(v))
        for q, l, v in ((0, 2.8, 0.75), (3, 2.8, 0.5), (6, 2.8, 0.65), (9, 2.8, 0.5)): m.add('org2', st + q, v_bastion_bass(cf[0] if q != 9 else cf[2], l * m.beat, v), pan=0.0)
        harm_spirit(m, 'org2', st, cf[0] * 2, cf, 11.8 * m.beat, 0.3 if b < 12 else 0.4, 'o')
        for j, f in enumerate(cf[:3]): m.add('org2', st, v_sky_strings(f * 2, 11.8 * m.beat, 0.22), pan=(-0.35, 0.0, 0.35)[j])
        if b % 2 == 1: m.add('fx', st + 6, p_wind_swell(6 * m.beat, 0.4))
        if b >= 12: harm_human(m, 'org2', st, cf[0], cf, 11.8 * m.beat, 0.4)

    def double(m, q, f, l):
        import make_bgm as OB
        d = l * m.beat * 0.95
        if q >= 144: harm_spirit(m, 'org1', q, f / 2, chord(prog[int(q // 12)]), d, 0.6, 'a'); m.add('org1', q, v_cloud_flute(f, d, 0.35), pan=0.3); m.add('org1', q, OB.horns(f / 2, d, 0.35), pan=-0.15); return
        _relay(m, q, f, l, 32)
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(0, 2.8, 1), (6, 2.8, 1)], bass=0.26, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.2, 6000), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, fx=0.4, crash_bars=(12,), rev_level=1.8)
    cfg.update(p or {})
    return image(288, 12, prog, mel, cfg, extra)


@song('sketch_ch12_road_c')
def sketch_ch12_road_c(p=None):
    """C 最後の砦への道：ロの短調・100・4拍子・16小節。人の合唱（4声）が重い行進の旋律をずっと歌い、砦の低弦と雲の大太鼓が支える。前の章の楽器は2小節ずつ、和音の長い音で少しずつ大きくなりながら加わり、そのまま重なり続ける（3小節目 1章の独奏の弦 → 5 2章の笛 → 7 9章の竜の角笛 → 9 10章の星のテルミン → 11 11章の手回しの弦）。13小節目から精霊の歌声も。
    【進行と感情】i–♭VI–♭III–♭VII ／ i–♭VI–iv–V ／ ♭VI–♭VII–i–V ／ iv–♭II（ナポリ）–V–V：これまでの戦いがすべて集まる、人類最後の砦への道
    【旋律】F♯5–B5–D6 と昇る重い行進。E6 まで、最後は A♯5（導音）
    【音色】12章：人の合唱（旋律）・砦の低弦・雲の大太鼓・天空の弦・精霊の歌声・風のうねり。前の章：1章の独奏の弦・2章の笛・9章の竜の角笛・10章の星のテルミン・11章の手回しの弦"""
    import make_bgm as OB
    prog = ['Bm', 'G', 'D', 'A', 'Bm', 'G', 'Em', 'F#', 'G', 'A', 'Bm', 'F#', 'Em', 'C', 'F#', 'F#']
    mel = [(0, 'F#5', 1), (1, 'B5', 1), (2, 'D6', 2), (4, 'B5', 1.5), (5.5, 'A5', 0.5), (6, 'G5', 2), (8, 'F#5', 1), (9, 'A5', 1), (10, 'D6', 2), (12, 'C#6', 3), (15, 'A5', 1),
           (16, 'B5', 1), (17, 'D6', 1), (18, 'F#5', 2), (20, 'G5', 1), (21, 'B5', 1), (22, 'D6', 2), (24, 'E6', 2), (26, 'B5', 2), (28, 'A#5', 2), (30, 'F#5', 2),
           (32, 'G5', 1), (33, 'B5', 1), (34, 'D6', 2), (36, 'C#6', 1), (37, 'E6', 1), (38, 'A5', 2), (40, 'F#5', 1), (41, 'B5', 1), (42, 'D6', 2), (44, 'C#6', 2), (46, 'A#5', 2),
           (48, 'B5', 1), (49, 'E6', 1), (50, 'G5', 2), (52, 'C6', 2), (54, 'E5', 2), (56, 'F#5', 1), (57, 'A#5', 1), (58, 'C#6', 2), (60, 'A#5', 2), (62, 'F#5', 2)]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (2, 0.75), (3.5, 0.45)): m.add('orgd', st + q, p_cloud_drum(v))
        for q, v in ((0, 0.8), (1.5, 0.45), (2, 0.65), (3, 0.5)): m.add('org2', st + q, v_bastion_bass(cf[0], 0.9 * m.beat if q != 1.5 else 0.45 * m.beat, v), pan=0.0)
        for j, f in enumerate(cf[:3]): m.add('org2', st, v_sky_strings(f * 2, 3.9 * m.beat, 0.22), pan=(-0.35, 0.0, 0.35)[j])
        for k in range(5):   # 前の章の楽器が少しずつ加わり、そのまま重なる
            b0 = 2 + k * 2
            if b >= b0:
                w = min(1.0, (b - b0 + 1) / 2) * 0.55
                f = (cf[1] if k % 2 == 0 else cf[2]) * 2
                while f > hz('A5'): f /= 2
                while f < hz('D5'): f *= 2
                _past_inst(m, k, st, f * (1 if k in (1, 3) else 2), 3.9 * m.beat, w)
        if b % 4 == 3: m.add('fx', st, p_wind_swell(4 * m.beat, 0.4))
        if b >= 12: harm_spirit(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 0.45, 'a')

    def double(m, q, f, l):
        d = l * m.beat * 0.95
        harm_human(m, 'org1', q, f / 2, chord(prog[int(q // 4)]), d, 1.0 if q < 48 else 0.85)
        m.add('org1', q, v_sky_strings(f / 2, d, 0.18), pan=0.0)
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], bass=0.28, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.2, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, fx=0.4, crash_bars=(12,), rev_level=1.8)
    cfg.update(p or {})
    return image(100, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 12章ステージ1（雲の古道）の完成版（2026-11-11 開発者が案A を選んだ）━━━━━━━━━━
R12_PROG = ['Dm', 'Bb', 'F', 'C', 'Dm', 'Bb', 'Gm', 'A', 'Bb', 'C', 'Dm', 'A', 'Gm', 'Eb', 'A', 'A', 'Dm', 'Bb', 'C', 'A']
R12_MEL = [(0, 'D5', 1), (1, 'F5', 1), (2, 'A5', 1.5), (3.5, 'G5', 0.5), (4, 'F5', 1), (5, 'D5', 1), (6, 'Bb4', 2), (8, 'C5', 1), (9, 'F5', 1), (10, 'A5', 2), (12, 'G5', 3), (15, 'E5', 1),
           (16, 'D5', 1), (17, 'F5', 1), (18, 'A5', 1.5), (19.5, 'Bb5', 0.5), (20, 'D6', 2), (22, 'Bb5', 2), (24, 'G5', 1), (25, 'Bb5', 1), (26, 'D6', 1.5), (27.5, 'C6', 0.5), (28, 'C#6', 2), (30, 'A5', 2),
           (32, 'F5', 1), (33, 'Bb5', 1), (34, 'D6', 2), (36, 'E5', 1), (37, 'G5', 1), (38, 'C6', 2), (40, 'A5', 1), (41, 'D6', 1), (42, 'F5', 2), (44, 'E5', 1.5), (45.5, 'G5', 0.5), (46, 'C#5', 2),
           (48, 'G5', 1), (49, 'Bb5', 1), (50, 'D6', 2), (52, 'Eb6', 2), (54, 'Bb5', 2), (56, 'A5', 1), (57, 'C#6', 1), (58, 'E6', 2), (60, 'C#6', 2), (62, 'A5', 2),
           (64, 'D6', 2), (66, 'A5', 2), (68, 'Bb5', 1.5), (69.5, 'A5', 0.5), (70, 'F5', 2), (72, 'G5', 1), (73, 'A5', 1), (74, 'C6', 2), (76, 'C#6', 2), (78, 'A5', 2)]


@song('bgm_battle_ch12_road')
def bgm_battle_ch12_road(p=None):
    """総力戦の古道（12章ステージ1 雲の古道）：ニの短調・126・4拍子・32小節（約61秒）。案A「総力戦の古道」。勇者の村の見張り役と、1〜11章の強い敵が混ざる総力戦。砦の低弦が8分で刻み、深い雲の大太鼓、天空の弦の和音が、人類最後の砦を支える。
    【区切り】
      雲の上 1〜4     i–i–♭VI–V：雲の大太鼓・砦の低弦・天空の弦・風のうねり、精霊の歌声の和音
      受け継ぎ 5〜20  i–♭VI–♭III–♭VII ／ i–♭VI–iv–V ／ ♭VI–♭VII–i–V ／ iv–♭II（ナポリ）–V–V：同じ戦の旋律を、前の章の楽器がなめらかに受け継ぐ（1章の独奏の弦 → 2章の笛 → 9章の竜の角笛 → 10章の星のテルミン → 11章の手回しの弦。2つずつ重なって移り、天空の弦がずっとなぞる）
      砦 21〜24       i–♭VI–♭VII–V：精霊の歌声と人の合唱が上下で支え合い、雲の笛とホルン
      全章の合流 25〜32  旋律の前半を、精霊と人の合唱に、前の章の楽器すべてが薄く重なって。A から頭へ
    【旋律】D5–F5–A5 と昇り、D6・E♭6 で張る戦の旋律
    【音色】12章：砦の低弦・雲の大太鼓・天空の弦・精霊の歌声・人の合唱・雲の笛・風のうねり。前の章：1章の独奏の弦・2章の笛・9章の竜の角笛・10章の星のテルミン・11章の手回しの弦。ホルン"""
    import make_bgm as OB
    prog = ['Dm', 'Dm', 'Bb', 'A'] + R12_PROG + R12_PROG[:8]
    mel = [(16 + q, nn, l) for q, nn, l in R12_MEL] + [(96 + q, nn, l) for q, nn, l in R12_MEL if q < 32]

    def extra(m, b, st, cf, cn):
        intro, choir = b < 4, b >= 20
        for q, v in ((0, 1.0), (1.5, 0.5), (2, 0.8), (3, 0.5), (3.5, 0.6)): m.add('orgd', st + q, p_cloud_drum(v))
        for i in range(8): m.add('org2', st + i * 0.5, v_bastion_bass(cf[0] if i % 4 != 3 else cf[2], 0.45 * m.beat, 0.7 if i % 2 == 0 else 0.5), pan=0.0)
        for j, f in enumerate(cf[:3]): m.add('org2', st, v_sky_strings(f * 2, 3.9 * m.beat, 0.4 if intro else 0.28), pan=(-0.35, 0.0, 0.35)[j])
        if b % 4 == 3: m.add('fx', st, p_wind_swell(4 * m.beat, 0.4))
        if intro: harm_spirit(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 0.9, 'a'); harm_human(m, 'org2', st, cf[0], cf, 3.9 * m.beat, 0.6)
        if choir: harm_spirit(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 0.4, 'a'); harm_human(m, 'org2', st, cf[0], cf, 3.9 * m.beat, 0.55)

    def double(m, q, f, l):
        import make_bgm as OB
        d = l * m.beat * 0.95; tones = chord(prog[int(q // 4)])
        if q >= 96:   # 全章の合流：前の章の楽器すべてが薄く重なる
            harm_spirit(m, 'org1', q, f / 2, tones, d, 0.6, 'a'); m.add('org1', q, OB.horns(f / 2, d, 0.3), pan=-0.15)
            for k in range(5): _past_inst(m, k, q, f, d, 0.3)
            return
        if q >= 80: harm_spirit(m, 'org1', q, f / 2, tones, d, 0.55, 'a'); m.add('org1', q, v_cloud_flute(f, d, 0.35), pan=0.3); m.add('org1', q, OB.horns(f / 2, d, 0.35), pan=-0.15); return
        _relay(m, q, f, l, 14, 16)
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.28, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, fx=0.4, crash_bars=(4, 20, 24), rev_level=1.7)
    cfg.update(p or {})
    return image(126, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 12章の基本の曲（ステージ2・3 精霊の神殿・封印の祭壇）の試作：白い石と光る紋様の神殿、島の頂の祭壇（0章の封印の石柱と同じ形の柱）。ボスの前に流れる、最後の章の顔の曲。
# 12章の決まり：空と光（精霊の歌声・雲の笛・天空の弦）と、人類最後の砦（砦の低弦・人の合唱・深い雲の大太鼓）━━━━━━━━━━
@song('sketch_ch12_base_a')
def sketch_ch12_base_a(p=None):
    """A 村の旋律、空の頂へ：イのドリア・112・4拍子・16小節。1章の村の旋律（子孫は村長の息子。最初と最後を結ぶ）を、1章と同じ和音のまま、空の頂の大きさで。1〜8は雲の笛と天空の弦がやさしく（思い出の村）、9〜16は精霊の歌声と人の合唱が上下でハモり、ホルンも（人類最後の砦）。砦の低弦と雲の大太鼓が最初から支える。
    【進行と感情】i–♭VII–i–IV（ドリアの明るい D）／ i–♭VII–v–i：あの村から始まった旅の、最後の場所
    【旋律】1章の村の旋律（A4–C5–D5–E5…、F♯5 のドリア）
    【音色】12章：雲の笛・天空の弦・精霊の歌声・人の合唱・砦の低弦・雲の大太鼓・風のうねり。ホルン"""
    import make_bgm as OB
    prog = CH1_PROG * 2
    mel = CH1_VILLAGE_MEL + [(32 + q, nn, l) for q, nn, l in CH1_VILLAGE_MEL]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (2, 0.7), (3.5, 0.4)): m.add('orgd', st + q, p_cloud_drum(v * (0.8 if b < 8 else 1)))
        for q, v in ((0, 0.8), (1.5, 0.4), (2, 0.65), (3, 0.5)): m.add('org2', st + q, v_bastion_bass(cf[0], (0.45 if q == 1.5 else 0.9) * m.beat, v), pan=0.0)
        for j, f in enumerate(cf[:3]): m.add('org2', st, v_sky_strings(f * 2, 3.9 * m.beat, 0.35 if b < 8 else 0.25), pan=(-0.35, 0.0, 0.35)[j])
        if b % 4 == 3: m.add('fx', st, p_wind_swell(4 * m.beat, 0.4))
        if b >= 8: harm_human(m, 'org2', st, cf[0], cf, 3.9 * m.beat, 0.45)

    def double(m, q, f, l):
        import make_bgm as OB
        d = l * m.beat * 0.95; tones = chord(prog[int(q // 4)])
        if q < 32: m.add('org1', q, v_cloud_flute(f * 2, d, 0.55), pan=0.2); m.add('org1', q, v_sky_strings(f, d, 0.2), pan=-0.1)
        else:
            harm_spirit(m, 'org1', q, f * 2 if f * 2 <= hz('A5') else f, tones, d, 0.8, 'a'); harm_human(m, 'org1', q, f, tones, d, 0.65)
            m.add('org1', q, OB.horns(f, d, 0.35), pan=-0.15); m.add('org1', q, v_cloud_flute(f * 2, d, 0.3), pan=0.3)
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], bass=0.28, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, fx=0.4, crash_bars=(8,), rev_level=1.9)
    cfg.update(p or {})
    return image(112, 4, prog, mel, cfg, extra)


@song('sketch_ch12_base_b')
def sketch_ch12_base_b(p=None):
    """B 白き神殿：ホの短調・3拍子・108・24小節。光る紋様の神殿の、荘厳な3拍子の賛歌。精霊の歌声が11章の三英傑の動機（E5–B5–E6、C6–B5：勇者の血）を3声で歌い、人の合唱が低く支え、9小節目からホルンも。砦の低弦と雲の大太鼓が1拍目、天空の弦が和音を流れる。
    【進行と感情】i–♭VI–iv–V ／ i–♭VI–♭VII–V ／ ♭VI–♭VII–♭III–i ／ iv–♭II（ナポリ）–V–V → 最初の8小節をもう一度、全員で：封印を守る精霊の神殿
    【旋律】三英傑の動機から。E6 まで、最後は F♯5（V の音）
    【音色】12章：精霊の歌声・人の合唱・天空の弦・砦の低弦・雲の大太鼓・雲の笛・風のうねり。ホルン"""
    import make_bgm as OB
    p16 = ['Em', 'C', 'Am', 'B', 'Em', 'C', 'D', 'B', 'C', 'D', 'G', 'Em', 'Am', 'F', 'B', 'B']
    prog = p16 + p16[:8]
    rows = [[('E5', 1), ('B5', 1), ('E6', 1)], [('C6', 2), ('B5', 1)], [('A5', 2), ('E5', 1)], [('F#5', 3)], [('G5', 1), ('B5', 1), ('E6', 1)], [('E6', 2), ('C6', 1)], [('D6', 2), ('A5', 1)], [('B5', 3)],
            [('G5', 1), ('C6', 1), ('E6', 1)], [('D6', 2), ('A5', 1)], [('B5', 2), ('G5', 1)], [('E5', 3)], [('C6', 2), ('A5', 1)], [('A5', 2), ('F5', 1)], [('D#6', 2), ('B5', 1)], [('F#5', 3)]]
    mel = _bar3_mel(rows + rows[:8])

    def extra(m, b, st, cf, cn):
        m.add('orgd', st, p_cloud_drum(1.0)); m.add('org2', st, v_bastion_bass(cf[0], 2.8 * m.beat, 0.8), pan=0.0)
        if b % 2 == 1: m.add('orgd', st + 2, p_cloud_drum(0.45))
        for i, k in enumerate((0, 1, 2, 1, 2, 1)): m.add('org2', st + i * 0.5, v_sky_strings(cf[k] * 2, 0.6 * m.beat, 0.22 if i else 0.3), pan=(-0.3, 0.3)[i % 2])
        harm_human(m, 'org2', st, cf[0], cf, 2.9 * m.beat, 0.45)
        if b % 4 == 3: m.add('fx', st, p_wind_swell(3 * m.beat, 0.35))

    def double(m, q, f, l):
        import make_bgm as OB
        d = l * m.beat * 0.95; tones = chord(prog[int(q // 3)])
        harm_spirit(m, 'org1', q, f / 2, tones, d, 0.85, 'a')
        if q >= 24: m.add('org1', q, OB.horns(f / 2, d, 0.35), pan=-0.15)
        if q >= 48: m.add('org1', q, v_cloud_flute(f / 2, d, 0.3), pan=0.3)
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(0, 2.8, 1)], bass=0.28, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.8, 6000), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, fx=0.4, crash_bars=(16,), rev_level=2.0)
    cfg.update(p or {})
    return image(108, 3, prog, mel, cfg, extra)


@song('sketch_ch12_base_c')
def sketch_ch12_base_c(p=None):
    """C 最後の砦：ハの短調・132・4拍子・16小節。人類最後の砦を守る戦い。砦の低弦が8分で刻み、雲の大太鼓が1・2拍半・3拍目。ホルン・精霊の歌声・人の合唱の3つで旋律を重ね、5度ずつ巡る和音とナポリの♭II。天空の弦が和音を。
    【進行と感情】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7 ／ i–♭VI–iv–♭II ／ i–iv–V–V：空の頂で、最後の戦いへ
    【旋律】G5–C6–E♭5–G5 で始まり、E♭6 まで。最後は B5（導音）
    【音色】12章：砦の低弦・雲の大太鼓・精霊の歌声・人の合唱・天空の弦・風のうねり。ホルン"""
    import make_bgm as OB
    prog = ['Cm', 'Fm7', 'Bb7', 'Ebmaj7', 'Abmaj7', 'Dm7b5', 'G7', 'G7', 'Cm', 'Ab', 'Fm', 'Db', 'Cm', 'Fm', 'G', 'G']
    mel = [(0, 'G5', 1), (1, 'C6', 1), (2, 'Eb5', 1), (3, 'G5', 1), (4, 'Ab5', 2), (6, 'F5', 2), (8, 'D5', 1), (9, 'F5', 1), (10, 'Bb5', 2), (12, 'G5', 3), (15, 'Eb5', 1),
           (16, 'C5', 1), (17, 'Eb5', 1), (18, 'Ab5', 2), (20, 'F5', 1), (21, 'Ab5', 1), (22, 'D6', 2), (24, 'B5', 2), (26, 'G5', 1), (27, 'F5', 1), (28, 'D5', 2), (30, 'B4', 2),
           (32, 'C5', 1), (33, 'G5', 1), (34, 'C6', 2), (36, 'Eb6', 2), (38, 'C6', 2), (40, 'Ab5', 1), (41, 'C6', 1), (42, 'F5', 2), (44, 'Db6', 2), (46, 'Ab5', 2),
           (48, 'G5', 1), (49, 'C6', 1), (50, 'Eb6', 2), (52, 'D6', 1), (53, 'C6', 1), (54, 'Ab5', 2), (56, 'G5', 2), (58, 'B5', 2), (60, 'D6', 2), (62, 'B5', 2)]

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 1.0), (2.5, 0.6), (3, 0.75)): m.add('orgd', st + q, p_cloud_drum(v))
        for i in range(8): m.add('org2', st + i * 0.5, v_bastion_bass(cf[0] if i % 4 != 3 else cf[2], 0.45 * m.beat, 0.7 if i % 2 == 0 else 0.5), pan=0.0)
        for j, f in enumerate(cf[:3]): m.add('org2', st, v_sky_strings(f * 2, 3.9 * m.beat, 0.25), pan=(-0.35, 0.0, 0.35)[j])
        if b % 4 == 3: m.add('fx', st, p_wind_swell(4 * m.beat, 0.4))

    def double(m, q, f, l):
        import make_bgm as OB
        d = l * m.beat * 0.95; tones = chord(prog[int(q // 4)])
        m.add('org1', q, OB.horns(f / 2, d, 0.45), pan=-0.15)
        harm_spirit(m, 'org1', q, f / 2, tones, d, 0.6, 'a'); harm_human(m, 'org1', q, f / 4, tones, d, 0.6)
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.28, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, fx=0.4, crash_bars=(8,), rev_level=1.7)
    cfg.update(p or {})
    return image(132, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 12章の基本の曲（ステージ2・3）の完成版（2026-11-11 開発者が案C を選んだ）━━━━━━━━━━
B12_PROG = ['Cm', 'Fm7', 'Bb7', 'Ebmaj7', 'Abmaj7', 'Dm7b5', 'G7', 'G7', 'Cm', 'Ab', 'Fm', 'Db', 'Cm', 'Fm', 'G', 'G']
B12_MEL = [(0, 'G5', 1), (1, 'C6', 1), (2, 'Eb5', 1), (3, 'G5', 1), (4, 'Ab5', 2), (6, 'F5', 2), (8, 'D5', 1), (9, 'F5', 1), (10, 'Bb5', 2), (12, 'G5', 3), (15, 'Eb5', 1),
           (16, 'C5', 1), (17, 'Eb5', 1), (18, 'Ab5', 2), (20, 'F5', 1), (21, 'Ab5', 1), (22, 'D6', 2), (24, 'B5', 2), (26, 'G5', 1), (27, 'F5', 1), (28, 'D5', 2), (30, 'B4', 2),
           (32, 'C5', 1), (33, 'G5', 1), (34, 'C6', 2), (36, 'Eb6', 2), (38, 'C6', 2), (40, 'Ab5', 1), (41, 'C6', 1), (42, 'F5', 2), (44, 'Db6', 2), (46, 'Ab5', 2),
           (48, 'G5', 1), (49, 'C6', 1), (50, 'Eb6', 2), (52, 'D6', 1), (53, 'C6', 1), (54, 'Ab5', 2), (56, 'G5', 2), (58, 'B5', 2), (60, 'D6', 2), (62, 'B5', 2)]


@song('bgm_battle_ch12')
def bgm_battle_ch12(p=None):
    """最後の砦（12章の基本の曲。ステージ2・3 精霊の神殿・封印の祭壇）：ハの短調・132・4拍子・32小節（約58秒）。案C「最後の砦」。空の頂で、人類最後の砦を守る戦い。砦の低弦が8分で刻み、雲の大太鼓が1・2拍半・3拍目。
    【区切り】
      前奏 1〜4      i–i–♭VI–V：大太鼓と低弦、精霊の歌声と人の合唱の和音、風のうねり
      砦 5〜20       i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7 ／ i–♭VI–iv–♭II（ナポリ）／ i–iv–V–V：ホルン・精霊の歌声・人の合唱の3つで旋律を重ねる
      誓い 21〜24    ♭VI–♭VII–i–V：刻みが止み、精霊の歌声が高く長い誓いの旋律を（人類の最後の希望）
      砦 25〜32      旋律の前半を全員で、雲の笛も。B4 から頭へ
    【音色】12章：砦の低弦・雲の大太鼓・精霊の歌声・人の合唱・天空の弦・雲の笛・風のうねり。ホルン"""
    import make_bgm as OB
    prog = ['Cm', 'Cm', 'Ab', 'G'] + B12_PROG + ['Ab', 'Bb', 'Cm', 'G'] + B12_PROG[:8]
    vow = [(0, 'C6', 2), (2, 'G5', 2), (4, 'D6', 2), (6, 'Bb5', 2), (8, 'Eb6', 2), (10, 'C6', 1), (11, 'G5', 1), (12, 'B5', 2), (14, 'D6', 2)]
    mel = [(16 + q, nn, l) for q, nn, l in B12_MEL] + [(80 + q, nn, l) for q, nn, l in vow] + [(96 + q, nn, l) for q, nn, l in B12_MEL if q < 32]

    def extra(m, b, st, cf, cn):
        intro, vw = b < 4, 20 <= b < 24
        for q, v in ((0, 1.0), (2.5, 0.6), (3, 0.75)): m.add('orgd', st + q, p_cloud_drum(v * (0.8 if vw else 1)))
        if vw: m.add('org2', st, v_bastion_bass(cf[0], 3.9 * m.beat, 0.85), pan=0.0)
        else:
            for i in range(8): m.add('org2', st + i * 0.5, v_bastion_bass(cf[0] if i % 4 != 3 else cf[2], 0.45 * m.beat, 0.7 if i % 2 == 0 else 0.5), pan=0.0)
        for j, f in enumerate(cf[:3]): m.add('org2', st, v_sky_strings(f * 2, 3.9 * m.beat, 0.35 if intro or vw else 0.25), pan=(-0.35, 0.0, 0.35)[j])
        if b % 4 == 3: m.add('fx', st, p_wind_swell(4 * m.beat, 0.4))
        if intro: harm_spirit(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 0.8, 'a'); harm_human(m, 'org2', st, cf[0], cf, 3.9 * m.beat, 0.7)
        if vw: harm_human(m, 'org2', st, cf[0], cf, 3.9 * m.beat, 0.3)

    def double(m, q, f, l):
        import make_bgm as OB
        d = l * m.beat * 0.95; tones = chord(prog[int(q // 4)])
        if 80 <= q < 96: harm_spirit(m, 'org1', q, f / 2, tones, d, 0.6, 'a'); m.add('org1', q, v_cloud_flute(f / 2, d, 0.3), pan=0.3); return
        k = 0.8 if q >= 96 else 1.0
        m.add('org1', q, OB.horns(f / 2, d, 0.45 * k), pan=-0.15)
        harm_spirit(m, 'org1', q, f / 2, tones, d, 0.6 * k, 'a'); harm_human(m, 'org1', q, f / 4, tones, d, 0.6 * k)
        if q >= 96: m.add('org1', q, v_cloud_flute(f / 2, d, 0.2), pan=0.3)
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.28, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, fx=0.4, crash_bars=(4, 20, 24), rev_level=1.7)
    cfg.update(p or {})
    return image(132, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 12章ステージ1のボス（風翔の精霊エアリア＋岩盾の精霊ガルディア）の試作：雲の古道の果て。純粋な精霊として気高さと神秘、名前にふさわしい壮大さ（2026-11-11 開発者）。
# エアリア（風・鳥。空を自由に飛び風を操る）＝右から雲の笛が舞い、風が吹き抜ける ／ ガルディア（岩・大地。強固な身体で仲間を守る）＝左から低い金管と砦の低弦がどっしり支える。
# ボス曲の決まり：5度ずつ巡る和音・旋律を3つで重ねる（精霊の歌声・ホルン・天空の弦）・後半で1音上へ・章の外の金管と打楽器 ━━━━━━━━━━
def _aeria_wind(m, st, cf, beats, step=0.25, v=1.0):
    """エアリア：雲の笛が和音を駆け上がって舞い降りる（右）"""
    tones = [cf[0] * 2, cf[1] * 2, cf[2] * 2, cf[0] * 4, cf[2] * 2, cf[1] * 2]
    for i in range(int(beats / step)): m.add('org2', st + i * step, v_cloud_flute(tones[i % 6], step * m.beat * 1.1, (0.22 if i % 6 == 0 else 0.15) * v), pan=0.55)


def _gardia_rock(m, st, cf, qs=(0, 2), v=1.0):
    """ガルディア：低い金管と砦の低弦と雲の大太鼓（左）"""
    import make_bgm as OB
    for q in qs:
        m.add('org2', st + q, OB.trombone(cf[0] / 2, 1.8 * m.beat, 0.35 * v), pan=-0.45); m.add('org2', st + q, OB.trombone(cf[2] / 2, 1.8 * m.beat, 0.25 * v), pan=-0.35)
        m.add('org2', st + q, v_bastion_bass(cf[0], 1.8 * m.beat, 0.75 * v), pan=-0.2); m.add('orgd', st + q, p_cloud_drum(0.9 * v if q == qs[0] else 0.65 * v), pan=-0.15)


@song('sketch_ch12_boss1_a')
def sketch_ch12_boss1_a(p=None):
    """A 風と岩の守護者：ニのリディア→ホ・116・4拍子・16小節。気高く澄んだ長調（リディアの G♯ が神秘の光）。右でエアリアの雲の笛が16分で舞い、左でガルディアの低い金管と低弦が1・3拍目にどっしり。精霊の歌声・ホルン・天空の弦の3つで旋律を重ね、ティンパニと銅鑼。9小節目で1音上へ。
    【進行と感情】Imaj7–IVmaj7–vii°7–iii7–vi7–ii7–V7–V7（長調で5度ずつ巡る）→ ホで（最後は A7 でニへ戻る）：空の頂を守る、二柱の古い精霊
    【旋律】A5–D6–G♯5–A5（リディアの ♯4）。E6 まで、最後は C♯5
    【音色】12章：精霊の歌声・雲の笛（エアリア）・砦の低弦（ガルディア）・天空の弦・雲の大太鼓・風のうねり。章の外：ホルン・トロンボーン（ガルディア）・ティンパニ・銅鑼"""
    import make_bgm as OB
    prog = ['Dmaj7', 'Gmaj7', 'C#m7b5', 'F#m7', 'Bm7', 'Em7', 'A7', 'A7', 'Emaj7', 'Amaj7', 'D#m7b5', 'G#m7', 'C#m7', 'F#m7', 'B7', 'A7']
    m1 = [(0, 'A5', 1), (1, 'D6', 1), (2, 'G#5', 1), (3, 'A5', 1), (4, 'B5', 2), (6, 'F#5', 2), (8, 'G5', 1), (9, 'B5', 1), (10, 'E6', 1.5), (11.5, 'D6', 0.5), (12, 'C#6', 3), (15, 'A5', 1),
          (16, 'D6', 1), (17, 'F#5', 1), (18, 'A5', 2), (20, 'G5', 1), (21, 'B5', 1), (22, 'E6', 2), (24, 'C#6', 1.5), (25.5, 'B5', 0.5), (26, 'A5', 1), (27, 'G5', 1), (28, 'E5', 2), (30, 'C#5', 2)]
    mel = m1 + [(32 + q, _tpn(nn, 2) if q < 28 else nn, l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        _aeria_wind(m, st, cf, 4, 0.25, 0.9)
        _gardia_rock(m, st, cf)
        for j, f in enumerate(cf[:3]): m.add('org2', st, v_sky_strings(f * 2, 3.9 * m.beat, 0.22), pan=(-0.3, 0.0, 0.3)[j])
        m.add('orgd', st, OB.timpani(cf[0], 0.5)); m.add('orgd', st + 2, OB.timpani(cf[0], 0.35))
        if b % 2 == 1: m.add('fx', st, p_wind_swell(4 * m.beat, 0.4))
        if b % 4 == 3:
            for i in range(6): m.add('orgd', st + 2.5 + i * 0.25, OB.timpani(cf[0], 0.2 + 0.06 * i))
        if b in (0, 8): m.add('orgd', st, OB.gong(0.5))

    def double(m, q, f, l):
        d = l * m.beat * 0.95; tones = chord(prog[int(q // 4)])
        harm_spirit(m, 'org1', q, f / 2, tones, d, 0.75, 'a'); m.add('org1', q, OB.horns(f / 2, d, 0.4), pan=-0.1); m.add('org1', q, v_sky_strings(f / 2, d, 0.2), pan=0.1)
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], bass=0.26, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, fx=0.4, crash_bars=(8,), rev_level=1.9)
    cfg.update(p or {})
    return image(116, 4, prog, mel, cfg, extra)



@song('sketch_ch12_boss1_b')
def sketch_ch12_boss1_b(p=None):
    """B 天空の舞と大地の盾：ロの短調→嬰ハの短調・3拍子・132・24小節。エアリアが空を舞う3拍子：雲の笛が8分で和音を舞い、2・3拍目に風。ガルディアは1拍目だけを低い金管・低弦・雲の大太鼓で重く守る。精霊の歌声・ホルン・天空の弦の3つで神秘的な旋律を。13小節目で1音上へ。
    【進行と感情】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7 ／ i–♭VI–♭II（ナポリ）–V7 → 嬰ハの短調で（最後は F♯7 でロの短調へ戻る）：自由に舞う風と、揺るがない岩
    【旋律】B4–F♯5–B5 と昇り、D6 で張る。最後は F♯5
    【音色】12章：精霊の歌声・雲の笛（エアリア）・砦の低弦（ガルディア）・天空の弦・雲の大太鼓・風のうねり。章の外：ホルン・トロンボーン・ティンパニ・銅鑼"""
    import make_bgm as OB
    prog = ['Bm', 'Em7', 'A7', 'Dmaj7', 'Gmaj7', 'C#m7b5', 'F#7', 'F#7', 'Bm', 'G', 'C', 'F#7',
            'C#m', 'F#m7', 'B7', 'Emaj7', 'Amaj7', 'D#m7b5', 'G#7', 'G#7', 'C#m', 'A', 'D', 'F#7']
    r1 = [[('B4', 1), ('F#5', 1), ('B5', 1)], [('A5', 2), ('G5', 1)], [('E5', 1), ('G5', 1), ('C#6', 1)], [('D6', 3)], [('B5', 2), ('G5', 1)], [('E5', 2), ('G5', 1)], [('F#5', 1), ('A#5', 1), ('C#6', 1)], [('A#5', 3)],
          [('F#5', 1), ('B5', 1), ('D6', 1)], [('D6', 2), ('B5', 1)], [('C6', 2), ('E5', 1)], [('F#5', 3)]]
    rows = r1 + [[(_tpn(nn, 2), l) for nn, l in row] for row in r1[:11]] + [r1[11]]
    mel = _bar3_mel(rows)

    def extra(m, b, st, cf, cn):
        _aeria_wind(m, st, cf, 3, 0.5, 1.0)
        _gardia_rock(m, st, cf, (0,), 1.0)
        m.add('fx', st + 1, p_wind_swell(2 * m.beat, 0.3))
        for j, f in enumerate(cf[:3]): m.add('org2', st, v_sky_strings(f * 2, 2.9 * m.beat, 0.22), pan=(-0.3, 0.0, 0.3)[j])
        m.add('orgd', st, OB.timpani(cf[0], 0.5))
        if b % 6 == 5:
            for i in range(6): m.add('orgd', st + i * 0.5, OB.timpani(cf[0], 0.2 + 0.06 * i))
        if b in (0, 12): m.add('orgd', st, OB.gong(0.5))

    def double(m, q, f, l):
        d = l * m.beat * 0.95; tones = chord(prog[int(q // 3)])
        harm_spirit(m, 'org1', q, f / 2, tones, d, 0.75, 'a'); m.add('org1', q, OB.horns(f / 2, d, 0.4), pan=-0.1); m.add('org1', q, v_sky_strings(f / 2, d, 0.2), pan=0.1)
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(0, 2.8, 1)], bass=0.26, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.5, 6000), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, fx=0.4, crash_bars=(12,), rev_level=1.9)
    cfg.update(p or {})
    return image(132, 3, prog, mel, cfg, extra)


@song('sketch_ch12_boss1_c')
def sketch_ch12_boss1_c(p=None):
    """C 双翼と岩盾：ホの短調→嬰ヘの短調・12/8（付点4分の4拍子・8分＝300）・16小節。翼で風を切って飛ぶ6拍子。エアリアの雲の笛が8分で駆け上がり、付点ごとに風が吹き抜ける。ガルディアの低い金管と低弦が「ドーン・ドン」の付点で地を固める。精霊の歌声・ホルン・天空の弦の3つで旋律を。9小節目で1音上へ。
    【進行と感情】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7 → 嬰ヘの短調で（最後は B7 でホへ戻る）：空を翔ける精霊と、仲間を守る精霊の共闘
    【旋律】B4–E5–G5–B5 と駆け上がり、C6 で張る。最後は D♯5
    【音色】12章：精霊の歌声・雲の笛（エアリア）・砦の低弦（ガルディア）・天空の弦・雲の大太鼓・風のうねり。章の外：ホルン・トロンボーン・ティンパニ・銅鑼"""
    import make_bgm as OB
    prog = ['Em', 'Am7', 'D7', 'Gmaj7', 'Cmaj7', 'F#m7b5', 'B7', 'B7', 'F#m', 'Bm7', 'E7', 'Amaj7', 'Dmaj7', 'G#m7b5', 'C#7', 'B7']
    r1 = [[('B4', 3), ('E5', 3), ('G5', 3), ('B5', 3)], [('C6', 6), ('A5', 6)], [('F#5', 3), ('A5', 3), ('C6', 6)], [('B5', 9), ('F#5', 3)],
          [('E5', 3), ('G5', 3), ('B5', 6)], [('A5', 6), ('C6', 6)], [('B5', 3), ('A5', 3), ('F#5', 6)], [('D#5', 6), ('F#5', 6)]]
    rows = r1 + [[(_tpn(nn, 2), l) for nn, l in row] for row in r1[:7]] + [r1[7]]
    mel = _rows12(rows)

    def extra(m, b, st, cf, cn):
        _aeria_wind(m, st, cf, 12, 1, 1.0)
        _gardia_rock(m, st, cf, (0, 4.5, 6), 0.85)
        for g in (3, 9): m.add('fx', st + g, p_wind_swell(3 * m.beat, 0.25))
        for j, f in enumerate(cf[:3]): m.add('org2', st, v_sky_strings(f * 2, 11.8 * m.beat, 0.22), pan=(-0.3, 0.0, 0.3)[j])
        m.add('orgd', st, OB.timpani(cf[0], 0.5)); m.add('orgd', st + 6, OB.timpani(cf[0], 0.35))
        if b in (0, 8): m.add('orgd', st, OB.gong(0.5))

    def double(m, q, f, l):
        d = l * m.beat * 0.95; tones = chord(prog[int(q // 12)])
        harm_spirit(m, 'org1', q, f / 2, tones, d, 0.75, 'a'); m.add('org1', q, OB.horns(f / 2, d, 0.4), pan=-0.1); m.add('org1', q, v_sky_strings(f / 2, d, 0.2), pan=0.1)
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(0, 2.8, 1), (6, 2.8, 1)], bass=0.26, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.2, 6000), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, fx=0.4, crash_bars=(8,), rev_level=1.8)
    cfg.update(p or {})
    return image(300, 12, prog, mel, cfg, extra)


# ━━━━━━━━━━ 12章ステージ1のボス（風翔の精霊エアリア＋岩盾の精霊ガルディア）の完成版（2026-11-11 開発者が案C を選んだ）━━━━━━━━━━
@song('bgm_boss_ch12_s1')
def bgm_boss_ch12_s1(p=None):
    """双翼と岩盾（12章ステージ1のボス 風翔の精霊エアリア＋岩盾の精霊ガルディア）：ホの短調→嬰ヘの短調・12/8（付点4分の4拍子・8分＝300）・28小節（約67秒）。案C「双翼と岩盾」。総力戦の古道（126・4拍子）から2秒で切り替わる（翼で風を切る6拍子で、はっきり違うリズムに）。
    エアリア（風・鳥。空を自由に飛び風を操る）＝右から雲の笛が駆け上がり、風が吹き抜ける ／ ガルディア（岩・大地。強固な身体で仲間を守る）＝左から低い金管・砦の低弦・雲の大太鼓が「ドーン・ドン」の付点で地を固める
    【進行と感情】
      前奏 1〜4      i–i–♭VI–V7：風のうねり、岩の金管、精霊の歌声の和音、銅鑼
      共闘 5〜12     i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7（5度ずつ巡る）：精霊の歌声・ホルン・天空の弦の3つで気高い旋律
      掛け合い 13〜16 iv–♭II（ナポリ）–V7–V7：エアリアの雲の笛が高く歌い、ガルディアの低い金管が低く答える
      共闘 17〜24    1音上（嬰ヘの短調）で
      頂 25〜28      i–♭VI–V7–IV7（B7 でホの短調へ戻る）：全員で
    【旋律】B4–E5–G5–B5 と駆け上がり、C6・D6 で張る
    【音色】12章：精霊の歌声・雲の笛（エアリア）・砦の低弦（ガルディア）・天空の弦・雲の大太鼓・風のうねり。章の外：ホルン・トロンボーン（ガルディア）・ティンパニ・銅鑼"""
    import make_bgm as OB
    th = ['Em', 'Am7', 'D7', 'Gmaj7', 'Cmaj7', 'F#m7b5', 'B7', 'B7']
    prog = ['Em', 'Em', 'C', 'B7'] + th + ['Am', 'F', 'B7', 'B7'] + ['F#m', 'Bm7', 'E7', 'Amaj7', 'Dmaj7', 'G#m7b5', 'C#7', 'C#7'] + ['F#m', 'D', 'C#7', 'B7']
    r1 = [[('B4', 3), ('E5', 3), ('G5', 3), ('B5', 3)], [('C6', 6), ('A5', 6)], [('F#5', 3), ('A5', 3), ('C6', 6)], [('B5', 9), ('F#5', 3)],
          [('E5', 3), ('G5', 3), ('B5', 6)], [('A5', 6), ('C6', 6)], [('B5', 3), ('A5', 3), ('F#5', 6)], [('D#5', 6), ('F#5', 6)]]
    ex = [[('E5', 3), ('A5', 3), ('C6', 6)], [('F5', 6), ('C5', 6)], [('D#6', 3), ('B5', 3), ('F#5', 6)], [('F#5', 6), ('D#5', 6)]]
    top = [[('C#5', 3), ('F#5', 3), ('A5', 3), ('C#6', 3)], [('D6', 6), ('A5', 6)], [('E#5', 3), ('G#5', 3), ('C#6', 6)], [('B5', 6), ('D#5', 6)]]
    rows = [[] for _ in range(4)] + r1 + ex + [[(_tpn(nn, 2), l) for nn, l in row] for row in r1] + top
    mel = _rows12([row if row else [] for row in rows])

    def extra(m, b, st, cf, cn):
        intro, exch = b < 4, 12 <= b < 16
        _aeria_wind(m, st, cf, 12, 1, 1.0 if not exch else 0.6)
        _gardia_rock(m, st, cf, (0, 4.5, 6), 0.85 if not exch else 0.6)
        for g in (3, 9): m.add('fx', st + g, p_wind_swell(3 * m.beat, 0.25))
        for j, f in enumerate(cf[:3]): m.add('org2', st, v_sky_strings(f * 2, 11.8 * m.beat, 0.3 if intro else 0.22), pan=(-0.3, 0.0, 0.3)[j])
        m.add('orgd', st, OB.timpani(cf[0], 0.5)); m.add('orgd', st + 6, OB.timpani(cf[0], 0.35))
        if intro: harm_spirit(m, 'org1', st, cf[0] * 2, cf, 11.8 * m.beat, 1.0, 'a')
        if b in (3, 11, 23):
            for i in range(8): m.add('orgd', st + 8 + i * 0.5, OB.timpani(cf[0], 0.2 + 0.05 * i))
        if b in (0, 4, 16, 24): m.add('orgd', st, OB.gong(0.5))

    def double(m, q, f, l):
        d = l * m.beat * 0.95; bar = int(q // 12); tones = chord(prog[bar])
        if 12 <= bar < 16:   # 掛け合い：エアリア（笛）とガルディア（低い金管）
            if bar % 2 == 0: m.add('org1', q, v_cloud_flute(f, d, 0.42), pan=0.5); harm_spirit(m, 'org1', q, f / 2, tones, d, 0.25, 'a')
            else: m.add('org1', q, OB.trombone(f / 4, d, 0.38), pan=-0.45); m.add('org1', q, OB.horns(f / 2, d, 0.3), pan=-0.3); m.add('org1', q, v_bastion_bass(f / 4, d, 0.32), pan=-0.2)
            return
        harm_spirit(m, 'org1', q, f / 2, tones, d, 0.75, 'a'); m.add('org1', q, OB.horns(f / 2, d, 0.4), pan=-0.1); m.add('org1', q, v_sky_strings(f / 2, d, 0.2), pan=0.1)
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(0, 2.8, 1), (6, 2.8, 1)], bass=0.26, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.2, 6000), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, fx=0.4, crash_bars=(4, 16, 24), rev_level=1.8)
    cfg.update(p or {})
    return image(300, 12, prog, mel, cfg, extra)


# ━━━━━━━━━━ 12章ステージ2のボス（星輝の精霊ルミエル＋月影の精霊セレネア）の試作：白い石と光る紋様の精霊の神殿。純粋な精霊として気高さと神秘、名前にふさわしい壮大さ（2026-11-11 開発者）。
# ルミエル（星・光。星の魔力を操る）＝右から竪琴が星のようにきらめく（音域は高すぎないように）／ セレネア（月・夜。月光を使った守り）＝左から低い精霊の歌声と天空の弦が、静かな月光の守りを張る。
# ボス曲の決まり：5度ずつ巡る和音・旋律を3つで重ねる（精霊の歌声・ホルン・天空の弦）・後半で1音上へ・章の外の金管と打楽器 ━━━━━━━━━━
def _lumiel_stars(m, st, cf, beats, step=0.5, v=1.0, fall=False):
    """ルミエル：竪琴が和音を星のようにきらめく（右）。fall で降りる"""
    import make_bgm as OB
    tones = [cf[0] * 2, cf[1] * 2, cf[2] * 2, cf[0] * 4, cf[1] * 4]
    order = (4, 3, 2, 1, 0, 1) if fall else (0, 1, 2, 3, 4, 3)
    for i in range(int(beats / step)):
        f = tones[order[i % 6]]
        while f > hz('E6'): f /= 2
        m.add('pluck', st + i * step, OB.harp(f, 1.4, (0.24 if i % 6 == 0 else 0.17) * v), pan=0.55)


def _selenea_moon(m, st, cf, dur, v=1.0):
    """セレネア：低い精霊の歌声（ウー）と天空の弦が月光の守りを張る（左）"""
    for j, f in enumerate(cf[:3]):
        g = f
        while g > hz('A4'): g /= 2
        while g < hz('D4'): g *= 2
        m.add('org2', st, v_spirit_voice(g, dur, 0.4 * v, 'u'), pan=-0.5 + 0.1 * j)
    m.add('org2', st, v_sky_strings(cf[0], dur, 0.3 * v), pan=-0.4)


@song('sketch_ch12_boss2_a')
def sketch_ch12_boss2_a(p=None):
    """A 星と月の円舞：イの短調→ロの短調・3拍子・120・24小節。神殿の白い床で、星と月が円を描いて舞う。右でルミエルの竪琴が8分できらめき、左でセレネアの低い歌声と弦が月光の守りを。砦の低弦と雲の大太鼓が1拍目。精霊の歌声・ホルン・天空の弦の3つで気高い旋律を。13小節目で1音上へ。
    【進行と感情】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7 ／ i–♭VI–♭II（ナポリ）–V7 → ロの短調で（最後は E7 でイへ戻る）：星の魔力と月の守り
    【旋律】E5–A5–C6 と昇り、E6 で張る。最後は G♯5
    【音色】12章：精霊の歌声・天空の弦・砦の低弦・雲の大太鼓・雲の笛。章の外：竪琴（ルミエル）・ホルン・ティンパニ・銅鑼"""
    import make_bgm as OB
    prog = ['Am', 'Dm7', 'G7', 'Cmaj7', 'Fmaj7', 'Bm7b5', 'E7', 'E7', 'Am', 'F', 'Bb', 'E7',
            'Bm', 'Em7', 'A7', 'Dmaj7', 'Gmaj7', 'C#m7b5', 'F#7', 'F#7', 'Bm', 'G', 'C', 'E7']
    r1 = [[('E5', 1), ('A5', 1), ('C6', 1)], [('D6', 2), ('A5', 1)], [('B5', 2), ('G5', 1)], [('G5', 1), ('B5', 1), ('E6', 1)], [('C6', 2), ('A5', 1)], [('D6', 2), ('F5', 1)], [('G#5', 2), ('B5', 1)], [('E5', 3)],
          [('A5', 1), ('C6', 1), ('E6', 1)], [('C6', 2), ('A5', 1)], [('D6', 2), ('F5', 1)], [('G#5', 3)]]
    rows = r1 + [[(_tpn(nn, 2), l) for nn, l in row] for row in r1[:11]] + [r1[11]]
    mel = _bar3_mel(rows)

    def extra(m, b, st, cf, cn):
        _lumiel_stars(m, st, cf, 3, 0.5)
        _selenea_moon(m, st, cf, 2.9 * m.beat)
        m.add('orgd', st, p_cloud_drum(0.85)); m.add('org2', st, v_bastion_bass(cf[0], 2.8 * m.beat, 0.6), pan=0.0)
        m.add('orgd', st, OB.timpani(cf[0], 0.45))
        if b % 6 == 5:
            for i in range(6): m.add('orgd', st + i * 0.5, OB.timpani(cf[0], 0.2 + 0.06 * i))
        if b in (0, 12): m.add('orgd', st, OB.gong(0.5))

    def double(m, q, f, l):
        d = l * m.beat * 0.95; tones = chord(prog[int(q // 3)])
        harm_spirit(m, 'org1', q, f / 2, tones, d, 0.75, 'a'); m.add('org1', q, OB.horns(f / 2, d, 0.4), pan=-0.1); m.add('org1', q, v_sky_strings(f / 2, d, 0.2), pan=0.1)
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(0, 2.8, 1)], bass=0.26, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.8, 6000), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, pluck=0.35, crash_bars=(12,), rev_level=2.0)
    cfg.update(p or {})
    return image(120, 3, prog, mel, cfg, extra)


@song('sketch_ch12_boss2_b')
def sketch_ch12_boss2_b(p=None):
    """B 月下の夜想：ニの短調→ホの短調・76・4拍子・16小節。半分の速さの壮大な夜想曲。左のセレネアの低い歌声と弦が夜の帳を広げ、右のルミエルの竪琴が16分で星をまく。精霊の歌声・ホルン・天空の弦の3つが長い旋律を歌い、ティンパニの連打と金管の膨らみ。9小節目で1音上へ。
    【進行と感情】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7 → ホの短調で（最後は A7 でニへ戻る）：静かで、果てしなく深い夜空
    【旋律】A5→D6 と大きく、2分音符の長い旋律。E6 まで、最後は C♯6→A5
    【音色】12章：精霊の歌声・天空の弦・砦の低弦・雲の大太鼓。章の外：竪琴（ルミエル）・ホルン・トロンボーン・ティンパニ・銅鑼"""
    import make_bgm as OB
    prog = ['Dm', 'Gm7', 'C7', 'Fmaj7', 'Bbmaj7', 'Em7b5', 'A7', 'A7', 'Em', 'Am7', 'D7', 'Gmaj7', 'Cmaj7', 'F#m7b5', 'B7', 'A7']
    m1 = [(0, 'A5', 2), (2, 'D6', 2), (4, 'Bb5', 3), (7, 'G5', 1), (8, 'E5', 2), (10, 'C6', 2), (12, 'A5', 4), (16, 'D6', 2), (18, 'F5', 2), (20, 'G5', 2), (22, 'Bb5', 2), (24, 'C#6', 2), (26, 'E6', 2), (28, 'C#6', 2), (30, 'A5', 2)]
    mel = m1 + [(32 + q, _tpn(nn, 2) if q < 28 else nn, l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        _lumiel_stars(m, st, cf, 4, 0.25, 0.8)
        _selenea_moon(m, st, cf, 3.9 * m.beat, 1.1)
        m.add('orgd', st, p_cloud_drum(0.9)); m.add('orgd', st + 2, p_cloud_drum(0.55)); m.add('org2', st, v_bastion_bass(cf[0], 3.8 * m.beat, 0.65), pan=0.0)
        m.add('orgd', st, OB.timpani(cf[0], 0.5))
        for i in range(4): m.add('orgd', st + 3 + i * 0.25, OB.timpani(cf[0], 0.18 + 0.05 * i))
        _brass_chord(m, st, cf, 3.6 * m.beat, 0.22)
        if b in (0, 8): m.add('orgd', st, OB.gong(0.5))

    def double(m, q, f, l):
        d = l * m.beat * 0.95; tones = chord(prog[int(q // 4)])
        harm_spirit(m, 'org1', q, f / 2, tones, d, 0.75, 'a'); m.add('org1', q, OB.horns(f / 2, d, 0.4), pan=-0.1); m.add('org1', q, v_sky_strings(f / 2, d, 0.2), pan=0.1)
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(0, 3.8, 1)], bass=0.26, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(4.0, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, pluck=0.35, crash_bars=(8,), rev_level=2.1)
    cfg.update(p or {})
    return image(76, 4, prog, mel, cfg, extra)


@song('sketch_ch12_boss2_c')
def sketch_ch12_boss2_c(p=None):
    """C 星降る夜：嬰ヘの短調→嬰トの短調・12/8（付点4分の4拍子・8分＝252）・16小節。右のルミエルの竪琴が8分で星が降るように下りてきて、左のセレネアの低い歌声と弦が月光を張る。付点の雲の大太鼓と低弦。精霊の歌声・ホルン・天空の弦の3つで旋律を。9小節目で1音上へ。
    【進行と感情】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7 → 嬰トの短調で（最後は C♯7 で嬰ヘへ戻る）：降りそそぐ星の魔力と、それを受け止める月の守り
    【旋律】C♯6 から A5–F♯5 と降り、D6 で張る。最後は E♯5（導音）
    【音色】12章：精霊の歌声・天空の弦・砦の低弦・雲の大太鼓。章の外：竪琴（ルミエル）・ホルン・ティンパニ・銅鑼"""
    import make_bgm as OB
    prog = ['F#m', 'Bm7', 'E7', 'Amaj7', 'Dmaj7', 'G#m7b5', 'C#7', 'C#7', 'G#m', 'C#m7', 'F#7', 'Bmaj7', 'Emaj7', 'A#m7b5', 'D#7', 'C#7']
    r1 = [[('C#6', 6), ('A5', 3), ('F#5', 3)], [('D6', 6), ('B5', 6)], [('G#5', 3), ('B5', 3), ('D6', 6)], [('C#6', 9), ('E5', 3)],
          [('F#5', 3), ('A5', 3), ('C#6', 6)], [('B5', 6), ('D6', 6)], [('C#6', 3), ('B5', 3), ('G#5', 6)], [('E#5', 6), ('G#5', 6)]]
    rows = r1 + [[(_tpn(nn, 2), l) for nn, l in row] for row in r1[:7]] + [r1[7]]
    mel = _rows12(rows)

    def extra(m, b, st, cf, cn):
        _lumiel_stars(m, st, cf, 12, 1, 1.0, fall=True)
        _selenea_moon(m, st, cf, 11.8 * m.beat)
        for q, v in ((0, 0.9), (4.5, 0.4), (6, 0.65)): m.add('orgd', st + q, p_cloud_drum(v))
        for q, v in ((0, 0.65), (6, 0.5)): m.add('org2', st + q, v_bastion_bass(cf[0], 5.6 * m.beat, v), pan=0.0)
        m.add('orgd', st, OB.timpani(cf[0], 0.5)); m.add('orgd', st + 6, OB.timpani(cf[0], 0.35))
        if b % 4 == 3:
            for i in range(8): m.add('orgd', st + 8 + i * 0.5, OB.timpani(cf[0], 0.2 + 0.05 * i))
        if b in (0, 8): m.add('orgd', st, OB.gong(0.5))

    def double(m, q, f, l):
        d = l * m.beat * 0.95; tones = chord(prog[int(q // 12)])
        harm_spirit(m, 'org1', q, f / 2, tones, d, 0.75, 'a'); m.add('org1', q, OB.horns(f / 2, d, 0.4), pan=-0.1); m.add('org1', q, v_sky_strings(f / 2, d, 0.2), pan=0.1)
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(0, 5.8, 1), (6, 5.8, 1)], bass=0.26, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.6, 6000), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, pluck=0.35, crash_bars=(8,), rev_level=2.0)
    cfg.update(p or {})
    return image(252, 12, prog, mel, cfg, extra)


# ━━━━━━━━━━ 12章ステージ2のボス（星輝の精霊ルミエル＋月影の精霊セレネア）の完成版（2026-11-11 開発者：「A の神秘さを残しつつ、より戦いの臨場感を」）━━━━━━━━━━
@song('bgm_boss_ch12_s2')
def bgm_boss_ch12_s2(p=None):
    """星と月の円舞（12章ステージ2のボス 星輝の精霊ルミエル＋月影の精霊セレネア）：イの短調→ロの短調・3拍子・138・48小節（約63秒）。案A「星と月の円舞」の神秘（星の竪琴・月光の歌声・3拍子の舞）を残し、戦いの臨場感を足した：砦の低弦の8分の刻み・軍の小太鼓・2拍目と3拍目の金管の打ち込み・16分にきらめく竪琴・トレモロの弦。最後の砦（132・4拍子）から2秒で切り替わる。
    ルミエル（星・光。星の魔力を操る）＝右から竪琴が星のようにきらめく ／ セレネア（月・夜。月光を使った守り）＝左から低い精霊の歌声と天空の弦が月光の守りを張る
    【進行と感情】
      前奏 1〜4       i–i–♭VI–V7：銅鑼、ティンパニの連打、竪琴と月光
      円舞 5〜16      i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7 ／ i–♭VI–♭II（ナポリ）–V7：精霊の歌声・ホルン・天空の弦の3つで気高い旋律
      星の嵐 17〜24   iv–i–♭II–V7–♭VI–♭VII–i–V7：竪琴が16分で降りそそぎ、ホルンとトランペットが旋律、ティンパニが8分で迫る
      円舞 25〜36     1音上（ロの短調）で
      月光の守り 37〜40 ♭VI–iv–♭II–V7：セレネアの歌声が大きく広がる（刻みは続く）
      頂 41〜48       i–♭VI–iv–V7 ／ i–♭VI–♭II–V7（E7 でイの短調へ戻る）：全員で
    【旋律】E5–A5–C6 と昇り、E6 で張る
    【音色】12章：精霊の歌声・天空の弦・砦の低弦・雲の大太鼓。章の外：竪琴（ルミエル）・ホルン・トランペット・トロンボーン・軍の小太鼓・ティンパニ・トレモロの弦・銅鑼"""
    import make_bgm as OB
    th = ['Am', 'Dm7', 'G7', 'Cmaj7', 'Fmaj7', 'Bm7b5', 'E7', 'E7', 'Am', 'F', 'Bb', 'E7']
    prog = (['Am', 'Am', 'F', 'E7'] + th + ['Dm', 'Am', 'Bb', 'E7', 'F', 'G', 'Am', 'E7']
            + ['Bm', 'Em7', 'A7', 'Dmaj7', 'Gmaj7', 'C#m7b5', 'F#7', 'F#7', 'Bm', 'G', 'C', 'F#7'] + ['G', 'Em', 'C', 'F#7'] + ['Bm', 'G', 'Em', 'F#7', 'Bm', 'G', 'C', 'E7'])
    r1 = [[('E5', 1), ('A5', 1), ('C6', 1)], [('D6', 2), ('A5', 1)], [('B5', 2), ('G5', 1)], [('G5', 1), ('B5', 1), ('E6', 1)], [('C6', 2), ('A5', 1)], [('D6', 2), ('F5', 1)], [('G#5', 2), ('B5', 1)], [('E5', 3)],
          [('A5', 1), ('C6', 1), ('E6', 1)], [('C6', 2), ('A5', 1)], [('D6', 2), ('F5', 1)], [('G#5', 3)]]
    storm = [[('A5', 1), ('D6', 1), ('F5', 1)], [('E5', 1), ('A5', 1), ('C6', 1)], [('D6', 2), ('Bb5', 1)], [('G#5', 2), ('B5', 1)], [('C6', 1), ('A5', 1), ('F5', 1)], [('D6', 2), ('B5', 1)], [('C6', 1), ('E6', 1), ('A5', 1)], [('G#5', 3)]]
    moon = [[('B5', 3)], [('G5', 2), ('E5', 1)], [('G5', 3)], [('A#5', 3)]]
    top = [[('F#5', 1), ('B5', 1), ('D6', 1)], [('D6', 2), ('B5', 1)], [('E6', 2), ('B5', 1)], [('A#5', 2), ('C#6', 1)], [('D6', 1), ('B5', 1), ('F#5', 1)], [('G5', 2), ('B5', 1)], [('C6', 2), ('G5', 1)], [('G#5', 3)]]
    mel = (_bar3_mel(r1, 4) + _bar3_mel(storm, 16) + _bar3_mel([[(_tpn(nn, 2), l) for nn, l in row] for row in r1], 24) + _bar3_mel(moon, 36) + _bar3_mel(top, 40))

    def extra(m, b, st, cf, cn):
        intro, stm, mn = b < 4, 16 <= b < 24, 36 <= b < 40
        _lumiel_stars(m, st, cf, 3, 0.25 if (stm or b >= 40) else 0.5, 0.8 if stm else 1.0, fall=stm)
        _selenea_moon(m, st, cf, 2.9 * m.beat, 1.0 if mn else 0.9)
        if intro: harm_spirit(m, 'org1', st, cf[0] * 2, cf, 2.9 * m.beat, 1.0, 'a'); _brass_chord(m, st, cf, 2.8 * m.beat, 0.25)
        # 戦いの刻み
        for i in range(6): m.add('org2', st + i * 0.5, v_bastion_bass(cf[0] if i != 5 else cf[2], 0.45 * m.beat, 0.65 if i % 2 == 0 else 0.45), pan=0.0)
        for q, v in ((0, 0.9), (1.5, 0.45), (2, 0.6)): m.add('orgd', st + q, p_cloud_drum(v))
        if not intro:
            for i, v in enumerate((0.25, 0.1, 0.15, 0.1, 0.2, 0.12)): m.add('orgd', st + i * 0.5, OB.snare(v * (0.7 if mn else 1)), pan=0.15)
            for q in (1, 2): _brass_chord(m, st + q, cf, 0.4 * m.beat, 0.3 * (0.6 if mn else 1))
            for f in cf[:3]: m.add('fx', st, OB.tremolo(f * 2, 2.9 * m.beat, 0.2), pan=0.3)
        m.add('orgd', st, OB.timpani(cf[0], 0.5))
        if stm:
            for i in range(6): m.add('orgd', st + i * 0.5, OB.timpani(cf[0], 0.2 + 0.03 * i))
        if b in (3, 15, 23, 35, 47):
            for i in range(6): m.add('orgd', st + i * 0.5, OB.timpani(cf[0], 0.2 + 0.06 * i))
        if b in (0, 16, 24, 40): m.add('orgd', st, OB.gong(0.5))

    def double(m, q, f, l):
        d = l * m.beat * 0.95; tones = chord(prog[int(q // 3)])
        if 48 <= q < 72:   # 星の嵐：ホルンとトランペット
            m.add('org1', q, OB.horns(f / 2, d, 0.45), pan=-0.1); m.add('org1', q, OB.trumpet(f / 2, d, 0.3), pan=0.2); harm_spirit(m, 'org1', q, f / 2, tones, d, 0.5, 'a')
            return
        if 108 <= q < 120:   # 月光の守り
            harm_spirit(m, 'org1', q, f / 2, tones, d, 0.6, 'u'); m.add('org1', q, v_sky_strings(f / 2, d, 0.2), pan=0.1)
            return
        harm_spirit(m, 'org1', q, f / 2, tones, d, 0.75, 'a'); m.add('org1', q, OB.horns(f / 2, d, 0.4), pan=-0.1); m.add('org1', q, v_sky_strings(f / 2, d, 0.2), pan=0.1)
        if q >= 120: m.add('org1', q, OB.trumpet(f / 2, d, 0.25), pan=0.2)
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(i * 0.5, 0.45, 1) for i in range(6)], bass=0.26, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.4, 6000), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, fx=0.4, pluck=0.35, crash_bars=(4, 16, 24, 40), rev_level=1.8)
    cfg.update(p or {})
    return image(138, 3, prog, mel, cfg, extra)


# ━━━━━━━━━━ 12章ステージ3のボス（封界の精霊アステリア＋勇者の子孫）の試作：島の頂の封印の祭壇。ゲームの最後のボス。
# アステリア（光・封印。魔王の力を閉じ込めた封印に関わる）＝精霊の歌声と天空の弦の光、封印の鎖のような低い持続音 ／ 勇者の子孫（1章の村の村長の息子・勇者の血）＝三英傑の動機（11章）と1章の村の旋律、人の合唱とトランペット。
# 第2形態でアステリアが聖樹の木剣に姿を変え、子孫が一人で振るう。ボス曲の決まり：5度ずつ巡る和音・旋律を3つで重ねる・後半で1音上へ・章の外の金管と打楽器 ━━━━━━━━━━
HERO_MOTIF_D = [(0, 'D5', 1), (1, 'A5', 1), (2, 'D6', 2), (4, 'Bb5', 1.5), (5.5, 'A5', 0.5), (6, 'G5', 2), (8, 'E5', 1), (9, 'G5', 1), (10, 'C6', 1.5), (11.5, 'Bb5', 0.5), (12, 'A5', 3), (15, 'F5', 1),
                (16, 'D6', 1.5), (17.5, 'C6', 0.5), (18, 'Bb5', 1), (19, 'F5', 1), (20, 'G5', 1), (21, 'Bb5', 1), (22, 'E5', 2), (24, 'C#5', 1), (25, 'E5', 1), (26, 'A5', 1), (27, 'C#6', 1), (28, 'A5', 2), (30, 'E5', 1), (31, 'C#5', 1)]   # 三英傑の動機の主題（11章の三英傑の誓いと同じ）


def _asteria_seal(m, st, cf, dur, v=1.0):
    """アステリア：封印の鎖のような低い持続音（根と5度）と、精霊の歌声の光"""
    m.add('org2', st, v_bastion_bass(cf[0], dur, 0.5 * v), pan=-0.2)
    m.add('org2', st, v_sky_strings(cf[0], dur, 0.3 * v), pan=-0.3); m.add('org2', st, v_sky_strings(cf[2], dur, 0.22 * v), pan=0.3)
    harm_spirit(m, 'org2', st, cf[0] * 2, cf, dur, 0.45 * v, 'a')


@song('sketch_ch12_boss3_a')
def sketch_ch12_boss3_a(p=None):
    """A 封印の守り手：ニの短調→ホの短調・120・4拍子・24小節。1〜4はアステリアの封印（精霊の歌声の光と低い鎖の持続音）。5〜12で勇者の子孫の三英傑の動機を、トランペット・ホルン・人の合唱と精霊の歌声が重ねる（5度ずつ巡る和音）。13〜16は1章の村の旋律（ニのドリアに移して）を雲の笛と人の合唱で（あの村の村長の息子）。17小節目で1音上へ、全員で。
    【進行と感情】封印 i–♭VI–iv–V ／ 子孫 i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7 ／ 村 i–♭VII–i–IV（ドリア）／ ホの短調で（最後は A7 でニへ戻る）：人類最後の希望が、精霊と共に立ちはだかる
    【旋律】三英傑の動機（D5–A5–D6、B♭5–A5）と1章の村の旋律
    【音色】12章：精霊の歌声・人の合唱・天空の弦・砦の低弦・雲の大太鼓・雲の笛・風のうねり。章の外：トランペット・ホルン・トロンボーン・軍の小太鼓・ティンパニ・銅鑼"""
    import make_bgm as OB
    prog = ['Dm', 'Bb', 'Gm', 'A'] + ['Dm', 'Gm7', 'C7', 'Fmaj7', 'Bbmaj7', 'Em7b5', 'A7', 'A7'] + ['Dm', 'C', 'Dm', 'G'] + ['Em', 'Am7', 'D7', 'Gmaj7', 'Cmaj7', 'F#m7b5', 'B7', 'A7']
    village = [(q, _tpn(nn, 5), l) for q, nn, l in CH1_VILLAGE_MEL if q < 16]
    mel = ([(16 + q, nn, l) for q, nn, l in HERO_MOTIF_D] + [(48 + q, nn, l) for q, nn, l in village]
           + [(64 + q, _tpn(nn, 2) if q < 28 else nn, l) for q, nn, l in HERO_MOTIF_D])

    def extra(m, b, st, cf, cn):
        if b < 4:
            _asteria_seal(m, st, cf, 3.9 * m.beat, 2.2); m.add('orgd', st, p_cloud_drum(0.9)); m.add('orgd', st, OB.timpani(cf[0], 0.4))
            if b == 0: m.add('orgd', st, OB.gong(0.55))
            if b == 3:
                for i in range(8): m.add('orgd', st + 2 + i * 0.25, OB.timpani(cf[0], 0.2 + 0.05 * i))
            return
        vil = 12 <= b < 16
        for i in range(8): m.add('org2', st + i * 0.5, v_bastion_bass(cf[0] if i % 4 != 3 else cf[2], 0.45 * m.beat, 0.65 if i % 2 == 0 else 0.45), pan=0.0)
        for q, v in ((0, 1.0), (2, 0.75), (3.5, 0.45)): m.add('orgd', st + q, p_cloud_drum(v))
        for i, v in enumerate((0.25, 0.1, 0.14, 0.1, 0.22, 0.1, 0.14, 0.12)): m.add('orgd', st + i * 0.5, OB.snare(v * (0.6 if vil else 1)), pan=0.15)
        m.add('orgd', st, OB.timpani(cf[0], 0.5)); m.add('orgd', st + 2, OB.timpani(cf[0], 0.35))
        for j, f in enumerate(cf[:3]): m.add('org2', st, v_sky_strings(f * 2, 3.9 * m.beat, 0.22), pan=(-0.35, 0.0, 0.35)[j])
        if not vil:
            for q in (2.5, 3.5): _brass_chord(m, st + q, cf, 0.45 * m.beat, 0.3)
        if b % 4 == 3: m.add('fx', st, p_wind_swell(4 * m.beat, 0.4))
        if b in (12, 16): m.add('orgd', st, OB.gong(0.55))

    def double(m, q, f, l):
        import make_bgm as OB
        d = l * m.beat * 0.95; tones = chord(prog[int(q // 4)])
        if 48 <= q < 64:   # 1章の村の旋律
            m.add('org1', q, v_cloud_flute(f, d, 0.4), pan=0.25); harm_human(m, 'org1', q, f / 2, tones, d, 0.5); harm_spirit(m, 'org1', q, f / 2, tones, d, 0.22, 'o')
            return
        m.add('org1', q, OB.trumpet(f / 2, d, 0.35), pan=0.2); m.add('org1', q, OB.horns(f / 2, d, 0.4), pan=-0.15)
        harm_spirit(m, 'org1', q, f / 2, tones, d, 0.55, 'a'); harm_human(m, 'org1', q, f / 4, tones, d, 0.5)
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.26, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.2, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, fx=0.4, crash_bars=(4, 16), rev_level=1.8)
    cfg.update(p or {})
    return image(120, 4, prog, mel, cfg, extra)


@song('sketch_ch12_boss3_b')
def sketch_ch12_boss3_b(p=None):
    """B 光の封界：ニ長調（リディアの E）→ホ長調・3拍子・126・24小節。封界の精霊の、まばゆく気高い光の3拍子。天空の弦が和音を8分で巡り、低い鎖の持続音、雲の大太鼓が1拍目。勇者の子孫のトランペットが2小節ごとに号令。精霊の歌声・ホルン・人の合唱の3つで、英雄の終止（♭VI–♭VII–I）を持つ長調の旋律を。13小節目で1音上へ。
    【進行と感情】I–V–vi–II（リディア）／ I–IV–ii7–V ／ ♭VI–♭VII–I–V7 → ホ長調で（最後は A7 でニへ戻る）：光そのものの精霊と、勇者の血を継ぐ若者
    【旋律】A4–D5–A5 と4度・5度で昇り、E6 で張る
    【音色】12章：精霊の歌声・人の合唱・天空の弦・砦の低弦・雲の大太鼓。章の外：トランペット・ホルン・トロンボーン・ティンパニ・銅鑼"""
    import make_bgm as OB
    p12 = ['D', 'A', 'Bm', 'E', 'D', 'G', 'Em7', 'A', 'Bb', 'C', 'D', 'A7']
    prog = p12 + ['E', 'B', 'C#m', 'F#', 'E', 'A', 'F#m7', 'B', 'C', 'D', 'E', 'A7']
    r1 = [[('A4', 1), ('D5', 1), ('A5', 1)], [('C#6', 2), ('B5', 1)], [('D6', 2), ('F#5', 1)], [('G#5', 3)], [('A5', 2), ('F#5', 1)], [('B5', 2), ('D6', 1)], [('E6', 2), ('B5', 1)], [('C#6', 3)],
          [('D6', 2), ('F5', 1)], [('G5', 1), ('C6', 1), ('E6', 1)], [('D6', 3)], [('C#6', 2), ('A5', 1)]]
    rows = r1 + [[(_tpn(nn, 2), l) for nn, l in row] for row in r1[:11]] + [r1[11]]
    mel = _bar3_mel(rows)

    def extra(m, b, st, cf, cn):
        for i, k in enumerate((0, 1, 2, 1, 2, 1)): m.add('org2', st + i * 0.5, v_sky_strings(cf[k] * 2, 0.6 * m.beat, 0.25 if i else 0.32), pan=(-0.3, 0.3)[i % 2])
        m.add('org2', st, v_bastion_bass(cf[0], 2.8 * m.beat, 0.5), pan=0.0)
        m.add('orgd', st, p_cloud_drum(1.0)); m.add('orgd', st + 2, p_cloud_drum(0.45)); m.add('orgd', st, OB.timpani(cf[0], 0.45))
        for q, v in ((1, 0.12), (2, 0.18), (2.5, 0.12)): m.add('orgd', st + q, OB.snare(v), pan=0.15)
        if b % 2 == 1: _hero_call(m, st, cf, 1, 0.8)
        if b % 6 == 5:
            for i in range(6): m.add('orgd', st + i * 0.5, OB.timpani(cf[0], 0.2 + 0.06 * i))
        if b in (0, 12): m.add('orgd', st, OB.gong(0.55))

    def double(m, q, f, l):
        import make_bgm as OB
        d = l * m.beat * 0.95; tones = chord(prog[int(q // 3)])
        harm_spirit(m, 'org1', q, f / 2, tones, d, 0.7, 'a'); m.add('org1', q, OB.horns(f / 2, d, 0.4), pan=-0.15); harm_human(m, 'org1', q, f / 4, tones, d, 0.5)
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(0, 2.8, 1)], bass=0.26, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.6, 6000), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, crash_bars=(12,), rev_level=1.9)
    cfg.update(p or {})
    return image(126, 3, prog, mel, cfg, extra)


@song('sketch_ch12_boss3_c')
def sketch_ch12_boss3_c(p=None):
    """C 最後の希望：ハの短調→ニの短調・12/8（付点4分の4拍子・8分＝288）・16小節。人類最後の希望の決戦。砦の低弦が付点で、雲の大太鼓とティンパニ。人の合唱と精霊の歌声とホルンが3つで旋律を重ね、トランペットの号令。9小節目で1音上へ、ここから前の章の楽器すべて（1章の弦・2章の笛・9章の角笛・10章のテルミン・11章の手回しの弦）が薄く重なる（すべての旅の終わり）。
    【進行と感情】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7 → ニの短調で（最後は G7 でハへ戻る）：これまでのすべての戦いの果て
    【旋律】G4–C5–E♭5–G5 と昇り、A♭5・D6 で張る
    【音色】12章：人の合唱・精霊の歌声・砦の低弦・雲の大太鼓・天空の弦。前の章の楽器（後半）。章の外：ホルン・トランペット・トロンボーン・ティンパニ・軍の小太鼓・銅鑼"""
    import make_bgm as OB
    prog = ['Cm', 'Fm7', 'Bb7', 'Ebmaj7', 'Abmaj7', 'Dm7b5', 'G7', 'G7', 'Dm', 'Gm7', 'C7', 'Fmaj7', 'Bbmaj7', 'Em7b5', 'A7', 'G7']
    r1 = [[('G4', 3), ('C5', 3), ('Eb5', 3), ('G5', 3)], [('Ab5', 6), ('F5', 6)], [('D5', 3), ('F5', 3), ('Ab5', 6)], [('G5', 9), ('D5', 3)],
          [('C5', 3), ('Eb5', 3), ('Ab5', 6)], [('F5', 6), ('Ab5', 6)], [('B5', 3), ('D6', 3), ('F5', 6)], [('D5', 6), ('B4', 6)]]
    rows = r1 + [[(_tpn(nn, 2), l) for nn, l in row] for row in r1[:7]] + [r1[7]]
    mel = _rows12(rows)

    def extra(m, b, st, cf, cn):
        for q, v in ((0, 0.7), (3, 0.5), (6, 0.65), (9, 0.5)): m.add('org2', st + q, v_bastion_bass(cf[0] if q != 9 else cf[2], 2.8 * m.beat, v), pan=0.0)
        for q, v in ((0, 1.0), (6, 0.75), (10.5, 0.45)): m.add('orgd', st + q, p_cloud_drum(v))
        for q, v in ((0, 0.28), (3, 0.18), (5, 0.12), (6, 0.25), (9, 0.18), (11, 0.15)): m.add('orgd', st + q, OB.snare(v), pan=0.15)
        m.add('orgd', st, OB.timpani(cf[0], 0.55)); m.add('orgd', st + 6, OB.timpani(cf[0], 0.4))
        for j, f in enumerate(cf[:3]): m.add('org2', st, v_sky_strings(f * 2, 11.8 * m.beat, 0.22), pan=(-0.35, 0.0, 0.35)[j])
        if b % 2 == 1: _hero_call(m, st, cf, 9, 0.8)
        if b in (0, 8): m.add('orgd', st, OB.gong(0.55))

    def double(m, q, f, l):
        import make_bgm as OB
        d = l * m.beat * 0.95; tones = chord(prog[int(q // 12)])
        harm_human(m, 'org1', q, f / 2, tones, d, 0.7); harm_spirit(m, 'org1', q, f / 2, tones, d, 0.5, 'a'); m.add('org1', q, OB.horns(f / 2, d, 0.4), pan=-0.15)
        if q >= 96:
            for k in range(5): _past_inst(m, k, q, f, d, 0.22)
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(0, 2.8, 1), (6, 2.8, 1)], bass=0.26, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.2, 6000), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, crash_bars=(8,), rev_level=1.8)
    cfg.update(p or {})
    return image(288, 12, prog, mel, cfg, extra)


# ━━━━━━━━━━ 12章ステージ3の最後のボス（第1形態）の完成版（2026-11-11 開発者が案A を選んだ）━━━━━━━━━━
@song('bgm_boss_ch12_s3')
def bgm_boss_ch12_s3(p=None):
    """封印の守り手（12章ステージ3の最後のボス・第1形態 封界の精霊アステリア＋勇者の子孫）：ニの短調→ホの短調・120・4拍子・32小節（約64秒）。案A「封印の守り手」に、最後の「封界」の区切りを足した。最後の砦（132）から2秒で切り替わる。
    1〜4はアステリアの封印（精霊の歌声の光と低い鎖の持続音）。5〜12で勇者の子孫の三英傑の動機を、トランペット・ホルン・人の合唱と精霊の歌声が重ねる（5度ずつ巡る和音）。13〜16は1章の村の旋律（ニのドリアに移して）を雲の笛と人の合唱で（あの村の村長の息子）。17小節目で1音上へ、全員で。
    【区切り】封印 1〜4 → 子孫 5〜12 → 村 13〜16 → 子孫 17〜24（1音上）→ 封界 25〜32（i–♭VI–iv–V7–i–♭VI–♭VII–V/♭VII：アステリアの歌声が長く、A7 でニへ戻る）
    【進行と感情】封印 i–♭VI–iv–V ／ 子孫 i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7 ／ 村 i–♭VII–i–IV（ドリア）／ ホの短調で（最後は A7 でニへ戻る）：人類最後の希望が、精霊と共に立ちはだかる
    【旋律】三英傑の動機（D5–A5–D6、B♭5–A5）と1章の村の旋律
    【音色】12章：精霊の歌声・人の合唱・天空の弦・砦の低弦・雲の大太鼓・雲の笛・風のうねり。章の外：トランペット・ホルン・トロンボーン・軍の小太鼓・ティンパニ・銅鑼"""
    import make_bgm as OB
    prog = ['Dm', 'Bb', 'Gm', 'A'] + ['Dm', 'Gm7', 'C7', 'Fmaj7', 'Bbmaj7', 'Em7b5', 'A7', 'A7'] + ['Dm', 'C', 'Dm', 'G'] + ['Em', 'Am7', 'D7', 'Gmaj7', 'Cmaj7', 'F#m7b5', 'B7', 'B7'] + ['Em', 'C', 'Am', 'B7', 'Em', 'C', 'D', 'A7']
    village = [(q, _tpn(nn, 5), l) for q, nn, l in CH1_VILLAGE_MEL if q < 16]
    mel = ([(16 + q, nn, l) for q, nn, l in HERO_MOTIF_D] + [(48 + q, nn, l) for q, nn, l in village]
           + [(64 + q, _tpn(nn, 2), l) for q, nn, l in HERO_MOTIF_D]
           + [(96 + q, nn, l) for q, nn, l in [(0, 'B5', 2), (2, 'E6', 2), (4, 'C6', 3), (7, 'B5', 1), (8, 'A5', 2), (10, 'E5', 2), (12, 'F#5', 2), (14, 'D#6', 2), (16, 'E6', 2), (18, 'B5', 2), (20, 'C6', 2), (22, 'E6', 2), (24, 'D6', 2), (26, 'F#5', 2), (28, 'E5', 2), (30, 'C#5', 2)]])   # 封界：アステリアの歌

    def extra(m, b, st, cf, cn):
        if b < 4:
            _asteria_seal(m, st, cf, 3.9 * m.beat, 2.2); m.add('orgd', st, p_cloud_drum(0.9)); m.add('orgd', st, OB.timpani(cf[0], 0.4))
            if b == 0: m.add('orgd', st, OB.gong(0.55))
            if b == 3:
                for i in range(8): m.add('orgd', st + 2 + i * 0.25, OB.timpani(cf[0], 0.2 + 0.05 * i))
            return
        vil = 12 <= b < 16
        for i in range(8): m.add('org2', st + i * 0.5, v_bastion_bass(cf[0] if i % 4 != 3 else cf[2], 0.45 * m.beat, 0.65 if i % 2 == 0 else 0.45), pan=0.0)
        for q, v in ((0, 1.0), (2, 0.75), (3.5, 0.45)): m.add('orgd', st + q, p_cloud_drum(v))
        for i, v in enumerate((0.25, 0.1, 0.14, 0.1, 0.22, 0.1, 0.14, 0.12)): m.add('orgd', st + i * 0.5, OB.snare(v * (0.6 if vil else 1)), pan=0.15)
        m.add('orgd', st, OB.timpani(cf[0], 0.5)); m.add('orgd', st + 2, OB.timpani(cf[0], 0.35))
        for j, f in enumerate(cf[:3]): m.add('org2', st, v_sky_strings(f * 2, 3.9 * m.beat, 0.22), pan=(-0.35, 0.0, 0.35)[j])
        if not vil:
            for q in (2.5, 3.5): _brass_chord(m, st + q, cf, 0.45 * m.beat, 0.3)
        if b % 4 == 3: m.add('fx', st, p_wind_swell(4 * m.beat, 0.4))
        if b in (12, 16, 24): m.add('orgd', st, OB.gong(0.55))
        if b >= 24: harm_spirit(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 0.35, 'a')

    def double(m, q, f, l):
        import make_bgm as OB
        d = l * m.beat * 0.95; tones = chord(prog[int(q // 4)])
        if 48 <= q < 64:   # 1章の村の旋律
            m.add('org1', q, v_cloud_flute(f, d, 0.4), pan=0.25); harm_human(m, 'org1', q, f / 2, tones, d, 0.4); harm_spirit(m, 'org1', q, f / 2, tones, d, 0.2, 'o')
            return
        if q >= 96:   # 封界：アステリアの歌声が長く、全員で
            harm_spirit(m, 'org1', q, f / 2, tones, d, 0.9, 'a'); m.add('org1', q, OB.horns(f / 2, d, 0.45), pan=-0.15); harm_human(m, 'org1', q, f / 4, tones, d, 0.5)
            return
        m.add('org1', q, OB.trumpet(f / 2, d, 0.35), pan=0.2); m.add('org1', q, OB.horns(f / 2, d, 0.4), pan=-0.15)
        harm_spirit(m, 'org1', q, f / 2, tones, d, 0.55, 'a'); harm_human(m, 'org1', q, f / 4, tones, d, 0.5)
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.26, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.2, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, fx=0.4, crash_bars=(4, 16, 24), rev_level=1.8)
    cfg.update(p or {})
    return image(120, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 12章ステージ3の最後のボス・第2形態（勇者の子孫が、聖樹の木剣に姿を変えたアステリアを振るう）の試作（2026-11-11 開発者）：
# 追いつめられた勇者と精霊。勇者は過去の英雄（11章の救世の勇者）の記憶を見て、ゼロに等しかった戦闘経験が補われる。精霊は負けを悟り、自身を勇者の剣へ変える。勝てなければ全てを失う覚悟の最終決戦。激しく、自信に溢れた曲。
# 過去の勇者の記憶＝11章の最後のボス曲「封印の英雄」の旋律の引用。剣になった精霊＝精霊の歌声の短い斬撃。第1形態の曲から、はっきり違うリズムと速さに ━━━━━━━━━━
MEMORY_HERO = [(0, 'D5', 2), (2, 'A5', 2), (4, 'D6', 3), (7, 'C6', 1), (8, 'C6', 2), (10, 'A5', 2), (12, 'G5', 3), (15, 'E5', 1)]   # 11章「封印の英雄」の旋律の頭（過去の勇者の記憶）


def _sword_slash(m, st, cf, qs, v=1.0):
    """剣になった精霊：精霊の歌声の短い斬撃と、雲の大太鼓"""
    for q in qs:
        for j, f in enumerate(cf[:3]): m.add('org2', st + q, v_spirit_voice(f * 2, 0.35 * m.beat, 0.25 * v, 'a'), pan=(-0.3, 0.0, 0.3)[j])
        m.add('orgd', st + q, p_cloud_drum(0.55 * v))


def _hero_lead(m, q, f, l, tones, k=1.0):
    """勇者の旋律：トランペット・ホルン・人の合唱、剣の精霊の歌声"""
    import make_bgm as OB
    d = l * m.beat * 0.95
    m.add('org1', q, OB.trumpet(f / 2, d, 0.42 * k), pan=0.2); m.add('org1', q, OB.horns(f / 2, d, 0.42 * k), pan=-0.15)
    harm_human(m, 'org1', q, f / 4, tones, d, 0.5 * k); harm_spirit(m, 'org1', q, f / 2, tones, d, 0.4 * k, 'a')


@song('sketch_ch12_boss3p2_a')
def sketch_ch12_boss3p2_a(p=None):
    """A 継がれし剣：ニ長調（ミクソリディア）→ホ長調・156・4拍子・20小節。1〜4小節は記憶：11章の「封印の英雄」の旋律を、精霊の歌声が遠くに（過去の勇者の記憶が流れ込む）、ティンパニと風が高まる。5小節目で一気に長調の決戦へ：軍の小太鼓が16分、砦の低弦が8分、トランペット・ホルン・人の合唱が自信に満ちた勇者の旋律を、剣の精霊の斬撃が裏拍に。13小節目で1音上へ。
    【進行と感情】記憶 i–♭VI–♭III–♭VII（11章の和音）／ 決戦 I–♭VII–IV–I ／ vi–IV–ii7–V → ホ長調で（最後は A でニの記憶へ戻る）：受け継いだ記憶と剣で、すべてを賭ける
    【旋律】D5–A5–D6 と跳ね、付点で G5–B5–D6 と駆け上がる。E6 まで
    【音色】12章：精霊の歌声（記憶と剣）・人の合唱・砦の低弦・雲の大太鼓・天空の弦・風のうねり。章の外：トランペット・ホルン・トロンボーン・軍の小太鼓・ティンパニ・銅鑼"""
    import make_bgm as OB
    prog = ['Dm', 'Bb', 'F', 'C', 'D', 'C', 'G', 'D', 'Bm', 'G', 'Em7', 'A', 'E', 'D', 'A', 'E', 'C#m', 'A', 'F#m7', 'A']
    m1 = [(0, 'D5', 1), (1, 'A5', 1), (2, 'D6', 2), (4, 'C6', 1.5), (5.5, 'G5', 0.5), (6, 'E5', 2), (8, 'D5', 0.75), (8.75, 'D5', 0.25), (9, 'G5', 1), (10, 'B5', 1), (11, 'D6', 1), (12, 'A5', 3), (15, 'F#5', 1),
          (16, 'B5', 1), (17, 'D6', 1), (18, 'F#5', 2), (20, 'G5', 1), (21, 'B5', 1), (22, 'E6', 2), (24, 'D6', 1.5), (25.5, 'B5', 0.5), (26, 'G5', 2), (28, 'A5', 2), (30, 'C#6', 1), (31, 'E5', 1)]
    mel = MEMORY_HERO + [(16 + q, nn, l) for q, nn, l in m1] + [(48 + q, _tpn(nn, 2) if q < 28 else nn, l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        if b < 4:   # 記憶
            for j, f in enumerate(cf[:3]): m.add('org2', st, v_sky_strings(f * 2, 3.9 * m.beat, 0.35), pan=(-0.3, 0.0, 0.3)[j])
            m.add('org2', st, v_bastion_bass(cf[0], 3.9 * m.beat, 0.7), pan=0.0)
            m.add('fx', st, p_wind_swell(4 * m.beat, 0.5)); m.add('orgd', st, OB.timpani(cf[0], 0.45))
            if b == 3:
                for i in range(12): m.add('orgd', st + 1 + i * 0.25, OB.timpani(cf[0], 0.2 + 0.03 * i))
                for i in range(8): m.add('orgd', st + 2 + i * 0.25, OB.snare(0.12 + 0.03 * i), pan=0.15)
            if b == 0: m.add('orgd', st, OB.gong(0.5))
            return
        for i, v in enumerate((0.3, 0.1, 0.15, 0.1, 0.25, 0.1, 0.15, 0.12, 0.3, 0.1, 0.15, 0.1, 0.25, 0.15, 0.2, 0.18)): m.add('orgd', st + i * 0.25, OB.snare(v), pan=0.15)
        for i in range(8): m.add('org2', st + i * 0.5, v_bastion_bass(cf[0] if i % 4 != 3 else cf[2], 0.45 * m.beat, 0.7 if i % 2 == 0 else 0.5), pan=0.0)
        m.add('orgd', st, p_cloud_drum(1.0)); m.add('orgd', st, OB.timpani(cf[0], 0.55)); m.add('orgd', st + 2, OB.timpani(cf[0], 0.4))
        _sword_slash(m, st, cf, (1.5, 3.5))
        for j, f in enumerate(cf[:3]): m.add('org2', st, v_sky_strings(f * 2, 3.9 * m.beat, 0.2), pan=(-0.3, 0.0, 0.3)[j])
        if b in (4, 12): m.add('orgd', st, OB.gong(0.55))

    def double(m, q, f, l):
        tones = chord(prog[int(q // 4)])
        if q < 16: harm_spirit(m, 'org1', q, f / 2, tones, l * m.beat * 0.95, 0.9, 'o'); return   # 過去の勇者の記憶
        _hero_lead(m, q, f, l, tones)
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.26, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.8, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, fx=0.4, crash_bars=(4, 12), rev_level=1.6)
    cfg.update(p or {})
    return image(156, 4, prog, mel, cfg, extra)


@song('sketch_ch12_boss3p2_b')
def sketch_ch12_boss3p2_b(p=None):
    """B 記憶の奔流：ロの短調→嬰ハの短調・12/8（付点4分の4拍子・8分＝360）・16小節。過去の勇者の記憶が奔流のように流れ込む、駆け足の6拍子。軍の小太鼓と砦の低弦が駆け足（タタタン）、トランペット・ホルン・人の合唱が付点4分で堂々と、剣の精霊の斬撃が付点ごと。2小節ごとにトランペットの号令。9小節目で1音上へ。
    【進行と感情】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7 → 嬰ハの短調で（最後は F♯7 でロへ戻る）：負ければ全てを失う、それでも揺るがない
    【旋律】F♯5–B5–D6 と昇り、E6 で張る
    【音色】12章：精霊の歌声（剣）・人の合唱・砦の低弦・雲の大太鼓・天空の弦。章の外：トランペット・ホルン・トロンボーン・軍の小太鼓・ティンパニ・銅鑼"""
    import make_bgm as OB
    prog = ['Bm', 'Em7', 'A7', 'Dmaj7', 'Gmaj7', 'C#m7b5', 'F#7', 'F#7', 'C#m', 'F#m7', 'B7', 'Emaj7', 'Amaj7', 'D#m7b5', 'G#7', 'F#7']
    r1 = [[('F#5', 3), ('B5', 3), ('D6', 6)], [('B5', 3), ('G5', 3), ('E5', 6)], [('C#6', 3), ('E6', 3), ('A5', 6)], [('F#5', 9), ('A5', 3)],
          [('B5', 3), ('D6', 3), ('G5', 6)], [('E6', 6), ('G5', 6)], [('A#5', 3), ('C#6', 3), ('E6', 6)], [('C#6', 6), ('F#5', 6)]]
    rows = r1 + [[(_tpn(nn, 2), l) for nn, l in row] for row in r1[:7]] + [r1[7]]
    mel = _rows12(rows)

    def extra(m, b, st, cf, cn):
        for g in (0, 3, 6, 9):
            for d, v in ((0, 0.3), (1, 0.14), (2, 0.2)): m.add('orgd', st + g + d, OB.snare(v), pan=0.15)
            for d, v in ((0, 0.7), (1, 0.4), (2, 0.5)): m.add('org2', st + g + d, v_bastion_bass(cf[0] if g != 9 else cf[2], 0.9 * m.beat, v), pan=0.0)
        m.add('orgd', st, p_cloud_drum(1.0)); m.add('orgd', st + 6, p_cloud_drum(0.7)); m.add('orgd', st, OB.timpani(cf[0], 0.55)); m.add('orgd', st + 6, OB.timpani(cf[0], 0.4))
        _sword_slash(m, st, cf, (3, 9), 0.9)
        for j, f in enumerate(cf[:3]): m.add('org2', st, v_sky_strings(f * 2, 11.8 * m.beat, 0.2), pan=(-0.3, 0.0, 0.3)[j])
        if b % 2 == 1: _hero_call(m, st, cf, 9, 0.8)
        if b in (0, 8): m.add('orgd', st, OB.gong(0.55))

    def double(m, q, f, l): _hero_lead(m, q, f, l, chord(prog[int(q // 12)]))
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(0, 2.8, 1), (3, 2.8, 1), (6, 2.8, 1), (9, 2.8, 1)], bass=0.26, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.8, 6000), dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, crash_bars=(8,), rev_level=1.6)
    cfg.update(p or {})
    return image(360, 12, prog, mel, cfg, extra)


@song('sketch_ch12_boss3p2_c')
def sketch_ch12_boss3p2_c(p=None):
    """C 全てを賭けて：ハの短調→ニの短調・168・4拍子・16小節。速く激しい最終決戦。短調の中で、4小節目ごとに長調の和音（C・D）が光る（自信と覚悟）。軍の小太鼓が16分、砦の低弦が8分、トランペット・ホルン・人の合唱が付点で駆け上がる旋律を、剣の精霊の斬撃が2拍半と4拍目に。9小節目で1音上へ。
    【進行と感情】i–♭VI–♭VII–I（長調の光）／ i–♭VI–♭VII–V → ニの短調で（最後は G でハへ戻る）：剣に宿った精霊と共に、最後の一撃へ
    【旋律】C5–G5–C6 と駆け上がり、E6（長調の光）で張る
    【音色】12章：精霊の歌声（剣）・人の合唱・砦の低弦・雲の大太鼓・天空の弦。章の外：トランペット・ホルン・トロンボーン・軍の小太鼓・ティンパニ・銅鑼"""
    import make_bgm as OB
    prog = ['Cm', 'Ab', 'Bb', 'C', 'Cm', 'Ab', 'Bb', 'G', 'Dm', 'Bb', 'C', 'D', 'Dm', 'Bb', 'C', 'G']
    m1 = [(0, 'C5', 0.5), (0.5, 'G5', 0.5), (1, 'C6', 1.5), (2.5, 'Bb5', 0.5), (3, 'G5', 1), (4, 'Ab5', 1.5), (5.5, 'G5', 0.5), (6, 'Eb5', 2), (8, 'F5', 1), (9, 'Bb5', 1), (10, 'D6', 2), (12, 'E6', 2), (14, 'C6', 2),
          (16, 'C5', 0.5), (16.5, 'G5', 0.5), (17, 'C6', 1.5), (18.5, 'D6', 0.5), (19, 'Eb6', 1), (20, 'C6', 2), (22, 'Ab5', 2), (24, 'Bb5', 1), (25, 'D6', 1), (26, 'F5', 2), (28, 'G5', 2), (30, 'B5', 2)]
    mel = m1 + [(32 + q, _tpn(nn, 2) if q < 28 else nn, l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        for i, v in enumerate((0.3, 0.1, 0.15, 0.1, 0.25, 0.1, 0.15, 0.12, 0.3, 0.1, 0.15, 0.1, 0.25, 0.15, 0.2, 0.18)): m.add('orgd', st + i * 0.25, OB.snare(v), pan=0.15)
        for i in range(8): m.add('org2', st + i * 0.5, v_bastion_bass(cf[0] if i % 4 != 3 else cf[2], 0.45 * m.beat, 0.7 if i % 2 == 0 else 0.5), pan=0.0)
        m.add('orgd', st, p_cloud_drum(1.0)); m.add('orgd', st + 2, p_cloud_drum(0.7)); m.add('orgd', st, OB.timpani(cf[0], 0.55)); m.add('orgd', st + 2, OB.timpani(cf[0], 0.4))
        _sword_slash(m, st, cf, (2.5, 3.5))
        for j, f in enumerate(cf[:3]): m.add('org2', st, v_sky_strings(f * 2, 3.9 * m.beat, 0.2), pan=(-0.3, 0.0, 0.3)[j])
        if b % 4 == 3:
            _hero_call(m, st, cf, 2, 0.9)
            for i in range(6): m.add('orgd', st + 2.5 + i * 0.25, OB.timpani(cf[0], 0.2 + 0.06 * i))
        if b in (0, 8): m.add('orgd', st, OB.gong(0.55))

    def double(m, q, f, l): _hero_lead(m, q, f, l, chord(prog[int(q // 4)]))
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.26, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.6, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, crash_bars=(8,), rev_level=1.5)
    cfg.update(p or {})
    return image(168, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 12章ステージ3の最後のボス・第2形態の完成版（2026-11-11 開発者：「A と C を組み合わせて」）━━━━━━━━━━
P2_FIERCE = [(0, 'C5', 0.5), (0.5, 'G5', 0.5), (1, 'C6', 1.5), (2.5, 'Bb5', 0.5), (3, 'G5', 1), (4, 'Ab5', 1.5), (5.5, 'G5', 0.5), (6, 'Eb5', 2), (8, 'F5', 1), (9, 'Bb5', 1), (10, 'D6', 2), (12, 'E6', 2), (14, 'C6', 2),
             (16, 'C5', 0.5), (16.5, 'G5', 0.5), (17, 'C6', 1.5), (18.5, 'D6', 0.5), (19, 'Eb6', 1), (20, 'C6', 2), (22, 'Ab5', 2), (24, 'Bb5', 1), (25, 'D6', 1), (26, 'F5', 2), (28, 'G5', 2), (30, 'B5', 2)]   # 案C の旋律（ハの短調）
P2_PROUD = [(0, 'D5', 1), (1, 'A5', 1), (2, 'D6', 2), (4, 'C6', 1.5), (5.5, 'G5', 0.5), (6, 'E5', 2), (8, 'D5', 0.75), (8.75, 'D5', 0.25), (9, 'G5', 1), (10, 'B5', 1), (11, 'D6', 1), (12, 'A5', 3), (15, 'F#5', 1),
            (16, 'B5', 1), (17, 'D6', 1), (18, 'F#5', 2), (20, 'G5', 1), (21, 'B5', 1), (22, 'E6', 2), (24, 'D6', 1.5), (25.5, 'B5', 0.5), (26, 'G5', 2), (28, 'A5', 2), (30, 'C#6', 1), (31, 'E5', 1)]   # 案A の旋律（ニ長調）


@song('bgm_boss_ch12_s3_p2')
def bgm_boss_ch12_s3_p2(p=None):
    """継がれし剣（12章ステージ3の最後のボス・第2形態 勇者の子孫と、聖樹の木剣に姿を変えたアステリア）：ニの短調／ニ長調→ホ・164・4拍子・40小節（約59秒）。案A「継がれし剣」（過去の勇者の記憶と、自信に満ちた長調の決戦）と案C「全てを賭けて」（速く激しい短調と、長調の和音の光）を交互に組み合わせた。封印の守り手（120）から切り替わる。
    追いつめられた勇者は過去の英雄（11章の救世の勇者）の記憶を見て、戦いの経験が補われる。精霊は負けを悟り、自身を剣に変える。勝てなければ全てを失う覚悟の最終決戦。
    【区切り】
      記憶 1〜4       i–♭VI–♭III–♭VII：11章「封印の英雄」の旋律を、精霊の歌声が遠くに（過去の勇者の記憶）。ティンパニと小太鼓が高まる
      覚悟 5〜12      i–♭VI–♭VII–I（長調の光）／ i–♭VI–♭VII–V：案C の速く激しい旋律（ニの短調）。剣の斬撃が2拍半と4拍目、4小節ごとに勇者の号令
      継がれし剣 13〜20 I–♭VII–IV–I ／ vi–IV–ii7–V：案A の自信に満ちた長調の旋律
      覚悟 21〜28     案C の旋律をホの短調で
      継がれし剣 29〜36 案A の旋律をホ長調で
      一撃 37〜40     ♭VI–♭VII–I–IV（A でニの記憶へ戻る）：全てを賭けた最後の一撃
    【音色】12章：精霊の歌声（記憶と剣）・人の合唱・砦の低弦・雲の大太鼓・天空の弦・風のうねり。章の外：トランペット・ホルン・トロンボーン・軍の小太鼓・ティンパニ・銅鑼"""
    import make_bgm as OB
    prog = (['Dm', 'Bb', 'F', 'C'] + ['Dm', 'Bb', 'C', 'D', 'Dm', 'Bb', 'C', 'A'] + ['D', 'C', 'G', 'D', 'Bm', 'G', 'Em7', 'A']
            + ['Em', 'C', 'D', 'E', 'Em', 'C', 'D', 'B'] + ['E', 'D', 'A', 'E', 'C#m', 'A', 'F#m7', 'B'] + ['C', 'D', 'E', 'A'])
    blow = [(0, 'E6', 2), (2, 'C6', 2), (4, 'D6', 1), (5, 'F#5', 1), (6, 'A5', 2), (8, 'G#5', 1), (9, 'B5', 1), (10, 'E6', 2), (12, 'C#6', 2), (14, 'A5', 2)]
    mel = (MEMORY_HERO + [(16 + q, _tpn(nn, 2), l) for q, nn, l in P2_FIERCE] + [(48 + q, nn, l) for q, nn, l in P2_PROUD]
           + [(80 + q, _tpn(nn, 4), l) for q, nn, l in P2_FIERCE] + [(112 + q, _tpn(nn, 2), l) for q, nn, l in P2_PROUD] + [(144 + q, nn, l) for q, nn, l in blow])

    def extra(m, b, st, cf, cn):
        if b < 4:   # 記憶
            for j, f in enumerate(cf[:3]): m.add('org2', st, v_sky_strings(f * 2, 3.9 * m.beat, 0.4), pan=(-0.3, 0.0, 0.3)[j])
            m.add('org2', st, v_bastion_bass(cf[0], 3.9 * m.beat, 0.8), pan=0.0)
            m.add('fx', st, p_wind_swell(4 * m.beat, 0.55)); m.add('orgd', st, OB.timpani(cf[0], 0.5)); m.add('orgd', st, p_cloud_drum(0.7))
            if b == 3:
                for i in range(12): m.add('orgd', st + 1 + i * 0.25, OB.timpani(cf[0], 0.2 + 0.03 * i))
                for i in range(8): m.add('orgd', st + 2 + i * 0.25, OB.snare(0.12 + 0.03 * i), pan=0.15)
            if b == 0: m.add('orgd', st, OB.gong(0.5))
            return
        fierce = 4 <= b < 12 or 20 <= b < 28
        for i, v in enumerate((0.3, 0.1, 0.15, 0.1, 0.25, 0.1, 0.15, 0.12, 0.3, 0.1, 0.15, 0.1, 0.25, 0.15, 0.2, 0.18)): m.add('orgd', st + i * 0.25, OB.snare(v), pan=0.15)
        for i in range(8): m.add('org2', st + i * 0.5, v_bastion_bass(cf[0] if i % 4 != 3 else cf[2], 0.45 * m.beat, 0.7 if i % 2 == 0 else 0.5), pan=0.0)
        m.add('orgd', st, p_cloud_drum(1.0)); m.add('orgd', st, OB.timpani(cf[0], 0.55)); m.add('orgd', st + 2, OB.timpani(cf[0], 0.4))
        if fierce: m.add('orgd', st + 2, p_cloud_drum(0.7))
        _sword_slash(m, st, cf, (2.5, 3.5) if fierce else (1.5, 3.5))
        for j, f in enumerate(cf[:3]): m.add('org2', st, v_sky_strings(f * 2, 3.9 * m.beat, 0.2), pan=(-0.3, 0.0, 0.3)[j])
        if fierce and b % 4 == 3:
            _hero_call(m, st, cf, 2, 0.9)
            for i in range(6): m.add('orgd', st + 2.5 + i * 0.25, OB.timpani(cf[0], 0.2 + 0.06 * i))
        if b >= 36: harm_spirit(m, 'org2', st, cf[0] * 2, cf, 3.9 * m.beat, 0.4, 'a')
        if b in (4, 12, 20, 28, 36): m.add('orgd', st, OB.gong(0.55))

    def double(m, q, f, l):
        tones = chord(prog[int(q // 4)])
        if q < 16: harm_spirit(m, 'org1', q, f / 2, tones, l * m.beat * 0.95, 1.0, 'o'); return   # 過去の勇者の記憶
        _hero_lead(m, q, f, l, tones, 1.0 if q < 144 else 1.1)
    cfg = dict(padwave='saw', padcut=1400, leadwave='tri', lead=0.0, bright=0.6, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], bass=0.26, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.7, 6000), double=double, org1=0.45, org2=0.45, orgd=0.5, pad=0.18, fx=0.4, crash_bars=(4, 12, 20, 28, 36), rev_level=1.6)
    cfg.update(p or {})
    return image(164, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 0章（干上がった海の底）を新しい作り方で作り直す（2026-11-12 開発者：「今の曲の雰囲気を残しつつ、新しい方向性に合わせて。前のものと聴き比べできるように、まとめて作って」）━━━━━━━━━━
# 0章：主人公（水晶のコア）が封印されていた海の底が干上がった所。地震の多い「地図のない大陸」。敵は見回りの村人（本当に目覚めるとは誰も思っていない）。
# 決まり（前の曲から残す）：勇ましくしない。乾いた寂しい場所で、古いものが静かに目覚めていく。ラを中心に（効果音の水晶・当たる音と揃える）。地鳴り。
# 前の曲から残す形：はじく低い弦の音型（根音・根音・5度・根音・根音・4度）・独奏の弦の旋律（E4–C4–D4–E4…）・鼓動の太鼓（ドッ・クン）・低い角笛の呼び声（ラ→シ♭）・刻む弦の和音・水晶。
# 新しい楽器（0章だけの物。8〜12章の楽器は使わない）：土の壺太鼓・乾いたはじく弦・砂の古弓（ヴィオール）・深みの角笛・震える弦・地鳴り・コアの水晶・砂の風・鼓動（サイン波）・封印の大太鼓
def p_clay_drum(vel=1.0, low=True):
    """土の壺太鼓：干上がった海の底の土で焼いた壺を手で叩く。low＝口をたたく「ボン」（叩いた後に音程が少し上がる、壺の太鼓らしい鳴り）・False＝縁を指で「コッ」"""
    if low:
        n = int(0.6 * SR); t = np.arange(n) / SR
        f = 92 * (1 + 0.18 * (1 - np.exp(-t / 0.08)))
        x = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.2)
        x += np.sin(2 * np.pi * np.cumsum(f * 2.1) / SR) * np.exp(-t / 0.07) * 0.25
        x += bp(noise(n), 200, 900) * np.exp(-t / 0.015) * 0.35
    else:
        n = int(0.25 * SR); t = np.arange(n) / SR
        x = np.sin(2 * np.pi * 310 * t) * np.exp(-t / 0.035) * 0.6 + bp(noise(n), 500, 1800) * np.exp(-t / 0.01) * 0.5
    x = tame(lowpass(x, 2500, 0.7), 6)
    x[:32] *= np.linspace(0, 1, 32)
    return x / (np.abs(x).max() + 1e-9) * vel


def v_dry_pluck(f, vel=1.0, dur=1.3):
    """乾いたはじく弦：低いガット弦を指ではじく。はじいた瞬間だけ明るく、すぐ乾いて沈む（前の曲のはじく低い弦の音型を受け継ぐ）"""
    n = int(dur * SR); t = np.arange(n) / SR
    x = saw(f, n) * 0.7 + tri(f * 1.002, n) * 0.5
    y = lowpass(x, 280 + 2000 * np.exp(-t / 0.05), 0.9) * np.exp(-t / 0.33)
    y += bp(noise(n), f * 2, min(f * 8, 3000)) * np.exp(-t / 0.008) * 0.3   # 指が弦を離れる音
    y = tame(y, 6)
    y[:64] *= np.linspace(0, 1, 64)
    return y / (np.abs(y).max() + 1e-9) * vel


def v_dust_viol(f, dur, vel=1.0):
    """砂の古弓（ヴィオール）：封印の頃の古い弓の弦。乾いて少しかすれ、胴が低く鳴る。ゆっくり揺れる（前の曲の独奏の弦の寂しい旋律を受け継ぐ）"""
    n = int((dur + 0.5) * SR); t = np.arange(n) / SR
    vib = 1 + 0.005 * np.sin(2 * np.pi * 5.2 * t) * np.clip((t - 0.35) / 0.6, 0, 1)
    x = (saw(f * vib * 0.998, n) + saw(f * vib * 1.0015, n)) / 2
    y = lowpass(x, 1700, 0.7) * 0.8 + bp(x, 250, 520) * 0.6
    bow = bp(noise(n), f * 2, min(f * 6, 3500)) * 0.05 * (0.6 + 0.4 * np.sin(2 * np.pi * 1.3 * t))   # 弓のかすれ
    y = tame(y + bow, 6)
    return y / (np.abs(y).max() + 1e-9) * adsr(n, 0.18, 0.4, 0.85, 0.45, dur) * vel


def v_shiver_strings(f, dur, vel=1.0):
    """震える弦：弓を細かく震わせる弦の合奏（トレモロ）。目覚めかけた物の、落ち着かない震え"""
    n = int((dur + 0.5) * SR); t = np.arange(n) / SR
    x = sum(saw(f * 2 ** (c / 1200), n) for c in (-7, 0, 6)) / 3
    trem = 0.55 + 0.45 * np.abs(np.sin(np.pi * 11.5 * t + rng.uniform(0, 3)))
    y = lowpass(x, 1500, 0.7) * trem
    y = tame(y, 6)
    return y / (np.abs(y).max() + 1e-9) * adsr(n, 0.25, 0.4, 0.9, 0.5, dur) * vel


def v_abyss_horn(f, dur, vel=1.0):
    """深みの角笛：海の底に沈んでいた古い角笛。低く太く、吹き始めに少し下からずり上がり、うなる（前の曲の低い角笛の呼び声 ラ→シ♭ を受け継ぐ）"""
    n = int((dur + 0.6) * SR); t = np.arange(n) / SR
    g = f * (1 - 0.025 * np.exp(-t / 0.09)) * (1 + 0.003 * np.sin(2 * np.pi * 3.6 * t))
    x = (saw(g, n) + saw(g * 1.004, n)) / 2 + np.sin(2 * np.pi * np.cumsum(g) / SR) * 0.4
    env = adsr(n, 0.15, 0.5, 0.85, 0.5, dur)
    y = lowpass(x, 250 + 900 * env, 0.9) * env
    y += bp(noise(n), 300, 900) * env * 0.03   # 息
    y = tame(y, 8)
    return y / (np.abs(y).max() + 1e-9) * vel


def p_quake(dur=5.0, vel=1.0):
    """地鳴り：大陸の下で地面がうなる。低いうねりがふくらんで引き、ときどき小石が転がる"""
    n = int(dur * SR); t = np.arange(n) / SR
    env = np.sin(np.pi * t / dur) ** 1.2
    x = lp(noise(n), 70, 4) * 6 * env * (1 + 0.3 * np.sin(2 * np.pi * 0.9 * t))
    x += np.sin(2 * np.pi * 38 * t + 0.4 * np.sin(2 * np.pi * 0.5 * t)) * env * 0.35
    for _ in range(int(dur * 2)):   # 小石
        k = int(rng.uniform(0.1, 0.85) * n); m = int(0.04 * SR); tt = np.arange(m) / SR
        x[k:k + m] += bp(noise(m), 400, 1400) * np.exp(-tt / 0.01) * rng.uniform(0.03, 0.08) * env[k]
    return hp(x, 25, 2) / (np.abs(x).max() + 1e-9) * vel


def p_core_crystal(f, vel=1.0, dur=3.5):
    """コアの水晶：封印されていた主人公（水晶のコア）の、やわらかいガラスの響き。高い音は浮くので E5 まで（それより上は1オクターブ下げる）"""
    while f > hz('E5'): f /= 2
    n = int(dur * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * f * t) * np.exp(-t / (dur * 0.35))
    x += np.sin(2 * np.pi * f * 2.76 * t) * np.exp(-t / (dur * 0.08)) * 0.12   # ガラスらしい倍音（弱く）
    x += np.sin(2 * np.pi * f * 2.0 * t) * np.exp(-t / (dur * 0.15)) * 0.2
    x *= 1 + 0.05 * np.sin(2 * np.pi * 4.5 * t)
    x = tame(lowpass(x, 2400, 0.7), 10)
    x[:256] *= np.linspace(0, 1, 256)
    return x / (np.abs(x).max() + 1e-9) * vel


def p_sand_wind(dur, vel=1.0):
    """砂の風：干上がった海の底を吹く乾いた風。高さがゆっくり上下し、砂粒がさらさら当たる"""
    n = int(dur * SR); t = np.arange(n) / SR
    env = np.sin(np.pi * t / dur) ** 1.3
    x = lowpass(noise(n), 350 + 650 * env * (0.7 + 0.3 * np.sin(2 * np.pi * 0.23 * t)), 1.3) * env
    grains = bp(noise(n), 900, 1800) * (rng.uniform(0, 1, n) > 0.997) * 2.0
    x += lowpass(grains, 1800, 0.7) * env * 0.4
    return tame(x, 10) / (np.abs(x).max() + 1e-9) * vel


def p_heartbeat(vel=1.0, second=False):
    """鼓動：サイン波の低いうなり（ドッ・クン）。second＝2つ目の「クン」（少し高く短い）。キックとして鳴らし、ほかの音を呼吸するように沈ませる"""
    n = int(0.5 * SR); t = np.arange(n) / SR
    f0 = 52 if not second else 60
    f = f0 + 40 * np.exp(-t / 0.03)
    x = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / (0.22 if not second else 0.14))
    x += lowpass(noise(n), 300, 0.7) * np.exp(-t / 0.01) * 0.15
    return np.tanh(x * 1.1) * vel


def p_seal_drum(vel=1.0):
    """封印の大太鼓：重い封印の扉を打つような、深い大太鼓（ボスの時だけ）"""
    n = int(1.4 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * np.cumsum(44 * (1 + 0.7 * np.exp(-t / 0.025))) / SR) * np.exp(-t / 0.45)
    x += np.sin(2 * np.pi * 88 * t) * np.exp(-t / 0.12) * 0.25
    x += lowpass(noise(n), 500, 0.7) * np.exp(-t / 0.03) * 0.3
    return hp(np.tanh(x * 1.3), 28, 2) * vel


SEABED_PAT = [(0, 1), (0.75, 1), (1.5, 1.5), (2, 1), (2.75, 1), (3.5, 1.335)]   # はじく低い弦の音型（前の曲から）：根音・根音・5度・根音・根音・4度


def _seabed_pluck(m, st, root, v=1.0, octave=False, track='pluck'):
    for i, (q, k) in enumerate(SEABED_PAT):
        if octave and i == 4: k = 2
        m.add(track, st + q, v_dry_pluck(root * k, (1.0 if i in (0, 3) else 0.7) * v * rng.uniform(0.9, 1.0)), pan=-0.15 if i % 2 == 0 else 0.1)


C0_MEL = [(0, 'E4', 3), (3, 'C4', 1), (4, 'D4', 2), (6, 'E4', 2), (8, 'C4', 3), (11, 'B3', 1), (12, 'A3', 4),
          (16, 'E4', 2), (18, 'G4', 2), (20, 'F4', 3), (23, 'E4', 1), (24, 'D4', 2), (26, 'C4', 2), (28, 'B3', 4)]   # 前の「干上がった海の底」の独奏の弦の旋律


@song('sketch_ch0_redo1_s1')
def sketch_ch0_redo1_s1(p=None):
    """【1回目の作り直し。開発者「イメージと違う」で使わない】干上がった海の底（0章ステージ1）：イのエオリア（短調）・96・4拍子・24小節（60秒）。前の曲（make_bgm.py・32小節）の雰囲気を残して、新しい作り方で作り直した（2026-11-12）。
    【感情】水の引いた海の底。乾いた風と土の太鼓だけの寂しい場所に、長い間封じられていた物の気配が少しずつ満ちる。勇ましくしない
    【進行と感情】
      前奏 1〜4      i–i–♭VImaj7–♭VII：砂の風・土の壺太鼓・はじく弦の音型・低い持続音。遠くでコアの水晶
      主題 5〜12     i–i–♭VImaj7–♭VII ／ i–iv–♭VImaj7–V：砂の古弓が前の曲の寂しい旋律を（E4–C4–D4–E4…）。ファのメジャー7の和音が乾いた明るさを一瞬だけ
      張りつめ 13〜20 i–♭II–i–♭VII ／ i–♭IImaj7–♭III–V7：シ♭（フリギアの♭II）で張りつめる。太鼓が増え、地鳴り、深みの角笛の持続音、鼓動のような低いキック。旋律は上がって C5–E5 へ、最後は G♯4（導音）
      戻り 21〜24    i–♭VImaj7–iv–V：静かに戻り、旋律は低く沈む。V（ミ）から頭のラへ
    【音色】0章の楽器：乾いたはじく弦・土の壺太鼓・砂の古弓・深みの角笛・地鳴り・コアの水晶・砂の風。シンセ：暗いスーパーソウのパッド（ごく薄く）・のこぎり波の低い持続音・サイン波のキック（張りつめる所だけ）
    【空間】乾いた場所なので響きは短め（2.0秒・高い音を早く吸う）"""
    prog = (['Am', 'Am', 'Fmaj7', 'G'] + ['Am', 'Am', 'Fmaj7', 'G', 'Am', 'Dm', 'Fmaj7', 'E']
            + ['Am', 'Bb', 'Am', 'G', 'Am', 'Bbmaj7', 'C', 'E7'] + ['Am', 'Fmaj7', 'Dm', 'E'])
    tense = [(48, 'A4', 2), (50, 'C5', 1), (51, 'B4', 1), (52, 'Bb4', 3), (55, 'A4', 1), (56, 'E4', 2), (58, 'A4', 2), (60, 'G4', 2), (62, 'D4', 2),
             (64, 'E4', 1), (65, 'A4', 1), (66, 'C5', 2), (68, 'D5', 2), (70, 'C5', 1), (71, 'Bb4', 1), (72, 'C5', 2), (74, 'E5', 2), (76, 'D5', 2), (78, 'G#4', 2)]
    back = [(80, 'A3', 4), (84, 'C4', 2), (86, 'E4', 2), (88, 'D4', 4), (92, 'G#3', 4)]
    mel = [(16 + q, nn, l) for q, nn, l in C0_MEL] + tense + back

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2 if b < 20 else 3
        root = chord(cn, 2)[0]
        _seabed_pluck(m, st, root, (2.2 if b < 2 else 1.9, 1.0, 1.0, 1.4)[sec], octave=(sec == 2))
        dv = (1.8, 1.0, 1.0, 1.3)[sec]
        for q, v, low in ((0, 0.9, True), (1.5, 0.5, False), (2.5, 0.7, True), (3.5, 0.4, False)): m.add('orgd', st + q, p_clay_drum(v * dv, low), pan=0.0 if low else 0.25)
        if sec == 2:   # 太鼓が増える・鼓動のような低いキック
            for q, v, low in ((0.75, 0.3, False), (3, 0.5, True), (3.75, 0.3, False)): m.add('orgd', st + q, p_clay_drum(v, low), pan=0.0 if low else -0.25)
            for q in (0, 2): m.kick('kick', st + q, p_heartbeat(0.8))
            if b % 2 == 0: m.add('org2', st, v_abyss_horn(cf[0] / 2 if cf[0] > hz('C3') else cf[0], 7.8 * m.beat, 0.4), pan=0.1)
        if b in (0, 8, 20): m.add('fx', st, p_sand_wind(16 * m.beat, 0.8 if b != 8 else 0.5), pan=rng.uniform(-0.4, 0.4))
        if b in (12, 16): m.add('fx', st, p_quake(5.5, 0.7))
        if sec == 0 or sec == 3:
            m.add('org2', st, v_dust_viol(cf[0] if cf[0] < hz('A3') else cf[0] / 2, 3.9 * m.beat, 0.5), pan=-0.2)   # 低い持続音（古弓の低い弦）

    def double(m, q, f, l):
        sec = 1 if q < 48 else 2 if q < 80 else 3
        m.add('org1', q, v_dust_viol(f, l * m.beat * 0.95, (1.1 if q < 32 else 0.75, 0.7, 0.9)[sec - 1]), pan=0.1)

    def crystals(m):
        for q, nn in ((2, 'E5'), (10, 'A4'), (26, 'C5'), (42, 'E5'), (58, 'A4'), (82, 'E5'), (90, 'C5')):
            m.add('org2', q, p_core_crystal(hz(nn), 0.35), pan=rng.uniform(-0.6, 0.6))

    cfg = dict(padwave='saw', padcut=800, pad=0.12, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 3.8, 1)], bass=0.2, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.0, 4000), double=double, org1=0.45, org2=0.45, orgd=0.5, pluck=0.45, kick=0.4, fx=0.4, crash_bars=(), rev_level=1.5, duck_pad=0.35)
    cfg.update(p or {})
    _orig_extra = extra

    def extra2(m, b, st, cf, cn):
        if b == 0: crystals(m)
        _orig_extra(m, b, st, cf, cn)
    return image(96, 4, prog, mel, cfg, extra2)


C0_AWAKE = ['Am', 'Bb', 'Am', 'Gm', 'Am', 'Bbmaj7', 'C', 'Bb']   # 前の「目覚め」の和音（ラ・シ♭・ラ・ソ短・ラ・シ♭・ド・シ♭）


@song('sketch_ch0_redo1_awake')
def sketch_ch0_redo1_awake(p=None):
    """【1回目の作り直し。使わない】目覚め（0章ステージ2・3）：イのフリギア・100・4拍子・24小節（57.6秒）。前の曲（make_bgm.py・32小節）の雰囲気を残して、新しい作り方で作り直した（2026-11-12）。
    【感情】封じられていた物が、鼓動とともに静かに目を覚ます。誰も本当に目覚めるとは思っていない。不気味で、だんだん抑えきれなくなる
    【進行と感情】i–♭II–i–♭vii–i–♭IImaj7–♭III–♭II：フリギアのシ♭がラに半音でのしかかる（前の曲の和音のまま）
      目覚め 1〜8    鼓動（サイン波のキック、ドッ・クン。パッドと弦が鼓動のたびに沈んで呼吸する）・土の壺太鼓・震える弦の和音が1小節ごとに強まる・深みの角笛の呼び声（ラ→シ♭）
      静けさ 9〜12   鼓動が半分になり、地鳴りとコアの水晶だけ（A4–E5–C5–B♭4）。低い弦がふくらむ
      高まり 13〜20  縁の太鼓が増え、角笛が5度で重なる。砂の古弓がフリギアの旋律（E4–F4–E4–D4…、2回目は A4–B♭4–A4）
      目覚めきる 21〜24 前の曲と同じく、ステージ1のはじく弦の音型が入る一番強い所。旋律を角笛と古弓で。シ♭から頭のラへ
    【音色】0章の楽器：鼓動・土の壺太鼓・震える弦・深みの角笛・砂の古弓・乾いたはじく弦・地鳴り・コアの水晶。シンセ：暗いスーパーソウのパッド・のこぎり波の低音（鼓動と一緒に沈む）
    【空間】2.4秒の響き。角笛は少し右、古弓は少し左"""
    return _awake(p, layer=False)


@song('sketch_ch0_redo1_layer')
def sketch_ch0_redo1_layer(p=None):
    """【1回目の作り直し。使わない】0章のボス（見回り兵）の時に「目覚め」へ重ねる音だけ（同じテンポ・同じ長さ。ゲームでは目覚めと同時に音量0で流しておき、ボスの Wave で2秒で上げる。2026-11-09 決めた形のまま）。
    曲を急に変えず、元の曲が少し重厚になり緊張感が出るように：封印の大太鼓（1・3拍）と4小節ごとの区切りの連打・はじく弦の音型（ずっと）・深みの角笛の持続音（根音の1オクターブ下）・高い所の震える弦（ラとシ♭がぶつかる）・地鳴り。
    大きさは「目覚め」と同じ倍率で揃える（main の LAYER_OF）"""
    return _awake(p, layer=True)


def _awake(p, layer):
    prog = C0_AWAKE + C0_AWAKE[:4] + C0_AWAKE + C0_AWAKE[4:]
    rise = [(48, 'E4', 2), (50, 'F4', 1), (51, 'E4', 1), (52, 'D4', 2), (54, 'F4', 2), (56, 'E4', 3), (59, 'C4', 1), (60, 'D4', 2), (62, 'Bb3', 2),
            (64, 'A4', 2), (66, 'Bb4', 1), (67, 'A4', 1), (68, 'F4', 2), (70, 'A4', 2), (72, 'G4', 2), (74, 'E4', 1), (75, 'G4', 1), (76, 'F4', 3), (79, 'E4', 1)]
    top = [(80, 'A4', 2), (82, 'C5', 1), (83, 'Bb4', 1), (84, 'A4', 2), (86, 'F4', 2), (88, 'G4', 2), (90, 'E4', 2), (92, 'F4', 3), (95, 'E4', 1)]
    mel = [] if layer else rise + top

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 8 else 1 if b < 12 else 2 if b < 20 else 3
        root = chord(cn, 2)[0]
        if layer:
            for q in (0, 2): m.kick('orgd', st + q, p_seal_drum(0.45))   # 鼓動と同じ拍なので、重なっても割れないくらいに
            if b % 4 == 3:   # 区切りの連打
                for i in range(8): m.add('orgd', st + 2 + i * 0.25, p_clay_drum(0.3 + 0.06 * i, i % 2 == 0), pan=rng.uniform(-0.2, 0.2))
            _seabed_pluck(m, st, root, 0.7, octave=True)
            if b % 2 == 0: m.add('org2', st, v_abyss_horn(root / 2, 7.8 * m.beat, 0.6), pan=0.0)
            hi = 'Bb4' if sec == 1 else ('A4' if b % 2 == 0 else 'Bb4')
            m.add('org1', st, v_shiver_strings(hz(hi), 3.95 * m.beat, 0.4 if sec != 1 else 0.5), pan=0.4)
            if b in (9, 13, 21): m.add('fx', st, p_quake(5.0, 0.6))
            return
        for beat in range(4):   # 鼓動：ドッ・クン
            if sec == 1 and beat % 2 == 1: continue
            hv = 1.5 if sec <= 1 else 1.0
            m.kick('kick', st + beat, p_heartbeat(1.0 if beat % 2 == 0 else 0.8))
            m.add('kick', st + beat + 0.28, p_heartbeat(0.55, True))
            m.add('orgd', st + beat, p_clay_drum((0.45 if beat % 2 == 0 else 0.35) * hv, True))
        if sec >= 2:   # 縁を叩く音が増える
            for q in (0.5, 1.5, 2.5, 3.5): m.add('orgd', st + q, p_clay_drum(0.3 * rng.uniform(0.8, 1.0), False), pan=0.3)
        if sec != 1:   # 震える弦の和音が1小節ごとに強まる
            for j, f in enumerate(cf[:3]):
                v = (0.78 + 0.015 * b) if sec == 0 else (0.4 + 0.02 * (b - 12)) if sec == 2 else 0.5
                m.add('org2', st, v_shiver_strings(f * (2 if sec == 3 and j == 2 else 1), 3.95 * m.beat, v), pan=(-0.45, 0.0, 0.45)[j])
        else:   # 静けさ：低い弦がふくらむ・水晶
            m.add('org2', st, v_dust_viol(cf[0], 3.9 * m.beat, 0.9), pan=-0.3)
            for j, f in enumerate(cf[:3]): m.add('org2', st, v_shiver_strings(f, 3.95 * m.beat, 0.35), pan=(-0.45, 0.0, 0.45)[j])
        if sec == 3: _seabed_pluck(m, st, root, 0.85)
        if b in (2, 6, 9, 11, 17): m.add('fx', st, p_quake(5.0, 0.75))

    def double(m, q, f, l):
        d = l * m.beat * 0.95
        if q < 80: m.add('org1', q, v_dust_viol(f, d, 0.55), pan=-0.15); return
        m.add('org1', q, v_dust_viol(f, d, 0.5), pan=-0.15)
        m.add('org1', q, v_abyss_horn(f / 2, d, 0.45), pan=0.2)   # 目覚めきる：角笛も旋律を1オクターブ下で

    def horns(m):
        for base, k in ((0, 0), (52, 1), (80, 1)):   # 深みの角笛の呼び声（ラ→シ♭）。2回目から5度上を重ねる
            m.add('org2', base, v_abyss_horn(hz('A2'), 3.0 * m.beat, 0.65), pan=0.25)
            m.add('org2', base + 16 if base == 0 else base + 4, v_abyss_horn(hz('A2'), 1.4 * m.beat, 0.6), pan=0.25)
            m.add('org2', (base + 18) if base == 0 else base + 6, v_abyss_horn(hz('Bb2'), 2.4 * m.beat, 0.65), pan=0.25)
            if k:
                m.add('org2', base, v_abyss_horn(hz('E3'), 3.0 * m.beat, 0.4), pan=-0.1)
                m.add('org2', base + 6, v_abyss_horn(hz('F3'), 2.4 * m.beat, 0.4), pan=-0.1)
        for q, nn in ((36, 'A4'), (40, 'E5'), (42, 'C5'), (44, 'Bb4'), (46, 'A4')):   # 水晶（目覚めかけたコア）
            m.add('fx', q, p_core_crystal(hz(nn), 0.7), pan=rng.uniform(-0.6, 0.6))

    def extra2(m, b, st, cf, cn):
        if b == 0 and not layer: horns(m)
        extra(m, b, st, cf, cn)
    if layer:
        cfg = dict(pad=0.0, bass=0.0, lead=0.0, kicks=[], claps=[], hat_step=0, hat=0.0, rev=(2.4, 4500), org1=0.55, org2=0.55, orgd=0.45, pluck=0.55, fx=0.45,
                   crash_bars=(), rev_level=1.5)
    else:
        cfg = dict(padwave='saw', padcut=900, pad=0.14, leadwave='tri', lead=0.0, bright=0.5, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], bass=0.22, kicks=[], claps=[], hat_step=0, hat=0.0,
                   rev=(2.4, 4500), double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.4, kick=0.45, fx=0.4, crash_bars=(), rev_level=1.5, duck_pad=0.45, duck_bass=0.4)
    cfg.update(p or {})
    return image(100, 4, prog, mel, cfg, extra2)


# ━━━━━━━━━━ 0章の作り直し：方向を決める試作3つ（2026-11-12 開発者：1回目の作り直しは「今聞くとイメージと違う」）━━━━━━━━━━
# どれも前の曲の旋律（C0_MEL）とラ中心・勇ましくしない、を残す。違うのは「前の楽器をどれだけ残すか」と「シンセ・リズムの強さ」
@song('sketch_ch0_img_a')
def sketch_ch0_img_a(p=None):
    """A 前の曲のまま深く：イの短調・96・4拍子・16小節（40秒）。楽器は前の曲と同じ（make_bgm のはじく低い弦・手で叩く太鼓・チェロ・独奏の弦・弦の合奏・鐘・風・地鳴り）。
    新しい作り方は「下支え」だけ：ごく暗いパッド・サイン波に近い低音・広い響き。前の曲の手触りはそのままに、音の厚みと奥行きだけを足す。
    【進行】i–i–♭VI–♭VII ／ i–iv–♭VI–V ／ i–♭II–i–♭VII ／ i–♭II–♭III–V（シ♭で張りつめて頭へ）
    【区切り】1〜4 音型と太鼓と風 → 5〜12 独奏の弦が前の旋律 → 13〜16 太鼓が増え、地鳴り"""
    import make_bgm as OB
    prog = ['Am', 'Am', 'F', 'G', 'Am', 'Am', 'F', 'G', 'Am', 'Dm', 'F', 'E', 'Am', 'Bb', 'C', 'E']
    mel = [(16 + q, nn, l) for q, nn, l in C0_MEL]

    def extra(m, b, st, cf, cn):
        root = chord(cn, 2)[0]; t = b >= 12
        for i, (q, k) in enumerate(SEABED_PAT):
            m.add('pluck', st + q, OB.pizz(root * (2 if t and i == 4 else k), 0.55 * (1.0 if i in (0, 3) else 0.75)), pan=-0.15)
        for q, v, low in ((0, 0.55, True), (1.5, 0.32, False), (2.5, 0.4, True), (3.5, 0.25, False)): m.add('orgd', st + q, OB.hand_drum(v * (1.3 if t else 1), low), pan=0.0 if low else 0.2)
        if t:
            for q, v, low in ((0.75, 0.2, False), (3, 0.3, True)): m.add('orgd', st + q, OB.hand_drum(v, low), pan=0.3)
        if b % 2 == 0:
            m.add('org2', st, OB.cello(root / 2 if root > hz('A2') else root, 8.2 * m.beat, 0.22), pan=-0.1)
            m.add('org2', st, OB.strings(cf[2], 8.0 * m.beat, 0.07, att=1.5, rel=1.5), pan=0.4)
        if b in (0, 8): m.add('fx', st, OB.wind(16 * m.beat, 0.07), pan=0.3)
        if b == 12: m.add('fx', st, OB.rumble(5.0, 0.3))
        if b in (0, 4, 10, 14): m.add('fx', st + 2, OB.bell(hz(('E5', 'A4', 'C5', 'E5')[(0, 4, 10, 14).index(b)]), 3.0, 0.08), pan=rng.uniform(-0.6, 0.6))

    def double(m, q, f, l): m.add('org1', q, OB.solo(f, l * m.beat * 0.95, 0.2), pan=0.15)
    cfg = dict(padwave='saw', padcut=700, pad=0.1, leadwave='tri', lead=0.0, bass_pat=[(0, 3.8, 1)], basswave='sq', bass=0.16, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.8, 4500), rev_level=1.6, double=double, org1=1.0, org2=1.0, orgd=1.0, pluck=1.0, fx=1.0, crash_bars=())
    cfg.update(p or {})
    return image(96, 4, prog, mel, cfg, extra)


@song('sketch_ch0_img_b')
def sketch_ch0_img_b(p=None):
    """B 海の記憶：イのエオリア・80・4拍子・16小節（48秒）。音楽よりも「場所」の曲。水が引いて何百年も経った海の底に、海だった頃の記憶だけが漂う。
    シンセが主役：三角波の柔らかいパッドがゆっくり揺れ、低いサイン波の持続音、コアの水晶が遠いこだまのように（ディレイで返る）。鼓動はまばら。
    旋律は前の曲のものを、暗い三角波でゆっくり（1オクターブ下で砂の古弓が薄くなぞる）。太鼓は土の壺太鼓が1小節に2つだけ
    【進行】i–♭VImaj7–i–♭VII ／ i–♭VImaj7–iv–V（半分の速さで和音が移る）
    【区切り】1〜4 持続音と水晶のこだまと砂の風 → 5〜12 旋律 → 13〜16 地鳴りが来て、旋律は高い所で途切れる"""
    prog = ['Am', 'Am', 'Fmaj7', 'Fmaj7', 'Am', 'Am', 'G', 'G', 'Am', 'Am', 'Fmaj7', 'Fmaj7', 'Dm', 'Dm', 'E', 'E']
    mel = [(16 + q, nn, l) for q, nn, l in C0_MEL]

    def extra(m, b, st, cf, cn):
        if b % 2 == 0:
            for q, nn in ((0, 0), (3, 2), (5.5, 1)): m.add('org2', st + q, p_core_crystal(cf[nn] * 4, 0.3 if b < 4 else 0.2), pan=(-0.5, 0.5, 0.0)[nn])
        for q, v in ((0, 0.55), (2.5, 0.35)): m.add('orgd', st + q, p_clay_drum(v, True), pan=0.0)
        if b % 2 == 1: m.kick('kick', st, p_heartbeat(0.7)); m.add('kick', st + 0.28, p_heartbeat(0.4, True))
        if b in (0, 8): m.add('fx', st, p_sand_wind(16 * m.beat, 0.6), pan=rng.uniform(-0.4, 0.4))
        if b == 12: m.add('fx', st, p_quake(6.0, 0.8))
        if b >= 12:   # 旋律が途切れた後：古弓の低い持続音と、高い所の水晶
            m.add('org1', st, v_dust_viol(cf[0] if cf[0] < hz('A3') else cf[0] / 2, 3.9 * m.beat, 0.6), pan=-0.2)
            m.add('org2', st + 1, p_core_crystal(cf[1] * 4, 0.3), pan=0.4)

    def double(m, q, f, l): m.add('org1', q, v_dust_viol(f / 2, l * m.beat * 0.95, 0.35), pan=-0.2)
    cfg = dict(padwave='tri', padcut=1100, padatt=1.5, pad=0.9, leadwave='tri', lead=0.16, bright=0.5, lead_dly=0.3, bass_pat=[(0, 3.9, 1)], basswave='sq', bass=0.24,
               kicks=[], claps=[], hat_step=0, hat=0.0, rev=(3.6, 4000), rev_level=1.9, dly_beats=1.5, double=double, org1=0.45, org2=0.5, orgd=0.45, kick=0.4, fx=0.4,
               crash_bars=(), duck_pad=0.3)
    cfg.update(p or {})
    return image(80, 4, prog, mel, cfg, extra)


@song('sketch_ch0_img_c')
def sketch_ch0_img_c(p=None):
    """C 封印の胎動：イのフリギア・108・4拍子・16小節（36秒）。戦闘の曲らしい推進力。サイン波のキックが 1・2拍半・3拍目、土の壺太鼓の縁が8分で刻み、
    はじく弦の音型を8分の休まない形にして（前の曲の音型の音を詰める）、暗いスーパーソウのパッドがキックで沈む。深みの角笛がラ→シ♭の呼び声。
    旋律は前の「干上がった海の底」を、フリギア（シ♭）に寄せて砂の古弓と角笛で重ねる。勇ましくはせず、不気味に迫る
    【進行】i–♭II–i–♭vii ／ i–♭II–♭III–♭II（前の「目覚め」の和音）
    【区切り】1〜4 キックと刻みと角笛 → 5〜12 旋律 → 13〜16 震える弦が加わり一番強く"""
    prog = ['Am', 'Bb', 'Am', 'Gm', 'Am', 'Bb', 'C', 'Bb'] * 2
    mel = [(16 + q, 'Bb3' if nn == 'B3' else nn, l) for q, nn, l in C0_MEL]   # シの音をシ♭に（フリギア）

    def extra(m, b, st, cf, cn):
        root = chord(cn, 2)[0]
        for i, k in enumerate((1, 1, 1.5, 1, 2, 1, 1.335, 1.5)): m.add('pluck', st + i * 0.5, v_dry_pluck(root * k, (0.8 if i % 4 == 0 else 0.55) * (1.7 if b < 4 else 1)), pan=-0.2 if i % 2 else 0.1)
        for i in range(8): m.add('orgd', st + i * 0.5, p_clay_drum((0.35 if i % 2 else 0.2) * (1.6 if b < 4 else 1), False), pan=0.3)
        for q in (1, 3): m.add('orgd', st + q, p_clay_drum(0.5, True))
        if b >= 12:
            for j, f in enumerate(cf[:3]): m.add('org2', st, v_shiver_strings(f * 2, 3.95 * m.beat, 0.4), pan=(-0.45, 0.0, 0.45)[j])
        if b in (0, 8):
            m.add('org2', st, v_abyss_horn(hz('A2'), 3.0 * m.beat, 0.6), pan=0.25)
            m.add('org2', st + 4, v_abyss_horn(hz('A2'), 1.4 * m.beat, 0.55), pan=0.25); m.add('org2', st + 6, v_abyss_horn(hz('Bb2'), 2.4 * m.beat, 0.6), pan=0.25)
        if b == 8: m.add('fx', st, p_quake(5.0, 0.6))

    def double(m, q, f, l):
        d = l * m.beat * 0.95
        m.add('org1', q, v_dust_viol(f, d, 0.6), pan=-0.15)
        if q >= 32: m.add('org1', q, v_abyss_horn(f / 2, d, 0.4), pan=0.2)
    cfg = dict(padwave='saw', padcut=1000, pad=0.2, leadwave='tri', lead=0.0, bass_pat=[(0, 0.9, 1), (1.5, 0.4, 1), (2, 0.9, 1), (3.5, 0.4, 1)], bass=0.3,
               kicks=[0, 1.5, 2], claps=[], hat_step=0, hat=0.0, kick=0.5, rev=(2.2, 4500), rev_level=1.4, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.4, fx=0.4,
               crash_bars=(), duck_pad=0.5)
    cfg.update(p or {})
    return image(108, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 0章の見直し（2026-11-12 開発者：「0章は海の干上がった浜辺で、チュートリアルがメインなので少し静かに」）━━━━━━━━━━
# 浜辺の楽器：流木の木琴・流木の割れ太鼓・ほら貝・貝殻の鳴子。前からの物：砂の風・コアの水晶（浮き玉のガラスのように）・砂の古弓・鼓動・地鳴り（まれに）
# 海は干上がっているので、波の音は使わない。静かに：太鼓はまばら、音を詰めない、高い音を出さない（大きさはほかの章と同じ物差しで揃え、静けさは音の数と柔らかさで出す）
def v_drift_marimba(f, vel=1.0, dur=1.6):
    """流木の木琴：浜に打ち上げられた流木を削った、柔らかく低い木の鳴り。やわらかい槌で叩く（倍音は木琴らしく4倍・10倍を少しだけ）"""
    n = int(dur * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * f * t) * np.exp(-t / 0.45)
    x += np.sin(2 * np.pi * f * 3.95 * t) * np.exp(-t / 0.08) * 0.22
    x += np.sin(2 * np.pi * f * 9.8 * t) * np.exp(-t / 0.02) * 0.05
    x += lowpass(noise(n), 900, 0.7) * np.exp(-t / 0.006) * 0.25   # 槌が当たる音
    x = tame(lowpass(x, 2200, 0.7), 8)
    x[:48] *= np.linspace(0, 1, 48)
    return x / (np.abs(x).max() + 1e-9) * vel


def p_slit_drum(vel=1.0, f=hz('A3'), tongue=0):
    """流木の割れ太鼓：太い流木をくりぬいた、低くこもった木の太鼓。tongue＝叩く舌（0 は低い方、1 は5度上）"""
    f = f * (1, 1.5)[tongue]
    n = int(0.8 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * f * (1 + 0.04 * np.exp(-t / 0.02)) * t) * np.exp(-t / 0.22)
    x += np.sin(2 * np.pi * f * 2.3 * t) * np.exp(-t / 0.06) * 0.45   # 木の胴の鳴り（スマホでも聞こえるように）
    x += bp(noise(n), 200, 1200) * np.exp(-t / 0.012) * 0.35
    x = tame(lowpass(x, 1600, 0.7), 6)
    x[:32] *= np.linspace(0, 1, 32)
    return x / (np.abs(x).max() + 1e-9) * vel


def v_conch(f, dur, vel=1.0):
    """ほら貝：浜に残された大きな貝を吹く、息の多い低い呼び声。吹き始めに少し下からずり上がり、ほとんど丸い音（前の曲の角笛の呼び声 ラ→シ♭ を受け継ぐ）"""
    n = int((dur + 0.5) * SR); t = np.arange(n) / SR
    g = f * (1 - 0.04 * np.exp(-t / 0.12)) * (1 + 0.003 * np.sin(2 * np.pi * 4.0 * t) * np.clip((t - 0.3) / 0.5, 0, 1))
    ph = 2 * np.pi * np.cumsum(g) / SR
    x = np.sin(ph) + 0.35 * np.sin(2 * ph) + 0.15 * np.sin(3 * ph) + 0.05 * np.sin(5 * ph)
    env = adsr(n, 0.2, 0.4, 0.85, 0.45, dur)
    breath = bp(noise(n), f * 1.5, min(f * 5, 2500)) * 0.12
    y = lowpass(x + breath, 1300, 0.7) * env
    y = tame(y, 8)
    return y / (np.abs(y).max() + 1e-9) * vel


def p_shell_rattle(vel=1.0, n_hits=4):
    """貝殻の鳴子：糸に通した貝殻が、風でからりと触れ合う。低めでやわらかく（高く刺さらないように）"""
    n = int(0.5 * SR); x = np.zeros(n)
    for i in range(n_hits):
        k = int((i * 0.06 + rng.uniform(0, 0.02)) * SR); m = int(0.06 * SR); t = np.arange(m) / SR
        h = (np.sin(2 * np.pi * rng.uniform(700, 1100) * t) * 0.5 + bp(noise(m), 600, 1500) * 0.5) * np.exp(-t / 0.015) * (1 - 0.15 * i)
        x[k:k + m] += h[:n - k]
    return tame(lowpass(x, 1800, 0.7), 10) / (np.abs(x).max() + 1e-9) * vel * 0.6


def _beach_pat(m, st, root, v=1.0, track='pluck'):
    """前の曲のはじく低い弦の音型（根音・根音・5度・根音・根音・4度）を、流木の木琴で柔らかく"""
    for i, (q, k) in enumerate(SEABED_PAT):
        f = root * k * 2
        m.add(track, st + q, v_drift_marimba(f, (1.0 if i in (0, 3) else 0.65) * v * rng.uniform(0.9, 1.0)), pan=-0.25 if i % 2 == 0 else 0.2)


@song('sketch_ch0_beach_instruments')
def sketch_ch0_beach_instruments(p=None):
    """0章の楽器の紹介（干上がった浜辺）：イの短調・84・4拍子・16小節。2小節ずつ：流木の木琴（前の曲の音型）→ 流木の割れ太鼓 → ほら貝の呼び声（ラ→シ♭）→ 貝殻の鳴子と砂の風 → コアの水晶 → 砂の古弓の旋律、最後の4小節で全部が静かに一緒に"""
    prog = ['Am', 'Am', 'Fmaj7', 'G', 'Am', 'Bb', 'Am', 'E', 'Am', 'Am', 'Dm', 'E', 'Am', 'Fmaj7', 'Dm', 'E']
    mel = [(40, 'E4', 3), (43, 'C4', 1), (44, 'D4', 2), (46, 'E4', 2)] + [(48 + q, nn, l) for q, nn, l in C0_MEL[:7]]

    def extra(m, b, st, cf, cn):
        root = chord(cn, 2)[0]; allx = b >= 12
        if b < 2 or allx: _beach_pat(m, st, root, 1.0 if not allx else 0.7)
        if 2 <= b < 4 or allx:
            for q, v, tg in ((0, 0.8, 0), (1.5, 0.45, 1), (2.5, 0.6, 0)): m.add('orgd', st + q, p_slit_drum(v * (0.7 if allx else 1), root * 2, tg), pan=0.1)
        if b == 4 or b == 12:
            m.add('org2', st, v_conch(hz('A3'), 3.0 * m.beat, 0.7), pan=0.25)
            m.add('org2', st + 4, v_conch(hz('A3'), 1.4 * m.beat, 0.6), pan=0.25); m.add('org2', st + 6, v_conch(hz('Bb3'), 2.4 * m.beat, 0.7), pan=0.25)
        if 6 <= b < 8 or allx:
            m.add('orgd', st + 1, p_shell_rattle(0.6), pan=rng.uniform(-0.5, 0.5))
            if b in (6, 12): m.add('fx', st, p_sand_wind(8 * m.beat, 0.7), pan=0.2)
        if 8 <= b < 10 or (allx and b % 2 == 0):
            for q, k in ((0, 0), (1.5, 2), (3, 1)): m.add('org2', st + q, p_core_crystal(cf[k] * 4, 0.45), pan=(-0.5, 0.5, 0.0)[k])

    def double(m, q, f, l): m.add('org1', q, v_dust_viol(f, l * m.beat * 0.95, 0.7), pan=0.1)
    cfg = dict(padwave='tri', padcut=1000, pad=0.0, leadwave='tri', lead=0.0, bass_pat=[(0, 3.8, 1)], bass=0.0, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.6, 4500), rev_level=1.6, double=double, org1=0.45, org2=0.5, orgd=0.5, pluck=0.45, fx=0.4, crash_bars=())
    cfg.update(p or {})
    return image(84, 4, prog, mel, cfg, extra)


@song('sketch_ch0_beach_a')
def sketch_ch0_beach_a(p=None):
    """イメージ1 干上がった浜辺（ステージ1の候補）：イの短調・84・4拍子・16小節（約46秒）。チュートリアルの静かな曲。
    流木の木琴が前の曲の音型をやわらかく、割れ太鼓は1小節に2つだけ、柔らかい三角波のパッドと低いサイン波に近い低音。砂の古弓が前の曲の旋律を静かに。
    ときどき貝殻の鳴子と砂の風、遠くにコアの水晶。
    【進行】i–i–♭VImaj7–♭VII ／ i–iv–♭VImaj7–V ／ i–♭II–i–♭VII ／ iv–♭VImaj7–iv–V（♭II のシ♭で一度だけ影がさす）"""
    prog = ['Am', 'Am', 'Fmaj7', 'G', 'Am', 'Dm', 'Fmaj7', 'E', 'Am', 'Bb', 'Am', 'G', 'Dm', 'Fmaj7', 'Dm', 'E']
    mel = [(16 + q, nn, l) for q, nn, l in C0_MEL]

    def extra(m, b, st, cf, cn):
        root = chord(cn, 2)[0]
        _beach_pat(m, st, root, 1.2 if b < 4 else 1.1 if b >= 12 else 0.85)
        for q, v, tg in ((0, 0.7, 0), (2.5, 0.45, 1)): m.add('orgd', st + q, p_slit_drum(v * (1.3 if b < 4 else 1), root * 2, tg), pan=0.1)
        if b % 4 == 2: m.add('orgd', st + 3, p_shell_rattle(0.5), pan=rng.uniform(-0.5, 0.5))
        if b in (0, 8): m.add('fx', st, p_sand_wind(16 * m.beat, 0.6), pan=rng.uniform(-0.4, 0.4))
        if b in (0, 2, 12, 14): m.add('org2', st + 2, p_core_crystal(cf[(0, 2, 1, 2)[(0, 2, 12, 14).index(b)]] * 4, 0.4), pan=rng.uniform(-0.6, 0.6))
        if b >= 12: m.add('org2', st, v_dust_viol(root * 2 if root * 2 < hz('A3') else root, 3.9 * m.beat, 1.0), pan=-0.2)

    def double(m, q, f, l): m.add('org1', q, v_dust_viol(f, l * m.beat * 0.95, 0.65 if q < 32 else 0.5), pan=0.1)
    cfg = dict(padwave='tri', padcut=1100, padatt=1.2, pad=0.6, leadwave='tri', lead=0.0, bass_pat=[(0, 3.8, 1)], basswave='sq', bass=0.18, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.6, 4500), rev_level=1.6, double=double, org1=0.45, org2=0.5, orgd=0.45, pluck=0.45, fx=0.4, crash_bars=())
    cfg.update(p or {})
    return image(84, 4, prog, mel, cfg, extra)


@song('sketch_ch0_beach_b')
def sketch_ch0_beach_b(p=None):
    """イメージ2 目覚め（ステージ2・3の候補）：イのフリギア・92・4拍子・16小節（約42秒）。静かなまま、少しだけ不穏に。
    サイン波の鼓動（ドッ・クン、やわらかく）と割れ太鼓。流木の木琴の音型。ほら貝が前の曲の角笛の呼び声（ラ→シ♭）。砂の古弓がフリギアの旋律。
    【進行】i–♭II–i–♭vii ／ i–♭IImaj7–♭III–♭II（前の「目覚め」の和音）"""
    prog = C0_AWAKE * 2
    mel = [(32, 'E4', 2), (34, 'F4', 1), (35, 'E4', 1), (36, 'D4', 2), (38, 'F4', 2), (40, 'E4', 3), (43, 'C4', 1), (44, 'D4', 2), (46, 'Bb3', 2),
           (48, 'A4', 2), (50, 'Bb4', 1), (51, 'A4', 1), (52, 'F4', 2), (54, 'A4', 2), (56, 'G4', 2), (58, 'E4', 1), (59, 'G4', 1), (60, 'F4', 3), (63, 'E4', 1)]

    def extra(m, b, st, cf, cn):
        root = chord(cn, 2)[0]
        for beat in (0, 2):
            m.kick('kick', st + beat, p_heartbeat(0.8)); m.add('kick', st + beat + 0.28, p_heartbeat(0.45, True))
        m.add('orgd', st + 1.5, p_slit_drum(0.4, root * 2, 1), pan=0.15)
        if b >= 4: _beach_pat(m, st, root, 0.8)
        if b in (0, 8):
            m.add('org2', st, v_conch(hz('A3'), 3.0 * m.beat, 0.7), pan=0.25)
            m.add('org2', st + 4, v_conch(hz('A3'), 1.4 * m.beat, 0.6), pan=0.25); m.add('org2', st + 6, v_conch(hz('Bb3'), 2.4 * m.beat, 0.7), pan=0.25)
            if b == 8: m.add('org2', st + 6, v_conch(hz('F4'), 2.4 * m.beat, 0.4), pan=-0.1)
        if b < 8:
            m.add('org2', st, v_dust_viol(root * 2 if root * 2 < hz('A3') else root, 3.9 * m.beat, 0.55 if b < 4 else 0.9), pan=-0.2)
        if b in (2, 3):
            for q, nn in ((0, 'A4'), (2, 'E5')) if b == 2 else ((0, 'C5'), (2, 'Bb4')): m.add('fx', st + q, p_core_crystal(hz(nn), 0.5), pan=rng.uniform(-0.6, 0.6))
        if b == 12: m.add('fx', st, p_quake(5.0, 0.5))

    def double(m, q, f, l): m.add('org1', q, v_dust_viol(f, l * m.beat * 0.95, 0.65 if q < 48 else 0.55), pan=-0.1)
    cfg = dict(padwave='tri', padcut=1000, padatt=1.0, pad=0.55, leadwave='tri', lead=0.0, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], basswave='sq', bass=0.18, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.6, 4500), rev_level=1.6, double=double, org1=0.45, org2=0.5, orgd=0.45, pluck=0.45, kick=0.35, fx=0.4, crash_bars=(), duck_pad=0.3, duck_bass=0.3)
    cfg.update(p or {})
    return image(92, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 0章の仕上げ（2026-11-12 開発者：「浜辺はこれでいい。目覚めをもう少しだけ明るく。ボスはすべての章で新しい作り方に変える」）━━━━━━━━━━
@song('bgm_battle_ch0_s1')
def bgm_battle_ch0_s1(p=None):
    """干上がった浜辺（0章ステージ1。チュートリアル）：イの短調・84・4拍子・20小節（約57秒）。浜辺のイメージ（sketch_ch0_beach_a）から仕上げた。
    【感情】海が干上がった浜辺。乾いた風と流木の音だけの静かな所で、封じられていた物が目を覚ます前の、ひっそりとした時間。勇ましくせず、静かに
    【進行と感情】
      前奏 1〜4    i–i–♭VImaj7–♭VII：流木の木琴が前の曲の音型（根音・根音・5度…）、割れ太鼓が1小節に2つ、砂の風、遠くのコアの水晶
      主題 5〜12   i–i–♭VImaj7–♭VII ／ i–iv–♭VImaj7–V：砂の古弓が前の曲の旋律（E4–C4–D4–E4…）を静かに
      影 13〜16    i–♭II–i–♭VII：シ♭で一度だけ影がさす。旋律は少し上がって A4–C5–B♭4。ほら貝が低く遠く
      戻り 17〜20  iv–♭VImaj7–iv–V：旋律は低く沈み、G♯3（導音）から頭のラへ
    【音色】0章（浜辺）の楽器：流木の木琴・流木の割れ太鼓・ほら貝・貝殻の鳴子・砂の風・コアの水晶・砂の古弓。シンセ：柔らかい三角波のパッド・矩形波を丸めた低音
    【空間】2.6秒の響き。静けさは音の数と柔らかさで出し、大きさはほかの章と同じ物差しで揃える"""
    prog = ['Am', 'Am', 'Fmaj7', 'G'] + ['Am', 'Am', 'Fmaj7', 'G', 'Am', 'Dm', 'Fmaj7', 'E'] + ['Am', 'Bb', 'Am', 'G'] + ['Dm', 'Fmaj7', 'Dm', 'E']
    shadow = [(48, 'A4', 2), (50, 'C5', 1), (51, 'B4', 1), (52, 'Bb4', 3), (55, 'A4', 1), (56, 'E4', 2), (58, 'A4', 2), (60, 'G4', 3), (63, 'D4', 1)]
    back = [(64, 'F4', 2), (66, 'E4', 2), (68, 'C4', 3), (71, 'D4', 1), (72, 'A3', 4), (76, 'B3', 2), (78, 'G#3', 2)]
    mel = [(16 + q, nn, l) for q, nn, l in C0_MEL] + shadow + back

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2 if b < 16 else 3
        root = chord(cn, 2)[0]
        _beach_pat(m, st, root, (1.2, 0.85, 0.85, 1.0)[sec])
        for q, v, tg in ((0, 0.7, 0), (2.5, 0.45, 1)): m.add('orgd', st + q, p_slit_drum(v * (1.3 if sec == 0 else 1), root * 2, tg), pan=0.1)
        if sec == 2: m.add('orgd', st + 3.5, p_slit_drum(0.3, root * 2, 1), pan=-0.1)
        if b % 4 == 2: m.add('orgd', st + 3, p_shell_rattle(0.5), pan=rng.uniform(-0.5, 0.5))
        if b in (0, 8, 16): m.add('fx', st, p_sand_wind(16 * m.beat, 0.6), pan=rng.uniform(-0.4, 0.4))
        if sec == 2 and b % 2 == 0: m.add('org2', st, v_conch(cf[0] if cf[0] < hz('C4') else cf[0] / 2, 7.6 * m.beat, 0.35), pan=0.3)   # ほら貝が低く遠く
        if sec in (0, 3) and b % 2 == 0: m.add('org2', st + 2, p_core_crystal(cf[(0, 2)[b // 2 % 2]] * 4, 0.4), pan=rng.uniform(-0.6, 0.6))
        if sec == 3: m.add('org2', st, v_dust_viol(root * 2 if root * 2 < hz('A3') else root, 3.9 * m.beat, 0.45), pan=-0.2)

    def double(m, q, f, l): m.add('org1', q, v_dust_viol(f, l * m.beat * 0.95, 0.65 if q < 32 else 0.5 if q < 64 else 0.55), pan=0.1)
    cfg = dict(padwave='tri', padcut=1100, padatt=1.2, pad=0.6, leadwave='tri', lead=0.0, bass_pat=[(0, 3.8, 1)], basswave='sq', bass=0.18, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.6, 4500), rev_level=1.6, double=double, org1=0.45, org2=0.5, orgd=0.45, pluck=0.45, fx=0.4, crash_bars=())
    cfg.update(p or {})
    return image(84, 4, prog, mel, cfg, extra)


@song('bgm_battle_ch0')
def bgm_battle_ch0(p=None):
    """目覚め（0章ステージ2・3。チュートリアル）：イのドリア・92・4拍子・24小節（約63秒）。目覚めのイメージ（sketch_ch0_beach_b）から、開発者の「もう少しだけ明るく」で、
    フリギア（シ♭）をドリア（ファ♯の明るい6度、ニの長調の IV）に変えた。ほら貝の呼び声もラ→シ♭ からラ→シへ。短調のままで、明るく軽くはしない
    【感情】封じられていた物が、鼓動とともに目を覚ます。不穏さより「目覚める」ことの、かすかな光
    【進行と感情】i–IV–i–♭VII ／ ♭VI–♭VII–i–V（ドリアの IV＝D が光をさす。最後は V＝E の導音で頭へ）
      鼓動 1〜4      やわらかい鼓動（ドッ・クン）と割れ太鼓、古弓の低い持続音、ほら貝の呼び声（ラ→シ）
      目覚め 5〜8    流木の木琴の音型が加わる
      旋律 9〜16     砂の古弓がドリアの旋律（E4–F♯4–E4…、後半は A4–C5 から B4–D5 へ上がる）
      静けさ 17〜20  鼓動が半分になり、コアの水晶と、ほら貝の呼び声が5度で重なる。まれな地鳴り
      光 21〜24      旋律の続きを、古弓とほら貝（1オクターブ下）で。G♯4 から頭のラへ
    【音色】0章（浜辺）の楽器：鼓動（サイン波）・流木の割れ太鼓・流木の木琴・ほら貝・砂の古弓・コアの水晶・貝殻の鳴子・地鳴り。シンセ：三角波のパッド・低音（鼓動で少し沈む）"""
    P1, P2 = ['Am', 'D', 'Am', 'G'], ['F', 'G', 'Am', 'E']
    prog = P1 + P1 + P1 + P2 + P1 + P2
    mel = [(32, 'E4', 2), (34, 'F#4', 1), (35, 'E4', 1), (36, 'D4', 2), (38, 'F#4', 2), (40, 'E4', 3), (43, 'C4', 1), (44, 'D4', 2), (46, 'B3', 2),
           (48, 'A4', 2), (50, 'C5', 1), (51, 'A4', 1), (52, 'B4', 2), (54, 'D5', 2), (56, 'C5', 2), (58, 'B4', 1), (59, 'A4', 1), (60, 'G#4', 3), (63, 'B4', 1),
           (80, 'A4', 2), (82, 'C5', 1), (83, 'A4', 1), (84, 'B4', 2), (86, 'G4', 2), (88, 'E4', 2), (90, 'A4', 2), (92, 'G#4', 3), (95, 'E4', 1)]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 8 else 2 if b < 16 else 3 if b < 20 else 4
        root = chord(cn, 2)[0]
        for beat in ((0, 2) if sec != 3 else (0,)):
            m.kick('kick', st + beat, p_heartbeat(0.8)); m.add('kick', st + beat + 0.28, p_heartbeat(0.45, True))
        m.add('orgd', st + 1.5, p_slit_drum(0.45 if sec != 3 else 0.3, root * 2, 1), pan=0.15)
        if sec in (2, 4): m.add('orgd', st + 3.5, p_slit_drum(0.3, root * 2, 0), pan=-0.15)
        if sec in (1, 2, 4): _beach_pat(m, st, root, (0, 1.0, 0.8, 0, 0.85)[sec])
        if sec in (0, 1, 3): m.add('org2', st, v_dust_viol(root * 2 if root * 2 < hz('A3') else root, 3.9 * m.beat, (0.6, 0.85, 0, 0.45)[sec]), pan=-0.2)
        if b % 4 == 3 and sec != 0: m.add('orgd', st + 3, p_shell_rattle(0.45), pan=rng.uniform(-0.5, 0.5))
        if b in (0, 16):   # ほら貝の呼び声（ラ→シ）。2回目は5度上（ミ→ファ♯）も
            m.add('org2', st, v_conch(hz('A3'), 3.0 * m.beat, 0.7), pan=0.25)
            m.add('org2', st + 4, v_conch(hz('A3'), 1.4 * m.beat, 0.6), pan=0.25); m.add('org2', st + 6, v_conch(hz('B3'), 2.4 * m.beat, 0.7), pan=0.25)
            if b == 16: m.add('org2', st, v_conch(hz('E4'), 3.0 * m.beat, 0.4), pan=-0.1); m.add('org2', st + 6, v_conch(hz('F#4'), 2.4 * m.beat, 0.4), pan=-0.1)
        if sec == 3:
            for q, nn in (((0, 'A4'), (2, 'E5')), ((0, 'F#4'), (2, 'C5')), ((0, 'B4'), (2, 'E5')), ((0, 'C5'), (2, 'B4')))[b - 16]: m.add('fx', st + q, p_core_crystal(hz(nn), 0.35), pan=rng.uniform(-0.6, 0.6))
        if b == 17: m.add('fx', st, p_quake(5.0, 0.45))

    def double(m, q, f, l):
        d = l * m.beat * 0.95
        m.add('org1', q, v_dust_viol(f, d, 0.65 if q < 48 else 0.55), pan=-0.1)
        if q >= 80: m.add('org1', q, v_conch(f / 2, d, 0.35), pan=0.2)
    cfg = dict(padwave='tri', padcut=1150, padatt=1.0, pad=0.55, leadwave='tri', lead=0.0, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], basswave='sq', bass=0.18, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.6, 4500), rev_level=1.6, double=double, org1=0.45, org2=0.5, orgd=0.45, pluck=0.45, kick=0.35, fx=0.4, crash_bars=(), duck_pad=0.3, duck_bass=0.3)
    cfg.update(p or {})
    return image(92, 4, prog, mel, cfg, extra)


# ━━━━━━━━━━ 0章のボス（見回り兵。0章ステージ3の3つ目の Wave。1章からは強化された雑魚として出る）の試作（2026-11-12 開発者：「ボスはすべての章で新しい作り方に変える」）━━━━━━━━━━
# 前は「目覚め」に重ねる音だった。新しい作り方のボスの決まり：目覚め（92・4拍子）から2秒で切り替わり、はっきり違うリズム。5度ずつ巡る和音（maj7・m7♭5）・ナポリの♭II・旋律を3つで重ねる・後半で1音上へ・章の外の金管と打楽器も使える。
# 0章はチュートリアルなので、ボスでも騒がしくしすぎない。封印を見守る村の見回り兵が、本当に目覚めた物に初めて出会う
def _c0_boss_layers(m, q, f, l, tones, k=1.0, horn=True):
    """旋律を3つで重ねる：砂の古弓（そのまま）・ほら貝（1オクターブ下）・ホルン（1オクターブ下、金管で格を上げる）"""
    import make_bgm as OB
    d = l * m.beat * 0.95
    m.add('org1', q, v_dust_viol(f, d, 0.6 * k), pan=-0.15)
    m.add('org1', q, v_conch(f / 2, d, 0.4 * k), pan=0.2)
    if horn: m.add('org1', q, OB.horns(f / 2, d, 0.3 * k), pan=0.05)


@song('sketch_ch0_boss_a')
def sketch_ch0_boss_a(p=None):
    """A 見回りの槍：イの短調→ロの短調・128・4拍子・16小節（30秒）。槍を構えた見回り兵の、慎重で規則正しい足取り。割れ太鼓が16分で刻み、ティンパニが1・3拍、流木の木琴が8分の音型。
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7（5度ずつ巡る）／ 9小節目から1音上（ロの短調）で i–♭VI–♭II（ナポリ）–V
    【旋律】古弓・ほら貝・ホルンの3つで。前半は A4–C5–E5 と上がって D5 で止まり、後半は1音上で B4–D5–F♯5"""
    import make_bgm as OB
    P = ['Am', 'Dm7', 'G7', 'Cmaj7', 'Fmaj7', 'Bm7b5', 'E7', 'E7']
    prog = P + ['Bm', 'G', 'C', 'F#7', 'Bm', 'Em7', 'C', 'F#7']
    m1 = [(0, 'A4', 1.5), (1.5, 'C5', 0.5), (2, 'E5', 2), (4, 'D5', 1), (5, 'C5', 1), (6, 'A4', 2), (8, 'G4', 1), (9, 'B4', 1), (10, 'D5', 2), (12, 'E5', 1.5), (13.5, 'D5', 0.5), (14, 'C5', 2),
          (16, 'C5', 1), (17, 'A4', 1), (18, 'F4', 2), (20, 'D#5', 1), (21, 'C5', 1), (22, 'A4', 2), (24, 'B4', 2), (26, 'G#4', 2), (28, 'B4', 2), (30, 'D5', 2)]
    m2 = [(32, 'B4', 1.5), (33.5, 'D5', 0.5), (34, 'F#5', 2), (36, 'E5', 1), (37, 'D5', 1), (38, 'B4', 2), (40, 'C5', 1), (41, 'E5', 1), (42, 'G5', 2), (44, 'F#5', 2), (46, 'A#4', 2),
          (48, 'B4', 1), (49, 'D5', 1), (50, 'F#5', 2), (52, 'E5', 1), (53, 'D5', 1), (54, 'G5', 2), (56, 'E5', 1), (57, 'C5', 1), (58, 'B4', 2), (60, 'A#4', 2), (62, 'C#5', 2)]
    mel = m1 + m2

    def extra(m, b, st, cf, cn):
        root = chord(cn, 2)[0]
        for i in range(16): m.add('orgd', st + i * 0.25, p_slit_drum(0.4 if i % 4 == 0 else 0.22 if i % 2 == 0 else 0.13, root * 2, (i // 2) % 2), pan=0.2 if i % 2 else -0.1)
        for q in (0, 2): m.add('orgd', st + q, OB.timpani(root, 0.5))
        for i, k in enumerate((1, 1.5, 2, 1.5, 1, 1.5, 2, 2.4)): m.add('pluck', st + i * 0.5, v_drift_marimba(root * k * 2, 0.7 if i % 4 == 0 else 0.5), pan=-0.25 if i % 2 else 0.25)
        if b % 4 == 3: m.add('orgd', st + 3, p_shell_rattle(0.5), pan=0.4)

    def double(m, q, f, l): _c0_boss_layers(m, q, f, l, chord(prog[int(q // 4)]))
    cfg = dict(padwave='saw', padcut=1200, pad=0.18, leadwave='tri', lead=0.0, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], basswave='sq', bass=0.24, kicks=[0, 2], kick=0.4,
               claps=[], hat_step=0, hat=0.0, rev=(2.4, 5000), rev_level=1.5, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.4, fx=0.4, crash_bars=(8,))
    cfg.update(p or {})
    return image(128, 4, prog, mel, cfg, extra)


@song('sketch_ch0_boss_b')
def sketch_ch0_boss_b(p=None):
    """B 封印の番人：ニの短調→ホの短調・3拍子・156・24小節（約28秒）。目覚め（4拍子）からはっきり変わる3拍子。言い伝えを守り続けた村の番人が、初めて剣を抜く。
    割れ太鼓とティンパニが「ドン・タ・タ」、流木の木琴が3拍の分散和音、低い弦が1拍目を支える。
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7（5度ずつ巡る）／ ♭II（ナポリ）–V ／ 13小節目から1音上（ホの短調）で同じ巡り
    【旋律】古弓・ほら貝・ホルンの3つで、付点2分の長い音と3拍の動きで"""
    import make_bgm as OB
    P = ['Dm', 'Gm7', 'C7', 'Fmaj7', 'Bbmaj7', 'Em7b5', 'A7', 'A7', 'Dm', 'Eb', 'A7', 'A7']
    def up2(c):
        i = 2 if len(c) > 1 and c[1] in '#b' else 1
        return _tpn(c[:i] + '4', 2)[:-1] + c[i:]
    prog = P + [up2(c) for c in P]
    rows = [[('A4', 2), ('D5', 1)], [('F5', 3)], [('E5', 2), ('C5', 1)], [('A4', 3)], [('D5', 2), ('F5', 1)], [('E5', 2), ('Bb4', 1)], [('C#5', 3)], [('E5', 3)],
            [('F5', 2), ('D5', 1)], [('Eb5', 2), ('G5', 1)], [('E5', 3)], [('C#5', 3)]]
    m1 = _bar3_mel(rows, 0)
    mel = m1 + [(36 + q, _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        root = chord(cn, 2)[0]
        m.add('orgd', st, OB.timpani(root, 0.55)); m.add('orgd', st, p_slit_drum(0.6, root * 2, 0))
        for q in (1, 2): m.add('orgd', st + q, p_slit_drum(0.35, root * 2, 1), pan=0.2)
        for i, k in enumerate((0, 1, 2, 1, 2, 1)): m.add('pluck', st + i * 0.5, v_drift_marimba(cf[k] * 2, 0.6 if i == 0 else 0.45), pan=-0.25 if i % 2 else 0.25)
        m.add('org2', st, OB.cello(root, 2.9 * m.beat, 0.3), pan=-0.1)

    def double(m, q, f, l): _c0_boss_layers(m, q, f, l, chord(prog[int(q // 3)]))
    cfg = dict(padwave='saw', padcut=1200, pad=0.18, leadwave='tri', lead=0.0, bass_pat=[(0, 2.8, 1)], basswave='sq', bass=0.22, kicks=[0], kick=0.4,
               claps=[], hat_step=0, hat=0.0, rev=(2.4, 5000), rev_level=1.5, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.4, fx=0.4, crash_bars=(12,))
    cfg.update(p or {})
    return image(156, 3, prog, mel, cfg, extra)


@song('sketch_ch0_boss_c')
def sketch_ch0_boss_c(p=None):
    """C 浜辺の対峙：ホの短調→嬰ヘの短調・112・4拍子・16小節（約34秒）。重く半分の速さに感じるリズム：封印の大太鼓が1拍目と3拍半、割れ太鼓の3・3・2（8分）のずれた刻み。
    トレモロの弦が和音を、ほら貝と金管が太く。見回り兵と、目覚めた物が干上がった浜辺で向き合う緊張。
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7（5度ずつ巡る）／ 9小節目から1音上（嬰ヘの短調）で i–♭II（ナポリ）–iv–V
    【旋律】古弓・ほら貝・ホルンの3つで、ゆっくり大きく（2分音符が中心）"""
    import make_bgm as OB
    P = ['Em', 'Am7', 'D7', 'Gmaj7', 'Cmaj7', 'F#m7b5', 'B7', 'B7']
    prog = P + ['F#m', 'G', 'Bm', 'C#7', 'F#m', 'G', 'Bm7', 'C#7']
    mel = [(0, 'B4', 2), (2, 'E5', 2), (4, 'G5', 2), (6, 'F#5', 1), (7, 'E5', 1), (8, 'D5', 2), (10, 'F#5', 2), (12, 'B4', 3), (15, 'D5', 1),
           (16, 'E5', 2), (18, 'G5', 2), (20, 'C5', 2), (22, 'E5', 2), (24, 'D#5', 3), (27, 'F#5', 1), (28, 'B4', 4),
           (32, 'C#5', 2), (34, 'F#5', 2), (36, 'G5', 2), (38, 'F#5', 1), (39, 'D5', 1), (40, 'D5', 2), (42, 'F#5', 2), (44, 'E#5', 3), (47, 'G#5', 1),
           (48, 'A5', 2), (50, 'G5', 2), (52, 'F#5', 2), (54, 'D5', 2), (56, 'C#5', 3), (59, 'E#5', 1), (60, 'C#5', 4)]

    def extra(m, b, st, cf, cn):
        root = chord(cn, 2)[0]
        for q in (0, 3.5): m.kick('orgd', st + q, p_seal_drum(0.55))
        for q in (0, 1.5, 3): m.add('orgd', st + q, p_slit_drum(0.5, root * 2, 0), pan=-0.15)
        for q in (2, 2.5): m.add('orgd', st + q, p_slit_drum(0.3, root * 2, 1), pan=0.2)
        for j, f in enumerate(cf[:3]): m.add('org2', st, OB.tremolo(f * 2, 3.95 * m.beat, 0.07), pan=(-0.4, 0.0, 0.4)[j])
        if b % 2 == 0: m.add('org2', st, OB.trombone(root, 7.6 * m.beat, 0.25), pan=-0.2)

    def double(m, q, f, l): _c0_boss_layers(m, q, f, l, chord(prog[int(q // 4)]))
    cfg = dict(padwave='saw', padcut=1100, pad=0.18, leadwave='tri', lead=0.0, bass_pat=[(0, 1.4, 1), (1.5, 1.4, 1), (3, 0.9, 1)], basswave='sq', bass=0.26, kicks=[],
               claps=[], hat_step=0, hat=0.0, rev=(2.6, 5000), rev_level=1.5, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.4, fx=0.4, crash_bars=(8,))
    cfg.update(p or {})
    return image(112, 4, prog, mel, cfg, extra)


def _up2(c):
    """和音の名前を1音（全音）上へ（'Bbmaj7' → 'Cmaj7'）"""
    i = 2 if len(c) > 1 and c[1] in '#b' else 1
    return _tpn(c[:i] + '4', 2)[:-1] + c[i:]


C0B_THEME = [[('A4', 2), ('D5', 1)], [('F5', 3)], [('E5', 2), ('C5', 1)], [('A4', 3)], [('D5', 2), ('F5', 1)], [('E5', 2), ('Bb4', 1)], [('C#5', 3)], [('E5', 3)],
             [('F5', 2), ('D5', 1)], [('Eb5', 2), ('G5', 1)], [('E5', 3)], [('C#5', 3)]]
C0B_VOW = [[('D5', 3)], [('Bb4', 2), ('D5', 1)], [('G4', 3)], [('A4', 2), ('C#5', 1)], [('F5', 3)], [('Eb5', 2), ('D5', 1)], [('C#5', 3)], [('E5', 3)]]


@song('bgm_boss_ch0_s3')
def bgm_boss_ch0_s3(p=None):
    """封印の番人（0章ステージ3のボス「見回り兵」。1章からは強化された雑魚として出る）：ニの短調→ホの短調・3拍子・156・48小節（約55秒）。試作B から仕上げた（2026-11-12）。
    目覚め（92・4拍子）から2秒で切り替わり、3拍子ではっきり変わる。言い伝えを守り続けた村の番人が、本当に目覚めた物に初めて出会い、剣を抜く。チュートリアルのボスなので騒がしくしすぎない
    【進行と感情】
      構え 1〜4      i–i–♭VI–V7：ティンパニと割れ太鼓、ほら貝の和音
      番人 5〜16     i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–V7（5度ずつ巡る）／ i–♭II（ナポリ）–V7–V7：旋律を古弓・ほら貝・ホルンの3つで
      誓い 17〜24    ♭VImaj7–iv7–ii°7–V7 ／ i–♭II–V7–V7：太鼓が軽くなり、長い音の誓いの旋律（言い伝えを守る誓い）
      番人 25〜36    1音上（ホの短調）で同じ巡り
      誓い 37〜44    1音上で、低い金管の和音も加わり一番強く
      戻り 45〜48    i–♭VI（ハ）–（ニの短調の）♭VImaj7–V7：ホの短調からニの短調の V へ滑って頭へ
    【音色】0章の楽器：流木の割れ太鼓・流木の木琴（3拍の分散和音）・ほら貝・砂の古弓。章の外：ティンパニ・ホルン・チェロ・トロンボーン（ボスの格）"""
    import make_bgm as OB
    P = ['Dm', 'Gm7', 'C7', 'Fmaj7', 'Bbmaj7', 'Em7b5', 'A7', 'A7', 'Dm', 'Eb', 'A7', 'A7']
    S = ['Bbmaj7', 'Gm7', 'Em7b5', 'A7', 'Dm', 'Eb', 'A7', 'A7']
    prog = ['Dm', 'Dm', 'Bb', 'A7'] + P + S + [_up2(c) for c in P] + [_up2(c) for c in S] + ['Em', 'C', 'Bbmaj7', 'A7']
    up = lambda rows: [[(_tpn(nn, 2), l) for nn, l in r] for r in rows]
    end = [[('E5', 2), ('G5', 1)], [('E5', 3)], [('D5', 2), ('F5', 1)], [('C#5', 3)]]
    mel = _bar3_mel(C0B_THEME, 4) + _bar3_mel(C0B_VOW, 16) + _bar3_mel(up(C0B_THEME), 24) + _bar3_mel(up(C0B_VOW), 36) + _bar3_mel(end, 44)

    def sec_of(b): return 0 if b < 4 else 1 if b < 16 else 2 if b < 24 else 1 if b < 36 else 3 if b < 44 else 4

    def extra(m, b, st, cf, cn):
        sec = sec_of(b); root = chord(cn, 2)[0]
        m.add('orgd', st, OB.timpani(root, 0.55 if sec != 2 else 0.4))
        m.add('orgd', st, p_slit_drum(0.6 if sec != 2 else 0.4, root * 2, 0))
        if sec != 2:
            for q in (1, 2): m.add('orgd', st + q, p_slit_drum(0.35, root * 2, 1), pan=0.2)
        else: m.add('orgd', st + 2, p_slit_drum(0.3, root * 2, 1), pan=0.2)
        if sec == 0 and b >= 2:
            for q in (1, 2): m.add('orgd', st + q, OB.timpani(root, 0.3 + 0.1 * q))
        for i, k in enumerate((0, 1, 2, 1, 2, 1)): m.add('pluck', st + i * 0.5, v_drift_marimba(cf[k] * 2, 0.6 if i == 0 else 0.45), pan=-0.25 if i % 2 else 0.25)
        m.add('org2', st, OB.cello(root, 2.9 * m.beat, 0.3), pan=-0.1)
        if sec == 0:
            for j, f in enumerate(cf[:3]): m.add('org2', st, v_conch(f if f < hz('C4') else f / 2, 2.9 * m.beat, 0.7), pan=(-0.3, 0.0, 0.3)[j])
            _brass_chord(m, st, chord(cn, 2), 2.9 * m.beat, 0.3)
        if sec in (3, 4) and b % 2 == 0: _brass_chord(m, st, chord(cn, 2), 5.8 * m.beat, 0.3)

    def double(m, q, f, l):
        sec = sec_of(int(q // 3))
        _c0_boss_layers(m, q, f, l, chord(prog[int(q // 3)]), {2: 1.15, 3: 1.1, 4: 1.1}.get(sec, 1.0))
    cfg = dict(padwave='saw', padcut=1200, pad=0.18, leadwave='tri', lead=0.0, bass_pat=[(0, 2.8, 1)], basswave='sq', bass=0.22, kicks=[0], kick=0.4,
               claps=[], hat_step=0, hat=0.0, rev=(2.4, 5000), rev_level=1.5, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.4, fx=0.4, crash_bars=(4, 24))
    cfg.update(p or {})
    return image(156, 3, prog, mel, cfg, extra)


def _level_sections(m, x, bars, beats=4, ramp=1.0, limit=7.0):
    """区切りごとの大きさを揃える（フェーダーを区切りごとに動かすのと同じ）。bars＝区切りの頭の小節。
    スマホで聞こえる帯（300〜3000Hz）の平均を測り、全体の平均へ寄せる（最大 ±limit dB）。つなぎ目は ramp 秒でなめらかに、ループの終わりは頭の大きさへ戻す"""
    n = len(x); bl = beats * m.beat
    starts = [int(b * bl * SR) for b in bars] + [n]
    mid = bp(x.mean(1), 300, 3000, 2)
    lv = [10 * np.log10(np.mean(mid[a:b] ** 2) + 1e-12) for a, b in zip(starts[:-1], starts[1:])]
    tgt = float(np.mean(lv))
    gs = [10 ** (np.clip(tgt - l, -limit, limit) / 20) for l in lv]
    g = np.empty(n)
    for (a, b), v in zip(zip(starts[:-1], starts[1:]), gs): g[a:b] = v
    r = int(ramp * SR)
    for i, a in enumerate(starts[1:-1], 1):   # 区切りのつなぎ目：前の区切りの終わり ramp 秒で次の大きさへ
        lo = max(starts[i - 1], a - r); g[lo:a] = np.linspace(gs[i - 1], gs[i], a - lo)
    lo = max(starts[-2], n - r); g[lo:] = np.linspace(gs[-1], gs[0], n - lo)   # ループの終わりは頭の大きさへ
    return x * g[:, None]


# ━━━━━━━━━━ 1章を新しい作り方で作り直す（2026-11-12 開発者：「新しい方向性と楽器を合わせて作り直し、ある程度の雰囲気は残して。前の作りだと曲同士が似ている箇所が多いので、似すぎていたら伝えて作り直す」）━━━━━━━━━━
# 1章：0章と同じ「地図のない大陸」。封印を見守るために作られた小さな村（言い伝えはおとぎ話になり、見回りと霊魂祭だけが風習として残る）。主人公が初めて外の世界へ出る。
# 前の曲で似ていた所：砂浜と荒れた森（ラのドリア・96・竪琴と笛と手太鼓・同じ和音の進み）、森とねぐら（ラのフリギア・同じ根音の並び・同じはじく弦の音型・同じ旋律）。全部ラ中心で、0章の前の曲とも同じ音型。
# 作り直し：雰囲気（旋律・場面）は残し、調・拍子・速さ・楽器の組み合わせを曲ごとに分ける
#   砂浜「海辺から森へ」 ホのドリア・12/8（付点4分＝76）・竪琴と葦笛と寄せる波
#   荒れた森「獣の気配」 ニの短調・100・4拍子・忍び足（竪琴をミュートしてはじく）と影の旋律、葉ずれ
#   村「村の見回り」     イのドリア・108・4拍子（村の旋律は11・12章でも使うので調はそのまま）・枠太鼓の歩み・村のフィドル・霊魂祭の鈴
#   森「獣たちの森」     トのフリギア・112・3＋3＋2 の部族の刻み・皮の大太鼓・見回りの角笛
#   ねぐら「獣のねぐら」 嬰ヘのフリギア・120・半分の速さに感じる重さ（1拍目と3拍半）・ぶつかるフィドルの刻み・獣のうなり
# 1章の楽器（新しく作った。ほかの章では使わない）：村のフィドル・葦笛・竪琴・枠太鼓・皮の大太鼓・霊魂祭の鈴・見回りの角笛・寄せる波・葉ずれ・枝の音・遠い獣の声・獣のうなり
def v_folk_fiddle(f, dur, vel=1.0):
    """村のフィドル：村の祭りで弾き継がれてきた弓の弦。木の胴が鳴り、少し荒く素朴。ゆっくり揺れる（前の曲の独奏の弦を受け継ぐ）"""
    n = int((dur + 0.4) * SR); t = np.arange(n) / SR
    vib = 1 + 0.006 * np.sin(2 * np.pi * 5.6 * t) * np.clip((t - 0.2) / 0.4, 0, 1)
    x = saw(f * vib, n) * 0.8 + square(f * vib * 1.001, n, 0.4) * 0.15
    y = bp(x, 280, 2600) * 0.9 + lowpass(x, 600, 0.7) * 0.3
    y = lowpass(y, 2800, 0.7) + bp(noise(n), 1500, 3500) * 0.04 * np.exp(-t / 0.08)   # 弓が弦をとらえる音
    y = tame(y, 6)
    return y / (np.abs(y).max() + 1e-9) * adsr(n, 0.06, 0.3, 0.85, 0.25, dur) * vel


def v_reed_pipe(f, dur, vel=1.0):
    """葦笛：村の羊飼いが吹く葦の笛。奇数の倍音が多い、木のような温かい音（前の曲の笛を受け継ぐ。C6 まで）"""
    while f > hz('C6'): f /= 2
    n = int((dur + 0.4) * SR); t = np.arange(n) / SR
    vib = 1 + 0.004 * np.sin(2 * np.pi * 5.0 * t) * np.clip((t - 0.25) / 0.4, 0, 1)
    ph = 2 * np.pi * np.cumsum(f * vib) / SR
    x = np.sin(ph) + 0.45 * np.sin(3 * ph) + 0.2 * np.sin(5 * ph) + 0.08 * np.sin(7 * ph)
    breath = bp(noise(n), f, min(f * 4, 4000)) * (0.12 * np.exp(-t / 0.1) + 0.05)
    y = tame(lowpass(x + breath, 2400, 0.7), 7)
    return y / (np.abs(y).max() + 1e-9) * adsr(n, 0.05, 0.2, 0.9, 0.2, dur) * vel


def p_lyre(f, vel=1.0, dur=1.8, mute=False):
    """竪琴：村の小さな竪琴（ライアー）。はじいた瞬間だけ明るく、木の胴でまるく響く。mute＝手で弦を押さえた短い「ポツ」（忍び足）"""
    while f > hz('A5'): f /= 2
    n = int((0.5 if mute else dur) * SR); t = np.arange(n) / SR
    x = tri(f, n) * 0.7 + saw(f * 1.001, n) * 0.3
    y = lowpass(x, (500 if mute else 700) + 2600 * np.exp(-t / 0.04), 0.8) * np.exp(-t / (0.12 if mute else 0.55))
    y += np.sin(2 * np.pi * 2 * f * t) * np.exp(-t / 0.3) * 0.15
    y = tame(y, 7)
    y[:48] *= np.linspace(0, 1, 48)
    return y / (np.abs(y).max() + 1e-9) * vel


def p_frame_drum(vel=1.0, low=True):
    """枠太鼓：木の枠に皮を張った、手で叩く浅い太鼓。low＝真ん中の「ドン」・False＝縁を指で「タッ」（前の曲の手太鼓を受け継ぐ）"""
    if low:
        n = int(0.5 * SR); t = np.arange(n) / SR
        x = np.sin(2 * np.pi * np.cumsum(78 * (1 + 0.3 * np.exp(-t / 0.015))) / SR) * np.exp(-t / 0.22)
        x += bp(noise(n), 300, 1500) * np.exp(-t / 0.02) * 0.3
    else:
        n = int(0.25 * SR); t = np.arange(n) / SR
        x = bp(noise(n), 600, 2500) * np.exp(-t / 0.02) * 0.6 + np.sin(2 * np.pi * 240 * t) * np.exp(-t / 0.04) * 0.5
    x = tame(lowpass(x, 3000, 0.7), 6)
    x[:32] *= np.linspace(0, 1, 32)
    return x / (np.abs(x).max() + 1e-9) * vel


def p_hide_drum(vel=1.0):
    """皮の大太鼓：森の奥の部族が獣の皮を張った大きな太鼓。低く重い"""
    n = int(1.2 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * np.cumsum(55 * (1 + 0.5 * np.exp(-t / 0.03))) / SR) * np.exp(-t / 0.42)
    x += np.sin(2 * np.pi * 110 * t) * np.exp(-t / 0.1) * 0.25 + lowpass(noise(n), 500, 0.7) * np.exp(-t / 0.03) * 0.3
    return hp(np.tanh(x * 1.2), 30, 2) * vel


def p_spirit_bell(f, vel=1.0, dur=3.0):
    """霊魂祭の鈴：村の祭りで鳴らす、手に持つやわらかい鈴。高い音は浮くので E5 まで"""
    while f > hz('E5'): f /= 2
    n = int(dur * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * f * t) * np.exp(-t / (dur * 0.3))
    x += np.sin(2 * np.pi * f * 2.0 * t) * np.exp(-t / (dur * 0.12)) * 0.3 + np.sin(2 * np.pi * f * 2.42 * t) * np.exp(-t / (dur * 0.06)) * 0.08
    x += bp(noise(n), 800, 2000) * np.exp(-t / 0.006) * 0.1
    x = tame(lowpass(x, 2400, 0.7), 10)
    x[:128] *= np.linspace(0, 1, 128)
    return x / (np.abs(x).max() + 1e-9) * vel


def v_patrol_horn(f, dur, vel=1.0):
    """見回りの角笛：村の見回りが吹く牛の角の笛。少し鼻にかかった、荒い呼び声（A2〜E4 に収める）"""
    while f > hz('E4'): f /= 2
    while f < hz('A2'): f *= 2
    n = int((dur + 0.5) * SR); t = np.arange(n) / SR
    g = f * (1 - 0.02 * np.exp(-t / 0.07)) * (1 + 0.003 * np.sin(2 * np.pi * 4.4 * t))
    x = saw(g, n) * 0.7 + square(g, n, 0.35) * 0.3
    env = adsr(n, 0.08, 0.4, 0.85, 0.4, dur)
    y = lowpass(x, 400 + 1200 * env, 0.9) * env + bp(x, 500, 1200) * env * 0.25
    y += bp(noise(n), 400, 1500) * env * 0.04
    y = tame(y, 8)
    return y / (np.abs(y).max() + 1e-9) * vel


def _edge(n, t, dur, e=3.0):
    return np.clip(t / e, 0, 1) * np.clip((dur - t) / e, 0, 1)


def p_sea_waves(dur, vel=1.0, period=8.0):
    """寄せる波：1章の砂浜の、ゆっくり寄せて引く波（0章は海が干上がっているので使わない）。始めと終わりを3秒でぼかし、ループで重ねても切れ目が出ない"""
    n = int(dur * SR); t = np.arange(n) / SR
    sw = (0.5 + 0.5 * np.sin(2 * np.pi * t / period + rng.uniform(0, 6.3))) ** 2
    x = lowpass(noise(n), 400 + 1000 * sw, 0.8) * (0.25 + sw) + bp(noise(n), 1000, 2500) * sw * 0.15
    x = tame(x, 10) * _edge(n, t, dur)
    return x / (np.abs(x).max() + 1e-9) * vel


def p_leaves(dur, vel=1.0):
    """葉ずれ：風で森の葉がざわめく。ときどき強く吹く"""
    n = int(dur * SR); t = np.arange(n) / SR
    gust = 0.4 + 0.6 * np.clip(lp(noise(n), 0.4, 2) * 40 + 0.5, 0, 1)
    x = bp(noise(n), 700, 2400) * gust * (1 + 0.3 * lp(noise(n), 12, 2) * 20)
    x = tame(lowpass(x, 2600, 0.7), 10) * _edge(n, t, dur)
    return x / (np.abs(x).max() + 1e-9) * vel


def p_twig(vel=1.0):
    """枝の音：何かが枝を踏んで、パキッと折れる"""
    n = int(0.2 * SR); t = np.arange(n) / SR
    x = bp(noise(n), 900, 2600) * np.exp(-t / 0.008)
    k = int(0.03 * SR); x[k:] += bp(noise(n - k), 700, 2000) * np.exp(-t[:n - k] / 0.012) * 0.6
    return tame(lowpass(x, 2800, 0.7), 8) / (np.abs(x).max() + 1e-9) * vel


def p_beast_howl(vel=1.0):
    """遠い獣の声：森の奥で獣が鳴く。上がって下がる、遠くこもった声"""
    n = int(1.3 * SR); t = np.arange(n) / SR
    f = 300 + 120 * np.sin(np.pi * np.clip(t / 1.0, 0, 1)) - 40 * t
    ph = 2 * np.pi * np.cumsum(f) / SR
    x = (np.sin(ph) + 0.4 * np.sin(2 * ph) + 0.15 * np.sin(3 * ph)) * np.sin(np.pi * np.clip(t / 1.2, 0, 1)) ** 1.5
    x = lowpass(x + bp(noise(n), 400, 1200) * 0.08, 1400, 0.7)
    return tame(x, 8) / (np.abs(x).max() + 1e-9) * vel


def p_growl(dur=1.4, vel=1.0):
    """獣のうなり：ねぐらの暗がりで、低く喉を鳴らす"""
    n = int(dur * SR); t = np.arange(n) / SR
    rough = 0.5 + 0.5 * np.abs(np.sin(2 * np.pi * 23 * t))
    x = bp(noise(n), 80, 420) * rough + np.sin(2 * np.pi * 62 * t) * 0.3 * rough
    x = lowpass(x, 600, 0.7) * np.sin(np.pi * t / dur) ** 1.2
    return x / (np.abs(x).max() + 1e-9) * vel


def _tp(mel, s):
    return [(q, _tpn(nn, s), l) for q, nn, l in mel]


def _tpc(c, s):
    i = 2 if len(c) > 1 and c[1] in '#b' else 1
    return _tpn(c[:i] + '4', s)[:-1] + c[i:]


def _to128(mel):
    """4拍子の旋律を 12/8（1小節＝付点4分×4＝8分×12）へ：1拍→付点4分、半拍のずれは8分2つ目へ（揺れる波のように）"""
    def c(q):
        i = int(q); return i * 3 + (2 if q - i > 1e-6 else 0)
    return [(c(q), nn, c(q + l) - c(q)) for q, nn, l in mel]


C1_SHORE_MEL = [(0, 'E5', 1), (1, 'D5', .5), (1.5, 'C5', .5), (2, 'A4', 2), (4, 'F#5', 1), (5, 'E5', 1), (6, 'D5', 2),
                (8, 'C5', 1), (9, 'D5', 1), (10, 'E5', 2), (12, 'D5', 1.5), (13.5, 'B4', .5), (14, 'G4', 2),
                (16, 'A4', 1), (17, 'C5', 1), (18, 'F5', 2), (20, 'E5', 1), (21, 'D5', 1), (22, 'B4', 2), (24, 'C5', 1), (25, 'B4', 1), (26, 'A4', 2), (28, 'A4', 4)]   # 前の「海辺から森へ」
C1_SHORE_B = [(0, 'A4', 2), (2, 'C5', 1), (3, 'A4', 1), (4, 'B4', 2), (6, 'D5', 2), (8, 'B4', 1), (9, 'G4', 1), (10, 'E4', 2), (12, 'A4', 4),
              (16, 'F4', 1), (17, 'A4', 1), (18, 'D5', 2), (20, 'B4', 1), (21, 'G4', 1), (22, 'E4', 2), (24, 'A4', 2), (26, 'C5', 2), (28, 'B4', 2), (30, 'G#4', 2)]
C1_SHORE_ANS = [(2, 'C4', 2), (6, 'B3', 2), (10, 'C4', 2), (14, 'D4', 2), (18, 'A3', 2), (22, 'G3', 2), (26, 'E4', 2), (30, 'C4', 2)]


@song('bgm_battle_ch1_s1')
def bgm_battle_ch1_s1(p=None):
    """海辺から森へ（1章ステージ1・砂浜）：ホのドリア・12/8（8分＝228、付点4分＝76）・20小節（約63秒）。前の曲（make_bgm.py・ラのドリア・96・4拍子）の旋律を、ホへ移して 12/8 の寄せては返す揺れに。
    【感情】封印を出た主人公が、初めて本物の海と外の世界を見る。広くて静かな、少し寂しい始まり。明るくはしない
    【進行と感情】
      前奏 1〜4  i–IV–i–♭VII：寄せる波と竪琴の分散和音（ドリアの IV＝A の長和音が、海の広さの光）
      海辺 5〜12 i–IV–i–♭VII–♭VI–♭VII–i–i：葦笛が前の曲の旋律を。後半はフィドルが低く答える
      森へ 13〜20 ♭VI–♭VII–v–i–iv–v–♭VI–V：和音が陰り、葦笛が低く歌う。霊魂祭の鈴が遠くに。V（B）から頭へ
    【音色】1章の楽器：竪琴・葦笛・村のフィドル・枠太鼓・霊魂祭の鈴・寄せる波。シンセ：三角波のパッド・丸めた低音
    【空間】広い海辺の 2.8秒の響き。ディレイは付点4分"""
    A = [_tpc(c, -5) for c in ['Am', 'D', 'Am', 'G', 'F', 'G', 'Am', 'Am']]
    B = [_tpc(c, -5) for c in ['F', 'G', 'Em', 'Am', 'Dm', 'Em', 'F', 'E']]
    prog = A[:4] + A + B
    mel = [(48 + q, nn, l) for q, nn, l in _to128(_tp(C1_SHORE_MEL, -5))] + [(144 + q, nn, l) for q, nn, l in _to128(_tp(C1_SHORE_B, -5))]
    ans = [(96 + q, nn, l) for q, nn, l in _to128(_tp(C1_SHORE_ANS, -5))]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2
        for i, k in enumerate((0, 1, 2, 1, 2, 1, 0, 1, 2, 1, 2, 1)): m.add('org2', st + i, p_lyre(cf[k] * (2 if i % 6 in (2, 4) else 1), (0.6 if i % 3 == 0 else 0.42) * (1.35 if sec == 0 else 1)), pan=-0.35 if i % 2 else 0.35)
        for q, v, low in ((0, 0.5, True), (6, 0.35, True), (3, 0.22, False), (9, 0.22, False), (11, 0.16, False)): m.add('orgd', st + q, p_frame_drum(v * (0.8 if sec == 2 else 1), low), pan=0.0 if low else 0.25)
        if sec == 2 and b % 4 == 1: m.add('org2', st + 3, p_spirit_bell(cf[0] * 4, 0.35), pan=rng.uniform(-0.6, 0.6))
        if b == 0:
            L = len(prog) * 12 * m.beat + 3
            m.add('fx', 0, p_sea_waves(L, 0.8, 7.6), pan=-0.5); m.add('fx', 0, p_sea_waves(L, 0.7, 9.1), pan=0.5)
            for q, nn, l in ans: m.add('org1', q, v_folk_fiddle(hz(nn), l * m.beat * 0.95, 0.5), pan=-0.2)

    def double(m, q, f, l):
        m.add('org1', q, v_reed_pipe(f, l * m.beat * 0.92, 0.65 if q < 144 else 0.6), pan=0.15)
        if q >= 144: m.add('org1', q, v_folk_fiddle(f / 2, l * m.beat * 0.95, 0.3), pan=-0.2)
    cfg = dict(padwave='tri', padcut=1200, padatt=1.0, pad=0.45, leadwave='tri', lead=0.0, bass_pat=[(0, 11.5, 1)], basswave='sq', bass=0.18, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.8, 5000), rev_level=1.6, dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.45, fx=0.35, crash_bars=())
    cfg.update(p or {})
    m, x = image(228, 12, prog, mel, cfg, extra)
    return m, _level_sections(m, x, [0, 4, 12], 12)


C1_BEAST_MEL = [(0, 'E5', 2), (2, 'D5', 1), (3, 'C5', 1), (4, 'B4', 3), (7, 'A4', 1), (8, 'C5', 2), (10, 'B4', 1), (11, 'G4', 1), (12, 'E4', 4),
                (16, 'E5', 2), (18, 'D5', 1), (19, 'C5', 1), (20, 'D5', 2), (22, 'B4', 2), (24, 'C5', 2), (26, 'A4', 2), (28, 'G#4', 4)]   # 前の「獣の気配」
C1_BEAST_SHADOW = [(0, 'A3', 4), (4, 'G3', 4), (8, 'F3', 4), (12, 'E3', 4), (16, 'A3', 4), (20, 'B3', 4), (24, 'C4', 4), (28, 'B3', 4)]
C1_BEAST_LOW = [(0, 'D4', 2), (2, 'F4', 2), (4, 'E4', 2), (6, 'C4', 2), (8, 'D4', 2), (10, 'A4', 2), (12, 'G#4', 4),
                (16, 'A4', 2), (18, 'G4', 1), (19, 'F4', 1), (20, 'E4', 2), (22, 'G4', 2), (24, 'F4', 2), (26, 'D4', 2), (28, 'E4', 4)]


@song('bgm_battle_ch1_wild')
def bgm_battle_ch1_wild(p=None):
    """獣の気配（1章ステージ2・3・荒れた森・けもの道）：ニの短調・100・4拍子・24小節（約58秒）。前の曲（ラのドリア・96）の旋律をニへ移した。砂浜の曲（12/8・竪琴の分散和音）と分けるため、
    拍子は4拍子、竪琴は手で押さえた短い「ポツ」の忍び足だけにし、波の代わりに葉ずれと枝の音、遠くの獣の声。
    【感情】荒れた森で、見えない獣にじっと見られている。息をひそめて進む
    【進行と感情】
      気配 1〜4    i–♭VII–♭VI–V：忍び足と、フィドルの影の旋律（下がっていく）
      けもの道 5〜12 i–♭VII–♭VI–v ／ i–♭VII–♭VI–V：葦笛が前の曲の旋律、フィドルの影が下で
      緊張 13〜20  iv–i–iv–v–♭VI–♭III–iv–V：忍び足が増え、フィドルが低く旋律を。枝が折れ、獣の声が近づく
      戻り 21〜24  i–♭VII–♭VI–V：旋律の前半で頭へ
    【音色】1章の楽器：竪琴（押さえてはじく）・葦笛・村のフィドル・枠太鼓・葉ずれ・枝の音・遠い獣の声。シンセ：暗いノコギリ波のパッド（ごく薄く）・低音"""
    BA = [_tpc(c, -7) for c in ['Am', 'G', 'F', 'Em', 'Am', 'G', 'F', 'E']]
    BC = [_tpc(c, -7) for c in ['Dm', 'Am', 'Dm', 'Em', 'F', 'C', 'Dm', 'E']]
    prog = BA[4:] + BA + BC + BA[4:]
    mel = [(16 + q, nn, l) for q, nn, l in _tp(C1_BEAST_MEL, -7)] + [(80 + q, nn, l) for q, nn, l in _tp(C1_BEAST_MEL, -7) if q < 16]
    low = [(48 + q, nn, l) for q, nn, l in _tp(C1_BEAST_LOW, -7)]
    shadow = [(q, nn, l) for q, nn, l in _tp(C1_BEAST_SHADOW, -7) if q < 16] + [(16 + q, nn, l) for q, nn, l in _tp(C1_BEAST_SHADOW, -7)]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2 if b < 20 else 3
        root = chord(cn, 3)[0]
        steps = ((0, 1), (1.5, 1), (2, 1.5), (3.5, 1)) + (((0.75, 1), (2.75, 1.5)) if sec == 2 else ())
        for q, k in steps: m.add('pluck', st + q, p_lyre(root * k, 0.6, mute=True), pan=-0.2 if q % 1 else 0.15)
        for q, v, lo in ((0, 0.4, True), (2.5, 0.3, True), (3, 0.18, False)): m.add('orgd', st + q, p_frame_drum(v * (1.3 if sec == 0 else 1), lo), pan=0.0 if lo else 0.3)
        if b == 0:
            L = len(prog) * 4 * m.beat + 3
            m.add('fx', 0, p_leaves(L, 0.6), pan=-0.45); m.add('fx', 0, p_leaves(L, 0.5), pan=0.45)
            for q, nn, l in shadow: m.add('org2', q, v_folk_fiddle(hz(nn), l * m.beat * 0.95, 0.45 if q < 16 else 0.3), pan=-0.25)
            for q, nn, l in low: m.add('org1', q, v_folk_fiddle(hz(nn), l * m.beat * 0.95, 0.6), pan=0.05)
            for q, v, pn in ((6.5, 0.4, 0.6), (22.7, 0.35, -0.5), (50.3, 0.5, 0.5), (57.8, 0.45, -0.6), (69.2, 0.5, 0.4), (90.5, 0.35, -0.4)): m.add('fx', q, p_twig(v), pan=pn)
            for q, v, pn in ((13, 0.25, -0.7), (54, 0.35, 0.6), (66, 0.4, -0.4)): m.add('fx', q, p_beast_howl(v), pan=pn)

    def double(m, q, f, l): m.add('org1', q, v_reed_pipe(f, l * m.beat * 0.92, 0.6), pan=0.2)
    cfg = dict(padwave='saw', padcut=800, pad=0.12, leadwave='tri', lead=0.0, bass_pat=[(0, 3.8, 1)], basswave='sq', bass=0.18, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.4, 4500), rev_level=1.6, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.45, fx=0.35, crash_bars=())
    cfg.update(p or {})
    m, x = image(100, 4, prog, mel, cfg, extra)
    return m, _level_sections(m, x, [0, 4, 12, 20])


C1_VILLAGE_LOW = [(0, 'A3', 1.5), (1.5, 'G3', .5), (2, 'F3', 1), (3, 'A3', 1), (4, 'B3', 1.5), (5.5, 'A3', .5), (6, 'G3', 2),
                  (8, 'C4', 1), (9, 'B3', .5), (9.5, 'A3', .5), (10, 'E4', 2), (12, 'D4', 1), (13, 'C4', 1), (14, 'B3', 2),
                  (16, 'A3', 1), (17, 'C4', 1), (18, 'F4', 1), (19, 'E4', 1), (20, 'D4', 1), (21, 'B3', 1), (22, 'G3', 2),
                  (24, 'G#3', 1), (25, 'B3', 1), (26, 'E4', 2), (28, 'D4', 1), (29, 'B3', 1), (30, 'G#3', 2)]   # 前の「村の見回り」の陰る所の低い旋律


@song('bgm_battle_ch1')
def bgm_battle_ch1(p=None):
    """村の見回り（1章の基本の曲・ステージ4〜8 村）：イのドリア・108・4拍子・28小節（約62秒）。村の旋律（CH1_VILLAGE_MEL。11章の「記憶と今」と12章の勇者の子孫でも使う）はそのまま。
    前の曲の手太鼓の民謡のリズム（跳ねる）は、全部の章をシリアスにする決まりに合わせて、枠太鼓の落ち着いた見回りの歩みにした。
    【感情】封印を見守るために作られた村。言い伝えはおとぎ話になり、見回りと霊魂祭だけが風習として残る。素朴で、どこか物悲しい
    【進行と感情】
      見回り 1〜4  i–♭VII–i–V：見回りの角笛の呼び声と、枠太鼓の歩み、竪琴
      村 5〜12     i–♭VII–i–IV–i–♭VII–v–i：村のフィドルが村の旋律（ドリアの IV＝D の長和音と F♯ が村の素朴な光）
      村 13〜20    同じ進行：葦笛が旋律、フィドルが1オクターブ下で重なる
      霊魂祭 21〜28 ♭VI–♭VII–i–v–♭VI–♭VII–V–V：太鼓が減り、フィドルが低い旋律を、霊魂祭の鈴がやわらかく。V（E）から頭へ
    【音色】1章の楽器：村のフィドル・葦笛・竪琴・枠太鼓・見回りの角笛・霊魂祭の鈴。シンセ：三角波のパッド・丸めた低音"""
    VA = ['Am', 'G', 'Am', 'D', 'Am', 'G', 'Em', 'Am']
    VB = ['F', 'G', 'Am', 'Em', 'F', 'G', 'E', 'E']
    prog = ['Am', 'G', 'Am', 'E'] + VA + VA + VB
    mel = [(16 + q, nn, l) for q, nn, l in CH1_VILLAGE_MEL] + [(48 + q, nn, l) for q, nn, l in CH1_VILLAGE_MEL]
    call = [(0, 'A3', 1.5), (1.5, 'C4', 0.5), (2, 'E4', 2), (4, 'D4', 1), (5, 'C4', 1), (6, 'A3', 2), (8, 'A3', 1.5), (9.5, 'C4', 0.5), (10, 'D4', 2), (12, 'E4', 4)]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2 if b < 20 else 3
        hits = ((0, True, 0.5), (1, False, 0.25), (2, True, 0.4), (3, False, 0.25), (3.5, False, 0.15)) if sec != 3 else ((0, True, 0.4), (2, True, 0.3))
        for q, lo, v in hits: m.add('orgd', st + q, p_frame_drum(v * (1.25 if sec == 0 else 1), lo), pan=0.0 if lo else 0.25)
        for i, k in enumerate((0, 1, 2, 1)): m.add('org2', st + i, p_lyre(cf[k] * 2, (0.5 if i == 0 else 0.38) * (1.3 if sec == 0 else 0.85 if sec == 3 else 1)), pan=-0.35 if i % 2 else 0.35)
        if sec == 3:
            if b % 2 == 0: m.add('org2', st + 2, p_spirit_bell(cf[(0, 2)[b // 2 % 2]] * 4, 0.4), pan=rng.uniform(-0.6, 0.6))
        if b == 0:
            for q, nn, l in call: m.add('org2', q, v_patrol_horn(hz(nn), l * m.beat * 0.95, 0.65), pan=0.2)
            for q, nn, l in C1_VILLAGE_LOW: m.add('org1', 80 + q, v_folk_fiddle(hz(nn), l * m.beat * 0.95, 0.75), pan=0.0)

    def double(m, q, f, l):
        d = l * m.beat * 0.92
        if q < 48: m.add('org1', q, v_folk_fiddle(f, d, 0.6), pan=0.1); return
        m.add('org1', q, v_reed_pipe(f, d, 0.55), pan=0.2); m.add('org1', q, v_folk_fiddle(f / 2, d, 0.4), pan=-0.15)
    cfg = dict(padwave='tri', padcut=1200, padatt=0.8, pad=0.4, leadwave='tri', lead=0.0, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], basswave='sq', bass=0.2, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.2, 5000), rev_level=1.5, double=double, org1=0.45, org2=0.45, orgd=0.45, fx=0.35, crash_bars=())
    cfg.update(p or {})
    m, x = image(108, 4, prog, mel, cfg, extra)
    return m, _level_sections(m, x, [0, 4, 12, 20])


C1_BEASTS_MEL = [(0, 'A4', 1), (1, 'Bb4', .5), (1.5, 'A4', .5), (2, 'G4', 1), (3, 'E4', 1), (4, 'F4', 1.5), (5.5, 'E4', .5), (6, 'D4', 2),
                 (8, 'E4', 1), (9, 'F4', 1), (10, 'G4', 1), (11, 'A4', 1), (12, 'Bb4', 2), (14, 'A4', 2),
                 (16, 'C5', 1), (17, 'Bb4', .5), (17.5, 'A4', .5), (18, 'G4', 1), (19, 'F4', 1), (20, 'E4', 2), (22, 'F4', 1), (23, 'G4', 1),
                 (24, 'A4', 1.5), (25.5, 'G4', .5), (26, 'F4', 1), (27, 'E4', 1), (28, 'A4', 4)]   # 前の「獣たちの森」の荒々しい古い旋律


@song('bgm_battle_ch1_forest')
def bgm_battle_ch1_forest(p=None):
    """獣たちの森（1章ステージ9〜11・森へ続く道・深い森・森の奥深く）：トのフリギア・112・4拍子・28小節（60秒）。前の曲（ラのフリギア・104）の荒々しい旋律をトへ移した。
    ねぐらの曲と分けるため、こちらは 3＋3＋2（8分）の部族の刻みで前へ進み、皮の大太鼓と見回りの角笛。
    【感情】獣たちの縄張りの深い森。荒々しく古い、人の手の届かない場所
    【進行と感情】i–i–♭II–i–♭VII–i–♭II–i（フリギアの ♭II＝A♭ がのしかかる）
      森の入口 1〜4 3＋3＋2 の枠太鼓と皮の大太鼓、竪琴の刻み、角笛の呼び声（ソ→ラ♭）
      獣道 5〜12   村のフィドルが荒々しい旋律
      気配 13〜20  i–♭II–i–♭VII–♭VI–♭VII–♭II–V：太鼓が減り、角笛の持続音、獣の声と枝の音が近づく（ステージ12 の獣使いの気配）
      森の奥 21〜28 旋律を葦笛とフィドルで、太鼓が全部そろう
    【音色】1章の楽器：枠太鼓・皮の大太鼓・竪琴・見回りの角笛・村のフィドル・葦笛・葉ずれ・枝の音・遠い獣の声。シンセ：暗いノコギリ波のパッド・低音"""
    R = ['Gm', 'Gm', 'Ab', 'Gm', 'F', 'Gm', 'Ab', 'Gm']
    prog = R[:4] + R + ['Gm', 'Ab', 'Gm', 'F', 'Eb', 'F', 'Ab', 'D'] + R
    mel = [(16 + q, nn, l) for q, nn, l in _tp(C1_BEASTS_MEL, -2)] + [(80 + q, nn, l) for q, nn, l in _tp(C1_BEASTS_MEL, -2)]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2 if b < 20 else 3
        root = chord(cn, 2)[0]
        if sec != 2:
            for q, v, lo in ((0, 0.55, True), (1.5, 0.45, True), (3, 0.5, True), (0.5, 0.18, False), (1, 0.15, False), (2, 0.22, False), (2.5, 0.18, False), (3.5, 0.2, False)):
                m.add('orgd', st + q, p_frame_drum(v * (1.15 if sec == 3 else 1), lo), pan=0.0 if lo else 0.3)
            m.add('orgd', st, p_hide_drum(0.6))
            if sec == 3: m.add('orgd', st + 3, p_hide_drum(0.4))
            for q, k in ((0, 1), (1.5, 1), (3, 1.5)): m.add('pluck', st + q, p_lyre(root * 2 * k, 0.55, mute=True), pan=-0.2)
        else:
            for q in (0, 2.5): m.add('orgd', st + q, p_hide_drum(0.5))
            if b % 2 == 0: m.add('org2', st, v_patrol_horn(root, 7.8 * m.beat, 0.5), pan=0.0)
        if sec in (0, 1) and b % 4 == 0:
            m.add('org2', st, v_patrol_horn(hz('G3'), 3.0 * m.beat, 0.6), pan=0.25); m.add('org2', st + 3, v_patrol_horn(hz('Ab3'), 1.0 * m.beat, 0.55), pan=0.25)
        if b == 0:
            L = len(prog) * 4 * m.beat + 3
            m.add('fx', 0, p_leaves(L, 0.4), pan=-0.4)
            for q, v, pn in ((3, 0.3, -0.7), (19.5, 0.3, 0.6), (43, 0.25, -0.6), (52, 0.45, 0.4), (58.5, 0.5, -0.3), (66, 0.55, 0.3), (73, 0.5, -0.2), (99, 0.3, 0.6)): m.add('fx', q, p_beast_howl(v), pan=pn)
            for q, v, pn in ((14.3, 0.3, 0.5), (50.5, 0.5, 0.4), (55.2, 0.5, -0.3), (62.8, 0.55, 0.3), (70.1, 0.55, -0.4)): m.add('fx', q, p_twig(v), pan=pn)

    def double(m, q, f, l):
        d = l * m.beat * 0.9
        m.add('org1', q, v_folk_fiddle(f, d, 0.65), pan=0.1)
        if q >= 80: m.add('org1', q, v_reed_pipe(f * 2, d, 0.4), pan=-0.25)
    cfg = dict(padwave='saw', padcut=900, pad=0.15, leadwave='tri', lead=0.0, bass_pat=[(0, 1.4, 1), (1.5, 1.4, 1), (3, 0.9, 1)], basswave='sq', bass=0.22, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.6, 4500), rev_level=1.6, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.45, fx=0.35, crash_bars=())
    cfg.update(p or {})
    m, x = image(112, 4, prog, mel, cfg, extra)
    return m, _level_sections(m, x, [0, 4, 12, 20])


@song('sketch_ch1_den_redo1')
def sketch_ch1_den_redo1(p=None):
    """【1回目の作り直し。開発者「12ステージは前の曲をアレンジした形に」で使わない】獣のねぐら（1章ステージ12。ボス「魔族の獣使い」の前）：嬰ヘのフリギア・120・4拍子・28小節（56秒）。前の曲の「獣の群れ」の荒々しさと「魔の気配」（半音でぶつかる刻む弦・鼓動・不穏な鐘）を残した。
    森の曲（3＋3＋2 で前へ進む）と分けるため、こちらは皮の大太鼓が1拍目と3拍半だけの、半分の速さに感じる重さ。その上で枠太鼓の縁が16分で細かく震える。旋律は森の旋律を嬰ヘへ移して、低く、つぶやくように。
    【感情】魔族が獣を集めたねぐら。獣の熱と、その奥の魔の気配
    【進行と感情】i–i–♭II–i–♭vii–i–♭II–i（フリギアの ♭II＝G）
      ねぐら 1〜4   皮の大太鼓の鼓動、低い持続音、獣のうなり
      群れ 5〜12    16分の震える縁、竪琴の刻み、フィドルが森の旋律を低く
      魔の気配 13〜20 フィドルが2つ、半音でぶつかって刻む（前の曲の「魔の気配」）。霊魂祭の鈴が不穏に（F♯ と C）。うなりが近づく
      頂 21〜28     旋律を葦笛とフィドルで。角笛の持続音、太鼓が全部そろう
    【音色】1章の楽器：皮の大太鼓・枠太鼓・竪琴・村のフィドル・葦笛・見回りの角笛・霊魂祭の鈴・獣のうなり。シンセ：暗いノコギリ波のパッド・低音（大太鼓で沈む）"""
    R = ['F#m', 'F#m', 'G', 'F#m', 'Em', 'F#m', 'G', 'F#m']
    prog = R[:4] + R + R + R
    mel = [(16 + q, nn, l) for q, nn, l in _tp(C1_BEASTS_MEL, -3 - 12)] + [(80 + q, nn, l) for q, nn, l in _tp(C1_BEASTS_MEL, -3)]
    top = ['A4', 'Bb4', 'A4', 'G#4', 'A4', 'Bb4', 'B4', 'Bb4']   # 前の「魔の気配」の刻む弦を嬰ヘへ

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2 if b < 20 else 3
        root = chord(cn, 2)[0]
        for q in (0, 2.5): m.kick('orgd', st + q, p_hide_drum(0.7 if q == 0 else 0.5))
        if sec >= 1:
            for i in range(16): m.add('orgd', st + i * 0.25, p_frame_drum((0.2 if i % 4 == 0 else 0.1) * (1.3 if sec == 3 else 1), False), pan=0.3 if i % 2 else -0.1)
            for q, k in ((0, 1), (0.75, 1), (1.5, 1.5), (3, 1)): m.add('pluck', st + q, p_lyre(root * 2 * k, 0.5, mute=True), pan=-0.2)
        if sec == 0 or sec == 2:
            m.add('org2', st, v_folk_fiddle(root, 3.9 * m.beat, 0.5), pan=-0.1)
        if sec == 2:
            f = hz(_tpn(top[b % 8], -3))
            for i in range(8):
                m.add('org2', st + i * 0.5, v_folk_fiddle(f, 0.45 * m.beat, 0.35), pan=0.4)
                m.add('org2', st + i * 0.5, v_folk_fiddle(f * 2 ** (1 / 12), 0.45 * m.beat, 0.25), pan=-0.4)   # 半音上でぶつける
            if b % 2 == 0: m.add('org2', st + 1, p_spirit_bell(hz(('F#4', 'C5')[b // 2 % 2]), 0.4), pan=rng.uniform(-0.6, 0.6))
        if sec == 3 and b % 2 == 0: m.add('org2', st, v_patrol_horn(root, 7.8 * m.beat, 0.45), pan=0.0)
        if b in (1, 6, 13, 15, 18, 26): m.add('fx', st + 1, p_growl(rng.uniform(1.2, 1.8), 0.6 if 12 <= b < 20 else 0.4), pan=rng.uniform(-0.5, 0.5))

    def double(m, q, f, l):
        d = l * m.beat * 0.9
        if q < 80: m.add('org1', q, v_folk_fiddle(f, d, 0.7), pan=0.1); return
        m.add('org1', q, v_folk_fiddle(f, d, 0.55), pan=0.1); m.add('org1', q, v_reed_pipe(f, d, 0.4), pan=-0.25)
    cfg = dict(padwave='saw', padcut=850, pad=0.15, leadwave='tri', lead=0.0, bass_pat=[(0, 2.3, 1), (2.5, 1.4, 1)], basswave='sq', bass=0.22, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.8, 4000), rev_level=1.6, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.45, fx=0.4, crash_bars=(), duck_pad=0.4, duck_bass=0.35)
    cfg.update(p or {})
    m, x = image(120, 4, prog, mel, cfg, extra)
    return m, _level_sections(m, x, [0, 4, 12, 20])


C1_DEN_ROOTS = ['A2', 'A2', 'Bb2', 'A2', 'G2', 'A2', 'Bb2', 'A2']   # 前の「獣のねぐら」の根音の並び
C1_DEN_TOP = ['E4', 'F4', 'E4', 'Eb4', 'E4', 'F4', 'G4', 'F4']   # 前の「魔の気配」の刻む弦（半音上と重ねてぶつける）


@song('sketch_ch1_den_redo2')
def sketch_ch1_den_redo2(p=None):
    """【2回目。開発者「8割は前の曲ぐらいに。不協和音」で使わない】獣のねぐら（1章ステージ12。ボス「魔族の獣使い」の前）：イのフリギア・116・4拍子・28小節（約58秒）。開発者の「12ステージは前の曲をアレンジした形に」（2026-11-12）で、
    前の曲（make_bgm.py）の形をそのまま残し、楽器を1章の新しい物に置きかえた：部族的な手太鼓の刻み → 枠太鼓、はじく低い弦の8つの音型 → 竪琴を押さえてはじく、独奏の弦 → 村のフィドル、
    刻む弦の半音のぶつかり → フィドル2つ、不穏な鐘 → 霊魂祭の鈴（ラとミ♭がぶつかる）、地鳴り → 皮の大太鼓の連打、うなり声 → 獣のうなり。下にシンセの暗いパッドと低音
    【進行】ラ–ラ–シ♭–ラ–ソ–ラ–シ♭–ラ（フリギアの ♭II がのしかかる。前の曲のまま）
    【区切り】（前の曲の32小節を28小節に縮めた）
      群れ 1〜4      部族の刻みとはじく音型、後ろにうっすらぶつかる弦
      旋律 5〜12     フィドルが獣たちの森の旋律、不穏な鈴
      魔の気配 13〜20 刻みが減り、鼓動・強いぶつかり・うなり声・大太鼓の連打（はじく音型は続く）
      頂 21〜28      旋律をフィドルと葦笛（1オクターブ下）で、太鼓が全部そろう"""
    prog = [{'A2': 'Am', 'Bb2': 'Bb', 'G2': 'Gm'}[r] for r in C1_DEN_ROOTS] * 3 + [{'A2': 'Am', 'Bb2': 'Bb', 'G2': 'Gm'}[r] for r in C1_DEN_ROOTS[:4]]
    prog = prog[4:8] + prog[:24]
    mel = [(16 + q, nn, l) for q, nn, l in C1_BEASTS_MEL] + [(80 + q, nn, l) for q, nn, l in C1_BEASTS_MEL]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2 if b < 20 else 3
        r = hz(C1_DEN_ROOTS[(b + 4) % 8])
        tribal = ((0, True, 0.6), (0.5, False, 0.3), (0.75, False, 0.25), (1.5, True, 0.45), (2, False, 0.3), (2.5, True, 0.5), (3, False, 0.3), (3.25, False, 0.25), (3.5, True, 0.4))
        if sec == 2: tribal = ((0, True, 0.5), (1.5, True, 0.35), (2.5, True, 0.4), (3.5, False, 0.25))
        for q, lo, v in tribal: m.add('orgd', st + q, p_frame_drum(v * rng.uniform(0.9, 1.0) * (1.15 if sec == 3 else 1), lo), pan=0.1 if lo else 0.3)
        if sec == 2:   # 鼓動
            for beat in range(4):
                m.kick('orgd', st + beat, p_hide_drum(0.45 if beat % 2 == 0 else 0.35)); m.add('orgd', st + beat + 0.28, p_frame_drum(0.25, True), pan=-0.05)
        for q, k in ((0, 1), (0.5, 1), (1, 1.5), (1.5, 1), (2, 1), (2.5, 2), (3, 1.5), (3.5, 1.335)):   # はじく音型（前の曲のまま）
            m.add('pluck', st + q, p_lyre(r * k, (0.6 if q % 1 == 0 else 0.42) * (0.8 if sec == 2 else 1.0), mute=True), pan=-0.2)
        top = hz(C1_DEN_TOP[(b + 4) % 8]); clash = (0.18, 0.28, 0.45, 0.4)[sec]
        for i in range(8):   # 刻む弦の半音のぶつかり
            m.add('org2', st + i * 0.5, v_folk_fiddle(top, 0.45 * m.beat, clash), pan=0.4)
            m.add('org2', st + i * 0.5, v_folk_fiddle(top * 2 ** (1 / 12), 0.45 * m.beat, clash * 0.75), pan=-0.4)
        if b == 0:
            for base in (16, 48, 80):   # 不穏な鈴（ラとミ♭がぶつかる）
                for q, nn in ((0, 'A4'), (5, 'Eb5'), (12, 'Bb4'), (16, 'A4'), (21, 'Eb5'), (28, 'Bb4')): m.add('org2', base + q, p_spirit_bell(hz(nn), 0.45), pan=rng.uniform(-0.6, 0.6))
            for base in (48, 64):   # 地鳴りの代わりに、皮の大太鼓の連打がふくらむ
                for i in range(12): m.add('orgd', base + i * 0.25, p_hide_drum(0.15 + 0.03 * i))
            for q, pn in ((50, -0.5), (58, 0.5), (68, -0.3), (74, 0.4)): m.add('fx', q, p_growl(1.4, 0.6), pan=pn)
            for q, pn in ((2, -0.7), (12, 0.6), (24, -0.5), (38, 0.6), (86, -0.6), (100, 0.6)): m.add('fx', q, p_beast_howl(0.35), pan=pn)

    def double(m, q, f, l):
        d = l * m.beat * 0.88
        m.add('org1', q, v_folk_fiddle(f, d, 0.7 if q < 80 else 0.6), pan=0.2)
        if q >= 80: m.add('org1', q, v_reed_pipe(f / 2 if f > hz('C5') else f, d, 0.35), pan=-0.2)
    cfg = dict(padwave='saw', padcut=850, pad=0.14, leadwave='tri', lead=0.0, bass_pat=[(0, 3.8, 1)], basswave='sq', bass=0.22, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.6, 4500), rev_level=1.6, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.45, fx=0.4, crash_bars=(), duck_pad=0.35, duck_bass=0.3)
    cfg.update(p or {})
    m, x = image(116, 4, prog, mel, cfg, extra)
    return m, _level_sections(m, x, [0, 4, 12, 20])


@song('bgm_battle_ch1_den')
def bgm_battle_ch1_den(p=None):
    """獣のねぐら（1章ステージ12。ボス「魔族の獣使い」の前）：イのフリギア・116・4拍子・32小節（約66秒）。開発者「12ステージは前の曲をアレンジした形に」→「8割は前の曲ぐらいの割合に。不協和音なのでそれも直して」（2026-11-12）。
    前の曲（make_bgm.py）の楽器と形をそのまま使い（手太鼓の部族の刻み・はじく低い弦の8つの音型・独奏の弦の旋律・刻む弦・チェロ・水晶の鐘・地鳴り・うなり声・遠い獣の声）、
    新しい作り方は2割だけ添える：皮の大太鼓（1拍目と、魔の気配の鼓動）・シンセの丸めた低音（根音と5度だけ）・新しい響き。
    不協和音を直した：半音でぶつかる刻む弦は前の曲よりさらに小さく（上の半音はもっと小さく）、鐘はラとミ♭（増4度）をやめてラ・ミ・ド・ファに、パッドは3度を入れず根音と5度だけ（旋律のシ♭と和音がぶつからない）
    【区切り】前の曲のまま：群れ 1〜8 → 旋律 9〜16（独奏の弦・鐘）→ 魔の気配 17〜24（鼓動・ぶつかりが少し濃く・うなり声・地鳴り）→ 頂 25〜32（旋律と全部）"""
    import make_bgm as OB
    names = {'A2': 'A5', 'Bb2': 'Bb5', 'G2': 'G5'}
    prog = [names[r] for r in C1_DEN_ROOTS] * 4
    mel = [(32 + q, nn, l) for q, nn, l in C1_BEASTS_MEL] + [(96 + q, nn, l) for q, nn, l in C1_BEASTS_MEL]

    def extra(m, b, st, cf, cn):
        sec = b // 8; r = hz(C1_DEN_ROOTS[b % 8])
        tribal = ((0, True, 0.6), (0.5, False, 0.3), (0.75, False, 0.25), (1.5, True, 0.45), (2, False, 0.3), (2.5, True, 0.5), (3, False, 0.3), (3.25, False, 0.25), (3.5, True, 0.4))
        if sec == 2: tribal = ((0, True, 0.5), (1.5, True, 0.35), (2.5, True, 0.4), (3.5, False, 0.25))
        for q, lo, v in tribal: m.add('orgd', st + q, OB.hand_drum(v * rng.uniform(0.9, 1.0), lo), pan=0.1 if lo else 0.3)
        if sec != 2: m.add('orgd', st, p_hide_drum(0.35))   # 新：皮の大太鼓で1拍目を深く
        if sec >= 2:   # 鼓動（前の曲の手太鼓に、皮の大太鼓を薄く重ねる）
            for beat in range(4):
                m.add('orgd', st + beat, OB.hand_drum(0.32 if beat % 2 == 0 else 0.24, True), pan=-0.05)
                m.add('orgd', st + beat + 0.28, OB.hand_drum(0.16, True), pan=-0.05)
                if sec == 2 and beat % 2 == 0: m.add('orgd', st + beat, p_hide_drum(0.3))
        for q, k in ((0, 1), (0.5, 1), (1, 1.5), (1.5, 1), (2, 1), (2.5, 2), (3, 1.5), (3.5, 1.335)):
            m.add('pluck', st + q, OB.pizz(r * k, (0.45 if q % 1 == 0 else 0.3) * (0.8 if sec == 2 else 1.0)), pan=-0.2)
        top = hz(C1_DEN_TOP[b % 8]); clash = (0.03, 0.045, 0.07, 0.06)[sec]   # 前の曲（0.035〜0.09）より小さく
        m.add('org2', st, OB.tremolo(top, 4.0 * m.beat, clash), pan=0.4)
        m.add('org2', st, OB.tremolo(top * 2 ** (1 / 12), 4.0 * m.beat, clash * 0.5), pan=-0.4)   # 上の半音は前の曲（×0.75）より小さく
        m.add('org2', st, OB.cello(r / 2 if r > 100 else r, 4.0 * m.beat, 0.24), pan=-0.1)
        if b == 0:
            for base in (32, 64, 96):   # 鐘：ラとミ♭の増4度をやめる
                for q, nn in ((0, 'A4'), (5, 'E4'), (12, 'C5'), (16, 'A4'), (21, 'E4'), (28, 'F4')): m.add('org2', base + q, OB.bell(hz(nn), 3.0, 0.08), pan=rng.uniform(-0.6, 0.6))
            for q in (64, 80): m.add('fx', q, OB.rumble(5.0, 0.3))
            for q, pn in ((66, -0.5), (74, 0.5), (84, -0.3), (90, 0.4)): m.add('fx', q, OB.growl(1.3, 0.08), pan=pn)
            for q, pn in ((2, -0.7), (12, 0.6), (40, -0.5), (54, 0.6), (102, -0.6), (116, 0.6)): m.add('fx', q, OB.beast_call(0.07), pan=pn)

    def double(m, q, f, l):
        import make_bgm as OB
        m.add('org1', q, OB.solo(f, l * m.beat * 0.88, 0.24 if q < 96 else 0.26), pan=0.2)
    cfg = dict(padwave='saw', padcut=700, pad=0.08, leadwave='tri', lead=0.0, bass_pat=[(0, 3.8, 1)], basswave='sq', bass=0.16, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.6, 4500), rev_level=1.4, double=double, org1=1.0, org2=1.0, orgd=1.0, pluck=1.0, fx=1.0, crash_bars=())
    cfg.update(p or {})
    m, x = image(116, 4, prog, mel, cfg, extra)
    return m, _level_sections(m, x, [0, 8, 16, 24])


# ━━━━━━━━━━ 1章ステージ4（村の大門）のボス「門番」の試作（2026-11-12 開発者：「ボスは基本全員見直す」）━━━━━━━━━━
# 村の曲「村の見回り」（イのドリア・108・4拍子・枠太鼓の歩み）から2秒で切り替わる。ボスの決まり：はっきり違うリズム・5度ずつ巡る和音（maj7・m7♭5）・ナポリの♭II・旋律を3つで重ねる・後半で1音上・章の外の金管と打楽器
# 前の曲「立ちはだかる壁」：ラのフリギア・100・はじく弦の重い8分（オクターブ）・足踏みのような太鼓・角笛の和音・村の旋律の頭を暗く変えた旋律
def _c1_layers(m, q, f, l, k=1.0):
    """旋律を3つで重ねる：村のフィドル（そのまま）・見回りの角笛（1オクターブ下）・ホルン（1オクターブ下）"""
    import make_bgm as OB
    d = l * m.beat * 0.95
    m.add('org1', q, v_folk_fiddle(f, d, 0.6 * k), pan=-0.15)
    m.add('org1', q, v_patrol_horn(f / 2, d, 0.4 * k), pan=0.2)
    m.add('org1', q, OB.horns(f / 2, d, 0.3 * k), pan=0.05)


C1G_A_MEL = [(0, 'A4', 1.5), (1.5, 'C5', .5), (2, 'D5', 1), (3, 'E5', 1), (4, 'F5', 2), (6, 'E5', 1), (7, 'D5', 1), (8, 'B4', 1.5), (9.5, 'D5', .5), (10, 'F5', 2),
             (12, 'E5', 3), (15, 'B4', 1), (16, 'A4', 1.5), (17.5, 'C5', .5), (18, 'E5', 2), (20, 'D5', 2), (22, 'F5', 1), (23, 'D5', 1), (24, 'G#4', 2), (26, 'B4', 1), (27, 'D5', 1), (28, 'F5', 2), (30, 'D5', 2)]


@song('sketch_ch1_gate_a')
def sketch_ch1_gate_a(p=None):
    """A 立ちはだかる壁（前の曲を発展）：イの短調→ロの短調・100・4拍子・16小節（約38秒）。半分の速さに感じる重い足踏み：皮の大太鼓とティンパニが1・3拍、
    はじく弦の重い8分（根音とオクターブ、前の曲から）、金管の和音が2小節ごと。旋律は村の旋律の頭（A–C–D–E）から暗く曲がる。
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（ナポリ）／ 9小節目から1音上（ロの短調）
    【旋律】フィドル・見回りの角笛・ホルンの3つで"""
    import make_bgm as OB
    P = ['Am', 'Dm7', 'G7', 'Cmaj7', 'Fmaj7', 'Bm7b5', 'E7', 'Bb']
    prog = P + [_tpc(c, 2) for c in P]
    mel = C1G_A_MEL + [(32 + q, _tpn(nn, 2), l) for q, nn, l in C1G_A_MEL]

    def extra(m, b, st, cf, cn):
        root = chord(cn, 2)[0]
        for q in (0, 2): m.add('orgd', st + q, p_hide_drum(0.7)); m.add('orgd', st + q, OB.timpani(root, 0.45))
        for q in (1, 3): m.add('orgd', st + q, p_frame_drum(0.35, False), pan=0.25)
        for i in range(8): m.add('pluck', st + i * 0.5, OB.pizz(root * (2 if i % 2 else 1), 0.5 if i % 2 == 0 else 0.38), pan=-0.2)
        if b % 2 == 0: _brass_chord(m, st, chord(cn, 2), 7.6 * m.beat, 0.3)

    def double(m, q, f, l): _c1_layers(m, q, f, l, 1.0 if q < 32 else 1.1)
    cfg = dict(padwave='saw', padcut=1100, pad=0.15, leadwave='tri', lead=0.0, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], basswave='sq', bass=0.24, kicks=[0, 2], kick=0.35,
               claps=[], hat_step=0, hat=0.0, rev=(2.4, 5000), rev_level=1.5, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.45, fx=0.4, crash_bars=(8,))
    cfg.update(p or {})
    return image(100, 4, prog, mel, cfg, extra)


C1G_B_MEL = [(0, 'E5', 1.5), (1.5, 'B4', .5), (2, 'E5', 1), (3, 'G5', 1), (4, 'F#5', 1.5), (5.5, 'E5', .5), (6, 'D5', 2), (8, 'C#5', 1), (9, 'D5', 1), (10, 'F#5', 2),
             (12, 'D5', 1.5), (13.5, 'B4', .5), (14, 'D5', 1), (15, 'F#5', 1), (16, 'E5', 2), (18, 'G5', 2), (20, 'E5', 1), (21, 'C5', 1), (22, 'A5', 2),
             (24, 'D#5', 1.5), (25.5, 'F#5', .5), (26, 'A5', 2), (28, 'F5', 2), (30, 'D5', 2)]


@song('sketch_ch1_gate_b')
def sketch_ch1_gate_b(p=None):
    """B 門の守り手：ホの短調→嬰ヘの短調・136・4拍子・16小節（約28秒）。村の歩み（108）から一気に速い行進へ。枠太鼓が軍の小太鼓のように16分で刻み、ティンパニと皮の大太鼓が1・3拍、トロンボーンの低い和音。
    門を守るために鍛えた村人の、きびしい誇り。付点の旋律
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（ナポリ）／ 9小節目から1音上（嬰ヘの短調）
    【旋律】フィドル・見回りの角笛・ホルンの3つで"""
    import make_bgm as OB
    P = ['Em', 'Am7', 'D7', 'Gmaj7', 'Cmaj7', 'F#m7b5', 'B7', 'F']
    prog = P + [_tpc(c, 2) for c in P]
    mel = C1G_B_MEL + [(32 + q, _tpn(nn, 2), l) for q, nn, l in C1G_B_MEL]

    def extra(m, b, st, cf, cn):
        root = chord(cn, 2)[0]
        for q in (0, 2): m.add('orgd', st + q, p_hide_drum(0.55)); m.add('orgd', st + q, OB.timpani(root, 0.4))
        for i in range(16): m.add('orgd', st + i * 0.25, p_frame_drum(0.32 if i % 4 == 2 else 0.18 if i % 2 == 0 else 0.1, False), pan=0.25)
        for i, k in enumerate((0, 2, 1, 2, 0, 2, 1, 2)): m.add('pluck', st + i * 0.5, p_lyre(cf[k] * 2, 0.45 if i % 4 == 0 else 0.32), pan=-0.3 if i % 2 else 0.3)
        if b % 2 == 0: m.add('org2', st, OB.trombone(root, 7.6 * m.beat, 0.3), pan=-0.2); m.add('org2', st, OB.trombone(chord(cn, 2)[2], 7.6 * m.beat, 0.22), pan=0.15)

    def double(m, q, f, l): _c1_layers(m, q, f, l, 1.0 if q < 32 else 1.1)
    cfg = dict(padwave='saw', padcut=1200, pad=0.15, leadwave='tri', lead=0.0, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], basswave='sq', bass=0.24, kicks=[0, 2], kick=0.35,
               claps=[], hat_step=0, hat=0.0, rev=(2.2, 5000), rev_level=1.4, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.4, fx=0.4, crash_bars=(8,))
    cfg.update(p or {})
    return image(136, 4, prog, mel, cfg, extra)


C1G_C_MEL = [(0, 'D5', 1), (1, 'G5', 1), (2, 'F5', 1), (3, 'D5', 1), (4, 'Eb5', 2), (6, 'C5', 1), (7, 'Eb5', 1), (8, 'F5', 2), (10, 'A4', 1), (11, 'C5', 1),
             (12, 'D5', 3), (15, 'F5', 1), (16, 'G5', 2), (18, 'Eb5', 1), (19, 'G5', 1), (20, 'C5', 2), (22, 'Eb5', 2), (24, 'F#5', 2), (26, 'A5', 1), (27, 'C6', 1), (28, 'Ab5', 2), (30, 'F5', 2)]


@song('sketch_ch1_gate_c')
def sketch_ch1_gate_c(p=None):
    """C 村の意地：トの短調→イの短調・12/8（8分＝264、付点4分＝88）・16小節（約44秒）。4拍子の村の曲から、駆ける 12/8 へ。枠太鼓と皮の大太鼓が馬の駆け足のように、竪琴が3つずつの分散和音で駆け上がる。
    封印を守ると誓った村の、引かない意地
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（ナポリ）／ 9小節目から1音上（イの短調）
    【旋律】フィドル・見回りの角笛・ホルンの3つで（付点4分が1拍）"""
    import make_bgm as OB
    P = ['Gm', 'Cm7', 'F7', 'Bbmaj7', 'Ebmaj7', 'Am7b5', 'D7', 'Ab']
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _to128(C1G_C_MEL)
    mel = m1 + [(96 + q, _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        root = chord(cn, 2)[0]
        for q, v in ((0, 0.6), (6, 0.45)): m.add('orgd', st + q, p_hide_drum(v)); m.add('orgd', st + q, OB.timpani(root, 0.4 if q == 0 else 0.3))
        for q, v in ((2, 0.28), (3, 0.3), (5, 0.22), (8, 0.28), (9, 0.3), (11, 0.22)): m.add('orgd', st + q, p_frame_drum(v, q % 3 == 0), pan=0.25)   # 駆け足
        for i in range(12): m.add('pluck', st + i, p_lyre(cf[i % 3] * (2 if (i // 3) % 2 else 1) * 2, 0.45 if i % 3 == 0 else 0.3), pan=-0.3 if i % 2 else 0.3)
        if b % 2 == 0: _brass_chord(m, st, chord(cn, 2), 23 * m.beat, 0.28)

    def double(m, q, f, l): _c1_layers(m, q, f, l, 1.0 if q < 96 else 1.1)
    cfg = dict(padwave='saw', padcut=1200, pad=0.15, leadwave='tri', lead=0.0, bass_pat=[(0, 2.8, 1), (3, 2.8, 1), (6, 2.8, 1), (9, 2.8, 1)], basswave='sq', bass=0.24, kicks=[0, 6], kick=0.35,
               claps=[], hat_step=0, hat=0.0, rev=(2.4, 5000), rev_level=1.5, dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.4, fx=0.4, crash_bars=(8,))
    cfg.update(p or {})
    return image(264, 12, prog, mel, cfg, extra)


@song('bgm_boss_ch1_s4')
def bgm_boss_ch1_s4(p=None):
    """立ちはだかる壁（1章ステージ4・村の大門のボス「門番」）：イの短調→ロの短調・100・4拍子・24小節（約58秒）。試作A から仕上げた（2026-11-12。前の曲「立ちはだかる壁」を発展させた形）。
    村の曲「村の見回り」（イのドリア・108・枠太鼓の歩み）から2秒で切り替わり、半分の速さに感じる重い足踏みに変わる。
    【進行と感情】
      門 1〜4      i–i–♭II–V7：皮の大太鼓とティンパニの足踏み、見回りの角笛が村の旋律の頭（A–C–D–E）を低く吹く
      壁 5〜12     i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）：村の旋律の頭から暗く曲がる旋律を、フィドル・見回りの角笛・ホルンの3つで
      構え 13〜16  ♭VImaj7–iv7–♭VII–V7（ロの短調の V）：太鼓が軽くなり、長い音の旋律と金管の和音
      壁 17〜24    1音上（ロの短調）で同じ巡り。最後は E7（イの短調の V）で頭へ
    【音色】1章の楽器：皮の大太鼓・枠太鼓・村のフィドル・見回りの角笛。前の曲から：はじく弦の重い8分（根音とオクターブ）。章の外：ティンパニ・ホルン・トロンボーン"""
    import make_bgm as OB
    P = ['Am', 'Dm7', 'G7', 'Cmaj7', 'Fmaj7', 'Bm7b5', 'E7', 'Bb']
    prog = ['Am', 'Am', 'Bb', 'E7'] + P + ['Fmaj7', 'Dm7', 'G', 'F#7'] + [_tpc(c, 2) for c in P[:7]] + ['E7']
    bridge = [(48, 'C5', 4), (52, 'F5', 4), (56, 'D5', 2), (58, 'B4', 2), (60, 'C#5', 2), (62, 'A#4', 2)]
    up = [(64 + q, _tpn(nn, 2), l) for q, nn, l in C1G_A_MEL if q < 28] + [(92, 'B4', 2), (94, 'G#4', 2)]
    mel = [(16 + q, nn, l) for q, nn, l in C1G_A_MEL] + bridge + up
    call = [(0, 'A3', 1.5), (1.5, 'C4', 0.5), (2, 'D4', 1), (3, 'E4', 1), (4, 'D4', 2), (6, 'C4', 2), (8, 'A3', 1.5), (9.5, 'C4', 0.5), (10, 'D4', 1), (11, 'F4', 1), (12, 'E4', 4)]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2 if b < 16 else 3
        root = chord(cn, 2)[0]
        for q in ((0, 2) if sec != 2 else (0,)): m.add('orgd', st + q, p_hide_drum(0.7)); m.add('orgd', st + q, OB.timpani(root, 0.45))
        for q in (1, 3): m.add('orgd', st + q, p_frame_drum(0.35 if sec != 2 else 0.25, False), pan=0.25)
        if b % 4 == 3 and sec != 2:
            for i in range(4): m.add('orgd', st + 3 + i * 0.25, OB.timpani(root, 0.25 + 0.06 * i))
        for i in range(8): m.add('pluck', st + i * 0.5, OB.pizz(root * (2 if i % 2 else 1), (0.5 if i % 2 == 0 else 0.38) * (0.7 if sec == 2 else 1)), pan=-0.2)
        if b % 2 == 0: _brass_chord(m, st, chord(cn, 2), 7.6 * m.beat, 0.3 if sec != 2 else 0.4)
        if b == 0:
            for q, nn, l in call: m.add('org2', q, v_patrol_horn(hz(nn), l * m.beat * 0.95, 0.75), pan=0.2)

    def double(m, q, f, l): _c1_layers(m, q, f, l, 1.0 if q < 48 else 1.15 if q < 64 else 1.1)
    cfg = dict(padwave='saw', padcut=1100, pad=0.15, leadwave='tri', lead=0.0, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], basswave='sq', bass=0.24, kicks=[0, 2], kick=0.35,
               claps=[], hat_step=0, hat=0.0, rev=(2.4, 5000), rev_level=1.5, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.45, fx=0.4, crash_bars=(4, 16))
    cfg.update(p or {})
    m, x = image(100, 4, prog, mel, cfg, extra)
    return m, _level_sections(m, x, [0, 4, 12, 16])


# ━━━━━━━━━━ 1章ステージ8（村長の家の前）のボス「村長」の試作（2026-11-12）━━━━━━━━━━
# 村を束ねる長。言い伝えを守る最後の守り人で、12章の勇者の子孫の父。村の曲（イのドリア・108・4拍子）から2秒で切り替わる。
# 前の曲：A「長の威厳」（半分の速さの儀式の大太鼓・弦の和音・荘厳な旋律）と C「最後の守り人」（駆けるはじく弦・刻む弦・村の旋律を短調に寄せて悲壮に）を合わせた、イの短調・120。
# 門番（100・4拍子の重い足踏み・イ→ロ）と分けるため、3つとも調・拍子・速さを変える
C1E_A_ROWS = [[('G4', 2), ('C5', 1)], [('Ab4', 3)], [('F4', 2), ('Bb4', 1)], [('G4', 3)], [('C5', 2), ('Eb5', 1)], [('D5', 2), ('F5', 1)], [('B4', 3)], [('Ab4', 2), ('F4', 1)]]


@song('sketch_ch1_elder_a')
def sketch_ch1_elder_a(p=None):
    """A 長の威厳：ハの短調→ニの短調・3拍子・126・16小節（約23秒）。儀式のようにゆっくり重い3拍子。ティンパニと皮の大太鼓が1拍目、弦の合奏の長い和音、竪琴が8分で流れる。
    村を束ねてきた長の、静かな威厳
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（ナポリ）／ 9小節目から1音上（ニの短調）
    【旋律】フィドル・見回りの角笛・ホルンの3つで"""
    import make_bgm as OB
    P = ['Cm', 'Fm7', 'Bb7', 'Ebmaj7', 'Abmaj7', 'Dm7b5', 'G7', 'Db']
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _bar3_mel(C1E_A_ROWS, 0)
    mel = m1 + [(24 + q, _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        root = chord(cn, 2)[0]
        m.add('orgd', st, p_hide_drum(0.6)); m.add('orgd', st, OB.timpani(root, 0.5))
        for q in (1, 2): m.add('orgd', st + q, p_frame_drum(0.25, False), pan=0.25)
        for i, k in enumerate((0, 1, 2, 1, 2, 1)): m.add('pluck', st + i * 0.5, p_lyre(cf[k] * 2, 0.45 if i == 0 else 0.32), pan=-0.3 if i % 2 else 0.3)
        for j, f in enumerate(cf[:3]): m.add('org2', st, OB.strings(f * 2, 2.95 * m.beat, 0.08, att=0.4, rel=0.8), pan=(-0.4, 0.0, 0.4)[j])
        if b % 2 == 0: _brass_chord(m, st, chord(cn, 2), 5.8 * m.beat, 0.28)

    def double(m, q, f, l): _c1_layers(m, q, f, l, 1.0 if q < 24 else 1.1)
    cfg = dict(padwave='saw', padcut=1100, pad=0.15, leadwave='tri', lead=0.0, bass_pat=[(0, 2.8, 1)], basswave='sq', bass=0.24, kicks=[0], kick=0.35,
               claps=[], hat_step=0, hat=0.0, rev=(2.8, 5000), rev_level=1.6, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.4, fx=0.4, crash_bars=(8,))
    cfg.update(p or {})
    return image(126, 3, prog, mel, cfg, extra)


@song('sketch_ch1_elder_b')
def sketch_ch1_elder_b(p=None):
    """B 最後の守り人：嬰ヘの短調→嬰トの短調・144・4拍子・16小節（約27秒）。竪琴が16分で駆け、トレモロの弦、枠太鼓の8分と皮の大太鼓。
    村の旋律（村の曲と同じ旋律）を短調に変えて（F♯→F、11章の焼け落ちた村と同じ変え方）、悲壮に。言い伝えを守る最後の守り人
    【進行】村の和音を短調に（i–♭VII–i–iv–i–♭VII–v–♭II（ナポリ））／ 9小節目から1音上
    【旋律】フィドル・見回りの角笛・ホルンの3つで"""
    import make_bgm as OB
    P = [_tpc(c, -3) for c in ['Am', 'G', 'Am', 'Dm', 'Am', 'G', 'Em', 'Bb']]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _tp(RUIN_MEL, -3)
    mel = m1 + [(32 + q, _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        root = chord(cn, 2)[0]
        for q in (0, 2): m.add('orgd', st + q, p_hide_drum(0.55)); m.add('orgd', st + q, OB.timpani(root, 0.35))
        for i in range(8): m.add('orgd', st + i * 0.5, p_frame_drum(0.28 if i % 2 else 0.18, i % 4 == 0), pan=0.25)
        for i, k in enumerate((0, 1, 2, 3, 2, 1, 0, 1) * 2): m.add('pluck', st + i * 0.25, p_lyre((cf + [cf[0] * 2])[k] * 2, 0.4 if i % 4 == 0 else 0.26), pan=-0.3 if i % 2 else 0.3)
        for j, f in enumerate(cf[:3]): m.add('org2', st, OB.tremolo(f * 2, 3.95 * m.beat, 0.07), pan=(-0.4, 0.0, 0.4)[j])

    def double(m, q, f, l): _c1_layers(m, q, f, l, 1.0 if q < 32 else 1.1)
    cfg = dict(padwave='saw', padcut=1200, pad=0.15, leadwave='tri', lead=0.0, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], basswave='sq', bass=0.24, kicks=[0, 2], kick=0.35,
               claps=[], hat_step=0, hat=0.0, rev=(2.2, 5000), rev_level=1.4, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.4, fx=0.4, crash_bars=(8,))
    cfg.update(p or {})
    return image(144, 4, prog, mel, cfg, extra)


C1E_C_MEL = [(0, 'B4', 2), (2, 'E5', 2), (4, 'C5', 2), (6, 'E5', 2), (8, 'A4', 2), (10, 'D5', 2), (12, 'B4', 4),
             (16, 'G4', 2), (18, 'C5', 2), (20, 'E5', 2), (22, 'A5', 2), (24, 'D#5', 2), (26, 'F#5', 2), (28, 'F5', 2), (30, 'A4', 2)]


@song('sketch_ch1_elder_c')
def sketch_ch1_elder_c(p=None):
    """C 長の誓い：ホの短調→嬰ヘの短調・116・4拍子・16小節（約33秒）。下で竪琴が16分の分散和音で細かく動き、上で金管と角笛が2分音符の大きな旋律を。
    皮の大太鼓が1・3拍、はじく弦が8分。勇者の血を引く家（12章の勇者の子孫の父）の長の、気高い誓い
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（ナポリ）／ 9小節目から1音上
    【旋律】フィドル・見回りの角笛・ホルンの3つで（2分音符が中心）"""
    import make_bgm as OB
    P = ['Em', 'Am7', 'D7', 'Gmaj7', 'Cmaj7', 'F#m7b5', 'B7', 'F']
    prog = P + [_tpc(c, 2) for c in P]
    mel = C1E_C_MEL + [(32 + q, _tpn(nn, 2), l) for q, nn, l in C1E_C_MEL]

    def extra(m, b, st, cf, cn):
        root = chord(cn, 2)[0]
        for q in (0, 2): m.add('orgd', st + q, p_hide_drum(0.6)); m.add('orgd', st + q, OB.timpani(root, 0.4))
        for q in (1, 3): m.add('orgd', st + q, p_frame_drum(0.3, False), pan=0.25)
        for i, k in enumerate((0, 1, 2, 1) * 4): m.add('pluck', st + i * 0.25, p_lyre(cf[k] * 2 * (2 if i % 8 >= 4 else 1), 0.35 if i % 4 == 0 else 0.22), pan=-0.3 if i % 2 else 0.3)
        for i in range(8): m.add('org2', st + i * 0.5, OB.pizz(root * (1.5 if i % 4 == 2 else 1), 0.4), pan=-0.15)
        if b % 2 == 0: _brass_chord(m, st, chord(cn, 2), 7.6 * m.beat, 0.28)

    def double(m, q, f, l): _c1_layers(m, q, f, l, 1.1 if q < 32 else 1.2)
    cfg = dict(padwave='saw', padcut=1200, pad=0.15, leadwave='tri', lead=0.0, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], basswave='sq', bass=0.24, kicks=[0, 2], kick=0.35,
               claps=[], hat_step=0, hat=0.0, rev=(2.6, 5000), rev_level=1.5, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.4, fx=0.4, crash_bars=(8,))
    cfg.update(p or {})
    return image(116, 4, prog, mel, cfg, extra)


def _level_at(x, starts, ramp=1.0, limit=7.0):
    """_level_sections と同じ（区切りの頭をサンプルで渡す）"""
    n = len(x); starts = list(starts) + [n]
    mid = bp(x.mean(1), 300, 3000, 2)
    lv = [10 * np.log10(np.mean(mid[a:b] ** 2) + 1e-12) for a, b in zip(starts[:-1], starts[1:])]
    tgt = float(np.mean(lv)); gs = [10 ** (np.clip(tgt - l, -limit, limit) / 20) for l in lv]
    g = np.empty(n)
    for (a, b), v in zip(zip(starts[:-1], starts[1:]), gs): g[a:b] = v
    r = int(ramp * SR)
    for i, a in enumerate(starts[1:-1], 1):
        lo = max(starts[i - 1], a - r); g[lo:a] = np.linspace(gs[i - 1], gs[i], a - lo)
    lo = max(starts[-2], n - r); g[lo:] = np.linspace(gs[-1], gs[0], n - lo)
    return x * g[:, None]


def _join_parts(parts):
    """拍子や速さの違う部分（image を nofold で作った物）をつなぐ。parts＝[(m, x)]。前の部分の残響は次の部分へ、最後の部分の残響はループの頭へ重ねる"""
    starts, pos = [], 0
    for m, x in parts:
        starts.append(pos); pos += int(m.length0 * SR)
    total = pos
    out = np.zeros((total + max(len(x) for _, x in parts), 2))
    for s, (m, x) in zip(starts, parts): out[s:s + len(x)] += x
    out[:len(out) - total] += out[total:]
    return out[:total], starts


@song('bgm_boss_ch1_s8')
def bgm_boss_ch1_s8(p=None):
    """長の威厳と最後の守り人（1章ステージ8・村長の家の前のボス「村長」）：嬰ヘの短調→嬰トの短調。開発者「入りを A（長の威厳）にして、曲は B（最後の守り人）にしたい」（2026-11-12）。
    村の曲「村の見回り」（イのドリア・108・4拍子）から2秒で切り替わる。村を束ねる長で、言い伝えを守る最後の守り人。12章の勇者の子孫の父
    【入り】長の威厳 1〜8（3拍子・126・約11秒）：儀式の重い3拍子。ティンパニと皮の大太鼓が1拍目、弦の合奏の長い和音、竪琴が流れる。
      i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音、最後のナポリ＝G から本体の F♯m へ落ちる）。旋律をフィドル・見回りの角笛・ホルンの3つで（試作A の旋律を嬰ヘへ）
    【本体】最後の守り人（4拍子・144・約47秒）：竪琴の16分の駆け足、トレモロの弦、枠太鼓の8分と皮の大太鼓
      守り人 1〜8   村の旋律を短調に変えて（F♯→F、11章の焼け落ちた村と同じ変え方）、悲壮に。i–♭VII–i–iv–i–♭VII–v–♭II
      回想 9〜16    ♭VImaj7–iv7–ii°7–V7–♭VImaj7–♭VII7–♭IIImaj7–V7/v（嬰トの短調の V）：刻みが軽くなり、長い音の旋律
      守り人 17〜24 1音上（嬰トの短調）
      戻り 25〜28   i–♭VI–♭VII–（嬰ヘの短調の）V7：入りの儀式へ戻る
    【音色】1章の楽器：村のフィドル・見回りの角笛・竪琴・枠太鼓・皮の大太鼓。章の外：ホルン・トロンボーン・ティンパニ・弦の合奏・トレモロの弦"""
    import make_bgm as OB
    g = dict(p or {})
    # 入り：長の威厳（3拍子・126）
    PA = [_tpc(c, 6) for c in ['Cm', 'Fm7', 'Bb7', 'Ebmaj7', 'Abmaj7', 'Dm7b5', 'G7', 'Db']]
    melA = [(q, _tpn(nn, 6), l) for q, nn, l in _bar3_mel(C1E_A_ROWS, 0)]

    def exA(m, b, st, cf, cn):
        root = chord(cn, 2)[0]
        m.add('orgd', st, p_hide_drum(0.6)); m.add('orgd', st, OB.timpani(root, 0.5))
        for q in (1, 2): m.add('orgd', st + q, p_frame_drum(0.25, False), pan=0.25)
        for i, k in enumerate((0, 1, 2, 1, 2, 1)): m.add('pluck', st + i * 0.5, p_lyre(cf[k] * 2, 0.45 if i == 0 else 0.32), pan=-0.3 if i % 2 else 0.3)
        for j, f in enumerate(cf[:3]): m.add('org2', st, OB.strings(f * 2, 2.95 * m.beat, 0.08, att=0.4, rel=0.8), pan=(-0.4, 0.0, 0.4)[j])
        if b % 2 == 0: _brass_chord(m, st, chord(cn, 2), 5.8 * m.beat, 0.28)

    def dbA(m, q, f, l): _c1_layers(m, q, f, l, 1.0)
    cA = dict(padwave='saw', padcut=1100, pad=0.15, leadwave='tri', lead=0.0, bass_pat=[(0, 2.8, 1)], basswave='sq', bass=0.24, kicks=[0], kick=0.35, claps=[], hat_step=0, hat=0.0,
              rev=(2.8, 5000), rev_level=1.6, double=dbA, org1=0.45, org2=0.45, orgd=0.45, pluck=0.4, fx=0.4, crash_bars=(0,), nofold=True)
    mA, xA = image(126, 3, PA, melA, cA, exA)
    mA.length0 = 8 * 3 * mA.beat
    # 本体：最後の守り人（4拍子・144）
    P = [_tpc(c, -3) for c in ['Am', 'G', 'Am', 'Dm', 'Am', 'G', 'Em', 'Bb']]
    bridge = ['Dmaj7', 'Bm7', 'G#m7b5', 'C#7', 'Dmaj7', 'E7', 'Amaj7', 'D#7']
    end = ['G#m', 'E', 'F#', 'C#7']
    prog = P + bridge + [_tpc(c, 2) for c in P] + end
    m1 = _tp(RUIN_MEL, -3)
    brm = [(32, 'F#5', 4), (36, 'D5', 4), (40, 'B4', 2), (42, 'D5', 2), (44, 'E#5', 4), (48, 'F#5', 4), (52, 'G#5', 2), (54, 'E5', 2), (56, 'C#5', 4), (60, 'D#5', 4)]
    endm = [(96, 'D#5', 4), (100, 'B4', 4), (104, 'A#4', 4), (108, 'G#4', 2), (110, 'E#4', 2)]
    mel = m1 + brm + [(64 + q, _tpn(nn, 2), l) for q, nn, l in m1] + endm

    def exB(m, b, st, cf, cn):
        sec = 0 if b < 8 else 1 if b < 16 else 2 if b < 24 else 3
        root = chord(cn, 2)[0]
        for q in ((0, 2) if sec != 1 else (0,)): m.add('orgd', st + q, p_hide_drum(0.55)); m.add('orgd', st + q, OB.timpani(root, 0.35))
        for i in range(8): m.add('orgd', st + i * 0.5, p_frame_drum((0.28 if i % 2 else 0.18) * (0.6 if sec == 1 else 1), i % 4 == 0), pan=0.25)
        if sec != 1:
            for i, k in enumerate((0, 1, 2, 3, 2, 1, 0, 1) * 2): m.add('pluck', st + i * 0.25, p_lyre((cf + [cf[0] * 2])[k] * 2, 0.4 if i % 4 == 0 else 0.26), pan=-0.3 if i % 2 else 0.3)
        else:
            for i, k in enumerate((0, 1, 2, 1, 2, 1, 0, 1)): m.add('pluck', st + i * 0.5, p_lyre(cf[k] * 2, 0.4 if i % 4 == 0 else 0.3), pan=-0.3 if i % 2 else 0.3)
            if b % 2 == 0: _brass_chord(m, st, chord(cn, 2), 7.6 * m.beat, 0.3)
        for j, f in enumerate(cf[:3]): m.add('org2', st, OB.tremolo(f * 2, 3.95 * m.beat, 0.07), pan=(-0.4, 0.0, 0.4)[j])

    def dbB(m, q, f, l): _c1_layers(m, q, f, l, 1.0 if q < 32 else 1.2 if q < 64 else 1.1)
    cB = dict(padwave='saw', padcut=1200, pad=0.15, leadwave='tri', lead=0.0, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], basswave='sq', bass=0.24, kicks=[0, 2], kick=0.35,
              claps=[], hat_step=0, hat=0.0, rev=(2.2, 5000), rev_level=1.4, double=dbB, org1=0.45, org2=0.45, orgd=0.45, pluck=0.4, fx=0.4, crash_bars=(0, 16), nofold=True)
    mB, xB = image(144, 4, prog, mel, cB, exB)
    mB.length0 = len(prog) * 4 * mB.beat
    x, starts = _join_parts([(mA, xA), (mB, xB)])
    bB = 4 * mB.beat * SR
    starts = [0, starts[1], starts[1] + int(8 * bB), starts[1] + int(16 * bB), starts[1] + int(24 * bB)]
    return mB, _level_at(x, starts)


# ━━━━━━━━━━ 1章ステージ12（獣のねぐら）のボス「魔族の獣使い」の試作（1章の最後のボス。2026-11-12）━━━━━━━━━━
# 獣のねぐら（ラのフリギア・116・部族の刻み）から2秒で切り替わる。前の曲「魔族の儀式」：ラのフリギア・100・鼓動の太鼓・ふくらむ弦の和音・角笛の和音・壮大な旋律・不穏な鐘
# 門番（イ→ロ・100・重い足踏み）・村長（嬰ヘ→嬰ト・3拍子の入り→144）と分ける
P_AMIN = ['Am', 'Dm7', 'G7', 'Cmaj7', 'Fmaj7', 'Bm7b5', 'E7', 'Bb']   # 5度ずつ巡る和音（イの短調で書き、移す）
C1T_MEL1 = [(0, 'E5', 2), (2, 'A4', 2), (4, 'F5', 3), (7, 'E5', 1), (8, 'D5', 2), (10, 'B4', 2), (12, 'E5', 4),
            (16, 'C5', 2), (18, 'A5', 2), (20, 'F5', 2), (22, 'D5', 2), (24, 'G#4', 2), (26, 'B4', 1), (27, 'D5', 1), (28, 'D5', 2), (30, 'F5', 2)]
C1T_MEL2 = [(0, 'A4', .5), (.5, 'C5', .5), (1, 'E5', 1), (2, 'A5', 1), (3, 'E5', 1), (4, 'F5', 1), (5, 'D5', .5), (5.5, 'C5', .5), (6, 'A4', 2),
            (8, 'B4', .5), (8.5, 'D5', .5), (9, 'G5', 1), (10, 'F5', 1), (11, 'D5', 1), (12, 'E5', 2), (14, 'G5', 1), (15, 'B4', 1),
            (16, 'A4', 1), (17, 'C5', 1), (18, 'F5', 2), (20, 'D5', 1), (21, 'F5', 1), (22, 'B4', 2), (24, 'G#4', 1), (25, 'B4', 1), (26, 'E5', 1), (27, 'D5', 1), (28, 'Bb4', 1), (29, 'D5', 1), (30, 'F5', 2)]


def p_whip(vel=1.0):
    """獣使いの鞭：空気を裂いて、パシッと鳴る（高すぎる帯は抑える）"""
    n = int(0.3 * SR); t = np.arange(n) / SR
    sweep = bp(noise(n), 400, 1800) * np.clip(t / 0.06, 0, 1) * (t < 0.07)
    crack = bp(noise(n), 900, 2600) * np.exp(-np.clip(t - 0.07, 0, None) / 0.012) * (t >= 0.07)
    x = tame(lowpass(sweep * 0.3 + crack, 2800, 0.7), 8)
    return x / (np.abs(x).max() + 1e-9) * vel


@song('sketch_ch1_tamer_a')
def sketch_ch1_tamer_a(p=None):
    """A 魔族の儀式（前の曲を発展）：嬰ハのフリギア色の短調→嬰ニの短調・104・4拍子・16小節（約37秒）。皮の大太鼓の鼓動（ドッ・クン）、トレモロの弦の和音がふくらみ、金管の和音、獣のうなり。
    獣を操る魔族の、不気味で壮大な儀式
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（ナポリ）／ 9小節目から1音上
    【旋律】フィドル・見回りの角笛・ホルンの3つで（長い音の壮大な旋律）"""
    import make_bgm as OB
    P = [_tpc(c, 4) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _tp(C1T_MEL1, 4 - 12)
    mel = m1 + [(32 + q, _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        root = chord(cn, 2)[0]
        for beat in range(4):
            m.add('orgd', st + beat, p_hide_drum(0.6 if beat % 2 == 0 else 0.45)); m.add('orgd', st + beat + 0.28, p_frame_drum(0.3, True))
        m.add('orgd', st, OB.timpani(root, 0.45))
        for j, f in enumerate(cf[:3]): m.add('org2', st, OB.tremolo(f * 2, 3.95 * m.beat, 0.06 + 0.01 * (b % 4)), pan=(-0.4, 0.0, 0.4)[j])
        if b % 2 == 0: _brass_chord(m, st, chord(cn, 2), 7.6 * m.beat, 0.3)
        if b % 4 == 2: m.add('fx', st + 1, p_growl(1.4, 0.5), pan=rng.uniform(-0.5, 0.5))

    def double(m, q, f, l): _c1_layers(m, q, f, l, 1.0 if q < 32 else 1.1)
    cfg = dict(padwave='saw', padcut=1000, pad=0.15, leadwave='tri', lead=0.0, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], basswave='sq', bass=0.24, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.8, 4500), rev_level=1.6, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.4, fx=0.4, crash_bars=(8,))
    cfg.update(p or {})
    return image(104, 4, prog, mel, cfg, extra)


@song('sketch_ch1_tamer_b')
def sketch_ch1_tamer_b(p=None):
    """B 鞭と咆哮：ロの短調→嬰ハの短調・12/8（8分＝300、付点4分＝100）・16小節（約38秒）。獣の群れが駆ける 12/8。皮の大太鼓と枠太鼓の駆け足、獣使いの鞭が小節の終わりに、遠い獣の声。
    竪琴が3つずつ駆け、ねぐらのはじく弦（前の曲の音型）が付点で
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（ナポリ）／ 9小節目から1音上
    【旋律】フィドル・見回りの角笛・ホルンの3つで（付点4分が1拍）"""
    import make_bgm as OB
    P = [_tpc(c, 2) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _to128(_tp(C1T_MEL1, 2 - 12))
    mel = m1 + [(96 + q, _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        root = chord(cn, 2)[0]
        for q, v in ((0, 0.6), (6, 0.45)): m.add('orgd', st + q, p_hide_drum(v)); m.add('orgd', st + q, OB.timpani(root, 0.35))
        for q, v in ((2, 0.28), (3, 0.32), (5, 0.22), (8, 0.28), (9, 0.32), (11, 0.22)): m.add('orgd', st + q, p_frame_drum(v, q % 3 == 0), pan=0.25)
        for i in range(12): m.add('pluck', st + i, p_lyre(cf[i % 3] * 2, 0.4 if i % 3 == 0 else 0.28), pan=-0.3 if i % 2 else 0.3)
        for q, k in ((0, 1), (3, 1.5), (6, 1), (9, 2)): m.add('org2', st + q, OB.pizz(root * k, 0.4), pan=-0.15)
        if b % 2 == 1: m.add('fx', st + 10, p_whip(0.5), pan=rng.uniform(-0.4, 0.4))
        if b % 4 == 0: m.add('fx', st + 4, p_beast_howl(0.35), pan=rng.uniform(-0.6, 0.6))
        if b % 2 == 0: _brass_chord(m, st, chord(cn, 2), 23 * m.beat, 0.26)

    def double(m, q, f, l): _c1_layers(m, q, f, l, 1.0 if q < 96 else 1.1)
    cfg = dict(padwave='saw', padcut=1100, pad=0.15, leadwave='tri', lead=0.0, bass_pat=[(0, 2.8, 1), (3, 2.8, 1), (6, 2.8, 1), (9, 2.8, 1)], basswave='sq', bass=0.24, kicks=[0, 6], kick=0.35,
               claps=[], hat_step=0, hat=0.0, rev=(2.4, 5000), rev_level=1.5, dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.4, fx=0.4, crash_bars=(8,))
    cfg.update(p or {})
    return image(300, 12, prog, mel, cfg, extra)


@song('sketch_ch1_tamer_c')
def sketch_ch1_tamer_c(p=None):
    """C 魔獣の主：ホの短調→嬰ヘの短調・156・4拍子・16小節（約25秒）。いちばん速く激しい。はじく弦の8分が休まず、枠太鼓の16分、皮の大太鼓とティンパニが1・2拍半・3拍。
    8分で動く鋭い旋律。1章の最後のボスとして、獣の群れを従える魔族の主
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（ナポリ）／ 9小節目から1音上
    【旋律】フィドル・見回りの角笛・ホルンの3つで"""
    import make_bgm as OB
    P = [_tpc(c, -5) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _tp(C1T_MEL2, -5)
    mel = m1 + [(32 + q, _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        root = chord(cn, 2)[0]
        for q in (0, 1.5, 2): m.add('orgd', st + q, p_hide_drum(0.55)); m.add('orgd', st + q, OB.timpani(root, 0.3))
        for i in range(16): m.add('orgd', st + i * 0.25, p_frame_drum(0.28 if i % 4 == 2 else 0.15 if i % 2 == 0 else 0.09, False), pan=0.25)
        for i in range(8): m.add('pluck', st + i * 0.5, OB.pizz(root * (1, 1, 1.5, 1, 2, 1, 1.5, 1.335)[i], 0.45 if i % 2 == 0 else 0.35), pan=-0.2)
        for j, f in enumerate(cf[:3]): m.add('org2', st, OB.tremolo(f * 2, 3.95 * m.beat, 0.06), pan=(-0.4, 0.0, 0.4)[j])
        if b % 2 == 0: _brass_chord(m, st, chord(cn, 2), 7.6 * m.beat, 0.28)
        if b % 4 == 3: m.add('fx', st + 3, p_whip(0.45), pan=0.3)

    def double(m, q, f, l): _c1_layers(m, q, f, l, 1.0 if q < 32 else 1.1)
    cfg = dict(padwave='saw', padcut=1200, pad=0.15, leadwave='tri', lead=0.0, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], basswave='sq', bass=0.24, kicks=[0, 2], kick=0.35,
               claps=[], hat_step=0, hat=0.0, rev=(2.2, 5000), rev_level=1.4, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.4, fx=0.4, crash_bars=(8,))
    cfg.update(p or {})
    return image(156, 4, prog, mel, cfg, extra)


@song('bgm_boss_ch1_s12')
def bgm_boss_ch1_s12(p=None):
    """魔獣の主（1章ステージ12・獣のねぐらのボス「魔族の獣使い」。1章の最後のボス）：ホの短調→嬰ヘの短調・156・4拍子・36小節（約55秒）。試作C から仕上げた（2026-11-12）。
    獣のねぐら（ラのフリギア・116・部族の刻み）から2秒で切り替わり、いちばん速く激しくなる。獣の群れを従える魔族の主
    【進行と感情】
      号令 1〜4    i–i–♭II–V7：太鼓と鞭、見回りの角笛の低い呼び声
      主 5〜12     i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）：8分で動く鋭い旋律をフィドル・見回りの角笛・ホルンの3つで
      群れ 13〜20  ♭VImaj7–iv7–ii°7–V7–♭VImaj7–♭VII7–♭IIImaj7–V7/v（嬰ヘの短調の V）：太鼓が半分になり、長い音の旋律・金管の和音・獣のうなり
      主 21〜28    1音上（嬰ヘの短調）
      頂 29〜36    嬰ヘの短調で、大きく長い旋律（試作A の旋律）を全員で、下では刻みが休まない。B7（ホの短調の V）で頭へ
    【音色】1章の楽器：村のフィドル・見回りの角笛・枠太鼓・皮の大太鼓・獣のうなり・獣使いの鞭。前の曲から：はじく弦の8分。章の外：ティンパニ・ホルン・トロンボーン・トレモロの弦"""
    import make_bgm as OB
    P = [_tpc(c, -5) for c in P_AMIN]
    P2 = [_tpc(c, 2) for c in P]
    prog = ['Em', 'Em', 'F', 'B7'] + P + ['Cmaj7', 'Am7', 'F#m7b5', 'B7', 'Cmaj7', 'D7', 'Gmaj7', 'C#7'] + P2 + P2[:7] + ['B7']
    m1 = _tp(C1T_MEL2, -5)
    br = [(48, 'E5', 4), (52, 'C5', 4), (56, 'A4', 2), (58, 'C5', 2), (60, 'D#5', 4), (64, 'G5', 4), (68, 'F#5', 4), (72, 'D5', 2), (74, 'B4', 2), (76, 'E#5', 4)]
    top = [(112 + q, nn, l) for q, nn, l in _tp(C1T_MEL1, -3) if q < 28] + [(140, 'B4', 2), (142, 'D#5', 2)]
    mel = [(16 + q, nn, l) for q, nn, l in m1] + br + [(80 + q, _tpn(nn, 2), l) for q, nn, l in m1] + top
    call = [(0, 'E3', 1.5), (1.5, 'G3', 0.5), (2, 'B3', 2), (4, 'A3', 1), (5, 'G3', 1), (6, 'F3', 2), (8, 'E3', 1.5), (9.5, 'G3', 0.5), (10, 'B3', 1), (11, 'D4', 1), (12, 'D#4', 4)]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2 if b < 20 else 3 if b < 28 else 4
        root = chord(cn, 2)[0]
        for q in ((0, 1.5, 2) if sec != 2 else (0, 2)): m.add('orgd', st + q, p_hide_drum(0.55)); m.add('orgd', st + q, OB.timpani(root, 0.3))
        for i in range(16 if sec != 2 else 8):
            stp = 0.25 if sec != 2 else 0.5
            m.add('orgd', st + i * stp, p_frame_drum(0.28 if (i * stp) % 1 == 0.5 else 0.15 if (i * stp) % 0.5 == 0 else 0.09, False), pan=0.25)
        for i in range(8): m.add('pluck', st + i * 0.5, OB.pizz(root * (1, 1, 1.5, 1, 2, 1, 1.5, 1.335)[i], (0.45 if i % 2 == 0 else 0.35) * (0.7 if sec == 2 else 1)), pan=-0.2)
        for j, f in enumerate(cf[:3]): m.add('org2', st, OB.tremolo(f * 2, 3.95 * m.beat, 0.06 if sec != 2 else 0.08), pan=(-0.4, 0.0, 0.4)[j])
        if b % 2 == 0: _brass_chord(m, st, chord(cn, 2), 7.6 * m.beat, 0.28 if sec != 2 else 0.36)
        if b % 4 == 3 or sec == 0: m.add('fx', st + 3, p_whip(0.45), pan=0.3)
        if sec == 2 and b % 2 == 1: m.add('fx', st + 1, p_growl(1.4, 0.55), pan=rng.uniform(-0.5, 0.5))
        if b == 0:
            for q, nn, l in call: m.add('org2', q, v_patrol_horn(hz(nn), l * m.beat * 0.95, 0.75), pan=0.2)

    def double(m, q, f, l): _c1_layers(m, q, f, l, 1.0 if q < 48 else 1.15 if q < 80 else 1.05 if q < 112 else 1.2)
    cfg = dict(padwave='saw', padcut=1200, pad=0.15, leadwave='tri', lead=0.0, bass_pat=[(q * 0.5, 0.45, 1) for q in range(8)], basswave='sq', bass=0.24, kicks=[0, 2], kick=0.35,
               claps=[], hat_step=0, hat=0.0, rev=(2.2, 5000), rev_level=1.4, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.4, fx=0.4, crash_bars=(4, 20, 28))
    cfg.update(p or {})
    m, x = image(156, 4, prog, mel, cfg, extra)
    return m, _level_sections(m, x, [0, 4, 12, 20, 28])


# ━━━━━━━━━━ 2章（エルフの森）を新しい作り方で作り直す（2026-11-12 開発者：「御伽噺のような雰囲気に、現実でも聞き馴染みのある自然の音を入れて欲しい」）━━━━━━━━━━
# 2章：森の外の草原・花の丘・河原・浅瀬の渡し → 苔の森・森の小道・樹上の見張り台 → 樹上の里 → 巨木の回廊・光る苔の森・世界樹の根 → 世界樹。エルフの国（魔法の国）
# 御伽噺：絵本を読み聞かせるような木管（オーボエが語り手、ファゴットが低く、木の笛）、ハープ、はじく弦。ただし全部の章をシリアスに（短調、暗い御伽噺・グリム童話のように）
# 自然の音（聞き馴染みのある物）：小川のせせらぎ（泡の音）・小鳥のさえずり・カッコウ・キツツキ・蛙・コオロギ・フクロウ・葉ずれの風。場所に合う所だけで使う（河原に蛙と小川、夜の光る森にコオロギとフクロウ）
def v_story_oboe(f, dur, vel=1.0):
    """語り手のオーボエ：絵本を読み聞かせるような、二枚のリードの鼻にかかった細い音。少し哀しい。2026-11-12 開発者「少し高い」→ E5 まで・暗く・やわらかく立ち上がる（ほかの楽器と溶け合うように）"""
    while f > hz('E5'): f /= 2
    n = int((dur + 0.4) * SR); t = np.arange(n) / SR
    vib = 1 + 0.005 * np.sin(2 * np.pi * 5.4 * t) * np.clip((t - 0.25) / 0.4, 0, 1)
    x = saw(f * vib, n) * 0.7 + square(f * vib, n, 0.3) * 0.3
    y = bp(x, 800, 1400) * 0.8 + bp(x, 350, 750) * 0.6 + lowpass(x, 600, 0.7) * 0.3   # 二枚のリードの鼻にかかった響き（暗めに）
    y = lowpass(y, 2000, 0.7) + bp(noise(n), 900, 2000) * 0.015
    y = tame(y, 9)
    return y / (np.abs(y).max() + 1e-9) * adsr(n, 0.12, 0.3, 0.9, 0.3, dur) * vel


def v_bassoon(f, dur, vel=1.0):
    """ファゴット：低く、木のうつろな、少しとぼけた二枚リード。暗い御伽噺の低い声（D4 まで）"""
    while f > hz('D4'): f /= 2
    n = int((dur + 0.4) * SR); t = np.arange(n) / SR
    x = saw(f, n) * 0.6 + square(f, n, 0.42) * 0.4
    y = bp(x, 300, 700) * 1.0 + bp(x, 1000, 1500) * 0.3 + lowpass(x, 250, 0.7) * 0.4
    y = tame(lowpass(y, 1800, 0.7), 6)
    return y / (np.abs(y).max() + 1e-9) * adsr(n, 0.05, 0.25, 0.85, 0.2, dur) * vel


def v_wood_flute(f, dur, vel=1.0):
    """エルフの木の笛：木をくり抜いた笛。吹き始めに「フッ」と息が立ち、やわらかい（12章の雲の笛より低く、木の音）。2026-11-12 開発者「少し高い」→ E5 まで・息を弱く"""
    while f > hz('E5'): f /= 2
    n = int((dur + 0.4) * SR); t = np.arange(n) / SR
    vib = 1 + 0.004 * np.sin(2 * np.pi * 5.0 * t) * np.clip((t - 0.3) / 0.4, 0, 1)
    ph = 2 * np.pi * np.cumsum(f * vib) / SR
    x = np.sin(ph) + 0.3 * np.sin(2 * ph) + 0.12 * np.sin(3 * ph)
    chiff = bp(noise(n), f * 1.5, min(f * 5, 3000)) * np.exp(-t / 0.04) * 0.2
    y = lowpass(x + chiff + bp(noise(n), f, min(f * 3, 2500)) * 0.04, 1900, 0.7)
    y = tame(y, 9)
    return y / (np.abs(y).max() + 1e-9) * adsr(n, 0.1, 0.2, 0.88, 0.3, dur) * vel


def p_concert_harp(f, vel=1.0, dur=2.5):
    """ハープ：御伽噺の始まりのような、まるく長く響く弦（1章の竪琴より大きく、胴が深い。A5 まで）"""
    while f > hz('A5'): f /= 2
    n = int(dur * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * f * t) * np.exp(-t / 0.9) + np.sin(2 * np.pi * 2 * f * t) * np.exp(-t / 0.4) * 0.35 + np.sin(2 * np.pi * 3 * f * t) * np.exp(-t / 0.15) * 0.12
    x += bp(noise(n), f, min(f * 4, 3000)) * np.exp(-t / 0.005) * 0.2
    x = tame(lowpass(x, 2200, 0.7), 9)
    x[:96] *= np.linspace(0, 1, 96)
    return x / (np.abs(x).max() + 1e-9) * vel


def _harp_gliss(m, track, q, tones, up=True, step=0.125, vel=0.4, pan=0.3):
    """ハープのグリッサンド（和音の音を順に、絵本の頁をめくるように）"""
    seq = tones if up else tones[::-1]
    for i, f in enumerate(seq): m.add(track, q + i * step, p_concert_harp(f, vel * (0.7 + 0.3 * i / max(1, len(seq) - 1))), pan=pan)


def v_elf_whisper(f, dur, vel=1.0, vowel='u'):
    """エルフのささやき合唱：息の多い、やわらかいアルトの声。森の奥から聞こえるよう（12章の精霊の歌声より低く、ささやく）"""
    n = int((dur + 0.6) * SR); t = np.arange(n) / SR
    x = sum(saw(f * d * (1 + 0.003 * np.sin(2 * np.pi * (4.8 + i * 0.5) * t + i)), n) for i, d in enumerate((0.996, 1.0, 1.005))) / 3
    fm = {'u': ((280, 420), (650, 900)), 'o': ((420, 600), (800, 1050)), 'a': ((650, 950), (1100, 1400))}[vowel]
    y = bp(x, *fm[0]) * 0.8 + bp(x, *fm[1]) * 0.35 + bp(noise(n), fm[0][0], fm[1][1]) * 0.25   # 息が多い
    y = tame(y, 8)
    return y / (np.abs(y).max() + 1e-9) * adsr(n, 0.5, 0.4, 0.9, 0.6, dur) * vel


def harm_elf(m, track, q, f, tones, dur, vel=1.0, vowel='u'):
    """エルフのささやき合唱を3声で（2026-11-12 開発者「もう少し大きく」→ 声を3つにして大きく。楽器どうしをつなぐ糊になる）"""
    a = _tone_below(f, tones); b = _tone_below(a, tones); sec = 1 / m.beat
    m.add(track, q, v_elf_whisper(f, dur, 0.85 * vel, vowel), pan=0.3)
    m.add(track, q + 0.015 * sec, v_elf_whisper(a, dur, 0.8 * vel, vowel), pan=-0.3)
    m.add(track, q + 0.025 * sec, v_elf_whisper(b, dur, 0.75 * vel, 'o' if vowel != 'o' else 'u'), pan=0.0)


def p_wood_chimes(vel=1.0):
    """木の風鈴：枝に吊るした乾いた木の管が、風でからころ触れ合う（金属の鈴より低く、刺さらない）"""
    n = int(1.2 * SR); x = np.zeros(n)
    for i in range(rng.integers(3, 6)):
        k = int(rng.uniform(0, 0.6) * SR); m_ = int(0.5 * SR); t = np.arange(m_) / SR
        f = rng.choice([392, 440, 523, 587, 659])
        h = (np.sin(2 * np.pi * f * t) + 0.3 * np.sin(2 * np.pi * f * 2.76 * t) * np.exp(-t / 0.03)) * np.exp(-t / 0.12)
        x[k:k + m_] += h[:n - k] * rng.uniform(0.5, 1.0)
    return tame(lowpass(x, 2200, 0.7), 8) / (np.abs(x).max() + 1e-9) * vel


# ── 自然の音（聞き馴染みのある物）──
def p_brook(dur, vel=1.0):
    """小川のせせらぎ：石の間を流れる水と、ぽこぽこ弾ける小さな泡（「サー」という雑音だけにならないよう、泡の音を主に）。始めと終わりを3秒でぼかす"""
    n = int(dur * SR); t = np.arange(n) / SR
    x = lowpass(noise(n), 900, 0.7) * 0.15 * (1 + 0.3 * lp(noise(n), 1.0, 2) * 30)
    i = 0
    while True:
        i += int(rng.exponential(0.035) * SR) + 1
        if i >= n - int(0.06 * SR): break
        m_ = int(rng.uniform(0.02, 0.05) * SR); tt = np.arange(m_) / SR
        f0 = rng.uniform(350, 1100)
        bub = np.sin(2 * np.pi * np.cumsum(f0 * (1 + 2.5 * tt / tt[-1])) / SR) * np.exp(-tt / (tt[-1] / 3)) * rng.uniform(0.2, 1.0)
        x[i:i + m_] += bub * 0.25
    x = tame(lowpass(x, 2500, 0.7), 10) * _edge(n, t, dur)
    return x / (np.abs(x).max() + 1e-9) * vel


def p_songbird(vel=1.0):
    """小鳥のさえずり：短い笛のような声を3〜5つ。高すぎないよう低めの小鳥に（1.2〜2.4kHz）"""
    n = int(1.2 * SR); x = np.zeros(n); q = 0.0
    for _ in range(rng.integers(3, 6)):
        d = rng.uniform(0.06, 0.15); m_ = int(d * SR); tt = np.arange(m_) / SR
        f = rng.uniform(1200, 1900) * (1 + rng.uniform(-0.3, 0.4) * tt / d) * (1 + 0.04 * np.sin(2 * np.pi * rng.uniform(25, 45) * tt))
        s = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.sin(np.pi * tt / d)
        k = int(q * SR); x[k:k + m_] += s[:n - k]; q += d + rng.uniform(0.03, 0.12)
        if q > 1.0: break
    return tame(lowpass(x, 2600, 0.7), 6) / (np.abs(x).max() + 1e-9) * vel


def p_cuckoo(vel=1.0, hi='E5', lo='C5'):
    """カッコウ：森の奥から「カッ・コー」（3度下がる2つの音）。御伽噺の森の時計のような声"""
    n = int(0.9 * SR); x = np.zeros(n)
    for k0, nn, d in ((0.0, hi, 0.18), (0.26, lo, 0.32)):
        m_ = int(d * SR); tt = np.arange(m_) / SR; f = hz(nn) * (1 - 0.02 * tt / d)
        ph = 2 * np.pi * np.cumsum(f) / SR
        s = (np.sin(ph) + 0.25 * np.sin(2 * ph)) * np.sin(np.pi * np.clip(tt / d, 0, 1)) ** 0.7
        k = int(k0 * SR); x[k:k + m_] += s
    return lowpass(x, 1800, 0.7) / (np.abs(x).max() + 1e-9) * vel


def p_woodpecker(vel=1.0):
    """キツツキ：遠くの木をコココッと叩く"""
    n = int(0.6 * SR); x = np.zeros(n)
    for i in range(10):
        k = int(i * 0.045 * SR); m_ = int(0.03 * SR); tt = np.arange(m_) / SR
        x[k:k + m_] += (np.sin(2 * np.pi * 620 * tt) * 0.5 + bp(noise(m_), 500, 1600)) * np.exp(-tt / 0.006) * (1 - 0.05 * i)
    return tame(lowpass(x, 2200, 0.7), 6) / (np.abs(x).max() + 1e-9) * vel


def p_frog(vel=1.0):
    """蛙：河原の蛙がゲコゲコ"""
    n = int(0.5 * SR); x = np.zeros(n)
    for k0 in (0.0, 0.18):
        m_ = int(0.12 * SR); tt = np.arange(m_) / SR
        pulse = (np.sin(2 * np.pi * 32 * tt) > 0.2) * 1.0
        s = (saw(rng.uniform(170, 210), m_) * pulse)
        s = bp(s, 300, 1400) * np.sin(np.pi * tt / tt[-1])
        k = int(k0 * SR); x[k:k + m_] += s
    return tame(lowpass(x, 1800, 0.7), 6) / (np.abs(x).max() + 1e-9) * vel


def p_crickets(dur, vel=1.0):
    """コオロギ：夜の草むらで、リリリと鳴き続ける（耳に刺さらないよう、低めで小さく）。始めと終わりを3秒でぼかす"""
    n = int(dur * SR); t = np.arange(n) / SR
    chirp = (np.sin(2 * np.pi * 22 * t) > 0.3) * ((t * 1.6) % 1 < 0.45)
    x = np.sin(2 * np.pi * 2300 * t) * chirp * (0.8 + 0.2 * np.sin(2 * np.pi * 0.3 * t))
    x = lowpass(x, 2600, 0.7) * _edge(n, t, dur)
    return tame(x, 10) / (np.abs(x).max() + 1e-9) * vel


def p_owl(vel=1.0):
    """フクロウ：夜の森の「ホー、ホッホー」（低くやわらかく）"""
    n = int(1.6 * SR); x = np.zeros(n)
    for k0, d in ((0.0, 0.45), (0.7, 0.18), (0.95, 0.5)):
        m_ = int(d * SR); tt = np.arange(m_) / SR
        f = 380 * (1 + 0.05 * np.sin(np.pi * tt / d))
        s = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.sin(np.pi * tt / d) ** 1.2 + bp(noise(m_), 300, 800) * 0.05
        k = int(k0 * SR); x[k:k + m_] += s
    return lowpass(x, 1200, 0.7) / (np.abs(x).max() + 1e-9) * vel


def p_breeze(dur, vel=1.0):
    """森の風：梢の葉がさやさや鳴る、やわらかい風（始めと終わりを3秒でぼかす）"""
    n = int(dur * SR); t = np.arange(n) / SR
    sw = 0.5 + 0.5 * np.sin(2 * np.pi * t / 9.0 + rng.uniform(0, 6.3))
    x = bp(noise(n), 500, 1800) * (0.3 + sw) * (1 + 0.25 * lp(noise(n), 8, 2) * 20)
    x = tame(lowpass(x, 2200, 0.7), 10) * _edge(n, t, dur)
    return x / (np.abs(x).max() + 1e-9) * vel


ELF_A_NAMES = ['Bm', 'G', 'D', 'A', 'Bm', 'Em', 'G', 'F#']
ELF_C_NAMES = ['G', 'A', 'F#m', 'Bm', 'Em', 'A', 'D', 'F#']
C2_ELF_MEL = [(0, 'F#5', 2), (2, 'E5', 1), (3, 'D5', 2), (5, 'B4', 1), (6, 'A4', 2), (8, 'D5', 1), (9, 'C#5', 3),
              (12, 'D5', 2), (14, 'E5', 1), (15, 'F#5', 2), (17, 'G5', 1), (18, 'F#5', 2), (20, 'E5', 1), (21, 'C#5', 3),
              (24, 'B4', 2), (26, 'C#5', 1), (27, 'D5', 2), (29, 'F#5', 1), (30, 'E5', 2), (32, 'D5', 1), (33, 'B4', 3),
              (36, 'D5', 2), (38, 'B4', 1), (39, 'G4', 2), (41, 'B4', 1), (42, 'A#4', 3), (45, 'C#5', 3)]   # 前の「森の舞」の旋律


@song('sketch_ch2_instruments')
def sketch_ch2_instruments(p=None):
    """2章の楽器の紹介（御伽噺の森。2回目）：ロの短調・3拍子・120・18小節。2026-11-12 開発者「オーボエ・木の笛が少し高い」「囁き合唱をもう少し大きく」「自然の音は鳥の囀りとフクロウぐらいで。多すぎるとややこしい」
    「音は調和をとるように。それぞれの我が強いとエルフらしくなくなる」→ オーボエと木の笛を E5 までにして暗くやわらかく、合唱を3声で大きく、自然の音は小鳥とフクロウだけ、響きを深くして溶け合わせる。
    2小節ずつ：ハープ → 語り手のオーボエ → ファゴット → エルフの木の笛 → エルフのささやき合唱（3声）→ 木の風鈴とはじく弦 → 小鳥 → フクロウ、最後の2小節で一緒に（合唱が下で全部をつなぐ）"""
    import make_bgm as OB
    prog = (ELF_A_NAMES + ELF_A_NAMES + ELF_C_NAMES)[:18]
    mel = []

    def extra(m, b, st, cf, cn):
        tones = [f * 2 for f in cf] + [f * 4 for f in cf]
        if b == 0: _harp_gliss(m, 'org2', st, tones, True, 0.15, 0.5)
        if b == 1: _harp_gliss(m, 'org2', st, tones, False, 0.15, 0.5)
        if b == 2: [m.add('org1', st + q, v_story_oboe(hz(nn), l * m.beat * 0.95, 0.7), pan=0.1) for q, nn, l in ((0, 'F#4', 2), (2, 'E4', 1), (3, 'D4', 2), (5, 'B3', 1))]
        if b == 4: [m.add('org1', st + q, v_bassoon(hz(nn), l * m.beat * 0.95, 0.7), pan=-0.1) for q, nn, l in ((0, 'B2', 2), (2, 'D3', 1), (3, 'F#3', 2), (5, 'E3', 1))]
        if b == 6: [m.add('org1', st + q, v_wood_flute(hz(nn), l * m.beat * 0.95, 0.7), pan=0.2) for q, nn, l in ((0, 'D4', 2), (2, 'E4', 1), (3, 'F#4', 2), (5, 'A4', 1))]
        if b == 8: harm_elf(m, 'org2', st, cf[1] * 2, cf, 5.8 * m.beat, 1.0)
        if b == 10:
            for k in range(2): m.add('org2', st + k * 3, p_wood_chimes(0.5), pan=rng.uniform(-0.5, 0.5))
            for k in range(6): m.add('pluck', st + k, OB.pizz(cf[k % 3], 0.4), pan=-0.2)
        if b == 12: m.add('fx', st, p_songbird(0.45), pan=0.5); m.add('fx', st + 3, p_songbird(0.4), pan=-0.4)
        if b == 14: m.add('fx', st, p_owl(0.8), pan=0.3)
        if b >= 16:
            for i, k in enumerate((0, 1, 2, 1, 2, 1)): m.add('org2', st + i * 0.5, p_concert_harp(cf[k] * 2, 0.3), pan=0.3)
            m.add('org1', st, v_story_oboe(cf[2] * 2, 2.9 * m.beat, 0.45), pan=0.1); m.add('org1', st, v_bassoon(cf[0], 2.9 * m.beat, 0.4), pan=-0.1)
            harm_elf(m, 'org2', st, cf[1] * 2, cf, 2.9 * m.beat, 0.9)

    cfg = dict(padwave='tri', padcut=1000, pad=0.0, leadwave='tri', lead=0.0, bass_pat=[(0, 2.8, 1)], basswave='sq', bass=0.0, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 4500), rev_level=2.0, org1=0.45, org2=0.45, orgd=0.45, pluck=0.45, fx=1.0, crash_bars=())
    cfg.update(p or {})
    return image(120, 3, prog, mel, cfg, extra)


@song('sketch_ch2_tale')
def sketch_ch2_tale(p=None):
    """イメージ「森の舞」（2回目。2章の基本の曲の候補・ステージ5〜7）：ロの短調・3拍子・138・24小節（約31秒）。前の曲の旋律（C2_ELF_MEL）を、暗い御伽噺の読み聞かせのように。
    2026-11-12 開発者の注文で直した：オーボエと木の笛は旋律を1オクターブ下で（A♯3〜G4）、ささやき合唱を3声で大きく（毎小節、和音を長く支える糊に）、自然の音は小鳥とフクロウだけ、
    ハープとはじく弦は小さく丸く、響きを深くして全部を溶け合わせる（1つの楽器だけが目立たない＝エルフらしい調和）
    【進行】前の曲のまま（i–♭VI–♭III–♭VII–i–iv–♭VI–V。2小節ずつ）"""
    import make_bgm as OB
    prog = ['Bm', 'Bm', 'G', 'F#'] + [ELF_A_NAMES[b // 2] for b in range(16)] + ['Em', 'G', 'F#', 'F#']
    mel = [(12 + q, nn, l) for q, nn, l in C2_ELF_MEL]

    def extra(m, b, st, cf, cn):
        m.add('pluck', st, OB.pizz(cf[0], 0.35), pan=-0.15)
        for q, k in ((1, 1), (1.5, 2), (2, 1), (2.5, 2)): m.add('org2', st + q, p_concert_harp(cf[k] * 2, 0.28 if q % 1 == 0 else 0.2), pan=0.3)
        harm_elf(m, 'org2', st, cf[1] * 2 if cf[1] * 2 < hz('D5') else cf[1], cf, 2.95 * m.beat, 0.75 if 4 <= b < 20 else 0.95)
        if b in (0, 20): _harp_gliss(m, 'org2', st, [f * 2 for f in cf] + [f * 4 for f in cf], True, 0.12, 0.35)
        if 4 <= b < 20 and b % 4 == 1: m.add('org1', st + 1, v_bassoon(cf[0], 1.9 * m.beat, 0.35), pan=-0.2)
        if b >= 20: m.add('org1', st, v_wood_flute(cf[2] * 2, 2.9 * m.beat, 0.35), pan=0.25)
        if b % 8 == 2: m.add('org2', st + 1, p_wood_chimes(0.3), pan=rng.uniform(-0.5, 0.5))
        if b == 0:
            for q, fn, v, pn in ((4, p_songbird, 0.3, 0.6), (40, p_songbird, 0.25, -0.6), (63, p_owl, 0.4, 0.4)):
                m.add('fx', q, fn(v), pan=pn)

    def double(m, q, f, l):
        d = l * m.beat * 0.95
        m.add('org1', q, v_story_oboe(f / 2, d, 0.55), pan=0.1)
        if q >= 36: m.add('org1', q, v_wood_flute(f / 2, d, 0.3), pan=0.3)
    cfg = dict(padwave='tri', padcut=900, pad=0.25, leadwave='tri', lead=0.0, bass_pat=[(0, 2.8, 1)], basswave='sq', bass=0.16, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.2, 4500), rev_level=2.0, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.45, fx=0.45, crash_bars=())
    cfg.update(p or {})
    m, x = image(138, 3, prog, mel, cfg, extra)
    return m, _level_sections(m, x, [0, 4, 20], 3)

def _tone_above(f, tones, min_semi=2):
    """和音の音の中で、f より min_semi 半音以上高い、いちばん近い音"""
    cands = [t * 2 ** k for t in tones for k in range(-5, 4)]
    lim = f * 2 ** (min_semi / 12)
    return min(c for c in cands if c > lim)


def harm_elf5(m, track, q, f, tones, dur, vel=1.0, vowel='u'):
    """エルフのささやき合唱を5声で、やりすぎるくらいハモらせる（2026-11-12 開発者「合唱だけもっとハモらせて。少しやりすぎるくらいまで」）：
    上に3度（和音の音。E5 まで）、旋律、その下に和音の音を2つ、さらに下に低い声。声ごとに左右と歌い出しを少しずつずらす"""
    a = _tone_below(f, tones); b = _tone_below(a, tones); lo = _tone_below(b, tones); up = _tone_above(f, tones)
    sec = 1 / m.beat
    if up <= hz('E5'): m.add(track, q + 0.02 * sec, v_elf_whisper(up, dur, 0.5 * vel, 'o'), pan=0.45)
    m.add(track, q, v_elf_whisper(f, dur, 0.75 * vel, vowel), pan=0.15)
    m.add(track, q + 0.012 * sec, v_elf_whisper(a, dur, 0.7 * vel, vowel), pan=-0.2)
    m.add(track, q + 0.025 * sec, v_elf_whisper(b, dur, 0.65 * vel, 'o' if vowel != 'o' else 'u'), pan=-0.45)
    m.add(track, q + 0.018 * sec, v_elf_whisper(lo, dur, 0.55 * vel, 'o'), pan=0.3)


def _c2_bed(m, st, cf, beats, choir=0.8, harp=1.0, pizz=1.0, arp=None):
    """2章の伴奏の土台：はじく弦（1拍目）・ハープの分散和音（小さく丸く）・5声のささやき合唱（和音を長く支える糊）"""
    import make_bgm as OB
    m.add('pluck', st, OB.pizz(cf[0], 0.35 * pizz), pan=-0.15)
    for q, k in (arp or [(i * 0.5, (1, 2)[i % 2]) for i in range(1, int(beats * 2))]): m.add('org2', st + q, p_concert_harp(cf[k] * 2, (0.26 if q % 1 == 0 else 0.18) * harp), pan=0.3)
    if choir: harm_elf5(m, 'org2', st, cf[1] * 2 if cf[1] * 2 <= hz('D5') else cf[1], cf, (beats - 0.05) * m.beat, choir)


C2_RIVER_MEL = [(0, 'B4', 1), (1, 'D5', 1), (2, 'E5', 2), (4, 'F#5', 1), (5, 'E5', .5), (5.5, 'D5', .5), (6, 'A4', 2),
                (8, 'G4', 1), (9, 'A4', 1), (10, 'B4', 1), (11, 'E5', 1), (12, 'D5', 2), (14, 'A4', 2),
                (16, 'E4', 1), (17, 'G4', 1), (18, 'B4', 2), (20, 'C#5', 1), (21, 'B4', .5), (21.5, 'A4', .5), (22, 'E4', 2),
                (24, 'G4', 1), (25, 'E4', 1), (26, 'C4', 2), (28, 'D#4', 2), (30, 'F#4', 2)]   # 前の「河原の流れ」の旋律と答え
C2_RIVER_B = [(0, 'G4', 2), (2, 'B4', 2), (4, 'A4', 2), (6, 'F#4', 2), (8, 'D5', 2), (10, 'B4', 2), (12, 'E5', 4),
              (16, 'C5', 2), (18, 'E5', 2), (20, 'D5', 2), (22, 'A4', 2), (24, 'G4', 2), (26, 'F#4', 1), (27, 'A4', 1), (28, 'D#5', 4)]


@song('sketch_ch2_redo1_meadow')
def sketch_ch2_redo1_meadow(p=None):
    """【1回目。開発者「雰囲気がそれぞれ似ている。場所に合わせて」で使わない】河原の流れ（2章ステージ1〜4・森の外の草原・花の丘・河原・浅瀬の渡し）：ハのドリア・104・4拍子・28小節（約65秒）。前の曲（ミのドリア・112）の旋律をハへ移した（1章の砂浜がホのドリアになったので分けた）。
    【感情】エルフの国の入口。絵本の最初の頁のような、静かで少し寂しい草原と川辺
    【進行】i–♭VII–♭VI–♭VII–i–IV–♭VI–V ／ ♭VI–♭VII–v–i–iv–♭VII–♭VI–V（ドリアの IV＝F の長和音がやわらかな光）
      前奏 1〜4  ハープが16分で水のように流れ、合唱の和音
      草原 5〜12 木の笛が前の旋律、オーボエが低く答える
      川辺 13〜20 和音が変わり、ささやき合唱が新しい旋律を5声でハモって歌う。ファゴットが下で
      草原 21〜28 旋律が戻り、木の笛とオーボエが一緒に。V（G）から頭へ
    【音色】2章の楽器：ハープ・木の笛・語り手のオーボエ・ファゴット・ささやき合唱（5声）・はじく弦・小鳥のさえずり（ときどき）"""
    A = [_tpc(c, -4) for c in ['Em', 'D', 'C', 'D', 'Em', 'A', 'C', 'B']]
    C = [_tpc(c, -4) for c in ['C', 'D', 'Bm', 'Em', 'Am', 'D', 'C', 'B']]
    prog = A[:4] + A + C + A
    mel = [(16 + q, nn, l) for q, nn, l in _tp(C2_RIVER_MEL, -4)] + [(80 + q, nn, l) for q, nn, l in _tp(C2_RIVER_MEL, -4)]
    bmel = [(48 + q, nn, l) for q, nn, l in _tp(C2_RIVER_B, -4)]
    flow = [(i * 0.25, (0, 1, 2, 1)[i % 4]) for i in range(16)]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2 if b < 20 else 3
        _c2_bed(m, st, cf, 4, 0.7 if sec != 2 else 0.4, 0.8, 1.0, flow)
        if sec == 2 and b % 2 == 0: m.add('org1', st, v_bassoon(cf[0], 7.6 * m.beat, 0.4), pan=-0.2)
        if b == 0:
            for q, nn, l in bmel: harm_elf5(m, 'org1', q, hz(nn), chord(prog[int(q // 4)]), l * m.beat * 0.95, 1.0, 'u')
            for q, pn in ((6, 0.6), (38, -0.5), (70, 0.5), (102, -0.6)): m.add('fx', q, p_songbird(0.3), pan=pn)

    def double(m, q, f, l):
        d = l * m.beat * 0.95
        if q < 32 or 80 <= q < 96: m.add('org1', q, v_wood_flute(f, d, 0.55 if q < 32 else 0.45), pan=0.2)
        else: m.add('org1', q, v_story_oboe(f, d, 0.55), pan=0.1)
        if q >= 80: m.add('org1', q, v_story_oboe(f / 2, d, 0.3), pan=-0.1)
    cfg = dict(padwave='tri', padcut=900, pad=0.22, leadwave='tri', lead=0.0, bass_pat=[(0, 3.8, 1)], basswave='sq', bass=0.16, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 4500), rev_level=2.0, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.45, fx=0.45, crash_bars=())
    cfg.update(p or {})
    m, x = image(104, 4, prog, mel, cfg, extra)
    return m, _level_sections(m, x, [0, 4, 12, 20])


@song('sketch_ch2_redo1_base')
def sketch_ch2_redo1_base(p=None):
    """【1回目。開発者「雰囲気がそれぞれ似ている。場所に合わせて」で使わない】森の舞（2章の基本の曲・ステージ5〜7 苔の森の入口・森の小道・樹上の見張り台）：ロの短調・3拍子・138・44小節（約57秒）。前の曲の旋律（C2_ELF_MEL）を、暗い御伽噺の読み聞かせのように（イメージ sketch_ch2_tale から）。
    【感情】エルフの森の奥へ。気品のある、少し怖い御伽噺
    【進行】i–♭VI–♭III–♭VII–i–iv–♭VI–V（前の曲のまま。2小節ずつ）
      前奏 1〜4   ハープのグリッサンドで頁がめくれる
      語り 5〜20  語り手のオーボエが旋律（1オクターブ下）、ファゴットが答える
      合唱 21〜36 ささやき合唱が同じ旋律を5声でハモって歌う（やりすぎるくらい）。木の笛が上で長い音を
      語り 37〜44 旋律の前半を、オーボエと木の笛で。V（F♯）から頭へ
    【音色】2章の楽器：ハープ・語り手のオーボエ・ファゴット・木の笛・ささやき合唱（5声）・はじく弦・木の風鈴・小鳥とフクロウ（ときどき）"""
    prog = ['Bm', 'Bm', 'G', 'F#'] + [ELF_A_NAMES[b // 2] for b in range(16)] * 2 + [ELF_A_NAMES[b // 2] for b in range(6)] + ['F#', 'F#']
    mel = [(12 + q, nn, l) for q, nn, l in C2_ELF_MEL] + [(108 + q, nn, l) for q, nn, l in C2_ELF_MEL if q < 18]
    cmel = [(60 + q, nn, l) for q, nn, l in C2_ELF_MEL]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 20 else 2 if b < 36 else 3
        _c2_bed(m, st, cf, 3, 0.75 if sec != 2 else 0.35, 0.9, 1.0, [(1, 1), (1.5, 2), (2, 1), (2.5, 2)])
        if b in (0, 36): _harp_gliss(m, 'org2', st, [f * 2 for f in cf] + [f * 4 for f in cf], True, 0.12, 0.35)
        if sec == 1 and b % 4 == 1: m.add('org1', st + 1, v_bassoon(cf[0], 1.9 * m.beat, 0.35), pan=-0.2)
        if sec == 2 and b % 2 == 0: m.add('org1', st, v_wood_flute(cf[2] * 4 if cf[2] * 4 <= hz('E5') else cf[2] * 2, 5.8 * m.beat, 0.3), pan=0.3)
        if b % 8 == 2: m.add('org2', st + 1, p_wood_chimes(0.3), pan=rng.uniform(-0.5, 0.5))
        if b == 0:
            for q, nn, l in cmel: harm_elf5(m, 'org1', q, hz(nn) / 2, chord(prog[int(q // 3)]), l * m.beat * 0.95, 1.0, 'u')
            for q, fn, v, pn in ((4, p_songbird, 0.3, 0.6), (52, p_songbird, 0.25, -0.6), (100, p_owl, 0.4, 0.4)): m.add('fx', q, fn(v), pan=pn)

    def double(m, q, f, l):
        d = l * m.beat * 0.95
        m.add('org1', q, v_story_oboe(f / 2, d, 0.55), pan=0.1)
        if q >= 108: m.add('org1', q, v_wood_flute(f / 2, d, 0.3), pan=0.3)
    cfg = dict(padwave='tri', padcut=900, pad=0.22, leadwave='tri', lead=0.0, bass_pat=[(0, 2.8, 1)], basswave='sq', bass=0.16, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.2, 4500), rev_level=2.0, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.45, fx=0.45, crash_bars=())
    cfg.update(p or {})
    m, x = image(138, 3, prog, mel, cfg, extra)
    return m, _level_sections(m, x, [0, 4, 20, 36], 3)


C2_TREE_MEL = [(0, 'A4', 1), (1, 'D5', 1), (2, 'F#5', 1), (3, 'E5', 1), (4, 'C#5', 2), (6, 'A4', 2),
               (8, 'B4', 1), (9, 'D5', 1), (10, 'F#5', 1.5), (11.5, 'E5', .5), (12, 'D5', 2), (14, 'B4', 2),
               (16, 'A4', 1), (17, 'D5', 1), (18, 'F#5', 1), (19, 'A5', 1), (20, 'G5', 2), (22, 'D5', 2),
               (24, 'E5', 1), (25, 'G5', 1), (26, 'F#5', 1), (27, 'D5', 1), (28, 'C#5', 2), (30, 'E5', 2)]   # 前の「梢の暮らし」の旋律（レの長調）


def _to_minor_d(mel):
    """レの長調の旋律をニの短調へ：F♯→F・B→B♭（A の長和音の所の C♯ は残す）"""
    return [(q, nn.replace('F#', 'F').replace('B4', 'Bb4').replace('B5', 'Bb5'), l) for q, nn, l in mel]


@song('sketch_ch2_redo1_village')
def sketch_ch2_redo1_village(p=None):
    """【1回目。開発者「雰囲気がそれぞれ似ている。場所に合わせて」で使わない】梢の暮らし（2章ステージ8・樹上の里）：ヘの短調・12/8（8分＝240、付点4分＝80）・22小節（約66秒）。前の曲（レの長調・104）は長調で、全部の章をシリアスにする決まりから外れていたので、
    旋律を短調に変え（F♯→F・B→B♭）、ヘの短調へ移した。草原の曲（ハのドリア・104・4拍子）と拍子と速さが近くなったので、12/8 の子守歌のような揺れにして分けた。
    高い枝の上の里の、穏やかで少し寂しい暮らし
    【進行】i–V–♭VI–iv–i–iv–iv–V ／ iv–V–♭III–♭VI–iv–iv–iv–V（前の曲の和音を短調に）
      前奏 1〜2  ハープの揺れる8分、木の風鈴
      里 3〜10   語り手のオーボエが旋律を低く（子守歌のように）
      夕べ 11〜18 ささやき合唱が長い旋律を5声でハモって、ファゴットが下で
      里 19〜22  旋律の前半をオーボエと木の笛で。V（C7）から頭へ
    【音色】2章の楽器：ハープ・語り手のオーボエ・木の笛・ファゴット・ささやき合唱（5声）・はじく弦・木の風鈴・小鳥（ときどき）"""
    A = [_tpc(c, 3) for c in ['Dm', 'A', 'Bb', 'Gm', 'Dm', 'Gm', 'Gm', 'A']]
    C = [_tpc(c, 3) for c in ['Gm', 'A', 'F', 'Bb', 'Gm', 'Gm', 'Gm', 'A']]
    prog = ['Fm', 'C'] + A + C + A[:3] + ['C7']
    m1 = _to128(_tp(_to_minor_d(C2_TREE_MEL), 3 - 12))
    mel = [(24 + q, nn, l) for q, nn, l in m1] + [(216 + q, nn, l) for q, nn, l in m1 if q < 48]
    bmel = [(120 + q, nn, l) for q, nn, l in _to128([(0, 'F4', 4), (4, 'E4', 4), (8, 'Eb4', 2), (10, 'C4', 2), (12, 'F4', 4), (16, 'Db4', 4), (20, 'F4', 4), (24, 'Bb4', 2), (26, 'Db5', 2), (28, 'C5', 2), (30, 'G4', 2)])]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 2 else 1 if b < 10 else 2 if b < 18 else 3
        m.add('pluck', st + 6, __import__('make_bgm').pizz(cf[0], 0.25), pan=-0.15)
        _c2_bed(m, st, cf, 12, 0.7 if sec != 2 else 0.35, 0.75, 1.0, [(i, (0, 1, 2, 1, 2, 1)[i % 6]) for i in range(1, 12)])
        if sec == 2 and b % 2 == 0: m.add('org1', st, v_bassoon(cf[0], 23 * m.beat, 0.4), pan=-0.2)
        if b % 4 == 0: m.add('org2', st + 6, p_wood_chimes(0.3), pan=rng.uniform(-0.5, 0.5))
        if b == 0:
            for q, nn, l in bmel: harm_elf5(m, 'org1', q, hz(nn), chord(prog[int(q // 12)]), l * m.beat * 0.95, 1.0, 'u')
            for q, pn in ((30, 0.6), (222, -0.5)): m.add('fx', q, p_songbird(0.28), pan=pn)

    def double(m, q, f, l):
        d = l * m.beat * 0.95
        m.add('org1', q, v_story_oboe(f, d, 0.55), pan=0.1)
        if q >= 216: m.add('org1', q, v_wood_flute(f, d, 0.3), pan=0.3)
    cfg = dict(padwave='tri', padcut=900, pad=0.22, leadwave='tri', lead=0.0, bass_pat=[(0, 5.8, 1), (6, 5.8, 1)], basswave='sq', bass=0.16, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.0, 4500), rev_level=2.0, dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.45, fx=0.45, crash_bars=())
    cfg.update(p or {})
    m, x = image(240, 12, prog, mel, cfg, extra)
    return m, _level_sections(m, x, [0, 2, 10, 18], 12)


C2_GLOW_MEL = [(0, 'B4', 2), (2, 'A#4', 1), (3, 'G#4', 1), (4, 'C#5', 3), (7, 'A#4', 1), (8, 'B4', 2), (10, 'G#4', 2), (12, 'E4', 4),
               (16, 'G#4', 2), (18, 'A#4', 1), (19, 'B4', 1), (20, 'C#5', 2), (22, 'F#4', 2), (24, 'D#4', 2), (26, 'F#4', 2), (28, 'G#4', 4)]   # 前の「光る苔」（ミのリディア）


@song('sketch_ch2_redo1_glow')
def sketch_ch2_redo1_glow(p=None):
    """【1回目。開発者「雰囲気がそれぞれ似ている。場所に合わせて」で使わない】光る苔（2章ステージ9〜11・巨木の回廊・光る苔の森・世界樹の根）：トのルーマニアの短調（短調に増4度 C♯：光るような不思議さ）・80・4拍子・20小節（60秒）。
    前の曲（ミのリディア・104・長調）の浮かぶ増4度を残し、3度を短く（G♯→G、D♯→D）して短調に、トへ移して、ゆっくり夜の森に。草原（ハ・104）とも分けた
    【感情】苔がほのかに光る夜の森。不思議で、静かに怖い
    【進行】i–II–i–II–ii°–♭III–v–ii°（II＝A の長和音が増4度の光）
      前奏 1〜4  ハープが一つずつしずくのように、合唱の和音、フクロウ
      光 5〜12   木の笛が前の旋律を低く、オーボエが少し遅れてなぞる
      苔 13〜20  ささやき合唱が同じ旋律を5声でハモって、木の笛が上で。V から頭へ
    【音色】2章の楽器：ハープ・木の笛・語り手のオーボエ・ささやき合唱（5声）・はじく弦・木の風鈴・フクロウ"""
    A = ['Gm', 'A', 'Gm', 'A', 'Edim', 'F', 'Dm', 'Edim']
    prog = A[:4] + A + A
    m1 = _tp([(q, nn.replace('G#', 'G').replace('D#', 'D'), l) for q, nn, l in C2_GLOW_MEL], 3)
    mel = [(16 + q, nn, l) for q, nn, l in m1] + [(48 + q, nn, l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2
        _c2_bed(m, st, cf, 4, 0.8 if sec != 2 else 0.35, 0.9, 0.9, [(0.5, 1), (1.5, 2), (2.5, 1), (3.5, 2)])
        if b % 4 == 2: m.add('org2', st + 1, p_wood_chimes(0.28), pan=rng.uniform(-0.5, 0.5))
        if b == 0:
            for q, nn, l in m1: harm_elf5(m, 'org1', 48 + q, hz(nn), chord(prog[int((48 + q) // 4)]), l * m.beat * 0.95, 1.0, 'u')
            for q, pn in ((2, 0.4), (40, -0.5), (70, 0.4)): m.add('fx', q, p_owl(0.45), pan=pn)

    def double(m, q, f, l):
        d = l * m.beat * 0.95
        m.add('org1', q, v_wood_flute(f, d, 0.5 if q < 48 else 0.3), pan=0.2)
        if q < 48: m.add('org1', q + 0.5, v_story_oboe(f / 2, d, 0.25), pan=-0.2)
    cfg = dict(padwave='tri', padcut=800, pad=0.25, leadwave='tri', lead=0.0, bass_pat=[(0, 3.8, 1)], basswave='sq', bass=0.16, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.4, 4000), rev_level=2.1, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.45, fx=0.45, crash_bars=())
    cfg.update(p or {})
    m, x = image(80, 4, prog, mel, cfg, extra)
    return m, _level_sections(m, x, [0, 4, 12])


def _elf_mel_44():
    """前の「森の舞」の旋律（3拍子）の音の並びを、4拍子のゆったりした形に（4つの句を4小節ずつ）。ホの短調へ移す"""
    phrases = [[('F#5', 3), ('E5', 1), ('D5', 2), ('B4', 2), ('A4', 2), ('D5', 2), ('C#5', 4)],
               [('D5', 3), ('E5', 1), ('F#5', 2), ('G5', 2), ('F#5', 2), ('E5', 2), ('C#5', 4)],
               [('B4', 3), ('C#5', 1), ('D5', 2), ('F#5', 2), ('E5', 2), ('D5', 2), ('B4', 4)],
               [('D5', 3), ('B4', 1), ('G4', 2), ('B4', 2), ('A#4', 4), ('C#5', 4)]]
    out, q = [], 0
    for ph in phrases:
        for nn, l in ph: out.append((q, _tpn(nn, -7), l)); q += l
    return out


@song('sketch_ch2_redo1_tree')
def sketch_ch2_redo1_tree(p=None):
    """【1回目。開発者「雰囲気がそれぞれ似ている。場所に合わせて」で使わない】世界樹の威容（2章ステージ12・世界樹）：ホの短調・4拍子・88・24小節（約65秒）。前の曲は「森の舞」と同じ調・拍子・旋律だったので、旋律の音の並びは残して、
    ホの短調・4拍子のゆったりした長い句に変えた。ささやき合唱がいちばん厚く（5声の和音と、5声の旋律）、ハープのグリッサンド、ファゴットとはじく弦が低く支える
    【感情】世界樹の前。大きく、古く、静かに見下ろされる畏れ
    【進行】i–i–♭VI–♭VI–♭III–♭III–♭VII–♭VII ／ i–i–iv–iv–♭VI–♭VI–V–V（前の曲の和音をホへ。2小節ずつ）
      前奏 1〜4  合唱の厚い和音とハープのグリッサンド
      世界樹 5〜20 オーボエ・木の笛・ファゴットが旋律を、合唱が5声で一緒に歌う
      根 21〜24  iv–♭VI–V–V：合唱の和音だけが残り、V（B）から頭へ
    【音色】2章の楽器：ささやき合唱（5声）・ハープ・語り手のオーボエ・木の笛・ファゴット・はじく弦・木の風鈴・フクロウ"""
    A = [_tpc(c, -7) for c in ELF_A_NAMES]
    prog = ['Em', 'Em', 'C', 'B'] + [A[b // 2] for b in range(16)] + ['Am', 'C', 'B', 'B']
    m1 = _elf_mel_44()
    mel = [(16 + q, nn, l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 20 else 2
        _c2_bed(m, st, cf, 4, 1.0 if sec != 1 else 0.45, 0.8, 1.2, [(1, 1), (2, 2), (3, 1)])
        if b % 2 == 0 and sec == 1: m.add('org1', st, v_bassoon(cf[0], 7.6 * m.beat, 0.35), pan=-0.2)
        if b in (0, 4, 12, 20): _harp_gliss(m, 'org2', st, [f * 2 for f in cf] + [f * 4 for f in cf], b % 8 == 4, 0.12, 0.35)
        if b % 4 == 2: m.add('org2', st + 1, p_wood_chimes(0.28), pan=rng.uniform(-0.5, 0.5))
        if b == 0:
            for q, nn, l in m1: harm_elf5(m, 'org1', 16 + q, hz(nn), chord(prog[int((16 + q) // 4)]), l * m.beat * 0.95, 0.9, 'u')
            m.add('fx', 84, p_owl(0.4), pan=0.4)

    def double(m, q, f, l):
        d = l * m.beat * 0.95
        m.add('org1', q, v_story_oboe(f, d, 0.4), pan=0.1); m.add('org1', q, v_wood_flute(f, d, 0.25), pan=0.3)
    cfg = dict(padwave='tri', padcut=900, pad=0.25, leadwave='tri', lead=0.0, bass_pat=[(0, 3.8, 1)], basswave='sq', bass=0.18, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.6, 4000), rev_level=2.1, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.45, fx=0.45, crash_bars=())
    cfg.update(p or {})
    m, x = image(88, 4, prog, mel, cfg, extra)
    return m, _level_sections(m, x, [0, 4, 20])


# ━━━━━━━━━━ 2章のステージの曲・2回目（2026-11-12 開発者「雰囲気がそれぞれ似ているので、BGM の場所に合わせて変えて」）━━━━━━━━━━
# 1回目は5曲とも同じ土台（ハープ・5声の合唱・深い響き・オーボエか笛・ゆっくり）だった。場所ごとに、主役・リズム・響きの広さ・合唱の使い方を変える：
#   草原と川   明るい昼の野。木の笛が主役、樹皮の太鼓とはじく弦が歩く、響きは短く開けた野（1.6秒）、合唱は後半だけ、小鳥
#   森         エルフの森の舞。オーボエが主役、3拍子の踊り（ハープが2・3拍、木の実の鳴子が裏拍）、響きは中くらい（2.4秒）、合唱は和音と旋律
#   樹上の里   小さな家の中の子守歌。オーボエとファゴットの二重奏、太鼓なし、響きは小さな部屋（1.3秒）、合唱はハミングを少し、木の風鈴
#   光る森     夜の不思議。拍がほとんど無い、ハープが一つずつしずく、ささやき合唱が遠くで旋律、響きはとても長い（4.2秒）、フクロウ
#   世界樹     神聖で壮大。合唱が主役（5声）、弦の合奏とファゴットが低く、やわらかいティンパニのうねり、ハープのグリッサンド、響きは大聖堂のよう（3.8秒）
def p_bark_drum(vel=1.0, low=True):
    """樹皮の太鼓：木の皮を張った小さな太鼓。やわらかく木のように鳴る（1章の枠太鼓より高く軽い）"""
    n = int(0.3 * SR); t = np.arange(n) / SR
    f = 150 if low else 260
    x = np.sin(2 * np.pi * f * (1 + 0.15 * np.exp(-t / 0.01)) * t) * np.exp(-t / (0.12 if low else 0.05))
    x += bp(noise(n), 400, 1600) * np.exp(-t / 0.012) * 0.25
    x = tame(lowpass(x, 2000, 0.7), 6)
    x[:32] *= np.linspace(0, 1, 32)
    return x / (np.abs(x).max() + 1e-9) * vel


def p_seed_rattle(vel=1.0):
    """木の実の鳴子：乾いた木の実の殻を振る、しゃらっと短い音（高く刺さらないよう丸く）"""
    n = int(0.15 * SR); t = np.arange(n) / SR
    x = bp(noise(n), 1200, 2600) * np.clip(t / 0.01, 0, 1) * np.exp(-t / 0.035)
    return tame(lowpass(x, 2600, 0.7), 8) / (np.abs(x).max() + 1e-9) * vel


@song('bgm_battle_ch2_meadow')
def bgm_battle_ch2_meadow(p=None):
    """河原の流れ（2章ステージ1〜4・森の外の草原・花の丘・河原・浅瀬の渡し）：ハのドリア・112・4拍子・28小節（60秒）。2回目（場所に合わせて変えた）：明るい昼の開けた野と川辺。
    木の笛が主役で前の旋律を、樹皮の太鼓とはじく弦が歩くように進み、ハープは川のように16分で流れる。響きは短く開けた野（1.6秒）。合唱は川辺の区切りだけ。小鳥がときどき
    【進行】i–♭VII–♭VI–♭VII–i–IV–♭VI–V ／ ♭VI–♭VII–v–i–iv–♭VII–♭VI–V（ドリアの IV＝F の長和音がやわらかな光）
      前奏 1〜4  太鼓の歩みとハープの流れ
      草原 5〜12 木の笛が前の旋律
      川辺 13〜20 合唱が新しい旋律を5声でハモる、太鼓は軽く
      草原 21〜28 木の笛と、オーボエが1オクターブ下で。V（G）から頭へ"""
    import make_bgm as OB
    A = [_tpc(c, -4) for c in ['Em', 'D', 'C', 'D', 'Em', 'A', 'C', 'B']]
    C = [_tpc(c, -4) for c in ['C', 'D', 'Bm', 'Em', 'Am', 'D', 'C', 'B']]
    prog = A[:4] + A + C + A
    mel = [(16 + q, nn, l) for q, nn, l in _tp(C2_RIVER_MEL, -4)] + [(80 + q, nn, l) for q, nn, l in _tp(C2_RIVER_MEL, -4)]
    bmel = [(48 + q, nn, l) for q, nn, l in _tp(C2_RIVER_B, -4)]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2 if b < 20 else 3
        root = chord(cn, 2)[0]
        for i, k in enumerate((1, 1.5, 2, 1.5)): m.add('pluck', st + i, OB.pizz(root * k, 0.45 if i == 0 else 0.32), pan=-0.15)   # 歩くはじく弦
        hits = ((0, True, 0.5), (1, False, 0.3), (2, True, 0.4), (2.5, False, 0.2), (3, False, 0.3)) if sec != 2 else ((0, True, 0.35), (2, True, 0.3))
        for q, lo, v in hits: m.add('orgd', st + q, p_bark_drum(v, lo), pan=0.1 if lo else 0.3)
        for i in range(16): m.add('org2', st + i * 0.25, p_concert_harp(cf[(0, 1, 2, 1)[i % 4]] * 2 * (2 if i % 8 == 6 else 1), 0.2 if i % 4 else 0.26), pan=0.35)   # 川の流れ
        if b == 0:
            for q, nn, l in bmel: harm_elf5(m, 'org1', q, hz(nn), chord(prog[int(q // 4)]), l * m.beat * 0.95, 1.0, 'u')
            for q, pn in ((6, 0.6), (30, -0.5), (70, 0.5), (102, -0.6)): m.add('fx', q, p_songbird(0.3), pan=pn)

    def double(m, q, f, l):
        d = l * m.beat * 0.95
        m.add('org1', q, v_wood_flute(f, d, 0.6), pan=0.2)
        if q >= 80: m.add('org1', q, v_story_oboe(f / 2, d, 0.3), pan=-0.1)
    cfg = dict(padwave='tri', padcut=1100, pad=0.15, leadwave='tri', lead=0.0, bass_pat=[(0, 3.8, 1)], basswave='sq', bass=0.12, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(1.6, 5500), rev_level=1.3, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.45, fx=0.45, crash_bars=())
    cfg.update(p or {})
    m, x = image(112, 4, prog, mel, cfg, extra)
    return m, _level_sections(m, x, [0, 4, 12, 20])


@song('bgm_battle_ch2')
def bgm_battle_ch2(p=None):
    """森の舞（2章の基本の曲・ステージ5〜7 苔の森の入口・森の小道・樹上の見張り台）：ロの短調・3拍子・138・44小節（約57秒）。2回目（場所に合わせて変えた）：エルフの森の気品ある踊り。
    語り手のオーボエが主役で前の旋律を、3拍子の踊り（はじく弦が1拍目、ハープが2・3拍目、木の実の鳴子が裏拍、樹皮の太鼓が1拍目）。響きは中くらい（2.4秒）。合唱は和音で支え、真ん中で旋律を5声で
    【進行】前の曲のまま（i–♭VI–♭III–♭VII–i–iv–♭VI–V。2小節ずつ）
      前奏 1〜4  ハープのグリッサンドと踊りの刻み
      踊り 5〜20 オーボエが旋律、ファゴットが答える
      輪 21〜36  合唱が同じ旋律を5声でハモる。木の笛が長い音で
      踊り 37〜44 旋律の前半をオーボエと木の笛で。V（F♯）から頭へ"""
    import make_bgm as OB
    prog = ['Bm', 'Bm', 'G', 'F#'] + [ELF_A_NAMES[b // 2] for b in range(16)] * 2 + [ELF_A_NAMES[b // 2] for b in range(6)] + ['F#', 'F#']
    mel = [(12 + q, nn, l) for q, nn, l in C2_ELF_MEL] + [(108 + q, nn, l) for q, nn, l in C2_ELF_MEL if q < 18]
    cmel = [(60 + q, nn, l) for q, nn, l in C2_ELF_MEL]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 20 else 2 if b < 36 else 3
        m.add('pluck', st, OB.pizz(cf[0], 0.45), pan=-0.15)
        for q in (1, 2): m.add('org2', st + q, p_concert_harp(cf[q] * 2, 0.3), pan=0.3); m.add('org2', st + q + 0.01, p_concert_harp(cf[(q + 1) % 3] * 2, 0.22), pan=0.3)
        m.add('orgd', st, p_bark_drum(0.4, True), pan=0.05)
        for q in (0.5, 1.5, 2.5): m.add('orgd', st + q, p_seed_rattle(0.3 if sec != 2 else 0.2), pan=0.4)
        if b % 2 == 0 and sec != 2: harm_elf5(m, 'org2', st, cf[1] * 2 if cf[1] * 2 <= hz('D5') else cf[1], cf, 5.9 * m.beat, 0.5)
        if b in (0, 36): _harp_gliss(m, 'org2', st, [f * 2 for f in cf] + [f * 4 for f in cf], True, 0.12, 0.35)
        if sec == 1 and b % 4 == 1: m.add('org1', st + 1, v_bassoon(cf[0], 1.9 * m.beat, 0.4), pan=-0.2)
        if sec == 2 and b % 2 == 0: m.add('org1', st, v_wood_flute(cf[2] * 4 if cf[2] * 4 <= hz('E5') else cf[2] * 2, 5.8 * m.beat, 0.3), pan=0.3)
        if b == 0:
            for q, nn, l in cmel: harm_elf5(m, 'org1', q, hz(nn) / 2, chord(prog[int(q // 3)]), l * m.beat * 0.95, 1.0, 'u')
            for q, pn in ((4, 0.6), (52, -0.6)): m.add('fx', q, p_songbird(0.25), pan=pn)

    def double(m, q, f, l):
        d = l * m.beat * 0.95
        m.add('org1', q, v_story_oboe(f / 2, d, 0.6), pan=0.1)
        if q >= 108: m.add('org1', q, v_wood_flute(f / 2, d, 0.3), pan=0.3)
    cfg = dict(padwave='tri', padcut=900, pad=0.15, leadwave='tri', lead=0.0, bass_pat=[(0, 2.8, 1)], basswave='sq', bass=0.14, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(2.4, 5000), rev_level=1.6, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.45, fx=0.45, crash_bars=())
    cfg.update(p or {})
    m, x = image(138, 3, prog, mel, cfg, extra)
    return m, _level_sections(m, x, [0, 4, 20, 36], 3)


@song('bgm_battle_ch2_village')
def bgm_battle_ch2_village(p=None):
    """梢の暮らし（2章ステージ8・樹上の里）：ヘの短調・12/8（8分＝240、付点4分＝80）・22小節（約66秒）。2回目（場所に合わせて変えた）：高い枝の上の、小さな家の中の子守歌。
    オーボエとファゴットの二重奏が主役（オーボエが旋律、ファゴットが下でゆっくり答える）。太鼓は無し、ハープは小さく揺れるだけ、木の風鈴（高い枝を渡る風）。響きは小さな部屋（1.3秒）。
    合唱は夕べの区切りだけ、口を閉じたハミングで少し（ほかの曲と違い、ここだけは小さく）
    【進行】i–V–♭VI–iv–i–iv–iv–V ／ iv–V–♭III–♭VI–iv–iv–iv–V（前の曲の和音を短調に）
      前奏 1〜2  ハープの揺れと木の風鈴
      里 3〜10   オーボエが旋律を低く、ファゴットが答える
      夕べ 11〜18 木の笛が長い旋律、合唱のハミングが小さく
      里 19〜22  旋律の前半をオーボエで。V（C7）から頭へ"""
    import make_bgm as OB
    A = [_tpc(c, 3) for c in ['Dm', 'A', 'Bb', 'Gm', 'Dm', 'Gm', 'Gm', 'A']]
    C = [_tpc(c, 3) for c in ['Gm', 'A', 'F', 'Bb', 'Gm', 'Gm', 'Gm', 'A']]
    prog = ['Fm', 'C'] + A + C + A[:3] + ['C7']
    m1 = _to128(_tp(_to_minor_d(C2_TREE_MEL), 3 - 12))
    mel = [(24 + q, nn, l) for q, nn, l in m1] + [(216 + q, nn, l) for q, nn, l in m1 if q < 48]
    bmel = [(120 + q, nn, l) for q, nn, l in _to128([(0, 'F4', 4), (4, 'E4', 4), (8, 'Eb4', 2), (10, 'C4', 2), (12, 'F4', 4), (16, 'Db4', 4), (20, 'F4', 4), (24, 'Bb4', 2), (26, 'Db5', 2), (28, 'C5', 2), (30, 'G4', 2)])]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 2 else 1 if b < 10 else 2 if b < 18 else 3
        m.add('pluck', st, OB.pizz(cf[0], 0.3), pan=-0.15)
        for i, k in enumerate((0, 1, 2, 1, 2, 1, 0, 1, 2, 1, 2, 1)): m.add('org2', st + i, p_concert_harp(cf[k] * 2, 0.2 if i % 3 else 0.26), pan=0.25)
        if b % 2 == 0: m.add('org2', st + 6, p_wood_chimes(0.4), pan=rng.uniform(-0.6, 0.6))
        if sec in (1, 3):
            for q, k, l in ((6, 0, 5), (9, 2, 2)) if b % 2 == 0 else ((3, 1, 3), (6, 0, 5)): m.add('org1', st + q, v_bassoon(cf[k], l * m.beat * 0.95, 0.4), pan=-0.25)   # ファゴットが答える
        if sec == 2 and b % 2 == 0:
            for j, f in enumerate(cf[:3]): m.add('org2', st, v_elf_whisper(f * 2 if f * 2 <= hz('C5') else f, 23 * m.beat, 0.35, 'u'), pan=(-0.3, 0.0, 0.3)[j])   # ハミング（小さく）
        if b == 0:
            for q, pn in ((30, 0.6),): m.add('fx', q, p_songbird(0.22), pan=pn)

    def double(m, q, f, l):
        d = l * m.beat * 0.95
        if 120 <= q < 216: m.add('org1', q, v_wood_flute(f, d, 0.45), pan=0.25); return
        m.add('org1', q, v_story_oboe(f, d, 0.55), pan=0.15)
    cfg = dict(padwave='tri', padcut=800, pad=0.12, leadwave='tri', lead=0.0, bass_pat=[(0, 5.8, 1), (6, 5.8, 1)], basswave='sq', bass=0.14, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(1.3, 4000), rev_level=1.2, dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.45, fx=0.45, crash_bars=())
    cfg.update(p or {})
    melall = mel + bmel
    m, x = image(240, 12, prog, melall, cfg, extra)
    return m, _level_sections(m, x, [0, 2, 10, 18], 12)


@song('bgm_battle_ch2_glow')
def bgm_battle_ch2_glow(p=None):
    """光る苔（2章ステージ9〜11・巨木の回廊・光る苔の森・世界樹の根）：トのルーマニアの短調（短調に増4度 C♯：光るような不思議さ）・72・4拍子・18小節（60秒）。2回目（場所に合わせて変えた）：夜の不思議な森。
    拍がほとんど無い。ハープが一つずつしずくのように落ち、ささやき合唱が遠くで旋律を5声で歌い、木の笛がずっと低く遠くでなぞる。ファゴットの低い持続音。響きはとても長い（4.2秒）。フクロウ
    【進行】i–II–i–II–ii°–♭III–v–ii°（II＝A の長和音が増4度の光）
      前奏 1〜2  しずくと低い持続音、フクロウ
      光 3〜10   ささやき合唱が前の旋律を5声で（遠く）
      苔 11〜18  木の笛が同じ旋律を低く、合唱は和音で。ii° から頭へ"""
    A = ['Gm', 'A', 'Gm', 'A', 'Edim', 'F', 'Dm', 'Edim']
    prog = A[6:] + A + A
    m1 = _tp([(q, nn.replace('G#', 'G').replace('D#', 'D'), l) for q, nn, l in C2_GLOW_MEL], 3)
    mel = [(40 + q, nn, l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 2 else 1 if b < 10 else 2
        for q in rng.choice([0, 0.75, 1.5, 2.25, 3, 3.5], 3, replace=False): m.add('org2', st + float(q), p_concert_harp(cf[rng.integers(0, 3)] * 4, 0.22), pan=rng.uniform(-0.6, 0.6))   # しずく
        if b % 2 == 0: m.add('org1', st, v_bassoon(cf[0], 7.6 * m.beat, 0.35), pan=-0.1)
        if sec == 2 and b % 2 == 0: harm_elf5(m, 'org2', st, cf[1] * 2 if cf[1] * 2 <= hz('D5') else cf[1], cf, 7.8 * m.beat, 0.45, 'u')
        if b == 0:
            for q, nn, l in m1: harm_elf5(m, 'org1', 8 + q, hz(nn), chord(prog[int((8 + q) // 4)]), l * m.beat * 0.95, 0.9, 'u')
            for q, pn in ((1, 0.4), (34, -0.5), (60, 0.4)): m.add('fx', q, p_owl(0.45), pan=pn)

    def double(m, q, f, l): m.add('org1', q, v_wood_flute(f / 2, l * m.beat * 0.95, 0.4), pan=0.2)
    cfg = dict(padwave='tri', padcut=750, padatt=1.5, pad=0.35, leadwave='tri', lead=0.0, bass_pat=[(0, 3.9, 1)], basswave='sq', bass=0.14, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(4.2, 3800), rev_level=2.3, dly_beats=1.5, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.45, fx=0.45, crash_bars=())
    cfg.update(p or {})
    m, x = image(72, 4, prog, mel, cfg, extra)
    return m, _level_sections(m, x, [0, 2, 10])


@song('bgm_battle_ch2_tree')
def bgm_battle_ch2_tree(p=None):
    """世界樹の威容（2章ステージ12・世界樹）：ホの短調・4拍子・76・20小節（約63秒）。2回目（場所に合わせて変えた）：神聖で壮大な世界樹。
    ささやき合唱が主役（5声で旋律を、いちばん厚く）。弦の合奏とファゴットが低く支え、やわらかいティンパニがうねり、ハープのグリッサンドが頁をめくる。響きは大聖堂のよう（3.8秒）。オーボエと笛は使わない（合唱を主役に）
    【進行】i–i–♭VI–♭VI–♭III–♭III–♭VII–♭VII ／ i–i–iv–iv–♭VI–♭VI–V–V（前の曲の和音をホへ。2小節ずつ）
      前奏 1〜2  合唱の厚い和音と弦、ティンパニのうねり
      世界樹 3〜18 合唱が旋律を5声で（前の森の舞の音の並びを、4拍子の長い句に）
      根 19〜20  V（B）の和音で頭へ"""
    import make_bgm as OB
    A = [_tpc(c, -7) for c in ELF_A_NAMES]
    prog = ['Em', 'B'] + [A[b // 2] for b in range(16)] + ['B', 'B']
    m1 = _elf_mel_44()
    mel = [(8 + q, nn, l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 2 else 1 if b < 18 else 2
        m.add('pluck', st, OB.pizz(cf[0], 0.35), pan=-0.15)
        for j, f in enumerate(cf[:3]): m.add('org2', st, OB.strings(f * 2, 3.95 * m.beat, 0.08, att=0.8, rel=1.0), pan=(-0.4, 0.0, 0.4)[j])
        if b % 2 == 0: m.add('org2', st, v_bassoon(cf[0], 7.6 * m.beat, 0.4), pan=-0.2)
        if b % 2 == 0:
            for i in range(6): m.add('orgd', st + i * 0.25, OB.timpani(cf[0] / 2 if cf[0] > hz('C3') else cf[0], 0.08 + 0.05 * i))   # ティンパニのうねり
        if sec != 1 or b % 2 == 0: harm_elf5(m, 'org2', st, cf[1] * 2 if cf[1] * 2 <= hz('D5') else cf[1], cf, (7.8 if sec == 1 else 3.9) * m.beat, 0.6)
        if b in (0, 2, 10): _harp_gliss(m, 'org2', st, [f * 2 for f in cf] + [f * 4 for f in cf], b != 10, 0.12, 0.35)
        if b == 0: m.add('fx', 68, p_owl(0.35), pan=0.4)

    def double(m, q, f, l): harm_elf5(m, 'org1', q, f, chord(prog[int(q // 4)]), l * m.beat * 0.95, 1.1, 'u')
    cfg = dict(padwave='tri', padcut=900, pad=0.25, leadwave='tri', lead=0.0, bass_pat=[(0, 3.8, 1)], basswave='sq', bass=0.2, kicks=[], claps=[], hat_step=0, hat=0.0,
               rev=(3.8, 4000), rev_level=2.2, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.45, fx=0.45, crash_bars=())
    cfg.update(p or {})
    m, x = image(76, 4, prog, mel, cfg, extra)
    return m, _level_sections(m, x, [0, 2, 18])


# ━━━━━━━━━━ 2章ステージ4（浅瀬の渡し）のボス「浅瀬の弓長」の試作（2026-11-12）━━━━━━━━━━
# ボスの決まり（2026-11-12 開発者）：ボスごとに新しい楽器を1つ以上。道中の曲は意識せず、ボスだけを表す。
# 浅瀬の弓長：エルフの斥候を束ねる弓の長。浅瀬の向こうから狙う。溜めた矢・物理の矢は盾で防げる
# この ボスだけの楽器：弓弦（p_bowstring。引き絞って放つ弦の「ビュン」。音程があり、刻みにも使う）・狩りの角笛（v_hunting_horn。エルフの狩りの角笛、まるく明るい呼び声）・矢の風切り（p_arrow）
def p_bowstring(f, vel=1.0):
    """弓弦：引き絞った弓の弦を放った「ビュン」。放った瞬間に音程が少し下がり、木の弓がしなって鳴る。音程を持つので刻みにも使う"""
    n = int(0.6 * SR); t = np.arange(n) / SR
    g = f * (1 + 0.06 * np.exp(-t / 0.015))
    x = saw(g, n) * 0.6 + tri(g * 1.003, n) * 0.4
    y = lowpass(x, 300 + 2600 * np.exp(-t / 0.03), 1.2) * np.exp(-t / 0.18)
    y += np.sin(2 * np.pi * 120 * t) * np.exp(-t / 0.05) * 0.3   # 弓のしなり
    y += bp(noise(n), 600, 2200) * np.exp(-t / 0.006) * 0.3
    y = tame(y, 7)
    y[:32] *= np.linspace(0, 1, 32)
    return y / (np.abs(y).max() + 1e-9) * vel


def v_hunting_horn(f, dur, vel=1.0):
    """狩りの角笛：エルフの狩人が吹く、自然の角の金管。まるく、吹き始めに唇で少しずり上がる（G5 まで）"""
    while f > hz('G5'): f /= 2
    n = int((dur + 0.5) * SR); t = np.arange(n) / SR
    g = f * (1 - 0.03 * np.exp(-t / 0.05)) * (1 + 0.0035 * np.sin(2 * np.pi * 5.0 * t) * np.clip((t - 0.3) / 0.4, 0, 1))
    x = saw(g, n) * 0.7 + np.sin(2 * np.pi * np.cumsum(g) / SR) * 0.5
    env = adsr(n, 0.06, 0.4, 0.85, 0.35, dur)
    y = lowpass(x, 500 + 1500 * env, 0.8) * env
    y = tame(y, 8)
    return y / (np.abs(y).max() + 1e-9) * vel


def p_arrow(vel=1.0):
    """矢の風切り：矢が空気を裂いて飛ぶ「ヒュッ」"""
    n = int(0.3 * SR); t = np.arange(n) / SR
    x = lowpass(bp(noise(n), 500, 2000), 600 + 1600 * t / 0.3, 1.5) * np.sin(np.pi * t / 0.3) ** 2
    return tame(x, 8) / (np.abs(x).max() + 1e-9) * vel


def _archer_layers(m, q, f, l, k=1.0):
    """旋律を3つで重ねる：狩りの角笛（そのまま）・ホルン（1オクターブ下）・弦の合奏（そのまま、薄く）"""
    import make_bgm as OB
    d = l * m.beat * 0.95
    m.add('org1', q, v_hunting_horn(f, d, 0.65 * k), pan=0.15)
    m.add('org1', q, OB.horns(f / 2, d, 0.3 * k), pan=-0.1)
    m.add('org1', q, OB.strings(f, d, 0.05 * k, att=0.15, rel=0.4), pan=-0.3)


C2B_MEL_A = [(0, 'E5', 2), (2, 'A4', 1), (3, 'C5', 1), (4, 'D5', 1.5), (5.5, 'F5', .5), (6, 'E5', 1), (7, 'D5', 1), (8, 'B4', 2), (10, 'D5', 1), (11, 'F5', 1),
             (12, 'E5', 3), (15, 'G4', 1), (16, 'A4', 1), (17, 'C5', 1), (18, 'F5', 2), (20, 'D5', 1.5), (21.5, 'F5', .5), (22, 'A4', 2),
             (24, 'G#4', 1), (25, 'B4', 1), (26, 'D5', 1), (27, 'E5', 1), (28, 'F5', 2), (30, 'D5', 2)]
C2B_MEL_C = [(0, 'A4', 4), (4, 'F5', 2), (6, 'D5', 2), (8, 'B4', 4), (12, 'E5', 2), (14, 'G5', 2), (16, 'F5', 4), (20, 'D5', 2), (22, 'B4', 2), (24, 'G#4', 2), (26, 'B4', 2), (28, 'D5', 4)]


@song('sketch_ch2_archer_a')
def sketch_ch2_archer_a(p=None):
    """A 引き絞る弦：ホの短調→嬰ヘの短調・120・4拍子・16小節（32秒）。弓弦が根音を16分で刻み続け（引き絞って離さない緊張）、小節の終わりに矢の風切り。ティンパニと樹皮の太鼓が1・3拍。
    狩りの角笛が鋭い旋律を、ホルンと弦が重ねる
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    import make_bgm as OB
    P = [_tpc(c, -5) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _tp(C2B_MEL_A, -5)
    mel = m1 + [(32 + q, _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        root = chord(cn, 3)[0]
        for i in range(16): m.add('pluck', st + i * 0.25, p_bowstring(root if i % 4 != 3 else root * 1.5, 0.45 if i % 4 == 0 else 0.28), pan=-0.25 if i % 2 else 0.1)
        for q in (0, 2): m.add('orgd', st + q, OB.timpani(chord(cn, 2)[0], 0.45)); m.add('orgd', st + q, p_bark_drum(0.5, True))
        for q in (1, 3): m.add('orgd', st + q, p_bark_drum(0.35, False), pan=0.3)
        if b % 2 == 1: m.add('fx', st + 3.25, p_arrow(0.45), pan=rng.uniform(-0.6, 0.6))
        if b % 2 == 0: _brass_chord(m, st, chord(cn, 2), 7.6 * m.beat, 0.25)

    def double(m, q, f, l): _archer_layers(m, q, f, l, 1.0 if q < 32 else 1.1)
    cfg = dict(padwave='saw', padcut=1100, pad=0.15, leadwave='tri', lead=0.0, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], basswave='sq', bass=0.22, kicks=[0, 2], kick=0.3,
               claps=[], hat_step=0, hat=0.0, rev=(2.2, 5000), rev_level=1.4, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.45, fx=0.45, crash_bars=(8,))
    cfg.update(p or {})
    return image(120, 4, prog, mel, cfg, extra)


@song('sketch_ch2_archer_b')
def sketch_ch2_archer_b(p=None):
    """B 矢の雨：ニの短調→ホの短調・12/8（8分＝300、付点4分＝100）・16小節（約38秒）。斥候が次々に矢を放つ、駆ける 12/8。弓弦が3つずつの分散和音で駆け、矢の風切りが左右から降る。
    狩りの角笛が号令のように、ティンパニと樹皮の太鼓が付点で
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    import make_bgm as OB
    P = [_tpc(c, 5) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _to128(_tp(C2B_MEL_A, 5 - 12))
    mel = m1 + [(96 + q, _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        for i in range(12): m.add('pluck', st + i, p_bowstring(cf[i % 3] * (2 if (i // 3) % 2 else 1), 0.4 if i % 3 == 0 else 0.28), pan=-0.3 if i % 2 else 0.3)
        for q, v in ((0, 0.55), (6, 0.4)): m.add('orgd', st + q, OB.timpani(chord(cn, 2)[0], v)); m.add('orgd', st + q, p_bark_drum(0.5, True))
        for q in (3, 9, 11): m.add('orgd', st + q, p_bark_drum(0.32, False), pan=0.3)
        for q in (4, 10): m.add('fx', st + q, p_arrow(0.35), pan=rng.uniform(-0.7, 0.7))
        if b % 2 == 0: _brass_chord(m, st, chord(cn, 2), 23 * m.beat, 0.24)

    def double(m, q, f, l): _archer_layers(m, q, f, l, 1.0 if q < 96 else 1.1)
    cfg = dict(padwave='saw', padcut=1100, pad=0.15, leadwave='tri', lead=0.0, bass_pat=[(0, 2.8, 1), (3, 2.8, 1), (6, 2.8, 1), (9, 2.8, 1)], basswave='sq', bass=0.22, kicks=[0, 6], kick=0.3,
               claps=[], hat_step=0, hat=0.0, rev=(2.4, 5000), rev_level=1.4, dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.45, fx=0.45, crash_bars=(8,))
    cfg.update(p or {})
    return image(300, 12, prog, mel, cfg, extra)


@song('sketch_ch2_archer_c')
def sketch_ch2_archer_c(p=None):
    """C 浅瀬の一騎打ち：嬰ハの短調→嬰ニの短調・92・4拍子・16小節（約42秒）。半分の速さに感じる重さ。弓弦が「ビュン」と1拍目と3拍半に大きく鳴り（狙いすました一矢）、ティンパニのうねり、
    弦の合奏の長い和音。狩りの角笛が大きく長い旋律を（浅瀬の向こうから、一人で立ちはだかる弓の長）
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    import make_bgm as OB
    P = [_tpc(c, 4) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _tp(C2B_MEL_C, 4 - 12)
    mel = m1 + [(32 + q, _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        root = chord(cn, 3)[0]
        for q, v in ((0, 0.7), (2.5, 0.5)): m.add('pluck', st + q, p_bowstring(root, v), pan=0.0); m.add('pluck', st + q, p_bowstring(root / 2, v * 0.7), pan=0.0)
        for i in range(4): m.add('orgd', st + 1.5 + i * 0.25, OB.timpani(chord(cn, 2)[0], 0.12 + 0.06 * i))
        m.add('orgd', st, OB.timpani(chord(cn, 2)[0], 0.5)); m.add('orgd', st, p_bark_drum(0.5, True))
        for j, f in enumerate(cf[:3]): m.add('org2', st, OB.strings(f * 2, 3.95 * m.beat, 0.08, att=0.4, rel=0.8), pan=(-0.4, 0.0, 0.4)[j])
        if b % 4 == 3: m.add('fx', st + 3, p_arrow(0.5), pan=0.4)

    def double(m, q, f, l): _archer_layers(m, q, f, l, 1.1 if q < 32 else 1.2)
    cfg = dict(padwave='saw', padcut=1000, pad=0.15, leadwave='tri', lead=0.0, bass_pat=[(0, 2.3, 1), (2.5, 1.4, 1)], basswave='sq', bass=0.22, kicks=[0, 2.5], kick=0.3,
               claps=[], hat_step=0, hat=0.0, rev=(2.8, 5000), rev_level=1.6, double=double, org1=0.45, org2=0.45, orgd=0.45, pluck=0.45, fx=0.45, crash_bars=(8,))
    cfg.update(p or {})
    return image(92, 4, prog, mel, cfg, extra)


# ── 浅瀬の弓長・2回目の試作（2026-11-12 開発者「前の弓長の曲の笛みたいな、ベースはしっかりリズムもあるけど、その上で自由に戦う感じに」）──
def v_wind_fife(f, dur, vel=1.0):
    """風の横笛：弓長が吹く、息の速い木の横笛。矢のように駆ける。高く刺さらないよう丸く（A5 まで）"""
    while f > hz('A5'): f /= 2
    n = int((dur + 0.25) * SR); t = np.arange(n) / SR
    vib = 1 + 0.005 * np.sin(2 * np.pi * 5.6 * t) * np.clip((t - 0.2) / 0.3, 0, 1)
    ph = 2 * np.pi * np.cumsum(f * vib) / SR
    x = np.sin(ph) + 0.28 * np.sin(2 * ph) + 0.1 * np.sin(3 * ph)
    x += bp(noise(n), f, min(f * 3, 3500)) * (0.15 * np.exp(-t / 0.02) + 0.04)
    y = tame(lowpass(x, 2600, 0.7), 9)
    return y / (np.abs(y).max() + 1e-9) * adsr(n, 0.015, 0.1, 0.9, 0.08, dur) * vel


def _midi_hz(k):
    return 440.0 * 2 ** ((k - 69) / 12)


def _free_fife(m, st, root_midi, tones, kind, vel=1.0, scale=(0, 2, 3, 5, 7, 8, 10), track='org1', pan=0.3):
    """風の横笛が自由に戦う1小節（4拍）。kind：run＝矢のように駆け上がって高く伸ばす・fall＝高い所から駆け下りる・trill＝トリルから跳ぶ・hold＝下からすくって長く・call＝跳ねる呼び声"""
    sc = sorted({root_midi + 12 * o + s for o in range(-1, 3) for s in scale})
    sc = [k for k in sc if 62 <= k <= 81]   # D4〜A5
    ct = sorted({int(round(12 * np.log2(f / 440) + 69)) % 12 for f in tones})
    near = lambda k: min(sc, key=lambda s: abs(s - k))
    chord_at = lambda lo, hi: [k for k in sc if lo <= k <= hi and k % 12 in ct] or [near((lo + hi) // 2)]   # 無ければ近い音階の音
    notes = []
    if kind == 'run':
        start = chord_at(62, 70)[0]; i0 = sc.index(start)
        for j in range(7): notes.append((j * 0.25, sc[min(i0 + j, len(sc) - 1)], 0.24))
        top = chord_at(sc[min(i0 + 7, len(sc) - 1)], 81)[0]; notes.append((1.75, top, 1.6)); notes += [(3.5, near(top - 2), 0.24), (3.75, near(top - 4), 0.24)]
    elif kind == 'fall':
        top = chord_at(76, 81)[-1]; i0 = sc.index(top)
        for j in range(8): notes.append((j * 0.25, sc[max(i0 - j, 0)], 0.24))
        land = chord_at(64, 71)[0]; notes += [(2, land, 1.0), (3, near(land + 3), 0.5), (3.5, chord_at(land + 4, 81)[0], 0.5)]
    elif kind == 'trill':
        a = chord_at(70, 77)[0]; b = sc[sc.index(a) + 1]
        for j in range(8): notes.append((j * 0.25, (a, b)[j % 2], 0.22))
        hi = chord_at(a + 5, 81)[0]; notes += [(2, hi, 1.5), (3.5, near(hi - 2), 0.45)]
    elif kind == 'hold':
        tgt = chord_at(71, 79)[-1]; notes += [(0, near(tgt - 2), 0.22), (0.25, tgt, 2.6), (3, near(tgt - 3), 0.45), (3.5, near(tgt - 1), 0.45)]
    else:   # call
        lo = chord_at(64, 70)[0]; hi = chord_at(lo + 5, 79)[0]
        notes += [(0, lo, 0.4), (0.5, hi, 0.4), (1, hi, 0.9), (2, lo, 0.4), (2.5, hi, 0.4), (3, chord_at(hi + 2, 81)[0], 0.9)]
    for q, k, l in notes: m.add(track, st + q, v_wind_fife(_midi_hz(k), l * m.beat, (0.55 if l < 0.3 else 0.62) * vel), pan=pan)


def _archer_groove(m, b, st, cf, cn, swing_hits=((0, 0.55), (1.5, 0.4), (2.5, 0.45))):
    """弓長のどっしりした土台：弓弦の8分のくり返す型（根音・根音・5度・オクターブ…）・樹皮の太鼓・ティンパニ"""
    import make_bgm as OB
    root = chord(cn, 2)[0]
    for i, k in enumerate((1, 1, 1.5, 2, 1, 1.5, 1.335, 1.5)): m.add('pluck', st + i * 0.5, p_bowstring(root * k, 0.55 if i in (0, 4) else 0.4), pan=-0.2 if i % 2 else 0.05)
    for q, v in swing_hits: m.add('orgd', st + q, p_bark_drum(v, True), pan=0.05)
    for q in (1, 3): m.add('orgd', st + q, p_bark_drum(0.42, False), pan=0.3)
    m.add('orgd', st, OB.timpani(root, 0.4))


ARCHER_KINDS = ['run', 'hold', 'fall', 'call', 'run', 'trill', 'fall', 'run']


@song('sketch_ch2_archer_d')
def sketch_ch2_archer_d(p=None):
    """D 風を射る笛：ホの短調→嬰ヘの短調・120・4拍子・16小節（32秒）。下は弓弦の8分のくり返す型・樹皮の太鼓・ティンパニ・サイン波のキックでどっしり。
    その上で風の横笛が自由に戦う（駆け上がる矢・駆け下り・トリル・長く伸ばす・呼び声を小節ごとに変える）。狩りの角笛とホルンが下で長い音の旋律を支える
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    import make_bgm as OB
    P = [_tpc(c, -5) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    theme = _tp(C2B_MEL_C, -5 - 12)
    mel = theme + [(32 + q, _tpn(nn, 2), l) for q, nn, l in theme]

    def extra(m, b, st, cf, cn):
        _archer_groove(m, b, st, cf, cn)
        key = 64 if b < 8 else 66
        _free_fife(m, st, key, cf, ARCHER_KINDS[b % 8], 1.0, (0, 2, 3, 5, 7, 8, 11) if cn.endswith('7') and b % 8 == 6 else (0, 2, 3, 5, 7, 8, 10))
        if b % 4 == 3: m.add('fx', st + 3.5, p_arrow(0.35), pan=rng.uniform(-0.6, 0.6))

    def double(m, q, f, l):
        d = l * m.beat * 0.95
        m.add('org2', q, v_hunting_horn(f, d, 0.5), pan=-0.15); m.add('org2', q, OB.horns(f, d, 0.25), pan=-0.3)
    cfg = dict(padwave='saw', padcut=1000, pad=0.12, leadwave='tri', lead=0.0, bass_pat=[(0, 1.4, 1), (1.5, 0.9, 1), (2.5, 1.4, 1)], basswave='sq', bass=0.26, kicks=[0, 1.5, 2.5], kick=0.4,
               claps=[], hat_step=0, hat=0.0, rev=(2.2, 5000), rev_level=1.4, double=double, org1=0.38, org2=0.45, orgd=0.5, pluck=0.8, fx=0.45, crash_bars=(0, 8))
    cfg.update(p or {})
    return image(120, 4, prog, mel, cfg, extra)


@song('sketch_ch2_archer_e')
def sketch_ch2_archer_e(p=None):
    """E 渡しの激流：イの短調→ロの短調・138・4拍子・16小節（約28秒）。D より速く、低音が16分で裏に食い込む（弓弦が 3＋3＋2 の型、キックが 1・2拍半・4拍）。
    風の横笛は同じく自由に戦い、駆け上がりと駆け下りが多い。狩りの角笛とホルンが長い音の旋律
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    import make_bgm as OB
    P = list(P_AMIN)
    prog = P + [_tpc(c, 2) for c in P]
    theme = _tp(C2B_MEL_C, -12)
    mel = theme + [(32 + q, _tpn(nn, 2), l) for q, nn, l in theme]
    kinds = ['run', 'fall', 'run', 'trill', 'fall', 'run', 'call', 'fall']

    def extra(m, b, st, cf, cn):
        root = chord(cn, 2)[0]
        for i, k in enumerate((1, 1, 1, 2, 1, 1, 1.5, 1.5)):
            q = (0, 0.75, 1.5, 2, 2.5, 3.25, 3.5, 3.75)[i]
            m.add('pluck', st + q, p_bowstring(root * k, 0.55 if q in (0, 1.5, 2.5) else 0.4), pan=-0.15)
        for q, v in ((0, 0.55), (1.5, 0.4), (3, 0.45)): m.add('orgd', st + q, p_bark_drum(v, True))
        for q in (1, 2, 3.5): m.add('orgd', st + q, p_bark_drum(0.4, False), pan=0.3)
        m.add('orgd', st, OB.timpani(root, 0.4))
        _free_fife(m, st, 69 if b < 8 else 71, cf, kinds[b % 8], 1.0, (0, 2, 3, 5, 7, 8, 11) if b % 8 == 6 else (0, 2, 3, 5, 7, 8, 10))

    def double(m, q, f, l):
        d = l * m.beat * 0.95
        m.add('org2', q, v_hunting_horn(f, d, 0.5), pan=-0.15); m.add('org2', q, OB.horns(f, d, 0.25), pan=-0.3)
    cfg = dict(padwave='saw', padcut=1000, pad=0.12, leadwave='tri', lead=0.0, bass_pat=[(0, 0.7, 1), (0.75, 0.7, 1), (1.5, 0.45, 1), (2.5, 0.7, 1), (3.25, 0.6, 1)], basswave='sq', bass=0.26,
               kicks=[0, 2.5, 3.75], kick=0.4, claps=[], hat_step=0, hat=0.0, rev=(2.0, 5000), rev_level=1.3, double=double, org1=0.38, org2=0.45, orgd=0.5, pluck=0.8, fx=0.45, crash_bars=(0, 8))
    cfg.update(p or {})
    return image(138, 4, prog, mel, cfg, extra)


@song('bgm_boss_ch2_s4')
def bgm_boss_ch2_s4(p=None):
    """渡しの激流（2章ステージ4・浅瀬の渡しのボス「浅瀬の弓長」）：イの短調→ロの短調・138・4拍子・32小節（約56秒）。試作E から仕上げた（2026-11-12）。
    開発者「あまりにも平坦というか、立体感がない。8章のころに指示した曲の作り方をもう一度意識して」→ 新しい作り方の空間づくりを入れた：
      ・前と奥：弓弦の型は響きを少なく真ん中の前に、太鼓は少し奥、角笛とホルンと合唱は響きを多く奥に、風の横笛は真ん中でピンポン・ディレイ（付点8分）が左右へ飛ぶ
      ・左右の広がり：スーパーソウのパッドを左右に広く、シンセの細かい音型（三角波のはじき）が16分で左右に跳ぶ、矢の風切りが左右を横切る
      ・呼吸：キックでパッドと低音と残響が沈む（サイドチェイン）
      ・盛り上がりと引き：前奏で少しずつ加わり、ブレイクで太鼓が抜けて奥行きだけが残り、ライザーで次へ。区切りの頭に銅鑼
    【進行と感情】
      構え 1〜4     弓弦の型だけ → キック → 太鼓。角笛の号令。ライザー
      激流 5〜12    i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）：全部がそろい、横笛が自由に戦う。角笛とホルンが長い旋律
      狙い 13〜16   ♭VImaj7–iv7–♭VII–V7/v（ブレイク）：太鼓が抜け、パッドが広がり、横笛が長く伸ばした音をディレイで左右へ
      激流 17〜24   1音上（ロの短調）。シンセの細かい音型が加わる
      頂 25〜32     ロの短調で、ささやき合唱が旋律を5声で、横笛は駆け上がりと駆け下り。E7（イの短調の V）で頭へ
    【この弓長だけの楽器】弓弦・狩りの角笛・矢の風切り・風の横笛"""
    import make_bgm as OB
    P = list(P_AMIN)
    P2 = [_tpc(c, 2) for c in P]
    prog = ['Am', 'Am', 'Bb', 'E7'] + P + ['Fmaj7', 'Dm7', 'G', 'F#7'] + P2 + P2[:7] + ['E7']
    theme = _tp(C2B_MEL_C, -12)
    mel = [(16 + q, nn, l) for q, nn, l in theme] + [(64 + q, _tpn(nn, 2), l) for q, nn, l in theme]
    climax = [(96 + q, _tpn(nn, 2), l) for q, nn, l in C2B_MEL_C if q < 28] + [(124, 'G#4', 2), (126, 'B4', 2)]
    kinds = ['run', 'fall', 'run', 'trill', 'fall', 'run', 'call', 'fall']
    call = [(0, 'A3', 1.5), (1.5, 'C4', 0.5), (2, 'E4', 2), (4, 'E4', 1), (5, 'D4', 1), (6, 'B3', 2), (8, 'A3', 1.5), (9.5, 'C4', 0.5), (10, 'E4', 1), (11, 'G4', 1), (12, 'G#4', 4)]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2 if b < 16 else 3 if b < 24 else 4
        root = chord(cn, 2)[0]
        brk = sec == 2
        # 弓弦の型（前・真ん中・響き少なく）
        if not brk or b == 15:
            for i, k in enumerate((1, 1, 1, 2, 1, 1, 1.5, 1.5)):
                q = (0, 0.75, 1.5, 2, 2.5, 3.25, 3.5, 3.75)[i]
                m.add('orgd', st + q, p_bowstring(root * k, 0.55 if q in (0, 1.5, 2.5) else 0.4), pan=0.0)
        else:
            for q in (0, 2.5): m.add('orgd', st + q, p_bowstring(root, 0.4), pan=0.0)
        # キックと太鼓（前奏で少しずつ・ブレイクで抜ける）
        if (sec == 0 and b >= 2) or sec in (1, 3, 4):
            for q in (0, 2.5, 3.75): m.kick('kick', st + q, d_kick(0.9 if q == 0 else 0.7))
        if (sec == 0 and b >= 3) or sec in (1, 3, 4):
            for q, v in ((0, 0.5), (1.5, 0.38), (3, 0.42)): m.add('fx', st + q, p_bark_drum(v, True), pan=-0.1)
            for q in (1, 2, 3.5): m.add('fx', st + q, p_bark_drum(0.36, False), pan=0.35)
            for q in (1, 3): m.add('clap', st + q, d_clap(0.35))
            for i in range(8): m.add('hat', st + i * 0.5 + 0.5 * (i % 2 == 0) * 0, d_hat(0.5 if i % 2 else 0.3), pan=0.4 if i % 2 else -0.3)
            m.add('fx', st, OB.timpani(root, 0.35), pan=0.0)
        if brk:
            for i in range(8): m.add('fx', st + 2 + i * 0.25, OB.timpani(root, 0.08 + 0.03 * i)) if b == 15 else None
        # パッド（左右に広いスーパーソウ）と、シンセの細かい音型（左右に跳ぶ）
        if sec >= 3:
            for i in range(16): m.add('pluck', st + i * 0.25, v_pluck(cf[(0, 1, 2, 1)[i % 4]] * 4, 0.6 if i % 4 == 0 else 0.4, 0.6), pan=-0.6 if i % 2 else 0.6)
        # 風の横笛（真ん中・ディレイで左右へ）
        if sec == 2:
            hold = (('C5', 3.5), ('F5', 3.5), ('D5', 3.5), ('A#4', 3.5))[b - 12]
            m.add('lead', st, v_wind_fife(hz(hold[0]), hold[1] * m.beat, 0.6), pan=0.0)
        elif sec >= 1:
            key = 69 if sec == 1 else 71
            _free_fife(m, st, key, cf, kinds[b % 8], 1.0 if sec != 4 else 0.85, (0, 2, 3, 5, 7, 8, 11) if b % 8 == 6 else (0, 2, 3, 5, 7, 8, 10), track='lead', pan=0.0)
        # 矢の風切り（左右を横切る）・ライザー・銅鑼
        if b % 4 == 3 and not brk: m.add('fx', st + 3.5, p_arrow(0.4), pan=(-0.7, 0.7)[b // 4 % 2])
        if b in (3, 15, 23): m.add('fx', st, d_riser(4 * m.beat, 0.25))
        if b in (4, 16, 24): m.add('fx', st, OB.gong(0.35), pan=0.0)
        if sec == 4 and b % 2 == 0: harm_elf5(m, 'org2', st, cf[1] * 2 if cf[1] * 2 <= hz('D5') else cf[1], cf, 7.8 * m.beat, 0.5)
        if b == 0:
            for q, nn, l in call: m.add('org2', q, v_hunting_horn(hz(nn), l * m.beat * 0.95, 0.7), pan=-0.35)
            for q, nn, l in mel: double(m, q, hz(nn), l)   # 角笛とホルンの長い旋律（lead の線はシンセを使わないので、ここで鳴らす）
            for q, nn, l in climax: harm_elf5(m, 'org1', q, hz(nn) / 2, chord(prog[int(q // 4)]), l * m.beat * 0.95, 0.9, 'u')

    def double(m, q, f, l):
        d = l * m.beat * 0.95
        m.add('org2', q, v_hunting_horn(f, d, 0.5), pan=-0.35); m.add('org2', q, OB.horns(f, d, 0.25), pan=0.35)
    cfg = dict(padwave='saw', padcut=1300, pad=0.35, duck_pad=0.5, leadwave='tri', lead=0.4, lead_dly=0.28, bright=0.6, bass_pat=[(0, 0.7, 1), (0.75, 0.7, 1), (1.5, 0.45, 1), (2.5, 0.7, 1), (3.25, 0.6, 1)],
               basswave='sq', bass=0.26, duck_bass=0.45, kicks=[], kick=0.45, claps=[], clap=0.25, hat_step=0, hat=0.1, org_rev=0.4, rev=(2.4, 5000), rev_level=1.6, dly_beats=0.75,
               org1=0.4, org2=0.45, orgd=0.8, pluck=0.22, fx=0.5, crash_bars=())
    cfg.update(p or {})
    m, x = image(138, 4, prog, [], cfg, extra)
    return m, _level_sections(m, x, [0, 4, 12, 16, 24])


# ━━━━━━━━━━ 2章ステージ8（樹上の里）のボス「樹の巫女と守り人」の試作（2026-11-12）━━━━━━━━━━
# 開発者：「聖なる巫女と、巫女を幼い時から守ってきた最強の護衛の二人を表して。神秘を感じる合唱と、何かしらの新しい楽器で特別な雰囲気を」
# この2人だけの楽器：巫女の声（v_maiden_voice。澄んだ独唱）・グラスハープ（p_glass_harp。こすって鳴らすガラスの器、清らかで神秘的）／ 守り人の大弦（v_great_viol。深く強い弓の大弦）・根の太鼓（p_root_drum。大樹の根を打つ）
# 空間：守り人は前で乾いて、巫女と合唱は奥で響く。グラスハープは左右に広く、パッドはキックで呼吸する
def v_maiden_voice(f, dur, vel=1.0, vowel='a'):
    """巫女の声：澄んだ女声の独唱。息は少なく、ゆっくり揺れる（E5 まで。高い声は浮くので）"""
    while f > hz('E5'): f /= 2
    n = int((dur + 0.6) * SR); t = np.arange(n) / SR
    vib = 1 + 0.007 * np.sin(2 * np.pi * 5.3 * t) * np.clip((t - 0.35) / 0.5, 0, 1)
    x = saw(f * vib, n) * 0.8 + saw(f * vib * 1.003, n) * 0.2
    fm = {'a': ((700, 1100), (1150, 1500)), 'o': ((450, 700), (800, 1100)), 'u': ((300, 450), (700, 950))}[vowel]
    y = bp(x, *fm[0]) * 1.0 + bp(x, *fm[1]) * 0.45 + lowpass(x, 400, 0.7) * 0.2 + bp(noise(n), fm[0][0], fm[1][1]) * 0.03
    y = tame(lowpass(y, 2400, 0.7), 9)
    return y / (np.abs(y).max() + 1e-9) * adsr(n, 0.25, 0.4, 0.92, 0.5, dur) * vel


def p_glass_harp(f, vel=1.0, dur=3.0):
    """グラスハープ：水を張ったガラスの器の縁を指でこする、清らかで神秘的な持続音。2つの音がわずかにうなる（E5 まで。ガラスは浮くので低く柔らかく）"""
    while f > hz('E5'): f /= 2
    n = int((dur + 0.8) * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * f * t) + np.sin(2 * np.pi * f * 1.004 * t) * 0.8 + np.sin(2 * np.pi * f * 2 * t) * 0.12
    x *= 1 + 0.08 * np.sin(2 * np.pi * 2.7 * t)
    x = tame(lowpass(x, 2200, 0.7), 10)
    return x / (np.abs(x).max() + 1e-9) * adsr(n, 0.35, 0.5, 0.85, 0.8, dur) * vel


def v_great_viol(f, dur, vel=1.0, bite=1.0):
    """守り人の大弦：深く強い弓の大弦。弓が弦に食い込む「ガッ」という頭と、太い胴鳴り（A1〜D3 に収める）"""
    while f > hz('D3'): f /= 2
    while f < hz('A1'): f *= 2
    n = int((dur + 0.4) * SR); t = np.arange(n) / SR
    x = saw(f, n) * 0.7 + square(f * 1.001, n, 0.45) * 0.3 + np.sin(2 * np.pi * f * t) * 0.4
    y = lowpass(x, 500 + 900 * np.exp(-t / 0.08) * bite, 0.8)
    y += bp(noise(n), 300, 1500) * np.exp(-t / 0.03) * 0.25 * bite   # 弓が食い込む音
    y = tame(y, 5)
    return y / (np.abs(y).max() + 1e-9) * adsr(n, 0.02, 0.25, 0.8, 0.25, dur) * vel


def p_root_drum(vel=1.0):
    """根の太鼓：大樹の根を打つような、木の胴の深い太鼓。低いうなりと、木の「コン」が一緒に鳴る"""
    n = int(1.0 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * np.cumsum(46 * (1 + 0.4 * np.exp(-t / 0.03))) / SR) * np.exp(-t / 0.35)
    x += np.sin(2 * np.pi * 170 * t) * np.exp(-t / 0.06) * 0.45 + bp(noise(n), 250, 900) * np.exp(-t / 0.015) * 0.3
    return hp(np.tanh(x * 1.2), 30, 2) * vel


def _maiden_layers(m, q, f, l, k=1.0):
    """巫女の旋律を3つで重ねる：巫女の声（奥）・グラスハープ（左右に広く）・弦の合奏（1オクターブ下、薄く）"""
    import make_bgm as OB
    d = l * m.beat * 0.95
    m.add('org1', q, v_maiden_voice(f, d, 0.6 * k), pan=0.0)
    m.add('org2', q, p_glass_harp(f, 0.3 * k, d), pan=-0.5); m.add('org2', q + 0.01, p_glass_harp(f, 0.25 * k, d), pan=0.5)
    m.add('org2', q, OB.strings(f / 2, d, 0.05 * k, att=0.3, rel=0.6), pan=0.2)


C2S_MEL = [(0, 'E5', 3), (3, 'C5', 1), (4, 'D5', 2), (6, 'F5', 2), (8, 'D5', 3), (11, 'B4', 1), (12, 'E5', 4),
           (16, 'C5', 2), (18, 'A4', 2), (20, 'A4', 2), (22, 'D5', 2), (24, 'B4', 2), (26, 'G#4', 2), (28, 'F5', 2), (30, 'D5', 2)]   # 祈りの旋律（イの短調で書き、移す）
C2S_ROWS_MAIDEN = [[('E5', 2), ('C5', 1)], [('D5', 2), ('F5', 1)], [('D5', 2), ('B4', 1)], [('E5', 3)], [('C5', 2), ('A4', 1)], [('D5', 2), ('F5', 1)], [('G#4', 2), ('B4', 1)], [('F5', 2), ('D5', 1)]]
C2S_ROWS_GUARD = [[('A2', 2), ('E3', 1)], [('D3', 2), ('F3', 1)], [('G2', 2), ('B2', 1)], [('C3', 2), ('E3', 1)], [('F2', 2), ('A2', 1)], [('B2', 2), ('D3', 1)], [('E2', 2), ('G#2', 1)], [('Bb2', 2), ('D3', 1)]]


@song('sketch_ch2_shrine_a')
def sketch_ch2_shrine_a(p=None):
    """A 祈りと剣：嬰ヘの短調→嬰トの短調・112・4拍子・16小節（約34秒）。下で守り人の大弦が8分で力強く刻み（前で乾いて）、根の太鼓とキックが1拍目と2拍半。
    上で巫女の声が祈りの旋律をゆっくり（奥で響いて）、グラスハープが左右に広く重なる。ささやき合唱が5声で神秘の和音を
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    P = [_tpc(c, -3) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _tp(C2S_MEL, -3)
    mel = m1 + [(32 + q, _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        root = chord(cn, 2)[0]
        for i, k in enumerate((1, 1, 2, 1, 1.5, 1, 2, 1.5)): m.add('orgd', st + i * 0.5, v_great_viol(root * k, 0.45 * m.beat, 0.7 if i in (0, 4) else 0.5), pan=0.0)
        for q in (0, 2.5): m.kick('kick', st + q, d_kick(0.8)); m.add('fx', st + q, p_root_drum(0.6), pan=-0.1)
        for q in (1, 3): m.add('fx', st + q, p_bark_drum(0.35, False), pan=0.35)
        if b % 2 == 0: harm_elf5(m, 'org2', st, cf[1] * 2 if cf[1] * 2 <= hz('D5') else cf[1], cf, 7.8 * m.beat, 0.55)
        for i in range(8): m.add('pluck', st + i * 0.5, p_glass_harp(cf[(0, 1, 2, 1)[i % 4]] * 2, 0.18, 0.4 * m.beat), pan=-0.6 if i % 2 else 0.6)

    def double(m, q, f, l): _maiden_layers(m, q, f, l, 1.0 if q < 32 else 1.1)
    cfg = dict(padwave='saw', padcut=1200, pad=0.3, duck_pad=0.5, leadwave='tri', lead=0.0, bass_pat=[(0, 1.8, 1), (2.5, 1.4, 1)], basswave='sq', bass=0.22, duck_bass=0.4, kicks=[], kick=0.45,
               claps=[], hat_step=0, hat=0.0, org_rev=0.45, rev=(3.0, 5000), rev_level=1.8, dly_beats=0.75, double=double, org1=0.45, org2=0.45, orgd=0.7, pluck=0.3, fx=0.5, crash_bars=())
    cfg.update(p or {})
    return image(112, 4, prog, mel, cfg, extra)


@song('sketch_ch2_shrine_b')
def sketch_ch2_shrine_b(p=None):
    """B 結界の儀：ハの短調→ニの短調・12/8（8分＝246、付点4分＝82）・16小節（約47秒）。結界を張る儀式。グラスハープが3つずつの分散和音で左右に転がり、
    ささやき合唱が祈りの旋律を5声でハモり、巫女の声がその上で同じ旋律を一人で。守り人の大弦は長い音で下から支え、根の太鼓が付点の1拍目と3拍目に
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    P = [_tpc(c, 3) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _to128(_tp(C2S_MEL, 3 - 12))
    mel = m1 + [(96 + q, _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        root = chord(cn, 2)[0]
        for i in range(12): m.add('pluck', st + i, p_glass_harp(cf[i % 3] * (2 if (i // 3) % 2 else 1) * 2, 0.22, 1.2 * m.beat), pan=-0.4 if (i // 3) % 2 else 0.4)   # 左右に転がる（モノラルで痩せないよう ±0.4）
        m.add('orgd', st, v_great_viol(root, 11.5 * m.beat, 0.6, 0.6), pan=0.0)
        for q, v in ((0, 0.6), (6, 0.45)): m.kick('kick', st + q, d_kick(0.7)); m.add('fx', st + q, p_root_drum(v), pan=-0.1)
        for q in (3, 9): m.add('fx', st + q, p_seed_rattle(0.3), pan=0.4)

    def double(m, q, f, l):
        d = l * m.beat * 0.95
        harm_elf5(m, 'org2', q, f, chord(prog[int(q // 12)]), d, 0.8, 'u')
        m.add('org1', q, v_maiden_voice(f, d, 0.5), pan=0.0)
    cfg = dict(padwave='saw', padcut=1100, pad=0.3, duck_pad=0.45, leadwave='tri', lead=0.0, bass_pat=[(0, 5.8, 1), (6, 5.8, 1)], basswave='sq', bass=0.2, duck_bass=0.35, kicks=[], kick=0.4,
               claps=[], hat_step=0, hat=0.0, org_rev=0.38, rev=(3.4, 4500), rev_level=1.6, dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.6, pluck=0.3, fx=0.5, crash_bars=())
    cfg.update(p or {})
    return image(246, 12, prog, mel, cfg, extra)


@song('sketch_ch2_shrine_c')
def sketch_ch2_shrine_c(p=None):
    """C 幼き日からの誓い：ニの短調→ホの短調・3拍子・138・16小節（約21秒）。二人の二重唱：守り人の大弦が下で力強い旋律を（前で）、巫女の声が上で答える（奥で）。
    幼い時から巫女を守ってきた護衛と、守られてきた巫女が、初めて並んで戦う。根の太鼓が1拍目、樹皮の太鼓が2・3拍目、グラスハープの和音が左右に、ささやき合唱が5声で
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    P = [_tpc(c, 5) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    up5 = lambda rows, s: [[(_tpn(nn, s), l) for nn, l in r] for r in rows]
    mm = _bar3_mel(up5(C2S_ROWS_MAIDEN, 5 - 12), 0) + _bar3_mel(up5(C2S_ROWS_MAIDEN, 7 - 12), 8)
    gg = _bar3_mel(up5(C2S_ROWS_GUARD, 5), 0) + _bar3_mel(up5(C2S_ROWS_GUARD, 7), 8)

    def extra(m, b, st, cf, cn):
        root = chord(cn, 2)[0]
        m.kick('kick', st, d_kick(0.8)); m.add('fx', st, p_root_drum(0.6), pan=-0.1)
        for q in (1, 2): m.add('fx', st + q, p_bark_drum(0.32, False), pan=0.35)
        for j, f in enumerate(cf[:3]): m.add('pluck', st, p_glass_harp(f * 2, 0.2, 2.9 * m.beat), pan=(-0.6, 0.0, 0.6)[j])
        harm_elf5(m, 'org2', st, cf[1] * 2 if cf[1] * 2 <= hz('D5') else cf[1], cf, 2.95 * m.beat, 0.5)
        if b == 0:
            for q, nn, l in gg: m.add('orgd', q, v_great_viol(hz(nn), l * m.beat * 0.95, 0.75), pan=0.0)
            for q, nn, l in mm: m.add('org1', q + 0.5, v_maiden_voice(hz(nn), (l - 0.5) * m.beat * 0.95 if l > 1 else l * m.beat * 0.9, 0.55), pan=0.0)   # 半拍遅れて答える

    cfg = dict(padwave='saw', padcut=1100, pad=0.3, duck_pad=0.45, leadwave='tri', lead=0.0, bass_pat=[(0, 2.8, 1)], basswave='sq', bass=0.18, duck_bass=0.35, kicks=[], kick=0.45,
               claps=[], hat_step=0, hat=0.0, org_rev=0.45, rev=(3.0, 5000), rev_level=1.8, dly_beats=1.5, org1=0.45, org2=0.45, orgd=0.7, pluck=0.3, fx=0.5, crash_bars=())
    cfg.update(p or {})
    return image(138, 3, prog, [], cfg, extra)


@song('bgm_boss_ch2_s8')
def bgm_boss_ch2_s8(p=None):
    """結界の儀（2章ステージ8・樹上の里のボス「樹の巫女と守り人」）：ハの短調→ニの短調・12/8（8分＝288、付点4分＝96）・24小節（60秒）。試作B から仕上げた（2026-11-12）。
    聖なる巫女と、巫女を幼い時から守ってきた最強の護衛。開発者「B がいい感じ。ただ戦闘中の曲としては少しゆったりすぎる。メリハリをつけて」→ 速くし（付点4分 82→96）、
    守り人の大弦を長い音から駆ける「タータ・タータ」の刻みに、根の太鼓とキックを強く、木の実の鳴子を細かく。激しい「守り」と静かな「祈り」を交互にして、ライザーと銅鑼で次へ
    【進行と感情】
      結界 1〜2   グラスハープと合唱だけ（神秘）。ライザー
      守り 3〜10  i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）：守り人が駆け、合唱が祈りの旋律を5声で、巫女がその上で一人で
      祈り 11〜14 ♭VImaj7–iv7–ii°7–V7/ii（ブレイク）：太鼓が抜け、巫女の長い祈りとグラスハープだけ。最後にティンパニの連打とライザー
      守り 15〜22 1音上（ニの短調）。シンセの細かい音型が左右に転がる
      戻り 23〜24 ♭VI–V7（ハの短調へ）：頭の結界へ
    【空間】守り人の大弦と太鼓は手前で乾いて、巫女と合唱は奥で響き、グラスハープは左右に。キックでパッドと低音が呼吸する
    【この2人だけの楽器】巫女の声・グラスハープ ／ 守り人の大弦・根の太鼓"""
    import make_bgm as OB
    P = [_tpc(c, 3) for c in P_AMIN]
    P2 = [_tpc(c, 2) for c in P]
    prog = ['Cm', 'Cm'] + P + ['Abmaj7', 'Fm7', 'Dm7b5', 'A7'] + P2 + ['Ab', 'G7']
    m1 = _to128(_tp(C2S_MEL, 3 - 12))
    mel = [(24 + q, nn, l) for q, nn, l in m1] + [(168 + q, _tpn(nn, 2), l) for q, nn, l in m1] + [(264, 'C5', 6), (270, 'Ab4', 6), (276, 'B4', 6), (282, 'D5', 6)]
    pray = [(120, 'C5', 12), (132, 'Ab4', 12), (144, 'F4', 6), (150, 'Ab4', 6), (156, 'C#5', 6), (162, 'E4', 6)]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 2 else 1 if b < 10 else 2 if b < 14 else 3 if b < 22 else 4
        root = chord(cn, 2)[0]
        hot = sec in (1, 3, 4)
        roll_pan = 0.4 if sec != 2 else 0.5
        for i in range(12): m.add('org2', st + i, p_glass_harp(cf[i % 3] * (2 if (i // 3) % 2 else 1) * 2, 0.2 if hot else 0.26, 1.2 * m.beat), pan=-roll_pan if (i // 3) % 2 else roll_pan)
        if hot:
            for q, l, k in ((0, 2, 1), (2, 1, 1), (3, 2, 1.5), (5, 1, 1), (6, 2, 1), (8, 1, 2), (9, 2, 1.5), (11, 1, 1)):   # 守り人が駆ける（タータ・タータ）
                m.add('orgd', st + q, v_great_viol(root * k, l * m.beat * 0.9, 0.75 if q in (0, 6) else 0.55), pan=0.0)
            for q in (0, 6): m.kick('kick', st + q, d_kick(0.9)); m.add('fx', st + q, p_root_drum(0.6), pan=-0.1)
            m.kick('kick', st + 10, d_kick(0.6))
            for q in (3, 9): m.add('fx', st + q, p_bark_drum(0.42, False), pan=0.35)
            for q in (1, 2, 4, 5, 7, 8, 10, 11): m.add('fx', st + q, p_seed_rattle(0.22 if q % 3 == 2 else 0.14), pan=0.45)
        else:
            m.add('orgd', st, v_great_viol(root, 11.5 * m.beat, 0.5, 0.4), pan=0.0)
        if sec == 3:
            for i in range(12): m.add('pluck', st + i, v_pluck(cf[(0, 1, 2)[i % 3]] * 4, 0.5 if i % 3 == 0 else 0.35, 0.6), pan=-0.6 if i % 2 else 0.6)
        if b == 13:
            for i in range(12): m.add('fx', st + i, OB.timpani(root, 0.08 + 0.035 * i))
        if b in (1, 13, 21): m.add('fx', st, d_riser(12 * m.beat, 0.25))
        if b in (2, 14): m.add('fx', st, OB.gong(0.35))
        if sec == 0: harm_elf5(m, 'org1', st, cf[1] * 2 if cf[1] * 2 <= hz('D5') else cf[1], cf, 11.8 * m.beat, 0.8)
        if sec == 2:
            harm_elf5(m, 'org1', st, cf[1] * 2 if cf[1] * 2 <= hz('D5') else cf[1], cf, 11.8 * m.beat, 0.7)
        if b == 0:
            for q, nn, l in pray: m.add('org1', q, v_maiden_voice(hz(nn), l * m.beat * 0.95, 0.7), pan=0.0)

    def double(m, q, f, l):
        d = l * m.beat * 0.95
        harm_elf5(m, 'org2', q, f, chord(prog[int(q // 12)]), d, 0.8, 'u')
        m.add('org1', q, v_maiden_voice(f, d, 0.5), pan=0.0)
    cfg = dict(padwave='saw', padcut=1200, pad=0.3, duck_pad=0.5, leadwave='tri', lead=0.0, bass_pat=[(0, 2.8, 1), (3, 2.8, 1), (6, 2.8, 1), (9, 2.8, 1)], basswave='sq', bass=0.22, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.4, rev=(3.0, 4500), rev_level=1.6, dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.7, pluck=0.22, fx=0.5, crash_bars=())
    cfg.update(p or {})
    m, x = image(288, 12, prog, mel, cfg, extra)
    return m, _level_sections(m, x, [0, 2, 10, 14, 22], 12)


# ━━━━━━━━━━ 2章ステージ12（世界樹）のボス「エルフの王子の分身」の試作（2章の最後のボス。2026-11-12）━━━━━━━━━━
# 王子本人ではなく分身の魔法で作られた写し（本人は姿を見せない）。写しは本体と同じ動きで同時に攻撃し、HP 5割で2体→3体に。世界樹の光が本体を守る。王家の細剣と世界樹の弓
# この王子だけの楽器：幻の弦（v_phantom_viol。写し：少し透けて揺らぐ弓の弦。同じ旋律を左・真ん中・右の写しが同時に弾き、後半は4つに）・王家の細剣（p_rapier。速く鋭く空を切る）・王家の喇叭（v_royal_trumpet）
# 世界樹の加護＝ささやき合唱のふくらみ
def v_phantom_viol(f, dur, vel=1.0, wob=1.0):
    """幻の弦：分身の魔法で作られた写しの弦。音程がゆっくり揺らぎ、少し透けた（息の多い）弓の弦（G5 まで。音が丸いので浮かない）"""
    while f > hz('G5'): f /= 2
    n = int((dur + 0.4) * SR); t = np.arange(n) / SR
    g = f * (1 + 0.006 * wob * np.sin(2 * np.pi * rng.uniform(0.6, 1.2) * t + rng.uniform(0, 6.3)) + 0.004 * np.sin(2 * np.pi * 5.4 * t))
    x = (saw(g, n) + saw(g * 1.006, n) * 0.6) / 1.6
    y = lowpass(x, 2000, 0.7) * 0.8 + bp(noise(n), f, min(f * 4, 3000)) * 0.08
    y = tame(y, 8)
    return y / (np.abs(y).max() + 1e-9) * adsr(n, 0.08, 0.3, 0.85, 0.3, dur) * vel


def _phantom_canon(m, q, f, l, clones=3, lag=0.0, vel=1.0, track='org1'):
    """写しが同じ旋律を同時に弾く：左・真ん中・右（clones=4 で後ろにもう1つ）。lag は写しのずれ（拍。0 なら同時、揺らぐだけ）"""
    pans = (0.0, -0.65, 0.65, 0.3)[:clones]
    for i, pn in enumerate(pans):
        m.add(track, q + i * lag + i * 0.012 / m.beat, v_phantom_viol(f * (1, 1.002, 0.998, 1.001)[i], l * m.beat * 0.95, (0.5, 0.36, 0.36, 0.3)[i] * vel), pan=pn)


def p_rapier(vel=1.0):
    """王家の細剣：細い刃が速く空を切る「シュッ」と、短く低めの刃の鳴り（金属は浮くので低く短く）"""
    n = int(0.35 * SR); t = np.arange(n) / SR
    sw = lowpass(bp(noise(n), 700, 2200), 800 + 1800 * np.clip(t / 0.08, 0, 1), 1.2) * np.sin(np.pi * np.clip(t / 0.12, 0, 1)) * (t < 0.12)
    ring = (np.sin(2 * np.pi * 620 * t) + 0.5 * np.sin(2 * np.pi * 910 * t)) * np.exp(-np.clip(t - 0.1, 0, None) / 0.05) * (t >= 0.1) * 0.35
    x = tame(lowpass(sw + ring, 2400, 0.7), 10)
    return x / (np.abs(x).max() + 1e-9) * vel


def v_royal_trumpet(f, dur, vel=1.0):
    """王家の喇叭：エルフの王家の細い喇叭。気品のある明るい金管だが、高く刺さらないよう丸く（G5 まで）"""
    while f > hz('G5'): f /= 2
    n = int((dur + 0.4) * SR); t = np.arange(n) / SR
    g = f * (1 + 0.003 * np.sin(2 * np.pi * 5.2 * t) * np.clip((t - 0.25) / 0.4, 0, 1))
    x = (saw(g, n) + saw(g * 1.003, n)) / 2
    env = adsr(n, 0.03, 0.3, 0.85, 0.25, dur)
    y = lowpass(x, 700 + 1700 * env, 0.9) * env
    y = tame(y, 9)
    return y / (np.abs(y).max() + 1e-9) * vel


C2P_MEL = [(0, 'A4', 1.5), (1.5, 'B4', .5), (2, 'C5', 1), (3, 'E5', 1), (4, 'F5', 2), (6, 'E5', 1), (7, 'D5', 1), (8, 'B4', 1.5), (9.5, 'C5', .5), (10, 'D5', 1), (11, 'G5', 1),
           (12, 'E5', 3), (15, 'D5', 1), (16, 'C5', 1.5), (17.5, 'D5', .5), (18, 'E5', 1), (19, 'A5', 1), (20, 'F5', 2), (22, 'D5', 1), (23, 'B4', 1),
           (24, 'G#4', 1), (25, 'B4', 1), (26, 'E5', 1), (27, 'D5', 1), (28, 'F5', 2), (30, 'D5', 2)]   # 王子の旋律（イの短調で書き、移す）


@song('sketch_ch2_prince_a')
def sketch_ch2_prince_a(p=None):
    """A 写しの円陣：ホの短調→嬰ヘの短調・144・4拍子・16小節（約27秒）。写し（幻の弦）が王子の旋律を左・真ん中・右で同時に弾く（同時攻撃）。9小節目から1音上で写しが4つに。
    王家の喇叭が区切りの頭でファンファーレと旋律、王家の細剣が裏拍で空を切る。根の太鼓とキックとティンパニが重く、合唱がふくらむ（世界樹の加護）
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    import make_bgm as OB
    P = [_tpc(c, -5) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _tp(C2P_MEL, -5)
    mel = m1 + [(32 + q, _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        root = chord(cn, 2)[0]
        for q in (0, 1.5, 2.5): m.kick('kick', st + q, d_kick(0.85)); m.add('fx', st + q, p_root_drum(0.5), pan=-0.1)
        m.add('fx', st, OB.timpani(root, 0.4))
        for q in (1, 3): m.add('fx', st + q, p_bark_drum(0.4, False), pan=0.35)
        for q in (0.5, 3.5) if b % 2 else (1.5,): m.add('fx', st + q, p_rapier(0.4), pan=rng.uniform(-0.6, 0.6))
        for i in range(8): m.add('pluck', st + i * 0.5, v_pluck(cf[(0, 1, 2, 1)[i % 4]] * 4, 0.5, 0.6), pan=-0.5 if i % 2 else 0.5)
        if b % 4 == 0: harm_elf5(m, 'org2', st, cf[1] * 2 if cf[1] * 2 <= hz('D5') else cf[1], cf, 15.6 * m.beat, 0.5)
        if b % 8 == 0:
            for q, k, l in ((0, 0, 0.5), (0.5, 0, 0.5), (1, 1, 0.5), (1.5, 2, 1.5)): m.add('org2', st + q, v_royal_trumpet(cf[k] * 2, l * m.beat, 0.55), pan=0.2)

    def double(m, q, f, l):
        _phantom_canon(m, q, f, l, 3 if q < 32 else 4, 0.0, 1.0)
        m.add('org2', q, OB.horns(f / 2, l * m.beat * 0.95, 0.25), pan=-0.3)
        if q % 8 >= 4: m.add('org2', q, v_royal_trumpet(f, l * m.beat * 0.95, 0.35), pan=0.2)
    cfg = dict(padwave='saw', padcut=1200, pad=0.3, duck_pad=0.5, leadwave='tri', lead=0.0, bass_pat=[(0, 1.4, 1), (1.5, 0.9, 1), (2.5, 1.4, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.4, rev=(2.6, 5000), rev_level=1.6, dly_beats=0.75, double=double, org1=0.45, org2=0.45, pluck=0.2, fx=0.5, crash_bars=(0, 8))
    cfg.update(p or {})
    return image(144, 4, prog, mel, cfg, extra)


@song('sketch_ch2_prince_b')
def sketch_ch2_prince_b(p=None):
    """B 同時射ち：ロの短調→嬰ハの短調・12/8（8分＝300、付点4分＝100）・16小節（約38秒）。本体と写しが同時に矢を放つ：写しが同じ旋律を8分1つずつずれて追いかけ（揺らいで見える）、
    9小節目から1音上で写しが4つに。王家の喇叭が旋律の頭を、細剣が付点で空を切り、根の太鼓とキックが付点の1拍目と3拍目
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    import make_bgm as OB
    P = [_tpc(c, 2) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _to128(_tp(C2P_MEL, 2 - 12))
    mel = m1 + [(96 + q, _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        root = chord(cn, 2)[0]
        for q in (0, 6): m.kick('kick', st + q, d_kick(0.85)); m.add('fx', st + q, p_root_drum(0.55), pan=-0.1); m.add('fx', st + q, OB.timpani(root, 0.35))
        for q in (3, 9, 11): m.add('fx', st + q, p_bark_drum(0.38, False), pan=0.35)
        for q in (4, 10): m.add('fx', st + q, p_rapier(0.35), pan=rng.uniform(-0.6, 0.6))
        for i in range(12): m.add('pluck', st + i, v_pluck(cf[i % 3] * 4, 0.45, 0.6), pan=-0.5 if (i // 3) % 2 else 0.5)
        if b % 4 == 0: harm_elf5(m, 'org2', st, cf[1] * 2 if cf[1] * 2 <= hz('D5') else cf[1], cf, 47 * m.beat, 0.5)

    def double(m, q, f, l):
        _phantom_canon(m, q, f, l, 3 if q < 96 else 4, 1.0, 1.0)
        m.add('org2', q, v_royal_trumpet(f, l * m.beat * 0.95, 0.4), pan=0.0)
        m.add('org2', q, OB.horns(f / 2, l * m.beat * 0.95, 0.22), pan=-0.3)
    cfg = dict(padwave='saw', padcut=1200, pad=0.3, duck_pad=0.5, leadwave='tri', lead=0.0, bass_pat=[(0, 2.8, 1), (3, 2.8, 1), (6, 2.8, 1), (9, 2.8, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.4, rev=(2.6, 5000), rev_level=1.6, dly_beats=3, double=double, org1=0.45, org2=0.45, pluck=0.2, fx=0.5, crash_bars=(0, 8))
    cfg.update(p or {})
    return image(300, 12, prog, mel, cfg, extra)


C2P_ROWS = [[('A4', 2), ('E5', 1)], [('F5', 2), ('D5', 1)], [('B4', 2), ('G5', 1)], [('E5', 3)], [('C5', 2), ('E5', 1)], [('F5', 2), ('B4', 1)], [('G#4', 2), ('E5', 1)], [('F5', 2), ('D5', 1)]]


@song('sketch_ch2_prince_c')
def sketch_ch2_prince_c(p=None):
    """C 王家の細剣：トの短調→イの短調・3拍子・172・16小節（約17秒）。速い剣の舞。1拍目に細剣が鋭く、写し（幻の弦）が8分で駆ける音型を左右で、旋律は王家の喇叭と写し（1拍ずつずれて追う）。
    根の太鼓が1拍目、樹皮の太鼓が2・3拍目
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    import make_bgm as OB
    P = [_tpc(c, -2) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    up = lambda rows, s: [[(_tpn(nn, s), l) for nn, l in r] for r in rows]
    mel = _bar3_mel(up(C2P_ROWS, -2), 0) + _bar3_mel(up(C2P_ROWS, 0), 8)

    def extra(m, b, st, cf, cn):
        root = chord(cn, 2)[0]
        m.kick('kick', st, d_kick(0.85)); m.add('fx', st, p_root_drum(0.55), pan=-0.1); m.add('fx', st, p_rapier(0.45), pan=rng.uniform(-0.5, 0.5))
        for q in (1, 2): m.add('fx', st + q, p_bark_drum(0.38, False), pan=0.35)
        for i, k in enumerate((0, 1, 2, 1, 2, 1)): m.add('org1', st + i * 0.5, v_phantom_viol(cf[k] * 2, 0.45 * m.beat, 0.3), pan=-0.6 if i % 2 else 0.6)
        if b % 4 == 0: harm_elf5(m, 'org2', st, cf[1] * 2 if cf[1] * 2 <= hz('D5') else cf[1], cf, 11.6 * m.beat, 0.5)

    def double(m, q, f, l):
        m.add('org2', q, v_royal_trumpet(f, l * m.beat * 0.95, 0.5), pan=0.0)
        _phantom_canon(m, q + 1, f, l, 3 if q < 24 else 4, 0.0, 0.8)
        m.add('org2', q, OB.horns(f / 2, l * m.beat * 0.95, 0.22), pan=-0.3)
    cfg = dict(padwave='saw', padcut=1200, pad=0.3, duck_pad=0.5, leadwave='tri', lead=0.0, bass_pat=[(0, 2.8, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.4, rev=(2.4, 5000), rev_level=1.5, dly_beats=1.5, double=double, org1=0.45, org2=0.45, pluck=0.2, fx=0.5, crash_bars=(0, 8))
    cfg.update(p or {})
    return image(172, 3, prog, mel, cfg, extra)


@song('bgm_boss_ch2_s12')
def bgm_boss_ch2_s12(p=None):
    """写しの円陣（2章ステージ12・世界樹のボス「エルフの王子の分身」。2章の最後のボス）：ホの短調→嬰ヘの短調・144・4拍子・36小節（60秒）。試作A から仕上げた（2026-11-12）。
    開発者「もう少し威厳のある感じと、魔法の優雅さ、剣の機敏さを表して」→ 区切りごとに3つをはっきり分けた
    【進行と感情】
      威厳 1〜4    i–♭VI–iv–V7：王の入場。半分の速さに感じる重さ、金管の低い和音、ティンパニの連打、王家の喇叭の付点のファンファーレ、合唱がふくらむ（世界樹の加護）
      剣 5〜12     i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）：写し（幻の弦）が王子の旋律を左・真ん中・右で同時に。写しが16分で駆け、細剣が2つ続けて空を切る
      魔法 13〜20  ♭VImaj7–iv7–ii°7–V7–♭VImaj7–♭VII7–♭IIImaj7–V7/v：太鼓が軽くなり、ハープのグリッサンド、合唱が長くなめらかな旋律を5声で、写しはふわりとずれて揺らぐ
      剣 21〜28    1音上（嬰ヘの短調）。写しが4つに（HP 5割で写しが増える）
      王 29〜36    嬰ヘの短調で、王家の喇叭とホルンが旋律を堂々と、金管の和音、写しの駆け足と合唱が全部。B7（ホの短調の V）で頭へ
    【空間】喇叭と金管と合唱は奥で響き、写しは左右と真ん中に広がり、太鼓は手前。キックでパッドが呼吸する
    【この王子だけの楽器】幻の弦（写し）・王家の細剣・王家の喇叭"""
    import make_bgm as OB
    P = [_tpc(c, -5) for c in P_AMIN]
    P2 = [_tpc(c, 2) for c in P]
    magic = ['Cmaj7', 'Am7', 'F#m7b5', 'B7', 'Cmaj7', 'D7', 'Gmaj7', 'C#7']
    prog = ['Em', 'C', 'Am', 'B7'] + P + magic + P2 + P2[:7] + ['B7']
    m1 = _tp(C2P_MEL, -5)
    clones = [(16 + q, nn, l) for q, nn, l in m1] + [(80 + q, _tpn(nn, 2), l) for q, nn, l in m1]
    mmel = [(48, 'B4', 4), (52, 'C5', 2), (54, 'E5', 2), (56, 'A4', 4), (60, 'D#5', 2), (62, 'F#5', 2), (64, 'E5', 4), (68, 'F#5', 2), (70, 'D5', 2), (72, 'B4', 4), (76, 'E#5', 2), (78, 'G#4', 2)]
    royal = [(112 + q, _tpn(nn, -3), l) for q, nn, l in C2P_MEL if q < 28] + [(140, 'D#5', 2), (142, 'F#5', 2)]
    fanfare = [(0, 'B4', 0.75), (0.75, 'B4', 0.25), (1, 'E5', 1.5), (2.5, 'D5', 0.5), (3, 'B4', 1), (4, 'C5', 0.75), (4.75, 'C5', 0.25), (5, 'E5', 1), (6, 'G5', 2),
               (8, 'A4', 0.75), (8.75, 'A4', 0.25), (9, 'C5', 1), (10, 'E5', 2), (12, 'D#5', 0.75), (12.75, 'D#5', 0.25), (13, 'F#5', 1), (14, 'B4', 2)]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2 if b < 20 else 3 if b < 28 else 4
        root = chord(cn, 2)[0]
        if sec == 0:   # 威厳：半分の速さ
            m.kick('kick', st, d_kick(0.9)); m.add('fx', st, p_root_drum(0.6), pan=-0.1)
            for i in range(8): m.add('fx', st + 2 + i * 0.25, OB.timpani(root, 0.1 + 0.04 * i))
            _brass_chord(m, st, chord(cn, 2), 3.9 * m.beat, 0.4)
            harm_elf5(m, 'org2', st, cf[1] * 2 if cf[1] * 2 <= hz('D5') else cf[1], cf, 3.9 * m.beat, 0.6)
        elif sec == 2:   # 魔法：軽い太鼓・ハープ・合唱
            for q in (0, 2): m.kick('kick', st + q, d_kick(0.6))
            for q in (0.5, 1.5, 2.5, 3.5): m.add('fx', st + q, p_seed_rattle(0.2), pan=0.4)
            if b % 2 == 0: _harp_gliss(m, 'pluck', st, [f * 2 for f in cf] + [f * 4 for f in cf], b % 4 == 0, 0.1, 0.45, pan=(-0.4, 0.4)[b // 2 % 2])
            if b % 2 == 0: m.add('fx', st, OB.timpani(root, 0.25))
        else:   # 剣と王：重い太鼓・写しの駆け足・細剣
            for q in (0, 1.5, 2.5): m.kick('kick', st + q, d_kick(0.85)); m.add('fx', st + q, p_root_drum(0.5), pan=-0.1)
            m.add('fx', st, OB.timpani(root, 0.4))
            for q in (1, 3): m.add('fx', st + q, p_bark_drum(0.4, False), pan=0.35)
            tones = [f * 2 for f in cf] + [f * 4 for f in cf][:2]
            for i, k in enumerate((0, 1, 2, 3, 4, 3, 2, 1) * 2): m.add('org1', st + i * 0.25, v_phantom_viol(tones[k], 0.24 * m.beat, 0.22 if i % 4 else 0.3, 0.5), pan=-0.6 if i % 2 else 0.6)
            for q in ((1.75, 2.0) if b % 2 == 0 else (3.5, 3.75)): m.add('fx', st + q, p_rapier(0.4), pan=(-0.5, 0.5)[int(q * 4) % 2])
            if sec == 4 and b % 2 == 0: _brass_chord(m, st, chord(cn, 2), 7.6 * m.beat, 0.3)
            if sec == 4 and b % 4 == 0: harm_elf5(m, 'org2', st, cf[1] * 2 if cf[1] * 2 <= hz('D5') else cf[1], cf, 15.6 * m.beat, 0.55)
        if b in (3, 11, 19, 27): m.add('fx', st, d_riser(4 * m.beat, 0.22))
        if b in (4, 20, 28): m.add('fx', st, OB.gong(0.35))
        if b == 0:
            for q, nn, l in fanfare: m.add('org2', q, v_royal_trumpet(hz(nn), l * m.beat * 0.95, 0.65), pan=0.2)
            for q, nn, l in clones:
                _phantom_canon(m, q, hz(nn), l, 3 if q < 80 else 4, 0.0, 1.0)
                if q % 8 >= 4: m.add('org2', q, v_royal_trumpet(hz(nn), l * m.beat * 0.95, 0.3), pan=0.2)
            for q, nn, l in mmel:
                harm_elf5(m, 'org2', q, hz(nn), chord(prog[int(q // 4)]), l * m.beat * 0.95, 0.9, 'u')
                _phantom_canon(m, q, hz(nn), l, 3, 0.5, 0.45)
            for q, nn, l in royal:
                m.add('org2', q, v_royal_trumpet(hz(nn), l * m.beat * 0.95, 0.55), pan=0.2); m.add('org2', q, OB.horns(hz(nn) / 2, l * m.beat * 0.95, 0.3), pan=-0.3)
                _phantom_canon(m, q, hz(nn), l, 4, 0.0, 0.6)

    cfg = dict(padwave='saw', padcut=1200, pad=0.3, duck_pad=0.5, leadwave='tri', lead=0.0, bass_pat=[(0, 1.4, 1), (1.5, 0.9, 1), (2.5, 1.4, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.4, rev=(2.8, 5000), rev_level=1.6, dly_beats=0.75, org1=0.45, org2=0.45, pluck=0.4, fx=0.5, crash_bars=())
    cfg.update(p or {})
    m, x = image(144, 4, prog, [], cfg, extra)
    return m, _level_sections(m, x, [0, 4, 12, 20, 28])


# ━━━━━━━━━━ 3章（ドワーフの国）を新しい作り方で作り直す（2026-11-12 開発者：「ドワーフの力強さを全面的に出して、合唱をハモらせたり、統率がとれている上に、協力している感じに」）━━━━━━━━━━
# 3章：赤岩の渓谷・谷底の道・鉱山の入口・第一坑道 → 水晶の坑・地下水脈 → 鍛冶の街の門・炉の広場・職人通り → 溶鉱炉 → 王の坑道 → 山の王座
# 力強さ：深い男声合唱・大きな戦の太鼓・低い角笛。統率：全員がそろって打つ・そろって歌う。協力：3人の打ち手が8分を分け合って1つの型を作る（ホケット）、一人の呼びかけに皆がハモって応える
# 3章の楽器（新しく作った。synth_lab.py）：ドワーフの声（v_dwarf_voice。深い胸声、harm_dwarf5 で5声）・山の大太鼓（p_mountain_drum）・つるはし（p_pick）・金槌と金床（p_hammer。金属は低く短く）・ドワーフの低い角笛（v_deep_horn）・ふいご（p_bellows）
def v_dwarf_voice(f, dur, vel=1.0, vowel='o', shout=False):
    """ドワーフの声：深く太い胸声の男声。shout＝掛け声（「ホッ」「ヘイ」：短く強い頭）"""
    n = int((dur + 0.4) * SR); t = np.arange(n) / SR
    vib = 1 + 0.004 * np.sin(2 * np.pi * 4.6 * t) * np.clip((t - 0.3) / 0.4, 0, 1)
    x = sum(saw(f * vib * d, n) for d in (0.997, 1.0, 1.004)) / 3
    fm = {'o': ((390, 660), (820, 1150)), 'a': ((600, 930), (1100, 1430)), 'u': ((280, 460), (660, 930)), 'e': ((440, 720), (1650, 2000))}[vowel]   # 2026-11-12 開発者「声をもう少しだけ高く」→ 響きを1割明るく（歌う高さも2〜3音上げる）
    y = bp(x, *fm[0]) * 1.0 + bp(x, *fm[1]) * 0.45 + lowpass(x, 250, 0.7) * 0.4
    y = tame(lowpass(y, 2200, 0.7), 7)
    env = adsr(n, 0.01, 0.12, 0.6, 0.15, dur) if shout else adsr(n, 0.08, 0.3, 0.9, 0.3, dur)
    return y / (np.abs(y).max() + 1e-9) * env * vel


def harm_dwarf5(m, track, q, f, tones, dur, vel=1.0, vowel='o', shout=False):
    """ドワーフの合唱を5声でハモらせる：旋律・その下に和音の音を3つ・いちばん下に深い低音（1オクターブ下の根音）。声ごとに左右と歌い出しを少しずつずらす（大勢の男たちが一緒に）"""
    a = _tone_below(f, tones); b = _tone_below(a, tones); c = _tone_below(b, tones)
    root = tones[0]
    while root > c: root /= 2
    sec = 1 / m.beat
    for i, (ff, v, pn) in enumerate(((f, 0.7, 0.15), (a, 0.62, -0.5), (b, 0.6, 0.55), (c, 0.55, -0.25), (root, 0.6, 0.0))):
        m.add(track, q + (0, 0.012, 0.02, 0.008, 0.016)[i] * sec, v_dwarf_voice(ff, dur, v * vel, vowel, shout), pan=pn)


def p_mountain_drum(vel=1.0):
    """山の大太鼓：山の中で打つ巨大な戦の太鼓。深い胴鳴りが岩に響く"""
    n = int(1.4 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * np.cumsum(50 * (1 + 0.6 * np.exp(-t / 0.025))) / SR) * np.exp(-t / 0.5)
    x += np.sin(2 * np.pi * 100 * t) * np.exp(-t / 0.12) * 0.3 + lowpass(noise(n), 700, 0.7) * np.exp(-t / 0.035) * 0.4
    return hp(np.tanh(x * 1.4), 30, 2) * vel


def p_pick(vel=1.0):
    """つるはし：岩を打つ「ガッ」。石の砕ける乾いた音と、短い金属の芯（低く）"""
    n = int(0.3 * SR); t = np.arange(n) / SR
    x = bp(noise(n), 400, 1800) * np.exp(-t / 0.02) * 0.8 + np.sin(2 * np.pi * 520 * t) * np.exp(-t / 0.03) * 0.3
    x += np.sin(2 * np.pi * 140 * t) * np.exp(-t / 0.04) * 0.4
    x = tame(lowpass(x, 2400, 0.7), 8)
    return x / (np.abs(x).max() + 1e-9) * vel


def p_hammer(vel=1.0):
    """金槌と金床：鍛冶の「カーン」。金属は浮くので、低い鳴り（440Hz あたり）で短く、高い倍音は弱く"""
    n = int(0.6 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * 440 * t) * np.exp(-t / 0.12) + np.sin(2 * np.pi * 440 * 2.71 * t) * np.exp(-t / 0.04) * 0.25 + np.sin(2 * np.pi * 440 * 1.5 * t) * np.exp(-t / 0.08) * 0.2
    x += bp(noise(n), 500, 2000) * np.exp(-t / 0.006) * 0.4
    x = tame(lowpass(x, 2200, 0.7), 10)
    return x / (np.abs(x).max() + 1e-9) * vel


def v_deep_horn(f, dur, vel=1.0):
    """ドワーフの低い角笛：山の角で作った、とても太く低い金管（チューバのよう。A1〜D3）"""
    while f > hz('D3'): f /= 2
    while f < hz('A1'): f *= 2
    n = int((dur + 0.5) * SR); t = np.arange(n) / SR
    g = f * (1 - 0.02 * np.exp(-t / 0.08))
    x = saw(g, n) * 0.6 + np.sin(2 * np.pi * np.cumsum(g) / SR) * 0.7
    env = adsr(n, 0.08, 0.4, 0.85, 0.35, dur)
    y = lowpass(x, 300 + 900 * env, 0.9) * env
    return tame(y, 6) / (np.abs(y).max() + 1e-9) * vel


def p_bellows(dur=0.8, vel=1.0):
    """ふいご：炉に風を送る、大きな息のような「フーッ」"""
    n = int(dur * SR); t = np.arange(n) / SR
    x = lowpass(noise(n), 300 + 700 * np.sin(np.pi * t / dur), 1.0) * np.sin(np.pi * t / dur) ** 1.5
    return tame(x, 8) / (np.abs(x).max() + 1e-9) * vel


def _work_hocket(m, st, v=1.0, pattern=None):
    """3人の打ち手が8分を分け合って1つの型を作る（協力）：左＝つるはし・真ん中＝山の大太鼓・右＝金槌。誰も全部は打たないが、合わせると休みなく続く"""
    pattern = pattern or [('d', 0), ('p', 0.5), ('h', 1), ('p', 1.5), ('d', 2), ('h', 2.5), ('p', 3), ('h', 3.5)]
    for who, q in pattern:
        if who == 'd': m.add('orgd', st + q, p_mountain_drum(0.55 * v), pan=0.0)
        elif who == 'p': m.add('orgd', st + q, p_pick(0.4 * v), pan=-0.5)
        else: m.add('orgd', st + q, p_hammer(0.28 * v), pan=0.5)


C3_WORK_CALL = [(0, 'E3', 1), (1, 'G3', 1), (2, 'A3', 1.5), (3.5, 'G3', .5), (8, 'G3', 1), (9, 'A3', 1), (10, 'B3', 1.5), (11.5, 'A3', .5),
                (16, 'B3', 1), (17, 'A3', 1), (18, 'G3', 1.5), (19.5, 'E3', .5), (24, 'C4', 1), (25, 'B3', 1), (26, 'A3', 1.5), (27.5, 'G3', .5)]   # 前の「坑道の労働歌」の呼びかけ
C3_WORK_RESP = [(4, 'E3', 1), (5, 'D3', 1), (6, 'E3', 2), (12, 'A3', 1), (13, 'G3', 1), (14, 'E3', 2),
                (20, 'D3', 1), (21, 'C3', 1), (22, 'B2', 2), (28, 'F#3', 1), (29, 'D#3', 1), (30, 'E3', 2)]   # 皆の応え
C3_WORK_A = ['Em', 'Em', 'D', 'Em', 'C', 'D', 'Em', 'B']


@song('sketch_ch3_instruments')
def sketch_ch3_instruments(p=None):
    """3章の楽器の紹介（ドワーフの国）：ホの短調・100・4拍子・16小節。2小節ずつ：山の大太鼓 → つるはし → 金槌と金床 → 3人で分け合う打ち（協力）→ ドワーフの低い角笛とふいご →
    一人の呼びかけ → 皆が5声でハモって応える（統率）、最後の2小節で全部がそろう"""
    prog = (C3_WORK_A * 2)[:16]

    def extra(m, b, st, cf, cn):
        if b < 2:
            for q in (0, 2): m.add('orgd', st + q, p_mountain_drum(0.8))
        if 2 <= b < 4:
            for q in (0, 1, 2, 3): m.add('orgd', st + q, p_pick(0.6), pan=-0.3)
        if 4 <= b < 6:
            for q in (0, 1.5, 3): m.add('orgd', st + q, p_hammer(0.5), pan=0.3)
        if 6 <= b < 8 or b >= 14: _work_hocket(m, st)
        if 8 <= b < 10 or b >= 14:
            m.add('org2', st, v_deep_horn(cf[0], 3.8 * m.beat, 0.7), pan=0.0)
            m.add('fx', st + 2, p_bellows(0.9, 0.5), pan=0.3)
        if b == 10:
            for q, nn, l in C3_WORK_CALL[:4]: m.add('org1', st + q, v_dwarf_voice(hz(nn), l * m.beat * 0.95, 0.8, 'a'), pan=0.1)
        if b == 12:
            for q, nn, l in ((0, 'E3', 1), (1, 'D3', 1), (2, 'E3', 2), (4, 'A3', 1), (5, 'G3', 1), (6, 'E3', 2)): harm_dwarf5(m, 'org1', st + q, hz(nn), chord(prog[b + int(q // 4)]), l * m.beat * 0.95, 0.8, 'o')
        if b >= 14:
            for q in (0, 2): harm_dwarf5(m, 'org1', st + q, cf[2] if cf[2] < hz('B3') else cf[2] / 2, cf, 1.9 * m.beat, 0.6, 'o')

    cfg = dict(padwave='saw', padcut=900, pad=0.0, leadwave='tri', lead=0.0, bass_pat=[(0, 3.8, 1)], basswave='sq', bass=0.0, kicks=[], claps=[], hat_step=0, hat=0.0,
               org_rev=0.3, rev=(2.4, 3500), rev_level=1.4, org1=0.45, org2=0.45, orgd=0.5, fx=0.5, crash_bars=())
    cfg.update(p or {})
    return image(100, 4, prog, [], cfg, extra)


@song('sketch_ch3_work')
def sketch_ch3_work(p=None):
    """イメージ「坑道の労働歌」（3章の基本の曲の候補・ステージ1〜4・11 渓谷と鉱山）：ホの短調・104・4拍子・16小節（約37秒）。前の曲の呼びかけと応えを残した。
    3人の打ち手（つるはし・山の大太鼓・金槌）が8分を分け合って休みなく働く（協力）。一人が呼びかけ、皆が5声でハモって応える（統率）。ドワーフの低い角笛が根音を、ふいごが息を。
    後半は全員で呼びかけも歌い、キックと低音がどっしり支える。響きは坑道（2.2秒・高い音を早く吸う）。左右：つるはしが左、金槌が右、太鼓と角笛が真ん中、合唱は左右に広く
    【進行】i–i–♭VII–i–♭VI–♭VII–i–V（前の曲の根音のまま。5度を重ねた古い響き）"""
    prog = C3_WORK_A * 2
    call2 = [(32 + q, nn, l) for q, nn, l in C3_WORK_CALL]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 8 else 1
        _work_hocket(m, st, 1.0 if sec == 0 else 1.15)
        if sec == 1:
            for q in (0, 2): m.kick('kick', st + q, d_kick(0.8))
        if b % 2 == 0: m.add('org2', st, v_deep_horn(cf[0], 7.6 * m.beat, 0.6), pan=0.0)
        if b % 4 == 3: m.add('fx', st + 2, p_bellows(0.9, 0.45), pan=0.3)
        if b == 0:
            for q, nn, l in C3_WORK_CALL: m.add('lead', q, v_dwarf_voice(hz(nn), l * m.beat * 0.95, 0.75, 'a'), pan=0.0)   # 一人の呼びかけ（坑道のこだまが左右へ）
            for base in (0, 32):
                for q, nn, l in C3_WORK_RESP: harm_dwarf5(m, 'org1', base + q, hz(nn), chord(prog[int((base + q) // 4)]), l * m.beat * 0.95, 0.85, 'o')
            for q, nn, l in call2: harm_dwarf5(m, 'org1', q, hz(nn), chord(prog[int(q // 4)]), l * m.beat * 0.95, 0.7, 'a')
            for q in (3, 11, 19, 27, 35, 43, 51, 59): harm_dwarf5(m, 'org2', q + 0.5, chord(prog[int(q // 4)])[0], chord(prog[int(q // 4)]), 0.4 * m.beat, 0.55, 'e', True)   # 「ヘイ！」の掛け声（全員そろって）

    cfg = dict(padwave='saw', padcut=1000, pad=0.3, duck_pad=0.45, leadwave='tri', lead=0.45, lead_dly=0.3, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], basswave='sq', bass=0.24, duck_bass=0.35, kicks=[], kick=0.45,
               claps=[], hat_step=0, hat=0.0, org_rev=0.38, rev=(2.2, 3500), rev_level=1.6, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.55, fx=0.45, crash_bars=())
    cfg.update(p or {})
    m, x = image(104, 4, prog, [], cfg, extra)
    return m, _level_sections(m, x, [0, 8])


# ━━━━━━━━━━ 3章のステージの曲（2026-11-12 開発者「ふいごは雑音感が強いので使わない。声はもうほんの少しだけ高く。これで行きましょう」）━━━━━━━━━━
# 場所ごとに分ける（2章の「雰囲気が似ている」の反省）：
#   渓谷と鉱山（1〜4・11）  ト短調・104・4拍子。働く歌：3人の打ち分け・一人の呼びかけと皆の5声の応え
#   洞窟（5〜6 水晶の坑・地下水脈） 嬰ハ短調・12/8（付点4分＝72）。地底の川と水車：ゆっくり回る3人の打ち分け、合唱の口を閉じたハミング、長い響き
#   鍛冶の街（7〜8・10）    ニ短調・3拍子・132。職人組合の誇りの歌：前の「酒場の歌」（長調のドン・チャッ・チャッ）をシリアスに。1拍目に金槌、6つの8分を3人の鍛冶屋が分け合う、全員の5声の斉唱
#   溶鉱炉（9・12）         ヘ短調・138・4拍子。休まない工房：16分を3人で分け合う速い打ち分け、角笛の刻み、短い掛け声の合唱、キックとサイドチェイン
# ノイズの多い音（ふいご・ライザー）は使わない。盛り上げは太鼓の連打で
def _c3_roll(m, st, q0=2, n=8, v=0.5):
    """太鼓の連打で次の区切りへ盛り上げる（ライザーの代わり）"""
    for i in range(n): m.add('orgd', st + q0 + i * 0.25, p_mountain_drum((0.2 + 0.6 * i / n) * v), pan=0.0)


@song('bgm_battle_ch3')
def bgm_battle_ch3(p=None):
    """坑道の労働歌（3章の基本の曲・ステージ1〜4・11 赤岩の渓谷・谷底の道・鉱山の入口・第一坑道・王の坑道）：ト短調・104・4拍子・28小節（約65秒）。前の曲の呼びかけと応えを、声を少し高く（ホ→ト）。
    【感情】ドワーフが力を合わせて山を掘る。統率がとれ、誇り高い
    【進行】i–i–♭VII–i–♭VI–♭VII–i–V ／ 坑道の奥：♭VI–♭VII–i–i–iv–♭VI–♭VII–V（前の曲の根音のまま）
      働く手 1〜4   3人の打ち手が一人ずつ加わる（大太鼓 → つるはし → 金槌）、低い角笛
      呼びかけ 5〜12 一人が呼びかけ（坑道のこだまが左右へ）、皆が5声でハモって応える。最後の小節に全員の「ヘイ！」
      坑道の奥 13〜20 打ちが減り、合唱が口を閉じたハミングで和音、角笛が長い旋律。太鼓の連打で戻る
      全員 21〜28   呼びかけも全員で5声、応えも5声。キックとサイドチェイン。V（D）から頭へ
    【音色】3章の楽器：ドワーフの声（5声）・山の大太鼓・つるはし・金槌と金床・ドワーフの低い角笛。シンセ：スーパーソウのパッド・矩形波を丸めた低音・サイン波のキック"""
    A = [_tpc(c, 3) for c in C3_WORK_A]
    C = [_tpc(c, 3) for c in ['C', 'D', 'Em', 'Em', 'Am', 'C', 'D', 'B']]
    prog = A[:4] + A + C + A
    call = _tp(C3_WORK_CALL, 3); resp = _tp(C3_WORK_RESP, 3)
    deep = [(48, 'Bb3', 4), (52, 'C4', 4), (56, 'D4', 2), (58, 'F4', 2), (60, 'D4', 4), (64, 'C4', 4), (68, 'Eb4', 2), (70, 'C4', 2), (72, 'F4', 4), (76, 'F#4', 4)]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2 if b < 20 else 3
        if sec == 0:
            pat = [('d', 0), ('d', 2)] + ([('p', 0.5), ('p', 1.5), ('p', 3)] if b >= 1 else []) + ([('h', 1), ('h', 2.5), ('h', 3.5)] if b >= 2 else [])
            _work_hocket(m, st, 1.0, pat)
        elif sec == 2:
            _work_hocket(m, st, 0.7, [('d', 0), ('p', 1.5), ('h', 2.5)])
            if b % 2 == 0: harm_dwarf5(m, 'org1', st, cf[2] * 2 if cf[2] * 2 <= hz('D4') else cf[2], cf, 7.8 * m.beat, 0.55, 'u')
            if b == 19: _c3_roll(m, st, 2, 8, 0.7)
        else:
            _work_hocket(m, st, 1.0 if sec == 1 else 1.15)
        if sec == 3:
            for q in (0, 2): m.kick('kick', st + q, d_kick(0.8))
        if b % 2 == 0 and sec != 2: m.add('org2', st, v_deep_horn(cf[0], 7.6 * m.beat, 0.6), pan=0.0)
        if b in (11, 27): harm_dwarf5(m, 'org2', st + 3.5, chord(cn)[0], chord(cn), 0.4 * m.beat, 0.7, 'e', True)   # 「ヘイ！」
        if b == 0:
            for q, nn, l in call: m.add('lead', 16 + q, v_dwarf_voice(hz(nn), l * m.beat * 0.95, 0.75, 'a'), pan=0.0)
            for q, nn, l in resp: harm_dwarf5(m, 'org1', 16 + q, hz(nn), chord(prog[int((16 + q) // 4)]), l * m.beat * 0.95, 0.85, 'o')
            for q, nn, l in call + resp: harm_dwarf5(m, 'org1', 80 + q, hz(nn), chord(prog[int((80 + q) // 4)]), l * m.beat * 0.95, 0.75, 'a' if (q, nn, l) in call else 'o')
            for q, nn, l in deep: m.add('org2', q, v_deep_horn(hz(nn), l * m.beat * 0.95, 0.55), pan=-0.2); m.add('org2', q, __import__('make_bgm').horns(hz(nn), l * m.beat * 0.95, 0.25), pan=0.3)

    cfg = dict(padwave='saw', padcut=1000, pad=0.3, duck_pad=0.45, leadwave='tri', lead=0.45, lead_dly=0.3, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], basswave='sq', bass=0.24, duck_bass=0.35,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.38, rev=(2.2, 3500), rev_level=1.6, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.55, fx=0.45, crash_bars=())
    cfg.update(p or {})
    m, x = image(104, 4, prog, [], cfg, extra)
    return m, _level_sections(m, x, [0, 4, 12, 20])


C3_CAVE_MEL = [(0, 'G#3', 2), (2, 'C#4', 2), (4, 'E4', 3), (7, 'C#4', 1), (8, 'B3', 2), (10, 'E4', 2), (12, 'D#4', 4),
               (16, 'E4', 2), (18, 'C#4', 2), (20, 'A3', 2), (22, 'F#4', 2), (24, 'D#4', 2), (26, 'B#3', 2), (28, 'G#3', 2), (30, 'B#3', 2)]


@song('bgm_battle_ch3_cave')
def bgm_battle_ch3_cave(p=None):
    """地下水脈（3章ステージ5〜6・水晶の坑・地下水脈）：嬰ハ短調・12/8（8分＝216、付点4分＝72）・20小節（約67秒）。前の曲（ホ短調・12/8・水車のように回る低い弦）の流れる揺れを残し、
    基本の曲（ト短調）と調を分けた。地底の川と水車：3人の打ち手が付点のゆっくりした輪で回り（水車）、合唱は口を閉じたハミングで5声、一人が流れるように歌う。響きは長い洞窟（3.2秒）
    【感情】地の底の静かな川。暗く、広く、それでも働く手は止まらない
    【進行】i–♭VI–♭III–♭VII–i–iv–V–V
      水 1〜4    水車の輪（打ち手）と、ハミングの和音
      歌 5〜12   一人が流れる旋律（こだまが左右へ）、皆がハミングで支える
      流れ 13〜20 皆が旋律を5声でハモって、低い角笛が下で長く。V（G♯）から頭へ
    【音色】3章の楽器：ドワーフの声（ハミングと5声）・山の大太鼓・つるはし・金槌と金床（小さく）・ドワーフの低い角笛"""
    prog = ['C#m', 'A', 'E', 'B', 'C#m', 'F#m', 'G#', 'G#'] * 2 + ['C#m', 'A', 'E', 'G#']
    m1 = _to128(C3_CAVE_MEL)

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2
        _work_hocket(m, st, 0.8, [('d', 0), ('p', 3), ('h', 5), ('d', 6), ('p', 9), ('h', 11)])   # 水車の輪（付点のゆっくりした回り）
        if b % 2 == 0: harm_dwarf5(m, 'org2', st, cf[2] * 2 if cf[2] * 2 <= hz('D#4') else cf[2], cf, 23.5 * m.beat, 0.5 if sec != 0 else 0.7, 'u')
        if sec == 2 and b % 2 == 0: m.add('org2', st, v_deep_horn(cf[0], 23 * m.beat, 0.55), pan=0.0)
        if b == 0:
            for q, nn, l in m1: m.add('lead', 48 + q, v_dwarf_voice(hz(nn), l * m.beat * 0.95, 0.7, 'a'), pan=0.0)
            for q, nn, l in m1: harm_dwarf5(m, 'org1', 144 + q, hz(nn), chord(prog[int((144 + q) // 12)]), l * m.beat * 0.95, 0.8, 'o')

    cfg = dict(padwave='saw', padcut=900, pad=0.3, duck_pad=0.3, leadwave='tri', lead=0.45, lead_dly=0.3, bass_pat=[(0, 5.8, 1), (6, 5.8, 1)], basswave='sq', bass=0.2, duck_bass=0.3,
               kicks=[], kick=0.4, claps=[], hat_step=0, hat=0.0, org_rev=0.32, rev=(3.2, 3200), rev_level=1.45, dly_beats=3, org1=0.45, org2=0.45, orgd=0.5, fx=0.45, crash_bars=())
    cfg.update(p or {})
    m, x = image(216, 12, prog, [], cfg, extra)
    return m, _level_sections(m, x, [0, 4, 12], 12)


C3_TOWN_ROWS = [[('A3', 2), ('D4', 1)], [('D4', 2), ('Bb3', 1)], [('C4', 2), ('E4', 1)], [('F4', 3)], [('D4', 2), ('F4', 1)], [('G4', 2), ('D4', 1)], [('E4', 2), ('C#4', 1)], [('A3', 3)],
                [('F4', 2), ('E4', 1)], [('D4', 2), ('Bb3', 1)], [('C4', 2), ('G4', 1)], [('F4', 2), ('A4', 1)], [('F4', 2), ('D4', 1)], [('E4', 2), ('C#4', 1)], [('D4', 3)], [('D4', 3)]]
C3_TOWN_PROG = ['Dm', 'Gm', 'C', 'F', 'Bb', 'Gm', 'A', 'A', 'Dm', 'Gm', 'C', 'F', 'Bb', 'A', 'Dm', 'Dm']


@song('bgm_battle_ch3_town')
def bgm_battle_ch3_town(p=None):
    """槌の誓い（3章ステージ7〜8・10・鍛冶の街の門・炉の広場・職人通り）：ニ短調・3拍子・132・36小節（約49秒）。前の曲「酒場の歌」（レの長調・ドン・チャッ・チャッ）は、全部の章をシリアスにする決まりから
    外れていたので、3拍子だけ残し、職人組合の誇りの歌に変えた。1拍目に金槌と大太鼓、6つの8分を3人の鍛冶屋が分け合って打つ（跳ねない）。全員が5声でそろって歌う（統率）
    【感情】鍛冶の街の職人たちの、仕事への誇りと結束
    【進行】i–iv–♭VII–♭III–♭VI–iv–V–V ／ i–iv–♭VII–♭III–♭VI–V–i–i
      槌 1〜4    3人の鍛冶屋の打ち分けと角笛
      誓い 5〜20 皆が誓いの歌を5声でそろって
      炉 21〜28  打ちが強く、角笛とホルンが歌の前半を、皆は「オー」と和音
      誓い 29〜36 歌の後半を全員で、最後に「ヘイ！」"""
    import make_bgm as OB
    prog = ['Dm', 'Dm', 'Gm', 'A'] + C3_TOWN_PROG + C3_TOWN_PROG[:8] + C3_TOWN_PROG[8:]
    mel = _bar3_mel(C3_TOWN_ROWS, 4)
    horn = _bar3_mel(C3_TOWN_ROWS[:8], 20)
    last = _bar3_mel(C3_TOWN_ROWS[8:], 28)

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 20 else 2 if b < 28 else 3
        v = 1.15 if sec == 2 else 1.0
        m.add('orgd', st, p_mountain_drum(0.55 * v)); m.add('orgd', st, p_hammer(0.32 * v), pan=0.5)
        for q, who in ((0.5, 'p'), (1, 'h'), (1.5, 'd'), (2, 'p'), (2.5, 'h')):   # 6つの8分を3人で
            if who == 'p': m.add('orgd', st + q, p_pick(0.35 * v), pan=-0.5)
            elif who == 'h': m.add('orgd', st + q, p_hammer(0.22 * v), pan=0.5)
            else: m.add('orgd', st + q, p_mountain_drum(0.3 * v), pan=0.0)
        if sec == 2: m.kick('kick', st, d_kick(0.7))
        if b % 2 == 0: m.add('org2', st, v_deep_horn(cf[0], 5.8 * m.beat, 0.55), pan=0.0)
        if sec == 2 and b % 2 == 0: harm_dwarf5(m, 'org1', st, cf[2] * 2 if cf[2] * 2 <= hz('D4') else cf[2], cf, 5.8 * m.beat, 0.55, 'o')
        if b == 35: harm_dwarf5(m, 'org2', st + 2.5, chord(cn)[0], chord(cn), 0.4 * m.beat, 0.7, 'e', True)
        if b == 0:
            for q, nn, l in mel + last: harm_dwarf5(m, 'org1', q, hz(nn), chord(prog[int(q // 3)]), l * m.beat * 0.95, 0.8, 'a')
            for q, nn, l in horn: m.add('org2', q, OB.horns(hz(nn), l * m.beat * 0.95, 0.35), pan=0.3); m.add('org2', q, v_deep_horn(hz(nn), l * m.beat * 0.95, 0.45), pan=-0.2)

    cfg = dict(padwave='saw', padcut=1000, pad=0.28, duck_pad=0.35, leadwave='tri', lead=0.0, bass_pat=[(0, 2.8, 1)], basswave='sq', bass=0.22, duck_bass=0.3,
               kicks=[], kick=0.4, claps=[], hat_step=0, hat=0.0, org_rev=0.35, rev=(2.0, 4000), rev_level=1.5, dly_beats=1.5, org1=0.45, org2=0.45, orgd=0.55, fx=0.45, crash_bars=())
    cfg.update(p or {})
    m, x = image(132, 3, prog, [], cfg, extra)
    return m, _level_sections(m, x, [0, 4, 20, 28], 3)


@song('bgm_battle_ch3_furnace')
def bgm_battle_ch3_furnace(p=None):
    """炉の鼓動（3章ステージ9・12・溶鉱炉・山の王座）：ヘ短調・138・4拍子・32小節（約56秒）。前の曲（ニ短調・132・休まず動く工房）の休まない動きを、16分を3人で分け合う速い打ち分けに。
    ドワーフの低い角笛が刻みの型を、合唱が短い掛け声の詠唱を5声で。キックとサイドチェインでパッドと低音が呼吸する
    【感情】溶けた鉄が流れる工房。熱く、休まず、皆で一つの炉を動かす
    【進行】i–♭VI–♭VII–V ／ i–♭VI–iv–V（短く強い）
      炉 1〜4    16分の打ち分けと角笛の刻み
      詠唱 5〜12  合唱が短い詠唱を5声で、2小節ごとに「ヘイ！」
      熱 13〜20  角笛とホルンが長い旋律、合唱は「オー」の和音
      詠唱 21〜28 1音上（ト短調）で詠唱
      炉 29〜32  ヘ短調へ戻り、太鼓の連打で頭へ"""
    import make_bgm as OB
    A = ['Fm', 'Db', 'Eb', 'C', 'Fm', 'Db', 'Bbm', 'C']
    prog = A[:4] + A + A + [_tpc(c, 2) for c in A] + A[4:]
    chant = [(0, 'C4', 1), (1, 'C4', .5), (1.5, 'Ab3', .5), (2, 'F3', 2), (4, 'Db4', 1), (5, 'C4', .5), (5.5, 'Ab3', .5), (6, 'F3', 2),
             (8, 'Eb4', 1), (9, 'Db4', .5), (9.5, 'C4', .5), (10, 'Bb3', 2), (12, 'C4', 1), (13, 'E4', 1), (14, 'G4', 2)]
    long = [(48, 'C4', 4), (52, 'Db4', 4), (56, 'Eb4', 2), (58, 'G4', 2), (60, 'E4', 4), (64, 'F4', 4), (68, 'Ab4', 4), (72, 'F4', 2), (74, 'Db4', 2), (76, 'E4', 4)]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2 if b < 20 else 3 if b < 28 else 4
        root = chord(cn, 2)[0]
        seq = 'dphphdhp' * 2
        for i, who in enumerate(seq):   # 16分を3人で
            q = i * 0.25; v = 0.9 if i % 4 == 0 else 0.6
            if who == 'd': m.add('orgd', st + q, p_mountain_drum(0.45 * v), pan=0.0)
            elif who == 'p': m.add('orgd', st + q, p_pick(0.3 * v), pan=-0.5)
            else: m.add('orgd', st + q, p_hammer(0.18 * v), pan=0.5)
        for q in (0, 1.5, 2.5): m.kick('kick', st + q, d_kick(0.85))
        for i, k in enumerate((1, 1, 2, 1, 1.5, 1, 2, 1.335)): m.add('org2', st + i * 0.5, v_deep_horn(root * k, 0.45 * m.beat, 0.5 if i % 4 == 0 else 0.38), pan=0.0)   # 角笛の刻み
        if sec == 2 and b % 2 == 0: harm_dwarf5(m, 'org1', st, cf[2] * 2 if cf[2] * 2 <= hz('Eb4') else cf[2], cf, 7.8 * m.beat, 0.5, 'o')
        if sec in (1, 3) and b % 2 == 1: harm_dwarf5(m, 'org2', st + 3.5, chord(cn)[0], chord(cn), 0.4 * m.beat, 0.7, 'e', True)
        if b in (3, 31): _c3_roll(m, st, 2, 8, 0.7)
        if sec in (2, 3, 4):   # 火花のように左右へ跳ぶ細かい音型（左右の広がり）
            for i in range(16): m.add('pluck', st + i * 0.25, v_pluck(cf[(0, 2, 1, 2)[i % 4]] * 4, 0.55 if i % 4 == 0 else 0.4, 0.55), pan=-0.65 if i % 2 else 0.65)
        if b == 0:
            for base, s in ((16, 0), (32, 0), (80, 2), (96, 2)):
                for q, nn, l in chant: harm_dwarf5(m, 'org1', base + q, hz(_tpn(nn, s)), chord(prog[int((base + q) // 4)]), l * m.beat * 0.92, 0.75, 'a')
            for q, nn, l in long: m.add('org2', q, OB.horns(hz(nn), l * m.beat * 0.95, 0.35), pan=0.3); m.add('org2', q, v_deep_horn(hz(nn), l * m.beat * 0.95, 0.4), pan=-0.3)

    cfg = dict(padwave='saw', padcut=1100, pad=0.3, duck_pad=0.55, leadwave='tri', lead=0.0, bass_pat=[(0, 1.4, 1), (1.5, 0.9, 1), (2.5, 1.4, 1)], basswave='sq', bass=0.24, duck_bass=0.45,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.2, 3500), rev_level=1.7, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.55, pluck=0.25, fx=0.45, crash_bars=())
    cfg.update(p or {})
    m, x = image(138, 4, prog, [], cfg, extra)
    return m, _level_sections(m, x, [0, 4, 12, 20, 28])


# ━━━━━━━━━━ 3章ステージ4（第一坑道）のボス「鉱山の親方」の試作（2026-11-12）━━━━━━━━━━
# 鉱夫たちを束ねる親方。武器「大地砕き」（叩いた所に地割れが残る戦鎚）、スキル「大落盤」（3か所に印 → 順に大きな岩が落ちる）。ランタンの並ぶ坑道
# この親方だけの楽器：大地砕きの戦鎚（p_earth_hammer。低い一撃と地割れ）・落盤の岩（p_boulder。大きな岩が落ちる、3つ順に）・親方の号令（v_foreman。荒く太い声。皆が5声で応える）
# ノイズは短く（3章は「雑音感」を避ける）
def p_earth_hammer(vel=1.0):
    """大地砕きの戦鎚：巨大な戦鎚が地面を打つ「ドゴッ」と、地面が割れて小石が跳ねる短い音"""
    n = int(1.2 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * np.cumsum(42 * (1 + 1.0 * np.exp(-t / 0.02))) / SR) * np.exp(-t / 0.4)
    x += lowpass(noise(n), 900, 0.8) * np.exp(-t / 0.04) * 0.6
    for _ in range(5):   # 地割れ：小石が跳ねる
        k = int(rng.uniform(0.06, 0.3) * SR); m_ = int(0.03 * SR); tt = np.arange(m_) / SR
        x[k:k + m_] += bp(noise(m_), 500, 1600) * np.exp(-tt / 0.008) * rng.uniform(0.15, 0.3)
    return tame(hp(np.tanh(x * 1.5), 28, 2), 6) * vel


def p_boulder(vel=1.0, f=38):
    """落盤の岩：大きな岩が坑道の床に落ちる、重く鈍い「ドン」（f で岩ごとに高さを少し変える）"""
    n = int(1.0 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * np.cumsum(f * (1 + 0.5 * np.exp(-t / 0.03))) / SR) * np.exp(-t / 0.3)
    x += np.sin(2 * np.pi * f * 2.3 * t) * np.exp(-t / 0.08) * 0.3 + lowpass(noise(n), 600, 0.7) * np.exp(-t / 0.05) * 0.5
    return hp(np.tanh(x * 1.6), 28, 2) * vel


def _rockfall(m, q, v=1.0):
    """大落盤：3つの岩が順に落ちる「ドン・ドン・ドーン」（左・右・真ん中）"""
    for i, (dq, f, pn) in enumerate(((0, 44, -0.5), (0.5, 40, 0.5), (1.0, 34, 0.0))):
        m.add('fx', q + dq, p_boulder((0.6, 0.65, 0.85)[i] * v, f), pan=pn)


def v_foreman(f, dur, vel=1.0, vowel='a'):
    """親方の号令：荒く太い親方の声。頭が強く、少しかすれて（ドワーフの声より荒い）"""
    n = int((dur + 0.3) * SR); t = np.arange(n) / SR
    g = f * (1 + 0.02 * np.exp(-t / 0.04))
    x = saw(g, n) * 0.8 + square(g, n, 0.35) * 0.2
    fm = {'a': ((620, 950), (1150, 1500)), 'o': ((400, 680), (850, 1150)), 'e': ((450, 750), (1700, 2050))}[vowel]
    y = bp(x, *fm[0]) * 1.0 + bp(x, *fm[1]) * 0.5 + lowpass(x, 300, 0.7) * 0.3 + bp(noise(n), 600, 1800) * 0.06 * (1 + np.abs(np.sin(2 * np.pi * 30 * t)))   # かすれ
    y = tame(lowpass(np.tanh(y * 2.0), 2400, 0.7), 8)
    return y / (np.abs(y).max() + 1e-9) * adsr(n, 0.01, 0.15, 0.75, 0.15, dur) * vel


def _foreman_layers(m, q, f, l, tones, k=1.0):
    """旋律を3つで重ねる：ドワーフの合唱（5声）・ホルン・ドワーフの低い角笛（1オクターブ下）"""
    import make_bgm as OB
    d = l * m.beat * 0.95
    harm_dwarf5(m, 'org1', q, f, tones, d, 0.7 * k, 'a')
    m.add('org2', q, OB.horns(f, d, 0.28 * k), pan=0.3)
    m.add('org2', q, v_deep_horn(f / 2, d, 0.4 * k), pan=-0.2)


C3F_MEL = [(0, 'A3', 1), (1, 'A3', .5), (1.5, 'C4', .5), (2, 'E4', 2), (4, 'D4', 1.5), (5.5, 'C4', .5), (6, 'A3', 2), (8, 'B3', 1), (9, 'D4', 1), (10, 'F4', 2),
           (12, 'E4', 3), (15, 'C4', 1), (16, 'F4', 1), (17, 'E4', .5), (17.5, 'C4', .5), (18, 'A3', 2), (20, 'D4', 1.5), (21.5, 'F4', .5), (22, 'D4', 2),
           (24, 'B3', 1), (25, 'D4', 1), (26, 'G#3', 2), (28, 'F4', 2), (30, 'D4', 2)]   # 親方の旋律（イの短調）
C3F_CMD = [(0, 'A3', 0.5, 'a'), (0.5, 'A3', 0.5, 'a'), (1, 'E4', 1, 'o')]   # 号令「ハッ・ハッ・オー！」


@song('sketch_ch3_foreman_a')
def sketch_ch3_foreman_a(p=None):
    """A 号令と一撃：イ短調→ロ短調・132・4拍子・16小節（約29秒）。親方の号令（ハッ・ハッ・オー！）に皆が5声でそろって応え、毎拍のキックと大太鼓の行進。1小節目に大地砕きの一撃、
    句の終わりに大落盤（ドン・ドン・ドーン）。旋律は合唱・ホルン・低い角笛の3つで
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    P = list(P_AMIN)
    prog = P + [_tpc(c, 2) for c in P]
    mel = C3F_MEL + [(32 + q, _tpn(nn, 2), l) for q, nn, l in C3F_MEL]

    def extra(m, b, st, cf, cn):
        for q in range(4): m.kick('kick', st + q, d_kick(0.85)); m.add('orgd', st + q, p_mountain_drum(0.5 if q % 2 == 0 else 0.35))
        for q in (0.5, 1.5, 2.5, 3.5): m.add('orgd', st + q, p_pick(0.3), pan=-0.5)
        if b % 4 == 0: m.add('fx', st, p_earth_hammer(0.8))
        if b % 4 == 3: _rockfall(m, st + 2)
        if b % 2 == 0:
            for q, nn, l, vw in C3F_CMD: m.add('lead', st + 2 + q, v_foreman(hz(_tpn(nn, 0 if b < 8 else 2)), l * m.beat * 0.9, 0.7, vw), pan=0.0)
        else: harm_dwarf5(m, 'org2', st + 3, chord(cn)[0], chord(cn), 0.45 * m.beat, 0.7, 'e', True)   # 皆の応え「ヘイ！」

    def double(m, q, f, l): _foreman_layers(m, q, f, l, chord(prog[int(q // 4)]), 1.0 if q < 32 else 1.1)
    cfg = dict(padwave='saw', padcut=1000, pad=0.28, duck_pad=0.5, leadwave='tri', lead=0.45, lead_dly=0.25, bass_pat=[(q, 0.9, 1) for q in range(4)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.38, rev=(2.4, 3500), rev_level=1.6, dly_beats=0.75, double=double, org1=0.45, org2=0.45, orgd=0.55, fx=0.5, crash_bars=())
    cfg.update(p or {})
    def extra2(m, b, st, cf, cn):   # 旋律は double で鳴らす（lead の線は親方の号令に使うので、シンセの主旋律は鳴らさない）
        if b == 0:
            for q, nn, l in mel: double(m, q, hz(nn), l)
        extra(m, b, st, cf, cn)
    return image(132, 4, prog, [], cfg, extra2)


@song('sketch_ch3_foreman_b')
def sketch_ch3_foreman_b(p=None):
    """B 大落盤：変ロ短調→ハ短調・96・4拍子・16小節（40秒）。半分の速さに感じる重さ。大落盤の「ドン・ドン・ドーン」が小節ごとの型になり（3つの岩）、大地砕きが2小節ごとに地を割る。
    ドワーフの低い角笛が太い和音、合唱が旋律を5声で、親方の号令が句の頭に。響きは坑道（2.6秒）
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    P = [_tpc(c, 1) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _tp(C3F_MEL, 1)
    mel = m1 + [(32 + q, _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        m.kick('kick', st, d_kick(0.9)); m.kick('kick', st + 2.5, d_kick(0.7))
        _rockfall(m, st + 1.5, 0.9)
        for q in (1, 3): m.add('orgd', st + q, p_pick(0.35), pan=-0.5); m.add('orgd', st + q + 0.5, p_hammer(0.2), pan=0.5)
        if b % 2 == 0: m.add('fx', st, p_earth_hammer(0.85)); m.add('org2', st, v_deep_horn(cf[0], 7.6 * m.beat, 0.6), pan=0.0)
        if b % 4 == 0:
            for q, nn, l, vw in C3F_CMD: m.add('lead', st + q, v_foreman(hz(_tpn(nn, 1 if b < 8 else 3)), l * m.beat * 0.9, 0.7, vw), pan=0.0)

    def double(m, q, f, l): _foreman_layers(m, q, f, l, chord(prog[int(q // 4)]), 1.0 if q < 32 else 1.1)
    cfg = dict(padwave='saw', padcut=950, pad=0.3, duck_pad=0.5, leadwave='tri', lead=0.45, lead_dly=0.25, bass_pat=[(0, 2.3, 1), (2.5, 1.4, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.4, rev=(2.6, 3500), rev_level=1.7, dly_beats=0.75, double=double, org1=0.45, org2=0.45, orgd=0.55, fx=0.5, crash_bars=())
    cfg.update(p or {})
    def extra2(m, b, st, cf, cn):   # 旋律は double で鳴らす（lead の線は親方の号令に使うので、シンセの主旋律は鳴らさない）
        if b == 0:
            for q, nn, l in mel: double(m, q, hz(nn), l)
        extra(m, b, st, cf, cn)
    return image(96, 4, prog, [], cfg, extra2)


@song('sketch_ch3_foreman_c')
def sketch_ch3_foreman_c(p=None):
    """C 大地砕き：ト短調→イ短調・12/8（8分＝300、付点4分＝100）・16小節（約38秒）。駆ける 12/8。大地砕きが付点の1拍目と3拍目に、3人の打ち手が付点の間を分け合い、
    句の終わりに大落盤。親方の号令が2小節ごとに、皆が「ヘイ！」で応える。旋律は合唱・ホルン・低い角笛の3つで（付点4分が1拍）
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    P = [_tpc(c, -2) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _to128(_tp(C3F_MEL, -2))
    mel = m1 + [(96 + q, _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        for q in (0, 6): m.kick('kick', st + q, d_kick(0.85)); m.add('fx', st + q, p_earth_hammer(0.55 if q == 0 else 0.4))
        _work_hocket(m, st, 0.9, [('p', 2), ('h', 3), ('d', 4), ('p', 5), ('p', 8), ('h', 9), ('d', 10), ('h', 11)])
        if b % 4 == 3: _rockfall(m, st + 6, 0.9)
        if b % 2 == 0:
            for q, nn, l, vw in C3F_CMD: m.add('lead', st + q * 3, v_foreman(hz(_tpn(nn, -2 if b < 8 else 0)), l * 3 * m.beat * 0.9, 0.7, vw), pan=0.0)
        else: harm_dwarf5(m, 'org2', st + 9, chord(cn)[0], chord(cn), 1.2 * m.beat, 0.7, 'e', True)

    def double(m, q, f, l): _foreman_layers(m, q, f, l, chord(prog[int(q // 12)]), 1.0 if q < 96 else 1.1)
    cfg = dict(padwave='saw', padcut=1000, pad=0.28, duck_pad=0.5, leadwave='tri', lead=0.45, lead_dly=0.25, bass_pat=[(0, 2.8, 1), (3, 2.8, 1), (6, 2.8, 1), (9, 2.8, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.38, rev=(2.4, 3500), rev_level=1.6, dly_beats=3, double=double, org1=0.45, org2=0.45, orgd=0.55, fx=0.5, crash_bars=())
    cfg.update(p or {})
    def extra2(m, b, st, cf, cn):   # 旋律は double で鳴らす（lead の線は親方の号令に使うので、シンセの主旋律は鳴らさない）
        if b == 0:
            for q, nn, l in mel: double(m, q, hz(nn), l)
        extra(m, b, st, cf, cn)
    return image(300, 12, prog, [], cfg, extra2)


@song('bgm_boss_ch3_s4')
def bgm_boss_ch3_s4(p=None):
    """号令と一撃（3章ステージ4・第一坑道のボス「鉱山の親方」）：イの短調→ロの短調・132・4拍子・32小節（約58秒）。試作A から仕上げた（2026-11-12）。
    開発者「他のボス曲と同じようにボスらしく臨場感を」→ 新しい作り方の空間づくりを入れた：
      ・前と奥：親方の号令は響きを少なく真ん中の前に（付点8分のピンポン・ディレイで左右へ返る）、太鼓は少し奥、合唱とホルンと角笛は響きを多く奥に
      ・左右の広がり：つるはしは左、金槌は右、大太鼓は真ん中（3人の協力）。落盤の岩が左・右・真ん中と横切る。後半はシンセの細かい音型が16分で左右に跳ぶ
      ・呼吸：キックでパッドと低音と残響が沈む（サイドチェイン）
      ・盛り上がりと引き：前奏で号令だけ → 一人ずつ加わる。ブレイクで太鼓が抜け、遠くの号令と角笛だけ。太鼓とティンパニの連打で次へ（3章はライザーを使わない）。区切りの頭に大地砕き
    【進行と感情】
      号令 1〜4     1小節目から全部の太鼓と緊張の刻みで行進が始まり、親方の号令に皆が「ヘイ！」
      行進 5〜12    i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）：毎拍の行進、旋律は合唱・ホルン・低い角笛の3つ。4小節ごとに大地砕き、句の終わりに大落盤
      地鳴り 13〜16 ♭VImaj7–iv7–♭VII–V7/v（ブレイク）：太鼓が抜け、低い角笛の長い和音、坑道の奥から号令がこだまする。遠くで岩が落ちる
      行進 17〜24   1音上（ロの短調）。シンセの細かい音型が加わる
      頂 25〜32     ロの短調で、合唱が5声で旋律を全部、金管の和音、大落盤が2小節ごと。E7（イの短調の V）で頭へ
    【ボスの入りと緊張】2026-11-12 開発者「切り替わった瞬間ボスだと分かるように、緊張感とリズムを。一度きりの音ではなく、曲自体が大きく切り替わるように」→ 1小節目から全部が鳴る。全体に低い大弦の緊張の刻み（16分・3・3・2、主和音と属和音で半音上へ）。道中の「坑道の労働歌」（104・素直な8分の打ち分け）とテンポもリズムも違う。ブレイクでも刻みは小さく続く
    【この親方だけの楽器】大地砕きの戦鎚・落盤の岩・親方の号令"""
    import make_bgm as OB
    P = list(P_AMIN)
    P2 = [_tpc(c, 2) for c in P]
    prog = ['Am', 'Am', 'Bb', 'E7'] + P + ['Fmaj7', 'Dm7', 'G', 'F#7'] + P2 + P2[:7] + ['E7']
    mel = [(16 + q, nn, l) for q, nn, l in C3F_MEL] + [(64 + q, _tpn(nn, 2), l) for q, nn, l in C3F_MEL]
    climax = [(96 + q, _tpn(nn, 2), l) for q, nn, l in C3F_MEL if q < 28] + [(124, 'G#3', 2), (126, 'B3', 2)]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2 if b < 16 else 3 if b < 24 else 4
        root = chord(cn, 2)[0]
        up = 0 if b < 16 else 2
        march = sec in (1, 3, 4)
        # 太鼓（1小節目から全部・ブレイクで抜ける）
        if sec != 2:
            for q in range(4): m.kick('kick', st + q, d_kick(0.85 if q % 2 == 0 else 0.7)); m.add('orgd', st + q, p_mountain_drum(0.5 if q % 2 == 0 else 0.35), pan=0.0)
        if sec != 2:
            for q in (0.5, 1.5, 2.5, 3.5): m.add('orgd', st + q, p_pick(0.3), pan=-0.75)
        if sec != 2:
            for q in (0.75, 1.75, 2.75, 3.75): m.add('orgd', st + q, p_hammer(0.18), pan=0.75)
        if sec != 2: m.add('fx', st, OB.timpani(root, 0.3), pan=0.0)
        # 大地砕き（区切りの頭と4小節ごと）・大落盤（句の終わり、頂では2小節ごと）
        if b % 4 == 0 and sec != 2: m.add('fx', st, p_earth_hammer(0.9 if b in (0, 4, 16, 24) else 0.75), pan=0.0)
        # 緊張の刻み（1小節目から）
        _boss_ostinato(m, st, cf, 0.6 if sec == 2 else 1.0, cn in ('Am', 'E7', 'Bm', 'F#7'))
        if sec != 2 and (b % 4 == 3 or (sec == 4 and b % 2 == 1)) and b != 31: _rockfall(m, st + 2, 0.9 if sec == 4 else 0.8)
        # ブレイク：遠くの岩と、低い角笛の長い和音
        if sec == 2:
            m.add('org2', st, v_deep_horn(cf[0], 3.8 * m.beat, 0.55), pan=0.0); m.add('org2', st, OB.horns(cf[1] * 2, 3.8 * m.beat, 0.2), pan=0.3)
            if b in (12, 14): m.add('fx', st + 2.5, p_boulder(0.35, 36), pan=(-0.7, 0.7)[b // 2 % 2])
            if b == 15:
                for i in range(8): m.add('fx', st + 2 + i * 0.25, OB.timpani(root, 0.08 + 0.04 * i))
                _c3_roll(m, st, 2, 8, 0.6)
        if b in (3, 23): _c3_roll(m, st, 2, 8, 0.6)
        # 親方の号令（前・ディレイで左右へ）と皆の応え「ヘイ！」（奥）
        if sec == 2:
            if b % 2 == 0:
                for q, nn, l, vw in C3F_CMD: m.add('lead', st + q, v_foreman(hz(nn), l * m.beat * 0.9, 0.5, vw), pan=0.0)
            else: harm_dwarf5(m, 'org2', st + 3, chord(cn)[0], chord(cn), 0.45 * m.beat, 0.4, 'e', True)
        elif b % 2 == 0:
            for q, nn, l, vw in C3F_CMD: m.add('lead', st + 2 + q, v_foreman(hz(_tpn(nn, up)), l * m.beat * 0.9, 0.7, vw), pan=0.0)
        elif sec > 0 or b == 3: harm_dwarf5(m, 'org2', st + 3, chord(cn)[0], chord(cn), 0.45 * m.beat, 0.7, 'e', True)
        # シンセの細かい音型（左右に跳ぶ）
        if sec >= 3:
            for i in range(16): m.add('pluck', st + i * 0.25, v_pluck(cf[(0, 1, 2, 1)[i % 4]] * 4, 0.55 if i % 4 == 0 else 0.35, 0.5), pan=-0.6 if i % 2 else 0.6)
        # 頂：金管の和音
        if sec == 4 and b % 2 == 0: _brass_chord(m, st, chord(cn, 2), 7.6 * m.beat, 0.3)
        if b == 0:
            for q, nn, l in mel: double(m, q, hz(nn), l)
            for q, nn, l in climax:
                _foreman_layers(m, q, hz(nn), l, chord(prog[int(q // 4)]), 1.15)
                harm_dwarf5(m, 'org1', q, hz(nn) * 2 if hz(nn) * 2 <= hz('E4') else hz(nn), chord(prog[int(q // 4)]), l * m.beat * 0.95, 0.4, 'o')

    def double(m, q, f, l): _foreman_layers(m, q, f, l, chord(prog[int(q // 4)]), 1.0)
    cfg = dict(padwave='saw', padcut=1100, pad=0.3, duck_pad=0.5, leadwave='tri', lead=0.45, lead_dly=0.3, bass_pat=[(q, 0.9, 1) for q in range(4)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.4, 4000), rev_level=1.7, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.6, pluck=0.34, fx=0.5, crash_bars=())
    cfg.update(p or {})
    m, x = image(132, 4, prog, [], cfg, extra)
    return m, _level_sections(m, x, [0, 4, 12, 16, 24])


# ━━━━━━━━━━ 3章ステージ8（炉の広場）のボス「鍛冶の名工」＋弟子たちの試作（2026-11-12）━━━━━━━━━━
# 大きな炉と金床の広場。名工が手槌で金床を軽く打って「ここを打て」と示し、弟子たちが大槌で続く（本物の鍛冶の師弟の打ち方。統率と協力）
# 武器「不壊の盾」（弾へ飛んでいき、着いた所で3回転）・スキル「焼き入れ」（周りの仲間の攻撃×1.3）
# この名工だけの楽器：名工の金床（p_master_anvil。音の高さのある金床、旋律を打てる。金属は低く柔らかく G5 まで）・焼き入れ（p_quench。焼けた鉄を水に入れる短い「ジュッ」）・不壊の盾（p_shield_turn。重い盾が回る低い「ウォン」、3回で左・真ん中・右）
def p_master_anvil(f, vel=1.0):
    """名工の金床：手槌で打つ、音の高さのある金床。澄んだ芯と少しの倍音、短い余韻（G5 まで・高い倍音は弱く）"""
    while f > hz('G5'): f /= 2
    n = int(0.9 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * f * t) * np.exp(-t / 0.25) + np.sin(2 * np.pi * f * 2.0 * t) * np.exp(-t / 0.08) * 0.25 + np.sin(2 * np.pi * f * 2.76 * t) * np.exp(-t / 0.03) * 0.12
    x += bp(noise(n), 400, 1500) * np.exp(-t / 0.004) * 0.3
    x = tame(lowpass(x, 2000, 0.7), 10)
    return x / (np.abs(x).max() + 1e-9) * vel


def p_quench(vel=1.0):
    """焼き入れ：焼けた鉄を水に入れる短い「ジュッ」と、泡の小さな粒（0.35秒で切る。高い所は削る）"""
    n = int(0.4 * SR); t = np.arange(n) / SR
    x = bp(noise(n), 700, 2200) * np.exp(-t / 0.09) * (1 + 0.5 * np.sin(2 * np.pi * 37 * t))
    for _ in range(6):
        k = int(rng.uniform(0.05, 0.3) * SR); m_ = int(0.02 * SR); tt = np.arange(m_) / SR
        x[k:k + m_] += np.sin(2 * np.pi * rng.uniform(300, 700) * tt) * np.exp(-tt / 0.006) * 0.3
    x += np.sin(2 * np.pi * 80 * t) * np.exp(-t / 0.05) * 0.5
    x = tame(lowpass(x, 2400, 0.7), 8) * np.clip((0.4 - t) / 0.05, 0, 1)
    return x / (np.abs(x).max() + 1e-9) * vel


def p_shield_turn(vel=1.0, f=82):
    """不壊の盾：重い鉄の盾が1回転する低い「ウォン」（風を切る音は少しだけ）"""
    n = int(0.35 * SR); t = np.arange(n) / SR
    env = np.sin(np.pi * np.clip(t / 0.3, 0, 1)) ** 2
    x = (np.sin(2 * np.pi * f * t) + np.sin(2 * np.pi * f * 2.02 * t) * 0.4 + np.sin(2 * np.pi * f * 3.1 * t) * 0.15) * env
    x += bp(noise(n), 300, 1200) * env * 0.25
    return tame(lowpass(x, 1500, 0.7), 6) / 1.6 * vel


def _shield_spin(m, q, v=1.0, step=0.5):
    """不壊の盾の3回転：左・真ん中・右と回る"""
    for i, pn in enumerate((-0.6, 0.0, 0.6)): m.add('fx', q + i * step, p_shield_turn((0.6, 0.7, 0.8)[i] * v, (78, 82, 87)[i]), pan=pn)


C3M_MEL = [(0, 'E4', 1.5), (1.5, 'D4', .5), (2, 'C4', 1), (3, 'A3', 1), (4, 'F4', 2), (6, 'E4', 1), (7, 'D4', 1),
           (8, 'B3', 1), (9, 'D4', 1), (10, 'G4', 2), (12, 'E4', 3), (15, 'G4', 1), (16, 'A4', 1.5), (17.5, 'G4', .5), (18, 'F4', 1), (19, 'C4', 1),
           (20, 'D4', 1), (21, 'F4', 1), (22, 'B3', 2), (24, 'G#3', 1), (25, 'B3', 1), (26, 'D4', 1), (27, 'E4', 1), (28, 'F4', 2), (30, 'D4', 2)]   # 名工の旋律（イの短調）


@song('sketch_ch3_smith_a')
def sketch_ch3_smith_a(p=None):
    """A 師弟の槌：ホの短調→嬰ヘの短調・126・4拍子・16小節（約30秒）。名工が金床を「カン・カン」と軽く打って示し、弟子たちが大槌と大太鼓で「ドン！ドン！」と続く（呼びかけと応え）。
    名工の金床は和音の音を旋律のように打つ。句の終わりに焼き入れの「ジュッ」、8小節ごとに不壊の盾の3回転。旋律は合唱・ホルン・低い角笛の3つ
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    P = [_tpc(c, -5) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _tp(C3M_MEL, -5)
    mel = m1 + [(32 + q, _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        _boss_ostinato(m, st, cf, 1.0, cn in (prog[0], prog[6], prog[8], prog[14]))   # ボスの入りと緊張の刻み
        t = [f * 4 for f in cf]
        for q, k in ((0, 0), (0.5, 2), (2.5, 1)): m.add('pluck', st + q, p_master_anvil(t[k], 0.5), pan=0.25)   # 名工が示す
        _forge_rhythm(m, st, cf, (1, 2, 3, 3.5))   # 弟子たちが向こう槌で続く（左右交互・金床で跳ねる）
        for q in (1, 3): m.add('orgd', st + q, p_mountain_drum(0.4), pan=0.0)
        for q in (0, 2): m.kick('kick', st + q, d_kick(0.85))
        if b % 4 == 3: m.add('fx', st + 3.5, p_quench(0.45), pan=0.3)
        if b % 8 == 7: _shield_spin(m, st + 2, 0.9)
        if b % 2 == 1: harm_dwarf5(m, 'org2', st + 3, chord(cn)[0], chord(cn), 0.45 * m.beat, 0.6, 'e', True)
        if b == 0:
            for q, nn, l in mel: _foreman_layers(m, q, hz(nn), l, chord(prog[int(q // 4)]), 1.0 if q < 32 else 1.1)

    cfg = dict(padwave='saw', padcut=1100, pad=0.28, duck_pad=0.5, leadwave='tri', lead=0.0, bass_pat=[(0, 0.9, 1), (1, 0.4, 1), (2, 0.9, 1), (3, 0.4, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.4, rev=(2.2, 4000), rev_level=1.6, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.55, pluck=0.4, fx=0.5, crash_bars=())
    cfg.update(p or {})
    return image(126, 4, prog, [], cfg, extra)


@song('sketch_ch3_smith_b')
def sketch_ch3_smith_b(p=None):
    """B 焼き入れ：ハの短調→ニの短調・108・4拍子・16小節（約36秒）。4小節ごとに名工の金床の打ちが4分 → 8分 → 3連 → 16分と熱を上げ、次の頭で焼き入れの「ジュッ」と皆の一撃。
    9小節目からはスキル「焼き入れ」（仲間の攻撃×1.3）：1音上がり、弟子たちの大槌が倍に増え、打ちが強くなる。旋律は合唱・ホルン・低い角笛の3つ
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    P = [_tpc(c, 3) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _tp(C3M_MEL, 3 - 12)
    mel = m1 + [(32 + q, _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        _boss_ostinato(m, st, cf, 1.0, cn in (prog[0], prog[6], prog[8], prog[14]))   # ボスの入りと緊張の刻み
        hot = b >= 8; k = 1.3 if hot else 1.0
        t = [f * 4 for f in cf]
        step = (1, 0.5, 1 / 3, 0.25)[b % 4]
        for i in range(int(round(4 / step))): m.add('pluck', st + i * step, p_master_anvil(t[i % 3], (0.3 + 0.1 * (b % 4)) * (1 if i % 2 == 0 else 0.7)), pan=0.25)
        m.kick('kick', st, d_kick(0.9)); m.kick('kick', st + 2.5, d_kick(0.7 * k))
        _forge_rhythm(m, st, cf, (1, 2, 3) if not hot else (1, 1.5, 2, 3, 3.5), (), k)   # 向こう槌（焼き入れの後は倍に）
        m.add('orgd', st + 2, p_mountain_drum(0.45 * k), pan=0.0)
        if b % 4 == 0:
            m.add('fx', st, p_quench(0.55), pan=0.0); m.add('fx', st, p_earth_hammer(0.6 * k))
            harm_dwarf5(m, 'org2', st, chord(cn)[0], chord(cn), 0.5 * m.beat, 0.7, 'e', True)
        if b == 7: _shield_spin(m, st + 2, 0.9, 0.5)
        if b == 0:
            for q, nn, l in mel: _foreman_layers(m, q, hz(nn), l, chord(prog[int(q // 4)]), 1.0 if q < 32 else 1.2)

    cfg = dict(padwave='saw', padcut=1000, pad=0.3, duck_pad=0.5, leadwave='tri', lead=0.0, bass_pat=[(0, 2.3, 1), (2.5, 1.4, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.4, 4000), rev_level=1.7, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.55, pluck=0.4, fx=0.5, crash_bars=())
    cfg.update(p or {})
    return image(108, 4, prog, [], cfg, extra)


@song('sketch_ch3_smith_c')
def sketch_ch3_smith_c(p=None):
    """C 不壊の盾：ロの短調→嬰ハの短調・12/8（8分＝270、付点4分＝90）・16小節（約43秒）。重い盾が回るように、付点4分ごとに名工の金床、その間を弟子たちが分け合って打つ（3人の打ち）。
    2小節ごとに不壊の盾の3回転（左・真ん中・右）、句の終わりに焼き入れ。旋律は合唱・ホルン・低い角笛の3つで、付点4分が1拍
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    P = [_tpc(c, 2) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _to128(_tp(C3M_MEL, 2 - 12))
    mel = m1 + [(96 + q, _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        _boss_ostinato(m, st, cf, 1.0, cn in (prog[0], prog[6], prog[8], prog[14]), n=12, step=1, acc=(0, 3, 6, 8, 10), nb=(11,))   # ボスの入りと緊張の刻み
        t = [f * 4 for f in cf]
        _forge_rhythm(m, st, cf, (0, 3, 6, 9), (2, 5, 8, 11), 0.9)   # 名工の手槌が「カン」と示し、付点4分ごとに向こう槌
        for q in (0, 6): m.kick('kick', st + q, d_kick(0.85))
        for q in (0, 6): m.add('orgd', st + q, p_mountain_drum(0.45), pan=0.0)
        for q in (1, 4, 7, 10): m.add('orgd', st + q, p_pick(0.22), pan=-0.7)
        if b % 2 == 1: _shield_spin(m, st + 6, 0.9, 1.5)
        if b % 4 == 3: m.add('fx', st + 10.5, p_quench(0.45), pan=0.3)
        if b % 4 == 0: harm_dwarf5(m, 'org2', st + 9, chord(cn)[0], chord(cn), 1.2 * m.beat, 0.6, 'e', True)
        if b == 0:
            for q, nn, l in mel: _foreman_layers(m, q, hz(nn), l, chord(prog[int(q // 12)]), 1.0 if q < 96 else 1.1)

    cfg = dict(padwave='saw', padcut=1100, pad=0.28, duck_pad=0.5, leadwave='tri', lead=0.0, bass_pat=[(0, 2.8, 1), (3, 2.8, 1), (6, 2.8, 1), (9, 2.8, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.4, rev=(2.4, 4000), rev_level=1.6, dly_beats=3, org1=0.45, org2=0.45, orgd=0.55, pluck=0.4, fx=0.5, crash_bars=())
    cfg.update(p or {})
    return image(270, 12, prog, [], cfg, extra)


# ━━━━━━━━━━ ボスの入り（2026-11-12 開発者「道中曲から切り替わった瞬間、ボスなんだなってわかりやすく曲調を変えて、ボスらしい緊張感と、リズムを持たせて」。これからのボス曲すべて）━━━━━━━━━━
# 2026-11-12 開発者「切り替わった後に分かりやすく違う音を入れるのではなく、曲自体が大きく切り替わり、その曲自体の変化に気づけるのが理想。一度きりの音は入れない」
# → 前触れや一撃は使わない。1小節目から曲の全部（太鼓・緊張の刻み・テンポ・拍子・調）がボスの曲として鳴り、道中の曲との違いで気づかせる
# 緊張の刻み：低い弓の大弦が細かく、アクセントは 3・3・2（道中の曲の素直な刻みと違うリズム）。主和音と属和音では半音上（♭2）へ寄って緊張を作る
def _boss_ostinato(m, st, cf, v=1.0, flat=False, n=16, step=0.25, acc=(0, 3, 6, 8, 11, 14), nb=(7, 15), track='orgd', pan=-0.2):
    """ボスの緊張の刻み（16分・3・3・2）。flat=True で nb の所を半音上へ、それ以外は1オクターブ上へ"""
    import make_bgm as OB
    r = cf[0]
    while r > hz('E2'): r /= 2
    while r < hz('A1'): r *= 2
    for i in range(n):
        f = (r * 2 ** (1 / 12) if flat else r * 2) if i in nb else r
        m.add(track, st + i * step, v_great_viol(f, step * 0.8 * m.beat, (0.6 if i in acc else 0.32) * v, 0.5), pan=pan)


def _forge_rhythm(m, st, cf, hits, taps=(), v=1.0):
    """鍛冶のリズム：向こう槌（弟子2人が左右で交互に大槌を打ち下ろす「ガン」）と、槌が金床で跳ねる「チ・チ・チ」（だんだん小さく速く）、
    名工の手槌が「ここを打て」と金床を軽く打つ「カン」（taps）。金属は名工の金床と同じく低く柔らかく"""
    ring = cf[0] * 4; tap = cf[2] * 4
    for i, q in enumerate(hits):
        pn = (-0.55, 0.55)[i % 2]
        m.add('orgd', st + q, p_hammer(0.32 * v), pan=pn); m.add('orgd', st + q, p_mountain_drum(0.16 * v), pan=pn * 0.5)   # 熱い鉄を打つ重さ
        for dt, bv in ((0.11, 0.16), (0.19, 0.1), (0.25, 0.06)): m.add('pluck', st + q + dt / m.beat, p_master_anvil(ring, bv * v), pan=pn * 0.6)   # 金床で跳ねる
    for q in taps: m.add('pluck', st + q, p_master_anvil(tap, 0.3 * v), pan=0.2)


def _hi_strings(m, q, f, l, vel=1.0, track='lead'):
    """高い弦の合奏（バイオリン2本を左右に）：低い音ばかりのドワーフの曲の上で、ボスの緊張と格を出す相対的に高い楽器（G5 まで・高い所は丸める）"""
    import make_bgm as OB
    while f > hz('G5'): f /= 2
    d = l * m.beat * 0.95
    for j, (pn, dt) in enumerate(((-0.45, 0.0), (0.45, 0.012))):
        m.add(track, q + dt / m.beat, lowpass(OB.violin(f * (1, 1.003)[j], d, 0.32 * vel), 3800, 0.7), pan=pn)


def _hi_spiccato(m, st, cf, v=1.0, n=8, step=0.5, track='lead'):
    """高い弦の刻み（弓を弦の上で跳ねさせる短い音）：和音の音を8分で上下に。左右に交互"""
    import make_bgm as OB
    t = []
    for f in cf + [cf[0] * 2]:
        f = f * 2
        while f > hz('D5'): f /= 2
        t.append(f)
    t = sorted(t)
    for i in range(n):
        f = t[(0, 1, 2, 3, 2, 1, 2, 3)[i % 8] % len(t)]
        m.add(track, st + i * step, lowpass(OB.violin(f, 0.16 * m.beat, (0.26 if i % 2 == 0 else 0.18) * v, 0.01, 0.0), 3500, 0.7), pan=(-0.5, 0.5)[i % 2])


C3M_VLN = [(2, 'A4', .5), (2.5, 'C5', .5), (3, 'E5', 1), (6, 'F5', 1), (7, 'D5', 1), (10.5, 'B4', .5), (11, 'D5', .5), (11.5, 'F5', .5),
           (12, 'E5', 2), (14, 'G5', 1), (15, 'E5', 1), (18, 'C5', .5), (18.5, 'E5', .5), (19, 'F5', 1), (22, 'D5', 1), (23, 'F5', 1),
           (26, 'G#4', .5), (26.5, 'B4', .5), (27, 'D5', 1), (28, 'F5', 2), (30, 'D5', 1), (31, 'E5', 1)]   # 名工の旋律の隙間に答える高い弦（イの短調）


@song('bgm_boss_ch3_s8')
def bgm_boss_ch3_s8(p=None):
    """師弟の槌（3章ステージ8・炉の広場のボス「鍛冶の名工」＋弟子たち）：ホの短調→嬰ヘの短調・126・4拍子・32小節（約61秒）。試作A から仕上げた（2026-11-12）。
    名工が手槌で金床を「カン・カン」と軽く打って示し、弟子2人が向こう槌で左右交互に続く（本物の鍛冶の師弟の打ち方。統率と協力）。開発者「鍛冶っぽい音が少ない」→ 鍛冶のリズム、
    「ボスらしさが少し足りないので、相対的に高い楽器を」→ 高い弦の合奏（バイオリン）：主旋律の隙間に答える対旋律・8分で跳ねる刻み・頂で旋律の1オクターブ上
    【ボスの入り】1小節目から全部（鍛冶のリズム・太鼓・低い大弦の緊張の刻み 3・3・2・高い弦の刻み）が鳴る。道中の「槌の誓い」（3拍子）と拍子もリズムも違う。一度きりの音は入れない
    【進行と感情】
      示し 1〜4     i–i–♭II–V7：名工の「カン・カン」、弟子の向こう槌、高い弦の刻み、皆の「ヘイ！」
      師弟 5〜12    i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）：旋律は合唱・ホルン・低い角笛の3つ、隙間に高い弦が答える。句の終わりに焼き入れ、8小節目に不壊の盾の3回転
      焼き入れ 13〜16 ♭VImaj7–iv7–♭VII–V7/v（ブレイク）：太鼓と向こう槌が抜け、名工の金床だけが打ち続ける。高い弦が長く伸ばし、低い角笛の和音。緊張の刻みは小さく続く
      師弟 17〜24   1音上（嬰ヘの短調）。向こう槌が倍に（スキル「焼き入れ」の仲間の攻撃×1.3）
      頂 25〜32     嬰ヘの短調で、合唱が5声で旋律を全部、高い弦が1オクターブ上で重なり、金管の和音。B7（ホの短調の V）で頭へ
    【空間】名工の金床は少し右の前、向こう槌は左右、大太鼓は真ん中、合唱とホルンと角笛は響きを多く奥、高い弦は左右に広く付点8分のピンポン・ディレイ。キックでパッドが呼吸する
    【この名工だけの楽器】名工の金床・焼き入れ・不壊の盾"""
    import make_bgm as OB
    P = [_tpc(c, -5) for c in P_AMIN]
    P2 = [_tpc(c, 2) for c in P]
    prog = ['Em', 'Em', 'F', 'B7'] + P + ['Cmaj7', 'Am7', 'D', 'C#7'] + P2 + P2[:7] + ['B7']
    m1 = _tp(C3M_MEL, -5)
    mel = [(16 + q, nn, l) for q, nn, l in m1] + [(64 + q, _tpn(nn, 2), l) for q, nn, l in m1]
    climax = [(96 + q, _tpn(nn, 2), l) for q, nn, l in m1 if q < 28] + [(124, 'D#4', 2), (126, 'F#4', 2)]
    v1 = _tp(C3M_VLN, -5)
    vln = [(16 + q, nn, l) for q, nn, l in v1] + [(64 + q, _tpn(nn, 2), l) for q, nn, l in v1]
    held = [(48, 'G4', 4), (52, 'C5', 4), (56, 'A4', 4), (60, 'C#5', 4)]
    tens = ('Em', 'B7', 'F#m', 'C#7')

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2 if b < 16 else 3 if b < 24 else 4
        brk = sec == 2
        t = [f * 4 for f in cf]
        for q, k in ((0, 0), (0.5, 2), (2.5, 1)): m.add('pluck', st + q, p_master_anvil(t[k], 0.5), pan=0.25)   # 名工が示す
        if brk:
            for q in (1, 1.5, 2, 3, 3.5): m.add('pluck', st + q, p_master_anvil(t[(0, 1, 2, 1, 0)[int(q * 2) % 5]], 0.3), pan=0.25)
        else:
            _forge_rhythm(m, st, cf, (1, 2, 3, 3.5) if sec < 3 else (1, 1.5, 2, 3, 3.5), (), 1.0 if sec < 3 else 1.15)   # 弟子たちの向こう槌
            for q in (1, 3): m.add('orgd', st + q, p_mountain_drum(0.4), pan=0.0)
            for q in (0, 2): m.kick('kick', st + q, d_kick(0.85))
            m.add('fx', st, OB.timpani(chord(cn, 2)[0], 0.28), pan=0.0)
            _hi_spiccato(m, st, cf, 0.8 if sec < 4 else 1.0)
        _boss_ostinato(m, st, cf, 0.6 if brk else 1.0, cn in tens)
        if b % 4 == 3: m.add('fx', st + 3.5, p_quench(0.45), pan=0.3)
        if b % 8 == 7 and not brk: _shield_spin(m, st + 2, 0.9)
        if brk: m.add('org2', st, v_deep_horn(cf[0], 3.8 * m.beat, 0.5), pan=0.0)
        if b == 15: _c3_roll(m, st, 2, 8, 0.6)
        if b % 2 == 1 and not brk: harm_dwarf5(m, 'org2', st + 3, chord(cn)[0], chord(cn), 0.45 * m.beat, 0.6, 'e', True)
        if sec == 4 and b % 2 == 0: _brass_chord(m, st, chord(cn, 2), 7.6 * m.beat, 0.3)
        if b == 0:
            for q, nn, l in mel: _foreman_layers(m, q, hz(nn), l, chord(prog[int(q // 4)]), 1.0 if q < 64 else 1.1)
            for q, nn, l in vln: _hi_strings(m, q, hz(nn), l, 0.9)
            for q, nn, l in held: _hi_strings(m, q, hz(nn), l, 0.7)
            for q, nn, l in climax:
                _foreman_layers(m, q, hz(nn), l, chord(prog[int(q // 4)]), 1.15)
                harm_dwarf5(m, 'org1', q, hz(nn) * 2 if hz(nn) * 2 <= hz('E4') else hz(nn), chord(prog[int(q // 4)]), l * m.beat * 0.95, 0.4, 'o')
                _hi_strings(m, q, hz(nn) * 4 if hz(nn) * 4 <= hz('G5') else hz(nn) * 2, l, 0.85)

    cfg = dict(padwave='saw', padcut=1100, pad=0.3, duck_pad=0.5, leadwave='tri', lead=1.0, lead_dly=0.22, bass_pat=[(0, 0.9, 1), (1, 0.4, 1), (2, 0.9, 1), (3, 0.4, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.4, 4000), rev_level=1.7, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.48, pluck=0.4, fx=0.5, crash_bars=())
    cfg.update(p or {})
    m, x = image(126, 4, prog, [], cfg, extra)
    return m, _level_sections(m, x, [0, 4, 12, 16, 24])


# ━━━━━━━━━━ 3章ステージ12（山の王座）のボス「ドワーフの王」の試作（2026-11-12）━━━━━━━━━━
# 地底の巨大な広間の王座。3章の最後のボス。武器「王の両刃」（大斧で2周回って斬り、周りを引き寄せる）・「王家の戦旗」、スキル「山の守り」「総掛かりの号令」（斧を掲げる溜めの後、王と取り巻きがいっせいに攻撃）
# この王だけの楽器：王の声（v_king_voice。深く威厳のある独唱の低い声、荒くない）・王家の大角笛（v_royal_horn。戦旗の下で吹く、明るく大きな金管）・王の両刃（p_axe_spin。大斧が回る低い「ヴォン」と刃の鈍い光、2周）
# 道中の「炉の鼓動」（ヘの短調・138・4拍子）とテンポ・拍子・調を変える。1小節目から全部が鳴り、一度きりの音は入れない。相対的に高い楽器（高い弦）も入れる
def v_king_voice(f, dur, vel=1.0, vowel='o'):
    """王の声：深く威厳のある独唱の低い男声（E2〜E4）。ゆっくり大きく揺れ、荒さは無い（親方の号令と違う）"""
    while f > hz('E4'): f /= 2
    while f < hz('E2'): f *= 2
    n = int((dur + 0.5) * SR); t = np.arange(n) / SR
    vib = 1 + 0.009 * np.sin(2 * np.pi * 4.8 * t) * np.clip((t - 0.25) / 0.4, 0, 1)
    x = saw(f * vib, n) * 0.75 + saw(f * vib * 1.002, n) * 0.25
    fm = {'o': ((380, 620), (780, 1080)), 'a': ((580, 880), (1050, 1380)), 'u': ((270, 430), (620, 880))}[vowel]
    y = bp(x, *fm[0]) * 1.0 + bp(x, *fm[1]) * 0.5 + lowpass(x, 220, 0.7) * 0.5
    y = tame(lowpass(y, 2100, 0.7), 7)
    return y / (np.abs(y).max() + 1e-9) * adsr(n, 0.06, 0.3, 0.9, 0.3, dur) * vel


def v_royal_horn(f, dur, vel=1.0):
    """王家の大角笛：戦旗の下で吹く、明るく大きな金管（G2〜C5）。吹くとふくらんで明るくなり、2本が少しずれて太い"""
    while f > hz('C5'): f /= 2
    while f < hz('G2'): f *= 2
    n = int((dur + 0.4) * SR); t = np.arange(n) / SR
    env = adsr(n, 0.05, 0.3, 0.85, 0.25, dur)
    x = saw(f, n) * 0.6 + saw(f * 1.004, n) * 0.4
    y = lowpass(x, 500 + 1600 * env * (1 - 0.3 * np.exp(-t / 0.05)), 0.9) * env
    return tame(y, 7) / (np.abs(y).max() + 1e-9) * vel


def p_axe_spin(vel=1.0, f=98):
    """王の両刃：大斧が1回りする低い「ヴォン」と、刃の鈍い光（金属は低く短く）"""
    n = int(0.45 * SR); t = np.arange(n) / SR
    env = np.sin(np.pi * np.clip(t / 0.38, 0, 1)) ** 2
    x = (np.sin(2 * np.pi * f * t) + np.sin(2 * np.pi * f * 2.9 * t) * 0.25) * env
    x += bp(noise(n), 350, 1500) * env ** 2 * 0.35
    k = int(0.2 * SR); g = np.arange(n - k) / SR
    x[k:] += np.sin(2 * np.pi * 620 * g) * np.exp(-g / 0.05) * 0.12   # 刃の鈍い光
    return tame(lowpass(x, 1800, 0.7), 6) / 1.5 * vel


def _axe_spin(m, q, v=1.0, step=0.5):
    """王の両刃の2周：左から右へ、もう一度左から右へ（2周目が強い）"""
    for i, pn in enumerate((-0.6, 0.6, -0.6, 0.6)): m.add('fx', q + i * step, p_axe_spin((0.5, 0.6, 0.7, 0.85)[i] * v, (92, 98, 92, 104)[i]), pan=pn)


def _all_strike(m, q, cn, v=1.0):
    """総掛かり：王と取り巻きがいっせいに打つ（大太鼓・金槌・ティンパニ・金管の突き・皆の「ヘイ！」が同時に）"""
    import make_bgm as OB
    cf = chord(cn, 2)
    m.kick('kick', q, d_kick(0.95)); m.add('orgd', q, p_mountain_drum(0.6 * v), pan=0.0); m.add('orgd', q, p_hammer(0.3 * v), pan=-0.5)
    m.add('fx', q, OB.timpani(cf[0], 0.45 * v)); _brass_chord(m, q, cf, 0.45 * m.beat, 0.45 * v)
    harm_dwarf5(m, 'org2', q, chord(cn)[0], chord(cn), 0.4 * m.beat, 0.6 * v, 'e', True)


def _king_layers(m, q, f, l, tones, k=1.0):
    """王の旋律を3つで重ねる：ドワーフの合唱（5声）・王家の大角笛・低い角笛（1オクターブ下）"""
    d = l * m.beat * 0.95
    harm_dwarf5(m, 'org1', q, f, tones, d, 0.7 * k, 'o')
    m.add('org2', q, v_royal_horn(f, d, 0.4 * k), pan=0.3)
    m.add('org2', q, v_deep_horn(f / 2, d, 0.4 * k), pan=-0.2)


C3K_MEL = [(0, 'A3', 2), (2, 'E4', 1.5), (3.5, 'D4', .5), (4, 'C4', 1), (5, 'D4', 1), (6, 'F4', 2), (8, 'G4', 1.5), (9.5, 'F4', .5), (10, 'D4', 1), (11, 'B3', 1),
           (12, 'C4', 1), (13, 'E4', 1), (14, 'G4', 2), (16, 'A4', 2), (18, 'G4', 1), (19, 'F4', 1), (20, 'D4', 1.5), (21.5, 'F4', .5), (22, 'B3', 2),
           (24, 'E4', 1), (25, 'G#3', 1), (26, 'B3', 1), (27, 'D4', 1), (28, 'F4', 2), (30, 'D4', 1), (31, 'E4', 1)]   # 王の旋律（イの短調。大きく跳ぶ）


@song('sketch_ch3_king_a')
def sketch_ch3_king_a(p=None):
    """A 王の威厳：ハの短調→ニの短調・80・4拍子・16小節（48秒）。道中の 138 から半分ほどの重い歩み。王の声が旋律を独唱し（前）、合唱と大角笛と低い角笛が後半で重なる（奥）。
    緊張の刻み（16分）が遅いテンポの上で細かく動き、大太鼓は3連で転がる。4小節目ごとに総掛かり（ダン・ダン・ダーン）、高い弦が長く伸ばす
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    P = [_tpc(c, 3) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _tp(C3K_MEL, 3)
    mel = m1 + [(32 + q, _tpn(nn, 2), l) for q, nn, l in m1]
    tens = (prog[0], prog[6], prog[8], prog[14])

    def extra(m, b, st, cf, cn):
        m.kick('kick', st, d_kick(0.9)); m.kick('kick', st + 2.5, d_kick(0.7))
        for i in range(12): m.add('orgd', st + i / 3, p_mountain_drum((0.5 if i % 3 == 0 else 0.22)), pan=0.0) if i % 3 != 1 or b % 2 else None
        for q in (1, 3): m.add('orgd', st + q, p_hammer(0.22), pan=0.5)
        m.add('fx', st, OB.timpani(chord(cn, 2)[0], 0.3))
        _boss_ostinato(m, st, cf, 0.9, cn in tens)
        _hi_strings(m, st, cf[2] * 4 if cf[2] * 4 <= hz('G5') else cf[2] * 2, 3.8, 0.55)
        if b % 4 == 3:
            for q in (2, 2.5, 3): _all_strike(m, st + q, cn, 0.8 if q < 3 else 1.0)
        if b % 2 == 0: m.add('org2', st, v_royal_horn(cf[0] * 2, 1.0 * m.beat, 0.4), pan=0.3); m.add('org2', st + 1, v_royal_horn(cf[2] * 2, 1.0 * m.beat, 0.4), pan=0.3)
        if b == 0:
            for q, nn, l in mel:
                m.add('lead', q, v_king_voice(hz(nn), l * m.beat * 0.95, 0.75, 'o' if l < 2 else 'a'), pan=0.0)
                if q >= 32: _king_layers(m, q, hz(nn), l, chord(prog[int(q // 4)]), 0.9)

    import make_bgm as OB
    cfg = dict(padwave='saw', padcut=1000, pad=0.3, duck_pad=0.5, leadwave='tri', lead=0.8, lead_dly=0.22, bass_pat=[(0, 2.3, 1), (2.5, 1.4, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.45, rev=(2.8, 4000), rev_level=1.8, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.5, pluck=0.4, fx=0.5, crash_bars=())
    cfg.update(p or {})
    return image(80, 4, prog, [], cfg, extra)


@song('sketch_ch3_king_b')
def sketch_ch3_king_b(p=None):
    """B 王の両刃：ホの短調→嬰ヘの短調・160・4拍子・16小節（24秒）。道中より速く鋭い。2小節ごとに王の両刃の2周（左→右→左→右）、高い弦が8分で跳ね、緊張の刻みが16分で駆ける。
    旋律は合唱・大角笛・低い角笛の3つ（速い刻みの上で長い音を堂々と）、王の声は句の頭に。句の終わりに総掛かり
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    import make_bgm as OB
    P = [_tpc(c, -5) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _tp(C3K_MEL, -5)
    mel = m1 + [(32 + q, _tpn(nn, 2), l) for q, nn, l in m1]
    tens = (prog[0], prog[6], prog[8], prog[14])

    def extra(m, b, st, cf, cn):
        for q in (0, 1.5, 2.5): m.kick('kick', st + q, d_kick(0.9 if q == 0 else 0.7)); m.add('orgd', st + q, p_mountain_drum(0.45), pan=0.0)
        for q in (1, 3): m.add('orgd', st + q, p_hammer(0.26), pan=0.5); m.add('orgd', st + q + 0.5, p_pick(0.22), pan=-0.6)
        m.add('fx', st, OB.timpani(chord(cn, 2)[0], 0.3))
        _boss_ostinato(m, st, cf, 1.0, cn in tens)
        _hi_spiccato(m, st, cf, 0.9, 8, 0.5, 'pluck')
        if b % 2 == 1: _axe_spin(m, st + 2, 0.9, 0.5)
        if b % 4 == 3: _all_strike(m, st + 3.5, cn)
        if b % 4 == 0: m.add('lead', st, v_king_voice(cf[0] * 2, 1.8 * m.beat, 0.7, 'a'), pan=0.0)
        if b == 0:
            for q, nn, l in mel: _king_layers(m, q, hz(nn), l, chord(prog[int(q // 4)]), 1.0 if q < 32 else 1.1)

    cfg = dict(padwave='saw', padcut=1100, pad=0.28, duck_pad=0.5, leadwave='tri', lead=0.8, lead_dly=0.22, bass_pat=[(0, 0.6, 1), (0.75, 0.6, 1), (1.5, 0.9, 1), (2.5, 0.9, 1), (3.25, 0.6, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.4, rev=(2.4, 4000), rev_level=1.6, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.5, pluck=0.7, fx=0.5, crash_bars=())
    cfg.update(p or {})
    return image(160, 4, prog, [], cfg, extra)


@song('sketch_ch3_king_c')
def sketch_ch3_king_c(p=None):
    """C 総掛かりの号令：トの短調→イの短調・12/8（8分＝252、付点4分＝84）・16小節（約46秒）。王が号令をかけ（王の声）、大太鼓の3連と緊張の刻みが「溜め」を作り、
    4小節目ごとに斧を掲げる溜め（高い弦のトレモロがふくらむ）の後、総掛かりで皆がいっせいに3つ打つ。2小節ごとに王の両刃の2周。旋律は合唱・大角笛・低い角笛の3つ（付点4分が1拍）
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    import make_bgm as OB
    P = [_tpc(c, -2) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _to128(_tp(C3K_MEL, -2))
    mel = m1 + [(96 + q, _tpn(nn, 2), l) for q, nn, l in m1]
    tens = (prog[0], prog[6], prog[8], prog[14])

    def extra(m, b, st, cf, cn):
        for q in (0, 6): m.kick('kick', st + q, d_kick(0.9))
        for q in range(12): m.add('orgd', st + q, p_mountain_drum(0.5 if q % 3 == 0 else 0.2), pan=0.0) if q % 3 != 1 else None
        for q in (3, 9): m.add('orgd', st + q, p_hammer(0.26), pan=0.5)
        _boss_ostinato(m, st, cf, 0.9, cn in tens, n=12, step=1, acc=(0, 3, 6, 8, 10), nb=(11,))
        if b % 2 == 1: _axe_spin(m, st + 6, 0.85, 1.5)
        if b % 4 == 2:   # 斧を掲げる溜め
            for j, f in enumerate((cf[0] * 4, cf[2] * 2)): m.add('pluck', st, OB.tremolo(f if f <= hz('G5') else f / 2, 12 * m.beat, 0.25), pan=(-0.45, 0.45)[j])
        if b % 4 == 3:
            for q in (0, 1.5, 3): _all_strike(m, st + q, cn, 0.85 if q < 3 else 1.0)
        if b % 4 == 0:
            for q, f, l in ((0, cf[0] * 2, 2), (3, cf[2], 2), (6, cf[0] * 2, 5)): m.add('lead', st + q, v_king_voice(f, l * m.beat * 0.95, 0.7, 'a'), pan=0.0)
        if b == 0:
            for q, nn, l in mel: _king_layers(m, q, hz(nn), l, chord(prog[int(q // 12)]), 1.0 if q < 96 else 1.1)

    cfg = dict(padwave='saw', padcut=1000, pad=0.28, duck_pad=0.5, leadwave='tri', lead=0.8, lead_dly=0.22, bass_pat=[(0, 2.8, 1), (3, 2.8, 1), (6, 2.8, 1), (9, 2.8, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.6, 4000), rev_level=1.7, dly_beats=3, org1=0.45, org2=0.45, orgd=0.5, pluck=0.5, fx=0.5, crash_bars=())
    cfg.update(p or {})
    return image(252, 12, prog, [], cfg, extra)


@song('bgm_boss_ch3_s12')
def bgm_boss_ch3_s12(p=None):
    """総掛かりの号令（3章ステージ12・山の王座のボス「ドワーフの王」。3章の最後のボス）：ホの短調→嬰ヘの短調・160・4拍子・40小節（60秒）。試作B に C の雰囲気を合わせた（2026-11-12）。
    B の速く鋭い刻みと王の両刃の2周に、C の「王の号令 → 斧を掲げる溜め（高い弦のトレモロ）→ 皆がいっせいに打つ」流れと、転がる3連の大太鼓を合わせた
    【ボスの入り】1小節目から全部（大太鼓・低い大弦の緊張の刻み 3・3・2・高い弦の刻み・王の号令）が鳴る。道中の「炉の鼓動」（ヘの短調・138）より速く、調もリズムも違う。一度きりの音は入れない
    【進行と感情】
      号令 1〜4      i–i–♭II–V7：王の声の号令、皆の「ヘイ！」、高い弦が8分で跳ねる
      両刃 5〜12     i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）：旋律は合唱・王家の大角笛・低い角笛の3つ。2小節ごとに王の両刃の2周
      溜め 13〜16    ♭VImaj7–iv7–♭VII–V7/v：太鼓が3連で転がり、高い弦のトレモロがふくらみ、王の声が長く伸ばす（斧を掲げる溜め）。16小節目で総掛かり
      総掛かり 17〜24 1音上（嬰ヘの短調）。4小節ごとに号令 → 溜め → 皆がいっせいに3つ打つ。旋律は3つで
      両刃 25〜32    王の声が旋律を独唱（前）、王の両刃が毎小節、緊張の刻みが強く
      頂 33〜40      合唱が5声で旋律を全部、高い弦が1オクターブ上、金管の和音。B7（ホの短調の V）で頭へ
    【空間】王の声は真ん中の前で付点8分のピンポン・ディレイ、大斧は左右を2周、合唱と大角笛と角笛は響きを多く奥、高い弦は左右に広く。キックでパッドが呼吸する
    【この王だけの楽器】王の声・王家の大角笛・王の両刃"""
    import make_bgm as OB
    P = [_tpc(c, -5) for c in P_AMIN]
    P2 = [_tpc(c, 2) for c in P]
    prog = ['Em', 'Em', 'F', 'B7'] + P + ['Cmaj7', 'Am7', 'D', 'C#7'] + P2 + P2 + P2[:7] + ['B7']
    m1 = _tp(C3K_MEL, -5)
    mel = [(16 + q, nn, l) for q, nn, l in m1] + [(64 + q, _tpn(nn, 2), l) for q, nn, l in m1]
    solo = [(96 + q, _tpn(nn, 2), l) for q, nn, l in m1]
    climax = [(128 + q, _tpn(nn, 2), l) for q, nn, l in m1 if q < 28] + [(156, 'D#4', 2), (158, 'F#4', 2)]
    call = [(0, 0, 1), (1, 2, 1), (2, 0, 2)]   # 号令：根音・5度・根音（1オクターブ上）
    tens = ('Em', 'B7', 'F#m', 'C#7')

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2 if b < 16 else 3 if b < 24 else 4 if b < 32 else 5
        root = chord(cn, 2)[0]
        roll = sec == 2 or (sec == 3 and b % 4 >= 2)
        # 太鼓：B の鋭い型、溜めでは3連で転がる
        if roll:
            for i in range(12): m.add('orgd', st + i / 3, p_mountain_drum(0.5 if i % 3 == 0 else 0.18 + 0.02 * i), pan=0.0)
            m.kick('kick', st, d_kick(0.85))
        else:
            for q in (0, 1.5, 2.5): m.kick('kick', st + q, d_kick(0.9 if q == 0 else 0.7)); m.add('orgd', st + q, p_mountain_drum(0.45), pan=0.0)
            for q in (1, 3): m.add('orgd', st + q, p_hammer(0.24), pan=0.5); m.add('orgd', st + q + 0.5, p_pick(0.2), pan=-0.6)
        m.add('fx', st, OB.timpani(root, 0.3))
        _boss_ostinato(m, st, cf, 0.7 if sec == 2 else 1.0, cn in tens)
        # 高い弦：ふだんは8分で跳ね、溜めではトレモロがふくらむ
        if roll:
            for j, f in enumerate((cf[0] * 4, cf[2] * 2)): m.add('pluck', st, OB.tremolo(f if f <= hz('G5') else f / 2, 3.9 * m.beat, 0.22 + 0.04 * (b % 2)), pan=(-0.45, 0.45)[j])
        else: _hi_spiccato(m, st, cf, 0.85 if sec < 5 else 1.0, 8, 0.5, 'pluck')
        # 王の両刃の2周
        if (sec in (1, 5) and b % 2 == 1) or sec == 4: _axe_spin(m, st + 2, 0.85, 0.5)
        # 総掛かり（溜めの後、皆がいっせいに3つ）
        if b == 15 or (sec == 3 and b % 4 == 3) or (sec == 5 and b % 4 == 3 and b != 39):
            for q in (2, 2 + 2 / 3, 3 + 1 / 3): _all_strike(m, st + q, cn, 0.85 if q < 3 else 1.0)
        # 王の号令（4小節ごと）と、皆の「ヘイ！」
        if b % 4 == 0 and sec != 4:
            for q, k, l in call: m.add('lead', st + q, v_king_voice(cf[k] * (2 if q == 2 else 1), l * m.beat * 0.95, 0.7, 'a'), pan=0.0)
        if sec == 2 and b % 2 == 1: m.add('lead', st, v_king_voice(cf[0] * 2, 3.8 * m.beat, 0.55, 'o'), pan=0.0)
        if b % 2 == 1 and not roll and sec != 2: harm_dwarf5(m, 'org2', st + 3, chord(cn)[0], chord(cn), 0.4 * m.beat, 0.55, 'e', True)
        if sec == 5 and b % 2 == 0: _brass_chord(m, st, chord(cn, 2), 7.6 * m.beat, 0.3)
        if b == 0:
            for q, nn, l in mel: _king_layers(m, q, hz(nn), l, chord(prog[int(q // 4)]), 1.0 if q < 64 else 1.1)
            for q, nn, l in solo:
                m.add('lead', q, v_king_voice(hz(nn), l * m.beat * 0.95, 0.75, 'o' if l < 2 else 'a'), pan=0.0)
                m.add('org2', q, v_deep_horn(hz(nn) / 2, l * m.beat * 0.95, 0.3), pan=-0.2)
            for q, nn, l in climax:
                _king_layers(m, q, hz(nn), l, chord(prog[int(q // 4)]), 1.15)
                harm_dwarf5(m, 'org1', q, hz(nn) * 2 if hz(nn) * 2 <= hz('E4') else hz(nn), chord(prog[int(q // 4)]), l * m.beat * 0.95, 0.4, 'o')
                _hi_strings(m, q, hz(nn) * 4 if hz(nn) * 4 <= hz('G5') else hz(nn) * 2, l, 0.85, 'pluck')

    cfg = dict(padwave='saw', padcut=1100, pad=0.28, duck_pad=0.5, leadwave='tri', lead=0.8, lead_dly=0.22, bass_pat=[(0, 0.6, 1), (0.75, 0.6, 1), (1.5, 0.9, 1), (2.5, 0.9, 1), (3.25, 0.6, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.6, 4000), rev_level=1.7, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.48, pluck=1.3, fx=0.5, crash_bars=())
    cfg.update(p or {})
    m, x = image(160, 4, prog, [], cfg, extra)
    return m, _level_sections(m, x, [0, 4, 12, 16, 24, 32])


# ━━━━━━━━━━ 4章（蒸気機関の雪国・科学の国）の楽器とイメージ（2026-11-12 作り直し）━━━━━━━━━━
# 開発者：「雪に蒸気機関と、あまりない組み合わせですが、忙しく動く工業と、冷たい雪の印象を大事に」
# 忙しく動く工業：歯車の刻み（16分で休みなく）・蒸気の息（2つのシリンダーが左右で交互）・鉄の機械（低いガシャン）・汽笛
# 冷たい雪：氷のチェレスタ（澄んで冷たい、低め）・北のフィドル（響き弦がうっすら共鳴する独奏の弦）・蒸気オルガン（9度を足した冷たい和音）・吹雪・雪を踏む行進と軍の小太鼓
# 新しい作り方なので短調でシリアスに。冷たさは9度の和音と澄んだ楽器で出す。金属と鈴は低く柔らかく（G5 まで）
def p_gear(vel=1.0, tock=False):
    """歯車の刻み：小さな歯車が噛み合う「チッ」（tock＝少し低い「タッ」）。高い所は丸める"""
    n = int(0.06 * SR); t = np.arange(n) / SR
    f = 1500 if not tock else 1050
    x = np.sin(2 * np.pi * f * t) * np.exp(-t / 0.006) + bp(noise(n), 600, 2000) * np.exp(-t / 0.003) * 0.5
    return lowpass(x, 2500, 0.7) / 1.2 * vel


def p_piston(vel=1.0):
    """蒸気の息：シリンダーから蒸気が抜ける短い「シュッ」と、ピストンの低い「ポッ」（0.15秒で切る）"""
    n = int(0.16 * SR); t = np.arange(n) / SR
    x = bp(noise(n), 400, 1700) * np.exp(-t / 0.035) * 0.8 + np.sin(2 * np.pi * np.cumsum(120 * (1 + np.exp(-t / 0.01))) / SR) * np.exp(-t / 0.03) * 0.6
    x = tame(lowpass(x, 2200, 0.7), 6) * np.clip((0.16 - t) / 0.03, 0, 1)
    return x / (np.abs(x).max() + 1e-9) * vel


def p_clank(vel=1.0):
    """鉄の機械：重い鉄の部品が動く低い「ガシャン」（ベルトコンベア・鎖）。金属は低く短く"""
    n = int(0.35 * SR); t = np.arange(n) / SR
    x = sum(np.sin(2 * np.pi * f * t) * np.exp(-t / d) * a for f, d, a in ((190, 0.12, 1.0), (283, 0.07, 0.6), (437, 0.04, 0.35), (610, 0.025, 0.2)))
    x += bp(noise(n), 300, 1400) * np.exp(-t / 0.015) * 0.5
    x[int(0.05 * SR):] += (np.sin(2 * np.pi * 260 * t[:n - int(0.05 * SR)]) * np.exp(-t[:n - int(0.05 * SR)] / 0.03) * 0.4)   # 遅れてもう一つ当たる
    return tame(lowpass(x, 2000, 0.7), 6) / 1.6 * vel


def v_ice_celesta(f, vel=1.0, dur=1.2):
    """氷のチェレスタ：雪の粒のように冷たく澄んだ鈴（G5 まで。高い倍音はほとんど無い、短く消える）"""
    while f > hz('G5'): f /= 2
    n = int(dur * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * f * t) * np.exp(-t / 0.5) + np.sin(2 * np.pi * f * 2 * t) * np.exp(-t / 0.12) * 0.18 + np.sin(2 * np.pi * f * 3.98 * t) * np.exp(-t / 0.03) * 0.06
    x *= np.clip(t / 0.002, 0, 1)
    return lowpass(x, 2400, 0.7) * vel


def v_frost_fiddle(f, dur, vel=1.0):
    """北のフィドル：細く冷たい独奏の弦。弓の頭が少し鋭く、指を置くと少し下から上がり、遅れて揺れる。下に張った響き弦（1オクターブ上と5度上）がうっすら遅れて共鳴する（G5 まで）"""
    while f > hz('G5'): f /= 2
    n = int((dur + 0.5) * SR); t = np.arange(n) / SR
    vib = 1 + 0.006 * np.sin(2 * np.pi * 5.8 * t) * np.clip((t - 0.2) / 0.3, 0, 1)
    g = f * vib * (1 - 0.015 * np.exp(-t / 0.04))
    x = saw(g, n) * 0.8 + saw(g * 1.002, n) * 0.2
    y = bp(x, 260, 900) * 0.8 + bp(x, 900, 2300) * 0.55 + lowpass(x, 300, 0.7) * 0.2
    y += bp(noise(n), 1200, 2600) * 0.03 * np.exp(-t / 0.08)   # 弓の頭
    y = tame(lowpass(y, 3200, 0.7), 8)
    y = y / (np.abs(y).max() + 1e-9) * adsr(n, 0.04, 0.2, 0.85, 0.2, dur)
    env2 = np.clip(t / 0.25, 0, 1) * np.exp(-np.clip(t - dur, 0, None) / 0.5)
    y += (np.sin(2 * np.pi * f * 2 * t) * 0.05 + np.sin(2 * np.pi * f * 1.5 * t) * 0.04) * env2   # 響き弦
    return y * vel


def v_steam_organ(freqs, dur, vel=1.0):
    """蒸気オルガン：蒸気で鳴らすパイプの和音（8 フィートと4 フィート）。鳴り始めに少し息の「フッ」、音はまっすぐ（揺れない）で冷たい"""
    n = int((dur + 0.3) * SR); t = np.arange(n) / SR
    x = np.zeros(n)
    for f in freqs:
        while f > hz('C5'): f /= 2
        x += np.sin(2 * np.pi * f * t) + np.sin(2 * np.pi * f * 2 * t) * 0.35 + np.sin(2 * np.pi * f * 3 * t) * 0.12
    x = x / len(freqs) * adsr(n, 0.06, 0.2, 0.9, 0.25, dur)
    x += bp(noise(n), 500, 1800) * np.exp(-t / 0.05) * 0.06   # 蒸気の息
    return lowpass(x, 2400, 0.7) * vel


def v_steam_whistle(f, dur, vel=1.0):
    """汽笛：3本の管が短3度の和音で鳴る、少しかすれた冷たい汽笛（いちばん上が G5 を超えないよう下げる）。ゆっくりふくらんで消える"""
    while f * 1.5 > hz('G5'): f /= 2
    n = int((dur + 0.6) * SR); t = np.arange(n) / SR
    env = adsr(n, 0.15, 0.3, 0.85, 0.5, dur)
    x = sum(np.sin(2 * np.pi * f * r * t * (1 + 0.003 * np.sin(2 * np.pi * 3 * t))) * a for r, a in ((1, 1.0), (1.189, 0.8), (1.498, 0.6)))
    x += bp(noise(n), 700, 2000) * 0.15   # かすれ
    return tame(lowpass(x * env, 2400, 0.7), 6) / 2.4 * vel


def p_snow_step(vel=1.0):
    """雪を踏む行進：兵の靴が雪を踏む「ザクッ」（短く、低めの粒）"""
    n = int(0.12 * SR); t = np.arange(n) / SR
    x = bp(noise(n), 250, 1500) * np.exp(-t / 0.03) * (1 + 0.6 * (rng.random(n) > 0.97))
    return lowpass(x, 1800, 0.7) / 1.3 * vel


def p_field_snare(vel=1.0):
    """軍の小太鼓：陣形を組む兵の小太鼓（響き線は弱く、高い所は丸める）"""
    n = int(0.25 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * np.cumsum(190 * (1 + 0.3 * np.exp(-t / 0.01))) / SR) * np.exp(-t / 0.04) * 0.8 + bp(noise(n), 700, 2600) * np.exp(-t / 0.06) * 0.45
    return tame(lowpass(x, 2800, 0.7), 8) / 1.3 * vel


def p_blizzard(dur=3.0, vel=1.0):
    """吹雪：低く唸る風がゆっくり強まって弱まる（高い所は削り、「サー」と鳴らない）"""
    n = int(dur * SR); t = np.arange(n) / SR
    env = np.sin(np.pi * t / dur) ** 2 * (0.7 + 0.3 * np.sin(2 * np.pi * 0.7 * t))
    x = lowpass(noise(n), 700, 1.5) * env
    return x / (np.abs(x).max() + 1e-9) * vel


C4_FID_MEL = [(0, 'A4', 1), (1, 'D5', .5), (1.5, 'E5', .5), (2, 'F5', 1.5), (3.5, 'E5', .5), (4, 'D5', 2), (6, 'A4', 1), (7, 'C5', 1),
              (8, 'Bb4', 1), (9, 'A4', .5), (9.5, 'G4', .5), (10, 'A4', 2), (12, 'C#5', 1), (13, 'E5', 1), (14, 'A4', 2),
              (16, 'F5', 1.5), (17.5, 'E5', .5), (18, 'D5', 1), (19, 'A4', 1), (20, 'C5', 1), (21, 'E5', 1), (22, 'F5', 2),
              (24, 'G5', 1), (25, 'F5', .5), (25.5, 'E5', .5), (26, 'D5', 1), (27, 'Bb4', 1), (28, 'C#5', 2), (30, 'E5', 1), (31, 'A4', 1)]   # 北のフィドルの旋律（ニの短調）
C4_PROG = ['Dm9', 'Bbmaj7', 'Gm9', 'A7', 'Dm9', 'Fmaj7', 'Gm9', 'A7']


def _c4_fiddle(m, q, nn, l, vel=0.6, track='lead', pan=0.0):
    """フィドルの1音。2拍以上の音には北の国の装飾（上の音から素早く下りる前打音）を付ける。
    前打音は拍の少し前（0.07秒）に置き、本当の音はちょうど拍に（2026-11-12 開発者「2音が連続で流れる部分がリズムと合っていない」→ 前は前打音が拍の頭で、本当の音が遅れていた）"""
    f = hz(nn)
    g = 0.07 / m.beat
    if l >= 2 and q >= g:
        m.add(track, q - g, v_frost_fiddle(f * 2 ** (2 / 12), 0.06, vel * 0.55), pan=pan)
    m.add(track, q, v_frost_fiddle(f, l * m.beat * 0.95, vel), pan=pan)


def _c4_machine(m, st, v=1.0, beats=4):
    """忙しく動く工場：歯車が16分で休みなく（チッ・タッ）、蒸気の息は2つのシリンダーが左右で交互に裏拍、鉄の機械が2・4拍で低く"""
    for i in range(beats * 4): m.add('orgd', st + i * 0.25, p_gear((0.35 if i % 4 == 0 else 0.2) * v, i % 2 == 1), pan=(-0.3, 0.3)[i % 2])
    for i, q in enumerate(np.arange(0.5, beats, 1.0)): m.add('orgd', st + q, p_piston(0.4 * v), pan=(-0.6, 0.6)[i % 2])
    for q in range(1, beats, 2): m.add('orgd', st + q, p_clank(0.35 * v), pan=0.15)


def _c4_ice(m, st, cf, v=1.0, beats=4):
    """氷のチェレスタの刻み：和音の音を8分で上下に（冷たい粒が降るように）"""
    t = sorted([f * 4 for f in cf][:4])
    for i in range(beats * 2): m.add('pluck', st + i * 0.5, v_ice_celesta(t[(0, 2, 1, 3, 2, 1, 3, 2)[i % 8] % len(t)], (0.4 if i % 2 == 0 else 0.28) * v), pan=(-0.4, 0.4)[i % 2])


@song('sketch_ch4_instruments')
def sketch_ch4_instruments(p=None):
    """4章の楽器の紹介（蒸気機関の雪国）：ニの短調・104・4拍子・16小節。2小節ずつ：歯車の刻み → 蒸気の息と鉄の機械 → 雪を踏む行進と軍の小太鼓 → 氷のチェレスタ →
    蒸気オルガン（9度の和音）→ 北のフィドル（響き弦・装飾）→ 汽笛と吹雪 → 最後の2小節で全部"""
    prog = C4_PROG * 2

    def extra(m, b, st, cf, cn):
        sec = b // 2
        if sec == 0 or sec == 7:
            for i in range(16): m.add('orgd', st + i * 0.25, p_gear(0.6 if i % 4 == 0 else 0.4, i % 2 == 1), pan=(-0.3, 0.3)[i % 2])
        if sec == 1 or sec == 7:
            for i, q in enumerate((0.5, 1.5, 2.5, 3.5)): m.add('orgd', st + q, p_piston(0.45), pan=(-0.6, 0.6)[i % 2])
            for q in (1, 3): m.add('orgd', st + q, p_clank(0.4), pan=0.15)
        if sec == 2 or sec == 7:
            for q in range(4): m.add('fx', st + q, p_snow_step(0.9), pan=(-0.2, 0.2)[q % 2])
            for q in (1, 3, 3.5, 3.75): m.add('fx', st + q, p_field_snare(0.6 if q in (1, 3) else 0.35), pan=-0.1)
        if sec == 3 or sec == 7: _c4_ice(m, st, cf)
        if sec == 4 or sec == 7: m.add('org2', st, v_steam_organ(chord(cn), 3.8 * m.beat, 0.5), pan=0.0)
        if sec == 6:
            if b == 12: m.add('org2', st, v_steam_whistle(hz('D5'), 2.5 * m.beat, 0.5), pan=0.3)
            m.add('fx', st, p_blizzard(4 * m.beat, 0.4), pan=0.0)
        if sec == 7 and b == 15: m.add('org2', st + 2, v_steam_whistle(hz('D5'), 1.8 * m.beat, 0.4), pan=0.3)
        if b == 0:
            for q, nn, l in [r for r in C4_FID_MEL if r[0] < 8]:   # 北のフィドル（11〜12小節目と、最後の2小節）
                _c4_fiddle(m, 40 + q, nn, l, 0.6); _c4_fiddle(m, 56 + q, nn, l, 0.55)

    cfg = dict(padwave='saw', padcut=900, pad=0.0, leadwave='tri', lead=0.45, lead_dly=0.25, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], basswave='sq', bass=0.0, kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0,
               org_rev=0.4, rev=(2.6, 4000), rev_level=1.7, dly_beats=0.75, org1=0.45, org2=0.45, orgd=1.3, pluck=0.5, fx=1.0, crash_bars=())
    cfg.update(p or {})
    return image(104, 4, prog, [], cfg, extra)


@song('sketch_ch4_img')
def sketch_ch4_img(p=None):
    """4章のイメージ「凍える工場の朝」：ニの短調・112・4拍子・16小節（約34秒）。雪に閉ざされた国で、工場だけが休みなく動く。
    忙しさ（工業）：歯車が16分で休みなく、蒸気の息が左右で交互、鉄の機械が低く、キックが1・3拍。冷たさ（雪）：氷のチェレスタが8分で粒のように降り、蒸気オルガンが9度の冷たい和音、
    北のフィドルが装飾のある旋律（エルフの血）、4小節ごとに吹雪が強まって弱まる。8小節目と16小節目の終わりに汽笛（遠く・響き多く）
    9〜16：チェレスタが旋律を1オクターブ下でなぞり、雪を踏む行進と軍の小太鼓が加わる（陣形の兵）
    【空間】機械は前で乾いて左右に、チェレスタはピンポン・ディレイで左右へ、オルガンと汽笛と吹雪は奥で響く、フィドルは真ん中"""
    prog = C4_PROG * 2
    mel = C4_FID_MEL + [(32 + q, nn, l) for q, nn, l in C4_FID_MEL]

    def extra(m, b, st, cf, cn):
        for q in (0, 2): m.kick('kick', st + q, d_kick(0.8))
        _c4_machine(m, st, 1.0)
        _c4_ice(m, st, cf, 0.9)
        m.add('org2', st, v_steam_organ(chord(cn), 3.8 * m.beat, 0.45), pan=0.0)
        if b == 0: m.add('fx', st, p_blizzard(4 * 4 * m.beat * 0.9, 0.08), pan=0.0)   # 開発者「風・吹雪の音は控えて」
        if b % 8 == 7: m.add('org2', st + 2, v_steam_whistle(hz('D5'), 1.8 * m.beat, 0.35), pan=0.35)
        if b >= 8:
            for q in range(4): m.add('fx', st + q, p_snow_step(0.35), pan=(-0.2, 0.2)[q % 2])
            for q in (1, 3, 3.75): m.add('fx', st + q, p_field_snare(0.3 if q < 3.5 else 0.18), pan=-0.1)
        if b == 0:
            for q, nn, l in mel:
                _c4_fiddle(m, q, nn, l, 0.6)
                if q >= 32: m.add('pluck', q, v_ice_celesta(hz(nn) / 2, 0.3), pan=0.2)

    cfg = dict(padwave='saw', padcut=900, pad=0.0, leadwave='tri', lead=0.4, lead_dly=0.25, bass_pat=[(0, 0.9, 1), (1.5, 0.4, 1), (2, 0.9, 1), (3.5, 0.4, 1)], basswave='sq', bass=0.22, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.45, rev=(2.8, 4000), rev_level=1.8, dly_beats=0.75, org1=0.45, org2=0.45, orgd=1.2, pluck=0.5, fx=0.8, crash_bars=())
    cfg.update(p or {})
    return image(112, 4, prog, [], cfg, extra)


# ━━━━━━━━━━ 4章のステージの曲（2026-11-12 新しい作り方で作り直す。舞台ごとに調・テンポ・拍子・主役を分ける）━━━━━━━━━━
# 開発者「風？吹雪？の音は控えましょう」→ 吹雪は雪原の峠の区切りだけ、ごく小さく
# 雪原＝ロの短調・100・行進（主役：北のフィドル）／ 蒸気の街＝トの短調・3拍子 144・北の国の踊りと時計じかけ（主役：氷のチェレスタのオルゴール）／
# 工場と鉄道＝ハの短調・132・休みない機械（主役：蒸気オルガン）／ 研究所＝嬰ヘの短調・112・繊細な仕掛け（主役：チェレスタの16分の細工とフィドルの二重奏）
def p_bubble(vel=1.0):
    """試験管の泡：小さな泡がはじける「ポコッ」（音の高さが少し上がる短い音）"""
    n = int(0.08 * SR); t = np.arange(n) / SR
    f0 = rng.uniform(450, 800)
    x = np.sin(2 * np.pi * np.cumsum(f0 * (1 + 0.8 * t / 0.08)) / SR) * np.exp(-t / 0.02)
    return lowpass(x, 2200, 0.7) * vel


def v_coil_hum(f, dur, vel=1.0):
    """雷の柱の唸り：雷撃コイルが低く唸る電気の音（パチパチは鳴らさず、低い唸りが脈打つだけ）"""
    while f > hz('A2'): f /= 2
    n = int((dur + 0.2) * SR); t = np.arange(n) / SR
    x = square(f, n, 0.3) * 0.6 + saw(f * 2.003, n) * 0.3
    x = lowpass(x, 900, 1.2) * (0.6 + 0.4 * np.abs(np.sin(2 * np.pi * 6 * t))) * adsr(n, 0.1, 0.2, 0.9, 0.2, dur)
    return tame(x, 6) / (np.abs(x).max() + 1e-9) * vel


C4S_MEL = [(0, 'F#4', 1), (1, 'B4', 1), (2, 'C#5', .5), (2.5, 'D5', .5), (3, 'C#5', 1), (4, 'B4', 2), (6, 'D5', 1), (7, 'B4', 1),
           (8, 'E5', 1.5), (9.5, 'D5', .5), (10, 'B4', 1), (11, 'G4', 1), (12, 'A#4', 2), (14, 'C#5', 2),
           (16, 'D5', 1), (17, 'F#5', 1), (18, 'E5', .5), (18.5, 'D5', .5), (19, 'C#5', 1), (20, 'D5', 2), (22, 'A4', 2),
           (24, 'G5', 1), (25, 'F#5', .5), (25.5, 'E5', .5), (26, 'D5', 1), (27, 'B4', 1), (28, 'C#5', 1.5), (29.5, 'A#4', .5), (30, 'F#4', 2)]   # 雪原の行軍（ロの短調）


@song('bgm_battle_ch4_snow')
def bgm_battle_ch4_snow(p=None):
    """雪原の行軍（4章ステージ1〜2・9：吹雪の雪原・凍った運河・白熊の峠）：ロの短調・100・4拍子・24小節（約58秒）。2026-11-12 新しい作り方で作り直した。
    前の曲（ホの明るいドリア・116）の「吹雪を進む陣形の兵の行進 → チェレスタが雪のように答える → 白熊の峠で半分の速さ → 行進が戻る」流れを残し、短調で冷たくシリアスに
    【進行と感情】
      行軍 1〜8     i–♭VI–iv–V7…：軍の小太鼓と雪を踏む足音の行進、遠くで蒸気機関がゆっくり息をつく（2拍ごと）、北のフィドルが旋律
      雪 9〜16      チェレスタが旋律をなぞり（雪の粒）、フィドルは長い音で答える、蒸気オルガンが9度の冷たい和音
      白熊の峠 17〜20 ♭VI–iv–♭VI–V7：小太鼓が抜けて半分の速さ、フィドルが低く伸びやか、ごく小さな吹雪
      行軍 21〜24   行進が戻り、フィドルとチェレスタが一緒に。F#7 で頭へ
    【空間】足音と小太鼓は前で乾いて、フィドルは真ん中でピンポン・ディレイ、チェレスタは左右、オルガンは奥"""
    A = ['Bm9', 'Gmaj7', 'Em9', 'F#7', 'Bm9', 'Dmaj7', 'Em9', 'F#7']
    prog = A + A + ['Gmaj7', 'Em9', 'Gmaj7', 'F#7'] + A[:4]
    mel = C4S_MEL + [(80 + q, nn, l) for q, nn, l in C4S_MEL if q < 16]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 8 else 1 if b < 16 else 2 if b < 20 else 3
        if sec == 2:
            m.kick('kick', st, d_kick(0.8))
            for q in (0, 2): m.add('fx', st + q, p_snow_step(0.3), pan=0.0)
            m.add('lead', st, v_frost_fiddle(cf[1] if cf[1] > hz('A3') else cf[1] * 2, 3.8 * m.beat, 0.45), pan=0.0)
            if b == 16: m.add('fx', st, p_blizzard(15 * m.beat, 0.08), pan=0.0)   # ごく小さく
        else:
            for q in (0, 2): m.kick('kick', st + q, d_kick(0.8))
            for q in range(4): m.add('fx', st + q, p_snow_step(0.45), pan=(-0.1, 0.1)[q % 2])
            for q, v in ((1, 0.5), (3, 0.5), (3.5, 0.25), (3.75, 0.3)): m.add('fx', st + q, p_field_snare(v), pan=-0.1)
            for q in (0, 2): m.add('orgd', st + q + 0.5, p_piston(0.3), pan=(-0.5, 0.5)[q // 2])
            for i in range(8): m.add('orgd', st + i * 0.5, p_gear(0.18, i % 2 == 1), pan=(-0.3, 0.3)[i % 2])
        m.add('org2', st, v_steam_organ(chord(cn), 3.8 * m.beat, 0.4 if sec != 1 else 0.5), pan=0.0)
        if sec == 1:
            for k in (0, 2): m.add('lead', st + k * 1.0 + 1, v_frost_fiddle(cf[(1, 2)[k // 2]] * 2, 1.8 * m.beat, 0.4), pan=0.0)
        if b == 0:
            for q, nn, l in mel:
                if q < 32 or q >= 80: _c4_fiddle(m, q, nn, l, 0.6)
                if 32 <= q + 32 < 64 and q < 32: m.add('pluck', 32 + q, v_ice_celesta(hz(nn), 0.45), pan=(-0.2, 0.2)[int(q * 2) % 2])
                if q >= 80: m.add('pluck', q, v_ice_celesta(hz(nn), 0.3), pan=0.3)

    cfg = dict(padwave='saw', padcut=900, pad=0.0, leadwave='tri', lead=0.45, lead_dly=0.25, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], basswave='sq', bass=0.22, duck_bass=0.35,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.45, rev=(2.4, 4000), rev_level=1.5, dly_beats=0.75, org1=0.45, org2=0.45, orgd=1.0, pluck=0.55, fx=0.9, crash_bars=())
    cfg.update(p or {})
    m, x = image(100, 4, prog, [], cfg, extra)
    return m, _level_sections(m, x, [0, 8, 16, 20])


C4T_MEL = [(0, 'D5', 1), (1, 'G5', 1), (2, 'F5', 1), (3, 'D5', 2), (5, 'Bb4', 1), (6, 'C5', 1), (7, 'Eb5', 1), (8, 'G5', 1), (9, 'F#5', 2), (11, 'D5', 1),
           (12, 'Bb4', 1), (13, 'D5', 1), (14, 'G5', 1), (15, 'F5', 1.5), (16.5, 'Eb5', .5), (17, 'D5', 1), (18, 'Eb5', 1), (19, 'C5', 1), (20, 'A4', 1), (21, 'F#4', 2), (23, 'A4', 1)]   # 時計塔の踊り（トの短調・3拍子）


@song('bgm_battle_ch4')
def bgm_battle_ch4(p=None):
    """歯車の時計塔（4章の基本の曲・ステージ3〜5：蒸気の街の門・歯車の広場・工房通り）：トの短調・3拍子・144・48小節（60秒）。2026-11-12 新しい作り方で作り直した。
    前の曲（ニの長調・120）の「大・中・小の歯車が一つの仕掛けのように動く・チェレスタのオルゴールの旋律・フィドルが答える・時計塔の鐘」を残し、北の国の3拍子の踊り（エルフの血）にして短調で
    【進行と感情】
      仕掛け 1〜16   i–♭VI–iv–V7…：大きな歯車は1拍目、中の歯車は4分、小さな歯車は8分で噛み合い、チェレスタがオルゴールのように旋律、フィドルが長い音で答える
      踊り 17〜32    フィドルが旋律（北の国の装飾）、チェレスタは和音を1・2・3拍で回す、オルガンが2・3拍で和音を支える
      時計塔 33〜40  ♭VI–iv–♭VI–V7：歯車がゆっくりになり、チェレスタが低く鐘のように下りる、汽笛が遠く
      仕掛け 41〜48  チェレスタとフィドルが一緒に旋律、全部の歯車。D7 で頭へ
    【空間】歯車は左右に（大は真ん中・中は左・小は右）、チェレスタはピンポン・ディレイで左右、フィドルは真ん中、オルガンと汽笛は奥"""
    A = ['Gm9', 'Ebmaj7', 'Cm9', 'D7', 'Gm9', 'Bbmaj7', 'Cm9', 'D7']
    prog = A * 4 + ['Ebmaj7', 'Cm9', 'Ebmaj7', 'D7'] * 2 + A
    mel = []
    for base in (0, 24, 120): mel += [(base + q, nn, l) for q, nn, l in C4T_MEL]
    fid = [(48 + q, nn, l) for q, nn, l in C4T_MEL] + [(72 + q, nn, l) for q, nn, l in C4T_MEL] + [(120 + q, nn, l) for q, nn, l in C4T_MEL]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 16 else 1 if b < 32 else 2 if b < 40 else 3
        m.kick('kick', st, d_kick(0.75))
        m.add('orgd', st, p_clank(0.3), pan=0.0)   # 大きな歯車
        if sec != 2:
            for q in range(3): m.add('orgd', st + q, p_gear(0.3, True), pan=-0.35)   # 中の歯車
            for q in range(6): m.add('orgd', st + q * 0.5, p_gear(0.2), pan=0.35)   # 小さな歯車
            for q in (1, 2): m.add('org2', st + q, v_steam_organ(chord(cn), 0.6 * m.beat, 0.3), pan=0.0)
            if b % 2 == 1: m.add('orgd', st + 2.5, p_piston(0.3), pan=(-0.5, 0.5)[b // 2 % 2])
        else:
            m.add('orgd', st + 1.5, p_gear(0.3, True), pan=-0.35)
            m.add('org2', st, v_steam_organ(chord(cn), 2.9 * m.beat, 0.4), pan=0.0)
            for i, k in enumerate((3, 2, 1)): m.add('pluck', st + i, v_ice_celesta(sorted(chord(cn, 4))[k % len(chord(cn, 4))] / 2, 0.4, 2.0), pan=(-0.3, 0.0, 0.3)[i])
            if b in (32, 36): m.add('org2', st, v_steam_whistle(hz('D5'), 2.5 * m.beat, 0.3), pan=0.35)
        if sec == 1:
            t = sorted([f * 4 for f in cf][:3])
            for q in range(3): m.add('pluck', st + q, v_ice_celesta(t[q], 0.3), pan=(-0.4, 0.0, 0.4)[q])
        if sec == 0 and b % 2 == 0: m.add('lead', st, v_frost_fiddle(cf[1] * 2, 5.6 * m.beat, 0.4), pan=0.0)
        if b == 0:
            for q, nn, l in mel: m.add('pluck', q, v_ice_celesta(hz(nn), 0.5), pan=(-0.3, 0.3)[int(q) % 2])
            for q, nn, l in fid: _c4_fiddle(m, q, nn, l, 0.55)

    cfg = dict(padwave='saw', padcut=900, pad=0.0, leadwave='tri', lead=0.45, lead_dly=0.25, bass_pat=[(0, 0.9, 1)], basswave='sq', bass=0.22, duck_bass=0.35,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.6, 4000), rev_level=1.7, dly_beats=1.5, org1=0.45, org2=0.45, orgd=1.0, pluck=0.6, fx=0.8, crash_bars=())
    cfg.update(p or {})
    m, x = image(144, 3, prog, [], cfg, extra)
    return m, _level_sections(m, x, [0, 16, 32, 40], 3)


C4F_MEL = [(0, 'G4', 1.5), (1.5, 'C5', .5), (2, 'Eb5', 1), (3, 'D5', 1), (4, 'C5', 2), (6, 'Eb5', 1), (7, 'C5', 1), (8, 'Ab4', 1), (9, 'C5', 1), (10, 'F5', 2),
           (12, 'D5', 1.5), (13.5, 'B4', .5), (14, 'G4', 2), (16, 'Eb5', 1), (17, 'G5', 1), (18, 'F5', 1), (19, 'Eb5', 1), (20, 'D5', 1), (21, 'Bb4', 1), (22, 'G4', 2),
           (24, 'Ab4', 1), (25, 'C5', 1), (26, 'Eb5', 1), (27, 'F5', 1), (28, 'D5', 2), (30, 'B4', 1), (31, 'G4', 1)]   # 凍える工場（ハの短調）


@song('bgm_battle_ch4_rail')
def bgm_battle_ch4_rail(p=None):
    """凍える工場（4章ステージ6〜8：雪山の鉄道・凍える工場・機関庫）：ハの短調・132・4拍子・32小節（約58秒）。2026-11-12 新しい作り方で作り直した。
    前の曲（ホの明るいドリア・126）の「ベルトコンベアと機械が16分で回り、チェレスタの短い節がくり返し少しずつ変わる → 雪山の鉄道（機関車の拍子・汽笛・線路の継ぎ目）→ 工場に戻る」を残し、
    雪原（ロの短調・100の行進）と分けるため、主役を蒸気オルガンにして速く休みなく
    【進行と感情】
      工場 1〜8     i–♭VI–iv–V7…：歯車が16分・蒸気の息が左右で交互・鉄の機械、チェレスタの短い節がくり返し2小節ごとに1音ずつ変わる、オルガンの短い和音
      工場 9〜16    蒸気オルガンが旋律（フィドルが1オクターブ上で薄く重なる）
      鉄道 17〜24   ♭VI–♭III–iv–V7：蒸気の息が機関車の拍子（シュッ・シュッ・シュッ・シュッ）、線路の継ぎ目（タタン・タタン）、汽笛、フィドルが長い旋律
      工場 25〜32   全部が戻り、オルガンとフィドルが旋律。G7 で頭へ
    【空間】機械は前で乾いて左右に、チェレスタはピンポン・ディレイ、オルガンは真ん中でやや奥、汽笛は遠く"""
    A = ['Cm9', 'Abmaj7', 'Fm9', 'G7', 'Cm9', 'Ebmaj7', 'Fm9', 'G7']
    R = ['Abmaj7', 'Ebmaj7', 'Fm9', 'G7']
    prog = A + A + R + R + A
    org = [(32 + q, nn, l) for q, nn, l in C4F_MEL] + [(96 + q, nn, l) for q, nn, l in C4F_MEL]
    fid = [(64 + q * 2, nn, l * 2) for q, nn, l in C4F_MEL if q < 16]   # 鉄道：前半の旋律を倍の長さで、伸びやかに

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 8 else 1 if b < 16 else 2 if b < 24 else 3
        for q in (0, 2): m.kick('kick', st + q, d_kick(0.8))
        if sec == 2:   # 機関車
            for i in range(8): m.add('orgd', st + i * 0.5, p_piston(0.6 if i % 2 == 0 else 0.4), pan=(-0.5, 0.5)[i % 2])
            for q in (1, 1.25, 3, 3.25): m.add('orgd', st + q, p_clank(0.25), pan=0.2)   # 線路の継ぎ目
            if b in (16, 20): m.add('org2', st, v_steam_whistle(hz('C5'), 3 * m.beat, 0.35), pan=0.4)
        else:
            _c4_machine(m, st, 0.9)
            for q in (1, 3): m.add('fx', st + q, p_field_snare(0.3), pan=-0.1)
        # チェレスタの短い節（2小節ごとに1音ずつ変わる）
        t = sorted([f * 4 for f in cf][:4])
        pat = [(0, 2, 1, 3, 0, 2, 1, 2), (0, 2, 1, 3, 0, 3, 1, 2), (0, 3, 1, 3, 0, 3, 2, 1), (0, 2, 3, 1, 0, 2, 3, 2)][(b // 2) % 4]
        if sec != 2:
            for i in range(8): m.add('pluck', st + i * 0.5, v_ice_celesta(t[pat[i] % len(t)], 0.32 if i % 2 else 0.42), pan=(-0.35, 0.35)[i % 2])
            for q in (0, 1.5, 2.5): m.add('org2', st + q, v_steam_organ(chord(cn), 0.4 * m.beat, 0.3), pan=0.0)
        else: m.add('org2', st, v_steam_organ(chord(cn), 3.8 * m.beat, 0.35), pan=0.0)
        if b == 0:
            for q, nn, l in org:
                m.add('lead', q, v_steam_organ([hz(nn)], l * m.beat * 0.95, 0.75), pan=0.0)
                if q < 64: m.add('lead', q, v_frost_fiddle(hz(nn) * 2, l * m.beat * 0.95, 0.15), pan=0.2)
                else: _c4_fiddle(m, q, nn, l, 0.35, pan=0.2)
            for q, nn, l in fid: _c4_fiddle(m, q, nn, l, 0.9)

    cfg = dict(padwave='saw', padcut=900, pad=0.0, leadwave='tri', lead=0.33, lead_dly=0.22, bass_pat=[(0, 0.4, 1), (0.5, 0.4, 1), (1.5, 0.4, 1), (2, 0.4, 1), (2.5, 0.4, 1), (3.5, 0.4, 1)], basswave='sq', bass=0.22, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.4, rev=(2.4, 4000), rev_level=1.6, dly_beats=0.75, org1=0.45, org2=0.45, orgd=1.1, pluck=0.55, fx=0.8, crash_bars=())
    cfg.update(p or {})
    m, x = image(132, 4, prog, [], cfg, extra)
    return m, _level_sections(m, x, [0, 8, 16, 24])


C4L_MEL = [(0, 'C#5', .5), (0.5, 'E5', .5), (1, 'F#5', 1), (2, 'E5', .5), (2.5, 'C#5', .5), (3, 'A4', 1), (4, 'D5', 1.5), (5.5, 'C#5', .5), (6, 'A4', 2),
           (8, 'B4', .5), (8.5, 'D5', .5), (9, 'F#5', 1), (10, 'E5', 1), (11, 'D5', 1), (12, 'E#5', 2), (14, 'C#5', 2),
           (16, 'F#5', 1), (17, 'E5', .5), (17.5, 'D5', .5), (18, 'C#5', 1), (19, 'A4', 1), (20, 'C#5', 1), (21, 'E5', 1), (22, 'A4', 2),
           (24, 'D5', .5), (24.5, 'E5', .5), (25, 'F#5', 1), (26, 'B4', 1), (27, 'D5', 1), (28, 'C#5', 2), (30, 'G#4', 1), (31, 'E#4', 1)]   # ガラスの実験室（嬰ヘの短調）


@song('bgm_battle_ch4_lab')
def bgm_battle_ch4_lab(p=None):
    """ガラスの実験室（4章ステージ10〜12：研究所の外壁・実験棟・女王の研究塔）：嬰ヘの短調・112・4拍子・28小節（60秒）。2026-11-12 新しい作り方で作り直した。
    前の曲（ヘのリディア・120）の「チェレスタの繊細な仕掛けのような節・試験管の泡・歯車の刻み → チェレスタが高く → 雷の柱（チェレスタが電気のように走る・小太鼓がきびきび）→ フィドルとチェレスタが一緒に」を残し、
    短調で、研究に没頭する静かな張り詰めた空気に
    【進行と感情】
      細工 1〜8     i–♭VI–iv–V7…：チェレスタが16分の細かな分散和音（仕掛け）、試験管の泡、歯車は8分で小さく、フィドルが旋律を静かに
      細工 9〜16    チェレスタが旋律を（G5 まで）、フィドルが下で答える
      雷の柱 17〜22 ♭VI–iv–♭VI–V7–♭VI–V7：雷撃コイルの低い唸りが脈打ち、軍の小太鼓がきびきび、チェレスタの分散和音が倍の速さに
      二重奏 23〜28 フィドルとチェレスタが一緒に旋律。C#7 で頭へ
    【空間】チェレスタの細工は左右に細かく散り、泡は左右のあちこち、フィドルは真ん中でピンポン・ディレイ、コイルとオルガンは奥
    【新しい楽器】試験管の泡（p_bubble）・雷の柱の唸り（v_coil_hum。パチパチは鳴らさない）"""
    A = ['F#m9', 'Dmaj7', 'Bm9', 'C#7', 'F#m9', 'Amaj7', 'Bm9', 'C#7']
    prog = A + A + ['Dmaj7', 'Bm9', 'Dmaj7', 'C#7', 'Dmaj7', 'C#7'] + ['F#m9', 'Dmaj7', 'Bm9', 'C#7', 'Dmaj7', 'C#7']
    fid = [(q, nn, l) for q, nn, l in C4L_MEL] + [(88 + q, nn, l) for q, nn, l in C4L_MEL if q < 24]
    cel = [(32 + q, nn, l) for q, nn, l in C4L_MEL] + [(88 + q, nn, l) for q, nn, l in C4L_MEL if q < 24]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 8 else 1 if b < 16 else 2 if b < 22 else 3
        t = sorted([f * 4 for f in cf][:4])
        step = 0.25 if sec != 2 else 0.125
        for i in range(int(4 / step)):
            k = (0, 1, 2, 3, 2, 1)[i % 6]
            m.add('pluck', st + i * step, v_ice_celesta(t[k % len(t)], (0.22 if i % 4 == 0 else 0.14) * (1.0 if sec != 1 else 0.7), 0.6), pan=(-0.55, -0.2, 0.2, 0.55)[i % 4])
        for q in (0, 2.5): m.kick('kick', st + q, d_kick(0.7))
        for i in range(8): m.add('orgd', st + i * 0.5, p_gear(0.15, i % 2 == 1), pan=(-0.3, 0.3)[i % 2])
        for q in (0.75, 2.25, 3.5): m.add('fx', st + q + 0.1 * (b % 3), p_bubble(0.3), pan=float(rng.uniform(-0.7, 0.7)))
        if sec == 2:
            m.add('org2', st, v_coil_hum(cf[0], 3.8 * m.beat, 0.4), pan=0.0)
            for q, v in ((1, 0.45), (2.75, 0.3), (3, 0.45), (3.5, 0.25), (3.75, 0.3)): m.add('fx', st + q, p_field_snare(v), pan=-0.1)
        m.add('org2', st, v_steam_organ(chord(cn), 3.8 * m.beat, 0.3), pan=0.0)
        if b == 0:
            for q, nn, l in fid:
                if q < 32 or q >= 88: _c4_fiddle(m, q, nn, l, 0.5 if q < 32 else 0.55)
            for q, nn, l in cel:
                m.add('pluck', q, v_ice_celesta(hz(nn), 0.5), pan=0.15)
                if q < 64: m.add('lead', q, v_frost_fiddle(hz(nn) / 2, l * m.beat * 0.95, 0.3), pan=-0.15)   # フィドルが下で答える

    cfg = dict(padwave='saw', padcut=900, pad=0.0, leadwave='tri', lead=0.45, lead_dly=0.22, bass_pat=[(0, 1.8, 1), (2.5, 1.2, 1)], basswave='sq', bass=0.22, duck_bass=0.35,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.45, rev=(2.8, 4500), rev_level=1.8, dly_beats=0.75, org1=0.45, org2=0.45, orgd=1.6, pluck=0.6, fx=0.8, crash_bars=())
    cfg.update(p or {})
    m, x = image(112, 4, prog, [], cfg, extra)
    return m, _level_sections(m, x, [0, 8, 16, 22])


# ━━━━━━━━━━ 4章ステージ4（歯車の広場）のボス「砲兵隊長」＋砲兵の陣形の試作（2026-11-12）━━━━━━━━━━
# 大きな時計塔の広場。偵察機で印を付けたこちらへ、長銃の狙いの線が向く。前衛の盾の後ろから砲兵が撃つ
# この隊長だけの楽器：照準（v_lockon。ずれた2つの音が1つに重なっていく「狙いが定まる」音・G5 まで）・長銃（p_rifle。低い「ドン」と短い破裂）・偵察機（p_scout_drone。プロペラの唸りが横切る）・大砲（p_cannon。砲兵の陣形）
# ボスの決まり：1小節目から全部・緊張の刻み・相対的に高い楽器（北のフィドル）・5度ずつ巡る和音とナポリ・旋律は3つ（蒸気オルガン・ホルン・フィドル）・後半で1音上・一度きりの音は無し
# 道中の「歯車の時計塔」（トの短調・3拍子・144）と拍子・テンポ・調を変える
def v_lockon(f, dur, vel=1.0):
    """照準：ずれた2つの音（上下に半音の半分）が、だんだん1つに重なっていく（狙いが定まる）。最後に小さく脈打つ（G5 まで）"""
    while f > hz('G5'): f /= 2
    n = int((dur + 0.2) * SR); t = np.arange(n) / SR
    k = np.clip(t / dur, 0, 1)
    det = 2 ** (0.5 * (1 - k) ** 1.5 / 12)
    x = np.sin(2 * np.pi * np.cumsum(f * det) / SR) + np.sin(2 * np.pi * np.cumsum(f / det) / SR)
    x *= (0.4 + 0.6 * k) * (1 - 0.5 * (k > 0.8) * (np.sin(2 * np.pi * 12 * t) < 0)) * adsr(n, 0.2, 0.1, 1.0, 0.1, dur)
    return lowpass(x, 2200, 0.7) / 2 * vel


def p_rifle(vel=1.0):
    """長銃：低い「ドン」と短い破裂（高い所は丸める）、広場に少し響く"""
    n = int(0.5 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * np.cumsum(90 * (1 + 1.5 * np.exp(-t / 0.008))) / SR) * np.exp(-t / 0.09)
    x += bp(noise(n), 500, 2200) * np.exp(-t / 0.012) * 0.7
    return tame(lowpass(np.tanh(x * 1.6), 2600, 0.7), 6) * vel


def p_cannon(vel=1.0):
    """大砲：砲兵の陣形が撃つ、深く重い「ドーン」（長く低く残る）"""
    n = int(1.2 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * np.cumsum(44 * (1 + 1.2 * np.exp(-t / 0.02))) / SR) * np.exp(-t / 0.45)
    x += lowpass(noise(n), 500, 0.8) * np.exp(-t / 0.08) * 0.6
    return hp(np.tanh(x * 1.5), 28, 2) * vel


def p_scout_drone(dur, vel=1.0):
    """偵察機：プロペラの唸りが近づいて遠ざかる（低い唸り、高い所は削る）"""
    n = int(dur * SR); t = np.arange(n) / SR
    env = np.sin(np.pi * t / dur) ** 2
    f = 95 * (1 + 0.04 * (0.5 - t / dur))   # 近づくと少し高く、遠ざかると低く
    x = saw(f, n) * (0.55 + 0.45 * np.abs(np.sin(2 * np.pi * 23 * t)))
    x = bp(x, 150, 1100) * env
    return tame(x, 6) / (np.abs(x).max() + 1e-9) * vel


def _drone_pass(m, q, beats, v=1.0):
    """偵察機が左から右へ横切る（前半は左、後半は右）"""
    d = beats * m.beat
    m.add('fx', q, p_scout_drone(d, 0.35 * v), pan=-0.6); m.add('fx', q + beats * 0.35, p_scout_drone(d, 0.3 * v), pan=0.6)


def _volley(m, q, v=1.0, step=0.5):
    """一斉射撃：砲兵が左・真ん中・右と順に長銃を撃つ"""
    for i, pn in enumerate((-0.5, 0.0, 0.5)): m.add('fx', q + i * step, p_rifle((0.5, 0.55, 0.65)[i] * v), pan=pn)


def _c4b_layers(m, q, f, l, k=1.0):
    """隊長の旋律を3つで重ねる：蒸気オルガン（真ん中）・ホルン（1オクターブ下・奥）・北のフィドル（1オクターブ上・相対的に高い楽器）"""
    import make_bgm as OB
    d = l * m.beat * 0.95
    m.add('org1', q, v_steam_organ([f], d, 0.6 * k), pan=0.0)
    m.add('org2', q, OB.horns(f / 2, d, 0.3 * k), pan=-0.3)
    m.add('lead', q, v_frost_fiddle(f * 2, d, 0.32 * k), pan=0.25)


C4A_MEL = [(0, 'E4', .75), (.75, 'E4', .25), (1, 'A4', 1), (2, 'C5', 1), (3, 'B4', 1), (4, 'A4', 1.5), (5.5, 'F4', .5), (6, 'D4', 2),
           (8, 'G4', .75), (8.75, 'G4', .25), (9, 'B4', 1), (10, 'D5', 1), (11, 'F5', 1), (12, 'E5', 3), (15, 'C5', 1),
           (16, 'A4', .75), (16.75, 'A4', .25), (17, 'C5', 1), (18, 'F5', 1), (19, 'E5', 1), (20, 'D5', 1.5), (21.5, 'C5', .5), (22, 'B4', 2),
           (24, 'G#4', .75), (24.75, 'B4', .25), (25, 'E5', 1), (26, 'D5', 1), (27, 'B4', 1), (28, 'D5', 2), (30, 'F5', 1), (31, 'E5', 1)]   # 砲兵隊長の旋律（イの短調・付点の行進）


@song('sketch_ch4_artillery_a')
def sketch_ch4_artillery_a(p=None):
    """A 照準と一斉射撃：イの短調→ロの短調・150・4拍子・16小節（約26秒）。軍の小太鼓が倍の速さで刻む陣形の行進、歯車が16分。4小節ごとに照準（2つの音が1つに重なる）→ 次の小節で一斉射撃（左・真ん中・右）、
    8小節ごとに大砲。旋律は蒸気オルガン・ホルン・フィドルの3つ
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    P = list(P_AMIN)
    prog = P + [_tpc(c, 2) for c in P]
    mel = C4A_MEL + [(32 + q, _tpn(nn, 2), l) for q, nn, l in C4A_MEL]
    tens = (prog[0], prog[6], prog[8], prog[14])

    def extra(m, b, st, cf, cn):
        for q in (0, 2): m.kick('kick', st + q, d_kick(0.85))
        for i in range(16): m.add('fx', st + i * 0.25, p_field_snare(0.42 if i in (4, 12) else 0.2 if i % 2 == 0 else 0.12), pan=-0.1)
        for i in range(16): m.add('orgd', st + i * 0.25, p_gear(0.2 if i % 4 == 0 else 0.12, i % 2 == 1), pan=(-0.3, 0.3)[i % 2])
        _boss_ostinato(m, st, cf, 1.0, cn in tens)
        if b % 4 == 2: m.add('pluck', st, v_lockon(cf[0] * 4, 3.8 * m.beat, 0.4), pan=0.0)
        if b % 4 == 3: _volley(m, st, 1.0)
        if b % 8 == 7: m.add('fx', st + 3, p_cannon(0.6), pan=0.0)
        if b == 0:
            for q, nn, l in mel: _c4b_layers(m, q, hz(nn), l, 1.0 if q < 32 else 1.1)

    cfg = dict(padwave='saw', padcut=1000, pad=0.25, duck_pad=0.5, leadwave='tri', lead=0.45, lead_dly=0.22, bass_pat=[(0, 0.9, 1), (1, 0.4, 1), (2, 0.9, 1), (3, 0.4, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.4, rev=(2.4, 4000), rev_level=1.6, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.55, pluck=1.0, fx=0.7, crash_bars=())
    cfg.update(p or {})
    return image(150, 4, prog, [], cfg, extra)


@song('sketch_ch4_artillery_b')
def sketch_ch4_artillery_b(p=None):
    """B 偵察機の印：ニの短調→ホの短調・116・4拍子・16小節（約33秒）。重い半分の速さ。2小節ごとに偵察機が左から右へ横切り（印を付ける）、そのたびに照準が定まって長銃が1発。
    大砲が毎小節の頭、蒸気の息と鉄の機械が裏で。旋律は蒸気オルガン・ホルン・フィドルの3つ
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    P = [_tpc(c, 5) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _tp(C4A_MEL, 5 - 12)
    mel = m1 + [(32 + q, _tpn(nn, 2), l) for q, nn, l in m1]
    tens = (prog[0], prog[6], prog[8], prog[14])

    def extra(m, b, st, cf, cn):
        m.kick('kick', st, d_kick(0.9)); m.kick('kick', st + 2.5, d_kick(0.7))
        m.add('fx', st, p_cannon(0.5), pan=0.0)
        for q in (1, 3): m.add('fx', st + q, p_field_snare(0.4), pan=-0.1)
        for i, q in enumerate((0.5, 1.5, 2.5, 3.5)): m.add('orgd', st + q, p_piston(0.35), pan=(-0.6, 0.6)[i % 2])
        m.add('orgd', st + 2, p_clank(0.3), pan=0.15)
        _boss_ostinato(m, st, cf, 1.0, cn in tens)
        if b % 2 == 0: _drone_pass(m, st, 4, 1.0)
        else:
            m.add('pluck', st, v_lockon(cf[0] * 4, 2.8 * m.beat, 0.4), pan=0.0)
            m.add('fx', st + 3, p_rifle(0.7), pan=0.2)
        if b == 0:
            for q, nn, l in mel: _c4b_layers(m, q, hz(nn), l, 1.0 if q < 32 else 1.1)

    cfg = dict(padwave='saw', padcut=950, pad=0.28, duck_pad=0.5, leadwave='tri', lead=0.45, lead_dly=0.22, bass_pat=[(0, 2.3, 1), (2.5, 1.4, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.6, 4000), rev_level=1.7, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.55, pluck=1.0, fx=0.7, crash_bars=())
    cfg.update(p or {})
    return image(116, 4, prog, [], cfg, extra)


@song('sketch_ch4_artillery_c')
def sketch_ch4_artillery_c(p=None):
    """C 砲兵の陣形：ホの短調→嬰ヘの短調・5拍子（3＋2）・150・16小節（32秒）。前衛・中衛・後衛のように、1拍目に大砲（後衛）、4拍目に長銃（中衛）、小太鼓が3＋2で刻む（前衛）。
    時計じかけのような5拍子で、4小節ごとに照準。旋律は蒸気オルガン・ホルン・フィドルの3つ（4拍子の旋律の各小節の終わりを1拍伸ばす）
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    P = [_tpc(c, -5) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    def to5(mel):
        out = []
        for q, nn, l in mel:
            bar, w = int(q // 4), q % 4
            last = w + l >= 4 - 1e-6
            out.append((bar * 5 + w, nn, l + (1 if last else 0)))
        return out
    m1 = to5(_tp(C4A_MEL, -5))
    mel = m1 + [(40 + q, _tpn(nn, 2), l) for q, nn, l in m1]
    tens = (prog[0], prog[6], prog[8], prog[14])

    def extra(m, b, st, cf, cn):
        m.kick('kick', st, d_kick(0.9)); m.kick('kick', st + 3, d_kick(0.75))
        m.add('fx', st, p_cannon(0.5), pan=0.0)
        m.add('fx', st + 3, p_rifle(0.45), pan=(-0.4, 0.4)[b % 2])
        for i, q in enumerate((0, 0.5, 1, 1.5, 2, 2.5, 3, 3.5, 4, 4.5)): m.add('fx', st + q, p_field_snare(0.4 if q in (0, 3) else 0.15), pan=-0.1)
        for i in range(10): m.add('orgd', st + i * 0.5, p_gear(0.2 if i in (0, 6) else 0.12, i % 2 == 1), pan=(-0.3, 0.3)[i % 2])
        _boss_ostinato(m, st, cf, 1.0, cn in tens, n=20, step=0.25, acc=(0, 3, 6, 12, 15), nb=(11, 19))
        if b % 4 == 3: m.add('pluck', st, v_lockon(cf[0] * 4, 4.8 * m.beat, 0.4), pan=0.0)
        if b == 0:
            for q, nn, l in mel: _c4b_layers(m, q, hz(nn), l, 1.0 if q < 40 else 1.1)

    cfg = dict(padwave='saw', padcut=1000, pad=0.25, duck_pad=0.5, leadwave='tri', lead=0.45, lead_dly=0.22, bass_pat=[(0, 1.4, 1), (3, 0.9, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.4, rev=(2.4, 4000), rev_level=1.6, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.55, pluck=1.0, fx=0.7, crash_bars=())
    cfg.update(p or {})
    return image(150, 5, prog, [], cfg, extra)


@song('bgm_boss_ch4_s4')
def bgm_boss_ch4_s4(p=None):
    """照準と一斉射撃（4章ステージ4・歯車の広場のボス「砲兵隊長」＋砲兵の陣形）：イの短調→ロの短調・150・4拍子・36小節（約58秒）。試作A から仕上げた（2026-11-12）。
    【ボスの入り】1小節目から全部（倍の速さの軍の小太鼓・歯車の16分・低い大弦の緊張の刻み 3・3・2・照準）が鳴る。道中の「歯車の時計塔」（トの短調・3拍子・144）と拍子も調も違う。一度きりの音は入れない
    【進行と感情】
      構え 1〜4      i–i–♭II–V7：陣形の行進、照準が定まり（3小節目）、一斉射撃（4小節目）
      行進 5〜12     i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）：旋律は蒸気オルガン・ホルン・北のフィドル（1オクターブ上）の3つ。4小節ごとに照準 → 一斉射撃、8小節目に大砲
      偵察 13〜16    ♭VImaj7–iv7–♭VII–V7/v（ブレイク）：小太鼓が4分に減り、偵察機が左から右へ横切って印を付け、照準が長く定まっていく。フィドルが高く伸ばす。緊張の刻みは小さく続く
      行進 17〜24    1音上（ロの短調）。フィドルが8分で跳ねる刻みを足す
      頂 25〜32      ロの短調で、旋律を3つで強く、金管の和音、一斉射撃が2小節ごと
      砲撃 33〜36    ♭VI–iv–V7–（イの短調の）V7：大砲が毎小節、照準と一斉射撃が重なる。E7 で頭へ
    【空間】小太鼓と歯車は前で乾いて左右に、長銃は左・真ん中・右と横切る、偵察機は左から右へ、オルガンは真ん中、ホルンは奥、フィドルは右寄りでピンポン・ディレイ。キックでパッドが呼吸する
    【この隊長だけの楽器】照準・長銃・偵察機・大砲"""
    P = list(P_AMIN)
    P2 = [_tpc(c, 2) for c in P]
    prog = ['Am', 'Am', 'Bb', 'E7'] + P + ['Fmaj7', 'Dm7', 'G', 'F#7'] + P2 + P2[:7] + ['F#7'] + ['Gmaj7', 'Em7', 'F#7', 'E7']
    mel = [(16 + q, nn, l) for q, nn, l in C4A_MEL] + [(64 + q, _tpn(nn, 2), l) for q, nn, l in C4A_MEL] + [(96 + q, _tpn(nn, 2), l) for q, nn, l in C4A_MEL]
    held = [(48, 'A5', 4), (52, 'F5', 4), (56, 'D5', 4), (60, 'F#5', 4)]
    tens = ('Am', 'E7', 'Bm', 'F#7')

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2 if b < 16 else 3 if b < 24 else 4 if b < 32 else 5
        brk = sec == 2
        if brk:
            m.kick('kick', st, d_kick(0.8))
            for q in range(4): m.add('fx', st + q, p_field_snare(0.3 if q % 2 else 0.18), pan=-0.1)
            for i in range(8): m.add('orgd', st + i * 0.5, p_gear(0.14, i % 2 == 1), pan=(-0.3, 0.3)[i % 2])
            if b % 2 == 0: _drone_pass(m, st, 4, 1.0)
            if b == 13: m.add('pluck', st, v_lockon(cf[0] * 4, 7.8 * m.beat, 0.4), pan=0.0)
            if b == 15: _volley(m, st + 2, 1.0); _c3_roll(m, st, 2, 8, 0.5)
        else:
            for q in (0, 2): m.kick('kick', st + q, d_kick(0.85))
            for i in range(16): m.add('fx', st + i * 0.25, p_field_snare(0.42 if i in (4, 12) else 0.2 if i % 2 == 0 else 0.12), pan=-0.1)
            for i in range(16): m.add('orgd', st + i * 0.25, p_gear(0.2 if i % 4 == 0 else 0.12, i % 2 == 1), pan=(-0.3, 0.3)[i % 2])
            m.add('fx', st, OB.timpani(chord(cn, 2)[0], 0.25))
            if b % 4 == 2 or sec == 5: m.add('pluck', st, v_lockon(cf[0] * 4, 3.8 * m.beat, 0.4 if sec != 5 else 0.3), pan=0.0)
            if b % 4 == 3 or (sec == 4 and b % 2 == 1) or sec == 5: _volley(m, st + (0 if sec != 5 else 2), 1.0)
            if b % 8 == 7 or sec == 5: m.add('fx', st + (3 if sec != 5 else 0), p_cannon(0.6), pan=0.0)
        _boss_ostinato(m, st, cf, 0.6 if brk else 1.0, cn in tens)
        if sec >= 3 and not brk:   # フィドルが8分で跳ねる（相対的に高い楽器）
            t = sorted([f * 4 for f in cf][:4])
            for i in range(8): m.add('lead', st + i * 0.5, v_frost_fiddle(t[(0, 2, 1, 3, 2, 1, 3, 2)[i] % len(t)], 0.16 * m.beat, 0.18 if i % 2 else 0.24), pan=(-0.45, 0.45)[i % 2])
        if sec == 4 and b % 2 == 0: _brass_chord(m, st, chord(cn, 2), 7.6 * m.beat, 0.3)
        if sec == 5: m.add('org1', st, v_steam_organ(chord(cn), 3.8 * m.beat, 0.5), pan=0.0)
        if b == 0:
            for q, nn, l in mel: _c4b_layers(m, q, hz(nn), l, 1.0 if q < 64 else 1.1 if q < 96 else 1.2)
            for q, nn, l in held: m.add('lead', q, v_frost_fiddle(hz(nn), l * m.beat * 0.95, 0.4), pan=0.25)

    import make_bgm as OB
    cfg = dict(padwave='saw', padcut=1000, pad=0.25, duck_pad=0.5, leadwave='tri', lead=0.45, lead_dly=0.22, bass_pat=[(0, 0.9, 1), (1, 0.4, 1), (2, 0.9, 1), (3, 0.4, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.4, rev=(2.4, 4000), rev_level=1.6, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.55, pluck=1.0, fx=0.7, crash_bars=())
    cfg.update(p or {})
    m, x = image(150, 4, prog, [], cfg, extra)
    return m, _level_sections(m, x, [0, 4, 12, 16, 24, 32])


# ━━━━━━━━━━ 4章ステージ8（機関庫）のボス「機関長」（ドワーフ）＋機械工の厚い陣形の試作（2026-11-12）━━━━━━━━━━
# 機関車の並ぶ車庫。武器「大杭打ち機」（溜めの合図の後、守りの武器ごと貫き、杭から蒸気が噴き出して押し返す）、スキル「過熱炉」（速くなった後、4秒止まる＝攻め時）
# この機関長だけの楽器：圧力の高まり（v_pressure。圧が上がる「ヒュイーン」という音の高さの上がる唸り＝溜めの合図・G5 まで）・大杭打ち機（p_pile_hit。重い鉄の「ガン！」と短い蒸気）・機関車（p_loco_chuff。重い機関車の「シュッ・ポッ」）
# 機械工はドワーフなので、旋律の一つにドワーフの合唱（5声）を使う。相対的に高い楽器は北のフィドル。道中の「凍える工場」（ハの短調・132・4拍子）とテンポ・拍子・調を変える
def v_pressure(f0, dur, vel=1.0, down=False):
    """圧力の高まり：ボイラーの圧が上がる、音の高さが上がっていく唸り（down＝圧が抜けて下がる）。揺れがだんだん速く（G5 まで・柔らかく）"""
    n = int((dur + 0.15) * SR); t = np.arange(n) / SR
    k = np.clip(t / dur, 0, 1)
    if down: k = 1 - k
    f = f0 * 2 ** (2 * k ** 1.3)
    f = np.minimum(f, hz('G5'))
    trem = 1 - 0.3 * (np.sin(2 * np.pi * np.cumsum(3 + 14 * k) / SR) > 0)
    x = (np.sin(2 * np.pi * np.cumsum(f) / SR) + np.sin(2 * np.pi * np.cumsum(f * 1.5) / SR) * 0.3) * trem * (0.3 + 0.7 * k) * adsr(n, 0.05, 0.1, 1.0, 0.1, dur)
    return lowpass(x, 2300, 0.7) / 1.5 * vel


def p_pile_hit(vel=1.0):
    """大杭打ち機：重い鉄の杭が打ち込まれる「ガン！」（低い鉄の鳴り）と、杭から噴き出す短い蒸気（0.3秒で切る）"""
    n = int(0.9 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * np.cumsum(55 * (1 + 0.8 * np.exp(-t / 0.015))) / SR) * np.exp(-t / 0.3)
    x += sum(np.sin(2 * np.pi * f * t) * np.exp(-t / d) * a for f, d, a in ((150, 0.18, 0.5), (233, 0.1, 0.35), (371, 0.05, 0.2)))
    x += bp(noise(n), 300, 1500) * np.exp(-t / 0.1) * np.clip((0.3 - t) / 0.05, 0, 1) * 0.5
    return tame(lowpass(np.tanh(x * 1.4), 2200, 0.7), 6) * vel


def p_loco_chuff(vel=1.0, heavy=True):
    """機関車：大きな機関車のシリンダーの重い「シュッ」と低い「ポッ」（heavy=False で軽い2つ目の息）"""
    n = int(0.22 * SR); t = np.arange(n) / SR
    x = bp(noise(n), 200, 1100) * np.exp(-t / 0.05) * (0.9 if heavy else 0.6)
    x += np.sin(2 * np.pi * np.cumsum((70 if heavy else 95) * (1 + np.exp(-t / 0.01))) / SR) * np.exp(-t / 0.05) * 0.8
    x = tame(lowpass(x, 1800, 0.7), 6) * np.clip((0.22 - t) / 0.04, 0, 1)
    return x / (np.abs(x).max() + 1e-9) * vel


def _c4e_layers(m, q, f, l, tones, k=1.0):
    """機関長の旋律を3つで重ねる：蒸気オルガン（真ん中）・ドワーフの合唱（機械工たち・5声・奥）・北のフィドル（1オクターブ上・相対的に高い楽器）"""
    d = l * m.beat * 0.95
    m.add('org1', q, v_steam_organ([f], d, 0.55 * k), pan=0.0)
    harm_dwarf5(m, 'org2', q, f, tones, d, 0.55 * k, 'o')
    m.add('lead', q, v_frost_fiddle(f * 2, d, 0.3 * k), pan=0.25)


C4E_MEL = [(0, 'A3', 1), (1, 'C4', .5), (1.5, 'E4', .5), (2, 'A4', 1.5), (3.5, 'G4', .5), (4, 'F4', 1), (5, 'E4', 1), (6, 'D4', 2),
           (8, 'B3', 1), (9, 'D4', 1), (10, 'G4', 1), (11, 'F4', 1), (12, 'E4', 2), (14, 'G4', 1), (15, 'C5', 1),
           (16, 'A4', 1.5), (17.5, 'G4', .5), (18, 'F4', 1), (19, 'C4', 1), (20, 'D4', 1), (21, 'F4', 1), (22, 'A4', 1), (23, 'B4', 1),
           (24, 'G#4', 1.5), (25.5, 'B4', .5), (26, 'E4', 2), (28, 'F4', 1), (29, 'D4', 1), (30, 'Bb3', 1), (31, 'E4', 1)]   # 機関長の旋律（イの短調・重く低く）


@song('sketch_ch4_engineer_a')
def sketch_ch4_engineer_a(p=None):
    """A 大杭打ち機：トの短調→イの短調・104・4拍子・16小節（約37秒）。重い機関車の「シュッ・ポッ」が8分で、2小節で1つの型：1小節目に圧力が高まり（溜めの合図）、2小節目の頭で大杭打ち機の「ガン！」と蒸気。
    機械工の「ヘイ！」がそれに応える。旋律は蒸気オルガン・ドワーフの合唱・フィドルの3つ
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    P = [_tpc(c, -2) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _tp(C4E_MEL, -2)
    mel = m1 + [(32 + q, _tpn(nn, 2), l) for q, nn, l in m1]
    tens = (prog[0], prog[6], prog[8], prog[14])

    def extra(m, b, st, cf, cn):
        m.kick('kick', st, d_kick(0.9)); m.kick('kick', st + 2.5, d_kick(0.7))
        for i in range(8): m.add('orgd', st + i * 0.5, p_loco_chuff(0.45 if i % 2 == 0 else 0.3, i % 2 == 0), pan=(-0.25, 0.25)[i % 2])
        for q in (1, 3): m.add('fx', st + q, p_field_snare(0.35), pan=-0.1)
        _boss_ostinato(m, st, cf, 1.0, cn in tens)
        if b % 2 == 0: m.add('pluck', st, v_pressure(cf[0] * 2, 3.9 * m.beat, 0.35), pan=0.0)
        else:
            m.add('fx', st, p_pile_hit(0.8), pan=0.0)
            harm_dwarf5(m, 'org2', st + 0.5, chord(cn)[0], chord(cn), 0.4 * m.beat, 0.55, 'e', True)
        if b == 0:
            for q, nn, l in mel: _c4e_layers(m, q, hz(nn), l, chord(prog[int(q // 4)]), 1.0 if q < 32 else 1.1)

    cfg = dict(padwave='saw', padcut=950, pad=0.28, duck_pad=0.5, leadwave='tri', lead=0.45, lead_dly=0.22, bass_pat=[(0, 2.3, 1), (2.5, 1.4, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.6, 4000), rev_level=1.7, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.6, pluck=0.9, fx=0.7, crash_bars=())
    cfg.update(p or {})
    return image(104, 4, prog, [], cfg, extra)


@song('sketch_ch4_engineer_b')
def sketch_ch4_engineer_b(p=None):
    """B 過熱炉：ニの短調→ホの短調・120・4拍子・16小節（32秒）。8小節で1つの型：4小節ふつうに走る → 2小節で過熱（機関車の息と歯車が倍の細かさ、圧力が高まる）→
    2小節（ちょうど4秒）止まる間（太鼓と刻みが止まり、圧が抜けていく音と、時を数える歯車の刻みとオルガンだけ＝攻め時）。旋律は蒸気オルガン・ドワーフの合唱・フィドルの3つ
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    P = [_tpc(c, 5) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _tp(C4E_MEL, 5 - 12)
    mel = [(q, nn, l) for q, nn, l in m1 if q < 24] + [(32 + q, _tpn(nn, 2), l) for q, nn, l in m1 if q < 24]
    tens = (prog[0], prog[6], prog[8], prog[14])

    def extra(m, b, st, cf, cn):
        ph = b % 8
        if ph < 6:
            hot = ph >= 4
            for q in (0, 2): m.kick('kick', st + q, d_kick(0.85))
            step = 0.25 if hot else 0.5
            for i in range(int(4 / step)): m.add('orgd', st + i * step, p_loco_chuff((0.4 if i % 2 == 0 else 0.28) * (1.1 if hot else 1.0), i % 2 == 0), pan=(-0.25, 0.25)[i % 2])
            for i in range(16 if not hot else 32): m.add('orgd', st + i * (0.25 if not hot else 0.125), p_gear(0.14, i % 2 == 1), pan=(-0.3, 0.3)[i % 2])
            for q in (1, 3): m.add('fx', st + q, p_field_snare(0.35), pan=-0.1)
            _boss_ostinato(m, st, cf, 1.0, cn in tens)
            if ph == 4: m.add('pluck', st, v_pressure(cf[0] * 2, 7.8 * m.beat, 0.35), pan=0.0)
            if ph == 5: m.add('fx', st + 3.5, p_pile_hit(0.6), pan=0.0)
        else:   # 止まる間（4秒）
            if ph == 6: m.add('pluck', st, v_pressure(cf[0] * 2, 7.6 * m.beat, 0.3, down=True), pan=0.0)
            for q in range(4): m.add('orgd', st + q, p_gear(0.25, q % 2 == 1), pan=(-0.3, 0.3)[q % 2])
            m.add('org1', st, v_steam_organ(chord(cn), 3.8 * m.beat, 0.4), pan=0.0)
            m.add('lead', st, v_frost_fiddle(cf[2] * 2, 3.8 * m.beat, 0.3), pan=0.25)
        if b == 0:
            for q, nn, l in mel: _c4e_layers(m, q, hz(nn), l, chord(prog[int(q // 4)]), 1.0 if q < 32 else 1.1)

    cfg = dict(padwave='saw', padcut=1000, pad=0.28, duck_pad=0.5, leadwave='tri', lead=0.45, lead_dly=0.22, bass_pat=[(0, 0.9, 1), (1, 0.4, 1), (2, 0.9, 1), (3, 0.4, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.6, 4000), rev_level=1.7, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.6, pluck=0.9, fx=0.7, crash_bars=())
    cfg.update(p or {})
    return image(120, 4, prog, [], cfg, extra)


@song('sketch_ch4_engineer_c')
def sketch_ch4_engineer_c(p=None):
    """C 機関車の突進：ロの短調→嬰ハの短調・12/8（8分＝276、付点4分＝92）・16小節（約42秒）。機関車が駆ける「ガタン・ゴトン」の3連の弾み（線路の継ぎ目と重い息）、
    2小節ごとに圧力が高まり、大杭打ち機。機械工の厚い陣形が「ヘイ！」。旋律は蒸気オルガン・ドワーフの合唱・フィドルの3つ（付点4分が1拍）
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    P = [_tpc(c, 2) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _to128(_tp(C4E_MEL, 2))
    mel = m1 + [(96 + q, _tpn(nn, 2), l) for q, nn, l in m1]
    tens = (prog[0], prog[6], prog[8], prog[14])

    def extra(m, b, st, cf, cn):
        for q in (0, 6): m.kick('kick', st + q, d_kick(0.9))
        for q in range(12): m.add('orgd', st + q, p_loco_chuff(0.45 if q % 3 == 0 else 0.25, q % 3 == 0), pan=(-0.25, 0.25)[(q // 3) % 2]) if q % 3 != 1 else None
        for q in (2, 5, 8, 11): m.add('orgd', st + q, p_clank(0.22), pan=0.2)   # 線路の継ぎ目
        for q in (3, 9): m.add('fx', st + q, p_field_snare(0.35), pan=-0.1)
        _boss_ostinato(m, st, cf, 1.0, cn in tens, n=12, step=1, acc=(0, 3, 6, 8, 10), nb=(11,))
        if b % 2 == 0: m.add('pluck', st + 3, v_pressure(cf[0] * 2, 8.5 * m.beat, 0.35), pan=0.0)
        else:
            m.add('fx', st, p_pile_hit(0.8), pan=0.0)
            harm_dwarf5(m, 'org2', st + 1, chord(cn)[0], chord(cn), 1.0 * m.beat, 0.55, 'e', True)
        if b == 0:
            for q, nn, l in mel: _c4e_layers(m, q, hz(nn), l, chord(prog[int(q // 12)]), 1.0 if q < 96 else 1.1)

    cfg = dict(padwave='saw', padcut=1000, pad=0.28, duck_pad=0.5, leadwave='tri', lead=0.45, lead_dly=0.22, bass_pat=[(0, 2.8, 1), (3, 2.8, 1), (6, 2.8, 1), (9, 2.8, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.2, 4000), rev_level=1.4, dly_beats=3, org1=0.45, org2=0.45, orgd=0.6, pluck=0.9, fx=0.7, crash_bars=())
    cfg.update(p or {})
    return image(276, 12, prog, [], cfg, extra)


@song('bgm_boss_ch4_s8')
def bgm_boss_ch4_s8(p=None):
    """過熱炉（4章ステージ8・機関庫のボス「機関長」（ドワーフ）＋機械工の厚い陣形）：ニの短調→ホの短調・120・4拍子・32小節（64秒）。試作B から仕上げた（2026-11-12）。
    スキル「過熱炉」（速くなった後、4秒止まる＝攻め時）を曲の型にした：8小節で1回り＝4小節ふつうに走る → 2小節で過熱（機関車の息と歯車が倍の細かさ、圧力が高まり、大杭打ち機）→
    2小節（ちょうど4秒）止まる間（太鼓と刻みが止まり、圧が抜けていく音と、4秒を数える歯車と、オルガンとフィドルだけ）
    【ボスの入り】1小節目から全部（重い機関車の息・歯車・軍の小太鼓・低い大弦の緊張の刻み 3・3・2・旋律）が鳴る。道中の「凍える工場」（ハの短調・132）とテンポも調も違う。一度きりの音は入れない
    【進行と感情】（どの回りも i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7 で走り、V7–♭II で止まる。5度ずつ巡る和音とナポリ）
      1回り目 1〜8    ニの短調。旋律は蒸気オルガン・ドワーフの合唱（機械工たち）・フィドル（1オクターブ上）の3つ
      2回り目 9〜16   フィドルが8分で跳ねる刻み（相対的に高い楽器）、機械工の「ヘイ！」が2小節ごと
      3回り目 17〜24  1音上（ホの短調）。過熱がもっと細かく（16分の3連の歯車）
      4回り目 25〜32  ホの短調の頂：金管の和音、合唱が強く、止まる間の最後は A7（ニの短調の V）で頭へ
    【空間】機関車の息は左右に少し、歯車は前で左右に、圧力の唸りは真ん中、合唱は奥、オルガンは真ん中でやや奥、フィドルは右寄りでピンポン・ディレイ。止まる間は響きだけが残る。キックでパッドが呼吸する
    【この機関長だけの楽器】圧力の高まり・大杭打ち機・機関車"""
    P = [_tpc(c, 5) for c in P_AMIN]
    P2 = [_tpc(c, 2) for c in P]
    prog = P + P + P2 + P2[:7] + ['A7']
    m1 = _tp(C4E_MEL, 5 - 12)
    run = [r for r in m1 if r[0] < 24]
    mel = [(0 + q, nn, l) for q, nn, l in run] + [(32 + q, nn, l) for q, nn, l in run] + [(64 + q, _tpn(nn, 2), l) for q, nn, l in run] + [(96 + q, _tpn(nn, 2), l) for q, nn, l in run]
    tens = (P[0], P[6], P2[0], P2[6], 'A7')

    def extra(m, b, st, cf, cn):
        cyc, ph = b // 8, b % 8
        k = (1.0, 1.05, 1.1, 1.2)[cyc]
        if ph < 6:
            hot = ph >= 4
            for q in (0, 2): m.kick('kick', st + q, d_kick(0.85))
            if hot: m.kick('kick', st + 3.5, d_kick(0.6))
            step = 0.25 if hot else 0.5
            for i in range(int(4 / step)): m.add('orgd', st + i * step, p_loco_chuff((0.4 if i % 2 == 0 else 0.28) * (1.1 if hot else 1.0), i % 2 == 0), pan=(-0.25, 0.25)[i % 2])
            gs = 0.25 if not hot else (0.125 if cyc < 2 else 1 / 6)
            for i in range(int(round(4 / gs))): m.add('orgd', st + i * gs, p_gear(0.14, i % 2 == 1), pan=(-0.2, 0.2)[i % 2])
            for q in (1, 3): m.add('fx', st + q, p_field_snare(0.35), pan=-0.1)
            if hot:
                for q in (2.5, 3.25, 3.5, 3.75): m.add('fx', st + q, p_field_snare(0.22), pan=-0.1)
            m.add('fx', st, OB.timpani(chord(cn, 2)[0], 0.25))
            _boss_ostinato(m, st, cf, 1.0, cn in tens)
            if ph == 4: m.add('pluck', st, v_pressure(cf[0] * 2, 7.8 * m.beat, 0.35), pan=0.0)
            if ph == 5: m.add('fx', st + 3.5, p_pile_hit(0.65), pan=0.0)
            if cyc in (1, 3):
                t = sorted([f * 4 for f in cf][:4])
                for i in range(8): m.add('lead', st + i * 0.5, v_frost_fiddle(t[(0, 2, 1, 3, 2, 1, 3, 2)[i] % len(t)], 0.16 * m.beat, 0.18 if i % 2 else 0.24), pan=(-0.2, 0.2)[i % 2])
                if ph % 2 == 1: harm_dwarf5(m, 'org2', st + 3, chord(cn)[0], chord(cn), 0.4 * m.beat, 0.5, 'e', True)
            if cyc == 3 and ph % 2 == 0: _brass_chord(m, st, chord(cn, 2), 7.6 * m.beat, 0.3)
        else:   # 止まる間（4秒）
            if ph == 6: m.add('pluck', st, v_pressure(cf[0] * 2, 7.6 * m.beat, 0.3, down=True), pan=0.0)
            for q in range(4): m.add('orgd', st + q, p_gear(0.28, q % 2 == 1), pan=(-0.3, 0.3)[q % 2])   # 4秒を数える
            m.add('org1', st, v_steam_organ(chord(cn), 3.8 * m.beat, 0.45), pan=0.0)
            m.add('lead', st, v_frost_fiddle(cf[2] * 2 if cf[2] * 2 <= hz('G5') else cf[2], 3.8 * m.beat, 0.35), pan=0.25)
            _boss_ostinato(m, st, cf, 0.35, False, n=4, step=1.0, acc=(0,), nb=())   # 刻みは4分に落ちて、かすかに
        if b == 0:
            for q, nn, l in mel: _c4e_layers(m, q, hz(nn), l, chord(prog[int(q // 4)]), (1.0, 1.05, 1.1, 1.2)[int(q // 32)])

    import make_bgm as OB
    cfg = dict(padwave='saw', padcut=1000, pad=0.28, duck_pad=0.5, leadwave='tri', lead=0.45, lead_dly=0.16, bass_pat=[(0, 0.9, 1), (1, 0.4, 1), (2, 0.9, 1), (3, 0.4, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.4, 4000), rev_level=1.5, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.6, pluck=0.9, fx=0.7, crash_bars=())
    cfg.update(p or {})
    m, x = image(120, 4, prog, [], cfg, extra)
    return m, _level_sections(m, x, [0, 8, 16, 24])


# ━━━━━━━━━━ 4章ステージ12（女王の研究塔）のボス「科学の女王」と「エルフの王子」の試作（2026-11-12）━━━━━━━━━━
# 塔の頂上の大きな実験装置。4章の最後のボス。2人で戦う：王子が前衛で斬り込み、女王が後ろから撃つ（4章の陣形と同じ形）
# 科学の女王（魔法の使えないエルフの科学者）：武器「大放電」（連鎖する雷が最後に戻ってもう一度当たる）、スキル「大実験」（10秒、全員の攻撃の属性が入れ替わる）
# エルフの王子（2章のボスが、化学の武器を手に戻ってくる）：武器「調合の双剣」（右は赤い薬、左は青い薬。両方付くと反応して爆発）、スキル「写し身の突撃」
# 女王だけの楽器：テルミン（v_theremin。手をかざして鳴らす電気の楽器。魔法ではなく科学で鳴る、冷たく揺れる声のような音・G5 まで）・大放電（v_discharge。音の高さのある電気の「ビュン」が、最後に戻ってくる）
# 王子だけの楽器：調合の双剣（p_twin_blade。赤の刃は低く、青の刃は高く）・薬の反応（p_reaction。ポンとはじけて低く爆ぜる）。2章の王子の旋律と、幻の弦（写し）・王家の喇叭が戻ってくる
# 道中の「ガラスの実験室」（嬰ヘの短調・112・4拍子）とテンポ・拍子・調を変える。1小節目から全部、一度きりの音は無し。吹雪の音は使わない
def v_theremin(f, dur, vel=1.0, f_from=None):
    """テルミン：音の間をなめらかに滑り（f_from から）、遅れて深く揺れる、冷たい電気の声（G5 まで）"""
    while f > hz('G5'): f /= 2
    n = int((dur + 0.3) * SR); t = np.arange(n) / SR
    g = np.full(n, f)
    if f_from:
        while f_from > hz('G5'): f_from /= 2
        k = np.clip(t / 0.09, 0, 1); g = f_from * (f / f_from) ** k
    vib = 1 + 0.011 * np.sin(2 * np.pi * 6.2 * t) * np.clip((t - 0.15) / 0.3, 0, 1)
    ph = 2 * np.pi * np.cumsum(g * vib) / SR
    x = np.sin(ph) + np.sin(2 * ph) * 0.18 + np.sin(3 * ph) * 0.05
    return lowpass(x * adsr(n, 0.07, 0.2, 0.9, 0.25, dur), 2400, 0.7) * vel


def v_discharge(f, vel=1.0):
    """大放電：音の高さのある電気の「ビュン」。高い所から鋭く落ち、細かく震えて消える（パチパチは鳴らさない）"""
    n = int(0.4 * SR); t = np.arange(n) / SR
    while f > hz('E5'): f /= 2
    g = f * (1 + 1.5 * np.exp(-t / 0.04))
    x = np.sin(2 * np.pi * np.cumsum(g) / SR + 3 * np.exp(-t / 0.05) * np.sin(2 * np.pi * np.cumsum(g * 1.41) / SR))
    x *= np.exp(-t / 0.12) * (0.7 + 0.3 * np.sin(2 * np.pi * 40 * t))
    return lowpass(x, 2300, 0.7) * vel


def _discharge(m, q, f, v=1.0, back=0.75):
    """大放電の連鎖：左から放たれ、最後に右から戻ってもう一度（小さく）"""
    m.add('fx', q, v_discharge(f, 0.45 * v), pan=-0.5); m.add('fx', q + back, v_discharge(f * 0.75, 0.3 * v), pan=0.5)


def p_twin_blade(vel=1.0, red=True):
    """調合の双剣：刃が空を切る短い「シュッ」と、薬をまとった刃の鳴り（赤＝低い、青＝高い。金属は低く柔らかく）"""
    n = int(0.3 * SR); t = np.arange(n) / SR
    f = 330 if red else 494
    x = bp(noise(n), 500, 1800) * np.exp(-t / 0.02) * 0.5 + np.sin(2 * np.pi * f * t) * np.exp(-t / 0.09) * 0.6 + np.sin(2 * np.pi * f * 2.4 * t) * np.exp(-t / 0.03) * 0.12
    return tame(lowpass(x, 2200, 0.7), 6) * vel


def p_reaction(vel=1.0):
    """薬の反応：赤と青が混ざって「ポン」とはじけ、低く爆ぜる"""
    n = int(0.6 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * np.cumsum(600 * np.exp(-t / 0.03) + 80) / SR) * np.exp(-t / 0.08) * 0.6
    x += np.sin(2 * np.pi * np.cumsum(50 * (1 + np.exp(-t / 0.02))) / SR) * np.exp(-t / 0.25) * 0.8 + lowpass(noise(n), 700, 0.8) * np.exp(-t / 0.05) * 0.4
    return tame(lowpass(np.tanh(x * 1.3), 2200, 0.7), 6) * vel


def _blades(m, st, pos_red, pos_blue, pos_react=None, v=1.0):
    """王子の調合の双剣：赤（右の剣・右）と青（左の剣・左）、両方の後に反応"""
    for q in pos_red: m.add('fx', st + q, p_twin_blade(0.45 * v, True), pan=0.45)
    for q in pos_blue: m.add('fx', st + q, p_twin_blade(0.4 * v, False), pan=-0.45)
    if pos_react is not None: m.add('fx', st + pos_react, p_reaction(0.55 * v), pan=0.0)


def _theremin_line(m, mel, vel=0.55, track='lead', pan=-0.15, shift=1.0):
    """テルミンで旋律を弾く（前の音から滑る）"""
    prev = None
    for q, nn, l in mel:
        f = hz(nn) * shift
        m.add(track, q, v_theremin(f, l * m.beat * 0.97, vel, prev if prev and abs(np.log2(f / prev)) < 0.6 else None), pan=pan)
        prev = f


C4Q_MEL = [(0, 'E5', 1.5), (1.5, 'C5', .5), (2, 'A4', 1), (3, 'B4', 1), (4, 'C5', 1), (5, 'D5', 1), (6, 'F5', 2), (8, 'D5', 1.5), (9.5, 'B4', .5), (10, 'G4', 1), (11, 'F5', 1),
           (12, 'E5', 3), (15, 'G5', 1), (16, 'F5', 1.5), (17.5, 'E5', .5), (18, 'C5', 1), (19, 'A4', 1), (20, 'B4', 1), (21, 'D5', 1), (22, 'F5', 2),
           (24, 'E5', 1), (25, 'D5', .5), (25.5, 'B4', .5), (26, 'G#4', 2), (28, 'F4', 1), (29, 'Bb4', 1), (30, 'D5', 1), (31, 'E5', 1)]   # 科学の女王の旋律（イの短調。テルミンで滑らかに）


@song('sketch_ch4_queen_a')
def sketch_ch4_queen_a(p=None):
    """A 共闘の陣形：ロの短調→嬰ハの短調・138・4拍子・16小節（約28秒）。2小節ずつ、女王のテルミン（奥・左寄り）と、王子の旋律（2章の旋律が戻る。王家の喇叭と幻の弦・前・右寄り）が呼び交わす。
    王子の調合の双剣が赤・青と打ち、2小節ごとに反応。女王の大放電が4小節ごとに左から放たれ右から戻る。旋律の下で蒸気オルガンとホルン
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    import make_bgm as OB
    P = [_tpc(c, 2) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    q1 = _tp(C4Q_MEL, 2); p1 = _tp(C2P_MEL, 2 - 12)
    queen = [r for r in q1 if (r[0] // 8) % 2 == 0]; prince = [r for r in p1 if (r[0] // 8) % 2 == 1]
    queen = queen + [(32 + q, _tpn(nn, 2), l) for q, nn, l in queen]; prince = prince + [(32 + q, _tpn(nn, 2), l) for q, nn, l in prince]
    tens = (prog[0], prog[6], prog[8], prog[14])

    def extra(m, b, st, cf, cn):
        for q in (0, 1.5, 2.5): m.kick('kick', st + q, d_kick(0.85 if q == 0 else 0.7))
        for q in (1, 3): m.add('fx', st + q, p_field_snare(0.35), pan=-0.1)
        for i in range(16): m.add('orgd', st + i * 0.25, p_gear(0.16 if i % 4 == 0 else 0.1, i % 2 == 1), pan=(-0.25, 0.25)[i % 2])
        _boss_ostinato(m, st, cf, 1.0, cn in tens)
        _blades(m, st, (0.5, 2.5), (1.5, 3.25) if b % 2 == 0 else (1.5,), 3.75 if b % 2 == 1 else None)
        if b % 4 == 2: _discharge(m, st + 2, cf[0] * 4)
        m.add('org1', st, v_steam_organ(chord(cn), 3.8 * m.beat, 0.3), pan=0.0)
        if b == 0:
            _theremin_line(m, queen, 0.55)
            for q, nn, l in queen: m.add('org2', q, OB.horns(hz(nn) / 2, l * m.beat * 0.95, 0.25), pan=-0.3)
            for q, nn, l in prince:
                m.add('org2', q, v_royal_trumpet(hz(nn), l * m.beat * 0.95, 0.75), pan=0.3)
                _phantom_canon(m, q, hz(nn), l, 3, 0.0, 0.8)

    cfg = dict(padwave='saw', padcut=1000, pad=0.25, duck_pad=0.5, leadwave='tri', lead=0.4, lead_dly=0.2, bass_pat=[(0, 0.6, 1), (0.75, 0.6, 1), (1.5, 0.9, 1), (2.5, 0.9, 1), (3.25, 0.6, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.6, 4500), rev_level=1.6, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.55, pluck=0.6, fx=0.7, crash_bars=())
    cfg.update(p or {})
    return image(138, 4, prog, [], cfg, extra)


@song('sketch_ch4_queen_b')
def sketch_ch4_queen_b(p=None):
    """B 大実験：ホの短調→嬰ヘの短調・12/8（8分＝264、付点4分＝88）・16小節（約44秒）。女王のテルミンが冷たく揺れる旋律を（付点4分が1拍）。
    4小節ごとに「大実験」で全部の役が入れ替わる（属性が入れ替わる）：テルミンは1オクターブ下へ、フィドルが高く旋律を取り、太鼓は表と裏が入れ替わり、緊張の刻みは上下が逆に。
    大放電が2小節ごと、王子の双剣が付点の拍で赤・青と打つ
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    import make_bgm as OB
    P = [_tpc(c, -5) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _to128(_tp(C4Q_MEL, -5))
    mel = m1 + [(96 + q, _tpn(nn, 2), l) for q, nn, l in m1]
    tens = (prog[0], prog[6], prog[8], prog[14])

    def extra(m, b, st, cf, cn):
        swap = (b // 4) % 2 == 1
        main, off = ((0, 6), (3, 9)) if not swap else ((3, 9), (0, 6))
        for q in main: m.kick('kick', st + q, d_kick(0.85))
        for q in off: m.add('fx', st + q, p_field_snare(0.35), pan=-0.1)
        for q in range(12): m.add('orgd', st + q, p_gear(0.16 if q % 3 == 0 else 0.1, q % 2 == 1), pan=(-0.25, 0.25)[q % 2])
        r = cf[0]
        _boss_ostinato(m, st, cf if not swap else [c * 2 for c in cf], 0.9, cn in tens, n=12, step=1, acc=(0, 3, 6, 8, 10) if not swap else (1, 4, 7, 9, 11), nb=(11,) if not swap else (5,))
        _blades(m, st, (0, 6), (3, 9), 10.5 if b % 2 == 1 else None, 0.9)
        if b % 2 == 0: _discharge(m, st + 6, cf[0] * 4, 1.0, 1.5)
        m.add('org1', st, v_steam_organ(chord(cn), 11.6 * m.beat, 0.3), pan=0.0)
        if b == 0:
            for q, nn, l in mel:
                sw = (int(q // 12) // 4) % 2 == 1
                _theremin_line(m, [(q, nn, l)], 0.55, shift=0.5 if sw else 1.0)
                if sw: m.add('pluck', q, v_frost_fiddle(hz(nn) * 2 if hz(nn) * 2 <= hz('G5') else hz(nn), l * m.beat * 0.95, 0.4), pan=0.25)
                m.add('org2', q, OB.horns(hz(nn) / 2, l * m.beat * 0.95, 0.22), pan=-0.3)

    cfg = dict(padwave='saw', padcut=1000, pad=0.25, duck_pad=0.5, leadwave='tri', lead=0.35, lead_dly=0.2, bass_pat=[(0, 2.8, 1), (3, 2.8, 1), (6, 2.8, 1), (9, 2.8, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.6, 4500), rev_level=1.6, dly_beats=3, org1=0.45, org2=0.45, orgd=0.55, pluck=0.6, fx=0.7, crash_bars=())
    cfg.update(p or {})
    return image(264, 12, prog, [], cfg, extra)


@song('sketch_ch4_queen_c')
def sketch_ch4_queen_c(p=None):
    """C 写し身の突撃：トの短調→イの短調・152・4拍子・16小節（約25秒）。王子の旋律（2章の旋律）を写し身たちが左・真ん中・右で同時に弾いて突っ込んでくる（幻の弦）。
    双剣が16分で赤・青と細かく打ち合い、小節の終わりに反応。上で女王のテルミンが長く伸ばし、大放電が2小節ごと
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    import make_bgm as OB
    P = [_tpc(c, -2) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    p1 = _tp(C2P_MEL, -2 - 12)
    mel = p1 + [(32 + q, _tpn(nn, 2), l) for q, nn, l in p1]
    tens = (prog[0], prog[6], prog[8], prog[14])

    def extra(m, b, st, cf, cn):
        for q in (0, 2): m.kick('kick', st + q, d_kick(0.85))
        for q in (1, 3, 3.5, 3.75): m.add('fx', st + q, p_field_snare(0.35 if q in (1, 3) else 0.2), pan=-0.1)
        _boss_ostinato(m, st, cf, 1.0, cn in tens)
        _blades(m, st, (0, 0.5, 1.5, 2, 2.5), (0.25, 1, 1.75, 2.25, 3), 3.5, 0.7)
        if b % 2 == 1: _discharge(m, st + 1, cf[0] * 4)
        m.add('lead', st, v_theremin(cf[2] * 4 if cf[2] * 4 <= hz('G5') else cf[2] * 2, 3.8 * m.beat, 0.4), pan=-0.15)
        if b == 0:
            for q, nn, l in mel:
                _phantom_canon(m, q, hz(nn), l, 3, 0.0, 0.85)
                m.add('org2', q, OB.horns(hz(nn) / 2, l * m.beat * 0.95, 0.25), pan=-0.3)
                m.add('org2', q, v_steam_organ([hz(nn)], l * m.beat * 0.95, 0.3), pan=0.0)

    cfg = dict(padwave='saw', padcut=1000, pad=0.25, duck_pad=0.5, leadwave='tri', lead=0.45, lead_dly=0.2, bass_pat=[(0, 0.9, 1), (1, 0.4, 1), (2, 0.9, 1), (3, 0.4, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.6, 4500), rev_level=1.6, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.55, pluck=0.6, fx=0.7, crash_bars=())
    cfg.update(p or {})
    return image(152, 4, prog, [], cfg, extra)


def _section_gain(m, x, spans, beats=4, ramp=0.4):
    """区切りごとに大きさを足し引きする（メリハリ）。spans＝[(頭の小節, 終わりの小節, dB)]。つなぎ目は ramp 秒でなめらかに"""
    n = len(x); bl = beats * m.beat; g = np.ones(n); r = int(ramp * SR)
    for b0, b1, db in spans:
        a, e = int(b0 * bl * SR), min(n, int(b1 * bl * SR)); k = 10 ** (db / 20)
        g[a:e] *= k
    g = np.convolve(g, np.ones(r) / r, mode='same') if r > 1 else g
    return x * (g[:, None] if x.ndim == 2 else g)


def _all_strike_c4(m, q, cn, v=1.0):
    """4章の総打ち：キック・ティンパニ・低い金管の和音の突き・蒸気オルガンの和音・薬の反応が同時に（区切りの終わりで止まる時）"""
    import make_bgm as OB
    cf = chord(cn, 2)
    m.kick('kick', q, d_kick(1.0)); m.add('fx', q, OB.timpani(cf[0], 0.5 * v)); _brass_chord(m, q, cf, 0.6 * m.beat, 0.45 * v)
    m.add('org1', q, v_steam_organ(chord(cn), 0.6 * m.beat, 0.5 * v), pan=0.0); m.add('fx', q, p_reaction(0.5 * v), pan=0.0)


# 前の「魔法と蒸気の共闘」（make_bgm.py）の旋律（ロの短調）を新しい作り方でアレンジするために写す
C4D_PRINCE = [(0, 'F#5', 1), (1, 'E5', .5), (1.5, 'D5', .5), (2, 'B4', 1), (3, 'A4', 1), (4, 'D5', 1), (5, 'C#5', 3)]   # 王子
C4D_QUEEN = [(0, 'A4', 1.5), (1.5, 'D5', .5), (2, 'F#5', 1.5), (3.5, 'E5', .5), (4, 'D5', 1.5), (5.5, 'A5', .5), (6, 'F#5', 2)]   # 女王
C4D_SPELL = [(0, 'D5', 2), (2, 'B4', 1), (3, 'D5', 1), (4, 'E5', 3), (7, 'C#5', 1), (8, 'F#5', 2), (10, 'E5', 1), (11, 'C#5', 1), (12, 'D5', 4),
             (16, 'B4', 2), (18, 'D5', 1), (19, 'G5', 1), (20, 'F#5', 2), (22, 'E5', 2), (24, 'G5', 2), (26, 'F#5', 1), (27, 'E5', 1), (28, 'F#5', 4)]   # 王子の魔法の歌
C4D_ENGINE = [(0, 'A4', 1.5), (1.5, 'D5', .5), (2, 'F#5', 1.5), (3.5, 'E5', .5), (4, 'D5', 1.5), (5.5, 'A5', .5), (6, 'F#5', 2),
              (8, 'B4', 1.5), (9.5, 'E5', .5), (10, 'G5', 1.5), (11.5, 'F#5', .5), (12, 'D5', 1.5), (13.5, 'B5', .5), (14, 'G5', 2),
              (16, 'A4', 1.5), (17.5, 'D5', .5), (18, 'F#5', 1.5), (19.5, 'E5', .5), (20, 'D5', 1.5), (21.5, 'A5', .5), (22, 'F#5', 2),
              (24, 'G5', 2), (26, 'F#5', 1), (27, 'E5', 1), (28, 'E5', 2), (30, 'C#5', 2)]   # 女王の機関の旋律


C4J_HOOK = [(0, 'D5', 1.5), (1.5, 'A4', 1.5), (3, 'D5', .5), (3.5, 'E5', .5), (4, 'C#5', 1.5), (5.5, 'A4', 1.5), (7, 'E4', 1),
            (8, 'D5', 1.5), (9.5, 'B4', 1.5), (11, 'D5', .5), (11.5, 'E5', .5), (12, 'D5', 1.5), (13.5, 'B4', .5), (14, 'G4', 2),
            (16, 'F#4', 1), (17, 'A4', .5), (17.5, 'D5', 1), (18.5, 'C#5', .5), (19, 'D5', 1), (20, 'E5', 1.5), (21.5, 'C#5', 1.5), (23, 'A4', 1),
            (24, 'B4', 1), (25, 'D5', .5), (25.5, 'G4', 1), (26.5, 'B4', .5), (27, 'D5', 1), (28, 'C#5', 1.5), (29.5, 'E5', 1.5), (31, 'E4', 1)]   # 共闘の主題（ニの長調。3・3・2 の弾み）
C4J_HOOK_P = ['D', 'A', 'Bm', 'G', 'D', 'A', 'G', 'A']
C4J_PRINCE = [(0, 'B4', 1), (1, 'D5', 1), (2, 'G4', 2), (4, 'A4', 1), (5, 'C#5', 1), (6, 'E5', 2), (8, 'C#5', 1.5), (9.5, 'A4', .5), (10, 'F#4', 2),
              (12, 'D5', 1), (13, 'C#5', .5), (13.5, 'B4', .5), (14, 'F#4', 2), (16, 'G4', 1), (17, 'B4', 1), (18, 'D5', 1.5), (19.5, 'E5', .5),
              (20, 'C#5', 2), (22, 'E5', 1), (23, 'C#5', 1), (24, 'B4', 1), (25, 'G4', 1), (26, 'E4', 1), (27, 'G4', 1), (28, 'A4', 2), (30, 'C#5', 1), (31, 'E5', 1)]   # 王子の歌（外へ出た喜び）
C4J_PRINCE_P = ['G', 'A', 'F#m', 'Bm', 'G', 'A', 'Em', 'A']
C4J_QUEEN = [(0, 'F#4', 2), (2, 'B4', 2), (4, 'D5', 2), (6, 'B4', 2), (8, 'A4', 1.5), (9.5, 'D5', .5), (10, 'F#5', 2), (12, 'E5', 2), (14, 'C#5', 2),
             (16, 'D5', 1.5), (17.5, 'B4', .5), (18, 'G4', 2), (20, 'A4', 1), (21, 'C#5', 1), (22, 'E5', 2), (24, 'G5', 1.5), (25.5, 'E5', .5), (26, 'B4', 2), (28, 'C#5', 2), (30, 'A4', 2)]   # 女王の歌（テルミン）
C4J_QUEEN_P = ['Bm', 'G', 'D', 'A', 'G', 'A', 'Em', 'A']


def _third_above(f, key_root, major=True):
    """長調の音階の中で3度上の音（ハモり）"""
    sc = (0, 2, 4, 5, 7, 9, 11) if major else (0, 2, 3, 5, 7, 8, 10)
    m0 = 69 + 12 * np.log2(f / 440); r = 69 + 12 * np.log2(key_root / 440)
    pc = (m0 - r) % 12; deg = min(range(7), key=lambda i: abs(sc[i] - pc))
    up = (sc[(deg + 2) % 7] - sc[deg]) % 12
    return f * 2 ** (up / 12)


@song('bgm_boss_ch4_s12')
def bgm_boss_ch4_s12(p=None):
    """魔法と蒸気の共闘（4章ステージ12・女王の研究塔のボス「科学の女王」と「エルフの王子」。2人で戦う。4章の最後のボス）：ニの長調→ホの長調・168・4拍子・40小節（約57秒）。
    2026-11-12 作り直し。開発者「切り替わりが不協和音に感じる。アレンジとしてリズム感だけ残しつつ、エルフから忌み嫌われ国を追い出されたエルフの末裔（女王）と、エルフから崇拝されたエルフの王の後継（王子）の、
    記憶に残る曲に。王子は排他的な国に嫌気がさしていて、初めて他種族・他の国と協力でき、自分の考えの正しさが証明された所。落ち着いた曲の多いエルフの中で、かなり楽しそうな曲に」
    → 前の曲から残したのは 168 を 3・3・2 で弾む刻みだけ。旋律と和音は新しく、長調で楽しく（4章のシリアスの決まりの例外）。ぶつかる和音・半音の刻みは使わず、旋律は強い拍で必ず和音の音に乗る。
      2人が重なる所は3度上で一緒に動くハモり。覚えやすい主題を3回（はじめ・ハモり・全開）
    【進行と感情】
      主題 1〜8     I–V–vi–IV–I–V–IV–V：共闘の主題をフィドル（女王の国）と木の笛（王子）が同じ旋律で。オルガンの和音が 3・3・2 で弾み、ハープと歯車が8分で交互
      王子の歌 9〜16 IV–V–iii–vi–IV–V–ii–V：外へ出た喜び。木の笛とささやき合唱の5声、ハープのグリッサンド、手拍子（少し軽く引く）
      女王の歌 17〜24 vi–IV–I–V–IV–V–ii–V：テルミンが滑らかに歌い、蒸気の息と小太鼓が16分で機関が回る、チェレスタ。24小節目の2拍目で皆が打って止まる
      ハモり 25〜32 主題をフィドルとテルミン、その3度上を木の笛と合唱が一緒に（2人が初めて並ぶ）。手拍子
      全開 33〜40  1音上（ホの長調）。主題を全部で、金管の和音、汽笛。最後は A7（ニの長調の V）で頭へ
    【空間】王子の楽器（笛・合唱・ハープ）は右寄りで響き多く、女王の楽器（テルミン・オルガン・歯車）は左寄り、太鼓と手拍子は真ん中の前。キックでパッドが呼吸する
    【女王の楽器】テルミン・大放電 ／【王子の楽器】調合の双剣・薬の反応"""
    import make_bgm as OB
    up = lambda L: [_tpc(c, 2) for c in L]
    prog = C4J_HOOK_P + C4J_PRINCE_P + C4J_QUEEN_P + C4J_HOOK_P + up(C4J_HOOK_P)[:7] + ['A7']
    D, E = hz('D4'), hz('E4')

    def melo(m, mel, base, s=0, cut_last=False):
        out = [(base + q, hz(_tpn(nn, s)), l) for q, nn, l in mel]
        if cut_last: out = [r for r in out if r[0] < base + 28] + [(base + 28, hz('C#5'), 1.5), (base + 29.5, hz('E5'), 1.5), (base + 31, hz('G4'), 1)]   # 最後は A7 の音で頭へ
        return out

    def flute_choir(m, q, f, l, g=1.0, choir=True):
        m.add('org2', q, v_wood_flute(f, l * m.beat * 0.92, 0.5 * g), pan=0.35)
        if choir: harm_elf5(m, 'org2', q, f / 2 if f / 2 >= hz('A3') else f, chord(prog[min(int(q // 4), 39)]), l * m.beat * 0.95, 0.5 * g, 'u')

    def extra(m, b, st, cf, cn):
        sec = b // 8
        stop = b == 23
        end = 2 if stop else 4
        for q in (0, 1.5, 3):
            if q < end: m.kick('kick', st + q, d_kick(0.9 if q == 0 else 0.72)); m.add('org1', st + q, v_steam_organ(chord(cn), 0.6 * m.beat, 0.3), pan=-0.15)
        if not stop: m.add('fx', st + 2, p_field_snare(0.4), pan=0.0)
        for i in range(int(end * 2)): m.add('fx', st + i * 0.5, p_field_snare(0.1), pan=-0.05) if i % 4 != 0 else None
        if sec in (1, 3, 4):
            for q in (1, 3):
                if q < end: m.add('clap', st + q, d_clap(0.4))
        if sec == 2:
            for i in range(int(end * 4)): m.add('orgd', st + i * 0.25, p_piston(0.16 if i % 2 else 0.22), pan=(-0.4, 0.0)[i % 2])
            for i in range(int(end * 2)): m.add('pluck', st + i * 0.5, v_ice_celesta(sorted([f * 4 for f in cf][:3])[(0, 2, 1, 2)[i % 4]], 0.22), pan=-0.35)
        _boss_ostinato(m, st, cf, 0.7, False, n=int(end * 4))   # 刻みは根音と1オクターブ上だけ（ぶつからない）
        t = sorted([f * 2 for f in cf][:3])
        for i in range(int(end * 2)):
            if i % 2 == 0: m.add('pluck', st + i * 0.5, p_concert_harp(t[(0, 1, 2, 1)[i // 2]], 0.25, 0.8), pan=0.4)
            else: m.add('orgd', st + i * 0.5, p_gear(0.2, True), pan=-0.4)
        if sec == 1: _harp_gliss(m, 'pluck', st, [f * 2 for f in cf] + [f * 4 for f in cf], b % 2 == 0, 0.125, 0.3, pan=0.45)
        if sec in (0, 3, 4) and b % 2 == 1: _blades(m, st, (0.5,), (2.5,), 3.5 if b % 4 == 3 else None, 0.7)
        if sec in (2, 4) and b % 4 == 2: _discharge(m, st + 2, cf[0] * 4, 0.8)
        if stop: _all_strike_c4(m, st + 2, cn, 0.9)
        if b in (7, 31, 39):
            for i in range(8): m.add('fx', st + 2 + i * 0.25, OB.timpani(chord(cn, 2)[0], 0.08 + 0.04 * i))
        if sec == 4 and b % 2 == 0: _brass_chord(m, st, chord(cn, 2), 7.6 * m.beat, 0.3)
        if b in (2, 26, 34) and cn.endswith('m'): m.add('org2', st, v_steam_whistle(chord(cn, 4)[0], 2.5 * m.beat, 0.28), pan=0.45)   # 汽笛は短調の和音の所だけ（汽笛自体が短3度の和音なので）
        if b == 0:
            for q, f, l in melo(m, C4J_HOOK, 0):   # 主題：フィドルと木の笛が同じ旋律
                m.add('lead', q, v_frost_fiddle(f, l * m.beat * 0.92, 0.4), pan=-0.2); flute_choir(m, q, f, l, 0.85, False)
            for q, f, l in melo(m, C4J_PRINCE, 32): flute_choir(m, q, f, l, 1.0)   # 王子の歌
            _theremin_line(m, [(q, nn, l) for q, nn, l in [(64 + q, nn, l) for q, nn, l in C4J_QUEEN]], 0.5, pan=-0.3)   # 女王の歌
            for q, nn, l in C4J_QUEEN: m.add('org1', 64 + q, v_steam_organ([hz(nn) / 2], l * m.beat * 0.95, 0.4), pan=-0.2)
            for q, f, l in melo(m, C4J_HOOK, 96):   # ハモり：主題をフィドルとテルミン、3度上を木の笛と合唱
                m.add('lead', q, v_frost_fiddle(f, l * m.beat * 0.92, 0.35), pan=-0.2); m.add('lead', q, v_theremin(f, l * m.beat * 0.95, 0.3), pan=-0.35)
                flute_choir(m, q, _third_above(f, D), l, 0.85)
            for q, f, l in melo(m, C4J_HOOK, 128, 2, True):   # 全開（ホの長調）
                m.add('lead', q, v_frost_fiddle(f, l * m.beat * 0.92, 0.4), pan=-0.2); m.add('lead', q, v_theremin(f, l * m.beat * 0.95, 0.3), pan=-0.35)
                flute_choir(m, q, _third_above(f, E) if q < 156 else f, l, 0.9)
                m.add('org2', q, OB.horns(f / 2, l * m.beat * 0.95, 0.25), pan=-0.3)

    cfg = dict(padwave='saw', padcut=1200, pad=0.22, duck_pad=0.5, leadwave='tri', lead=0.45, lead_dly=0.18, bass_pat=[(0, 0.6, 1), (0.75, 0.4, 1), (1.5, 0.6, 1), (2.25, 0.4, 1), (3, 0.6, 1), (3.5, 0.4, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], clap=1.2, hat_step=0, hat=0.0, org_rev=0.42, rev=(2.4, 4500), rev_level=1.5, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.5, pluck=0.6, fx=0.7, crash_bars=())
    cfg.update(p or {})
    m, x = image(168, 4, prog, [], cfg, extra)
    x = _level_sections(m, x, [0, 8, 16, 24, 32])
    return m, _section_gain(m, x, [(8, 16, -1.5), (32, 40, 1.0)])   # メリハリ：王子の歌は少し引き、全開は押す


# ━━━━━━━━━━ 5章（学問の大陸・一番発展した豊かな王国）の楽器とイメージ（2026-11-12 作り直し）━━━━━━━━━━
# 開発者：「1番発展している王国として、中世ファンタジーらしい楽器をたくさん用意して。豊かな王国らしい曲を」
# 5章だけの楽器（14）：
#   金管：伝令のトランペット（v_herald_trumpet。王国のファンファーレ）・サックバット（v_sackbut。古いトロンボーン、騎士団の低い金管）
#   木管：ショーム（v_shawm。町の楽隊の鼻にかかったダブルリード）・リコーダー（v_recorder。のどかな木の笛）
#   弦：リュート（p_lute。宮廷の弾き語り）・ハーディ・ガーディ（v_hurdy_gurdy。車輪でこする弦、低い持続音と旋律）・ヴィオール合奏（v_viol_consort。宮廷の弦の合奏）・チェンバロ（p_harpsichord。学院）
#   鍵盤と声：大聖堂のパイプオルガン（v_pipe_organ）・聖歌隊（v_cathedral_choir。男女の合唱）
#   打楽器：テイバー（p_tabor。笛と一緒の小太鼓）・ネイカー（p_nakers。小さな対の釜太鼓）・タンバリン（p_tambourine。宿場町）・城の鐘（p_castle_bell。低く柔らかく）
# 高い音は G5 まで（笛は E5 まで）、金属と鈴は低く柔らかく
def v_herald_trumpet(f, dur, vel=1.0):
    """伝令のトランペット：弁の無い長いトランペット。輝くが、耳に刺さる帯は抑える（G5 まで）。吹き始めに唇の「パッ」"""
    while f > hz('G5'): f /= 2
    n = int((dur + 0.3) * SR); t = np.arange(n) / SR
    env = adsr(n, 0.03, 0.15, 0.85, 0.2, dur)
    x = saw(f * (1 + 0.004 * np.sin(2 * np.pi * 5 * t) * np.clip((t - 0.25) / 0.3, 0, 1)), n)
    y = lowpass(x, 700 + 1700 * env * (1 + 0.3 * np.exp(-t / 0.03)), 0.9) * env
    y += bp(noise(n), 800, 2000) * np.exp(-t / 0.015) * 0.08
    return tame(lowpass(y, 2600, 0.7), 9) / (np.abs(y).max() + 1e-9) * vel


def v_sackbut(f, dur, vel=1.0):
    """サックバット：昔のトロンボーン。柔らかく丸い低い金管（G1〜D4）"""
    while f > hz('D4'): f /= 2
    while f < hz('G1'): f *= 2
    n = int((dur + 0.3) * SR); t = np.arange(n) / SR
    env = adsr(n, 0.06, 0.2, 0.9, 0.25, dur)
    x = saw(f, n) * 0.7 + np.sin(2 * np.pi * f * t) * 0.5
    y = lowpass(x, 400 + 900 * env, 0.9) * env
    return tame(y, 6) / (np.abs(y).max() + 1e-9) * vel


def v_shawm(f, dur, vel=1.0):
    """ショーム：町の楽隊の、鼻にかかった明るいダブルリード（オーボエの先祖。E5 まで・高い所は削る）"""
    while f > hz('E5'): f /= 2
    n = int((dur + 0.25) * SR); t = np.arange(n) / SR
    g = f * (1 + 0.005 * np.sin(2 * np.pi * 5.5 * t) * np.clip((t - 0.2) / 0.3, 0, 1))
    x = square(g, n, 0.32) * 0.6 + saw(g, n) * 0.4
    y = bp(x, 500, 1500) * 1.0 + bp(x, 1500, 2400) * 0.35 + lowpass(x, 400, 0.7) * 0.3
    y = tame(lowpass(y, 2500, 0.7), 9)
    return y / (np.abs(y).max() + 1e-9) * adsr(n, 0.03, 0.1, 0.85, 0.15, dur) * vel


def v_recorder(f, dur, vel=1.0):
    """リコーダー：のどかでまっすぐな木の笛（息は少し、揺れは小さく。E5 まで）"""
    while f > hz('E5'): f /= 2
    n = int((dur + 0.2) * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * f * t) + np.sin(2 * np.pi * f * 2 * t) * 0.12 + np.sin(2 * np.pi * f * 3 * t) * 0.05
    x += bp(noise(n), 600, 2000) * 0.03 * (1 + 2 * np.exp(-t / 0.04))
    return lowpass(x * adsr(n, 0.04, 0.1, 0.9, 0.12, dur), 2400, 0.7) * vel


def p_lute(f, vel=1.0, dur=1.6):
    """リュート：宮廷の弾き語りの、まるく温かい弦（2本ずつ張った弦がわずかにずれて響く）"""
    while f > hz('E5'): f /= 2
    n = int(dur * SR); t = np.arange(n) / SR
    x = np.zeros(n)
    for d in (1.0, 1.003):
        for k in range(1, 9):
            x += np.sin(2 * np.pi * f * d * k * t) * np.exp(-t * (2.5 + k * 1.2)) / k ** 1.3
    x *= np.clip(t / 0.002, 0, 1)
    return lowpass(x, 2200, 0.7) / 2.5 * vel


def v_hurdy_gurdy(f, dur, vel=1.0, drone=True):
    """ハーディ・ガーディ：車輪で弦をこする楽器。少しざらついた旋律と、下で鳴り続ける低い持続音（1オクターブ下と5度）。E5 まで"""
    while f > hz('E5'): f /= 2
    n = int((dur + 0.2) * SR); t = np.arange(n) / SR
    x = saw(f, n) * (0.8 + 0.2 * np.sin(2 * np.pi * 7 * t))
    y = bp(x, 400, 1800) + lowpass(x, 400, 0.7) * 0.4
    if drone: y += lowpass(saw(f / 2, n) * 0.4 + saw(f * 0.75, n) * 0.25, 600, 0.7)
    y = tame(lowpass(y, 2400, 0.7), 8)
    return y / (np.abs(y).max() + 1e-9) * adsr(n, 0.08, 0.1, 0.9, 0.15, dur) * vel


def v_viol_consort(freqs, dur, vel=1.0):
    """ヴィオール合奏：宮廷の弦の合奏。柔らかく木の胴が鳴る和音（揺れは小さく、上品に）"""
    n = int((dur + 0.4) * SR); t = np.arange(n) / SR
    x = np.zeros(n)
    for i, f in enumerate(freqs):
        while f > hz('D5'): f /= 2
        g = f * (1 + 0.003 * np.sin(2 * np.pi * (4.8 + 0.3 * i) * t))
        x += saw(g, n) * 0.6 + saw(g * 1.002, n) * 0.3
    y = bp(x, 200, 1300) + lowpass(x, 300, 0.7) * 0.3
    y = tame(lowpass(y, 2200, 0.7), 7) * adsr(n, 0.2, 0.2, 0.9, 0.35, dur)
    return y / (np.abs(y).max() + 1e-9) * vel


def p_harpsichord(f, vel=1.0, dur=1.0):
    """チェンバロ：学院の、弦をはじく細く明るい鍵盤（高い倍音は削り、短く）"""
    while f > hz('G5'): f /= 2
    n = int(dur * SR); t = np.arange(n) / SR
    x = sum(np.sin(2 * np.pi * f * k * t) * np.exp(-t * (3 + k * 2)) * (0.9 ** k) for k in range(1, 10))
    x *= np.clip(t / 0.001, 0, 1)
    return tame(lowpass(x, 2300, 0.7), 8) / 3 * vel


def v_pipe_organ(freqs, dur, vel=1.0):
    """大聖堂のパイプオルガン：8 フィート・4 フィート・16 フィートの大きな和音。息の「フッ」は弱く、揺れない（蒸気オルガンより大きく深い）"""
    n = int((dur + 0.6) * SR); t = np.arange(n) / SR
    x = np.zeros(n)
    for f in freqs:
        while f > hz('C5'): f /= 2
        x += np.sin(2 * np.pi * f * t) + np.sin(2 * np.pi * f * 2 * t) * 0.4 + np.sin(2 * np.pi * f * 0.5 * t) * 0.5 + np.sin(2 * np.pi * f * 3 * t) * 0.12
    x = x / len(freqs) * adsr(n, 0.08, 0.2, 0.95, 0.5, dur)
    return lowpass(x, 2200, 0.7) * vel


def v_cathedral_choir(f, dur, vel=1.0, vowel='a'):
    """聖歌隊：大聖堂の男女の合唱（1つの声部。大勢がわずかにずれて歌う）。F5 まで"""
    while f > hz('F5'): f /= 2
    n = int((dur + 0.5) * SR); t = np.arange(n) / SR
    x = sum(saw(f * d * (1 + 0.004 * np.sin(2 * np.pi * (4.5 + i * 0.4) * t + i)), n) for i, d in enumerate((0.996, 1.0, 1.004, 1.002)))
    fm = {'a': ((650, 1000), (1100, 1450)), 'o': ((420, 700), (800, 1100)), 'e': ((450, 700), (1800, 2200))}[vowel]
    y = bp(x, *fm[0]) + bp(x, *fm[1]) * 0.5 + lowpass(x, 300, 0.7) * 0.3
    y = tame(lowpass(y, 2300, 0.7), 7) * adsr(n, 0.15, 0.3, 0.9, 0.4, dur)
    return y / (np.abs(y).max() + 1e-9) * vel


def harm_cathedral(m, track, q, f, tones, dur, vel=1.0, vowel='a'):
    """聖歌隊を4声で（ソプラノ＝旋律、アルト・テノール・バス＝和音の音）。左右に広く"""
    a = _tone_below(f, tones); b = _tone_below(a, tones)
    root = tones[0]
    while root > b / 1.5: root /= 2
    for i, (ff, v, pn) in enumerate(((f, 0.7, 0.05), (a, 0.6, -0.28), (b, 0.55, 0.28), (root, 0.6, -0.05))):
        m.add(track, q + i * 0.01 / m.beat, v_cathedral_choir(ff, dur, v * vel, vowel), pan=pn)


def p_tabor(vel=1.0):
    """テイバー：笛吹きが一緒に叩く、中世の小さな太鼓（響き線は1本だけで軽く）"""
    n = int(0.25 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * np.cumsum(230 * (1 + 0.25 * np.exp(-t / 0.01))) / SR) * np.exp(-t / 0.05) * 0.8 + bp(noise(n), 600, 2200) * np.exp(-t / 0.035) * 0.3
    return tame(lowpass(x, 2500, 0.7), 8) / 1.2 * vel


def p_nakers(vel=1.0, high=True):
    """ネイカー：騎士が馬上で叩いた、小さな対の釜太鼓（高い方と低い方）"""
    n = int(0.5 * SR); t = np.arange(n) / SR
    f = 150 if high else 105
    x = np.sin(2 * np.pi * np.cumsum(f * (1 + 0.15 * np.exp(-t / 0.01))) / SR) * np.exp(-t / 0.15) + np.sin(2 * np.pi * f * 1.5 * t) * np.exp(-t / 0.08) * 0.3
    x += lowpass(noise(n), 900, 0.7) * np.exp(-t / 0.01) * 0.3
    return tame(x, 6) / 1.3 * vel


def p_tambourine(vel=1.0):
    """タンバリン：宿場町の、小さな鈴のついた太鼓（鈴は低めで短く、高い所は削る）"""
    n = int(0.2 * SR); t = np.arange(n) / SR
    x = bp(noise(n), 1500, 2600) * np.exp(-t / 0.05) * (1 + 0.5 * np.sin(2 * np.pi * 45 * t)) * 0.6 + np.sin(2 * np.pi * 240 * t) * np.exp(-t / 0.02) * 0.4
    return lowpass(x, 2800, 0.7) / 1.1 * vel


def p_castle_bell(f=hz('D3'), vel=1.0):
    """城の鐘：大きく低い鐘（金属は低く柔らかく、長く残る）"""
    n = int(4.0 * SR); t = np.arange(n) / SR
    x = sum(np.sin(2 * np.pi * f * r * t) * np.exp(-t / d) * a for r, d, a in ((1, 2.5, 1.0), (2.0, 1.4, 0.5), (2.4, 1.0, 0.35), (3.0, 0.6, 0.2), (0.5, 3.0, 0.4)))
    x *= np.clip(t / 0.003, 0, 1)
    return lowpass(x, 2000, 0.7) / 2.2 * vel


C5_MEL_MAJ = [(0, 'A4', 1), (1, 'D5', 1), (2, 'F#5', 1.5), (3.5, 'E5', .5), (4, 'D5', 1), (5, 'B4', 1), (6, 'G4', 2), (8, 'A4', 1), (9, 'C#5', 1), (10, 'E5', 1), (11, 'G5', 1),
              (12, 'F#5', 2), (14, 'D5', 2), (16, 'D5', 1), (17, 'F#5', 1), (18, 'B4', 2), (20, 'B4', 1), (21, 'D5', .5), (21.5, 'E5', .5), (22, 'D5', 1), (23, 'B4', 1),
              (24, 'G4', 1), (25, 'B4', 1), (26, 'E5', 1), (27, 'G5', 1), (28, 'E5', 1.5), (29.5, 'C#5', .5), (30, 'A4', 2)]   # 豊かな王国の旋律（ニの長調）
C5_PROG_MAJ = ['D', 'G', 'A7', 'D', 'Bm', 'G', 'Em', 'A7']
C5_MEL_MIN = [(0, 'A4', 1), (1, 'D5', 1), (2, 'F5', 1.5), (3.5, 'E5', .5), (4, 'D5', 1), (5, 'Bb4', 1), (6, 'F4', 2), (8, 'A4', 1), (9, 'C#5', 1), (10, 'E5', 1), (11, 'G5', 1),
              (12, 'F5', 2), (14, 'D5', 2), (16, 'D5', 1), (17, 'G5', 1), (18, 'Bb4', 2), (20, 'C5', 1), (21, 'E5', .5), (21.5, 'F5', .5), (22, 'E5', 1), (23, 'C5', 1),
              (24, 'A4', 1), (25, 'C5', 1), (26, 'F5', 1), (27, 'G5', 1), (28, 'E5', 1.5), (29.5, 'C#5', .5), (30, 'A4', 2)]   # 白い城壁の旋律（ニの短調）
C5_PROG_MIN = ['Dm', 'Bb', 'A7', 'Dm', 'Gm', 'C', 'F', 'A7']


@song('sketch_ch5_instruments')
def sketch_ch5_instruments(p=None):
    """5章の楽器の紹介（豊かな王国）：ニの長調・104・4拍子・30小節。2小節ずつ：伝令のトランペット → サックバット → ショーム → リコーダー → リュート → ハーディ・ガーディ →
    ヴィオール合奏 → チェンバロ → パイプオルガン → 聖歌隊 → テイバー → ネイカー → タンバリン → 城の鐘 → 最後の2小節で全部"""
    prog = (C5_PROG_MAJ * 4)[:30]
    mel2 = [r for r in C5_MEL_MAJ if r[0] < 8]

    def extra(m, b, st, cf, cn):
        k = b // 2; first = b % 2 == 0
        allx = k == 14
        tones = chord(cn)
        if first and (k == 0 or allx):
            for q, nn, l in ((0, 'D5', .75), (.75, 'D5', .25), (1, 'A4', 1), (2, 'D5', 1), (3, 'F#5', 2), (5, 'E5', 1), (6, 'D5', 2)): m.add('lead', st + q, v_herald_trumpet(hz(nn), l * m.beat * 0.95, 0.6), pan=0.2)
        if k == 1 or allx: m.add('org2', st, v_sackbut(cf[0], 1.9 * m.beat, 0.6), pan=-0.2); m.add('org2', st + 2, v_sackbut(cf[2], 1.9 * m.beat, 0.55), pan=-0.2)
        if first and k == 2:
            for q, nn, l in mel2: m.add('lead', st + q, v_shawm(hz(nn), l * m.beat * 0.92, 0.55), pan=0.15)
        if first and k == 3:
            for q, nn, l in mel2: m.add('lead', st + q, v_recorder(hz(nn), l * m.beat * 0.92, 0.6), pan=0.15)
        if k == 4 or allx:
            t = sorted(chord(cn, 3) + [chord(cn, 4)[0]])
            for i in range(8): m.add('pluck', st + i * 0.5, p_lute(t[(0, 1, 2, 3, 2, 1, 2, 1)[i]], 0.5), pan=-0.3)
        if first and k == 5:
            for q, nn, l in mel2: m.add('lead', st + q, v_hurdy_gurdy(hz(nn), l * m.beat * 0.95, 0.5), pan=0.0)
        if k == 6 or allx: m.add('org1', st, v_viol_consort(chord(cn, 3), 3.8 * m.beat, 0.5), pan=0.0)
        if k == 7 or allx:
            t = sorted(chord(cn, 4))
            for i in range(16): m.add('pluck', st + i * 0.25, p_harpsichord(t[(0, 1, 2, 1)[i % 4]], 0.4), pan=0.35)
        if k == 8 or allx: m.add('org1', st, v_pipe_organ(chord(cn, 3), 3.8 * m.beat, 0.5), pan=0.0)
        if first and (k == 9):
            for q, nn, l in mel2: harm_cathedral(m, 'org2', st + q, hz(nn), chord(prog[b + int(q // 4)]), l * m.beat * 0.95, 0.6)
        if k == 10 or allx:
            for q, v in ((0, 0.5), (1, 0.3), (1.5, 0.3), (2, 0.5), (3, 0.3), (3.5, 0.35)): m.add('fx', st + q, p_tabor(v), pan=0.1)
        if k == 11 or allx:
            for q, hi in ((0, False), (1, True), (2, False), (2.5, True), (3, True)): m.add('fx', st + q, p_nakers(0.5, hi), pan=-0.15)
        if k == 12 or allx:
            for q in (1, 3): m.add('fx', st + q, p_tambourine(0.4), pan=0.3)
            for q in (0.5, 1.5, 2.5, 3.5): m.add('fx', st + q, p_tambourine(0.18), pan=0.3)
        if first and k == 13: m.add('fx', st, p_castle_bell(hz('D3'), 0.6), pan=0.0)
        if allx and first: m.add('fx', st, p_castle_bell(hz('D3'), 0.4), pan=0.0)

    cfg = dict(padwave='saw', padcut=900, pad=0.0, leadwave='tri', lead=0.6, lead_dly=0.2, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], basswave='sq', bass=0.0, kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0,
               org_rev=0.38, rev=(2.4, 4500), rev_level=1.3, dly_beats=0.75, org1=0.5, org2=0.5, orgd=0.5, pluck=0.6, fx=1.6, crash_bars=())
    cfg.update(p or {})
    return image(104, 4, prog, [], cfg, extra)


def _c5_court(m, st, cf, cn, v=1.0, lute=True, harpsi=False):
    """宮廷の伴奏：リュートの分散和音（8分）・チェンバロ（16分）・ヴィオール合奏の和音"""
    if lute:
        t = sorted(chord(cn, 3) + [chord(cn, 4)[0]])
        for i in range(8): m.add('pluck', st + i * 0.5, p_lute(t[(0, 1, 2, 3, 2, 1, 2, 1)[i]], 0.4 * v), pan=-0.22)
    if harpsi:
        t = sorted(chord(cn, 4))
        for i in range(16): m.add('pluck', st + i * 0.25, p_harpsichord(t[(0, 1, 2, 1)[i % 4]], 0.3 * v), pan=0.22)
    m.add('org1', st, v_viol_consort(chord(cn, 3), 3.8 * m.beat, 0.4 * v), pan=0.0)


@song('sketch_ch5_img_a')
def sketch_ch5_img_a(p=None):
    """5章のイメージ A「豊かな王都の祭り」：ニの長調・112・4拍子・16小節（約34秒）。一番発展した王国の、華やかで豊かな王都。
    1〜8：リュートとヴィオール合奏の宮廷の伴奏、テイバーとタンバリンの町の拍子、ハーディ・ガーディの持続音の上でリコーダーとショームが旋律（町の楽隊）
    9〜16：伝令のトランペットが旋律、聖歌隊の4声とパイプオルガンが大きな和音、サックバットの低い動き、チェンバロが16分で飾り、ネイカー、9・13小節目に城の鐘
    【進行】I–IV–V7–I–vi–IV–ii–V7"""
    prog = C5_PROG_MAJ * 2
    mel = C5_MEL_MAJ + [(32 + q, nn, l) for q, nn, l in C5_MEL_MAJ]

    def extra(m, b, st, cf, cn):
        big = b >= 8
        for q in (0, 2): m.kick('kick', st + q, d_kick(0.7))
        for q, v in ((0, 0.45), (1, 0.28), (1.5, 0.25), (2, 0.45), (3, 0.28), (3.5, 0.3)): m.add('fx', st + q, p_tabor(v), pan=0.1)
        for q in (1, 3): m.add('fx', st + q, p_tambourine(0.3), pan=0.35)
        _c5_court(m, st, cf, cn, 1.0, True, big)
        if not big: m.add('org2', st, v_hurdy_gurdy(cf[0] * 2, 3.8 * m.beat, 0.22, True), pan=-0.2)   # ハーディ・ガーディの持続音
        else:
            m.add('org1', st, v_pipe_organ(chord(cn, 3), 3.8 * m.beat, 0.4), pan=0.0)
            for q in (0, 2): m.add('org2', st + q, v_sackbut(cf[(0, 2)[q // 2]], 1.9 * m.beat, 0.45), pan=-0.25)
            for q, hi in ((0, False), (2, False), (3, True)): m.add('fx', st + q, p_nakers(0.4, hi), pan=-0.15)
            if b in (8, 12): m.add('fx', st, p_castle_bell(hz('D3'), 0.35), pan=0.0)
        if b == 0:
            for q, nn, l in mel:
                d = l * m.beat * 0.92
                if q < 32:
                    m.add('lead', q, v_recorder(hz(nn), d, 0.45), pan=0.2); m.add('lead', q, v_shawm(hz(nn), d, 0.3), pan=-0.1)
                else:
                    m.add('lead', q, v_herald_trumpet(hz(nn), d, 0.5), pan=0.15)
                    harm_cathedral(m, 'org2', q, hz(nn) / 2 if hz(nn) / 2 >= hz('A3') else hz(nn), chord(prog[int(q // 4)]), l * m.beat * 0.95, 0.45)

    cfg = dict(padwave='saw', padcut=900, pad=0.0, leadwave='tri', lead=0.5, lead_dly=0.2, bass_pat=[(0, 0.9, 1), (1, 0.4, 1), (2, 0.9, 1), (3, 0.4, 1)], basswave='sq', bass=0.2, duck_bass=0.35,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.38, rev=(2.4, 4500), rev_level=1.3, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.5, pluck=0.6, fx=0.8, crash_bars=())
    cfg.update(p or {})
    return image(112, 4, prog, [], cfg, extra)


@song('sketch_ch5_img_b')
def sketch_ch5_img_b(p=None):
    """5章のイメージ B「白い城壁の誇り」：ニの短調・96・4拍子・16小節（40秒）。豊かで強い王国の、誇り高く荘厳な面（新しい作り方のシリアスな決まりの内で）。
    1〜8：パイプオルガンとヴィオール合奏の重い和音、ネイカーとテイバーの騎士の歩み、ハーディ・ガーディとショームが旋律、チェンバロが16分で張りつめる
    9〜16：伝令のトランペットとサックバットが旋律を堂々と、聖歌隊の4声、城の鐘が2小節ごと、リュートが下で
    【進行】i–♭VI–V7–i–iv–♭VII–♭III–V7"""
    prog = C5_PROG_MIN * 2
    mel = C5_MEL_MIN + [(32 + q, nn, l) for q, nn, l in C5_MEL_MIN]

    def extra(m, b, st, cf, cn):
        big = b >= 8
        m.kick('kick', st, d_kick(0.8)); m.kick('kick', st + 2.5, d_kick(0.6))
        for q, hi in ((0, False), (1.5, True), (2, False), (3, True), (3.5, True)): m.add('fx', st + q, p_nakers(0.45, hi), pan=-0.15)
        for q in (1, 3): m.add('fx', st + q, p_tabor(0.35), pan=0.1)
        m.add('org1', st, v_pipe_organ(chord(cn, 3), 3.8 * m.beat, 0.45), pan=0.0)
        _c5_court(m, st, cf, cn, 0.9, big, not big)
        if big and b % 2 == 0: m.add('fx', st, p_castle_bell(hz('D3'), 0.3), pan=0.0)
        if b == 0:
            for q, nn, l in mel:
                d = l * m.beat * 0.92
                if q < 32:
                    m.add('lead', q, v_hurdy_gurdy(hz(nn), d, 0.4, False), pan=-0.1); m.add('lead', q, v_shawm(hz(nn), d, 0.3), pan=0.15)
                else:
                    m.add('lead', q, v_herald_trumpet(hz(nn), d, 0.5), pan=0.15); m.add('org2', q, v_sackbut(hz(nn) / 2, d, 0.4), pan=-0.25)
                    harm_cathedral(m, 'org2', q, hz(nn) / 2 if hz(nn) / 2 >= hz('A3') else hz(nn), chord(prog[int(q // 4)]), l * m.beat * 0.95, 0.45, 'o')

    cfg = dict(padwave='saw', padcut=900, pad=0.0, leadwave='tri', lead=0.5, lead_dly=0.2, bass_pat=[(0, 2.3, 1), (2.5, 1.4, 1)], basswave='sq', bass=0.2, duck_bass=0.35,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.4, rev=(2.6, 4500), rev_level=1.4, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.5, pluck=0.6, fx=0.8, crash_bars=())
    cfg.update(p or {})
    return image(96, 4, prog, [], cfg, extra)


# ━━━━━━━━━━ 5章のステージの曲（2026-11-12 新しい作り方で作り直す）━━━━━━━━━━
# 開発者「いいですね」（楽器とイメージ A・B）→ 前の5章と同じく舞台で使い分ける：王国の外と城下町は豊かな長調（A）、王都の中と城は荘厳・悲壮な短調（B）
# 街道＝トの長調・112（リコーダーとリュート → ショームとトランペット）／ 宿場町＝ホの短調・12/8（ショームとハーディ・ガーディ、タンバリン）／ 王都と学院＝ニの短調・126（チェンバロの16分・低いトランペット）／
# 城下町＝変ロの長調・96（聖歌隊とパイプオルガンの讃歌）／ 城＝ハの短調（和声的短音階）・3拍子 138（ヴィオール合奏の嘆き・弔いの鐘）。前の曲で王都と城がどちらもニの短調だったので、城は調も拍子も変えた
C5R_MEL = [(0, 'D4', 1), (1, 'G4', 1), (2, 'B4', 1.5), (3.5, 'A4', .5), (4, 'G4', 1), (5, 'E4', 1), (6, 'C5', 2), (8, 'A4', 1), (9, 'F#4', 1), (10, 'D4', 1), (11, 'A4', 1), (12, 'B4', 2), (14, 'G4', 2),
           (16, 'B4', 1), (17, 'E5', 1), (18, 'D5', 1), (19, 'B4', 1), (20, 'C5', 1.5), (21.5, 'B4', .5), (22, 'G4', 2), (24, 'A4', 1), (25, 'C5', 1), (26, 'E5', 1), (27, 'C5', 1), (28, 'D5', 2), (30, 'F#4', 1), (31, 'A4', 1)]
C5T_MEL = [(0, 'E4', 1), (1, 'G4', 1), (2, 'B4', 1.5), (3.5, 'A4', .5), (4, 'G4', 1), (5, 'E4', 1), (6, 'C5', 2), (8, 'A4', 1), (9, 'C5', 1), (10, 'E5', 1), (11, 'C5', 1), (12, 'B4', 2), (14, 'D#4', 2),
           (16, 'E5', 1), (17, 'D5', .5), (17.5, 'B4', .5), (18, 'G4', 2), (20, 'E4', 1), (21, 'G4', 1), (22, 'C5', 2), (24, 'D5', 1), (25, 'A4', 1), (26, 'F#4', 1), (27, 'A4', 1), (28, 'B4', 1), (29, 'D#5', 1), (30, 'F#4', 2)]
C5T_CNT = [(0, 'D5', 1), (1, 'B4', 1), (2, 'G4', 2), (4, 'A4', 1), (5, 'D5', 1), (6, 'F#5', 2), (8, 'E5', 1), (9, 'C5', 1), (10, 'G4', 2), (12, 'F#4', 1), (13, 'A4', 1), (14, 'D5', 2),
           (16, 'B4', 1), (17, 'D5', 1), (18, 'G5', 2), (20, 'F#5', 1), (21, 'D5', 1), (22, 'A4', 2), (24, 'G4', 1), (25, 'C5', 1), (26, 'E5', 2), (28, 'D#5', 2), (30, 'B4', 2)]   # 反撃（トの長調）
C5W_MEL = [(0, 'D4', 1.5), (1.5, 'F4', .5), (2, 'A4', 1), (3, 'D5', 1), (4, 'D5', 1), (5, 'Bb4', 1), (6, 'F4', 2), (8, 'E4', 1), (9, 'G4', 1), (10, 'C5', 1.5), (11.5, 'Bb4', .5), (12, 'A4', 2), (14, 'C#5', 2),
           (16, 'F5', 1), (17, 'E5', .5), (17.5, 'D5', .5), (18, 'A4', 2), (20, 'Bb4', 1), (21, 'D5', 1), (22, 'G5', 2), (24, 'F5', 1), (25, 'D5', 1), (26, 'Bb4', 1), (27, 'D5', 1), (28, 'E5', 1.5), (29.5, 'C#5', .5), (30, 'A4', 2)]
C5C_MEL = [(0, 'F4', 1), (1, 'Bb4', 1), (2, 'D5', 1.5), (3.5, 'C5', .5), (4, 'Bb4', 1), (5, 'G4', 1), (6, 'Eb5', 2), (8, 'C5', 1), (9, 'A4', 1), (10, 'F4', 1), (11, 'C5', 1), (12, 'D5', 2), (14, 'Bb4', 2),
           (16, 'Bb4', 1), (17, 'D5', 1), (18, 'D5', 2), (20, 'Eb5', 1), (21, 'D5', .5), (21.5, 'C5', .5), (22, 'Bb4', 2), (24, 'C5', 1), (25, 'Eb5', 1), (26, 'G4', 1), (27, 'C5', 1), (28, 'C5', 2), (30, 'A4', 1), (31, 'F4', 1)]
C5K_MEL = [(0, 'G4', 1), (1, 'C5', 1), (2, 'Eb5', 1), (3, 'C5', 2), (5, 'Eb5', 1), (6, 'F5', 1.5), (7.5, 'Eb5', .5), (8, 'C5', 1), (9, 'B4', 2), (11, 'D5', 1),
           (12, 'Eb5', 1), (13, 'D5', 1), (14, 'C5', 1), (15, 'Ab4', 2), (17, 'C5', 1), (18, 'F5', 1), (19, 'Db5', 1), (20, 'Ab4', 1), (21, 'B4', 2), (23, 'G4', 1)]   # 城の嘆き（ハの短調・3拍子）


def _c5_lead(m, inst, q, f, l, vel, pan=0.0, track='lead'):
    d = l * m.beat * 0.92
    if inst == 'rec': m.add(track, q, v_recorder(f, d, vel), pan=pan)
    elif inst == 'shawm': m.add(track, q, v_shawm(f, d, vel), pan=pan)
    elif inst == 'tpt': m.add(track, q, v_herald_trumpet(f, d, vel), pan=pan)
    elif inst == 'hg': m.add(track, q, v_hurdy_gurdy(f, d, vel, False), pan=pan)
    elif inst == 'sack': m.add(track, q, v_sackbut(f, d, vel), pan=pan)
    elif inst == 'viol': m.add(track, q, v_viol_consort([f], d, vel), pan=pan)


@song('bgm_battle_ch5_road')
def bgm_battle_ch5_road(p=None):
    """冒険の始まり（5章ステージ1〜2：王国の街道・国境の関所）：ホの短調・104・4拍子・28小節（約65秒）。2026-11-12 新しい作り方で作り直した。
    開発者「もう少しシリアスに。ちょっとポップすぎる」→ トの長調・112 からホの短調・104 へ。弾むテイバーとタンバリンをやめ、ネイカーと低い太鼓の落ち着いた歩みに。
    前の曲の「冒険の幕開け → 麦畑の街道 → 国境の関所で一瞬かげる → 一番大きく」の流れは残し、のどかさより、地に足のついた旅立ちの決意に
    【進行と感情】
      麦畑の街道 1〜8 i–♭VI–♭VII–i–i–♭VI–iv–V7：リュートの分散和音、ネイカーの歩み、ハーディ・ガーディが持続音とともに旋律、リコーダーが1オクターブ上で薄く
      旅立ち 9〜16  伝令のトランペットとサックバットが旋律を紋章のように、ヴィオール合奏の和音、テイバーは2・4拍だけ
      国境の関所 17〜20 iv–i–♭VI–V7：見張り塔のトランペットの合図、ネイカーが強く、パイプオルガン
      幕開け 21〜28 一番大きく：トランペット・サックバット・聖歌隊（o）・パイプオルガン、チェンバロが8分。B7 で頭へ
    【空間】リュートは左、チェンバロは右、ネイカーは左寄り、旋律は真ん中でピンポン・ディレイ、オルガンと聖歌隊は奥"""
    import make_bgm as OB
    A = ['Em', 'C', 'D', 'Em', 'Em', 'C', 'Am', 'B7']
    prog = A + A + ['Am', 'Em', 'C', 'B7'] + A
    mel = [r for r in C5R_MEL if r[0] < 28] + [(28, 'D#5', 2), (30, 'F#4', 1), (31, 'B4', 1)]   # 最後の小節を B7 に合わせる

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 8 else 1 if b < 16 else 2 if b < 20 else 3
        m.kick('kick', st, d_kick(0.75)); m.kick('kick', st + 2, d_kick(0.6))
        for q, hi in ((0, False), (1, True), (2, False), (3, True)): m.add('fx', st + q, p_nakers(0.4 if q % 2 == 0 else 0.25, hi), pan=-0.15)
        if sec in (1, 3):
            for q in (1, 3): m.add('fx', st + q, p_tabor(0.3), pan=0.1)
        if sec == 2:
            for q in (1.5, 3.5): m.add('fx', st + q, p_nakers(0.3, True), pan=-0.15)
            m.add('org1', st, v_pipe_organ(chord(cn, 3), 3.8 * m.beat, 0.4), pan=0.0)
            for q, k in ((0, 0), (0.75, 0), (1, 2), (2, 0)): m.add('lead', st + q, v_herald_trumpet(chord(cn, 4)[k], 0.6 * m.beat, 0.4), pan=0.3)
            m.add('fx', st, OB.timpani(chord(cn, 2)[0], 0.3))
        else:
            _c5_court(m, st, cf, cn, 0.85, True, sec == 3)
            if sec == 0: m.add('org2', st, v_sackbut(cf[0], 3.8 * m.beat, 0.25), pan=-0.2)
            if sec == 3: m.add('org1', st, v_pipe_organ(chord(cn, 3), 3.8 * m.beat, 0.35), pan=0.0); m.add('fx', st, OB.timpani(chord(cn, 2)[0], 0.25))
        if b == 0:
            for q, nn, l in mel:
                _c5_lead(m, 'hg', q, hz(nn), l, 0.45, -0.05); _c5_lead(m, 'rec', q, hz(nn) * 2, l, 0.22, 0.2)
                _c5_lead(m, 'tpt', 32 + q, hz(nn), l, 0.45, 0.15); _c5_lead(m, 'sack', 32 + q, hz(nn) / 2, l, 0.4, -0.2)
                _c5_lead(m, 'tpt', 80 + q, hz(nn), l, 0.5, 0.15); _c5_lead(m, 'sack', 80 + q, hz(nn) / 2, l, 0.4, -0.2)
                harm_cathedral(m, 'org2', 80 + q, hz(nn), chord(prog[20 + int(q // 4)]), l * m.beat * 0.95, 0.4, 'o')

    cfg = dict(padwave='saw', padcut=900, pad=0.0, leadwave='tri', lead=0.5, lead_dly=0.2, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], basswave='sq', bass=0.2, duck_bass=0.35,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.4, rev=(2.6, 4500), rev_level=1.4, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.5, pluck=0.6, fx=0.9, crash_bars=())
    cfg.update(p or {})
    m, x = image(104, 4, prog, [], cfg, extra)
    return m, _level_sections(m, x, [0, 8, 16, 20])


@song('bgm_battle_ch5_town')
def bgm_battle_ch5_town(p=None):
    """夜襲の冒険者たち（5章ステージ3〜4：宿場町の夜・冒険者ギルドの闘技場）：ホの短調・12/8（8分＝336、付点4分＝112）・28小節（60秒）。2026-11-12 新しい作り方で作り直した。
    開発者「もう少しシリアスに。ちょっとポップすぎる」→ タンバリンをやめ、リュートは弾まない刻みに、反撃は長調にせず短調のままトランペットと聖歌隊で力強く。
    前の曲の「夜襲を迎え撃つ → 旋律が高くなる → 闇にまぎれる → 反撃」の流れは残した
    【進行と感情】
      夜襲 1〜8     i–♭VI–iv–V7…：ネイカーとテイバーが駆け、リュートが付点の拍で重く、ショームとハーディ・ガーディが緊迫した旋律（付点4分が1拍）
      迎え撃つ 9〜16 伝令のトランペットが下で重なり、サックバット
      闇にまぎれる 17〜20 iv–i–iv–V7：太鼓が忍び足に、ハーディ・ガーディが低く忍び寄る、ヴィオール
      反撃 21〜28  短調のまま一番強く：トランペットとショームが旋律を1オクターブ上で、聖歌隊（o）、ティンパニ。B7 で頭へ
    【空間】リュートは左、旋律は真ん中でピンポン・ディレイ、ヴィオールと聖歌隊は奥、太鼓は前"""
    import make_bgm as OB
    A = ['Em', 'C', 'Am', 'B7', 'Em', 'C', 'D', 'B7']
    prog = A + A + ['Am', 'Em', 'Am', 'B7'] + A
    m1 = _to128(C5T_MEL)

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 8 else 1 if b < 16 else 2 if b < 20 else 3
        t = sorted(chord(cn, 3) + [chord(cn, 4)[0]])
        if sec == 2:
            m.kick('kick', st, d_kick(0.6))
            for q in (0, 3, 6, 9): m.add('fx', st + q, p_nakers(0.28 if q % 6 == 0 else 0.16, q % 6 != 0), pan=-0.15)
            for q in range(0, 12, 3): m.add('pluck', st + q, p_lute(t[(0, 2, 1, 3)[q // 3]], 0.3), pan=-0.4)
            m.add('org1', st, v_viol_consort(chord(cn, 2), 11.6 * m.beat, 0.5), pan=0.0)
            m.add('lead', st, v_hurdy_gurdy(chord(cn, 3)[1], 11.6 * m.beat, 0.4, True), pan=-0.1)
        else:
            for q in (0, 6): m.kick('kick', st + q, d_kick(0.7))
            for q in range(12):
                if q % 3 != 1: m.add('fx', st + q, p_nakers(0.32 if q % 6 == 0 else 0.15, q % 6 != 0), pan=-0.15)
            for q in (3, 9): m.add('fx', st + q, p_tabor(0.35), pan=0.1)
            for q in range(0, 12, 3): m.add('pluck', st + q, p_lute(t[(0, 2, 1, 3)[q // 3]], 0.42), pan=-0.4)   # 付点の拍で重く
            m.add('org1', st, v_viol_consort(chord(cn, 3), 11.6 * m.beat, 0.32), pan=0.0)
            if sec >= 1: m.add('org2', st, v_sackbut(cf[0], 5.6 * m.beat, 0.35), pan=-0.2); m.add('org2', st + 6, v_sackbut(cf[2], 5.6 * m.beat, 0.3), pan=-0.2)
            if sec == 3: m.add('fx', st, OB.timpani(chord(cn, 2)[0], 0.3))
        if b == 0:
            for q, nn, l in m1:
                _c5_lead(m, 'shawm', q, hz(nn), l, 0.45, 0.1); _c5_lead(m, 'hg', q, hz(nn), l, 0.3, -0.15)
                _c5_lead(m, 'shawm', 96 + q, hz(nn), l, 0.4, 0.1); _c5_lead(m, 'tpt', 96 + q, hz(nn) / 2, l, 0.4, 0.2)
                _c5_lead(m, 'tpt', 240 + q, hz(nn) * 2 if hz(nn) * 2 <= hz('G5') else hz(nn), l, 0.45, 0.15); _c5_lead(m, 'shawm', 240 + q, hz(nn), l, 0.35, -0.1)
                harm_cathedral(m, 'org2', 240 + q, hz(nn), chord(prog[20 + int(q // 12)]), l * m.beat * 0.95, 0.35, 'o')

    cfg = dict(padwave='saw', padcut=900, pad=0.0, leadwave='tri', lead=0.75, lead_dly=0.2, bass_pat=[(0, 2.8, 1), (3, 1.4, 1), (6, 2.8, 1), (9, 1.4, 1)], basswave='sq', bass=0.2, duck_bass=0.35,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.38, rev=(2.4, 4500), rev_level=1.4, dly_beats=3, org1=0.45, org2=0.45, orgd=0.5, pluck=0.6, fx=0.9, crash_bars=())
    cfg.update(p or {})
    m, x = image(336, 12, prog, [], cfg, extra)
    return m, _level_sections(m, x, [0, 8, 20], 12)   # 闇にまぎれる区切りは引きの所なので持ち上げない


@song('bgm_battle_ch5')
def bgm_battle_ch5(p=None):
    """白い城壁（5章の基本の曲・ステージ5〜8：王都の外壁・魔法学院の門・図書塔・騎士団の練兵場）：ニの短調・126・4拍子・32小節（61秒）。2026-11-12 新しい作り方で作り直した（イメージ B：荘厳）。
    前の曲（ニの短調・132）の「張りつめた行進（釜太鼓が休まず・チェンバロが16分・低いトランペットの警告）→ 旋律が高く → 学院の塔（心臓のような太鼓・チェンバロの不思議な節）→ 一番大きく」を残した
    【進行と感情】
      白い城壁 1〜8 i–♭VI–♭VII–V7–i–iv–♭VI–V7：ネイカーとティンパニが休まず、チェンバロが16分、低い伝令のトランペットとサックバットが警告の旋律、パイプオルガン
      王都 9〜16    ショームとハーディ・ガーディが旋律を高く、トランペットが下で
      学院の塔 17〜24 iv–i–♭VI–V7…：太鼓が心臓のように少なく、チェンバロが不思議な分散和音、聖歌隊が長く、ヴィオールの旋律
      白い城壁 25〜32 一番大きく：トランペット・サックバット・聖歌隊・オルガン。A7 で頭へ
    【空間】チェンバロは右、ネイカーは左寄り、旋律は真ん中でピンポン・ディレイ、オルガンと聖歌隊は奥"""
    import make_bgm as OB
    A = ['Dm', 'Bb', 'C', 'A7', 'Dm', 'Gm', 'Bb', 'A7']
    T = ['Gm', 'Dm', 'Bb', 'A7', 'Gm', 'Dm', 'Eb', 'A7']
    prog = A + A + T + A

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 8 else 1 if b < 16 else 2 if b < 24 else 3
        t = sorted(chord(cn, 4))
        if sec == 2:
            m.kick('kick', st, d_kick(0.75)); m.kick('kick', st + 0.75, d_kick(0.5))   # 心臓のように
            for i in range(8): m.add('pluck', st + i * 0.5, p_harpsichord(t[(0, 2, 1, 2, 0, 1, 2, 1)[i]] * (1 if i % 4 < 2 else 0.5), 0.35), pan=0.25)
            harm_cathedral(m, 'org2', st, chord(cn, 4)[1], chord(cn), 3.8 * m.beat, 0.35, 'o')
        else:
            for q in (0, 2): m.kick('kick', st + q, d_kick(0.85))
            for i in range(8): m.add('fx', st + i * 0.5, p_nakers(0.42 if i % 2 == 0 else 0.22, i % 2 == 1), pan=-0.15)
            m.add('fx', st, OB.timpani(chord(cn, 2)[0], 0.3))
            for i in range(16): m.add('pluck', st + i * 0.25, p_harpsichord(t[(0, 1, 2, 1)[i % 4]], 0.3 if i % 4 == 0 else 0.22), pan=0.25)
            m.add('org1', st, v_pipe_organ(chord(cn, 3), 3.8 * m.beat, 0.35), pan=0.0)
            for q in (1, 3): m.add('fx', st + q, p_tabor(0.3), pan=0.1)
        if b == 0:
            for q, nn, l in C5W_MEL:
                _c5_lead(m, 'tpt', q, hz(nn), l, 0.45, 0.15); _c5_lead(m, 'sack', q, hz(nn) / 2, l, 0.35, -0.2)
                _c5_lead(m, 'shawm', 32 + q, hz(nn), l, 0.4, 0.1); _c5_lead(m, 'hg', 32 + q, hz(nn), l, 0.3, -0.15); _c5_lead(m, 'tpt', 32 + q, hz(nn) / 2, l, 0.3, 0.2)
                _c5_lead(m, 'tpt', 96 + q, hz(nn), l, 0.5, 0.15); _c5_lead(m, 'sack', 96 + q, hz(nn) / 2, l, 0.4, -0.2)
                harm_cathedral(m, 'org2', 96 + q, hz(nn), chord(prog[24 + int(q // 4)]), l * m.beat * 0.95, 0.35)
            tower = [(64, 'D5', 4), (68, 'D5', 4), (72, 'D5', 4), (76, 'C#5', 4), (80, 'Bb4', 4), (84, 'A4', 4), (88, 'G4', 4), (92, 'A4', 4)]
            for q, nn, l in tower: _c5_lead(m, 'viol', q, hz(nn), l, 0.5, 0.0)   # 学院の塔：ヴィオールが長い音で静かに

    cfg = dict(padwave='saw', padcut=900, pad=0.0, leadwave='tri', lead=0.5, lead_dly=0.2, bass_pat=[(0, 0.9, 1), (1, 0.4, 1), (2, 0.9, 1), (3, 0.4, 1)], basswave='sq', bass=0.22, duck_bass=0.35,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.4, rev=(2.6, 4500), rev_level=1.4, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.5, pluck=0.6, fx=0.9, crash_bars=())
    cfg.update(p or {})
    m, x = image(126, 4, prog, [], cfg, extra)
    return m, _level_sections(m, x, [0, 8, 16, 24])


@song('bgm_battle_ch5_city')
def bgm_battle_ch5_city(p=None):
    """凱旋の讃歌（5章ステージ9：城下町の大通り）：変ロの長調・96・4拍子・24小節（60秒）。2026-11-12 新しい作り方で作り直した（イメージ A：豊かな王国）。
    英雄・兵・騎士を送り出し、勝って帰ることを願う。前の曲（変ロの長調・104）の「讃歌 → 高く続く → 祈り（ト短調へかげる）→ 凱旋を願って一番大きく」を残した
    【進行と感情】
      讃歌 1〜8     I–IV–V–I–vi–IV–ii–V：聖歌隊の4声とパイプオルガンが讃歌、テイバーとネイカーが前へ進み、城の鐘が祝福のように、伝令のトランペットが答える
      大通り 9〜16  トランペットとリコーダーが讃歌を高く、リュートとタンバリンの市場の賑わい、聖歌隊が下で
      祈り 17〜20   vi–IV–ii–V7/vi：太鼓が抜け、リコーダーが独りで無事を祈る、ヴィオール
      凱旋を願って 21〜24 讃歌の頭を全部で一番大きく。F7 で頭へ
    【空間】聖歌隊とオルガンは奥で大きく、鐘は真ん中の奥、トランペットは右寄り、リコーダーは左寄り、太鼓は前"""
    A = ['Bb', 'Eb', 'F', 'Bb', 'Gm', 'Eb', 'Cm', 'F']
    prog = A + A + ['Gm', 'Eb', 'Cm', 'D7'] + ['Bb', 'Eb', 'F', 'F7']

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 8 else 1 if b < 16 else 2 if b < 20 else 3
        if sec == 2:
            m.add('org1', st, v_viol_consort(chord(cn, 3), 3.8 * m.beat, 0.45), pan=0.0)
            m.kick('kick', st, d_kick(0.5))
        else:
            for q in (0, 2): m.kick('kick', st + q, d_kick(0.75))
            for q, v in ((0, 0.4), (1, 0.25), (2, 0.4), (2.5, 0.22), (3, 0.28)): m.add('fx', st + q, p_tabor(v), pan=0.1)
            for q, hi in ((0, False), (2, False)): m.add('fx', st + q, p_nakers(0.4, hi), pan=-0.15)
            m.add('org1', st, v_pipe_organ(chord(cn, 3), 3.8 * m.beat, 0.4), pan=0.0)
            if b % 4 == 0: m.add('fx', st, p_castle_bell(hz('Bb2'), 0.35), pan=0.0)
            if sec >= 1:
                _c5_court(m, st, cf, cn, 0.8, True, False)
                for q in (1, 3): m.add('fx', st + q, p_tambourine(0.28), pan=0.3)
            if sec == 0 and b % 2 == 1:
                for q, k in ((2, 0), (2.5, 1), (3, 2)): m.add('lead', st + q, v_herald_trumpet(chord(cn, 4)[k], 0.45 * m.beat, 0.35), pan=0.3)
        if b == 0:
            for q, nn, l in C5C_MEL:
                harm_cathedral(m, 'org2', q, hz(nn), chord(prog[int(q // 4)]), l * m.beat * 0.95, 0.55)
                _c5_lead(m, 'tpt', 32 + q, hz(nn) * 2 if hz(nn) * 2 <= hz('G5') else hz(nn), l, 0.4, 0.2); _c5_lead(m, 'rec', 32 + q, hz(nn), l, 0.35, -0.2)
                harm_cathedral(m, 'org2', 32 + q, hz(nn), chord(prog[8 + int(q // 4)]), l * m.beat * 0.95, 0.35)
                if q < 16:
                    harm_cathedral(m, 'org2', 80 + q, hz(nn), chord(prog[20 + int(q // 4)]), l * m.beat * 0.95, 0.55)
                    _c5_lead(m, 'tpt', 80 + q, hz(nn), l, 0.45, 0.2)
            for q, nn, l in ((64, 'D5', 3), (67, 'Bb4', 1), (68, 'G4', 2), (70, 'Bb4', 2), (72, 'C5', 3), (75, 'Eb5', 1), (76, 'D5', 2), (78, 'F#4', 2)): _c5_lead(m, 'rec', q, hz(nn), l, 0.5, -0.1)

    cfg = dict(padwave='saw', padcut=900, pad=0.0, leadwave='tri', lead=0.5, lead_dly=0.2, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], basswave='sq', bass=0.2, duck_bass=0.35,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.8, 4500), rev_level=1.4, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.5, pluck=0.6, fx=0.9, crash_bars=())
    cfg.update(p or {})
    m, x = image(96, 4, prog, [], cfg, extra)
    return m, _level_sections(m, x, [0, 8, 16, 20])


@song('bgm_battle_ch5_castle')
def bgm_battle_ch5_castle(p=None):
    """落ちゆく城門（5章ステージ10〜12：城門・王城の回廊・月見の塔）：ハの短調（和声的短音階）・3拍子・138・48小節（約63秒）。2026-11-12 新しい作り方で作り直した（イメージ B：悲壮）。
    城まで攻め込まれている悲壮な曲。前の曲（ニの短調・120）の「弔いの鐘・迫る太鼓 → 叫ぶように高く → 王城の回廊（太鼓が少なく、独りで嘆く）→ 一番悲壮に」を残し、王都の曲（ニの短調・4拍子）と分けるため調も拍子も変えた
    【進行と感情】
      弔い 1〜16    i–♭VI–iv–V7–i–iv–♭II–V7（ナポリの ♭II で悲しく）：弔いの鐘、ネイカーが1拍目に重く、チェンバロが刻み、ヴィオール合奏が嘆きの旋律 → 9小節目からサックバットと聖歌隊が重なる
      叫び 17〜32   伝令のトランペットとショームが叫ぶように高く、ヴィオールが下で、パイプオルガン
      回廊 33〜40   太鼓が抜け、鐘が遠く、リコーダーが独りで嘆く
      落城 41〜48   一番悲壮に：全部で嘆きの旋律、鐘が毎小節。G7 で頭へ
    【空間】鐘は奥で長く、ヴィオールは真ん中、トランペットは右寄り、チェンバロは右、ネイカーは左寄り"""
    A = ['Cm', 'Ab', 'Fm', 'G7', 'Cm', 'Fm', 'Db', 'G7']
    prog = A * 6
    def at(base): return [(base + q, nn, l) for q, nn, l in C5K_MEL]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 16 else 1 if b < 32 else 2 if b < 40 else 3
        if sec == 2:
            if b % 4 == 0: m.add('fx', st, p_castle_bell(hz('C3'), 0.25), pan=0.0)
            m.add('org1', st, v_viol_consort(chord(cn, 3), 2.9 * m.beat, 0.3), pan=0.0)
        else:
            m.kick('kick', st, d_kick(0.85))
            m.add('fx', st, p_nakers(0.5, False), pan=-0.15); m.add('fx', st + 2, p_nakers(0.3, True), pan=-0.15)
            t = sorted(chord(cn, 4))
            for i in range(6): m.add('pluck', st + i * 0.5, p_harpsichord(t[(0, 1, 2, 1, 2, 1)[i]], 0.28 if i % 2 == 0 else 0.2), pan=0.25)
            if b % (2 if sec == 3 else 4) == 0: m.add('fx', st, p_castle_bell(hz('C3'), 0.35), pan=0.0)
            if sec >= 1: m.add('org1', st, v_pipe_organ(chord(cn, 3), 2.9 * m.beat, 0.35), pan=0.0)
            else: m.add('org1', st, v_viol_consort(chord(cn, 3), 2.9 * m.beat, 0.25), pan=0.0)
        if b == 0:
            for base in (0, 24):
                for q, nn, l in at(base): _c5_lead(m, 'viol', q, hz(nn), l, 0.5, 0.0)
            for q, nn, l in at(24):
                _c5_lead(m, 'sack', q, hz(nn) / 2, l, 0.35, -0.2); harm_cathedral(m, 'org2', q, hz(nn), chord(prog[int(q // 3)]), l * m.beat * 0.95, 0.35, 'o')
            for base in (48, 72):
                for q, nn, l in at(base):
                    _c5_lead(m, 'tpt', q, hz(nn), l, 0.45, 0.15); _c5_lead(m, 'shawm', q, hz(nn), l, 0.3, -0.1); _c5_lead(m, 'viol', q, hz(nn) / 2, l, 0.3, 0.0)
            for q, nn, l in at(96): _c5_lead(m, 'rec', q, hz(nn), l, 0.5, -0.1)
            for q, nn, l in at(120):
                _c5_lead(m, 'tpt', q, hz(nn), l, 0.45, 0.15); _c5_lead(m, 'viol', q, hz(nn), l, 0.4, 0.0); _c5_lead(m, 'sack', q, hz(nn) / 2, l, 0.35, -0.2)
                harm_cathedral(m, 'org2', q, hz(nn), chord(prog[int(q // 3)]), l * m.beat * 0.95, 0.4, 'o')

    cfg = dict(padwave='saw', padcut=900, pad=0.0, leadwave='tri', lead=0.5, lead_dly=0.2, bass_pat=[(0, 2.6, 1)], basswave='sq', bass=0.22, duck_bass=0.35,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.8, 4500), rev_level=1.4, dly_beats=1.5, org1=0.45, org2=0.45, orgd=0.5, pluck=0.6, fx=0.9, crash_bars=())
    cfg.update(p or {})
    m, x = image(138, 3, prog, [], cfg, extra)
    return m, _level_sections(m, x, [0, 16, 32, 40], 3)


# ━━━━━━━━━━ 5章ステージ4（冒険者ギルドの闘技場）のボス「冒険者パーティ」の試作（2026-11-12）━━━━━━━━━━
# 木の柵の闘技場。4人の歴戦の冒険者（剣士を倒せば勝ち）：剣士（疾風の剣）・魔法使い（業火の杖）・僧侶（聖者の錫杖）・重装（ドワーフ。不動の大盾）
# 4人それぞれに楽器を1つずつ：剣士＝疾風の剣（p_gale_sword。速い刃の「ヒュッ」と短い刃の鳴り）／魔法使い＝業火（p_fire_burst。低く燃え上がる「ボウッ」）／
#   僧侶＝癒しの祈りの声（v_cleric_voice。澄んだ女声の祈り・E5 まで）／重装＝不動の大盾（p_great_shield。重い鉄の盾を地に突き立てる「ガン」）
# ボスの決まり：1小節目から全部・緊張の刻み・相対的に高い楽器（伝令のトランペット）・5度ずつ巡る和音とナポリ・旋律は3つ・後半で1音上・一度きりの音は無し・引く所と押す所。
# 道中の「夜襲の冒険者たち」（ホの短調・12/8）と拍子・調を変える
def p_gale_sword(vel=1.0):
    """疾風の剣：速く振る刃の「ヒュッ」と、短い刃の鳴り（金属は低く短く）"""
    n = int(0.25 * SR); t = np.arange(n) / SR
    sw = np.exp(-((t - 0.05) / 0.025) ** 2)
    x = bp(noise(n), 500, 1800) * sw * 0.7 + np.sin(2 * np.pi * 560 * t) * np.exp(-np.clip(t - 0.06, 0, None) / 0.05) * (t > 0.06) * 0.35
    return tame(lowpass(x, 2200, 0.7), 6) * vel


def p_fire_burst(vel=1.0):
    """業火：低く燃え上がる「ボウッ」（高い所は削り、0.5秒で消える）"""
    n = int(0.6 * SR); t = np.arange(n) / SR
    env = np.clip(t / 0.06, 0, 1) * np.exp(-t / 0.18)
    x = lowpass(noise(n), 500, 1.2) * env * 0.8 + np.sin(2 * np.pi * np.cumsum(90 * (1 - 0.5 * np.clip(t / 0.4, 0, 1))) / SR) * env * 0.6
    return tame(x, 6) / (np.abs(x).max() + 1e-9) * vel


def v_cleric_voice(f, dur, vel=1.0):
    """癒しの祈りの声：僧侶の澄んだ女声の祈り（a。ゆっくり揺れる・E5 まで）"""
    while f > hz('E5'): f /= 2
    n = int((dur + 0.5) * SR); t = np.arange(n) / SR
    vib = 1 + 0.006 * np.sin(2 * np.pi * 5.2 * t) * np.clip((t - 0.3) / 0.4, 0, 1)
    x = saw(f * vib, n) * 0.8 + saw(f * vib * 1.003, n) * 0.2
    y = bp(x, 650, 1050) + bp(x, 1100, 1500) * 0.45 + lowpass(x, 300, 0.7) * 0.25
    y = tame(lowpass(y, 2300, 0.7), 7) * adsr(n, 0.15, 0.3, 0.9, 0.4, dur)
    return y / (np.abs(y).max() + 1e-9) * vel


def p_great_shield(vel=1.0):
    """不動の大盾：重い鉄の大盾を地に突き立てる「ガン」（低い鉄の鳴りと、地の響き）"""
    n = int(0.8 * SR); t = np.arange(n) / SR
    x = sum(np.sin(2 * np.pi * f * t) * np.exp(-t / d) * a for f, d, a in ((118, 0.25, 1.0), (176, 0.15, 0.6), (283, 0.07, 0.35), (431, 0.04, 0.2)))
    x += np.sin(2 * np.pi * np.cumsum(55 * (1 + np.exp(-t / 0.01))) / SR) * np.exp(-t / 0.15) * 0.7 + bp(noise(n), 300, 1200) * np.exp(-t / 0.01) * 0.4
    return tame(lowpass(np.tanh(x * 1.2), 2000, 0.7), 6) * vel


def _c5b_layers(m, q, f, l, k=1.0):
    """冒険者たちの旋律を3つで重ねる：伝令のトランペット（相対的に高い）・ヴィオール（真ん中）・サックバット（1オクターブ下）"""
    d = l * m.beat * 0.95
    m.add('lead', q, v_herald_trumpet(f, d, 0.45 * k), pan=0.15)
    m.add('org1', q, v_viol_consort([f], d, 0.4 * k), pan=0.0)
    m.add('org2', q, v_sackbut(f / 2, d, 0.4 * k), pan=-0.25)


def _party_cue(m, st, who, cf, v=1.0):
    """4人の一手：0 重装の盾 → 1 剣士の連撃 → 2 魔法使いの業火 → 3 僧侶の癒し"""
    if who == 0: m.add('fx', st, p_great_shield(0.6 * v), pan=-0.2)
    elif who == 1:
        for i, q in enumerate((2, 2.25, 2.5, 3, 3.25)): m.add('fx', st + q, p_gale_sword((0.35 + 0.05 * i) * v), pan=(-0.5, 0.5)[i % 2])
    elif who == 2:
        for q in (1.5, 3): m.add('fx', st + q, p_fire_burst(0.45 * v), pan=0.3)
    else: m.add('pluck', st, v_cleric_voice(cf[1] * 2, 3.8 * m.beat, 0.35 * v), pan=0.35)


C5B_MEL = [(0, 'A4', 1), (1, 'E5', 1), (2, 'D5', .5), (2.5, 'C5', .5), (3, 'B4', 1), (4, 'A4', 1.5), (5.5, 'F4', .5), (6, 'D5', 2), (8, 'B4', 1), (9, 'D5', 1), (10, 'G5', 1), (11, 'F5', 1),
           (12, 'E5', 2), (14, 'C5', 1), (15, 'G4', 1), (16, 'A4', 1), (17, 'C5', 1), (18, 'F5', 1.5), (19.5, 'E5', .5), (20, 'D5', 1), (21, 'B4', 1), (22, 'F5', 2),
           (24, 'E5', 1), (25, 'G#4', 1), (26, 'B4', 1), (27, 'D5', 1), (28, 'D5', 2), (30, 'Bb4', 1), (31, 'F5', 1)]   # 歴戦の冒険者たちの旋律（イの短調）


@song('sketch_ch5_party_a')
def sketch_ch5_party_a(p=None):
    """A 歴戦の連携：イの短調→ロの短調・152・4拍子・16小節（約25秒）。1小節ごとに4人が順に一手：重装の盾（1小節目）→ 剣士の連撃（2）→ 魔法使いの業火（3）→ 僧侶の癒し（4）、それを4回。
    ネイカーとテイバーが駆け、緊張の刻み、チェンバロが16分。旋律は伝令のトランペット・ヴィオール・サックバットの3つ
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    P = list(P_AMIN)
    prog = P + [_tpc(c, 2) for c in P]
    mel = C5B_MEL + [(32 + q, _tpn(nn, 2), l) for q, nn, l in C5B_MEL]
    tens = (prog[0], prog[6], prog[8], prog[14])

    def extra(m, b, st, cf, cn):
        for q in (0, 1.5, 2.5): m.kick('kick', st + q, d_kick(0.85 if q == 0 else 0.7))
        for i in range(8): m.add('fx', st + i * 0.5, p_nakers(0.38 if i % 2 == 0 else 0.18, i % 2 == 1), pan=-0.15)
        for q in (1, 3): m.add('fx', st + q, p_tabor(0.35), pan=0.1)
        t = sorted(chord(cn, 4))
        for i in range(16): m.add('pluck', st + i * 0.25, p_harpsichord(t[(0, 1, 2, 1)[i % 4]], 0.22), pan=0.25)
        _boss_ostinato(m, st, cf, 1.0, cn in tens)
        _party_cue(m, st, b % 4, cf)
        if b == 0:
            for q, nn, l in mel: _c5b_layers(m, q, hz(nn), l, 1.0 if q < 32 else 1.1)

    cfg = dict(padwave='saw', padcut=1000, pad=0.22, duck_pad=0.5, leadwave='tri', lead=0.5, lead_dly=0.2, bass_pat=[(0, 0.6, 1), (0.75, 0.6, 1), (1.5, 0.9, 1), (2.5, 0.9, 1), (3.25, 0.6, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.4, rev=(2.4, 4500), rev_level=1.4, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.35, pluck=0.6, fx=0.8, crash_bars=())
    cfg.update(p or {})
    return image(152, 4, prog, [], cfg, extra)


@song('sketch_ch5_party_b')
def sketch_ch5_party_b(p=None):
    """B 疾風の剣士：ニの短調→ホの短調・172・4拍子・16小節（約22秒）。倒せば勝ちの剣士が主役：疾風の剣が16分で左右に切り込み続け、緊張の刻みが駆ける。
    重装の盾が2小節ごとに前を固め、魔法使いの業火が句の終わりに、僧侶の祈りの声が上で長く支える。旋律は伝令のトランペット・ヴィオール・サックバットの3つ
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    P = [_tpc(c, 5) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _tp(C5B_MEL, 5 - 12)
    mel = m1 + [(32 + q, _tpn(nn, 2), l) for q, nn, l in m1]
    tens = (prog[0], prog[6], prog[8], prog[14])

    def extra(m, b, st, cf, cn):
        for q in (0, 2): m.kick('kick', st + q, d_kick(0.85))
        for q in (1, 3): m.add('fx', st + q, p_tabor(0.4), pan=0.1)
        for i, q in enumerate((0.5, 0.75, 1.5, 2.5, 2.75, 3.5)): m.add('fx', st + q, p_gale_sword(0.32 if i % 3 else 0.42), pan=(-0.55, 0.55)[i % 2])
        _boss_ostinato(m, st, cf, 1.0, cn in tens)
        if b % 2 == 0: m.add('fx', st, p_great_shield(0.55), pan=-0.2)
        if b % 4 == 3: m.add('fx', st + 3, p_fire_burst(0.5), pan=0.3)
        if b % 2 == 0: m.add('pluck', st, v_cleric_voice(cf[2] * 2, 7.6 * m.beat, 0.3), pan=0.35)
        if b == 0:
            for q, nn, l in mel: _c5b_layers(m, q, hz(nn), l, 1.0 if q < 32 else 1.1)

    cfg = dict(padwave='saw', padcut=1000, pad=0.22, duck_pad=0.5, leadwave='tri', lead=0.5, lead_dly=0.2, bass_pat=[(0, 0.9, 1), (1, 0.4, 1), (2, 0.9, 1), (3, 0.4, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.4, rev=(2.4, 4500), rev_level=1.4, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.35, pluck=0.6, fx=0.8, crash_bars=())
    cfg.update(p or {})
    return image(172, 4, prog, [], cfg, extra)


@song('sketch_ch5_party_c')
def sketch_ch5_party_c(p=None):
    """C 不動の陣：トの短調→イの短調・3拍子・156・24小節（約28秒）。重装の大盾が1拍目に地を打つ重い3拍子。盾の後ろから魔法使いの業火（2拍目）、剣士が3拍目に切り込み、
    僧侶の祈りの声が4小節ごとに癒す。旋律は伝令のトランペット・ヴィオール・サックバットの3つ（4拍子の旋律を、1拍目を長く伸ばして3拍子に）
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ。1つの和音を3小節ずつ）／ 13小節目から1音上"""
    P = [_tpc(c, -2) for c in P_AMIN]
    P2 = [_tpc(c, 2) for c in P]
    prog = [c for c in P for _ in range(3)][:12] + [c for c in P2 for _ in range(3)][:12]
    rows = [[(nn, l * 1.5) for q, nn, l in C5B_MEL if 4 * k <= q < 4 * k + 4] for k in range(8)]   # 1小節（4拍）を2小節（6拍）に
    mel = []
    q0 = 0
    for k in range(8):
        for nn, l in rows[k]: mel.append((q0, _tpn(nn, -2), l)); q0 += l
    mel = [r for r in mel if r[0] < 36] + [(36 + q, _tpn(nn, 2), l) for q, nn, l in [r for r in mel if r[0] < 36]]
    tens = (P[0], P[6], P2[0], P2[6])

    def extra(m, b, st, cf, cn):
        m.kick('kick', st, d_kick(0.9)); m.add('fx', st, p_great_shield(0.5), pan=-0.2)
        m.add('fx', st + 1, p_nakers(0.3, True), pan=-0.15)
        if b % 2 == 0: m.add('fx', st + 1, p_fire_burst(0.4), pan=0.3)
        m.add('fx', st + 2, p_gale_sword(0.4), pan=(-0.5, 0.5)[b % 2]); m.add('fx', st + 2.5, p_gale_sword(0.3), pan=(0.5, -0.5)[b % 2])
        _boss_ostinato(m, st, cf, 1.0, cn in tens, n=12, step=0.25, acc=(0, 3, 6, 8, 10), nb=(11,))
        if b % 4 == 0: m.add('pluck', st, v_cleric_voice(cf[1] * 2, 11.5 * m.beat, 0.3), pan=0.35)
        if b == 0:
            for q, nn, l in mel: _c5b_layers(m, q, hz(nn), l, 1.0 if q < 36 else 1.1)

    cfg = dict(padwave='saw', padcut=1000, pad=0.22, duck_pad=0.5, leadwave='tri', lead=0.5, lead_dly=0.2, bass_pat=[(0, 2.6, 1)], basswave='sq', bass=0.24, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.4, rev=(2.4, 4500), rev_level=1.4, dly_beats=1.5, org1=0.45, org2=0.45, orgd=0.35, pluck=0.6, fx=0.8, crash_bars=())
    cfg.update(p or {})
    return image(156, 3, prog, [], cfg, extra)


def p_crowd_shout(dur=1.6, vel=1.0, seed=0):
    """闘技場の観衆が沸く「ワー」：大勢の声（音の高さのある声を重ねる。雑音にはしない）。ふくらんで消える"""
    r = np.random.default_rng(seed)
    n = int((dur + 0.3) * SR); t = np.arange(n) / SR
    x = np.zeros(n)
    for i in range(14):
        f = r.uniform(140, 330) * (1 + 0.04 * np.clip(t / 0.3, 0, 1))
        d0 = r.uniform(0, 0.12)
        e = np.clip((t - d0) / 0.25, 0, 1) * np.exp(-np.clip(t - d0 - 0.4, 0, None) / (dur * 0.5))
        x += saw(f * (1 + 0.01 * np.sin(2 * np.pi * r.uniform(4, 7) * t)), n) * e
    y = bp(x, 500, 1200) + bp(x, 1200, 2000) * 0.3 + lowpass(x, 300, 0.7) * 0.2
    y = lowpass(y, 2200, 0.7)
    return y / (np.abs(y).max() + 1e-9) * vel


@song('bgm_boss_ch5_s4')
def bgm_boss_ch5_s4(p=None):
    """歴戦の連携（5章ステージ4・冒険者ギルドの闘技場のボス「冒険者パーティ」。5章で最初のボスで、4人のステージ）：ニの短調→ホの短調・138・4拍子・36小節（約63秒）。2026-11-12。
    開発者「高火力の魔法使い、牽制する剣士、重鎮の重装タンク、冷静な僧侶の連携の戦い感を。初めてのボスが4人なので、冒険者らしい頼り甲斐のある曲に」→ 4人それぞれに曲の中の役目を持たせた：
      重装（重鎮のタンク）＝曲の土台：サックバットの重い低音の歩み・毎小節の不動の大盾・ネイカーの揺るがない4分。ずっと支える
      剣士（牽制）＝旋律の隙間に、ショームの素早い切り込み（16分）と疾風の剣を差し込んで揺さぶる
      魔法使い（高火力）＝4小節ごとにチェンバロの駆け上がりで詠唱し、句の終わりに業火・金管の和音・聖歌隊の大きな一撃（曲の中でくり返す）
      僧侶（冷静）＝一番上で、癒しの祈りの声とパイプオルガンが長く静かに支え続ける
    主題は伝令のトランペット（相対的に高い楽器）とヴィオールとサックバットの3つで、頼れる英雄らしく堂々と。和音はぶつけない（刻みも根音と1オクターブ上だけ）
    【ボスの入り】1小節目から全部（重装の土台・緊張の刻み・主題の頭）。道中の「夜襲の冒険者たち」（ホの短調・12/8）と拍子も調も違う。一度きりの音は入れない
    【進行と感情】
      集結 1〜4      i–i–♭VI–V7：重装の土台が始まり、トランペットが主題の頭、僧侶の声
      連携 5〜12     i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）：主題、旋律の隙間に剣士の切り込み、8小節目に魔法使いの一撃
      牽制 13〜16    ♭VI–iv–♭VI–V7：太鼓が軽くなり（少し引く）、剣士のショームが16分で左右に駆け、疾風の剣、僧侶の声が上で冷静に
      詠唱 17〜20    iv–♭VI–♭VII–V7：チェンバロの駆け上がりと聖歌隊がふくらみ、ティンパニの連打、20小節目に業火の三連撃
      総力 21〜28    1音上（ホの短調）。主題を全員で、剣士の切り込み、重装の盾が強く
      頂 29〜36      ホの短調の頂：主題にヴィオールが重なり、魔法使いの一撃が4小節ごと、聖歌隊。最後は A7（ニの短調の V）で頭へ
    【空間】重装（サックバット・盾・ネイカー）は真ん中の前で重く、剣士（ショーム・剣）は左右に飛び、魔法使い（チェンバロ・業火・聖歌隊）は右寄りで大きく、僧侶（声・オルガン）は奥の上、トランペットは真ん中でピンポン・ディレイ
    【臨場感】開発者「なんか足りない。ボスらしい臨場感を」→ 闘技場の観衆の「ワー」（区切りの頭と魔法使いの一撃）・高い弦のトレモロが4小節ごとにふくらむ・区切りの前のティンパニの連打・16と36小節目に皆で打つ
    【4人の楽器】疾風の剣・業火・癒しの祈りの声・不動の大盾"""
    import make_bgm as OB
    P = [_tpc(c, 5) for c in P_AMIN]
    P2 = [_tpc(c, 2) for c in P]
    prog = ['Dm', 'Dm', 'Bb', 'A7'] + P + ['Bb', 'Gm', 'Bb', 'A7'] + ['Gm', 'Bb', 'C', 'A7'] + P2 + P2[:7] + ['A7']
    m1 = _tp(C5B_MEL, 5 - 12)
    head = [r for r in m1 if r[0] < 8]
    mel = [(q, nn, l) for q, nn, l in head] + [(16 + q, nn, l) for q, nn, l in m1] + [(80 + q, _tpn(nn, 2), l) for q, nn, l in m1] + [(112 + q, _tpn(nn, 2), l) for q, nn, l in m1 if q < 28]

    def mage_hit(m, q, cn, v=1.0):
        m.add('fx', q + 0.1, p_crowd_shout(1.4, 0.18 * v, int(q)), pan=0.0)   # 観衆が沸く
        m.add('fx', q, p_fire_burst(0.55 * v), pan=0.3); _brass_chord(m, q, chord(cn, 2), 0.8 * m.beat, 0.4 * v)
        harm_cathedral(m, 'org2', q, chord(cn, 4)[0], chord(cn), 0.9 * m.beat, 0.45 * v, 'a'); m.add('fx', q, OB.timpani(chord(cn, 2)[0], 0.45 * v))

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2 if b < 16 else 3 if b < 20 else 4 if b < 28 else 5
        light = sec == 2
        # 重装：土台（サックバットの重い歩み・大盾・ネイカーの4分）
        m.kick('kick', st, d_kick(0.85)); m.kick('kick', st + 2, d_kick(0.7 if not light else 0.5))
        for q in range(4): m.add('fx', st + q, p_nakers((0.4 if q % 2 == 0 else 0.25) * (0.7 if light else 1.0), q % 2 == 1), pan=-0.05)
        m.add('fx', st, p_great_shield((0.55 if b % 2 == 0 else 0.35) * (1.2 if sec >= 4 else 1.0) * (0.6 if light else 1.0)), pan=0.0)
        for q, k, l in ((0, 0, 1.4), (1.5, 2, 0.9), (2.5, 0, 1.4)): m.add('org2', st + q, v_sackbut(cf[k], l * m.beat, 0.45 if not light else 0.3), pan=-0.05)
        if not light:
            for q in (1, 3): m.add('fx', st + q, p_tabor(0.32), pan=0.1)
        _boss_ostinato(m, st, cf, 0.55 if not light else 0.4, False)
        # 剣士：牽制（隙間に16分の切り込みと疾風の剣）
        t = sorted(chord(cn, 4) + [chord(cn, 5)[0]])
        if light or (b % 2 == 1 and sec in (1, 4, 5)):
            run = range(16) if light else range(10, 16)
            for i in run: m.add('lead', st + i * 0.25, v_shawm(t[(0, 1, 2, 3, 2, 1)[i % 6]], 0.2 * m.beat, 0.28 if i % 2 == 0 else 0.2), pan=(-0.5, 0.5)[(i // 2) % 2])
            for q in ((1.75, 3.75) if not light else (0.75, 1.75, 2.75, 3.75)): m.add('fx', st + q, p_gale_sword(0.38), pan=(-0.55, 0.55)[int(q) % 2])
        # 魔法使い：高火力（チェンバロの駆け上がり → 業火・金管・聖歌隊の一撃）
        if sec == 3:
            for i in range(16): m.add('pluck', st + i * 0.25, p_harpsichord(t[i % 4] * (1 if i < 8 else 2) if t[i % 4] * 2 <= hz('G5') or i < 8 else t[i % 4], 0.2 + 0.015 * i), pan=0.35)
            harm_cathedral(m, 'org2', st, chord(cn, 4)[1], chord(cn), 3.8 * m.beat, 0.25 + 0.06 * (b - 16), 'a')
            for i in range(8): m.add('fx', st + 2 + i * 0.25, OB.timpani(chord(cn, 2)[0], 0.08 + 0.03 * i + 0.03 * (b - 16)))
            if b == 19:
                for q in (2, 2.67, 3.33): mage_hit(m, st + q, cn, 0.9)
        elif (b % 4 == 3 and sec in (1, 4)) or (sec == 5 and b % 4 == 3 and b != 35):
            for i in range(8): m.add('pluck', st + i * 0.25, p_harpsichord(t[i % 4], 0.22 + 0.02 * i), pan=0.35)
            mage_hit(m, st + 3, cn)
        # 臨場感（2026-11-12 開発者「なんか足りない。ボスらしい臨場感を」）：闘技場の観衆・高い弦のトレモロ・区切りの前のティンパニの連打・止まる所
        if b in (0, 4, 20, 28): m.add('fx', st, p_crowd_shout(2.4, 0.2, b), pan=0.0)
        hi = [f * 4 if f * 4 <= hz('G5') else f * 2 for f in (cf[1], cf[2])]
        for j_, f_ in enumerate(hi): m.add('pluck', st, OB.tremolo(f_, 3.9 * m.beat, 0.06 + 0.04 * (b % 4) if not light else 0.08), pan=(-0.5, 0.5)[j_])
        if b in (3, 11, 27):
            for i in range(8): m.add('fx', st + 2 + i * 0.25, OB.timpani(chord(cn, 2)[0], 0.1 + 0.05 * i))
        if b in (15, 35): _all_strike_c4(m, st + 3, cn, 0.8)
        # 僧侶：冷静（一番上で長い祈りの声とオルガン）
        if b % 2 == 0: m.add('pluck', st, v_cleric_voice(cf[2] * 2 if cf[2] * 2 <= hz('E5') else cf[2], 7.6 * m.beat, 0.3), pan=0.4)
        m.add('org1', st, v_pipe_organ(chord(cn, 3), 3.8 * m.beat, 0.22), pan=0.0)
        if b == 0:
            for q, nn, l in mel: _c5b_layers(m, q, hz(nn), l, 1.0 if q < 80 else 1.1 if q < 112 else 1.2)
            for q, nn, l in [r for r in m1 if r[0] < 28]: m.add('org1', 112 + q, v_viol_consort([hz(_tpn(nn, 2 + 12)) if hz(_tpn(nn, 2 + 12)) <= hz('D5') else hz(_tpn(nn, 2))], l * m.beat * 0.95, 0.35), pan=0.2)

    cfg = dict(padwave='saw', padcut=1000, pad=0.2, duck_pad=0.5, leadwave='tri', lead=0.5, lead_dly=0.2, bass_pat=[(0, 1.4, 1), (1.5, 0.9, 1), (2.5, 1.4, 1)], basswave='sq', bass=0.2, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.4, rev=(2.4, 4500), rev_level=1.4, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.35, pluck=0.6, fx=0.8, crash_bars=())
    cfg.update(p or {})
    m, x = image(138, 4, prog, [], cfg, extra)
    x = _level_sections(m, x, [0, 4, 12, 16, 20, 28])
    return m, _section_gain(m, x, [(12, 16, -2.0), (28, 36, 1.0)])   # 牽制は少し引き、頂は押す


# ━━━━━━━━━━ 5章ステージ8（騎士団の練兵場）のボス「騎士団長」＋騎士の隊列＋学院の術士の試作（2026-11-12）━━━━━━━━━━
# 開発者：「国民から尊敬される団長。この人ならこの怪物を倒せるだろうと期待されているのと、団長自身も命を賭してでも国を守る覚悟を持っている。そんな曲に」
# 団長だけの楽器：団長のホルン（v_commander_horn。温かく誇り高い独奏のホルン＝団長自身の声・E5 まで）・民の讃歌（v_people_hymn。大勢の国民がそろって歌う素朴な声＝期待）・
#   団長の騎槍（p_lance。重い突きの「ズン」と短い穂先の鳴り）・軍馬の蹄（p_hoof。騎士の隊列の駆け足）
# ボスの決まり：1小節目から全部・緊張の刻み（ぶつけない）・相対的に高い楽器（伝令のトランペット）・5度ずつ巡る和音とナポリ・旋律は3つ・後半で1音上・一度きりの音は無し・引く所と押す所
# 道中の「白い城壁」（ニの短調・126・4拍子）とテンポ・拍子・調を変える
def v_commander_horn(f, dur, vel=1.0):
    """団長のホルン：温かく誇り高い独奏のホルン。ゆっくりふくらみ、深く鳴る（E5 まで）"""
    while f > hz('E5'): f /= 2
    n = int((dur + 0.4) * SR); t = np.arange(n) / SR
    env = adsr(n, 0.06, 0.3, 0.9, 0.3, dur)
    g = f * (1 + 0.004 * np.sin(2 * np.pi * 4.8 * t) * np.clip((t - 0.3) / 0.4, 0, 1))
    x = saw(g, n) * 0.6 + np.sin(2 * np.pi * np.cumsum(g) / SR) * 0.6
    y = lowpass(x, 500 + 900 * env, 0.8) * env
    return tame(y, 6) / (np.abs(y).max() + 1e-9) * vel


def v_people_hymn(f, dur, vel=1.0, seed=0):
    """民の讃歌：大勢の国民がそろって歌う素朴な声（男女。少しずつ音程と歌い出しがずれ、聖歌隊より飾らない）。D5 まで"""
    while f > hz('D5'): f /= 2
    r = np.random.default_rng(seed)
    n = int((dur + 0.5) * SR); t = np.arange(n) / SR
    x = np.zeros(n)
    for i in range(12):
        ff = f * (0.5 if i % 3 == 0 else 1.0) * 2 ** (r.uniform(-12, 12) / 1200)
        d0 = r.uniform(0, 0.05)
        e = np.clip((t - d0) / 0.2, 0, 1)
        x += saw(ff * (1 + 0.005 * np.sin(2 * np.pi * r.uniform(4, 6) * t + i)), n) * e
    y = bp(x, 550, 1000) + bp(x, 1000, 1500) * 0.4 + lowpass(x, 300, 0.7) * 0.3
    y = tame(lowpass(y, 2200, 0.7), 7) * adsr(n, 0.15, 0.3, 0.9, 0.35, dur)
    return y / (np.abs(y).max() + 1e-9) * vel


def p_lance(vel=1.0):
    """団長の騎槍：重い騎槍の突きの「ズン」と、短く低めの穂先の鳴り"""
    n = int(0.6 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * np.cumsum(70 * (1 + 0.8 * np.exp(-t / 0.015))) / SR) * np.exp(-t / 0.15)
    x += bp(noise(n), 400, 1500) * np.exp(-((t - 0.02) / 0.02) ** 2) * 0.5 + np.sin(2 * np.pi * 480 * t) * np.exp(-t / 0.06) * 0.2
    return tame(lowpass(np.tanh(x * 1.3), 2200, 0.7), 6) * vel


def p_hoof(vel=1.0):
    """軍馬の蹄：土を蹴る低い「ドッ」（短く）"""
    n = int(0.15 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * np.cumsum(110 * (1 + 0.5 * np.exp(-t / 0.006))) / SR) * np.exp(-t / 0.035) + lowpass(noise(n), 900, 0.7) * np.exp(-t / 0.01) * 0.3
    return tame(x, 6) / 1.3 * vel


def _gallop(m, st, beats=4, v=1.0, pan=-0.2):
    """騎士の隊列の駆け足（タタ・タン）"""
    for k in range(beats):
        for dq, a in ((0, 0.5), (0.25, 0.35), (0.5, 0.6)): m.add('fx', st + k + dq, p_hoof(a * v), pan=pan)


def _c5l_layers(m, q, f, l, k=1.0):
    """団長の旋律を3つで：団長のホルン（真ん中・前）・伝令のトランペット（1オクターブ上・相対的に高い）・サックバット（1オクターブ下）"""
    d = l * m.beat * 0.95
    m.add('lead', q, v_commander_horn(f, d, 0.55 * k), pan=0.0)
    m.add('org2', q, v_herald_trumpet(f * 2 if f * 2 <= hz('G5') else f, d, 0.28 * k), pan=0.2)
    m.add('org2', q, v_sackbut(f / 2, d, 0.35 * k), pan=-0.25)


C5L_MEL = [(0, 'E4', 1.5), (1.5, 'A4', .5), (2, 'C5', 1), (3, 'B4', 1), (4, 'A4', 2), (6, 'F4', 1), (7, 'A4', 1), (8, 'B4', 1.5), (9.5, 'D5', .5), (10, 'G5', 1), (11, 'F5', 1),
           (12, 'E5', 3), (15, 'C5', 1), (16, 'C5', 1.5), (17.5, 'F5', .5), (18, 'E5', 1), (19, 'C5', 1), (20, 'D5', 1.5), (21.5, 'B4', .5), (22, 'F5', 2),
           (24, 'E5', 1), (25, 'D5', 1), (26, 'B4', 1), (27, 'G#4', 1), (28, 'F4', 1), (29, 'Bb4', 1), (30, 'D5', 2)]   # 団長の旋律（イの短調。誇り高く大きく跳ぶ）


@song('sketch_ch5_commander_a')
def sketch_ch5_commander_a(p=None):
    """A 民の期待：ハの短調→ニの短調・100・4拍子・16小節（約38秒）。国民の讃歌（民の声）が旋律を歌い、団長のホルンが答える（期待に応える）。
    騎士の隊列の駆け足とネイカー、重い大太鼓、緊張の刻み。2小節ごとに騎槍の突き。9小節目から団長のホルンが旋律を取り、民の讃歌が下で支える
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    import make_bgm as OB
    P = [_tpc(c, 3) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _tp(C5L_MEL, 3)
    mel = m1 + [(32 + q, _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        m.kick('kick', st, d_kick(0.85)); m.kick('kick', st + 2, d_kick(0.7))
        _gallop(m, st, 4, 0.8)
        for q in (1, 3): m.add('fx', st + q, p_tabor(0.32), pan=0.1)
        m.add('fx', st, OB.timpani(chord(cn, 2)[0], 0.3))
        _boss_ostinato(m, st, cf, 0.6, False)
        if b % 2 == 1: m.add('fx', st + 3, p_lance(0.55), pan=0.2)
        m.add('org1', st, v_pipe_organ(chord(cn, 3), 3.8 * m.beat, 0.25), pan=0.0)
        if b == 0:
            for q, nn, l in mel:
                if q < 32:
                    m.add('org1', q, v_people_hymn(hz(nn), l * m.beat * 0.95, 1.0, int(q * 4)), pan=0.0)
                    if l >= 2: m.add('lead', q + l * 0.5, v_commander_horn(hz(nn) / 2 if hz(nn) / 2 >= hz('A3') else hz(nn), l * 0.5 * m.beat * 0.95, 0.6), pan=0.15)   # 団長が答える
                else:
                    _c5l_layers(m, q, hz(nn), l, 1.1)
                    m.add('org1', q, v_people_hymn(hz(nn) / 2 if hz(nn) / 2 >= hz('G3') else hz(nn), l * m.beat * 0.95, 0.5, int(q * 4)), pan=0.0)

    cfg = dict(padwave='saw', padcut=1000, pad=0.22, duck_pad=0.5, leadwave='tri', lead=0.5, lead_dly=0.2, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], basswave='sq', bass=0.22, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.6, 4500), rev_level=1.4, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.35, pluck=0.6, fx=0.8, crash_bars=())
    cfg.update(p or {})
    return image(100, 4, prog, [], cfg, extra)


@song('sketch_ch5_commander_b')
def sketch_ch5_commander_b(p=None):
    """B 命を賭した誓い：ホの短調→嬰ヘの短調・3拍子・120・24小節（36秒）。団長のホルンが命を賭す誓いを独りで（静かな覚悟）、ネイカーが1拍目に重く、民の讃歌が遠く祈る。
    13小節目から1音上がって騎士の隊列が駆け、トランペットとサックバットが重なり、誓いが戦いの決意に変わる。騎槍の突きが4小節ごと
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ。1つの和音を3小節ずつ）／ 13小節目から1音上"""
    import make_bgm as OB
    P = [_tpc(c, -5) for c in P_AMIN]
    P2 = [_tpc(c, 2) for c in P]
    prog = [c for c in P for _ in range(3)][:12] + [c for c in P2 for _ in range(3)][:12]
    rows = [[(nn, l * 1.5) for q, nn, l in C5L_MEL if 4 * k <= q < 4 * k + 4] for k in range(8)]
    mel = []; q0 = 0
    for k in range(8):
        for nn, l in rows[k]: mel.append((q0, _tpn(nn, -5), l)); q0 += l
    first = [r for r in mel if r[0] < 36]
    mel2 = [(36 + q, _tpn(nn, 2), l) for q, nn, l in first]

    def extra(m, b, st, cf, cn):
        late = b >= 12
        m.kick('kick', st, d_kick(0.8 if late else 0.7)); m.add('fx', st, p_nakers(0.45, False), pan=-0.1)
        if late:
            _gallop(m, st, 3, 0.8)
            m.add('fx', st, OB.timpani(chord(cn, 2)[0], 0.3))
        _boss_ostinato(m, st, cf, 0.5 if not late else 0.8, False, n=12, step=0.25, acc=(0, 3, 6, 8, 10), nb=(11,))
        if b % 4 == 3: m.add('fx', st + 2, p_lance(0.55), pan=0.2)
        if b % 3 == 0: m.add('org1', st, v_people_hymn(chord(cn, 4)[1], 8.6 * m.beat, 0.45 if not late else 0.6, b), pan=0.0)
        if b == 0:
            for q, nn, l in first: m.add('lead', q, v_commander_horn(hz(nn), l * m.beat * 0.95, 0.6), pan=0.0)
            for q, nn, l in mel2: _c5l_layers(m, q, hz(nn), l, 1.1)

    cfg = dict(padwave='saw', padcut=1000, pad=0.22, duck_pad=0.5, leadwave='tri', lead=0.5, lead_dly=0.2, bass_pat=[(0, 2.6, 1)], basswave='sq', bass=0.22, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.8, 4500), rev_level=1.5, dly_beats=1.5, org1=0.45, org2=0.45, orgd=0.35, pluck=0.6, fx=0.8, crash_bars=())
    cfg.update(p or {})
    return image(120, 3, prog, [], cfg, extra)


@song('sketch_ch5_commander_c')
def sketch_ch5_commander_c(p=None):
    """C 騎士団の突撃：トの短調→イの短調・12/8（8分＝300、付点4分＝100）・16小節（約38秒）。騎士の隊列が駆ける 12/8 の蹄、先頭の団長の騎槍が付点の拍ごとに突き、伝令のトランペットの号令。
    旋律は団長のホルン・トランペット・サックバットの3つ、9小節目から民の讃歌が重なり、国中の期待を背に突撃する（付点4分が1拍）
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    import make_bgm as OB
    P = [_tpc(c, -2) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _to128(_tp(C5L_MEL, -2))
    mel = m1 + [(96 + q, _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        for q in (0, 6): m.kick('kick', st + q, d_kick(0.85))
        for q in range(12): m.add('fx', st + q, p_hoof(0.55 if q % 3 == 0 else 0.3), pan=(-0.25, 0.25)[(q // 3) % 2]) if q % 3 != 1 else None
        for q in (3, 9): m.add('fx', st + q, p_tabor(0.35), pan=0.1)
        _boss_ostinato(m, st, cf, 0.8, False, n=12, step=1, acc=(0, 3, 6, 9), nb=())
        if b % 2 == 1: m.add('fx', st + 9, p_lance(0.6), pan=0.2)
        if b % 4 == 0:
            for q, k in ((0, 0), (1, 0), (2, 2)): m.add('pluck', st + q, v_herald_trumpet(chord(cn, 4)[k], 0.9 * m.beat, 0.35), pan=0.3)
        if b == 0:
            for q, nn, l in mel:
                _c5l_layers(m, q, hz(nn), l, 1.0 if q < 96 else 1.1)
                if q >= 96: m.add('org1', q, v_people_hymn(hz(nn) / 2 if hz(nn) / 2 >= hz('G3') else hz(nn), l * m.beat * 0.95, 0.65, int(q)), pan=0.0)

    cfg = dict(padwave='saw', padcut=1000, pad=0.22, duck_pad=0.5, leadwave='tri', lead=0.5, lead_dly=0.2, bass_pat=[(0, 2.8, 1), (3, 2.8, 1), (6, 2.8, 1), (9, 2.8, 1)], basswave='sq', bass=0.22, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.6, 4500), rev_level=1.4, dly_beats=3, org1=0.45, org2=0.45, orgd=0.35, pluck=0.6, fx=0.8, crash_bars=())
    cfg.update(p or {})
    return image(300, 12, prog, [], cfg, extra)


def _troops_answer(m, q, cn, v=1.0, seed=0):
    """騎士たちの応え「オウ！」：左右の隊列から、低い声がそろって短く"""
    f = chord(cn, 3)[0]
    while f > hz('A3'): f /= 2
    for pn, s in ((-0.5, 0), (0.5, 1)): m.add('org2', q, v_people_hymn(f * 2, 0.35 * m.beat, 0.4 * v, seed * 2 + s), pan=pn)


@song('bgm_boss_ch5_s8')
def bgm_boss_ch5_s8(p=None):
    """民の期待（5章ステージ8・騎士団の練兵場のボス「騎士団長」＋騎士の隊列＋学院の術士）：ハの短調→ニの短調・132・4拍子・32小節（約58秒）。試作A から仕上げた（2026-11-12）。
    2026-11-12 開発者「切り替わった後をもう少しリズムを変えて。のんびりしすぎて戦闘感がない」→ 100 から 132 へ。太鼓を 3・3・2 で刻み、テイバーの16分と休みない軍馬の駆け足、最後に総攻撃の区切りを足した
    開発者「国民から尊敬される団長。この人ならこの怪物を倒せるだろうと期待され、団長自身も命を賭してでも国を守る覚悟を持っている」→ 試作A（国民が歌い、団長のホルンが答える）。
    仕上げで「さらに壮大に。他のボス曲同様に臨場感を加え、指揮を取りながら戦う団長も表して」→
      指揮：団長のホルンが短い号令「タタ・ターン」を吹き、左右の隊列の騎士が「オウ！」と応える。指揮の区切りでは号令・トランペットの合図・騎士の応え・騎槍の突きが小節ごとに交わる
      壮大さ：民の讃歌に大聖堂の聖歌隊・パイプオルガン・金管の和音・城の鐘を重ね、後半は1音上
      臨場感：高い弦のトレモロのふくらみ、区切りの前のティンパニの連打、16小節目に皆で打って止まる、蹄は左・騎士の声は左右・合唱と鐘は奥・団長のホルンは真ん中の前
    【ボスの入り】1小節目から全部（号令・騎士の駆け足・大太鼓・緊張の刻み）。道中の「白い城壁」（ニの短調・126）よりゆっくり重く、調も違う。一度きりの音は入れない
    【進行と感情】
      号令 1〜4      i–i–♭II–V7：団長の号令と騎士の応え、騎士の隊列の駆け足
      民の期待 5〜12  i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）：国民が旋律を歌い、団長のホルンが答える。城の鐘、パイプオルガン
      指揮 13〜16    ♭VI–iv–♭VI–V7：小節ごとに号令 → トランペットの合図 → 騎士の応え → 騎槍の突き（戦いながら指揮を取る）。少し引いて張りつめる
      期待に応える 17〜24 1音上（ニの短調）：団長のホルンが旋律を取り、トランペットとサックバット、聖歌隊と国民が下で大きく、金管の和音、鐘
      総攻撃 25〜32  ニの短調の頂：国民と団長が一緒に旋律を、騎槍の突きが2小節ごと、号令と応えが重なる。G7（ハの短調の V）で頭へ
    【この団長だけの楽器】団長のホルン・民の讃歌・団長の騎槍・軍馬の蹄"""
    import make_bgm as OB
    P = [_tpc(c, 3) for c in P_AMIN]
    P2 = [_tpc(c, 2) for c in P]
    prog = ['Cm', 'Cm', 'Db', 'G7'] + P + ['Ab', 'Fm', 'Ab', 'G7'] + P2 + P2[:7] + ['G7']
    m1 = _tp(C5L_MEL, 3)
    m2 = [(q, _tpn(nn, 2), l) for q, nn, l in m1 if q < 28]

    def call(m, st, cn, v=1.0):   # 団長の号令「タタ・ターン」
        r = chord(cn, 3)
        for q, f, l in ((0, r[0] * 2, 0.4), (0.5, r[0] * 2, 0.4), (1, r[2] * 2, 1.4)): m.add('lead', st + q, v_commander_horn(f, l * m.beat, 0.55 * v), pan=0.0)

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2 if b < 16 else 3 if b < 24 else 4
        cmd = sec == 2
        for q in (0, 1.5, 3): m.kick('kick', st + q, d_kick(0.9 if q == 0 else 0.72))   # 3・3・2 で戦う
        _gallop(m, st, 4, 0.8 if not cmd else 0.65, pan=-0.35)
        for i in range(16): m.add('fx', st + i * 0.25, p_tabor(0.36 if i in (4, 12) else 0.12 if i % 2 else 0.18), pan=0.1)
        m.add('fx', st, OB.timpani(chord(cn, 2)[0], 0.32))
        _boss_ostinato(m, st, cf, 0.9, False)
        hi = [f * 4 if f * 4 <= hz('G5') else f * 2 for f in (cf[1], cf[2])]
        for j, f in enumerate(hi): m.add('pluck', st, OB.tremolo(f, 3.9 * m.beat, 0.06 + 0.04 * (b % 4)), pan=(-0.5, 0.5)[j])
        m.add('org1', st, v_pipe_organ(chord(cn, 3), 3.8 * m.beat, 0.3 if sec < 3 else 0.4), pan=0.0)
        if sec == 4 and b % 2 == 1: m.add('fx', st + 2, p_lance(0.6), pan=0.2)
        if sec == 4 and b % 4 == 0: call(m, st, cn, 0.8); _troops_answer(m, st + 3, cn, 1.0, b)
        if b % 4 == 0 and sec != 2: m.add('fx', st, p_castle_bell(chord(cn, 2)[0], 0.35), pan=0.0)
        # 指揮：号令と騎士の応え
        if sec == 0:
            call(m, st, cn); _troops_answer(m, st + 3, cn, 1.0, b)
        elif sec == 2:
            call(m, st, cn, 0.9)
            for q, kk in ((2, 0), (2.25, 0), (2.5, 2)): m.add('org2', st + q, v_herald_trumpet(chord(cn, 4)[kk], 0.3 * m.beat, 0.35), pan=0.35)   # トランペットの合図
            _troops_answer(m, st + 3, cn, 1.1, b)
            m.add('fx', st + 3.5, p_lance(0.6), pan=0.2)
        elif b % 4 == 3: _troops_answer(m, st + 3.5, cn, 0.8, b); m.add('fx', st + 3, p_lance(0.55), pan=0.2)
        if b in (3, 11, 23, 31):
            for i in range(8): m.add('fx', st + 2 + i * 0.25, OB.timpani(chord(cn, 2)[0], 0.1 + 0.05 * i))
        if b == 15: _all_strike_c4(m, st + 3, cn, 0.8)
        if sec >= 3 and b % 2 == 0: _brass_chord(m, st, chord(cn, 2), 7.6 * m.beat, 0.32)
        if b == 0:
            for q, nn, l in m1:   # 民の期待：国民が旋律、団長が答える
                Q = 16 + q
                m.add('org1', Q, v_people_hymn(hz(nn), l * m.beat * 0.95, 1.0, int(Q * 4)), pan=0.0)
                harm_cathedral(m, 'org2', Q, hz(nn), chord(prog[int(Q // 4)]), l * m.beat * 0.95, 0.25, 'a')
                if l >= 2: m.add('lead', Q + l * 0.5, v_commander_horn(hz(nn) / 2 if hz(nn) / 2 >= hz('A3') else hz(nn), l * 0.5 * m.beat * 0.95, 0.6), pan=0.15)
            for q, nn, l in m2:   # 期待に応える：団長が旋律、国民と聖歌隊が下で大きく
                Q = 64 + q
                _c5l_layers(m, Q, hz(nn), l, 1.2)
                m.add('org1', Q, v_people_hymn(hz(nn) / 2 if hz(nn) / 2 >= hz('G3') else hz(nn), l * m.beat * 0.95, 0.55, int(Q * 4)), pan=0.0)
                harm_cathedral(m, 'org2', Q, hz(nn), chord(prog[int(Q // 4)]), l * m.beat * 0.95, 0.35, 'o')
            for q, nn, l in m2:   # 総攻撃：国民と団長が一緒に
                Q = 96 + q
                _c5l_layers(m, Q, hz(nn), l, 1.25)
                m.add('org1', Q, v_people_hymn(hz(nn), l * m.beat * 0.95, 0.7, int(Q * 4)), pan=0.0)
            for Q, f, l in ((124, hz('G4'), 2), (126, hz('B4'), 2)): _c5l_layers(m, Q, f, l, 1.2)   # G7 で頭へ

    cfg = dict(padwave='saw', padcut=1000, pad=0.22, duck_pad=0.5, leadwave='tri', lead=0.5, lead_dly=0.2, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], basswave='sq', bass=0.22, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.8, 4500), rev_level=1.5, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.35, pluck=0.6, fx=0.8, crash_bars=())
    cfg.update(p or {})
    m, x = image(132, 4, prog, [], cfg, extra)
    x = _level_sections(m, x, [0, 4, 12, 16, 24])
    return m, _section_gain(m, x, [(12, 16, -1.5), (24, 32, 1.0)])


# ━━━━━━━━━━ 5章ステージ12（月見の塔）のボス「人工精霊の少女」の試作（2026-11-12）━━━━━━━━━━
# 開発者：人工精霊の中でも珍しい、人間との共存を選んだ和解派の代表で、11章のボスの姉。魔法学院の教員でもある（前の曲の「教員」と同じ人物）。冷静で仲間思い、頭が良く、状況に合わせた魔法戦が得意。
#   12ステージ：人間側は子供を逃がすため、戦える者が自ら戦場へ。その中に教え子もいた。人工精霊は保護対象で戦いに行くのを許されず、避難経路の確保のため、教え子が死ぬのを受け入れるしかなかった。
#   逃げ道を確保し、あとは皆で逃げるだけの所で追いつかれ、戦えるのが自分だけになり、最後の時間稼ぎとして自ら向かう。教え子の魔法や武器を使う主人公がどういう存在かを理解し、教え子の無念を晴らすために戦う。
#   「怒りを理性で抑えているような、震えるような旋律」。血の属性を初めて使う敵で、自分の生命力を消費してでも勝つ覚悟。第1段階：星詠みの魔導書／第2段階（片腕を失う）：緋の大鎌。スキル：満ち欠け
# 少女だけの楽器：震えるヴァイオリン（v_trembling_violin。深く揺れ、弓が細かく震える独奏＝怒りを抑える声・G5 まで）・星詠みの鐘（p_star_chime。状況に合わせて型を変える魔法・柔らかく低め）・
#   命の脈（p_life_pulse。生命力を削る心臓の「ドクン」）・緋の大鎌（p_scythe。低く大きく薙ぐ音と、短い刃の鳴り）
# 道中の「落ちゆく城門」（ハの短調・3拍子・138）と拍子・調を変える。1小節目から全部、一度きりの音は無し、和音はぶつけない
def v_trembling_violin(f, dur, vel=1.0, tremble=1.0):
    """震えるヴァイオリン：深く揺れるビブラートと、弓が細かく震える独奏（怒りを理性で抑えている声）。G5 まで、高い所は丸める"""
    import make_bgm as OB
    while f > hz('G5'): f /= 2
    y = OB.violin(f, dur, 1.0, 0.05, 1.8)
    t = np.arange(len(y)) / SR
    y = y * (1 - 0.28 * tremble * (0.5 + 0.5 * np.sin(2 * np.pi * (10.5 + 1.5 * np.sin(2 * np.pi * 0.7 * t)) * t)))
    return lowpass(y, 3200, 0.7) / (np.abs(y).max() + 1e-9) * vel


def p_star_chime(f, vel=1.0, dur=1.5):
    """星詠みの鐘：星の光のような、柔らかく丸い鐘（G5 まで・高い倍音は弱く、短めに消える）"""
    while f > hz('G5'): f /= 2
    n = int(dur * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * f * t) * np.exp(-t / 0.6) + np.sin(2 * np.pi * f * 2.0 * t) * np.exp(-t / 0.2) * 0.25 + np.sin(2 * np.pi * f * 3.01 * t) * np.exp(-t / 0.08) * 0.08
    return lowpass(x * np.clip(t / 0.004, 0, 1), 2400, 0.7) * vel


def p_life_pulse(vel=1.0):
    """命の脈：自分の生命力を削る心臓の「ドクン」（2つの低い鼓動）"""
    n = int(0.55 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * np.cumsum(55 * (1 + 0.4 * np.exp(-t / 0.02))) / SR) * np.exp(-t / 0.09)
    k = int(0.16 * SR); g = np.arange(n - k) / SR
    x[k:] += np.sin(2 * np.pi * np.cumsum(48 * (1 + 0.4 * np.exp(-g / 0.02))) / SR) * np.exp(-g / 0.12) * 0.7
    return tame(hp(np.tanh(x * 1.4), 28, 2), 6) * vel


def p_scythe(vel=1.0):
    """緋の大鎌：低く大きく薙ぐ「ブォン」と、短く低めの刃の鳴り"""
    n = int(0.7 * SR); t = np.arange(n) / SR
    env = np.exp(-((t - 0.15) / 0.09) ** 2)
    x = bp(noise(n), 200, 1100) * env * 0.7 + np.sin(2 * np.pi * np.cumsum(140 - 60 * np.clip(t / 0.3, 0, 1)) / SR) * env * 0.5
    k = int(0.22 * SR); g = np.arange(n - k) / SR
    x[k:] += (np.sin(2 * np.pi * 330 * g) + np.sin(2 * np.pi * 495 * g) * 0.4) * np.exp(-g / 0.12) * 0.25
    return tame(lowpass(x, 2000, 0.7), 6) * vel


def _c5m_layers(m, q, f, l, k=1.0):
    """少女の旋律を3つで：震えるヴァイオリン（真ん中・相対的に高い）・ヴィオール（1オクターブ下）・聖歌隊のアルト（o。奥で）"""
    d = l * m.beat * 0.95
    m.add('lead', q, v_trembling_violin(f, d, 0.5 * k), pan=0.0)
    m.add('org1', q, v_viol_consort([f / 2], d, 0.35 * k), pan=-0.15)
    m.add('org2', q, v_cathedral_choir(f / 2 if f / 2 >= hz('G3') else f, d, 0.28 * k, 'o'), pan=0.2)


def _star_magic(m, st, cf, b, v=1.0, step=0.5, beats=4):
    """状況に合わせた魔法：星詠みの鐘の型が2小節ごとに変わる（上る・下る・跳ぶ・回る）"""
    t = sorted([f * 4 for f in cf][:4])
    pats = [(0, 1, 2, 3), (3, 2, 1, 0), (0, 2, 1, 3), (1, 3, 0, 2)]
    pat = pats[(b // 2) % 4]
    for i in range(int(beats / step)): m.add('pluck', st + i * step, p_star_chime(t[pat[i % 4] % len(t)], (0.3 if i % 4 == 0 else 0.2) * v), pan=(-0.45, -0.15, 0.15, 0.45)[i % 4])


C5M_MEL = [(0, 'E5', 1.5), (1.5, 'F5', .5), (2, 'E5', 1), (3, 'C5', 1), (4, 'D5', 1.5), (5.5, 'E5', .5), (6, 'F5', 2), (8, 'D5', 1), (9, 'B4', 1), (10, 'G4', 1), (11, 'B4', 1),
           (12, 'C5', 2), (14, 'E5', 1.5), (15.5, 'G5', .5), (16, 'F5', 1.5), (17.5, 'E5', .5), (18, 'C5', 2), (20, 'D5', 1), (21, 'F5', 1), (22, 'A4', 2),
           (24, 'B4', 1), (25, 'D5', 1), (26, 'G#4', 1.5), (27.5, 'B4', .5), (28, 'F5', 2), (30, 'D5', 1), (31, 'Bb4', 1)]   # 怒りを抑える震える旋律（イの短調。狭い音で震え、時に跳ぶ）


@song('sketch_ch5_spirit_a')
def sketch_ch5_spirit_a(p=None):
    """A 震える月光：嬰ヘの短調→嬰トの短調・120・4拍子・16小節（32秒）。震えるヴァイオリンが怒りを抑えた旋律を、星詠みの鐘が状況に合わせて型を変え、命の脈が1拍目と2拍目の裏で鳴る。
    9小節目から1音上がり、抑えていたものがあふれる：命の脈が倍に、緋の大鎌が2小節ごとに薙ぎ、金管の和音、聖歌隊。旋律は震えるヴァイオリン・ヴィオール・聖歌隊のアルトの3つ
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    import make_bgm as OB
    P = [_tpc(c, -3) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _tp(C5M_MEL, -3)
    mel = m1 + [(32 + q, _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        late = b >= 8
        m.kick('kick', st, d_kick(0.8)); m.kick('kick', st + 2, d_kick(0.6))
        for q in ((0, 1.5) if not late else (0, 1, 2, 3)): m.add('fx', st + q, p_life_pulse(0.5 if not late else 0.45), pan=0.0)
        _star_magic(m, st, cf, b, 1.0 if not late else 0.8)
        _boss_ostinato(m, st, cf, 0.6 if not late else 0.9, False)
        hi = [f * 4 if f * 4 <= hz('G5') else f * 2 for f in (cf[1], cf[2])]
        for j, f in enumerate(hi): m.add('pluck', st, OB.tremolo(f, 3.9 * m.beat, 0.06 + 0.03 * (b % 4)), pan=(-0.5, 0.5)[j])
        if late:
            if b % 2 == 1: m.add('fx', st + 2, p_scythe(0.6), pan=0.25)
            if b % 2 == 0: _brass_chord(m, st, chord(cn, 2), 7.6 * m.beat, 0.25)
            m.add('fx', st, OB.timpani(chord(cn, 2)[0], 0.3))
        if b == 0:
            for q, nn, l in mel: _c5m_layers(m, q, hz(nn), l, 1.0 if q < 32 else 1.15)

    cfg = dict(padwave='saw', padcut=1000, pad=0.22, duck_pad=0.5, leadwave='tri', lead=0.5, lead_dly=0.2, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], basswave='sq', bass=0.22, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.8, 4500), rev_level=1.5, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.35, pluck=0.6, fx=0.8, crash_bars=())
    cfg.update(p or {})
    return image(120, 4, prog, [], cfg, extra)


@song('sketch_ch5_spirit_b')
def sketch_ch5_spirit_b(p=None):
    """B 命を削って：ロの短調→嬰ハの短調・150・4拍子・16小節（約26秒）。命の脈が曲の拍を作る（ドクン・ドクンが8分の裏まで）。自分の生命力を消費してでも勝つ覚悟。
    緋の大鎌が小節ごとに薙ぎ、星詠みの鐘は細かく、震えるヴァイオリンが高く張りつめる。旋律は震えるヴァイオリン・ヴィオール・聖歌隊のアルトの3つ
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    import make_bgm as OB
    P = [_tpc(c, 2) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _tp(C5M_MEL, 2 - 12)
    mel = m1 + [(32 + q, _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        for q in (0, 1.5, 3): m.kick('kick', st + q, d_kick(0.85 if q == 0 else 0.7))
        for q in (0, 1, 1.5, 2, 3, 3.5): m.add('fx', st + q, p_life_pulse(0.45 if q in (0, 2) else 0.3), pan=0.0)
        m.add('fx', st + 2.5, p_scythe(0.55), pan=(-0.3, 0.3)[b % 2])
        _star_magic(m, st, cf, b, 0.8, 0.25)
        _boss_ostinato(m, st, cf, 0.9, False)
        m.add('fx', st, OB.timpani(chord(cn, 2)[0], 0.3))
        if b % 4 == 3: harm_cathedral(m, 'org2', st, chord(cn, 4)[0], chord(cn), 3.8 * m.beat, 0.35, 'o')
        if b == 0:
            for q, nn, l in mel: _c5m_layers(m, q, hz(nn) * 2 if hz(nn) * 2 <= hz('G5') else hz(nn), l, 1.0 if q < 32 else 1.1)

    cfg = dict(padwave='saw', padcut=1000, pad=0.22, duck_pad=0.5, leadwave='tri', lead=0.5, lead_dly=0.2, bass_pat=[(0, 0.9, 1), (1.5, 0.9, 1), (3, 0.9, 1)], basswave='sq', bass=0.22, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.6, 4500), rev_level=1.4, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.35, pluck=0.6, fx=0.8, crash_bars=())
    cfg.update(p or {})
    return image(150, 4, prog, [], cfg, extra)


@song('sketch_ch5_spirit_c')
def sketch_ch5_spirit_c(p=None):
    """C 満ち欠け：ホの短調→嬰ヘの短調・132・4拍子・16小節（約29秒）。スキル「満ち欠け」と二段階を1つの曲に：
    満ちる 1〜8：星詠みの魔導書の第1段階。太鼓は半分の速さで、星詠みの鐘が状況に合わせて型を変え、震えるヴァイオリンが冷静に（怒りを抑える）
    欠ける 9〜16：片腕を失い、緋の大鎌を取る第2段階。1音上がり、命の脈と緊張の刻みが倍の細かさに、大鎌が薙ぎ、ヴァイオリンが1オクターブ上で震える、聖歌隊と金管
    【進行】i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II（5度ずつ巡る和音とナポリ）／ 9小節目から1音上"""
    import make_bgm as OB
    P = [_tpc(c, -5) for c in P_AMIN]
    prog = P + [_tpc(c, 2) for c in P]
    m1 = _tp(C5M_MEL, -5)
    mel = m1 + [(32 + q, _tpn(nn, 2 + 12) if hz(_tpn(nn, 14)) <= hz('G5') else _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        wane = b >= 8
        if not wane:
            m.kick('kick', st, d_kick(0.75)); m.add('fx', st + 2, p_life_pulse(0.4), pan=0.0)
            _star_magic(m, st, cf, b, 1.0)
            _boss_ostinato(m, st, cf, 0.5, False, n=8, step=0.5, acc=(0, 3, 6), nb=(7,))
            m.add('org1', st, v_pipe_organ(chord(cn, 3), 3.8 * m.beat, 0.22), pan=0.0)
        else:
            for q in (0, 1.5, 3): m.kick('kick', st + q, d_kick(0.85 if q == 0 else 0.7))
            for q in (0, 1, 2, 3): m.add('fx', st + q, p_life_pulse(0.45), pan=0.0)
            if b % 2 == 1: m.add('fx', st + 2, p_scythe(0.6), pan=0.25)
            _boss_ostinato(m, st, cf, 1.0, False)
            _star_magic(m, st, cf, b, 0.6, 0.25)
            if b % 2 == 0: _brass_chord(m, st, chord(cn, 2), 7.6 * m.beat, 0.28); harm_cathedral(m, 'org2', st, chord(cn, 4)[0], chord(cn), 7.6 * m.beat, 0.3, 'o')
            m.add('fx', st, OB.timpani(chord(cn, 2)[0], 0.3))
        if b == 0:
            for q, nn, l in mel: _c5m_layers(m, q, hz(nn), l, 0.9 if q < 32 else 1.15)

    cfg = dict(padwave='saw', padcut=1000, pad=0.22, duck_pad=0.5, leadwave='tri', lead=0.5, lead_dly=0.2, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], basswave='sq', bass=0.22, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.8, 4500), rev_level=1.5, dly_beats=0.75, org1=0.45, org2=0.45, orgd=0.35, pluck=0.6, fx=0.8, crash_bars=())
    cfg.update(p or {})
    return image(132, 4, prog, [], cfg, extra)


def _all_strike_c5(m, q, cn, v=1.0):
    """5章の総打ち（少女）：キック・ティンパニ・低い金管の突き・パイプオルガン・緋の大鎌が同時に（区切りの終わりで止まる時）"""
    import make_bgm as OB
    cf = chord(cn, 2)
    m.kick('kick', q, d_kick(1.0)); m.add('fx', q, OB.timpani(cf[0], 0.5 * v)); _brass_chord(m, q, cf, 0.6 * m.beat, 0.45 * v)
    m.add('org1', q, v_pipe_organ(chord(cn, 3), 0.6 * m.beat, 0.45 * v), pan=0.0); m.add('fx', q, p_scythe(0.6 * v), pan=0.0)


@song('bgm_boss_ch5_s12')
def bgm_boss_ch5_s12(p=None):
    """満ち欠けの死闘（5章ステージ12・月見の塔のボス「人工精霊の少女」＝魔法学院の教員）：ホの短調→嬰ヘの短調・150・4拍子・36小節（約58秒）。2026-11-12 仕上げ。
    試作3つ（震える月光・命を削って・満ち欠け）の後、開発者「C の壮大さに B の激戦感を合わせて。激戦感をもっと強めて、死闘という感じ」→
      C から：二段階を1曲に（満ちる＝星詠みの魔導書・冷静な魔法戦／欠ける＝片腕を失い緋の大鎌）、聖歌隊・パイプオルガン・金管の和音、5度ずつ巡る和音とナポリ、後半1音上
      B から：150 の速さ、命の脈が 3・3・2 で拍そのものを作る、大鎌の薙ぎ
      死闘：テイバーの16分が休まない、ティンパニが拍ごと、低い金管の裏の突き、刃（大鎌）と魔法（星詠みの鐘）が左右で打ち合う、
            削る所では心臓が 1→2→4→8 と速まる（命を削る）、16・32小節目に皆で打って止まる、区切りの前のティンパニの連打、高い弦のトレモロ
    【ボスの入り】1小節目から全部（命の脈・3・3・2 の太鼓・テイバー・緊張の刻み・震えるヴァイオリン）。道中の「落ちゆく城門」（ハの短調・3拍子・138）と拍子も調も速さも違う。一度きりの音は入れない
    【進行と感情】
      死闘の幕 1〜4    i–i–♭II–V7：最後の時間稼ぎに自ら向かう。震えるヴァイオリンが動機を
      満ちる 5〜12     i–iv7–♭VII7–♭IIImaj7–♭VImaj7–ii°7–V7–♭II：怒りを理性で抑えた震える旋律（ヴァイオリン・ヴィオール・聖歌隊）。星詠みの鐘が状況に合わせて型を変える
      削る 13〜16      ♭VI–iv–♭VI–V7：少し引く。心臓が 1→2→4→8 と速まり、ヴァイオリンが独りで震え、トレモロがふくらみ、16小節目で皆で打って止まる
      欠ける 17〜24    1音上（嬰ヘの短調）：第2段階。旋律が1オクターブ上、命の脈が8分、大鎌が小節ごとに薙ぐ、金管と聖歌隊
      死闘 25〜32      頂：聖歌隊が旋律をヴァイオリンと一緒に、大鎌と星詠みの鐘が打ち合う、低い金管の裏の突き。32小節目で皆で打って止まる
      命を燃やす 33〜36 ♭VI–♭VII–i–(ホの短調の V7)：ヴァイオリンが高く震えて伸ばし、ティンパニの連打で頭へ
    【少女だけの楽器】震えるヴァイオリン・星詠みの鐘・命の脈・緋の大鎌"""
    import make_bgm as OB
    P = [_tpc(c, -5) for c in P_AMIN]
    P2 = [_tpc(c, 2) for c in P]
    prog = ['Em', 'Em', 'F', 'B7'] + P + ['C', 'Am', 'C', 'B7'] + P2 + P2 + ['D', 'E', 'F#m', 'B7']
    m1 = _tp(C5M_MEL, -5)
    up = [(q, _tpn(nn, 14) if hz(_tpn(nn, 14)) <= hz('G5') else _tpn(nn, 2), l) for q, nn, l in m1]
    m2 = [(q, _tpn(nn, 2), l) for q, nn, l in m1]

    def extra(m, b, st, cf, cn):
        sec = 0 if b < 4 else 1 if b < 12 else 2 if b < 16 else 3 if b < 24 else 4 if b < 32 else 5
        pull = sec == 2
        # 太鼓：3・3・2（引く所は1拍目だけ）
        for q in ((0,) if pull else (0, 1.5, 3, 3.5) if sec >= 3 else (0, 1.5, 3)): m.kick('kick', st + q, d_kick(0.9 if q == 0 else 0.7))
        # 命の脈：拍を作る。削る所は 1→2→4→8 と速まる、第2段階は8分
        if pull: pq = ((0,), (0, 2), (0, 1, 2, 3), tuple(i * 0.5 for i in range(8)))[b - 12]
        elif sec >= 3: pq = tuple(i * 0.5 for i in range(8))
        else: pq = (0, 1, 1.5, 2, 3, 3.5)
        for q in pq: m.add('fx', st + q, p_life_pulse((0.5 if pull else 0.45) if q in (0, 2) else 0.3), pan=0.0)
        if not pull:
            for i in range(16): m.add('fx', st + i * 0.25, p_tabor(0.34 if i in (0, 6, 12) else 0.12 if i % 2 else 0.18), pan=0.12)   # 休まない16分
            for q in range(4): m.add('fx', st + q, OB.timpani(chord(cn, 2)[0 if q % 2 == 0 else 2], 0.3 if q == 0 else 0.18))
        _boss_ostinato(m, st, cf, 0.7 if pull else 0.95, False)
        hi = [f * 4 if f * 4 <= hz('G5') else f * 2 for f in (cf[1], cf[2])]
        for j, f in enumerate(hi): m.add('pluck', st, OB.tremolo(f, 3.9 * m.beat, (0.07 + 0.05 * (b - 12)) if pull else 0.06 + 0.03 * (b % 4)), pan=(-0.5, 0.5)[j])
        # 魔法と刃
        if sec in (0, 1): _star_magic(m, st, cf, b, 0.9, 0.5 if sec == 1 else 0.25)
        if sec in (0, 3, 5): m.add('fx', st + 2.5, p_scythe(0.55), pan=(-0.3, 0.3)[b % 2])
        if sec == 3: _star_magic(m, st, cf, b, 0.5, 0.25)
        if sec == 4:   # 刃と魔法が左右で打ち合う
            for q, pn in ((1.5, -0.35), (3.5, 0.35)): m.add('fx', st + q, p_scythe(0.55), pan=pn)
            t = sorted(f * 4 for f in cf)[:4]
            for k, q in enumerate((0.5, 0.75, 2.5, 2.75)): m.add('pluck', st + q, p_star_chime(t[k % len(t)], 0.3), pan=(0.4, 0.4, -0.4, -0.4)[k])
        # 低い金管の裏の突き
        if sec in (1, 3, 4, 5) and (sec != 1 or b % 2 == 1):
            for q in (1.5, 3.5): _brass_chord(m, st + q, chord(cn, 2), 0.35 * m.beat, 0.26 if sec >= 3 else 0.2)
        # 壮大さ：オルガン・金管の和音・聖歌隊・鐘
        m.add('org1', st, v_pipe_organ(chord(cn, 3), 3.8 * m.beat, 0.22 if sec < 3 else 0.3), pan=0.0)
        if sec >= 3 and b % 2 == 0: _brass_chord(m, st, chord(cn, 2), 7.6 * m.beat, 0.26)
        if sec in (2, 3, 5): harm_cathedral(m, 'org2', st, chord(cn, 4)[0], chord(cn), 3.8 * m.beat, 0.28, 'o')
        if b % 4 == 0 and not pull: m.add('fx', st, p_castle_bell(chord(cn, 2)[0], 0.3), pan=0.0)
        # 区切りの前のティンパニの連打、止まる所
        if b in (3, 11, 15, 23, 35):
            for i in range(8): m.add('fx', st + 2 + i * 0.25, OB.timpani(chord(cn, 2)[0], 0.1 + 0.05 * i))
        if b in (15, 31): _all_strike_c5(m, st + 3, cn, 0.85)
        if b == 0:
            V = lambda q, nn, l, k=1.0, tr=1.0: m.add('lead', q, v_trembling_violin(hz(nn), l * m.beat * 0.95, 0.5 * k, tr), pan=0.0)
            for q, nn, l in m1:
                if q < 8: _c5m_layers(m, q, hz(nn), l, 0.9)   # 死闘の幕：動機
            for q, nn, l in (('8', 'A4', 2), ('10', 'C5', 2), ('12', 'B4', 2), ('14', 'D#5', 2)): V(float(q), nn, l, 0.95, 1.3)
            for q, nn, l in m1: _c5m_layers(m, 16 + q, hz(nn), l, 1.0)   # 満ちる
            for q, nn, l in ((48, 'E5', 4), (52, 'C5', 4), (56, 'G5', 4), (60, 'D#5', 2), (62, 'F#5', 2)): V(q, nn, l, 1.0, 1.6)   # 削る：独りで震える
            for q, nn, l in up: _c5m_layers(m, 64 + q, hz(nn), l, 1.15)   # 欠ける：1オクターブ上
            for q, nn, l in m2:   # 死闘：聖歌隊が旋律を一緒に
                Q = 96 + q
                _c5m_layers(m, Q, hz(nn), l, 1.25)
                harm_cathedral(m, 'org2', Q, hz(nn), chord(prog[int(Q // 4)]), l * m.beat * 0.95, 0.36, 'a')
                if l >= 2: _hi_strings(m, Q, hz(nn) * 2, l, 0.9)
            for q, nn, l in ((128, 'F#5', 4), (132, 'E5', 4), (136, 'F#5', 4), (140, 'D#5', 2), (142, 'F#5', 2)):   # 命を燃やす
                V(q, nn, l, 1.15, 1.6); m.add('org1', q, v_viol_consort([hz(nn) / 2], l * m.beat * 0.95, 0.4), pan=-0.15)

    cfg = dict(padwave='saw', padcut=1000, pad=0.22, duck_pad=0.5, leadwave='tri', lead_dly=0.2, bass_pat=[(0, 0.9, 1), (1.5, 0.9, 1), (3, 0.9, 1)], basswave='sq', bass=0.22, duck_bass=0.4,
               kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0, org_rev=0.42, rev=(2.7, 4500), rev_level=1.45, dly_beats=0.75, org1=0.45, org2=0.48, orgd=0.33, pluck=0.66, fx=0.7, lead=0.58, crash_bars=())
    cfg.update(p or {})
    m, x = image(150, 4, prog, [], cfg, extra)
    x = _level_sections(m, x, [0, 4, 12, 16, 24, 32])
    return m, _section_gain(m, x, [(12, 16, -2.0), (24, 32, 1.0)])


# ━━━━━━━━━━ 6章（商人の国）の作り直し（2026-11-12）━━━━━━━━━━
# 開発者：「6章は商人の国。お金がすごく動く場所で、楽器の種類を増やして豊かさを表して。壮大というより豊か」
# 海に面した交易の国：港・市場・倉庫・傭兵の酒場・運河・両替商・闇市・商会の屋敷。各地の品と人が集まる → 地中海・中東・南欧の楽器を混ぜ、お金が動く音（金貨・そろばん・天秤）をリズムに。
# 5章（中世の王国の荘厳さ：聖歌隊・パイプオルガン・トランペット）は使わず、厚くにぎやかな弦と木の打楽器で「豊か」に。金属（金貨・天秤）は低く柔らかく
def v_musette(f, dur, vel=1.0):
    """ミュゼットのアコーディオン：わざとずらした3枚の葉がゆらゆら揺れる、港と酒場の明るい鍵盤（G5 まで）"""
    while f > hz('G5'): f /= 2
    n = int((dur + 0.15) * SR); t = np.arange(n) / SR
    x = (saw(f, n) + saw(f * 2 ** (13 / 1200), n) * 0.8 + saw(f * 2 ** (-11 / 1200), n) * 0.8) / 2.6
    y = bp(x, 280, 2000) + lowpass(x, 280, 0.7) * 0.35
    env = adsr(n, 0.03, 0.1, 0.9, 0.1, dur) * (1 + 0.06 * np.sin(2 * np.pi * 0.9 * t))
    y = tame(lowpass(y, 2600, 0.7), 8) * env
    return y / (np.abs(y).max() + 1e-9) * vel


def p_mandolin_c(f, vel=1.0, dur=0.9):
    """マンドリン：2本ずつ張った金属の弦を爪ではじく、明るくきらめく音（G5 まで・高い所は丸める）"""
    while f > hz('G5'): f /= 2
    n = int(dur * SR); t = np.arange(n) / SR
    x = np.zeros(n)
    for d in (1.0, 1.0045):
        for k in range(1, 11):
            x += np.sin(2 * np.pi * f * d * k * t) * np.exp(-t * (4 + k * 1.8)) * 0.85 ** k
    x += bp(noise(n), 1000, 2800) * np.exp(-t / 0.004) * 0.25
    x *= np.clip(t / 0.001, 0, 1)
    return tame(lowpass(x, 2900, 0.7), 8) / 3.5 * vel


def _mando_roll(m, q, f, l, vel=1.0, pan=0.0, track='lead'):
    """マンドリンのトレモロ（同じ音を速く往復ではじいて伸ばす）"""
    step = 0.072 / m.beat; k = max(1, int(l * 0.95 / step))
    for i in range(k): m.add(track, q + i * step, p_mandolin_c(f, vel * (1.0 if i % 2 == 0 else 0.78), 0.4), pan=pan)


def p_bouzouki(f, vel=1.0, dur=1.6):
    """ブズーキ：港の酒場の、1オクターブ上の弦を重ねた長いネックの弦。金属的でよく伸びる（G5 まで）"""
    while f > hz('G5'): f /= 2
    n = int(dur * SR); t = np.arange(n) / SR
    x = np.zeros(n)
    for r, a in ((1.0, 1.0), (2.003, 0.45)):
        for k in range(1, 9):
            x += np.sin(2 * np.pi * f * r * k * t) * np.exp(-t * (1.6 + k * 1.1)) * a / k ** 0.9
    x = bp(x, 250, 2600) + lowpass(x, 250, 0.7) * 0.3
    x += bp(noise(n), 1200, 2600) * np.exp(-t / 0.004) * 0.2
    x *= np.clip(t / 0.001, 0, 1)
    return tame(lowpass(x, 2700, 0.7), 8) / 3.2 * vel


def p_oud(f, vel=1.0, dur=1.5):
    """ウード：交易路の向こうから来た、フレットの無い丸い胴の弦。深く温かく、はじく瞬間に少し音がすべる（E5 まで）"""
    while f > hz('E5'): f /= 2
    n = int(dur * SR); t = np.arange(n) / SR
    g = f * (1 - 0.012 * np.exp(-t / 0.025))
    ph = 2 * np.pi * np.cumsum(g) / SR
    x = sum(np.sin(k * ph) * np.exp(-t * (2.6 + k * 1.5)) / k ** 1.15 for k in range(1, 10))
    x = lowpass(x, 1900, 0.7) + bp(x, 120, 300) * 0.4
    x += bp(noise(n), 500, 1800) * np.exp(-t / 0.006) * 0.15
    x *= np.clip(t / 0.002, 0, 1)
    return tame(x, 7) / 2.6 * vel


def p_qanun(f, vel=1.0, dur=1.1):
    """カーヌーン：膝に置いた台形の箱に張った弦を、指の爪ではじく。細かく速い装飾が得意（G5 まで）"""
    while f > hz('G5'): f /= 2
    n = int(dur * SR); t = np.arange(n) / SR
    x = sum(np.sin(2 * np.pi * f * k * t) * np.exp(-t * (3 + k * 1.6)) * (0.8 ** k) for k in range(1, 9))
    x += bp(noise(n), 1500, 3000) * np.exp(-t / 0.003) * 0.15
    x *= np.clip(t / 0.001, 0, 1)
    return tame(lowpass(x, 2600, 0.7), 8) / 2.4 * vel


def v_bazaar_clarinet(f, dur, vel=1.0, bend=True):
    """市場のクラリネット：太く暗い木の音。音の頭で下からすくい上げる（bend）、市場の呼び込みのような節回し（G5 まで）"""
    while f > hz('G5'): f /= 2
    n = int((dur + 0.15) * SR); t = np.arange(n) / SR
    g = f * (2 ** (-1.2 / 12 * np.exp(-t / 0.05)) if bend else 1) * (1 + 0.004 * np.sin(2 * np.pi * 5.2 * t) * np.clip((t - 0.25) / 0.3, 0, 1))
    ph = 2 * np.pi * np.cumsum(g) / SR
    x = sum(np.sin(k * ph) * (1.0 / k if k % 2 else 0.1 / k) for k in range(1, 12))
    x += bp(noise(n), 800, 2500) * 0.02
    y = tame(lowpass(x, 2500, 0.7), 8) * adsr(n, 0.04, 0.1, 0.9, 0.12, dur)
    return y / (np.abs(y).max() + 1e-9) * vel


def p_nylon(f, vel=1.0, dur=1.6):
    """ガットギター：傭兵が酒場でかき鳴らす、太く温かい弦"""
    n = int(dur * SR); t = np.arange(n) / SR
    x = sum(np.sin(2 * np.pi * f * k * t) * np.exp(-t * (2 + k * 1.4)) * abs(np.sin(np.pi * k * 0.18)) / k ** 1.1 for k in range(1, 12))
    x = lowpass(x, 2200, 0.7) + bp(x, 90, 240) * 0.5
    x *= np.clip(t / 0.002, 0, 1)
    return tame(x, 7) / 1.6 * vel


def _rasgueado(m, q, cn, vel=1.0, down=True, pan=-0.25, track='pluck'):
    """ガットギターのかき鳴らし（6本の弦を少しずつずらして。up は高い方から）"""
    r = chord(cn, 2)
    t = sorted([r[0], r[-1] if len(r) > 3 else r[2], r[0] * 2, r[1] * 2, r[2] * 2, r[0] * 4 if r[0] * 4 <= hz('E4') else r[1] * 4])
    if not down: t = t[::-1]
    for i, f in enumerate(t): m.add(track, q + i * 0.011 / m.beat, p_nylon(f, vel * (1 - 0.06 * i) * 0.5), pan=pan)


def p_upright_pizz(f, vel=1.0):
    """はじくコントラバス：倉庫の床まで響く、丸く太い低音（D3 まで）"""
    while f > hz('D3'): f /= 2
    while f < hz('E1'): f *= 2
    n = int(0.8 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * f * t) * np.exp(-t / 0.35) + np.sin(2 * np.pi * f * 2 * t) * np.exp(-t / 0.15) * 0.35 + np.sin(2 * np.pi * f * 3 * t) * np.exp(-t / 0.08) * 0.12
    x += lowpass(noise(n), 400, 0.7) * np.exp(-t / 0.01) * 0.2
    x *= np.clip(t / 0.003, 0, 1)
    return tame(lowpass(x, 900, 0.7), 6) / 1.3 * vel


def p_darbuka_c(kind='doum', vel=1.0):
    """ダルブッカ（交易の太鼓）：doum＝真ん中の低い「ドゥム」・tek＝縁の乾いた「テッ」・ka＝反対の手の小さな「カ」"""
    if kind == 'doum':
        n = int(0.45 * SR); t = np.arange(n) / SR
        x = np.sin(2 * np.pi * np.cumsum(92 * (1 + 0.3 * np.exp(-t / 0.025))) / SR) * np.exp(-t / 0.16) + np.sin(2 * np.pi * 210 * t) * np.exp(-t / 0.05) * 0.25
    else:
        n = int(0.14 * SR); t = np.arange(n) / SR
        r = 1.0 if kind == 'tek' else 0.85
        x = (np.sin(2 * np.pi * 600 * r * t) * 0.5 + np.sin(2 * np.pi * 980 * r * t) * 0.3) * np.exp(-t / 0.03) + bp(noise(n), 900, 2600) * np.exp(-t / 0.01) * 0.5
        if kind == 'ka': x *= 0.6
    x *= np.clip(t / 0.001, 0, 1)
    return tame(lowpass(x, 2800, 0.7), 8) / 1.2 * vel


def p_cajon(kind='bass', vel=1.0):
    """カホン（積み荷の木箱）：座って叩く木の箱。bass＝真ん中の深い「ドン」・slap＝角の乾いた「パシッ」（中の響き線が少し鳴る）"""
    if kind == 'bass':
        n = int(0.4 * SR); t = np.arange(n) / SR
        x = np.sin(2 * np.pi * np.cumsum(75 * (1 + 0.5 * np.exp(-t / 0.015))) / SR) * np.exp(-t / 0.12) + lowpass(noise(n), 500, 0.7) * np.exp(-t / 0.01) * 0.3
    else:
        n = int(0.2 * SR); t = np.arange(n) / SR
        x = np.sin(2 * np.pi * 320 * t) * np.exp(-t / 0.02) * 0.5 + bp(noise(n), 700, 2400) * np.exp(-t / 0.04) * 0.7
    x *= np.clip(t / 0.001, 0, 1)
    return tame(lowpass(x, 2600, 0.7), 8) / 1.2 * vel


def p_castanets(vel=1.0):
    """カスタネット：手の中で打ち合わせる2枚の木。「カタッ」（低めで柔らかく）"""
    n = int(0.08 * SR); t = np.arange(n) / SR
    x = np.zeros(n)
    for o, a in ((0, 1.0), (int(0.012 * SR), 0.6)):
        g = t[:n - o]
        x[o:] += (np.sin(2 * np.pi * 1500 * g) * 0.5 + bp(noise(n - o), 900, 2400)) * np.exp(-g / 0.008) * a
    return tame(lowpass(x, 2600, 0.7), 8) / 1.4 * vel


def p_palmas(vel=1.0, seed=0):
    """パルマ（市場の人々の手拍子）：何人かが少しずつずれて打つ"""
    rg = np.random.default_rng(seed)
    n = int(0.15 * SR); x = np.zeros(n)
    for i in range(4):
        o = int(rg.uniform(0, 0.012) * SR); g = np.arange(n - o) / SR
        x[o:] += bp(rg.standard_normal(n - o), 800, 2200) * np.exp(-g / 0.012) * rg.uniform(0.6, 1.0)
    return tame(lowpass(x, 2500, 0.7), 8) / 3 * vel


def p_abacus(vel=1.0, seed=0):
    """そろばんの珠：商人が帳簿をはじく、小さな木の珠の「カチッ」（珠ごとに少し高さが違う）"""
    rg = np.random.default_rng(seed)
    n = int(0.05 * SR); t = np.arange(n) / SR
    f = rg.uniform(1000, 1400)
    x = np.sin(2 * np.pi * f * t) * np.exp(-t / 0.005) + bp(rg.standard_normal(n), 800, 2400) * np.exp(-t / 0.003) * 0.5
    return lowpass(x, 2500, 0.7) / 1.3 * vel


def p_coin_flow(vel=1.0, k=4, seed=0):
    """金貨の流れ：何枚もの金貨がこぼれて触れ合う「チャリリッ」（音程は低め・短めで耳に刺さらない）"""
    rg = np.random.default_rng(seed)
    n = int(0.4 * SR); t = np.arange(n) / SR; x = np.zeros(n)
    for j in range(k):
        o = int(rg.uniform(0, 0.12) * SR); g = t[:n - o]; b = rg.uniform(1250, 1700)
        x[o:] += sum(a * np.sin(2 * np.pi * b * r * g) * np.exp(-g / tau) for r, a, tau in ((1.0, 1.0, 0.05), (1.47, 0.4, 0.035))) * rg.uniform(0.5, 1.0)
    return tame(lowpass(x, 2600, 0.7), 10) / (np.abs(x).max() + 1e-9) * 0.7 * vel


def p_scale_pan(f=hz('E4'), vel=1.0):
    """天秤の皿：両替商の真鍮の天秤が釣り合う、低く柔らかい「チーン」（G5 まで）"""
    while f > hz('G5'): f /= 2
    n = int(2.0 * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * f * t) * np.exp(-t / 0.9) + np.sin(2 * np.pi * f * 2.76 * t) * np.exp(-t / 0.3) * 0.25 + np.sin(2 * np.pi * f * 5.4 * t) * np.exp(-t / 0.08) * 0.06
    x *= np.clip(t / 0.003, 0, 1)
    return lowpass(x, 2000, 0.7) / 1.4 * vel


C6_PROG_MAJ = ['D', 'B7', 'Em', 'A7', 'D', 'D7', 'G', 'A7']   # I–V/ii–ii–V–I–V/IV–IV–V（行き交う和音）
C6_MEL_MAJ = [(0, 'F#5', .5), (.5, 'E5', .5), (1, 'D5', 1), (2, 'A4', .5), (2.5, 'B4', .5), (3, 'D5', 1),
              (4, 'D#5', 1.5), (5.5, 'E5', .5), (6, 'F#5', 1), (7, 'B4', 1),
              (8, 'G5', .5), (8.5, 'F#5', .5), (9, 'E5', 1), (10, 'B4', .5), (10.5, 'D5', .5), (11, 'E5', 1),
              (12, 'C#5', 1.5), (13.5, 'D5', .5), (14, 'E5', 1), (15, 'A4', 1),
              (16, 'F#5', .5), (16.5, 'E5', .5), (17, 'D5', .5), (17.5, 'E5', .5), (18, 'F#5', 1), (19, 'D5', 1),
              (20, 'C5', 1.5), (21.5, 'D5', .5), (22, 'F#5', 1), (23, 'A4', 1),
              (24, 'B4', .5), (24.5, 'D5', .5), (25, 'G5', 1), (26, 'F#5', .5), (26.5, 'E5', .5), (27, 'D5', 1),
              (28, 'E5', 1), (29, 'C#5', 1), (30, 'A4', .5), (30.5, 'B4', .5), (31, 'C#5', 1)]   # 金貨の行き交う港市（ニの長調）
C6_PROG_MIN = ['Am', 'G', 'F', 'E7', 'Am', 'Dm', 'Bb', 'E7']   # 下っていく和音とナポリ（イの短調）
C6_MEL_MIN = [(0, 'A4', .5), (.5, 'C5', .5), (1, 'E5', 1), (2, 'D5', .5), (2.5, 'C5', .5), (3, 'B4', .5), (3.5, 'C5', .5),
              (4, 'D5', 1.5), (5.5, 'B4', .5), (6, 'G4', 1), (7, 'B4', 1),
              (8, 'C5', .5), (8.5, 'A4', .5), (9, 'F5', 1), (10, 'E5', .5), (10.5, 'D5', .5), (11, 'C5', 1),
              (12, 'B4', 1), (13, 'G#4', .5), (13.5, 'A4', .5), (14, 'B4', 1), (15, 'E5', 1),
              (16, 'E5', .5), (16.5, 'F5', .5), (17, 'E5', .5), (17.5, 'D5', .5), (18, 'C5', 1), (19, 'A4', 1),
              (20, 'F5', 1.5), (21.5, 'E5', .5), (22, 'D5', 1), (23, 'A4', 1),
              (24, 'D5', .5), (24.5, 'F5', .5), (25, 'Bb4', 1), (26, 'D5', 1), (27, 'F5', 1),
              (28, 'E5', 1), (29, 'D5', .5), (29.5, 'B4', .5), (30, 'G#4', 1), (31, 'B4', 1)]   # 夜の両替商（イの短調）


def _c6_walk(m, st, cn, nxt, v=1.0):
    """はじくコントラバスの歩く低音：根音・3度・5度・次の和音へ半音で寄る"""
    r = chord(cn, 2); n0 = chord(nxt, 2)[0]
    a = n0 * 2 ** (-1 / 12) if n0 * 2 ** (-1 / 12) < r[2] else n0 * 2 ** (1 / 12)
    for i, f in enumerate((r[0], r[1], r[2], a)): m.add('orgd', st + i, p_upright_pizz(f, (0.6 if i == 0 else 0.45) * v), pan=-0.05)


def _c6_qanun_run(m, q, cn, v=1.0, n=8, up=True):
    """カーヌーンの駆け上がり（和音の音を16分で）"""
    t = sorted(f for o in (4, 5) for f in chord(cn, o) if f <= hz('G5'))
    seq = t[-n:] if up else t[-n:][::-1]
    for i, f in enumerate(seq): m.add('pluck', q + i * 0.25, p_qanun(f, (0.28 + 0.02 * i) * v), pan=0.4)


@song('sketch_ch6_instruments')
def sketch_ch6_instruments(p=None):
    """6章の楽器の紹介（商人の国）：ニの長調・108・4拍子・32小節。2小節ずつ：ミュゼットのアコーディオン → マンドリン（トレモロ）→ ブズーキ → ウード → カーヌーン → 市場のクラリネット →
    ガットギターのかき鳴らし → はじくコントラバス → ダルブッカ → カホン（積み荷の木箱）→ カスタネット → パルマ（手拍子）→ そろばんの珠 → 金貨の流れ → 天秤の皿 → 最後の2小節で全部"""
    prog = (C6_PROG_MAJ * 4)[:32]
    mel2 = [r for r in C6_MEL_MAJ if r[0] < 8]

    def extra(m, b, st, cf, cn):
        k = b // 2; first = b % 2 == 0; allx = k == 15
        if first and k == 0:
            for q, nn, l in mel2: m.add('lead', st + q, v_musette(hz(nn), l * m.beat * 0.92, 0.5), pan=0.1)
        if first and k == 1:
            for q, nn, l in mel2: _mando_roll(m, st + q, hz(nn), l, 0.6, 0.15)
        if first and k == 2:
            for q, nn, l in mel2: m.add('lead', st + q, p_bouzouki(hz(nn), 0.6), pan=0.15)
        if first and k == 3:
            for q, nn, l in mel2: m.add('lead', st + q, p_oud(hz(nn) / 2, 0.7), pan=0.0)
        if k == 4 or allx: _c6_qanun_run(m, st, cn, 1.2, 8); _c6_qanun_run(m, st + 2, cn, 1.0, 8, False)
        if first and k == 5:
            for q, nn, l in mel2: m.add('lead', st + q, v_bazaar_clarinet(hz(nn) / 2, l * m.beat * 0.92, 0.5), pan=0.0)
        if k == 6 or allx:
            for q, dn in ((0, True), (1, False), (1.5, True), (2, True), (3, False), (3.5, True)): _rasgueado(m, st + q, cn, 0.9 if q in (0, 2) else 0.6, dn)
        if k == 7 or allx: _c6_walk(m, st, cn, prog[(b + 1) % len(prog)])
        if k == 8 or allx:
            for q, kd in ((0, 'doum'), (0.5, 'tek'), (1.5, 'tek'), (2, 'doum'), (3, 'tek'), (3.5, 'ka'), (3.75, 'ka')): m.add('fx', st + q, p_darbuka_c(kd, 0.5), pan=0.15)
        if k == 9 or allx:
            for q, kd in ((0, 'bass'), (1, 'slap'), (1.5, 'bass'), (2.5, 'bass'), (3, 'slap')): m.add('fx', st + q, p_cajon(kd, 0.55), pan=-0.1)
        if k == 10 or allx:
            for q in (0.5, 1, 1.5, 2.5, 2.75, 3, 3.5): m.add('fx', st + q, p_castanets(0.35), pan=0.35)
        if k == 11 or allx:
            for q in (1, 3): m.add('fx', st + q, p_palmas(0.5, b * 4 + q), pan=-0.3)
        if k == 12 or allx:
            for i in range(8): m.add('fx', st + 3 + i * 0.125, p_abacus(0.35, b * 16 + i), pan=0.3)
            for i in range(4): m.add('fx', st + 1 + i * 0.25, p_abacus(0.3, b * 16 + 8 + i), pan=0.3)
        if (k == 13 and first) or allx: m.add('fx', st + 2.5, p_coin_flow(0.45, 6, b), pan=0.2)
        if (k == 14 and first) or (allx and first): m.add('fx', st, p_scale_pan(hz('E4'), 0.5), pan=0.0)
        if allx:
            for q, nn, l in mel2: _mando_roll(m, st + q, hz(nn), l, 0.45, 0.15); m.add('lead', st + q, v_musette(hz(nn) / 2, l * m.beat * 0.92, 0.35), pan=-0.1)

    cfg = dict(padwave='saw', padcut=900, pad=0.0, leadwave='tri', lead=0.6, lead_dly=0.15, bass_pat=[(0, 1.8, 1), (2, 1.8, 1)], basswave='sq', bass=0.0, kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0,
               org_rev=0.3, rev=(1.8, 4500), rev_level=1.0, dly_beats=0.75, org1=0.5, org2=0.5, orgd=0.6, pluck=0.6, fx=3.0, crash_bars=())
    cfg.update(p or {})
    return image(108, 4, prog, [], cfg, extra)


def _c6_market(m, b, st, cn, nxt, v=1.0, palmas=False, cast=False):
    """商人の国の土台：カホンとダルブッカ（マクスーム）、ガットギターのかき鳴らし、はじくコントラバスの歩み、アコーディオンの後打ち、帳簿をはじくそろばん、ときどき金貨"""
    for q, kd in ((0, 'bass'), (1, 'slap'), (1.5, 'bass'), (2.5, 'bass'), (3, 'slap')): m.add('fx', st + q, p_cajon(kd, 0.45 * v), pan=-0.3)
    for q, kd in ((0, 'doum'), (0.5, 'tek'), (1.5, 'tek'), (2, 'doum'), (3, 'tek'), (3.5, 'ka'), (3.75, 'ka')): m.add('fx', st + q, p_darbuka_c(kd, 0.32 * v), pan=0.35)
    for q, dn in ((0, True), (1.5, False), (2, True), (3, True), (3.5, False)): _rasgueado(m, st + q, cn, (0.6 if q in (0, 2) else 0.4) * v, dn, -0.4)
    _c6_walk(m, st, cn, nxt, v)
    for q in (1, 3): m.add('org1', st + q, v_musette(chord(cn, 4)[1] if chord(cn, 4)[1] <= hz('C5') else chord(cn, 3)[1], 0.35 * m.beat, 0.26 * v), pan=0.4)
    for i in range(4): m.add('fx', st + 3 + i * 0.25, p_abacus(0.2 * v, b * 8 + i), pan=0.35)
    if b % 2 == 1: m.add('fx', st + 2.5, p_coin_flow(0.3 * v, 4, b), pan=0.25)
    if palmas:
        for q in (1, 3): m.add('fx', st + q, p_palmas(0.3 * v, b * 4 + q), pan=-0.3)
    if cast:
        for q in (0.5, 1.5, 2.5, 2.75, 3.5): m.add('fx', st + q, p_castanets(0.2 * v), pan=0.4)


@song('sketch_ch6_img_a')
def sketch_ch6_img_a(p=None):
    """6章のイメージ A「金貨の行き交う港市」：ニの長調・120・4拍子・16小節（32秒）。お金が動き、各地の品と人が集まる、にぎやかで豊かな港の市場。
    1〜8：カホンとダルブッカ・ガットギター・はじくコントラバスの歩み・そろばんと金貨の土台の上で、マンドリンのトレモロとアコーディオンが旋律、ブズーキが合いの手、句の終わりにカーヌーンが駆け上がる
    9〜16：ブズーキとウードが旋律、クラリネットが3度下でハモる、マンドリンのトレモロが上で長く、パルマとカスタネットが加わり、9・13小節目に天秤の皿
    【進行】I–V/ii–ii–V–I–V/IV–IV–V（行き交う和音）"""
    prog = C6_PROG_MAJ * 2
    mel = C6_MEL_MAJ

    def extra(m, b, st, cf, cn):
        big = b >= 8
        _c6_market(m, b, st, cn, prog[(b + 1) % len(prog)], 1.0, big, big)
        if b % 4 == 3: _c6_qanun_run(m, st + 2, cn, 1.0)
        if not big and b % 2 == 1: m.add('org2', st, p_bouzouki(chord(cn, 4)[1], 0.35), pan=-0.35); m.add('org2', st + 1.5, p_bouzouki(chord(cn, 4)[2], 0.3), pan=-0.35)
        if big:
            m.add('org1', st, v_musette(chord(cn, 3)[1] * 2 if chord(cn, 3)[1] * 2 <= hz('B4') else chord(cn, 3)[1], 3.8 * m.beat, 0.14), pan=-0.2)
            if b in (8, 12): m.add('fx', st, p_scale_pan(hz('E4'), 0.4), pan=0.0)
        if b == 0:
            for q, nn, l in mel:
                f = hz(nn); d = l * m.beat * 0.92
                _mando_roll(m, q, f, l, 0.5, 0.25); m.add('lead', q, v_musette(f / 2, d, 0.32), pan=-0.25)
                Q = 32 + q; tones = chord(prog[int(Q // 4)])
                m.add('lead', Q, p_bouzouki(f, 0.55), pan=0.2); m.add('org2', Q, p_oud(f / 2, 0.5), pan=-0.25)
                m.add('org2', Q, v_bazaar_clarinet(_tone_below(f, tones) / 2 if _tone_below(f, tones) / 2 >= hz('D4') else _tone_below(f, tones), d, 0.3, False), pan=-0.3)
                if l >= 1: _mando_roll(m, Q, chord(prog[int(Q // 4)], 5)[2] if chord(prog[int(Q // 4)], 5)[2] <= hz('G5') else chord(prog[int(Q // 4)], 4)[2], l, 0.22, 0.4)

    cfg = dict(padwave='saw', padcut=900, pad=0.0, leadwave='tri', lead=0.55, lead_dly=0.15, bass_pat=[(0, 1.8, 1)], basswave='sq', bass=0.0, kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0,
               org_rev=0.3, rev=(1.8, 4500), rev_level=1.0, dly_beats=0.75, org1=0.5, org2=0.5, orgd=0.6, pluck=0.6, fx=0.9, crash_bars=())
    cfg.update(p or {})
    m, x = image(120, 4, prog, [], cfg, extra)
    return m, _level_sections(m, x, [0, 8])


@song('sketch_ch6_img_b')
def sketch_ch6_img_b(p=None):
    """6章のイメージ B「夜の両替商」：イの短調・112・4拍子・16小節（約34秒）。お金が裏でも動く、豊かで少し危うい商人の国（新しい作り方のシリアスな決まりの内で）。
    1〜8：ダルブッカとカホン・ガットギターのかき鳴らし・はじくコントラバス・そろばんが休まず帳簿をはじく上で、ウードが旋律、カーヌーンが細かく飾り、アコーディオンが和音を長く
    9〜16：市場のクラリネットが節回しで旋律、ウードが1オクターブ下で、マンドリンのトレモロとブズーキが上で、カスタネット、9・13小節目に天秤の皿、金貨が2拍目の裏ごとに
    【進行】i–♭VII–♭VI–V7–i–iv–♭II–V7（下っていく和音とナポリ）"""
    prog = C6_PROG_MIN * 2
    mel = C6_MEL_MIN

    def extra(m, b, st, cf, cn):
        big = b >= 8
        _c6_market(m, b, st, cn, prog[(b + 1) % len(prog)], 0.95, False, big)
        for i in range(8): m.add('fx', st + i * 0.5, p_abacus(0.14, b * 20 + i), pan=0.35)   # そろばんが休まず
        m.add('org1', st, v_musette(chord(cn, 3)[0], 3.8 * m.beat, 0.16), pan=-0.2); m.add('org1', st, v_musette(chord(cn, 3)[2], 3.8 * m.beat, 0.12), pan=0.2)
        if not big and b % 2 == 1: _c6_qanun_run(m, st + 2, cn, 0.9)
        if big:
            m.add('fx', st + 1.5, p_coin_flow(0.25, 3, b + 50), pan=-0.25)
            if b in (8, 12): m.add('fx', st, p_scale_pan(hz('E4'), 0.4), pan=0.0)
            if b % 4 == 3: _c6_qanun_run(m, st + 2, cn, 1.0)
        if b == 0:
            for q, nn, l in mel:
                f = hz(nn); d = l * m.beat * 0.92
                m.add('lead', q, p_oud(f, 1.0), pan=0.05); m.add('org2', q, p_oud(f / 2, 0.4), pan=-0.3)
                if l >= 1: m.add('pluck', q + 0.5, p_qanun(f * 2 if f * 2 <= hz('G5') else f, 0.18), pan=0.4)
                Q = 32 + q; tones = chord(prog[int(Q // 4)])
                m.add('lead', Q, v_bazaar_clarinet(f, d, 0.5, l >= 1), pan=0.05); m.add('org2', Q, p_oud(f / 2, 0.45), pan=-0.15)
                if l >= 1: _mando_roll(m, Q, chord(prog[int(Q // 4)], 5)[0] if chord(prog[int(Q // 4)], 5)[0] <= hz('G5') else chord(prog[int(Q // 4)], 4)[0], l, 0.2, 0.4)
                if l >= 1: m.add('org2', Q, p_bouzouki(_tone_below(f, tones), 0.28), pan=-0.4)

    cfg = dict(padwave='saw', padcut=900, pad=0.0, leadwave='tri', lead=0.55, lead_dly=0.15, bass_pat=[(0, 1.8, 1)], basswave='sq', bass=0.0, kicks=[], kick=0.45, claps=[], hat_step=0, hat=0.0,
               org_rev=0.3, rev=(1.9, 4500), rev_level=1.05, dly_beats=0.75, org1=0.5, org2=0.5, orgd=0.6, pluck=0.6, fx=0.9, crash_bars=())
    cfg.update(p or {})
    m, x = image(112, 4, prog, [], cfg, extra)
    return m, _level_sections(m, x, [0, 8])


LAYER_OF = {'sketch_ch0_redo1_layer': 'sketch_ch0_redo1_awake'}   # 重ねる音 → 元の曲（元の曲と同じ倍率で大きさを揃える）


def master_layer(xb, xl, ceil_db=-1.0):
    """重ねる音を、元の曲を master した時と同じ倍率で仕上げる（ゲームでは2つが同時に鳴るので、別々に -16 へ揃えない）"""
    def pre(x):
        x = x - x.mean(0)
        return np.stack([hp(x[:, 0], 28, 2), hp(x[:, 1], 28, 2)], 1)
    yb = master(xb)
    g = 10 ** ((sfxlib.loudness(yb.mean(1), win=0.4, phone=True) - sfxlib.loudness(pre(xb).mean(1), win=0.4, phone=True)) / 20)
    return limiter(deess(pre(xl) * g), ceil_db)


def main():
    args = sys.argv[1:]
    out = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Resources', 'Audio', 'BGM')
    if '--out' in args:
        i = args.index('--out'); out = args[i + 1]; del args[i:i + 2]
    report = '--report' in args
    args = [a for a in args if a != '--report']
    os.makedirs(out, exist_ok=True)
    for name in args:
        m, x = SONGS[name]()
        if report: analyze(x, name + '（仕上げ前）')
        if name in LAYER_OF: y = master_layer(SONGS[LAYER_OF[name]]()[1], x)   # 重ねる音は元の曲と同じ倍率で
        else: y = master(x)
        path = os.path.join(out, name + '.wav')
        write_wav(path, y, stereo=True)
        if os.path.abspath(out).endswith(os.path.join('Audio', 'BGM')): write_meta(path, bgm=True)
        print(f'{name}  {len(y) / SR:.1f}秒')
        if report:
            analyze(y, name + '（仕上げ後）')
            for k, (l, r) in m.stems.items():
                print(f'  stem {k}: {20 * np.log10(np.sqrt(np.mean(((l + r) / 2) ** 2)) + 1e-12):.1f} dB')


if __name__ == '__main__':
    main()
