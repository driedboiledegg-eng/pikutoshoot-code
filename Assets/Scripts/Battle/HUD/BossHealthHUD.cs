using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// ★ ボス・中ボスのHP（2026-10-22、2026-10-23 1つだけに）
//   画面の上に、脅威B以上の敵のHPを1体ぶんだけ出す。どの敵を出すかは次の順で決める：
//   ① プレイヤーが詳細を見た敵（EnemyTapDetail → Focus）。倒れるまで、または別の敵の詳細を見るまで
//   ② それ以外は、脅威が上の敵（S＞A＞B）。同じ脅威なら、最後にダメージを受けた敵（まだなら先に出てきた敵）
// ★ 2026-12-26 作り直し（docs/UI_USABILITY_STUDY.md §7）：左上の薄い板 1 枚。敵の物なので赤みの鉄の枠
//   ・上の段＝名前と残りの HP の数字、下の段＝HP のバー（段階の刻みつき）、右＝次に来る技の絵（残りの秒数。ための間は赤く進む）
//   ・技がいくつもある敵は、いちばん早く来る物だけを出す（全部は、敵を押した時の詳細で見る）
//   ・板のすぐ下：崩しのゲージ（ある敵だけ）と、状態の印
//   ・出る時：登場の演出（StageCinematics.BossBusy）が終わってから、上からすべり降りる → HP が 0 から満ちる
//   ・敵が板の後ろに来たら、板を薄くする（ボスが隠れないように）
public class BossHealthHUD : MonoBehaviour
{
    static readonly List<EnemyController> candidates = new List<EnemyController>();
    static EnemyController focused;
    static BossHealthHUD instance;

    // 板の大きさ（Canvas の基準 1080 幅。BattleSkin.FoePlate と同じ形）
    const float D = BattleSkin.Dot, Width = BattleSkin.FoeW * D, PanelH = BattleSkin.FoeH * D, SideX = 16f;
    const float BreakH = 12f, StatusH = 46f;
    // ★ 2026-10-31 勝利条件の札が、ボスの板の下へよけるため
    public static bool Visible => instance != null && instance.alpha > 0.5f;
    public static float ShownHeight => PanelH + 8f + (instance == null ? 0f :
        (instance.brkRoot.gameObject.activeSelf ? BreakH + 6f : 0f) + (instance.statusRow.Count > 0 ? StatusH + 6f : 0f));

    EnemyController shownEnemy;
    RectTransform root, body;
    Image fill, lag, glow, panel;
    TextMeshProUGUI nameText; BattleNumber hpText;
    StatusIconRow statusRow;
    RectTransform brkRoot; Image brkBack, brkFill, brkGlow;   // ★ 2026-12-18 崩しのゲージ（板の下の細い金のバー）
    float brkShown;
    readonly List<Image> notches = new List<Image>();   // HP のバーの刻み（段階のあるボスは 2/3・1/3）
    static EnemyController highlighted;
    CanvasGroup group;
    float shown = 1f, alpha, enter, fillIn, behind;
    float homeY;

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

    // この敵の HP が板に出ているか（頭の上の小さなバーと二重にしない）
    public static bool IsShowing(EnemyController e) => instance != null && e != null && instance.shownEnemy == e;

