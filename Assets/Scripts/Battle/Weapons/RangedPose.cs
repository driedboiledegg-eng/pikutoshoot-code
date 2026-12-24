using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-08（2）遠距離武器の攻撃の動き（プレイヤーの武器と、敵が浮かべている武器で共通）
//
// 1 回の攻撃は「構える → 溜めて見せる（武器ごとの予告）→ 一撃 → 戻る」。どこにも飛びが無いようにつなぐ。
//   構える  ：軌道の位置から、なめらかに（ゆっくり始まり、ゆっくり止まる）構えの形へ
//   予告    ：構え切った後、武器ごとの分かりやすい動き（ぷるぷる震える・振り子・一回転・魔法陣 など）
//   一撃    ：最後の 0.08 秒で、構えの形から振り抜いた形へ一気に（ここで弾が出る）
//   戻る    ：振り抜いた形から、0.3 秒かけてなめらかに元へ
// ボスの武器（潮見の槍＝放つ前に一回転、獣使いの手引書＝魔法陣）は極端に分かりやすく。
// 槍・銛は「長い方」を狙いへ向ける（弓と同じ向きの決め方だと、縦長の絵が横を向いていた）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public struct RangedPoseValue
{
    public Vector2 offset;   // 位置のずれ（ワールド）
    public float angle;      // 回転のずれ（度）
    public float scale;      // 大きさのずれ（0 で等倍）

    public RangedPoseValue(Vector2 o, float a, float s) { offset = o; angle = a; scale = s; }
    public static RangedPoseValue Lerp(RangedPoseValue a, RangedPoseValue b, float t)
        => new RangedPoseValue(Vector2.Lerp(a.offset, b.offset, t), Mathf.Lerp(a.angle, b.angle, t), Mathf.Lerp(a.scale, b.scale, t));
    public static RangedPoseValue operator +(RangedPoseValue a, RangedPoseValue b)
        => new RangedPoseValue(a.offset + b.offset, a.angle + b.angle, a.scale + b.scale);
    public static RangedPoseValue operator *(RangedPoseValue a, float k)
        => new RangedPoseValue(a.offset * k, a.angle * k, a.scale * k);
}

public static class RangedPose
{
    public const float StrikeTime = 0.08f;    // 一撃（構え → 振り抜き）
    public const float RecoverTime = 0.3f;    // 戻る

    // 構えに足す時間（秒）。攻撃の間隔は変えない（プレイヤーは撃った後の待ちから引く）
    public static float ExtraWindup(WeaponData d)
    {
        if (d == null || d.rangedMotion == RangedMotion.Legacy || d.rangedMotion == RangedMotion.Sling) return 0f;
        switch (d.motionStyle)
        {
            case WeaponMotionStyle.Javelin: return 0.34f;    // 一回転する
            case WeaponMotionStyle.PageCast: return 0.3f;    // 魔法陣を描く
            case WeaponMotionStyle.StarBow: return 0.6f;
            case WeaponMotionStyle.DawnBow: return 0.4f;     // 光の矢ができるまで引く
            case WeaponMotionStyle.LowJavelin: return 0.2f;   // ★ 2026-12-19 2 章のふつうの武器
            case WeaponMotionStyle.NoviceChant: return 0.2f;
            case WeaponMotionStyle.SeedFlick: return 0.16f;
            case WeaponMotionStyle.LeafLob: return 0.25f;
            case WeaponMotionStyle.JadeAim: return 0.2f;
            case WeaponMotionStyle.BuddingBow: return 0.25f;
            case WeaponMotionStyle.WindlassBolt: return 0.3f;   // ★ 2026-12-23 3 章：弦を巻く
            case WeaponMotionStyle.RapidBolt: return 0.04f;     // 速射（間隔が短いので少しだけ）
            case WeaponMotionStyle.AxeWhirl: return 0.26f;      // 横で一回転
            case WeaponMotionStyle.HammerToss: return 0.2f;
            case WeaponMotionStyle.MaulSpin: return 0.28f;      // ぐるりと一回転
            case WeaponMotionStyle.KingsThrow: return 0.45f;    // 頭の上で 2 回転（ボスの武器）
            case WeaponMotionStyle.FuseLob: return 0.25f;       // 導火線に火
            case WeaponMotionStyle.CrystalGrow: return 0.22f;   // 結晶が育つ
            case WeaponMotionStyle.SeedSow: return 0.25f;    // ページの上で種が芽吹く     // 満月に引き絞り、矢じりに星の光を集める（ボスの武器）
            default: return 0.14f;
        }
    }

    // 長い方を狙いへ向ける武器（槍・銛）
    public static bool Along(WeaponData d)
        => d != null && (d.motionStyle == WeaponMotionStyle.Javelin || d.motionStyle == WeaponMotionStyle.HarpoonThrust || d.motionStyle == WeaponMotionStyle.LowJavelin);

    static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    static float EaseIn(float t) { t = Mathf.Clamp01(t); return t * t; }
    // 決まった揺れ（-1〜1）。乱数ではないので、毎フレーム呼んでもちらつかない
    static float Jit(float time, float seed) => Mathf.PerlinNoise(time * 38f, seed) * 2f - 1f;

