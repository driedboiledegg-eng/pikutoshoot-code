using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ★ 呼び寄せた味方の動物（獣使いの笛をプレイヤーが使った時。2026-10-23。2026-11-14 作り直し：docs/CHAPTER1_SKILL_REDESIGN.md §4-8）
//   ・敵の動物の見た目（部品の動き）と速さで動く。獣ごとに動きが違う：狼は噛む、猪は短く突っ込む、鴉はつつく
//   ・呼ばれた時：魔法陣から地面からせり上がる（緑の光 → だんだん元の色。緑の縁取りが残る）→ 名乗り（狼は吠え、猪は地面をかき、鴉は羽を広げる）→ 敵へ
//   ・頭の上に小さな緑の獣の印。HP はもとの敵の動物 × 1.5 × その面の敵 HP の倍率。近くの敵はプレイヤーより先に動物を狙う
//   ・時間が来る・倒される：緑の葉と粒になってほどける
public class AllyBeast : MonoBehaviour
{
    public enum Kind { Wolf, Boar, Crow }

    // 敵がこの距離の中に動物を見つけたら、プレイヤーより先に動物を狙う
    public const float AggroRadius = 4.5f;
    static readonly List<AllyBeast> all = new List<AllyBeast>();
    public static int Count { get { all.RemoveAll(b => b == null); return all.Count; } }

    float hp, maxHp;
    float hurtFlash;
    bool dead;
    public bool Alive => !dead && this != null;
    public Kind kind;
    public bool isLord;
    // ★ 2026-12-08 獣使いの笛（プレイヤー）：強すぎたので
    //   leash：呼んだ人からこの距離より離れない（0＝制限なし）。遠い敵は追わず、そばへ戻る
    //   drainPerSecond：HP が毎秒この割合ずつ減る（0＝減らない）。頭の上に小さな HP の棒を出す
    [System.NonSerialized] public float leash;
    [System.NonSerialized] public float drainPerSecond;
    SpriteRenderer hpBack, hpFill;

    public static AllyBeast Nearest(Vector3 pos, float radius = AggroRadius)
    {
        AllyBeast best = null;
        float bd = radius;
        foreach (AllyBeast b in all)
        {
            if (b == null || b.dead) continue;
            float d = Vector2.Distance(pos, b.transform.position);
            if (d <= bd) { bd = d; best = b; }
        }
        return best;
    }

    public static Transform TargetFor(Vector3 pos, Transform fallback, float radius = AggroRadius)
    {
        AllyBeast b = Nearest(pos, radius);
        return b != null ? b.transform : fallback;
    }

