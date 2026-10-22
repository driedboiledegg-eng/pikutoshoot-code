using UnityEngine;
using System.Collections.Generic;

// 所持品の1つ分のデータ
[System.Serializable]
public class InventoryItem
{
    public WeaponData weaponData;
    public int level = 1;
    public bool isFavorite = false;
    public bool isLocked = false; // ★ 追加
    public bool isEquipped = false;
    public string uniqueId;

    public InventoryItem(WeaponData data, int lv = 1)
    {
        weaponData = data;
        level = lv;
        isEquipped = false;
        isFavorite = false;
        uniqueId = System.Guid.NewGuid().ToString();
    }

    public string GetDisplayName()
    {
        if (weaponData == null) return "???";
        return $"Lv{level} {weaponData.weaponName}";
    }
}

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance;

    [Header("=== 初期装備 ===")]
    public List<WeaponData> initialWeapons = new List<WeaponData>();

    [Header("=== デバッグ用追加武器 ===")]
    public List<WeaponData> debugWeapons = new List<WeaponData>();

    [Header("=== デバッグ用スキル ===")]
    public List<SkillData> debugSkills = new List<SkillData>();

    [Header("=== デバッグ用アクセサリ ===")]
    public List<AccessoryData> debugAccessories = new List<AccessoryData>();

    // インベントリ
    private List<InventoryItem> weaponInventory =
        new List<InventoryItem>();
    private List<SkillInventoryItem> skillInventory =
        new List<SkillInventoryItem>();
    private List<AccessoryInventoryItem> accessoryInventory =
        new List<AccessoryInventoryItem>();

    private List<string> favoriteIds = new List<string>();

    // 外から読めるプロパティ
    public List<InventoryItem> WeaponInventory => weaponInventory;
    public List<SkillInventoryItem> SkillInventory => skillInventory;
    public List<AccessoryInventoryItem> AccessoryInventory => accessoryInventory;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void Start()
    {
        if (SaveManager.Instance != null &&
            SaveManager.Instance.HasSaveData())
        {
            SaveManager.Instance.Load();
            SaveManager.Instance.ApplyLoadedCurrency();
        }
        else
        {
            InitializeInventory();
        }
    }

    void InitializeInventory()
    {
        if (SaveManager.Instance != null &&
            SaveManager.Instance.HasSaveData())
        {
            Debug.Log("セーブデータあり → 初期化スキップ");
            return;
        }

        if (weaponInventory.Count > 0) return;

        // 初期武器を追加
        for (int i = 0; i < initialWeapons.Count; i++)
        {
            if (initialWeapons[i] == null) continue;
            InventoryItem item = AddWeapon(initialWeapons[i], 1);
            if (i < 2)
                item.isEquipped = true;
        }

        // デバッグ武器を追加
        foreach (WeaponData data in debugWeapons)
        {
            if (data == null) continue;
            InventoryItem item = AddWeapon(data, 1);
            item.isFavorite = true;
        }

        // デバッグスキルを追加
        foreach (SkillData data in debugSkills)
        {
            if (data == null) continue;
            AddSkill(data);
        }

        // デバッグアクセサリを追加
        foreach (AccessoryData data in debugAccessories)
        {
            if (data == null) continue;
            AddAccessory(data);
        }

        Debug.Log($"インベントリ初期化完了：{weaponInventory.Count}個");
    }

    // ===== 武器関連 =====

    public InventoryItem AddWeapon(WeaponData data, int level = 1)
    {
        InventoryItem item = new InventoryItem(data, level);
        weaponInventory.Add(item);
        Debug.Log($"武器追加：{item.GetDisplayName()}");
        return item;
    }

    public InventoryItem GetItemById(string id)
    {
        return weaponInventory.Find(item => item.uniqueId == id);
    }

    public List<InventoryItem> GetEquippedWeapons()
    {
        return weaponInventory.FindAll(item => item.isEquipped);
    }

    public List<InventoryItem> GetFavoriteWeapons()
    {
        return weaponInventory.FindAll(item => item.isFavorite);
    }

    public List<InventoryItem> GetQuickEquipList()
    {
        List<InventoryItem> result = new List<InventoryItem>();
        foreach (InventoryItem item in weaponInventory)
        {
            if (item.isFavorite || item.isEquipped)
                if (!result.Contains(item))
                    result.Add(item);
        }
        return result;
    }

    public void ToggleFavorite(string itemId)
    {
        InventoryItem item = GetItemById(itemId);
        if (item == null) return;
        item.isFavorite = !item.isFavorite;
        Debug.Log($"{item.GetDisplayName()} お気に入り：{item.isFavorite}");
    }

    // ロックをトグル
