using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 世界（章を選ぶ画面）
//
// ★ 2026-12-05 世界地図の絵に戻した（開発者：「名前が並ぶだけだと世界観が無い。世界地図を見たい」）。
//   ・地図（Resources/Map/WorldMap）は全体が一度に見える大きさ。12 の大陸が全部見える
//   ・大陸の上に章の番号の丸（制覇＝金・今いる章＝琥珀・行ける＝明るい板）。まだ行けない大陸は暗い霧と錠
//   ・選んでいる大陸に金の輪と、上で揺れる三角
//   ・下の札：‹ 章の名前 ›・進み具合の棒（n/12）・制覇の王冠
//   ・大陸を押すと選ぶ。選んだ大陸をもう一度押すか、下の「この章へ」で決める（その大陸へ寄りながら暗くなる）
// 地図の絵のほかは、全部コードで描く（Pix・PixIcons・HomeKit）。
// 案内（FeatureGuide）が使う Selected・NextButton・DecideButton・HasNext は前と同じ意味。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class WorldMapView : MonoBehaviour
{
    const string WorldMapResource = "Map/WorldMap";
    const float PlateH = 196f;    // 下の札の高さ
    const float Gap = 14f;
    const float DiscSize = 76f;

    static readonly Color FogCol   = new Color(0.03f, 0.03f, 0.08f, 0.78f);
    static readonly Color RimCol   = new Color32(0x5A, 0x3E, 0x1E, 0xFF);

    List<ContinentData> continents;
    System.Action<int> onDecide;
    int selected;
    int current;
    bool busy;

    RectTransform body, mapWindow, mapContent, plate;
    RectTransform ring, arrow;
    Image ringImage;
    TextMeshProUGUI nameText, countText;
    Image meterFill, crown;
    Button decideButton, prevButton, nextButton;
    Image fade;
    readonly List<RectTransform> discs = new List<RectTransform>();
    Vector2 lastBody;

    // 案内が使う：今選んでいる章、次に行ける大陸の丸、「この章へ」の場所、先に行ける章があるか
    public int Selected => selected;
    public RectTransform NextButton
    {
        get
        {
            for (int i = selected + 1; i < continents.Count && i < discs.Count; i++)
                if (CanSelect(i)) return discs[i];
            return null;
        }
    }
    public RectTransform DecideButton => decideButton != null ? (RectTransform)decideButton.transform : null;
    public bool HasNext
    {
        get
        {
            for (int i = selected + 1; i < continents.Count; i++)
                if (CanSelect(i)) return true;
            return false;
        }
    }

    // ━━━ 開く ━━━
    //   canvasRoot：画面全体を覆うために使うキャンバス
    //   onDecide：章を決めた時に、その章の番号（一覧の位置）を受け取る
    public static WorldMapView Open(Transform canvasRoot, List<ContinentData> continents,
                                    int currentIndex, System.Action<int> onDecide)
    {
        RectTransform rt = HomeKit.Rect(canvasRoot, "WorldMapView");
        HomeKit.Fill(rt);
        rt.SetAsLastSibling();

        WorldMapView view = rt.gameObject.AddComponent<WorldMapView>();
        view.continents = continents;
        view.onDecide = onDecide;
        view.selected = Mathf.Clamp(currentIndex, 0, Mathf.Max(0, continents.Count - 1));
        view.current = view.selected;
        view.Build();
        UiFx.FadeIn(rt.gameObject, 0.18f);
        return view;
    }

    static int Cleared(ContinentData c)
    {
        int n = 0;
        if (c != null && c.stages != null)
            foreach (StageData st in c.stages) if (st != null && StageProgress.IsCleared(st)) n++;
        return n;
    }

    bool CanSelect(int i) => i >= 0 && i < continents.Count && continents[i] != null && ContinentData.IsUnlocked(continents, i);
    bool CanDecide(int i) => CanSelect(i) && continents[i].stages != null && continents[i].stages.Count > 0;

    // ━━━ 組み立て ━━━
    void Build()
    {
        RectTransform root = (RectTransform)transform;

        // 奥：夜空（後ろの画面を押せないように指を受ける）
        Image back = HomeKit.Flat(root, UITheme.Background, "Back", true);
        HomeKit.Fill(back.rectTransform);
        Image sky = HomeKit.Picture(root, Pix.Backdrop(Pix.Sky.Home), "Sky");
        sky.preserveAspect = false;
        HomeKit.Fill(sky.rectTransform);

        // 切り欠きの分だけ下げる
        Canvas canvas = GetComponentInParent<Canvas>();
        float scale = canvas != null && canvas.rootCanvas.scaleFactor > 0f ? canvas.rootCanvas.scaleFactor : 1f;
        float safeTop = Mathf.Max(0f, (Screen.height - Screen.safeArea.yMax) / scale);
        float safeBottom = Mathf.Max(0f, Screen.safeArea.yMin / scale);
        RectTransform safe = HomeKit.Rect(root, "Safe");
        HomeKit.Fill(safe, 0f, safeTop, 0f, safeBottom);

        HomeKit.Frame frame = HomeKit.MakeFrame(safe, "世界", () => Close(), true, "Frame");
        int done = 0;
        foreach (ContinentData c in continents) if (c != null && c.IsCleared) done++;
        frame.sub.text = done + "/" + continents.Count;
        frame.sub.fontSize = UITheme.Readable(30f);
        frame.sub.color = UITheme.Gold;
        body = frame.body;

        BuildMap();
        BuildPlate();

        decideButton = HomeKit.FooterButton(frame.footer, "この章へ", true, Decide);
        decideButton.gameObject.name = "DecideButton";

        // 決めた時の暗転
        fade = HomeKit.Flat(root, new Color(0f, 0f, 0f, 0f), "Fade");
        HomeKit.Fill(fade.rectTransform);

        Canvas.ForceUpdateCanvases();
        Layout();
        Select(selected, false);
        UiFx.Stagger(discs.ConvertAll(d => (Transform)d), 0.03f, 0.1f);
    }

    // ─── 地図：正方形の窓。大陸の印は地図の割合（0〜1）で置くので、窓の大きさが変わってもずれない ───
    void BuildMap()
    {
        mapWindow = HomeKit.Rect(body, "MapWindow");
        mapWindow.anchorMin = mapWindow.anchorMax = new Vector2(0.5f, 1f);
        mapWindow.pivot = new Vector2(0.5f, 1f);

        Image well = HomeKit.Plate(mapWindow, Pix.Shape.Well, UITheme.Window, "Well");
        HomeKit.Fill(well.rectTransform);

        RectTransform clip = HomeKit.Rect(mapWindow, "Clip");
        HomeKit.Fill(clip, 6f, 6f, 6f, 6f);
        clip.gameObject.AddComponent<RectMask2D>();

        Sprite sprite = Resources.Load<Sprite>(WorldMapResource);
        if (sprite == null) Debug.LogWarning($"WorldMapView：Resources/{WorldMapResource} が見つかりません");
        Image map = HomeKit.Picture(clip, sprite, "WorldMap");
        map.preserveAspect = false;
        map.raycastTarget = true;
        mapContent = map.rectTransform;
        HomeKit.Fill(mapContent);
        mapContent.gameObject.AddComponent<MapTap>().onTap = OnMapTapped;

        // まだ行けない大陸：暗い霧（地図の割合で大きさを決める）
        for (int i = 0; i < continents.Count; i++)
        {
            ContinentData c = continents[i];
            if (c == null || CanSelect(i)) continue;
            Image fog = HomeKit.Picture(mapContent, GeneratedSprites.RadialGlow, "Fog_" + c.continentNumber);
            fog.preserveAspect = false;
            fog.color = FogCol;
            Anchor(fog.rectTransform, c.worldMapPosition, c.worldMapRadius * 1.25f);
        }

        // 選んでいる大陸の輪と三角
        ringImage = HomeKit.Picture(mapContent, HomeKit.Ring, "Cursor");
        ringImage.preserveAspect = false;
        ringImage.color = UITheme.Gold;
        ring = ringImage.rectTransform;
        Image tri = HomeKit.Picture(ring, PixIcons.Get("down"), "Arrow");
        tri.color = UITheme.Gold;
        arrow = tri.rectTransform;
        arrow.anchorMin = arrow.anchorMax = new Vector2(0.5f, 1f);
        arrow.pivot = new Vector2(0.5f, 0f);
        arrow.sizeDelta = new Vector2(48f, 48f);

        // 番号の丸（霧と輪の上）
        for (int i = 0; i < continents.Count; i++) discs.Add(MakeDisc(i));

        Image rim = HomeKit.Outline(mapWindow, RimCol, "Rim", true);
        HomeKit.Fill(rim.rectTransform, 4f, 4f, 4f, 4f);
    }

    // 地図の割合の位置 p・半径 r（横幅に対する割合）の正方形にする
    static void Anchor(RectTransform rt, Vector2 p, float r)
    {
        rt.anchorMin = new Vector2(p.x - r, p.y - r);
        rt.anchorMax = new Vector2(p.x + r, p.y + r);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    RectTransform MakeDisc(int index)
    {
        ContinentData c = continents[index];
        if (c == null) return null;
        bool open = CanSelect(index);
        bool cleared = open && c.IsCleared;

        Color col = !open ? UITheme.FillSunken : cleared ? UITheme.Gold : index == current ? UITheme.Accent : UITheme.PanelRaised;
        Image shadow = HomeKit.Dot(mapContent, new Color(0f, 0f, 0f, 0.45f), DiscSize + 10f, "Disc_" + (index + 1));
        RectTransform rt = shadow.rectTransform;
        rt.anchorMin = rt.anchorMax = c.worldMapPosition;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(DiscSize + 10f, DiscSize + 10f);
        rt.anchoredPosition = Vector2.zero;

        Image disc = HomeKit.Dot(rt, col, DiscSize, "Face");
        HomeKit.Center(disc.rectTransform, DiscSize, DiscSize);
        if (open)
        {
            int number = c.continentNumber > 0 ? c.continentNumber : index + 1;
            Color ink = cleared || index == current ? UITheme.DarkText : UITheme.Text;
            TextMeshProUGUI num = HomeKit.Text(disc.transform, number.ToString(), 38f, ink, TextAlignmentOptions.Center, "Text", true);
            HomeKit.Fill(num.rectTransform);
            if (cleared)
            {
                Image cr = HomeKit.Picture(rt, PixIcons.Get("crown"), "Crown");
                cr.color = UITheme.Gold;
                RectTransform crt = cr.rectTransform;
                crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 1f);
                crt.pivot = new Vector2(0.5f, 0f);
                crt.sizeDelta = new Vector2(40f, 40f);
                crt.anchoredPosition = new Vector2(0f, -6f);
            }
        }
        else
        {
            Image lk = HomeKit.Picture(disc.transform, PixIcons.Get("lock"), "Lock");
            lk.color = UITheme.Dim;
            HomeKit.Center(lk.rectTransform, 40f, 40f);
        }
        return rt;
    }

    // ─── 下の札：‹ 章の名前 ›・進み具合 ───
    void BuildPlate()
    {
        Image p = HomeKit.Plate(body, Pix.Shape.Frame, UITheme.Panel, "Info", true);
        plate = p.rectTransform;

        prevButton = HomeKit.Button(plate, "", HomeKit.Btn.Normal, () => Step(-1), 30f, "Prev");
        HomeKit.TL((RectTransform)prevButton.transform, 18f, 0f, 96f, 96f);
        Arrow(prevButton, "left");
        nextButton = HomeKit.Button(plate, "", HomeKit.Btn.Normal, () => Step(1), 30f, "Next");
        HomeKit.TR((RectTransform)nextButton.transform, 18f, 0f, 96f, 96f);
        Arrow(nextButton, "right");

        nameText = HomeKit.Text(plate, "", 42f, UITheme.Text, TextAlignmentOptions.Center, "Name", true);
        nameText.enableAutoSizing = true; nameText.fontSizeMax = 42f; nameText.fontSizeMin = 24f;
        nameText.textWrappingMode = TextWrappingModes.NoWrap;
        HomeKit.Top(nameText.rectTransform, 30f, 64f, 128f, 128f);

        // 進み具合：棒・n/12・王冠（左右の矢印の間）
        Image wellBar = HomeKit.Plate(plate, Pix.Shape.Flat, UITheme.FillSunken, "Meter");
        HomeKit.Top(wellBar.rectTransform, 122f, 20f, 132f, 300f);
        meterFill = HomeKit.Flat(wellBar.transform, UITheme.Accent, "Fill");
        RectTransform frt = meterFill.rectTransform;
        frt.anchorMin = Vector2.zero; frt.anchorMax = new Vector2(0f, 1f);
        frt.offsetMin = frt.offsetMax = Vector2.zero;

        countText = HomeKit.Text(plate, "", 32f, UITheme.SubText, TextAlignmentOptions.Right, "Count", true);
        RectTransform crt = countText.rectTransform;
        crt.anchorMin = crt.anchorMax = new Vector2(1f, 1f);
        crt.pivot = new Vector2(1f, 0.5f);
        crt.sizeDelta = new Vector2(120f, 44f);
        crt.anchoredPosition = new Vector2(-180f, -132f);

        crown = HomeKit.Picture(plate, PixIcons.Get("crown"), "Crown");
        crown.color = UITheme.Gold;
        RectTransform cw = crown.rectTransform;
        cw.anchorMin = cw.anchorMax = new Vector2(1f, 1f);
        cw.pivot = new Vector2(1f, 0.5f);
        cw.sizeDelta = new Vector2(44f, 44f);
        cw.anchoredPosition = new Vector2(-130f, -132f);
    }

    static void Arrow(Button b, string icon)
    {
        Image img = HomeKit.Picture(b.transform, PixIcons.Get(icon), "Icon");
        img.color = UITheme.Text;
        HomeKit.Center(img.rectTransform, 52f, 52f);
    }

    // ─── 置き方：地図は横幅いっぱいの正方形。縦が足りない時は、下の札が入るように小さくする ───
    void Layout()
    {
        Vector2 size = body.rect.size;
        if (size.x <= 0f || size.y <= 0f) return;
        lastBody = size;
        float side = Mathf.Min(size.x, size.y - PlateH - Gap);
        side = Mathf.Max(200f, side);
        // 地図と札をまとめて、縦の真ん中より少し上に置く
        float spare = Mathf.Max(0f, size.y - side - Gap - PlateH);
        float top = spare * 0.35f;
        mapWindow.sizeDelta = new Vector2(side, side);
        mapWindow.anchoredPosition = new Vector2(0f, -top);

        plate.anchorMin = new Vector2(0f, 1f);
        plate.anchorMax = new Vector2(1f, 1f);
        plate.pivot = new Vector2(0.5f, 1f);
        plate.sizeDelta = new Vector2(0f, PlateH);
        plate.anchoredPosition = new Vector2(0f, -(top + side + Gap));
        ((RectTransform)prevButton.transform).anchoredPosition = new Vector2(18f, -(PlateH - 96f) * 0.5f);
        ((RectTransform)nextButton.transform).anchoredPosition = new Vector2(-18f, -(PlateH - 96f) * 0.5f);
    }

    void Update()
    {
        if (body != null && body.rect.size != lastBody) Layout();
        if (ring == null) return;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f);
        Color c = UITheme.Gold;
        c.a = Mathf.Lerp(0.55f, 1f, pulse);
        ringImage.color = c;
        arrow.anchoredPosition = new Vector2(0f, 6f + Mathf.Sin(Time.unscaledTime * 4f) * 8f);
    }

    // ━━━ 選ぶ ━━━
    void Step(int direction)
    {
        if (busy) return;
        for (int i = selected + direction; i >= 0 && i < continents.Count; i += direction)
            if (CanSelect(i)) { Sound.Play(Sound.UiTap, 0.6f); Select(i, true); return; }
        UiFx.Shake(direction < 0 ? (RectTransform)prevButton.transform : (RectTransform)nextButton.transform, 6f, 0.2f);
    }

    // 地図を押した：押した所に一番近い大陸（まだ行けない大陸は揺れるだけ）
    void OnMapTapped(Vector2 normalized)
    {
        if (busy) return;
        int best = -1;
        float bestD = float.MaxValue;
        for (int i = 0; i < continents.Count; i++)
        {
            ContinentData c = continents[i];
            if (c == null) continue;
            float r = Mathf.Max(c.worldMapRadius, 0.08f);
            float d = Vector2.Distance(normalized, c.worldMapPosition);
            if (d <= r && d < bestD) { bestD = d; best = i; }
        }
        if (best < 0) return;
        if (!CanSelect(best)) { if (discs[best] != null) UiFx.Shake(discs[best], 8f, 0.2f); return; }
        Sound.Play(Sound.UiTap, 0.6f);
        if (best == selected) { Decide(); return; }
        Select(best, true);
    }

    void Select(int index, bool animate)
    {
        if (continents.Count == 0) return;
        selected = index;
        ContinentData c = continents[index];
        bool open = CanSelect(index);
        int total = c != null && c.stages != null ? c.stages.Count : 0;
        int beaten = Cleared(c);
        bool cleared = open && c.IsCleared;

        nameText.text = open ? $"{c.continentNumber}章　{c.continentName}" : "？？？";
        countText.text = beaten + "/" + total;
        countText.color = cleared ? UITheme.Gold : UITheme.SubText;
        meterFill.color = cleared ? UITheme.Gold : UITheme.Accent;
        meterFill.rectTransform.anchorMax = new Vector2(total > 0 ? Mathf.Clamp01((float)beaten / total) : 0f, 1f);
        meterFill.enabled = beaten > 0;
        crown.enabled = cleared;
        decideButton.interactable = CanDecide(index);
        prevButton.interactable = HasPrev;
        nextButton.interactable = HasNext;

        // 輪：大陸の大きさに合わせる
        float r = Mathf.Max(c.worldMapRadius, 0.07f) * 0.95f;
        Vector2 aMin = new Vector2(c.worldMapPosition.x - r, c.worldMapPosition.y - r);
        Vector2 aMax = new Vector2(c.worldMapPosition.x + r, c.worldMapPosition.y + r);
        if (!animate)
        {
            ring.anchorMin = aMin; ring.anchorMax = aMax;
            ring.offsetMin = ring.offsetMax = Vector2.zero;
        }
        else
        {
            Vector2 fromMin = ring.anchorMin, fromMax = ring.anchorMax;
            UiFx.Run(0f, 0.3f, t =>
            {
                float e = UiFx.OutCubic(t);
                ring.anchorMin = Vector2.Lerp(fromMin, aMin, e);
                ring.anchorMax = Vector2.Lerp(fromMax, aMax, e);
                ring.offsetMin = ring.offsetMax = Vector2.zero;
            }, null, this);
            if (discs[index] != null) UiFx.Punch(discs[index], 0.18f, 0.2f);
            UiFx.Punch(nameText.transform, 0.08f, 0.16f);
        }
    }

    bool HasPrev
    {
        get
        {
            for (int i = selected - 1; i >= 0; i--) if (CanSelect(i)) return true;
            return false;
        }
    }

    // ━━━ 決める：その大陸へ寄りながら暗くなり、その章のステージ選択へ ━━━
    void Decide()
    {
        if (busy || !CanDecide(selected)) return;
        busy = true;
        Vector2 p = continents[selected].worldMapPosition;
        // 寄る中心を大陸に合わせる（中身の pivot を大陸の位置へ。位置はずらさない）
        Vector2 size = mapContent.rect.size;
        Vector2 oldPivot = mapContent.pivot;
        mapContent.pivot = p;
        mapContent.anchoredPosition += new Vector2((p.x - oldPivot.x) * size.x, (p.y - oldPivot.y) * size.y);
        UiFx.Run(0f, 0.4f, t =>
        {
            float e = UiFx.InOut(t);
            float s = Mathf.Lerp(1f, 2.4f, e);
            mapContent.localScale = new Vector3(s, s, 1f);
            fade.color = new Color(0f, 0f, 0f, e);
        }, () =>
        {
            onDecide?.Invoke(selected);
            UiFx.FadeOut(gameObject, 0.22f);
        }, this);
    }

    void Close()
    {
        if (busy) return;
        busy = true;
        UiFx.FadeOut(gameObject, 0.18f);
    }

    // ─── 地図を押した場所（地図の割合 0〜1）を渡す ───
    class MapTap : MonoBehaviour, IPointerClickHandler
    {
        public System.Action<Vector2> onTap;

        public void OnPointerClick(PointerEventData e)
        {
            RectTransform rt = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out Vector2 local)) return;
            Rect r = rt.rect;
            onTap?.Invoke(new Vector2((local.x - r.xMin) / r.width, (local.y - r.yMin) / r.height));
        }
    }
}
