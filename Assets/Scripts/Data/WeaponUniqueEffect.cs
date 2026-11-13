using UnityEngine;

// フェーズ1＋フェーズ2の固有効果一覧
public enum UniqueEffectType
{
    None,           // なし
    TripleShot,     // 3連射
    Penetrate,      // 貫通
    Explosion,      // 爆発
    Lifesteal,      // 吸血
    SlowEnemy,      // 敵の移動速度ダウン
    DefenseDown,    // 敵の防御力ダウン
    BulletSizeUp,   // 弾のサイズアップ
    ExtraSlash,     // 斬撃回数+1（近接専用）

    Chain,          // 連鎖
    Homing,         // 追尾
    Bounce,         // 跳弾（★ 2026-11-12 刻印からは引退。敵の武器のデータには残る）
    Reflect,        // 反射（引退。個性の反射に残す）
    Boomerang,      // ブーメラン（引退）
    MultiLock,      // 複数の敵に同時ロックオン（引退）

    // ━━━ ★ 2026-11-12 刻印の作り直し（docs/ENGRAVING_PLAN.md「刻印の作り直し」）。番号は足すだけ（セーブは番号で持つ）━━━
    // メイン（弾・振りの働き）。連鎖・返礼・構えなど同じ名前は分類（遠攻・近攻・遠防・近防）で中身が分かれる
    FollowShot,     // 追い撃ち：当てた直後、同じ敵へ3割の小さな弾
    SideShot,       // 副弾：左右斜めに3割の弾を1発ずつ
    Retarget,       // 狙い直し（遠攻）／追い消し（遠防）：外したら1回だけ向き直る
    ShieldBreak,    // 盾砕き（遠攻）／盾割り（近攻）：守りに対して2倍で削り、抜けた分は半分
    Stock,          // ストック：敵がいない間に弾をためる（上限3）
    QuickDraw,      // 早撃ち：同じ敵を狙い続けるほど次が早い（上限5割）
    Overkill,       // 余力斬り（近攻）／余力払い（近防）：倒して余った分を次へ
    SlashWave,      // 斬撃波：振るたびに3割の斬撃波が前へ
    MissRecover,    // 空振り返し（近攻）／払い直し（近防）：空振りしたらもう一度
    Focus,          // 一点集中：当たる敵を1体に絞り威力1.3倍
    Stance,         // 構え：攻撃しない間、届く距離が広がる（上限1.5倍）
    Devour,         // 喰らい（遠防）：消した弾のHPの3割を守りの弾に足す
    DoubleGuard,    // 二重（遠防）：守りの弾を2発（HP半分ずつ）
    Riposte,        // 返礼（防御）：消すたび重ね（全攻撃武器で共有・上限3）。1発ごとに消費して+2割
    ChainBlock,     // 続け払い（近防）：消した直後、余った力で近くの別の弾へもう一振り

    // 便利（使い勝手）。1本に1つ
    ReverseOrbit,   // 逆回り
    WideOrbit,      // 広い軌道
    FastOrbit,      // 速い公転
    RangeUp,        // 射程アップ（遠）
    StepIn,         // 踏み込み（近）：飛んでいける距離が伸びる
    RapidFire,      // 連射アップ（攻撃）
    Intercept,      // 先回り（防御）：弾を迎えに行く速さ
    AimFar,         // 遠狙い
    AimWeak,        // 弱狙い（HPが低い敵）
    AimBig,         // 大狙い（HPが多い敵）
    AimShooter,     // 弾狙い（撃ってくる敵）
    PreferBigBullet,// 大弾優先（防御）
    PreferNearBullet,// 近弾優先（防御）

    // サブ（数値・条件の補佐）。爆発・弾サイズ・追尾・吸血・鈍足・防御ダウンは上の物をそのまま使う
    CritUp,         // 会心：会心率+
    FirstStrike,    // 初撃：HPが満タンの敵に威力+
    Finisher,       // 止め：HPが低い敵に威力+
    AntiShooter,    // 対弾：弾を撃つ敵に威力+
    ManaOnHit,      // 魔力の吸収：当てるとMP回復
    GoldOnHit,      // 金運：当てるとゴールド
    Desperation,    // 背水：自分のHPが低いほど威力（防ぐ力）+
    CastSpeed,      // 詠唱の加速：スキルのクールタイム短縮
    Sync,           // 同調：同じ属性の武器を他に持っていると威力+
    Bulwark,        // 堅守：守りの倍率+
    HealGuard,      // 癒しの守り：弾を消すと少し回復
    Persist,        // 持続：置く・巡る守りが残る時間+
    BlockStack,     // 連防：続けて消すほど防ぐ力+（重ね上限5）
    Tenacity,       // 粘り：守りの弾がHPを使い切る時、1回だけHP3割で持ちこたえる
    Stasis,         // 静止：弾を消した時、周りの敵の弾が短い間遅く
    Repel,          // 反発：弾を消した時、近くの敵を押し返す
    ManaOnBlock,    // 守りの吸収：弾を消すたびMP回復

    // 血属性の刻印（血の武器だけ）
    Retribution,    // 報復（メイン・血の防御）：消した攻撃弾のHP分のダメージを撃った敵に
    BloodPact,      // 血の盟約（メイン・血の防御）：消した弾のHPの3割を自分のHPに
    BloodFrenzy,    // 血の昂り（メイン・血の攻撃）：倒すたび威力+1割（上限5）。6秒倒せないと消える
    BloodContract,  // 血の契約（メイン・血）：払うHP2倍、威力1.5倍
    BloodThrift,    // 血の節約（サブ・血）：払うHP3割減
    BloodReturn,    // 血の還元（サブ・血）：払ったHPの一部がMPに
    BloodRecover,   // 血の回収（サブ・血の攻撃）：倒した時、その一撃で払ったHPの5割が戻る
    BloodHaste,     // 血の加速（サブ・血）：払った直後、公転と発射が短い間速く
}

// 1つの固有効果データ
[System.Serializable]
public class UniqueEffect
{
    [Tooltip("効果の種類")]
    public UniqueEffectType effectType;

    [Tooltip("効果の強さ（意味は効果によって異なる）\n" +
             "SlowEnemy: 0.5=50%速度低下\n" +
             "DefenseDown: 0.3=30%防御低下\n" +
             "Lifesteal: 0.2=20%吸血\n" +
             "Explosion: 2=爆発半径\n" +
             "BulletSizeUp: 2=2倍サイズ\n" +
             "Chain: 2=2回連鎖\n" +
             "Homing: 5=追尾の強さ\n" +
             "Bounce: 3=3回跳ねる\n" +
             "Reflect: 1=反射ON")]
    public float effectValue = 1f;

    [Tooltip("状態異常の持続時間（秒）")]
    public float duration = 3f;

    // ★ 2026-11-01 共鳴「連鎖する火」など：連鎖した弾にも、ほかの刻印を引き継ぐ（Engravings が戦闘用に作る時だけ使う）
    [System.NonSerialized] public bool carry;
}