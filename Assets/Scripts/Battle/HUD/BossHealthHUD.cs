using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// ★ ボス・中ボスのHP（2026-10-22、2026-10-23 1つだけに）
//   画面の上に、脅威B以上の敵のHPを1体ぶんだけ出す。どの敵を出すかは次の順で決める：
//   ① プレイヤーが詳細を見た敵（EnemyTapDetail → Focus）。倒れるまで、または別の敵の詳細を見るまで
//   ② それ以外は、脅威が上の敵（S＞A＞B）。同じ脅威なら、最後にダメージを受けた敵（まだなら先に出てきた敵）
// ★ 2026-12-08 作り直し（開発者：ボスとバーが重なって見にくい・いきなりある・スキルが小さすぎる）。プレイヤーの操作盤と同じ作り：
//   ・板 1 枚（Pix の枠）に、左＝どくろ・名前・判子「脅威B」・太い HP のバー（数字つき）、右＝スキルの札（大きな四角・下に名前）
//   ・出る時：登場の演出（StageCinematics.BossBusy）が終わってから、上からすべり降りる → HP が 0 から満ちる → スキルの札が順にぽんと出る
//   ・敵が板の後ろに来たら、板を薄くする（ボスが隠れないように）
//   ・スキルの札：黒い扇が残りのクールタイム、秒は大きく。残り 1.5 秒で黄、構えに入ると橙に脈打ち、ため（予告）の間は赤く光る＝ここですくませれば取りやめ
public class BossHealthHUD : MonoBehaviour
{
    static readonly List<EnemyController> candidates = new List<EnemyController>();
    static EnemyController focused;
    static BossHealthHUD instance;

    // 板の大きさ（Canvas の基準 1080 幅）
    const float Width = 1010f, PanelH = 150f;
    const float LeftW = 560f;                 // 名前・HP の側
    const float BarH = 50f, CellMax = 96f, CellGap = 12f, CellNameH = 24f;
    static readonly Color FrameColor = new Color(0.62f, 0.3f, 0.3f);   // HP の溝のふち（赤み）
    // ★ 2026-10-31 勝利条件の札が、ボスの板の下へよけるため
    public static bool Visible => instance != null && instance.alpha > 0.5f;
    public static float ShownHeight => PanelH + 8f;

    EnemyController shownEnemy;
    RectTransform root, body;
    Image fill, lag, glow, panel;
    TextMeshProUGUI nameText, classText, hpText;
    RectTransform brkRoot; Image brkBack, brkFill, brkGlow;   // ★ 2026-12-18 崩しのゲージ（HP の下の細い金のバー）
    float brkShown;
    readonly List<Image> notches = new List<Image>();   // HP のバーの刻み（段階のあるボスは 2/3・1/3）
    RectTransform classPlate;
    static EnemyController highlighted;
    CanvasGroup group;
    float shown = 1f, alpha, enter, fillIn, behind;
    float homeY;

    class SkillCell { public EnemySkillSlot slot; public RectTransform rect, card; public Image frame, shade; public TextMeshProUGUI time, name; }
    RectTransform skillRow;
    readonly List<SkillCell> cells = new List<SkillCell>();
    static readonly Color RingNormal = new Color(0.55f, 0.6f, 0.75f, 1f), RingSoon = new Color(1f, 0.85f, 0.3f, 1f),
                          RingReady = new Color(1f, 0.55f, 0.15f, 1f), RingWindup = new Color(1f, 0.25f, 0.2f, 1f);

    static int Rank(EnemyController e)
    {
        if (e == null || e.profile == null) return -1;
        switch (e.profile.enemyClass)
        {
            case EnemyClass.SSS:
            case EnemyClass.S: return 3;
            case EnemyClass.A: return 2;
            case EnemyClass.B: return 1;
            default: return -1;
        }
    }

    // ★ 2026-10-25：リザルトの画面の上に出たままにならないよう隠す
    public static void HideAll()
    {
        if (instance != null) instance.gameObject.SetActive(false);
    }

    public static void Register(EnemyController e)
    {
        if (Rank(e) < 1 || e.isSummoned) return;   // 魔物使いに呼ばれた狼などは出さない
        DefeatRecord.Note(e);   // ★ 2026-11-19 負けた画面に出すボスとして覚える
        candidates.RemoveAll(c => c == null);
        if (!candidates.Contains(e)) candidates.Add(e);
        Ensure();
    }

