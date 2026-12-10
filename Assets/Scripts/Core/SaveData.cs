using System.Collections.Generic;

// セーブデータ全体
[System.Serializable]
public class SaveData
{
    // 通貨
    public int gold        = 0;
    public int skillPoints = 0;
    public int deathCoins  = 0;

    // ★ クリア済みステージ名のリスト
    // （ステージ名で管理する）
    public List<string> clearedStageNames =
        new List<string>();

    // ★ 解放済みステージ名のリスト
    public List<string> unlockedStageNames =
        new List<string>();

    // ★ 前回挑戦したステージ名（ステージ選択を開いた時に、このステージを選んだ状態にする）
    public string lastStageName = "";

    // インベントリ
    public List<WeaponSaveData> weapons =
        new List<WeaponSaveData>();

         // ★ 追加
    public List<SkillSaveData> skills =
        new List<SkillSaveData>();
    public List<AccessorySaveData> accessories =
        new List<AccessorySaveData>();

    // ★ ショップのセーブデータ
    public ShopSaveData shop = new ShopSaveData();

    // ★ 死神ショップのセーブデータ
    public DeathShopSaveData deathShop = new DeathShopSaveData();

    // ★ 図鑑：遭遇した敵（Prefab名）
    public List<string> encounteredEnemies = new List<string>();

    // ★ 図鑑：敵ごとの撃破数（名前と回数を別リストで持つ）
    public List<string> enemyKillNames  = new List<string>();
    public List<int>    enemyKillCounts = new List<int>();

    // ★ 図鑑：敵ごとに読んだストーリーの数（新着表示用）
    public List<string> storyReadNames  = new List<string>();
    public List<int>    storyReadCounts = new List<int>();

    // ★ 見終えたチュートリアルのID
    public List<string> completedTutorials = new List<string>();

    // ★ 2026-12-10 ボスのスキルを初めて見たか（初めての大技だけ、寄って名前を出す。SkillAnnounce）
    public List<string> announceSeenNames  = new List<string>();
    public List<int>    announceSeenCounts = new List<int>();

    // ★ ストーリーの進行状況（StoryProgress）
    public bool storyBroken = false;                     // 9章のボスを倒し、知覚が崩壊したか
    public bool storyTutorialDone = false;               // 0章を終えたか
    public List<string> storySeenBossDialogues = new List<string>();
    public List<string> storyFlags = new List<string>();

    // ★ 2026-11-01 刻印のカケラ（種類と数を別リストで）
    // ★ 2026-11-09 装備の枠のレベル（SlotLevels）
    public List<int> slotLevelsWeapon = new List<int>();
    public List<int> slotLevelsSkill = new List<int>();
    public List<int> slotLevelsAccessory = new List<int>();

    public List<int> engraveFragTypes = new List<int>();
    public List<int> engraveFragCounts = new List<int>();
    // ★ 2026-11-13 スキルの紋のカケラ
    public List<int> skillEngraveFragTypes = new List<int>();
    public List<int> skillEngraveFragCounts = new List<int>();
    // ★ 2026-11-15 カケラは共通の素材に（上の「種類ごと」の欄は前のセーブを読む時だけ使う）。known＝手に入れた事のある刻印・紋
    public int engraveShards;
    public List<int> engraveKnown = new List<int>();
    public int skillEngraveShards;
    public List<int> skillEngraveKnown = new List<int>();
}

// 武器1つ分のセーブデータ
[System.Serializable]
public class WeaponSaveData
{
    public string weaponName; // WeaponDataの名前（検索用）
    public int    level;
    public bool   isEquipped;
    public bool   isFavorite;
    public string uniqueId;
    public bool   isNew;   // ★ 2026-12-07
    // （2026-11-04 targetPriority・enemiesBeforeBullets・blockOnly は武器のデータへ移した。古いセーブの値は読まない）
    // ★ 2026-11-01 刻印（枠ごと。slot 0＝メイン）。engraveInit が false の古いデータは、元の刻印を引き継ぐ
    public bool engraveInit;
    public int engraveVer;   // ★ 2026-11-12 枠の並びの版（0・1＝メイン1＋サブ3の古い並び、2＝メイン・便利・サブ3）
    public List<EngraveSaveData> engravings = new List<EngraveSaveData>();
}

[System.Serializable]
public class EngraveSaveData
{
    public int slot;
    public int type;
    public float value;
    public float duration;
}


// ★ 追加
[System.Serializable]
public class SkillSaveData
{
    public string skillName;
    public bool isEquipped;
    public bool isFavorite;
    public bool isLocked;
    public string uniqueId;
    public bool isNew;   // ★ 2026-12-07
    public int level = 1; // ★ レベルを追加
    public int equipOrder; // ★ 装備した順（スキルカードの並び）
    // ★ 2026-11-13 紋（枠ごと）。engraveInit が false の古いデータは、読み込んだ時にランダムで付ける
    public bool engraveInit;
    public List<int> engravings = new List<int>();
}

// ★ 追加
[System.Serializable]
public class AccessorySaveData
{
    public string accessoryName;
    public bool isEquipped;
    public bool isFavorite;
    public bool isLocked;
    public string uniqueId;
    public bool isNew;   // ★ 2026-12-07
    public int level = 1; // ★ レベルを追加
}

// ★ ショップ全体のセーブデータ
[System.Serializable]
public class ShopSaveData
{
    // 解放されているスロット数
    public int unlockedWeaponSlots    = 2;
    public int unlockedAccessorySlots = 0;
    public int unlockedSkillSlots     = 0;
    public int unlockedReserveSlots   = 1;

    // 現在の在庫
    public List<ShopEntrySaveData> weaponStock =
        new List<ShopEntrySaveData>();
    public List<ShopEntrySaveData> accessoryStock =
        new List<ShopEntrySaveData>();
    public List<ShopEntrySaveData> skillStock =
        new List<ShopEntrySaveData>();
}

// ★ ショップの商品1個分のセーブデータ
[System.Serializable]
public class ShopEntrySaveData
{
    public string itemName;   // アイテム名（検索用）
    public int    price;      // 価格
    public bool   isSoldOut;  // 売り切れたか
    public bool   isReserved; // 予約されているか
}

// ★ 死神ショップのセーブデータ
[System.Serializable]
public class DeathShopSaveData
{
    // 各項目の購入回数（名前と回数を別リストで持つ）
    // ※ JsonUtilityはDictionaryを保存できないので
    //    2つのリストに分けて保存する
    public List<string> itemNames  = new List<string>();
    public List<int>    itemCounts = new List<int>();

    // 死神ショップで強化された数値
    public int   maxSkillCost      = 40;   // 前の形（土台 40＋市の分）。読む時だけ使う（skillCostBonus が -1 の前のセーブ）
    public int   skillCostBonus    = -1;   // ★ 2026-12-08 市で上げた分だけ（-1＝前のセーブ）
    public float goldMultiplier    = 1f;
    public int   maxAccessorySlots = 1;   // ★ 2026-12-08 3 → 1（読む時は使わない。1＋亡者の市で買った分から計算し直す）
    public int   maxWeaponEquipSlots = 2;
}