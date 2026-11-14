using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ★ 頭上の魂（2026-10-23。2026-11-14 作り直し：docs/CHAPTER1_SKILL_REDESIGN.md §2-1）
//   スキルは「倒した敵から奪った技を、閉じ込めた敵の魂を使って真似ている」。それを全スキル共通で見せる：
//   1. ためと同時に結晶がその敵の色に光り、小さな魂の玉が結晶から上へ飛び出す（0.15 秒）
//   2. 頭の上 1.6 マス（武器の輪より上）で玉がほどけて敵の姿になる。中身は透けたまま、縁取りを白く太く。色はスキルの色。結晶と細い光の鎖でつなぐ
//   3. 敵の構えを、ための長さだけ取る。放つ瞬間に魂も技を放つ構えをする
//   4. 放った後、玉に戻って鎖に引かれて結晶へ吸い込まれる（0.3 秒）→ 結晶が一度光る
//   5. 大きさ：小さい敵は最低限まで大きく、大きい敵は上限で抑える。自動は小さめ・短め（0.8 秒）。ほかの魂が出ている間は重ねて出さない
//   6. 名前の札など文字は出さない
public class SkillMimicGhost : MonoBehaviour
{
    const float Height = 1.6f;                 // 頭の上（結晶の中心から）
    const float MinH = 1.0f, MaxH = 1.7f;      // 魂の姿の高さ（マス）
    const float OrbTime = 0.15f, ReturnTime = 0.3f, ReleasePose = 0.35f, AutoHold = 0.8f;
    const float Alpha = 0.72f;

    static Dictionary<SkillData, GameObject> owners;
    static SkillMimicGhost current;
    static Material whiteMaterial;

    // 戦闘の始めに1回（最初のスキルで止まらないように）
    public static void Prepare()
    {
        if (owners != null) return;
        owners = new Dictionary<SkillData, GameObject>();
        EncyclopediaDatabase.Build();
        foreach (EncyclopediaDatabase.EnemyEntry e in EncyclopediaDatabase.Enemies)
        {
            if (e == null || e.prefab == null) continue;
            foreach (SkillData s in e.useSkills)
                if (s != null && !owners.ContainsKey(s)) owners[s] = e.prefab;
        }
    }

    // ★ 2026-10-26：そのスキルを使う敵の Prefab（無ければ null）。スキルを選んでいる時、右側に姿を出すのに使う
    public static GameObject OwnerPrefab(SkillData data)
    {
        if (data == null) return null;
        Prepare();
        return owners.TryGetValue(data, out GameObject prefab) ? prefab : null;
    }

    // 以前の呼び方（位置だけ）。結晶に付いていかないので、できれば下の Play を使う
    public static void Play(SkillData data, Vector3 casterPos, EnemyPartsVisual.SkillPose pose, float duration = 1.8f)
        => Play(data, null, pose, duration, false, GhostColorDefault, casterPos);

    // caster：結晶（プレイヤー）　hold：ための長さ（放つまで）　auto：自動のスキル（小さめ・短め）　color：スキルの色
    public static void Play(SkillData data, Transform caster, EnemyPartsVisual.SkillPose pose, float hold, bool auto, Color color, Vector3? at = null)
    {
        if (data == null) return;
        Prepare();
        if (!owners.TryGetValue(data, out GameObject prefab) || prefab == null) return;
        if (current != null) return;   // ほかの魂が出ている間は重ねない

        GameObject root = new GameObject("SkillMimicGhost");
        Vector3 basePos = caster != null ? caster.position : (at ?? Vector3.zero);
        root.transform.position = basePos;
        SkillMimicGhost g = root.AddComponent<SkillMimicGhost>();
        current = g;
        g.caster = caster; g.fallback = basePos; g.prefab = prefab; g.pose = pose; g.auto = auto;
        g.hold = auto ? Mathf.Min(AutoHold, Mathf.Max(0.5f, hold)) : Mathf.Max(0.5f, hold);
        color.a = 1f;
        g.color = color;
        g.StartCoroutine(g.Run());
    }

