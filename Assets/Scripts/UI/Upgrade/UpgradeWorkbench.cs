using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

// ★ 強化（合成）の作業台（2026-10-23、UI/Workbench。2026-10-25 作り直し）
//   画面の上半分が作業台、下半分が持ち物の一覧。
//   ・何も選んでいない：「下の一覧から強化する物を選ぶ」（枠つき）
//   ・一覧の札を押す → 作業台の真ん中に「強化する物」を置く。材料は自動で入る（2026-11-26。装備中・ロック・お気に入りは使わない）
//   ・同じ札をもう一度押すと外れる。ほかの札を押すと、その物に替わる
//   ・材料が足りない分は、置き場にスキルのかけらの印と使う数を出す
//   ・強化する物の下：「刻印（紋）」と「強化」のボタン
//   ・右の台の上の「強化した後」のカードは、押すと詳細が見られるだけ
//   ・強化した時：材料の札がばらばらに砕けて霧のように消え、真ん中の札が光って強くなる
public class UpgradeWorkbench : MonoBehaviour
{
    UpgradePanelUI owner;
    object target;
    Synthesis.Plan plan;
    bool busy;   // 演出の間は操作しない

    RectTransform root;
    ItemCardView targetCard;
    GameObject resultTile;                    // ★ 2026-11-19 変わる所の行（UpgradeDiff）
    TextMeshProUGUI resultHead, resultRows;
    RectTransform targetRect, resultRect, slotRow, hintFrame, buttonsRow;
    Image arrow, plus;
    GameObject costPlate;
    TextMeshProUGUI status, goldText, maxText, materialsLabel;
    Button upgradeButton;
    readonly List<GameObject> slotObjects = new List<GameObject>();
    readonly List<(object item, RectTransform slot)> filledSlots = new List<(object, RectTransform)>();
    readonly List<RectTransform> shardSlots = new List<RectTransform>();   // かけらで埋める分の置き場
    GameObject confirmDialog;

    public const float Height = 560f;   // 作業台の高さ（上のタブの下から）
    const float TargetWidth = 230f, TargetHeight = 368f;

    public object Target => target;
    public Button UpgradeButton => upgradeButton;   // ★ 2026-10-29 強化のチュートリアルが使う
    public Button EngraveButton => engraveButton;   // ★ 2026-11-01 刻印のチュートリアルが使う
    Button engraveButton;
    public bool HasTarget => target != null && plan != null;

    public static UpgradeWorkbench Attach(UpgradePanelUI owner, RectTransform panel, float top)
    {
        if (owner == null || panel == null) return null;
        UpgradeWorkbench w = panel.GetComponent<UpgradeWorkbench>();
        if (w != null) return w;
        w = panel.gameObject.AddComponent<UpgradeWorkbench>();
        w.owner = owner;
        w.Build(panel, top);
        w.Refresh();
        return w;
    }

