using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 設定画面（ホームの上の帯の「設定」ボタンから開く。コードで組み立て）
//
//   2026-11-26 作り直し：上の段で 3 枚を切り替える（遊び／読み物／データ）。戦闘のポーズからも開く
//   遊び：BGM・効果音の音量／フレームレート（30・60）／画面の揺れ・振動・長押しの攻撃範囲／感度／自動スキルの印／利き手／人間視点
//   読み物：遊び方・クレジット・利用規約・プライバシー
//   データ：「データを削除」（確認してから、セーブデータを消してタイトルからやり直す。GameDataReset）・版の番号
// 変えた値はその場で反映・保存する（GameSettings）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SettingsPanel : MonoBehaviour
{
    static class Text
    {
        public const string Title = "設定";
        public const string Close = "戻る";
        public static readonly string[] Tabs = { "遊び", "読み物", "データ" };
        public const string Bgm = "BGM";
        public const string Se = "効果音";
        public const string FrameRate = "フレームレート";
        public const string ScreenShake = "画面の揺れ";
        public const string Vibration = "振動";
        public const string ReleaseGuide = "長押しの攻撃範囲";
        public const string DragSensitivity = "ドラッグの感度";
        public const string AutoSkillIcon = "自動スキルの印";
        public const string Hand = "利き手";
        public const string On = "オン";
        public const string Off = "オフ";
        public const string HumanView = "人間視点";
        public const string HowToPlay = "遊び方";
        public const string Credits = "クレジット";
        public const string Terms = "利用規約";
        public const string Privacy = "プライバシー";
        public const string DeleteData = "データを削除";
        public const string ConfirmTitle = "データを削除しますか？";
        public const string ConfirmBody = "全部のデータが消える\n元に戻せない";
        public const string ConfirmYes = "削除する";
        public const string ConfirmNo = "やめる";
    }

    const int SortingOrder = 300;          // ホームの画面より手前、案内（StoryUI：400）より奥
    // ★ 2026-11-18：0章の案内の間に開いた時は、案内（StoryUI：400）と入力止め（399）より手前に出す。
    //   設定から開く画面（InfoPanel・DebugPanel）も同じだけ上げる
    const int TutorialOrderBoost = 110;
    public static int OrderBoost => instance != null && instance.boosted ? TutorialOrderBoost : 0;
    bool boosted;
    const float PanelWidth = 880f;
    const float PanelHeight = 1550f;   // 遊びの 10 行が入る高さ
    const float RowHeight = 128f;
    const float SePreviewInterval = 0.15f;

    static SettingsPanel instance;

    Button[] frameRateButtons;
    Button shakeOnButton, shakeOffButton;
    Button vibrationOnButton, vibrationOffButton;
    Button guideOnButton, guideOffButton;
    GameObject confirmDialog;
    float lastSePreview;

    public static void Open()
    {
        if (instance != null) return;
        GameObject obj = new GameObject("SettingsPanel");
        instance = obj.AddComponent<SettingsPanel>();
        instance.Build();
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    // ━━━ 組み立て ━━━
    void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        bool canSkip = TutorialSkip.Available;
        boosted = canSkip || TutorialInputBlock.IsActive;
        canvas.sortingOrder = SortingOrder + (boosted ? TutorialOrderBoost : 0);
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1000f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        gameObject.AddComponent<GraphicRaycaster>();

        // 後ろを暗くして、ホームのボタンを押せないようにする
        Image dim = UITheme.NewPanel(transform, new Color(0f, 0f, 0f, 0.6f), "Dim", true);
        dim.sprite = null;
        UITheme.Stretch(dim.rectTransform);

        Image panel = UITheme.NewPanel(transform, UITheme.Panel, "Panel", true);
        RectTransform pr = panel.rectTransform;
        pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0.5f);
        pr.pivot = new Vector2(0.5f, 0.5f);
        pr.sizeDelta = new Vector2(PanelWidth, PanelHeight);

        // ★ 2026-11-26 作り直し：上の段は「戻る」と枚（遊び／読み物／データ）。下は選んだ枚の中身だけ
        Button back = NewButton(pr, Text.Close, UITheme.PanelRaised, 30f, Close);
        UITheme.PlaceTopLeft((RectTransform)back.transform, 48f, 36f, BackWidth, 84f);
        float tabW = (PanelWidth - 96f - BackWidth - TabGap * Text.Tabs.Length) / Text.Tabs.Length;
        tabButtons = new Button[Text.Tabs.Length];
        for (int i = 0; i < Text.Tabs.Length; i++)
        {
            int index = i;
            tabButtons[i] = NewButton(pr, Text.Tabs[i], UITheme.PanelRaised, 30f, () => ShowTab(index));
            UITheme.PlaceTopLeft((RectTransform)tabButtons[i].transform, 48f + BackWidth + TabGap + i * (tabW + TabGap), 36f, tabW, 84f);
        }

        body = UITheme.NewRect("Body", pr);
        UITheme.Stretch(body, 0f, 0f, 0f, 150f);
        ShowTab(0);
    }

    const float BackWidth = 170f, TabGap = 10f;
    Button[] tabButtons;
    RectTransform body;
    int tab;

    void ShowTab(int index)
    {
        tab = index;
        for (int i = 0; i < tabButtons.Length; i++) SetSelected(tabButtons[i], i == tab);
        foreach (Transform t in body) Destroy(t.gameObject);
        toggles.Clear(); choiceRows.Clear();
        frameRateButtons = null; autoIconButtons = null;
        shakeOnButton = shakeOffButton = vibrationOnButton = vibrationOffButton = guideOnButton = guideOffButton = null;
        if (tab == 0) BuildPlay(body);
        else if (tab == 1) BuildReading(body);
        else BuildData(body);
        RefreshChoices();
    }

    // 遊び：音・フレームレート・揺れ・振動・攻撃範囲・感度・自動スキルの印・人間視点（エンディングの後だけ）
    void BuildPlay(RectTransform pr)
    {
        float y = 10f;
        AddSliderRow(pr, Text.Bgm, y, GameSettings.BgmVolume, v => GameSettings.BgmVolume = v);
        y += RowHeight;
        AddSliderRow(pr, Text.Se, y, GameSettings.SeVolume, v =>
        {
            GameSettings.SeVolume = v;
            PreviewSe();
        });
        y += RowHeight;
        AddFrameRateRow(pr, y);
        y += RowHeight;
        AddOnOffRow(pr, Text.ScreenShake, y, v => GameSettings.ScreenShake = v, out shakeOnButton, out shakeOffButton);
        y += RowHeight;
        AddOnOffRow(pr, Text.Vibration, y, v =>
        {
            GameSettings.Vibration = v;
            if (v) Haptics.Medium();   // オンにした時に、どんな振動か分かるように
        }, out vibrationOnButton, out vibrationOffButton);
        y += RowHeight;
        AddOnOffRow(pr, Text.ReleaseGuide, y, v => GameSettings.ReleaseGuide = v, out guideOnButton, out guideOffButton);
        y += RowHeight;
        AddSliderRow(pr, Text.DragSensitivity, y, GameSettings.DragSensitivity, v => GameSettings.DragSensitivity = v);
        y += RowHeight;
        AddChoiceRow(pr, Text.AutoSkillIcon, y, GameSettings.AutoSkillIconNames, () => GameSettings.AutoSkillIcon,
            v => GameSettings.AutoSkillIcon = v, out autoIconButtons);
        y += RowHeight;
        AddChoiceRow(pr, Text.Hand, y, GameSettings.HandNames, () => GameSettings.LeftHand ? 1 : 0, v => GameSettings.LeftHand = v == 1, out Button[] _);
        // 人間視点：エンディングを見た後だけ出す（見え方の切り替えはまだ無く、スイッチだけ）
        if (StoryProgress.EndingSeen)
        {
            y += RowHeight;
            AddOnOffRow(pr, Text.HumanView, y, v => GameSettings.HumanView = v, out Button _, out Button _);
        }
    }

    // 読み物：遊び方・クレジット・利用規約・プライバシー（中身は InfoTexts）
    void BuildReading(RectTransform pr)
    {
        var links = new (string label, UnityAction open)[]
        {
            (Text.HowToPlay, () => InfoPanel.Open(InfoTexts.HowToPlayTitle, InfoTexts.HowToPlay)),
            (Text.Credits, () => InfoPanel.Open(InfoTexts.CreditsTitle, InfoTexts.Credits)),
            (Text.Terms, () => InfoPanel.Open(InfoTexts.TermsTitle, InfoTexts.Terms)),
            (Text.Privacy, () => InfoPanel.Open(InfoTexts.PrivacyTitle, InfoTexts.Privacy)),
        };
        for (int i = 0; i < links.Length; i++)
        {
            Button b = NewButton(pr, links[i].label, UITheme.PanelRaised, 34f, links[i].open);
            UITheme.PlaceTopStretch((RectTransform)b.transform, 48f, 10f + i * 124f, 104f);
        }
    }

    // データ：チュートリアルをスキップ（0 章の間だけ）・データを削除・版の番号。デバッグはエディタと Development Build の時だけ【リリースの時に消す】
    void BuildData(RectTransform pr)
    {
        float y = 10f;
        if (TutorialSkip.Available)
        {
            Button skip = NewButton(pr, TutorialSkip.ButtonLabel, UITheme.PanelRaised, 32f, TutorialSkip.Confirm);
            UITheme.PlaceTopStretch((RectTransform)skip.transform, 48f, y, 104f);
            y += 124f;
        }
        Button delete = NewButton(pr, Text.DeleteData, UITheme.Danger, 34f, ShowConfirm);
        UITheme.PlaceTopStretch((RectTransform)delete.transform, 48f, y, 104f);
        y += 124f;
        if (DebugPanel.Enabled)
        {
            Button debug = NewButton(pr, "デバッグ", UITheme.PanelSunken, 30f, DebugPanel.Open);
            UITheme.PlaceTopStretch((RectTransform)debug.transform, 48f, y, 104f);
        }

        TextMeshProUGUI ver = UITheme.NewText(pr, InfoTexts.Version, 24f, UITheme.SubText, TextAlignmentOptions.Right, "Version");
        RectTransform vr = ver.rectTransform;
        vr.anchorMin = vr.anchorMax = new Vector2(1f, 0f);
        vr.pivot = new Vector2(1f, 0f);
        vr.anchoredPosition = new Vector2(-48f, 30f);
        vr.sizeDelta = new Vector2(400f, 40f);
    }

    void AddSliderRow(RectTransform parent, string label, float y, float value, UnityAction<float> onChanged)
    {
        TextMeshProUGUI name = UITheme.NewText(parent, label, 34f, UITheme.Text, TextAlignmentOptions.Left, label);
        UITheme.PlaceTopLeft(name.rectTransform, 48f, y, 220f, 80f);

        TextMeshProUGUI percent = UITheme.NewText(parent, Percent(value), 30f, UITheme.SubText, TextAlignmentOptions.Right, "Percent");
        UITheme.PlaceTopRight(percent.rectTransform, 48f, y, 110f, 80f);

        Slider slider = NewSlider(parent);
        RectTransform sr = (RectTransform)slider.transform;
        sr.anchorMin = sr.anchorMax = new Vector2(0f, 1f);
        sr.pivot = new Vector2(0f, 0.5f);
        sr.anchoredPosition = new Vector2(270f, -y - 40f);
        sr.sizeDelta = new Vector2(PanelWidth - 270f - 180f, 60f);
        slider.value = value;
        slider.onValueChanged.AddListener(v => percent.text = Percent(v));
        slider.onValueChanged.AddListener(onChanged);
    }

    void AddFrameRateRow(RectTransform parent, float y)
    {
        TextMeshProUGUI name = UITheme.NewText(parent, Text.FrameRate, 34f, UITheme.Text, TextAlignmentOptions.Left, "FrameRate");
        UITheme.PlaceTopLeft(name.rectTransform, 48f, y, 300f, 80f);

        int[] choices = GameSettings.FrameRateChoices;
        frameRateButtons = new Button[choices.Length];
        for (int i = 0; i < choices.Length; i++)
        {
            int fps = choices[i];
            Button b = NewButton(parent, fps.ToString(), UITheme.PanelRaised, 30f, () =>
            {
                GameSettings.FrameRate = fps;
                RefreshChoices();
            });
            UITheme.PlaceTopRight((RectTransform)b.transform, 48f + (choices.Length - 1 - i) * 170f, y, 150f, 80f);
            Pad(b, 10f);
            frameRateButtons[i] = b;
        }
    }

    // ★ 2026-10-26：いくつかから1つを選ぶ行（自動スキルの印：全部／まとめる／隠す）
    Button[] autoIconButtons;
    readonly System.Collections.Generic.List<(Button[] buttons, System.Func<int> get)> choiceRows =
        new System.Collections.Generic.List<(Button[], System.Func<int>)>();
    void AddChoiceRow(RectTransform parent, string label, float y, string[] names, System.Func<int> get, System.Action<int> set, out Button[] buttons)
    {
        TextMeshProUGUI name = UITheme.NewText(parent, label, 30f, UITheme.Text, TextAlignmentOptions.Left, label);
        UITheme.PlaceTopLeft(name.rectTransform, 48f, y, 240f, 80f);
        buttons = new Button[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            int choice = i;
            Button b = NewButton(parent, names[i], UITheme.PanelRaised, 28f, () =>
            {
                set(choice);
                RefreshChoices();
            });
            UITheme.PlaceTopRight((RectTransform)b.transform, 48f + (names.Length - 1 - i) * 186f, y, 176f, 80f);
            Pad(b, 5f);
            buttons[i] = b;
        }
        choiceRows.Add((buttons, get));
    }

    // オン・オフを選ぶ行（画面の揺れ・振動）
    void AddOnOffRow(RectTransform parent, string label, float y, System.Action<bool> set, out Button onButton, out Button offButton)
    {
        TextMeshProUGUI name = UITheme.NewText(parent, label, 34f, UITheme.Text, TextAlignmentOptions.Left, label);
        UITheme.PlaceTopLeft(name.rectTransform, 48f, y, 420f, 80f);

        // ★ 2026-10-25：封蝋のスイッチ（オン＝緑、オフ＝灰）。押すたびに切り替わる。右に「オン／オフ」の文字
        if (UIArt.Get("Kit/toggle_on") != null)
        {
            Image seal = UITheme.NewPanel(parent, Color.white, label + "Toggle", true);
            seal.type = Image.Type.Simple;
            seal.preserveAspect = true;
            UITheme.PlaceTopRight(seal.rectTransform, 190f, y - 4f, 88f, 88f);
            TextMeshProUGUI state = UITheme.NewText(parent, "", 30f, UITheme.Text, TextAlignmentOptions.Left, label + "State");
            UITheme.PlaceTopRight(state.rectTransform, 48f, y, 130f, 80f);
            Button b = seal.gameObject.AddComponent<Button>();
            System.Func<bool> get = label == Text.ScreenShake ? () => GameSettings.ScreenShake
                : label == Text.Vibration ? () => GameSettings.Vibration
                : label == Text.HumanView ? () => GameSettings.HumanView
                : (System.Func<bool>)(() => GameSettings.ReleaseGuide);
            b.onClick.AddListener(() => { set(!get()); RefreshChoices(); });
            toggles.Add((seal, state, get));
            onButton = null;
            offButton = null;
            return;
        }

        onButton = NewButton(parent, Text.On, UITheme.PanelRaised, 30f, () =>
        {
            set(true);
            RefreshChoices();
        });
        UITheme.PlaceTopRight((RectTransform)onButton.transform, 48f + 170f, y, 150f, 80f);
        Pad(onButton, 10f);

        offButton = NewButton(parent, Text.Off, UITheme.PanelRaised, 30f, () =>
        {
            set(false);
            RefreshChoices();
        });
        UITheme.PlaceTopRight((RectTransform)offButton.transform, 48f, y, 150f, 80f);
        Pad(offButton, 10f);
    }

    // ★ 2026-12-08 押せる所を上下に広げる（行の間の隙間の分。横は隣のボタンとの隙間の半分 side）
    static void Pad(Button b, float side)
    {
        float v = Mathf.Max(0f, (RowHeight - 80f) * 0.5f - 2f);
        HitPad.Add((RectTransform)b.transform, side, v, side, v);
    }

    readonly System.Collections.Generic.List<(Image seal, TextMeshProUGUI state, System.Func<bool> get)> toggles =
        new System.Collections.Generic.List<(Image, TextMeshProUGUI, System.Func<bool>)>();

    // 選んでいる方を目立たせる
    void RefreshChoices()
    {
        foreach (var row in choiceRows)
            for (int i = 0; i < row.buttons.Length; i++)
                SetSelected(row.buttons[i], row.get() == i, 28f);
        foreach (var t in toggles)
        {
            bool on = t.get();
            t.seal.sprite = UIArt.Get(on ? "Kit/toggle_on" : "Kit/toggle_off");
            t.state.text = on ? Text.On : Text.Off;
            t.state.color = on ? UITheme.Text : UITheme.SubText;
        }
        int[] choices = GameSettings.FrameRateChoices;
        for (int i = 0; frameRateButtons != null && i < frameRateButtons.Length; i++)
            SetSelected(frameRateButtons[i], GameSettings.FrameRate == choices[i]);
        SetSelected(shakeOnButton, GameSettings.ScreenShake);
        SetSelected(shakeOffButton, !GameSettings.ScreenShake);
        SetSelected(vibrationOnButton, GameSettings.Vibration);
        SetSelected(vibrationOffButton, !GameSettings.Vibration);
        SetSelected(guideOnButton, GameSettings.ReleaseGuide);
        SetSelected(guideOffButton, !GameSettings.ReleaseGuide);
    }

    static void SetSelected(Button button, bool selected, float fontSize = 30f)
    {
        if (button == null) return;
        UITheme.StyleButton(button, selected ? UITheme.Accent : UITheme.PanelRaised,
            selected ? UITheme.Text : UITheme.SubText, fontSize);
    }

    void PreviewSe()
    {
        if (Time.unscaledTime - lastSePreview < SePreviewInterval) return;
        lastSePreview = Time.unscaledTime;
        Sound.Play(Sound.EnemyHit, 1f, AudioManager.Instance != null ? AudioManager.Instance.hitSE : null, 0f);   // 2026-10-26 名前の音があればそれで試し聞き
    }

    void Close()
    {
        Destroy(gameObject);
    }

    // ━━━ データ削除の確認 ━━━
    void ShowConfirm()
    {
        if (confirmDialog != null) return;

        Image dim = UITheme.NewPanel(transform, new Color(0f, 0f, 0f, 0.6f), "ConfirmDim", true);
        dim.sprite = null;
        UITheme.Stretch(dim.rectTransform);
        confirmDialog = dim.gameObject;

        Image box = UITheme.NewPanel(dim.rectTransform, UITheme.PanelRaised, "ConfirmBox", true);
        RectTransform br = box.rectTransform;
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.5f);
        br.pivot = new Vector2(0.5f, 0.5f);
        br.sizeDelta = new Vector2(800f, 560f);

        TextMeshProUGUI title = UITheme.NewText(br, Text.ConfirmTitle, 40f, UITheme.Text, TextAlignmentOptions.Center, "Title");
        UITheme.PlaceTopStretch(title.rectTransform, 40f, 50f, 70f);

        TextMeshProUGUI body = UITheme.NewText(br, Text.ConfirmBody, 28f, UITheme.SubText, TextAlignmentOptions.Center, "Body");
        body.textWrappingMode = TextWrappingModes.Normal;
        UITheme.PlaceTopStretch(body.rectTransform, 40f, 150f, 200f);

        Button no = NewButton(br, Text.ConfirmNo, UITheme.Panel, 32f, HideConfirm);
        RectTransform nr = (RectTransform)no.transform;
        nr.anchorMin = nr.anchorMax = new Vector2(0.5f, 0f);
        nr.pivot = new Vector2(1f, 0f);
        nr.anchoredPosition = new Vector2(-20f, 50f);
        nr.sizeDelta = new Vector2(300f, 100f);

        Button yes = NewButton(br, Text.ConfirmYes, UITheme.Danger, 32f, GameDataReset.DeleteAllAndRestart);
        RectTransform yr = (RectTransform)yes.transform;
        yr.anchorMin = yr.anchorMax = new Vector2(0.5f, 0f);
        yr.pivot = new Vector2(0f, 0f);
        yr.anchoredPosition = new Vector2(20f, 50f);
        yr.sizeDelta = new Vector2(300f, 100f);
    }

    void HideConfirm()
    {
        if (confirmDialog != null) Destroy(confirmDialog);
        confirmDialog = null;
    }

    // ━━━ 部品 ━━━
    static Button NewButton(Transform parent, string label, Color color, float fontSize, UnityAction onClick)
    {
        Image bg = UITheme.NewPanel(parent, color, label + "Button", true);
        Button button = bg.gameObject.AddComponent<Button>();
        UITheme.NewText(bg.rectTransform, label, fontSize, UITheme.Text, TextAlignmentOptions.Center, "Label");
        UITheme.StyleButton(button, color, UITheme.Text, fontSize);
        button.onClick.AddListener(onClick);
        return button;
    }

    static Slider NewSlider(Transform parent)
    {
        RectTransform root = UITheme.NewRect("Slider", parent);
        Slider slider = root.gameObject.AddComponent<Slider>();

        Image track = UITheme.NewPanel(root, UITheme.PanelSunken, "Track", true);
        RectTransform tr = track.rectTransform;
        tr.anchorMin = new Vector2(0f, 0.3f);
        tr.anchorMax = new Vector2(1f, 0.7f);
        tr.offsetMin = tr.offsetMax = Vector2.zero;

        RectTransform fillArea = UITheme.NewRect("FillArea", root);
        fillArea.anchorMin = new Vector2(0f, 0.3f);
        fillArea.anchorMax = new Vector2(1f, 0.7f);
        fillArea.offsetMin = fillArea.offsetMax = Vector2.zero;
        Image fill = UITheme.NewPanel(fillArea, UITheme.Accent, "Fill");
        fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;

        RectTransform handleArea = UITheme.NewRect("HandleArea", root);
        UITheme.Stretch(handleArea, 24f, 0f, 24f, 0f);
        Image handle = UITheme.NewPanel(handleArea, UITheme.Text, "Handle", true);
        handle.sprite = GeneratedSprites.Circle;
        handle.type = Image.Type.Simple;
        handle.preserveAspect = true;
        handle.rectTransform.sizeDelta = new Vector2(52f, 0f);

        // ★ 2026-10-25：木の軌道と真鍮のつまみ（Kit/slider_track・slider_knob）。満たした所は軌道を明るく
        Sprite trackArt = UIArt.Get("Kit/slider_track"), knobArt = UIArt.Get("Kit/slider_knob");
        if (trackArt != null && knobArt != null)
        {
            foreach (Image img in new[] { track, fill })
            {
                img.sprite = trackArt;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = trackArt.rect.height / 26f;
            }
            track.color = new Color(0.55f, 0.5f, 0.45f, 1f);
            fill.color = Color.white;
            handle.sprite = knobArt;
            handle.color = Color.white;
            handle.rectTransform.sizeDelta = new Vector2(64f, 0f);
        }

        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        return slider;
    }

    static string Percent(float v) => Mathf.RoundToInt(v * 100f) + "%";
}
