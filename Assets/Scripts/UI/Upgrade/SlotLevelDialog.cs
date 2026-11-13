using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 装備の枠のレベルアップ（古いホームの強化タブ用。2026-11-12）
//   新しいホームは ForgeView の「レベルアップ」にある。古いホームは強化タブの下の帯「枠のレベルアップ」から開く。
//   枠（武器1〜5・スキル1〜5・アクセサリ1〜3）を札で並べ、押して選び、下の「レベルアップ（○○ G）」で1つ上げる（SlotLevels）。
//   チュートリアル（FeatureGuide.StrengthenGuideOld）が Current・SlotCard・UpgradeButton・SelectedSlot を使う
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SlotLevelDialog : MonoBehaviour
{
    public static SlotLevelDialog Current { get; private set; }
    static readonly string[] KindNames = { "武器", "スキル", "アクセサリ" };

    SlotLevels.Kind kind;
    int selected;
    System.Action onChanged;
    RectTransform box, grid;
    TextMeshProUGUI info;
    Button upgradeButton;
    readonly List<RectTransform> cards = new List<RectTransform>();

    public int SelectedSlot => selected;
    public Button UpgradeButton => upgradeButton;
    public RectTransform SlotCard(int i) => i >= 0 && i < cards.Count ? cards[i] : null;

    public static SlotLevelDialog Open(Transform root, int kind, System.Action onChanged)
    {
        Close();
        Image dim = UITheme.NewPanel(root, new Color(0.08f, 0.05f, 0.03f, 0.6f), "SlotLevelDialog", true);
        dim.sprite = null; dim.type = Image.Type.Simple;
        UITheme.Stretch(dim.rectTransform);
        Button dimBtn = dim.gameObject.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;
        dimBtn.onClick.AddListener(Close);
        Current = dim.gameObject.AddComponent<SlotLevelDialog>();
        Current.kind = (SlotLevels.Kind)Mathf.Clamp(kind, 0, 2);
        Current.onChanged = onChanged;
        Current.Build(dim.rectTransform);
        return Current;
    }

    public static void Close()
    {
        if (Current != null) Destroy(Current.gameObject);
        Current = null;
    }
    void OnDestroy() { if (Current == this) Current = null; }

    void Build(RectTransform root)
    {
        Image panel = UITheme.NewPanel(root, UITheme.Panel, "Box", true);
        box = panel.rectTransform;
        box.anchorMin = box.anchorMax = new Vector2(0.5f, 0.5f);
        box.sizeDelta = new Vector2(900f, 1180f);
        Button eat = panel.gameObject.AddComponent<Button>();   // 札の中を押しても閉じない
        eat.transition = Selectable.Transition.None;

        TextMeshProUGUI title = UITheme.NewText(box, $"枠のレベルアップ（{KindNames[(int)kind]}）", 44f, UITheme.Text, TextAlignmentOptions.Center, "Title");
        title.fontStyle = FontStyles.Bold;
        UITheme.PlaceTopStretch(title.rectTransform, 30f, 36f, 60f);
        TextMeshProUGUI how = UITheme.NewText(box,
            $"ゴールドで「装備の枠」を育てる。枠に入れた物が 1レベルごとに {SlotLevels.Rate(kind) * 100f:0}% 強くなる。\n入れ替えても枠の力はそのまま。上限は章をクリアするごとに上がる（今 Lv{SlotLevels.Cap}）",
            24f, UITheme.SubText, TextAlignmentOptions.Center, "How");
        how.textWrappingMode = TextWrappingModes.Normal;
        UITheme.PlaceTopStretch(how.rectTransform, 30f, 104f, 80f);

        grid = UITheme.NewRect("Grid", box);
        UITheme.Stretch(grid, 30f, 200f, 30f, 300f);
        GridLayoutGroup g = grid.gameObject.AddComponent<GridLayoutGroup>();
        g.cellSize = new Vector2(260f, 250f);
        g.spacing = new Vector2(20f, 20f);
        g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        g.constraintCount = 3;
        g.childAlignment = TextAnchor.UpperCenter;

        info = UITheme.NewText(box, "", 28f, UITheme.Text, TextAlignmentOptions.Center, "Info");
        info.fontStyle = FontStyles.Bold;
        info.enableAutoSizing = true; info.fontSizeMin = 18f; info.fontSizeMax = 28f;
        UITheme.PlaceBottomStretch(info.rectTransform, 30f, 200f, 80f);

        Button close = UpgradeWorkbench.DialogButton(box, "閉じる", UITheme.PanelRaised, 0.06f);
        close.onClick.AddListener(Close);
        upgradeButton = UpgradeWorkbench.DialogButton(box, "レベルアップ", UITheme.Accent, 0.54f);
        upgradeButton.onClick.AddListener(DoLevelUp);

        selected = 0;
        Refresh();
    }

    void Refresh()
    {
        for (int i = grid.childCount - 1; i >= 0; i--) Destroy(grid.GetChild(i).gameObject);
        cards.Clear();
        int count = SlotLevels.SlotCount(kind);
        int gold = GameManager.Instance != null ? GameManager.Instance.gold : 0;
        for (int i = 0; i < count; i++)
        {
            int slot = i;
            int lv = SlotLevels.Get(kind, i);
            object inSlot = SlotLevels.ItemIn(kind, i);
            bool sel = i == selected;
            Image card = UITheme.NewPanel(grid, sel ? new Color(0.98f, 0.9f, 0.6f) : UITheme.PanelRaised, "Slot" + i, true);
            RectTransform cr = card.rectTransform;
            cards.Add(cr);
            if (sel)
            {
                Outline o = card.gameObject.AddComponent<Outline>();
                o.effectColor = UITheme.Gold; o.effectDistance = new Vector2(4f, -4f);
            }
            TextMeshProUGUI head = UITheme.NewText(cr, $"枠{i + 1}", 30f, UITheme.Text, TextAlignmentOptions.Center, "Head");
            head.fontStyle = FontStyles.Bold;
            UITheme.PlaceTopStretch(head.rectTransform, 8f, 8f, 40f);
            Image icon = UITheme.NewPanel(cr, Color.white, "Icon");
            Sprite sp = inSlot != null ? HomeKinds.IconOf(inSlot) : null;
            icon.sprite = sp; icon.type = Image.Type.Simple; icon.preserveAspect = true; icon.raycastTarget = false;
            if (sp == null) icon.color = new Color(0f, 0f, 0f, 0.08f);
            RectTransform ir = icon.rectTransform;
            ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 1f); ir.pivot = new Vector2(0.5f, 1f);
            ir.anchoredPosition = new Vector2(0f, -52f); ir.sizeDelta = new Vector2(96f, 96f);
            string itemName = inSlot != null ? Synthesis.Describe(inSlot).name : "（空き）";
            TextMeshProUGUI nm = UITheme.NewText(cr, itemName, 20f, UITheme.SubText, TextAlignmentOptions.Center, "Name");
            nm.enableAutoSizing = true; nm.fontSizeMin = 14f; nm.fontSizeMax = 20f;
            UITheme.PlaceTopStretch(nm.rectTransform, 8f, 152f, 32f);
            TextMeshProUGUI lvt = UITheme.NewText(cr, $"Lv{lv}　<color=#2E7D32>+{(SlotLevels.MulOf(kind, lv) - 1f) * 100f:0}%</color>", 28f, UITheme.Text, TextAlignmentOptions.Center, "Lv");
            lvt.fontStyle = FontStyles.Bold;
            UITheme.PlaceBottomStretch(lvt.rectTransform, 8f, 10f, 44f);
            Button b = card.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { selected = slot; Refresh(); });
        }
        int cur = SlotLevels.Get(kind, selected);
        bool can = SlotLevels.CanLevelUp(kind, selected, out string why);
        int cost = SlotLevels.CostOf(kind, selected);
        info.text = cur >= SlotLevels.Cap ? $"枠{selected + 1}　Lv{cur}　{why}"
            : $"枠{selected + 1}　Lv{cur} → Lv{cur + 1}　ゴールド <color={(gold >= cost ? "#3A2A1A" : "#C0392B")}>{cost:N0}</color>（所持 {gold:N0}）　上限 Lv{SlotLevels.Cap}" + (can ? "" : $"\n{why}");
        upgradeButton.interactable = can;
        TextMeshProUGUI bl = upgradeButton.GetComponentInChildren<TextMeshProUGUI>();
        if (bl != null) bl.text = can ? $"レベルアップ（{cost:N0} G）" : "レベルアップ";
    }

    void DoLevelUp()
    {
        int before = SlotLevels.Get(kind, selected);
        if (!SlotLevels.LevelUp(kind, selected)) { Refresh(); return; }
        Sound.Play(Sound.UiUpgrade);
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        if (InventoryManager.Instance != null) InventoryManager.Instance.ApplyEquipmentToSlots();
        if (GameManager.Instance != null) GameManager.Instance.onCurrencyChanged?.Invoke();
        Refresh();
        onChanged?.Invoke();
        Debug.Log($"{SlotLevels.Name(kind)}の枠{selected + 1}：Lv{before} → Lv{SlotLevels.Get(kind, selected)}");
    }
}
