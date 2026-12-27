using System;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-26 コードで描く敵の、近接の振りの残像（開発者「振り自体は残像みたいなのをつけて分かりやすく」）
//   ・振り：武器が通った所に、武器そのもののうすい残像と、風の帯を残す。突き：槍に沿った、尾の細い筋
//   ・振り抜くのは 0.05 秒ほどなので、絵と絵の間の武器の位置を埋めてから描く
//   ・敵と同じ細かさのドット。明るさは 3 段。光らせない（昔の斬撃の光る線は使わない）
//   ・見た目だけ。当たり・ダメージ・間は変えない
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SwingGhost : MonoBehaviour
{
    const int N = 224, MidX = 112, Foot = 170, OffX = MidX - CodeFigure.CenterX, OffY = Foot - CodeFigure.GroundY;   // 絵より広い紙（鍬の先が体の絵からはみ出しても切れない）
    const float Life = 0.32f, Every = 1f / 31f;

    struct Mark { public CodeFigure.Held at; public float born; }
    readonly List<Mark> marks = new List<Mark>();
    CodeFigure.Held last; bool has; float timer; bool blank = true;
    Texture2D texture; SpriteRenderer sr;
    static float[] heat; static Color32[] px;
    static Material plain;

    public static SwingGhost Attach(Transform body, float ppu)
    {
        GameObject o = new GameObject("SwingGhost"); o.transform.SetParent(body, false);
        SwingGhost g = o.AddComponent<SwingGhost>();
        g.texture = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        g.sr = o.AddComponent<SpriteRenderer>(); g.sr.enabled = false;
        g.sr.sprite = Sprite.Create(g.texture, new Rect(0, 0, N, N), new Vector2(MidX / (float)N, (N - Foot) / (float)N), ppu, 0, SpriteMeshType.FullRect);
        if (plain == null) { Shader s = Shader.Find("Sprites/Default"); if (s != null) plain = new Material(s); }
        if (plain != null) g.sr.sharedMaterial = plain;
        return g;
    }
    void OnDestroy() { if (sr != null && sr.sprite != null) Destroy(sr.sprite); if (texture != null) Destroy(texture); }

    // 体を描き直すたびに、武器の今の位置を渡す。swinging：振っている間だけ残す
    public void Feed(in CodeFigure.Held now, bool swinging)
    {
        if (now.paint == null) { has = false; return; }
        if (has && swinging && last.paint == now.paint)
        {
            now.Point(now.outD, now.outW, out double x, out double y); last.Point(now.outD, now.outW, out double u, out double v);
            double move = Math.Sqrt((x - u) * (x - u) + (y - v) * (y - v));
            if (move > 5)
            {
                int n = Math.Min(10, (int)(move / 5) + 1); if (marks.Count == 0) marks.Add(new Mark { at = last, born = Time.time - 0.05f });
                for (int i = 1; i <= n; i++) marks.Add(new Mark { at = CodeFigure.Held.Between(last, now, i / (double)n), born = Time.time - 0.05f * (1f - i / (float)n) });
            }
        }
        last = now; has = true;
    }

    public void Show(SpriteRenderer body)
    {
        marks.RemoveAll(m => Time.time - m.born > Life);
        if (marks.Count < 2 || !body.enabled) { sr.enabled = false; if (marks.Count < 2) blank = true; return; }
        sr.sortingLayerID = body.sortingLayerID; sr.sortingOrder = body.sortingOrder + 1; sr.color = new Color(1f, 1f, 1f, body.color.a); sr.enabled = true;
        timer += Time.deltaTime; if (!blank && timer < Every) return; timer = 0f; blank = false;
        watch.Restart();
        if (heat == null) { heat = new float[N * N]; px = new Color32[N * N]; }
        Array.Clear(heat, 0, heat.Length); Array.Clear(px, 0, px.Length); l = N; t = N; r = -1; b = -1;
        foreach (Mark m in marks) { Reach(m.at, m.at.inD, m.at.inW); Reach(m.at, m.at.outD, m.at.outW); }
        l = Math.Max(0, l); t = Math.Max(0, t); r = Math.Min(N - 1, r); b = Math.Min(N - 1, b);
        Paint();
        texture.SetPixels32(px); texture.Apply(false, false);
        watch.Stop(); double ms = watch.Elapsed.TotalMilliseconds; CostMs += ms; Drawn++; if (ms > PeakMs) PeakMs = ms;
    }
    static readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();
    public static double CostMs, PeakMs; public static int Drawn;   // 重さを測る

    // 描く範囲：刃が通った所のまわりだけ
    static int l, t, r, b;
    static void Reach(in CodeFigure.Held h, double d, double w)
    {
        h.Point(d, w, out double x, out double y); int m = h.thrust ? 26 : 3;
        l = Math.Min(l, (int)x + OffX - m); r = Math.Max(r, (int)x + OffX + m); t = Math.Min(t, (int)y + OffY - m); b = Math.Max(b, (int)y + OffY + m);
    }

    void Paint()
    {
        CodeFigure.Held old = marks[0].at, now = marks[marks.Count - 1].at;
        old.Point(now.outD, now.outW, out double ax, out double ay); now.Point(now.outD, now.outW, out double bx, out double by);
        double gone = Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
        float fresh = 1f - (Time.time - marks[marks.Count - 1].born) / Life;
        if (now.thrust)
        {
            if (gone < 4) return;
            // 突き：進んだ長さの倍ほどの筋が、槍の両わきと先に残る
            double L = gone * 1.5 + 14, al = Math.Sqrt(now.ax * now.ax + now.ay * now.ay); if (al < .15) return; double ux = (bx - ax) / gone, uy = (by - ay) / gone;
            for (int y = t; y <= b; y++) for (int x = l; x <= r; x++)
            {
                double X = x - OffX + .5 - bx, Y = y - OffY + .5 - by, d = -(X * ux + Y * uy), w = -X * uy + Y * ux; if (d < -1 || d > L) continue;
                double k = d / L, wide = 7.5 * Math.Min(1, (d + 2) / 9) * (1 - k * .55); if (Math.Abs(w) > wide) continue;
                double row = Math.Floor(w / 1.5), h = Math.Sin(row * 91.7) * 43758.5; h -= Math.Floor(h); if (h < .3 || k > .45 + h * .55) continue;   // 筋ごとに長さが違う
                heat[y * N + x] = (float)((1 - k * .7) * fresh);
            }
        }
        else
            for (int i = 0; i + 1 < marks.Count; i++)
            {
                CodeFigure.Held p = marks[i].at, q = marks[i + 1].at; float k = 1f - (Time.time - marks[i + 1].born) / Life; k *= .5f + .5f * (i + 1) / marks.Count;   // 振り始めほど、うすい
                p.Point(p.inD, p.inW, out double x0, out double y0); p.Point(p.outD, p.outW, out double x1, out double y1);
                q.Point(q.inD, q.inW, out double x2, out double y2); q.Point(q.outD, q.outW, out double x3, out double y3);
                Tri(x0, y0, x1, y1, x3, y3, 0, 1, 1, k); Tri(x0, y0, x3, y3, x2, y2, 0, 1, 0, k);
            }
        for (int y = t; y <= b; y++) for (int x = l; x <= r; x++)
        {
            float v = heat[y * N + x]; if (v < .14f) continue;
            px[(N - 1 - y) * N + x] = v > .55f ? new Color32(240, 232, 208, 228) : v > .32f ? new Color32(214, 198, 168, 182) : new Color32(178, 158, 134, 116);
        }
        // 武器そのものの残像：通った道の途中に 2 枚。古いほどうすい
        if (!now.thrust) for (int g = 0; g < 2; g++)
        {
            Mark m = marks[(int)((marks.Count - 1) * (.38f + .32f * g))]; float k = (1f - (Time.time - m.born) / Life) * (.5f + .3f * g); if (k < .12f) continue;
            byte alpha = (byte)(k > .5f ? 190 : k > .28f ? 130 : 76); Stamp(m.at, alpha);
        }
        Stamp(last, 0);   // 今の武器の上には重ねない
    }

    void Stamp(in CodeFigure.Held h, byte alpha)
    {
        double det = h.ax * h.by - h.ay * h.bx; if (Math.Abs(det) < .05) return;
        double l = 1e9, r = -1e9, t = 1e9, u = -1e9;
        for (int i = 0; i < 4; i++) { h.Point((i & 1) == 0 ? h.d0 : h.d1, (i & 2) == 0 ? h.w0 : h.w1, out double x, out double y); l = Math.Min(l, x); r = Math.Max(r, x); t = Math.Min(t, y); u = Math.Max(u, y); }
        for (int y = Math.Max(0, (int)t + OffY); y <= Math.Min(N - 1, (int)u + OffY + 1); y++) for (int x = Math.Max(0, (int)l + OffX); x <= Math.Min(N - 1, (int)r + OffX + 1); x++)
        {
            double X = x - OffX + .5 - h.x, Y = y - OffY + .5 - h.y;
            FolkArms.Ink c = h.paint((X * h.by - Y * h.bx) / det, (Y * h.ax - X * h.ay) / det, -.4, -.8); if (c.a == 0) continue;
            if (alpha == 0) { px[(N - 1 - y) * N + x] = default; continue; }
            px[(N - 1 - y) * N + x] = new Color32((byte)((c.r + 214) / 2), (byte)((c.g + 204) / 2), (byte)((c.b + 180) / 2), alpha);
        }
    }

    // 三角形を塗る。t＝刃の根元 0 〜 先 1（先ほど濃い）
    static void Tri(double ax, double ay, double bx, double by, double cx, double cy, double ta, double tb, double tc, float k)
    {
        ax += OffX; bx += OffX; cx += OffX; ay += OffY; by += OffY; cy += OffY;
        double det = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy); if (Math.Abs(det) < 1e-6) return;
        int x0 = Math.Max(0, (int)Math.Min(ax, Math.Min(bx, cx))), x1 = Math.Min(N - 1, (int)Math.Max(ax, Math.Max(bx, cx)) + 1), y0 = Math.Max(0, (int)Math.Min(ay, Math.Min(by, cy))), y1 = Math.Min(N - 1, (int)Math.Max(ay, Math.Max(by, cy)) + 1);
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
        {
            double u = ((by - cy) * (x + .5 - cx) + (cx - bx) * (y + .5 - cy)) / det, v = ((cy - ay) * (x + .5 - cx) + (ax - cx) * (y + .5 - cy)) / det, w = 1 - u - v;
            if (u < -.001 || v < -.001 || w < -.001) continue;
            float h = k * (float)(.12 + .88 * (u * ta + v * tb + w * tc)); int i = y * N + x; if (h > heat[i]) heat[i] = h;
        }
    }
}
