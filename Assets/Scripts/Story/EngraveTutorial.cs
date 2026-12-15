using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章：刻印の説明（2026-11-01。Engravings）
//   2章の2ステージ目をクリアしてホームに戻った時、一度だけ。強化が開いていること
//   ①知らせ「カケラ +N」（2026-11-15 説明のカードはやめた）
//   ②装備している武器を1本選び、そのサブの枠（無ければメイン）に付けられる刻印を 1 つ選べるようにして、要る数のカケラを渡す
//     （今のメインと共鳴する物があればそれ）。★ 2026-11-01 枠が1つも開いていない武器しか無ければ、
//     その武器を Lv2 まで上げる分の枠を開けて渡す（案内のための特別。メインが開く）
//   ここから刻印の付け替えが使えるようになる（Engravings.SwapUnlocked）
//   ③ 2026-12-07：知らせ「刻印：開放」と強化のボタンの光だけ。刻印の画面を初めて開いた時に、空いている枠を 1 回だけ指す（止めない）
//     （前は「強化」→ 武器 → 「刻印」→ 枠 → 「つける」を押させていた）
//   ④付けた後に知らせ「刻印：組み合わせで共鳴」
//   ほかの案内（FeatureGuide など）が終わるのを待ってから出す
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class EngraveTutorial : MonoBehaviour
{
    const string Id = Engravings.TutorialId;
    const int StageIndex = 1;   // 2章の何番目（0から）をクリアしたら

    public static void StartIfNeeded()
    {
        if (TutorialProgress.IsCompleted(Id) || InventoryManager.Instance == null) return;
        if (!FeatureUnlock.IsOpen(FeatureUnlock.Feature.Strengthen)) return;
        if (!StageCleared()) return;
        if (FindObjectOfType<EngraveTutorial>() != null) return;
        new GameObject("EngraveTutorial").AddComponent<EngraveTutorial>();
    }

    static bool StageCleared()
    {
        foreach (ContinentData c in Resources.LoadAll<ContinentData>("StageData"))
            if (c != null && c.continentNumber == 2 && c.stages != null)
                return StageIndex < c.stages.Count && StageProgress.IsCleared(c.stages[StageIndex]);
        return false;
    }

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(0.6f);
        while (StageSelectManager.EffectsPlaying || FindObjectOfType<HomeIntro>() != null
               || FindObjectOfType<Chapter2HomeTutorial>() != null || FindObjectOfType<HomeTutorial>() != null
               || FindObjectOfType<FeatureGuide>() != null)
            yield return null;

        HomeSceneManager home = HomeSceneManager.Instance;
        InventoryManager inv = InventoryManager.Instance;
        if (home == null || inv == null) { Destroy(gameObject); yield break; }

        // 相手の武器と枠、渡す刻印
        InventoryItem target = PickTarget(inv);
        if (target == null) { TutorialProgress.MarkCompleted(Id); Save(); Destroy(gameObject); yield break; }
        Engravings.EnsureRolled(target);
        if (Engravings.OpenSlots(target) == 0)
        {
            // 枠が開いていない（C・R の Lv1）：案内のため、メインの枠が開くレベルまで上げる
            target.level = Mathf.Max(target.level, Engravings.OpenLevel(target.weaponData.rarity, 0));
            Engravings.FillOpenSlots(target);
            if (target.isEquipped) inv.ApplyEquipmentToSlots();
        }
        // ★ 2026-11-12 枠の並び：メイン・便利・サブ。開いているサブがあればサブ、無ければメイン、それも無ければ便利で案内する
        int slot = Engravings.IsOpen(target, Engravings.SubFirst) ? Engravings.SubFirst : Engravings.IsOpen(target, Engravings.MainSlot) ? Engravings.MainSlot : Engravings.UtilSlot;
        UniqueEffectType type = PickType(target, slot);
        if (type == UniqueEffectType.None) { Destroy(gameObject); yield break; }
        // ★ 2026-11-15 カケラは共通の素材。案内の刻印は「手に入れた事がある」に入れて、その枠に要る数まで渡す
        Engravings.Learn(type);
        int give = Mathf.Max(0, Engravings.CostFor(slot) - Engravings.Shards);
        if (give > 0) Engravings.AddShards(give);

        // ★ 2026-12-07 押させる 5 段（強化 → 武器 → 刻印 → 枠 → つける）はやめた（docs/TUTORIAL_REVIEW.md §5）。
        //   知らせ「刻印：開放」と強化のボタンの光だけ出し、刻印の画面を初めて開いた時に、空いている枠を 1 回だけ指す（止めない）
        Save();
        StoryUI.Ensure();
        if (give > 0) StoryUI.Notice($"カケラ +{give}");
        StoryUI.Notice("刻印：開放", 0.6f);
        RectTransform nav = HomeUI.NavButton("StrengthenButton");
        UIHighlight glow = nav != null ? UIHighlight.On(nav) : null;
        float glowLeft = 2.6f;

        // 刻印の画面（強化の作業台の「刻印」→ 詳細の紙）を初めて開くまで待つ。ホームを離れたら、次にホームへ来た時にもう一度待つ
        UpgradePanelUI old = null;
        while (true)
        {
            if (glow != null && (glowLeft -= Time.unscaledDeltaTime) <= 0f) { glow.Off(); glow = null; }
            // ★ 2026-12-15 詳細の紙は装備の画面（ItemDetailOverlay）からも借りて出す。その時は強化の画面が隠れているので、隠れていても探す
            //   （前は見つからず、ずっと待ったままで案内が出なかった）
            if (old == null) old = FindObjectOfType<UpgradePanelUI>(true);
            if (old != null && old.detailPanelUI != null && old.detailPanelUI.gameObject.activeInHierarchy) break;
            yield return null;
        }
        if (glow != null) glow.Off();
        TutorialProgress.MarkCompleted(Id);
        Save();
        yield return new WaitForSecondsRealtime(0.4f);

        InventoryItem shown = old.detailPanelUI.Shown != null ? old.detailPanelUI.Shown : old.Bench != null ? old.Bench.Target as InventoryItem : null;
        int open = shown != null ? EmptyOpenSlot(shown) : -1;
        if (open < 0) { Finish(); yield break; }
        System.Func<bool> engraveOpen = () => old != null && old.detailPanelUI != null && old.detailPanelUI.gameObject.activeInHierarchy;
        yield return HomeTutorial.PointOn("刻印を付ける", () => engraveOpen() ? old.detailPanelUI.EngraveSlot(open) : null,
            () => EngravePicker.Current != null || !engraveOpen(), 8f);
        // 付けたら：組み合わせの知らせ
        while (EngravePicker.Current != null) yield return null;
        if (shown.engravings != null && open < shown.engravings.Length && shown.engravings[open] != null &&
            shown.engravings[open].effectType != UniqueEffectType.None)
            StoryUI.Notice("刻印：組み合わせで共鳴");
        Finish();
    }

    // 開いていて、まだ何も付いていない枠（サブ → メイン → 便利）。無ければ -1
    static int EmptyOpenSlot(InventoryItem w)
    {
        int[] order = { Engravings.SubFirst, Engravings.SubFirst + 1, Engravings.SubFirst + 2, Engravings.MainSlot, Engravings.UtilSlot };
        foreach (int i in order)
        {
            if (!Engravings.IsOpen(w, i)) continue;
            bool empty = w.engravings == null || i >= w.engravings.Length || w.engravings[i] == null || w.engravings[i].effectType == UniqueEffectType.None;
            if (empty) return i;
        }
        return -1;
    }

    void Finish()
    {
        Save();
        Destroy(gameObject);
    }

    static void Save() { if (SaveManager.Instance != null) SaveManager.Instance.Save(); }

    static RectTransform RowButtonRect(UnityEngine.UI.Button b) => b != null ? (RectTransform)b.transform : null;

    // 装備している攻撃の武器で、枠が2つ以上開いている物。無ければ装備している武器、持っている武器の順
    static InventoryItem PickTarget(InventoryManager inv)
    {
        InventoryItem best = null;
        foreach (InventoryItem i in inv.WeaponInventory)
        {
            if (i == null || i.weaponData == null) continue;
            if (!i.isEquipped) continue;
            Engravings.EnsureRolled(i);
            if (best == null || Score(i) > Score(best)) best = i;
        }
        if (best == null) best = inv.WeaponInventory.Find(i => i != null && i.weaponData != null);
        return best;
    }

    static int Score(InventoryItem i) =>
        (Engravings.OpenSlots(i) >= 2 ? 10 : 0) + (Engravings.OpenSlots(i) >= 1 ? 5 : 0) + (i.weaponData.weaponType == WeaponType.Attack ? 1 : 0);

    // その枠に付けられて、まだ付いていない物。サブの枠なら今のメインと共鳴する物を先に
    static UniqueEffectType PickType(InventoryItem item, int slot)
    {
        List<UniqueEffectType> pool = Engravings.PoolFor(item.weaponData, slot);
        pool.RemoveAll(t => Engravings.Has(item, t));
        if (pool.Count == 0) return UniqueEffectType.None;
        if (slot > 0 && item.engravings[0] != null)
            foreach (UniqueEffectType t in pool)
                if (Engravings.Find(item.engravings[0].effectType, t) != null) return t;
        return pool[0];
    }
}
