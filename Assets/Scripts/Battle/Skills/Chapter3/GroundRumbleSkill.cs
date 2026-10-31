using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 3章：地鳴り（鉱山の呪い師。2026-10-30）
//   足を踏み鳴らし、地面を揺らす波が3重に広がる。範囲の相手に少しのダメージと、守りを下げる
//   プレイヤーが使う：周りの敵の防御が下がる（reduction の割合）
//   敵が使う：プレイヤーの受けるダメージが増える（プレイヤーには防御が無いため）
//   Lv3：範囲 +25%　Lv5：下がる量 +50%
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class GroundRumbleSkill : SkillBase
{
    // ★ 2026-10-31 選んでいる間に白く点滅させる相手（SkillTargetHighlight）
    public override void CollectHighlights(System.Collections.Generic.List<Component> into)
    {
        into.AddRange(SkillEffects.OpponentsIn(caster, CasterPosition, Radius(currentLevel)));
    }

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Dark;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 0.8f;
    protected override Color SkillColor => color;

    public float radius = 3.2f;
    public float duration = 6f;
    [Tooltip("プレイヤーが使う時：敵の防御を下げる割合（0.5＝半分）")]
    public float reduction = 0.5f;
    [Tooltip("敵が使う時：プレイヤーの受けるダメージの倍率")]
    public float playerTaken = 1.25f;
    public Color color = new Color(0.65f, 0.45f, 0.85f, 0.85f);

    float Radius(int level) => LeveledRadius(radius) * (level >= 3 ? 1.25f : 1f);
    float Reduction(int level) => Mathf.Min(0.9f, reduction * (level >= 5 ? 1.5f : 1f));
    float Duration(SkillLevelData lv) => duration * Dur(lv);

    public override float PreviewRadius => Radius(currentLevel);
    public override bool PlayerUsesRange => true;
    public override bool PlayerUsesDuration => true;
    protected override bool AIWantsToCast() => NearestOpponent(Radius(currentLevel) * 1.1f) != null;

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float damage = lv != null ? CalculateDamage(lv) : 6f;
        StartCoroutine(Waves(CasterPosition, Radius(currentLevel), damage, Duration(lv)));
    }

    IEnumerator Waves(Vector3 at, float r, float damage, float d)
    {
        CameraShake.Shake(0.15f, 0.35f);
        MagicCircleFx.Spawn(at, r * 2f, SkillFx.A(color, 0.5f), MagicCircleTextures.Style.Hex, 0.8f, unfold: 0.2f);
        for (int i = 0; i < 3; i++)
        {
            SkillFx.Burst(at, 0.4f, r * 2f * (0.7f + 0.15f * i), SkillFx.A(color, 0.6f - 0.15f * i), 0.45f);
            SkillParticles.Burst(at, new Color(0.6f, 0.5f, 0.42f, 0.8f), 10, 2.5f + i, 0.45f, 0.12f, 4f);
            yield return new WaitForSeconds(0.12f);
        }
        foreach (Component c in SkillEffects.OpponentsIn(caster, at, r))
        {
            SkillEffects.Damage(c, damage);
            if (c is EnemyController e) e.ApplyDefenseDown(Reduction(currentLevel), d);
            else SkillStatus.Of(c).Add(d, damageTaken: playerTaken);
            Vector3 p = SkillEffects.PosOf(c);
            SkillFx.Burst(p, 0.3f, 1.2f, SkillFx.A(color, 0.7f), 0.35f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("範囲", $"自分の周り 半径{radius * Rng(lv) * (level >= 3 ? 1.25f : 1f):0.#}"));
        o.Add(("守りを崩す", $"敵の防御 -{Pct(Reduction(level))}（敵が使うと、受けるダメージ{Mul(playerTaken)}）"));
        o.Add(("時間", Sec(Duration(lv))));
    }
}
