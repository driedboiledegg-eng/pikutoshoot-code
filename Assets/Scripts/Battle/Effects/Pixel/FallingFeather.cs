using UnityEngine;

// ★ 2026-12-09 ひらひら落ちる羽（余韻。docs/SKILL_FX_PLAN.md）。飛び出す → ゆっくり左右に揺れながら落ちる → 薄くなって消える
//   向きは回さず左右の反転だけで揺れを見せる（ドットが崩れない）。止めた時間の中では止まる（ふつうの時間で動く）
public class FallingFeather : MonoBehaviour
{
    SpriteRenderer sr;
    Vector2 vel;
    float life, age, phase, sway;
    Color color;
    Vector3 at;   // 丸める前の位置（置く時だけ 1/32 にそろえる）

    public static void Spawn(Vector3 pos, Color color, Vector2 kick, float life = 0.9f, string layer = "Effect", int order = 30)
    {
        GameObject g = new GameObject("FallingFeather");
        g.transform.position = new Vector3(pos.x, pos.y, 0f);
        SpriteRenderer r = g.AddComponent<SpriteRenderer>();
        r.sprite = PixelSpark.Feather(Random.Range(0, 3));
        RenderLayers.Set(r, layer);
        r.sortingOrder = order;
        r.color = color;
        FallingFeather f = g.AddComponent<FallingFeather>();
        f.sr = r; f.vel = kick; f.life = Mathf.Max(0.2f, life); f.color = color;
        f.at = g.transform.position; f.phase = Random.value * 6.28f; f.sway = Random.Range(0.25f, 0.45f);
    }

    // 輪のように散らす（count 枚）
    public static void Scatter(Vector3 pos, Color color, int count, float speed = 1.6f, float life = 0.9f, int order = 30)
    {
        for (int i = 0; i < count; i++)
        {
            float a = (i + Random.value * 0.6f) / count * Mathf.PI * 2f;
            Spawn(pos, color, new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.7f + 0.4f) * speed * Random.Range(0.6f, 1.1f), life * Random.Range(0.8f, 1.2f), "Effect", order);
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        if (age >= life) { Destroy(gameObject); return; }
        // 飛び出した勢いはすぐ落ち、あとはゆっくり落ちながら左右に揺れる
        vel *= Mathf.Exp(-5f * dt);
        float s = Mathf.Sin(age * 7f + phase);
        at += (Vector3)(vel * dt) + new Vector3(s * sway * dt * 3f, -0.45f * dt, 0f);
        transform.position = new Vector3(Mathf.Round(at.x * 32f) / 32f, Mathf.Round(at.y * 32f) / 32f, 0f);
        sr.flipX = s < 0f;
        float k = age / life;
        Color c = color; c.a *= k > 0.6f ? 1f - (k - 0.6f) / 0.4f : 1f;
        sr.color = c;
    }
}
