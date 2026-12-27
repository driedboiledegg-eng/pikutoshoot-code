using UnityEngine;

// ★ どの敵にどのボス固有の動き（BossMovement）を付けるか（2026-11-09）
//   Prefab を触らずに付けられるよう、敵の名前で決める（EnemyController.Start が呼ぶ）。
//   Prefab に BossMovement が付いていれば、Inspector の値をそのまま使う（ここでは上書きしない）。
//   値を変えたい時はここを直すか、Prefab に BossMovement を付けて Inspector で決める。
public static class BossMoves
{
    public const float BossSize = 1.15f;   // 1 章のボスの大きさ（プレハブの大きさに掛ける）
    public const float BossGrow = 1.2f;    // ★ 2026-12-18 登場の演出があるボス・中ボス全員に掛ける（EnemyController.Start）

    // ★ 2026-11-10 名前でボスの型が付く敵か（EnemyWeaponFit が、型の付く敵の動きを変えないために使う。Start より前でも分かる）
    public static bool HasPattern(EnemyController e)
    {
        if (e == null) return false;
        string n = e.gameObject.name.Replace("(Clone)", "").Trim();
        return n == "村の門番" || n == "村長" || n == "魔族の動物使い" ||
               n == "浅瀬の弓長" || n == "樹の巫女" || n == "守り人" || n == "エルフの王子の分身" ||
               n == "鉱山の親方" || n == "鍛冶の名工" || n == "からくりの番兵" || n == "ドワーフの王";
    }

    // ★ 2026-11-15 2 人組のボス（樹の巫女と守り人）：ばらばらに出さず、同時に横並びで出す（EnemySpawner）
    public static bool SpawnsSideBySide(GameObject prefab)
    {
        if (prefab == null) return false;
        string n = prefab.name.Replace("(Clone)", "").Trim();
        return n == "樹の巫女" || n == "守り人";
    }

