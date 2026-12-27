using UnityEngine;
using System.Collections.Generic;

public class RangedWeapon : WeaponBase
{
    [Header("=== 遠距離武器設定 ===")]
    public GameObject projectilePrefab;
    public float projectileSpeed = 10f;

    ClockworkSoldier soldier;   // ★ 2026-11-02 ゼンマイ兵：いま置いている兵
    float lastShotTime = -99f;  // ★ 7章 投石紐
    SlingSpin sling;            // ★ 2026-11-12 投石紐の回転（弾は石の所から出す）
    // ★ 2026-11-11 投石紐の溜まり（0〜1。8秒で最大。SlingSpin が回転に使う）
    public float IdleCharge01 => weaponData != null && weaponData.idleChargeMax > 1f ? Mathf.Clamp01((Time.time - lastShotTime) / SlingSpin.ChargeSeconds) : 0f;
    int shotCounter;            // ★ 2026-11-08 潮見の槍：何本目か
    bool guardPlaced;           // ★ 2026-11-08 深鉄の双刃斧：いま置いている
    bool lapFlying;   // ★ 2026-11-09 英霊の血輪：輪が飛んでいる間
    bool lanePlaced;            // ★ 2026-11-08 守護の魔杖：いま帯を敷いている

    protected override void OnFiringEnter()
    {
        GameLog.Verbose($"{gameObject.name} 弓を引く...");
    }

    // ★ 2026-11-12 便利枠「先回り」：守りの弾が速く飛ぶ
    protected override void OnEngravingsApplied(List<UniqueEffect> list)
    {
        float v = EngraveRuntime.Value(list, UniqueEffectType.Intercept, 1f);
        if (v != 1f && weaponType == WeaponType.Defense) projectileSpeed *= v;
    }

    // ★ 2026-11-08 浮遊宝珠：武器を持った時に宝珠を付ける
    public override void ApplyWeaponData(WeaponData data, int level)
    {
        base.ApplyWeaponData(data, level);
        // ★ 2026-12-15 曲射は前の敵を越えて、撃ってくる敵（後衛）を先に狙う（武器の性格。刻印の「狙い」があればそちらが勝つ）
        if (data != null && data.arcShot && data.targetPriority == TargetPriority.Nearest) targetPriority = TargetPriority.RangedFirst;
        if (data != null && holdSource == null && data.idleChargeMax > 1f)
        {
            // ★ 2026-11-11 投石紐：持ち手を軸に回す。2026-11-12 放つ時は構え（Firing）の間に一回転して、石が狙いを向いた所で放つ
            sling = SlingSpin.Attach(GetComponent<SpriteRenderer>(), () => IdleCharge01, null);
            if (sling != null)
            {
                sling.windup = () => FiringProgress01;
                sling.aim = () => currentTarget != null ? (Vector2)(currentTarget.transform.position - transform.position) : (Vector2)(transform.position - player.position);
            }
        }
        if (data != null && holdSource == null) { FloatingOrbGuard.Attach(this, data); CrystalGrowth.Attach(this, data); RingOrbitGuard.Attach(this, data); TwinOrbitGuard.Attach(this, data); MoonPhase.Attach(this, data); }   // ★ 2026-11-09 衛星の魔珠・月輪の魔盾
    }

    // ★ 2026-11-08 狩猟弓：遠い敵ほど強い。2026-12-27 手斧：近い敵ほど重い（狩猟弓の逆）
    //   狙った敵ではなく「当たった敵」の、自分からの距離で決める（WeaponProjectile から。奥を狙った矢が手前の盾に当たれば、近い威力）
    const float FarStart = 1.5f, FarFull = 5.5f, NearFull = 1.3f, NearEnd = 3.6f;
    public static float DistanceMul(WeaponData d, Vector3 enemy)
    {
        if (d == null || PlayerController.Current == null || (d.distancePowerMax <= 1f && d.nearPowerMax <= 1f)) return 1f;
        float far = Vector2.Distance(PlayerController.Current.transform.position, enemy), m = 1f;
        if (d.distancePowerMax > 1f) m *= Mathf.Lerp(1f, d.distancePowerMax, Mathf.InverseLerp(FarStart, FarFull, far));
        if (d.nearPowerMax > 1f) m *= Mathf.Lerp(d.nearPowerMax, 1f, Mathf.InverseLerp(NearFull, NearEnd, far));
        return m;
    }
    GameObject burstTarget; int burstStreak;

