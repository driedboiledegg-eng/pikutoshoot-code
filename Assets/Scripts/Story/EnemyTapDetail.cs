using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 敵のタップ詳細（docs/STORY_IMPL.md §5-2）
//
// 敵を短くタップすると、スキル選択と同じスローモーションになり、詳細が出る。
// ★ 2026-12-08 作り直し（開発者：もっと見やすく）。前の左下の板（FocusPanel）は地が透けて文字が盤面に浮き、右の敵の姿（SelectionFocus）も出ていなかった。
//   今は画面の下の方の札 1 枚（操作のボタンの上）：左上に敵の姿の窓（盤面の絵をそのまま写す。部品で動く敵も動く）、
//   右に脅威の札・大きな名前・太い HP のバー（数字）・状態の印、その下に敵の言葉、下の段に武器・スキルの大きな札（中に秒、下に名前）。
//   開く時は下から少し上がって現れ、名前が一瞬大きくなる。札を押すか、敵以外の場所を押すと閉じる（説明の文は出さない。右上に ×）
//   ・押してすぐ離した時だけ（長押しは軌道拡大なので区別する）。UIの上は除く
//   ・同じ敵をもう一度タップ、または敵以外の場所をタップで閉じる。敵が倒れたら自動で閉じる
//   ・スキルカードを選んだら閉じる（同時に1つだけ）。ポーズ・リザルト中も閉じる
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

    SpriteRenderer marker;

    class Ability
    {
        public GameObject root;
        public EnemySkillSlot slot;   // スキル（武器は null）
        public RectTransform box;
        public Image ring, shade;
        public TextMeshProUGUI time;
    }
    readonly List<Ability> abilities = new List<Ability>();
    static readonly Color RingNormal = new Color(0.55f, 0.6f, 0.75f);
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
        card.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            SlowMotion.Release(this);
            instance = null;
        }
        if (marker != null) Destroy(marker.gameObject);
        if (card != null) Destroy(card.gameObject);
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
        AnimateCard();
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

        target = enemy;
        BossHealthHUD.Highlight(enemy);   // ★ 脅威B以上は上の板も光らせる
        SlowMotion.Request(this, SlowScale);
        card.gameObject.SetActive(true);   // 先に表示する（非表示のまま中身を作ると、文字の準備ができていない）
        openTime = Time.unscaledTime;
        closing = false;
        PlaceCard();
        BuildContent();
        BuildMirror();
        Refresh();
    }

    void Close()
    {
        if (target == null && (card == null || !card.gameObject.activeSelf)) return;
        target = null;
        closing = true;
        closeTime = Time.unscaledTime;
        BossHealthHUD.Highlight(null);
        SlowMotion.Release(this);
    }

    // 札の下の辺：左下の操作のボタン（速さ・自動・見え方）と、スキルの札の並びより上
    void PlaceCard()
    {
        RectTransform parent = card.parent as RectTransform;
        float screenY = Mathf.Max(SelectionFocus.LaneTopScreenY(), HPBarUI.PanelTopScreenY);
        foreach (string n in new[] { "HudZoomButton", "HudAutoButton", "HudSpeedButton" })
        {
            GameObject b = GameObject.Find(n);
            if (b == null || !(b.transform is RectTransform br)) continue;
            Canvas bc = br.GetComponentInParent<Canvas>();
            Camera bcam = bc != null && bc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? bc.rootCanvas.worldCamera : null;
            br.GetWorldCorners(corners);
            screenY = Mathf.Max(screenY, RectTransformUtility.WorldToScreenPoint(bcam, corners[1]).y);
        }
        float y = 420f;
        if (screenY > 0f && parent != null)
        {
            Canvas c = parent.GetComponentInParent<Canvas>();
            Camera cam = c != null && c.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? c.rootCanvas.worldCamera : null;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, new Vector2(0f, screenY), cam, out Vector2 local))
                y = local.y - parent.rect.yMin + 14f;
        }
        cardHomeY = y;
    }
    static readonly Vector3[] corners = new Vector3[4];

    // ━━━ 中身 ━━━
    void BuildContent()
    {
        EnemyProfile p = target.profile;
        string id = EncyclopediaDatabase.GetEnemyId(target.gameObject);
        int kills = EncyclopediaProgress.GetKills(id);
        string fallback = target.encyclopedia != null && !string.IsNullOrEmpty(target.encyclopedia.displayName)
            ? target.encyclopedia.displayName : id;

        Color accent = p != null ? FocusPanel.ThreatColor(p.enemyClass) : FocusPanel.ThreatColor(EnemyClass.D);
        stripe.color = accent;
        figureGlow.color = new Color(Mathf.Lerp(accent.r, 1f, 0.5f), Mathf.Lerp(accent.g, 1f, 0.5f), Mathf.Lerp(accent.b, 1f, 0.5f), 0.75f);
        Pix.Apply(classPill, Pix.Shape.Solid, accent, true);
        classText.text = p != null ? $"脅威{p.enemyClass}" : "脅威";
        classText.color = UITheme.Readable(UITheme.LightText, accent);
        classPill.rectTransform.sizeDelta = new Vector2(classText.GetPreferredValues(classText.text).x + 28f, 44f);
        string shownName = StoryText.GetDisplayName(p, fallback, kills);
        if (string.IsNullOrEmpty(shownName)) shownName = p != null && !string.IsNullOrEmpty(p.jobName) ? p.jobName : "？？？";
        // 名前に脅威が入っている時は、札と二重にしない
        if (p != null) shownName = shownName.Replace($"脅威{p.enemyClass} ", "").Replace($"脅威{p.enemyClass}", "").Trim();
        nameText.text = string.IsNullOrEmpty(shownName) ? "？？？" : shownName;

        // その敵の言葉（読める所は倒すたびに増える）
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
        }

        // 持っている武器・スキル（大きな札。中に秒、下に名前）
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
                if (slot != null && slot.skillData != null && !RetiredContent.IsRetired(slot.skillData))
                    list.Add((slot.skillData.iconSprite, slot.skillData.skillName, slot, 0f));

        float avail = Mathf.Max(300f, card.rect.width - 40f);
        float step = list.Count > 0 ? Mathf.Min(CellW + CellGap, avail / list.Count) : CellW + CellGap;
        for (int i = 0; i < list.Count; i++)
            AddAbility(list[i].icon, list[i].name, list[i].slot, list[i].cycle, i * step, Mathf.Min(CellW, step - CellGap));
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

    const float CellW = 116f, CellGap = 14f, CellNameH = 28f;

    // 能力の札：四角い絵（残りのクールタイムは暗い扇）、中に秒を大きく、下に名前。もうすぐ使う→黄、構えた→赤のふち
    void AddAbility(Sprite icon, string name, EnemySkillSlot slot, float cycle, float x, float size)
    {
        RectTransform cell = UITheme.NewRect("Ability", abilityList);
        cell.anchorMin = cell.anchorMax = new Vector2(0f, 1f);
        cell.pivot = new Vector2(0f, 1f);
        cell.sizeDelta = new Vector2(size, size + CellNameH);
        cell.anchoredPosition = new Vector2(x, 0f);

        Ability a = new Ability { root = cell.gameObject, slot = slot };
        RectTransform box = UITheme.NewRect("Box", cell);
        box.anchorMin = box.anchorMax = new Vector2(0.5f, 1f);
        box.pivot = new Vector2(0.5f, 1f);
        box.sizeDelta = new Vector2(size, size);
        box.anchoredPosition = Vector2.zero;
        a.box = box;
        a.ring = UITheme.NewPanel(box, Color.white, "Frame");
        Pix.Apply(a.ring, Pix.Shape.Slot, slot == null ? RingWeapon : RingNormal);
        UITheme.Stretch(a.ring.rectTransform);
        if (icon != null)
        {
            Image img = UITheme.NewPanel(box, Color.white, "Icon");
            img.sprite = icon; img.type = Image.Type.Simple; img.preserveAspect = true;
            UITheme.Stretch(img.rectTransform, 10f, 10f, 10f, 10f);
        }
        a.shade = UITheme.NewPanel(box, new Color(0f, 0f, 0f, 0.6f), "Cooldown");
        a.shade.sprite = WhiteSprite; a.shade.type = Image.Type.Filled;
        a.shade.fillMethod = Image.FillMethod.Radial360; a.shade.fillOrigin = (int)Image.Origin360.Top;
        a.shade.fillClockwise = false; a.shade.fillAmount = 0f;
        UITheme.Stretch(a.shade.rectTransform, 7f, 7f, 7f, 7f);

        a.time = UITheme.NewText(box, slot == null ? $"{cycle:0.0}" : "", size * 0.32f, Color.white, TextAlignmentOptions.BottomRight, "Time");
        GameFonts.UseHeavy(a.time);
        FocusPanel.Outline(a.time, 0.3f, Color.black);
        a.time.textWrappingMode = TextWrappingModes.NoWrap;
        UITheme.Stretch(a.time.rectTransform, 6f, 4f, 10f, 4f);
        if (slot != null) a.time.alignment = TextAlignmentOptions.Center;

        TextMeshProUGUI n = UITheme.NewText(cell, name, 22f, new Color(0.95f, 0.93f, 0.86f), TextAlignmentOptions.Center, "Name");
        n.textWrappingMode = TextWrappingModes.NoWrap;
        n.enableAutoSizing = true; n.fontSizeMin = 13f; n.fontSizeMax = 22f;
        n.rectTransform.anchorMin = new Vector2(0f, 0f); n.rectTransform.anchorMax = new Vector2(1f, 0f);
        n.rectTransform.pivot = new Vector2(0.5f, 0f);
        n.rectTransform.sizeDelta = new Vector2(12f, CellNameH);
        n.rectTransform.anchoredPosition = Vector2.zero;

        foreach (Graphic g in cell.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        abilities.Add(a);
    }

    // ━━━ 敵の姿（盤面の絵を、そのまま UI に写す。部品で動く敵も、今の形で動く）━━━
    class MirrorPart { public SpriteRenderer src; public Image dst; }
    readonly List<MirrorPart> mirror = new List<MirrorPart>();
    Vector3 mirrorCenter;
    float mirrorScale;

    void BuildMirror()
    {
        foreach (MirrorPart m in mirror) if (m.dst != null) Destroy(m.dst.gameObject);
        mirror.Clear();
        List<SpriteRenderer> src = new List<SpriteRenderer>();
        foreach (SpriteRenderer sr in target.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.GetComponentInParent<Canvas>() != null) continue;
            string layer = sr.sortingLayerName;
            if (layer != "Enemy" && layer != "Weapon") continue;
            src.Add(sr);
        }
        src.Sort((a, b) =>
        {
            int la = SortingLayer.GetLayerValueFromID(a.sortingLayerID), lb = SortingLayer.GetLayerValueFromID(b.sortingLayerID);
            return la != lb ? la.CompareTo(lb) : a.sortingOrder.CompareTo(b.sortingOrder);
        });
        // 大きさは写す絵だけで測る（影・光は入れない）
        Bounds body = new Bounds(target.transform.position, Vector3.one * 0.5f);
        bool any = false;
        foreach (SpriteRenderer sr in src)
        {
            if (!sr.enabled || sr.sprite == null || sr.sortingLayerName != "Enemy" || sr.name.StartsWith("HeldWeapon")) continue;
            if (!any) { body = sr.bounds; any = true; } else body.Encapsulate(sr.bounds);
        }
        mirrorCenter = body.center - target.transform.position;
        float worldH = Mathf.Max(body.size.y, body.size.x * 0.9f, 0.3f) * 1.1f;
        mirrorScale = (FigureSize - 24f) / worldH;
        foreach (SpriteRenderer sr in src)
        {
            Image img = UITheme.NewPanel(figureRoot, Color.white, "Part");
            img.type = Image.Type.Simple; img.raycastTarget = false;
            mirror.Add(new MirrorPart { src = sr, dst = img });
        }
        UpdateMirror();
    }

    void UpdateMirror()
    {
        if (target == null) return;
        Vector3 center = target.transform.position + mirrorCenter;
        float bob = 3f * Mathf.Sin((Time.unscaledTime - openTime) * 3f);
        foreach (MirrorPart m in mirror)
        {
            if (m.dst == null) continue;
            SpriteRenderer s = m.src;
            bool on = s != null && s.enabled && s.gameObject.activeInHierarchy && s.sprite != null;
            m.dst.enabled = on;
            if (!on) continue;
            Sprite sp = s.sprite;
            m.dst.sprite = sp;
            m.dst.color = s.color;
            RectTransform r = m.dst.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = new Vector2(sp.pivot.x / sp.rect.width, sp.pivot.y / sp.rect.height);
            r.sizeDelta = sp.rect.size / sp.pixelsPerUnit * mirrorScale;
            Vector3 ls = s.transform.lossyScale;
            r.localScale = new Vector3(ls.x * (s.flipX ? -1f : 1f), ls.y * (s.flipY ? -1f : 1f), 1f);
            r.localRotation = Quaternion.Euler(0f, 0f, s.transform.eulerAngles.z);
            Vector3 d = (s.transform.position - center) * mirrorScale;
            r.anchoredPosition = new Vector2(d.x, d.y + bob);
        }
    }

    // 毎フレーム変わる物：残りHP、スキルの残りのクールタイム、開く・閉じる動き
    void Refresh()
    {
        float hp = Mathf.Max(0f, target.GetCurrentHP());
        hpText.text = $"{hp:0} / {target.maxHP:0}";
        hpFill.fillAmount = target.maxHP > 0f ? hp / target.maxHP : 0f;
        UpdateMirror();

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f);
        foreach (Ability a in abilities)
        {
            if (a.slot == null || a.shade == null) continue;
            SkillBase skill = a.slot.skill;
            float scale = 1f;
            Color ring;
            if (skill != null && skill.IsWindingUp)
            {
                float total = Mathf.Max(0.01f, skill.WindupTotal);
                a.shade.color = new Color(1f, 0.3f, 0.2f, 0.55f);
                a.shade.fillClockwise = true;
                a.shade.fillAmount = 1f - Mathf.Clamp01(skill.WindupLeft / total);
                ring = Color.Lerp(RingReady, Color.white, 0.4f * pulse);
                a.time.text = "ため";
                a.time.color = Color.Lerp(RingReady, Color.white, 0.6f);
                scale = 1.08f + 0.04f * pulse;
            }
            else
            {
                float ct = Mathf.Max(a.slot.GetCooldown(), 0.01f);
                float left = a.slot.readyToCast ? 0f : Mathf.Max(0f, ct - a.slot.cooldownTimer);
                a.shade.color = new Color(0f, 0f, 0f, 0.6f);
                a.shade.fillClockwise = false;
                a.shade.fillAmount = left / ct;
                bool ready = a.slot.readyToCast, soon = !ready && left <= 1.5f;
                ring = ready ? RingReady : soon ? RingSoon : RingNormal;
                if (ready || soon) ring = Color.Lerp(ring, Color.white, 0.25f * pulse);
                a.time.text = ready ? "構え" : left > 0.05f ? $"{left:0.0}" : "";
                a.time.color = ready ? RingReady : soon ? RingSoon : Color.white;
            }
            a.ring.color = ring;
            if (a.box != null) a.box.localScale = Vector3.one * scale;
        }
    }

    // 開く：下から少し上がりながら現れる。名前は一瞬大きく。閉じる：薄れて消える
    void AnimateCard()
    {
        if (card == null || !card.gameObject.activeSelf) return;
        float now = Time.unscaledTime;
        if (closing)
        {
            float k = Mathf.Clamp01((now - closeTime) / 0.16f);
            cardGroup.alpha = 1f - k;
            card.anchoredPosition = new Vector2(0f, cardHomeY - 24f * k);
            if (k >= 1f) { card.gameObject.SetActive(false); closing = false; }
            return;
        }
        float t = Mathf.Clamp01((now - openTime) / 0.22f);
        float e = 1f - (1f - t) * (1f - t);
        cardGroup.alpha = e;
        card.anchoredPosition = new Vector2(0f, cardHomeY - 40f * (1f - e));
        float slam = Mathf.Clamp01((now - openTime - 0.05f) / 0.25f);
        nameText.rectTransform.localScale = Vector3.one * (1f + 0.25f * (1f - slam) * (slam > 0f ? 1f : 0f));
    }

    // ━━━ 組み立て：画面の下の方の札（操作のボタンの上）━━━
    const float CardH = 560f, FigureSize = 230f, InfoLeft = 272f;
    static readonly Color RingWeapon = new Color(0.62f, 0.56f, 0.45f);

    RectTransform card, figureRoot, abilityList;
    CanvasGroup cardGroup;
    Image stripe, classPill, hpFill, figureGlow;
    TextMeshProUGUI classText, nameText, linesText, hpText, noAbility;
    StatusIconRow statusRow;
    float openTime, closeTime, cardHomeY = 420f;
    bool closing;

    static Sprite whiteSprite;
    static Sprite WhiteSprite => whiteSprite != null ? whiteSprite : (whiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f)));

    static void TopLeft(RectTransform r, float x, float y, float w, float h)
    {
        r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
        r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = new Vector2(x, -y);
        r.sizeDelta = new Vector2(w, h);
    }

    void Build()
    {
        RectTransform root = StoryUI.Ensure().Root;
        card = UITheme.NewRect("EnemyTapDetail", root);
        card.anchorMin = new Vector2(0f, 0f); card.anchorMax = new Vector2(1f, 0f);
        card.pivot = new Vector2(0.5f, 0f);
        card.offsetMin = new Vector2(20f, 0f); card.offsetMax = new Vector2(-20f, CardH);
        cardGroup = card.gameObject.AddComponent<CanvasGroup>();
        // 札を押したら閉じる（札の上は敵のタップにならない）
        Image bg = UITheme.NewPanel(card, Color.white, "Panel");
        Pix.Apply(bg, Pix.Shape.Frame, new Color(UITheme.Panel.r, UITheme.Panel.g, UITheme.Panel.b, 0.95f));
        UITheme.Stretch(bg.rectTransform);
        Button closeBtn = bg.gameObject.AddComponent<Button>();
        closeBtn.transition = Selectable.Transition.None;
        closeBtn.onClick.AddListener(Close);

        stripe = UITheme.NewPanel(card, Color.white, "Stripe");
        stripe.sprite = null; stripe.type = Image.Type.Simple;
        stripe.rectTransform.anchorMin = new Vector2(0f, 1f); stripe.rectTransform.anchorMax = new Vector2(1f, 1f);
        stripe.rectTransform.pivot = new Vector2(0.5f, 1f);
        stripe.rectTransform.offsetMin = new Vector2(10f, -18f); stripe.rectTransform.offsetMax = new Vector2(-10f, -10f);

        // 閉じる印（右上）
        TextMeshProUGUI x = UITheme.NewText(card, "×", 44f, UITheme.SubText, TextAlignmentOptions.Center, "Close");
        x.rectTransform.anchorMin = x.rectTransform.anchorMax = new Vector2(1f, 1f);
        x.rectTransform.pivot = new Vector2(1f, 1f);
        x.rectTransform.sizeDelta = new Vector2(60f, 60f);
        x.rectTransform.anchoredPosition = new Vector2(-10f, -22f);

        // 敵の姿の窓（左上）
        //   敵の多くは暗い紫の姿なので、窓の地は明るめにして、脅威の色の光を後ろに置く
        Image well = UITheme.NewPanel(card, Color.white, "Figure");
        Pix.Apply(well, Pix.Shape.Well, UITheme.PanelRaised);
        TopLeft(well.rectTransform, 22f, 32f, FigureSize, FigureSize);
        well.gameObject.AddComponent<RectMask2D>();
        figureGlow = UITheme.NewPanel(well.rectTransform, Color.white, "Glow");
        figureGlow.sprite = GeneratedSprites.RadialGlow; figureGlow.type = Image.Type.Simple;
        UITheme.Stretch(figureGlow.rectTransform, -20f, -20f, -20f, -20f);
        figureRoot = UITheme.NewRect("Mirror", well.rectTransform);
        figureRoot.anchorMin = figureRoot.anchorMax = new Vector2(0.5f, 0.5f);
        figureRoot.sizeDelta = Vector2.zero;
        figureRoot.anchoredPosition = Vector2.zero;

        // 脅威の札と、大きな名前
        classPill = UITheme.NewPanel(card, Color.white, "ClassPill");
        TopLeft(classPill.rectTransform, InfoLeft, 34f, 120f, 44f);
        classText = UITheme.NewText(classPill.rectTransform, "", 28f, Color.white, TextAlignmentOptions.Center, "Class");
        GameFonts.UseHeavy(classText);
        UITheme.Stretch(classText.rectTransform);
        nameText = UITheme.NewText(card, "", 60f, Color.white, TextAlignmentOptions.Left, "Name");
        GameFonts.UseHeavy(nameText);
        nameText.textWrappingMode = TextWrappingModes.NoWrap;
        nameText.enableAutoSizing = true; nameText.fontSizeMin = 30f; nameText.fontSizeMax = 60f;
        FocusPanel.Outline(nameText, 0.22f, new Color(0.08f, 0.04f, 0.1f));
        TopLeft(nameText.rectTransform, InfoLeft, 84f, 690f, 74f);
        nameText.rectTransform.pivot = new Vector2(0f, 0.5f);
        nameText.rectTransform.anchoredPosition = new Vector2(InfoLeft, -121f);

        // HP（太いバーと数字）
        Image hpWell = UITheme.NewPanel(card, Color.white, "HP");
        Pix.Apply(hpWell, Pix.Shape.Well, new Color(0.62f, 0.3f, 0.3f));
        TopLeft(hpWell.rectTransform, InfoLeft, 168f, 660f, 50f);
        hpWell.rectTransform.anchorMax = new Vector2(1f, 1f);
        hpWell.rectTransform.offsetMax = new Vector2(-28f, hpWell.rectTransform.offsetMax.y);
        hpFill = UITheme.NewPanel(hpWell.rectTransform, new Color(0.82f, 0.14f, 0.12f), "Fill");
        hpFill.sprite = WhiteSprite; hpFill.type = Image.Type.Filled;
        hpFill.fillMethod = Image.FillMethod.Horizontal;
        UITheme.Stretch(hpFill.rectTransform, 10f, 10f, 10f, 10f);
        hpText = UITheme.NewText(hpWell.rectTransform, "", 30f, Color.white, TextAlignmentOptions.Right, "Number");
        GameFonts.UseHeavy(hpText);
        FocusPanel.Outline(hpText, 0.3f, new Color(0.25f, 0f, 0f));
        hpText.textWrappingMode = TextWrappingModes.NoWrap;
        UITheme.Stretch(hpText.rectTransform, 0f, 0f, 20f, 0f);

        // 状態（バフ・デバフの印）
        statusRow = StatusIconRow.Create(card, 40f, 6f, true, () => target != null ? target.gameObject : null);
        RectTransform rr = statusRow.Rect;
        rr.anchorMin = rr.anchorMax = new Vector2(0f, 1f);
        rr.pivot = new Vector2(0f, 1f);
        rr.sizeDelta = new Vector2(640f, 40f);
        rr.anchoredPosition = new Vector2(InfoLeft, -228f);

        // その敵の言葉
        linesText = UITheme.NewText(card, "", 24f, new Color(0.86f, 0.83f, 0.92f), TextAlignmentOptions.TopLeft, "Lines");
        linesText.richText = true;
        linesText.textWrappingMode = TextWrappingModes.Normal;
        linesText.rectTransform.anchorMin = new Vector2(0f, 1f); linesText.rectTransform.anchorMax = new Vector2(1f, 1f);
        linesText.rectTransform.pivot = new Vector2(0f, 1f);
        linesText.rectTransform.offsetMin = new Vector2(26f, -350f); linesText.rectTransform.offsetMax = new Vector2(-26f, -276f);

        // 武器・スキル（下の段）
        abilityList = UITheme.NewRect("Abilities", card);
        abilityList.anchorMin = new Vector2(0f, 0f); abilityList.anchorMax = new Vector2(1f, 0f);
        abilityList.pivot = new Vector2(0f, 0f);
        abilityList.offsetMin = new Vector2(24f, 18f); abilityList.offsetMax = new Vector2(-24f, 18f + CellW + CellNameH);
        noAbility = UITheme.NewText(abilityList, "―", 30f, UITheme.Dim, TextAlignmentOptions.Left, "None");
        UITheme.Stretch(noAbility.rectTransform);

        foreach (Graphic g in card.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        bg.raycastTarget = true;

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
