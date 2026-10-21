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
// ・持っている武器は、手甲（1本目は右手、2本目は左手）で握る（EnemyVisualController が位置を聞きに来る）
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
            l.renderer.transform.localPosition = l.rest + offset;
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

    // 武器を握る位置（ワールド座標）。index 0 は右手、1 は左手、…と交互。手甲が無ければ false
    public bool TryGetHandPosition(int index, out Vector3 world)
    {
        world = Vector3.zero;
        Live best = null;
        bool wantRight = index % 2 == 0;
        foreach (Live l in live)
        {
            if (l.part.role != Role.Hand || l.renderer == null) continue;
            bool right = l.part.offset.x >= 0f;
            if (right == wantRight) { best = l; break; }
            if (best == null) best = l;
        }
        if (best == null) return false;
        // 手甲の絵の下から 4 割くらい（握った指のあたり）
        Bounds b = best.renderer.bounds;
        world = new Vector3(b.center.x, b.min.y + b.size.y * 0.4f, transform.position.z);
        return true;
    }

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
