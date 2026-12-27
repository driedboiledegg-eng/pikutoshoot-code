using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

// ★ 狐の「化かし」の分身（おとり）（2026-10-22。2026-11-14 作り直し §4-1）
//   ・プレイヤーの分身：近くの敵は、プレイヤーではなく分身へ向かう（EnemyController.MoveTarget）。攻撃を endure 回耐える。
//     頭の上に葉っぱ 1 枚、足元に残りの回数ぶんの狐火。叩かれるたびに狐火が 1 つ消えてぶれる。
//     消える時：葉っぱ 1 枚に戻ってひらひら落ちる → 白い煙 → 周りの敵がすくむ（ボス半分）
//   ・敵の分身（狐の写し）：タグ「Enemy」なので、プレイヤーの武器が写しも狙う。どの武器でも 1 撃で消える。影が無く尻尾が薄い。
//     本物の狐が倒れる・すくむと全部消える
public class SkillDecoy : MonoBehaviour
{
    static readonly List<SkillDecoy> all = new List<SkillDecoy>();

    ISkillCaster owner;
    bool enemySide;
    Vector3 emergeFrom, emergeTo;
    public const float EmergeTime = 0.35f, TiltTime = 0.45f;
    float attractRadius, lifetime, timer, moveSpeed, sway, stunSec, stunRadius, wobble;
    int endure;
    bool popped, emerging;
    SpriteRenderer[] renderers;
    SpriteRenderer leaf;
    readonly List<SpriteRenderer> fires = new List<SpriteRenderer>();
    Color tint = new Color(1f, 1f, 1f, 0.6f), fireColor, leafColor;

    // 敵が向かう先：近くにあるプレイヤーの分身（無ければ null）
    public static Transform NearestFor(Vector3 pos, bool forEnemySide)
    {
        Transform best = null;
        float bestDist = float.MaxValue;
        foreach (SkillDecoy d in all)
        {
            if (d == null || d.popped || d.enemySide == forEnemySide) continue;
            float dist = Vector2.Distance(pos, d.transform.position);
            if (dist <= d.attractRadius && dist < bestDist) { bestDist = dist; best = d.transform; }
        }
        return best;
    }

    // ★ 敵の分身（タグ Enemy）のうち、maxRange より近い物（プレイヤーの武器・スキルが狙う。無ければ null）
    public static Transform NearestEnemySide(Vector3 pos, float maxRange)
    {
        Transform best = null;
        float bd = maxRange;
        foreach (SkillDecoy d in all)
        {
            if (d == null || d.popped || !d.enemySide) continue;
            float dist = Vector2.Distance(pos, d.transform.position);
            if (dist < bd) { bd = dist; best = d.transform; }
        }
        return best;
    }

    public static void AddEnemySide(List<GameObject> list)
    {
        foreach (SkillDecoy d in all)
            if (d != null && !d.popped && d.enemySide) list.Add(d.gameObject);
    }

    // ★ 近くのプレイヤーの分身（身代わりの群れ）
    public static SkillDecoy NearestPlayerSide(Vector3 pos, float radius)
    {
        SkillDecoy best = null;
        float bd = radius;
        foreach (SkillDecoy d in all)
        {
            if (d == null || d.popped || d.enemySide) continue;
            float dist = Vector2.Distance(pos, d.transform.position);
            if (dist <= bd) { bd = dist; best = d; }
        }
        return best;
    }

    // 代わりに攻撃を受ける（1 回ぶん耐える。耐えきれなければ消える）
    public void Absorb() => Hit();
    public bool Alive => !popped && this != null;
    public bool EnemySide => enemySide;

    // ★ 2026-11-14 攻撃を 1 回受けた：狐火が 1 つ消えてぶれる。残りが無ければ消える
    public void Hit()
    {
        if (popped || emerging) return;
        endure--;
        wobble = 0.25f;
        if (fires.Count > 0)
        {
            SpriteRenderer f = fires[fires.Count - 1];
            fires.RemoveAt(fires.Count - 1);
            if (f != null) { SkillParticles.Burst(f.transform.position, fireColor, 6, 1.2f, 0.3f, 0.07f); Destroy(f.gameObject); }
        }
        if (endure <= 0) Pop();
    }

