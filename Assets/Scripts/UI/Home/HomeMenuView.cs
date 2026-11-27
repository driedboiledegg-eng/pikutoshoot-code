using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ホーム（2026-11-27 作り直し。docs/UI_REBUILD.md §4 拠点）
//   目の流れ：上から「今の自分（魔王と回る武器）」→「強さ（HP・MP・攻撃力）」→「次に行く所」→「出発」
//   ・魔王の周り：枠を付けず星空の上に軌道の点の輪。今の武器が回る（見るだけ。押せない）
//   ・次の札：n章と大陸の名前・進み具合 a/12・ステージの番号と名前。琥珀色の「出発」＝次のステージの詳細へ直行
//     横の「マップ」＝地図を開く（ほかのステージ・世界）。全部クリア済みの時は「出発」も地図を開く
//   ・下の段：装備・店・図鑑（押す回数の多い順に左から。親指の届く所）
//   ・帰った時：持ち帰った物の帯が魔王の下に出て、コインは上の財布へ、物は「装備」へ飛ぶ（HomeHaulShow）
//   ExpeditionPanel（討伐タブの紙）に付ける。案内（HomeUI）が使う名前：MapButton・EquipButton・ShopButton・CodexButton
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HomeMenuView : MonoBehaviour
{
    public Button MapButton { get; private set; }      // 琥珀色の「出発」（0 章の案内もこのボタンを使う）
    public Button OpenMapButton { get; private set; }  // 横の「マップ」
    public Button EquipButton { get; private set; }
    public Button ShopButton { get; private set; }
    public Button CodexButton { get; private set; }

    const string SeenMapFlag = "seen_map_";
    const float HeroH = 1080f, StatsY = 1096f, NextY = 1200f, NextH = 340f, NavH = 208f;

    bool built;
    float refreshTimer, haulWait;
    RectTransform root;
    StageSelectManager stageSelect;
    EquipmentPanelUI equipPanel;
    TextMeshProUGUI hpText, mpText, atkText, chapterText, progressText, stageText;
    GameObject mapMark, equipMark, shopMark, codexMark;
    int codexNew = -1;   // 図鑑の印に出している NEW の数
    CanvasGroup shopGroup, codexGroup;
    StageData nextStage;
    bool wideDepart;

    void Awake() => Build();

    void OnEnable()
    {
        Build();
        Refresh();
        haulWait = 0f;
        HideUnseenHaul();
    }

    void OnDisable() => HomeHaulShow.Cancel();

    void Update()
    {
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

        // ① 魔王と、周りを回る今の武器（枠なし。星空の上に軌道の点）
        RectTransform hero = HomeKit.Rect(root, "Orbit");
        // ★ 2026-11-27 細い画面（iPhone など。キャンバスの幅が 1080 より狭い）でも真ん中に来るよう、上の真ん中に固定の大きさで置く
        hero.anchorMin = hero.anchorMax = new Vector2(0.5f, 1f);
        hero.pivot = new Vector2(0.5f, 1f);
        hero.sizeDelta = new Vector2(1080f, HeroH);
        hero.anchoredPosition = Vector2.zero;
        RectTransform rings = HomeKit.Rect(hero, "Rings");
        HomeKit.Fill(rings);
        DotRing(rings, 478f, SkillFx.A(UITheme.Line, 0.9f));
        DotRing(rings, 352f, SkillFx.A(UITheme.Line, 0.75f));
        DotRing(rings, 226f, SkillFx.A(UITheme.Line, 0.6f));
        RectTransform window = HomeKit.Rect(hero, "Window");
        HomeKit.Fill(window, 24f, 4f, 24f, 4f);
        WeaponPreview preview = WeaponPreview.Attach(window, 0f);
        if (preview != null)
        {
            RawImage raw = preview.GetComponent<RawImage>();
            if (raw != null) raw.raycastTarget = false;
            Transform hint = preview.transform.Find("Hint");
            if (hint != null) hint.gameObject.SetActive(false);
        }

        // ② 強さ：HP・MP・攻撃力
        RectTransform stats = HomeKit.Rect(root, "Stats");
        HomeKit.Top(stats, StatsY, 84f, 24f, 24f);   // 幅は画面に合わせる
        hpText = Stat(stats, 0, "HP", HomeKit.HpCol);
        mpText = Stat(stats, 1, "MP", HomeKit.MpCol);
        atkText = Stat(stats, 2, "攻撃力", HomeKit.Atk);

        // ③ 次に行く所と「出発」
        Image next = HomeKit.Plate(root, Pix.Shape.Frame, UITheme.Panel, "NextStage");
        HomeKit.Top(next.rectTransform, NextY, NextH, 24f, 24f);
        chapterText = HomeKit.Text(next.transform, "", 32f, UITheme.SubText, TextAlignmentOptions.Left, "Chapter", true);
        HomeKit.Top(chapterText.rectTransform, 14f, 50f, 28f, 240f);
        progressText = HomeKit.Text(next.transform, "", 34f, UITheme.Gold, TextAlignmentOptions.Right, "Progress", true);
        HomeKit.TR(progressText.rectTransform, 28f, 14f, 200f, 50f);
        Image line = HomeKit.Box(next.transform, UITheme.Line, "Line");
        HomeKit.Top(line.rectTransform, 70f, 3f, 24f, 24f);
        stageText = HomeKit.Text(next.transform, "", 52f, UITheme.Text, TextAlignmentOptions.Left, "Stage", true);
        HomeKit.Top(stageText.rectTransform, 82f, 84f, 28f, 28f);
        stageText.enableAutoSizing = true; stageText.fontSizeMin = 30f; stageText.fontSizeMax = 52f;

        MapButton = HomeKit.Button(next.transform, "出発", HomeKit.Btn.Primary, Depart, 64f, "MapButton");
        HomeKit.Top((RectTransform)MapButton.transform, 180f, 136f, 24f, 260f);
        mapMark = Mark(MapButton.transform);
        OpenMapButton = HomeKit.Button(next.transform, "マップ", HomeKit.Btn.Normal, OpenMap, 40f, "OpenMapButton");
        HomeKit.TR((RectTransform)OpenMapButton.transform, 24f, 180f, 220f, 136f);

        // ④ 装備・店・図鑑（同じ大きさ）
        EquipButton = Small(root, 0, "装備", "nav_strengthen", OpenEquip, "EquipButton");
        ShopButton = Small(root, 1, "店", "nav_shop", () => Go(HomeTab.Shop), "ShopButton");
        CodexButton = Small(root, 2, "図鑑", "nav_codex", () => Go(HomeTab.Encyclopedia), "CodexButton");
        equipMark = Mark(EquipButton.transform);
        shopGroup = ShopButton.gameObject.AddComponent<CanvasGroup>();
        shopMark = Mark(ShopButton.transform);   // 入荷（品が替わった）
        codexGroup = CodexButton.gameObject.AddComponent<CanvasGroup>();
    }

    // 軌道の輪：小さな四角の点を円に並べる（線の絵を伸ばすとぼけるので、点で描く）
    static void DotRing(RectTransform parent, float radius, Color color)
    {
        int count = Mathf.RoundToInt(2f * Mathf.PI * radius / 30f);
        for (int i = 0; i < count; i++)
        {
            float a = i * Mathf.PI * 2f / count;
            Image dot = HomeKit.Box(parent, color, "Dot");
            RectTransform rt = dot.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(6f, 6f);
            rt.anchoredPosition = new Vector2(Mathf.Round(Mathf.Cos(a) * radius), Mathf.Round(Mathf.Sin(a) * radius));
        }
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
        rt.offsetMin = new Vector2(index == 0 ? 24f : 8f, 24f); rt.offsetMax = new Vector2(index == 2 ? -24f : -8f, 24f + NavH);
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

    // ボタンの右上の印（丸）
    static GameObject Mark(Transform button)
    {
        Image dot = HomeKit.Dot(button, UITheme.Danger, 34f, "Mark");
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
    // 出発：次のステージの詳細へ直行（地図を挟まない）。全部クリア済みなら地図を開く
    void Depart()
    {
        if (!StoryProgress.TutorialDone) return;   // 0 章の間は、案内（HomeTutorial）がこのボタンを「出発」に使う
        if (nextStage == null) { OpenMap(); return; }
        HomeSceneManager home = HomeSceneManager.Instance;
        if (home == null || home.stageSelectPanel == null) return;
        StageData stage = nextStage;
        StoryProgress.SetFlag(SeenMapFlag + stage.name);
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
        if (nextStage != null) StoryProgress.SetFlag(SeenMapFlag + nextStage.name);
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
        if (!isActiveAndEnabled || !StoryProgress.TutorialDone || TutorialGate.Guiding || Time.timeScale <= 0f) return false;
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

        // 図鑑の印：NEW の数（数が変わった時だけ作り直す）
        int n = HomeSceneManager.IsTabOpen(HomeTab.Encyclopedia) ? Mathf.Min(EncyclopediaDatabase.NewCount(), 99) : 0;
        if (n != codexNew)
        {
            codexNew = n;
            if (codexMark != null) Destroy(codexMark);
            codexMark = n > 0 ? EquipSheets.Mark(CodexButton.transform, n.ToString()) : null;
        }
    }

    // 次に行くステージ（開いていて、まだクリアしていない最初）。全部クリア済みなら、最後に開いたステージを出す
    void RefreshStage()
    {
        nextStage = null;
        string chapter = "", progress = "", title = "";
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
            bool fresh = nextStage != null;
            if (nextStage == null) { nextStage = last; at = lastAt; index = lastIndex; }
            if (nextStage != null && at != null)
            {
                int cleared = 0;
                foreach (StageData s in at.stages) if (s != null && StageProgress.IsCleared(s)) cleared++;
                chapter = $"{at.continentNumber}章　{at.continentName}";
                progress = $"{cleared}/{at.stages.Count}";
                title = $"{index + 1}　{nextStage.stageName}";
            }
            mapMark.SetActive(fresh && !StoryProgress.HasFlag(SeenMapFlag + nextStage.name));
            if (!fresh) nextStage = null;   // 全部クリア済み：「出発」は地図を開く
        }
        else mapMark.SetActive(false);
        if (chapterText.text != chapter) chapterText.text = chapter;
        if (progressText.text != progress) progressText.text = progress;
        if (stageText.text != title) stageText.text = title;

        // 0 章の間は地図が無い：「マップ」を隠して「出発」を広げる
        bool wide = !tutorialDone;
        if (wide != wideDepart || OpenMapButton.gameObject.activeSelf == wide)
        {
            wideDepart = wide;
            OpenMapButton.gameObject.SetActive(!wide);
            UITheme.PlaceTopLeft((RectTransform)MapButton.transform, 24f, 180f, wide ? 984f : 748f, 136f);
        }
    }
}
