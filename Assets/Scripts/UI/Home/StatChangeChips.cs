using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ★ 装備を変えた時に、変わった数字だけを緑／赤の札で 2 秒出す（2026-11-19）。「攻撃力 +12」「守り −40」
//   HomeToast と同じ作り（自分の Canvas・画面の下）。知らせ（HomeToast）の上に並ぶ
public class StatChangeChips : MonoBehaviour
{
    const float Life = 2f, ChipH = 64f, Gap = 10f, MaxW = 960f;
    static StatChangeChips instance;
    RectTransform row;
    CanvasGroup group;
    float life;

    public static void Show(List<StatSnapshot.Change> changes)
    {
        if (changes == null || changes.Count == 0) return;
        if (instance == null)
        {
            GameObject g = new GameObject("StatChangeChips");
            Canvas c = g.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 461;
            CanvasScaler s = g.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1000f, 1920f);
            s.matchWidthOrHeight = 0.5f;
            instance = g.AddComponent<StatChangeChips>();
            instance.row = HomeKit.Rect(g.transform, "Row");
            instance.row.anchorMin = instance.row.anchorMax = new Vector2(0.5f, 0f);
            instance.row.pivot = new Vector2(0.5f, 0f);
            instance.row.anchoredPosition = new Vector2(0f, 430f);
            instance.group = instance.row.gameObject.AddComponent<CanvasGroup>();
            instance.group.blocksRaycasts = false; instance.group.interactable = false;
            DontDestroyOnLoad(g);
        }
        instance.Build(changes);
    }

    void Build(List<StatSnapshot.Change> changes)
    {
        for (int i = row.childCount - 1; i >= 0; i--) Destroy(row.GetChild(i).gameObject);
        float x = 0f;
        List<RectTransform> chips = new List<RectTransform>();
        foreach (StatSnapshot.Change ch in changes)
        {
            Image chip = HomeKit.Box(row, ch.good ? HomeKit.Good : HomeKit.Bad, "Chip");
            chip.raycastTarget = false;
            TextMeshProUGUI t = HomeKit.Text(chip.rectTransform, ch.text, 30f, HomeKit.Light, TextAlignmentOptions.Center, "Text", true);
            HomeKit.Fill(t.rectTransform);
            float w = Mathf.Max(120f, t.GetPreferredValues(ch.text).x + 36f);
            RectTransform cr = chip.rectTransform;
            cr.anchorMin = cr.anchorMax = new Vector2(0f, 0f);
            cr.pivot = new Vector2(0f, 0f);
            cr.anchoredPosition = new Vector2(x, 0f);
            cr.sizeDelta = new Vector2(w, ChipH);
            chips.Add(cr);
            x += w + Gap;
        }
        float total = Mathf.Max(0f, x - Gap);
        row.sizeDelta = new Vector2(total, ChipH);
        row.localScale = Vector3.one * (total > MaxW ? MaxW / total : 1f);   // 多くて入らない時は縮める
        life = Life;
        group.alpha = 1f;
    }

    void Update()
    {
        if (life <= 0f) return;
        life -= Time.unscaledDeltaTime;
        // 出た時に少し浮く・消える時に薄くなる
        float t = Life - life;
        float baseScale = row.sizeDelta.x > MaxW ? MaxW / row.sizeDelta.x : 1f;
        row.localScale = Vector3.one * baseScale * (t < 0.15f ? 1f + 0.12f * Mathf.Sin(t / 0.15f * Mathf.PI) : 1f);
        if (life < 0.3f) group.alpha = Mathf.Clamp01(life / 0.3f);
        if (life <= 0f) group.alpha = 0f;
    }
}
