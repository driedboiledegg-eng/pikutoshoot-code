using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章（エルフの森）のスキルを作り、敵に持たせる（2026-10-28。数値はすべて【仮】）
//   2026-10-28 見直し：武器を持つ雑魚（脅威C）はスキルを持たない。スキルの敵は武器を持たない（中ボス・ボスは両方）。
//   自動（条件で自分で使う）・常時（ずっと効く。値は弱め）に替えた物がある（BlessingSkill.mode）
//   「Tools/スキル/2章のスキルを作って敵に持たせる」（2章を作成のメニューからも呼ぶ）
//   ・スキル本体の Prefab（Assets/Prefab/SkillPrefab/Chapter2）：毎回この設定に入れ直す
//   ・SkillData（Assets/Resources/SkillData/Chapter2）：無い時だけ作る（手で直した値は残る）。アイコンは assets/skills/icons_ch2
//   ・仕組み：強化・回復・守り＝BlessingSkill、蔓縛り＝VineBindSkill、分身＝SplitImageSkill、
//             光矢の雨・矢雨＝星読みの火（StarFireSkill）、光の鎖＝LightChainSkill（2026-12-11）、急降下＝幻猪の突進（BoarChargeSkill）、鷹の呼び声＝獣の呼び声（BeastCallSkill）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter2SkillsMenu
{
    const string PrefabFolder = "Assets/Prefab/SkillPrefab/Chapter2";
    const string DataFolder = "Assets/Resources/SkillData/Chapter2";
    const string EnemyFolder = "Assets/Prefab/Enemy";
    const string IconFolder = "Assets/assets/skills/icons_ch2";
    const string MagicCircle = "Assets/Effects/Common/Textures/MagicCircle.png";
    const string WolfPet = "Assets/Prefab/SkillPrefab/WolfPet.prefab";
    const string HawkSprite = "Assets/assets/enemies/hawk/hawk_00.png";
    const string HawkPart = "Assets/assets/enemies/hawk/parts/";   // ★ 2026-12-09 急降下の光の鷹（羽ばたく）
    const string HawkSpirit = "Assets/assets/enemies/hawk/spirit/";   // ★ 2026-12-10 関節のある魂の鷹
    static Sprite Spirit(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(HawkSpirit + name + ".png");
    const string ArrowHunting = "Assets/assets/weapons/v2/ch1_hunting_arrow_v3_arrow.png";           // ★ 2026-11-14 矢雨の矢
    const string ArrowLight = "Assets/assets/weapons/v2/ch2_leaf_bow_bullet_light_arrow.png";         // ★ 2026-11-14 光矢の雨の矢

    static readonly Color Leaf = new Color(0.5f, 0.95f, 0.45f, 0.85f);
    static readonly Color Gold = new Color(1f, 0.88f, 0.4f, 0.9f);
    static readonly Color Water = new Color(0.5f, 0.85f, 1f, 0.85f);
    static readonly Color Bark = new Color(0.75f, 0.55f, 0.3f, 0.85f);

    class Def
    {
        public SkillType type;
        public string file, name, description, icon;   // icon：アイコンのファイル名（無ければ file と同じ）
        public string flavor;      // ★ 2026-12-09 説明の頭の一言（1章と同じ。説明の 1 行目に入る）
        public string[] levels;    // ★ 2026-12-09 Lv1〜5 で増える物の短い文（無ければ Lv3・5 に「特殊効果」）
        public System.Type component;
        public System.Action<SkillBase> setup;
        public int rarity, cost;
        public float[] cooldown, baseDamage, attackRef, baseHeal, hpRef, range, duration;
        public int[] mp;
        // 敵（何体にも持たせる）
        public string[] enemies;
        public float enemyCooldown = 10f, rate = 0.9f, firstUse = 2f, steal = 0.1f;
        public SkillTargetType target = SkillTargetType.Self;
    }

    static float[] Same(float v) => new[] { v, v, v, v, v };
    static int[] Mp(int v) => new[] { v, v, v, v, v };
    static float[] Up(float lv1, float lv5)
    {
        if (lv5 > lv1) lv5 = lv1 + (lv5 - lv1) * 2f;   // 1章と同じ：レベルで上がる分は倍
        float[] a = new float[5];
        for (int i = 0; i < 5; i++) a[i] = Mathf.Round(Mathf.Lerp(lv1, lv5, i / 4f) * 100f) / 100f;
        return a;
    }

    static System.Action<SkillBase> Bless(BlessingSkill.Target target, float duration, float power = 1f, float speed = 1f,
        float taken = 1f, bool immune = false, float heal = 0f, float regen = 0f, float regenCap = 0f, int guard = 0,
        float radius = 3f, MagicCircleTextures.Style circle = MagicCircleTextures.Style.Rune, Color? color = null,
        float crit = 0f, float magicTaken = 1f, float mp = 0f, float repel = 0f, float guardPush = 0f,
        BlessingSkill.Mode mode = BlessingSkill.Mode.Manual, float autoHp = 0f, float autoNear = 0f,
        float shield = 0f, float lastStand = 0f, float wrath = 1f, float guardPushStun = 0f)
        => s =>
        {
            BlessingSkill b = (BlessingSkill)s;
            b.guardPushStun = guardPushStun;   // ★ 2026-11-14
            b.shieldRatio = shield; b.lastStandSeconds = lastStand; b.powerAtZeroHP = wrath;   // ★ 2026-10-29
            b.mode = mode; b.autoHpBelow = autoHp; b.autoNear = autoNear;
            b.critBonus = crit; b.magicTaken = magicTaken; b.mpRestoreRatio = mp; b.repelRadius = repel; b.guardPushRadius = guardPush;
            b.target = target; b.duration = duration; b.power = power; b.speed = speed; b.damageTaken = taken;
            b.knockbackImmune = immune; b.instantHealRatio = heal; b.regen = regen; b.regenCap = regenCap;
            b.guardCharges = guard; b.radius = radius; b.circle = circle; b.color = color ?? Leaf;
        };

    static List<Def> Defs() => new List<Def>
    {
        // ─── 強化 ───
        new Def { type = SkillType.HawkEye, file = "HawkEye", name = "鷹の目", component = typeof(BlessingSkill),
            description = "常時：狙いが研ぎ澄まされ、会心率が少し上がる（+8%。会心の多い武器と相性がよい）",
            setup = Bless(BlessingSkill.Target.Self, 1f, crit: 0.08f, color: Gold, mode: BlessingSkill.Mode.Passive),
            rarity = 0, cost = 8, cooldown = Same(0), mp = Mp(0),
            enemies = new string[0], enemyCooldown = 12, firstUse = 3 },   // ★ 2026-10-29 やめた（RetiredContent。データは残す）
        new Def { type = SkillType.WindBlessing, file = "WindBlessing", name = "風の加護", component = typeof(BlessingSkill),
            description = "常時：風をまとい、攻撃と動きが少し速くなる（×1.1）",
            setup = Bless(BlessingSkill.Target.Self, 1f, speed: 1.1f, color: Leaf, mode: BlessingSkill.Mode.Passive),
            rarity = 0, cost = 8, cooldown = Same(0), mp = Mp(0),
            enemies = new string[0], enemyCooldown = 12, firstUse = 2 },   // ★ 2026-10-28 2章からは外す（データは残す。6章で持たせる予定）
        // ★ 2026-11-16 樹皮の構えは「岩の鱗」になって 3章へ移った（Chapter3SkillsMenu。データは SkillData/Chapter3/BarkStance_Data.asset）
        new Def { type = SkillType.LittleLight, file = "LittleLight", name = "小さな灯", component = typeof(BlessingSkill),
            description = "常時：小さな灯がともり、攻撃が少し上がる（×1.06。敵が持つと周りの敵も）",
            setup = Bless(BlessingSkill.Target.Allies, 1f, power: 1.06f, radius: 3f, color: Gold, mode: BlessingSkill.Mode.Passive),
            rarity = 0, cost = 6, cooldown = Same(0), mp = Mp(0), range = Up(1, 1.2f),
            enemies = new string[0], enemyCooldown = 11, firstUse = 3, target = SkillTargetType.SmallArea },   // ★ 2026-10-28 2章からは外す（データは残す。5章で持たせる予定）
        new Def { type = SkillType.Chirp, file = "Chirp", name = "さえずり", component = typeof(BlessingSkill),
            description = "さえずりで気を晴らす。MPが回復する（敵が使うと、周りの敵が少し速くなる）",
            setup = s => { Bless(BlessingSkill.Target.Allies, 6f, speed: 1.2f, radius: 3f, color: Gold, mp: 0.3f)(s); },
            rarity = 0, cost = 6, cooldown = Same(14), mp = Mp(15), range = Up(1, 1.2f), duration = Up(1, 1.2f),
            enemies = new string[0], enemyCooldown = 10, firstUse = 2, steal = 0.15f, target = SkillTargetType.SmallArea },
        new Def { type = SkillType.ForestDash, file = "ForestDash", name = "森駆け", component = typeof(BlessingSkill),
            description = "森を駆け抜ける。一瞬だけ、とても速くなる（短く強い）",
            setup = Bless(BlessingSkill.Target.Self, 3f, speed: 2.0f, color: Leaf),
            rarity = 0, cost = 6, cooldown = Same(12), mp = Mp(15), duration = Up(1, 1.3f),
            enemies = new string[0], enemyCooldown = 9, firstUse = 2, steal = 0.15f },   // ★ 2026-10-29 鹿は森の恵みに替えた（データは残す）

        // ─── 回復 ───
        new Def { type = SkillType.HealingDrops, file = "HealingDrops", name = "癒しの雫", component = typeof(BlessingSkill),
            description = "自動：HPが70%以下になると癒しの雫が降り、少しずつ回復し、MPも少し戻る",
            setup = Bless(BlessingSkill.Target.Allies, 6f, regen: 0.04f, regenCap: 0.25f, radius: 3.5f, circle: MagicCircleTextures.Style.Holy, color: Water, mp: 0.1f, mode: BlessingSkill.Mode.Auto, autoHp: 0.7f),
            rarity = 1, cost = 10, cooldown = Up(18, 14), mp = Mp(30), baseHeal = Up(4, 8), range = Up(1, 1.3f), duration = Up(1, 1.2f),
            enemies = new string[0], enemyCooldown = 9, firstUse = 3, target = SkillTargetType.SmallArea },   // ★ 2026-10-29 やめた（RetiredContent）
        new Def { type = SkillType.CheekPouch, file = "CheekPouch", name = "頬袋", component = typeof(BlessingSkill),
            description = "自動：HPが70%以下になると頬袋の木の実をかじり、小さくすぐ回復する。何度も使える",
            setup = Bless(BlessingSkill.Target.Self, 1f, heal: 0.08f, circle: MagicCircleTextures.Style.Holy, color: Leaf, mode: BlessingSkill.Mode.Auto, autoHp: 0.7f),
            rarity = 0, cost = 6, cooldown = Same(8), mp = Mp(10), baseHeal = Up(3, 6), duration = Up(1, 1.2f),
            enemies = new string[0], enemyCooldown = 10, firstUse = 4, steal = 0.15f },   // ★ 2026-10-29 2章からリスを外した（データは残す）
        new Def { type = SkillType.SaplingBlessing, file = "SaplingBlessing", name = "若葉の祝福", component = typeof(BlessingSkill),
            description = "常時：若葉の祝福を受け、回復が効きやすくなる（受ける回復 +25%。ほかの回復のスキル・吸血と相性がよい。敵が持つと周りの敵も）",
            setup = s => { Bless(BlessingSkill.Target.Allies, 1f, radius: 3f, circle: MagicCircleTextures.Style.Holy, color: Gold, mode: BlessingSkill.Mode.Passive)(s);
                           ((BlessingSkill)s).healBoost = 1.25f; },
            rarity = 2, cost = 10, cooldown = Same(0), mp = Mp(0), range = Up(1, 1.2f),
            enemies = new string[0], enemyCooldown = 8, firstUse = 4, steal = 0.15f, target = SkillTargetType.SmallArea },   // ★ 2026-10-29 やめた（受ける回復は、アクセサリの世界樹の若葉へ）

        // ─── 回復を足す（2026-10-28）：すぐ大きく／長く少しずつ／自動の保険、で役割を分ける ───
        // ★ 2026-10-29 作り替え：回復 → 結界（中の相手はすくみ、中の味方は守りが上がりシールドが付く）
        // ★ 2026-11-14 作り直し（§6 型A「内と外を分ける結界」）：ドラッグで半径（1.0〜2.3）。内は寄せてすくみ、外は遠ざけて遅く、壁が残る。シールド・軽減は外した。表はクラスに
        // ★ 2026-12-15 作り直し「清めの雫」：押すと悪い効果を全部消し、少しの間かからなくなり、少し回復。MP 少なめ（開発者）
        new Def { type = SkillType.MorningDew, file = "MorningDew", name = "朝露の祈り", component = typeof(DewSanctuarySkill),
            flavor = "巫女が祈ると、朝露が一粒落ちる。悪いものは泡になって消える。",
            description = "朝露を落とし、自分にかかっている悪い効果（遅さ・すくみ・縛り・弱体）を全部消す。少しの間、悪い効果を受けず、少し回復する（敵が使うと、周りの仲間の悪い効果を消す）",
            levels = new[] { "", "回復アップ・MP 16", "かからない 4 秒・CT 18", "回復アップ・MP 14", "かからない 5 秒・CT 16" },
            setup = s => { DewSanctuarySkill d = (DewSanctuarySkill)s; d.color = Water; },
            rarity = 2, cost = 12, cooldown = new float[] { 20, 20, 18, 18, 16 }, mp = new[] { 18, 16, 16, 14, 14 },
            hpRef = new float[] { 0.05f, 0.06f, 0.06f, 0.08f, 0.08f },
            enemies = new string[0], enemyCooldown = 12, firstUse = 3, steal = 0.15f, target = SkillTargetType.AllAllies },   // ★ 2026-12-15 巫女は楔の結界に替えた（11 章・12 章の敵は持ったまま）
        new Def { type = SkillType.ForestBreath, file = "ForestBreath", name = "森の息吹", component = typeof(BlessingSkill), icon = "HealingDrops",
            description = "常時：森の息吹をまとい、少しずつ回復し続ける（毎秒 最大HPの0.3%）",
            setup = Bless(BlessingSkill.Target.Self, 1f, regen: 0.003f, circle: MagicCircleTextures.Style.Holy, color: Leaf, mode: BlessingSkill.Mode.Passive),
            rarity = 1, cost = 10, cooldown = Same(0), mp = Mp(0),
            enemies = new string[0], enemyCooldown = 16, firstUse = 4, steal = 0.2f },   // ★ 2026-10-28 2章からは外す（データは残す。10章で持たせる予定）
        new Def { type = SkillType.LifeSeed, file = "LifeSeed", name = "生命の種", component = typeof(LifeSeedSkill), icon = "SaplingBlessing",
            description = "自動：HPが30%以下になると芽吹き、すぐ最大HPの25%を回復し、次の攻撃を1回防ぐ。クールタイムは長い。MPを使わない",
            rarity = 2, cost = 10, cooldown = Up(60, 45), mp = Mp(0), baseHeal = Up(5, 15),
            enemies = new string[0], enemyCooldown = 40, firstUse = 0, steal = 0.1f },   // ★ 2026-10-29 やめた（RetiredContent）

        // ─── 守り ───
        new Def { type = SkillType.LeafGuard, file = "LeafGuard", name = "葉の守り", component = typeof(BlessingSkill),
            description = "自動：守りが無く、相手が近くにいる時に葉の盾を重ねる。攻撃を3回まで防ぐ。クールタイムは長い（敵が使うと、傷ついた仲間にかける）",
            setup = Bless(BlessingSkill.Target.WoundedAlly, 1f, guard: 3, circle: MagicCircleTextures.Style.Rune, color: Leaf, mode: BlessingSkill.Mode.Auto, autoNear: 6f),
            rarity = 1, cost = 10, cooldown = Up(28, 22), mp = Mp(30),
            enemies = new string[0], enemyCooldown = 11, firstUse = 5, target = SkillTargetType.SmallArea },   // ★ 2026-10-28 2章からは外す（データは残す。5章で持たせる予定）
        // ★ 2026-11-14 作り直し（docs/CHAPTER2_SKILL_REDESIGN.md §1 型B）：専用クラス BubbleGuardSkill。泡の大きさ・弾けの半径はクラスの表。Lv3 から弾けのダメージ（狼の HP の 2 割）
        new Def { type = SkillType.BubbleGuard, file = "BubbleGuard", name = "泡の守り", component = typeof(BubbleGuardSkill),
            description = "自動：敵が 2 体以上寄ると泡に包まれる。泡が割れると弾けて、周りの敵を武器の輪まで押し戻す（8 秒たつと自分から弾ける）",
            setup = s => { BubbleGuardSkill b = (BubbleGuardSkill)s; b.color = Water; },
            rarity = 0, cost = 5, cooldown = new float[] { 14, 14, 14, 13, 11 }, mp = new[] { 12, 10, 10, 8, 8 },
            baseDamage = new float[] { 0, 0, 9.5f, 9.5f, 9.5f }, attackRef = new float[] { 0, 0, 0.35f, 0.35f, 0.35f },
            enemies = new[] { "蛙" }, enemyCooldown = 12, firstUse = 1, steal = 0.15f },
        new Def { type = SkillType.AntlerWard, file = "AntlerWard", name = "角の結界", component = typeof(BlessingSkill),
            description = "常時：角の結界が、すぐ近くまで来た敵を少しずつ押し返し続ける",
            setup = Bless(BlessingSkill.Target.Self, 1f, circle: MagicCircleTextures.Style.Hex, color: Gold, repel: 1.5f, mode: BlessingSkill.Mode.Passive),
            rarity = 2, cost = 12, cooldown = Same(0), mp = Mp(0), range = Up(1, 1.25f),
            enemies = new string[0], enemyCooldown = 12, firstUse = 2, steal = 0.2f, target = SkillTargetType.SmallArea },   // ★ 2026-10-29 大鹿は不倒の角に替えた（データは残す）
        new Def { type = SkillType.TreeVeil, file = "TreeVeil", name = "樹の帳", component = typeof(BlessingSkill),
            description = "常時：光る葉の帳に包まれ、魔法の攻撃で受けるダメージが減る（−15%。敵が持つと周りの敵も）",
            setup = Bless(BlessingSkill.Target.Allies, 1f, magicTaken: 0.85f, radius: 3f, circle: MagicCircleTextures.Style.Holy, color: Gold, mode: BlessingSkill.Mode.Passive),
            rarity = 2, cost = 14, cooldown = Same(0), mp = Mp(0),
            enemies = new string[0], enemyCooldown = 12, firstUse = 2, steal = 0.15f, target = SkillTargetType.SmallArea },   // ★ 2026-10-29 やめた（RetiredContent）

        // ─── 攻撃・呼び出し ───
        new Def { type = SkillType.VineBind, file = "VineBind", name = "蔓縛り", component = typeof(VineBindSkill),
            description = "相手の足元から蔓を伸ばし、縛って動けなくする",
            rarity = 1, cost = 10, cooldown = Same(12), mp = Mp(25),
            baseDamage = Up(12, 24), attackRef = Up(0.4f, 0.7f), range = Up(1, 1.2f), duration = Up(1, 1.2f),
            enemies = new string[0], enemyCooldown = 9, firstUse = 3 },   // ★ 2026-10-29 やめた（RetiredContent）
        // ★ 2026-11-14 作り直し：ドラッグで小さな円を置き、中の相手に印 → 足元の魔法陣から光の矢が回って探し、曲射で刺さる（ボスのスキルなので希少3・強め）
        new Def { type = SkillType.LightArrowRain, file = "LightArrowRain", name = "光矢の雨", component = typeof(LightArrowRainSkill),
            description = "小さな円をドラッグで置くと、中の相手に印が付く。足元の魔法陣から光の矢が生まれ、回って相手を探し、印の相手へ曲射で刺さる（5本。相手が少なければ重ねて当たる）",
            setup = s => { LightArrowRainSkill v = (LightArrowRainSkill)s; v.arrows = 5; v.range = 7f; v.markRadius = 1.4f;
                           v.bigCircle = 3.6f; v.circleIn = 0.7f; v.perArrow = 0.32f; v.gather = 0.6f; v.orbit = 1.0f; v.fireGap = 0.22f;   // 2026-11-14 ゆっくり・大きく
                           v.arrowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArrowLight);
                           v.color = new Color(1f, 0.97f, 0.7f, 0.9f); },
            // ★ 2026-11-14 §9：1 本＝狼の HP の 5〜6 割（星降りの下位互換にしない）。矢 5/5/7/7/9 本は LightArrowRainSkill の表。円は画面の中だけ。CT は最後の矢から
            rarity = 3, cost = 14, cooldown = new float[] { 14, 14, 14, 13, 13 }, mp = new[] { 35, 32, 32, 29, 29 },
            baseDamage = new float[] { 24, 26.5f, 26.5f, 29, 29 }, attackRef = new float[] { 0.85f, 0.92f, 0.92f, 1.0f, 1.0f },
            enemies = new string[0], enemyCooldown = 8, firstUse = 5 },   // ★ 2026-12-11 魔術師から外した（矢雨の上位互換に見えるため。ボス用に残す）。魔術師は光の鎖
        // ★ 2026-12-11 新しい（開発者 案 a）：自動。敵が 3 体以上まとまって近づくと、光の筋が一番近い敵から近くの敵へ跳ねる。敵（魔術師）はプレイヤーの武器を順に縛って結晶に落ちる
        new Def { type = SkillType.LightChain, file = "LightChain", name = "光の鎖", component = typeof(LightChainSkill),
            flavor = "エルフの古い文字から走る光。敵から敵へ跳ねる。",
            description = "自動：敵が 3 体以上まとまって近づくと、光の筋が一番近い敵へ走り、近くの敵へ次々に跳ねて一瞬ひるませる（跳ねるたびに少し弱く）。敵が使うと、こちらの武器を順に縛って止め、結晶に落ちる",
            levels = new[] { "", "威力アップ・MP 13", "跳ねる数 +1（5 体）", "威力アップ・MP 11・CT 8", "跳ねる数 +1（6 体）・ひるみ長く" },
            setup = s => { LightChainSkill c = (LightChainSkill)s; c.color = new Color(0.72f, 1f, 0.78f, 0.95f); },
            rarity = 1, cost = 8, cooldown = new float[] { 9, 9, 9, 8, 8 }, mp = new[] { 15, 13, 13, 11, 11 },
            baseDamage = new float[] { 13, 14.5f, 14.5f, 16, 16 }, attackRef = new float[] { 0.45f, 0.5f, 0.5f, 0.55f, 0.55f },
            enemies = new[] { "エルフの魔術師" }, enemyCooldown = 7, firstUse = 3 },
        // ★ 2026-11-14 作り直し（§2 型B）：武器の届かない遠くの敵（距離を取る敵→一番遠い敵）を狙う。コスト 6・MP 15〜11
        // ★ 2026-12-09 威力を 3 割下げ（23＋攻撃×0.85〜）、爪のひるみを Lv1 から（0.25 秒・Lv5 0.5 秒。DiveStrikeSkill の表）。鷹匠にも持たせる（鷹の呼び声の代わり）
        //   光の鷹は部品（体・頭・尾・左右の羽）を組んで羽ばたかせる（LightHawk）
        new Def { type = SkillType.Dive, file = "Dive", name = "急降下", component = typeof(DiveStrikeSkill),
            flavor = "光の羽から生まれる金色の鷹。遠くの射手ほどよく狙う。",
            description = "自動：武器の届かない遠くの敵がいると、空から金色の光の鷹が降って狩り、爪でひるませる（距離を取る弓・杖を先に）。Lv3 で旋回してもう 1 体",
            levels = new[] { "", "威力アップ・MP 13", "旋回してもう 1 体（半分）", "威力アップ・MP 11・CT 9", "ひるみ 0.5 秒・2 体目 7 割・CT 7" },
            setup = s => { DiveStrikeSkill d = (DiveStrikeSkill)s; d.hawkSprite = AssetDatabase.LoadAssetAtPath<Sprite>(HawkSprite); d.range = 6f; d.color = Gold;
                           d.hawkParts = new HawkParts {
                               body = AssetDatabase.LoadAssetAtPath<Sprite>(HawkPart + "body.png"), head = AssetDatabase.LoadAssetAtPath<Sprite>(HawkPart + "head.png"),
                               tail = AssetDatabase.LoadAssetAtPath<Sprite>(HawkPart + "tail.png"),
                               wingL = AssetDatabase.LoadAssetAtPath<Sprite>(HawkPart + "wing_l.png"), wingR = AssetDatabase.LoadAssetAtPath<Sprite>(HawkPart + "wing_r.png") };
                           // ★ 2026-12-10 関節のある魂の鷹（Tools/build_spirit_hawk.py が作る。あれば こちらを使う）
                           HawkParts hp = d.hawkParts;
                           hp.body = Spirit("body") ?? hp.body; hp.head = Spirit("head") ?? hp.head; hp.tail = Spirit("tail") ?? hp.tail;
                           hp.wingInR = Spirit("wing_in_r"); hp.wingInL = Spirit("wing_in_l"); hp.wingOutR = Spirit("wing_out_r"); hp.wingOutL = Spirit("wing_out_l");
                           hp.folded = Spirit("folded"); },
            rarity = 1, cost = 6, cooldown = new float[] { 10, 10, 10, 9, 7 }, mp = new[] { 15, 13, 13, 11, 11 },
            baseDamage = new float[] { 23, 26.5f, 26.5f, 30, 30 }, attackRef = new float[] { 0.85f, 1.0f, 1.0f, 1.1f, 1.1f },
            enemies = new[] { "鷹", "エルフの鷹匠" }, enemyCooldown = 7, firstUse = 2, steal = 0.2f },
        // ★ 2026-11-14 作り直し（§5 型A「敷く矢の原」）：ドラッグで向き。扇 70°（Lv5 100°）・2.2 先、1 波 5 本 × 3〜4 波。1 本＝狼の HP の 2〜2.6 割。波・矢の原・遅さ・ひるみは VolleySkill の表
        new Def { type = SkillType.ArrowRain, file = "ArrowRain", name = "矢雨", component = typeof(VolleySkill),
            description = "指を置いた所を円で狙い、空へ射ち上げた光の矢を、足元の瞳の魔法陣が開眼するたびに降らせる（波で。最後は巨大な矢）。刺さった矢が「矢の原」になって残り、中の敵は遅く、初めて入った敵はひるむ（後から入った敵にも）",
            setup = s => { VolleySkill v = (VolleySkill)s; v.reach = 2.2f; v.arrowsPerWave = 5; v.waveGap = 0.4f; v.hitRadius = 0.5f; v.areaRadius = 0.85f;
                           v.color = new Color(1f, 0.9f, 0.5f, 0.9f);
                           v.arrowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArrowHunting); },
            rarity = 2, cost = 12, cooldown = new float[] { 15, 15, 15, 14, 14 }, mp = new[] { 30, 27, 27, 24, 24 },
            baseDamage = new float[] { 9.5f, 11, 11, 12.5f, 12.5f }, attackRef = new float[] { 0.35f, 0.4f, 0.4f, 0.44f, 0.44f },
            enemies = new string[0], enemyCooldown = 15, firstUse = 4, steal = 0.15f },   // ★ 2026-12-25 浅瀬の弓長は渡らずの縄に替えた（矢雨は 11 章の英霊の弓兵が使う）
        // ★ 2026-12-25 新しい：線を引いて「通さない縄」を張る（浅瀬の弓長。矢雨の代わり）。数字は【仮】
        new Def { type = SkillType.NoCrossRope, file = "NoCrossRope", name = "渡らずの縄", component = typeof(NoCrossRopeSkill),
            flavor = "浅瀬に渡された、境の縄。断りなく越えた者を、縄は離さない。",
            description = "指で引いた線の両端に矢が刺さり、間に光の縄が張られる。触れた敵は縄に取られて動けず、何度か触れると縄が締まって弾ける（触れた回数が多いほど強い）。敵が使うと、こちらの武器の輪に縄を掛け、越える武器を引っかけて鈍らせる",
            levels = new[] { "", "威力アップ・MP 27", "触れる回数 4 まで・縛る時間が長く", "威力アップ・MP 24・CT 14", "縄が長くもつ" },
            setup = s => { NoCrossRopeSkill r = (NoCrossRopeSkill)s; r.color = new Color(0.53f, 0.95f, 0.9f, 1f); },
            rarity = 2, cost = 12, cooldown = new float[] { 15, 15, 15, 14, 14 }, mp = new[] { 30, 27, 27, 24, 24 },
            baseDamage = new float[] { 10, 11.5f, 11.5f, 13, 13 }, attackRef = new float[] { 0.38f, 0.43f, 0.43f, 0.47f, 0.47f },
            enemies = new[] { "浅瀬の弓長" }, enemyCooldown = 15, firstUse = 4, steal = 0.15f },
        // ★ 2026-11-14 作り直し（§3 型B「常時の相棒」）：常時。鷹がずっと結晶の上にいて、武器の輪の外の一番近い敵をつつく（狼の HP の 1〜1.4 割）。受けるダメージ up はやめた
        new Def { type = SkillType.HawkCall, file = "HawkCall", name = "鷹の呼び声", component = typeof(HawkGuardSkill),
            description = "常時：相棒の鷹が結晶の上にいて、武器の届かない一番近い敵へ小さく急降下してつつく。Lv3 でとどめを刺すと MP が戻る、Lv5 で 2 羽（敵が使うと鷹を呼ぶ）",
            setup = s => { HawkGuardSkill h = (HawkGuardSkill)s; h.color = new Color(0.75f, 0.55f, 0.3f, 0.95f); h.gold = Gold;
                           h.hawkSprite = AssetDatabase.LoadAssetAtPath<Sprite>(HawkSprite);
                           h.hawkEnemy = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/鷹.prefab"); h.maxSummoned = 3; },
            rarity = 1, cost = 8, cooldown = Same(0), mp = Mp(0),
            baseDamage = new float[] { 4.7f, 5.6f, 5.6f, 6.6f, 6.6f }, attackRef = new float[] { 0.18f, 0.22f, 0.22f, 0.25f, 0.25f },
            enemies = new string[0], enemyCooldown = 12, firstUse = 2 },   // ★ 2026-12-09 鷹匠は急降下に替えた（スキルの数の方針で 2 章から外す。データは残す）
        new Def { type = SkillType.SplitImage, file = "SplitImage", name = "分身", component = typeof(SplitImageSkill),
            description = "装備の先頭から数本の武器に金色の幻影が現れ、元の 4 割の強さで逆回りに回って戦う。Lv5 は消える時に幻影が敵へ突っ込む（王子が使うと、剣の分身を呼ぶ）",
            setup = s => { SplitImageSkill si = (SplitImageSkill)s;   // ★ 2026-10-29 王子は戦いの途中（HPが75%を切ったら）で、剣の分身を呼ぶ
                           si.enemyClonePrefabs = new[] {
                               AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/{Chapter2SetupMenu.PrinceSwordImage}.prefab") };
                           si.enemyCallBelowHP = 0.75f; si.duration = 12f; },   // 2026-11-14 8→12 秒（荒熊・号令との差。幻影は逆回り）
            // ★ 2026-11-14 §10：幻影は先頭から 3/5/8/10/13 本・強さ 4 割・10〜12 秒（表はクラス）。Lv5 突進のダメージは baseDamage/attackRef
            rarity = 3, cost = 16, cooldown = new float[] { 24, 24, 24, 23, 23 }, mp = new[] { 40, 37, 37, 34, 34 },
            baseDamage = new float[] { 10, 12, 12, 14, 14 }, attackRef = new float[] { 0.35f, 0.4f, 0.4f, 0.5f, 0.5f },
            enemies = new[] { "エルフの王子の分身" }, enemyCooldown = 14, firstUse = 3, steal = 0.15f },

        // ─── 2026-10-29 足した物 ───
        // ★ 2026-11-14 作り直し（§4 型C「種が咲くまで待つ回復」）：専用クラス ForestGraceSkill。4 秒後に咲いて 18〜26% 回復（表はクラスに）。MP 15〜11
        new Def { type = SkillType.ForestGrace, file = "ForestGrace", name = "森の恵み", component = typeof(ForestGraceSkill),
            description = "足元に種を植え、4 秒後に花が咲いて回復する（待つ代わりに MP のわりに多い）。Lv3 で MP も戻り、Lv5 は咲いた後も少し回復（敵が使うと、傷ついた仲間の足元に）",
            setup = s => { ForestGraceSkill g = (ForestGraceSkill)s; g.color = Leaf; },
            rarity = 1, cost = 8, cooldown = new float[] { 14, 14, 14, 13, 13 }, mp = new[] { 15, 13, 13, 11, 11 },
            enemies = new[] { "鹿", "エルフの癒し手" }, enemyCooldown = 10, firstUse = 3, steal = 0.15f, target = SkillTargetType.SmallArea },
        // ★ 2026-11-14 作り直し（§7 型C「倒れずに起き上がる」）：専用クラス UnyieldingAntlerSkill。無敵 4〜4.5 秒の間に結晶が組み直され、起き上がる時に 15〜20% 回復。Lv3 押しのけ、Lv5 2 回。コスト 12→10
        new Def { type = SkillType.UnyieldingAntler, file = "UnyieldingAntler", name = "不倒の角", component = typeof(UnyieldingAntlerSkill),
            description = "常時：倒れるダメージを受けても HP 1 で踏みとどまり、無敵の間に結晶が組み直されて、起き上がる時に回復する（1 ステージ 1 回。Lv5 は 2 回）",
            setup = s => { UnyieldingAntlerSkill u = (UnyieldingAntlerSkill)s; u.color = Gold; },
            rarity = 2, cost = 10, cooldown = Same(0), mp = Mp(0),
            enemies = new[] { "大鹿" }, enemyCooldown = 12, firstUse = 0, steal = 0.2f },
        // ★ 2026-11-14 作り直し（§8 型C「節目で根が噴き出す」）：専用クラス WardenWrathSkill。HP の節目で根が噴き出し周りを縛る（新しい状態）＋根のダメージ（狼の HP の 2〜3 割）。「HP が減るほど攻撃 up」はやめた。コスト 12→10
        new Def { type = SkillType.WardenWrath, file = "WardenWrath", name = "大樹の怒り", component = typeof(WardenWrathSkill),
            description = "常時：HP が節目（50%・25%。Lv3 から 75% も）を越えて減ると、結晶の周りから根が噴き出して周りの敵を縛る（動けないが攻撃はする）＋少しダメージ",
            setup = s => { WardenWrathSkill w = (WardenWrathSkill)s; w.color = Bark; },
            rarity = 2, cost = 10, cooldown = Same(0), mp = Mp(0),
            baseDamage = new float[] { 9.5f, 9.5f, 9.5f, 14, 14 }, attackRef = new float[] { 0.35f, 0.35f, 0.35f, 0.55f, 0.55f },
            enemies = new string[0], enemyCooldown = 12, firstUse = 0, steal = 0.15f },   // ★ 2026-12-15 守り人は払いの護衛に替えた（データは残す。後の章で使うか考える）
        // ★ 2026-12-15 2 章 8 面の 2 人を作り直し（開発者「巫女は結界」「守り人は攻撃もするけど守り特化の護衛」）
        new Def { type = SkillType.WedgeWard, file = "WedgeWard", name = "楔の結界", component = typeof(WedgeWardSkill),
            flavor = "里の巫女が打つ若木の楔。三本そろえば、外からは何も通さない。",
            description = "結晶の周りに楔を 3 本刺して結界を張る。中に入った敵の弾は、ほとんど止まるほど遅くなる（敵が使うと、中の敵が外から受けるダメージが 1 割に。楔を壊すと消える）",
            levels = new[] { "", "弾がもっと遅く・長く・MP 23", "長く", "弾がもっと遅く・長く・MP 21", "長く・CT 16" },
            setup = s => { WedgeWardSkill w = (WedgeWardSkill)s; w.color = new Color(0.62f, 1f, 0.6f, 0.95f); },
            rarity = 2, cost = 12, cooldown = new float[] { 18, 18, 17, 17, 16 }, mp = new[] { 25, 23, 23, 21, 21 },
            enemies = new[] { "樹の巫女" }, enemyCooldown = 14, firstUse = 4, steal = 0.15f },
        new Def { type = SkillType.GuardParry, file = "GuardParry", name = "払いの護衛", component = typeof(GuardParrySkill),
            flavor = "里を守る騎士の大剣。届く所に来た物は、すべて払う。",
            description = "常時：敵が結晶のすぐ近くまで来ると、霊の大剣が周りを一薙ぎして押し返す（敵が使うと、届く所に入った武器と弾を払う）",
            levels = new[] { "", "", "間隔 7 秒・押す力アップ", "威力アップ", "間隔 6 秒・押す力アップ" },
            setup = s => { GuardParrySkill g = (GuardParrySkill)s; g.color = new Color(1f, 0.9f, 0.55f, 0.95f); g.swordSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/assets/weapons/c2_warden_greatsword_00.png"); },
            rarity = 2, cost = 12, cooldown = Same(0), mp = Mp(0),
            baseDamage = new float[] { 8, 8, 8, 11, 11 }, attackRef = new float[] { 0.3f, 0.3f, 0.3f, 0.4f, 0.4f },
            enemies = new[] { "守り人" }, enemyCooldown = 0, firstUse = 0, steal = 0.15f },
    };

    [MenuItem("Tools/スキル/2章のスキルを作って敵に持たせる")]
    public static void Build()
    {
        EnsureFolder(PrefabFolder);
        EnsureFolder(DataFolder);
        ClearAssignments();   // ★ 2026-10-28：持たせる敵を替えたので、前の割り当てを消してから付け直す
        foreach (Def d in Defs())
        {
            GameObject prefab = EnsurePrefab(d);
            SkillData data = EnsureData(d, prefab);
            if (data == null) continue;
            foreach (string enemy in d.enemies) AssignToEnemy(d, data, enemy);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("2章のスキル：作成と敵への割り当てが終わりました");
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }

    // 本体の Prefab：毎回この設定に入れ直す
    static GameObject EnsurePrefab(Def d)
    {
        string path = $"{PrefabFolder}/{d.file}Skill.prefab";
        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
        GameObject obj = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject($"{d.file}Skill");
        // ★ 仕組みを替えたスキル（光矢の雨：星読みの火 → 一斉射など）は、前の仕組みを外す
        foreach (SkillBase old in obj.GetComponents<SkillBase>())
            if (old.GetType() != d.component) Object.DestroyImmediate(old);
        SkillBase skill = (SkillBase)obj.GetComponent(d.component);
        if (skill == null) skill = (SkillBase)obj.AddComponent(d.component);
        skill.skillName = d.name;
        skill.cooldown = d.cooldown[0];
        skill.mpCost = d.mp[0];
        if (skill is StarFireSkill star && star.markSprite == null) star.markSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MagicCircle);
        d.setup?.Invoke(skill);

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(obj, path);
        if (exists) PrefabUtility.UnloadPrefabContents(obj); else Object.DestroyImmediate(obj);
        return saved;
    }

    static SkillData EnsureData(Def d, GameObject prefab)
    {
        string path = $"{DataFolder}/{d.file}_Data.asset";
        SkillData data = AssetDatabase.LoadAssetAtPath<SkillData>(path);
        Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{IconFolder}/{d.icon ?? d.file}.png");
        // ★ 2026-10-28：2章のスキルは、ここの値が正（毎回入れ直す。役割分けで値を直したため）
        bool isNew = data == null;
        if (isNew) data = ScriptableObject.CreateInstance<SkillData>();
        data.skillName = d.name;
        data.description = string.IsNullOrEmpty(d.flavor) ? d.description : d.flavor + "\n" + d.description;
        data.skillType = d.type;
        data.rarity = d.rarity;
        data.skillCost = d.cost;
        data.cooldown = d.cooldown[0];
        data.mpCost = d.mp[0];
        data.skillPrefab = prefab;
        data.iconSprite = icon;
        data.levelData = new SkillLevelData[5];
        int[] upgrade = { 0, 100, 200, 400, 800 };
        for (int i = 0; i < 5; i++)
            data.levelData[i] = new SkillLevelData
            {
                upgradeCost = upgrade[i],
                mpCost = d.mp[i],
                cooldown = d.cooldown[i],
                baseDamage = d.baseDamage != null ? d.baseDamage[i] : 0f,
                attackReferenceRate = d.attackRef != null ? d.attackRef[i] : 0f,
                baseHeal = d.baseHeal != null ? d.baseHeal[i] : 0f,
                hpReferenceRate = d.hpRef != null ? d.hpRef[i] : 0f,
                rangeMultiplier = d.range != null ? d.range[i] : 1f,
                durationMultiplier = d.duration != null ? d.duration[i] : 1f,
                levelDescription = d.levels != null && i < d.levels.Length ? d.levels[i] : i == 2 ? "特殊効果1が付く" : i == 4 ? "特殊効果2が付く" : "",
            };
        data.effectValue = data.levelData[0].baseDamage + data.levelData[0].baseHeal;
        if (isNew) AssetDatabase.CreateAsset(data, path);
        EditorUtility.SetDirty(data);
        return data;
    }

    // 2章の敵から、2章のスキルを全部外す（武器を持つ雑魚はスキルを持たない。2026-10-28）
    static readonly string[] Chapter2Enemies =
    {
        "エルフの斥候", "エルフの弓兵", "エルフの魔弓手", "エルフの騎士", "エルフの盾持ち", "エルフの障壁番", "エルフの剣士", "エルフの槍衛士", "エルフの癒し手", "エルフの見習い術士", "エルフの魔術師", "エルフの魔導士",
        "エルフの鷹匠", "浅瀬の弓長", "樹の巫女", "守り人", "エルフの王子の分身", "小鳥", "リス", "蛙", "鹿", "鷹", "大鹿",
    };

    static void ClearAssignments()
    {
        foreach (string enemy in Chapter2Enemies)
        {
            string path = $"{EnemyFolder}/{enemy}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            EnemySkillController skills = root.GetComponent<EnemySkillController>();
            int removed = skills != null ? skills.skillSlots.RemoveAll(sl => sl == null || sl.skillData == null
                || AssetDatabase.GetAssetPath(sl.skillData).StartsWith(DataFolder)) : 0;
            if (removed > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void AssignToEnemy(Def d, SkillData data, string enemy)
    {
        string path = $"{EnemyFolder}/{enemy}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
        {
            Debug.LogWarning($"2章のスキル：敵の Prefab がありません：{path}（先に「2章を作成」を実行）");
            return;
        }
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        EnemySkillController skills = root.GetComponent<EnemySkillController>();
        if (skills == null) skills = root.AddComponent<EnemySkillController>();
        skills.skillSlots.RemoveAll(s => s == null || s.skillData == null || s.skillData == data || s.skillData.skillType == d.type);
        skills.skillSlots.Add(new EnemySkillSlot
        {
            skillData = data,
            stealChance = d.steal,
            targetType = d.target,
            triggerType = SkillTriggerType.Cooldown,
            activationRate = d.rate,
            cooldownOverride = d.enemyCooldown,
            firstUseDelay = d.firstUse,
            level = 1,
            projectileSpeedScale = 1f,
        });
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }
}
