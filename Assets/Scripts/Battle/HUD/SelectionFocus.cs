using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スキル・敵を選んでいる間の見せ方（2026-10-26）
//
// ・カメラ：ゆるやかに上へ動き、敵陣に寄る（画面の上に空きができ、そこに敵の情報を出す：EnemyTapDetail）
// ・画面の右側に、右からすべり込みながら現れる：
//     スキル … そのスキルを使っていた敵の姿（水色に透ける）と、その奥に半透明の大きなアイコン
//     敵   … 盤面の敵の姿をそのまま大きく写す（魔物化の見た目・動きもそのまま）。
//              立ち絵（EnemyProfile.portrait）がある敵は、その奥に立ち絵（脅威S・Aは物語のとおり黒塗り）
// ・閉じると、右へ抜けながら消え、カメラは元の高さへ戻る
// スローモーション中も同じ速さで動くよう、時間は unscaled で数える。
// 使い方：SelectionFocus.ShowSkill(data) / ShowEnemy(enemy) / Hide()
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SelectionFocus : MonoBehaviour
{
    // 選んでいる間、カメラが上がる量（画面の高さに対する割合）
    public static float CameraRise = 0.13f;
    // 右側の姿の高さ（画面の高さに対する割合）
    public static float FigureHeight = 0.26f;

    const float SlideInTime = 0.4f, SlideOutTime = 0.25f;
    const int SortBase = 300;   // 盤面の物より手前（Effect の層）

    static SelectionFocus instance;

    enum Mode { None, Skill, Enemy }
    Mode mode;
    SkillData skill;
    EnemyController enemy;

    // カメラ
    Camera cam;
    float camOffset, camVelocity;
    Vector3 camApplied;

    // 右側の姿（盤面の上に置く）
    Transform figure;              // 入れ物（すべり込み・大きさ）
    float appear;                  // 0（右の外）〜1（定位置）
    bool leaving;
    SpriteRenderer backShade, icon, portrait;
    bool portraitSecret;
    GameObject ghost;
    Transform mirrorRoot;
    readonly List<SpriteRenderer> mirrorSrc = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> mirrorDst = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> scan = new List<SpriteRenderer>();
    MaterialPropertyBlock block;
    Vector3 mirrorCenter;          // 敵の体の中心（敵の位置から、ワールド）
    float mirrorScale = 1f;
    float nextPeek, peekEnd;

    public static void ShowSkill(SkillData data)
    {
        if (data == null) return;
        SelectionFocus f = Get();
        if (f.mode == Mode.Skill && f.skill == data && !f.leaving) return;
        f.Clear();
        f.mode = Mode.Skill;
        f.skill = data;
        f.BuildSkill();
    }

    public static void ShowEnemy(EnemyController e)
    {
        if (e == null) return;
        SelectionFocus f = Get();
        if (f.mode == Mode.Enemy && f.enemy == e && !f.leaving) return;
        f.Clear();
        f.mode = Mode.Enemy;
        f.enemy = e;
        f.BuildEnemy();
    }

    public static void Hide()
    {
        if (instance == null || instance.mode == Mode.None) return;
        instance.mode = Mode.None;
        instance.leaving = true;
    }

    static SelectionFocus Get()
    {
        if (instance == null)
            instance = new GameObject("SelectionFocus").AddComponent<SelectionFocus>();
        return instance;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
        if (cam != null) cam.transform.position -= camApplied;
        Clear();
    }

    // ━━━ 組み立て ━━━
    void MakeFigureRoot()
    {
        figure = new GameObject("FocusFigure").transform;
        appear = 0f;
        leaving = false;

        // 姿の後ろの暗いもや（にぎやかな盤面の上でも、姿が浮き上がって見えるように）
        backShade = NewSprite("Shade", SkillFx.Glow, SortBase - 20);
        backShade.color = new Color(0f, 0f, 0f, 0f);
    }

    SpriteRenderer NewSprite(string name, Sprite sprite, int order)
    {
        SpriteRenderer sr = new GameObject(name).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(figure, false);
        sr.sprite = sprite;
        RenderLayers.Set(sr, "Effect");
        sr.sortingOrder = order;
        return sr;
    }

    void BuildSkill()
    {
        MakeFigureRoot();
        GameObject owner = SkillMimicGhost.OwnerPrefab(skill);

        // 奥に、半透明の大きなアイコン
        if (skill.iconSprite != null)
        {
            icon = NewSprite("SkillIcon", skill.iconSprite, SortBase - 10);
            float h = Mathf.Max(skill.iconSprite.bounds.size.y, 0.01f);
            icon.transform.localScale = Vector3.one * (owner != null ? 0.85f : 1f) / h;   // 姿の高さを1とした大きさ
            icon.transform.localPosition = owner != null ? new Vector3(0.15f, 0.12f, 0f) : Vector3.zero;
        }

        // そのスキルを使っていた敵の姿（水色に透ける）
        if (owner != null)
        {
            ghost = EnemyVisualClone.Create(owner, figure.position, figure);
            if (ghost != null)
            {
                float h = PrefabHeight(owner);
                ghost.transform.localScale = Vector3.one / Mathf.Max(h, 0.3f);   // 表示される時、入れ物の中心に置かれる
                EnemyVisualClone.Tint(ghost, new Color(0f, 0f, 0f, 0f));
            }
        }
    }

    void BuildEnemy()
    {
        MakeFigureRoot();

        // 盤面の敵をそのまま写す
        mirrorRoot = new GameObject("Mirror").transform;
        mirrorRoot.SetParent(figure, false);
        Bounds b = BodyBounds(enemy);
        mirrorCenter = b.center - enemy.transform.position;
        mirrorScale = 1f / Mathf.Max(b.size.y, 0.3f);
        mirrorRoot.localScale = Vector3.one * mirrorScale;
        RebuildMirror();

        // 立ち絵（あれば、写した姿の奥に大きく）
        EnemyProfile p = enemy.profile;
        if (p != null && p.portrait != null)
        {
            portrait = NewSprite("Portrait", p.portrait, SortBase - 10);
            float h = Mathf.Max(p.portrait.bounds.size.y, 0.01f);
            portrait.transform.localScale = Vector3.one * 1.9f / h;
            portrait.transform.localPosition = new Vector3(0.25f, 0.35f, 0f);
            portraitSecret = p.enemyClass == EnemyClass.S || p.enemyClass == EnemyClass.A;
            nextPeek = Time.unscaledTime + Random.Range(1f, 3f);
        }
    }

    // 写す元の絵（浮かべた武器・HPバー・影は除く）
    void CollectSources(List<SpriteRenderer> into)
    {
        into.Clear();
        if (enemy == null) return;
        enemy.GetComponentsInChildren(true, into);
        for (int i = into.Count - 1; i >= 0; i--)
        {
            SpriteRenderer sr = into[i];
            if (sr.gameObject.name.StartsWith("HeldWeapon") || sr.GetComponentInParent<Canvas>() != null ||
                sr.sortingLayerName == "Shadow")
                into.RemoveAt(i);
        }
    }

    void RebuildMirror()
    {
        foreach (SpriteRenderer d in mirrorDst) if (d != null) Destroy(d.gameObject);
        mirrorDst.Clear();
        CollectSources(mirrorSrc);
        foreach (SpriteRenderer src in mirrorSrc)
        {
            SpriteRenderer d = new GameObject("Part").AddComponent<SpriteRenderer>();
            d.transform.SetParent(mirrorRoot, false);
            RenderLayers.Set(d, "Effect");
            mirrorDst.Add(d);
        }
    }

    // ━━━ 毎フレーム ━━━
    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        UpdateCamera(dt);

        if (figure == null) return;
        if (mode == Mode.Enemy && (enemy == null || !enemy.gameObject.activeInHierarchy)) Hide();

        appear = leaving ? Mathf.MoveTowards(appear, 0f, dt / SlideOutTime)
                         : Mathf.MoveTowards(appear, 1f, dt / SlideInTime);
        if (leaving && appear <= 0f) { Clear(); return; }

        Camera c = Cam();
        if (c == null) return;
        float halfH = c.orthographicSize, halfW = halfH * c.aspect;
        float size = halfH * 2f * FigureHeight;
        float k = leaving ? appear * appear : 1f - (1f - appear) * (1f - appear) * (1f - appear);   // 入りはなめらかに止まる
        Vector3 camPos = c.transform.position;
        float inX = camPos.x + halfW * 0.5f, outX = camPos.x + halfW * 1.25f;
        figure.position = new Vector3(Mathf.Lerp(outX, inX, k), camPos.y + halfH * 0.12f, 0f);
        figure.localScale = Vector3.one * size;
        float a = Mathf.Clamp01(appear * 1.4f);

        if (backShade != null)
        {
            backShade.transform.localScale = Vector3.one * 2.4f / Mathf.Max(backShade.sprite != null ? backShade.sprite.bounds.size.y : 1f, 0.01f);
            backShade.color = new Color(0f, 0f, 0f, 0.55f * a);
        }
        if (icon != null) icon.color = new Color(1f, 1f, 1f, (ghost != null ? 0.35f : 0.6f) * a);

        if (ghost != null)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
            Color g = Color.Lerp(SkillMimicGhost.GhostColor, new Color(0.9f, 0.98f, 1f), 0.2f * pulse);
            EnemyVisualClone.Tint(ghost, new Color(g.r, g.g, g.b, SkillMimicGhost.GhostColor.a * a));
            // 部品は表示された後に作られるので、毎回、盤面より手前の層へ移す（移した物は飛ばす）
            foreach (SpriteRenderer sr in ghost.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr.sortingLayerName == "Effect") continue;
                int order = Mathf.Clamp(sr.sortingOrder, -200, 200) / 4;
                RenderLayers.Set(sr, "Effect");
                sr.sortingOrder = SortBase + order;
            }
        }

        if (mirrorRoot != null) UpdateMirror(a);

        if (portrait != null)
        {
            Color col = Color.white;
            if (portraitSecret)
            {
                // 物語のとおり黒塗り。予兆の章では、ときどき一瞬透ける
                col = new Color(0.05f, 0.04f, 0.08f, 1f);
                if (StoryProgress.CurrentStagePerception == PerceptionState.Unstable)
                {
                    if (Time.unscaledTime >= nextPeek)
                    {
                        peekEnd = Time.unscaledTime + Random.Range(0.06f, 0.12f);
                        nextPeek = peekEnd + Random.Range(1.5f, 4f);
                    }
                    if (Time.unscaledTime < peekEnd) col = new Color(0.7f, 0.66f, 0.74f, 1f);
                }
            }
            col.a = 0.95f * a;
            portrait.color = col;
        }
    }

    void UpdateMirror(float alpha)
    {
        if (enemy == null) return;
        CollectSources(scan);
        if (scan.Count != mirrorSrc.Count) RebuildMirror();   // 部品が増えた・減った
        if (block == null) block = new MaterialPropertyBlock();

        Vector3 origin = enemy.transform.position + mirrorCenter;
        for (int i = 0; i < mirrorSrc.Count; i++)
        {
            SpriteRenderer src = mirrorSrc[i], dst = mirrorDst[i];
            if (dst == null) continue;
            if (src == null) { dst.enabled = false; continue; }
            dst.enabled = src.enabled && src.gameObject.activeInHierarchy;
            if (!dst.enabled) continue;
            dst.sprite = src.sprite;
            dst.sharedMaterial = src.sharedMaterial;
            src.GetPropertyBlock(block);
            dst.SetPropertyBlock(block);
            dst.flipX = src.flipX;
            dst.flipY = src.flipY;
            Color c = src.color;
            c.a *= alpha;
            dst.color = c;
            dst.sortingOrder = SortBase + Mathf.Clamp(src.sortingOrder, -200, 200) / 4;
            Transform t = dst.transform;
            t.localPosition = src.transform.position - origin;
            t.localRotation = src.transform.rotation;
            t.localScale = src.transform.lossyScale;
        }
        // 敵の向き（左右）が変わっても、写した姿は同じ所に収める
        mirrorRoot.localScale = Vector3.one * mirrorScale;
    }

    // ━━━ カメラ：選んでいる間は上へ ━━━
    // ほかの処理（揺れ・ボスの登場）もカメラを動かすので、前のフレームに足した分を引いてから、新しい分を足す
    void UpdateCamera(float dt)
    {
        Camera c = Cam();
        if (c == null) return;
        float target = mode != Mode.None ? c.orthographicSize * 2f * CameraRise : 0f;
        camOffset = Mathf.SmoothDamp(camOffset, target, ref camVelocity, 0.35f, Mathf.Infinity, dt);
        if (mode == Mode.None && Mathf.Abs(camOffset) < 0.002f) camOffset = 0f;
        c.transform.position -= camApplied;
        camApplied = new Vector3(0f, camOffset, 0f);
        c.transform.position += camApplied;
    }

    Camera Cam()
    {
        if (cam == null)
        {
            cam = Camera.main;
            camApplied = Vector3.zero;
        }
        return cam;
    }

    void Clear()
    {
        if (figure != null) Destroy(figure.gameObject);
        figure = null;
        ghost = null;
        mirrorRoot = null;
        icon = portrait = backShade = null;
        mirrorSrc.Clear();
        mirrorDst.Clear();
        leaving = false;
        appear = 0f;
    }

    // ━━━ 大きさを測る ━━━
    // 敵の体の絵の範囲（浮かべている武器・HPバーは除く）
    public static Bounds BodyBounds(EnemyController ec)
    {
        bool found = false;
        Bounds bounds = new Bounds(ec.transform.position, Vector3.one * 0.5f);
        foreach (SpriteRenderer sr in ec.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!sr.enabled || sr.sprite == null) continue;
            if (sr.gameObject.name.StartsWith("HeldWeapon")) continue;
            if (sr.GetComponentInParent<Canvas>() != null) continue;
            if (sr.sortingLayerName == "Shadow") continue;
            if (!found) { bounds = sr.bounds; found = true; }
            else bounds.Encapsulate(sr.bounds);
        }
        return bounds;
    }

    // Prefab の絵の高さ（並べる前なので、絵の大きさ×拡大率で見積もる）
    static float PrefabHeight(GameObject prefab)
    {
        float h = 0f;
        foreach (SpriteRenderer sr in prefab.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.sprite == null || sr.gameObject.name.StartsWith("HeldWeapon")) continue;
            h = Mathf.Max(h, sr.sprite.bounds.size.y * Mathf.Abs(sr.transform.lossyScale.y));
        }
        return h > 0f ? h : 1f;
    }
}
