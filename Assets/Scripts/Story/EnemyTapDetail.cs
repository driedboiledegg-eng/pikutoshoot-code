using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 敵のタップ詳細（docs/STORY_IMPL.md §5-2）
//
// 敵を短くタップすると、スキル選択と同じスローモーションになり、詳細が出る。
// ★ 2026-12-25 作り直し（開発者「仕切られた表示ではなく、キャラクターとその情報が自然と表示される感じ」「敵の詳細は盤面ではなく敵を見たい。画面を多く占めてよい」）
//   画面いっぱいに暗さをかぶせ（盤面はうっすら。ほかの UI は引っ込む）、奥に専用のイラスト、手前に戦闘のドットの姿を重ねる。イラストの無い敵は、ドットの姿だけを真ん中に大きく。
//   姿は HP の線を地面にして立つ。線の上に脅威・名前、下に武器・スキル・敵の言葉。枠・板・窓・× の印は無い
//   ・イラスト：Assets/Resources/BossArt/<敵の名前>.png を置くと出る
//   ・盤面が隠れるので、見ている間は時間をほぼ止める。どこを押しても閉じる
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
    const float SlowScale = 0.05f;        // 盤面が隠れるので、ほぼ止める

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
        if (root != null) Destroy(root.gameObject);
        portrait?.Dispose();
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
        Animate();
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
        root.gameObject.SetActive(true);   // 先に表示する（非表示のまま中身を作ると、文字の準備ができていない）
        root.SetAsLastSibling();
        closing = false; changed = Time.unscaledTime;
        BattleHudFade.Set(root, true);
        BuildContent();
        BuildMirror();
        Refresh();
        Animate();
    }

    void Close()
    {
        if (target == null && (root == null || !root.gameObject.activeSelf)) return;
        target = null;
        closing = true; changed = Time.unscaledTime;
        BattleHudFade.Set(root, false);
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
        classText.text = p != null ? p.enemyClass.ToString() : "";
        classText.color = Color.Lerp(accent, Color.white, 0.22f);
        // 「脅威」は、大きな文字のすぐ左
        classLabel.enabled = p != null;
        Put(classLabel.rectTransform, End - Mathf.Min(classText.GetPreferredValues(classText.text, 9999f, 9999f).x, 300f) - 176f, -184f, 160f, 50f);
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

        float step = Mathf.Min(RowStep, 4f * RowStep / Mathf.Max(1, list.Count)), y = RowTop;
        foreach ((Sprite icon, string name, EnemySkillSlot slot, float cycle) in list) { AddAbility(icon, name, slot, cycle, y, step); y += step; }
        if (hasLines) { Put(linesText.rectTransform, Left, y + 4f, End - Left, 100f); y += 110f; }
        line = Mathf.Clamp(y + 96f, 440f, 860f);
    }

    // 武器：奪うと手に入る武器の見た目で出す（敵用のデータ名は見せない）
    static (Sprite, string, EnemySkillSlot, float) WeaponEntry(WeaponData enemyWeapon)
    {
        WeaponData shown = enemyWeapon.stealResult != null ? enemyWeapon.stealResult : enemyWeapon;
        Sprite icon = shown.iconSprite != null ? shown.iconSprite : shown.weaponSprite;
        float cycle = enemyWeapon.firingDuration + enemyWeapon.postFireDuration + enemyWeapon.chargingDuration;
        return (icon, shown.weaponName, null, cycle);
    }

    // 並び（1080 幅の単位）。line＝HP の線の高さ（下から）。ほかの y は、線から下へ
    const float Left = 56f, End = 1024f, RowTop = 100f, RowStep = 146f;
    float line = 560f;   // 中身の量で決める

    // 武器・スキル 1 つ：絵、名前、右の端に秒。スキルは敵が使った時の事を 1 行。残りの待ち時間は絵の上の暗い扇。もうすぐ使う→黄、構えた→赤の下線
    void AddAbility(Sprite icon, string name, EnemySkillSlot slot, float cycle, float y, float step)
    {
        Ability a = new Ability { slot = slot };
        float size = Mathf.Min(120f, step - 16f), x = Left + 144f;
        Image Art(string n)
        {
            Image i = BattleSkin.Picture(info, icon, n);
            i.preserveAspect = true; i.enabled = icon != null;
            Put(i.rectTransform, Left, y, size, size);
            return i;
        }
        a.icon = Art("Icon");
        a.shade = Art("Cooldown");
        a.shade.color = new Color(0f, 0f, 0f, 0.7f);
        a.shade.type = Image.Type.Filled;
        a.shade.fillMethod = Image.FillMethod.Radial360; a.shade.fillOrigin = (int)Image.Origin360.Top;
        a.shade.fillClockwise = false; a.shade.fillAmount = 0f;
        a.ring = BattleSkin.Picture(info, BattleSkin.White, "Under");
        a.ring.color = RingNormal;
        Put(a.ring.rectTransform, Left, y + size + 2f, size, D);

        string use = slot != null ? WhenEnemyUses(slot.skillData.description) : "";
        TextMeshProUGUI n = Label(42f, x, y + (use == "" ? size * 0.5f - 27f : 0f), 600f, 54f);
        n.text = name;
        TextMeshProUGUI d = Label(29f, x, y + 52f, 660f, size - 46f, false, true);
        d.text = use; d.color = BattleSkin.TextDim;
        a.time = BattleNumber.Create(info, false, 1f, "Time");
        a.time.Set(slot == null ? $"{cycle:0.0}" : "");
        a.time.Tint = BattleSkin.TextDim;
        Put(a.time.Rect, End - 160f, y + size * 0.5f - 28f, 160f, 56f);
        a.parts = new[] { a.icon.gameObject, a.shade.gameObject, a.ring.gameObject, n.gameObject, d.gameObject, a.time.gameObject };
        abilities.Add(a);
    }

    // スキルの説明の「敵が使うと、…」の所
    static string WhenEnemyUses(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        text = StoryText.ItemText(text);
        int i = text.IndexOf("敵が使うと");
        if (i < 0) return "";
        text = text.Substring(i + 5).TrimStart('、', '：', ' ', '\n');
        i = text.IndexOfAny(new[] { '。', '\n' });
        return i > 0 ? text.Substring(0, i) : text;
    }

    // ━━━ 敵の姿（盤面の絵を、そのまま UI に写す。部品で動く敵も、今の形で動く）━━━
    class MirrorPart { public SpriteRenderer src; public Image dst; }
    readonly List<MirrorPart> mirror = new List<MirrorPart>();
    Vector3 mirrorCenter;
    float mirrorScale;
    CodeFigurePortrait portrait;
    Image figure;   // 立ち姿

    void BuildMirror()
    {
        foreach (MirrorPart m in mirror) if (m.dst != null) Destroy(m.dst.gameObject);
        mirror.Clear();
        portrait?.Dispose(); portrait = null;

        // 奥：専用のイラスト。線の少し下まで立たせ、足元は暗さに溶かす
        string id = EncyclopediaDatabase.GetEnemyId(target.gameObject);
        Texture2D picture = Resources.Load<Texture2D>("BossArt/" + id.Normalize());
        art.enabled = picture != null; art.texture = picture;
        float room = root.rect.height - line - 130f;   // 上は時計や切り欠きの分を空ける
        if (picture != null)
        {
            float k = Mathf.Min((room + 60f) / picture.height, 1240f / picture.width);
            art.rectTransform.sizeDelta = new Vector2(picture.width, picture.height) * k;
        }
        CodeFigureView drawn = CodeFigureView.For(target);
        figure.enabled = drawn != null;
        // イラストのある敵は左の手前（足元は線の上）、無い敵は真ん中に大きく（名前の上）
        bool alone = picture == null;
        float maxH = alone ? Mathf.Min(900f, room - 330f) : 620f, maxW = alone ? 860f : 460f;
        standAt = alone ? new Vector2(540f, line + 270f) : new Vector2(290f, line);
        glow.rectTransform.anchoredPosition = new Vector2(standAt.x, standAt.y - 60f);
        glow.rectTransform.sizeDelta = alone ? new Vector2(1240f, 1100f) : new Vector2(760f, 860f);
        Color threat = FocusPanel.ThreatColor(target.profile != null ? target.profile.enemyClass : EnemyClass.D);
        glow.color = alone ? new Color(Mathf.Lerp(0.2f, threat.r, 0.35f), Mathf.Lerp(0.42f, threat.g, 0.35f), Mathf.Lerp(0.44f, threat.b, 0.35f), 0.5f) : new Color(0.03f, 0.055f, 0.067f, 1f);
        veil.rectTransform.anchoredPosition = new Vector2(0f, line - 60f);
        if (drawn != null)
        {
            // コードで描く敵：戦いとは別の立ち姿。1 ドットをきっかり整数の大きさにそろえる
            portrait = drawn.NewPortrait();
            float dot = Mathf.Clamp(Mathf.Floor(Mathf.Min(maxH / portrait.Body.height, maxW / portrait.Body.width)), 2f, 12f);
            PlaceFigure(dot);
            return;
        }
        List<SpriteRenderer> src = new List<SpriteRenderer>();
        foreach (SpriteRenderer sr in target.GetComponentsInChildren<SpriteRenderer>(true))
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
        mirrorCenter = body.center - target.transform.position;
        mirrorScale = Mathf.Min(maxH / Mathf.Max(body.size.y, 0.3f), maxW / Mathf.Max(body.size.x, 0.3f), 12f * 48f);
        figureRoot.anchoredPosition = new Vector2(figureRoot.anchoredPosition.x, body.size.y * mirrorScale * 0.5f);
        foreach (SpriteRenderer sr in src)
        {
            Image img = UITheme.NewPanel(figureRoot, Color.white, "Part");
            img.type = Image.Type.Simple; img.raycastTarget = false;
            mirror.Add(new MirrorPart { src = sr, dst = img });
        }
        UpdateMirror();
    }

    // 足元を線にそろえ、体の真ん中を置き場所にそろえる。右（名前とイラスト）を向く
    void PlaceFigure(float dot)
    {
        figure.sprite = portrait.Sprite;
        RectTransform r = figure.rectTransform;
        r.pivot = new Vector2(CodeFigure.CenterX / (float)CodeFigure.W, (CodeFigure.H - CodeFigure.GroundY) / (float)CodeFigure.H);
        r.sizeDelta = new Vector2(CodeFigure.W, CodeFigure.H) * dot;
        r.localScale = new Vector3(-1f, 1f, 1f);
        RectInt b = portrait.Body;
        r.anchoredPosition = new Vector2((b.x + b.width * 0.5f - CodeFigure.CenterX) * dot, Mathf.Max(0, CodeFigure.H - CodeFigure.GroundY - b.y) * dot);
    }

    void UpdateMirror()
    {
        if (target == null) return;
        if (portrait != null) { portrait.Tick(Time.unscaledDeltaTime); return; }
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

    // ━━━ 開く・閉じる動き：奥のイラストは右から、手前の姿は左から、文字は遅れて ━━━
    void Animate()
    {
        if (root == null || !root.gameObject.activeSelf) return;
        float t = Time.unscaledTime - changed;
        if (closing)
        {
            group.alpha = 1f - Mathf.Clamp01(t / 0.16f);
            if (t >= 0.16f) { closing = false; root.gameObject.SetActive(false); }
            return;
        }
        float K(float from, float len) { float k = 1f - Mathf.Clamp01((t - from) / len); return 1f - k * k * k; }
        float a = K(0f, 0.2f), back = K(0.04f, 0.5f), front = K(0.08f, 0.34f), text = K(0.2f, 0.26f);
        group.alpha = a;
        // 着いた後も、イラストだけごくゆっくり動く（奥行き）
        art.rectTransform.anchoredPosition = new Vector2(ArtX + 140f * (1f - back) + 10f * Mathf.Sin(t * 0.35f), line - 60f);
        art.color = new Color(0.86f, 0.9f, 0.92f, back);
        stand.anchoredPosition = new Vector2(Mathf.Round(standAt.x - 220f * (1f - front)), standAt.y);
        infoGroup.alpha = text;
        info.anchoredPosition = new Vector2(0f, Mathf.Round(line - 28f * (1f - text)));
        hpBar.localScale = new Vector3(front, 1f, 1f);
    }

    // ━━━ 組み立て ━━━
    const float D = BattleSkin.Dot, ArtX = 690f;

    RectTransform root, stand, figureRoot, info, hpBar;
    CanvasGroup group, infoGroup;
    RawImage art;
    Image hpFill, glow, veil;
    Vector2 standAt;
    TextMeshProUGUI classText, classLabel, nameText, linesText;
    BattleNumber hpText;
    StatusIconRow statusRow;
    float changed;
    bool closing;

    // 線から下へ y（負の値は線の上）
    void Put(RectTransform r, float x, float y, float w, float h)
    {
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h);
    }

    TextMeshProUGUI Label(float size, float x, float y, float w, float h, bool heavy = false, bool wrap = false, TextAlignmentOptions align = TextAlignmentOptions.Left)
    {
        TextMeshProUGUI t = UITheme.NewTextExact(info, "", size, BattleSkin.Text, wrap ? TextAlignmentOptions.TopLeft : align, "Text");
        t.richText = true; t.raycastTarget = false;
        t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        t.enableAutoSizing = true; t.fontSizeMin = size * 0.6f; t.fontSizeMax = size;
        if (heavy) GameFonts.UseHeavy(t);
        TextOutline.Set(t, 0.24f, BattleSkin.Ink);
        Put(t.rectTransform, x, y, w, h);
        return t;
    }

    // 画面の下の真ん中から、1080 幅で数える入れ物
    RectTransform Column(string name)
    {
        RectTransform r = UITheme.NewRect(name, root);
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0f); r.pivot = new Vector2(0.5f, 0f);
        r.sizeDelta = new Vector2(1080f, 0f); r.anchoredPosition = Vector2.zero;
        return r;
    }

    static RectTransform At(RectTransform r) { r.anchorMin = r.anchorMax = Vector2.zero; r.pivot = new Vector2(0.5f, 0f); return r; }

    void Build()
    {
        root = UITheme.NewRect("EnemyTapDetail", StoryUI.Ensure().Root);
        UITheme.Stretch(root);
        group = root.gameObject.AddComponent<CanvasGroup>();

        // 盤面にかぶせる暗さ。どこを押しても閉じる
        Image shade = BattleSkin.Picture(root, BattleAside.Dither(270, 585, (u, v) => Mathf.Lerp(0.98f, 0.86f, BattleAside.Smooth((v - 0.25f) / 0.4f))), "Shade");
        UITheme.Stretch(shade.rectTransform);
        Button close = shade.gameObject.AddComponent<Button>();
        close.transition = Selectable.Transition.None;
        close.onClick.AddListener(Close);

        // 奥：専用のイラスト
        RectTransform far = Column("Far");
        art = UITheme.NewRect("Art", far).gameObject.AddComponent<RawImage>();
        At(art.rectTransform);

        // イラストの下と、名前の後ろを暗さに溶かす
        veil = BattleSkin.Picture(root, BattleAside.Dither(270, 160, (u, v) => 0.97f * (1f - BattleAside.Smooth((v - 0.12f) / 0.88f))), "Veil");
        veil.rectTransform.anchorMin = Vector2.zero; veil.rectTransform.anchorMax = new Vector2(1f, 0f); veil.rectTransform.pivot = new Vector2(0.5f, 0f);
        veil.rectTransform.sizeDelta = new Vector2(0f, 640f);

        // 手前：戦闘のドットの姿
        RectTransform near = Column("Near");
        // 姿の後ろ：イラストと混ざらないための暗がり（イラストの無い敵は、姿を浮かせる淡い光）
        glow = BattleSkin.Picture(near, BattleAside.Dither(200, 200, (u, v) => 1f - BattleAside.Smooth(Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.42f) * (v - 0.42f)) * 2.35f), true), "Glow");
        At(glow.rectTransform);
        stand = At(UITheme.NewRect("Stand", near)); stand.sizeDelta = Vector2.zero;
        figure = Figure(stand);
        figureRoot = At(UITheme.NewRect("Mirror", stand)); figureRoot.sizeDelta = Vector2.zero; figureRoot.anchoredPosition = Vector2.zero;

        info = Column("Info"); info.pivot = new Vector2(0.5f, 1f); info.sizeDelta = new Vector2(1080f, 0f);
        infoGroup = info.gameObject.AddComponent<CanvasGroup>();

        // 線の上：脅威、名前（右の端にそろえる）
        classText = Label(92f, 520f, -224f, End - 520f, 100f, true, false, TextAlignmentOptions.Right);
        classLabel = Label(36f, 0f, 0f, 160f, 50f, false, false, TextAlignmentOptions.Right);
        classLabel.text = "脅威"; classLabel.color = new Color32(198, 208, 200, 255);
        nameText = Label(82f, 460f, -124f, End - 460f, 104f, true, false, TextAlignmentOptions.Right);

        // HP：画面の左の端から伸びる線と、その先の数字
        hpBar = UITheme.NewRect("HP", info);
        Put(hpBar, -400f, 0f, 400f + End, 6 * D);   // 横に広い画面でも端まで届く
        Image back = BattleSkin.Picture(hpBar, BattleSkin.White, "Back");
        back.color = new Color(0.02f, 0.03f, 0.04f, 0.85f);
        UITheme.Stretch(back.rectTransform);
        Image lead = BattleSkin.Picture(hpBar, BattleSkin.White, "Lead");
        lead.color = BattleSkin.Red[1];
        Put(lead.rectTransform, 0f, 0f, 400f, 6 * D);
        hpFill = BattleSkin.Picture(hpBar, BattleSkin.Bar(BattleSkin.Red, new RectInt(0, 0, Mathf.RoundToInt(End / D) + 2, 8)), "Fill");
        hpFill.type = Image.Type.Filled; hpFill.fillMethod = Image.FillMethod.Horizontal;
        Put(hpFill.rectTransform, 400f, 0f, End, 6 * D);
        Image tab = BattleSkin.Picture(info, BattleSkin.White, "HPTab");
        tab.color = BattleSkin.Red[1];
        Put(tab.rectTransform, End - 248f, 6 * D, 248f, 48f);
        hpText = BattleNumber.Create(info, true, 0.5f);
        Put(hpText.Rect, End - 248f, 6 * D, 248f, 48f);

        // 状態（バフ・デバフの印）
        statusRow = StatusIconRow.Create(info, 48f, 6f, true, () => target != null ? target.gameObject : null);
        Put(statusRow.Rect, Left, 6 * D + 8f, 640f, 48f);

        // その敵の言葉
        linesText = Label(32f, Left, 0f, End - Left, 100f, false, true);
        linesText.color = new Color32(206, 200, 184, 255);

        foreach (Graphic g in root.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = g == shade;
        root.gameObject.SetActive(false);

        // 選んだ敵の足元の印（脅威の色の輪）
        GameObject markerObj = new GameObject("EnemyTapMarker");
        marker = markerObj.AddComponent<SpriteRenderer>();
        marker.sprite = MarkerSprite();
        marker.color = new Color(1f, 0.86f, 0.5f, 0.9f);
        RenderLayers.Set(marker, "Effect");
        marker.sortingOrder = 5;
        marker.enabled = false;
    }

    static Image Figure(RectTransform parent)
    {
        Image i = BattleSkin.Picture(parent, null, "Figure");
        i.rectTransform.anchorMin = i.rectTransform.anchorMax = Vector2.zero;
        i.raycastTarget = false;
        return i;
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
