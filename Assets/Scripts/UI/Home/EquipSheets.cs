using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 装備の画面の 3 枚（2026-11-26。docs/SCREEN_PLAN.md §5・§10・§16）
//   装備（BuildScreen）／鍛える・分解（UpgradePanelUI）の 1 段目を同じ形で作る：戻る ＋ 枚の切り替え
//   枚を替えても、種類（武器・スキル・アクセサリ）はそのまま（Kind を 3 枚で共有する）
//   印：「装備」＝枠を上げられる、「鍛える」＝上げられる数
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class EquipSheets
{
    public const float RowH = 84f;
    public static int Kind;            // 0 武器 1 スキル 2 アクセサリ
    static bool wantDecompose;         // 次に強化の画面を開いた時、分解の枚にする

    static readonly string[] Names = { "装備", "鍛える", "分解" };

    // 強化の画面が開く時に 1 回だけ読む（ほかの入口から来た時は「鍛える」）
    public static bool TakeDecompose() { bool d = wantDecompose; wantDecompose = false; return d; }

    public static bool AnySlotUp =>
        SlotLevels.AnyCanLevelUp(SlotLevels.Kind.Weapon) || SlotLevels.AnyCanLevelUp(SlotLevels.Kind.Skill) || SlotLevels.AnyCanLevelUp(SlotLevels.Kind.Accessory);

    // ★ 2026-12-08 枚を替える時に、選んでいた物を持っていく（装備で選んだ物 → 鍛えるの作業台、作業台の物 → 装備で選んだ状態）
    static object carry;
    public static object TakeCarry() { object c = carry; carry = null; return c; }

    // ★ 2026-12-15 強化した直後の「装備する」：その物の種類の装備の画面を開き、その物を選んでおく（入れ替える相手を押すだけ）
    public static void GoEquip(object item)
    {
        HomeSceneManager h = HomeSceneManager.Instance;
        if (h == null || item == null) return;
        Kind = item is SkillInventoryItem ? 1 : item is AccessoryInventoryItem ? 2 : 0;
        h.SwitchTab(HomeTab.Expedition);
        EquipmentPanelUI equip = Object.FindObjectOfType<EquipmentPanelUI>(true);
        if (equip != null) equip.OpenPanel();
        if (BuildScreen.Current != null) BuildScreen.Current.Pick(item);
    }

    public static void Go(int sheet)
    {
        HomeSceneManager h = HomeSceneManager.Instance;
        if (h == null) return;
        carry = null;
        if (sheet == 1 && BuildScreen.Current != null) carry = BuildScreen.Current.Selected;
        if (sheet == 0)
        {
            UpgradePanelUI up = Object.FindObjectOfType<UpgradePanelUI>();
            object from = up != null && up.upgradePanel != null && up.upgradePanel.activeInHierarchy && up.Bench != null && up.Bench.HasTarget ? up.Bench.Target : null;
            h.SwitchTab(HomeTab.Expedition);
            EquipmentPanelUI equip = Object.FindObjectOfType<EquipmentPanelUI>(true);
            if (equip != null) equip.OpenPanel();
            if (from != null && BuildScreen.Current != null) BuildScreen.Current.Pick(from);
            return;
        }
        wantDecompose = sheet == 2 && FeatureUnlock.IsOpen(FeatureUnlock.Feature.Strengthen);
        h.SwitchTab(HomeTab.Strengthen);   // まだ開いていなければ、いつ開くかを伝える
    }

    // 1 段目：戻る ＋ 装備／鍛える／分解。segs[1] は案内（チュートリアル）が指す
    public static void BuildRow(RectTransform parent, int on, UnityEngine.Events.UnityAction onBack, out Button back, out Button[] segs)
    {
        HomeKit.Clear(parent);
        back = HomeKit.Button(parent, "戻る", HomeKit.Btn.Normal, onBack, 30f, "BackButton");
        RectTransform br = (RectTransform)back.transform;
        br.anchorMin = new Vector2(0f, 0f); br.anchorMax = new Vector2(0f, 1f); br.pivot = new Vector2(0f, 0.5f);
        br.offsetMin = Vector2.zero; br.offsetMax = new Vector2(150f, 0f);

        RectTransform area = HomeKit.Rect(parent, "Sheets");
        HomeKit.Fill(area, 162f, 0f, 0f, 0f);
        segs = HomeKit.Segments(area, Names, on, i => { if (i != on) Go(i); }, RowH, 32f);
        HomeKit.Fill((RectTransform)segs[0].transform.parent);

        bool open = FeatureUnlock.IsOpen(FeatureUnlock.Feature.Strengthen);
        if (!open)
            for (int i = 1; i < segs.Length; i++) { CanvasGroup g = segs[i].gameObject.AddComponent<CanvasGroup>(); g.alpha = 0.45f; }
        if (AnySlotUp) Mark(segs[0].transform, null);
        if (open)
        {
            int n = BulkUpgrade.Plan(true, -1).Count;
            if (n > 0) Mark(segs[1].transform, n.ToString());
        }
        Protect(parent);
    }

    // 右上の赤い印（text が空なら丸だけ）
    public static GameObject Mark(Transform button, string text)
    {
        Image dot = HomeKit.Dot(button, HomeKit.Primary, 34f, "Mark");
        LayoutElement le = dot.GetComponent<LayoutElement>();
        if (le != null) le.ignoreLayout = true;
        RectTransform rt = dot.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(string.IsNullOrEmpty(text) ? 26f : 38f, string.IsNullOrEmpty(text) ? 26f : 38f);
        rt.anchoredPosition = new Vector2(-16f, -12f);
        if (!string.IsNullOrEmpty(text))
        {
            TextMeshProUGUI t = HomeKit.Text(dot.transform, text, 22f, HomeKit.Light, TextAlignmentOptions.Center, "T", true);
            HomeKit.Fill(t.rectTransform);
        }
        return dot.gameObject;
    }

    // 古い紙の塗り直し（PaperSkin）に触らせない
    public static void Protect(Transform root)
    {
        foreach (Image img in root.GetComponentsInChildren<Image>(true))
            if (img.GetComponent<PaperSkinned>() == null) img.gameObject.AddComponent<PaperSkinned>();
    }
}