    protected override void OnAttack(
    GameObject target,
    float damage,
    float defenseBreakRate,
    bool isCritical = false)
{
    List<UniqueEffect> effects = GetCurrentEffects();

    // ★ 2026-11-02 7章 投石紐：撃たずに待った時間で力がたまる（8秒で最大）
    if (weaponData != null && weaponData.idleChargeMax > 1f && holdSource == null)
    {
        float idle = Mathf.Clamp01((Time.time - lastShotTime) / SlingSpin.ChargeSeconds);   // 2026-11-12 8秒→5秒
        damage *= Mathf.Lerp(1f, weaponData.idleChargeMax, idle);
        if (idle > 0.5f) SkillFx.Burst(transform.position, 0.2f, 1f + idle, new Color(1f, 0.9f, 0.6f, 0.7f), 0.25f);
        lastShotTime = Time.time;
    }


    // ★ 2026-11-09 魂火の魔導書：そのステージで倒れた敵の数で威力が育つ
    if (weaponData != null && weaponData.killGrowthPer > 0 && holdSource == null)
        damage *= 1f + Mathf.Min(weaponData.killGrowthMax, 0.1f * (Chapter11Field.EnemiesDiedThisBattle / weaponData.killGrowthPer));
    // ★ 2026-11-09 血盟の聖弓：自分のHPが多いほど速く軽く、減るほど遅く重く
    if (weaponData != null && weaponData.hpRatioTempo && holdSource == null && PlayerController.Current != null)
    {
        float k = Mathf.Lerp(2.2f, 0.7f, PlayerController.Current.HPRatio);
        damage *= k;
        extraChargingTime = (postFireDuration + chargingDuration) * (k - 1f);
    }

    bool isTripleShot = HasEffect(
        effects, UniqueEffectType.TripleShot);

    // ★追加：複数ロックオンの効果がついているか確認する
    bool isMultiLock = HasEffect(
        effects, UniqueEffectType.MultiLock);

    float bulletScale = GetEffectValue(
        effects, UniqueEffectType.BulletSizeUp, 1f);

    // ★追加：複数ロックオンがついていたら、
    //         こちらの動きを優先する
    if (isMultiLock)
    {
        FireAtMultipleTargets(
            damage, defenseBreakRate, bulletScale, isCritical);
    }
    // ★ 2026-10-30 石弓：満タンの溜めで撃つと、矢が横に並んで飛ぶ
    else if (attackDamageMultiplier > 1f && weaponData != null && weaponData.releaseVolley > 1)
    {
        int n = weaponData.releaseVolley;
        Vector2 aim = target != null ? (Vector2)(target.transform.position - transform.position) : Vector2.up;
        Vector2 side = aim.sqrMagnitude > 0.0001f ? new Vector2(-aim.y, aim.x).normalized : Vector2.right;
        for (int i = 0; i < n; i++)
        {
            float off = (i - (n - 1) * 0.5f) * 0.35f;
            FireProjectile(target, damage, defenseBreakRate, bulletScale, 0f, isCritical, (Vector3)(side * off));
        }
    }
    // ★ 2026-11-08 2章 森の魔導書：小さな弾を扇にばらまく
    else if (weaponData != null && weaponData.spreadCount > 1 && holdSource == null)
    {
        int n = weaponData.spreadCount;
        for (int i = 0; i < n; i++) FireProjectile(target, damage, defenseBreakRate, bulletScale, (i - (n - 1) * 0.5f) * weaponData.spreadAngle, isCritical);
    }
    // ★ 2026-11-02 9章 嵐鷲の風切り羽：相手が大きいほど矢が増える
    else if (weaponData != null && weaponData.shotsVsBig > 1 && target != null && Chapter9Hits.IsBig(target))
    {
        int n = weaponData.shotsVsBig;
        for (int i = 0; i < n; i++) FireProjectile(target, damage, defenseBreakRate, bulletScale, (i - (n - 1) * 0.5f) * 8f, isCritical);
    }
    // ★ 2026-11-09 朽ちた英雄弓：近い敵2体を同時に狙って1本ずつ（1体なら2本ともその敵へ）
    else if (weaponData != null && weaponData.twinTargetShot && target != null && holdSource == null)
    {
        GameObject second = Chapter11Hits.SecondNearest(transform.position, target, attackRange);
        FireProjectile(target, damage * weaponData.twinTargetRate, defenseBreakRate, bulletScale, second != null ? 0f : -6f, isCritical);
        FireProjectile(second != null ? second : target, damage * weaponData.twinTargetRate, defenseBreakRate, bulletScale, second != null ? 0f : 6f, isCritical);
    }
    // ★ 2026-11-09 流星の魔導書：狙った敵の頭上から落ちる
    else if (weaponData != null && weaponData.fallFromAbove && target != null && holdSource == null)
    {
        Vector3 above = target.transform.position + Vector3.up * 4.5f;
        FireProjectile(target, damage, defenseBreakRate, bulletScale, 0f, isCritical, above - transform.position, Vector2.down);
    }
    else if (isTripleShot)
    {
        FireProjectile(target, damage,
            defenseBreakRate, bulletScale, -15f, isCritical);
        FireProjectile(target, damage,
            defenseBreakRate, bulletScale, 0f, isCritical);
        FireProjectile(target, damage,
            defenseBreakRate, bulletScale, 15f, isCritical);
    }
    else
    {
        // ★ 2026-11-12 刻印「二重」（守り）：HP半分の守りの弾を2発、別々の弾へ（2つ目が無ければ同じ弾へ少しずらして）
        float dg = weaponType == WeaponType.Defense && holdSource == null ? EngraveRuntime.Value(effects, UniqueEffectType.DoubleGuard, 0f) : 0f;
        if (dg > 0f)
        {
            GameObject second = FindIncomingBullet(target);
            FireProjectile(target, damage * dg, defenseBreakRate, bulletScale, second != null ? 0f : -8f, isCritical);
            FireProjectile(second != null ? second : target, damage * dg, defenseBreakRate, bulletScale, second != null ? 0f : 8f, isCritical);
        }
        else
            FireProjectile(target, damage,
                defenseBreakRate, bulletScale, 0f, isCritical);
        // ★ 続けて放つ（魔導書の葉の球など。WeaponData.burstCount）
        int burst = weaponData != null ? weaponData.burstCount : 1;
        // ★ 2026-12-27 獣使いの手引書：同じ敵を狙い続けるほど弾が増える（狙いが変わると元の数に戻る）
        if (weaponData != null && weaponData.burstGrow > 0 && target != null && holdSource == null)
        {
            burstStreak = target == burstTarget ? Mathf.Min(burstStreak + 1, weaponData.burstGrow) : 0;
            burstTarget = target; burst += burstStreak;
        }
        if (burst > 1)
            StartCoroutine(FireBurst(target, burst - 1, weaponData.burstInterval,
                damage, defenseBreakRate, bulletScale, isCritical));
    }
    // ★ 2026-11-12 刻印「副弾」（攻撃）：左右斜めに3割の弾を1発ずつ
    float sideShot = weaponType == WeaponType.Attack && holdSource == null ? EngraveRuntime.Value(effects, UniqueEffectType.SideShot, 0f) : 0f;
    if (sideShot > 0f && target != null)
    {
        FireProjectile(target, damage * sideShot, defenseBreakRate, bulletScale * 0.85f, -25f, isCritical);
        FireProjectile(target, damage * sideShot, defenseBreakRate, bulletScale * 0.85f, 25f, isCritical);
    }
    // ★ 2026-11-13 刻印「追い撃ち」（攻撃）：撃った少し後に、5割の威力の弾をもう1発同じ敵へ（当たらなくても出る。2連射の弱い版）
    float follow = weaponType == WeaponType.Attack && holdSource == null ? EngraveRuntime.Value(effects, UniqueEffectType.FollowShot, 0f) : 0f;
    if (follow > 0f && target != null)
        StartCoroutine(FireFollowShot(target, damage * follow, defenseBreakRate, bulletScale, isCritical));
}

