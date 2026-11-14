using UnityEngine;
using System.Collections.Generic;

// ★ コードで描いた魔法陣を、層ごとに順に展開する（2026-10-22）
//   外側の輪 → 星形 → 芯 の順に、くるっと回りながら広がって現れ、ゆっくり回り続け、最後は広がりながら消える
public class MagicCircleFx : MonoBehaviour
{
    class L
    {
        public SpriteRenderer sr;
        public float delay, spin, size;
    }

    readonly List<L> layers = new List<L>();
    SpriteRenderer glow;
    Transform follow;
    Color color;
    float diameter, duration, unfold, t, closeAt = -1f, shrinkFrom;
    bool hadFollow;
    const float FadeOut = 0.35f;

    // pos：中心　diameter：直径　duration：出ている時間（展開を含む）　unfold：展開にかける時間
    //   follow：付いていく相手（無ければその場）　layer：地面なら "Shadow"、体の前なら "Effect"
    // ★ 2026-11-14 shrinkFrom：大きさを変えて現れる倍率（2 なら 2 倍の大きさで現れて、unfold の間に縮んで本来の大きさに。0 なら今まで通り広がって現れる）
    public static MagicCircleFx Spawn(Vector3 pos, float diameter, Color color, MagicCircleTextures.Style style,
                                      float duration, Transform follow = null, string layer = "Shadow", int order = 2,
                                      float unfold = 0.45f, float shrinkFrom = 0f)
    {
        GameObject obj = new GameObject($"MagicCircle_{style}_Auto");
        obj.transform.position = new Vector3(pos.x, pos.y, 0f);
        MagicCircleFx fx = obj.AddComponent<MagicCircleFx>();
        fx.follow = follow;
        fx.hadFollow = follow != null;
        fx.color = color;
        fx.diameter = diameter;
        fx.duration = Mathf.Max(unfold + 0.1f, duration);
        fx.unfold = unfold;
        fx.shrinkFrom = shrinkFrom;

        // 下に柔らかい光
        fx.glow = SkillFx.Make("Glow", SkillFx.Glow, obj.transform.position, diameter * 1.15f,
            SkillFx.A(color, 0f), layer, order - 1, obj.transform);

        fx.Add(MagicCircleTextures.Get(style, MagicCircleTextures.Layer.Outer), 1f, 0f, 25f, layer, order);
        fx.Add(MagicCircleTextures.Get(style, MagicCircleTextures.Layer.Middle), 1f, unfold * 0.3f, -45f, layer, order + 1);
        fx.Add(MagicCircleTextures.Get(style, MagicCircleTextures.Layer.Core), 1f, unfold * 0.6f, 90f, layer, order + 2);
        return fx;
    }

    void Add(Sprite sprite, float size, float delay, float spin, string layer, int order)
    {
        SpriteRenderer sr = SkillFx.Make("Layer", sprite, transform.position, 0.01f, SkillFx.A(color, 0f), layer, order, transform);
        layers.Add(new L { sr = sr, delay = delay, spin = spin, size = size });
    }

    // 早めに閉じる（使い手が倒れた時など）
    public void Close() { if (closeAt < 0f) closeAt = t; }
    // ★ 2026-11-14 出ている時間を延ばす（予告が延ばされた時）／一瞬ぶれて少し縮み、また広がる（妨害された印）
    public void Extend(float seconds) { if (closeAt < 0f) duration += Mathf.Max(0f, seconds); }
    public void Wobble() { wobble = WobbleTime; }
    // ★ 2026-11-14 一瞬白く強く光る（段階が進んだ合図。幻猪）
    public void Flash() { flash = 1f; }
    float flash, wobble;
    const float WobbleTime = 0.3f;

    void Update()
    {
        t += Time.deltaTime;
        if (follow != null) transform.position = follow.position;
        // ★ 2026-10-28：付いていく相手が消えたら（倒れた敵の強化の魔法陣など、とても長い時間の物）閉じる
        else if (hadFollow) Close();
        if (closeAt < 0f && t >= duration - FadeOut) closeAt = duration - FadeOut;

        float fade = closeAt >= 0f ? 1f - Mathf.Clamp01((t - closeAt) / FadeOut) : 1f;
        float expand = closeAt >= 0f ? 1f + 0.25f * Mathf.Clamp01((t - closeAt) / FadeOut) : 1f;
        float pulse = 0.85f + 0.15f * Mathf.Sin(t * 5f);
        Vector3 jitter = Vector3.zero;
        if (wobble > 0f)
        {
            wobble -= Time.deltaTime;
            float w = Mathf.Clamp01(wobble / WobbleTime);
            expand *= 1f - 0.22f * Mathf.Sin(w * Mathf.PI);          // 少し縮んでまた伸びる
            jitter = (Vector3)(Random.insideUnitCircle * 0.05f * w);  // ぶれ
        }
        transform.position += jitter;

        for (int i = 0; i < layers.Count; i++)
        {
            L l = layers[i];
            float k = Mathf.Clamp01((t - l.delay) / Mathf.Max(0.05f, unfold * 0.7f));
            // くるっと回りながら、少し行き過ぎて広がる（shrinkFrom なら、大きく現れて縮みながら収まる）
            float grow = shrinkFrom > 1f ? Mathf.Lerp(shrinkFrom, 1f, k * k * (3f - 2f * k)) : EaseOutBack(k);
            SkillFx.SetDiameter(l.sr, Mathf.Max(0.01f, diameter * l.size * grow * expand));
            float spinIn = (1f - k) * (shrinkFrom > 1f ? 360f : 180f) * (i % 2 == 0 ? -1f : 1f);
            l.sr.transform.localRotation = Quaternion.Euler(0f, 0f, l.spin * t + spinIn);
            // 現れた瞬間は白く光る（Flash でも）
            Color c = Color.Lerp(Color.white, color, Mathf.Clamp01(k * 1.5f) * (1f - flash));
            c.a = Mathf.Min(1f, color.a * Mathf.Clamp01(k * 2f) * fade * (k >= 1f ? pulse : 1f) + 0.3f * flash);
            l.sr.color = c;
        }
        if (flash > 0f) flash = Mathf.Max(0f, flash - Time.deltaTime * 4f);
        if (glow != null)
        {
            float k = Mathf.Clamp01(t / unfold);
            glow.color = SkillFx.A(Color.Lerp(color, Color.white, flash), (0.35f + 0.4f * flash) * k * fade * pulse);
            SkillFx.SetDiameter(glow, diameter * 1.15f * expand);
        }

        if (closeAt >= 0f && t >= closeAt + FadeOut) Destroy(gameObject);
    }

    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
