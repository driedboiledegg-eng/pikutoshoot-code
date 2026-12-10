using System.Collections.Generic;
using UnityEngine;

// ★ 2026-12-10 召喚系の魔法陣（docs/MAGIC_CIRCLE_PLAN.md「召喚＝描く → 門が開く → 閉じる」）
//   ① 描く：光のペン先が外の輪を一周なぞり、通った所にドットが残る → 輪の絵が浮かぶ → 模様・芯が順に灯る（少しちらつく）
//   ② 印：輪の上の決まった所（Mark）が灯る。そこから物が生まれる（急降下は鷹の部品）
//   ③ 続く間：ゆっくり回る。Ratchet でカチッと回して光る（組み立ての合図）。Flash で全体が光る
//   ④ 閉じる：外から内へ縮みながら回りが速まり、薄れて消える
//   地面に描く（"Shadow" の並び。自機や敵の下）。時間はふつうの時間
public class SummonCircleFx : MonoBehaviour
{
    const int Dots = 64;
    const float Px = 1f / 32f;

    Color color;
    float diameter, spin, angle, flash, ratchet;
    float drawTime, t;
    bool closing; float closeT, closeTime;
    readonly List<SpriteRenderer> layers = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> dots = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> marks = new List<SpriteRenderer>();
    readonly List<float> markAngles = new List<float>();
    readonly List<float> markLit = new List<float>();
    SpriteRenderer pen, glow;
    string layer; int order;

    public float Radius => diameter * 0.5f;
    public bool Drawn => t >= drawTime;

    // center：中心　diameter：直径　drawTime：描き上がるまでの秒　markAngles：印の角度（度。0＝上、時計回り）
    public static SummonCircleFx Spawn(Vector3 center, float diameter, Color color, MagicCircleTextures.Style style,
                                       float drawTime, float[] markAngles = null, float startDeg = 0f,
                                       string layer = "Shadow", int order = 2)
    {
        GameObject g = new GameObject("SummonCircle_" + style);
        g.transform.position = new Vector3(center.x, center.y, 0f);
        SummonCircleFx fx = g.AddComponent<SummonCircleFx>();
        fx.color = color; fx.diameter = diameter; fx.drawTime = Mathf.Max(0.1f, drawTime);
        fx.layer = layer; fx.order = order; fx.angle = startDeg; fx.spin = 14f;
        fx.glow = SkillFx.Make("Glow", SkillFx.Glow, g.transform.position, diameter * 1.1f, SkillFx.A(color, 0f), layer, order - 1, g.transform);
        foreach (MagicCircleTextures.Layer l in new[] { MagicCircleTextures.Layer.Outer, MagicCircleTextures.Layer.Middle, MagicCircleTextures.Layer.Core })
            fx.layers.Add(SkillFx.Make("Layer", MagicCircleTextures.Get(style, l), g.transform.position, diameter, SkillFx.A(color, 0f), layer, order + fx.layers.Count, g.transform));
        fx.pen = SkillFx.Make("Pen", SkillFx.Square, g.transform.position, 4f * Px, Color.white, layer, order + 6, g.transform);
        if (markAngles != null)
            foreach (float a in markAngles)
            {
                fx.markAngles.Add(a); fx.markLit.Add(0f);
                fx.marks.Add(SkillFx.Make("Mark", PixelSpark.Star(3), fx.MarkPos(fx.markAngles.Count - 1), 0.3f, SkillFx.A(color, 0f), layer, order + 5, g.transform));
            }
        return fx;
    }

