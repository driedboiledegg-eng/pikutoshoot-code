using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ビルド（2026-11-04。討伐タブの「そうびを変える」から開く、ビルドを組む専用の画面。docs/ui_mock_build.html）
//   押す場所は3種類：
//     ① ビルドの札（上）＝切り替え。押す＝呼び出す、長押し＝名前・消す。右端の「保存」
//     ② 行（下）＝候補を選ぶ。押す＝見比べの候補、もう一度＝詳細（紙の「装備する」で付ける）。装備中の札を押す＝基準、もう一度＝詳細（「外す」）
//        ★ 2026-11-13 もう一度押して即装備だったのを、詳細を出してボタンで決める形に。枠がいっぱいなら基準（選んでいる札）と入れ替え
//     ③ 下の一段＝決める（全部外す／入れ替える・装備する・外す／閉じる）
//   タブで替わるのは「装備中」と「見比べ」の中身だけ（武器＝軌道の窓と基準VS候補、スキル＝ステージの並びとコスト、アクセサリ＝人相書きの差分）
//   一覧：同じ物は「×n」にまとめ、押すと1つずつ開く（武器は刻印、スキルは紋、アクセサリは Lv が違う）。★ 2026-11-14 スキル・アクセサリも開ける（前は「開く ▼」と出るのに開かなかった）
//   行には刻印の玉（メイン→サブ）と攻撃の回数。長押しで詳細（今の詳細の紙）
//   シーンの EquipmentPanel の古い中身は隠し、この画面をその上に組む
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class BuildScreen : MonoBehaviour
{
    public static BuildScreen Current => current != null && current.gameObject.activeInHierarchy ? current : null;
    static BuildScreen current;

    EquipmentPanelUI owner;
    bool built;
    float cmpT = 8f, cmpR = 8f;
    // ★ 2026-11-26 見比べの板は、行か装備中の札を押した時だけ出す（出ていない間は一覧が上まで広がる）。高さは種類ごと
    //   ★ 2026-11-27 下に「詳細・装備する／外す」の段（ActH）を足した。行を押す → この琥珀のボタン、の 2 手で付く
    static readonly float[] CmpH = { 260f + ActH, 366f + ActH, 300f + ActH };
    const float ActH = 84f;
    Button compareAction;
    readonly Dictionary<object, RectTransform> slotOf = new Dictionary<object, RectTransform>();
    static readonly Color BaseCol = new Color(0.95f, 0.78f, 0.32f), CandCol = new Color(0.45f, 0.80f, 0.98f);   // 基準＝金、候補＝青
    const float WinS = 244f;   // 武器の軌道の窓（前は 344）
    bool basePicked;           // 装備中の札を自分で押した
    bool cmpShown;
    bool ShowCompare => focused != null || basePicked;

    // 見比べの板の有る無しで、絞り込みの段と一覧の位置を決める。一覧の行が動いて見えないように、送りを同じだけずらす
    void Layout()
    {
        bool show = ShowCompare;
        float y = 72f + EqH + 8f + StatsH + 8f;
        compare.gameObject.SetActive(show);
        if (show) { HomeKit.Top(compare, y, CmpH[tab]); y += CmpH[tab] + 8f; }
        HomeKit.Top(chipRow, y, ChipRowH);
        HomeKit.Fill(listArea, 0f, y + ChipRowH + 8f, 0f, 0f);
        if (show != cmpShown && listContent != null)
        {
            float shift = (CmpH[tab] + 8f) * (show ? 1f : -1f);
            listContent.anchoredPosition = new Vector2(listContent.anchoredPosition.x, Mathf.Max(0f, listContent.anchoredPosition.y + shift));
        }
        cmpShown = show;
    }
    // ★ 2026-12-08 絞り込み・並びの札：58 → 84 の高さ、字 18 → 28（前は絵の上の札と同じ小ささで、押しにくく読みにくかった）
    const float ChipRowH = 84f, ChipFont = 28f;
    static Button TallChip(Button b) { if (b != null) HomeKit.Size(b, -1f, ChipRowH); return b; }
    const float SlotS = 150f;   // 装備中の枠（★ 2026-11-13 120→150）
    const float StatsH = 52f;   // ★ 2026-12-26 HP・MP・攻撃力（ホームから移した。変わるのは装備を替えた時なので）
    TextMeshProUGUI hpText, mpText, atkText;
    const float EqH = 12f + SlotS;   // ★ 2026-11-26 「装備中」の文字と数を無くした（数は種類の札へ）。前は 36 + SlotS

    // 横に送れる1列（ビルドの札・装備中・絞り込み）
    static RectTransform HScroll(RectTransform area, float h, float spacing, string name)
    {
        ScrollRect sr = area.gameObject.AddComponent<ScrollRect>();
        RectTransform vp = HomeKit.Rect(area, "Viewport");
        HomeKit.Fill(vp);
        vp.gameObject.AddComponent<RectMask2D>();
        Image vi = vp.gameObject.AddComponent<Image>(); vi.color = new Color(0f, 0f, 0f, 0f);
        RectTransform row = HomeKit.HRow(vp, h, spacing, TextAnchor.MiddleLeft, 0, 0, name);
        row.anchorMin = new Vector2(0f, 0f); row.anchorMax = new Vector2(0f, 1f); row.pivot = new Vector2(0f, 0.5f);
        row.offsetMin = row.offsetMax = Vector2.zero;
        ContentSizeFitter f = row.gameObject.AddComponent<ContentSizeFitter>();
        f.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        sr.viewport = vp; sr.content = row; sr.horizontal = true; sr.vertical = false;
        sr.movementType = ScrollRect.MovementType.Clamped;
        return row;
    }   // 見比べの表の上・右の余白（板の絵があれば縁の分広く）
    int tab;                 // 0 武器 1 スキル 2 アクセサリ
    HomeKit.Frame frame;
    RectTransform sheetRow, segRow, buildList, equipRow, compare, chipRow, listArea, listContent, modal;
    Button[] segs, sheetSegs;
    Button retryButton, backButton, buildButton, slotButton;
    GameObject slotMark;
    HomeKit.Frame buildSheet;
    // ★ 2026-11-26 装備の 3 枚（EquipSheets）：1 段目の「鍛える」（案内が指す）・「枠」（枠のレベルアップ）
    public Button StrengthenButton => sheetSegs != null && sheetSegs.Length > 1 ? sheetSegs[1] : null;
    public RectTransform SlotButton => slotButton != null ? (RectTransform)slotButton.transform : null;
    object focused, baseItem;
    // 絞り込み（2026-11-15）：強化の画面と同じ、条件をいくつも選ぶ紙（ItemSortBar.OpenSheet）。種類ごとに覚える
    readonly HashSet<string>[] picks = { new HashSet<string>(), new HashSet<string>(), new HashSet<string>() };
    int shownCount;          // 今の条件に合う数（紙の「n件を見る」）
    int sortMode;            // 0 火力順 1 入手順 2 レア度順
    const bool groupSame = true;   // 同じ物（Lvに関わらず）を1行にまとめる（★ 2026-11-26 切り替えのボタンを無くして、いつもオン）
    readonly HashSet<string> expanded = new HashSet<string>();
    readonly List<(RectTransform row, List<object> members, int col)> rows = new List<(RectTransform, List<object>, int)>();   // ★ 2026-11-13 行の升（札は見えた時に作る）。2026-11-28 1 段に 3 枚（col＝何枚目）
    const int Columns = 3;   // ★ 2026-11-28 一覧は 3 列の札（HomeCard）
    readonly List<(HomeRow.Info info, List<object> members)> pending = new List<(HomeRow.Info, List<object>)>();   // 段にまとめる前の札
    LazyGrid lazy;
    WeaponPreview preview;
    RectTransform ringLayer;
    SkillBarPreview skillPreview;

    static readonly string[] TabNames = { "武器", "スキル", "アクセサリ" };
    static readonly string[] SortNames = { "火力順", "入手順", "レア度順" };

    public Button WeaponTabButton => segs != null && segs.Length > 0 ? segs[0] : null;
    public Button SkillTabButton => segs != null && segs.Length > 1 ? segs[1] : null;
    public Button CloseButton => backButton;   // ★ 2026-11-26 ×と閉じるをやめて「戻る」1 つ
    public object Selected => focused ?? (basePicked ? baseItem : null);   // ★ 2026-12-08 「鍛える」へ持っていく物
    public bool IsPicked(object o) => o != null && (baseItem == o || focused == o);   // 行を1回押して選んである
    // ★ 2026-11-05 付け外しの直後は行の並びを変えない（装備した物が瞬時に「装備中」へ飛んで見づらかった）。
    //   開く・タブ・絞り込み・並び替え・まとめ・全部外す で並べ直す（frozen を捨てる）
    List<(int section, List<object> members)> frozen;
    public int Tab => tab;

    // ★ 2026-12-08 指で運ぶ（EquipDrag）：上の枠の段・枠の札・置いた時に光る縁
    RectTransform eqArea;
    readonly List<(RectTransform rt, object item)> slotHolders = new List<(RectTransform, object)>();
    Image stripGlow, listGlow;
    RectTransform hoverSlot;
    // ★ 2026-12-08 まとめを開いた中身の段（開く・閉じる時に高さを動かす）
    readonly Dictionary<string, List<RectTransform>> groupSlots = new Dictionary<string, List<RectTransform>>();
    string flushGroup; bool flushGrow, collapsing;
    const float GrowDur = 0.28f, ShrinkDur = 0.22f;

    public static void Open(EquipmentPanelUI owner)
    {
        if (owner == null || owner.equipmentPanel == null) return;
        BuildScreen s = owner.equipmentPanel.GetComponent<BuildScreen>();
        if (s == null) s = owner.equipmentPanel.AddComponent<BuildScreen>();
        s.owner = owner;
        current = s;
        owner.equipmentPanel.SetActive(true);
        if (!s.built) s.Build();
        if (s.retryButton != null) s.retryButton.gameObject.SetActive(false);   // 「もう一度」は負けた画面から来た時だけ（ShowRetry）
        s.SetFooter(false);
        s.tab = Mathf.Clamp(EquipSheets.Kind, 0, 2); s.focused = null; s.baseItem = null; s.frozen = null;
        s.BuildTop();
        s.Refresh();
    }

    void OnDisable()
    {
        ClearSeenNew();   // ★ 2026-12-07 閉じたら、見せた NEW を消す
        collapsing = false;   // 閉じる途中で画面を離れた時（動きは止まるので、並びは開いた時に作り直す）
        DragClear();
        if (preview != null) { Destroy(preview.gameObject); preview = null; }
        if (modal != null) HomeKit.Clear(modal);
        ItemSortBar.CloseSheet();
    }

    void Build()
    {
        built = true;
        RectTransform panel = (RectTransform)transform;
        // 古い中身を隠す
        for (int i = 0; i < panel.childCount; i++) panel.GetChild(i).gameObject.SetActive(false);
        Image sheet = UITheme.MakePanel(gameObject, UITheme.Panel);
        bool sheetArt = BuildArt.Apply(sheet, "build_sheet", 1f, new Vector4(60f, 60f, 60f, 60f));   // ★ 2026-11-04 台帳の紙の絵

        // ★ 2026-11-26 装備の 3 枚：1 段目＝戻る＋枚の切り替え（EquipSheets）、2 段目＝種類＋「ビルド ＞」
        frame = HomeKit.MakeFrame(panel, "", null, true, "Build");
        frame.title.gameObject.SetActive(false); frame.sub.gameObject.SetActive(false);
        sheetRow = HomeKit.Rect(frame.header, "SheetRow");
        HomeKit.Fill(sheetRow, 0f, 6f, 0f, 10f);
        if (sheetArt) HomeKit.Fill(frame.root, 14f, 16f, 14f, 8f);   // 紙の焦げた縁と飾りの内側に
        RectTransform body = frame.body;

        segRow = HomeKit.Rect(body, "SegRow");
        HomeKit.Top(segRow, 0f, 64f, 0f, 198f);
        buildButton = HomeKit.Button(body, "ビルド ＞", HomeKit.Btn.Normal, OpenBuildSheet, 28f, "BuildButton");
        HomeKit.TR((RectTransform)buildButton.transform, 0f, 0f, 190f, 64f);

        // 装備中（横に送れる。枠は 150）＋右に「枠」（枠のレベルアップ）
        Image eqBg = HomeKit.Box(body, HomeKit.Paper2, "EquippedBg");
        HomeKit.Top(eqBg.rectTransform, 72f, EqH);
        eqArea = eqBg.rectTransform;
        RectTransform eqScroll = HomeKit.Rect(eqBg.transform, "Scroll");
        HomeKit.Fill(eqScroll, 10f, 6f, 132f, 6f);
        equipRow = HScroll(eqScroll, SlotS, 10f, "Slots");
        slotButton = HomeKit.Button(eqBg.transform, "枠", HomeKit.Btn.Gold, OpenSlotLevels, 34f, "SlotLevelButton");
        HomeKit.TR((RectTransform)slotButton.transform, 10f, 16f, 112f, SlotS - 20f);
        slotMark = EquipSheets.Mark(slotButton.transform, null);

        // 今の強さ
        RectTransform stats = HomeKit.Rect(body, "Stats");
        HomeKit.Top(stats, 72f + EqH + 8f, StatsH);
        hpText = Stat(stats, 0, "HP", HomeKit.HpCol);
        mpText = Stat(stats, 1, "MP", HomeKit.MpCol);
        atkText = Stat(stats, 2, "攻撃力", HomeKit.Atk);

        // 見比べ
        compare = HomeKit.Rect(body, "Compare");
        HomeKit.Top(compare, 72f + EqH + 8f + StatsH + 8f, CmpH[0]);
        Image cmpBg = HomeKit.Box(compare, HomeKit.Paper2, "Bg");
        HomeKit.Fill(cmpBg.rectTransform);
        if (BuildArt.Apply(cmpBg, "compare_board", 1f, new Vector4(40f, 40f, 40f, 40f))) { cmpT = 30f; cmpR = 34f; }   // 木の縁の板

        // 絞り込み・並び
        chipRow = HomeKit.Rect(body, "Chips");

        // 一覧
        listArea = HomeKit.Rect(body, "ListArea");
        Layout();
        Image back = HomeKit.Box(listArea, HomeKit.Paper2, "Back");
        HomeKit.Fill(back.rectTransform);
        ScrollRect scroll = HomeKit.Scroll(listArea, out listContent, 6f, 8);
        HomeKit.Fill((RectTransform)scroll.transform);

        // ★ 2026-11-26 下の一段は「もう一度」（負けた画面から来た時）だけ。全部外すは絞り込みの段へ、鍛えるは 1 段目へ
        modal = HomeKit.Rect(panel, "BuildModal");
        HomeKit.Fill(modal);
        modal.SetAsLastSibling();
    }

    // ★ 2026-11-19 負けた画面の「装備」から来た時：装備を変えて、そのまま同じステージへ（docs/ADVICE_SESSION_FEEDBACK.md §6）
    public void ShowRetry(StageData stage)
    {
        if (stage == null) return;
        ShowGo("もう一度", () => StageInfo.Launch(stage));
    }

    // ★ 2026-12-07 下の一段に「行く」ボタン（負けた画面から＝「もう一度」、ステージの詳細の「装備」から＝「挑戦する」）。
    //   装備を変えたら、詳細へ戻らずにそのまま出発できる（戻る → 挑戦する の 2 回が 1 回になる）
    public void ShowGo(string label, UnityEngine.Events.UnityAction go)
    {
        if (go == null || frame == null || frame.footer == null) return;
        SetFooter(true);
        if (retryButton == null) retryButton = HomeKit.FooterButton(frame.footer, label, true, null);
        TMPro.TextMeshProUGUI t = retryButton.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
        if (t != null) t.text = label;
        retryButton.onClick.RemoveAllListeners();
        retryButton.onClick.AddListener(go);
        retryButton.gameObject.SetActive(true);
    }

    // 下の一段（「もう一度」がある時だけ場所を取る）
    void SetFooter(bool on)
    {
        if (frame == null || frame.footer == null) return;
        frame.footer.gameObject.SetActive(on);
        frame.body.offsetMin = new Vector2(HomeKit.Side, on ? HomeKit.FooterH + 12f : 8f);
    }

    // 枠のレベルアップ（前は強化の画面の下の帯にあった）
    public void OpenSlotLevels()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        Transform root = canvas != null ? canvas.rootCanvas.transform : transform;
        SlotLevelDialog.Open(root, tab, Refresh);
    }

    void Close()
    {
        if (modal != null) HomeKit.Clear(modal);
        if (owner != null) owner.ClosePanel();
        else gameObject.SetActive(false);
    }

    // ★ 2026-12-07 外からその物を選んだ状態で開く（店の「装備 ＞」）。付けていない物は見比べの板に「装備する」が出る
    public void Pick(object o)
    {
        if (o == null) return;
        if (HomeKinds.EquippedOf(o)) { baseItem = o; focused = null; basePicked = true; }
        else
        {
            focused = o;
            if (o is InventoryItem w && SlotsFull() && !basePicked) baseItem = SwapPartner(w) ?? baseItem;
        }
        Refresh();
    }

    // ★ 2026-12-26 入れ替える相手：同じ役（攻め／守り）で、近い・遠いも同じ物を先に。その中で、替えるといちばん強くなる物
    static InventoryItem SwapPartner(InventoryItem w)
    {
        List<InventoryItem> all = InventoryManager.Instance.WeaponInventory.FindAll(x => x != null && x.weaponData != null);
        InventoryItem best = null;
        float top = float.MinValue;
        foreach (InventoryItem e in all)
        {
            if (!e.isEquipped || HomeKinds.IsGuard(e) != HomeKinds.IsGuard(w)) continue;
            float gain = SwapGain(all, w, e) + (HomeKinds.IsMelee(e) == HomeKinds.IsMelee(w) ? 100000f : 0f);
            if (gain > top) { top = gain; best = e; }
        }
        return best;
    }

    public void ShowKind(int t) { if (t != tab) SetTab(t); }   // 案内（FeatureGuide）が種類を合わせる
    void SetTab(int t)
    {
        ClearSeenNew();
        tab = t; EquipSheets.Kind = t; focused = null; baseItem = null; frozen = null; basePicked = false;
        BuildTop();
        Refresh();
    }

    // ━━━ 上の枠（タブごと）━━━
    void BuildTop()
    {
        HomeKit.Clear(segRow);
        segs = HomeKit.Segments(segRow, TabNames, tab, SetTab, 64f, 30f);
        HomeKit.Fill((RectTransform)segs[0].transform.parent);
        for (int i = 0; i < segs.Length; i++)   // 栞の絵（選んでいる＝赤い革）
            Skin(segs[i], i == tab ? "tab_on" : "tab_off", i == tab ? new Vector4(70f, 10f, 20f, 10f) : new Vector4(40f, 10f, 40f, 10f), HomeKit.Ink, i == tab ? 40f : 14f, 14f);
        if (preview != null) { Destroy(preview.gameObject); preview = null; }
        skillPreview = null; ringLayer = null;
        for (int i = compare.childCount - 1; i >= 1; i--) { GameObject g = compare.GetChild(i).gameObject; g.SetActive(false); Destroy(g); }
        if (tab == 0)
        {
            Image win = HomeKit.Box(compare, HomeKit.Window, "Window", true);
            HomeKit.TL(win.rectTransform, 8f, 8f, WinS, WinS);
            float pad = BuildArt.Apply(win, "orbit_window", 1f, new Vector4(44f, 44f, 44f, 44f)) ? 24f : 4f;   // 金の角の額
            preview = WeaponPreview.Attach(win.rectTransform, pad);
            ringLayer = HomeKit.Rect(win.transform, "Rings");
            HomeKit.Fill(ringLayer, pad, pad, pad, pad);
        }
        else if (tab == 1)
        {
            Image win = HomeKit.Box(compare, HomeKit.Window, "Window", true);
            HomeKit.Top(win.rectTransform, 8f, 220f, 8f, 8f);
            RectTransform inner = win.rectTransform;
            if (BuildArt.Apply(win, "orbit_window", 1f, new Vector4(44f, 44f, 44f, 44f)))
            {
                inner = HomeKit.Rect(win.transform, "Inner");
                HomeKit.Fill(inner, 20f, 20f, 20f, 20f);
            }
            skillPreview = SkillBarPreview.Attach(inner);
        }
    }

    static TextMeshProUGUI Stat(RectTransform row, int index, string label, Color color)
    {
        Image chip = HomeKit.Box(row, HomeKit.Paper2, "Stat_" + label);
        RectTransform rt = chip.rectTransform;
        rt.anchorMin = new Vector2(index / 3f, 0f); rt.anchorMax = new Vector2((index + 1) / 3f, 1f);
        rt.offsetMin = new Vector2(index == 0 ? 0f : 4f, 0f); rt.offsetMax = new Vector2(index == 2 ? 0f : -4f, 0f);
        TextMeshProUGUI name = HomeKit.Text(chip.transform, label, 26f, color, TextAlignmentOptions.Left, "Name", true);
        HomeKit.Fill(name.rectTransform, 16f, 0f, 8f, 0f);
        TextMeshProUGUI value = HomeKit.Text(chip.transform, "", 32f, HomeKit.Ink, TextAlignmentOptions.Right, "Value", true);
        HomeKit.Fill(value.rectTransform, 8f, 0f, 16f, 0f);
        return value;
    }

    // ━━━ 描き直す ━━━
    public void Refresh()
    {
        if (!built) return;
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null) return;
        if (baseItem != null && !HomeKinds.EquippedOf(baseItem)) baseItem = null;
        if (baseItem == null) baseItem = FirstEquipped();
        if (focused != null && (HomeKinds.EquippedOf(focused) || !StillOwned(focused))) { if (HomeKinds.EquippedOf(focused)) baseItem = focused; focused = null; }
        if (baseItem == null) basePicked = false;
        Layout();
        hpText.text = $"{HomeKinds.PlayerMaxHp():0}";
        mpText.text = $"{HomeKinds.PlayerMaxMp():0}";
        atkText.text = $"+{AttackPowerCalc.BonusRate() * 100f:0}%";
        RefreshTabCounts();
        EquipSheets.BuildRow(sheetRow, 0, Close, out backButton, out sheetSegs);
        backButton.name = "CloseButton";
        if (slotMark != null) slotMark.SetActive(SlotLevels.AnyCanLevelUp((SlotLevels.Kind)tab));
        if (slotButton != null)
        {
            TextMeshProUGUI st = slotButton.GetComponentInChildren<TextMeshProUGUI>();
            if (st != null) { st.richText = true; st.text = $"枠\n<size=70%>Lv{SlotLevels.Get((SlotLevels.Kind)tab)}</size>"; }   // ★ 2026-12-08 今の種類の枠のレベル
        }
        RefreshBuilds();
        RefreshEquipped();
        RefreshCompare();
        RefreshChips();
        RefreshList();
        if (skillPreview != null && isActiveAndEnabled) StartCoroutine(RefreshSkillPreviewLater());
    }

    // 窓の大きさが決まった次のフレームで、ステージの並びを描く
    System.Collections.IEnumerator RefreshSkillPreviewLater()
    {
        yield return null;
        if (skillPreview != null) skillPreview.Refresh();
    }

    static bool StillOwned(object o)
    {
        InventoryManager inv = InventoryManager.Instance;
        return o is InventoryItem w ? inv.WeaponInventory.Contains(w) : o is SkillInventoryItem s ? inv.SkillInventory.Contains(s) : o is AccessoryInventoryItem a && inv.AccessoryInventory.Contains(a);
    }

    // ★ 2026-11-26 種類の札に数を入れる（「武器 3/4」「スキル 12/20」＝コスト「アクセサリ 2/3」）
    void RefreshTabCounts()
    {
        if (segs == null) return;
        InventoryManager inv = InventoryManager.Instance;
        int acc = 0; foreach (AccessoryInventoryItem a in inv.AccessoryInventory) if (a.isEquipped) acc++;
        string[] counts =
        {
            $"{inv.GetEquippedWeapons().Count}/{GameManager.WeaponEquipSlots}",
            $"{HomeKinds.SkillCostUsed()}/{HomeKinds.SkillCostMax()}",
            $"{acc}/{(GameManager.Instance != null ? GameManager.Instance.maxAccessorySlots : 3)}",
        };
        for (int i = 0; i < segs.Length && i < counts.Length; i++)
        {
            TextMeshProUGUI t = segs[i] != null ? segs[i].GetComponentInChildren<TextMeshProUGUI>(true) : null;
            if (t == null) continue;
            t.text = $"{TabNames[i]} <size=75%>{counts[i]}</size>";
            t.enableAutoSizing = true; t.fontSizeMin = 18f; t.fontSizeMax = UITheme.Readable(30f);
            t.textWrappingMode = TextWrappingModes.NoWrap;
        }
    }

    object FirstEquipped()
    {
        InventoryManager inv = InventoryManager.Instance;
        if (tab == 0) { foreach (InventoryItem w in inv.WeaponInventory) if (w.isEquipped) return w; }
        else if (tab == 1) { SkillInventoryItem best = null; foreach (SkillInventoryItem s in inv.SkillInventory) if (s.isEquipped && (best == null || s.equipOrder < best.equipOrder)) best = s; return best; }
        else { foreach (AccessoryInventoryItem a in inv.AccessoryInventory) if (a.isEquipped) return a; }
        return null;
    }

    // ─── ビルドの札 ───
    void RefreshBuilds()
    {
        if (buildList == null) return;   // 紙（OpenBuildSheet）が開いている時だけ
        HomeKit.Clear(buildList);
        int using_ = CurrentBuildSlot();
        for (int i = 0; i < SavedBuilds.Slots; i++)
        {
            int slot = i;
            SavedBuilds.Build b = SavedBuilds.Get(i);
            bool empty = b == null || b.IsEmpty;
            HomeRow.Make(buildList, new HomeRow.Info
            {
                name = empty ? $"{i + 1}　空き" : $"{i + 1}　{b.name}", unknown = true,
                note = empty ? "" : $"武器 {b.weapons.Count}・スキル {b.skills.Count}・アクセ {b.accessories.Count}",
                value = using_ == i ? "使用中" : "", dim = empty, selected = using_ == i,
                onTap = () => { if (empty) OpenSaveSheet(); else OpenBuildMenu(slot); },
            });
        }
    }

    // ★ 2026-11-26 ビルドの紙（2 段目の「ビルド ＞」）：札 1〜6（押す＝呼び出す・名前・消す）と「保存」
    void OpenBuildSheet()
    {
        HomeKit.Frame f = HomeKit.Sheet(modal, "ビルド", 0.62f, () => { buildList = null; buildSheet = null; }, true, "BuildSheet");
        ScrollRect sc = HomeKit.Scroll(f.body, out buildList, 6f, 4);
        HomeKit.Fill((RectTransform)sc.transform);
        HomeKit.FooterButton(f.footer, "全部外す", false, ClearAll).name = "ClearAllButton";   // ★ 2026-11-26 一覧の上の帯から移した（今の種類を全部外す）
        Button save = HomeKit.FooterButton(f.footer, "保存", true, OpenSaveSheet);
        save.name = "SaveButton";
        buildSheet = f;
        RefreshBuilds();
    }

    // 今の装備と同じ中身の枠（無ければ -1）
    int CurrentBuildSlot()
    {
        InventoryManager inv = InventoryManager.Instance;
        HashSet<string> w = new HashSet<string>(), a = new HashSet<string>();
        List<SkillInventoryItem> sk = new List<SkillInventoryItem>();
        foreach (InventoryItem i in inv.WeaponInventory) if (i.isEquipped) w.Add(i.uniqueId);
        foreach (AccessoryInventoryItem i in inv.AccessoryInventory) if (i.isEquipped) a.Add(i.uniqueId);
        foreach (SkillInventoryItem i in inv.SkillInventory) if (i.isEquipped) sk.Add(i);
        sk.Sort((x, y) => x.equipOrder.CompareTo(y.equipOrder));
        for (int s = 0; s < SavedBuilds.Slots; s++)
        {
            SavedBuilds.Build b = SavedBuilds.Get(s);
            if (b == null || b.IsEmpty) continue;
            if (!w.SetEquals(b.weapons) || !a.SetEquals(b.accessories) || sk.Count != b.skills.Count) continue;
            bool same = true;
            for (int i = 0; i < sk.Count; i++) if (sk[i].uniqueId != b.skills[i]) { same = false; break; }
            if (same) return s;
        }
        return -1;
    }

    void TapBuild(int slot)
    {
        SavedBuilds.Build b = SavedBuilds.Get(slot);
        if (b == null || b.IsEmpty) { OpenSaveSheet(); return; }
        HomeKit.Confirm(modal, $"「{b.name}」を呼び出す？", "", "呼び出す", () =>
        {
            int skipped = SavedBuilds.Apply(slot);
            focused = null; baseItem = null;
            HomeKit.Toast(skipped > 0 ? $"「{b.name}」にした（{skipped}個は付けられなかった）" : $"「{b.name}」にした");
            HomeKit.CloseSheet(buildSheet);
            Refresh();
        });
    }

    void OpenSaveSheet()
    {
        HomeKit.Frame f = HomeKit.Sheet(modal, "今の装備を保存する枠", 0.62f, null, false, "SaveSheet");
        f.sub.text = "";
        ScrollRect sc = HomeKit.Scroll(f.body, out RectTransform content, 6f, 4);
        HomeKit.Fill((RectTransform)sc.transform);
        for (int i = 0; i < SavedBuilds.Slots; i++)
        {
            int slot = i;
            SavedBuilds.Build b = SavedBuilds.Get(i);
            bool empty = b == null || b.IsEmpty;
            HomeRow.Make(content, new HomeRow.Info
            {
                name = empty ? $"{i + 1}　空き" : $"{i + 1}　{b.name}", unknown = true,
                note = empty ? "" : $"武器 {b.weapons.Count}・スキル {b.skills.Count}・アクセ {b.accessories.Count}",
                value = empty ? "保存" : "上書き", dim = false,
                onTap = () =>
                {
                    if (empty) { SavedBuilds.SaveCurrent(slot); HomeKit.CloseSheet(f); HomeKit.Toast($"ビルド{slot + 1}に保存した"); Refresh(); }
                    else HomeKit.Confirm(modal, $"「{b.name}」に上書き？", "前の中身は消える", "上書きする", () => { SavedBuilds.SaveCurrent(slot); HomeKit.CloseSheet(f); HomeKit.Toast($"「{b.name}」に上書きした"); Refresh(); }, "やめる", true);
                },
            });
        }
    }

    // 札を押す：呼び出す・名前を書き換える・消す
    void OpenBuildMenu(int slot)
    {
        SavedBuilds.Build b = SavedBuilds.Get(slot);
        if (b == null || b.IsEmpty) { OpenSaveSheet(); return; }
        HomeKit.Frame f = HomeKit.Sheet(modal, $"ビルド{slot + 1}", 0.42f, null, true, "BuildMenu");
        RectTransform list = HomeKit.VList(f.body, 8f, 0, "Lines");
        HomeKit.Fill(list);
        HomeKit.Paragraph(list, "名前（押して書き換え）", 20f, HomeKit.Sub);
        Image box = HomeKit.Box(list, HomeKit.Card, "NameBox", true);
        HomeKit.Size(box, -1f, 70f);
        TMP_InputField input = box.gameObject.AddComponent<TMP_InputField>();
        RectTransform area = HomeKit.Rect(box.transform, "TextArea");
        HomeKit.Fill(area, 14f, 6f, 14f, 6f);
        area.gameObject.AddComponent<RectMask2D>();
        TextMeshProUGUI text = HomeKit.Text(area, b.name, 28f, HomeKit.Ink, TextAlignmentOptions.MidlineLeft, "Text");
        HomeKit.Fill(text.rectTransform);
        input.textViewport = area; input.textComponent = text; input.text = b.name; input.characterLimit = 12;
        HomeKit.KV(list, "中身", $"武器 {b.weapons.Count}・スキル {b.skills.Count}・アクセ {b.accessories.Count}");
        HomeKit.FooterButton(f.footer, "消す", false, () => HomeKit.Confirm(modal, $"「{b.name}」を消す？", "元に戻せない", "消す", () => { SavedBuilds.Delete(slot); HomeKit.CloseSheet(f); Refresh(); }, "やめる", true));
        HomeKit.FooterButton(f.footer, "名前を変える", false, () => { SavedBuilds.Rename(slot, input.text); HomeKit.CloseSheet(f); Refresh(); });
        HomeKit.FooterButton(f.footer, "呼び出す", true, () => { HomeKit.CloseSheet(f); TapBuild(slot); });
    }

    // ─── 装備中の札 ───
    void RefreshEquipped()
    {
        HomeKit.Clear(equipRow);
        slotOf.Clear();
        slotHolders.Clear(); hoverSlot = null;
        InventoryManager inv = InventoryManager.Instance;
        List<object> eq = new List<object>();
        int max = 0;
        if (tab == 0) { foreach (InventoryItem w in inv.WeaponInventory) if (w.isEquipped && w.weaponData != null) eq.Add(w); max = GameManager.WeaponEquipSlots; }
        else if (tab == 1)
        {
            List<SkillInventoryItem> sk = new List<SkillInventoryItem>();
            foreach (SkillInventoryItem s in inv.SkillInventory) if (s.isEquipped && s.skillData != null) sk.Add(s);
            sk.Sort((x, y) => x.equipOrder.CompareTo(y.equipOrder));
            foreach (SkillInventoryItem s in sk) eq.Add(s);
        }
        else { foreach (AccessoryInventoryItem a in inv.AccessoryInventory) if (a.isEquipped && a.accessoryData != null) eq.Add(a); max = GameManager.Instance != null ? GameManager.Instance.maxAccessorySlots : 3; }

        foreach (object o in eq)
        {
            object it = o;
            bool auto = o is SkillInventoryItem s2 && SkillSlotManager.IsAutoOrPassive(s2.skillData);
            Image holder = HomeKit.Box(equipRow, new Color(0f, 0f, 0f, 0f), "Slot", true);
            HomeKit.Size(holder, auto ? SlotS * 0.75f : SlotS, SlotS);
            bool slotArt = BuildArt.Apply(holder, o == baseItem ? "slot_base" : "slot_frame", 1f, new Vector4(16f, 16f, 16f, 16f));   // 枠の絵（基準＝金）
            float sp = slotArt ? 9f : 0f;
            RectTransform fr = HomeKit.IconFrame(holder.transform, HomeKinds.IconOf(o), HomeKinds.RarityOf(o), auto ? SlotS * 0.75f : SlotS, HomeKinds.LevelOf(o));
            HomeKit.Fill(fr, sp, (auto ? 15f : 0f) + sp, sp, (auto ? 15f : 0f) + sp);
            slotOf[o] = fr;
            if (o == baseItem)
            {
                // ★ 2026-11-13 選んでいる札：金の輪が脈打って光り、下に「選択中」の札（色が違うだけでは意味が分からなかった）
                Image glow = HomeKit.Outline(holder.transform, HomeKit.Gold, "Glow", true);
                glow.rectTransform.offsetMin = new Vector2(-6f, -6f); glow.rectTransform.offsetMax = new Vector2(6f, 6f);
                glow.gameObject.AddComponent<SlotGlowPulse>();
                Image tag = HomeKit.Box(holder.transform, HomeKit.Gold, "BaseTag");
                RectTransform tr = tag.rectTransform;
                tr.anchorMin = new Vector2(0.5f, 0f); tr.anchorMax = new Vector2(0.5f, 0f); tr.pivot = new Vector2(0.5f, 0f);
                tr.anchoredPosition = new Vector2(0f, sp - 4f); tr.sizeDelta = new Vector2(96f, 26f);
                TextMeshProUGUI tt = HomeKit.Text(tag.transform, SlotsFull() ? "入れ替え相手" : "選択中", 15f, HomeKit.Ink, TextAlignmentOptions.Center, "T", true);
                HomeKit.Fill(tt.rectTransform);
            }
            // ★ 2026-12-08 枠のレベルは種類ごとに 1 つになったので、札ごとの「枠Lv」と赤い印はやめた（「枠」のボタンに Lv を出す）
            Button b = holder.gameObject.AddComponent<Button>(); b.targetGraphic = holder; b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => TapRow(it));
            // ★ 2026-12-08 長押し（浮かせて離す）＝詳細、縦に引くとすぐ浮いて運べる（下の一覧で離す＝外す、スキルは別の枠で離す＝並べ替え）
            Hook(EquipDrag.Attach(holder.gameObject, it)).liftOnVertical = true;
            slotHolders.Add(((RectTransform)holder.transform, it));
        }
        for (int i = eq.Count; i < max; i++)
        {
            Image e = HomeKit.Box(equipRow, new Color(0f, 0f, 0f, 0.08f), "Empty");
            HomeKit.Size(e, SlotS, SlotS);
            if (!BuildArt.Apply(e, "slot_empty", 1f, new Vector4(16f, 16f, 16f, 16f))) HomeKit.Outline(e.transform, HomeKit.Line, "Edge");
            TextMeshProUGUI t = HomeKit.Text(e.transform, "空き", 18f, HomeKit.Sub, TextAlignmentOptions.Center, "T"); HomeKit.Fill(t.rectTransform);
            slotHolders.Add((e.rectTransform, null));
        }
    }

    // ─── 見比べ ───
    void RefreshCompare()
    {
        for (int i = compare.childCount - 1; i >= 0; i--)
        {
            Transform c = compare.GetChild(i);
            if (c.name == "Bg" || c.name == "Window") continue;
            c.gameObject.SetActive(false); Destroy(c.gameObject);
        }
        if (tab == 0) CompareWeapon();
        else if (tab == 1) CompareSkill();
        else CompareAccessory();
        CompareAction();
    }

    // ★ 2026-11-27 見比べの板の下の段：左＝どれを付けるか（入れ替えなら「今の物 → 候補」）、右＝「詳細」と琥珀の「装備する／外す」
    void CompareAction()
    {
        compareAction = null;
        object o = focused ?? (basePicked ? baseItem : null);
        if (o == null) return;
        RectTransform bar = HomeKit.Rect(compare, "Action");
        HomeKit.Bottom(bar, 8f, ActH - 12f, 8f, 8f);
        Image line = HomeKit.Flat(bar, new Color(HomeKit.Line.r, HomeKit.Line.g, HomeKit.Line.b, 0.6f), "Line");
        HomeKit.Top(line.rectTransform, -4f, 2f);
        bool eq = HomeKinds.EquippedOf(o);
        bool swap = !eq && !(o is SkillInventoryItem) && SlotsFull() && baseItem != null;
        string who = swap ? $"<color=#{HomeKit.Hex(BaseCol)}>{HomeKinds.NameOf(baseItem)}</color> → <color=#{HomeKit.Hex(CandCol)}>{HomeKinds.NameOf(o)}</color>"
                          : $"<color=#{HomeKit.Hex(eq ? BaseCol : CandCol)}>{HomeKinds.NameOf(o)}</color>";
        TextMeshProUGUI wt = HomeKit.Text(bar, who, 26f, HomeKit.Ink, TextAlignmentOptions.MidlineLeft, "Who", true);
        HomeKit.Fill(wt.rectTransform, 8f, 0f, 430f, 0f);
        wt.enableAutoSizing = true; wt.fontSizeMin = 18f; wt.fontSizeMax = UITheme.Readable(26f); wt.overflowMode = TextOverflowModes.Ellipsis;
        object it = o;
        Button act = HomeKit.Button(bar, eq ? "外す" : swap ? "入れ替える" : "装備する", eq ? HomeKit.Btn.Normal : HomeKit.Btn.Primary, () => Toggle(it), 30f, "CompareAction");
        HomeKit.TR((RectTransform)act.transform, 0f, 4f, 260f, ActH - 20f);
        Button det = HomeKit.Button(bar, "詳細", HomeKit.Btn.Ghost, () => OpenDetail(it), 26f, "CompareDetail");
        HomeKit.TR((RectTransform)det.transform, 270f, 4f, 150f, ActH - 20f);
        compareAction = act;
    }

    // 案内（チュートリアル）が指す：その物の「装備する／外す」が見比べの板に出ていれば、そのボタン
    public RectTransform CompareActionFor(object item)
    {
        if (compareAction == null || !compareAction.gameObject.activeInHierarchy) return null;
        object o = focused ?? (basePicked ? baseItem : null);
        return item == null || ReferenceEquals(o, item) ? (RectTransform)compareAction.transform : null;
    }

    // 刻印の段（玉と名前）。mark＝誰の物か（金＝基準、青＝候補）
    void GemLine(RectTransform list, InventoryItem w, Color mark, float h)
    {
        RectTransform row = HomeKit.HRow(list, h, 6f, TextAnchor.MiddleLeft, 0, 0, "Gems");
        HomeKit.Size(row, -1f, h);
        Image m = HomeKit.Flat(row, mark, "Mark"); HomeKit.Size(m, 6f, h - 10f);
        if (w == null) return;
        HomeKinds.Badge[] gems = HomeKinds.WeaponGems(w);
        if (gems.Length == 0) { TextMeshProUGUI none = HomeKit.Text(row, "刻印なし", 20f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "None"); HomeKit.Size(none, 120f, h); return; }
        foreach (HomeKinds.Badge g in gems)
        {
            bool faint = g.color.a < 0.99f && !string.IsNullOrEmpty(g.ch);   // まだ開いていない枠
            if (g.icon != null)
            {
                Image pic = HomeKit.Picture(row, g.icon, "Gem"); HomeKit.Size(pic, h - 4f, h - 4f);
                pic.color = new Color(1f, 1f, 1f, faint ? 0.4f : 1f);
                if (!string.IsNullOrEmpty(g.tip)) { pic.raycastTarget = true; LongPressTip.Add(pic, () => g.tip); }
            }
            string n = string.IsNullOrEmpty(g.name) ? "空き" : g.name;
            TextMeshProUGUI nt = HomeKit.Text(row, n, 22f, string.IsNullOrEmpty(g.name) || faint ? HomeKit.Sub : HomeKit.Ink, TextAlignmentOptions.MidlineLeft, "Name");
            HomeKit.Size(nt, nt.GetPreferredValues(n).x + 10f, h);
        }
    }

    RectTransform Table(RectTransform parent, float l, float t, float r, float b)
    {
        RectTransform list = HomeKit.VList(parent, 2f, 0, "Table");
        list.anchorMin = new Vector2(0f, 1f); list.anchorMax = new Vector2(1f, 1f); list.pivot = new Vector2(0.5f, 1f);
        list.offsetMin = new Vector2(l, 0f); list.offsetMax = new Vector2(-r, -t);
        return list;
    }

    void Row3(RectTransform list, string k, string a, string b, float h = 40f, bool head = false)
    {
        RectTransform rt = HomeKit.Rect(list, "R_" + k);
        HomeKit.Size(rt, -1f, h);
        TextMeshProUGUI kt = HomeKit.Text(rt, k, head ? 20f : 24f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "K");
        kt.rectTransform.anchorMin = new Vector2(0f, 0f); kt.rectTransform.anchorMax = new Vector2(0.2f, 1f); kt.rectTransform.offsetMin = kt.rectTransform.offsetMax = Vector2.zero;
        TextMeshProUGUI at = HomeKit.Text(rt, a, head ? 22f : 28f, head ? BaseCol : HomeKit.Ink, TextAlignmentOptions.MidlineRight, "A", head);
        at.enableAutoSizing = true; at.fontSizeMin = 16f; at.fontSizeMax = head ? 22f : 28f;
        at.rectTransform.anchorMin = new Vector2(0.2f, 0f); at.rectTransform.anchorMax = new Vector2(0.58f, 1f); at.rectTransform.offsetMin = at.rectTransform.offsetMax = Vector2.zero;
        TextMeshProUGUI bt = HomeKit.Text(rt, b, head ? 22f : 28f, head ? CandCol : HomeKit.Ink, TextAlignmentOptions.MidlineRight, "B", head);
        bt.enableAutoSizing = true; bt.fontSizeMin = 16f; bt.fontSizeMax = head ? 22f : 28f;
        bt.rectTransform.anchorMin = new Vector2(0.58f, 0f); bt.rectTransform.anchorMax = new Vector2(1f, 1f); bt.rectTransform.offsetMin = bt.rectTransform.offsetMax = Vector2.zero;
        if (!head) { Image line = HomeKit.Flat(rt, new Color(HomeKit.Line.r, HomeKit.Line.g, HomeKit.Line.b, 0.35f), "Line"); HomeKit.Bottom(line.rectTransform, 0f, 1f); }
    }

    void CompareWeapon()
    {
        InventoryItem b = baseItem as InventoryItem, c = focused as InventoryItem;
        RectTransform list = Table(compare, WinS + 18f, cmpT, cmpR, 8f);
        Row3(list, "", b != null ? b.weaponData.weaponName : "—", c != null ? c.weaponData.weaponName : "—", 34f, true);
        {
            string F(InventoryItem w) => w == null ? "—" : HomeKinds.IsGuard(w) ? $"守 {HomeKinds.WeaponGuard(w):0}" : $"{WeaponValue(w):0}";   // ★ 2026-12-08 入れ替えた時の値
            string D(float x, string unit = "", string fmt = "0") => b != null && c != null ? " " + HomeKit.Diff(x, unit, fmt) : "";
            Row3(list, "火力", F(b) + (b != null ? " " + HomeKinds.WeaponHits(b.weaponData) : ""), F(c) + (c != null ? " " + HomeKinds.WeaponHits(c.weaponData) : "") + (b != null && c != null && HomeKinds.IsGuard(b) == HomeKinds.IsGuard(c) ? D(GainOver(c, b)) : ""));
            Row3(list, "軌道", b != null ? $"{b.weaponData.defaultRadius:0.0}→{b.weaponData.altRadius:0.0}" : "—", c != null ? $"{c.weaponData.defaultRadius:0.0}→{c.weaponData.altRadius:0.0}" + D(c.weaponData.defaultRadius - (b != null ? b.weaponData.defaultRadius : 0f), "", "0.0") : "—");
            float cb = b != null ? b.weaponData.firingDuration + b.weaponData.postFireDuration : 0f, cc = c != null ? c.weaponData.firingDuration + c.weaponData.postFireDuration : 0f;
            Row3(list, "間隔", b != null ? $"{cb:0.0}秒" : "—", c != null ? $"{cc:0.0}秒" + D(cb - cc, "秒", "0.0") : "—");
        }
        // ★ 2026-11-27 刻印を名前つきで（基準＝金の印、候補＝青の印）
        if (b != null) GemLine(list, b, BaseCol, 34f);
        if (c != null) GemLine(list, c, CandCol, 34f);
        if (ringLayer == null) return;
        HomeKit.Clear(ringLayer);
        RectTransform win = (RectTransform)ringLayer.parent;
        float ppu = (win.rect.height / 2f) / Mathf.Max(0.5f, preview != null ? preview.CameraSize : 3f);
        float Ratio(InventoryItem w) => w.weaponData.orbitShape == OrbitShape.Ellipse ? w.weaponData.orbitEllipseRatio : 1f;   // 楕円は縦の比率
        if (b != null)
        {
            HomeKit.RingImage(ringLayer, new Color(0.88f, 0.70f, 0.25f, 0.9f), b.weaponData.defaultRadius * 2f * ppu, "Base", Ratio(b));
            HomeKit.RingImage(ringLayer, new Color(0.88f, 0.70f, 0.25f, 0.3f), b.weaponData.altRadius * 2f * ppu, "BaseAlt", Ratio(b));
        }
        if (c != null)
        {
            HomeKit.RingImage(ringLayer, new Color(0.38f, 0.75f, 0.94f, 0.9f), c.weaponData.defaultRadius * 2f * ppu, "Cmp", Ratio(c));
            HomeKit.RingImage(ringLayer, new Color(0.38f, 0.75f, 0.94f, 0.3f), c.weaponData.altRadius * 2f * ppu, "CmpAlt", Ratio(c));
        }
    }

    void CompareSkill()
    {
        SkillInventoryItem b = baseItem as SkillInventoryItem, c = focused as SkillInventoryItem;
        int used = HomeKinds.SkillCostUsed(), max = HomeKinds.SkillCostMax();
        RectTransform list = Table(compare, cmpR + 6f, 234f, cmpR + 6f, 8f);
        // コストのゲージ
        RectTransform gauge = HomeKit.Rect(list, "Gauge");
        HomeKit.Size(gauge, -1f, 34f);
        int after = c != null ? used + SkillEngravings.CostOf(c) : used;   // ★ 2026-11-13 突破で下がったコスト
        TextMeshProUGUI gt = HomeKit.Text(gauge, c != null ? $"コスト {used} → <color=#{HomeKit.Hex(after > max ? HomeKit.Bad : HomeKit.Good)}>{after}</color> / {max}" : $"コスト {used} / {max}", 22f, HomeKit.Ink, TextAlignmentOptions.MidlineLeft, "T");
        HomeKit.TL(gt.rectTransform, 0f, 0f, 400f, 22f);
        Image back = HomeKit.Box(gauge, new Color(0f, 0f, 0f, 0.15f), "Bar");
        HomeKit.Bottom(back.rectTransform, 0f, 8f);
        Image fill = HomeKit.Box(back.transform, after > max ? HomeKit.Bad : HomeKit.Sup, "Fill");
        HomeKit.Fill(fill.rectTransform);
        HomeKit.SetMeter(fill, max > 0 ? (float)after / max : 0f);
        // ★ 2026-11-27 選んだ 1 つの中身を、大きな 4 つの升で（コスト・MP・待ち・火力／回復／役目）
        SkillInventoryItem s = c ?? b;
        if (s == null) return;
        SkillLevelData lv = s.skillData.GetLevelData(s.level);
        float p = HomeKinds.SkillPower(s.skillData, s.level);
        string heal = HomeKinds.SkillHealText(lv);
        RectTransform cells = HomeKit.HRow(list, 84f, 8f, TextAnchor.MiddleLeft, 0, 0, "Cells");
        HomeKit.Size(cells, -1f, 84f);
        void Cell(string k, string v)
        {
            Image box = HomeKit.Plate(cells, Pix.Shape.Well, HomeKit.Paper2, "Cell_" + k, false);
            HomeKit.Size(box, -1f, 84f, 1f);
            TextMeshProUGUI kt = HomeKit.Text(box.transform, k, 20f, HomeKit.Sub, TextAlignmentOptions.Center, "K");
            HomeKit.Top(kt.rectTransform, 8f, 24f);
            TextMeshProUGUI vt = HomeKit.Text(box.transform, v, 32f, HomeKit.Ink, TextAlignmentOptions.Center, "V", true);
            HomeKit.Top(vt.rectTransform, 34f, 42f, 6f, 6f);
            vt.enableAutoSizing = true; vt.fontSizeMin = 18f; vt.fontSizeMax = UITheme.Readable(32f);
        }
        Cell("コスト", $"{SkillEngravings.CostOf(s)}");
        Cell("MP", lv != null ? $"{lv.mpCost}" : "—");
        Cell("待ち", lv != null && lv.cooldown > 0f ? $"{lv.cooldown:0.#}秒" : "—");
        if (p > 0f) Cell("火力", $"{p:0}"); else if (heal != "") Cell("回復", heal); else Cell("役目", HomeKinds.SkillRole(s.skillData));
    }

    void CompareAccessory()
    {
        AccessoryInventoryItem b = baseItem as AccessoryInventoryItem, c = focused as AccessoryInventoryItem;
        RectTransform list = Table(compare, cmpR, cmpT, cmpR, 8f);
        Row3(list, "", "今", c != null ? c.accessoryData.accessoryName : "—", 34f, true);
        float hp = HomeKinds.PlayerMaxHp(), mp = HomeKinds.PlayerMaxMp(), atk = HomeKinds.PlayerAttack(), def = HomeKinds.PlayerDefense(), crit = HomeKinds.PlayerCrit();
        float dHp = 0f, dMp = 0f, dAtk = 0f, dDef = 0f, dCrit = 0f;
        if (c != null)
        {
            Delta(c, 1f, ref dHp, ref dMp, ref dAtk, ref dDef, ref dCrit);
            if (SlotsFull() && b != null) Delta(b, -1f, ref dHp, ref dMp, ref dAtk, ref dDef, ref dCrit);
        }
        string W(float v, float d, string unit = "") => c != null ? $"{v + d:0}{unit} " + HomeKit.Diff(d, unit) : "—";
        Row3(list, "体力", $"{hp:0}", W(hp, dHp), 36f);
        Row3(list, "魔力", $"{mp:0}", W(mp, dMp), 36f);
        Row3(list, "攻撃力", $"{atk:0}", W(atk, dAtk), 36f);
        Row3(list, "防御", HomeKinds.DefenseText(def), c != null ? HomeKinds.DefenseText(def + dDef) + " " + HomeKit.Diff(dDef) : "—", 36f);
        Row3(list, "会心", $"{crit * 100f:0}%", W(crit * 100f, dCrit * 100f, "%"), 36f);
        string Ef(AccessoryInventoryItem a) { if (a == null) return "—"; var m = HomeKinds.AccessoryMain(a.accessoryData, a.level); return $"{m.label} {m.value}"; }
        Row3(list, "効き目", Ef(b), Ef(c), 36f);
    }

    static void Delta(AccessoryInventoryItem a, float sign, ref float hp, ref float mp, ref float atk, ref float def, ref float crit)
    {
        AccessoryLevelData lv = a.accessoryData.GetLevelData(a.level);
        if (lv != null) { hp += sign * lv.hpBonus; atk += sign * lv.attackBonus * ChapterClearBonus.PlayerAttackRate; def += sign * lv.defenseBonus; }
        foreach (AccessoryUniqueEffect e in a.accessoryData.GetAllEffects(a.level))
        {
            if (e == null) continue;
            switch (e.effectType)
            {
                case AccessoryEffectType.HPUp: hp += sign * e.effectValue; break;
                case AccessoryEffectType.MaxMPUp: mp += sign * e.effectValue; break;
                case AccessoryEffectType.AttackUp: atk += sign * e.effectValue; break;
                case AccessoryEffectType.DefenseUp: def += sign * e.effectValue; break;
                case AccessoryEffectType.CriticalRateUp: crit += sign * e.effectValue; break;
            }
        }
    }

    // ─── 絞り込み・並び ───
    void RefreshChips()
    {
        HomeKit.Clear(chipRow);
        // 右：まとめ・並び（固定）
        RectTransform fixedRow = HomeKit.HRow(chipRow, ChipRowH, 5f, TextAnchor.MiddleRight, 0, 0, "Fixed");
        fixedRow.anchorMin = new Vector2(1f, 0f); fixedRow.anchorMax = new Vector2(1f, 1f); fixedRow.pivot = new Vector2(1f, 0.5f);
        bool auto = tab != 1;   // ★ 2026-12-08 おまかせ（スキルは強さを 1 つの数で比べられないので無し）
        float fixedW = auto ? 440f : 240f;
        fixedRow.offsetMin = new Vector2(-fixedW, 0f); fixedRow.offsetMax = Vector2.zero;
        if (auto) SkinChip(TallChip(HomeKit.Chip(fixedRow, "おまかせ", false, AutoEquip, null, ChipFont)), false);
        // ★ 2026-11-26 帯は「絞り込み」と並びだけ。「まとめ」はいつもオン、「全部外す」は「ビルド ＞」の紙へ
        SkinChip(TallChip(HomeKit.Chip(fixedRow, SortNames[sortMode] + " ▼", false, () => { sortMode = (sortMode + 1) % SortNames.Length; frozen = null; Refresh(); }, null, ChipFont)), false);
        // 左：絞り込み（多いので横に送れる。前は全部を1行に詰めて札がつぶれていた）
        RectTransform scrollRt = HomeKit.Rect(chipRow, "Scroll");
        HomeKit.Fill(scrollRt, 0f, 0f, fixedW + 10f, 0f);
        RectTransform row = HScroll(scrollRt, ChipRowH, 5f, "Row");
        // 「絞り込み」を押すと条件の紙が開く。選んだ条件は右に札で並び、押すと外れる（2026-11-15）
        HashSet<string> set = picks[tab];
        System.Type type = ItemSortBar.TypeOfTab(tab);
        bool any = set.Count > 0;
        SkinChip(TallChip(HomeKit.Chip(row, any ? $"絞り込み {set.Count}" : "絞り込み", any,
            () => ItemSortBar.OpenSheet(transform, type, set, FilterChanged, () => shownCount), null, ChipFont)), any);
        foreach (string option in ItemSortBar.ActiveOptions(type, set))
        {
            string name = option;
            SkinChip(TallChip(HomeKit.Chip(row, option + " ×", true, () => { set.Remove(name); FilterChanged(); ItemSortBar.RefreshSheet(); }, null, ChipFont)), true);
        }
    }

    void FilterChanged() { frozen = null; Refresh(); }

    // ━━━ ★ 2026-12-08 おまかせ（docs/UI_USABILITY_STUDY.md §5）━━━
    //   武器：付けている物の一番弱い物を、同じ攻め／守りでもっと強い物と替える（替えられなくなるまで）。空いた枠は攻めの強い順で埋める
    //   アクセサリ：同じ能力でもっと高い物と替える。空いた枠はレア度・Lv の高い順（まだ付けていない能力を先に）
    //   どちらも、同じ物を 2 つは付けない。変わった数字は札（StatChangeChips）で見せる
    //   空いた枠を先に埋めてから入れ替える（埋めた物との組み合わせで火力が変わるため）
    void AutoEquip()
    {
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null) return;
        StatSnapshot before = StatSnapshot.Take();
        int n = tab == 0 ? AutoWeapons(inv) : tab == 2 ? AutoAccessories(inv) : 0;
        if (n > 0)
        {
            inv.ApplyEquipmentToSlots();
            if (SaveManager.Instance != null) SaveManager.Instance.Save();
            Sound.Play(Sound.UiEquip, 0.8f);
        }
        frozen = null; focused = null; baseItem = null; basePicked = false;
        Refresh();
        StatChangeChips.Show(StatSnapshot.Diff(before, StatSnapshot.Take()));
        HomeKit.Toast(n > 0 ? $"{n}個 付け替え" : "変更なし");
    }

    int AutoWeapons(InventoryManager inv)
    {
        List<InventoryItem> all = inv.WeaponInventory.FindAll(w => w != null && w.weaponData != null);
        bool Taken(InventoryItem c, InventoryItem except) => all.Exists(e => e.isEquipped && e != except && e.weaponData == c.weaponData);
        int n = 0;
        // 空いた枠：入れた時に一番増える物（攻めを先に。攻めが無ければ守り）
        while (inv.GetEquippedWeapons().Count < GameManager.WeaponEquipSlots)
        {
            InventoryItem best = null; float bestGain = 0f;
            foreach (bool guard in new[] { false, true })
            {
                foreach (InventoryItem c in all)
                {
                    if (c.isEquipped || HomeKinds.IsGuard(c) != guard || Taken(c, null)) continue;
                    float g = SwapGain(all, c, null);
                    if (best == null || g > bestGain) { best = c; bestGain = g; }
                }
                if (best != null) break;
            }
            if (best == null) break;
            best.isEquipped = true; n++;
        }
        // 入れ替え：同じ役（攻め／守り）の中で、合計が一番増える 1 組を替える。増えなくなるまで
        for (int loop = 0; loop < 12; loop++)
        {
            InventoryItem bestIn = null, bestOut = null; float bestGain = 0.5f;
            foreach (InventoryItem e in all)
            {
                if (!e.isEquipped) continue;
                bool guard = HomeKinds.IsGuard(e);
                foreach (InventoryItem c in all)
                {
                    if (c.isEquipped || HomeKinds.IsGuard(c) != guard || Taken(c, e)) continue;
                    float g = SwapGain(all, c, e);
                    if (g > bestGain) { bestGain = g; bestIn = c; bestOut = e; }
                }
            }
            if (bestIn == null) break;
            bestOut.isEquipped = false; bestIn.isEquipped = true; n++;
        }
        return n;
    }

    // ★ 2026-12-08 付けている同じ役（攻め／守り）の武器の合計（攻め＝火力、守り＝守り）。今の isEquipped のまま数える
    //   付けていない武器の「火力」は 4 本目として足した時の値なので、入れ替えの良し悪しはこの合計の差で見る
    static float RoleScore(List<InventoryItem> all, bool guard)
    {
        float sum = 0f;
        foreach (InventoryItem w in all)
            if (w.isEquipped && HomeKinds.IsGuard(w) == guard) sum += guard ? HomeKinds.WeaponGuard(w) : HomeKinds.WeaponFirePower(w);
        return sum;
    }

    // c を付けて off を外した時（off が null なら空いた枠へ入れた時）の、同じ役の合計の増え方
    static float SwapGain(List<InventoryItem> all, InventoryItem c, InventoryItem off)
    {
        bool guard = HomeKinds.IsGuard(c);
        bool cWas = c.isEquipped, offWas = off != null && off.isEquipped;
        float before = RoleScore(all, guard);
        if (off != null) off.isEquipped = false;
        c.isEquipped = true;
        float after = RoleScore(all, guard);
        c.isEquipped = cWas;
        if (off != null) off.isEquipped = offWas;
        return after - before;
    }

    int AutoAccessories(InventoryManager inv)
    {
        List<AccessoryInventoryItem> all = inv.AccessoryInventory.FindAll(a => a != null && a.accessoryData != null);
        bool Taken(AccessoryInventoryItem c, AccessoryInventoryItem except) => all.Exists(e => e.isEquipped && e != except && e.accessoryData == c.accessoryData);
        float Num(AccessoryInventoryItem a) => HomeKinds.AccessoryMain(a.accessoryData, a.level).number;
        AccessoryEffectType? Type(AccessoryInventoryItem a) => HomeKinds.AccessoryMain(a.accessoryData, a.level).type;
        int n = 0;
        foreach (AccessoryInventoryItem e in all.FindAll(x => x.isEquipped))
        {
            if (Type(e) == null) continue;
            AccessoryInventoryItem best = null;
            foreach (AccessoryInventoryItem c in all)
                if (!c.isEquipped && Type(c) == Type(e) && !Taken(c, e) && Num(c) > Num(e) + 0.001f && (best == null || Num(c) > Num(best))) best = c;
            if (best == null) continue;
            e.isEquipped = false; best.isEquipped = true; n++;
        }
        int max = GameManager.Instance != null ? GameManager.Instance.maxAccessorySlots : 3;
        while (all.FindAll(x => x.isEquipped).Count < max)
        {
            AccessoryInventoryItem best = null; bool bestNewType = false;
            foreach (AccessoryInventoryItem c in all)
            {
                if (c.isEquipped || Taken(c, null)) continue;
                bool newType = !all.Exists(e => e.isEquipped && Type(e) == Type(c));
                int cmp = best == null ? 1 : newType != bestNewType ? (newType ? 1 : -1)
                        : HomeKinds.RarityOf(c) != HomeKinds.RarityOf(best) ? HomeKinds.RarityOf(c).CompareTo(HomeKinds.RarityOf(best))
                        : HomeKinds.LevelOf(c).CompareTo(HomeKinds.LevelOf(best));
                if (cmp > 0) { best = c; bestNewType = newType; }
            }
            if (best == null) break;
            best.isEquipped = true; n++;
        }
        return n;
    }

    // ─── 一覧 ───
    List<object> AllItems()
    {
        InventoryManager inv = InventoryManager.Instance;
        List<object> list = new List<object>();
        if (tab == 0) foreach (InventoryItem w in inv.WeaponInventory) { if (w != null && w.weaponData != null) list.Add(w); }
        else if (tab == 1) foreach (SkillInventoryItem s in inv.SkillInventory) { if (s != null && s.skillData != null) list.Add(s); }
        else foreach (AccessoryInventoryItem a in inv.AccessoryInventory) { if (a != null && a.accessoryData != null) list.Add(a); }
        return list;
    }

    float ValueOf(object o)
    {
        if (o is InventoryItem w) return WeaponValue(w);
        if (o is SkillInventoryItem s) return HomeKinds.SkillPower(s.skillData, s.level);
        if (o is AccessoryInventoryItem a) return HomeKinds.AccessoryMain(a.accessoryData, a.level).number;
        return 0f;
    }

    // ★ 2026-12-08 付けていない武器は、押した時に入る形で数える：枠が埋まっていれば基準の武器と入れ替えた時、空きがあれば足した時。
    //   （前は枠が埋まっていても 4 本目として足した時の値で、付けている物より強く見えて入れ替えると弱くなる事があった）
    //   入れ替える相手は AttackPowerCalc.SwapOut が SwapBase（基準）から選ぶ
    float WeaponValue(InventoryItem w) => HomeKinds.IsGuard(w) ? HomeKinds.WeaponGuard(w) : HomeKinds.WeaponFirePower(w);

    // 付けていない武器を押すと入れ替わる相手（基準が付けている武器の時）
    public InventoryItem SwapBase => tab == 0 && baseItem is InventoryItem b && b.isEquipped ? b : null;

    // 付けていない武器を付けた時に外れる武器（枠が埋まっている時の基準）。空きがあれば null
    InventoryItem SwapTarget() => tab == 0 && baseItem is InventoryItem b && b.isEquipped && SlotsFull() ? b : null;

    // c を b と比べた差。入れ替えになる時は、付けている同じ役の合計の増え方（緑の↑・おまかせと同じ）
    float GainOver(InventoryItem c, InventoryItem b)
    {
        if (!c.isEquipped && b != null && SwapTarget() == b && HomeKinds.IsGuard(b) == HomeKinds.IsGuard(c))
            return SwapGain(InventoryManager.Instance.WeaponInventory.FindAll(w => w != null && w.weaponData != null), c, b);
        return ValueOf(c) - ValueOf(b);
    }

    int Compare(object x, object y, List<object> order)
    {
        if (sortMode == 1) return order.IndexOf(x).CompareTo(order.IndexOf(y));
        if (sortMode == 2) { int c = HomeKinds.RarityOf(y).CompareTo(HomeKinds.RarityOf(x)); if (c != 0) return c; c = HomeKinds.LevelOf(y).CompareTo(HomeKinds.LevelOf(x)); if (c != 0) return c; }
        int v = ValueOf(y).CompareTo(ValueOf(x));
        return v != 0 ? v : HomeKinds.RarityOf(y).CompareTo(HomeKinds.RarityOf(x));
    }

    // 同じ物は Lv・限界突破に関わらず1行（「まとめ」が切ってあれば1つずつ）
    string GroupKey(object o) => !groupSame ? HomeKinds.IdOf(o) : HomeKinds.DataOf(o) != null ? HomeKinds.DataOf(o).name : HomeKinds.IdOf(o);

    void RefreshList()
    {
        if (lazy == null) lazy = LazyGrid.On(listContent);
        lazy.Clear(true);   // ★ 2026-11-13 見えている分だけ行を作る（見出しも一緒に消す）
        rows.Clear();
        groupSlots.Clear();
        List<object> all = AllItems();
        List<object> eq = new List<object>(), rest = new List<object>();
        foreach (object o in all) { if (!ItemSortBar.Pass(o, picks[tab])) continue; if (HomeKinds.EquippedOf(o)) eq.Add(o); else rest.Add(o); }
        shownCount = eq.Count + rest.Count;

        if (frozen == null)
        {
            if (tab == 1) eq.Sort((x, y) => ((SkillInventoryItem)x).equipOrder.CompareTo(((SkillInventoryItem)y).equipOrder));
            else eq.Sort((x, y) => Compare(x, y, all));
            rest.Sort((x, y) => Compare(x, y, all));

            // 同じ物・同じLvをまとめる（持ち物だけ）
            List<List<object>> groups = new List<List<object>>();
            Dictionary<string, List<object>> byKey = new Dictionary<string, List<object>>();
            foreach (object o in rest)
            {
                string key = GroupKey(o);
                if (!byKey.TryGetValue(key, out List<object> g)) { g = new List<object>(); byKey[key] = g; groups.Add(g); }
                g.Add(o);
            }
            foreach (List<object> g in groups) g.Sort((x, y) => { int c = HomeKinds.LevelOf(y).CompareTo(HomeKinds.LevelOf(x)); return c != 0 ? c : Compare(x, y, all); });   // Lvの高い物を先頭に

            // ★ 2026-12-07 NEW の物（手に入れてから、まだ見ていない）を持ち物の先頭へ（並びの中の順はそのまま）
            List<List<object>> fresh = groups.FindAll(g => g.Exists(HomeKinds.IsNew));
            if (fresh.Count > 0) { groups.RemoveAll(g => fresh.Contains(g)); groups.InsertRange(0, fresh); }

            frozen = new List<(int, List<object>)>();
            foreach (object o in eq) frozen.Add((0, new List<object> { o }));
            foreach (List<object> g in groups) frozen.Add((1, g));
        }
        else
        {
            // 並びはそのまま。消えた物（売った・合成した）だけ抜く
            foreach (var (_, members) in frozen) members.RemoveAll(m => !all.Contains(m) || !ItemSortBar.Pass(m, picks[tab]));
            frozen.RemoveAll(e => e.members.Count == 0);
        }

        int section = -1;
        pending.Clear();
        foreach (var (sec, members) in frozen)
        {
            if (sec != section)
            {
                FlushCards();
                section = sec;
                if (sec == 0) HomeKit.Section(listContent, "装備中", $"{eq.Count}", 52f);
                else HomeKit.Section(listContent, "持ち物", $"{rest.Count}", 52f);
            }
            if (sec == 0) { AddRow(members, false, false); continue; }
            bool open = members.Count > 1 && expanded.Contains(GroupKey(members[0]));   // ★ 2026-11-14 まとめは何でも開ける（武器・スキル・アクセサリ）
            AddRow(members, open, false);
            if (open)
            {
                // ★ 2026-11-28 開いたまとめの中身は、次の段から（まとめの札のすぐ後ろに金の帯の札で並ぶ）
                FlushCards();
                string gk = GroupKey(members[0]);
                flushGroup = gk; flushGrow = justOpened == gk; groupSlots[gk] = new List<RectTransform>();   // ★ 2026-12-08 中身の段は高さを動かせる形で
                int k = 0; foreach (object o in members) AddRow(new List<object> { o }, false, true, flushGrow ? k++ : -1);
                FlushCards();
                flushGroup = null; flushGrow = false;
            }
        }
        FlushCards();
        if (rest.Count == 0 && eq.Count == 0) HomeKit.Paragraph(listContent, "この条件の物は無い", 22f, HomeKit.Sub);
    }

    string justOpened;   // ★ 2026-11-13 今の Refresh で開いたまとめ（中の行を滑り出させる）

    // ★ 2026-12-07 この種類を開いている間に見せた NEW の物。種類を替えた時・閉じた時に NEW を消す（見ている間は消さない）
    readonly HashSet<object> seenNew = new HashSet<object>();
    void ClearSeenNew()
    {
        if (seenNew.Count == 0) return;
        foreach (object o in seenNew) HomeKinds.ClearNew(o);
        seenNew.Clear();
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
    }

    // ★ 2026-12-07 付けている物より強いか（緑の↑）。武器＝同じ種類（攻め／守り）の付けている物の一番弱い物より、
    //   火力（守り）が高い。アクセサリ＝同じ能力の付けている物より高い。スキルは強さを 1 つの数で比べられないので出さない
    bool IsBetter(List<object> members)
    {
        object o = members[0];
        if (o is InventoryItem)
        {
            // ★ 2026-12-08 付けている同じ役の武器のどれかと入れ替えると、合計が増える物（前は 4 本目として足した時の火力で比べていて、↑が出すぎた）
            List<InventoryItem> all = InventoryManager.Instance.WeaponInventory.FindAll(x => x != null && x.weaponData != null);
            foreach (object m in members)
            {
                if (!(m is InventoryItem c) || c.isEquipped) continue;
                bool guard = HomeKinds.IsGuard(c);
                foreach (InventoryItem e in all)
                    if (e.isEquipped && HomeKinds.IsGuard(e) == guard && e.weaponData != c.weaponData && SwapGain(all, c, e) > 0.5f) return true;
            }
            return false;
        }
        if (o is AccessoryInventoryItem a)
        {
            var main = HomeKinds.AccessoryMain(a.accessoryData, a.level);
            if (main.type == null) return false;
            float weakest = float.MaxValue; bool any = false;
            foreach (AccessoryInventoryItem e in InventoryManager.Instance.AccessoryInventory)
            {
                if (e == null || e.accessoryData == null || !e.isEquipped) continue;
                var em = HomeKinds.AccessoryMain(e.accessoryData, e.level);
                if (em.type != main.type) continue;
                weakest = Mathf.Min(weakest, em.number); any = true;
            }
            return any && main.number > weakest + 0.001f;
        }
        return false;
    }

    void AddRow(List<object> members, bool open, bool child, int appear = -1)
    {
        object o = members[0];
        bool grouped = members.Count > 1;
        HomeRow.Info i = new HomeRow.Info
        {
            item = o, icon = HomeKinds.IconOf(o), rarity = HomeKinds.RarityOf(o), level = HomeKinds.LevelOf(o),
            name = HomeKinds.NameOf(o), child = child,   // ★ 2026-11-26 行は絵・名前・数字・差だけ（印・刻印の玉・回数・★鍵は詳細の紙で）
            count = members.Count, expanded = open,
            equipped = members.Exists(HomeKinds.EquippedOf),   // まとめの行は1つでも装備中なら
            selected = members.Contains(focused) || members.Contains(baseItem),
            selectColor = members.Contains(baseItem) ? HomeKit.Gold : new Color(0.38f, 0.75f, 0.94f),   // 基準＝金、候補＝青（見比べの窓と同じ）
            appearIndex = appear,
            // 長押し＝詳細は EquipDrag（浮かせて動かさずに離す）が受け持つ
        };
        i.mark = i.equipped ? "装" : "";
        if (o is InventoryItem w)
        {
            bool guard = HomeKinds.IsGuard(w);
            float v = 0f; InventoryItem top = w;
            foreach (object m in members) { float mv = ValueOf(m); if (mv > v) { v = mv; top = (InventoryItem)m; } }
            i.value = $"{v:0}"; i.valueLabel = guard ? "守り" : "火力";
            if (grouped) i.note = LevelRange(members);
            else i.gems = HomeKinds.WeaponGems(w);   // ★ 2026-11-27 刻印の玉を名前の下に小さく（どの武器に何が付いているかを一覧で見分ける）
            if (baseItem is InventoryItem b && !members.Contains(b) && HomeKinds.IsGuard(b) == guard) i.diff = HomeKit.Diff(GainOver(top, b));
            else if (members.Contains(baseItem)) i.diff = $"<color=#{HomeKit.Hex(HomeKit.Sub)}>基準</color>";
        }
        else if (o is SkillInventoryItem s)
        {
            SkillLevelData lv = s.skillData.GetLevelData(s.level);
            i.value = $"{SkillEngravings.CostOf(s)}"; i.valueLabel = "コスト";
            if (grouped) i.note = LevelRange(members);
            if (!s.isEquipped) { int after = HomeKinds.SkillCostUsed() + SkillEngravings.CostOf(s), max = HomeKinds.SkillCostMax(); i.diff = $"<color=#{HomeKit.Hex(after > max ? HomeKit.Bad : HomeKit.Good)}>{after}/{max}</color>"; }
            else i.diff = $"<color=#{HomeKit.Hex(HomeKit.Sub)}>{s.equipOrder}番</color>";
        }
        else if (o is AccessoryInventoryItem a)
        {
            var main = HomeKinds.AccessoryMain(a.accessoryData, a.level);
            i.value = main.value; i.valueLabel = main.label;
            if (grouped) i.note = LevelRange(members);
            if (baseItem is AccessoryInventoryItem b && !members.Contains(b))
            {
                var bm = HomeKinds.AccessoryMain(b.accessoryData, b.level);
                if (bm.type == main.type && main.type != null) i.diff = HomeKit.Diff(main.number - bm.number, HomeKinds.AccessoryHow(main.type.Value) == "数" ? "" : "%", HomeKinds.AccessoryHow(main.type.Value) == "数" ? "0" : "0.#");
            }
            else if (members.Contains(baseItem)) i.diff = $"<color=#{HomeKit.Hex(HomeKit.Sub)}>基準</color>";
        }
        List<object> mem = members;
        i.onTap = () =>
        {
            if (mem.Count > 1)
            {
                if (collapsing) return;
                string key = GroupKey(mem[0]);
                if (expanded.Contains(key))
                {
                    // ★ 2026-12-08 閉じる時は、中身の段を縮めてから並べ直す（下の札が滑って上がる）
                    if (groupSlots.TryGetValue(key, out List<RectTransform> gs) && gs.Count > 0) { StartCoroutine(CollapseGroup(key, gs)); return; }
                    expanded.Remove(key); justOpened = null;
                }
                else { expanded.Add(key); justOpened = key; }
                Refresh();
                justOpened = null;
                return;
            }
            TapRow(mem[0]);
        };
        i.badges = HomeKinds.BadgesOf(o);   // ★ 2026-11-28 種類の印を札の絵の左上に（物/魔/血・近/遠、手/自/常…）
        i.isNew = !i.equipped && members.Exists(HomeKinds.IsNew);
        if (i.isNew) foreach (object m in members) if (HomeKinds.IsNew(m)) seenNew.Add(m);
        i.better = !i.equipped && IsBetter(members);
        pending.Add((i, members));
        if (pending.Count >= Columns) FlushCards();
    }

    // ★ 2026-11-28 たまった札を 1 段（3 枚）にして升を足す。段は画面に入った時に作る
    void FlushCards()
    {
        if (pending.Count == 0) return;
        var cards = new List<(HomeRow.Info info, List<object> members)>(pending);
        pending.Clear();
        float madeAt = Time.unscaledTime;
        string grp = flushGroup; bool grow = flushGrow;
        RectTransform slot = lazy.AddSlot(HomeCard.H, parent =>
        {
            bool fresh = Time.unscaledTime - madeAt < 0.5f;   // 後から画面に入った段は弾まない
            // ★ 2026-12-08 まとめの中身の段は、切り抜きの箱に入れて高さを動かせるようにする（札は潰さず、箱の高さで見せる量を変える）
            RectTransform wrap = null; LayoutElement wl = null;
            if (grp != null)
            {
                wrap = HomeKit.Rect(parent, "ChildRow");
                wl = HomeKit.Size(wrap, -1f, grow && fresh ? 0f : HomeCard.H, 1f);
                wrap.gameObject.AddComponent<RectMask2D>();
            }
            RectTransform row = HomeKit.HRow(wrap != null ? wrap : parent, HomeCard.H, 10f, TextAnchor.UpperLeft, 0, 0, "CardRow");
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
            if (wrap != null)
            {
                row.anchorMin = new Vector2(0f, 1f); row.anchorMax = new Vector2(1f, 1f); row.pivot = new Vector2(0.5f, 1f);
                row.offsetMin = new Vector2(0f, -HomeCard.H); row.offsetMax = Vector2.zero;
            }
            for (int k = 0; k < Columns; k++)
            {
                if (k >= cards.Count) { HomeKit.Size(HomeKit.Rect(row, "Spacer"), 0f, -1f, 1f); continue; }
                HomeCard c = HomeCard.Make(row, cards[k].info, "Card" + k);
                HomeKit.Size(c, 0f, -1f, 1f);
                Hook(EquipDrag.Attach(c.gameObject, DragItem(cards[k].members)));   // ★ 2026-12-08 浮かせて上の枠へ運ぶと装備
                if (fresh && cards[k].info.appearIndex >= 0) UiFx.Pop(c.transform, 0.8f, 0.2f, 0.04f * cards[k].info.appearIndex);
            }
            if (wl != null && grow && fresh) StartCoroutine(AnimHeights(new List<LayoutElement> { wl }, HomeCard.H, GrowDur));
            return wrap != null ? wrap.gameObject : row.gameObject;
        }, "Row");
        if (grp != null && groupSlots.TryGetValue(grp, out List<RectTransform> gs))
        {
            gs.Add(slot);
            if (grow)
            {
                LayoutElement sl = slot.GetComponent<LayoutElement>();
                sl.preferredHeight = sl.minHeight = 0f;
                StartCoroutine(AnimHeights(new List<LayoutElement> { sl }, HomeCard.H, GrowDur));
            }
        }
        for (int k = 0; k < cards.Count; k++) rows.Add((slot, cards[k].members, k));
    }

    // ★ 2026-12-08 段の高さを今の高さから to へ滑らかに（速く始まってゆっくり止まる）
    System.Collections.IEnumerator AnimHeights(List<LayoutElement> les, float to, float dur)
    {
        float[] from = new float[les.Count];
        for (int i = 0; i < les.Count; i++) from[i] = les[i] != null ? les[i].preferredHeight : to;
        for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
        {
            float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / dur), 3f);
            for (int i = 0; i < les.Count; i++) if (les[i] != null) les[i].preferredHeight = les[i].minHeight = Mathf.Lerp(from[i], to, k);
            yield return null;
        }
        foreach (LayoutElement le in les) if (le != null) le.preferredHeight = le.minHeight = to;
    }

    // まとめを閉じる：中身の段を縮めて薄くしてから、まとめを閉じて並べ直す
    System.Collections.IEnumerator CollapseGroup(string key, List<RectTransform> slots)
    {
        collapsing = true;
        List<LayoutElement> les = new List<LayoutElement>();
        List<CanvasGroup> fades = new List<CanvasGroup>();
        foreach (RectTransform sl in slots)
        {
            if (sl == null) continue;
            les.Add(sl.GetComponent<LayoutElement>());
            GameObject card = lazy.CardOf(sl);
            if (card == null) continue;
            LayoutElement cl = card.GetComponent<LayoutElement>();
            if (cl != null) les.Add(cl);
            CanvasGroup cg = card.GetComponent<CanvasGroup>(); if (cg == null) cg = card.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false; fades.Add(cg);
        }
        StartCoroutine(Fade(fades, ShrinkDur));
        yield return AnimHeights(les, 0f, ShrinkDur);
        collapsing = false;
        expanded.Remove(key); justOpened = null;
        Refresh();
    }

    System.Collections.IEnumerator Fade(List<CanvasGroup> groups, float dur)
    {
        for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
        {
            foreach (CanvasGroup g in groups) if (g != null) g.alpha = 1f - t / dur;
            yield return null;
        }
    }

    // ─── 指で運ぶ（EquipDrag）───
    EquipDrag Hook(EquipDrag d)
    {
        d.onHover = DragHover; d.onDrop = DragDrop; d.onCancel = DragClear; d.onDetail = OpenDetail;
        return d;
    }

    // まとめの札を運ぶ時は、付けていない中で一番上（Lv の高い物）
    static object DragItem(List<object> members) => members.Find(m => !HomeKinds.EquippedOf(m)) ?? members[0];

    static bool Hit(RectTransform r, Vector2 p)
    {
        if (r == null || !r.gameObject.activeInHierarchy) return false;
        Canvas c = r.GetComponentInParent<Canvas>();
        Camera cam = c != null && c.renderMode != RenderMode.ScreenSpaceOverlay ? c.worldCamera : null;
        return RectTransformUtility.RectangleContainsScreenPoint(r, p, cam);
    }

    // 指の下の枠（運んでいる物の枠は数えない）。空きの枠は item が null
    (RectTransform rt, object item) SlotAt(Vector2 p, object dragged)
    {
        foreach (var h in slotHolders) if (h.rt != null && !ReferenceEquals(h.item, dragged) && Hit(h.rt, p)) return h;
        return (null, null);
    }

    void DragHover(object item, Vector2 p)
    {
        bool eq = HomeKinds.EquippedOf(item);
        bool overStrip = Hit(eqArea, p);
        (RectTransform slot, object target) = overStrip ? SlotAt(p, item) : default((RectTransform, object));
        bool stripOk = overStrip && (!eq || (item is SkillInventoryItem && target is SkillInventoryItem));   // 付けている物は、スキルの並べ替えだけ
        Glow(ref stripGlow, eqArea, HomeKit.Gold, stripOk);
        Glow(ref listGlow, listArea, HomeKit.Bad, eq && Hit(listArea, p));
        SetHoverSlot(stripOk ? slot : null);
    }

    void DragClear()
    {
        Glow(ref stripGlow, eqArea, HomeKit.Gold, false);
        Glow(ref listGlow, listArea, HomeKit.Bad, false);
        SetHoverSlot(null);
    }

    void DragDrop(object item, Vector2 p, Vector3 from)
    {
        DragClear();
        bool eq = HomeKinds.EquippedOf(item);
        if (Hit(eqArea, p))
        {
            var (_, target) = SlotAt(p, item);
            if (eq)
            {
                if (item is SkillInventoryItem a && target is SkillInventoryItem b && InventoryManager.Instance.SwapSkillOrder(a.uniqueId, b.uniqueId)) Refresh();
                return;
            }
            if (target == null && tab != 1 && SlotsFull()) target = baseItem;   // 枠の間で離した：選んでいる枠と入れ替え（押した時と同じ）
            DropEquip(item, target, from);
            return;
        }
        if (eq && Hit(listArea, p)) DropUnequip(item);
    }

    // 運んで付ける。枠の上で離したらその枠の物と入れ替え
    void DropEquip(object item, object target, Vector3 from)
    {
        StatSnapshot before = StatSnapshot.Take();
        if (target != null && !ReferenceEquals(target, item) && HomeKinds.EquippedOf(target))
        {
            if (ToggleOne(target) && !HomeKinds.EquippedOf(target))
            {
                if (ToggleOne(item)) HomeKit.Toast($"「{HomeKinds.NameOf(target)}」と入れ替えた");
                else ToggleOne(target);   // 付けられなかった：戻す
            }
        }
        else ToggleOne(item);
        Refresh();
        StatChangeChips.Show(StatSnapshot.Diff(before, StatSnapshot.Take()));
        if (HomeKinds.EquippedOf(item)) EquipFx(item, from, true);
    }

    void DropUnequip(object item)
    {
        StatSnapshot before = StatSnapshot.Take();
        if (ToggleOne(item)) Refresh();
        StatChangeChips.Show(StatSnapshot.Diff(before, StatSnapshot.Take()));
    }

    static void Glow(ref Image g, RectTransform parent, Color c, bool on)
    {
        if (parent == null || (!on && g == null)) return;
        if (g == null) g = HomeKit.Outline(parent, c, "DropGlow", true);
        g.transform.SetAsLastSibling();
        g.gameObject.SetActive(on);
    }

    void SetHoverSlot(RectTransform r)
    {
        if (hoverSlot == r) return;
        if (hoverSlot != null) hoverSlot.localScale = Vector3.one;
        hoverSlot = r;
        if (hoverSlot != null) hoverSlot.localScale = Vector3.one * 0.92f;
    }

    // ━━━ 絵を貼る（札・栞）。絵が無ければコードの札のまま ━━━
    static void Skin(Button b, string art, Vector4 border, Color text, float padL, float padR)
    {
        Image img = b != null ? b.targetGraphic as Image : null;
        if (!BuildArt.Apply(img, art, 1f, border)) return;
        Transform edge = img.transform.Find("Edge");
        if (edge != null) edge.gameObject.SetActive(false);
        TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>(true);
        if (t != null)
        {
            t.color = text;
            HomeKit.Fill(t.rectTransform, padL, 0f, padR, 0f);
            LayoutElement le = img.GetComponent<LayoutElement>();
            if (le != null && le.preferredWidth > 0f) le.preferredWidth += padL + padR - 28f;
        }
    }

    static void SkinChip(Button b, bool on)
    {
        Skin(b, on ? "chip_on" : "chip_off", on ? new Vector4(16f, 12f, 16f, 12f) : new Vector4(14f, 10f, 14f, 10f), on ? HomeKit.Light : HomeKit.Ink, 16f, 16f);
    }

    // まとめ行の「Lv1〜3」（全部同じなら「Lv2 ×n」）
    static string LevelRange(List<object> members)
    {
        int lo = int.MaxValue, hi = 0;
        foreach (object m in members) { int l = HomeKinds.LevelOf(m); lo = Mathf.Min(lo, l); hi = Mathf.Max(hi, l); }
        return lo == hi ? $"Lv{hi}" : $"Lv{lo}〜{hi}";
    }

    void TapRow(object o)
    {
        HomeKinds.ClearNew(o);   // ★ 2026-12-07 押した物は NEW でなくなる
        if (HomeKinds.EquippedOf(o))
        {
            if (baseItem == o) { OpenDetail(o); return; }   // ★ 2026-11-13 もう一度＝詳細（紙の「外す」）
            baseItem = o; focused = null; basePicked = true;
        }
        else
        {
            if (focused == o) { OpenDetail(o); return; }    // ★ 2026-11-13 もう一度＝詳細（紙の「装備する」）
            focused = o;
        }
        Refresh();
    }

    // ★ 2026-11-13 詳細の紙を、「装備する／外す」のボタン付きで開く
    void OpenDetail(object o)
    {
        bool eq = HomeKinds.EquippedOf(o);
        ItemDetailOverlay.Open(o, transform, () => Toggle(o), eq ? "外す" : "装備する");
    }

    // 選んでいる札の金の輪を脈打たせる
    class SlotGlowPulse : MonoBehaviour
    {
        Image img;
        void Awake() { img = GetComponent<Image>(); }
        void Update()
        {
            if (img == null) return;
            Color c = HomeKit.Gold;
            c.a = Mathf.Lerp(0.45f, 1f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f));
            img.color = c;
        }
    }

    // ─── 付け外し ───
    // ★ 2026-11-19 付け外しの前と後の数字を比べて、変わった数字だけを緑／赤の札で出す（StatChangeChips）
    void Toggle(object o)
    {
        StatSnapshot before = StatSnapshot.Take();
        bool was = HomeKinds.EquippedOf(o);
        Vector3 src = Vector3.zero; bool hasFrom = false;
        RectTransform row = FindRow(m => ReferenceEquals(m, o));
        if (row != null) { Vector3[] cn = new Vector3[4]; row.GetWorldCorners(cn); src = Vector3.Lerp(Vector3.Lerp(cn[0], cn[1], 0.68f), Vector3.Lerp(cn[3], cn[2], 0.68f), 0.5f); hasFrom = true; }   // 札の絵の真ん中から
        ToggleInner(o);
        StatChangeChips.Show(StatSnapshot.Diff(before, StatSnapshot.Take()));
        if (!was && HomeKinds.EquippedOf(o)) EquipFx(o, src, hasFrom);
    }

    // ★ 2026-11-27 付けた時：行の絵が上の枠へ飛んで、枠の絵が弾む（どこへ入ったかが目で追える）
    void EquipFx(object o, Vector3 src, bool hasFrom)
    {
        if (!slotOf.TryGetValue(o, out RectTransform fr) || fr == null) return;
        LayoutRebuilder.ForceRebuildLayoutImmediate(equipRow);
        Sprite icon = HomeKinds.IconOf(o);
        if (!hasFrom || icon == null || modal == null) { UiFx.Pop(fr, 0.5f, 0.26f); return; }
        fr.localScale = Vector3.zero;
        RectTransform target = fr;
        UiFx.Fly(modal, icon, src, fr.position, 110f, 0.3f, 0f, () =>
        {
            if (target == null) return;
            target.localScale = Vector3.one;
            UiFx.Pop(target, 0.5f, 0.26f);
        });
    }

    void ToggleInner(object o)
    {
        // ★ 2026-11-05 枠がいっぱいの時に持ち物を装備したら、基準（装備中で選んである物）と入れ替える（前は下のボタンの「入れ替える」）
        if (!HomeKinds.EquippedOf(o) && !(o is SkillInventoryItem) && SlotsFull() && baseItem != null && baseItem != o)
        {
            object b = baseItem;
            if (ToggleOne(b) && !HomeKinds.EquippedOf(b))
            {
                if (ToggleOne(o)) HomeKit.Toast($"「{HomeKinds.NameOf(b)}」と入れ替えた");
                else ToggleOne(b);   // 装備できなかった：基準を戻す
            }
            Refresh();
            return;
        }
        if (ToggleOne(o)) Refresh();
    }

    // 1つ付け外す（並びは変えない：frozen のまま）。できなければ理由を出して false
    bool ToggleOne(object o)
    {
        InventoryManager inv = InventoryManager.Instance;
        bool was = HomeKinds.EquippedOf(o);
        bool ok = o is InventoryItem w ? inv.ToggleEquip(w.uniqueId)
                : o is SkillInventoryItem s ? inv.ToggleSkillEquip(s.uniqueId)
                : o is AccessoryInventoryItem a && inv.ToggleAccessoryEquip(a.uniqueId);
        if (!ok)
        {
            HomeKit.Toast(o is SkillInventoryItem ? "スキルコストが足りない（外してから）" : "枠がいっぱい");
            return false;
        }
        inv.ApplyEquipmentToSlots();
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        if (!was) { baseItem = o; focused = null; HomeGuide.NoteEquipped(); }
        else if (baseItem == o) baseItem = null;
        return true;
    }

    bool SlotsFull()
    {
        InventoryManager inv = InventoryManager.Instance;
        if (tab == 0) return inv.GetEquippedWeapons().Count >= GameManager.WeaponEquipSlots;
        if (tab == 2) { int n = 0; foreach (AccessoryInventoryItem a in inv.AccessoryInventory) if (a.isEquipped) n++; return n >= (GameManager.Instance != null ? GameManager.Instance.maxAccessorySlots : 3); }
        return false;
    }

    void ClearAll()
    {
        HomeKit.Confirm(modal, $"{TabNames[tab]}を全部外す？", "", "全部外す", () =>
        {
            InventoryManager inv = InventoryManager.Instance;
            if (tab == 0) foreach (InventoryItem w in inv.WeaponInventory) w.isEquipped = false;
            else if (tab == 1) foreach (SkillInventoryItem s in inv.SkillInventory) s.isEquipped = false;
            else foreach (AccessoryInventoryItem a in inv.AccessoryInventory) a.isEquipped = false;
            inv.ApplyEquipmentToSlots();
            if (SaveManager.Instance != null) SaveManager.Instance.Save();
            Sound.Play(Sound.UiUnequip, 0.8f);
            baseItem = null; focused = null; frozen = null; basePicked = false;
            Refresh();
        });
    }

    // 案内（チュートリアル）が探す：その物の行（まとめの中なら、まとめの行）
    //   ★ 2026-12-07 まとめを開いた後は、1 つだけの札を先に返す（まとめの札を指し続けて、押しても先へ進まなかった）
    public RectTransform FindRow(System.Func<object, bool> match)
    {
        RectTransform group = null;
        foreach (var (row, members, col) in rows)
        {
            if (row == null) continue;
            RectTransform r = lazy != null ? lazy.RectOf(row) : row;
            if (r == null || !r.gameObject.activeInHierarchy) continue;
            bool hit = false;
            foreach (object m in members) if (m != null && match(m)) { hit = true; break; }
            if (!hit) continue;
            Transform card = r.Find("Card" + col);   // 段が出来ていれば、その札
            RectTransform found = card != null ? (RectTransform)card : r;
            if (members.Count <= 1) return found;
            if (group == null) group = found;
        }
        return group;
    }
}
