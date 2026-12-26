using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スキルの狙いと説明を受け持つ
//   ★ 2026-12-26 作り直し（docs/UI_USABILITY_STUDY.md §7）。前は「札を押して選ぶ → 敵の方を押す」の 2 回だった
//   ① スキルのボタンを押すと、いちばん近い敵に狙いが付く。時間がゆっくりになり、狙いの周りだけ明るく残る
//   ② 押したまま指をすべらせると、狙いが指の約 3 倍動く（設定「ドラッグの感度」）。敵のそばでは吸い付いて、敵について行く
//   ③ 離すと使う。ボタンの上の「×」で離すと、使わずにやめる
//   詳しい説明：使えないボタンの長押し（ShowFull）と、自動スキルの印のタップ（ToggleAutoDetail）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SkillSelectionController : MonoBehaviour
{
    public static SkillSelectionController Instance { get; private set; }

    [Tooltip("選択中のゲーム速度（1=通常）")]
    public float slowScale = 0.25f;

    SkillButtonUI selected;
    Canvas canvas;

    // 自動スキルの詳細を開いている間、画面のどこかを押すと閉じるための透明な膜
    Image field;

    // スキルの並びの上、左下の詳細の板
    FocusPanel detailPanel;
    RectTransform detailRoot;
    SkillDetailCard detailCard;

    const float PanelHeight = BattleSkin.SkillH * BattleSkin.Dot;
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

    // ★ 2026-10-26：プレイヤーが狙っている・詳細を開いている間（スキル自動モードは待つ）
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
        detailCard = SkillDetailCard.Create(detailPanel);   // ★ 2026-12-26 板と中身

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
    // 狙い始める。ほかの指で狙っている・止まっている時は false
    public bool BeginAim(SkillButtonUI button, Vector2 finger)
    {
        if (button == null || button.skill == null || selected != null || Stopped) return false;
        if (autoShown != null) CloseAutoDetail();
        HideFull();

        selected = button;
        selected.SetSelected(true);
        fingerFrom = fingerNow = finger;
        overCancel = false;
        locked = null;
        aimFrom = NearestEnemy();
        aimPoint = aimHome = aimFrom != null ? ScreenOf(aimFrom) : PlayerPoint() + Vector2.up * Screen.height * 0.2f;
        EnemyTapDetail.CloseIfOpen();
        SlowMotion.Request(this, slowScale);

        DragSkillBase drag = selected.skill as DragSkillBase;
        if (drag != null) { UpdateAim(); drag.AimStart(aimPoint); }
        else selected.skill.ShowAimPreview(true);

        try { ShowCompact(button.skill); }
        catch (System.Exception e) { Debug.LogError("スキルの説明の表示で失敗：" + e); }
        ShowCancel(true);
        return true;
    }

    public void MoveAim(SkillButtonUI button, Vector2 finger)
    {
        if (selected != button || button == null) return;
        fingerNow = finger;
        bool over = OverCancel(finger);
        if (over != overCancel) { overCancel = over; Haptics.Light(); }
    }

    public void EndAim(SkillButtonUI button, Vector2 finger)
    {
        if (selected != button || button == null) return;
        MoveAim(button, finger);
        SkillBase skill = selected.skill;
        DragSkillBase drag = skill as DragSkillBase;
        if (overCancel) { Deselect("× で離した"); return; }
        if (!selected.CanUseNow()) { Deselect("まだ使えない"); return; }
        if (drag != null)
        {
            UpdateAim();
            drag.AimMove(aimPoint);
            drag.OnDragEnd(aimPoint);
        }
        else skill.TryActivate();
        Deselect("使った");
    }

    // ─── 狙う所（画面の点）───
    const float SnapUnits = 60f, BodyWorld = 0.55f;   // 敵の体のふちから、吸い付く距離（UI の単位）と体の半径（ワールド）
    Vector2 fingerFrom, fingerNow, aimPoint, aimHome;
    EnemyController aimFrom, locked;
    bool overCancel;

    static bool Aimable(EnemyController e) => e != null && e.gameObject.activeInHierarchy && !e.IsDeadNow;
    static Vector2 ScreenOf(EnemyController e) => Camera.main != null ? (Vector2)Camera.main.WorldToScreenPoint(e.transform.position) : Vector2.zero;
    static Vector2 PlayerPoint()
    {
        Camera c = Camera.main; PlayerController p = PlayerController.Current;
        return c != null && p != null ? (Vector2)c.WorldToScreenPoint(p.transform.position) : new Vector2(Screen.width * 0.5f, Screen.height * 0.34f);
    }
    static bool OnScreen(Vector2 s)
    {
        Camera c = Camera.main;
        return c != null && s.x > 0f && s.y > 0f && s.x < c.pixelWidth && s.y < c.pixelHeight;
    }

    // 画面に写っている敵のうち、自機にいちばん近い敵
    static EnemyController NearestEnemy()
    {
        EnemyController best = null; float bestD = float.MaxValue; Vector2 me = PlayerPoint();
        foreach (EnemyController e in EnemyController.Active)
        {
            if (!Aimable(e)) continue;
            Vector2 s = ScreenOf(e);
            float d = (s - me).sqrMagnitude;
            if (OnScreen(s) && d < bestD) { bestD = d; best = e; }
        }
        return best;
    }

    void UpdateAim()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        if (Aimable(aimFrom)) aimHome = ScreenOf(aimFrom);   // 動いた敵について行く
        Vector2 p = aimHome + (fingerNow - fingerFrom) * DragSkillBase.AimGain;
        p.x = Mathf.Clamp(p.x, 0f, cam.pixelWidth); p.y = Mathf.Clamp(p.y, 0f, cam.pixelHeight);

        float reach = SnapUnits * canvas.rootCanvas.scaleFactor + BodyWorld * cam.pixelHeight / (2f * cam.orthographicSize);
        EnemyController near = null; float nearD = reach;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (!Aimable(e)) continue;
            float d = Vector2.Distance(ScreenOf(e), p);
            if (d < nearD) { nearD = d; near = e; }
        }
        if (near != locked) { locked = near; if (near != null) Haptics.Light(); }
        aimPoint = near != null ? ScreenOf(near) : p;
    }

    // ─── 暗幕と、やめる所 ───
    Image veil, cancel;
    float veilA;
    const float VeilSize = 5200f, CancelReach = 110f;

    void ShowCancel(bool on)
    {
        if (!on) { if (cancel != null) cancel.gameObject.SetActive(false); return; }
        if (cancel == null)
        {
            cancel = BattleSkin.Picture(canvas.transform, BattleSkin.RedDisc, "SkillCancel");
            Image x = BattleSkin.Picture(cancel.transform, PixIcons.Get("close"), "X");
            x.color = BattleSkin.Text;
            UITheme.Stretch(x.rectTransform, 38f, 38f, 38f, 38f);
        }
        SkillHandLayout hand = selected.GetComponentInParent<SkillHandLayout>();
        SkillHandLayout.PlaceCorner(cancel.rectTransform, SkillHandLayout.CancelSlot(hand != null ? hand.Count : 5));
        cancel.rectTransform.sizeDelta = new Vector2(150f, 150f);
        cancel.transform.SetAsLastSibling();
        cancel.gameObject.SetActive(true);
    }

    bool OverCancel(Vector2 finger)
    {
        if (cancel == null || !cancel.gameObject.activeSelf) return false;
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(cancel.rectTransform, finger, UiCamera, out Vector2 local) && local.magnitude * cancel.rectTransform.localScale.x < CancelReach;
    }

    Camera UiCamera => canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;

    void RefreshVeil()
    {
        veilA = Mathf.MoveTowards(veilA, selected != null ? 1f : 0f, Time.unscaledDeltaTime * 7f);
        if (veil == null)
        {
            if (veilA <= 0f) return;
            veil = BattleSkin.Picture(canvas.transform, BattleSkin.Spot, "SkillVeil");
            veil.rectTransform.sizeDelta = new Vector2(VeilSize, VeilSize);
            veil.transform.SetAsFirstSibling();   // 戦場の上、ボタンや板の下
        }
        veil.enabled = veilA > 0f;
        if (!veil.enabled) return;
        if (selected != null)
        {
            Vector2 at = selected.skill is DragSkillBase ? aimPoint : PlayerPoint();
            RectTransform root = (RectTransform)canvas.transform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(root, at, UiCamera, out Vector2 local))
                veil.rectTransform.position = root.TransformPoint(local);
        }
        veil.color = new Color(0.02f, 0.04f, 0.06f, 0.5f * veilA);
        if (cancel != null && cancel.gameObject.activeSelf)
        {
            cancel.color = overCancel ? new Color(1f, 0.75f, 0.7f) : Color.white;
            cancel.rectTransform.localScale = Vector3.one * (overCancel ? 1.18f : 1f);
        }
    }

    static bool Stopped => (PauseManager.Instance != null && PauseManager.Instance.IsPaused)
        || (ResultManager.Instance != null && ResultManager.Instance.resultPanel != null && ResultManager.Instance.resultPanel.activeInHierarchy);

    public void Deselect(string reason = "")
    {
        ShowCancel(false);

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
        if (Stopped)
        {
            if (autoShown != null) CloseAutoDetail();
            if (selected != null) Deselect("止まった");   // 時間は止まっているので、SlowMotion 側は触らずに解除だけする
        }
        else if (selected != null && (!selected.isActiveAndEnabled || PlayerController.Downed || StageCinematics.BossBusy)) Deselect("狙えなくなった");

        if (selected != null && selected.skill is DragSkillBase drag)
        {
            UpdateAim();
            drag.AimMove(aimPoint);
        }
        // ★ 2026-10-31 狙っている間、効き目が届く相手を白く点滅させる
        SkillTargetHighlight.Tick(selected != null && !overCancel ? selected.skill : null);
        RefreshVeil();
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
        if (!show) { if (autoToggle != null) autoToggle.gameObject.SetActive(false); return; }
        if (autoToggle == null)
        {
            RectTransform rt = UITheme.NewRect("AutoToggle", detailRoot);
            autoToggleImage = rt.gameObject.AddComponent<Image>();
            rt.gameObject.AddComponent<PaperSkinned>();
            autoToggle = rt.gameObject.AddComponent<Button>();
            autoToggleLabel = UITheme.NewText(rt, "", 26f, UITheme.Text, TextAlignmentOptions.Center, "Label");
            UITheme.Stretch(autoToggleLabel.rectTransform);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(66f, 13f) * BattleSkin.Dot;
            rt.anchoredPosition = new Vector2(-13f, -23f) * BattleSkin.Dot;   // MP・待ち時間の右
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
        bool off = autoShown.AutoOff, passive = autoShown.IsPassive;
        autoToggleImage.sprite = BattleSkin.Tag(66, 13);
        autoToggleImage.color = passive ? new Color32(70, 84, 82, 255) : off ? new Color32(104, 66, 54, 255) : new Color32(74, 124, 62, 255);
        autoToggleLabel.text = passive ? "常時" : off ? "自動：切" : "自動：入";
        autoToggleLabel.color = BattleSkin.Text;
        foreach (Graphic g in autoToggle.GetComponentsInChildren<Graphic>(true))
            g.raycastTarget = g == autoToggleImage;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 左側の詳細表示
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 狙っている間の短い説明（HP の板の上。名前と、いちばん大事な数字）
    void ShowCompact(SkillBase skill)
    {
        SkillData data = skill.skillData;
        int rarity = data != null ? data.rarity : 0;
        string title = $"{skill.skillName}　<size=80%><color=#E8C870>Lv{skill.currentLevel}</color></size>";
        string body;
        SkillLevelData lv = data != null ? data.GetLevelData(skill.currentLevel) : null;
        bool damage = lv != null && (lv.baseDamage > 0f || lv.attackReferenceRate > 0f);
        bool heal = lv != null && (lv.baseHeal > 0f || lv.hpReferenceRate > 0f);
        if (damage) body = $"<color={Red}>ダメージ {skill.PreviewDamage:0}</color>" + (heal ? $"　<color={Green}>回復 {skill.PreviewHeal:0}</color>" : "");
        else if (heal) body = $"<color={Green}>回復 {skill.PreviewHeal:0}</color>";
        else body = FirstSentence(data != null ? data.description : "");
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

    // 使えないボタンの長押し：詳しい板（指を離すと消える）
    public void ShowFull(SkillButtonUI button)
    {
        if (button == null || button.skill == null || selected != null || Stopped) return;
        if (autoShown != null) CloseAutoDetail();
        ShowAutoToggle(false);
        EnterSlowMotion();
        try { ShowDetailFor(button.skill); }
        catch (System.Exception e) { Debug.LogError("スキル詳細の表示で失敗：" + e); }
    }

    public void HideFull()
    {
        if (detailRoot != null) detailRoot.gameObject.SetActive(false);
        if (autoShown == null) { SelectionFocus.Hide(); if (selected == null) RestoreTime(); }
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
        FillStats(skill, data, accent, rarity);
    }

    // 数値：いちばん大事な数字（ダメージ・回復）は大きく、ほかの効果は右に1行ずつ（デバフは赤、回復は緑）
    void FillStats(SkillBase skill, SkillData data, Color accent, int rarity)
    {
        var side = new List<(string label, string value)>();
        SkillLevelData lv = data != null ? data.GetLevelData(skill.currentLevel) : null;
        string bigLabel = null, big = null;
        Color bigColor = BattleSkin.Text;

        if (lv != null)
        {
            bool damage = lv.baseDamage > 0f || lv.attackReferenceRate > 0f;
            bool heal = lv.baseHeal > 0f || lv.hpReferenceRate > 0f;
            if (damage)
            {
                // ★ 2026-10-28：理論火力（今の攻撃力で。号令・鷹の目などの強化がかかっていれば、それも込み）
                Component me = skill.Caster is PlayerSkillCaster pcs ? pcs.Player : null;
                float pw = me != null ? SkillStatus.Power(me) : 1f;
                bigLabel = "理論火力"; bigColor = new Color(1f, 0.5f, 0.38f);
                big = $"{skill.PreviewDamage:0}";
                side.Add(("計算", DamageLabel(lv) + (pw > 1.001f ? $"　<color=#E8A69E>強化 ×{pw:0.##}</color>" : "")));
                if (heal) side.Add(("回復", $"<color={Green}>{skill.PreviewHeal:0}</color>（{HealLabel(lv)}）"));
            }
            else if (heal)
            {
                bigLabel = "回復"; bigColor = new Color(0.56f, 0.9f, 0.5f);
                big = $"{skill.PreviewHeal:0}";
                side.Add(("計算", HealLabel(lv)));
            }

            if (!Mathf.Approximately(lv.rangeMultiplier, 1f))
                side.Add(("範囲", $"×{lv.rangeMultiplier:0.##}"));

            if (!Mathf.Approximately(lv.durationMultiplier, 1f))
                side.Add(("持続", $"×{lv.durationMultiplier:0.##}"));
        }

        // ★ 2026-10-28：使った結果（今の状態に重ねた値）：攻撃・速さ・受けるダメージは「今 → 使うと」、回復は合計とHPの行き先
        if (skill.Caster is PlayerSkillCaster pc && pc.Player != null &&
            skill.Preview(lv, skill.currentLevel, pc.Player.MaxHP, out SkillBase.Outcome oc))
        {
            SkillStatus st = SkillStatus.Of(pc.Player);
            string Arrow(float now, float mul) => $"×{now:0.##} → <b>×{now * mul:0.##}</b>";
            if (!Mathf.Approximately(oc.power, 1f)) side.Add(("攻撃", $"{Arrow(st.PowerMul, oc.power)}"));
            if (!Mathf.Approximately(oc.speed, 1f)) side.Add(("速さ", $"{Arrow(st.SpeedMul, oc.speed)}"));
            if (!Mathf.Approximately(oc.taken, 1f)) side.Add(("受けるダメージ", $"{Arrow(st.DamageTakenMul, oc.taken)}"));
            if (oc.crit > 0f) side.Add(("会心率", $"+{st.CritBonus * 100f:0}% → <b>+{(st.CritBonus + oc.crit) * 100f:0}%</b>"));
            if (!Mathf.Approximately(oc.magicTaken, 1f)) side.Add(("魔法の受けるダメージ", $"{Arrow(st.MagicTakenMul, oc.magicTaken)}"));
            if (oc.mp > 0f) side.Add(("MP", $"{pc.Player.CurrentMP:0} → <b>{Mathf.Min(pc.Player.MaxMP, pc.Player.CurrentMP + pc.Player.MaxMP * oc.mp):0}</b>/{pc.Player.MaxMP:0}"));
            if (oc.guard > 0) side.Add(("守り", $"よけ {st.DodgeCharges} → <b>{Mathf.Max(st.DodgeCharges, oc.guard)}</b>"));
            if (Mathf.Abs(oc.heal) >= 0.5f)
            {
                float hp = pc.Player.HPRatio * pc.Player.MaxHP, max = pc.Player.MaxHP;
                float after = Mathf.Clamp(hp + oc.heal, 1f, max);
                side.Add(oc.heal > 0f
                    ? ("回復の合計", $"<color={Green}>{oc.heal:0}</color>　HP {hp:0} → <b>{after:0}</b>/{max:0}")
                    : ("HPを払う", $"<color={Red}>{-oc.heal:0}</color>　HP {hp:0} → <b>{after:0}</b>"));
            }
        }

        // ★ 2026-10-28：効き目（強さ・時間・範囲など。スキルごとの Describe）
        var info = new List<(string label, string value)>();
        skill.Describe(info, lv, skill.currentLevel);
        foreach (var (label, value) in info)
            side.Add((label, value));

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
                    side.Add(("", IsHarmful(effect.effectType) ? $"<color={Red}>{label}</color>" : label));
                    shown++;
                }
            }
        }

        // 由来の文は図鑑で読む。ここは「何が起きるか」だけ
        string text = data != null && !string.IsNullOrEmpty(data.description) ? StoryText.ItemText(data.description) : "";
        int cut = text.IndexOf('\n');
        if (cut >= 0 && cut < text.Length - 1) text = text.Substring(cut + 1);
        cut = text.IndexOf("敵が使うと");   // 戦っている間は、自分が使う時の事だけ
        if (cut > 0) text = text.Substring(0, cut);
        detailCard.Show(skill, data, accent, ItemCardView.RarityLabel(rarity), Luminance(accent) > 0.62f ? new Color(0.14f, 0.1f, 0.03f) : Color.white,
            text, bigLabel, big, bigColor, side);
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
    // 画面の膜（自動スキルの詳細を、ほかの所を押して閉じる）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public class FieldCatcher : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public SkillSelectionController owner;
        public void OnPointerDown(PointerEventData eventData) { }
        public void OnPointerUp(PointerEventData eventData) => owner?.CloseAutoDetail();
    }
}
