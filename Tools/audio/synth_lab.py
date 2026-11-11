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


def v_lead(f, dur, vel=0.4):
    """主旋律：細い矩形波とノコギリ波。フィルターが出だしで明るく開いて少し閉じ、遅れて揺れ（ビブラート）が入る"""
    n = int((dur + 0.3) * SR); t = np.arange(n) / SR
    vib = 1 + 0.005 * np.sin(2 * np.pi * 5.2 * t) * np.clip((t - 0.25) / 0.3, 0, 1)
    x = square(f * vib, n, 0.32) * 0.55 + saw(f * vib * 1.003, n) * 0.45
    fenv = 1300 + 2600 * np.exp(-t / 0.15) + 500 * np.clip(t / 1.0, 0, 1)
    x = tame(lowpass(x, fenv, 1.1), 4)
    return x * adsr(n, 0.012, 0.3, 0.75, 0.18, dur) * vel


def v_pluck(f, vel=0.3):
    """細かい音型：三角波を短くはじく（フィルターが一瞬だけ開く）"""
    n = int(0.35 * SR); t = np.arange(n) / SR
    x = tri(f, n) * 0.7 + square(f, n, 0.5) * 0.3
    x = lowpass(x, 600 + 3500 * np.exp(-t / 0.03), 1.0)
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
                for j, nn in enumerate(vo): m.add('chant', st, OB.monk_chant(hz(nn) / 2, 4 * m.beat * 0.98, 0.9 if j == 0 else 0.75, 'o', 4, 0.3 if j == 0 else 0.0), pan=(-0.3, -0.1, 0.1, 0.3)[j])
            else:
                for nn in vo[1:]: m.add('choir', st, v_choir(hz(nn), 4 * m.beat * 0.98, 0.75))
            tones = [hz(x) * 2 for x in vo]
            for i, k in enumerate([0, 1, 2, 3, 2, 1, 2, 3]):
                m.add('pluck', st + i * 0.5, v_pluck(tones[k], 0.6 + 0.15 * b), pan=-0.45 if i % 2 == 0 else 0.45)
        if b >= 4:
            tones = [hz(x) * 2 for x in vo]
            order = [0, 1, 2, 3, 2, 1, 2, 3] * 2
            for i, k in enumerate(order):
                m.add('pluck', st + i * 0.25, v_pluck(tones[k], 1.0 if i % 4 == 0 else 0.7), pan=-0.45 if i % 2 == 0 else 0.45)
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
                if base != 16: m.add('lead', base + q, v_lead(hz(nn), l * m.beat * 0.92, 0.85 if base == 80 else 1.0))
            else:
                m.add('lead', base + q, v_lead(hz(nn), l * m.beat * 0.92, 0.85 if base == 80 else 1.0))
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
    q = dict(organic=True, pad=1.0, hat=0.55); q.update(p or {})
    return lab_ch8_road(q)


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
        y = master(x)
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
