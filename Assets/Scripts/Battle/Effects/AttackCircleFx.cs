using System.Collections.Generic;
using UnityEngine;

// ★ 2026-12-10 攻撃系の魔法陣（docs/MAGIC_CIRCLE_PLAN.md「攻撃＝集める → 放つ」）
//   ① 大きく薄く現れる → ② 回りを速めながら縮み、濃くなる（縮む速さ＝あと何秒で来るか）。芯（瞳なら瞳孔）は絞られて小さくなる
//   ③ Collapse：一点につぶれて白く光り、弾ける（放つ瞬間）→ 消える
//   Reform：もう一度大きめから縮み直す（続けて放つ時。矢雨の 2 波目から）
//   地面に描く（"Shadow" の並び）。時間はふつうの時間
public class AttackCircleFx : MonoBehaviour
{
    Color color;
    float fromD, toD, time, t, spin, angle;
    readonly List<SpriteRenderer> layers = new List<SpriteRenderer>();
    bool collapsing; float collapseT, collapseTime; System.Action onCollapsed;
    string layer; int order;

    public float Diameter { get; private set; }
    public float Progress => Mathf.Clamp01(t / time);

    public static AttackCircleFx Spawn(Vector3 center, float fromDiameter, float toDiameter, Color color, MagicCircleTextures.Style style,
                                       float time, string layer = "Shadow", int order = 2)
    {
        GameObject g = new GameObject("AttackCircle_" + style);
        g.transform.position = new Vector3(center.x, center.y, 0f);
        AttackCircleFx fx = g.AddComponent<AttackCircleFx>();
        fx.color = color; fx.layer = layer; fx.order = order;
        foreach (MagicCircleTextures.Layer l in new[] { MagicCircleTextures.Layer.Outer, MagicCircleTextures.Layer.Middle, MagicCircleTextures.Layer.Core })
            fx.layers.Add(SkillFx.Make("Layer", MagicCircleTextures.Get(style, l), g.transform.position, fromDiameter, SkillFx.A(color, 0f), layer, order + fx.layers.Count, g.transform));
        fx.Reform(fromDiameter, toDiameter, time);
        return fx;
    }

    // 大きめから縮み直す（続けて放つ時）
    public void Reform(float fromDiameter, float toDiameter, float seconds)
    {
        fromD = fromDiameter; toD = toDiameter; time = Mathf.Max(0.05f, seconds); t = 0f; spin = 30f;
        collapsing = false;
    }

    // 一点につぶれて弾ける。終わったら onDone（矢を降らせる所）
    public void Collapse(float seconds, System.Action onDone, bool destroy)
    {
        collapsing = true; collapseT = 0f; collapseTime = Mathf.Max(0.03f, seconds); onCollapsed = onDone; destroyAfter = destroy;
    }
    bool destroyAfter;

    void Update()
    {
        float dt = Time.deltaTime;
        float k;
        if (!collapsing)
        {
            t += dt;
            k = Mathf.Clamp01(t / time);
            float e = 1f - (1f - k) * (1f - k);
            Diameter = Mathf.Lerp(fromD, toD, e);
            spin = Mathf.Lerp(30f, 420f, k * k);   // 回りが速まる
            angle += spin * dt;
            Apply(Diameter, Mathf.Lerp(0.25f, 1f, k), 1f - 0.45f * k, 0f);
            return;
        }
        collapseT += dt;
        float c = Mathf.Clamp01(collapseT / collapseTime);
        angle += 900f * dt;
        // 一点へつぶれる（だんだん速く）。白く光る
        float d = Mathf.Lerp(toD, toD * 0.05f, c * c);
        Apply(d, 1f, 0.55f * (1f - c), c);
        if (c >= 1f)
        {
            Vector3 p = transform.position;
            SkillFx.Burst(p, 0.2f, toD * 1.4f, SkillFx.A(Color.white, 0.95f), 0.22f, null, "Effect", 20);
            SkillFx.Burst(p, toD * 0.3f, toD * 1.1f, SkillFx.A(color, 0.8f), 0.3f, SkillFx.Glow, "Effect", 19);
            SkillParticles.Burst(p, color, 16, 3.5f, 0.35f, 0.08f);
            System.Action done = onCollapsed; onCollapsed = null;
            if (destroyAfter) Destroy(gameObject);
            else { collapsing = false; t = time; Apply(0.01f, 0f, 1f, 0f); }
            done?.Invoke();
        }
    }

    // d：直径　a：濃さ　core：芯（瞳孔）の大きさの割合　white：白く光る量
    void Apply(float d, float a, float core, float white)
    {
        for (int i = 0; i < layers.Count; i++)
        {
            SpriteRenderer sr = layers[i];
            float size = i == 2 ? d * Mathf.Lerp(0.55f, 1f, core) : d;
            SkillFx.SetDiameter(sr, size);
            // 外の輪だけ回る（瞳・まぶたは回すと目が傾いて見えるので回さない）
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? -angle : 0f);
            sr.color = SkillFx.A(Color.Lerp(color, Color.white, white), color.a * a);
        }
    }
}
