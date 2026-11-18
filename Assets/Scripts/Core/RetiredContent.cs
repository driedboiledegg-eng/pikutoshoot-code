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
        // ★ 2026-11-17 1 章のスキルを 9 個に絞った時にやめた（docs/SKILL_COUNT_PLAN.md §8）。代わりは渡さない
        "FeatherHide_Data",   // 羽隠れ
    };

    // ★ 2026-11-16 名前を変えたスキル（セーブとショップの並びはスキルの名前で覚えているので、古い名前を今の名前に読み替える）
    public static string CurrentSkillName(string saved)
    {
        switch (saved)
        {
            case "樹皮の構え": return "岩の鱗";      // 3章の作り直し §7
            case "山の守り": return "王の玉座";      // 3章の作り直し §10
            default: return saved;
        }
    }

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
        //   ★ 2026-11-08 128本の作り直しで、葉刃の槍・若木の杖・翠の魔導書・王家の細剣は名前を変えて使うので外した（森林の投げ槍・若枝の杖・森の魔導書・白枝の近衛剣）
        "P2_SlenderSword", "P2_ApprenticeStaff", "P2_LeafBarrier", "P2_Longbow", "P2_TreetopShortbow",
        "E2_SlenderSword", "E2_ApprenticeStaff", "E2_LeafBarrier", "E2_Longbow", "E2_TreetopShortbow",
        // ★ 2026-11-08 作り直しでやめた物（docs/WEAPON_128_TALLY.md「今ある武器との突き合わせ」）。ファイルは残し、引き継ぎは刻印の作り直しの時にまとめて
        "P_Pitchfork", "E_Pitchfork",
        "P3_BlastingTube", "P3_RoyalWarBanner", "E3_BlastingTube", "E3_RoyalWarBanner",
        "P4_LongRifle", "P4_GearLauncher", "P4_GrappleGun", "P4_ClockworkSoldier", "P4_FrostMine", "P4_GreatDischarge", "P4_LightningCoil", "P4_LightningRod", "P4_GreatPileDriver", "P4_SteamPile", "P4_SteamVent",
        "E4_LongRifle", "E4_GearLauncher", "E4_GrappleGun", "E4_ClockworkSoldier", "E4_FrostMine", "E4_GreatDischarge", "E4_LightningCoil", "E4_LightningRod", "E4_GreatPileDriver", "E4_SteamPile", "E4_SteamVent",
        "P5_IceStaff", "P5_BeamStaff", "P5_RingedStaff", "P5_BarrierGrimoire", "P5_InfernoStaff", "P5_SaintStaff", "P5_ImmovableShield", "P5_StarReadingGrimoire", "P5_CrimsonScythe",
        "E5_IceStaff", "E5_BeamStaff", "E5_RingedStaff", "E5_BarrierGrimoire", "E5_InfernoStaff", "E5_SaintStaff", "E5_ImmovableShield", "E5_StarReadingGrimoire", "E5_CrimsonScythe",
        "P6_Iaito", "P6_MagicHalberd", "P6_CoinBag", "P6_HiddenDagger", "P6_BindingChain", "P6_SpiralSpear",
        "E6_Iaito", "E6_MagicHalberd", "E6_CoinBag", "E6_HiddenDagger", "E6_BindingChain", "E6_SpiralSpear",
        "P7_Sling", "P7_BeastBoneHexShield", "E7_Sling", "E7_BeastBoneHexShield",
        "P8_GreatShieldOfSalvation", "P8_GiantBeastBoneHammer", "P8_SandstormChakram", "P8_ChainOfOaths", "P8_TrueBoneHammer", "P8_TrueGreatShield",
        "E8_GreatShieldOfSalvation", "E8_GiantBeastBoneHammer", "E8_SandstormChakram", "E8_ChainOfOaths", "E8_TrueBoneHammer", "E8_TrueGreatShield",
        "P9_StormEagleFeather", "P9_AncientTurtleShell", "P9_ThunderStagAntlerSword", "E9_StormEagleFeather", "E9_AncientTurtleShell", "E9_ThunderStagAntlerSword",
        "P10_BloodManaGreatsword", "P10_BloodChantGrimoire", "P10_CometTailSpear", "P10_AzureSeaTrident", "P10_TiltedIceRing",
        "E10_BloodManaGreatsword", "E10_BloodChantGrimoire", "E10_CometTailSpear", "E10_AzureSeaTrident", "E10_TiltedIceRing",
        "P11_HeroicSpiritHolyShield", "P11_ChancellorsScepter", "P11_HerosRoundShield", "P11_SealingStonePillar", "P11_HeroicElfLeafBow",
        "E11_HeroicSpiritHolyShield", "E11_ChancellorsScepter", "E11_HerosRoundShield", "E11_SealingStonePillar", "E11_HeroicElfLeafBow",
        "P12_SealingSpiritSword", "E12_SealingSpiritSword",
    };

    public static bool IsRetired(SkillData s) => s != null && Skills.Contains(s.name);
    public static bool IsRetired(WeaponData w) => w != null && (w.name.StartsWith("test_") || Weapons.Contains(w.name));
}
