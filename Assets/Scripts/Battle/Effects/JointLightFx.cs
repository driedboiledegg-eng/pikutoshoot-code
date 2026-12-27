using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-27 村長の号令：石畳の目地を走る灯（docs/CHAPTER1_REWORK.md §36）
//   今出ている背景の絵から、暗い線（石と石の間）を読み取り、村長の足元からそこを伝って光らせる。大きな円は出さない
//   ため：足元の目地に、ゆっくり染みていく → Run：届く所まで一気に走り、かかった仲間の足元だけがともって残る → 消える
//   背景と同じ細かさ（1 ユニット 32 ドット）・同じ升目。背景の絵が無い面では、ひびの形に走る
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class JointLightFx : MonoBehaviour
{
    const int Ppu = 32; const float Seep = 3.4f, RunTime = 0.5f, Hold = 0.45f, Stay = 1.7f, Fade = 0.5f;
    int n; float reach, build, age, ranAt = -1f, closeAt = -1f, next;
    Color32[] ground, px; float[] far; int[] back; byte[] joint; bool ready, mapped;
    readonly HashSet<int> path = new HashSet<int>(); readonly List<Vector2> feet = new List<Vector2>(); List<Vector3> asked;
    Texture2D tex; SpriteRenderer sr;

    public static JointLightFx Spawn(Vector3 feet, float radius, float build)
    {
        JointLightFx f = new GameObject("JointLight").AddComponent<JointLightFx>(); f.reach = radius; f.build = Mathf.Max(0.3f, build); f.n = Mathf.CeilToInt(radius * 2f * Ppu / 2f) * 2;
        f.transform.position = StageScenery.SnapToGround(feet);
        f.px = new Color32[f.n * f.n]; f.ground = new Color32[f.n * f.n];
        f.tex = new Texture2D(f.n, f.n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        f.sr = f.gameObject.AddComponent<SpriteRenderer>(); f.sr.sprite = Sprite.Create(f.tex, new Rect(0, 0, f.n, f.n), new Vector2(0.5f, 0.5f), Ppu, 0, SpriteMeshType.FullRect); RenderLayers.Set(f.sr, "Shadow"); f.sr.sortingOrder = 2; f.sr.enabled = false;
        f.mapped = StageScenery.HasJoints; bool seen = StageScenery.ReadGround(f.transform.position, radius, f.ground, f.n);
        f.StartCoroutine(f.Trace(seen)); return f;
    }
    public void Run(List<Vector3> allies) { if (ranAt < 0f) { ranAt = age; asked = allies; } }
    public void Close() { if (closeAt < 0f) closeAt = age; }

    static readonly int[] DX = { 1, 1, 0, -1, -1, -1, 0, 1 }, DY = { 0, 1, 1, 1, 0, -1, -1, -1 };
    // 目地を探し、足元からの道のりを測る。重くならないよう、何コマかに分ける
    IEnumerator Trace(bool seen)
    {
        float[] lum = new float[n * n], mean = new float[n * n], sum = new float[(n + 1) * (n + 1)]; joint = new byte[n * n]; far = new float[n * n]; back = new int[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { int i = y * n + x; Color32 c = ground[i]; lum[i] = seen ? c.r * .35f + c.g * .5f + c.b * .15f : 128f; far[i] = 1e9f; back[i] = -1; }
        yield return null;
        for (int y = 0; y < n; y++) { float row = 0f; for (int x = 0; x < n; x++) { row += lum[y * n + x]; sum[(y + 1) * (n + 1) + x + 1] = sum[y * (n + 1) + x + 1] + row; } }
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            int a = Mathf.Max(0, x - 6), b = Mathf.Min(n, x + 7), c = Mathf.Max(0, y - 6), d = Mathf.Min(n, y + 7), i = y * n + x; mean[i] = (sum[d * (n + 1) + b] - sum[c * (n + 1) + b] - sum[d * (n + 1) + a] + sum[c * (n + 1) + a]) / ((b - a) * (d - c));
            joint[i] = !seen ? (byte)(Mathf.Abs(Mathf.PerlinNoise(x * .06f + 7f, y * .09f + 3f) - .5f) < .035f ? 2 : 0) : mapped ? (byte)(lum[i] > 127f ? 2 : 0) : Groove(lum, x, y, mean[i]);
        }
        yield return null; if (seen && !mapped) DropSpecks(14);
        yield return null;
        // 近い順に広げる（道のりを 0.5 ドットごとの棚に分けて、並べ替えの代わりにする）
        float most = reach * Ppu * 2.6f; List<int>[] shelf = new List<int>[(int)(most * 2f) + 40]; int start = (n / 2) * n + n / 2, work = 0; far[start] = 0f; shelf[0] = new List<int> { start };
        for (int s = 0; s < shelf.Length; s++)
        {
            if (shelf[s] == null) continue;
            for (int q = 0; q < shelf[s].Count; q++)
            {
                int i = shelf[s][q]; if ((int)(far[i] * 2f) != s) continue; int x = i % n, y = i / n;
                if (++work % 9000 == 0) yield return null;
                for (int d = 0; d < 8; d++)
                {
                    int ax = x + DX[d], ay = y + DY[d];
                    if (ax < 0 || ay < 0 || ax >= n || ay >= n) continue; int j = ay * n + ax; float step = (ax != x && ay != y ? 1.41f : 1f) * (joint[j] == 2 ? 1f : joint[j] == 1 ? 1.7f : 4.5f), g = far[i] + step; if (g >= far[j] || g >= most) continue;
                    far[j] = g; back[j] = i; int k = (int)(g * 2f); if (k >= shelf.Length) continue; if (shelf[k] == null) shelf[k] = new List<int>(); shelf[k].Add(j);
                }
            }
            shelf[s] = null;
        }
        ready = true;
    }
    // 目地＝両側の石より暗い、細い線（明るさの平均と比べると、暗い石の面まで拾ってしまう）
    static readonly int[] GX = { 3, 0, 2, 2 }, GY = { 0, 3, 2, -2 };
    byte Groove(float[] lum, int x, int y, float mean)
    {
        if (x < 3 || y < 3 || x >= n - 3 || y >= n - 3) return 0; float here = lum[y * n + x], best = 0f;
        for (int k = 0; k < 4; k++) best = Mathf.Max(best, Mathf.Min(lum[(y + GY[k]) * n + x + GX[k]], lum[(y - GY[k]) * n + x - GX[k]]) - here);
        best /= Mathf.Max(20f, mean); return best > .2f ? (byte)2 : best > .11f ? (byte)1 : (byte)0;
    }
    // 石の面の小さな傷（つながりの短い点）は光らせない
    void DropSpecks(int least)
    {
        bool[] seenAt = new bool[n * n]; List<int> group = new List<int>();
        for (int s = 0; s < n * n; s++)
        {
            if (joint[s] == 0 || seenAt[s]) continue; group.Clear(); group.Add(s); seenAt[s] = true;
            for (int q = 0; q < group.Count; q++) { int x = group[q] % n, y = group[q] / n; for (int d = 0; d < 8; d++) { int ax = x + DX[d], ay = y + DY[d]; if (ax < 0 || ay < 0 || ax >= n || ay >= n) continue; int j = ay * n + ax; if (joint[j] == 0 || seenAt[j]) continue; seenAt[j] = true; group.Add(j); } }
            if (group.Count < least) foreach (int i in group) joint[i] = 0;
        }
    }
    void Aim()
    {
        foreach (Vector3 a in asked)
        {
            Vector2 d = a - transform.position; int x = n / 2 + Mathf.RoundToInt(d.x * Ppu), y = n / 2 + Mathf.RoundToInt(d.y * Ppu); if (x < 2 || y < 2 || x >= n - 2 || y >= n - 2) continue;
            feet.Add(new Vector2(x, y)); for (int i = y * n + x, guard = 0; i >= 0 && guard < 4000; i = back[i], guard++) path.Add(i);
        }
        asked = null;
    }

    void Update()
    {
        age += Time.deltaTime;
        if (closeAt < 0f && ranAt >= 0f && age - ranAt > RunTime + Stay) Close();
        if (closeAt >= 0f && age - closeAt > Fade) { Destroy(gameObject); return; }
        if (!ready) return; if (asked != null) Aim();
        if (age < next) return; next = age + 1f / 20f; Paint();
    }
    static readonly Color32 Low = new Color32(122, 52, 24, 255), Mid = new Color32(196, 96, 38, 255), High = new Color32(246, 168, 88, 255);
    static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    void Paint()
    {
        float seep = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / build)) * Seep * Ppu, since = ranAt < 0f ? -1f : age - ranAt, front = since < 0f ? seep : Mathf.Lerp(Seep * Ppu, reach * Ppu * 1.7f, Mathf.Clamp01(since / RunTime));
        float gone = closeAt < 0f ? 1f : 1f - (age - closeAt) / Fade, rest = reach * Ppu, mid = n * 0.5f;
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            int i = y * n + x; px[i] = default; float d = far[i]; if (d > front) continue; bool on = path.Count > 0 && path.Contains(i); if (joint[i] == 0 && !on) continue;
            float rx = x - mid, ry = y - mid, r = Mathf.Sqrt(rx * rx + ry * ry); if (r > rest) continue;
            // 明るさ：進む先がいちばん明るく、通り過ぎた所は暗くなって消える。仲間への道と足元は残る
            float v = since < 0f ? 1.1f - d / Mathf.Max(1f, front) * 0.7f + (front - d < 6f ? 0.5f : 0f) : 1.7f - (front - d) / 110f - Mathf.Max(0f, since - RunTime - Hold) * 1.7f;
            if (on) v = Mathf.Max(v, 1.35f + 0.25f * Mathf.Sin(age * 9f - d * 0.12f));
            if (since >= 0f) foreach (Vector2 f in feet) { float fx = x - f.x, fy = (y - f.y) / 0.6f, q = Mathf.Sqrt(fx * fx + fy * fy); if (q < 30f && d <= front) v = Mathf.Max(v, 1.75f - q / 30f); }
            if (joint[i] == 1) v -= 0.45f;
            v *= Mathf.Clamp01(gone * 1.3f); if (v * 16f <= Bayer[(y & 3) * 4 + (x & 3)] * 0.5f + 1f) continue;
            Color32 c = v > 1.3f ? High : v > 0.75f ? Mid : Low; c.a = (byte)(v > 0.75f ? 235 : 190); px[i] = c;
        }
        tex.SetPixels32(px); tex.Apply(false, false); sr.enabled = true;
    }
    void OnDestroy() { if (sr != null && sr.sprite != null) Destroy(sr.sprite); if (tex != null) Destroy(tex); }
}
