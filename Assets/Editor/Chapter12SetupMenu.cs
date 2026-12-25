using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static ChapterKit;

// ★ 12章（空島）の武器・敵・3ステージを作るメニュー（2026-11-02。案は docs/CHAPTER12_PLAN.md。値は【仮】）
//   武器7（2026-11-09 作り直し）：天翔の風槍・大地の守護盾・星光の魔杖・月影の魔盾・血盟の聖典・血盟の聖弓・聖樹の木剣（勇者の子孫の第2形態が落とす）。封印の精霊剣はやめた。スキル1：封印の一閃
//   仕組み（Battle/Skills/Chapter12/Chapter12Field.cs）：守りの膜（GuardianMembrane）→ 精霊が倒れるか子孫のHPが半分で第2形態（精霊が剣に変わる）
//   第2形態の子孫は第1形態の絵のまま、近接の武器が聖樹の木剣に変わる（絵の差し替えは無い）。仕組みは Battle/Weapons/Chapter12/（WindGust・Starfall・ShadowPool・BloodMark）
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
        string Rt = Chapter0SetupMenu.RangedTemplate, Mt = Chapter0SetupMenu.MeleeTemplate, Dt = Chapter0SetupMenu.DefenseMeleeTemplate;

        // ━━━ 武器（2026-11-09 作り直し。docs/WEAPON_128_TALLY.md の12章。やめる1（封印の精霊剣）・足す7。一般の武器は無い）━━━
        // 絵は Assets/assets/weapons/v2/ch12_*.png。光・星・風・岩・月影。聖なる血＝明るい赤に金の光
        // 持ち手：天翔の風槍＝見張り役（槍）、血盟の聖弓＝見張り役（弓）、大地の守護盾＝精霊の守り手、血盟の聖典＝精霊、聖樹の木剣＝勇者の子孫の第2形態（倒すと手に入る）
        //   星光の魔杖（星輝の精霊ルミエル）・月影の魔盾（月影の精霊セレネア）は敵の絵が無いので持ち手なし（作るのは精霊の絵ができてから）
        Vector2 L = new Vector2(0.4f, 0.4f), M = new Vector2(0.55f, 0.55f), S = new Vector2(0.5f, 0.5f), Bs = new Vector2(0.45f, 0.45f);
        WeaponData windSpear = k.Weapon("SkyWindSpear", "v2:ch12_sky_wind_spear_idle", "天翔の風槍", "風翔の精霊エアリアの槍。貫いた敵から風に乗って次の敵へ跳び、最大3体を威力を落とさず渡る。投げている間は手元が空。", WeaponRarity.SR, WeaponElement.Physical, ThrowTemplate, L, w =>
        {
            Ranged(w, RangedMotion.Throw, WeaponType.Attack); Orbit(w, 1.3f, 2.5f, 70f, 50f, 0.3f); Timing(w, 7.0f, 0.1f, 1.3f, 1.7f);
            Power(w, 34f, 0.7f, 0.3f); Shot(w, 14f, 0f, 1, 1.0f); w.windJumps = 3; w.alwaysPierce = true; w.hideWhileFlying = true;
            Art(w, bullet: "ch12_sky_wind_spear_idle", bulletScale: 0.5f, placed: new[] { "ch12_sky_wind_spear_gust" });
            Engrave(w, (UniqueEffectType.Homing, 2f, 0f), (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.Lifesteal, 0.08f, 0f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f));
        });
        WeaponData earthShield = k.Weapon("EarthGuardianShield", "v2:ch12_earth_guardian_shield_idle", "大地の守護盾", "岩盾の精霊ガルディアの盾。物理の守り。盾の前に岩を置く。岩はHP（一撃×12）を持ち、当たった弾のHP分だけ削れる。削り切られると砕けて周りの敵にダメージ、次の岩まで間がある。", WeaponRarity.SR, WeaponElement.Physical, Rt, S, w =>
        {
            Ranged(w, RangedMotion.Cast, WeaponType.Defense); Orbit(w, 1.1f, 2.0f, 70f, 50f, 0.3f); Timing(w, 5.0f, 0.1f, 1.6f, 2.6f);
            Power(w, 16f, 0.35f, 0.1f); Shot(w, 10f, 0f, 1, 0.3f); w.blockMultiplier = 12f;
            w.barrierPanels = 1; w.barrierHits = 1; w.barrierSeconds = 10f; w.barrierPooled = true; w.barrierBreakRate = 0.3f;
            Art(w, placed: new[] { "ch12_earth_guardian_shield_rock_1", "ch12_earth_guardian_shield_rock_2", "ch12_earth_guardian_shield_rock_3" }, split: "ch12_earth_guardian_shield_rock_break");
            Engrave(w, (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.SlowEnemy, 0.5f, 2f), (UniqueEffectType.Reflect, 1f, 0f));
        });
        WeaponData starStaff = k.Weapon("StarlightMagicStaff", "v2:ch12_starlight_magic_staff_idle", "星光の魔杖", "星輝の精霊ルミエルの杖。魔法の武器。星の光を射程内の敵全員に一度に降らせる。1体あたりの威力は低いが取りこぼさない。", WeaponRarity.SR, WeaponElement.Magic, Rt, L, w =>
        {
            Ranged(w, RangedMotion.Cast, WeaponType.Attack); Orbit(w, 1.3f, 2.6f, 65f, 45f, 0.3f); Timing(w, 7.0f, 0.1f, 1.6f, 2.0f);
            Power(w, 14f, 0.3f, 0.1f); Shot(w, 12f, 0f, 1, 0.5f); w.starfallAll = true;
            Art(w, attack: "ch12_starlight_magic_staff_lit", placed: new[] { "ch12_starlight_magic_staff_starfall" });
            Engrave(w, (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.Explosion, 1.2f, 0f));
        });
        WeaponData moonShield = k.Weapon("MoonShadowShield", "v2:ch12_moon_shadow_shield_idle", "月影の魔盾", "月影の精霊セレネアの盾。魔法の守り。盾の前の魔法弾を影に沈め、沈めている2秒の間、盾の防ぐ力（一撃×10）で削り続ける。削り切れなければ元の場所に戻ってくる。一度に沈めるのは3発まで。", WeaponRarity.SR, WeaponElement.Magic, Dt, S, w =>
        {
            Melee(w, MeleeMotion.Bash, WeaponType.Defense); Orbit(w, 1.1f, 0.75f, 80f, 110f, 0.25f); Shape(w, 1f, 0f); Timing(w, 1.8f, 0.08f, 0.8f, 1.1f);
            Power(w, 16f, 0.35f, 0.1f); Hits(w, 1); w.blockMultiplier = 10f; w.slashRadius = 1.1f; w.hitKnockback = 2f; w.shadowSinkSeconds = 2f;
            Art(w, placed: new[] { "ch12_moon_shadow_shield_pool" });
            Engrave(w, (UniqueEffectType.SlowEnemy, 0.5f, 2f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.06f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
        });
        WeaponData scripture = k.Weapon("BloodPactScripture", "v2:ch12_blood_pact_scripture_idle", "血盟の聖典", "勇者の仲間の魔術師の聖典。血の武器。玉を当てた敵に血の印を刻み、印のある敵はこちらの血の武器全部から受けるダメージが+3割（4秒）。1発で最大HPの1%を払う。", WeaponRarity.SR, WeaponElement.Blood, Rt, Bs, w =>
        {
            Ranged(w, RangedMotion.Cast, WeaponType.Attack); Orbit(w, 1.2f, 2.4f, 75f, 55f, 0.3f); Timing(w, 6.0f, 0.1f, 1.1f, 1.5f);
            Power(w, 18f, 0.4f, 0.1f); Shot(w, 12f, 0f, 1, 0.6f); w.bloodCost = 0.01f; w.bloodMarkSeconds = 4f; w.bloodMarkRate = 0.3f;
            Art(w, attack: "ch12_blood_pact_scripture_open", bullet: "ch12_blood_pact_scripture_bullet_orb", bulletScale: 0.9f, placed: new[] { "ch12_blood_pact_scripture_mark" });
            Engrave(w, (UniqueEffectType.Homing, 3f, 0f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.05f, 0f));
        });
        WeaponData holyBow = k.Weapon("BloodPactHolyBow", "v2:ch12_blood_pact_holy_bow_idle", "血盟の聖弓", "勇者の仲間の射手の弓。血の武器。自分の残りHPの割合で性格が変わる。満タンに近いほど速く連射し、減るほど連射が落ちて1発が重くなる（総ダメージはほぼ同じ）。1発で最大HPの1%を払う。", WeaponRarity.SR, WeaponElement.Blood, Rt, L, w =>
        {
            Ranged(w, RangedMotion.Draw, WeaponType.Attack); Orbit(w, 1.2f, 2.5f, 75f, 50f, 0.3f); Timing(w, 6.0f, 0.1f, 0.9f, 1.2f);
            Power(w, 20f, 0.45f, 0.2f); Shot(w, 15f, 0f, 1, 0.5f); w.bloodCost = 0.01f; w.hpRatioTempo = true;
            Art(w, attack: "ch12_blood_pact_holy_bow_attack", bullet: "ch12_blood_pact_holy_bow_bullet_arrow", bulletScale: 1.1f, bigShot: "ch12_blood_pact_holy_bow_bullet_heavy");
            Engrave(w, (UniqueEffectType.Penetrate, 1f, 0f), (UniqueEffectType.Homing, 2f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.06f, 0f));
        });
        WeaponData holySword = k.Weapon("HolyTreeWoodenSword", "v2:ch12_holy_tree_wooden_sword_idle", "聖樹の木剣", "封界の精霊アステリアが姿を変えた、古木の木剣の最終形。血の守り。弾を払う一振りが敵にも当たり、払った弾のHPの分だけその一振りの敵へのダメージが増える。血の守りなので全属性を払える。払うたび最大HPの1%を払う。", WeaponRarity.SR, WeaponElement.Blood, Dt, M, w =>
        {
            Melee(w, MeleeMotion.Swing, WeaponType.Defense); Orbit(w, 1.4f, 0.8f, 90f, 130f, 0.25f); Shape(w, 1f, 0f); Timing(w, 2.0f, 0.08f, 0.9f, 1.2f);
            Power(w, 36f, 0.75f, 0.3f); Hits(w, 2); w.blockMultiplier = 4f; w.slashRadius = 1.2f; Targets(w, 3); w.hitKnockback = 2f; w.blockOnly = false; w.bloodCost = 0.01f; w.blockToPower = true;
            Art(w, attack: "ch12_holy_tree_wooden_sword_attack");
            Engrave(w, (UniqueEffectType.DefenseDown, 0.5f, 3f), (UniqueEffectType.Lifesteal, 0.1f, 0f), (UniqueEffectType.SlowEnemy, 0.5f, 2f), (UniqueEffectType.ExtraSlash, 1f, 0f));
        });
        WeaponData eWindSpear = k.EnemyCopy(windSpear), eEarthShield = k.EnemyCopy(earthShield), eStarStaff = k.EnemyCopy(starStaff), eMoonShield = k.EnemyCopy(moonShield),
            eScripture = k.EnemyCopy(scripture), eHolyBow = k.EnemyCopy(holyBow), eHolySword = k.EnemyCopy(holySword);
        WeaponData eWooden = Load("Assets/Resources/WeaponData/Chapter1/E_WoodenSword.asset");   // 勇者の子孫の第1形態（古木の木剣）

        EnemyMovementType St = EnemyMovementType.Straight, Kd = EnemyMovementType.KeepDistance, Ch = EnemyMovementType.Charge;
        GameObject watchSpear = k.Enemy("勇者の村の見張り役（槍）", "c12_watch_spear", "Profile_C12WatchSpear", EnemyClass.C, 420f, 0.7f, 30f, 50, 12f, Kd, eWindSpear, null);
        GameObject watchBow = k.Enemy("勇者の村の見張り役（弓）", "c12_watch_bow", "Profile_C12WatchBow", EnemyClass.C, 300f, 0.6f, 30f, 50, 6f, Kd, eHolyBow, null);
        GameObject guardian = k.Enemy("精霊の守り手", "c12_spirit_guardian", "Profile_C12Guardian", EnemyClass.A, 1800f, 0.65f, 40f, 220, 16f, Kd, eEarthShield, null, o => Big(o, 0.46f));
        GameObject spirit = k.Enemy("精霊", "c12_spirit", "Profile_C12Spirit", EnemyClass.B, 1600f, 0.55f, 30f, 0, 10f, Kd, eScripture, null, o => Big(o, 0.45f));
        GameObject descendant = k.Enemy("勇者の子孫", "c12_hero_descendant", "Profile_C12Descendant", EnemyClass.SSS, 4200f, 0.75f, 46f, 500, 20f, Ch, null, eWooden, o => { Big(o, 0.5f); Membrane(o, eHolySword, k.Fx("effect_a")); Drops(o, 1f, holySword); });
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

    // 守りの膜（第2形態で聖樹の木剣に持ち替える）
    static void Membrane(GameObject obj, WeaponData phase2Weapon, Sprite membrane)
    {
        GuardianMembrane m = obj.GetComponent<GuardianMembrane>();
        if (m == null) m = obj.AddComponent<GuardianMembrane>();
        m.partnerName = "精霊"; m.rearmSeconds = 6f; m.takenWhileGuarded = 0.05f; m.phase2Weapon = phase2Weapon; m.membraneSprite = membrane;
    }
}
