using UnityEngine;
using System.Collections.Generic;

// 死神コインショップのロジックを管理するシングルトン
// 購入項目の管理・購入処理・購入回数の記録を担当する
public class DeathShopManager : MonoBehaviour
{
    public static DeathShopManager Instance;

    [Header("=== 購入できる項目一覧 ===")]
    [Tooltip("死神コインショップに並べる項目\n" +
             "DeathShopItemDataをドラッグして設定する")]
    public List<DeathShopItemData> shopItems =
        new List<DeathShopItemData>();

    // 各項目を何回買ったかを記録する
    // キー：項目名、値：購入回数
    private Dictionary<string, int> purchaseCounts =
        new Dictionary<string, int>();

    // 購入されたことをUIに知らせるイベント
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

        LoadItemsFromResources();
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // Resources/DeathShopData にある項目を自動で取り込む
    //
    // Inspectorの一覧に入れ忘れると、項目を作っても店に並ばない。
    // シーンを開いたまま項目を足すと登録が消えることもあるので、
    // 置いてあるものは必ず拾うようにする。
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void LoadItemsFromResources()
    {
        DeathShopItemData[] found =
            Resources.LoadAll<DeathShopItemData>("DeathShopData");
        if (found == null || found.Length == 0) return;

        // 置いてある順はバラバラなので名前順にそろえる
        System.Array.Sort(found, (a, b) =>
            string.Compare(a.name, b.name, System.StringComparison.Ordinal));

        int added = 0;
        foreach (DeathShopItemData item in found)
        {
            if (item == null) continue;
            if (shopItems.Contains(item)) continue;

            // 同じ名前の項目が既にあるなら足さない（購入回数が混ざるため）
            bool duplicated = false;
            foreach (DeathShopItemData entry in shopItems)
                if (entry != null && entry.itemName == item.itemName)
                {
                    duplicated = true;
                    break;
                }
            if (duplicated) continue;

            shopItems.Add(item);
            added++;
        }

        if (added > 0)
            Debug.Log($"💀 死神ショップに{added}項目を自動追加しました");
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ある項目を今まで何回買ったか取得する
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public int GetPurchaseCount(DeathShopItemData item)
    {
        if (item == null) return 0;
        if (purchaseCounts.ContainsKey(item.itemName))
            return purchaseCounts[item.itemName];
        return 0;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ある項目の現在の価格を計算する
    // 購入回数が増えるほど価格が上がる
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public int GetCurrentPrice(DeathShopItemData item)
    {
        if (item == null) return 0;

        int count = GetPurchaseCount(item);

        // 基本価格 × (価格上昇率の購入回数乗)
        // 例：価格10、上昇率1.5、2回購入済み
        //     → 10 × 1.5 × 1.5 = 22.5 → 22
        float price = item.price *
            Mathf.Pow(item.priceGrowth, count);

        return Mathf.RoundToInt(price);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ある項目が売り切れ（上限到達）かどうか
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 2026-10-28：章で決まる上限（maxCountByChapter）
    //   今の章で買える回数。章が進むと増える（maxPurchaseCount より多くはならない）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public static int MaxCountNow(DeathShopItemData item)
    {
        if (item == null) return 0;
        int max = item.maxPurchaseCount > 0 ? item.maxPurchaseCount : int.MaxValue;
        int[] byChapter = item.maxCountByChapter;
        if (byChapter == null || byChapter.Length == 0) return max;
        int chapter = Mathf.Clamp(StoryProgress.ReachedChapter, 0, byChapter.Length - 1);
        return Mathf.Min(max, byChapter[chapter]);
    }

    // 今の章で買える分は買い終えた（売り切れではない。章が進むと買える）
    public bool IsChapterLocked(DeathShopItemData item)
    {
        if (item == null || IsSoldOut(item)) return false;
        return GetPurchaseCount(item) >= MaxCountNow(item);
    }

    // 次に買えるようになる章（その章に着く＝ひとつ前の章をクリア）。見つからなければ -1
    public int NextChapterFor(DeathShopItemData item)
    {
        if (item == null || item.maxCountByChapter == null) return -1;
        int count = GetPurchaseCount(item);
        int reached = StoryProgress.ReachedChapter;
        for (int c = reached + 1; c < item.maxCountByChapter.Length; c++)
            if (item.maxCountByChapter[c] > count) return c;
        return -1;
    }

    // ある効果を、買った分だけ足した合計（レベルの上限など、買った回数から決まる物）
    public static float SumEffect(DeathShopItemData.EffectType type)
    {
        if (Instance == null) return 0f;
        float sum = 0f;
        foreach (DeathShopItemData item in Instance.shopItems)
            if (item != null && item.effectType == type)
                sum += Instance.GetPurchaseCount(item) * item.effectValue;
        return sum;
    }

    public bool IsSoldOut(DeathShopItemData item)
    {
        if (item == null) return true;

        // 上限が0以下なら無制限（売り切れない）
        if (item.maxPurchaseCount <= 0) return false;

        return GetPurchaseCount(item) >= item.maxPurchaseCount;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 項目を購入する
    //
    // 成功したら true、失敗（コイン不足・上限到達）なら false
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public bool PurchaseItem(DeathShopItemData item)
    {
        if (item == null) return false;
        if (GameManager.Instance == null) return false;

        // ① 上限チェック
        if (IsSoldOut(item))
        {
            Debug.Log($"💀 {item.itemName} は上限に達しています");
            return false;
        }

        // ①' 章の上限（章が進むと買える）
        if (IsChapterLocked(item))
        {
            Debug.Log($"💀 {item.itemName} は、今の章ではここまでです");
            return false;
        }

        // ② 価格チェック＆支払い
        int price = GetCurrentPrice(item);
        if (GameManager.Instance.deathCoins < price)
        {
            Debug.Log($"💀 死神コインが足りません！" +
                      $"（必要:{price}）");
            return false;
        }
        GameManager.Instance.deathCoins -= price;

        // ③ 効果を適用する
        ApplyEffect(item);

        // ④ 購入回数を増やす
        if (!purchaseCounts.ContainsKey(item.itemName))
            purchaseCounts[item.itemName] = 0;
        purchaseCounts[item.itemName]++;

        Debug.Log($"💀 購入成功！ {item.itemName} " +
                  $"（{price}コイン）" +
                  $"→ 購入回数:{purchaseCounts[item.itemName]}");

        // ★ 購入したらすぐセーブする
        if (SaveManager.Instance != null)
            SaveManager.Instance.Save();

        OnShopUpdated?.Invoke();
        return true;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 項目の効果を実際に適用する
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void ApplyEffect(DeathShopItemData item)
    {
        int value = Mathf.RoundToInt(item.effectValue);

        switch (item.effectType)
        {
            case DeathShopItemData.EffectType.UnlockWeaponSlot:
                if (ShopManager.Instance != null)
                    ShopManager.Instance.UnlockWeaponSlot();
                Debug.Log("💀 → ショップ武器スロット解放！");
                break;

            case DeathShopItemData.EffectType.UnlockAccessorySlot:
                if (ShopManager.Instance != null)
                    ShopManager.Instance.UnlockAccessorySlot();
                Debug.Log("💀 → ショップアクセスロット解放！");
                break;

            case DeathShopItemData.EffectType.UnlockSkillSlot:
                if (ShopManager.Instance != null)
                    ShopManager.Instance.UnlockSkillSlot();
                Debug.Log("💀 → ショップスキルスロット解放！");
                break;

            case DeathShopItemData.EffectType.UnlockReserveSlot:
                if (ShopManager.Instance != null)
                    ShopManager.Instance.UnlockReserveSlot();
                Debug.Log("💀 → 予約枠解放！");
                break;

            case DeathShopItemData.EffectType.IncreaseMaxSkillCost:
                if (GameManager.Instance != null)
                    GameManager.Instance.skillCostBonus += value;
                Debug.Log($"💀 → スキルコスト上限 +{value}！");
                break;

            case DeathShopItemData.EffectType.IncreaseGoldMultiplier:
                if (GameManager.Instance != null)
                    GameManager.Instance.goldMultiplier +=
                        item.effectValue;
                Debug.Log($"💀 → ゴールド倍率 +{item.effectValue}！");
                break;

            case DeathShopItemData.EffectType.IncreaseAccessorySlot:
                if (GameManager.Instance != null)
                    GameManager.Instance.maxAccessorySlots += value;
                Debug.Log($"💀 → 装備アクセ枠 +{value}！");
                break;

            case DeathShopItemData.EffectType.IncreaseWeaponEquipSlot:
                if (GameManager.Instance != null)
                    GameManager.Instance.maxWeaponEquipSlots += value;
                // 戦闘中に買うことは無いが、開いていれば即反映する
                if (WeaponSlotManager.Instance != null)
                    WeaponSlotManager.Instance.unlockedSlots =
                        Mathf.Min(GameManager.WeaponEquipSlots,
                                  WeaponSlotManager.Instance.maxSlots);
                Debug.Log($"💀 → 武器の装備枠 +{value}！");
                break;

            // ★ 2026-10-28：レベルの上限は、買った回数から LevelCaps が計算する（ここでは何もしない）
            case DeathShopItemData.EffectType.IncreaseWeaponLevelCap:
            case DeathShopItemData.EffectType.IncreaseSkillLevelCap:
            case DeathShopItemData.EffectType.IncreaseAccessoryLevelCap:
            // ★ 2026-10-28：基礎の値・ショップのレベルも、買った回数から計算する（PlayerController・ShopManager）
            case DeathShopItemData.EffectType.BaseAttackUp:
            case DeathShopItemData.EffectType.BaseHpUp:
            case DeathShopItemData.EffectType.BaseMpUp:
            case DeathShopItemData.EffectType.ShopLevelUp:
                Debug.Log($"💀 → {item.itemName}：上限 +{value}！");
                break;
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // セーブ用：購入回数の記録を取り出す
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public Dictionary<string, int> GetPurchaseCounts()
    {
        return purchaseCounts;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ロード用：購入回数の記録を復元する
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public void LoadPurchaseCounts(
        List<string> names, List<int> counts)
    {
        purchaseCounts.Clear();
        if (names == null || counts == null) return;

        int len = Mathf.Min(names.Count, counts.Count);
        for (int i = 0; i < len; i++)
            purchaseCounts[names[i]] = counts[i];

        Debug.Log($"💀 死神ショップの購入記録を復元：{len}項目");
        OnShopUpdated?.Invoke();
    }
}