    public void SetVisible(bool on)
    {
        if (root != null) root.gameObject.SetActive(on);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 組み立て
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void Build(RectTransform panel, float top)
    {
        root = UITheme.NewRect("Workbench", panel);
        UITheme.PlaceTopStretch(root, 0f, top, Height);

        // 台（いちばん後ろ）：1 枚の板。左から「材料 ＋ 鍛える物 → 変わる所」と読む（2026-11-27 絵をやめてコードの板に）
        Image bench = Pix.Box(root, Pix.Shape.Frame, UITheme.Panel, "Bench");
        PixFit.Add(bench);
        UITheme.Stretch(bench.rectTransform, 16f, 48f, 16f, 4f);

        // 左：材料の置き場（必要な数だけ、2列）
        slotRow = UITheme.NewRect("Materials", root);
        slotRow.anchorMin = slotRow.anchorMax = new Vector2(0f, 1f);
        slotRow.pivot = new Vector2(0f, 1f);
        slotRow.anchoredPosition = new Vector2(36f, -64f);
        slotRow.sizeDelta = new Vector2(252f, 280f);
        GridLayoutGroup g = slotRow.gameObject.AddComponent<GridLayoutGroup>();
        g.cellSize = new Vector2(118f, 124f);
        g.spacing = new Vector2(10f, 10f);
        g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        g.constraintCount = 2;
        g.childAlignment = TextAnchor.UpperCenter;
        materialsLabel = UITheme.NewText(root, "材料", 26f, UITheme.SubText, TextAlignmentOptions.Center, "MaterialsLabel");
        UITheme.PlaceTopLeft(materialsLabel.rectTransform, 36f, 20f, 252f, 36f);

        // 材料と鍛える物の間の「＋」
        plus = UIArt.Icon(root, PixIcons.Get("plus"), "Plus");
        plus.color = UITheme.Dim;
        RectTransform pl = plus.rectTransform;
        pl.anchorMin = pl.anchorMax = new Vector2(0.5f, 1f);
        pl.anchoredPosition = new Vector2(-184f, -200f);
        pl.sizeDelta = new Vector2(44f, 44f);

        // 真ん中：強化する物（画面の真ん中）
        targetRect = UITheme.NewRect("Target", root);
        targetRect.anchorMin = targetRect.anchorMax = new Vector2(0.5f, 1f);
        targetRect.pivot = new Vector2(0.5f, 1f);
        targetRect.anchoredPosition = new Vector2(0f, -16f);
        targetRect.sizeDelta = new Vector2(TargetWidth, TargetHeight);
        targetCard = ItemCardView.Attach(UITheme.NewRect("Card", targetRect).gameObject);
        UITheme.Stretch((RectTransform)targetCard.transform);
        // ★ 2026-11-12 作業台の上の札（今選んでいる物）をもう一度押すと解除（「解除」ボタンと同じ）
        Image targetHit = targetRect.gameObject.AddComponent<Image>();
        targetHit.color = new Color(1f, 1f, 1f, 0f);
        Button targetBtn = targetRect.gameObject.AddComponent<Button>();
        targetBtn.transition = Selectable.Transition.None;
        targetBtn.onClick.AddListener(() => { if (!busy && HasTarget) { Say("選択を解除した", false); SetTarget(null); } });

        // 何も選んでいない時：真ん中に「ここに強化する物が入る」空の枠（材料の置き場と同じ黒い枠を大きく）
        hintFrame = UITheme.NewRect("TargetPlaceholder", root);
        hintFrame.anchorMin = hintFrame.anchorMax = new Vector2(0.5f, 1f);
        hintFrame.pivot = new Vector2(0.5f, 1f);
        hintFrame.anchoredPosition = new Vector2(0f, -16f);
        hintFrame.sizeDelta = new Vector2(TargetWidth, TargetHeight);
        Image frame = hintFrame.gameObject.AddComponent<Image>();
        Pix.Apply(frame, Pix.Shape.Well, UITheme.PanelSunken);
        PixFit.Add(frame);
        frame.raycastTarget = false;
        TextMeshProUGUI hint = UITheme.NewText(hintFrame, "下の一覧\nから選ぶ", 28f, UITheme.SubText, TextAlignmentOptions.Center, "Hint");
        hint.textWrappingMode = TextWrappingModes.Normal;
        hint.overflowMode = TextOverflowModes.Overflow;
        UITheme.Stretch(hint.rectTransform, 20f, 20f, 20f, 20f);

        // 矢印（強化する物と台の間）
        arrow = UIArt.Icon(root, PixIcons.Get("right"), "Arrow");
        arrow.color = UITheme.Dim;
        RectTransform ar = arrow.rectTransform;
        ar.anchorMin = ar.anchorMax = new Vector2(0.5f, 1f);
        ar.anchoredPosition = new Vector2(184f, -200f);
        ar.sizeDelta = new Vector2(56f, 56f);

        // 右：強化した後に変わる所。押すと詳細を見るだけ
        resultRect = UITheme.NewRect("Result", root);
        resultRect.anchorMin = resultRect.anchorMax = new Vector2(1f, 1f);
        resultRect.pivot = new Vector2(0.5f, 1f);
        resultRect.anchoredPosition = new Vector2(-162f, -16f);
        resultRect.sizeDelta = new Vector2(252f, 296f);
        Image hit = resultRect.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);
        Button detail = resultRect.gameObject.AddComponent<Button>();
        detail.transition = Selectable.Transition.None;
        detail.onClick.AddListener(() => { if (target != null && !busy) ItemDetailOverlay.Open(target, resultRect); });
        // ★ 2026-11-19 次の段の札をやめて、変わる所だけの行（前 ＞ 今 と差。新しく手に入る物は NEW）
        Image tile = Pix.Box(resultRect, Pix.Shape.Well, UITheme.PanelSunken, "Changes");
        PixFit.Add(tile);
        UITheme.Stretch(tile.rectTransform);
        resultTile = tile.gameObject;
        resultHead = UITheme.NewText(tile.rectTransform, "", 26f, UITheme.Text, TextAlignmentOptions.Center, "Head");
        resultHead.fontStyle = FontStyles.Bold; resultHead.richText = true; resultHead.raycastTarget = false;
        UITheme.PlaceTopStretch(resultHead.rectTransform, 10f, 12f, 36f);
        resultRows = UITheme.NewText(tile.rectTransform, "", 26f, UITheme.Text, TextAlignmentOptions.Top, "Rows");
        resultRows.richText = true; resultRows.raycastTarget = false;
        resultRows.textWrappingMode = TextWrappingModes.NoWrap;
        resultRows.enableAutoSizing = true; resultRows.fontSizeMin = 14f; resultRows.fontSizeMax = UITheme.Readable(26f);
        resultRows.lineSpacing = -8f;
        UITheme.Stretch(resultRows.rectTransform, 14f, 14f, 14f, 54f);

        maxText = UITheme.NewText(resultRect, "MAX", 50f, UITheme.Gold, TextAlignmentOptions.Center, "Max");
        maxText.fontStyle = FontStyles.Bold;
        UITheme.Stretch(maxText.rectTransform);

        // 要るゴールド（変わる所の下）：足りない時は赤
        Image plate = Pix.Box(root, Pix.Shape.Well, UITheme.PanelSunken, "Cost");
        PixFit.Add(plate);
        costPlate = plate.gameObject;
        RectTransform cr = plate.rectTransform;
        cr.anchorMin = cr.anchorMax = new Vector2(1f, 1f);
        cr.pivot = new Vector2(0.5f, 1f);
        cr.anchoredPosition = new Vector2(-162f, -322f);
        cr.sizeDelta = new Vector2(252f, 60f);
        Image coin = UIArt.Icon(cr, PixIcons.Get("coin"), "Coin");
        RectTransform co = coin.rectTransform;
        co.anchorMin = co.anchorMax = new Vector2(0f, 0.5f);
        co.pivot = new Vector2(0f, 0.5f);
        co.anchoredPosition = new Vector2(16f, 0f);
        co.sizeDelta = new Vector2(40f, 40f);
        goldText = UITheme.NewText(cr, "", 30f, UITheme.Gold, TextAlignmentOptions.MidlineRight, "Gold");
        goldText.fontStyle = FontStyles.Bold;
        UITheme.Inset(goldText.rectTransform, 62f, 4f, 18f, 4f);

        // 強化する物の下：赤い「解除」と「強化」
        buttonsRow = UITheme.NewRect("Buttons", root);
        buttonsRow.anchorMin = buttonsRow.anchorMax = new Vector2(0.5f, 1f);
        buttonsRow.pivot = new Vector2(0.5f, 1f);
        buttonsRow.anchoredPosition = new Vector2(0f, -(16f + TargetHeight + 10f));
        buttonsRow.sizeDelta = new Vector2(540f, 84f);
        // ★ 2026-11-26 「解除」は無くした（材料は自動で入る。作業台の札か一覧の同じ札をもう一度押すと外れる）
        // ★ 2026-11-01 武器の時だけ：刻印の付け替え（詳細の刻印の所を開く）
        engraveButton = RowButton(buttonsRow, "刻印", UITheme.PanelRaised, UITheme.Text, 0f, 180f);
        engraveButton.onClick.AddListener(() => { if (busy) return; if (target is InventoryItem w) owner.OpenEngrave(w); else if (target is SkillInventoryItem s) owner.OpenEngraveSkill(s); });   // ★ 2026-11-14 スキルは紋
        upgradeButton = RowButton(buttonsRow, "強化", UITheme.Accent, UITheme.DarkText, 192f, 348f);
        upgradeButton.onClick.AddListener(OnUpgradePressed);

        // いちばん下の説明（材料の数・かけら）
        status = UITheme.NewText(root, "", 24f, UITheme.SubText, TextAlignmentOptions.Center, "Status");
        status.enableAutoSizing = true; status.fontSizeMin = 16f; status.fontSizeMax = UITheme.Readable(24f);
        UITheme.PlaceBottomStretch(status.rectTransform, 20f, 0f, 44f);
        Relayout();
    }

