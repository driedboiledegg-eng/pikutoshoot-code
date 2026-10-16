using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ストーリーの共通設定（Resources/StorySettings.asset）
//
// ・図鑑Lvに必要な撃破数の既定値（敵ごとに EnemyProfile で上書きできる）
// ・文字化け・黒塗りの読める割合と、文字化けに使う文字
// ・確認用：章と知覚の状態を一時的に切り替えるスイッチ
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[CreateAssetMenu(fileName = "StorySettings", menuName = "Game/StorySettings")]
public class StorySettings : ScriptableObject
{
    const string ResourcePath = "StorySettings";

    [Header("=== 図鑑Lv（撃破数）===")]
    [Tooltip("S・A・Bクラスの、図鑑Lv2／3／4 に必要な撃破数")]
    public Vector3Int levelKillsBoss = new Vector3Int(1, 10, 30);

    [Tooltip("Cクラスの、図鑑Lv2／3／4 に必要な撃破数（出現数を計測して調整する）")]
    public Vector3Int levelKillsCommon = new Vector3Int(1, 100, 500);

    [Tooltip("知覚が崩壊する前（〜8章）の、図鑑Lvの上限。撃破数はその間も貯め続ける")]
    [Range(1, 4)] public int levelCapBeforeBroken = 2;

    [Header("=== 文字化け・黒塗り：読める割合（0〜1）===")]
    [Tooltip("知覚が正常な間（0〜6章）")]
    [Range(0f, 1f)] public float revealIntact = 0.55f;

    [Tooltip("予兆の間（7〜8章）")]
    [Range(0f, 1f)] public float revealUnstable = 0.65f;

    [Tooltip("崩壊後、図鑑Lv1〜2 ／ Lv3 ／ Lv4")]
    public Vector3 revealBroken = new Vector3(0.8f, 0.9f, 1f);

    [Tooltip("感情語（[e:…]）が読めるようになる割合。これ未満は黒塗り")]
    [Range(0f, 1f)] public float emotionRevealAt = 0.85f;

    [Tooltip("文字化けに使う文字（日本語フォントに入っている文字だけを使うこと。■ ※ … は入っていない）")]
    public string garbleChars = "＃＊？縺繧譁蟄莨豁螟遘蜷荳髮郢鬮謨蛻鮖";

    [Tooltip("黒塗りの色（TextMeshProの <mark> で文字の上に帯を描く）")]
    public Color blackoutColor = new Color(0.06f, 0.05f, 0.08f, 1f);

    [Header("=== 戦闘中 ===")]
    [Tooltip("敵の断末魔（HPが2割を切った時の一言）を出し始める章")]
    [Range(0, 12)] public int dyingLineFromChapter = 5;

    [Header("=== 図鑑のアイコン ===")]
    [Tooltip("図鑑・ステージ詳細の敵のアイコンを紫の濃淡にするシェーダー（Custom/UIMonsterTone）\n" +
             "ここで参照しておくとビルドにも含まれる")]
    public Shader uiToneShader;

    [Header("=== 確認用 ===")]
    [Tooltip("ONにすると、下の章と知覚の状態で図鑑などを表示する（セーブには影響しない）")]
    public bool debugOverride = false;

    [Range(0, 12)] public int debugChapter = 1;
    public PerceptionState debugPerception = PerceptionState.Intact;

    [Tooltip("ONにすると、ゲームを起動してホーム画面に来るたびに0章へ進む（0章を終えていても）")]
    public bool debugPlayChapter0 = false;

    [Tooltip("ONにすると、ホーム画面に来るたびに「初めてのホームの案内」を出す（一度見ていても。0章の途中は0章が優先）")]
    public bool debugPlayHomeIntro = false;

    static StorySettings instance;

    public static StorySettings Instance
    {
        get
        {
            if (instance != null) return instance;
            instance = Resources.Load<StorySettings>(ResourcePath);
            if (instance == null)
            {
                instance = CreateInstance<StorySettings>();
                Debug.LogWarning($"StorySettings：Resources/{ResourcePath} が無いため既定値で動きます");
            }
            return instance;
        }
    }
}
