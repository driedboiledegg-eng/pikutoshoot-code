using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （SpiritSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class SatelliteBurstSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Arcane;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Hex;
    protected override Color SkillColor => new Color(0.7f, 0.85f, 1f, 0.95f);
    public float seconds = 8f, orbit = 1.4f, blast = 1.1f;
    public int orbs = 3;
    public Sprite orbSprite;

    protected override void OnActivate() => StartCoroutine(Orbit(seconds * Dur(LevelData), CalculateDamage(LevelData)));

    IEnumerator Orbit(float dur, float damage)
    {
        int n = orbs + (currentLevel >= 5 ? 1 : 0);
        List<GameObject> gos = new List<GameObject>();
        List<float> angles = new List<float>();
        for (int i = 0; i < n; i++)
        {
            GameObject g = new GameObject("Satellite");
            SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = orbSprite != null ? orbSprite : SkillFx.Glow; sr.color = SkillColor;
            RenderLayers.Set(sr, "Effect"); sr.sortingOrder = 45;
            g.transform.localScale = Vector3.one * 0.35f;
            gos.Add(g); angles.Add(360f / n * i);
        }
        float t = 0f;
        while (t < dur && CasterAlive)
        {
            t += Time.deltaTime;
            for (int i = 0; i < gos.Count; i++)
            {
                if (gos[i] == null) continue;
                angles[i] += 150f * Time.deltaTime;
                Vector3 p = CasterPosition + new Vector3(Mathf.Cos(angles[i] * Mathf.Deg2Rad), Mathf.Sin(angles[i] * Mathf.Deg2Rad), 0f) * orbit;
                gos[i].transform.position = p;
                foreach (Component c in SkillEffects.OpponentsIn(caster, p, 0.45f))
                {
                    SkillFx.Burst(p, 0.3f, blast * 2.2f, SkillColor, 0.35f, SkillFx.Glow);
                    foreach (Component o in SkillEffects.OpponentsIn(caster, p, blast)) { SkillEffects.Damage(o, damage); SkillEffects.Push(o, o.transform.position - p, 1.5f); }
                    Destroy(gos[i]); gos[i] = null;
                    break;
                }
            }
            yield return null;
        }
        foreach (GameObject g in gos) if (g != null) Destroy(g);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("珠", $"{orbs + (level >= 5 ? 1 : 0)}つ")); o.Add(("回る", Sec(seconds * Dur(lv)))); }
}
