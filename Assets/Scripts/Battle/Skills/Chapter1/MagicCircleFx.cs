using UnityEngine;
using System.Collections.Generic;

// ★ コードで描いた魔法陣を、層ごとに順に展開する（2026-10-22）
//   外側の輪 → 星形 → 芯 の順に、くるっと回りながら広がって現れ、ゆっくり回り続け、最後は広がりながら消える
// ★ 2026-12-13 組み上がって出す（開発者 案 a「共通の部品をまとめて直す」。MAGIC_CIRCLE_PLAN）：
//   すっと広がって出るのをやめ、層ごとに「描かれていく」（Custom/CircleDraw）。描き方は模様ごとに違う（Draw）：
//   文字の輪＝光のペンが一周なぞる（外は時計回り・中は逆回り）／祈り＝上から左右へ半分ずつ／五芒星＝5 つに分けて灯る／
//   六芒星＝60 度ずつカチッと灯る／獣＝外から内へ刻まれる／葉＝下から左右へ芽吹く。芯は内から外へ広がる
public class MagicCircleFx : MonoBehaviour
{
    class L
    {
        public SpriteRenderer sr;
        public float delay, len, spin, size;
        public int mode; public float start, dir, steps;
        public bool drawn;
    }

    // ★ 2026-12-13 模様ごとの描き方（層ごと）。mode は Custom/CircleDraw の _Mode
    static void Draw(MagicCircleTextures.Style style, MagicCircleTextures.Layer layer, out int mode, out float start, out float dir, out float steps)
    {
        start = 90f; dir = 1f; steps = 6f;
        bool mid = layer == MagicCircleTextures.Layer.Middle;
        if (layer == MagicCircleTextures.Layer.Core) { mode = 4; return; }   // 芯は内から外へ
        switch (style)
        {
            case MagicCircleTextures.Style.Holy: mode = mid ? 2 : 1; steps = 4f; break;                  // 上から左右へ → 十字が 4 つに分けて
            case MagicCircleTextures.Style.Star: mode = mid ? 2 : 0; steps = 5f; dir = mid ? 1f : -1f; break;  // 輪をなぞる → 星が 5 つに分けて
            case MagicCircleTextures.Style.Hex: mode = 2; steps = 6f; dir = mid ? -1f : 1f; break;        // 60 度ずつカチッと
            case MagicCircleTextures.Style.Beast: mode = mid ? 3 : 2; steps = 3f; start = 90f; break;     // 3 つの爪の跡 → 牙が外から内へ
            case MagicCircleTextures.Style.Leaf:
            case MagicCircleTextures.Style.LeafPlain: mode = 1; start = -90f; break;                      // 下から左右へ芽吹く
            default: mode = 0; dir = mid ? -1f : 1f; break;                                                // 光のペンが一周
        }
    }

