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
//     ★ 2026-10-26：左のカードをやめ、スキルの並びのすぐ上の半透明の黒い帯に書く（ダメージ・デバフは赤文字）。
//       カメラが少し上がり、右側にそのスキルを使っていた敵の姿（水色）とアイコンが出る（SelectionFocus）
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

    // スキルの並びの上の詳細の帯（半透明の黒）
    RectTransform detailRoot;
    CanvasGroup detailGroup;
    float detailOpenTime;
    Image detailIconGlow;
    Image detailIcon;
    Image detailRarityPill;
    TextMeshProUGUI detailRarity;
    TextMeshProUGUI detailName;
    TextMeshProUGUI detailLevel;
    TextMeshProUGUI detailCost;
    TextMeshProUGUI detailDesc;
    TextMeshProUGUI detailStats;
    TextMeshProUGUI detailHint;

    const float BandHeight = 372f;
    static readonly Color BandText = new Color(0.96f, 0.94f, 0.9f);
    static readonly Color BandSub = new Color(0.78f, 0.75f, 0.84f);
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

        // ─── スキルの並びの上の、半透明の黒い帯（2026-10-27 見本に合わせて作り直し）───
        //   左の自動スキルの印の右から画面の右端まで。
        //   上の段：アイコン・名前／レア度・Lv・MP・CT、まん中：説明と数値、下：ヒントか「自動で発動」のボタン
        Image panel = UITheme.NewPanel(canvasRect, new Color(0f, 0f, 0f, 0.72f), "SkillDetail");
        panel.sprite = null;
        panel.type = Image.Type.Simple;
        detailRoot = panel.rectTransform;
        UITheme.PlaceBottomStretch(detailRoot, 0f, 300f, BandHeight);
        detailGroup = panel.gameObject.AddComponent<CanvasGroup>();

        // 縁取り（細い線）と、上の辺のレア度の色の線
        AddEdge(detailRoot, "EdgeL", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(2f, 0f));
        AddEdge(detailRoot, "EdgeR", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(2f, 0f));
        AddEdge(detailRoot, "EdgeB", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 2f));
        detailAccentLine = AddEdge(detailRoot, "EdgeT", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 4f));

        // アイコン（左上）
        detailIconGlow = UITheme.NewPanel(detailRoot, new Color(1f, 1f, 1f, 0f), "IconGlow");
        detailIconGlow.sprite = GeneratedSprites.RadialGlow;
        detailIconGlow.type = Image.Type.Simple;
        UITheme.PlaceTopLeft(detailIconGlow.rectTransform, 4f, 6f, 150f, 150f);

        detailIcon = UITheme.NewPanel(detailRoot, Color.white, "Icon");
        detailIcon.sprite = null;
        detailIcon.type = Image.Type.Simple;
        detailIcon.preserveAspect = true;
        UITheme.PlaceTopLeft(detailIcon.rectTransform, 22f, 24f, 114f, 114f);

        // 名前（アイコンの右）
        detailName = UITheme.NewText(detailRoot, "", 38f, BandText, TextAlignmentOptions.Left, "Name");
        detailName.textWrappingMode = TextWrappingModes.NoWrap;
        detailName.enableAutoSizing = true;
        detailName.fontSizeMin = 24f;
        detailName.fontSizeMax = 38f;
        UITheme.PlaceTopLeft(detailName.rectTransform, 156f, 26f, 460f, 52f);

        // 名前の下：レア度・Lv・MP・CT
        detailRarityPill = UITheme.NewPanel(detailRoot, Color.gray, "RarityPill");
        UITheme.PlaceTopLeft(detailRarityPill.rectTransform, 156f, 88f, 64f, 34f);
        detailRarity = UITheme.NewText(detailRarityPill.rectTransform, "", 20f,
            Color.white, TextAlignmentOptions.Center, "Label");
        UITheme.Stretch(detailRarity.rectTransform, 2f, 0f, 2f, 0f);

        detailLevel = UITheme.NewText(detailRoot, "", 26f, UITheme.Gold, TextAlignmentOptions.Left, "Level");
        detailLevel.textWrappingMode = TextWrappingModes.NoWrap;
        UITheme.PlaceTopLeft(detailLevel.rectTransform, 232f, 88f, 100f, 34f);

        detailCost = UITheme.NewText(detailRoot, "", 22f, BandSub, TextAlignmentOptions.Left, "Cost");
        detailCost.textWrappingMode = TextWrappingModes.NoWrap;
        UITheme.PlaceTopLeft(detailCost.rectTransform, 330f, 88f, 330f, 34f);

        // 効果の説明（アイコンの下から、帯の幅いっぱい）
        detailDesc = UITheme.NewText(detailRoot, "", 25f, BandText, TextAlignmentOptions.TopLeft, "Description");
        detailDesc.textWrappingMode = TextWrappingModes.Normal;
        detailDesc.enableAutoSizing = true;
        detailDesc.fontSizeMin = 18f;
        detailDesc.fontSizeMax = 25f;
        UITheme.PlaceTopStretch(detailDesc.rectTransform, 24f, 152f, 84f);

        // 数値（与えるダメージ・状態異常は赤）
        detailStats = UITheme.NewText(detailRoot, "", 26f, BandText, TextAlignmentOptions.TopLeft, "Stats");
        detailStats.textWrappingMode = TextWrappingModes.Normal;
        detailStats.enableAutoSizing = true;
        detailStats.fontSizeMin = 18f;
        detailStats.fontSizeMax = 26f;
        detailStats.richText = true;
        UITheme.PlaceTopStretch(detailStats.rectTransform, 24f, 240f, 66f);

        // 使い方のヒント（いちばん下。自動スキルの時はここに切り替えのボタンが出る）
        detailHint = UITheme.NewText(detailRoot,
            "画面をタップ／ドラッグで発動　・　もう一度カードを押すとやめる", 20f,
            BandSub, TextAlignmentOptions.Center, "Hint");
        detailHint.textWrappingMode = TextWrappingModes.NoWrap;
        detailHint.enableAutoSizing = true;
        detailHint.fontSizeMin = 14f;
        detailHint.fontSizeMax = 20f;
        UITheme.PlaceBottomStretch(detailHint.rectTransform, 20f, 12f, 30f);

        detailRoot.gameObject.SetActive(false);
        SetRaycastOff(detailRoot);
    }

    Image detailAccentLine;

    static Image AddEdge(RectTransform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 size)
    {
        Image e = UITheme.NewPanel(parent, new Color(1f, 1f, 1f, 0.22f), name);
        e.sprite = null;
        e.type = Image.Type.Simple;
        RectTransform rt = e.rectTransform;
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.pivot = new Vector2(aMin.x == aMax.x ? aMin.x : 0.5f, aMin.y == aMax.y ? aMin.y : 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;
        return e;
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
        // 詳細の帯：ふわっと現れる
        if (detailRoot != null && detailRoot.gameObject.activeSelf && detailGroup != null)
            detailGroup.alpha = Mathf.Clamp01((Time.unscaledTime - detailOpenTime) / 0.2f);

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
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(380f, 58f);
            rt.anchoredPosition = new Vector2(0f, 10f);
            autoToggle.onClick.AddListener(() =>
            {
                if (autoShown == null) return;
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
        UITheme.StyleButton(autoToggle, off ? UITheme.PanelRaised : UITheme.Accent,
            off ? UITheme.Text : Color.white, 26f, off ? "自動で発動：しない" : "自動で発動：する");
        foreach (Graphic g in autoToggle.GetComponentsInChildren<Graphic>(true))
            g.raycastTarget = g == autoToggleImage;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 左側の詳細表示
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void ShowDetail(SkillButtonUI button)
    {
        ShowAutoToggle(false);
        ShowDetailFor(button.skill);
    }

    void ShowDetailFor(SkillBase skill)
    {
        SkillData data = skill.skillData;

        int rarity = data != null ? data.rarity : 0;
        Color accent = ItemCardView.RarityColor(rarity);

        if (!detailRoot.gameObject.activeSelf) detailOpenTime = Time.unscaledTime;
        detailRoot.gameObject.SetActive(true);
        detailRoot.SetAsLastSibling();
        PlaceBand();
        SelectionFocus.ShowSkill(data);   // カメラが上がり、右側にそのスキルを使っていた敵の姿が出る

        detailRarityPill.color = accent;
        if (detailAccentLine != null) detailAccentLine.color = new Color(accent.r, accent.g, accent.b, 0.9f);
        detailRarity.text = ItemCardView.RarityLabel(rarity);
        detailRarity.color = Luminance(accent) > 0.62f
            ? new Color(0.14f, 0.1f, 0.03f) : Color.white;

        detailIconGlow.color = new Color(accent.r, accent.g, accent.b, 0.35f);
        detailIcon.sprite = data != null ? data.iconSprite : null;
        detailIcon.enabled = detailIcon.sprite != null;
        detailIconGlow.enabled = detailIcon.sprite != null;

        detailName.text = skill.skillName;
        detailLevel.text = $"Lv {skill.currentLevel}";
        detailCost.text = $"MP {skill.mpCost}　CT {skill.cooldown:0.#}秒";

        detailDesc.text = data != null && !string.IsNullOrEmpty(data.description)
            ? data.description : "（説明がまだ書かれていない）";

        detailStats.text = BuildStats(skill, data);
    }

    // 帯を、スキルカードの並びのすぐ上に置く。左は自動スキルの印の右から、右は画面の端まで
    void PlaceBand()
    {
        RectTransform parent = detailRoot.parent as RectTransform;
        float left = 12f;
        if (parent != null)
        {
            foreach (AutoSkillBadge b in FindObjectsOfType<AutoSkillBadge>())
            {
                if (!b.gameObject.activeInHierarchy) continue;
                ((RectTransform)b.transform).GetWorldCorners(cardCorners);
                float x = parent.InverseTransformPoint(cardCorners[2]).x - parent.rect.xMin;
                left = Mathf.Max(left, x + 36f);   // 歯車の印が右下にはみ出す分も空ける
            }
            left = Mathf.Min(left, parent.rect.width * 0.4f);
        }
        detailRoot.offsetMin = new Vector2(left, detailRoot.offsetMin.y);
        detailRoot.offsetMax = new Vector2(-12f, detailRoot.offsetMax.y);

        SkillButtonUI any = selected != null ? selected : FindObjectOfType<SkillButtonUI>();
        RectTransform lane = any != null ? any.transform.parent as RectTransform : null;
        if (lane == null) return;
        float top = float.MinValue;
        foreach (Transform child in lane)
        {
            if (!child.gameObject.activeInHierarchy || !(child is RectTransform rt)) continue;
            rt.GetWorldCorners(cardCorners);
            top = Mathf.Max(top, cardCorners[1].y);
        }
        if (top == float.MinValue) return;
        Vector3 p = detailRoot.position;
        detailRoot.position = new Vector3(p.x, top, p.z);
        detailRoot.anchoredPosition += new Vector2(0f, 12f);
    }

    // 数値の並び（1つの文。与えるダメージ・状態異常は赤、回復は緑）
    string BuildStats(SkillBase skill, SkillData data)
    {
        List<string> parts = new List<string>();
        SkillLevelData lv = data != null ? data.GetLevelData(skill.currentLevel) : null;

        if (lv != null)
        {
            if (lv.baseDamage > 0f || lv.attackReferenceRate > 0f)
                parts.Add($"<color={Red}>ダメージ {skill.PreviewDamage:0}</color><size=80%>（{DamageLabel(lv)}）</size>");

            if (lv.baseHeal > 0f || lv.hpReferenceRate > 0f)
                parts.Add($"<color={Green}>回復 {skill.PreviewHeal:0}</color><size=80%>（{HealLabel(lv)}）</size>");

            if (!Mathf.Approximately(lv.rangeMultiplier, 1f))
                parts.Add($"範囲 ×{lv.rangeMultiplier:0.##}");

            if (!Mathf.Approximately(lv.durationMultiplier, 1f))
                parts.Add($"持続 ×{lv.durationMultiplier:0.##}");
        }

        // このレベルまでに解放されている特殊効果
        if (data != null)
        {
            int shown = 0;
            for (int level = 1; level <= skill.currentLevel && shown < 4; level++)
            {
                SkillLevelData step = data.GetLevelData(level);
                if (step == null || step.unlockedEffects == null) continue;

                foreach (SkillUniqueEffect effect in step.unlockedEffects)
                {
                    if (shown >= 4) break;
                    string label = EffectLabel(effect.effectType, effect.effectValue);
                    parts.Add(IsHarmful(effect.effectType) ? $"<color={Red}>{label}</color>" : label);
                    shown++;
                }
            }
        }

        return parts.Count > 0 ? string.Join("　／　", parts) : "";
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
