using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static ChapterKit;

// ★ 12章（空島）の武器・敵・3ステージを作るメニュー（2026-11-02。案は docs/CHAPTER12_PLAN.md。値は【仮】）
//   武器1：封印の精霊剣（ラスボスの第2形態が落とす）。スキル1：封印の一閃
//   仕組み（Battle/Skills/Chapter12/Chapter12Field.cs）：守りの膜（GuardianMembrane）→ 精霊が倒れるか子孫のHPが半分で第2形態（精霊が剣に変わる）
//   第2形態の子孫は第1形態の絵のまま、近接の武器が封印の精霊剣に変わる（絵の差し替えは無い）
public static class Chapter12SetupMenu
{
    [MenuItem("Tools/ストーリー/12章を作成（武器・敵・ステージ）")]
    static void Create() => Create(false);
    [MenuItem("Tools/ストーリー/12章を作成（Wave も作り直す）")]
    static void CreateAndRebuildWaves()
    {
        if (!EditorUtility.DisplayDialog("12章を作成", "12章の全ステージの Wave を作り直します。手で直した Wave は消えます。", "作り直す", "やめる")) return;
        Create(true);
    }

    static void Create(bool rebuild)
    {
        ChapterKit k = new ChapterKit(12) { rebuildWaves = rebuild, goldReward = 1500, deathCoinReward = 20 };
        string Mt = Chapter0SetupMenu.MeleeTemplate;
        WeaponElement M = WeaponElement.Magic;

        WeaponData spiritSword = k.Weapon("SealingSpiritSword", "sealing_spirit_sword", "封印の精霊剣", "精霊が姿を変えた剣。魔法の武器。当てた敵を鎖の光で封じ、短い間動けなくする。", WeaponRarity.SR, M, Mt, LongScale, w =>
        {
            Melee(w, MeleeMotion.Swing, WeaponType.Attack); Orbit(w, 1.5f, 0.85f, 70f, 110f, 0.3f); Shape(w, 1f, 0f); Timing(w, 2.4f, 0.1f, 1.1f, 1.5f);
            Power(w, 48f, 0.9f, 0.4f); Hits(w, 2); w.slashRadius = 1.5f; Targets(w, 4); w.hitKnockback = 2f; w.stunOnHit = 0.6f;
            Engrave(w, (UniqueEffectType.DefenseDown, 0.5f, 3f), (UniqueEffectType.SlowEnemy, 0.4f, 2f), (UniqueEffectType.Lifesteal, 0.1f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
        });
        WeaponData eSpiritSword = k.EnemyCopy(spiritSword);
        WeaponData eCrudeSpear = Load("Assets/Resources/WeaponData/Chapter0/E_CrudeSpear.asset"), eCrudeBow = Load("Assets/Resources/WeaponData/Chapter0/E_CrudeBow.asset"),
            eWooden = Load("Assets/Resources/WeaponData/Chapter1/E_WoodenSword.asset"), eBarrier = Load("Assets/Resources/WeaponData/Chapter5/E5_BarrierGrimoire.asset");

        EnemyMovementType St = EnemyMovementType.Straight, Kd = EnemyMovementType.KeepDistance, Ch = EnemyMovementType.Charge;
        GameObject watchSpear = k.Enemy("勇者の村の見張り役（槍）", "c12_watch_spear", "Profile_C12WatchSpear", EnemyClass.C, 420f, 0.7f, 30f, 50, 12f, St, null, eCrudeSpear);
        GameObject watchBow = k.Enemy("勇者の村の見張り役（弓）", "c12_watch_bow", "Profile_C12WatchBow", EnemyClass.C, 300f, 0.6f, 30f, 50, 6f, Kd, eCrudeBow, null);
        GameObject guardian = k.Enemy("精霊の守り手", "c12_spirit_guardian", "Profile_C12Guardian", EnemyClass.B, 1800f, 0.65f, 40f, 220, 16f, Ch, null, eWooden, o => Big(o, 0.46f));
        GameObject spirit = k.Enemy("精霊", "c12_spirit", "Profile_C12Spirit", EnemyClass.B, 1600f, 0.55f, 30f, 0, 10f, Kd, eBarrier, null, o => Big(o, 0.45f));
        GameObject descendant = k.Enemy("勇者の子孫", "c12_hero_descendant", "Profile_C12Descendant", EnemyClass.A, 4200f, 0.75f, 46f, 500, 20f, Ch, null, eWooden, o => { Big(o, 0.5f); Membrane(o, eSpiritSword, k.Fx("effect_a")); Drops(o, 1f, spiritSword); });
        k.Portrait("Profile_C12Descendant", "hero_descendant"); k.Portrait("Profile_C12Spirit", "original_spirit");
        foreach (string p in new[] { "Profile_C12Guardian", "Profile_C12Descendant" }) Entrance(p);

        Chapter12SkillsMenu.Build();

        ContinentData continent = k.Continent();
        if (continent == null) return;
        GroundLayerSet gSky = k.Layers("SkyIsland", 13001, "ground_sky_island"), gTemple = k.Layers("Temple", 13002, "ground_temple");
        GroundObjectSet oSky = k.Objects("SkyIsland", 23001, 0.14f, "sky_island"), oTemple = k.Objects("Temple", 23002, 0.12f, "temple");
        k.Tune(oSky, "sky_island", "floating_rock", 0.6f, 2.6f, 0.3f); k.Tune(oTemple, "temple", "sealing_pillar", 0.5f, 2.8f, 0.3f);

        // 前の章の強い敵（あれば混ぜる）
        GameObject[] veterans = Vets("英霊の槍兵", "英霊の聖騎士", "剣の精霊兵", "術の精霊", "竜の戦士", "修行僧", "棍棒の戦士", "商会の用心棒", "王国の兵（剣）", "雪原の兵", "ドワーフの石弓兵", "エルフの弓兵", "見回り兵_槍");

        (GameObject, int, FormationRank) F(GameObject g, int c, FormationRank r) => (g, c, r);
        List<StageData> stages = new List<StageData>
        {
            k.Stage(1, "雲の古道", "雲の上の古い石の道と浮かぶ岩。勇者の村の見張り役と、これまでの章の強い敵が混ざる総力戦。", "cloud_road", gSky, oSky, new Vector2(0.30f, 0.30f), 18.5f, 6.0f, st =>
            {
                Wave(st, "古道の入口", 2.8f, 0.45f, 1, F(watchSpear, 2, Fr), F(watchBow, 1, Bk));
                Wave(st, "浮かぶ岩", 2.6f, 0.5f, 2, F(watchSpear, 2, Fr), F(watchBow, 2, Bk), F(Pick(veterans, 0, watchSpear), 1, Fr), F(Pick(veterans, 1, watchBow), 1, Mi));
                Wave(st, "雲の切れ間", 2.6f, 0.5f, 2, F(Pick(veterans, 2, watchSpear), 2, Fr), F(Pick(veterans, 3, watchBow), 1, Bk), F(watchSpear, 1, Fr), F(watchBow, 1, Bk));
                Wave(st, "古道の中ほど", 2.6f, 0.5f, 2, F(Pick(veterans, 4, watchSpear), 1, Fr), F(Pick(veterans, 5, watchBow), 1, Bk), F(Pick(veterans, 6, watchSpear), 1, Fr), F(watchBow, 2, Bk));
                Wave(st, "古道の奥", 2.6f, 0.5f, 3, F(Pick(veterans, 7, watchSpear), 1, Fr), F(Pick(veterans, 8, watchSpear), 1, Fr), F(Pick(veterans, 9, watchBow), 1, Bk), F(watchSpear, 2, Fr), F(watchBow, 1, Bk));
            }, st => k.Piece(st, "sky_island", "stone_archway", 2.4f, 6.5f)),
            k.Stage(2, "精霊の神殿", "白い石の神殿と光る紋様。精霊の守り手は勇者の村の出身で、精霊の力を少し借りる。", "spirit_temple", gTemple, oTemple, new Vector2(0.55f, 0.55f), 19.0f, 6.1f, st =>
            {
                Wave(st, "神殿の前", 2.8f, 0.45f, 1, F(watchSpear, 2, Fr), F(watchBow, 2, Bk));
                WaveData boss = Wave(st, "精霊の守り手", 2.8f, 0.4f, 1, F(guardian, 1, N0), F(watchSpear, 2, N0), F(watchBow, 1, N0));
                Reinforce(boss, 12f, 2, 10f, watchSpear, watchBow);
            }, st => k.Piece(st, "temple", "spirit_statue", 0f, 7.0f)),
            k.Stage(3, "封印の祭壇", "島の頂の祭壇。勇者の子孫と精霊。精霊が子孫に守りの膜を張るので、精霊に当てて膜を割ってから子孫を削れ。精霊が倒れるか子孫のHPが半分を切ると、精霊が剣に変わる。", "sealing_altar", gTemple, oTemple, new Vector2(0.70f, 0.85f), 19.5f, 6.2f, st =>
            {
                Wave(st, "祭壇の階段", 2.8f, 0.45f, 1, F(watchSpear, 2, Fr), F(watchBow, 1, Bk), F(Pick(veterans, 0, watchSpear), 1, Fr));
                WaveData last = Wave(st, "勇者の子孫と精霊", 2.8f, 0.4f, 1, F(descendant, 1, N0), F(spirit, 1, N0), F(watchSpear, 1, N0), F(watchBow, 1, N0));
                Reinforce(last, 12f, 2, 10f, watchSpear, watchBow);
            }, st => k.Piece(st, "temple", "sealing_pillar", -2.4f, 7.0f)),
        };
        continent.stages = stages;
        EditorUtility.SetDirty(continent);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("12章を作成しました（C12_Stage01〜03）");
    }

    static GameObject[] Vets(params string[] names)
    {
        List<GameObject> list = new List<GameObject>();
        foreach (string n in names) { GameObject g = LoadEnemy(n); if (g != null) list.Add(g); }
        return list.ToArray();
    }
    static GameObject Pick(GameObject[] vets, int i, GameObject fallback) => vets.Length > 0 ? vets[i % vets.Length] : fallback;

    // 守りの膜（第2形態で封印の精霊剣に持ち替える）
    static void Membrane(GameObject obj, WeaponData phase2Weapon, Sprite membrane)
    {
        GuardianMembrane m = obj.GetComponent<GuardianMembrane>();
        if (m == null) m = obj.AddComponent<GuardianMembrane>();
        m.partnerName = "精霊"; m.rearmSeconds = 6f; m.takenWhileGuarded = 0.05f; m.phase2Weapon = phase2Weapon; m.membraneSprite = membrane;
    }
}
