using UnityEngine;

// 死神コインショップの購入項目1つ分のデータ
// ScriptableObjectとして作成し、Inspectorで項目を追加していく
[CreateAssetMenu(
    fileName = "DeathShopItem",
    menuName = "Game/DeathShopItem")]
public class DeathShopItemData : ScriptableObject
{
    // 効果の種類
    public enum EffectType
    {
        UnlockWeaponSlot,    // ショップ武器スロット解放
        UnlockAccessorySlot, // ショップアクセスロット解放
        UnlockSkillSlot,     // ショップスキルスロット解放
        UnlockReserveSlot,   // 予約枠解放
        IncreaseMaxSkillCost,// 装備スキルコスト上限アップ
        IncreaseGoldMultiplier, // ゴールド獲得倍率アップ
        IncreaseAccessorySlot,  // 装備アクセサリ枠アップ
        IncreaseWeaponEquipSlot, // 装備できる武器の数アップ
        // ★ 2026-10-28：強化できるレベルの上限（武器・スキル・アクセサリそれぞれ。LevelCaps）
        IncreaseWeaponLevelCap,
        IncreaseSkillLevelCap,
        IncreaseAccessoryLevelCap,
        // ★ 2026-10-28：プレイヤーの基礎の値（買った回数 × 効果の量を足す）と、ショップのレベル
        BaseAttackUp,   // 基礎攻撃力アップ
        BaseHpUp,       // 基礎HPアップ
        BaseMpUp,       // 基礎MPアップ
        ShopLevelUp,    // ショップのレベルアップ（レア度の高い物が並びやすくなる）
    }

    [Header("=== 表示情報 ===")]
    [Tooltip("項目の名前（例：武器スロット解放）")]
    public string itemName = "新しい項目";

    [Tooltip("項目の説明文")]
    [TextArea(2, 3)]
    public string description = "説明";

    [Tooltip("アイコン画像（省略可）")]
    public Sprite icon;

    [Header("=== 効果設定 ===")]
    [Tooltip("この項目の効果の種類")]
    public EffectType effectType;

    [Tooltip("効果の量\n" +
             "スロット解放なら1、\n" +
             "ゴールド倍率なら0.1（＝10%）など")]
    public float effectValue = 1f;

    [Header("=== 価格設定 ===")]
    [Tooltip("購入に必要な死神コイン")]
    public int price = 10;

    [Tooltip("2回目以降の価格上昇率\n" +
             "1.0なら価格固定、1.5なら毎回1.5倍になる")]
    public float priceGrowth = 1.5f;

    [Header("=== 購入回数の上限 ===")]
    [Tooltip("この項目を買える最大回数\n" +
             "1なら1回だけ、0以下なら無制限")]
    public int maxPurchaseCount = 1;

    [Header("=== 章で決まる購入回数の上限（2026-10-28）===")]
    [Tooltip("到達した章ごとに、ここまで買える回数。\n" +
             "要素0＝0章、要素1＝1章に着いた時（0章クリア）…。最後の要素より先の章は最後の値。\n" +
             "空なら章の制限なし（maxPurchaseCount だけ）")]
    public int[] maxCountByChapter;
}