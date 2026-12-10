using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ★ 2026-12-09 スキル発動の知らせの見た目と動き（SkillAnnounce が呼ぶ。自前の Canvas。時間はふつうの時間）
//   紋章：持ち主の頭の上にポン（白く光る・ドットが散る）→ 少し付いていく → カードのアイコンの所へ飛び込む
//   カード：自分は左（真ん中より少し上から上へ積む）、敵は右の真ん中より上（下へ積む。上から来る敵に重ならないように）。3 枚まで。1.1 秒見せて引っ込む
//   帯：画面を横切る。中は細く、重は太く。重は画面を暗くしてボスだけ明るく残す
//   ★ 2026-12-10 慣れたスキル（info.compact）は紋章とカードを 0.72 倍・カードは短く
public class SkillAnnounceView : MonoBehaviour
{
    const float CardW = 400f, CardH = 96f, Gap = 10f;
    const int MaxCards = 3;
    const float CardHold = 1.1f;
    const float CompactScale = 0.72f, CompactHold = 0.7f;

    static SkillAnnounceView inst;
    RectTransform root;

    class Card
    {
        public RectTransform rt, icon;
        public Image flash;
        public bool enemy;
        public float h;
        public float x, y, yGoal;
        public bool gone;
    }
    readonly List<Card> playerCards = new List<Card>();
    readonly List<Card> enemyCards = new List<Card>();

