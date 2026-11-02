using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （DragonSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class MarchOfGiantsSkill : DragSkillBase
{
    public override void CollectHighlights(List<Component> into) { foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, 12f)) into.Add(c); }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Summon;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 1.4f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override Color SkillColor => new Color(0.35f, 0.3f, 0.3f, 0.9f);
    public Sprite shadowSprite;
    public float speed = 2.2f;
    public float width = 2.2f;

    public override void ShowAimPreview(bool on)
    {
        if (!on || !CasterAlive) { base.ShowAimPreview(false); return; }
        Transform t = NearestOpponent();
        Vector2 d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up;
        AimPreview.ShowLane(CasterTransform, d, 10f, width);
    }
    public override void UpdateAimPreview(Vector2 screenDirection) { if (screenDirection.sqrMagnitude > 4f) AimPreview.SetDirection(screenDirection); }
    protected override bool AIWantsToCast() => NearestOpponent(10f) != null;

    protected override void OnActivate()
    {
        Vector2 dir = fireDirection.sqrMagnitude > 0.0001f ? fireDirection.normalized : Vector2.up;
        StartCoroutine(March(dir, CalculateDamage(LevelData) * (currentLevel >= 5 ? 1.4f : 1f)));
    }

    IEnumerator March(Vector2 dir, float damage)
    {
        GameObject go = new GameObject("GiantShadow");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = shadowSprite != null ? shadowSprite : SkillFx.Glow;
        sr.color = new Color(0.1f, 0.1f, 0.15f, 0.6f);
        RenderLayers.Set(sr, "Effect"); sr.sortingOrder = 50;
        float k = width * 1.4f / Mathf.Max(0.01f, sr.sprite.bounds.size.x);
        go.transform.localScale = new Vector3(k * (dir.x < 0f ? -1f : 1f), k, 1f);
        Vector3 start = CasterPosition - (Vector3)(dir * 4f);
        go.transform.position = start;
        HashSet<Component> hit = new HashSet<Component>();
        float traveled = 0f;
        while (traveled < 18f)
        {
            float step = speed * Time.deltaTime;
            traveled += step;
            go.transform.position += (Vector3)(dir * step);
            if (Time.frameCount % 8 == 0) CameraShake.Shake(0.03f, 0.1f);
            foreach (Component c in SkillEffects.OpponentsIn(caster, go.transform.position, width))
            {
                if (hit.Contains(c)) continue;
                hit.Add(c);
                SkillEffects.Damage(c, damage);
                SkillEffects.Push(c, c.transform.position - go.transform.position, 2.5f);
                SkillFx.Burst(c.transform.position, 0.3f, 1.6f, SkillColor, 0.3f);
            }
            yield return null;
        }
        Destroy(go);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("通った敵へ", $"{CalculateDamage(lv) * (level >= 5 ? 1.4f : 1f):0}")); }
}
