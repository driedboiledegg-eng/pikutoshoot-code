# 効果音・BGM を合成する部品（2026-11-09）
# 録音した素材を使わず、計算だけで音を作る。出力は 44.1kHz・16bit の wav
import numpy as np
import wave, os
from scipy import signal

SR = 44100
rng = np.random.default_rng(20261109)


def seed(n):
    """音ごとに乱数を決め直す（作り直しても同じ音になるように）。
    ★ 2026-11-09：rng を作り直すのではなく、同じ rng の状態を入れ替える（作り直すと、from sfxlib import * で
    rng を持っている make_se.py 側は古い rng を使い続け、作る順番で音が変わっていた）"""
    rng.bit_generator.state = np.random.default_rng(n).bit_generator.state


def n_of(d): return int(SR * d)
def t_of(d): return np.arange(n_of(d)) / SR


def pad(x, n):
    if len(x) >= n: return x[:n]
    return np.concatenate([x, np.zeros(n - len(x))])


def mix(*parts, length=None):
    """(開始秒, 波形) か 波形 を重ねる"""
    items = [(0.0, p) if not isinstance(p, tuple) else p for p in parts]
    n = length and n_of(length) or max(n_of(s) + len(w) for s, w in items)
    out = np.zeros(n)
    for s, w in items:
        a = n_of(s)
        if a >= n: continue
        m = min(len(w), n - a)
        out[a:a + m] += w[:m]
    return out


# ━━━ 包絡（音の大きさの形）━━━
def env_ad(n, a=0.003, curve=3.0):
    """立ち上がり a 秒のあと、curve 乗で 0 まで下がる"""
    x = np.ones(n)
    na = min(n, max(1, n_of(a)))
    x[:na] = np.linspace(0, 1, na)
    rest = n - na
    if rest > 0: x[na:] = (1 - np.linspace(0, 1, rest)) ** curve
    return x


def env_exp(n, tau):
    """指数で減る（tau 秒で 1/e）"""
    return np.exp(-np.arange(n) / SR / tau)


def env_bell(n, peak=0.4, sharp=2.0):
    """山なり（peak の位置で一番大きい）"""
    t = np.linspace(0, 1, n)
    up = (t / peak).clip(0, 1); dn = ((1 - t) / (1 - peak)).clip(0, 1)
    return np.where(t < peak, up, dn) ** sharp


def env_adsr(n, a=0.01, d=0.1, s=0.7, r=0.2):
    x = np.full(n, s)
    na, nd, nr = n_of(a), n_of(d), n_of(r)
    na = min(na, n); x[:na] = np.linspace(0, 1, na)
    nd = min(nd, n - na); x[na:na + nd] = np.linspace(1, s, nd)
    nr = min(nr, n)
    if nr > 0: x[n - nr:] *= np.linspace(1, 0, nr)
    return x


def fade(x, fin=0.002, fout=0.01):
    x = x.copy()
    a, b = min(len(x), n_of(fin)), min(len(x), n_of(fout))
    if a: x[:a] *= np.linspace(0, 1, a)
    if b: x[-b:] *= np.linspace(1, 0, b)
    return x


# ━━━ 音のもと ━━━
def noise(d): return rng.uniform(-1, 1, n_of(d))


def pink(d):
    """ピンクノイズ（低い音が多い。風・砂・布の音に）"""
    n = n_of(d)
    w = rng.standard_normal(n)
    b, a = [0.049922035, -0.095993537, 0.050612699, -0.004408786], [1, -2.494956002, 2.017265875, -0.522189400]
    x = signal.lfilter(b, a, w)
    return x / (np.abs(x).max() + 1e-9)


def phase(freq, n):
    f = np.broadcast_to(np.asarray(freq, dtype=float), (n,))
    return np.cumsum(f) / SR


def sine(freq, d, ph=0.0):
    n = n_of(d); return np.sin(2 * np.pi * phase(freq, n) + ph)


def saw(freq, d):
    """のこぎり波（帯域を抑えて耳障りにしない）"""
    n = n_of(d); p = phase(freq, n)
    f0 = float(np.mean(np.broadcast_to(np.asarray(freq, dtype=float), (n,))))
    k = max(1, int(min(40, SR / 2 / max(f0, 20) * 0.8)))
    out = np.zeros(n)
    for i in range(1, k + 1):
        out += np.sin(2 * np.pi * i * p) / i
    return out * 0.6


def square(freq, d, k=15):
    n = n_of(d); p = phase(freq, n)
    out = np.zeros(n)
    for i in range(1, 2 * k, 2):
        out += np.sin(2 * np.pi * i * p) / i
    return out * 0.8