    static void Ensure()
    {
        if (instance != null) return;
        PauseManager pause = FindObjectOfType<PauseManager>();
        Canvas canvas = pause != null && pause.pauseButton != null ? pause.pauseButton.GetComponentInParent<Canvas>() : FindObjectOfType<Canvas>();
        if (canvas == null) return;

        RectTransform root = UITheme.NewRect("BossHP", canvas.rootCanvas.transform);
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(0f, 1f);
        root.sizeDelta = new Vector2(Width, PanelH);
        float scale = canvas.rootCanvas.scaleFactor > 0f ? canvas.rootCanvas.scaleFactor : 1f;
        float safeTop = (Screen.height - Screen.safeArea.yMax) / scale;
        float homeY = -safeTop - BattleHUDLayout.Row2Top;
        root.anchoredPosition = new Vector2(SideX, homeY);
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

        panel = BattleSkin.Picture(body, BattleSkin.FoePlate, "Panel");
        UITheme.Stretch(panel.rectTransform);

        nameText = NewText(34f, TextAlignmentOptions.Left);
        nameText.enableAutoSizing = true; nameText.fontSizeMin = 22f; nameText.fontSizeMax = 30f;
        Place(nameText.rectTransform, new Vector2(24f, -16f), new Vector2(320f, 34f));
        hpText = BattleNumber.Create(panel.rectTransform, true, 1f);
        Place(hpText.Rect, new Vector2(350f, -18f), new Vector2(178f, 32f));

        RectInt well = BattleSkin.FoeWell;
        lag = BattleSkin.Fill(panel.rectTransform, well, BattleSkin.White, "Lag");
        lag.color = new Color(0.96f, 0.89f, 0.71f);
        fill = BattleSkin.Fill(panel.rectTransform, well, BattleSkin.Bar(BattleSkin.Red, well), "Fill");
        for (int i = 0; i < 2; i++) notches.Add(BattleSkin.Picture(panel.rectTransform, BattleSkin.White, "Notch"));

        // 次に来る技（右の黒い窓）
        skillIcon = BattleSkin.Picture(panel.rectTransform, null, "Skill");
        skillIcon.preserveAspect = true;
        Place(skillIcon.rectTransform, new Vector2(540f, -24f), new Vector2(56f, 44f));
        skillShade = BattleSkin.Picture(panel.rectTransform, BattleSkin.White, "Cooldown");
        skillShade.type = Image.Type.Filled;
        skillShade.fillMethod = Image.FillMethod.Radial360; skillShade.fillOrigin = (int)Image.Origin360.Top;
        Place(skillShade.rectTransform, new Vector2(540f, -24f), new Vector2(56f, 44f));
        skillTime = NewText(44f, TextAlignmentOptions.Center);
        Place(skillTime.rectTransform, new Vector2(530f, -16f), new Vector2(80f, 60f));

        // ★ 2026-12-18 崩しのゲージ：板のすぐ下に細く。ボスがためている間は光って脈打つ＝当てる時
        brkRoot = UITheme.NewRect("Break", body);
        Place(brkRoot, new Vector2(12f, -PanelH - 6f), new Vector2(516f, BreakH));
        brkGlow = BattleSkin.Picture(brkRoot, GeneratedSprites.RadialGlow, "Glow");
        brkGlow.color = new Color(1f, 0.85f, 0.35f, 0f);
        UITheme.Stretch(brkGlow.rectTransform, -16f, -12f, -16f, -12f);
        brkBack = BattleSkin.Picture(brkRoot, BattleSkin.White, "Back");
        UITheme.Stretch(brkBack.rectTransform);
        brkFill = BattleSkin.Picture(brkRoot, BattleSkin.White, "Fill");
        brkFill.type = Image.Type.Filled;
        brkFill.fillMethod = Image.FillMethod.Horizontal; brkFill.fillOrigin = 0; brkFill.fillAmount = 0f;
        UITheme.Stretch(brkFill.rectTransform, 4f, 4f, 4f, 4f);
        brkRoot.gameObject.SetActive(false);

        // 状態の印（いちばん下、左から）
        BossHealthHUD self = this;
        statusRow = StatusIconRow.Create(root, StatusH, 6f, true,
            () => self != null && self.shownEnemy != null ? self.shownEnemy.gameObject : null);
        Place(statusRow.Rect, new Vector2(12f, -PanelH - 6f), new Vector2(600f, StatusH));

        foreach (Graphic g in root.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
    }

    TextMeshProUGUI NewText(float size, TextAlignmentOptions align)
    {
        TextMeshProUGUI t = UITheme.NewTextExact(panel.rectTransform, "", size, BattleSkin.Text, align, "Text");
        t.textWrappingMode = TextWrappingModes.NoWrap;
        TextOutline.Set(t, 0.26f, BattleSkin.Ink);
        return t;
    }

    // 左上を基準に置く（pos は左上の角、y は下へ負）
    static void Place(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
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
                shown = target.HPRatio;
                if (wasEmpty) { enter = 0f; fillIn = 0f; }   // 初めて出る時：すべり降りて HP が満ちる
                else fillIn = 1f;
            }
            CollectSkills(target);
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
        hpText.Set(Mathf.CeilToInt(Mathf.Max(0f, shownEnemy.GetCurrentHP() * Ease(fillIn))).ToString());

        // 詳細を見ている敵なら、板を光らせる
        bool lit = highlighted != null && highlighted == shownEnemy;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
        Color gc = glow.color;
        gc.a = Mathf.MoveTowards(gc.a, lit ? 0.4f + 0.25f * pulse : 0f, Time.unscaledDeltaTime * 4f);
        glow.color = gc;

        RefreshSkill();
        RefreshBreak();
        statusRow.Rect.anchoredPosition = new Vector2(12f, -PanelH - 6f - (brkRoot.gameObject.activeSelf ? BreakH + 6f : 0f));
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
            RectInt w = BattleSkin.FoeWell;
            Place(notches[i].rectTransform, new Vector2((w.x + 1 + Mathf.Round((w.width - 2) * r)) * D, -(w.y + 1) * D), new Vector2(D, (w.height - 2) * D));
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
        float swell = Mathf.Clamp01(1f - (Time.time - b.LastChargeTime) / 0.45f); brkRoot.localScale = new Vector3(1f, 1f + 1.6f * swell, 1f);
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
            if (Time.time - b.LastChargeTime < 0.5f) { brkFill.color = Color.white; glowA = 1f; }   // ★ 2026-12-27 構えにチャージを当てた：ゲージが白く伸びる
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

    // ━━━ 次に来る技 ━━━
    readonly List<EnemySkillSlot> skills = new List<EnemySkillSlot>();
    Image skillIcon, skillShade;
    TextMeshProUGUI skillTime;

    void CollectSkills(EnemyController e)
    {
        skills.Clear();
        EnemySkillController sc = e != null ? e.GetComponent<EnemySkillController>() : null;
        if (sc != null && sc.skillSlots != null)
            foreach (EnemySkillSlot slot in sc.skillSlots)
                if (slot != null && slot.skillData != null && !RetiredContent.IsRetired(slot.skillData) && !(slot.skill != null && slot.skill.IsPassive)) skills.Add(slot);
    }

    static bool Winding(EnemySkillSlot s) => s.skill != null && s.skill.IsWindingUp;
    static float Left(EnemySkillSlot s) => s.readyToCast ? 0f : Mathf.Max(0f, Mathf.Max(s.GetCooldown(), 0.01f) - s.cooldownTimer);

    void RefreshSkill()
    {
        EnemySkillSlot next = null; float best = float.MaxValue;
        foreach (EnemySkillSlot s in skills)
        {
            // HP で使う技は、まだ使っていなければ「HP50%」の形で後ろに回す
            float left = Winding(s) ? -1f : s.triggerType == SkillTriggerType.HPThreshold ? (s.hpThresholdTriggered ? 9999f : 900f) : Left(s);
            if (left < best) { best = left; next = s; }
        }
        bool on = next != null;
        skillIcon.enabled = on && next.skillData.iconSprite != null;
        skillShade.enabled = on;
        skillTime.enabled = on;
        if (!on) return;
        skillIcon.sprite = next.skillData.iconSprite;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 12f);
        string text; Color color = Color.white; float size = 44f;
        if (Winding(next))
        {
            // ための間：赤く進む。ここですくませれば取りやめ
            skillShade.color = new Color(1f, 0.25f, 0.15f, 0.45f + 0.2f * pulse);
            skillShade.fillClockwise = true;
            skillShade.fillAmount = 1f - Mathf.Clamp01(next.skill.WindupLeft / Mathf.Max(0.01f, next.skill.WindupTotal));
            text = "";
        }
        else if (next.triggerType == SkillTriggerType.HPThreshold)
        {
            skillShade.color = new Color(0.03f, 0.05f, 0.06f, 0.6f);
            skillShade.fillAmount = 1f;
            text = next.hpThresholdTriggered ? "" : $"{next.hpThreshold * 100f:0}%"; size = 30f;
        }
        else
        {
            skillShade.color = new Color(0.03f, 0.05f, 0.06f, 0.6f);
            skillShade.fillClockwise = false;
            skillShade.fillAmount = best / Mathf.Max(next.GetCooldown(), 0.01f);
            text = best > 0.05f ? Mathf.CeilToInt(best).ToString() : "";
            if (best <= 1.5f) color = new Color(1f, 0.82f, 0.4f);
        }
        if (skillTime.text != text) skillTime.text = text;
        skillTime.fontSize = size;
        skillTime.color = color;
        skillTime.alpha = Mathf.Clamp01(fillIn * 2f);
    }

    void OnDestroy()
    {
        if (instance == this) { instance = null; candidates.Clear(); focused = null; highlighted = null; }
    }
}
