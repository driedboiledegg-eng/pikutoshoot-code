using UnityEditor;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 1章（深い森と小さな村）の敵と武器を、素材から一括で作るメニュー
//
// 「Tools/ストーリー/1章の敵と武器を作成」
//   武器（農具）：鍬（叩きつけ）・草刈り鎌（振り抜き）・熊手（突き）・手斧（叩きつけ）
//                 プレイヤー用（P_）と、敵用（E_。奪うとプレイヤー用になる）
//   敵（脅威C） ：農民（鍬）・草刈り（鎌。小柄で速い）・牧夫（熊手）・木こり（手斧。硬くて遅い）
// 作り方は0章と同じ（Chapter0SetupMenu の部品を使う）。既にあるファイルは上書きせず、見た目だけ入れ直す。
// 1章のステージへの配置は、ボス・中ボスとステージ数が決まってから（docs/STORY_IMPL.md Q5）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter1SetupMenu
{
    const string WeaponFolder = "Assets/Resources/WeaponData/Chapter1";
    const string StoryData = "Assets/Resources/StoryData";

    // 本編の奪取の確率（0章は必ず奪えるが、1章からは確率）
    const float StealChance = 0.2f;

    [MenuItem("Tools/ストーリー/1章の敵と武器を作成")]
    static void Create()
    {
        Chapter0SetupMenu.EnsureFolder(WeaponFolder);
        Vector2 scale = Chapter0SetupMenu.LongWeaponScale;

        // ─── 農具（プレイヤー用）───
        WeaponData hoe = Weapon("P_Hoe", "hoe", "鍬", "畑を耕す鍬。重く振り下ろす。", 13f, MeleeMotion.Smash, null);
        WeaponData sickle = Weapon("P_Sickle", "sickle", "草刈り鎌", "草を刈る鎌。素早く振り抜く。", 9f, MeleeMotion.Swing, null);
        WeaponData fork = Weapon("P_Pitchfork", "pitchfork", "熊手", "干し草をすくう熊手。まっすぐ突く。", 11f, MeleeMotion.Thrust, null);
        WeaponData axe = Weapon("P_HandAxe", "hand_axe", "手斧", "木こりの手斧。重い一撃。", 15f, MeleeMotion.Smash, null);

        // ─── 農具（敵用。奪うとプレイヤー用になる）───
        WeaponData eHoe = Weapon("E_Hoe", "hoe", "鍬（敵）", "農民の鍬。", 7f, MeleeMotion.Smash, hoe);
        WeaponData eSickle = Weapon("E_Sickle", "sickle", "草刈り鎌（敵）", "草刈りの鎌。", 5f, MeleeMotion.Swing, sickle);
        WeaponData eFork = Weapon("E_Pitchfork", "pitchfork", "熊手（敵）", "牧夫の熊手。", 6f, MeleeMotion.Thrust, fork);
        WeaponData eAxe = Weapon("E_HandAxe", "hand_axe", "手斧（敵）", "木こりの手斧。", 8f, MeleeMotion.Smash, axe);

        // ─── 敵（脅威C）───
        Enemy("農民", "farmer", "Profile_Farmer", 45f, 0.7f, 8f, 10, EnemyMovementType.Straight, eHoe);
        Enemy("草刈り", "grass_cutter", "Profile_GrassCutter", 28f, 1.1f, 6f, 8, EnemyMovementType.Zigzag, eSickle);
        Enemy("牧夫", "herder", "Profile_Herder", 40f, 0.8f, 7f, 9, EnemyMovementType.Straight, eFork);
        Enemy("木こり", "woodcutter", "Profile_Woodcutter", 65f, 0.55f, 10f, 12, EnemyMovementType.Straight, eAxe);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("1章の敵と武器を作成しました（武器：" + WeaponFolder + "、敵：Assets/Prefab/Enemy）");
    }

    static WeaponData Weapon(string file, string sprite, string name, string description, float power,
                             MeleeMotion motion, WeaponData stealResult)
    {
        return Chapter0SetupMenu.CreateWeapon(file, Chapter0SetupMenu.MeleeTemplate,
            $"Assets/assets/weapons/{sprite}_00.png", Chapter0SetupMenu.LongWeaponScale, name, description, power,
            w =>
            {
                w.meleeMotion = motion;
                w.weaponType = WeaponType.Attack;
                if (stealResult != null)
                {
                    w.stealResult = stealResult;
                    w.stealChance = StealChance;
                }
            }, WeaponFolder);
    }

    static void Enemy(string name, string sprite, string profile, float hp, float speed, float power, int gold,
                      EnemyMovementType movement, WeaponData melee)
    {
        Chapter0SetupMenu.CreateEnemy(name, $"Assets/assets/enemies/{sprite}/{sprite}_00.png", null,
            $"{StoryData}/{profile}.asset", hp, speed, power, gold, movement, null, melee);
    }
}
