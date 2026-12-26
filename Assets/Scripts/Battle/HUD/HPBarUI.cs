using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 自分の板（2026-12-26 作り直し。docs/UI_USABILITY_STUDY.md §7）
//   上は敵、下は自分。左下に HP と MP の板（数字を大きく）、その上に自動のスキルと状態の印、右下にスキルのボタン（SkillHandLayout）
//   ・下いっぱいの板はやめた（戦場を広く見せる）。戦いの間は、自機の足元の弧（PlayerFootHp）で残りが分かる
//   ・減った分は淡く残ってから縮む。25% 以下でふちと数字が赤く脈打つ
//   ・速さ・自動・見え方のボタンは、右上の一時停止の左に並べる（戦いの間はあまり押さないので）
//   ・設定「利き手：左」で、スキルのボタンと左右を入れ替える
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HPBarUI : MonoBehaviour
{
    [Header("前の HP・MP のバー（使わない。隠す）")]
    public Image hpBarFill;
    public Image mpBarFill;

    [Header("プレイヤー")]
    public PlayerController player;

    // ━━━ 並び（1080 幅の単位。下・横の辺からの距離）━━━
    const float Side = 24f, Bottom = 36f, D = BattleSkin.Dot;
    const float PlateW = BattleSkin.MeW * D, PlateH = BattleSkin.MeH * D;
    const float AutoSize = 92f, RowGap = 10f, StatusSize = 46f;
    const float LowRatio = 0.25f, ShakeTime = 0.25f;

    public static HPBarUI Instance { get; private set; }
    public static RectTransform AutoRow { get; private set; }
    public static float AutoBadgeSize => AutoSize;
    // 自分の板の上の辺（画面の下からの高さ・ピクセル）。詳しい板・敵の姿は、これより上に出す
    public static float PanelTopScreenY { get; private set; }
    // 同じ高さを、画面の高さに対する割合で（0〜1）。カメラ・画面の外の印が使う
    public static float BarTopFraction { get; private set; }

    RectTransform hud, plate, info;
    Image hpFill, hpLag, hpFlash, mpFill;
    BattleNumber hpText, hpMaxText, mpText;
    TextMeshProUGUI infoTitle, infoBody;
    StatusIconRow statusRow;
    readonly List<Image> ticks = new List<Image>();
    readonly Vector3[] corners = new Vector3[4];
    float lag = 1f, lagWait, lastHP, shake, beat, tickRefresh;
    int shownHp = -1, shownMax = -1, shownMp = -1;
    bool leftHand;

    // ★ 2026-11-14 スキルから HP のバーを光らせる
    //   FlashHp：バーがその色に光って戻る（荒熊の怒りで HP を払う時）。Pulse：板がその色でうっすら脈打つ（半魔の目覚めの ×1.5 のリスク）
    static Color flashColor; static float flashUntil, flashLen;
    static readonly Dictionary<object, Color> pulses = new Dictionary<object, Color>();
    public static void FlashHp(Color color, float seconds) { flashColor = color; flashUntil = Time.unscaledTime + seconds; flashLen = seconds; }
    public static void Pulse(object key, Color color) { if (key != null) pulses[key] = color; }
    public static void StopPulse(object key) { if (key != null) pulses.Remove(key); }

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) { Instance = null; AutoRow = null; PanelTopScreenY = 0f; BarTopFraction = 0f; } }

    void Start()
    {
        BattleHUDArt.Apply(this);   // 一時停止ボタンなど
        OffscreenArrows.Ensure();   // ★ 2026-12-08 画面の外の敵の矢印
        Build();
        lastHP = player != null ? player.CurrentHP : 0f;
        lag = player != null ? player.HPRatio : 1f;
        LowHPWarning.Create(this);
        PlayerFootHp.Create(player);
    }

    // 前のバーは絵だけ消す（この部品が同じ所に付いているので、物ごと止めると HP の板も止まる）
    static void Hide(Image fill)
    {
        if (fill == null || fill.transform.parent == null) return;
        foreach (Graphic g in fill.transform.parent.GetComponentsInChildren<Graphic>(true)) g.enabled = false;
    }

    void Build()
    {
        Canvas canvas = hpBarFill != null ? hpBarFill.GetComponentInParent<Canvas>(true) : FindObjectOfType<Canvas>();
        if (canvas == null) return;
        Transform root = canvas.rootCanvas.transform;
        Hide(hpBarFill); Hide(mpBarFill);
        GameObject gold = GameObject.Find("GoldText");   // ゴールドの数字は戦闘中は出さない
        if (gold != null) gold.SetActive(false);

        hud = UITheme.NewRect("PlayerHud", root);
        hud.SetAsFirstSibling();
        hud.anchorMin = Vector2.zero; hud.anchorMax = new Vector2(1f, 0f);
        hud.pivot = new Vector2(0.5f, 0f);
        hud.offsetMin = Vector2.zero; hud.offsetMax = new Vector2(0f, Bottom + PlateH + RowGap + AutoSize);

        // HP・MP の板
        plate = BattleSkin.Picture(hud, BattleSkin.MePlate, "MePlate").rectTransform;
        plate.sizeDelta = new Vector2(PlateW, PlateH);
        hpLag = BattleSkin.Fill(plate, BattleSkin.HpWell, BattleSkin.White, "Lag");
        hpLag.color = new Color(0.96f, 0.89f, 0.71f);
        hpFill = BattleSkin.Fill(plate, BattleSkin.HpWell, BattleSkin.Bar(BattleSkin.Green, BattleSkin.HpWell), "HP");
        hpFlash = BattleSkin.Fill(plate, BattleSkin.HpWell, BattleSkin.White, "Flash");
        mpFill = BattleSkin.Fill(plate, BattleSkin.MpWell, BattleSkin.Bar(BattleSkin.Blue, BattleSkin.MpWell), "MP");
        foreach (float r in new[] { 0.25f, 0.5f, 0.75f }) Tick(BattleSkin.HpWell, r, "Notch");
        hpText = Num(plate, false, 1f, 24, 11, 48, 12);
        hpMaxText = Num(plate, true, 0f, 73, 14, 28, 9);
        hpMaxText.Tint = BattleSkin.TextDim;
        mpText = Num(plate, true, 1f, 19, 39, 19, 9);

        BuildRow();
        BuildInfo();
        BuildTopButtons(root);
        // 長押し（武器の軌道を広げる）を邪魔しない。自動のスキルの印だけは押せる
        foreach (Graphic g in hud.GetComponentsInChildren<Graphic>(true))
            if (AutoRow == null || !g.transform.IsChildOf(AutoRow)) g.raycastTarget = false;
        PlaceSides();
    }

    // ドットの数字（場所はドット）
    static BattleNumber Num(RectTransform parent, bool small, float align, int x, int y, int w, int h)
    {
        BattleNumber n = BattleNumber.Create(parent, small, align);
        BattleSkin.TopLeft(n.Rect, x * D, y * D, w * D, h * D);
        return n;
    }

    static TextMeshProUGUI Text(RectTransform parent, float size, TextAlignmentOptions align, float x, float y, float w, float h)
    {
        TextMeshProUGUI t = UITheme.NewTextExact(parent, "", size, BattleSkin.Text, align, "Text");
        t.textWrappingMode = TextWrappingModes.NoWrap;
        TextOutline.Set(t, 0.24f, BattleSkin.Ink);
        BattleSkin.TopLeft(t.rectTransform, x, y, w, h);
        return t;
    }

    Image Tick(RectInt well, float r, string n)
    {
        Image t = BattleSkin.Picture(plate, BattleSkin.White, n);
        t.color = BattleSkin.Ink;
        BattleSkin.TopLeft(t.rectTransform, (well.x + 1 + Mathf.Round((well.width - 2) * r)) * D, (well.y + 1) * D, D, (well.height - 2) * D);
        return t;
    }

    void BuildRow()
    {
        HPBarUI self = this;
        statusRow = StatusIconRow.Create(hud, StatusSize, 6f, true, () => self != null && self.player != null ? self.player.gameObject : null);

        AutoRow = UITheme.NewRect("AutoSkillRow", hud);
        AutoRow.sizeDelta = new Vector2(560f, AutoSize);
        HorizontalLayoutGroup hl = AutoRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        hl.spacing = 6f;
        hl.childControlWidth = hl.childControlHeight = false;
        hl.childForceExpandWidth = hl.childForceExpandHeight = false;
        Transform old = hud.parent.Find("AutoSkillRow");   // この板ができる前に仮に置いた列
        if (old != null)
        {
            while (old.childCount > 0)
            {
                Transform c = old.GetChild(0);
                c.SetParent(AutoRow, false);
                ((RectTransform)c).sizeDelta = new Vector2(AutoSize, AutoSize);
            }
            Destroy(old.gameObject);
        }
    }

    // 右上：見え方・自動・速さ（一時停止の左）
    void BuildTopButtons(Transform root)
    {
        RectTransform top = UITheme.NewRect("BattleTopButtons", root);
        top.anchorMin = top.anchorMax = top.pivot = new Vector2(1f, 1f);
        top.sizeDelta = new Vector2(304f, BattleHUDLayout.PauseSize);
        top.anchoredPosition = new Vector2(-14f - BattleHUDLayout.PauseSize - 6f, -BattleHUDLayout.SafeTop(root.GetComponent<Canvas>()) - BattleHUDLayout.Row2Top);
        const float h = BattleHUDLayout.PauseSize;
        BattleControls.CreateHudZoomButton(top, new Vector2(0f, 0f), 112f, h);
        BattleControls.CreateHudAutoButton(top, new Vector2(118f, 0f), 96f, h);
        BattleControls.CreateHudSpeedButton(top, new Vector2(220f, 0f), 84f, h);
        HitPad.Add(BattleControls.HudZoomButton, 12f, 30f, 3f, 14f);
        HitPad.Add(BattleControls.HudAutoButton, 3f, 30f, 3f, 14f);
        HitPad.Add(BattleControls.HudSpeedButton, 3f, 30f, 3f, 14f);
    }

    // スキルのボタンの反対側に置く
    void PlaceSides()
    {
        leftHand = GameSettings.LeftHand;
        void Put(RectTransform r, float y) { r.anchorMin = r.anchorMax = r.pivot = new Vector2(leftHand ? 1f : 0f, 0f); r.anchoredPosition = new Vector2(leftHand ? -Side : Side, y); }
        Put(plate, Bottom); Put(AutoRow, Bottom + PlateH + RowGap); Put(info, Bottom + PlateH + RowGap); Put(statusRow.Rect, Bottom + PlateH + RowGap);
        statusRow.Rect.sizeDelta = new Vector2(PlateW, StatusSize);
        AutoRow.GetComponent<HorizontalLayoutGroup>().childAlignment = leftHand ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
    }

    // ━━━ スキルを狙っている間の短い説明（自動のスキルの段の所に出す。戦場は隠さない）━━━
    void BuildInfo()
    {
        Image back = BattleSkin.Picture(hud, BattleSkin.Board(116, 23), "SkillInfo");
        info = back.rectTransform;
        info.sizeDelta = new Vector2(116f * D, 23f * D);
        infoTitle = Text(info, 34f, TextAlignmentOptions.Left, 18f, 8f, 430f, 40f);
        infoBody = Text(info, 30f, TextAlignmentOptions.Left, 18f, 46f, 430f, 38f);
        info.gameObject.SetActive(false);
    }

    public static void ShowSkillInfo(string title, string body, Color accent)
    {
        if (Instance == null || Instance.info == null) return;
        Instance.info.gameObject.SetActive(true);
        Instance.infoTitle.text = title;
        Instance.infoBody.text = body;
        Instance.SetRowVisible(false);
    }

    public static void HideSkillInfo()
    {
        if (Instance == null || Instance.info == null) return;
        Instance.info.gameObject.SetActive(false);
        Instance.SetRowVisible(true);
    }

    void SetRowVisible(bool on)
    {
        if (statusRow != null) statusRow.gameObject.SetActive(on);
        if (AutoRow != null) AutoRow.gameObject.SetActive(on);
    }

    // ━━━ 毎フレーム ━━━
    void LateUpdate()
    {
        if (hud == null) return;
        if (leftHand != GameSettings.LeftHand) PlaceSides();
        // 状態の印は、自動のスキルがあればその上
        float y = Bottom + PlateH + RowGap + (AutoRow.childCount > 0 && GameSettings.AutoSkillIcon != 2 ? AutoSize + 8f : 0f);
        RectTransform sr = statusRow.Rect;
        if (!Mathf.Approximately(sr.anchoredPosition.y, y)) sr.anchoredPosition = new Vector2(sr.anchoredPosition.x, y);

        Canvas cv = hud.GetComponentInParent<Canvas>().rootCanvas;
        Camera uiCam = cv.renderMode != RenderMode.ScreenSpaceOverlay ? cv.worldCamera : null;
        hud.GetWorldCorners(corners);
        PanelTopScreenY = RectTransformUtility.WorldToScreenPoint(uiCam, corners[1]).y;
        float h = cv.pixelRect.height;
        BarTopFraction = h > 0f ? Mathf.Clamp01((Bottom + PlateH) * cv.scaleFactor / h) : 0f;
    }

    void Update()
    {
        if (player == null || plate == null) return;
        float dt = Time.unscaledDeltaTime, ratio = player.HPRatio;

        if (player.CurrentHP < lastHP - 0.01f)
        {
            shake = ShakeTime;
            lagWait = 0.45f;
            LowHPWarning.Hit(lastHP - player.CurrentHP, player.MaxHP);
        }
        lastHP = player.CurrentHP;
        shake = Mathf.Max(0f, shake - dt);
        plate.anchoredPosition = new Vector2((leftHand ? -Side : Side) + Mathf.Round(Mathf.Sin(shake * 90f) * 2.5f * shake / ShakeTime) * D, Bottom);

        // HP
        hpFill.fillAmount = ratio;
        if (ratio >= lag) lag = ratio;
        else if ((lagWait -= dt) <= 0f) lag = Mathf.MoveTowards(lag, ratio, dt * 0.5f);
        hpLag.fillAmount = lag;
        int hp = Mathf.CeilToInt(Mathf.Max(0f, player.CurrentHP)), max = Mathf.RoundToInt(player.MaxHP);
        if (hp != shownHp) { shownHp = hp; hpText.Set(hp.ToString()); }
        if (max != shownMax) { shownMax = max; hpMaxText.Set("/" + max); }

        bool low = ratio <= LowRatio && player.CurrentHP > 0f;
        beat = low ? (beat + dt * Mathf.Lerp(1.2f, 2.2f, 1f - ratio / LowRatio)) % 1f : 0f;
        float pulse = low ? 0.5f + 0.5f * Mathf.Sin(beat * Mathf.PI * 2f) : 0f;
        Sprite bar = BattleSkin.Bar(low ? BattleSkin.Red : BattleSkin.Green, BattleSkin.HpWell);
        if (hpFill.sprite != bar) hpFill.sprite = bar;
        hpText.Tint = low ? Color.Lerp(new Color(1f, 0.5f, 0.4f), Color.white, pulse) : (Color)BattleSkin.Text;

        // スキルの光（払った時）と、板の脈（リスクの印）
        Color fc = flashColor; fc.a = 0f; hpFlash.fillAmount = ratio;
        if (Time.unscaledTime < flashUntil) fc.a = Mathf.Clamp01((flashUntil - Time.unscaledTime) / Mathf.Max(0.01f, flashLen)) * (0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 30f));
        hpFlash.color = fc;
        Color want = low ? Color.Lerp(Color.white, new Color(1f, 0.5f, 0.45f), pulse) : Color.white;
        foreach (Color c in pulses.Values) { want = Color.Lerp(want, c, 0.35f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f)); break; }
        Image pi = plate.GetComponent<Image>();
        pi.color = Color.Lerp(pi.color, want, 1f - Mathf.Exp(-8f * dt));

        // MP
        mpFill.fillAmount = player.MPRatio;
        int mp = Mathf.FloorToInt(Mathf.Max(0f, player.CurrentMP));
        if (mp != shownMp) { shownMp = mp; mpText.Set(mp.ToString()); }
        if ((tickRefresh -= dt) <= 0f) { tickRefresh = 1f; RefreshTicks(); }
    }

    // MP のバーに、装備しているスキルの消費の所の刻み
    void RefreshTicks()
    {
        if (player.MaxMP <= 0f) return;
        List<int> costs = new List<int>();
        foreach (SkillButtonUI b in FindObjectsOfType<SkillButtonUI>())
            if (b.skill != null && b.skill.mpCost > 0 && b.skill.mpCost < player.MaxMP && !costs.Contains(b.skill.mpCost)) costs.Add(b.skill.mpCost);
        while (ticks.Count < costs.Count) ticks.Add(Tick(BattleSkin.MpWell, 0f, "Cost"));
        for (int i = 0; i < ticks.Count; i++)
        {
            ticks[i].gameObject.SetActive(i < costs.Count);
            if (i >= costs.Count) continue;
            RectInt w = BattleSkin.MpWell;
            ticks[i].rectTransform.anchoredPosition = new Vector2((w.x + 1 + Mathf.Round((w.width - 2) * costs[i] / player.MaxMP)) * D, -(w.y + 1) * D);
            ticks[i].raycastTarget = false;
        }
    }
}
