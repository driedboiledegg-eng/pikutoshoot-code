using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 4章：大実験（科学の女王。2026-11-02）
//   duration 秒、画面の全員の攻撃の属性が入れ替わる（物理↔魔法。血はそのまま。Chapter4Field.ElementSwapped）。
//   女王が使うと、こちらの守りの武器が合わなくなる。血の守りか、入れ替わった後の属性に合う守りで耐える。
//   プレイヤーが使うと、敵の魔法の弾を物理の守りで消せるようになる
//   Lv3：時間+30%　Lv5：使った瞬間、周りの相手の弾を全部消す
public class GrandExperimentSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into) => AddPlayerWeapons(into);
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Arcane;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 1.0f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Hex;
    protected override Color SkillColor => new Color(0.85f, 0.45f, 1f, 0.9f);

    [Header("=== 大実験 ===")]
    public float duration = 10f;

    protected override void OnActivate()
    {
        float dur = duration * Dur(LevelData);
        Chapter4Field.SwapElements(dur);
        Vector3 p = CasterPosition;
        SkillFx.Burst(p, 0.5f, 12f, new Color(1f, 0.4f, 0.4f, 0.4f), 0.7f, SkillFx.Glow);
        SkillFx.Burst(p, 0.5f, 12f, new Color(0.4f, 0.6f, 1f, 0.4f), 0.9f, SkillFx.Glow);
        CameraShake.Shake(0.08f, 0.2f);
        if (currentLevel >= 5)
        {
            for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
            {
                WeaponProjectile w = WeaponProjectile.Active[i];
                if (w == null || w.isEnemyProjectile != !IsEnemyCast) continue;
                SkillParticles.Burst(w.transform.position, SkillColor, 4, 1.5f, 0.2f, 0.07f);
                Destroy(w.gameObject);
            }
        }
        StartCoroutine(Sparkle(dur));
    }

    IEnumerator Sparkle(float dur)
    {
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            if (Random.value < 0.2f)
            {
                bool red = Random.value < 0.5f;
                Vector3 at = CasterPosition + (Vector3)(Random.insideUnitCircle * 6f);
                SkillParticles.Burst(at, red ? new Color(1f, 0.4f, 0.4f, 0.8f) : new Color(0.45f, 0.65f, 1f, 0.8f), 1, 0.5f, 0.6f, 0.08f);
            }
            yield return null;
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("入れ替え", "物理↔魔法"));
        o.Add(("続く", Sec(duration * Dur(lv))));
        if (level >= 5) o.Add(("使った時", "相手の弾を消す"));
    }
}
