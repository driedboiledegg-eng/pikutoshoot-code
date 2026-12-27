using UnityEngine;
using System.Collections.Generic;

// 1種類の敵の出現設定
[System.Serializable]
public class EnemySpawnEntry
{
    [Tooltip("出現する敵のPrefab")]
    public GameObject enemyPrefab;

    [Tooltip("この敵の出現数")]
    public int count = 3;

    // ★ 2026-11-01 4章〜：陣形。None 以外は、隊（前衛・中衛・後衛）に並べて一緒に出す（Formation）
    [Tooltip("陣形での位置。None ならいつも通り1体ずつ（まとめて）出す")]
    public FormationRank rank = FormationRank.None;

    // ★ 2026-12-15 群れの 1 体の取り分（docs/WEAPON_ENEMY_TYPES_PLAN.md §7）。数を増やした弱い敵に 1 未満を入れる。
    //   HP・落とすゴールド・落とす確率・奪える確率・スキルを使う確率に掛かる（EnemyController.ApplySwarmShare）
    [Tooltip("群れの 1 体の取り分（1 なら普通）。HP・落とす物・スキルを使う確率に掛かる")]
    [Range(0.2f, 1f)] public float share = 1f;

    // ★ 2026-12-15 隊列：この行の敵（count 体）を縦一列に並べて一緒に出す。前の敵が後ろの敵の盾になる（貫通・曲射が効く）。
    //   docs/WEAPON_ENEMY_TYPES_PLAN.md §7。rank（陣形）とは一緒に使わない
    [Tooltip("縦一列に並べて一緒に出す（隊列）")]
    public bool column;

    // ★ 2026-12-27 連れ：すぐ上の行の敵と、同じ時に出る（1 章。WaveData.inOrder の Wave だけで効く）
    [Tooltip("すぐ上の行の敵と一緒に出す（inOrder の Wave だけ）")]
    public bool together;
}

// ★ 2026-11-01：陣形での位置。数字が小さいほど前（プレイヤーに近い側）
public enum FormationRank
{
    None = 0,
    Front = 1,    // 前衛：盾・近接の武器
    Middle = 2,   // 中衛
    Back = 3      // 後衛：遠くから撃つ・回復
}

// ★ 2026-10-30：Wave の勝利条件
public enum WaveGoal
{
    Annihilate,   // 敵を全部倒す（今までどおり）
    Survive,      // 決まった時間、生き残る（敵は出続ける）
    Destroy,       // 置いた物（HPのある置物）を全部壊す
    TimeLimit,    // ★ 2026-11-02 10章：時間内に全部倒す（過ぎると負け。置物を壊すと延びる）
}

// ★ 2026-10-30：壊す置物（Destroy の Wave に置く）。武器・スキルが敵と同じように狙って攻撃する
[System.Serializable]
public class WaveObjective
{
    public Sprite sprite;
    [Tooltip("壊れた後の絵（残骸としてその場に残る。空なら何も残らない）")]
    public Sprite brokenSprite;
    [Tooltip("置く場所（プレイヤーの今の位置からの距離。yが正＝前方）")]
    public Vector2 position = new Vector2(0f, 3f);
    public float scale = 1f;
    public float hp = 150f;
    [Tooltip("防御（敵と同じ。1回ごとに「攻撃 − 防御」、最低1）")]
    public float defense = 0f;
    [Tooltip("壊れた時に周りの敵を巻き込む爆発の半径（0 なら爆発しない。火薬の樽など）")]
    public float explodeRadius = 0f;
    [Tooltip("爆発で周りの敵に与えるダメージ")]
    public float explodeDamage = 60f;
}

[System.Serializable]
public class WaveData
{
    // ★ 2026-12-15 この敵の群れの取り分（同じ敵が何行かあれば一番小さい物）
    public float ShareOf(GameObject prefab)
    {
        float s = 1f;
        if (enemyEntries != null)
            foreach (EnemySpawnEntry e in enemyEntries)
                if (e != null && e.enemyPrefab == prefab && e.share > 0f) s = Mathf.Min(s, e.share);
        return s;
    }

    [Header("このウェーブの名前（メモ用）")]
    public string waveName = "Wave1";

    [Header("=== 出現する敵 ===")]
    [Tooltip("敵の種類と数を設定する")]
    public List<EnemySpawnEntry> enemyEntries =
        new List<EnemySpawnEntry>();