def glide(f0, f1, d, curve=1.0):
    """f0 から f1 へ（curve>1 で始めに速く変わる）"""
    t = np.linspace(0, 1, n_of(d))
    return f1 + (f0 - f1) * (1 - t) ** curve


def modal(f0, ratios, decays, d, amps=None, detune=0.0):
    """叩いた物の響き（金属・木・ガラス）。ratios：倍音の比、decays：各倍音の減る秒数"""
    n = n_of(d); t = np.arange(n) / SR
    amps = amps or [1.0 / (i + 1) ** 0.7 for i in range(len(ratios))]
    out = np.zeros(n)
    for r, dc, a in zip(ratios, decays, amps):
        f = f0 * r * (1 + rng.uniform(-detune, detune))
        if f >= SR / 2: continue
        out += a * np.sin(2 * np.pi * f * t + rng.uniform(0, 6.28)) * np.exp(-t / dc)
    return out


METAL = [1.0, 2.32, 4.25, 6.63, 9.38, 12.1]       # 金属の板（打ち合う音）
BAR = [1.0, 2.756, 5.404, 8.933]                  # 金属の棒
BELL = [0.5, 1.0, 1.19, 1.5, 2.0, 2.5, 3.0]       # 鐘
GLASS = [1.0, 2.61, 4.83, 7.3]                    # ガラス・水晶
WOOD = [1.0, 2.9, 5.8]                            # 木


def pluck(freq, d, damp=0.996, bright=0.5):
    """はじいた弦（Karplus-Strong）"""
    n = n_of(d); p = max(2, int(SR / freq))
    buf = rng.uniform(-1, 1, p)
    buf = signal.lfilter([bright, 1 - bright], [1], buf)
    out = np.zeros(n)
    for i in range(n):
        j = i % p
        out[i] = buf[j]
        buf[j] = damp * 0.5 * (buf[j] + buf[(j + 1) % p])
    return out


# ━━━ 音を削る・整える ━━━
def lp(x, fc, order=2):
    fc = min(fc, SR / 2 * 0.95)
    return signal.sosfilt(signal.butter(order, fc, 'low', fs=SR, output='sos'), x)


def hp(x, fc, order=2):
    return signal.sosfilt(signal.butter(order, fc, 'high', fs=SR, output='sos'), x)


def bp(x, lo, hi, order=2):
    hi = min(hi, SR / 2 * 0.95)
    return signal.sosfilt(signal.butter(order, [lo, hi], 'band', fs=SR, output='sos'), x)


def sweep_bp(x, fc, q=2.0):
    """中心の高さが動くバンドパス（ヒュッという風切りに）。fc は配列"""
    fc = np.broadcast_to(np.asarray(fc, dtype=float), x.shape)
    out = np.zeros_like(x); low = band = 0.0
    qinv = 1.0 / q
    f = 2 * np.sin(np.pi * np.clip(fc, 20, SR / 6) / SR)
    for i in range(len(x)):
        high = x[i] - low - qinv * band
        band += f[i] * high
        low += f[i] * band
        out[i] = band
    return out


def sweep_lp(x, fc, q=0.8):
    fc = np.broadcast_to(np.asarray(fc, dtype=float), x.shape)
    out = np.zeros_like(x); low = band = 0.0
    qinv = 1.0 / q
    f = 2 * np.sin(np.pi * np.clip(fc, 20, SR / 6) / SR)
    for i in range(len(x)):
        high = x[i] - low - qinv * band
        band += f[i] * high
        low += f[i] * band
        out[i] = low
    return out


def drive(x, amt=2.0):
    """軽く歪ませて芯を出す"""
    return np.tanh(x * amt) / np.tanh(amt)


def reverb(x, size=0.6, wet=0.25, damp=4000, tail=None):
    """減っていくノイズを畳み込む簡単な残響。size：残響の秒数"""
    tail = tail if tail is not None else size
    ir_n = n_of(size)
    ir = rng.standard_normal(ir_n) * np.exp(-np.arange(ir_n) / SR / (size / 6.9))
    ir = lp(ir, damp)
    ir[:n_of(0.008)] *= np.linspace(0, 1, n_of(0.008))
    ir /= np.sqrt(np.sum(ir ** 2)) + 1e-9
    y = signal.fftconvolve(np.concatenate([x, np.zeros(n_of(tail))]), ir)[:len(x) + n_of(tail)]
    dry = np.concatenate([x, np.zeros(n_of(tail))])
    return dry * (1 - wet * 0.5) + y * wet


