using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ホームの機能が開いた時の案内（2026-10-29。開く決まりは FeatureUnlock）
//   2026-11-15 作り直し：紫の説明カードをやめ、指＋操作ヒントの札＋無機質な知らせ（StoryUI.Notice）だけにした。
//   ホームに戻った時（Chapter0.EnterIfNeeded から）に、まだ案内していない開いた機能を1つずつ案内する。
//     ★ 2026-12-07 押させる案内はやめた。図鑑・ショップ・強化・実績・亡者の市・限界突破は、知らせ「〜：開放」とボタンの光だけ
//       （強化はできる時に装備のボタンに赤い点。世界は知らせ「新たな大陸へ」だけで、ステージ選択が次の章で開き「世界」が光る）
//     （以下は前の形）図鑑・ショップ：知らせ「〜：開放」→ 下のタブを指で示して開かせる
//     実績：知らせ「実績：開放」とタブの光だけ（押させない）
//     強化：知らせ「強化：開放」→ 武器の枠1を Lv1 → Lv2 にレベルアップさせる（足りないゴールドは渡して「ゴールド +N」。もう Lv2 なら飛ばす）
//     初めて負けた時（2026-11-17。亡者の市の案内はやめた）：いちばんレベルの低い武器の枠を 1 つ上げさせる
//       （足りないゴールドは渡す。強化がまだ開いていなければ、ここで開けて「強化：開放」も出す。枠が今の上限なら飛ばす）
//     亡者の市：1章12ステージの後。売買のタブを光らせて知らせ「亡者の市：開放」だけ（押させない）
//     限界突破：1章12ステージの後、同じ物を初めて2つ持った時。強化のタブを光らせて知らせ「限界突破：開放」
//   無くした物：2回続けて負けた時のカード、3回続けて負けた時のゴールド、章クリアのカード（結果の画面の知らせに。ResultManager）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class FeatureGuide : MonoBehaviour
{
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

        // ★ 2026-11-30 実績の取り忘れ（結果の画面の途中でアプリを閉じた時など）：ここで受け取らせる
        List<Achievements.Def> ready = Achievements.Ready();
        if (ready.Count > 0)
        {
            bool claimed = false;
            AchievementClaimCard.Show(ready, () => claimed = true);
            while (!claimed && AchievementClaimCard.IsOpen) yield return null;
        }

        yield return ChapterEnd();

        // 初めて負けた時：武器の枠のレベルアップ（いちばん低い枠を 1 つ上げる）
        if (FeatureUnlock.FirstDefeatDone && !StoryProgress.HasFlag(FirstDefeatGuideFlag))
        {
            StoryProgress.SetFlag(FirstDefeatGuideFlag);
            // 強化がまだ開いていない（1章3ステージより前に負けた）なら、ここで開ける。開放の知らせもここで出す
            FeatureUnlock.Open(FeatureUnlock.Feature.Strengthen);
            bool announce = !FeatureUnlock.Announced(FeatureUnlock.Feature.Strengthen);
            FeatureUnlock.MarkAnnounced(FeatureUnlock.Feature.Strengthen);
            Save();
            home.RefreshLocks();
            // ★ 2026-12-07 枠を上げさせる案内はやめた（装備のボタンの赤い点と、負けた画面の「装備」で足りる。docs/TUTORIAL_REVIEW.md）
            if (announce) yield return Glow("StrengthenButton", "強化：開放");
        }

        FeatureUnlock.Feature[] order =
        {
            FeatureUnlock.Feature.Encyclopedia, FeatureUnlock.Feature.Strengthen,
            FeatureUnlock.Feature.Shop, FeatureUnlock.Feature.Achievement, FeatureUnlock.Feature.DeathShop,
            FeatureUnlock.Feature.LimitBreak,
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
                // ★ 2026-12-07 図鑑・ショップ・強化も、知らせとボタンの光だけ（押させない）
                case FeatureUnlock.Feature.Encyclopedia:
                    yield return Glow("EncyclopediaButton", "図鑑：開放");
                    break;
                case FeatureUnlock.Feature.Shop:
                    yield return Glow("ShopButton", "ショップ：開放");
                    break;
                case FeatureUnlock.Feature.Achievement:
                    yield return Glow("EncyclopediaButton", "記録：開放");   // ★ 2026-11-26 実績は図鑑のしおり「記録」になった
                    break;
                case FeatureUnlock.Feature.DeathShop:
                    yield return Glow("ShopButton", "亡者の市：開放");
                    break;
                case FeatureUnlock.Feature.Strengthen:
                    yield return Glow("StrengthenButton", "強化：開放");
                    break;
                case FeatureUnlock.Feature.LimitBreak:
                    yield return Glow("StrengthenButton", "限界突破：開放");
                    break;
            }
            yield return new WaitForSecondsRealtime(0.3f);
        }
        home.RefreshLocks();

        // ★ 2026-12-07 世界の 4 段の案内はやめた。ステージ選択が次の章で開き（StageSelectManager.InitialContinentIndex）、
        //   「世界」のボタンが光る（WorldMapTutorial.HighlightButton）。ここは知らせだけ（一度）
        if (WorldMapTutorial.Pending && !StoryProgress.HasFlag(WorldNoticeFlag))
        {
            StoryProgress.SetFlag(WorldNoticeFlag);
            Save();
            StoryUI.Notice("新たな大陸へ");
        }
        Destroy(gameObject);
    }

    const string WorldNoticeFlag = "world_map_notice_seen";

    void OnDestroy() { if (blocking) TutorialInputBlock.End(); }

    void Block(bool on)
    {
        if (on && !blocking) TutorialInputBlock.Begin();
        if (!on && blocking) TutorialInputBlock.End();
        blocking = on;
    }

    static void Save() { if (SaveManager.Instance != null) SaveManager.Instance.Save(); }

    // ━━━ 実績・限界突破：知らせと、タブの光だけ（押させない。入力も止めない）━━━
    IEnumerator Glow(string button, string notice)
    {
        StoryUI.Notice(notice);
        RectTransform nav = HomeUI.NavButton(button);
        UIHighlight frame = nav != null ? UIHighlight.On(nav) : null;
        yield return new WaitForSecondsRealtime(2.6f);
        if (frame != null) frame.Off();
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

    // ━━━ 初めて負けた時 ━━━
    const string FirstDefeatGuideFlag = "seen_first_defeat_guide";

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