    // 構えの形（wind）と、振り抜いた形（follow）。alt は撃つたびに ±1（手引書の左右交互）
    public static void Keys(WeaponData d, Vector2 a, float alt, out RangedPoseValue wind, out RangedPoseValue follow)
    {
        Vector2 up = Vector2.up, down = Vector2.down, p = new Vector2(-a.y, a.x);
        float side = a.x >= 0f ? 1f : -1f;
        switch (d != null ? d.motionStyle : WeaponMotionStyle.Default)
        {
            case WeaponMotionStyle.Underhand:   // 石：腕を下の後ろへ大きく引き、下手でぽいっと
                wind = new RangedPoseValue(-a * 0.14f + down * 0.22f, side * 75f, 0f);
                follow = new RangedPoseValue(a * 0.16f + up * 0.1f, -side * 50f, 0f); return;
            case WeaponMotionStyle.NoviceBow:   // 粗末な弓：浅く引く（ぷるぷる震える）
                wind = new RangedPoseValue(-a * 0.12f, 0f, 0.04f);
                follow = new RangedPoseValue(a * 0.06f, 0f, 0f); return;
            case WeaponMotionStyle.HunterBow:   // 狩猟弓：低く構えて深く引く（ぴたりと止まり、光る）
                wind = new RangedPoseValue(-a * 0.26f + down * 0.06f, 0f, 0.08f);
                follow = new RangedPoseValue(a * 0.07f, 0f, 0f); return;
            case WeaponMotionStyle.ChopThrow:   // 手斧：頭の上の後ろまで大きく振りかぶる
                wind = new RangedPoseValue(up * 0.34f - a * 0.1f, -side * 160f, 0.06f);
                follow = new RangedPoseValue(a * 0.2f, side * 70f, 0f); return;
            case WeaponMotionStyle.Javelin:     // 潮見の槍：後ろへ大きく引いて（一回転して）、一直線に突き出す
                wind = new RangedPoseValue(-a * 0.38f + up * 0.06f, 0f, 0.1f);
                follow = new RangedPoseValue(a * 0.38f, 0f, 0f); return;
            case WeaponMotionStyle.HarpoonThrust:   // 銛：低く引いて、ねらいを合わせ、下から前へ突き出す
                wind = new RangedPoseValue(-a * 0.24f + down * 0.12f, side * 6f, 0.04f);
                follow = new RangedPoseValue(a * 0.28f, 0f, 0f); return;
            case WeaponMotionStyle.CatapultSpring:   // 投石器：ぐっと後ろへ傾けて縮める（ばねがきしむ）
                wind = new RangedPoseValue(-a * 0.1f, side * 34f, -0.1f);
                follow = new RangedPoseValue(-a * 0.14f, -side * 38f, 0.12f); return;
            case WeaponMotionStyle.ScoopThrow:   // 熊手：低く地面をすくう
                wind = new RangedPoseValue(down * 0.22f - a * 0.08f, -side * 55f, 0f);
                follow = new RangedPoseValue(up * 0.18f + a * 0.1f, side * 65f, 0f); return;
            case WeaponMotionStyle.StarBow:    // 星穿ちの長弓：深く満月に引き絞る → 放つと前へ押し出す
                wind = new RangedPoseValue(-a * 0.3f, 0f, 0.1f);
                follow = new RangedPoseValue(a * 0.1f, 0f, -0.04f); return;
            case WeaponMotionStyle.DawnBow:    // 曙光の王弓：静かに引き絞る → 放つと弓が押し返される
                wind = new RangedPoseValue(-a * 0.22f, 0f, 0.06f);
                follow = new RangedPoseValue(-a * 0.1f, 0f, -0.03f); return;
            case WeaponMotionStyle.SeedSow:    // 咲き種の魔導書：胸の前で開いて少し持ち上げ（手をかざす）→ 指で弾くように前へ小さく
                wind = new RangedPoseValue(up * 0.1f + a * 0.03f, -side * 8f, 0.12f);
                follow = new RangedPoseValue(a * 0.13f + up * 0.03f, side * 16f, 0.05f); return;
            // ━━━ ★ 2026-12-19 2 章のふつうの武器 ━━━
            case WeaponMotionStyle.LowJavelin:   // 森林の投げ槍：腰の横に低く構え → 地面と平行にまっすぐ遠くへ
                wind = new RangedPoseValue(-a * 0.3f + down * 0.16f, side * 4f, 0.03f);
                follow = new RangedPoseValue(a * 0.42f + down * 0.04f, 0f, 0f); return;
            case WeaponMotionStyle.NoviceChant:  // 宿木の杖：少し持ち上げて傾け（ぎこちなく）→ ぽんと前へ押し出す
                wind = new RangedPoseValue(up * 0.08f - a * 0.02f, -side * 6f, 0.04f);
                follow = new RangedPoseValue(a * 0.07f, 0f, 0.1f); return;
            case WeaponMotionStyle.SeedFlick:    // 若枝の杖：後ろへしならせて引く → しなるように振り抜く
                wind = new RangedPoseValue(up * 0.12f - a * 0.06f, -side * 28f, 0.04f);
                follow = new RangedPoseValue(a * 0.12f, side * 30f, 0f); return;
            case WeaponMotionStyle.LeafLob:      // 森の魔導書：低く開いて光の葉を集める → 下から上へ放り上げる
                wind = new RangedPoseValue(down * 0.07f - a * 0.04f, side * 10f, 0.12f);
                follow = new RangedPoseValue(up * 0.2f + a * 0.06f, -side * 18f, 0.06f); return;
            case WeaponMotionStyle.JadeAim:      // 翠玉の指輪：少し浮いて光る → ほんの少し前へ（静か）
                wind = new RangedPoseValue(up * 0.05f, 0f, 0.06f);
                follow = new RangedPoseValue(a * 0.04f, 0f, 0.1f); return;
            case WeaponMotionStyle.BuddingBow:   // 世界樹の弓：静かに引く → 放つと前へ
                wind = new RangedPoseValue(-a * 0.22f, 0f, 0.07f);
                follow = new RangedPoseValue(a * 0.08f, 0f, -0.02f); return;
            // ━━━ ★ 2026-12-23 3 章 ━━━
            case WeaponMotionStyle.WindlassBolt:   // 鉄弩：下へ向けて弦を巻く（予告の終わりに狙いへ起こす）→ 撃つと大きく跳ねる
                wind = new RangedPoseValue(-a * 0.08f + down * 0.07f, -side * 28f, 0.03f);
                follow = new RangedPoseValue(-a * 0.3f + up * 0.04f, side * 26f, 0f); return;
            case WeaponMotionStyle.RapidBolt:      // 迎撃弩：腰だめに低く → 小さく跳ねる
                wind = new RangedPoseValue(-a * 0.05f + down * 0.06f, 0f, 0.02f);
                follow = new RangedPoseValue(-a * 0.08f, side * 6f, 0f); return;
            case WeaponMotionStyle.AxeWhirl:       // 両刃投げ斧：体の横へ引いて回す → 横から振り抜く
                wind = new RangedPoseValue(-a * 0.12f + p * side * 0.14f, 0f, 0.05f);
                follow = new RangedPoseValue(a * 0.2f - p * side * 0.06f, side * 60f, 0f); return;
            case WeaponMotionStyle.HammerToss:     // 投げ槌：肩の後ろに担ぐ → 縦に回して投げる（手斧より低く重い）
                wind = new RangedPoseValue(-a * 0.22f + up * 0.12f, -side * 125f, 0.06f);
                follow = new RangedPoseValue(a * 0.2f + down * 0.05f, side * 85f, 0f); return;
            case WeaponMotionStyle.MaulSpin:       // 鉄砕きの大槌：ぐるりと回して（円は予告）→ 前へ放る
                wind = new RangedPoseValue(-a * 0.08f, 0f, 0.08f);
                follow = new RangedPoseValue(a * 0.24f, side * 40f, 0f); return;
            case WeaponMotionStyle.KingsThrow:     // 深鉄の双刃斧：頭の上へ高く掲げて回す → 振り下ろすように投げる
                wind = new RangedPoseValue(up * 0.32f - a * 0.08f, 0f, 0.12f);
                follow = new RangedPoseValue(a * 0.26f + down * 0.06f, side * 80f, 0f); return;
            case WeaponMotionStyle.FuseLob:        // 発破筒：持ち上げて火を付ける → 下手で山なりにぽいっと
                wind = new RangedPoseValue(up * 0.12f - a * 0.06f, side * 18f, 0.04f);
                follow = new RangedPoseValue(a * 0.15f + up * 0.12f, -side * 40f, 0f); return;
            case WeaponMotionStyle.CrystalGrow:    // 鉱石の杖：持ち上げて結晶を育てる → 地面を突く
                wind = new RangedPoseValue(up * 0.1f - a * 0.02f, -side * 6f, 0.05f);
                follow = new RangedPoseValue(down * 0.1f + a * 0.05f, 0f, 0.1f); return;
            case WeaponMotionStyle.PageCast:   // 手引書：浮き上がって開き、撃つたびに左右交互に振る
                wind = new RangedPoseValue(up * 0.14f, 0f, 0.14f);
                follow = new RangedPoseValue(p * 0.15f * alt + a * 0.05f, alt * 18f, 0.22f); return;
        }
        switch (d != null ? d.rangedMotion : RangedMotion.Recoil)
        {
            case RangedMotion.Draw:
                wind = new RangedPoseValue(-a * 0.16f, 0f, 0.06f);
                follow = new RangedPoseValue(a * 0.07f, 0f, 0f); return;
            case RangedMotion.Throw:
                wind = new RangedPoseValue(-a * 0.2f + p * 0.1f + up * 0.06f, -side * 70f, 0.04f);
                follow = new RangedPoseValue(a * 0.16f, side * 35f, 0f); return;
            case RangedMotion.Cast:
                wind = new RangedPoseValue(up * 0.13f, 0f, 0.08f);
                follow = new RangedPoseValue(up * 0.08f, 0f, 0.2f); return;
            default:   // Recoil：静かに構え、撃った瞬間に後ろへ跳ねる
                wind = new RangedPoseValue(-a * 0.05f, 0f, 0.03f);
                follow = new RangedPoseValue(-a * 0.22f, side * 18f, 0f); return;
        }
    }

