using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ホームを使う案内（2026-12-26。docs/CHAPTER0_REWORK.md §3-13）
//   ・次に押す所が光るだけ。4 秒押さない人にだけ、下から指。文字・暗幕・鍵は無い（いつでも出発できる）
//   ・光も指も、その部品が見えている時だけ（UISeen）
//   ・1 回の帰りに 1 つだけ。順番：出発（初めて）→ 装備の付け替え → 枠のレベルアップ → 新しく現れたボタン
//   ・自分でできた人には出さない。やらずに抜けたら次の帰りにもう一度（Visits 回まで）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HomeGuide : MonoBehaviour
{
    public const string DepartFlag = "home_intro_seen", EquipFlag = "home_guide_equip", SlotFlag = "home_guide_slot";
    const string LitFlag = "home_lit_";   // ＋ボタンの名前：現れたが、まだ押していない
    const float FingerAfter = 4f;
    const int Visits = 3;

    enum Step { Depart, Equip, Slot, Button }

    public static HomeGuide Current { get; private set; }

    Step step;
    bool chosen, opened, pressed;
    object item;           // 付け替え：すすめる物
    Button newButton;      // 新しく現れたボタン
    HomeMenuView home;
    RectTransform at;
    UIHighlight glow;
    TutorialPointer finger;
    float seen, total, wait = 0.5f;

    public static void StartIfNeeded()
    {
        if (!StoryProgress.TutorialDone && !StorySettings.Instance.debugPlayHomeIntro) return;
        if (Current == null) new GameObject("HomeGuide").AddComponent<HomeGuide>();
    }

    // 装備の画面を開く時に選んでおく物（案内の間だけ）
    public static object Wanted => Current != null && Current.chosen && Current.step == Step.Equip ? Current.item : null;
    public static bool WantsSlot => Current != null && Current.chosen && Current.step == Step.Slot;

    // 結果の画面の「次へ」で、1 回だけホームに寄るか：付け替えの案内がまだ 1 度も出ておらず、すすめる物がある
    public static bool ShouldStopAtHome =>
        StoryProgress.TutorialDone && !StoryProgress.HasFlag(EquipFlag) && !StoryProgress.HasFlag(EquipFlag + "_1") && Candidate() != null;

    // 自分の手で付けた（BuildScreen）。もう教えなくてよい
    public static void NoteEquipped() { if (StoryProgress.TutorialDone) Mark(EquipFlag); }
    // ボタンが初めて現れた（HomeMenuView）／押した
    public static void NoteAppeared(Button b) => Mark(LitFlag + b.name);
    public static void NotePressed(Button b)
    {
        if (Current != null && Current.newButton == b) Current.pressed = true;
        if (StoryProgress.HasFlag(LitFlag + b.name)) StoryProgress.ClearFlag(LitFlag + b.name);
    }

    static void Mark(string flag) { if (!StoryProgress.HasFlag(flag)) StoryProgress.SetFlag(flag); }

    void Awake() => Current = this;
    void OnDestroy()
    {
        if (Current == this) Current = null;
        Clear();
    }

    void Update()
    {
        if (!chosen)
        {
            wait -= Time.unscaledDeltaTime;
            if (wait > 0f || StageSelectManager.EffectsPlaying) return;
            if (home == null) home = FindObjectOfType<HomeMenuView>();
            if (home == null) return;
            // 持ち帰りの演出が済んでから（結果の画面から装備へ直行した時は、すぐ）
            if (!HomeUI.EquipOpen && (HomeHaul.Pending || HomeHaulShow.Playing || !UISeen.Visible(Rt(home.MapButton)))) return;
            if (!Choose()) { Destroy(gameObject); return; }
            chosen = true;
        }
        if (Finished()) { End(); return; }

        RectTransform next = Target();
        if (next != at)
        {
            Clear();
            at = next;
            if (at != null) glow = UIHighlight.On(at, IsRound(at));
        }
        if (at == null || !UISeen.Visible(at)) { if (finger != null) { finger.Off(); finger = null; } seen = 0f; return; }
        seen += Time.unscaledDeltaTime;
        total += Time.unscaledDeltaTime;
        if (finger == null && seen >= FingerAfter && step != Step.Button) finger = TutorialPointer.Below(at, IsRound(at));
    }

    // ─── どれを光らせるか（1 回の帰りに 1 つ）───
    bool Choose()
    {
        if (!StoryProgress.HasFlag(DepartFlag) || StorySettings.Instance.debugPlayHomeIntro) { step = Step.Depart; return true; }
        // 前から遊んでいるセーブ（1 章 4 面より先）には、今さら教えない
        if (!StoryProgress.HasFlag(EquipFlag) && ClearedInChapter1() >= 4 && !StoryProgress.HasFlag(EquipFlag + "_1")) Mark(EquipFlag);
        if (!StoryProgress.HasFlag(EquipFlag))
        {
            item = Candidate();
            if (item != null) { step = Step.Equip; CountVisit(EquipFlag); return true; }
        }
        if (!StoryProgress.HasFlag(SlotFlag))
        {
            if (SlotRaised()) Mark(SlotFlag);
            else if (SlotLevels.AnyCanLevelUp(SlotLevels.Kind.Weapon)) { step = Step.Slot; CountVisit(SlotFlag); return true; }
        }
        foreach (Button b in new[] { home.OpenMapButton, home.CodexButton, home.ShopButton })
            if (b.gameObject.activeSelf && StoryProgress.HasFlag(LitFlag + b.name))
            {
                step = Step.Button; newButton = b;
                if (CountVisit(LitFlag + b.name + "_n", false)) StoryProgress.ClearFlag(LitFlag + b.name);   // これが最後
                return true;
            }
        return false;
    }

    // 何回目の帰りか。最後の回なら（済んだことにして）true
    static bool CountVisit(string key, bool finish = true)
    {
        for (int i = 1; i < Visits; i++)
            if (!StoryProgress.HasFlag(key + "_" + i)) { StoryProgress.SetFlag(key + "_" + i); Save(); return false; }
        if (finish) Mark(key);
        Save();
        return true;
    }

    static int ClearedInChapter1()
    {
        ContinentData c = HomeMenuView.Chapter1;
        return c == null ? 0 : c.stages.FindAll(s => s != null && StageProgress.IsCleared(s)).Count;
    }

    static bool SlotRaised()
    {
        foreach (SlotLevels.Kind k in System.Enum.GetValues(typeof(SlotLevels.Kind))) if (SlotLevels.Get(k) > 1) return true;
        return false;
    }

    // 付けていない、0 章より後の物。武器 → スキル → アクセサリ、レア度の高い順・新しい順。同じ物をもう付けていれば数えない
    static object Candidate()
    {
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null) return null;
        HashSet<Object> old = new HashSet<Object>(Resources.LoadAll<WeaponData>("WeaponData/Chapter0"));
        foreach (InventoryItem w in inv.WeaponInventory) if (w != null && w.isEquipped) old.Add(w.weaponData);
        InventoryItem best = null;
        foreach (InventoryItem w in inv.WeaponInventory)
            if (w != null && w.weaponData != null && !old.Contains(w.weaponData)
                && (best == null || HomeKinds.RarityOf(w) >= HomeKinds.RarityOf(best))) best = w;
        if (best != null) return best;
        foreach (SkillInventoryItem s in inv.SkillInventory) if (s != null && s.isEquipped) old.Add(s.skillData);
        int room = GameManager.SkillCostLimit - inv.GetTotalEquippedSkillCost();
        SkillInventoryItem skill = null;
        foreach (SkillInventoryItem s in inv.SkillInventory)
            if (s != null && s.skillData != null && !old.Contains(s.skillData) && SkillEngravings.CostOf(s) <= room) skill = s;
        if (skill != null) return skill;
        if (GameManager.Instance == null || GameManager.Instance.maxAccessorySlots <= 0) return null;
        foreach (AccessoryInventoryItem a in inv.AccessoryInventory) if (a != null && a.isEquipped) return null;
        return inv.AccessoryInventory.FindLast(a => a != null && a.accessoryData != null);
    }

    // ─── 次に押す所 ───
    RectTransform Target()
    {
        if (step == Step.Depart) return Rt(home.MapButton);
        if (step == Step.Button) return Rt(newButton);
        BuildScreen b = BuildScreen.Current;
        if (b == null) return Rt(home.EquipButton);
        if (step == Step.Slot)
            return SlotLevelDialog.Current != null ? Rt(SlotLevelDialog.Current.UpgradeButton) : b.SlotButton;
        RectTransform action = b.CompareActionFor(item);
        return action != null ? action : b.FindRow(o => ReferenceEquals(o, item));
    }

    bool Finished()
    {
        if (step == Step.Depart)
        {
            if (!HomeUI.StageSheetOpen && !HomeUI.StagesOpen) return false;
            Mark(DepartFlag); Save();
            return true;
        }
        if (step == Step.Button) return pressed || Left();
        if (step == Step.Equip && HomeKinds.EquippedOf(item)) { Mark(EquipFlag); Save(); return true; }
        if (step == Step.Slot && SlotRaised()) { Mark(SlotFlag); Save(); return true; }
        // 開いて、やらずに閉じた：今回はここまで
        if (HomeUI.EquipOpen) opened = true;
        else if (opened) return true;
        return false;
    }

    // 新しいボタンの先を開いた
    bool Left() => total > 0f && (HomeUI.StagesOpen || HomeSceneManager.Instance != null && HomeSceneManager.Instance.CurrentTab != HomeTab.Expedition);

    void End()
    {
        HomeTutorial.LogStep(step == Step.Depart ? "出発" : step == Step.Equip ? "装備の付け替え" : step == Step.Slot ? "枠のレベルアップ" : "新しいボタン", total);
        Destroy(gameObject);
    }

    void Clear()
    {
        if (glow != null) glow.Off();
        if (finger != null) finger.Off();
        glow = null; finger = null; at = null; seen = 0f;
    }

    bool IsRound(RectTransform t) => home != null && (t == Rt(home.EquipButton) || t == Rt(home.ShopButton) || t == Rt(home.CodexButton));
    static RectTransform Rt(Button b) => b != null ? (RectTransform)b.transform : null;
    static void Save() { if (SaveManager.Instance != null) SaveManager.Instance.Save(); }
}
