using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public enum SkillTriggerType
{
    Cooldown,
    HPThreshold
}

public enum SkillTargetType
{
    Self,
    AllAllies,
    SmallArea,
    LargeArea,
    NearestAlly,
    PlayerPosition
}

public enum EnemySkillEffectType
{
    Heal,
    Buff,
    Summon,
    Shield,
    Rage,
    Fireball,
    SpiralLance,      // 螺旋槍
    GigantSword,      // ★ 追加：ギガントソード
    InterceptDrone,   // ★ 追加：迎撃ドローン
    PetSummon         // ★ 追加：ペット召喚
}

[System.Serializable]
public class EnemySkillSlot
{
    [Header("=== 必須設定 ===")]
    public SkillData skillData;

    [Tooltip("★ この敵を倒した時に、このスキル（能力）を奪える確率（0で奪えない）\n" +
             "敵の stealChanceMultiplier とクリティカルの条件で上がる")]
    [Range(0f, 1f)] public float stealChance = 0.1f;

    public EnemySkillEffectType effectType;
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

    [Header("=== 発動の演出 ===")]
    [Tooltip("プレイヤーの同じスキルのPrefab（FireballSkill・HealSkill・PetSummonSkill など）。\n" +
             "設定すると、プレイヤーと同じ発動の演出（魔法陣・光・回復の波紋）を出す")]
    public GameObject visualSkillPrefab;

    [Header("=== スキル種別の追加設定 ===")]
    public float buffDuration = 5f;

    // 召喚（Summon）用
    public GameObject summonPrefab;
    public int summonCount = 2;

    // ファイアボール用
    public GameObject fireballPrefab;
    public float fireballSpeed = 6f;

    // 螺旋槍用
    [Tooltip("螺旋槍のPrefab（SpiralLanceObjectを設定）")]
    public GameObject spiralLancePrefab;
    [Tooltip("螺旋槍の本数（1〜3）")]
    public int spiralLanceCount = 1;

    // ★ ギガントソード用
    [Tooltip("ギガントソードのPrefab（GigantSwordObjectを設定）")]
    public GameObject gigantSwordPrefab;

    // ★ 迎撃ドローン用
    [Tooltip("ドローンのPrefab（DroneObjectを設定）")]
    public GameObject dronePrefab;
    [Tooltip("ドローンを左右に展開する距離\nデフォルト：2.0")]
    public float droneDeployDistance = 2.0f;

    // ★ ペット召喚用
    [Tooltip("ペットのPrefab（WolfPet等を設定）")]
    public GameObject petPrefab;
    [Tooltip("召喚するペットの数\nデフォルト：1")]
    public int petCount = 1;
    [Tooltip("召喚範囲の半径\nデフォルト：2.0")]
    public float petSummonRadius = 2.0f;

    [HideInInspector] public float cooldownTimer = 0f;
    [HideInInspector] public bool hpThresholdTriggered = false;

    public float GetCooldown()
    {
        if (cooldownOverride > 0f) return cooldownOverride;
        if (skillData == null) return 10f;
        SkillLevelData lvData = skillData.GetLevelData(1);
        return lvData != null ? lvData.cooldown : skillData.cooldown;
    }

    public float GetEffectRadius()
    {
        if (skillData == null) return 2f;
        SkillLevelData lvData = skillData.GetLevelData(1);
        return lvData != null ? lvData.rangeMultiplier * 2f : 2f;
    }
}

public class EnemySkillController : MonoBehaviour
{
    [Header("=== スキルスロット ===")]
    public List<EnemySkillSlot> skillSlots =
        new List<EnemySkillSlot>();

    private EnemyController enemyController;
    private Transform player;

    void Start()
    {
        enemyController = GetComponent<EnemyController>();

        GameObject playerObj =
            GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            player = playerObj.transform;

        // 最初に使うまでの時間：firstUseDelay があればその秒数後、無ければ 0〜クールタイムのどこか
        foreach (EnemySkillSlot slot in skillSlots)
            slot.cooldownTimer = slot.firstUseDelay >= 0f
                ? Mathf.Max(0f, slot.GetCooldown() - slot.firstUseDelay)
                : Random.Range(0f, slot.GetCooldown());
    }

    void Update()
    {
        if (enemyController == null) return;
        foreach (EnemySkillSlot slot in skillSlots)
            TryActivateSkill(slot);
    }