def trim_silence(x, thr=0.0015):
    idx = np.where(np.abs(x) > thr)[0]
    if len(idx) == 0: return x
    return x[:idx[-1] + n_of(0.01)]


# ━━━ 書き出し ━━━
def normalize(x, peak_db=-1.0):
    m = np.abs(x).max()
    if m < 1e-9: return x
    return x / m * 10 ** (peak_db / 20)


def write_wav(path, x, stereo=False):
    """x：モノラルは 1次元、ステレオは (n,2)"""
    x = np.clip(x, -1, 1)
    data = (x * 32767).astype('<i2')
    with wave.open(path, 'wb') as w:
        w.setnchannels(2 if stereo else 1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())


def loudness(x, win=0.05, phone=True):
    """一番大きい win 秒の平均の大きさ（dB）。耳で感じる大きさに近い
    phone：スマホのスピーカーで出ない 200Hz より下を除いて測る（低音だけの音が小さく聞こえないように）"""
    if phone: x = hp(x, 200, 2)
    n = max(1, n_of(win))
    if len(x) <= n: return 20 * np.log10(np.sqrt(np.mean(x ** 2)) + 1e-9)
    c = np.cumsum(np.concatenate([[0], x ** 2]))
    m = (c[n:] - c[:-n]) / n
    return 10 * np.log10(m.max() + 1e-12)


def limit(x, ceil_db=-1.0):
    """飛び出た所だけ丸めて、上限を超えないようにする"""
    c = 10 ** (ceil_db / 20)
    knee = c * 0.7
    y = x.copy()
    over = np.abs(y) > knee
    y[over] = np.sign(y[over]) * (knee + (c - knee) * np.tanh((np.abs(y[over]) - knee) / (c - knee)))
    return y