    // ★ 予告（ため）が延ばされた（黒羽の群れなど）：魂も構えを続ける
    public static void ExtendHold(float seconds) { if (current != null) current.hold += Mathf.Max(0f, seconds); }

    public static readonly Color GhostColorDefault = new Color(0.55f, 0.88f, 1f, 1f);
    public static readonly Color GhostColor = new Color(0.55f, 0.88f, 1f, 0.85f);   // 選んでいる時の右の姿（SelectionFocus）が使う

    Transform caster;
    Vector3 fallback;
    GameObject prefab, ghost;
    EnemyPartsVisual.SkillPose pose;
    bool auto;
    float hold;
    Color color;
    SpriteRenderer orb, chain, aura;
    readonly List<SpriteRenderer> bodyRenderers = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> outlineRenderers = new List<SpriteRenderer>();
    float t;

    Vector3 Crystal => (caster != null ? caster.position : fallback) + Vector3.up * 0.25f;
    Vector3 Anchor => (caster != null ? caster.position : fallback) + Vector3.up * Height;
    float Scale => auto ? 0.75f : 1f;

    IEnumerator Run()
    {
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        object moodKey = this;
        // ① 結晶がその色に光り、玉が飛び出す
        if (crystal != null) crystal.SetMood(moodKey, new PlayerSlimeVisual.Mood { facet = color, facetBlend = 1f });
        orb = SkillFx.Make("SoulOrb", SkillFx.Glow, Crystal, 0.3f * Scale, SkillFx.A(Color.Lerp(color, Color.white, 0.5f), 0.95f), "Effect", 14);
        chain = SkillFx.Make("SoulChain", SkillFx.Glow, Crystal, 0.1f, SkillFx.A(color, 0f), "Effect", 12);
        for (float k = 0f; k < 1f; k += Time.deltaTime / OrbTime)
        {
            float e = 1f - (1f - k) * (1f - k);
            orb.transform.position = Vector3.Lerp(Crystal, Anchor, e);
            SkillFx.SetDiameter(orb, (0.3f + 0.2f * k) * Scale);
            UpdateChain(orb.transform.position, 0.6f * k);
            if (crystal != null) crystal.GetMood(moodKey).facetBlend = 1f - 0.5f * k;
            yield return null;
        }

        // ② 玉がほどけて敵の姿に
        ghost = EnemyVisualClone.Create(prefab, Anchor, transform);
        if (ghost == null) { Finish(crystal, moodKey); yield break; }
        aura = SkillFx.Make("GhostAura", SkillFx.Glow, Anchor, 1.6f * Scale, SkillFx.A(color, 0f), "Effect", 10, transform);
        yield return null; yield return null; yield return null;   // 部品が組み上がるのを待つ
        if (ghost == null) { Finish(crystal, moodKey); yield break; }
        FitAndOutline();
        SkillFx.Burst(Anchor, 0.3f * Scale, 1.8f * Scale, SkillFx.A(Color.Lerp(color, Color.white, 0.4f), 0.8f), 0.3f, SkillFx.Glow, "Effect", 13);
        SkillParticles.Burst(Anchor, color, 12, 2f, 0.45f, 0.09f);
        if (orb != null) orb.color = SkillFx.A(orb.color, 0f);

        // ③ 構えを取り続ける（ための長さ。延ばされたら続ける）
        EnemyPartsVisual parts = ghost.GetComponent<EnemyPartsVisual>();
        Vector3 target = (caster != null ? caster.position : fallback) + Vector3.down * 3f;
        if (parts != null && pose != EnemyPartsVisual.SkillPose.None) parts.PlaySkillPose(pose, hold + 0.3f, target);
        float elapsed = 0f;
        float appear = 0f;
        while (elapsed < hold)
        {
            if (caster == null && !(fallback != Vector3.zero)) break;
            elapsed += Time.deltaTime;
            appear = Mathf.Min(1f, appear + Time.deltaTime / 0.2f);
            Follow(elapsed, appear);
            yield return null;
        }

        // ④ 放つ構え（もう一度短く）→ 白く光る
        if (ghost != null)
        {
            if (parts != null && pose != EnemyPartsVisual.SkillPose.None) parts.PlaySkillPose(pose, ReleasePose, target);
            SkillFx.Burst(ghost.transform.position, 0.6f * Scale, 1.6f * Scale, SkillFx.A(Color.white, 0.75f), 0.2f, SkillFx.Glow, "Effect", 13);
            for (float k = 0f; k < ReleasePose * 0.6f; k += Time.deltaTime) { Follow(elapsed + k, 1f); yield return null; }
        }

        // ⑤ 玉に戻り、鎖に引かれて結晶へ
        Vector3 from = ghost != null ? ghost.transform.position : Anchor;
        for (float k = 0f; k < 1f; k += Time.deltaTime / ReturnTime)
        {
            float e = k * k;
            if (ghost != null)
            {
                ghost.transform.localScale = ghostScale * Mathf.Max(0.01f, 1f - k * 1.2f);
                TintAll(Mathf.Max(0f, 1f - k * 1.5f));
            }
            if (orb != null)
            {
                orb.color = SkillFx.A(Color.Lerp(color, Color.white, 0.5f), Mathf.Clamp01(k * 2f));
                orb.transform.position = Vector3.Lerp(from, Crystal, e);
                SkillFx.SetDiameter(orb, (0.5f - 0.25f * k) * Scale);
            }
            UpdateChain(orb != null ? orb.transform.position : Crystal, 0.6f * (1f - k));
            if (aura != null) aura.color = SkillFx.A(color, 0.4f * (1f - k));
            yield return null;
        }
        if (crystal != null) { crystal.FlashCrystal(0.7f); crystal.Swell(0.5f); }
        SkillParticles.Burst(Crystal, color, 8, 1.5f, 0.35f, 0.08f);
        Finish(crystal, moodKey);
    }

