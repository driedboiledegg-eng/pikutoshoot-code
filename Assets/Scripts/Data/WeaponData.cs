using System.Collections.Generic;
using UnityEngine;

// 武器の等級
public enum WeaponRarity
{
    C,    // コモン（白）
    R,    // レア（緑）
    SR,   // スーパーレア（青）
    SSR,  // ダブルスーパーレア（紫）
    UR    // ウルトラレア（金）
}

// 武器の動作タイプ
public enum WeaponMoveType
{
    Ranged,       // 遠距離
    Melee,        // 近接
    InstantLaser  // ★追加：一瞬で出る光線
}

// ★ 近接武器の攻撃の動き（MeleeWeapon）
public enum MeleeMotion
{
    Swing,   // 振り抜き：振りかぶって弧を描いて振り抜く（連続で斬る時は左右交互）。剣・短剣・木の枝
    Thrust,  // 突き：少し引いてから、まっすぐ素早く突き出す。槍
    Smash,   // 叩きつけ：大きく振り上げて叩きつける。当たった瞬間につぶれる。棍棒・大剣・農具
    Bash,    // 押し出し：体当たりのように前へ押す。盾
    Legacy,  // 以前の動き（その場で拡大・縮小）
    Sweep    // ★ 2026-10-29 薙ぎ払い：大きく後ろへ引き、広い弧で横一文字に薙ぐ。大剣（大樹薙ぎの大剣）
}

// ★ 2026-12-08 武器ごとの振り方・撃ち方の個性（docs/WEAPON_MOTION_PLAN.md）
public enum WeaponMotionStyle
{
    Default,
    ChildSwing,     // 木の枝：子どものちゃんばら（軽く速い横振り・少しぶれる）
    SpearDrill,     // 粗末な槍：兵の三段突き（一突きごとに前へ・最後だけ深く）
    MasterSword,    // 古木の木剣：剣術の三連（袈裟・逆袈裟・突き・残心）
    SickleReap,     // 草刈り鎌：刈り払い（低く手前へ引いて切る ×2 → 一回転して最後の一刈り）
    HoeTill,        // 鍬：耕す（振り上げて真下へ・刺さって止まる・引き抜く）
    ShieldPress,    // 板盾：半歩詰めてどんと押す → すぐ立て直す
    Underhand,      // 石：下手投げ
    NoviceBow,      // 粗末な弓：素人の弓（引きが浅く、放つとぶれる）
    HunterBow,      // 狩猟弓：低く構えてじっくり引き、一瞬止めて放つ
    ChopThrow,      // 手斧：薪割り投げ（頭の上から縦に）
    Javelin,        // 潮見の槍：やり投げ（肩に担いで乗り出し一直線）
    HarpoonThrust,  // 漁師の銛：銛突き（下から前へ突き出して投げる）
    CatapultSpring, // 投石器：据えて引き絞り、ばねで跳ね上げる
    ScoopThrow,     // 熊手：すくい投げ（下から跳ね上げる）
    PageCast,       // 獣使いの手引書：ページをめくり、左右交互に本を振って放つ
    StarBow,        // ★ 2026-12-15 星穿ちの長弓（浅瀬の弓長）：満月に引き絞り、矢じりに星の光・狙いの光の線 → 放つと弓が反って戻る。光の矢に星屑の尾
    SeedSow,        // ★ 2026-12-15 咲き種の魔導書（樹の巫女）：本を開いて手をかざすと、ページの上で種が芽吹く → 指で弾くように放つ
    TreeCleave,     // ★ 2026-12-15 大樹薙ぎの大剣（守り人）：肩に担いで踏ん張り → 大きく横に薙ぐ（葉が舞う）→ 地面に食い込み、引き抜く
    DawnBow,        // ★ 2026-12-15 曙光の王弓（エルフの王子の分身）：矢を持たずに引くと、指の間に光が集まって光の矢になる → 放つと弦が震え、弓が押し返される
    // ★ 2026-12-19 2 章のふつうの武器（docs/WEAPON_MOTION_PLAN.md「2 章のふつうの武器」）。エルフらしく静か・しなやか・葉と光
    DaggerDance,    // 葉擦れの短剣（エルフの剣士）：逆手でくるりと回りながら左右に小さく速く 4 回 → 最後だけ大きく払う。葉が舞う
    KnightThrust,   // 森騎士の長剣（エルフの騎士）：切っ先を相手へ水平に構えて光をためる → 一直線に深く突く（光の筋）→ 剣を立てて構え直す
    LeafParry,      // 葉守りの短剣（障壁番）：短剣を立てて待ち、短く鋭く払う（葉の光が散る）→ すぐ立て直す
    TwinThrust,     // 対の近衛剣（近衛）：2 本を交差させて構え → 左右へ開きながら同時に突く
    MirrorParry,    // 白枝の近衛剣（王子の分身）：立てて払い、切っ先で小さく円を描いて戻る。反対側の分身の剣も鏡写しに払う
    LowJavelin,     // 森林の投げ槍（巡回兵）：腰の横に低く構え、地面と平行にまっすぐ投げる。投げた手は前に残す
    NoviceChant,    // 宿木の杖（見習い術士）：ぎこちなく揺れ、実が光ってふくらむ → ぽんと撃つ。時々ぱちっとのけぞる
    SeedFlick,      // 若枝の杖（防衛魔術師）：先の若枝で種がふくらむ → しなるように振って弾き飛ばす
    LeafLob,        // 森の魔導書（魔術師）：ページから光の葉が集まって玉になる → 山なりに放り上げる → ぱたんと閉じる
    JadeAim,        // 翠玉の指輪（宮廷魔術師）：指輪がくるりと回って光り、狙う所へ細い光の線 → 小さな光弾。静か
    BuddingBow,     // 世界樹の弓（魔弓手）：引くと弓の両端に若葉が芽吹き、弦が若葉色に光る → 放つと若葉が散る
    // ★ 2026-12-23 3 章（docs/WEAPON_MOTION_PLAN.md「3 章」）。ドワーフらしく重い・確か・職人の手つき・火花と土ぼこり
    PickDig,        // 鉱山用つるはし（鉱夫）：肩の上から短く速く 2 回打ち下ろす（石のかけらと火花）→ こつんと引き抜く
    ForgeStrike,    // 鉄槌（鍛冶屋）：頭の上で止めて赤く光る → 真下へ打ち下ろす → 火花・金床のように小さく跳ね返る
    GroundBreak,    // 破城棍（親方）：背中へ担いで沈む（赤熱・小石が浮く）→ 叩きつけ地割れが走る → ひねって引き抜く
    RingSpin,       // 鉄輪刃（名工）：輪を立てて回す（赤熱の光・回るほど火花）→ 頭の上から叩きつける
    FlailSwing,     // 鉄球鎖：頭の上で鉄球をぐるりと回して勢いをつけ → 大きな弧で払う → 鎖がたるんで戻る
    WallBash,       // 鉄の大盾（坑道の衛兵）：どしんと据えて腰を落とす → 一歩踏み込んで叩きつける → 据え直す
    RuneWard,       // 魔法盾（ルーン刻み）：ルーンが光って浮かぶ → 短く押し出し、光の輪
    BannerPlant,    // 王家の戦旗：竿を高く掲げて旗をなびかせる → 前へ突き下ろして地面に突き立てる
    WindlassBolt,   // 鉄弩（石弓兵）：下へ向けて弦をがたがた巻く → 構えて止まる → 大きく跳ねる
    RapidBolt,      // 迎撃弩：腰だめに構え、かちかちと小さく跳ねながら続けて撃つ
    AxeWhirl,       // 両刃投げ斧（用心棒）：体の横で一回転させて勢いをつけ、横から投げる
    HammerToss,     // 投げ槌（炉の番人）：肩の後ろに担ぎ、体をひねって縦に回して投げる
    MaulSpin,       // 鉄砕きの大槌：両手でぐるりと一回転して（ハンマー投げ）放る
    KingsThrow,     // 深鉄の双刃斧（王）：頭の上で 2 回転、刃が光る → 振り下ろすように投げる
    FuseLob,        // 発破筒（発破師）：持ち上げると導火線にぱちぱち火花 → 山なりにぽいっと
    CrystalGrow,    // 鉱石の杖：先の鉱石が光り結晶がふくらむ → 杖で地面を突いて放つ
}

