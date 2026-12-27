using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 近接の薙ぎ払い（長押しを離した時の一撃）の見た目（2026-11-18）
//
//   以前は、当たった敵の所に斬撃が出るだけで、「今、薙ぎ払っている」ことが分かりにくかった。
//   薙ぎ払いの間（WeaponBase.ReleasePower > 0）、武器が通った所に次の物を出す：
//     ・半透明の帯：当たる幅（SweepHitRadius×2）と同じ太さ。通った所＝当たる所が、そのまま見える
//     ・細い刃の線：帯の真ん中の白い線（満タンは金色）
//     ・武器の残像（少しだけ）と、始まりの輪
//   ★ 2026-11-18（同じ日の直し）：うるさかったので控えめにした。帯は属性の色をやめて、青みのある白の半透明
//     （満タンは薄い金）。風の筋・武器の先の光・結晶からの金の輪はやめ、残像は間隔を空けて薄くした。
//     代わりに、敵に当たった所に演出を出す（Hit：白い閃き・広がる輪・外へ飛ぶ火花。WeaponBase.ReleaseSweep が呼ぶ）。
//   強さ（溜めた量）で、帯の濃さ・長さが変わる。当たり・ダメージは何も変えない（見た目だけ）。
//   ★ 2026-11-21：帯（当たる幅の四角がつながった形）と刃の線・始まりの輪をやめた。武器が隠れて見にくかったため。
//     代わりに、武器の細かな残像（1 フレームに何枚か。前のフレームとの間を埋める）を出し、
//     武器そのものを振る（WeaponBase.ApplyReleaseSwing：後ろへ引く → 前へ振り抜く → 戻る）。
//     通った所は残像の扇の形で見える。当たった所の演出（Hit）は今まで通り。
//   ★ 2026-12-26：一周の薙ぎ払いに合わせて、残像を光の影（武器の形の、足し算の光）に変え、軌道の弧に沿って並べる
//   WeaponBase がプレイヤーの戦闘の武器に付ける（WeaponChargeFx と同じ所）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ReleaseSweepFx : MonoBehaviour
{
    public WeaponBase weapon;

    const float GhostAngle = 14f;      // 残像の細かさ：武器が（回転と軌道で）これだけ動くごとに 1 枚
    const int GhostMax = 10;           // 1 フレームに出す残像の上限
    const int PoolSize = 48;
    static readonly Color FullTint = new Color(1f, 0.9f, 0.45f, 1f);   // 満タンの金色（WeaponChargeFx と同じ）
    static readonly Color GhostTint = new Color(0.75f, 0.85f, 0.95f, 1f);   // 残像の光（青みのある白）
    static readonly Color FullGhostTint = new Color(1f, 0.74f, 0.32f, 1f);   // 満タンの残像（金）
    static Material ghostMaterial;
    readonly SpriteRenderer[] ghosts = new SpriteRenderer[PoolSize];
    readonly float[] ghostLeft = new float[PoolSize];
    int nextGhost;

    SpriteRenderer weaponSr;
    bool sweeping;
    float power;
    Color tint;
    Vector3 lastPos;
    float lastAngle;

    void Start()
    {
        weaponSr = GetComponent<SpriteRenderer>();
    }

    void LateUpdate()
    {
        FadeGhosts();
        if (weapon == null) return;
        float p = weapon.ReleasePower;
        bool active = p > 0f && weapon.IsMeleeOrbit && weapon.HasPlayerHold && !weapon.IsBlockOnly;
        Vector3 pos = transform.position;
        float angle = transform.eulerAngles.z;
        if (active && !sweeping)
        {
            sweeping = true;
            power = Mathf.Clamp01(p);
            tint = power >= 1f ? FullGhostTint : GhostTint;
            lastPos = pos; lastAngle = angle;
        }
        if (!sweeping) return;
        // 振り終わって外向きへ戻るまで（薙ぎ払いが終わった後の少しの間）も残像を続ける
        if (!active && !weapon.IsReleaseSwinging) { sweeping = false; return; }
        if (weaponSr == null || !weaponSr.enabled) { lastPos = pos; lastAngle = angle; return; }

        // 細かな残像：前のフレームとの間を埋めて、扇の形につなげる。新しい物ほど濃い
        float turn = Mathf.DeltaAngle(lastAngle, angle);
        Vector3 center = weapon.OrbitCenter != null ? weapon.OrbitCenter.position : pos;
        Vector2 from = lastPos - center, to = pos - center;
        float a0 = Mathf.Atan2(from.y, from.x) * Mathf.Rad2Deg, arc = Mathf.DeltaAngle(a0, Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg);
        int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(Mathf.Abs(turn), Mathf.Abs(arc)) / GhostAngle), 0, GhostMax);
        for (int i = 0; i < n; i++)
        {
            float k = i / (float)n, a = (a0 + arc * k) * Mathf.Deg2Rad;   // 0＝前のフレームの所
            Vector3 at = center + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * Mathf.Lerp(from.magnitude, to.magnitude, k);
            Ghost(at, lastAngle + turn * k, k);
        }
        lastPos = pos; lastAngle = angle;
    }

    void Ghost(Vector3 at, float angle, float fresh)
    {
        SpriteRenderer g = ghosts[nextGhost];
        if (g == null)
        {
            if (ghostMaterial == null) ghostMaterial = new Material(Resources.Load<Shader>("Scenery/LampLight"));
            g = ghosts[nextGhost] = new GameObject("SweepGhost").AddComponent<SpriteRenderer>();
            g.sharedMaterial = ghostMaterial;
        }
        Sprite drawn = weapon != null && weaponSr.forceRenderingOff ? WeaponLook.Picture(weapon.weaponData) : null;   // ★ 2026-12-27 コードで描く武器の残像
        g.sprite = drawn != null ? drawn : weaponSr.sprite; g.flipX = weaponSr.flipX; g.flipY = weaponSr.flipY;
        g.sortingLayerID = weaponSr.sortingLayerID; g.sortingOrder = weaponSr.sortingOrder - 1;
        g.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, angle));
        g.transform.localScale = drawn != null ? Vector3.one : weaponSr.transform.lossyScale;
        ghostLeft[nextGhost] = 0.9f + 0.1f * fresh;
        g.color = SkillFx.A(tint, GhostAlpha * ghostLeft[nextGhost]);
        g.gameObject.SetActive(true);
        nextGhost = (nextGhost + 1) % PoolSize;
    }
    float GhostAlpha => Mathf.Lerp(0.16f, 0.26f, power);

    void FadeGhosts()
    {
        for (int i = 0; i < PoolSize; i++)
        {
            if (ghostLeft[i] <= 0f) continue;
            ghostLeft[i] -= Time.deltaTime / 0.2f;
            if (ghosts[i] == null) continue;
            if (ghostLeft[i] <= 0f) ghosts[i].gameObject.SetActive(false);
            else ghosts[i].color = SkillFx.A(tint, GhostAlpha * ghostLeft[i]);
        }
    }

    void OnDestroy()
    {
        foreach (SpriteRenderer g in ghosts) if (g != null) Destroy(g.gameObject);
    }

    // ━━━ 薙ぎ払いが敵に当たった所の演出（WeaponBase.ReleaseSweep が、当たった敵ごとに呼ぶ）━━━
    //   白い閃き → 広がる輪 → 押し出す向きへ飛ぶ火花。満タン・会心は大きく、金色
    public static void Hit(Vector3 enemyPos, Vector2 away, float power, bool critical, Color element, int nth = 1)
    {
        power = Mathf.Clamp01(power);
        bool strong = critical || power >= 1f;
        Color main = strong ? FullTint : Color.white;
        Vector3 pos = enemyPos + new Vector3(0f, 0.15f, 0f);
        float size = Mathf.Lerp(0.9f, 1.4f, power) * (strong ? 1.25f : 1f);

        SkillFx.Burst(pos, size * 0.9f, size * 0.25f, SkillFx.A(Color.white, 0.9f), 0.09f, SkillFx.Glow);          // 閃き（縮んで消える）
        if (nth <= 1)   // ★ 2026-12-26 一周で何体にも当たるので、輪は 1 体目だけ（武器の動きが隠れない）
        {
        SkillFx.Burst(pos, size * 0.4f, size * 1.9f, SkillFx.A(main, 0.8f), 0.2f);                                // 広がる輪
        SkillFx.Burst(pos, size * 0.3f, size * 1.3f, SkillFx.A(Color.Lerp(element, Color.white, 0.4f), 0.5f), 0.26f);   // 属性の色の輪（少し遅れて消える）
        }

        // 火花：押し出す向きを中心に扇の形で飛ぶ
        Vector2 dir = away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.up;
        float baseAngle = Mathf.Atan2(dir.y, dir.x);
        int n = strong ? 7 : 5;
        for (int i = 0; i < n; i++)
        {
            float a = baseAngle + Mathf.Deg2Rad * Mathf.Lerp(-55f, 55f, n == 1 ? 0.5f : i / (n - 1f)) + Random.Range(-0.12f, 0.12f);
            Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            float near = size * 0.25f, far = size * Random.Range(0.8f, 1.3f);
            SkillFx.Beam(pos + d * near, pos + d * far, SkillFx.A(i % 2 == 0 ? main : Color.white, 0.85f), Random.Range(0.12f, 0.2f), strong ? 0.07f : 0.05f);
        }
    }

    void OnDisable()
    {
        sweeping = false;
        for (int i = 0; i < PoolSize; i++) { ghostLeft[i] = 0f; if (ghosts[i] != null) ghosts[i].gameObject.SetActive(false); }
    }
}
