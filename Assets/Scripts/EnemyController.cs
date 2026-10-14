using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public enum EnemyMovementType
{
    Straight,      // 直進（プレイヤーに向かい続ける）
    KeepDistance,  // 一定距離まで来たら停止（遠距離型）
    Zigzag,        // ジグザグに揺れながら接近
    Charge         // 一定距離まで近づいたら急加速で突進
}

public class EnemyController : MonoBehaviour
{
    [Header("=== 敵の基本設定 ===")]
    public float maxHP = 30f;
    public float moveSpeed = 1.5f;

    [Tooltip("敵の基礎攻撃力\n" +
             "体当たり・武器・範囲攻撃すべての基準になる")]
    public float basePower = 10f;

    // 外部から現在HPの割合を読めるようにする
    public float HPRatio => maxHP > 0 ? currentHPPublic / maxHP : 0f;
    private float currentHPPublic => GetCurrentHP();

    // 外部から basePower を読めるようにする（武器から参照）
    public float BasePower => basePower;

    [Tooltip("敵の防御力")]
    public float defensePower = 0f;

    [Header("=== 移動パターン ===")]
    [Tooltip("この敵の移動タイプを選択")]
    public EnemyMovementType movementType =
        EnemyMovementType.Straight;

    [Header("--- KeepDistance用設定 ---")]
    [Tooltip("プレイヤーとの停止距離")]
    public float keepDistanceRange = 4f;

    [Header("--- Zigzag用設定 ---")]
    [Tooltip("左右に揺れる幅")]
    public float zigzagAmplitude = 1.5f;
    [Tooltip("左右に揺れる速さ")]
    public float zigzagFrequency = 2f;

    [Header("--- Charge用設定 ---")]
    [Tooltip("この距離まで近づいたら突進開始")]
    public float chargeTriggerRange = 3f;
    [Tooltip("突進時の速度倍率")]
    public float chargeSpeedMultiplier = 4f;
    [Tooltip("突進の持続時間（秒）")]
    public float chargeDuration = 0.5f;
    [Tooltip("突進後のクールタイム（秒）")]
    public float chargeCooldown = 2f;

    [Header("=== ゴールドドロップ ===")]
    public int goldDrop = 10;

    [Header("=== ダメージエフェクト ===")]
    public GameObject damageTextPrefab;

    [Header("=== 撃破演出 ===")]
    [Tooltip("倒された時の見せ方（敵の重要度で選ぶ）\n" +
             "Default：共通設定（EnemyVisualSettings）に従う\n" +
             "Mist：黒い霧＋小さな破片（雑魚向け）\n" +
             "Shatter：体全体がばらばらに割れて飛び散る\n" +
             "Collapse：大きな塊に割れて下へなだれ落ちる（重要な敵向け）")]
    public EnemyDeathStyleOption deathStyle = EnemyDeathStyleOption.Default;

    [Header("=== HPバー ===")]
    public EnemyHPBar hpBar;

    [Header("=== ドロップエフェクト ===")]
    public GameObject goldCoinPrefab;
    public GameObject treasureBoxPrefab;

    [Tooltip("コインの散らばる枚数")]
    public int coinCount = 3;

    [Header("=== アイテムドロップ設定 ===")]
    [Tooltip("ドロップ率（0〜1）例：0.01 = 1%")]
    public float dropRate = 0.01f;

    [Tooltip("ドロップする武器のリスト")]
    public List<WeaponData> dropItems = new List<WeaponData>();

    [Tooltip("ドロップするスキルのリスト")]
    public List<SkillData> dropSkills = new List<SkillData>();

    [Header("=== 図鑑 ===")]
    [Tooltip("図鑑に表示する名前・アイコン・説明・撃破数で解放されるストーリー")]
    public EnemyEncyclopediaInfo encyclopedia = new EnemyEncyclopediaInfo();

    // 図鑑用：この敵が画面に出てきたことを記録済みか
    private bool encounterRecorded = false;

    // 内部変数
    private float currentHP;
    private Transform player;
    private bool isDead = false;

    // 状態異常管理
    private float originalMoveSpeed;
    private float originalDefense;
    private bool isSlowed = false;
    private bool isDefenseDown = false;

    // Zigzag用
    private float zigzagTimer = 0f;
    private Vector2 baseDirection;

    // Charge用
    private bool isCharging = false;
    private bool chargeOnCooldown = false;

