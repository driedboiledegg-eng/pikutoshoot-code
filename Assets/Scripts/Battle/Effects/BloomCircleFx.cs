using System.Collections.Generic;
using UnityEngine;

// ★ 2026-12-11 回復系の魔法陣（森の恵み。docs/MAGIC_CIRCLE_PLAN.md「回復＝降りてくる」。開発者 案 a）
//   描く：頭の上に小さく柔らかく、外（葉の冠）→ 中（蔓）→ 芯と花びらの順に描かれる。ゆっくり回る
//   Descend：ふわっと降りて（敵は回復させる仲間の足元へ弧を描いて飛び）、地面に着くと大きく広がる＝種を植えた所
//   Count：花びら（8 枚。時計のように上から）が 1 枚ずつ光っていく＝咲くまでの残り
//   Bloom：最後の花びらが光ると、花びらが大きく外へ開いて白く光り、光の柱が立ち、上から花びらが舞い落ちる → 葉になってほどけて上へ消える
//   Cancel：咲く前に相手が倒れた：花びらがしおれて落ち、薄れて消える
//   時間はふつうの時間
//   ★ 2026-12-11 魔法陣は体の後ろ（Shadow の層）に描く：敵や自機が魔法陣に隠れて見にくくならないように
//   ★ 2026-12-11 動き：花びらはつぼみのように閉じて出て、光るたびに 1 枚ずつ外へ開く。輪ごとゆっくり回り、咲く前ほど速くなる。
//     花びらは波のように順に息をして（伸び縮み・揺れ）、周りから光の粒が芯へ吸い込まれる（咲く前ほど多く）
public class BloomCircleFx : MonoBehaviour
{
    const int Petals = 8;
    Color color, petalColor;
    float dia, drawTime, t, spin;
    SpriteRenderer outer, middle, core, glow;
    readonly List<SpriteRenderer> petals = new List<SpriteRenderer>();
    readonly List<float> lit = new List<float>();   // 光った量（0〜1）
    readonly List<float> punch = new List<float>();
    // 降りる
    bool descending; float dT, dTime; Vector3 dFrom, dTo; float diaFrom, diaTo; bool arc; System.Action onLand;
    // 数える
    bool counting; float cT, cTime; int litCount;
    // 咲く・しおれる
    float bloomT = -1f, wiltT = -1f;
    float ring, gatherT;   // 花びらの輪の回り・光の粒を出す間
    bool landed;

    public static BloomCircleFx Spawn(Vector3 pos, float diameter, Color color, Color petalColor, float drawTime, bool plain, string layer = "Shadow", int order = 3)
    {
        GameObject g = new GameObject("BloomCircle");
        g.transform.position = new Vector3(pos.x, pos.y, 0f);
        BloomCircleFx fx = g.AddComponent<BloomCircleFx>();
        fx.color = color; fx.petalColor = petalColor; fx.dia = diameter; fx.drawTime = Mathf.Max(0.05f, drawTime);
        MagicCircleTextures.Style st = plain ? MagicCircleTextures.Style.LeafPlain : MagicCircleTextures.Style.Leaf;
        fx.glow = SkillFx.Make("Glow", SkillFx.Glow, g.transform.position, diameter * 1.1f, SkillFx.A(color, 0f), layer, order - 1, g.transform);
        fx.outer = SkillFx.Make("Outer", MagicCircleTextures.Get(st, MagicCircleTextures.Layer.Outer), g.transform.position, diameter, SkillFx.A(color, 0f), layer, order, g.transform);
        fx.middle = SkillFx.Make("Middle", MagicCircleTextures.Get(st, MagicCircleTextures.Layer.Middle), g.transform.position, diameter, SkillFx.A(color, 0f), layer, order + 1, g.transform);
        fx.core = SkillFx.Make("Core", MagicCircleTextures.Get(st, MagicCircleTextures.Layer.Core), g.transform.position, diameter, SkillFx.A(color, 0f), layer, order + 2, g.transform);
        for (int i = 0; i < Petals; i++)
        {
            SpriteRenderer p = SkillFx.Make("Petal", PetalSprite, g.transform.position, 0.2f, SkillFx.A(petalColor, 0f), layer, order + 3, g.transform);
            fx.petals.Add(p); fx.lit.Add(0f); fx.punch.Add(0f);
        }
        return fx;
    }

