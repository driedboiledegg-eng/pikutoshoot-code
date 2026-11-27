using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ UI の動きの部品（2026-11-26。docs/UI_REBUILD.md §3）
//
//   画面を作る側は 1 行で演出を足せる：
//     UiFx.Pop(icon.transform);                       … ぽんっと出る（手に入れた物・押した結果）
//     UiFx.Punch(goldText.transform);                 … 一瞬ふくらむ（数が変わった）
//     UiFx.CountTo(goldText, 100, 250);               … 数が増えていく
//     UiFx.SlideIn(rowRect, new Vector2(0, -40));     … ずれた所から入ってくる
//     UiFx.FadeIn(panel);                             … ふわっと出る
//     UiFx.Fly(layer, coin, fromWorld, toWorld, 48);  … 絵が飛んでいく（報酬が財布へ）
//     UiFx.Flash(image, Color.white);                 … 一瞬光る
//     UiFx.Stagger(rows);                             … 並んだ物が順番に出る
//   どれもポーズ中・倍速でも同じ速さ（UiFxRunner が時間を進める）。
//   同じ物に同じ動きを重ねて呼んでも、元の大きさ・場所は崩れない。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class UiFx
{
    const int ChScale = 1, ChPos = 2, ChFade = 3, ChCount = 4, ChColor = 5;

    // ── 緩急 ──
    public static float OutCubic(float t) { t = 1f - Mathf.Clamp01(t); return 1f - t * t * t; }
    public static float InCubic(float t) { t = Mathf.Clamp01(t); return t * t * t; }
    public static float InOut(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    public static float OutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        t = Mathf.Clamp01(t) - 1f;
        return 1f + c3 * t * t * t + c1 * t * t;
    }

    // 好きな動き：delay 秒待ってから dur 秒かけて apply(0→1)。owner が消えたら止まる
    public static void Run(float delay, float dur, Action<float> apply, Action done = null, UnityEngine.Object owner = null) =>
        UiFxRunner.Add(owner, 0L, delay, dur, apply, done);

    // 待ってから 1 回だけ呼ぶ
    public static void After(float delay, Action act, UnityEngine.Object owner = null) =>
        UiFxRunner.Add(owner, 0L, delay, 0.0001f, null, act);

    // ぽんっと出る：from 倍から少し行き過ぎて元の大きさへ。delay がある時は、始まるまで見えない
    public static void Pop(Transform t, float from = 0.6f, float dur = 0.22f, float delay = 0f)
    {
        if (t == null) return;
        long key = UiFxRunner.Key(t, ChScale);
        Vector3 rest = UiFxRunner.Rest(key, t.localScale);
        t.localScale = delay > 0f ? Vector3.zero : rest * from;
        UiFxRunner.Add(t, key, delay, dur,
            p => t.localScale = rest * Mathf.LerpUnclamped(from, 1f, OutBack(p)),
            () => t.localScale = rest);
    }

    // 一瞬ふくらんで戻る
    public static void Punch(Transform t, float amount = 0.12f, float dur = 0.18f)
    {
        if (t == null) return;
        long key = UiFxRunner.Key(t, ChScale);
        Vector3 rest = UiFxRunner.Rest(key, t.localScale);
        UiFxRunner.Add(t, key, 0f, dur,
            p => t.localScale = rest * (1f + amount * Mathf.Sin(p * Mathf.PI) * (1f - p * 0.3f)),
            () => t.localScale = rest);
    }

    // 小さくなって消える（終わったら done）
    public static void Shrink(Transform t, float dur = 0.14f, Action done = null)
    {
        if (t == null) return;
        long key = UiFxRunner.Key(t, ChScale);
        Vector3 rest = UiFxRunner.Rest(key, t.localScale);
        UiFxRunner.Add(t, key, 0f, dur,
            p => t.localScale = rest * (1f - InCubic(p)),
            done);
    }

    static CanvasGroup Group(GameObject go)
    {
        CanvasGroup g = go.GetComponent<CanvasGroup>();
        return g != null ? g : go.AddComponent<CanvasGroup>();
    }

    // ふわっと出る
    public static void FadeIn(GameObject go, float dur = 0.2f, float delay = 0f)
    {
        if (go == null) return;
        CanvasGroup g = Group(go);
        g.alpha = 0f;
        UiFxRunner.Add(go, UiFxRunner.Key(go, ChFade), delay, dur, p => g.alpha = OutCubic(p), () => g.alpha = 1f);
    }

    // ふわっと消える（destroy＝終わったら消す。false なら非表示にするだけ）
    public static void FadeOut(GameObject go, float dur = 0.2f, float delay = 0f, bool destroy = true, Action done = null)
    {
        if (go == null) return;
        CanvasGroup g = Group(go);
        float from = g.alpha;
        UiFxRunner.Add(go, UiFxRunner.Key(go, ChFade), delay, dur, p => g.alpha = from * (1f - InOut(p)), () =>
        {
            if (destroy) UnityEngine.Object.Destroy(go);
            else { go.SetActive(false); g.alpha = 1f; }
            done?.Invoke();
        });
    }

    // ずれた所から入ってくる（fromOffset＝始まりのずれ。画面の単位）
    public static void SlideIn(RectTransform rt, Vector2 fromOffset, float dur = 0.25f, float delay = 0f)
    {
        if (rt == null) return;
        long key = UiFxRunner.Key(rt, ChPos);
        Vector3 rest = UiFxRunner.Rest(key, rt.anchoredPosition);
        Vector2 home = rest;
        rt.anchoredPosition = home + fromOffset;
        UiFxRunner.Add(rt, key, delay, dur,
            p => rt.anchoredPosition = home + fromOffset * (1f - OutCubic(p)),
            () => rt.anchoredPosition = home);
    }

    // 左右に小さく震える（出来ない事を押した時）
    public static void Shake(RectTransform rt, float amount = 10f, float dur = 0.25f)
    {
        if (rt == null) return;
        long key = UiFxRunner.Key(rt, ChPos);
        Vector3 rest = UiFxRunner.Rest(key, rt.anchoredPosition);
        Vector2 home = rest;
        UiFxRunner.Add(rt, key, 0f, dur,
            p => rt.anchoredPosition = home + new Vector2(Mathf.Sin(p * Mathf.PI * 6f) * amount * (1f - p), 0f),
            () => rt.anchoredPosition = home);
    }

    // 数が増えて（減って）いく。終わりに一瞬ふくらむ
    public static void CountTo(TMP_Text label, int from, int to, float dur = 0.6f, Func<int, string> format = null, float delay = 0f, bool punch = true)
    {
        if (label == null) return;
        if (format == null) format = UITheme.FormatNumber;
        label.text = format(from);
        if (from == to) return;
        UiFxRunner.Add(label, UiFxRunner.Key(label, ChCount), delay, dur,
            p => label.text = format(Mathf.RoundToInt(Mathf.Lerp(from, to, OutCubic(p)))),
            () =>
            {
                label.text = format(to);
                if (punch) Punch(label.transform, 0.18f, 0.2f);
            });
    }

    // 一瞬その色に光って、元の色へ戻る
    public static void Flash(Graphic g, Color flash, float dur = 0.25f)
    {
        if (g == null) return;
        long key = UiFxRunner.Key(g, ChColor);
        Color c = g.color;
        Vector3 rest = UiFxRunner.Rest(key, new Vector3(c.r, c.g, c.b));
        Color home = new Color(rest.x, rest.y, rest.z, c.a);
        UiFxRunner.Add(g, key, 0f, dur,
            p => g.color = Color.Lerp(flash, home, OutCubic(p)),
            () => g.color = home);
    }

    // 絵が飛んでいく（報酬が財布へ・手に入れた物が装備のボタンへ）。弧を描いて飛び、着いたら onArrive
    //   layer＝絵を置く所（画面いっぱいの板）。fromWorld・toWorld は transform.position（世界の場所）
    public static void Fly(RectTransform layer, Sprite sprite, Vector3 fromWorld, Vector3 toWorld, float size,
        float dur = 0.5f, float delay = 0f, Action onArrive = null, Color? tint = null)
    {
        if (layer == null) { onArrive?.Invoke(); return; }
        GameObject obj = new GameObject("Fly", typeof(RectTransform));
        obj.transform.SetParent(layer, false);
        RectTransform rt = (RectTransform)obj.transform;
        rt.sizeDelta = new Vector2(size, size);
        Image img = obj.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.color = tint ?? Color.white;
        Vector3 a = layer.InverseTransformPoint(fromWorld);
        Vector3 b = layer.InverseTransformPoint(toWorld);
        a.z = 0f; b.z = 0f;
        // 弧の頂点：進む向きの横へずらす（毎回少し違う）
        Vector3 d = b - a;
        Vector3 side = new Vector3(-d.y, d.x, 0f).normalized;
        float bend = d.magnitude * UnityEngine.Random.Range(0.12f, 0.3f) * (UnityEngine.Random.value < 0.5f ? -1f : 1f);
        Vector3 mid = (a + b) * 0.5f + side * bend;
        rt.localPosition = a;
        rt.localScale = Vector3.zero;
        UiFxRunner.Add(obj, 0L, delay, dur, p =>
        {
            float e = InOut(p);
            Vector3 q = Vector3.Lerp(Vector3.Lerp(a, mid, e), Vector3.Lerp(mid, b, e), e);
            rt.localPosition = q;
            float s = p < 0.2f ? OutBack(p / 0.2f) : p > 0.8f ? Mathf.Lerp(1f, 0.55f, (p - 0.8f) / 0.2f) : 1f;
            rt.localScale = Vector3.one * s;
        }, () =>
        {
            UnityEngine.Object.Destroy(obj);
            onArrive?.Invoke();
        });
    }

    // 並んだ物が順番に、少し下から出てくる
    public static void Stagger(IList<Transform> items, float step = 0.04f, float startDelay = 0f)
    {
        if (items == null) return;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] == null) continue;
            Pop(items[i], 0.85f, 0.2f, startDelay + step * i + 0.0001f);
        }
    }

    // 画面の世界の場所（Fly の from・to に使う）
    public static Vector3 WorldOf(Component c) => c != null ? c.transform.position : Vector3.zero;
}