    // プレイヤーが詳細を見た敵（脅威B以上なら、上の板に出す）
    public static void Focus(EnemyController e)
    {
        if (Rank(e) < 1) return;
        focused = e;
        Register(e);
    }

    // 詳細を見ている敵の板を光らせる。null で戻す。
    //   戻り値：その敵が上の板に出ている（＝詳細の板にHPバーはいらない）
    public static bool Highlight(EnemyController e)
    {
        highlighted = e;
        if (e == null) return false;
        Focus(e);
        return Rank(e) >= 1 && instance != null;
    }

    static void Ensure()
    {
        if (instance != null) return;
        PauseManager pause = FindObjectOfType<PauseManager>();
        Canvas canvas = pause != null && pause.pauseButton != null ? pause.pauseButton.GetComponentInParent<Canvas>() : FindObjectOfType<Canvas>();
        if (canvas == null) return;

        RectTransform root = UITheme.NewRect("BossHP", canvas.rootCanvas.transform);
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
        root.pivot = new Vector2(0.5f, 1f);
        root.sizeDelta = new Vector2(Width, PanelH);
        float scale = canvas.rootCanvas.scaleFactor > 0f ? canvas.rootCanvas.scaleFactor : 1f;
        float safeTop = (Screen.height - Screen.safeArea.yMax) / scale;
        float homeY = -safeTop - BattleHUDLayout.Row2Top;
        root.anchoredPosition = new Vector2(-30f, homeY);   // 右上の一時停止のボタンをよける
        instance = root.gameObject.AddComponent<BossHealthHUD>();
        instance.root = root;
        instance.homeY = homeY;
        instance.group = root.gameObject.AddComponent<CanvasGroup>();
        instance.group.blocksRaycasts = false;
        instance.group.alpha = 0f;
        instance.Build();
    }

