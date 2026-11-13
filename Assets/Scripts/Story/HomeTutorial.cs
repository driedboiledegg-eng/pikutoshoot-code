using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 0章のチュートリアル（ホーム）。2026-10-23 作り直し（docs/CHAPTER0_PLAN.md）
//
//   ② の前（①の後）：「敵が落とした武器は装備できる」→ そうびを変える → 弓を装備 → 閉じる
//                     → クイック装備の説明（お気に入りと装備中の物が並び、戦いの前に手軽に付け替えられる）→ 出発
//   ③ の前（②の後）：そうびを変える → 木の枝を外して槍を装備 → 石を外して盾を装備 → スキルのタブ → 脱兎を装備 → 閉じる → 出発
// どの場面も、押す所を指（TutorialPointer）・光る角（UIHighlight）・操作ヒントで示す。
// StageData.grantSkill（②の回復スキル）は、ここで持たせて装備しておく。0章の間は、武器の装備枠を3つにする。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HomeTutorial : MonoBehaviour
{
    // 操作ヒント
    const string HintOpen = "開く";
    // ★ 2026-11-05 ビルドの画面（古いホーム）は行を2回押す（1回目は選ぶ・見比べ、2回目で付け外し）。下のボタンはやめた
    // ★ 2026-11-13 ビルドの画面は、1回目＝選ぶ、2回目＝詳細の紙、紙の「装備する／外す」で決める
    static string HintUnequip => HomeUI.IsNew ? "外す" : "2回押して、紙の「外す」";
    static string HintEquip => HomeUI.IsNew ? "装備" : "2回押して、紙の「装備する」";
    const string HintSkillTab = "スキル";
    const string HintClose = "閉じる";
    const string HintDepart = "出発";

    // 説明
    const string LootTitle = "奪った武器";
    const string LootBody = "敵が落とした武器は、装備できる。\n装備した武器が、次の戦いで軌道に並ぶ。";
    const string SwapTitle = "盾と槍";
    const string SwapBody = "石と木の枝を外し、奪った盾と槍を装備する。\n奪ったスキル「脱兎」も装備する。";
    // ★ 2026-11-04 古いホーム（クイック装備）と新しいホーム（装備中の札）で文を変える
    static string QuickTitle => HomeUI.IsNew ? "所持品（装備中）" : "所持品（クイック装備）";
    static string QuickBody => HomeUI.IsNew ? "ここには、今装備している物が並ぶ。\n付け外しは下の「装備」から。" : "持ち物が全部並ぶ（装備中→お気に入り→ほか）。\n2回押すと付け外し（1回目は見比べ）、長押しで詳細。\n上の札で絞り込める。";

    const int Chapter0WeaponSlots = 3;
    const string WeaponFolder = "WeaponData/Chapter0/";

    StageData stage;
    int stageIndex;
    bool departed;

    // 案内が必要なら始めて true（呼び出し側は、すぐにステージへ進まない）
    public static bool StartIfNeeded(StageData stage)
    {
        if (stage == null || InventoryManager.Instance == null || Chapter0.Continent == null) return false;
        GrantSkill(stage.grantSkill);

        int index = Chapter0.Continent.stages.IndexOf(stage);
        if (index <= 0) return false;

        // 0章の間は武器の装備枠を3つに
        if (GameManager.Instance != null && GameManager.Instance.maxWeaponEquipSlots < Chapter0WeaponSlots)
            GameManager.Instance.maxWeaponEquipSlots = Chapter0WeaponSlots;

        if (AllDone(index)) return false;

        HomeTutorial tutorial = new GameObject("HomeTutorial").AddComponent<HomeTutorial>();
        tutorial.stage = stage;
        tutorial.stageIndex = index;
        return true;
    }

    // ─── 何を装備させるか ───
    static WeaponData W(string name) => Resources.Load<WeaponData>(WeaponFolder + name);

    // (外す物, 装備する物) の組
    static List<(WeaponData off, WeaponData on)> Swaps(int index)
    {
        var list = new List<(WeaponData, WeaponData)>();
        if (index == 1) list.Add((null, W("P_CrudeBow")));
        if (index == 2)
        {
            list.Add((W("P_Stick"), W("P_CrudeSpear")));
            list.Add((W("P_Stone"), W("P_CrudeShield")));
        }
        return list;
    }

    static SkillInventoryItem SkillToEquip(int index)
    {
        if (index != 2 || InventoryManager.Instance == null) return null;
        return InventoryManager.Instance.SkillInventory.Find(s => s.skillData != null && s.skillData.skillName == "脱兎");
    }

    static bool AllDone(int index)
    {
        foreach (var (off, on) in Swaps(index))
        {
            InventoryItem item = FindOrAddWeapon(on);
            if (item != null && !item.isEquipped) return false;
        }
        SkillInventoryItem skill = SkillToEquip(index);
        if (skill != null && !skill.isEquipped) return false;
        return index != 1;   // ② の前は、クイック装備の説明もするので必ず
    }

    // 回復スキルなど：持っていなければ持たせて、装備しておく
    static void GrantSkill(SkillData skill)
    {
        if (skill == null) return;
        InventoryManager inv = InventoryManager.Instance;
        SkillInventoryItem owned = inv.SkillInventory.Find(s => s.skillData == skill);
        if (owned == null) owned = inv.AddSkill(skill);
        if (!owned.isEquipped) inv.ToggleSkillEquip(owned.uniqueId);
    }

    static InventoryItem FindOrAddWeapon(WeaponData weapon)
    {
        if (weapon == null) return null;
        InventoryManager inv = InventoryManager.Instance;
        InventoryItem item = inv.WeaponInventory.Find(i => i.weaponData == weapon);
        if (item == null) item = inv.AddWeapon(weapon, 1);
        return item;
    }

    static InventoryItem Owned(WeaponData weapon) =>
        weapon == null ? null : InventoryManager.Instance.WeaponInventory.Find(i => i.weaponData == weapon);

    // ━━━ 流れ ━━━
    IEnumerator Start()
    {
        StoryUI.Ensure();
        // ★ 2026-10-25：案内の間は、押してほしい所以外を押せなくする（案内の印が出る前から）
        TutorialInputBlock.Begin();

        HomeSceneManager home = FindObjectOfType<HomeSceneManager>();
        if (home != null) home.SwitchTab(HomeTab.Expedition);
        yield return null;
        yield return new WaitForSecondsRealtime(0.5f);

        // ★ 2026-11-04 新しいホームUI（HomeUI の窓口を通して部品を指す）
        var swaps = Swaps(stageIndex);
        SkillInventoryItem skill = SkillToEquip(stageIndex);

        // 説明
        if (stageIndex == 1)
        {
            InventoryItem bow = FindOrAddWeapon(swaps[0].on);
            yield return Card(LootTitle, LootBody, IconOf(bow != null ? bow.weaponData : null));
        }
        else yield return Card(SwapTitle, SwapBody, null);

        bool needEquip = swaps.Exists(s => { InventoryItem i = FindOrAddWeapon(s.on); return i != null && !i.isEquipped; })
                         || (skill != null && !skill.isEquipped);
        if (needEquip)
        {
            // 装備：装備の画面を開く
            Button change = HomeUI.ChangeEquipButton;
            if (!HomeUI.EquipOpen && change != null)
                yield return GuideOn(HintOpen, () => (RectTransform)change.transform, () => HomeUI.EquipOpen);

            // 武器：外す → 装備する
            foreach (var (off, on) in swaps)
            {
                InventoryItem target = FindOrAddWeapon(on);
                if (target == null || target.isEquipped) continue;
                InventoryItem old = Owned(off);
                if (old != null && old.isEquipped)
                    yield return EquipStep(HintUnequip, () => FindEquipCard(i => i == old), old, () => !old.isEquipped);
                else if (EquippedCount() >= GameManager.WeaponEquipSlots)
                {
                    InventoryItem victim = null;
                    yield return EquipStep(HintUnequip,
                        () => { RectTransform r = FindEquipCard(i => i.isEquipped && i != target && (victim == null || i == victim)); return r; },
                        null, () => EquippedCount() < GameManager.WeaponEquipSlots,
                        () => { foreach (InventoryItem i in InventoryManager.Instance.WeaponInventory) if (i.isEquipped && i != target && HomeUI.EquipRowPicked(i)) { victim = i; return true; } return false; });
                }
                yield return EquipStep(HintEquip, () => FindEquipCard(i => i == target), target, () => target.isEquipped);
            }

            // スキル：スキルのタブ → 脱兎を装備
            if (skill != null && !skill.isEquipped)
            {
                if (HomeUI.SkillTabButton != null)
                    yield return GuideOn(HintSkillTab, () => HomeUI.SkillTabButton != null ? (RectTransform)HomeUI.SkillTabButton.transform : null,
                        () => FindSkillCard(skill) != null);
                yield return EquipStep(HintEquip, () => FindSkillCard(skill), skill, () => skill.isEquipped);
            }

            // 閉じる
            Button close = HomeUI.EquipCloseButton;
            if (close != null && HomeUI.EquipOpen)
                yield return GuideOn(HintClose, () => HomeUI.EquipCloseButton != null ? (RectTransform)HomeUI.EquipCloseButton.transform : null, () => !HomeUI.EquipOpen);
        }

        // ② の前：所持品（装備中）の欄の説明（暗くしてその欄だけ明るく）
        if (stageIndex == 1)
        {
            RectTransform quick = HomeUI.EquippedArea;
            if (quick != null)
            {
                TutorialSpotlight spot = TutorialSpotlight.On(quick);
                UIHighlight frame = UIHighlight.On(quick);
                yield return new WaitForSecondsRealtime(0.6f);
                yield return Card(QuickTitle, QuickBody, null);
                if (spot != null) spot.Off();
                if (frame != null) frame.Off();
            }
        }

        // 出発：このボタンで、次の0章のステージへ進む
        Button depart = HomeUI.DepartButton;
        if (depart == null)
        {
            Depart();
            yield break;
        }
        for (int i = 0; i < depart.onClick.GetPersistentEventCount(); i++)
            depart.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
        depart.onClick.RemoveAllListeners();
        depart.onClick.AddListener(Depart);
        yield return GuideOn(HintDepart, () => (RectTransform)depart.transform, () => departed);
    }

    internal static IEnumerator Card(string title, string body, Sprite icon)
    {
        bool closed = false;
        StoryUI.ShowCard(title, body, icon, () => closed = true);
        while (!closed) yield return null;
        yield return new WaitForSecondsRealtime(0.2f);
    }

    static Sprite IconOf(WeaponData w) => w == null ? null : (w.iconSprite != null ? w.iconSprite : w.weaponSprite);

    // 部品の上に、指・光る角・操作ヒントを出し、done になるまで待つ。
    //   一覧は作り直されることがあるので、部品は探し直し続ける（変わったら出し直す）
    internal static IEnumerator GuideOn(string text, System.Func<RectTransform> find, System.Func<bool> done)
    {
        RectTransform current = null;
        HintHandle hint = null;
        UIHighlight frame = null;
        TutorialPointer pointer = null;
        while (!done())
        {
            RectTransform found = find();
            if (found != current)
            {
                if (hint != null) hint.Dismiss();
                if (frame != null) frame.Off();
                if (pointer != null) pointer.Off();
                hint = null; frame = null; pointer = null;
                current = found;
                if (current != null) TutorialInputBlock.Allow(current); else TutorialInputBlock.Begin();
                if (current != null)
                {
                    HomeKit.ScrollTo(current);   // ★ 2026-11-05 一覧の下の方にある行は、見える所まで送る（案内中は自分で送れない）
                    hint = StoryUI.ShowHintOnUI(text, current, avoidPointer: true);
                    frame = UIHighlight.On(current);
                    pointer = TutorialPointer.OnUI(current, TutorialPointer.Mode.Tap);
                }
            }
            yield return null;
        }
        if (hint != null) hint.Dismiss();
        if (frame != null) frame.Off();
        if (pointer != null) pointer.Off();
        TutorialInputBlock.Begin();
        yield return new WaitForSecondsRealtime(0.2f);
    }

    // ★ 2026-11-05 付け外しの1歩：その行を指して、done になるまで待つ（ビルドの画面は行を2回押す。下のボタンはやめた）。
    //   picked は「1回目を押した行」を覚えるための物（枠がいっぱいの時、外す行を決めたら指をそこに留める）
    static IEnumerator EquipStep(string hint, System.Func<RectTransform> findRow, object item, System.Func<bool> done, System.Func<bool> picked = null)
    {
        // ★ 2026-11-13 2回目を押すと詳細の紙が開くので、開いている間は紙の「装備する／外す」のボタンを指す（紙の他の所は押せない）
        yield return GuideOn(hint, () => ItemDetailOverlay.EquipButtonFor(item) ?? findRow(), () => { picked?.Invoke(); return done(); });
    }

    void OnDestroy() => TutorialInputBlock.End();

    internal static RectTransform FindEquipCard(System.Func<InventoryItem, bool> match)
        => HomeUI.FindEquipRow(o => o is InventoryItem i && match(i));

    static RectTransform FindSkillCard(SkillInventoryItem skill)
        => HomeUI.FindEquipRow(o => ReferenceEquals(o, skill));

    // 装備画面の「閉じる」ボタン（名前に Close を含むボタン）
    internal static Button FindCloseButton(GameObject panel)
    {
        foreach (Button b in panel.GetComponentsInChildren<Button>(true))
            if (b.name.Contains("Close")) return b;
        return null;
    }

    void Depart()
    {
        if (departed) return;
        departed = true;
        TutorialInputBlock.End();
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        if (GameManager.Instance != null) GameManager.Instance.currentStageData = stage;
        SceneManager.LoadScene(stage.sceneName);
    }

    internal static int EquippedCount() =>
        InventoryManager.Instance != null ? InventoryManager.Instance.GetEquippedWeapons().Count : 0;
}
