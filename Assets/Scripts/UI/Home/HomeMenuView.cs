using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-11-25 新しいホーム（docs/SCREEN_PLAN.md §9・§15。図は docs/ui_mock_home.html の A）
//   押す物は 5 種類だけ：マップ（大）・装備・店・図鑑・歯車（歯車は上の帯）。これ以上足さない
//   上＝HP・MP・攻撃力／真ん中＝魔王と、周りを回る今の武器（見るだけ。押せない）／下＝マップと、装備・店・図鑑
//   見た目は仮（今ある枠の絵と色）。細かい配置とお金の表示は最後に決める
//   ExpeditionPanel（討伐タブの紙）に付ける。前の手配書の画面（HomeExpeditionView）の代わり
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HomeMenuView : MonoBehaviour
{
    public Button MapButton { get; private set; }
    public Button EquipButton { get; private set; }
    public Button ShopButton { get; private set; }
    public Button CodexButton { get; private set; }

    const string SeenMapFlag = "seen_map_";

    bool built;
    float refreshTimer;
    StageSelectManager stageSelect;
    TextMeshProUGUI hpText, mpText, atkText, mapSub;
    GameObject mapMark, equipMark, shopMark, codexMark;
    int codexNew = -1;   // 図鑑の印に出している NEW の数
    CanvasGroup shopGroup, codexGroup;
    StageData nextStage;

    void Awake() => Build();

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

    // ━━━ 骨組みを 1 回だけ作る ━━━
    void Build()
    {
        if (built) return;
        built = true;

        // 前のホームの部品（人相書き・出没地帯・所持品）は出さない。クイック装備は無くした
        foreach (string old in new[] { "PreviewArea", "MapArea", "QuickEquipArea" })
        {
            Transform t = transform.Find(old);
            if (t != null) t.gameObject.SetActive(false);
        }
        Image paper = GetComponent<Image>();
        if (paper != null) { paper.color = new Color(0f, 0f, 0f, 0f); paper.raycastTarget = false; }

        RectTransform root = HomeKit.Rect(transform, "HomeMenu");
        HomeKit.Fill(root);

        // 上：HP・MP・攻撃力
        RectTransform stats = HomeKit.Rect(root, "Stats");
        HomeKit.Top(stats, 16f, 84f, 24f, 24f);
        hpText = Stat(stats, 0, "HP", HomeKit.HpCol);
        mpText = Stat(stats, 1, "MP", HomeKit.MpCol);
        atkText = Stat(stats, 2, "攻撃力", HomeKit.Atk);

        // 真ん中：魔王と、周りを回る今の武器（見るだけ）
        Image window = HomeKit.Box(root, HomeKit.Window, "Orbit");
        HomeKit.Fill(window.rectTransform, 24f, 116f, 24f, 560f);
        WeaponPreview preview = WeaponPreview.Attach(window.rectTransform, 6f);
        if (preview != null)
        {
            RawImage raw = preview.GetComponent<RawImage>();
            if (raw != null) raw.raycastTarget = false;
            Transform hint = preview.transform.Find("Hint");
            if (hint != null) hint.gameObject.SetActive(false);
        }

        // 下：マップ（大）
        MapButton = HomeKit.Button(root, "マップ", HomeKit.Btn.Primary, OpenMap, 76f, "MapButton");
        HomeKit.Bottom((RectTransform)MapButton.transform, 252f, 280f, 24f, 24f);
        mapSub = HomeKit.Text(MapButton.transform, "", 32f, HomeKit.Light, TextAlignmentOptions.Center, "Sub");
        HomeKit.Bottom(mapSub.rectTransform, 26f, 44f, 16f, 16f);
        mapMark = Mark(MapButton.transform);

        // 下：装備・店・図鑑（同じ大きさ）
        EquipButton = Small(root, 0, "装備", "nav_strengthen", OpenEquip, "EquipButton");
        ShopButton = Small(root, 1, "店", "nav_shop", () => Go(HomeTab.Shop), "ShopButton");
        CodexButton = Small(root, 2, "図鑑", "nav_codex", () => Go(HomeTab.Encyclopedia), "CodexButton");
        equipMark = Mark(EquipButton.transform);
        shopGroup = ShopButton.gameObject.AddComponent<CanvasGroup>();
        shopMark = Mark(ShopButton.transform);   // ★ 2026-11-26 入荷（品が替わった）
        codexGroup = CodexButton.gameObject.AddComponent<CanvasGroup>();
    }

    static TextMeshProUGUI Stat(RectTransform row, int index, string label, Color color)
    {
        Image chip = HomeKit.Box(row, HomeKit.Paper, "Stat_" + label);
        RectTransform rt = chip.rectTransform;
        rt.anchorMin = new Vector2(index / 3f, 0f); rt.anchorMax = new Vector2((index + 1) / 3f, 1f);
        rt.offsetMin = new Vector2(index == 0 ? 0f : 6f, 0f); rt.offsetMax = new Vector2(index == 2 ? 0f : -6f, 0f);
        TextMeshProUGUI name = HomeKit.Text(chip.transform, label, 26f, color, TextAlignmentOptions.Left, "Name", true);
        HomeKit.Fill(name.rectTransform, 18f, 0f, 8f, 0f);
        TextMeshProUGUI value = HomeKit.Text(chip.transform, "", 34f, HomeKit.Ink, TextAlignmentOptions.Right, "Value", true);
        HomeKit.Fill(value.rectTransform, 8f, 0f, 18f, 0f);
        return value;
    }

    static Button Small(RectTransform root, int index, string label, string icon, UnityEngine.Events.UnityAction onClick, string name)
    {
        Button b = HomeKit.Button(root, label, HomeKit.Btn.Normal, onClick, 40f, name);
        RectTransform rt = (RectTransform)b.transform;
        rt.anchorMin = new Vector2(index / 3f, 0f); rt.anchorMax = new Vector2((index + 1) / 3f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.offsetMin = new Vector2(index == 0 ? 24f : 8f, 24f); rt.offsetMax = new Vector2(index == 2 ? -24f : -8f, 228f);
        Sprite s = UIArt.Get("Icons/" + icon);
        TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>(true);
        if (s != null)
        {
            Image img = UIArt.Icon(b.transform, s, "Icon");
            RectTransform ir = img.rectTransform;
            ir.anchorMin = new Vector2(0.24f, 0.36f); ir.anchorMax = new Vector2(0.76f, 0.94f);
            ir.offsetMin = ir.offsetMax = Vector2.zero;
            img.raycastTarget = false;
            if (t != null)
            {
                RectTransform lr = t.rectTransform;
                lr.anchorMin = new Vector2(0f, 0.04f); lr.anchorMax = new Vector2(1f, 0.36f);
                lr.offsetMin = lr.offsetMax = Vector2.zero;
            }
        }
        return b;
    }

    // ボタンの右上の印（赤い丸）
    static GameObject Mark(Transform button)
    {
        Image dot = HomeKit.Dot(button, HomeKit.Primary, 34f, "Mark");
        RectTransform rt = dot.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(34f, 34f);
        rt.anchoredPosition = new Vector2(-14f, -14f);
        Image ring = HomeKit.Dot(dot.transform, HomeKit.Light, 16f, "In");
        RectTransform ir = ring.rectTransform;
        ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 0.5f);
        ir.sizeDelta = new Vector2(16f, 16f);
        ir.anchoredPosition = Vector2.zero;
        dot.gameObject.SetActive(false);
        return dot.gameObject;
    }

    // ━━━ 押した時 ━━━
    void OpenMap()
    {
        if (!StoryProgress.TutorialDone) return;   // 0 章の間は、案内（HomeTutorial）がこのボタンを「出発」に使う
        HomeSceneManager home = HomeSceneManager.Instance;
        if (home == null || home.stageSelectPanel == null) return;
        if (nextStage != null) StoryProgress.SetFlag(SeenMapFlag + nextStage.name);
        home.stageSelectPanel.SetActive(true);
        StageSelectManager select = Select();
        if (select != null)
        {
            select.RefreshCurrentView();
            if (nextStage != null) select.FocusStage(nextStage);   // ★ 2026-11-26 今挑戦中のステージの印を真ん中に（大陸が違えば、その大陸へ）
        }
        Refresh();
    }

    void OpenEquip()
    {
        EquipmentPanelUI equip = FindObjectOfType<EquipmentPanelUI>(true);
        if (equip != null) equip.OpenPanel();
    }

    static void Go(HomeTab tab)
    {
        if (HomeSceneManager.Instance != null) HomeSceneManager.Instance.SwitchTab(tab);   // 開いていなければ、いつ開くかを伝える
    }

    StageSelectManager Select()
    {
        if (stageSelect == null) stageSelect = GetComponentInChildren<StageSelectManager>(true);
        return stageSelect;
    }

    // ━━━ 中身を最新にする ━━━
    void Refresh()
    {
        if (!built) return;
        hpText.text = $"{HomeKinds.PlayerMaxHp():0}";
        mpText.text = $"{HomeKinds.PlayerMaxMp():0}";
        atkText.text = $"+{AttackPowerCalc.BonusRate() * 100f:0}%";

        RefreshStage();
        equipMark.SetActive(SlotLevels.AnyCanLevelUp(SlotLevels.Kind.Weapon)
                            || SlotLevels.AnyCanLevelUp(SlotLevels.Kind.Skill)
                            || SlotLevels.AnyCanLevelUp(SlotLevels.Kind.Accessory));
        // まだ開いていない機能は、場所を変えずに薄くしておく
        shopGroup.alpha = HomeSceneManager.IsTabOpen(HomeTab.Shop) ? 1f : 0.4f;
        shopMark.SetActive(ShopSheets.Arrival && HomeSceneManager.IsTabOpen(HomeTab.Shop));
        codexGroup.alpha = HomeSceneManager.IsTabOpen(HomeTab.Encyclopedia) ? 1f : 0.4f;

        // ★ 2026-11-26 図鑑の印：NEW の数（数が変わった時だけ作り直す）
        int n = HomeSceneManager.IsTabOpen(HomeTab.Encyclopedia) ? Mathf.Min(EncyclopediaDatabase.NewCount(), 99) : 0;
        if (n != codexNew)
        {
            codexNew = n;
            if (codexMark != null) Destroy(codexMark);
            codexMark = n > 0 ? EquipSheets.Mark(CodexButton.transform, n.ToString()) : null;
        }
    }

    // 次に行くステージ（開いていて、まだクリアしていない最初）。「n章 ステージ a/12」
    void RefreshStage()
    {
        nextStage = null;
        string sub = "";
        StageSelectManager select = Select();
        if (StoryProgress.TutorialDone && select != null && select.continents != null)
        {
            ContinentData at = null, lastAt = null;
            int index = 0, lastIndex = 0;
            StageData last = null;
            foreach (ContinentData c in select.continents)
            {
                if (c == null || c.stages == null) continue;
                for (int i = 0; i < c.stages.Count; i++)
                {
                    StageData s = c.stages[i];
                    if (s == null) continue;
                    if (StageProgress.IsUnlocked(s)) { last = s; lastAt = c; lastIndex = i; }
                    if (nextStage == null && !StageProgress.IsCleared(s) && StageProgress.IsUnlocked(s)) { nextStage = s; at = c; index = i; }
                }
            }
            bool fresh = nextStage != null;
            if (nextStage == null) { nextStage = last; at = lastAt; index = lastIndex; }
            if (nextStage != null && at != null)
                sub = $"{at.continentNumber}章 ステージ {index + 1}/{at.stages.Count}";
            mapMark.SetActive(fresh && !StoryProgress.HasFlag(SeenMapFlag + nextStage.name));
            if (!fresh) nextStage = null;   // 全部クリア済み：印は出さない
        }
        else mapMark.SetActive(false);
        if (mapSub.text != sub) mapSub.text = sub;
    }
}