    void Build()
    {
        body = UITheme.NewRect("Body", root);
        UITheme.Stretch(body);

        glow = UITheme.NewPanel(body, new Color(1f, 0.85f, 0.45f, 0f), "Glow");
        glow.sprite = GeneratedSprites.RadialGlow; glow.type = Image.Type.Simple;
        UITheme.Stretch(glow.rectTransform, -50f, -40f, -50f, -40f);

        // 板（プレイヤーの操作盤と同じ枠）
        panel = UITheme.NewPanel(body, Color.white, "Panel");
        Pix.Apply(panel, Pix.Shape.Frame, new Color(UITheme.Panel.r, UITheme.Panel.g, UITheme.Panel.b, 0.88f));
        UITheme.Stretch(panel.rectTransform);

        // 左の上の段：どくろ・名前・判子
        Image skull = UIArt.Icon(body, PixIcons.Get("skull"), "Skull");
        skull.color = UITheme.Danger;
        Place(skull.rectTransform, new Vector2(22f, -18f), new Vector2(46f, 46f));
        nameText = UITheme.NewText(body, "", 40f, UITheme.Text, TextAlignmentOptions.Left, "Name");
        GameFonts.UseHeavy(nameText);
        FocusPanel.Outline(nameText, 0.25f, new Color(0.06f, 0.05f, 0.1f));
        nameText.textWrappingMode = TextWrappingModes.NoWrap;
        nameText.enableAutoSizing = true; nameText.fontSizeMin = 22f; nameText.fontSizeMax = 40f;
        Place(nameText.rectTransform, new Vector2(78f, -12f), new Vector2(LeftW - 78f - 120f, 56f));
        Image plate = UITheme.NewPanel(body, UITheme.Danger, "Class");
        Pix.Apply(plate, Pix.Shape.Solid, UITheme.Danger, true);
        classPlate = plate.rectTransform;
        Place(classPlate, new Vector2(78f, -18f), new Vector2(104f, 42f));
        classText = UITheme.NewText(classPlate, "", 26f, UITheme.LightText, TextAlignmentOptions.Center, "Text");
        GameFonts.UseHeavy(classText);
        UITheme.Stretch(classText.rectTransform);

        // 左の下の段：太い HP のバー（数字つき）
        Image well = UITheme.NewPanel(body, Color.white, "HPWell");
        Pix.Apply(well, Pix.Shape.Well, FrameColor);
        RectTransform wr = well.rectTransform;
        Place(wr, new Vector2(18f, -PanelH + BarH + 20f), new Vector2(LeftW - 18f, BarH));
        lag = Bar(wr, new Color(1f, 0.92f, 0.75f, 0.95f), "Lag");
        fill = Bar(wr, new Color(0.82f, 0.14f, 0.12f), "Fill");
        foreach (float r in new[] { 0.5f, 0.25f })
        {
            Image n = UITheme.NewPanel(wr, new Color(0.04f, 0.03f, 0.06f, 0.7f), "Notch" + r);
            n.sprite = null; n.type = Image.Type.Simple;
            notches.Add(n);
            RectTransform nr = n.rectTransform;
            nr.anchorMin = new Vector2(Mathf.Lerp(0.02f, 0.98f, r), 0.18f); nr.anchorMax = new Vector2(Mathf.Lerp(0.02f, 0.98f, r), 0.82f);
            nr.sizeDelta = new Vector2(4f, 0f); nr.anchoredPosition = Vector2.zero;
        }
        // ★ 2026-12-18 崩しのゲージ：HP の溝のすぐ下に細く。ボスがためている間は光って脈打つ＝当てる時
        brkRoot = UITheme.NewRect("Break", body);
        Place(brkRoot, new Vector2(26f, -131f), new Vector2(LeftW - 34f, 15f));
        brkGlow = UITheme.NewPanel(brkRoot, new Color(1f, 0.85f, 0.35f, 0f), "Glow");
        brkGlow.sprite = GeneratedSprites.RadialGlow; brkGlow.type = Image.Type.Simple;
        UITheme.Stretch(brkGlow.rectTransform, -16f, -10f, -16f, -10f);
        brkBack = UITheme.NewPanel(brkRoot, new Color(0.08f, 0.06f, 0.1f, 0.85f), "Back");
        brkBack.sprite = White; brkBack.type = Image.Type.Simple;
        UITheme.Stretch(brkBack.rectTransform);
        brkFill = UITheme.NewPanel(brkRoot, new Color(1f, 0.8f, 0.3f), "Fill");
        brkFill.sprite = White; brkFill.type = Image.Type.Filled;
        brkFill.fillMethod = Image.FillMethod.Horizontal; brkFill.fillOrigin = 0; brkFill.fillAmount = 0f;
        UITheme.Stretch(brkFill.rectTransform, 3f, 3f, 3f, 3f);

        hpText = UITheme.NewText(wr, "", 30f, Color.white, TextAlignmentOptions.Right, "HP");
        GameFonts.UseHeavy(hpText);
        FocusPanel.Outline(hpText, 0.3f, new Color(0.25f, 0f, 0f));
        hpText.textWrappingMode = TextWrappingModes.NoWrap;
        UITheme.Stretch(hpText.rectTransform, 0f, 0f, 22f, 0f);

        // 右：スキルの札の段
        skillRow = UITheme.NewRect("Skills", body);
        skillRow.anchorMin = new Vector2(0f, 0f); skillRow.anchorMax = new Vector2(1f, 1f);
        skillRow.offsetMin = new Vector2(LeftW + 10f, 8f); skillRow.offsetMax = new Vector2(-14f, -8f);

        // 状態の印（板のすぐ下、左から）
        BossHealthHUD self = this;
        StatusIconRow row = StatusIconRow.Create(root, 46f, 6f, true,
            () => self != null && self.shownEnemy != null ? self.shownEnemy.gameObject : null);
        RectTransform rr = row.Rect;
        rr.anchorMin = rr.anchorMax = new Vector2(0f, 0f);
        rr.pivot = new Vector2(0f, 1f);
        rr.sizeDelta = new Vector2(600f, 46f);
        rr.anchoredPosition = new Vector2(18f, -6f);

        foreach (Graphic g in root.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
    }

    // 左上を基準に置く（pos は左上の角、y は下へ負）
    static void Place(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static Sprite white;
    static Sprite White => white != null ? white : (white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f)));