    System.Collections.IEnumerator FireFollowShot(GameObject target, float damage, float defenseBreakRate, float bulletScale, bool isCritical)
    {
        yield return new WaitForSeconds(0.15f);
        GameObject t = target != null ? target : currentTarget;   // 狙った敵が倒れていたら、今の狙い
        if (t == null) yield break;
        PlayFireRelease();
        FireProjectile(t, damage, defenseBreakRate, bulletScale, 0f, isCritical);
    }

    System.Collections.IEnumerator FireBurst(GameObject target, int count, float interval,
        float damage, float defenseBreakRate, float bulletScale, bool isCritical)
    {
        for (int i = 0; i < count; i++)
        {
            yield return new WaitForSeconds(interval);
            // 狙った敵が倒れていたら、今の狙い
            GameObject t = target != null ? target : currentTarget;
            if (t == null) yield break;
            PlayFireRelease();
            // ★ 2026-11-08 機械式クロスボウ：最後の1発は必ず会心
            bool crit = isCritical || (weaponData != null && weaponData.lastBurstCrit && i == count - 1);
            FireProjectile(t, damage * (crit && !isCritical ? criticalMultiplier : 1f), defenseBreakRate, bulletScale, 0f, crit);
        }
    }

    // ★追加：近くの敵を複数まとめて狙って、それぞれに1発ずつ撃つ
    // 近くの敵（または敵の弾）を複数まとめて狙って、それぞれに1発ずつ撃つ
    void FireAtMultipleTargets(
        float damage, float defenseBreakRate,
        float bulletScale, bool isCritical)
    {
        int maxTargetCount = GetMultiLockMaxCount();
        float maxDamagePercent = GetMultiLockMaxPercent();

        // 防御タイプなら「敵の弾」を優先して探す
        //         攻撃タイプなら「敵キャラ」を探す
        List<GameObject> nearbyTargets;

        if (weaponType == WeaponType.Defense)
        {
            // まず、敵の弾を探してみる
            nearbyTargets = FindNearbyBullets();

            // ★追加：もし弾が1つも見つからなかったら
            //         代わりに敵キャラを狙う
            if (nearbyTargets.Count == 0)
                nearbyTargets = FindNearbyEnemyObjects();
        }
        else
        {
            nearbyTargets = FindNearbyEnemyObjects();
        }

        // 上限の数までに絞り込む
        List<GameObject> lockedTargets =
            DamageDistributionHelper.LimitTargets(
                nearbyTargets, maxTargetCount);

        if (lockedTargets.Count == 0) return;

        // ダメージを、狙った数で分配する
        float perTargetDamage =
            DamageDistributionHelper.CalculatePerTargetDamage(
                damage, lockedTargets.Count, maxDamagePercent);

        // 狙った的、全員に向けて発射する
        foreach (GameObject t in lockedTargets)
        {
            FireProjectile(
                t, perTargetDamage,
                defenseBreakRate, bulletScale, 0f, isCritical);
        }
    }

