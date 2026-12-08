using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 装備の変更：右上の枠に、今装備している物を並べる（2026-11-01）
//   見た目はクイック装備と同じ小さな札。押すと外す（付けるのは下の一覧から）。長押しで詳細
//   武器・アクセサリは空いている枠も「空き」で見せる。スキルはコストの合計を見出しに出す
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class EquippedListUI : MonoBehaviour
{
    const float HeaderH = 52f;
    const int Columns = 3;

    EquipmentPanelUI owner;
    RectTransform content;
    GridLayoutGroup grid;
    TextMeshProUGUI title;
    readonly List<GameObject> cards = new List<GameObject>();

    public static EquippedListUI Attach(RectTransform area, EquipmentPanelUI owner,
        TextMeshProUGUI slotCountText, TextMeshProUGUI skillCostText)
    {
        if (area == null) return null;
        EquippedListUI ui = area.GetComponent<EquippedListUI>();
        if (ui == null)
        {
            ui = area.gameObject.AddComponent<EquippedListUI>();
            ui.Build(area, slotCountText, skillCostText);
        }
        ui.owner = owner;
        return ui;
    }

    void Build(RectTransform area, TextMeshProUGUI slotCountText, TextMeshProUGUI skillCostText)
    {
        UITheme.MakePanel(area.gameObject, UITheme.PanelSunken);

        // 見出し：左に「装備中」と数、右にスキルのコスト（元は画面の右上にあった文字を、この枠の中へ移す）
        title = UITheme.NewText(area, "装備中", 26f, UITheme.SubText, TextAlignmentOptions.MidlineLeft, "Title");
        UITheme.PlaceTopLeft(title.rectTransform, 16f, 6f, 120f, HeaderH - 8f);
        if (slotCountText != null)
        {
            slotCountText.transform.SetParent(area, false);
            Header(slotCountText.rectTransform, 0.24f, 0.62f, TextAlignmentOptions.MidlineLeft);
        }
        if (skillCostText != null)
        {
            skillCostText.transform.SetParent(area, false);
            Header(skillCostText.rectTransform, 0.55f, 1f, TextAlignmentOptions.MidlineRight);
        }

        // 札を並べるスクロール
        RectTransform view = UITheme.NewRect("EquippedScroll", area);
        view.anchorMin = Vector2.zero; view.anchorMax = Vector2.one;
        view.offsetMin = new Vector2(8f, 8f); view.offsetMax = new Vector2(-8f, -HeaderH);
        Image hit = view.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);
        view.gameObject.AddComponent<RectMask2D>();
        content = UITheme.NewRect("Content", view);
        content.anchorMin = new Vector2(0f, 1f); content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
        grid = content.gameObject.AddComponent<GridLayoutGroup>();
        grid.spacing = new Vector2(6f, 6f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = Columns;
        grid.childAlignment = TextAnchor.UpperCenter;
        ContentSizeFitter fit = content.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        ScrollRect sr = view.gameObject.AddComponent<ScrollRect>();
        sr.viewport = view; sr.content = content;
        sr.horizontal = false; sr.scrollSensitivity = 30f;
        sr.movementType = ScrollRect.MovementType.Clamped;
    }

    static void Header(RectTransform rt, float x0, float x1, TextAlignmentOptions align)
    {
        rt.anchorMin = new Vector2(x0, 1f); rt.anchorMax = new Vector2(x1, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(0f, -HeaderH + 2f); rt.offsetMax = new Vector2(-16f, -2f);
        TextMeshProUGUI t = rt.GetComponent<TextMeshProUGUI>();
        if (t != null)
        {
            t.alignment = align;
            t.fontSize = UITheme.Readable(26f);
            t.enableAutoSizing = true; t.fontSizeMin = 18f; t.fontSizeMax = UITheme.Readable(26f);
            t.textWrappingMode = TextWrappingModes.NoWrap;
        }
    }

    public void Refresh(EquipmentTab tab)
    {
        foreach (GameObject c in cards) if (c != null) Destroy(c);
        cards.Clear();
        if (InventoryManager.Instance == null || content == null) return;

        // 札の大きさ：枠の幅を3つに分ける（クイック装備の札はほぼ正方形）
        float w = ((RectTransform)content.parent).rect.width;
        if (w < 10f) w = 500f;
        float cell = Mathf.Floor((w - grid.spacing.x * (Columns - 1)) / Columns);
        grid.cellSize = new Vector2(cell, cell * 1.05f);

        QuickEquipUI quick = FindObjectOfType<QuickEquipUI>(true);
        int slots = 0;
        switch (tab)
        {
            case EquipmentTab.Weapon:
                foreach (InventoryItem item in InventoryManager.Instance.GetEquippedWeapons())
                    AddWeapon(item, quick);
                slots = GameManager.WeaponEquipSlots;
                break;
            case EquipmentTab.Skill:
                // ★ 2026-11-03 ステージのカードと同じ順（equipOrder）に並べる。札はドラッグで入れ替えられる
                List<SkillInventoryItem> eq = InventoryManager.Instance.SkillInventory.FindAll(i => i != null && i.isEquipped);
                eq.Sort((a, b) => a.equipOrder.CompareTo(b.equipOrder));
                foreach (SkillInventoryItem item in eq) AddSkill(item, quick, null);
                break;
            case EquipmentTab.Accessory:
                foreach (AccessoryInventoryItem item in InventoryManager.Instance.AccessoryInventory)
                    if (item != null && item.isEquipped) AddSkill(null, quick, item);
                slots = GameManager.Instance != null ? GameManager.Instance.maxAccessorySlots : 3;
                break;
        }
        for (int i = cards.Count; i < slots; i++) AddEmpty();
        if (cards.Count == 0) AddEmpty("なし");
    }

    // 武器：クイック装備の札（プレハブ）をそのまま使い、押した時の動きだけ「外す」に替える
    void AddWeapon(InventoryItem item, QuickEquipUI quick)
    {
        if (item == null) return;
        GameObject go;
        if (quick != null && quick.quickEquipItemPrefab != null)
        {
            go = Instantiate(quick.quickEquipItemPrefab, content);
            QuickEquipItemUI ui = go.GetComponent<QuickEquipItemUI>();
            if (ui != null) ui.Setup(item, null);
        }
        else go = Fallback(item.weaponData != null ? item.weaponData.weaponName : "?");
        LongPressDetail.Attach(go, item);
        OnTap(go, () => owner.OnEquipItem(item.uniqueId));
        cards.Add(go);
    }

    // スキル・アクセサリ：クイック装備と同じ札
    void AddSkill(SkillInventoryItem skill, QuickEquipUI quick, AccessoryInventoryItem acc)
    {
        GameObject go;
        if (quick != null && quick.skillEquipItemPrefab != null)
        {
            go = Instantiate(quick.skillEquipItemPrefab, content);
            SkillEquipItemUI ui = go.GetComponent<SkillEquipItemUI>();
            if (ui != null)
            {
                if (skill != null) ui.SetupSkillForQuickEquip(skill, quick);
                else ui.SetupAccessoryForQuickEquip(acc, quick);
            }
        }
        else go = Fallback(skill != null ? skill.skillData?.skillName : acc.accessoryData?.accessoryName);
        if (skill != null)
        {
            OnTap(go, () => owner.OnEquipSkill(skill.uniqueId));
            SkillCardDrag.Attach(go, skill.uniqueId, owner.OnSwapSkillOrder);   // ★ 2026-11-03 ドラッグで並びを入れ替え
        }
        else OnTap(go, () => owner.OnEquipAccessory(acc.uniqueId));
        cards.Add(go);
    }

    // 押した時の動きを入れ替える（プレハブに付いている動きは消す）
    static void OnTap(GameObject go, System.Action action)
    {
        Button b = go.GetComponent<Button>();
        if (b == null)
        {
            Graphic g = go.GetComponent<Graphic>();
            if (g == null) { Image img = go.AddComponent<Image>(); img.color = new Color(1f, 1f, 1f, 0f); g = img; }
            b = go.AddComponent<Button>();
            b.targetGraphic = g;
        }
        b.onClick = new Button.ButtonClickedEvent();
        b.onClick.AddListener(() => action());
        b.interactable = true;
    }

    GameObject Fallback(string name)
    {
        Image bg = UITheme.NewPanel(content, UITheme.PanelRaised, "Equipped");
        TextMeshProUGUI t = UITheme.NewText(bg.rectTransform, name ?? "", 20f, UITheme.Text, TextAlignmentOptions.Center, "Name");
        UITheme.Stretch(t.rectTransform, 4f, 4f, 4f, 4f);
        return bg.gameObject;
    }

    void AddEmpty(string label = "空き")
    {
        Image bg = UITheme.NewPanel(content, new Color(0f, 0f, 0f, 0.08f), "Empty");
        bg.sprite = GeneratedSprites.RoundedRect;
        bg.type = Image.Type.Sliced;
        bg.raycastTarget = false;
        bg.gameObject.AddComponent<PaperSkinned>();   // 紙の塗り直し（PaperSkin）で塗られないように
        TextMeshProUGUI t = UITheme.NewText(bg.rectTransform, label, 24f, UITheme.SubText, TextAlignmentOptions.Center, "Label");
        t.raycastTarget = false;
        UITheme.Stretch(t.rectTransform, 0f, 0f, 0f, 0f);
        cards.Add(bg.gameObject);
    }
}