    // 予告（構え切った後の、武器ごとの分かりやすい動き）。amp は 0〜1、time は秒
    static RangedPoseValue Telegraph(WeaponData d, Vector2 a, float amp, float time)
    {
        if (amp <= 0f) return default;
        float side = a.x >= 0f ? 1f : -1f;
        Vector2 p = new Vector2(-a.y, a.x);
        switch (d != null ? d.motionStyle : WeaponMotionStyle.Default)
        {
            case WeaponMotionStyle.Underhand:   // 振り子のように前後にぶらぶら
                return new RangedPoseValue(-a * 0.04f * Mathf.Sin(time * 16f) * amp, side * 14f * Mathf.Sin(time * 16f) * amp, 0f);
            case WeaponMotionStyle.NoviceBow:   // 腕がぷるぷる震える
                return new RangedPoseValue(new Vector2(Jit(time, 1.3f), Jit(time, 7.1f)) * 0.025f * amp, 7f * Jit(time, 3.7f) * amp, 0f);
            case WeaponMotionStyle.HunterBow:   // ぴたりと止まり、ほんの少し深く
                return new RangedPoseValue(-a * 0.03f * amp, 0f, 0.02f * amp);
            case WeaponMotionStyle.ChopThrow:   // 振りかぶった所で、ぐぐっと力を込めて震える
                return new RangedPoseValue(new Vector2(Jit(time, 2.2f), Jit(time, 5.5f)) * 0.012f * amp, side * (-12f * amp + 4f * Jit(time, 9.1f) * amp), 0f);
            case WeaponMotionStyle.Javelin:     // 一回転は Spin。回った後、穂先が小さく震える
                return new RangedPoseValue(new Vector2(Jit(time, 4.4f), Jit(time, 8.8f)) * 0.01f * amp, 0f, 0.04f * amp);
            case WeaponMotionStyle.HarpoonThrust:   // ねらいを合わせるように、前後に小さく揺らす
                return new RangedPoseValue(a * 0.045f * Mathf.Sin(time * 20f) * amp, 0f, 0f);
            case WeaponMotionStyle.CatapultSpring:   // ばねがきしんで、がたがた震える
                return new RangedPoseValue(new Vector2(Jit(time, 6.6f), Jit(time, 1.9f)) * 0.022f * amp, side * 5f * Jit(time, 2.8f) * amp, -0.03f * amp);
            case WeaponMotionStyle.ScoopThrow:   // 土をかき寄せるように、小刻みに揺する
                return new RangedPoseValue(a * 0.03f * Mathf.Sin(time * 26f) * amp, side * 10f * Mathf.Sin(time * 26f) * amp, 0f);
            case WeaponMotionStyle.StarBow:    // 引き切って、こらえるように小さく震える
                return new RangedPoseValue(new Vector2(Jit(time, 2.6f), Jit(time, 7.7f)) * 0.008f * amp, 0f, 0.03f * amp);
            case WeaponMotionStyle.DawnBow:    // 光の矢が満ちて、ほんの少し震える
                return new RangedPoseValue(new Vector2(Jit(time, 4.4f), Jit(time, 8.1f)) * 0.006f * amp, 0f, 0.02f * amp);
            case WeaponMotionStyle.SeedSow:    // 芽吹くのを見守るように、ふわふわ浮く
                return new RangedPoseValue(Vector2.up * 0.02f * Mathf.Sin(time * 7f) * amp, 3f * Mathf.Sin(time * 5f) * amp, 0.02f * amp * Mathf.Sin(time * 9f));
            case WeaponMotionStyle.LowJavelin:   // 前へ滑り込むように、小さく前後
                return new RangedPoseValue(a * 0.03f * Mathf.Sin(time * 14f) * amp, 0f, 0f);
            case WeaponMotionStyle.NoviceChant:  // ぎこちなく揺れ、実がふくらむ
                return new RangedPoseValue(new Vector2(Jit(time, 2.4f), Jit(time, 6.6f)) * 0.02f * amp, 9f * Jit(time, 4.2f) * amp, 0.05f * amp * (0.5f + 0.5f * Mathf.Sin(time * 12f)));
            case WeaponMotionStyle.SeedFlick:    // さらに後ろへしなり、種がふくらむ
                return new RangedPoseValue(Vector2.zero, -side * 6f * amp, 0.04f * amp * Mathf.Pow(Mathf.Sin(time * 10f), 2f));
            case WeaponMotionStyle.LeafLob:      // ふわふわ浮いて、葉が集まる
                return new RangedPoseValue(Vector2.up * 0.02f * Mathf.Sin(time * 7f) * amp, 0f, 0.03f * amp * Mathf.Sin(time * 9f));
            case WeaponMotionStyle.JadeAim:      // ほとんど動かない（回るのは Windup の spin）
                return new RangedPoseValue(new Vector2(Jit(time, 3.9f), Jit(time, 9.2f)) * 0.004f * amp, 0f, 0f);
            case WeaponMotionStyle.BuddingBow:   // 引き切って、ほんの少し震える
                return new RangedPoseValue(new Vector2(Jit(time, 5.4f), Jit(time, 1.7f)) * 0.006f * amp, 0f, 0.02f * amp);
            // ━━━ ★ 2026-12-23 3 章 ━━━
            case WeaponMotionStyle.WindlassBolt:   // 前半は弦をがたがた巻き、後半は狙いへ起こしてぴたりと止まる
            {
                float crank = Mathf.Clamp01(1f - amp * 1.4f + 0.4f);
                return new RangedPoseValue(new Vector2(Jit(time, 1.6f), Jit(time, 4.8f)) * 0.02f * crank, side * 28f * Smooth((amp - 0.6f) / 0.4f) + 6f * Jit(time, 3.3f) * crank, 0f);
            }
            case WeaponMotionStyle.RapidBolt:      // かちかちと小刻み
                return new RangedPoseValue(-a * 0.015f * Mathf.Abs(Mathf.Sin(time * 40f)) * amp, 0f, 0f);
            case WeaponMotionStyle.AxeWhirl:       // 回るのは Windup の spin。ぐっと力を込めて震える
                return new RangedPoseValue(new Vector2(Jit(time, 2.7f), Jit(time, 6.1f)) * 0.01f * amp, 0f, 0f);
            case WeaponMotionStyle.HammerToss:     // 体をひねる（ゆっくり大きく揺する）
                return new RangedPoseValue(p * side * 0.04f * Mathf.Sin(time * 9f) * amp, -side * 14f * amp * (0.5f + 0.5f * Mathf.Sin(time * 9f)), 0f);
            case WeaponMotionStyle.MaulSpin:       // 持ち主のまわりをぐるりと一回り（ハンマー投げ）
            {
                float ang = amp * Mathf.PI * 2f * side;
                return new RangedPoseValue((p * Mathf.Sin(ang) + a * (Mathf.Cos(ang) - 1f)) * 0.14f, 0f, 0f);
            }
            case WeaponMotionStyle.KingsThrow:     // 回った後、刃がぎらりと光って震える
                return new RangedPoseValue(new Vector2(Jit(time, 3.6f), Jit(time, 7.4f)) * 0.012f * amp, 0f, 0.05f * amp);
            case WeaponMotionStyle.FuseLob:        // 火が付くのを待って、小さく揺れる
                return new RangedPoseValue(new Vector2(Jit(time, 5.7f), Jit(time, 2.1f)) * 0.012f * amp, side * 6f * Mathf.Sin(time * 18f) * amp, 0f);
            case WeaponMotionStyle.CrystalGrow:    // 結晶がふくらむ（脈打つ）
                return new RangedPoseValue(Vector2.up * 0.015f * Mathf.Sin(time * 8f) * amp, 0f, 0.05f * amp * (0.5f + 0.5f * Mathf.Sin(time * 14f)));
            case WeaponMotionStyle.PageCast:   // 力が満ちて、ぶるぶる震えながらふくらむ
                return new RangedPoseValue(new Vector2(Jit(time, 3.3f), Jit(time, 6.2f)) * 0.018f * amp, 5f * Jit(time, 4.9f) * amp, 0.06f * amp * (0.5f + 0.5f * Mathf.Sin(time * 30f)));
        }
        switch (d != null ? d.rangedMotion : RangedMotion.Recoil)
        {
            case RangedMotion.Draw:  return new RangedPoseValue(new Vector2(Jit(time, 1.1f), Jit(time, 2.3f)) * 0.012f * amp, 3f * Jit(time, 5.2f) * amp, 0f);
            case RangedMotion.Throw: return new RangedPoseValue(new Vector2(Jit(time, 3.1f), Jit(time, 4.3f)) * 0.012f * amp, -side * 10f * amp, 0f);
            case RangedMotion.Cast:  return new RangedPoseValue(new Vector2(Jit(time, 5.1f), Jit(time, 6.3f)) * 0.015f * amp, 4f * Jit(time, 7.4f) * amp, 0.03f * amp);
            default:                 return new RangedPoseValue(new Vector2(Jit(time, 7.1f), Jit(time, 8.3f)) * 0.014f * amp, 0f, 0f);
        }
    }

