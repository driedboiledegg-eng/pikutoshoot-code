using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 敵のタップ詳細（docs/STORY_IMPL.md §5-2）
//
// 敵を短くタップすると、スキル選択と同じスローモーションになり、詳細が出る。
// ★ 2026-10-27：スキルと同じ形にそろえる。左下（スキルカードの並びの上）の板（FocusPanel）に
//   「脅威・大きな名前・HP・状態の印・能力とクールタイム」、右に敵の姿（立ち絵があれば奥に。SelectionFocus）。
//   ボス（脅威B以上）は上のHPの枠を光らせて数字を出し、板にはHPバー・状態の印を出さない（二重にしない）
//   ・押してすぐ離した時だけ（長押しは軌道拡大なので区別する）。UIの上は除く
//   ・同じ敵をもう一度タップ、または敵以外の場所をタップで閉じる。敵が倒れたら自動で閉じる
//   ・スキルカードを選んだら閉じる（同じ場所に出るので、同時に1つだけ）。ポーズ・リザルト中も閉じる
// 表示：呼び名（クラス付き）、残りHP、バフ・デバフ、持っている武器・能力とクールタイム（スキルは残りが減っていく）。
//       見た目（S・Aは黒塗りの立ち絵。予兆の章ではときどき一瞬透ける）は SelectionFocus。
// StoryUI と一緒に自動で作られる。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class EnemyTapDetail : MonoBehaviour
{
    static EnemyTapDetail instance;

    const float TapMaxDuration = 0.25f;   // これより長く押したら長押し（タップではない）
    const float TapMaxMove = 30f;         // 指がこれ以上動いたらタップではない（ピクセル）
    const float PickRadius = 1.1f;   // 2026-11-02 0.6→1.1（地上物に隠れた敵も押しやすく）        // タップした位置からこの距離までの敵を選ぶ（ユニット）
    const float TapPadding = 0.3f;        // 敵の体の絵より、この分だけ広くタップを受け付ける（ユニット）
    const float SlowScale = 0.25f;        // スキル選択と同じ速さ

    EnemyController target;

    // 入力
    bool pressing;
    bool pressOnUI;
    float pressTime;
    Vector2 pressPos;

    // 画面（左下の板。敵の姿は右側に SelectionFocus が出す）
    FocusPanel panel;
    Image classPill;
    TextMeshProUGUI classText;
    TextMeshProUGUI nameText;
    TextMeshProUGUI linesText;   // ★ 2026-11-13 その敵の言葉（EnemyProfile.tapLines。文字化けつき）
    RectTransform hpRow;
    TextMeshProUGUI hpText;
    Image hpFill;
    StatusIconRow statusRow;
    RectTransform abilityList;
    TextMeshProUGUI noAbility;
    SpriteRenderer marker;
    bool onBossBar;   // 上のボスのHPの枠に出ている

    class Ability
    {
        public GameObject root;
        public EnemySkillSlot slot;   // スキル（武器は null）
        public Image ring, shade;
        public TextMeshProUGUI time;
    }
    readonly List<Ability> abilities = new List<Ability>();
    static readonly Color RingNormal = new Color(0.78f, 0.66f, 0.43f);
    static readonly Color RingSoon = new Color(1f, 0.82f, 0.3f);
    static readonly Color RingReady = new Color(1f, 0.35f, 0.3f);

    public static bool IsOpen => instance != null && instance.target != null;

    // スキル選択などから呼ぶ：開いていたら閉じる
    public static void CloseIfOpen()
    {
        if (instance != null) instance.Close();
    }

    void Awake()
    {
        instance = this;
        Build();
        panel.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            SlowMotion.Release(this);
            instance = null;
        }
        if (marker != null) Destroy(marker.gameObject);
    }

    // ━━━ 入力：短いタップだけを拾う ━━━
    void Update()
    {
        if (IsBlocked())
        {
            if (target != null) Close();
            pressing = false;
            return;
        }

        ReadTap();

        // ★ 2026-10-28：見ている敵が倒れて消えた（Destroy された）時も、閉じてスローを戻す
        //   （消えた敵は target != null が偽になり、下で閉じられずにスローのままになっていた）
        if (!ReferenceEquals(target, null) && target == null) { Close(); return; }

        if (target != null)
        {
            // 敵が倒れた・消えたら閉じる
            if (!target.gameObject.activeInHierarchy || target.GetCurrentHP() <= 0f) Close();
            else Refresh();
        }
    }

    void LateUpdate()
    {
        if (marker == null) return;
        marker.enabled = target != null;
        if (target == null) return;
        marker.transform.position = target.transform.position;
        float pulse = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 6f);
        marker.transform.localScale = Vector3.one * pulse;
    }

    // ★ チュートリアルが「敵をタップして持ち物を確かめる」を教えるまでは使えない（0章①。2026-10-23）
    public static bool Locked;

    // ポーズ・リザルト中は使えない
    static bool IsBlocked()
    {
        if (Locked) return true;
        bool paused = PauseManager.Instance != null && PauseManager.Instance.IsPaused;
        bool result = ResultManager.Instance != null && ResultManager.Instance.resultPanel != null &&
                      ResultManager.Instance.resultPanel.activeInHierarchy;
        // ★ 2026-11-12 スキルを選んでいる（狙っている）間は、敵をタップしても詳細を開かない（発動しようとして敵に触れることがある）
        bool skillSelecting = SkillSelectionController.Instance != null && SkillSelectionController.Instance.IsHandling;
        return paused || result || skillSelecting;
    }

    void ReadTap()
    {
        bool began, ended;
        Vector2 pos;
        int fingerId = -1;

        if (Input.touchCount > 0)
        {
            Touch t = Input.GetTouch(0);
            began = t.phase == TouchPhase.Began;
            ended = t.phase == TouchPhase.Ended;
            pos = t.position;
            fingerId = t.fingerId;
        }
        else
        {
            began = Input.GetMouseButtonDown(0);
            ended = Input.GetMouseButtonUp(0);
            pos = Input.mousePosition;
        }

        if (began)
        {
            pressing = true;
            pressTime = Time.unscaledTime;
            pressPos = pos;
            pressOnUI = PressedOnInteractiveUI(pos);
        }

        if (ended && pressing)
        {
            pressing = false;
            bool isTap = !pressOnUI &&
                         Time.unscaledTime - pressTime < TapMaxDuration &&
                         (pos - pressPos).sqrMagnitude < TapMaxMove * TapMaxMove;
            if (isTap) OnTap(pos);
        }
    }

    // ★ 2026-11-05 押した所に「押せる UI」（ボタン・スクロール）があるかだけを見る。
    //   以前は IsPointerOverGameObject で「どんな UI の絵でも」上にあればタップを捨てていたので、
    //   敵の体に重なる押せない絵（案内の札・印・HUD の板など）があると、絵の外（足元）しか反応しなかった
    static readonly List<RaycastResult> uiHits = new List<RaycastResult>();
    static bool PressedOnInteractiveUI(Vector2 screenPos)
    {
        EventSystem es = EventSystem.current;
        if (es == null) return false;
        PointerEventData data = new PointerEventData(es) { position = screenPos };
        uiHits.Clear();
        es.RaycastAll(data, uiHits);
        foreach (RaycastResult r in uiHits)
        {
            if (r.gameObject == null) continue;
            if (r.gameObject.GetComponentInParent<Selectable>() != null || r.gameObject.GetComponentInParent<ScrollRect>() != null)
                return true;
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (uiHits.Count > 0)
        {
            GameObject hit = uiHits[0].gameObject;
            string path = hit.name;
            for (Transform t = hit.transform.parent; t != null; t = t.parent) path = t.name + "/" + path;
            Debug.Log($"[敵のタップ] UI の絵の上だが押せる物ではないので、敵のタップとして扱う：{path}", hit);
        }
#endif
        return false;
    }

    void OnTap(Vector2 screenPos)
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 world = cam.ScreenToWorldPoint(screenPos);
        EnemyController hit = PickEnemy(world);

        if (hit == null || hit == target)
        {
            Close();   // 敵以外、または同じ敵をもう一度タップ
            return;
        }
        // ★ 2026-10-28：チュートリアルの案内中は、案内している敵だけ開ける（ほかの敵を押したら閉じるだけ）
        if (!TutorialGate.AllowsEnemy(hit)) { Close(); return; }
        Open(hit);
    }

    // タップした位置の敵。当たり判定に入っていなければ、近くの一番近い敵
    static EnemyController PickEnemy(Vector2 world)
    {
        // ★ 敵の体の絵より一回り大きい範囲（TapPadding）を当たりにする。重なっていたら中心が近い方
        EnemyController hit = null;
        float hitDistance = float.MaxValue;
        foreach (EnemyController ec in FindObjectsOfType<EnemyController>())
        {
            if (ec.GetCurrentHP() <= 0f || ec.isObjective) continue;
            Bounds b = BodyBounds(ec);
            b.Expand(TapPadding * 2f);
            if (!b.Contains(new Vector3(world.x, world.y, b.center.z))) continue;
            float d = Vector2.Distance(world, b.center);
            if (d < hitDistance)
            {
                hitDistance = d;
                hit = ec;
            }
        }
        if (hit != null) return hit;

        foreach (Collider2D col in Physics2D.OverlapPointAll(world))
        {
            EnemyController ec = col.GetComponentInParent<EnemyController>();
            if (ec != null && ec.GetCurrentHP() > 0f && !ec.isObjective) return ec;
        }

        EnemyController best = null;
        float bestDistance = PickRadius;
        foreach (EnemyController ec in FindObjectsOfType<EnemyController>())
        {
            if (ec.GetCurrentHP() <= 0f || ec.isObjective) continue;
            float d = Vector2.Distance(world, ec.transform.position);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = ec;
            }
        }
        return best;
    }

    // 敵の体の絵の範囲（浮かべている武器・HPバーは除く）
    static Bounds BodyBounds(EnemyController ec)
    {
        bool found = false;
        Bounds bounds = new Bounds(ec.transform.position, Vector3.one * 0.5f);
        foreach (SpriteRenderer sr in ec.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!sr.enabled || sr.sprite == null) continue;
            if (sr.gameObject.name.StartsWith("HeldWeapon")) continue;
            if (sr.GetComponentInParent<Canvas>() != null) continue;
            if (!found) { bounds = sr.bounds; found = true; }
            else bounds.Encapsulate(sr.bounds);
        }
        return bounds;
    }

    // ━━━ 開く・閉じる ━━━
    void Open(EnemyController enemy)
    {
        // スキル選択と同時には出さない
        if (SkillSelectionController.Instance != null) SkillSelectionController.Instance.Deselect("敵のタップ詳細");

        bool reopen = target != null;
        target = enemy;
        onBossBar = BossHealthHUD.Highlight(enemy);   // ★ 脅威B以上は上の枠を光らせ、数字を出す
        SlowMotion.Request(this, SlowScale);
        SelectionFocus.ShowEnemy(enemy);   // ★ 右側に敵の姿が出る
        panel.Open();   // 先に表示する（非表示のまま中身を作ると、文字の準備ができていない）
        if (reopen) panel.Restart();
        BuildContent();
        panel.PlaceAboveLane();
        Refresh();
    }

    void Close()
    {
        if (target == null && !panel.gameObject.activeSelf) return;
        target = null;
        panel.Close();
        BossHealthHUD.Highlight(null);
        SlowMotion.Release(this);
        SelectionFocus.Hide();
    }

    // ━━━ 中身 ━━━
    void BuildContent()
    {
        EnemyProfile p = target.profile;
        string id = EncyclopediaDatabase.GetEnemyId(target.gameObject);
        int kills = EncyclopediaProgress.GetKills(id);
        string fallback = target.encyclopedia != null && !string.IsNullOrEmpty(target.encyclopedia.displayName)
            ? target.encyclopedia.displayName : id;

        Color accent = p != null ? FocusPanel.ThreatColor(p.enemyClass) : FocusPanel.ThreatColor(EnemyClass.D);
        panel.SetAccent(accent);
        classPill.color = accent;
        classText.text = p != null ? $"脅威 {p.enemyClass}" : "脅威";
        string shownName = StoryText.GetDisplayName(p, fallback, kills);
        if (string.IsNullOrEmpty(shownName)) shownName = p != null && !string.IsNullOrEmpty(p.jobName) ? p.jobName : "？？？";
        nameText.text = shownName;

        // ボスは上の枠にHP・状態の印が出ているので、板には出さない
        hpRow.gameObject.SetActive(!onBossBar);
        statusRow.gameObject.SetActive(!onBossBar);

        // ★ 2026-11-13 言葉：HP・状態の行が無い（ボス）時はその分上に
        if (linesText != null)
        {
            bool hasLines = p != null && p.tapLines != null && p.tapLines.Count > 0;
            linesText.gameObject.SetActive(hasLines);
            if (hasLines)
            {
                float reveal = StoryText.GetLineReveal(p, kills);
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                for (int i = 0; i < p.tapLines.Count; i++)
                {
                    if (string.IsNullOrEmpty(p.tapLines[i])) continue;
                    if (sb.Length > 0) sb.Append('\n');
                    sb.Append("「").Append(StoryText.Redact(p.tapLines[i], reveal, StoryText.SeedFor(id, "tap" + i))).Append("」");
                }
                linesText.text = sb.ToString();
                RectTransform lr = linesText.rectTransform;
                float top = onBossBar ? -166f : -250f;
                lr.offsetMin = new Vector2(28f, top - 104f); lr.offsetMax = new Vector2(-FocusPanel.RightPad, top);
            }
        }

        // 持っている武器・能力とクールタイム（横に並べる）
        foreach (Ability a in abilities) if (a.root != null) Destroy(a.root);
        abilities.Clear();

        List<(Sprite icon, string name, EnemySkillSlot slot, float cycle)> list = new List<(Sprite, string, EnemySkillSlot, float)>();
        foreach (EnemyWeapon w in target.GetComponentsInChildren<EnemyWeapon>(true))
            if (w.weaponData != null) list.Add(WeaponEntry(w.weaponData));
        foreach (EnemyMeleeWeapon w in target.GetComponentsInChildren<EnemyMeleeWeapon>(true))
            if (w.weaponData != null) list.Add(WeaponEntry(w.weaponData));
        EnemySkillController skills = target.GetComponent<EnemySkillController>();
        if (skills != null)
            foreach (EnemySkillSlot slot in skills.skillSlots)
                if (slot != null && slot.skillData != null)
                    list.Add((slot.skillData.iconSprite, slot.skillData.skillName, slot, 0f));

        float avail = Mathf.Max(200f, abilityList.rect.width);
        float gap = list.Count > 0 ? Mathf.Min(CellGap, avail / list.Count) : CellGap;
        for (int i = 0; i < list.Count; i++)
            AddAbility(list[i].icon, list[i].slot, list[i].cycle, i * gap, Mathf.Min(CellIcon, gap - 12f));

        noAbility.gameObject.SetActive(abilities.Count == 0);
    }

    // 武器：奪うと手に入る武器の見た目で出す（敵用のデータ名は見せない）
    static (Sprite, string, EnemySkillSlot, float) WeaponEntry(WeaponData enemyWeapon)
    {
        WeaponData shown = enemyWeapon.stealResult != null ? enemyWeapon.stealResult : enemyWeapon;
        Sprite icon = shown.iconSprite != null ? shown.iconSprite : shown.weaponSprite;
        float cycle = enemyWeapon.firingDuration + enemyWeapon.postFireDuration + enemyWeapon.chargingDuration;
        return (icon, shown.weaponName, null, cycle);
    }

    const float CellIcon = 84f, CellGap = 104f;

    // 能力の印：丸いアイコン（残りのクールタイムは暗い扇形）、その下に秒数。
    //   もうすぐ使う→黄、構えた→赤の輪
    void AddAbility(Sprite icon, EnemySkillSlot slot, float cycle, float x, float size)
    {
        RectTransform cell = UITheme.NewRect("Ability", abilityList);
        cell.anchorMin = cell.anchorMax = new Vector2(0f, 1f);
        cell.pivot = new Vector2(0f, 1f);
        cell.sizeDelta = new Vector2(size + 12f, size + 34f);
        cell.anchoredPosition = new Vector2(x, 0f);

        Ability a = new Ability { root = cell.gameObject, slot = slot };
        a.ring = UITheme.NewPanel(cell, RingNormal, "Ring");
        a.ring.sprite = GeneratedSprites.Circle;
        a.ring.type = Image.Type.Simple;
        PlaceTopCenter(a.ring.rectTransform, size + 8f);

        Image back = UITheme.NewPanel(a.ring.rectTransform, new Color(0.08f, 0.06f, 0.1f, 1f), "Back");
        back.sprite = GeneratedSprites.Circle;
        back.type = Image.Type.Simple;
        UITheme.Stretch(back.rectTransform, 4f, 4f, 4f, 4f);

        if (icon != null)
        {
            Image img = UITheme.NewPanel(back.rectTransform, Color.white, "Icon");
            img.sprite = icon;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            UITheme.Stretch(img.rectTransform, 6f, 6f, 6f, 6f);
        }

        a.shade = UITheme.NewPanel(back.rectTransform, new Color(0f, 0f, 0f, 0.55f), "Cooldown");
        a.shade.sprite = GeneratedSprites.Circle;
        a.shade.type = Image.Type.Filled;
        a.shade.fillMethod = Image.FillMethod.Radial360;
        a.shade.fillOrigin = (int)Image.Origin360.Top;
        a.shade.fillClockwise = false;
        a.shade.fillAmount = 0f;
        UITheme.Stretch(a.shade.rectTransform);

        a.time = UITheme.NewText(cell, slot == null ? $"{cycle:0.0}秒" : "", 22f,
            slot == null ? FocusPanel.Sub : FocusPanel.Text, TextAlignmentOptions.Bottom, "Time");
        a.time.textWrappingMode = TextWrappingModes.NoWrap;
        FocusPanel.Outline(a.time, 0.25f, Color.black);
        a.time.rectTransform.anchorMin = new Vector2(0f, 0f);
        a.time.rectTransform.anchorMax = new Vector2(1f, 0f);
        a.time.rectTransform.pivot = new Vector2(0.5f, 0f);
        a.time.rectTransform.sizeDelta = new Vector2(20f, 28f);
        a.time.rectTransform.anchoredPosition = Vector2.zero;

        foreach (Graphic g in cell.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        abilities.Add(a);
    }

    static void PlaceTopCenter(RectTransform r, float size)
    {
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
        r.pivot = new Vector2(0.5f, 1f);
        r.sizeDelta = new Vector2(size, size);
        r.anchoredPosition = Vector2.zero;
    }

    // 毎フレーム変わる物：残りHP、スキルの残りのクールタイム
    void Refresh()
    {
        float hp = Mathf.Max(0f, target.GetCurrentHP());
        hpText.text = $"HP {hp:0} / {target.maxHP:0}";
        hpFill.fillAmount = target.maxHP > 0f ? hp / target.maxHP : 0f;

        foreach (Ability a in abilities)
        {
            if (a.slot == null || a.shade == null) continue;
            float ct = Mathf.Max(a.slot.GetCooldown(), 0.01f);
            float left = a.slot.readyToCast ? 0f : Mathf.Max(0f, ct - a.slot.cooldownTimer);
            a.shade.fillAmount = left / ct;
            bool ready = a.slot.readyToCast;
            bool soon = !ready && left <= 1.5f;
            Color ring = ready ? RingReady : soon ? RingSoon : RingNormal;
            if (ready || soon) ring = Color.Lerp(ring, Color.white, 0.25f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f)));
            a.ring.color = ring;
            a.time.text = ready ? "構え!" : left > 0.05f ? $"{left:0.0}秒" : "";
            a.time.color = ready ? RingReady : soon ? RingSoon : FocusPanel.Text;
        }
    }

    // ━━━ 組み立て：左下の板（スキルと同じ形）━━━
    const float PanelHeight = 560f;   // ★ 2026-11-13 460→560（言葉の欄の分）

    void Build()
    {
        RectTransform root = StoryUI.Ensure().Root;
        panel = FocusPanel.Create(root, "EnemyTapDetail", PanelHeight);

        // 脅威の札
        classPill = UITheme.NewPanel(panel.Rect, Color.gray, "ClassPill");
        classPill.sprite = null;
        FocusPanel.Place(classPill.rectTransform, 28f, 26f, 128f, 42f);
        classText = UITheme.NewText(classPill.rectTransform, "", 26f, Color.white, TextAlignmentOptions.Center, "Class");
        GameFonts.UseHeavy(classText);
        UITheme.Stretch(classText.rectTransform);

        // 大きな名前
        nameText = panel.NewText("Name", 64f, Color.white, true, TextAlignmentOptions.BottomLeft);
        nameText.enableAutoSizing = true;
        nameText.fontSizeMin = 36f;
        nameText.fontSizeMax = 64f;
        FocusPanel.Outline(nameText, 0.22f, new Color(0.12f, 0f, 0.04f));
        RectTransform nr = nameText.rectTransform;   // 拡大は左下を中心に
        nr.anchorMin = new Vector2(0f, 1f);
        nr.anchorMax = new Vector2(1f, 1f);
        nr.pivot = new Vector2(0f, 0f);
        nr.offsetMin = new Vector2(28f, -156f);
        nr.offsetMax = new Vector2(-FocusPanel.RightPad, -74f);
        panel.AddSlam(nameText.rectTransform);

        // HP（ボスでない時だけ。細いバーと数字）
        hpRow = UITheme.NewRect("HPRow", panel.Rect);
        FocusPanel.PlaceRow(hpRow, 166f, 30f);
        Image hpBg = UITheme.NewPanel(hpRow, new Color(0f, 0f, 0f, 0.7f), "HPBar");
        hpBg.sprite = null;
        hpBg.rectTransform.anchorMin = new Vector2(0f, 0.15f);
        hpBg.rectTransform.anchorMax = new Vector2(0.62f, 0.85f);
        hpBg.rectTransform.offsetMin = hpBg.rectTransform.offsetMax = Vector2.zero;
        hpFill = UITheme.NewPanel(hpBg.rectTransform, UITheme.Danger, "Fill");
        hpFill.type = Image.Type.Filled;
        hpFill.sprite = null;
        hpFill.fillMethod = Image.FillMethod.Horizontal;
        UITheme.Stretch(hpFill.rectTransform, 2f, 2f, 2f, 2f);
        hpText = UITheme.NewText(hpRow, "", 26f, FocusPanel.Text, TextAlignmentOptions.Left, "HP");
        hpText.textWrappingMode = TextWrappingModes.NoWrap;
        hpText.rectTransform.anchorMin = new Vector2(0.64f, 0f);
        hpText.rectTransform.anchorMax = new Vector2(1f, 1f);
        hpText.rectTransform.offsetMin = hpText.rectTransform.offsetMax = Vector2.zero;

        // 状態（バフ・デバフの印。かかっている時だけ印が並ぶ）
        statusRow = StatusIconRow.Create(panel.Rect, 40f, 6f, true, () => target != null ? target.gameObject : null);
        RectTransform rr = statusRow.Rect;
        rr.anchorMin = rr.anchorMax = new Vector2(0f, 1f);
        rr.pivot = new Vector2(0f, 1f);
        rr.sizeDelta = new Vector2(560f, 40f);
        rr.anchoredPosition = new Vector2(28f, -204f);

        // ★ 2026-11-13 その敵の言葉（2〜3行。読める所は倒すたびに増える）
        linesText = panel.NewText("Lines", 26f, new Color(0.88f, 0.84f, 0.92f), false, TextAlignmentOptions.TopLeft);
        linesText.richText = true;
        linesText.textWrappingMode = TextWrappingModes.Normal;
        RectTransform lr = linesText.rectTransform;
        lr.anchorMin = new Vector2(0f, 1f); lr.anchorMax = new Vector2(1f, 1f); lr.pivot = new Vector2(0f, 1f);
        lr.offsetMin = new Vector2(28f, -354f); lr.offsetMax = new Vector2(-FocusPanel.RightPad, -250f);

        // 能力（武器・スキルとクールタイム）。板の下の方
        TextMeshProUGUI abilityTitle = panel.NewText("AbilityTitle", 26f, new Color(0.9f, 0.78f, 0.47f));
        abilityTitle.text = "能力";
        FocusPanel.PlaceBottom(abilityTitle.rectTransform, 28f, 168f, 120f, 34f);
        abilityList = UITheme.NewRect("Abilities", panel.Rect);
        abilityList.anchorMin = new Vector2(0f, 0f);
        abilityList.anchorMax = new Vector2(1f, 0f);
        abilityList.pivot = new Vector2(0f, 1f);
        abilityList.offsetMin = new Vector2(24f, 0f);
        abilityList.offsetMax = new Vector2(-FocusPanel.RightPad, 0f);
        abilityList.sizeDelta = new Vector2(abilityList.sizeDelta.x, CellIcon + 34f);
        abilityList.anchoredPosition = new Vector2(abilityList.anchoredPosition.x, 162f);
        noAbility = UITheme.NewText(abilityList, "なし", 24f, FocusPanel.Sub, TextAlignmentOptions.TopLeft, "None");
        UITheme.Stretch(noAbility.rectTransform);

        TextMeshProUGUI hint = panel.NewText("Hint", 20f, new Color(0.6f, 0.58f, 0.66f));
        hint.text = "敵以外の場所を押すと閉じる";
        FocusPanel.PlaceBottom(hint.rectTransform, 28f, 10f, 520f, 28f);

        foreach (Graphic g in panel.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        panel.Group.blocksRaycasts = false;

        // 選んだ敵の足元の印（脅威の色の輪）
        GameObject markerObj = new GameObject("EnemyTapMarker");
        marker = markerObj.AddComponent<SpriteRenderer>();
        marker.sprite = MarkerSprite();
        marker.color = new Color(1f, 0.86f, 0.5f, 0.9f);
        RenderLayers.Set(marker, "Effect");
        marker.sortingOrder = 5;
        marker.enabled = false;
    }

    // 印の輪（白。色は使う側で付ける）。直径1ユニット
    static Sprite markerSprite;
    static Sprite MarkerSprite()
    {
        if (markerSprite != null) return markerSprite;
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Point,
            name = "EnemyTapMarker"
        };
        Color[] pixels = new Color[size * size];
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                pixels[y * size + x] = new Color(1f, 1f, 1f, d > 0.82f && d < 0.97f ? 1f : 0f);
            }
        tex.SetPixels(pixels);
        tex.Apply();
        markerSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return markerSprite;
    }
}