    // ★ 2026-11-28 並べ直し（UI の作り直し ②-10）。前は左から「材料 ＋ 鍛える物 → 変わる所」と横に読ませていて、
    //   目が左右に行き来し、ボタンは真ん中、値段は右と散っていた。上から下へ 1 本で読む形に：
    //   ① 鍛える物（左）と、変わる所（右：突破0 ＞ 突破1・数字の今 ＞ 次）
    //   ② 材料（横に 1 列。足りない分はかけら）
    //   ③ 値段（左）・刻印・強化（右はし・琥珀）
    const float RowA = 20f, RowAH = 270f, RowB = 302f, RowBH = 118f, RowC = 432f, RowCH = 76f, Pad = 36f, TargetW = 200f;

    void Relayout()
    {
        // ① 鍛える物と変わる所
        HomeKit.TL(targetRect, Pad, RowA, TargetW, RowAH);
        HomeKit.TL(hintFrame, Pad, RowA, TargetW, RowAH);
        RectTransform ar = arrow.rectTransform;
        ar.anchorMin = ar.anchorMax = new Vector2(0f, 1f); ar.pivot = new Vector2(0.5f, 0.5f);
        ar.anchoredPosition = new Vector2(Pad + TargetW + 26f, -(RowA + RowAH * 0.5f));
        ar.sizeDelta = new Vector2(40f, 40f);
        resultRect.anchorMin = new Vector2(0f, 1f); resultRect.anchorMax = new Vector2(1f, 1f); resultRect.pivot = new Vector2(0.5f, 1f);
        resultRect.offsetMin = new Vector2(Pad + TargetW + 52f, -(RowA + RowAH)); resultRect.offsetMax = new Vector2(-Pad, -RowA);
        plus.gameObject.SetActive(false);
        // 変わる所は大きく（右の板いっぱいを使う）
        resultHead.fontSize = 34f;
        UITheme.PlaceTopStretch(resultHead.rectTransform, 10f, 16f, 46f);
        resultRows.fontSizeMax = 40f; resultRows.fontSizeMin = 18f;
        resultRows.alignment = TextAlignmentOptions.Center;
        resultRows.lineSpacing = -4f;
        UITheme.Stretch(resultRows.rectTransform, 14f, 14f, 14f, 68f);

        // 何も選んでいない時：①の場所いっぱいに、空の枠と金槌・下向きの矢印（一覧から選ぶ）
        hintFrame.anchorMin = new Vector2(0f, 1f); hintFrame.anchorMax = new Vector2(1f, 1f); hintFrame.pivot = new Vector2(0.5f, 1f);
        hintFrame.offsetMin = new Vector2(Pad, -(RowA + RowAH)); hintFrame.offsetMax = new Vector2(-Pad, -RowA);
        foreach (TextMeshProUGUI t in hintFrame.GetComponentsInChildren<TextMeshProUGUI>(true)) t.gameObject.SetActive(false);
        Image ham = HomeKit.Picture(hintFrame, PixIcons.Get("hammer"), "Hammer");
        ham.color = new Color(UITheme.SubText.r, UITheme.SubText.g, UITheme.SubText.b, 0.55f);
        HomeKit.Center(ham.rectTransform, 110f, 110f, 0f, 26f);
        Image down = HomeKit.Picture(hintFrame, PixIcons.Get("down"), "Down");
        down.color = new Color(UITheme.Gold.r, UITheme.Gold.g, UITheme.Gold.b, 0.8f);
        HomeKit.Center(down.rectTransform, 56f, 56f, 0f, -72f);
        hintDown = down.rectTransform;

        // ② 材料
        HomeKit.TL(materialsLabel.rectTransform, Pad, RowB, 110f, RowBH);
        materialsLabel.alignment = TextAlignmentOptions.Left;
        slotRow.anchorMin = new Vector2(0f, 1f); slotRow.anchorMax = new Vector2(1f, 1f); slotRow.pivot = new Vector2(0f, 1f);
        slotRow.offsetMin = new Vector2(Pad + 110f, -(RowB + RowBH)); slotRow.offsetMax = new Vector2(-Pad, -RowB);
        GridLayoutGroup g = slotRow.GetComponent<GridLayoutGroup>();
        g.constraint = GridLayoutGroup.Constraint.FixedRowCount; g.constraintCount = 1;
        g.childAlignment = TextAnchor.MiddleLeft;

        // ③ 値段・刻印・強化
        RectTransform cr = costPlate.GetComponent<RectTransform>();
        HomeKit.TL(cr, Pad, RowC, 280f, RowCH);
        buttonsRow.anchorMin = buttonsRow.anchorMax = new Vector2(1f, 1f); buttonsRow.pivot = new Vector2(1f, 1f);
        buttonsRow.anchoredPosition = new Vector2(-Pad, -RowC); buttonsRow.sizeDelta = new Vector2(540f, RowCH);
        foreach (Button b in new[] { engraveButton, upgradeButton })
        {
            if (b == null) continue;
            RectTransform br = (RectTransform)b.transform;
            br.sizeDelta = new Vector2(br.sizeDelta.x, RowCH);
            HitPad.Add(br, 4f, 18f, 4f, 10f);   // ★ 2026-12-08 押せる所を上下に広げる（上は材料の段の手前まで）
        }
    }