    void Start()
    {
        currentHP = maxHP;
        originalMoveSpeed = moveSpeed;
        originalDefense = defensePower;

        GameObject playerObj =
            GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            player = playerObj.transform;

        zigzagTimer = Random.Range(0f, 10f); // 揺れの位相をズラす

        // ★ 魔物化フィルター（シルエット・赤い目）。Prefabに無ければ自動で付ける
        if (GetComponent<EnemyVisualController>() == null)
            gameObject.AddComponent<EnemyVisualController>();
    }

    void Update()
    {
        // ★ 図鑑：画面に出てきたら「遭遇済み」にする
        if (!encounterRecorded) CheckEncounter();

        if (player == null) return;

        switch (movementType)
        {
            case EnemyMovementType.Straight:
                MoveStraight();
                break;
            case EnemyMovementType.KeepDistance:
                MoveKeepDistance();
                break;
            case EnemyMovementType.Zigzag:
                MoveZigzag();
                break;
            case EnemyMovementType.Charge:
                MoveCharge();
                break;
        }
    }

    // === ① 直進（既存の動き） ===
    void MoveStraight()
    {
        float distToPlayer = Vector2.Distance(
            transform.position, player.position);
        if (distToPlayer < 0.3f) return;

        Vector2 direction =
            (player.position - transform.position).normalized;
        transform.position +=
            (Vector3)direction * moveSpeed * Time.deltaTime;
    }

    // === ② 一定距離で停止（遠距離型） ===
    void MoveKeepDistance()
    {
        float distToPlayer = Vector2.Distance(
            transform.position, player.position);

        // 設定距離より遠ければ近づく、近ければ動かない
        if (distToPlayer > keepDistanceRange)
        {
            Vector2 direction = (
                player.position - transform.position
            ).normalized;
            transform.position +=
                (Vector3)direction * moveSpeed * Time.deltaTime;
        }
    }

    // === ③ ジグザグ接近 ===
    void MoveZigzag()
    {
        float distToPlayer = Vector2.Distance(
            transform.position, player.position);
        if (distToPlayer < 0.3f) return;

        Vector2 forward = (
            player.position - transform.position
        ).normalized;

        // 進行方向に対して垂直なベクトルを計算
        Vector2 perpendicular =
            new Vector2(-forward.y, forward.x);

        zigzagTimer += Time.deltaTime * zigzagFrequency;
        float sway = Mathf.Sin(zigzagTimer) * zigzagAmplitude;

        Vector2 finalDir =
            (forward + perpendicular * sway * 0.3f).normalized;

        transform.position +=
            (Vector3)finalDir * moveSpeed * Time.deltaTime;
    }

    // === ④ 突進型 ===
    void MoveCharge()
    {
        float distToPlayer = Vector2.Distance(
            transform.position, player.position);

        if (isCharging) return; // 突進中はコルーチンが移動を担当

        if (!chargeOnCooldown &&
            distToPlayer <= chargeTriggerRange)
        {
            StartCoroutine(ChargeCoroutine());
            return;
        }

        // 通常時はゆっくり接近
        if (distToPlayer > 0.3f)
        {
            Vector2 direction = (
                player.position - transform.position
            ).normalized;
            transform.position +=
                (Vector3)direction
                * (moveSpeed * 0.5f) * Time.deltaTime;
        }
    }

    IEnumerator ChargeCoroutine()
    {
        isCharging = true;
        chargeOnCooldown = true;

        // 突進開始時点の方向に向かって直進する
        Vector2 chargeDir = (
            player.position - transform.position
        ).normalized;

        float timer = 0f;
        while (timer < chargeDuration)
        {
            timer += Time.deltaTime;
            transform.position +=
                (Vector3)chargeDir
                * (moveSpeed * chargeSpeedMultiplier)
                * Time.deltaTime;
            yield return null;
        }

        isCharging = false;

        yield return new WaitForSeconds(chargeCooldown);
        chargeOnCooldown = false;
    }

    // 現在HPを取得する（外部公開用）
    public float GetCurrentHP() => currentHP;

