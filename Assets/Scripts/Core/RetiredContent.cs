using System.Collections.Generic;

// ★ 今は使わない物（2026-10-23）。仮で作ったスキル・試しの武器
//   手持ち（セーブの読み込み・最初に持たせる物）、敵から奪う物・落とす物、ショップには出さない。ファイルは残す（後で使う・ひな形）
//   スキル：螺旋槍・ギガントソード・レーザー・ペット召喚・迎撃ドローン・ファイヤーボール・爆発・バリア・攻撃速度・居合・自動回復
//           （ヒールは0章の回復スキルで使うので残す）
//   武器  ：test_ で始まる物（大砲・反射レーザー・ブーメランの弓・複数ロックの弓）、Prototype_Weapon の試作の武器
public static class RetiredContent
{
    static readonly HashSet<string> Skills = new HashSet<string>
    {
        "SpiralLanceSkill_Data", "GigantSwordSkill_Data", "LaserSkill_Data", "PetSummonSkill_Data",
        "InterceptDroneSkill_Data", "FireballSkill_Data", "ExplosionSkill_Data", "BarrierSkill_Data",
        "AttackSpeedSkill_Data", "IaidoSlashSkill_Data", "AutoHealSkill_Data",
    };

    static readonly HashSet<string> Weapons = new HashSet<string>
    {
        "B_A_R_BloodCannon", "M_A_R_AzureGrimoire", "M_A_R_PiercingBeamGun", "P_A_M_GreatstSword",
        "P_A_R_Boomerang", "P_A_R_PracticeBow", "P_A_R_RicochetGun", "P_A_R_TrackingBow",
        "P_D_M_dagger", "P_D_R_ProtectiveTalisman", "P_D_R_ReflectiveShield",
        "BowWeapon_Data", "daggerweapon_Data",
    };

    public static bool IsRetired(SkillData s) => s != null && Skills.Contains(s.name);
    public static bool IsRetired(WeaponData w) => w != null && (w.name.StartsWith("test_") || Weapons.Contains(w.name));
}