    RectTransform hintDown;

    static Button RowButton(RectTransform parent, string label, Color color, Color textColor, float x, float width)
    {
        RectTransform rt = UITheme.NewRect(label + "Button", parent);
        rt.gameObject.AddComponent<Image>();
        Button b = rt.gameObject.AddComponent<Button>();
        TextMeshProUGUI t = UITheme.NewText(rt, label, 32f, textColor, TextAlignmentOptions.Center, "Label");
        UITheme.Stretch(t.rectTransform);
        UITheme.StyleButton(b, color, textColor, 32f, label);
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(x, 0f);
        rt.sizeDelta = new Vector2(width, 80f);
        return b;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 一覧の札が押された
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    object lastPicked;
    float lastPickTime;

    public void Pick(object item)
    {
        if (item == null || busy) return;
        // 同じ札が一瞬で2回押されたら1回として扱う（以前は1回のタップで材料が2つ入っていた）
        if (ReferenceEquals(item, lastPicked) && Time.unscaledTime - lastPickTime < 0.25f) return;
        lastPicked = item; lastPickTime = Time.unscaledTime;

        // ★ 2026-11-26 材料は自動で入る（SetTarget）。一覧の札を押す＝その物を鍛える。同じ札をもう一度＝外す
        if (HasTarget && ReferenceEquals(item, target)) { SetTarget(null); return; }
        SetTarget(item);
    }

    // 作業台の上にある物（強化する物）
    public bool IsOnBench(object item) => item != null && ReferenceEquals(item, target);
    public bool IsMaterial(object item) => plan != null && item != null && plan.materials.Contains(item);
    public bool IsCandidate(object item) => plan != null && item != null && plan.candidates.Contains(item);

    // 一覧が作り直された時：もう持っていない物を作業台から下ろす
    public void Validate()
    {
        if (target != null && !Owned(target)) { target = null; plan = null; }
        if (plan != null) plan.materials.RemoveAll(m => !Owned(m));
        Refresh();
    }

    public void SetTarget(object item)
    {
        target = item;
        plan = item != null ? PlanFor(item) : null;
        AutoFill();
        Refresh();
        owner.RefreshListFromDetail();
    }

    // ★ 2026-11-26 材料は自動で選ぶだけ：材料にできる物（装備中・ロック・お気に入りは入らない）を、レベルの低い順に必要な数まで
    void AutoFill()
    {
        if (plan == null) return;
        plan.materials.Clear();
        if (!plan.isMax)
            for (int i = 0; i < plan.candidates.Count && plan.materials.Count < plan.need; i++) plan.materials.Add(plan.candidates[i]);
        plan.Recalc();
    }

    void RemoveMaterial(object m)
    {
        if (plan == null) return;
        plan.materials.Remove(m);
        plan.Recalc();
        Refresh();
        owner.RefreshListFromDetail();
    }

    RectTransform SlotOf(object item)
    {
        foreach (var s in filledSlots) if (ReferenceEquals(s.item, item)) return s.slot;
        return null;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 見た目を今の状態に
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void Refresh()
    {
        if (root == null) return;
        bool has = HasTarget;
        targetRect.gameObject.SetActive(has);
        hintFrame.gameObject.SetActive(!has);
        resultRect.gameObject.SetActive(has);
        buttonsRow.gameObject.SetActive(has);
        arrow.gameObject.SetActive(has);
        if (engraveButton != null)
        {
            // ★ 付け替えは2章の案内から。2026-11-14 スキルは「紋」
            engraveButton.gameObject.SetActive(has && (target is InventoryItem || target is SkillInventoryItem) && Engravings.SwapUnlocked);
            TextMeshProUGUI el = engraveButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (el != null) el.text = target is SkillInventoryItem ? "紋" : "刻印";
        }
        materialsLabel.gameObject.SetActive(true);
        if (costPlate != null) costPlate.SetActive(has);
        // 「刻印」が無い時は「強化」を真ん中に
        if (upgradeButton != null)
            ((RectTransform)upgradeButton.transform).anchoredPosition =
                new Vector2(192f, 0f);   // ★ 2026-11-28 いつも右はし（刻印が無い時はその場所が空く）

        foreach (GameObject o in slotObjects) if (o != null) Destroy(o);
        slotObjects.Clear();
        filledSlots.Clear();
        shardSlots.Clear();

        if (!has)
        {
            GridLayoutGroup g0 = slotRow.GetComponent<GridLayoutGroup>();
            if (g0 != null) { g0.cellSize = new Vector2(108f, 112f); g0.spacing = new Vector2(10f, 10f); }
            // 材料の置き場：選ぶ前も、材料が入る空の枠を1つ置いておく
            RectTransform slot = UITheme.NewRect("Slot", slotRow);
            Image si = slot.gameObject.AddComponent<Image>();
            Pix.Apply(si, Pix.Shape.Well, UITheme.PanelSunken);
            PixFit.Add(si);
            si.raycastTarget = false;
            slotObjects.Add(slot.gameObject);
            arrow.color = UITheme.Dim;
            goldText.text = "";
            status.text = "";
            return;
        }

        int level = LevelOf(target);
        targetCard.Set(InfoFor(target, level));
        LongPressDetail.Attach(targetRect.gameObject, target);

        if (plan.isMax)
        {
            resultTile.SetActive(false);
            maxText.gameObject.SetActive(true);
            arrow.color = UITheme.Dim;
            goldText.text = "－";
            goldText.color = UITheme.Dim;
            status.text = plan.capped ? $"上限 Lv{plan.cap}（亡者の市で上限を上げられる）" : "最大レベルです";
            status.color = UITheme.SubText;
            upgradeButton.interactable = false;
            return;
        }

        resultTile.SetActive(true);
        maxText.gameObject.SetActive(false);
        ShowChanges(level);

        // 材料の置き場：必要な数だけ。入っている物は小さな札、足りない分はかけらの印と使う数
        int shards = GameManager.Instance != null ? GameManager.Instance.skillPoints : 0;
        int firstShardSlot = Mathf.Max(plan.materials.Count, 1);   // ★ 2026-10-26 1つ目は必ず同じ物
        // ★ 2026-10-26：必要な数が倍（最大8個）になったので、5個以上は小さく3列にする
        GridLayoutGroup grid = slotRow.GetComponent<GridLayoutGroup>();
        if (grid != null)
        {
            // ★ 2026-11-28 横に 1 列。7 個以上は少し小さく
            bool many = plan.need > 6;
            grid.cellSize = many ? new Vector2(94f, 100f) : new Vector2(108f, 112f);
            grid.spacing = new Vector2(many ? 8f : 10f, 0f);
        }
        for (int i = 0; i < plan.need; i++)
        {
            object m = i < plan.materials.Count ? plan.materials[i] : null;
            RectTransform slot = UITheme.NewRect("Slot", slotRow);
            Image si = slot.gameObject.AddComponent<Image>();
            Pix.Apply(si, Pix.Shape.Well, m != null ? UITheme.Panel : UITheme.PanelSunken);
            PixFit.Add(si);
            if (m != null)
            {
                RectTransform c = UITheme.NewRect("Card", slot);
                UITheme.Inset(c, 6f, 6f, 6f, 6f);
                ItemCardView.Attach(c.gameObject, ItemCardView.Layout.Quick).Set(InfoFor(m, LevelOf(m)));
                foreach (Graphic gr in c.GetComponentsInChildren<Graphic>(true)) gr.raycastTarget = false;
                filledSlots.Add((m, slot));
            }
            else if (i == 0)
            {
                // ★ 2026-10-26：1つ目は必ず同じ物（かけらでは埋められない）
                TextMeshProUGUI need = UITheme.NewText(slot, "同じ物\nが必要", plan.need > 4 ? 18f : 24f,
                    UITheme.Gold, TextAlignmentOptions.Center, "NeedCopy");
                need.textWrappingMode = TextWrappingModes.Normal;
                need.overflowMode = TextOverflowModes.Overflow;
                UITheme.Stretch(need.rectTransform, 4f, 4f, 4f, 4f);
            }
            else
            {
                // かけらで埋める分（枠が増えるほど多く要る：1枠目＝1個分、2枠目＝2個分…）
                int shardEach = Synthesis.ShardsForSlot(i - firstShardSlot + 1, plan.rarity);
                Image shard = UIArt.Icon(slot, UIArt.Get("Icons/icon_shard"), "Shard");
                RectTransform sr = shard.rectTransform;
                sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0.62f);
                sr.sizeDelta = new Vector2(56f, 56f);
                TextMeshProUGUI n = UITheme.NewText(slot, $"×{shardEach}", 26f,
                    shards >= plan.shardCost ? UITheme.Text : UITheme.Danger, TextAlignmentOptions.Center, "ShardCount");
                n.fontStyle = FontStyles.Bold;
                RectTransform nr = n.rectTransform;
                nr.anchorMin = new Vector2(0f, 0f); nr.anchorMax = new Vector2(1f, 0.38f);
                nr.offsetMin = nr.offsetMax = Vector2.zero;
                shardSlots.Add(slot);
            }
            slotObjects.Add(slot.gameObject);
        }

        bool ready = plan.CanUpgrade;
        arrow.color = ready ? UITheme.Gold : UITheme.Dim;
        upgradeButton.interactable = ready;
        goldText.text = $"{plan.gold:N0} G";
        goldText.color = plan.enoughGold ? UITheme.Gold : UITheme.Danger;
        status.text = plan.ChosenLine;   // ★ 2026-11-27 「ゴールドが足りません」の字は消した（値段が赤くなる）
        status.color = plan.enoughShards && plan.hasRequiredCopy ? UITheme.SubText : UITheme.Danger;   // ゴールドが足りない時は値段だけ赤（材料の行は赤くしない）
    }

    void Update()
    {
        if (hintDown != null && hintFrame.gameObject.activeSelf) hintDown.anchoredPosition = new Vector2(0f, -72f + 8f * Mathf.Sin(Time.unscaledTime * 3f));   // 下の一覧へ誘う
        // 矢印と強化ボタンを、そろった時にゆっくり脈打たせる
        if (plan == null || busy || resultRect == null || !resultRect.gameObject.activeSelf) return;
        float k = plan.CanUpgrade ? 1f + 0.04f * Mathf.Sin(Time.unscaledTime * 4f) : 1f;
        arrow.rectTransform.localScale = Vector3.one * (1f + (k - 1f) * 3f);   // 矢印だけ（ボタンは押した時の沈みと重なるので動かさない）
    }

    void Say(string text, bool bad)
    {
        status.text = text;
        status.color = bad ? UITheme.Danger : UITheme.SubText;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 強化
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void OnUpgradePressed()
    {
        if (busy || plan == null || plan.isMax) return;
        plan.Recalc();
        if (!plan.CanUpgrade) { Refresh(); return; }
        List<string> leveled = new List<string>();
        foreach (object m in plan.materials)
        {
            var info = Synthesis.Describe(m);
            if (info.level >= 2) leveled.Add($"Lv{info.level} {info.name}");
        }
        if (leveled.Count > 0) { ShowConfirm(leveled); return; }
        StartCoroutine(DoSynthesis());
    }

    IEnumerator DoSynthesis()
    {
        busy = true;
        // 材料の札の位置を覚えておく（強化すると持ち物から消えるので）
        List<(Vector3 pos, Vector2 size, Sprite icon)> shards = new List<(Vector3, Vector2, Sprite)>();
        foreach (var s in filledSlots)
            if (s.slot != null)
                shards.Add((s.slot.position, s.slot.rect.size, Synthesis.Describe(s.item).icon));
        // ★ かけらで埋めた分も、かけらが砕けて消える（青い結晶のかけら）
        List<(Vector3 pos, Vector2 size)> crystalSlots = new List<(Vector3, Vector2)>();
        foreach (RectTransform r in shardSlots)
            if (r != null) crystalSlots.Add((r.position, r.rect.size));

        int levelBefore = LevelOf(target);
        if (!Synthesis.Execute(plan)) { busy = false; Refresh(); yield break; }
        if (SaveManager.Instance != null) SaveManager.Instance.Save();

        // ① 材料がばらばらに砕けて、真ん中へ吸い込まれながら霧のように消える
        foreach (var s in filledSlots) if (s.slot != null) s.slot.gameObject.SetActive(false);
        foreach (RectTransform r in shardSlots) if (r != null) r.gameObject.SetActive(false);
        foreach (var sh in shards) StartCoroutine(Shatter(sh.pos, sh.size, sh.icon));
        foreach (var cs in crystalSlots) StartCoroutine(Shatter(cs.pos, cs.size, null, crystal: true));
        yield return new WaitForSecondsRealtime(0.55f);

        // ② 真ん中の札が光って強くなる
        yield return StartCoroutine(Glow(targetRect));

        object t = target;
        busy = false;
        SetTarget(t);   // 次のレベルの計画に
        Say($"限界突破しました！ {LevelCaps.BreakLabel(LevelOf(t))} になった", false);
        // ★ 2026-11-19 変わった所だけの札を出す（前は詳細の画面が全部開いていた）。札の「詳細」で詳細へ
        Canvas canvas = GetComponentInParent<Canvas>();
        UpgradeChangeCard.Open(canvas != null ? canvas.rootCanvas.transform : transform, t, levelBefore, LevelOf(t),
            () => owner.OpenDetailAfterUpgrade(t, levelBefore),
            HomeKinds.EquippedOf(t) ? null : (System.Action)(() => EquipSheets.GoEquip(t)));   // ★ 2026-12-15 付けていない物：装備の画面でその物を選んだ状態に（何と入れ替えるかを選ぶだけ）
    }

    // ★ 2026-11-19 作業台の右：強化で変わる所だけ（4 行まで。多ければ「ほか n」）
    void ShowChanges(int level)
    {
        const int Max = 4;
        string gold = UpgradeChangeCard.GoldHex, sub = "#" + ColorUtility.ToHtmlStringRGB(UITheme.SubText);
        resultHead.text = $"{LevelCaps.BreakLabel(level)} ＞ <color={gold}>{LevelCaps.BreakLabel(level + 1)}</color>";
        List<UpgradeDiff.Row> rows = UpgradeDiff.Rows(target, level, level + 1);
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < rows.Count && i < Max; i++)
        {
            UpgradeDiff.Row r = rows[i];
            if (i > 0) sb.Append('\n');
            sb.Append($"<size=70%><color={sub}>{r.label}</color></size>\n");
            if (r.isNew) sb.Append($"<color={gold}><size=70%>NEW</size></color> <b>{r.after}</b>");
            else
            {
                sb.Append($"<size=80%>{r.before} ＞</size> <b>{r.after}</b>");
                if (!string.IsNullOrEmpty(r.delta)) sb.Append($" <color={gold}><size=80%>{r.delta}</size></color>");
            }
        }
        if (rows.Count > Max) sb.Append($"\n<size=70%><color={sub}>ほか {rows.Count - Max}</color></size>");
        resultRows.text = sb.ToString();
    }

    // 札のかけら：小さな四角が飛び散り、少し回りながら真ん中の札の方へ流れて、薄れて消える
    IEnumerator Shatter(Vector3 center, Vector2 size, Sprite icon, bool crystal = false)
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        Transform layer = canvas != null ? canvas.rootCanvas.transform : root;
        const int Pieces = 14;
        List<(RectTransform rt, Image img, Vector2 v, float spin)> pieces = new List<(RectTransform, Image, Vector2, float)>();
        for (int i = 0; i < Pieces; i++)
        {
            RectTransform p = UITheme.NewRect("Shard", layer);
            Image img = p.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            img.color = crystal
                ? (i % 3 == 0 ? new Color(0.55f, 0.85f, 1f) : i % 3 == 1 ? new Color(0.3f, 0.55f, 1f) : new Color(0.9f, 0.97f, 1f))   // かけら：青い結晶
                : (i % 3 == 0 ? UITheme.Gold : i % 3 == 1 ? UITheme.PanelRaised : UITheme.LightText);
            if (crystal) p.localRotation = Quaternion.Euler(0f, 0f, 45f);   // ひし形
            p.position = center + (Vector3)(Random.insideUnitCircle * size.x * 0.3f * p.lossyScale.x);
            float s = Random.Range(10f, 22f);
            p.sizeDelta = new Vector2(s, s);
            Vector2 v = Random.insideUnitCircle.normalized * Random.Range(180f, 420f);
            pieces.Add((p, img, v, Random.Range(-540f, 540f)));
        }
        Vector3 goal = targetRect != null ? targetRect.TransformPoint(targetRect.rect.center) : center;
        for (float t = 0f; t < 0.9f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.9f;
            foreach (var pc in pieces)
            {
                if (pc.rt == null) continue;
                Vector3 drift = (Vector3)(pc.v * Time.unscaledDeltaTime * (1f - k)) * pc.rt.lossyScale.x;
                pc.rt.position = Vector3.Lerp(pc.rt.position + drift, goal, k * k * 0.12f);
                pc.rt.Rotate(0f, 0f, pc.spin * Time.unscaledDeltaTime);
                Color c = pc.img.color; c.a = 1f - k; pc.img.color = c;
                pc.rt.localScale = Vector3.one * (1f - 0.6f * k);
            }
            yield return null;
        }
        foreach (var pc in pieces) if (pc.rt != null) Destroy(pc.rt.gameObject);
    }