    public void Descend(Vector3 to, float toDiameter, float seconds, bool arcFlight, System.Action land)
    {
        descending = true; dT = 0f; dTime = Mathf.Max(0.05f, seconds); dFrom = transform.position; dTo = new Vector3(to.x, to.y, 0f);
        diaFrom = dia; diaTo = toDiameter; arc = arcFlight; onLand = land;
    }
    public void Count(float seconds) { counting = true; cT = 0f; cTime = Mathf.Max(0.1f, seconds); litCount = 0; }
    public void Bloom() { bloomT = 0f; counting = false; for (int i = 0; i < Petals; i++) lit[i] = 1f; Burst(); }
    public void Cancel() { wiltT = 0f; counting = false; }

    void Burst()
    {
        Vector3 p = transform.position;
        SkillFx.Burst(p, dia * 0.3f, dia * 1.4f, SkillFx.A(Color.white, 0.9f), 0.3f, null, "Effect", 15);
        SkillFx.Burst(p, dia * 0.6f, dia * 1.3f, SkillFx.A(color, 0.7f), 0.4f, SkillFx.Glow, "Effect", 14);
        // 光の柱（細く高く立って薄れる）
        SpriteRenderer pillar = SkillFx.Make("BloomPillar", SkillFx.Glow, p + Vector3.up * 1.0f, 1f, SkillFx.A(Color.Lerp(color, Color.white, 0.5f), 0.8f), "Effect", 16);
        Destroy(pillar.gameObject, 0.7f);   // ★ 2026-12-17 魔法陣が先に消えても残らないように（下の花びら・光の粒も同じ）
        StartCoroutine(Pillar(pillar));
        // 上から花びらが舞い落ちる
        for (int i = 0; i < 12; i++) StartCoroutine(FallingPetal(p + new Vector3(Random.Range(-dia * 0.5f, dia * 0.5f), Random.Range(1.2f, 2.2f), 0f), Random.Range(0f, 0.4f)));
    }

    System.Collections.IEnumerator Pillar(SpriteRenderer s)
    {
        float native = s.sprite.bounds.size.x;
        for (float k = 0f; k < 1f && s != null; k += Time.deltaTime / 0.6f)
        {
            s.transform.localScale = new Vector3(dia * 0.35f * (1f - 0.5f * k) / native, (1.2f + 2.2f * UiFx.OutCubic(k)) / native, 1f);
            s.transform.position = transform.position + Vector3.up * (0.6f + 1.1f * UiFx.OutCubic(k));
            s.color = SkillFx.A(s.color, 0.8f * (1f - k));
            yield return null;
        }
        if (s != null) Destroy(s.gameObject);
    }

    System.Collections.IEnumerator FallingPetal(Vector3 from, float delay)
    {
        for (float w = 0f; w < delay; w += Time.deltaTime) yield return null;
        SpriteRenderer p = SkillFx.Make("FallPetal", PetalSprite, from, 0.18f, SkillFx.A(petalColor, 0.95f), "Effect", 17);
        float life = Random.Range(0.9f, 1.3f), sway = Random.value * 6f, spinP = Random.Range(-200f, 200f);
        Destroy(p.gameObject, life + 0.1f);
        for (float k = 0f; k < 1f && p != null; k += Time.deltaTime / life)
        {
            p.transform.position = from + new Vector3(0.15f * Mathf.Sin(k * 9f + sway), -1.4f * k, 0f);
            p.transform.rotation = Quaternion.Euler(0f, 0f, spinP * k);
            p.color = SkillFx.A(petalColor, 0.95f * (1f - k * k));
            yield return null;
        }
        if (p != null) Destroy(p.gameObject);
    }

    // 周りから芯へ吸い込まれる光の粒（渦を巻いて入る）
    System.Collections.IEnumerator Mote(float progress)
    {
        float a0 = Random.value * Mathf.PI * 2f, r0 = dia * Random.Range(0.75f, 1.0f);
        Color c = Random.value < 0.5f ? petalColor : Color.Lerp(color, Color.white, 0.4f);
        SpriteRenderer m = SkillFx.Make("BloomMote", SkillFx.Square, transform.position, 2f / 32f * (Random.value < 0.3f ? 2f : 1f), SkillFx.A(c, 0f), "Shadow", 8);
        float life = Mathf.Lerp(0.7f, 0.45f, progress);
        Destroy(m.gameObject, life + 0.1f);
        for (float k = 0f; k < 1f && m != null; k += Time.deltaTime / life)
        {
            float e = k * k;
            float a = a0 + 2.2f * k;
            Vector3 p = transform.position + new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.6f, 0f) * r0 * (1f - e) + Vector3.up * 0.15f * Mathf.Sin(k * Mathf.PI);
            m.transform.position = new Vector3(Mathf.Round(p.x * 32f) / 32f, Mathf.Round(p.y * 32f) / 32f, 0f);
            m.color = SkillFx.A(c, 0.9f * Mathf.Sin(k * Mathf.PI));
            yield return null;
        }
        if (m != null) Destroy(m.gameObject);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        t += dt;
        float k = Mathf.Clamp01(t / drawTime);
        spin += dt;

