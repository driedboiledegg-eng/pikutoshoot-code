using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ★ 魔物使い：羽隠れ（2026-10-22）羽を散らして身を隠す
//   敵が使う：羽を散らして、プレイヤーから離れる方へ下がる（下がる間は当たらない）
//   プレイヤーが使う：羽に紛れて姿を隠す（敵は見失ってうろつき、攻撃が当たらない）
//   Lv3：隠れる時間+0.5秒　Lv5：隠れた瞬間、周りの敵をすくませる
public class FeatherHideSkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Buff | SkillChannel.Status;   // ★ 2026-11-13 紋の経路
    protected override bool StunCancelsWindup => true;   // ★ 2026-11-14 §1-6 予告の間にすくんだら取りやめ

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Wind;   // ★ 2026-10-28 ための演出
    public override bool PlayerUsesDuration => true;   // 強化の画面に「持続」を出す
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Puff;
    protected override float DefaultEnemyWindup => 0.25f;   // とっさに使う
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => featherColor;

    [Header("=== 羽隠れ ===")]
    [Tooltip("プレイヤーが隠れる時間（秒）")]
    public float hideDuration = 2f;
    [Tooltip("敵が下がる距離")]
    public float retreatDistance = 3f;
    [Tooltip("敵が使う：プレイヤーがこの距離まで近いと使う")]
    public float triggerRange = 3.5f;
    public Color featherColor = new Color(0.35f, 0.4f, 0.65f, 0.9f);

    protected override bool AIWantsToCast() => NearestOpponent(triggerRange) != null;

    protected override void OnActivate()
    {
        Vector3 pos = CasterPosition;
        // 羽が舞う
        SkillParticles.Burst(pos + Vector3.up * 0.4f, featherColor, 40, 4f, 1.2f, 0.2f, 0.25f);
        SkillParticles.Burst(pos + Vector3.up * 0.4f, new Color(0.85f, 0.85f, 0.95f, 0.7f), 20, 3f, 1f, 0.16f, 0.2f);

        if (IsEnemyCast) { StartCoroutine(Retreat()); return; }

        SkillLevelData lv = LevelData;
        float d = (hideDuration + (currentLevel >= 3 ? 0.5f : 0f)) * (lv != null ? lv.durationMultiplier : 1f);
        SkillStatus.HidePlayer(d);
        StartCoroutine(FadePlayer(d));
        if (currentLevel >= 5)
            foreach (Component t in SkillEffects.OpponentsIn(caster, pos, 2.5f))
                SkillEffects.Stun(caster, t, 1f);
    }

    // 敵：プレイヤーから離れる方へ、すっと下がる
    IEnumerator Retreat()
    {
        if (!(caster is EnemySkillCaster ec) || ec.Enemy == null) yield break;
        EnemyController enemy = ec.Enemy;
        Transform target = NearestOpponent();
        Vector2 away = target != null ? ((Vector2)(enemy.transform.position - target.position)).normalized : Vector2.up;
        away = (away + Random.insideUnitCircle * 0.4f).normalized;
        const float time = 0.35f;
        enemy.PauseMovement(time + 0.2f);
        enemy.SetShield(true);
        float t = 0f;
        while (t < time && enemy != null)
        {
            enemy.transform.position += (Vector3)(away * retreatDistance / time * Time.deltaTime);
            if (Random.value < 0.5f)
                SkillFx.Burst(enemy.transform.position + Vector3.up * 0.3f, 0.8f, 1.2f, SkillFx.A(featherColor, 0.35f), 0.25f, SkillFx.Glow);
            t += Time.deltaTime;
            yield return null;
        }
        if (enemy != null)
        {
            enemy.SetShield(false);
            SkillParticles.Burst(enemy.transform.position + Vector3.up * 0.4f, featherColor, 16, 2f, 0.8f, 0.16f, 0.2f);
        }
    }

    // プレイヤー：隠れている間、半透明にする
    IEnumerator FadePlayer(float d)
    {
        if (!(caster is PlayerSkillCaster pc) || pc.Player == null) yield break;
        List<SpriteRenderer> rs = new List<SpriteRenderer>(pc.Player.GetComponentsInChildren<SpriteRenderer>());
        float t = 0f;
        while (t < d)
        {
            float a = t < 0.15f ? Mathf.Lerp(1f, 0.3f, t / 0.15f) : (d - t < 0.2f ? Mathf.Lerp(1f, 0.3f, (d - t) / 0.2f) : 0.3f);
            foreach (SpriteRenderer r in rs) if (r != null) { Color c = r.color; c.a = a; r.color = c; }
            if (Random.value < 0.15f)
                SkillParticles.Burst(pc.Player.transform.position + Vector3.up * 0.5f, featherColor, 2, 0.8f, 1f, 0.14f, 0.15f);
            t += Time.deltaTime;
            yield return null;
        }
        foreach (SpriteRenderer r in rs) if (r != null) { Color c = r.color; c.a = 1f; r.color = c; }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("隠れる", Sec((hideDuration + (level >= 3 ? 0.5f : 0f)) * Dur(lv))));
        if (level >= 5) o.Add(("Lv5", "隠れた瞬間、周りをすくませる"));
    }
}
