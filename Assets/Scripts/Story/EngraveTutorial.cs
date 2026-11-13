using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章：刻印の説明（2026-11-01。Engravings）
//   2章の2ステージ目をクリアしてホームに戻った時、一度だけ。強化が開いていること
//   ①カード：刻印の仕組み（1本ずつ違う・メインとサブ・カケラで付け替え）
//   ②装備している武器を1本選び、そのサブの枠（無ければメイン）に付けられる刻印のカケラを5個渡す
//     （今のメインと共鳴する物があればそれ）。★ 2026-11-01 枠が1つも開いていない武器しか無ければ、
//     その武器を Lv2 まで上げる分の枠を開けて渡す（案内のための特別。メインが開く）
//   ここから刻印の付け替えが使えるようになる（Engravings.SwapUnlocked）
//   ③「強化」を開く → 武器を選ぶ → 「刻印」→ 枠を押す → カケラで「つける」
//   ④カード：共鳴の説明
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

    bool blocking;
    void Block(bool on)
    {
        if (on && !blocking) TutorialInputBlock.Begin();
        if (!on && blocking) TutorialInputBlock.End();
        blocking = on;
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
        int give = Mathf.Max(0, Engravings.FragmentsToSet - Engravings.FragmentCount(type));
        if (give > 0) Engravings.AddFragments(type, give);

        TutorialProgress.MarkCompleted(Id);   // 先に印を付ける（途中で画面が変わっても、もう一度出て邪魔をしない）
        Save();
        StoryUI.Ensure();
        Block(true);

        WeaponData data = target.weaponData;
        Sprite icon = data.iconSprite != null ? data.iconSprite : data.weaponSprite;
        string got = give > 0 ? $"\n「{Engravings.Name(type)}」のカケラが{give}個手に入った。" : "";
        yield return HomeTutorial.Card("刻印の付け替えが使えるようになった",
            "武器の刻印は、強化すると開く枠にランダムで付く。同じ武器でも1本ずつ違う。\n" +
            "メインの枠は100%、サブの枠は60%の効き目。\n" +
            "刻印の付いた武器を分解すると「カケラ」が手に入り、同じ物5個で好きな枠に付け替えられる。" + got, icon);

        // 強化を開く
        RectTransform nav = NavButton("StrengthenButton");
        if (nav != null)
            yield return HomeTutorial.GuideOn("開く", () => nav, () => HomeSceneManager.Instance != null && HomeSceneManager.Instance.CurrentTab == HomeTab.Strengthen);
        yield return new WaitForSecondsRealtime(0.4f);

        // ★ 2026-11-04 新しい強化の画面（刻印は作業台の「刻印」）か、古い画面（詳細の紙の刻印）か
        ForgeView forge = HomeUI.Forge;
        UpgradePanelUI old = HomeUI.IsNew ? null : FindObjectOfType<UpgradePanelUI>();
        if (forge == null && (old == null || old.Bench == null || old.detailPanelUI == null)) { Finish(); yield break; }
        if (forge != null) forge.OpenWeaponTab(); else old.OnWeaponTabButton();
        yield return null;

        System.Func<bool> isTarget = () => forge != null ? ReferenceEquals(forge.Target, target) : ReferenceEquals(old.Bench.Target, target);
        System.Func<bool> engraveOpen = () => forge != null ? forge.EngraveOpen : old.detailPanelUI.gameObject.activeInHierarchy;
        System.Func<RectTransform> engraveButton = () => forge != null
            ? (forge.EngraveButton != null ? (RectTransform)forge.EngraveButton.transform : null)
            : (old.Bench.EngraveButton != null ? (RectTransform)old.Bench.EngraveButton.transform : null);
        System.Func<RectTransform> listCard = () => forge != null ? forge.FindListCard(target) : old.FindListCard(target);
        System.Func<RectTransform> engraveSlot = () => forge != null ? forge.EngraveSlot(slot) : old.detailPanelUI.EngraveSlot(slot);

        // 武器を選ぶ → 刻印 → 枠 → つける
        yield return HomeTutorial.GuideOn("選ぶ", listCard, isTarget);
        yield return HomeTutorial.GuideOn("刻印", engraveButton, () => engraveOpen() || !isTarget());
        yield return new WaitForSecondsRealtime(0.5f);
        if (engraveOpen())
        {
            string slotText = slot == 0 ? "メインの枠" : "サブの枠";
            yield return HomeTutorial.GuideOn(slotText, engraveSlot,
                () => EngravePicker.Current != null || !engraveOpen());
            bool done = false;
            yield return HomeTutorial.GuideOn("つける",
                () => EngravePicker.Current != null ? RowButtonRect(EngravePicker.Current.RowButton(type)) : null,
                () =>
                {
                    done = target.engravings != null && target.engravings[slot] != null && target.engravings[slot].effectType == type;
                    return done || (EngravePicker.Current == null && !engraveOpen());
                });
            yield return new WaitForSecondsRealtime(0.6f);
            if (done)
            {
                Engravings.Resonance r = slot > 0 && target.engravings[0] != null ? Engravings.Find(target.engravings[0].effectType, type) : null;
                string reso = r != null
                    ? $"\nメイン「{Engravings.Name(r.main)}」とサブ「{Engravings.Name(r.sub)}」が共鳴している：「{r.name}」{r.desc}。"
                    : "\nメインとサブの決まった組み合わせは「共鳴」し、効き目が増す。枠を長押しすると、共鳴する相手が分かる。";
                yield return HomeTutorial.Card($"{data.weaponName}に「{Engravings.Name(type)}」を付けた",
                    "武器ごとの得意な刻印をメインに付けると1.5倍。" + reso + "\n同じ武器でも刻印で違う戦い方ができる。自分の組み合わせを探そう。", icon);
            }
        }
        Finish();
    }

    void Finish()
    {
        Block(false);
        Save();
        Destroy(gameObject);
    }

    static void Save() { if (SaveManager.Instance != null) SaveManager.Instance.Save(); }

    static RectTransform RowButtonRect(UnityEngine.UI.Button b) => b != null ? (RectTransform)b.transform : null;

    static RectTransform NavButton(string name)
    {
        foreach (Canvas c in FindObjectsOfType<Canvas>())
        {
            Transform t = c.transform.Find("BottomNav/" + name);
            if (t != null) return (RectTransform)t;
        }
        return null;
    }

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
