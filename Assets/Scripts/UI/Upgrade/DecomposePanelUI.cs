using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DecomposePanelUI : MonoBehaviour
{
    [Header("=== 分解モード状態 ===")]
    public bool isDecomposeMode = false;

    [Header("=== 確認ダイアログ ===")]
    public GameObject confirmDialog;        // 確認ダイアログ本体
    public TextMeshProUGUI confirmItemText; // 「〇〇を分解しますか？」
    public TextMeshProUGUI confirmRewardText; // 「Gold+50 かけら+1」
    public Button confirmYesButton;         // はいボタン
    public Button confirmNoButton;          // いいえボタン

    [Header("=== 分解モードボタン ===")]
    public Image decomposeModeButtonImage;   // ボタンの背景
    public TextMeshProUGUI decomposeModeButtonText; // ボタンのテキスト
    public Color modeOnColor  = new Color(1f, 0.3f, 0.3f); // ON：赤
    public Color modeOffColor = new Color(0.3f, 0.3f, 1f); // OFF：青

    [Header("=== 結果メッセージ ===")]
    public GameObject messagePanel;
    public TextMeshProUGUI messageText;

    // 現在選択中のアイテム（確認ダイアログ用）
    private InventoryItem pendingItem = null;
    private UpgradePanelUI parentUI   = null;

    void Start()
    {
        if (confirmDialog != null)
            confirmDialog.SetActive(false);
        if (messagePanel != null)
            messagePanel.SetActive(false);

        UpdateButtonAppearance();
    }

    // 親UIをセットする
    public void SetParent(UpgradePanelUI parent)
    {
        parentUI = parent;
    }

    // ★ 2026-11-26 分解は「分解」の枚（EquipSheets）で切り替える。ON/OFF のボタンは使わない
    public void SetMode(bool on)
    {
        isDecomposeMode = on;
        if (confirmDialog != null) confirmDialog.SetActive(false);
        if (messagePanel != null) messagePanel.SetActive(false);
    }

    // 分解モードボタンが押された時
    public void OnDecomposeModeButton()
    {
        isDecomposeMode = !isDecomposeMode;
        UpdateButtonAppearance();
        // ★ 2026-10-25：分解は UpgradePanelUI が複数選んでまとめて行う（以前の1つずつの確認の画面は使わない）
        if (confirmDialog != null) confirmDialog.SetActive(false);
        if (messagePanel != null) messagePanel.SetActive(false);
        if (parentUI == null) parentUI = FindObjectOfType<UpgradePanelUI>();
        if (parentUI != null) parentUI.OnDecomposeModeChanged(isDecomposeMode);

        Debug.Log($"分解モード：{isDecomposeMode}");
    }

    // ボタンの見た目を更新
    void UpdateButtonAppearance()
    {
        if (decomposeModeButtonImage != null)
            decomposeModeButtonImage.color = isDecomposeMode
                ? modeOnColor : modeOffColor;

        if (decomposeModeButtonText != null)
            decomposeModeButtonText.text = isDecomposeMode
                ? "分解モード ON" : "分解モード OFF";
    }

    // カードがタップされた時（UpgradeItemUIから呼ばれる）
    public void OnItemTappedInDecomposeMode(InventoryItem item)
{
    Debug.Log($"分解タップ受信！item={item?.GetDisplayName()}"); // ← 追加
    
    if (!isDecomposeMode) return;
    if (item == null) return;

    if (item.isEquipped)
    {
        ShowMessage("装備中は分解できません！");
        return;
    }

    if (item.isFavorite)
    {
        ShowMessage("お気に入りは分解できません！");
        return;
    }

    // ロック中は分解できない
if (item.isLocked)
{
    ShowMessage("ロック中は分解できません！");
    return;
}

    Debug.Log("確認ダイアログを開きます"); // ← 追加
    pendingItem = item;
    OpenConfirmDialog(item);
}

    // 確認ダイアログを開く
    void OpenConfirmDialog(InventoryItem item)
{
    Debug.Log($"confirmDialog={confirmDialog}"); // ← 追加
    if (confirmDialog == null) return;

    if (confirmItemText != null)
        confirmItemText.text =
            $"「{item.GetDisplayName()}」を\n分解しますか？";

    int gold   = GetDecomposeGold(item.level);
    int shards = GetDecomposeShards(item.level);
    if (confirmRewardText != null)
        confirmRewardText.text =
            $"Gold +{gold}　かけら +{shards}";

    Debug.Log("SetActive(true)を呼びます"); // ← 追加
    confirmDialog.SetActive(true);
}

    // 「はい」ボタン
// 「はい」ボタン
public void OnConfirmYes()
{
    if (pendingItem == null) return;
    if (InventoryManager.Instance == null) return;

    var (gold, shards) = InventoryManager.Instance
        .DecomposeWeapon(pendingItem.uniqueId);

    confirmDialog.SetActive(false);
    pendingItem = null;

    ShowMessage($"分解完了！ Gold+{gold} かけら+{shards}");

    // 強化リストを更新
    if (parentUI != null)
        parentUI.RefreshListFromDetail();

    // ★ 非表示の物も作り直す（2026-10-29：閉じている時のエラーを直した QuickEquipUI.RefreshAll を使う）
    QuickEquipUI.RefreshAll();
}

    // 「いいえ」ボタン
    public void OnConfirmNo()
    {
        pendingItem = null;
        if (confirmDialog != null)
            confirmDialog.SetActive(false);
    }

    // メッセージ表示
    void ShowMessage(string msg)
    {
        if (messagePanel == null) return;
        messageText.text = msg;
        messagePanel.SetActive(true);
        Invoke(nameof(HideMessage), 2f);
    }

    void HideMessage()
    {
        if (messagePanel != null)
            messagePanel.SetActive(false);
    }

    // 報酬計算（表示用）
    int GetDecomposeGold(int level)
    {
        switch (level)
        {
            case 1: return 50;
            case 2: return 120;
            case 3: return 250;
            case 4: return 450;
            case 5: return 700;
            default: return 50;
        }
    }

    int GetDecomposeShards(int level)
    {
        switch (level)
        {
            case 1: return 1;
            case 2: return 3;
            case 3: return 6;
            case 4: return 10;
            case 5: return 15;
            default: return 1;
        }
    }
}