using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ★ 戦闘画面の部品を、生成AIの絵に差し替える（2026-10-22。Assets/Resources/UI/HUD）
//   HP・MPのゲージの枠（左に赤いハート・青い宝石）、一時停止ボタン（木の札）、Waveの旗。HPBarUI が始まる時に呼ぶ
public static class BattleHUDArt
{
    // ゲージの絵（115x24）の中で、中身の棒を描く所（ドット）
    const float GaugeW = 115f, GaugeH = 24f, InL = 22f, InR = 13f, InTop = 10f, InBottom = 8f;

    public static void Apply(HPBarUI hud)
    {
        if (hud == null) return;
        // ★ 2026-10-23：見にくかったので太く大きく（以前は 350x30 を 36 間隔で2本）
        Resize(hud.hpBarFill, BarWidth, BarHeight, BarTopY);
        Resize(hud.mpBarFill, BarWidth, BarHeight, BarTopY - BarHeight - BarGap);
        // ★ バーの上を押しても長押し（武器の軌道を広げる）が効くように、バーは押せない絵にする（2026-10-25）
        foreach (Image fill in new[] { hud.hpBarFill, hud.mpBarFill })
            if (fill != null && fill.transform.parent != null)
                foreach (Graphic g in fill.transform.parent.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        Gauge(hud.hpBarFill, "HUD/gauge_hp");
        Gauge(hud.mpBarFill, "HUD/gauge_mp");

        PauseManager pause = Object.FindObjectOfType<PauseManager>();
        if (pause != null && pause.pauseButton != null) Pause(pause.pauseButton);

        // Waveの旗は StageCinematics が出す（2026-10-23）
    }

    // HP・MPのバーの大きさ（画面の真ん中から。上の辺の高さ）
    public const float BarWidth = 520f, BarHeight = 52f, BarGap = 8f, BarTopY = -262f;
    // HPの上の辺から、MPの下の辺までの高さ
    public const float BarsHeight = BarHeight * 2f + BarGap;

    static void Resize(Image fill, float width, float height, float topY)
    {
        if (fill == null || fill.transform.parent == null) return;
        RectTransform r = fill.transform.parent as RectTransform;
        if (r == null) return;
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 1f);
        r.sizeDelta = new Vector2(width, height);
        r.anchoredPosition = new Vector2(0f, topY);
    }

    static void Gauge(Image fill, string frameName)
    {
        Sprite frame = UIArt.Get(frameName);
        if (fill == null || frame == null) return;
        Image back = fill.transform.parent != null ? fill.transform.parent.GetComponent<Image>() : null;
        if (back == null) return;
        RectTransform br = back.rectTransform;
        float h = Mathf.Max(1f, br.rect.height);
        // 枠の絵：高さに合わせてドットの大きさをそろえる（横は真ん中だけ伸びる）
        back.sprite = frame;
        back.type = Image.Type.Sliced;
        back.pixelsPerUnitMultiplier = GaugeH / h;
        back.color = Color.white;
        float k = h / GaugeH;   // 1ドットの大きさ
        // 中身の棒：枠の内側だけ
        RectTransform fr = fill.rectTransform;
        fr.anchorMin = new Vector2(0f, InBottom / GaugeH);
        fr.anchorMax = new Vector2(1f, 1f - InTop / GaugeH);
        fr.offsetMin = new Vector2(InL * k, 0f);
        fr.offsetMax = new Vector2(-InR * k, 0f);
        // 棒は枠（親）の子なので枠の上に描かれるが、枠の内側だけに置くので縁は隠れない
        // 「HP」「MP」の文字は、ハート・宝石の印で分かるので出さない
        foreach (TextMeshProUGUI t in back.GetComponentsInChildren<TextMeshProUGUI>(true))
            t.gameObject.SetActive(false);
    }

    static void Pause(Button button)
    {
        Sprite normal = UIArt.Get("HUD/pause"), pressed = UIArt.Get("HUD/pause_pressed");
        Image img = button.targetGraphic as Image;
        if (img == null || normal == null) return;
        img.sprite = normal;
        img.type = Image.Type.Simple;
        img.preserveAspect = true;
        img.color = Color.white;
        button.transition = Selectable.Transition.SpriteSwap;
        SpriteState st = button.spriteState;
        st.pressedSprite = pressed;
        button.spriteState = st;
        // ★ 小さくして右上の角へ（ボスのHPの枠と重ならないように。2026-10-23）
        RectTransform r = (RectTransform)button.transform;
        Canvas c = button.GetComponentInParent<Canvas>();
        float scale = c != null && c.rootCanvas.scaleFactor > 0f ? c.rootCanvas.scaleFactor : 1f;
        float safeTop = (Screen.height - Screen.safeArea.yMax) / scale;
        r.anchorMin = r.anchorMax = new Vector2(1f, 1f);
        r.pivot = new Vector2(1f, 1f);
        r.sizeDelta = new Vector2(BattleHUDLayout.PauseSize, BattleHUDLayout.PauseSize);   // 2026-10-31 少し小さく（92→84）
        r.anchoredPosition = new Vector2(-14f, -safeTop - 14f);
        foreach (TextMeshProUGUI t in button.GetComponentsInChildren<TextMeshProUGUI>(true)) t.gameObject.SetActive(false);
        foreach (Text t in button.GetComponentsInChildren<Text>(true)) t.gameObject.SetActive(false);
        BattleControls.Create(r);   // ★ 2026-10-26：スキル自動モードを動かす入れ物（ボタンはポーズ画面）
    }

    static void Wave(WaveTextUI wave)
    {
        Sprite banner = UIArt.Get("HUD/wave_banner");
        if (banner == null) return;
        RectTransform text = wave.waveText.rectTransform;
        if (text.parent.Find("WaveBanner") != null) return;
        Image b = UIArt.Icon(text.parent, banner, "WaveBanner");
        RectTransform rr = b.rectTransform;
        rr.anchorMin = text.anchorMin; rr.anchorMax = text.anchorMax; rr.pivot = text.pivot;
        rr.anchoredPosition = text.anchoredPosition + new Vector2(0f, 10f);
        rr.sizeDelta = new Vector2(Mathf.Max(520f, text.sizeDelta.x * 1.2f), 190f);
        b.transform.SetSiblingIndex(text.GetSiblingIndex());   // 文字の後ろ
        WaveBannerFollow f = b.gameObject.AddComponent<WaveBannerFollow>();
        f.target = wave.transform as RectTransform;
        f.banner = b;
        wave.waveText.color = UITheme.LightText;
    }
}