    // 構えている間：t（構え始めてからの秒）・duration（構えの長さ）から、今の形
    //   alongK：長い方を狙いへ向ける割合（槍・銛）、spin：足す回転（潮見の槍の一回転）、hold：予告の進み 0〜1
    public static RangedPoseValue Windup(WeaponData d, Vector2 aim, float alt, float t, float duration, float time,
                                         out float alongK, out float spin, out float hold)
    {
        Keys(d, aim, alt, out RangedPoseValue wind, out RangedPoseValue follow);
        float strike = Mathf.Min(StrikeTime, duration * 0.3f);
        float windT = Mathf.Max(0.01f, duration - strike);
        float reach = windT * 0.55f;   // ここまでで構え切り、残りは予告
        float w = Smooth(t / reach);
        hold = Mathf.Clamp01((t - reach) / Mathf.Max(0.001f, windT - reach));
        float s = EaseIn((t - windT) / strike);
        RangedPoseValue pose = wind * w + Telegraph(d, aim, w * (0.35f + 0.65f * hold), time) * (1f - s);
        pose = RangedPoseValue.Lerp(pose, follow, s);
        alongK = Along(d) ? w : 0f;
        spin = d != null && d.motionStyle == WeaponMotionStyle.Javelin
            ? (aim.x >= 0f ? -360f : 360f) * Smooth(hold / 0.8f) : 0f;   // 一回転（回り終わってから少し止める）
        if (d != null && d.motionStyle == WeaponMotionStyle.JadeAim) spin = 360f * Smooth(hold / 0.7f);
        if (d != null && d.motionStyle == WeaponMotionStyle.AxeWhirl) spin = (aim.x >= 0f ? -360f : 360f) * EaseIn(hold / 0.85f);   // ★ 2026-12-23 両刃投げ斧：横で一回転
        if (d != null && d.motionStyle == WeaponMotionStyle.MaulSpin) spin = (aim.x >= 0f ? -360f : 360f) * Smooth(hold);           // 大槌：回りながら一回り
        if (d != null && d.motionStyle == WeaponMotionStyle.KingsThrow) spin = (aim.x >= 0f ? -720f : 720f) * Smooth(hold / 0.8f);   // 王：頭の上で 2 回転   // ★ 2026-12-19 翠玉の指輪：くるりと回る
        return pose;
    }

