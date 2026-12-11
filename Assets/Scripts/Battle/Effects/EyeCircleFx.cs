using System.Collections.Generic;
using UnityEngine;

// ★ 2026-12-10 瞳の魔法陣（矢雨。開発者「プレイヤー・弓長を中心に展開」「大技感を出す動きと、分かりやすい発動」）
//   描く：外の輪（光のペンがなぞる）→ 内（瞳＝虹彩と瞳孔）→ 真ん中（まぶた 2 枚）の順に、段階的に描かれる
//   続く間：外の輪と瞳が回る。まぶた（葉の形の輪郭）2 枚は逆向きに回る
//   Cycle：2 枚のまぶたが回って重なり、目の形に見えた瞬間 → まばたきのようにつぶれる → 大きく開眼（白く光る）＝ onOpen（矢が降る）
//   地面に描く（"Shadow" の並び。使い手の足元）。使い手に付いていく。時間はふつうの時間
public class EyeCircleFx : MonoBehaviour
{
    const int Dots = 64;
    const float Px = 1f / 32f;

    SpriteRenderer outer, iris, pupil, lidA, lidB, glow;
    readonly List<SpriteRenderer> dots = new List<SpriteRenderer>();
    SpriteRenderer pen;
    Color color;
    float dia, drawTime, t;
    float outerAngle, irisAngle, theta, thetaSpeed = 50f;   // theta：まぶたの開き（A は -theta、B は +theta 回る。180 の倍数で重なる）
    Transform follow; Vector3 offset;
    bool closing; float closeT, closeTime;
    // まばたき
    bool cycling; float cycleT, cycleTime, thetaFrom, thetaTo; System.Action onOpen;
    float blinkT = -1f;   // 0〜：まばたきの進み
    float openPunch;       // 開眼の勢い（1 → 0）
    float spinBoost;       // 回りの勢い（開眼で上がって落ち着く）

    public static EyeCircleFx Spawn(Vector3 center, float diameter, Color color, float drawTime, Transform follow = null)
    {
        GameObject g = new GameObject("EyeCircle");
        g.transform.position = new Vector3(center.x, center.y, 0f);
        EyeCircleFx fx = g.AddComponent<EyeCircleFx>();
        fx.color = color; fx.dia = diameter; fx.drawTime = Mathf.Max(0.1f, drawTime);
        if (follow != null) { fx.follow = follow; fx.offset = g.transform.position - follow.position; }
        const string L = "Shadow";
        fx.glow = SkillFx.Make("Glow", SkillFx.Glow, g.transform.position, diameter * 1.1f, SkillFx.A(color, 0f), L, 1, g.transform);
        fx.outer = SkillFx.Make("Outer", MagicCircleTextures.Get(MagicCircleTextures.Style.Eye, MagicCircleTextures.Layer.Outer), g.transform.position, diameter, SkillFx.A(color, 0f), L, 2, g.transform);
        fx.iris = SkillFx.Make("Iris", MagicCircleTextures.Get(MagicCircleTextures.Style.EyeIris, MagicCircleTextures.Layer.Middle), g.transform.position, diameter, SkillFx.A(color, 0f), L, 3, g.transform);
        fx.pupil = SkillFx.Make("Pupil", MagicCircleTextures.Get(MagicCircleTextures.Style.Eye, MagicCircleTextures.Layer.Core), g.transform.position, diameter, SkillFx.A(color, 0f), L, 4, g.transform);
        fx.lidA = SkillFx.Make("LidA", MagicCircleTextures.Get(MagicCircleTextures.Style.EyeLid, MagicCircleTextures.Layer.Middle), g.transform.position, diameter, SkillFx.A(color, 0f), L, 5, g.transform);
        fx.lidB = SkillFx.Make("LidB", MagicCircleTextures.Get(MagicCircleTextures.Style.EyeLid, MagicCircleTextures.Layer.Middle), g.transform.position, diameter, SkillFx.A(color, 0f), L, 5, g.transform);
        fx.pen = SkillFx.Make("Pen", SkillFx.Square, g.transform.position, 4f * Px, Color.white, L, 8, g.transform);
        fx.theta = 70f;
        return fx;
    }

    public bool Busy => cycling || blinkT >= 0f;

    // まぶたを回して重ね → まばたき → 開眼（onOpen）。seconds：重なるまで
    public void Cycle(float seconds, System.Action open)
    {
        cycling = true; cycleT = 0f; cycleTime = Mathf.Max(0.08f, seconds);
        thetaFrom = theta;
        thetaTo = Mathf.Ceil((theta + 100f) / 180f) * 180f;   // 少なくとも 100 度は回って重なる
        onOpen = open;
    }
    public void Close(float seconds) { if (closing) return; closing = true; closeT = 0f; closeTime = Mathf.Max(0.05f, seconds); }

