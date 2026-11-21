using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// 戦闘中のスキルボタン
//
// 【前の問題】
//  白い四角に残り秒数が出るだけで、何のスキルか分からず、
//  使えるのか使えないのかも一目で分からなかった。
//
// 【直した点】
//  ・ホーム画面のカードと同じ作りにして、アイコン・名前・
//    レア度の色・消費MPを出す
//  ・クールタイム中は時計回りに暗くなり、残り秒数を大きく出す
//  ・MPが足りない時も暗くして「MP不足」と出す
//  ・使えるようになった瞬間に縁が光る
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SkillButtonUI : MonoBehaviour,
    IPointerDownHandler,
    IPointerUpHandler,
    IDragHandler
{
    [Header("=== スキル設定 ===")]
    public SkillBase skill;

    [Header("=== UI設定（コードで作るので未設定でよい）===")]
    public TextMeshProUGUI cooldownText;
    public Image cooldownOverlay;
    Image clockFace, clockHand;   // ★ 2026-11-14 時計：半透明の面（発動中は青・CT は黒）＋一周する扇（cooldownOverlay）＋針

    [Header("=== タップキャンセルの設定 ===")]
    [Tooltip("タップ系スキルで、この距離以上離れた場所で\n" +
             "指を離すとキャンセルになる（ピクセル単位）")]
    public float tapCancelDistance = 100f;

    static readonly Color CardColor = new Color(0.13f, 0.12f, 0.19f, 0.96f);

    // ドラッグ系スキルかどうか
    private DragSkillBase dragSkill;

    // タップ系スキルの状態管理
    private bool isTapPressing = false;
    private Vector2 tapStartPos, tapLastPos;
    // ★ 2026-10-31 長押しで詳しい説明（指を離すと消える）。タップは選ぶだけ（説明は下の専用エリアに短く）
    private float tapStartTime;
    private bool longPressed;
    const float LongPressSeconds = 0.4f;

    // ★ 今このスキルが使えるか（選択できるか）
    //
    //   Updateで計算した値を覚えておくと、
    //   まだ一度もUpdateが走っていない瞬間に押された時、
    //   「使えない」扱いになって何も起きなくなる。
    //   その場で計し直す。
    public bool IsUsable => CanUseNow();

    public bool CanUseNow()
    {
        if (skill == null) return false;
        if (skill.CooldownRatio > 0f) return false;
        if (skill.PressAgainNow) return true;   // ★ 2026-11-16 王の玉座：座っている間にもう一度押すと立ち上がる（MP は要らない）

        PlayerController p = FindPlayer();
        if (skill.mpCost > 0 && p != null && p.CurrentMP < PlayerSkillCaster.CostNow(skill.mpCost))
            return false;

        return true;
    }

    // ★ 列の中の並び順（装備した順。SkillHandLayout）
    [HideInInspector] public int order;

    // コードで作る部品
    bool built;
    Image selectionFrame;
    bool isSelected;
    Image background;
    Image frame;
    Image iconGlow;
    Image iconImage;
    Image mpPill;
    TextMeshProUGUI nameText;
    TextMeshProUGUI mpText;
    TextMeshProUGUI stateText;
    TextMeshProUGUI stockText;   // ★ 2026-11-14 ストック（ため回数）が 2 以上の時、窓の左上に「×2」
    Color accent = Color.gray;

    bool wasReady;
    float readyFlash;

    void Start()
    {
        dragSkill = skill as DragSkillBase;
    }

    // ★ 2026-11-21 効き目の見分け：このスキルの当たりが入ったら、札の縁が一瞬光る
    void OnEnable() { HitFeedback.SkillFlash += OnSkillHit; }
    void OnDisable() { HitFeedback.SkillFlash -= OnSkillHit; }
    void OnSkillHit(SkillBase s) { if (s != null && s == skill) CardFlash.Play((RectTransform)transform); }

    void Update()
    {
        CheckLongPress();
        if (skill == null) return;

        if (dragSkill == null) dragSkill = skill as DragSkillBase;

        BuildCard();
        UpdateCooldownUI();
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // カードの見た目を1回だけ組み立てる
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void BuildCard()
    {
        if (built) return;
        built = true;

        RectTransform root = (RectTransform)transform;

        // プレハブに元から入っていた中身は使わない
        for (int i = root.childCount - 1; i >= 0; i--)
            root.GetChild(i).gameObject.SetActive(false);

        SkillData data = skill != null ? skill.skillData : null;
        int rarity = data != null ? Mathf.Clamp(data.rarity, 0, 4) : 0;
        accent = ItemCardView.RarityColor(rarity);

        // カード本体（ここで指を受ける。見た目は枠の絵に任せるので透明）
        background = GetComponent<Image>();
        if (background == null) background = gameObject.AddComponent<Image>();
        background.sprite = null;
        background.color = new Color(0f, 0f, 0f, 0f);
        background.raycastTarget = true;

        // ★ 選んでいる間の光（白っぽい縁が脈打つ。2026-10-22：レア度の光と分けるため、枠の後ろの柔らかい光＋縁）
        selectionFrame = NewImage(root, GeneratedSprites.RadialGlow, new Color(1f, 0.95f, 0.8f, 0.8f));
        Stretch(selectionFrame.rectTransform, -34f, -30f, -34f, -38f);
        selectionFrame.gameObject.SetActive(false);

        // ★ レア度の枠（2026-10-22 生成AIの素材。C＝木枠 … UR＝聖なる遺物）。窓の位置がそろうように置く
        RarityFrames.Layout layout = RarityFrames.LayoutFor(rarity);
        Sprite frameSprite = RarityFrames.Frame(rarity);
        frame = NewImage(root, frameSprite, Color.white);
        RectTransform frameRect = frame.rectTransform;
        if (frameSprite != null)
            frame.gameObject.AddComponent<RarityFrameFitter>().layout = layout;
        else
        {
            frame.sprite = GeneratedSprites.RoundedRectThickOutline;
            frame.type = Image.Type.Sliced;
            frame.color = accent;
            Stretch(frameRect, 0f, 0f, 0f, 0f);
        }

        // アイコンの後光（窓の中）
        iconGlow = NewImage(frameRect, GeneratedSprites.RadialGlow,
            new Color(accent.r, accent.g, accent.b, 0.28f));
        RarityFrames.AnchorTo(iconGlow.rectTransform, layout.window);

        // アイコン（窓の中）
        iconImage = NewImage(frameRect, data != null ? data.iconSprite : null, Color.white);
        iconImage.preserveAspect = true;
        iconImage.enabled = data != null && data.iconSprite != null;
        RarityFrames.AnchorTo(iconImage.rectTransform, layout.window, 6f);

        // スキル名（下の紙の帯に墨で）
        nameText = NewText(frameRect, skill != null ? skill.skillName : "", 24f,
            UITheme.Text, TextAlignmentOptions.Center);
        nameText.textWrappingMode = TextWrappingModes.NoWrap;
        nameText.enableAutoSizing = true;
        nameText.fontSizeMin = 12f;
        nameText.fontSizeMax = 24f;
        RarityFrames.AnchorTo(nameText.rectTransform, layout.name, 3f);

        // ★ 2026-11-14 時計の UI：半透明の面（発動中は青・クールタイムは黒）の上を、扇が時計回りに一周するまで埋まっていく。針も回る
        clockFace = NewImage(frameRect, GeneratedSprites.Circle, new Color(0f, 0f, 0f, 0.6f));
        RarityFrames.AnchorTo(clockFace.rectTransform, layout.window, 4f);
        clockFace.gameObject.SetActive(false);
        cooldownOverlay = NewImage(frameRect, GeneratedSprites.Circle, new Color(1f, 1f, 1f, 0.22f));
        cooldownOverlay.type = Image.Type.Filled;
        cooldownOverlay.fillMethod = Image.FillMethod.Radial360;
        cooldownOverlay.fillOrigin = (int)Image.Origin360.Top;
        cooldownOverlay.fillClockwise = true;
        cooldownOverlay.fillAmount = 0f;
        RarityFrames.AnchorTo(cooldownOverlay.rectTransform, layout.window, 4f);
        cooldownOverlay.gameObject.SetActive(false);
        clockHand = NewImage(cooldownOverlay.transform, null, new Color(1f, 1f, 1f, 0.9f));   // 窓の真ん中から上へ伸びる針（扇の子にして真ん中に合わせる）
        clockHand.rectTransform.anchorMin = clockHand.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        clockHand.rectTransform.pivot = new Vector2(0.5f, 0f);
        clockHand.rectTransform.anchoredPosition = Vector2.zero;

        // 残り秒数（窓の中）
        cooldownText = NewText(frameRect, "", 46f, Color.white, TextAlignmentOptions.Center);
        cooldownText.textWrappingMode = TextWrappingModes.NoWrap;
        cooldownText.enableAutoSizing = true;      // 山に重なって小さくなっても収まるように
        cooldownText.fontSizeMin = 14f;
        cooldownText.fontSizeMax = 46f;
        RarityFrames.AnchorTo(cooldownText.rectTransform, layout.window);
        cooldownText.gameObject.SetActive(false);

        // 「MP不足」などの状態（窓の下のほう）
        stateText = NewText(frameRect, "", 20f, new Color(1f, 0.5f, 0.5f), TextAlignmentOptions.Bottom);
        stateText.textWrappingMode = TextWrappingModes.NoWrap;
        RarityFrames.AnchorTo(stateText.rectTransform, layout.window, 4f);
        stateText.gameObject.SetActive(false);

        // ★ 2026-11-14 ストックの数（窓の左上「×2」。ストックが 2 以上貯まるスキルだけ）
        stockText = NewText(frameRect, "", 22f, new Color(1f, 0.95f, 0.75f), TextAlignmentOptions.TopLeft);
        stockText.textWrappingMode = TextWrappingModes.NoWrap;
        stockText.fontStyle = FontStyles.Bold;
        stockText.outlineWidth = 0.25f;
        RarityFrames.AnchorTo(stockText.rectTransform, layout.window, 5f);
        stockText.gameObject.SetActive(false);

        // 消費の札（右上：MPは青、HPを使うスキルは赤で「HP15%」）
        bool hpCost = skill != null && skill.hpCostRatio > 0f;
        Sprite tag = hpCost ? RarityFrames.TagHP : RarityFrames.TagMP;
        mpPill = NewImage(root, tag, Color.white);
        if (tag == null)
        {
            mpPill.sprite = GeneratedSprites.RoundedRect;
            mpPill.type = Image.Type.Sliced;
            mpPill.color = hpCost ? new Color(0.6f, 0.15f, 0.12f) : new Color(0.15f, 0.3f, 0.55f, 0.95f);
        }
        RectTransform mpRect = mpPill.rectTransform;
        mpRect.anchorMin = mpRect.anchorMax = new Vector2(1f, 1f);
        mpRect.pivot = new Vector2(1f, 1f);
        // 大きさはカードに合わせる（山で小さくなった時も）
        mpRect.anchorMin = new Vector2(0.56f, 0.84f);
        mpRect.anchorMax = new Vector2(1.03f, 0.99f);
        mpRect.offsetMin = mpRect.offsetMax = Vector2.zero;

        mpText = NewText(mpRect, "", 19f, Color.white, TextAlignmentOptions.Center);
        mpText.textWrappingMode = TextWrappingModes.NoWrap;
        mpText.enableAutoSizing = true;
        mpText.fontSizeMin = 8f;
        mpText.fontSizeMax = 19f;
        Stretch(mpText.rectTransform, 14f, 2f, 10f, 0f);

        int cost = skill != null ? skill.mpCost : 0;
        mpText.text = hpCost ? $"HP{Mathf.RoundToInt(skill.hpCostRatio * 100f)}%" : $"MP {cost}";
        mpPill.gameObject.SetActive(cost > 0 || hpCost);

        // ★ SSR・UR の枠の光（絵には入れず、コードで）
        if (frameSprite != null) CardShine.Attach(frameRect, rarity);
    }

    // ★ 選択状態の見た目
    public void SetSelected(bool value)
    {
        isSelected = value;

        if (selectionFrame != null)
            selectionFrame.gameObject.SetActive(value);

        transform.localScale = Vector3.one * (value ? 1.06f : 1f);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 使える／使えないを見た目に出す
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void UpdateCooldownUI()
    {
        float ratio = skill.CooldownRatio;
        bool onCooldown = ratio > 0f;

        // MPが足りているか
        PlayerController player = FindPlayer();
        bool lackMP = skill.mpCost > 0 && player != null
            && player.CurrentMP < PlayerSkillCaster.CostNow(skill.mpCost);

        bool usable = !onCooldown && !lackMP;

        // ★ 2026-11-14 時計：発動中（効き目が続いている間）は半透明の青、クールタイムは半透明の黒。扇が一周するまで埋まり、針が回る
        float effectLeft = skill.EffectLeft;
        bool showEffect = !onCooldown && effectLeft > 0f;
        bool showClock = onCooldown || showEffect;
        float progress = onCooldown ? 1f - ratio : skill.EffectProgress;
        if (clockFace != null)
        {
            clockFace.gameObject.SetActive(showClock);
            clockFace.color = onCooldown ? new Color(0f, 0f, 0f, 0.6f) : new Color(0.25f, 0.55f, 1f, 0.45f);
        }
        if (cooldownOverlay != null)
        {
            cooldownOverlay.gameObject.SetActive(showClock);
            cooldownOverlay.fillAmount = progress;
            cooldownOverlay.color = onCooldown ? new Color(1f, 1f, 1f, 0.18f) : new Color(0.7f, 0.85f, 1f, 0.35f);
        }
        if (clockHand != null && cooldownOverlay != null)
        {
            if (showClock)
            {
                float r = Mathf.Min(cooldownOverlay.rectTransform.rect.width, cooldownOverlay.rectTransform.rect.height) * 0.42f;
                clockHand.rectTransform.sizeDelta = new Vector2(3f, Mathf.Max(8f, r));
                clockHand.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -360f * progress);
                clockHand.color = onCooldown ? new Color(1f, 1f, 1f, 0.8f) : new Color(1f, 1f, 1f, 0.95f);
            }
        }
        if (cooldownText != null) cooldownText.gameObject.SetActive(false);   // 数字はやめて時計で見せる
        bool pressAgain = showEffect && skill.PressAgainNow;   // ★ 2026-11-16 王の玉座：座っている間も押せる（立ち上がる）
        if (pressAgain) { usable = true; lackMP = false; }
        else if (showEffect && !skill.CanRecastNow) usable = false;   // 効き目の間は使えない（祈りの灯など重ねてよい物は押せる）

        if (stateText != null)
        {
            bool showState = !onCooldown && lackMP;
            stateText.gameObject.SetActive(showState);
            if (showState) stateText.text = "MP不足";
        }

        // ★ 2026-11-14 ストック：貯まる上限が 2 以上なら「×（今の数）」。0 の時は薄く
        if (stockText != null)
        {
            int max = skill.TotalMaxStocks;
            stockText.gameObject.SetActive(max >= 2);
            if (max >= 2)
            {
                int now = skill.TotalStocks;
                stockText.text = "×" + now;
                stockText.alpha = now > 0 ? 1f : 0.45f;
            }
        }

        // 使えない時はカード全体をくすませる（枠も灰色に寄せる）
        float dim = usable ? 1f : 0.45f;
        if (iconImage != null)
            iconImage.color = new Color(dim, dim, dim, 1f);
        if (nameText != null)
            nameText.color = new Color(UITheme.Text.r, UITheme.Text.g, UITheme.Text.b, usable ? 1f : 0.55f);
        if (iconGlow != null)
            iconGlow.color = new Color(accent.r, accent.g, accent.b,
                usable ? 0.3f : 0.08f);
        if (mpPill != null)
            mpPill.color = lackMP ? new Color(0.6f, 0.5f, 0.5f, 1f) : Color.white;

        // 使えるようになった瞬間に、枠がぱっと明るくなる
        if (usable && !wasReady) readyFlash = 1f;
        wasReady = usable;

        if (readyFlash > 0f)
            readyFlash = Mathf.Max(0f, readyFlash - Time.deltaTime * 2.2f);

        if (frame != null)
        {
            float g = usable ? 1f : 0.62f;
            Color baseColor = new Color(g, g * 0.97f, g * 0.92f, 1f);
            frame.color = Color.Lerp(baseColor, new Color(1.0f, 1.0f, 1.0f, 1f), readyFlash * 0.5f);
            frame.rectTransform.localScale = Vector3.one * (1f + readyFlash * 0.04f);
        }

        // 選択中：後ろの白っぽい光がゆっくり脈打つ
        if (isSelected && selectionFrame != null)
        {
            float pulse = (Mathf.Sin(Time.unscaledTime * 6f) + 1f) * 0.5f;
            selectionFrame.color = new Color(1f, 0.95f, 0.8f, Mathf.Lerp(0.45f, 0.95f, pulse));
        }
    }

    PlayerController cachedPlayer;

    PlayerController FindPlayer()
    {
        if (cachedPlayer != null) return cachedPlayer;
        cachedPlayer = FindObjectOfType<PlayerController>();
        return cachedPlayer;
    }

    void CheckLongPress()
    {
        if (!isTapPressing || longPressed || skill == null) return;
        if (Time.unscaledTime - tapStartTime < LongPressSeconds) return;
        if (Vector2.Distance(tapStartPos, tapLastPos) > tapCancelDistance) return;
        longPressed = true;
        Canvas oc = GetComponentInParent<Canvas>();
        SkillSelectionController sc = SkillSelectionController.Ensure(oc != null ? oc : FindObjectOfType<Canvas>());
        if (sc != null) sc.ShowFull(this);
        Haptics.Light();
    }

    // ===== 押した瞬間 =====
    //
    // ★ ここでは発動しない。カードは「選ぶ」だけ。
    //   発動はカード以外の場所を触った時に行う。
    public void OnPointerDown(PointerEventData eventData)
    {
        if (skill == null) return;
        if (!TutorialGate.AllowsUI(transform)) { isTapPressing = false; return; }   // ★ チュートリアルの案内中は、案内しているカードだけ

        isTapPressing = true;
        tapStartPos = tapLastPos = eventData.position;
        tapStartTime = Time.unscaledTime;
        longPressed = false;

        if (!SkillSelectionController.IsSelected(this))
            transform.localScale = Vector3.one * 0.94f;
    }

    // ===== ドラッグ中 =====
    public void OnDrag(PointerEventData eventData)
    {
        tapLastPos = eventData.position;
        // ★ 横に滑らせると、カードの列を送る（2026-10-22。多い時は端に重ねてある）
        SkillHandLayout hand = GetComponentInParent<SkillHandLayout>();
        if (hand != null)
        {
            Canvas c = GetComponentInParent<Canvas>();
            float scale = c != null ? c.rootCanvas.scaleFactor : 1f;
            hand.ScrollBy(eventData.delta.x / Mathf.Max(0.01f, scale));
        }
        // 指を大きく動かしたら、選ぶのはやめる（OnPointerUp で距離を見ている）
    }

    // ===== 離した瞬間 =====
    public void OnPointerUp(PointerEventData eventData)
    {
        if (skill == null) return;
        if (!isTapPressing) return;
        isTapPressing = false;
        if (longPressed)
        {
            // 長押しの後は選び直さない。詳しい板だけ消す
            longPressed = false;
            transform.localScale = Vector3.one * (SkillSelectionController.IsSelected(this) ? 1.06f : 1f);
            Canvas oc = GetComponentInParent<Canvas>();
            SkillSelectionController sc = SkillSelectionController.Ensure(oc != null ? oc : FindObjectOfType<Canvas>());
            if (sc != null) sc.HideFull();
            return;
        }

        transform.localScale =
            Vector3.one * (SkillSelectionController.IsSelected(this) ? 1.06f : 1f);

        float distance = Vector2.Distance(tapStartPos, eventData.position);
        if (distance > tapCancelDistance)
        {
            Debug.Log("[スキル] 指が動きすぎたのでやめた：" + distance);
            return;
        }

        Canvas owner = GetComponentInParent<Canvas>();
        if (owner == null) owner = FindObjectOfType<Canvas>();

        SkillSelectionController controller =
            SkillSelectionController.Ensure(owner);

        if (controller != null)
        {
            controller.Toggle(this);
        }
        else
        {
            // 選択の仕組みが用意できなかった時の保険。
            // 何も起きないよりはその場で発動させる。
            Debug.LogWarning("スキル選択の仕組みを用意できなかったので、"
                + "その場で発動します：" + skill.skillName);
            skill.TryActivate();
        }
    }

    // ★ プレハブのButtonのOnClickから呼ばれる古い入口。
    //
    //   ここでも選択を切り替えていたため、
    //   1回のタップで
    //     指を離す（OnPointerUp）→ 選択
    //     クリック扱い（OnClick）  → 解除
    //   と瞬時に打ち消し合っていた。
    //   指を離した時に処理するので、ここでは何もしない。
    //   （プレハブから参照されているので関数自体は残す）
    public void OnSkillButtonPressed()
    {
    }

    // ─── UI部品 ───
    static void SetAnchors(RectTransform rt,
        float minX, float minY, float maxX, float maxY)
    {
        rt.anchorMin = new Vector2(minX, minY);
        rt.anchorMax = new Vector2(maxX, maxY);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static void Stretch(RectTransform rt,
        float left, float bottom, float right, float top)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    static Image NewImage(Transform parent, Sprite sprite, Color color)
    {
        GameObject obj = new GameObject("Image", typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        Image img = obj.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static TextMeshProUGUI NewText(Transform parent, string text, float size,
        Color color, TextAlignmentOptions align)
    {
        GameObject obj = new GameObject("Text", typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        if (GameFonts.Japanese != null) tmp.font = GameFonts.Japanese;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }
}
