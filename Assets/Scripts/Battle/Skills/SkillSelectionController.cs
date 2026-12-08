using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スキルの「選ぶ → 使う」の2段階を受け持つ
//
// 【前の作り】
//  スキルカードを押した瞬間に発動していたので、
//  とっさの判断を迫られるうえ、誤爆も多かった。
//
// 【新しい作り】
//  ① カードをタップ → 選択状態になり、ゲームがスローモーションになる
//  ② スキルの詳細（数値と効果説明）が出る
//     ★ 2026-10-27：スキルの並びのすぐ上、左下の板（FocusPanel）に書く。いちばん大事な数字（ダメージ・回復）を大きく、
//       デバフは赤文字。右側にそのスキルを使っていた敵の姿（水色）とアイコンが出る（SelectionFocus）
//  ③ カード以外の場所をタップ、またはドラッグして離すと発動
//  ④ 同じカードをもう一度タップすると選択解除
//  ⑤ ドラッグしてスキルカードの並びの上まで戻して離すと、使わずにやめる（キャンセル）
//
// 入力を受ける透明な膜は、ほかのUIより後ろに置く。
// こうすると、スキルカードやポーズボタンの方が先に反応するので、
// 「カード以外の場所」だけを拾える。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SkillSelectionController : MonoBehaviour
{
    public static SkillSelectionController Instance { get; private set; }

    [Tooltip("選択中のゲーム速度（1=通常）")]
    public float slowScale = 0.25f;

    SkillButtonUI selected;
    Canvas canvas;

    // 入力を受ける透明な膜
    Image field;
    Vector2 downPos;

    // ★ ドラッグ中にスキルカードの並びの上へ来たら出す「ここで離すとやめる」
    const float CancelZonePadding = 24f;   // カードの周りの、キャンセルになる余白（UI の単位）
    const string CancelHintText = "ここで離すと、やめる";
    TextMeshProUGUI cancelHint;
    readonly Vector3[] cardCorners = new Vector3[4];

    // スキルの並びの上、左下の詳細の板
    FocusPanel detailPanel;
    RectTransform detailRoot;
    Image detailRarityPill;
    TextMeshProUGUI detailRarity;
    TextMeshProUGUI detailName;
    TextMeshProUGUI detailLevel;
    TextMeshProUGUI detailCost;
    TextMeshProUGUI detailBigLabel;
    TextMeshProUGUI detailBig;
    TextMeshProUGUI detailSide;
    TextMeshProUGUI detailDesc;
    TextMeshProUGUI detailHint;

    const float PanelHeight = 440f;
    const string Red = "#FF5C4D";     // ダメージ・デバフ
    const string Green = "#7CE07A";   // 回復

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 入口
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public static SkillSelectionController Ensure(Canvas owner)
    {
        if (Instance != null) return Instance;
        if (owner == null) return null;

        GameObject obj = new GameObject("SkillSelectionController",
            typeof(RectTransform));
        obj.transform.SetParent(owner.transform, false);

        Instance = obj.AddComponent<SkillSelectionController>();
        Instance.canvas = owner;

        try
        {
            Instance.Build();
        }
        catch (System.Exception e)
        {
            Debug.LogError("スキル選択の部品作りで失敗：" + e);
        }

        return Instance;
    }

    // ★ 2026-10-26：プレイヤーがカードを選んでいる・詳細を開いている間（スキル自動モードは待つ）
    public bool IsHandling => selected != null || autoShown != null;

    public static bool IsSelected(SkillButtonUI button)
        => Instance != null && Instance.selected == button;

    void OnDestroy()
    {
        SkillTargetHighlight.Clear();
        if (Instance == this)
        {
            RestoreTime();
            Instance = null;
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 部品づくり
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void Build()
    {
        RectTransform canvasRect = (RectTransform)canvas.transform;

        // ─── 入力を受ける膜（ほかのUIより後ろに置く）───
        field = UITheme.NewPanel(canvasRect, new Color(0f, 0f, 0f, 0f), "SkillField", true);
        field.sprite = null;
        field.type = Image.Type.Simple;
        UITheme.Stretch(field.rectTransform);
        field.transform.SetAsFirstSibling();
        field.gameObject.AddComponent<FieldCatcher>().owner = this;
        field.gameObject.SetActive(false);

        // ★ 飾りのUI（HPバーや数字）がタップを吸ってしまうと、
        //   その場所で発動できなくなるので当たり判定を切る
        string[] decorations =
        {
            "WaveText", "BossPhaseText", "GoldText",
            "HPBar_Background", "MPBar_Background", "AutoSkillNotifyText",
        };
        foreach (string name in decorations)
        {
            Transform t = canvasRect.Find(name);
            if (t == null) continue;
            foreach (Graphic g in t.GetComponentsInChildren<Graphic>(true))
                g.raycastTarget = false;
        }

        // ─── スキルの並びの上、左下の板（敵の詳細と同じ形）───
        //   上：レア度・Lv・MP・CT → 大きな名前。まん中：大きな数字（ダメージ・回復）と、右に効果。下：説明とヒント
        detailPanel = FocusPanel.Create(canvasRect, "SkillDetail", PanelHeight);
        detailPanel.SetAccent(FocusPanel.SkillAccent);
        detailRoot = detailPanel.Rect;

        detailRarityPill = UITheme.NewPanel(detailRoot, Color.gray, "RarityPill");
        detailRarityPill.sprite = null;
        FocusPanel.Place(detailRarityPill.rectTransform, 28f, 26f, 64f, 40f);
        detailRarity = UITheme.NewText(detailRarityPill.rectTransform, "", 24f,
            Color.white, TextAlignmentOptions.Center, "Label");
        GameFonts.UseHeavy(detailRarity);
        UITheme.Stretch(detailRarity.rectTransform, 2f, 0f, 2f, 0f);

        detailLevel = detailPanel.NewText("Level", 30f, UITheme.Gold, true, TextAlignmentOptions.Left);
        FocusPanel.Place(detailLevel.rectTransform, 104f, 24f, 120f, 44f);

        detailCost = detailPanel.NewText("Cost", 24f, FocusPanel.Sub, false, TextAlignmentOptions.Left);
        FocusPanel.Place(detailCost.rectTransform, 214f, 28f, 360f, 36f);

        // 大きな名前（拡大は左下を中心に）
        detailName = detailPanel.NewText("Name", 64f, Color.white, true, TextAlignmentOptions.BottomLeft);
        detailName.enableAutoSizing = true;
        detailName.fontSizeMin = 36f;
        detailName.fontSizeMax = 64f;
        FocusPanel.Outline(detailName, 0.22f, new Color(0f, 0.1f, 0.14f));
        RectTransform nr = detailName.rectTransform;
        nr.anchorMin = new Vector2(0f, 1f);
        nr.anchorMax = new Vector2(1f, 1f);
        nr.pivot = new Vector2(0f, 0f);
        nr.offsetMin = new Vector2(28f, -152f);
        nr.offsetMax = new Vector2(-FocusPanel.RightPad, -72f);
        detailPanel.AddSlam(nr);

        // いちばん大事な数字（ダメージは赤、回復は緑）。式は小さく横に
        detailBigLabel = detailPanel.NewText("BigLabel", 28f, FocusPanel.RedColor, true, TextAlignmentOptions.Left);
        detailBigLabel.richText = true;
        FocusPanel.Place(detailBigLabel.rectTransform, 30f, 162f, 300f, 36f);

        detailBig = detailPanel.NewText("Big", 92f, FocusPanel.RedColor, true, TextAlignmentOptions.BottomLeft);
        detailBig.richText = true;
        FocusPanel.Outline(detailBig, 0.2f, new Color(0.2f, 0f, 0f));
        RectTransform br = detailBig.rectTransform;
        br.anchorMin = br.anchorMax = new Vector2(0f, 1f);
        br.pivot = new Vector2(0f, 0f);
        br.sizeDelta = new Vector2(420f, 100f);
        br.anchoredPosition = new Vector2(26f, -296f);
        detailPanel.AddSlam(br);

        // 効果（範囲・持続・デバフなど。デバフは赤）
        detailSide = detailPanel.NewText("Side", 28f, FocusPanel.Text, false, TextAlignmentOptions.TopLeft);
        detailSide.richText = true;
        detailSide.textWrappingMode = TextWrappingModes.Normal;
        detailSide.enableAutoSizing = true;
        detailSide.fontSizeMin = 18f;
        detailSide.fontSizeMax = UITheme.Readable(28f);
        detailSide.lineSpacing = -6f;

        // 効果の説明（下の方、幅いっぱい）
        detailDesc = detailPanel.NewText("Description", 23f, new Color(0.86f, 0.84f, 0.9f), false, TextAlignmentOptions.BottomLeft);
        detailDesc.textWrappingMode = TextWrappingModes.Normal;
        detailDesc.enableAutoSizing = true;
        detailDesc.fontSizeMin = 17f;
        detailDesc.fontSizeMax = UITheme.Readable(23f);
        RectTransform dr = detailDesc.rectTransform;
        dr.anchorMin = new Vector2(0f, 0f);
        dr.anchorMax = new Vector2(1f, 0f);
        dr.pivot = new Vector2(0f, 0f);
        dr.offsetMin = new Vector2(28f, 76f);
        dr.offsetMax = new Vector2(-FocusPanel.RightPad, 146f);

        // 使い方のヒント（いちばん下。自動スキルの時は、右下に切り替えのボタンが出る）
        detailHint = detailPanel.NewText("Hint", 19f, new Color(0.6f, 0.58f, 0.66f), false, TextAlignmentOptions.Left);
        detailHint.text = "画面をタップ／ドラッグで発動　・　もう一度カードを押すとやめる";
        detailHint.enableAutoSizing = true;
        detailHint.fontSizeMin = 14f;
        detailHint.fontSizeMax = UITheme.Readable(19f);
        RectTransform hr = detailHint.rectTransform;
        hr.anchorMin = new Vector2(0f, 0f);
        hr.anchorMax = new Vector2(1f, 0f);
        hr.pivot = new Vector2(0f, 0f);
        hr.offsetMin = new Vector2(28f, 14f);
        hr.offsetMax = new Vector2(-FocusPanel.RightPad, 44f);

        detailRoot.gameObject.SetActive(false);
        SetRaycastOff(detailRoot);
    }

    static void SetRaycastOff(Transform root)
    {
        foreach (Graphic g in root.GetComponentsInChildren<Graphic>(true))
            g.raycastTarget = false;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 選ぶ・やめる
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public void Toggle(SkillButtonUI button)
    {
        if (button == null) return;

        if (selected == button) Deselect("もう一度押された");
        else Select(button);
    }

    public void Select(SkillButtonUI button)
    {
        if (button == null || button.skill == null) return;
        if (autoShown != null) CloseAutoDetail();

        // ★ 使えないスキルでも「選ぶ」ことはできる。
        //   中身を確かめたいだけのこともあるので、
        //   打てるかどうかは発動の瞬間に見る。
        // ★ 2026-10-25：別のスキルに選び直した時、前のスキルの狙いの表示（範囲）が出続けていたので消す
        if (selected != null && selected != button)
        {
            DragSkillBase prevDrag = selected.skill as DragSkillBase;
            if (prevDrag != null) prevDrag.CancelDrag();
            if (selected.skill != null) selected.skill.ShowAimPreview(false);
        }
        if (selected != null) selected.SetSelected(false);

        selected = button;
        selected.SetSelected(true);
        // ★ 狙いの補助（範囲・向き）。ドラッグで狙うスキルは、指を置いた時に出す（選んだだけでは出さない）
        if (selected.skill != null && !(selected.skill is DragSkillBase)) selected.skill.ShowAimPreview(true);

        // ★ 先に「発動できる状態」を作る。
        //   表示側でつまずいても、スキルが打てなくならないように。
        if (field != null) field.gameObject.SetActive(true);
        EnterSlowMotion();

        try
        {
            ShowDetail(button);
        }
        catch (System.Exception e)
        {
            Debug.LogError("スキル詳細の表示で失敗：" + e);
            if (detailRoot != null) detailRoot.gameObject.SetActive(false);
        }
    }

    public void Deselect(string reason = "")
    {
        ShowCancelHint(false);
        ShowCancelZone(false, false);

        if (selected != null)
        {
            // 狙いの表示が出たままにならないよう、途中なら取り消す
            DragSkillBase drag = selected.skill as DragSkillBase;
            if (drag != null) drag.CancelDrag();
            if (selected.skill != null) selected.skill.ShowAimPreview(false);

            selected.SetSelected(false);
            selected = null;
        }

        if (field != null) field.gameObject.SetActive(false);
        if (detailRoot != null) detailRoot.gameObject.SetActive(false);
        if (autoShown == null) SelectionFocus.Hide();
        HPBarUI.HideSkillInfo();
        RestoreTime();
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // スローモーション
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ スローモーションは共通の仕組み（SlowMotion）に任せる。
    //   敵のタップ詳細（EnemyTapDetail）もスローにするので、別々に時間を書き換えると
    //   片方を閉じた時にもう片方の分まで戻ってしまうため。
    //   ポーズ・リザルトが時間を止めている時は、SlowMotion 側で触らないようにしてある。
    void EnterSlowMotion()
    {
        // 敵のタップ詳細と同時には出さない（同じ場所に出るため）
        EnemyTapDetail.CloseIfOpen();
        SlowMotion.Request(this, slowScale);
    }

    void RestoreTime()
    {
        SlowMotion.Release(this);
    }

    void Update()
    {
        // ★ 2026-10-31 選んでいる間（ドラッグで狙っている間も）、効き目が届く相手を白く点滅させる
        SkillTargetHighlight.Tick(selected != null ? selected.skill : null);

        // 詳細の帯：ふわっと現れる

        if (selected == null && autoShown != null)
        {
            bool stop = (PauseManager.Instance != null && PauseManager.Instance.IsPaused)
                || (ResultManager.Instance != null && ResultManager.Instance.resultPanel != null
                    && ResultManager.Instance.resultPanel.activeInHierarchy);
            if (stop) CloseAutoDetail();
        }
        if (selected == null) return;

        // ★ 以前は「timeScaleが0なら解除」にしていたが、
        //   ほかの処理が一瞬時間をいじっただけでも
        //   巻き込まれていた。ポーズ画面とリザル画面が
        //   実際に出ているかだけを見る。
        bool paused = PauseManager.Instance != null
            && PauseManager.Instance.IsPaused;

        bool result = ResultManager.Instance != null
            && ResultManager.Instance.resultPanel != null
            && ResultManager.Instance.resultPanel.activeInHierarchy;

        if (paused || result)
        {
            if (autoShown != null) CloseAutoDetail();
            // 時間は止まっているので、SlowMotion 側は触らずに解除だけする
            Deselect(paused ? "ポーズ" : "リザル");
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 画面側の入力
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void OnFieldDown(PointerEventData eventData)
    {
        if (selected == null) return;

        downPos = eventData.position;

        DragSkillBase drag = selected.skill as DragSkillBase;
        if (drag != null) drag.OnDragStart(eventData.position);
    }

    void OnFieldDrag(PointerEventData eventData)
    {
        if (selected == null) return;

        DragSkillBase drag = selected.skill as DragSkillBase;
        if (drag != null) drag.OnDragUpdate(eventData.position);
        ShowCancelHint(IsOverSkillCards(eventData.position));
        // ★ 画面の上に「ここまでドラッグしてキャンセル」の置き場。指が入ると赤く光る
        if (drag != null && Vector2.Distance(downPos, eventData.position) > 20f)
            ShowCancelZone(true, IsOverCancelZone(eventData.position));
    }

    // ━━━ ★ 2026-10-25：画面の上のキャンセルの置き場（手元に戻してキャンセルは気付きにくいため）━━━
    const float CancelZoneHeight = 0.13f;   // 画面の高さに対する割合（上から）
    const string CancelZoneText = "ここまでドラッグしてキャンセル";
    Image cancelZone;
    TextMeshProUGUI cancelZoneLabel;

    bool IsOverCancelZone(Vector2 screenPos) => screenPos.y >= Screen.height * (1f - CancelZoneHeight);

    void ShowCancelZone(bool show, bool hot)
    {
        if (!show)
        {
            if (cancelZone != null) cancelZone.gameObject.SetActive(false);
            return;
        }
        if (canvas == null) return;
        if (cancelZone == null)
        {
            cancelZone = UITheme.NewPanel(canvas.transform, new Color(0.1f, 0.02f, 0.02f, 0.55f), "SkillCancelZone");
            cancelZone.sprite = null;
            cancelZone.raycastTarget = false;
            RectTransform r = cancelZone.rectTransform;
            r.anchorMin = new Vector2(0f, 1f - CancelZoneHeight);
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            cancelZoneLabel = UITheme.NewText(r, "×  " + CancelZoneText, 36f, UITheme.LightText, TextAlignmentOptions.Center, "Label");
            cancelZoneLabel.outlineWidth = 0.2f;
            cancelZoneLabel.outlineColor = new Color(0f, 0f, 0f, 1f);
            cancelZoneLabel.raycastTarget = false;
            UITheme.Stretch(cancelZoneLabel.rectTransform, 20f, 30f, 20f, 10f);
        }
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f);
        cancelZone.color = hot ? new Color(0.75f, 0.1f, 0.08f, 0.6f + 0.2f * pulse) : new Color(0.1f, 0.02f, 0.02f, 0.5f);
        cancelZoneLabel.color = hot ? Color.white : new Color(1f, 0.85f, 0.8f, 0.9f);
        cancelZone.transform.SetAsLastSibling();
        cancelZone.gameObject.SetActive(true);
    }

    void OnFieldUp(PointerEventData eventData)
    {
        ShowCancelHint(false);
        if (selected == null && autoShown != null) { CloseAutoDetail(); return; }   // 自動スキルの詳細は、ほかの場所を押すと閉じる
        if (selected == null) return;

        SkillBase skill = selected.skill;

        bool inZone = cancelZone != null && cancelZone.gameObject.activeSelf && IsOverCancelZone(eventData.position);
        ShowCancelZone(false, false);

        // ★ スキルカードの並びの上・画面の上のキャンセルの置き場で離した → 使わずにやめる
        if (inZone || IsOverSkillCards(eventData.position))
        {
            DragSkillBase cancelled = skill as DragSkillBase;
            if (cancelled != null) cancelled.OnDragEnd(eventData.position, true);
            Deselect("カードの上で離した（キャンセル）");
            return;
        }

        if (!selected.CanUseNow())
        {
            Debug.Log("[スキル] " + skill.skillName
                + " はまだ使えません（クールタイムまたはMP不足）");
            Deselect("まだ使えない");
            return;
        }

        Debug.Log("[スキル] 発動：" + skill.skillName);
        DragSkillBase drag = skill as DragSkillBase;

        if (drag != null)
            drag.OnDragEnd(eventData.position, false);   // ★ 指を置いた所（＋動かした分×感度）を狙って撃つ
        else
        {
            skill.TryActivate();
        }

        Deselect("発動した");
    }

    // スキルカード（選んだカードと同じ並びのカード）のどれかの上か。カードの周りに少し余白を取る
    bool IsOverSkillCards(Vector2 screenPos)
    {
        if (selected == null || selected.transform.parent == null) return false;
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        float pad = CancelZonePadding * (canvas != null ? canvas.rootCanvas.scaleFactor : 1f);
        foreach (Transform child in selected.transform.parent)
        {
            if (!child.gameObject.activeInHierarchy) continue;
            RectTransform rt = child as RectTransform;
            if (rt == null) continue;
            // カードの四隅を画面の点にして、余白を足した四角の中か調べる
            rt.GetWorldCorners(cardCorners);
            Vector2 min = RectTransformUtility.WorldToScreenPoint(cam, cardCorners[0]);
            Vector2 max = RectTransformUtility.WorldToScreenPoint(cam, cardCorners[2]);
            if (screenPos.x >= min.x - pad && screenPos.x <= max.x + pad &&
                screenPos.y >= min.y - pad && screenPos.y <= max.y + pad)
                return true;
        }
        return false;
    }

    // カードの並びの上に「ここで離すと、やめる」を出す
    void ShowCancelHint(bool show)
    {
        if (!show)
        {
            if (cancelHint != null) cancelHint.gameObject.SetActive(false);
            return;
        }
        if (selected == null || canvas == null) return;

        if (cancelHint == null)
        {
            cancelHint = UITheme.NewText(canvas.transform, CancelHintText, 34f, UITheme.Text,
                TextAlignmentOptions.Center, "SkillCancelHint");
            cancelHint.outlineWidth = 0.2f;
            cancelHint.outlineColor = new Color(0f, 0f, 0f, 1f);
            RectTransform hr = cancelHint.rectTransform;
            hr.sizeDelta = new Vector2(600f, 60f);
        }

        // 並びのすぐ上に置く
        RectTransform lane = selected.transform.parent as RectTransform;
        RectTransform card = (RectTransform)selected.transform;
        Vector3[] corners = new Vector3[4];
        card.GetWorldCorners(corners);
        Vector3 top = (corners[1] + corners[2]) * 0.5f;
        RectTransform h = cancelHint.rectTransform;
        h.position = new Vector3(lane != null ? lane.position.x : top.x, top.y, top.z);
        h.anchoredPosition += new Vector2(0f, 50f);
        cancelHint.transform.SetAsLastSibling();
        cancelHint.gameObject.SetActive(true);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 自動発動のスキル（2026-10-23）：印をタップすると、ほかのスキルと同じ詳細が出る。
    //   下のボタンで「自動で発動する／しない」を切り替える。もう一度印を押す・ほかの場所を押すと閉じる
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    SkillBase autoShown;
    Button autoToggle;
    Image autoToggleImage;
    TextMeshProUGUI autoToggleLabel;
    public static bool IsAutoShown(SkillBase skill) => Instance != null && skill != null && Instance.autoShown == skill;

    public void ToggleAutoDetail(SkillBase skill)
    {
        if (skill == null || detailRoot == null) return;
        if (autoShown == skill) { CloseAutoDetail(); return; }
        if (selected != null) Deselect("自動スキルの詳細を開いた");
        autoShown = skill;
        if (field != null) field.gameObject.SetActive(true);
        EnterSlowMotion();
        try { ShowDetailFor(skill); }
        catch (System.Exception e) { Debug.LogError("自動スキルの詳細の表示で失敗：" + e); }
        ShowAutoToggle(true);
    }

    public void CloseAutoDetail()
    {
        if (autoShown == null) return;
        autoShown = null;
        ShowAutoToggle(false);
        if (detailRoot != null) detailRoot.gameObject.SetActive(false);
        if (selected == null && field != null) field.gameObject.SetActive(false);
        if (selected == null) SelectionFocus.Hide();
        RestoreTime();
    }

    void ShowAutoToggle(bool show)
    {
        if (detailHint != null) detailHint.gameObject.SetActive(!show);
        if (!show) { if (autoToggle != null) autoToggle.gameObject.SetActive(false); return; }
        if (autoToggle == null)
        {
            RectTransform rt = UITheme.NewRect("AutoToggle", detailRoot);
            autoToggleImage = rt.gameObject.AddComponent<Image>();
            autoToggle = rt.gameObject.AddComponent<Button>();
            autoToggleLabel = UITheme.NewText(rt, "", 26f, UITheme.Text, TextAlignmentOptions.Center, "Label");
            UITheme.Stretch(autoToggleLabel.rectTransform);
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.sizeDelta = new Vector2(340f, 56f);
            rt.anchoredPosition = new Vector2(-FocusPanel.RightPad + 8f, 12f);
            autoToggle.onClick.AddListener(() =>
            {
                if (autoShown == null || autoShown.IsPassive) return;   // ★ 常時のスキルは切り替えない
                autoShown.AutoOff = !autoShown.AutoOff;
                RefreshAutoToggle();
                AutoSkillBadge.RefreshAll();
            });
        }
        autoToggle.gameObject.SetActive(true);
        RefreshAutoToggle();
    }

    void RefreshAutoToggle()
    {
        if (autoToggle == null || autoShown == null) return;
        bool off = autoShown.AutoOff;
        if (autoShown.IsPassive)
            UITheme.StyleButton(autoToggle, UITheme.PanelRaised, UITheme.Text, 26f, "常に効いている");
        else
        UITheme.StyleButton(autoToggle, off ? UITheme.PanelRaised : UITheme.Accent,
            off ? UITheme.Text : Color.white, 26f, off ? "自動で発動：しない" : "自動で発動：する");
        foreach (Graphic g in autoToggle.GetComponentsInChildren<Graphic>(true))
            g.raycastTarget = g == autoToggleImage;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 左側の詳細表示
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 2026-10-31 実機：詳しい板が戦場を大きく隠していた。タップで選んだ時は、下の専用エリアの中に短く出す。
    //   詳しい板（説明の文・使っていた敵の姿）は、カードを長押ししている間だけ（ShowFull / HideFull）
    void ShowDetail(SkillButtonUI button)
    {
        ShowAutoToggle(false);
        if (detailRoot != null) detailRoot.gameObject.SetActive(false);
        SelectionFocus.Hide();
        ShowCompact(button.skill);
    }

    void ShowCompact(SkillBase skill)
    {
        SkillData data = skill.skillData;
        int rarity = data != null ? data.rarity : 0;
        string title = $"{skill.skillName}　<size=80%><color=#E8C870>Lv{skill.currentLevel}</color>　<color=#B8B4C8>MP {skill.mpCost}・CT {skill.cooldown:0.#}秒</color></size>";
        string body;
        SkillLevelData lv = data != null ? data.GetLevelData(skill.currentLevel) : null;
        bool damage = lv != null && (lv.baseDamage > 0f || lv.attackReferenceRate > 0f);
        bool heal = lv != null && (lv.baseHeal > 0f || lv.hpReferenceRate > 0f);
        if (damage) body = $"<color={Red}>ダメージ {skill.PreviewDamage:0}</color>" + (heal ? $"　<color={Green}>回復 {skill.PreviewHeal:0}</color>" : "");
        else if (heal) body = $"<color={Green}>回復 {skill.PreviewHeal:0}</color>";
        else body = FirstSentence(data != null ? data.description : "");
        body += "　<size=75%><color=#9894A8>長押しで詳しく</color></size>";
        HPBarUI.ShowSkillInfo(title, body, ItemCardView.RarityColor(rarity));
    }

    static string FirstSentence(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        // ★ 2026-11-15 説明は「ひとこと（世界観）＋改行＋効果」。短い表示には効果の方を出す
        int nl = s.IndexOf('\n');
        if (nl >= 0 && nl + 1 < s.Length) s = s.Substring(nl + 1);
        s = StoryText.ItemText(s);
        int i = s.IndexOfAny(new[] { '。', '\n' });
        return i > 0 ? s.Substring(0, i) : s;
    }

    // カードの長押し：詳しい板（指を離すと消える。選んだ状態はそのまま）
    public void ShowFull(SkillButtonUI button)
    {
        if (button == null || button.skill == null) return;
        if (selected != button) Select(button);
        try { ShowDetailFor(button.skill); }
        catch (System.Exception e) { Debug.LogError("スキル詳細の表示で失敗：" + e); }
    }

    public void HideFull()
    {
        if (detailRoot != null) detailRoot.gameObject.SetActive(false);
        if (autoShown == null) SelectionFocus.Hide();
    }

    void ShowDetailFor(SkillBase skill)
    {
        SkillData data = skill.skillData;

        int rarity = data != null ? data.rarity : 0;
        Color accent = ItemCardView.RarityColor(rarity);

        bool wasOpen = detailRoot.gameObject.activeSelf;
        detailPanel.Open();
        if (wasOpen) detailPanel.Restart();   // 別のスキルに選び直した時も、名前をもう一度ドンと置く
        detailPanel.PlaceAboveLane();
        SelectionFocus.ShowSkill(data);   // 右側にそのスキルを使っていた敵の姿が出る

        detailRarityPill.color = accent;
        detailRarity.text = ItemCardView.RarityLabel(rarity);
        detailRarity.color = Luminance(accent) > 0.62f
            ? new Color(0.14f, 0.1f, 0.03f) : Color.white;

        detailName.text = skill.skillName;
        detailLevel.text = $"Lv {skill.currentLevel}";
        detailCost.text = $"MP {skill.mpCost}　CT {skill.cooldown:0.#}秒";

        detailDesc.text = data != null && !string.IsNullOrEmpty(data.description)
            ? StoryText.ItemText(data.description) : "（説明がまだ書かれていない）";

        FillStats(skill, data);
    }

    // 数値：いちばん大事な数字（ダメージ・回復）は大きく、ほかの効果は右に1行ずつ（デバフは赤、回復は緑）
    void FillStats(SkillBase skill, SkillData data)
    {
        List<string> side = new List<string>();
        SkillLevelData lv = data != null ? data.GetLevelData(skill.currentLevel) : null;
        string bigLabel = null, big = null;

        if (lv != null)
        {
            bool damage = lv.baseDamage > 0f || lv.attackReferenceRate > 0f;
            bool heal = lv.baseHeal > 0f || lv.hpReferenceRate > 0f;
            if (damage)
            {
                // ★ 2026-10-28：理論火力（今の攻撃力で。号令・鷹の目などの強化がかかっていれば、それも込み）
                Component me = skill.Caster is PlayerSkillCaster pcs ? pcs.Player : null;
                float pw = me != null ? SkillStatus.Power(me) : 1f;
                bigLabel = $"<color={Red}>理論火力</color>" + (pw > 1.001f ? $"<size=70%><color=#E8A69E>（強化 ×{pw:0.##} 込み）</color></size>" : "");
                big = $"<color={Red}>{skill.PreviewDamage:0}</color><size=30%><color=#E8A69E>　{DamageLabel(lv)}</color></size>";
                if (heal) side.Add($"<color={Green}>回復 {skill.PreviewHeal:0}</color><size=80%>（{HealLabel(lv)}）</size>");
            }
            else if (heal)
            {
                bigLabel = $"<color={Green}>回復</color>";
                big = $"<color={Green}>{skill.PreviewHeal:0}</color><size=30%><color=#A8DCA6>　{HealLabel(lv)}</color></size>";
            }

            if (!Mathf.Approximately(lv.rangeMultiplier, 1f))
                side.Add($"範囲 ×{lv.rangeMultiplier:0.##}");

            if (!Mathf.Approximately(lv.durationMultiplier, 1f))
                side.Add($"持続 ×{lv.durationMultiplier:0.##}");
        }

        // ★ 2026-10-28：使った結果（今の状態に重ねた値）：攻撃・速さ・受けるダメージは「今 → 使うと」、回復は合計とHPの行き先
        if (skill.Caster is PlayerSkillCaster pc && pc.Player != null &&
            skill.Preview(lv, skill.currentLevel, pc.Player.MaxHP, out SkillBase.Outcome oc))
        {
            SkillStatus st = SkillStatus.Of(pc.Player);
            string Arrow(float now, float mul) => $"×{now:0.##} → <b>×{now * mul:0.##}</b>";
            if (!Mathf.Approximately(oc.power, 1f)) side.Add($"<color=#C8BFD8>攻撃</color> {Arrow(st.PowerMul, oc.power)}");
            if (!Mathf.Approximately(oc.speed, 1f)) side.Add($"<color=#C8BFD8>速さ</color> {Arrow(st.SpeedMul, oc.speed)}");
            if (!Mathf.Approximately(oc.taken, 1f)) side.Add($"<color=#C8BFD8>受けるダメージ</color> {Arrow(st.DamageTakenMul, oc.taken)}");
            if (oc.crit > 0f) side.Add($"<color=#C8BFD8>会心率</color> +{st.CritBonus * 100f:0}% → <b>+{(st.CritBonus + oc.crit) * 100f:0}%</b>");
            if (!Mathf.Approximately(oc.magicTaken, 1f)) side.Add($"<color=#C8BFD8>魔法の受けるダメージ</color> {Arrow(st.MagicTakenMul, oc.magicTaken)}");
            if (oc.mp > 0f) side.Add($"<color=#C8BFD8>MP</color> {pc.Player.CurrentMP:0} → <b>{Mathf.Min(pc.Player.MaxMP, pc.Player.CurrentMP + pc.Player.MaxMP * oc.mp):0}</b>/{pc.Player.MaxMP:0}");
            if (oc.guard > 0) side.Add($"<color=#C8BFD8>守り</color> よけ {st.DodgeCharges} → <b>{Mathf.Max(st.DodgeCharges, oc.guard)}</b>");
            if (Mathf.Abs(oc.heal) >= 0.5f)
            {
                float hp = pc.Player.HPRatio * pc.Player.MaxHP, max = pc.Player.MaxHP;
                float after = Mathf.Clamp(hp + oc.heal, 1f, max);
                side.Add(oc.heal > 0f
                    ? $"<color={Green}>回復の合計 {oc.heal:0}</color>　HP {hp:0} → <b>{after:0}</b>/{max:0}"
                    : $"<color={Red}>HPを払う {-oc.heal:0}</color>　HP {hp:0} → <b>{after:0}</b>");
            }
        }

        // ★ 2026-10-28：効き目（強さ・時間・範囲など。スキルごとの Describe）
        var info = new List<(string label, string value)>();
        skill.Describe(info, lv, skill.currentLevel);
        foreach (var (label, value) in info)
            side.Add($"<color=#C8BFD8>{label}</color> {value}");

        // このレベルまでに解放されている特殊効果
        if (data != null)
        {
            int shown = 0;
            for (int level = 1; level <= skill.currentLevel && shown < 2; level++)
            {
                SkillLevelData step = data.GetLevelData(level);
                if (step == null || step.unlockedEffects == null) continue;

                foreach (SkillUniqueEffect effect in step.unlockedEffects)
                {
                    if (shown >= 2) break;
                    string label = EffectLabel(effect.effectType, effect.effectValue);
                    side.Add(IsHarmful(effect.effectType) ? $"<color={Red}>{label}</color>" : label);
                    shown++;
                }
            }
        }

        bool hasBig = big != null;
        detailBigLabel.gameObject.SetActive(hasBig);
        detailBig.gameObject.SetActive(hasBig);
        detailBigLabel.text = bigLabel ?? "";
        detailBig.text = big ?? "";

        // 効果の欄：大きな数字がある時は右半分、無い時は左から
        RectTransform r = detailSide.rectTransform;
        r.anchorMin = new Vector2(hasBig ? 0.5f : 0f, 1f);
        r.anchorMax = new Vector2(1f, 1f);
        r.pivot = new Vector2(0f, 1f);
        r.offsetMin = new Vector2(hasBig ? 0f : 28f, -296f);
        r.offsetMax = new Vector2(-FocusPanel.RightPad, -162f);
        detailSide.text = string.Join("\n", side);
    }

    // 相手に与える害（赤文字にする）
    static bool IsHarmful(SkillEffectType type) =>
        type == SkillEffectType.SlowOnHit || type == SkillEffectType.DefDownOnHit ||
        type == SkillEffectType.DebuffDurationUp;

    // ─── 表示用の文字づくり ───
    string DamageLabel(SkillLevelData lv)
    {
        if (lv.attackReferenceRate <= 0f) return $"{lv.baseDamage:0.#}";
        if (lv.baseDamage <= 0f) return $"攻撃力 ×{lv.attackReferenceRate:0.##}";
        return $"{lv.baseDamage:0.#} + 攻×{lv.attackReferenceRate:0.##}";
    }

    string HealLabel(SkillLevelData lv)
    {
        if (lv.hpReferenceRate <= 0f) return $"{lv.baseHeal:0.#}";
        if (lv.baseHeal <= 0f) return $"最大HP {lv.hpReferenceRate * 100f:0}%";
        return $"{lv.baseHeal:0.#} + HP{lv.hpReferenceRate * 100f:0}%";
    }

    static string EffectLabel(SkillEffectType type, float value)
    {
        switch (type)
        {
            case SkillEffectType.DurationUp: return $"持続+{value:0.#}秒";
            case SkillEffectType.DebuffDurationUp: return $"デバフ+{value:0.#}秒";
            case SkillEffectType.AreaDurationUp: return $"エリア+{value:0.#}秒";
            case SkillEffectType.ExtraProjectile: return $"発射+{(int)value}回";
            case SkillEffectType.SplashRadius: return $"範囲+{value:0.#}";
            case SkillEffectType.ChainCount: return $"連鎖+{(int)value}回";
            case SkillEffectType.SlowOnHit: return $"スロウ{value * 100f:0}%";
            case SkillEffectType.DefDownOnHit: return $"防御down{value * 100f:0}%";
            case SkillEffectType.HealBonus: return $"回復+{value:0}";
            case SkillEffectType.MPCostDown: return $"MP-{value * 100f:0}%";
            case SkillEffectType.CooldownDown: return $"CT-{value * 100f:0}%";
            case SkillEffectType.DoubleCast: return $"2回発動{value * 100f:0}%";
            case SkillEffectType.Piercing: return "貫通";
            default: return $"+{value:0.#}";
        }
    }

    static float Luminance(Color c)
        => c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 画面の膜（指の動きを受け取って親へ渡すだけ）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public class FieldCatcher : MonoBehaviour,
        IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public SkillSelectionController owner;

        public void OnPointerDown(PointerEventData eventData)
            => owner?.OnFieldDown(eventData);

        public void OnDrag(PointerEventData eventData)
            => owner?.OnFieldDrag(eventData);

        public void OnPointerUp(PointerEventData eventData)
            => owner?.OnFieldUp(eventData);
    }
}
