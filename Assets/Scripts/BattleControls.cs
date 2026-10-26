using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 戦闘の右上、一時停止の横のボタン（2026-10-26）
//   ・「自動」：スキル自動モードのオン・オフ（GameSettings.AutoBattle）
//       HPが減っていれば回復のスキルを最優先で、減っていなければ攻撃のスキルを、いちばん近い敵へ自動で使う。
//       自動で発動するスキル（脱兎など）はもとから自動。強化・守りのスキル（号令など）は自動では使わない
//   ・「×1」：戦闘の速さ。押すたびに GameSettings.BattleSpeedChoices を順に切り替える（今は×1・×2）
//   BattleHUDArt が一時停止ボタンを右上に置いた後に作る
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class BattleControls : MonoBehaviour
{
    const float Size = 92f, Gap = 10f;
    const float HealBelowHP = 0.75f;      // HPがこれより少なければ回復を先に
    const float AttackRange = 7.5f;       // この中に敵がいる時だけ、攻撃のスキルを使う
    const float CastGap = 0.9f;           // 自動で使う間隔

    Image autoBack, speedBack;
    TextMeshProUGUI autoLabel, speedLabel;
    float nextCast;
    PlayerController player;

    public static void Create(RectTransform pauseButton)
    {
        if (pauseButton == null || pauseButton.parent == null) return;
        if (pauseButton.parent.Find("BattleControls") != null) return;
        RectTransform root = UITheme.NewRect("BattleControls", pauseButton.parent);
        root.anchorMin = root.anchorMax = new Vector2(1f, 1f);
        root.pivot = new Vector2(1f, 1f);
        root.sizeDelta = new Vector2(Size * 2f + Gap, Size);
        root.anchoredPosition = pauseButton.anchoredPosition + new Vector2(-pauseButton.sizeDelta.x - Gap, 0f);
        BattleControls c = root.gameObject.AddComponent<BattleControls>();
        c.autoBack = c.NewButton(root, 0, out c.autoLabel, () =>
        {
            GameSettings.AutoBattle = !GameSettings.AutoBattle;
            c.Refresh();
        });
        c.speedBack = c.NewButton(root, 1, out c.speedLabel, () =>
        {
            int[] choices = GameSettings.BattleSpeedChoices;
            int i = System.Array.IndexOf(choices, GameSettings.BattleSpeed);
            GameSettings.BattleSpeed = choices[(i + 1) % choices.Length];
            GameSpeed.Reapply();
            c.Refresh();
        });
        c.Refresh();
    }

    // index 0＝右（一時停止のすぐ左）、1＝その左
    Image NewButton(RectTransform root, int index, out TextMeshProUGUI label, UnityEngine.Events.UnityAction onClick)
    {
        Image back = UITheme.NewPanel(root, Color.white, index == 0 ? "AutoButton" : "SpeedButton", true);
        back.sprite = GeneratedSprites.Circle;
        back.type = Image.Type.Simple;
        RectTransform r = back.rectTransform;
        r.anchorMin = r.anchorMax = new Vector2(1f, 0.5f);
        r.pivot = new Vector2(1f, 0.5f);
        r.sizeDelta = new Vector2(Size, Size);
        r.anchoredPosition = new Vector2(-index * (Size + Gap), 0f);
        Image ring = UITheme.NewPanel(r, UITheme.Gold, "Ring");
        ring.sprite = GeneratedSprites.Circle;
        ring.type = Image.Type.Simple;
        UITheme.Stretch(ring.rectTransform, -4f, -4f, -4f, -4f);
        ring.transform.SetAsFirstSibling();
        ring.raycastTarget = false;
        label = UITheme.NewText(r, "", 30f, UITheme.LightText, TextAlignmentOptions.Center, "Label");
        label.fontStyle = FontStyles.Bold;
        label.raycastTarget = false;
        TextOutline.Set(label, 0.25f, new Color32(30, 14, 6, 255));
        UITheme.Stretch(label.rectTransform);
        Button b = back.gameObject.AddComponent<Button>();
        b.onClick.AddListener(onClick);
        return back;
    }

    void Refresh()
    {
        bool on = GameSettings.AutoBattle;
        autoLabel.text = "自動";
        autoBack.color = on ? new Color(0.25f, 0.6f, 0.3f, 1f) : new Color(0.22f, 0.16f, 0.12f, 0.9f);
        autoLabel.color = on ? Color.white : new Color(0.75f, 0.7f, 0.62f, 1f);
        int speed = GameSettings.BattleSpeed;
        speedLabel.text = "×" + speed;
        speedBack.color = speed > 1 ? new Color(0.75f, 0.45f, 0.15f, 1f) : new Color(0.22f, 0.16f, 0.12f, 0.9f);
    }

    // ━━━ スキル自動モード ━━━
    void Update()
    {
        if (!GameSettings.AutoBattle || Time.time < nextCast) return;
        if (Time.timeScale <= 0f || (PauseManager.Instance != null && PauseManager.Instance.IsPaused)) return;
        if (SkillSelectionController.Instance != null && SkillSelectionController.Instance.IsHandling) return;
        if (player == null) player = FindObjectOfType<PlayerController>();
        PlayerController p = player;
        if (p == null || p.HPRatio <= 0f) return;

        SkillBase heal = null, attack = null;
        foreach (SkillBase s in FindObjectsOfType<SkillBase>())
        {
            if (s == null || s.IsAuto || s.IsEnemyCast || !s.IsReady || s.skillData == null) continue;
            if (!(s.Caster is PlayerSkillCaster)) continue;
            if (s.mpCost > p.CurrentMP) continue;
            if (IsHeal(s)) { if (heal == null) heal = s; }
            else if (IsAttack(s) && s.HasOpponentWithin(AttackRange))
            {
                // いちばん強い（ダメージの大きい）攻撃のスキルから
                if (attack == null || Power(s) > Power(attack)) attack = s;
            }
        }

        SkillBase pick = p.HPRatio < HealBelowHP && heal != null ? heal : attack;
        if (pick != null && pick.CastAuto()) nextCast = Time.time + CastGap;
        else nextCast = Time.time + 0.25f;
    }

    static bool IsHeal(SkillBase s)
    {
        SkillType t = s.skillData.skillType;
        return t == SkillType.Heal || t == SkillType.PrayerLight || t == SkillType.AutoHeal;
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