// ★ 遠距離武器の攻撃の動き（RangedWeapon など。構えている間と、撃った直後）
public enum RangedMotion
{
    Draw,    // 引き絞る：構えている間に少し後ろへ引き、放つと前へ跳ねる。弓
    Throw,   // 投げる：後ろへ振りかぶり、放つと前へ振り抜く。石・ブーメラン
    Cast,    // 念じる：浮き上がって小さく震え、放つとふくらむ。札・魔導書・杖
    Recoil,  // 反動：構えは静かに、撃った瞬間に後ろへ跳ねて銃口が上がる。銃・大砲・光線
    Legacy,  // 以前の動き（縮んでから弾けるように拡大）
    Sling    // ★ 2026-11-12 投石紐：持ち手を軸に少なくとも一回転して、石が狙いの方を向いた所で放つ（SlingSpin が回す）
}

// 公転軌道の形
public enum OrbitShape
{
    Circle, // 真円
    Ellipse // 楕円（orbitPrecessionSpeedと組み合わせると花びら状の軌跡を疑似的に再現できる）
}

// CreateAssetMenuをつけることで
// Projectウィンドウから右クリックで作成できる
[CreateAssetMenu(
    fileName = "NewWeapon",
    menuName = "Game/WeaponData")]
public class WeaponData : ScriptableObject
{
    [Header("=== 基本情報 ===")]
    [Tooltip("武器の名前")]
    public string weaponName = "新しい武器";

    [Tooltip("武器の説明文")]
    [TextArea(2, 4)]
    public string description = "武器の説明";

    [Tooltip("武器の等級")]
public WeaponRarity rarity = WeaponRarity.C;

    [Tooltip("ショップでの販売価格（ゴールド）")]
    public int shopPrice = 100;

    [Header("=== 見た目 ===")]
    [Tooltip("武器のSprite（見た目）")]
    public Sprite weaponSprite;

    [Tooltip("武器のアイコン（UI用）")]
    public Sprite iconSprite;

    // ★ 2026-12-27 一覧・装備・結果に出す絵。コードで描く武器（WeaponArt）は、戦闘と同じ絵を書き出した物
    public Sprite Picture { get { Sprite s = WeaponLook.Picture(this); return s != null ? s : iconSprite != null ? iconSprite : weaponSprite; } }

    [Tooltip("武器のサイズ")]
    public Vector2 weaponScale = new Vector2(0.4f, 0.4f);

    [Header("=== 2026-11-08 作り直しの絵（docs/WEAPON_ART_PLAN.md。Assets/assets/weapons/v2）===")]
    [Tooltip("攻撃している間（構え・発射・直後）だけ差し替える絵。血の武器の「血が広がる」、開いた本など。無ければ待機の絵のまま")]
    public Sprite attackSprite;
    [Tooltip("弾の絵。projectilePrefab の絵をこれに差し替える（無ければプレハブの絵のまま）")]
    public Sprite projectileSprite;
    [Tooltip("弾の絵を使う時の弾の大きさ（プレハブの大きさの代わりに使う）")]
    public float projectileSpriteScale = 1f;
    [Tooltip("本体から離れて動く部品の絵（縄・鎖・鉄球・珠）。使い方は武器ごとのコードで決める")]
    public Sprite[] partSprites;
    [Tooltip("その場に残る物の絵（薔薇・岩・壁・雲・残像）。使い方は武器ごとのコードで決める")]
    public Sprite[] placedSprites;

    [Header("=== 弾・エフェクト設定 ===")]
    [Tooltip("発射する弾のPrefab（遠距離のみ）")]
    public GameObject projectilePrefab;

    [Tooltip("斬撃エフェクトのPrefab（近接のみ）")]
    public GameObject slashEffectPrefab;

    [Tooltip("弾が飛びながら回る速さ（度/秒）。0なら回らずに進む方向を向く（矢）。\n" +
             "投げた鍬・手斧・石などは回す。大きいほど速く回る")]
    public float projectileSpinSpeed = 0f;

    [Header("=== 武器属性 ===")]
    [Tooltip("武器の属性")]
    public WeaponElement element = WeaponElement.Physical;

    [Tooltip("攻タイプ or 防タイプ")]
    public WeaponType weaponType = WeaponType.Attack;

    [Header("=== 奪取（敵が持つ武器の時だけ使う）===")]
    [Tooltip("この武器を持つ敵を倒して奪った時に、プレイヤーが手に入れる武器\n" +
             "（敵の強さはこのデータのまま、奪った物だけプレイヤー用の武器にそろえる）\n" +
             "未設定なら奪えない")]
    public WeaponData stealResult;

    [Tooltip("奪える基本の確率（0〜1）。敵の倍率・止めを刺した条件で上がる")]
    [Range(0f, 1f)] public float stealChance = 0.15f;

    [Tooltip("遠距離 or 近接")]
    public WeaponMoveType moveType = WeaponMoveType.Ranged;

    [Header("=== 狙う敵（2026-11-04 武器ごとに決める。プレイヤーは選べない）===")]
    [Tooltip("この武器が射程の中から狙う敵（WeaponTargeting）。遠距離武器の個性。近接・防御は「近い敵」でよい")]
    public TargetPriority targetPriority = TargetPriority.Nearest;
    // ★ 2026-11-12 刻印の作り直し：この武器に付かない刻印（個性と重なって機能しない物だけ。docs/WEAPON_128_TALLY.md の「付かない刻印」）。
    //   武器の仕組みの欄（spreadCount など）から自動で外す物は Engravings.Excluded にある。ここは手で足す分
    [Tooltip("この武器に付かない刻印（個性と重なって機能しない物だけ）")]
    public List<UniqueEffectType> excludedEngravings = new List<UniqueEffectType>();
    [Tooltip("（防御武器）敵の弾より、敵を先に狙う")]
    public bool enemiesBeforeBullets;
    [Tooltip("（防御武器）防ぐだけ：敵を攻撃しない（弾を消し、近接の一撃を受け止めるだけ）")]
    public bool blockOnly;

    [Header("=== 攻撃の動き ===")]
    [Tooltip("近接武器の動き：振り抜き（剣）／突き（槍）／叩きつけ（棍棒・大剣）／押し出し（盾）")]
    public MeleeMotion meleeMotion = MeleeMotion.Swing;
    [Tooltip("左へ曲がる鎌。刃は曲がりの内側なので、振り抜き・叩きつけで曲がった先が後ろ（内側が前）になるよう、振る向きに合わせて絵を左右に裏返す")]
    public bool bladeOnLeft;

    [Tooltip("遠距離武器の動き：引き絞る（弓）／投げる（石）／念じる（札・魔導書）／反動（銃・大砲）")]
    public RangedMotion rangedMotion = RangedMotion.Draw;

    [Tooltip("★ 2026-12-08 武器ごとの振り方・撃ち方の個性（元の持ち主に合わせる。docs/WEAPON_MOTION_PLAN.md）。Default なら meleeMotion / rangedMotion の基本の動き。持つ敵も、奪ったプレイヤーも同じ")]
    public WeaponMotionStyle motionStyle = WeaponMotionStyle.Default;
    [Tooltip("★ 2026-12-08 弓の弦をコードで描く（絵は弦の無い弓。引き絞ると弦が引かれる。BowString）")]
    public bool bowString;
    [Tooltip("★ 2026-12-08 本のページがめくれる途中の絵（[0]＝閉じた本のページが舞う・[1]＝開いた本の真ん中のページがめくれる）。開く・閉じる時に [0]、撃つたびに [1] を一瞬はさむ（PageFlip）")]
    public Sprite[] pageFrames;

