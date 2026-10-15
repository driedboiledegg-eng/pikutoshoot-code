using System.IO;
using UnityEditor;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 0章（封印跡）の敵と武器を、素材から一括で作るメニュー
//
// 「Tools/ストーリー/0章の敵と武器を作成」
//   武器（プレイヤー用）：木の枝・石（最初の武器）、粗末な弓・粗末な槍（初めて奪う武器）
//   武器（敵用）        ：粗末な弓・粗末な槍。奪うと上のプレイヤー用になる（0章は必ず奪える）
//   敵                  ：見回り兵（脅威C）、名もなき民 頭巾・麦わら（脅威D、武器なし）
//
// 既存の武器・敵をひな形にして複製する（数値の初期値はひな形のまま、名前・見た目・強さだけ変える）。
// ★ 既にあるファイルは上書きしない（調整した数値を消さないため）。見た目（画像）だけ入れ直す。
//    作り直したい時は、そのファイルを消してから実行する。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter0SetupMenu
{
    const string WeaponFolder = "Assets/Resources/WeaponData/Chapter0";
    const string EnemyFolder = "Assets/Prefab/Enemy";
    const string ProjectileFolder = "Assets/Prefab/Projectile";

    // ひな形
    const string MeleeTemplate = "Assets/Resources/WeaponData/Prototype_Weapon/P_A_M_GreatstSword.asset";
    const string RangedTemplate = "Assets/Resources/WeaponData/Prototype_Weapon/P_A_R_PracticeBow.asset";
    const string EnemyBowTemplate = "Assets/Resources/WeaponData/EnemyWeapon/EnemyBow.asset";
    const string EnemyTemplate = "Assets/Prefab/Enemy/弓兵.prefab";

    // 素材
    const string SpriteStick = "Assets/assets/weapons/stick_00.png";
    const string SpriteStone = "Assets/assets/weapons/stone_00.png";
    const string SpriteBow = "Assets/assets/weapons/crude_bow_00.png";
    const string SpriteSpear = "Assets/assets/weapons/crude_spear_00.png";
    const string SpritePatrol = "Assets/assets/enemies/patrol/patrol_00.png";
    const string SpriteHood = "Assets/assets/enemies/nameless/nameless_hood_00.png";
    const string SpriteStraw = "Assets/assets/enemies/nameless/nameless_straw_00.png";
    const string ProfilePatrol = "Assets/Resources/StoryData/Profile_Patrol.asset";
    const string ProfileNameless = "Assets/Resources/StoryData/Profile_Nameless.asset";

    // 武器の画像は長さ約100px。この倍率で画面に約28px（見習いの弓と同じくらい）
    static readonly Vector2 LongWeaponScale = new Vector2(0.28f, 0.28f);
    static readonly Vector2 StoneScale = new Vector2(0.5f, 0.5f);

    [MenuItem("Tools/ストーリー/0章の敵と武器を作成")]
    static void Create()
    {
        EnsureFolder(WeaponFolder);
        EnsureFolder(ProjectileFolder);

        // ─── プレイヤー用 ───
        GameObject stoneProjectile = CreateStoneProjectile();

        WeaponData stick = CreateWeapon("P_Stick", MeleeTemplate, SpriteStick, LongWeaponScale,
            "木の枝", "封印跡に落ちていた木の枝。振り回すしかない。", 6f, w => { });
        WeaponData stone = CreateWeapon("P_Stone", RangedTemplate, SpriteStone, StoneScale,
            "石", "封印跡に落ちていた石。投げるしかない。", 5f, w =>
            {
                if (stoneProjectile != null) w.projectilePrefab = stoneProjectile;
            });
        WeaponData bow = CreateWeapon("P_CrudeBow", RangedTemplate, SpriteBow, LongWeaponScale,
            "粗末な弓", "枝と紐で作った弓。見回り兵が持っていた。", 10f, w => { });
        WeaponData spear = CreateWeapon("P_CrudeSpear", MeleeTemplate, SpriteSpear, LongWeaponScale,
            "粗末な槍", "棒の先に石を縛りつけた槍。見回り兵が持っていた。", 12f, w => { });

        // ─── 敵用（奪うとプレイヤー用になる。0章では必ず奪える）───
        WeaponData enemyBow = CreateWeapon("E_CrudeBow", EnemyBowTemplate, SpriteBow, LongWeaponScale,
            "粗末な弓（敵）", "見回り兵の弓。", 6f, w =>
            {
                w.stealResult = bow;
                w.stealChance = 1f;
            });
        WeaponData enemySpear = CreateWeapon("E_CrudeSpear", MeleeTemplate, SpriteSpear, LongWeaponScale,
            "粗末な槍（敵）", "見回り兵の槍。", 6f, w =>
            {
                w.stealResult = spear;
                w.stealChance = 1f;
                w.shopPrice = 0;
            });

        // ─── 敵 ───
        CreateEnemy("見回り兵", SpritePatrol, ProfilePatrol, 40f, 0.7f, 8f, 10, EnemyMovementType.Straight, enemyBow, enemySpear);
        CreateEnemy("名もなき民_頭巾", SpriteHood, ProfileNameless, 20f, 0.6f, 6f, 5, EnemyMovementType.Straight, null, null);
        CreateEnemy("名もなき民_麦わら", SpriteStraw, ProfileNameless, 20f, 0.6f, 6f, 5, EnemyMovementType.Zigzag, null, null);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("0章の敵と武器を作成しました（武器：" + WeaponFolder + "、敵：" + EnemyFolder + "）");
    }

    // ━━━ 武器 ━━━
    static WeaponData CreateWeapon(string fileName, string templatePath, string spritePath, Vector2 scale,
        string displayName, string description, float basePower, System.Action<WeaponData> setup)
    {
        string path = $"{WeaponFolder}/{fileName}.asset";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        if (sprite == null) Debug.LogWarning($"画像が見つかりません：{spritePath}（Unityに取り込まれているか確認）");

        WeaponData existing = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
        if (existing != null)
        {
            // 既にある：見た目だけ入れ直す
            existing.weaponSprite = sprite;
            existing.iconSprite = sprite;
            EditorUtility.SetDirty(existing);
            return existing;
        }

        WeaponData template = AssetDatabase.LoadAssetAtPath<WeaponData>(templatePath);
        if (template == null)
        {
            Debug.LogError($"ひな形が見つかりません：{templatePath}");
            return null;
        }

        WeaponData w = Object.Instantiate(template);
        w.name = fileName;
        w.weaponName = displayName;
        w.description = description;
        w.rarity = WeaponRarity.C;
        w.shopPrice = 0;
        w.weaponSprite = sprite;
        w.iconSprite = sprite;
        w.weaponScale = scale;
        w.element = WeaponElement.Physical;
        w.stealResult = null;

        // 強さ：Lv1 を basePower にして、レベルごとに2割ずつ上げる
        if (w.levelData != null)
            for (int i = 0; i < w.levelData.Length; i++)
                if (w.levelData[i] != null)
                    w.levelData[i].attackPower = Mathf.Round(basePower * (1f + 0.2f * i));

        setup(w);
        AssetDatabase.CreateAsset(w, path);
        return w;
    }

    // 石の弾：練習の弓の矢をひな形に、見た目だけ石にする
    static GameObject CreateStoneProjectile()
    {
        string path = $"{ProjectileFolder}/Projectile_Stone.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;

        WeaponData bowTemplate = AssetDatabase.LoadAssetAtPath<WeaponData>(RangedTemplate);
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteStone);
        if (bowTemplate == null || bowTemplate.projectilePrefab == null || sprite == null) return null;

        GameObject obj = Object.Instantiate(bowTemplate.projectilePrefab);
        obj.name = "Projectile_Stone";
        obj.transform.localScale = new Vector3(0.5f, 0.5f, 1f);
        SpriteRenderer sr = obj.GetComponentInChildren<SpriteRenderer>();
        if (sr != null)
        {
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Simple;
        }
        BoxCollider2D box = obj.GetComponent<BoxCollider2D>();
        if (box != null) box.size = new Vector2(0.8f, 0.8f);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(obj, path);
        Object.DestroyImmediate(obj);
        return prefab;
    }

    // ━━━ 敵 ━━━
    static void CreateEnemy(string name, string spritePath, string profilePath,
        float hp, float speed, float power, int gold, EnemyMovementType movement,
        WeaponData rangedWeapon, WeaponData meleeWeapon)
    {
        string path = $"{EnemyFolder}/{name}.prefab";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        if (sprite == null) Debug.LogWarning($"画像が見つかりません：{spritePath}（Unityに取り込まれているか確認）");

        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
        {
            // 既にある：見た目だけ入れ直す
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            SetBodySprite(contents, sprite);
            PrefabUtility.SaveAsPrefabAsset(contents, path);
            PrefabUtility.UnloadPrefabContents(contents);
            return;
        }

        GameObject template = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyTemplate);
        if (template == null)
        {
            Debug.LogError($"ひな形が見つかりません：{EnemyTemplate}");
            return;
        }

        GameObject obj = Object.Instantiate(template);
        obj.name = name;
        SetBodySprite(obj, sprite);

        EnemyController ec = obj.GetComponent<EnemyController>();
        ec.profile = AssetDatabase.LoadAssetAtPath<EnemyProfile>(profilePath);
        ec.maxHP = hp;
        ec.moveSpeed = speed;
        ec.basePower = power;
        ec.goldDrop = gold;
        ec.movementType = movement;
        ec.dropItems.Clear();   // 持っていない物は落とさない
        ec.dropSkills.Clear();
        if (ec.encyclopedia != null)
        {
            ec.encyclopedia.displayName = name;
            ec.encyclopedia.icon = sprite;
        }

        // 武器：遠距離（EnemyWeapon）はひな形の弓兵に付いている。無ければ外す
        EnemyWeapon ranged = obj.GetComponent<EnemyWeapon>();
        if (rangedWeapon != null && ranged != null) ranged.weaponData = rangedWeapon;
        else if (ranged != null) Object.DestroyImmediate(ranged);

        if (meleeWeapon != null)
        {
            EnemyMeleeWeapon melee = obj.AddComponent<EnemyMeleeWeapon>();
            melee.weaponData = meleeWeapon;
            melee.weaponOffset = new Vector2(-0.5f, 0f);   // 弓と反対の手に
        }

        PrefabUtility.SaveAsPrefabAsset(obj, path);
        Object.DestroyImmediate(obj);
    }

    // 体の画像（HPバー以外の SpriteRenderer）を差し替える
    static void SetBodySprite(GameObject root, Sprite sprite)
    {
        if (sprite == null) return;
        foreach (SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.GetComponentInParent<Canvas>() != null) continue;
            sr.sprite = sprite;
            return;
        }
    }

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();
    }
}
