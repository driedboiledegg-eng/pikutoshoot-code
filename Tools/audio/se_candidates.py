# 効果音の候補を作る（2026-11-13）。ゲームの音（Assets/Resources/Audio/SE）は上書きせず、別のフォルダへ書き出して聴き比べる
#   python3 Tools/audio/se_candidates.py <出力フォルダ>
# 開発者「武器と当たる、倒すあたりはどれも違和感が強い。回復とステージクリアの音を変えたい」
#   武器・当たる・倒す：方向の違う3組（A 実感／B 軽快／C レトロ）。回復：3つ。ステージクリア：3つ
#   今の音の気になる所：当たる音が「堅い木を叩くコッ」、倒れる音が「体が地面に落ちるドサッ」（敵の倒れ方は霧になるのが基本）
import os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_se import *   # 部品（hit_obj・swish・body_thump・room・polish など）と大きさの段階
import make_se
import make_bgm as OB


def tri(freq, d):
    """三角波（レトロの丸い音）"""
    ph = phase(np.broadcast_to(np.asarray(freq, float), (n_of(d),)), n_of(d)) if np.ndim(freq) else phase(freq, n_of(d))
    return 2 * np.abs(2 * (ph % 1.0) - 1) - 1


def soft_sq(freq, d, k=7):
    """やわらかい矩形波（倍音を7つまで）"""
    return square(freq, d, k)


def mist_puff(d=0.45, f0=1400, f1=500, v=1.0):
    """霧が散る「フワッ」：息のようなノイズが広がって薄れる"""
    n = n_of(d)
    x = sweep_bp(pink(d), np.geomspace(f0, f1, n), 1.2) * env_curve(n, [(0, 0), (0.03, 1.0), (d * 0.5, 0.45), (d, 0)])
    return nz(lp(x, 2600)) * v


# ━━━━━━━━━━ A 実感：刃の風切り・斬る手応え・霧が散る ━━━━━━━━━━
def a_melee_swing():
    """振る：ヒュッ（刃が空気を切る鋭い風。下に腕の重さ）"""
    d = 0.2
    air = nz(swish(d, 350, 2200, 1.8, 0.3, 0.5))
    low = nz(swish(d, 140, 420, 1.0, 0.3, 0.4)) * 0.6
    return room(fade(air + low, 0.003, 0.04), 0.06)


def a_ranged_shot():
    """撃つ：ビンッ・ヒュッ（弦が弾ける＋矢が風を切って遠ざかる）"""
    d = 0.22
    string = nz(lp(pluck(110, d, damp=0.99, bright=0.3), 1500)) * env_exp(n_of(d), 0.05)
    arrow = nz(lp(swish(0.18, 1100, 500, 2.0, 0.15, 0.4), 2000)) * 0.5
    return room(fade(mix(string, (0.015, arrow), length=d), 0.001, 0.03), 0.06)


def a_throw():
    """投げる：ブォン（重い物が回りながら風を切る）"""
    d = 0.26
    n = n_of(d)
    w = nz(swish(d, 160, 700, 1.4, 0.4, 0.4))
    spin = np.clip(np.sin(2 * np.pi * phase(10, n)), 0, 1) ** 1.5
    return room(fade(w * (0.35 + spin) * env_ad(n, 0.01, 0.9), 0.004, 0.04), 0.06)


def a_enemy_hit():
    """当たる：ザシュッ（刃が入る短い裂け目の音＋鈍い手応え）"""
    d = 0.16
    slash = nz(bp(noise(d), 900, 2600)) * env_exp(n_of(d), 0.018)
    thud = nz(body_thump(d, 95, 0.045, 0.5))
    return room(fade(slash * 0.55 + thud, 0.0005, 0.03), 0.05)


def a_enemy_hit_crit():
    """会心：ザンッ（深く入る裂け目・重い手応え・低い鉄の響き）"""
    d = 0.32
    slash = nz(bp(noise(0.08), 700, 2400)) * env_exp(n_of(0.08), 0.03)
    thud = nz(body_thump(d, 70, 0.08, 0.6))
    ring = hit_obj(d, 330, 0.12, 'metal', 0.5) * 0.3
    return room(fade(mix(slash * 0.6, thud, (0.005, ring), length=d), 0.0005, 0.05), 0.08)


def a_enemy_death():
    """倒れる：ドッ・フワァ（最後の一撃の重さ→体が霧になって散る）"""
    d = 0.5
    thud = nz(body_thump(0.25, 80, 0.06, 0.4))
    return room(fade(mix(thud * 0.8, (0.04, mist_puff(0.45, 1500, 450)), length=d), 0.002, 0.06), 0.1)


