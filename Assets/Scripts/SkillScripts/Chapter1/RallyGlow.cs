using UnityEngine;

// ★ 強化中の印：足元でゆっくり明滅する光（号令・荒熊の怒り）
public class RallyGlow : MonoBehaviour
{
    SpriteRenderer sr;
    float until;
    Color color;

    public static void Attach(Transform target, float duration, Color color, float diameter = 1.4f)
    {
        if (target == null) return;
        SpriteRenderer sr = SkillFx.Make("SkillGlow_Auto", SkillFx.Glow, target.position, diameter,
            SkillFx.A(color, 0.5f), "Shadow", 3, target);
        RallyGlow g = sr.gameObject.AddComponent<RallyGlow>();
        g.sr = sr; g.until = Time.time + duration; g.color = color;
    }

    void Update()
    {
        if (sr == null) return;
        float left = until - Time.time;
        float a = 0.35f + 0.2f * Mathf.Sin(Time.time * 6f);
        sr.color = SkillFx.A(color, a * Mathf.Clamp01(left / 0.3f));
        if (left <= 0f) Destroy(gameObject);
    }
}