        if (descending)
        {
            dT += dt;
            float d = Mathf.Clamp01(dT / dTime);
            float e = UiFx.InOut(d);
            Vector3 p = Vector3.Lerp(dFrom, dTo, e);
            if (arc) p += Vector3.up * 0.8f * Mathf.Sin(d * Mathf.PI);
            transform.position = p;
            dia = Mathf.Lerp(diaFrom, diaTo, e * e);
            if (d >= 1f)
            {
                descending = false; landed = true;
                // 着いた：土と光がぱっと散って、ふわっと広がる
                SkillFx.Burst(dTo, dia * 0.5f, dia * 1.15f, SkillFx.A(Color.Lerp(color, Color.white, 0.5f), 0.8f), 0.3f, null, "Shadow", 5);
                SkillParticles.Burst(dTo, new Color(0.6f, 0.5f, 0.3f, 0.8f), 10, 1.4f, 0.4f, 0.1f, -0.2f);
                System.Action l = onLand; onLand = null; l?.Invoke();
            }
        }
        if (counting)
        {
            cT += dt;
            int want = Mathf.Min(Petals, Mathf.FloorToInt(cT / cTime * Petals + 0.0001f));
            while (litCount < want)
            {
                punch[litCount] = 1f;
                SkillParticles.Burst(PetalPos(litCount, 1f), petalColor, 3, 0.8f, 0.3f, 0.06f, -0.3f);
                litCount++;
            }
            for (int i = 0; i < litCount; i++) lit[i] = Mathf.MoveTowards(lit[i], 1f, dt * 6f);
        }

        // 咲く・しおれる・閉じる
        float fade = 1f, open = 1f;
        if (bloomT >= 0f)
        {
            bloomT += dt;
            open = 1f + 0.6f * UiFx.OutBack(Mathf.Clamp01(bloomT / 0.25f));   // 花びらが大きく外へ開く
            fade = Mathf.Clamp01(1f - (bloomT - 0.8f) / 0.5f);
            if (bloomT > 0.8f && bloomT < 1.3f && Random.value < 0.4f) SkillParticles.Burst(transform.position + (Vector3)(Random.insideUnitCircle * dia * 0.4f), color, 1, 0.8f, 0.6f, 0.07f, -0.6f);   // 葉になってほどけて上へ
            // ★ 2026-12-17 見た目は 1.3 秒で消える。舞い落ちる花びら（最大 0.4＋1.3 秒）を最後まで動かしてから消す
            //   （前は 1.3 秒で消し、花びらがその場で止まって残っていた。2 章の面で 30 枚ほど）
            if (bloomT > 1.8f) { Destroy(gameObject); return; }
        }
        if (wiltT >= 0f)
        {
            wiltT += dt;
            fade = Mathf.Clamp01(1f - wiltT / 0.6f);
            if (wiltT > 1.3f) { Destroy(gameObject); return; }   // ★ 2026-12-17 吸い込まれる光の粒（最大 0.7 秒）を動かしきってから
        }

        float drawOuter = Mathf.Clamp01(k / 0.4f), drawMid = Mathf.Clamp01((k - 0.4f) / 0.3f), drawCore = Mathf.Clamp01((k - 0.7f) / 0.3f);
        float pulse = 0.88f + 0.12f * Mathf.Sin(t * (counting ? Mathf.Lerp(3f, 12f, cT / cTime) : 3f));
        Place(outer, dia * Mathf.Lerp(0.85f, 1f, UiFx.OutBack(drawOuter)), spin * 12f, SkillFx.A(Color.Lerp(Color.white, color, drawOuter), color.a * drawOuter * pulse * fade));
        Place(middle, dia * Mathf.Lerp(0.7f, 1f, UiFx.OutBack(drawMid)), -spin * 8f, SkillFx.A(Color.Lerp(Color.white, color, drawMid), color.a * drawMid * fade));
        Place(core, dia * Mathf.Lerp(0.5f, 1f, UiFx.OutBack(drawCore)), spin * 20f, SkillFx.A(color, color.a * drawCore * fade));
        if (glow != null) { SkillFx.SetDiameter(glow, dia * 1.1f); glow.color = SkillFx.A(color, (0.12f + 0.25f * (bloomT >= 0f ? 1f : 0f)) * k * fade); }

