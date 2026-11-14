using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 強化タブ（2026-11-04）
//   上：作業台。強化する物（絵・名前・Lv・上限）と、3つのやり方
//     レベルアップ：装備の枠をゴールドで育てる（SlotLevels。2026-11-09。枠に入れた物が枠のレベル分だけ強くなる）
//     限界突破　　：同じ物を重ねる（level＝突破の段。参照率などが上がり、刻印の枠が開く。2章から）
//     刻印　　　　：枠を押して付け替える（武器だけ）
//   一覧：持ち物の行。押す＝作業台に乗せる（限界突破の時は材料に）、長押し＝詳細
//   下の一段：まとめて強化／分解／今のやり方のボタン
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ForgeView : HomeScreen
{
    public enum Mode { LevelUp, Break, Engrave }

    int tab;
    Mode mode = Mode.Break;
    object target;
    Synthesis.Plan plan;
    bool decomposing;
    readonly HashSet<object> picks = new HashSet<object>();
    HomeKit.Frame frame;
    RectTransform segRow, bench, chipRow, listContent;
    Button[] segs, modeSegs;
    Button bulkButton, decomposeButton, mainButton;
    readonly List<HomeRow> rows = new List<HomeRow>();
    readonly List<RectTransform> engraveSlots = new List<RectTransform>();
    readonly List<RectTransform> slotCards = new List<RectTransform>();   // ★ 2026-11-09 枠のレベルアップの枠
    readonly int[] selSlot = new int[3];
    string filter = "全部";

    static readonly string[] TabNames = { "武器", "スキル", "アクセサリ" };
    static readonly string[][] Filters =
    {
        new[] { "全部", "物理", "魔法", "血", "攻撃", "守り", "近接", "遠距離" },
        new[] { "全部", "選んで使う", "自動", "常時", "攻撃", "回復", "補助" },
        new[] { "全部", "攻撃", "守り", "スキル", "その他" },
    };

    // 案内（チュートリアル）が使う
    public object Target => target;
    public bool HasTarget => target != null && plan != null;
    public bool IsMaterial(object o) => plan != null && o != null && plan.materials.Contains(o);
    public bool IsCandidate(object o) => plan != null && o != null && plan.candidates.Contains(o);
    public Button UpgradeButton => mainButton;
    public Button EngraveButton => modeSegs != null && modeSegs.Length > 2 ? modeSegs[2] : null;
    public bool EngraveOpen => mode == Mode.Engrave && target is InventoryItem && gameObject.activeInHierarchy;
    public RectTransform EngraveSlot(int slot) => slot >= 0 && slot < engraveSlots.Count ? engraveSlots[slot] : null;
    // ★ 2026-11-09 枠のレベルアップ（案内が使う）
    public bool LevelUpOpen => mode == Mode.LevelUp && gameObject.activeInHierarchy;
    public int SelectedSlot => selSlot[tab];
    public RectTransform SlotCard(int slot) => slot >= 0 && slot < slotCards.Count ? slotCards[slot] : null;
    public void OpenLevelUp() { tab = 0; mode = Mode.LevelUp; decomposing = false; picks.Clear(); RebuildPlan(); if (built) Refresh(); }

    protected override void Build()
    {
        frame = HomeKit.MakeFrame(Root, "強化", null, true, "Forge");
        RectTransform body = frame.body;
        segRow = HomeKit.Rect(body, "SegRow");
        HomeKit.Top(segRow, 0f, 64f);
        bench = HomeKit.Rect(body, "Bench");
        HomeKit.Top(bench, 74f, 360f);
        Image bg = HomeKit.Box(bench, HomeKit.Paper2, "Bg");
        HomeKit.Fill(bg.rectTransform);
        chipRow = HomeKit.Rect(body, "Chips");
        HomeKit.Top(chipRow, 444f, HomeKit.ChipH + 6f);
        RectTransform listArea = HomeKit.Rect(body, "ListArea");
        HomeKit.Fill(listArea, 0f, 444f + HomeKit.ChipH + 14f, 0f, 0f);
        Image back = HomeKit.Box(listArea, HomeKit.Paper2, "Back");
        HomeKit.Fill(back.rectTransform);
        ScrollRect scroll = HomeKit.Scroll(listArea, out listContent, 6f, 8);
        HomeKit.Fill((RectTransform)scroll.transform);

        bulkButton = HomeKit.FooterButton(frame.footer, "まとめて", false, () => BulkUpgradeDialog.Open(ModalLayer, tab, () => { RebuildPlan(); Refresh(); }));
        decomposeButton = HomeKit.FooterButton(frame.footer, "分解", false, ToggleDecompose);
        mainButton = HomeKit.FooterButton(frame.footer, "物を選ぶ", true, MainAction);
        mainButton.name = "UpgradeButton";
    }

    protected override void OnShow()
    {
        decomposing = false; picks.Clear();
        if (target != null && !StillOwned(target)) target = null;
        RebuildPlan();
        Refresh();
    }

    static bool StillOwned(object o)
    {
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null) return false;
        return o is InventoryItem w ? inv.WeaponInventory.Contains(w) : o is SkillInventoryItem s ? inv.SkillInventory.Contains(s) : o is AccessoryInventoryItem a && inv.AccessoryInventory.Contains(a);
    }

    public void OpenWeaponTab() { SetTab(0); }

    void SetTab(int t)
    {
        tab = t; filter = "全部";
        if (target != null && TabOf(target) != tab) target = null;
        decomposing = false; picks.Clear();
        RebuildPlan();
        Refresh();
    }

    static int TabOf(object o) => o is InventoryItem ? 0 : o is SkillInventoryItem ? 1 : 2;

    public void SetTarget(object o)
    {
        if (o == null) return;
        tab = TabOf(o);
        target = o;
        if (mode == Mode.Engrave && !(o is InventoryItem) && !(o is SkillInventoryItem)) mode = Mode.Break;   // ★ 2026-11-13 スキルも紋
        decomposing = false; picks.Clear();
        RebuildPlan();
        if (built) Refresh();
    }

    void RebuildPlan()
    {
        plan = target is InventoryItem w ? Synthesis.ForWeapon(w) : target is SkillInventoryItem s ? Synthesis.ForSkill(s) : target is AccessoryInventoryItem a ? Synthesis.ForAccessory(a) : null;
        if (plan != null) { plan.materials.Clear(); plan.Recalc(); }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public void Refresh()
    {
        if (frame == null) return;
        HomeKit.Clear(segRow);
        segs = HomeKit.Segments(segRow, TabNames, tab, SetTab);
        HomeKit.Fill((RectTransform)segs[0].transform.parent);
        frame.sub.text = GameManager.Instance != null ? $"ゴールド {GameManager.Instance.gold:N0}　かけら {GameManager.Instance.skillPoints:N0}" : "";
        RefreshBench();
        RefreshChips();
        RefreshList();
        RefreshFooter();
    }

    void RefreshChips()
    {
        HomeKit.Clear(chipRow);
        RectTransform row = HomeKit.HRow(chipRow, HomeKit.ChipH, 6f, TextAnchor.MiddleLeft, 0, 0, "Row");
        HomeKit.Fill(row);
        foreach (string f in Filters[tab])
        {
            string name = f;
            HomeKit.Chip(row, f, filter == f, () => { filter = name; Refresh(); }, null, 20f);
        }
    }

    // ─── 作業台 ───
    void RefreshBench()
    {
        for (int i = bench.childCount - 1; i >= 1; i--) { GameObject g = bench.GetChild(i).gameObject; g.SetActive(false); Destroy(g); }
        engraveSlots.Clear();
        slotCards.Clear();
        modeSegs = null;
        if (decomposing)
        {
            TextMeshProUGUI t = HomeKit.Text(bench, "分解する物を、下の一覧から押して選ぶ\n装備中・お気に入り・ロックの物は分解できない", 24f, HomeKit.Ink, TextAlignmentOptions.Center, "Hint", false, true);
            HomeKit.Fill(t.rectTransform, 20f, 20f, 20f, 80f);
            TextMeshProUGUI sum = HomeKit.Text(bench, DecomposeSummary(), 26f, HomeKit.Ink, TextAlignmentOptions.Center, "Sum", true);
            HomeKit.Bottom(sum.rectTransform, 16f, 50f, 20f, 20f);
            return;
        }
        // ★ 2026-11-09 レベルアップ（枠）は物を選ばなくても使える：やり方の切り替えを上に、枠の一覧を下に
        if (mode == Mode.LevelUp || target == null)
        {
            RectTransform topRow = HomeKit.Rect(bench, "ModeRow");
            HomeKit.TL(topRow, 14f, 14f, 920f, 52f);
            modeSegs = HomeKit.Segments(topRow, new[] { "レベルアップ", "限界突破", "刻印" }, (int)mode, i => { mode = (Mode)i; Refresh(); }, 52f, 24f);
            HomeKit.Fill((RectTransform)modeSegs[0].transform.parent);
            modeSegs[0].name = "LevelUpButton"; modeSegs[2].name = "EngraveButton";
            if (mode == Mode.LevelUp)
            {
                RectTransform lvPanel = HomeKit.Rect(bench, "ModePanel");
                HomeKit.Fill(lvPanel, 14f, 76f, 14f, 12f);
                BenchLevelUp(lvPanel);
                return;
            }
            TextMeshProUGUI t = HomeKit.Text(bench, mode == Mode.Break ? "限界突破する物を、下の一覧から押して選ぶ" : "刻印を付け替える武器を、下の一覧から押して選ぶ", 26f, HomeKit.Ink, TextAlignmentOptions.Center, "Hint", true, true);
            HomeKit.Fill(t.rectTransform, 20f, 90f, 20f, 100f);
            TextMeshProUGUI s = HomeKit.Text(bench, "レベルアップ（枠をゴールドで育てる）／限界突破（同じ物を重ねる）／刻印（武器）\n長押し＝詳細", 20f, HomeKit.Sub, TextAlignmentOptions.Center, "Sub", false, true);
            HomeKit.Bottom(s.rectTransform, 24f, 80f, 20f, 20f);
            return;
        }

        int lv = HomeKinds.LevelOf(target), cap = Mathf.Min(5, HomeKinds.CapOf(target));
        RectTransform icon = HomeKit.IconFrame(bench, HomeKinds.IconOf(target), HomeKinds.RarityOf(target), 96f);
        HomeKit.TL(icon, 14f, 14f, 96f, 96f);
        TextMeshProUGUI name = HomeKit.Text(bench, HomeKinds.NameOf(target), 28f, HomeKit.Ink, TextAlignmentOptions.MidlineLeft, "Name", true);
        HomeKit.TL(name.rectTransform, 122f, 12f, 520f, 36f);
        RectTransform lvRow = HomeKit.HRow(bench, 28f, 8f, TextAnchor.MiddleLeft, 0, 0, "LvRow");
        HomeKit.TL(lvRow, 122f, 50f, 600f, 28f);
        TextMeshProUGUI lvt = HomeKit.Text(lvRow, LevelCaps.BreakLabel(lv), 22f, HomeKit.Ink, TextAlignmentOptions.MidlineLeft, "Lv", true); HomeKit.Size(lvt, 84f, 28f);
        HomeKit.Pips(lvRow, lv - 1, 4, 18f);
        TextMeshProUGUI capt = HomeKit.Text(lvRow, lv >= 5 ? "最大" : cap <= 1 ? "限界突破は2章から" : $"上限 突破{cap - 1}", 18f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "Cap"); HomeKit.Size(capt, 240f, 28f);
        RectTransform badges = HomeKit.Badges(bench, HomeKinds.BadgesOf(target), 24f);
        HomeKit.TL(badges, 122f, 84f, 300f, 24f);
        Button clear = HomeKit.Button(bench, "解除", HomeKit.Btn.Ghost, () => { target = null; RebuildPlan(); Refresh(); }, 20f, "Clear");
        HomeKit.TR((RectTransform)clear.transform, 14f, 14f, 90f, 44f);

        // やり方の切り替え
        RectTransform modeRow = HomeKit.Rect(bench, "ModeRow");
        HomeKit.TL(modeRow, 14f, 120f, 920f, 52f);
        string[] modes = target is InventoryItem ? new[] { "レベルアップ", "限界突破", "刻印" } : target is SkillInventoryItem ? new[] { "レベルアップ", "限界突破", "紋" } : new[] { "レベルアップ", "限界突破" };   // ★ 2026-11-13 スキルは紋
        modeSegs = HomeKit.Segments(modeRow, modes, (int)mode, i => { mode = (Mode)i; Refresh(); }, 52f, 24f);
        HomeKit.Fill((RectTransform)modeSegs[0].transform.parent);
        modeSegs[0].name = "LevelUpButton";
        if (modeSegs.Length > 2) modeSegs[2].name = "EngraveButton";

        RectTransform panel = HomeKit.Rect(bench, "ModePanel");
        HomeKit.Fill(panel, 14f, 182f, 14f, 12f);
        if (mode == Mode.Break) BenchBreak(panel);
        else if (target is SkillInventoryItem) BenchEngraveSkill(panel);
        else BenchEngrave(panel);
    }

    // ★ 2026-11-13 スキルの紋（限界突破で枠が開く。付け替えは SkillEngravePicker）
    void BenchEngraveSkill(RectTransform panel)
    {
        SkillInventoryItem s = target as SkillInventoryItem;
        if (s == null) return;
        RectTransform row = HomeKit.HRow(panel, 120f, 8f, TextAnchor.MiddleLeft, 0, 0, "Slots");
        HomeKit.TL(row, 0f, 0f, 920f, 120f);
        for (int i = 0; i < SkillEngravings.Slots; i++)
        {
            int slot = i;
            bool open = SkillEngravings.IsOpen(s, i);
            SkillEngraveType e = SkillEngravings.At(s, i);
            Image box = HomeKit.Box(row, open ? HomeKit.Card : new Color(0f, 0f, 0f, 0.1f), "SkillEngraveSlot" + i, true);
            HomeKit.Size(box, -1f, 120f, 1f);
            if (open && e != SkillEngraveType.None) HomeKit.Outline(box.transform, HomeKit.Gold, "Edge");
            TextMeshProUGUI h = HomeKit.Text(box.transform, SkillEngravings.SlotCaption(i), 16f, HomeKit.Sub, TextAlignmentOptions.Center, "Head");
            HomeKit.Top(h.rectTransform, 6f, 24f, 4f, 4f);
            string body = !open ? (i == SkillEngravings.MainSlot ? $"<alpha=#88>{SkillEngravings.Name(SkillEngravings.PredictMain(s))}\n突破{SkillEngravings.OpenLevel(i) - 1}で付く"
                                                                  : $"突破{SkillEngravings.OpenLevel(i) - 1}で開く")
                        : e == SkillEngraveType.None ? "空き\n押して付ける" : $"{SkillEngravings.Name(e)}\n<size=80%>{SkillEngravings.Desc(e)}</size>";
            TextMeshProUGUI b = HomeKit.Text(box.transform, body, 18f, open ? HomeKit.Ink : HomeKit.Sub, TextAlignmentOptions.Center, "Body", open && e != SkillEngraveType.None, true);
            HomeKit.Fill(b.rectTransform, 6f, 32f, 6f, 6f);
            Button btn = box.gameObject.AddComponent<Button>(); btn.targetGraphic = box; btn.transition = Selectable.Transition.ColorTint;
            btn.interactable = open;
            btn.onClick.AddListener(() =>
            {
                if (!SkillEngravings.SwapUnlocked) { HomeKit.Toast(SkillEngravings.LockedMessage); return; }
                SkillEngravePicker.Open(s, slot, transform, () => Refresh());
            });
            engraveSlots.Add(box.rectTransform);
        }
        var res = SkillEngravings.ActiveResonances(s);
        string resText = res.Count > 0 ? $"共鳴「{res[0].name}」：{res[0].desc}" : "共鳴：型と便利・補の組み合わせで効き目が増す";
        TextMeshProUGUI rt = HomeKit.Text(panel, resText + $"　　カケラ {SkillEngravings.TotalFragments}　　コスト {SkillEngravings.CostOf(s)}（元 {s.skillData.skillCost}）", 18f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "Res");
        HomeKit.TL(rt.rectTransform, 0f, 128f, 920f, 28f);
    }

    // ★ 2026-11-09 枠のレベルアップ：枠を押して選び、下のボタンでゴールドを払って上げる
    SlotLevels.Kind KindNow => (SlotLevels.Kind)tab;

    void BenchLevelUp(RectTransform panel)
    {
        SlotLevels.Kind k = KindNow;
        int count = SlotLevels.SlotCount(k);
        if (selSlot[tab] >= count) selSlot[tab] = 0;
        TextMeshProUGUI head = HomeKit.Text(panel, $"{SlotLevels.Name(k)}の枠をゴールドで育てる。枠に入れた物が 1レベルごとに {SlotLevels.Rate(k) * 100f:0}% 強くなる（入れ替えても枠の力はそのまま）", 18f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "Head");
        HomeKit.TL(head.rectTransform, 0f, 0f, 920f, 26f);
        RectTransform row = HomeKit.HRow(panel, 120f, 8f, TextAnchor.MiddleLeft, 0, 0, "Slots");
        HomeKit.TL(row, 0f, 30f, 920f, 120f);
        for (int i = 0; i < count; i++)
        {
            int slot = i;
            int lv = SlotLevels.Get(k, i);
            object inSlot = SlotLevels.ItemIn(k, i);
            bool sel = selSlot[tab] == i;
            Image box = HomeKit.Box(row, sel ? HomeKit.Card : HomeKit.Paper2, "Slot" + i, true);
            HomeKit.Size(box, -1f, 120f, 1f);
            HomeKit.Outline(box.transform, sel ? HomeKit.Gold : HomeKit.Line, "Edge", sel);
            TextMeshProUGUI h = HomeKit.Text(box.transform, $"枠{i + 1}", 18f, HomeKit.Sub, TextAlignmentOptions.Center, "Head");
            HomeKit.Top(h.rectTransform, 4f, 22f, 4f, 4f);
            if (inSlot != null)
            {
                RectTransform ic = HomeKit.IconFrame(box.transform, HomeKinds.IconOf(inSlot), HomeKinds.RarityOf(inSlot), 48f);
                ic.anchorMin = ic.anchorMax = new Vector2(0.5f, 0.5f); ic.pivot = new Vector2(0.5f, 0.5f); ic.anchoredPosition = new Vector2(0f, 2f); ic.sizeDelta = new Vector2(48f, 48f);
            }
            else
            {
                TextMeshProUGUI e = HomeKit.Text(box.transform, "空き", 18f, HomeKit.Sub, TextAlignmentOptions.Center, "Empty");
                HomeKit.Fill(e.rectTransform, 4f, 30f, 4f, 30f);
            }
            TextMeshProUGUI b = HomeKit.Text(box.transform, $"Lv{lv}　+{(SlotLevels.MulOf(k, lv) - 1f) * 100f:0}%", 18f, HomeKit.Ink, TextAlignmentOptions.Center, "Lv", true);
            HomeKit.Bottom(b.rectTransform, 4f, 24f, 4f, 4f);
            Button btn = box.gameObject.AddComponent<Button>(); btn.targetGraphic = box; btn.transition = Selectable.Transition.ColorTint;
            btn.onClick.AddListener(() => { selSlot[tab] = slot; Sound.Play(Sound.UiTap, 0.5f); Refresh(); });
            slotCards.Add(box.rectTransform);
        }
        int s = selSlot[tab];
        int cur = SlotLevels.Get(k, s);
        bool can = SlotLevels.CanLevelUp(k, s, out string why);
        int gold = GameManager.Instance != null ? GameManager.Instance.gold : 0;
        string line = cur >= SlotLevels.Cap ? $"枠{s + 1}　Lv{cur}　{why}"
                    : $"枠{s + 1}　Lv{cur} → Lv{cur + 1}　ゴールド {SlotLevels.CostOf(k, s):N0}（所持 {gold:N0}）　上限 Lv{SlotLevels.Cap}" + (can ? "" : "　足りない");
        TextMeshProUGUI st = HomeKit.Text(panel, line, 20f, can ? HomeKit.Ink : HomeKit.Bad, TextAlignmentOptions.MidlineLeft, "Status");
        HomeKit.TL(st.rectTransform, 0f, 156f, 920f, 28f);
        TextMeshProUGUI note = HomeKit.Text(panel, "上限は章をクリアするごとに上がる（+10）", 16f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "Note");
        HomeKit.TL(note.rectTransform, 0f, 186f, 920f, 24f);
    }

    void BenchBreak(RectTransform panel)
    {
        if (plan == null) return;
        if (plan.isMax)
        {
            TextMeshProUGUI t = HomeKit.Text(panel, plan.CopiesLine, 22f, HomeKit.Ink, TextAlignmentOptions.Center, "Max", false, true);
            HomeKit.Fill(t.rectTransform);
            return;
        }
        TextMeshProUGUI head = HomeKit.Text(panel, $"同じ物を {plan.need} 個重ねる（1つは必ず同じ物。足りない分はかけら）", 20f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "Head");
        HomeKit.TL(head.rectTransform, 0f, 0f, 920f, 28f);
        RectTransform slots = HomeKit.HRow(panel, 60f, 6f, TextAnchor.MiddleLeft, 0, 0, "Slots");
        HomeKit.TL(slots, 0f, 32f, 920f, 60f);
        int shown = Mathf.Min(plan.need, 10);
        for (int i = 0; i < shown; i++)
        {
            if (i < plan.materials.Count)
            {
                object m = plan.materials[i];
                RectTransform f = HomeKit.IconFrame(slots, HomeKinds.IconOf(m), HomeKinds.RarityOf(m), 60f, HomeKinds.LevelOf(m));
                Button b = f.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
                Image fi = f.GetComponent<Image>(); fi.raycastTarget = true; b.targetGraphic = fi;
                object mm = m;
                b.onClick.AddListener(() => { plan.materials.Remove(mm); plan.Recalc(); Refresh(); });
            }
            else
            {
                Image e = HomeKit.Box(slots, new Color(0f, 0f, 0f, 0.12f), "Empty");
                HomeKit.Size(e, 60f, 60f);
                HomeKit.Outline(e.transform, HomeKit.Line, "Edge");
                int k = i - plan.materials.Count + 1;
                TextMeshProUGUI t = HomeKit.Text(e.transform, plan.materials.Count == 0 && i == 0 ? "同じ物" : $"かけら\n{Synthesis.ShardsForSlot(k, plan.rarity)}", 14f, HomeKit.Sub, TextAlignmentOptions.Center, "T", false, true);
                HomeKit.Fill(t.rectTransform);
            }
        }
        if (plan.need > shown) { TextMeshProUGUI more = HomeKit.Text(slots, $"…計{plan.need}", 18f, HomeKit.Sub); HomeKit.Size(more, 80f, 60f); }
        string line = plan.ChosenLine;
        TextMeshProUGUI st = HomeKit.Text(panel, line, 20f, plan.hasRequiredCopy ? HomeKit.Ink : HomeKit.Bad, TextAlignmentOptions.MidlineLeft, "Status");
        HomeKit.TL(st.rectTransform, 0f, 98f, 920f, 28f);
        int gold = GameManager.Instance != null ? GameManager.Instance.gold : 0;
        TextMeshProUGUI g = HomeKit.Text(panel, $"ゴールド {plan.gold:N0}（所持 {gold:N0}）" + (plan.enoughGold ? "" : "　足りない"), 20f, plan.enoughGold ? HomeKit.Ink : HomeKit.Bad, TextAlignmentOptions.MidlineLeft, "Gold");
        HomeKit.TL(g.rectTransform, 0f, 128f, 920f, 28f);
    }

    void BenchEngrave(RectTransform panel)
    {
        InventoryItem w = target as InventoryItem;
        if (w == null) return;
        RectTransform row = HomeKit.HRow(panel, 120f, 8f, TextAnchor.MiddleLeft, 0, 0, "Slots");
        HomeKit.TL(row, 0f, 0f, 920f, 120f);
        for (int i = 0; i < Engravings.Slots; i++)
        {
            int slot = i;
            bool open = Engravings.IsOpen(w, i);
            UniqueEffect e = Engravings.EffectiveAt(w, i);
            Image box = HomeKit.Box(row, open ? HomeKit.Card : new Color(0f, 0f, 0f, 0.1f), "EngraveSlot" + i, true);
            HomeKit.Size(box, -1f, 120f, 1f);
            if (open && e != null) HomeKit.Outline(box.transform, HomeKit.Gold, "Edge");
            TextMeshProUGUI h = HomeKit.Text(box.transform, Engravings.SlotCaption(i), 16f, HomeKit.Sub, TextAlignmentOptions.Center, "Head");
            HomeKit.Top(h.rectTransform, 6f, 24f, 4f, 4f);
            // ★ 2026-11-12 メインはまだ開いていなくても、何が付くかを薄く出す。無い枠（サブ2・3）は「突破で増える」
            string body = !open ? (!Engravings.SlotExists(w, i) ? "突破で\n増える"
                                   : i == Engravings.MainSlot ? $"<alpha=#88>{Engravings.Name(Engravings.PredictMain(w), w.weaponData)}\n突破{Engravings.OpenLevel(w.weaponData.rarity, i) - 1}で付く"
                                   : $"突破{Engravings.OpenLevel(w.weaponData.rarity, i) - 1}で開く")
                        : e == null ? "空き\n押して付ける" : Engravings.Label(e, w.weaponData);
            TextMeshProUGUI b = HomeKit.Text(box.transform, body, 18f, open ? HomeKit.Ink : HomeKit.Sub, TextAlignmentOptions.Center, "Body", open && e != null, true);
            HomeKit.Fill(b.rectTransform, 6f, 32f, 6f, 6f);
            Button btn = box.gameObject.AddComponent<Button>(); btn.targetGraphic = box; btn.transition = Selectable.Transition.ColorTint;
            btn.interactable = open;
            btn.onClick.AddListener(() =>
            {
                if (!Engravings.SwapUnlocked) { HomeKit.Toast(Engravings.LockedMessage); return; }
                EngravePicker.Open(w, slot, transform, () => Refresh());
            });
            engraveSlots.Add(box.rectTransform);
        }
        var res = Engravings.ActiveResonances(w);
        string resText = res.Count > 0 ? $"共鳴「{res[0].r.name}」：{res[0].r.desc}" : "共鳴：メインと便利・サブの組み合わせで効き目が増す";
        TextMeshProUGUI rt = HomeKit.Text(panel, resText + $"　　カケラ {Engravings.TotalFragments}", 18f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "Res");
        HomeKit.TL(rt.rectTransform, 0f, 128f, 920f, 28f);
    }

    // ─── 一覧 ───
    List<object> AllItems()
    {
        InventoryManager inv = InventoryManager.Instance;
        List<object> list = new List<object>();
        if (inv == null) return list;
        if (tab == 0) foreach (InventoryItem w in inv.WeaponInventory) { if (w != null && w.weaponData != null) list.Add(w); }
        else if (tab == 1) foreach (SkillInventoryItem s in inv.SkillInventory) { if (s != null && s.skillData != null) list.Add(s); }
        else foreach (AccessoryInventoryItem a in inv.AccessoryInventory) { if (a != null && a.accessoryData != null) list.Add(a); }
        return list;
    }

    bool Pass(object o)
    {
        if (filter == "全部") return true;
        if (o is InventoryItem w)
        {
            WeaponData d = w.weaponData;
            switch (filter)
            {
                case "物理": return d.element == WeaponElement.Physical;
                case "魔法": return d.element == WeaponElement.Magic;
                case "血": return d.element == WeaponElement.Blood;
                case "攻撃": return d.weaponType == WeaponType.Attack;
                case "守り": return d.weaponType == WeaponType.Defense;
                case "近接": return d.moveType == WeaponMoveType.Melee;
                case "遠距離": return d.moveType != WeaponMoveType.Melee;
            }
        }
        else if (o is SkillInventoryItem s) return filter == HomeKinds.SkillUse(s.skillData) || filter == HomeKinds.SkillRole(s.skillData);
        else if (o is AccessoryInventoryItem a)
        {
            var main = HomeKinds.AccessoryMain(a.accessoryData, a.level);
            return filter == (main.type != null ? HomeKinds.AccessoryGroup(main.type.Value) : "その他");
        }
        return true;
    }

    void RefreshList()
    {
        HomeKit.Clear(listContent);
        rows.Clear();
        bool choosing = !decomposing && target != null && plan != null && !plan.isMax && mode == Mode.Break;
        List<object> items = new List<object>();
        if (choosing)
        {
            items.Add(target);
            foreach (object c in plan.candidates) items.Add(c);
            HomeKit.Section(listContent, "材料にできる物（同じ物）", $"{plan.candidates.Count}　押す＝材料にする", 40f);
        }
        else
        {
            foreach (object o in AllItems()) if (Pass(o)) items.Add(o);
            items.Sort((x, y) =>
            {
                int c = HomeKinds.EquippedOf(y).CompareTo(HomeKinds.EquippedOf(x));
                if (c != 0) return c;
                c = HomeKinds.RarityOf(y).CompareTo(HomeKinds.RarityOf(x));
                if (c != 0) return c;
                c = HomeKinds.LevelOf(y).CompareTo(HomeKinds.LevelOf(x));
                return c != 0 ? c : string.CompareOrdinal(HomeKinds.NameOf(x), HomeKinds.NameOf(y));
            });
            HomeKit.Section(listContent, decomposing ? "分解する物を選ぶ" : "持ち物", $"{items.Count}　押す＝{(decomposing ? "選ぶ" : "作業台へ")}　長押し＝詳細", 40f);
        }
        foreach (object o in items)
        {
            object it = o;
            int lv = HomeKinds.LevelOf(o), cap = Mathf.Min(5, HomeKinds.CapOf(o));
            HomeRow.Info i = new HomeRow.Info
            {
                item = o, icon = HomeKinds.IconOf(o), rarity = HomeKinds.RarityOf(o), level = lv,
                name = HomeKinds.NameOf(o), badges = HomeKinds.BadgesOf(o), mark = HomeKinds.Mark(o),
                equipped = HomeKinds.EquippedOf(o), selected = o == target,
                picked = decomposing ? picks.Contains(o) : IsMaterial(o),
                value = LevelCaps.BreakLabel(lv), valueLabel = lv >= 5 ? "最大" : lv >= cap ? "上限" : $"上限 突破{cap - 1}",
                onTap = () => TapRow(it), onLongPress = () => ItemSheet.Open(it),
            };
            if (choosing && o == target) { i.value = "強化する物"; i.valueLabel = ""; i.onTap = null; }
            rows.Add(HomeRow.Make(listContent, i));
        }
        if (items.Count == 0) HomeKit.Paragraph(listContent, choosing ? "同じ物を持っていない（材料が無い。足りない分はかけらで埋められる）" : "この条件の物は無い", 22f, HomeKit.Sub);
    }

    void TapRow(object o)
    {
        if (decomposing)
        {
            if (picks.Contains(o)) picks.Remove(o);
            else
            {
                string why = CannotDecompose(o);
                if (why != null) { HomeKit.Toast(why); return; }
                picks.Add(o);
            }
            Refresh();
            return;
        }
        bool choosing = target != null && plan != null && !plan.isMax && mode == Mode.Break;
        if (choosing && IsCandidate(o))
        {
            if (plan.materials.Contains(o)) plan.materials.Remove(o);
            else if (plan.materials.Count < plan.need) plan.materials.Add(o);
            else { HomeKit.Toast("もう足りている"); return; }
            plan.Recalc();
            Sound.Play(Sound.UiTap, 0.5f);
            Refresh();
            return;
        }
        SetTarget(o);
    }

    // ─── 下の一段 ───
    void RefreshFooter()
    {
        HomeKit.SetLabel(decomposeButton, decomposing ? "やめる" : "分解");
        bulkButton.interactable = !decomposing;
        string label; bool on;
        if (decomposing) { label = picks.Count > 0 ? $"分解する（{picks.Count}）" : "分解する物を選ぶ"; on = picks.Count > 0; }
        else if (mode == Mode.LevelUp)
        {
            bool can = SlotLevels.CanLevelUp(KindNow, selSlot[tab], out string why);
            label = can ? $"レベルアップ（{SlotLevels.CostOf(KindNow, selSlot[tab]):N0} G）" : why; on = can;
        }
        else if (target == null) { label = "物を選ぶ"; on = false; }
        else if (mode == Mode.Engrave) { label = "上の枠を押して付け替え"; on = false; }
        else if (plan == null || plan.isMax) { label = plan != null && plan.capped ? "上限" : "最大"; on = false; }
        else { label = "限界突破（+1）"; on = plan.CanUpgrade; }
        HomeKit.SetLabel(mainButton, label);
        mainButton.interactable = on;
    }

    void MainAction()
    {
        if (decomposing) { ConfirmDecompose(); return; }
        if (mode == Mode.LevelUp)
        {
            SlotLevels.Kind k = KindNow; int s = selSlot[tab];
            int before = SlotLevels.Get(k, s);
            if (!SlotLevels.LevelUp(k, s)) { HomeKit.Toast("レベルアップできない"); return; }
            if (GameManager.Instance != null) GameManager.Instance.onCurrencyChanged?.Invoke();
            if (SaveManager.Instance != null) SaveManager.Instance.Save();
            HomeKit.Toast($"{SlotLevels.Name(k)}の枠{s + 1} が Lv{before} → Lv{SlotLevels.Get(k, s)} になった");
            Refresh();
            return;
        }
        if (plan == null || !plan.CanUpgrade) return;
        object t = target;
        int from = HomeKinds.LevelOf(t);
        if (!Synthesis.Execute(plan)) { HomeKit.Toast("足りない物がある"); return; }
        if (GameManager.Instance != null) GameManager.Instance.onCurrencyChanged?.Invoke();
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        HomeKit.Toast($"{HomeKinds.NameOf(t)} が {LevelCaps.BreakLabel(from)} → {LevelCaps.BreakLabel(HomeKinds.LevelOf(t))} になった");
        RebuildPlan();
        Refresh();
    }

    // ─── 分解 ───
    void ToggleDecompose()
    {
        decomposing = !decomposing;
        picks.Clear();
        Refresh();
    }

    static string CannotDecompose(object o)
    {
        if (HomeKinds.EquippedOf(o)) return "装備中の物は分解できない";
        if (HomeKinds.FavoriteOf(o)) return "お気に入りの物は分解できない";
        if (HomeKinds.LockedOf(o)) return "ロック中の物は分解できない";
        return null;
    }

    static int DecomposeGold(int level) => level switch { 1 => 50, 2 => 120, 3 => 250, 4 => 450, 5 => 700, _ => 50 };
    static int DecomposeShards(int level) => level switch { 1 => 1, 2 => 3, 3 => 6, 4 => 10, 5 => 15, _ => 1 };

    string DecomposeSummary()
    {
        if (picks.Count == 0) return "選んだ物：0";
        int g = 0, sh = 0, eng = 0;
        foreach (object o in picks)
        {
            int lv = HomeKinds.LevelOf(o); g += DecomposeGold(lv); sh += DecomposeShards(lv);
            if (o is InventoryItem w && w.engravings != null) foreach (UniqueEffect e in w.engravings) if (e != null && e.effectType != UniqueEffectType.None) eng++;
        }
        return $"{picks.Count}個 → ゴールド +{g:N0}　かけら +{sh}" + (eng > 0 ? $"　刻印のカケラ +{eng}" : "");
    }

    void ConfirmDecompose()
    {
        HomeKit.Confirm(ModalLayer, "分解する？", $"{DecomposeSummary()}\n分解した物は戻らない", "分解する", () =>
        {
            InventoryManager inv = InventoryManager.Instance;
            if (inv == null) return;
            int g = 0, sh = 0, done = 0;
            Dictionary<UniqueEffectType, int> frag = new Dictionary<UniqueEffectType, int>();
            foreach (object o in new List<object>(picks))
            {
                int lv = HomeKinds.LevelOf(o);
                bool ok = false;
                if (o is InventoryItem w) { if (inv.WeaponInventory.Remove(w)) { ok = true; foreach (var kv in Engravings.Salvage(w)) frag[kv.Key] = (frag.TryGetValue(kv.Key, out int n) ? n : 0) + kv.Value; } }
                else if (o is SkillInventoryItem s) { ok = inv.SkillInventory.Remove(s); if (ok) SkillEngravings.Salvage(s); }   // ★ 2026-11-13 紋のカケラ
                else if (o is AccessoryInventoryItem a) ok = inv.AccessoryInventory.Remove(a);
                if (!ok) continue;
                done++; g += DecomposeGold(lv); sh += DecomposeShards(lv);
                if (o == target) target = null;
            }
            if (done > 0 && GameManager.Instance != null)
            {
                GameManager.Instance.AddGold(g);
                GameManager.Instance.skillPoints += sh;
                GameManager.Instance.onCurrencyChanged?.Invoke();
                Sound.Play(Sound.UiDecompose);
                if (SaveManager.Instance != null) SaveManager.Instance.Save();
            }
            picks.Clear(); decomposing = false;
            HomeKit.Toast($"{done}個を分解：ゴールド +{g:N0}　かけら +{sh}");
            RebuildPlan();
            Refresh();
        }, "やめる", true);
    }

    public RectTransform FindListCard(object item)
    {
        foreach (HomeRow r in rows) if (r != null && r.Item == item && r.gameObject.activeInHierarchy) return (RectTransform)r.transform;
        return null;
    }
}
