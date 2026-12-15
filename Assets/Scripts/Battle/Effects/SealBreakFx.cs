using System.Collections.Generic;
using UnityEngine;

// ★ 2026-12-14 封印が破れる（半魔の目覚め。開発者 案 b。docs/SKILL_FX_PLAN.md「半魔の目覚め」）
//   ① 足元に白金の祈りの封印（MagicCircleFx の Holy）が描かれる
//   ② Crack：鼓動のたびに、内から外へ紫の光のひびが走る（先が白く光る・下に紫の光）。封印が揺れて明滅する
//   ③ Shatter：封印が砕ける。白い閃き、封印のかけらが外へ飛んで落ちる、ひびが白く光って消える
//   Hold：砕けずに持ちこたえた（敵のためを止めた時）。ひびが白い光でふさがり、封印が静かに閉じる
public class SealBreakFx : MonoBehaviour
{
    class Crack
    {
        public Vector2[] pts;
        public float born;
        public readonly List<SpriteRenderer> core = new List<SpriteRenderer>(), glow = new List<SpriteRenderer>();
    }
    class Shard
    {
        public SpriteRenderer sr;
        public Vector3 v;
        public float spin, life, age;
    }

    MagicCircleFx seal;
    Transform follow;
    float d, t, endAt = -1f, healAt = -1f;
    Color sealColor, crackColor;
    readonly List<Crack> cracks = new List<Crack>();
    readonly List<Shard> shards = new List<Shard>();
    string layer; int order;
    public static readonly Color SealGold = new Color(1f, 0.93f, 0.7f, 0.95f);

    public static SealBreakFx Spawn(Transform follow, float diameter, Color crackColor, float sealBuild, string layer = "Shadow", int order = 2)
    {
        GameObject g = new GameObject("SealBreak");
        g.transform.position = follow != null ? follow.position : Vector3.zero;
        SealBreakFx fx = g.AddComponent<SealBreakFx>();
        fx.follow = follow; fx.d = diameter; fx.crackColor = crackColor; fx.sealColor = SealGold;
        fx.layer = layer; fx.order = order;
        fx.seal = MagicCircleFx.Spawn(g.transform.position, diameter, SealGold, MagicCircleTextures.Style.Holy, 999f, follow, layer, order, sealBuild, 0f, sealBuild);
        return fx;
    }

    // ひびを n 本足す（len：内から外への長さの割合 0〜1）
    public void AddCracks(int n, float len)
    {
        if (endAt >= 0f) return;
        for (int i = 0; i < n; i++)
        {
            float a0 = Random.Range(0f, Mathf.PI * 2f);
            float r0 = d * 0.12f, r1 = d * 0.5f * Mathf.Clamp(len, 0.3f, 1.02f);   // 封印のふちまで届く
            int seg = 5;
            Vector2[] pts = new Vector2[seg + 1];
            float a = a0;
            for (int k = 0; k <= seg; k++)
            {
                float r = Mathf.Lerp(r0, r1, k / (float)seg);
                if (k > 0) a += Random.Range(-0.28f, 0.28f);
                pts[k] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            }
            Crack c = new Crack { pts = pts, born = t };
            for (int k = 0; k < seg; k++)
            {
                c.glow.Add(SkillFx.Make("CrackGlow", SkillFx.Glow, transform.position, 0.1f, SkillFx.A(crackColor, 0f), layer, order + 4, transform));
                c.core.Add(SkillFx.Make("Crack", SkillFx.Square, transform.position, 0.1f, Color.white, layer, order + 5, transform));
            }
            cracks.Add(c);
            // 割れ目から紫の光がもれる
            SkillParticles.Burst(transform.position + (Vector3)pts[seg], crackColor, 4, 1.2f, 0.45f, 0.08f, -0.5f);
        }
        if (seal != null) { seal.Wobble(); seal.Flash(); }
    }

    // 封印が弱まって明滅する（0〜1）
    float weak;
    public void Weaken(float w) { weak = Mathf.Clamp01(w); }

