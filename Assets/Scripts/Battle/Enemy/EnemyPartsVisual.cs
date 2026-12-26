using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 部品に分けた敵の見た目（兜・胴・肩当て・手甲・腰の布・持ち物）を、ばらばらに浮かせて動かす
//
// ・待機：部品ごとに少しずつずれて、ふわふわ上下に浮く（手や吊るした物は大きめ・横にも揺れる）
// ・移動：動いた方と逆へ、部品が遅れて付いてくる（軽い物ほど大きく遅れる）
// ・攻撃を受けた：部品が一瞬ばらけて、すぐ元に戻る（EnemyVisualController の白い点滅に合わせる）
// ・倒れた：部品そのものが飛び散り、地面で跳ねて消える（EnemyDeathEffect が破片として受け持つ。霧はそのまま）
// ・持っている武器は、種類に合わせて体の前に構え、両手を持ち手へ動かす（攻撃で武器が動いても、手が付いていく）
//     弓：片手で弓の真ん中を握り、もう片手で弦を引く／長い武器（突き・叩きつけ・投げる長物）：両手で柄を握る
//     それ以外（剣・鎌・枝・石など）：利き手（右）で握り、もう片手は体の横
//
// 体の SpriteRenderer（Circle）には「組み上げた姿」を入れて隠しておく。目の位置・持っている武器・足元の靄・倒れ方は
// それを基準に、今までどおり EnemyVisualController が受け持つ。部品は魔物化・点滅も体と同じにかかる。
// 部品の絵と位置は Tools/build_enemy_parts.py が作り、「Tools/敵/部品の見た目を取り込む」がこの部品に書き込む。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[DefaultExecutionOrder(100)]   // EnemyVisualController（目の位置）の後で動かす
public class EnemyPartsVisual : MonoBehaviour
{
    // ★ 2026-12-10 WingTip：羽の外（手。手首から先）。Wing（内・腕）の手首に付いて動く（関節のある鳥：鷹）
    public enum Role { Body, Head, Shoulder, Hand, Skirt, Hang, Arm, Tail, LegFront, LegHind, Wing, Ear, WingTip }

    [System.Serializable]
    public class Part
    {
        public string name;
        public Sprite sprite;
        [Tooltip("組み上げた姿の足元からの位置（ドット。右・上がプラス）")]
        public Vector2 offset;
        [Tooltip("描く順番（大きいほど手前）")]
        public int order;
        public Role role;
        [Tooltip("（腰に下げた小物）まわりに灯りをともす")]
        public bool light;
        [Tooltip("（関節のある羽）回る所。部品の足元からのドット。内の羽＝肩、外の羽＝手首。0 なら関節なし")]
        public Vector2 joint;
        [Tooltip("★ 2026-12-15 部品の大きさ（1 で元のまま。0 も元のまま）。浅瀬の弓長の顔をほんの少し大きく")]
        public float scale = 1f;
    }

    [Tooltip("体の絵（組み上げた姿）。部品を動かしている間は隠す")]
    public SpriteRenderer body;
    public List<Part> parts = new List<Part>();

    // ★ 見た目の候補（脅威D＝名もなき民）：出てくるたびに1つ選ぶ。選んだ組の部品・組み上げた姿・目の位置を使う
    [System.Serializable]
    public class Variant
    {
        public string name;
        public Sprite assembled;
        [Tooltip("組み上げた姿の高さ（ドット）。体の中心を当たり判定の中心に合わせるのに使う")]
        public float height;
        public Vector2 eye = new Vector2(0.5f, 0.7f);
        public List<Part> parts = new List<Part>();
    }
    public List<Variant> variants = new List<Variant>();

    [Header("=== 動き ===")]
    [Tooltip("浮く上下の幅（ドット）")]
    public float bobAmount = 1f;
    [Tooltip("浮く速さ（回/秒）")]
    public float bobSpeed = 0.8f;
    [Tooltip("動いた時に、部品が遅れて付いてくる強さ（速さ1ユニット/秒あたりのドット）")]
    public float moveLag = 1.2f;
    [Tooltip("攻撃を受けた時に、部品がばらける幅（ドット）")]
    public float hitSpread = 2.5f;

    [Header("=== 灯り（ランタンなど、腰に下げた小物）===")]
    [Tooltip("小物のまわりに灯す光の色（αで濃さ）。0で灯さない")]
    public Color hangLight = new Color(1f, 0.85f, 0.35f, 0.35f);
    [Tooltip("光の大きさ（ユニット）")]
    public float hangLightSize = 0.55f;

    const float PixelsPerUnit = 32f;

    class Live
    {
        public Part part;
        public SpriteRenderer renderer;
        public Vector3 rest;
    }
    readonly List<Live> live = new List<Live>();
    Transform partsRoot;
    EnemyVisualController visual;
    float seed;
    Vector3 lastPosition;
    Vector2 velocity;
    float spread;
    float lastFlash;
    Live head;
    readonly List<Vector3> eyeRest = new List<Vector3>();

    // ★ 輪郭（属性の色の縁取り）を付けない部品か。腰に下げた小物（ランタンなど）は、縁取るとそこだけ目立つため付けない
    // ★ 動物か（四つ足・鳥・うさぎ）。魔物使いのスキル（獣語り・身代わりの群れ）が使う
    public bool IsBeast => isAnimal || isBird || isHopper;

    // ★ 2026-11-14 うさぎの耳：1 でぴんと立つ、-1 で寝る、0 でふつう（脱兎：よけを持っている間は立ち、よけた後は寝る）
    [HideInInspector] public float earPerk;
    public IEnumerable<SpriteRenderer> PartsOf(Role role)
    {
        foreach (Live l in live) if (l.renderer != null && l.part.role == role) yield return l.renderer;
    }

    // ★ 2026-11-14 その絵の部品の役目（分身が尻尾を薄くするのに使う。部品でなければ Body）
    public Role RoleOf(SpriteRenderer sr)
    {
        foreach (Live l in live) if (l.renderer == sr) return l.part.role;
        return Role.Body;
    }

    public bool HidesOutline(SpriteRenderer sr)
    {
        foreach (Live l in live)
            if (l.renderer == sr) return l.part.role == Role.Hang;
        return false;
    }

    // EnemyVisualController が、部品にも魔物化・点滅をかけるために使う
    public IEnumerable<SpriteRenderer> Renderers
    {
        get { foreach (Live l in live) if (l.renderer != null) yield return l.renderer; }
    }

    // ━━━ スキルを使う時のモーション（2026-10-22）━━━
    //   敵がスキルを使う前の「ため」の間に、部品を動かして何をするか分かるようにする
    public enum SkillPose
    {
        None,
        Raise,   // 両手を上に掲げる（祈り・号令）
        Point,   // 相手を指さす（占い）
        Howl,    // 頭を上げて吠える（狼）
        Rage,    // 震えながら大きくなる（熊）
        Crouch,  // 身をかがめて足をかく（猪の突進の前）
        Spread,  // 大きく羽ばたいて浮く（鴉）
        Hop,     // 跳ねる（野うさぎ）
        Puff,    // ふくらんで、ぼんと戻る（狐）
        Attack,  // ★ 2026-10-25：武器を持たない敵の攻撃。のけぞってためてから、相手へ乗り出して前脚でひっかく・頭でかみつく（人は手を伸ばす）
        Brace,     // ★ 2026-12-09 構えの型：決まったポーズの無いスキルの構え。相手と反対へ縮んで反り、放つ直前に小刻みに震える
        // ★ 2026-12-15 敵ごとのスキルの動き（docs/ENEMY_SKILL_MOTION_PLAN.md）。構え → 振り（PlayRelease）→ 戻り を、部品（頭・手・しっぽ・脚・羽・武器）で見せる
        Rally,    // 村長・号令：剣を天へ掲げる → 前へ振り下ろして指す
        Whistle,  // 獣使い・笛：両手を口元へ、反って息を吸う → 乗り出して吹く
        Awaken,   // 獣使い・半魔の目覚め：胸を押さえて前かがみ・震えが強くなる → 背を反らして叫ぶ
        Trick,    // 狐・化かし：身を低くしてしっぽを大きく振る → ぴょんと跳んでくるっと回る
        Charge,   // 猪・突進：頭を下げ牙を前へ、前脚で地面をかく → 蹴り出す
        Caw,      // 鴉・黒羽：翼を広げて浮き頭を上げる → 翼を打ち下ろし頭を突き出して鳴く
        Pray,     // 聖職者・祈りの灯：両手を胸の前で組みうつむく → 両手を天へ開く
        RearUp,   // 熊・荒熊の怒り：後ろ脚で立ち上がり前脚を上げて震える → 前脚を叩きつける
        // ★ 2026-12-15 2 章
        Volley,   // 弓長・矢雨：弓を空へ向け反って引き絞る → 弓が跳ね体が後ろへ
        Plant,    // 守り人・大樹の怒り：杖を地面へ突き立て前へ乗り出す → どんと押し込む
        Gore,     // 大鹿・不倒の角：頭を下げ角を前へ・前脚で地面をかく → 頭を振り上げる（ポーズの後ろ 3 割が振り）
        Seal,     // 王子の分身・分身：片手を顔の前に立て、体が左右にぶれる → 横へすっと
        Bubble,   // 蛙・泡の守り：ほおをふくらませる → ぷっと吐く → ぺたん
        Cradle,   // 癒し手・森の恵み：両手を胸の前で包む → ふわっと広げる
        Graze,    // 鹿・森の恵み：頭を下げて地面に鼻を寄せる → 頭を上げ角が光る
        Soar,     // 鷹・急降下：高く浮き翼をたたんで細くなる
        Beckon,   // 鷹匠・急降下：片腕を天へ掲げる → 相手へ振り下ろして指す
        Bind,     // 魔術師・光の鎖：両手を前へ突き出し指先が光る → 手前へ引く
        Kneel,    // 樹の巫女・朝露の祈り：ひざをつき手を組む → 立ち上がって両手を広げる
        // ★ 2026-12-23 3 章（docs/ENEMY_SKILL_MOTION_PLAN.md「3 章」）。ドワーフらしく重く、地面と火の仕草
        Slam,     // 呪い師・地鳴り：かがんで両手を地面へ向けて揺れる → 両手で地面を叩く（土ぼこり）
        Heave,    // 親方・大落盤：武器を天井へ振りかぶって震える（小石が落ちる）→ 天井へ突き上げる
        Command,  // 王・総掛かりの号令：武器を胸の前に立てて胸を張る → 前へ振り下ろして叫ぶ
        Quench,   // 名工・焼き入れ：武器を胸の前に掲げて赤く光る → 下へ振り下ろす（湯気）
        Dig,      // 土竜・落盤：かがんで前足で地面を掘る → 頭を突き上げる
        Fuse,     // 発破頭・落盤：両手を胸の前で寄せて火を付ける → 両手を上へ放る → 耳をふさいで縮む
        Drink,    // 酒樽運び・不屈の酒：反って持ち上げる → ぐびっと飲む（頭を反らす）→ ぷはっと前かがみ・ふらつく
    }

    // 攻撃のポーズの進み（0〜1）と、ためている（のけぞる）間か
    float AttackK => pose == SkillPose.Attack ? Mathf.Clamp01(PoseTime / poseDuration) : 0f;
    public float AttackProgress => pose == SkillPose.Attack && PoseTime < poseDuration ? AttackK : -1f;   // コードで描く動物（CodeFigureView）が読む。していない間は -1
    const float AttackWindup = 0.55f;   // ここまでが「ため」、そこから素早く振る

    // ため → 振る の強さ（-1＝いちばんのけぞる、+1＝いちばん乗り出す）
    float AttackSwing()
    {
        float k = AttackK;
        if (pose != SkillPose.Attack) return 0f;
        if (k < AttackWindup) return -Mathf.Sin(k / AttackWindup * Mathf.PI * 0.5f);
        float s = (k - AttackWindup) / (1f - AttackWindup);
        return s < 0.35f ? Mathf.Lerp(-1f, 1f, s / 0.35f) : Mathf.Lerp(1f, 0f, (s - 0.35f) / 0.65f);
    }

    SkillPose pose = SkillPose.None;
    float poseStart, poseDuration;
    Vector3 poseTarget;

    // duration：モーションの長さ（秒）。target：指さす先など（ワールド座標）
    // ★ 2026-11-14 予告が延ばされた：構えを続ける
    public void ExtendPose(float seconds) { if (pose != SkillPose.None) poseDuration += Mathf.Max(0f, seconds); }

    // ★ 2026-12-09 敵のスキルの型「構え → 振り → 戻り」の振りと戻り（SkillBase.PlayEnemyRelease が放つ瞬間に呼ぶ）
    //   0.08 秒で相手へ 3 ドット乗り出して縦に伸び、そのあと 0.37 秒ばねのように揺れて戻る。ポーズの上に足す
    float releaseStart = -1f;
    Vector2 releaseDir = Vector2.down;
    public void PlayRelease(Vector3 target)
    {
        // ★ 2026-12-15 振りと戻りを見せる間、ポーズを残す
        if (pose != SkillPose.None) poseDuration = Mathf.Max(poseDuration, PoseTime + 0.55f);
        Vector2 to = target - transform.position;
        releaseDir = to.sqrMagnitude > 0.0001f ? to.normalized : Vector2.down;
        releaseStart = Time.time;
    }
    void ApplyRelease(float rt)
    {
        if (pose == SkillPose.Trick || pose == SkillPose.RearUp || pose == SkillPose.Awaken) return;   // 自分の振りがある
        float px = 1f / PixelsPerUnit;
        Vector2 off; Vector3 sc;
        if (rt < 0.08f)
        {
            float k = rt / 0.08f;
            off = releaseDir * 3f * k;
            sc = new Vector3(1f - 0.08f * k, 1f + 0.12f * k, 1f);
        }
        else
        {
            float s = rt - 0.08f;
            float wob = Mathf.Cos(s * 28f) * Mathf.Exp(-s * 9f);
            off = releaseDir * 3f * Mathf.Max(0f, wob);
            sc = new Vector3(1f - 0.06f * wob, 1f + 0.08f * wob, 1f);
        }
        partsRoot.localPosition += new Vector3(Mathf.Round(off.x), Mathf.Round(off.y), 0f) * px;
        partsRoot.localScale = Vector3.Scale(partsRoot.localScale, sc);
    }

