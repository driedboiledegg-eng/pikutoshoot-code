using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 死神ショップ（2026-11-04。売買タブの下の一段から）
//   死神コインで、ずっと続く強化を買う。項目は4つの段に分ける：
//     戦う力（基礎の攻撃・HP・MP）／装備の枠（武器・スキルコスト・アクセサリ）／強化の上限（Lvの上限）／店（枠・予約・倍率・品ぞろえ）
//   行＝名前・説明・値段・買った回数（●●○）。押す → 確認 → 買う
//   「今の章ではここまで」は薄い行に「n章で開く」
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ReaperSheet : MonoBehaviour
{
    public static ReaperSheet Current { get; private set; }
    HomeKit.Frame frame;
    RectTransform content;
    readonly System.Collections.Generic.Dictionary<DeathShopItemData, HomeRow> rowsByItem = new System.Collections.Generic.Dictionary<DeathShopItemData, HomeRow>();
    public Button CloseButton => frame != null ? frame.close : null;
    public RectTransform FindRow(DeathShopItemData item) => item != null && rowsByItem.TryGetValue(item, out HomeRow r) && r != null ? (RectTransform)r.transform : null;
    void OnDestroy() { if (Current == this) Current = null; }

    public static void Open()
    {
        if (HomeShell.Instance == null) return;
        if (!FeatureUnlock.IsOpen(FeatureUnlock.Feature.DeathShop)) { HomeKit.Toast(FeatureUnlock.LockedMessage(FeatureUnlock.Feature.DeathShop)); return; }
        HomeKit.Frame f = HomeKit.Sheet(HomeShell.Instance.ModalLayer, "死神ショップ", 0.96f, null, false, "ReaperSheet");
        ReaperSheet s = f.root.gameObject.AddComponent<ReaperSheet>();
        Current = s;
        s.frame = f;
        ScrollRect scroll = HomeKit.Scroll(f.body, out s.content, 6f, 4);
        HomeKit.Fill((RectTransform)scroll.transform);
        s.Refresh();
    }

    static string GroupOf(DeathShopItemData.EffectType t)
    {
        switch (t)
        {
            case DeathShopItemData.EffectType.BaseAttackUp: case DeathShopItemData.EffectType.BaseHpUp: case DeathShopItemData.EffectType.BaseMpUp:
                return "戦う力";
            case DeathShopItemData.EffectType.IncreaseWeaponEquipSlot: case DeathShopItemData.EffectType.IncreaseMaxSkillCost: case DeathShopItemData.EffectType.IncreaseAccessorySlot:
                return "装備の枠";
            case DeathShopItemData.EffectType.IncreaseWeaponLevelCap: case DeathShopItemData.EffectType.IncreaseSkillLevelCap: case DeathShopItemData.EffectType.IncreaseAccessoryLevelCap:
                return "強化の上限";
            default: return "店";
        }
    }

    static readonly string[] GroupOrder = { "戦う力", "装備の枠", "強化の上限", "店" };

    void Refresh()
    {
        HomeKit.Clear(content);
        rowsByItem.Clear();
        DeathShopManager shop = DeathShopManager.Instance;
        GameManager gm = GameManager.Instance;
        if (shop == null || gm == null) { HomeKit.Paragraph(content, "死神ショップが無い", 24f, HomeKit.Sub); return; }
        frame.sub.text = $"死神コイン {gm.deathCoins:N0}";
        HomeKit.Paragraph(content, "死神コインで、ずっと続く強化を買う。倒れた時にもコインは手に入る", 20f, HomeKit.Sub);

        Dictionary<string, List<DeathShopItemData>> groups = new Dictionary<string, List<DeathShopItemData>>();
        foreach (DeathShopItemData it in shop.shopItems)
        {
            if (it == null) continue;
            string g = GroupOf(it.effectType);
            if (!groups.TryGetValue(g, out List<DeathShopItemData> l)) { l = new List<DeathShopItemData>(); groups[g] = l; }
            l.Add(it);
        }
        foreach (string g in GroupOrder)
        {
            if (!groups.TryGetValue(g, out List<DeathShopItemData> list)) continue;
            HomeKit.Section(content, g, "", 44f);
            foreach (DeathShopItemData it in list) Row(it, shop, gm);
        }
    }

    void Row(DeathShopItemData it, DeathShopManager shop, GameManager gm)
    {
        int count = shop.GetPurchaseCount(it), maxNow = DeathShopManager.MaxCountNow(it);
        int maxAll = it.maxPurchaseCount > 0 ? it.maxPurchaseCount : 0;
        bool sold = shop.IsSoldOut(it), chapterLocked = shop.IsChapterLocked(it);
        int price = shop.GetCurrentPrice(it);
        bool afford = gm.deathCoins >= price;
        string state = sold ? "強化ずみ" : chapterLocked ? (shop.NextChapterFor(it) > 0 ? $"{shop.NextChapterFor(it)}章で開く" : "今はここまで") : afford ? "買える" : "足りない";
        Color stateColor = sold ? HomeKit.Gold : chapterLocked ? HomeKit.Sub : afford ? HomeKit.Good : HomeKit.Bad;
        HomeRow.Info i = new HomeRow.Info
        {
            item = it, icon = it.icon, rarity = 3, name = it.itemName,
            note = it.description,
            value = sold ? "—" : $"{price:N0}", valueLabel = sold ? "" : "死神コイン",
            diff = $"<color=#{HomeKit.Hex(stateColor)}>{state}</color>",
            mark = maxAll > 0 ? $"{count}/{maxAll}" : $"{count}回",
            dim = sold || chapterLocked,
            onTap = sold || chapterLocked ? (System.Action)null : () => Confirm(it, shop, price),
        };
        HomeRow row = HomeRow.Make(content, i);
        rowsByItem[it] = row;
        // 説明は名前の下に長く出す（印の代わり）
        TextMeshProUGUI note = row.transform.Find("Note").GetComponent<TextMeshProUGUI>();
        note.rectTransform.anchoredPosition = new Vector2(104f, -56f);
        note.rectTransform.sizeDelta = new Vector2(520f, 32f);
        if (it.icon == null)
        {
            Transform ic = row.transform.Find("IconHolder");
            TextMeshProUGUI t = HomeKit.Text(ic, "髑", 34f, HomeKit.Light, TextAlignmentOptions.Center, "Mark", true);
            HomeKit.Fill(t.rectTransform);
        }
    }

    void Confirm(DeathShopItemData it, DeathShopManager shop, int price)
    {
        HomeKit.Confirm(HomeShell.Instance.ModalLayer, it.itemName, $"{it.description}\n\n死神コイン {price:N0} を使う（所持 {GameManager.Instance.deathCoins:N0}）", "買う", () =>
        {
            if (shop.PurchaseItem(it))
            {
                HomeKit.Toast($"{it.itemName} を買った");
                if (SaveManager.Instance != null) SaveManager.Instance.Save();
                if (HomeShell.Instance != null) HomeShell.Instance.RefreshCurrency();
            }
            else HomeKit.Toast("買えなかった（コインが足りない・上限）");
            Refresh();
        });
    }
}