    void TryActivateSkill(EnemySkillSlot slot)
    {
        if (slot.skillData == null) return;
        switch (slot.triggerType)
        {
            case SkillTriggerType.Cooldown:
                UpdateCooldownTrigger(slot); break;
            case SkillTriggerType.HPThreshold:
                UpdateHPThresholdTrigger(slot); break;
        }
    }

    void UpdateCooldownTrigger(EnemySkillSlot slot)
    {
        slot.cooldownTimer += Time.deltaTime;
        if (slot.cooldownTimer < slot.GetCooldown()) return;
        slot.cooldownTimer = 0f;
        if (Random.value <= slot.activationRate)
            ActivateSkill(slot);
    }

    void UpdateHPThresholdTrigger(EnemySkillSlot slot)
    {
        if (slot.hpThresholdTriggered) return;
        if (enemyController.HPRatio > slot.hpThreshold) return;
        slot.hpThresholdTriggered = true;
        if (Random.value <= slot.activationRate)
            ActivateSkill(slot);
    }

    void ActivateSkill(EnemySkillSlot slot)
    {
        Debug.Log("👾 敵スキル発動！" + slot.skillData.skillName
            + " (" + slot.effectType + ")");

        Color effectColor = GetSkillColor(slot.effectType);
        EnemySkillEffect.Play(
            this, transform.position,
            slot.skillData.skillName, effectColor);

        switch (slot.effectType)
        {
            case EnemySkillEffectType.Heal:
                ExecuteHeal(slot); break;
            case EnemySkillEffectType.Buff:
                ExecuteBuff(slot); break;
            case EnemySkillEffectType.Summon:
                ExecuteSummon(slot); break;
            case EnemySkillEffectType.Shield:
                StartCoroutine(ExecuteShield(slot)); break;
            case EnemySkillEffectType.Rage:
                StartCoroutine(ExecuteRage(slot)); break;
            case EnemySkillEffectType.Fireball:
                ExecuteFireball(slot); break;
            case EnemySkillEffectType.SpiralLance:
                StartCoroutine(ExecuteSpiralLance(slot)); break;
            case EnemySkillEffectType.GigantSword:     // ★ 追加
                ExecuteGigantSword(slot); break;
            case EnemySkillEffectType.InterceptDrone:  // ★ 追加
                ExecuteInterceptDrone(slot); break;
            case EnemySkillEffectType.PetSummon:       // ★ 追加
                StartCoroutine(ExecutePetSummon(slot)); break;
        }
    }

    float CalculateSkillEffect(EnemySkillSlot slot)
    {
        if (slot.skillData == null) return 0f;
        SkillLevelData lvData = slot.skillData.GetLevelData(1);
        if (lvData == null) return 0f;

        float basePower = enemyController != null
            ? enemyController.BasePower : 0f;
        float damage = lvData.baseDamage +
            (basePower * lvData.attackReferenceRate);

        float maxHP = enemyController != null
            ? enemyController.maxHP : 100f;
        float heal = lvData.baseHeal +
            (maxHP * lvData.hpReferenceRate);

        switch (slot.effectType)
        {
            case EnemySkillEffectType.Heal: return heal;
            default: return damage;
        }
    }

    void ExecuteHeal(EnemySkillSlot slot)
    {
        float healAmount = CalculateSkillEffect(slot);
        List<EnemyController> targets = GetTargets(slot);
        HealSkill look = Visual<HealSkill>(slot);
        foreach (EnemyController target in targets)
        {
            target.HealHP(healAmount);
            // ★ プレイヤーと同じ回復の演出（光の膨らみ・波紋・上昇する光の粒）。敵なので少し小さく
            if (look != null)
                HealEffectHelper.PlayHealBurst(target.transform.position,
                    look.glowSprite, look.ringSprite, look.sparkleSprite,
                    look.healColor, look.glowSize * 0.7f, look.ringSize * 0.7f);
            Debug.Log("💚 " + target.name + " HP回復 +" + healAmount);
        }
    }

    void ExecuteBuff(EnemySkillSlot slot)
    {
        float multiplier = 1.5f;
        if (slot.skillData != null)
        {
            SkillLevelData lvData = slot.skillData.GetLevelData(1);
            if (lvData != null)
                multiplier = 1f + (lvData.attackReferenceRate * 0.5f);
        }
        List<EnemyController> targets = GetTargets(slot);
        foreach (EnemyController target in targets)
            StartCoroutine(target.ApplyBuff(multiplier, slot.buffDuration));
    }

