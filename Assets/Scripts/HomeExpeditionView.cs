using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ホーム（討伐タブ）の上半分の中身を作る
//
// 【前の問題】
//  画面の上半分が、黄色い大きな四角2つと「装備」「出発」の
//  ボタンだけで、中身が空っぽだった。
//  今どの装備を持って、次にどのステージへ行くのかが分からない。
//
// 【直した点】
//  ・左側に「そうび」… 欄の全体を、装備中の武器が実際に回る様子のプレビューにする
//    （WeaponPreview。押すと軌道が変わる）。アクセサリ・スキルは装備画面で見る
//  ・右側に「ステージ」… 次に挑むステージの絵と名前、
//    クリア状況のバーを出す
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HomeExpeditionView : MonoBehaviour
{
    const int MaxSlotIcons = 8;
    const float SlotSize = 66f;

    bool built;
    float refreshTimer;

    // そうび側
    TextMeshProUGUI weaponLabel, accessoryLabel, skillLabel;
    Image[] weaponSlots, accessorySlots, skillSlots;

    // ステージ側
    Image stageImage;
    TextMeshProUGUI stageNameText, stageProgressText;
    RectTransform progressFill;
    Image progressFillImage;

    // クイック装備のタブ
    Button[] quickTabs = new Button[3];
    QuickEquipUI quickEquip;
    StageSelectManager stageSelect;

    // 「出発」ボタン・「そうびを変える」ボタン（チュートリアルの案内で使う）
    public Button DepartButton { get; private set; }
    public Button ChangeEquipButton { get; private set; }

    // クイック装備の並び
    const float QuickGridSpacing = 12f;
    const float QuickGridPadding = 8f;
    const float QuickGridHeight = 150f;
    GridLayoutGroup quickGrid;
    RectTransform quickViewport;

    void OnEnable()
    {
        Build();
        Refresh();
    }

    void Update()
    {
        refreshTimer -= Time.unscaledDeltaTime;
        if (refreshTimer > 0f) return;
        refreshTimer = 0.4f;
        Refresh();
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 骨組みを1回だけ作る
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void Build()
    {
        if (built) return;
        built = true;

        BuildLoadout(transform.Find("PreviewArea"));
        BuildStage(transform.Find("MapArea"));
        StyleQuickEquip(transform.Find("QuickEquipArea"));
    }

    // ─── 左：そうび ───
    void BuildLoadout(Transform area)
    {
        if (area == null) return;

        UITheme.MakePanel(area.gameObject, UITheme.Panel);

        // ★ 欄の全体（下の「そうびを変える」ボタンの上まで）を、武器が実際に回る様子のプレビューにする
        Image previewFrame = UITheme.NewPanel(area, UITheme.Window, "PreviewFrame", true);
        UITheme.Stretch(previewFrame.rectTransform, 16f, 20f + 84f + 14f, 16f, 16f);
        WeaponPreview.Attach(previewFrame.rectTransform, 4f);

        // 左上に「武器 2/3」の数だけ重ねて出す（武器のアイコンの段は使わない。数を数えるために作って隠す）
        weaponLabel = NewGroupLabel(area, 24f);
        UITheme.PlaceTopLeft(weaponLabel.rectTransform, 30f, 24f, 300f, 34f);
        weaponSlots = NewSlotRow(area, 102f);
        weaponSlots[0].transform.parent.parent.gameObject.SetActive(false);
        // アクセサリ・スキルの段は出さない（accessorySlots・skillSlots は空のまま）

        // 「装備」ボタンを下に固定する
        Button button = FindFirstButton(area);
        ChangeEquipButton = button;
        if (button != null)
        {
            UITheme.StyleButton(button, UITheme.PanelRaised,
                UITheme.Text, 28f, "そうびを変える");
            UITheme.PlaceBottomStretch(
                (RectTransform)button.transform, 20f, 20f, 84f);
        }
    }

    TextMeshProUGUI NewGroupLabel(Transform area, float y)
    {
        // 暗い窓（武器のプレビュー）の上に重なるので、明るい文字
        TextMeshProUGUI text = UITheme.NewText(area, "", 22f,
            SkillFx.A(UITheme.LightText, 0.8f), TextAlignmentOptions.Left, "GroupLabel");
        UITheme.PlaceTopLeft(text.rectTransform, 20f, y, 400f, 34f);
        return text;
    }

    // アイコンを並べる1行（空き枠も含めて先に作っておく）
    Image[] NewSlotRow(Transform area, float y)
    {
        RectTransform row = UITheme.NewRect("SlotRow", area);
        UITheme.PlaceTopStretch(row, 20f, y, SlotSize + 6f);

        HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 8f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;

        Image[] slots = new Image[MaxSlotIcons];
        for (int i = 0; i < MaxSlotIcons; i++)
        {
            Image slot = UITheme.NewPanel(row, UITheme.PanelSunken, "Slot");

            LayoutElement element = slot.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = SlotSize;
            element.preferredHeight = SlotSize;

            Image icon = UITheme.NewPanel(slot.rectTransform, Color.white, "Icon");
            icon.sprite = null;
            icon.type = Image.Type.Simple;
            icon.preserveAspect = true;
            UITheme.Inset(icon.rectTransform, 6f, 6f, 6f, 6f);
            icon.gameObject.SetActive(false);

            slots[i] = icon;
        }
        return slots;
    }

    // ─── 右：ステージ ───
    void BuildStage(Transform area)
    {
        if (area == null) return;

        UITheme.MakePanel(area.gameObject, UITheme.Panel);

        TextMeshProUGUI header = UITheme.NewText(area, "つぎのステージ", 30f,
            UITheme.Text, TextAlignmentOptions.Left, "Header");
        UITheme.PlaceTopLeft(header.rectTransform, 20f, 14f, 400f, 42f);

        Image frame = UITheme.NewPanel(area, UITheme.PanelSunken, "StageFrame");
        UITheme.PlaceTopStretch(frame.rectTransform, 20f, 66f, 280f);

        stageImage = UITheme.NewPanel(frame.rectTransform, Color.white, "StageImage");
        stageImage.sprite = null;
        stageImage.type = Image.Type.Simple;
        stageImage.preserveAspect = true;
        UITheme.Inset(stageImage.rectTransform, 6f, 6f, 6f, 6f);

        stageNameText = UITheme.NewText(area, "", 30f, UITheme.Text,
            TextAlignmentOptions.Center, "StageName");
        stageNameText.textWrappingMode = TextWrappingModes.NoWrap;
        stageNameText.overflowMode = TextOverflowModes.Ellipsis;
        UITheme.PlaceTopStretch(stageNameText.rectTransform, 16f, 358f, 48f);

        stageProgressText = UITheme.NewText(area, "", 21f, UITheme.SubText,
            TextAlignmentOptions.Center, "StageProgress");
        UITheme.PlaceTopStretch(stageProgressText.rectTransform, 16f, 408f, 32f);

        Image barBack = UITheme.NewPanel(area, UITheme.PanelSunken, "ProgressBar");
        UITheme.PlaceTopStretch(barBack.rectTransform, 30f, 446f, 18f);

        progressFillImage = UITheme.NewPanel(barBack.rectTransform,
            UITheme.Gold, "Fill");
        progressFill = progressFillImage.rectTransform;
        progressFill.anchorMin = new Vector2(0f, 0f);
        progressFill.anchorMax = new Vector2(0f, 1f);
        progressFill.pivot = new Vector2(0f, 0.5f);
        progressFill.anchoredPosition = Vector2.zero;
        progressFill.sizeDelta = new Vector2(0f, 0f);

        Button button = FindFirstButton(area);
        DepartButton = button;
        if (button != null)
        {
            UITheme.StyleButton(button, UITheme.Accent, Color.white, 32f, "出発");
            UITheme.PlaceBottomStretch(
                (RectTransform)button.transform, 20f, 20f, 100f);
        }
    }

    // ─── 下：クイック装備 ───
    void StyleQuickEquip(Transform area)
    {
        if (area == null) return;

        UITheme.MakePanel(area.gameObject, UITheme.Panel);
        quickEquip = area.GetComponent<QuickEquipUI>();

        string[] names = { "WeaponTabButton", "AccessoryTabButton", "SkillTabButton" };
        for (int i = 0; i < names.Length; i++)
        {
            Transform t = area.Find(names[i]);
            if (t == null) continue;

            Button button = t.GetComponent<Button>();
            if (button == null) continue;

            quickTabs[i] = button;
            UITheme.StyleButton(button, UITheme.PanelRaised, UITheme.Text, 26f);
            UITheme.PlaceTopLeft((RectTransform)t,
                16f + i * 206f, 14f, 196f, 66f);
        }

        // 装備数の表示（右上）
        Transform count = area.Find("SrotCuntText");
        if (count != null)
        {
            TextMeshProUGUI tmp = count.GetComponent<TextMeshProUGUI>();
            if (tmp != null)
            {
                UITheme.StyleText(tmp, 26f, UITheme.Gold, TextAlignmentOptions.Right);
                UITheme.PlaceTopRight(tmp.rectTransform, 18f, 26f, 200f, 44f);
            }
        }

        // リストはタブの下いっぱいに広げる
        Transform scroll = area.Find("Scroll View");
        if (scroll == null) return;

        UITheme.Inset((RectTransform)scroll, 14f, 92f, 14f, 14f);

        // 灰色のままだった土台を、画面の色に合わせる
        // 灰色だった土台はスクロール本体の画像なので、ここを塗る
        Image scrollImage = scroll.GetComponent<Image>();
        if (scrollImage != null)
        {
            scrollImage.sprite = GeneratedSprites.RoundedRect;
            scrollImage.type = Image.Type.Sliced;
            scrollImage.color = UITheme.PanelSunken;
        }

        Transform viewport = scroll.Find("Viewport");
        if (viewport == null) return;

        // ★ Viewportの画像はMaskが切り抜きに使うので、透明にしてはいけない
        Image viewportImage = viewport.GetComponent<Image>();
        if (viewportImage != null) viewportImage.color = Color.white;

        Mask viewportMask = viewport.GetComponent<Mask>();
        if (viewportMask != null) viewportMask.showMaskGraphic = false;

        Transform content = viewport.Find("Content");
        if (content == null) return;

        Image contentImage = content.GetComponent<Image>();
        if (contentImage != null)
            contentImage.color = new Color(0f, 0f, 0f, 0f);

        quickGrid = content.GetComponent<GridLayoutGroup>();
        quickViewport = (RectTransform)viewport;

        if (quickGrid != null)
        {
            quickGrid.spacing = new Vector2(QuickGridSpacing, QuickGridSpacing);
            quickGrid.padding = new RectOffset(
                (int)QuickGridPadding, (int)QuickGridPadding,
                (int)QuickGridPadding, (int)QuickGridPadding);
            quickGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            quickGrid.constraintCount = 2;
            quickGrid.childAlignment = TextAnchor.UpperCenter;
        }
    }

    // カード2枚が、左右の余りを同じにしてぴったり並ぶ幅を計算する
    //（決め打ちの幅だと、右側にだけ灰色の帯が残って不揃いに見えた）
    void FitQuickGrid()
    {
        if (quickGrid == null || quickViewport == null) return;

        float width = quickViewport.rect.width;
        if (width <= 1f) return;

        // 縦のスクロールバーが出ている分を引く
        float usable = width - QuickGridPadding * 2f - QuickGridSpacing;
        float cell = Mathf.Floor(usable / 2f);
        if (cell < 100f) return;

        if (!Mathf.Approximately(quickGrid.cellSize.x, cell))
            quickGrid.cellSize = new Vector2(cell, QuickGridHeight);
    }

    Button FindFirstButton(Transform area)
    {
        return area.GetComponentInChildren<Button>(true);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 中身を最新にする
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void Refresh()
    {
        FitQuickGrid();
        RefreshLoadout();
        RefreshStage();
        RefreshQuickTabs();
    }

    void RefreshLoadout()
    {
        if (weaponSlots == null) return;

        InventoryManager inv = InventoryManager.Instance;

        // 武器
        int weaponMax = GameManager.WeaponEquipSlots;
        List<Sprite> weaponIcons = new List<Sprite>();
        if (inv != null)
            foreach (InventoryItem item in inv.GetEquippedWeapons())
                if (item.weaponData != null)
                    weaponIcons.Add(item.weaponData.iconSprite != null
                        ? item.weaponData.iconSprite : item.weaponData.weaponSprite);

        SetRow(weaponSlots, weaponIcons, weaponMax);
        if (weaponLabel != null)
            weaponLabel.text = $"武器   {weaponIcons.Count}/{weaponMax}";

        // アクセサリ
        int accessoryMax = GameManager.Instance != null
            ? GameManager.Instance.maxAccessorySlots : 3;
        List<Sprite> accessoryIcons = new List<Sprite>();
        if (inv != null)
            foreach (AccessoryInventoryItem item in inv.AccessoryInventory)
                if (item.isEquipped && item.accessoryData != null)
                    accessoryIcons.Add(item.accessoryData.iconSprite);

        SetRow(accessorySlots, accessoryIcons, accessoryMax);
        if (accessoryLabel != null)
            accessoryLabel.text = $"アクセサリ   {accessoryIcons.Count}/{accessoryMax}";

        // スキル（枠ではなくコストの上限で管理している）
        List<Sprite> skillIcons = new List<Sprite>();
        if (inv != null)
            foreach (SkillInventoryItem item in inv.SkillInventory)
                if (item.isEquipped && item.skillData != null)
                    skillIcons.Add(item.skillData.iconSprite);

        SetRow(skillSlots, skillIcons, Mathf.Max(skillIcons.Count, 4));

        int usedCost = inv != null ? inv.GetTotalEquippedSkillCost() : 0;
        int maxCost = GameManager.Instance != null
            ? GameManager.Instance.maxSkillCost : 40;
        if (skillLabel != null)
            skillLabel.text = $"スキル   コスト {usedCost}/{maxCost}";
    }

    // アイコンを並べ、残りは空き枠として見せる
    void SetRow(Image[] slots, List<Sprite> icons, int slotCount)
    {
        if (slots == null) return;

        slotCount = Mathf.Clamp(slotCount, 0, MaxSlotIcons);

        for (int i = 0; i < slots.Length; i++)
        {
            Transform slot = slots[i].transform.parent;
            bool show = i < slotCount;
            slot.gameObject.SetActive(show);
            if (!show) continue;

            bool hasIcon = i < icons.Count && icons[i] != null;
            slots[i].gameObject.SetActive(hasIcon);
            if (hasIcon) slots[i].sprite = icons[i];
        }
    }

    void RefreshStage()
    {
        if (stageNameText == null) return;

        if (stageSelect == null)
            stageSelect = GetComponentInChildren<StageSelectManager>(true);

        StageSelectManager select = stageSelect;
        if (select == null || select.continents == null) return;

        int total = 0;
        int cleared = 0;
        StageData next = null;
        StageData last = null;

        foreach (ContinentData continent in select.continents)
        {
            if (continent == null || continent.stages == null) continue;
            foreach (StageData stage in continent.stages)
            {
                if (stage == null) continue;
                total++;
                last = stage;

                bool isCleared = StageProgress.IsCleared(stage);
                if (isCleared) cleared++;

                if (next == null && !isCleared && StageProgress.IsUnlocked(stage))
                    next = stage;
            }
        }

        if (next == null) next = last;

        if (next != null)
        {
            stageNameText.text = next.stageName;
            stageImage.sprite = next.stageImage;
            stageImage.gameObject.SetActive(next.stageImage != null);
        }

        stageProgressText.text = total > 0
            ? $"クリア {cleared}/{total}" : "";

        if (progressFill != null)
        {
            float ratio = total > 0 ? (float)cleared / total : 0f;
            progressFill.anchorMax = new Vector2(ratio, 1f);
            progressFillImage.enabled = ratio > 0f;
        }
    }

    void RefreshQuickTabs()
    {
        if (quickEquip == null) return;

        QuickEquipUI.QuickEquipTab tab = quickEquip.CurrentTab;
        QuickEquipUI.QuickEquipTab[] order =
        {
            QuickEquipUI.QuickEquipTab.Weapon,
            QuickEquipUI.QuickEquipTab.Accessory,
            QuickEquipUI.QuickEquipTab.Skill
        };

        for (int i = 0; i < quickTabs.Length; i++)
        {
            if (quickTabs[i] == null) continue;

            bool selected = order[i] == tab;
            ColorBlock colors = quickTabs[i].colors;
            Color bg = selected ? UITheme.Gold : UITheme.PanelRaised;
            colors.normalColor = bg;
            colors.highlightedColor = UITheme.Lighten(bg, 0.12f);
            colors.pressedColor = UITheme.Lighten(bg, -0.15f);
            colors.selectedColor = bg;
            quickTabs[i].colors = colors;

            TextMeshProUGUI label =
                quickTabs[i].GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
                label.color = selected ? UITheme.DarkText : UITheme.Text;
        }
    }
}
