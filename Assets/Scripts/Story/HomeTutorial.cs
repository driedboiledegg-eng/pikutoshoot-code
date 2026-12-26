using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 0章のステージとステージの間（2026-12-07 作り直し。docs/TUTORIAL_REVIEW.md・TUTORIAL_DESIGN_STUDY.md）
//   前は②・③の前にホームで装備を案内していた（押す所が 8 回・17 回）。今はホームを通さない：
//   結果の画面の「次へ」（Chapter0.LoadNextStage）で、ここ（Prepare）が奪った物を自動で付けてから、すぐ次のステージへ。
//     ②の前：木の枝・石・弓、スキルは幻猪の突進
//     ③の前：弓・槍・盾（木の枝・石を外す）、スキルは脱兎
//   戦いの途中で奪った武器は、飛んできた時にその場で輪に加わる（Chapter0Tutorial.OnStolen → WeaponSlotManager.JoinOrbit。OffFor が外す物）。
//   StageData.grantSkill（②の回復スキル）は、ここで持たせて装備しておく。0章の間は、武器の装備枠を3つにする。
//   装備の画面を初めて見るのは 1章（初めて枠が埋まった時）。
//
//   ほかの案内が使う道具（GuideOn・PointOn・FindCloseButton・EquippedCount）もここに置いている。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HomeTutorial : MonoBehaviour
{
    const int Chapter0WeaponSlots = 3;
    const string WeaponFolder = "WeaponData/Chapter0/";

    static WeaponData W(string name) => Resources.Load<WeaponData>(WeaponFolder + name);

    // そのステージ（0章の何番目か）で付けておく武器（この順に枠へ）
    static string[] WantWeapons(int index) =>
        index == 1 ? new[] { "P_Stick", "P_CrudeBow" }
        : index >= 2 ? new[] { "P_CrudeBow", "P_CrudeSpear", "P_CrudeShield" }
        : new string[0];

    // そのステージで付けておくスキル（奪った物。②の前は幻猪の突進、③の前は脱兎）
    static string[] WantSkills(int index) =>
        index == 1 ? new[] { "幻猪の突進" } : index >= 2 ? new[] { "幻猪の突進", "脱兎" } : new string[0];

    // 戦いの途中で奪った武器が輪に加わる時、枠が埋まっていたら外す物（槍も盾も、木の枝と。★ 2026-12-26 石は 0 章から外した）
    public static WeaponData OffFor(WeaponData on)
    {
        if (on == null) return null;
        return on.name == "P_CrudeSpear" || on.name == "P_CrudeShield" ? W("P_Stick") : null;
    }

    // 0章のステージへ入る前の準備：回復スキルを持たせる・枠を 3 つに・奪った物を付ける
    public static void Prepare(StageData stage)
    {
        InventoryManager inv = InventoryManager.Instance;
        if (stage == null || inv == null || Chapter0.Continent == null) return;
        GrantSkill(stage.grantSkill);
        int index = Chapter0.Continent.stages.IndexOf(stage);
        if (index <= 0) return;
        if (GameManager.Instance != null && GameManager.Instance.maxWeaponEquipSlots < Chapter0WeaponSlots)
            GameManager.Instance.maxWeaponEquipSlots = Chapter0WeaponSlots;

        // 武器：欲しい物（持っている物だけ）を枠へ。ほかは外す
        List<InventoryItem> want = new List<InventoryItem>();
        foreach (string name in WantWeapons(index))
        {
            InventoryItem item = inv.WeaponInventory.Find(i => i.weaponData != null && i.weaponData.name == name);
            if (item != null && !want.Contains(item)) want.Add(item);
        }
        if (want.Count > 0)
        {
            foreach (InventoryItem i in inv.WeaponInventory) if (i.isEquipped && !want.Contains(i)) i.isEquipped = false;
            int slots = GameManager.WeaponEquipSlots;
            foreach (InventoryItem i in want)
            {
                if (inv.GetEquippedWeapons().Count >= slots) break;
                i.isEquipped = true;
            }
        }

        // ★ 2026-12-26 猪は①から外した（②の最初へ移す）。②の場面を作るまでの間は、幻猪の突進をここで渡しておく
        if (index == 1 && inv.SkillInventory.Find(s => s.skillData != null && s.skillData.skillName == "幻猪の突進") == null)
        {
            SkillData boar = Resources.Load<SkillData>("SkillData/Chapter1/BoarCharge_Data");
            if (boar != null) inv.AddSkill(boar);
        }

        // スキル：コストに入る分だけ
        foreach (string name in WantSkills(index))
        {
            SkillInventoryItem item = inv.SkillInventory.Find(s => s.skillData != null && s.skillData.skillName == name);
            if (item == null || item.isEquipped) continue;
            if (inv.GetTotalEquippedSkillCost() + SkillEngravings.CostOf(item) > GameManager.SkillCostLimit) continue;
            int last = 0;
            foreach (SkillInventoryItem s in inv.SkillInventory) if (s.isEquipped) last = Mathf.Max(last, s.equipOrder);
            item.isEquipped = true;
            item.equipOrder = last + 1;
        }
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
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

    // ━━━ ほかの案内が使う道具 ━━━

    // ★ 2026-12-07 案内の 1 歩ごとに、始めてから済むまでの秒数を残す（試遊で、どこで迷ったかを見る。デバッグの画面の「ステージの記録」→「見る」）
    static readonly List<string> stepLog = new List<string>();
    public static void LogStep(string name, float seconds, bool skipped = false)
    {
        string line = $"{name}　{seconds:0.0}秒" + (skipped ? "（飛ばした）" : "") + (seconds >= 10f ? "　★迷った" : "");
        stepLog.Add(line);
        if (stepLog.Count > 80) stepLog.RemoveAt(0);
        Debug.Log("[案内の秒数] " + line);
    }
    public static string StepReport() => stepLog.Count == 0 ? "（まだ無い）" : string.Join("\n", stepLog);
    // 部品の上に、指・光る角・目的の札を出し、done になるまで待つ。
    //   一覧は作り直されることがあるので、部品は探し直し続ける（変わったら出し直す）
    //   ★ 2026-12-07 案内の型をそろえた（docs/TUTORIAL_DESIGN_STUDY.md §4-1）：
    //     ・暗幕：押す所だけ明るく、ほかは暗い（暗い所は押せない、と見て分かる。戦いの案内と同じ形）
    //     ・暗い所を押すと、指・枠・札が揺れて「ここ」をもう一度示す
    //     ・指す物が 1 秒見つからない間は、止める板を外して普通に押せるようにする（固まって見えないように）
    //     ・giveUp 秒見つからなければあきらめて次へ（ログに残す）。0 以下なら待ち続ける
    internal static IEnumerator GuideOn(string text, System.Func<RectTransform> find, System.Func<bool> done, float giveUp = 4f)
    {
        float missing = 0f;
        RectTransform current = null;
        HintHandle hint = null;
        UIHighlight frame = null;
        TutorialPointer pointer = null;
        TutorialSpotlight spot = null;
        bool passing = false;
        float nudge = -1f;
        System.Action onBlocked = () => nudge = 0f;
        float started = Time.unscaledTime;
        bool skipped = false;
        TutorialInputBlock.Blocked += onBlocked;
        while (!done())
        {
            RectTransform found = find();
            if (found != current)
            {
                if (hint != null) hint.Dismiss();
                if (frame != null) frame.Off();
                if (pointer != null) pointer.Off();
                if (spot != null) spot.Off();
                hint = null; frame = null; pointer = null; spot = null;
                current = found;
                passing = false;
                if (current != null) TutorialInputBlock.Allow(current); else TutorialInputBlock.Begin();
                if (current != null)
                {
                    HomeKit.ScrollTo(current);   // ★ 2026-11-05 一覧の下の方にある行は、見える所まで送る（案内中は自分で送れない）
                    spot = TutorialSpotlight.On(current, GuideDarkness);
                    hint = StoryUI.ShowHintOnUI(text, current, avoidPointer: true);
                    frame = UIHighlight.On(current);
                    pointer = TutorialPointer.OnUI(current, TutorialPointer.Mode.Tap);
                }
            }
            missing = current == null ? missing + Time.unscaledDeltaTime : 0f;
            if (current == null && !passing && missing > 1f) { TutorialInputBlock.PassThrough(); passing = true; }
            if (giveUp > 0f && missing > giveUp)
            {
                Debug.LogWarning("[案内] 指す物が見つからないので飛ばした：" + text);
                skipped = true;
                break;
            }
            // 押し違い：指・枠・札を揺らす
            if (nudge >= 0f)
            {
                if (nudge == 0f)
                {
                    if (pointer != null) UiFx.Punch(pointer.transform, 0.35f, 0.25f);
                    if (frame != null) UiFx.Punch(frame.transform, 0.12f, 0.25f);
                    if (hint != null) UiFx.Punch(hint.transform, 0.18f, 0.25f);
                }
                nudge += Time.unscaledDeltaTime;
                if (nudge > 0.3f) nudge = -1f;
            }
            yield return null;
        }
        TutorialInputBlock.Blocked -= onBlocked;
        LogStep(text, Time.unscaledTime - started, skipped);
        if (hint != null) hint.Dismiss();
        if (frame != null) frame.Off();
        if (pointer != null) pointer.Off();
        if (spot != null) spot.Off();
        TutorialInputBlock.Begin();
        yield return new WaitForSecondsRealtime(0.2f);
    }

    const float GuideDarkness = 0.65f;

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

    // 装備画面の「閉じる」ボタン（名前に Close を含むボタン）
    internal static Button FindCloseButton(GameObject panel)
    {
        foreach (Button b in panel.GetComponentsInChildren<Button>(true))
            if (b.name.Contains("Close")) return b;
        return null;
    }

    internal static int EquippedCount() =>
        InventoryManager.Instance != null ? InventoryManager.Instance.GetEquippedWeapons().Count : 0;
}
