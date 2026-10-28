using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class AccessoryDetailPanelUI : MonoBehaviour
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
    public TextMeshProUGUI attackBonusText;
    public TextMeshProUGUI defenseBonusText;
    public TextMeshProUGUI hpBonusText;

    [Header("=== 特殊効果リスト ===")]
    public Transform effectListContent;  // ScrollViewのContent
    public GameObject effectEntryPrefab; // 1行分のPrefab

    [Header("=== ボタン ===")]
    public Button upgradeButton;
    public TextMeshProUGUI upgradeButtonText;
    public Button backButton;
    public Button favoriteButton;
    public Button lockButton;

    [Header("=== 強化費用表示 ===")]
    public TextMeshProUGUI upgradeCostText;

    // 内部変数
    private AccessoryInventoryItem currentItem;
    private UpgradePanelUI parentUI;
    private bool showingCurrentLv = true; // true=現在Lv, false=次Lv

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
        if (favoriteButton != null)
            favoriteButton.onClick.AddListener(OnFavoriteButton);
        if (lockButton != null)
            lockButton.onClick.AddListener(OnLockButton);
    }

    // 詳細画面を開く
    public void OpenDetail(
        AccessoryInventoryItem item, UpgradePanelUI parent)
    {
        currentItem = item;
        parentUI = parent;
        showingCurrentLv = true;

        gameObject.SetActive(true);
        RefreshUI();
    }

    // UI全体を更新する
    void RefreshUI()
    {
        if (currentItem == null) return;

        AccessoryData data = currentItem.accessoryData;
        int lv = showingCurrentLv
            ? currentItem.level
            : Mathf.Min(currentItem.level + 1, 5);

        // 基本情報
        if (nameText != null)
            nameText.text = data.accessoryName;

        if (levelText != null)
            levelText.text = $"Lv {currentItem.level}";

        if (iconImage != null && data.iconSprite != null)
            iconImage.sprite = data.iconSprite;

        if (rarityFrame != null)
            rarityFrame.color = data.GetRarityColor();

        // タブの色（選択中は白、非選択はグレー）
        UpdateTabColors();

        // ステータス表示
        AccessoryLevelData lvData = data.GetLevelData(lv);
        if (lvData != null)
        {
            // 現在Lvと次Lvの差分を計算して色を変える
            AccessoryLevelData currentLvData =
                data.GetLevelData(currentItem.level);

            SetStatText(attackBonusText,
                $"攻撃力ボーナス：+{lvData.attackBonus:F0}",
                !showingCurrentLv &&
                lvData.attackBonus > currentLvData.attackBonus);

            SetStatText(defenseBonusText,
                $"防御力ボーナス：+{lvData.defenseBonus:F0}",
                !showingCurrentLv &&
                lvData.defenseBonus > currentLvData.defenseBonus);

            SetStatText(hpBonusText,
                $"HPボーナス：+{lvData.hpBonus:F0}",
                !showingCurrentLv &&
                lvData.hpBonus > currentLvData.hpBonus);
        }

        // 特殊効果リストを更新
        RefreshEffectList(lv);

        // 強化ボタンの表示
        UpdateUpgradeButton();
    }

    // テキストをセット（improved=trueで緑色）
    void SetStatText(
        TextMeshProUGUI text, string content, bool improved)
    {
        if (text == null) return;
        text.text = content;
        text.color = improved
            ? new Color(0f, 0.8f, 0f)  // 緑
            : Color.white;
    }

    // 特殊効果リストを更新する
    void RefreshEffectList(int displayLv)
    {
        if (effectListContent == null) return;

        // 既存の行を全削除
        foreach (Transform child in effectListContent)
            Destroy(child.gameObject);

        if (currentItem == null) return;

        // Lv1〜5の全効果を表示
        // 現在Lv以下は「解放済み」、それ以上は「未解放」
        for (int lv = 1; lv <= 5; lv++)
        {
            AccessoryLevelData lvData =
                currentItem.accessoryData.GetLevelData(lv);
            if (lvData == null) continue;
            if (lvData.unlockedEffects == null) continue;

            foreach (AccessoryUniqueEffect effect
                in lvData.unlockedEffects)
            {
                SpawnEffectEntry(effect, lv,
                    lv <= currentItem.level, // 解放済みか
                    lv == displayLv &&       // 今表示中のLvで新解放か
                    !showingCurrentLv);
            }
        }
    }

    // 特殊効果の1行を生成する
    void SpawnEffectEntry(
        AccessoryUniqueEffect effect,
        int unlockLevel,
        bool isUnlocked,
        bool isNew)
    {
        if (effectEntryPrefab == null) return;

        GameObject entry = Instantiate(
            effectEntryPrefab, effectListContent);

        // テキストを設定
        TextMeshProUGUI text =
            entry.GetComponentInChildren<TextMeshProUGUI>();

        if (text != null)
        {
            string effectName =
                GetEffectName(effect.effectType, effect.effectValue);
            string lockIcon = isUnlocked ? "✅" : "🔒";
            string lvLabel = $"[Lv{unlockLevel}]";

            text.text = $"{lockIcon} {lvLabel} {effectName}";

            // 色分け
            if (isNew)
                text.color = new Color(0f, 0.8f, 0f); // 緑（新解放）
            else if (isUnlocked)
                text.color = Color.white;              // 白（解放済み）
            else
                text.color = new Color(0.5f, 0.5f, 0.5f); // グレー（未解放）
        }
    }

    // 効果の種類を日本語名に変換する
    string GetEffectName(
        AccessoryEffectType type, float value)
    {
        switch (type)
        {
            case AccessoryEffectType.AttackUp:
                return $"攻撃力+{value:F0}";
            case AccessoryEffectType.DefenseUp:
                return $"防御力+{value:F0}";
            case AccessoryEffectType.HPUp:
                return $"最大HP+{value:F0}";
            case AccessoryEffectType.MaxMPUp:
                return $"最大MP+{value:F0}";
            case AccessoryEffectType.MPRecoveryUp:
                return $"MP回復速度+{value:F1}/秒";
            case AccessoryEffectType.AttackSpeedUp:
                return $"攻撃速度+{value * 100:F0}%";
            case AccessoryEffectType.CriticalRateUp:
                return $"クリティカル率+{value * 100:F0}%";
            case AccessoryEffectType.CriticalDamageUp:
                return $"クリティカル倍率+{value:F1}倍";
            case AccessoryEffectType.CooldownDown:
                return $"スキルCT-{value * 100:F0}%";
            case AccessoryEffectType.MPCostDown:
                return $"スキルMP消費-{value * 100:F0}%";
            case AccessoryEffectType.GoldUp:
                return $"ゴールド獲得+{value * 100:F0}%";
            case AccessoryEffectType.DamageNullifyChance:
                return $"ダメージ無効{value * 100:F0}%";
            case AccessoryEffectType.WeaponSlowChance:
                return $"スロウ付与{value * 100:F0}%";
            case AccessoryEffectType.WeaponDefDownChance:
                return $"防御ダウン付与{value * 100:F0}%";
            case AccessoryEffectType.LifestealRate:
                return $"吸血{value * 100:F0}%";
            case AccessoryEffectType.HPRegenPerWave:
                return $"Wave開始時HP+{value:F0}回復";
            case AccessoryEffectType.ExplosionOnHit:
                return $"攻撃時爆発{value * 100:F0}%";
            case AccessoryEffectType.FlameTrail:
                return "弾の通った所に炎";
            case AccessoryEffectType.RangedAttackSpeedUp:
                return $"遠距離の攻撃速度+{value * 100:F0}%";
            default:
                return $"効果値+{value:F0}";
        }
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
        Synthesis.Plan plan = Synthesis.ForAccessory(currentItem);
        if (plan.isMax)
        {
            upgradeButtonText.text = plan.capped ? "上限" : "MAX";
            upgradeButton.interactable = false;
            if (upgradeCostText != null) upgradeCostText.text = plan.capped ? plan.CopiesLine : "";   // ★ 2026-10-28
            return;
        }
        upgradeButtonText.text = "合成";
        upgradeButton.interactable = true;   // 材料を選ぶ画面で、足りるか確かめる
        if (upgradeCostText != null)
        {
            upgradeCostText.text = plan.CopiesLine + "\n" + $"ゴールド {plan.gold}" + (plan.enoughGold ? "" : "（足りません）");
            upgradeCostText.enableAutoSizing = true;
            upgradeCostText.fontSizeMin = 14f;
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
        // ★ 2026-10-28：強化タブの作業台に、このアクセサリを置いた状態で移る
        UpgradePanelUI.OpenOnBench(currentItem);
    }

    void OnBackButton()
    {
        gameObject.SetActive(false);
        if (parentUI != null)
            parentUI.ShowListPanel();
    }

    // お気に入りボタン
    void OnFavoriteButton()
    {
        if (currentItem == null) return;
        InventoryManager.Instance
            .ToggleAccessoryFavorite(currentItem.uniqueId);
        RefreshUI();
    }

    // ロックボタン
    void OnLockButton()
    {
        if (currentItem == null) return;
        InventoryManager.Instance
            .ToggleAccessoryLock(currentItem.uniqueId);
        RefreshUI();
    }
}