public void ToggleLock(string itemId)
{
    InventoryItem item = GetItemById(itemId);
    if (item == null) return;
    item.isLocked = !item.isLocked;
    Debug.Log($"{item.GetDisplayName()} ロック：{item.isLocked}");
}

    public bool ToggleEquip(string itemId)
    {
        InventoryItem item = GetItemById(itemId);
        if (item == null) return false;

        if (item.isEquipped)
        {
            item.isEquipped = false;
            Debug.Log($"{item.GetDisplayName()} を外した");
            return true;
        }
        else
        {
            int equippedCount = GetEquippedWeapons().Count;
            int maxSlots = GameManager.WeaponEquipSlots;

            if (equippedCount >= maxSlots)
            {
                Debug.Log("これ以上装備できません！");
                return false;
            }

            item.isEquipped = true;
            Debug.Log($"{item.GetDisplayName()} を装備した");
            return true;
        }
    }

    public void ApplyEquipmentToSlots()
    {
        if (WeaponSlotManager.Instance == null) return;

        List<InventoryItem> equipped = GetEquippedWeapons();
        List<WeaponData> dataList = new List<WeaponData>();
        List<int> levelList = new List<int>();

        foreach (InventoryItem item in equipped)
        {
            dataList.Add(item.weaponData);
            levelList.Add(item.level);
        }

        WeaponSlotManager.Instance.equippedWeaponData = dataList;
        WeaponSlotManager.Instance.equippedWeaponLevels = levelList;
        WeaponSlotManager.Instance.SpawnEquippedWeapons();

        Debug.Log($"装備反映完了：{equipped.Count}個");
    }

    public bool UpgradeWeapon(string itemId)
    {
        InventoryItem item = GetItemById(itemId);
        if (item == null) return false;

        if (item.level >= 5)
        {
            Debug.Log("最大レベルです");
            return false;
        }

        WeaponLevelData nextLvData =
            item.weaponData.GetLevelData(item.level + 1);
        int cost = nextLvData.upgradeCost;

        if (GameManager.Instance == null) return false;
        bool paid = GameManager.Instance.SpendGold(cost);
        if (!paid)
        {
            Debug.Log("ゴールドが足りません");
            return false;
        }

        item.level++;
        Debug.Log($"強化成功！{item.GetDisplayName()} (-{cost}G)");
        return true;
    }

    public void ClearInventory()
    {
        weaponInventory.Clear();
        Debug.Log("インベントリクリア");
    }

    public (int gold, int shards) DecomposeWeapon(string itemId)
    {
        InventoryItem item = GetItemById(itemId);
        if (item == null) return (0, 0);

        if (item.isEquipped)
        {
            Debug.Log("装備中の武器は分解できません！");
            return (0, 0);
        }

        int gold   = GetDecomposeGold(item.level);
        int shards = GetDecomposeShards(item.level);

        weaponInventory.Remove(item);

        if (GameManager.Instance != null)
            GameManager.Instance.AddGold(gold);
        if (GameManager.Instance != null)
            GameManager.Instance.skillPoints += shards;

        Debug.Log($"分解：{item.GetDisplayName()} → Gold+{gold} かけら+{shards}");
        return (gold, shards);
    }

    int GetDecomposeGold(int level)
    {
        switch (level)
        {
            case 1: return 50;
            case 2: return 120;
            case 3: return 250;
            case 4: return 450;
            case 5: return 700;
            default: return 50;
        }
    }

    int GetDecomposeShards(int level)
    {
        switch (level)
        {
            case 1: return 1;
            case 2: return 3;
            case 3: return 6;
            case 4: return 10;
            case 5: return 15;
            default: return 1;
        }
    }

    // ===== スキル関連 =====

    public SkillInventoryItem AddSkill(SkillData data)
    {
        SkillInventoryItem item = new SkillInventoryItem(data);
        skillInventory.Add(item);
        Debug.Log($"スキル追加：{data.skillName}");
        return item;
    }

    public SkillInventoryItem GetSkillById(string id)
    {
        return skillInventory.Find(i => i.uniqueId == id);
    }

    public bool ToggleSkillEquip(string itemId)
{
    SkillInventoryItem item = GetSkillById(itemId);
    if (item == null) return false;

    if (item.isEquipped)
    {
        // 外す → コストチェック不要
        item.isEquipped = false;
        Debug.Log($"{item.GetDisplayName()} を外した");
        return true;
    }
    else
    {
        // つける → コストチェック
        int currentCost = GetTotalEquippedSkillCost();
        int addCost = item.skillData != null
            ? item.skillData.skillCost : 0;
        int maxCost = GameManager.Instance != null
            ? GameManager.Instance.maxSkillCost : 40;

        if (currentCost + addCost > maxCost)
        {
            Debug.Log($"コスト超過！" +
                      $"現在:{currentCost} " +
                      $"追加:{addCost} " +
                      $"上限:{maxCost}");
            return false;
        }

        item.isEquipped = true;
        // ★ 装備した順を覚える（いちばん後ろ＝右に並ぶ）
        int last = 0;
        foreach (SkillInventoryItem s in skillInventory)
            if (s.isEquipped && s != item) last = Mathf.Max(last, s.equipOrder);
        item.equipOrder = last + 1;
        Debug.Log($"{item.GetDisplayName()} を装備（コスト+{addCost}）");
        return true;
    }
}

