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
    const string HintUnequip = "外す";
    const string HintEquip = "装備";
    const string HintSkillTab = "スキル";
    const string HintClose = "閉じる";
    const string HintDepart = "出発";

    // 説明
    const string LootTitle = "奪った武器";
    const string LootBody = "敵が落とした武器は、装備できる。\n装備した武器が、次の戦いで軌道に並ぶ。";
    const string SwapTitle = "盾と槍";
    const string SwapBody = "石と木の枝を外し、奪った盾と槍を装備する。\n奪ったスキル「脱兎」も装備する。";
    const string QuickTitle = "所持品（クイック装備）";
    const string QuickBody = "ここには、お気に入りと装備中の物が並ぶ。\n戦いの前に、ここで手軽に付け替えられる。";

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

        HomeExpeditionView view = FindObjectOfType<HomeExpeditionView>();
        EquipmentPanelUI panel = FindObjectOfType<EquipmentPanelUI>(true);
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
        if (needEquip && panel != null && panel.equipmentPanel != null)
        {
            // そうびを変える：装備画面を開く
            Button change = view != null ? view.ChangeEquipButton : null;
            if (!panel.equipmentPanel.activeInHierarchy && change != null)
                yield return GuideOn(HintOpen, () => (RectTransform)change.transform, () => panel.equipmentPanel.activeInHierarchy);

            // 武器：外す → 装備する
            foreach (var (off, on) in swaps)
            {
                InventoryItem target = FindOrAddWeapon(on);
                if (target == null || target.isEquipped) continue;
                InventoryItem old = Owned(off);
                if (old != null && old.isEquipped)
                    yield return GuideOn(HintUnequip, () => FindEquipCard(i => i == old), () => !old.isEquipped);
                else if (EquippedCount() >= GameManager.WeaponEquipSlots)
                    yield return GuideOn(HintUnequip, () => FindEquipCard(i => i.isEquipped && i != target),
                        () => EquippedCount() < GameManager.WeaponEquipSlots);
                yield return GuideOn(HintEquip, () => FindEquipCard(i => i == target), () => target.isEquipped);
            }

            // スキル：スキルのタブ → 脱兎を装備
            if (skill != null && !skill.isEquipped)
            {
                if (panel.skillTabButton != null)
                    yield return GuideOn(HintSkillTab, () => (RectTransform)panel.skillTabButton.transform,
                        () => FindSkillCard(skill) != null);
                yield return GuideOn(HintEquip, () => FindSkillCard(skill), () => skill.isEquipped);
            }

            // 閉じる
            Button close = FindCloseButton(panel.equipmentPanel);
            if (close != null && panel.equipmentPanel.activeInHierarchy)
                yield return GuideOn(HintClose, () => (RectTransform)close.transform, () => !panel.equipmentPanel.activeInHierarchy);
        }

        // ② の前：クイック装備の説明（暗くして所持品の欄だけ明るく）
        if (stageIndex == 1 && view != null)
        {
            RectTransform quick = view.transform.Find("QuickEquipArea") as RectTransform;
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
        Button depart = view != null ? view.DepartButton : null;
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

    void OnDestroy() => TutorialInputBlock.End();

    internal static RectTransform FindEquipCard(System.Func<InventoryItem, bool> match)
    {
        foreach (EquipItemUI card in FindObjectsOfType<EquipItemUI>())
            if (card.Item != null && card.gameObject.activeInHierarchy && match(card.Item))
                return (RectTransform)card.transform;
        return null;
    }

    static RectTransform FindSkillCard(SkillInventoryItem skill)
    {
        foreach (SkillEquipItemUI card in FindObjectsOfType<SkillEquipItemUI>())
            if (card.SkillItem == skill && card.gameObject.activeInHierarchy && card.GetComponentInParent<EquipmentPanelUI>() != null)
                return (RectTransform)card.transform;
        return null;
    }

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