    static Image Bar(RectTransform parent, Color color, string n)
    {
        Image img = UITheme.NewPanel(parent, color, n);
        img.sprite = White; img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Horizontal;
        img.fillOrigin = 0;
        UITheme.Stretch(img.rectTransform, 10f, 10f, 10f, 10f);
        return img;
    }

    static bool Alive(EnemyController e) => e != null && e.HPRatio > 0f;

    EnemyController Pick()
    {
        if (Alive(focused)) return focused;
        focused = null;
        candidates.RemoveAll(c => !Alive(c));
        EnemyController best = null;
        foreach (EnemyController c in candidates)
        {
            if (best == null) { best = c; continue; }
            int rc = Rank(c), rb = Rank(best);
            if (rc > rb || (rc == rb && c.lastDamagedTime > best.lastDamagedTime)) best = c;
        }
        return best;
    }

    static float EaseOutBack(float k) { k = Mathf.Clamp01(k); float c = 1.70158f; return 1f + (c + 1f) * Mathf.Pow(k - 1f, 3f) + c * Mathf.Pow(k - 1f, 2f); }
    static float Ease(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }

    void Update()
    {
        // 登場の演出の間は出さない（演出が終わってから、すべり降りる）
        bool intro = StageCinematics.BossBusy;
        EnemyController target = intro ? shownEnemy : Pick();
        if (target != shownEnemy)
        {
            bool wasEmpty = shownEnemy == null;
            shownEnemy = target;
            if (target != null)
            {
                nameText.text = target.profile.jobName;
                classText.text = $"脅威{target.profile.enemyClass}";
                FitClassPlate();
                shown = target.HPRatio;
                if (wasEmpty) { enter = 0f; fillIn = 0f; }   // 初めて出る時：すべり降りて HP が満ちる
                else fillIn = 1f;
            }
            BuildSkillCells(target);
        }

        bool show = shownEnemy != null && !intro;
        float goal = show ? 1f : 0f;
        alpha = Mathf.MoveTowards(alpha, goal, Time.unscaledDeltaTime * (goal > 0f ? 4f : 1.5f));
        if (show) enter = Mathf.Min(1f, enter + Time.unscaledDeltaTime / 0.45f);
        else if (shownEnemy == null) enter = Mathf.Max(0f, enter - Time.unscaledDeltaTime / 0.35f);

        // 敵が板の後ろにいる時は薄くする
        float wantBehind = AnyEnemyBehind() ? 1f : 0f;
        behind = Mathf.MoveTowards(behind, wantBehind, Time.unscaledDeltaTime * 4f);
        group.alpha = alpha * Mathf.Lerp(1f, 0.3f, behind);
        root.anchoredPosition = new Vector2(root.anchoredPosition.x, homeY + (1f - EaseOutBack(enter)) * (PanelH + 60f));
        if (shownEnemy == null) return;

        // HP：出た時は 0 から満ちる（0.7 秒）
        float ratio = Mathf.Clamp01(shownEnemy.HPRatio);
        if (enter >= 0.6f) fillIn = Mathf.Min(1f, fillIn + Time.unscaledDeltaTime / 0.7f);
        float shownRatio = ratio * Ease(fillIn);
        fill.fillAmount = shownRatio;
        shown = Mathf.MoveTowards(shown, ratio, Time.deltaTime * 0.6f);
        lag.fillAmount = fillIn < 1f ? shownRatio : Mathf.Max(shown, ratio);
        hpText.text = $"{Mathf.Max(0f, shownEnemy.GetCurrentHP() * Ease(fillIn)):0} / {shownEnemy.maxHP:0}";

        // 詳細を見ている敵なら、板を光らせる
        bool lit = highlighted != null && highlighted == shownEnemy;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
        Color gc = glow.color;
        gc.a = Mathf.MoveTowards(gc.a, lit ? 0.4f + 0.25f * pulse : 0f, Time.unscaledDeltaTime * 4f);
        glow.color = gc;

        RefreshSkillCells();
        RefreshBreak();
        RefreshNotches();
    }

