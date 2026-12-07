using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 0章のチュートリアル（ホーム）。2026-11-15 作り直し（説明のカードをやめ、指と操作ヒントだけ）
//
//   ② の前（①の後）：討伐タブの所持品の弓に指「タップ」（1 回押すと付く）→ スキルのタブ → 幻猪の突進（2026-11-15）→「出発」に指
//   ③ の前（②の後）：所持品の 槍 → 盾 → スキルのタブ → 脱兎 に順に指「タップ」→「出発」に指
//                     武器の枠（0章は 3 つ）が埋まっている時は、先に木の枝／石に指を出して外す
// 「そうびを変える」画面は通らない。持っていない物・付け終わった物・入らない物は飛ばす。
// 指す札が見つからない時も、数秒で次へ進む（進めなくならないように）。
// StageData.grantSkill（②の回復スキル）は、ここで持たせて装備しておく。0章の間は、武器の装備枠を3つにする。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HomeTutorial : MonoBehaviour
{
    // 操作ヒント
    const string HintTap = "タップ";
    const string HintDepart = "出発";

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
        if (InventoryManager.Instance == null) return null;
        // ★ 2026-11-15 ②の前は幻猪の突進（①の猪から奪う。②で使い方を教える）、③の前は脱兎
        string name = index == 1 ? "幻猪の突進" : index == 2 ? "脱兎" : null;
        if (name == null) return null;
        return InventoryManager.Instance.SkillInventory.Find(s => s.skillData != null && s.skillData.skillName == name);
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
        // 案内の間は、押してほしい所以外を押せなくする（案内の印が出る前から）
        TutorialInputBlock.Begin();

        HomeSceneManager home = FindObjectOfType<HomeSceneManager>();
        if (home != null) home.SwitchTab(HomeTab.Expedition);
        yield return null;
        yield return new WaitForSecondsRealtime(0.5f);
        InventoryManager inv = InventoryManager.Instance;
        var swaps = Swaps(stageIndex);
        SkillInventoryItem skill = SkillToEquip(stageIndex);
        bool skillTodo = skill != null && !skill.isEquipped
            && inv.GetTotalEquippedSkillCost() + SkillEngravings.CostOf(skill) <= GameManager.SkillCostLimit;
        bool weaponTodo = swaps.Exists(sw => { InventoryItem i = Owned(sw.on); return i != null && !i.isEquipped; });

        // ★ 2026-11-25 クイック装備を無くしたので、装備の画面で付け替える（装備のボタン → 行 → 詳細の紙のボタン）
        if (weaponTodo || skillTodo)
        {
            if (!HomeUI.EquipOpen)
                yield return GuideOn(HintTap, () => HomeUI.ChangeEquipButton != null ? (RectTransform)HomeUI.ChangeEquipButton.transform : null, () => HomeUI.EquipOpen);
        }
        if (HomeUI.EquipOpen)
        {
            // ★ 2026-12-07 装備の画面は前に開いていた種類で開く（②でスキルを付けると、③ではスキルの一覧のまま開いて、
            //   槍・盾の行が見つからず、押せないまま待っていた）。武器を付ける前に「武器」のタブを指す（見つからなければ切り替える）
            if (weaponTodo && HomeUI.EquipKind != 0)
            {
                yield return GuideOn(HintTap, () => HomeUI.WeaponTabButton != null ? (RectTransform)HomeUI.WeaponTabButton.transform : null, () => HomeUI.EquipKind == 0 || !HomeUI.EquipOpen);
                if (HomeUI.EquipKind != 0) HomeUI.ShowEquipKind(0);
                yield return null;
            }
            // 武器：枠が埋まっていれば古い物を外す → 奪った物を付ける
            foreach (var (off, on) in swaps)
            {
                InventoryItem target = Owned(on);
                if (target == null || target.isEquipped) continue;   // 持っていない・付け終わった物は飛ばす
                if (EquippedCount() >= GameManager.WeaponEquipSlots)
                {
                    InventoryItem old = Owned(off);
                    if (old == null || !old.isEquipped)
                        old = inv.WeaponInventory.Find(i => i.isEquipped && !swaps.Exists(sw => sw.on == i.weaponData));
                    if (old == null) continue;   // 外せる物が無い
                    InventoryItem o = old;
                    yield return EquipStep(() => FindEquipCard(i => i == o), o, () => !o.isEquipped || EquippedCount() < GameManager.WeaponEquipSlots);
                }
                if (EquippedCount() >= GameManager.WeaponEquipSlots) continue;
                yield return EquipStep(() => FindEquipCard(i => i == target), target, () => target.isEquipped);
            }

            // スキル：スキルのタブ → 幻猪の突進（②の前）／脱兎（③の前）
            if (skillTodo)
            {
                if (FindSkillCard(skill) == null)
                    yield return GuideOn(HintTap, () => HomeUI.SkillTabButton != null ? (RectTransform)HomeUI.SkillTabButton.transform : null, () => FindSkillCard(skill) != null);
                if (FindSkillCard(skill) == null && HomeUI.EquipKind != 1) { HomeUI.ShowEquipKind(1); yield return null; }
                if (FindSkillCard(skill) != null)
                    yield return EquipStep(() => FindSkillCard(skill), skill, () => skill.isEquipped);
            }

            // 閉じる
            yield return GuideOn(HintTap, () => HomeUI.EquipCloseButton != null ? (RectTransform)HomeUI.EquipCloseButton.transform : null, () => !HomeUI.EquipOpen);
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
        yield return GuideOn(HintDepart, () => (RectTransform)depart.transform, () => departed, 0f);
    }

    // 装備の画面の 1 手：行を押す → 見比べの板の「装備する／外す」（★ 2026-11-27）。詳細の紙が出ていればそのボタンを指す
    static IEnumerator EquipStep(System.Func<RectTransform> findRow, object item, System.Func<bool> done)
    {
        yield return GuideOn(HintTap, () => ItemDetailOverlay.EquipButtonFor(item) ?? HomeUI.EquipActionFor(item) ?? findRow(), done);
    }

    internal static RectTransform FindEquipCard(System.Func<InventoryItem, bool> match) =>
        HomeUI.FindEquipRow(o => o is InventoryItem i && match(i));

    static RectTransform FindSkillCard(SkillInventoryItem skill) =>
        HomeUI.FindEquipRow(o => ReferenceEquals(o, skill));

    // 部品の上に、指・光る角・操作ヒントを出し、done になるまで待つ。
    //   一覧は作り直されることがあるので、部品は探し直し続ける（変わったら出し直す）
    //   ★ 2026-11-15 指す部品が giveUp 秒続けて見つからない時は、あきらめて次へ進む（0 以下なら待ち続ける）
    internal static IEnumerator GuideOn(string text, System.Func<RectTransform> find, System.Func<bool> done, float giveUp = 4f)
    {
        float missing = 0f;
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
            missing = current == null ? missing + Time.unscaledDeltaTime : 0f;
            if (giveUp > 0f && missing > giveUp) break;
            yield return null;
        }
        if (hint != null) hint.Dismiss();
        if (frame != null) frame.Off();
        if (pointer != null) pointer.Off();
        TutorialInputBlock.Begin();
        yield return new WaitForSecondsRealtime(0.2f);
    }

    // ★ 2026-11-15 押さなくてもよい案内：入力は止めずに、指・枠・ヒントだけを出す。done になるか、timeout 秒たてば消す
    internal static IEnumerator PointOn(string text, System.Func<RectTransform> find, System.Func<bool> done, float timeout)
    {
        float t = 0f;
        RectTransform current = null;
        HintHandle hint = null;
        UIHighlight frame = null;
        TutorialPointer pointer = null;
        while (!done() && t < timeout)
        {
            RectTransform found = find();
            if (found != current)
            {
                if (hint != null) hint.Dismiss();
                if (frame != null) frame.Off();
                if (pointer != null) pointer.Off();
                hint = null; frame = null; pointer = null;
                current = found;
                if (current != null)
                {
                    hint = StoryUI.ShowHintOnUI(text, current, avoidPointer: true);
                    frame = UIHighlight.On(current);
                    pointer = TutorialPointer.OnUI(current, TutorialPointer.Mode.Tap);
                }
            }
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        if (hint != null) hint.Dismiss();
        if (frame != null) frame.Off();
        if (pointer != null) pointer.Off();
    }

    void OnDestroy() => TutorialInputBlock.End();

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
