using UnityEngine;
using System.Collections.Generic;
using System.Linq;

// ショップのロジックを管理するシングルトン
// 在庫の生成・購入・予約・更新を担当する
// （UIは別のスクリプトが担当する）
public class ShopManager : MonoBehaviour
{
    public static ShopManager Instance;

    // ★ 2026-10-28：並ぶ物は「倒したことのある敵」が持つ武器・スキル・アクセサリ（更新のたびに下の一覧を作り直す）。
    //   レア度が高いほど並びにくい。死神ショップの「ショップのレベルアップ」で、高いレア度が並びやすくなる
    [Header("=== 商品プール（抽選候補。更新のたびに、倒した敵の持ち物から作り直す）===")]
    [Tooltip("ショップに並ぶ可能性のある武器一覧（自動）")]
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

    // ★ 2026-10-28：はじめから並ぶ棚の数（アクセサリ・スキルも並ぶように）
    public const int BaseWeaponSlots = 2, BaseAccessorySlots = 2, BaseSkillSlots = 2;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            ApplyBaseSlots();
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
        BuildPoolsFromDefeated();
        picked.Clear();
        if (!forceRefresh)
            foreach (ShopItemEntry e in weaponStock.Concat(accessoryStock).Concat(skillStock))
                if (e.isReserved && !e.isSoldOut) picked.Add(ItemOf(e));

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
    // ★ 2026-10-28：並ぶ候補を、倒したことのある敵の持ち物から作る
    //   武器：使っている武器（奪うと手に入る物）と落とす武器。スキル：使うスキルと落とすスキル。アクセサリ：身に付けている物
    //   プレイヤーが手に入れられない物（敵用の武器・使わない試作）は並べない
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void BuildPoolsFromDefeated()
    {
        if (EncyclopediaDatabase.Enemies.Count == 0) EncyclopediaDatabase.Build();
        List<WeaponData> w = new List<WeaponData>();
        List<SkillData> sk = new List<SkillData>();
        List<AccessoryData> ac = new List<AccessoryData>();
        foreach (EncyclopediaDatabase.EnemyEntry e in EncyclopediaDatabase.Enemies)
        {
            if (e == null || EncyclopediaDatabase.GetKills(e) <= 0) continue;
            foreach (WeaponData u in e.useWeapons)
                AddOnce(w, u != null && u.stealResult != null ? u.stealResult : u);
            foreach (WeaponData d in e.dropWeapons) AddOnce(w, d != null && d.stealResult != null ? d.stealResult : d);
            foreach (SkillData k in e.useSkills) AddOnce(sk, k);
            foreach (SkillData k in e.dropSkills) AddOnce(sk, k);
            if (e.controller != null) AddOnce(ac, e.controller.heldAccessory);
        }
        w.RemoveAll(x => RetiredContent.IsRetired(x) || !EncyclopediaDatabase.ShowInCodex(x));
        sk.RemoveAll(RetiredContent.IsRetired);
        weaponPool = w;
        skillPool = sk;
        accessoryPool = ac;
    }

    static void AddOnce<T>(List<T> list, T item) where T : Object
    {
        if (item != null && !list.Contains(item)) list.Add(item);
    }

    // ━━━ レア度で並びやすさを変える ━━━
    // 並びやすさ ＝ 下がり方 ^ レア度（0＝いちばん低い）。下がり方はショップのレベルで上がる
    //   Lv0：0.35（R は C の 35%、SR は 12%、SSR は 4%）… Lv5：0.85（ほぼ同じくらい並ぶ）
    public static int ShopLevel =>
        Mathf.Max(0, Mathf.RoundToInt(DeathShopManager.SumEffect(DeathShopItemData.EffectType.ShopLevelUp)));
    public static float RarityFalloff => Mathf.Min(0.9f, 0.35f + 0.1f * ShopLevel);
    public static float RarityWeight(int tier) => Mathf.Pow(RarityFalloff, Mathf.Max(0, tier));

    // 今回の更新で並べた物（同じ物を2つ並べない）
    readonly HashSet<Object> picked = new HashSet<Object>();

