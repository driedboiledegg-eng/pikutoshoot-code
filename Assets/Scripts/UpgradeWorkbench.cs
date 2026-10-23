using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// ★ 強化（合成）の作業台（2026-10-23、UI/Workbench）
//   画面の上半分が作業台、下半分が持ち物の一覧（クイック装備の小さな札）。
//   ・一覧の札を押す：何も選んでいない／別の物 → 作業台の真ん中に「強化する物」として置く
//                     強化する物と同じ物 → 左の材料の置き場へ移る（一覧からは消える）
//   ・材料の置き場の札を押す → 一覧へ戻る
//   ・右の台の上の「合成した後」のカードを押す → 合成（Lv2 以上の材料がある時は確かめる）。長押し → 詳細
//   ・材料がそろうと矢印が光る。足りない分は、今までどおりスキルのかけらで埋める
public class UpgradeWorkbench : MonoBehaviour
{
    UpgradePanelUI owner;
    object target;
    Synthesis.Plan plan;

    RectTransform root;
    ItemCardView targetCard, resultCard;
    RectTransform targetRect, resultRect, slotRow;
    Image arrow, pedestal;
    TextMeshProUGUI hint, status, goldText, maxText;
    readonly List<GameObject> slotObjects = new List<GameObject>();
    GameObject confirmDialog;

    public const float Height = 700f;   // 作業台の高さ（上のタブの下から）