    public void TakeDamage(float damage,
                       float defenseBreakRate = 0f,
                       bool isCritical = false)
    {
        // ★ ヒット音を再生する
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayHitSE();


        if (isDead) return;

        // ★ シールド中はダメージ無効
        if (isShielded)
        {
            Debug.Log($"🛡️ {gameObject.name} シールドでダメージ無効！");
            return;
        }

        float effectiveDefense =
            defensePower * (1f - defenseBreakRate);
        float finalDamage =
            Mathf.Max(1f, damage - effectiveDefense);

        currentHP -= finalDamage;

        ShowDamageText(finalDamage, isCritical);

        Debug.Log($"{gameObject.name} " +
                  $"ダメージ:{finalDamage} " +
                  $"HP:{currentHP}/{maxHP}");

        if (currentHP <= 0f) Die();

        if (hpBar != null)
            hpBar.UpdateHP(currentHP, maxHP);
    }

    void ShowDamageText(float damage, bool isCritical)
    {
        if (damageTextPrefab == null) return;

        Vector3 spawnPos = transform.position +
            new Vector3(Random.Range(-0.3f, 0.3f), 0.5f, 0f);

        GameObject obj = Instantiate(
            damageTextPrefab, spawnPos, Quaternion.identity);

        DamageText dt = obj.GetComponent<DamageText>();
        if (dt != null)
            dt.Setup(damage, isCritical);
    }

    void SpawnDropEffects(bool hasItemDrop)
    {
        if (goldCoinPrefab != null)
        {
            for (int i = 0; i < coinCount; i++)
            {
                Vector3 pos = transform.position +
                    new Vector3(
                        Random.Range(-0.3f, 0.3f),
                        Random.Range(-0.3f, 0.3f), 0f);

                // ★ コインは見た目だけ（ゴールドはDie()で加算済み）
                Instantiate(goldCoinPrefab, pos, Quaternion.identity);
            }
        }

        if (hasItemDrop && treasureBoxPrefab != null)
        {
            Vector3 pos = transform.position +
                new Vector3(
                    Random.Range(-0.3f, 0.3f),
                    Random.Range(-0.3f, 0.3f), 0f);

            GameObject treasure = Instantiate(
                treasureBoxPrefab, pos, Quaternion.identity);

            DropItem dropItem = treasure.GetComponent<DropItem>();
            if (dropItem != null)
                dropItem.SetTreasure();
        }
    }

    // 画面内に入ったら図鑑に「遭遇済み」として記録する
    void CheckEncounter()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 vp = cam.WorldToViewportPoint(transform.position);
        if (vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) return;

        encounterRecorded = true;
        EncyclopediaProgress.MarkEncountered(
            EncyclopediaDatabase.GetEnemyId(gameObject));
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;

        // ★ 図鑑：撃破数を記録する（画面外で倒された場合も遭遇扱いにする）
        string enemyId = EncyclopediaDatabase.GetEnemyId(gameObject);
        EncyclopediaProgress.MarkEncountered(enemyId);
        EncyclopediaProgress.AddKill(enemyId);

        // ★ キルエフェクト：魔物化した敵は「黒い霧になって散る」演出（亡骸へ引き継ぐ）。
        //   見た目の制御が無い敵だけ、従来の閃光エフェクトにする
        EnemyVisualController visual = GetComponent<EnemyVisualController>();
        if (visual == null || !visual.PlayDeathEffect(deathStyle))
            HitEffectManager.PlayKillEffect(transform.position);

        StageScrollManager manager =
            FindObjectOfType<StageScrollManager>();
        if (manager != null)
            manager.OnEnemyDefeated();
        if (GameManager.Instance != null)
            GameManager.Instance.AddGold(goldDrop);

        if (ResultManager.Instance != null)
            ResultManager.Instance.AddGold(goldDrop);

        bool dropped = TryDropItems();
        SpawnDropEffects(dropped);

        if (hpBar != null)
            hpBar.SetVisible(false);