    // pos：出す場所　endure：耐える回数　stunSec/stunRadius：消える時に周りをすくませる（0 なら無し）　from：ここから飛び出す（敵の写し）
    public static SkillDecoy Spawn(ISkillCaster owner, Vector3 pos, float lifetime, float attractRadius, float moveSpeed,
                                   int endure, float stunSec, float stunRadius, Color fireColor, Color leafColor, Vector3? from = null)
    {
        GameObject obj = new GameObject("FoxDecoy_Auto");
        obj.transform.position = from ?? pos;
        SkillDecoy d = obj.AddComponent<SkillDecoy>();
        d.owner = owner;
        d.enemySide = owner != null && owner.IsEnemySide;
        d.lifetime = lifetime;
        d.attractRadius = attractRadius;
        d.moveSpeed = moveSpeed;
        d.endure = Mathf.Max(1, endure);
        d.stunSec = stunSec; d.stunRadius = stunRadius;
        d.fireColor = fireColor; d.leafColor = leafColor;
        d.sway = Random.Range(0f, 10f);
        d.emergeFrom = from ?? pos;
        d.emergeTo = pos;
        d.emerging = from.HasValue;
        d.CopyLook(owner != null ? owner.Transform : null);
        if (!d.enemySide) d.Decorate();

        // 当たり判定：敵の分身はプレイヤーの弾が、プレイヤーの分身は敵の弾が当たると 1 回ぶん受ける
        if (d.enemySide) obj.tag = "Enemy";
        CircleCollider2D col = obj.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.35f;
        Rigidbody2D rb = obj.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        return d;
    }