    // 撃った後：since（撃ってからの秒）から、今の形
    public static RangedPoseValue Recover(WeaponData d, Vector2 aim, float alt, float since, out float alongK)
    {
        alongK = 0f;
        if (since < 0f || since >= RecoverTime) return default;
        Keys(d, aim, alt, out RangedPoseValue wind, out RangedPoseValue follow);
        float k = 1f - Smooth(since / RecoverTime);
        RangedPoseValue pose = follow * k;
        if (d != null && d.motionStyle == WeaponMotionStyle.NoviceBow)   // 素人の弓：放つと大きくぶれる
            pose.angle += Mathf.Sin(since * 42f) * 16f * k;
        if (d != null && d.motionStyle == WeaponMotionStyle.StarBow)   // 星穿ちの長弓：弓が大きく反って、揺れながら戻る
            pose.angle += Mathf.Sin(since * 30f) * 13f * k;
        if (d != null && d.motionStyle == WeaponMotionStyle.DawnBow)   // 曙光の王弓：弦の震えに合わせて、弓が細かく揺れて戻る
            pose.angle += Mathf.Sin(since * 48f) * 7f * k;
        if (d != null && d.motionStyle == WeaponMotionStyle.SeedSow)   // 魔導書：ページがはためくように揺れて戻る
            { pose.angle += Mathf.Sin(since * 38f) * 9f * k; pose.scale += Mathf.Sin(since * 52f) * 0.05f * k; }
        if (d != null && d.motionStyle == WeaponMotionStyle.HarpoonThrust)   // 銛：綱をたぐるように少し戻る
            pose.offset -= aim * 0.08f * Mathf.Sin(k * Mathf.PI);
        // ━━━ ★ 2026-12-19 2 章のふつうの武器 ━━━
        if (d != null && d.motionStyle == WeaponMotionStyle.LowJavelin)   // 投げた手を前に残す（ゆっくり戻る）
            pose = follow * Mathf.Sqrt(k);
        if (d != null && d.motionStyle == WeaponMotionStyle.NoviceChant && alt < 0f)   // 見習い：ひとつおきに、光がぱちっとはじけてのけぞる
            { pose.angle += Mathf.Sin(since * 40f) * 14f * k; pose.offset -= aim * 0.05f * Mathf.Sin(k * Mathf.PI); }
        if (d != null && d.motionStyle == WeaponMotionStyle.SeedFlick)    // 若枝がしなって揺れ戻る
            pose.angle += Mathf.Sin(since * 34f) * 12f * k;
        if (d != null && d.motionStyle == WeaponMotionStyle.LeafLob)      // 本がぱたんと閉じて、また開く
            pose.scale -= 0.14f * Mathf.Sin(k * Mathf.PI);
        if (d != null && d.motionStyle == WeaponMotionStyle.BuddingBow)   // 弦の震えで少し揺れる
            pose.angle += Mathf.Sin(since * 36f) * 6f * k;
        // ━━━ ★ 2026-12-23 3 章 ━━━
        if (d != null && d.motionStyle == WeaponMotionStyle.WindlassBolt)   // 鉄弩：重い反動で揺れながら戻る
            pose.angle += Mathf.Sin(since * 26f) * 8f * k;
        if (d != null && d.motionStyle == WeaponMotionStyle.CrystalGrow)    // 地面を突いたまま一瞬止める
            pose = follow * Mathf.Sqrt(k);
        alongK = Along(d) ? k : 0f;
        return pose;
    }

