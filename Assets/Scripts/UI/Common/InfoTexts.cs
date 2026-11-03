using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 読み物の文面の置き場所（2026-11-03。今は中身が無い「枠」だけ。公開前に本文を入れる）
//   クレジット・利用規約・プライバシーポリシー・遊び方・章の終わり・エンディング。
//   表示は InfoPanel（紙の画面）。設定画面の下の段のボタンから開く
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class InfoTexts
{
    public const string Placeholder = "（準備中）";

    // 版の番号：ProjectSettings の bundleVersion を使う
    public static string Version => "ver " + Application.version;

    public const string CreditsTitle = "クレジット";
    public const string Credits =
        "【音楽・効果音】\n" + Placeholder + "\n\n" +
        "【フォント】\n" + Placeholder + "\n\n" +
        "【絵】\n" + Placeholder + "\n\n" +
        "【開発】\n" + Placeholder;

    public const string TermsTitle = "利用規約";
    public const string Terms = Placeholder;

    public const string PrivacyTitle = "プライバシーポリシー";
    public const string Privacy = Placeholder;

    public const string HowToPlayTitle = "遊び方";
    public const string HowToPlay =
        "【長押しと軌道】\n" + Placeholder + "\n\n" +
        "【スキル】\n" + Placeholder + "\n\n" +
        "【奪う・天井】\n" + Placeholder + "\n\n" +
        "【強化・分解・合成】\n" + Placeholder + "\n\n" +
        "【刻印】\n" + Placeholder + "\n\n" +
        "【死神ショップ】\n" + Placeholder;

    // 章の終わり（章の番号を入れて使う）
    public static string ChapterEndTitle(int chapter) => $"{chapter}章　終わり";
    public static string ChapterEnd(int chapter) => Placeholder;

    public const string EndingTitle = "エンディング";
    public const string Ending = Placeholder;
    public const string EndingNote = "設定の「人間視点」が使えるようになった。";
}
