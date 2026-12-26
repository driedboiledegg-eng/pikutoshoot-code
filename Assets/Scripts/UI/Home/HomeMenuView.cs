using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ホーム（2026-12-26 作り直し。docs/UI_REBUILD.md §4-1）
//   「最後に戦った場所で立ち止まっている所」。目の流れ：景色の中の魔王と回る武器 → 次に行く面 →「出発」→ 準備の 3 つ
//   ・背景：最後に倒した面の景色（StageScenery）。絵の無い面は、その前でいちばん近い、絵のある面。戦闘と同じカメラの見え方
//   ・次に行く面：章と大陸・番号と名前・12 個の印（済み＝金、ボス＝赤、今＝囲み）
//   ・「出発」＝灯りの板。次のステージの詳細へ直行。横の「マップ」は、戻れる面が 2 つできてから（1 章 2 面の後）
//   ・準備：装備・店・図鑑（戦闘のスキルと同じ丸い木のボタン）。開いた物だけ出す。場所は決まっていて、開いた時に現れる
//   ・印は「することがある」の赤い丸だけ。HP・MP・攻撃力は装備の画面
//   ・上の段（財布・歯車）は HomeWallet。帰った時：持ち帰った物の帯 → 財布と「装備」へ飛ぶ（HomeHaulShow）
//   ExpeditionPanel（討伐タブの紙）に付ける。案内（HomeUI）が使う名前：MapButton・EquipButton・ShopButton・CodexButton
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HomeMenuView : MonoBehaviour
{
    public Button MapButton { get; private set; }      // 琥珀色の「出発」（0 章の案内もこのボタンを使う）
    public Button OpenMapButton { get; private set; }  // 横の「マップ」
    public Button EquipButton { get; private set; }
    public Button ShopButton { get; private set; }
    public Button CodexButton { get; private set; }

    // 下から置く（1 ドット＝4 単位）
    const float ChapterY = 794f, StageY = 706f, PipY = 664f, GoY = 402f, GoH = 208f, RoundY = 146f, RoundS = 204f, LabelY = 82f;
    public const float LowerTop = 860f;   // 文字の上の端。持ち帰りの帯はこの上
    const float Side = 40f;

    bool built;
    float refreshTimer, haulWait;
    RectTransform root, scenery;
    WeaponPreview preview;
    HomeWallet wallet;
    StageSelectManager stageSelect;
    EquipmentPanelUI equipPanel;
    TextMeshProUGUI chapterText, stageText;
    RectTransform pips;
    string pipKey;
    GameObject equipMark, shopMark, codexMark;
    StageData nextStage;
    ContinentData atContinent;
    StageData focusStage;
    float placedWidth;
    bool placedMap;

    void Awake() => Build();

    void OnEnable()
    {
        Build();
        placedWidth = 0f;
        Refresh();
        ShowHome();
        haulWait = 0f;
        HideUnseenHaul();
    }

    void OnDisable()
    {
        HomeHaulShow.Cancel();
        if (scenery != null) scenery.gameObject.SetActive(false);
        if (wallet != null) wallet.Show(false);
    }

    void Update()
    {
        ShowHome();
        Place();
        UpdateHaul();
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

        // 前のホームの部品（人相書き・出没地帯・所持品）は出さない
        foreach (string old in new[] { "PreviewArea", "MapArea", "QuickEquipArea" })
        {
            Transform t = transform.Find(old);
            if (t != null) t.gameObject.SetActive(false);
        }
        Image paper = GetComponent<Image>();
        if (paper != null) { paper.color = new Color(0f, 0f, 0f, 0f); paper.raycastTarget = false; }

        root = HomeKit.Rect(transform, "HomeMenu");
        HomeKit.Fill(root);

        // ① 景色と、その中の魔王・回る武器。画面いっぱい（星空のすぐ手前）に置くので、上の帯や切り欠きの下まで続く
        Canvas canvas = GetComponentInParent<Canvas>(true);
        canvas = canvas != null ? canvas.rootCanvas : null;
        scenery = HomeKit.Rect(canvas != null ? canvas.transform : root, "HomeScenery");
        HomeKit.Fill(scenery);
        Transform back = canvas != null ? canvas.transform.Find("ThemeBackground") : null;
        scenery.SetSiblingIndex(back != null ? back.GetSiblingIndex() + 1 : 0);
        preview = WeaponPreview.Attach(scenery);
        RawImage raw = preview.GetComponent<RawImage>();
        if (raw != null) raw.raycastTarget = false;
        Transform hint = preview.transform.Find("Hint");
        if (hint != null) hint.gameObject.SetActive(false);
        Image low = BattleSkin.Picture(scenery, HomeSkin.Shade(96, 14, 168), "ShadeLow");
        HomeKit.Bottom(low.rectTransform, 540f, 420f);
        Image foot = BattleSkin.Picture(scenery, BattleSkin.White, "ShadeFoot");
        foot.color = new Color32(8, 12, 16, 168);
        HomeKit.Bottom(foot.rectTransform, 0f, 540f);
        Image high = BattleSkin.Picture(scenery, HomeSkin.Shade(42, 8, 100), "ShadeHigh");
        HomeKit.Top(high.rectTransform, 0f, 168f);
        high.rectTransform.localScale = new Vector3(1f, -1f, 1f);
        high.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        high.rectTransform.anchoredPosition = new Vector2(0f, -84f);
        wallet = HomeWallet.Attach(canvas);

        // ② 次に行く面
        chapterText = Label(root, 36f, HomeSkin.Dim, "Chapter");
        HomeKit.Bottom(chapterText.rectTransform, ChapterY, 48f, 48f, 48f);
        stageText = Label(root, 72f, HomeSkin.Text, "Stage");
        HomeKit.Bottom(stageText.rectTransform, StageY, 88f, 48f, 48f);
        stageText.enableAutoSizing = true; stageText.fontSizeMin = 40f; stageText.fontSizeMax = 72f;
        pips = HomeKit.Rect(root, "Pips");
        HomeKit.Bottom(pips, PipY - 30f, 60f, 52f, 40f);

        // ③「出発」と「マップ」（幅は画面に合わせて Place で決める）
        MapButton = Board("MapButton", Depart, out Image _);
        TextMeshProUGUI go = HomeKit.Text(MapButton.transform, "出発", 92f, HomeSkin.Dark, TextAlignmentOptions.Center, "Label");
        HomeKit.Fill(go.rectTransform);
        OpenMapButton = Board("OpenMapButton", OpenMap, out Image _);
        Image mi = BattleSkin.Picture(OpenMapButton.transform, PixIcons.Get("map"), "Icon");
        mi.rectTransform.sizeDelta = new Vector2(80f, 80f);
        mi.rectTransform.anchoredPosition = new Vector2(0f, 34f);
        TextMeshProUGUI ml = Label(OpenMapButton.transform, 36f, HomeSkin.Text, "Label", TextAlignmentOptions.Center);
        ml.text = "マップ";
        HomeKit.Bottom(ml.rectTransform, 42f, 44f);

        // ④ 準備の 3 つ
        EquipButton = Round(0, "装備", "sword", OpenEquip, "EquipButton");
        ShopButton = Round(1, "店", "bag", () => Go(HomeTab.Shop), "ShopButton");
        CodexButton = Round(2, "図鑑", "book", () => Go(HomeTab.Encyclopedia), "CodexButton");
        equipMark = Mark(EquipButton.transform);
        shopMark = Mark(ShopButton.transform);   // 入荷（品が替わった）
        codexMark = Mark(CodexButton.transform);
    }

    static TextMeshProUGUI Label(Transform parent, float size, Color color, string name, TextAlignmentOptions align = TextAlignmentOptions.Left)
    {
        TextMeshProUGUI t = HomeKit.Text(parent, "", size, color, align, name);
        t.outlineWidth = 0.2f; t.outlineColor = new Color32(9, 13, 14, 255);
        return t;
    }

    Button Press(Image face, UnityEngine.Events.UnityAction onClick)
    {
        Button b = face.gameObject.AddComponent<Button>();
        b.targetGraphic = face;
        b.onClick.AddListener(() => Sound.Play(Sound.UiTap, 0.6f));
        b.onClick.AddListener(() => HomeGuide.NotePressed(b));
        b.onClick.AddListener(onClick);
        ButtonPress.Add(face.gameObject, 0.96f);
        return b;
    }

    Button Board(string name, UnityEngine.Events.UnityAction onClick, out Image face)
    {
        face = BattleSkin.Picture(root, null, name, true);
        return Press(face, onClick);
    }

    Button Round(int index, string label, string icon, UnityEngine.Events.UnityAction onClick, string name)
    {
        Image face = BattleSkin.Picture(root, HomeSkin.Round, name, true);
        RectTransform rt = face.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.185f + index * 0.315f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(RoundS, RoundS);
        rt.anchoredPosition = new Vector2(0f, RoundY + RoundS * 0.5f);
        Image ic = BattleSkin.Picture(rt, PixIcons.Get(icon), "Icon");
        ic.rectTransform.sizeDelta = new Vector2(112f, 112f);
        TextMeshProUGUI t = Label(rt, 44f, HomeSkin.Text, "Label", TextAlignmentOptions.Center);
        t.text = label;
        HomeKit.Bottom(t.rectTransform, LabelY - RoundY, 56f, -40f, -40f);
        Button b = Press(face, onClick);
        HitPad.Add(rt, 30f, 76f, 30f, 10f);   // 名前の所を押してもよい
        return b;
    }

    // ボタンの右上の印（することがある）
    static GameObject Mark(Transform button)
    {
        Image dot = BattleSkin.Picture(button, HomeSkin.Mark, "Mark");
        RectTransform rt = dot.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.sizeDelta = new Vector2(44f, 44f);
        rt.anchoredPosition = new Vector2(-28f, -20f);
        dot.gameObject.SetActive(false);
        return dot.gameObject;
    }

    // ━━━ 幅に合わせて置く（板の絵は 1 ドット単位で描くので、幅が変わった時だけ作り直す）━━━
    void Place()
    {
        float w = root.rect.width;
        bool map = OpenMapButton.gameObject.activeSelf;
        if (w < 100f || (Mathf.Approximately(w, placedWidth) && map == placedMap)) return;
        placedWidth = w; placedMap = map;
        const float mapW = 248f, gap = 24f;
        int dots = Mathf.FloorToInt((w - Side * 2f - (map ? mapW + gap : 0f)) / HomeSkin.Dot);
        BoardAt(MapButton, HomeSkin.Lit(dots, 52), Side, dots * HomeSkin.Dot);
        if (map) BoardAt(OpenMapButton, BattleSkin.Board(62, 52), w - Side - mapW, mapW);
    }
    static void BoardAt(Button b, Sprite s, float x, float w)
    {
        b.image.sprite = s;
        RectTransform rt = (RectTransform)b.transform;
        rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, GoH);
        rt.anchoredPosition = new Vector2(x + w * 0.5f, GoY + GoH * 0.5f);
    }

    // ━━━ 景色と上の段は、ホームがそのまま見えている間だけ ━━━
    void ShowHome()
    {
        bool on = OnTop();
        if (scenery != null && scenery.gameObject.activeSelf != on) scenery.gameObject.SetActive(on);
        if (wallet != null) wallet.Show(on);
        if (!on || preview == null) return;
        // 魔王は、上の段と文字の間の真ん中あたり（縦に長い画面では下から 6 割）
        float h = scenery.rect.height;
        if (h > 100f) preview.ShowScenery(PlaceStage(), Mathf.Max(0.603f, (LowerTop + 380f) / h));
    }

    // ─── 最後に倒した面（背景）───
    const string WonFlag = "HomeAt:";
    public static void NoteStageWon(StageData stage)
    {
        foreach (string f in StoryProgress.GetFlags()) if (f.StartsWith(WonFlag)) StoryProgress.ClearFlag(f);
        if (stage != null) StoryProgress.SetFlag(WonFlag + stage.name.Replace("(Clone)", ""));
    }
    StageData placeStage;
    string placeKey;
    StageData PlaceStage()
    {
        string won = null;
        foreach (string f in StoryProgress.GetFlags()) if (f.StartsWith(WonFlag)) won = f.Substring(WonFlag.Length);
        string key = won ?? "-" + StageProgress.GetClearedNames().Count;
        if (key == placeKey) return placeStage;
        placeKey = key;
        // 0 章から順に見て、その面までで最後に絵のあった面。印が無いセーブは、倒した中でいちばん先の面まで
        List<StageData> all = new List<StageData>();
        if (Chapter0.Continent != null) all.AddRange(Chapter0.Continent.stages);
        int chapter0 = all.Count;
        StageSelectManager select = Select();
        if (select != null && select.continents != null)
            foreach (ContinentData c in select.continents) if (c != null && c.stages != null) all.AddRange(c.stages);
        int at = won != null ? all.FindIndex(s => s != null && s.name == won) : all.FindLastIndex(s => StageProgress.IsCleared(s));
        if (at < 0) at = chapter0 - 1;
        placeStage = null;
        for (int i = at; i >= 0 && placeStage == null; i--) if (StageScenery.Has(all[i])) placeStage = all[i];
        if (placeStage == null) placeStage = all.Find(StageScenery.Has);
        return placeStage;
    }

    // ━━━ 押した時 ━━━
    // 出発：次のステージの詳細へ直行（地図を挟まない）。全部クリア済みなら地図を開く
    void Depart()
    {
        // ★ 2026-12-07 0 章の間は、次の 0 章のステージへ（ふつうはホームを通らないが、通った時に止まらないように）
        if (!StoryProgress.TutorialDone) { Chapter0.LoadNextStage(); return; }
        if (nextStage == null) { OpenMap(); return; }
        HomeSceneManager home = HomeSceneManager.Instance;
        if (home == null || home.stageSelectPanel == null) return;
        StageData stage = nextStage;
        home.stageSelectPanel.SetActive(true);
        StageSelectManager select = Select();
        if (select != null)
        {
            select.RefreshCurrentView();
            select.OpenDetailOf(stage);
        }
        Refresh();
    }

    void OpenMap()
    {
        if (!StoryProgress.TutorialDone) return;
        HomeSceneManager home = HomeSceneManager.Instance;
        if (home == null || home.stageSelectPanel == null) return;
        home.stageSelectPanel.SetActive(true);
        StageSelectManager select = Select();
        if (select != null)
        {
            select.RefreshCurrentView();
            if (nextStage != null) select.FocusStage(nextStage);   // 今挑戦中のステージの印を真ん中に（大陸が違えば、その大陸へ）
        }
        Refresh();
    }

    void OpenEquip()
    {
        // ★ 2026-12-26 付け替えの案内の間は、すすめる物を選んだ状態で開く
        if (HomeGuide.Wanted != null) { EquipSheets.GoEquip(HomeGuide.Wanted); return; }
        if (HomeGuide.WantsSlot) EquipSheets.Kind = 0;
        EquipmentPanelUI equip = Equip();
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

    EquipmentPanelUI Equip()
    {
        if (equipPanel == null) equipPanel = FindObjectOfType<EquipmentPanelUI>(true);
        return equipPanel;
    }

    // ━━━ 持ち帰りの演出（HomeHaulShow）━━━
    // ホームがそのまま見えている時だけ（地図・装備・案内の間は待つ）
    bool MenuVisible()
    {
        return StoryProgress.TutorialDone && !TutorialGate.Guiding && Time.timeScale > 0f && OnTop();
    }

    // 地図・装備・ほかのタブが重なっていない
    bool OnTop()
    {
        if (!isActiveAndEnabled) return false;
        HomeSceneManager home = HomeSceneManager.Instance;
        if (home == null || home.CurrentTab != HomeTab.Expedition) return false;
        if (home.stageSelectPanel != null && home.stageSelectPanel.activeSelf) return false;
        EquipmentPanelUI equip = Equip();
        if (equip != null && equip.equipmentPanel != null && equip.equipmentPanel.activeSelf) return false;
        return true;
    }

    // まだ見せていない分は、上の財布の数字から引いておく（見せる時に増えていく）。ホームが隠れている間は本当の数字
    void HideUnseenHaul()
    {
        if (HomeHaulShow.Playing) return;
        bool hide = HomeHaul.Pending && MenuVisible();
        GoldTextUI.HiddenGold = hide ? HomeHaul.Gold : 0;
        GoldTextUI.HiddenMedals = hide ? HomeHaul.Medals : 0;
    }

    void UpdateHaul()
    {
        if (HomeHaulShow.Playing)
        {
            if (!MenuVisible()) HomeHaulShow.Cancel();
            return;
        }
        if (!HomeHaul.Pending) return;
        HideUnseenHaul();
        if (!MenuVisible()) { haulWait = 0f; return; }
        haulWait += Time.unscaledDeltaTime;
        if (haulWait < 0.45f) return;
        haulWait = 0f;
        HomeHaulShow.Play(root, EquipButton);
    }

    // ━━━ 中身を最新にする ━━━
    void Refresh()
    {
        if (!built) return;
        if (EncyclopediaDatabase.Enemies.Count == 0) EncyclopediaDatabase.Build();   // ボスの面と図鑑の印に使う（起動して最初のホームではまだ無い）
        RefreshStage();

        // 開いた物だけ出す。初めて出る時は、ふくらんで現れる
        bool shop = HomeSceneManager.IsTabOpen(HomeTab.Shop), codex = HomeSceneManager.IsTabOpen(HomeTab.Encyclopedia);
        Reveal(OpenMapButton, StoryProgress.TutorialDone && MapOpen());
        Reveal(ShopButton, shop);
        Reveal(CodexButton, codex);

        // 印：装備＝新しい物か、上げられる枠がある／店＝入荷／図鑑＝新しい記事か、受け取れる記録がある
        equipMark.SetActive(StoryProgress.TutorialDone && HomeKinds.NewCount() > 0
                            || SlotLevels.AnyCanLevelUp(SlotLevels.Kind.Weapon)
                            || SlotLevels.AnyCanLevelUp(SlotLevels.Kind.Skill)
                            || SlotLevels.AnyCanLevelUp(SlotLevels.Kind.Accessory));
        shopMark.SetActive(shop && ShopSheets.Arrival);
        codexMark.SetActive(codex && (EncyclopediaDatabase.NewCount() > 0
                            || HomeSceneManager.IsTabOpen(HomeTab.Achievement) && Achievements.Ready().Count > 0));
    }

    static void Reveal(Button b, bool open)
    {
        if (b.gameObject.activeSelf != open) b.gameObject.SetActive(open);
        if (!open) return;
        string flag = "home_shown_" + b.name;
        if (StoryProgress.HasFlag(flag)) return;
        StoryProgress.SetFlag(flag);
        HomeGuide.NoteAppeared(b);   // 押すまで光る（重なった時は次の帰りに）
        UiFx.Pop(b.transform, 0.3f, 0.4f, 0.5f);
    }

    public static ContinentData Chapter1
    {
        get
        {
            HomeMenuView v = FindObjectOfType<HomeMenuView>(true);
            StageSelectManager s = v != null ? v.Select() : null;
            return s != null && s.continents != null ? s.continents.Find(c => c != null && c.continentNumber == 1 && c.stages != null) : null;
        }
    }

    // マップ：戻れる面が 2 つできてから（0 章は数えない。★ 2026-12-26 1 面の後は装備の案内だけにする）。もう出ていたセーブは出したまま
    bool MapOpen()
    {
        if (StoryProgress.HasFlag("home_shown_" + OpenMapButton.name)) return true;
        int n = 0;
        StageSelectManager select = Select();
        if (select == null || select.continents == null) return false;
        foreach (ContinentData c in select.continents)
            if (c != null && c.stages != null) n += c.stages.FindAll(s => s != null && StageProgress.IsCleared(s)).Count;
        return n >= 2;
    }

    // 章の中の面の印
    void RefreshPips()
    {
        ContinentData c = atContinent;
        int count = c != null && c.stages != null ? c.stages.Count : 0;
        string key = c != null ? c.name + (focusStage != null ? focusStage.name : "") : "";
        for (int i = 0; i < count; i++) key += StageProgress.IsCleared(c.stages[i]) ? "1" : "0";
        if (key == pipKey) return;
        pipKey = key;
        HomeKit.Clear(pips);
        for (int i = 0; i < count; i++)
        {
            StageData s = c.stages[i];
            bool done = StageProgress.IsCleared(s), boss = StageSelectManager.IsBossStage(s);
            float x = 16f + i * 52f;
            Image p = Pip(HomeSkin.Pip(boss ? 4 : 2), x);
            p.color = done ? new Color32(226, 176, 80, 255) : boss ? new Color32(200, 64, 50, 255) : new Color32(120, 128, 116, 255);
            if (s == focusStage) Pip(HomeSkin.PipFrame, x);
        }
    }
    Image Pip(Sprite s, float x)
    {
        Image i = BattleSkin.Picture(pips, s, "Pip");
        RectTransform r = i.rectTransform;
        r.anchorMin = r.anchorMax = new Vector2(0f, 0.5f);
        r.sizeDelta = s.rect.size * HomeSkin.Dot;
        r.anchoredPosition = new Vector2(x, 0f);
        return i;
    }

    // ★ 2026-12-15 出発で出すステージ（開発者「さっきクリアしたステージが初めてなら次のステージ、周回しているなら前回と同じステージ」）
    //   クリア済みのステージを始めた時だけ「周回」の印（フラグ Replay:<名前>）を残す。初めてのステージを始めたら消す
    const string ReplayFlag = "Replay:";
    public static void NoteStageStart(StageData stage)
    {
        foreach (string f in StoryProgress.GetFlags()) if (f.StartsWith(ReplayFlag)) StoryProgress.ClearFlag(f);
        if (stage != null && StageProgress.IsCleared(stage)) StoryProgress.SetFlag(ReplayFlag + stage.name);
    }
    static string ReplayStageName()
    {
        foreach (string f in StoryProgress.GetFlags()) if (f.StartsWith(ReplayFlag)) return f.Substring(ReplayFlag.Length);
        return null;
    }

    // 次に行くステージ（開いていて、まだクリアしていない最初）。全部クリア済みなら、最後に開いたステージを出す
    //   ★ 2026-12-15 前回が周回なら、そのステージ
    void RefreshStage()
    {
        nextStage = null;
        string chapter = "", title = "";
        bool tutorialDone = StoryProgress.TutorialDone;
        StageSelectManager select = Select();
        if (tutorialDone && select != null && select.continents != null)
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
            string replay = ReplayStageName();
            if (replay != null)
            {
                foreach (ContinentData c in select.continents)
                {
                    if (c == null || c.stages == null) continue;
                    int i = c.stages.FindIndex(s => s != null && s.name == replay);
                    if (i >= 0 && StageProgress.IsUnlocked(c.stages[i])) { nextStage = c.stages[i]; at = c; index = i; break; }
                }
            }
            bool fresh = nextStage != null;
            if (nextStage == null) { nextStage = last; at = lastAt; index = lastIndex; }
            atContinent = at; focusStage = nextStage;
            if (nextStage != null && at != null)
            {
                chapter = $"{at.continentNumber}章　{at.continentName}";
                title = $"{index + 1}　{nextStage.stageName}";
            }
            if (!fresh) nextStage = null;   // 全部クリア済み：「出発」は地図を開く
        }
        if (chapterText.text != chapter) chapterText.text = chapter;
        if (stageText.text != title) stageText.text = title;
        RefreshPips();
    }
}