    Vector3 ghostScale = Vector3.one;

    // 大きさを揃え（高さ MinH〜MaxH）、白い太い縁取りを付ける
    void FitAndOutline()
    {
        bodyRenderers.Clear();
        foreach (SpriteRenderer sr in ghost.GetComponentsInChildren<SpriteRenderer>(true))
            if (sr != null && sr.sprite != null) bodyRenderers.Add(sr);
        if (bodyRenderers.Count == 0) return;
        ghost.transform.position = Anchor;   // 複製は親（この物）の位置に置かれるので、まず頭の上へ
        Bounds b = bodyRenderers[0].bounds;
        foreach (SpriteRenderer sr in bodyRenderers) b.Encapsulate(sr.bounds);
        float h = Mathf.Max(0.05f, b.size.y);
        float want = Mathf.Clamp(h * 1.6f, MinH, MaxH) * Scale;
        float s = want / h;
        ghost.transform.localScale = Vector3.one * s;
        ghostScale = ghost.transform.localScale;
        // 真ん中を頭の上に
        Vector3 center = b.center;
        ghost.transform.position += Anchor - (Anchor + (center - Anchor) * s);
        anchorOffset = ghost.transform.position - Anchor;

        Material white = WhiteMaterial();
        outlineRenderers.Clear();
        Vector2[] dirs = { Vector2.up, Vector2.down, Vector2.left, Vector2.right, new Vector2(0.7f, 0.7f), new Vector2(-0.7f, 0.7f), new Vector2(0.7f, -0.7f), new Vector2(-0.7f, -0.7f) };
        foreach (SpriteRenderer src in bodyRenderers)
        {
            float px = 1.6f / Mathf.Max(1f, src.sprite.pixelsPerUnit);   // 太め（約 1.6 ドット）
            foreach (Vector2 d in dirs)
            {
                GameObject o = new GameObject("Outline");
                o.transform.SetParent(src.transform, false);
                o.transform.localPosition = (Vector3)(d * px);
                SpriteRenderer r = o.AddComponent<SpriteRenderer>();
                r.sprite = src.sprite; r.flipX = src.flipX; r.flipY = src.flipY;
                if (white != null) r.material = white;
                r.sortingLayerID = src.sortingLayerID; r.sortingOrder = src.sortingOrder - 1;
                r.color = new Color(1f, 1f, 1f, 0f);
                outlineRenderers.Add(r);
            }
        }
        TintAll(0f);
    }

