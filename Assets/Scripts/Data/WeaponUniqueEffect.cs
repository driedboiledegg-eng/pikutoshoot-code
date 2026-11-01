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
    Bounce,         // 跳弾
    Reflect,        // 反射
    Boomerang,      // ブーメラン
    MultiLock,      // 複数の敵に同時ロックオン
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