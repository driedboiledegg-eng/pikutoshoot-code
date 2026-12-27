using UnityEngine;
using System.Collections.Generic;

public enum SkillTriggerType
{
    Cooldown,
    HPThreshold
}

// 回復・守りなどを誰に使うか（敵が使う時）
public enum SkillTargetType
{
    Self,
    AllAllies,
    SmallArea,
    LargeArea,
    NearestAlly,
    PlayerPosition
}

// ★ 敵のスキル1つ分（2026-10-21：プレイヤーと同じスキルの Prefab を使うようにした）
//   スキルの中身（ダメージ・見た目・動き）は SkillData とその Prefab が決める。
//   ここで決めるのは「敵がいつ・誰に使うか」と「奪える確率」だけ
[System.Serializable]
public class EnemySkillSlot
{
    [Header("=== 必須設定 ===")]
    public SkillData skillData;

    [Tooltip("★ この敵を倒した時に、このスキル（能力）を奪える確率（0で奪えない）\n" +
             "敵の stealChanceMultiplier とクリティカルの条件で上がる")]
    [Range(0f, 1f)] public float stealChance = 0.1f;

    [Tooltip("回復・守り・攻撃速度アップを誰に使うか（Self：自分、SmallArea：近くの仲間 など）。攻撃のスキルには関係ない")]
    public SkillTargetType targetType = SkillTargetType.Self;

    [Header("=== 発動条件 ===")]
    public SkillTriggerType triggerType = SkillTriggerType.Cooldown;

    [Range(0f, 1f)]
    public float activationRate = 0.3f;

    [Tooltip("★ 敵が使う時のクールタイム（秒）。0ならスキルデータの値（プレイヤー用と同じ）")]
    public float cooldownOverride = 0f;

    [Tooltip("★ 出てきてから最初に使うまでの時間（秒）。マイナスなら 0〜クールタイムのどこか（以前の動き）")]
    public float firstUseDelay = -1f;
    public float hpThreshold = 0.5f;

    [Header("=== 敵向けの調整 ===")]
    [Tooltip("★ 敵が使う時のスキルのレベル（1〜5）")]
    [Range(1, 5)] public int level = 1;

    [Tooltip("★ 弾の速さの倍率（プレイヤーより遅くして避けられるようにする。1でプレイヤーと同じ）")]
    public float projectileSpeedScale = 1f;

    [HideInInspector] public float cooldownTimer = 0f;
    [HideInInspector] public bool hpThresholdTriggered = false;
    [System.NonSerialized] public bool readyToCast;   // ★ 確率に当たって、使える時を待っている
    [System.NonSerialized] public float waitTimer;     // 待っている時間
    [System.NonSerialized] public SkillBase skill; // 作ったスキル本体

    public float GetCooldown()
    {
        if (cooldownOverride > 0f) return cooldownOverride;
        if (skillData == null) return 10f;
        SkillLevelData lvData = skillData.GetLevelData(level);
        return lvData != null ? lvData.cooldown : skillData.cooldown;
    }
}

// ★ 敵にスキルを使わせる。スキル本体はプレイヤーと同じ Prefab（SkillData.skillPrefab）を作り、
//   使い手を「この敵」にして、決めたタイミングで CastByAI() を呼ぶ
public class EnemySkillController : MonoBehaviour
{
    [Header("=== スキルスロット ===")]
    public List<EnemySkillSlot> skillSlots =
        new List<EnemySkillSlot>();

    private EnemyController enemyController;
    private readonly List<GameObject> spawned = new List<GameObject>();

    // ★ 2026-11-09 敵がスキルを使った瞬間の知らせ（ボス固有の動き BossMovement が、使った後にさっと下がるのに使う）
    public static event System.Action<EnemyController, SkillData> OnCast;
    void RaiseCast(EnemySkillSlot slot) => OnCast?.Invoke(enemyController, slot != null ? slot.skillData : null);

    void Start()
    {
        enemyController = GetComponent<EnemyController>();
        ISkillCaster me = new EnemySkillCaster(enemyController);

        foreach (EnemySkillSlot slot in skillSlots)
        {
            if (slot == null || slot.skillData == null) continue;
            slot.skill = CreateSkill(slot, me);

            // 最初に使うまでの時間：firstUseDelay があればその秒数後、無ければ 0〜クールタイムのどこか
            slot.cooldownTimer = slot.firstUseDelay >= 0f
                ? Mathf.Max(0f, slot.GetCooldown() - slot.firstUseDelay)
                : Random.Range(0f, slot.GetCooldown());
        }
    }