    public void PlaySkillPose(SkillPose p, float duration, Vector3 target)
    {
        pose = p;
        poseStart = Time.time;
        poseDuration = Mathf.Max(0.1f, duration);
        windupLen = Mathf.Max(0.1f, duration - 0.3f);
        poseTarget = target;
    }

    // 0→1（入り）→1（保つ）→0（戻り）
    float PoseWeight()
    {
        if (pose == SkillPose.None) return 0f;
        float t = Time.time - poseStart;
        if (t >= poseDuration) { pose = SkillPose.None; return 0f; }
        float inW = Mathf.Clamp01(t / 0.15f);
        float outW = Mathf.Clamp01((poseDuration - t) / 0.2f);
        return Mathf.Min(inW, outW);
    }

    float PoseTime => Time.time - poseStart;
    // ★ 2026-12-24 コードで描く敵の試し（CodeFigureView）が、今のポーズを読む
    public SkillPose PoseNow => pose != SkillPose.None && PoseTime < poseDuration ? pose : SkillPose.None;
    public float PoseWind => WindK;
    public bool PoseReleased => RelT >= 0f;
    float windupLen = 1f;
    float WindK => Mathf.Clamp01(PoseTime / windupLen);                                     // 構えの進み（0〜1）
    float RelT => releaseStart >= poseStart && releaseStart > 0f ? Time.time - releaseStart : -1f;   // 放ってからの秒（まだなら -1）
    Vector2 ToTargetDir { get { Vector2 v = poseTarget - transform.position; return v.sqrMagnitude > 0.0001f ? v.normalized : Vector2.down; } }

