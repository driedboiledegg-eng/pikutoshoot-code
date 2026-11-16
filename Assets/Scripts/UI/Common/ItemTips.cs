using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 武器・スキル・アクセサリの長押しの説明（2026-11-01）
//   挑戦前のステージ詳細（手に入るもの）と、結果画面（手に入れた物）で同じ文を使う
//   結果画面は戦闘のシーンにあり、強化画面の詳細は出せないので、吹き出し（LongPressTip）で見せる
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class ItemTips
{
    static readonly string[] SkillRarity = { "C", "R", "SR", "SSR", "UR" };

    public static string Weapon(WeaponData w, bool known = true, bool showOwned = true)
    {
        if (w == null) return "";
        if (!known) return "まだ見たことのない武器";
        string kind = w.moveType == WeaponMoveType.Melee ? "近接" : "遠距離";
        string elem = w.element == WeaponElement.Magic ? "魔法" : "物理";
        string role = w.weaponType == WeaponType.Defense ? "守り" : "攻撃";
        return $"<b>{w.weaponName}</b>　{w.rarity}{Owned(showOwned && IsOwned(w))}\n{kind}・{elem}・{role}\n{StoryText.ItemText(w.description)}";
    }

    public static string Skill(SkillData s, bool known = true, bool showOwned = true)
    {
        if (s == null) return "";
        if (!known) return "まだ見たことのないスキル";
        string r = SkillRarity[Mathf.Clamp(s.rarity, 0, SkillRarity.Length - 1)];
        return $"<b>{s.skillName}</b>　{r}{Owned(showOwned && IsOwned(s))}\nコスト {s.skillCost}　MP {s.mpCost}\n{StoryText.ItemText(s.description)}";
    }

    public static string Accessory(AccessoryData a, bool known = true, bool showOwned = true)
    {
        if (a == null) return "";
        if (!known) return "まだ見たことのないアクセサリ";
        string r = SkillRarity[Mathf.Clamp(a.rarity, 0, SkillRarity.Length - 1)];
        string fx = a.GetEffectDescription(1);
        return $"<b>{a.accessoryName}</b>　{r}{Owned(showOwned && IsOwned(a))}\n{a.description}" + (string.IsNullOrEmpty(fx) ? "" : "\n" + fx);
    }

    static string Owned(bool owned) => owned ? "　<color=#2E8B3A>所持</color>" : "";

    public static bool IsOwned(WeaponData w) => EncyclopediaDatabase.IsOwned(w);
    public static bool IsOwned(SkillData s) => EncyclopediaDatabase.IsOwned(s);
    public static bool IsOwned(AccessoryData a)
    {
        if (a == null || InventoryManager.Instance == null) return false;
        List<AccessoryInventoryItem> list = InventoryManager.Instance.AccessoryInventory;
        return list != null && list.Exists(i => i != null && i.accessoryData == a);
    }
}