    // 真ん中の札が光る：白く光って大きく脈打ち、光の輪が広がる
    IEnumerator Glow(RectTransform card)
    {
        Image flash = UITheme.NewPanel(card, new Color(1f, 1f, 0.85f, 0f), "UpgradeFlash");
        flash.sprite = GeneratedSprites.RadialGlow;
        flash.type = Image.Type.Simple;
        flash.raycastTarget = false;
        RectTransform fr = flash.rectTransform;
        fr.anchorMin = fr.anchorMax = new Vector2(0.5f, 0.5f);
        fr.sizeDelta = new Vector2(TargetWidth * 1.8f, TargetWidth * 1.8f);
        Image ring = UITheme.NewPanel(card, new Color(1f, 0.85f, 0.4f, 0f), "UpgradeRing");
        ring.sprite = SkillFx.SoftRing != null ? SkillFx.SoftRing : GeneratedSprites.RadialGlow;
        ring.type = Image.Type.Simple;
        ring.raycastTarget = false;
        RectTransform rr = ring.rectTransform;
        rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0.5f);
        for (float t = 0f; t < 0.7f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.7f;
            card.localScale = Vector3.one * (1f + 0.16f * Mathf.Sin(k * Mathf.PI));
            flash.color = new Color(1f, 1f, 0.85f, 0.9f * Mathf.Sin(k * Mathf.PI));
            float d = Mathf.Lerp(TargetWidth * 0.6f, TargetWidth * 2.2f, k);
            rr.sizeDelta = new Vector2(d, d);
            ring.color = new Color(1f, 0.85f, 0.4f, 0.9f * (1f - k));
            yield return null;
        }
        card.localScale = Vector3.one;
        Destroy(flash.gameObject);
        Destroy(ring.gameObject);
    }

    // 札が一覧から材料の置き場へ飛んでいく（置き場の札は、飛んできた札が着くまで隠しておく）
    IEnumerator FlyToSlot(object item, RectTransform from, RectTransform to)
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        Transform layer = canvas != null ? canvas.rootCanvas.transform : root;
        Transform slotCard = to.Find("Card");
        if (slotCard != null) slotCard.gameObject.SetActive(false);

        RectTransform ghost = UITheme.NewRect("FlyingCard", layer);
        ItemCardView.Attach(ghost.gameObject, ItemCardView.Layout.Quick).Set(InfoFor(item, LevelOf(item)));
        foreach (Graphic gr in ghost.GetComponentsInChildren<Graphic>(true)) gr.raycastTarget = false;
        Vector3 start = from.TransformPoint(from.rect.center);
        Vector3 end = to.TransformPoint(to.rect.center);
        Vector2 startSize = from.rect.size, endSize = to.rect.size * 0.84f;
        for (float t = 0f; t < 0.32f; t += Time.unscaledDeltaTime)
        {
            float k = 1f - Mathf.Pow(1f - t / 0.32f, 3f);
            ghost.position = Vector3.Lerp(start, end, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 60f * ghost.lossyScale.y;
            ghost.sizeDelta = Vector2.Lerp(startSize, endSize, k);
            yield return null;
        }
        Destroy(ghost.gameObject);
        if (slotCard != null) slotCard.gameObject.SetActive(true);
    }

    void ShowConfirm(List<string> leveled)
    {
        if (confirmDialog != null) Destroy(confirmDialog);
        Canvas canvas = GetComponentInParent<Canvas>();
        Transform parent = canvas != null ? canvas.rootCanvas.transform : transform;
        Image dim = UITheme.NewPanel(parent, HomeKit.Dim, "SynthConfirm", true);
        dim.sprite = null; dim.type = Image.Type.Simple;
        UITheme.Stretch(dim.rectTransform);
        confirmDialog = dim.gameObject;

        Image box = UITheme.NewPanel(dim.rectTransform, UITheme.Panel, "Box", true);
        RectTransform br = box.rectTransform;
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.5f);
        br.sizeDelta = new Vector2(820f, 560f);
        TextMeshProUGUI t = UITheme.NewText(br, "育てた物が材料に入っている", 34f, UITheme.Danger, TextAlignmentOptions.Center, "Title");
        UITheme.PlaceTopStretch(t.rectTransform, 30f, 40f, 50f);
        TextMeshProUGUI body = UITheme.NewText(br, string.Join("\n", leveled) + "\n\n消える",
            28f, UITheme.Text, TextAlignmentOptions.Center, "Body");
        body.enableAutoSizing = true; body.fontSizeMin = 16f; body.fontSizeMax = UITheme.Readable(28f);
        UITheme.Stretch(body.rectTransform, 40f, 160f, 40f, 110f);

        Button no = DialogButton(br, "やめる", UITheme.PanelRaised, 0.06f);
        no.onClick.AddListener(() => { Destroy(confirmDialog); confirmDialog = null; });
        Button yes = DialogButton(br, "強化する", UITheme.Accent, 0.54f);
        yes.onClick.AddListener(() => { Destroy(confirmDialog); confirmDialog = null; StartCoroutine(DoSynthesis()); });
    }

    public static Button DialogButton(RectTransform parent, string label, Color color, float x)
    {
        RectTransform rt = UITheme.NewRect("Button", parent);
        rt.gameObject.AddComponent<Image>();
        Button b = rt.gameObject.AddComponent<Button>();
        TextMeshProUGUI t = UITheme.NewText(rt, label, 30f, UITheme.Text, TextAlignmentOptions.Center, "Label");
        UITheme.Stretch(t.rectTransform);
        UITheme.StyleButton(b, color, color == UITheme.Accent || color == UITheme.Danger ? Color.white : UITheme.Text, 30f, label);
        rt.anchorMin = new Vector2(x, 0.06f); rt.anchorMax = new Vector2(x + 0.4f, 0.06f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.sizeDelta = new Vector2(0f, 100f);
        return b;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 物ごとの違い
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    static Synthesis.Plan PlanFor(object o)
    {
        if (o is InventoryItem w) return Synthesis.ForWeapon(w);
        if (o is SkillInventoryItem s) return Synthesis.ForSkill(s);
        if (o is AccessoryInventoryItem a) return Synthesis.ForAccessory(a);
        return null;
    }

    static int LevelOf(object o) => Synthesis.Describe(o).level;

    static bool Owned(object o)
    {
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null) return false;
        if (o is InventoryItem w) return inv.WeaponInventory.Contains(w);
        if (o is SkillInventoryItem s) return inv.SkillInventory.Contains(s);
        if (o is AccessoryInventoryItem a) return inv.AccessoryInventory.Contains(a);
        return false;
    }

    public static ItemCardView.Info InfoFor(object o, int level)
    {
        if (o is InventoryItem w && w.weaponData != null)
        {
            WeaponData d = w.weaponData;
            return new ItemCardView.Info
            {
                icon = d.iconSprite != null ? d.iconSprite : d.weaponSprite,
                name = d.weaponName,
                levelLabel = $"Lv {Mathf.Min(level, 5)}",
                rarity = (int)d.rarity,
                badges = new[] { ItemCardView.ElementBadge(d.element), ItemCardView.WeaponTypeBadge(d.weaponType), ItemCardView.MoveTypeBadge(d.moveType) },
                gems = ItemCardView.WeaponGems(w, Mathf.Min(level, 5)),   // ★ 2026-11-01 この1本の刻印
                equipped = w.isEquipped,
            };
        }
        if (o is SkillInventoryItem s && s.skillData != null)
            return new ItemCardView.Info
            {
                icon = s.skillData.iconSprite,
                name = s.skillData.skillName,
                levelLabel = $"Lv {Mathf.Min(level, 5)}",
                rarity = s.skillData.rarity,
                badges = ItemCardView.SkillBadges(s.skillData),
                equipped = s.isEquipped,
            };
        if (o is AccessoryInventoryItem a && a.accessoryData != null)
            return new ItemCardView.Info
            {
                icon = a.accessoryData.iconSprite,
                name = a.accessoryData.accessoryName,
                levelLabel = $"Lv {Mathf.Min(level, 5)}",
                subLabel = a.accessoryData.GetEffectDescription(Mathf.Min(level, 5)),
                rarity = a.accessoryData.rarity,
                equipped = a.isEquipped,
            };
        return new ItemCardView.Info();
    }
}
