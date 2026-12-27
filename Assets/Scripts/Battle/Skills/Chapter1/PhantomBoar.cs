using UnityEngine;
using System.Collections.Generic;

// ★ 幻の猪：まっすぐ走り、通った相手にダメージ＋すくませる（1体につき1回）
//   2026-11-14 作り直し：はじき飛ばし・衝撃波をやめ、「一直線に止める」役に。
//   せり上がった絵をそのまま引き継いで走る（Setup の body）。走る間は小さく跳ね、猪の絵の写しの残像と土ぼこりの尾を引く。
//   当たりは専用（相手が白く光る → 小さな衝撃の輪 → すくみの星は SkillStatusVisual が出す）。画面の揺れは 1 回の使用で最初の 1 体だけ
public class PhantomBoar : MonoBehaviour
{
    // 1 回の使用で走る猪が共有する物（Lv3 の 2 頭でも揺れは 1 回）
    public class Run { public bool shaken; }

    ISkillCaster owner;
    Vector2 dir;
    float speed, length, hitRadius, damage, moved, stun, push, t, trailTick, fade = -1f;
    Color color;
    SpriteRenderer sr;
    Run run;
    readonly HashSet<Component> hits = new HashSet<Component>();

    const float BounceHeight = 0.05f, BouncePerSec = 12f, TrailGap = 0.035f, TrailAlpha = 0.3f, TrailLife = 0.2f;

    // body：せり上がった絵（あればそのまま使う。無ければ sprite から作る）　layer/order：描く層（狙いが上なら使い手の後ろ）
    public void Setup(ISkillCaster owner, Vector2 dir, float speed, float length, float hitRadius, float damage,
                      SpriteRenderer body, Sprite sprite, float size, Color color, float stun, Run run,
                      string layer = "Effect", int order = 4, float push = 0f)
    {
        this.push = push;
        this.owner = owner; this.dir = dir; this.speed = speed; this.length = length;
        this.hitRadius = hitRadius; this.damage = damage; this.stun = stun; this.color = color;
        this.run = run ?? new Run();
        if (body != null)
        {
            sr = body;
            transform.position = body.transform.position;
            body.transform.SetParent(transform, true);
            body.transform.localRotation = Quaternion.identity;
            body.transform.localPosition = Vector3.zero;
        }
        else
        {
            sr = SkillFx.Make("Body", sprite != null ? sprite : SkillFx.Glow, transform.position, size, color, layer, order, transform);
            if (dir.x < 0f) sr.flipX = true; // 走る向きを向く（絵は右向き前提）
        }
        if (PhantomBoarArt.On) sr.transform.localScale = Vector3.one;
        sr.color = color;
        RenderLayers.Set(sr, layer);
        sr.sortingOrder = order;
    }

    void Update()
    {
        if (sr == null) { Destroy(gameObject); return; }
        t += Time.deltaTime;

        // 走り切って画面の内に止まった時：薄くなって消える
        if (fade >= 0f)
        {
            fade += Time.deltaTime;
            sr.color = SkillFx.A(color, color.a * (1f - Mathf.Clamp01(fade / 0.2f)));
            if (fade >= 0.2f) Destroy(gameObject);
            return;
        }

        float step = speed * Time.deltaTime;
        transform.position += (Vector3)(dir * step);
        moved += step;

        // 小さく上下に跳ねる（コードで描いた猪は、駆ける絵の中で跳ねる）
        if (PhantomBoarArt.On) sr.sprite = PhantomBoarArt.Run(moved, dir);
        else sr.transform.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(t * BouncePerSec * Mathf.PI)) * BounceHeight, 0f);

        // 残像：猪の絵の写し
        trailTick += Time.deltaTime;
        if (trailTick >= TrailGap)
        {
            trailTick -= TrailGap;
            SpriteRenderer ghost = SkillFx.Make("BoarTrail_Auto", sr.sprite, sr.transform.position, 1f, SkillFx.A(color, TrailAlpha),
                RenderLayers.GetName(sr), sr.sortingOrder - 1);
            ghost.flipX = sr.flipX;
            ghost.transform.localScale = sr.transform.lossyScale;
            SkillFxAnim anim = ghost.gameObject.AddComponent<SkillFxAnim>();
            float w = sr.bounds.size.x;
            anim.Play(w, w, TrailLife);
        }
        // 足元に土ぼこりの尾
        if (Random.value < 0.6f)
            SkillFx.Burst(transform.position + Vector3.down * (sr.bounds.size.y * 0.4f) - (Vector3)(dir * 0.2f), 0.2f, 0.6f,
                new Color(0.7f, 0.6f, 0.45f, 0.55f), 0.3f, SkillFx.Glow, "Shadow", 4);

        foreach (Component c in SkillEffects.OpponentsIn(owner, transform.position, hitRadius))
        {
            if (hits.Contains(c)) continue;
            hits.Add(c);
            SkillEffects.Damage(owner, c, damage);
            if (push > 0f) SkillEffects.Push(c, dir, push);   // ★ 2026-12-08 走る向きへ押し返す（ボスは押されにくい。続けて押すほど効きにくい）
            if (stun > 0f) SkillEffects.Stun(owner, c, stun);   // ★ 通った敵をすくませる（ボスは半分。星は SkillStatusVisual）
            Vector3 p = SkillEffects.PosOf(c);
            // 専用の当たり：白く光る → 小さな衝撃の輪
            EnemyVisualController v = c.GetComponent<EnemyVisualController>();
            if (v != null) v.Flash(0.15f);
            SkillFx.Burst(p + Vector3.up * 0.2f, 0.2f, 1.1f, SkillFx.A(Color.white, 0.85f), 0.22f, SkillFx.Ring);
            SkillParticles.Burst(p, PhantomBoarArt.On ? PhantomBoarArt.Tone : color, 8, 2.5f, 0.35f, 0.13f);
            if (!run.shaken) { run.shaken = true; CameraShake.Shake(0.08f, 0.12f); }
        }

        if (moved >= length)
        {
            // 走り切ったら消える。画面の内で止まる時だけ、薄くして消す
            Camera cam = Camera.main;
            Vector3 vp = cam != null ? cam.WorldToViewportPoint(transform.position) : new Vector3(-1f, -1f, 0f);
            bool onScreen = vp.x > -0.05f && vp.x < 1.05f && vp.y > -0.05f && vp.y < 1.05f;
            if (onScreen) fade = 0f; else Destroy(gameObject);
        }
    }
}