    // ━━━ 予告の飾り ━━━
    // 構え始め：手引書は魔法陣（武器について回る）。ほかは無し
    public static MagicCircleFx BeginCue(WeaponData d, Transform follow, float duration, bool enemy)
    {
        if (d != null && follow != null && d.motionStyle == WeaponMotionStyle.StarBow)   // 星穿ちの長弓：光の粒が弓へ吸い込まれる
            SkillParticles.Gather(follow.position, StarColor, 0.7f, duration * 0.7f, follow);
        if (d != null && follow != null && d.motionStyle == WeaponMotionStyle.SeedSow)   // 咲き種の魔導書：ページの上で種が芽吹く
        {
            if (sprouts.TryGetValue(follow, out SeedSproutFx old) && old != null) Object.Destroy(old.gameObject);
            sprouts[follow] = SeedSproutFx.Spawn(follow, duration, enemy);
        }
        if (d != null && follow != null && d.motionStyle == WeaponMotionStyle.DawnBow)   // 曙光の王弓：指の間に光が集まり、光の矢になる
        {
            SkillParticles.Gather(follow.position, LightArrowFx.Gold, 0.6f, duration * 0.7f, follow);
            if (arrows.TryGetValue(follow, out LightArrowFx old) && old != null) Object.Destroy(old.gameObject);
            arrows[follow] = LightArrowFx.Spawn(follow.GetComponent<SpriteRenderer>(), duration, enemy, BowString.EndsFor(d), d.partSprites != null && d.partSprites.Length > 0 ? d.partSprites[0] : null);
        }
        // ━━━ ★ 2026-12-19 2 章のふつうの武器 ━━━
        if (d != null && follow != null)
        {
            Color leaf = enemy ? new Color(0.75f, 1f, 0.45f, 0.85f) : new Color(0.7f, 1f, 0.75f, 0.85f);
            switch (d.motionStyle)
            {
                case WeaponMotionStyle.NoviceChant:   // 先の実が光ってふくらむ
                    SkillFx.Burst(follow.position + Vector3.up * 0.12f, 0.08f, 0.45f, SkillFx.A(leaf, 0.7f), duration, SkillFx.Glow, "Effect", 9); break;
                case WeaponMotionStyle.SeedFlick:     // 若枝の先に光が集まり、種がふくらむ
                    SkillParticles.Gather(follow.position, leaf, 0.35f, duration * 0.6f, follow);
                    SkillFx.Burst(follow.position, 0.06f, 0.3f, SkillFx.A(leaf, 0.6f), duration, SkillFx.Glow, "Effect", 9); break;
                case WeaponMotionStyle.LeafLob:       // ページから光の葉が集まって玉になる
                    SkillParticles.Gather(follow.position, leaf, 0.6f, duration * 0.7f, follow);
                    SkillFx.Burst(follow.position + Vector3.up * 0.1f, 0.1f, 0.55f, SkillFx.A(leaf, 0.75f), duration, SkillFx.Glow, "Effect", 9); break;
                case WeaponMotionStyle.JadeAim:       // 翠玉がきらめく
                    SkillFx.Burst(follow.position, 0.5f, 0.12f, new Color(0.55f, 1f, 0.8f, 0.9f), 0.18f, SkillFx.Glow, "Effect", 9); break;
                case WeaponMotionStyle.BuddingBow:    // 弓の両端に若葉が芽吹く
                    if (buds.TryGetValue(follow, out LeafBudFx oldB) && oldB != null) Object.Destroy(oldB.gameObject);
                    buds[follow] = LeafBudFx.Spawn(follow, duration); break;
            }
        }
        // ━━━ ★ 2026-12-23 3 章 ━━━
        if (d != null && follow != null)
        {
            switch (d.motionStyle)
            {
                case WeaponMotionStyle.FuseLob:       // 導火線にぱちぱち火花（武器について回る）
                    SkillParticles.Gather(follow.position + Vector3.up * 0.1f, MeleeMotionRunner.Spark, 0.2f, duration * 0.8f, follow);
                    SkillFx.Burst(follow.position + Vector3.up * 0.12f, 0.05f, 0.25f, SkillFx.A(MeleeMotionRunner.Heat, 0.8f), duration, SkillFx.Glow, "Effect", 9); break;
                case WeaponMotionStyle.CrystalGrow:   // 先の鉱石が光り、結晶がふくらむ
                    SkillParticles.Gather(follow.position, new Color(0.7f, 0.6f, 1f, 0.85f), 0.4f, duration * 0.7f, follow);
                    SkillFx.Burst(follow.position + Vector3.up * 0.1f, 0.06f, 0.4f, new Color(0.75f, 0.65f, 1f, 0.75f), duration, SkillFx.Glow, "Effect", 9); break;
                case WeaponMotionStyle.WindlassBolt:  // 弦を巻く音の代わりに、小さな火花
                    SkillParticles.Burst(follow.position, MeleeMotionRunner.Spark, 3, 1.2f, 0.25f, 0.04f, 2f); break;
            }
        }
        if (d == null || follow == null || d.motionStyle != WeaponMotionStyle.PageCast) return null;
        // 草の地面でも見えるよう、金（自分）・赤紫（敵）の明るい色で大きく
        Color c = enemy ? new Color(1f, 0.35f, 0.85f, 1f) : new Color(1f, 0.86f, 0.42f, 1f);
        SkillFx.Burst(follow.position, 0.2f, 1.2f, SkillFx.A(c, 0.6f), 0.2f, SkillFx.Glow, "Weapon", -4);
        return MagicCircleFx.Spawn(follow.position, 1.5f, c, MagicCircleTextures.Style.Beast, duration + 0.35f, follow, "Weapon", -3, Mathf.Min(0.3f, duration * 0.5f));
    }

