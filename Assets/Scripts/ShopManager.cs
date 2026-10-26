using UnityEngine;
using System.Collections.Generic;
using System.Linq;

// ショップのロジックを管理するシングルトン
// 在庫の生成・購入・予約・更新を担当する
// （UIは別のスクリプトが担当する）
public class ShopManager : MonoBehaviour
{
    public static ShopManager Instance;

    [Header("=== 商品プール（抽選候補）===")]
    [Tooltip("ショップに並ぶ可能性のある武器一覧\n" +
             "とりあえず全武器を入れておく")]
    public List<WeaponData> weaponPool = new List<WeaponData>();

    [Tooltip("ショップに並ぶ可能性のあるアクセサリ一覧")]
    public List<AccessoryData> accessoryPool =
        new List<AccessoryData>();

    [Tooltip("ショップに並ぶ可能性のあるスキル一覧")]
    public List<SkillData> skillPool = new List<SkillData>();

    [Header("=== スロット数設定 ===")]
    [Tooltip("武器スロットの最大数（死神コインで解放される上限）")]
    public int maxWeaponSlots = 4;

    [Tooltip("アクセサリスロットの最大数")]
    public int maxAccessorySlots = 4;

    [Tooltip("スキルスロットの最大数")]
    public int maxSkillSlots = 4;

    [Header("=== 現在解放されているスロット数 ===")]
    [Tooltip("今解放されている武器スロット数（初期2）\n" +
             "死神コインで増やす")]
    public int unlockedWeaponSlots = 2;

    [Tooltip("今解放されているアクセサリスロット数（初期0）")]
    public int unlockedAccessorySlots = 0;

    [Tooltip("今解放されているスキルスロット数（初期0）")]
    public int unlockedSkillSlots = 0;

    [Header("=== 予約枠設定 ===")]
    [Tooltip("予約できる枠の最大数（死神コインで解放される上限）")]
    public int maxReserveSlots = 3;

    [Tooltip("今解放されている予約枠数（初期1）")]
    public int unlockedReserveSlots = 1;

    [Header("=== 手動更新のコスト ===")]
    [Tooltip("更新ボタンを押したときに消費するゴールド")]
    public int refreshCost = 100;

    // ─── 現在の在庫 ───
    // 種類ごとに分けて管理する
    private List<ShopItemEntry> weaponStock =
        new List<ShopItemEntry>();
    private List<ShopItemEntry> accessoryStock =
        new List<ShopItemEntry>();
    private List<ShopItemEntry> skillStock =
        new List<ShopItemEntry>();

    // 外から読めるプロパティ
    public List<ShopItemEntry> WeaponStock => weaponStock;
    public List<ShopItemEntry> AccessoryStock => accessoryStock;
    public List<ShopItemEntry> SkillStock => skillStock;

