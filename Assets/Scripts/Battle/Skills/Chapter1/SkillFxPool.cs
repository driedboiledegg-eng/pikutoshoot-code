using UnityEngine;
using System.Collections.Generic;

// ★ 2026-11-14 演出の部品の使い回し（docs/CHAPTER1_SKILL_REDESIGN.md §2-2）
//   広がる輪・光（SkillFx.Burst）、光の筋（SkillFx.Beam）、はじける粒（SkillParticles.Burst）は、出すたびに作って捨てるのをやめ、
//   使い終わった物をここに戻して次に使う。同時に出せる数に上限があり、超えたら古い物から消す（残像・降る星なども Burst を通るので同じ上限）
public static class SkillFxPool
{
    public const int MaxSprites = 72;      // 同時に出ている輪・光・筋・残像
    public const int MaxParticles = 36;    // 同時に出ているはじける粒

    static Transform root;
    static readonly Stack<GameObject> sprites = new Stack<GameObject>();
    static readonly List<GameObject> activeSprites = new List<GameObject>();
    static readonly Stack<ParticleSystem> particles = new Stack<ParticleSystem>();
    static readonly List<ParticleSystem> activeParticles = new List<ParticleSystem>();

    static Transform Root
    {
        get
        {
            if (root == null) { root = new GameObject("SkillFxPool").transform; root.gameObject.SetActive(false); }
            return root;
        }
    }

    // ─── 絵（SpriteRenderer 1 枚）───
    public static SpriteRenderer GetSprite(string name)
    {
        GameObject g = null;
        while (sprites.Count > 0 && g == null) g = sprites.Pop();
        if (g == null)
        {
            g = new GameObject(name);
            g.AddComponent<SpriteRenderer>();
            g.AddComponent<PooledFx>();
        }
        else g.name = name;
        g.transform.SetParent(null, false);
        g.transform.localScale = Vector3.one;
        g.transform.rotation = Quaternion.identity;
        g.SetActive(true);
        SpriteRenderer sr = g.GetComponent<SpriteRenderer>();
        sr.flipX = sr.flipY = false;
        sr.maskInteraction = SpriteMaskInteraction.None;
        sr.drawMode = SpriteDrawMode.Simple;   // ★ 2026-12-09 寝かせたドットの輪の後でも、ふつうの伸ばし方に戻す
        sr.enabled = true;
        activeSprites.RemoveAll(x => x == null);
        activeSprites.Add(g);
        // 上限を超えたら、いちばん古い物を終わらせる
        while (activeSprites.Count > MaxSprites)
        {
            GameObject old = activeSprites[0];
            activeSprites.RemoveAt(0);
            if (old != null && old != g) ReturnSprite(old);
        }
        return sr;
    }

    public static void ReturnSprite(GameObject g)
    {
        if (g == null) return;
        activeSprites.Remove(g);
        if (root == null || !Application.isPlaying) { Object.Destroy(g); return; }
        foreach (SkillFxAnim a in g.GetComponents<SkillFxAnim>()) a.enabled = false;
        foreach (SkillBeamFade b in g.GetComponents<SkillBeamFade>()) b.enabled = false;
        g.transform.SetParent(Root, false);
        g.SetActive(false);
        sprites.Push(g);
    }

    // ─── はじける粒（ParticleSystem）───
    public static ParticleSystem GetParticles(string name)
    {
        ParticleSystem ps = null;
        while (particles.Count > 0 && ps == null) ps = particles.Pop();
        bool fresh = ps == null;
        if (fresh)
        {
            GameObject g = new GameObject(name);
            ps = g.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            g.AddComponent<PooledFx>();
        }
        else { ps.name = name; ps.Clear(true); }
        ps.transform.SetParent(null, false);
        ps.gameObject.SetActive(true);
        activeParticles.RemoveAll(x => x == null);
        activeParticles.Add(ps);
        while (activeParticles.Count > MaxParticles)
        {
            ParticleSystem old = activeParticles[0];
            activeParticles.RemoveAt(0);
            if (old != null && old != ps) ReturnParticles(old);
        }
        return ps;
    }

    public static void ReturnParticles(ParticleSystem ps)
    {
        if (ps == null) return;
        activeParticles.Remove(ps);
        if (root == null || !Application.isPlaying) { Object.Destroy(ps.gameObject); return; }
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ps.transform.SetParent(Root, false);
        ps.gameObject.SetActive(false);
        particles.Push(ps);
    }

    // 今出ている数（PERFORMANCE.md の確かめ方で見る）
    public static int ActiveSprites => activeSprites.Count;
    public static int ActiveParticles => activeParticles.Count;
}

// ★ プールの物に付く印。時間が来たら自分で戻る（ParticleSystem 用。絵は SkillFxAnim／SkillBeamFade が戻す）
public class PooledFx : MonoBehaviour
{
    float returnAt = -1f;
    public void ReturnAfter(float seconds) { returnAt = Time.time + seconds; }
    public void CancelReturn() { returnAt = -1f; }

    void Update()
    {
        if (returnAt < 0f || Time.time < returnAt) return;
        returnAt = -1f;
        ParticleSystem ps = GetComponent<ParticleSystem>();
        if (ps != null) SkillFxPool.ReturnParticles(ps);
        else SkillFxPool.ReturnSprite(gameObject);
    }

    void OnDestroy()
    {
        // 親ごと消された時（使い手に付けていた物など）：プールの数から外す
    }
}