    [Header("=== 軌道設定 ===")]
    [Tooltip("周回速度（度/秒）")]
    public float orbitSpeed = 90f;

    [Tooltip("長押し時の速度")]
    public float orbitSpeedAtMax = 45f;

    [Tooltip("デフォルト半径")]
    public float defaultRadius = 1.5f;

    [Tooltip("最大半径（遠距離）/ 最小半径（近接）")]
    public float altRadius = 3.5f;

    [Tooltip("長押しで軌道が切り替わるのにかかる時間（秒）。小さいほど素早く、大きいほどゆったり。\n" +
             "軽い武器は素早く、重い武器はゆったりにすると個性が出る")]
    public float radiusChangeTime = 0.3f;

    [Header("=== 軌道の形（個性付け） ===")]
    [Tooltip("公転軌道の形状")]
    public OrbitShape orbitShape = OrbitShape.Circle;

    [Tooltip("楕円の潰れ具合（1=真円、小さいほど潰れる）\nOrbitShapeがEllipseのときに使用")]
    [Range(0.3f, 1f)]
    public float orbitEllipseRatio = 1f;

    [Tooltip("軌道の向きがゆっくり回転する速さ（度/秒）\n" +
             "0で回転しない。楕円と組み合わせて値を大きめにすると、" +
             "楕円の向きがぐるぐる回転し、花びら状の軌跡を疑似的に再現できる")]
    public float orbitPrecessionSpeed = 0f;

    [Header("=== 待機回転の個性付け ===")]
    [Tooltip("待機中（ターゲット未確保時）の基準となる自転速度（度/秒）")]
    public float idleSpinSpeed = 140f;

    [Tooltip("速度のブレ幅（基準速度に対する割合）\n" +
             "1以上にすると、時々回転方向が逆転することがある")]
    [Range(0f, 2f)]
    public float idleSpinVariation = 1.4f;

    [Tooltip("次の速度に切り替わるまでの平均間隔（秒）\n" +
             "短いほどせわしなく動きが変わる武器になる")]
    public float idleSpinChangeInterval = 1.2f;

    [Tooltip("新しい速度へ加速・減速する速さ\n" +
             "大きいほど「カクッ」と急に切り替わり、小さいほどふわっと滑らかに変化する")]
    public float idleSpinAccel = 400f;

    [Header("=== 攻撃設定 ===")]
    [Tooltip("攻撃範囲")]
    public float attackRange = 2f;

    [Tooltip("弾の速度（遠距離のみ）")]
    public float projectileSpeed = 10f;

    [Tooltip("1回の攻撃で続けて放つ弾の数（遠距離のみ）。魔導書は2つ")]
    [Min(1)] public int burstCount = 1;

    [Tooltip("続けて放つ弾の間（秒）")]
    public float burstInterval = 0.18f;

    [Tooltip("状態遷移時間")]
    public float firingDuration = 0.3f;
    public float postFireDuration = 3f;
    public float chargingDuration = 3.7f;

    [Header("=== 近接武器設定 ===")]
    [Tooltip("突進速度（近接のみ）")]
    public float dashSpeed = 15f;

    [Tooltip("防御武器が防ぐ時の倍率（2026-10-26）。防ぐ力 ＝ 一撃 × この倍率 が、来た攻撃・弾以上なら全部消す。\n" +
             "盾は高く、木剣・熊手などは低く。攻撃の武器では使わない。\n" +
             "決め方：一撃×倍率×1秒の発射数 が、同格の攻撃武器の1秒のダメージ×1.5〜2。連射1.5〜2／普通3〜4／重い8〜12")]
    public float blockMultiplier = 3f;   // ★ 2026-11-08 既定を5→3（決め方は docs/WEAPON_128_TALLY.md「守りの倍率の決まり」）

    [Tooltip("斬撃回数（近接のみ）")]
    public int slashCount = 2;

    [Tooltip("斬撃範囲（近接のみ）")]
    public float slashRadius = 0.8f;
    [Tooltip("★ 2026-10-28 近接：当てた敵を押し返す強さ（1＝ふつう。草刈り鎌は強く押し返す）")]
    public float hitKnockback = 1f;
    [Tooltip("★ 2026-12-27 チャージ（薙ぎ払い・溜め撃ち）で押し返す強さ。0＝自動（攻撃の間隔が長いほど強い。近接は hitKnockback も掛ける）")]
    public float chargeKnockback;
    public float ChargeKnock
    {
        get
        {
            if (chargeKnockback > 0f) return chargeKnockback;
            float tempo = Mathf.Clamp(Mathf.Sqrt((firingDuration + postFireDuration + chargingDuration) / 2.5f), 0.5f, 1.5f);   // 2.5 秒の武器で 1
            return moveType == WeaponMoveType.Melee ? 4.5f * tempo * Mathf.Clamp(hitKnockback, 0.6f, 1.6f) : 2f * tempo;
        }
    }

    [Header("=== 2026-10-29 対の剣・咲く種 ===")]
    [Tooltip("近接：もう1本の剣（分身の刃）が並んで振る。射程に別の敵がいればそちらを、1体しかいなければ同じ敵を斬る（対の近衛剣）。敵が持つと振る回数が2倍")]
    public bool twinStrike;
    [Tooltip("遠距離：弾が敵か敵の弾に当たった所で止まり、花が咲く（絵が入っていれば有効。咲き種の魔導書）。花は続く間、相手の弾を打ち消し、中の相手に少しずつダメージ")]
    public Sprite[] bloomFrames;
    public Sprite bloomRing;
    public Sprite[] bloomPetals;
    [Tooltip("花が咲いている時間（秒）")]
    public float bloomDuration = 3f;
    [Tooltip("花の半径（障壁と、ダメージの範囲）")]
    public float bloomRadius = 1f;
    [Tooltip("花の中の相手に、0.5秒ごとに与えるダメージ（弾のダメージに掛ける）")]
    public float bloomDamageRate = 0.2f;
    public bool HasBloom => bloomFrames != null && bloomFrames.Length > 0;

    // ★ 2026-10-30 3章（ドワーフの鉱山）の武器の仕組み。0 / 空なら使わない
    [Header("=== 2026-10-30 3章：守りを砕く（つるはし）===")]
    [Tooltip("当てるたびに、敵の防御をこの値だけ下げて重ねる（4秒。当て続けると延びる）。防御が0になると「砕けた」になり、受けるダメージが増える。武器のレベルで1割ずつ増える")]
    public float armorShred;
    [Tooltip("砕けた敵が受けるダメージの倍率")]
    public float shatterBonus = 1.3f;

    [Header("=== 2026-10-30 3章：重い一撃（戦鎚・大地砕き）===")]
    [Tooltip("当てた敵を気絶させる秒数（ボスは半分）")]
    public float stunOnHit;
    [Tooltip("満タンの溜めで離した一撃が当たった時、地面を叩いて周りに衝撃波（この半径）")]
    public float releaseShockwave;
    [Tooltip("叩いた所に地割れが残る秒数。上にいる敵に当たり続ける（大地砕き）")]
    public float fissureSeconds;
    [Tooltip("地割れの半径")]
    public float fissureRadius = 0.9f;
    [Tooltip("地割れの中の敵に、0.5秒ごとに与えるダメージ（一撃のダメージに掛ける）")]
    public float fissureDamageRate = 0.2f;
    public Sprite fissureSprite;