    // 在庫が更新されたことをUIに知らせるイベント
    public System.Action OnShopUpdated;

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
        // 初回の在庫を生成する（在庫が空の場合のみ）
        if (weaponStock.Count == 0 &&
            accessoryStock.Count == 0 &&
            skillStock.Count == 0)
        {
            RefreshShop(forceRefresh: true);
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ショップの在庫を更新する
    //
    // forceRefresh = true  → 予約を無視して全部更新（初回など）
    // forceRefresh = false → 予約されたものは残して更新
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public void RefreshShop(bool forceRefresh = false)
    {
        // 各種類ごとに在庫を更新する
        weaponStock = RefreshStock(
            weaponStock,
            unlockedWeaponSlots,
            forceRefresh,
            GenerateWeaponEntry);

        accessoryStock = RefreshStock(
            accessoryStock,
            unlockedAccessorySlots,
            forceRefresh,
            GenerateAccessoryEntry);

        skillStock = RefreshStock(
            skillStock,
            unlockedSkillSlots,
            forceRefresh,
            GenerateSkillEntry);

        Debug.Log($"🏪 ショップ更新！ " +
                  $"武器{weaponStock.Count} " +
                  $"アクセ{accessoryStock.Count} " +
                  $"スキル{skillStock.Count}");

        // UIに更新を通知する
        OnShopUpdated?.Invoke();
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 1種類分の在庫を更新するヘルパー
    //
    // 予約されたアイテムは残し、それ以外を新しく抽選する
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    List<ShopItemEntry> RefreshStock(
        List<ShopItemEntry> oldStock,
        int slotCount,
        bool forceRefresh,
        System.Func<ShopItemEntry> generator)
    {
        List<ShopItemEntry> newStock = new List<ShopItemEntry>();

        // ① 予約されたアイテムを引き継ぐ（forceRefresh時は無視）
        if (!forceRefresh)
        {
            foreach (ShopItemEntry entry in oldStock)
            {
                if (entry.isReserved && !entry.isSoldOut)
                    newStock.Add(entry);
            }
        }

        // ② 残りのスロットを新しい抽選で埋める
        int remaining = slotCount - newStock.Count;
        for (int i = 0; i < remaining; i++)
        {
            ShopItemEntry entry = generator();
            if (entry != null)
                newStock.Add(entry);
        }

        return newStock;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 武器の商品を1つ抽選して生成する
    //
    // ★ 今はランダム抽選。
    //   後でレア度確率や図鑑連動を追加する場合は
    //   このメソッドを書き換えればよい
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ShopItemEntry GenerateWeaponEntry()
    {
        weaponPool.RemoveAll(RetiredContent.IsRetired);   // ★ 今は使わない武器は並べない（2026-10-23）
        if (weaponPool.Count == 0) return null;

        WeaponData data =
            weaponPool[Random.Range(0, weaponPool.Count)];

        int price = data.shopPrice > 0
            ? data.shopPrice : 100; // 未設定なら100

        return ShopItemEntry.CreateWeapon(data, price);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // アクセサリの商品を1つ抽選して生成する
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ShopItemEntry GenerateAccessoryEntry()
    {
        if (accessoryPool.Count == 0) return null;

        AccessoryData data =
            accessoryPool[Random.Range(0, accessoryPool.Count)];

        int price = data.shopPrice > 0
            ? data.shopPrice : 100;

        return ShopItemEntry.CreateAccessory(data, price);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // スキルの商品を1つ抽選して生成する
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ShopItemEntry GenerateSkillEntry()
    {
        skillPool.RemoveAll(RetiredContent.IsRetired);    // ★ 仮のスキルは並べない（2026-10-23）
        if (skillPool.Count == 0) return null;

        SkillData data =
            skillPool[Random.Range(0, skillPool.Count)];

        int price = data.shopPrice > 0
            ? data.shopPrice : 5; // スキルは安め

        return ShopItemEntry.CreateSkill(data, price);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ステージクリア時に呼ばれる自動更新
    // （予約は残す）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public void OnStageClear()
    {
        RefreshShop(forceRefresh: false);
        Debug.Log("🏪 ステージクリア → ショップ自動更新");
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 更新ボタンを押したときの手動更新
    // （ゴールドを消費する。予約は残す）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public bool ManualRefresh()
    {
        if (GameManager.Instance == null) return false;

        // ゴールドが足りるかチェック
        if (!GameManager.Instance.SpendGold(refreshCost))
        {
            Debug.Log($"🏪 更新に必要なゴールドが足りません！" +
                      $"（必要:{refreshCost}）");
            return false;
        }

        RefreshShop(forceRefresh: false);
        Debug.Log($"🏪 手動更新！ ゴールド-{refreshCost}");
        return true;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 商品を購入する
    //
    // 成功したら true、失敗（通貨不足など）なら false を返す
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public bool PurchaseItem(ShopItemEntry entry)
    {
        if (entry == null || entry.isSoldOut) return false;
        if (GameManager.Instance == null) return false;
        if (InventoryManager.Instance == null) return false;

        // ① 通貨が足りるかチェックして支払う
        if (entry.UsesGold())
        {
            // 武器・アクセサリ → ゴールドで購入
            if (!GameManager.Instance.SpendGold(entry.price))
            {
                Debug.Log("🏪 ゴールドが足りません！");
                return false;
            }
        }
        else
        {
            // スキル → スキルのかけらで購入
            if (GameManager.Instance.skillPoints < entry.price)
            {
                Debug.Log("🏪 スキルのかけらが足りません！");
                return false;
            }
            GameManager.Instance.skillPoints -= entry.price;
        }

        // ② インベントリにアイテムを追加する
        switch (entry.itemType)
        {
            case ShopItemEntry.ShopItemType.Weapon:
                InventoryManager.Instance.AddWeapon(
                    entry.weaponData, 1);
                break;
            case ShopItemEntry.ShopItemType.Accessory:
                InventoryManager.Instance.AddAccessory(
                    entry.accessoryData);
                break;
            case ShopItemEntry.ShopItemType.Skill:
                InventoryManager.Instance.AddSkill(
                    entry.skillData);
                break;
        }

        // ③ 売り切れにする＆予約も解除する
        entry.isSoldOut  = true;
        entry.isReserved = false;

        // ★ 手に入れた演出（戦闘でのドロップと同じ見た目）
        NotifyGain(entry);

        Debug.Log($"🏪 購入成功！ {entry.GetItemName()} " +
                  $"（{entry.price}）");

        OnShopUpdated?.Invoke();
        Sound.Play(Sound.UiBuy);   // ★ 2026-10-26
        return true;
    }

    // 買ったものを「手に入れた！」で知らせる
    void NotifyGain(ShopItemEntry entry)
    {
        switch (entry.itemType)
        {
            case ShopItemEntry.ShopItemType.Weapon:
                if (entry.weaponData != null)
                    SkillBannerUI.ShowGain(entry.weaponData.weaponName,
                        entry.weaponData.iconSprite,
                        (int)entry.weaponData.rarity, "武器");
                break;
            case ShopItemEntry.ShopItemType.Accessory:
                if (entry.accessoryData != null)
                    SkillBannerUI.ShowGain(entry.accessoryData.accessoryName,
                        entry.accessoryData.iconSprite,
                        entry.accessoryData.rarity, "アクセサリ");
                break;
            case ShopItemEntry.ShopItemType.Skill:
                if (entry.skillData != null)
                    SkillBannerUI.ShowGain(entry.skillData.skillName,
                        entry.skillData.iconSprite,
                        entry.skillData.rarity, "スキル");
                break;
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 商品を予約する / 予約を解除する
    //
    // 予約すると、次の更新でそのアイテムは残る
    // 予約枠には上限がある
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public bool ToggleReserve(ShopItemEntry entry)
    {
        if (entry == null || entry.isSoldOut) return false;

        // すでに予約済みなら → 予約解除
        if (entry.isReserved)
        {
            entry.isReserved = false;
            Debug.Log($"🏪 予約解除：{entry.GetItemName()}");
            OnShopUpdated?.Invoke();
            return true;
        }

        // 新しく予約する → 予約枠が空いているかチェック
        int currentReserved = GetReservedCount();
        if (currentReserved >= unlockedReserveSlots)
        {
            Debug.Log($"🏪 予約枠がいっぱいです！" +
                      $"（{unlockedReserveSlots}枠）");
            return false;
        }

        entry.isReserved = true;
        Debug.Log($"🏪 予約：{entry.GetItemName()}");
        OnShopUpdated?.Invoke();
        return true;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 現在の予約数を数える（全種類合計）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public int GetReservedCount()
    {
        int count = 0;
        count += weaponStock.Count(e => e.isReserved);
        count += accessoryStock.Count(e => e.isReserved);
        count += skillStock.Count(e => e.isReserved);
        return count;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 死神コインでスロットを1つ解放する
    // （後で死神コインショップから呼ばれる）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public void UnlockWeaponSlot()
    {
        if (unlockedWeaponSlots < maxWeaponSlots)
        {
            unlockedWeaponSlots++;
            RefreshShop(forceRefresh: false);
        }
    }

    public void UnlockAccessorySlot()
    {
        if (unlockedAccessorySlots < maxAccessorySlots)
        {
            unlockedAccessorySlots++;
            RefreshShop(forceRefresh: false);
        }
    }

    public void UnlockSkillSlot()
    {
        if (unlockedSkillSlots < maxSkillSlots)
        {
            unlockedSkillSlots++;
            RefreshShop(forceRefresh: false);
        }
    }

    public void UnlockReserveSlot()
    {
        if (unlockedReserveSlots < maxReserveSlots)
            unlockedReserveSlots++;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // セーブデータから在庫を復元する
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public void LoadFromSaveData(ShopSaveData saveData)
    {
        if (saveData == null) return;

        // 解放スロット数を復元
        unlockedWeaponSlots    = saveData.unlockedWeaponSlots;
        unlockedAccessorySlots = saveData.unlockedAccessorySlots;
        unlockedSkillSlots     = saveData.unlockedSkillSlots;
        unlockedReserveSlots   = saveData.unlockedReserveSlots;

        // 在庫を復元
        weaponStock =
            RestoreStock(saveData.weaponStock,
                         ShopItemEntry.ShopItemType.Weapon);
        accessoryStock =
            RestoreStock(saveData.accessoryStock,
                         ShopItemEntry.ShopItemType.Accessory);
        skillStock =
            RestoreStock(saveData.skillStock,
                         ShopItemEntry.ShopItemType.Skill);

        Debug.Log("🏪 ショップをセーブデータから復元しました");

        OnShopUpdated?.Invoke();
    }

    // 保存された在庫リストから ShopItemEntry を復元する
    List<ShopItemEntry> RestoreStock(
        List<ShopEntrySaveData> savedList,
        ShopItemEntry.ShopItemType type)
    {
        List<ShopItemEntry> result = new List<ShopItemEntry>();
        if (savedList == null) return result;

        foreach (ShopEntrySaveData saved in savedList)
        {
            ShopItemEntry entry = null;

            // アイテム名から元のデータを探す
            if (type == ShopItemEntry.ShopItemType.Weapon)
            {
                WeaponData data = weaponPool.Find(
                    w => w != null &&
                         w.weaponName == saved.itemName);
                if (data != null)
                    entry = ShopItemEntry.CreateWeapon(
                        data, saved.price);
            }
            else if (type == ShopItemEntry.ShopItemType.Accessory)
            {
                AccessoryData data = accessoryPool.Find(
                    a => a != null &&
                         a.accessoryName == saved.itemName);
                if (data != null)
                    entry = ShopItemEntry.CreateAccessory(
                        data, saved.price);
            }
            else // Skill
            {
                SkillData data = skillPool.Find(
                    s => s != null &&
                         s.skillName == saved.itemName);
                if (data != null)
                    entry = ShopItemEntry.CreateSkill(
                        data, saved.price);
            }

            if (entry != null)
            {
                entry.isSoldOut  = saved.isSoldOut;
                entry.isReserved = saved.isReserved;
                result.Add(entry);
            }
        }

        return result;
    }
}