    public static SkillAnnounceView Get()
    {
        if (inst != null) return inst;
        GameObject g = new GameObject("SkillAnnounce");
        Canvas c = g.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 54;   // 戦闘の画面の上・HPが少ない時の知らせ（55）と Wave の演出（60）の下
        CanvasScaler sc = g.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1080f, 1920f);
        sc.matchWidthOrHeight = 0.5f;
        inst = g.AddComponent<SkillAnnounceView>();
        inst.root = (RectTransform)g.transform;
        return inst;
    }

    void OnDestroy() { if (inst == this) inst = null; }

    public void Show(SkillAnnounce.Info info)
    {
        if (info.tier == SkillAnnounce.Tier.Heavy) StartCoroutine(Band(info, true));
        else if (info.tier == SkillAnnounce.Tier.Medium) StartCoroutine(Band(info, false));
        Card card = AddCard(info);
        StartCoroutine(CardLife(card, info));
    }

    // ━━━ カード ━━━
    Card AddCard(SkillAnnounce.Info info)
    {
        List<Card> list = info.enemy ? enemyCards : playerCards;
        list.RemoveAll(c => c == null || c.rt == null);
        // 多すぎたら古い物から引っ込める
        for (int i = MaxCards - 1; i < list.Count; i++) list[i].gone = true;

        float k = info.compact ? CompactScale : 1f;
        float W = CardW * k, H = CardH * k;
        GameObject g = new GameObject("SkillCard", typeof(RectTransform));
        g.transform.SetParent(root, false);
        RectTransform rt = (RectTransform)g.transform;
        rt.sizeDelta = new Vector2(W, H);
        if (info.enemy) { rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.66f); rt.pivot = new Vector2(1f, 0.5f); }
        else { rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f); rt.pivot = new Vector2(0f, 0.5f); }

        Color rim = info.enemy ? SkillFx.WarnOrange : Opaque(info.color);
        Stretch(Pix.Box(rt, Pix.Shape.Frame, new Color(0.09f, 0.08f, 0.13f, 0.94f), "Bg").rectTransform);
        Stretch(Pix.Box(rt, Pix.Shape.OutlineThick, rim, "Rim").rectTransform);
        // 内側の色の帯（自分は左、敵は右）
        Image strip = Pix.Box(rt, Pix.Shape.Solid, rim, "Strip");
        RectTransform srt = strip.rectTransform;
        srt.anchorMin = new Vector2(info.enemy ? 1f : 0f, 0f); srt.anchorMax = new Vector2(info.enemy ? 1f : 0f, 1f);
        srt.pivot = new Vector2(info.enemy ? 1f : 0f, 0.5f);
        srt.sizeDelta = new Vector2(10f * k, -16f * k); srt.anchoredPosition = new Vector2((info.enemy ? -8f : 8f) * k, 0f);

        Image slot = Pix.Box(rt, Pix.Shape.Slot, Opaque(info.color), "IconSlot");
        RectTransform irt = slot.rectTransform;
        irt.anchorMin = irt.anchorMax = new Vector2(info.enemy ? 1f : 0f, 0.5f);
        irt.pivot = new Vector2(0.5f, 0.5f);
        irt.sizeDelta = new Vector2(78f, 78f) * k;
        irt.anchoredPosition = new Vector2((info.enemy ? -64f : 64f) * k, 0f);
        if (info.icon != null) Icon(irt, info.icon, 62f * k);

        TextMeshProUGUI tmp = Label(rt, info.name, 40f * k);
        RectTransform trt = tmp.rectTransform;
        trt.anchorMin = new Vector2(0f, 0f); trt.anchorMax = new Vector2(1f, 1f);
        trt.offsetMin = new Vector2((info.enemy ? 16f : 114f) * k, 6f * k);
        trt.offsetMax = new Vector2((info.enemy ? -114f : -16f) * k, -6f * k);
        tmp.alignment = info.enemy ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft;

        Image flash = Pix.Box(rt, Pix.Shape.Flat, new Color(1f, 1f, 1f, 0f), "Flash");
        Stretch(flash.rectTransform);

        Card card = new Card { rt = rt, icon = irt, flash = flash, enemy = info.enemy, h = H };
        card.x = info.enemy ? W + 40f : -W - 40f;
        list.Insert(0, card);
        Restack(list, true);
        card.y = card.yGoal;
        Place(card);
        return card;
    }

    void Restack(List<Card> list, bool _)
    {
        float off = 0f;
        foreach (Card c in list)
        {
            if (c == null || c.rt == null) continue;
            c.yGoal = c.enemy ? -off : 70f + off;
            off += c.h + Gap;
        }
    }

    void Place(Card c) { if (c.rt != null) c.rt.anchoredPosition = new Vector2(c.x, c.y); }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        foreach (List<Card> list in new[] { playerCards, enemyCards })
        {
            list.RemoveAll(c => c == null || c.rt == null);
            Restack(list, false);
            foreach (Card c in list)
            {
                c.y = Mathf.Lerp(c.y, c.yGoal, 1f - Mathf.Exp(-16f * dt));
                Place(c);
            }
        }
    }

    IEnumerator CardLife(Card card, SkillAnnounce.Info info)
    {
        float inX = card.enemy ? -16f : 16f, outX = card.x;
        bool emblem = info.caster != null && Camera.main != null;
        if (emblem) StartCoroutine(Emblem(info, card));
        // 紋章が飛び込む前に、カードを滑り込ませておく
        float wait = emblem ? 0.28f : 0f;
        for (float t = 0f; t < wait && !card.gone; t += Time.unscaledDeltaTime) yield return null;
        for (float t = 0f; t < 0.14f && card.rt != null; t += Time.unscaledDeltaTime)
        {
            card.x = Mathf.LerpUnclamped(outX, inX, UiFx.OutBack(t / 0.14f));
            yield return null;
        }
        card.x = inX;
        float hold = (emblem ? 0.25f : 0f) + (info.compact ? CompactHold : CardHold);
        for (float t = 0f; t < hold && !card.gone; t += Time.unscaledDeltaTime) yield return null;
        for (float t = 0f; t < 0.18f && card.rt != null; t += Time.unscaledDeltaTime)
        {
            card.x = Mathf.Lerp(inX, outX, UiFx.InCubic(t / 0.18f));
            yield return null;
        }
        if (card.rt != null) Destroy(card.rt.gameObject);
    }

    // ━━━ 紋章：持ち主の頭の上にポン → 付いていく → カードへ飛び込む ━━━
    IEnumerator Emblem(SkillAnnounce.Info info, Card card)
    {
        Transform caster = info.caster;
        Vector3 lastWorld = caster.position;
        GameObject g = new GameObject("SkillEmblem", typeof(RectTransform));
        g.transform.SetParent(root, false);
        RectTransform rt = (RectTransform)g.transform;
        float sz = info.compact ? CompactScale : 1f;
        rt.sizeDelta = new Vector2(150f, 150f) * sz;
        // 色の板（スキルの色）の上に暗い窓とアイコン。敵は縁が橙
        Stretch(Pix.Box(rt, Pix.Shape.Solid, info.enemy ? SkillFx.WarnOrange : Opaque(info.color), "Plate").rectTransform);
        Image win = Pix.Box(rt, Pix.Shape.Frame, new Color(0.08f, 0.07f, 0.12f, 0.95f), "Window");
        win.rectTransform.sizeDelta = new Vector2(122f, 122f) * sz;
        if (info.icon != null) Icon(rt, info.icon, 104f * sz);
        Image flash = Pix.Box(rt, Pix.Shape.Flat, Color.white, "Flash");
        Stretch(flash.rectTransform);
        // 自分は結晶の左上（カードの側）、敵は頭の上
        Vector3 offset = info.enemy ? new Vector3(0f, 1.1f, 0f) : new Vector3(-0.95f, 1.0f, 0f);

        Vector2 Head()
        {
            if (caster != null) lastWorld = caster.position;
            return WorldToCanvas(lastWorld + offset);
        }
        rt.anchoredPosition = Head();
        Dots(rt.anchoredPosition, Opaque(info.color));
        // ポン（0.14 秒で大きく出て戻る）・白い光が引く
        for (float t = 0f; t < 0.42f && rt != null; t += Time.unscaledDeltaTime)
        {
            rt.anchoredPosition = Head();
            float s = t < 0.14f ? UiFx.OutBack(t / 0.14f) * 1.25f : Mathf.Lerp(1.25f, 1f, Mathf.Clamp01((t - 0.14f) / 0.1f));
            rt.localScale = Vector3.one * s;
            flash.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - t / 0.18f));
            yield return null;
        }
        // カードのアイコンの所へ飛び込む（0.2 秒・小さくなる）
        Vector2 from = rt.anchoredPosition;
        for (float t = 0f; t < 0.2f && rt != null; t += Time.unscaledDeltaTime)
        {
            float k = UiFx.InOut(t / 0.2f);
            Vector2 to = card.icon != null ? (Vector2)root.InverseTransformPoint(card.icon.position) : from;
            Vector2 mid = (from + to) * 0.5f + new Vector2(0f, 90f);
            rt.anchoredPosition = Vector2.Lerp(Vector2.Lerp(from, mid, k), Vector2.Lerp(mid, to, k), k);
            rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.52f, k);
            yield return null;
        }
        Destroy(g);
        // 着いた：カードが白く光って少し跳ねる
        if (card.rt != null)
        {
            UiFx.Punch(card.rt, 0.08f, 0.16f);
            for (float t = 0f; t < 0.2f && card.flash != null; t += Time.unscaledDeltaTime)
            {
                card.flash.color = new Color(1f, 1f, 1f, 0.7f * (1f - t / 0.2f));
                yield return null;
            }
            if (card.flash != null) card.flash.color = new Color(1f, 1f, 1f, 0f);
        }
    }

    // 紋章が出た瞬間に散るドット
    void Dots(Vector2 at, Color c)
    {
        for (int i = 0; i < 8; i++)
        {
            float a = i / 8f * Mathf.PI * 2f + Random.value * 0.3f;
            Image d = Pix.Box(root, Pix.Shape.Flat, i % 2 == 0 ? c : Color.white, "Dot");
            d.rectTransform.sizeDelta = new Vector2(12f, 12f);
            d.rectTransform.anchoredPosition = at;
            Vector2 v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(110f, 170f);
            StartCoroutine(Fly(d, at, v));
        }
    }
    IEnumerator Fly(Image d, Vector2 at, Vector2 v)
    {
        for (float t = 0f; t < 0.3f && d != null; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.3f;
            d.rectTransform.anchoredPosition = at + v * UiFx.OutCubic(k);
            Color c = d.color; c.a = 1f - k; d.color = c;
            yield return null;
        }
        if (d != null) Destroy(d.gameObject);
    }

    // ━━━ 帯 ━━━
    IEnumerator Band(SkillAnnounce.Info info, bool heavy)
    {
        float h = heavy ? 190f : 128f;
        float y = heavy ? 0.63f : 0.67f;
        Color line = info.enemy ? SkillFx.WarnColor(Opaque(info.color)) : Opaque(info.color);

        object slowKey = null;
        if (heavy) { slowKey = new object(); SlowMotion.Request(slowKey, 0.05f); CameraShake.Shake(0.08f, 0.15f); }
        else if (info.slow) { slowKey = new object(); SlowMotion.Request(slowKey, 0.35f); }
        GameObject dark = null; List<SpriteRenderer> spot = null;
        if (heavy) Spotlight(info.boss, out dark, out spot);

        GameObject g = new GameObject(heavy ? "SkillBandHeavy" : "SkillBand", typeof(RectTransform));
        g.transform.SetParent(root, false);
        RectTransform rt = (RectTransform)g.transform;
        rt.anchorMin = new Vector2(0f, y); rt.anchorMax = new Vector2(1f, y);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(0f, h);
        Image bg = new GameObject("Bg", typeof(RectTransform)).AddComponent<Image>();
        bg.transform.SetParent(rt, false); bg.raycastTarget = false;
        bg.color = new Color(0.05f, 0.04f, 0.09f, heavy ? 0.88f : 0.8f);
        Stretch(bg.rectTransform);
        Bar(rt, line, 1f, heavy ? 8f : 6f);
        Bar(rt, line, 0f, heavy ? 8f : 6f);
        Bar(rt, new Color(1f, 1f, 1f, 0.7f), 1f, 2f, heavy ? -12f : -9f);
        Bar(rt, new Color(1f, 1f, 1f, 0.7f), 0f, 2f, heavy ? 12f : 9f);

        RectTransform content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
        content.SetParent(rt, false);
        content.anchorMin = content.anchorMax = new Vector2(0.5f, 0.5f);
        CanvasGroup cg = content.gameObject.AddComponent<CanvasGroup>();
        float iconSize = heavy ? 130f : 92f;
        TextMeshProUGUI tmp = Label(content, info.name, heavy ? 72f : 54f);
        float tw = Mathf.Min(760f, tmp.GetPreferredValues(info.name).x + 8f);
        float total = iconSize + 24f + tw;
        Image slot = Pix.Box(content, Pix.Shape.Slot, line, "IconSlot");
        slot.rectTransform.sizeDelta = new Vector2(iconSize, iconSize);
        slot.rectTransform.anchoredPosition = new Vector2(-total / 2f + iconSize / 2f, 0f);
        if (info.icon != null) Icon(slot.rectTransform, info.icon, iconSize * 0.8f);
        tmp.rectTransform.sizeDelta = new Vector2(tw, h);
        tmp.rectTransform.anchoredPosition = new Vector2(-total / 2f + iconSize + 24f + tw / 2f, 0f);
        tmp.alignment = TextAlignmentOptions.Midline;

        float hold = heavy ? 0.7f : 0.5f;
        for (float t = 0f; t < 0.09f; t += Time.unscaledDeltaTime)
        {
            rt.localScale = new Vector3(1f, UiFx.OutCubic(t / 0.09f), 1f);
            DarkAlpha(dark, spot, t / 0.09f);
            yield return null;
        }
        rt.localScale = Vector3.one;
        for (float t = 0f; t < hold; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.Clamp01(t / 0.16f);
            content.anchoredPosition = new Vector2(Mathf.Lerp(-280f, 0f, UiFx.OutCubic(k)), 0f);
            cg.alpha = k;
            if (slowKey != null && !heavy && t > 0.28f) { SlowMotion.Release(slowKey); slowKey = null; }
            if (slowKey != null && heavy && t > 0.45f) { SlowMotion.Release(slowKey); slowKey = null; }
            DarkAlpha(dark, spot, 1f);
            yield return null;
        }
        if (slowKey != null) { SlowMotion.Release(slowKey); slowKey = null; }
        for (float t = 0f; t < 0.14f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.14f;
            rt.localScale = new Vector3(1f, 1f - UiFx.InCubic(k), 1f);
            content.anchoredPosition = new Vector2(Mathf.Lerp(0f, 160f, k), 0f);
            DarkAlpha(dark, spot, 1f - k);
            yield return null;
        }
        Destroy(g);
        if (dark != null) Destroy(dark);
        if (spot != null) foreach (SpriteRenderer s in spot) if (s != null) Destroy(s.gameObject);
    }

    void Bar(RectTransform band, Color c, float edge, float thick, float offset = 0f)
    {
        Image b = new GameObject("Line", typeof(RectTransform)).AddComponent<Image>();
        b.transform.SetParent(band, false); b.raycastTarget = false; b.color = c;
        RectTransform r = b.rectTransform;
        r.anchorMin = new Vector2(0f, edge); r.anchorMax = new Vector2(1f, edge);
        r.pivot = new Vector2(0.5f, edge);
        r.sizeDelta = new Vector2(0f, thick);
        r.anchoredPosition = new Vector2(0f, offset);
    }

    // ━━━ 重：画面を暗くして、ボスだけ明るく残す（ボスの絵の写しを暗い板の上に置く）━━━
    void Spotlight(EnemyController boss, out GameObject dark, out List<SpriteRenderer> spot)
    {
        dark = null; spot = null;
        Camera cam = Camera.main;
        if (cam == null) return;
        dark = new GameObject("SkillHeavyDark");
        SpriteRenderer d = dark.AddComponent<SpriteRenderer>();
        d.sprite = SkillFx.Square;
        RenderLayers.Set(d, "Effect");
        d.sortingOrder = 850;
        d.color = new Color(0f, 0f, 0f, 0f);
        float hgt = cam.orthographicSize * 2f + 4f, wid = hgt * cam.aspect + 4f;
        Vector2 native = d.sprite.bounds.size;
        dark.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
        dark.transform.localScale = new Vector3(wid / native.x, hgt / native.y, 1f);
        spot = new List<SpriteRenderer>();
        if (boss == null) return;
        foreach (SpriteRenderer src in boss.GetComponentsInChildren<SpriteRenderer>())
        {
            if (src == null || !src.enabled || !src.gameObject.activeInHierarchy || src.sprite == null || src.color.a < 0.05f) continue;
            GameObject g = new GameObject("SkillHeavySpot");
            g.transform.position = src.transform.position;
            g.transform.rotation = src.transform.rotation;
            g.transform.localScale = src.transform.lossyScale;
            SpriteRenderer s = g.AddComponent<SpriteRenderer>();
            s.sprite = src.sprite; s.flipX = src.flipX; s.flipY = src.flipY;
            s.sharedMaterial = src.sharedMaterial;   // 色の付け方（輪郭・属性の色など）もそのまま
            s.color = src.color;
            RenderLayers.Set(s, "Effect");
            s.sortingOrder = 860 + Mathf.Clamp(src.sortingOrder, -10, 60);
            spot.Add(s);
        }
    }

    static void DarkAlpha(GameObject dark, List<SpriteRenderer> spot, float k)
    {
        if (dark == null) return;
        SpriteRenderer d = dark.GetComponent<SpriteRenderer>();
        d.color = new Color(0f, 0f, 0f, 0.65f * Mathf.Clamp01(k));
        if (spot != null) foreach (SpriteRenderer s in spot) if (s != null) { Color c = s.color; c.a = Mathf.Clamp01(k * 1.5f); s.color = c; }
    }

    // ━━━ 小物 ━━━
    Vector2 WorldToCanvas(Vector3 world)
    {
        Camera cam = Camera.main;
        if (cam == null) return Vector2.zero;
        // 画面の割合で置く（画面の大きさと Canvas の大きさが違っても合う）
        Vector3 vp = cam.WorldToViewportPoint(world);
        Rect r = root.rect;
        return new Vector2((vp.x - 0.5f) * r.width, (vp.y - 0.5f) * r.height);
    }

    static Color Opaque(Color c) { c.a = 1f; return c; }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
    }

    static void Icon(RectTransform parent, Sprite sp, float size)
    {
        Image i = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
        i.transform.SetParent(parent, false);
        i.sprite = sp; i.preserveAspect = true; i.raycastTarget = false;
        i.rectTransform.anchorMin = i.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        i.rectTransform.sizeDelta = new Vector2(size, size);
    }

    static TextMeshProUGUI Label(Transform parent, string text, float size)
    {
        TextMeshProUGUI t = new GameObject("Name", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.transform.SetParent(parent, false);
        if (GameFonts.Japanese != null) t.font = GameFonts.Japanese;
        t.text = text;
        t.fontSize = size;
        t.color = Color.white;
        t.outlineWidth = 0.22f;
        t.outlineColor = new Color32(20, 10, 30, 255);
        t.enableWordWrapping = false;
        t.overflowMode = TextOverflowModes.Ellipsis;
        t.raycastTarget = false;
        return t;
    }
}
