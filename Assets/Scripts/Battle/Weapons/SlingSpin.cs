using UnityEngine;

// ★ 2026-11-11 投石紐の見た目：持ち手（紐の輪の先）を軸に、溜まるほど速く回す。放つと止まり、また溜まると回る。
//   溜まりは外から受け取る（プレイヤー：RangedWeapon.IdleCharge01、敵：EnemyWeapon.IdleCharge01）。
//   位置は軌道・構えの処理が毎フレーム決める「絵の中心」を、持ち手が来る所に読み替える（持ち手が軌道の点に乗る）。
//   LateUpdate の順番を後ろにして、軌道（WeaponBase.Update）・構え（EnemyVisualController.LateUpdate）の後に動かす
// ★ 2026-11-12 放つ動き（RangedMotion.Sling）：放つ時は、今の角度から少なくとも一回転して、石の側が狙いの方を向いた所で放つ。
//   進み（0〜1）は外から受け取る（プレイヤー：WeaponBase の構え（Firing）の進み、敵：EnemyVisualController の構えの時間）。
//   溜まりの見せ方は、石の通り道の軌跡（TrailRenderer。溜まるほど太く・明るく・長い）
[DefaultExecutionOrder(1000)]
public class SlingSpin : MonoBehaviour
{
    public System.Func<float> charge01;   // 0〜1
    public System.Func<bool> active;      // false の間は触らない（敵がほかの動きをしている最中）
    public System.Func<float> windup;     // 放つ動きの進み 0〜1。動いていない時は負（null でもよい）
    public System.Func<Vector2> aim;      // 放つ向き（放つ動きの始まりで一度読む）
    const float MaxSpeed = 800f;          // 満タンの回転（度/秒）。2026-11-12 1080 から少し遅く
    public const float ChargeSeconds = 5f; // ★ 2026-11-12 満タンまでの秒数（8→5。プレイヤー・敵の両方がこれを使う）
    const float GripFromTop = 0.06f;      // 持ち手：絵の上端から絵の高さのこの割合だけ下
    const float StoneFromBottom = 0.12f;  // 石：絵の下端から絵の高さのこの割合だけ上

    public Vector3 StonePos { get; private set; }   // 石の所（放つ時に弾をここから出す）

    SpriteRenderer sr;
    TrailRenderer trail;
    float angle, speed;
    bool winding;
    float windStart, windDelta;
    bool hasPlaced; Vector3 lastPivot, lastPlaced;   // 前のフレームの軸と、自分が置いた位置（親からの相対）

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
        float w = windup != null ? windup() : -1f;
        if (w < 0f && active != null && !active()) { winding = false; ShowTrail(0f); return; }
        float c = charge01 != null ? Mathf.Clamp01(charge01()) : 0f;
        float dt = Time.deltaTime;

        if (w >= 0f)
        {
            // 放つ動き：今の角度から少なくとも一回転し、石の側が狙いの方を向く角度で終わる（終わりほど速い）
            if (!winding)
            {
                winding = true;
                windStart = angle;
                Vector2 a = aim != null ? aim() : Vector2.down;
                if (a.sqrMagnitude < 0.0001f) a = Vector2.down;
                float target = Mathf.Atan2(a.x, -a.y) * Mathf.Rad2Deg;   // 絵の下端（石）が a を向く角度
                windDelta = Mathf.Repeat(target - windStart, 360f) + 360f;
            }
            float e = Mathf.Clamp01(w) * Mathf.Clamp01(w);
            float next = Mathf.Repeat(windStart + windDelta * e, 360f);
            // ★ 2026-11-12 慣性：放った後は、その時の速さから滑らかに止まる（以前はピタッと止まっていた）
            if (dt > 0f) speed = Mathf.Repeat(next - angle, 360f) / dt;
            angle = next;
        }
        else
        {
            winding = false;
            // 回転：溜まるほど速く（放った直後は 0 へすっと戻る）
            float want = MaxSpeed * c * c;
            speed = Mathf.MoveTowards(speed, want, (want < speed ? 2200f : 1500f) * dt);   // 2026-11-12 減速をゆるく（慣性）
            angle = Mathf.Repeat(angle + speed * dt, 360f);
        }

        // 持ち手を、軌道・構えが決めた点に置く。
        // ★ 2026-11-12 敵が構え（busy）の間は、敵側が武器の位置を置き直さない。その時に毎フレーム「今の位置＝軸」と読むと
        //   ずらした分が積み重なって飛んでいった（羊飼いの投石紐が変な方向へ）。前のフレームに自分が置いた位置のままなら、軸は前のまま
        Transform t = transform;
        Bounds b = sr.sprite.bounds;
        Vector3 gripLocal = new Vector3(0f, b.max.y - b.size.y * GripFromTop, 0f);
        Quaternion rot = Quaternion.Euler(0f, 0f, angle);
        //   比べるのは親からの相対位置（敵本体が歩いて動いても、自分が置いたままかどうかが分かる）
        Vector3 pivotLocal = hasPlaced && t.localPosition == lastPlaced ? lastPivot : t.localPosition;
        Vector3 pivot = t.parent != null ? t.parent.TransformPoint(pivotLocal) : pivotLocal;
        t.rotation = rot;
        t.position = pivot - rot * Vector3.Scale(gripLocal, t.lossyScale);
        lastPivot = pivotLocal; lastPlaced = t.localPosition; hasPlaced = true;
        StonePos = t.TransformPoint(new Vector3(0f, b.min.y + b.size.y * StoneFromBottom, 0f));

        // 軌跡：石の通り道。溜まるほど太く明るく長い。放つ動きの間は溜まりに関係なくはっきり出す
        ShowTrail(w >= 0f ? Mathf.Max(c, 0.7f) : c);
    }

    void ShowTrail(float strength)
    {
        if (sr.forceRenderingOff && GetComponent<WeaponLook>() == null) strength = 0f;   // ★ 2026-12-26 紐を体の絵の方で描いている敵（羊飼い）：軌跡も体の絵が描く
        if (trail == null)
        {
            if (strength <= 0.05f) return;
            GameObject o = new GameObject("SlingTrail");
            trail = ProjectileTrailHelper.AddTrail(o, new Color(1f, 0.9f, 0.6f, 0.8f), new Color(1f, 0.7f, 0.3f, 0f), 0.25f, 0.07f, 0f,
                RenderLayers.GetName(sr), sr.sortingOrder - 1);   // 親にしない（武器の拡大率を受けない）
            o.transform.position = StonePos;
            trail.Clear();
        }
        trail.transform.position = StonePos;
        bool on = strength > 0.05f;
        if (!on) { if (trail.emitting) { trail.emitting = false; trail.Clear(); } return; }
        trail.emitting = true;
        trail.time = Mathf.Lerp(0.12f, 0.3f, strength);
        trail.widthMultiplier = Mathf.Lerp(0.4f, 1.4f, strength);
        trail.startColor = new Color(1f, 0.9f, 0.6f, Mathf.Lerp(0.25f, 0.9f, strength));
        trail.endColor = new Color(1f, 0.7f, 0.3f, 0f);
    }

    void OnDisable() { hasPlaced = false; if (trail != null) { trail.emitting = false; trail.Clear(); } }
    void OnDestroy() { if (trail != null) Destroy(trail.gameObject); }
}
