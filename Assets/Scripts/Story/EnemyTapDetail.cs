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
//   スキルのボタンと反対の側（ふつうは左）を暗さに沈め、反対の端は戦いが見えたまま。ほかの UI は引っ込むが、スキルのボタンは残り、開いたまま使える（二度手間にしない）。
//   奥に専用のイラスト、手前に戦闘のドットの姿を重ね、姿は HP の線を地面にして立つ。線の上に脅威・名前、下に武器・スキル・敵の言葉。枠・板・窓・× の印は無い
//   ・イラスト：Assets/Resources/BossArt/<敵の名前>.png を置くと出る。無い敵は、ドットの姿だけを大きく
//   ・見ている間は時間をほぼ止める。詳細か盤面を押すと閉じる。別の敵を押すと、その敵に替わる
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
    const float SlowScale = 0.05f;        // 詳細を読む間に攻撃されないよう、ほぼ止める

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

        if (root == null || right != GameSettings.LeftHand) Build();   // 利き手が変わったら左右を作り直す
        target = enemy;
        BossHealthHUD.Highlight(enemy);   // ★ 脅威B以上は上の板も光らせる
        SlowMotion.Request(this, SlowScale);
        root.gameObject.SetActive(true);   // 先に表示する（非表示のまま中身を作ると、文字の準備ができていない）
        SkillHandLayout.PutBehind(root);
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
        PutEdge(classLabel.rectTransform, right ? End - 160f : End - Mathf.Min(classText.GetPreferredValues(classText.text, 9999f, 9999f).x, 300f) - 136f, -168f, right ? 160f : 120f, 50f);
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

        float size = list.Count > 5 ? 80f : 104f, y = RowTop;
        foreach ((Sprite icon, string name, EnemySkillSlot slot, float cycle) in list) y += AddAbility(icon, name, slot, cycle, y, size, list.Count <= 3);
        if (hasLines)
        {
            float h = linesText.GetPreferredValues(linesText.text, ColumnEnd - Left, 9999f).y;
            Put(linesText.rectTransform, Left, y + 4f, ColumnEnd - Left, h + 6f); y += h + 14f;
        }
        // 名前と HP の数字が、スキルのボタンの上に来る高さから
        SkillHandLayout hand = SkillHandLayout.Current;
        line = Mathf.Clamp(y + 32f, hand != null && hand.Count > 5 ? 720f : 530f, 900f);
    }

    // 武器：奪うと手に入る武器の見た目で出す（敵用のデータ名は見せない）
    static (Sprite, string, EnemySkillSlot, float) WeaponEntry(WeaponData enemyWeapon)
    {
        WeaponData shown = enemyWeapon.stealResult != null ? enemyWeapon.stealResult : enemyWeapon;
        Sprite icon = shown.iconSprite != null ? shown.iconSprite : shown.weaponSprite;
        float cycle = enemyWeapon.firingDuration + enemyWeapon.postFireDuration + enemyWeapon.chargingDuration;
        return (icon, shown.weaponName, null, cycle);
    }

    // 並び（出る側の端から、1080 幅の単位）。line＝HP の線の高さ（下から）。ほかの y は、線から下へ
    //   線の下は、スキルのボタン（反対の端から 606 まで）にかからない細い列
    const float Left = 40f, ColumnEnd = 462f, End = 800f, RowTop = 88f;
    float line = 560f;   // 中身の量で決める

    // 武器・スキル 1 つ：絵、名前、その下に秒。スキルは敵が使った時の事を下に短く。残りの待ち時間は絵の上の暗い扇。もうすぐ使う→黄、構えた→赤の下線
    float AddAbility(Sprite icon, string name, EnemySkillSlot slot, float cycle, float y, float size, bool talk)
    {
        Ability a = new Ability { slot = slot };
        float x = Left + size + 18f;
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

        TextMeshProUGUI n = Label(38f, x, y, ColumnEnd - x, size * 0.48f);
        n.text = name;
        a.time = BattleNumber.Create(info, false, 0f, "Time");
        a.time.Set(slot == null ? $"{cycle:0.0}" : "");
        a.time.Tint = BattleSkin.TextDim;
        Put(a.time.Rect, x, y + size * 0.48f, 200f, size * 0.52f);

        string use = talk && slot != null ? WhenEnemyUses(slot.skillData.description) : "";
        TextMeshProUGUI d = Label(26f, Left, y + size + 10f, ColumnEnd - Left, 40f, false, true);
        d.enableAutoSizing = false; d.fontSize = 26f; d.lineSpacing = -10f;
        d.text = use; d.color = new Color32(172, 188, 180, 255);
        float h = use == "" ? 0f : d.GetPreferredValues(use, ColumnEnd - Left, 9999f).y;
        Put(d.rectTransform, Left, y + size + 10f, ColumnEnd - Left, h + 6f);

        a.parts = new[] { a.icon.gameObject, a.shade.gameObject, a.ring.gameObject, n.gameObject, d.gameObject, a.time.gameObject };
        abilities.Add(a);
        return size + 14f + (h > 0f ? h + 12f : 0f);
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
            float k = Mathf.Min(Mathf.Min(room, 1240f) / picture.height, 900f / picture.width);
            art.rectTransform.sizeDelta = new Vector2(picture.width, picture.height) * k;
        }
        CodeFigureView drawn = CodeFigureView.For(target);
        figure.enabled = drawn != null;
        // 足元は線の上。イラストのある敵は、その手前に。無い敵は大きく
        bool alone = picture == null;
        float maxH = alone ? 640f : 500f, maxW = alone ? 500f : 400f;
        standAt = new Vector2(Flip(alone ? 280f : 226f), line);
        glow.enabled = !alone;   // イラストと混ざらないための暗がり
        glow.rectTransform.anchoredPosition = new Vector2(standAt.x, standAt.y - 60f);
        glow.rectTransform.sizeDelta = new Vector2(700f, 760f);
        shade.sprite = alone ? ShadeLow : ShadeHigh;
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
        float to = right ? 1f : -1f;   // 絵は左向き。画面の内側を向かせる
        r.localScale = new Vector3(to, 1f, 1f);
        RectInt b = portrait.Body;
        r.anchoredPosition = new Vector2(-to * (b.x + b.width * 0.5f - CodeFigure.CenterX) * dot, Mathf.Max(0, CodeFigure.H - CodeFigure.GroundY - b.y) * dot);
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

    // ━━━ 開く・閉じる動き：端から流れ込む。奥のイラスト、手前の姿、文字の順 ━━━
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
        art.rectTransform.anchoredPosition = new Vector2(Flip(ArtX - 160f * (1f - back)) + 8f * Mathf.Sin(t * 0.35f), line - 60f);
        art.color = new Color(0.86f, 0.9f, 0.92f, back);
        stand.anchoredPosition = new Vector2(Mathf.Round(standAt.x - (right ? -1f : 1f) * 260f * (1f - front)), standAt.y);
        infoGroup.alpha = text;
        info.anchoredPosition = new Vector2(0f, Mathf.Round(line - 28f * (1f - text)));
        hpBar.localScale = new Vector3(front, 1f, 1f);
    }

    // ━━━ 組み立て ━━━
    const float D = BattleSkin.Dot, ArtX = 420f, Wide = 1080f;

    RectTransform root, stand, figureRoot, info, hpBar;
    CanvasGroup group, infoGroup;
    RawImage art;
    Image hpFill, glow, veil, shade;
    bool right;   // 右の端に出ている（利き手：左）
    float Flip(float x) => right ? Wide - x : x;
    Vector2 standAt;
    TextMeshProUGUI classText, classLabel, nameText, linesText;
    BattleNumber hpText;
    StatusIconRow statusRow;
    float changed;
    bool closing;

    // 線から下へ y（負の値は線の上）。右の端に出る時、Put は並びを変えずに寄せ、PutEdge は左右を入れ替える
    void Put(RectTransform r, float x, float y, float w, float h) => Place(r, right ? x + Wide - Left - ColumnEnd : x, y, w, h);
    void PutEdge(RectTransform r, float x, float y, float w, float h) => Place(r, right ? Wide - x - w : x, y, w, h);
    static void Place(RectTransform r, float x, float y, float w, float h)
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

    // 出る側の端にそろえた、1080 幅で数える入れ物
    RectTransform Column(string name)
    {
        RectTransform r = UITheme.NewRect(name, root);
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(right ? 1f : 0f, 0f);
        r.sizeDelta = new Vector2(Wide, 0f); r.anchoredPosition = Vector2.zero;
        return r;
    }

    // 暗さ：出る側の端が濃く、反対の端は戦いが見える。High＝イラストのある敵、Low＝無い敵（上は早く明ける）
    static Sprite shadeHigh, shadeLow, veilSprite;
    static Sprite ShadeHigh => shadeHigh != null ? shadeHigh : (shadeHigh = Shade(0.62f, 0.34f));
    static Sprite ShadeLow => shadeLow != null ? shadeLow : (shadeLow = Shade(0.4f, 0.26f));
    static Sprite Shade(float from, float fade) => BattleAside.Dither(270, 585, (u, v) =>
        Mathf.Lerp(0.3f, 0.94f, (1f - BattleAside.Smooth((u - 0.4f) / 0.5f)) * (1f - BattleAside.Smooth((v - from) / fade))));

    static RectTransform At(RectTransform r) { r.anchorMin = r.anchorMax = Vector2.zero; r.pivot = new Vector2(0.5f, 0f); return r; }

    void Build()
    {
        if (root != null) Destroy(root.gameObject);
        abilities.Clear(); mirror.Clear(); portrait?.Dispose(); portrait = null;
        right = GameSettings.LeftHand;
        // スキルのボタンと同じ層の、すぐ後ろに置く
        root = UITheme.NewRect("EnemyTapDetail", SkillHandLayout.Layer != null ? SkillHandLayout.Layer : StoryUI.Ensure().Root);
        UITheme.Stretch(root);
        group = root.gameObject.AddComponent<CanvasGroup>();
        BattleHudFade.Keep(group);

        shade = BattleSkin.Picture(root, ShadeHigh, "Shade");
        UITheme.Stretch(shade.rectTransform);

        // 奥：専用のイラスト
        RectTransform far = Column("Far");
        art = UITheme.NewRect("Art", far).gameObject.AddComponent<RawImage>();
        At(art.rectTransform);

        // イラストの下と、名前の後ろを暗さに溶かす
        if (veilSprite == null) veilSprite = BattleAside.Dither(270, 140, (u, v) => 0.97f * (1f - BattleAside.Smooth((v - 0.14f) / 0.86f)) * (1f - BattleAside.Smooth((u - 0.6f) / 0.36f)));
        veil = BattleSkin.Picture(root, veilSprite, "Veil");
        veil.rectTransform.anchorMin = Vector2.zero; veil.rectTransform.anchorMax = new Vector2(1f, 0f); veil.rectTransform.pivot = new Vector2(0.5f, 0f);
        veil.rectTransform.sizeDelta = new Vector2(0f, 560f);
        shade.rectTransform.localScale = veil.rectTransform.localScale = new Vector3(right ? -1f : 1f, 1f, 1f);

        // 手前：戦闘のドットの姿
        RectTransform near = Column("Near");
        glow = BattleSkin.Picture(near, BattleAside.Dither(200, 200, (u, v) => 1f - BattleAside.Smooth(Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.42f) * (v - 0.42f)) * 2.35f)), "Glow");
        At(glow.rectTransform);
        stand = At(UITheme.NewRect("Stand", near)); stand.sizeDelta = Vector2.zero;
        figure = Figure(stand);
        figureRoot = At(UITheme.NewRect("Mirror", stand)); figureRoot.sizeDelta = Vector2.zero; figureRoot.anchoredPosition = Vector2.zero;

        info = Column("Info"); info.pivot = new Vector2(right ? 1f : 0f, 1f);
        infoGroup = info.gameObject.AddComponent<CanvasGroup>();

        // 線の上：脅威、名前（線の先にそろえる）
        TextAlignmentOptions tip = right ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
        classText = Label(84f, 0f, 0f, 300f, 96f, true, false, tip);
        PutEdge(classText.rectTransform, right ? End - 260f - 92f : End - 300f, -204f, right ? 260f : 300f, 96f);
        classLabel = Label(34f, 0f, 0f, 160f, 50f, false, false, tip);
        classLabel.text = "脅威"; classLabel.color = new Color32(198, 208, 200, 255);
        nameText = Label(72f, 0f, 0f, 400f, 96f, true, false, tip);
        PutEdge(nameText.rectTransform, End - 400f, -110f, 400f, 96f);

        // HP：画面の左の端から伸びる線と、その先の数字
        hpBar = UITheme.NewRect("HP", info);
        PutEdge(hpBar, 0f, 0f, End, 6 * D);
        if (right) { hpBar.pivot = Vector2.one; hpBar.anchoredPosition = new Vector2(Wide, 0f); }   // 端から伸びる
        Image back = BattleSkin.Picture(hpBar, BattleSkin.White, "Back");
        back.color = new Color(0.02f, 0.03f, 0.04f, 0.85f);
        UITheme.Stretch(back.rectTransform);
        hpFill = BattleSkin.Picture(hpBar, BattleSkin.Bar(BattleSkin.Red, new RectInt(0, 0, Mathf.RoundToInt(End / D) + 2, 8)), "Fill");
        hpFill.type = Image.Type.Filled; hpFill.fillMethod = Image.FillMethod.Horizontal;
        hpFill.fillOrigin = right ? 1 : 0;
        UITheme.Stretch(hpFill.rectTransform);
        Image tab = BattleSkin.Picture(info, BattleSkin.White, "HPTab");
        tab.color = BattleSkin.Red[1];
        PutEdge(tab.rectTransform, End - 248f, 6 * D, 248f, 48f);
        hpText = BattleNumber.Create(info, true, 0.5f);
        PutEdge(hpText.Rect, End - 248f, 6 * D, 248f, 48f);

        // 状態（バフ・デバフの印）
        statusRow = StatusIconRow.Create(info, 48f, 6f, true, () => target != null ? target.gameObject : null);
        Put(statusRow.Rect, Left, 6 * D + 8f, 480f, 48f);

        // その敵の言葉
        linesText = Label(28f, Left, 0f, ColumnEnd - Left, 100f, false, true);
        linesText.enableAutoSizing = false; linesText.fontSize = 28f;
        linesText.color = new Color32(206, 200, 184, 255);

        foreach (Graphic g in root.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        // 詳細の上を押したら閉じる（後ろの敵を押したことにしない）。ほかの所は盤面のまま
        Image hit = UITheme.NewRect("Hit", info).gameObject.AddComponent<Image>();
        hit.color = Color.clear;
        PutEdge(hit.rectTransform, 0f, -560f, 520f, 1500f);
        Button close = hit.gameObject.AddComponent<Button>();
        close.transition = Selectable.Transition.None;
        close.onClick.AddListener(Close);
        root.gameObject.SetActive(false);

        // 選んだ敵の足元の印（脅威の色の輪）
        if (marker != null) return;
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
