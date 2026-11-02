using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （Chapter12Field.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
// 勇者の子孫に付ける
public class GuardianMembrane : MonoBehaviour
{
    public string partnerName = "精霊";
    public float rearmSeconds = 6f;
    public float takenWhileGuarded = 0.05f;
    public WeaponData phase2Weapon;      // 封印の精霊剣（敵用）
    public Sprite membraneSprite;

    EnemyController self, partner;
    float partnerHp = -1f, brokenUntil;
    bool phase2;
    SpriteRenderer membrane;

    void Start()
    {
        self = GetComponent<EnemyController>();
        GameObject go = new GameObject("Membrane");
        go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.up * 0.3f;
        membrane = go.AddComponent<SpriteRenderer>();
        membrane.sprite = membraneSprite != null ? membraneSprite : SkillFx.Glow;
        membrane.color = new Color(0.7f, 0.9f, 1f, 0.35f);
        RenderLayers.Set(membrane, "Effect"); membrane.sortingOrder = 25;
        go.transform.localScale = Vector3.one * (membraneSprite != null ? 1.2f : 2.2f);
    }

    void Update()
    {
        if (self == null || self.IsDeadNow || phase2) return;
        if (partner == null || partner.IsDeadNow)
        {
            partner = null;
            foreach (EnemyController e in EnemyController.Active)
                if (e != null && !e.IsDeadNow && e != self && e.name.StartsWith(partnerName)) { partner = e; partnerHp = e.GetCurrentHP(); break; }
        }
        // 第2形態へ
        if (partner == null || self.HPRatio < 0.5f) { StartCoroutine(ToPhase2()); return; }
        // 精霊に当たると膜が割れる
        float hp = partner.GetCurrentHP();
        if (hp < partnerHp - 0.01f && Time.time >= brokenUntil)
        {
            brokenUntil = Time.time + rearmSeconds;
            SkillParticles.Burst(transform.position + Vector3.up * 0.3f, new Color(0.7f, 0.9f, 1f, 0.9f), 14, 2.5f, 0.4f, 0.08f);
            BattleEvents.RaisePlayerBlocked(transform.position);
        }
        partnerHp = hp;
        bool guarded = Time.time >= brokenUntil;
        if (guarded) SkillStatus.Of(self).Add(0.2f, damageTaken: takenWhileGuarded);
        if (membrane != null)
        {
            membrane.enabled = guarded;
            membrane.color = new Color(0.7f, 0.9f, 1f, 0.25f + 0.1f * Mathf.Sin(Time.time * 5f));
        }
    }

    IEnumerator ToPhase2()
    {
        phase2 = true;
        Chapter12Field.EnterPhase2();
        if (membrane != null) membrane.enabled = false;
        Vector3 at = partner != null ? partner.transform.position : transform.position + Vector3.up;
        SkillFx.Burst(at, 0.6f, 3f, new Color(0.8f, 0.95f, 1f, 0.9f), 0.8f, SkillFx.Glow);
        if (partner != null) partner.TakeDamage(partner.maxHP * 3f, 1f, false, WeaponElement.Magic);   // 光になって剣に変わる
        float t = 0f;
        while (t < 0.8f)
        {
            t += Time.deltaTime;
            Vector3 p = Vector3.Lerp(at, transform.position, t / 0.8f);
            SkillParticles.Burst(p, new Color(0.8f, 0.95f, 1f, 0.9f), 2, 1f, 0.3f, 0.08f);
            yield return null;
        }
        if (self == null || self.IsDeadNow) yield break;
        foreach (EnemyMeleeWeapon m in GetComponentsInChildren<EnemyMeleeWeapon>(true))
            if (phase2Weapon != null) m.weaponData = phase2Weapon;
        SkillStatus.Of(self).Add(9999f, power: 1.3f, speed: 1.15f);
        SkillFx.Burst(transform.position, 0.5f, 3.2f, new Color(0.8f, 0.95f, 1f, 0.9f), 0.8f, SkillFx.Glow);
        CameraShake.Shake(0.2f, 0.4f);
        BattleEvents.RaisePlayerBlocked(transform.position);
    }
}
