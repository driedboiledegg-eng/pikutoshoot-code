using UnityEditor;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 魔物使いの武器「ボロボロの魔導書」を作って持たせる（2026-10-23。値は【仮】）
//
// 「Tools/ストーリー/魔物使いに魔導書を持たせる」
//   ・P_BeastGrimoire（プレイヤー用）と E_BeastGrimoire（敵用。倒すと奪える）を Chapter1 に作る
//   ・攻撃：葉の球を2つ続けて放つ（WeaponData.burstCount = 2）。念じる動き（Cast）
//   ・弾：Projectile_LeafOrb。葉の球の絵（assets/weapons/leaf_orb_0〜2.png。3コマで回る）があれば使い、無ければ青の魔導書の弾を緑に染める
//   ・武器の絵：assets/weapons/beast_grimoire_00.png（アイコンは beast_grimoire_icon.png）があれば使い、無ければ青の魔導書の絵を借りる
//   ・魔族の動物使いに EnemyWeapon（E_BeastGrimoire）を付ける
// 絵が届いたら、もう一度実行すると差し替わる。何度実行しても同じ値になる。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class BeastGrimoireMenu
{
    const string Chapter1 = "Assets/Resources/WeaponData/Chapter1";
    const string PlaceholderWeapon = "Assets/Resources/WeaponData/Prototype_Weapon/M_A_R_AzureGrimoire.asset";
    const string BookSpritePath = "Assets/assets/weapons/beast_grimoire_00.png";
    const string IconSpritePath = "Assets/assets/weapons/beast_grimoire_icon.png";
    const string OrbSpritePath = "Assets/assets/weapons/leaf_orb_{0}.png";   // 3コマ（0〜2）で回る
    const int OrbFrames = 3;
    const string OrbPrefabPath = "Assets/Prefab/Projectile/Projectile_LeafOrb.prefab";
    const string TamerPath = "Assets/Prefab/Enemy/魔族の動物使い.prefab";
    static readonly Color LeafGreen = new Color(0.55f, 1f, 0.45f, 1f);

    [MenuItem("Tools/ストーリー/魔物使いに魔導書を持たせる")]
    static void Apply()
    {
        WeaponData placeholder = AssetDatabase.LoadAssetAtPath<WeaponData>(PlaceholderWeapon);
        Sprite book = AssetDatabase.LoadAssetAtPath<Sprite>(BookSpritePath);
        Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>(IconSpritePath);
        if (book == null && placeholder != null) book = placeholder.weaponSprite;
        if (icon == null) icon = book;
        GameObject orb = LeafOrb(placeholder);

        WeaponData player = Make($"{Chapter1}/P_BeastGrimoire.asset", w =>
        {
            w.weaponName = "ボロボロの魔導書";
            w.description = "魔物使いが持っていた、破れかけの魔導書。葉の球を2つ続けて放つ。【性能は仮】";
            w.rarity = WeaponRarity.SR;
            w.shopPrice = 0;
            Common(w, book, icon, orb);
            w.attackRange = 5.85f;   // 2026-10-26 射程 ×1.3
            Timing(w, 0.35f, 1.3f, 1.85f);   // 3.5秒に1回、2発
            Levels(w, 18f, 0.5f);   // 2026-10-26 遠距離 ×1.4 → ×0.9   // 2026-10-25：攻撃力の計算の変更に合わせた（11・0.6 → 18・0.4）
            WeaponPersonalityMenu.EngraveGrimoire(w);   // 2026-10-26：刻印
            w.defaultRadius = 1.2f; w.altRadius = 2.5f;
            w.orbitSpeed = 70f; w.orbitSpeedAtMax = 45f; w.radiusChangeTime = 0.35f;
            w.orbitShape = OrbitShape.Ellipse; w.orbitEllipseRatio = 0.85f; w.orbitPrecessionSpeed = 12f;
            w.stealResult = null;
        });

        WeaponData enemy = Make($"{Chapter1}/E_BeastGrimoire.asset", w =>
        {
            w.weaponName = "ボロボロの魔導書（敵）";
            w.description = "魔物使いの魔導書。";
            w.rarity = WeaponRarity.SR;
            w.shopPrice = 0;
            Common(w, book, icon, orb);
            w.attackRange = 6f;
            Timing(w, 0.5f, 1.6f, 2.0f);
            Levels(w, 3f, 0.25f);   // 強すぎたので下げた（2026-10-23）。魔物使いの基礎攻撃力も 14→11
            w.stealResult = player;
            w.stealChance = 0.15f;   // 2026-10-26：0.35→0.15
        });

        AttachToTamer(enemy);
        AssetDatabase.SaveAssets();
        Debug.Log("魔物使いに「ボロボロの魔導書」を持たせました（葉の球を2つ続けて放つ。値は【仮】）");
    }

    static void Common(WeaponData w, Sprite book, Sprite icon, GameObject orb)
    {
        w.weaponSprite = book;
        w.iconSprite = icon;
        // 新しい本の絵（72ドット・32ドットで1）は 0.45 で盾くらいの大きさ。仮の青の魔導書は 0.4
        // ★ 2026-10-30：盾より大きかったので、ひと回り小さく（0.45 → 0.34）
        w.weaponScale = book != null && book.pixelsPerUnit < 64f ? new Vector2(0.34f, 0.34f) : new Vector2(0.3f, 0.3f);
        w.projectilePrefab = orb;
        w.projectileSpeed = 7f;
        w.projectileSpinSpeed = 0f;
        w.element = WeaponElement.Physical;   // 2026-10-25：盾で防げるように物理に（魔物使い戦は盾で耐える持久戦）
        w.weaponType = WeaponType.Attack;
        w.moveType = WeaponMoveType.Ranged;
        w.rangedMotion = RangedMotion.Cast;
        w.burstCount = 2;
        w.burstInterval = 0.2f;
        w.slashCount = 1;
    }

    static void Timing(WeaponData w, float firing, float post, float charging)
    {
        w.firingDuration = firing;
        w.postFireDuration = post;
        w.chargingDuration = charging;
    }

    // Lv1 の威力（1発あたり。レベルごとに2割ずつ上がる）
    static void Levels(WeaponData w, float power, float reference)
    {
        int[] cost = { 0, 300, 700, 1400, 2800 };
        w.levelData = new WeaponLevelData[5];
        for (int i = 0; i < 5; i++)
            w.levelData[i] = new WeaponLevelData
            {
                attackPower = Mathf.Round(power * (1f + 0.4f * i)),   // 2026-10-26：2割→4割
                defensePower = 0f,
                attackReferenceRate = Mathf.Round(reference * (1f + 0.1f * i) * 100f) / 100f,
                criticalRate = 0.08f,
                criticalMultiplier = 2f,
                maxDamagePercent = 100f,
                upgradeCost = cost[i],
            };
    }

    static WeaponData Make(string path, System.Action<WeaponData> setup)
    {
        WeaponData w = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
        bool isNew = w == null;
        if (isNew) w = ScriptableObject.CreateInstance<WeaponData>();
        setup(w);
        if (isNew) AssetDatabase.CreateAsset(w, path);
        EditorUtility.SetDirty(w);
        return w;
    }

    // 葉の球：絵があればそれを、無ければ魔導書の弾を緑に染める
    static GameObject LeafOrb(WeaponData placeholder)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(OrbPrefabPath);
        GameObject obj;
        if (existing != null) obj = PrefabUtility.LoadPrefabContents(OrbPrefabPath);
        else
        {
            if (placeholder == null || placeholder.projectilePrefab == null)
            {
                Debug.LogError("葉の球の元にする弾が見つかりません");
                return null;
            }
            obj = Object.Instantiate(placeholder.projectilePrefab);
        }
        obj.name = "Projectile_LeafOrb";

        Sprite[] frames = new Sprite[OrbFrames];
        for (int i = 0; i < OrbFrames; i++)
            frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(string.Format(OrbSpritePath, i));
        Sprite orbSprite = frames[0];
        SpriteRenderer orbRenderer = obj.GetComponentInChildren<SpriteRenderer>(true);
        foreach (SpriteRenderer sr in obj.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (orbSprite != null && sr == orbRenderer) { sr.sprite = orbSprite; sr.color = Color.white; sr.drawMode = SpriteDrawMode.Simple; }
            else if (orbSprite == null) sr.color = LeafGreen;
        }
        if (orbRenderer != null && orbSprite != null)
        {
            // 葉の球の絵（80x33・中心が球）。弾の大きさを打ち消して、球が 0.35 くらいに見えるように
            obj.transform.localScale = new Vector3(0.35f, 0.35f, 1f);
            if (orbRenderer.transform != obj.transform) orbRenderer.transform.localScale = Vector3.one;
            SpriteFrameLoop loop = orbRenderer.GetComponent<SpriteFrameLoop>();
            if (loop == null) loop = orbRenderer.gameObject.AddComponent<SpriteFrameLoop>();
            loop.frames = frames;
            loop.framesPerSecond = 12f;
            // 当たり判定は球の大きさに
            CircleCollider2D circle = obj.GetComponent<CircleCollider2D>();
            BoxCollider2D box = obj.GetComponent<BoxCollider2D>();
            if (circle != null) { circle.radius = 0.4f; circle.offset = Vector2.zero; }
            if (box != null) { box.size = new Vector2(0.8f, 0.8f); box.offset = Vector2.zero; }
        }
        foreach (TrailRenderer tr in obj.GetComponentsInChildren<TrailRenderer>(true))
        {
            tr.startColor = LeafGreen;
            tr.endColor = new Color(LeafGreen.r, LeafGreen.g, LeafGreen.b, 0f);
        }
        foreach (ParticleSystem ps in obj.GetComponentsInChildren<ParticleSystem>(true))
        {
            ParticleSystem.MainModule main = ps.main;
            main.startColor = LeafGreen;
        }

        // ★ 2026-10-26：葉の球の絵は右向き（頭が右・尾が左）。進む向きに頭を合わせる
        WeaponProjectile wpOrb = obj.GetComponent<WeaponProjectile>();
        if (wpOrb != null) wpOrb.spriteForwardAngle = 0f;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(obj, OrbPrefabPath);
        if (existing != null) PrefabUtility.UnloadPrefabContents(obj);
        else Object.DestroyImmediate(obj);
        return prefab;
    }

    static void AttachToTamer(WeaponData weapon)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(TamerPath) == null)
        {
            Debug.LogWarning($"見つかりません：{TamerPath}");
            return;
        }
        GameObject contents = PrefabUtility.LoadPrefabContents(TamerPath);
        EnemyWeapon held = contents.GetComponent<EnemyWeapon>();
        if (held == null) held = contents.AddComponent<EnemyWeapon>();
        held.weaponData = weapon;
        held.weaponLevel = 1;
        held.attackRange = 6f;
        held.weaponOffset = new Vector2(0.5f, 0f);
        EnemyController ec = contents.GetComponent<EnemyController>();
        if (ec != null) ec.basePower = 11f;
        PrefabUtility.SaveAsPrefabAsset(contents, TamerPath);
        PrefabUtility.UnloadPrefabContents(contents);
    }
}
