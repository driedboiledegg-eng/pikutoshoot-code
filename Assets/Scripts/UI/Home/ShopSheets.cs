using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 店の画面の 2 枚（2026-11-26。docs/SCREEN_PLAN.md §6・§17）
//   ショップ（ShopPanelUI）／亡者の市（DeathShopPanelUI）の 1 段目を同じ形で作る：戻る ＋ 枚の切り替え
//   「入荷」の印：ステージをクリアして品が替わったら立て、ショップを開いたら消す（ホームの店のボタンに出す）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class ShopSheets
{
    static readonly string[] Names = { "ショップ", "亡者の市" };
    const string ArrivalKey = "shop_arrival";

    public static bool Arrival => PlayerPrefs.GetInt(ArrivalKey, 0) == 1;
    public static void SetArrival(bool on)
    {
        if (Arrival == on) return;
        PlayerPrefs.SetInt(ArrivalKey, on ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static bool MarketOpen => FeatureUnlock.IsOpen(FeatureUnlock.Feature.DeathShop);

    static DeathShopPanelUI Market => Object.FindObjectOfType<DeathShopPanelUI>(true);

    // 0 ショップ　1 亡者の市（まだ開いていなければ、いつ開くかを伝える）
    public static void Go(int sheet)
    {
        DeathShopPanelUI market = Market;
        if (sheet == 0)
        {
            if (market != null) market.ClosePanel();
            return;
        }
        if (!MarketOpen)
        {
            StoryUI.Ensure();
            StoryUI.Whisper(FeatureUnlock.LockedMessage(FeatureUnlock.Feature.DeathShop));
            return;
        }
        if (market != null) market.OpenPanel();
    }

    public static void Back()
    {
        if (HomeSceneManager.Instance != null) HomeSceneManager.Instance.SwitchTab(HomeTab.Expedition);   // 亡者の市も一緒に閉じる
    }

    // 1 段目：戻る ＋ ショップ／亡者の市
    public static void BuildRow(RectTransform parent, int on, out Button back, out Button[] segs)
    {
        HomeKit.Clear(parent);
        back = HomeKit.Button(parent, "戻る", HomeKit.Btn.Normal, Back, 30f, "BackButton");
        RectTransform br = (RectTransform)back.transform;
        br.anchorMin = new Vector2(0f, 0f); br.anchorMax = new Vector2(0f, 1f); br.pivot = new Vector2(0f, 0.5f);
        br.offsetMin = Vector2.zero; br.offsetMax = new Vector2(150f, 0f);

        RectTransform area = HomeKit.Rect(parent, "Sheets");
        HomeKit.Fill(area, 162f, 0f, 0f, 0f);
        segs = HomeKit.Segments(area, Names, on, i => { if (i != on) Go(i); }, EquipSheets.RowH, 32f);
        HomeKit.Fill((RectTransform)segs[0].transform.parent);

        if (!MarketOpen) { CanvasGroup g = segs[1].gameObject.AddComponent<CanvasGroup>(); g.alpha = 0.45f; }
        EquipSheets.Protect(parent);
    }
}
