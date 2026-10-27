using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ゲームオーバーの画面に出す「次に勝つためのアドバイス」（2026-10-25）
//   倒れた瞬間に、まだ生きている敵を覚えておき（Capture）、いちばん手強い敵に合わせた助言を選ぶ。
//   手強い順：魔物使い → 村長 → 村の門番 → 占い師 → 聖職者 → 熊・狼 → 弓の敵 → 猪 …。どれもいなければ一般的な助言。
//   1章は、武器・スキルを強化しなくても、装備の組み合わせ（ビルド）で勝てる、という考え方で書く。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class GameOverAdvice
{
    public struct Advice
    {
        public string title;
        public string body;
    }

    // 敵の名前（Prefab の名前の始め）→ 助言。上ほど優先
    static readonly (string enemy, string title, string body)[] Table =
    {
        ("魔族の動物使い", "耐えて勝つ戦い",
         "魔物使いは、獣を何度も呼び続ける。急いで攻めるより、倒れないことが大事。\n盾を装備すると、葉の球や獣の攻撃を防げる。回復のスキルも入れて、じっくり削ろう。"),
        ("村長", "短い時間で倒す戦い",
         "村長は聖職者に回復され、号令で周りを強くする。長引くほど不利になる。\n攻撃の武器を増やし、溜めた一撃で一気に倒そう。先に聖職者を倒すのも手。"),
        ("村の門番", "投げ槍を防ぐ",
         "門番は遠くから重い槍を投げてくる。盾を装備すると、投げ槍を打ち消せる。\n防ぎながら近づき、溜めた一撃を当てよう。"),
        ("占い師", "重い一撃をかわす",
         "占い師の星読みの火は、一撃が重い。足元に印が出たら、すぐに離れよう。\n脱兎のような、攻撃をかわすスキルを入れておくと安心。"),
        ("聖職者", "回復役から倒す",
         "聖職者は、傷ついた仲間を回復する。周りの敵が倒れにくい時は、先に聖職者を狙おう。\n溜め撃ちなら、遠くの敵にも届く。"),
        ("熊", "近づかせない",
         "熊は近くで暴れると手が付けられない。遠距離武器で、近づかれる前に削ろう。\n近づかれたら、長押しを離した薙ぎ払いで押し返す。"),
        ("狼", "群れを押し返す",
         "狼は群れで素早く迫ってくる。長押しで武器を寄せ、離した薙ぎ払いでまとめて押し返そう。\n近接の武器を増やすのも効く。"),
        ("見回り兵_弓", "矢を防ぐ",
         "弓の敵は遠くから矢を撃ってくる。盾を装備すると、矢を打ち消せる。\n遠距離武器を満タンまで溜めて離すと、射程の外にも届く。"),
        ("狩人", "矢を防ぐ",
         "狩人は離れて矢を撃ってくる。盾を装備すると、矢を打ち消せる。\n遠距離武器を満タンまで溜めて離すと、射程の外にも届く。"),
        ("猪", "突進に備える",
         "猪はまっすぐ突進してくる。長押しを離した薙ぎ払いで押し返そう。\n押し出された敵は、しばらく近づけない。"),
        ("鴉", "群れをまとめて払う",
         "鴉は群れで飛び回る。薙ぎ払いや、範囲の広い村長の木剣でまとめて払おう。"),
    };

    static readonly (string title, string body)[] General =
    {
        ("装備を見直す", "敵から奪った武器・スキルを装備して、組み合わせを変えてみよう。\n盾は敵の弾を防ぎ、溜めた一撃は強い。強化しなくても、組み合わせで勝てる。"),
        ("長押しを使う", "長押しで溜めて離すと、近接は周りを薙ぎ払い、遠距離は射程の外まで撃てる。\n囲まれた時や、遠くの敵に困った時に使おう。"),
        ("スキルを使う", "スキルは戦いの流れを変える。回復・かわす・強くするスキルを、MPを見ながら使おう。"),
    };

    public static Advice Current { get; private set; }
    public static bool HasAdvice { get; private set; }

    // 倒れた瞬間に呼ぶ：生きている敵を見て、助言を決めておく
    public static void Capture()
    {
        HashSet<string> alive = new HashSet<string>();
        foreach (EnemyController e in Object.FindObjectsOfType<EnemyController>())
            if (e != null && e.GetCurrentHP() > 0f) alive.Add(e.gameObject.name);

        foreach (var row in Table)
        {
            foreach (string n in alive)
                if (n.StartsWith(row.enemy))
                {
                    Set(row.title, row.body);
                    return;
                }
        }
        var g = General[Random.Range(0, General.Length)];
        Set(g.title, g.body);
    }

    static void Set(string title, string body)
    {
        Current = new Advice { title = title, body = body };
        HasAdvice = true;
    }

    public static void Clear() => HasAdvice = false;
}