    // ★ 2026-12-15 放った瞬間の飾り（咲き種の魔導書：芽吹いたつぼみが弾ける）
    static readonly System.Collections.Generic.Dictionary<Transform, SeedSproutFx> sprouts = new System.Collections.Generic.Dictionary<Transform, SeedSproutFx>();
    static readonly System.Collections.Generic.Dictionary<Transform, LightArrowFx> arrows = new System.Collections.Generic.Dictionary<Transform, LightArrowFx>();
    static readonly System.Collections.Generic.Dictionary<Transform, LeafBudFx> buds = new System.Collections.Generic.Dictionary<Transform, LeafBudFx>();
    public static void FireCue(Transform follow)
    {
        if (follow != null && buds.TryGetValue(follow, out LeafBudFx bud)) { buds.Remove(follow); if (bud != null) bud.Pop(); }   // ★ 2026-12-19 世界樹の弓：若葉が散る
        if (follow != null && arrows.TryGetValue(follow, out LightArrowFx la)) { arrows.Remove(follow); if (la != null) la.Pop(); }
        if (follow == null || !sprouts.TryGetValue(follow, out SeedSproutFx s)) return;
        sprouts.Remove(follow);
        if (s != null) s.Pop();
    }

    // 予告が満ちた瞬間（hold が 1 に近づいた時）：狩猟弓・潮見の槍は光る
    public static void PeakCue(WeaponData d, Vector3 pos)
    {
        if (d == null) return;
        switch (d.motionStyle)
        {
            case WeaponMotionStyle.HunterBow:
                SkillFx.Burst(pos, 0.4f, 0.12f, new Color(1f, 1f, 0.9f, 0.9f), 0.12f, SkillFx.Glow, "Effect", 9); break;
            case WeaponMotionStyle.Javelin:
                SkillFx.Burst(pos, 0.7f, 0.16f, new Color(0.7f, 1f, 0.95f, 0.95f), 0.16f, SkillFx.Glow, "Effect", 9); break;
            case WeaponMotionStyle.KingsThrow:   // ★ 2026-12-23 王の斧：刃がぎらりと光る（ボスの武器なので大きく）
                SkillFx.Burst(pos, 1.0f, 0.2f, new Color(1f, 0.9f, 0.6f, 0.95f), 0.18f, SkillFx.Glow, "Effect", 9);
                SkillParticles.Burst(pos, MeleeMotionRunner.Spark, 8, 2.5f, 0.3f, 0.05f, 2f); break;
            case WeaponMotionStyle.WindlassBolt:   // 鉄弩：狙いを付けて止まった所で、矢じりが光る
                SkillFx.Burst(pos, 0.35f, 0.1f, new Color(1f, 0.95f, 0.85f, 0.9f), 0.12f, SkillFx.Glow, "Effect", 9); break;
        }
    }