def a_boss_death():
    """ボスが倒れる：ドォン・ザァァ（大きな衝撃→大きな霧が長く散る・地面が低く唸る）"""
    d = 1.6
    boom = nz(body_thump(0.8, 55, 0.25, 0.5))
    rumble = nz(lp(pink(1.4), 180)) * env_curve(n_of(1.4), [(0, 0), (0.05, 1), (1.4, 0)]) * 0.5
    return room(fade(mix(boom, (0.02, rumble), (0.1, mist_puff(1.4, 1600, 300) * 0.9), length=d), 0.002, 0.2), 0.16, 0.4)


# ━━━━━━━━━━ B 軽快：短くわかりやすく、当たると小さく音程が鳴る ━━━━━━━━━━
def b_melee_swing():
    """振る：シュッ（短く軽い風切り）"""
    d = 0.12
    return room(fade(nz(swish(d, 600, 1800, 1.6, 0.25, 0.4)), 0.002, 0.03), 0.05)


def b_ranged_shot():
    """撃つ：ポッ（丸い弾が飛び出す軽い音）"""
    d = 0.12
    pop = nz(sine(glide(520, 260, d, 1.5), d)) * env_exp(n_of(d), 0.035)
    air = nz(swish(0.08, 900, 1600, 1.4, 0.2, 0.4)) * 0.3
    return room(fade(pop + pad(air, n_of(d)), 0.001, 0.02), 0.05)


def b_throw():
    """投げる：フォン（軽く回る風）"""
    d = 0.2
    n = n_of(d)
    w = nz(swish(d, 300, 900, 1.3, 0.35, 0.3))
    spin = np.clip(np.sin(2 * np.pi * phase(14, n)), 0, 1)
    return room(fade(w * (0.4 + spin * 0.8), 0.003, 0.03), 0.05)


def b_enemy_hit():
    """当たる：パスッ（短く締まった当たり＋小さな音程の手応え）"""
    d = 0.12
    tick = nz(bp(noise(0.03), 1000, 2400)) * env_exp(n_of(0.03), 0.006)
    body = nz(body_thump(d, 140, 0.03, 0.6))
    tone = nz(sine(glide(660, 600, d), d)) * env_exp(n_of(d), 0.03) * 0.4
    return room(fade(pad(tick, n_of(d)) * 0.6 + body + tone, 0.0005, 0.02), 0.05)


def b_enemy_hit_crit():
    """会心：パシィン（強い当たり＋音程が上がる二つの手応え）"""
    d = 0.28
    tick = nz(bp(noise(0.04), 900, 2400)) * env_exp(n_of(0.04), 0.01)
    body = nz(body_thump(d, 110, 0.05, 0.6))
    t1 = nz(sine(660, 0.1)) * env_exp(n_of(0.1), 0.04)
    t2 = nz(sine(990, 0.2)) * env_exp(n_of(0.2), 0.07)
    return room(fade(mix(tick * 0.6, body, t1 * 0.35, (0.05, t2 * 0.35), length=d), 0.0005, 0.04), 0.08)


def b_enemy_death():
    """倒れる：ポンッ・シュワッ（はじける軽い音→霧が泡のように消える）"""
    d = 0.4
    pop = nz(sine(glide(300, 120, 0.12, 1.4), 0.12)) * env_exp(n_of(0.12), 0.04)
    return room(fade(mix(pop, (0.03, mist_puff(0.35, 1800, 700) * 0.8), length=d), 0.001, 0.05), 0.08)


def b_boss_death():
    """ボスが倒れる：ドン・シュワァァ（大きくはじけて、霧が長く消える）"""
    d = 1.3
    pop = nz(sine(glide(200, 60, 0.4, 1.4), 0.4)) * env_exp(n_of(0.4), 0.12)
    return room(fade(mix(pop, (0.05, mist_puff(1.2, 2000, 400)), length=d), 0.001, 0.2), 0.14, 0.35)


# ━━━━━━━━━━ C レトロ：ドット絵に合う、丸く柔らかい昔のゲーム風（高い所は丸める）━━━━━━━━━━
def c_melee_swing():
    """振る：シュイッ（ノイズが下がる、丸く短い）"""
    d = 0.13
    n = n_of(d)
    return room(fade(nz(lp(sweep_bp(noise(d), np.geomspace(1400, 400, n), 1.5), 2200)) * env_exp(n, 0.05), 0.002, 0.02), 0.04)


def c_ranged_shot():
    """撃つ：ピュン（三角波が下がる）"""
    d = 0.12
    return room(fade(tri(glide(700, 220, d, 1.3), d) * env_exp(n_of(d), 0.05), 0.001, 0.02), 0.04)


