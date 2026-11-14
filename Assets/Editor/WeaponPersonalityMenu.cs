using UnityEditor;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 0章・1章のプレイヤー用の武器に個性を付けるメニュー（値はすべて【仮】。docs/DESIGN.md「武器の個性」）
//
// 「Tools/武器/0章・1章の武器に個性を付ける」
//   以前は近接武器がみな同じ軌道（半径 1.7・楕円 0.65）・同じ攻撃の間隔で、盾は半径 0.7 と極端に小さかった。
//   ・鍬・手斧・門番の槍は「投げる」遠距離武器にする（鍬・手斧は回りながら、槍は穂先を前にまっすぐ飛ぶ弾を作る）。
//     敵も同じ武器を投げる（Tools/ストーリー/1章の敵を整える）。
//   ・遠距離は、弓＝軽く連射、石＝ほどほど、手斧＝回転が速い、鍬＝遅いが重い一撃、門番の槍＝遠くまで速く刺さる。
//   ・近接は、軌道の大きさ・形・回る速さで差を付ける（枝・鎌＝小さく速い、粗末な槍＝大きくゆったり、熊手＝平たく掃く、木剣＝花びら）。
//     粗末な槍は、0章の遠近の説明（弓の見回り兵と槍の見回り兵）のため、敵もプレイヤーも近接のまま。
//   ・投げた武器の弾は、軌道を回る武器と同じ大きさで見えるようにする（WeaponBase.SizeMultiplier）。
//   ・長押しで軌道が切り替わる速さ（radiusChangeTime）も、軽い物は素早く、重い物はゆったり。
//   ・2026-10-23：攻撃の間隔を全体に遅く、振る回数を武器ごとに（枝1回、熊手2回、槍・木剣・鎌3回。釣り竿は消した。斬撃回数+ は Lv5 だけ）。docs/BALANCE.md
// 何度実行しても同じ値になる。敵用の武器（E_～）は変えない（敵の動きは今のまま）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class WeaponPersonalityMenu
{
    const string Chapter0 = "Assets/Resources/WeaponData/Chapter0";
    const string Chapter1 = "Assets/Resources/WeaponData/Chapter1";
    const string ProjectileFolder = "Assets/Prefab/Projectile";
    const string ArrowTemplate = Chapter0SetupMenu.RangedTemplate;

    // ★ 2026-11-14 1章の軌道（半径・長押しの半径・周期・切り替えの時間・形）は武器ごとに付け直し、データに直接入れた（下の Orbit の値も合わせた）。
    //   このメニューの moveType（手斧を近接・鍬を投げる）は古い。今のデータ：鍬・草刈り鎌・古木の木剣が近接、手斧・熊手・潮見の槍・手引書・投石紐・投石器・狩猟弓・漁師の銛が遠距離
    [MenuItem("Tools/武器/0章・1章の武器に個性を付ける")]
    static void Apply()
    {
        // ━━━ 遠距離 ━━━
        // 粗末な弓：軽く、素早く連射する。矢はまっすぐ
        Edit($"{Chapter0}/P_CrudeBow.asset", w =>
        {
            Orbit(w, 1.0f, 2.4f, 100f, 60f, 0.2f);
            Attack(w, 5.85f, 0.1f, 0.5f, 0.8f, 10f);   // 2026-10-26：1.0→1.4秒（敵の弓も同じ。速すぎた）   // 2026-10-25：もっと速く（1.6→1.0秒）
            Power(w, 16f, 0.29f, 0f);   // 2026-10-26 遠距離 ×1.4・射程 ×1.3 → 強すぎたので ×0.7（連射が速い）
            w.projectileSpeed = 12f;
            w.projectileSpinSpeed = 0f;
        });

        // 石：ほどほどの間隔で投げる。少し回る
        Edit($"{Chapter0}/P_Stone.asset", w =>
        {
            Orbit(w, 0.9f, 2.0f, 110f, 70f, 0.2f);
            Attack(w, 4.8f, 0.2f, 0.7f, 1.0f, 9f);   // 2026-10-25：射程 2.8→3.7、威力 7→9（0章①の弓の見回り兵に撃ち負けないように）
            Power(w, 15f, 0.3f, 0f);   // 2026-10-26 遠距離 ×1.4・射程 ×1.3 → 強すぎたので ×0.7
            w.projectileSpeed = 9f;
            w.projectileSpinSpeed = 480f;
        });

        // 手斧：投げる。速く回りながら飛ぶ。中くらいの間隔
        Edit($"{Chapter1}/P_HandAxe.asset", w =>
        {
            // 2026-10-25：投げるのをやめ、近接の重い一撃（叩きつけ1回・高い威力・遅い）にした
            w.moveType = WeaponMoveType.Melee;
            w.meleeMotion = MeleeMotion.Smash;
            w.weaponType = WeaponType.Attack;
            w.projectilePrefab = null;
            w.projectileSpinSpeed = 0f;
            Orbit(w, 1.25f, 2.1f, 90f, 55f, 0.22f);   // 2026-11-14 手斧は今は投げる武器（データのまま）。小さめ・素早く・少しだけ広がる
            Shape(w, 0.8f, 15f);
            Attack(w, 2.4f, 0.1f, 1.42f, 1.88f, 32f);   // 2026-10-25：3.6→3.4秒
            Power(w, 32f, 0.85f, 0.3f);
            Hits(w, 1);
            NoExtraSlash(w, false);
            w.slashRadius = 1.0f;
        });

        // 鍬：投げる。めったに投げないが重い一撃。ゆっくり大きく回る。軌道の切り替えもゆったり
        Edit($"{Chapter1}/P_Hoe.asset", w =>
        {
            MakeThrown(w, "Projectile_Hoe");
            Orbit(w, 1.4f, 0.95f, 45f, 70f, 0.8f);   // 2026-11-14 鍬は今は近接（データのまま）。長押しで縮む側（altRadius < defaultRadius）。重いので少ししか縮まず、いちばんゆったり
            Shape(w, 1f, 0f);
            Attack(w, 5.85f, 0.42f, 1.39f, 2.09f, 33f);   // 2026-10-25：4.2→3.9秒
            Power(w, 33f, 1.26f, 0.35f);   // 2026-10-26 遠距離 ×1.4・射程 ×1.3 → ×0.95（連射が遅い）
            w.projectileSpeed = 6f;
            w.projectileSpinSpeed = 600f;
        });

        // ━━━ 近接（長押しで軌道が小さくなる）━━━
        // 木の枝：小さく速く回る。軽いので切り替えも素早い
        Edit($"{Chapter0}/P_Stick.asset", w =>
        {
            Orbit(w, 1.3f, 0.6f, 120f, 200f, 0.15f);
            Shape(w, 1f, 0f);
            Attack(w, 2.0f, 0.1f, 0.9f, 1.2f, 9f);
            Power(w, 15f, 0.36f, 0.1f);
            Hits(w, 1);
            w.slashRadius = 0.8f;
        });

        // 粗末な槍：近接の突き。大きくゆったり回り、遠くまで突く（0章の遠近の説明のため近接のまま）
        Edit($"{Chapter0}/P_CrudeSpear.asset", w =>
        {
            w.moveType = WeaponMoveType.Melee;
            w.meleeMotion = MeleeMotion.Thrust;
            w.projectilePrefab = null;
            w.projectileSpinSpeed = 0f;
            Orbit(w, 2.1f, 1.0f, 45f, 80f, 0.45f);
            Shape(w, 0.85f, 6f);
            Attack(w, 3.0f, 0.1f, 1.2f, 1.7f, 9f);
            Power(w, 16f, 0.30f, 0.1f);
            Hits(w, 3);   // 中くらいの威力で3回突く
            w.slashRadius = 0.75f;
        });

        // 門番の槍：投げる。いちばん遠く・速く・重い。軌道はゆったり
        Edit($"{Chapter1}/P_GateSpear.asset", w =>
        {
            MakeThrown(w, "Projectile_GateSpear");
            Orbit(w, 1.45f, 2.9f, 55f, 32f, 0.5f);   // 2026-11-14 漁師の銛（1.6→3.3・42/24・0.75）と分ける
            Shape(w, 0.9f, 6f);
            Attack(w, 7.15f, 0.24f, 1.22f, 1.84f, 33f);   // 2026-10-25：23→32→33、3.5→3.3秒
            Power(w, 33f, 1.09f, 0.3f);   // 2026-10-26 遠距離 ×1.4・射程 ×1.3 → ×0.92
            w.projectileSpeed = 14f;
            w.projectileSpinSpeed = 0f;
        });

        // 熊手：平たい楕円が回って、前を掃くように動く
        Edit($"{Chapter1}/P_Pitchfork.asset", w =>
        {
            // 2026-10-25：遠距離の防御（投げて、敵の弾を打ち消す）にした
            MakeThrown(w, "Projectile_Pitchfork");
            w.weaponType = WeaponType.Defense;
            Orbit(w, 1.2f, 1.9f, 80f, 50f, 0.25f);   // 2026-11-14 速く・あまり広がらない
            Shape(w, 0.75f, 20f);
            Attack(w, 5.2f, 0.12f, 0.47f, 0.71f, 20f);   // 2026-10-25：1.65→1.3秒。2026-10-26 射程 ×1.3
            Power(w, 20f, 0.29f, 0.1f);   // 2026-10-26 遠距離の防御 ×1.2 → ×0.8
            w.slashCount = 1;
            w.blockMultiplier = 2f;   // 2026-10-26：防ぐ倍率は低め
            w.projectileSpeed = 12f;   // 2026-10-25：9→12
            w.projectileSpinSpeed = 0f;
        });

        // 草刈り鎌：小さめの軌道を、いちばん速く回る。切り替えも一瞬
        Edit($"{Chapter1}/P_Sickle.asset", w =>
        {
            Orbit(w, 1.5f, 0.55f, 150f, 260f, 0.12f);   // 2026-11-14 いちばん小さく縮む
            Shape(w, 1f, 0f);
            Attack(w, 2.0f, 0.08f, 0.8f, 1.1f, 5f);
            Power(w, 15f, 0.23f, 0f);
            Hits(w, 3);
            w.slashRadius = 0.8f;
        });

        // 村長の木剣：花びらのような軌道（楕円がくるくる回る）
        Edit($"{Chapter1}/P_WoodenSword.asset", w =>
        {
            Orbit(w, 1.8f, 1.05f, 75f, 110f, 0.4f);   // 2026-11-14 大きくゆったり、縮みは半分ほど
            Shape(w, 0.75f, 30f);
            Attack(w, 2.5f, 0.1f, 1.1f, 1.6f, 11f);
            Power(w, 20f, 0.30f, 0.1f);
            Hits(w, 3);   // 中くらいの威力で、広く3回
            w.slashRadius = 1.4f;
            w.weaponType = WeaponType.Defense;   // 2026-10-25：近接の防御（敵の弾を打ち消し、近接の一撃も受け止める）
            w.blockMultiplier = 2.5f;   // 2026-10-26：防ぐ倍率は低め（攻撃もできる武器なので）
        });

        // ━━━ 防御 ━━━
        // 粗末な木の盾：半径 0.7・平たい楕円で、体に張り付いて見えていたので広げる
        Edit($"{Chapter0}/P_CrudeShield.asset", w =>
        {
            Orbit(w, 1.2f, 0.8f, 120f, 200f, 0.25f);
            Shape(w, 0.8f, 40f);
            w.firingDuration = 0.1f; w.postFireDuration = 0.45f; w.chargingDuration = 0.75f;
            w.slashCount = 1;   // 2026-10-25：2→1
            w.blockMultiplier = 4f;   // 2026-10-26：盾の防ぐ倍率（6→4）
            Power(w, 12f, 0.2f, 0f);   // 2026-10-26：0.55→0.2（攻撃も守りも強すぎた）
            foreach (WeaponLevelData lv in w.levelData) if (lv != null) lv.criticalMultiplier = 1.5f;   // 2026-10-26：会心 2.5→1.5
            w.slashRadius = 0.8f;
            NoExtraSlash(w, false);
        });

        Engravings();
        Roles();   // ★ 2026-10-28：役割分け（docs/ROLE_PLAN.md）。上の値を一部上書きする

        AssetDatabase.SaveAssets();
        Debug.Log("0章・1章の武器に個性を付けました（値は【仮】。docs/DESIGN.md「武器の個性」）");
    }

    // ━━━ ★ 2026-10-26：刻印（レベルが上がるたびに1つずつ増える。Lv2〜Lv5 で4つ）━━━
    //   近接：斬撃回数+・反射（防御武器）・鈍足・防御ダウン・吸血。遠距離：弾の大きさ・貫通・3連射・跳弾・爆発・追尾・連鎖・反射
    //   武器の性格に合わせる（軽い武器は鈍足や斬撃回数、重い武器は防御ダウン・爆発・貫通、防御武器は反射）
    static (UniqueEffectType, float, float) E(UniqueEffectType t, float value = 1f, float duration = 3f) => (t, value, duration);
    const UniqueEffectType Slow = UniqueEffectType.SlowEnemy, DefDown = UniqueEffectType.DefenseDown, Slash = UniqueEffectType.ExtraSlash,
        Size = UniqueEffectType.BulletSizeUp, Pierce = UniqueEffectType.Penetrate, Triple = UniqueEffectType.TripleShot,
        Steal = UniqueEffectType.Lifesteal, Reflect = UniqueEffectType.Reflect;

    static void Engravings()
    {
        Edit($"{Chapter0}/P_Stick.asset", w => Engrave(w, E(Slow, 0.7f, 1.5f), E(Slash), E(DefDown, 0.3f), E(Slash)));
        Edit($"{Chapter0}/P_Stone.asset", w => Engrave(w, E(Size, 1.3f), E(Slow, 0.6f, 1.5f), E(UniqueEffectType.Bounce, 2f), E(UniqueEffectType.Explosion, 1.2f)));
        Edit($"{Chapter0}/P_CrudeBow.asset", w => Engrave(w, E(Size, 1.25f), E(Pierce), E(Slow, 0.7f, 1.5f), E(Triple)));
        Edit($"{Chapter0}/P_CrudeSpear.asset", w => Engrave(w, E(DefDown, 0.3f), E(Slow, 0.65f, 1.5f), E(Steal, 0.05f), E(Slash)));
        Edit($"{Chapter0}/P_CrudeShield.asset", w => Engrave(w, E(Reflect), E(Slow, 0.6f, 2f), E(DefDown, 0.3f), E(Slash)));
        Edit($"{Chapter1}/P_Sickle.asset", w => Engrave(w, E(Slow, 0.75f, 1.5f), E(Slash), E(Steal, 0.05f), E(DefDown, 0.4f)));
        Edit($"{Chapter1}/P_WoodenSword.asset", w => Engrave(w, E(Reflect), E(Slow, 0.65f, 2f), E(Slash), E(Steal, 0.08f)));
        Edit($"{Chapter1}/P_Pitchfork.asset", w => Engrave(w, E(Size, 1.3f), E(Pierce), E(Slow, 0.6f, 2f), E(Reflect)));
        Edit($"{Chapter1}/P_BeastGrimoire.asset", EngraveGrimoire);
        Edit($"{Chapter1}/P_HandAxe.asset", w => Engrave(w, E(DefDown, 0.4f), E(Slow, 0.5f, 2f), E(Steal, 0.1f), E(Slash)));
        Edit($"{Chapter1}/P_Hoe.asset", w => Engrave(w, E(DefDown, 0.4f), E(Size, 1.3f), E(UniqueEffectType.Explosion, 1.3f), E(Pierce)));
        Edit($"{Chapter1}/P_GateSpear.asset", w => Engrave(w, E(Pierce), E(Slow, 0.6f, 2f), E(DefDown, 0.4f), E(Triple)));
    }

    // ━━━ ★ 2026-10-28：役割分け（docs/ROLE_PLAN.md・docs/ROLES.xlsx）━━━
    //   メイン武器（参照率が高い）とサブ武器（基礎攻撃力が高く参照率が低い＝ほかの武器を全部強くする）、
    //   近接は「1回の重さ × 回数 × 当たる広さ × 最大攻撃対数」で被らないように分ける
    static void Roles()
    {
        // 木の枝：サブ（底上げ）の入門
        Edit($"{Chapter0}/P_Stick.asset", w => Power(w, 20f, 0.20f, 0.1f));
        // 草刈り鎌：近づけない。多段・多数・低火力・強く押し返す
        Edit($"{Chapter1}/P_Sickle.asset", w => { Power(w, 15f, 0.12f, 0f); w.slashCount = 3; w.slashRadius = 1.0f; w.hitKnockback = 3f; Targets(w, 6); });
        // 粗末な槍：リーチ（遠めに届く3連突き）
        Edit($"{Chapter0}/P_CrudeSpear.asset", w => { w.defaultRadius = 2.2f; Power(w, 16f, 0.30f, 0f); });
        // 手斧：一撃高火力・単体
        Edit($"{Chapter1}/P_HandAxe.asset", w => { Power(w, 32f, 0.95f, 0.3f); w.slashRadius = 0.8f; Targets(w, 1); });
        // 石：入門・足止め（鈍足を Lv1 から）
        Edit($"{Chapter0}/P_Stone.asset", w => FromLv1(w, UniqueEffectType.SlowEnemy, 0.7f, 1.5f));
        // 粗末な弓：連射・低火力
        Edit($"{Chapter0}/P_CrudeBow.asset", w => { w.firingDuration = 0.1f; w.postFireDuration = 0.35f; w.chargingDuration = 0.55f; Power(w, 16f, 0.20f, 0f); });
        // 門番の槍：長射程・単体の重撃
        Edit($"{Chapter1}/P_GateSpear.asset", w => { w.attackRange = 7.2f; Power(w, 33f, 1.1f, 0.3f); });
        // 鍬：最重・爆発（範囲）
        Edit($"{Chapter1}/P_Hoe.asset", w =>
        {
            w.firingDuration = 0.42f; w.postFireDuration = 1.45f; w.chargingDuration = 2.13f;
            Power(w, 33f, 1.3f, 0.35f);
            FromLv1(w, UniqueEffectType.Explosion, 1.2f, 0f);
        });
    }

    // 近接：1回の攻撃で当てる最大の数（0＝制限なし）
    internal static void Targets(WeaponData w, int count)
    {
        if (w.levelData == null) return;
        foreach (WeaponLevelData lv in w.levelData) if (lv != null) lv.maxTargetCount = count;
    }

    // 会心率と会心の倍率（全レベル）
    internal static void Crit(WeaponData w, float rate, float multiplier)
    {
        if (w.levelData == null) return;
        foreach (WeaponLevelData lv in w.levelData) if (lv != null) { lv.criticalRate = rate; lv.criticalMultiplier = multiplier; }
    }

    // 刻印を Lv1 から全レベルに（もうあれば値を入れ直す）
    internal static void FromLv1(WeaponData w, UniqueEffectType type, float value, float duration)
    {
        if (w.levelData == null) return;
        foreach (WeaponLevelData lv in w.levelData)
        {
            if (lv == null) continue;
            if (lv.uniqueEffects == null) lv.uniqueEffects = new System.Collections.Generic.List<UniqueEffect>();
            UniqueEffect e = lv.uniqueEffects.Find(x => x.effectType == type);
            if (e == null) lv.uniqueEffects.Add(new UniqueEffect { effectType = type, effectValue = value, duration = duration });
            else { e.effectValue = Mathf.Max(e.effectValue, value); e.duration = Mathf.Max(e.duration, duration); }
        }
    }

    internal static void EngraveGrimoire(WeaponData w) =>
        Engrave(w, E(UniqueEffectType.Homing, 3f), E(Slow, 0.65f, 2f), E(UniqueEffectType.Chain, 2f), E(Size, 1.4f));

    // perLevel[k] は Lv(k+2) で増える刻印。各レベルには、そこまでの刻印を全部入れる（効果は今のレベルの物だけを見るため）。
    //   斬撃回数+ が2つあれば、1つにまとめて +2
    internal static void Engrave(WeaponData w, params (UniqueEffectType type, float value, float duration)[] perLevel)
    {
        if (w.levelData == null) return;
        for (int i = 0; i < w.levelData.Length; i++)
        {
            WeaponLevelData lv = w.levelData[i];
            if (lv == null) continue;
            lv.uniqueEffects = new System.Collections.Generic.List<UniqueEffect>();
            for (int k = 0; k < perLevel.Length && k < i; k++)
            {
                var e = perLevel[k];
                UniqueEffect same = lv.uniqueEffects.Find(x => x.effectType == e.type);
                if (same != null) { if (e.type == UniqueEffectType.ExtraSlash) same.effectValue += e.value; continue; }
                lv.uniqueEffects.Add(new UniqueEffect { effectType = e.type, effectValue = e.value, duration = e.duration });
            }
        }
    }

    static void Edit(string path, System.Action<WeaponData> setup)
    {
        WeaponData w = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
        if (w == null)
        {
            Debug.LogWarning($"武器が見つかりません：{path}（先に 0章・1章を作成のメニューを実行）");
            return;
        }
        setup(w);
        EditorUtility.SetDirty(w);
    }

    // 軌道：ふだんの半径／長押しの半径（遠距離は広がる・近接は狭まる）、回る速さ（ふだん／長押し）、切り替わる時間
    static void Orbit(WeaponData w, float radius, float holdRadius, float speed, float holdSpeed, float changeTime)
    {
        w.defaultRadius = radius;
        w.altRadius = holdRadius;
        w.orbitSpeed = speed;
        w.orbitSpeedAtMax = holdSpeed;
        w.radiusChangeTime = changeTime;
    }

    // 軌道の形：楕円のつぶれ具合（1で真円）と、楕円が回る速さ（花びら状になる）
    static void Shape(WeaponData w, float ellipseRatio, float precession)
    {
        w.orbitShape = ellipseRatio >= 0.999f && precession == 0f ? OrbitShape.Circle : OrbitShape.Ellipse;
        w.orbitEllipseRatio = ellipseRatio;
        w.orbitPrecessionSpeed = precession;
    }

    // 近接：1回の攻撃で振る回数（武器ごと）。斬撃回数+ は Lv5 だけ（強化の楽しみ）
    static void Hits(WeaponData w, int count)
    {
        w.slashCount = count;
        NoExtraSlash(w, true);
    }

    // 斬撃回数+（ExtraSlash）を外す。lv5Bonus なら Lv5 にだけ +1 を付ける
    static void NoExtraSlash(WeaponData w, bool lv5Bonus)
    {
        if (w.levelData == null) return;
        for (int i = 0; i < w.levelData.Length; i++)
        {
            WeaponLevelData lv = w.levelData[i];
            if (lv == null) continue;
            if (lv.uniqueEffects == null) lv.uniqueEffects = new System.Collections.Generic.List<UniqueEffect>();
            lv.uniqueEffects.RemoveAll(e => e.effectType == UniqueEffectType.ExtraSlash);
            if (lv5Bonus && i == w.levelData.Length - 1)
                lv.uniqueEffects.Add(new UniqueEffect { effectType = UniqueEffectType.ExtraSlash, effectValue = 1f });
        }
    }

    // ★ 2026-10-25：攻撃力の計算を「（本体＋アクセサリ＋装備している武器の基礎攻撃力の合計）× 攻撃参照率」にしたのに合わせた値
    //   基礎攻撃力はレベルごとに4割、攻撃参照率は1割ずつ上がる（2026-10-26 に倍へ）。防御貫通率は全レベル同じ。docs/BALANCE.md「攻撃力の計算（2026-10-25）」
    static void Power(WeaponData w, float basePower, float referenceRate, float defenseBreak)
    {
        if (w.levelData == null) return;
        for (int i = 0; i < w.levelData.Length; i++)
        {
            WeaponLevelData lv = w.levelData[i];
            if (lv == null) continue;
            lv.attackPower = Mathf.Round(basePower * (1f + 0.4f * i));   // 2026-10-26：2割→4割
            lv.attackReferenceRate = Mathf.Round(referenceRate * (1f + 0.1f * i) * 100f) / 100f;   // 2026-10-26：5分→1割
            lv.defenseBreakRate = defenseBreak;
        }
    }

    // 攻撃：射程、攻撃の間隔（放つ・撃った後・次の構え）、Lv1 の威力（レベルごとに2割ずつ上がる）
    static void Attack(WeaponData w, float range, float firing, float postFire, float charging, float power)
    {
        w.attackRange = range;
        w.firingDuration = firing;
        w.postFireDuration = postFire;
        w.chargingDuration = charging;
        if (w.moveType == WeaponMoveType.Ranged) NoExtraSlash(w, false);   // 遠距離に斬撃回数+ は要らない
        if (w.levelData == null) return;
        for (int i = 0; i < w.levelData.Length; i++)
            if (w.levelData[i] != null)
                w.levelData[i].attackPower = Mathf.Round(power * (1f + 0.2f * i));
    }

    // 近接武器を「投げる」遠距離武器にする。弾は武器と同じ絵・同じ見た目の大きさ
    static void MakeThrown(WeaponData w, string projectileName)
    {
        w.moveType = WeaponMoveType.Ranged;
        w.rangedMotion = RangedMotion.Throw;
        GameObject projectile = ThrownProjectile(projectileName, w.weaponSprite, w.weaponScale * WeaponBase.SizeMultiplier);
        if (projectile != null) w.projectilePrefab = projectile;
    }

    // 投げた武器の弾：練習の弓の矢をひな形に、見た目だけ武器の絵にする（もうあれば絵と大きさだけ入れ直す）
    static GameObject ThrownProjectile(string name, Sprite sprite, Vector2 scale)
    {
        if (sprite == null) return null;
        string path = $"{ProjectileFolder}/{name}.prefab";

        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        GameObject obj;
        if (source != null)
            obj = PrefabUtility.LoadPrefabContents(path);
        else
        {
            WeaponData template = AssetDatabase.LoadAssetAtPath<WeaponData>(ArrowTemplate);
            if (template == null || template.projectilePrefab == null) return null;
            obj = Object.Instantiate(template.projectilePrefab);
            obj.name = name;
        }

        obj.transform.localScale = new Vector3(scale.x, scale.y, 1f);
        SpriteRenderer sr = obj.GetComponentInChildren<SpriteRenderer>();
        if (sr != null)
        {
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Simple;
        }
        // 当たり判定は絵の大きさに合わせる（少し小さめ）
        BoxCollider2D box = obj.GetComponent<BoxCollider2D>();
        if (box != null)
        {
            Vector2 size = sprite.bounds.size;
            float side = Mathf.Max(size.x, size.y) * 0.7f;
            box.size = new Vector2(side, side);
            box.offset = Vector2.zero;
        }

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(obj, path);
        if (source != null) PrefabUtility.UnloadPrefabContents(obj);
        else Object.DestroyImmediate(obj);
        return prefab;
    }
}
