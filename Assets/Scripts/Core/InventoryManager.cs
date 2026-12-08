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
    public bool isNew;   // ★ 2026-12-07 手に入れてから、装備の画面でまだ見ていない（札に NEW・一覧の先頭）
    // （2026-11-04 狙う敵・敵を先に・防ぐだけ は武器のデータ（WeaponData）へ移した。プレイヤーは選ばない）
    // ★ 2026-11-01 刻印：この1本に付いている物（0＝メイン、1〜3＝サブ。null＝空か、まだ開いていない枠）。Engravings
    public UniqueEffect[] engravings = new UniqueEffect[Engravings.Slots];
    public bool engraveInit;   // 刻印を決めたか（false の古いセーブは、元のデータの刻印を引き継ぐ）
    public int engraveVer = Engravings.SaveVersion;   // ★ 2026-11-12 枠の並びの版（1＝メイン1＋サブ3、2＝メイン・便利・サブ3）。古い並びは Engravings.Migrate で移す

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
            if (data == null || RetiredContent.IsRetired(data)) continue;
            InventoryItem item = AddWeapon(data, 1);
            item.isFavorite = true;
        }

        // デバッグスキルを追加
        foreach (SkillData data in debugSkills)
        {
            if (data == null || RetiredContent.IsRetired(data)) continue;   // ★ 仮のスキルは持たせない（2026-10-23）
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
        item.isNew = true;   // ★ 2026-12-07 セーブの読み込みは、この後で保存した値に戻す
        weaponInventory.Add(item);
        Engravings.FillOpenSlots(item);   // ★ 2026-11-01 刻印をランダムで付ける（セーブの読み込みは、この後で上書きする）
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
            item.isEquipped = false; Sound.Play(Sound.UiUnequip, 0.8f);   // ★ 2026-10-26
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

            item.isEquipped = true; Sound.Play(Sound.UiEquip, 0.8f);   // ★ 2026-10-26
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

        List<List<UniqueEffect>> engraveList = new List<List<UniqueEffect>>();
        foreach (InventoryItem item in equipped)
        {
            Engravings.EnsureRolled(item);
            dataList.Add(item.weaponData);
            levelList.Add(item.level);
            engraveList.Add(Engravings.Effective(item));   // ★ 2026-11-01 この1本の刻印
        }

        WeaponSlotManager.Instance.equippedWeaponData = dataList;
        WeaponSlotManager.Instance.equippedWeaponLevels = levelList;
        WeaponSlotManager.Instance.equippedEngravings = engraveList;
        WeaponSlotManager.Instance.SpawnEquippedWeapons();

        Debug.Log($"装備反映完了：{equipped.Count}個");
    }

    // ★ 2026-10-22：合成でレベルを上げる（同じ物の重複＋ゴールド。足りない重複はかけらで）。Synthesis
    public bool UpgradeWeapon(string itemId)
    {
        InventoryItem item = GetItemById(itemId);
        if (item == null) return false;
        Synthesis.Plan plan = Synthesis.ForWeapon(item);
        if (!Synthesis.Pay(plan)) { Debug.Log("強化できません：" + plan.CopiesLine); return false; }
        item.level++;
        Engravings.FillOpenSlots(item);   // ★ 2026-11-01 強化で開いた枠にランダムで付ける
        Debug.Log($"合成で強化！{item.GetDisplayName()}（材料{plan.materials.Count}個・かけら{plan.shardCost}・{plan.gold}G）");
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
        Engravings.Salvage(item);   // ★ 2026-11-01 付いていた刻印のカケラ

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
        item.isNew = true;
        skillInventory.Add(item);
        SkillEngravings.FillOpenSlots(item);   // ★ 2026-11-13 紋をランダムで付ける（セーブの読み込みは、この後で上書きする）
        Debug.Log($"スキル追加：{data.skillName}");
        return item;
    }

    public SkillInventoryItem GetSkillById(string id)
    {
        return skillInventory.Find(i => i.uniqueId == id);
    }

    // ★ 2026-11-03 装備中のスキル2つの並び（equipOrder）を入れ替える（ステージのカードの並び）。装備の画面のドラッグから
    public bool SwapSkillOrder(string idA, string idB)
    {
        SkillInventoryItem a = GetSkillById(idA), b = GetSkillById(idB);
        if (a == null || b == null || a == b || !a.isEquipped || !b.isEquipped) return false;
        // 同じ番号が付いていた時（古い保存データ）は、今の並びで番号を振り直してから入れ替える
        List<SkillInventoryItem> eq = skillInventory.FindAll(i => i != null && i.isEquipped);
        eq.Sort((x, y) => x.equipOrder.CompareTo(y.equipOrder));
        for (int i = 0; i < eq.Count; i++) eq[i].equipOrder = i + 1;
        int t = a.equipOrder; a.equipOrder = b.equipOrder; b.equipOrder = t;
        Sound.Play(Sound.UiEquip, 0.8f);
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        return true;
    }

    public bool ToggleSkillEquip(string itemId)
{
    SkillInventoryItem item = GetSkillById(itemId);
    if (item == null) return false;

    if (item.isEquipped)
    {
        // 外す → コストチェック不要
        item.isEquipped = false; Sound.Play(Sound.UiUnequip, 0.8f);   // ★ 2026-10-26
        Debug.Log($"{item.GetDisplayName()} を外した");
        return true;
    }
    else
    {
        // つける → コストチェック
        int currentCost = GetTotalEquippedSkillCost();
        int addCost = SkillEngravings.CostOf(item);   // ★ 2026-11-13 突破・身軽でコストが下がる
        int maxCost = GameManager.SkillCostLimit;

        if (currentCost + addCost > maxCost)
        {
            Debug.Log($"コスト超過！" +
                      $"現在:{currentCost} " +
                      $"追加:{addCost} " +
                      $"上限:{maxCost}");
            return false;
        }

        item.isEquipped = true; Sound.Play(Sound.UiEquip, 0.8f);   // ★ 2026-10-26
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
// ★ 2026-12-08 上限を超えて付けているスキルを、最後に付けた物から外す（上限を下げた時の前のセーブ）。外した数
public int TrimSkillsToCostLimit()
{
    int max = GameManager.SkillCostLimit, n = 0;
    while (GetTotalEquippedSkillCost() > max)
    {
        SkillInventoryItem last = null;
        foreach (SkillInventoryItem s in skillInventory)
            if (s != null && s.isEquipped && (last == null || s.equipOrder > last.equipOrder)) last = s;
        if (last == null) break;
        last.isEquipped = false; n++;
    }
    return n;
}

public int GetTotalEquippedSkillCost()
{
    int total = 0;
    foreach (SkillInventoryItem item in skillInventory)
    {
        if (!item.isEquipped) continue;
        if (item.skillData == null) continue;
        total += SkillEngravings.CostOf(item);   // ★ 2026-11-13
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
        item.isNew = true;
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
        item.isEquipped = false; Sound.Play(Sound.UiUnequip, 0.8f);   // ★ 2026-10-26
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

        item.isEquipped = true; Sound.Play(Sound.UiEquip, 0.8f);   // ★ 2026-10-26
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
    // ★ 2026-10-22：合成でレベルを上げる（Synthesis）
    public bool UpgradeSkill(string itemId)
    {
        SkillInventoryItem item = GetSkillItemById(itemId);
        if (item == null) return false;
        Synthesis.Plan plan = Synthesis.ForSkill(item);
        if (!Synthesis.Pay(plan)) { Debug.Log("強化できません：" + plan.CopiesLine); return false; }
        item.level++;
        SkillEngravings.FillOpenSlots(item);   // ★ 2026-11-13 開いた枠に紋
        Debug.Log($"合成で強化！{item.skillData.skillName} Lv{item.level}");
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
    // ★ 2026-10-22：合成でレベルを上げる（Synthesis）
    public bool UpgradeAccessory(string itemId)
    {
        AccessoryInventoryItem item = GetAccessoryItemById(itemId);
        if (item == null) return false;
        Synthesis.Plan plan = Synthesis.ForAccessory(item);
        if (!Synthesis.Pay(plan)) { Debug.Log("強化できません：" + plan.CopiesLine); return false; }
        item.level++;
        Debug.Log($"合成で強化！{item.accessoryData.accessoryName} Lv{item.level}");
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