    public static void Attach(EnemyController e)
    {
        if (e == null || e.isObjective) return;
        BossMovement existing = e.GetComponent<BossMovement>();
        if (existing != null) { e.bossMove = existing; return; }

        string n = e.gameObject.name.Replace("(Clone)", "").Trim();
        if (n == "村の門番" || n == "村長" || n == "魔族の動物使い") e.transform.localScale *= BossSize;   // 1章のボスは少し大きく
        switch (n)
        {
            case "村の門番":   // 1章 村の大門のボス：槍の間合いを保って横に歩き、時々踏み込んで突く
            {
                BossMovement b = e.gameObject.AddComponent<BossMovement>();
                b.pattern = BossMovement.Pattern.GateGuard;
                b.holdRange = 4.2f; b.holdSlack = 0.6f; b.strafeSpeed = 0.9f;
                b.lungeInterval = 7f; b.lungeWindup = 0.9f; b.lungeSpeedMul = 3.2f; b.lungeReach = 1.35f; b.lungeDamageRate = 1.6f;   // ★ 2026-12-26 構え 0.55 → 0.9（鐘を打つ。§35）
                b.retreatSpeedMul = 1.9f;
                b.phase2Hp = 0.667f; b.phase2IntervalRate = 0.65f; b.phase2FireRate = 0.7f; b.phase2StrafeRate = 1.4f;   // ★ 2026-12-18 0.5 → 2/3
                b.phase2Aura = new Color(1f, 0.45f, 0.2f, 0.45f);   // 構えを変えた後は赤い光をまとう
                b.stage3Hp = 0.333f;   // ★ 2026-12-18 1/3：二段突き
                e.bossMove = b;
                break;
            }
            case "村長":   // 1章 村長の家の前のボス：中距離を保って横に歩き、切り込みと居合をくり返す（近接の木剣）
            {
                BossMovement b = e.gameObject.AddComponent<BossMovement>();
                b.pattern = BossMovement.Pattern.Swordsman;
                b.holdRange = 2.4f; b.holdSlack = 0.4f; b.strafeSpeed = 0.7f; b.strafeFlip = new Vector2(1.5f, 2.8f);   // 2.0〜2.8（周回する武器のすぐ外）
                b.lungeInterval = 3.2f; b.lungeWindup = 0.55f; b.lungeSpeedMul = 3.5f; b.lungeMaxSeconds = 1.2f; b.lungeDamageRate = 1f;   // 3秒ちょっとごとに切り込む（HP半分で約2.2秒）
                b.retreatSpeedMul = 2.4f;
                b.iaiEvery = 2; b.iaiWindup = 1.2f; b.iaiSpeedMul = 5.5f; b.iaiDamageRate = 2f;
                b.phase2Hp = 0.667f; b.phase2IntervalRate = 0.7f; b.phase2StrafeRate = 1.3f; b.phase2FireRate = 1f;   // ★ 2026-12-18 0.5 → 2/3
                b.phase2Aura = new Color(0.6f, 0.8f, 1f, 0.45f);    // 構え直した後は青白い光をまとう
                b.stage3Hp = 0.333f;   // ★ 2026-12-18 1/3：切り込み → すぐ居合（2 回続けて）
                e.bossMove = b;
                break;
            }
            case "魔族の動物使い":   // 1章 獣のねぐらのボス：間合いを保って手引書で撃ち、スキル（笛・羽隠れ）を使った瞬間にさっと後退して取り直す
            {
                BossMovement b = e.gameObject.AddComponent<BossMovement>();
                b.pattern = BossMovement.Pattern.Tamer;
                b.holdRange = 3.4f; b.holdSlack = 0.4f; b.strafeSpeed = 0.6f; b.strafeFlip = new Vector2(2f, 3.5f);   // 手引書の射程 4.5 の内側（3.0〜3.8）
                b.lungeInterval = 0f;   // 踏み込まない
                b.backstepOnSkill = true; b.skillBackstep = 1.2f; b.skillBackstepSpeedMul = 3.5f;   // 控えめに下がる
                // ★ 2026-12-18 2/3：構え直し（笛のクールタイム ×0.75・撃つ間 ×0.8・紫の光）。1/3：半魔の目覚め（40% → 1/3）
                b.phase2Hp = 0.667f; b.phase2FireRate = 0.8f; b.phase2SkillCdRate = 0.75f; b.phase2StrafeRate = 1.2f;
                b.phase2Aura = new Color(0.7f, 0.35f, 1f, 0.4f);
                b.stage3SkillHpAt = 0.333f;
                e.bossMove = b;
                break;
            }
            // ━━━ 2章（2026-11-15。動きは BossMovementElf.cs）━━━
            case "浅瀬の弓長":   // 浅瀬の渡し：遠めを保って横に流れながら撃ち、近づかれる・削られると大きく横へ跳ぶ
            {
                BossMovement b = e.gameObject.AddComponent<BossMovement>();
                b.pattern = BossMovement.Pattern.Skirmisher;
                b.holdRange = 4.6f; b.holdSlack = 0.5f; b.strafeSpeed = 0.8f; b.strafeFlip = new Vector2(1.6f, 3f);
                b.lungeInterval = 0f;
                b.leapNear = 2.6f; b.leapHpStep = 0.06f; b.leapCooldown = 4f; b.leapSide = 3f; b.leapRecover = 0.7f; b.sideMargin = 0.7f;
                b.phase2Hp = 0.667f; b.phase2IntervalRate = 0.6f; b.phase2FireRate = 0.8f; b.phase2StrafeRate = 1.3f;   // ★ 2026-12-19 段階：2/3 で構え直し（前は半分）
                b.phase2Aura = new Color(0.5f, 0.9f, 1f, 0.4f);
                b.stage3Hp = 0.333f;   // 1/3 から二の矢（着地の後に 2 本）
                e.bossMove = b;
                break;
            }
            case "樹の巫女":   // 樹上の里：魔導書の射程の内側まで出て、ゆっくり左右にゆらゆら動きながら撃つ（2026-11-16）
            {
                BossMovement b = e.gameObject.AddComponent<BossMovement>();
                b.pattern = BossMovement.Pattern.Shelter;
                b.partnerName = "守り人"; b.swayWidth = 1.1f; b.swayPeriod = 6f;
                b.holdRange = 4.2f; b.holdSlack = 0.4f; b.strafeSpeed = 0f;
                b.lungeInterval = 0f;
                b.phase2Hp = 0.667f; b.phase2FireRate = 0.8f; b.phase2SwayWidth = 1.5f; b.phase2Aura = new Color(0.75f, 1f, 0.55f, 0.4f);   // ★ 2026-12-19 段階：2/3 で撃つ間 ×0.8・揺れが広く
                b.stage3Hp = 0.333f; b.stage3SkillCdRate = 0.6f;   // 1/3 で楔の結界をすぐもう一度（クールタイム ×0.6）
                e.bossMove = b;
                break;
            }
            case "守り人":   // 樹上の里：巫女の前に立ち、ためて → ぐっと踏み込んで薙ぎ払い → すっと巫女の前へ戻る。巫女が倒れると怒る（2026-11-16）
            {
                BossMovement b = e.gameObject.AddComponent<BossMovement>();
                b.pattern = BossMovement.Pattern.Bulwark;
                b.partnerName = "樹の巫女";
                b.holdRange = 2.0f; b.strafeSpeed = 0f;
                b.lungeInterval = 0f; b.phase2Hp = 0f;
                b.slamInterval = 5f; b.slamWindup = 0.9f; b.slamSpeedMul = 3f; b.slamDamageRate = 1.6f; b.slamStagger = 1.0f;
                b.guardFront = 1.3f; b.slamDashSpeed = 8f; b.slamReturnSpeed = 5.5f;
                b.guardLoose = 1.3f; b.guardRepick = new Vector2(2.2f, 3.8f); b.guardJitter = new Vector2(0.7f, 0.35f);   // 巫女にぴったり付かない
                b.enrageSpeed = 1.35f; b.enrageIntervalRate = 0.6f;
                b.enrageAura = new Color(1f, 0.35f, 0.2f, 0.45f);   // 怒った後は赤い光をまとう
                b.phase2Hp = 0.667f; b.phase2SlamRate = 0.75f; b.phase2Aura = new Color(0.6f, 1f, 0.45f, 0.4f);   // ★ 2026-12-19 段階：2/3 で薙ぎの間隔 ×0.75・踏み込み ×1.2（若葉色の光）
                b.phase2FireRate = 1f;
                b.stage3Hp = 0.333f;   // 1/3 から返し薙ぎ
                e.bossMove = b;
                break;
            }
            case "エルフの王子の分身":   // 世界樹：遠めを保って横に歩き、光になって消えては別の場所に現れて撃つ
            {
                BossMovement b = e.gameObject.AddComponent<BossMovement>();
                b.pattern = BossMovement.Pattern.Phantom;
                b.holdRange = 4.4f; b.holdSlack = 0.5f; b.strafeSpeed = 0.7f;
                b.lungeInterval = 0f;
                b.blinkInterval = 6f; b.blinkWarn = 0.7f; b.blinkGone = 0.5f; b.blinkRadius = 3.6f; b.blinkFastHp = 0.667f; b.blinkFastRate = 0.6f;
                b.phase2Hp = 0.667f; b.phase2FireRate = 1f; b.phase2Aura = new Color(1f, 0.9f, 0.5f, 0.4f);   // ★ 2026-12-19 段階：2/3 で消える間隔 ×0.6（前は 75%）・金の光
                b.stage3Hp = 0.333f;   // 1/3 から二連の閃き
                e.bossMove = b;
                break;
            }
            // ━━━ 3章（2026-12-23。動きは BossMovementElf.cs の Foreman）━━━
            case "鉱山の親方":   // 第一坑道：どっしり詰め寄り、6 秒ごとに地割り（担いで沈む → 叩きつけ → 刺さって抜けない）
            {
                BossMovement b = e.gameObject.AddComponent<BossMovement>();
                b.pattern = BossMovement.Pattern.Foreman;
                b.holdRange = 2.0f; b.holdSlack = 0.4f; b.strafeSpeed = 0f;
                b.lungeInterval = 0f;
                b.slamInterval = 6f; b.slamWindup = 0.75f; b.slamSpeedMul = 2f; b.slamDashSpeed = 3.5f; b.slamDamageRate = 1.5f; b.slamStagger = 1.0f;   // ため 0.75＋棍の担ぎ ≈ 1.0 秒
                b.phase2Hp = 0.667f; b.phase2SlamRate = 0.75f; b.phase2FireRate = 1f;   // 2/3：地割りの間隔 ×0.75・歩き ×1.2（Foreman の中）
                b.phase2Aura = new Color(1f, 0.5f, 0.2f, 0.45f);   // 赤熱した赤橙の光
                b.stage3Hp = 0.333f;   // 1/3 から崩れる天井
                e.bossMove = b;
                break;
            }
            case "ドワーフの王":   // 山の王座：まっすぐ歩み寄り、10 秒ごとに王の一投（投げて回して戻る）。素手の間は腕輪で叩く
            {
                BossMovement b = e.gameObject.AddComponent<BossMovement>();
                b.pattern = BossMovement.Pattern.King;
                b.strafeSpeed = 0f; b.lungeInterval = 0f;
                b.throwInterval = 10f;
                b.phase2Hp = 0.667f; b.phase2SlamRate = 0.8f; b.phase2FireRate = 1f;   // 2/3：近衛を呼ぶ → 号令・一投の間隔 ×0.8
                b.phase2Aura = new Color(1f, 0.82f, 0.3f, 0.45f);   // 金の光
                b.stage3Hp = 0.333f;   // 1/3 から王の大旋風（一投と交互）
                e.bossMove = b;
                break;
            }
            case "からくりの番兵":   // 職人通り：動力炉の番。8 秒ごとに突進（炉が赤くふくらむ → 突っ込む → 滑って蒸気で冷やす）
            {
                BossMovement b = e.gameObject.AddComponent<BossMovement>();
                b.pattern = BossMovement.Pattern.Sentinel;
                b.strafeSpeed = 0f; b.lungeInterval = 0f;
                b.chargeInterval = 8f; b.chargeWindup = 1.0f; b.chargeCool = 1.2f; b.chargeDamageRate = 1.5f;
                b.phase2Hp = 0.667f; b.phase2SlamRate = 0.8f; b.phase2FireRate = 1f;   // 2/3：突進の後に蒸気の噴き出し・間隔 ×0.8
                b.phase2Aura = new Color(1f, 0.45f, 0.15f, 0.45f);   // 赤く燃える炉の光
                b.stage3Hp = 0.333f;   // 1/3 から跳ね返る突進
                if (ObjectiveTarget.Active.Count > 0 && ObjectiveTarget.Active[0] != null)   // 動力炉の前に立って現れる（炉と重ならないように）
                    e.transform.position = ObjectiveTarget.Active[0].Home + Vector3.down * 1.5f;
                e.bossMove = b;
                break;
            }
            case "鍛冶の名工":   // 炉の広場：弟子の後ろに立ち、8 秒ごとに打ち直し（輪を回して弾を受ける → 叩きつけて火花の扇 → 熱くて振れない）
            {
                BossMovement b = e.gameObject.AddComponent<BossMovement>();
                b.pattern = BossMovement.Pattern.Smith;
                b.holdRange = 3.4f; b.holdSlack = 0.4f; b.strafeSpeed = 0f; b.aloneRange = 2.5f;
                b.lungeInterval = 0f;
                b.reforgeInterval = 8f; b.slamDamageRate = 1.3f;
                b.phase2Hp = 0.667f; b.phase2SlamRate = 0.75f; b.phase2FireRate = 1f;   // 2/3：もう一度ジュッ → すぐ焼き入れ・打ち直しの間隔 ×0.75
                b.phase2Aura = new Color(0.6f, 0.85f, 1f, 0.45f);   // 焼き入れた刃の青白い光
                b.stage3Hp = 0.333f;   // 1/3 から投げ輪
                e.bossMove = b;
                break;
            }
        }
    }
}
