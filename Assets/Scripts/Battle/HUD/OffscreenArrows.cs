using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 画面の外の敵を、画面のはしの矢印で見せる（2026-12-08。docs/UI_USABILITY_STUDY.md §5）
//   カメラの外から撃たれて、どこにいるか分からない事があった。画面の外の少し先（画面の 6 割まで）にいる敵だけ、
//   自機から敵へ向かう線が画面のはしに当たる所へ矢印を置く。近いほど濃い。脅威 A・S（ボス）は大きな金の矢印で脈を打つ。
//   一度に出すのは近い順に 10 本まで。上はボスのバー・下は操作盤の上までの間に置く（字は出さない）
//   HPBarUI が戦闘の始めに作る（Ensure）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class OffscreenArrows : MonoBehaviour
{
    const int MaxArrows = 10;
    const float Reach = 0.6f;          // 画面の外のこの先（画面の大きさの割合）まで
    const float SideMargin = 0.045f, TopMargin = 0.075f, BottomGap = 0.025f;
    static readonly Color Normal = new Color(1f, 0.38f, 0.32f);
    static readonly Color Big = new Color(1f, 0.78f, 0.25f);

    class Arrow { public RectTransform rt; public Image shade, body; }
    readonly List<Arrow> pool = new List<Arrow>();
    readonly List<(EnemyController e, Vector2 vp, float d)> found = new List<(EnemyController, Vector2, float)>();
    Canvas canvas;
    RectTransform root;

    public static void Ensure()
    {
        if (FindObjectOfType<OffscreenArrows>() != null) return;
        GameObject go = new GameObject("OffscreenArrows", typeof(RectTransform));
        Canvas c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 5;   // 戦闘の HUD より後ろ
        OffscreenArrows a = go.AddComponent<OffscreenArrows>();
        a.canvas = c;
        a.root = (RectTransform)go.transform;
    }

    static int Rank(EnemyController e)
    {
        if (e == null || e.profile == null) return 0;
        return Threat.IsTop(e.profile.enemyClass) ? 3 : e.profile.enemyClass == EnemyClass.A ? 2 : e.profile.enemyClass == EnemyClass.B ? 1 : 0;
    }

    Arrow Get(int i)
    {
        while (pool.Count <= i)
        {
            RectTransform rt = new GameObject("Arrow", typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(root, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            Arrow a = new Arrow { rt = rt };
            a.shade = NewImage(rt, "Shade", new Color(0f, 0f, 0f, 0.6f));
            a.shade.rectTransform.anchoredPosition = new Vector2(2f, -2f);
            a.body = NewImage(rt, "Body", Normal);
            pool.Add(a);
        }
        return pool[i];
    }

    static Image NewImage(RectTransform parent, string name, Color color)
    {
        Image img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        img.rectTransform.SetParent(parent, false);
        img.rectTransform.anchorMin = Vector2.zero; img.rectTransform.anchorMax = Vector2.one;
        img.rectTransform.offsetMin = img.rectTransform.offsetMax = Vector2.zero;
        img.sprite = PixIcons.Get("right");
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.color = color;
        return img;
    }

    void LateUpdate()
    {
        Camera cam = Camera.main;
        int used = 0;
        // ★ 2026-12-08 結果の画面・止めている間は出さない（結果の画面の上に矢印が残っていた）
        ResultManager rm = ResultManager.Instance;
        bool hide = Time.timeScale <= 0f || StageCinematics.BossBusy || (rm != null && rm.resultPanel != null && rm.resultPanel.activeInHierarchy);
        if (!hide && cam != null && canvas != null)
        {
            found.Clear();
            foreach (EnemyController e in EnemyController.Active)
            {
                if (e == null || e.IsDeadNow || !e.gameObject.activeInHierarchy) continue;
                Vector3 v = cam.WorldToViewportPoint(e.transform.position);
                if (v.z < 0f) continue;
                float d = Mathf.Max(v.x - 1f, -v.x, v.y - 1f, -v.y);
                if (d <= 0f || d > Reach) continue;
                found.Add((e, v, d));
            }
            found.Sort((a, b) => a.d.CompareTo(b.d));

            Rect px = canvas.pixelRect;
            float w = px.width, h = px.height;
            float yMin = Mathf.Clamp01(HPBarUI.BarTopFraction) + BottomGap, yMax = 1f - TopMargin;
            float xMin = SideMargin, xMax = 1f - SideMargin;
            // 線の元：自機（いなければ画面の真ん中）
            Vector2 o = new Vector2(0.5f, 0.5f);
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) { Vector3 pv = cam.WorldToViewportPoint(player.transform.position); o = new Vector2(Mathf.Clamp(pv.x, xMin, xMax), Mathf.Clamp(pv.y, yMin, yMax)); }
            float size = Mathf.Min(w, h) * 0.05f;

            for (int i = 0; i < found.Count && used < MaxArrows; i++)
            {
                var f = found[i];
                Vector2 dir = f.vp - o;
                if (dir.sqrMagnitude < 1e-6f) continue;
                // 線が画面の内側の四角に当たる所（縦横の比を合わせて角度を出す）
                float t = float.MaxValue;
                if (dir.x > 0f) t = Mathf.Min(t, (xMax - o.x) / dir.x);
                if (dir.x < 0f) t = Mathf.Min(t, (xMin - o.x) / dir.x);
                if (dir.y > 0f) t = Mathf.Min(t, (yMax - o.y) / dir.y);
                if (dir.y < 0f) t = Mathf.Min(t, (yMin - o.y) / dir.y);
                if (t == float.MaxValue || t < 0f) continue;
                Vector2 p = o + dir * t;

                int rank = Rank(f.e);
                bool big = rank >= 2;
                float k = 1f - f.d / Reach;
                float s = size * (big ? 1.5f : rank == 1 ? 1.15f : 1f);
                if (big) s *= 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 6f);
                Arrow a = Get(used++);
                a.rt.gameObject.SetActive(true);
                a.rt.anchoredPosition = new Vector2(p.x * w, p.y * h);
                a.rt.sizeDelta = new Vector2(s, s);
                a.rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y * h, dir.x * w) * Mathf.Rad2Deg);
                Color c = big ? Big : Normal;
                c.a = Mathf.Lerp(0.35f, 1f, k);
                a.body.color = c;
                a.shade.color = new Color(0f, 0f, 0f, 0.55f * c.a);
            }
        }
        for (int i = used; i < pool.Count; i++)
            if (pool[i].rt.gameObject.activeSelf) pool[i].rt.gameObject.SetActive(false);
    }
}
