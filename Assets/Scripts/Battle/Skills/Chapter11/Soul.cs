using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （Chapter11Field.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
// 倒れた英霊が残す魂
public class Soul : MonoBehaviour
{
    public static readonly List<Soul> all = new List<Soul>();
    GameObject prefab;
    float until;
    SpriteRenderer sr;
    bool done;

    public static void Spawn(Vector3 at, GameObject prefab, float seconds, Sprite sprite)
    {
        at.z = 0f;
        GameObject go = new GameObject("Soul");
        go.transform.position = at + Vector3.up * 0.3f;
        Soul s = go.AddComponent<Soul>();
        s.prefab = prefab; s.until = Time.time + seconds;
        s.sr = go.AddComponent<SpriteRenderer>();
        s.sr.sprite = sprite != null ? sprite : SkillFx.Glow;
        s.sr.color = new Color(0.6f, 0.95f, 1f, 0.9f);
        RenderLayers.Set(s.sr, "Effect"); s.sr.sortingOrder = 30;
        if (sprite == null) go.transform.localScale = Vector3.one * 0.5f;
        all.Add(s);
    }

    void Update()
    {
        if (done) return;
        transform.position += Vector3.up * Mathf.Sin(Time.time * 4f) * 0.003f;
        if (sr != null) sr.color = new Color(0.6f, 0.95f, 1f, 0.6f + 0.3f * Mathf.Sin(Time.time * 8f));
        if (Random.value < 0.3f) SkillParticles.Burst(transform.position, new Color(0.6f, 0.95f, 1f, 0.8f), 1, 0.8f, 0.4f, 0.06f, -0.5f);
        // プレイヤーの武器・弾が触れると砕ける
        WeaponSlotManager slots = WeaponSlotManager.Instance;
        if (slots != null)
            foreach (WeaponBase w in slots.ActiveWeapons)
                if (w != null && w.gameObject.activeInHierarchy && Vector2.Distance(w.transform.position, transform.position) < 0.5f) { Shatter(true); return; }
        foreach (WeaponProjectile p in WeaponProjectile.Active)
            if (p != null && !p.isEnemyProjectile && Vector2.Distance(p.transform.position, transform.position) < 0.4f) { Shatter(true); return; }
        if (Time.time >= until) Rise();
    }

    public void Shatter(bool byPlayer)
    {
        if (done) return;
        done = true;
        SkillParticles.Burst(transform.position, new Color(0.6f, 0.95f, 1f, 0.9f), 10, 2.5f, 0.4f, 0.08f);
        if (byPlayer) BattleEvents.RaisePlayerBlocked(transform.position);
        Destroy(gameObject);
    }

    void Rise()
    {
        done = true;
        if (prefab != null)
        {
            GameObject g = Instantiate(prefab, transform.position + Vector3.down * 0.3f, Quaternion.identity);
            EnemyController ec = g.GetComponent<EnemyController>();
            if (ec != null) { ec.isSummoned = true; ec.PayHP(ec.maxHP * 0.5f); }
            RisesAgain r = g.GetComponent<RisesAgain>();
            if (r != null) r.used = true;
            Chapter11Field.OnSoulRevived();
            SkillFx.Burst(transform.position, 0.3f, 2f, new Color(0.6f, 0.95f, 1f, 0.8f), 0.5f, SkillFx.Glow);
        }
        Destroy(gameObject);
    }

    void OnDestroy() => all.Remove(this);
}
