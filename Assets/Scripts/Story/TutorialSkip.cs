using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ チュートリアル（0章）をスキップする（2026-11-18）
//
//   押す所：
//     ・ホーム：設定の画面の「チュートリアルをスキップ」（0章の案内の間も、設定のボタンだけは押せる。TutorialInputBlock）
//     ・0章の戦闘：ポーズの画面の「チュートリアルをスキップ」（0章の間もポーズのボタンを出す。PauseManager）
//   スキップすると：
//     ・0章で手に入る物を、まだ持っていない分だけ持たせる
//       （落ちている武器・敵から奪える武器とスキル・落とす物＝StageInfo.Drops と、StageData.grantSkill）
//     ・0章を終えた時と同じ装備にする（武器の枠 3 つに 弓・槍・盾、スキルはコストに入る分）
//     ・0章の全ステージをクリア・0章を終えた扱いにして、ホームを開き直す（その後はふつうの流れ：HomeIntro など）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class TutorialSkip
{
    public const string ButtonLabel = "チュートリアルをスキップ";
    const string ConfirmTitle = "チュートリアルをスキップしますか？";
    const string ConfirmBody = "操作の説明を飛ばして、ホームへ進みます。\nチュートリアルで手に入る武器とスキルは、\n持った状態で始まります。";
    const string ConfirmNo = "やめる";
    const string ConfirmYes = "スキップする";

    const int Chapter0WeaponSlots = 3;       // HomeTutorial と同じ（0章の間に 3 つになる）
    const int ConfirmSortingOrder = 450;     // 設定（0章の間は 410）・案内（StoryUI：400）より手前
    const string HomeScene = "Home";
    // 0章を終えた時に付けている武器（この順に枠へ入れる）
    static readonly string[] EquipOrder = { "P_CrudeBow", "P_CrudeSpear", "P_CrudeShield" };

    static GameObject confirm;

    // スキップできるか（0章をまだ終えていない間だけ）
    public static bool Available =>
        !StoryProgress.TutorialDone && Chapter0.Continent != null && InventoryManager.Instance != null
        && !StorySettings.Instance.debugPlayChapter0;

    // 確認の画面を出す（自分の Canvas。どの画面の上からでも出せる）
    public static void Confirm()
    {
        if (confirm != null || !Available) return;
        confirm = new GameObject("TutorialSkipConfirm");
        Canvas canvas = confirm.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = ConfirmSortingOrder;
        CanvasScaler scaler = confirm.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1000f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        confirm.AddComponent<GraphicRaycaster>();

        Image dim = UITheme.NewPanel(confirm.transform, new Color(0f, 0f, 0f, 0.6f), "Dim", true);
        dim.sprite = null;
        UITheme.Stretch(dim.rectTransform);

        Image box = UITheme.NewPanel(confirm.transform, UITheme.PanelRaised, "Box", true);
        RectTransform br = box.rectTransform;
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.5f);
        br.pivot = new Vector2(0.5f, 0.5f);
        br.sizeDelta = new Vector2(800f, 560f);

        TextMeshProUGUI title = UITheme.NewText(br, ConfirmTitle, 38f, UITheme.Text, TextAlignmentOptions.Center, "Title");
        UITheme.PlaceTopStretch(title.rectTransform, 40f, 50f, 70f);
        TextMeshProUGUI body = UITheme.NewText(br, ConfirmBody, 28f, UITheme.SubText, TextAlignmentOptions.Center, "Body");
        body.textWrappingMode = TextWrappingModes.Normal;
        UITheme.PlaceTopStretch(body.rectTransform, 40f, 150f, 200f);

        Button no = NewButton(br, ConfirmNo, UITheme.Panel, CloseConfirm);
        RectTransform nr = (RectTransform)no.transform;
        nr.anchorMin = nr.anchorMax = new Vector2(0.5f, 0f);
        nr.pivot = new Vector2(1f, 0f);
        nr.anchoredPosition = new Vector2(-20f, 50f);
        nr.sizeDelta = new Vector2(300f, 100f);

        Button yes = NewButton(br, ConfirmYes, UITheme.Good, Run);
        RectTransform yr = (RectTransform)yes.transform;
        yr.anchorMin = yr.anchorMax = new Vector2(0.5f, 0f);
        yr.pivot = new Vector2(0f, 0f);
        yr.anchoredPosition = new Vector2(20f, 50f);
        yr.sizeDelta = new Vector2(300f, 100f);
    }

    static void CloseConfirm()
    {
        if (confirm != null) Object.Destroy(confirm);
        confirm = null;
    }

    static Button NewButton(Transform parent, string label, Color color, UnityAction onClick)
    {
        Image bg = UITheme.NewPanel(parent, color, label + "Button", true);
        Button button = bg.gameObject.AddComponent<Button>();
        UITheme.NewText(bg.rectTransform, label, 32f, UITheme.Text, TextAlignmentOptions.Center, "Label");
        UITheme.StyleButton(button, color, UITheme.Text, 32f);
        button.onClick.AddListener(onClick);
        return button;
    }

    // スキップする：物を持たせ、0章を終えた扱いにして、ホームを開き直す
    public static void Run()
    {
        CloseConfirm();
        if (!Available) return;

        GrantAll();

        foreach (StageData s in Chapter0.Continent.stages)
        {
            if (s == null) continue;
            StageProgress.MarkUnlocked(s);
            StageProgress.MarkCleared(s);
        }
        StoryProgress.MarkTutorialDone();

        TutorialInputBlock.End();
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        Time.timeScale = 1f;
        SceneManager.LoadScene(HomeScene);
    }

    // 0章で手に入る物を、持っていない分だけ持たせて、0章を終えた時の装備にする
    static void GrantAll()
    {
        InventoryManager inv = InventoryManager.Instance;
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.maxWeaponEquipSlots < Chapter0WeaponSlots) gm.maxWeaponEquipSlots = Chapter0WeaponSlots;

        List<WeaponData> weapons = new List<WeaponData>();
        List<SkillData> skills = new List<SkillData>();
        List<AccessoryData> accessories = new List<AccessoryData>();
        foreach (StageData stage in Chapter0.Continent.stages)
        {
            if (stage == null) continue;
            if (stage.grantSkill != null && !skills.Contains(stage.grantSkill)) skills.Insert(0, stage.grantSkill);   // 回復を先頭に（先に装備する）
            StageInfo.Drops(stage, out List<WeaponData> w, out List<SkillData> s, out List<AccessoryData> a);
            foreach (WeaponData d in w) if (d != null && !weapons.Contains(d)) weapons.Add(d);
            foreach (SkillData d in s) if (d != null && !skills.Contains(d) && !RetiredContent.IsRetired(d)) skills.Add(d);
            foreach (AccessoryData d in a) if (d != null && !accessories.Contains(d)) accessories.Add(d);
        }

        foreach (WeaponData d in weapons)
            if (!inv.WeaponInventory.Exists(i => i.weaponData == d)) inv.AddWeapon(d, 1);
        foreach (SkillData d in skills)
            if (!inv.SkillInventory.Exists(i => i.skillData == d)) inv.AddSkill(d);
        foreach (AccessoryData d in accessories)
            if (!inv.AccessoryInventory.Exists(i => i.accessoryData == d)) inv.AddAccessory(d);

        // ─ 武器：弓・槍・盾を枠へ。枠が埋まっていれば、それ以外の武器（木の枝・石）を外して入れる
        int slots = GameManager.WeaponEquipSlots;
        List<InventoryItem> want = new List<InventoryItem>();
        foreach (string name in EquipOrder)
        {
            InventoryItem item = inv.WeaponInventory.Find(i => i.weaponData != null && i.weaponData.name == name);
            if (item != null) want.Add(item);
        }
        foreach (InventoryItem item in want)
        {
            if (item.isEquipped) continue;
            if (inv.GetEquippedWeapons().Count >= slots)
            {
                InventoryItem off = inv.GetEquippedWeapons().Find(i => !want.Contains(i));
                if (off == null) break;
                off.isEquipped = false;
            }
            item.isEquipped = true;
        }

        // ─ スキル：コストに入る分だけ（回復 → 奪える順）
        foreach (SkillData d in skills)
        {
            SkillInventoryItem item = inv.SkillInventory.Find(i => i.skillData == d);
            if (item == null || item.isEquipped) continue;
            if (inv.GetTotalEquippedSkillCost() + SkillEngravings.CostOf(item) > GameManager.SkillCostLimit) continue;
            int last = 0;
            foreach (SkillInventoryItem s in inv.SkillInventory) if (s.isEquipped) last = Mathf.Max(last, s.equipOrder);
            item.isEquipped = true;
            item.equipOrder = last + 1;
        }
    }
}