    void ExecuteSummon(EnemySkillSlot slot)
    {
        if (slot.summonPrefab == null) return;
        for (int i = 0; i < slot.summonCount; i++)
        {
            Vector3 spawnPos = transform.position +
                new Vector3(
                    Random.Range(-1.5f, 1.5f),
                    Random.Range(-1.5f, 1.5f), 0f);
            Instantiate(slot.summonPrefab, spawnPos, Quaternion.identity);
        }
        Debug.Log("👾 " + slot.summonCount + "体召喚！");
    }

    IEnumerator ExecuteShield(EnemySkillSlot slot)
    {
        List<EnemyController> targets = GetTargets(slot);
        foreach (EnemyController target in targets)
            target.SetShield(true);
        yield return new WaitForSeconds(slot.buffDuration);
        foreach (EnemyController target in targets)
            target.SetShield(false);
    }

    IEnumerator ExecuteRage(EnemySkillSlot slot)
    {
        float multiplier = 2f;
        if (slot.skillData != null)
        {
            SkillLevelData lvData = slot.skillData.GetLevelData(1);
            if (lvData != null)
                multiplier = 1f + lvData.rangeMultiplier;
        }
        List<EnemyController> targets = GetTargets(slot);
        foreach (EnemyController target in targets)
            target.SetRage(true, multiplier);
        yield return new WaitForSeconds(slot.buffDuration);
        foreach (EnemyController target in targets)
            target.SetRage(false, multiplier);
    }

    // ★ プレイヤーの同じスキルの演出を借りる（無ければ null）
    static T Visual<T>(EnemySkillSlot slot) where T : Component =>
        slot.visualSkillPrefab != null ? slot.visualSkillPrefab.GetComponent<T>() : null;

    void ExecuteFireball(EnemySkillSlot slot)
    {
        if (slot.fireballPrefab == null || player == null) return;

        // ★ プレイヤーと同じ：光を集めて魔法陣を広げてから撃ち、撃つ瞬間に発射口の魔法陣
        FireballSkill look = Visual<FireballSkill>(slot);
        if (look != null)
        {
            StartCoroutine(ChargeFireball(slot, look));
            return;
        }
        LaunchFireball(slot);
    }

    IEnumerator ChargeFireball(EnemySkillSlot slot, FireballSkill look)
    {
        look.PlayGatherLight(transform.position);
        look.PlayChargeCircles(transform.position);
        yield return new WaitForSeconds(look.chargeDuration);
        if (player == null || enemyController == null) yield break;
        Vector2 dir = (player.position - transform.position).normalized;
        look.PlayMuzzleCircleBurst(transform.position, dir);
        LaunchFireball(slot);
    }

    void LaunchFireball(EnemySkillSlot slot)
    {
        if (slot.fireballPrefab == null || player == null) return;

        GameObject fireball = Instantiate(
            slot.fireballPrefab, transform.position, Quaternion.identity);
        Vector2 dir = (player.position - transform.position).normalized;

        FireballProjectile proj =
            fireball.GetComponent<FireballProjectile>();
        if (proj != null)
        {
            float damage = CalculateSkillEffect(slot);
            float radius = slot.GetEffectRadius();
            proj.damage = damage;
            proj.radius = radius;
            proj.speed = slot.fireballSpeed;
            proj.maxDistance = 20f;
            proj.isEnemyProjectile = true;
            proj.Launch(dir);
        }
    }

    IEnumerator ExecuteSpiralLance(EnemySkillSlot slot)
    {
        if (slot.spiralLancePrefab == null)
        {
            Debug.Log("🌀 螺旋槍Prefabが設定されていません！");
            yield break;
        }

        float damage = CalculateSkillEffect(slot);

        for (int i = 0; i < slot.spiralLanceCount; i++)
        {
            float startAngle = (360f / slot.spiralLanceCount) * i;
            float rad = startAngle * Mathf.Deg2Rad;
            float orbitRadius = 2.0f;

            Vector3 spawnOffset = new Vector3(
                Mathf.Cos(rad) * orbitRadius,
                Mathf.Sin(rad) * orbitRadius, 0f);

            GameObject lanceObj = Instantiate(
                slot.spiralLancePrefab,
                transform.position + spawnOffset,
                Quaternion.identity);

            SpiralLanceProjectile lance =
                lanceObj.GetComponent<SpiralLanceProjectile>();
            if (lance != null)
            {
                lance.damage        = damage;
                lance.orbitRadius   = orbitRadius;
                lance.orbitSpeed    = 180f;
                lance.orbitDuration = 4f;
                lance.launchSpeed   = 12f;
                lance.hitInterval   = 0.5f;
                lance.startAngle    = startAngle;
                lance.isEnemyLance  = true;
                lance.SetOrbitTarget(transform);
            }
        }
        yield return null;
    }

