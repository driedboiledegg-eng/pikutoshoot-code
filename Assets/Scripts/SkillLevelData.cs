using UnityEngine;

[System.Serializable]
public class SkillLevelData
{
    [Header("=== 強化費用 ===")]
    [Tooltip("このレベルにするのに必要なゴールド（Lv1は0でOK）")]
    public int upgradeCost = 0;

    [Header("=== MP消費 ===")]
    [Tooltip("このスキルを使う時に消費するMP")]
    public int mpCost = 20;

    [Header("=== クールタイム ===")]
    [Tooltip("再使用までの待ち時間（秒）")]
    public float cooldown = 10f;

    [Header("=== ダメージ設定 ===")]
    [Tooltip("固定の基礎ダメージ（参照率と合算される）\n" +
             "例：50 → プレイヤー攻撃力に関係なく50は必ず入る")]
    public float baseDamage = 0f;

    [Tooltip("プレイヤーの攻撃力への参照率\n" +
             "例：3.0 → プレイヤー攻撃力×300%\n" +
             "0にすると攻撃力を参照しない（固定ダメージのみ）")]
    public float attackReferenceRate = 0f;

    [Header("=== 回復設定（回復スキル用）===")]
    [Tooltip("固定の基礎回復量\n" +
             "例：30 → 最大HPに関係なく30は必ず回復")]
    public float baseHeal = 0f;

    [Tooltip("プレイヤーの最大HPへの参照率\n" +
             "例：0.1 → 最大HPの10%を回復\n" +
             "0にするとHPを参照しない（固定回復のみ）")]
    public float hpReferenceRate = 0f;

    [Header("=== 範囲・持続設定 ===")]
    [Tooltip("攻撃・効果の範囲倍率（Lv1=1.0基準）")]
    public float rangeMultiplier = 1.0f;

    [Tooltip("持続時間の倍率（バリア・レーザー用）")]
    public float durationMultiplier = 1.0f;

    [Header("=== このレベルで新たに解放される特殊効果 ===")]
    [Tooltip("Lv1なら最初から持つ効果\n" +
             "Lv2以降は前のレベルの効果に追加される")]
    public System.Collections.Generic.List<SkillUniqueEffect>
        unlockedEffects =
        new System.Collections.Generic.List<SkillUniqueEffect>();

    [Header("=== レベルアップ説明文 ===")]
    [Tooltip("強化画面に表示する説明")]
    [TextArea(2, 3)]
    public string levelDescription = "";
}