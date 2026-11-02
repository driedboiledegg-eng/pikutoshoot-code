using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （BeastSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
//   咆哮（Roar）：周りの相手の弾を全部消し、近くの相手を1秒すくませる
//   脱皮（Molt）：最大HPの15%を回復し、自分の弱体（遅い・燃える・毒・印）を全部消す
//   巨獣の足踏み（GiantStomp）：画面全体の相手を3秒遅くし、少し傷つける（弾は遅くならない）
//   巨獣の加護（GiantSlayerBlessing・常時）：大きい敵へのダメージ +15%（敵が持つと、こちらの呼び出し・おとりに強い＝攻撃×1.15）
//   山崩し（MountainCollapse）：画面全体に衝撃と1秒の気絶。大亀が使うと、古亀の甲羅でだけ受けられる大ダメージ
//   嵐（Storm）：seconds 秒、画面に横風。弾が横へ流される（敵味方とも）
//   竜の叡智（DragonsWisdom）：seconds 秒、全部の武器が強くなる（レベル+2の代わりに攻撃×1.3）。ドラゴンが使うと周りの民が強くなる
public class RoarSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into) { foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, radius)) into.Add(c); }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rage;
    public override bool PlayerUsesRange => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Howl;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override Color SkillColor => new Color(1f, 0.8f, 0.5f, 0.9f);
    public float radius = 4f;
    public float stun = 1f;

    protected override void OnActivate()
    {
        float r = LeveledRadius(radius);
        Vector3 p = CasterPosition;
        SkillFx.Burst(p, 0.5f, r * 2.2f, SkillColor, 0.5f, SkillFx.Glow);
        CameraShake.Shake(0.08f, 0.2f);
        bool enemySide = IsEnemyCast;
        for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
        {
            WeaponProjectile b = WeaponProjectile.Active[i];
            if (b == null || b.isEnemyProjectile == enemySide) continue;
            if (Vector2.Distance(b.transform.position, p) > r) continue;
            SkillParticles.Burst(b.transform.position, SkillColor, 3, 1.5f, 0.2f, 0.07f);
            Destroy(b.gameObject);
        }
        foreach (Component c in SkillEffects.OpponentsIn(caster, p, r * 0.6f))
        {
            if (c is EnemyController e) { if (!e.isObjective) SkillEffects.Stun(e, stun * (currentLevel >= 5 ? 1.5f : 1f)); }
            else SkillEffects.Stun(c, stun);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("範囲", $"{radius * Rng(lv):0.#}")); o.Add(("すくむ", Sec(stun * (level >= 5 ? 1.5f : 1f))));
    }
}
