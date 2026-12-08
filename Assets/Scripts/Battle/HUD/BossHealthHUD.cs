using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// ★ ボス・中ボスのHP（2026-10-22、2026-10-23 1つだけに）
//   画面の上に、脅威B以上の敵のHPを1体ぶんだけ出す。どの敵を出すかは次の順で決める：
//   ① プレイヤーが詳細を見た敵（EnemyTapDetail → Focus）。倒れるまで、または別の敵の詳細を見るまで
//   ② それ以外は、脅威が上の敵（S＞A＞B）。同じ脅威なら、最後にダメージを受けた敵（まだなら先に出てきた敵）
//   ★ 2026-11-14 バーの上に、その敵のスキルの印を並べる（詳細を開かなくてもクールタイムが分かるように。すくませて取りやめさせる戦い方のため）
//     丸い印：絵（無ければ名前の 1 文字）＋黒い扇が残りのクールタイム。残り 1.5 秒で黄、使う構えに入ると橙に脈打ち、
//     ため（予告）の間は赤く光って扇が赤く進む＝ここですくませれば取りやめ。下に小さくスキルの名前。HP で使うスキルは「HP50%」
public class BossHealthHUD : MonoBehaviour
{
    // 枠の絵（260x58）の中で、HPの棒を描く所・名前の札（ドット、上から）
    const float W = 260f, H = 58f;
    static readonly Rect Inner = Rect.MinMaxRect(30f, 26f, 240f, 38f);
    static readonly Rect Plate = Rect.MinMaxRect(30f, 4f, 240f, 21f);
    static readonly Color FrameColor = new Color(0.62f, 0.3f, 0.3f);   // ★ 2026-11-27 枠はコードの絵（赤みの溝）

    static readonly List<EnemyController> candidates = new List<EnemyController>();
    static EnemyController focused;
    static BossHealthHUD instance;
    const float Width = 680f;
    // ★ 2026-10-31 勝利条件の札が、ボスのバーの下へよけるため
    public static bool Visible => instance != null && instance.alpha > 0.5f;
    const float SkillRowH = 76f;   // ★ 2026-11-14 バーの上のスキルの印の段（印 48＋名前）
    public static float ShownHeight => Width * H / W + SkillRowH;

    EnemyController shownEnemy;
    Image fill, lag;
    TextMeshProUGUI nameText;
    // ★ 2026-10-27：詳細を見ている間、枠を光らせてHPの数字を重ねる（HPバーを2つに増やさない）
    static EnemyController highlighted;
    Image glow;
    TextMeshProUGUI hpText;
    CanvasGroup group;
    float shown = 1f, alpha, swap;

    // ★ 2026-11-14 バーの上のスキルの印
    class SkillCell { public EnemySkillSlot slot; public RectTransform rect; public Image ring, shade; public TextMeshProUGUI time, name; }
    RectTransform skillRow;
    readonly List<SkillCell> cells = new List<SkillCell>();
    static readonly Color RingNormal = new Color(0.55f, 0.6f, 0.75f, 0.9f), RingSoon = new Color(1f, 0.85f, 0.3f, 1f),
                          RingReady = new Color(1f, 0.55f, 0.15f, 1f), RingWindup = new Color(1f, 0.25f, 0.2f, 1f);