    static Material drawMat;
    static MaterialPropertyBlock mpb;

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
                                      float unfold = 0.45f, float shrinkFrom = 0f, float buildTime = -1f)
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
        // ★ 2026-12-14 大技の準備らしく、ゆっくり描く（開発者「もっとゆっくり大技準備って感じに」）：
        //   描く時間は、出ている時間の 55%（最大 1.5 秒）か unfold の長い方。短く出る魔法陣は今まで通り短く
        float b = buildTime > 0f ? buildTime : Mathf.Max(unfold, Mathf.Min(fx.duration * 0.55f, 1.5f));   // buildTime：描く時間を決めて渡す時
        fx.build = b;

        // 下に柔らかい光
        fx.glow = SkillFx.Make("Glow", SkillFx.Glow, obj.transform.position, diameter * 1.15f,
            SkillFx.A(color, 0f), layer, order - 1, obj.transform);

        // 外の輪をじっくり描き切ってから、中、芯の順に（少しずつ重ねる）
        fx.Add(style, MagicCircleTextures.Layer.Outer, 1f, 0f, 25f, layer, order, b * 0.5f);
        fx.Add(style, MagicCircleTextures.Layer.Middle, 1f, b * 0.42f, -45f, layer, order + 1, b * 0.38f);
        fx.Add(style, MagicCircleTextures.Layer.Core, 1f, b * 0.76f, 90f, layer, order + 2, b * 0.24f);
        return fx;
    }

    void Add(MagicCircleTextures.Style style, MagicCircleTextures.Layer which, float size, float delay, float spin, string layer, int order, float len)
    {
        SpriteRenderer sr = SkillFx.Make("Layer", MagicCircleTextures.Get(style, which), transform.position, 0.01f, SkillFx.A(color, 0f), layer, order, transform);
        Draw(style, which, out int mode, out float start, out float dir, out float steps);
        if (drawMat == null)
        {
            Shader sh = Shader.Find("Custom/CircleDraw");
            if (sh != null) drawMat = new Material(sh);
        }
        bool drawn = drawMat == null;
        if (!drawn) sr.sharedMaterial = drawMat;
        layers.Add(new L { sr = sr, delay = delay, len = Mathf.Max(0.05f, len), spin = spin, size = size, mode = mode, start = start, dir = dir, steps = steps, drawn = drawn });
    }

    // 描かれていく途中（prog 0〜1）を渡す
    static void SetProg(L l, float prog)
    {
        if (l.drawn) return;
        if (prog >= 1f) { l.drawn = true; prog = 1f; }   // 描き終わり（描き方はそのまま。_Prog 1 はふつうの絵と同じ）
        if (mpb == null) mpb = new MaterialPropertyBlock();
        l.sr.GetPropertyBlock(mpb);
        mpb.SetFloat("_Prog", prog); mpb.SetFloat("_Mode", l.mode); mpb.SetFloat("_Start", l.start);
        mpb.SetFloat("_Dir", l.dir); mpb.SetFloat("_Steps", l.steps); mpb.SetFloat("_Edge", 0.1f);
        l.sr.SetPropertyBlock(mpb);
    }

    // 早めに閉じる（使い手が倒れた時など）
    public void Close() { if (closeAt < 0f) closeAt = t; }
    [System.NonSerialized] public bool unscaled;   // ★ 2026-12-15 時間を止めた芝居の中でも動く（ボスの登場）
    float Dt => unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
    // ★ 2026-11-14 出ている時間を延ばす（予告が延ばされた時）／一瞬ぶれて少し縮み、また広がる（妨害された印）
    public void Extend(float seconds) { if (closeAt < 0f) duration += Mathf.Max(0f, seconds); }
    public void Wobble() { wobble = WobbleTime; }
    // ★ 2026-11-14 一瞬白く強く光る（段階が進んだ合図。幻猪）
    public void Flash() { flash = 1f; }
    // ★ 2026-12-14 色を変える（封印が弱まって明滅する時など）
    public void SetColor(Color c) { color = c; }
    public Color CurrentColor => color;
    // ★ 2026-12-14 残り時間（1→0）：描き終えた外の輪が、描いた向きを逆にたどって消えていく（効果時間のあるスキル。祈りの灯）
    public void SetRemain(float r) { remain = Mathf.Clamp01(r); }
    float remain = -1f;
    float flash, wobble, build, sparkAt;
    bool completed;
    const float WobbleTime = 0.3f;

    void Update()
    {
        t += Dt;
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
            wobble -= Dt;
            float w = Mathf.Clamp01(wobble / WobbleTime);
            expand *= 1f - 0.22f * Mathf.Sin(w * Mathf.PI);          // 少し縮んでまた伸びる
            jitter = (Vector3)(Random.insideUnitCircle * 0.05f * w);  // ぶれ
        }
        transform.position += jitter;

        for (int i = 0; i < layers.Count; i++)
        {
            L l = layers[i];
            float k = Mathf.Clamp01((t - l.delay) / l.len);
            // ★ 2026-12-13 描かれていく：大きさはほぼそのまま（少し大きめから収まる）、模様の描き方で出来ていく
            //   （shrinkFrom なら、大きく現れて縮みながら収まる。攻撃の予告と同じ役目）
            float grow = shrinkFrom > 1f ? Mathf.Lerp(shrinkFrom, 1f, k * k * (3f - 2f * k)) : Mathf.Lerp(1.06f, 1f, k);
            SkillFx.SetDiameter(l.sr, Mathf.Max(0.01f, diameter * l.size * grow * expand));
            float prog = k >= 1f ? 1.0001f : Mathf.SmoothStep(0f, 1f, k);   // ゆっくり書き始めて、ゆっくり書き終える
            SetProg(l, t < l.delay ? 0.001f : prog);
            if (i == 0 && k > 0f && k < 1f) PenSparks(l, prog);
            if (i == 0 && remain >= 0f && l.drawn && mpb != null)
            {
                l.sr.GetPropertyBlock(mpb);
                mpb.SetFloat("_Prog", Mathf.Max(0.001f, remain)); mpb.SetFloat("_Mode", l.mode); mpb.SetFloat("_Start", l.start);
                mpb.SetFloat("_Dir", l.dir); mpb.SetFloat("_Steps", l.steps); mpb.SetFloat("_Edge", 0.1f);
                l.sr.SetPropertyBlock(mpb);
            }
            float spinIn = l.drawn ? 0f : (1f - k) * (shrinkFrom > 1f ? 120f : 0f) * (i % 2 == 0 ? -1f : 1f);
            l.sr.transform.localRotation = Quaternion.Euler(0f, 0f, l.spin * t + spinIn);
            // 現れた瞬間は白く光る（Flash でも）
            Color c = Color.Lerp(Color.white, color, Mathf.Clamp01(k * 1.2f) * (1f - flash));
            c.a = Mathf.Min(1f, color.a * (t < l.delay ? 0f : 1f) * fade * (k >= 1f ? pulse : 1f) + 0.3f * flash);
            l.sr.color = c;
        }
        // 描き上がった瞬間：白く光って、輪が広がる（準備ができた合図）
        if (!completed && layers.Count > 0 && layers[layers.Count - 1].drawn)
        {
            completed = true;
            if (closeAt < 0f)
            {
                flash = 1f;
                if (diameter >= 1.2f)
                {
                    SkillFx.Burst(transform.position, diameter * 0.85f, diameter * 1.3f, SkillFx.A(Color.Lerp(color, Color.white, 0.6f), 0.8f), 0.35f);
                    SkillParticles.Burst(transform.position, Color.Lerp(color, Color.white, 0.4f), 14, 2.2f, 0.45f, 0.1f);
                }
            }
        }
        if (flash > 0f) flash = Mathf.Max(0f, flash - Dt * 4f);
        if (glow != null)
        {
            float k = Mathf.Clamp01(t / build);
            glow.color = SkillFx.A(Color.Lerp(color, Color.white, flash), (0.35f + 0.4f * flash) * k * fade * pulse);
            SkillFx.SetDiameter(glow, diameter * 1.15f * expand);
        }

        if (closeAt >= 0f && t >= closeAt + FadeOut) Destroy(gameObject);
    }

    // ペン先から光の粒がこぼれる（外の輪を描いている間。小さい魔法陣は出さない）
    void PenSparks(L l, float prog)
    {
        if (diameter < 1.2f || t < sparkAt) return;
        sparkAt = t + 0.035f;
        float rot = l.sr.transform.eulerAngles.z;
        float r = diameter * l.size * 0.46f;
        Color c = Color.Lerp(color, Color.white, 0.5f);
        void At(float ang)
        {
            float a = (ang + rot) * Mathf.Deg2Rad;
            Vector3 p = transform.position + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r;
            SkillParticles.Burst(p, c, 2, 0.7f, 0.35f, 0.08f);
        }
        if (l.mode == 0) At(l.start - l.dir * prog * 360f);
        else if (l.mode == 1) { At(l.start - prog * 180f); At(l.start + prog * 180f); }
        else if (l.mode == 2) At(l.start - l.dir * (Mathf.Floor(prog * l.steps) + 0.5f) / l.steps * 360f);
    }

    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
