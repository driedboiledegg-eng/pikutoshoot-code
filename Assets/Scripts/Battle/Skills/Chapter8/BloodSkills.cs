using System.Collections.Generic;
using UnityEngine;

// ★ 8章：血と武神のスキル（2026-11-02）
//   血の契約（BloodPact）：最大HPの15%を払い、最大MPの40%を回復（敵が使うと、周りの仲間のスキルがすぐ使える）
//   血の刃（BloodBlade）：最大HPの10%を払い、seconds 秒、全部の攻撃に出血（Chapter8Field.Bleed）
//   武神の降臨（Descent）：seconds 秒、全部の武器の一撃に最大HP×rate が足される（Chapter8Field.Descent）
//   不眠の行（SleeplessVigil・常時）：戦いが長いほど攻撃が上がる（60秒で +max）
//   救済（Salvation）：HPが少ないほど多く回復（30%以下なら40%、70%以上なら10%）。敵が使うと、いちばん傷ついた仲間を回復
public class BloodPactSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rage;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => new Color(0.9f, 0.15f, 0.25f, 0.9f);
    public float mpRatio = 0.4f;
    public float allyRadius = 4f;

    protected override void OnActivate()
    {
        float r = mpRatio * (currentLevel >= 5 ? 1.25f : 1f);
        if (!IsEnemyCast)
        {
            if (player != null) player.RecoverMPInstant(player.MaxMP * r);
            SkillFx.Burst(CasterPosition, 0.4f, 2f, new Color(0.4f, 0.6f, 1f, 0.8f), 0.5f, SkillFx.Glow);
            return;
        }
        // 敵：周りの仲間のスキルの待ち時間を大きく進める
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || Vector2.Distance(e.transform.position, CasterPosition) > allyRadius) continue;
            EnemySkillController c = e.GetComponent<EnemySkillController>();
            if (c == null) continue;
            foreach (EnemySkillSlot slot in c.skillSlots) if (slot != null && slot.skill != this) slot.cooldownTimer += 6f;
            SkillParticles.Burst(e.transform.position + Vector3.up * 0.4f, SkillColor, 6, 1.5f, 0.4f, 0.08f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("HPを払う", Pct(hpCostRatio)));
        o.Add(("MPを回復", Pct(mpRatio * (level >= 5 ? 1.25f : 1f))));
    }
}

public class BloodBladeSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into) => AddPlayerWeapons(into);
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rage;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Star;
    protected override Color SkillColor => new Color(0.9f, 0.15f, 0.2f, 0.9f);
    public float seconds = 8f;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData) * (currentLevel >= 3 ? 1.3f : 1f);
        Chapter8Field.Bleed(IsEnemyCast, dur);
        SkillFx.Burst(CasterPosition, 0.4f, 2.4f, SkillColor, 0.5f, SkillFx.Glow);
        SkillParticles.Burst(CasterPosition + Vector3.up * 0.4f, SkillColor, 20, 2.5f, 0.6f, 0.1f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("HPを払う", Pct(hpCostRatio)));
        o.Add(("出血", Sec(seconds * Dur(lv) * (level >= 3 ? 1.3f : 1f))));
    }
}

public class DescentOfWarGodSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into) => AddPlayerWeapons(into);
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 1.0f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Holy;
    protected override Color SkillColor => new Color(1f, 0.85f, 0.4f, 0.9f);
    public float seconds = 10f;
    public float rate = 0.03f;
    public Sprite fistSprite;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData);
        Chapter8Field.Descent(IsEnemyCast, dur, rate * (currentLevel >= 5 ? 1.5f : 1f));
        Vector3 p = CasterPosition;
        SkillFx.Burst(p + Vector3.up * 2.5f, 1.5f, 3f, SkillColor, 0.6f, fistSprite != null ? fistSprite : SkillFx.Glow);
        SkillFx.Burst(p, 0.4f, 3f, SkillColor, 0.5f, SkillFx.Glow);
        CameraShake.Shake(0.1f, 0.2f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("一撃に", $"最大HPの{rate * (level >= 5 ? 1.5f : 1f) * 100f:0.#}%"));
        o.Add(("続く", Sec(seconds * Dur(lv))));
    }
}

public class SleeplessVigilSkill : SkillBase
{
    public override bool IsPassive => true;
    protected override Color SkillColor => new Color(1f, 0.8f, 0.5f, 0.9f);
    public float maxBonus = 0.15f;
    public float fullAt = 60f;
    float tick;

    protected override void Update()
    {
        base.Update();
        if (!CasterAlive) return;
        tick += Time.deltaTime;
        if (tick < 0.3f) return;
        tick = 0f;
        float k = Mathf.Clamp01(Time.timeSinceLevelLoad / fullAt);
        float p = 1f + maxBonus * (1f + 0.1f * (currentLevel - 1)) * k;
        SkillStatus.Of(caster.Transform).Keep(this, 0.45f, power: p);
    }

    protected override void OnActivate() { }
    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(($"{fullAt:0}秒で", $"攻撃+{maxBonus * (1f + 0.1f * (level - 1)) * 100f:0}%"));
    }
}

public class SalvationSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Holy;
    protected override Color SkillColor => new Color(1f, 0.95f, 0.7f, 0.9f);
    public float lowHeal = 0.4f, highHeal = 0.1f;
    public float allyRadius = 5f;

    float Ratio(float hp) => Mathf.Lerp(lowHeal, highHeal, Mathf.InverseLerp(0.3f, 0.7f, hp)) * (currentLevel >= 5 ? 1.25f : 1f);

    protected override void OnActivate()
    {
        Component target = caster != null ? caster.Transform : null;
        float hp = caster != null ? caster.HPRatio : 1f;
        if (IsEnemyCast)
        {
            // いちばん傷ついた仲間
            EnemyController best = null; float bh = 1f;
            foreach (EnemyController e in EnemyController.Active)
            {
                if (e == null || e.IsDeadNow || Vector2.Distance(e.transform.position, CasterPosition) > allyRadius) continue;
                if (e.HPRatio < bh) { bh = e.HPRatio; best = e; }
            }
            if (best != null) { target = best; hp = best.HPRatio; }
        }
        if (target == null) return;
        float amount = (target is EnemyController ec ? ec.maxHP : caster.MaxHP) * Ratio(hp);
        SkillEffects.Heal(target, amount);
        SkillFx.Burst(target.transform.position, 0.4f, 2.2f, SkillColor, 0.5f, SkillFx.Glow);
        SkillParticles.Burst(target.transform.position + Vector3.up * 0.3f, SkillColor, 16, 2f, 0.6f, 0.1f, -1f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("HP30%以下で", Pct(lowHeal * (level >= 5 ? 1.25f : 1f))));
        o.Add(("HP70%以上で", Pct(highHeal * (level >= 5 ? 1.25f : 1f))));
    }
}