    Vector3 anchorOffset;

    void Follow(float time, float appear)
    {
        if (ghost == null) return;
        Vector3 bob = new Vector3(0f, Mathf.Sin(time * 5f) * 0.04f, 0f);
        ghost.transform.position = Anchor + anchorOffset + bob;
        // 体は透けたまま脈打ち、縁取りは白くはっきり
        float pulse = 0.5f + 0.5f * Mathf.Sin(time * 9f);
        TintAll(appear, pulse);
        if (aura != null)
        {
            aura.transform.position = ghost.transform.position;
            SkillFx.SetDiameter(aura, (1.5f + 0.25f * pulse) * Scale);
            aura.color = SkillFx.A(color, 0.3f * appear);
        }
        UpdateChain(ghost.transform.position + Vector3.down * 0.3f * Scale, 0.6f * appear);
    }

    void TintAll(float a, float pulse = 0f)
    {
        Color body = Color.Lerp(color, Color.white, 0.2f * pulse);
        foreach (SpriteRenderer sr in bodyRenderers) if (sr != null) sr.color = new Color(body.r, body.g, body.b, Alpha * a);
        foreach (SpriteRenderer sr in outlineRenderers) if (sr != null) sr.color = new Color(1f, 1f, 1f, 0.95f * a);
    }

    // 結晶と魂をつなぐ細い光の鎖（ゆれる）
    void UpdateChain(Vector3 to, float alpha)
    {
        if (chain == null) return;
        Vector3 from = Crystal;
        Vector3 d = to - from;
        float len = d.magnitude;
        chain.transform.position = (from + to) * 0.5f;
        chain.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        float native = Mathf.Max(0.001f, chain.sprite.bounds.size.x);
        chain.transform.localScale = new Vector3(Mathf.Max(0.01f, len) / native, (0.07f + 0.02f * Mathf.Sin(Time.time * 20f)) / native, 1f);
        chain.color = SkillFx.A(Color.Lerp(color, Color.white, 0.5f), alpha * (0.8f + 0.2f * Mathf.Sin(Time.time * 14f)));
    }

    void Finish(PlayerSlimeVisual crystal, object moodKey)
    {
        if (crystal != null) crystal.ClearMood(moodKey);
        if (current == this) current = null;
        Destroy(gameObject);
    }

    void Update()
    {
        t += Time.deltaTime;
        // 使い手が消えた（倒れた）・長すぎる時は片付ける
        if ((caster == null && fallback == Vector3.zero) || t > hold + 4f) Finish(PlayerSlimeVisual.Current, this);
    }

    void OnDestroy()
    {
        if (current == this) current = null;
        PlayerSlimeVisual c = PlayerSlimeVisual.Current;
        if (c != null) c.ClearMood(this);
        if (orb != null) Destroy(orb.gameObject);
        if (chain != null) Destroy(chain.gameObject);
    }

    static Material WhiteMaterial()
    {
        if (whiteMaterial == null)
        {
            Shader shader = Shader.Find("GUI/Text Shader");
            whiteMaterial = shader != null ? new Material(shader) : null;
        }
        return whiteMaterial;
    }
}
