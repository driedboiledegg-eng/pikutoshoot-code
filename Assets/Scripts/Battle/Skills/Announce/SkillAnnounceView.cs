using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ★ スキル発動の知らせの見た目と動き（SkillAnnounce が呼ぶ。自前の Canvas。時間はふつうの時間）
//   2026-12-10 カードと帯をやめて、ふだん見ている所で見せる（開発者「通知というより、自然にわかりやすく」）
//   自分：下の枠（自動の印）が光って輪が広がる → 光の筋が弧を描いて自機へ → 自機がスキルの色に光る（輪・光・色の写し）
//   敵：構えの間、縁がスキルの色に脈打つ。頭の上に小さな紋章（アイコンだけ）。放つと大きく弾けて散り、取りやめたら灰色になって落ちる
//   ボス：初めての大技だけ、カメラが少し寄って一瞬止まり、画面の上に技の名前を小さく
public class SkillAnnounceView : MonoBehaviour
{
    const float EmblemSize = 104f;

    static SkillAnnounceView inst;
    RectTransform root;
    bool bossMoment;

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

    // ━━━ 自分：枠が光る → 光の筋が自機へ → 自機が光る ━━━
    public void Player(SkillAnnounce.Info info) => StartCoroutine(PlayerRoutine(info));

    IEnumerator PlayerRoutine(SkillAnnounce.Info info)
    {
        Color c = Opaque(info.color);
        Transform caster = info.caster;
        RectTransform slot = SlotOf(info.skill);
        if (slot != null && caster != null)
        {
            CardFlash.Play(slot);
            Vector2 from = UiToCanvas(slot);
            float size = Mathf.Max(slot.rect.width, slot.rect.height) * SlotScale(slot);
            StartCoroutine(SlotRing(from, size, c, slot.GetComponent<SkillButtonUI>() != null));
            Dots(from, c, 6, 70f);
            yield return Streak(from, () => WorldToCanvas(caster != null ? caster.position + Vector3.up * 0.15f : Vector3.zero), c);
        }
        if (caster != null) PlayerFlash(caster, c);
    }

    // 枠のまわりに、光の縁が広がって消える（丸いボタンは丸く）
    IEnumerator SlotRing(Vector2 at, float size, Color c, bool round)
    {
        Image r = Pix.Box(root, Pix.Shape.OutlineThick, c, "SlotRing");
        if (round) { PixFit fit = r.GetComponent<PixFit>(); if (fit != null) Destroy(fit); r.sprite = Pix.OrbitRing(51, 0); r.type = Image.Type.Simple; }
        RectTransform rt = r.rectTransform;
        rt.anchoredPosition = at;
        for (float t = 0f; t < 0.3f && r != null; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.3f;
            float s = size * Mathf.Lerp(1.0f, 1.45f, UiFx.OutCubic(k));
            rt.sizeDelta = new Vector2(s, s);
            Color cc = Color.Lerp(Color.white, c, Mathf.Clamp01(k * 2f)); cc.a = 1f - k;
            r.color = cc;
            yield return null;
        }
        if (r != null) Destroy(r.gameObject);
    }

