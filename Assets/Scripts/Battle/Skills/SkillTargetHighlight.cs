using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スキルを選んでいる間（ドラッグで狙っている間も）、効き目が届く相手を白く点滅させる（2026-10-31）
//   何が届くかはスキルが決める（SkillBase.CollectHighlights）。矢雨＝扇に入る敵、幻猪＝帯に入る敵、
//   焼き入れ＝自分の武器、星読みの火＝印が落ちる敵、ヒール＝自分 など
//   ・敵：攻撃を受けた時と同じ白い光（EnemyVisualController.SetHighlight）
//   ・武器・自分・そのほか：白い光の絵を重ねる
//   SkillSelectionController が毎フレーム Tick を呼ぶ（選んでいなければ null で消す）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class SkillTargetHighlight
{
    static readonly List<Component> now = new List<Component>();
    static readonly Dictionary<Component, SpriteRenderer> glows = new Dictionary<Component, SpriteRenderer>();
    static readonly List<Component> stale = new List<Component>();
    static float nextCollect;

    // 点滅の強さ（0〜1）。ゆっくりとした脈
    static float Pulse => 0.35f + 0.3f * Mathf.Sin(Time.unscaledTime * 8f);

    public static void Tick(SkillBase skill)
    {
        if (skill == null) { Clear(); return; }
        // 集め直すのは少しおきに（敵を探すのは毎フレームでなくてよい）
        if (Time.unscaledTime >= nextCollect)
        {
            nextCollect = Time.unscaledTime + 0.08f;
            now.Clear();
            try { skill.CollectHighlights(now); }
            catch (System.Exception e) { Debug.LogWarning("光らせる相手を集められなかった：" + e.Message); now.Clear(); }
        }

        float pulse = Pulse;
        foreach (Component c in now)
        {
            if (c == null) continue;
            EnemyVisualController v = c is EnemyController ? c.GetComponent<EnemyVisualController>() : null;
            if (v != null) { v.SetHighlight(pulse); continue; }
            Glow(c, pulse);
        }

        // もう届かない相手の光を消す
        stale.Clear();
        foreach (var kv in glows)
            if (kv.Key == null || !now.Contains(kv.Key)) stale.Add(kv.Key);
        foreach (Component c in stale)
        {
            if (glows.TryGetValue(c, out SpriteRenderer sr) && sr != null) Object.Destroy(sr.gameObject);
            glows.Remove(c);
        }
    }

    public static void Clear()
    {
        now.Clear();
        foreach (var kv in glows) if (kv.Value != null) Object.Destroy(kv.Value.gameObject);
        glows.Clear();
    }

    static void Glow(Component c, float pulse)
    {
        if (!glows.TryGetValue(c, out SpriteRenderer sr) || sr == null)
        {
            sr = SkillFx.Make("TargetGlow", SkillFx.Glow, c.transform.position, 1f, Color.white, "Effect", 40);
            glows[c] = sr;
        }
        sr.transform.position = c.transform.position;
        SkillFx.SetDiameter(sr, SizeOf(c) * (1.5f + 0.15f * pulse));
        sr.color = new Color(1f, 1f, 1f, 0.25f + 0.6f * pulse);
    }

    // 見た目の大きさ（武器・自分のスプライトから）
    static float SizeOf(Component c)
    {
        SpriteRenderer r = c.GetComponentInChildren<SpriteRenderer>();
        if (r != null && r.sprite != null)
        {
            Vector3 s = r.bounds.size;
            return Mathf.Clamp(Mathf.Max(s.x, s.y), 0.5f, 2.2f);
        }
        return 1f;
    }
}
