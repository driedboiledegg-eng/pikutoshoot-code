using UnityEngine;

// ★ 聖職者：祈りの灯（2026-10-22）
//   足元に光る輪を置く。輪の中にいる味方は、毎秒少しずつ回復する
//   敵が使う：輪の中の敵が回復する（プレイヤーは輪の中の敵を先に倒すか、押し出す）
//   Lv3：輪の中では受けるダメージ−15%　Lv5：輪が使い手についてくる
public class PrayerLightSkill : SkillBase
{

    // ★ 敵が使う時の「ため」とモーション
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 0.9f;
    [Header("=== 祈りの灯 ===")]
    [Tooltip("輪の半径（レベルの rangeMultiplier を掛ける）")]
    public float radius = 2f;
    [Tooltip("輪が残る時間（秒。レベルの durationMultiplier を掛ける）")]
    public float duration = 6f;
    [Tooltip("回復する間隔（秒）")]
    public float tickInterval = 0.5f;
    [Tooltip("輪の色")]
    public Color color = new Color(1f, 0.9f, 0.5f, 0.55f);

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float r = radius * (lv != null ? lv.rangeMultiplier : 1f);
        float d = duration * (lv != null ? lv.durationMultiplier : 1f);
        float healPerSecond = lv != null ? CalculateHeal(lv) : 4f;

        GameObject obj = new GameObject("PrayerLight_Auto");
        obj.transform.position = CasterPosition;
        PrayerLightZone zone = obj.AddComponent<PrayerLightZone>();
        zone.Setup(caster, r, d, tickInterval, healPerSecond,
            damageTaken: currentLevel >= 3 ? 0.85f : 1f,
            follow: currentLevel >= 5 ? CasterTransform : null,
            color: color);
    }
}
