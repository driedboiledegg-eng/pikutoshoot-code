using System.Collections.Generic;

// ★ 今は使わない物（2026-10-23）。仮で作ったスキル・試しの武器
//   手持ち（セーブの読み込み・最初に持たせる物）、敵から奪う物・落とす物、ショップには出さない。ファイルは残す（後で使う・ひな形）
//   スキル：螺旋槍・ギガントソード・レーザー・ペット召喚・迎撃ドローン・ファイヤーボール・爆発・バリア・攻撃速度・居合・自動回復
//           （ヒールは0章の回復スキルで使うので残す）
//   武器  ：test_ で始まる物（大砲・反射レーザー・ブーメランの弓・複数ロックの弓）、Prototype_Weapon の試作の武器、
//           前の2章の武器（2026-10-29 作り直し）
public static class RetiredContent
{
    static readonly HashSet<string> Skills = new HashSet<string>
    {
        "SpiralLanceSkill_Data", "GigantSwordSkill_Data", "LaserSkill_Data", "PetSummonSkill_Data",
        "InterceptDroneSkill_Data", "FireballSkill_Data", "ExplosionSkill_Data", "BarrierSkill_Data",
        "AttackSpeedSkill_Data", "IaidoSlashSkill_Data", "AutoHealSkill_Data",
        // ★ 2026-10-29：2章でやめたスキル（鷹の目・癒しの雫・蔓縛り）
        "HawkEye_Data", "HealingDrops_Data", "VineBind_Data",
        "SaplingBlessing_Data", "TreeVeil_Data", "LifeSeed_Data",   // 若葉の祝福（アクセサリへ）・樹の帳・生命の種
        // ★ 2026-11-01 魔物使いの3つを「獣使いの笛」（BeastLord）にまとめた。持っていた人には笛を渡す（Replacement）
        "BeastCall_Data", "BeastTalk_Data", "ProxyHerd_Data",
    };

    // 退役したスキルの代わりに渡す物（セーブの読み込みで1回だけ。無ければ null）
    public static string Replacement(SkillData s)
    {
        if (s == null) return null;
        switch (s.name)
        {
            case "BeastCall_Data": case "BeastTalk_Data": case "ProxyHerd_Data": return "BeastLord_Data";
            default: return null;
        }
    }

    static readonly HashSet<string> Weapons = new HashSet<string>
    {
        "B_A_R_BloodCannon", "M_A_R_AzureGrimoire", "M_A_R_PiercingBeamGun", "P_A_M_GreatstSword",
        "P_A_R_Boomerang", "P_A_R_PracticeBow", "P_A_R_RicochetGun", "P_A_R_TrackingBow",
        "P_D_M_dagger", "P_D_R_ProtectiveTalisman", "P_D_R_ReflectiveShield",
        "BowWeapon_Data", "daggerweapon_Data",
        // ★ 2026-10-29：2章の武器を作り直したので、前の2章の武器（プレイヤー用・敵用）
        "P2_LeafBow", "P2_SlenderSword", "P2_LeafbladeSpear", "P2_ApprenticeStaff", "P2_SaplingStaff", "P2_LeafBarrier",
        "P2_EmeraldGrimoire", "P2_RoyalRapier",
        "E2_LeafBow", "E2_SlenderSword", "E2_LeafbladeSpear", "E2_ApprenticeStaff", "E2_SaplingStaff", "E2_LeafBarrier",
        "E2_EmeraldGrimoire", "E2_RoyalRapier",
    };

    public static bool IsRetired(SkillData s) => s != null && Skills.Contains(s.name);
    public static bool IsRetired(WeaponData w) => w != null && (w.name.StartsWith("test_") || Weapons.Contains(w.name));
}
