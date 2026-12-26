using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スキル自動モードと戦闘の速さ（2026-10-26）
//   ・「自動」：スキル自動モードのオン・オフ（GameSettings.AutoBattle）
//       HPが減っていれば回復のスキルを最優先で、減っていなければ攻撃のスキルを、いちばん近い敵へ自動で使う。
//       自動で発動するスキル（脱兎など）はもとから自動。強化・守りのスキル（号令など）は自動では使わない
//   ・「速さ」：押すたびに GameSettings.BattleSpeedChoices を順に切り替える（今は×1・×2）
//   ★ 2026-10-26：ボタンは戦闘の画面から外し、ポーズ画面の真ん中に置く（AddToPausePanel）。
//     戦闘中は見えない入れ物（BattleControls）だけが残り、自動モードを動かす
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class BattleControls : MonoBehaviour
{
    const float ButtonW = 300f, ButtonH = 130f, ButtonGapX = 500f;
    const float HealBelowHP = 0.75f;      // HPがこれより少なければ回復を先に
    const float AttackRange = 7.5f;       // この中に敵がいる時だけ、攻撃のスキルを使う
    const float CastGap = 0.9f;           // 自動で使う間隔

    static Image autoBack, speedBack, hudBack, hudAutoBack, hudZoomBack;
    static TextMeshProUGUI autoLabel, speedLabel, hudLabel, hudAutoLabel, hudZoomLabel;
    float nextCast;
    PlayerController player;

    // 戦闘の画面には何も出さず、自動モードを動かす入れ物だけを作る
    public static void Create(RectTransform pauseButton)
    {
        if (pauseButton == null || pauseButton.parent == null) return;
        if (pauseButton.parent.Find("BattleControls") != null) return;
        RectTransform root = UITheme.NewRect("BattleControls", pauseButton.parent);
        root.sizeDelta = Vector2.zero;
        root.gameObject.AddComponent<BattleControls>();
    }

    // ★ 2026-11-26：ポーズ画面の真ん中は「設定」だけ（「自動」「速さ」は戦闘の画面の小さなボタンだけにした）。何度呼んでも1回だけ作る
    public static void AddToPausePanel(GameObject panel)
    {
        if (panel == null || panel.transform.Find("PauseSettingsRow") != null) return;
        RectTransform row = UITheme.NewRect("PauseSettingsRow", panel.transform);
        row.anchorMin = row.anchorMax = new Vector2(0.5f, 0.5f);
        row.pivot = new Vector2(0.5f, 0.5f);
        row.sizeDelta = new Vector2(ButtonGapX + ButtonW, ButtonH);
        row.anchoredPosition = new Vector2(0f, 40f);
        Image back = NewButton(row, 0f, "SettingsButton", out TextMeshProUGUI label, SettingsPanel.Open);
        back.rectTransform.sizeDelta = new Vector2(ButtonGapX + ButtonW, ButtonH);
        label.text = "設定";
        label.color = UITheme.Text;
    }

    // ★ 2026-11-18：0章のポーズ画面の真ん中に「チュートリアルをスキップ」を置く（スキップできる間だけ。何度呼んでも1回だけ作る）
    public static void AddTutorialSkipToPausePanel(GameObject panel)
    {
        if (panel == null || !TutorialSkip.Available || panel.transform.Find("TutorialSkipRow") != null) return;
        RectTransform row = UITheme.NewRect("TutorialSkipRow", panel.transform);
        row.anchorMin = row.anchorMax = new Vector2(0.5f, 0.5f);
        row.pivot = new Vector2(0.5f, 0.5f);
        row.sizeDelta = new Vector2(ButtonGapX + ButtonW, ButtonH);
        row.anchoredPosition = new Vector2(0f, 40f);
        Image back = NewButton(row, 0f, "TutorialSkipButton", out TextMeshProUGUI label, TutorialSkip.Confirm, gated: false);
        back.rectTransform.sizeDelta = new Vector2(ButtonGapX + ButtonW, ButtonH);
        label.text = TutorialSkip.ButtonLabel;
        label.color = UITheme.Text;
    }

    static void NextSpeed()
    {
        float[] choices = GameSettings.BattleSpeedChoices;
        int i = System.Array.IndexOf(choices, GameSettings.BattleSpeed);
        GameSettings.BattleSpeed = choices[(i + 1) % choices.Length];
        GameSpeed.Reapply();
        Refresh();
    }

    // ★ 2026-11-02 HPのバーの右上の小さな「×1」ボタン（戦闘中に押せる）。parent の右下を基準に置く
    public static RectTransform HudSpeedButton { get; private set; }
    public static void CreateHudSpeedButton(RectTransform parent, Vector2 anchoredPosition, float width = 124f, float height = 56f)
    {
        if (parent == null || parent.Find("HudSpeedButton") != null) return;
        hudBack = NewButton(parent, 0f, "HudSpeedButton", out hudLabel, NextSpeed);
        RectTransform r = hudBack.rectTransform;
        HudSpeedButton = r;
        r.anchorMin = r.anchorMax = new Vector2(0f, 0f);
        r.pivot = new Vector2(0f, 0f);
        r.sizeDelta = new Vector2(width, height);
        r.anchoredPosition = anchoredPosition;
        hudBack.raycastTarget = true;
        Pill(hudBack, hudLabel);
        Refresh();
    }

    // ★ 2026-11-18 速さのボタンのすぐ上の「自動」ボタン（スキル自動モードのオン・オフ。ポーズの「自動」と同じ物）
    public static RectTransform HudAutoButton { get; private set; }
    public static void CreateHudAutoButton(RectTransform parent, Vector2 anchoredPosition, float width = 124f, float height = 56f)
    {
        if (parent == null || parent.Find("HudAutoButton") != null) return;
        hudAutoBack = NewButton(parent, 0f, "HudAutoButton", out hudAutoLabel, () =>
        {
            GameSettings.AutoBattle = !GameSettings.AutoBattle;
            Refresh();
        });
        RectTransform r = hudAutoBack.rectTransform;
        HudAutoButton = r;
        r.anchorMin = r.anchorMax = new Vector2(0f, 0f);
        r.pivot = new Vector2(0f, 0f);
        r.sizeDelta = new Vector2(width, height);
        r.anchoredPosition = anchoredPosition;
        hudAutoBack.raycastTarget = true;
        Pill(hudAutoBack, hudAutoLabel);
        Refresh();
    }

    // ★ 2026-12-08 「自動」のすぐ上の見え方のボタン（遠い／ふつう／近い。押すたびに切り替わる）
    public static RectTransform HudZoomButton { get; private set; }
    public static void CreateHudZoomButton(RectTransform parent, Vector2 anchoredPosition, float width = 124f, float height = 56f)
    {
        if (parent == null || parent.Find("HudZoomButton") != null) return;
        hudZoomBack = NewButton(parent, 0f, "HudZoomButton", out hudZoomLabel, () =>
        {
            CameraAutoZoom.ZoomStep = (CameraAutoZoom.ZoomStep + CameraAutoZoom.ZoomSteps.Length - 1) % CameraAutoZoom.ZoomSteps.Length;   // ふつう → 遠い → 近い → ふつう
            Sound.Play(Sound.UiTap, 0.6f);
            Refresh();
        });
        RectTransform r = hudZoomBack.rectTransform;
        HudZoomButton = r;
        r.anchorMin = r.anchorMax = new Vector2(0f, 0f);
        r.pivot = new Vector2(0f, 0f);
        r.sizeDelta = new Vector2(width, height);
        r.anchoredPosition = anchoredPosition;
        hudZoomBack.raycastTarget = true;
        Pill(hudZoomBack, hudZoomLabel);
        Refresh();
    }

    // ★ 2026-12-26 右上の小さなボタンの見た目（戦闘の部品の丸い札。ふつうと違う設定の時はこはくのふち）
    static void Pill(Image back, TextMeshProUGUI label)
    {
        PixFit fit = back.GetComponent<PixFit>();
        if (fit != null) Object.Destroy(fit);
        back.type = Image.Type.Simple; back.color = Color.white;
        label.fontSize = 32f; label.fontStyle = FontStyles.Normal;
    }
    static void PillState(Image back, TextMeshProUGUI label, bool on, bool dim = false)
    {
        back.sprite = BattleSkin.Pill(Mathf.RoundToInt(back.rectTransform.sizeDelta.x / BattleSkin.Dot), on);
        label.color = dim ? BattleSkin.TextDim : BattleSkin.Text;
    }

    static string SpeedText(float speed) => "×" + speed.ToString("0.#");

    static Image NewButton(RectTransform root, float x, string name, out TextMeshProUGUI label, UnityEngine.Events.UnityAction onClick, bool gated = true)
    {
        Image back = UITheme.NewPanel(root, Color.white, name, true);
        back.gameObject.AddComponent<PaperSkinned>();   // 塗り直しで色（オン・オフ）を消されないように
        Pix.Apply(back, Pix.Shape.Raised, UITheme.PanelRaised); PixFit.Add(back);   // ★ 2026-11-27 コードの板（縁の色でオン・オフ）
        ButtonPress.Add(back.gameObject);
        RectTransform r = back.rectTransform;
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(ButtonW, ButtonH);
        r.anchoredPosition = new Vector2(x, 0f);
        label = UITheme.NewText(r, "", 40f, UITheme.LightText, TextAlignmentOptions.Center, "Label");
        label.fontStyle = FontStyles.Bold;
        label.raycastTarget = false;
        UITheme.Stretch(label.rectTransform);
        Button b = back.gameObject.AddComponent<Button>();
        b.onClick.AddListener(() => { if (!gated || TutorialGate.AllowsUI(back.transform)) onClick(); });   // ★ チュートリアルの案内中は押せない（スキップのボタンは別）
        return back;
    }

    static readonly Color AutoOnColor = UITheme.Good, SpeedOnColor = UITheme.Accent, OffColor = UITheme.PanelRaised;

    static void Refresh()
    {
        bool on = GameSettings.AutoBattle;
        float speed = GameSettings.BattleSpeed;
        if (autoBack != null && autoLabel != null)
        {
            autoLabel.text = on ? "自動：オン" : "自動：オフ";
            autoBack.color = on ? AutoOnColor : OffColor;
            autoLabel.color = UITheme.Text;
        }
        if (speedBack != null && speedLabel != null)
        {
            speedLabel.text = "速さ：" + SpeedText(speed);
            speedBack.color = speed > 1f ? SpeedOnColor : OffColor;
            speedLabel.color = UITheme.Text;
        }
        if (hudBack != null && hudLabel != null)
        {
            hudLabel.text = SpeedText(speed);
            PillState(hudBack, hudLabel, speed > 1f);
        }
        if (hudZoomBack != null && hudZoomLabel != null)
        {
            int z = CameraAutoZoom.ZoomStep;
            hudZoomLabel.text = CameraAutoZoom.ZoomNames[z];
            PillState(hudZoomBack, hudZoomLabel, z != 1);
        }
        if (hudAutoBack != null && hudAutoLabel != null)
        {
            hudAutoLabel.text = "自動";
            PillState(hudAutoBack, hudAutoLabel, on, !on);
        }
    }

    // ━━━ スキル自動モード ━━━
    void Update()
    {
        if (!GameSettings.AutoBattle || Time.time < nextCast) return;
        if (TutorialGate.AutoSkillsHeld) return;   // ★ 2026-11-16 0 章②：スキルの案内が済むまで、自動では使わない
        if (Time.timeScale <= 0f || (PauseManager.Instance != null && PauseManager.Instance.IsPaused)) return;
        if (SkillSelectionController.Instance != null && SkillSelectionController.Instance.IsHandling) return;
        if (player == null) player = FindObjectOfType<PlayerController>();
        PlayerController p = player;
        if (p == null || p.HPRatio <= 0f) return;

        SkillBase heal = null, attack = null, cleanse = null;
        foreach (SkillBase s in FindObjectsOfType<SkillBase>())
        {
            if (s == null || s.IsAuto || s.IsPassive || s.IsEnemyCast || !s.IsReady || s.skillData == null) continue;
            if (!(s.Caster is PlayerSkillCaster)) continue;
            if (PlayerSkillCaster.CostNow(s.mpCost) > p.CurrentMP) continue;
            if (s is DewSanctuarySkill dew) { if (cleanse == null && dew.PlayerNeedsCleanse()) cleanse = s; continue; }   // ★ 2026-12-15 朝露の祈り：悪い効果がかかった時
            if (IsHeal(s)) { if (heal == null) heal = s; }
            else if (IsAttack(s) && s.HasOpponentWithin(AttackRange))
            {
                // いちばん強い（ダメージの大きい）攻撃のスキルから
                if (attack == null || Power(s) > Power(attack)) attack = s;
            }
        }

        SkillBase pick = p.HPRatio < HealBelowHP && heal != null ? heal : attack;
        if (cleanse != null) pick = cleanse;
        if (pick != null && pick.CastAuto()) nextCast = Time.time + CastGap;
        else nextCast = Time.time + 0.25f;
    }

    static bool IsHeal(SkillBase s)
    {
        SkillType t = s.skillData.skillType;
        return t == SkillType.Heal || t == SkillType.PrayerLight || t == SkillType.AutoHeal
            || t == SkillType.HealingDrops || t == SkillType.CheekPouch || t == SkillType.SaplingBlessing
            || t == SkillType.ForestBreath || t == SkillType.ForestGrace;   // ★ 2章の回復（朝露の祈りは 2026-12-15 から悪い効果を消す。上で別に選ぶ）
    }

    static bool IsAttack(SkillBase s)
    {
        SkillLevelData lv = s.skillData.GetLevelData(s.currentLevel);
        return lv != null && (lv.baseDamage > 0f || lv.attackReferenceRate > 0f);
    }

    static float Power(SkillBase s)
    {
        SkillLevelData lv = s.skillData.GetLevelData(s.currentLevel);
        return lv != null ? lv.baseDamage + lv.attackReferenceRate * 10f : 0f;
    }
}
