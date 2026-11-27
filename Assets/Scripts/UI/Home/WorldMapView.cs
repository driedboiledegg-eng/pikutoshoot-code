using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 世界地図（12大陸から挑戦する大陸を選ぶ画面）
//
// ステージ選択画面の「世界地図」ボタンから開く。
//   ・世界地図を引き気味に拡大して表示し、選んでいる大陸が中央に来るよう地図ごと動く
//     （ステージ選択の地図と同じ見せ方）。大陸とその周りの大陸が見える程度の広さ
//   ・カーソル（光る輪と▼）が、選んでいる大陸の上にある。大陸を切り替えると、
//     地図とカーソルが一緒になめらかに移動する
//   ・切り替えは左右の矢印、または地図上の大陸を直接タップ
//   ・未解放の大陸は暗く覆い、カーソルも移動できない
//   ・決定すると、その大陸へズームインしてから、その大陸のステージ選択へ戻る
// 画面はすべてコードで組み立てる（シーンの編集は不要）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class WorldMapView : MonoBehaviour
{
    const string WorldMapResource = "Map/WorldMap";

    // ─── 見せ方の調整 ───
    // 画面に映す地図の横幅（地図全体に対する割合）。小さいほど拡大、大きいほど引き気味
    //   ★ 2026-11-13 0.5→0.38：縦の画面で地図（正方形）の上下がほとんど余らず、上下に動かせなかった
    public static float VisibleWidthFraction = 0.38f;
    public static float MoveDuration = 0.45f;
    public static float ZoomInDuration = 0.5f;

    List<ContinentData> continents;
    System.Action<int> onDecide;
    int selected;

    RectTransform root;
    RectTransform viewport;
    RectTransform content;
    RectTransform cursor;
    RectTransform cursorArrow;
    Image cursorRing;
    TextMeshProUGUI nameText;
    TextMeshProUGUI statusText;
    Button decideButton;
    RectTransform nextRect;

    // ★ 2026-11-15 世界地図の案内（FeatureGuide）が使う：今選んでいる大陸、「＞」と「この大陸へ」の場所、右に行ける大陸があるか
    public int Selected => selected;
    public RectTransform NextButton => nextRect;
    public RectTransform DecideButton => decideButton != null ? (RectTransform)decideButton.transform : null;
    public bool HasNext
    {
        get
        {
            for (int i = selected + 1; i < continents.Count; i++)
                if (ContinentData.IsUnlocked(continents, i)) return true;
            return false;
        }
    }
    Image fade;
    Coroutine moveCoroutine;
    WorldMapDrag drag;
    Vector2 cursorGoal;      // ★ 2026-11-13 輪の行き先（移動が途中で止まった時に、ここへ飛ばす）
    float cursorGoalSize;
    bool busy;

    // ━━━ 開く ━━━
    //   canvasRoot：画面全体を覆うために使うキャンバス
    //   onDecide：大陸を決定した時に、その大陸の番号（一覧の位置）を受け取る
    public static WorldMapView Open(Transform canvasRoot, List<ContinentData> continents,
                                    int currentIndex, System.Action<int> onDecide)
    {
        RectTransform rt = UITheme.NewRect("WorldMapView", canvasRoot);
        UITheme.Stretch(rt);
        rt.SetAsLastSibling();

        WorldMapView view = rt.gameObject.AddComponent<WorldMapView>();
        view.continents = continents;
        view.onDecide = onDecide;
        view.selected = Mathf.Clamp(currentIndex, 0, Mathf.Max(0, continents.Count - 1));
        view.Build();
        view.StartCoroutine(view.FadeIn());
        return view;
    }

    // ━━━ 組み立て ━━━
    void Build()
    {
        root = (RectTransform)transform;
        Plain(UITheme.MakePanel(gameObject, UITheme.Background));

        // 地図の窓（画面全体）と、その中で動く地図
        viewport = UITheme.NewRect("Viewport", root);
        UITheme.Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();

        content = UITheme.NewRect("WorldMap", viewport);
        content.anchorMin = content.anchorMax = new Vector2(0.5f, 0.5f);
        content.pivot = new Vector2(0.5f, 0.5f);
        Image map = content.gameObject.AddComponent<Image>();
        map.sprite = Resources.Load<Sprite>(WorldMapResource);
        map.preserveAspect = true;
        if (map.sprite == null)
            Debug.LogWarning($"WorldMapView：Resources/{WorldMapResource} が見つかりません");

        // ★ 地図のタップで大陸を選ぶ
        MapTapCatcher catcher = content.gameObject.AddComponent<MapTapCatcher>();
        catcher.onTap = OnMapTapped;
        // ★ 2026-11-02 大陸の地図と同じように、指で動かせる（滑ってから止まる）
        drag = content.gameObject.AddComponent<WorldMapDrag>();
        drag.onDrag = DragContent;
        drag.onBegin = OnDragBegan;

        Canvas.ForceUpdateCanvases();
        LayoutMap(map.sprite);

        CreateLockOverlays();
        CreateCursor();
        CreateNameTags();
        CreateHud();

        Select(selected, animate: false);
    }

    // 地図の大きさ：横幅の VisibleWidthFraction だけが画面に映る大きさ。
    // ただし画面の縦を埋めきれない時は、縦に合わせる（地図の外が見えないように）
    void LayoutMap(Sprite sprite)
    {
        Vector2 view = viewport.rect.size;
        float aspect = sprite != null ? sprite.rect.width / sprite.rect.height : 1f;
        float width = Mathf.Max(view.x / Mathf.Max(VisibleWidthFraction, 0.05f), view.y * aspect);
        content.sizeDelta = new Vector2(width, width / aspect);
    }

    // 地図上の割合（左下0,0〜右上1,1）→ 地図の中心からの位置
    Vector2 MapToLocal(Vector2 normalized)
    {
        Vector2 size = content.rect.size;
        return new Vector2((normalized.x - 0.5f) * size.x, (normalized.y - 0.5f) * size.y);
    }

    // ─── 未解放の大陸を暗く覆う ───
    void CreateLockOverlays()
    {
        for (int i = 0; i < continents.Count; i++)
        {
            ContinentData c = continents[i];
            if (c == null || ContinentData.IsUnlocked(continents, i)) continue;

            RectTransform rt = UITheme.NewRect("Locked_" + c.continentNumber, content);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = MapToLocal(c.worldMapPosition);
            float d = c.worldMapRadius * content.rect.width * 2f;
            rt.sizeDelta = new Vector2(d, d);

            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = GeneratedSprites.Circle;
            img.color = new Color(0.03f, 0.02f, 0.06f, 0.6f);
            img.raycastTarget = false;

            // ★ 2026-11-26 「未解放」の字は無くした（暗い丸と、灰色の名札で見せる）
        }
    }

    // ─── ★ 2026-11-01 大陸の名札：地図の上の、それぞれの大陸の下側に名前（未解放は「？？？」）。選んでいる大陸は金色 ───
    readonly List<(Image back, TextMeshProUGUI text)> nameTags = new List<(Image, TextMeshProUGUI)>();

    void CreateNameTags()
    {
        nameTags.Clear();
        for (int i = 0; i < continents.Count; i++)
        {
            ContinentData c = continents[i];
            if (c == null) { nameTags.Add((null, null)); continue; }
            bool open = ContinentData.IsUnlocked(continents, i);
            float r = c.worldMapRadius * content.rect.width;
            Image back = UITheme.NewPanel(content, new Color(0.1f, 0.07f, 0.05f, 0.82f), "NameTag_" + c.continentNumber);
            back.sprite = GeneratedSprites.RoundedRect; back.type = Image.Type.Sliced;
            back.raycastTarget = false;
            RectTransform rt = back.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = MapToLocal(c.worldMapPosition) + new Vector2(0f, -r * 0.55f);
            // ★ 2026-11-26 n章・n/12。済＝薄い、挑戦中＝赤い枠、まだ＝灰色で番号だけ
            string label = open ? $"{c.continentNumber}章　{c.continentName}　{Cleared(c)}/{c.stages.Count}" : $"{c.continentNumber}章";
            if (open && !c.IsCleared && c.stages.Count > 0)
                HomeKit.Outline(rt, new Color(0.86f, 0.2f, 0.16f), "Now", true).raycastTarget = false;
            TextMeshProUGUI t = UITheme.NewText(rt, label, 30f, TagText(i), TextAlignmentOptions.Center, "Name");
            t.fontStyle = FontStyles.Bold;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.raycastTarget = false;
            float w = t.GetPreferredValues(label).x + 36f;
            rt.sizeDelta = new Vector2(w, 52f);
            UITheme.Stretch(t.rectTransform);
            nameTags.Add((back, t));
        }
    }

    void HighlightTag(int index)
    {
        for (int i = 0; i < nameTags.Count; i++)
        {
            var (back, text) = nameTags[i];
            if (back == null) continue;
            bool on = i == index;
            back.color = on ? new Color(0.86f, 0.62f, 0.18f, 0.95f) : new Color(0.1f, 0.07f, 0.05f, 0.82f);
            text.color = on ? new Color(0.2f, 0.12f, 0.04f) : TagText(i);
            back.transform.localScale = on ? Vector3.one * 1.12f : Vector3.one;
            if (on) back.transform.SetAsLastSibling();
        }
    }

    // ─── カーソル：金色に光る輪と、その上で上下に揺れる▼ ───
    void CreateCursor()
    {
        cursor = UITheme.NewRect("Cursor", content);
        cursor.anchorMin = cursor.anchorMax = new Vector2(0.5f, 0.5f);

        cursorRing = cursor.gameObject.AddComponent<Image>();
        cursorRing.sprite = RingSprite();
        cursorRing.color = UITheme.Gold;
        cursorRing.raycastTarget = false;

        // ▼はフォントに無い記号なので、三角形の画像で描く
        cursorArrow = UITheme.NewRect("CursorArrow", cursor);
        cursorArrow.anchorMin = cursorArrow.anchorMax = new Vector2(0.5f, 1f);
        cursorArrow.sizeDelta = new Vector2(64f, 52f);
        Image arrow = cursorArrow.gameObject.AddComponent<Image>();
        arrow.sprite = TriangleSprite();
        arrow.color = UITheme.Gold;
        arrow.raycastTarget = false;
    }

    // ─── 画面の上下の表示・ボタン ───
    //   ★ 2026-11-01 見やすく：上の見出しは明るい字に縁取り。下は紙の札に、大陸名（濃い字）・状態の札・ステージの進み具合
    // 名札の字の色：まだ＝灰色、済＝薄い、挑戦中＝明るい
    Color TagText(int i)
    {
        if (!ContinentData.IsUnlocked(continents, i)) return new Color(0.65f, 0.6f, 0.55f);
        ContinentData c = continents[i];
        return c != null && c.IsCleared ? new Color(0.96f, 0.92f, 0.84f, 0.6f) : UITheme.LightText;
    }

    static int Cleared(ContinentData c)
    {
        int n = 0;
        if (c != null && c.stages != null)
            foreach (StageData st in c.stages) if (st != null && StageProgress.IsCleared(st)) n++;
        return n;
    }

    void CreateHud()
    {
        // 上：見出しと戻るボタン
        // 上下のパネルはタップを受け止める（パネルの上を押しても地図のタップにならないように）
        Image top = Plain(UITheme.NewPanel(root, new Color(0.06f, 0.04f, 0.03f, 0.78f), "TopBar", raycast: true));
        UITheme.PlaceTopStretch(top.rectTransform, 0f, 0f, 120f);
        TextMeshProUGUI title = UITheme.NewText(top.rectTransform, "世界", 46f, UITheme.LightText,
            TextAlignmentOptions.Center, "Title");
        title.fontStyle = FontStyles.Bold;
        TextOutline.Set(title, 0.25f, new Color32(10, 6, 4, 255));
        UITheme.Stretch(title.rectTransform);

        Button back = NewButton(top.rectTransform, "戻る", UITheme.PanelRaised, UITheme.Text, 30f);
        UITheme.PlaceTopLeft((RectTransform)back.transform, 20f, 20f, 150f, 80f);
        back.onClick.AddListener(() => { if (!busy) StartCoroutine(Close(null)); });

        // 下：紙の札（大陸名・状態・進み具合・左右・決定）
        Image bottom = Plain(UITheme.NewPanel(root, new Color(0.06f, 0.04f, 0.03f, 0.85f), "BottomBar", raycast: true));
        UITheme.PlaceBottomStretch(bottom.rectTransform, 0f, 0f, 360f);
        RectTransform b = bottom.rectTransform;
        Image paper = DetailKit.Tile(b, DetailKit.TileStyle.Parchment, "Paper");
        paper.raycastTarget = false;
        UITheme.Stretch(paper.rectTransform, 150f, 168f, 150f, 18f);
        RectTransform pr = paper.rectTransform;

        nameText = UITheme.NewText(pr, "", 44f, DetailKit.Ink, TextAlignmentOptions.Center, "ContinentName");
        nameText.fontStyle = FontStyles.Bold;
        nameText.enableAutoSizing = true; nameText.fontSizeMin = 26f; nameText.fontSizeMax = 44f;
        nameText.textWrappingMode = TextWrappingModes.NoWrap;
        UITheme.PlaceTopStretch(nameText.rectTransform, 20f, 10f, 64f);

        statusText = UITheme.NewText(pr, "", 40f, DetailKit.Sub, TextAlignmentOptions.Center, "Status");
        statusText.richText = true;
        statusText.enableAutoSizing = true; statusText.fontSizeMin = 18f; statusText.fontSizeMax = 40f;
        UITheme.PlaceTopStretch(statusText.rectTransform, 20f, 80f, 70f);

        // ◀▶はフォントに無い記号なので、全角の＜＞を使う
        Button left = NewButton(b, "＜", UITheme.PanelRaised, UITheme.Text, 48f);
        RectTransform lr = (RectTransform)left.transform;
        lr.anchorMin = lr.anchorMax = new Vector2(0f, 1f);
        lr.pivot = new Vector2(0f, 1f);
        lr.anchoredPosition = new Vector2(24f, -40f);
        lr.sizeDelta = new Vector2(110f, 110f);
        left.onClick.AddListener(() => Step(-1));

        Button right = NewButton(b, "＞", UITheme.PanelRaised, UITheme.Text, 48f);
        RectTransform rr = (RectTransform)right.transform;
        rr.anchorMin = rr.anchorMax = new Vector2(1f, 1f);
        rr.pivot = new Vector2(1f, 1f);
        rr.anchoredPosition = new Vector2(-24f, -40f);
        rr.sizeDelta = new Vector2(110f, 110f);
        right.onClick.AddListener(() => Step(1));
        nextRect = rr;

        decideButton = NewButton(b, "この大陸へ", UITheme.Accent, UITheme.LightText, 40f);
        RectTransform dr = (RectTransform)decideButton.transform;
        dr.anchorMin = dr.anchorMax = new Vector2(0.5f, 0f);
        dr.pivot = new Vector2(0.5f, 0f);
        dr.anchoredPosition = new Vector2(0f, 36f);
        dr.sizeDelta = new Vector2(460f, 110f);
        decideButton.onClick.AddListener(() => { if (!busy) StartCoroutine(Decide()); });

        // 画面全体を覆う暗転（開く・閉じる・決定の演出用）
        fade = Plain(UITheme.NewPanel(root, Color.black, "Fade"));
        UITheme.Stretch(fade.rectTransform);
        fade.raycastTarget = false;
    }

    // 角丸ではなく、画面の端まで四角く塗る（四隅に丸い欠けが出ないように）
    static Image Plain(Image img)
    {
        img.sprite = null;
        img.type = Image.Type.Simple;
        return img;
    }

    Button NewButton(Transform parent, string label, Color bg, Color fg, float size)
    {
        RectTransform rt = UITheme.NewRect("Button_" + label, parent);
        rt.gameObject.AddComponent<Image>();
        Button button = rt.gameObject.AddComponent<Button>();
        TextMeshProUGUI text = UITheme.NewText(rt, label, size, fg, TextAlignmentOptions.Center);
        UITheme.Stretch(text.rectTransform);
        UITheme.StyleButton(button, bg, fg, size, label);
        return button;
    }

    void Update()
    {
        if (cursor == null) return;

        // カーソルの輪がゆっくり脈打ち、▼が上下に揺れる
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f);
        Color c = UITheme.Gold;
        c.a = Mathf.Lerp(0.55f, 1f, pulse);
        cursorRing.color = c;
        cursorArrow.anchoredPosition = new Vector2(0f, 40f + Mathf.Sin(Time.unscaledTime * 4f) * 10f);
    }

    // ━━━ 大陸の選択 ━━━
    // 左右の矢印：その向きで一番近い「解放済み」の大陸へ。無ければ動かない
    void Step(int direction)
    {
        if (busy) return;
        for (int i = selected + direction; i >= 0 && i < continents.Count; i += direction)
        {
            if (ContinentData.IsUnlocked(continents, i))
            {
                Select(i, animate: true);
                return;
            }
        }
    }

    // 地図のタップ：タップした場所を含む大陸（解放済みのみ）を選ぶ
    void OnMapTapped(Vector2 localPoint)
    {
        if (busy) return;

        int best = -1;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < continents.Count; i++)
        {
            ContinentData c = continents[i];
            if (c == null) continue;

            float radius = Mathf.Max(c.worldMapRadius * content.rect.width * 1.2f, 180f);   // ★ 2026-11-13 小さな大陸も押しやすく
            float distance = Vector2.Distance(localPoint, MapToLocal(c.worldMapPosition));
            if (distance <= radius && distance < bestDistance)
            {
                bestDistance = distance;
                best = i;
            }
        }

        if (best < 0) return;
        if (!ContinentData.IsUnlocked(continents, best))
        {
            // 未解放の大陸はカーソルが移動できない
            StartCoroutine(FlashTag(best));   // ★ 2026-11-26 文は出さず、名札を赤く光らせる
            return;
        }
        if (best == selected)
        {
            StartCoroutine(Decide());   // 選択中の大陸をもう一度タップしたら決定
            return;
        }
        Select(best, animate: true);
    }

    void Select(int index, bool animate)
    {
        if (continents.Count == 0) return;
        selected = index;
        ContinentData c = continents[index];

        nameText.text = $"{c.continentNumber}章　{c.continentName}";
        statusText.color = DetailKit.Sub;
        statusText.text = StatusLine(c);
        HighlightTag(index);
        decideButton.interactable = c.stages.Count > 0;

        Vector2 cursorTarget = MapToLocal(c.worldMapPosition);
        float d = c.worldMapRadius * content.rect.width * 2f;
        Vector2 contentTarget = ClampContent(-cursorTarget);
        cursorGoal = cursorTarget; cursorGoalSize = d;
        if (drag != null) drag.Stop();   // ★ 2026-11-13 指を離した後の滑りを止める（滑りが輪の移動を毎フレーム止めていた）

        if (moveCoroutine != null) StopCoroutine(moveCoroutine);
        if (animate)
        {
            moveCoroutine = StartCoroutine(MoveTo(contentTarget, cursorTarget, d));
        }
        else
        {
            content.anchoredPosition = contentTarget;
            cursor.anchoredPosition = cursorTarget;
            cursor.sizeDelta = new Vector2(d, d);
        }
    }

    // 状態の行：ステージ n/12 だけ（2026-11-26。済＝落ち着いた色、挑戦中＝赤。文は出さない）
    static string StatusLine(ContinentData c)
    {
        if (c.stages == null || c.stages.Count == 0) return "";
        string color = c.IsCleared ? "#6A5C4A" : "#B3261A";
        return $"<color={color}><b>{Cleared(c)}/{c.stages.Count}</b></color>";
    }

    // 地図の外（端の背景）が見えないよう、動かせる範囲を制限する
    Vector2 ClampContent(Vector2 position)
    {
        Vector2 max = Vector2.Max((content.rect.size - viewport.rect.size) * 0.5f, Vector2.zero);
        // 下の操作パネルぶん、大陸を少し上に寄せる
        position.y += 130f;
        return new Vector2(Mathf.Clamp(position.x, -max.x, max.x), Mathf.Clamp(position.y, -max.y, max.y));
    }

    // ★ 2026-11-02 指で地図を動かす（WorldMapDrag から）。自動で動かしている途中なら止める
    void DragContent(Vector2 delta)
    {
        if (busy || content == null) return;
        Vector2 max = Vector2.Max((content.rect.size - viewport.rect.size) * 0.5f, Vector2.zero);
        Vector2 p = content.anchoredPosition + delta;
        content.anchoredPosition = new Vector2(Mathf.Clamp(p.x, -max.x, max.x), Mathf.Clamp(p.y, -max.y, max.y));
    }

    // ★ 2026-11-13 指で動かし始めた時：自動の移動は止め、輪だけは行き先へ飛ばす（輪が途中で置き去りにならないように）
    void OnDragBegan()
    {
        if (busy || moveCoroutine == null) return;
        StopCoroutine(moveCoroutine); moveCoroutine = null;
        cursor.anchoredPosition = cursorGoal;
        cursor.sizeDelta = new Vector2(cursorGoalSize, cursorGoalSize);
    }

    // 地図とカーソルを一緒に、なめらかに動かす
    IEnumerator MoveTo(Vector2 contentTarget, Vector2 cursorTarget, float cursorSize)
    {
        Vector2 contentStart = content.anchoredPosition;
        Vector2 cursorStart = cursor.anchoredPosition;
        Vector2 sizeStart = cursor.sizeDelta;
        float t = 0f;
        while (t < MoveDuration)
        {
            t += Time.unscaledDeltaTime;
            float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / MoveDuration), 3f);   // ease-out
            content.anchoredPosition = Vector2.Lerp(contentStart, contentTarget, e);
            cursor.anchoredPosition = Vector2.Lerp(cursorStart, cursorTarget, e);
            cursor.sizeDelta = Vector2.Lerp(sizeStart, new Vector2(cursorSize, cursorSize), e);
            yield return null;
        }
        content.anchoredPosition = contentTarget;
        cursor.anchoredPosition = cursorTarget;
        cursor.sizeDelta = new Vector2(cursorSize, cursorSize);
    }

    IEnumerator FlashTag(int index)
    {
        if (index < 0 || index >= nameTags.Count || nameTags[index].text == null) yield break;
        TextMeshProUGUI text = nameTags[index].text;
        text.color = UITheme.Danger;
        yield return new WaitForSecondsRealtime(0.5f);
        if (text != null) text.color = index == selected ? new Color(0.2f, 0.12f, 0.04f) : TagText(index);
    }

    // ━━━ 決定：その大陸へズームインしながら暗転し、ステージ選択へ戻る ━━━
    IEnumerator Decide()
    {
        if (busy || continents[selected].stages.Count == 0) yield break;
        busy = true;

        if (drag != null) drag.Stop();
        if (moveCoroutine != null) { StopCoroutine(moveCoroutine); moveCoroutine = null; }
        Vector2 point = MapToLocal(continents[selected].worldMapPosition);   // ★ 2026-11-13 輪の今の位置ではなく、選んだ大陸の位置へ寄る
        Vector2 startPos = content.anchoredPosition;
        float startScale = content.localScale.x;
        float t = 0f;
        while (t < ZoomInDuration)
        {
            t += Time.unscaledDeltaTime;
            float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / ZoomInDuration));
            float scale = Mathf.Lerp(startScale, 2.6f, e);
            content.localScale = new Vector3(scale, scale, 1f);
            // 選んだ大陸が画面の中心に来るように寄りながら拡大する
            content.anchoredPosition = Vector2.Lerp(startPos, -point * scale, e);
            SetFade(e);
            yield return null;
        }

        yield return Close(selected, alreadyFaded: true);
    }

    // 閉じる（decided が null なら決定せずに戻る）
    IEnumerator Close(int? decided, bool alreadyFaded = false)
    {
        busy = true;
        if (!alreadyFaded)
        {
            for (float t = 0f; t < 0.2f; t += Time.unscaledDeltaTime)
            {
                SetFade(t / 0.2f);
                yield return null;
            }
        }
        SetFade(1f);

        // 地図を隠して、後ろのステージ選択を切り替えてから、暗転を明ける
        viewport.gameObject.SetActive(false);
        foreach (Transform child in root)
            if (child != fade.transform) child.gameObject.SetActive(false);
        Plain(UITheme.MakePanel(gameObject, new Color(0f, 0f, 0f, 0f)));

        if (decided.HasValue) onDecide?.Invoke(decided.Value);

        for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
        {
            SetFade(1f - t / 0.3f);
            yield return null;
        }
        Destroy(gameObject);
    }

    IEnumerator FadeIn()
    {
        busy = true;
        for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
        {
            SetFade(1f - t / 0.25f);
            yield return null;
        }
        SetFade(0f);
        busy = false;
    }

    void SetFade(float alpha)
    {
        if (fade == null) return;
        fade.color = new Color(0f, 0f, 0f, Mathf.Clamp01(alpha));
        fade.raycastTarget = alpha > 0.01f;
    }

    // カーソルの輪（白。色は使う側で付ける）
    static Sprite ringSprite;
    static Sprite RingSprite()
    {
        if (ringSprite != null) return ringSprite;
        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            name = "WorldMapCursorRing"
        };
        Color[] pixels = new Color[size * size];
        float center = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / center;
                // 太い輪＋外側へ柔らかくにじむ光
                float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.9f) / 0.05f);
                float glow = Mathf.Clamp01(1f - Mathf.Abs(d - 0.9f) / 0.12f) * 0.35f;
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Max(ring, glow));
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return ringSprite;
    }

    // カーソルの▼（下向きの三角形。白。色は使う側で付ける）
    static Sprite triangleSprite;
    static Sprite TriangleSprite()
    {
        if (triangleSprite != null) return triangleSprite;
        const int w = 64, h = 52;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            name = "WorldMapCursorArrow"
        };
        Color[] pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            // 上が広く、下（y=0）がとがる
            float half = (w * 0.5f) * (y / (float)(h - 1));
            for (int x = 0; x < w; x++)
            {
                float dx = Mathf.Abs(x + 0.5f - w * 0.5f);
                float a = Mathf.Clamp01(half - dx + 0.5f);
                pixels[y * w + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        triangleSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        return triangleSprite;
    }

    // ─── 地図のタップを受け取る ───
    class MapTapCatcher : MonoBehaviour, IPointerClickHandler
    {
        public System.Action<Vector2> onTap;

        public void OnPointerClick(PointerEventData eventData)
        {
            // ★ 動かした後の指離しは押したことにしない（★ 2026-11-13 指のわずかなずれは押したことにする）
            if (eventData.dragging && Vector2.Distance(eventData.pressPosition, eventData.position) > (Screen.dpi > 0f ? Screen.dpi * 0.12f : 18f)) return;
            RectTransform rt = (RectTransform)transform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    rt, eventData.position, eventData.pressEventCamera, out Vector2 local))
                onTap?.Invoke(local);
        }
    }

    // ★ 2026-11-02 世界地図を指で動かす（大陸の MapDrag と同じ動き）
    class WorldMapDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public System.Action<Vector2> onDrag;
        public System.Action onBegin;
        Vector2 velocity;
        bool dragging;

        float Scale
        {
            get
            {
                Canvas c = GetComponentInParent<Canvas>();
                return c != null && c.rootCanvas.scaleFactor > 0f ? c.rootCanvas.scaleFactor : 1f;
            }
        }

        public void Stop() => velocity = Vector2.zero;   // 自動で動かす時は滑りを止める
        public void OnBeginDrag(PointerEventData e) { dragging = true; velocity = Vector2.zero; onBegin?.Invoke(); }
        public void OnDrag(PointerEventData e)
        {
            Vector2 d = e.delta / Scale;
            onDrag?.Invoke(d);
            float dt = Mathf.Max(Time.unscaledDeltaTime, 0.001f);
            velocity = Vector2.Lerp(velocity, d / dt, 0.4f);
        }
        public void OnEndDrag(PointerEventData e) => dragging = false;

        void Update()
        {
            if (dragging || velocity.sqrMagnitude < 4f) return;
            onDrag?.Invoke(velocity * Time.unscaledDeltaTime);
            velocity *= Mathf.Pow(0.04f, Time.unscaledDeltaTime);
        }

        void OnDisable() { dragging = false; velocity = Vector2.zero; }
    }
}
