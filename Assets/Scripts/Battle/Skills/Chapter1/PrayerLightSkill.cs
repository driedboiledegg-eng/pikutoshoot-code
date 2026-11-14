using System.Collections.Generic;
using UnityEngine;

// ★ 聖職者：祈りの灯（2026-10-22）
//   光る魔法陣を置く。輪の中にいる味方は、毎秒少しずつ回復する
//   敵が使う：自分ではなく、近くの仲間（いちばん傷ついている仲間）の足元に置く（2026-10-22 変更）
//   Lv3：輪の中では受けるダメージ−15%　Lv5：輪が置いた相手についてくる
public class PrayerLightSkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Heal | SkillChannel.Buff;   // ★ 2026-11-13 紋の経路
    protected override bool StunCancelsWindup => true;   // ★ 2026-11-14 §1-6 予告の間にすくんだら取りやめ

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;   // ★ 2026-10-28 ための演出
    public override bool PlayerUsesRange => true;      // 強化の画面に「範囲」を出す
    public override bool PlayerUsesDuration => true;   // 強化の画面に「持続」を出す
    // ★ 敵が使う時の「ため」とモーション
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 0.9f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Holy;
    protected override Color SkillColor => color;

    [Header("=== 祈りの灯 ===")]
    [Tooltip("輪の半径（レベルの rangeMultiplier を掛ける）")]
    public float radius = 2f;
    [Tooltip("輪が残る時間（秒。レベルの durationMultiplier を掛ける）")]
    public float duration = 6f;
    [Tooltip("回復する間隔（秒）")]
    public float tickInterval = 0.5f;
    [Tooltip("敵が使う時、仲間を探す距離")]
    public float allySearchRadius = 6f;
    [Header("=== 敵（聖職者）が使う時（2026-10-26）===")]
    [Tooltip("毎秒、輪の中の仲間の最大HPのこの割合を回復する（村長戦：輪がある間に守り、消えた瞬間に叩く）")]
    public float enemyHealRatioPerSecond = 0.05f;
    [Tooltip("輪の中の仲間が受けるダメージの倍率（守りが上がる）")]
    public float enemyDamageTaken = 0.55f;
    [Tooltip("輪の色")]
    public Color color = new Color(1f, 0.88f, 0.45f, 0.8f);

    public override float PreviewRadius => LeveledRadius(radius);   // ★ 範囲の円（2026-10-23）

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float r = radius * (lv != null ? lv.rangeMultiplier : 1f);
        float d = duration * (lv != null ? lv.durationMultiplier : 1f);
        float healPerSecond = lv != null ? CalculateHeal(lv) : 4f;

        Transform at = PickPlace();
        Vector3 pos = at != null ? at.position : CasterPosition;

        // ★ 2026-10-26：敵が使う時は、置いた相手の最大HPに合わせて大きく回復し、守りも大きく上げる
        //   （以前は毎秒3ほどで、村長の大きなHPにはほとんど効かなかった）
        // ★ 2026-10-28：守り（受けるダメージの倍率）は、敵が使う時と同じにする（以前はプレイヤーが使うと Lv3 まで守りが上がらなかった）
        float taken = Mathf.Min(currentLevel >= 3 ? 0.85f : 1f, enemyDamageTaken);
        if (IsEnemyCast)
        {
            EnemyController target = at != null ? at.GetComponent<EnemyController>() : null;
            if (target != null) healPerSecond = Mathf.Max(healPerSecond, target.maxHP * enemyHealRatioPerSecond);
        }

        // 使い手から置く場所へ、光の筋が飛ぶ
        if (at != null && at != CasterTransform)
            SkillFx.Beam(CasterPosition + Vector3.up * 0.4f, pos, color, 0.35f);

        GameObject obj = new GameObject("PrayerLight_Auto");
        obj.transform.position = pos;
        PrayerLightZone zone = obj.AddComponent<PrayerLightZone>();
        zone.Setup(caster, r, d, tickInterval, healPerSecond,
            damageTaken: taken,
            follow: currentLevel >= 5 ? at : null,
            color: color);
    }

    // 置く場所：敵 → 近くでいちばん傷ついている仲間（自分以外を優先）。プレイヤー → 自分
    Transform PickPlace()
    {
        if (!IsEnemyCast || !(caster is EnemySkillCaster ec) || ec.Enemy == null) return CasterTransform;
        EnemyController best = null;
        float bestScore = float.MaxValue;
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(ec.Enemy.transform.position, allySearchRadius))
        {
            EnemyController e = hit != null ? hit.GetComponent<EnemyController>() : null;
            if (e == null || e == ec.Enemy) continue;
            // 傷ついているほど・周りに仲間が多いほど選ぶ
            float score = e.HPRatio - 0.05f * Physics2D.OverlapCircleAll(e.transform.position, radius).Length;
            if (score < bestScore) { bestScore = score; best = e; }
        }
        return best != null ? best.transform : ec.Enemy.transform;
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("範囲", $"半径{radius * Rng(lv):0.#}"));
        o.Add(("時間", Sec(duration * Dur(lv))));
        o.Add(("受けるダメージ", "-" + Pct(1f - enemyDamageTaken)));
        if (level >= 5) o.Add(("Lv5", "輪が置いた相手についてくる"));
    }

    public override bool Preview(SkillLevelData lv, int level, float maxHP, out Outcome o)
    {
        o = Neutral;
        float d = duration * Dur(lv);
        o.taken = Mathf.Min(level >= 3 ? 0.85f : 1f, enemyDamageTaken);
        o.duration = d;
        float perSecond = lv != null ? lv.baseHeal + maxHP * lv.hpReferenceRate : 0f;
        o.heal = perSecond * d;   // 輪の中にいる間ずっと
        return true;
    }
}