    public static UpgradeWorkbench Attach(UpgradePanelUI owner, RectTransform panel, float top)
    {
        if (owner == null || panel == null || UIArt.Get("Workbench/workbench") == null) return null;
        UpgradeWorkbench w = panel.GetComponent<UpgradeWorkbench>();
        if (w != null) return w;
        w = panel.gameObject.AddComponent<UpgradeWorkbench>();
        w.owner = owner;
        w.Build(panel, top);
        w.Refresh();
        return w;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 組み立て
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void Build(RectTransform panel, float top)
    {
        root = UITheme.NewRect("Workbench", panel);
        UITheme.PlaceTopStretch(root, 0f, top, Height);

        // 台（いちばん後ろ。下の端にそろえて横いっぱい）
        Sprite benchSprite = UIArt.Get("Workbench/workbench");
        Image bench = UIArt.Icon(root, benchSprite, "Bench");
        bench.preserveAspect = false;
        RectTransform br = bench.rectTransform;
        br.anchorMin = new Vector2(0f, 0f); br.anchorMax = new Vector2(1f, 0f);
        br.pivot = new Vector2(0.5f, 0f);
        br.offsetMin = new Vector2(-10f, 0f); br.offsetMax = new Vector2(10f, 0f);
        br.anchoredPosition = new Vector2(0f, 46f);
        br.sizeDelta = new Vector2(br.sizeDelta.x, 330f);

        // 左：材料の置き場（必要な数だけ、2列）
        slotRow = UITheme.NewRect("Materials", root);
        slotRow.anchorMin = slotRow.anchorMax = new Vector2(0f, 1f);
        slotRow.pivot = new Vector2(0f, 1f);
        slotRow.anchoredPosition = new Vector2(24f, -150f);
        slotRow.sizeDelta = new Vector2(262f, 280f);
        GridLayoutGroup g = slotRow.gameObject.AddComponent<GridLayoutGroup>();
        g.cellSize = new Vector2(124f, 130f);
        g.spacing = new Vector2(10f, 10f);
        g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        g.constraintCount = 2;
        g.childAlignment = TextAnchor.MiddleCenter;
        TextMeshProUGUI matLabel = UITheme.NewText(root, "材 料", 28f, UITheme.LightText, TextAlignmentOptions.Center, "MaterialsLabel");
        matLabel.fontStyle = FontStyles.Bold;
        TextOutline.Set(matLabel, 0.25f, new Color32(30, 14, 6, 255));
        UITheme.PlaceTopLeft(matLabel.rectTransform, 24f, 104f, 262f, 40f);

        // 真ん中：強化する物
        targetRect = UITheme.NewRect("Target", root);
        targetRect.anchorMin = targetRect.anchorMax = new Vector2(0.5f, 1f);
        targetRect.pivot = new Vector2(0.5f, 1f);
        targetRect.anchoredPosition = new Vector2(-80f, -20f);
        targetRect.sizeDelta = new Vector2(250f, 400f);
        targetCard = ItemCardView.Attach(UITheme.NewRect("Card", targetRect).gameObject);
        UITheme.Stretch((RectTransform)targetCard.transform);

        hint = UITheme.NewText(root, "下の一覧から\n強化する物を選ぶ", 30f, UITheme.LightText, TextAlignmentOptions.Center, "Hint");
        hint.fontStyle = FontStyles.Bold;
        TextOutline.Set(hint, 0.25f, new Color32(30, 14, 6, 255));
        hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        hint.rectTransform.pivot = new Vector2(0.5f, 1f);
        hint.rectTransform.anchoredPosition = new Vector2(-80f, -140f);
        hint.rectTransform.sizeDelta = new Vector2(320f, 120f);

        // 矢印
        arrow = UIArt.Icon(root, UIArt.Get("Workbench/arrow_off"), "Arrow");
        RectTransform ar = arrow.rectTransform;
        ar.anchorMin = ar.anchorMax = new Vector2(0.5f, 1f);
        ar.anchoredPosition = new Vector2(100f, -230f);
        ar.sizeDelta = new Vector2(120f, 85f);

        // 右：合成した後（台の上）
        pedestal = UIArt.Icon(root, UIArt.Get("Workbench/pedestal"), "Pedestal");
        RectTransform pr = pedestal.rectTransform;
        pr.anchorMin = pr.anchorMax = new Vector2(1f, 1f);
        pr.pivot = new Vector2(1f, 1f);
        pr.anchoredPosition = new Vector2(-14f, -40f);
        pr.sizeDelta = new Vector2(300f, 342f);

        resultRect = UITheme.NewRect("Result", root);
        resultRect.anchorMin = resultRect.anchorMax = new Vector2(1f, 1f);
        resultRect.pivot = new Vector2(0.5f, 1f);
        resultRect.anchoredPosition = new Vector2(-164f, -60f);
        resultRect.sizeDelta = new Vector2(190f, 236f);
        Image hit = resultRect.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);
        Button doIt = resultRect.gameObject.AddComponent<Button>();
        doIt.transition = Selectable.Transition.None;
        doIt.onClick.AddListener(OnResultTapped);
        resultCard = ItemCardView.Attach(UITheme.NewRect("Card", resultRect).gameObject);
        UITheme.Stretch((RectTransform)resultCard.transform);
        foreach (Graphic gr in resultCard.GetComponentsInChildren<Graphic>(true)) gr.raycastTarget = false;

        maxText = UITheme.NewText(resultRect, "MAX", 50f, UITheme.Gold, TextAlignmentOptions.Center, "Max");
        maxText.fontStyle = FontStyles.Bold;
        TextOutline.Set(maxText, 0.3f, new Color32(30, 14, 6, 255));
        UITheme.Stretch(maxText.rectTransform);

        // 要るゴールド（台の下）
        Image plate = UIArt.Icon(root, UIArt.Get("Workbench/cost_plate"), "Cost");
        plate.type = Image.Type.Sliced; plate.pixelsPerUnitMultiplier = 0.3f; plate.preserveAspect = false;
        RectTransform cr = plate.rectTransform;
        cr.anchorMin = cr.anchorMax = new Vector2(1f, 1f);
        cr.pivot = new Vector2(0.5f, 1f);
        cr.anchoredPosition = new Vector2(-164f, -392f);
        cr.sizeDelta = new Vector2(250f, 64f);
        goldText = UITheme.NewText(cr, "", 28f, new Color(0.3f, 0.16f, 0.04f), TextAlignmentOptions.Center, "Gold");
        goldText.fontStyle = FontStyles.Bold;
        UITheme.Inset(goldText.rectTransform, 64f, 4f, 10f, 4f);

        // いちばん下の説明（材料の数・かけら）
        status = UITheme.NewText(root, "", 26f, UITheme.LightText, TextAlignmentOptions.Center, "Status");
        status.enableAutoSizing = true; status.fontSizeMin = 16f; status.fontSizeMax = 26f;
        TextOutline.Set(status, 0.25f, new Color32(30, 14, 6, 255));
        UITheme.PlaceBottomStretch(status.rectTransform, 20f, 0f, 44f);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 一覧の札が押された
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public void Pick(object item)
    {
        if (item == null) return;
        if (target == null || !SameKind(item, target) || ReferenceEquals(item, target))
        {
            SetTarget(item);
            return;
        }
        if (plan == null || plan.isMax) { SetTarget(item); return; }
        if (!plan.candidates.Contains(item))
        {
            Say("装備中・ロック・お気に入りの物は、材料にできません", true);
            return;
        }
        if (plan.materials.Count >= plan.need)
        {
            Say("材料はもう足りています。置き場の札を押すと一覧へ戻せます", false);
            return;
        }
        plan.materials.Add(item);
        Refresh();
        owner.RefreshListFromDetail();
    }

    // 作業台の上にある物（一覧には出さない）
    public bool IsOnBench(object item)
        => item != null && (ReferenceEquals(item, target) || (plan != null && plan.materials.Contains(item)));

    // 一覧が作り直された時：もう持っていない物を作業台から下ろす
    public void Validate()
    {
        if (target != null && !Owned(target)) { target = null; plan = null; }
        if (plan != null) plan.materials.RemoveAll(m => !Owned(m));
        Refresh();
    }

    void SetTarget(object item)
    {
        target = item;
        plan = PlanFor(item);
        if (plan != null) { plan.materials.Clear(); plan.Recalc(); }
        Refresh();
        owner.RefreshListFromDetail();
    }

    void RemoveMaterial(object m)
    {
        if (plan == null) return;
        plan.materials.Remove(m);
        Refresh();
        owner.RefreshListFromDetail();
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 見た目を今の状態に
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void Refresh()
    {
        if (root == null) return;
        bool has = target != null && plan != null;
        targetRect.gameObject.SetActive(has);
        hint.gameObject.SetActive(!has);
        resultRect.gameObject.SetActive(has);
        pedestal.color = has ? Color.white : new Color(0.75f, 0.75f, 0.75f);

        foreach (GameObject o in slotObjects) if (o != null) Destroy(o);
        slotObjects.Clear();

        if (!has)
        {
            arrow.sprite = UIArt.Get("Workbench/arrow_off");
            goldText.text = "";
            status.text = "";
            return;
        }

        int level = LevelOf(target);
        targetCard.Set(InfoFor(target, level));
        LongPressDetail.Attach(targetRect.gameObject, target);

        if (plan.isMax)
        {
            resultCard.gameObject.SetActive(false);
            maxText.gameObject.SetActive(true);
            arrow.sprite = UIArt.Get("Workbench/arrow_off");
            goldText.text = "－";
            status.text = "最大レベルです";
            status.color = UITheme.LightText;
            return;
        }

        resultCard.gameObject.SetActive(true);
        maxText.gameObject.SetActive(false);
        resultCard.Set(InfoFor(target, level + 1));
        LongPressDetail.Attach(resultRect.gameObject, target);

        // 材料の置き場：必要な数だけ。入っている物は小さな札、空きは空の枠
        for (int i = 0; i < plan.need; i++)
        {
            object m = i < plan.materials.Count ? plan.materials[i] : null;
            RectTransform slot = UITheme.NewRect("Slot", slotRow);
            Image si = slot.gameObject.AddComponent<Image>();
            si.sprite = UIArt.Get(m != null ? "Workbench/slot_filled" : "Workbench/slot_empty");
            si.preserveAspect = false;
            if (m != null)
            {
                RectTransform c = UITheme.NewRect("Card", slot);
                UITheme.Inset(c, 10f, 10f, 10f, 10f);
                ItemCardView.Attach(c.gameObject, ItemCardView.Layout.Quick).Set(InfoFor(m, LevelOf(m)));
                foreach (Graphic gr in c.GetComponentsInChildren<Graphic>(true)) gr.raycastTarget = false;
                Button b = slot.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.ColorTint;
                object captured = m;
                b.onClick.AddListener(() => RemoveMaterial(captured));
            }
            slotObjects.Add(slot.gameObject);
        }

        bool ready = plan.CanUpgrade;
        arrow.sprite = UIArt.Get(ready ? "Workbench/arrow_on" : "Workbench/arrow_off");
        int gold = GameManager.Instance != null ? GameManager.Instance.gold : 0;
        goldText.text = $"{plan.gold:N0} G";
        goldText.color = plan.enoughGold ? new Color(0.3f, 0.16f, 0.04f) : UITheme.Danger;
        status.text = plan.ChosenLine + (plan.enoughGold ? "" : $"　ゴールドが足りません（所持 {gold:N0}）");
        status.color = plan.enoughShards && plan.enoughGold ? UITheme.LightText : new Color(1f, 0.6f, 0.55f);
    }

    void Update()
    {
        // 矢印と、合成した後のカードを、そろった時にゆっくり脈打たせる
        if (plan == null || resultRect == null || !resultRect.gameObject.activeSelf) return;
        float k = plan.CanUpgrade ? 1f + 0.04f * Mathf.Sin(Time.unscaledTime * 4f) : 1f;
        resultRect.localScale = Vector3.one * k;
        arrow.rectTransform.localScale = Vector3.one * k;
    }

    void Say(string text, bool bad)
    {
        status.text = text;
        status.color = bad ? new Color(1f, 0.6f, 0.55f) : UITheme.LightText;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 合成
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void OnResultTapped()
    {
        if (plan == null || plan.isMax) return;
        plan.Recalc();
        if (!plan.CanUpgrade) { Refresh(); return; }
        List<string> leveled = new List<string>();
        foreach (object m in plan.materials)
        {
            var info = Synthesis.Describe(m);
            if (info.level >= 2) leveled.Add($"Lv{info.level} {info.name}");
        }
        if (leveled.Count > 0) { ShowConfirm(leveled); return; }
        DoSynthesis();
    }

    void DoSynthesis()
    {
        if (!Synthesis.Execute(plan)) { Refresh(); return; }
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        object t = target;
        SetTarget(t);   // 次のレベルの計画に
        Say($"合成しました！ Lv{LevelOf(t)} になった", false);
        StartCoroutine(Pop(targetRect));
    }

    System.Collections.IEnumerator Pop(RectTransform rt)
    {
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.35f)
        {
            rt.localScale = Vector3.one * (1f + 0.18f * Mathf.Sin(t * Mathf.PI));
            yield return null;
        }
        rt.localScale = Vector3.one;
    }

    void ShowConfirm(List<string> leveled)
    {
        if (confirmDialog != null) Destroy(confirmDialog);
        Canvas canvas = GetComponentInParent<Canvas>();
        Transform parent = canvas != null ? canvas.rootCanvas.transform : transform;
        Image dim = UITheme.NewPanel(parent, new Color(0.08f, 0.05f, 0.03f, 0.55f), "SynthConfirm", true);
        dim.sprite = null; dim.type = Image.Type.Simple;
        UITheme.Stretch(dim.rectTransform);
        confirmDialog = dim.gameObject;

        Image box = UITheme.NewPanel(dim.rectTransform, UITheme.Panel, "Box", true);
        RectTransform br = box.rectTransform;
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.5f);
        br.sizeDelta = new Vector2(820f, 560f);
        TextMeshProUGUI t = UITheme.NewText(br, "レベルを上げた物が材料に入っています", 34f, UITheme.Danger, TextAlignmentOptions.Center, "Title");
        UITheme.PlaceTopStretch(t.rectTransform, 30f, 40f, 50f);
        TextMeshProUGUI body = UITheme.NewText(br, string.Join("\n", leveled) + "\n\n合成すると消えてしまいます。よろしいですか？",
            28f, UITheme.Text, TextAlignmentOptions.Center, "Body");
        body.enableAutoSizing = true; body.fontSizeMin = 16f; body.fontSizeMax = 28f;
        UITheme.Stretch(body.rectTransform, 40f, 160f, 40f, 110f);

        Button no = NewButton(br, "やめる", UITheme.PanelRaised, 0.06f);
        no.onClick.AddListener(() => { Destroy(confirmDialog); confirmDialog = null; });
        Button yes = NewButton(br, "材料にする", UITheme.Accent, 0.54f);
        yes.onClick.AddListener(() => { Destroy(confirmDialog); confirmDialog = null; DoSynthesis(); });
    }

    static Button NewButton(RectTransform parent, string label, Color color, float x)
    {
        RectTransform rt = UITheme.NewRect("Button", parent);
        rt.gameObject.AddComponent<Image>();
        Button b = rt.gameObject.AddComponent<Button>();
        TextMeshProUGUI t = UITheme.NewText(rt, label, 30f, UITheme.Text, TextAlignmentOptions.Center, "Label");
        UITheme.Stretch(t.rectTransform);
        UITheme.StyleButton(b, color, color == UITheme.Accent ? Color.white : UITheme.Text, 30f, label);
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

    static bool SameKind(object a, object b)
    {
        if (a is InventoryItem wa && b is InventoryItem wb) return wa.weaponData == wb.weaponData;
        if (a is SkillInventoryItem sa && b is SkillInventoryItem sb) return sa.skillData == sb.skillData;
        if (a is AccessoryInventoryItem aa && b is AccessoryInventoryItem ab) return aa.accessoryData == ab.accessoryData;
        return false;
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

    static ItemCardView.Info InfoFor(object o, int level)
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
                gems = ItemCardView.WeaponGems(d, Mathf.Min(level, 5)),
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
