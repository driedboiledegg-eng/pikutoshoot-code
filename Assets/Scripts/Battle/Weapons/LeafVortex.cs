using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-15 葉の渦（森の魔導書の曲射。docs/WEAPON_ENEMY_TYPES_PLAN.md §5）
//   光の葉の玉が落ちた所で、葉が渦を巻いて hits 回、半径の中の敵みんなに当たる（固まる群れに強い）。
//   当たりは落ちた弾（WeaponProjectile）のふつうの当たりの処理を使う（刻印などがそのまま効く）。
//   弾は渦の間は隠して残し、終わったら消す。葉の絵はコードで描く
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class LeafVortex : MonoBehaviour
{
    const float Duration = 1.2f, FadeTime = 0.25f, LeafCount = 12;
    static readonly Color Green = new Color(0.45f, 0.95f, 0.5f, 1f);

    WeaponProjectile wp;
    float radius, t, tickEvery, nextTick;
    int hitsLeft;
    SpriteRenderer[] leaves;
    float[] phase;

    public static void Begin(WeaponProjectile wp, Vector3 pos, float radius, int hits)
    {
        if (wp == null) return;
        GameObject g = wp.gameObject;
        foreach (SpriteRenderer r in g.GetComponentsInChildren<SpriteRenderer>()) r.enabled = false;
        foreach (TrailRenderer tr in g.GetComponentsInChildren<TrailRenderer>()) tr.emitting = false;
        foreach (ParticleSystem p in g.GetComponentsInChildren<ParticleSystem>()) p.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        g.transform.position = new Vector3(pos.x, pos.y, 0f);
        g.transform.rotation = Quaternion.identity;
        LeafVortex v = g.AddComponent<LeafVortex>();
        v.wp = wp; v.radius = radius; v.hitsLeft = Mathf.Max(1, hits);
        v.tickEvery = (Duration - 0.15f) / v.hitsLeft;
        v.nextTick = 0.15f;
        v.Build(pos);
    }

    void Build(Vector3 pos)
    {
        SkillFx.GroundRing(pos, radius, new Color(Green.r, Green.g, Green.b, 0.45f), Duration);
        int n = (int)LeafCount;
        leaves = new SpriteRenderer[n];
        phase = new float[n];
        for (int i = 0; i < n; i++)
        {
            GameObject l = new GameObject("Leaf");
            l.transform.SetParent(transform, false);
            SpriteRenderer sr = l.AddComponent<SpriteRenderer>();
            sr.sprite = Leaf;
            RenderLayers.Set(sr, "Effect");
            sr.sortingOrder = 8;
            sr.color = Color.Lerp(Green, new Color(0.85f, 1f, 0.6f, 1f), (i % 3) / 2f);
            leaves[i] = sr;
            phase[i] = i * Mathf.PI * 2f / n + Random.Range(-0.2f, 0.2f);
        }
        SkillParticles.Burst(pos, Green, 10, 2.2f, 0.4f, 0.08f);
    }

    void Update()
    {
        if (wp == null) { Destroy(gameObject); return; }
        t += Time.deltaTime;
        // 葉：外から内へ巻き込みながら回る。最後は外へ散って消える
        float k = Mathf.Clamp01(t / Duration);
        float fade = t > Duration ? 1f - Mathf.Clamp01((t - Duration) / FadeTime) : Mathf.Clamp01(t / 0.12f);
        for (int i = 0; i < leaves.Length; i++)
        {
            if (leaves[i] == null) continue;
            float layer = (i % 3) / 3f;   // 3 重の輪
            float r = radius * Mathf.Lerp(1.05f, 0.35f + 0.3f * layer, Mathf.Sin(k * Mathf.PI * 0.5f));
            if (t > Duration) r = radius * (0.5f + (t - Duration) / FadeTime);
            float a = phase[i] + t * (9f + 3f * layer);
            Vector3 p = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.75f + 0.15f * layer, 0f);   // 少し平たく（地面の渦）
            leaves[i].transform.localPosition = p;
            leaves[i].transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f);
            Color c = leaves[i].color; c.a = fade; leaves[i].color = c;
        }
        // 当たり
        if (hitsLeft > 0 && t >= nextTick)
        {
            hitsLeft--;
            nextTick += tickEvery;
            wp.ResetHits();
            foreach (Collider2D c in Physics2D.OverlapCircleAll(transform.position, radius))
            {
                if (wp == null) break;
                if (c != null && (c.CompareTag("Enemy") || c.CompareTag("EnemyUnit"))) wp.HitCollider(c);
            }
            SkillParticles.Burst(transform.position, Green, 6, 2.6f, 0.3f, 0.07f);
        }
        if (t > Duration + FadeTime) Destroy(gameObject);
    }

    // 葉の絵（コードで描く。5×8 の点）
    static Sprite leaf;
    static Sprite Leaf
    {
        get
        {
            if (leaf != null) return leaf;
            string[] rows = { "..x..", ".xox.", ".xox.", "xxoxx", "xxoxx", ".xox.", "..x..", "..o.." };
            int w = 5, h = rows.Length;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    char ch = rows[h - 1 - y][x];
                    tex.SetPixel(x, y, ch == 'x' ? Color.white : ch == 'o' ? new Color(0.75f, 0.85f, 0.75f, 1f) : Color.clear);
                }
            tex.Apply();
            leaf = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
            return leaf;
        }
    }
}
