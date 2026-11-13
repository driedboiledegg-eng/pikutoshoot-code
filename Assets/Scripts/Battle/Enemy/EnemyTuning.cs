using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 敵ごとの手直し（2026-11-13）。Prefab は開発者の手元で変わっているので触らず、出現時（EnemyController.Awake。ステージの倍率を掛ける前）にコードで当てる
//   聖職者：祈りの灯の輪に自分も入って回復・被ダメージ軽減を受け、村長と離れて戦う今は削りにくかった
//     → 回復と軽減を受けない（healImmune）、HP 35→24、防御 6→2
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class EnemyTuning
{
    public static void Apply(EnemyController e)
    {
        if (e == null) return;
        string n = e.gameObject.name;
        int k = n.IndexOf("(Clone)"); if (k >= 0) n = n.Substring(0, k);
        n = n.Trim();
        switch (n)
        {
            case "聖職者":
                e.healImmune = true;
                e.maxHP = 24f;
                e.defensePower = 2f;
                break;
        }
    }
}
