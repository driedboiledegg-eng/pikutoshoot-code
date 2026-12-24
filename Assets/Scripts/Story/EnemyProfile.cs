using UnityEngine;
using System.Collections.Generic;

// システムメモ1件。fromChapter の章に到達すると開く
//   章帯の目安：1〜2章 識別・状態／3〜4章 所属／5〜6章 特性・携行物／7〜8章 行動記録
[System.Serializable]
public class EnemyMemo
{
    [Tooltip("この章に到達すると開く")]
    [Range(0, 12)] public int fromChapter = 1;

    [Tooltip("本文（全文を書く。表示時に文字化け・黒塗りで隠す）\n" +
             "固有名詞は [n:名前]、感情語は [e:言葉] で囲む")]
    [TextArea(1, 4)] public string text = "";
}

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 敵の物語データ（敵の種類ごとに1つ）。EnemyController.profile から参照する
//
// 呼び名・図鑑Lv・システムメモ・物語の断片・個体情報を持つ（docs/STORY_IMPL.md §3）。
// 未設定の敵は、従来の図鑑の表示（EnemyEncyclopediaInfo）のまま。
// 本文の書き方：固有名詞は [n:エルナ]、感情語は [e:母] のように囲む（黒塗りの優先順位に使う）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[CreateAssetMenu(fileName = "EnemyProfile", menuName = "Game/Story/EnemyProfile")]
public class EnemyProfile : ScriptableObject
{
    [Header("=== 呼び名 ===")]
    public EnemyClass enemyClass = EnemyClass.C;

    [Tooltip("★ 初めて出てきた時に登場の演出をするか（カメラがボスを映し、名前が出る。2026-10-23）。1章は門番・村長・魔物使い")]
    public bool entranceCinematic = false;

    [Tooltip("職業・肩書（「見回り兵」「狩人」）。表記は「脅威C 狩人」になる。Dクラスは空")]
    public string jobName = "";

    [Header("=== 個体情報（図鑑Lv4・知覚の崩壊後）===")]
    [Tooltip("名前（Lv4で読める。それまでは呼び名で表示）")]
    public string trueName = "";
    public string affiliation = "";
    public string hometown = "";

    [Header("=== システムメモ（章の進行で開く）===")]
    [Tooltip("Cクラスなどの共通メモ。ここに入れたメモの後に、下の個別メモ（差分の1行）が続く")]
    public EnemyMemoTemplate memoTemplate;

    [Tooltip("この敵だけのメモ（Cクラスは各章帯に1行の差分）")]
    public List<EnemyMemo> memos = new List<EnemyMemo>();

    [Header("=== 物語の断片（図鑑Lv3・知覚の崩壊後）===")]
    [Tooltip("所持品・行動の記録。固有名詞は [n:…]、感情語は [e:…]")]
    [TextArea(1, 4)] public List<string> fragments = new List<string>();

    [Header("=== 図鑑Lv ===")]
    [Tooltip("図鑑Lv2／3／4 に必要な撃破数。0 ならクラスの既定値（StorySettings）")]
    public Vector3Int levelKillsOverride = Vector3Int.zero;

    [Header("=== 演出（後の段階で使う）===")]
    [Tooltip("立ち絵（S・Aクラス。タップ詳細・図鑑では黒塗りで出す）")]
    public Sprite portrait;

    [Tooltip("倒す直前の低HP時に一瞬だけ出すセリフ（職業ごとの代表だけ。空なら出さない）。★ 2026-11-13 登場の演出がある敵（ボス・中ボス）は、倒れる瞬間に出す（1章から）")]
    public string dyingLine = "";

    [Tooltip("★ 2026-11-18 ボスごとの倒れる芝居（崩れ落ちる前の動き）。None なら、いつもの順に崩れるだけ。部品に分けた敵で、登場の演出がある敵だけ効く")]
    public BossDeathAct deathAct = BossDeathAct.None;