    // ★ 追加：ギガントソード
    // 敵自身の位置からプレイヤーに向かって大剣を投げる
    void ExecuteGigantSword(EnemySkillSlot slot)
    {
        if (slot.gigantSwordPrefab == null)
        {
            Debug.Log("⚔️ ギガントソードPrefabが設定されていません！");
            return;
        }

        float damage = CalculateSkillEffect(slot);

        // 敵の位置に剣を生成する
        GameObject swordObj = Instantiate(
            slot.gigantSwordPrefab,
            transform.position,
            Quaternion.identity);

        GigantSwordProjectile sword =
            swordObj.GetComponent<GigantSwordProjectile>();

        if (sword != null)
        {
            sword.damage             = damage;
            sword.speed              = 6f;
            sword.lifetime           = 3f;
            sword.rotateSpeed        = 360f;
            sword.isEnemyGigantSword = true; // ★ 敵版フラグをオンにする
            Debug.Log($"⚔️ 敵のギガントソード発動！ ダメージ:{damage}");
        }
        else
        {
            Debug.Log("⚔️ GigantSwordProjectileスクリプトが" +
                      "Prefabに付いていません！");
        }
    }

    // ★ 追加：迎撃ドローン
    // 敵の左右にドローンを2体展開する
    void ExecuteInterceptDrone(EnemySkillSlot slot)
    {
        if (slot.dronePrefab == null)
        {
            Debug.Log("🤖 ドローンPrefabが設定されていません！");
            return;
        }

        float damage = CalculateSkillEffect(slot);

        // 左のドローンを召喚する
        SpawnEnemyDrone(
            slot.dronePrefab,
            transform.position,
            transform.position + Vector3.left * slot.droneDeployDistance,
            damage);

        // 右のドローンを召喚する
        SpawnEnemyDrone(
            slot.dronePrefab,
            transform.position,
            transform.position + Vector3.right * slot.droneDeployDistance,
            damage);

        Debug.Log("🤖 敵のドローン2体召喚！");
    }

    // ドローンを1体召喚するヘルパーメソッド
    void SpawnEnemyDrone(
        GameObject prefab,
        Vector3 spawnPos,
        Vector3 deployPos,
        float damage)
    {
        GameObject droneObj = Instantiate(
            prefab, spawnPos, Quaternion.identity);

        DroneController drone =
            droneObj.GetComponent<DroneController>();

        if (drone != null)
        {
            drone.attackDamage   = damage;
            drone.attackRange    = 2.5f;
            drone.maxHP          = 100f;
            drone.deploySpeed    = 10f;
            drone.floatSpeed     = 0.5f;
            drone.deployDistance = 2.0f;
            drone.hpDecayRate    = 0.2f;
            drone.attackCooldown = 0.8f;
            drone.isEnemyDrone   = true; // ★ 敵版フラグをオンにする
            drone.SetDeployTarget(deployPos);
        }
        else
        {
            Debug.Log("🤖 DroneControllerスクリプトが" +
                      "Prefabに付いていません！");
        }
    }

