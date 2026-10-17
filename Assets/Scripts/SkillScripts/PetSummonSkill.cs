using UnityEngine;
using System.Collections;

// ペット召喚スキル本体
// ボタンを押すと、設定した数のペットを間隔を開けて召喚する
// クールタイムは最後のペットが出てから開始する
public class PetSummonSkill : SkillBase
{
    [Header("=== ペット召喚 設定 ===")]

    [Tooltip("召喚するペットのPrefab\n" +
             "（PetBaseを継承したスクリプトを付けたもの）\n" +
             "狼ならWolfPetをアタッチしたPrefabを設定する")]
    public GameObject petPrefab;

    [Tooltip("召喚する範囲の半径（プレイヤー中心の円）\n" +
             "この円のランダムな位置にペットが出現する\n" +
             "デフォルト：2.0")]
    public float summonRadius = 2.0f;

    [Tooltip("1体ずつ召喚する間隔（秒）\n" +
             "デフォルト：0.5（0.5秒ごとに1体ずつ出る）")]
    public float summonInterval = 0.5f;

    [Tooltip("召喚する体数\n" +
             "レベルアップで増やしたい場合はlevelDataの\n" +
             "rangeMultiplierで調整\n" +
             "デフォルト：1")]
    public int summonCount = 1;

    [Tooltip("ペットの攻撃力\n" +
             "デフォルト：20")]
    public float petAttackDamage = 20f;

    [Tooltip("ペットの最大HP\n" +
             "デフォルト：100")]
    public float petMaxHP = 100f;

    [Header("=== 召喚演出：魔法陣 ===")]
    [Tooltip("召喚時に使う魔法陣のスプライト")]
    public Sprite magicCircleSprite;

    [Tooltip("魔法陣の色（生命召喚らしい緑〜白系）")]
    public Color magicCircleColor = new Color(0.6f, 1f, 0.6f, 0.85f);

    [Tooltip("魔法陣を何枚重ねるか")]
    public int magicCircleLayerCount = 2;

    [Tooltip("プレイヤー中心の魔法陣の直径")]
    public float magicCircleOuterSize = 1.6f;

    [Tooltip("内側にいくほどサイズをどれくらい小さくするか")]
    public float magicCircleLayerScaleStep = 0.7f;

    [Tooltip("魔法陣の回転速度（度/秒）。1枚ごとに逆回転させる")]
    public float magicCircleRotateSpeed = 130f;

    [Tooltip("ペットが出現する位置に出す、小さめの魔法陣の直径")]
    public float petSpawnCircleSize = 1f;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 起動時の処理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    protected override void Start()
    {
        base.Start();
        // ★ クールタイムを手動で開始する設定にする
        //    これで OnActivate後に自動クールタイムが始まらない
        manualCooldown = true;
    }

    // ★ 準備時間の開始時に呼ばれる（prepareDuration > 0のときだけ）
    // 光が集まって魔法陣が拡大・回転しながらフェードインする演出
    protected override void OnPrepareStart()
    {
        Vector3 pos = player != null ? player.transform.position : transform.position;
        PlayChargeCircles(pos, prepareDuration);
    }

    // 召喚の準備の魔法陣（敵のペット召喚からも使う）
    public void PlayChargeCircles(Vector3 pos, float growDuration)
    {
        if (magicCircleSprite == null) return;

        for (int i = 0; i < Mathf.Max(1, magicCircleLayerCount); i++)
        {
            float layerSize =
                magicCircleOuterSize * Mathf.Pow(magicCircleLayerScaleStep, i);
            float layerRotateSpeed =
                magicCircleRotateSpeed * (i % 2 == 0 ? 1f : -1f);

            MagicCircleEffectManager.Spawn(
                magicCircleSprite,
                pos,
                new Vector2(layerSize, layerSize),
                rotateAngle: 0f,
                rotateSpeed: layerRotateSpeed,
                color: magicCircleColor,
                growDuration: growDuration,
                holdDuration: 0f,
                fadeOutDuration: 0.15f,
                sortingOrder: 4 + i);
        }
    }

    // 1体分の出現位置に、召喚バーストの魔法陣を出す
    public void PlayPetSpawnBurst(Vector3 pos)
    {
        if (magicCircleSprite == null) return;

        MagicCircleEffectManager.Spawn(
            magicCircleSprite,
            pos,
            new Vector2(petSpawnCircleSize, petSpawnCircleSize),
            rotateAngle: 0f,
            rotateSpeed: magicCircleRotateSpeed * 1.5f,
            color: magicCircleColor,
            growDuration: 0.15f,
            holdDuration: 0f,
            fadeOutDuration: 0.25f,
            sortingOrder: 8);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ボタンを押したときに呼ばれる処理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    protected override void OnActivate()
    {
        if (petPrefab == null)
        {
            Debug.Log("🐾 ペット召喚：Prefabが設定されていません！");
            return;
        }

        // ① ダメージ・体数・HPをレベルで計算する
        float damage   = petAttackDamage;
        float hp       = petMaxHP;
        int   count    = summonCount;
        float interval = summonInterval;

        if (skillData != null)
        {
            SkillLevelData lvData =
                skillData.GetLevelData(currentLevel);

            if (lvData != null)
            {
                damage = CalculateDamage(lvData);

                // 体数：rangeMultiplierで調整
                count = Mathf.RoundToInt(
                    summonCount * lvData.rangeMultiplier);
                count = Mathf.Max(1, count);

                // HP：durationMultiplierで調整
                hp = petMaxHP * lvData.durationMultiplier;
            }
        }

        // ② コルーチンで間隔を開けて召喚する
        StartCoroutine(SummonPets(count, damage, hp, interval));

        Debug.Log($"🐾 ペット召喚開始！ " +
                  $"Lv{currentLevel} " +
                  $"{count}体 " +
                  $"ダメージ:{damage} HP:{hp}");
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 間隔を開けて複数体召喚するコルーチン
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    IEnumerator SummonPets(
        int count, float damage, float hp, float interval)
    {
        Vector3 playerPos = player != null
            ? player.transform.position
            : transform.position;

        for (int i = 0; i < count; i++)
        {
            SpawnOnePet(playerPos, damage, hp);

            if (i < count - 1)
            {
                yield return new WaitForSeconds(interval);

                // 待っている間にプレイヤーが動いていたら位置を更新
                if (player != null)
                    playerPos = player.transform.position;
            }
        }

        // ★ 最後のペットが出てからクールタイムを開始する！
        StartCooldown();
        Debug.Log("🐾 全体の召喚完了！ クールタイム開始");
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ペットを1体召喚するメソッド
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void SpawnOnePet(Vector3 playerPos, float damage, float hp)
    {
        // プレイヤーを中心にした円の中のランダムな位置に出現
        Vector2 randomOffset =
            Random.insideUnitCircle * summonRadius;

        Vector3 spawnPos = new Vector3(
            playerPos.x + randomOffset.x,
            playerPos.y + randomOffset.y,
            0f); // Z=0 必須！

        // ★ 出現位置に魔法陣のバーストを出す
        PlayPetSpawnBurst(spawnPos);

        GameObject petObj = Instantiate(
            petPrefab, spawnPos, Quaternion.identity);

        PetBase pet = petObj.GetComponent<PetBase>();
        if (pet != null)
        {
            pet.attackDamage = damage;
            pet.maxHP        = hp;
        }
        else
        {
            Debug.Log("🐾 PetBase（またはその継承スクリプト）が" +
                      "Prefabに付いていません！");
        }

        Debug.Log($"🐾 ペット1体召喚！ 位置:{spawnPos}");
    }
}