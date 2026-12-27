using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-27 自機の弾の、軌道の分かる尾（開発者「球の軌道がわかるようなもの」）。CodeShot が付ける
//   ・細く明るい芯と、まわりの淡い光。斬撃の光（SwingSlashFx）と同じ、足し算の青白い光（葉の球だけ若葉の色）
//   ・回って飛ぶ手斧・葉の球は、その形の残像も点々と残す
//   弾の子にしない：当たって弾が消えた後も、尾だけが少し残って消える（どこから飛んで来たかが分かる）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[DefaultExecutionOrder(110)]
public class ShotTail : MonoBehaviour
{
    const int Ghosts = 7; const float GhostGap = 0.42f, GhostLife = 0.24f;
    CodeShot shot; SpriteRenderer body; TrailRenderer core, glow; Color tint; bool spins, over; float keep, gone; Vector3 lastGhost;
    readonly SpriteRenderer[] ghosts = new SpriteRenderer[Ghosts]; readonly float[] left = new float[Ghosts]; int next;

    public static void Begin(CodeShot shot, SpriteRenderer body, CodeShot.Kind kind, bool great)
    {
        GameObject o = new GameObject("ShotTail"); o.transform.position = shot.transform.position; ShotTail t = o.AddComponent<ShotTail>(); t.shot = shot; t.body = body; t.lastGhost = o.transform.position;
        t.spins = kind == CodeShot.Kind.Axe || kind == CodeShot.Kind.Leaf; t.tint = kind == CodeShot.Kind.Leaf ? new Color(0.72f, 0.95f, 0.42f) : great ? new Color(0.55f, 0.98f, 0.88f) : SwingSlashFx.Light;
        float w = kind == CodeShot.Kind.Arrow ? 0.1f : kind == CodeShot.Kind.Spear ? (great ? 0.34f : 0.2f) : kind == CodeShot.Kind.Harpoon ? 0.17f : 0.24f; t.keep = kind == CodeShot.Kind.Arrow ? 0.3f : great ? 0.36f : 0.28f;
        t.glow = t.Line("Glow", w, 0.3f, -2); t.core = t.Line("Core", w * 0.34f, 0.75f, -1);
    }
    TrailRenderer Line(string n, float width, float alpha, int order)
    {
        GameObject o = new GameObject(n); o.transform.SetParent(transform, false); TrailRenderer r = o.AddComponent<TrailRenderer>(); r.time = keep; r.minVertexDistance = 0.04f; r.sharedMaterial = SwingSlashFx.GrainMaterial;
        r.widthCurve = new AnimationCurve(new Keyframe(0f, width), new Keyframe(1f, width * 0.12f)); Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(tint, 0f), new GradientColorKey(tint, 1f) }, new[] { new GradientAlphaKey(alpha, 0f), new GradientAlphaKey(alpha * 0.55f, 0.45f), new GradientAlphaKey(0f, 1f) }); r.colorGradient = g;
        r.sortingLayerID = body.sortingLayerID; r.sortingOrder = body.sortingOrder + order; return r;
    }

    void LateUpdate()
    {
        for (int i = 0; i < Ghosts; i++) { if (left[i] <= 0f || ghosts[i] == null) continue; left[i] -= Time.deltaTime / GhostLife; ghosts[i].color = SkillFx.A(tint, 0.3f * Mathf.Max(0f, left[i])); }
        if (!over && (shot == null || shot.Fallen)) { over = true; core.emitting = glow.emitting = false; }   // 当たった・弾かれた：尾はそこで止まり、消えていく
        if (over) { gone += Time.deltaTime; if (gone > keep + 0.1f) Destroy(gameObject); return; }
        transform.position = shot.Spot; if (!spins || Vector2.Distance(lastGhost, transform.position) < GhostGap) return;
        lastGhost = transform.position; SpriteRenderer g = ghosts[next]; if (g == null) { g = ghosts[next] = new GameObject("Ghost").AddComponent<SpriteRenderer>(); g.transform.SetParent(transform.parent, false); g.sharedMaterial = SwingSlashFx.LightMaterial; g.sortingLayerID = body.sortingLayerID; g.sortingOrder = body.sortingOrder - 1; }
        g.sprite = body.sprite; g.transform.position = transform.position; left[next] = 1f; g.color = SkillFx.A(tint, 0.3f); next = (next + 1) % Ghosts;
    }
    void OnDestroy() { foreach (SpriteRenderer g in ghosts) if (g != null) Destroy(g.gameObject); }
}
