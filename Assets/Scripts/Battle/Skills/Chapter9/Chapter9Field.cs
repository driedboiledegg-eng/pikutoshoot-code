using UnityEngine;

// ★ 9章のスキルが場にかける効き目（2026-11-02）
//   ・嵐：弾が横へ流される（WeaponProjectile が読む）
//   ・巨獣の加護：大きい敵へのダメージ +15%（Chapter9Hits が読む）
public static class Chapter9Field
{
    static float windUntil;
    public static Vector2 Wind { get; private set; }
    public static bool WindOn => Time.time < windUntil;
    public static void Blow(Vector2 wind, float seconds) { Wind = wind; windUntil = Time.time + seconds; }

    static float slayerUntil;
    public static bool GiantSlayer => Time.time < slayerUntil;
    public static void KeepGiantSlayer(float seconds) => slayerUntil = Time.time + seconds;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { windUntil = slayerUntil = 0f; Wind = Vector2.zero; }
}
