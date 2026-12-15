using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-15 咲き種の魔導書の構え（樹の巫女・奪った自分）：開いたページの上で、光る種が芽吹く
//   種が光って現れる → 茎が伸び、葉が 2 枚ひらく → 先に薔薇色のつぼみ → 放つ瞬間に弾けて消える（Pop）
//   本（follow）について回る。コードで描く（茎は細い四角、葉は野うさぎの脱兎の葉の絵）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SeedSproutFx : MonoBehaviour
{
    static readonly Color SeedColor = new Color(0.75f, 1f, 0.6f, 1f);
    static readonly Color BudColor = new Color(1f, 0.55f, 0.7f, 1f);
    Transform follow;
    float t, life, size;
    SpriteRenderer seed, stem, leafL, leafR, bud;
    bool popped;

    public static SeedSproutFx Spawn(Transform follow, float duration, bool enemy)
    {
        if (follow == null) return null;
        GameObject o = new GameObject("SeedSprout");
        SeedSproutFx f = o.AddComponent<SeedSproutFx>();
        f.follow = follow; f.life = Mathf.Max(0.2f, duration); f.size = enemy ? 1.15f : 1f;
        f.seed = SkillFx.Make("SproutSeed", SkillFx.Glow, follow.position, 0.05f, SkillFx.A(SeedColor, 0f), "Effect", 12);
        f.stem = SkillFx.Make("SproutStem", SkillFx.Square, follow.position, 1f, new Color(0.45f, 0.8f, 0.4f, 0f), "Effect", 11);
        f.leafL = SkillFx.Make("SproutLeaf", HareDodgeSkill.LeafSprite, follow.position, 1f, new Color(1f, 1f, 1f, 0f), "Effect", 12);
        f.leafR = SkillFx.Make("SproutLeaf", HareDodgeSkill.LeafSprite, follow.position, 1f, new Color(1f, 1f, 1f, 0f), "Effect", 12);
        f.bud = SkillFx.Make("SproutBud", SkillFx.Glow, follow.position, 0.05f, SkillFx.A(BudColor, 0f), "Effect", 13);
        foreach (SpriteRenderer sr in new[] { f.seed, f.stem, f.leafL, f.leafR, f.bud }) sr.transform.SetParent(o.transform, true);
        SkillParticles.Gather(follow.position + Vector3.up * 0.2f, SeedColor, 0.5f, duration * 0.6f, follow);
        return f;
    }

    static float K(float a, float b, float x) => Mathf.Clamp01((x - a) / (b - a));
    static float Ease(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }

    // 放つ瞬間：つぼみが弾ける
    public void Pop()
    {
        if (popped) return;
        popped = true;
        Vector3 at = bud != null ? bud.transform.position : transform.position;
        SkillFx.Burst(at, 0.45f, 0.1f, SkillFx.A(Color.white, 0.9f), 0.15f, SkillFx.Glow, "Effect", 14);
        SkillParticles.Burst(at, BudColor, 6, 1.6f, 0.25f, 0.05f);
        Destroy(gameObject);
    }

    void Update()
    {
        if (follow == null) { Destroy(gameObject); return; }
        t += Time.deltaTime;
        float k = t / life;
        float s = size;
        Vector3 root = follow.position + Vector3.up * 0.16f * s;   // 開いたページの上
        transform.position = root;
        // 種：光って現れ、少し脈打つ
        float sk = Ease(K(0f, 0.25f, k));
        seed.transform.position = root;
        SkillFx.SetDiameter(seed, (0.06f + 0.1f * sk + 0.02f * Mathf.Sin(t * 20f)) * s);
        seed.color = SkillFx.A(SeedColor, 0.95f * sk);
        // 茎が伸びる
        float gk = Ease(K(0.25f, 0.7f, k));
        float h = 0.2f * gk * s;
        Vector2 n = stem.sprite.bounds.size;
        stem.transform.localScale = new Vector3((1f / 16f) * s / n.x, Mathf.Max(0.001f, h) / n.y, 1f);
        stem.transform.position = root + Vector3.up * h * 0.5f + Vector3.right * Mathf.Sin(t * 6f) * 0.01f * gk;
        stem.color = new Color(0.45f, 0.8f, 0.4f, gk);
        // 葉が 2 枚ひらく
        float lk = Ease(K(0.45f, 0.8f, k));
        Vector3 node = root + Vector3.up * h * 0.6f;
        leafL.transform.position = node + Vector3.left * 0.05f * lk * s;
        leafR.transform.position = node + Vector3.right * 0.05f * lk * s;
        leafL.transform.localScale = Vector3.one * lk * s; leafR.transform.localScale = new Vector3(-lk * s, lk * s, 1f);
        leafL.transform.rotation = Quaternion.Euler(0f, 0f, 35f * lk + Mathf.Sin(t * 7f) * 6f);
        leafR.transform.rotation = Quaternion.Euler(0f, 0f, -35f * lk - Mathf.Sin(t * 7f) * 6f);
        leafL.color = leafR.color = new Color(1f, 1f, 1f, lk);
        // 先に薔薇色のつぼみ
        float bk = Ease(K(0.65f, 0.95f, k));
        bud.transform.position = root + Vector3.up * h;
        SkillFx.SetDiameter(bud, (0.05f + 0.12f * bk) * s);
        bud.color = SkillFx.A(BudColor, 0.95f * bk);
        if (t > life + 0.25f) Destroy(gameObject);   // 放たれなかった時（取りやめ）
    }
}
