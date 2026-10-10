using UnityEngine;

public abstract class AutoSkillBase : MonoBehaviour
{
    [Header("=== 自動スキル基本設定 ===")]
    public string skillName = "自動スキル";
    public float cooldown = 5f;

    [Tooltip("MP消費量（0なら消費なし）")]
    public int mpCost = 0;

    // 現在のスキルレベル
    [HideInInspector]
    public int currentLevel = 1;

    // スキルデータへの参照
    [HideInInspector]
    public SkillData skillData;

    // 内部変数
    private float cooldownTimer = 0f;
    private bool isOnCooldown = false;

    // プレイヤーへの参照（MP消費に使う）
    protected PlayerController player;

    protected virtual void Start()
    {
        FindPlayer();
    }

    // Playerを探すメソッド
    void FindPlayer()
    {
        if (player != null) return;

        GameObject playerObj =
            GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj
                .GetComponent<PlayerController>();
            return;
        }

        player = FindObjectOfType<PlayerController>();
    }

    protected virtual void Update()
    {
        // playerがnullなら毎フレーム探す
        if (player == null) FindPlayer();

        // クールタイムのカウントダウン
        if (isOnCooldown)
        {
            cooldownTimer -= Time.deltaTime;
            if (cooldownTimer <= 0f)
            {
                cooldownTimer = 0f;
                isOnCooldown = false;
            }
            return;
        }

        // 発動条件チェック
        if (!CheckCondition()) return;

        // MPチェック
        if (mpCost > 0 && player != null)
        {
            bool consumed = player.ConsumeMP(mpCost);
            if (!consumed)
            {
                // MP不足なら発動しない
                return;
            }
        }

        // スキル発動！
        OnActivate();
        Notify();

        // クールタイム開始
        isOnCooldown = true;
        cooldownTimer = cooldown;
    }

    // 発動条件（子クラスで上書き可能）
    protected virtual bool CheckCondition() => true;

    // 通知メッセージ（子クラスで上書き可能）
    protected virtual string GetNotifyMessage()
        => skillName + " 発動！";

    // ★ 発動をバナーで知らせる
    //   以前は画面の隅に文字が出るだけで、発動に気づけなかった
    void Notify()
    {
        SkillBannerUI.Show(skillName, skillData);
    }

    // ダメージ計算（子クラスから呼ぶ）
    protected float CalculateDamageFromLevel(
        SkillLevelData lvData)
    {
        if (lvData == null) return 0f;

        WeaponBase[] weapons =
            FindObjectsOfType<WeaponBase>();
        float playerAttack = 0f;

        if (weapons != null && weapons.Length > 0)
        {
            foreach (WeaponBase w in weapons)
                playerAttack += w.attackPower;
            playerAttack /= weapons.Length;
        }

        return lvData.baseDamage
             + (playerAttack * lvData.attackReferenceRate);
    }

    // 子クラスで必ず実装するメソッド
    protected abstract void OnActivate();
}