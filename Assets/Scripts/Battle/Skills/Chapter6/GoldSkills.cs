using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 6章：ゴールドを使うスキル（2026-11-02）
//   傭兵を雇う（HireMercenaries）：ゴールドを払い、傭兵（剣・弓）を life 秒呼ぶ。敵（勧誘係）が使うと、傭兵団の団員を呼ぶ
//   金の盾（GoldenShield）：seconds 秒、受けるダメージをゴールドで払う（1ダメージ＝1ゴールド。無いと効かない）。敵が使うとシールド
//   一攫千金（Jackpot）：seconds 秒、倒した敵のゴールドが2倍。その間、受けるダメージ×1.2
//   大盤振る舞い（LavishFeast）：ゴールドを払い、seconds 秒、周りの味方が攻撃×1.3・速さ×1.2・受けるダメージ−20%（会長は攻撃せず、これで団長を強くする）
public class HireMercenariesSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Summon;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Point;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => new Color(1f, 0.85f, 0.3f, 0.9f);

    [Tooltip("呼ぶ傭兵（敵の Prefab。プレイヤーは味方として、敵は敵として出る）")]
    public GameObject[] mercenaries;
    public int gold = 300;
    public float life = 15f;
    public int maxAlive = 4;
    readonly List<GameObject> summoned = new List<GameObject>();

    protected override bool AIWantsToCast()
    {
        summoned.RemoveAll(g => g == null);
        return summoned.Count < maxAlive && NearestOpponent(9f) != null;
    }

    protected override void OnActivate()
    {
        if (mercenaries == null || mercenaries.Length == 0) return;
        float dur = life * Dur(LevelData);
        int n = currentLevel >= 5 ? 3 : 2;
        if (!IsEnemyCast)
        {
            if (!Chapter6Field.TrySpend(gold)) { SkillParticles.Burst(CasterPosition + Vector3.up * 0.5f, Color.gray, 6, 1.5f, 0.3f, 0.08f); return; }
            float damage = CalculateDamage(LevelData);
            for (int i = 0; i < n; i++)
            {
                GameObject prefab = mercenaries[i % mercenaries.Length];
                Vector3 p = CasterPosition + new Vector3((i - (n - 1) * 0.5f) * 0.9f, 0.6f, 0f);
                AllyBeast.Spawn(caster, prefab, p, damage, dur, SkillColor);
                SkillParticles.Burst(p, SkillColor, 10, 2f, 0.4f, 0.1f);
            }
            return;
        }
        for (int i = 0; i < n; i++)
        {
            GameObject prefab = mercenaries[i % mercenaries.Length];
            Vector3 p = CasterPosition + new Vector3((i - (n - 1) * 0.5f) * 0.9f, -0.4f, 0f);
            GameObject g = Object.Instantiate(prefab, p, Quaternion.identity);
            EnemyController ec = g.GetComponent<EnemyController>();
            if (ec != null) ec.isSummoned = true;
            summoned.Add(g);
            SkillParticles.Burst(p, SkillColor, 10, 2f, 0.4f, 0.1f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("ゴールド", $"{gold}"));
        o.Add(("傭兵", $"{(level >= 5 ? 3 : 2)}人・{Sec(life * Dur(lv))}"));
    }
}

public class GoldenShieldSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Hex;
    protected override Color SkillColor => new Color(1f, 0.85f, 0.3f, 0.9f);
    public float seconds = 8f;
    public float goldPerDamage = 1f;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData);
        Component t = caster != null ? caster.Transform : null;
        if (t == null) return;
        if (IsEnemyCast)
        {
            SkillStatus.Of(t).AddShield(caster.MaxHP * 0.4f, dur);
        }
        else
        {
            float rate = goldPerDamage * (currentLevel >= 5 ? 0.5f : 1f);
            SkillStatus.Of(t).SetRedirect(damage =>
            {
                int cost = Mathf.CeilToInt(damage * rate);
                if (!Chapter6Field.TrySpend(cost)) return false;
                SkillParticles.Burst(t.transform.position + Vector3.up * 0.4f, SkillColor, 5, 2f, 0.3f, 0.08f, 1f);
                return true;
            }, dur);
        }
        SkillFx.Burst(t.transform.position, 0.5f, 2.2f, SkillColor, 0.5f, SkillFx.Glow);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("1ダメージ", $"{goldPerDamage * (level >= 5 ? 0.5f : 1f):0.#}ゴールド"));
        o.Add(("続く", Sec(seconds * Dur(lv))));
    }
}

public class JackpotSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rage;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Star;
    protected override Color SkillColor => new Color(1f, 0.8f, 0.2f, 0.9f);
    public float seconds = 10f;
    public float goldMultiplier = 2f;
    public float taken = 1.2f;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData);
        Component t = caster != null ? caster.Transform : null;
        if (t == null) return;
        if (!IsEnemyCast) Chapter6Field.GoldBoost(goldMultiplier * (currentLevel >= 5 ? 1.25f : 1f), dur);
        SkillStatus.Of(t).Add(dur, damageTaken: taken);
        SkillFx.Burst(t.transform.position, 0.4f, 2.4f, SkillColor, 0.5f, SkillFx.Glow);
        SkillParticles.Burst(t.transform.position + Vector3.up * 0.5f, SkillColor, 24, 3f, 0.7f, 0.1f, -2f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("ゴールド", Mul(goldMultiplier * (level >= 5 ? 1.25f : 1f))));
        o.Add(("受けるダメージ", Mul(taken)));
        o.Add(("続く", Sec(seconds * Dur(lv))));
    }
}

public class LavishFeastSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 1.0f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Holy;
    protected override Color SkillColor => new Color(1f, 0.8f, 0.35f, 0.9f);
    public int gold = 600;
    public float seconds = 20f;
    public float power = 1.3f, speed = 1.2f, taken = 0.8f;
    public float allyRadius = 9f;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData);
        List<Component> targets = IsEnemyCast ? SkillEffects.AlliesIn(caster, CasterPosition, allyRadius) : new List<Component>();
        if (!IsEnemyCast)
        {
            if (!Chapter6Field.TrySpend(gold)) { SkillParticles.Burst(CasterPosition + Vector3.up * 0.5f, Color.gray, 6, 1.5f, 0.3f, 0.08f); return; }
            if (player != null) targets.Add(player);
        }
        foreach (Component c in targets)
        {
            SkillStatus.Of(c).Add(dur, speed: speed, power: power, damageTaken: taken);
            SkillFx.Burst(c.transform.position, 0.4f, 1.8f, SkillColor, 0.5f, SkillFx.Glow);
        }
        SkillParticles.Burst(CasterPosition + Vector3.up * 0.6f, SkillColor, 30, 3.5f, 0.8f, 0.1f, -2f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("ゴールド", $"{gold}"));
        o.Add(("攻撃・速さ", $"{Mul(power)}・{Mul(speed)}"));
        o.Add(("続く", Sec(seconds * Dur(lv))));
    }
}