    [Header("=== 2026-10-30 3章：回転斬り（両刃の大斧・王の両刃）===")]
    [Tooltip("回転斬りで回る周の数（0なら回転斬りにしない）。武器は狙った所の周りを回り、回っている間は近くの敵の弾を弾く")]
    public int spinRounds;
    [Tooltip("回り始める前に、この半径の敵を回る中心へ引き寄せる（王の両刃）")]
    public float spinPull;

    [Header("=== 2026-10-30 3章：盾（鉄の大盾・不壊の盾）===")]
    [Tooltip("防いだ弾1つごとに、次の体当たりのダメージがこの割合だけ上がる（最大5つ。鉄の大盾）")]
    public float blockStackBonus;
    [Tooltip("弾を見つけたら、飛んでいかずにその場でこの秒数だけ回る（3回転。回っている間ずっと弾を消し、敵に当たる。不壊の盾）")]
    public float spinGuardSeconds;

    [Header("=== 2026-10-30 3章：遠距離（発破筒・石弓）===")]
    [Tooltip("投げた筒が落ちてから、この秒数で爆発する（0ならふつうの弾。発破筒）")]
    public float fuseSeconds;
    [Tooltip("爆発の半径。爆風は相手の弾も消す")]
    public float fuseRadius = 1.6f;
    public Sprite fuseSprite;
    [Tooltip("満タンの溜めで撃つと、矢がこの本数だけ横に並んで飛ぶ（石弓）")]
    public int releaseVolley;

    [Header("=== 2026-10-30 3章：戦旗（王家の戦旗）===")]
    [Tooltip("突いた所に旗を立てる秒数（0なら立てない）。旗の近くを回る武器の攻撃が上がる（敵が使うと、近くの仲間の攻撃が上がる）")]
    public float bannerSeconds;
    public float bannerRadius = 2.2f;
    public float bannerPower = 1.25f;
    public Sprite bannerSprite;

    // ★ 2026-11-02 4章（蒸気機関の雪国）の武器の仕組み。0 / false なら使わない（Battle/Weapons/Chapter4/）
    [Header("=== 2026-11-02 4章：引く・貫く（鉤縄銃・杭打ち機）===")]
    [Tooltip("弾が当たった敵を、プレイヤーの方へこの距離だけ引きずる（鉤縄銃。いちばん遠い敵を狙う）。敵が撃つと、当たったプレイヤーの武器が少しの間止まる")]
    public float pullDistance;
    [Tooltip("当てた敵のすぐ後ろ（この距離まで）の敵にも、同じダメージを与える（蒸気杭打ち機）。敵が持つと、プレイヤーの守りの武器ごと貫く")]
    public float pierceBehind;
    [Tooltip("当てた所から蒸気が噴き出し、この半径の敵を押し返す（大杭打ち機）")]
    public float steamBurstRadius;

    [Header("=== 2026-11-02 4章：削り続ける（鎖鋸・歯車弾）===")]
    [Tooltip("当て続けるほど速く強くなる：1回当てるごとに、ダメージがこの割合だけ上がり、次の攻撃が早くなる（最大6重ね。1.2秒当てないと元に戻る。鎖鋸）")]
    public float rampPerHit;
    [Tooltip("当たった敵に歯車が食い込み、この秒数のあいだ0.2秒ごとに削り続ける。その敵が倒れたら、近くの敵へ転がって残りを続ける（歯車弾）")]
    public float grindSeconds;
    [Tooltip("食い込んだ歯車が0.2秒ごとに与えるダメージ（弾のダメージに掛ける）")]
    public float grindDamageRate = 0.25f;

    [Header("=== 2026-11-02 4章：押す・跳ねる（衝角砲・雷撃コイル・大放電）===")]
    [Tooltip("当てた敵を大きく押し返し、押された先（後ろ）の敵にも、弾のダメージ×この割合を与える（衝角砲）")]
    public float ramCollisionRate;
    [Tooltip("雷が近くの敵から敵へ跳ねる回数（雷撃コイル・大放電）。0なら跳ねない")]
    public int lightningJumps;
    [Tooltip("跳ねるたびに、ダメージがこの割合だけ上がる（ふつうの連鎖の刻印は下がる）")]
    public float lightningRamp = 0.25f;
    [Tooltip("跳ねる先を探す距離")]
    public float lightningRange = 2.6f;
    [Tooltip("跳ね終わった後、最初の敵へ戻ってもう一度当たる（大放電）")]
    public bool lightningReturn;

    [Header("=== 2026-11-02 4章：置く（霜の機雷・ゼンマイ兵）===")]
    [Tooltip("落ちた機雷は、相手がこの距離まで近づくとすぐ爆発する（霜の機雷。来なければ fuseSeconds で爆発）。敵が置いた機雷は、プレイヤーの武器が触れると爆発する")]
    public float mineTriggerRadius;
    [Tooltip("投げた機械の兵が、この秒数のあいだ前へ歩いて敵を叩き、敵の足を止める壁になる（ゼンマイ兵）。置いている間、武器は攻撃しない。敵が持つと、兵がプレイヤーへ歩いてくる（守りの武器・近接の武器で壊せる）")]
    public float clockworkSeconds;

    [Header("=== 2026-11-02 4章：守り（蒸気の噴出口・魔導の避雷針）===")]
    [Tooltip("近くに相手の弾がこの数以上あると、扇に蒸気を噴いてまとめて消す（蒸気の噴出口）。1発ずつの弾には反応しない")]
    public int ventMinBullets;
    [Tooltip("近くを飛ぶ魔法の弾を引き寄せて吸い、この数だけ吸うと近くの敵へ雷を落とす（魔導の避雷針）")]
    public int rodAbsorbCount;
    [Tooltip("魔法の弾を引き寄せる半径")]
    public float rodPullRadius = 2.2f;

    [Header("=== 2026-11-02 4章：調合（調合の双剣）===")]
    [Tooltip("赤と青の薬が同じ敵に両方付くと反応して爆発する。その半径（0なら使わない）。1回目の振りが赤、2回目が青")]
    public float alchemyBurstRadius;
    [Tooltip("反応の爆発のダメージ（一撃のダメージに掛ける）")]
    public float alchemyBurstRate = 1.5f;

    // ★ 2026-11-02 5章（学問の大陸）の武器の仕組み（Battle/Weapons/Chapter5/）
    [Header("=== 2026-11-02 5章：燃える・凍える（炎の杖・業火の杖・氷の杖）===")]
    [Tooltip("当てた相手がこの秒数燃える。燃えている敵は回復を受けられない（プレイヤーは回復が半分）")]
    public float burnSeconds;
    [Tooltip("燃えている敵が倒れると、周りの敵に燃え移る（業火の杖）")]
    public bool burnSpread;
    [Tooltip("当てるたびに相手が冷えて遅くなり（×この値ずつ）、4回重なると2秒凍る（ボスは遅くなるだけ）。0なら使わない")]
    public float chillPerHit;

    [Header("=== 2026-11-02 5章：回復・吸い寄せ・結界（錫杖・挑発の大盾・結界の魔導書）===")]
    [Tooltip("当てるたびに、与えたダメージ×この割合だけ持ち主が回復する（敵が持つと周りの仲間も）")]
    public float healOnHit;
    [Tooltip("近くを飛ぶ相手の弾（打ち消せる物）を自分へ引き寄せて受け止める（挑発の大盾・不動の大盾。半径は rodPullRadius）")]
    public bool tauntPull;
    [Tooltip("弾が来る方へ光の板を飛ばして張る枚数（結界の魔導書。0なら使わない）。板1枚で barrierHits 発防ぎ、数秒で消える")]
    public int barrierPanels;
    public int barrierHits = 3;
    public float barrierSeconds = 6f;
    public Sprite barrierSprite;

    [Header("=== 2026-11-02 5章：駆け抜ける・血の代償（疾風の剣・緋の大鎌）===")]
    [Tooltip("狙った敵の向こうまで、この距離の直線上の敵をまとめて斬る（疾風の剣）")]
    public float lineSweep;
    [Tooltip("1回攻撃するたびに、持ち主が最大HPのこの割合を払う（血の武器。プレイヤーも敵も）")]
    public float bloodCost;