    // 射程内にいる「敵キャラ」を、近い順に集める
    List<GameObject> FindNearbyEnemyObjects()
    {
        EnemyController[] all =
            FindObjectsOfType<EnemyController>();

        List<GameObject> result = new List<GameObject>();

        foreach (EnemyController enemy in all)
        {
            float dist = Vector2.Distance(
                transform.position, enemy.transform.position);

            if (dist <= attackRange)
                result.Add(enemy.gameObject);
        }

        result.Sort((a, b) =>
            Vector2.Distance(transform.position, a.transform.position)
            .CompareTo(
                Vector2.Distance(
                    transform.position, b.transform.position)));

        return result;
    }

    // ★追加：射程内にある「近づいてくる敵の弾」を、近い順に集める
    List<GameObject> FindNearbyBullets()
    {
        WeaponProjectile[] allBullets =
            FindObjectsOfType<WeaponProjectile>();

        List<GameObject> result = new List<GameObject>();

        foreach (WeaponProjectile proj in allBullets)
        {
            // 敵が撃った弾ではないなら対象外
            if (!proj.isEnemyProjectile) continue;
            // ★ 2026-10-28：打ち消せない属性の弾は狙わない（魔法の守りは物理の弾を、物理の守りは魔法の弾を素通りする）
            if (WeaponAttributeSystem.GetResult(proj.element, element, WeaponType.Defense) != CollisionResult.Cancel) continue;

            float dist = Vector2.Distance(
                transform.position, proj.transform.position);

            if (dist > attackRange) continue;

            // ちゃんとこちらに近づいてきている弾だけを狙う
            if (!DamageDistributionHelper.IsApproaching(
                transform.position, proj)) continue;

            result.Add(proj.gameObject);
        }

        result.Sort((a, b) =>
            Vector2.Distance(transform.position, a.transform.position)
            .CompareTo(
                Vector2.Distance(
                    transform.position, b.transform.position)));

        return result;
    }

    // 射程内にいる敵を、近い順に並べて集める
    List<EnemyController> FindNearbyEnemies()
    {
        EnemyController[] all =
            FindObjectsOfType<EnemyController>();

        List<EnemyController> result =
            new List<EnemyController>();

        foreach (EnemyController enemy in all)
        {
            float dist = Vector2.Distance(
                transform.position, enemy.transform.position);

            if (dist <= attackRange)
                result.Add(enemy);
        }

        result.Sort((a, b) =>
            Vector2.Distance(
                transform.position, a.transform.position)
            .CompareTo(
                Vector2.Distance(
                    transform.position, b.transform.position)));

        return result;
    }

    // レベルデータから「最大何体まで攻撃できるか」を取り出す
    int GetMultiLockMaxCount()
    {
        if (weaponData == null) return 3;
        WeaponLevelData lvData =
            weaponData.GetLevelData(currentLevel);

        // 0以下（未設定）の場合は、デフォルトで3体にする
        return (lvData != null && lvData.maxTargetCount > 0)
            ? lvData.maxTargetCount : 3;
    }

    // レベルデータから「合計ダメージの割合」を取り出す
    float GetMultiLockMaxPercent()
    {
        if (weaponData == null) return 100f;
        WeaponLevelData lvData =
            weaponData.GetLevelData(currentLevel);
        return lvData != null ? lvData.maxDamagePercent : 100f;
    }

