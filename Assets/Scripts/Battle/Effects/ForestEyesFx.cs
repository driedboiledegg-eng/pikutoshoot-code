using System.Collections.Generic;
using UnityEngine;

// ★ 2026-12-27 獣使いの笛に呼ばれて、森の闇にともる獣の目（docs/CHAPTER1_REWORK.md §37）
//   背景に元からある小さな目とまぎれないよう、ひと回り大きく、暗い縁を付ける。細く開く → 1 度まばたき → 獣が出て来る時に消える
public class ForestEyesFx : MonoBehaviour
{
    static readonly string[][] Art = {
        new[] { ".kkk.....kkk.", "kaaak...kaaak", ".kkk.....kkk." },
        new[] { ".kkkk...kkkk.", "kabbak.kabbak", "kbccbk.kbccbk", ".kkkk...kkkk." },
        new[] { "..kkk...kkk..", ".kbbbk.kbbbk.", "kbcccbkbcccbk", "kbcccbkbcccbk", ".kbbbk.kbbbk.", "..kkk...kkk.." } };
    static Sprite[] frames; SpriteRenderer sr; float age, delay, life, closeAt = -1f;

    public static ForestEyesFx Open(Vector3 at, float delay, float life)
    {
        ForestEyesFx f = new GameObject("ForestEyes").AddComponent<ForestEyesFx>(); f.delay = delay; f.life = life; f.transform.position = new Vector3(Mathf.Round(at.x * 48f) / 48f, Mathf.Round(at.y * 48f) / 48f, 0f);
        f.sr = f.gameObject.AddComponent<SpriteRenderer>(); RenderLayers.Set(f.sr, "Effect"); f.sr.sortingOrder = 5; f.sr.enabled = false; return f;
    }
    public void Close() { if (closeAt < 0f) closeAt = age; }
    void Update()
    {
        age += Time.unscaledTime < WildDots.RealUntil ? Time.unscaledDeltaTime : Time.deltaTime; float t = age - delay;
        if (t > life) Close(); if (closeAt >= 0f && age - closeAt > 0.16f || closeAt >= 0f && t < 0f) { Destroy(gameObject); return; }
        sr.enabled = t >= 0f; if (t < 0f) return;
        int k = closeAt >= 0f ? 0 : t < 0.1f ? 0 : t < 0.2f ? 1 : t > 0.62f && t < 0.7f ? 0 : t > 0.56f && t < 0.76f ? 1 : 2;
        if (frames == null || frames[0] == null) frames = Make(); sr.sprite = frames[k];
    }
    static Sprite[] Make()
    {
        Sprite[] s = new Sprite[Art.Length];
        for (int i = 0; i < Art.Length; i++)
        {
            string[] rows = Art[i]; int w = rows[0].Length, h = rows.Length; Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { char c = rows[y][x]; px[(h - 1 - y) * w + x] = c == 'k' ? new Color32(10, 10, 14, 235) : c == 'a' ? new Color32(150, 158, 128, 255) : c == 'b' ? new Color32(214, 220, 176, 255) : c == 'c' ? new Color32(255, 253, 232, 255) : default; }
            t.SetPixels32(px); t.Apply(false, true); s[i] = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 34f, 0, SpriteMeshType.FullRect); s[i].hideFlags = HideFlags.HideAndDontSave;
        }
        return s;
    }
}