def c_throw():
    """投げる：ヒュルル（三角波がゆれて回る）"""
    d = 0.2
    n = n_of(d)
    f = 350 * (1 + 0.15 * np.sin(2 * np.pi * 18 * t_of(d)))
    return room(fade(tri(f, d) * 0.5 * env_ad(n, 0.01, 0.8) + nz(lp(noise(d), 1200)) * 0.2 * env_exp(n, 0.06), 0.003, 0.03), 0.04)


def c_enemy_hit():
    """当たる：ポコッ（丸い矩形波が短く＋小さなノイズ）"""
    d = 0.1
    blip = soft_sq(glide(330, 260, d), d) * env_exp(n_of(d), 0.03)
    tick = nz(lp(noise(0.02), 2200)) * env_exp(n_of(0.02), 0.006) * 0.4
    return room(fade(blip * 0.6 + pad(tick, n_of(d)), 0.0005, 0.02), 0.04)


def c_enemy_hit_crit():
    """会心：ポコーン（二つの音が上がる）"""
    d = 0.24
    b1 = lp(soft_sq(330, 0.08, 5), 2000) * env_exp(n_of(0.08), 0.04)
    b2 = lp(soft_sq(495, 0.16, 5), 2000) * env_exp(n_of(0.16), 0.07)
    tick = nz(lp(noise(0.03), 2200)) * env_exp(n_of(0.03), 0.008) * 0.4
    return room(fade(mix(b1 * 0.6, tick, (0.06, b2 * 0.6), length=d), 0.0005, 0.03), 0.06)


def c_enemy_death():
    """倒れる：ピロロ・シュー（三角波が下がる分散音→ノイズの霧）"""
    d = 0.42
    parts = [(i * 0.05, tri(f, 0.07) * env_exp(n_of(0.07), 0.03) * 0.6) for i, f in enumerate((523, 392, 330, 262))]
    return room(fade(mix(*parts, (0.18, nz(lp(noise(0.24), 1800)) * env_curve(n_of(0.24), [(0, 0.5), (0.24, 0)]) * 0.4), length=d), 0.001, 0.04), 0.05)


def c_boss_death():
    """ボスが倒れる：ドドドン・シュワー（低い三角波が連打で下がる→長い霧）"""
    d = 1.3
    parts = [(i * 0.09, tri(f, 0.15) * env_exp(n_of(0.15), 0.08)) for i, f in enumerate((196, 165, 131, 110, 98))]
    return room(fade(mix(*parts, (0.4, nz(lp(noise(0.9), 1600)) * env_curve(n_of(0.9), [(0, 0.6), (0.9, 0)]) * 0.5), length=d), 0.001, 0.2), 0.1, 0.3)


# ━━━━━━━━━━ 回復：3つ ━━━━━━━━━━
def heal_warm():
    """回復1 温かい光：竪琴の柔らかい上がる分散和音（低め）＋ 光が満ちるような息"""
    d = 0.9
    parts = [(i * 0.07, OB.harp(note(n), 0.7, 0.5)) for i, n in enumerate(('C4', 'E4', 'G4', 'C5'))]
    glow = nz(swish(0.8, 300, 1200, 1.2, 0.5, 0.3)) * 0.25
    return room(fade(mix(*parts, glow, length=d), 0.002, 0.15), 0.18, 0.4)


def heal_spring():
    """回復2 命の泉：水がこぽこぽ湧く泡 ＋ 低い鐘のような柔らかい音"""
    d = 0.9
    parts = []
    for i in range(6):
        f0 = rng.uniform(500, 900)
        parts.append((i * 0.08 + rng.uniform(0, 0.02), nz(sine(glide(f0, f0 * 1.6, 0.06, 0.6), 0.06)) * env_exp(n_of(0.06), 0.02) * rng.uniform(0.3, 0.6)))
    bell = hit_obj(d, note('G4'), 0.4, 'crystal', 0.3) * 0.5
    return room(fade(mix(*parts, (0.05, bell), length=d), 0.002, 0.15), 0.16, 0.35)


def heal_retro():
    """回復3 レトロ：三角波の上がる分散和音（ド・ミ・ソ・ド）"""
    d = 0.6
    parts = [(i * 0.07, tri(note(n), 0.18) * env_exp(n_of(0.18), 0.08) * 0.6) for i, n in enumerate(('C5', 'E5', 'G5', 'C6'))]
    return room(fade(mix(*parts, length=d), 0.001, 0.1), 0.08)