    // ★ 2026-12-18 段階のあるボス（BossMovement.stage3Hp）は、刻みを段階の所（2/3・1/3）に置き、越えた刻みは金に光ってから薄くなる
    void RefreshNotches()
    {
        BossMovement bm = shownEnemy.bossMove;
        bool staged = bm != null && bm.phase2Hp > 0f && (bm.stage3Hp > 0f || bm.stage3SkillHpAt > 0f);
        for (int i = 0; i < notches.Count && i < 2; i++)
        {
            float r = staged ? (i == 0 ? bm.phase2Hp : Mathf.Max(bm.stage3Hp, bm.stage3SkillHpAt)) : (i == 0 ? 0.5f : 0.25f);
            RectTransform nr = notches[i].rectTransform;
            float x = Mathf.Lerp(0.02f, 0.98f, r);
            nr.anchorMin = new Vector2(x, 0.18f); nr.anchorMax = new Vector2(x, 0.82f);
            nr.sizeDelta = new Vector2(staged ? 6f : 4f, 0f);
            bool passed = staged && bm.Stage > i + 1;
            notches[i].color = passed ? new Color(1f, 0.85f, 0.4f, 0.55f) : staged ? new Color(1f, 0.92f, 0.75f, 0.9f) : new Color(0.04f, 0.03f, 0.06f, 0.7f);
        }
    }

    // ★ 2026-12-18 崩しのゲージ
    void RefreshBreak()
    {
        BossBreak b = shownEnemy != null ? shownEnemy.breaker : null;
        brkRoot.gameObject.SetActive(b != null);
        if (b == null) return;
        float t = Time.unscaledTime;
        float pulse = 0.5f + 0.5f * Mathf.Sin(t * 12f);
        Color gold = new Color(1f, 0.8f, 0.3f);
        float target = b.Broken ? b.BrokenLeft01 : b.Gauge;
        brkShown = b.Broken ? target : Mathf.MoveTowards(brkShown, target, Time.unscaledDeltaTime * 2.5f);
        brkFill.fillAmount = brkShown * Ease(fillIn);
        float glowA;
        if (b.Broken)
        {
            brkFill.color = Color.Lerp(gold, Color.white, pulse);
            glowA = 0.55f + 0.3f * pulse;
        }
        else if (b.Locked)
        {
            brkFill.color = new Color(0.5f, 0.45f, 0.4f);
            glowA = 0f;
        }
        else if (b.Opening)
        {
            // ★ 2026-12-20 ため中（今当てると溜まる）は金に強くまたたく（案 E。前は 0.25〜0.5 で気づきにくかった）
            float fast = 0.5f + 0.5f * Mathf.Sin(t * 20f);
            brkFill.color = Color.Lerp(gold, Color.white, 0.55f * fast);
            glowA = 0.5f + 0.4f * fast;
        }
        else
        {
            // 当てた直後は少し白く
            brkFill.color = Color.Lerp(Color.white, gold, Mathf.Clamp01((Time.time - b.LastFillTime) / 0.25f));
            glowA = 0f;
        }
        Color gc = brkGlow.color;
        gc.a = Mathf.MoveTowards(gc.a, glowA, Time.unscaledDeltaTime * 5f);
        brkGlow.color = gc;
        brkBack.color = new Color(0.08f, 0.06f, 0.1f, b.Opening && !b.Broken ? 0.95f : 0.85f);
    }

    // 名前の幅に合わせて、判子を名前の右に置く
    void FitClassPlate()
    {
        float nameW = Mathf.Min(nameText.GetPreferredValues(nameText.text).x, LeftW - 78f - 130f);
        nameText.rectTransform.sizeDelta = new Vector2(nameW + 4f, 56f);
        classPlate.anchoredPosition = new Vector2(78f + nameW + 14f, -18f);
        classPlate.sizeDelta = new Vector2(classText.GetPreferredValues(classText.text).x + 24f, 42f);
    }

