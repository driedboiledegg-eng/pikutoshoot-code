using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （CreatureSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
//   擬態（Mimicry・自動）：HPが50%を切ると seconds 秒、狙われなくなる（範囲の攻撃は当たる）。プレイヤーは姿を隠す（羽隠れと同じ）
//   丸呑み（SwallowWhole）：敵1体を seconds 秒飲み込んで戦いから外し、吐き出す時に大ダメージ（ボスは飲めない）。敵が使うと、こちらの武器を1本飲み込む
public class MimicrySkill : AutoSkillBase
{
    protected override Color SkillColor => new Color(0.5f, 0.7f, 0.4f, 0.9f);
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Puff;
    protected override float DefaultEnemyWindup => 0.2f;
    protected override float PlayerChargeTime => 0.2f;
    public float seconds = 4f;
    public float hpBelow = 0.5f;

    protected override bool CheckCondition() => caster != null && caster.HPRatio < hpBelow;
    protected override bool AIWantsToCast() => CheckCondition();

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData);
        if (IsEnemyCast) Chapter7Field.Hide(caster.Transform, dur);
        else SkillStatus.HidePlayer(dur);
        StartCoroutine(Fade(dur));
    }

    IEnumerator Fade(float dur)
    {
        Transform t = CasterTransform;
        SpriteRenderer[] rs = t != null ? t.GetComponentsInChildren<SpriteRenderer>() : null;
        if (rs == null) yield break;
        foreach (SpriteRenderer r in rs) if (r != null) r.color = new Color(r.color.r, r.color.g, r.color.b, 0.3f);
        yield return new WaitForSeconds(dur);
        foreach (SpriteRenderer r in rs) if (r != null) r.color = new Color(r.color.r, r.color.g, r.color.b, 1f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("HPが", $"{hpBelow * 100f:0}%を切ると"));
        o.Add(("狙われない", Sec(seconds * Dur(lv))));
    }
}
