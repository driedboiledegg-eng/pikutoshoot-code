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
    public enum Role { Body, Head, Shoulder, Hand, Skirt, Hang }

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
    }

    [Tooltip("体の絵（組み上げた姿）。部品を動かしている間は隠す")]
    public SpriteRenderer body;
    public List<Part> parts = new List<Part>();

    [Header("=== 動き ===")]
    [Tooltip("浮く上下の幅（ドット）")]
    public float bobAmount = 1f;
    [Tooltip("浮く速さ（回/秒）")]
    public float bobSpeed = 0.8f;
    [Tooltip("動いた時に、部品が遅れて付いてくる強さ（速さ1ユニット/秒あたりのドット）")]
    public float moveLag = 1.2f;
    [Tooltip("攻撃を受けた時に、部品がばらける幅（ドット）")]
    public float hitSpread = 2.5f;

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

    void Awake()
    {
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
            live.Add(l);
            if (p.role == Role.Head && head == null) head = l;
        }

        body.enabled = false;
        lastPosition = transform.position;
    }

    void Start()
    {
        visual = GetComponent<EnemyVisualController>();
    }

    void LateUpdate()
    {
        if (partsRoot == null) return;
        float dt = Time.deltaTime;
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

            // ★ 手甲：腕の付け根（絵の上端＝肩）は動かさず、肩を中心に回して、握った指を武器の持ち手へ向ける
            //   （横へずらして形のまま持たせると不自然なため）。持ち手が無い手は、まっすぐ下へ戻る
            if (l.part.role == Role.Hand)
            {
                float length = l.renderer.sprite.bounds.size.y;
                Vector3 shoulder = goal + new Vector3(0f, length, 0f);   // 肩（絵の上端の中央。足元ピボットなので高さぶん上）
                float targetAngle = 0f;
                if (handTargets.TryGetValue(l, out Vector3 grip))
                {
                    Vector3 to = partsRoot.InverseTransformPoint(grip) - shoulder;
                    if (to.sqrMagnitude > 0.000001f)
                        targetAngle = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg + 90f;   // 腕の下向き（0,-1）を持ち手へ
                    targetAngle = Mathf.Clamp(Mathf.DeltaAngle(0f, targetAngle), -150f, 150f);
                }
                if (!handAngle.TryGetValue(l, out float angle)) angle = 0f;
                angle = Mathf.LerpAngle(angle, targetAngle, 1f - Mathf.Exp(-handFollow * dt));
                handAngle[l] = angle;

                Quaternion rot = Quaternion.Euler(0f, 0f, angle);
                l.renderer.transform.localRotation = rot;
                l.renderer.transform.localPosition = shoulder + rot * new Vector3(0f, -length, 0f);
                continue;
            }
            l.renderer.transform.localPosition = goal;
            if (l == head) headOffset = offset;
        }

        FollowEyes(headOffset);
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
        for (int i = 0; i < eyes.Count; i++)
            if (eyes[i] != null) eyes[i].transform.localPosition = eyeRest[i] + headOffset;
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
        List<SpriteRenderer> result = new List<SpriteRenderer>();
        foreach (Live l in live)
            if (l.renderer != null) result.Add(l.renderer);
        live.Clear();
        enabled = false;
        return result;
    }

    // ━━━ 武器の持ち方 ━━━
    public enum Grip { OneHand, TwoHand, Bow }

    public static Grip GripFor(WeaponData data, SpriteRenderer sr)
    {
        if (data == null) return Grip.OneHand;
        if (data.moveType == WeaponMoveType.Ranged && data.rangedMotion == RangedMotion.Draw) return Grip.Bow;
        if (data.moveType == WeaponMoveType.Melee && (data.meleeMotion == MeleeMotion.Thrust || data.meleeMotion == MeleeMotion.Smash))
            return Grip.TwoHand;
        // 投げる武器でも、細長い物（鍬・手斧・槍）は両手で構える
        if (sr != null && sr.sprite != null)
        {
            Vector2 s = sr.sprite.bounds.size;
            if (Mathf.Max(s.x, s.y) > Mathf.Min(s.x, s.y) * 1.8f && data.moveType == WeaponMoveType.Ranged
                && data.rangedMotion == RangedMotion.Throw) return Grip.TwoHand;
        }
        return Grip.OneHand;
    }

    [Header("=== 武器の構え ===")]
    [Tooltip("武器を構える位置（胴の中心から、ドット。右・上がプラス）")]
    public Vector2 holdOffset = new Vector2(1f, -3f);
    [Tooltip("両手が持ち手へ付いていく速さ")]
    public float handFollow = 25f;
    [Tooltip("持っている武器を描く順番（胴より手前、手甲より奥にすると、握って見える）")]
    public int heldWeaponOrder = 5;

    // 構えた時の武器の位置と向き（待機中。攻撃中は EnemyVisualController の動きに任せる）
    public bool TryGetWeaponPose(SpriteRenderer sr, WeaponData data, Vector3 target, out Vector3 position, out float angle)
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

        switch (GripFor(data, sr))
        {
            case Grip.Bow:
                // 弓は、弦を体の側に、弓を相手に向けて立てる（絵の向きの都合で 180度回す）
                angle = (tall ? theta : theta + 90f) + 180f;
                position = hold + (Vector3)(aim * 0.12f);
                break;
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
        switch (GripFor(data, w))
        {
            case Grip.Bow:
            {
                // 片手は弓の真ん中、もう片手は弦を体の側へ引く（ゆっくり引いては戻す）
                a = PointOnWeapon(w, 0f);
                Vector2 aim = targetPos - a;
                aim = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down;
                float pull = 0.1f + 0.05f * (0.5f + 0.5f * Mathf.Sin(Time.time * 2.4f + seed));
                b = a - (Vector3)(aim * pull);
                break;
            }
            case Grip.TwoHand:
                a = PointOnWeapon(w, -0.55f);
                b = PointOnWeapon(w, -0.05f);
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
    Transform playerTransform;

    static float RoleBob(Role r) => r switch
    {
        Role.Hand => 1.6f, Role.Hang => 1.2f, Role.Head => 1.3f, Role.Shoulder => 1f, Role.Skirt => 0.8f, _ => 0.7f,
    };
    static float RoleSway(Role r) => r switch
    {
        Role.Hand => 0.7f, Role.Hang => 0.8f, Role.Shoulder => 0.5f, _ => 0f,
    };
    static float RoleLag(Role r) => r switch
    {
        Role.Hang => 2f, Role.Hand => 1.5f, Role.Skirt => 1.3f, Role.Shoulder => 1f, Role.Head => 0.6f, _ => 0.4f,
    };
    static float RoleSpread(Role r) => r switch
    {
        Role.Hand => 1.4f, Role.Shoulder => 1.2f, Role.Head => 1f, Role.Hang => 1.2f, _ => 0.6f,
    };
}
