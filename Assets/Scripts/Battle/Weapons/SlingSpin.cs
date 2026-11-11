using UnityEngine;

// ★ 2026-11-11 投石紐の見た目：持ち手（紐の輪の先）を軸に、溜まるほど速く回す。放つと止まり、また溜まると回る。
//   溜まりは外から受け取る（プレイヤー：RangedWeapon.IdleCharge01、敵：EnemyWeapon.IdleCharge01）。
//   位置は軌道・構えの処理が毎フレーム決める「絵の中心」を、持ち手が来る所に読み替える（持ち手が軌道の点に乗る）。
//   LateUpdate の順番を後ろにして、軌道（WeaponBase.Update）・構え（EnemyVisualController.LateUpdate）の後に動かす
[DefaultExecutionOrder(1000)]
public class SlingSpin : MonoBehaviour
{
    public System.Func<float> charge01;   // 0〜1
    public System.Func<bool> active;      // false の間は触らない（敵が投げている最中）
    const float MaxSpeed = 1080f;         // 満タンの回転（度/秒）
    const float GripFromTop = 0.06f;      // 持ち手：絵の上端から絵の高さのこの割合だけ下

    SpriteRenderer sr, glow;
    float angle, speed, sparkTimer;

    public static SlingSpin Attach(SpriteRenderer sr, System.Func<float> charge01, System.Func<bool> active)
    {
        if (sr == null) return null;
        SlingSpin s = sr.GetComponent<SlingSpin>();
        if (s == null) s = sr.gameObject.AddComponent<SlingSpin>();
        s.sr = sr; s.charge01 = charge01; s.active = active;
        return s;
    }

    void LateUpdate()
    {
        if (sr == null || sr.sprite == null) return;
        if (active != null && !active()) { if (glow != null) glow.color = SkillFx.A(glow.color, 0f); return; }
        float c = charge01 != null ? Mathf.Clamp01(charge01()) : 0f;
        float dt = Time.deltaTime;

        // 回転：溜まるほど速く（放った直後は 0 へすっと戻る）
        float want = MaxSpeed * c * c;
        speed = Mathf.MoveTowards(speed, want, (want < speed ? 4000f : 1500f) * dt);
        angle = Mathf.Repeat(angle + speed * dt, 360f);

        // 持ち手を、軌道・構えが決めた点に置く
        Transform t = transform;
        Bounds b = sr.sprite.bounds;
        Vector3 gripLocal = new Vector3(0f, b.max.y - b.size.y * GripFromTop, 0f);
        Quaternion rot = Quaternion.Euler(0f, 0f, angle);
        Vector3 pivot = t.position;
        t.rotation = rot;
        t.position = pivot - rot * Vector3.Scale(gripLocal, t.lossyScale);

        // 光：石の側（下端）に、溜まるほど大きく明るく。満タンでちらちら
        if (glow == null)
        {
            glow = SkillFx.Make("SlingGlow", SkillFx.Glow, t.position, 0.3f, new Color(1f, 0.9f, 0.6f, 0f), RenderLayers.GetName(sr), sr.sortingOrder - 1, null);   // 親にしない（武器の拡大率を受けない）
        }
        Vector3 stoneLocal = new Vector3(0f, b.min.y + b.size.y * 0.12f, 0f);
        glow.transform.position = t.TransformPoint(stoneLocal);
        float pulse = c >= 1f ? 0.5f + 0.5f * Mathf.Sin(Time.time * 12f) : 0f;
        SkillFx.SetDiameter(glow, Mathf.Lerp(0.15f, 0.55f, c) * (1f + 0.25f * pulse));
        glow.color = new Color(1f, 0.9f, 0.6f, c <= 0.05f ? 0f : Mathf.Lerp(0.1f, 0.6f, c) + 0.3f * pulse);

        // 火花：半分より溜まると、石の所から時々はじける（溜まるほど頻繁に）
        if (c > 0.5f)
        {
            sparkTimer -= dt;
            if (sparkTimer <= 0f)
            {
                sparkTimer = Mathf.Lerp(0.5f, 0.15f, (c - 0.5f) * 2f);
                SkillFx.Burst(glow.transform.position, 0.1f, 0.35f + 0.3f * c, new Color(1f, 0.85f, 0.5f, 0.8f), 0.2f);
            }
        }
    }

    void OnDestroy() { if (glow != null) Destroy(glow.gameObject); }
}