    static int Rank(EnemyController e)
    {
        if (e == null || e.profile == null) return -1;
        switch (e.profile.enemyClass)
        {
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

    // プレイヤーが詳細を見た敵（脅威B以上なら、上の枠に出す）
    public static void Focus(EnemyController e)
    {
        if (Rank(e) < 1) return;
        focused = e;
        Register(e);
    }

    // 詳細を見ている敵の枠を光らせ、数字を出す。null で戻す。
    //   戻り値：その敵が上の枠に出ている（＝詳細の板にHPバーはいらない）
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
        float width = Width;
        root.sizeDelta = new Vector2(width, width * H / W);
        // ★ 2026-10-31 戦闘画面の作り直し：いちばん上はプレイヤーのHP・MP。ボスのバーはその下の2段目
        float scale = canvas.rootCanvas.scaleFactor > 0f ? canvas.rootCanvas.scaleFactor : 1f;
        float safeTop = (Screen.height - Screen.safeArea.yMax) / scale;
        root.anchoredPosition = new Vector2(-40f, -safeTop - BattleHUDLayout.Row2Top - SkillRowH);   // ★ 2026-11-14 上にスキルの印の段
        instance = root.gameObject.AddComponent<BossHealthHUD>();
        instance.group = root.gameObject.AddComponent<CanvasGroup>();
        instance.group.blocksRaycasts = false;
        instance.group.alpha = 0f;

        instance.glow = UITheme.NewPanel(root, new Color(1f, 0.85f, 0.45f, 0f), "Glow");
        instance.glow.sprite = GeneratedSprites.RadialGlow;
        instance.glow.type = Image.Type.Simple;
        UITheme.Stretch(instance.glow.rectTransform, -40f, -30f, -40f, -10f);
        Image back = UITheme.NewPanel(root, Color.white, "Frame");
        Pix.Apply(back, Pix.Shape.Well, FrameColor);
        back.raycastTarget = false;
        Place(back.rectTransform, Inner, -10f);
        Image skull = UIArt.Icon(root, PixIcons.Get("skull"), "Skull");
        skull.color = UITheme.Danger;
        skull.raycastTarget = false;
        skull.rectTransform.anchorMin = skull.rectTransform.anchorMax = new Vector2(Inner.xMin / W, 1f - (Inner.yMin + Inner.yMax) * 0.5f / H);
        skull.rectTransform.pivot = new Vector2(1f, 0.5f);
        skull.rectTransform.sizeDelta = new Vector2(44f, 44f);
        skull.rectTransform.anchoredPosition = new Vector2(-14f, 0f);
        instance.lag = Bar(root, new Color(1f, 0.9f, 0.7f, 0.9f), "Lag");
        instance.fill = Bar(root, new Color(0.78f, 0.12f, 0.1f), "Fill");
        instance.nameText = UITheme.NewText(root, "", 30f, UITheme.Text, TextAlignmentOptions.Center, "Name");
        instance.nameText.enableAutoSizing = true;
        instance.nameText.fontSizeMin = 14f; instance.nameText.fontSizeMax = UITheme.Readable(30f);
        Place(instance.nameText.rectTransform, Plate, 2f);
        instance.hpText = UITheme.NewText(root, "", 30f, Color.white, TextAlignmentOptions.Center, "HP");
        GameFonts.UseHeavy(instance.hpText);
        FocusPanel.Outline(instance.hpText, 0.3f, new Color(0.25f, 0f, 0f));
        instance.hpText.textWrappingMode = TextWrappingModes.NoWrap;
        Place(instance.hpText.rectTransform, Rect.MinMaxRect(Inner.xMin, Inner.yMin - 6f, Inner.xMax, Inner.yMax + 6f), 0f);
        instance.hpText.gameObject.SetActive(false);

        // ★ 2026-11-14 スキルの印の段（枠の上。中身は出す敵が決まった時に作る）
        instance.skillRow = UITheme.NewRect("Skills", root);
        instance.skillRow.anchorMin = instance.skillRow.anchorMax = new Vector2(0.5f, 1f);
        instance.skillRow.pivot = new Vector2(0.5f, 0f);
        instance.skillRow.sizeDelta = new Vector2(width, SkillRowH);
        instance.skillRow.anchoredPosition = new Vector2(0f, 0f);

        // ★ 2026-10-26：バフ・デバフの印（枠は画面のいちばん上なので、枠のすぐ下に左から並べる）
        BossHealthHUD self = instance;
        StatusIconRow row = StatusIconRow.Create(root, 46f, 6f, true,
            () => self != null && self.shownEnemy != null ? self.shownEnemy.gameObject : null);
        RectTransform rr = row.Rect;
        rr.anchorMin = rr.anchorMax = new Vector2(Inner.xMin / W, 0f);
        rr.pivot = new Vector2(0f, 1f);
        rr.sizeDelta = new Vector2(600f, 46f);
        rr.anchoredPosition = new Vector2(0f, -4f);
    }

    static Sprite white;
    static Sprite White => white != null ? white : (white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f)));

    static Image Bar(RectTransform root, Color color, string n)
    {
        Image img = UITheme.NewPanel(root, color, n);
        img.sprite = White; img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Horizontal;
        img.fillOrigin = 0;
        Place(img.rectTransform, Inner, 0f);
        return img;
    }

    static void Place(RectTransform rt, Rect px, float inset)
    {
        rt.anchorMin = new Vector2(px.xMin / W, 1f - px.yMax / H);
        rt.anchorMax = new Vector2(px.xMax / W, 1f - px.yMin / H);
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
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

    void Update()
    {
        EnemyController target = Pick();
        if (target != shownEnemy)
        {
            // 出す敵が変わった：名前を差し替え、棒をすぐ合わせる
            shownEnemy = target;
            if (target != null)
            {
                nameText.text = $"脅威{target.profile.enemyClass} {target.profile.jobName}";
                shown = target.HPRatio;
                swap = 1f;
            }
            BuildSkillCells(target);
        }

        float goal = shownEnemy != null ? 1f : 0f;
        alpha = Mathf.MoveTowards(alpha, goal, Time.unscaledDeltaTime * (goal > 0f ? 3f : 1.2f));
        group.alpha = alpha;
        if (shownEnemy == null) return;

        float ratio = Mathf.Clamp01(shownEnemy.HPRatio);
        fill.fillAmount = ratio;
        shown = Mathf.MoveTowards(shown, ratio, Time.deltaTime * 0.6f);
        lag.fillAmount = Mathf.Max(shown, ratio);

        // 詳細を見ている敵なら、枠を光らせて数字を重ねる
        bool lit = highlighted != null && highlighted == shownEnemy;
        hpText.gameObject.SetActive(lit);
        if (lit) hpText.text = $"HP {Mathf.Max(0f, shownEnemy.GetCurrentHP()):0} / {shownEnemy.maxHP:0}";
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
        Color gc = glow.color;
        gc.a = Mathf.MoveTowards(gc.a, lit ? 0.45f + 0.25f * pulse : 0f, Time.unscaledDeltaTime * 4f);
        glow.color = gc;

        // 切り替わった時、名前の札が一瞬ぽんと大きくなる
        swap = Mathf.Max(0f, swap - Time.unscaledDeltaTime * 4f);
        nameText.rectTransform.localScale = Vector3.one * (1f + 0.25f * swap);

        RefreshSkillCells();
    }

    // ━━━ バーの上のスキルの印（2026-11-14）━━━
    const float CellSize = 48f, CellGap = 14f;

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
        float step = CellSize + CellGap + 40f;   // 名前の幅の分だけ間を空ける
        float x0 = -(slots.Count - 1) * step * 0.5f;
        for (int i = 0; i < slots.Count; i++)
        {
            EnemySkillSlot slot = slots[i];
            SkillCell c = new SkillCell { slot = slot };
            c.rect = UITheme.NewRect("Skill", skillRow);
            c.rect.anchorMin = c.rect.anchorMax = new Vector2(0.5f, 1f);
            c.rect.pivot = new Vector2(0.5f, 1f);
            c.rect.sizeDelta = new Vector2(CellSize + 60f, SkillRowH);
            c.rect.anchoredPosition = new Vector2(x0 + i * step, -2f);

            c.ring = UITheme.NewPanel(c.rect, RingNormal, "Ring");
            c.ring.sprite = GeneratedSprites.Circle; c.ring.type = Image.Type.Simple;
            c.ring.rectTransform.anchorMin = c.ring.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            c.ring.rectTransform.pivot = new Vector2(0.5f, 1f);
            c.ring.rectTransform.sizeDelta = new Vector2(CellSize, CellSize);
            c.ring.rectTransform.anchoredPosition = Vector2.zero;

            Image back = UITheme.NewPanel(c.ring.rectTransform, new Color(0.08f, 0.06f, 0.1f, 1f), "Back");
            back.sprite = GeneratedSprites.Circle; back.type = Image.Type.Simple;
            UITheme.Stretch(back.rectTransform, 3f, 3f, 3f, 3f);

            if (slot.skillData.iconSprite != null)
            {
                Image img = UITheme.NewPanel(back.rectTransform, Color.white, "Icon");
                img.sprite = slot.skillData.iconSprite; img.type = Image.Type.Simple; img.preserveAspect = true;
                UITheme.Stretch(img.rectTransform, 5f, 5f, 5f, 5f);
            }
            else
            {
                TextMeshProUGUI ch = UITheme.NewText(back.rectTransform, slot.skillData.skillName.Substring(0, 1), 24f, Color.white, TextAlignmentOptions.Center, "Char");
                GameFonts.UseHeavy(ch);
                UITheme.Stretch(ch.rectTransform);
            }

            c.shade = UITheme.NewPanel(back.rectTransform, new Color(0f, 0f, 0f, 0.6f), "Cooldown");
            c.shade.sprite = GeneratedSprites.Circle; c.shade.type = Image.Type.Filled;
            c.shade.fillMethod = Image.FillMethod.Radial360; c.shade.fillOrigin = (int)Image.Origin360.Top;
            c.shade.fillClockwise = false; c.shade.fillAmount = 0f;
            UITheme.Stretch(c.shade.rectTransform);

            c.time = UITheme.NewText(c.ring.rectTransform, "", 20f, Color.white, TextAlignmentOptions.Center, "Time");
            GameFonts.UseHeavy(c.time);
            FocusPanel.Outline(c.time, 0.3f, Color.black);
            c.time.textWrappingMode = TextWrappingModes.NoWrap;
            UITheme.Stretch(c.time.rectTransform);

            c.name = UITheme.NewText(c.rect, slot.skillData.skillName, 16f, new Color(0.95f, 0.93f, 0.85f, 1f), TextAlignmentOptions.Top, "Name");
            FocusPanel.Outline(c.name, 0.25f, Color.black);
            c.name.textWrappingMode = TextWrappingModes.NoWrap;
            c.name.enableAutoSizing = true; c.name.fontSizeMin = 10f; c.name.fontSizeMax = 16f;
            c.name.rectTransform.anchorMin = new Vector2(0f, 0f); c.name.rectTransform.anchorMax = new Vector2(1f, 1f);
            c.name.rectTransform.offsetMin = new Vector2(0f, 0f); c.name.rectTransform.offsetMax = new Vector2(0f, -(CellSize + 2f));

            foreach (Graphic g in c.rect.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            cells.Add(c);
        }
    }

    void RefreshSkillCells()
    {
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f);
        foreach (SkillCell c in cells)
        {
            EnemySkillSlot slot = c.slot;
            SkillBase skill = slot.skill;
            float scale = 1f;
            if (skill != null && skill.IsWindingUp)
            {
                // ため（予告）の間：赤く光り、扇が赤く進む。ここですくませれば取りやめ
                float total = Mathf.Max(0.01f, skill.WindupTotal);
                c.shade.color = new Color(1f, 0.3f, 0.2f, 0.55f);
                c.shade.fillClockwise = true;
                c.shade.fillAmount = 1f - Mathf.Clamp01(skill.WindupLeft / total);
                c.ring.color = Color.Lerp(RingWindup, Color.white, 0.4f * pulse);
                c.time.text = "ため";
                c.time.color = Color.Lerp(RingWindup, Color.white, 0.6f);
                scale = 1.12f + 0.06f * pulse;
            }
            else if (slot.triggerType == SkillTriggerType.HPThreshold)
            {
                c.shade.color = new Color(0f, 0f, 0f, 0.6f);
                c.shade.fillClockwise = false;
                c.shade.fillAmount = slot.hpThresholdTriggered ? 1f : 0f;
                c.ring.color = slot.hpThresholdTriggered ? new Color(0.4f, 0.4f, 0.45f, 0.8f) : RingNormal;
                c.time.text = slot.hpThresholdTriggered ? "" : $"HP{slot.hpThreshold * 100f:0}%";
                c.time.color = Color.white;
            }
            else
            {
                float ct = Mathf.Max(slot.GetCooldown(), 0.01f);
                float left = slot.readyToCast ? 0f : Mathf.Max(0f, ct - slot.cooldownTimer);
                bool ready = slot.readyToCast, soon = !ready && left <= 1.5f;
                c.shade.color = new Color(0f, 0f, 0f, 0.6f);
                c.shade.fillClockwise = false;
                c.shade.fillAmount = left / ct;
                Color ring = ready ? RingReady : soon ? RingSoon : RingNormal;
                if (ready || soon) ring = Color.Lerp(ring, Color.white, 0.3f * pulse);
                c.ring.color = ring;
                c.time.text = ready ? "構え" : left > 0.05f ? $"{left:0}" : "";
                c.time.color = ready ? RingReady : soon ? RingSoon : Color.white;
                if (ready) scale = 1f + 0.06f * pulse;
            }
            c.ring.rectTransform.localScale = Vector3.one * scale;
        }
    }

    void OnDestroy()
    {
        if (instance == this) { instance = null; candidates.Clear(); focused = null; highlighted = null; }
    }
}