    // 弾を1発発射する
    void FireProjectile(
        GameObject target,
        float damage,
        float defenseBreakRate,
        float scaleMultiplier,
        float angleOffset,
        bool isCritical = false,
        Vector3 spawnOffset = default,
        Vector2? dirOverride = null,
        bool pincerChild = false)
    {
        // ★ 2026-10-30 発破筒：ふつうの弾ではなく、落ちてから爆発する筒を投げる
        //   ★ 2026-11-02 霜の機雷：落ちた機雷は、敵が近づくとすぐ爆発する（mineTriggerRadius）
        if (weaponData != null && weaponData.fuseSeconds > 0f && target != null)
        {
            Sprite tube = weaponData.fuseSprite != null ? weaponData.fuseSprite : GetComponent<SpriteRenderer>()?.sprite;
            Sound.PlayFirst(Sound.Throw, Sound.RangedShot, 0.8f);
            FuseBomb bomb = FuseBomb.Throw(transform.position, target.transform.position, weaponData.projectileSpeed, weaponData.fuseSeconds,
                weaponData.fuseRadius * scaleMultiplier, damage, defenseBreakRate, isCritical, element, tube,
                transform.lossyScale, true, GetCurrentEffects());
            if (bomb != null) bomb.triggerRadius = weaponData.mineTriggerRadius;
            FaceDirection((target.transform.position - transform.position).normalized);
            return;
        }

        // ★ 2026-11-08 浮遊宝珠：本体は撃たない（FloatingOrbGuard の宝珠が弾を消す）。2026-11-09 連環投刃も同じ
        if (weaponData != null && (weaponData.floatingOrb || weaponData.ringGuardCount > 0 || weaponData.twinOrbitGuard)) return;
        if (sling != null && spawnOffset == default(Vector3)) spawnOffset = sling.StonePos - transform.position;   // ★ 2026-11-12 投石紐：石の所から

        // ★ 2026-11-09 星光の魔杖：弾の代わりに、射程内の敵全員の上に星の光を降らせる
        if (weaponData != null && weaponData.starfallAll && holdSource == null)
        {
            Starfall.Cast(transform.position, attackRange * 1.3f, weaponData, damage, element, transform.lossyScale, isCritical);
            return;
        }
        // ★ 2026-11-09 英霊の血輪：弾の代わりに、輪が自分の周りを1周して戻る（戻るまで次を投げない）
        if (weaponData != null && weaponData.orbitLapGuard && holdSource == null)
        {
            if (lapFlying) return;
            lapFlying = true;
            Sound.PlayFirst(Sound.Throw, Sound.RangedShot, 0.8f);
            OrbitLapGuard.Throw(this, weaponData, damage, element, transform.lossyScale, weaponData.hideWhileFlying ? GetComponent<SpriteRenderer>() : null, () => lapFlying = false);
            return;
        }
        // ★ 2026-11-09 雷鹿の角杖：弾は上空へ撃ち上がり、敵が一番固まっている所へ落雷（敵を狙わず群れを狙う）
        if (weaponData != null && weaponData.skyBoltRadius > 0f && target != null && holdSource == null)
        {
            SkyBolt.Cast(transform.position, target.transform.position, weaponData, damage, element, transform.lossyScale, isCritical);
            FaceDirection(Vector2.up);
            return;
        }

        // ★ 2026-11-08 結晶の杖：育ち切った時だけ大結晶弾を放つ
        bool grownShot = false;
        if (weaponData != null && weaponData.growHits > 0 && holdSource == null)
        {
            CrystalGrowth g = GetComponent<CrystalGrowth>();
            if (g == null || !g.Ready) return;
            g.Consume();
            grownShot = true;
            damage *= weaponData.growPower;
            scaleMultiplier *= 1.4f;
        }

        // ★ 2026-11-08 守護の魔杖：弾の代わりに、前へ一直線の光の帯を敷く
        if (weaponData != null && weaponData.laneGuardSeconds > 0f && target != null && holdSource == null)
        {
            if (lanePlaced) return;
            lanePlaced = true;
            Vector3 from = transform.position;
            float persist = EngraveValue(UniqueEffectType.Persist, 1f);   // ★ 2026-11-12 刻印「持続」
            LaneGuard.Place(from, (Vector2)(target.transform.position - from), weaponData, damage, element, transform.lossyScale, () => lanePlaced = false, persist);
            extraChargingTime = weaponData.laneGuardSeconds * persist * 0.6f;
            FaceDirection((target.transform.position - from).normalized);
            return;
        }

        // ★ 2026-11-08 深鉄の双刃斧：弾の代わりに、狙った所で回り続ける守りを置く（置いている間は手元が空）
        if (weaponData != null && weaponData.placeGuardSeconds > 0f && target != null && holdSource == null)
        {
            if (guardPlaced) return;
            Vector3 from = transform.position;
            Vector3 at = Vector3.Lerp(player != null ? player.position : from, target.transform.position, 0.6f);
            guardPlaced = true;
            Sound.PlayFirst(Sound.Throw, Sound.RangedShot, 0.8f);
            float persist = EngraveValue(UniqueEffectType.Persist, 1f);   // ★ 2026-11-12 刻印「持続」
            SpinningGuard.Place(at, weaponData, damage, element, transform.lossyScale,
                weaponData.hideWhileFlying ? GetComponent<SpriteRenderer>() : null, () => guardPlaced = false, persist);
            extraChargingTime = weaponData.placeGuardSeconds * persist * 0.8f;
            FaceDirection((at - from).normalized);
            return;
        }

        // ★ 2026-11-02 結界の魔導書：弾が来る方へ光の板を張る（弾は撃たない）
        if (weaponData != null && weaponData.barrierPanels > 0 && target != null)
        {
            if (!BarrierPanel.CanPlace(this, weaponData.barrierPanels)) return;
            Vector3 from = transform.position;
            Vector3 at = Vector3.Lerp(player != null ? player.position : from, target.transform.position, 0.45f);
            if (weaponData.barrierPooled)   // ★ 2026-11-09 岩壁の護符：HP（一撃×倍率）を持つ壁。大地の守護盾：砕ける時に周りへダメージ
                BarrierPanel.PlacePooled(this, at, (Vector2)(target.transform.position - at), damage * BlockMultiplier, weaponData.barrierSeconds * EngraveValue(UniqueEffectType.Persist, 1f),
                    weaponData.placedSprites, element, false, weaponData.barrierBreakRate, weaponData.splitSprite);
            else
            BarrierPanel.Place(this, at, (Vector2)(target.transform.position - at), weaponData.barrierHits, weaponData.barrierSeconds * EngraveValue(UniqueEffectType.Persist, 1f),
                weaponData.barrierSprite, element, false);
            FaceDirection((at - from).normalized);
            return;
        }

        // ★ 2026-11-02 ゼンマイ兵：狙った敵の手前に機械の兵を置く。兵が動いている間、この武器は攻撃しない
        if (weaponData != null && weaponData.clockworkSeconds > 0f && target != null)
        {
            if (soldier != null && soldier.Alive) return;
            Vector3 to = target.transform.position;
            Vector3 from = transform.position;
            Vector3 at = Vector3.Lerp(from, to, 0.6f);
            Sprite look = GetComponent<SpriteRenderer>()?.sprite;
            Sound.PlayFirst(Sound.Throw, Sound.RangedShot, 0.8f);
            soldier = ClockworkSoldier.Deploy(from, at, weaponData.clockworkSeconds, damage * 0.5f, element, look, transform.lossyScale);
            extraChargingTime = weaponData.clockworkSeconds * 0.8f;
            FaceDirection((to - from).normalized);
            return;
        }

        // Prefabの優先順位：
        // WeaponData > Inspector直接設定
        GameObject prefab = projectilePrefab;
        if (weaponData != null &&
            weaponData.projectilePrefab != null)
            prefab = weaponData.projectilePrefab;

        if (prefab == null)
        {
            DirectHit(target, damage, defenseBreakRate, isCritical);
            return;
        }

        GameObject proj = Instantiate(
            prefab,
            transform.position + spawnOffset,
            Quaternion.identity);

        // ★ 2026-11-08 潮見の槍：N本に1本が大きな弾（威力・大きさ・絵・貫通）
        bool bigShot = false;
        shotCounter++;
        if (weaponData != null && weaponData.bigShotEvery > 0 && holdSource == null)
        {
            bigShot = shotCounter % weaponData.bigShotEvery == 0;
            if (bigShot)
            {
                damage *= weaponData.bigShotPower;
                scaleMultiplier *= weaponData.bigShotScale;
                SkillFx.Burst(transform.position, 0.25f, 1.4f, new Color(0.6f, 0.95f, 0.9f, 0.7f), 0.25f);
            }
        }

        // ★ 2026-11-08 作り直しの絵：弾の絵をプレハブの絵と差し替える（大きさも絵の設定に合わせる）
        Sprite bulletLook = (bigShot || grownShot) && weaponData.bigShotSprite != null ? weaponData.bigShotSprite
            : (weaponData != null ? weaponData.projectileSprite : null);
        if (weaponData != null && weaponData.altProjectileSprite != null && shotCounter % 2 == 0 && !weaponData.talismanReflect) bulletLook = weaponData.altProjectileSprite;   // ★ 錬金投射器：赤と青を交互に（血星の護符の alt は撃ち返しの絵）
        if (weaponData != null && weaponData.hpRatioTempo && weaponData.bigShotSprite != null && PlayerController.Current != null && PlayerController.Current.HPRatio < 0.5f) bulletLook = weaponData.bigShotSprite;   // ★ 血盟の聖弓：重い矢
        if (bulletLook != null)
        {
            SpriteRenderer psr = proj.GetComponentInChildren<SpriteRenderer>();
            if (psr != null) psr.sprite = bulletLook;
            // プレハブにコマ送り（Animator）が付いていると絵を戻してしまうので止める（葉の球など）
            foreach (Animator an in proj.GetComponentsInChildren<Animator>()) an.enabled = false;
            proj.transform.localScale = new Vector3(weaponData.projectileSpriteScale, weaponData.projectileSpriteScale, 1f);
            // ★ 2026-11-13 当たり判定も絵に合わせる（ひな形の矢の 0.3×1 のままだと、石は見た目より長く、大きな玉は細く当たっていた）
            WeaponProjectile.FitColliderToSprite(proj, bulletLook);
            CodeShot.AttachMine(proj, weaponData, bigShot);   // ★ 2026-12-27 コードで描く武器の弾
        }

            // ★ 遠距離攻撃音を再生する
        bool thrown = weaponData != null && (weaponData.rangedMotion == RangedMotion.Throw || weaponData.rangedMotion == RangedMotion.Sling);
        Sound.PlayFirst(thrown ? Sound.Throw : Sound.RangedShot, Sound.RangedShot, 0.8f,
            AudioManager.Instance != null ? AudioManager.Instance.rangedAttackSE : null);

        // ✅ 弾のサイズを変更
        if (scaleMultiplier != 1f)
        {
            proj.transform.localScale *= scaleMultiplier;
        }

        WeaponProjectile wp =
            proj.GetComponent<WeaponProjectile>();

        if (wp != null)
        {
            // 発射方向を計算（角度オフセットを加える）
            Vector2 baseDir = dirOverride ?? (Vector2)(
                target.transform.position - transform.position
            ).normalized;

            // angleOffsetで方向をずらす
            float rad = angleOffset * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(
                baseDir.x * Mathf.Cos(rad) -
                baseDir.y * Mathf.Sin(rad),
                baseDir.x * Mathf.Sin(rad) +
                baseDir.y * Mathf.Cos(rad)
            ).normalized;

            // ★ 武器本体を発射方向（角度オフセット無し）に向ける
            FaceDirection(baseDir);

            // 固有効果を弾に渡す
            List<UniqueEffect> effects = GetCurrentEffects();
            wp.element = element;
            wp.weaponType = weaponType;
            wp.isEnemyProjectile = false;
            wp.uniqueEffects = effects;
            wp.blockMultiplier = BlockMultiplier;
            // ★ 2026-11-09 月輪の魔盾：守りの倍率と弾の絵が満ち欠けに合わせて変わる
            if (weaponData != null && weaponData.moonCycleSeconds > 0f)
            {
                wp.blockMultiplier = MoonPhase.Multiplier(weaponData);
                Sprite ms = MoonPhase.BulletSprite(weaponData);
                SpriteRenderer msr = proj.GetComponentInChildren<SpriteRenderer>();
                if (ms != null && msr != null) msr.sprite = ms;
            }
            if (weaponData != null && weaponData.fallFromAbove && holdSource == null) wp.ignoreBullets = true;   // ★ 流星：守りの弾に触れない
            if (weaponData != null && weaponData.wideShotScale > 1f) proj.transform.localScale = new Vector3(proj.transform.localScale.x * weaponData.wideShotScale, proj.transform.localScale.y, 1f);   // ★ 戦魂の軍旗：横に広い弾
            if (weaponData != null && weaponData.windJumps > 1 && holdSource == null) wp.SetWindJumps(weaponData.windJumps);   // ★ 天翔の風槍
            wp.bloom = weaponData != null && weaponData.HasBloom && holdSource == null ? weaponData : null;   // ★ 2026-10-29 咲く種
            if (holdSource == null) StarTrail.AttachIf(proj, weaponData);   // ★ 2026-12-15 星穿ちの長弓：星屑の尾
            wp.source = holdSource == null ? weaponData : null;   // ★ 2026-11-02 4章の仕組み（分身の幻影の弾には付けない）
            // ★ 2026-10-26：当たった手応え（押し返し・足止め）は、連射の速い武器ほど弱く。溜めて放つ一撃はいつも強く
            float cycle = weaponData != null ? weaponData.firingDuration + weaponData.postFireDuration + weaponData.chargingDuration : 2f;
            wp.hitFeel = attackDamageMultiplier > 1f ? 1f : Mathf.Clamp((cycle - 0.8f) / 2.6f, 0.15f, 1f);
            wp.releaseShot = attackDamageMultiplier > 1f;   // ★ 溜め撃ちの弾（0章の弓兵のとどめに使う）
            if (wp.releaseShot && holdSource == null && currentTarget != null) { EnemyController aimed = currentTarget.GetComponent<EnemyController>(); if (ChargeHit.Active && ChargeHit.Winding(aimed)) wp.passTo = aimed; }   // ★ 2026-12-27
            if (wp.releaseShot && holdSource == null) ReleaseShotLook.Attach(proj);   // ★ 2026-12-26 溜め撃ちの弾：金の光と、長い尾
            wp.forgeHot = forgeShot && holdSource == null; wp.forgeLast = forgeShotLast;   // ★ 2026-11-16 鍛え直し：熱い溜め撃ちの弾
            if (allOutShot) { wp.allOutComet = true; wp.extraPierce = allOutPierce; wp.allOutLast = allOutLast; allOutLast = false; AllOutChargeSkill.Comet(wp); }   // ★ 2026-11-16 総掛かりの号令：金の彗星
            wp.forcePenetrate = (bigShot && weaponData.bigShotPierce) || (weaponData != null && weaponData.alwaysPierce);
            bool arc = weaponData != null && weaponData.arcShot && holdSource == null && !pincerChild;   // ★ 2026-12-15 曲射
            if (arc) wp.forcePenetrate = true;   // 落ちた所の範囲の数だけ当てる（数は ArcFlight が決める）
            if (arc && weaponData.arcVortexHits > 0) { damage *= weaponData.arcVortexRate; wp.hitFeel = 0.1f; }   // 葉の渦：1 回ずつ。押し出さない   // ★ 2026-11-08 潮見の大槍・森林の投げ槍は貫く
            wp.shotIndex = shotCounter;   // ★ 2026-11-08 何発目か（錬金投射器の赤青）
            // ★ 2026-11-09 影双刃：敵の背後からもう1本（守りを無視）
            if (pincerChild) defenseBreakRate = 1f;
            else if (weaponData != null && weaponData.pincerShot && holdSource == null && target != null)
            {
                Vector3 behind = target.transform.position + (Vector3)(baseDir * 1.3f);
                PlacedFrames.Play(behind, weaponData.placedSprites, 0.35f, 0.4f, Color.white);
                FireProjectile(target, damage, defenseBreakRate, scaleMultiplier, 0f, isCritical, behind - transform.position, -baseDir, true);
            }
            // ★ 2026-11-08 3章：手元へ戻る投げ物（帰りが強い）・飛んでいる間は手元が空
            if (weaponData != null && weaponData.boomerangFlight)
            {
                wp.forceBoomerang = true;
                wp.returnPowerMul = weaponData.returnPower;
                wp.launcherTransform = transform;
            }
            if (weaponData != null && weaponData.hideWhileFlying && holdSource == null)
            {
                SpriteRenderer mine = GetComponent<SpriteRenderer>();
                if (mine != null) { mine.enabled = false; wp.hiddenLauncher = mine; }
            }

            // ★追加：ブーメランが戻ってくる先を
            //         「この武器（弓）自身」にする
            wp.launcherTransform = transform;

            // ★追加：ダメージ分配の上限を弾に伝える
            // （武器のレベルデータに設定した数字を使う）
            if (weaponData != null)
            {
                WeaponLevelData lvData =
                    weaponData.GetLevelData(currentLevel);

                if (lvData != null)
                {
                    wp.maxTargetCount = lvData.maxTargetCount;
                    wp.maxDamagePercent = lvData.maxDamagePercent;
                }
            }

            float speed = weaponData != null
                ? weaponData.projectileSpeed
                : projectileSpeed;

            // ★ 火の呪符フラグを弾に伝える
            wp.hasFlameTrail    = enableFlameTrail;
            wp.flameTrailDamage = damage * 0.3f; // 弾ダメージの30%

            wp.Launch(dir, damage, defenseBreakRate, speed, isCritical);
            if (arc)
            {
                Vector3 land = target != null ? target.transform.position : proj.transform.position + (Vector3)(dir * attackRange);
                int cap = wp.maxTargetCount > 0 ? wp.maxTargetCount : 3;
                wp.maxTargetCount = 0;
                System.Action<Vector3> onLand = null;
                if (weaponData.HasBloom)
                {
                    // 咲き種の魔導書（守り）：狙った弾・敵の方へ、自分の少し前に種を落とし、薔薇の障壁を置いておく
                    Vector3 c = player != null ? player.position : transform.position;
                    Vector2 toward = (Vector2)(land - c);
                    land = c + (Vector3)(toward.sqrMagnitude > 0.0001f ? toward.normalized * Mathf.Min(toward.magnitude, BloomAhead) : Vector2.up * BloomAhead);
                    float bloomDamage = damage; WeaponData bd = weaponData; WeaponElement be = element;
                    onLand = p => RoseBloom.Spawn(p, bd, bloomDamage, be, false);
                    cap = 0;
                }
                else if (weaponData.arcVortexHits > 0) land = Crowded(land, weaponData.arcRadius * 1.4f);   // 森の魔導書：敵が固まっている所へ
                ArcFlight.Begin(wp, land, weaponData.arcRadius * Mathf.Max(1f, scaleMultiplier), cap, weaponData.projectileSpinSpeed,
                    onLand, weaponData.arcVortexHits);
            }
            if (weaponData != null && weaponData.rangedMotion == RangedMotion.Throw) ThrownLook.Attach(proj, false);   // ★ 2026-12-08 投げた武器を見やすく
            // ★ 投げた鍬・手斧などは回しながら飛ばす
            if (weaponData != null && weaponData.projectileSpinSpeed != 0f)
                wp.SetSpin(weaponData.projectileSpinSpeed, dir);
        }
    }

