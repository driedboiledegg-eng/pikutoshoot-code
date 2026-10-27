using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ショップの商品カード1枚に付けるスクリプト
//
// 見た目は ShopCardView（共通部品）が作る。
// ここは「どの商品を表示するか」を受け取って渡すだけ。
//
// 以前はPrefab側の部品を1つ1つ差し替えていたため、
// 買えるのか・足りないのか・売り切れなのかが分からなかった。
public class ShopItemCardUI : MonoBehaviour
{
    [Header("=== 旧Prefab用のスロット（今は使わない）===")]
    [Tooltip("見た目は ShopCardView がコードで作るので、\n" +
             "ここが未設定でも問題ない")]
    public Image backgroundImage;
    public Image iconImage;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI priceText;
    public GameObject soldOutObject;
    public Button purchaseButton;
    public Button reserveButton;
    public GameObject reserveMarkObject;

    [Header("=== 状態ごとの色設定（今は使わない）===")]
    public Color normalColor = Color.white;
    public Color reservedColor = new Color(1f, 0.85f, 0.4f);
    public Color soldOutColor = new Color(0.5f, 0.5f, 0.5f);

    private ShopItemEntry entry;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // カードに商品情報をセットする（ShopPanelUI から呼ばれる）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public void Setup(ShopItemEntry itemEntry)
    {
        entry = itemEntry;
        if (entry == null) return;

        ShopCardView.Attach(gameObject).Set(ShopPanelUI.BuildInfo(entry));
    }

    // 外から押したい時のための入口（Prefabのボタンから呼ばれていた分）
    public void OnPurchaseTapped()
    {
        if (ShopManager.Instance == null || entry == null) return;
        ShopManager.Instance.PurchaseItem(entry);
    }

    public void OnReserveTapped()
    {
        if (ShopManager.Instance == null || entry == null) return;
        ShopManager.Instance.ToggleReserve(entry);
    }
}
