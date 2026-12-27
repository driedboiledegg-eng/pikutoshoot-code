using UnityEngine;

// ★ 2026-12-27 獣使いに呼ばれた獣が、森の闇から決まった所まで駆けて来る（docs/CHAPTER1_REWORK.md §37）。着くまでは攻撃しない
[DefaultExecutionOrder(150)]   // 自分で歩く処理の後、絵（CodeFigureView 200）の前
public class BeastArrive : MonoBehaviour
{
    Vector3 from, to; float age, seconds; Rigidbody2D rb; EnemyController who; Renderer[] old;   // old：コードの体が付くまでの 1 コマ、前の絵を出さない
    public static void Run(EnemyController e, Vector3 from, Vector3 to, float seconds)
    {
        BeastArrive b = e.gameObject.AddComponent<BeastArrive>(); b.from = from; b.to = to; b.seconds = seconds; b.rb = e.GetComponent<Rigidbody2D>(); SkillStatus.Of(e).HoldAttacks(seconds + 0.15f); b.who = e; b.old = System.Array.FindAll(e.GetComponentsInChildren<Renderer>(), r => !r.forceRenderingOff); foreach (Renderer r in b.old) r.forceRenderingOff = true; b.Put(0f);
    }
    void Show() { if (old == null) return; foreach (Renderer r in old) if (r != null) r.forceRenderingOff = false; old = null; }
    void OnDestroy() => Show();
    void LateUpdate() { if (old != null && (CodeFigureView.For(who) != null || age > 0.1f)) Show(); age += Time.deltaTime; float k = Mathf.Clamp01(age / seconds); Put(1f - (1f - k) * (1f - k)); if (k >= 1f) Destroy(this); }
    void Put(float k) { Vector3 p = Vector3.Lerp(from, to, k); transform.position = p; if (rb != null) rb.position = p; }
}