META = """fileFormatVersion: 2
guid: {guid}
AudioImporter:
  externalObjects: {{}}
  serializedVersion: 7
  defaultSettings:
    serializedVersion: 2
    loadType: {load}
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 1
    quality: {quality}
    conversionMode: 0
    preloadAudioData: 1
  platformSettingOverrides: {{}}
  forceToMono: {mono}
  normalize: 0
  loadInBackground: {bg}
  ambisonic: 0
  3D: 1
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""


def write_meta(path, bgm=False):
    """Unity の読み込み設定（.meta）。normalize は 0（Unity に大きさを揃え直させない。作る時に揃えてある）
    効果音：読み込み時に展開・モノラル。BGM：少しずつ読む（Streaming）・ステレオ・品質 0.5（2026-11-09 に 0.7 から下げた。曲が多くなるのでゲームの容量を抑える）。
    すでにある時は guid を変えずに書き直す"""
    import re, uuid
    meta = path + '.meta'
    guid = uuid.uuid4().hex
    if os.path.exists(meta):
        m = re.search(r'guid: (\w+)', open(meta).read())
        if m: guid = m.group(1)
    with open(meta, 'w', newline='\n') as f:
        f.write(META.format(guid=guid, load=2 if bgm else 0, quality=0.5 if bgm else 1,
                            mono=0 if bgm else 1, bg=1 if bgm else 0))


# ━━━━━━━━━━ 自然な音の部品（2026-11-09）━━━━━━━━━━
# 波（sin・のこぎり・四角）を直接鳴らすと機械っぽくなる。現実の音は「物」が叩かれ・こすられて響く。
# ここでは、ノイズで「響く物」を鳴らし、不規則さと部屋の響きを足す。

# 響く物：(高さの比, 減る秒数の比, 大きさ) の並び。高さは基準の周波数に掛ける
MAT = {
    'wood':    [(1.0, 1.0, 1.0), (2.57, 0.45, 0.45), (4.1, 0.25, 0.25), (6.2, 0.15, 0.12)],
    'hollow':  [(1.0, 1.0, 1.0), (1.47, 0.6, 0.3), (2.9, 0.35, 0.35), (4.6, 0.2, 0.15)],   # 中が空いた木
    'metal':   [(1.0, 1.0, 1.0), (1.59, 0.9, 0.7), (2.14, 0.8, 0.5), (2.65, 0.7, 0.45), (3.16, 0.6, 0.3),
                (3.91, 0.5, 0.25), (4.95, 0.4, 0.18), (6.1, 0.3, 0.12)],
    'crystal': [(1.0, 1.0, 1.0), (2.76, 0.7, 0.35), (5.4, 0.45, 0.18), (8.93, 0.3, 0.08)],
    'flesh':   [(1.0, 1.0, 1.0), (1.9, 0.5, 0.5), (3.3, 0.3, 0.3)],                        # 体（すぐ止まる）
    'stone':   [(1.0, 1.0, 1.0), (1.8, 0.6, 0.6), (2.9, 0.4, 0.5), (4.3, 0.25, 0.3), (6.0, 0.15, 0.2)],
}


def resonate(x, f0, tau, mat='wood', jitter=0.015):
    """x（叩いた・こすった力）で「物」を鳴らす。f0：一番低い響きの高さ、tau：その響きが減る秒数"""
    out = np.zeros(len(x))
    for r, tr, a in MAT[mat]:
        f = f0 * r * (1 + rng.uniform(-jitter, jitter))
        if f > SR * 0.45: continue
        rr = np.exp(-1.0 / (max(tau * tr, 0.002) * SR))
        th = 2 * np.pi * f / SR
        out += a * signal.lfilter([1 - rr], [1, -2 * rr * np.cos(th), rr * rr], x)
    return out


def strike(hard=0.5, d=0.02):
    """叩いた瞬間の力。hard：1 に近いほど硬い（短く明るい）。細かいざらつきを混ぜる"""
    n = n_of(d)
    tau = 0.0004 + (1 - hard) * 0.004
    x = rng.standard_normal(n) * np.exp(-np.arange(n) / SR / tau)
    for _ in range(int(2 + 4 * (1 - hard))):            # 当たり方のむら（一瞬で何回か触れる）
        k = int(rng.uniform(0, min(n, n_of(0.006))))
        x[k:] += rng.standard_normal(n - k) * np.exp(-np.arange(n - k) / SR / (tau * 0.6)) * rng.uniform(0.2, 0.6)
    return lp(x, 1500 + hard * 9000)


def turb(n, rate=35, depth=0.5):
    """風の乱れ（大きさが不規則に揺れる）"""
    m = lp(rng.standard_normal(n + 2000), rate)[2000:]
    m = m / (np.abs(m).max() + 1e-9)
    return np.clip(1 + depth * m, 0, 2)


def swish(d, f0, f1, q=1.3, peak=0.4, depth=0.5, color='pink'):
    """風切り：中心の高さが f0→f1 へ動き、大きさが乱れる"""
    n = n_of(d)
    src = pink(d) if color == 'pink' else noise(d)
    fc = f0 * (f1 / f0) ** np.linspace(0, 1, n) ** 0.8
    fc = fc * (1 + 0.06 * lp(rng.standard_normal(n), 20) / 0.05).clip(0.8, 1.2)   # 高さも少し揺れる
    return sweep_bp(src, fc, q) * env_bell(n, peak, 1.4) * turb(n, 40, depth)


def body_thump(d, f0=110, tau=0.05, hard=0.3):
    """やわらかい物が当たるドッ（体・土・布に包まれた物）。sin ではなくノイズで低い響きを鳴らす"""
    x = pad(strike(hard, 0.03), n_of(d))
    return resonate(x, f0, tau, 'flesh', 0.03) * 6


def pulses(f, d, jitter=0.03, shimmer=0.15):
    """声帯のような揺れるパルス（うなり声に）。f は配列でもよい"""
    n = n_of(d)
    f = np.broadcast_to(np.asarray(f, dtype=float), (n,))
    out = np.zeros(n); t = 0.0
    while True:
        i = int(t)
        if i >= n: break
        out[i] = 1 + rng.uniform(-shimmer, shimmer)
        t += SR / (f[i] * (1 + rng.uniform(-jitter, jitter)))
    return lp(out, 2500)


def formant(x, freqs, bws, gains):
    """声の口の形（母音のような響き）"""
    y = np.zeros(len(x))
    for f, b, g in zip(freqs, bws, gains):
        y += bp(x, max(40, f - b / 2), f + b / 2) * g
    return y


def room(x, wet=0.12, size=0.18):
    """小さな石の部屋の響き（最初の跳ね返り ＋ 短い残響）。乾いた作り物っぽさを消す"""
    taps = [(0.006, 0.5), (0.011, 0.35), (0.017, 0.28), (0.023, 0.2), (0.031, 0.15)]
    y = np.concatenate([x, np.zeros(n_of(size))])
    er = np.zeros(len(y))
    for t, g in taps:
        k = n_of(t * rng.uniform(0.9, 1.1))
        er[k:] += y[:len(y) - k] * g
    er = lp(er, 3500)
    tail = reverb(x, size, 1.0, damp=3000)[:len(y)]
    tail = pad(tail - np.concatenate([x, np.zeros(n_of(size))])[:len(tail)] * 0.5, len(y))
    return y + er * wet + tail * wet * 0.6
