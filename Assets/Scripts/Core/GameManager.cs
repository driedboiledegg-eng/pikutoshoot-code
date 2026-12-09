using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    // シングルトン（ゲーム全体で1つだけ存在する）
    public static GameManager Instance;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ ステージ選択画面で「解放／クリア演出」を1回だけ再生するための
    //   一時的な予約リスト。
    //
    // ResultManagerがステージクリア・次ステージ解放した瞬間に
    // ステージ名をここへ追加しておき、StageCardUIが該当ステージの
    // カードを表示する時にConsumeで取り出して演出を再生する。
    // セーブはしない（そのセッション中に一度見せれば十分なため）。
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    private List<string> pendingUnlockAnimStageNames = new List<string>();
    private List<string> pendingClearAnimStageNames = new List<string>();

    public void QueueUnlockAnim(string stageName)
    {
        if (!string.IsNullOrEmpty(stageName))
            pendingUnlockAnimStageNames.Add(stageName);
    }

    public void QueueClearAnim(string stageName)
    {
        if (!string.IsNullOrEmpty(stageName))
            pendingClearAnimStageNames.Add(stageName);
    }

    // 該当ステージの演出予約があるかを確認する
    // ★ ステージカードとマップ上のマーカーの両方で同じ演出を再生したいので、
    //   ここでは消費せず確認だけ行う。
    //   実際の消費（ClearPendingAnims）は、両方の生成が終わったあとに
    //   StageSelectManagerがまとめて呼ぶ
    public bool HasPendingUnlockAnim(string stageName)
        => pendingUnlockAnimStageNames.Contains(stageName);

    public bool HasPendingClearAnim(string stageName)
        => pendingClearAnimStageNames.Contains(stageName);

    // 予約されていた演出をすべて消費済みにする
    public void ClearPendingAnims()
    {
        pendingUnlockAnimStageNames.Clear();
        pendingClearAnimStageNames.Clear();
    }

    [Header("=== 所持通貨 ===")]
    public int gold = 0;
    public int skillPoints = 0;
    public int deathCoins = 0;

    [Header("=== アクセサリ効果 ===")]
    public float goldMultiplier = 1f; // ゴールド獲得倍率

    [Header("=== 選択中ステージ ===")]
    public StageData currentStageData; // 選択したステージ

    [Header("=== スキルコスト上限 ===")]
    [Tooltip("亡者の市で上げたスキルコストの上限の分（セーブされる）。上限＝BaseSkillCost＋これ＋章クリアの分")]
    public int skillCostBonus = 0;
    // ★ 2026-12-08 スキルコストの上限の土台 40 → 24（1章で SR 2 つ＋R 2 つが付けられて強すぎた）。章クリアごとは +4 → +5（ChapterClearBonus）
    public const int BaseSkillCost = 24;

    [Header("=== 装備上限 ===")]
    public int maxAccessorySlots = 1; // アクセサリ上限（★ 2026-12-08 3 → 1。亡者の市で増やす。BaseAccessorySlots＋買った分）
    public const int BaseAccessorySlots = 1;

    [Tooltip("装備できる武器の数（死神ショップで増やせる）")]
    public int maxWeaponEquipSlots = 2;

    // ★ 武器の装備枠はシーンをまたいで使うのでここが大元。
    //   WeaponSlotManagerは戦闘シーンにしか無く、
    //   ホームでは参照できないため上限がバラバラになっていた。
    public static int WeaponEquipSlots =>
        Instance != null ? Instance.maxWeaponEquipSlots : 2;

    // ★ 2026-10-31：スキルコストの上限＝土台＋死神ショップで上げた分（skillCostBonus。セーブされる）＋章をクリアするごとの強化
    public static int SkillCostLimit =>
        BaseSkillCost + (Instance != null ? Instance.skillCostBonus : 0) + ChapterClearBonus.SkillCost;

    // 通貨が変化した時に通知するイベント
    public UnityEvent onCurrencyChanged;

    void Awake()
{
    if (Instance == null)
    {
        Instance = this;
        DontDestroyOnLoad(gameObject); // ← これを追加
    }
    else
    {
        Destroy(gameObject);
    }
}

    // ゴールドを追加する
    public void AddGold(int amount)
{
    // ★ ゴールド倍率を適用
    int finalAmount = Mathf.RoundToInt(amount * goldMultiplier);
    gold += finalAmount;
    if (finalAmount > 0) Sound.Play(Sound.Gold, 0.6f, null, 0.08f);   // ★ 2026-10-26
    Debug.Log($"Gold+{finalAmount} (倍率x{goldMultiplier})");
}

    // ゴールドを消費する（足りない場合はfalseを返す）
    public bool SpendGold(int amount)
    {
        if (gold < amount)
        {
            Debug.Log("ゴールドが足りない！");
            return false;
        }
        gold -= amount;
        onCurrencyChanged?.Invoke();
        return true;
    }
}