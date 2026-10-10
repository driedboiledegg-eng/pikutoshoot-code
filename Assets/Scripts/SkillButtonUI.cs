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

    [Header("=== タップキャンセルの設定 ===")]
    [Tooltip("タップ系スキルで、この距離以上離れた場所で\n" +
             "指を離すとキャンセルになる（ピクセル単位）")]
    public float tapCancelDistance = 100f;

    static readonly Color CardColor = new Color(0.13f, 0.12f, 0.19f, 0.96f);

    // ドラッグ系スキルかどうか
    private DragSkillBase dragSkill;

    // タップ系スキルの状態管理
    private bool isTapPressing = false;
    private Vector2 tapStartPos;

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

        PlayerController p = FindPlayer();
        if (skill.mpCost > 0 && p != null && p.CurrentMP < skill.mpCost)
            return false;

        return true;
    }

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
    Color accent = Color.gray;

    bool wasReady;
    float readyFlash;

    void Start()
    {
        dragSkill = skill as DragSkillBase;
    }

    void Update()
    {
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
        accent = ItemCardView.RarityColor(data != null ? data.rarity : 0);

        // カード本体（ここで指を受ける）
        background = GetComponent<Image>();
        if (background == null) background = gameObject.AddComponent<Image>();
        background.sprite = GeneratedSprites.RoundedRect;
        background.type = Image.Type.Sliced;
        background.color = CardColor;
        background.raycastTarget = true;

        // アイコンの後光
        iconGlow = NewImage(root, GeneratedSprites.RadialGlow,
            new Color(accent.r, accent.g, accent.b, 0.28f));
        SetAnchors(iconGlow.rectTransform, 0.06f, 0.26f, 0.94f, 0.96f);

        // アイコン
        iconImage = NewImage(root, data != null ? data.iconSprite : null, Color.white);
        iconImage.preserveAspect = true;
        iconImage.enabled = data != null && data.iconSprite != null;
        SetAnchors(iconImage.rectTransform, 0.16f, 0.34f, 0.84f, 0.88f);

        // スキル名
        nameText = NewText(root, skill != null ? skill.skillName : "", 24f,
            Color.white, TextAlignmentOptions.Center);
        nameText.textWrappingMode = TextWrappingModes.NoWrap;
        nameText.enableAutoSizing = true;
        nameText.fontSizeMin = 14f;
        nameText.fontSizeMax = 24f;
        SetAnchors(nameText.rectTransform, 0.04f, 0.05f, 0.96f, 0.3f);

        // 消費MP
        mpPill = NewImage(root, GeneratedSprites.RoundedRect,
            new Color(0.15f, 0.3f, 0.55f, 0.95f));
        mpPill.type = Image.Type.Sliced;
        RectTransform mpRect = mpPill.rectTransform;
        mpRect.anchorMin = mpRect.anchorMax = new Vector2(1f, 1f);
        mpRect.pivot = new Vector2(1f, 1f);
        mpRect.anchoredPosition = new Vector2(-6f, -6f);
        mpRect.sizeDelta = new Vector2(84f, 32f);

        mpText = NewText(mpRect, "", 19f, Color.white, TextAlignmentOptions.Center);
        mpText.textWrappingMode = TextWrappingModes.NoWrap;
        Stretch(mpText.rectTransform, 2f, 0f, 2f, 0f);

        int cost = skill != null ? skill.mpCost : 0;
        mpText.text = $"MP {cost}";
        mpPill.gameObject.SetActive(cost > 0);

        // クールタイムの暗幕（時計回りに減る）
        cooldownOverlay = NewImage(root, GeneratedSprites.RoundedRect,
            new Color(0.02f, 0.02f, 0.05f, 0.72f));
        cooldownOverlay.type = Image.Type.Filled;
        cooldownOverlay.fillMethod = Image.FillMethod.Radial360;
        cooldownOverlay.fillOrigin = (int)Image.Origin360.Top;
        cooldownOverlay.fillClockwise = true;
        cooldownOverlay.fillAmount = 0f;
        Stretch(cooldownOverlay.rectTransform, 0f, 0f, 0f, 0f);

        // 残り秒数
        cooldownText = NewText(root, "", 46f, Color.white,
            TextAlignmentOptions.Center);
        cooldownText.textWrappingMode = TextWrappingModes.NoWrap;
        SetAnchors(cooldownText.rectTransform, 0f, 0.3f, 1f, 0.9f);
        cooldownText.gameObject.SetActive(false);

        // 「MP不足」などの状態
        stateText = NewText(root, "", 20f, new Color(1f, 0.5f, 0.5f),
            TextAlignmentOptions.Center);
        stateText.textWrappingMode = TextWrappingModes.NoWrap;
        SetAnchors(stateText.rectTransform, 0f, 0.3f, 1f, 0.5f);
        stateText.gameObject.SetActive(false);

        // レア度の縁（使えるときは光る）
        frame = NewImage(root, GeneratedSprites.RoundedRectThickOutline, accent);
        frame.type = Image.Type.Sliced;
        Stretch(frame.rectTransform, 0f, 0f, 0f, 0f);

        // 選んでいる間の金色の枠
        selectionFrame = NewImage(root, GeneratedSprites.RoundedRectThickOutline,
            new Color(1f, 0.85f, 0.25f));
        selectionFrame.type = Image.Type.Sliced;
        Stretch(selectionFrame.rectTransform, -10f, -10f, -10f, -10f);
        selectionFrame.gameObject.SetActive(false);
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
            && player.CurrentMP < skill.mpCost;

        bool usable = !onCooldown && !lackMP;

        if (cooldownOverlay != null)
        {
            cooldownOverlay.fillAmount = ratio;
            cooldownOverlay.gameObject.SetActive(onCooldown);
        }

        if (cooldownText != null)
        {
            cooldownText.gameObject.SetActive(onCooldown);
            if (onCooldown)
                cooldownText.text = (ratio * skill.cooldown).ToString("F1");
        }

        if (stateText != null)
        {
            bool showState = !onCooldown && lackMP;
            stateText.gameObject.SetActive(showState);
            if (showState) stateText.text = "MP不足";
        }

        // 使えない時はカード全体を暗くする
        float dim = usable ? 1f : 0.45f;
        if (iconImage != null)
            iconImage.color = new Color(dim, dim, dim, 1f);
        if (nameText != null)
            nameText.color = new Color(1f, 1f, 1f, usable ? 1f : 0.5f);
        if (iconGlow != null)
            iconGlow.color = new Color(accent.r, accent.g, accent.b,
                usable ? 0.3f : 0.08f);
        if (background != null)
            background.color = usable ? CardColor
                : new Color(0.09f, 0.08f, 0.12f, 0.96f);
        if (mpPill != null)
            mpPill.color = lackMP
                ? new Color(0.45f, 0.15f, 0.18f, 0.95f)
                : new Color(0.15f, 0.3f, 0.55f, 0.95f);

        // 使えるようになった瞬間に縁を光らせる
        if (usable && !wasReady) readyFlash = 1f;
        wasReady = usable;

        if (readyFlash > 0f)
            readyFlash = Mathf.Max(0f, readyFlash - Time.deltaTime * 2.2f);

        if (frame != null)
        {
            float alpha = usable ? 0.85f : 0.3f;
            Color color = Color.Lerp(accent, Color.white, readyFlash * 0.8f);
            frame.color = new Color(color.r, color.g, color.b,
                Mathf.Clamp01(alpha + readyFlash * 0.6f));
            frame.rectTransform.localScale =
                Vector3.one * (1f + readyFlash * 0.05f);
        }

        // 選択中の枠はゆっくり明滅させる
        if (isSelected && selectionFrame != null)
        {
            float pulse = (Mathf.Sin(Time.unscaledTime * 6f) + 1f) * 0.5f;
            selectionFrame.color = new Color(1f, 0.85f, 0.25f,
                Mathf.Lerp(0.65f, 1f, pulse));
        }
    }

    PlayerController cachedPlayer;

    PlayerController FindPlayer()
    {
        if (cachedPlayer != null) return cachedPlayer;
        cachedPlayer = FindObjectOfType<PlayerController>();
        return cachedPlayer;
    }

    // ===== 押した瞬間 =====
    //
    // ★ ここでは発動しない。カードは「選ぶ」だけ。
    //   発動はカード以外の場所を触った時に行う。
    public void OnPointerDown(PointerEventData eventData)
    {
        if (skill == null) return;

        isTapPressing = true;
        tapStartPos = eventData.position;

        if (!SkillSelectionController.IsSelected(this))
            transform.localScale = Vector3.one * 0.94f;
    }

    // ===== ドラッグ中 =====
    public void OnDrag(PointerEventData eventData)
    {
        // カードの上では何もしない（指を大きく動かしたらやめる）
    }

    // ===== 離した瞬間 =====
    public void OnPointerUp(PointerEventData eventData)
    {
        if (skill == null) return;
        if (!isTapPressing) return;
        isTapPressing = false;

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