    public void TakeDamage(float damage)
    {
        if (dead || damage <= 0f) return;
        hp -= damage;
        hurtFlash = 0.15f;
        HitEffectManager.PlayNormalHit(transform.position + Vector3.up * 0.2f);
        if (hp <= 0f) { dead = true; Vanish(); }
    }

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);
    ISkillCaster owner;
    GameObject visual;
    EnemyPartsVisual parts;
    AllyBeastBody art;   // ★ 2026-12-26 コードで描いた体（狼・猪・鴉）。無ければ敵の絵の写し
    float speed, damage, life, age;
    Vector3 wander;
    float wanderTimer;
    Color glow;
    bool ready;
    SpriteRenderer headMark;
    readonly List<SpriteRenderer> outlines = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> bodies = new List<SpriteRenderer>();
    static Material whiteMaterial;

    static Kind KindOf(GameObject prefab)
    {
        string n = prefab != null ? prefab.name : "";
        if (n.Contains("猪")) return Kind.Boar;
        if (n.Contains("鴉")) return Kind.Crow;
        return Kind.Wolf;
    }

    // rise：地面からせり上がる秒数　lord：群れの長（大きな魔狼。現れた時に遠吠えで周りをすくませる）
    public static AllyBeast Spawn(ISkillCaster owner, GameObject animalPrefab, Vector3 pos, float damage, float life, Color glow,
                                  float rise = 0.45f, bool lord = false, float assemble = 0f)
    {
        if (animalPrefab == null) return null;
        GameObject root = new GameObject("AllyBeast_" + animalPrefab.name);
        root.transform.position = pos;
        root.tag = "AllyUnit";
        AllyBeast b = root.AddComponent<AllyBeast>();
        b.owner = owner;
        b.kind = KindOf(animalPrefab);
        b.isLord = lord;
        b.art = AllyBeastBody.Create(animalPrefab, root.transform, lord);
        b.visual = b.art != null ? b.art.gameObject : EnemyVisualClone.Create(animalPrefab, pos, root.transform);   // 写しは 1フレーム後に表示される
        if (lord && b.art == null) b.visual.transform.localScale = Vector3.one * 1.5f;
        EnemyController ec = animalPrefab.GetComponent<EnemyController>();
        b.speed = (ec != null ? ec.moveSpeed : 2f) * (b.kind == Kind.Crow ? 1.3f : 1.15f);
        b.damage = damage * (lord ? 1.5f : 1f);
        b.life = life;
        b.glow = glow;
        // HP：もとの敵の動物 × 1.5 × その面の敵 HP の倍率
        StageData stage = GameManager.Instance != null ? GameManager.Instance.currentStageData : null;
        float scale = stage != null ? Mathf.Max(1f, stage.enemyHpScale) : 1f;
        b.maxHp = b.hp = Mathf.Max(30f, (ec != null ? ec.maxHP : 30f) * 1.5f) * scale * (lord ? 2f : 1f);
        CircleCollider2D col = root.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        CircleCollider2D src = animalPrefab.GetComponent<CircleCollider2D>();
        col.radius = (src != null ? src.radius : 0.3f) * (lord ? 1.5f : 1f);
        Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        b.assembleTime = assemble;
        b.StartCoroutine(b.Begin(rise));
        return b;
    }

    // ★ 2026-12-14 組み上がって現れる（獣使いの笛・自分が呼んだ時。開発者「急降下の鷹と同じように組み立てるように召喚」）
    float assembleTime;

    IEnumerator Begin(float rise)
    {
        parts = visual != null ? visual.GetComponent<EnemyPartsVisual>() : null;
        yield return null;
        yield return null;   // 見た目が表示されるのを待つ
        yield return null;
        if (visual == null) yield break;
        bodies.Clear();
        foreach (SpriteRenderer sr in visual.GetComponentsInChildren<SpriteRenderer>()) if (sr.sprite != null) bodies.Add(sr);
        if (assembleTime > 0f) { yield return Assemble(assembleTime); rise = 0f; }
        if (art != null) art.Show();
        // 地面からせり上がる：足の線より上だけ見える窓。緑の光から元の色へ
        float height = 0.9f * (isLord ? 1.5f : 1f);
        GameObject m = new GameObject("RiseMask");
        m.transform.SetParent(transform, false);
        m.transform.localPosition = new Vector3(0f, height * 1.5f - 0.25f, 0f);
        SpriteMask mask = m.AddComponent<SpriteMask>();
        mask.sprite = SkillFx.Square;
        m.transform.localScale = new Vector3(3f, height * 3f, 1f);
        foreach (SpriteRenderer sr in bodies) sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        Vector3 vis = visual.transform.localPosition;
        for (float t = 0f; t < rise; t += Time.deltaTime)
        {
            float k = t / rise;
            float e = 1f + 2.70158f * Mathf.Pow(k - 1f, 3f) + 1.70158f * Mathf.Pow(k - 1f, 2f);
            if (visual != null) visual.transform.localPosition = vis + new Vector3(0f, Mathf.Lerp(-height - 0.3f, 0f, e), 0f);
            Color c = Color.Lerp(new Color(0.55f, 1f, 0.5f, 0.9f), Color.white, Mathf.Clamp01(k * 1.3f));
            foreach (SpriteRenderer sr in bodies) if (sr != null) sr.color = c;
            if (Random.value < 0.4f) SkillParticles.Burst(transform.position + new Vector3(Random.Range(-0.3f, 0.3f), -0.2f, 0f), glow, 2, 1.2f, 0.4f, 0.08f, -0.3f);
            yield return null;
        }
        if (visual != null) visual.transform.localPosition = vis;
        foreach (SpriteRenderer sr in bodies) if (sr != null) { sr.maskInteraction = SpriteMaskInteraction.None; sr.color = Color.white; }
        Destroy(m);
        BuildOutline();
        if (drainPerSecond > 0f) BuildHpBar();
        headMark = SkillFx.Make("AllyMark", MagicCircleTextures.Get(MagicCircleTextures.Style.Beast, MagicCircleTextures.Layer.Core), transform.position, 0.3f, SkillFx.A(glow, 0.9f), "Effect", 12, transform);
        if (circleAfter != null) { circleAfter.Flash(); circleAfter.Close(0.5f); circleAfter = null; }
        // 名乗り（0.2 秒）：狼は小さく吠え、猪は地面をかき、鴉は羽を広げる
        Vector3 target = owner != null && owner.IsAlive ? owner.Position + Vector3.up * 3f : transform.position + Vector3.up;
        if (parts != null)
            parts.PlaySkillPose(kind == Kind.Wolf ? EnemyPartsVisual.SkillPose.Howl : kind == Kind.Boar ? EnemyPartsVisual.SkillPose.Crouch : EnemyPartsVisual.SkillPose.Spread, isLord ? 0.6f : 0.25f, target);
        else if (art != null) { if (kind == Kind.Wolf) art.Howl(); else if (kind == Kind.Boar) art.Charge(0.5f); }
        if (kind == Kind.Boar) SkillParticles.Burst(transform.position + Vector3.down * 0.2f, new Color(0.7f, 0.6f, 0.45f, 0.8f), 8, 1.5f, 0.4f, 0.14f, -0.2f);
        if (isLord)
        {
            // 群れの長：遠吠えで周りをすくませる
            yield return new WaitForSeconds(0.3f);
            Vector3 p = transform.position;
            for (int i = 0; i < 2; i++) { SkillFx.Burst(p, 0.4f, 4.4f - i * 0.5f, SkillFx.A(new Color(0.65f, 0.75f, 1f), 0.8f - i * 0.2f), 0.45f, null, "Effect", 11); }
            CameraShake.Shake(0.1f, 0.2f);
            foreach (Component c in SkillEffects.OpponentsIn(owner, p, 2.2f)) SkillEffects.Stun(owner, c, 1f);
            yield return new WaitForSeconds(0.3f);
        }
        else yield return new WaitForSeconds(0.2f);
        ready = true;
        StartCoroutine(Brain());
    }

    SummonCircleFx circleAfter;

    // 組み上がる（鷹の召喚と同じ流れ。DiveStrikeSkill.PlayerSummon）：
    //   ① 35%：足元の魔法陣（文字の輪）を光のペンがなぞる。ペン先が印を通るたびに、そこから体の部品が 1 つずつちらつきながら生まれる
    //   ② 10%：生まれた部品がカタカタ揺れる　③ 45%：部品が磁石に引かれるように、本当の場所へ順に吸い寄せられてくっつく（輪がカチッと回る）
    //   ④ 10%：組み上がる：ぶるっと震えて光り、本物の体に替わる
    //   部品は絵の写し（本物の体は隠しておく）。部品の無い動物は、体を 4 つに割った写しにはしないで、体 1 つを同じように運ぶ
    IEnumerator Assemble(float T)
    {
        Vector3 c = transform.position;
        // 見えている絵だけを部品にする（隠れている組み上げた姿などは除く）
        List<SpriteRenderer> shown = new List<SpriteRenderer>();
        foreach (SpriteRenderer sr in art != null ? art.Split() : bodies) if (sr != null && sr.enabled && sr.color.a > 0.01f && sr.gameObject.activeInHierarchy) shown.Add(sr);
        int n = shown.Count;
        if (n == 0) { if (art != null) art.Join(); yield break; }
        // 写しを作る（本物は隠す）。描く順に並べて、奥の物から生まれる
        shown.Sort((a, b) => a.sortingOrder.CompareTo(b.sortingOrder));
        SpriteRenderer[] copy = new SpriteRenderer[n];
        Vector3[] home = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            SpriteRenderer src = shown[i];
            GameObject g = new GameObject("BeastPart");
            g.transform.position = src.transform.position;
            g.transform.rotation = src.transform.rotation;
            g.transform.localScale = src.transform.lossyScale;
            SpriteRenderer r = g.AddComponent<SpriteRenderer>();
            r.sprite = src.sprite; r.flipX = src.flipX; r.flipY = src.flipY;
            RenderLayers.Set(r, "Effect"); r.sortingOrder = 40 + i;
            r.color = new Color(1f, 1f, 1f, 0f);
            copy[i] = r; home[i] = src.transform.position;
            src.enabled = false;
        }
        float dia = isLord ? 2.2f : 1.6f;
        float[] marks = new float[n];
        for (int i = 0; i < n; i++) marks[i] = (i + 0.5f) * 360f / n;
        float outerT = T * 0.35f, rattle = T * 0.1f, build = T * 0.45f, done = T * 0.1f;
        SummonCircleFx circle = SummonCircleFx.Spawn(c, dia, SkillFx.A(glow, 0.9f), MagicCircleTextures.Style.Rune, outerT, marks);
        Vector3[] born = new Vector3[n];
        Vector2[] jit = new Vector2[n];
        float[] bornAt = new float[n], rot0 = new float[n], rotJ = new float[n], shake = new float[n];
        bool[] alive = new bool[n], stuck = new bool[n];
        for (int j = 0; j < n; j++) rot0[j] = Random.Range(40f, 110f) * (Random.value < 0.5f ? -1f : 1f);
        float total = outerT + rattle + build;
        for (float t = 0f; t < total; t += Time.deltaTime)
        {
            for (int j = 0; j < n; j++)
            {
                SpriteRenderer r = copy[j];
                if (r == null) continue;
                if (!alive[j])
                {
                    if (circle == null || !circle.PenPassed(j)) continue;
                    alive[j] = true; bornAt[j] = t; born[j] = circle.MarkPos(j);
                    circle.LightMark(j);
                    SkillFx.Burst(born[j], 0.1f, 0.6f, SkillFx.A(Color.white, 0.9f), 0.18f);
                    SkillParticles.Burst(born[j], SkillFx.A(glow, 0.9f), 5, 1.1f, 0.3f, 0.05f);
                }
                float age = t - bornAt[j];
                float a = age < 0.25f ? (Random.value < 0.5f ? 0.15f : 0.95f) : 1f;   // 生まれたては、ちらつく
                float m0 = outerT + rattle + build * 0.6f * j / Mathf.Max(1, n);
                float m1 = m0 + build * 0.4f;
                Vector3 pull = home[j] - born[j];
                Vector3 pullN = pull.sqrMagnitude > 0.0001f ? pull.normalized : Vector3.up;
                Vector3 pos; float rot;
                if (t < m0)
                {
                    float amp = 0.015f + 0.03f * Mathf.Clamp01(age / 0.6f);
                    if (Random.value < 0.5f) { jit[j] = Random.insideUnitCircle * amp; rotJ[j] = Random.Range(-12f, 12f); }
                    pos = born[j] + (Vector3)jit[j]; rot = rot0[j] + rotJ[j];
                }
                else if (t < m1)
                {
                    float k = (t - m0) / (m1 - m0);
                    float back = k < 0.16f ? Mathf.Sin(k / 0.16f * Mathf.PI) * 0.06f : 0f;
                    float p = Mathf.Pow(Mathf.Clamp01((k - 0.16f) / 0.84f), 2.6f);
                    Vector3 side = new Vector3(-pullN.y, pullN.x, 0f) * ((j % 2 == 0) ? 1f : -1f);
                    pos = Vector3.Lerp(born[j], home[j], p) - pullN * back + side * Mathf.Sin(p * Mathf.PI) * 0.08f;
                    rot = rot0[j] * (1f - UiFx.OutCubic(Mathf.Clamp01(k * 1.25f)));
                    if (Time.frameCount % 3 == j % 3)
                        SkillFx.Beam(c, pos, SkillFx.A(Color.Lerp(glow, Color.white, 0.4f), Random.Range(0.15f, 0.4f)), 0.07f, 0.02f);
                }
                else
                {
                    if (!stuck[j])
                    {
                        stuck[j] = true; shake[j] = 0.16f;
                        if (circle != null) circle.Ratchet(360f / n);
                        SkillFx.Burst(home[j], 0.1f, 0.5f, SkillFx.A(Color.white, 0.85f), 0.14f);
                        SkillParticles.Burst(home[j], SkillFx.A(glow, 0.9f), 4, 1.1f, 0.25f, 0.05f);
                        CameraShake.Shake(0.01f, 0.05f);
                    }
                    shake[j] = Mathf.Max(0f, shake[j] - Time.deltaTime);
                    float sk = shake[j] / 0.16f;
                    pos = home[j] + pullN * 0.05f * Mathf.Sin((1f - sk) * Mathf.PI * 2f) * sk;
                    rot = 0f;
                }
                r.transform.position = pos;
                r.transform.rotation = shown[j] != null ? shown[j].transform.rotation * Quaternion.Euler(0f, 0f, rot) : Quaternion.Euler(0f, 0f, rot);
                // 緑の光の写し → くっつくと元の色へ
                Color col = Color.Lerp(Color.Lerp(glow, Color.white, 0.35f), Color.white, stuck[j] ? 1f - shake[j] / 0.16f : 0f);
                col.a = a;
                r.color = col;
            }
            yield return null;
        }
        // 組み上がった：ぶるっと震えて光り、本物の体に替わる
        for (int i = 0; i < n; i++) { if (copy[i] != null) Destroy(copy[i].gameObject); if (shown[i] != null) shown[i].enabled = true; }
        if (circle != null) { circle.Flash(); circle.SpinTo(200f, 200f); }
        SkillFx.Burst(c + Vector3.up * 0.3f, 0.4f, 1.8f, SkillFx.A(glow, 0.9f), 0.3f);
        SkillFx.Burst(c + Vector3.up * 0.3f, 0.8f, 1.4f, SkillFx.A(Color.white, 0.6f), 0.25f, SkillFx.Glow);
        Vector3 vis = visual != null ? visual.transform.localPosition : Vector3.zero;
        for (float t = 0f; t < done; t += Time.deltaTime)
        {
            float k = t / done;
            if (visual != null) visual.transform.localPosition = vis + (Vector3)(Random.insideUnitCircle * 0.04f * (1f - k));
            foreach (SpriteRenderer sr in shown) if (sr != null) sr.color = Color.Lerp(Color.Lerp(glow, Color.white, 0.6f), Color.white, k);
            yield return null;
        }
        if (visual != null) visual.transform.localPosition = vis;
        if (art != null) art.Join();
        circleAfter = circle;
    }

    // 緑の縁取り（絵の写しを 4 方向にずらして、緑一色で後ろに重ねる）
    void BuildOutline()
    {
        Material white = WhiteMaterial();
        Vector2[] dirs = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        foreach (SpriteRenderer src in bodies)
        {
            if (src == null) continue;
            float px = 1.2f / Mathf.Max(1f, src.sprite.pixelsPerUnit);
            foreach (Vector2 d in dirs)
            {
                GameObject o = new GameObject("AllyOutline");
                o.transform.SetParent(src.transform, false);
                o.transform.localPosition = (Vector3)(d * px);
                SpriteRenderer r = o.AddComponent<SpriteRenderer>();
                r.sprite = src.sprite; r.flipX = src.flipX; r.flipY = src.flipY;
                if (white != null) r.material = white;
                r.sortingLayerID = src.sortingLayerID; r.sortingOrder = src.sortingOrder - 1;
                r.color = new Color(glow.r, glow.g, glow.b, 0.9f);
                outlines.Add(r);
            }
        }
    }
    // 頭の上の小さな HP の棒（減っていくのが見えるように）
    void BuildHpBar()
    {
        float y = isLord ? 1.0f : 0.68f;
        hpBack = SkillFx.Make("AllyHpBack", SkillFx.Square, transform.position, 1f, new Color(0.05f, 0.07f, 0.05f, 0.85f), "Effect", 12, transform);
        hpBack.transform.localPosition = new Vector3(0f, y, 0f);
        hpBack.transform.localScale = new Vector3(0.62f, 0.09f, 1f);
        hpFill = SkillFx.Make("AllyHpFill", SkillFx.Square, transform.position, 1f, SkillFx.A(glow, 1f), "Effect", 13, transform);
        hpFill.transform.localPosition = new Vector3(0f, y, 0f);
        hpFill.transform.localScale = new Vector3(0.56f, 0.05f, 1f);
    }

    void UpdateHpBar()
    {
        if (hpFill == null) return;
        float k = Mathf.Clamp01(hp / Mathf.Max(1f, maxHp));
        float w = 0.56f * k;
        hpFill.transform.localScale = new Vector3(w, 0.05f, 1f);
        hpFill.transform.localPosition = new Vector3(-0.28f + w * 0.5f, hpBack.transform.localPosition.y, 0f);
        hpFill.color = k > 0.3f ? SkillFx.A(glow, 1f) : new Color(1f, 0.55f, 0.3f, 1f);
    }

    // 呼んだ人から leash より離れない
    Vector3 OwnerPos => owner != null && owner.IsAlive ? owner.Position : transform.position;
    bool OutOfLeash(Vector3 p) => leash > 0f && owner != null && owner.IsAlive && Vector2.Distance(p, owner.Position) > leash;

    static Material WhiteMaterial()
    {
        if (whiteMaterial == null)
        {
            Shader shader = Shader.Find("GUI/Text Shader");
            whiteMaterial = shader != null ? new Material(shader) : null;
        }
        return whiteMaterial;
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= life) { Vanish(); return; }
        if (ready && drainPerSecond > 0f && !dead)
        {
            hp -= maxHp * drainPerSecond * Time.deltaTime;
            if (hp <= 0f) { Vanish(); return; }
        }
        UpdateHpBar();
        if (headMark != null)
        {
            headMark.transform.position = transform.position + new Vector3(0f, (isLord ? 1.25f : 0.85f) + 0.04f * Mathf.Sin(age * 4f), 0f);
            headMark.transform.localRotation = Quaternion.Euler(0f, 0f, age * 60f);
            headMark.color = SkillFx.A(glow, 0.75f + 0.2f * Mathf.Sin(age * 6f));
        }
        // 縁取りの絵は本体に合わせる（レベルや向きで変わる）
        foreach (SpriteRenderer o in outlines)
            if (o != null && o.transform.parent != null)
            {
                SpriteRenderer src = o.transform.parent.GetComponent<SpriteRenderer>();
                if (src != null) { o.sprite = src.sprite; o.flipX = src.flipX; o.enabled = src.enabled; }
            }
        if (hurtFlash > 0f)
        {
            hurtFlash -= Time.deltaTime;
            foreach (SpriteRenderer sr in bodies) if (sr != null) sr.color = hurtFlash > 0f ? new Color(1f, 0.45f, 0.45f, 1f) : Color.white;
            if (hurtFlash > 0f) return;
        }
        // 消える前の数秒は点滅
        if (life - age < 2f)
            foreach (SpriteRenderer sr in bodies) if (sr != null) sr.color = Mathf.Repeat(age * 6f, 1f) < 0.5f ? new Color(1f, 1f, 1f, 0.5f) : Color.white;
        // 体が透けている間は、後ろの縁取りも消す（緑一色に見えてしまう）
        if (art != null) foreach (SpriteRenderer o in outlines) if (o != null && bodies[0] != null && bodies[0].color.a < 0.9f) o.enabled = false;
    }

    IEnumerator Brain()
    {
        yield return null;
        while (true)
        {
            Transform target = owner != null ? SkillTargeting.NearestOpponent(owner, transform.position, 7f) : null;
            if (target != null && OutOfLeash(target.position)) target = leash > 0f ? SkillTargeting.NearestOpponent(owner, OwnerPos, leash + 0.8f) : null;   // 遠い敵は追わない
            if (target == null) { Follow(); yield return null; continue; }
            Vector3 to = target.position - transform.position;
            float reach = kind == Kind.Boar ? 1.6f : 0.9f;
            if (to.magnitude > reach)
            {
                Move(to.normalized * speed);
                yield return null;
                continue;
            }
            switch (kind)
            {
                case Kind.Boar: yield return BoarCharge(target); break;
                case Kind.Crow: yield return CrowPeck(target); break;
                default: yield return WolfBite(target); break;
            }
        }
    }

    // 狼：身をかがめる → 飛びかかって噛む → 下がる
    IEnumerator WolfBite(Transform target)
    {
        if (parts != null) parts.PlaySkillPose(EnemyPartsVisual.SkillPose.Crouch, 0.3f, target.position);
        if (art != null) { art.Face(target.position.x - transform.position.x); art.Bite(0.25f, 0.18f, 0.3f); }
        yield return new WaitForSeconds(0.25f);
        if (target == null) yield break;
        Vector3 dir = (target.position - transform.position).normalized;
        for (float t = 0f; t < 0.16f; t += Time.deltaTime) { Move(dir * speed * 4f); yield return null; }
        Strike(dir, 0.9f, 0.6f);
        for (float t = 0f; t < 0.2f; t += Time.deltaTime) { backing = true; Move(-dir * speed * 1.5f); backing = false; yield return null; }
        yield return new WaitForSeconds(0.45f);
    }

    // 猪：地面をかく → 短く突っ込む（通った敵に当たる）→ 止まる
    IEnumerator BoarCharge(Transform target)
    {
        if (parts != null) parts.PlaySkillPose(EnemyPartsVisual.SkillPose.Crouch, 0.35f, target.position);
        if (art != null) { art.Face(target.position.x - transform.position.x); art.Charge(0.32f); }
        SkillParticles.Burst(transform.position + Vector3.down * 0.2f, new Color(0.7f, 0.6f, 0.45f, 0.8f), 6, 1.2f, 0.35f, 0.12f, -0.2f);
        yield return new WaitForSeconds(0.3f);
        if (target == null) yield break;
        Vector3 dir = (target.position - transform.position).normalized;
        if (art != null) art.Rush(0.34f);
        HashSet<Component> hit = new HashSet<Component>();
        for (float t = 0f; t < 0.28f; t += Time.deltaTime)
        {
            Move(dir * speed * 3.2f);
            if (Random.value < 0.5f) SkillParticles.Burst(transform.position + Vector3.down * 0.2f, new Color(0.7f, 0.6f, 0.45f, 0.7f), 2, 1f, 0.3f, 0.12f, -0.2f);
            foreach (Component c in SkillEffects.OpponentsIn(owner, transform.position, 0.7f))
            {
                if (hit.Contains(c)) continue;
                hit.Add(c);
                SkillEffects.Damage(owner, c, damage);
                SkillEffects.Push(c, dir, 1.2f);
                SkillParticles.Burst(SkillEffects.PosOf(c) + Vector3.up * 0.2f, glow, 8, 2f, 0.3f, 0.1f);
            }
            yield return null;
        }
        yield return new WaitForSeconds(0.6f);
    }

    // 鴉：飛び込んでつつく → 舞い戻る
    IEnumerator CrowPeck(Transform target)
    {
        if (parts != null) parts.PlaySkillPose(EnemyPartsVisual.SkillPose.Spread, 0.2f, target.position);
        if (art != null) { art.Face(target.position.x - transform.position.x); art.Bite(0.15f, 0.14f, 0.3f); }
        yield return new WaitForSeconds(0.15f);
        if (target == null) yield break;
        Vector3 dir = (target.position - transform.position).normalized;
        for (float t = 0f; t < 0.12f; t += Time.deltaTime) { Move(dir * speed * 4.5f); yield return null; }
        Strike(dir, 0.8f, 0.2f);
        Vector3 back = (-dir + Vector3.up * 0.8f).normalized;
        for (float t = 0f; t < 0.22f; t += Time.deltaTime) { backing = true; Move(back * speed * 2f); backing = false; yield return null; }
        yield return new WaitForSeconds(0.3f);
    }

    void Strike(Vector3 dir, float reach, float push)
    {
        foreach (Component c in SkillEffects.OpponentsIn(owner, transform.position, reach))
        {
            SkillEffects.Damage(owner, c, damage);
            SkillEffects.Push(c, dir, push);
        }
        SkillParticles.Burst(transform.position + Vector3.up * 0.2f, glow, 10, 2.5f, 0.3f, 0.1f);
    }

    void Follow()
    {
        Vector3 center = OwnerPos;
        wanderTimer -= Time.deltaTime;
        if (wanderTimer <= 0f)
        {
            wanderTimer = Random.Range(0.8f, 1.6f);
            float r = leash > 0f ? Mathf.Min(1.6f, leash * 0.5f) : 1.6f;
            wander = (Vector3)(Random.insideUnitCircle * r) + Vector3.up * 0.6f;
        }
        Vector3 to = center + wander - transform.position;
        if (to.magnitude > 0.2f) Move(to.normalized * speed * Mathf.Clamp01(to.magnitude / 1.5f));
    }

    bool backing;   // 敵を見たまま下がる（向きを変えない）
    void Move(Vector3 v)
    {
        Vector3 p = transform.position + v * Time.deltaTime;
        if (OutOfLeash(p))
        {
            // 綱の端：呼んだ人の方へ引き戻す（ぱっと戻さず、少しずつ）
            Vector3 o = owner.Position;
            Vector3 edge = o + (p - o).normalized * leash;
            p = Vector3.MoveTowards(p, edge, Mathf.Max(speed, 2f) * 2f * Time.deltaTime);
        }
        transform.position = p;
        if (art == null) EnemyVisualClone.Face(visual, v.x);
        else if (!backing) art.Face(v.x);
    }

    // 緑の葉と粒になってほどける
    void Vanish()
    {
        dead = true;
        Vector3 p = transform.position + Vector3.up * 0.3f;
        SkillParticles.Burst(p, glow, 16, 2f, 0.6f, 0.14f, -0.2f);
        for (int i = 0; i < 6; i++)
        {
            Vector3 a = p + (Vector3)(Random.insideUnitCircle * 0.3f);
            Vector3 d = new Vector3(Random.Range(-1f, 1f), Random.Range(0.1f, 1f), 0f).normalized;
            SkillFx.Beam(a, a + d * 0.3f, SkillFx.A(glow, 0.9f), 0.45f, 0.08f);
        }
        Destroy(gameObject);
    }
}
