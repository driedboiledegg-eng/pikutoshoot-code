using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ホームの機能が開いた時の案内と、苦戦の助け（2026-10-29。開く決まりは FeatureUnlock）
//   ホームに戻った時（Chapter0.EnterIfNeeded から）に、まだ案内していない開いた機能を1つずつ案内する。
//     図鑑・ショップ・実績：説明のカード → 下のタブを指で示して開かせる
//     死神ショップ：説明のカード（初めて負けた時は、死神コインを20枚もらったこと）→ ボタン → 「武器の装備枠をふやす」を買わせる → 閉じる
//     強化：武器の枠1をゴールドで Lv1 → Lv2 にレベルアップさせる（足りないゴールドは渡す。2026-11-09。古いUIでは同じ武器を重ねる案内）
//     限界突破：2章から（1章のボスを倒す）。説明のカード → 強化のタブを開かせる
//   苦戦の助け：同じステージで続けて2回負けたら見直しのカード、3回負けたらゴールドを少し渡す（ステージごとに1回）
//   プレイヤーは魔王の側。敵（村長など）とは話さないので、案内はカードと指だけ
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class FeatureGuide : MonoBehaviour
{
    const int StruggleGold = 300;   // 3回続けて負けた時に渡すゴールド（章の番号を掛ける）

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

        yield return Struggle();
        yield return ChapterEnd();
        yield return ChapterBonus();

        // ★ 2026-11-01 初めて負けた時の死神ショップの案内（死神ショップが先に開いて案内済みだと、下の一覧では出なかった）
        if (FeatureUnlock.FirstDefeatDone && !StoryProgress.HasFlag(FirstDefeatGuideFlag) && FeatureUnlock.Announced(FeatureUnlock.Feature.DeathShop))
        {
            StoryProgress.SetFlag(FirstDefeatGuideFlag);
            Save();
            Block(true);
            yield return DeathShopGuide();
            Block(false);
            home.SwitchTab(HomeTab.Expedition);
            yield return new WaitForSecondsRealtime(0.3f);
        }

        FeatureUnlock.Feature[] order =
        {
            FeatureUnlock.Feature.Encyclopedia, FeatureUnlock.Feature.DeathShop, FeatureUnlock.Feature.Strengthen,
            FeatureUnlock.Feature.Shop, FeatureUnlock.Feature.Achievement, FeatureUnlock.Feature.LimitBreak,
        };
        foreach (FeatureUnlock.Feature f in order)
        {
            if (!FeatureUnlock.IsOpen(f) || FeatureUnlock.Announced(f)) continue;
            FeatureUnlock.MarkAnnounced(f);   // 先に印を付ける（途中で画面が変わっても、もう一度出て邪魔をしない）
            Save();
            home.RefreshLocks();
            Block(true);
            switch (f)
            {
                case FeatureUnlock.Feature.Encyclopedia:
                    yield return TabGuide(HomeTab.Encyclopedia, "EncyclopediaButton", "図鑑が使えるようになった",
                        "出会った敵と、奪った武器・スキルが図鑑に記録される。\n敵について分かったことのメモも読める。");
                    break;
                case FeatureUnlock.Feature.Shop:
                    yield return TabGuide(HomeTab.Shop, "ShopButton", "ショップが使えるようになった",
                        "倒した敵が持っていた物が並ぶ。武器はゴールド、スキルはスキルのかけら、アクセサリは死神コインで買える。\nステージをクリアすると、並ぶ物が入れ替わる。");
                    break;
                case FeatureUnlock.Feature.Achievement:
                    yield return TabGuide(HomeTab.Achievement, "AchievementButton", "実績が使えるようになった",
                        "これまでの戦いの記録。達成した実績の報酬を受け取れる。");
                    break;
                case FeatureUnlock.Feature.DeathShop:
                    yield return DeathShopGuide();
                    break;
                case FeatureUnlock.Feature.Strengthen:
                    yield return StrengthenGuide();
                    break;
                case FeatureUnlock.Feature.LimitBreak:
                    yield return TabGuide(HomeTab.Strengthen, "StrengthenButton", "限界突破が使えるようになった",
                        "同じ武器・スキル・アクセサリを重ねると限界突破。攻撃参照率などの率が上がり、刻印の枠が開く。\n強化の「限界突破」から。できる回数は死神ショップで増やせる。");
                    break;
            }
            Block(false);
            home.SwitchTab(HomeTab.Expedition);
            yield return new WaitForSecondsRealtime(0.3f);
        }
        home.RefreshLocks();
        Destroy(gameObject);
    }

    void OnDestroy() { if (blocking) TutorialInputBlock.End(); }

    void Block(bool on)
    {
        if (on && !blocking) TutorialInputBlock.Begin();
        if (!on && blocking) TutorialInputBlock.End();
        blocking = on;
    }

    static void Save() { if (SaveManager.Instance != null) SaveManager.Instance.Save(); }

    // ━━━ 図鑑・ショップ・実績：カード → 下のタブを押させる ━━━
    IEnumerator TabGuide(HomeTab tab, string button, string title, string body)
    {
        yield return HomeTutorial.Card(title, body, null);
        RectTransform nav = NavButton(button);
        if (nav == null) yield break;
        yield return HomeTutorial.GuideOn("開く", () => nav, () => HomeSceneManager.Instance != null && HomeSceneManager.Instance.CurrentTab == tab);
        yield return new WaitForSecondsRealtime(0.8f);   // 開いた画面を少し見せる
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

    // ━━━ 死神ショップ ━━━
    const string FirstDefeatGuideFlag = "seen_first_defeat_guide";

    IEnumerator DeathShopGuide()
    {
        bool defeat = FeatureUnlock.FirstDefeatDone;
        bool again = defeat && FeatureUnlock.Announced(FeatureUnlock.Feature.DeathShop) && !StoryProgress.HasFlag(FirstDefeatGuideFlag + "_fresh");
        if (defeat) { StoryProgress.SetFlag(FirstDefeatGuideFlag); StoryProgress.SetFlag(FirstDefeatGuideFlag + "_fresh"); }
        string body = defeat
            ? $"魔王が倒れると、死神が現れる。\n死神コインを{FeatureUnlock.FirstDefeatCoins}枚受け取った。死神ショップで、魔王そのものを強くできる。"
            : "死神コインがたまってきた。\n死神ショップで、魔王そのものを強くできる（装備の枠・HP・攻撃力・強化の上限など）。";
        yield return HomeTutorial.Card(again ? "死神コインを受け取った" : "死神ショップが使えるようになった", body, UIArt.Get("Icons/icon_deathcoin"));

        // ★ 2026-11-04 新しいホームUI：売買タブ → 下の一段の「死神ショップ」 → シート
        if (FeatureUnlock.IsOpen(FeatureUnlock.Feature.Shop) && HomeSceneManager.Instance != null && HomeSceneManager.Instance.CurrentTab != HomeTab.Shop)
        {
            RectTransform shopNav = NavButton("ShopButton");
            if (shopNav != null)
                yield return HomeTutorial.GuideOn("開く", () => shopNav, () => HomeSceneManager.Instance.CurrentTab == HomeTab.Shop);
            yield return new WaitForSecondsRealtime(0.3f);
        }
        Button open = HomeUI.DeathShopButton;
        if (open == null) yield break;
        yield return HomeTutorial.GuideOn("開く", () => HomeUI.DeathShopButton != null ? (RectTransform)HomeUI.DeathShopButton.transform : null, () => HomeUI.ReaperOpen);
        yield return new WaitForSecondsRealtime(0.5f);

        // 「武器の装備枠をふやす」を買う（買えるだけのコインがあれば）
        DeathShopManager mgr = DeathShopManager.Instance;
        DeathShopItemData slot = mgr != null ? mgr.shopItems.Find(i => i != null && i.name == "WeaponEquipSlot_Up") : null;
        int coins = GameManager.Instance != null ? GameManager.Instance.deathCoins : 0;
        if (slot != null && mgr.GetPurchaseCount(slot) == 0 && coins >= mgr.GetCurrentPrice(slot))
        {
            int before = mgr.GetPurchaseCount(slot);
            yield return HomeTutorial.GuideOn("買う", () => HomeUI.ReaperBuyTarget(slot), () => mgr.GetPurchaseCount(slot) > before || !HomeUI.ReaperOpen);
            if (mgr.GetPurchaseCount(slot) > before)
                yield return HomeTutorial.Card("武器の装備枠がふえた", "次の戦いから、武器を1つ多く持っていける。\n装備の画面で、もう1つ武器を付けよう。", null);
        }

        if (HomeUI.ReaperOpen)
            yield return HomeTutorial.GuideOn("閉じる", () => HomeUI.ReaperCloseButton, () => !HomeUI.ReaperOpen);
    }

    static Button DeathShopButton()
    {
        foreach (Button b in Resources.FindObjectsOfTypeAll<Button>())
            if (b != null && b.name == "DeathShopButton" && b.gameObject.scene.IsValid() && b.gameObject.activeInHierarchy) return b;
        return null;
    }

    // 死神ショップの札のうち、その品の「買う」ボタン（品の名前の文字がある札の中のボタン）
    static RectTransform BuyButtonOf(DeathShopPanelUI panel, DeathShopItemData item)
    {
        foreach (TMPro.TextMeshProUGUI t in panel.deathShopPanel.GetComponentsInChildren<TMPro.TextMeshProUGUI>())
        {
            if (t.text != item.itemName) continue;
            Transform card = t.transform.parent;
            if (card == null) continue;
            Button b = card.GetComponentInChildren<Button>();
            if (b != null) return (RectTransform)b.transform;
        }
        return null;
    }

    // ━━━ 強化（枠のレベルアップ。2026-11-09）━━━
    IEnumerator StrengthenGuide()
    {
        if (!HomeUI.IsNew) { yield return StrengthenGuideOld(); yield break; }

        SlotLevels.Kind k = SlotLevels.Kind.Weapon;
        int from = SlotLevels.Get(k, 0);
        int cost = SlotLevels.Cost(from);
        if (GameManager.Instance != null && GameManager.Instance.gold < cost)
        {
            GameManager.Instance.gold = cost;
            GameManager.Instance.onCurrencyChanged?.Invoke();
        }
        Save();
        yield return HomeTutorial.Card("強化が使えるようになった",
            "ゴールドで、装備の枠をレベルアップできる。\n枠に入れた武器が、枠のレベル分だけ強くなる。武器を入れ替えても、枠の力はそのまま。\n武器の枠1をレベルアップしよう。", null);

        RectTransform nav = NavButton("StrengthenButton");
        if (nav != null)
            yield return HomeTutorial.GuideOn("開く", () => nav, () => HomeSceneManager.Instance != null && HomeSceneManager.Instance.CurrentTab == HomeTab.Strengthen);
        yield return new WaitForSecondsRealtime(0.4f);

        ForgeView up = HomeUI.Forge;
        if (up == null) yield break;
        up.OpenLevelUp();
        yield return null;
        System.Func<bool> raised = () => SlotLevels.Get(k, 0) > from;
        // ① 枠1を選ぶ（はじめから選ばれていれば飛ばす）
        if (up.SelectedSlot != 0)
            yield return HomeTutorial.GuideOn("枠1", () => up.SlotCard(0), () => up.SelectedSlot == 0 || raised());
        // ② レベルアップする
        if (!raised() && up.UpgradeButton != null)
            yield return HomeTutorial.GuideOn("レベルアップ", () => (RectTransform)up.UpgradeButton.transform, raised);
        yield return new WaitForSecondsRealtime(1.0f);

        if (raised())
            yield return HomeTutorial.Card($"武器の枠1が Lv{SlotLevels.Get(k, 0)} になった",
                "ゴールドがたまったら、ここで枠を育てる。上限は章をクリアするごとに上がる。\n同じ武器を重ねる「限界突破」は、2章から使えるようになる。", null);
    }

    // ━━━ 強化（古いUI：同じ武器を重ねる）━━━
    IEnumerator StrengthenGuideOld()
    {
        InventoryManager inv = InventoryManager.Instance;
        InventoryItem target = PickTarget(inv);
        if (target == null)
        {
            yield return HomeTutorial.Card("強化が使えるようになった", "同じ武器・スキル・アクセサリを重ねると強くなる（限界突破）。\n下の「強化」から使える。", null);
            yield break;
        }
        WeaponData data = target.weaponData;
        int from = target.level;
        int need = Synthesis.CopiesFor(from) * Synthesis.WeaponSkillCopyScale;

        // 足りない同じ武器と、ゴールドを渡す（このチュートリアルの時だけ）
        int spare = inv.WeaponInventory.FindAll(o => o != target && o.weaponData == data && !o.isEquipped && !o.isLocked && !o.isFavorite).Count;
        int give = Mathf.Max(0, need - spare);
        for (int i = 0; i < give; i++) inv.AddWeapon(data, 1);
        WeaponLevelData next = data.GetLevelData(from + 1);
        int cost = next != null ? next.upgradeCost : 0;
        if (GameManager.Instance != null && GameManager.Instance.gold < cost)
        {
            GameManager.Instance.gold = cost;
            GameManager.Instance.onCurrencyChanged?.Invoke();
        }
        Save();

        string got = give > 0 ? $"\n強化の材料に、{data.weaponName}が{give}つ手に入った。" : "";
        yield return HomeTutorial.Card("強化が使えるようになった",
            $"同じ武器を重ねると、武器のレベルが上がる。{got}\n装備している{data.weaponName}を強化しよう。", data.iconSprite != null ? data.iconSprite : data.weaponSprite);

        RectTransform nav = NavButton("StrengthenButton");
        if (nav != null)
            yield return HomeTutorial.GuideOn("開く", () => nav, () => HomeSceneManager.Instance != null && HomeSceneManager.Instance.CurrentTab == HomeTab.Strengthen);
        yield return new WaitForSecondsRealtime(0.4f);

        if (HomeUI.IsNew)
        {
            ForgeView up = HomeUI.Forge;   // ★ 2026-11-04 新しい強化の画面
            if (up == null) yield break;
            up.OpenWeaponTab();
            yield return null;

            // ① 強化する武器を選ぶ
            yield return HomeTutorial.GuideOn("選ぶ", () => up.FindListCard(target), () => ReferenceEquals(up.Target, target) || target.level > from);
            // ② 材料を選ぶ（要る数まで）
            System.Func<int> picked = () => inv.WeaponInventory.FindAll(o => up.IsMaterial(o)).Count;
            while (picked() < need && target.level == from && ReferenceEquals(up.Target, target))
            {
                int now = picked();
                yield return HomeTutorial.GuideOn("材料", () => MaterialCard(up, inv, target), () => picked() > now || target.level > from || !ReferenceEquals(up.Target, target));
            }
            // ③ 強化する（限界突破）
            if (target.level == from && up.UpgradeButton != null)
                yield return HomeTutorial.GuideOn("強化", () => (RectTransform)up.UpgradeButton.transform, () => target.level > from);
        }
        else
        {
            UpgradePanelUI up = FindObjectOfType<UpgradePanelUI>();
            if (up == null || up.Bench == null) yield break;
            up.OnWeaponTabButton();
            yield return null;

            // ① 強化する武器を選ぶ
            yield return HomeTutorial.GuideOn("選ぶ", () => up.FindListCard(target), () => ReferenceEquals(up.Bench.Target, target) || target.level > from);
            // ② 材料を選ぶ（要る数まで）
            System.Func<int> picked = () => inv.WeaponInventory.FindAll(o => up.Bench.IsMaterial(o)).Count;
            while (picked() < need && target.level == from && ReferenceEquals(up.Bench.Target, target))
            {
                int now = picked();
                yield return HomeTutorial.GuideOn("材料", () => MaterialCardOld(up, inv, target), () => picked() > now || target.level > from || !ReferenceEquals(up.Bench.Target, target));
            }
            // ③ 強化する
            if (target.level == from && up.Bench.UpgradeButton != null)
                yield return HomeTutorial.GuideOn("強化", () => (RectTransform)up.Bench.UpgradeButton.transform, () => target.level > from);
        }
        yield return new WaitForSecondsRealtime(1.2f);   // 光る演出を見せる

        if (target.level > from)
            yield return HomeTutorial.Card($"{data.weaponName}が Lv{target.level} になった",
                "同じ物が集まったら、ここで強化できる。\n上げられる物は「まとめて強化」で一度に上げられる。\n上げられるレベルの上限は、死神ショップで上げられる。", data.iconSprite != null ? data.iconSprite : data.weaponSprite);
    }

    // いちばん前に装備している攻撃の武器（上限まで上げていない物）。無ければ持っている武器の先頭
    static InventoryItem PickTarget(InventoryManager inv)
    {
        int cap = Mathf.Min(LevelCaps.Weapon, 5);
        InventoryItem best = inv.WeaponInventory.Find(i => i.isEquipped && i.weaponData != null && i.weaponData.weaponType == WeaponType.Attack && i.level < cap);
        if (best == null) best = inv.WeaponInventory.Find(i => i.isEquipped && i.weaponData != null && i.level < cap);
        if (best == null) best = inv.WeaponInventory.Find(i => i.weaponData != null && i.level < cap);
        return best;
    }

    static RectTransform MaterialCardOld(UpgradePanelUI up, InventoryManager inv, InventoryItem target)
    {
        foreach (InventoryItem o in inv.WeaponInventory)
            if (o != target && o.weaponData == target.weaponData && up.Bench.IsCandidate(o) && !up.Bench.IsMaterial(o))
            {
                RectTransform r = up.FindListCard(o);
                if (r != null && r.gameObject.activeInHierarchy) return r;
            }
        return null;
    }

    static RectTransform MaterialCard(ForgeView up, InventoryManager inv, InventoryItem target)
    {
        foreach (InventoryItem o in inv.WeaponInventory)
            if (o != target && o.weaponData == target.weaponData && up.IsCandidate(o) && !up.IsMaterial(o))
            {
                RectTransform r = up.FindListCard(o);
                if (r != null && r.gameObject.activeInHierarchy) return r;
            }
        return null;
    }

    static bool AnyFlag(string prefix)
    {
        foreach (string f in StoryProgress.GetFlags())
            if (f.StartsWith(prefix)) return true;
        return false;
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

    // ━━━ 章をクリアするごとの強化の知らせ（2026-10-31。強化そのものは ChapterClearBonus が計算する）━━━
    //   まだ知らせていない章の分をまとめて1枚のカードで知らせる（以前の保存データなら、クリア済みの章の分を1回で）
    IEnumerator ChapterBonus()
    {
        if (StorySettings.Instance.debugOverride) yield break;   // 確認用に章を変えている時は、印を付けない
        int cleared = StoryProgress.ClearedChapters;
        DropStaleChapterFlags(cleared);
        int fresh = 0, last = 0;
        for (int c = 1; c <= cleared; c++)
        {
            string key = "chapterbonus_" + c;
            if (StoryProgress.HasFlag(key)) continue;
            StoryProgress.SetFlag(key);
            fresh++; last = c;
        }
        if (fresh == 0) yield break;
        Save();

        string title = fresh == 1 ? $"{last}章をクリア：強くなった" : "強くなった";
        string head = fresh == 1 ? "章をクリアして、強くなった。" : $"これまでにクリアした{fresh}つの章の分、強くなった。";
        Block(true);
        yield return HomeTutorial.Card(title, head + "\n" + ChapterClearBonus.Describe(fresh) +
            "\n（死神ショップの強化とは別に、章をクリアするたびに上がる）", null);
        Block(false);
    }

    // ━━━ 苦戦の助け ━━━
    IEnumerator Struggle()
    {
        if (!StageStats.LastWasDefeat) yield break;
        StageStats.Entry e = StageStats.Get(StageStats.LastStage);
        if (e == null || e.defeatsInRow < 2) yield break;

        // ★ 2026-10-31 差し入れ・アドバイスは、ゲーム全体でそれぞれ1回だけ（以前はステージごとに1回）
        //   以前の保存データの「ステージごとの印」が1つでもあれば、もう見たことにする
        string key2 = "struggle2_" + e.stage, key3 = "struggle3_" + e.stage;
        bool seen2 = AnyFlag("struggle2_"), seen3 = AnyFlag("struggle3_");
        if (e.defeatsInRow >= 3 && !seen3)
        {
            StoryProgress.SetFlag(key3);
            StoryProgress.SetFlag(key2);
            int chapter = Mathf.Max(1, StoryProgress.ReachedChapter);
            int gold = StruggleGold * chapter;
            if (GameManager.Instance != null) { GameManager.Instance.gold += gold; GameManager.Instance.onCurrencyChanged?.Invoke(); }
            Save();
            Block(true);
            yield return HomeTutorial.Card("死神からの差し入れ",
                $"「{e.stage}」で続けて負けている魔王を見かねて、死神が{gold:N0}ゴールドを置いていった。\nショップで武器を買うか、強化に使おう。", UIArt.Get("Icons/icon_gold"));
            Block(false);
        }
        else if (!seen2 && !seen3)
        {
            StoryProgress.SetFlag(key2);
            FeatureUnlock.Open(FeatureUnlock.Feature.Strengthen);   // 2回負けたら、強化は必ず開く
            Save();
            Block(true);
            yield return HomeTutorial.Card("なかなか勝てない時は",
                "・装備を見直す（敵の攻撃に合った守りの武器・属性の武器）\n・強化で武器のレベルを上げる\n・死神ショップで魔王を強くする", null);
            Block(false);
        }
    }
}
