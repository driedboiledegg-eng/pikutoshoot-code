using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SkillDetailPanelUI : MonoBehaviour
{
    [Header("=== 基本情報表示 ===")]
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI levelText;
    public Image iconImage;
    public Image rarityFrame;

    [Header("=== タブボタン ===")]
    public Button currentLvTabButton;
    public Button nextLvTabButton;

    [Header("=== ステータス表示 ===")]
    public TextMeshProUGUI cooldownText;
    public TextMeshProUGUI mpCostText;
    public TextMeshProUGUI baseDamageText;
    public TextMeshProUGUI attackRateText;
    public TextMeshProUGUI baseHealText;
    public TextMeshProUGUI hpRateText;
    public TextMeshProUGUI rangeText;
    public TextMeshProUGUI durationText;

    [Header("=== ボタン ===")]
    public Button upgradeButton;
    public TextMeshProUGUI upgradeButtonText;
    public Button backButton;

    [Header("=== 強化費用表示 ===")]
    public TextMeshProUGUI upgradeCostText;

    [Header("=== 特殊効果リスト ===")]
    public Transform effectListContent;   // ScrollViewのContent
    public GameObject effectEntryPrefab;  // 1行分のPrefab（アクセサリと共用可）

    // 内部変数
    private SkillInventoryItem currentItem;
    private UpgradePanelUI parentUI;
    private bool showingCurrentLv = true;

    void Start()
    {
        if (backButton != null)
            backButton.onClick.AddListener(OnBackButton);
        if (upgradeButton != null)
            upgradeButton.onClick.AddListener(OnUpgradeButton);
        if (currentLvTabButton != null)
            currentLvTabButton.onClick.AddListener(
                () => SwitchTab(true));
        if (nextLvTabButton != null)
            nextLvTabButton.onClick.AddListener(
                () => SwitchTab(false));
    }

    // 詳細画面を開く
    public void OpenDetail(
        SkillInventoryItem item, UpgradePanelUI parent)
    {
        currentItem = item;
        parentUI    = parent;
        showingCurrentLv = true;

        gameObject.SetActive(true);
        RefreshUI();
    }

    // UI全体を更新する
    void RefreshUI()
    {
        if (currentItem == null) return;

        SkillData data = currentItem.skillData;

        // 表示するレベルを決める
        int lv = showingCurrentLv
            ? currentItem.level
            : Mathf.Min(currentItem.level + 1, 5);

        // 基本情報
        if (nameText != null)
            nameText.text = data.skillName;
        if (levelText != null)
            levelText.text = $"Lv {currentItem.level}";
        if (iconImage != null && data.iconSprite != null)
            iconImage.sprite = data.iconSprite;
        if (rarityFrame != null)
            rarityFrame.color = data.GetRarityColor();

        // タブの色を更新
        UpdateTabColors();

        // レベルデータを取得
        SkillLevelData lvData   = data.GetLevelData(lv);
        SkillLevelData currData =
            data.GetLevelData(currentItem.level);

        if (lvData == null) return;

        // 次Lvタブの時、上昇する値は緑色で表示
        bool isNext = !showingCurrentLv;

        SetStatText(cooldownText,
            $"クールタイム：{lvData.cooldown:F1}秒",
            isNext && lvData.cooldown < currData.cooldown);

        SetStatText(mpCostText,
            $"MP消費：{lvData.mpCost}",
            isNext && lvData.mpCost < currData.mpCost);

        SetStatText(baseDamageText,
            $"基礎ダメージ：{lvData.baseDamage:F0}",
            isNext && lvData.baseDamage > currData.baseDamage);

        SetStatText(attackRateText,
            $"攻撃参照率：{lvData.attackReferenceRate * 100:F0}%",
            isNext && lvData.attackReferenceRate
                    > currData.attackReferenceRate);

        SetStatText(baseHealText,
            $"基礎回復量：{lvData.baseHeal:F0}",
            isNext && lvData.baseHeal > currData.baseHeal);

        SetStatText(hpRateText,
            $"HP参照率：{lvData.hpReferenceRate * 100:F0}%",
            isNext && lvData.hpReferenceRate
                    > currData.hpReferenceRate);

        SetStatText(rangeText,
            $"範囲倍率：{lvData.rangeMultiplier:F1}倍",
            isNext && lvData.rangeMultiplier
                    > currData.rangeMultiplier);

        SetStatText(durationText,
            $"持続時間倍率：{lvData.durationMultiplier:F1}倍",
            isNext && lvData.durationMultiplier
                    > currData.durationMultiplier);

        // 特殊効果リストを更新
        RefreshEffectList();

        // 強化ボタンの表示を更新
        UpdateUpgradeButton();
    }

    // テキストをセット（improved=trueで緑色）
    void SetStatText(
        TextMeshProUGUI text, string content, bool improved)
    {
        if (text == null) return;
        text.text  = content;
        text.color = improved
            ? new Color(0f, 0.8f, 0f) // 緑
            : Color.white;
    }

    // タブの色を更新する
    void UpdateTabColors()
    {
        Color activeColor   = Color.white;
        Color inactiveColor = new Color(0.6f, 0.6f, 0.6f);

        if (currentLvTabButton != null)
        {
            ColorBlock cb = currentLvTabButton.colors;
            cb.normalColor = showingCurrentLv
                ? activeColor : inactiveColor;
            currentLvTabButton.colors = cb;
        }

        if (nextLvTabButton != null)
        {
            // Lv5は次Lvタブを押せなくする
            nextLvTabButton.interactable =
                currentItem.level < 5;

            ColorBlock cb = nextLvTabButton.colors;
            cb.normalColor = !showingCurrentLv
                ? activeColor : inactiveColor;
            nextLvTabButton.colors = cb;
        }
    }

    // 強化ボタンの表示を更新する
    void UpdateUpgradeButton()
    {
        if (upgradeButton == null) return;
        // ★ 2026-10-22：合成（同じ物の重複＋ゴールド。足りない重複はかけらで）
        Synthesis.Plan plan = Synthesis.ForSkill(currentItem);
        if (plan.isMax)
        {
            upgradeButtonText.text = "MAX";
            upgradeButton.interactable = false;
            if (upgradeCostText != null) upgradeCostText.text = "";
            return;
        }
        upgradeButtonText.text = "合成";
        upgradeButton.interactable = plan.CanUpgrade;
        if (upgradeCostText != null)
        {
            upgradeCostText.text = plan.CopiesLine + "\n" + $"ゴールド {plan.gold}" + (plan.enoughGold ? "" : "（足りません）");
            upgradeCostText.enableAutoSizing = true;
            upgradeCostText.fontSizeMin = 14f;
        }
    }

    // 特殊効果リストを更新する
    void RefreshEffectList()
    {
        if (effectListContent == null) return;

        // 既存の行を全削除
        foreach (Transform child in effectListContent)
            Destroy(child.gameObject);

        if (currentItem == null) return;

        // Lv1〜5の全効果を表示
        for (int lv = 1; lv <= 5; lv++)
        {
            SkillLevelData lvData =
                currentItem.skillData.GetLevelData(lv);
            if (lvData == null) continue;
            if (lvData.unlockedEffects == null) continue;

            foreach (SkillUniqueEffect effect
                in lvData.unlockedEffects)
            {
                SpawnEffectEntry(
                    effect, lv,
                    lv <= currentItem.level,
                    lv == Mathf.Min(
                        currentItem.level + 1, 5)
                        && !showingCurrentLv);
            }
        }
    }

    // 特殊効果の1行を生成する
    void SpawnEffectEntry(
        SkillUniqueEffect effect,
        int unlockLevel,
        bool isUnlocked,
        bool isNew)
    {
        if (effectEntryPrefab == null) return;

        GameObject entry = Instantiate(
            effectEntryPrefab, effectListContent);

        TextMeshProUGUI text =
            entry.GetComponentInChildren<TextMeshProUGUI>();

        if (text != null)
        {
            string effectName =
                GetEffectName(effect.effectType, effect.effectValue);
            string lockIcon = isUnlocked ? "✅" : "🔒";
            string lvLabel  = $"[Lv{unlockLevel}]";

            text.text = $"{lockIcon} {lvLabel} {effectName}";

            if (isNew)
                text.color = new Color(0f, 0.8f, 0f);
            else if (isUnlocked)
                text.color = Color.white;
            else
                text.color = new Color(0.5f, 0.5f, 0.5f);
        }
    }

    // 効果の種類を日本語名に変換する
    string GetEffectName(SkillEffectType type, float value)
    {
        switch (type)
        {
            case SkillEffectType.DurationUp:
                return $"持続時間+{value:F1}秒";
            case SkillEffectType.DebuffDurationUp:
                return $"デバフ時間+{value:F1}秒";
            case SkillEffectType.AreaDurationUp:
                return $"エリア持続+{value:F1}秒";
            case SkillEffectType.ExtraProjectile:
                return $"発射回数+{(int)value}回";
            case SkillEffectType.SplashRadius:
                return $"範囲+{value:F1}";
            case SkillEffectType.ChainCount:
                return $"連鎖回数+{(int)value}回";
            case SkillEffectType.SlowOnHit:
                return $"命中時スロウ（{value*100:F0}%速度低下）";
            case SkillEffectType.DefDownOnHit:
                return $"命中時防御ダウン（{value*100:F0}%）";
            case SkillEffectType.HealBonus:
                return $"回復量+{value:F0}";
            case SkillEffectType.MPCostDown:
                return $"MP消費-{value*100:F0}%";
            case SkillEffectType.CooldownDown:
                return $"CT-{value*100:F0}%";
            case SkillEffectType.DoubleCast:
                return $"2回発動確率{value*100:F0}%";
            case SkillEffectType.Piercing:
                return "貫通付与";
            default:
                return $"効果+{value:F0}";
        }
    }

    // タブ切り替え
    void SwitchTab(bool isCurrent)
    {
        showingCurrentLv = isCurrent;
        RefreshUI();
    }

    // 強化ボタン
    void OnUpgradeButton()
    {
        if (currentItem == null) return;

        bool success = InventoryManager.Instance
            .UpgradeSkill(currentItem.uniqueId);

        if (success)
        {
            RefreshUI();
            if (parentUI != null)
                parentUI.RefreshListFromDetail();
        }
    }

    // 戻るボタン
    void OnBackButton()
    {
        gameObject.SetActive(false);
        if (parentUI != null)
            parentUI.ShowListPanel();
    }
}