    [Tooltip("★ 2026-12-08 ボスごとの登場の芝居（登場の演出の間、時間を止めて演じる。決めの瞬間に判子）。None なら今まで通り。部品に分けた敵で、登場の演出がある敵だけ効く")]
    public BossEntranceActKind entranceAct = BossEntranceActKind.None;

    [Tooltip("★ 2026-12-08 剣の使い手の格。Master は両手で中段に構え、袈裟斬り → 逆袈裟 → 踏み込んで突き の型で斬る（村長）")]
    public BossSwordStyle swordStyle = BossSwordStyle.Normal;

    [Tooltip("★ 2026-11-13 二つ名。登場の演出で名前の下に出す（空なら所属、それも無ければ「立ちはだかる者／討伐せよ」）")]
    public string title = "";

    [Tooltip("★ 2026-11-13 タップ詳細に出す言葉（2〜3行。[n:名前] [e:感情] の印が使える）。初めは文字化けが多く、倒すたびに読める所が増え、知覚が崩れた後は全部読める")]
    [TextArea(1, 3)] public List<string> tapLines = new List<string>();

    [Tooltip("ボス前の会話（A・Sクラス。1〜3行、そのステージを初めて始める時だけ）")]
    [TextArea(1, 3)] public List<string> bossDialogue = new List<string>();

    // このクラスは図鑑で1項目にまとめるか（名もなき民）
    public bool IsNameless => enemyClass == EnemyClass.D;

    // 図鑑Lv2／3／4 に必要な撃破数
    public Vector3Int GetLevelKills()
    {
        if (levelKillsOverride != Vector3Int.zero) return levelKillsOverride;
        StorySettings s = StorySettings.Instance;
        return enemyClass == EnemyClass.C || enemyClass == EnemyClass.D ? s.levelKillsCommon : s.levelKillsBoss;
    }

    // 共通メモ＋個別メモを、章の順に並べて返す
    public List<EnemyMemo> GetAllMemos()
    {
        List<EnemyMemo> all = new List<EnemyMemo>();
        if (memoTemplate != null) all.AddRange(memoTemplate.memos);
        all.AddRange(memos);
        // 同じ章帯の中では、共通メモ → 個別メモ の順を保つ（安定な並べ替え）
        List<EnemyMemo> sorted = new List<EnemyMemo>(all);
        sorted.Sort((a, b) =>
        {
            int c = a.fromChapter.CompareTo(b.fromChapter);
            return c != 0 ? c : all.IndexOf(a).CompareTo(all.IndexOf(b));
        });
        return sorted;
    }
}

// ★ 2026-12-08 剣の使い手の格（EnemySwordMotion）
public enum BossSwordStyle { Normal, Master }