    // 部品のまとまり全体（位置・大きさ）と、頭を動かす
    void ApplyPose(float w)
    {
        float px = 1f / PixelsPerUnit;
        Vector3 offset = Vector3.zero;
        Vector3 scale = Vector3.one;
        float t = PoseTime;

        switch (pose)
        {
            case SkillPose.Raise:
                offset.y = Mathf.Round(2f * w) * px;                         // 少し伸び上がる
                scale = new Vector3(1f, 1f + 0.06f * w, 1f);
                break;
            case SkillPose.Point:
                offset.y = Mathf.Round(1f * w) * px;
                Vector2 to = poseTarget - transform.position;
                offset.x = Mathf.Round(Mathf.Sign(to.x) * 1f * w) * px;       // 相手の方へ少し乗り出す
                break;
            case SkillPose.Howl:
                offset.y = Mathf.Round(2f * w) * px;
                scale = new Vector3(1f - 0.05f * w, 1f + 0.12f * w, 1f);     // 背を伸ばす
                if (head != null)
                {
                    head.renderer.transform.localPosition += new Vector3(0f, Mathf.Round(3f * w) * px, 0f);
                    head.renderer.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 30f) * 4f * w);
                }
                break;
            case SkillPose.Rage:
                offset = new Vector3(Mathf.Round(Random.Range(-1f, 1f) * w), Mathf.Round(Random.Range(-1f, 1f) * w), 0f) * px; // 震える
                scale = Vector3.one * (1f + 0.15f * w);
                break;
            case SkillPose.Crouch:
                offset.y = -Mathf.Round(2f * w) * px;                        // 身をかがめる
                offset.x = Mathf.Round(Mathf.Sin(t * 25f) * 1f * w) * px;     // 足で地面をかく
                scale = new Vector3(1f + 0.1f * w, 1f - 0.15f * w, 1f);
                break;
            case SkillPose.Spread:
                offset.y = Mathf.Round(4f * w) * px;                         // 浮き上がる
                scale = new Vector3(1f + 0.1f * w, 1f + 0.05f * w, 1f);
                break;
            case SkillPose.Hop:
                offset.y = Mathf.Round(Mathf.Sin(Mathf.Clamp01(t / poseDuration) * Mathf.PI) * 6f) * px;
                scale = new Vector3(1f - 0.08f * w, 1f + 0.1f * w, 1f);
                break;
            case SkillPose.Puff:
                float k = Mathf.Clamp01(t / poseDuration);
                float puff = k < 0.75f ? k / 0.75f : 1f - (k - 0.75f) / 0.25f;  // ふくらんで、最後にぼんと戻る
                scale = Vector3.one * (1f + 0.2f * puff);
                break;
            case SkillPose.Brace:
            {
                Vector2 toT = poseTarget - transform.position;
                Vector2 dir = toT.sqrMagnitude > 0.0001f ? toT.normalized : Vector2.down;
                float lean = 2f * w;
                offset = new Vector3(Mathf.Round(-dir.x * lean), Mathf.Round(-dir.y * lean) - Mathf.Round(1f * w), 0f) * px;
                scale = new Vector3(1f + 0.06f * w, 1f - 0.08f * w, 1f);
                if (t / poseDuration > 0.62f) offset.x += Mathf.Round(Mathf.Sin(t * 60f)) * px;   // 放つ直前に震える
                break;
            }
            case SkillPose.Rally:
            {
                float r = RelT;
                offset.y = Mathf.Round(2f * w) * px;
                scale = new Vector3(1f, 1f + 0.05f * w, 1f);
                if (r >= 0f) { Vector2 d = ToTargetDir; float f = Mathf.Exp(-r * 6f); offset += new Vector3(Mathf.Round(d.x * 3f * f), Mathf.Round(d.y * 3f * f), 0f) * px; }
                break;
            }
            case SkillPose.Whistle:
            {
                float r = RelT; Vector2 d = ToTargetDir;
                if (r < 0f)
                {
                    float kq = WindK;
                    offset = new Vector3(Mathf.Round(-d.x * 2f * w), Mathf.Round(-d.y * 2f * w), 0f) * px;   // 反る
                    scale = new Vector3(1f, 1f + 0.07f * kq * w, 1f);                                         // 息を吸ってふくらむ
                    if (head != null) head.renderer.transform.localPosition += new Vector3(0f, Mathf.Round(1f * w) * px, 0f);
                }
                else
                {
                    float f = Mathf.Exp(-r * 4f);
                    offset = new Vector3(Mathf.Round(d.x * 3f * f), Mathf.Round(d.y * 3f * f), 0f) * px;     // 乗り出して吹く
                    scale = new Vector3(1f + 0.05f * f, 1f - 0.05f * f, 1f);
                    if (head != null) head.renderer.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 55f) * 6f * f);
                }
                break;
            }
            case SkillPose.Awaken:
            {
                float r = RelT;
                if (r < 0f)
                {
                    float kq = WindK, amp = (0.5f + 1.5f * kq) * w;
                    offset = new Vector3(Mathf.Round(Random.Range(-amp, amp)), -Mathf.Round(2f * w) + Mathf.Round(Random.Range(-amp, amp) * 0.5f), 0f) * px;   // 前かがみで震える
                    scale = new Vector3(1f + 0.05f * w, 1f - 0.1f * w, 1f);
                    if (head != null) head.renderer.transform.localPosition += new Vector3(0f, -Mathf.Round(2f * w) * px, 0f);
                }
                else
                {
                    float up = r < 0.08f ? r / 0.08f : Mathf.Exp(-(r - 0.08f) * 2.5f);
                    offset = new Vector3(0f, Mathf.Round(3f * up), 0f) * px;                                 // 背を反らして叫ぶ
                    scale = new Vector3(1f - 0.05f * up, 1f + 0.15f * up, 1f);
                    if (head != null)
                    {
                        head.renderer.transform.localPosition += new Vector3(0f, Mathf.Round(3f * up) * px, 0f);
                        head.renderer.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 45f) * 7f * up);
                    }
                }
                break;
            }
            case SkillPose.Trick:
            {
                float r = RelT;
                if (r < 0f) { offset.y = -Mathf.Round(2f * w) * px; scale = new Vector3(1f + 0.1f * w, 1f - 0.12f * w, 1f); }
                else
                {
                    float kq = Mathf.Clamp01(r / 0.45f);
                    offset.y = Mathf.Round(Mathf.Sin(kq * Mathf.PI) * 9f) * px;                              // ぴょんと跳ぶ
                    float spin = Mathf.Cos(kq * Mathf.PI * 2f);                                               // くるっと回る（横につぶれて裏返る）
                    scale = new Vector3(Mathf.Abs(spin) < 0.15f ? 0.15f * Mathf.Sign(spin + 0.0001f) : spin, 1f + 0.08f * Mathf.Sin(kq * Mathf.PI), 1f);
                }
                break;
            }
            case SkillPose.Charge:
            {
                Vector2 d = ToTargetDir;
                offset = new Vector3(Mathf.Round(-d.x * 1f * w), -Mathf.Round(2f * w), 0f) * px;
                scale = new Vector3(1f + 0.08f * w, 1f - 0.12f * w, 1f);
                if (WindK > 0.6f) offset.x += Mathf.Round(Mathf.Sin(t * 50f) * w) * px;                     // 飛び出す直前に震える
                break;
            }
            case SkillPose.Caw:
            {
                float r = RelT; Vector2 d = ToTargetDir;
                if (r < 0f)
                {
                    offset.y = Mathf.Round(4f * w) * px;
                    scale = new Vector3(1f + 0.1f * w, 1f + 0.05f * w, 1f);
                    if (head != null) head.renderer.transform.localPosition += new Vector3(0f, Mathf.Round(2f * w) * px, 0f);
                }
                else
                {
                    float f = r < 0.06f ? r / 0.06f : Mathf.Exp(-(r - 0.06f) * 5f);
                    offset = new Vector3(Mathf.Round(d.x * 3f * f), Mathf.Round(4f * w + d.y * 3f * f), 0f) * px;
                    scale = new Vector3(1f + 0.08f * f, 1f - 0.08f * f, 1f);
                    if (head != null) head.renderer.transform.localPosition += new Vector3(Mathf.Round(d.x * 3f * f), Mathf.Round(d.y * 3f * f), 0f) * px;   // 頭を突き出して鳴く
                }
                break;
            }
            case SkillPose.Pray:
            {
                float r = RelT;
                if (r < 0f)
                {
                    offset.y = -Mathf.Round(1f * w) * px;
                    if (head != null) head.renderer.transform.localPosition += new Vector3(0f, -Mathf.Round(2f * w) * px, 0f);   // うつむく
                }
                else
                {
                    float up = r < 0.1f ? r / 0.1f : 1f;
                    offset.y = Mathf.Round(2f * up * w) * px;
                    scale = new Vector3(1f, 1f + 0.06f * up * w, 1f);
                    if (head != null) head.renderer.transform.localPosition += new Vector3(0f, Mathf.Round(2f * up * w) * px, 0f);   // 天を仰ぐ
                }
                break;
            }
            case SkillPose.RearUp:
            {
                float r = RelT;
                if (r < 0f)
                {
                    float rise = Mathf.Clamp01(WindK / 0.4f) * w;
                    offset.y = Mathf.Round(4f * rise) * px;                                                 // 後ろ脚で立ち上がる
                    scale = new Vector3(1f - 0.06f * rise, 1f + 0.16f * rise, 1f);
                    if (WindK > 0.45f) offset += new Vector3(Mathf.Round(Random.Range(-1f, 1f) * w), Mathf.Round(Random.Range(-1f, 1f) * w), 0f) * px;   // 震える
                }
                else if (r < 0.07f)
                {
                    float kq = r / 0.07f;                                                                    // 叩きつける
                    offset.y = Mathf.Round(Mathf.Lerp(4f, -2f, kq)) * px;
                    scale = new Vector3(Mathf.Lerp(0.94f, 1.2f, kq), Mathf.Lerp(1.16f, 0.8f, kq), 1f);
                }
                else
                {
                    float s2 = r - 0.07f, wob = Mathf.Cos(s2 * 24f) * Mathf.Exp(-s2 * 7f);
                    offset.y = -Mathf.Round(2f * wob) * px;
                    scale = new Vector3(1f + 0.2f * wob, 1f - 0.2f * wob, 1f) ;
                }
                break;
            }
            case SkillPose.Volley:
            {
                float r = RelT; Vector2 d = ToTargetDir;
                if (r < 0f) { offset = new Vector3(Mathf.Round(-d.x * 1f * w), Mathf.Round(-d.y * 2f * w), 0f) * px; scale = new Vector3(1f - 0.03f * WindK, 1f + 0.06f * WindK * w, 1f); }
                else { float f = Mathf.Exp(-r * 7f); offset = new Vector3(Mathf.Round(-d.x * 3f * f), Mathf.Round(-d.y * 3f * f), 0f) * px; }   // 弓の反動
                break;
            }
            case SkillPose.Plant:
            {
                Vector2 d = ToTargetDir; float r = RelT;
                offset = new Vector3(Mathf.Round(d.x * 1f * w), -Mathf.Round(2f * w), 0f) * px;
                scale = new Vector3(1f + 0.05f * w, 1f - 0.08f * w, 1f);
                if (WindK > 0.6f && r < 0f) offset.x += Mathf.Round(Mathf.Sin(t * 50f) * w) * px;
                break;
            }
            case SkillPose.Gore:
            {
                float kq = Mathf.Clamp01(t / poseDuration);
                if (kq < 0.65f) { offset.y = -Mathf.Round(2f * w) * px; scale = new Vector3(1f + 0.06f * w, 1f - 0.1f * w, 1f); }
                else { float u = (kq - 0.65f) / 0.35f; offset.y = Mathf.Round(Mathf.Sin(u * Mathf.PI) * 3f) * px; scale = new Vector3(1f - 0.04f * w, 1f + 0.1f * Mathf.Sin(u * Mathf.PI), 1f); }
                break;
            }
            case SkillPose.Seal:
            {
                float r = RelT;
                if (r < 0f)
                {
                    float amp = Mathf.Round(Mathf.Sin(t * (18f + 20f * WindK)) * (1f + WindK) * w);   // 左右にぶれる（だんだん速く）
                    offset = new Vector3(amp, Mathf.Round(1f * w), 0f) * px;
                }
                else { float f = Mathf.Exp(-r * 6f); scale = new Vector3(1f + 0.12f * f, 1f - 0.06f * f, 1f); }
                break;
            }
            case SkillPose.Bubble:
            {
                float r = RelT;
                if (r < 0f) { float kq = WindK; scale = new Vector3(1f + 0.22f * kq * w, 1f - 0.05f * kq * w, 1f); }
                else if (r < 0.08f) { float kq = r / 0.08f; scale = new Vector3(Mathf.Lerp(1.22f, 0.88f, kq), Mathf.Lerp(0.95f, 1.18f, kq), 1f); }
                else { float s2 = r - 0.08f, wob = Mathf.Cos(s2 * 22f) * Mathf.Exp(-s2 * 6f); scale = new Vector3(1f - 0.12f * wob, 1f + 0.18f * wob, 1f); }
                break;
            }
            case SkillPose.Cradle:
            case SkillPose.Bind:
            {
                float r = RelT; Vector2 d = ToTargetDir;
                if (pose == SkillPose.Bind && r >= 0f) { float f = Mathf.Exp(-r * 5f); offset = new Vector3(Mathf.Round(-d.x * 3f * f), Mathf.Round(-d.y * 3f * f), 0f) * px; }   // 鎖を引く
                else if (pose == SkillPose.Bind) offset = new Vector3(Mathf.Round(d.x * 1f * w), Mathf.Round(d.y * 1f * w), 0f) * px;
                else offset.y = r < 0f ? -Mathf.Round(1f * w) * px : Mathf.Round(1f * w) * px;
                break;
            }
            case SkillPose.Graze:
            {
                float r = RelT;
                if (r >= 0f) { float up = Mathf.Clamp01(r / 0.1f); offset.y = Mathf.Round(2f * up * w) * px; scale = new Vector3(1f, 1f + 0.06f * up * w, 1f); }
                break;
            }
            case SkillPose.Soar:
                offset.y = Mathf.Round(6f * WindK * w) * px;                                                   // 高く浮く
                scale = new Vector3(1f - 0.1f * WindK * w, 1f + 0.06f * WindK * w, 1f);                          // 翼をたたんで細く
                break;
            case SkillPose.Beckon:
                offset.y = Mathf.Round(1f * w) * px;
                break;
            case SkillPose.Kneel:
            {
                float r = RelT;
                if (r < 0f) { float down = Mathf.Clamp01(WindK / 0.3f) * w; offset.y = -Mathf.Round(4f * down) * px; scale = new Vector3(1f + 0.05f * down, 1f - 0.14f * down, 1f); }
                else { float up = Mathf.Clamp01(r / 0.12f); offset.y = Mathf.Round(Mathf.Lerp(-4f, 2f, up) * w) * px; scale = new Vector3(1f, Mathf.Lerp(0.86f, 1.06f, up), 1f); }
                break;
            }
            // ━━━ ★ 2026-12-23 3 章 ━━━
            case SkillPose.Slam:
            {
                float r = RelT;
                if (r < 0f)
                {
                    offset = new Vector3(Mathf.Round(Mathf.Sin(t * 9f) * 1f * w), -Mathf.Round(2f * w), 0f) * px;   // かがんで、地面をなでるように揺れる
                    scale = new Vector3(1f + 0.06f * w, 1f - 0.1f * w, 1f);
                    if (head != null) head.renderer.transform.localPosition += new Vector3(0f, -Mathf.Round(1f * w) * px, 0f);
                }
                else
                {
                    float f = r < 0.06f ? r / 0.06f : Mathf.Exp(-(r - 0.06f) * 5f);                             // 叩いて縮み、ゆっくり起きる
                    offset.y = -Mathf.Round((2f + 2f * f) * w) * px;
                    scale = new Vector3(1f + 0.14f * f, 1f - 0.16f * f, 1f);
                    if (r < 0.03f && Random.value < 0.6f) SkillParticles.Burst(transform.position + Vector3.down * 0.05f, new Color(0.6f, 0.5f, 0.38f, 0.85f), 6, 1.8f, 0.45f, 0.09f, -0.5f);
                }
                break;
            }
            case SkillPose.Heave:
            {
                float r = RelT;
                if (r < 0f)
                {
                    float kq = WindK, amp = (0.3f + 1.2f * kq) * w;
                    offset = new Vector3(Mathf.Round(Random.Range(-amp, amp)), Mathf.Round(1f * w), 0f) * px;   // 震えがだんだん強く
                    scale = new Vector3(1f - 0.03f * w, 1f + 0.08f * w, 1f);
                    if (Random.value < 0.12f * kq * w)   // 天井から小石がぱらぱら
                        SkillParticles.Burst(transform.position + new Vector3(Random.Range(-0.6f, 0.6f), 1.6f, 0f), new Color(0.55f, 0.5f, 0.44f, 0.9f), 1, 0.3f, 0.6f, 0.07f, 6f);
                }
                else
                {
                    float f = r < 0.07f ? r / 0.07f : Mathf.Exp(-(r - 0.07f) * 5f);                             // 天井へ突き上げる（伸び上がる）
                    offset.y = Mathf.Round(3f * f) * px;
                    scale = new Vector3(1f - 0.06f * f, 1f + 0.14f * f, 1f);
                }
                break;
            }
            case SkillPose.Command:
            {
                float r = RelT;
                if (r < 0f)
                {
                    Vector2 d = ToTargetDir;
                    offset = new Vector3(-Mathf.Round(d.x * 1f * w), Mathf.Round(1f * w), 0f) * px;              // 胸を張って息を吸う
                    scale = new Vector3(1f + 0.04f * WindK * w, 1f + 0.08f * WindK * w, 1f);
                }
                else
                {
                    float f = Mathf.Exp(-r * 4f);                                                               // 叫ぶ（頭が揺れる）
                    scale = new Vector3(1f + 0.05f * f, 1f - 0.03f * f, 1f);
                    if (head != null) head.renderer.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 50f) * 8f * f);
                }
                break;
            }
            case SkillPose.Quench:
            {
                float r = RelT;
                if (r < 0f) { offset.y = Mathf.Round(1f * w) * px; scale = new Vector3(1f, 1f + 0.05f * w, 1f); }
                else
                {
                    float f = r < 0.08f ? r / 0.08f : Mathf.Exp(-(r - 0.08f) * 4f);                             // 振り下ろして沈む
                    offset.y = -Mathf.Round(2f * f) * px;
                    scale = new Vector3(1f + 0.08f * f, 1f - 0.1f * f, 1f);
                }
                break;
            }
            case SkillPose.Dig:
            {
                float r = RelT;
                if (r < 0f)
                {
                    offset = new Vector3(Mathf.Round(Mathf.Sin(t * 22f) * 1f * w), -Mathf.Round(2f * w), 0f) * px;   // かがんで掘る
                    scale = new Vector3(1f + 0.1f * w, 1f - 0.14f * w, 1f);
                }
                else
                {
                    float f = r < 0.06f ? r / 0.06f : Mathf.Exp(-(r - 0.06f) * 5f);                             // 頭を突き上げる
                    offset.y = Mathf.Round(Mathf.Lerp(-2f * w, 2f, f)) * px;
                    scale = new Vector3(1f - 0.06f * f, 1f + 0.12f * f, 1f);
                }
                break;
            }
            case SkillPose.Fuse:
            {
                float r = RelT;
                if (r < 0f) { offset.y = -Mathf.Round(1f * w) * px; scale = new Vector3(1f + 0.03f * w, 1f - 0.05f * w, 1f); }   // 背を丸めて火を付ける
                else if (r < 0.15f) { float f = r / 0.15f; offset.y = Mathf.Round(2f * Mathf.Sin(f * Mathf.PI)) * px; scale = new Vector3(1f, 1f + 0.08f * Mathf.Sin(f * Mathf.PI), 1f); }   // 両手を上へ放る
                else { offset.y = -Mathf.Round(2f * w) * px; scale = new Vector3(1f + 0.08f * w, 1f - 0.14f * w, 1f); }          // 耳をふさいで縮む
                break;
            }
            case SkillPose.Drink:
            {
                float r = RelT; Vector2 d = ToTargetDir;
                float sx = Mathf.Sign(d.x + 0.0001f);
                if (r < 0f)
                {
                    offset = new Vector3(-Mathf.Round(sx * 1f * w), Mathf.Round(1f * w), 0f) * px;               // 反って持ち上げる
                    scale = new Vector3(1f, 1f + 0.06f * w, 1f);
                    if (head != null) head.renderer.transform.localRotation = Quaternion.Euler(0f, 0f, sx * 12f * Mathf.Clamp01(WindK / 0.5f) * w);
                }
                else if (r < 0.2f)
                {
                    offset = new Vector3(-Mathf.Round(sx * 2f), Mathf.Round(1f * w), 0f) * px;                  // ぐびっと（頭をもっと反らす）
                    if (head != null) head.renderer.transform.localRotation = Quaternion.Euler(0f, 0f, sx * 22f * w);
                }
                else
                {
                    float s2 = r - 0.2f, wob = Mathf.Sin(s2 * 12f) * Mathf.Exp(-s2 * 3f);                       // ぷはっと前かがみ・ふらっと揺れる
                    offset = new Vector3(Mathf.Round(sx * 1f + wob * 1.5f), -Mathf.Round(1f * w), 0f) * px;
                    scale = new Vector3(1f + 0.05f * w, 1f - 0.07f * w, 1f);
                    if (head != null) head.renderer.transform.localRotation = Quaternion.Euler(0f, 0f, -sx * 8f * w + wob * 6f);
                }
                break;
            }
            case SkillPose.Attack:
            {
                // ためる間は相手と反対へのけぞって縮み、振る瞬間に相手へ大きく乗り出して伸びる
                Vector2 toTarget = poseTarget - transform.position;
                Vector2 dir = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : Vector2.down;
                float sw = AttackSwing();
                float lean = sw >= 0f ? sw * 4f : sw * 2f;
                offset = new Vector3(Mathf.Round(dir.x * lean), Mathf.Round(dir.y * lean), 0f) * px;
                scale = sw < 0f ? new Vector3(1f + 0.06f * -sw, 1f - 0.1f * -sw, 1f) : new Vector3(1f + 0.08f * sw, 1f, 1f);
                if (head != null && sw > 0f)
                    head.renderer.transform.localPosition += new Vector3(Mathf.Round(dir.x * 2f * sw), Mathf.Round(dir.y * 2f * sw), 0f) * px;   // かみつく
                break;
            }
        }
        partsRoot.localPosition = offset;
        partsRoot.localScale = scale;
    }

    // ★ 2026-12-15 部品ごとの動き（しっぽ・脚・頭）。毎フレーム部品の位置は決め直されるので、ここで足す
    void ApplyPartMotion(float w)
    {
        float px = 1f / PixelsPerUnit, t = PoseTime, r = RelT, k = WindK;
        Vector2 d = ToTargetDir;
        foreach (Live l in live)
        {
            if (l.renderer == null) continue;
            Transform tr = l.renderer.transform;
            float side = l.part.offset.x < 0f ? -1f : 1f;
            switch (pose)
            {
                case SkillPose.Trick when l.part.role == Role.Tail && r < 0f:
                    tr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 13f) * 40f * w);               // しっぽを大きく振る
                    break;
                case SkillPose.Charge when l.part.role == Role.Head:
                    tr.localPosition += new Vector3(Mathf.Round(d.x * 2f * w), -Mathf.Round(2f * w), 0f) * px;   // 頭を下げて牙を前へ
                    break;
                case SkillPose.Charge when l.part.role == Role.LegFront:
                    tr.localPosition += new Vector3(0f, Mathf.Round(Mathf.Max(0f, Mathf.Sin(t * 16f + (side > 0f ? 0f : Mathf.PI))) * 3f * w), 0f) * px;   // 前脚で地面をかく
                    if (Random.value < 0.04f * w) SkillParticles.Burst(tr.position, new Color(0.55f, 0.45f, 0.3f, 0.8f), 2, 0.6f, 0.3f, 0.06f);
                    break;
                case SkillPose.Charge when l.part.role == Role.Tail:
                    tr.localRotation = Quaternion.Euler(0f, 0f, side * 30f * w);
                    break;
                case SkillPose.Howl when l.part.role == Role.Tail:
                    tr.localRotation = Quaternion.Euler(0f, 0f, side * 40f * w + Mathf.Sin(t * 20f) * 5f * w);   // しっぽを立てる
                    break;
                case SkillPose.RearUp when l.part.role == Role.LegFront:
                {
                    float rise = r < 0f ? Mathf.Clamp01(k / 0.4f) * w : Mathf.Clamp01(1f - r / 0.07f);
                    float len = l.renderer.sprite != null ? l.renderer.sprite.bounds.size.y : 0.2f;
                    Quaternion rot = Quaternion.Euler(0f, 0f, side * 70f * rise);                              // 前脚を上げる（付け根を中心に外へ）
                    Vector3 top = tr.localPosition + tr.localRotation * new Vector3(0f, len, 0f);
                    tr.localRotation = rot;
                    tr.localPosition = top + new Vector3(0f, Mathf.Round(4f * rise) * px, 0f) + rot * new Vector3(0f, -len, 0f);
                    if (r >= 0f && r < 0.05f && Random.value < 0.5f) SkillParticles.Burst(tr.position + Vector3.down * 0.1f, new Color(0.55f, 0.45f, 0.3f, 0.9f), 4, 1.2f, 0.35f, 0.07f);
                    break;
                }
                case SkillPose.Gore when l.part.role == Role.Head:
                {
                    float kq = Mathf.Clamp01(t / poseDuration);
                    if (kq < 0.65f) tr.localPosition += new Vector3(Mathf.Round(d.x * 2f * w), -Mathf.Round(3f * w), 0f) * px;   // 頭を下げて角を前へ
                    else { float u = (kq - 0.65f) / 0.35f; tr.localPosition += new Vector3(0f, Mathf.Round(Mathf.Sin(u * Mathf.PI) * 4f), 0f) * px; tr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(u * Mathf.PI) * 12f * -Mathf.Sign(d.x + 0.0001f)); }
                    break;
                }
                case SkillPose.Gore when l.part.role == Role.LegFront && t / poseDuration < 0.65f:
                    tr.localPosition += new Vector3(0f, Mathf.Round(Mathf.Max(0f, Mathf.Sin(t * 16f + (side > 0f ? 0f : Mathf.PI))) * 3f * w), 0f) * px;
                    if (Random.value < 0.04f * w) SkillParticles.Burst(tr.position, new Color(0.55f, 0.45f, 0.3f, 0.8f), 2, 0.6f, 0.3f, 0.06f);
                    break;
                case SkillPose.Graze when l.part.role == Role.Head:
                    if (r < 0f) tr.localPosition += new Vector3(Mathf.Round(d.x * 1f * w), -Mathf.Round(4f * w), 0f) * px;      // 地面に鼻を寄せる
                    else
                    {
                        float up = Mathf.Clamp01(r / 0.1f);
                        tr.localPosition += new Vector3(0f, Mathf.Round(Mathf.Lerp(-4f, 3f, up) * w), 0f) * px;
                        if (r < 0.05f && Random.value < 0.6f) SkillParticles.Burst(l.renderer.bounds.center + Vector3.up * 0.15f, new Color(0.7f, 1f, 0.6f, 0.9f), 4, 1f, 0.4f, 0.06f);   // 角が光る
                    }
                    break;
                case SkillPose.Dig when l.part.role == Role.LegFront && r < 0f:   // ★ 2026-12-23 土竜：前足で交互に地面を掘る（土が跳ねる）
                    tr.localPosition += new Vector3(0f, Mathf.Round(Mathf.Max(0f, Mathf.Sin(t * 20f + (side > 0f ? 0f : Mathf.PI))) * 2f * w), 0f) * px;
                    if (Random.value < 0.06f * w) SkillParticles.Burst(tr.position, new Color(0.5f, 0.38f, 0.26f, 0.9f), 2, 1.2f, 0.35f, 0.07f, 5f);
                    break;
                case SkillPose.Dig when l.part.role == Role.Head:
                    if (r < 0f) tr.localPosition += new Vector3(Mathf.Round(d.x * 1f * w), -Mathf.Round(2f * w), 0f) * px;   // 頭を地面へ
                    else { float f = r < 0.06f ? r / 0.06f : Mathf.Exp(-(r - 0.06f) * 5f); tr.localPosition += new Vector3(0f, Mathf.Round(3f * f), 0f) * px; }   // 突き上げる
                    break;
                case SkillPose.RearUp when l.part.role == Role.Head && r < 0f:
                    tr.localPosition += new Vector3(0f, Mathf.Round(2f * Mathf.Clamp01(k / 0.4f) * w), 0f) * px;
                    break;
            }
        }
    }

    // 人の手を、モーションの位置へ（Raise・Point）
    bool PoseHands(Live right, Live left)
    {
        float w = PoseWeight();
        if (w <= 0f || (pose != SkillPose.Raise && pose != SkillPose.Point && pose != SkillPose.Attack
            && pose != SkillPose.Pray && pose != SkillPose.Whistle && pose != SkillPose.Awaken
            && pose != SkillPose.Seal && pose != SkillPose.Cradle && pose != SkillPose.Beckon && pose != SkillPose.Bind && pose != SkillPose.Kneel
            && pose != SkillPose.Slam && pose != SkillPose.Fuse && pose != SkillPose.Drink)) return false;
        // 体の絵は隠しているので、絵の大きさから位置を出す
        Bounds sb = body.sprite != null ? body.sprite.bounds : new Bounds(Vector3.zero, Vector3.one * 0.5f);
        Bounds b = new Bounds(body.transform.TransformPoint(sb.center),
            Vector3.Scale(sb.size, body.transform.lossyScale));
        Vector3 top = new Vector3(b.center.x, b.max.y, 0f);
        Vector3 chest = new Vector3(b.center.x, b.center.y + b.extents.y * 0.2f, 0f);
        if (pose == SkillPose.Slam || pose == SkillPose.Fuse || pose == SkillPose.Drink)
        {
            // ★ 2026-12-23 3 章の手
            float r = RelT;
            float sx = Mathf.Sign((poseTarget - chest).x + 0.0001f);
            Vector3 low = new Vector3(b.center.x, b.min.y + 0.04f, 0f);
            Vector3 mouth = top + new Vector3(sx * 0.06f, -0.14f, 0f);
            Vector3 rr = chest, ll = chest;
            switch (pose)
            {
                case SkillPose.Slam:     // 両手を地面へ向けて揺らす → 叩く
                {
                    float sway = Mathf.Sin(PoseTime * 9f) * 0.05f;
                    float hit = r < 0f ? 0f : Mathf.Clamp01(r / 0.06f);
                    Vector3 hover = low + new Vector3(sx * 0.18f + sway, 0.14f, 0f), ground = low + new Vector3(sx * 0.2f, -0.02f, 0f);
                    Vector3 h = Vector3.Lerp(hover, ground, hit);
                    rr = h + new Vector3(0.08f, 0f, 0f); ll = h - new Vector3(0.08f, 0f, 0f);
                    break;
                }
                case SkillPose.Fuse:     // 胸の前で寄せて火を付ける → 上へ放る → 耳をふさぐ
                {
                    if (r < 0f)
                    {
                        rr = chest + new Vector3(sx * 0.12f + 0.03f, 0.02f, 0f); ll = chest + new Vector3(sx * 0.12f - 0.03f, 0f, 0f);
                        if (Random.value < 0.35f * w) SkillParticles.Burst(chest + new Vector3(sx * 0.12f, 0.06f, 0f), new Color(1f, 0.75f, 0.3f, 1f), 1, 1.2f, 0.25f, 0.05f, 3f);
                    }
                    else if (r < 0.15f) { float f = r / 0.15f; rr = Vector3.Lerp(chest, top + new Vector3(0.25f, 0.3f, 0f), f); ll = Vector3.Lerp(chest, top + new Vector3(-0.25f, 0.3f, 0f), f); }
                    else { rr = top + new Vector3(0.14f, -0.1f, 0f); ll = top + new Vector3(-0.14f, -0.1f, 0f); }
                    break;
                }
                case SkillPose.Drink:    // 両手で口元へ持ち上げる → 飲み終えて下ろす
                {
                    float down = r < 0.2f ? 0f : Mathf.Clamp01((r - 0.2f) / 0.15f);
                    float lift = r < 0f ? Mathf.Clamp01(WindK / 0.4f) : 1f;
                    Vector3 hold = Vector3.Lerp(chest + new Vector3(sx * 0.1f, -0.06f, 0f), mouth + new Vector3(0f, r >= 0f ? 0.06f : 0f, 0f), lift);
                    hold = Vector3.Lerp(hold, chest + new Vector3(sx * 0.14f, -0.1f, 0f), down);
                    rr = hold + new Vector3(0.05f, 0f, 0f); ll = hold - new Vector3(0.05f, 0f, 0f);
                    break;
                }
            }
            if (right != null) handTargets[right] = rr;
            if (left != null) handTargets[left] = ll;
        }
        else if (pose == SkillPose.Seal || pose == SkillPose.Cradle || pose == SkillPose.Beckon || pose == SkillPose.Bind || pose == SkillPose.Kneel)
        {
            // ★ 2026-12-15 2 章の手
            float r = RelT;
            Vector2 dir = poseTarget - chest; dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.down;
            float sx = dir.x >= 0f ? 1f : -1f;
            Vector3 rr = chest, ll = chest;
            switch (pose)
            {
                case SkillPose.Seal:     // 片手を顔の前に立てる
                    rr = top + new Vector3(sx * 0.08f, -0.12f, 0f); ll = chest + new Vector3(-sx * 0.12f, -0.05f, 0f);
                    if (sx < 0f) { Vector3 tmp = rr; rr = ll; ll = tmp; }
                    break;
                case SkillPose.Cradle:   // 胸の前で包む → ふわっと広げる
                {
                    float up = r < 0f ? 0f : Mathf.Clamp01(r / 0.15f);
                    rr = Vector3.Lerp(chest + new Vector3(0.05f, -0.08f, 0f), chest + new Vector3(0.38f, 0.05f, 0f), up);
                    ll = Vector3.Lerp(chest + new Vector3(-0.05f, -0.08f, 0f), chest + new Vector3(-0.38f, 0.05f, 0f), up);
                    break;
                }
                case SkillPose.Beckon:   // 片腕を天へ → 相手へ振り下ろす
                {
                    float k2 = r < 0f ? 0f : Mathf.Clamp01(r / 0.1f);
                    Vector3 up = top + new Vector3(sx * 0.12f, 0.32f, 0f), point = chest + (Vector3)(dir * 0.7f);
                    Vector3 arm = Vector3.Lerp(up, point, k2), rest = chest + new Vector3(-sx * 0.1f, -0.05f, 0f);
                    rr = sx > 0f ? arm : rest; ll = sx > 0f ? rest : arm;
                    break;
                }
                case SkillPose.Bind:     // 両手を前へ → 手前へ引く
                {
                    float back = r < 0f ? 0f : Mathf.Clamp01(r / 0.12f);
                    float reach = Mathf.Lerp(0.6f, 0.15f, back);
                    Vector3 perp = new Vector3(-dir.y, dir.x, 0f) * 0.07f;
                    rr = chest + (Vector3)(dir * reach) + perp; ll = chest + (Vector3)(dir * reach) - perp;
                    if (r < 0f && Random.value < 0.15f * w) SkillParticles.Burst(rr, new Color(1f, 0.95f, 0.6f, 0.9f), 1, 0.4f, 0.3f, 0.05f);
                    break;
                }
                case SkillPose.Kneel:    // 手を組む → 立ち上がって両手を広げる
                {
                    float up = r < 0f ? 0f : Mathf.Clamp01(r / 0.12f);
                    rr = Vector3.Lerp(chest + new Vector3(0.03f, 0f, 0f), top + new Vector3(0.38f, 0.15f, 0f), up);
                    ll = Vector3.Lerp(chest + new Vector3(-0.03f, 0f, 0f), top + new Vector3(-0.38f, 0.15f, 0f), up);
                    break;
                }
            }
            if (right != null) handTargets[right] = rr;
            if (left != null) handTargets[left] = ll;
        }
        else if (pose == SkillPose.Pray || pose == SkillPose.Whistle || pose == SkillPose.Awaken)
        {
            // ★ 2026-12-15 祈る（胸の前で組む → 天へ開く）・笛（口元へ）・目覚め（胸を押さえる → 大きく広げる）
            float r = RelT;
            Vector3 mouth = top + new Vector3(0f, -0.16f, 0f);
            Vector3 rr, ll;
            if (pose == SkillPose.Pray)
            {
                float up = r < 0f ? 0f : Mathf.Clamp01(r / 0.12f);
                rr = Vector3.Lerp(chest + new Vector3(0.03f, 0.02f, 0f), top + new Vector3(0.3f, 0.25f, 0f), up);
                ll = Vector3.Lerp(chest + new Vector3(-0.03f, 0.02f, 0f), top + new Vector3(-0.3f, 0.25f, 0f), up);
            }
            else if (pose == SkillPose.Whistle)
            {
                float sx = Mathf.Sign((poseTarget - chest).x + 0.0001f);
                rr = mouth + new Vector3(sx * 0.1f + 0.03f, 0f, 0f);
                ll = mouth + new Vector3(sx * 0.1f - 0.03f, -0.03f, 0f);
            }
            else
            {
                float up = r < 0f ? 0f : Mathf.Clamp01(r / 0.08f) * Mathf.Clamp01(1f - (r - 0.35f) / 0.2f);
                rr = Vector3.Lerp(chest + new Vector3(0.04f, 0f, 0f), top + new Vector3(0.42f, 0.05f, 0f), up);
                ll = Vector3.Lerp(chest + new Vector3(-0.02f, -0.04f, 0f), top + new Vector3(-0.42f, 0.05f, 0f), up);
            }
            if (right != null) handTargets[right] = rr;
            if (left != null) handTargets[left] = ll;
        }
        else if (pose == SkillPose.Raise)
        {
            float wave = Mathf.Sin(PoseTime * 10f) * 0.04f;
            if (right != null) handTargets[right] = top + new Vector3(0.28f, 0.2f + wave, 0f);
            if (left != null) handTargets[left] = top + new Vector3(-0.28f, 0.2f - wave, 0f);
        }
        else
        {
            Vector2 dir = poseTarget - chest;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.down;
            Live pointer = dir.x >= 0f ? right : left;
            Live other = pointer == right ? left : right;
            // 攻撃：ためる間は手を引き、振る瞬間に相手へ伸ばす
            float reachK = pose == SkillPose.Attack ? Mathf.Lerp(0.2f, 0.85f, (AttackSwing() + 1f) * 0.5f) : 0.7f;
            if (pointer != null) handTargets[pointer] = chest + (Vector3)(dir * reachK);
            if (other != null) handTargets[other] = chest + new Vector3(dir.x >= 0f ? -0.1f : 0.1f, -0.05f, 0f);
        }
        return true;
    }

    void Awake()
    {
        if (body != null && variants.Count > 0)
        {
            Variant v = variants[Random.Range(0, variants.Count)];
            parts = v.parts;
            body.sprite = v.assembled;
            Vector3 lp = body.transform.localPosition;
            body.transform.localPosition = new Vector3(lp.x, -v.height / 2f / PixelsPerUnit, lp.z);
            EnemyVisualController ev = GetComponent<EnemyVisualController>();
            if (ev != null)
            {
                ev.overrideEyeAnchor = true;
                ev.eyeAnchor = v.eye;
            }
        }
        if (body == null || parts.Count == 0) return;
        seed = Random.value * 100f;

        partsRoot = new GameObject("Parts").transform;
        partsRoot.SetParent(body.transform, false);
        // 部品をまとめて1体として前後を決める（ほかの敵とは足元の高さで、部品どうしは order で）
        SortingGroup group = partsRoot.gameObject.AddComponent<SortingGroup>();
        group.sortingLayerID = RenderLayers.Get(body);
        group.sortingOrder = body.sortingOrder;

        foreach (Part p in parts)
        {
            if (p.sprite == null) continue;
            GameObject obj = new GameObject(p.name);
            obj.transform.SetParent(partsRoot, false);
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = p.sprite;
            RenderLayers.Set(sr, RenderLayers.Get(body));
            sr.sortingOrder = p.order;
            Live l = new Live { part = p, renderer = sr, rest = (Vector3)(p.offset / PixelsPerUnit) };
            obj.transform.localPosition = l.rest;
            if (p.scale > 0f && !Mathf.Approximately(p.scale, 1f)) obj.transform.localScale = Vector3.one * p.scale;
            live.Add(l);
            if (p.role == Role.Head && head == null) head = l;
            if (p.role == Role.LegFront || p.role == Role.LegHind) isAnimal = true;
            if (p.role == Role.Wing) isBird = true;
            if (p.role == Role.WingTip) { isBird = true; jointedBird = true; }
            if (p.role == Role.Head) headY = p.offset.y;
            if (p.role == Role.Body) bodyY = p.offset.y;
            if (p.role == Role.Ear) isHopper = true;
            if (p.role == Role.Hang && p.light && hangLight.a > 0f) CreateGlow(sr);
        }

        body.enabled = false;
        lastPosition = transform.position;
    }

    void Start()
    {
        visual = GetComponent<EnemyVisualController>();
        EnemyController ec = GetComponent<EnemyController>();
        masterSword = ec != null && ec.profile != null && ec.profile.swordStyle == BossSwordStyle.Master;
    }

    // ★ 2026-12-08 剣の達人（村長）：片手の剣も両手で中段に構える
    [System.NonSerialized] public bool masterSword;
    Grip GripOf(WeaponData data, SpriteRenderer sr)
    {
        Grip g = GripFor(data, sr);
        return masterSword && g == Grip.OneHand && data != null && data.moveType == WeaponMoveType.Melee ? Grip.TwoHand : g;
    }

    void LateUpdate()
    {
        if (partsRoot == null) return;
        float dt = actActive && !actScaled ? Time.unscaledDeltaTime : Time.deltaTime;   // ★ 2026-12-08 芝居は止めた時間の中でも動く
        if (dt <= 0f) return;

        // 動いた速さ（なめらかに）
        Vector3 delta = transform.position - lastPosition;
        lastPosition = transform.position;
        velocity = Vector2.Lerp(velocity, (Vector2)delta / dt, 1f - Mathf.Exp(-6f * dt));

        // 攻撃を受けた（白く光り始めた）瞬間に、ばらける
        float flash = visual != null ? visual.FlashAmount : 0f;
        if (flash > lastFlash + 0.2f) spread = 1f;
        lastFlash = flash;
        spread = Mathf.MoveTowards(spread, 0f, dt * 4f);

        if (playerTransform == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }
        UpdateHands(dt, playerTransform != null ? playerTransform.position : transform.position + Vector3.down);
        if (isAnimal) UpdateGait(dt);
        if (jointedBird) UpdateBirdPhase(dt);
        if (isHopper) UpdateHop(dt);

        float t = Time.time + seed;
        Vector3 headOffset = Vector3.zero;
        for (int i = 0; i < live.Count; i++)
        {
            Live l = live[i];
            if (l.renderer == null) continue;
            Role role = l.part.role;

            // 浮く：部品ごとに少しずつずらす
            float phase = l.part.order * 0.55f + i * 0.3f;
            float bob = bobAmount * RoleBob(role) * Mathf.Sin((t * bobSpeed) * Mathf.PI * 2f - phase);
            float sway = RoleSway(role) * Mathf.Sin(t * bobSpeed * Mathf.PI + i * 1.7f);

            // 動いた方と逆へ、遅れて付いてくる
            Vector2 lag = -velocity * moveLag * RoleLag(role);
            lag = Vector2.ClampMagnitude(lag, 3f);

            // 攻撃を受けた：体の中心から外へばらける
            Vector2 away = (Vector2)l.rest * PixelsPerUnit - new Vector2(0f, 20f);
            Vector2 burst = away.sqrMagnitude > 0.01f ? away.normalized * hitSpread * spread * RoleSpread(role) : Vector2.zero;

            Vector2 px = new Vector2(sway, bob) + lag + burst;
            // ドットの位置をそろえる
            px.x = Mathf.Round(px.x);
            px.y = Mathf.Round(px.y);
            Vector3 offset = (Vector3)(px / PixelsPerUnit);
            Vector3 goal = l.rest + offset;

            // ★ 鳥：宙に浮いて羽ばたく／うさぎ：跳ねる
            if (isBird)
            {
                BirdPose(l, goal - (Vector3)(new Vector2(sway, bob) / PixelsPerUnit), t);
                continue;
            }
            if (isHopper)
            {
                HopPose(l, goal - (Vector3)(new Vector2(sway, bob) / PixelsPerUnit), t);
                continue;
            }

            // ★ 動物：浮かずに、地面を歩く（脚を交互に上げる・胴が揺れる・頭がうなずく・尻尾を振る）
            if (isAnimal)
            {
                AnimalPose(l, goal - (Vector3)(new Vector2(sway, bob) / PixelsPerUnit), t);
                continue;
            }

            // 腕（上腕・手）は、あとでまとめて動かす（上腕の先＝ひじに手を付けるため）
            if (role == Role.Hand || role == Role.Arm)
            {
                limbGoal[l] = goal;
                continue;
            }
            l.renderer.transform.localPosition = goal;
            if (l == head) headOffset = offset;
        }
        UpdateLimbs(dt);

        // ★ スキルのモーション（まとまり全体・頭）
        float poseW = PoseWeight();
        if (actActive)   // ★ 2026-12-08 登場の芝居
        {
            partsRoot.localPosition = actRootOffset;
            partsRoot.localScale = actRootScale;
            if (head != null) head.renderer.transform.localRotation = Quaternion.Euler(0f, 0f, actHeadAngle);
        }
        else if (poseW > 0f) { ApplyPose(poseW); ApplyPartMotion(poseW); }
        else if (partsRoot.localPosition != Vector3.zero || partsRoot.localScale != Vector3.one)
        {
            partsRoot.localPosition = Vector3.zero;
            partsRoot.localScale = Vector3.one;
            if (head != null) head.renderer.transform.localRotation = Quaternion.identity;
        }
        // ★ 2026-12-09 放つ瞬間の振りと戻り（ポーズの上に足す）
        if (!actActive && releaseStart >= 0f)
        {
            float rt = Time.time - releaseStart;
            if (rt < 0.45f) ApplyRelease(rt); else releaseStart = -1f;
        }
        // ★ 2026-12-15 戦闘中の体の動き（跳ぶ・片膝など）を上に足す
        if (!actActive && moveActive)
        {
            partsRoot.localPosition += partsRoot.parent != null ? partsRoot.parent.InverseTransformVector(moveOffset) : moveOffset;
            partsRoot.localScale = Vector3.Scale(partsRoot.localScale, moveScale);
            partsRoot.localRotation = Quaternion.Euler(0f, 0f, moveTilt);
            if (head != null && (moveHeadAngle != 0f || moveHeadWas)) { head.renderer.transform.localRotation = Quaternion.Euler(0f, 0f, moveHeadAngle); moveHeadWas = moveHeadAngle != 0f; }
            moveWasActive = true;
        }
        else if (moveWasActive)
        {
            moveWasActive = false;
            partsRoot.localRotation = Quaternion.identity;
            if (moveHeadWas && head != null) { head.renderer.transform.localRotation = Quaternion.identity; moveHeadWas = false; }
        }
        // ★ 2026-11-14 プレイヤーが羽隠れで見えない間：きょろきょろ首を振る（§4-9。文字の「？」はやめた）
        if (poseW <= 0f && head != null && SkillStatus.PlayerHidden && visual != null)
            head.renderer.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 7f) * 12f);

        FollowEyes(headOffset);
        UpdateGlows(t);
    }

    // 赤い目は体の絵に付いているので、兜の揺れに合わせて動かす
    void FollowEyes(Vector3 headOffset)
    {
        if (visual == null) return;
        IReadOnlyList<SpriteRenderer> eyes = visual.Eyes;
        if (eyes.Count != eyeRest.Count)
        {
            eyeRest.Clear();
            foreach (SpriteRenderer e in eyes) eyeRest.Add(e != null ? e.transform.localPosition : Vector3.zero);
        }
        // ★ 2026-12-15 目が頭からずれる（開発者「赤い目がズレる時ある。頭の位置に赤い目が出るように」）：
        //   前は体の揺れの分（headOffset）しか足しておらず、スキルの構え（体全体の伸び縮み・頭を下げる・振り上げる・跳ぶ・回る）と
        //   動物の頭の動きが目に入っていなかった。今は「頭の部品が今いる所・向き・まとまりの大きさ」から目の位置を出す
        Live anchor = head ?? live.Find(l => l.part.role == Role.Body);
        if (anchor == null || anchor.renderer == null || partsRoot == null || body == null)
        {
            for (int i = 0; i < eyes.Count; i++)
                if (eyes[i] != null) eyes[i].transform.localPosition = eyeRest[i] + headOffset;
            return;
        }
        Transform at = anchor.renderer.transform;
        Vector3 restWorld = body.transform.TransformPoint(anchor.rest);
        Vector3 scale = partsRoot.localScale;
        for (int i = 0; i < eyes.Count; i++)
        {
            SpriteRenderer e = eyes[i];
            if (e == null) continue;
            Transform par = e.transform.parent;
            Vector3 eyeRestWorld = par != null ? par.TransformPoint(eyeRest[i]) : eyeRest[i];
            Vector3 rel = Vector3.Scale(eyeRestWorld - restWorld, scale);
            Vector3 world = at.position + at.rotation * rel;
            Vector3 local = par != null ? par.InverseTransformPoint(world) : world;
            local.z = eyeRest[i].z;
            e.transform.localPosition = local;   // 目の大きさは EnemyVisualController が決めた物のまま（ここでは変えない）
        }
    }

    // 倒れた時：動かすのをやめて、部品を渡す（EnemyDeathEffect が破片として飛び散らせる）
    public List<SpriteRenderer> DetachForDeath()
    {
        if (visual != null)
        {
            IReadOnlyList<SpriteRenderer> eyes = visual.Eyes;
            for (int i = 0; i < eyes.Count && i < eyeRest.Count; i++)
                if (eyes[i] != null) eyes[i].transform.localPosition = eyeRest[i];
        }
        // 灯りは消す（倒れたら火も消える）
        foreach (SpriteRenderer g in glows) if (g != null) Destroy(g.gameObject);
        glows.Clear();

        // ★ 持っていた武器を、部品のまとまり（SortingGroup）の外へ戻す。
        //   まとまりの中のまま落とすと、あとで描く順番を変えた時（奪った武器が光って吸い寄せられる時）に
        //   「Invalid SortingGroup index set in Renderer」になる
        if (visual != null)
        {
            for (int i = 0; i < visual.HeldWeaponCount; i++)
            {
                SpriteRenderer held = visual.GetHeldWeaponRenderer(i);
                if (held == null || held.transform.parent != partsRoot) continue;
                held.transform.SetParent(transform, true);
                held.sortingOrder = (body != null ? body.sortingOrder : 0) + 2;
            }
        }

        List<SpriteRenderer> result = new List<SpriteRenderer>();
        DetachedRoles.Clear();
        foreach (Live l in live)
        {
            if (l.renderer == null) continue;
            result.Add(l.renderer);
            DetachedRoles[l.renderer] = l.part.role;
        }
        live.Clear();
        enabled = false;
        return result;
    }

    // ★ 2026-11-13 DetachForDeath で外した部品の役割（ボスの倒れ方が「腕→頭→胴」の順に外すのに使う）
    public readonly Dictionary<SpriteRenderer, Role> DetachedRoles = new Dictionary<SpriteRenderer, Role>();

    // ━━━ 武器の持ち方 ━━━
    public enum Grip { OneHand, TwoHand, Bow, Shield, Book }

    public static Grip GripFor(WeaponData data, SpriteRenderer sr)
    {
        if (data == null) return Grip.OneHand;
        // ★ 盾（防御の近接・押し出し）：体の前に立てて、片手で裏から持つ（2026-10-23）
        if (data.weaponType == WeaponType.Defense && data.moveType == WeaponMoveType.Melee && data.meleeMotion == MeleeMotion.Bash)
            return Grip.Shield;
        if (data.moveType == WeaponMoveType.Ranged && data.rangedMotion == RangedMotion.Draw) return Grip.Bow;
        // ★ 2026-10-26：本（念じる武器）は、まっすぐ立てて体の前に開いて持つ（相手の方へ回さない）
        if (data.moveType == WeaponMoveType.Ranged && data.rangedMotion == RangedMotion.Cast) return Grip.Book;
        if (data.moveType == WeaponMoveType.Melee && (data.meleeMotion == MeleeMotion.Thrust || data.meleeMotion == MeleeMotion.Smash || data.meleeMotion == MeleeMotion.Sweep))
            return Grip.TwoHand;
        // 投げる武器でも、細長い物（鍬・手斧・槍）は両手で構える
        if (sr != null && sr.sprite != null)
        {
            Vector2 s = sr.sprite.bounds.size;
            if (Mathf.Max(s.x, s.y) > Mathf.Min(s.x, s.y) * 1.8f && data.moveType == WeaponMoveType.Ranged
                && (data.rangedMotion == RangedMotion.Throw || data.rangedMotion == RangedMotion.Sling
                    || (data.rangedMotion == RangedMotion.Recoil && data.weaponType == WeaponType.Defense))) return Grip.TwoHand;   // ★ 2026-11-12 投石器（反動の構え）も両手
        }
        return Grip.OneHand;
    }

    [Header("=== 武器の構え ===")]
    [Tooltip("武器を構える位置（胴の中心から、ドット。右・上がプラス）")]
    public Vector2 holdOffset = new Vector2(1f, -3f);
    [Tooltip("両手が持ち手へ付いていく速さ")]
    public float handFollow = 25f;
    [Tooltip("腕をひじで分けた絵（二の腕＝Arm・前腕＋こぶし＝Hand）。ひじを外へ曲げて持ち手へ届かせる（ボス。部品の取り込みが入れる）")]
    public bool elbow;
    [Tooltip("持っている武器を描く順番（胴より手前、手甲より奥にすると、握って見える）")]
    public int heldWeaponOrder = 5;

    // ━━━ ★ 2026-12-08 ボスの登場の芝居（BossEntranceAct が毎フレーム決める。止めた時間の中でも動く）━━━
    [System.NonSerialized] public bool actActive;
    [System.NonSerialized] public bool actScaled;
    [System.NonSerialized] public float actBowPull = -1f;
    // ★ 2026-12-15 戦闘中の動き（BossMovement）が武器の位置と向きを決める（守り人：肩に担ぐ・地面に食い込んだ剣）。手は持ち手へ付いていく
    [System.NonSerialized] public bool pinWeapon;
    [System.NonSerialized] public Vector3 pinWeaponPos;
    [System.NonSerialized] public float pinWeaponAngle;           // ★ 2026-12-15 芝居が弓の弦を引く量（0〜1。-1 なら攻撃の引き）                   // ★ 2026-12-15 ふつうの時間で動く芝居（スキルの構え）
    [System.NonSerialized] public Vector3 actRootOffset;            // 部品のまとまりのずれ（ローカル）
    [System.NonSerialized] public Vector3 actRootScale = Vector3.one;
    [System.NonSerialized] public float actHeadAngle;
    [System.NonSerialized] public bool actWeapon;                   // 武器の位置と向きを芝居が決める（手は持ち手へ付いていく）
    [System.NonSerialized] public Vector3 actWeaponPos;
    [System.NonSerialized] public float actWeaponAngle;
    [System.NonSerialized] public bool actHands;                    // 手を芝居が決める
    [System.NonSerialized] public Vector3 actRightHand, actLeftHand;

    // ━━━ ★ 2026-12-15 戦闘中の体の動き（ボスの跳ぶ・着地・片膝・肩で息 など。BossMovement が毎フレーム決める）━━━
    //   スキルのポーズの上に足す：まとまりのずれ（ワールド）・大きさ（掛ける）・傾き（度）
    [System.NonSerialized] public bool moveActive;
    [System.NonSerialized] public Vector3 moveOffset;
    [System.NonSerialized] public Vector3 moveScale = Vector3.one;
    [System.NonSerialized] public float moveTilt;
    [System.NonSerialized] public float moveBowPull = -1f;   // ★ 2026-12-25 片膝で狙う間の弓の引き（0〜1。-1 で使わない）。コードで描く敵が読む
    [System.NonSerialized] public float moveHeadAngle;   // ★ 2026-12-23 戦闘中に頭だけ向ける（鍛冶の名工が倒れた弟子を見る）
    bool moveWasActive, moveHeadWas;

    // 武器の絵の先を dirDeg（度。0＝右）へ向ける時の回転（縦長の絵は -90）
    public static float WeaponAngleFor(SpriteRenderer sr, float dirDeg)
    {
        bool tall = sr == null || sr.sprite == null || sr.sprite.bounds.size.y >= sr.sprite.bounds.size.x;
        return tall ? dirDeg - 90f : dirDeg;
    }

    // 体の絵の大きさ（ワールド。部品のずれは入らない）
    // ★ 2026-12-23 頭の絵（からくりの番兵の覗き穴の光を頭に付ける）。頭が無ければ null
    public SpriteRenderer HeadRenderer => head != null ? head.renderer : null;

    public Bounds BodyBounds
    {
        get
        {
            Bounds sb = body != null && body.sprite != null ? body.sprite.bounds : new Bounds(Vector3.zero, Vector3.one * 0.5f);
            Transform bt = body != null ? body.transform : transform;
            return new Bounds(bt.TransformPoint(sb.center), Vector3.Scale(sb.size, bt.lossyScale));
        }
    }

    // 構えた時の武器の位置と向き（待機中。攻撃中は EnemyVisualController の動きに任せる）
    public bool TryGetWeaponPose(SpriteRenderer sr, WeaponData data, Vector3 target, out Vector3 position, out float angle)
    {
        if (actActive && actWeapon && sr != null) { position = actWeaponPos; angle = actWeaponAngle; return true; }
        if (pinWeapon && sr != null) { position = pinWeaponPos; angle = pinWeaponAngle; return true; }
        bool ok = DefaultWeaponPose(sr, data, target, out position, out angle);
        // ★ 2026-12-15 号令：剣を天へ掲げ、放つ瞬間に相手へ振り下ろして指す
        // ★ 2026-12-15 矢雨：弓を空へ向ける。大樹の怒り：杖を地面へ突き立てる
        if (ok && (pose == SkillPose.Volley || pose == SkillPose.Plant))
        {
            float pw = PoseWeight();
            if (pw > 0f)
            {
                Vector3 p2; float a2;
                if (pose == SkillPose.Volley)
                {
                    float rise = Mathf.Clamp01(WindK / 0.3f);
                    DefaultWeaponPose(sr, data, transform.position + Vector3.up * 6f + (target - transform.position) * 0.15f, out p2, out a2);
                    p2 += Vector3.up * 0.06f;
                    position = Vector3.Lerp(position, p2, pw * rise); angle = Mathf.LerpAngle(angle, a2, pw * rise);
                }
                else
                {
                    Bounds bb = BodyBounds; Vector2 dd = ToTargetDir;
                    float down = Mathf.Clamp01(WindK / 0.25f);
                    p2 = new Vector3(bb.center.x + Mathf.Sign(dd.x + 0.0001f) * 0.18f, bb.min.y + 0.12f, 0f);
                    a2 = WeaponAngleFor(sr, -90f);
                    if (RelT >= 0f) p2 += Vector3.down * 0.05f * Mathf.Exp(-RelT * 8f);
                    position = Vector3.Lerp(position, p2, pw * down); angle = Mathf.LerpAngle(angle, a2, pw * down);
                }
            }
        }
        // ★ 2026-12-23 3 章のボス：大落盤（天井へ突き上げる）・焼き入れ（胸の前で赤く光る → 振り下ろす）
        if (ok && (pose == SkillPose.Heave || pose == SkillPose.Quench))
        {
            float pw = PoseWeight();
            if (pw > 0f)
            {
                Bounds bb = BodyBounds; Vector2 dd = ToTargetDir; float sx = Mathf.Sign(dd.x + 0.0001f);
                float r = RelT, up = WeaponAngleFor(sr, 90f);
                Vector3 p2; float a2;
                if (pose == SkillPose.Heave)
                {
                    float rise = Mathf.Clamp01(WindK / 0.35f);
                    Vector3 topP = new Vector3(bb.center.x + sx * 0.06f, bb.max.y + 0.25f, 0f);
                    p2 = Vector3.Lerp(position, topP, rise) + (Vector3)(Random.insideUnitCircle * 0.015f * WindK * (r < 0f ? 1f : 0f));
                    a2 = Mathf.LerpAngle(angle, up, rise);
                    if (r >= 0f) p2 += Vector3.up * 0.18f * (r < 0.07f ? r / 0.07f : Mathf.Exp(-(r - 0.07f) * 5f));   // 突き上げる
                }
                else
                {
                    float rise = Mathf.Clamp01(WindK / 0.3f);
                    Vector3 chestP = new Vector3(bb.center.x + sx * 0.2f, bb.center.y + bb.extents.y * 0.45f, 0f);
                    p2 = Vector3.Lerp(position, chestP, rise); a2 = Mathf.LerpAngle(angle, up, rise);
                    if (r < 0f && Random.value < 0.25f * rise) SkillParticles.Burst(chestP + Vector3.up * 0.15f, new Color(1f, 0.45f, 0.2f, 0.9f), 1, 0.6f, 0.3f, 0.06f, -1f);   // 赤く光る
                    if (r >= 0f)
                    {
                        float k = Mathf.Clamp01(r / 0.08f);
                        p2 = Vector3.Lerp(chestP, new Vector3(bb.center.x + sx * 0.3f, bb.min.y + 0.05f, 0f), k);
                        a2 = Mathf.LerpAngle(up, WeaponAngleFor(sr, -90f), k);
                        if (r > 0.06f && r < 0.4f && Random.value < 0.4f) SkillParticles.Burst(p2, new Color(0.92f, 0.92f, 0.95f, 0.6f), 1, 0.5f, 0.7f, 0.12f, -1.5f);   // じゅっと湯気
                    }
                }
                position = Vector3.Lerp(position, p2, pw); angle = Mathf.LerpAngle(angle, a2, pw);
            }
        }
        float w = pose == SkillPose.Rally || pose == SkillPose.Command ? PoseWeight() : 0f;
        if (ok && w > 0f)
        {
            Bounds b = BodyBounds;
            Vector3 topP = new Vector3(b.center.x + 0.08f, b.max.y + 0.22f, 0f);
            if (pose == SkillPose.Command)   // ★ 2026-12-23 王の号令：天へではなく胸の前に立てる
                topP = new Vector3(b.center.x + Mathf.Sign(ToTargetDir.x + 0.0001f) * 0.16f, b.center.y + b.extents.y * 0.35f, 0f);
            float r = RelT, upAng = WeaponAngleFor(sr, 90f);
            Vector3 p; float a;
            if (r < 0f) { float rise = Mathf.Clamp01(WindK / 0.35f); p = Vector3.Lerp(position, topP, rise); a = Mathf.LerpAngle(angle, upAng, rise); }
            else
            {
                Vector2 dd = ToTargetDir;
                float k = Mathf.Clamp01(r / 0.1f);
                Vector3 pointP = b.center + (Vector3)(dd * 0.35f);
                p = Vector3.Lerp(topP, pointP, k);
                a = Mathf.LerpAngle(upAng, WeaponAngleFor(sr, Mathf.Atan2(dd.y, dd.x) * Mathf.Rad2Deg), k);
            }
            position = Vector3.Lerp(position, p, w);
            angle = Mathf.LerpAngle(angle, a, w);
        }
        return ok;
    }

    // 芝居が無い時の構え（芝居の終わりに、ここへ戻す）
    public bool DefaultWeaponPose(SpriteRenderer sr, WeaponData data, Vector3 target, out Vector3 position, out float angle)
    {
        position = Vector3.zero;
        angle = 0f;
        Live torso = live.Find(l => l.part.role == Role.Body);
        if (sr == null || sr.sprite == null || torso == null || torso.renderer == null) return false;

        Vector3 hold = torso.renderer.bounds.center + (Vector3)(holdOffset / PixelsPerUnit);
        Vector2 aim = target - hold;
        aim = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down;
        float theta = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
        Vector2 size = sr.sprite.bounds.size;
        bool tall = size.y >= size.x;
        float half = Mathf.Max(size.x, size.y) * 0.5f * Mathf.Abs(sr.transform.lossyScale.y);

        switch (GripOf(data, sr))
        {
            case Grip.Bow:
                // 弓は、弦を体の側に、弓を相手に向けて立てる（絵の向きの都合で 180度回す）
                angle = (tall ? theta : theta + 90f) + 180f;
                position = hold + (Vector3)(aim * 0.12f);
                break;
            case Grip.Shield:
            {
                // 盾は、まっすぐ立てて、相手の側の体の横・少し前に構える（胴を隠しすぎない）
                float sideX = aim.x >= 0f ? 1f : -1f;
                angle = tall ? 0f : 90f;
                position = hold + new Vector3(sideX * 0.2f, -0.04f, 0f) + (Vector3)(aim * 0.08f);
                break;
            }
            case Grip.Book:
            {
                // 本は立てたまま、体の前（相手の側へ少し）に。ゆっくり上下に揺れる
                float sideX = aim.x >= 0f ? 1f : -1f;
                angle = Mathf.Sin(Time.time * 1.6f) * 4f;
                position = hold + new Vector3(sideX * 0.18f, 0.06f + Mathf.Sin(Time.time * 2.2f) * 0.02f, 0f) + (Vector3)(aim * 0.1f);
                break;
            }
            case Grip.TwoHand:
                // 長い武器は、先を相手に向けて、柄の後ろ寄りを体の前で握る
                angle = tall ? theta - 90f : theta;
                position = hold + (Vector3)(aim * half * 0.35f);
                break;
            default:
                angle = tall ? theta - 90f : theta;
                position = hold + (Vector3)(aim * half * 0.45f) + new Vector3(2f / PixelsPerUnit, 0f, 0f);
                break;
        }
        return true;
    }

    // 武器の上の点（ワールド座標）。along：柄の後ろ（-1）〜先（+1）、across：横
    static Vector3 PointOnWeapon(SpriteRenderer sr, float along, float across = 0f)
    {
        Vector2 ext = sr.sprite.bounds.extents;
        Vector3 local = ext.y >= ext.x
            ? new Vector3(ext.x * across, ext.y * along, 0f)
            : new Vector3(ext.x * along, ext.y * across, 0f);
        Vector3 c = sr.sprite.bounds.center;
        return sr.transform.TransformPoint(c + local);
    }

    // 両手を、持っている武器の持ち手へ動かす。持ち手が無い手は、体の横（元の位置）で揺れる
    void UpdateHands(float dt, Vector3 targetPos)
    {
        Live right = null, left = null;
        foreach (Live l in live)
        {
            if (l.part.role != Role.Hand || l.renderer == null) continue;
            if (l.part.offset.x >= 0f) right = l; else left = l;
        }
        handTargets.Clear();
        if (actActive && actHands)   // ★ 2026-12-08 登場の芝居：手の位置は芝居が決める
        {
            if (right != null) handTargets[right] = actRightHand;
            if (left != null) handTargets[left] = actLeftHand;
            return;
        }
        if (PoseHands(right, left)) return; // ★ スキルのモーション中は、手を武器から離して動かす
        if (visual == null || visual.HeldWeaponCount == 0) return;

        // 武器を部品のまとまりに入れて、胴と手甲の間に描く（手が柄を握って見えるように）
        for (int i = 0; i < visual.HeldWeaponCount; i++)
        {
            SpriteRenderer held = visual.GetHeldWeaponRenderer(i);
            if (held == null || held.transform.parent == partsRoot) continue;
            held.transform.SetParent(partsRoot, true);
            held.sortingOrder = heldWeaponOrder;
        }

        SpriteRenderer w = visual.GetHeldWeaponRenderer(0);
        WeaponData data = visual.GetHeldWeaponData(0);
        if (w == null || w.sprite == null) return;

        Vector3 a, b;
        switch (GripOf(data, w))
        {
            case Grip.Bow:
            {
                // 片手は弓の真ん中、もう片手は弦を体の側へ引く（ゆっくり引いては戻す）
                a = PointOnWeapon(w, 0f);
                Vector2 aim = targetPos - a;
                aim = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down;
                // 撃つ前は引き絞る（EnemyVisualController の draw）。待っている間はゆっくり引いては戻す
                float drawAmount = visual.GetHeldWeaponDraw(0);
                float pull = drawAmount > 0f
                    ? 0.1f + 0.14f * drawAmount
                    : 0.1f + 0.05f * (0.5f + 0.5f * Mathf.Sin(Time.time * 2.4f + seed));
                b = a - (Vector3)(aim * pull);
                break;
            }
            case Grip.TwoHand:
                a = PointOnWeapon(w, -0.55f);
                b = PointOnWeapon(w, -0.05f);
                break;
            case Grip.Book:
                a = PointOnWeapon(w, -0.5f, -0.6f);    // 本の下の両端を持つ
                b = PointOnWeapon(w, -0.5f, 0.6f);
                break;
            case Grip.Shield:
                a = PointOnWeapon(w, 0f);              // 盾の真ん中（裏の取っ手）
                b = Vector3.positiveInfinity;          // もう片手は持たない
                break;
            default:
                a = PointOnWeapon(w, -0.6f);
                b = Vector3.positiveInfinity;   // もう片手は持たない
                break;
        }

        // 交差しないよう、右にある持ち手を右手に
        if (right != null && left != null)
        {
            bool bOnly = float.IsPositiveInfinity(b.x);
            if (bOnly) handTargets[right] = a;
            else if (a.x >= b.x) { handTargets[right] = a; handTargets[left] = b; }
            else { handTargets[right] = b; handTargets[left] = a; }
        }
        else if (right != null) handTargets[right] = a;
        else if (left != null) handTargets[left] = a;
    }
    readonly Dictionary<Live, Vector3> handTargets = new Dictionary<Live, Vector3>();
    readonly Dictionary<Live, float> handAngle = new Dictionary<Live, float>();
    readonly Dictionary<Live, Vector3> limbGoal = new Dictionary<Live, Vector3>();

    // ━━━ 動物の歩き方 ━━━
    [Header("=== 動物の歩き方 ===")]
    [Tooltip("1秒に踏み出す歩数（動いていない時もゆっくり足踏みする）")]
    public float stepRate = 2.2f;
    [Tooltip("脚を上げる高さ（ドット）")]
    public float legLift = 2f;
    [Tooltip("尻尾を振る角度（度）")]
    public float tailWag = 18f;

    bool isAnimal;
    float stepPhase;

    [Header("=== 鳥・うさぎ ===")]
    [Tooltip("（鳥）1秒に羽ばたく回数")]
    public float flapRate = 3.5f;
    [Tooltip("（うさぎ）1秒に跳ねる回数（動いていない時はゆっくり）")]
    public float hopRate = 1.4f;
    [Tooltip("（うさぎ）跳ねる高さ（ドット）")]
    public float hopHeight = 3f;

    bool isBird, isHopper;
    float hopPhase;
    // ★ 2026-12-10 関節のある鳥（鷹）：内の羽を肩で、外の羽を手首で動かす。今のフレームの内の羽の形を、外の羽が使う（右 0・左 1）
    bool jointedBird;
    float headY, bodyY;
    // ★ 2026-12-10 関節のある鳥の羽ばたき（開発者「通常の移動時は優雅に大きくゆっくり羽ばたいて威厳のある感じ。ための時は素早くパタパタ」）
    //   ふつう：1 秒に 0.9 回・振り 52 度　ため（Spread）：1 秒に 7 回・振り 26 度。速さを変えても途切れないよう、進みを足していく
    [Tooltip("（関節のある鳥）ふつうに飛ぶ時の、1秒に羽ばたく回数と振り（度）")]
    public float glideRate = 0.9f, glideAmp = 52f;
    [Tooltip("（関節のある鳥）ため（スキルの構え）の、1秒に羽ばたく回数と振り（度）")]
    public float quickRate = 7f, quickAmp = 26f;
    float birdPhase, birdAmp = 52f, birdFoldMul = 0.5f;
    // スキルが少しの間だけ決める羽の動き（急降下：大きく羽ばたいて離脱・羽をたたんで突進）。時間が来たら元に戻る
    float overrideRate, overrideAmp, overrideUntil = -1f, fold, foldGoal, foldUntil = -1f;
    public void SetBirdFlap(float rate, float amp, float seconds) { overrideRate = rate; overrideAmp = amp; overrideUntil = Time.time + seconds; }
    public void SetBirdFold(float k, float seconds) { foldGoal = Mathf.Clamp01(k); foldUntil = Time.time + seconds; }

    void UpdateBirdPhase(float dt)
    {
        float rate, amp;
        float foldMul;
        if (Time.time < overrideUntil) { rate = overrideRate; amp = overrideAmp; foldMul = 0.8f; }
        else if (pose == SkillPose.Spread || (pose == SkillPose.Caw && RelT < 0f)) { rate = quickRate; amp = quickAmp; foldMul = 1f; }
        else { rate = glideRate; amp = glideAmp; foldMul = 0.45f; }   // ふつう：手首は浅く折る（羽を広げている時間を長く＝ゆったり）
        birdFoldMul = Mathf.MoveTowards(birdFoldMul, foldMul, dt * 3f);
        birdPhase += dt * rate * Mathf.PI * 2f;
        birdAmp = Mathf.MoveTowards(birdAmp, amp, dt * 160f);
        float fg = Time.time < foldUntil ? foldGoal : pose == SkillPose.Soar ? 0.8f * WindK : 0f;   // ★ 2026-12-15 急降下の前に翼をたたむ
        fold = Mathf.MoveTowards(fold, fg, dt * 9f);
    }
    // ★ 2026-12-10 頭が下（プレイヤーの方）を向いた鳥：羽を折る・振る向きを逆にする（尾が上にあるので、外の羽は上へ折れる）
    float Facing => headY < bodyY ? -1f : 1f;
    readonly Vector3[] innerPos = new Vector3[2], innerScale = new Vector3[2], innerRest = new Vector3[2];
    readonly Quaternion[] innerRot = { Quaternion.identity, Quaternion.identity };

    // 鳥：宙でふわふわ浮き、翼を付け根（絵の上端）から開いて閉じる。翼を打ち下ろす時に体が少し浮く
    void BirdPose(Live l, Vector3 goal, float t)
    {
        Transform tr = l.renderer.transform;
        float px = 1f / PixelsPerUnit;
        // ★ スキル（黒羽の群れ）の前は、大きく速く羽ばたく
        float flap = jointedBird ? Mathf.Sin(birdPhase) * (1f - fold) * 1.4f   // 関節のある鳥：羽ばたきに合わせて体が浮き沈みする（ゆっくり大きく）
            : pose == SkillPose.Spread || pose == SkillPose.Caw
            ? Mathf.Sin(PoseTime * flapRate * (pose == SkillPose.Caw && RelT >= 0f ? 4f : 2.5f) * Mathf.PI * 2f)
            : Mathf.Sin(t * flapRate * Mathf.PI * 2f);
        float hover = Mathf.Round(Mathf.Sin(t * 1.5f + seed) * 2f - flap) * px;
        bool left = l.part.offset.x < 0f;
        if (jointedBird && (l.part.role == Role.Wing || l.part.role == Role.WingTip))
        {
            JointedWing(l, goal + new Vector3(0f, hover, 0f), birdPhase, left);
            return;
        }
        switch (l.part.role)
        {
            case Role.Wing when l.renderer.sprite.bounds.size.x > l.renderer.sprite.bounds.size.y * 1.1f:
            {
                // ★ 2026-10-29 横に広げた翼（鷹）：付け根（体の側の端）を中心に、先を上下に振って羽ばたく。
                //   打ち下ろす時は少し縮めて、見下ろしで翼が下へ振れて見えるようにする
                Vector2 size = l.renderer.sprite.bounds.size;
                Vector3 pivot = new Vector3(left ? size.x * 0.5f : -size.x * 0.5f, size.y * 0.5f, 0f);   // 絵の足元から見た付け根
                Vector3 root = goal + pivot + new Vector3(0f, hover, 0f);
                Quaternion rot = Quaternion.Euler(0f, 0f, (left ? -1f : 1f) * 16f * flap);
                Vector3 scale = new Vector3(0.82f + 0.18f * (0.5f + 0.5f * flap), 1f, 1f);
                tr.localRotation = rot;
                tr.localScale = scale;
                tr.localPosition = root + rot * Vector3.Scale(-pivot, scale);
                break;
            }
            case Role.Wing:
            {
                float length = l.renderer.sprite.bounds.size.y;
                Vector3 top = goal + new Vector3(0f, length + hover, 0f);
                float open = 10f + 45f * (0.5f + 0.5f * flap);
                Quaternion rot = Quaternion.Euler(0f, 0f, left ? -open : open);   // 先を外へ開く
                tr.localRotation = rot;
                tr.localPosition = top + rot * new Vector3(0f, -length, 0f);
                break;
            }
            case Role.Tail:
                tr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2.5f + seed) * 8f);
                tr.localPosition = goal + new Vector3(0f, hover, 0f);
                break;
            case Role.Head:
                tr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.7f + seed) * 6f);   // 首をかしげる
                tr.localPosition = goal + new Vector3(0f, hover, 0f);
                break;
            default:
                tr.localPosition = goal + new Vector3(0f, hover, 0f);
                break;
        }
    }

    // ★ 2026-12-10 関節のある羽（LightHawk.Beat と同じ動き）：打ち下ろしで羽をいっぱいに伸ばし（外の羽は少し遅れる）、
    //   打ち上げで手首を曲げて外の羽を後ろへ折る。見下ろしなので、羽の上下は幅の縮み（cos）で見せる
    //   fold（羽をたたむ 0〜1）：羽ばたきを止め、肩で後ろへ倒し、手首で深く折って細くする（突進）
    void JointedWing(Live l, Vector3 goal, float phase, bool left)
    {
        Transform tr = l.renderer.transform;
        int side = left ? 1 : 0;
        float m = (left ? -1f : 1f) * Facing;
        float JointAmp = birdAmp * (1f - fold);
        float sweep = -Mathf.Sin(phase) * JointAmp * 0.12f - 38f * fold;
        Vector3 joint = (Vector3)(l.part.joint / PixelsPerUnit);
        if (l.part.role == Role.Wing)
        {
            float sx = Mathf.Max(0.35f, Mathf.Cos(Mathf.Sin(phase) * JointAmp * Mathf.Deg2Rad)) * Mathf.Lerp(1f, 0.6f, fold);
            Quaternion rot = Quaternion.Euler(0f, 0f, sweep * m);
            Vector3 scale = new Vector3(sx, 1f, 1f);
            Vector3 pivot = goal + joint;   // 肩
            tr.localRotation = rot;
            tr.localScale = scale;
            tr.localPosition = pivot + rot * Vector3.Scale(-joint, scale);
            innerPos[side] = tr.localPosition; innerRot[side] = rot; innerScale[side] = scale; innerRest[side] = goal;
        }
        else
        {
            float sx = Mathf.Max(0.25f, Mathf.Cos(Mathf.Sin(phase - 0.55f) * JointAmp * 1.35f * Mathf.Deg2Rad)) * Mathf.Lerp(1f, 0.55f, fold);
            float wristFold = -Mathf.Pow(Mathf.Max(0f, Mathf.Cos(phase)), 1.4f) * JointAmp * 0.95f * birdFoldMul - 70f * fold;
            // 手首：外の羽の回る所を、内の羽の今の形に乗せる
            Vector3 wristRest = goal + joint - innerRest[side];
            Vector3 wrist = innerPos[side] + innerRot[side] * Vector3.Scale(wristRest, innerScale[side]);
            Quaternion rot = Quaternion.Euler(0f, 0f, (sweep + wristFold) * m);
            Vector3 scale = new Vector3(sx, 1f, 1f);
            tr.localRotation = rot;
            tr.localScale = scale;
            tr.localPosition = wrist + rot * Vector3.Scale(-joint, scale);
        }
    }

    void UpdateHop(float dt)
    {
        float speed01 = Mathf.Clamp01(velocity.magnitude / 1.5f);
        hopPhase += dt * hopRate * Mathf.PI * 2f * (0.4f + 0.6f * speed01);
    }

    // うさぎ：体・頭・耳が跳ね上がり、後ろ脚が地面を蹴って外へ開く。耳は跳ぶと後ろへ倒れ、ぴくぴく動く
    void HopPose(Live l, Vector3 goal, float t)
    {
        Transform tr = l.renderer.transform;
        float px = 1f / PixelsPerUnit;
        float h = Mathf.Max(0f, Mathf.Sin(hopPhase));
        float lift = Mathf.Round(h * hopHeight) * px;
        bool left = l.part.offset.x < 0f;
        switch (l.part.role)
        {
            case Role.LegHind:
            {
                float length = l.renderer.sprite.bounds.size.y;
                Vector3 top = goal + new Vector3(0f, length + lift * 0.5f, 0f);
                float kick = 18f * h;
                Quaternion rot = Quaternion.Euler(0f, 0f, left ? -kick : kick);
                tr.localRotation = rot;
                tr.localPosition = top + rot * new Vector3(0f, -length, 0f);
                break;
            }
            case Role.Ear:
            {
                // 付け根（絵の下端＝ピボット）を中心に、外へ倒す
                float angle = 6f + 14f * h + Mathf.Sin(t * 4f + (left ? 0f : 1.3f) + seed) * 4f;
                if (earPerk > 0f) angle = Mathf.Lerp(angle, 1f + Mathf.Sin(t * 6f) * 1.5f, earPerk);          // ぴんと立つ
                else if (earPerk < 0f) angle = Mathf.Lerp(angle, 70f + Mathf.Sin(t * 2f) * 3f, -earPerk);    // 寝る
                tr.localRotation = Quaternion.Euler(0f, 0f, left ? angle : -angle);
                tr.localPosition = goal + new Vector3(0f, lift, 0f);
                break;
            }
            default:
                tr.localPosition = goal + new Vector3(0f, lift, 0f);
                break;
        }
    }

    void UpdateGait(float dt)
    {
        float speed01 = Mathf.Clamp01(velocity.magnitude / 1.5f);
        stepPhase += dt * stepRate * Mathf.PI * 2f * (0.35f + 0.65f * speed01);
    }

    // goal：浮く動きを除いた位置（遅れて付いてくる・ばらける動きは入っている）
    void AnimalPose(Live l, Vector3 goal, float t)
    {
        float speed01 = Mathf.Clamp01(velocity.magnitude / 1.5f);
        float walk = 0.3f + 0.7f * speed01;
        Transform tr = l.renderer.transform;
        float px = 1f / PixelsPerUnit;
        switch (l.part.role)
        {
            case Role.LegFront when pose == SkillPose.Attack:
            {
                // ★ 攻撃：前脚を振り上げて（ため）、相手の方へ素早く振り下ろしてひっかく
                bool leftLeg = l.part.offset.x < 0f;
                float sw = AttackSwing();
                Vector2 to = poseTarget - transform.position;
                float side = Mathf.Abs(to.x) > 0.05f ? Mathf.Sign(to.x) : (leftLeg ? -1f : 1f);
                float length = l.renderer.sprite.bounds.size.y;
                float raise = sw < 0f ? -sw : Mathf.Max(0f, 1f - sw * 1.4f);       // 振り上げ → 振り下ろす
                float angle = side * (sw < 0f ? 55f * -sw : Mathf.Lerp(55f, -25f, sw));
                Vector3 top = goal + new Vector3(0f, length + Mathf.Round(raise * 3f) * px, 0f);
                Quaternion rot = Quaternion.Euler(0f, 0f, angle);
                tr.localRotation = rot;
                tr.localPosition = top + rot * new Vector3(0f, -length, 0f);
                break;
            }
            case Role.LegFront:
            case Role.LegHind:
            {
                // 対角の脚（左前と右後ろ、右前と左後ろ）が同時に上がる
                bool left = l.part.offset.x < 0f;
                bool front = l.part.role == Role.LegFront;
                float offset = (left == front) ? 0f : Mathf.PI;
                float s = Mathf.Sin(stepPhase + offset);
                float lift = Mathf.Max(0f, s) * legLift * walk;
                float length = l.renderer.sprite.bounds.size.y;
                Vector3 top = goal + new Vector3(0f, length + Mathf.Round(lift) * px, 0f);
                Quaternion rot = Quaternion.Euler(0f, 0f, (left ? -1f : 1f) * 6f * s * walk);
                tr.localRotation = rot;
                tr.localPosition = top + rot * new Vector3(0f, -length, 0f);
                break;
            }
            case Role.Tail:
            {
                // 付け根（絵の下端＝ピボット）を中心に振る。歩くと速く
                float wag = Mathf.Sin(t * (3f + 5f * speed01) + seed) * tailWag;
                tr.localRotation = Quaternion.Euler(0f, 0f, wag);
                tr.localPosition = goal;
                break;
            }
            case Role.Head:
                // 一歩ごとに小さくうなずく
                tr.localPosition = goal + new Vector3(0f, -Mathf.Round(Mathf.Abs(Mathf.Sin(stepPhase)) * walk) * px, 0f);
                break;
            default:
                // 胴：一歩ごとに上下に揺れる
                tr.localPosition = goal + new Vector3(0f, Mathf.Round(Mathf.Abs(Mathf.Cos(stepPhase)) * walk) * px, 0f);
                break;
        }
    }

    // ★ 腕：付け根（絵の上端＝肩）は動かさず、肩を中心に回して、握った指を武器の持ち手へ向ける
    //   （横へずらして形のまま持たせると不自然なため）。上腕がある敵は、上腕の先（ひじ）に手が付き、手もひじを中心に回る。
    //   持ち手が無い腕は、まっすぐ下へ戻る
    void UpdateLimbs(float dt)
    {
        foreach (int sign in new[] { -1, 1 })
        {
            Live arm = null, hand = null;
            foreach (Live l in live)
            {
                if (l.renderer == null || (l.part.offset.x >= 0f ? 1 : -1) != sign) continue;
                if (l.part.role == Role.Arm) arm = l;
                else if (l.part.role == Role.Hand) hand = l;
            }
            bool gripping = hand != null && handTargets.TryGetValue(hand, out _);
            Vector3 grip = gripping ? partsRoot.InverseTransformPoint(handTargets[hand]) : Vector3.zero;

            Vector3 elbow = Vector3.zero;
            if (arm != null)
            {
                float armLength = arm.renderer.sprite.bounds.size.y;
                Vector3 shoulder = limbGoal[arm] + new Vector3(0f, armLength, 0f);
                // ★ 2026-12-20 ひじで分けた腕：二の腕は持ち手へまっすぐ向けず、前腕が届くように外へ開く（2 本の骨の角度）
                Vector3 aim = grip;
                if (this.elbow && gripping && hand != null)
                {
                    float overlap0 = (hand.rest.y + hand.renderer.sprite.bounds.size.y) - arm.rest.y;
                    float a = Mathf.Max(0.01f, armLength - overlap0), b = hand.renderer.sprite.bounds.size.y;
                    Vector3 to = grip - shoulder;
                    float d = Mathf.Clamp(to.magnitude, Mathf.Abs(a - b) + 0.01f, a + b - 0.01f);
                    float bend = Mathf.Acos(Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f)) * Mathf.Rad2Deg;
                    float outward = sign;   // 右の腕は右へ、左の腕は左へひじを張る
                    // 向きの回し方：持ち手への向きから、ひじが外へ出る側へ bend だけ回す
                    Vector3 dirTo = to.sqrMagnitude > 0.000001f ? to.normalized : Vector3.down;
                    Vector3 c1 = Quaternion.Euler(0f, 0f, bend) * dirTo, c2 = Quaternion.Euler(0f, 0f, -bend) * dirTo;
                    Vector3 pick = (c1.x * outward >= c2.x * outward) ? c1 : c2;
                    aim = shoulder + pick * a;
                }
                Quaternion rot = TurnLimb(arm, shoulder, gripping, aim, dt);
                arm.renderer.transform.localRotation = rot;
                arm.renderer.transform.localPosition = shoulder + rot * new Vector3(0f, -armLength, 0f);
                // ひじ：手の付け根を、置いた時と同じだけ上腕に重ねる
                float overlap = hand != null ? (hand.rest.y + hand.renderer.sprite.bounds.size.y) - arm.rest.y : 0f;
                elbow = shoulder + rot * new Vector3(0f, -(armLength - overlap), 0f);
                if (hand != null) elbow.x += (hand.rest.x - arm.rest.x);
            }
            if (hand != null)
            {
                float handLength = hand.renderer.sprite.bounds.size.y;
                Vector3 root = arm != null ? elbow : limbGoal[hand] + new Vector3(0f, handLength, 0f);
                Quaternion rot = TurnLimb(hand, root, gripping, grip, dt);
                hand.renderer.transform.localRotation = rot;
                hand.renderer.transform.localPosition = root + rot * new Vector3(0f, -handLength, 0f);
            }
        }
    }

    // 付け根 pivot を中心に、下向き（0,-1）が持ち手へ向くよう回す（なめらかに）
    Quaternion TurnLimb(Live l, Vector3 pivot, bool gripping, Vector3 grip, float dt)
    {
        float target = 0f;
        if (gripping)
        {
            Vector3 to = grip - pivot;
            if (to.sqrMagnitude > 0.000001f)
                target = Mathf.Clamp(Mathf.DeltaAngle(0f, Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg + 90f), -150f, 150f);
        }
        if (!handAngle.TryGetValue(l, out float angle)) angle = 0f;
        angle = Mathf.LerpAngle(angle, target, 1f - Mathf.Exp(-handFollow * dt));
        handAngle[l] = angle;
        return Quaternion.Euler(0f, 0f, angle);
    }
    Transform playerTransform;

    // ━━━ 灯り：小物のまわりに、やわらかい暖色の光（ちらちら揺らぐ）━━━
    static Sprite glowSprite;
    readonly List<SpriteRenderer> glows = new List<SpriteRenderer>();
    public IReadOnlyList<SpriteRenderer> Glows => glows;

    void CreateGlow(SpriteRenderer owner)
    {
        if (glowSprite == null)
        {
            const int N = 16;
            Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "HangGlow"
            };
            Color32[] px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(N / 2f, N / 2f)) / (N / 2f);
                    byte a = (byte)(d < 0.3f ? 255 : d < 0.55f ? 150 : d < 0.8f ? 70 : d < 1f ? 25 : 0);   // ドット絵らしく4段階
                    px[y * N + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply(false);
            glowSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
        }

        GameObject obj = new GameObject("HangGlow");
        obj.transform.SetParent(owner.transform, false);
        obj.transform.localPosition = owner.sprite.bounds.center;
        obj.transform.localScale = Vector3.one * hangLightSize;
        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = glowSprite;
        RenderLayers.Set(sr, RenderLayers.Get(owner));
        sr.sortingOrder = 20;   // 部品のまとまりの中で、いちばん手前（体に光がかかって見える）
        sr.color = hangLight;
        glows.Add(sr);
    }

    void UpdateGlows(float t)
    {
        for (int i = 0; i < glows.Count; i++)
        {
            if (glows[i] == null) continue;
            float flicker = 0.8f + 0.2f * Mathf.Sin(t * 9f + i * 2f) * Mathf.PerlinNoise(t * 3f, i * 7.1f + seed);
            Color c = hangLight;
            c.a *= flicker;
            glows[i].color = c;
        }
    }

    static float RoleBob(Role r) => r switch
    {
        Role.Arm => 1f,
        Role.Hand => 1.6f, Role.Hang => 1.2f, Role.Head => 1.3f, Role.Shoulder => 1f, Role.Skirt => 0.8f, _ => 0.7f,
    };
    static float RoleSway(Role r) => r switch
    {
        Role.Arm => 0.4f,
        Role.Hand => 0.7f, Role.Hang => 0.8f, Role.Shoulder => 0.5f, _ => 0f,
    };
    static float RoleLag(Role r) => r switch
    {
        Role.Arm => 1.1f,
        Role.Hang => 2f, Role.Hand => 1.5f, Role.Skirt => 1.3f, Role.Shoulder => 1f, Role.Head => 0.6f, _ => 0.4f,
    };
    static float RoleSpread(Role r) => r switch
    {
        Role.Arm => 1.2f,
        Role.Hand => 1.4f, Role.Shoulder => 1.2f, Role.Head => 1f, Role.Hang => 1.2f, _ => 0.6f,
    };
}
