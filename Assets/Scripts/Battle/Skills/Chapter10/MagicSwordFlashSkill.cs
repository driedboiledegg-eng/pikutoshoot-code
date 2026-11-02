using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （SpiritSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
//   魔剣の一閃（MagicSwordFlash）：光の剣が直線に斬り抜けて戻る（往復で2回当たる）。HPを払う
//   流星落とし（MeteorDrop）：なぞった向きの線に沿って、流れ星が端から順に5つ落ちる
//   衛星爆破（SatelliteBurst）：8秒、自分の周りに珠を3つ回し、触れた相手の所で爆発
//   魔力暴走（ManaOverload）：MPを全部使い、狙った所で爆発。使ったMPが多いほど範囲もダメージも大きい
//   精霊の呼び出し（SpiritSummon）：火の精霊を15秒呼ぶ。HPを10%払うと2体
//   血魔変換（BloodToMana・常時）：HPを払った時、その20%をMPとして得る
//   潮の満ち引き（EbbAndFlow）：HPとMPの割合を入れ替える（敵が使うと、HPを半分回復する）
//   正午の陽光（NoonSunlight）：8秒、画面の全部の相手が燃え続け、自分の攻撃×1.3
public class MagicSwordFlashSkill : DragSkillBase
{
    public override void CollectHighlights(List<Component> into)
    {
        Vector2 d;
        if (!AimPreviewDirection(out d)) { Transform t = NearestOpponent(); d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up; }
        d.Normalize();
        Vector2 o = CasterPosition;
        foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, LeveledRadius(length) + 1f))
        {
            Vector2 p = (Vector2)c.transform.position - o;
            float along = Vector2.Dot(p, d);
            if (along > 0f && along <= LeveledRadius(length) && Mathf.Abs(d.x * p.y - d.y * p.x) <= 0.8f) into.Add(c);
        }
    }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rage;
    public override bool PlayerUsesRange => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Attack;
    protected override float DefaultEnemyWindup => 0.6f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Star;
    protected override Color SkillColor => new Color(0.9f, 0.3f, 0.4f, 0.95f);
    public float length = 7f;

    public override void ShowAimPreview(bool on)
    {
        if (!on || !CasterAlive) { base.ShowAimPreview(false); return; }
        Transform t = NearestOpponent();
        Vector2 d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up;
        AimPreview.ShowLane(CasterTransform, d, LeveledRadius(length), 1.2f);
    }
    public override void UpdateAimPreview(Vector2 screenDirection) { if (screenDirection.sqrMagnitude > 4f) AimPreview.SetDirection(screenDirection); }
    protected override bool AIWantsToCast() => NearestOpponent(length) != null;

    protected override void OnActivate()
    {
        Vector2 dir = fireDirection.sqrMagnitude > 0.0001f ? fireDirection.normalized : Vector2.up;
        StartCoroutine(Slash(dir, LeveledRadius(length), CalculateDamage(LevelData)));
    }

    IEnumerator Slash(Vector2 dir, float len, float damage)
    {
        Vector3 from = CasterPosition, to = from + (Vector3)(dir * len);
        for (int pass = 0; pass < 2; pass++)
        {
            Chapter4Runner.Line(from, to, SkillColor, 0.12f, 0.25f);
            foreach (Component c in SkillEffects.OpponentsIn(caster, from, len + 1f))
            {
                Vector2 rel = c.transform.position - from;
                float along = Vector2.Dot(rel, dir);
                if (along < 0f || along > len || Mathf.Abs(dir.x * rel.y - dir.y * rel.x) > 0.8f) continue;
                SkillEffects.Damage(c, damage);
                SkillEffects.Push(c, c.transform.position - from, 1f);
                MeleeImpactEffect.PlaySlash(c.transform.position + Vector3.up * 0.15f, dir, WeaponElement.Magic, pass == 1);
            }
            yield return new WaitForSeconds(0.3f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("届く", $"{length * Rng(lv):0.#}")); o.Add(("往復", "2回")); }
}
