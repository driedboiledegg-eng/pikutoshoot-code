using UnityEngine;

public enum SkillType
{
    Heal,
    Barrier,
    Laser,
    Explosion,
    AutoHeal,
    Fireball,
    AttackSpeed,
    GigantSword,
    InterceptDrone,
    SpiralLance,
    PetSummon,
    IaidoSlash,
    // ★ 1章のスキル（2026-10-22）
    PrayerLight,   // 聖職者：祈りの灯
    Rally,         // 村長：号令
    StarFire,      // 占い師：星読みの火
    Howl,          // 狼：群猟（2026-11-18 まで遠吠え）
    BearRage,      // 熊：荒熊の怒り
    FoxTrick,      // 狐：化かし
    BoarCharge,    // 猪：幻猪の突進
    CrowFlock,     // 鴉：黒羽の群れ
    HareDodge,     // 野うさぎ：脱兎
    // ★ 魔物使い（1章のボス、2026-10-22）
    BeastCall,     // 獣の呼び声
    BeastTalk,     // 獣語り
    ProxyHerd,     // 身代わりの群れ
    FeatherHide,   // 羽隠れ
    HalfDemon,     // 半魔の目覚め
    // ★ 2章（エルフの森、2026-10-28）。末尾に足す（保存されている番号を変えないため）
    HawkEye, WindBlessing, BarkStance, LittleLight, Chirp, ForestDash, SplitImage,      // 強化・分身
    HealingDrops, CheekPouch, SaplingBlessing,                                          // 回復
    LeafGuard, BubbleGuard, AntlerWard, TreeVeil,                                       // 守り
    VineBind, LightArrowRain, Dive, ArrowRain, HawkCall,                                // 攻撃・呼び出し
    MorningDew, ForestBreath, LifeSeed,                                                 // ★ 回復を足す（2026-10-28）
    ForestGrace, UnyieldingAntler,                                                      // ★ 2026-10-29 鹿：森の恵み、大鹿：不倒の角
    WardenWrath,                                                                        // ★ 2026-10-29 守り人：大樹の怒り
    // ★ 3章（ドワーフの鉱山、2026-10-30）
    Reforge, GroundRumble, Rockfall, IronWall, StoutAle, MinersLamp,                   // 雑魚・動物
    GreatCaveIn, Quenching, MountainGuard, AllOutCharge,                               // 中ボス・ボス
    // ★ 2026-11-01 魔物使い：獣の呼び声・獣語り・身代わりの群れを1つにまとめた「獣使いの笛」（古い3つの番号は残す）
    BeastLord,
    // ★ 4章（蒸気機関の雪国、2026-11-02）
    OverheatFurnace, BoilerDoll, ScoutDrone, BlizzardVeil, RecoilCannon, OrbitExpander,   // 雑魚
    MirrorCharge, GrandExperiment,                                                         // 王子・女王
    // ★ 5章（学問の大陸、2026-11-02）
    Silence, Dispel, FreezingChant, DoubleChant, ChantChain, ManaSpring, ManaReflect, SwordVolley, GunVolley,
    WaxingWaning,                                                                          // 人工精霊の少女
    // ★ 6章（商人の大陸、2026-11-02）
    HireMercenaries, GoldenShield, Jackpot, ProofOfStrength, ShadowStitch, ExecutionOfJustice, EliteFew, LavishFeast,
    // ★ 7章（流刑の島、2026-11-02）
    PoisonMist, Prison, InkVeil, LavaPool, ExecutionGround, Mimicry, SwallowWhole, DeadlySwamp, TableOfEquals,
    // ★ 8章（教皇国の岩場、2026-11-02）
    BloodPact, BloodBlade, VampiricMist, DescentOfWarGod, SleeplessVigil, Salvation, TrialOfWarGod,
    // ★ 9章（巨大生物の大陸、2026-11-02）
    Roar, Molt, GiantStomp, DragonBreath, GiantSlayerBlessing, MarchOfGiants, MountainCollapse, Storm, GreatDragonBreath, DragonsWisdom,
    // ★ 10章（魔力の大陸、2026-11-02）
    MagicSwordFlash, MagicBulletDownpour, MeteorDrop, SatelliteBurst, ManaOverload, SpiritSummon, BloodToMana, EbbAndFlow, GravityWell, NoonSunlight,
    // ★ 11章（大戦跡地、2026-11-02）
    SoldiersOfTheDead, Curse, Weakness, RequiemBell, BlessingOfHeroicSpirits, MarchOfTheDead,
    // ★ 12章（空島、2026-11-02）
    SealingFlash,
    // ★ 2026-12-11 2章に足す（末尾に足す決まり）：エルフの魔術師の光の鎖
    LightChain,
    // ★ 2026-12-15 2章 8 面の 2 人（末尾に足す決まり）：樹の巫女の楔の結界、守り人の払いの護衛
    WedgeWard, GuardParry,
    NoCrossRope,   // ★ 2026-12-25 2章 浅瀬の弓長（渡らずの縄）
}

