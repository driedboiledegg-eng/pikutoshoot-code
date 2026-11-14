using UnityEngine;

// ★ 2026-11-14 地面に出す「届く範囲」の円（docs/CHAPTER1_SKILL_REDESIGN.md §1-10）
//   敵（村長・聖職者・魔物使い）が仲間を強くする・守る構えの間に出す。縁の輪＋薄い中身が脈打ち、時間が来るか Close で閉じる
public class SkillRangeMark : MonoBehaviour
{
    SpriteRenderer edge, fill;
    Transform follow;
    Color color;
    float radius, duration, t, closeAt = -1f;

    public static SkillRangeMark Spawn(Vector3 pos, float radius, Color color, float duration, Transform follow)
    {
        GameObject g = new GameObject("SkillRangeMark_Auto");
        g.transform.position = new Vector3(pos.x, pos.y, 0f);
        SkillRangeMark m = g.AddComponent<SkillRangeMark>();
        m.follow = follow; m.color = color; m.radius = radius; m.duration = duration;
        m.fill = SkillFx.Make("Fill", SkillFx.Glow, pos, radius * 2f, SkillFx.A(color, 0f), "Shadow", 1, g.transform);
        m.edge = SkillFx.Make("Edge", SkillFx.Ring, pos, radius * 2f, SkillFx.A(color, 0f), "Shadow", 2, g.transform);
        return m;
    }

    public void Close() { if (closeAt < 0f) closeAt = t; }
    public void Extend(float seconds) { duration += Mathf.Max(0f, seconds); }

    void Update()
    {
        t += Time.deltaTime;
        if (follow != null) transform.position = follow.position;
        if (closeAt < 0f && t >= duration) closeAt = t;
        float open = Mathf.Clamp01(t / 0.25f);
        float fade = closeAt >= 0f ? 1f - Mathf.Clamp01((t - closeAt) / 0.25f) : 1f;
        float pulse = 0.8f + 0.2f * Mathf.Sin(t * 7f);
        float grow = 1f + 2.70158f * Mathf.Pow(open - 1f, 3f) + 1.70158f * Mathf.Pow(open - 1f, 2f);
        SkillFx.SetDiameter(edge, radius * 2f * grow);
        SkillFx.SetDiameter(fill, radius * 2f * grow);
        edge.color = SkillFx.A(color, 0.9f * open * fade * pulse);
        fill.color = SkillFx.A(color, 0.22f * open * fade);
        if (closeAt >= 0f && t >= closeAt + 0.25f) Destroy(gameObject);
    }
}
