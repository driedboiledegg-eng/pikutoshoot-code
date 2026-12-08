using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 装備の枠のレベルアップ（古いホームの強化タブ用。2026-11-12）
//   強化タブの下の帯「枠のレベルアップ」から開く。
//   枠を札で並べ、押して選び、下の「レベルアップ（○○ G）」で1つ上げる（SlotLevels）。
//   ★ 2026-11-15：枠は 5 つまでではなく使える数だけ並ぶ（武器は 12 まで。入りきらない分はスクロール）。
//     上のタブで武器・スキル・アクセサリを切り替えられる。札・タブは今ある絵（UI/Kit の tile_*・UI/Paper の tab_*）を使う
//   ★ 2026-11-19：上げた枠の札がその場で光り、Lv と +n%、中の物の数字（前 ＞ 今）が 2 秒出る（別の札は出さない）
//   ★ 2026-12-08：枠のレベルは種類ごとに 1 つ（SlotLevels）。枠の札の並びをやめ、真ん中に大きな札 1 枚（Lv・+n%）と、
//     効く物（付けている物）の絵を並べる。上げると札が光り、変わった数字の札（StatChangeChips）が出る
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SlotLevelDialog : MonoBehaviour
{
    public static SlotLevelDialog Current { get; private set; }
    static readonly string[] KindNames = { "武器", "スキル", "アクセサリ" };

    SlotLevels.Kind kind;
    System.Action onChanged;
    RectTransform box, icons;
    Image card;
    TextMeshProUGUI info, how, lvText, mulText;
    readonly Button[] kindTabs = new Button[3];
    Button upgradeButton;

    public Button UpgradeButton => upgradeButton;

    public static SlotLevelDialog Open(Transform root, int kind, System.Action onChanged)
    {
        Close();
        Image dim = UITheme.NewPanel(root, new Color(0.02f, 0.03f, 0.07f, 0.7f), "SlotLevelDialog", true);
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

        TextMeshProUGUI title = UITheme.NewText(box, "枠のレベルアップ", 44f, UITheme.Text, TextAlignmentOptions.Center, "Title");
        title.fontStyle = FontStyles.Bold;
        UITheme.PlaceTopStretch(title.rectTransform, 30f, 30f, 60f);

        // 武器・スキル・アクセサリの切り替え（栞のタブ）
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            RectTransform tr = UITheme.NewRect("KindTab" + i, box);
            tr.anchorMin = new Vector2(0.04f + 0.31f * i, 1f); tr.anchorMax = new Vector2(0.04f + 0.31f * i + 0.30f, 1f);
            tr.pivot = new Vector2(0.5f, 1f);
            tr.offsetMin = tr.offsetMax = Vector2.zero;
            tr.anchoredPosition = new Vector2(0f, -102f); tr.sizeDelta = new Vector2(0f, 76f);
            Image ti = tr.gameObject.AddComponent<Image>();
            Button tb = tr.gameObject.AddComponent<Button>();
            tb.targetGraphic = ti;
            Image icon = UIArt.Icon(tr, UIArt.KindIcon(i));
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            icon.rectTransform.pivot = new Vector2(0f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(30f, 0f); icon.rectTransform.sizeDelta = new Vector2(48f, 48f);
            TextMeshProUGUI tl = UITheme.NewText(tr, KindNames[i], 30f, UITheme.Text, TextAlignmentOptions.Center, "Label");
            tl.fontStyle = FontStyles.Bold;
            tl.enableAutoSizing = true; tl.fontSizeMin = 20f; tl.fontSizeMax = UITheme.Readable(30f);
            UITheme.Stretch(tl.rectTransform, 80f, 0f, 14f, 0f);
            tb.onClick.AddListener(() => { if (kind == (SlotLevels.Kind)k) return; kind = (SlotLevels.Kind)k; Sound.Play(Sound.UiTap); Refresh(); });
            kindTabs[i] = tb;
        }

        how = UITheme.NewText(box, "", 26f, UITheme.SubText, TextAlignmentOptions.Center, "How");
        UITheme.PlaceTopStretch(how.rectTransform, 30f, 196f, 40f);

        // 真ん中の大きな札：Lv と +n%
        card = DetailKit.Tile(box, DetailKit.TileStyle.Highlight, "LevelCard");
        RectTransform cr = card.rectTransform;
        cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 1f); cr.pivot = new Vector2(0.5f, 1f);
        cr.anchoredPosition = new Vector2(0f, -256f); cr.sizeDelta = new Vector2(520f, 280f);
        lvText = UITheme.NewText(cr, "", 96f, UITheme.Text, TextAlignmentOptions.Center, "Lv");
        lvText.fontStyle = FontStyles.Bold;
        UITheme.PlaceTopStretch(lvText.rectTransform, 10f, 30f, 120f);
        mulText = UITheme.NewText(cr, "", 52f, new Color(0.37f, 0.82f, 0.48f), TextAlignmentOptions.Center, "Mul");
        mulText.fontStyle = FontStyles.Bold;
        UITheme.PlaceTopStretch(mulText.rectTransform, 10f, 160f, 70f);

        // 効く物（付けている物）の絵
        icons = UITheme.NewRect("Icons", box);
        icons.anchorMin = new Vector2(0f, 1f); icons.anchorMax = new Vector2(1f, 1f); icons.pivot = new Vector2(0.5f, 1f);
        icons.anchoredPosition = new Vector2(0f, -566f); icons.sizeDelta = new Vector2(-60f, 170f);
        GridLayoutGroup g = icons.gameObject.AddComponent<GridLayoutGroup>();
        g.cellSize = new Vector2(96f, 96f);
        g.spacing = new Vector2(10f, 10f);
        g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        g.constraintCount = 7;
        g.childAlignment = TextAnchor.UpperCenter;

        info = UITheme.NewText(box, "", 30f, UITheme.Text, TextAlignmentOptions.Center, "Info");
        info.fontStyle = FontStyles.Bold;
        info.enableAutoSizing = true; info.fontSizeMin = 18f; info.fontSizeMax = UITheme.Readable(30f);
        UITheme.PlaceBottomStretch(info.rectTransform, 30f, 200f, 80f);

        Button close = UpgradeWorkbench.DialogButton(box, "閉じる", UITheme.PanelRaised, 0.06f);
        close.onClick.AddListener(Close);
        upgradeButton = UpgradeWorkbench.DialogButton(box, "レベルアップ", UITheme.Accent, 0.54f);
        upgradeButton.onClick.AddListener(DoLevelUp);

        Refresh();
    }

    void Refresh()
    {
        for (int i = 0; i < 3; i++) UIArt.Tab(kindTabs[i], i == (int)kind);
        how.text = $"+{SlotLevels.Rate(kind) * 100f:0}% / Lv　上限 Lv{SlotLevels.Cap}";
        int lv = SlotLevels.Get(kind);
        lvText.text = $"Lv{lv}";
        mulText.text = $"+{(SlotLevels.MulOf(kind, lv) - 1f) * 100f:0}%";

        for (int i = icons.childCount - 1; i >= 0; i--) { GameObject old = icons.GetChild(i).gameObject; old.SetActive(false); Destroy(old); }
        foreach (object o in SlotLevels.Equipped(kind))
            HomeKit.IconFrame(icons, HomeKinds.IconOf(o), HomeKinds.RarityOf(o), 96f, HomeKinds.LevelOf(o));

        bool can = SlotLevels.CanLevelUp(kind, out string why);
        int cost = SlotLevels.CostOf(kind);
        info.text = lv >= SlotLevels.Cap ? $"Lv{lv}　{why}"
            : $"Lv{lv} → Lv{lv + 1}　+{(SlotLevels.MulOf(kind, lv) - 1f) * 100f:0}% → +{(SlotLevels.MulOf(kind, lv + 1) - 1f) * 100f:0}%" + (can ? "" : $"\n<color=#E5564B>{why}</color>");
        upgradeButton.interactable = can;
        TextMeshProUGUI bl = upgradeButton.GetComponentInChildren<TextMeshProUGUI>();
        if (bl != null)
        {
            bl.text = lv < SlotLevels.Cap ? $"上げる　{cost:N0} G" : "上限";
            bl.enableAutoSizing = true; bl.fontSizeMin = 18f;   // 値段が長くても切れない
        }
    }

    void DoLevelUp()
    {
        StatSnapshot before = StatSnapshot.Take();
        if (!SlotLevels.LevelUp(kind)) { Refresh(); return; }
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        if (InventoryManager.Instance != null) InventoryManager.Instance.ApplyEquipmentToSlots();
        if (GameManager.Instance != null) GameManager.Instance.onCurrencyChanged?.Invoke();
        Refresh();
        onChanged?.Invoke();
        StatChangeChips.Show(StatSnapshot.Diff(before, StatSnapshot.Take()));   // 変わった数字（火力・HP など）
        if (flash != null) StopCoroutine(flash);
        flash = StartCoroutine(Flash());
        Debug.Log($"{SlotLevels.Name(kind)}の枠：Lv{SlotLevels.Get(kind)}");
    }

    // ━━━ 上げた時：札に金の光がかぶさって消え、札が少しふくらむ ━━━
    Coroutine flash;

    IEnumerator Flash()
    {
        RectTransform cr = card.rectTransform;
        Image glow = UITheme.NewPanel(cr, UITheme.Gold, "Flash");
        glow.sprite = null; glow.raycastTarget = false;
        UITheme.Stretch(glow.rectTransform);
        const float Pulse = 0.45f;
        for (float t = 0f; t < Pulse; t += Time.unscaledDeltaTime)
        {
            if (cr == null) yield break;
            float k = t / Pulse;
            glow.color = new Color(UITheme.Gold.r, UITheme.Gold.g, UITheme.Gold.b, 0.7f * (1f - k));
            cr.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(k * Mathf.PI));
            yield return null;
        }
        if (cr == null) yield break;
        Destroy(glow.gameObject);
        cr.localScale = Vector3.one;
        flash = null;
    }
}
