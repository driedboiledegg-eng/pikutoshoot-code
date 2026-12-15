using UnityEngine;

// ★ 2026-12-15 狙いの光の線（星穿ちの長弓の予告）：弓から狙いの方へ細い光の線がすっと伸び、薄れて消える
public class AimLineFx : MonoBehaviour
{
    SpriteRenderer line, head;
    Vector3 from; Vector2 dir;
    float length, life, age;
    Color color;

    public static AimLineFx Spawn(Vector3 from, Vector2 dir, float length, Color color, float life)
    {
        if (dir.sqrMagnitude < 0.0001f) return null;
        GameObject g = new GameObject("AimLine");
        AimLineFx f = g.AddComponent<AimLineFx>();
        f.from = from; f.dir = dir.normalized; f.length = length; f.color = color; f.life = life;
        f.line = SkillFx.Make("AimLineBody", SkillFx.Square, from, 1f, color, "Effect", 8, g.transform);
        f.head = SkillFx.Make("AimLineHead", SkillFx.Glow, from, 0.18f, SkillFx.A(Color.white, 0.9f), "Effect", 9, g.transform);
        f.line.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(f.dir.y, f.dir.x) * Mathf.Rad2Deg);
        f.Apply(0f);
        return f;
    }

    void Update()
    {
        age += Time.deltaTime;
        float k = age / life;
        if (k >= 1f) { Destroy(gameObject); return; }
        Apply(k);
    }

    void Apply(float k)
    {
        float reach = Mathf.Clamp01(k / 0.3f);
        reach = 1f - (1f - reach) * (1f - reach);   // すっと伸びる
        float fade = k < 0.5f ? 1f : 1f - (k - 0.5f) / 0.5f;
        float len = length * reach;
        Vector3 mid = from + (Vector3)(dir * len * 0.5f);
        if (line != null && line.sprite != null)
        {
            Vector2 n = line.sprite.bounds.size;
            line.transform.position = mid;
            line.transform.localScale = new Vector3(Mathf.Max(0.001f, len) / n.x, 0.035f / n.y, 1f);
            line.color = SkillFx.A(color, color.a * fade);
        }
        if (head != null)
        {
            head.transform.position = from + (Vector3)(dir * len);
            head.color = SkillFx.A(Color.white, 0.9f * fade * (1f - reach * 0.6f));
        }
    }
}
