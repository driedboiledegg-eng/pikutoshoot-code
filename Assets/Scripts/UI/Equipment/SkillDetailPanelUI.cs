using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スキルの詳細・強化（2026-10-27 作り直し。武器の詳細と同じ部品：DetailKit）
//   ・「現在のLv／次のLv」のタブをやめ、1画面で「今 → 次」（上がる所は緑）
//   ・白い四角の絵をやめ、レア度の枠に入れたアイコン。名前・レア度・Lv（●●○○○）・1〜2行の説明・★と鍵
//   ・いちばん大事な数字（ダメージ・回復）を大きく。MP・CT・範囲・持続は小さなタイル（×1.0 や 0 は出さない）
//   ・特殊効果は札（デバフは赤、次のLvで付く物は緑、まだの物は灰色で「LvN」）
//   ・合成は材料の枠とゴールドだけ（長い説明は「？」）
// 画面はコードで組み立てる。シーンに置いてあった古い部品は隠す（Inspector の参照は残っていても使わない）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SkillDetailPanelUI : MonoBehaviour
{
    // 以前のシーンの部品（残っていても使わない。消すとシーンの参照が切れるので残す）
    [Header("=== 以前の部品（使わない） ===")]
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI levelText;
    public Image iconImage;
    public Image rarityFrame;
    public Button currentLvTabButton;
    public Button nextLvTabButton;
    public TextMeshProUGUI cooldownText;
    public TextMeshProUGUI mpCostText;
    public TextMeshProUGUI baseDamageText;
    public TextMeshProUGUI attackRateText;
    public TextMeshProUGUI baseHealText;
    public TextMeshProUGUI hpRateText;
    public TextMeshProUGUI rangeText;
    public TextMeshProUGUI durationText;
    public Button upgradeButton;
    public TextMeshProUGUI upgradeButtonText;
    public Button backButton;
    public TextMeshProUGUI upgradeCostText;
    public Transform effectListContent;
    public GameObject effectEntryPrefab;

    const int MaxLevel = 5;
    static readonly Color Brown = new Color(0.42f, 0.23f, 0.12f);
    static readonly string[] RarityLabels = { "C", "R", "SR", "SSR", "UR" };

    SkillInventoryItem currentItem;
    UpgradePanelUI parentUI;

    bool built;
    RectTransform content;     // スクロールの中身
    ScrollRect scroll;
    RectTransform barInfo;     // 合成の欄の左側
    Button synthButton;
    TextMeshProUGUI synthLabel;

    public void OpenDetail(SkillInventoryItem item, UpgradePanelUI parent)
    {
        currentItem = item;
        parentUI = parent;
        swapHere = swapNext; swapNext = false;
        SkillEngravings.EnsureRolled(item);   // ★ 2026-11-14 紋（古いセーブ・まだ付いていない物）
        gameObject.SetActive(true);
        Build();
        RefreshUI();
    }

    // ★ 2026-11-14 作業台の「紋」から：紋の所まで送って開く
    public void OpenDetail(SkillInventoryItem item, UpgradePanelUI parent, bool focusEngrave)
    {
        focusEngraveOnOpen = focusEngrave;
        swapNext = focusEngrave;
        OpenDetail(item, parent);
    }
    bool focusEngraveOnOpen;
    // ★ 2026-11-26：紋の付け替えは、作業台の「紋」から開いた時だけ（普通に開いた紙は読むだけ。する事は「強化 ＞」から）
    bool swapHere, swapNext;
    RectTransform engraveCard;

    RectTransform closeRect;

    // ━━━ 組み立て ━━━
    void Build()
    {
        if (built) return;
        built = true;
        RectTransform root = (RectTransform)transform;
        for (int i = root.childCount - 1; i >= 0; i--) root.GetChild(i).gameObject.SetActive(false);

        Image dim = GetComponent<Image>();
        if (dim == null) dim = gameObject.AddComponent<Image>();
        dim.sprite = null;
        dim.color = new Color(0.06f, 0.03f, 0.02f, 0.72f);
        dim.raycastTarget = true;   // 後ろの一覧を押せないように

        // 本体のカード
        Image card = DetailKit.Tile(root, DetailKit.TileStyle.Cream, "Card");
        card.raycastTarget = true;
        UITheme.Stretch(card.rectTransform, 20f, 20f, 20f, 20f);

        // 閉じる
        Image closeBg = UITheme.NewPanel(card.rectTransform, new Color(0.93f, 0.88f, 0.8f), "Close", true);
        closeBg.sprite = GeneratedSprites.Circle;
        Button close = closeBg.gameObject.AddComponent<Button>();
        close.targetGraphic = closeBg;
        close.onClick.AddListener(OnBackButton);
        Sprite x = UIArt.Get("Kit/close");
        if (x != null) { Image xi = UIArt.Icon(closeBg.rectTransform, x, "X"); UITheme.Stretch(xi.rectTransform, 18f, 18f, 18f, 18f); }
        else { TextMeshProUGUI xt = DetailKit.Text(closeBg.rectTransform, "×", 40f, Brown, TextAlignmentOptions.Center, true); UITheme.Stretch(xt.rectTransform); }
        RectTransform cr = closeBg.rectTransform;
        cr.anchorMin = cr.anchorMax = new Vector2(1f, 1f);
        cr.pivot = new Vector2(1f, 1f);
        cr.anchoredPosition = new Vector2(-14f, -14f);
        cr.sizeDelta = new Vector2(100f, 100f);   // ★ 2026-10-28：72→100（小さくて押せなかった。押せる範囲は CloseTapArea がさらに広げる）

        // 中身（スクロール）
        // ★ 2026-10-28：×はスクロールより後ろに作っていたため、スクロールの当たり判定に隠れて押せなかった。Build の最後で前へ出す
        closeRect = cr;
        RectTransform view = UITheme.NewRect("Scroll", card.rectTransform);
        UITheme.Stretch(view, 24f, 170f, 24f, 24f);
        Image hit = view.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);
        view.gameObject.AddComponent<RectMask2D>();
        content = UITheme.NewRect("Content", view);
        content.anchorMin = new Vector2(0f, 1f); content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
        VerticalLayoutGroup v = content.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 16f;
        v.padding = new RectOffset(0, 0, 0, 20);
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        ContentSizeFitter fit = content.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = view; scroll.content = content;
        scroll.horizontal = false; scroll.scrollSensitivity = 30f;

        // 合成の欄（下に固定）
        Image bar = DetailKit.Tile(card.rectTransform, DetailKit.TileStyle.Parchment, "SynthBar");
        RectTransform br = bar.rectTransform;
        br.anchorMin = new Vector2(0f, 0f); br.anchorMax = new Vector2(1f, 0f);
        br.pivot = new Vector2(0.5f, 0f);
        br.offsetMin = new Vector2(20f, 20f); br.offsetMax = new Vector2(-20f, 150f);
        barInfo = UITheme.NewRect("Info", br);
        UITheme.Stretch(barInfo, 0f, 0f, 330f, 0f);

        Image sb = UITheme.NewPanel(br, Brown, "Synth", true);
        sb.sprite = GeneratedSprites.RoundedRect; sb.type = Image.Type.Sliced;
        synthButton = sb.gameObject.AddComponent<Button>();
        synthButton.targetGraphic = sb;
        synthButton.onClick.AddListener(OnUpgradeButton);
        RectTransform sbr = sb.rectTransform;
        sbr.anchorMin = sbr.anchorMax = new Vector2(1f, 0.5f);
        sbr.pivot = new Vector2(1f, 0.5f);
        sbr.anchoredPosition = new Vector2(-16f, 0f);
        sbr.sizeDelta = new Vector2(290f, 96f);
        synthLabel = DetailKit.Text(sbr, "強化 ＞", 36f, new Color(1f, 0.96f, 0.88f), TextAlignmentOptions.Center, true);
        UITheme.Stretch(synthLabel.rectTransform);
        if (closeRect != null) closeRect.SetAsLastSibling();
    }

    // ━━━ 中身 ━━━
    void RefreshUI()
    {
        if (currentItem == null || currentItem.skillData == null) return;
        SkillData data = currentItem.skillData;
        int lv = currentItem.level;
        bool isMax = lv >= MaxLevel;
        SkillLevelData cur = data.GetLevelData(lv);
        SkillLevelData next = isMax ? cur : data.GetLevelData(lv + 1) ?? cur;

        for (int i = content.childCount - 1; i >= 0; i--) { GameObject c = content.GetChild(i).gameObject; c.SetActive(false); Destroy(c); }

        BuildHeader(data, lv);
        if (cur != null) BuildStats(data, cur, next, isMax);
        BuildEffects(data, lv);
        BuildEngraveCard(data, lv);
        RefreshBar();

        Canvas.ForceUpdateCanvases();
        scroll.verticalNormalizedPosition = 1f;
        if (focusEngraveOnOpen) { focusEngraveOnOpen = false; StartCoroutine(ScrollToEngrave()); }
    }

    System.Collections.IEnumerator ScrollToEngrave()
    {
        yield return null;
        Canvas.ForceUpdateCanvases();
        if (engraveCard == null || scroll == null) yield break;
        float contentH = content.rect.height, viewH = ((RectTransform)scroll.viewport).rect.height;
        if (contentH <= viewH) yield break;
        float y = -engraveCard.anchoredPosition.y - 60f;   // 札の上端（上から）
        scroll.verticalNormalizedPosition = Mathf.Clamp01(1f - y / (contentH - viewH));
    }

    // ━━━ 紋（限界突破の恩恵。docs/SKILL_ENGRAVING_PLAN.md）━━━
    // ★ 2026-11-14 古いホームにも。便利（最初から）・型（突破1）・補1（突破2）・補2（突破4）の 4 つの丸。
    //   押すと説明の札（EngraveInfoPopup）、開いている枠は札の「付け替える」で SkillEngravePicker
    const float SlotSize = 132f;
    void BuildEngraveCard(SkillData data, int lv)
    {
        Section("紋");
        bool canSwap = SkillEngravings.SwapUnlocked && swapHere;
        List<SkillEngravings.Resonance> res = SkillEngravings.ActiveResonances(currentItem);
        float resoH = res.Count * 36f;
        Image box = DetailKit.Tile(content, DetailKit.TileStyle.Parchment, "Engravings");
        engraveCard = box.rectTransform;
        DetailKit.Height(box, SlotSize + 70f + 44f + resoH);
        EngraveInfoPopup.Close();

        for (int i = 0; i < SkillEngravings.Slots; i++)
        {
            bool main = i == SkillEngravings.MainSlot;
            bool isOpen = SkillEngravings.IsOpen(currentItem, i);
            SkillEngraveType e = SkillEngravings.At(currentItem, i);
            int at = SkillEngravings.OpenLevel(i);
            bool isNext = !isOpen && at == lv + 1;
            SkillEngraveType predicted = main && !isOpen ? SkillEngravings.PredictMain(currentItem) : SkillEngraveType.None;
            SkillEngraveType shown = e != SkillEngraveType.None ? e : predicted;

            RectTransform slot = UITheme.NewRect("EngraveSlot" + i, box.rectTransform);
            float fx = (i + 0.5f) / SkillEngravings.Slots;
            slot.anchorMin = slot.anchorMax = new Vector2(fx, 1f);
            slot.pivot = new Vector2(0.5f, 1f);
            slot.sizeDelta = new Vector2(SlotSize, SlotSize);
            slot.anchoredPosition = new Vector2(0f, -22f);

            if (e != SkillEngraveType.None || isNext)
            {
                Image glow = UITheme.NewPanel(slot, e != SkillEngraveType.None ? new Color(1f, 0.78f, 0.3f, main ? 0.6f : 0.4f) : new Color(0.35f, 0.85f, 0.4f, 0.6f), "Glow");
                glow.sprite = e != SkillEngraveType.None ? GeneratedSprites.RadialGlow : GeneratedSprites.Circle;
                glow.raycastTarget = false;
                float pad = e != SkillEngraveType.None ? -SlotSize * 0.22f : -8f;
                UITheme.Stretch(glow.rectTransform, pad, pad, pad, pad);
            }
            if (main)
            {
                Image ring = UITheme.NewPanel(slot, new Color(0.95f, 0.77f, 0.35f), "Ring");
                ring.sprite = GeneratedSprites.Circle; ring.raycastTarget = false;
                UITheme.Stretch(ring.rectTransform, -8f, -8f, -8f, -8f);
            }
            Image disc = UITheme.NewPanel(slot, isOpen ? new Color(0.93f, 0.86f, 0.72f) : new Color(0.75f, 0.71f, 0.66f), "Disc");
            Sprite round = UIArt.Get("Kit/btn_round");
            if (round != null) { disc.sprite = round; disc.preserveAspect = true; disc.color = isOpen ? Color.white : new Color(0.78f, 0.74f, 0.7f); }
            else disc.sprite = GeneratedSprites.Circle;
            UITheme.Stretch(disc.rectTransform);

            // ★ 2026-11-14 紋の絵（封蝋の印章）。まだ付いていない型は薄く。絵が無ければ名前
            Sprite seal = SkillEngravings.Seal(shown);
            if (seal != null)
            {
                Image g = UIArt.Icon(disc.rectTransform, seal, "Seal");
                g.preserveAspect = true; g.raycastTarget = false;
                if (e == SkillEngraveType.None) g.color = new Color(1f, 1f, 1f, 0.35f);
                else disc.color = new Color(1f, 1f, 1f, 0f);   // 印章は台ごと描いてあるので丸い台は隠す
                UITheme.Stretch(g.rectTransform);
            }
            string face = seal != null ? "" : shown != SkillEngraveType.None ? SkillEngravings.Name(shown) : isOpen && canSwap ? "＋" : "";
            if (face.Length > 0)
            {
                TextMeshProUGUI t = DetailKit.Text(disc.rectTransform, face, shown != SkillEngraveType.None ? 26f : 40f,
                    e == SkillEngraveType.None ? new Color(DetailKit.Ink.r, DetailKit.Ink.g, DetailKit.Ink.b, 0.4f) : DetailKit.Ink, TextAlignmentOptions.Center, true);
                t.enableAutoSizing = true; t.fontSizeMin = 14f; t.fontSizeMax = 26f;
                UITheme.Stretch(t.rectTransform, 10f, 10f, 10f, 10f);
            }

            string tag = SkillEngravings.SlotCaption(i);
            Color tagBg = main ? new Color(0.62f, 0.45f, 0.12f) : i == SkillEngravings.UtilSlot ? new Color(0.25f, 0.5f, 0.35f) : new Color(0.42f, 0.36f, 0.32f);
            if (!isOpen) { tag = isNext ? "次" : $"突破{at - 1}"; tagBg = isNext ? DetailKit.Up : new Color(0.42f, 0.36f, 0.32f); }
            RectTransform pill = DetailKit.Pill(slot, tag, tagBg, Color.white, 34f, 20f);
            pill.anchorMin = pill.anchorMax = new Vector2(0.5f, 0f);
            pill.pivot = new Vector2(0.5f, 0.5f);
            pill.anchoredPosition = new Vector2(0f, -6f);
            LayoutElement pl = pill.GetComponent<LayoutElement>();
            pill.sizeDelta = new Vector2(pl != null && pl.preferredWidth > 0f ? pl.preferredWidth : 90f, 34f);

            int slotIndex = i; SkillEngraveType ee = e; bool openNow = isOpen; int atLv = at;
            disc.raycastTarget = true;
            Button b = disc.gameObject.AddComponent<Button>();
            b.targetGraphic = disc; b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() =>
            {
                bool swap = openNow && SkillEngravings.SwapUnlocked && swapHere;
                string body = EngraveTip(slotIndex, ee, openNow, atLv, lv);
                if (openNow && !SkillEngravings.SwapUnlocked) body += $"\n<color=#B8ADA2>{SkillEngravings.LockedMessage}</color>";
                EngraveInfoPopup.Open(transform, SkillEngravings.SlotCaption(slotIndex), body, swap,
                    () => SkillEngravePicker.Open(currentItem, slotIndex, transform, () => { RefreshUI(); QuickEquipUI.RefreshAll(); }));
            });
        }

        // 下：コストとカケラ、共鳴
        float y = SlotSize + 50f;
        string costLine = $"コスト {SkillEngravings.CostOf(currentItem)}<size=80%>（元 {data.skillCost}。突破 1 回ごとに −1、下限 6 割）</size>" + (canSwap ? $"　カケラ {SkillEngravings.TotalFragments}" : "");
        TextMeshProUGUI ct = DetailKit.Text(box.rectTransform, costLine, 22f, DetailKit.Sub, TextAlignmentOptions.MidlineLeft);
        ct.enableAutoSizing = true; ct.fontSizeMin = 14f; ct.fontSizeMax = 22f;
        DetailKit.PlaceTL(ct.rectTransform, 24f, y, 940f, 36f);
        y += 38f;
        foreach (SkillEngravings.Resonance r in res)
        {
            TextMeshProUGUI t = DetailKit.Text(box.rectTransform, $"<color=#B07A1A>共鳴「{r.name}」</color>　{SkillEngravings.Name(r.main)} × {SkillEngravings.Name(r.other)}：{r.desc}", 22f, DetailKit.Ink, TextAlignmentOptions.MidlineLeft);
            t.enableAutoSizing = true; t.fontSizeMin = 14f; t.fontSizeMax = 22f;
            DetailKit.PlaceTL(t.rectTransform, 24f, y, 940f, 34f);
            y += 36f;
        }
    }

    string EngraveTip(int slot, SkillEngraveType e, bool isOpen, int at, int lv)
    {
        string where = SkillEngravings.SlotCaption(slot);
        if (!isOpen)
        {
            string when = at == lv + 1 ? "<color=#1E9438>次の突破で開く</color>" : $"<color=#8C7660>突破{at - 1}で開く</color>";
            if (slot == SkillEngravings.MainSlot)
            {
                SkillEngraveType pm = SkillEngravings.PredictMain(currentItem);
                return $"<size=34><b>{where}</b></size>\n{when}\n<color=#8C7660>開くと「{SkillEngravings.Name(pm)}」が付く：{SkillEngravings.Desc(pm)}</color>";
            }
            return $"<size=34><b>{where}</b></size>\n{when}\n<color=#8C7660>開いた時に、このスキルに合う紋がランダムで付く</color>";
        }
        if (e == SkillEngraveType.None) return $"<size=34><b>{where}</b></size>\n" + (SkillEngravings.SwapUnlocked && swapHere ? "空いている。「付け替える」から、カケラで紋を付ける" : "空いている");
        string body = $"<size=34><b>{SkillEngravings.Name(e)}</b></size>\n{SkillEngravings.Desc(e)}\n<color=#8C7660>{where}</color>";
        List<string> res = new List<string>();
        if (slot == SkillEngravings.MainSlot)
        {
            foreach (SkillEngravings.Resonance r in SkillEngravings.Resonances)
                if (r.main == e) res.Add($"{SkillEngravings.Name(r.other)}（{(SkillEngravings.KindOfType(r.other) == SkillEngravings.SlotKind.Utility ? "便利" : "補")}）→「{r.name}」{r.desc}");
        }
        else
        {
            foreach (SkillEngravings.Resonance r in SkillEngravings.Resonances)
                if (r.other == e) res.Add($"型「{SkillEngravings.Name(r.main)}」→「{r.name}」{r.desc}");
        }
        if (res.Count > 0) body += "\n<color=#8C7660>共鳴：</color>" + string.Join("　", res);
        return body;
    }

    // ★ 2026-11-01 武器の詳細と同じ形に（大きな絵の窓）。DetailHero
    void BuildHeader(SkillData data, int lv)
    {
        int r = Mathf.Clamp(data.rarity, 0, RarityLabels.Length - 1);
        DetailHero.Build(content, data.iconSprite, data.skillName, r, RarityLabels[r], HomeKit.RarityColor(r),
            lv, MaxLevel, DetailHero.SkillMarks(data, currentItem), currentItem.isFavorite, currentItem.isLocked,
            () => { if (InventoryManager.Instance != null) InventoryManager.Instance.ToggleSkillFavorite(currentItem.uniqueId); RefreshUI(); },
            () => { if (InventoryManager.Instance != null) InventoryManager.Instance.ToggleSkillLock(currentItem.uniqueId); RefreshUI(); },
            StoryText.ItemText(data.description));
    }

    void BuildStats(SkillData data, SkillLevelData cur, SkillLevelData next, bool isMax)
    {
        Section(isMax ? "ステータス" : "次の突破で");
        string V(string now, string nxt, bool up) => isMax ? now : DetailKit.ValueText(now, nxt, up, 0.6f);

        bool damage = cur.baseDamage > 0f || cur.attackReferenceRate > 0f;
        bool heal = cur.baseHeal > 0f || cur.hpReferenceRate > 0f;
        if (damage)
        {
            // ★ 2026-10-28：理論火力（今の装備の攻撃力で。武器の詳細と同じ。戦闘中の強化は入れない）
            float attack = AttackPowerCalc.Total() * PlayerSkillCaster.SkillPowerScale;
            float dNow = cur.baseDamage + attack * cur.attackReferenceRate, dNext = next.baseDamage + attack * next.attackReferenceRate;
            RectTransform t = DetailKit.StatTile(content, "Types/stat_damage", "理論火力", V($"{dNow:0}", $"{dNext:0}", dNext > dNow + 0.01f),
                DetailKit.TileStyle.Highlight, 56f, DetailKit.Red, DamageLabel(cur));
            DetailKit.Height(t, 170f);
        }
        // ★ 2026-10-28：回復の合計（すぐ回復＋持続回復。最大HPは最後に戦った時の値）
        SkillBase body = data.skillPrefab != null ? data.skillPrefab.GetComponent<SkillBase>() : null;
        int lvNum = currentItem != null ? currentItem.level : 1;
        float maxHP = PlayerController.LastMaxHP;
        if (body != null && body.Preview(cur, lvNum, maxHP, out SkillBase.Outcome oNow) && oNow.heal > 0.5f)
        {
            float hNext = oNow.heal;
            if (!isMax && body.Preview(next, lvNum + 1, maxHP, out SkillBase.Outcome oNext)) hNext = oNext.heal;
            RectTransform t = DetailKit.StatTile(content, "Types/stat_heal", "回復の合計", V($"{oNow.heal:0}", $"{hNext:0}", hNext > oNow.heal + 0.5f),
                DetailKit.TileStyle.Cream, 52f, new Color(0.15f, 0.55f, 0.2f), $"最大HP {maxHP:0} の時");
            DetailKit.Height(t, 160f);
            heal = false;   // 下の「回復」のタイルは出さない（合計に入っている）
        }
        if (heal)
        {
            string now = HealLabel(cur), nxt = HealLabel(next);
            bool up = next.baseHeal > cur.baseHeal || next.hpReferenceRate > cur.hpReferenceRate;
            RectTransform t = DetailKit.StatTile(content, "Types/stat_heal", "回復", V(now, nxt, up),
                DetailKit.TileStyle.Cream, 52f, new Color(0.15f, 0.55f, 0.2f));
            DetailKit.Height(t, 160f);
        }

        // 小さなタイル：MP・CT は必ず、範囲・持続は ×1.0 でない時だけ
        // ★ 2026-10-28：プレイヤーが使う時に意味のある物だけ（常時のスキルは MP・CT を出さない。範囲・持続はスキルが使う時だけ）
        var tiles = new List<(string icon, string label, string value)>();
        if (body == null || !body.IsPassive)
        {
            tiles.Add(("Types/cost_mp", "MP", V($"{cur.mpCost}", $"{next.mpCost}", next.mpCost < cur.mpCost)));
            tiles.Add(("Types/cost_cooldown", "CT", V($"{cur.cooldown:0.#}秒", $"{next.cooldown:0.#}秒", next.cooldown < cur.cooldown)));
        }
        if ((body == null || body.PlayerUsesRange) && (!Mathf.Approximately(cur.rangeMultiplier, 1f) || !Mathf.Approximately(next.rangeMultiplier, 1f)))
            tiles.Add(("Types/stat_area", "範囲", V($"×{cur.rangeMultiplier:0.##}", $"×{next.rangeMultiplier:0.##}", next.rangeMultiplier > cur.rangeMultiplier)));
        if ((body == null || body.PlayerUsesDuration) && (!Mathf.Approximately(cur.durationMultiplier, 1f) || !Mathf.Approximately(next.durationMultiplier, 1f)))
            tiles.Add(("Types/stat_duration", "持続", V($"×{cur.durationMultiplier:0.##}", $"×{next.durationMultiplier:0.##}", next.durationMultiplier > cur.durationMultiplier)));
        if (tiles.Count > 0)
        {
            RectTransform grid = DetailKit.TileGrid(content, Mathf.Min(tiles.Count, 3), 140f, 1000f);
            foreach (var t in tiles) DetailKit.StatTile(grid, t.icon, t.label, t.value, DetailKit.TileStyle.Parchment, 40f);
        }

        BuildInfo(data, cur, next, isMax);
    }

    // ★ 2026-10-28：効き目（強さ・時間・範囲・数など）。スキルの本体（Prefab）の設定とレベルから。次のLvで変わる所は緑
    void BuildInfo(SkillData data, SkillLevelData cur, SkillLevelData next, bool isMax)
    {
        SkillBase skill = data.skillPrefab != null ? data.skillPrefab.GetComponent<SkillBase>() : null;
        if (skill == null) return;
        int lv = currentItem != null ? currentItem.level : 1;
        var now = new List<(string label, string value)>();
        var after = new List<(string label, string value)>();
        skill.Describe(now, cur, lv);
        if (!isMax) skill.Describe(after, next, lv + 1);
        if (now.Count == 0 && after.Count == 0) return;

        Section("効き目");
        Image box = DetailKit.Tile(content, DetailKit.TileStyle.Parchment, "Info");
        VerticalLayoutGroup v = box.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(28, 28, 18, 18);
        v.spacing = 4f;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        ContentSizeFitter fit = box.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // 今のLvの行。次のLvで値が変わる・増える行は「→ 次」を緑で
        var rows = new List<(string label, string value)>(now);
        foreach (var a in after) if (!rows.Exists(r => r.label == a.label)) rows.Add((a.label, null));
        foreach (var (label, value) in rows)
        {
            string nextValue = after.Find(a => a.label == label).value;
            string text = value ?? "―";
            if (!isMax && nextValue != null && nextValue != value) text += $"<color=#1E9438>　→ {nextValue}</color>";
            RectTransform row = UITheme.NewRect("Row", box.rectTransform);
            DetailKit.Height(row, 44f);
            TextMeshProUGUI l = DetailKit.Text(row, label, 26f, DetailKit.Sub, TextAlignmentOptions.MidlineLeft, false, "Label");
            l.rectTransform.anchorMin = new Vector2(0f, 0f); l.rectTransform.anchorMax = new Vector2(0.38f, 1f);
            l.rectTransform.offsetMin = l.rectTransform.offsetMax = Vector2.zero;
            TextMeshProUGUI val = DetailKit.Text(row, text, 28f, DetailKit.Ink, TextAlignmentOptions.MidlineRight, true, "Value");
            val.enableAutoSizing = true; val.fontSizeMin = 18f; val.fontSizeMax = 28f;
            val.rectTransform.anchorMin = new Vector2(0.38f, 0f); val.rectTransform.anchorMax = new Vector2(1f, 1f);
            val.rectTransform.offsetMin = val.rectTransform.offsetMax = Vector2.zero;
        }
    }

    void BuildEffects(SkillData data, int lv)
    {
        var list = new List<(SkillUniqueEffect e, int at)>();
        for (int l = 1; l <= MaxLevel; l++)
        {
            SkillLevelData d = data.GetLevelData(l);
            if (d == null || d.unlockedEffects == null) continue;
            foreach (SkillUniqueEffect e in d.unlockedEffects) list.Add((e, l));
        }
        if (list.Count == 0) return;

        Section("効果");
        RectTransform flow = UITheme.NewRect("Effects", content);
        // ★ 2026-11-01 3列の札だと長い効果が見切れていた。幅いっぱいの札を縦に並べ、長い文は折り返す
        VerticalLayoutGroup v = flow.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 10f;
        v.childControlWidth = true; v.childForceExpandWidth = true;
        v.childControlHeight = true; v.childForceExpandHeight = false;
        float w = content.rect.width > 1f ? content.rect.width : 940f;
        foreach (var (e, at) in list)
        {
            bool have = at <= lv, isNext = at == lv + 1;
            Color bg = !have ? (isNext ? new Color(0.2f, 0.6f, 0.28f) : new Color(0.62f, 0.58f, 0.54f))
                : IsHarmful(e.effectType) ? new Color(0.78f, 0.22f, 0.18f) : new Color(0.45f, 0.36f, 0.28f);
            string label = EffectLabel(e.effectType, e.effectValue) + (have ? "" : isNext ? "　次" : $"　Lv{at}");
            DetailKit.WideTag(flow, label, bg, Color.white, w, 24f, 56f);
        }
    }

    void Section(string title)
    {
        TextMeshProUGUI t = DetailKit.Text(content, title, 28f, Brown, TextAlignmentOptions.BottomLeft, true, "Section");
        DetailKit.Height(t, 48f);
    }

    // ━━━ 合成の欄 ━━━
    void RefreshBar()
    {
        // ★ 2026-10-22：合成（同じ物の重複＋ゴールド。足りない重複はかけらで）
        Synthesis.Plan plan = Synthesis.ForSkill(currentItem);
        for (int i = barInfo.childCount - 1; i >= 0; i--) Destroy(barInfo.GetChild(i).gameObject);

        if (plan.isMax)
        {
            // ★ 2026-10-28：上限（死神ショップで上げる）の時は、その知らせ
            TextMeshProUGUI m = DetailKit.Text(barInfo, plan.capped ? $"上限 Lv{plan.cap}<size=70%><color=#8C7660>　亡者の市で解放</color></size>" : "最大レベル",
                32f, plan.capped ? DetailKit.Ink : DetailKit.Sub, TextAlignmentOptions.MidlineLeft, true);
            UITheme.Stretch(m.rectTransform, 28f, 0f, 0f, 0f);
        }
        else
        {
            int have = Mathf.Min(plan.have, plan.need);
            RectTransform slots = DetailKit.MaterialSlots(barInfo, have, plan.need, 56f);
            DetailKit.PlaceTL(slots, 24f, 14f, slots.sizeDelta.x, 56f);
            TextMeshProUGUI count = DetailKit.Text(barInfo, $"{have}/{plan.need}", 30f, have >= plan.need ? DetailKit.Up : DetailKit.Red, TextAlignmentOptions.MidlineLeft, true);
            DetailKit.PlaceTL(count.rectTransform, 32f + slots.sizeDelta.x, 14f, 120f, 56f);
            Image coin = DetailKit.Icon(barInfo, "Icons/icon_gold");
            if (coin != null) DetailKit.PlaceTL(coin.rectTransform, 26f, 80f, 34f, 34f);
            TextMeshProUGUI gold = DetailKit.Text(barInfo, $"{plan.gold:N0}", 28f, plan.enoughGold ? DetailKit.Ink : DetailKit.Red, TextAlignmentOptions.MidlineLeft, true);
            DetailKit.PlaceTL(gold.rectTransform, 68f, 78f, 220f, 38f);
            int now = GameManager.Instance != null ? GameManager.Instance.gold : 0;
            Button help = DetailKit.HelpButton(barInfo, () => plan.CopiesLine + "\n" +
                (plan.enoughGold ? $"ゴールド {plan.gold:N0}（所持 {now:N0}）" : $"ゴールド {plan.gold:N0}（{plan.gold - now:N0} 足りない）"));
            RectTransform hr = (RectTransform)help.transform;
            hr.anchorMin = hr.anchorMax = new Vector2(1f, 0.5f);
            hr.pivot = new Vector2(1f, 0.5f);
            hr.anchoredPosition = new Vector2(-8f, 0f);
        }
        synthButton.interactable = !plan.isMax;   // 材料を選ぶ画面で、足りるか確かめる
        synthLabel.text = plan.capped ? "上限" : plan.isMax ? "MAX" : "強化 ＞";
        ((Image)synthButton.targetGraphic).color = plan.isMax ? new Color(0.6f, 0.55f, 0.5f) : Brown;
    }

    // ━━━ 文字 ━━━
    static string DamageLabel(SkillLevelData lv)
    {
        if (lv.attackReferenceRate <= 0f) return $"{lv.baseDamage:0.#}";
        if (lv.baseDamage <= 0f) return $"攻×{lv.attackReferenceRate * 100f:0}%";
        return $"{lv.baseDamage:0.#}<size=55%> + 攻×{lv.attackReferenceRate * 100f:0}%</size>";
    }

    static string HealLabel(SkillLevelData lv)
    {
        if (lv.hpReferenceRate <= 0f) return $"{lv.baseHeal:0.#}";
        if (lv.baseHeal <= 0f) return $"HP{lv.hpReferenceRate * 100f:0}%";
        return $"{lv.baseHeal:0.#}<size=55%> + HP{lv.hpReferenceRate * 100f:0}%</size>";
    }

    static bool IsHarmful(SkillEffectType type) =>
        type == SkillEffectType.SlowOnHit || type == SkillEffectType.DefDownOnHit || type == SkillEffectType.DebuffDurationUp;

    public static string EffectLabel(SkillEffectType type, float value)
    {
        switch (type)
        {
            case SkillEffectType.DurationUp: return $"持続+{value:0.#}秒";
            case SkillEffectType.DebuffDurationUp: return $"デバフ+{value:0.#}秒";
            case SkillEffectType.AreaDurationUp: return $"エリア+{value:0.#}秒";
            case SkillEffectType.ExtraProjectile: return $"発射+{(int)value}";
            case SkillEffectType.SplashRadius: return $"範囲+{value:0.#}";
            case SkillEffectType.ChainCount: return $"連鎖+{(int)value}";
            case SkillEffectType.SlowOnHit: return $"スロウ{value * 100f:0}%";
            case SkillEffectType.DefDownOnHit: return $"防御down{value * 100f:0}%";
            case SkillEffectType.HealBonus: return $"回復+{value:0}";
            case SkillEffectType.MPCostDown: return $"MP-{value * 100f:0}%";
            case SkillEffectType.CooldownDown: return $"CT-{value * 100f:0}%";
            case SkillEffectType.DoubleCast: return $"2回発動{value * 100f:0}%";
            case SkillEffectType.Piercing: return "貫通";
            default: return $"+{value:0.#}";
        }
    }

    // ━━━ ボタン ━━━
    void OnUpgradeButton()
    {
        if (currentItem == null) return;
        // ★ 2026-10-28：強化タブの作業台に、このスキルを置いた状態で移る
        UpgradePanelUI.OpenOnBench(currentItem);
    }

    void OnBackButton()
    {
        gameObject.SetActive(false);
        if (parentUI != null) parentUI.ShowListPanel();
    }
}
