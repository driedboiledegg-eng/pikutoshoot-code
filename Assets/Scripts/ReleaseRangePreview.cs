using UnityEngine;
using System.Collections.Generic;

// ★ 長押しを「今離したら」どこに当たるかを、武器ごとに見せる（2026-10-23）
//   ・近接武器：離すと、武器はばねのように元の軌道へ戻りながら回り、その通り道の近く（当たりの半径）の敵を薙ぎ払う。
//     なので、武器ごとに、その通り道を光の帯で描く（武器ごとに位置・範囲が違う）。溜まる前は淡く、薙ぎ払える溜めで明るく。
//     帯の中にいる敵の足元に印
//   ・遠距離武器：満タン（光った）になった武器ごとに、撃つ相手（一番近い敵）へ、武器から点線と矢じりを引き、相手に照準
public class ReleaseRangePreview : MonoBehaviour
{
    static readonly Color MeleeColor = new Color(1f, 0.85f, 0.4f, 1f);
    static readonly Color RangedColor = new Color(1f, 0.55f, 0.3f, 1f);
    const int BandEvery = 2;        // 通り道の何点おきに光の丸を置くか
    const float DotSpacing = 0.28f; // 遠距離の点線の間隔

    readonly List<SpriteRenderer> pool = new List<SpriteRenderer>();
    int used;
    readonly List<Vector3> path = new List<Vector3>();
    readonly HashSet<EnemyController> markedEnemies = new HashSet<EnemyController>();
    float time;
    static Sprite triangle;

    void OnDestroy()
    {
        foreach (SpriteRenderer s in pool) if (s != null) Destroy(s.gameObject);
    }

    void LateUpdate()
    {
        time += Time.unscaledDeltaTime;
        float pulse = 0.5f + 0.5f * Mathf.Sin(time * 8f);
        used = 0;
        markedEnemies.Clear();

        foreach (WeaponBase w in GetComponentsInChildren<WeaponBase>())
        {
            if (w == null || !w.HasPlayerHold || !w.IsHoldInput) continue;
            if (w.IsMeleeOrbit) DrawSweep(w, pulse);
            else if (w.IsReleaseShotReady) DrawShot(w, pulse);
        }

        // 薙ぎ払いの範囲の中の敵に印
        foreach (EnemyController e in markedEnemies)
        {
            SpriteRenderer m = Take(SkillFx.Ring, 5);
            m.transform.position = e.transform.position;
            m.transform.rotation = Quaternion.identity;
            SkillFx.SetDiameter(m, 0.75f + 0.12f * pulse);
            m.color = SkillFx.A(MeleeColor, 0.85f);
        }

        for (int i = used; i < pool.Count; i++)
            if (pool[i] != null && pool[i].gameObject.activeSelf) pool[i].gameObject.SetActive(false);
    }

    // 近接：この武器の通り道を、当たりの半径の光の丸でなぞる
    void DrawSweep(WeaponBase w, float pulse)
    {
        w.PredictReleaseSweep(path);
        if (path.Count == 0) return;
        bool charged = w.ReleaseCharged;
        float r = w.SweepHitRadius;
        float alpha = charged ? 0.16f + 0.08f * pulse : 0.05f;
        for (int i = 0; i < path.Count; i += BandEvery)
        {
            SpriteRenderer s = Take(SkillFx.Glow, 1);
            s.transform.position = path[i];
            s.transform.rotation = Quaternion.identity;
            SkillFx.SetDiameter(s, r * 2.4f);
            s.color = SkillFx.A(MeleeColor, alpha);
        }
        // 戻り着く所（元の軌道）に輪
        SpriteRenderer end = Take(SkillFx.Ring, 2);
        end.transform.position = path[path.Count - 1];
        end.transform.rotation = Quaternion.identity;
        SkillFx.SetDiameter(end, r * 2f);
        end.color = SkillFx.A(MeleeColor, charged ? 0.6f + 0.3f * pulse : 0.2f);

        if (!charged) return;
        for (int i = 0; i < path.Count; i += BandEvery)
            foreach (Collider2D hit in Physics2D.OverlapCircleAll(path[i], r))
            {
                EnemyController e = hit.GetComponentInParent<EnemyController>();
                if (e != null && e.GetCurrentHP() > 0f) markedEnemies.Add(e);
            }
    }

    // 遠距離：武器から撃つ相手へ、点線＋矢じり。相手に照準
    void DrawShot(WeaponBase w, float pulse)
    {
        GameObject target = w.ReleaseShotTarget();
        if (target == null) return;
        Vector3 from = w.transform.position, to = target.transform.position;
        Vector3 d = to - from;
        float len = d.magnitude;
        if (len < 0.05f) return;
        Vector3 dir = d / len;
        float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        // 点線（先へ流れる）
        float offset = Mathf.Repeat(time * 1.2f, DotSpacing);
        for (float t = offset; t < len - 0.35f; t += DotSpacing)
        {
            SpriteRenderer dot = Take(SkillFx.Glow, 5);
            dot.transform.position = from + dir * t;
            dot.transform.rotation = Quaternion.identity;
            SkillFx.SetDiameter(dot, 0.18f);
            dot.color = SkillFx.A(RangedColor, 0.85f);
        }
        // 矢じり（相手の手前）
        SpriteRenderer head = Take(Triangle(), 6);
        head.transform.position = to - dir * 0.45f;
        head.transform.rotation = Quaternion.Euler(0f, 0f, ang - 90f);
        head.transform.localScale = new Vector3(0.35f, 0.3f, 1f);
        head.color = SkillFx.A(RangedColor, 0.95f);
        // 照準
        SpriteRenderer ret = Take(SkillFx.Ring, 6);
        ret.transform.position = to;
        ret.transform.rotation = Quaternion.identity;
        SkillFx.SetDiameter(ret, 0.9f + 0.15f * pulse);
        ret.color = SkillFx.A(RangedColor, 0.7f + 0.3f * pulse);
    }

    SpriteRenderer Take(Sprite sprite, int order)
    {
        SpriteRenderer s;
        if (used < pool.Count && pool[used] != null) s = pool[used];
        else
        {
            s = SkillFx.Make("ReleasePreview", sprite, Vector3.zero, 1f, Color.clear, "Effect", order, null);
            if (used < pool.Count) pool[used] = s; else pool.Add(s);
        }
        used++;
        if (s.sprite != sprite) s.sprite = sprite;
        s.sortingOrder = order;
        s.transform.localScale = Vector3.one;
        if (!s.gameObject.activeSelf) s.gameObject.SetActive(true);
        return s;
    }

    // 上向きの三角（矢じり）。大きさ1ユニット
    static Sprite Triangle()
    {
        if (triangle != null) return triangle;
        const int n = 32;
        Texture2D t = new Texture2D(n, n) { filterMode = FilterMode.Point };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float half = (1f - (float)y / n) * n * 0.5f;
                t.SetPixel(x, y, Mathf.Abs(x - n * 0.5f) <= half ? Color.white : new Color(1f, 1f, 1f, 0f));
            }
        t.Apply();
        return triangle = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
    }
}
