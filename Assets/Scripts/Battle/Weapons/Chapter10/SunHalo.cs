using System.Collections.Generic;
using UnityEngine;

// ★ 2026-11-09 太陽の血爪（10章・血・近）：払ったHPの熱が満ちると、プレイヤーの周りに日輪（2コマ・回る）が出て、seconds のあいだ0.5秒ごとに半径の中の敵を焼く
public class SunHalo : MonoBehaviour
{
    Sprite[] frames;
    float until, radius, tick, timer, frameTimer;
    int frame;
    WeaponElement element;
    SpriteRenderer sr;

    public static void Spawn(Transform follow, Sprite[] frames, float seconds, float radius, float tickDamage, WeaponElement element)
    {
        SunHalo old = follow.GetComponentInChildren<SunHalo>();
        if (old != null) { old.until = Time.time + seconds; return; }
        GameObject g = new GameObject("SunHalo");
        g.transform.SetParent(follow, false);
        g.transform.localPosition = Vector3.zero;
        SunHalo h = g.AddComponent<SunHalo>();
        h.frames = frames; h.until = Time.time + seconds; h.radius = radius; h.tick = tickDamage; h.element = element;
        h.sr = g.AddComponent<SpriteRenderer>();
        h.sr.sprite = frames[0]; h.sr.sortingLayerName = "Effect"; h.sr.sortingOrder = -1;
        float w = frames[0].bounds.size.x; if (w <= 0.01f) w = 1f;
        float k = radius * 2f / w;
        Vector3 ls = follow.lossyScale;
        g.transform.localScale = new Vector3(k / Mathf.Max(0.01f, ls.x), k / Mathf.Max(0.01f, ls.y), 1f);
        SkillFx.Burst(follow.position, 0.3f, radius * 2f, new Color(1f, 0.6f, 0.3f, 0.8f), 0.4f, SkillFx.Glow);
        CameraShake.Shake(0.06f, 0.15f);
    }

    void Update()
    {
        float left = until - Time.time;
        if (left <= 0f) { Destroy(gameObject); return; }
        transform.Rotate(0f, 0f, 60f * Time.deltaTime);
        if (frames.Length > 1 && (frameTimer += Time.deltaTime) > 0.1f) { frameTimer = 0f; frame = (frame + 1) % frames.Length; sr.sprite = frames[frame]; }
        sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(left / 0.5f) * 0.9f);
        if ((timer += Time.deltaTime) < 0.5f) return;
        timer = 0f;
        foreach (EnemyController e in new List<EnemyController>(EnemyController.Active))
        {
            if (e == null || e.IsDeadNow || e.IsCharmed || Vector2.Distance(e.transform.position, transform.position) > radius) continue;
            e.TakeDamage(tick, 0f, false, element);
            SkillParticles.Burst(e.transform.position, new Color(1f, 0.6f, 0.2f, 0.9f), 3, 2f, 0.3f, 0.07f, -1f);
        }
    }
}