    // ★ 2026-11-02 6章（商人の大陸）の武器の仕組み（Battle/Weapons/Chapter6/）
    [Header("=== 2026-11-02 6章：金貨・盾の裏・鎖（金貨袋・隠し短剣・捕縛の鎖）===")]
    [Tooltip("当てるたびにゴールドがこの数だけ手に入る（金貨袋。敵が当てるとプレイヤーのゴールドが減る）")]
    public int goldOnHit;
    [Tooltip("弾が守りの武器に狙われない（盾の裏に回り込む。隠し短剣・影の短剣）。近くを振る近接の武器では叩き落とせる")]
    public bool ignoreGuard;
    [Tooltip("当てた敵と、その近くの敵をこの数までつなぐ（捕縛の鎖＝2・断罪の鎖枷＝3）。片方へのダメージの linkRatio がもう片方にも入る")]
    public int linkCount;
    public float linkRatio = 0.5f;
    public float linkSeconds = 6f;

    // ★ 2026-11-02 7章（流刑の島）の武器の仕組み（Battle/Weapons/Chapter7/）
    [Header("=== 2026-11-02 7章：毒・縫い止め・ためる・血の見返り ===")]
    [Tooltip("当てるたびに毒を1つ重ねる（最大5）。毒は防御を無視し、0.5秒ごとに弾のダメージ×この割合×重ねた数だけ削る（毒の吹き矢）")]
    public float poisonPerHit;
    [Tooltip("当てた敵をこの秒数その場に縫い止める（剛弓。プレイヤーが受けると武器が遅くなる）")]
    public float pinSeconds;
    [Tooltip("撃たずに待った時間で力がたまり、ダメージが最大この倍率まで上がる（投石紐。8秒で最大）。1以下なら使わない")]
    public float idleChargeMax;
    [Tooltip("血の武器で、その一振りで倒すと払ったHPの倍を取り戻す（黒曜の血剣。bloodCost と一緒に使う）")]
    public bool bloodRefund;

    // ★ 2026-11-02 8章（教皇国の岩場）の武器の仕組み（Battle/Weapons/Chapter8/）
    [Header("=== 2026-11-02 8章：体で撃つ・返す拳 ===")]
    [Tooltip("一撃に、持ち主の最大HP×この割合を足す（巨獣骨の大槌。体で撃つ）")]
    public float hpPowerRate;
    [Tooltip("前の一撃から今までに受けたダメージ×この割合を、次の一撃に足して返す（武神の拳）")]
    public float counterRate;

    // ★ 2026-11-02 9章（巨大生物の大陸）の武器の仕組み（Battle/Weapons/Chapter9/）。大きい敵＝当たり判定の半径が 0.45 以上（中ボス・ボス・巨大生物）
    [Header("=== 2026-11-02 9章：巨大特効・部位 ===")]
    [Tooltip("当てた所にひびを入れ、この回数で部位が割れる。割れた敵は10秒、受けるダメージ×1.5（大角の破城槌）")]
    public int crackHits;
    [Tooltip("相手が大きいほど弾が増える：大きい敵にはこの本数（嵐鷲の風切り羽。小さい敵には1本）")]
    public int shotsVsBig;
    [Tooltip("斬るたびに雷がたまり（大きい敵は5倍）、この数で周りの小さい敵全部に落雷（雷鹿の角剣）")]
    public int chargeToStrike;
    [Tooltip("巨大生物の大技（山崩し・竜の大息）を受け止められる守り（古亀の甲羅）")]
    public bool giantGuard;

    // ★ 2026-11-02 10章（魔力の大陸）の武器の仕組み（Battle/Skills/Chapter10/Chapter10Field.cs）。血の武器は払ったHPが仕組みの元
    [Header("=== 2026-11-02 10章：血を魔力に ===")]
    [Tooltip("この戦いで払ったHP×この割合を一撃に足す（血魔の大剣：刃が長くなる＝重くなる。血唱の魔導書：3発目が大きい）")]
    public float paidHpPowerRate;
    [Tooltip("血唱の魔導書：3発目だけ paidHpPowerRate が効く（1・2発目は軽い）")]
    public bool everyThirdShot;
    [Tooltip("日輪の大剣：払ったHPが熱としてたまり、最大HPのこの割合に達すると4秒、周りを焼き続ける（0なら使わない）")]
    public float solarHeatRatio;

    // ★ 2026-11-02 11章（大戦跡地）
    [Header("=== 2026-11-02 11章：魂を吸う（宰相の王笏）===")]
    [Tooltip("当てた時、近くの魂（倒れた英霊が残す光）を吸って、ダメージがその数だけ増える（1つにつき+50%）。魂は消える")]
    public bool soulDrain;

    [Header("=== 2026-11-08 1章の個性（潮見の槍・狩猟弓・草刈り鎌）===")]
    [Tooltip("この本数に1本、大きな弾になる（潮見の槍＝3）。0なら無し")]
    public int bigShotEvery;
    [Tooltip("大きな弾の威力の倍率")]
    public float bigShotPower = 2f;
    [Tooltip("大きな弾の大きさの倍率（絵が別なら1でよい）")]
    public float bigShotScale = 1.25f;
    [Tooltip("大きな弾の絵（無ければ弾の絵をそのまま大きく）")]
    public Sprite bigShotSprite;
    [Tooltip("大きな弾は敵を貫く")]
    public bool bigShotPierce = true;
    [Tooltip("自分から遠い敵ほど威力が上がる（いちばん遠くでこの倍率。狩猟弓＝2。近いほど1倍に近づく。0なら無し）")]
    public float distancePowerMax;
    // ★ 2026-12-27 1 章の武器の見直し（docs/CHAPTER1_WEAPONS.md §3）
    [Tooltip("自分に近い敵ほど威力が上がる（すぐ目の前でこの倍率。手斧＝2。0なら無し）")]
    public float nearPowerMax;
    [Tooltip("打った場所へ、この半径の中の敵をかき集める（鍬。0なら無し）")]
    public float gatherRadius;
    [Tooltip("同じ敵を狙い続けるほど、続けて放つ弾が増える数の上限（獣使いの手引書＝2 → 2・3・4 発。0なら無し）")]
    public int burstGrow;
    [Tooltip("小さい敵（最大HPが smallTargetHpMax 以下）への威力の倍率（草刈り鎌＝2。0なら無し）")]
    public float smallTargetBonus;
    [Tooltip("「小さい敵」とみなす最大HPの上限")]
    public float smallTargetHpMax = 60f;

    [Header("=== 2026-11-08 2章の個性（森の魔導書・森枝の杖・千年樹の大剣・木葉の短剣・森林の投げ槍・白枝の近衛剣・翠玉の指輪）===")]
    [Tooltip("1回の発射で、この数の弾を扇にばらまく（森の魔導書＝5）。0か1なら無し。burstCount とは別")]
    public int spreadCount;
    [Tooltip("扇の弾1発ごとの角度（度）")]
    public float spreadAngle = 12f;
    [Tooltip("当てた敵の当たり判定をこの倍率に大きくする（森枝の杖＝1.5。0なら無し）。絵は placedSprites[0]")]
    public float hitboxGrowScale;
    [Tooltip("当たり判定が大きくなっている時間（秒）")]
    public float hitboxGrowSeconds = 1.5f;
    [Tooltip("一振りが自分の周り全方位（半径＝射程）に当たる（千年樹の大剣）。環の絵は placedSprites（広がるコマ）")]
    public bool allAroundStrike;
    [Tooltip("敵の背後側（画面の上側）から当てた時の威力の倍率（木葉の短剣＝1.5。0なら無し）")]
    public float backstabBonus;
    [Tooltip("弾がいつも敵を貫く（森林の投げ槍。刻印の貫通とは別に、倒せなくても貫く）")]
    public bool alwaysPierce;
    // ★ 2026-12-15 曲射（docs/WEAPON_ENEMY_TYPES_PLAN.md §5）：山なりに敵を越えて、狙った所に落ちる。
    //   飛んでいる間は当たらない。着いた所の小さな範囲（arcRadius）に当たる。ArcFlight
    public bool arcShot;
    public float arcRadius = 0.75f;
    //   ★ 落ちた所で葉が渦を巻いて arcVortexHits 回当たる（森の魔導書。1 回は一撃 × arcVortexRate。0 なら渦なし）
    public int arcVortexHits;
    public float arcVortexRate = 1f;
    [Tooltip("公転の反対側に分身の剣がもう1本現れて同時に振る（白枝の近衛剣・魔導短剣）")]
    public bool mirrorTwin;
    [Tooltip("守りの武器が、他の守りが削って残した弾（HPの減った弾）を先に狙う（翠玉の指輪）")]
    public bool preferDamagedBullets;

