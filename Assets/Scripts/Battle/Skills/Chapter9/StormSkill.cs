using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （BeastSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class StormSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Wind;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Spread;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => new Color(0.8f, 0.9f, 1f, 0.9f);
    public float seconds = 10f;
    public float windSpeed = 2.5f;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData) * (currentLevel >= 3 ? 1.3f : 1f);
        Chapter9Field.Blow(new Vector2(Random.value < 0.5f ? -windSpeed : windSpeed, 0f), dur);
        StartCoroutine(Gust(dur));
    }

    IEnumerator Gust(float dur)
    {
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            Vector3 at = CasterPosition + new Vector3(Random.Range(-6f, 6f), Random.Range(-4f, 6f), 0f);
            SkillParticles.Burst(at, new Color(0.9f, 0.95f, 1f, 0.5f), 1, Mathf.Abs(Chapter9Field.Wind.x) * 2f, 0.5f, 0.08f);
            yield return null;
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("横風", Sec(seconds * Dur(lv) * (level >= 3 ? 1.3f : 1f)))); }
}
