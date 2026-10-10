using UnityEngine;
using System.Collections;

public abstract class SkillBase : MonoBehaviour
{
    [Header("=== スキル基本設定 ===")]
    [Tooltip("スキルの名前")]
    public string skillName = "スキル";

    [Tooltip("クールタイム（秒）")]
    public float cooldown = 5f;

    [Tooltip("MP消費量（0なら消費なし）")]
    public int mpCost = 0;

    [Header("=== 準備・余韻時間（秒）===")]
    [Tooltip("発動するまで力をためる時間。0なら従来通り即座に発動する\n" +
             "この間、予兆の演出をOnPrepareStart()で再生できる")]
    public float prepareDuration = 0f;

    [Tooltip("発動後、クールタイムが始まるまでの余韻時間。\n" +
             "0なら従来通り発動直後にクールタイムが始まる")]
    public float postActivateDuration = 0f;

    // 現在のスキルレベル
    [HideInInspector]
    public int currentLevel = 1;

    // スキルデータへの参照
    [HideInInspector]
    public SkillData skillData;

    // 内部変数
    private float cooldownTimer = 0f;
    private bool isOnCooldown = false;

    // ★ 準備中〜余韻中はtrue。この間は多重発動させない
    private bool isBusy = false;

    // プレイヤーへの参照
    protected PlayerController player;

    // 外から読めるプロパティ
    public float CooldownRatio =>
        isOnCooldown ? cooldownTimer / cooldown : 0f;
    public bool IsReady => !isOnCooldown && !isBusy;

    // ★ クールタイムを後から外部で開始するか（ペット召喚など用）
    // trueにするとOnActivate後に自動でクールタイムが始まらない
    protected bool manualCooldown = false;

    protected virtual void Start()
    {
        FindPlayer();
    }

    void FindPlayer()
    {
        if (player != null) return;

        GameObject playerObj =
            GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.GetComponent<PlayerController>();
            return;
        }

        player = FindObjectOfType<PlayerController>();
    }

    void Update()
    {
        if (player == null)
            FindPlayer();

        if (isOnCooldown)
        {
            cooldownTimer -= Time.deltaTime;
            if (cooldownTimer <= 0f)
            {
                cooldownTimer = 0f;
                isOnCooldown = false;
                Debug.Log(skillName + " 使用可能！");
            }
        }
    }

    public void TryActivate()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySkillSE();

        bool hasPlayer = player != null;
        Debug.Log("TryActivate呼ばれた！ "
            + "mpCost=" + mpCost
            + " player=" + hasPlayer);

        // ① クールタイム中は発動しない
        if (isOnCooldown)
        {
            Debug.Log(skillName
                + " クールタイム中："
                + cooldownTimer.ToString("F1") + "秒");
            return;
        }

        // ★ 準備中・余韻中（多重発動防止）
        if (isBusy)
        {
            Debug.Log(skillName + " まだ準備・余韻中！");
            return;
        }

        // ② MPが足りるかチェック
        if (mpCost > 0 && player != null)
        {
            bool consumed = player.ConsumeMP(mpCost);
            if (!consumed)
            {
                Debug.Log(skillName + " MPが足りない！ 必要:" + mpCost);
                return;
            }
        }

        // ★ 準備時間・余韻時間が設定されていなければ、従来通り即座に発動する
        if (prepareDuration > 0f || postActivateDuration > 0f)
        {
            StartCoroutine(ActivateWithTiming());
        }
        else
        {
            NotifyActivation();
            OnActivate();
            BeginCooldown();
        }
    }

    // ★ 発動をバナーで知らせる（自動スキルと同じ見た目にそろえる）
    protected virtual void NotifyActivation()
    {
        SkillBannerUI.Show(skillName, skillData);
    }

    // ★ 準備時間→発動→余韻時間→クールタイム開始、の流れを行うコルーチン
    IEnumerator ActivateWithTiming()
    {
        isBusy = true;

        if (prepareDuration > 0f)
        {
            // 子クラスでオーバーライドして予兆演出を再生する
            OnPrepareStart();
            yield return new WaitForSeconds(prepareDuration);
        }

        // スキル発動！
        NotifyActivation();
        OnActivate();

        if (postActivateDuration > 0f)
            yield return new WaitForSeconds(postActivateDuration);

        isBusy = false;
        BeginCooldown();
    }

    void BeginCooldown()
    {
        // ★ manualCooldown=true の場合はここでは開始しない
        //    （PetSummonSkillなど「最後の処理が終わってから」開始したいスキル用）
        if (!manualCooldown)
        {
            isOnCooldown = true;
            cooldownTimer = cooldown;
            Debug.Log(skillName + " 発動！ クールタイム：" + cooldown + "秒");
        }
    }

    // ★ 準備時間の開始時に呼ばれる（子クラスでオーバーライドして
    //   「力をためている」予兆演出を再生する）
    protected virtual void OnPrepareStart() { }

    // ★ 外部からクールタイムを開始するメソッド
    // コルーチンの最後などから呼ぶ
    // 使い方：base.StartCooldown(); または StartCooldown();
    public void StartCooldown()
    {
        isOnCooldown  = true;
        cooldownTimer = cooldown;
        Debug.Log(skillName + " クールタイム開始！ " + cooldown + "秒");
    }

    // ダメージ計算（子クラスから呼ぶ）
    protected float CalculateDamage(SkillLevelData lvData)
    {
        if (lvData == null) return 0f;

        float playerAttack = GetPlayerAttackPower();
        float damage = lvData.baseDamage
                     + (playerAttack * lvData.attackReferenceRate);

        Debug.Log(skillName + " ダメージ計算："
            + "基礎" + lvData.baseDamage
            + " + 攻撃力" + playerAttack
            + "x" + lvData.attackReferenceRate
            + " = " + damage);
        return damage;
    }

    // 回復量計算（子クラスから呼ぶ）
    protected float CalculateHeal(SkillLevelData lvData)
    {
        if (lvData == null) return 0f;

        float maxHP = (player != null) ? player.MaxHP : 100f;
        float heal = lvData.baseHeal
                   + (maxHP * lvData.hpReferenceRate);

        Debug.Log(skillName + " 回復計算："
            + "基礎" + lvData.baseHeal
            + " + 最大HP" + maxHP
            + "x" + lvData.hpReferenceRate
            + " = " + heal);
        return heal;
    }

    private float GetPlayerAttackPower()
    {
        WeaponBase[] weapons = FindObjectsOfType<WeaponBase>();
        if (weapons == null || weapons.Length == 0)
            return 0f;

        float total = 0f;
        foreach (WeaponBase w in weapons)
            total += w.attackPower;

        return total / weapons.Length;
    }

    // 子クラスで必ず実装するメソッド
    protected abstract void OnActivate();
}