    [Header("=== 2026-11-08 3章の個性（両刃投げ斧・深鉄の双刃斧・鉄砕きの大槌・鉱石の杖・鉄球鎖）===")]
    [Tooltip("投げた弾が手元へ戻る（両刃投げ斧・鉄砕きの大槌。刻印のブーメランとは別）")]
    public bool boomerangFlight;
    [Tooltip("戻る時の威力の倍率（両刃投げ斧＝1.5）")]
    public float returnPower = 1f;
    [Tooltip("弾（置いた物）が出ている間、武器本体を隠す（手元が空になる投げ武器）")]
    public bool hideWhileFlying;
    [Tooltip("弾の代わりに、狙った所で回り続ける守りを置く秒数（深鉄の双刃斧＝4。0なら無し）。絵は placedSprites")]
    public float placeGuardSeconds;
    [Tooltip("置いた守りが弾を捕まえる半径")]
    public float placeGuardRadius = 0.9f;
    [Tooltip("置いた守りは、削り切った弾を敵へ返す（反射）")]
    public bool placeGuardReflect;
    [Tooltip("敵に当たらず消える弾が、その場に結晶の柱を残す秒数（鉱石の杖＝3。0なら無し）。絵は placedSprites[0]")]
    public float missPlaceSeconds;
    [Tooltip("柱が触れた敵に与えるダメージ（弾の威力に対する割合。0.5秒ごと）")]
    public float missPlaceDamageRate = 0.5f;
    [Tooltip("持ち手の先に鎖と鉄球を付けた見た目にする（鉄球鎖。partSprites[0]=鉄球、[1]=鎖）")]
    public bool chainBallLook;

    [Header("=== 2026-11-08 4章の個性（投擲式ハンマー・機械式クロスボウ・迎撃砲・宝石銃・浮遊宝珠・共鳴剣・錬金投射器）===")]
    [Tooltip("弾が当たった所で衝撃波が広がる半径（投擲式ハンマー＝1.6。0なら無し）。絵は placedSprites（広がるコマ）")]
    public float impactShockRadius;
    [Tooltip("衝撃波のダメージ（弾の威力に対する割合）。周りの敵を押し返す")]
    public float impactShockRate = 0.5f;
    [Tooltip("続けて放つ弾（burstCount）の最後の1発は必ず会心（機械式クロスボウ）")]
    public bool lastBurstCrit;
    [Tooltip("守りの弾が敵の弾に触れると破裂し、この半径の弾を近い順に防ぐ力が尽きるまで消す（迎撃砲＝1.5。0なら無し）。絵は placedSprites")]
    public float burstGuardRadius;
    [Tooltip("敵の防御力1につき威力がこの割合増える（宝石銃＝0.02）。硬い敵ほど痛い。0なら無し")]
    public float armorPowerRate;
    [Tooltip("本体は撃たず、宝珠（partSprites[0]）が漂って弾を消す（浮遊宝珠）")]
    public bool floatingOrb;
    [Tooltip("宝珠の漂う速さ")]
    public float orbSpeed = 4f;
    [Tooltip("斬った敵に印が残り、どれかを斬るたびに印の付いた他の敵へこの割合のダメージ（共鳴剣＝0.3。0なら無し）。印の絵は placedSprites[0]")]
    public float resonanceRate;
    [Tooltip("印を付けておく敵の数")]
    public int resonanceMarks = 3;
    [Tooltip("1発おきに使う弾の絵（錬金投射器の青い瓶。projectileSprite が赤）")]
    public Sprite altProjectileSprite;

    [Header("=== 2026-11-08 5章の個性（冒険者の長剣・王国騎士の大剣・騎士の長剣・結晶の杖・守護の魔杖・守護結晶・魔法剣）===")]
    [Tooltip("動けない敵（気絶・縫い止め・凍え）への威力の倍率（冒険者の長剣＝2。0なら無し）")]
    public float stoppedTargetBonus;
    [Tooltip("一振りで当てた敵1体につき、次の一振りの威力が増える割合（王国騎士の大剣＝0.1。0なら無し）")]
    public float countPowerPerHit;
    [Tooltip("数で伸びる威力の上限（王国騎士の大剣＝0.5）")]
    public float countPowerMax = 0.5f;
    [Tooltip("他の近接武器が直前（1秒）に当てた敵に当てると威力が増える割合（騎士の長剣＝0.3。0なら無し）")]
    public float comboBonus;
    [Tooltip("他の武器が敵に当てた回数がこの数に達すると、大きな弾を1発放つ（結晶の杖＝10。0なら無し。それまで自分では撃たない）")]
    public int growHits;
    [Tooltip("育った弾の威力の倍率（結晶の杖＝5）。絵は bigShotSprite、育ち切った杖の絵は attackSprite")]
    public float growPower = 5f;
    [Tooltip("弾の代わりに、前へ一直線の光の帯を敷く秒数（守護の魔杖＝5。0なら無し）。帯の絵は placedSprites[0]")]
    public float laneGuardSeconds;
    [Tooltip("帯の長さ")]
    public float laneGuardLength = 4.5f;
    [Tooltip("帯の幅（この距離まで帯の上とみなす）")]
    public float laneGuardWidth = 0.4f;
    [Tooltip("守りの弾が敵の弾に当たると、この数の結晶の片が周りの弾へ散る（守護結晶＝4。0なら無し）。片の絵は splitSprite")]
    public int splitGuardCount;
    [Tooltip("散る片の絵")]
    public Sprite splitSprite;
    [Tooltip("当てた敵の次の攻撃（弾の発射）をこの秒数遅らせる（魔法剣＝2。0なら無し）")]
    public float attackDelaySeconds;

    [Header("=== 2026-11-09 6章の個性（傭兵刀・影双刃・影札・魔導手甲・裁きの鎖）===")]
    [Tooltip("周りに他の敵がいない1体への威力の倍率（傭兵刀＝1.5。0なら無し）")]
    public float loneTargetBonus;
    [Tooltip("「周りに他の敵がいない」とみなす半径")]
    public float loneRadius = 2f;
    [Tooltip("刃を2本放ち、1本は正面から、1本は敵の背後から同時に当てる（影双刃）。背後の刃は守りを無視する。背後に現れる影の絵は placedSprites[0]")]
    public bool pincerShot;
    [Tooltip("当てた敵に札が貼り付き、この秒数後に爆ぜる（影札＝3。0なら無し）。倒れたら近くの敵へ飛び移る。絵は placedSprites（[0][1]貼り付き・[2]爆ぜ）")]
    public float stickySeconds;
    [Tooltip("札が爆ぜる半径")]
    public float stickyBurstRadius = 1.2f;
    [Tooltip("札が爆ぜるダメージ（弾の威力に対する割合）")]
    public float stickyBurstRate = 2f;
    [Tooltip("当てるたびに全武器の公転がこの割合速くなる（魔導手甲＝0.1。2秒当てないと戻る。0なら無し）")]
    public float orbitBoostPerHit;
    [Tooltip("公転の加速の上限（魔導手甲＝0.5）")]
    public float orbitBoostMax = 0.5f;
    [Tooltip("自分と一番近い敵の間に鎖を張り、鎖に触れた弾を削る（裁きの鎖）。本体は振らない。鎖の絵は partSprites[0]")]
    public bool chainWall;
    [Tooltip("鎖が切れてから張り直すまでの秒数")]
    public float chainWallRefill = 3f;