    static Object ItemOf(ShopItemEntry e) =>
        e.weaponData != null ? (Object)e.weaponData : e.accessoryData != null ? (Object)e.accessoryData : e.skillData;

    T PickWeighted<T>(List<T> pool, System.Func<T, int> tier) where T : Object
    {
        List<T> cands = pool.Where(x => x != null && !picked.Contains(x)).ToList();
        if (cands.Count == 0) return null;
        float total = 0f;
        foreach (T c in cands) total += RarityWeight(tier(c));
        float r = Random.value * total;
        foreach (T c in cands)
        {
            r -= RarityWeight(tier(c));
            if (r <= 0f) { picked.Add(c); return c; }
        }
        picked.Add(cands[cands.Count - 1]);
        return cands[cands.Count - 1];
    }

    // 武器の商品を1つ抽選して生成する
    ShopItemEntry GenerateWeaponEntry()
    {
        WeaponData data = PickWeighted(weaponPool, x => (int)x.rarity);
        if (data == null) return null;
        return ShopItemEntry.CreateWeapon(data, WeaponPrice(data));
    }

    // アクセサリの商品を1つ抽選して生成する
    ShopItemEntry GenerateAccessoryEntry()
    {
        AccessoryData data = PickWeighted(accessoryPool, x => x.rarity);
        if (data == null) return null;
        return ShopItemEntry.CreateAccessory(data, AccessoryPrice(data));
    }

    // ★ 2026-10-29：武器の値段を上げた（前は未設定なら100G）。レア度で決める（武器のデータに値段があればそれ）
    static readonly int[] WeaponPrices = { 800, 2000, 5000, 12000, 30000 };   // C・R・SR・SSR・UR
    public static int WeaponPrice(WeaponData w)
    {
        if (w == null) return 0;
        int r = Mathf.Clamp((int)w.rarity, 0, WeaponPrices.Length - 1);
        return Mathf.Max(w.shopPrice, WeaponPrices[r]);
    }

    // ★ 2026-10-29：アクセサリは死神コインで買う。レア度で決める
    static readonly int[] AccessoryPrices = { 15, 30, 60, 120, 240 };
    public static int AccessoryPrice(AccessoryData a)
    {
        if (a == null) return 0;
        return AccessoryPrices[Mathf.Clamp(a.rarity, 0, AccessoryPrices.Length - 1)];
    }