    public void Shatter()
    {
        if (endAt >= 0f) return;
        endAt = t;
        Vector3 c = transform.position;
        if (seal != null) { Destroy(seal.gameObject); seal = null; }
        SkillFx.Burst(c, d * 0.3f, d * 1.5f, new Color(1f, 1f, 1f, 0.95f), 0.25f, SkillFx.Glow, "Effect", 4);
        SkillFx.Burst(c, d * 0.9f, d * 1.35f, SkillFx.A(sealColor, 0.9f), 0.3f, SkillFx.Ring, layer, order + 3);
        // 封印のかけら：輪の上から外へ飛んで、回りながら落ちる
        int n = 22;
        for (int i = 0; i < n; i++)
        {
            float a = (i + Random.value * 0.7f) / n * Mathf.PI * 2f;
            float r = d * Random.Range(0.25f, 0.5f);
            Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            SpriteRenderer sr = SkillFx.Make("SealShard", SkillFx.Square, c + dir * r, 0.1f, Color.white, "Effect", 9);
            sr.transform.SetParent(null, true);
            float sz = Random.Range(0.06f, 0.16f);
            sr.transform.localScale = new Vector3(sz / sr.sprite.bounds.size.x, sz * Random.Range(0.35f, 0.7f) / sr.sprite.bounds.size.y, 1f);
            sr.transform.rotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f);
            shards.Add(new Shard { sr = sr, v = dir * Random.Range(2.2f, 4.5f) + Vector3.up * Random.Range(0.5f, 2f), spin = Random.Range(-720f, 720f), life = Random.Range(0.5f, 0.85f) });
        }
        SkillParticles.Burst(c, new Color(1f, 1f, 1f, 0.95f), 16, 4f, 0.3f, 0.08f);
        Sound.Play(Sound.Block, 0.7f, null, 0.08f);
        Sound.Play(Sound.BulletFall, 0.6f, null, 0.08f);
    }

    // 持ちこたえた：ひびが白い光でふさがり、封印が閉じる
    public void Hold()
    {
        if (endAt >= 0f) return;
        endAt = t; healAt = t;
        if (seal != null) { seal.Flash(); seal.Close(); seal = null; }
        SkillFx.Burst(transform.position, d * 0.6f, d * 1.1f, SkillFx.A(sealColor, 0.7f), 0.3f, SkillFx.Glow, layer, order + 3);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        t += dt;
        if (follow != null) transform.position = follow.position;
        bool broken = endAt >= 0f && healAt < 0f;
        float gone = endAt >= 0f ? Mathf.Clamp01((t - endAt) / (healAt >= 0f ? 0.35f : 0.18f)) : 0f;
        for (int ci = 0; ci < cracks.Count; ci++)
        {
            Crack c = cracks[ci];
            float grow = Mathf.Clamp01((t - c.born) / 0.14f);
            int seg = c.pts.Length - 1;
            float shown = grow * seg;
            for (int k = 0; k < seg; k++)
            {
                float sk = Mathf.Clamp01(shown - k);
                Vector2 a = c.pts[k], b = Vector2.Lerp(c.pts[k], c.pts[k + 1], sk);
                Vector2 m = (a + b) * 0.5f, dv = b - a;
                float len = dv.magnitude, ang = Mathf.Atan2(dv.y, dv.x) * Mathf.Rad2Deg;
                float w = Mathf.Lerp(0.07f, 0.035f, k / (float)seg);   // 細い光のひび
                SpriteRenderer core = c.core[k], gl = c.glow[k];
                core.transform.localPosition = m; core.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
                core.transform.localScale = new Vector3((len + w * 0.5f) / core.sprite.bounds.size.x, w / core.sprite.bounds.size.y, 1f);
                gl.transform.localPosition = m; gl.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
                gl.transform.localScale = new Vector3((len + 0.25f) / gl.sprite.bounds.size.x, 0.32f / gl.sprite.bounds.size.y, 1f);
                // 先（伸びている所）は白く、落ち着くと紫がかった白。鼓動の明滅
                bool tip = sk < 1f && sk > 0f;
                float hot = Mathf.Clamp01(1f - (t - c.born) / 0.35f);
                Color cc = Color.Lerp(Color.Lerp(crackColor, Color.white, 0.35f), Color.white, tip ? 1f : hot);
                float alpha = sk > 0f ? 1f - gone : 0f;
                if (healAt >= 0f) cc = Color.Lerp(cc, sealColor, gone);
                if (broken) cc = Color.white;
                core.color = SkillFx.A(cc, alpha);
                gl.color = SkillFx.A(crackColor, (0.7f + 0.25f * weak * Mathf.Sin(t * 30f)) * alpha);
            }
        }
        // 封印の明滅（弱まるほど、ちらついて紫に寄る）
        if (seal != null)
        {
            float flick = weak > 0f && Mathf.PerlinNoise(t * 14f, 0.3f) < 0.3f + 0.3f * weak ? 0.45f : 1f;
            Color sc = Color.Lerp(sealColor, Color.Lerp(crackColor, Color.white, 0.4f), weak * 0.5f);
            sc.a = sealColor.a * flick;
            seal.SetColor(sc);
        }
        for (int i = shards.Count - 1; i >= 0; i--)
        {
            Shard s = shards[i];
            s.age += dt;
            if (s.sr == null || s.age >= s.life) { if (s.sr != null) Destroy(s.sr.gameObject); shards.RemoveAt(i); continue; }
            s.v += Vector3.down * 7f * dt;
            s.v *= 1f - 1.5f * dt;
            s.sr.transform.position += s.v * dt;
            s.sr.transform.Rotate(0f, 0f, s.spin * dt);
            float k = s.age / s.life;
            s.sr.color = SkillFx.A(Color.Lerp(Color.white, sealColor, Mathf.Clamp01(k * 3f)), 1f - k * k);
        }
        if (endAt >= 0f && gone >= 1f && shards.Count == 0) Destroy(gameObject);
    }

    void OnDestroy()
    {
        foreach (Shard s in shards) if (s.sr != null) Destroy(s.sr.gameObject);
        if (seal != null) seal.Close();
    }
}