// 現在装備中スキルの合計コストを返す
public int GetTotalEquippedSkillCost()
{
    int total = 0;
    foreach (SkillInventoryItem item in skillInventory)
    {
        if (!item.isEquipped) continue;
        if (item.skillData == null) continue;
        total += item.skillData.skillCost;
    }
    return total;
}

    // スキルのお気に入りをトグル
public void ToggleSkillFavorite(string itemId)
{
    SkillInventoryItem item = GetSkillById(itemId);
    if (item == null) return;
    item.isFavorite = !item.isFavorite;
    Debug.Log($"{item.GetDisplayName()} お気に入り：{item.isFavorite}");
}

// スキルのロックをトグル
public void ToggleSkillLock(string itemId)
{
    SkillInventoryItem item = GetSkillById(itemId);
    if (item == null) return;
    item.isLocked = !item.isLocked;
    Debug.Log($"{item.GetDisplayName()} ロック：{item.isLocked}");
}

// アクセサリのお気に入りをトグル
public void ToggleAccessoryFavorite(string itemId)
{
    AccessoryInventoryItem item = GetAccessoryById(itemId);
    if (item == null) return;
    item.isFavorite = !item.isFavorite;
    Debug.Log($"{item.GetDisplayName()} お気に入り：{item.isFavorite}");
}

// アクセサリのロックをトグル
public void ToggleAccessoryLock(string itemId)
{
    AccessoryInventoryItem item = GetAccessoryById(itemId);
    if (item == null) return;
    item.isLocked = !item.isLocked;
    Debug.Log($"{item.GetDisplayName()} ロック：{item.isLocked}");
}

// クイック装備用：お気に入りのスキルリストを返す
public List<SkillInventoryItem> GetFavoriteSkills()
{
    return skillInventory.FindAll(i => i.isFavorite);
}