    // スキルの商品を1つ抽選して生成する
    ShopItemEntry GenerateSkillEntry()
    {
        SkillData data = PickWeighted(skillPool, x => x.rarity);
        if (data == null) return null;
        int price = data.shopPrice > 0 ? data.shopPrice : 5; // スキルは安め
        return ShopItemEntry.CreateSkill(data, price);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ステージクリア時に呼ばれる自動更新
    // （予約は残す）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public void OnStageClear()
    {
        RefreshShop(forceRefresh: false);
        ShopSheets.SetArrival(true);   // ★ 2026-11-26 ホームの店のボタンに「入荷」の印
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
    // ★ 2026-12-07 いま買った物（持ち物の 1 つ）。店の「装備 ＞」がこの物を選んだ装備の画面を開く
    public object LastBought { get; private set; }

    public bool PurchaseItem(ShopItemEntry entry)
    {
        if (entry == null || entry.isSoldOut) return false;
        if (GameManager.Instance == null) return false;
        if (InventoryManager.Instance == null) return false;

        // ① 通貨が足りるかチェックして支払う
        if (entry.PayWith == ShopItemEntry.Currency.Gold)
        {
            // 武器 → ゴールドで購入
            if (!GameManager.Instance.SpendGold(entry.price))
            {
                Debug.Log("🏪 ゴールドが足りません！");
                return false;
            }
        }
        else if (entry.PayWith == ShopItemEntry.Currency.DeathCoin)
        {
            // ★ 2026-10-29 アクセサリ → 死神コインで購入
            if (GameManager.Instance.deathCoins < entry.price)
            {
                Debug.Log("🏪 死神コインが足りません！");
                return false;
            }
            GameManager.Instance.deathCoins -= entry.price;
            GameManager.Instance.onCurrencyChanged?.Invoke();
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
        LastBought = null;
        switch (entry.itemType)
        {
            case ShopItemEntry.ShopItemType.Weapon:
                LastBought = InventoryManager.Instance.AddWeapon(
                    entry.weaponData, 1);
                break;
            case ShopItemEntry.ShopItemType.Accessory:
                LastBought = InventoryManager.Instance.AddAccessory(
                    entry.accessoryData);
                break;
            case ShopItemEntry.ShopItemType.Skill:
                LastBought = InventoryManager.Instance.AddSkill(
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
        ApplyBaseSlots();   // ★ 2026-10-28 前のセーブ（アクセサリ・スキルが0）でも、はじめの数は並ぶ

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

        // ★ 2026-10-29：値段の決まりを変えたので、前のセーブの棚も今の値段に直す
        foreach (ShopItemEntry e in weaponStock) if (e != null && e.weaponData != null) e.price = WeaponPrice(e.weaponData);
        foreach (ShopItemEntry e in accessoryStock) if (e != null && e.accessoryData != null) e.price = AccessoryPrice(e.accessoryData);

        Debug.Log("🏪 ショップをセーブデータから復元しました");

        OnShopUpdated?.Invoke();
    }

    // はじめから並ぶ棚の数より少なければ、そこまで増やす
    void ApplyBaseSlots()
    {
        unlockedWeaponSlots    = Mathf.Clamp(Mathf.Max(unlockedWeaponSlots, BaseWeaponSlots), 0, Mathf.Max(maxWeaponSlots, BaseWeaponSlots));
        unlockedAccessorySlots = Mathf.Clamp(Mathf.Max(unlockedAccessorySlots, BaseAccessorySlots), 0, Mathf.Max(maxAccessorySlots, BaseAccessorySlots));
        unlockedSkillSlots     = Mathf.Clamp(Mathf.Max(unlockedSkillSlots, BaseSkillSlots), 0, Mathf.Max(maxSkillSlots, BaseSkillSlots));
    }

    // ★ 2026-10-28：在庫の復元は、候補の一覧（倒した敵で変わる）ではなく、すべてのデータから名前で探す
    static WeaponData[] allWeapons;
    static AccessoryData[] allAccessories;
    static SkillData[] allSkills;

    // 保存された在庫リストから ShopItemEntry を復元する
    List<ShopItemEntry> RestoreStock(
        List<ShopEntrySaveData> savedList,
        ShopItemEntry.ShopItemType type)
    {
        List<ShopItemEntry> result = new List<ShopItemEntry>();
        if (savedList == null) return result;
        if (allWeapons == null) allWeapons = Resources.LoadAll<WeaponData>("");
        if (allAccessories == null) allAccessories = Resources.LoadAll<AccessoryData>("");
        if (allSkills == null) allSkills = Resources.LoadAll<SkillData>("");

        foreach (ShopEntrySaveData saved in savedList)
        {
            ShopItemEntry entry = null;

            // アイテム名から元のデータを探す
            if (type == ShopItemEntry.ShopItemType.Weapon)
            {
                WeaponData data = System.Array.Find(allWeapons,
                    w => w != null && EncyclopediaDatabase.ShowInCodex(w) &&
                         w.weaponName == saved.itemName);
                if (data != null)
                    entry = ShopItemEntry.CreateWeapon(
                        data, saved.price);
            }
            else if (type == ShopItemEntry.ShopItemType.Accessory)
            {
                AccessoryData data = System.Array.Find(allAccessories,
                    a => a != null &&
                         a.accessoryName == saved.itemName);
                if (data != null)
                    entry = ShopItemEntry.CreateAccessory(
                        data, saved.price);
            }
            else // Skill
            {
                SkillData data = System.Array.Find(allSkills,
                    s => s != null &&
                         s.skillName == RetiredContent.CurrentSkillName(saved.itemName));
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