    // 光の筋：明るい頭が弧を描いて飛び、通った所にドットが残って消える
    IEnumerator Streak(Vector2 from, System.Func<Vector2> to, Color c)
    {
        Image glow = Pix.Box(root, Pix.Shape.Solid, c, "StreakGlow");
        glow.rectTransform.sizeDelta = new Vector2(46f, 46f);
        Image head = Pix.Box(root, Pix.Shape.Flat, Color.white, "StreakHead");
        head.rectTransform.sizeDelta = new Vector2(24f, 24f);
        Vector2 last = from;
        const float Dur = 0.26f;
        // 弧のふくらみ：画面の真ん中の側へ
        float side = from.x > 0f ? -1f : 1f;
        for (float t = 0f; t < Dur; t += Time.unscaledDeltaTime)
        {
            Vector2 end = to();
            Vector2 mid = (from + end) * 0.5f + new Vector2(side * 160f, 60f);
            float k = UiFx.InOut(t / Dur);
            Vector2 p = Vector2.Lerp(Vector2.Lerp(from, mid, k), Vector2.Lerp(mid, end, k), k);
            glow.rectTransform.anchoredPosition = p;
            head.rectTransform.anchoredPosition = p;
            // 通り道にドットを残す（間が空いたら埋める）
            float gap = Vector2.Distance(last, p);
            int n = Mathf.Clamp(Mathf.CeilToInt(gap / 14f), 1, 6);
            for (int i = 1; i <= n; i++) StartCoroutine(Trail(Vector2.Lerp(last, p, i / (float)n), c, i % 2 == 0));
            last = p;
            yield return null;
        }
        Destroy(glow.gameObject); Destroy(head.gameObject);
    }

    IEnumerator Trail(Vector2 at, Color c, bool white)
    {
        Image d = Pix.Box(root, Pix.Shape.Flat, white ? new Color(1f, 1f, 1f, 0.9f) : c, "Trail");
        d.rectTransform.sizeDelta = new Vector2(18f, 18f);
        d.rectTransform.anchoredPosition = at;
        Color c0 = d.color;
        for (float t = 0f; t < 0.2f && d != null; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.2f;
            d.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(18f, 4f, k);
            Color cc = c0; cc.a = c0.a * (1f - k); d.color = cc;
            yield return null;
        }
        if (d != null) Destroy(d.gameObject);
    }

    // 自機がスキルの色に光る：色の写しが重なって消える・輪が広がる・やわらかい光
    static void PlayerFlash(Transform caster, Color c)
    {
        Vector3 p = caster.position + Vector3.up * 0.15f;
        // 2026-12-10 小さく短く（ためや召喚の演出と重ならないように。開発者「予告・魔法陣・召喚が被ると見にくい」）
        SkillFx.Burst(p, 0.4f, 1.5f, SkillFx.A(c, 0.9f), 0.22f);
        SkillFx.Burst(p, 0.9f, 1.3f, SkillFx.A(c, 0.5f), 0.22f, SkillFx.Glow);
        SpriteRenderer body = BodyOf(caster);
        if (body != null) SkillFx.Afterimage(body, 0.85f, 0.3f, Color.Lerp(c, Color.white, 0.35f), 1);
    }

    static SpriteRenderer BodyOf(Transform t)
    {
        SpriteRenderer own = t.GetComponent<SpriteRenderer>();
        if (own != null && own.enabled && own.sprite != null) return own;
        SpriteRenderer best = null; float area = 0f;
        foreach (SpriteRenderer sr in t.GetComponentsInChildren<SpriteRenderer>())
        {
            if (sr == null || !sr.enabled || sr.sprite == null || sr.GetComponentInParent<WeaponBase>() != null) continue;
            Vector3 s = sr.bounds.size;
            if (s.x * s.y > area) { area = s.x * s.y; best = sr; }
        }
        return best;
    }

    static RectTransform SlotOf(SkillBase s)
    {
        if (s == null) return null;
        RectTransform r = AutoSkillBadge.Find(s);
        if (r != null) return BattleHudFade.Hiding ? null : r;   // 詳細を見ている間は印が隠れているので、筋を出さず自機だけ光らせる
        foreach (SkillButtonUI b in FindObjectsByType<SkillButtonUI>(FindObjectsSortMode.None))
            if (b != null && b.skill == s && b.isActiveAndEnabled) return (RectTransform)b.transform;
        return null;
    }

    // ━━━ 敵：縁が脈打つ・頭の上の紋章 → 放つと弾ける／取りやめで落ちる ━━━
    class EmblemState { public bool ended, released; }