    [Header("=== 2026-11-09 7章の個性（黒曜の山刀・連環投刃・鉄輪刃・返し鉤の投索・瘴気の呪玉・呪棘の腕輪・血砂の数珠）===")]
    [Tooltip("当てた敵に出血を重ねる（守りを無視して削る。3つまで）。1つの出血の毎秒ダメージ＝一撃×この割合（黒曜の山刀＝0.15。0なら無し）")]
    public float bleedPerHit;
    [Tooltip("本体は撃たず、この数の環がプレイヤーの周りを回り続けて弾を削る（連環投刃＝4。0なら無し）。環の絵は partSprites[0]")]
    public int ringGuardCount;
    [Tooltip("環が回る半径")]
    public float ringGuardRadius = 1.1f;
    [Tooltip("回転の守り（spinGuardSeconds）を「全体で防ぐ力（一撃×倍率）を持ち、触れた弾のHP分だけ減る」計算にする（鉄輪刃）。尽きるか時間切れで叩きつけ")]
    public bool spinGuardPooled;
    [Tooltip("守りの弾がこの半径の敵の弾を自分へ引き寄せる（返し鉤の投索＝1.0。0なら無し）")]
    public float hookPullRadius;
    [Tooltip("当たった所に瘴気の雲を残す秒数（瘴気の呪玉＝4。0なら無し）。絵は placedSprites")]
    public float miasmaSeconds;
    [Tooltip("雲の中の敵が1秒ごとに失う最大HPの割合（0.01＝1%）")]
    public float miasmaRate = 0.01f;
    [Tooltip("雲の半径")]
    public float miasmaRadius = 1.2f;
    [Tooltip("斬った敵に呪いの棘。1マス動くごとに一撃×この割合を削る（呪棘の腕輪＝0.3。0なら無し）")]
    public float curseMoveRate;
    [Tooltip("呪いの棘が残る秒数")]
    public float curseSeconds = 3f;
    [Tooltip("守りの弾が消した弾HP1につき払う最大HPの割合（血砂の数珠＝0.0002：弾HP100で2%。0.5〜3%にはさまれる。0なら無し）")]
    public float bloodCostPerBulletHp;

    [Header("=== 2026-11-09 8章の個性（拳闘帯・岩穿ちの投槍・祈石の杖・岩壁の護符・闘気の手甲・血祷の聖槍・血脈の数珠・血誓の腕輪）===")]
    [Tooltip("続けて振る斬撃の最後の1発の威力の倍率（拳闘帯＝2。0なら無し）")]
    public float finisherPower;
    [Tooltip("当てた敵の攻撃力を下げる割合（祈石の杖＝0.3。0なら無し）")]
    public float attackDownRate;
    [Tooltip("攻撃力を下げている秒数")]
    public float attackDownSeconds = 3f;
    [Tooltip("光の板（barrierPanels）を「HP（一撃×守りの倍率）を持ち、当たった弾のHP分だけ削れる」計算にする（岩壁の護符）。絵は placedSprites（無傷・ひび・崩れかけ）")]
    public bool barrierPooled;
    [Tooltip("殴った敵の攻撃力1につき威力がこの割合増える（闘気の手甲＝0.02。0なら無し）")]
    public float enemyAttackPowerRate;
    [Tooltip("自分のHPが満タンの時の威力の倍率（血祷の聖槍＝1.5。半分で1倍、それ以下は lowHpPower へ。0なら無し）")]
    public float fullHpPower;
    [Tooltip("自分のHPが0に近い時の威力の倍率")]
    public float lowHpPower = 0.6f;
    [Tooltip("血の払い（bloodCost）を撃つ時ではなく弾が当たった時に払う（血脈の数珠）")]
    public bool bloodCostOnHit;
    [Tooltip("弾を消すたび、消した弾のHP分のシールド（次に受けるダメージを肩代わり）がたまる。上限＝一撃×この倍率（血誓の腕輪＝5。0なら無し）")]
    public float oathShieldMax;

    // ★ 2026-11-09 9章の作り直し（Battle/Weapons/Chapter9/）
    [Header("=== 2026-11-09 9章の個性（大鷲の羽矢・巨獣の角投げ・大亀の甲片・雷鹿の角杖・嵐羽の爪）===")]
    [Tooltip("刻印に関係なく、弾が敵をしっかり曲がって追いかける（1秒に曲がる角度。大鷲の羽矢＝240。0なら無し）")]
    public float strongHoming;
    [Tooltip("追いかけている間、1秒にこの割合だけ速くなる（最大2倍。大鷲の羽矢＝0.6）")]
    public float homingAccel = 0.6f;
    [Tooltip("当てた敵が大きいほど威力が上がる：当たり判定の半径が0.3を超えた0.1ごとにこの割合（巨獣の角投げ＝0.3。0なら無し）")]
    public float sizePowerRate;
    [Tooltip("殻割れ（crackHits）を大きい敵だけでなくどの敵にも。割れている間は全部の武器のダメージ×1.5。続く秒数は大きい敵ほど長い（大亀の甲片）。印の絵は placedSprites[0]")]
    public bool crackAnySize;
    [Tooltip("弾を撃つ代わりに、弾は上空へ撃ち上がり、敵が一番固まっている所へこの半径の落雷（雷鹿の角杖＝1.4。0なら無し）。弾の絵は projectileSprite、落雷は placedSprites[0]、予告の輪は placedSprites[1]")]
    public float skyBoltRadius;
    [Tooltip("予告の輪を出してから落ちるまでの秒数")]
    public float skyBoltDelay = 0.7f;
    [Tooltip("狙っている敵の残りHPの割合で振る回数が変わる：満タンでこの回数、瀕死で1回（嵐羽の爪＝5。0なら無し）")]
    public int hpRatioHits;