    // ★ 2026-12-15 咲き種の魔導書の曲射：自分からどれだけ前に薔薇を咲かせるか
    const float BloomAhead = 1.5f;

    // ★ 2026-12-15 森の魔導書の曲射：射程の中で、敵が一番固まっている所（同じ数なら狙った所に近い方）
    Vector3 Crowded(Vector3 aimed, float r)
    {
        Vector3 best = aimed; int bestN = -1; float bestD = float.MaxValue;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow || e.IsCharmed) continue;
            if (Vector2.Distance(transform.position, e.transform.position) > attackRange) continue;
            int n = 0;
            foreach (EnemyController o in EnemyController.Active)
                if (o != null && !o.IsDeadNow && !o.IsCharmed && Vector2.Distance(o.transform.position, e.transform.position) <= r) n++;
            float d = Vector2.Distance(e.transform.position, aimed);
            if (n > bestN || (n == bestN && d < bestD)) { bestN = n; bestD = d; best = e.transform.position; }
        }
        return best;
    }

    void DirectHit(GameObject target,
               float damage, float defenseBreakRate,
               bool isCritical = false) // ← 追加
{
    EnemyController enemy =
        target.GetComponent<EnemyController>();
    if (enemy != null)
    {
        enemy.releaseShotHit = attackDamageMultiplier > 1f;   // ★ 溜め撃ち
        HitContext.Saved hc = HitContext.Push(HitContext.Kind.Projectile, OwnerPlayer, holdSource == null ? this : null);   // ★ 2026-11-16 3章 §0
        enemy.TakeDamage(damage, defenseBreakRate, isCritical, element); // ★ 属性も渡す（奪取の判定用）
        HitContext.Pop(hc);
        if (enemy != null) enemy.releaseShotHit = false;
        if (enemy != null && forgeShot && holdSource == null) ForgeHeat.Hit(this, enemy, damage, enemy.transform.position, forgeShotLast);   // ★ 2026-11-16 鍛え直し
        if (enemy != null && attackDamageMultiplier > 1f && holdSource == null)   // ★ 2026-12-08 溜め撃ちの重い手応え
            ReleaseImpact.Hit(enemy.transform.position, (Vector2)(enemy.transform.position - transform.position), 1f, isCritical, ElementBaseColor, 1);
    }
}

    // 現在レベルの固有効果リストを取得
    // ★ 2026-11-01 この1本の刻印（WeaponBase.Engravings。無ければ元のデータの固有効果）
    List<UniqueEffect> GetCurrentEffects() => Engravings;

    // 指定した効果を持っているか
    bool HasEffect(List<UniqueEffect> effects,
                   UniqueEffectType type)
    {
        foreach (UniqueEffect e in effects)
        {
            if (e.effectType == type) return true;
        }
        return false;
    }

    // 指定した効果の値を取得
    float GetEffectValue(List<UniqueEffect> effects,
                         UniqueEffectType type,
                         float defaultValue)
    {
        foreach (UniqueEffect e in effects)
        {
            if (e.effectType == type)
                return e.effectValue;
        }
        return defaultValue;
    }
}