        // 咲く前ほど速く回る（数え始めは 25 度/秒 → 最後は 140 度/秒）
        float progress = counting ? Mathf.Clamp01(cT / cTime) : (bloomT >= 0f ? 1f : 0f);
        ring += dt * (bloomT >= 0f ? 60f : Mathf.Lerp(18f, 140f, progress * progress)) * (wiltT >= 0f ? 0.2f : 1f);
        if (counting && landed)
        {
            gatherT -= dt;
            if (gatherT <= 0f)
            {
                gatherT = Mathf.Lerp(0.16f, 0.04f, progress);
                StartCoroutine(Mote(progress));
            }
        }

        for (int i = 0; i < Petals; i++)
        {
            SpriteRenderer p = petals[i];
            punch[i] = Mathf.MoveTowards(punch[i], 0f, dt * 4f);
            float wilt = wiltT >= 0f ? wiltT / 0.6f : 0f;
            // つぼみ：光っていない花びらは芯の近くで小さく閉じ、光ると外へ開く
            float bud = Mathf.Lerp(0.55f, 1f, UiFx.OutBack(lit[i]));
            // 息：波が輪を回るように、順に伸び縮みして揺れる（咲く前ほど速く大きく）
            float wave = Mathf.Sin(t * Mathf.Lerp(4f, 11f, progress) - i * (Mathf.PI * 2f / Petals) * 2f);
            float breathe = 1f + Mathf.Lerp(0.05f, 0.12f, progress) * wave;
            p.transform.position = PetalPos(i, open * bud * breathe) + Vector3.down * 0.3f * wilt * wilt;
            float ang = PetalAngle(i);
            p.transform.rotation = Quaternion.Euler(0f, 0f, ang - 90f + 40f * wilt + 10f * wave * (1f - lit[i] * 0.5f));
            SkillFx.SetLongestSide(p, dia * 0.2f * Mathf.Lerp(0.7f, 1f, lit[i]) * (1f + 0.06f * wave) * (1f + 0.5f * punch[i]) * (bloomT >= 0f ? open : 1f));
            float a = drawCore * Mathf.Lerp(0.3f, 1f, lit[i]) * fade;
            p.color = SkillFx.A(Color.Lerp(Color.Lerp(color, petalColor, lit[i]), Color.white, punch[i] * 0.7f), a);
        }
    }

    float PetalAngle(int i) => 90f - i * 360f / Petals - ring;

    Vector3 PetalPos(int i, float open)
    {
        float ang = PetalAngle(i) * Mathf.Deg2Rad;
        return transform.position + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * dia * 0.27f * open;
    }

    static void Place(SpriteRenderer sr, float d, float ang, Color c)
    {
        if (sr == null) return;
        SkillFx.SetDiameter(sr, d);
        sr.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
        sr.color = c;
    }

    public static Sprite Teardrop => PetalSprite;   // しずくの形（朝露の祈りのしずくにも使う）

    // 花びらの絵（上が先。白で描き、色は SpriteRenderer で付ける）
    static Sprite petalSprite;
    static Sprite PetalSprite
    {
        get
        {
            if (petalSprite != null) return petalSprite;
            const int W = 9, H = 14;
            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Color clear = new Color(1f, 1f, 1f, 0f);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    // 下が丸く、上がとがるしずくの形
                    float v = y / (float)(H - 1);
                    float half = (W / 2f) * Mathf.Sin(Mathf.PI * Mathf.Pow(1f - v, 0.75f)) * (v < 0.15f ? Mathf.Lerp(0.6f, 1f, v / 0.15f) : 1f);
                    float dx = Mathf.Abs(x - (W - 1) / 2f);
                    bool inside = dx <= half;
                    bool edge = inside && (dx > half - 1.2f || y == 0);
                    tex.SetPixel(x, y, !inside ? clear : edge ? new Color(1f, 1f, 1f, 1f) : new Color(1f, 1f, 1f, 0.75f));
                }
            tex.Apply();
            petalSprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.3f), 32f);
            petalSprite.name = "BloomPetal";
            return petalSprite;
        }
    }
}
