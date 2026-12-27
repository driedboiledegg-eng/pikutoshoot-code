using System.Collections.Generic;
using UnityEngine;

// ★ 2026-12-27 獣使いの笛：音が届いた所の草と落ち葉が、足元から外へ波のように伏せる（docs/CHAPTER1_REWORK.md §37）
//   今出ている背景の絵を読み、波の所だけ外へずらして描き直す（伏せる側は明るく、起きる側は暗い）。骨・石（赤みのある所）は動かさない
//   背景と同じ細かさ（1 ユニット 32 ドット）。背景の絵が無い面では何も描かない（葉だけが舞う）
public class GrassWaveFx : MonoBehaviour
{
    const int Ppu = 32; const float Flat = 0.6f;   // 俯瞰なので縦は 6 割
    class Wave { public float at, power, reach, wide; }
    readonly List<Wave> waves = new List<Wave>();
    int n; float age, next, endAt; bool seen, blank = true; Color32[] ground, px; Texture2D tex; SpriteRenderer sr;

    public static GrassWaveFx Spawn(Vector3 feet, float radius)
    {
        GrassWaveFx f = new GameObject("GrassWave").AddComponent<GrassWaveFx>(); f.n = Mathf.CeilToInt(radius * Ppu) * 2; f.transform.position = StageScenery.SnapToGround(feet);
        f.px = new Color32[f.n * f.n]; f.ground = new Color32[f.n * f.n]; f.seen = !StageScenery.HasJoints && StageScenery.ReadGround(f.transform.position, radius, f.ground, f.n);
        f.tex = new Texture2D(f.n, f.n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        f.sr = f.gameObject.AddComponent<SpriteRenderer>(); f.sr.sprite = Sprite.Create(f.tex, new Rect(0, 0, f.n, f.n), new Vector2(0.5f, 0.5f), Ppu, 0, SpriteMeshType.FullRect); RenderLayers.Set(f.sr, "Shadow"); f.sr.sortingOrder = -2; f.sr.enabled = false;
        f.endAt = 6f; return f;
    }
    // 1 節ごとに 1 つ。power：草が動くドット、reach：届く所（ユニット）
    public void Beat(float power, float reach) { waves.Add(new Wave { at = age, power = power, reach = reach, wide = 14f + power * 5f }); endAt = age + 4f; }
    public void Close() { endAt = Mathf.Min(endAt, age + 0.3f); }

    void Update()
    {
        age += Time.unscaledTime < WildDots.RealUntil ? Time.unscaledDeltaTime : Time.deltaTime;
        if (age > endAt) { Destroy(gameObject); return; }
        if (!seen || age < next) return; next = age + 1f / 24f; Paint();
    }
    void Paint()
    {
        bool any = false; foreach (Wave w in waves) if (age - w.at < Life(w)) any = true;
        if (!any) { if (!blank) { blank = true; sr.enabled = false; } return; }
        blank = false; float mid = n * 0.5f, fade = Mathf.Clamp01((endAt - age) / 0.3f);
        System.Array.Clear(px, 0, px.Length);
        foreach (Wave w in waves)
        {
            float since = age - w.at; if (since >= Life(w)) continue;
            float front = Front(since) * Ppu, inner = Mathf.Max(0f, front - w.wide), left = Mathf.Clamp01(1.25f - front / (w.reach * Ppu)) * fade; int top = Mathf.Min(n - 1, (int)(mid + front * Flat) + 1);
            for (int y = Mathf.Max(0, (int)(mid - front * Flat) - 1); y <= top; y++)
            {
                float dy = (y - mid) / Flat, dy2 = dy * dy; if (dy2 > front * front) continue;
                int far = (int)Mathf.Sqrt(front * front - dy2), hole = dy2 < inner * inner ? (int)Mathf.Sqrt(inner * inner - dy2) : 0;
                for (int s = -1; s <= 1; s += 2) for (int d = hole; d <= far; d++)
                {
                    int x = (int)mid + s * d; if (x < 0 || x >= n || s > 0 && d == 0) continue; int i = y * n + x; if (!Grass(ground[i])) continue;
                    float q = Mathf.Sqrt(dy2 + d * d), k = (front - q - 9f * Ragged(s * d, dy)) / w.wide; if (k < 0f || k > 1f) continue;
                    float blade = 0.75f + 0.25f * (((x * 7 + y * 13) >> 1) & 3) / 3f, lean = Mathf.Sin(k * Mathf.PI) * w.power * left; if (lean < 0.6f) continue; lean *= blade;
                    float ux = s * d / Mathf.Max(1f, q), uy = dy / Mathf.Max(1f, q) * Flat; int ax = Mathf.Clamp(x - Mathf.RoundToInt(ux * lean), 0, n - 1), ay = Mathf.Clamp(y - Mathf.RoundToInt(uy * lean), 0, n - 1);
                    Color32 c = ground[ay * n + ax]; if (c.a == 0) continue; float lit = k < 0.45f ? 1f + 0.05f * lean : 1f - 0.05f * lean;
                    px[i] = new Color32((byte)Mathf.Min(255f, c.r * lit + (k < 0.45f ? 2f * lean : 0f)), (byte)Mathf.Min(255f, c.g * lit + (k < 0.45f ? 4.5f * lean : 0f)), (byte)Mathf.Min(255f, c.b * lit), 255);
                }
            }
        }
        tex.SetPixels32(px); tex.Apply(false, false); sr.enabled = true;
    }
    static bool Grass(Color32 c) => c.a > 0 && c.g > c.r + 5 && c.g > c.b + 2;   // 緑の所だけ（灰色の土・骨・石は動かさない）
    static float Ragged(float x, float y) { float a = Mathf.Atan2(y, x); return 0.5f + 0.25f * Mathf.Sin(a * 9f + 1f) + 0.25f * Mathf.Sin(a * 23f + 2f); }   // 波の先をそろえない（輪に見えないように）
    static float Front(float t) => 0.35f + 5.2f * t;              // 音の広がる速さ（ユニット）
    static float Life(Wave w) => (w.reach + w.wide / Ppu) / 5.2f + 0.05f;
    void OnDestroy() { if (sr != null && sr.sprite != null) Destroy(sr.sprite); if (tex != null) Destroy(tex); }
}
