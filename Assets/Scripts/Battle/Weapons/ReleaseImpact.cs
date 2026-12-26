using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 溜め撃ち・薙ぎ払い（長押しを離した一撃）が当たった時の「重い手応え」（2026-12-08）
//   前は、溜め撃ちは普通の弾と同じ手応え、薙ぎ払いは小さな揺れと弱い振動だけで、ためた甲斐が伝わりにくかった。
//   1 回の解放の 1 体目（nth＝1）に強く、2 体目からは軽く：
//     ・一瞬の止め（ヒットストップ）：時間をほぼ止める（0.04〜0.09 秒。溜めた量・会心で長く）。止めている間も光は残る
//     ・白い閃光 → 二重の衝撃波の輪 → 放射状の光の筋 → 火花（満タン・会心は金）
//     ・画面の揺れ（溜めた量で強く）、満タンの 1 体目は画面が一瞬白く光る（揺れを切っている時は出さない）
//     ・振動（満タンの 1 体目は強く）、重い音（2 体目からは少しずつ軽い音を重ねる）
//   ダメージの数字は EnemyController が大きく出す（BigNumber が立っている間の一撃）。当たり・ダメージは何も変えない（見た目だけ）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ReleaseImpact : MonoBehaviour
{
    static ReleaseImpact instance;
    static readonly Color Gold = new Color(1f, 0.88f, 0.42f, 1f);
    const float StopCooldown = 0.18f;   // 止めを続けて掛けない間（薙ぎ払いの何体目かは止めない）

    // 立っている間に入った一撃は、数字を大きく出す（溜め撃ちの弾は EnemyController.releaseShotHit で分かる）
    public static bool BigNumber;

    Image flash;
    float lastStop = -9f;
    Coroutine stopRun, flashRun;

    static ReleaseImpact Ensure()
    {
        if (instance != null) return instance;
        GameObject go = new GameObject("ReleaseImpact", typeof(RectTransform));
        Canvas c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 4;   // HUD より奥（画面の外の矢印 5 より奥）
        instance = go.AddComponent<ReleaseImpact>();
        GameObject f = new GameObject("Flash", typeof(RectTransform));
        f.transform.SetParent(go.transform, false);
        RectTransform fr = (RectTransform)f.transform;
        fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = fr.offsetMax = Vector2.zero;
        instance.flash = f.AddComponent<Image>();
        instance.flash.color = new Color(1f, 1f, 1f, 0f);
        instance.flash.raycastTarget = false;
        f.SetActive(false);
        return instance;
    }

    // pos：当たった所、dir：押し出す向き、power：溜めた量（0〜1。溜め撃ちは 1）、nth：この解放で何体目か
    public static void Hit(Vector3 pos, Vector2 dir, float power, bool critical, Color element, int nth)
    {
        ReleaseImpact r = Ensure();
        power = Mathf.Clamp01(power);
        bool first = nth <= 1;
        bool strong = critical || power >= 1f;
        Color main = strong ? Gold : Color.white;
        float s = Mathf.Lerp(0.9f, 1.35f, power) * (strong ? 1.15f : 1f) * (first ? 1f : 0.7f);
        Vector3 at = pos + new Vector3(0f, 0.15f, 0f);

        // ── 光：閃光 → 輪 2 つ → 光の筋 → 火花 ──
        if (first) SkillFx.Burst(at, 2.6f * s, 0.4f * s, SkillFx.A(Color.white, 0.95f), 0.13f, SkillFx.Glow, "Effect", 9);
        SkillFx.Burst(at, 0.3f, (first ? 3.3f : 1.7f) * s, SkillFx.A(main, first ? 0.9f : 0.6f), 0.3f, null, "Effect", 8);
        SkillFx.Burst(at, 0.2f, (first ? 2.2f : 1.1f) * s, SkillFx.A(Color.Lerp(element, Color.white, 0.35f), first ? 0.65f : 0.4f), 0.4f, null, "Effect", 7);
        int rays = first ? 10 : 5;
        float spin = Random.Range(0f, Mathf.PI * 2f);
        for (int i = 0; i < rays; i++)
        {
            float a = spin + Mathf.PI * 2f * i / rays + Random.Range(-0.15f, 0.15f);
            Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            float far = s * Random.Range(1.5f, 2.6f) * (i % 2 == 0 ? 1f : 0.65f);
            SkillFx.Beam(at + d * 0.25f * s, at + d * far, SkillFx.A(i % 2 == 0 ? main : Color.white, 0.9f), Random.Range(0.14f, 0.2f), first ? 0.1f : 0.07f);
        }
        SkillParticles.Burst(at, main, first ? 18 : 8, first ? 5.5f : 3.5f, 0.35f, first ? 0.1f : 0.08f, 0f);

        // ── 揺れ・振動・音 ──
        CameraShake.Shake(Mathf.Lerp(0.05f, 0.13f, power) * (first ? 1f : 0.45f) * (critical ? 1.2f : 1f), first ? 0.16f : 0.1f);
        if (first) { if (strong) Haptics.Heavy(); else Haptics.Medium(); }
        if (first) Sound.PlayFirst(Sound.HitCombined, Sound.EnemyHitCrit, 0.9f, null, 0.06f);
        else Sound.Play(Sound.EnemyHitCrit, Mathf.Max(0.35f, 0.75f - 0.08f * nth), null, 0.04f, 0.12f);

        // ── 一瞬の止め・画面の白い光（1 体目だけ）──
        if (first && Time.unscaledTime - r.lastStop > StopCooldown)
        {
            r.lastStop = Time.unscaledTime;
            float stop = Mathf.Lerp(0.04f, 0.08f, power) + (critical ? 0.02f : 0f);
            if (r.stopRun != null) r.StopCoroutine(r.stopRun);
            r.stopRun = r.StartCoroutine(r.Stop(stop));
        }
        if (first && power >= 1f && GameSettings.ScreenShake)
        {
            if (r.flashRun != null) r.StopCoroutine(r.flashRun);
            r.flashRun = r.StartCoroutine(r.Flash(critical ? Gold : Color.white));
        }
    }

    IEnumerator Stop(float seconds)
    {
        SlowMotion.Request(this, 0.05f);
        yield return new WaitForSecondsRealtime(seconds);
        SlowMotion.Release(this);
        stopRun = null;
    }

    IEnumerator Flash(Color c)
    {
        flash.gameObject.SetActive(true);
        const float Dur = 0.12f;
        for (float t = 0f; t < Dur; t += Time.unscaledDeltaTime)
        {
            flash.color = new Color(c.r, c.g, c.b, 0.22f * (1f - t / Dur));
            yield return null;
        }
        flash.gameObject.SetActive(false);
        flashRun = null;
    }

    // 画面が替わる・消える時に、止めを必ず解く（止まったままにしない）
    void OnDisable()
    {
        SlowMotion.Release(this);
        if (flash != null) flash.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        SlowMotion.Release(this);
        if (instance == this) instance = null;
    }
}
