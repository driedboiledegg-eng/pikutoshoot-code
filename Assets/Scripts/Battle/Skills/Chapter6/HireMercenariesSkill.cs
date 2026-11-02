using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （GoldSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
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