# ━━━━━━━━━━ ステージクリア：3つ（2.5〜3.5秒）━━━━━━━━━━
def clear_fanfare():
    """クリア1 ファンファーレ：金管が勝利の短い節（ニの長調）＋ 太鼓"""
    d = 3.2
    parts = []
    for q, nn, l in ((0, 'D4', 0.15), (0.17, 'D4', 0.15), (0.34, 'D4', 0.15), (0.52, 'A4', 0.6), (1.15, 'F#4', 0.3), (1.47, 'A4', 1.5)):
        parts.append((q, OB.brass(note(nn), l, 0.5))); parts.append((q, OB.horns(note(nn) / 2, l, 0.35)))
    for f in ('D3', 'F#3', 'A3'): parts.append((1.47, OB.horns(note(f), 1.5, 0.25)))
    parts.append((0.0, OB.timpani(note('D2'), 0.4))); parts.append((1.47, OB.timpani(note('D2'), 0.5)))
    return room(fade(mix(*parts, length=d), 0.002, 0.4), 0.18, 0.5)


def clear_quiet():
    """クリア2 静かな達成：弦と合唱の和音がふくらみ、低い鐘（シリアスな世界に合う落ち着いた勝利）"""
    d = 3.4
    parts = []
    for f in ('D3', 'A3', 'D4', 'F#4'): parts.append((0.0, OB.strings(note(f), 2.6, 0.35)))
    for f in ('A3', 'D4', 'F#4'): parts.append((0.3, OB.choir(note(f), 2.4, 0.25, 'a')))
    parts.append((0.0, OB.bell(note('D3'), 3.0, 0.35))); parts.append((1.2, OB.bell(note('A3'), 2.0, 0.25)))
    return room(fade(mix(*parts, length=d), 0.01, 0.6), 0.2, 0.6)


def clear_drums():
    """クリア3 勝ち鬨：戦太鼓の連打 → 金管と合唱の和音で「ジャーン」"""
    d = 3.0
    parts = [(i * 0.07, OB.war_drum(0.25 + 0.03 * i)) for i in range(10)]
    for f in ('D3', 'A3', 'D4', 'F#4'): parts.append((0.75, OB.brass(note(f), 1.8, 0.35)))
    for f in ('A3', 'D4', 'F#4'): parts.append((0.75, OB.choir(note(f), 1.8, 0.25, 'a')))
    parts.append((0.75, OB.timpani(note('D2'), 0.55)))
    return room(fade(mix(*parts, length=d), 0.002, 0.5), 0.18, 0.5)


SETS = [
    ('A_実感', [('melee_swing', a_melee_swing), ('ranged_shot', a_ranged_shot), ('throw', a_throw), ('enemy_hit', a_enemy_hit), ('enemy_hit_crit', a_enemy_hit_crit), ('enemy_death', a_enemy_death), ('boss_death', a_boss_death)]),
    ('B_軽快', [('melee_swing', b_melee_swing), ('ranged_shot', b_ranged_shot), ('throw', b_throw), ('enemy_hit', b_enemy_hit), ('enemy_hit_crit', b_enemy_hit_crit), ('enemy_death', b_enemy_death), ('boss_death', b_boss_death)]),
    ('C_レトロ', [('melee_swing', c_melee_swing), ('ranged_shot', c_ranged_shot), ('throw', c_throw), ('enemy_hit', c_enemy_hit), ('enemy_hit_crit', c_enemy_hit_crit), ('enemy_death', c_enemy_death), ('boss_death', c_boss_death)]),
    ('回復', [('player_heal', heal_warm), ('player_heal', heal_spring), ('player_heal', heal_retro)]),
    ('クリア', [('jingle_clear', clear_fanfare), ('jingle_clear', clear_quiet), ('jingle_clear', clear_drums)]),
]


def render(name, fn):
    """make_se.build と同じ仕上げ（polish・大きさの段階・上限 -1dB）"""
    loud = make_se.RECIPES[name][1]
    sfxlib.seed(sum(map(ord, fn.__name__)) * 7919)
    x = fn()
    x = hp(x, 50)
    x = polish(x, bright=False)
    x = trim_silence(normalize(x, 0))
    x = x * 10 ** ((loud - loudness(x)) / 20)
    return limit(x, -1.0)


def main():
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    for group, items in SETS:
        for k, (name, fn) in enumerate(items, 1):
            x = render(name, fn)
            tag = f'{group}_{k}_{name}' if group in ('回復', 'クリア') else f'{group}_{name}'
            write_wav(os.path.join(out, tag + '.wav'), x)
            print(f'{tag:28s} {len(x) / SR:4.2f}秒  {fn.__doc__.splitlines()[0]}')


if __name__ == '__main__':
    main()
