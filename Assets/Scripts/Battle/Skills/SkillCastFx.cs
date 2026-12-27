using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スキルの「ため」と「放つ」演出（2026-10-28）
//   すべてのスキルは、使う前に短くためて（プレイヤー：0.5秒・自動 0.3秒、敵：今までの「ため」の間）、放つ瞬間にはじける。
//   ・共通：足元の魔法陣・集まる光・頭の上にスキルのアイコンが浮かぶ（プレイヤーだけ）→ 放つ時に白く光ってはじけ、輪が広がる
//   ・スキルの種類（Motif）ごとの「ため」：
//       Arcane 輪が縮む／Holy 光の柱が降り、光の粒が昇る／Rally 大きな魔法陣が縮んで入ってくる／Rage 赤く脈打ち、土ぼこり／
//       Roar 息を吸い込む輪／Wind 周りを回る風の筋／Guard かけらが集まって殻になる／Summon 魔法陣から光が立つ／
//       Dark 闇が濃くなり、紫の稲妻／Nature 葉が舞い、芽が伸びる／Star 星の光が頭の上に集まる／Volley 光の矢が並ぶ／Mirror 写しが寄ってくる
//   ・Emerge：魔法陣から絵（幻の猪・鷹など）がせり上がる。スキルが放つ時に消して、本物に入れ替える
//   ・音：skill_charge（ため）・skill_release（放つ）を置くと鳴る（無ければ鳴らない）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class SkillCastFx
{
    public enum Motif { Arcane, Holy, Rally, Rage, Roar, Wind, Guard, Summon, Dark, Nature, Star, Volley, Mirror, Beast, Shade, Quiet }   // ★ 2026-11-14 Quiet：魔法陣と集まる光だけ（ための飾りはスキルが自分で描く。化かしなど）   // ★ 2026-11-14 Beast：獣の魔法陣だけ（柱・光の線なし。幻猪の突進）／Shade：影の魔法（文字の輪だけ。黒羽の群れ）

    public class Look
    {
        public Motif motif = Motif.Arcane;
        public Color color = Color.white;
        public MagicCircleTextures.Style circle = MagicCircleTextures.Style.Rune;
        public Sprite icon;
        public bool enemy;        // 敵が使う（アイコン・魔法陣は出さない。敵は「ため」の魔法陣が別にある）
        public bool auto;         // 自動のスキル（少し控えめ）
        public Vector2 aim;       // 向き（光の矢など。無ければ上）
        public bool plain;        // ★ 2026-12-26 体の動きとドットだけで見せる技（1 章の動物）：光の輪・粒を出さない
        public float circleSize;  // ★ 2026-11-14 足元の魔法陣の直径（0 なら既定の 1.9／自動 1.5）
    }

    public static Charge Begin(Look look, Transform follow, Vector3 pos, float duration)
    {
        GameObject g = new GameObject("SkillCharge_Auto");
        g.transform.position = new Vector3(pos.x, pos.y, 0f);
        Charge c = g.AddComponent<Charge>();
        c.Init(look, follow, Mathf.Max(0.15f, duration));
        if (!look.enemy) Sound.Play("skill_charge", look.auto ? 0.5f : 0.7f);
        return c;
    }

    // ため無しで放つ時（敵の、すぐ使うスキル）
    public static void ReleaseOnly(Look look, Vector3 pos) => ReleaseFx(look, pos, null);

    // ★ 2026-12-14 プレイヤーの 1 秒未満のためは、魔法陣だけ（広がる輪・集まる輪・光・粒は出さない）。開発者「1 秒未満で発動するスキルは魔法陣の演出のみ」
    public const float LiteUnder = 1f;

    // ━━━ 放つ瞬間 ━━━
    static void ReleaseFx(Look look, Vector3 pos, Transform follow, bool lite = false)
    {
        Color c = Opaque(look.color);
        float big = look.enemy ? 0.8f : look.auto ? 0.85f : 1f;
        Vector3 mid = pos + Vector3.up * 0.3f;
        if (lite)
        {
            // 放った手応えは、結晶の光と小さな揺れと音だけ
            Sound.Play("skill_release", look.auto ? 0.6f : 0.85f);
            Shake(look, 0.05f);
            if (!look.auto) Runner.Run(HitStop(0.06f, 0.25f));
            if (PlayerSlimeVisual.Current != null) { PlayerSlimeVisual.Current.FlashCrystal(look.auto ? 0.5f : 0.75f); PlayerSlimeVisual.Current.Swell(look.auto ? 0.5f : 0.8f); }
            return;
        }

        SkillFx.Burst(mid, 0.4f * big, 2.6f * big, SkillFx.A(Color.white, 0.9f), 0.18f, SkillFx.Glow, "Effect", 12);
        SkillFx.Burst(pos, 0.3f, 3.2f * big, SkillFx.A(c, 0.9f), 0.35f, null, "Effect", 11);
        SkillParticles.Burst(mid, c, look.enemy ? 16 : 26, 4.5f * big, 0.5f, 0.14f);
        if (!look.enemy) Sound.Play("skill_release", look.auto ? 0.6f : 0.85f);

        switch (look.motif)
        {
            case Motif.Rally:
                SkillFx.Burst(pos, 0.6f, 5f * big, SkillFx.A(c, 0.8f), 0.5f, null, "Effect", 11);
                Rays(mid, c, 12, 2.6f * big, 0.28f, 0.16f);
                Shake(look, 0.12f);
                break;
            case Motif.Rage:
                Runner.Run(Rings(pos, c, 2, 0.1f, 4.2f * big, 0.4f));
                SkillParticles.Burst(pos + Vector3.down * 0.2f, Dust, 18, 3.5f, 0.6f, 0.2f, 0.4f);
                Shake(look, 0.16f);
                break;
            case Motif.Roar:
                Runner.Run(Rings(pos, c, 3, 0.08f, 5.5f * big, 0.45f));
                Shake(look, 0.1f);
                break;
            case Motif.Holy:
                SkillFx.Beam(pos, pos + Vector3.up * 5.5f, SkillFx.A(Color.Lerp(c, Color.white, 0.6f), 0.9f), 0.4f, 1.3f * big);
                Runner.Run(Motes(follow, pos, c, 0.9f));
                SkillFx.Burst(pos, 3f * big, 0.6f, SkillFx.A(c, 0.6f), 0.35f, null, "Effect", 11);   // 光の輪が体へ吸い込まれる
                break;
            case Motif.Guard:
                SkillFx.Burst(mid, 1.9f * big, 2.3f * big, SkillFx.A(c, 0.85f), 0.45f, null, "Effect", 11);
                SkillFx.Burst(mid, 1.6f * big, 2.0f * big, SkillFx.A(Color.white, 0.5f), 0.3f, SkillFx.Glow, "Effect", 10);
                break;
            case Motif.Wind:
                Rays(mid, SkillFx.A(Color.Lerp(c, Color.white, 0.4f), 0.8f), 8, 2.4f * big, 0.22f, 0.08f);
                break;
            case Motif.Dark:
                SkillFx.Burst(mid, 0.3f, 3.4f * big, new Color(0.25f, 0.05f, 0.3f, 0.75f), 0.4f, SkillFx.Glow, "Effect", 10);
                SkillParticles.Burst(mid, new Color(0.7f, 0.3f, 1f, 1f), 24, 5f, 0.6f, 0.16f);
                Shake(look, 0.12f);
                break;
            case Motif.Nature:
                SkillParticles.Burst(mid, new Color(0.55f, 0.95f, 0.4f, 1f), 22, 3f, 0.8f, 0.14f, -0.3f);
                break;
            case Motif.Star:
                SkillFx.Beam(pos + Vector3.up * 1.6f, pos + Vector3.up * 7f, SkillFx.A(Color.white, 0.9f), 0.3f, 0.25f);
                break;
            case Motif.Mirror:
                SkillFx.Burst(mid, 0.5f, 3.8f * big, SkillFx.A(Color.white, 0.7f), 0.3f, SkillFx.Glow, "Effect", 12);
                break;
            case Motif.Summon:
                SkillFx.Beam(pos, pos + Vector3.up * 2.5f, SkillFx.A(c, 0.8f), 0.3f, 0.8f * big);
                Shake(look, 0.06f);
                break;
            case Motif.Beast:
                // ★ 2026-11-14 走り出しの土ぼこりと小さな揺れだけ（光の線は出さない）
                SkillParticles.Burst(pos + Vector3.down * 0.2f, Dust, 12, 2.5f, 0.5f, 0.18f, -0.2f);
                Shake(look, 0.06f);
                break;
            case Motif.Shade:
                // ★ 2026-11-14 影の魔法：紫がかった黒い粒が立ち昇るだけ（柱・光の線・揺れなし）
                SkillParticles.Burst(pos, new Color(0.3f, 0.15f, 0.45f, 0.9f), 14, 1.6f, 0.6f, 0.12f, -0.6f);
                break;
            case Motif.Quiet:
                // ★ 2026-11-14 手応えが薄かったので：白い輪をもう一段と、小さな揺れ（ほかの種類と同じ）
                SkillFx.Burst(mid, 0.6f * big, 3.4f * big, SkillFx.A(Color.white, 0.6f), 0.28f, null, "Effect", 12);
                Shake(look, 0.06f);
                break;
            default:
                Shake(look, 0.05f);
                break;
        }

        // プレイヤーが選んで使った時は、ほんの一瞬だけ時間をゆるめて「放った」手応えを出す
        if (!look.enemy && !look.auto) Runner.Run(HitStop(0.06f, 0.25f));
        // ★ 2026-11-14 放つ瞬間、結晶が白く光って魂の火がぼっと燃える（全スキル共通の手応え）
        if (!look.enemy && PlayerSlimeVisual.Current != null) { PlayerSlimeVisual.Current.FlashCrystal(look.auto ? 0.5f : 0.75f); PlayerSlimeVisual.Current.Swell(look.auto ? 0.5f : 0.8f); }
    }

    static void Shake(Look look, float amount) => CameraShake.Shake(look.enemy ? amount * 0.4f : amount, 0.12f);

    static readonly Color Dust = new Color(0.7f, 0.6f, 0.45f, 0.8f);
    static Color Opaque(Color c) { c.a = Mathf.Max(c.a, 0.9f); return c; }

    static void Rays(Vector3 pos, Color c, int n, float len, float duration, float width)
    {
        float start = Random.Range(0f, 360f);
        for (int i = 0; i < n; i++)
        {
            float a = (start + 360f * i / n) * Mathf.Deg2Rad;
            Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            SkillFx.Beam(pos + d * 0.3f, pos + d * len, c, duration, width);
        }
    }

    static IEnumerator Rings(Vector3 pos, Color c, int n, float gap, float size, float duration)
    {
        for (int i = 0; i < n; i++)
        {
            SkillFx.Burst(pos, 0.4f, size * (1f - 0.12f * i), SkillFx.A(c, 0.85f - 0.15f * i), duration, null, "Effect", 11);
            yield return new WaitForSeconds(gap);
        }
    }

    static IEnumerator Motes(Transform follow, Vector3 pos, Color c, float duration)
    {
        GameObject anchor = new GameObject("HealMotes_Auto");
        anchor.transform.position = pos;
        ParticleSystem ps = SkillParticles.Rising(anchor.transform, Color.Lerp(c, Color.white, 0.3f), 0.5f, 45f, 1.6f, 0.13f);
        float t = 0f;
        while (t < duration)
        {
            if (follow != null) anchor.transform.position = follow.position;
            t += Time.deltaTime;
            yield return null;
        }
        if (ps != null) { var em = ps.emission; em.rateOverTime = 0f; }
        Object.Destroy(anchor, 1.2f);
    }

    static IEnumerator HitStop(float realSeconds, float scale)
    {
        object key = new object();
        SlowMotion.Request(key, scale);
        yield return new WaitForSecondsRealtime(realSeconds);
        SlowMotion.Release(key);
    }

    // ━━━ 魔法陣から絵がせり上がる（幻の猪・鷹・呼ぶ獣など）━━━
    //   pos：足元（絵の下の端）　size：絵の幅　flip：左向き　duration：せり上がる時間
    //   circle：足元の魔法陣（null なら出さない。使い手の魔法陣をそのまま使う時）
    //   reveal：出方（Stretch：縦に伸びる（鷹など今まで通り）／Rise：足の線より下を隠したまま、下から上がってくる）
    //   jitter：最後の 3 割で小刻みに震える（false なら震えない。呼び手が足踏みなどを自分で付ける）
    //   delay：せり上がり始めるまで待つ秒数
    public static Emerging Emerge(Sprite sprite, Vector3 pos, float size, Color color, float duration, bool flip,
                                  MagicCircleTextures.Style? circle = MagicCircleTextures.Style.Beast,
                                  Emerging.Reveal reveal = Emerging.Reveal.Stretch, bool jitter = true, float delay = 0f,
                                  string layer = "Effect", int order = 6)
    {
        if (sprite == null) return null;
        GameObject root = new GameObject("SkillEmerge_Auto");
        root.transform.position = new Vector3(pos.x, pos.y, 0f);
        Emerging e = root.AddComponent<Emerging>();
        e.Init(sprite, size, color, duration, flip, circle, reveal, jitter, delay, layer, order);
        return e;
    }

    // ━━━ ため（使い手に付いていく）━━━
    public class Charge : MonoBehaviour
    {
        Look look;
        Transform follow;
        float d, t;
        Color c;
        MagicCircleFx circleFx;
        SpriteRenderer icon, halo, aura, pillar;
        readonly List<SpriteRenderer> parts = new List<SpriteRenderer>();
        readonly List<float> seeds = new List<float>();
        ParticleSystem rising;
        float tick, shakeTick;
        bool ended, hadFollow, lite;

        public void Init(Look look, Transform follow, float duration)
        {
            // ★ 2026-10-31 演出の途中で例外が出ても、半端な物が残って毎フレームエラーを出さないように片付ける
            try { InitInner(look, follow, duration); }
            catch (System.Exception e)
            {
                Debug.LogWarning("スキルのため演出を作れなかったので省きます：" + e);
                ended = true;
                Destroy(gameObject);
            }
        }

        void InitInner(Look look, Transform follow, float duration)
        {
            this.look = look; this.follow = follow; d = duration; hadFollow = follow != null;
            lite = !look.enemy && duration < LiteUnder;
            c = Opaque(look.color);
            if (look.plain) return;
            Vector3 p = transform.position;

            // ★ 2026-11-14 ための魔法陣：大きめ（2.4／自動 1.9）。号令と同じく、大きな魔法陣が現れて縮みながら足元に収まる
            if (!look.enemy)
                circleFx = lite
                    // ★ 2026-12-14 短いためは、魔法陣がためのあいだに描かれていく（ぱっと出て縮むのはやめた）
                    ? MagicCircleFx.Spawn(p, look.circleSize > 0f ? look.circleSize : (look.auto ? 1.9f : 2.4f), SkillFx.A(c, 0.85f), look.circle, d + 0.4f, follow, buildTime: d * 0.9f)
                    : MagicCircleFx.Spawn(p, look.circleSize > 0f ? look.circleSize : (look.auto ? 1.9f : 2.4f), SkillFx.A(c, 0.85f), look.circle, d + 0.4f, follow,
                        unfold: Mathf.Min(0.35f, d * 0.7f), shrinkFrom: 2.2f);
            if (!look.enemy && !lite) SkillParticles.Gather(p + Vector3.up * 0.3f, c, look.auto ? 1.1f : 1.5f, d, follow);

            // 頭の上にスキルのアイコン（後ろに光）
            if (!look.enemy && !lite && look.icon != null)   // ★ 2026-12-14 短いためはアイコンと後ろの光も出さない（広がる光の円に見えた）
            {
                halo = SkillFx.Make("IconHalo", SkillFx.Glow, p, 0.01f, SkillFx.A(c, 0f), "Effect", 13, transform);
                icon = SkillFx.Make("Icon", look.icon, p, 0.01f, SkillFx.A(Color.white, 0f), "Effect", 14, transform);
            }

            if (!lite) switch (look.motif)   // ★ 2026-12-14 短いためは魔法陣だけ
            {
                case Motif.Arcane:
                case Motif.Roar:
                case Motif.Quiet:   // ★ 2026-11-14 光の輪（集まる輪）は全部のスキルに。色はスキルの色
                    for (int i = 0; i < (look.motif == Motif.Roar ? 3 : 2); i++) AddPart(SkillFx.Ring, i);
                    break;
                case Motif.Rally:
                    // 大きな魔法陣（3枚の層）が、回りながら縮んで入ってくる
                    for (int i = 0; i < 3; i++)
                        AddPart(MagicCircleTextures.Get(MagicCircleTextures.Style.Hex, (MagicCircleTextures.Layer)i), i, "Shadow", 3 + i);
                    for (int i = 0; i < 8; i++) AddPart(SkillFx.Glow, i);   // 光の筋
                    break;
                case Motif.Holy:
                    pillar = SkillFx.Make("Pillar", SkillFx.Glow, p, 1f, SkillFx.A(Color.white, 0f), "Effect", 3, transform);
                    rising = SkillParticles.Rising(transform, Color.Lerp(c, Color.white, 0.35f), 0.6f, 30f, 1.3f, 0.1f);
                    break;
                case Motif.Rage:
                case Motif.Dark:
                    aura = SkillFx.Make("Aura", SkillFx.Glow, p + Vector3.up * 0.3f, 0.01f, SkillFx.A(c, 0f), "Effect", 2, transform);
                    break;
                case Motif.Wind:
                    for (int i = 0; i < 5; i++) AddPart(SkillFx.Glow, i);
                    break;
                case Motif.Guard:
                    for (int i = 0; i < 6; i++) AddPart(SkillFx.Glow, i);
                    AddPart(SkillFx.Ring, 6);
                    break;
                case Motif.Summon:
                    pillar = SkillFx.Make("Pillar", SkillFx.Glow, p, 1f, SkillFx.A(c, 0f), "Effect", 3, transform);
                    rising = SkillParticles.Rising(transform, c, 0.5f, 20f, 1.6f, 0.09f);
                    break;
                case Motif.Nature:
                    rising = SkillParticles.Rising(transform, new Color(0.55f, 0.95f, 0.4f, 1f), 0.8f, 26f, 0.9f, 0.12f);
                    break;
                case Motif.Star:
                    for (int i = 0; i < 6; i++) AddPart(SkillFx.Glow, i);
                    break;
                case Motif.Volley:
                    for (int i = 0; i < 5; i++) AddPart(SkillFx.Glow, i);
                    break;
                case Motif.Mirror:
                    for (int i = 0; i < 2; i++) AddPart(SkillFx.Glow, i);
                    break;
            }
        }

        void AddPart(Sprite s, int i, string layer = "Effect", int order = 8)
        {
            SpriteRenderer sr = SkillFx.Make("Part", s, transform.position, 0.01f, SkillFx.A(c, 0f), layer, order, transform);
            parts.Add(sr);
            seeds.Add(i);
        }

        void Update()
        {
            if (ended || look == null) return;
            try { Tick(); }
            catch (System.Exception e)
            {
                Debug.LogWarning("スキルのため演出が途中で止まったので片付けます：" + e);
                Cancel();
            }
        }

        void Tick()
        {
            // ★ 2026-10-28：使い手が消えた（倒れた）・放つ合図が来ないまま時間が過ぎたら、自分で片付ける
            //   （敵が倒れると、敵に付いているスキルのコルーチンも止まり、Cancel が呼ばれずに残っていた）
            if ((hadFollow && (follow == null || !follow.gameObject.activeInHierarchy)) || t > d + 1.5f)
            {
                Cancel();
                return;
            }
            if (follow != null) transform.position = follow.position;
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / d);                 // 0 → 1
            float ease = 1f - (1f - k) * (1f - k);          // 早く立ち上がる
            Vector3 p = transform.position;
            Vector3 mid = p + Vector3.up * 0.3f;

            // アイコン：ぽんと出て、浮かびながら光を増す
            if (wobble > 0f) wobble -= Time.deltaTime;
            if (icon != null && halo != null)
            {
                float pop = EaseOutBack(Mathf.Clamp01(t / Mathf.Min(0.22f, d * 0.5f)));
                float s = (look.auto ? 0.55f : 0.68f) * pop;
                Vector3 ip = p + Vector3.up * (1.05f + 0.25f * ease + 0.05f * Mathf.Sin(t * 9f));
                if (wobble > 0f) ip += (Vector3)(Random.insideUnitCircle * 0.06f);   // ぶれ
                icon.transform.position = ip;
                halo.transform.position = ip;
                SkillFx.SetDiameter(icon, s);
                SkillFx.SetDiameter(halo, s * (1.9f + 0.3f * Mathf.Sin(t * 14f)));
                icon.color = SkillFx.A(Color.white, Mathf.Clamp01(pop));
                halo.color = SkillFx.A(c, 0.35f + 0.45f * k);
            }

            if (!lite && !look.plain) switch (look.motif)   // ★ 2026-12-14 短いためは魔法陣だけ
            {
                case Motif.Arcane:
                case Motif.Roar:
                case Motif.Quiet:
                {
                    float speed = look.motif == Motif.Roar ? 1.6f : 1f;
                    for (int i = 0; i < parts.Count; i++)
                    {
                        float u = Mathf.Repeat(k * speed * 1.3f - seeds[i] * 0.33f, 1f);
                        SkillFx.SetDiameter(parts[i], Mathf.Lerp(3.4f, 0.4f, u * u));
                        parts[i].transform.position = mid;
                        parts[i].color = SkillFx.A(c, 0.75f * Mathf.Sin(u * Mathf.PI) * Mathf.Clamp01(t * 6f));
                    }
                    break;
                }
                case Motif.Rally:
                {
                    // 魔法陣：4.6 → 1.1 に縮みながら、だんだん速く回る
                    float shrink = k * k * (3f - 2f * k);
                    float dia = Mathf.Lerp(4.6f, 1.1f, shrink);
                    for (int i = 0; i < 3; i++)
                    {
                        SpriteRenderer sr = parts[i];
                        sr.transform.position = p;
                        SkillFx.SetDiameter(sr, dia * (1f - 0.08f * i));
                        float spin = (60f + 900f * k * k) * (i % 2 == 0 ? 1f : -1.3f);
                        sr.transform.localRotation = Quaternion.Euler(0f, 0f, spin * t);
                        sr.color = SkillFx.A(Color.Lerp(c, Color.white, k * 0.6f), Mathf.Clamp01(t * 5f) * (0.55f + 0.4f * k));
                    }
                    // 光の筋：使い手から放射状に、ちらちら伸びる
                    for (int i = 3; i < parts.Count; i++)
                    {
                        SpriteRenderer sr = parts[i];
                        float a = (seeds[i] * 45f + t * 40f) * Mathf.Deg2Rad;
                        Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                        float len = (0.6f + 1.4f * k) * (0.7f + 0.3f * Mathf.Sin(t * 20f + seeds[i]));
                        sr.transform.position = mid + dir * (0.3f + len * 0.5f);
                        sr.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                        float native = Mathf.Max(0.001f, sr.sprite.bounds.size.x);
                        sr.transform.localScale = new Vector3(len / native, 0.09f / native, 1f);
                        sr.color = SkillFx.A(Color.Lerp(c, Color.white, 0.5f), 0.55f * k);
                    }
                    break;
                }
                case Motif.Holy:
                {
                    // 空から光の柱が降りてくる（上から伸びる）
                    float top = 6f, h = top * ease;
                    pillar.transform.position = p + Vector3.up * (top - h * 0.5f);
                    float native = Mathf.Max(0.001f, pillar.sprite.bounds.size.x);
                    float w = Mathf.Lerp(1.4f, 0.75f, k) * (look.auto ? 0.8f : 1f);
                    pillar.transform.localScale = new Vector3(w / native, Mathf.Max(0.01f, h) / native, 1f);
                    pillar.color = SkillFx.A(Color.Lerp(c, Color.white, 0.6f), 0.55f * ease);
                    break;
                }
                case Motif.Rage:
                case Motif.Dark:
                {
                    bool dark = look.motif == Motif.Dark;
                    float pulse = 1f + 0.18f * Mathf.Sin(t * (10f + 18f * k));
                    SkillFx.SetDiameter(aura, (1.4f + 1.2f * ease) * pulse);
                    aura.transform.position = mid;
                    aura.color = dark ? new Color(0.22f, 0.04f, 0.28f, 0.75f * ease) : SkillFx.A(c, 0.55f * ease);
                    if ((tick -= Time.deltaTime) <= 0f)
                    {
                        tick = dark ? 0.09f : 0.12f;
                        if (dark)
                        {
                            Vector2 r = Random.insideUnitCircle.normalized;
                            SkillFx.Beam(mid, mid + (Vector3)(r * Random.Range(1f, 1.8f)), new Color(0.75f, 0.35f, 1f, 0.8f), 0.12f, 0.07f);
                        }
                        else
                            SkillParticles.Burst(p + Vector3.down * 0.25f + (Vector3)(Random.insideUnitCircle * 0.4f), Dust, 5, 1.6f, 0.45f, 0.17f, -0.2f);
                    }
                    if (!look.enemy && (shakeTick -= Time.deltaTime) <= 0f && k > 0.4f)
                    {
                        shakeTick = 0.12f;
                        CameraShake.Shake(0.025f * k, 0.1f);
                    }
                    break;
                }
                case Motif.Wind:
                {
                    // 風の筋：周りを回りながら、だんだん速く・近く
                    float r = Mathf.Lerp(1.5f, 0.55f, ease);
                    for (int i = 0; i < parts.Count; i++)
                    {
                        SpriteRenderer sr = parts[i];
                        float a = (seeds[i] * 72f + (200f + 900f * k) * t) * Mathf.Deg2Rad;
                        Vector3 pos = mid + new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.75f, 0f) * r;
                        sr.transform.position = pos;
                        sr.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f);
                        float native = Mathf.Max(0.001f, sr.sprite.bounds.size.x);
                        sr.transform.localScale = new Vector3(0.9f / native, 0.07f / native, 1f);
                        sr.color = SkillFx.A(Color.Lerp(c, Color.white, 0.5f), 0.7f * Mathf.Clamp01(t * 5f));
                    }
                    break;
                }
                case Motif.Guard:
                {
                    // かけらが外から寄ってきて、殻（輪）になる
                    float r = Mathf.Lerp(2.6f, 0.95f, ease);
                    for (int i = 0; i < 6; i++)
                    {
                        SpriteRenderer sr = parts[i];
                        float a = (seeds[i] * 60f + 40f * t) * Mathf.Deg2Rad;
                        sr.transform.position = mid + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r;
                        SkillFx.SetDiameter(sr, 0.45f);
                        sr.color = SkillFx.A(Color.Lerp(c, Color.white, 0.4f), 0.85f * Mathf.Clamp01(t * 5f));
                    }
                    SpriteRenderer shell = parts[6];
                    shell.transform.position = mid;
                    SkillFx.SetDiameter(shell, 1.95f);
                    shell.color = SkillFx.A(c, 0.8f * Mathf.Clamp01((k - 0.55f) / 0.45f));
                    break;
                }
                case Motif.Summon:
                {
                    float h = 2.2f * ease;
                    pillar.transform.position = p + Vector3.up * (h * 0.5f);
                    float native = Mathf.Max(0.001f, pillar.sprite.bounds.size.x);
                    pillar.transform.localScale = new Vector3(0.9f / native, Mathf.Max(0.01f, h) / native, 1f);
                    pillar.color = SkillFx.A(c, 0.5f * ease);
                    break;
                }
                case Motif.Nature:
                {
                    // 足元から芽（短い光の線）が伸びる
                    if ((tick -= Time.deltaTime) <= 0f)
                    {
                        tick = 0.07f;
                        Vector3 b = p + (Vector3)(Random.insideUnitCircle * 0.9f) + Vector3.down * 0.2f;
                        SkillFx.Beam(b, b + Vector3.up * Random.Range(0.3f, 0.7f), new Color(0.5f, 0.95f, 0.4f, 0.85f), 0.3f, 0.07f);
                    }
                    break;
                }
                case Motif.Star:
                {
                    // 星の光が周りを回りながら、頭の上の一点へ集まる
                    Vector3 apex = p + Vector3.up * 1.7f;
                    for (int i = 0; i < parts.Count; i++)
                    {
                        SpriteRenderer sr = parts[i];
                        float a = (seeds[i] * 60f + 300f * t) * Mathf.Deg2Rad;
                        float r = Mathf.Lerp(1.6f, 0.05f, ease);
                        sr.transform.position = Vector3.Lerp(mid, apex, ease) + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r;
                        SkillFx.SetDiameter(sr, 0.35f + 0.15f * Mathf.Sin(t * 25f + seeds[i]));
                        sr.color = SkillFx.A(Color.Lerp(c, Color.white, 0.6f), 0.9f * Mathf.Clamp01(t * 5f));
                    }
                    break;
                }
                case Motif.Volley:
                {
                    // 光の矢が、使い手の上に扇に並んで現れ、狙う向きを向いて震える
                    Vector2 aim = look.aim.sqrMagnitude > 0.001f ? look.aim.normalized : Vector2.up;
                    float baseA = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
                    for (int i = 0; i < parts.Count; i++)
                    {
                        SpriteRenderer sr = parts[i];
                        float appear = Mathf.Clamp01((k - seeds[i] * 0.12f) / 0.25f);
                        float a = baseA + (seeds[i] - 2f) * 14f;
                        Vector3 dir = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), 0f);
                        Vector3 side = new Vector3(-dir.y, dir.x, 0f);
                        sr.transform.position = mid + dir * 0.9f + side * (seeds[i] - 2f) * 0.22f + (Vector3)(Random.insideUnitCircle * 0.02f * k);
                        sr.transform.localRotation = Quaternion.Euler(0f, 0f, a);
                        float native = Mathf.Max(0.001f, sr.sprite.bounds.size.x);
                        sr.transform.localScale = new Vector3(0.95f * appear / native + 0.001f, 0.08f / native, 1f);
                        sr.color = SkillFx.A(Color.Lerp(c, Color.white, 0.5f), 0.9f * appear);
                    }
                    break;
                }
                case Motif.Mirror:
                {
                    for (int i = 0; i < parts.Count; i++)
                    {
                        SpriteRenderer sr = parts[i];
                        float side = i == 0 ? -1f : 1f;
                        sr.transform.position = mid + new Vector3(side * Mathf.Lerp(2f, 0.1f, ease), 0f, 0f);
                        SkillFx.SetDiameter(sr, 1.1f);
                        sr.color = SkillFx.A(Color.Lerp(c, Color.white, 0.5f), 0.6f * Mathf.Clamp01(t * 4f));
                    }
                    break;
                }
            }
        }

        // ★ 2026-11-14 予告（ため）が延ばされた：ための時間を足す／魔法陣を一瞬ぶれさせる
        public void Extend(float seconds) { d += Mathf.Max(0f, seconds); }
        public void Wobble() { if (circleFx != null) circleFx.Wobble(); wobble = 0.25f; }
        float wobble;
        // ★ 2026-11-14 足元の魔法陣を呼び手に渡す（放った後も残して、自分で閉じる。黒羽の群れ）
        public MagicCircleFx DetachCircle() { MagicCircleFx c = circleFx; circleFx = null; return c; }

        // 放つ：ための飾りを片付けて、はじける
        public void Release()
        {
            if (ended) return;
            ended = true;
            Vector3 p = follow != null ? follow.position : transform.position;
            if (icon != null)
            {
                // アイコンは大きくなって光りながら消える
                SkillFx.Burst(icon.transform.position, icon.bounds.size.x, icon.bounds.size.x * 2.2f, SkillFx.A(Color.white, 0.9f), 0.25f, icon.sprite, "Effect", 14);
                SkillParticles.Burst(icon.transform.position, c, 14, 3f, 0.4f, 0.12f);
            }
            if (circleFx != null) circleFx.Close();
            if (rising != null) { var em = rising.emission; em.rateOverTime = 0f; rising.transform.SetParent(null, true); Destroy(rising.gameObject, 1.2f); }
            if (!look.plain) ReleaseFx(look, p, follow, lite);
            Destroy(gameObject);
        }

        // やめる（使い手が倒れた時など）
        public void Cancel()
        {
            if (ended) return;
            ended = true;
            if (circleFx != null) circleFx.Close();
            Destroy(gameObject);
        }

        static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
    }

    // ━━━ 魔法陣からせり上がる絵 ━━━
    public class Emerging : MonoBehaviour
    {
        public enum Reveal { Stretch, Rise }   // ★ 2026-11-14 Rise：足の線より下を隠して、下から上がる（幻猪）

        Transform body;
        SpriteRenderer sr;
        SpriteMask mask;
        Color color;
        float d, t, size, delay, height;
        bool jitter;
        Reveal reveal;
        MagicCircleFx circle;

        // 呼び手が足踏みなどを付ける時に使う
        public Transform Body => body;
        public SpriteRenderer Image => sr;
        public bool Done => t - delay >= d;
        // ★ 2026-11-14 段階的にせり上がる（3 なら 1/3 ずつ「どん・どん・どん」）。0 なら今まで通りなめらか
        public int steps;
        public System.Action<int> onStep;
        int lastStep = -1;

        public void Init(Sprite sprite, float size, Color color, float duration, bool flip, MagicCircleTextures.Style style)
            => Init(sprite, size, color, duration, flip, style, Reveal.Stretch, true, 0f, "Effect", 6);

        public void Init(Sprite sprite, float size, Color color, float duration, bool flip, MagicCircleTextures.Style? style,
                         Reveal reveal, bool jitter, float delay, string layer, int order)
        {
            this.color = color; d = Mathf.Max(0.15f, duration); this.size = size;
            this.reveal = reveal; this.jitter = jitter; this.delay = Mathf.Max(0f, delay);
            if (style.HasValue)
                circle = MagicCircleFx.Spawn(transform.position, size * 1.35f, SkillFx.A(Opaque(color), 0.85f), style.Value, d + this.delay + 0.4f,
                    null, unfold: Mathf.Min(0.25f, d * 0.5f));
            body = new GameObject("Body").transform;
            body.SetParent(transform, false);
            sr = SkillFx.Make("Sprite", sprite, transform.position, size, SkillFx.A(Color.white, 0f), layer, order, body);
            sr.flipX = flip;
            // 絵の下の端を、足元（この物の位置）に合わせる
            height = sr.bounds.size.y;
            sr.transform.localPosition = new Vector3(0f, height * 0.5f / Mathf.Max(0.0001f, body.lossyScale.y), 0f);
            if (reveal == Reveal.Rise)
            {
                // 足の線（この物の位置）より上だけ見える窓。絵はその下から上がってくる
                GameObject m = new GameObject("Mask");
                m.transform.SetParent(transform, false);
                m.transform.localPosition = new Vector3(0f, height * 1.5f, 0f);
                mask = m.AddComponent<SpriteMask>();
                mask.sprite = Square;
                m.transform.localScale = new Vector3(size * 2f, height * 3f, 1f);
                sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                sr.transform.localPosition = new Vector3(0f, -height * 0.5f, 0f);
            }
            else body.localScale = new Vector3(1f, 0.01f, 1f);
        }

        void Update()
        {
            t += Time.deltaTime;
            // ★ 2026-10-28：入れ替わりの合図（Vanish）が来ないまま（使い手が倒れたなど）時間が過ぎたら消える
            if (t > delay + d + 2.5f) { Vanish(); return; }
            if (t < delay) return;
            float k = Mathf.Clamp01((t - delay) / d);
            if (steps > 0)
            {
                // 段ごとに素早く上がって止まる
                float sk = k * steps;
                int step = Mathf.Min(steps, Mathf.FloorToInt(sk));
                float within = Mathf.Clamp01((sk - step) * 4f);
                k = Mathf.Min(1f, (step + within) / steps);
                if (step != lastStep) { lastStep = step; onStep?.Invoke(step); }
            }
            if (reveal == Reveal.Rise)
            {
                // 下から上がる（頭と背中のてっぺんから見え始める）。最後に少しだけ沈んで止まる
                float rise = 1f + 2.70158f * Mathf.Pow(k - 1f, 3f) + 1.70158f * Mathf.Pow(k - 1f, 2f);
                sr.transform.localPosition = new Vector3(0f, Mathf.Lerp(-height * 0.5f, height * 0.5f, rise), 0f);
                if (k >= 1f && mask != null) { sr.maskInteraction = SpriteMaskInteraction.None; Destroy(mask.gameObject); mask = null; }
            }
            else
            {
                float rise = 1f + 2.70158f * Mathf.Pow(k - 1f, 3f) + 1.70158f * Mathf.Pow(k - 1f, 2f);   // 少し行き過ぎる
                body.localScale = new Vector3(1f, Mathf.Max(0.01f, rise), 1f);
            }
            // 最後の3割は、足踏みのように小さく震える
            float jit = jitter && k > 0.7f ? Mathf.Sin(t * 60f) * 0.03f : 0f;
            body.localPosition = new Vector3(jit, 0f, 0f);
            // 出てくる時は白く光り、だんだん元の色に
            Color col = Color.Lerp(Color.white, color, Mathf.Clamp01(k * 1.4f));
            col.a = Mathf.Clamp01(k * 3f) * Mathf.Max(0.6f, color.a);
            sr.color = col;
            if (Random.value < 0.25f)
                SkillParticles.Burst(transform.position + (Vector3)(Random.insideUnitCircle * size * 0.4f), Dust, 3, 1.4f, 0.4f, 0.15f, -0.2f);
        }

        // 本物に入れ替わる（白く光って消える）
        public void Vanish()
        {
            if (sr != null)
                SkillFx.Burst(sr.bounds.center, size * 0.8f, size * 1.8f, SkillFx.A(Color.white, 0.8f), 0.2f, SkillFx.Glow, "Effect", 12);
            if (circle != null) circle.Close();
            Destroy(gameObject);
        }

        // ★ 2026-11-14 光らせずに絵を引き渡す（せり上がった幻猪がそのまま走る）。返した絵は呼び手の物になる
        public SpriteRenderer Handoff()
        {
            SpriteRenderer taken = sr;
            if (taken != null)
            {
                taken.maskInteraction = SpriteMaskInteraction.None;
                taken.color = color;
                taken.transform.SetParent(null, true);
            }
            sr = null;
            if (circle != null) circle.Close();
            Destroy(gameObject);
            return taken;
        }

        static UnityEngine.Sprite square;
        static UnityEngine.Sprite Square
        {
            get
            {
                if (square != null) return square;
                Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                Color32[] px = new Color32[16];
                for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
                tex.SetPixels32(px); tex.Apply();
                square = UnityEngine.Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
                return square;
            }
        }
    }

    // ━━━ コルーチンを動かす係（演出だけ。シーンを替えると消える）━━━
    class Runner : MonoBehaviour
    {
        static Runner instance;
        public static void Run(IEnumerator routine)
        {
            if (instance == null) instance = new GameObject("SkillCastFxRunner").AddComponent<Runner>();
            instance.StartCoroutine(routine);
        }
    }
}
