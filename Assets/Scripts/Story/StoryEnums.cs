// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ストーリーで使う区分（docs/STORY_IMPL.md）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

// 敵のクラス。名前の前に「脅威C」のように付けて表記する
public enum EnemyClass
{
    // ★ 2026-12-25 決め直し（docs/THREAT_RESET_PLAN.md）：S＝章のラスボス・A＝中ボス・B＝章の中で強い雑魚・C＝武器やスキルを持つ敵・D＝名もなき民。
    //   0 章は S を置かない。並びの数字はデータに保存されているので変えない（SSS は最後に足した。強さの比べは Threat.Rank を使う）
    S,  // 章のラスボス
    A,  // 中ボス（2 人組の相方も）
    B,  // 章の中で強い雑魚
    C,  // 武器やスキルを持つ敵（職業名の敵・動物）
    D,  // 名もなき民（武器・スキルなし。呼び名なし、図鑑は1項目に統合）
    SSS // 12 章のラスボスだけ
}

// ★ 2026-12-25 脅威の強さの比べ（SSS を足したので、enum の数字で比べない）
public static class Threat
{
    // 強さの数字：SSS＝5・S＝4・A＝3・B＝2・C＝1・D＝0
    public static int Rank(EnemyClass c) => c == EnemyClass.SSS ? 5 : 4 - (int)c;
    // 並べる時の順（小さいほど強い。前の (int)enemyClass と同じ並び）：SSS＝-1・S＝0 … D＝4
    public static int Order(EnemyClass c) => 4 - Rank(c);
    // ボスの扱い（ボスの曲・ボスの波・初めて倒すと必ず奪える・スキルの名前の知らせ）：SSS・S・A だけ（2026-12-25 開発者 a）
    public static bool IsBoss(EnemyClass c) => c == EnemyClass.SSS || c == EnemyClass.S || c == EnemyClass.A;
    // 強い敵（ボス＋B。スキルの狙い・図鑑の強調）
    public static bool IsStrong(EnemyClass c) => IsBoss(c) || c == EnemyClass.B;
    // S と同じ見せ方をする格（色・矢印・体力の帯）
    public static bool IsTop(EnemyClass c) => c == EnemyClass.SSS || c == EnemyClass.S;
}

// 魔王の知覚フィルターの状態。敵の見た目・呼び名・文言・図鑑がこれで切り替わる
public enum PerceptionState
{
    Intact,    // 正常（0〜6章）：シルエット・赤い目・脅威表記・黒い霧・無機質な文言
    Unstable,  // 予兆（7〜8章）：正常に、ノイズ・点滅・黒塗りの一瞬の透けが混ざる
    Broken     // 崩壊（9章のボス撃破〜）：図鑑の上限が開き、見え方が変わる
}
