using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スキルを選んでいる間（ドラッグで狙っている間も）、効き目が届く相手を白く点滅させる（2026-10-31）
//   何が届くかはスキルが決める（SkillBase.CollectHighlights）。矢雨＝扇に入る敵、幻猪＝帯に入る敵、
//   焼き入れ＝自分の武器、星読みの火＝印が落ちる敵、ヒール＝自分 など
//   ・敵：攻撃を受けた時と同じ白い光（EnemyVisualController.SetHighlight）
//   ・武器・自分・そのほか：その絵を白く塗った写しを、すぐ上の順番に重ねる（2026-10-31 実機：光の丸を重ねる形は、
//     スライム・武器の層（Player）の下に隠れて見えなかった）
//   SkillSelectionController が毎フレーム Tick を呼ぶ（選んでいなければ null で消す）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class SkillTargetHighlight
{
    static readonly List<Component> now = new List<Component>();
    // 相手ごとの白い写し（相手の絵1枚ごとに1枚）
    static readonly Dictionary<Component, List<(SpriteRenderer src, SpriteRenderer copy)>> glows =
        new Dictionary<Component, List<(SpriteRenderer, SpriteRenderer)>>();
    static Material whiteMat;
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
            Remove(c);
            glows.Remove(c);
        }
    }

    static void Remove(Component c)
    {
        if (!glows.TryGetValue(c, out var list)) return;
        foreach (var p in list) if (p.copy != null) Object.Destroy(p.copy.gameObject);
    }

    public static void Clear()
    {
        now.Clear();
        foreach (Component c in new List<Component>(glows.Keys)) Remove(c);
        glows.Clear();
    }

    // 白く塗る材質（敵の白い光と同じシェーダー。無ければ文字用のシェーダーで形だけ白く）
    static Material WhiteMat
    {
        get
        {
            if (whiteMat != null) return whiteMat;
            Shader sh = Shader.Find("Custom/SpriteColorAdjust");
            if (sh != null) { whiteMat = new Material(sh); if (whiteMat.HasProperty("_Flash")) whiteMat.SetFloat("_Flash", 1f); }
            else
            {
                sh = Shader.Find("GUI/Text Shader");
                whiteMat = sh != null ? new Material(sh) : null;
            }
            return whiteMat;
        }
    }

    static void Glow(Component c, float pulse)
    {
        if (!glows.TryGetValue(c, out var list))
        {
            list = new List<(SpriteRenderer, SpriteRenderer)>();
            foreach (SpriteRenderer src in c.GetComponentsInChildren<SpriteRenderer>())
            {
                if (src == null || src.sprite == null || !src.enabled) continue;
                if (src.name == "TargetWhite") continue;
                string layer = RenderLayers.GetName(src);
                if (layer == "Shadow" || layer == "Ground" || layer == "Background") continue;   // 足元の光・影は塗らない
                GameObject g = new GameObject("TargetWhite");
                g.transform.SetParent(src.transform, false);
                SpriteRenderer copy = g.AddComponent<SpriteRenderer>();
                if (WhiteMat != null) copy.sharedMaterial = WhiteMat;
                RenderLayers.Set(copy, RenderLayers.Get(src));
                copy.sortingOrder = src.sortingOrder + 1;
                list.Add((src, copy));
            }
            glows[c] = list;
        }
        foreach (var p in list)
        {
            if (p.src == null || p.copy == null) continue;
            p.copy.sprite = p.src.sprite;
            p.copy.flipX = p.src.flipX;
            p.copy.flipY = p.src.flipY;
            p.copy.enabled = p.src.enabled && p.src.gameObject.activeInHierarchy;
            p.copy.color = new Color(1f, 1f, 1f, Mathf.Clamp01(0.2f + 0.8f * pulse) * p.src.color.a);
        }
    }
}
