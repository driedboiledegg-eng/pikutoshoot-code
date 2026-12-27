using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 戦闘中のスキルのボタン（2026-12-26 作り直し。docs/UI_USABILITY_STUDY.md §7）
//   ・押したまま少しすべらせて狙い、離すと使う（中身は SkillSelectionController）。押して離すだけなら、いちばん近い敵へ
//   ・触る物なので丸い。木のふち・中にスキルの絵・下に使う MP
//   ・使えない時：待ち時間は暗い扇と残りの秒数、MP が足りない時は暗くして MP の数字を赤く。使えるようになった瞬間に輪が広がる
//   ・使えない間に長押しすると、詳しい説明（離すと消える）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SkillButtonUI : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
{
    [Header("=== スキル設定 ===")]
    public SkillBase skill;

    [Header("=== UI設定（コードで作るので未設定でよい）===")]
    public TextMeshProUGUI cooldownText;
    public Image cooldownOverlay;

    // 列の中の並び順（装備した順。SkillHandLayout）
    [HideInInspector] public int order;

    // 今このスキルが使えるか（その場で計り直す）
    public bool IsUsable => CanUseNow();

    public bool CanUseNow()
    {
        if (skill == null) return false;
        if (skill.CooldownRatio > 0f) return false;
        if (skill.PressAgainNow) return true;   // ★ 2026-11-16 王の玉座：座っている間にもう一度押すと立ち上がる（MP は要らない）
        if (skill.EffectLeft > 0f && !skill.CanRecastNow) return false;
        return !LackMP;
    }

    bool LackMP
    {
        get
        {
            PlayerController p = PlayerController.Current;
            return skill.mpCost > 0 && p != null && p.CurrentMP < PlayerSkillCaster.CostNow(skill.mpCost);
        }
    }

    static readonly Color IconOff = new Color(0.34f, 0.36f, 0.38f, 1f);
    static readonly Color CostMp = new Color(0.24f, 0.5f, 0.92f), CostHp = new Color(0.78f, 0.22f, 0.18f), CostOff = new Color(0.3f, 0.14f, 0.14f);

    bool built, wasReady = true, hpCost, selected;
    Image icon, ring, costTag;
    BattleNumber costText, coolText;
    TextMeshProUGUI stockText;
    float readyFlash, refuse;
    int shownCost = -1;

    void OnEnable() { HitFeedback.SkillFlash += OnSkillHit; }
    void OnDisable() { HitFeedback.SkillFlash -= OnSkillHit; pointer = None; }
    // ★ 2026-11-21 効き目の見分け：このスキルの当たりが入ったら、ふちが一瞬光る
    void OnSkillHit(SkillBase s) { if (s != null && s == skill) CardFlash.Play((RectTransform)transform); }

    // ━━━ 見た目 ━━━
    // 木のふちの丸とスキルの絵（装備の画面の並びの見本も同じ物を使う）
    public static Image Face(RectTransform root, SkillData data)
    {
        Image disc = BattleSkin.Picture(root, BattleSkin.WoodDisc, "Disc");
        UITheme.Stretch(disc.rectTransform);
        Image window = BattleSkin.Picture(disc.transform, BattleSkin.WhiteDisc, "Window");
        window.rectTransform.anchorMin = new Vector2(5f / 47f, 5f / 47f); window.rectTransform.anchorMax = new Vector2(42f / 47f, 42f / 47f);
        window.rectTransform.offsetMin = window.rectTransform.offsetMax = Vector2.zero;
        window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        Image img = BattleSkin.Picture(window.transform, data != null ? data.iconSprite : null, "Icon");
        img.preserveAspect = true;
        img.enabled = img.sprite != null;
        UITheme.Stretch(img.rectTransform);   // 絵 74 ドット＝窓 37 ドットのちょうど 2 倍
        return img;
    }

    void Build()
    {
        built = true;
        RectTransform root = (RectTransform)transform;
        for (int i = root.childCount - 1; i >= 0; i--) root.GetChild(i).gameObject.SetActive(false);   // プレハブに元から入っていた中身は使わない
        LayoutElement le = GetComponent<LayoutElement>();
        if (le != null) le.enabled = false;

        // 指を受ける所（見た目より少し広い）
        Image hit = GetComponent<Image>();
        if (hit == null) hit = gameObject.AddComponent<Image>();
        hit.sprite = null; hit.color = Color.clear; hit.raycastTarget = true;
        hit.raycastPadding = Vector4.one * -6f;

        ring = BattleSkin.Picture(root, Pix.OrbitRing(51, 0), "Ring");
        ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        ring.rectTransform.sizeDelta = Vector2.one * 51f * BattleSkin.Dot;

        icon = Face(root, skill.skillData);
        Transform window = icon.transform.parent;
        cooldownOverlay = BattleSkin.Picture(window, BattleSkin.WhiteDisc, "Cooldown");
        cooldownOverlay.type = Image.Type.Filled;
        cooldownOverlay.fillMethod = Image.FillMethod.Radial360;
        cooldownOverlay.fillOrigin = (int)Image.Origin360.Top;
        UITheme.Stretch(cooldownOverlay.rectTransform);

        coolText = BattleNumber.Create(root, false, 0.5f, "Seconds");
        UITheme.Stretch(coolText.Rect, 0f, 10f, 0f, 0f);

        hpCost = skill.hpCostRatio > 0f;
        costTag = BattleSkin.Picture(root, BattleSkin.CostTag, "Cost");
        RectTransform cr = costTag.rectTransform;
        cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0f);
        cr.sizeDelta = new Vector2(76f, 40f);
        cr.anchoredPosition = new Vector2(0f, 20f);
        costText = BattleNumber.Create(cr, true, 0.5f);
        UITheme.Stretch(costText.Rect);
        if (hpCost) costText.Set(Mathf.RoundToInt(skill.hpCostRatio * 100f) + "%");
        costTag.gameObject.SetActive(hpCost || skill.mpCost > 0);

        // ストック（2 以上貯まるスキルだけ）
        stockText = NewText(root, 40f, new Color(1f, 0.93f, 0.66f), TextAlignmentOptions.TopRight);
        UITheme.Stretch(stockText.rectTransform, 0f, 0f, 2f, 0f);
        wasReady = CanUseNow();
    }

    static TextMeshProUGUI NewText(Transform parent, float size, Color color, TextAlignmentOptions align)
    {
        TextMeshProUGUI t = UITheme.NewTextExact(parent, "", size, color, align, "Text");
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        TextOutline.Set(t, 0.28f, BattleSkin.Ink);
        return t;
    }

    public void SetSelected(bool value) => selected = value;
    public bool Beckon { get; set; }   // ★ 2026-12-26 案内：使ってほしい間、ふちが金に脈打つ（SkillCoach）

    void Update()
    {
        if (skill == null) return;
        if (!built) Build();
        CheckLongPress();

        float dt = Time.unscaledDeltaTime, cd = skill.CooldownRatio, effect = skill.EffectLeft;
        bool usable = CanUseNow(), waiting = cd > 0f, working = !waiting && effect > 0f, lack = !hpCost && LackMP;

        // 待ち時間：残りの分だけ暗い扇と秒数。効き目の間：青い扇
        cooldownOverlay.enabled = waiting || working;
        cooldownOverlay.fillClockwise = false;
        cooldownOverlay.fillAmount = waiting ? cd : 1f - skill.EffectProgress;
        cooldownOverlay.color = waiting ? new Color(0.03f, 0.05f, 0.06f, 0.72f) : new Color(0.3f, 0.62f, 1f, 0.42f);
        string sec = waiting ? Mathf.CeilToInt(cd * skill.cooldown).ToString() : "";
        coolText.Set(sec);

        icon.color = Color.Lerp(icon.color, usable || working ? Color.white : IconOff, 1f - Mathf.Exp(-14f * dt));
        if (!hpCost)
        {
            int cost = PlayerSkillCaster.CostNow(skill.mpCost);
            if (cost != shownCost) { shownCost = cost; costText.Set(cost.ToString()); }
        }
        costTag.color = hpCost ? CostHp : lack ? CostOff : CostMp;
        costText.Tint = lack ? new Color(1f, 0.45f, 0.36f) : (Color)BattleSkin.Text;

        int max = skill.TotalMaxStocks;
        stockText.enabled = max >= 2;
        if (max >= 2) { string st = "×" + skill.TotalStocks; if (stockText.text != st) stockText.text = st; }

        // 使えるようになった瞬間：輪が広がって消える。狙っている間：こはくの輪
        if (usable && !wasReady) readyFlash = 1f;
        wasReady = usable;
        readyFlash = Mathf.Max(0f, readyFlash - dt * 1.8f);
        refuse = Mathf.Max(0f, refuse - dt * 4f);
        ring.enabled = selected || Beckon || readyFlash > 0f;
        ring.color = selected ? new Color(1f, 0.82f, 0.4f, 1f) : new Color(1f, 0.95f, 0.78f, readyFlash);
        ring.rectTransform.localScale = Vector3.one * (selected ? 1f : 1.35f - 0.35f * readyFlash);
        if (Beckon && !selected)
        {
            float beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
            ring.color = new Color(1f, 0.82f, 0.4f, 0.35f + 0.65f * beat);
            ring.rectTransform.localScale = Vector3.one * (1.02f + 0.1f * beat);
        }

        float size = selected ? 1.06f : pointer != None ? 0.95f : 1f + 0.08f * readyFlash;
        transform.localScale = Vector3.one * Mathf.Lerp(transform.localScale.x, size, 1f - Mathf.Exp(-22f * dt));
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(refuse * 18f) * 6f * refuse);   // 使えない時に押すと、小さく首を振る
    }

    // ━━━ 指 ━━━
    const int None = int.MinValue;
    const float LongPressSeconds = 0.35f;
    int pointer = None;
    bool aiming, full;
    float pressTime;

    SkillSelectionController Controller()
    {
        Canvas c = GetComponentInParent<Canvas>();
        return SkillSelectionController.Ensure(c != null ? c.rootCanvas : FindObjectOfType<Canvas>());
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (skill == null || pointer != None) return;
        if (!TutorialGate.AllowsUI(transform)) return;   // ★ チュートリアルの案内中は、案内しているボタンだけ
        SkillSelectionController c = Controller();
        if (c == null) return;
        aiming = CanUseNow();
        if (aiming && !c.BeginAim(this, e.position)) return;   // ほかの指で狙っている・止まっている
        pointer = e.pointerId;
        pressTime = Time.unscaledTime;
        full = false;
        if (!aiming) refuse = 1f;
        Haptics.Light();
    }

    public void OnDrag(PointerEventData e)
    {
        if (e.pointerId == pointer && aiming) SkillSelectionController.Instance?.MoveAim(this, e.position);
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (e.pointerId != pointer) return;
        pointer = None;
        SkillSelectionController c = SkillSelectionController.Instance;
        if (c == null) return;
        if (aiming) c.EndAim(this, e.position);
        else if (full) c.HideFull();
    }

    void CheckLongPress()
    {
        if (pointer == None || aiming || full || Time.unscaledTime - pressTime < LongPressSeconds) return;
        full = true;
        Controller()?.ShowFull(this);
        Haptics.Light();
    }

    // プレハブの Button の OnClick から呼ばれる古い入口（何もしない。参照されているので残す）
    public void OnSkillButtonPressed() { }
}
