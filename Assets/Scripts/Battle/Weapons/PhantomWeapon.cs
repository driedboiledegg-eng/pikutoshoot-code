using UnityEngine;
using System.Collections;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 分身の幻影の見た目と寿命（2026-10-29。WeaponSlotManager.SpawnPhantom が付ける。2026-11-14 作り直し：docs/CHAPTER2_SKILL_REDESIGN.md §10）
//   ・現れる時：金色に透けた写しが出て、くるっと向きを変えて逆回りに回り始める
//   ・いる間：金色に透けて、ゆっくり明滅する。元の武器とすれ違う時にきらっと光が交わる
//   ・最後の 1 秒：ちらつき、金の粒になって消える
//   ・★ 2026-12-12 分身は「写し身」（MakeCopy）：出た瞬間は真っ白 → すける水色と後ろの水色の光。終わりは本物へ戻って重なり、ぱっと光る（MergeBack）
//   ・Lv5 突進：消える前に止まって近い敵の方を向き、金色の尾を引いて突っ込み、通った敵に当たる（Dash）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class PhantomWeapon : MonoBehaviour
{
    const float FadeTime = 1f;
    WeaponBase weapon, source;
    SpriteRenderer sr;
    Color tint;
    float until, born, lastCross = -1f, lastTrail;
    bool dashing, keep;
    // ★ 2026-12-12 写し身（分身：本物の武器からはがれ出た写し）。すける水色の体に白いふち、後ろに水色の光。
    //   出た瞬間は真っ白（本物から抜け出た光）→ 水色に落ち着く。終わりは本物へ戻って重なり、ぱっと光って消える
    bool copy, merging;
    Color glowColor;
    SpriteRenderer rim;
    public void MakeCopy(Color glow)
    {
        copy = true;
        glowColor = glow;
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (sr == null) return;
        GameObject g = new GameObject("CopyGlow");
        g.transform.SetParent(sr.transform, false);
        g.transform.localScale = Vector3.one * 1.22f;
        rim = g.AddComponent<SpriteRenderer>();
        rim.sprite = sr.sprite;
        rim.sortingLayerID = sr.sortingLayerID;
        rim.sortingOrder = sr.sortingOrder - 2;
        rim.color = SkillFx.A(glow, 0f);
        TintOutline();
    }
    // 縁取り（WeaponOutline。武器の Start で後から付く）を写しの色に。白いままだと、すける体から透けて灰色に見えた
    bool outlineTinted;
    void TintOutline()
    {
        WeaponOutline o = GetComponent<WeaponOutline>();
        if (o == null) return;
        o.outlineColor = new Color(0.8f, 1f, 1f, 1f);
        o.outlinePixels = 1.4f;
        outlineTinted = true;
    }

    public static PhantomWeapon Attach(WeaponBase w, float duration, Color tint, WeaponBase source = null)
    {
        if (w == null) return null;
        PhantomWeapon p = w.gameObject.AddComponent<PhantomWeapon>();
        p.weapon = w;
        p.source = source;
        p.tint = tint;
        p.born = Time.time;
        p.until = Time.time + duration;
        SkillFx.Burst(w.transform.position, 0.3f, 1.4f, SkillFx.A(tint, 0.8f), 0.3f, SkillFx.Glow);
        SkillParticles.Burst(w.transform.position, tint, 12, 2.5f, 0.35f, 0.1f);
        p.StartCoroutine(p.TurnAround());
        return p;
    }

    // 現れた時、くるっと向きを変える（鏡の写しが向きを反すように）
    IEnumerator TurnAround()
    {
        for (float t = 0f; t < 0.25f; t += Time.deltaTime)
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            if (sr != null) sr.transform.localScale = new Vector3(Mathf.Cos(t / 0.25f * Mathf.PI) < 0f ? -Mathf.Abs(sr.transform.localScale.x) : Mathf.Abs(sr.transform.localScale.x), sr.transform.localScale.y, 1f);
            yield return null;
        }
        if (sr != null) sr.transform.localScale = new Vector3(Mathf.Abs(sr.transform.localScale.x), sr.transform.localScale.y, 1f);
    }

    public float Left => until - Time.time;
    // ★ 2026-11-16 総掛かりの号令：分身の幻影（SplitImageSkill の物。白枝の近衛剣などの分身の剣は source が無い）も加わる
    public WeaponBase Weapon => weapon;
    public bool IsSplitImage => source != null;
    public bool Dashing => dashing;
    // 寿命を止める（突進に入る時）
    public void Hold() { keep = true; }

    void Start() => sr = GetComponent<SpriteRenderer>();

    void LateUpdate()
    {
        if (dashing) return;
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        float left = until - Time.time;
        float appear = copy ? 1f : Mathf.Clamp01((Time.time - born) / 0.25f);
        float fade = keep || copy ? 1f : Mathf.Clamp01(left / FadeTime);
        // 最後の 1 秒はちらつく（写しはやさしく。終わりに本物へ戻るので薄くしない）
        float flicker = !keep && left < FadeTime ? (Mathf.Repeat(Time.time * 12f, 1f) < 0.5f ? 1f : (copy ? 0.65f : 0.45f)) : 1f;
        float a = (copy ? 0.93f + 0.05f * Mathf.Sin(Time.time * 6f) : 0.55f + 0.15f * Mathf.Sin(Time.time * 6f)) * appear * fade * flicker;
        // 写し：出た瞬間は真っ白 → 0.35 秒で水色に落ち着く
        float white = copy ? 1f - Mathf.Clamp01((Time.time - born) / 0.35f) : 0f;
        Color body = Color.Lerp(tint, Color.white, white);
        if (sr != null) sr.color = new Color(body.r, body.g, body.b, Mathf.Max(a, white));
        if (copy && !outlineTinted) TintOutline();
        if (rim != null && sr != null)
        {
            rim.sprite = sr.sprite; rim.flipX = sr.flipX; rim.flipY = sr.flipY;
            rim.sortingLayerID = sr.sortingLayerID;
            rim.sortingOrder = sr.sortingOrder - 2;   // 縁取り（-1）よりも奥
            rim.color = SkillFx.A(glowColor, (0.55f + 0.15f * Mathf.Sin(Time.time * 5f) + 0.5f * white) * flicker);
        }
        // 元の武器とすれ違う時にきらっと
        if (source != null && Time.time - lastCross > 0.4f && Vector2.Distance(source.transform.position, transform.position) < 0.35f)
        {
            lastCross = Time.time;
            SkillFx.Burst(transform.position, 0.15f, 0.7f, SkillFx.A(Color.white, 0.9f), 0.15f, SkillFx.Glow, "Effect", 20);
        }
        // ★ 2026-12-11 分身の幻影：通った後に薄い残像
        if (source != null && sr != null && Time.time - lastTrail > 0.07f && a > 0.1f)
        {
            lastTrail = Time.time;
            SkillFx.Afterimage(sr, (copy ? 0.3f : 0.22f) * fade, copy ? 0.25f : 0.22f, tint);
        }
        if (!keep && left <= 0f && !merging)
        {
            if (copy && source != null) { merging = true; StartCoroutine(MergeBack()); return; }
            SkillParticles.Burst(transform.position, tint, 10, 2f, 0.35f, 0.1f);
            Destroy(gameObject);
        }
    }

    // ★ 2026-12-12 本物へ戻る：写しは回るのをやめ、残像を引いて本物の所へ吸い寄せられ、重なった所でぱっと光って消える
    IEnumerator MergeBack()
    {
        if (weapon != null) weapon.enabled = false;
        foreach (Collider2D c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
        Vector3 from = transform.position;
        const float T = 0.3f;
        float lastImg = 0f;
        for (float t = 0f; t < T && source != null; t += Time.deltaTime)
        {
            float k = t / T;
            transform.position = Vector3.Lerp(from, source.transform.position, k * k * k);
            if (sr != null)
            {
                sr.color = Color.Lerp(SkillFx.A(tint, 0.85f), Color.white, k);
                if (t - lastImg > 0.03f) { lastImg = t; SkillFx.Afterimage(sr, 0.45f, 0.2f, tint); }
            }
            yield return null;
        }
        Vector3 at = source != null ? source.transform.position : transform.position;
        SkillFx.Burst(at, 0.2f, 1.3f, SkillFx.A(Color.white, 0.95f), 0.22f, SkillFx.Glow, "Effect", 20);
        SkillFx.Burst(at, 0.3f, 1.6f, SkillFx.A(glowColor, 0.9f), 0.3f, null, "Effect", 19);
        SkillParticles.Burst(at, Color.Lerp(tint, Color.white, 0.4f), 10, 2.4f, 0.35f, 0.1f);
        Destroy(gameObject);
    }

    // ★ Lv5 突進：止まって敵の方を向き、金色の尾を引いて突っ込む。通った敵に damage
    public void Dash(Component target, float damage, ISkillCaster owner, float delay)
    {
        if (dashing) return;
        dashing = true;
        StartCoroutine(DashRoutine(target, damage, owner, delay));
    }

    IEnumerator DashRoutine(Component target, float damage, ISkillCaster owner, float delay)
    {
        if (weapon != null) weapon.enabled = false;   // 回るのを止める
        Vector3 from = transform.position;
        Vector3 to = target != null ? SkillEffects.PosOf(target) : from + Vector3.up;
        Vector3 dir = (to - from).normalized;
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        yield return new WaitForSeconds(delay);
        if (target != null) to = SkillEffects.PosOf(target);
        dir = (to - from).normalized;
        Vector3 end = to + dir * 0.6f;
        System.Collections.Generic.HashSet<Component> hit = new System.Collections.Generic.HashSet<Component>();
        for (float t = 0f; t < 0.22f; t += Time.deltaTime)
        {
            float k = t / 0.22f;
            transform.position = Vector3.Lerp(from, end, k * k);
            if (sr != null) { sr.color = new Color(tint.r, tint.g, tint.b, 0.9f); SkillFx.Afterimage(sr, 0.4f, 0.18f, tint); }
            foreach (Component c in SkillEffects.OpponentsIn(owner, transform.position, 0.55f))
                if (hit.Add(c)) { SkillEffects.Damage(owner, c, damage); SkillParticles.Burst(SkillEffects.PosOf(c) + Vector3.up * 0.2f, tint, 8, 2f, 0.3f, 0.1f); }
            yield return null;
        }
        SkillFx.Burst(transform.position, 0.3f, 1.4f, SkillFx.A(tint, 0.9f), 0.3f, SkillFx.Glow, "Effect", 20);
        SkillParticles.Burst(transform.position, tint, 14, 2.5f, 0.4f, 0.1f);
        Destroy(gameObject);
    }
}
