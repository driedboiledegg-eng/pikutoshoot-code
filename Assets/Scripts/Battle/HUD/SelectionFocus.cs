using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スキル・敵を選んでいる間の見せ方（2026-10-26、2026-10-27 見本に合わせて作り直し）
//
// ・盤面を少し暗くする（大事な物は透けて見えるくらい）
// ・画面の右下（スキルカードの並びの上）に、右から斜めの色の帯がシュッと走り、速さの線が流れる
//     色：スキルは水色、敵は脅威の色（FocusPanel.ThreatColor）
// ・その上に、右からすべり込んで（少し行き過ぎて戻る）姿が出る。着いた瞬間に白く光る
//     スキル … そのスキルを使っていた敵の姿（水色に透ける）と、その奥に半透明の大きなアイコン
//     敵   … 盤面の敵の姿をそのまま大きく写す（魔物化の見た目・動きもそのまま）。
//              立ち絵（EnemyProfile.portrait）がある敵は、その奥に立ち絵（脅威S・Aは物語のとおり黒塗り）
//   姿はドットがにじまないよう、1ドットが画面の整数ピクセルになる大きさにそろえる
// ・左下の情報の板は FocusPanel（スキル：SkillSelectionController、敵：EnemyTapDetail）
// ・見ている間は、プレイヤーのHP・MPのバーと自動スキルの印を薄くする
// ・カメラは動かさない（2026-10-27：上げないと、プレイヤーがちょうど板の上に見える）
// スローモーション中も同じ速さで動くよう、時間は unscaled で数える。
// 使い方：SelectionFocus.ShowSkill(data) / ShowEnemy(enemy) / Hide()
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SelectionFocus : MonoBehaviour
{
    // 姿の高さ（画面の高さに対する割合）
    public static float FigureHeight = 0.235f;
    // 姿の足元の高さ（スキルカードの並びの上から、画面の高さに対する割合）
    public static float FigureLift = 0.055f;
    // 姿の横の位置（画面の幅に対する割合。0＝左端、1＝右端）
    public static float FigureX = 0.76f;
    // 盤面を暗くする濃さ（大事な物は透けて見えるくらい）
    public static float DimAlpha = 0.32f;
    // スキルの時、使っていた敵の姿の濃さ（アイコンの後ろにぼんやり見えるくらい）
    public static float GhostAlpha = 0.28f;

    const float BandTime = 0.18f, FigureDelay = 0.08f, FigureTime = 0.36f, LeaveTime = 0.22f;
    const int SortBase = 300;   // 盤面の物より手前（Effect の層）

    static SelectionFocus instance;

    enum Mode { None, Skill, Enemy }
    Mode mode;
    SkillData skill;
    EnemyController enemy;
    Color accent = FocusPanel.SkillAccent;

    Camera cam;
    Transform stage;               // カメラに付いていく入れ物（暗幕・帯・姿）
    Transform figure;              // 姿の入れ物（すべり込み・大きさ）
    float showTime, leaveStart;
    bool leaving;
    float pixelWorld;              // 姿の元の絵の1ドットの大きさ（ワールド、入れ物の大きさ1の時）
    SpriteRenderer dim, band, aura, flash, icon, portrait;
    readonly List<SpriteRenderer> lines = new List<SpriteRenderer>();
    readonly List<float> lineSeeds = new List<float>();
    bool portraitSecret;
    GameObject ghost;
    Transform mirrorRoot;
    readonly List<SpriteRenderer> mirrorSrc = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> mirrorDst = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> scan = new List<SpriteRenderer>();
    MaterialPropertyBlock block;
    readonly List<int> rank = new List<int>();
    readonly Dictionary<SpriteRenderer, long> ghostKeys = new Dictionary<SpriteRenderer, long>();

    // 元の重なりの順（層が上の物ほど、同じ層なら順番が大きい物ほど手前）
    static long SortKey(SpriteRenderer sr)
    {
        if (sr == null) return long.MinValue;
        return (long)SortingLayer.GetLayerValueFromID(sr.sortingLayerID) * 1000000L + sr.sortingOrder;
    }
    Vector3 mirrorCenter;          // 敵の体の中心（敵の位置から、ワールド）
    float mirrorScale = 1f;
    float nextPeek, peekEnd;

    // 薄くするHUD（プレイヤーのHP・MPのバー、自動スキルの印）
    readonly List<CanvasGroup> faded = new List<CanvasGroup>();
    // ★ 2026-10-31 HP・MP・自動スキルは画面の上へ移したので、選んでいる間も薄くしない（下の板と重ならない）
    static readonly string[] FadeNames = { };

    public static void ShowSkill(SkillData data)
    {
        if (data == null) return;
        SelectionFocus f = Get();
        if (f.mode == Mode.Skill && f.skill == data && !f.leaving) return;
        f.Clear();
        f.mode = Mode.Skill;
        f.skill = data;
        f.accent = FocusPanel.SkillAccent;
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
        f.accent = e.profile != null ? FocusPanel.ThreatColor(e.profile.enemyClass) : FocusPanel.ThreatColor(EnemyClass.D);
        f.BuildEnemy();
    }

    public static void Hide()
    {
        if (instance == null || instance.mode == Mode.None) return;
        instance.mode = Mode.None;
        instance.leaving = true;
        instance.leaveStart = Time.unscaledTime;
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
        Clear();
        SetHudAlpha(1f);
    }

    // スキルカードの並びの上の端（画面のピクセル。見つからなければ -1）
    static readonly Vector3[] corners = new Vector3[4];
    public static float LaneTopScreenY()
    {
        SkillButtonUI any = FindObjectOfType<SkillButtonUI>();
        RectTransform lane = any != null ? any.transform.parent as RectTransform : null;
        if (lane == null) return -1f;
        Canvas c = lane.GetComponentInParent<Canvas>();
        Camera uiCam = c != null && c.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? c.rootCanvas.worldCamera : null;
        float top = -1f;
        foreach (Transform child in lane)
        {
            if (!child.gameObject.activeInHierarchy || !(child is RectTransform rt)) continue;
            rt.GetWorldCorners(corners);
            top = Mathf.Max(top, RectTransformUtility.WorldToScreenPoint(uiCam, corners[1]).y);
        }
        return top;
    }

    // ━━━ 組み立て ━━━
    void MakeStage()
    {
        stage = new GameObject("FocusStage").transform;
        figure = new GameObject("FocusFigure").transform;
        figure.SetParent(stage, false);
        showTime = Time.unscaledTime;
        leaving = false;
        pixelWorld = 0f;

        dim = NewSprite("Dim", White, SortBase - 60, stage);
        band = NewSprite("Band", BandSprite(), SortBase - 50, stage);
        for (int i = 0; i < 9; i++)
        {
            lines.Add(NewSprite("SpeedLine", White, SortBase - 45, stage));
            lineSeeds.Add(Random.value);
        }
        aura = NewSprite("Aura", SkillFx.Glow, SortBase - 30, figure);
        flash = NewSprite("Flash", SkillFx.Glow, SortBase + 80, figure);
        Hidden(dim); Hidden(band); Hidden(aura); Hidden(flash);
        foreach (SpriteRenderer l in lines) Hidden(l);

        CollectHud();
    }

    static void Hidden(SpriteRenderer sr) => sr.color = new Color(0f, 0f, 0f, 0f);

    SpriteRenderer NewSprite(string name, Sprite sprite, int order, Transform parent)
    {
        SpriteRenderer sr = new GameObject(name).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(parent, false);
        sr.sprite = sprite;
        RenderLayers.Set(sr, "Effect");
        sr.sortingOrder = order;
        return sr;
    }

    void BuildSkill()
    {
        MakeStage();
        GameObject owner = SkillMimicGhost.OwnerPrefab(skill);

        // アイコンが主役：大きく、はっきり手前に。使っていた敵の姿は後ろに薄く（2026-10-27）
        if (skill.iconSprite != null)
        {
            icon = NewSprite("SkillIcon", skill.iconSprite, SortBase + 60, figure);
            float h = Mathf.Max(skill.iconSprite.bounds.size.y, 0.01f);
            float iconSize = 1.05f;   // 姿の高さを1とした大きさ
            icon.transform.localScale = Vector3.one * iconSize / h;
            Vector3 want = new Vector3(-0.22f, -0.02f, 0f);
            icon.transform.localPosition = want - skill.iconSprite.bounds.center * (iconSize / h);   // 絵の基準点が中心でなくても、絵の中心をそこに置く
        }

        // そのスキルを使っていた敵の姿（水色に透ける）
        if (owner != null)
        {
            ghost = EnemyVisualClone.Create(owner, figure.position, figure);
            if (ghost != null)
            {
                float h = PrefabHeight(owner, out float px);
                float s = 1f / Mathf.Max(h, 0.3f);
                ghost.transform.localScale = Vector3.one * s * 1.1f;   // 表示される時、入れ物の中心に置かれる
                pixelWorld = px * s * 1.1f;
                EnemyVisualClone.Tint(ghost, new Color(0f, 0f, 0f, 0f));
            }
        }
    }

    void BuildEnemy()
    {
        MakeStage();

        // 盤面の敵をそのまま写す
        mirrorRoot = new GameObject("Mirror").transform;
        mirrorRoot.SetParent(figure, false);
        Bounds b = BodyBounds(enemy);
        mirrorCenter = b.center - enemy.transform.position;
        mirrorScale = 1f / Mathf.Max(b.size.y, 0.3f);
        mirrorRoot.localScale = Vector3.one * mirrorScale;
        RebuildMirror();
        if (mirrorSrc.Count > 0 && mirrorSrc[0] != null && mirrorSrc[0].sprite != null)
        {
            SpriteRenderer s0 = mirrorSrc[0];
            pixelWorld = s0.sprite.bounds.size.y / Mathf.Max(s0.sprite.rect.height, 1f) * Mathf.Abs(s0.transform.lossyScale.y) * mirrorScale;
        }

        // 立ち絵（あれば、写した姿の奥に大きく）
        EnemyProfile p = enemy.profile;
        if (p != null && p.portrait != null)
        {
            // 姿の真後ろ、少し上に（立ち絵の基準点は足元なので、絵の中心で合わせる）
            portrait = NewSprite("Portrait", p.portrait, SortBase - 10, figure);
            float h = Mathf.Max(p.portrait.bounds.size.y, 0.01f);
            float k = 1.28f / h;
            portrait.transform.localScale = Vector3.one * k;
            portrait.transform.localPosition = new Vector3(-0.04f, 0.32f, 0f) - p.portrait.bounds.center * k;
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
        if (stage == null) { SetHudAlpha(1f); return; }
        if (mode == Mode.Enemy && (enemy == null || !enemy.gameObject.activeInHierarchy)) Hide();

        float now = Time.unscaledTime;
        float t = now - showTime;
        float leave = leaving ? Mathf.Clamp01((now - leaveStart) / LeaveTime) : 0f;
        if (leaving && leave >= 1f) { Clear(); SetHudAlpha(1f); return; }
        float fadeOut = 1f - leave;

        Camera c = Cam();
        if (c == null) return;
        float halfH = c.orthographicSize, halfW = halfH * c.aspect;
        Vector3 camPos = c.transform.position;
        stage.position = new Vector3(camPos.x, camPos.y, 0f);

        // 画面の位置（ワールド、カメラの中心から）
        float laneTop = Mathf.Max(LaneTopScreenY(), HPBarUI.PanelTopScreenY);   // ★ 2026-10-31 下の専用エリアの上
        float bottom01 = (laneTop > 0f ? laneTop / Screen.height : 0.2f) + FigureLift;
        float size = halfH * 2f * FigureHeight;
        size *= PixelSnap(size, halfH);
        float footY = -halfH + bottom01 * halfH * 2f;
        float centerY = footY + size * 0.5f;
        float inX = -halfW + FigureX * halfW * 2f;

        // 暗幕（White は 4px＝0.25ユニット）
        float dimK = Mathf.Clamp01(t / 0.15f) * fadeOut;
        dim.transform.localPosition = Vector3.zero;
        dim.transform.localScale = new Vector3(halfW * 2.4f * 4f, halfH * 2.4f * 4f, 1f);
        dim.color = new Color(0.02f, 0.01f, 0.05f, DimAlpha * dimK);

        // 斜めの色帯（右の端を基準に、右から左へ伸びる）
        float bandK = Ease3(Mathf.Clamp01(t / BandTime));
        float bandW = halfW * 2f * 0.72f, bandH = size * 1.08f;
        Vector2 bandPx = band.sprite.bounds.size;
        band.transform.localScale = new Vector3(bandW / bandPx.x * bandK, bandH / bandPx.y, 1f);
        band.transform.localPosition = new Vector3(halfW + 0.05f, centerY - size * 0.02f, 0f);
        band.color = new Color(accent.r, accent.g, accent.b, 0.62f * fadeOut * Mathf.Clamp01(t / 0.08f));

        // 速さの線（帯の中を右から左へ流れる）
        float pxWorld = halfH * 2f / Screen.height;
        for (int i = 0; i < lines.Count; i++)
        {
            float seed = lineSeeds[i];
            float speed = halfW * (2.2f + seed * 1.6f);
            float x = halfW - Mathf.Repeat(now * speed + seed * 97f, bandW * 1.2f);
            float y = centerY + (Mathf.Repeat(seed * 7.31f, 1f) - 0.5f) * bandH * 0.9f;
            float len = halfW * (0.18f + 0.3f * Mathf.Repeat(seed * 3.7f, 1f));
            float th = pxWorld * (2f + Mathf.Floor(seed * 3f));
            SpriteRenderer l = lines[i];
            l.transform.localPosition = new Vector3(x, y, 0f);
            l.transform.localScale = new Vector3(len * 4f, th * 4f, 1f);
            float edge = Mathf.Clamp01((x - (halfW - bandW)) / (bandW * 0.3f));   // 帯の左の端では消える
            l.color = new Color(1f, 1f, 1f, (0.18f + 0.22f * seed) * edge * bandK * fadeOut);
        }

        // 姿：右からすべり込み、少し行き過ぎて戻る。閉じる時は右へ抜ける
        float ft = Mathf.Clamp01((t - FigureDelay) / FigureTime);
        float k = t < FigureDelay ? 0f : EaseBack(ft);
        float outX = halfW + size * 0.8f;
        float fx = Mathf.LerpUnclamped(outX, inX, k);
        if (leaving) fx = Mathf.Lerp(fx, outX, leave * leave);
        figure.localPosition = new Vector3(fx, centerY, 0f);
        figure.localScale = Vector3.one * size;
        float a = Mathf.Clamp01((t - FigureDelay) / 0.12f) * fadeOut;

        // 姿の後ろの色の光と、着いた瞬間の白い光
        aura.transform.localScale = Vector3.one * 1.5f / Mathf.Max(aura.sprite.bounds.size.y, 0.01f);
        aura.color = new Color(accent.r, accent.g, accent.b, 0.45f * a);
        float landT = t - (FigureDelay + FigureTime * 0.55f);
        float fl = landT < 0f ? 0f : Mathf.Clamp01(1f - landT / 0.28f);
        flash.transform.localScale = Vector3.one * (0.9f + 0.9f * (1f - fl)) / Mathf.Max(flash.sprite.bounds.size.y, 0.01f);
        flash.color = new Color(1f, 1f, 1f, 0.85f * fl * fl * fadeOut);

        if (icon != null) icon.color = new Color(1f, 1f, 1f, 0.95f * a);

        if (ghost != null)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(now * 4f);
            Color g = Color.Lerp(SkillMimicGhost.GhostColor, new Color(0.9f, 0.98f, 1f), 0.15f * pulse);
            EnemyVisualClone.Tint(ghost, new Color(g.r, g.g, g.b, GhostAlpha * a));   // 後ろにぼんやり
            // 部品は表示された後に作られるので、毎回、盤面より手前の層へ移す。
            //   重なりの順は元の順（層→順番）のまま、1つずつ番号を振り直す（元の順を縮めると同じ番号になり、手が顔の手前に出ていた）
            ghost.GetComponentsInChildren(true, scan);
            foreach (SpriteRenderer sr in scan)
                if (!ghostKeys.ContainsKey(sr)) ghostKeys[sr] = SortKey(sr);
            scan.Sort((x, y) => ghostKeys[x].CompareTo(ghostKeys[y]));
            for (int i = 0; i < scan.Count; i++)
            {
                if (scan[i].sortingLayerName != "Effect") RenderLayers.Set(scan[i], "Effect");
                scan[i].sortingOrder = SortBase + i;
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
                    if (now >= nextPeek)
                    {
                        peekEnd = now + Random.Range(0.06f, 0.12f);
                        nextPeek = peekEnd + Random.Range(1.5f, 4f);
                    }
                    if (now < peekEnd) col = new Color(0.7f, 0.66f, 0.74f, 1f);
                }
            }
            col.a = 0.92f * a;
            portrait.color = col;
        }

        SetHudAlpha(Mathf.Lerp(1f, 0.3f, dimK));
    }

    // 1ドットが画面の整数ピクセルになるよう、大きさを少しだけ変える倍率
    float PixelSnap(float size, float halfH)
    {
        if (pixelWorld <= 0f) return 1f;
        float px = pixelWorld * size * Screen.height / (halfH * 2f);
        if (px < 0.5f) return 1f;
        return Mathf.Max(1f, Mathf.Round(px)) / px;
    }

    static float Ease3(float x) => 1f - (1f - x) * (1f - x) * (1f - x);
    static float EaseBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float u = x - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }

    void UpdateMirror(float alpha)
    {
        if (enemy == null) return;
        CollectSources(scan);
        if (scan.Count != mirrorSrc.Count) RebuildMirror();   // 部品が増えた・減った
        if (block == null) block = new MaterialPropertyBlock();

        // 重なりの順：元の順（層→順番）で並べ、1つずつ番号を振る
        rank.Clear();
        for (int i = 0; i < mirrorSrc.Count; i++) rank.Add(i);
        rank.Sort((x, y) => SortKey(mirrorSrc[x]).CompareTo(SortKey(mirrorSrc[y])));
        for (int r = 0; r < rank.Count; r++)
            if (mirrorDst[rank[r]] != null) mirrorDst[rank[r]].sortingOrder = SortBase + r;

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
            Transform t = dst.transform;
            t.localPosition = src.transform.position - origin;
            t.localRotation = src.transform.rotation;
            t.localScale = src.transform.lossyScale;
        }
        // 敵の向き（左右）が変わっても、写した姿は同じ所に収める
        mirrorRoot.localScale = Vector3.one * mirrorScale;
    }

    // ━━━ 見ている間、プレイヤーのHP・MPのバーと自動スキルの印を薄くする ━━━
    void CollectHud()
    {
        faded.RemoveAll(g => g == null);
        foreach (string n in FadeNames)
        {
            GameObject o = GameObject.Find(n);
            if (o == null) continue;
            CanvasGroup g = o.GetComponent<CanvasGroup>();
            if (g == null) g = o.AddComponent<CanvasGroup>();
            if (!faded.Contains(g)) faded.Add(g);
        }
    }

    void SetHudAlpha(float alpha)
    {
        for (int i = faded.Count - 1; i >= 0; i--)
        {
            if (faded[i] == null) { faded.RemoveAt(i); continue; }
            faded[i].alpha = alpha;
        }
    }

    Camera Cam()
    {
        if (cam == null) cam = Camera.main;
        return cam;
    }

    void Clear()
    {
        if (stage != null) Destroy(stage.gameObject);
        stage = null;
        figure = null;
        ghost = null;
        mirrorRoot = null;
        icon = portrait = dim = band = aura = flash = null;
        lines.Clear();
        lineSeeds.Clear();
        ghostKeys.Clear();
        mirrorSrc.Clear();
        mirrorDst.Clear();
        leaving = false;
    }

    // ━━━ 絵 ━━━
    static Sprite white;
    static Sprite White
    {
        get
        {
            if (white == null)
                white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 16f);
            return white;
        }
    }

    // 斜めの帯（右が濃く、左へ消える。上下の縁に明るい線）。右の端が基準点
    static Sprite bandSprite;
    static Sprite BandSprite()
    {
        if (bandSprite != null) return bandSprite;
        const int w = 160, h = 48, slant = 16;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Point,
            name = "FocusBand"
        };
        Color[] px = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            int shift = Mathf.RoundToInt((float)y / (h - 1) * slant);   // 上ほど右へずれる（右上がりの斜め）
            bool rim = y <= 1 || y >= h - 2;
            for (int x = 0; x < w; x++)
            {
                int lx = x - shift;
                float a = 0f;
                if (lx >= 0)
                {
                    float u = (float)lx / (w - slant);
                    a = Mathf.Round(Mathf.Clamp01(u * 1.7f) * 6f) / 6f;   // ドットらしく段をつける
                    if (rim) a = Mathf.Clamp01(u * 3f);
                }
                float lum = rim ? 1f : 0.85f;
                px[y * w + x] = new Color(lum, lum, lum, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        bandSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(1f, 0.5f), 32f);
        return bandSprite;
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

    // Prefab の絵の高さ（並べる前なので、絵の大きさ×拡大率で見積もる）。pixel：その絵の1ドットの大きさ
    static float PrefabHeight(GameObject prefab, out float pixel)
    {
        float h = 0f;
        pixel = 0f;
        foreach (SpriteRenderer sr in prefab.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.sprite == null || sr.gameObject.name.StartsWith("HeldWeapon")) continue;
            float s = Mathf.Abs(sr.transform.lossyScale.y);
            float sh = sr.sprite.bounds.size.y * s;
            if (sh > h)
            {
                h = sh;
                pixel = sr.sprite.bounds.size.y / Mathf.Max(sr.sprite.rect.height, 1f) * s;
            }
        }
        return h > 0f ? h : 1f;
    }
}