        Destroy(gameObject);
    }

    bool TryDropItems()
    {
        if (ResultManager.Instance == null) return false;

        bool dropped = false;

        // 武器ドロップの抽選
        if (dropItems.Count > 0 && Random.value <= dropRate)
        {
            int index = Random.Range(0, dropItems.Count);
            WeaponData droppedItem = dropItems[index];

            if (droppedItem != null)
            {
                ResultManager.Instance.AddDropItem(droppedItem);
                Debug.Log($"💎 武器ドロップ！{droppedItem.weaponName}");
                dropped = true;
            }
        }

        // ★ スキルドロップの抽選
        if (dropSkills.Count > 0 && Random.value <= dropRate)
        {
            int index = Random.Range(0, dropSkills.Count);
            SkillData droppedSkill = dropSkills[index];

            if (droppedSkill != null)
            {
                ResultManager.Instance.AddDropSkill(droppedSkill);
                Debug.Log($"✨ スキルドロップ！{droppedSkill.skillName}");
                dropped = true;
            }
        }

        return dropped;
    }

    public void ApplySlow(float multiplier, float duration)
    {
        if (isSlowed) return;
        StartCoroutine(SlowCoroutine(multiplier, duration));
    }

    IEnumerator SlowCoroutine(float multiplier, float duration)
    {
        isSlowed = true;
        moveSpeed = originalMoveSpeed * multiplier;
        yield return new WaitForSeconds(duration);
        moveSpeed = originalMoveSpeed;
        isSlowed = false;
    }

    public void ApplyDefenseDown(float reduction, float duration)
    {
        if (isDefenseDown) return;
        StartCoroutine(DefenseDownCoroutine(reduction, duration));
    }

    IEnumerator DefenseDownCoroutine(
        float reduction, float duration)
    {
        isDefenseDown = true;
        defensePower = originalDefense * (1f - reduction);
        yield return new WaitForSeconds(duration);
        defensePower = originalDefense;
        isDefenseDown = false;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // ① プレイヤーへの体当たり（今まで通り）
        if (other.CompareTag("Player"))
        {
            PlayerController playerCtrl =
                other.GetComponent<PlayerController>();
            if (playerCtrl != null)
                playerCtrl.TakeDamage(basePower);
        }

        // ★ ② 味方のドローン・ペットへの体当たり
        // 敵は「AllyUnit」タグのオブジェクトにもダメージを与える
        else if (other.CompareTag("AllyUnit"))
        {
            // ドローンの場合
            DroneController drone =
                other.GetComponent<DroneController>();
            if (drone != null)
            {
                drone.TakeDamage(basePower);
                Debug.Log($"👾 {gameObject.name} → " +
                          $"味方ドローンに体当たり！ " +
                          $"ダメージ:{basePower}");
            }

            // ペット（狼など）の場合
            PetBase pet = other.GetComponent<PetBase>();
            if (pet != null)
            {
                pet.TakeDamage(basePower);
                Debug.Log($"👾 {gameObject.name} → " +
                          $"味方ペットに体当たり！ " +
                          $"ダメージ:{basePower}");
            }
        }
    }

    // HP回復（スキルから呼ばれる）
    public void HealHP(float amount)
    {
        currentHP += amount;
        currentHP = Mathf.Min(currentHP, maxHP);

        if (hpBar != null)
            hpBar.UpdateHP(currentHP, maxHP);

        Debug.Log($"💚 {gameObject.name} HP回復 +{amount} " +
                  $"→ {currentHP}/{maxHP}");
    }

    // バフ（攻撃力・速度アップ）
    public IEnumerator ApplyBuff(
        float multiplier, float duration)
    {
        moveSpeed *= multiplier;
        basePower *= multiplier;

        Debug.Log($"⬆️ {gameObject.name} バフ！" +
                  $"速度×{multiplier} 攻撃力×{multiplier}");

        yield return new WaitForSeconds(duration);

        moveSpeed /= multiplier;
        basePower /= multiplier;

        Debug.Log($"⬆️ {gameObject.name} バフ終了");
    }

    // シールド（ダメージ無効）
    private bool isShielded = false;

    public void SetShield(bool active)
    {
        isShielded = active;
        Debug.Log($"🛡️ {gameObject.name} " +
                  $"シールド:{(active ? "ON" : "OFF")}");
    }

    // レイジ（移動速度・攻撃速度大幅アップ）
    private bool isRaging = false;

    public void SetRage(bool active, float multiplier)
    {
        if (active && !isRaging)
        {
            isRaging = true;
            moveSpeed *= multiplier;
            Debug.Log($"😡 {gameObject.name} レイジ！" +
                      $"速度×{multiplier}");
        }
        else if (!active && isRaging)
        {
            isRaging = false;
            moveSpeed /= multiplier;
            Debug.Log($"😡 {gameObject.name} レイジ終了");
        }
    }

    void OnValidate()
    {
        dropRate = Mathf.Clamp01(dropRate);
    }
}