    public SkillAnnounce.Handle Enemy(SkillAnnounce.Info info, bool bossFirst)
    {
        SkillAnnounce.Handle h = new SkillAnnounce.Handle();
        EmblemState st = new EmblemState();
        Color c = Opaque(info.color);
        EnemyVisualController vc = info.caster != null ? info.caster.GetComponentInParent<EnemyVisualController>() : null;
        if (vc != null) vc.SetCastOutline(c, Mathf.Max(0.2f, info.windup) + 0.25f);
        h.end = ok =>
        {
            st.ended = true; st.released = ok;
            if (vc != null) vc.ClearCastOutline();
        };
        if (info.caster != null && Camera.main != null) StartCoroutine(EnemyEmblem(info, st, c));
        if (bossFirst && info.caster != null && !bossMoment) StartCoroutine(BossMoment(info, c));
        return h;
    }

    IEnumerator EnemyEmblem(SkillAnnounce.Info info, EmblemState st, Color c)
    {
        Transform caster = info.caster;
        float head = HeadHeight(caster);
        Vector3 lastWorld = caster.position;
        Vector2 Pos()
        {
            if (caster != null) lastWorld = caster.position;
            return WorldToCanvas(lastWorld + new Vector3(0f, head, 0f));
        }

        GameObject g = new GameObject("SkillEmblem", typeof(RectTransform));
        g.transform.SetParent(root, false);
        RectTransform rt = (RectTransform)g.transform;
        rt.sizeDelta = new Vector2(EmblemSize, EmblemSize);
        CanvasGroup cg = g.AddComponent<CanvasGroup>();
        int dots = Mathf.RoundToInt(EmblemSize / BattleSkin.Dot);
        Stretch(BattleSkin.Picture(rt, BattleSkin.Board(dots, dots, true), "Plate").rectTransform);
        Image rim = BattleSkin.Picture(rt, BattleSkin.Rim(dots, dots), "Rim");   // 光るふち＝敵が構えている
        rim.color = SkillFx.WarnColor(c);
        Stretch(rim.rectTransform);
        Image icon = null;
        if (info.icon != null) icon = Icon(rt, info.icon, EmblemSize - 30f);
        Image flash = Pix.Box(rt, Pix.Shape.Flat, Color.white, "Flash");
        Stretch(flash.rectTransform);
        rt.anchoredPosition = Pos();

        // ポン（下から少し上がって大きく出て戻る）
        float t = 0f;
        float timeout = Mathf.Max(0.2f, info.windup) + 2f;
        while (true)
        {
            t += Time.unscaledDeltaTime;
            if (caster == null && !st.ended) { st.ended = true; st.released = false; }
            float pop = Mathf.Clamp01(t / 0.16f);
            float s = t < 0.16f ? UiFx.OutBack(pop) * 1.15f : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((t - 0.16f) / 0.1f));
            // 構えの間はゆっくり脈打つ（放つ直前ほど速く）
            float beat = 1f + 0.05f * Mathf.Sin(t * Mathf.Lerp(9f, 26f, Mathf.Clamp01(t / Mathf.Max(0.2f, info.windup))));
            rt.localScale = Vector3.one * s * (t > 0.26f ? beat : 1f);
            rt.anchoredPosition = Pos() + new Vector2(0f, Mathf.Lerp(-24f, 0f, UiFx.OutCubic(pop)));
            flash.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - t / 0.2f));
            if (st.ended && t >= 0.18f) break;
            if (t > timeout) { st.ended = true; st.released = false; break; }
            yield return null;
        }

        if (st.released)
        {
            // 弾ける：白く光って大きく広がり、薄れる。ドットが散る
            Vector2 at = rt.anchoredPosition;
            Dots(at, c, 10, 150f);
            for (float k = 0f; k < 1f; k += Time.unscaledDeltaTime / 0.18f)
            {
                rt.localScale = Vector3.one * Mathf.Lerp(1f, 1.8f, UiFx.OutCubic(k));
                flash.color = new Color(1f, 1f, 1f, 0.8f * (1f - k));
                cg.alpha = 1f - k;
                yield return null;
            }
        }
        else
        {
            // 取りやめ：灰色になって落ちる
            Color gray = new Color(0.45f, 0.45f, 0.5f, 1f);
            rim.color = gray;
            if (icon != null) icon.color = new Color(0.6f, 0.6f, 0.6f, 1f);
            Vector2 from = rt.anchoredPosition;
            for (float k = 0f; k < 1f; k += Time.unscaledDeltaTime / 0.35f)
            {
                rt.anchoredPosition = from + new Vector2(0f, -60f * k * k);
                rt.localRotation = Quaternion.Euler(0f, 0f, -18f * k);
                cg.alpha = 1f - k;
                yield return null;
            }
        }
        Destroy(g);
    }

    // 頭の上の高さ（絵の上の端 ＋ 少し）
    static float HeadHeight(Transform t)
    {
        float drawn = CodeFigureView.HeadOf(t.GetComponentInParent<EnemyController>()); if (drawn > 0f) return Mathf.Clamp(drawn, 0.5f, 3.2f) + 0.4f;   // ★ 2026-12-26 コードで描く敵は、描いた頭の上
        float top = t.position.y + 0.8f;
        bool any = false;
        foreach (SpriteRenderer sr in t.GetComponentsInChildren<SpriteRenderer>())
        {
            if (sr == null || !sr.enabled || sr.sprite == null) continue;
            if (!any || sr.bounds.max.y > top) { top = sr.bounds.max.y; any = true; }
        }
        return Mathf.Clamp(top - t.position.y, 0.5f, 3f) + 0.4f;
    }

    // ━━━ ボス：初めての大技だけ、少し寄って一瞬止まり、画面の上に技の名前 ━━━
    IEnumerator BossMoment(SkillAnnounce.Info info, Color c)
    {
        bossMoment = true;
        Camera cam = Camera.main;
        object slow = new object();
        SlowMotion.Request(slow, 0.05f);
        CameraShake.Shake(0.05f, 0.12f);
        StartCoroutine(NameTag(info, c));
        Vector3 start = cam != null ? cam.transform.position : Vector3.zero;
        float startSize = cam != null ? cam.orthographicSize : 5f;
        Transform boss = info.caster;
        try
        {
            const float In = 0.2f, Hold = 0.5f, Out = 0.3f;
            for (float t = 0f; t < In + Hold + Out && cam != null; t += Time.unscaledDeltaTime)
            {
                float k = t < In ? UiFx.OutCubic(t / In) : t < In + Hold ? 1f : 1f - UiFx.InOut((t - In - Hold) / Out);
                if (t >= In + Hold && slow != null) { SlowMotion.Release(slow); slow = null; }
                Vector3 b = boss != null ? boss.position : start;
                Vector3 to = Vector3.Lerp(start, new Vector3(b.x, b.y, start.z), 0.4f);
                cam.transform.position = Vector3.Lerp(start, to, k);
                CameraAutoZoom.CinematicSize = Mathf.Lerp(startSize, startSize * 0.78f, k);
                yield return null;
            }
        }
        finally
        {
            if (slow != null) SlowMotion.Release(slow);
            if (cam != null) cam.transform.position = start;
            CameraAutoZoom.CinematicSize = 0f;
            bossMoment = false;
        }
    }

    // 画面の上（ボスの HP の下）に、アイコンと技の名前の小さな札
    IEnumerator NameTag(SkillAnnounce.Info info, Color c)
    {
        GameObject g = new GameObject("SkillNameTag", typeof(RectTransform));
        g.transform.SetParent(root, false);
        RectTransform rt = (RectTransform)g.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.87f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        CanvasGroup cg = g.AddComponent<CanvasGroup>();
        const float H = 84f, IconS = 64f;
        TextMeshProUGUI tmp = Label(rt, info.name, 46f);
        float tw = Mathf.Min(640f, tmp.GetPreferredValues(info.name).x + 8f);
        float w = 28f + IconS + 16f + tw + 32f;
        rt.sizeDelta = new Vector2(w, H);
        // ★ 2026-12-26 ほかの戦闘の部品と同じ、焼けた赤い木の札
        int dw = Mathf.CeilToInt(w / BattleSkin.Dot), dh = Mathf.RoundToInt(H / BattleSkin.Dot);
        rt.sizeDelta = new Vector2(dw, dh) * BattleSkin.Dot;
        Image bg = BattleSkin.Picture(rt, BattleSkin.Board(dw, dh, true), "Bg");
        Stretch(bg.rectTransform);
        bg.transform.SetAsFirstSibling();
        Image slot = BattleSkin.Picture(rt, BattleSkin.White, "IconSlot");
        slot.color = BattleSkin.Ink;
        slot.rectTransform.sizeDelta = new Vector2(IconS, IconS);
        slot.rectTransform.anchoredPosition = new Vector2(-w / 2f + 28f + IconS / 2f, 0f);
        if (info.icon != null) Icon(slot.rectTransform, info.icon, IconS * 0.8f);
        tmp.transform.SetAsLastSibling();
        tmp.rectTransform.sizeDelta = new Vector2(tw, H);
        tmp.rectTransform.anchoredPosition = new Vector2(-w / 2f + 28f + IconS + 16f + tw / 2f, 0f);
        tmp.alignment = TextAlignmentOptions.Midline;

        for (float t = 0f; t < 0.12f; t += Time.unscaledDeltaTime)
        {
            rt.localScale = new Vector3(1f, UiFx.OutCubic(t / 0.12f), 1f);
            yield return null;
        }
        rt.localScale = Vector3.one;
        for (float t = 0f; t < 1.1f; t += Time.unscaledDeltaTime) yield return null;
        for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime) { cg.alpha = 1f - t / 0.25f; yield return null; }
        Destroy(g);
    }

    // ━━━ 小物 ━━━
    void Dots(Vector2 at, Color c, int n, float speed)
    {
        for (int i = 0; i < n; i++)
        {
            float a = i / (float)n * Mathf.PI * 2f + Random.value * 0.3f;
            Image d = Pix.Box(root, Pix.Shape.Flat, i % 2 == 0 ? c : Color.white, "Dot");
            d.rectTransform.sizeDelta = new Vector2(12f, 12f);
            d.rectTransform.anchoredPosition = at;
            Vector2 v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(speed * 0.7f, speed);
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

    Vector2 WorldToCanvas(Vector3 world)
    {
        Camera cam = Camera.main;
        if (cam == null) return Vector2.zero;
        // 画面の割合で置く（画面の大きさと Canvas の大きさが違っても合う）
        Vector3 vp = cam.WorldToViewportPoint(world);
        Rect r = root.rect;
        return new Vector2((vp.x - 0.5f) * r.width, (vp.y - 0.5f) * r.height);
    }

    // 別の Canvas の UI の位置を、この Canvas の位置へ（画面に重ねる Canvas どうしはワールドの座標が同じ＝画面の点）
    Vector2 UiToCanvas(RectTransform ui) => root.InverseTransformPoint(ui.TransformPoint(ui.rect.center));

    // 別の Canvas の UI の大きさを、この Canvas の大きさへ（どちらも画面に重ねる Canvas なので、ワールドの大きさ＝画面の点）
    float SlotScale(RectTransform ui) => ui.lossyScale.x / Mathf.Max(0.0001f, root.lossyScale.x);

    static Color Opaque(Color c) { c.a = 1f; return c; }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
    }

    static Image Icon(RectTransform parent, Sprite sp, float size)
    {
        Image i = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
        i.transform.SetParent(parent, false);
        i.sprite = sp; i.preserveAspect = true; i.raycastTarget = false;
        i.rectTransform.anchorMin = i.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        i.rectTransform.sizeDelta = new Vector2(size, size);
        return i;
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