    void Update()
    {
        float dt = Time.deltaTime;
        t += dt;
        if (follow != null) transform.position = follow.position + offset;
        float k = Mathf.Clamp01(t / drawTime);
        float close = closing ? Mathf.Clamp01((closeT += dt) / closeTime) : 0f;
        float fade = 1f - close;
        float shrink = 1f - 0.4f * close;

        // ── 描く：外 0〜45%（ペン）→ 内 45〜70%（瞳）→ 真ん中 70〜100%（まぶた）──
        float outerK = Mathf.Clamp01(k / 0.45f);
        int want = Mathf.Min(Dots, Mathf.FloorToInt(Mathf.Clamp01(outerK / 0.85f) * Dots));
        while (dots.Count < want)
        {
            float a = dots.Count / (float)Dots * Mathf.PI * 2f;
            dots.Add(SkillFx.Make("Dot", SkillFx.Square, transform.position + new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f) * dia * 0.485f, 2f * Px, SkillFx.A(Color.Lerp(color, Color.white, 0.5f), 1f), "Shadow", 7, transform));
        }
        if (pen != null)
        {
            float pa = UiFx.InOut(Mathf.Clamp01(outerK / 0.85f)) * Mathf.PI * 2f;
            pen.transform.localPosition = new Vector3(Mathf.Sin(pa), Mathf.Cos(pa), 0f) * dia * 0.485f / Mathf.Max(0.0001f, transform.lossyScale.x);
            pen.color = new Color(1f, 1f, 1f, outerK < 1f ? 1f : 0f);
        }
        float dotA = Mathf.Clamp01(1f - (outerK - 0.85f) / 0.15f) * fade;
        foreach (SpriteRenderer d in dots) if (d != null) d.color = SkillFx.A(d.color, dotA);
        float outerVis = Mathf.Clamp01((outerK - 0.8f) / 0.2f);
        float irisK = Mathf.Clamp01((k - 0.45f) / 0.25f);
        float lidK = Mathf.Clamp01((k - 0.7f) / 0.3f);

        // ── 回る：外の輪と瞳は回り続ける（開眼の勢いで速まる）。まぶた 2 枚は逆向き ──
        spinBoost = Mathf.MoveTowards(spinBoost, 0f, dt * 1.5f);
        outerAngle += (35f + 300f * spinBoost) * dt;
        irisAngle -= (60f + 400f * spinBoost) * dt;
        if (cycling)
        {
            cycleT += dt;
            float c = Mathf.Clamp01(cycleT / cycleTime);
            theta = Mathf.Lerp(thetaFrom, thetaTo, c * c);   // だんだん速く回って重なる
            if (c >= 1f) { cycling = false; blinkT = 0f; }
        }
        else if (blinkT < 0f) theta += thetaSpeed * dt;

        // ── まばたき：つぶれる（0.08 秒）→ 一瞬閉じたまま（0.04 秒）→ 大きく開く（開いた瞬間に onOpen）──
        float lidOpen = lidK;   // 縦の開き（1 がふつう）
        float pupilSize = Mathf.Lerp(0.3f, 1f, irisK);
        if (blinkT >= 0f)
        {
            float prev = blinkT;
            blinkT += dt;
            if (blinkT < 0.08f) lidOpen = 1f - blinkT / 0.08f;
            else if (blinkT < 0.12f) lidOpen = 0.02f;
            else
            {
                if (prev < 0.12f)
                {
                    openPunch = 1f; spinBoost = 1f;
                    Vector3 p = transform.position;
                    SkillFx.Burst(p, dia * 0.3f, dia * 1.5f, SkillFx.A(Color.white, 0.95f), 0.25f, null, "Effect", 20);
                    SkillFx.Burst(p, dia * 0.5f, dia * 1.2f, SkillFx.A(color, 0.8f), 0.3f, SkillFx.Glow, "Effect", 19);
                    SkillParticles.Burst(p, color, 18, 3.5f, 0.4f, 0.08f);
                    System.Action o = onOpen; onOpen = null; o?.Invoke();
                }
                float ok = Mathf.Clamp01((blinkT - 0.12f) / 0.16f);
                lidOpen = Mathf.Lerp(0.02f, 1f, ok) + 0.45f * openPunch;   // 大きく見開く
                if (ok >= 1f) blinkT = -1f;
            }
            pupilSize *= blinkT >= 0f && blinkT < 0.12f ? 0.4f : 1f;
        }
        openPunch = Mathf.MoveTowards(openPunch, 0f, dt * 2.2f);
        pupilSize *= 1f + 0.5f * openPunch;   // 開いた瞬間、瞳孔が大きく開く

        float white = openPunch * 0.8f;
        Color Col(float a) => SkillFx.A(Color.Lerp(color, Color.white, white), color.a * a * fade);
        float D = dia * shrink;
        Place(outer, D, -outerAngle, 1f, Col(outerVis * (0.85f + 0.15f * Mathf.Sin(t * 5f))));
        Place(iris, D * Mathf.Lerp(0.6f, 1f, UiFx.OutBack(irisK)), irisAngle, 1f, Col(irisK));
        Place(pupil, D * pupilSize, 0f, 1f, Col(irisK));
        Place(lidA, D, -theta, Mathf.Max(0.02f, lidOpen), Col(lidK));
        Place(lidB, D, theta, Mathf.Max(0.02f, lidOpen), Col(lidK * 0.85f));
        if (glow != null) { glow.color = SkillFx.A(color, (0.15f + 0.4f * openPunch) * k * fade); SkillFx.SetDiameter(glow, D * 1.1f); }
        if (closing && close >= 1f) Destroy(gameObject);
    }

    // 回す角度 ang、縦の開き sy（まぶたは自分の向きの縦に縮む）
    static void Place(SpriteRenderer sr, float d, float ang, float sy, Color c)
    {
        if (sr == null) return;
        SkillFx.SetDiameter(sr, d);
        sr.transform.localScale = new Vector3(sr.transform.localScale.x, sr.transform.localScale.y * sy, 1f);
        sr.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
        sr.color = c;
    }
}
