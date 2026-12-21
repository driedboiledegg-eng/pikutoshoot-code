using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-21 3 章の新しい敵のタイプ（docs/CHAPTER3_FINISH.md §2・docs/WEAPON_ENEMY_TYPES_PLAN.md）
//   ・硬い殻（岩とかげ）：殻は「当たった回数」で割れる。割れるまでは 1 回のダメージが小さい（×ShellTakenMul）。
//     割れると防御も下がって柔らかくなる。重い一撃より、細かく何度も当てる武器（2 章の短剣・細剣・連射）が効く
//   ・潜って現れる（土竜。EnemyMoveStyle.Burrow）：地面に潜り、盛り上がった土だけが寄ってくる（当たらない・狙われない）。
//     自機の近くで止まり、予告の円の後に飛び出す。しばらく地上で戦い、また潜る。近接・守りの武器が効く
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public partial class EnemyController
{
    // ━━━ 硬い殻 ━━━
    public const float ShellTakenMul = 0.2f;
    static readonly Color ShellColor = new Color(0.78f, 0.72f, 0.62f, 1f);
    [System.NonSerialized] public int shellHits;            // 0 より大きい間は殻がある（残りの当たりの回数）
    float shellDefenseAfter = 1f;                           // 割れた後の防御の倍率
    public bool HasShell => shellHits > 0;

    public void GiveShell(int hits, float defenseAfterRatio)
    {
        shellHits = Mathf.Max(0, hits);
        shellDefenseAfter = Mathf.Clamp01(defenseAfterRatio);
        if (shellHits > 0)
        {
            EnemyVisualController vc = GetComponent<EnemyVisualController>();
            if (vc != null) vc.SetSkillOutline(ShellColor);
        }
    }

    // 殻があれば 1 回分減らし、ダメージを小さくする。割れたら防御を下げる
    float ShellHit(float finalDamage)
    {
        if (shellHits <= 0) return finalDamage;
        shellHits--;
        Vector3 p = transform.position + Vector3.up * 0.3f;
        SkillParticles.Burst(p, ShellColor, 4, 1.4f, 0.35f, 0.08f, -4f);
        if (shellHits > 0) return Mathf.Max(1f, finalDamage * ShellTakenMul);
        // 割れた：破片が飛び散り、白く光る。縁取りは元の色へ
        defensePower *= shellDefenseAfter;
        SkillParticles.Burst(p, ShellColor, 16, 2.6f, 0.6f, 0.13f, -6f);
        SkillParticles.Burst(p, new Color(0.45f, 0.4f, 0.34f, 1f), 10, 2f, 0.5f, 0.1f, -6f);
        Sound.Play(Sound.Block, 0.9f, null, 0.08f);
        EnemyVisualController vc = GetComponent<EnemyVisualController>();
        if (vc != null) { vc.SetSkillOutline(null); vc.Flash(0.12f); }
        return finalDamage;
    }

    // ━━━ 潜って現れる ━━━
    enum BurrowState { Walk, Under, Warn, Above, Dig }
    BurrowState burrowState;
    float burrowTimer, burrowDirtTimer;
    GameObject burrowMound;
    SkillRangeMark burrowWarn;
    readonly List<Renderer> burrowHidden = new List<Renderer>();
    readonly List<Collider2D> burrowCols = new List<Collider2D>();
    const float BurrowSpeedMul = 1.7f, BurrowEmergeDist = 1.4f, BurrowWarnTime = 0.6f, BurrowAboveTime = 4.5f, BurrowDigTime = 0.4f;
    static readonly Color DirtColor = new Color(0.42f, 0.3f, 0.2f, 1f);

    // 潜っている（当たらない・狙われない・攻撃しない）
    public bool Burrowed => moveStyle == EnemyMoveStyle.Burrow && (burrowState == BurrowState.Under || burrowState == BurrowState.Warn);
    public bool Untouchable => Time.time < untouchableUntil || Burrowed;

    // 潜る動きをしている間は true（ふつうの動きはしない）
    bool UpdateBurrow()
    {
        if (moveStyle != EnemyMoveStyle.Burrow) return false;
        float dist = Vector2.Distance(transform.position, MoveTargetPos);
        switch (burrowState)
        {
            case BurrowState.Walk:
                // 画面に入ったら潜る
                if (OnScreen(0.4f)) { Dig(); return true; }
                return false;
            case BurrowState.Under:
                burrowTimer += Time.deltaTime;
                Vector2 dir = ((Vector2)MoveTargetPos - (Vector2)transform.position).normalized;
                transform.position += (Vector3)(dir * CurrentSpeed * BurrowSpeedMul * Time.deltaTime);
                burrowDirtTimer -= Time.deltaTime;
                if (burrowDirtTimer <= 0f)
                {
                    burrowDirtTimer = 0.14f;
                    SkillParticles.Burst(transform.position, DirtColor, 2, 0.7f, 0.35f, 0.07f, -3f);
                }
                if (burrowMound != null)
                    burrowMound.transform.localScale = new Vector3(0.75f, 0.32f + 0.04f * Mathf.Sin(Time.time * 18f), 1f);
                if (dist <= BurrowEmergeDist || burrowTimer > 7f)
                {
                    burrowState = BurrowState.Warn;
                    burrowTimer = 0f;
                    burrowWarn = SkillFx.WarnRing(transform.position, 0.6f, DirtColor, BurrowWarnTime);
                    Sound.Play(Sound.EnemyWindup, 0.5f, null, 0.1f);
                }
                return true;
            case BurrowState.Warn:
                burrowTimer += Time.deltaTime;
                if (burrowMound != null)   // 出る直前は土が震える
                    burrowMound.transform.localPosition = new Vector3(Mathf.Sin(Time.time * 60f) * 0.04f, 0f, 0f);
                if (burrowTimer >= BurrowWarnTime) Emerge();
                return true;
            case BurrowState.Above:
                burrowTimer += Time.deltaTime;
                if (burrowTimer >= BurrowAboveTime && dist > StopDistance + 0.6f) { Dig(); return true; }
                return false;
            default:   // Dig：沈んでいく（まだ当たる）
                burrowTimer += Time.deltaTime;
                if (burrowTimer >= BurrowDigTime) GoUnder();
                return true;
        }
    }

    bool OnScreen(float margin)
    {
        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic) return true;
        Vector3 c = cam.transform.position;
        float h = cam.orthographicSize - margin, w = cam.orthographicSize * cam.aspect - margin;
        Vector3 p = transform.position;
        return Mathf.Abs(p.x - c.x) < w && Mathf.Abs(p.y - c.y) < h;
    }

    void Dig()
    {
        burrowState = BurrowState.Dig;
        burrowTimer = 0f;
        SkillParticles.Burst(transform.position, DirtColor, 10, 1.6f, 0.45f, 0.1f, -5f);
        EnemyVisualController vc = GetComponent<EnemyVisualController>();
        if (vc != null) vc.SetSkillOutline(DirtColor, BurrowDigTime);
    }

    void GoUnder()
    {
        burrowState = BurrowState.Under;
        burrowTimer = 0f;
        burrowHidden.Clear(); burrowCols.Clear();
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
            if (r != null && r.enabled && (burrowMound == null || r.gameObject != burrowMound)) { r.enabled = false; burrowHidden.Add(r); }
        foreach (Collider2D c in GetComponentsInChildren<Collider2D>())
            if (c != null && c.enabled) { c.enabled = false; burrowCols.Add(c); }
        if (burrowMound == null)
        {
            burrowMound = new GameObject("BurrowMound");
            burrowMound.transform.SetParent(transform, false);
            SpriteRenderer sr = burrowMound.AddComponent<SpriteRenderer>();
            sr.sprite = StolenLoot.GlowSprite();
            sr.color = new Color(0.3f, 0.2f, 0.12f, 0.95f);
            RenderLayers.Set(sr, "Shadow");
            sr.sortingOrder = 1;
        }
        burrowMound.transform.localPosition = Vector3.zero;
        burrowMound.SetActive(true);
    }

    void Emerge()
    {
        burrowState = BurrowState.Above;
        burrowTimer = 0f;
        if (burrowWarn != null) { burrowWarn.Close(); burrowWarn = null; }
        if (burrowMound != null) burrowMound.SetActive(false);
        foreach (Renderer r in burrowHidden) if (r != null) r.enabled = true;
        foreach (Collider2D c in burrowCols) if (c != null) c.enabled = true;
        burrowHidden.Clear(); burrowCols.Clear();
        SkillParticles.Burst(transform.position + Vector3.up * 0.2f, DirtColor, 18, 2.4f, 0.55f, 0.12f, -7f);
        Sound.Play(Sound.BulletFall, 0.8f, null, 0.1f);
        EnemyVisualController vc = GetComponent<EnemyVisualController>();
        if (vc != null) vc.Flash(0.1f);
    }
}