    // ★ 追加：ペット召喚
    // 敵の周囲にペット（狼など）を間隔を開けて召喚する
    IEnumerator ExecutePetSummon(EnemySkillSlot slot)
    {
        if (slot.petPrefab == null)
        {
            Debug.Log("🐾 ペットPrefabが設定されていません！");
            yield break;
        }

        float damage = CalculateSkillEffect(slot);

        // ★ プレイヤーと同じ：召喚の準備の魔法陣を広げてから呼ぶ
        PetSummonSkill look = Visual<PetSummonSkill>(slot);
        if (look != null)
        {
            const float prepare = 0.6f;
            look.PlayChargeCircles(transform.position, prepare);
            yield return new WaitForSeconds(prepare);
            if (enemyController == null) yield break;
        }

        for (int i = 0; i < slot.petCount; i++)
        {
            // 敵の周囲のランダムな位置にペットを召喚する
            Vector2 randomOffset =
                Random.insideUnitCircle * slot.petSummonRadius;

            Vector3 spawnPos = new Vector3(
                transform.position.x + randomOffset.x,
                transform.position.y + randomOffset.y,
                0f);

            if (look != null) look.PlayPetSpawnBurst(spawnPos);
            GameObject petObj = Instantiate(
                slot.petPrefab, spawnPos, Quaternion.identity);

            PetBase pet = petObj.GetComponent<PetBase>();
            if (pet != null)
            {
                pet.attackDamage = damage;
                pet.maxHP        = 100f;
                pet.isEnemyPet   = true; // ★ 敵版フラグをオンにする
                Debug.Log($"🐾 敵のペット召喚！（{i + 1}体目）");
            }
            else
            {
                Debug.Log("🐾 PetBaseスクリプトがPrefabに付いていません！");
            }

            // 複数体のとき、0.5秒間隔で召喚する
            if (i < slot.petCount - 1)
                yield return new WaitForSeconds(0.5f);
        }
    }

    List<EnemyController> GetTargets(EnemySkillSlot slot)
    {
        List<EnemyController> result = new List<EnemyController>();
        switch (slot.targetType)
        {
            case SkillTargetType.Self:
                if (enemyController != null)
                    result.Add(enemyController);
                break;
            case SkillTargetType.AllAllies:
                result.AddRange(FindObjectsOfType<EnemyController>());
                break;
            case SkillTargetType.NearestAlly:
                EnemyController nearest = FindNearestAlly();
                if (nearest != null) result.Add(nearest);
                break;
            case SkillTargetType.SmallArea:
                result.AddRange(
                    FindAlliesInRadius(slot.GetEffectRadius()));
                break;
            case SkillTargetType.LargeArea:
                result.AddRange(
                    FindAlliesInRadius(slot.GetEffectRadius() * 3f));
                break;
            case SkillTargetType.PlayerPosition:
                break;
        }
        return result;
    }

    Color GetSkillColor(EnemySkillEffectType type)
    {
        switch (type)
        {
            case EnemySkillEffectType.Heal:
                return new Color(0.2f, 1f, 0.2f);
            case EnemySkillEffectType.Buff:
                return new Color(1f, 0.8f, 0.2f);
            case EnemySkillEffectType.Summon:
                return new Color(0.5f, 0f, 1f);
            case EnemySkillEffectType.Shield:
                return new Color(0.2f, 0.6f, 1f);
            case EnemySkillEffectType.Rage:
                return new Color(1f, 0.2f, 0.2f);
            case EnemySkillEffectType.Fireball:
                return new Color(1f, 0.5f, 0.1f);
            case EnemySkillEffectType.SpiralLance:
                return new Color(0.8f, 0.2f, 1f);
            case EnemySkillEffectType.GigantSword:    // ★ 追加
                return new Color(1f, 0.9f, 0.2f);    // 金色
            case EnemySkillEffectType.InterceptDrone: // ★ 追加
                return new Color(0.2f, 0.8f, 1f);    // 水色
            case EnemySkillEffectType.PetSummon:      // ★ 追加
                return new Color(0.6f, 0.4f, 0.2f);  // 茶色
            default:
                return Color.white;
        }
    }

    EnemyController FindNearestAlly()
    {
        EnemyController[] all = FindObjectsOfType<EnemyController>();
        EnemyController nearest = null;
        float minDist = float.MaxValue;
        foreach (EnemyController ec in all)
        {
            if (ec == enemyController) continue;
            float dist = Vector2.Distance(
                transform.position, ec.transform.position);
            if (dist < minDist)
            {
                minDist = dist;
                nearest = ec;
            }
        }
        return nearest;
    }

    List<EnemyController> FindAlliesInRadius(float radius)
    {
        List<EnemyController> result = new List<EnemyController>();
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position, radius);
        foreach (Collider2D hit in hits)
        {
            EnemyController ec = hit.GetComponent<EnemyController>();
            if (ec != null) result.Add(ec);
        }
        return result;
    }
}