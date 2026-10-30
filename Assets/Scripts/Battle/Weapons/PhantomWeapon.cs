using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 分身の幻影の見た目と寿命（2026-10-29。WeaponSlotManager.SpawnPhantom が付ける）
//   ・現れる時：光が弾け、元の武器の所から逆回りで回り始める
//   ・いる間：金色に透けて、ゆっくり明滅する（本物と見分けられるように）
//   ・終わり：薄れて、光の粒になって消える
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class PhantomWeapon : MonoBehaviour
{
    const float FadeTime = 0.35f;
    WeaponBase weapon;
    SpriteRenderer sr;
    Color tint;
    float until, born;

    public static void Attach(WeaponBase w, float duration, Color tint)
    {
        if (w == null) return;
        PhantomWeapon p = w.gameObject.AddComponent<PhantomWeapon>();
        p.weapon = w;
        p.tint = tint;
        p.born = Time.time;
        p.until = Time.time + duration;
        SkillFx.Burst(w.transform.position, 0.3f, 1.4f, SkillFx.A(tint, 0.8f), 0.3f, SkillFx.Glow);
        SkillParticles.Burst(w.transform.position, tint, 12, 2.5f, 0.35f, 0.1f);
    }

    void Start() => sr = GetComponent<SpriteRenderer>();

    void LateUpdate()
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        float left = until - Time.time;
        float appear = Mathf.Clamp01((Time.time - born) / 0.25f);
        float fade = Mathf.Clamp01(left / FadeTime);
        float a = (0.55f + 0.15f * Mathf.Sin(Time.time * 6f)) * appear * fade;
        if (sr != null) sr.color = new Color(tint.r, tint.g, tint.b, a);
        if (left <= 0f)
        {
            SkillParticles.Burst(transform.position, tint, 10, 2f, 0.35f, 0.1f);
            Destroy(gameObject);
        }
    }
}
