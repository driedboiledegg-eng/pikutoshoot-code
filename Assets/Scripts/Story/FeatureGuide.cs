using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ホームの機能が開いた時の案内（2026-10-29。開く決まりは FeatureUnlock）
//   2026-11-15 作り直し：紫の説明カードをやめ、指＋操作ヒントの札＋無機質な知らせ（StoryUI.Notice）だけにした。
//   ホームに戻った時（Chapter0.EnterIfNeeded から）に、まだ案内していない開いた機能を1つずつ案内する。
//     図鑑・ショップ：知らせ「〜：開放」→ 下のタブを指で示して開かせる
//     実績：知らせ「実績：開放」とタブの光だけ（押させない）
//     強化：知らせ「強化：開放」→ 武器の枠1を Lv1 → Lv2 にレベルアップさせる（足りないゴールドは渡して「ゴールド +N」。もう Lv2 なら飛ばす）
//     亡者の市：初めて負けた時だけ。知らせ「亡者のメダル +20」「亡者の市：開放」→ 売買 → 亡者の市 →「武器の装備枠をふやす」（もう買っていれば飛ばす）
//     限界突破：1章12ステージの後、同じ物を初めて2つ持った時。強化のタブを光らせて知らせ「限界突破：開放」
//   無くした物：2回続けて負けた時のカード、3回続けて負けた時のゴールド、章クリアのカード（結果の画面の知らせに。ResultManager）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class FeatureGuide : MonoBehaviour
{
    const string HintTap = "タップ";

    public static void StartIfNeeded()
    {
        if (FindObjectOfType<FeatureGuide>() != null) return;
        new GameObject("FeatureGuide").AddComponent<FeatureGuide>();
    }

    bool blocking;

    IEnumerator Start()
    {
        // ほかの案内・演出が終わるのを待つ
        yield return new WaitForSecondsRealtime(0.6f);
        while (StageSelectManager.EffectsPlaying || FindObjectOfType<HomeIntro>() != null
               || FindObjectOfType<Chapter2HomeTutorial>() != null || FindObjectOfType<HomeTutorial>() != null)
            yield return null;

        HomeSceneManager home = HomeSceneManager.Instance;
        if (home == null || InventoryManager.Instance == null) { Destroy(gameObject); yield break; }
        FeatureUnlock.InitIfNeeded();
        StoryUI.Ensure();

        yield return ChapterEnd();

        // 初めて負けた時：亡者の市
        if (FeatureUnlock.FirstDefeatDone && FeatureUnlock.IsOpen(FeatureUnlock.Feature.DeathShop) && !StoryProgress.HasFlag(FirstDefeatGuideFlag))
        {
            StoryProgress.SetFlag(FirstDefeatGuideFlag);
            FeatureUnlock.MarkAnnounced(FeatureUnlock.Feature.DeathShop);
            Save();
            home.RefreshLocks();
            Block(true);
            yield return DeathShopGuide();
            Block(false);
            home.SwitchTab(HomeTab.Expedition);
            yield return new WaitForSecondsRealtime(0.3f);
        }

        FeatureUnlock.Feature[] order =
        {
            FeatureUnlock.Feature.Encyclopedia, FeatureUnlock.Feature.Strengthen,
            FeatureUnlock.Feature.Shop, FeatureUnlock.Feature.Achievement, FeatureUnlock.Feature.LimitBreak,
        };
        foreach (FeatureUnlock.Feature f in order)
        {
            if (!FeatureUnlock.IsOpen(f) || FeatureUnlock.Announced(f)) continue;
            if (f == FeatureUnlock.Feature.LimitBreak && !OwnsDuplicate()) continue;   // 同じ物を2つ持つまで知らせない
            FeatureUnlock.MarkAnnounced(f);   // 先に印を付ける（途中で画面が変わっても、もう一度出て邪魔をしない）
            Save();
            home.RefreshLocks();
            switch (f)
            {
                case FeatureUnlock.Feature.Encyclopedia:
                    yield return TabGuide(HomeTab.Encyclopedia, "EncyclopediaButton", "図鑑：開放", "図鑑");
                    break;
                case FeatureUnlock.Feature.Shop:
                    yield return TabGuide(HomeTab.Shop, "ShopButton", "ショップ：開放", "ショップ");
                    break;
                case FeatureUnlock.Feature.Achievement:
                    yield return Glow("AchievementButton", "実績：開放");
                    break;
                case FeatureUnlock.Feature.Strengthen:
                    Block(true);
                    yield return StrengthenGuide();
                    Block(false);
                    home.SwitchTab(HomeTab.Expedition);
                    break;
                case FeatureUnlock.Feature.LimitBreak:
                    yield return Glow("StrengthenButton", "限界突破：開放");
                    break;
            }
            yield return new WaitForSecondsRealtime(0.3f);
        }
        home.RefreshLocks();

        if (WorldMapTutorial.Pending)
        {
            Block(true);
            yield return WorldMapGuide();
            Block(false);
        }
        Destroy(gameObject);
    }

    // ━━━ 世界地図（1章12ステージの後）：ステージの札 → 世界地図 → 次の大陸 ━━━
    IEnumerator WorldMapGuide()
    {
        StoryUI.Notice("新たな大陸へ");
        HomeSceneManager home = HomeSceneManager.Instance;
        if (home.CurrentTab != HomeTab.Expedition) home.SwitchTab(HomeTab.Expedition);
        yield return null;
        if (!HomeUI.StagesOpen && HomeUI.StageButton != null)
            yield return HomeTutorial.GuideOn(HintTap, () => HomeUI.StageButton != null ? (RectTransform)HomeUI.StageButton.transform : null, () => HomeUI.StagesOpen);
        if (!HomeUI.StagesOpen) yield break;
        yield return new WaitForSecondsRealtime(0.4f);

        WorldMapView view = null;
        yield return HomeTutorial.GuideOn(HintTap, WorldMapButton, () => (view = FindObjectOfType<WorldMapView>()) != null);
        if (view == null) yield break;   // 開いた時に WorldMapTutorial.OnMapOpened が印を付ける
        yield return new WaitForSecondsRealtime(0.7f);

        if (view != null && view.HasNext)
        {
            int start = view.Selected;
            yield return HomeTutorial.GuideOn(HintTap, () => view != null ? view.NextButton : null, () => view == null || view.Selected != start);
            yield return new WaitForSecondsRealtime(0.5f);
        }
        if (view != null)
            yield return HomeTutorial.GuideOn(HintTap, () => view != null ? view.DecideButton : null, () => view == null);
    }

    static RectTransform WorldMapButton()
    {
        foreach (StageSelectManager m in FindObjectsOfType<StageSelectManager>())
            foreach (RectTransform r in m.GetComponentsInChildren<RectTransform>())
                if (r.name == "WorldMapButton" && r.gameObject.activeInHierarchy) return r;
        return null;
    }

    void OnDestroy() { if (blocking) TutorialInputBlock.End(); }

    void Block(bool on)
    {
        if (on && !blocking) TutorialInputBlock.Begin();
        if (!on && blocking) TutorialInputBlock.End();
        blocking = on;
    }

    static void Save() { if (SaveManager.Instance != null) SaveManager.Instance.Save(); }

    // ━━━ 図鑑・ショップ：知らせ → 下のタブを押させる（タブを開けば終わり）━━━
    IEnumerator TabGuide(HomeTab tab, string button, string notice, string hint)
    {
        StoryUI.Notice(notice);
        RectTransform nav = NavButton(button);
        if (nav == null) yield break;
        Block(true);
        yield return HomeTutorial.GuideOn(hint, () => nav, () => HomeSceneManager.Instance != null && HomeSceneManager.Instance.CurrentTab == tab);
        Block(false);
        yield return new WaitForSecondsRealtime(0.8f);   // 開いた画面を少し見せる
        if (HomeSceneManager.Instance != null) HomeSceneManager.Instance.SwitchTab(HomeTab.Expedition);
    }

    // ━━━ 実績・限界突破：知らせと、タブの光だけ（押させない。入力も止めない）━━━
    IEnumerator Glow(string button, string notice)
    {
        StoryUI.Notice(notice);
        RectTransform nav = NavButton(button);
        UIHighlight frame = nav != null ? UIHighlight.On(nav) : null;
        yield return new WaitForSecondsRealtime(2.6f);
        if (frame != null) frame.Off();
    }

    static RectTransform NavButton(string name)
    {
        foreach (Canvas c in FindObjectsOfType<Canvas>())
        {
            Transform t = c.transform.Find("BottomNav/" + name);
            if (t != null) return (RectTransform)t;
        }
        return null;
    }

    // 同じ武器・スキル・アクセサリを2つ以上持っているか（限界突破の知らせのきっかけ）
    static bool OwnsDuplicate()
    {
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null) return false;
        var seen = new System.Collections.Generic.HashSet<Object>();
        foreach (InventoryItem i in inv.WeaponInventory)
            if (i != null && i.weaponData != null && !seen.Add(i.weaponData)) return true;
        foreach (SkillInventoryItem i in inv.SkillInventory)
            if (i != null && i.skillData != null && !seen.Add(i.skillData)) return true;
        foreach (AccessoryInventoryItem i in inv.AccessoryInventory)
            if (i != null && i.accessoryData != null && !seen.Add(i.accessoryData)) return true;
        return false;
    }

    // ━━━ 亡者の市（初めて負けた時）━━━
    const string FirstDefeatGuideFlag = "seen_first_defeat_guide";

    IEnumerator DeathShopGuide()
    {
        StoryUI.Notice($"亡者のメダル +{FeatureUnlock.FirstDefeatCoins}");
        StoryUI.Notice("亡者の市：開放");

        // もう買っている・メダルが足りない時は、知らせだけで終わる（進めなくなる案内を作らない）
        DeathShopManager mgr = DeathShopManager.Instance;
        DeathShopItemData slot = mgr != null ? mgr.shopItems.Find(i => i != null && i.name == "WeaponEquipSlot_Up") : null;
        int coins = GameManager.Instance != null ? GameManager.Instance.deathCoins : 0;
        if (slot == null || mgr.GetPurchaseCount(slot) > 0 || coins < mgr.GetCurrentPrice(slot)) yield break;

        // 売買タブ → 下の一段の「亡者の市」 → シート
        HomeSceneManager home = HomeSceneManager.Instance;
        if (home != null && home.CurrentTab != HomeTab.Shop)
        {
            RectTransform shopNav = NavButton("ShopButton");
            if (shopNav == null) yield break;
            yield return HomeTutorial.GuideOn(HintTap, () => shopNav, () => home.CurrentTab == HomeTab.Shop);
            yield return new WaitForSecondsRealtime(0.3f);
        }
        if (HomeUI.DeathShopButton == null) yield break;
        yield return HomeTutorial.GuideOn(HintTap, () => HomeUI.DeathShopButton != null ? (RectTransform)HomeUI.DeathShopButton.transform : null, () => HomeUI.ReaperOpen);
        if (!HomeUI.ReaperOpen) yield break;
        yield return new WaitForSecondsRealtime(0.5f);

        int before = mgr.GetPurchaseCount(slot);
        yield return HomeTutorial.GuideOn(HintTap, () => HomeUI.ReaperBuyTarget(slot), () => mgr.GetPurchaseCount(slot) > before || !HomeUI.ReaperOpen);
        if (mgr.GetPurchaseCount(slot) > before) StoryUI.Notice("武器の装備枠 +1");
        yield return new WaitForSecondsRealtime(0.6f);

        if (HomeUI.ReaperOpen)
            yield return HomeTutorial.GuideOn("閉じる", () => HomeUI.ReaperCloseButton, () => !HomeUI.ReaperOpen);
    }

    // ━━━ 強化（枠のレベルアップ。中身は開発者が別に見直す。2026-11-15 は形だけ：カード → 知らせ、手順は指＋「タップ」）━━━
    IEnumerator StrengthenGuide()
    {
        SlotLevels.Kind k = SlotLevels.Kind.Weapon;
        int from = SlotLevels.Get(k, 0);
        StoryUI.Notice("強化：開放");
        if (from >= 2) yield break;   // もう Lv2 以上なら、手順は飛ばす

        int cost = SlotLevels.Cost(from);
        if (GameManager.Instance != null && GameManager.Instance.gold < cost)
        {
            int give = cost - GameManager.Instance.gold;
            GameManager.Instance.gold = cost;
            GameManager.Instance.onCurrencyChanged?.Invoke();
            StoryUI.Notice($"ゴールド +{give:N0}");
        }
        Save();

        RectTransform nav = NavButton("StrengthenButton");
        if (nav != null)
            yield return HomeTutorial.GuideOn(HintTap, () => nav, () => HomeSceneManager.Instance != null && HomeSceneManager.Instance.CurrentTab == HomeTab.Strengthen);
        yield return new WaitForSecondsRealtime(0.4f);

        UpgradePanelUI up = FindObjectOfType<UpgradePanelUI>();
        if (up == null) yield break;
        up.OnWeaponTabButton();
        yield return null;
        System.Func<bool> raised = () => SlotLevels.Get(k, 0) > from;
        // ① 下の帯の「枠のレベルアップ」を押す
        if (SlotLevelDialog.Current == null && up.LevelUpButton != null)
            yield return HomeTutorial.GuideOn(HintTap, () => up.LevelUpButton, () => SlotLevelDialog.Current != null || raised());
        yield return null;
        SlotLevelDialog dlg = SlotLevelDialog.Current;
        if (dlg == null) yield break;
        // ② 枠1を選ぶ（はじめから選ばれていれば飛ばす）
        if (dlg.SelectedSlot != 0)
            yield return HomeTutorial.GuideOn(HintTap, () => dlg != null ? dlg.SlotCard(0) : null, () => dlg == null || dlg.SelectedSlot == 0 || raised());
        // ③ レベルアップする
        if (!raised() && dlg != null && dlg.UpgradeButton != null)
            yield return HomeTutorial.GuideOn(HintTap, () => dlg != null && dlg.UpgradeButton != null ? (RectTransform)dlg.UpgradeButton.transform : null, raised);
        yield return new WaitForSecondsRealtime(1.0f);
    }

    // ━━━ 章の終わりの画面・エンディング（2026-11-03。文面は InfoTexts。今は枠だけ）━━━
    //   章をクリアしてホームに戻った時、まだ見せていない章の分を順に出す。12章ならエンディング（見ると人間視点が使えるようになる）
    IEnumerator ChapterEnd()
    {
        if (StorySettings.Instance.debugOverride) yield break;
        int cleared = StoryProgress.ClearedChapters;
        DropStaleChapterFlags(cleared);
        for (int c = 1; c <= cleared; c++)
        {
            string key = "chapterend_" + c;
            if (StoryProgress.HasFlag(key)) continue;
            StoryProgress.SetFlag(key);
            bool ending = c >= 12;
            if (ending) StoryProgress.SetFlag(StoryProgress.EndingFlag);
            Save();
            // この仕組みより前にクリアして強化の知らせを見た章は、今さら出さない（以前の保存データ）
            if (StoryProgress.HasFlag("chapterbonus_" + c) && !ending) continue;
            // 紙の後ろは InfoPanel 自身が暗くして止めるので、TutorialInputBlock（399。紙より手前）は使わない
            if (ending) InfoPanel.Open(InfoTexts.EndingTitle, InfoTexts.Ending + "\n\n" + InfoTexts.EndingNote);
            else InfoPanel.Open(InfoTexts.ChapterEndTitle(c), InfoTexts.ChapterEnd(c));
            while (InfoPanel.IsOpen) yield return null;
            yield return new WaitForSecondsRealtime(0.2f);
        }
    }

    // ★ 2026-11-09 まだクリアしていない章に「知らせた印」が付いていたら消す
    //   （大陸のステージの参照が切れていると、その章がクリア済みと数えられて印だけ付く不具合があった。
    //     消しておけば、本当にその章をクリアした時にカードが出る）
    static void DropStaleChapterFlags(int cleared)
    {
        bool changed = false;
        for (int c = cleared + 1; c <= 12; c++)
        {
            if (StoryProgress.HasFlag("chapterbonus_" + c)) { StoryProgress.ClearFlag("chapterbonus_" + c); changed = true; }
            if (c < 12 && StoryProgress.HasFlag("chapterend_" + c)) { StoryProgress.ClearFlag("chapterend_" + c); changed = true; }
        }
        if (changed) Save();
    }
}