    // 印の場所（輪の上）
    public Vector3 MarkPos(int i)
    {
        float a = (markAngles[i] + angle) * Mathf.Deg2Rad;
        return transform.position + new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f) * Radius * 0.92f;
    }
    public int MarkCount => markAngles.Count;

    // 印を灯す（そこから物が生まれる時）
    public void LightMark(int i) { if (i >= 0 && i < markLit.Count) markLit[i] = 1f; }
    // カチッと回して光る（組み立ての合図）
    public void Ratchet(float deg) { ratchet += deg; flash = Mathf.Max(flash, 0.6f); }
    public void Flash(float a = 1f) { flash = Mathf.Max(flash, a); }
    public void SetSpin(float degPerSec) { spin = degPerSec; }
    public void Close(float seconds) { if (closing) return; closing = true; closeT = 0f; closeTime = Mathf.Max(0.05f, seconds); }

    void Update()
    {
        float dt = Time.deltaTime;
        t += dt;
        // カチッ：たまった回転を素早く回し切る
        float step = ratchet * Mathf.Min(1f, dt * 18f);
        ratchet -= step;
        angle += spin * dt + step;
        flash = Mathf.Max(0f, flash - dt * 3f);

        float k = Mathf.Clamp01(t / drawTime);
        // ① ペン先が一周なぞる（ゆっくり出て、速く回り、最後にゆるむ）
        float drawK = Mathf.Clamp01(k / 0.6f);
        float penA = UiFx.InOut(drawK) * 360f;
        int want = Mathf.Min(Dots, Mathf.FloorToInt(drawK * Dots));
        while (dots.Count < want)
        {
            float a = (dots.Count / (float)Dots * 360f) * Mathf.Deg2Rad;
            Vector3 p = transform.position + new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f) * Radius * 0.97f;
            dots.Add(SkillFx.Make("Dot", SkillFx.Square, Snap(p), 2f * Px, SkillFx.A(Color.Lerp(color, Color.white, 0.5f), 1f), layer, order + 4, transform));
        }
        if (pen != null)
        {
            float pa = penA * Mathf.Deg2Rad;
            pen.transform.position = Snap(transform.position + new Vector3(Mathf.Sin(pa), Mathf.Cos(pa), 0f) * Radius * 0.97f);
            pen.color = new Color(1f, 1f, 1f, drawK < 1f ? 1f : Mathf.Clamp01(1f - (k - 0.6f) / 0.1f));
        }

        float close = closing ? Mathf.Clamp01((closeT += dt) / closeTime) : 0f;
        float fade = 1f - close;
        float shrink = 1f - 0.55f * close * close;   // 外から内へ縮む
        if (closing) angle += 240f * close * dt;     // 閉じる時は回りが速まる

        // ② 輪の絵が浮かぶ（描き上がってから）→ 模様 → 芯。少しちらつきながら灯る
        float[] starts = { 0.55f, 0.72f, 0.86f };
        for (int i = 0; i < layers.Count; i++)
        {
            SpriteRenderer sr = layers[i];
            float lk = Mathf.Clamp01((k - starts[i]) / 0.14f);
            float flicker = lk < 1f ? (Random.value < 0.3f ? 0.35f : 1f) : 1f;
            float a = color.a * lk * flicker * fade * (0.88f + 0.12f * Mathf.Sin(t * 5f + i));
            sr.color = SkillFx.A(Color.Lerp(color, Color.white, Mathf.Max(flash, 1f - lk) * 0.7f), Mathf.Min(1f, a + 0.35f * flash * fade));
            SkillFx.SetDiameter(sr, diameter * shrink * (i == 0 ? 1f : Mathf.Lerp(1.12f, 1f, lk)));
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, -angle * (i % 2 == 0 ? 1f : -0.7f));
        }
        // ドットは輪の絵が浮かんだら消える
        float dotA = Mathf.Clamp01(1f - (k - 0.6f) / 0.15f) * fade;
        foreach (SpriteRenderer d in dots) if (d != null) d.color = SkillFx.A(d.color, dotA);
        if (glow != null) { glow.color = SkillFx.A(color, (0.25f * k + 0.4f * flash) * fade); SkillFx.SetDiameter(glow, diameter * 1.1f * shrink); }
        // 印：灯ると強く光って、ゆっくり落ち着く
        for (int i = 0; i < marks.Count; i++)
        {
            if (marks[i] == null) continue;
            markLit[i] = Mathf.Max(0f, markLit[i] - dt * 1.5f);
            float baseA = k > 0.9f ? 0.6f : 0f;
            marks[i].transform.position = Snap(transform.position + (MarkPos(i) - transform.position) * shrink);
            marks[i].color = SkillFx.A(Color.Lerp(color, Color.white, markLit[i]), Mathf.Max(baseA, markLit[i]) * fade);
            SkillFx.SetDiameter(marks[i], 0.26f + 0.2f * markLit[i]);
        }
        if (closing && close >= 1f) Destroy(gameObject);
    }

    static Vector3 Snap(Vector3 p) => new Vector3(Mathf.Round(p.x / Px) * Px, Mathf.Round(p.y / Px) * Px, 0f);
}
