using UnityEngine;

// ★ 4章：歯車弾（2026-11-02）
//   当たった敵に歯車が食い込み、seconds のあいだ0.2秒ごとに削り続ける（防御の高い敵ほど効きにくい）。
//   その敵が倒れたら、近くの敵へ転がって残りの時間を続ける。近くにいなければ消える
public class GearGrind : MonoBehaviour
{
    float breakRate;   // ★ 2026-11-08 回転ドリル：食い込んでいる間は守りを無視（1）
    const float Tick = 0.2f;
    const float RollRange = 2.2f;

    EnemyController target;
    float left, tickDamage, timer;
    WeaponElement element;
    SpriteRenderer sr;
    Vector3 rollFrom;
    float rollT = -1f;

    float orbitRadius, orbitAngle;   // ★ 2026-11-09 土星の血環：食い込む代わりに敵の周りを回る

    public static void Attach(EnemyController enemy, float seconds, float tickDamage, WeaponElement element, SpriteRenderer look, float breakRate = 0f, float orbitRadius = 0f)
    {
        GameObject go = new GameObject("GearGrind");
        go.transform.position = enemy.transform.position;
        GearGrind g = go.AddComponent<GearGrind>();
        g.target = enemy; g.left = seconds; g.tickDamage = tickDamage; g.element = element; g.breakRate = breakRate; g.orbitRadius = orbitRadius;
        g.sr = go.AddComponent<SpriteRenderer>();
        if (look != null)
        {
            g.sr.sprite = look.sprite;
            go.transform.localScale = look.transform.lossyScale * (orbitRadius > 0f ? 1f : 0.8f);
        }
        RenderLayers.Set(g.sr, "Effect");
        g.sr.sortingOrder = 35;
    }

    void Update()
    {
        transform.Rotate(0f, 0f, (orbitRadius > 0f ? -360f : -900f) * Time.deltaTime);
        if (rollT >= 0f) { Roll(); return; }
        if (target == null || target.IsDeadNow || target.IsCharmed)
        {
            if (!FindNext()) Destroy(gameObject);
            return;
        }
        if (orbitRadius > 0f)
        {
            orbitAngle += 300f * Time.deltaTime;
            transform.position = target.transform.position + (Vector3)(Vector2)(Quaternion.Euler(0f, 0f, orbitAngle) * (Vector2.right * orbitRadius));
        }
        else transform.position = target.transform.position + new Vector3(0f, 0.1f, 0f);
        left -= Time.deltaTime;
        timer += Time.deltaTime;
        if (timer >= Tick)
        {
            timer -= Tick;
            target.TakeDamage(tickDamage, breakRate, false, element);
            if (Random.value < 0.6f)
                SkillParticles.Burst(transform.position, new Color(1f, 0.85f, 0.45f, 1f), 2, 2f, 0.15f, 0.05f);
        }
        if (left <= 0f) Destroy(gameObject);
    }

    // 倒れたら、近くの敵へ転がる
    bool FindNext()
    {
        if (left <= 0f) return false;
        EnemyController next = null;
        float best = RollRange;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow || e.IsCharmed || e.isObjective) continue;
            float d = Vector2.Distance(transform.position, e.transform.position);
            if (d < best) { best = d; next = e; }
        }
        if (next == null) return false;
        target = next;
        rollFrom = transform.position;
        rollT = 0f;
        return true;
    }

    void Roll()
    {
        if (target == null || target.IsDeadNow) { rollT = -1f; return; }
        rollT += Time.deltaTime / 0.25f;
        transform.position = Vector3.Lerp(rollFrom, target.transform.position, Mathf.Clamp01(rollT));
        if (rollT >= 1f) rollT = -1f;
    }
}
