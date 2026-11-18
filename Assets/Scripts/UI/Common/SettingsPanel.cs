using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 設定画面（ホームの上の帯の「設定」ボタンから開く。コードで組み立て）
//
//   BGM の音量／効果音の音量／フレームレート（30・60）／画面の揺れ・振動・長押しの攻撃範囲の表示（オン・オフ）
//   一番下に「データを削除」：確認してから、セーブデータを消してタイトルからやり直す（GameDataReset）
// 変えた値はその場で反映・保存する（GameSettings）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SettingsPanel : MonoBehaviour
{
    static class Text
    {
        public const string Title = "設定";
        public const string Close = "閉じる";
        public const string Bgm = "BGM";
        public const string Se = "効果音";
        public const string FrameRate = "フレームレート";
        public const string FrameRateNote = "60 の方がなめらか。30 は電池が長もちする";
        public const string ScreenShake = "画面の揺れ";
        public const string Vibration = "振動";
        public const string ReleaseGuide = "長押しの攻撃範囲";
        public const string DragSensitivity = "ドラッグの感度";
        public const string AutoDecompose = "自動分解";
        public const string AutoDecomposeOpen = "条件を決める";
        public const string AutoSkillIcon = "自動スキルの印";
        public const string On = "オン";
        public const string Off = "オフ";
        public const string HumanView = "人間視点";
        public const string HumanViewNote = "エンディングを見ると切り替えられる";
        public const string HowToPlay = "遊び方";
        public const string Credits = "クレジット";
        public const string Terms = "利用規約";
        public const string Privacy = "プライバシー";
        public const string DeleteData = "データを削除";
        public const string DeleteNote = "すべての進行を消して、最初から遊ぶ";
        public const string ConfirmTitle = "データを削除しますか？";
        public const string ConfirmBody = "持ち物・お金・ステージの進行・図鑑・物語の進行が\nすべて消えて、タイトルに戻ります。\n元に戻せません。";
        public const string ConfirmYes = "削除する";
        public const string ConfirmNo = "やめる";
    }

    const int SortingOrder = 300;          // ホームの画面より手前、案内（StoryUI：400）より奥
    // ★ 2026-11-18：0章の案内の間に開いた時は、案内（StoryUI：400）と入力止め（399）より手前に出す。
    //   設定から開く画面（InfoPanel・DebugPanel）も同じだけ上げる
    const int TutorialOrderBoost = 110;
    public static int OrderBoost => instance != null && instance.boosted ? TutorialOrderBoost : 0;
    bool boosted;
    const float SkipRowHeight = 130f;      // 「チュートリアルをスキップ」の段（0章を終えていない間だけ）
    const float PanelWidth = 880f;
    const float PanelHeight = 1780f;   // 2026-10-25：ドラッグの感度・スキル一覧の送り方・使ったスキルの置き場所を足した。2026-11-03：人間視点と読み物の段を足した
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
        pr.sizeDelta = new Vector2(PanelWidth, PanelHeight + (canSkip ? SkipRowHeight : 0f));

        // ★ 2026-10-25：見出しは赤い帯（Kit/ribbon_heading）、閉じるは×の印（Kit/close）。絵が無ければ以前の文字
        Sprite ribbon = UIArt.Get("Kit/ribbon_heading");
        if (ribbon != null)
        {
            Image band = UITheme.NewPanel(pr, Color.white, "TitleRibbon");
            band.sprite = ribbon;
            band.type = Image.Type.Sliced;
            band.pixelsPerUnitMultiplier = ribbon.rect.height / 110f;
            RectTransform rr = band.rectTransform;
            rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 1f);
            rr.pivot = new Vector2(0.5f, 0.5f);
            rr.anchoredPosition = new Vector2(0f, -70f);
            rr.sizeDelta = new Vector2(480f, 110f);
            TextMeshProUGUI t = UITheme.NewText(rr, Text.Title, 44f, UITheme.LightText, TextAlignmentOptions.Center, "Title");
            UITheme.Stretch(t.rectTransform, 70f, 14f, 70f, 26f);
        }
        else
        {
            TextMeshProUGUI title = UITheme.NewText(pr, Text.Title, 48f, UITheme.Text, TextAlignmentOptions.Left, "Title");
            UITheme.PlaceTopLeft(title.rectTransform, 48f, 40f, 400f, 70f);
        }

        Sprite x = UIArt.Get("Kit/close");
        if (x != null)
        {
            Image xi = UITheme.NewPanel(pr, Color.white, "CloseButton", true);
            xi.sprite = x;
            xi.type = Image.Type.Simple;
            xi.preserveAspect = true;
            Button xb = xi.gameObject.AddComponent<Button>();
            xb.onClick.AddListener(Close);
            UITheme.PlaceTopRight(xi.rectTransform, 28f, 28f, 96f, 96f);
        }
        else
        {
            Button close = NewButton(pr, Text.Close, UITheme.PanelRaised, 30f, Close);
            UITheme.PlaceTopRight((RectTransform)close.transform, 36f, 36f, 180f, 80f);
        }

        float y = 160f;
        AddSliderRow(pr, Text.Bgm, y, GameSettings.BgmVolume, v => GameSettings.BgmVolume = v);
        y += RowHeight;
        AddSliderRow(pr, Text.Se, y, GameSettings.SeVolume, v =>
        {
            GameSettings.SeVolume = v;
            PreviewSe();
        });
        y += RowHeight;
        AddFrameRateRow(pr, y);
        y += RowHeight + 50f;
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
        // ★ 2026-11-15：「スキル一覧を外まで送る」「使ったスキル（置き場所）」の行は消した（今の戦闘画面では使わない）
        AddChoiceRow(pr, Text.AutoSkillIcon, y, GameSettings.AutoSkillIconNames, () => GameSettings.AutoSkillIcon,
            v => GameSettings.AutoSkillIcon = v, out autoIconButtons);

        y += RowHeight;
        // ★ 2026-11-03：人間視点モード（エンディングを見るまでは押せない。見え方の切り替えはまだ無く、スイッチだけ）
        AddOnOffRow(pr, Text.HumanView, y, v => GameSettings.HumanView = v, out Button _, out Button _);
        if (!StoryProgress.EndingSeen)
        {
            TextMeshProUGUI hv = UITheme.NewText(pr, Text.HumanViewNote, 22f, UITheme.SubText, TextAlignmentOptions.Left, "HumanViewNote");
            UITheme.PlaceTopLeft(hv.rectTransform, 48f, y + 60f, 420f, 40f);
            foreach (Transform t in pr) if (t.name.StartsWith(Text.HumanView) && t.name != "HumanViewNote") { Button tb = t.GetComponent<Button>(); if (tb != null) tb.interactable = false; }
        }

        // ★ 2026-11-15：自動分解の設定を開く（強化の分解からも同じ画面が開く）
        y += RowHeight;
        TextMeshProUGUI ad = UITheme.NewText(pr, Text.AutoDecompose, 34f, UITheme.Text, TextAlignmentOptions.Left, "AutoDecompose");
        UITheme.PlaceTopLeft(ad.rectTransform, 48f, y, 300f, 80f);
        Button adb = NewButton(pr, Text.AutoDecomposeOpen, UITheme.PanelRaised, 26f, () => AutoDecomposePanel.Open(transform));
        UITheme.PlaceTopRight((RectTransform)adb.transform, 48f, y, 300f, 80f);

        // ★ 2026-11-18：チュートリアルをスキップ（0章を終えていない間だけ。押すと確認が出る）
        if (canSkip)
        {
            y += RowHeight;
            Button skip = NewButton(pr, TutorialSkip.ButtonLabel, UITheme.PanelRaised, 32f, TutorialSkip.Confirm);
            UITheme.PlaceTopStretch((RectTransform)skip.transform, 48f, y, 90f);
        }

        // 一番下：データを削除
        Image line = UITheme.NewPanel(pr, UITheme.Line, "Line");
        line.sprite = null;
        RectTransform lr = line.rectTransform;
        lr.anchorMin = new Vector2(0f, 0f);
        lr.anchorMax = new Vector2(1f, 0f);
        lr.pivot = new Vector2(0.5f, 0f);
        lr.offsetMin = new Vector2(48f, 0f);
        lr.offsetMax = new Vector2(-48f, 0f);
        lr.anchoredPosition = new Vector2(0f, 320f);
        lr.sizeDelta = new Vector2(lr.sizeDelta.x, 3f);

        // ★ 2026-11-03：読み物の段（遊び方・クレジット・利用規約・プライバシー。中身は InfoTexts。今は枠だけ）
        //   デバッグ（確認用）もこの段。エディタと Development Build の時だけ。【リリースの時に消す】
        var links = new System.Collections.Generic.List<(string label, UnityAction open)>
        {
            (Text.HowToPlay, () => InfoPanel.Open(InfoTexts.HowToPlayTitle, InfoTexts.HowToPlay)),
            (Text.Credits, () => InfoPanel.Open(InfoTexts.CreditsTitle, InfoTexts.Credits)),
            (Text.Terms, () => InfoPanel.Open(InfoTexts.TermsTitle, InfoTexts.Terms)),
            (Text.Privacy, () => InfoPanel.Open(InfoTexts.PrivacyTitle, InfoTexts.Privacy)),
        };
        if (DebugPanel.Enabled) links.Add(("デバッグ", DebugPanel.Open));
        float gap = 12f, lw = (PanelWidth - 96f - gap * (links.Count - 1)) / links.Count;
        for (int i = 0; i < links.Count; i++)
        {
            Button b = NewButton(pr, links[i].label, links[i].label == "デバッグ" ? UITheme.PanelSunken : UITheme.PanelRaised, 24f, links[i].open);
            RectTransform br = (RectTransform)b.transform;
            br.anchorMin = br.anchorMax = new Vector2(0f, 0f);
            br.pivot = new Vector2(0f, 0f);
            br.anchoredPosition = new Vector2(48f + i * (lw + gap), 220f);
            br.sizeDelta = new Vector2(lw, 80f);
        }

        TextMeshProUGUI note = UITheme.NewText(pr, Text.DeleteNote, 24f, UITheme.SubText, TextAlignmentOptions.Center, "DeleteNote");
        UITheme.PlaceBottomStretch(note.rectTransform, 48f, 150f, 50f);

        Button delete = NewButton(pr, Text.DeleteData, UITheme.Danger, 34f, ShowConfirm);
        UITheme.PlaceBottomStretch((RectTransform)delete.transform, 120f, 50f, 90f);

        // 版の番号（右下の隅）
        TextMeshProUGUI ver = UITheme.NewText(pr, InfoTexts.Version, 20f, UITheme.SubText, TextAlignmentOptions.Right, "Version");
        RectTransform vr = ver.rectTransform;
        vr.anchorMin = vr.anchorMax = new Vector2(1f, 0f);
        vr.pivot = new Vector2(1f, 0f);
        vr.anchoredPosition = new Vector2(-24f, 10f);
        vr.sizeDelta = new Vector2(300f, 36f);

        RefreshChoices();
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
            frameRateButtons[i] = b;
        }

        TextMeshProUGUI note = UITheme.NewText(parent, Text.FrameRateNote, 22f, UITheme.SubText, TextAlignmentOptions.Left, "FrameRateNote");
        UITheme.PlaceTopLeft(note.rectTransform, 48f, y + 92f, PanelWidth - 96f, 40f);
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
            Button b = NewButton(parent, names[i], UITheme.PanelRaised, 24f, () =>
            {
                set(choice);
                RefreshChoices();
            });
            UITheme.PlaceTopRight((RectTransform)b.transform, 48f + (names.Length - 1 - i) * 186f, y, 176f, 80f);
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

        offButton = NewButton(parent, Text.Off, UITheme.PanelRaised, 30f, () =>
        {
            set(false);
            RefreshChoices();
        });
        UITheme.PlaceTopRight((RectTransform)offButton.transform, 48f, y, 150f, 80f);
    }

    readonly System.Collections.Generic.List<(Image seal, TextMeshProUGUI state, System.Func<bool> get)> toggles =
        new System.Collections.Generic.List<(Image, TextMeshProUGUI, System.Func<bool>)>();

    // 選んでいる方を目立たせる
    void RefreshChoices()
    {
        foreach (var row in choiceRows)
            for (int i = 0; i < row.buttons.Length; i++)
                SetSelected(row.buttons[i], row.get() == i, 24f);
        foreach (var t in toggles)
        {
            bool on = t.get();
            t.seal.sprite = UIArt.Get(on ? "Kit/toggle_on" : "Kit/toggle_off");
            t.state.text = on ? Text.On : Text.Off;
            t.state.color = on ? UITheme.Text : UITheme.SubText;
        }
        int[] choices = GameSettings.FrameRateChoices;
        for (int i = 0; i < frameRateButtons.Length; i++)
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