    SkillBase CreateSkill(EnemySkillSlot slot, ISkillCaster me)
    {
        GameObject prefab = slot.skillData.skillPrefab;
        if (prefab == null)
        {
            Debug.LogWarning($"敵のスキル：{slot.skillData.skillName} の SkillData に skillPrefab がありません" +
                             "（メニュー「Tools/スキル/スキルデータに本体のPrefabを結び付ける」）");
            return null;
        }

        // ★ 敵の子にはしない（爆発・レーザーの見た目が敵と一緒に動かないように）。敵が消えたら一緒に消す
        GameObject obj = Instantiate(prefab, transform.position, Quaternion.identity);
        obj.name = $"{prefab.name}（{name}）";
        spawned.Add(obj);

        SkillBase skill = obj.GetComponent<SkillBase>();
        if (skill == null)
        {
            Debug.LogWarning($"敵のスキル：{prefab.name} に SkillBase が付いていません");
            return null;
        }

        SkillLevelData lv = slot.skillData.GetLevelData(slot.level);
        skill.skillName = slot.skillData.skillName;
        skill.skillData = slot.skillData;
        skill.currentLevel = slot.level;
        skill.cooldown = lv != null ? lv.cooldown : slot.skillData.cooldown;
        skill.mpCost = 0;
        skill.supportTarget = slot.targetType;
        skill.projectileSpeedScale = slot.projectileSpeedScale;
        skill.SetCaster(me, byAI: true);
        return skill;
    }

    // ★ 2026-10-30 敵が倒れた時：放ったスキルの効き目（落石など）は最後まで動かしてから消す。ため中のスキルはその場でやめる
    void OnDestroy()
    {
        bool unloading = !gameObject.scene.isLoaded;
        foreach (GameObject obj in spawned)
        {
            if (obj == null) continue;
            SkillBase skill = obj.GetComponent<SkillBase>();
            if (unloading || skill == null) Destroy(obj);
            else skill.ReleaseFromDeadCaster();
        }
    }

    bool firstRally;
    void Update()
    {
        if (enemyController == null) return;
        if (enemyController.IsCharmed) return;   // ★ 味方になっている間はスキルを使わない
        // ★ 2026-12-27 コードで描く村長：最初の号令は乱数で遅らせない（登場の少し後に必ず掲げる。いつ掲げるかは RallySkill.AIWantsToCast）
        if (!firstRally && StageCinematics.BossDoneAt >= 0f && !StageCinematics.BossBusy)
        {
            firstRally = true;
            if (enemyController.hasEntrance && CodeFigureView.For(enemyController) is CodeFigureView v && v.GuardsByBody)
                foreach (EnemySkillSlot s in skillSlots) if (s != null && s.skill is RallySkill) { s.cooldownTimer = s.GetCooldown(); s.readyToCast = true; s.waitTimer = -20f; }
        }
        if (CodeFigureView.Hurting(enemyController) || CodeFigureView.Grieving(enemyController)) return;   // ★ 2026-12-27 傷み・悲しむ芝居の間
        if (Chapter5Field.IsSilenced(enemyController)) return;   // ★ 2026-11-02 5章 沈黙
        if (enemyController.Burrowed) return;   // ★ 2026-12-21 潜っている間（土竜）は使わない
        if (enemyController.breaker != null && enemyController.breaker.Broken) return;   // ★ 2026-12-18 崩れている間は使わない（クールタイムも進まない）
        foreach (EnemySkillSlot slot in skillSlots)
        {
            if (slot == null || slot.skill == null) continue;
            if (slot.skill.IsPassive) continue;   // ★ 常時のスキルは、スキル自身が効き目を保つ
            switch (slot.triggerType)
            {
                case SkillTriggerType.Cooldown:
                    slot.cooldownTimer += Time.deltaTime;
                    if (slot.cooldownTimer < slot.GetCooldown()) break;
                    // ★ 使う確率は、クールタイムが明けた時に1回だけ引く（2026-10-22 修正：
                    //   以前は条件が合うまで毎フレーム引き直していて、遠吠えなどがほとんど使われなかった）
                    if (!slot.readyToCast)
                    {
                        if (Random.value > slot.activationRate) { slot.cooldownTimer = 0f; break; }
                        slot.readyToCast = true;
                        slot.waitTimer = 0f;
                    }
                    // 条件が合わず使えなかった時（相手が遠い など）は、次のフレームでまた試す。8秒待っても使えなければ、やり直し
                    if (slot.skill.CastByAI())
                    {
                        slot.cooldownTimer = 0f;
                        slot.readyToCast = false;
                        RaiseCast(slot);
                    }
                    else if (!enemyController.IsTender && (slot.waitTimer += Time.deltaTime) > 8f)   // 聖職者は、仲間が傷つくまで待つ
                    {
                        slot.cooldownTimer = 0f;
                        slot.readyToCast = false;
                    }
                    break;

                case SkillTriggerType.HPThreshold:
                    if (slot.hpThresholdTriggered) break;
                    if (enemyController.HPRatio > slot.hpThreshold) break;
                    if (slot.skill is HalfDemonSkill demon && demon.BodyBusy) break;   // ★ 2026-12-27 獣使い：笛・手引書・傷みの途中なら、終わるまで待つ（1 回きりなので、断ると二度と使わない）
                    slot.hpThresholdTriggered = true;
                    if (Random.value <= slot.activationRate && slot.skill.CastByAI())
                        RaiseCast(slot);
                    break;
            }
        }
    }
}