    // ★ 2026-10-28：増援。この Wave の間、ここの敵が一定の間隔で出続ける（ボスとの1対1にしないため）。
    //   増援は Wave の撃破数・奪取・お金に数えず、Wave が終わると消える
    [Header("=== 増援（Wave の間、出続ける） ===")]
    [Tooltip("増援の敵（この中から毎回1体を選ぶ）。空なら増援なし")]
    public List<GameObject> reinforcements = new List<GameObject>();
    [Tooltip("増援が出る間隔（秒）")]
    public float reinforceInterval = 7f;
    [Tooltip("増援が同時にいられる数")]
    public int reinforceMax = 3;
    [Tooltip("Wave が始まってから最初の増援までの秒数")]
    public float reinforceDelay = 6f;

    // ★ 2026-10-30：勝利条件。Wave の始まりの演出（黒い帯）と、戦闘中の画面の上に出す
    [Header("=== 勝利条件 ===")]
    public WaveGoal goal = WaveGoal.Annihilate;
    [Tooltip("Survive：生き残る秒数")]
    public float surviveSeconds = 45f;
    [Tooltip("★ 2026-11-02 時間内に倒す：この秒数で敵を全部倒す。過ぎると負け")]
    public float timeLimitSeconds = 90f;
    [Tooltip("時間内に倒す：置物（objectives）を1つ壊すと延びる秒数")]
    public float timeExtendPerObjective = 8f;
    // ★ 2026-11-02 11章 呪いの鐘楼：この Wave の間（壊す物が残っている間）、英霊の魂が起き上がるまでの秒数を短くする（0＝普通）
    public float soulRiseAfter = 0f;
    [Tooltip("Destroy：壊す物の名前（「火薬の樽」→「火薬の樽を3つ破壊せよ」）")]
    public string goalTargetName = "";
    [Tooltip("Destroy：置く物")]
    public List<WaveObjective> objectives = new List<WaveObjective>();
    [Tooltip("ONなら、出す敵の一覧を最後まで出したら、また最初から出し続ける（勝利条件を満たすまで）。\n" +
             "Survive は ON でなくても出し続ける")]
    public bool spawnUntilGoal = false;
    [Tooltip("演出に出す勝利条件の文を自分で決める（空なら種類から自動で作る）")]
    public string goalTextOverride = "";

    // ★ 2026-11-01 4章〜：陣形。rank の付いた敵を、いくつの隊に分けて出すか。隊は一覧の途中に等しく挟む
    [Header("=== 陣形（4章〜） ===")]
    [Tooltip("rank の付いた敵を分ける隊の数（1なら全部で1つの隊）")]
    [Min(1)] public int formationSquads = 1;
    [Tooltip("前衛・中衛・後衛の間の距離")]
    public float formationRowGap = 1.4f;
    [Tooltip("同じ列の中の横の間隔")]
    public float formationColGap = 1.1f;

    // ★ 2026-12-27 1 章：敵の一覧を、書いた順のまま出す（docs/CHAPTER1_REWORK.md §38）。
    //   隊・列も書いた所で出る。続けて書いた rank の行は 1 つの隊になる（formationSquads は使わない）
    [Tooltip("敵の一覧を、書いた順のまま出す。「一緒に出す（together）」も使える")]
    public bool inOrder = false;

    [Header("敵の出現間隔（秒）")]
    public float spawnInterval = 2f;

    [Header("スクロールの種類")]
    public ScrollMode scrollMode = ScrollMode.Constant;

    [Header("スクロール速度")]
    public float scrollSpeed = 0.5f;

    [Header("ウェーブ終了後に一気に進む距離")]
    public float fastForwardDistance = 5f;

    [Header("一気に進む速度")]
    public float fastForwardSpeed = 20f;

    [Header("=== Wave開始演出 ===")]
    [Tooltip("ONにすると特別な演出になる（ボスWave等）")]
    public bool isSpecialWave = false;

    [Tooltip("特別演出時に表示する文字\n" +
             "未設定の場合は通常のWave番号を表示")]
    public string specialWaveText = "";

    [Tooltip("特別演出時の文字色")]
    public Color specialWaveColor = Color.red;

    // 全敵の合計数を返す
    public int GetTotalEnemyCount()
    {
        int total = 0;
        foreach (EnemySpawnEntry entry in enemyEntries)
            total += entry.count;
        return total;
    }
}

public enum ScrollMode
{
    Constant,
    Stopped,
    FastForward,
    Custom
}