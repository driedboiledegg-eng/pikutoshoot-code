using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ビルドの保存・呼び出し（2026-11-01）。装備の変更の左下「ビルド」から開く
//   6つの枠。それぞれ：名前（押して書き換え）・入っている物の小さな絵・呼び出す・上書き・消す（2回押し）
//   空いている枠は「今の装備を保存」。中身は SavedBuilds
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class BuildPanelUI : MonoBehaviour
{
    const float RowH = 172f;

    System.Action onApplied;
    RectTransform list;
    TextMeshProUGUI message;
    int confirmDelete = -1;

    // 装備の変更の画面に「ビルド」のボタンを作る（1回だけ）
    public static void AttachButton(GameObject equipmentPanel, System.Action onApplied)
    {
        if (equipmentPanel == null || equipmentPanel.transform.Find("BuildButton") != null) return;
        Image bg = UITheme.NewPanel(equipmentPanel.transform, UITheme.PanelRaised, "BuildButton", true);
        RectTransform rt = bg.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(30f, 40f);
        rt.sizeDelta = new Vector2(200f, 80f);
        TextMeshProUGUI t = UITheme.NewText(rt, "ビルド", 32f, UITheme.Text, TextAlignmentOptions.Center, "Label");
        UITheme.Stretch(t.rectTransform);
        Button b = bg.gameObject.AddComponent<Button>();
        b.targetGraphic = bg;
        b.onClick.AddListener(() => Open(equipmentPanel, onApplied));
        PaperSkin.Apply(bg.gameObject, false);
    }

    public static void Open(GameObject equipmentPanel, System.Action onApplied)
    {
        Transform old = equipmentPanel.transform.Find("BuildPanel");
        BuildPanelUI ui = old != null ? old.GetComponent<BuildPanelUI>() : null;
        if (ui == null)
        {
            RectTransform root = UITheme.NewRect("BuildPanel", equipmentPanel.transform);
            UITheme.Stretch(root);
            ui = root.gameObject.AddComponent<BuildPanelUI>();
            ui.Build(root);
        }
        ui.onApplied = onApplied;
        ui.confirmDelete = -1;
        ui.gameObject.SetActive(true);
        ui.transform.SetAsLastSibling();
        ui.message.text = "";
        ui.Refresh();
    }

    void Build(RectTransform root)
    {
        Image dim = root.gameObject.AddComponent<Image>();
        dim.color = new Color(0.06f, 0.03f, 0.02f, 0.72f);   // 後ろを押せないように
        dim.gameObject.AddComponent<PaperSkinned>();

        Image card = DetailKit.Tile(root, DetailKit.TileStyle.Cream, "Card");
        card.raycastTarget = true;
        UITheme.Stretch(card.rectTransform, 24f, 24f, 24f, 24f);
        RectTransform c = card.rectTransform;

        TextMeshProUGUI title = DetailKit.Text(c, "ビルド", 46f, DetailKit.Ink, TextAlignmentOptions.MidlineLeft, true, "Title");
        UITheme.PlaceTopLeft(title.rectTransform, 36f, 24f, 400f, 70f);
        TextMeshProUGUI hint = DetailKit.Text(c, "名前を押すと書き換えられます", 22f, DetailKit.Sub, TextAlignmentOptions.MidlineLeft, false, "Hint");
        UITheme.PlaceTopLeft(hint.rectTransform, 220f, 40f, 600f, 44f);

        list = UITheme.NewRect("List", c);
        list.anchorMin = new Vector2(0f, 1f); list.anchorMax = new Vector2(1f, 1f);
        list.pivot = new Vector2(0.5f, 1f);
        list.offsetMin = new Vector2(24f, -110f - RowH * SavedBuilds.Slots); list.offsetMax = new Vector2(-24f, -110f);

        message = DetailKit.Text(c, "", 26f, DetailKit.Red, TextAlignmentOptions.Center, true, "Message");
        message.rectTransform.anchorMin = new Vector2(0f, 0f); message.rectTransform.anchorMax = new Vector2(1f, 0f);
        message.rectTransform.pivot = new Vector2(0.5f, 0f);
        message.rectTransform.offsetMin = new Vector2(24f, 140f); message.rectTransform.offsetMax = new Vector2(-24f, 190f);

        Button close = Btn(c, "閉じる", UITheme.PanelRaised, UITheme.Text, 32f, () => gameObject.SetActive(false));
        RectTransform cr = (RectTransform)close.transform;
        cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0f);
        cr.pivot = new Vector2(0.5f, 0f);
        cr.anchoredPosition = new Vector2(0f, 40f);
        cr.sizeDelta = new Vector2(300f, 84f);
    }

    void Refresh()
    {
        for (int i = list.childCount - 1; i >= 0; i--) Destroy(list.GetChild(i).gameObject);
        for (int i = 0; i < SavedBuilds.Slots; i++) BuildRow(i);
    }

    void BuildRow(int slot)
    {
        SavedBuilds.Build b = SavedBuilds.Get(slot);
        Image row = DetailKit.Tile(list, DetailKit.TileStyle.Parchment, "Row" + slot);
        RectTransform r = row.rectTransform;
        r.anchorMin = new Vector2(0f, 1f); r.anchorMax = new Vector2(1f, 1f);
        r.pivot = new Vector2(0.5f, 1f);
        r.offsetMin = new Vector2(0f, -(slot + 1) * RowH + 8f); r.offsetMax = new Vector2(0f, -slot * RowH);

        if (b == null || b.IsEmpty)
        {
            TextMeshProUGUI empty = DetailKit.Text(r, $"空き（{slot + 1}）", 30f, DetailKit.Sub, TextAlignmentOptions.MidlineLeft, false, "Empty");
            UITheme.Stretch(empty.rectTransform, 30f, 0f, 400f, 0f);
            Button save = Btn(r, "今の装備を保存", UITheme.Good, UITheme.LightText, 28f, () => { SavedBuilds.SaveCurrent(slot); Say(""); Refresh(); });
            Right((RectTransform)save.transform, 20f, 0f, 340f, 84f, 0.5f);
            return;
        }

        // 名前（押して書き換え）
        TMP_InputField name = NameField(r, b.name, v => { SavedBuilds.Rename(slot, v); });
        RectTransform nr = (RectTransform)name.transform;
        nr.anchorMin = nr.anchorMax = new Vector2(0f, 1f);
        nr.pivot = new Vector2(0f, 1f);
        nr.anchoredPosition = new Vector2(20f, -14f);
        nr.sizeDelta = new Vector2(560f, 62f);

        // 入っている物の小さな絵
        float x = 24f;
        foreach (Sprite s in Icons(b))
        {
            if (x > 600f) break;
            Image ic = UIArt.Icon(r, s, "Icon");
            ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0f, 0f);
            ic.rectTransform.pivot = new Vector2(0f, 0f);
            ic.rectTransform.anchoredPosition = new Vector2(x, 18f);
            ic.rectTransform.sizeDelta = new Vector2(56f, 56f);
            x += 60f;
        }

        Button load = Btn(r, "呼び出す", UITheme.Line, UITheme.LightText, 30f, () =>
        {
            int skipped = SavedBuilds.Apply(slot);
            Say(skipped > 0 ? $"{skipped}個は付けられませんでした（もう持っていない・上限を超える）" : $"「{SavedBuilds.Get(slot).name}」を呼び出しました", skipped == 0);
            onApplied?.Invoke();
            Refresh();
        });
        Right((RectTransform)load.transform, 18f, -14f, 330f, 72f, 1f);

        Button over = Btn(r, "上書き", UITheme.PanelRaised, UITheme.Text, 24f, () => { SavedBuilds.SaveCurrent(slot); Say("今の装備で上書きしました", true); Refresh(); });
        Right((RectTransform)over.transform, 184f, -94f, 164f, 58f, 1f);

        bool sure = confirmDelete == slot;
        Button del = Btn(r, sure ? "本当に消す" : "消す", sure ? UITheme.Danger : UITheme.PanelRaised, sure ? UITheme.LightText : UITheme.Text, 24f, () =>
        {
            if (confirmDelete == slot) { SavedBuilds.Delete(slot); confirmDelete = -1; Say(""); }
            else confirmDelete = slot;
            Refresh();
        });
        Right((RectTransform)del.transform, 18f, -94f, 160f, 58f, 1f);
    }

    static List<Sprite> Icons(SavedBuilds.Build b)
    {
        List<Sprite> list = new List<Sprite>();
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null) return list;
        foreach (string id in b.weapons)
        {
            InventoryItem i = inv.GetItemById(id);
            if (i != null && i.weaponData != null) list.Add(i.weaponData.iconSprite != null ? i.weaponData.iconSprite : i.weaponData.weaponSprite);
        }
        foreach (string id in b.skills)
        {
            SkillInventoryItem i = inv.GetSkillById(id);
            if (i != null && i.skillData != null && i.skillData.iconSprite != null) list.Add(i.skillData.iconSprite);
        }
        foreach (string id in b.accessories)
        {
            AccessoryInventoryItem i = inv.GetAccessoryById(id);
            if (i != null && i.accessoryData != null && i.accessoryData.iconSprite != null) list.Add(i.accessoryData.iconSprite);
        }
        list.RemoveAll(s => s == null);
        return list;
    }

    void Say(string text, bool good = false)
    {
        message.text = text;
        message.color = good ? UITheme.Good : DetailKit.Red;
    }

    static void Right(RectTransform rt, float right, float y, float w, float h, float anchorY)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(1f, anchorY);
        rt.pivot = new Vector2(1f, anchorY);
        rt.anchoredPosition = new Vector2(-right, y);
        rt.sizeDelta = new Vector2(w, h);
    }

    static Button Btn(Transform parent, string label, Color bg, Color fg, float size, System.Action onClick)
    {
        Image img = UITheme.NewPanel(parent, bg, "Button", true);
        img.sprite = GeneratedSprites.RoundedRect;
        img.type = Image.Type.Sliced;
        img.gameObject.AddComponent<PaperSkinned>();
        TextMeshProUGUI t = DetailKit.Text(img.rectTransform, label, size, fg, TextAlignmentOptions.Center, true);
        t.enableAutoSizing = true; t.fontSizeMin = 16f; t.fontSizeMax = size;
        UITheme.Stretch(t.rectTransform, 8f, 0f, 8f, 0f);
        Button b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(() => onClick());
        return b;
    }

    static TMP_InputField NameField(Transform parent, string value, System.Action<string> onEnd)
    {
        RectTransform rt = UITheme.NewRect("Name", parent);
        rt.gameObject.SetActive(false);   // 部品を揃えてから有効にする
        Image bg = rt.gameObject.AddComponent<Image>();
        bg.sprite = GeneratedSprites.RoundedRect;
        bg.type = Image.Type.Sliced;
        bg.color = new Color(1f, 0.97f, 0.9f, 0.85f);
        bg.gameObject.AddComponent<PaperSkinned>();

        RectTransform area = UITheme.NewRect("TextArea", rt);
        UITheme.Stretch(area, 16f, 4f, 16f, 4f);
        area.gameObject.AddComponent<RectMask2D>();
        TextMeshProUGUI ph = DetailKit.Text(area, "名前", 32f, DetailKit.Sub, TextAlignmentOptions.MidlineLeft);
        UITheme.Stretch(ph.rectTransform);
        TextMeshProUGUI text = DetailKit.Text(area, "", 32f, DetailKit.Ink, TextAlignmentOptions.MidlineLeft, true);
        UITheme.Stretch(text.rectTransform);

        TMP_InputField input = rt.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic = bg;
        input.textViewport = area;
        input.textComponent = text;
        input.placeholder = ph;
        if (GameFonts.Japanese != null) input.fontAsset = GameFonts.Japanese;
        input.pointSize = 32f;
        input.characterLimit = 12;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.text = value ?? "";
        input.onEndEdit.AddListener(v => onEnd(v));
        rt.gameObject.SetActive(true);
        return input;
    }
}