    void CopyLook(Transform source)
    {
        if (source == null) return;
        SortingGroup srcGroup = source.GetComponentInChildren<SortingGroup>();
        if (srcGroup != null)
        {
            SortingGroup g = gameObject.AddComponent<SortingGroup>();
            g.sortingLayerID = srcGroup.sortingLayerID;
            g.sortingOrder = srcGroup.sortingOrder;
        }
        EnemyPartsVisual parts = source.GetComponent<EnemyPartsVisual>();
        // ★ 2026-11-14 プレイヤーは結晶の絵（SlimeVisual）だけを写す（武器の輪のルーン文字・足元の光・印は写さない）
        PlayerSlimeVisual crystal = source.GetComponent<PlayerSlimeVisual>();

        List<SpriteRenderer> copies = new List<SpriteRenderer>();
        // ★ 2026-12-26 コードで描く敵：今の絵をそのまま写す（本物と同じ動きをする。影は付けない）
        figure = CodeFigureView.For(source.GetComponent<EnemyController>());
        if (figure != null && enemySide && figure.IsFox)   // ★ 2026-12-26 狐の写し：自分で駆けて、自分で止まる
        {
            shade = FoxShade.Create(transform, figure.Picture, figure.Feet - source.position, figure.transform.localScale.x < 0f ? -1f : 1f);
            renderers = new[] { shade.Picture };
            return;
        }
        if (figure != null && figure.Picture != null)
        {
            SpriteRenderer pic = figure.Picture, r = new GameObject("Figure").AddComponent<SpriteRenderer>();
            r.transform.SetParent(transform, false);
            r.transform.localPosition = figure.Feet - source.position; r.transform.localScale = figure.transform.localScale;
            r.sprite = pic.sprite; r.sharedMaterial = pic.sharedMaterial; r.sortingLayerID = pic.sortingLayerID; r.sortingOrder = pic.sortingOrder;
            r.color = tint;
            renderers = new[] { r };
            return;
        }
        foreach (SpriteRenderer src in source.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!src.enabled || src.sprite == null || !src.gameObject.activeInHierarchy) continue;
            if (crystal != null && src != crystal.BodyRenderer) continue;
            if (src.GetComponentInParent<OrbitRingRenderer>() != null) continue;
            if (src.GetComponentInParent<RallyGlow>() != null) continue;
            // ★ 本体だけを写す（周りを回る武器・その光・魂の火の光は写さない）
            if (src.GetComponentInParent<WeaponBase>() != null) continue;
            if (src.name.StartsWith("HeldWeapon") || src.name.StartsWith("Charge") || src.name.StartsWith("Release")) continue;
            if (src.name == "SoulLight" || src.name.StartsWith("Skill") || src.name == "GuardGlow" || src.name == "DodgeRing") continue;
            GameObject c = new GameObject(src.name);
            c.transform.SetParent(transform, false);
            c.transform.localPosition = source.InverseTransformPoint(src.transform.position);
            c.transform.localRotation = Quaternion.Inverse(source.rotation) * src.transform.rotation;
            c.transform.localScale = src.transform.lossyScale;
            SpriteRenderer r = c.AddComponent<SpriteRenderer>();
            r.sprite = src.sprite;
            r.flipX = src.flipX; r.flipY = src.flipY;
            r.sharedMaterial = src.sharedMaterial;
            r.sortingLayerID = src.sortingLayerID;
            r.sortingOrder = src.sortingOrder;
            Color col = src.color * tint;
            // ★ 敵の写し：尻尾を薄くして見分けられるように（影は付けない）
            if (enemySide && parts != null && parts.RoleOf(src) == EnemyPartsVisual.Role.Tail) col.a *= 0.45f;
            r.color = col;
            copies.Add(r);
        }
        renderers = copies.ToArray();
    }

    // プレイヤーの分身：頭の上に葉っぱ 1 枚、足元に残りの回数ぶんの狐火
    void Decorate()
    {
        leaf = SkillFx.Make("Leaf", SkillFx.Glow, transform.position + Vector3.up * 0.95f, 0.2f, leafColor, "Effect", 12, transform);
        float native = leaf.sprite.bounds.size.x;
        leaf.transform.localScale = new Vector3(0.2f / native, 0.1f / native, 1f);
        leaf.transform.localRotation = Quaternion.Euler(0f, 0f, 25f);
        for (int i = 0; i < endure; i++)
            fires.Add(SkillFx.Make("FootFire", SkillFx.Glow, transform.position, 0.14f, fireColor, "Effect", 11, transform));
    }

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    void Update()
    {
        timer += Time.deltaTime;
        if (wobble > 0f) wobble -= Time.deltaTime;
        if (shade == null && figure != null && renderers.Length > 0 && renderers[0] != null) renderers[0].transform.localScale = figure.transform.localScale;   // 本物が振り向いたら一緒に

        // ★ 敵の写し：本物の狐が倒れた・すくんだら消える
        if (enemySide && owner is EnemySkillCaster ec && (ec.Enemy == null || ec.Enemy.IsDeadNow || (ec.Enemy.Status != null && ec.Enemy.Status.Stunned)))
        {
            Pop();
            return;
        }

        // 敵の写しは本体から飛び出す
        if (emerging)
        {
            float k = Mathf.Clamp01(timer / EmergeTime);
            float e = 1f - (1f - k) * (1f - k);
            // 敵の写しは跳ねて飛び出す。プレイヤーの分身は本体から横へすべり出る
            transform.position = Vector3.Lerp(emergeFrom, emergeTo, e) + (enemySide ? Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.35f : Vector3.zero);
            if (shade != null) shade.Move((emergeTo - emergeFrom) / EmergeTime * Time.deltaTime, Time.deltaTime); else SetAlpha(Mathf.Lerp(1f, 0.6f, k));
            if (!enemySide && Random.value < 0.4f) SkillFx.Burst(transform.position, 0.3f, 0.7f, new Color(1f, 1f, 1f, 0.3f), 0.3f, SkillFx.Glow);
            if (k >= 1f) emerging = false;
            return;
        }

        if (shade != null) { Skit(); return; }
        // 敵の分身は、狐のようにジグザグにプレイヤーへ寄っていく
        if (enemySide && moveSpeed > 0f)
        {
            PlayerController p = PlayerController.Current;
            if (p != null)
            {
                Vector2 fwd = (p.transform.position - transform.position).normalized;
                Vector2 side = new Vector2(-fwd.y, fwd.x) * Mathf.Sin((timer + sway) * 3f) * 0.6f;
                if (Vector2.Distance(p.transform.position, transform.position) > 0.6f)
                    transform.position += (Vector3)((fwd + side).normalized * moveSpeed * Time.deltaTime);
            }
        }

        // ゆらゆら（分身らしく）。叩かれた直後はぶれる
        float a = 0.5f + 0.1f * Mathf.Sin(timer * 6f);
        float fade = Mathf.Clamp01((lifetime - timer) / 0.4f);
        SetAlpha(a * fade);
        Vector3 jitter = wobble > 0f ? (Vector3)(Random.insideUnitCircle * 0.06f * (wobble / 0.25f)) : Vector3.zero;
        if (renderers != null) foreach (SpriteRenderer r in renderers) if (r != null) r.transform.localPosition += jitter - lastJitter;
        lastJitter = jitter;

        // 葉っぱ・狐火
        if (leaf != null)
        {
            leaf.transform.position = transform.position + new Vector3(0.08f * Mathf.Sin(timer * 2.5f), 0.95f + 0.04f * Mathf.Sin(timer * 4f), 0f);
            leaf.transform.localRotation = Quaternion.Euler(0f, 0f, 25f + 12f * Mathf.Sin(timer * 3f));
            leaf.color = SkillFx.A(leafColor, fade);
        }
        for (int i = 0; i < fires.Count; i++)
        {
            SpriteRenderer f = fires[i];
            if (f == null) continue;
            float ang = (i * 360f / Mathf.Max(1, fires.Count) + timer * 90f) * Mathf.Deg2Rad;
            f.transform.position = transform.position + new Vector3(Mathf.Cos(ang) * 0.38f, -0.32f + Mathf.Sin(ang) * 0.12f, 0f);
            SkillFx.SetDiameter(f, 0.13f + 0.04f * Mathf.Sin(timer * 14f + i * 2f));
            f.color = SkillFx.A(fireColor, 0.9f * fade);
        }

        if (timer >= lifetime) Pop();
    }
    Vector3 lastJitter;
    CodeFigureView figure;
    FoxShade shade; float skit = TiltTime, skitAngle, skitSide; bool skitting;
    // 狐の写しの動き：弾けた後は本物と一緒に首をかしげ、それぞれの向きへ駆けては止まる（速さの平均は前と同じくらい）
    void Skit()
    {
        Vector2 step = Vector2.zero; PlayerController p = PlayerController.Current; skit -= Time.deltaTime;
        if (skit <= 0f)
        {
            skitting = !skitting; if (skitSide == 0f) skitSide = emergeTo.x < emergeFrom.x ? -1f : 1f;
            if (skitting) { skitAngle = Random.Range(28f, 58f) * skitSide; skitSide = -skitSide; }
            skit = skitting ? Random.Range(0.6f, 0.95f) : Random.Range(0.4f, 0.65f);
        }
        if (skitting && p != null)
        {
            Vector2 to = p.transform.position - transform.position;
            if (to.magnitude > 0.8f) step = (Vector2)(Quaternion.Euler(0f, 0f, skitAngle * Mathf.Clamp01((to.magnitude - 0.8f) / 1.5f)) * (Vector3)to.normalized) * moveSpeed * 2.1f * Time.deltaTime;
        }
        transform.position += (Vector3)step; shade.Move(step, Time.deltaTime);
        if (timer > lifetime - 0.4f) shade.Picture.enabled = ((int)(timer * 20f) & 1) == 0;
        if (timer >= lifetime) Pop();
    }

    void SetAlpha(float a)
    {
        if (renderers == null) return;
        foreach (SpriteRenderer r in renderers)
            if (r != null) { Color c = r.color; c.a = a * (enemySide ? (c.a < 0.3f ? 0.45f : 1f) : 1f); r.color = c; }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (popped || emerging) return;
        WeaponProjectile proj = other.GetComponent<WeaponProjectile>();
        if (proj == null) return;
        if (enemySide && !proj.isEnemyProjectile) Hit();
        else if (!enemySide && proj.isEnemyProjectile) { Destroy(proj.gameObject); Hit(); }   // 敵の弾を代わりに受ける
    }

    // 消える：プレイヤーの分身は葉っぱに戻って落ち、白い煙 → 周りの敵がすくむ。敵の写しは煙だけ
    void Pop()
    {
        if (popped) return;
        popped = true;
        Vector3 pos = transform.position;
        if (!enemySide)
        {
            foreach (SpriteRenderer f in fires) if (f != null) Destroy(f.gameObject);
            fires.Clear();
            if (renderers != null) foreach (SpriteRenderer r in renderers) if (r != null) r.enabled = false;
            SkillFx.Burst(pos + Vector3.up * 0.3f, 0.6f, 1.3f, new Color(1f, 1f, 1f, 0.5f), 0.25f, SkillFx.Glow, "Effect", 12);
            if (leaf != null) { leaf.transform.SetParent(null, true); StartCoroutine(LeafFall(leaf, pos)); leaf = null; }
            else FinishPop(pos);
            Destroy(gameObject, 0.7f);
            return;
        }
        if (shade != null) { WildDots.Burst(WildDots.Kind.Leaf, pos + Vector3.up * 0.1f, 12, 1.9f, 0.8f, 0.3f); Destroy(gameObject); return; }   // 葉に戻る
        SkillFx.Burst(pos, 0.3f, 1.6f, new Color(0.9f, 0.9f, 1f, 0.8f), 0.35f, SkillFx.Glow);
        SkillParticles.Burst(pos, new Color(0.7f, 0.6f, 0.45f, 0.7f), 10, 2f, 0.4f, 0.16f, -0.2f);
        Destroy(gameObject);
    }

    System.Collections.IEnumerator LeafFall(SpriteRenderer lf, Vector3 pos)
    {
        Vector3 from = lf.transform.position;
        for (float t = 0f; t < 0.45f && lf != null; t += Time.deltaTime)
        {
            float k = t / 0.45f;
            lf.transform.position = new Vector3(from.x + Mathf.Sin(k * Mathf.PI * 2.5f) * 0.18f, Mathf.Lerp(from.y, pos.y - 0.25f, k), 0f);
            lf.transform.localRotation = Quaternion.Euler(0f, 0f, 25f + Mathf.Sin(k * 12f) * 40f);
            yield return null;
        }
        if (lf != null) Destroy(lf.gameObject);
        FinishPop(pos);
    }

    void FinishPop(Vector3 pos)
    {
        SkillFx.Burst(pos, 0.3f, 1.6f, new Color(1f, 1f, 1f, 0.75f), 0.45f, SkillFx.Glow, "Effect", 12);
        SkillParticles.Burst(pos, new Color(0.95f, 0.95f, 1f, 0.7f), 16, 1.8f, 0.6f, 0.22f, -0.25f);
        if (stunSec > 0f && stunRadius > 0f)
        {
            SkillFx.Burst(pos, 0.4f, stunRadius * 2f, SkillFx.A(fireColor, 0.6f), 0.35f);
            foreach (Component t in SkillEffects.OpponentsIn(owner, pos, stunRadius))
                SkillEffects.Stun(owner, t, stunSec);   // ボスは半分（Stun の中で）
        }
    }
}
