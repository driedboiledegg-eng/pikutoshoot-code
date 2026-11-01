using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ビルド（武器・スキル・アクセサリの組み合わせ）を名前をつけて保存する（2026-11-01）
//   持ち物1つずつの番号（uniqueId）で覚える。分解・売却で無くなった物は、呼び出す時に飛ばす。
//   端末の中（PlayerPrefs）に持つ。データの削除（GameDataReset）で消える
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class SavedBuilds
{
    const string Key = "saved_builds_v1";
    public const int Slots = 6;

    [System.Serializable]
    public class Build
    {
        public string name = "";
        public List<string> weapons = new List<string>();
        public List<string> skills = new List<string>();      // 装備した順
        public List<string> accessories = new List<string>();
        public bool IsEmpty => weapons.Count == 0 && skills.Count == 0 && accessories.Count == 0 && string.IsNullOrEmpty(name);
    }

    [System.Serializable]
    class Store { public List<Build> builds = new List<Build>(); }

    static Store store;

    static Store Data
    {
        get
        {
            if (store != null) return store;
            string json = PlayerPrefs.GetString(Key, "");
            store = string.IsNullOrEmpty(json) ? new Store() : (JsonUtility.FromJson<Store>(json) ?? new Store());
            while (store.builds.Count < Slots) store.builds.Add(new Build());
            return store;
        }
    }

    static void Save()
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
        PlayerPrefs.Save();
    }

    public static Build Get(int slot) => slot >= 0 && slot < Slots ? Data.builds[slot] : null;

    // 今の装備を、その枠に保存する（名前が空なら「ビルドN」）
    public static void SaveCurrent(int slot)
    {
        Build b = Get(slot);
        InventoryManager inv = InventoryManager.Instance;
        if (b == null || inv == null) return;
        b.weapons.Clear(); b.skills.Clear(); b.accessories.Clear();
        foreach (InventoryItem i in inv.WeaponInventory) if (i != null && i.isEquipped) b.weapons.Add(i.uniqueId);
        List<SkillInventoryItem> sk = inv.SkillInventory.FindAll(i => i != null && i.isEquipped);
        sk.Sort((x, y) => x.equipOrder.CompareTo(y.equipOrder));
        foreach (SkillInventoryItem i in sk) b.skills.Add(i.uniqueId);
        foreach (AccessoryInventoryItem i in inv.AccessoryInventory) if (i != null && i.isEquipped) b.accessories.Add(i.uniqueId);
        if (string.IsNullOrEmpty(b.name)) b.name = $"ビルド{slot + 1}";
        Save();
    }

    public static void Rename(int slot, string name)
    {
        Build b = Get(slot);
        if (b == null) return;
        name = (name ?? "").Trim();
        b.name = string.IsNullOrEmpty(name) ? $"ビルド{slot + 1}" : name;
        Save();
    }

    public static void Delete(int slot)
    {
        if (slot < 0 || slot >= Slots) return;
        Data.builds[slot] = new Build();
        Save();
    }

    // 呼び出す：今の装備を全部外してから、保存した物を付ける。上限（武器の枠・コスト・アクセサリの枠）を超える分と、
    //   もう持っていない物は飛ばす。飛ばした数を返す
    public static int Apply(int slot)
    {
        Build b = Get(slot);
        InventoryManager inv = InventoryManager.Instance;
        if (b == null || inv == null) return 0;
        int skipped = 0;

        foreach (InventoryItem i in inv.WeaponInventory) if (i != null) i.isEquipped = false;
        foreach (SkillInventoryItem i in inv.SkillInventory) if (i != null) i.isEquipped = false;
        foreach (AccessoryInventoryItem i in inv.AccessoryInventory) if (i != null) i.isEquipped = false;

        int wMax = GameManager.WeaponEquipSlots, wCount = 0;
        foreach (string id in b.weapons)
        {
            InventoryItem i = inv.GetItemById(id);
            if (i == null || wCount >= wMax) { skipped++; continue; }
            i.isEquipped = true; wCount++;
        }

        int costMax = GameManager.SkillCostLimit, cost = 0, order = 0;
        foreach (string id in b.skills)
        {
            SkillInventoryItem i = inv.GetSkillById(id);
            int c = i != null && i.skillData != null ? i.skillData.skillCost : 0;
            if (i == null || cost + c > costMax) { skipped++; continue; }
            i.isEquipped = true; i.equipOrder = ++order; cost += c;
        }

        int aMax = GameManager.Instance != null ? GameManager.Instance.maxAccessorySlots : 3, aCount = 0;
        foreach (string id in b.accessories)
        {
            AccessoryInventoryItem i = inv.GetAccessoryById(id);
            if (i == null || aCount >= aMax) { skipped++; continue; }
            i.isEquipped = true; aCount++;
        }

        inv.ApplyEquipmentToSlots();
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        Sound.Play(Sound.UiEquip, 0.8f);
        return skipped;
    }

    public static void Clear()
    {
        store = null;
        PlayerPrefs.DeleteKey(Key);
    }
}