// ★ 2026-12-08 ボスごとの登場の芝居（BossEntranceAct が演じる）
public enum BossEntranceActKind
{
    None,
    SpearSpin,    // 門番：槍を頭の上で大きく 2 回まわす → 石突きを地面に突き立てる（決め）→ 構える
    SwordDraw,    // 村長：剣に手をかけ、半分抜いて止まり、一気に抜き放つ（決め）→ 胸の前に立てる
    Prayer,       // 聖職者ルチア：両手を組んで祈り、灯りがともる（決め）→ 灯りが村長へ
    BeastCall,    // 獣使い：獣が駆け込んで集まり、笛を吹く（決め）→ 獣が吠えて散る
    StarShot,     // ★ 2026-12-15 矢筒から矢を抜き、真上へ引き絞る（矢じりに光）→ 射ち上げる → 空で星が弾ける（決め）→ 星屑が降る（今は浅瀬の弓長の矢雨の構えで使う）
    ElfSummon,    // ★ 2026-12-15 浅瀬の弓長：足元に葉の魔法陣が描かれ、葉が舞う中に少し浮いた姿で現れる → 着地 → 腕を伸ばすと、手元の小さな魔法陣から弓が現れる（決め）
    VowGuard,     // ★ 2026-12-15 樹の巫女（守り人と 2 人で）：巫女が本を開き根の魔法陣 → 守り人が大剣を突き立てて片膝 → 巫女の光が守り人へ → 立ち上がって大きく薙ぐ（決め）
    PrinceDescend, // ★ 2026-12-15 エルフの王子の分身：空から光の柱が降り、柱の中にうつむいた王子が現れる → 葉冠が光って顔を上げる → 片手を掲げると頭の上に魔法陣 → 降りてきた弓をつかむ → 両手で構える（決め）
    GroundSplit,  // ★ 2026-12-23 鉱山の親方：破城棍を肩に担ぐ → 両手をこする → 背中へ担いで沈む（赤熱・小石が浮く）→ 叩きつける（決め：地割れが左右へ・天井から小石）→ 引き抜いて担ぎ直す
    Quench,       // ★ 2026-12-23 鍛冶の名工：鉄輪刃を指先で回す（回るほど赤熱・火花）→ つかむ → 足元の水へ突っ込む「ジュッ」（決め：湯気・刃が青白く光る）→ 体の前に立てて構える
    WindUp,       // ★ 2026-12-23 からくりの番兵：止まったまま → 背中のゼンマイがきりきり回って震える → 胸の炉に火が入る（しゅっと蒸気）→ 覗き穴に光 → 両腕を打ち合わせる（決め：両側へ蒸気・金物の音）
    ThroneRise,   // ★ 2026-12-23 ドワーフの王：石の玉座に座っている → ゆっくり立ち上がる → 斧をつかんで頭の上で大きく回す → 石突きを床に突く（決め：土ぼこりの輪・揺れ）→ 玉座が沈んで消える
}

// ★ 2026-11-18 ボスごとの倒れる芝居（EnemyDeathEffect が演じる）
public enum BossDeathAct
{
    None,
    SpearDrop,    // 門番：槍を投げようと振りかぶる → 手から槍が落ちる → 手ががくんと垂れる → 頭がうなだれる
    Prayer,       // 聖職者：両手を合わせる → 手が力なく下りる → 頭が落ちる
    SwordPlant,   // 村長：両手で剣を地面に突き立てる → 体がぷるぷる震える → 両手から崩れる
    LastCast,     // 獣使い：脱力する → もう一度スキルを使おうと両手を挙げる → 力尽きる
    // ★ 2026-12-19 2 章（登場の芝居を逆にたどり、葉と光が散って終わる）
    LastArrow,    // 浅瀬の弓長：片膝をつく → 空へ最後の矢を引く → か細い光が昇って消える → 弓が落ち、頭が垂れる
    PetalFall,    // 樹の巫女：本を胸に抱く → 花びらと葉が散り、足元の葉の魔法陣が出て消える → 本が落ち、頭が垂れる
    VowKneel,     // 守り人：大剣を突き立てて片膝 → 剣から光が葉になって散る（巫女が先に倒れていれば赤）→ 頭が垂れ、手が離れる
    Unravel,      // エルフの王子の分身：弓を下ろしてうつむく → 足元から金の光の粒にほどけて昇る → 弓だけ落ちる（体は残らない）
    // ★ 2026-12-23 3 章（重く・土ぼこり・赤熱が冷める）
    Shoulder,     // 鉱山の親方：破城棍を担ごうとして持ち上がらず、ずしんと落とす（赤熱が冷めて湯気）→ どかっと座り込む → 天井を仰いで後ろへ倒れる
    Cool,         // 鍛冶の名工：鉄輪刃を杖のように立てて片膝 → 赤熱が抜けて黒く冷める（細い湯気）→ 手が離れ、輪刃が転がって倒れる → 前のめりに倒れる
    WindDown,     // からくりの番兵：ゼンマイがゆるんでぎくしゃく遅くなる → 胸の炉の火が消える（黒い煙）→ 腕が垂れて前へ傾く → 蒸気がぷしゅうと抜けて崩れる
    LastCall,     // ドワーフの王：片膝 → 最後に角笛を当てる → か細い音（金の光が一瞬ともって消える）→ 角笛が落ちて転がる → 斧にすがるが斧が倒れる → 両膝のまま頭を垂れる
}