[CreateAssetMenu(
    fileName = "NewSkill",
    menuName = "Game/SkillData")]
public class SkillData : ScriptableObject
{
    [Header("=== 基本情報 ===")]
    [Tooltip("スキルの名前")]
    public string skillName = "新しいスキル";

    [Tooltip("スキルの説明文")]
    [TextArea(2, 4)]
    public string description = "スキルの説明";

    [Tooltip("スキルの種類")]
    public SkillType skillType;

    [Tooltip("スキルのレアリティ（Common/Uncommon/Rare/Epic/Legendary）")]
    public int rarity = 0; // 0=Common 1=Uncommon 2=Rare 3=Epic 4=Legendary

    [Tooltip("ショップでの販売価格（スキルのかけら）")]
    public int shopPrice = 5;

    [Tooltip("スキルのアイコン（UI用）")]
    public Sprite iconSprite;

    [Tooltip("★ スキル本体のPrefab（SkillBase を継承したものが付いている）。\n" +
             "プレイヤーも敵も同じものを使う（2026-10-21 統一）")]
    public GameObject skillPrefab;

    [Header("=== 装備コスト ===")]
    [Tooltip("スキルの装備コスト（合計40以下でないと装備できない）")]
    public int skillCost = 10;

    [Header("=== Lv1の基本値（Inspector確認用）===")]
    [Tooltip("Lv1時のクールタイム。levelData[0]のcooldownと合わせてください")]
    public float cooldown = 10f;

    [Tooltip("Lv1時のMP消費。levelData[0]のmpCostと合わせてください")]
    public int mpCost = 20;

    [Tooltip("Lv1時の効果量（回復量・ダメージなど）")]
    public float effectValue = 30f;

    [Header("=== レベルデータ（Lv1〜5）===")]
    [Tooltip("レベル1〜5のデータ（必ず5つ設定してください）")]
    public SkillLevelData[] levelData = new SkillLevelData[5];

    // 指定レベルのデータを取得する（1〜5を渡す）
    public SkillLevelData GetLevelData(int level)
    {
        // levelは1〜5なので配列インデックスは0〜4
        int index = Mathf.Clamp(level - 1, 0, 4);
        return levelData[index];
    }

    // 指定レベルまでに解放された全特殊効果を返す
    // Lv3なら Lv1+Lv2+Lv3 の効果をまとめて返す
    public System.Collections.Generic.List<SkillUniqueEffect>
        GetAllEffects(int level)
    {
        var result =
            new System.Collections.Generic.List<SkillUniqueEffect>();

        for (int i = 1; i <= level; i++)
        {
            SkillLevelData lvData = GetLevelData(i);
            if (lvData == null) continue;
            if (lvData.unlockedEffects == null) continue;

            foreach (SkillUniqueEffect effect
                in lvData.unlockedEffects)
            {
                result.Add(effect);
            }
        }
        return result;
    }

    // レアリティの色を返す（WeaponDataと同じ）
    public Color GetRarityColor()
{
    switch (rarity)
    {
        case 0: return Color.white;           // Common
        case 1: return Color.green;           // Uncommon
        case 2: return Color.blue;            // Rare
        case 3: return new Color(0.5f, 0f, 1f); // Epic
        case 4: return Color.yellow;          // Legendary
        default: return Color.white;
    }
}
}