using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 売買タブ（ショップ。2026-11-04）
//   見出し：予約 n/m。中身：武器／スキル／アクセサリの段（枠の数つき）。行＝商品（絵・名前・印・値段・予約／売切）
//   まだ開いていない枠は、薄い行「枠を開ける（死神ショップ）」
//   行を押す → 商品の紙（買う／予約する。長押しは要らない）
//   下の一段：死神ショップ／更新（n G）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class MarketView : HomeScreen
{
    HomeKit.Frame frame;
    RectTransform listContent;
    Button reaperButton, refreshButton;

    protected override void Build()
    {
        frame = HomeKit.MakeFrame(Root, "売買", null, true, "Market");
        RectTransform listArea = HomeKit.Rect(frame.body, "ListArea");
        HomeKit.Fill(listArea);
        Image back = HomeKit.Box(listArea, HomeKit.Paper2, "Back");
        HomeKit.Fill(back.rectTransform);
        ScrollRect scroll = HomeKit.Scroll(listArea, out listContent, 6f, 8);
        HomeKit.Fill((RectTransform)scroll.transform);
        reaperButton = HomeKit.FooterButton(frame.footer, "死神ショップ", false, () => ReaperSheet.Open());
        reaperButton.name = "DeathShopButton";
        refreshButton = HomeKit.FooterButton(frame.footer, "更新", true, OnRefresh);
    }

    protected override void OnShow()
    {
        if (ShopManager.Instance != null) { ShopManager.Instance.OnShopUpdated -= Refresh; ShopManager.Instance.OnShopUpdated += Refresh; }
        if (DeathShopManager.Instance != null) { DeathShopManager.Instance.OnShopUpdated -= Refresh; DeathShopManager.Instance.OnShopUpdated += Refresh; }
        Refresh();
    }

    protected override void OnHide()
    {
        if (ShopManager.Instance != null) ShopManager.Instance.OnShopUpdated -= Refresh;
        if (DeathShopManager.Instance != null) DeathShopManager.Instance.OnShopUpdated -= Refresh;
    }

    void OnRefresh()
    {
        ShopManager shop = ShopManager.Instance;
        if (shop == null) return;
        HomeKit.Confirm(ModalLayer, "品ぞろえを更新する？", $"{shop.refreshCost:N0} G を使う。予約した物は残る", "更新する", () =>
        {
            if (!shop.ManualRefresh()) HomeKit.Toast("ゴールドが足りない");
            else Refresh();
        });
    }

    public void Refresh()
    {
        if (frame == null || !gameObject.activeInHierarchy) return;
        ShopManager shop = ShopManager.Instance;
        HomeKit.Clear(listContent);
        if (shop == null) { HomeKit.Paragraph(listContent, "ショップが無い", 24f, HomeKit.Sub); return; }
        frame.sub.text = $"予約 {shop.GetReservedCount()}/{shop.unlockedReserveSlots}　ステージをクリアすると品ぞろえが変わる";
        Section("武器", shop.WeaponStock, shop.unlockedWeaponSlots, shop.maxWeaponSlots);
        Section("スキル", shop.SkillStock, shop.unlockedSkillSlots, shop.maxSkillSlots);
        Section("アクセサリ", shop.AccessoryStock, shop.unlockedAccessorySlots, shop.maxAccessorySlots);
        HomeKit.SetLabel(refreshButton, $"更新  {shop.refreshCost:N0} G");
        refreshButton.interactable = GameManager.Instance != null && GameManager.Instance.gold >= shop.refreshCost;
        reaperButton.gameObject.SetActive(FeatureUnlock.IsOpen(FeatureUnlock.Feature.DeathShop));
    }

    void Section(string title, List<ShopItemEntry> stock, int unlocked, int max)
    {
        HomeKit.Section(listContent, title, $"枠 {unlocked}/{max}", 44f);
        int shown = 0;
        if (stock != null)
            foreach (ShopItemEntry e in stock)
            {
                if (e == null) continue;
                ShopItemEntry entry = e;
                int held = Held(e.PayWith);
                string cur = e.PayWith == ShopItemEntry.Currency.Gold ? "G" : e.PayWith == ShopItemEntry.Currency.Shard ? "かけら" : "死神コイン";
                bool afford = held >= e.price;
                HomeRow.Info i = new HomeRow.Info
                {
                    item = e, icon = e.GetIcon(), rarity = Rarity(e), name = e.GetItemName(), badges = Badges(e),
                    value = e.isSoldOut ? "売切" : $"{e.price:N0}", valueLabel = e.isSoldOut ? "" : cur,
                    mark = e.isReserved ? "予約" : "", note = Owned(e) ? "所持" : "",
                    dim = e.isSoldOut,
                    diff = e.isSoldOut ? "" : $"<color=#{HomeKit.Hex(afford ? HomeKit.Good : HomeKit.Bad)}>{(afford ? "買える" : "足りない")}</color>",
                    onTap = e.isSoldOut ? (System.Action)null : () => OpenGoods(entry),
                };
                HomeRow.Make(listContent, i);
                shown++;
            }
        for (; shown < unlocked; shown++) HomeRow.Make(listContent, new HomeRow.Info { name = "品切れ", dim = true, unknown = true });
        for (; shown < max; shown++) HomeRow.Make(listContent, new HomeRow.Info { name = "枠を開ける（死神ショップ）", dim = true, unknown = true, onTap = FeatureUnlock.IsOpen(FeatureUnlock.Feature.DeathShop) ? (System.Action)(() => ReaperSheet.Open()) : null });
    }

    static int Held(ShopItemEntry.Currency c)
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return 0;
        return c == ShopItemEntry.Currency.Gold ? gm.gold : c == ShopItemEntry.Currency.Shard ? gm.skillPoints : gm.deathCoins;
    }

    static int Rarity(ShopItemEntry e) => e.weaponData != null ? (int)e.weaponData.rarity : e.skillData != null ? e.skillData.rarity : e.accessoryData != null ? e.accessoryData.rarity : 0;
    static HomeKinds.Badge[] Badges(ShopItemEntry e) => e.weaponData != null ? HomeKinds.Weapon(e.weaponData) : e.skillData != null ? HomeKinds.Skill(e.skillData) : e.accessoryData != null ? HomeKinds.Accessory(e.accessoryData, 1) : null;
    static bool Owned(ShopItemEntry e) => e.weaponData != null ? ItemTips.IsOwned(e.weaponData) : e.skillData != null ? ItemTips.IsOwned(e.skillData) : e.accessoryData != null && ItemTips.IsOwned(e.accessoryData);
    static object Wrap(ShopItemEntry e) => e.weaponData != null ? new InventoryItem(e.weaponData, 1) : e.skillData != null ? (object)new SkillInventoryItem(e.skillData) : e.accessoryData != null ? new AccessoryInventoryItem(e.accessoryData) : null;

    // 商品の紙：中身を見て、買う／予約する
    void OpenGoods(ShopItemEntry e)
    {
        ShopManager shop = ShopManager.Instance;
        HomeKit.Frame f = HomeKit.Sheet(ModalLayer, e.GetItemName(), 0.6f, null, true, "GoodsSheet");
        f.sub.text = HomeKit.RarityLabel(Rarity(e));
        RectTransform list = HomeKit.VList(f.body, 6f, 0, "Lines");
        HomeKit.Fill(list);
        RectTransform head = HomeKit.Rect(list, "Head");
        HomeKit.Size(head, -1f, 100f);
        RectTransform icon = HomeKit.IconFrame(head, e.GetIcon(), Rarity(e), 96f);
        HomeKit.TL(icon, 0f, 0f, 96f, 96f);
        RectTransform badges = HomeKit.Badges(head, Badges(e), 28f);
        HomeKit.TL(badges, 110f, 4f, 300f, 28f);
        string desc = e.weaponData != null ? e.weaponData.description : e.skillData != null ? e.skillData.description : e.accessoryData != null ? e.accessoryData.description : "";
        TextMeshProUGUI d = HomeKit.Text(head, desc, 20f, HomeKit.Ink, TextAlignmentOptions.TopLeft, "Desc", false, true);
        HomeKit.TL(d.rectTransform, 110f, 40f, 800f, 60f);
        string cur = e.PayWith == ShopItemEntry.Currency.Gold ? "G" : e.PayWith == ShopItemEntry.Currency.Shard ? "かけら" : "死神コイン";
        int held = Held(e.PayWith);
        HomeKit.KV(list, "値段", $"{e.price:N0} {cur}", held >= e.price ? HomeKit.Ink : HomeKit.Bad);
        HomeKit.KV(list, "所持", $"{held:N0} {cur}");
        HomeKit.KV(list, "予約", e.isReserved ? "している（次の更新でも残る）" : $"枠 {shop.GetReservedCount()}/{shop.unlockedReserveSlots}");
        if (Owned(e)) HomeKit.KV(list, "持ち物", "同じ物を持っている（重ねて限界突破の材料に）");
        Button detail = HomeKit.Button(list, "くわしく", HomeKit.Btn.Normal, () => { object w = Wrap(e); if (w != null) ItemSheet.Open(w, true); }, 24f);
        HomeKit.Size(detail, -1f, 56f);

        HomeKit.FooterButton(f.footer, e.isReserved ? "予約をやめる" : "予約する", false, () =>
        {
            if (!shop.ToggleReserve(e)) HomeKit.Toast("予約の枠がいっぱい");
            HomeKit.CloseSheet(f); Refresh();
        });
        Button buy = HomeKit.FooterButton(f.footer, "買う", true, () =>
        {
            if (shop.PurchaseItem(e)) { HomeKit.Toast($"{e.GetItemName()} を買った"); if (SaveManager.Instance != null) SaveManager.Instance.Save(); }
            else HomeKit.Toast($"{cur}が足りない");
            HomeKit.CloseSheet(f); Refresh();
        });
        buy.interactable = held >= e.price;
    }
}
