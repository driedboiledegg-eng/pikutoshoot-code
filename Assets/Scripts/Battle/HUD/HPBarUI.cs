using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ プレイヤーの専用エリア（2026-10-31 作り直し。docs/ui_mock_battle_v2.png・絵は UI/HUD/Console）
//   上は敵のことだけにし、自分のこと（HP・MP・状態・自動のスキル・スキルのカード）は下のエリアを見れば分かるようにする
//   ・枠：暗い木の板に真鍮の縁（少し透ける）。スキルのカードだけを囲む（2026-10-31 実機）。高さはカードの段の数に合わせる
//   ・枠のすぐ上に浮かべる：左にMPの球（枠の左上の角に少しかかる）、その右にHPのバー（50%・25%の印、減った分を白く残す）
//   ・HPのバーの上：状態の印（ある時だけ。溝ごと出る）・自動のスキル（右）。スキルを選んでいる間は、ここに短い説明
//   ・カード：受け皿に乗る（SkillHandLayout）
//   ・HPが25%以下：枠の右上の宝石とHPのハートが赤く脈打つ
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HPBarUI : MonoBehaviour
{
    [Header("HPバーの画像")]
    public Image hpBarFill;

    [Header("MPバーの画像")]
    public Image mpBarFill;

    [Header("プレイヤー")]
    public PlayerController player;

    // ━━━ 並び（1080x1920 の単位）━━━
    // ★ 2026-10-31 実機：枠（木の板）はスキルのカードだけを囲む。HP・MP・状態の印は枠の外（すぐ上）に浮かべる
    //   下の数値は「枠の上の辺」からの高さ（上が＋）
    const float FrameAbove = 18f;      // カードの列の上の辺から、枠の上の辺まで
    const float HudHeight = 190f;      // 枠の上に浮かべる物の入れ物の高さ
    const float PanelAlpha = 0.86f;    // 枠の透け具合（1で透けない）
    const float PanelPixel = 3.2f;     // 板の絵の1ドットの大きさ
    const float HpBottom = 10f, HpHeight = 60f, HpLeft = 214f, HpRight = 110f;   // HPのバー（幅を狭めて、枠のすぐ上）
    const float OrbWidth = 152f, OrbLeft = 46f, OrbBottom = -34f;                // MPの球（右へ寄せ、枠の左上の角に少しかかる）
    const float RowBottom = HpBottom + HpHeight + 8f, RowHeight = 50f;           // 状態の印・自動のスキルの段（HPのバーの上）
    const float SpeedW = 124f, SpeedGap = 10f;   // ★ 2026-11-02 速さのボタン（段の左端）。状態の印はその右から
    const float AutoSize = 128f;   // 自動のスキルの印（2026-11-01 78→96。2026-11-18 96→128：もっと大きく）
    // HPの枠の絵（386x63）の中の、中身の溝（ドット）
    // ★ 2026-11-27：枠はコードの板（くぼみ）。左にハートの印、その右が中身の溝
    const float FrameH = 60f, ChanL = 62f, ChanR = 12f, ChanTop = 10f, ChanBottom = 10f;
    static readonly Color HpFrameColor = new Color(0.42f, 0.51f, 0.78f);   // 枠のふち（UITheme.PanelRaised）
    // MPの球の絵（99x115）の中の、ガラスの内側（0〜1。左・下・右・上）
    static readonly Rect Glass = Rect.MinMaxRect(3f / 38f, 3f / 38f, 35f / 38f, 35f / 38f);

    // ★ 2026-11-27 MP の球の丸（n×n ドットの白い円。色は Image の色で付ける）
    static readonly Dictionary<int, Sprite> orbDiscs = new Dictionary<int, Sprite>();
    static Sprite OrbDisc(int n)
    {
        if (orbDiscs.TryGetValue(n, out Sprite s) && s != null) return s;
        Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Point;
        t.wrapMode = TextureWrapMode.Clamp;
        Color32[] px = new Color32[n * n];
        float c = n * 0.5f, r2 = c * c;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x + 0.5f - c, dy = y + 0.5f - c;
                px[y * n + x] = dx * dx + dy * dy <= r2 ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            }
        t.SetPixels32(px);
        t.Apply();
        s = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 1f);
        orbDiscs[n] = s;
        return s;
    }

    public static HPBarUI Instance { get; private set; }
    public static RectTransform AutoRow { get; private set; }
    public static float AutoBadgeSize => AutoSize;
    // エリアの上の辺（画面の下からの高さ・ピクセル）
    public static float PanelTopScreenY { get; private set; }
    // ★ 2026-12-07 HP のバーの上の辺（画面の下からの高さ・ピクセル）。カメラがプレイヤーをこの上に写す（CameraAutoZoom）
    public static float BarTopScreenY { get; private set; }
    // 同じ高さを、画面の高さに対する割合で（0〜1。キャンバスの大きさで割るので、Screen の値に頼らない）
    public static float BarTopFraction { get; private set; }

    RectTransform panel, hud, hpFrame, skillBar, groove;
    StatusIconRow statusRow;
    Image gem, heartGlow, hpLag;
    Sprite gemNormal, gemRed;
    Vector2 hpHome;
    float lagValue = 1f, lagWait, lastHP, shakeT, beat;
    const float ShakeTime = 0.25f;

    Image orbFill;
    RectTransform orbTicks;
    TextMeshProUGUI orbNumber, hpNumber;
    readonly List<RectTransform> ticks = new List<RectTransform>();
    readonly Vector3[] corners = new Vector3[4];
    float tickRefresh;
    int shownHp = -1, shownMaxHp = -1, shownMp = -1;

    void Awake() { Instance = this; }

    // ★ 2026-11-14 スキルから HP のバーを光らせる（docs/CHAPTER1_SKILL_REDESIGN.md §4-4・§4-10）
    //   FlashHp：バーの中身がその色に光って戻る（荒熊の怒りで HP を払う時）。Pulse：バーの枠がその色でうっすら脈打つ（半魔の目覚めの ×1.5 のリスク）
    static Color flashColor; static float flashUntil, flashLen;
    static readonly Dictionary<object, Color> pulses = new Dictionary<object, Color>();
    public static void FlashHp(Color color, float seconds) { flashColor = color; flashUntil = Time.unscaledTime + seconds; flashLen = seconds; }
    public static void Pulse(object key, Color color) { if (key != null) pulses[key] = color; }
    public static void StopPulse(object key) { if (key != null) pulses.Remove(key); }
    Image frameImage;
    void OnDestroy() { if (Instance == this) { Instance = null; AutoRow = null; BarTopScreenY = 0f; BarTopFraction = 0f; } }

    void Start()
    {
        BattleHUDArt.Apply(this);   // 一時停止ボタンなど
        OffscreenArrows.Ensure();   // ★ 2026-12-08 画面の外の敵の矢印
        hpFrame = hpBarFill != null ? hpBarFill.transform.parent as RectTransform : null;
        SkillSlotManager slots = FindObjectOfType<SkillSlotManager>();
        skillBar = slots != null ? slots.skillButtonParent as RectTransform : null;
        BuildConsole();
        lastHP = player != null ? player.CurrentHP : 0f;
        LowHPWarning.Create(this);
    }

    static Sprite Art(string name) => UIArt.Get("HUD/Console/" + name);

    // ━━━ エリアを作る ━━━
    void BuildConsole()
    {
        Canvas canvas = hpFrame != null ? hpFrame.GetComponentInParent<Canvas>() : FindObjectOfType<Canvas>();
        if (canvas == null) return;
        Transform root = canvas.rootCanvas.transform;

        // 板：画面の幅いっぱい。いちばん奥（戦場の上、ほかのUIの下）
        Image back = UITheme.NewPanel(root, new Color(1f, 1f, 1f, PanelAlpha), "PlayerConsole");
        // ★ 2026-11-27：板はコードの絵（紺の面。上のふちだけ見える）
        Pix.Apply(back, Pix.Shape.Frame, new Color(UITheme.Panel.r, UITheme.Panel.g, UITheme.Panel.b, PanelAlpha));
        panel = back.rectTransform;
        panel.SetAsFirstSibling();
        panel.anchorMin = new Vector2(0f, 0f);
        panel.anchorMax = new Vector2(1f, 0f);
        panel.pivot = new Vector2(0.5f, 0f);
        panel.offsetMin = new Vector2(-6f, -10f);
        panel.offsetMax = new Vector2(6f, 300f);

        // 枠の上に浮かべる物（HP・MP・状態の印・自動のスキル・短い説明）の入れ物。下の辺＝枠の上の辺
        hud = UITheme.NewRect("PlayerHud", root);
        hud.SetSiblingIndex(panel.GetSiblingIndex() + 1);
        hud.anchorMin = new Vector2(0f, 0f);
        hud.anchorMax = new Vector2(1f, 0f);
        hud.pivot = new Vector2(0.5f, 0f);
        hud.offsetMin = new Vector2(0f, 300f);
        hud.offsetMax = new Vector2(0f, 300f + HudHeight);

        // 上の縁の真ん中の宝石
        gemNormal = Art("console_gem"); gemRed = Art("console_gem_red");
        if (gemNormal != null)
        {
            gem = UIArt.Icon(panel, gemNormal, "Gem");
            RectTransform g = gem.rectTransform;
            g.anchorMin = g.anchorMax = new Vector2(1f, 1f);   // 真ん中はHPのバーの下になるので、右の端
            g.pivot = new Vector2(0.5f, 0.5f);
            g.sizeDelta = new Vector2(64f, 64f);
            g.anchoredPosition = new Vector2(-62f, -14f);
        }

        BuildHp();
        BuildOrb();
        BuildRow();
        // ★ 2026-12-07 速さ・自動のボタンを少し大きく（56→64）し、押せる所を外へ広げる（HitPad。指で押し損ねないように）
        const float CtlH = RowHeight + 14f;
        BattleControls.CreateHudSpeedButton(hud, new Vector2(HpLeft, RowBottom - 3f), SpeedW + 8f, CtlH);   // ★ 2026-11-02 HPのバーの左上（状態の印の段の左端）に速さのボタン
        BattleControls.CreateHudAutoButton(hud, new Vector2(HpLeft, RowBottom - 3f + CtlH + 6f), SpeedW + 8f, CtlH);   // ★ 2026-11-18 速さのボタンのすぐ上に「自動」（スキル自動モード）
        BattleControls.CreateHudZoomButton(hud, new Vector2(HpLeft, RowBottom - 3f + (CtlH + 6f) * 2f), SpeedW + 8f, CtlH);   // ★ 2026-12-08 「自動」の上に見え方（遠い／ふつう／近い）
        HitPad.Add(BattleControls.HudSpeedButton, 18f, 6f, 14f, 3f);
        HitPad.Add(BattleControls.HudAutoButton, 18f, 3f, 14f, 3f);
        HitPad.Add(BattleControls.HudZoomButton, 18f, 3f, 14f, 26f);

        // ゴールドの数字は戦闘中は出さない（2026-10-31 実機：MPの球の場所を広く使う）
        GameObject gold = GameObject.Find("GoldText");
        if (gold != null) gold.SetActive(false);
        // 長押し（武器の軌道を広げる）・スキルを放つタップを邪魔しない
        foreach (Graphic gph in panel.GetComponentsInChildren<Graphic>(true)) gph.raycastTarget = false;
        //   ★ 2026-11-01 自動のスキルの印は押せるまま（タップで詳細。以前はこれで押せなくなり、0章③の案内で先へ進めなかった）
        foreach (Graphic gph in hud.GetComponentsInChildren<Graphic>(true))
            if ((AutoRow == null || !gph.transform.IsChildOf(AutoRow)) && (BattleControls.HudSpeedButton == null || !gph.transform.IsChildOf(BattleControls.HudSpeedButton)) && (BattleControls.HudAutoButton == null || !gph.transform.IsChildOf(BattleControls.HudAutoButton))) gph.raycastTarget = false;   // ★ 速さのボタンも押せるまま
    }

    void BuildHp()
    {
        if (hpFrame == null || hpBarFill == null) return;
        hpFrame.SetParent(hud, false);
        hpFrame.anchorMin = new Vector2(0f, 0f);
        hpFrame.anchorMax = new Vector2(1f, 0f);
        hpFrame.pivot = new Vector2(0f, 0f);
        hpFrame.offsetMin = new Vector2(HpLeft, HpBottom);
        hpFrame.offsetMax = new Vector2(-HpRight, HpBottom + HpHeight);
        hpHome = hpFrame.anchoredPosition;
        float k = HpHeight / FrameH;   // 絵の1ドットの大きさ

        Image frame = hpFrame.GetComponent<Image>();
        if (frame != null)
        {
            Pix.Apply(frame, Pix.Shape.Well, HpFrameColor);
            RectTransform fr = hpBarFill.rectTransform;
            fr.anchorMin = new Vector2(0f, ChanBottom / FrameH);
            fr.anchorMax = new Vector2(1f, 1f - ChanTop / FrameH);
            fr.offsetMin = new Vector2(ChanL * k, 0f);
            fr.offsetMax = new Vector2(-ChanR * k, 0f);
        }

        // 減った分を白く残す棒（中身の後ろ）
        hpLag = Instantiate(hpBarFill.gameObject, hpBarFill.transform.parent).GetComponent<Image>();
        hpLag.name = "Lag";
        foreach (Transform c in hpLag.transform) Destroy(c.gameObject);
        hpLag.transform.SetSiblingIndex(hpBarFill.transform.GetSiblingIndex());
        hpLag.color = new Color(1f, 0.96f, 0.9f, 0.9f);

        // 50%・25%の印（中身の溝の上）
        Sprite tick = null;
        RectTransform fill = hpBarFill.rectTransform;
        float w = hpFrame.rect.width > 0f ? hpFrame.rect.width : 900f;
        foreach (float r in new[] { 0.5f, 0.25f })
        {
            Image n = tick != null ? UIArt.Icon(hpFrame, tick, "Notch" + r) : UITheme.NewPanel(hpFrame, new Color(0.04f, 0.05f, 0.1f, 0.75f), "Notch" + r);
            RectTransform nr = n.rectTransform;
            nr.anchorMin = nr.anchorMax = new Vector2(0f, 0.5f);
            nr.pivot = new Vector2(0.5f, 0.5f);
            float x0 = fill.offsetMin.x, x1 = w + fill.offsetMax.x;
            nr.anchoredPosition = new Vector2(Mathf.Lerp(x0, x1, r), (ChanBottom - ChanTop) * k * 0.5f);
            nr.sizeDelta = new Vector2(4f, HpHeight - 20f);
        }

        // 左のハートの印（コードの絵）
        Image heart = UIArt.Icon(hpFrame, PixIcons.Get("heart"), "Heart");
        heart.color = UITheme.Danger;
        RectTransform ht = heart.rectTransform;
        ht.anchorMin = ht.anchorMax = new Vector2(0f, 0.5f);
        ht.pivot = new Vector2(0.5f, 0.5f);
        ht.sizeDelta = new Vector2(40f, 40f);
        ht.anchoredPosition = new Vector2(34f, 0f);

        // ハートが光る版（HPが少ない時に重ねて脈打たせる）
        Sprite glow = PixIcons.Get("heart");
        if (glow != null)
        {
            heartGlow = UIArt.Icon(hpFrame, glow, "HeartGlow");
            RectTransform hr = heartGlow.rectTransform;
            hr.anchorMin = hr.anchorMax = new Vector2(0f, 0.5f);
            hr.pivot = new Vector2(0.5f, 0.5f);
            hr.sizeDelta = new Vector2(52f, 52f);
            hr.anchoredPosition = new Vector2(34f, 0f);
            heartGlow.color = new Color(1f, 1f, 1f, 0f);
        }

        foreach (TextMeshProUGUI t in hpFrame.GetComponentsInChildren<TextMeshProUGUI>(true))
            t.gameObject.SetActive(false);   // 前の「HP」の文字・数字
        hpNumber = UITheme.NewText(hpFrame, "", 30f, Color.white, TextAlignmentOptions.Right, "Number");
        hpNumber.outlineWidth = 0.25f;
        hpNumber.outlineColor = new Color32(20, 12, 8, 255);
        UITheme.Stretch(hpNumber.rectTransform, 0f, 0f, ChanR * k + 14f, 0f);
    }

    void BuildOrb()
    {
        RectTransform mpFrame = mpBarFill != null ? mpBarFill.transform.parent as RectTransform : null;
        if (mpFrame != null) mpFrame.gameObject.SetActive(false);

        float h = OrbWidth;   // ★ 2026-11-27：コードの丸（ふち → 暗い中 → 青い中身）
        RectTransform orb = UITheme.NewRect("MPOrb", hud);
        orb.anchorMin = orb.anchorMax = new Vector2(0f, 0f);
        orb.pivot = new Vector2(0f, 0f);
        orb.sizeDelta = new Vector2(OrbWidth, h);
        orb.anchoredPosition = new Vector2(OrbLeft, OrbBottom);
        Image rim = UITheme.NewPanel(orb, new Color(0.04f, 0.05f, 0.1f, 1f), "Rim");
        rim.sprite = OrbDisc(38); rim.type = Image.Type.Simple;
        UITheme.Stretch(rim.rectTransform);
        Image ring = UITheme.NewPanel(orb, HpFrameColor, "Ring");
        ring.sprite = OrbDisc(36); ring.type = Image.Type.Simple;
        ring.rectTransform.anchorMin = new Vector2(1f / 38f, 1f / 38f);
        ring.rectTransform.anchorMax = new Vector2(37f / 38f, 37f / 38f);
        ring.rectTransform.offsetMin = ring.rectTransform.offsetMax = Vector2.zero;

        RectTransform glass = UITheme.NewRect("Glass", orb);
        glass.anchorMin = Glass.min; glass.anchorMax = Glass.max;
        glass.offsetMin = glass.offsetMax = Vector2.zero;
        Image dark = UITheme.NewPanel(glass, new Color(0.04f, 0.05f, 0.1f, 1f), "Back");
        dark.sprite = OrbDisc(32); dark.type = Image.Type.Simple;
        UITheme.Stretch(dark.rectTransform);
        orbFill = UITheme.NewPanel(glass, new Color(0.3f, 0.52f, 1f, 1f), "Fill");
        orbFill.sprite = OrbDisc(30);
        orbFill.type = Image.Type.Filled;
        orbFill.fillMethod = Image.FillMethod.Vertical;
        orbFill.fillOrigin = (int)Image.OriginVertical.Bottom;
        UITheme.Stretch(orbFill.rectTransform);
        orbFill.rectTransform.anchorMin = new Vector2(1f / 32f, 1f / 32f);
        orbFill.rectTransform.anchorMax = new Vector2(31f / 32f, 31f / 32f);
        orbFill.rectTransform.offsetMin = orbFill.rectTransform.offsetMax = Vector2.zero;

        // つや（左上の小さな丸）
        Image shine = UITheme.NewPanel(glass, new Color(1f, 1f, 1f, 0.28f), "Shine");
        shine.sprite = OrbDisc(8); shine.type = Image.Type.Simple;
        RectTransform sr = shine.rectTransform;
        sr.anchorMin = new Vector2(0.18f, 0.62f); sr.anchorMax = new Vector2(0.38f, 0.82f);
        sr.offsetMin = sr.offsetMax = Vector2.zero;

        orbTicks = UITheme.NewRect("Ticks", glass);
        UITheme.Stretch(orbTicks);
        orbNumber = UITheme.NewText(glass, "", 32f, Color.white, TextAlignmentOptions.Center, "Number");
        orbNumber.outlineWidth = 0.25f;
        orbNumber.outlineColor = new Color32(10, 10, 30, 255);
        UITheme.Stretch(orbNumber.rectTransform);
    }

    void BuildRow()
    {
        // 状態の印の溝（HPのバーの下の左）
        Image gi = UITheme.NewPanel(hud, Color.white, "StatusGroove");
        Pix.Apply(gi, Pix.Shape.Well, UITheme.PanelSunken, true);
        RectTransform gr = gi.rectTransform;
        groove = gr;
        gr.anchorMin = gr.anchorMax = new Vector2(0f, 0f);
        gr.pivot = new Vector2(0f, 0f);
        gr.sizeDelta = new Vector2(560f - SpeedW - SpeedGap, RowHeight);
        gr.anchoredPosition = new Vector2(HpLeft + SpeedW + SpeedGap, RowBottom);

        HPBarUI self = this;
        // 印の列は溝の子にしない（溝を隠している間も、印の数を調べ続けるため）
        StatusIconRow row = StatusIconRow.Create(hud, RowHeight - 14f, 6f, true,
            () => self != null && self.player != null ? self.player.gameObject : null);
        statusRow = row;
        RectTransform r = row.Rect;
        r.anchorMin = r.anchorMax = new Vector2(0f, 0f);
        r.pivot = new Vector2(0f, 0.5f);
        r.sizeDelta = new Vector2(540f, RowHeight - 14f);
        r.anchoredPosition = new Vector2(HpLeft + SpeedW + SpeedGap + 18f, RowBottom + RowHeight * 0.5f);

        // 自動のスキル（同じ段の右）。先に作られていたら、ここへ移す
        AutoRow = UITheme.NewRect("AutoSkillRow", hud);
        AutoRow.anchorMin = AutoRow.anchorMax = new Vector2(1f, 0f);
        AutoRow.pivot = new Vector2(1f, 0f);
        AutoRow.sizeDelta = new Vector2(AutoSize * 4f + 24f, AutoSize);
        AutoRow.anchoredPosition = new Vector2(-24f, Mathf.Max(RowBottom - (AutoSize - RowHeight) * 0.5f, HpBottom + HpHeight - 10f));   // ★ 2026-11-18 大きくした分、HPのバーに深くかぶらないように上へ
        HorizontalLayoutGroup hl = AutoRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        hl.spacing = 8f; hl.childAlignment = TextAnchor.MiddleRight;
        hl.childControlWidth = hl.childControlHeight = false;
        hl.childForceExpandWidth = hl.childForceExpandHeight = false;
        Transform old = panel.parent.Find("AutoSkillRow");   // 専用エリアができる前に仮に置いた列
        if (old != null && old != AutoRow)
        {
            for (int i = old.childCount - 1; i >= 0; i--)
            {
                Transform c = old.GetChild(i);
                c.SetParent(AutoRow, false);
                c.SetAsFirstSibling();
                if (c is RectTransform cr) cr.sizeDelta = new Vector2(AutoSize, AutoSize);
                AutoSkillBadge.AddSocket(c as RectTransform);
            }
            Destroy(old.gameObject);
        }
    }

    // ━━━ スキルを選んでいる間の短い説明（2026-10-31。詳しい板はカードの長押し）━━━
    //   状態の印・自動のスキルの段の上に重ねて出す（戦場は隠さない。HPのバーは見えたまま）
    RectTransform infoRoot;
    TextMeshProUGUI infoTitle, infoBody;
    Image infoBack;

    public static void ShowSkillInfo(string title, string body, Color accent)
    {
        if (Instance == null || Instance.panel == null) return;
        Instance.BuildInfo();
        Instance.infoRoot.gameObject.SetActive(true);
        Instance.infoTitle.text = title;
        Instance.infoBody.text = body;
        Instance.infoBack.color = new Color(accent.r * 0.25f, accent.g * 0.25f, accent.b * 0.25f, 0.92f);
        Instance.SetRowVisible(false);
    }

    public static void HideSkillInfo()
    {
        if (Instance == null || Instance.infoRoot == null) return;
        Instance.infoRoot.gameObject.SetActive(false);
        Instance.SetRowVisible(true);
    }

    bool rowHidden;
    void SetRowVisible(bool on)
    {
        rowHidden = !on;
        if (statusRow != null) statusRow.gameObject.SetActive(on);
        if (AutoRow != null) AutoRow.gameObject.SetActive(on);
        if (!on && groove != null) groove.gameObject.SetActive(false);
    }

    void BuildInfo()
    {
        if (infoRoot != null) return;
        infoBack = UITheme.NewPanel(hud, new Color(0f, 0f, 0f, 0.9f), "SkillInfo");
        infoBack.raycastTarget = false;
        infoRoot = infoBack.rectTransform;
        infoRoot.anchorMin = new Vector2(0f, 0f);
        infoRoot.anchorMax = new Vector2(1f, 0f);
        infoRoot.pivot = new Vector2(0.5f, 0f);
        infoRoot.offsetMin = new Vector2(HpLeft, RowBottom - 2f);
        infoRoot.offsetMax = new Vector2(-24f, RowBottom + 88f);
        infoTitle = UITheme.NewText(infoRoot, "", 30f, new Color(0.24f, 0.9f, 1f), TextAlignmentOptions.TopLeft, "Title");
        infoTitle.textWrappingMode = TextWrappingModes.NoWrap;
        infoTitle.overflowMode = TextOverflowModes.Ellipsis;
        infoTitle.raycastTarget = false;
        UITheme.Stretch(infoTitle.rectTransform, 14f, 0f, 12f, 4f);
        infoBody = UITheme.NewText(infoRoot, "", 26f, Color.white, TextAlignmentOptions.BottomLeft, "Body");
        infoBody.textWrappingMode = TextWrappingModes.NoWrap;
        infoBody.overflowMode = TextOverflowModes.Ellipsis;
        infoBody.raycastTarget = false;
        UITheme.Stretch(infoBody.rectTransform, 14f, 4f, 12f, 0f);
    }

    // ━━━ 毎フレーム ━━━
    void LateUpdate()
    {
        // エリアの高さを、カードの列の上の辺に合わせる（1段・2段で変わる）
        if (panel == null || hud == null) return;
        RectTransform parent = panel.parent as RectTransform;
        float frameTop = 300f;
        if (skillBar != null && parent != null)
        {
            skillBar.GetWorldCorners(corners);
            Vector3 local = parent.InverseTransformPoint(corners[1]);
            frameTop = local.y - parent.rect.yMin + FrameAbove;
        }
        if (Mathf.Abs(panel.offsetMax.y - frameTop) > 0.5f)
        {
            panel.offsetMax = new Vector2(panel.offsetMax.x, frameTop);
            hud.offsetMin = new Vector2(0f, frameTop);
            hud.offsetMax = new Vector2(0f, frameTop + HudHeight);
        }

        // 状態の印：ある時だけ、印の数に合わせた長さの溝で出す
        if (groove != null && statusRow != null && !rowHidden)
        {
            int n = statusRow.Count;
            bool on = n > 0;
            if (groove.gameObject.activeSelf != on) groove.gameObject.SetActive(on);
            if (on) groove.sizeDelta = new Vector2(36f + n * (RowHeight - 14f + 6f), RowHeight);
        }
        hud.GetWorldCorners(corners);   // 浮かべた物の上の辺（説明の板・敵の姿は、これより上に出す）
        Canvas cv = panel.GetComponentInParent<Canvas>();
        Camera uiCam = cv != null && cv.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? cv.rootCanvas.worldCamera : null;
        PanelTopScreenY = RectTransformUtility.WorldToScreenPoint(uiCam, corners[1]).y;
        if (hpFrame != null)
        {
            hpFrame.GetWorldCorners(corners);
            BarTopScreenY = RectTransformUtility.WorldToScreenPoint(uiCam, corners[1]).y;
            float ph = cv != null ? cv.rootCanvas.pixelRect.height : Screen.height;
            BarTopFraction = ph > 0f ? Mathf.Clamp01(BarTopScreenY / ph) : 0f;
        }
    }

    // 装備しているスキルの消費MPの所に、ガラスの右の縁へ短い横線
    void RefreshTicks()
    {
        if (orbTicks == null || player == null || player.MaxMP <= 0f) return;
        List<int> costs = new List<int>();
        foreach (SkillButtonUI b in FindObjectsOfType<SkillButtonUI>())
            if (b != null && b.skill != null && b.skill.mpCost > 0 && !costs.Contains(b.skill.mpCost)) costs.Add(b.skill.mpCost);
        Sprite ts = null;
        while (ticks.Count < costs.Count)
        {
            Image t = ts != null ? UIArt.Icon(orbTicks, ts, "Tick") : UITheme.NewPanel(orbTicks, new Color(1f, 1f, 1f, 0.85f), "Tick");
            t.preserveAspect = false;
            t.raycastTarget = false;
            ticks.Add(t.rectTransform);
        }
        for (int i = 0; i < ticks.Count; i++)
        {
            bool on = i < costs.Count && costs[i] <= player.MaxMP;
            ticks[i].gameObject.SetActive(on);
            if (!on) continue;
            float hh = costs[i] / player.MaxMP;
            float y = hh * 2f - 1f;
            float x = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            RectTransform r = ticks[i];
            r.anchorMin = r.anchorMax = new Vector2(0.5f + x * 0.5f, hh);
            r.pivot = new Vector2(1f, 0.5f);
            r.sizeDelta = new Vector2(20f, 8f);
            r.anchoredPosition = new Vector2(4f, 0f);
        }
    }

    void Update()
    {
        if (player == null) return;

        if (player.CurrentHP < lastHP - 0.01f)
        {
            shakeT = ShakeTime;
            lagWait = 0.45f;
            LowHPWarning.Hit(lastHP - player.CurrentHP, player.MaxHP);
        }
        lastHP = player.CurrentHP;

        if (hpFrame != null)
        {
            float shake = 0f;
            if (shakeT > 0f)
            {
                shakeT -= Time.unscaledDeltaTime;
                shake = Mathf.Sin(shakeT * 90f) * 10f * Mathf.Clamp01(shakeT / ShakeTime);
            }
            hpFrame.anchoredPosition = hpHome + new Vector2(shake, 0f);
        }

        // HP
        SetHpNumber(player.CurrentHP, player.MaxHP);
        float ratio = player.HPRatio;
        if (hpBarFill != null)
        {
            hpBarFill.fillAmount = ratio;
            if (ratio > 0.5f) hpBarFill.color = new Color(0.36f, 0.78f, 0.3f);
            else if (ratio > 0.25f) hpBarFill.color = new Color(0.95f, 0.75f, 0.2f);
            else hpBarFill.color = new Color(0.85f, 0.2f, 0.15f);
            // ★ 2026-11-14 スキルの光（払った時）
            if (Time.unscaledTime < flashUntil)
            {
                float k = (flashUntil - Time.unscaledTime) / Mathf.Max(0.01f, flashLen);
                hpBarFill.color = Color.Lerp(hpBarFill.color, flashColor, Mathf.Clamp01(k) * (0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 30f)));
            }
        }
        // ★ 2026-11-14 枠がうっすら脈打つ（リスクの印）
        if (hpFrame != null)
        {
            if (frameImage == null) frameImage = hpFrame.GetComponent<Image>();
            if (frameImage != null)
            {
                Color want = HpFrameColor;
                foreach (Color c in pulses.Values) { want = Color.Lerp(HpFrameColor, c, 0.45f + 0.3f * Mathf.Sin(Time.unscaledTime * 5f)); break; }
                if (ratio <= 0.25f && player.CurrentHP > 0f) want = Color.Lerp(HpFrameColor, UITheme.Danger, 0.5f + 0.5f * Mathf.Sin(beat * Mathf.PI * 2f));   // HP が少ない：枠が赤く脈打つ
                frameImage.color = Color.Lerp(frameImage.color, want, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
            }
        }
        if (ratio >= lagValue) lagValue = ratio;
        else if ((lagWait -= Time.unscaledDeltaTime) <= 0f) lagValue = Mathf.MoveTowards(lagValue, ratio, Time.unscaledDeltaTime * 0.5f);
        if (hpLag != null) hpLag.fillAmount = lagValue;

        // HPが少ない：宝石を赤に替え、ハートと一緒に脈打たせる
        bool low = ratio <= 0.25f && player.CurrentHP > 0f;
        beat = low ? (beat + Time.unscaledDeltaTime * Mathf.Lerp(1.2f, 2.2f, 1f - ratio / 0.25f)) % 1f : 0f;
        float pulse = low ? 0.55f + 0.45f * Mathf.Sin(beat * Mathf.PI * 2f) : 0f;
        if (gem != null)
        {
            Sprite want = low && gemRed != null ? gemRed : gemNormal;
            if (gem.sprite != want) gem.sprite = want;
            gem.rectTransform.localScale = Vector3.one * (1f + 0.12f * pulse);
        }
        if (heartGlow != null) heartGlow.color = new Color(1f, 1f, 1f, pulse);

        // MP
        if (orbFill != null) orbFill.fillAmount = player.MPRatio;
        if (orbNumber != null)
        {
            int mp = Mathf.FloorToInt(Mathf.Max(0f, player.CurrentMP));
            if (mp != shownMp) { shownMp = mp; orbNumber.text = mp.ToString(); }
        }
        if ((tickRefresh -= Time.unscaledDeltaTime) <= 0f) { tickRefresh = 1f; RefreshTicks(); }
    }

    void SetHpNumber(float value, float max)
    {
        if (hpNumber == null) return;
        int v = Mathf.CeilToInt(Mathf.Max(0f, value)), m = Mathf.RoundToInt(max);
        if (v == shownHp && m == shownMaxHp) return;
        shownHp = v; shownMaxHp = m;
        hpNumber.text = v + " / " + m;
    }
}
