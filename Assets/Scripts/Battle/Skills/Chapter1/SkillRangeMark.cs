using UnityEngine;

// ★ 2026-11-14 地面に出す「届く範囲」の円（docs/CHAPTER1_SKILL_REDESIGN.md §1-10）
//   2026-12-09 ドットの輪に作り直し（docs/SKILL_FX_PLAN.md）。2 つの出し方：
//   範囲（Spawn）：段のふちの輪＋まばらな中身。光の粒が 3 つ縁を回る。時間が来るか Close で閉じる
//   予告（SpawnWarn）：外の輪（スキルの色を橙へ寄せた色）で範囲、中身（スキルの色）が真ん中から windup 秒で満ちる。
//                     点滅はだんだん速く、満ちた瞬間に白く光る。Close で閉じる（来なければ満ちてから 0.6 秒で閉じる）
//   どちらも 1.25 倍の大きさから白く光って縮みながら現れる
public class SkillRangeMark : MonoBehaviour
{
    SpriteRenderer edge, fill;
    SpriteRenderer[] sparks;
    Transform follow;
    Color color, edgeColor;
    float radius, duration, t, closeAt = -1f, phase;
    bool warn, flashed;
    float flashAt = -1f;

    const float Open = 0.18f, CloseTime = 0.22f;

    public static SkillRangeMark Spawn(Vector3 pos, float radius, Color color, float duration, Transform follow)
        => Build(pos, radius, color, duration, follow, false);

    public static SkillRangeMark SpawnWarn(Vector3 pos, float radius, Color color, float windup, Transform follow)
        => Build(pos, radius, color, Mathf.Max(0.1f, windup), follow, true);

    static SkillRangeMark Build(Vector3 pos, float radius, Color color, float duration, Transform follow, bool warn)
    {
        GameObject g = new GameObject(warn ? "SkillWarnMark_Auto" : "SkillRangeMark_Auto");
        g.transform.position = new Vector3(pos.x, pos.y, 0f);
        SkillRangeMark m = g.AddComponent<SkillRangeMark>();
        m.follow = follow; m.color = color; m.radius = radius; m.duration = duration; m.warn = warn;
        m.edgeColor = warn ? SkillFx.WarnColor(color) : color;
        m.fill = SkillFx.Make("Fill", SkillFx.DiskRing, pos, warn ? 0.1f : radius * 2f, SkillFx.A(color, 0f), "Shadow", 1, g.transform);
        m.edge = SkillFx.Make("Edge", SkillFx.Ring, pos, radius * 2f / PixelRing.LineAt, SkillFx.A(color, 0f), "Shadow", 2, g.transform);
        if (!warn)
        {
            m.sparks = new SpriteRenderer[3];
            for (int i = 0; i < 3; i++)
            {
                m.sparks[i] = SkillFx.Make("Spark", PixelRing.Dot, pos, 5f / PixelRing.PixelsPerUnit, SkillFx.A(Color.white, 0f), "Shadow", 3, g.transform);
                m.sparks[i].transform.localScale = Vector3.one;
            }
        }
        return m;
    }

    public void Close() { if (closeAt < 0f) closeAt = t; }
    public void Extend(float seconds) { duration += Mathf.Max(0f, seconds); }

    void Update()
    {
        float dt = Time.deltaTime;
        t += dt;
        if (follow != null) transform.position = follow.position;
        float auto = warn ? duration + 0.6f : duration;
        if (closeAt < 0f && t >= auto) closeAt = t;

        float open = Mathf.Clamp01(t / Open);
        float fade = closeAt >= 0f ? 1f - Mathf.Clamp01((t - closeAt) / CloseTime) : 1f;
        float snap = 1f + 0.25f * (1f - open) * (1f - open);                 // 1.25 倍から縮んで止まる
        float white = 1f - Mathf.Clamp01(t / 0.22f);                            // 現れた時の白
        float closeGrow = closeAt >= 0f ? 1f + 0.08f * Mathf.Clamp01((t - closeAt) / CloseTime) : 1f;
        float d = radius * 2f * snap * closeGrow;

        if (!warn)
        {
            float pulse = 0.85f + 0.15f * Mathf.Sin(t * 6f);
            SkillFx.SetDiameter(edge, d / PixelRing.LineAt);
            SkillFx.SetDiameter(fill, d);
            edge.color = SkillFx.A(Color.Lerp(edgeColor, Color.white, white), 0.95f * open * fade * pulse);
            fill.color = SkillFx.A(color, 0.3f * open * fade);
            for (int i = 0; i < sparks.Length; i++)
            {
                float a = (t * 70f + i * 120f) * Mathf.Deg2Rad;
                Vector3 p = transform.position + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * d * 0.5f;
                p.x = Mathf.Round(p.x * PixelRing.PixelsPerUnit) / PixelRing.PixelsPerUnit;   // ドットの升目に合わせる
                p.y = Mathf.Round(p.y * PixelRing.PixelsPerUnit) / PixelRing.PixelsPerUnit;
                sparks[i].transform.position = p;
                sparks[i].color = SkillFx.A(Color.Lerp(color, Color.white, 0.65f), open * fade);
            }
        }
        else
        {
            float k = Mathf.Clamp01(t / duration);
            float grow = k;   // 満ち方は時間どおり（いつ来るかが読めるように）
            if (!flashed && k >= 1f && closeAt < 0f)
            {
                flashed = true; flashAt = t;
                SkillFx.Burst(transform.position, d / PixelRing.LineAt, d / PixelRing.LineAt * 1.18f, SkillFx.A(Color.white, 0.9f), 0.25f, null, "Shadow", 4);
            }
            float flash = flashAt >= 0f ? 1f - Mathf.Clamp01((t - flashAt) / 0.18f) : 0f;
            phase += dt * Mathf.Lerp(5f, 20f, k);                               // 点滅はだんだん速く
            float blink = 0.72f + 0.28f * Mathf.Sin(phase);
            SkillFx.SetDiameter(edge, d / PixelRing.LineAt);
            SkillFx.SetDiameter(fill, Mathf.Max(0.12f, d * grow));
            edge.color = SkillFx.A(Color.Lerp(edgeColor, Color.white, Mathf.Max(white, flash)), open * fade * (flashed ? 1f : blink));
            fill.color = SkillFx.A(Color.Lerp(color, Color.white, flash), (0.42f + 0.45f * flash) * open * fade);
        }
        if (closeAt >= 0f && t >= closeAt + CloseTime) Destroy(gameObject);
    }
}
