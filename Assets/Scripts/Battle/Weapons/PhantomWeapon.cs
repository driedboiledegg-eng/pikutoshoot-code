using UnityEngine;
using System.Collections;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 分身の幻影の見た目と寿命（2026-10-29。WeaponSlotManager.SpawnPhantom が付ける。2026-11-14 作り直し：docs/CHAPTER2_SKILL_REDESIGN.md §10）
//   ・現れる時：金色に透けた写しが出て、くるっと向きを変えて逆回りに回り始める
//   ・いる間：金色に透けて、ゆっくり明滅する。元の武器とすれ違う時にきらっと光が交わる
//   ・最後の 1 秒：ちらつき、金の粒になって消える
//   ・Lv5 突進：消える前に止まって近い敵の方を向き、金色の尾を引いて突っ込み、通った敵に当たる（Dash）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class PhantomWeapon : MonoBehaviour
{
    const float FadeTime = 1f;
    WeaponBase weapon, source;
    SpriteRenderer sr;
    Color tint;
    float until, born, lastCross = -1f;
    bool dashing, keep;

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
        float appear = Mathf.Clamp01((Time.time - born) / 0.25f);
        float fade = keep ? 1f : Mathf.Clamp01(left / FadeTime);
        // 最後の 1 秒はちらつく
        float flicker = !keep && left < FadeTime ? (Mathf.Repeat(Time.time * 12f, 1f) < 0.5f ? 1f : 0.45f) : 1f;
        float a = (0.55f + 0.15f * Mathf.Sin(Time.time * 6f)) * appear * fade * flicker;
        if (sr != null) sr.color = new Color(tint.r, tint.g, tint.b, a);
        // 元の武器とすれ違う時にきらっと
        if (source != null && Time.time - lastCross > 0.4f && Vector2.Distance(source.transform.position, transform.position) < 0.35f)
        {
            lastCross = Time.time;
            SkillFx.Burst(transform.position, 0.15f, 0.7f, SkillFx.A(Color.white, 0.9f), 0.15f, SkillFx.Glow, "Effect", 20);
        }
        if (!keep && left <= 0f)
        {
            SkillParticles.Burst(transform.position, tint, 10, 2f, 0.35f, 0.1f);
            Destroy(gameObject);
        }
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
