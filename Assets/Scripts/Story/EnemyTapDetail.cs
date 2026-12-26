using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 敵のタップ詳細（docs/STORY_IMPL.md §5-2）
//
// 敵を短くタップすると、スキル選択と同じスローモーションになり、詳細が出る。
// ★ 2026-12-25 作り直し（開発者「仕切られた表示ではなく、画面を邪魔せず、キャラクターとその情報が自然と表示される感じ」）。枠・板・窓は無い。
//   押した敵と反対の端から暗さが溶けて広がり（BattleAside）、敵の大きな姿（盤面の絵をそのまま写す。動く）の腰のあたりから下に、
//   脅威・名前 → 端から伸びる HP の線（先に数字）→ 武器・スキル（絵・名前・秒）→ 敵の言葉、を直接のせる。
//   敵以外の場所を押すと閉じる（説明の文も × の印も出さない）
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
        public GameObject[] parts;
        public EnemySkillSlot slot;   // スキル（武器は null）
        public Image icon, ring, shade;
        public BattleNumber time;
    }
    readonly List<Ability> abilities = new List<Ability>();
    static readonly Color RingNormal = new Color(1f, 1f, 1f, 0f);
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
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            SlowMotion.Release(this);
            instance = null;
        }
        if (marker != null) Destroy(marker.gameObject);
        if (aside != null) Destroy(aside.gameObject);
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

        target = enemy;
        BossHealthHUD.Highlight(enemy);   // ★ 脅威B以上は上の板も光らせる
        SlowMotion.Request(this, SlowScale);
        aside.gameObject.SetActive(true);   // 先に表示する（非表示のまま中身を作ると、文字の準備ができていない）
        BuildContent();
        BuildMirror();
        Refresh();
    }

    void Close()
    {
        if (target == null && (aside == null || !aside.gameObject.activeSelf)) return;
        target = null;
        aside.Close();
        BossHealthHUD.Highlight(null);
        SlowMotion.Release(this);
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
        classText.text = p != null ? $"<size=70%><color=#C6D0C8>脅威</color></size> {p.enemyClass}" : "";
        classText.color = Color.Lerp(accent, Color.white, 0.22f);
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
        foreach (Ability a in abilities) foreach (GameObject g in a.parts) if (g != null) Destroy(g);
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

        float step = Mathf.Min(RowStep, 5f * RowStep / Mathf.Max(1, list.Count)), y = RowTop;
        foreach ((Sprite icon, string name, EnemySkillSlot slot, float cycle) in list) { AddAbility(icon, name, slot, cycle, y, step); y += step; }
        if (hasLines) { aside.Put(linesText.rectTransform, Left, y + 8f, 400f, 112f); y += 124f; }

        // 押した敵と反対の端に、自分の HP の板のすぐ上から出す
        RectTransform parent = aside.Root.parent as RectTransform;
        Camera cam = Camera.main;
        bool right = cam != null && cam.WorldToViewportPoint(target.transform.position).x < 0.42f;
        float edge = Mathf.Max(SelectionFocus.LaneTopScreenY(), HPBarUI.PanelTopScreenY);
        aside.Open(right, edge > 0f ? BattleAside.HeightOf(parent, edge) + 14f : 420f, y + 24f, 330f, 0.2f);
        hpFill.fillOrigin = right ? 1 : 0;   // HP は、画面の端に向かって減る
    }

    // 武器：奪うと手に入る武器の見た目で出す（敵用のデータ名は見せない）
    static (Sprite, string, EnemySkillSlot, float) WeaponEntry(WeaponData enemyWeapon)
    {
        WeaponData shown = enemyWeapon.stealResult != null ? enemyWeapon.stealResult : enemyWeapon;
        Sprite icon = shown.iconSprite != null ? shown.iconSprite : shown.weaponSprite;
        float cycle = enemyWeapon.firingDuration + enemyWeapon.postFireDuration + enemyWeapon.chargingDuration;
        return (icon, shown.weaponName, null, cycle);
    }

    const float Left = 40f, LineTop = 566f, LineEnd = 384f, RowTop = 668f, RowStep = 88f;

    // 武器・スキル 1 つ：絵、名前、その下に秒。残りの待ち時間は絵の上の暗い扇。もうすぐ使う→黄、構えた→赤の下線
    void AddAbility(Sprite icon, string name, EnemySkillSlot slot, float cycle, float y, float step)
    {
        Ability a = new Ability { slot = slot };
        float size = Mathf.Min(72f, step - 12f);
        Image Art(string n)
        {
            Image i = BattleSkin.Picture(aside.Info, icon, n);
            i.preserveAspect = true; i.enabled = icon != null;
            aside.Put(i.rectTransform, Left, y, size, size);
            return i;
        }
        a.icon = Art("Icon");
        a.shade = Art("Cooldown");
        a.shade.color = new Color(0f, 0f, 0f, 0.7f);
        a.shade.type = Image.Type.Filled;
        a.shade.fillMethod = Image.FillMethod.Radial360; a.shade.fillOrigin = (int)Image.Origin360.Top;
        a.shade.fillClockwise = false; a.shade.fillAmount = 0f;
        a.ring = BattleSkin.Picture(aside.Info, BattleSkin.White, "Under");
        a.ring.color = RingNormal;

        TextMeshProUGUI n = aside.Label(29f, Left + 88f, y, 270f, 36f);
        n.text = name;
        a.time = BattleNumber.Create(aside.Info, true, 0f, "Time");
        a.time.Set(slot == null ? $"{cycle:0.0}" : "");
        a.time.Tint = BattleSkin.TextDim;
        a.parts = new[] { a.icon.gameObject, a.shade.gameObject, a.ring.gameObject, n.gameObject, a.time.gameObject };
        aside.Put(a.ring.rectTransform, Left, y + size + 2f, size, D);
        aside.Put(a.time.Rect, Left + 88f, y + 36f, 120f, 32f);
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
        // ★ 2026-12-26 コードで描く敵は、その絵だけを写す（隠してある前の姿は出さない）
        CodeFigureView code = CodeFigureView.For(target);
        if (code != null) src.Add(code.Picture);
        else foreach (SpriteRenderer sr in target.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.GetComponentInParent<Canvas>() != null || sr.forceRenderingOff) continue;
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
        if (code != null) body = code.PictureBounds;
        mirrorCenter = body.center - target.transform.position;
        // 大きく見せる。小さい敵は 8 倍まで。コードで描く敵は、1 ドットをきっかり整数の大きさにそろえる
        mirrorScale = Mathf.Min(FigureSize / Mathf.Max(body.size.y, 0.3f), 420f / Mathf.Max(body.size.x, 0.3f), 6f * 48f);
        if (code != null) { float ppu = code.Picture.sprite.pixelsPerUnit; mirrorScale = Mathf.Max(1f, Mathf.Floor(mirrorScale / ppu)) * ppu; }
        // 足元の高さをそろえる（姿の下の方は、暗さに溶けて文字がのる）
        aside.PutEdge(figureRoot, 210f, 300f + FigureFeet - body.size.y * mirrorScale * 0.5f, 0f, 0f);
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
            r.anchoredPosition = new Vector2(d.x, d.y);
        }
    }

    // 毎フレーム変わる物：残りHP、スキルの残りのクールタイム、開く・閉じる動き
    void Refresh()
    {
        float hp = Mathf.Max(0f, target.GetCurrentHP());
        hpText.Set($"{hp:0}/{target.maxHP:0}");
        hpFill.fillAmount = target.maxHP > 0f ? hp / target.maxHP : 0f;
        UpdateMirror();

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f);
        foreach (Ability a in abilities)
        {
            if (a.slot == null || a.shade == null) continue;
            SkillBase skill = a.slot.skill;
            Color ring;
            if (skill != null && skill.IsWindingUp)
            {
                float total = Mathf.Max(0.01f, skill.WindupTotal);
                a.shade.color = new Color(1f, 0.3f, 0.2f, 0.55f);
                a.shade.fillClockwise = true;
                a.shade.fillAmount = 1f - Mathf.Clamp01(skill.WindupLeft / total);
                ring = Color.Lerp(RingReady, Color.white, 0.4f * pulse);
                a.time.Set("");
            }
            else
            {
                float ct = Mathf.Max(a.slot.GetCooldown(), 0.01f);
                float left = a.slot.readyToCast ? 0f : Mathf.Max(0f, ct - a.slot.cooldownTimer);
                a.shade.color = new Color(0f, 0f, 0f, 0.7f);
                a.shade.fillClockwise = false;
                a.shade.fillAmount = left / ct;
                bool ready = a.slot.readyToCast, soon = !ready && left <= 1.5f;
                ring = ready ? RingReady : soon ? RingSoon : RingNormal;
                if (ready || soon) ring = Color.Lerp(ring, Color.white, 0.25f * pulse);
                a.time.Set(!ready && left > 0.05f ? $"{left:0.0}" : "");
                a.time.Tint = soon ? RingSoon : (Color)BattleSkin.Text;
            }
            a.ring.color = ring;
        }
    }

    // ━━━ 組み立て（土台は BattleAside。スキルの詳細と同じ並び）━━━
    const float D = BattleSkin.Dot, FigureSize = 520f, FigureFeet = 590f;

    BattleAside aside;
    RectTransform figureRoot;
    Image hpFill;
    TextMeshProUGUI classText, nameText, linesText;
    BattleNumber hpText;
    StatusIconRow statusRow;

    void Build()
    {
        aside = BattleAside.Create(StoryUI.Ensure().Root, "EnemyTapDetail");
        aside.TextRight = LineEnd;
        // 姿は HP の線の上だけ（線が地面。飛んだり足が下りたりしても、下の文字にかからない）
        RectTransform ground = UITheme.NewRect("Ground", aside.Figure);
        aside.PutEdge(ground, 0f, -300f, BattleAside.Width, LineTop + 300f);
        ground.gameObject.AddComponent<RectMask2D>();
        figureRoot = UITheme.NewRect("Mirror", ground);

        classText = aside.Label(48f, Left, 436f, 130f, 54f, true);
        nameText = aside.Label(60f, Left, 486f, 350f, 72f, true);

        // HP：画面の端から伸びる線と、その先の数字
        RectInt line = new RectInt(0, 0, Mathf.RoundToInt(LineEnd / D) + 2, 7);
        Image back = BattleSkin.Picture(aside.Info, BattleSkin.White, "HPBack");
        back.color = new Color(0.02f, 0.03f, 0.04f, 0.75f);
        aside.PutEdge(back.rectTransform, 0f, LineTop, LineEnd, 5 * D);
        hpFill = BattleSkin.Picture(aside.Info, BattleSkin.Bar(BattleSkin.Red, line), "HP");
        hpFill.type = Image.Type.Filled; hpFill.fillMethod = Image.FillMethod.Horizontal;
        aside.PutEdge(hpFill.rectTransform, 0f, LineTop, LineEnd, 5 * D);
        Image tab = BattleSkin.Picture(aside.Info, BattleSkin.White, "HPTab");
        tab.color = BattleSkin.Red[1];
        aside.PutEdge(tab.rectTransform, LineEnd - 236f, LineTop + 5 * D, 236f, 44f);
        hpText = BattleNumber.Create(aside.Info, true, 0.5f);
        aside.PutEdge(hpText.Rect, LineEnd - 236f, LineTop + 5 * D, 236f, 44f);

        // 状態（バフ・デバフの印）
        statusRow = StatusIconRow.Create(aside.Info, 44f, 6f, true, () => target != null ? target.gameObject : null);
        aside.Put(statusRow.Rect, 176f, 442f, 230f, 44f);

        // その敵の言葉
        linesText = aside.Label(27f, Left, 0f, 400f, 112f, false, true);
        linesText.color = new Color32(206, 200, 184, 255);

        foreach (Graphic g in aside.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;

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
