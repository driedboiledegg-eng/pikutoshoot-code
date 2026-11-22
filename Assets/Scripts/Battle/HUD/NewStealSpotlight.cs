using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 初めて奪った物の「大きな知らせ」（2026-11-22 強弱）
//
// 持っている物を奪った時は右下の帯だけ（控えめ）。初めての物の時だけ、
// 画面の上寄りのまん中に、物の絵を大きく出す：
//   ① 集まる：金のきらめきが外から中心へ集まる（0.2 秒）
//   ② 弾ける：絵が大きく飛び出し、白い光の輪・回る光の筋・きらめきが広がる。下に名前
//   ③ 余韻：光がゆっくり回って脈を打つ（0.9 秒）
//   ④ 収まる：絵が小さくなって右下（帯の方）へ飛んで消える
// 戦闘は止めない（unscaled の時間で動く）。続けて奪った時は 1 つずつ順に出す。
// 文字は物の名前だけ（説明の文は出さない）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class NewStealSpotlight : MonoBehaviour
{
    const int RayCount = 8, SparkCount = 14;
    const float GatherTime = 0.2f, PopTime = 0.28f, HoldTime = 0.9f, OutTime = 0.32f;
    const float IconSize = 170f;
    static readonly Color Gold = new Color(1f, 0.86f, 0.42f, 1f);

    static NewStealSpotlight instance;

    struct Item { public string name; public Sprite icon; public Color accent; }
    readonly Queue<Item> queue = new Queue<Item>();
    bool playing;

    RectTransform root, rayRoot, iconRect, nameRect;
    Image glow, ring, iconImage, seal, namePlate;
    TextMeshProUGUI nameText;
    readonly Image[] rays = new Image[RayCount];
    readonly Image[] sparks = new Image[SparkCount];
    readonly float[] sparkAngle = new float[SparkCount];
    readonly float[] sparkDist = new float[SparkCount];

    public static void Show(string itemName, Sprite icon, int rarity)
    {
        if (icon == null || string.IsNullOrEmpty(itemName)) return;
        Ensure();
        instance.queue.Enqueue(new Item
        {
            name = itemName, icon = icon,
            accent = ItemCardView.RarityColor(Mathf.Clamp(rarity, 0, 4)),
        });
        if (!instance.playing) instance.StartCoroutine(instance.Run());
    }

    static void Ensure()
    {
        if (instance != null) return;
        GameObject obj = new GameObject("NewStealSpotlight");
        DontDestroyOnLoad(obj);
        Canvas canvas = obj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 498;   // 帯（500）のすぐ下
        CanvasScaler scaler = obj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1000f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        instance = obj.AddComponent<NewStealSpotlight>();
        instance.Build();
    }

    void Build()
    {
        root = UITheme.NewRect("Spot", transform);
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.72f);
        root.pivot = new Vector2(0.5f, 0.5f);
        root.sizeDelta = Vector2.zero;

        glow = Part(root, GeneratedSprites.RadialGlow, "Glow", 520f, 520f);
        rayRoot = UITheme.NewRect("Rays", root);
        rayRoot.sizeDelta = Vector2.zero;
        for (int i = 0; i < RayCount; i++)
        {
            rays[i] = Part(rayRoot, GeneratedSprites.RadialGlow, "Ray", 30f, i % 2 == 0 ? 620f : 440f);
            rays[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, i * (180f / RayCount));
        }
        ring = Part(root, GeneratedSprites.RadialGlow, "Ring", 200f, 200f);
        for (int i = 0; i < SparkCount; i++)
            sparks[i] = Part(root, GeneratedSprites.Sparkle, "Spark", 40f, 40f);

        iconImage = Part(root, null, "Icon", IconSize, IconSize);
        iconImage.preserveAspect = true;
        iconRect = iconImage.rectTransform;
        seal = Part(iconRect, UIArt.Get("Loot/seal_new"), "Seal", 66f, 66f);
        seal.preserveAspect = true;
        seal.rectTransform.anchoredPosition = new Vector2(-IconSize * 0.46f, IconSize * 0.42f);
        seal.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 14f);

        namePlate = Part(root, GeneratedSprites.RoundedRect, "NamePlate", 460f, 62f);
        namePlate.type = Image.Type.Sliced;
        nameRect = namePlate.rectTransform;
        nameRect.anchoredPosition = new Vector2(0f, -IconSize * 0.5f - 58f);
        nameText = UITheme.NewText(nameRect, "", 36f, Color.white, TextAlignmentOptions.Center, "Name");
        UITheme.Stretch(nameText.rectTransform, 18f, 18f, 4f, 4f);
        nameText.enableAutoSizing = true;
        nameText.fontSizeMax = 36f; nameText.fontSizeMin = 20f;
        nameText.enableWordWrapping = false;

        root.gameObject.SetActive(false);
    }

    static Image Part(Transform parent, Sprite sprite, string name, float w, float h)
    {
        Image img = UIArt.Icon(parent, sprite, name);
        img.preserveAspect = false;
        RectTransform rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = Vector2.zero;
        return img;
    }

    IEnumerator Run()
    {
        playing = true;
        while (queue.Count > 0)
        {
            yield return Play(queue.Dequeue(), queue.Count > 0);
        }
        root.gameObject.SetActive(false);
        playing = false;
    }

    IEnumerator Play(Item item, bool hurry)
    {
        // ─── 用意 ───
        iconImage.sprite = item.icon;
        seal.enabled = seal.sprite != null;
        nameText.text = item.name;
        nameText.color = Color.Lerp(item.accent, Color.white, 0.35f);
        float nameW = Mathf.Clamp(nameText.GetPreferredValues(item.name, 2000f, 62f).x + 70f, 220f, 620f);
        nameRect.sizeDelta = new Vector2(nameW, 62f);
        for (int i = 0; i < SparkCount; i++)
        {
            sparkAngle[i] = (i + Random.value * 0.6f) * (360f / SparkCount);
            sparkDist[i] = Random.Range(190f, 330f);
        }
        root.anchoredPosition = Vector2.zero;
        root.localScale = Vector3.one;
        iconRect.anchoredPosition = Vector2.zero;
        iconRect.localScale = Vector3.zero;
        nameRect.localScale = Vector3.zero;
        SetA(iconImage, Color.white, 1f);
        SetA(seal, Color.white, 0f);
        SetA(glow, Gold, 0f); SetA(ring, Color.white, 0f);
        SetA(namePlate, new Color(0.06f, 0.05f, 0.1f), 0f);
        for (int i = 0; i < RayCount; i++) SetA(rays[i], Gold, 0f);
        root.gameObject.SetActive(true);

        // ─── ① 集まる ───
        float t = 0f;
        while (t < GatherTime)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / GatherTime);
            for (int i = 0; i < SparkCount; i++)
                PlaceSpark(i, Mathf.Lerp(sparkDist[i] * 1.3f, 20f, p * p), p, 0.7f + p * 0.5f, item.accent);
            SetA(glow, Gold, p * 0.35f);
            glow.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.3f, 0.5f, p);
            yield return null;
        }

        // ─── ② 弾ける ───
        t = 0f;
        while (t < PopTime)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / PopTime);
            float e = EaseOutBack(p);
            iconRect.localScale = Vector3.one * Mathf.LerpUnclamped(0.2f, 1f, e);
            ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.6f, 4.2f, 1f - (1f - p) * (1f - p));
            SetA(ring, Color.white, (1f - p) * 0.95f);
            glow.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.15f, e);
            SetA(glow, Color.Lerp(Gold, item.accent, 0.3f), Mathf.Lerp(0.35f, 0.8f, p));
            for (int i = 0; i < RayCount; i++)
            {
                rays[i].rectTransform.localScale = new Vector3(1f, Mathf.Lerp(0.1f, 1f, e), 1f);
                SetA(rays[i], Gold, p * 0.55f);
            }
            for (int i = 0; i < SparkCount; i++)
                PlaceSpark(i, Mathf.Lerp(20f, sparkDist[i], 1f - (1f - p) * (1f - p)), 1f, 1.3f - p * 0.4f, item.accent);
            nameRect.localScale = Vector3.one * Mathf.Clamp01(EaseOutBack(Mathf.Clamp01((t - 0.08f) / 0.2f)));
            SetA(namePlate, new Color(0.06f, 0.05f, 0.1f), p * 0.86f);
            SetA(seal, Color.white, p);
            seal.rectTransform.localScale = Vector3.one * Mathf.Lerp(2.2f, 1f, p);
            rayRoot.localRotation = Quaternion.Euler(0f, 0f, -t * 40f);
            yield return null;
        }
        iconRect.localScale = Vector3.one;
        nameRect.localScale = Vector3.one;
        SetA(ring, Color.white, 0f);

        // ─── ③ 余韻 ───
        float hold = hurry ? HoldTime * 0.45f : HoldTime;
        float h = 0f;
        while (h < hold)
        {
            h += Time.unscaledDeltaTime;
            float beat = 0.5f + 0.5f * Mathf.Sin(h * 9f);
            rayRoot.localRotation = Quaternion.Euler(0f, 0f, -(PopTime + h) * 40f);
            for (int i = 0; i < RayCount; i++) SetA(rays[i], Gold, 0.4f + 0.2f * beat);
            glow.rectTransform.localScale = Vector3.one * (1.15f + 0.06f * beat);
            iconRect.localScale = Vector3.one * (1f + 0.035f * beat);
            for (int i = 0; i < SparkCount; i++)
            {
                float tw = 0.5f + 0.5f * Mathf.Sin(h * 11f + i * 1.7f);
                PlaceSpark(i, sparkDist[i] + h * 26f, tw * Mathf.Clamp01(1.4f - h / hold), 0.6f + tw * 0.5f, item.accent);
            }
            yield return null;
        }

        // ─── ④ 収まる：右下（帯の方）へ ───
        Vector2 to = new Vector2(330f, -520f);
        t = 0f;
        while (t < OutTime)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / OutTime);
            float q = p * p;
            iconRect.anchoredPosition = new Vector2(to.x * q, to.y * q + Mathf.Sin(p * Mathf.PI) * 60f);
            iconRect.localScale = Vector3.one * Mathf.Lerp(1f, 0.3f, q);
            SetA(iconImage, Color.white, 1f - q);
            SetA(seal, Color.white, 1f - p);
            SetA(glow, Gold, (1f - p) * 0.8f);
            for (int i = 0; i < RayCount; i++) SetA(rays[i], Gold, (1f - p) * 0.5f);
            for (int i = 0; i < SparkCount; i++) SetA(sparks[i], Gold, 0f);
            nameRect.localScale = Vector3.one * (1f - q);
            SetA(namePlate, new Color(0.06f, 0.05f, 0.1f), (1f - p) * 0.86f);
            yield return null;
        }
        nameRect.localScale = Vector3.zero;
        iconRect.localScale = Vector3.zero;
    }

    void PlaceSpark(int i, float dist, float alpha, float scale, Color accent)
    {
        float a = sparkAngle[i] * Mathf.Deg2Rad;
        RectTransform rt = sparks[i].rectTransform;
        rt.anchoredPosition = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * dist;
        rt.localScale = Vector3.one * scale * (i % 3 == 0 ? 1.5f : 1f);
        SetA(sparks[i], i % 2 == 0 ? Gold : Color.Lerp(accent, Color.white, 0.5f), alpha);
    }

    static void SetA(Image img, Color c, float a)
    {
        c.a = Mathf.Clamp01(a);
        img.color = c;
    }

    static float EaseOutBack(float t)
    {
        const float c1 = 1.8f, c3 = c1 + 1f;
        float x = t - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }
}