    // ★ 2026-12-15 星穿ちの長弓：引き切った所で、矢じりに星がきらっと光り、狙いの方へ細い光の線が一瞬伸びる（予告）
    public static readonly Color StarColor = new Color(1f, 0.95f, 0.7f, 1f);
    public const float StarCueHold = 0.35f;   // 予告の進みがここまで来たら（放つ少し前）
    public static void StarCue(WeaponData d, Vector3 pos, Vector2 aim, bool enemy)
    {
        if (d != null && d.motionStyle == WeaponMotionStyle.JadeAim)   // ★ 2026-12-19 翠玉の指輪：狙う所へ細い光の線が一瞬伸びる（静か・正確）
        {
            SkillFx.Burst(pos, 0.35f, 0.1f, new Color(0.7f, 1f, 0.85f, 0.95f), 0.15f, SkillFx.Glow, "Effect", 9);
            AimLineFx.Spawn(pos, aim, enemy ? 3.5f : 2.5f, enemy ? new Color(0.5f, 1f, 0.75f, 0.6f) : new Color(0.6f, 1f, 0.8f, 0.35f), 0.3f);
            return;
        }
        if (d == null || d.motionStyle != WeaponMotionStyle.StarBow) return;
        Vector3 tip = pos + (Vector3)(aim * 0.22f);
        SkillFx.Burst(tip, 0.55f, 0.15f, SkillFx.A(Color.white, 0.95f), 0.22f, SkillFx.Glow, "Effect", 9);
        StarGlint.Spawn(tip, enemy ? 0.7f : 0.5f, StarColor, 0.35f);
        AimLineFx.Spawn(tip, aim, enemy ? 7f : 4f, enemy ? new Color(1f, 0.92f, 0.55f, 0.75f) : new Color(1f, 0.95f, 0.75f, 0.4f), 0.4f);
    }

    // 放った瞬間：魔法陣を光らせて閉じる
    public static void ReleaseCue(MagicCircleFx circle)
    {
        if (circle == null) return;
        SkillFx.Burst(circle.transform.position, 0.6f, 2.0f, new Color(1f, 1f, 1f, 0.55f), 0.22f, SkillFx.Glow, "Effect", 6);   // 放った瞬間に光が弾ける
        circle.Flash();
        circle.Close();
    }
}
