using System.Collections.Generic;
using System.Diagnostics;
using Unity.Collections;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-25 コードで描いた絵の使い回し（docs/WORLD_DECISIONS.md「脅威度ごとの作り込み」）
//
// 1. 使い回す：同じ種類・同じ姿勢の絵は 1 枚だけ作り、何体いても同じ絵を出す（体のある所だけ切り出すので小さい）
// 2. 先に描く：戦闘が始まる時に、そのステージに出る敵のよく使う姿勢を少しずつ描いておく（WarmUp）
// 3. 順番をずらす：軽い敵（C・D）は 1 コマに描く枚数を決め、残りは次のコマへ回す（それまで前の姿勢のまま）
//    重い敵（S・A・B）は待たせない
// ・使っていない古い絵から捨てて、メモリを MaxBytes までに抑える
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class CodeFigureCache : MonoBehaviour
{
    public class Frame
    {
        public Texture2D texture, keep;
        public Sprite sprite;
        public Vector3 eye, eye2;      // 足元からの位置（ユニット）
        public int users, bytes;       // 今出している体の数
        public long usedAt;
    }

    const int MaxBytes = 16 * 1024 * 1024;   // 書き込みの多いボスは 1 体で約 9.5MB
    const int LightPerFrame = 2;       // 軽い敵を 1 コマに描く枚数
    const double WarmMs = 3.0;         // 先に描く時に 1 コマで使う時間

    static readonly Dictionary<(CodeFigure, long, float), Frame> frames = new Dictionary<(CodeFigure, long, float), Frame>();
    static readonly Queue<(CodeFigure, CodeFigure.Shot, float)> waiting = new Queue<(CodeFigure, CodeFigure.Shot, float)>();
    static readonly Stopwatch watch = new Stopwatch();
    static CodeFigureCache runner;
    static long clock;
    static int bytes, frameNow = -1, madeNow;
    static double msNow;

    // 重さの表示用（TakeReport で読むと 0 に戻る）
    static double sumMs, peakMs; static int sumMade, sumReused;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() { frames.Clear(); waiting.Clear(); bytes = 0; frameNow = -1; runner = null; }

    static void NextFrame()
    {
        if (frameNow == Time.frameCount) return;
        frameNow = Time.frameCount; madeNow = 0; msNow = 0;
    }

    // 姿勢の絵をもらう。順番待ちの時は null（前の絵のまま、次のコマでもう一度頼む）
    public static Frame Get(CodeFigure figure, in CodeFigure.Shot shot, float ppu, bool now)
    {
        NextFrame();
        var key = (figure, shot.Key(), ppu);
        if (frames.TryGetValue(key, out Frame f) && f.sprite != null) { f.usedAt = ++clock; sumReused++; return f; }
        if (!now && !figure.Heavy && madeNow >= LightPerFrame) return null;
        return Make(key, shot);
    }

    static Frame Make((CodeFigure, long, float) key, in CodeFigure.Shot shot)
    {
        if (frames.TryGetValue(key, out Frame old)) bytes -= old.bytes;   // 場面の切り替えで絵だけ消えていた時
        watch.Restart();
        CodeFigure figure = key.Item1; float ppu = key.Item3;
        figure.Draw(shot);
        figure.Bounds(out int x0, out int y0, out int w, out int h);   // 縁取りの分の余白も入っている
        Frame f = new Frame
        {
            texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp },
            keep = new Texture2D(w, h, TextureFormat.R8, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp },
            bytes = w * h * 5, usedAt = ++clock,
        };
        NativeArray<byte> color = f.texture.GetRawTextureData<byte>(), mask = f.keep.GetRawTextureData<byte>();
        for (int y = 0; y < h; y++)
        {
            int from = (y0 + y) * CodeFigure.W + x0;
            NativeArray<byte>.Copy(figure.Pixels, from * 4, color, y * w * 4, w * 4);
            NativeArray<byte>.Copy(figure.Keep, from, mask, y * w, w);
        }
        f.texture.Apply(false, true); f.keep.Apply(false, true);
        Vector2 feet = new Vector2((CodeFigure.CenterX - x0) / (float)w, (CodeFigure.H - CodeFigure.GroundY - y0) / (float)h);
        f.sprite = Sprite.Create(f.texture, new Rect(0, 0, w, h), feet, ppu, 0, SpriteMeshType.FullRect);
        f.eye = Point(figure.Eye, ppu); f.eye2 = Point(figure.Eye2, ppu);
        frames[key] = f;
        bytes += f.bytes;
        watch.Stop();
        double ms = watch.Elapsed.TotalMilliseconds;
        madeNow++; msNow += ms; sumMs += ms; sumMade++;
        if (msNow > peakMs) peakMs = msNow;
        Trim();
        return f;
    }

    static Vector3 Point(CodeFigure.P p, float ppu) => new Vector3((float)(p.x - CodeFigure.CenterX) / ppu, (float)(CodeFigure.GroundY - p.y) / ppu, 0f);

    // 多すぎる時は、誰も出していない一番古い絵から捨てる
    static void Trim()
    {
        while (bytes > MaxBytes)
        {
            bool found = false; var oldest = default((CodeFigure, long, float)); long at = long.MaxValue;
            foreach (var p in frames)
                if (p.Value.users <= 0 && p.Value.usedAt < at && p.Value.usedAt != clock) { at = p.Value.usedAt; oldest = p.Key; found = true; }
            if (!found) return;
            Frame f = frames[oldest];
            frames.Remove(oldest); bytes -= f.bytes;
            if (f.sprite != null) Destroy(f.sprite);
            if (f.texture != null) Destroy(f.texture);
            if (f.keep != null) Destroy(f.keep);
        }
    }

    // ─── 先に描く ───
    public static void WarmUp(CodeFigure figure, float ppu)
    {
        HashSet<long> seen = new HashSet<long>();
        foreach (CodeFigure.Input i in figure.CommonInputs())
        {
            CodeFigure.Shot shot = figure.Motion(i);
            long key = shot.Key();
            if (seen.Add(key) && !frames.ContainsKey((figure, key, ppu))) waiting.Enqueue((figure, shot, ppu));
        }
        if (runner == null && waiting.Count > 0) runner = new GameObject("CodeFigureCache").AddComponent<CodeFigureCache>();
    }

    void Update()
    {
        NextFrame();
        bool warmed = false;
        while (waiting.Count > 0 && (!warmed || msNow < WarmMs))
        {
            var (figure, shot, ppu) = waiting.Dequeue();
            var key = (figure, shot.Key(), ppu);
            if (frames.TryGetValue(key, out Frame f) && f.sprite != null) continue;
            Make(key, shot);
            warmed = true;
        }
        madeNow = 0;   // 先に描いた分は、戦闘中の枚数に数えない
        if (waiting.Count == 0) { runner = null; Destroy(gameObject); }
    }

    public static string TakeReport(int figuresOnScreen, int frameCount)
    {
        string s = $"コードの敵 {figuresOnScreen}体　平均 {sumMs / Mathf.Max(1, frameCount):0.00}ms・最大 {peakMs:0.0}ms　描いた {sumMade}／使い回し {sumReused}　絵 {frames.Count}枚 {bytes / 1048576f:0.0}MB";
        sumMs = peakMs = 0; sumMade = sumReused = 0;
        return s;
    }
}
