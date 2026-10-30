using UnityEngine;

// ショップに並ぶ商品1個分のデータ
// 武器・アクセサリ・スキルのどれか1つを表す
[System.Serializable]
public class ShopItemEntry
{
    // 商品の種類
    public enum ShopItemType
    {
        Weapon,     // 武器
        Accessory,  // アクセサリ
        Skill       // スキル
    }

    public ShopItemType itemType;

    // ─── どのアイテムか（種類に応じてどれか1つだけ入る）───
    public WeaponData    weaponData;
    public AccessoryData accessoryData;
    public SkillData     skillData;

    // ─── 商品の状態 ───
    public int  price;          // 値段
    public bool isSoldOut;      // 売り切れたか
    public bool isReserved;     // 予約されているか

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // コンストラクタ（武器用）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public static ShopItemEntry CreateWeapon(WeaponData data, int price)
    {
        ShopItemEntry entry = new ShopItemEntry();
        entry.itemType   = ShopItemType.Weapon;
        entry.weaponData = data;
        entry.price      = price;
        entry.isSoldOut  = false;
        entry.isReserved = false;
        return entry;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // コンストラクタ（アクセサリ用）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public static ShopItemEntry CreateAccessory(
        AccessoryData data, int price)
    {
        ShopItemEntry entry = new ShopItemEntry();
        entry.itemType      = ShopItemType.Accessory;
        entry.accessoryData = data;
        entry.price         = price;
        entry.isSoldOut     = false;
        entry.isReserved    = false;
        return entry;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // コンストラクタ（スキル用）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public static ShopItemEntry CreateSkill(SkillData data, int price)
    {
        ShopItemEntry entry = new ShopItemEntry();
        entry.itemType  = ShopItemType.Skill;
        entry.skillData = data;
        entry.price     = price;
        entry.isSoldOut = false;
        entry.isReserved= false;
        return entry;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 商品名を取得する（UI表示用）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public string GetItemName()
    {
        switch (itemType)
        {
            case ShopItemType.Weapon:
                return weaponData != null
                    ? weaponData.weaponName : "???";
            case ShopItemType.Accessory:
                return accessoryData != null
                    ? accessoryData.accessoryName : "???";
            case ShopItemType.Skill:
                return skillData != null
                    ? skillData.skillName : "???";
        }
        return "???";
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // アイコン画像を取得する（UI表示用）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public Sprite GetIcon()
    {
        switch (itemType)
        {
            case ShopItemType.Weapon:
                return weaponData != null
                    ? weaponData.iconSprite : null;
            case ShopItemType.Accessory:
                return accessoryData != null
                    ? accessoryData.iconSprite : null;
            case ShopItemType.Skill:
                return skillData != null
                    ? skillData.iconSprite : null;
        }
        return null;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // この商品を買うのに使う通貨がゴールドかどうか
    // 武器・アクセサリ → ゴールド
    // スキル → スキルのかけら
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 2026-10-29：払う物。武器＝ゴールド、スキル＝スキルのかけら、アクセサリ＝死神コイン（前はゴールド）
    public enum Currency { Gold, Shard, DeathCoin }
    public Currency PayWith => itemType == ShopItemType.Weapon ? Currency.Gold
                             : itemType == ShopItemType.Skill ? Currency.Shard : Currency.DeathCoin;

    public bool UsesGold()
    {
        return PayWith == Currency.Gold;
    }
}