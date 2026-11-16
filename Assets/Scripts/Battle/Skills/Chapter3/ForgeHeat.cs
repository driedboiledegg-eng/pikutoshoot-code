using UnityEngine;

// ★ 3章：鍛え直しの「熱」（2026-11-16。docs/CHAPTER3_SKILL_REDESIGN.md §1）
//   プレイヤーの武器（WeaponBase の溜めと解放）と ReforgeSkill の間をつなぐ、ただ 1 つの置き場。
//   ・熱があるうち（Hot）：長押しですぐ満タン。解放の後の近接の待ち・遠距離のオーバーヒートが無い。解放 1 回（同じフレームの全部の武器）で熱を 1 つ使う
//   ・熱い解放と次の解放の間は Gap 秒あける
//   ・熱を使い切る／制限時間が来る → CoolSeconds 秒、武器を溜められない（Cooling。ふつうの攻撃は続く）
public static class ForgeHeat
{
    public const float CoolSeconds = 4f;
    public const float Gap = 0.4f;

    public static int Charges { get; private set; }
    public static float HotMul { get; private set; } = 1f;      // 熱い解放の威力
    public static bool Finisher { get; private set; }           // Lv5：最後の熱の解放はさらに ×2
    public static float Glow;                                    // 武器の焼け具合（0＝なし、〜0.33 赤、〜0.66 橙、1 黄白）。ReforgeSkill が動かす
    public static int ReleaseSerial { get; private set; }       // 何回目の熱い解放か（1 回の解放で 1 度だけの演出に使う）
    public static bool LastWasFinal { get; private set; }       // 直前の熱い解放が、最後の熱だったか

    static float until = float.MaxValue, coolUntil, nextHot, lastMul = 1f;
    static int lastFrame = -1;

    public static bool Hot => Charges > 0 && Time.time < until;
    public static bool Cooling => Time.time < coolUntil;
    public static float Cooling01 => Cooling ? Mathf.Clamp01((coolUntil - Time.time) / CoolSeconds) : 0f;   // 1 → 0
    public static bool InGap => Time.time < nextHot;
    public static float LimitLeft => Hot && until < float.MaxValue ? until - Time.time : 0f;

    public static event System.Action<bool> Released;      // 熱い解放をした（最後の熱か）
    public static event System.Action<WeaponBase, EnemyController, float, Vector3, bool> HitLanded;   // 熱い解放が当たった（武器・敵・ダメージ・場所・最後の熱か）
    public static event System.Action CoolingBegan;

    // 炉に火を入れる（槌を打つ前）。制限時間は StartLimit を呼ぶまで数えない
    public static void Begin(float hotMul, bool finisher)
    {
        Charges = 0; HotMul = hotMul; Finisher = finisher;
        until = float.MaxValue; coolUntil = 0f; nextHot = 0f; LastWasFinal = false;
    }
    public static void AddCharge() => Charges++;
    public static void StartLimit(float seconds) => until = Time.time + seconds;

    // 時間切れを見る（ReforgeSkill が毎フレーム呼ぶ）
    public static void Tick()
    {
        if (Charges > 0 && Time.time >= until) { Charges = 0; BeginCooling(); }
    }

    // 武器が解放した時に呼ぶ。熱い解放なら威力の倍率（1 より大きい）、そうでなければ 1。
    //   同じフレームに解放した武器は、まとめて熱 1 つ（全部の武器が同じ倍率になる）
    public static float Release()
    {
        if (Time.frameCount == lastFrame) return lastMul;
        if (!Hot || InGap) return 1f;
        Charges--;
        LastWasFinal = Charges <= 0;
        lastMul = HotMul * (LastWasFinal && Finisher ? 2f : 1f);
        lastFrame = Time.frameCount;
        nextHot = Time.time + Gap;
        ReleaseSerial++;
        Released?.Invoke(LastWasFinal);
        if (LastWasFinal) BeginCooling();
        return lastMul;
    }

    public static void Hit(WeaponBase weapon, EnemyController enemy, float damage, Vector3 pos, bool last) =>
        HitLanded?.Invoke(weapon, enemy, damage, pos, last);

    static void BeginCooling()
    {
        coolUntil = Time.time + CoolSeconds;
        CoolingBegan?.Invoke();
    }

    // 全部消す（スキルが消えた時・ステージの切り替わり）
    public static void Clear()
    {
        Charges = 0; Glow = 0f; until = float.MaxValue; coolUntil = 0f; nextHot = 0f; lastFrame = -1; lastMul = 1f; LastWasFinal = false;
    }
}
