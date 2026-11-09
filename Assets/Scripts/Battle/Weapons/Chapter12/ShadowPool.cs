using System.Collections.Generic;
using UnityEngine;

// ★ 2026-11-09 月影の魔盾（12章・魔法・近・守り）：盾が触れた魔法の弾を影に沈め、shadowSinkSeconds の間、盾の防ぐ力（一撃×守りの倍率）で削り続ける。
//   削り切れば消え、削り切れなければ元の場所に戻ってくる（戻った弾は他の守りが普通に消せる）。一度に沈めるのは3発まで。
//   沈めた弾は見えなくし、影の池（WeaponData.placedSprites[0]）だけが数で濃くなる
public class ShadowPool : MonoBehaviour
{
    const int Max = 3;
    class Sunk { public WeaponProjectile p; public float pool, until; public Vector3 at; }
    readonly List<Sunk> sunk = new List<Sunk>();
    SpriteRenderer sr;
    Vector3 at;
    float tick;

    public static bool Sink(WeaponBase weapon, WeaponData d, WeaponProjectile p, float pool, WeaponElement element)
    {
        if (p == null || weapon == null) return false;
        ShadowPool s = weapon.GetComponent<ShadowPool>();
        if (s == null) s = weapon.gameObject.AddComponent<ShadowPool>();
        s.sunk.RemoveAll(x => x.p == null);
        if (s.sunk.Count >= Max) return false;
        Sunk k = new Sunk { p = p, pool = pool, until = Time.time + d.shadowSinkSeconds, at = p.transform.position };
        s.sunk.Add(k);
        p.gameObject.SetActive(false);   // 見えなくして止める（Active からも外れる）
        s.at = weapon.transform.position;
        if (s.sr == null)
        {
            GameObject g = new GameObject("ShadowPoolLook");
            s.sr = g.AddComponent<SpriteRenderer>();
            s.sr.sprite = d.placedSprites != null && d.placedSprites.Length > 0 ? d.placedSprites[0] : null;
            s.sr.sortingLayerName = "Effect"; s.sr.sortingOrder = 0;
        }
        s.sr.gameObject.SetActive(true);
        BattleEvents.RaisePlayerBlocked(p.transform.position);
        SkillFx.Burst(p.transform.position, 0.3f, 1.0f, new Color(0.3f, 0.2f, 0.5f, 0.8f), 0.25f);
        return true;
    }

    void Update()
    {
        sunk.RemoveAll(x => x.p == null);
        if (sunk.Count == 0) { if (sr != null) sr.gameObject.SetActive(false); return; }
        Vector3 c = PlayerController.Current != null ? PlayerController.Current.transform.position : transform.position;
        at = Vector3.Lerp(c, transform.position, 0.6f);
        if (sr != null)
        {
            sr.transform.position = at;
            float k = 0.6f + 0.25f * sunk.Count;
            sr.transform.localScale = Vector3.one * k;
            sr.color = new Color(1f, 1f, 1f, 0.5f + 0.15f * sunk.Count + 0.1f * Mathf.Sin(Time.time * 5f));
        }
        bool doTick = (tick += Time.deltaTime) >= 0.25f;
        if (doTick) tick = 0f;
        for (int i = sunk.Count - 1; i >= 0; i--)
        {
            Sunk k = sunk[i];
            if (doTick)
            {
                float drain = Mathf.Min(k.pool, k.p.projectileHP, k.pool / Mathf.Max(1f, 8f));   // 2秒（8回）で防ぐ力を使い切る
                k.pool -= drain; k.p.projectileHP -= drain;
                SkillParticles.Burst(at, new Color(0.4f, 0.3f, 0.6f, 0.9f), 1, 1f, 0.2f, 0.05f);
            }
            if (k.p.projectileHP <= 0f)
            {
                k.p.gameObject.SetActive(true);
                k.p.transform.position = at;
                ProjectileFall.Drop(k.p, at);
                HitEffectManager.PlayClashEffect(at);
                sunk.RemoveAt(i);
            }
            else if (Time.time >= k.until)
            {
                // 削り切れなかった：元の場所に戻る
                k.p.transform.position = k.at;
                k.p.gameObject.SetActive(true);
                SkillFx.Burst(k.at, 0.2f, 0.8f, new Color(0.3f, 0.2f, 0.5f, 0.7f), 0.2f);
                sunk.RemoveAt(i);
            }
        }
    }

    void OnDestroy()
    {
        foreach (Sunk k in sunk) if (k.p != null) { k.p.transform.position = k.at; k.p.gameObject.SetActive(true); }
        if (sr != null) Destroy(sr.gameObject);
    }
}
