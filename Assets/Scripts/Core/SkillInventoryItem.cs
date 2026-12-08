using UnityEngine;

// スキルのインベントリアイテム
[System.Serializable]
public class SkillInventoryItem
{
    public SkillData skillData;
    public bool isEquipped = false;
    public bool isNew;   // ★ 2026-12-07 手に入れてから、装備の画面でまだ見ていない（札に NEW・一覧の先頭）
    public bool isFavorite = false;
    public bool isLocked = false;
    public string uniqueId = "";

    // ★ レベルを追加（Lv1〜5）
    public int level = 1;

    // ★ 装備した順（2026-10-22）。ステージ中のスキルカードは、この順に左から並ぶ（並びが変わらないので手が覚える）
    public int equipOrder = 0;

    // ★ 2026-11-13 紋（限界突破の恩恵。SkillEngravings）。枠ごとの SkillEngraveType（0＝無し）。0 便利・1 型・2〜3 補
    public int[] engravings = new int[SkillEngravings.Slots];
    public bool engraveInit;   // まだ紋を決めていない（古いセーブ）なら false

   public SkillInventoryItem(SkillData data)
    {
        skillData = data;
        uniqueId = System.Guid.NewGuid().ToString();
        level = 1;
    }

    // InventoryManagerから呼ばれる名前取得メソッド
    public string GetDisplayName()
    {
        if (skillData == null) return "不明なスキル";
        return skillData.skillName;
    }
}

// アクセサリのインベントリアイテム
[System.Serializable]
public class AccessoryInventoryItem
{
    public AccessoryData accessoryData;
    public bool isEquipped = false;
    public bool isNew;   // ★ 2026-12-07 手に入れてから、装備の画面でまだ見ていない（札に NEW・一覧の先頭）
    public bool isFavorite = false;
    public bool isLocked = false;
    public string uniqueId = "";

    // ★ レベルを追加（Lv1〜5）
    public int level = 1;

    public AccessoryInventoryItem(AccessoryData data)
    {
        accessoryData = data;
        uniqueId = System.Guid.NewGuid().ToString();
        level = 1;
    }

    // InventoryManagerから呼ばれる名前取得メソッド
    public string GetDisplayName()
    {
        if (accessoryData == null) return "不明なアクセサリ";
        return accessoryData.accessoryName;
    }
}