    // ★ 2026-11-09 10章の作り直し（Battle/Weapons/Chapter10/）
    [Header("=== 2026-11-09 10章の個性（星屑の礫・彗星の杖・流星の魔導書・月輪の魔盾・星剣・衛星の魔珠・土星の血環・天王星の双環・海王星の環・血星の護符・太陽の血爪・月蝕の短剣）===")]
    [Tooltip("当たると小さな破片に割れて周りに散る数（星屑の礫＝5。絵は splitSprite。0なら無し）")]
    public int fragmentCount;
    [Tooltip("破片1つの威力（一撃×）")]
    public float fragmentRate = 0.4f;
    [Tooltip("弾の通り道に尾が残る秒数（彗星の杖＝1.2。絵は placedSprites[0]。0なら無し）")]
    public float trailSeconds;
    [Tooltip("尾に触れている敵が0.3秒ごとに受けるダメージ（一撃×）")]
    public float trailRate = 0.15f;
    [Tooltip("弾は狙った敵の頭上に現れて落ちる。守りの弾に触れない（流星の魔導書）")]
    public bool fallFromAbove;
    [Tooltip("守りの倍率が満ち欠けする周期（秒。月輪の魔盾＝8。0なら無し）。倍率は moonMinMultiplier（新月）〜blockMultiplier（満月）。絵は partSprites[0..2]＝待機の新月・半月・満月、[3..5]＝弾の新月・半月・満月")]
    public float moonCycleSeconds;
    [Tooltip("新月の時の守りの倍率")]
    public float moonMinMultiplier = 3f;
    [Tooltip("斬った後、刃の残像がその場に残る秒数。残像に触れた敵にもう一度当たる（星剣＝0.5。0なら無し）")]
    public float afterimageSeconds;
    [Tooltip("珠が2つ、内側と外側の軌道で体の周りを回って弾を削る（衛星の魔珠）。各 一撃×blockMultiplier。絵は partSprites[0]＝外、[1]＝内")]
    public bool twinOrbitGuard;
    [Tooltip("食い込み（grindSeconds）の代わりに、弾が敵の周りをこの半径で回って当たり続ける。倒れると近くの敵へ移る（土星の血環＝0.5。0なら食い込み）")]
    public float grindOrbitRadius;
    [Tooltip("置いた守り（placeGuardSeconds）の中に入った弾を進ませず、0.25秒ごとに一撃分ずつ削り続ける（天王星の双環）")]
    public bool placeGuardTrap;
    [Tooltip("光の帯（laneGuardSeconds）の上の弾を手元の環へ流して0.25秒ごとに一撃分ずつ削る。帯の上の敵は遅くなる（海王星の環）。絵は placedSprites の2コマ。消すたび bloodCost を払う")]
    public bool laneFlow;
    [Tooltip("守りの弾が削り切った敵の弾を、血の弾（altProjectileSprite）に変えて敵へ撃ち返す。敵の守りの弾をすり抜ける。撃ち返すたび bloodCost を払う（血星の護符）")]
    public bool talismanReflect;
    [Tooltip("当てた敵の最大HPのこの割合を追加で削る（月蝕の短剣＝0.03。大きい敵は1/3。0なら無し）")]
    public float percentMaxHpDamage;

    // ★ 2026-11-09 11章の作り直し（Battle/Weapons/Chapter11/）
    [Header("=== 2026-11-09 11章の個性（朽ちた英雄弓・戦魂の軍旗・霊槍・魂火の魔導書・魂縛の鎖・英雄の血槍・英霊の血輪・賢聖の血典・救世の血剣・不滅の血盾）===")]
    [Tooltip("近い敵2体を同時に狙い、1本ずつ放つ。1体しかいなければ2本ともその敵へ（朽ちた英雄弓）")]
    public bool twinTargetShot;
    [Tooltip("2本の各威力（一撃×。朽ちた英雄弓＝0.7）")]
    public float twinTargetRate = 0.7f;
    [Tooltip("弾を横にこの倍率で広げる（戦魂の軍旗＝2。横に並んだ弾をまとめて消す。0なら無し）")]
    public float wideShotScale;
    [Tooltip("持っていると、HPが0になった時に1回だけHP3割で立ち上がる（1ステージに1回。霊槍）")]
    public bool unyielding;
    [Tooltip("そのステージで倒れた敵がこの数増えるごとに威力+1割（魂火の魔導書＝10。0なら無し）")]
    public int killGrowthPer;
    [Tooltip("倒れた敵で伸びる上限（0.5＝+5割）")]
    public float killGrowthMax = 0.5f;
    [Tooltip("斬った2体を鎖で繋ぎ、片方が受けたダメージの一部がもう片方にも入る秒数（魂縛の鎖＝4。0なら無し）。鎖の絵は partSprites[0]")]
    public float soulLinkSeconds;
    [Tooltip("繋いだ相手に入る割合")]
    public float soulLinkRate = 0.5f;
    [Tooltip("攻撃力が一番高い敵を優先して狙う（英雄の血槍）")]
    public bool targetStrongest;
    [Tooltip("一番攻撃力の高い敵への威力の上乗せ（0.5＝+5割）")]
    public float strongestBonus = 0.5f;
    [Tooltip("投げた輪が自分の周りを大きく1周して手元へ戻り、円周上の弾を削り続ける（輪全体で一撃×blockMultiplier。英霊の血輪）。戻るまで次を投げない。輪の絵は projectileSprite")]
    public bool orbitLapGuard;
    [Tooltip("守りの弾が消した弾を撃った敵が、この秒数、次の弾を撃てない（賢聖の血典＝2。0なら無し）。消すたび bloodCost を払う")]
    public float silenceSeconds;
    [Tooltip("当てた敵の残りHPが自分の残りHPより少なければ必ず倒す。大きい敵には残りHPの1割（救世の血剣）")]
    public bool executeByOwnHp;
    [Tooltip("一振りの防ぐ力で足りない分を持ち主のHPで払って必ず消す（足りない弾HP100につき最大HPの1%。不滅の血盾）")]
    public bool payShortfall;

    // ★ 2026-11-09 12章の作り直し（Battle/Weapons/Chapter12/）
    [Header("=== 2026-11-09 12章の個性（天翔の風槍・大地の守護盾・星光の魔杖・月影の魔盾・血盟の聖典・血盟の聖弓・聖樹の木剣）===")]
    [Tooltip("貫いた敵から風に乗って次の敵へ跳び、最大この数の敵を威力を落とさず渡る（天翔の風槍＝3。0なら無し）。跳ぶ時の風の絵は placedSprites[0]")]
    public int windJumps;
    [Tooltip("HPを持つ壁（barrierPooled）が削り切られた時、周りの敵にこの割合（壁のHP×）のダメージ（大地の守護盾＝0.3。0なら無し）。砕ける絵は splitSprite")]
    public float barrierBreakRate;
    [Tooltip("弾の代わりに、射程内の敵全員の上に星の光を一度に降らせる（星光の魔杖）。降る光の絵は placedSprites[0]")]
    public bool starfallAll;
    [Tooltip("盾が触れた魔法の弾を影に沈め、この秒数、盾の防ぐ力（一撃×blockMultiplier）で削り続ける。削り切れなければ元の場所に戻る。一度に3発まで（月影の魔盾＝2。0なら無し）。影の池の絵は placedSprites[0]")]
    public float shadowSinkSeconds;
    [Tooltip("玉を当てた敵に血の印。印のある敵は血の武器全部から受けるダメージが増える秒数（血盟の聖典＝4。0なら無し）。印の絵は placedSprites[0]")]
    public float bloodMarkSeconds;
    [Tooltip("印のある敵への血の武器の上乗せ（0.3＝+3割）")]
    public float bloodMarkRate = 0.3f;
    [Tooltip("自分の残りHPの割合で性格が変わる：満タンに近いほど速く軽く、減るほど遅く重く（総ダメージはほぼ同じ。血盟の聖弓）。重い矢の絵は bigShotSprite")]
    public bool hpRatioTempo;
    [Tooltip("払った弾のHPの分だけ、次の一振りの敵へのダメージが増える（聖樹の木剣）。消すたび bloodCost を払う")]
    public bool blockToPower;

    [Header("=== レベルデータ（Lv1〜5）===")]
    [Tooltip("レベル1〜5のデータ（必ず5つ設定）")]
    public WeaponLevelData[] levelData =
        new WeaponLevelData[5];

    // 指定レベルのデータを取得（0始まり）
    public WeaponLevelData GetLevelData(int level)
    {
        // levelは1〜5なので配列は0〜4
        int index = Mathf.Clamp(level - 1, 0, 4);
        return levelData[index];
    }

    // 等級の色を返す
    public Color GetRarityColor()
{
    switch (rarity)
    {
        case WeaponRarity.C:
            return Color.white;         // コモン：白
        case WeaponRarity.R:
            return Color.green;         // レア：緑
        case WeaponRarity.SR:
            return Color.blue;          // スーパーレア：青
        case WeaponRarity.SSR:
            return new Color(0.5f, 0f, 1f); // SSR：紫
        case WeaponRarity.UR:
            return Color.yellow;        // UR：金
        default:
            return Color.white;
    }
}
}