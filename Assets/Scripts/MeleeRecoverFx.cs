using UnityEngine;

// ★ 近接武器の、薙ぎ払いの後の待ちを見せる（2026-10-23）
//   ・待っている間：武器が灰色に沈んで少し透け、周りに12個の点が輪に並ぶ。時計のように上から順に灯っていく
//   ・戻った時：点が白く弾け、武器が一瞬白く光る（「また溜められる」）
//   武器は回っているので、点は武器の子にせず、毎フレーム武器の周りに置き直す
public class MeleeRecoverFx : MonoBehaviour
{
    public WeaponBase weapon;
    const int DotCount = 12;
    const float Radius = 0.42f;
    static readonly Color DimColor = new Color(0.55f, 0.6f, 0.7f, 1f);
    static readonly Color DotOff = new Color(0.35f, 0.38f, 0.45f, 0.55f);
    static readonly Color DotOn = new Color(1f, 0.9f, 0.55f, 1f);

    SpriteRenderer weaponSr;
    Color baseColor = Color.white;
    readonly SpriteRenderer[] dots = new SpriteRenderer[DotCount];
    bool wasRecovering;
    float flash;
    bool tinted;

    void Start()
    {
        weaponSr = GetComponent<SpriteRenderer>();
        if (weaponSr != null) baseColor = weaponSr.color;
        for (int i = 0; i < DotCount; i++)
        {
            dots[i] = SkillFx.Make("RecoverDot", SkillFx.Glow, transform.position, 0.13f, Color.clear, "Effect", 6, null);
            dots[i].gameObject.SetActive(false);
        }
    }

    void OnDestroy()
    {
        foreach (SpriteRenderer d in dots) if (d != null) Destroy(d.gameObject);
    }

    void OnDisable()
    {
        foreach (SpriteRenderer d in dots) if (d != null) d.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        if (weapon == null) return;
        bool recovering = weapon.IsMeleeRecovering;
        float remaining = weapon.MeleeRecoverRemaining01;

        if (recovering)
        {
            float done = 1f - remaining;   // 0→1
            Vector3 center = transform.position;
            for (int i = 0; i < DotCount; i++)
            {
                SpriteRenderer d = dots[i];
                if (!d.gameObject.activeSelf) d.gameObject.SetActive(true);
                float a = Mathf.PI * 0.5f - i * Mathf.PI * 2f / DotCount;   // 上から時計回り
                d.transform.position = center + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * Radius;
                float lit = Mathf.Clamp01(done * DotCount - i);              // この点の灯り具合
                d.color = Color.Lerp(DotOff, DotOn, lit);
                SkillFx.SetDiameter(d, Mathf.Lerp(0.1f, 0.17f, lit));
            }
        }
        else if (wasRecovering)
        {
            // 戻った：点が白く弾け、武器が光る
            foreach (SpriteRenderer d in dots) if (d != null) d.gameObject.SetActive(false);
            SkillFx.Burst(transform.position, 0.3f, 1.3f, new Color(1f, 1f, 1f, 0.85f), 0.25f, SkillFx.Ring);
            SkillParticles.Burst(transform.position, new Color(1f, 0.95f, 0.7f, 1f), 10, 2f, 0.3f, 0.08f);
            flash = 1f;
        }
        wasRecovering = recovering;

        // 色は、待っている間と光る間だけ触る（ほかの演出の色を邪魔しない）
        if (weaponSr != null && (recovering || flash > 0f || tinted))
        {
            tinted = recovering || flash > 0f;
            Color c = baseColor;
            if (recovering)
            {
                // 待っている間は灰色に沈む。戻るにつれて色が戻る
                float dim = Mathf.Lerp(0.25f, 0.8f, remaining);
                c = Color.Lerp(baseColor, DimColor, dim);
                c.a = baseColor.a * Mathf.Lerp(1f, 0.6f, remaining);
            }
            if (flash > 0f)
            {
                c = Color.Lerp(c, Color.white * 1.5f, flash);
                flash = Mathf.Max(0f, flash - Time.deltaTime * 4f);
            }
            weaponSr.color = c;
        }
    }
}