    // 板の後ろ（画面の上で重なる所）に、生きている敵がいるか
    readonly Vector3[] corners = new Vector3[4];
    bool AnyEnemyBehind()
    {
        Camera cam = Camera.main;
        if (cam == null || alpha <= 0.01f) return false;
        panel.rectTransform.GetWorldCorners(corners);   // 画面全体の Canvas（Overlay）なので、画面の座標
        Canvas c = panel.canvas;
        Camera uiCam = c != null && c.renderMode != RenderMode.ScreenSpaceOverlay ? c.worldCamera : null;
        Vector2 a = RectTransformUtility.WorldToScreenPoint(uiCam, corners[0]);
        Vector2 b = RectTransformUtility.WorldToScreenPoint(uiCam, corners[2]);
        // 状態の印の段の分も下へ広げる
        Rect r = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y) - 40f, Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow) continue;
            Vector3 p = e.transform.position;
            if (r.Contains(cam.WorldToScreenPoint(p)) || r.Contains(cam.WorldToScreenPoint(p + Vector3.up * 0.7f))) return true;
        }
        return false;
    }

    // ━━━ スキルの札（2026-11-14。2026-12-08 大きな四角に）━━━
    void BuildSkillCells(EnemyController e)
    {
        foreach (SkillCell c in cells) if (c.rect != null) Destroy(c.rect.gameObject);
        cells.Clear();
        if (e == null || skillRow == null) return;
        EnemySkillController sc = e.GetComponent<EnemySkillController>();
        if (sc == null || sc.skillSlots == null) return;
        List<EnemySkillSlot> slots = new List<EnemySkillSlot>();
        foreach (EnemySkillSlot slot in sc.skillSlots)
        {
            if (slot == null || slot.skillData == null || RetiredContent.IsRetired(slot.skillData)) continue;
            if (slot.skill != null && slot.skill.IsPassive) continue;
            slots.Add(slot);
        }
        if (slots.Count == 0) return;
        float areaW = Width - LeftW - 24f, areaH = PanelH - 16f;
        float size = Mathf.Min(CellMax, areaH - CellNameH, (areaW - CellGap * (slots.Count - 1)) / slots.Count);
        float cellW = Mathf.Max(size, Mathf.Min(size + 24f, (areaW - CellGap * (slots.Count - 1)) / slots.Count));
        for (int i = 0; i < slots.Count; i++)
        {
            EnemySkillSlot slot = slots[i];
            SkillCell c = new SkillCell { slot = slot };
            c.rect = UITheme.NewRect("Skill", skillRow);
            c.rect.anchorMin = c.rect.anchorMax = new Vector2(1f, 0.5f);   // 右から並べる
            c.rect.pivot = new Vector2(1f, 0.5f);
            c.rect.sizeDelta = new Vector2(cellW, areaH);
            c.rect.anchoredPosition = new Vector2(-(slots.Count - 1 - i) * (cellW + CellGap), 0f);

            c.card = UITheme.NewRect("Card", c.rect);
            c.card.anchorMin = c.card.anchorMax = new Vector2(0.5f, 1f);
            c.card.pivot = new Vector2(0.5f, 1f);
            c.card.sizeDelta = new Vector2(size, size);
            c.card.anchoredPosition = Vector2.zero;
            c.card.localScale = Vector3.zero;   // 順にぽんと出る

            c.frame = UITheme.NewPanel(c.card, Color.white, "Frame");
            Pix.Apply(c.frame, Pix.Shape.Slot, RingNormal);
            UITheme.Stretch(c.frame.rectTransform);

            if (slot.skillData.iconSprite != null)
            {
                Image img = UITheme.NewPanel(c.card, Color.white, "Icon");
                img.sprite = slot.skillData.iconSprite; img.type = Image.Type.Simple; img.preserveAspect = true;
                UITheme.Stretch(img.rectTransform, 9f, 9f, 9f, 9f);
            }
            else
            {
                TextMeshProUGUI ch = UITheme.NewText(c.card, slot.skillData.skillName.Substring(0, 1), size * 0.5f, Color.white, TextAlignmentOptions.Center, "Char");
                GameFonts.UseHeavy(ch);
                UITheme.Stretch(ch.rectTransform);
            }

            c.shade = UITheme.NewPanel(c.card, new Color(0f, 0f, 0f, 0.62f), "Cooldown");
            c.shade.sprite = White; c.shade.type = Image.Type.Filled;
            c.shade.fillMethod = Image.FillMethod.Radial360; c.shade.fillOrigin = (int)Image.Origin360.Top;
            c.shade.fillClockwise = false; c.shade.fillAmount = 0f;
            UITheme.Stretch(c.shade.rectTransform, 7f, 7f, 7f, 7f);

            c.time = UITheme.NewText(c.card, "", size * 0.4f, Color.white, TextAlignmentOptions.Center, "Time");
            GameFonts.UseHeavy(c.time);
            FocusPanel.Outline(c.time, 0.3f, Color.black);
            c.time.textWrappingMode = TextWrappingModes.NoWrap;
            UITheme.Stretch(c.time.rectTransform);

            c.name = UITheme.NewText(c.rect, slot.skillData.skillName, 22f, new Color(0.97f, 0.95f, 0.88f, 1f), TextAlignmentOptions.Center, "Name");
            FocusPanel.Outline(c.name, 0.25f, Color.black);
            c.name.textWrappingMode = TextWrappingModes.NoWrap;
            c.name.enableAutoSizing = true; c.name.fontSizeMin = 13f; c.name.fontSizeMax = 22f;
            c.name.rectTransform.anchorMin = new Vector2(0f, 0f); c.name.rectTransform.anchorMax = new Vector2(1f, 0f);
            c.name.rectTransform.pivot = new Vector2(0.5f, 0f);
            c.name.rectTransform.sizeDelta = new Vector2(8f, CellNameH);
            c.name.rectTransform.anchoredPosition = new Vector2(0f, -2f);

            foreach (Graphic g in c.rect.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            cells.Add(c);
        }
    }

    void RefreshSkillCells()
    {
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f);
        for (int i = 0; i < cells.Count; i++)
        {
            SkillCell c = cells[i];
            EnemySkillSlot slot = c.slot;
            SkillBase skill = slot.skill;
            float scale = 1f;
            Color ring;
            if (skill != null && skill.IsWindingUp)
            {
                // ため（予告）の間：赤く光り、扇が赤く進む。ここですくませれば取りやめ
                float total = Mathf.Max(0.01f, skill.WindupTotal);
                c.shade.color = new Color(1f, 0.3f, 0.2f, 0.55f);
                c.shade.fillClockwise = true;
                c.shade.fillAmount = 1f - Mathf.Clamp01(skill.WindupLeft / total);
                ring = Color.Lerp(RingWindup, Color.white, 0.4f * pulse);
                c.time.text = "ため";
                c.time.color = Color.Lerp(RingWindup, Color.white, 0.6f);
                scale = 1.1f + 0.05f * pulse;
            }
            else if (slot.triggerType == SkillTriggerType.HPThreshold)
            {
                c.shade.color = new Color(0f, 0f, 0f, 0.62f);
                c.shade.fillClockwise = false;
                c.shade.fillAmount = slot.hpThresholdTriggered ? 1f : 0f;
                ring = slot.hpThresholdTriggered ? new Color(0.4f, 0.4f, 0.45f, 1f) : RingNormal;
                c.time.text = slot.hpThresholdTriggered ? "" : $"HP{slot.hpThreshold * 100f:0}%";
                c.time.color = Color.white;
            }
            else
            {
                float ct = Mathf.Max(slot.GetCooldown(), 0.01f);
                float left = slot.readyToCast ? 0f : Mathf.Max(0f, ct - slot.cooldownTimer);
                bool ready = slot.readyToCast, soon = !ready && left <= 1.5f;
                c.shade.color = new Color(0f, 0f, 0f, 0.62f);
                c.shade.fillClockwise = false;
                c.shade.fillAmount = left / ct;
                ring = ready ? RingReady : soon ? RingSoon : RingNormal;
                if (ready || soon) ring = Color.Lerp(ring, Color.white, 0.3f * pulse);
                c.time.text = ready ? "構え" : left > 0.05f ? $"{left:0}" : "";
                c.time.color = ready ? RingReady : soon ? RingSoon : Color.white;
                if (ready) scale = 1f + 0.05f * pulse;
            }
            c.frame.color = ring;
            // 出る時：HP が満ち始めてから、左から順にぽんと出る
            float pop = EaseOutBack(Mathf.Clamp01((fillIn - 0.15f - i * 0.12f) / 0.35f));
            c.card.localScale = Vector3.one * scale * pop;
            c.name.alpha = Mathf.Clamp01(pop);
        }
    }

    void OnDestroy()
    {
        if (instance == this) { instance = null; candidates.Clear(); focused = null; highlighted = null; }
    }
}