// クイック装備用：お気に入りのアクセサリリストを返す
public List<AccessoryInventoryItem> GetFavoriteAccessories()
{
    return accessoryInventory.FindAll(i => i.isFavorite);
}

    // ===== アクセサリ関連 =====

    public AccessoryInventoryItem AddAccessory(AccessoryData data)
    {
        AccessoryInventoryItem item =
            new AccessoryInventoryItem(data);
        accessoryInventory.Add(item);
        Debug.Log($"アクセサリ追加：{data.accessoryName}");
        return item;
    }

    public AccessoryInventoryItem GetAccessoryById(string id)
    {
        return accessoryInventory.Find(i => i.uniqueId == id);
    }

    public bool ToggleAccessoryEquip(string itemId)
{
    AccessoryInventoryItem item = GetAccessoryById(itemId);
    if (item == null) return false;

    if (item.isEquipped)
    {
        // 外す
        item.isEquipped = false;
        Debug.Log($"{item.GetDisplayName()} を外した");
        return true;
    }
    else
    {
        // つける → 上限チェック
        int count = accessoryInventory
            .FindAll(i => i.isEquipped).Count;
        int maxSlots = GameManager.Instance != null
            ? GameManager.Instance.maxAccessorySlots : 3;

        if (count >= maxSlots)
        {
            Debug.Log("アクセサリはこれ以上装備できません！");
            return false;
        }

        item.isEquipped = true;
        Debug.Log($"{item.GetDisplayName()} を装備した");
        return true;
    }
}

    public void ClearAllInventory()
    {
        weaponInventory.Clear();
        skillInventory.Clear();
        accessoryInventory.Clear();
    }
// ==========================================
    // スキル強化
    // ==========================================

    // スキルをレベルアップする
    // 成功したらtrue、失敗したらfalseを返す
    public bool UpgradeSkill(string itemId)
    {
        // IDからアイテムを探す
        SkillInventoryItem item = GetSkillItemById(itemId);
        if (item == null)
        {
            Debug.Log("スキルが見つかりません");
            return false;
        }

        // すでにLv5なら強化不可
        if (item.level >= 5)
        {
            Debug.Log("すでに最大レベルです！");
            return false;
        }

        // 次のレベルの強化費用を確認
        int nextLevel = item.level + 1;
        SkillLevelData nextLvData =
            item.skillData.GetLevelData(nextLevel);

        if (nextLvData == null)
        {
            Debug.Log("レベルデータがありません");
            return false;
        }

        // ゴールドが足りるか確認して消費
        if (!GameManager.Instance.SpendGold(nextLvData.upgradeCost))
        {
            Debug.Log($"ゴールドが足りない！ 必要:{nextLvData.upgradeCost}G");
            return false;
        }

        // レベルアップ！
        item.level++;
        Debug.Log($"✨ {item.skillData.skillName} Lv{item.level - 1}→Lv{item.level} 強化！");
        return true;
    }

    // IDからスキルアイテムを探す
    public SkillInventoryItem GetSkillItemById(string itemId)
    {
        foreach (SkillInventoryItem item in skillInventory)
        {
            if (item.uniqueId == itemId)
                return item;
        }
        return null;
    }

    // ==========================================
    // アクセサリ強化
    // ==========================================

    // アクセサリをレベルアップする
    // 成功したらtrue、失敗したらfalseを返す
    public bool UpgradeAccessory(string itemId)
    {
        // IDからアイテムを探す
        AccessoryInventoryItem item = GetAccessoryItemById(itemId);
        if (item == null)
        {
            Debug.Log("アクセサリが見つかりません");
            return false;
        }

        // すでにLv5なら強化不可
        if (item.level >= 5)
        {
            Debug.Log("すでに最大レベルです！");
            return false;
        }

        // 次のレベルの強化費用を確認
        int nextLevel = item.level + 1;
        AccessoryLevelData nextLvData =
            item.accessoryData.GetLevelData(nextLevel);

        if (nextLvData == null)
        {
            Debug.Log("レベルデータがありません");
            return false;
        }

        // ゴールドが足りるか確認して消費
        if (!GameManager.Instance.SpendGold(nextLvData.upgradeCost))
        {
            Debug.Log($"ゴールドが足りない！ 必要:{nextLvData.upgradeCost}G");
            return false;
        }

        // レベルアップ！
        item.level++;
        Debug.Log($"✨ {item.accessoryData.accessoryName} Lv{item.level - 1}→Lv{item.level} 強化！");
        return true;
    }

    // IDからアクセサリアイテムを探す
    public AccessoryInventoryItem GetAccessoryItemById(string itemId)
    {
        foreach (AccessoryInventoryItem item in accessoryInventory)
        {
            if (item.uniqueId == itemId)
                return item;
        }
        return null;
    }

}