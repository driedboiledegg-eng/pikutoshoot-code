using UnityEngine;
using UnityEngine.UI;

// ホーム画面のタブの種類
public enum HomeTab
{
    Shop,        // ショップ
    Achievement, // 実績
    Expedition,  // 討伐（メイン）
    Strengthen,  // 装備強化
    Encyclopedia // 敵キャラ図鑑
}

public class HomeSceneManager : MonoBehaviour
{
    public static HomeSceneManager Instance;

    [Header("=== 各タブのパネル ===")]
    public GameObject shopPanel;
    public GameObject achievementPanel;
    public GameObject expeditionPanel;   // 討伐（メイン）
    public GameObject strengthenPanel;
    public GameObject encyclopediaPanel;

    [Tooltip("ステージ選択パネル（討伐タブのボタンで開く画面）\n" +
             "図鑑からステージへ飛ぶ時にここを開く")]
    public GameObject stageSelectPanel;

    [Header("=== 新しいホームUI（2026-11-04）===")]
    [Tooltip("オン：画像を使わずコードで組む新しいホームUI（HomeShell）。古いシーンの部品（TopBar・BottomNav・MainContent）は隠す")]
    public bool useNewUI = false;   // 2026-11-04 今は古いホーム（新UIは試す時だけオン）
    HomeShell shell;

    // 現在選択中のタブ
    private HomeTab currentTab = HomeTab.Expedition;
    public HomeTab CurrentTab => currentTab;   // ★ 2026-10-29 案内（FeatureGuide）が使う

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
{
    //セーブデータ削除
    //if (SaveManager.Instance != null) SaveManager.Instance.DeleteSave();

    if (SaveManager.Instance != null)
        SaveManager.Instance.ApplyLoadedCurrency();

    // ★ 0章（チュートリアル・3ステージ）を終えていなければ、ホームに来るたびに次の0章のステージへ進む
    Chapter0.EnterIfNeeded(this);

    // ★ ホーム画面に戻ったらホームBGMを再生する
    if (AudioManager.Instance != null)
        Sound.PlayBgm(AudioManager.Instance.homeBGM, Sound.BgmHome);   // ★ 2026-10-26 名前の音があればそれ

    if (useNewUI)
    {
        shell = HomeShell.Attach(this);   // ★ 2026-11-04 新しいホームUI（全部コードで組む）
    }
    else
    {
        // ★ 仮の色のままだった画面の見た目をここで整える
        styler = HomeUIStyler.Apply(this);
        AchievementPanelUI.Attach(achievementPanel);   // ★ 2026-11-03 実績タブの中身（枠と統計）
    }

    SwitchTab(HomeTab.Expedition);
    FeatureUnlock.InitIfNeeded();
    RefreshLocks();
}

    // ━━━ 2026-10-29：まだ開いていない機能（FeatureUnlock）━━━
    static FeatureUnlock.Feature? FeatureOf(HomeTab tab)
    {
        switch (tab)
        {
            case HomeTab.Shop: return FeatureUnlock.Feature.Shop;
            case HomeTab.Achievement: return FeatureUnlock.Feature.Achievement;
            case HomeTab.Strengthen: return FeatureUnlock.Feature.Strengthen;
            case HomeTab.Encyclopedia: return FeatureUnlock.Feature.Encyclopedia;
            default: return null;
        }
    }

    public static bool IsTabOpen(HomeTab tab)
    {
        FeatureUnlock.Feature? f = FeatureOf(tab);
        return f == null || FeatureUnlock.IsOpen(f.Value);
    }

    // 下のタブ：開いていない物は薄く。死神ショップのボタンは、開くまで出さない
    public void RefreshLocks()
    {
        if (shell != null) { shell.RefreshLocks(); return; }
        Transform nav = null;
        foreach (Canvas c in FindObjectsOfType<Canvas>())
        {
            nav = c.transform.Find("BottomNav");
            if (nav != null) break;
        }
        if (nav != null)
        {
            (string name, HomeTab tab)[] buttons =
            {
                ("ShopButton", HomeTab.Shop), ("AchievementButton", HomeTab.Achievement),
                ("StrengthenButton", HomeTab.Strengthen), ("EncyclopediaButton", HomeTab.Encyclopedia),
            };
            foreach (var (name, tab) in buttons)
            {
                Transform t = nav.Find(name);
                if (t == null) continue;
                CanvasGroup g = t.GetComponent<CanvasGroup>();
                if (g == null) g = t.gameObject.AddComponent<CanvasGroup>();
                g.alpha = IsTabOpen(tab) ? 1f : 0.4f;   // 押すと「〜をクリアすると使える」と出る（SwitchTab）
            }
        }
        foreach (Button b in Resources.FindObjectsOfTypeAll<Button>())
            if (b != null && b.name == "DeathShopButton" && b.gameObject.scene.IsValid())
                b.gameObject.SetActive(FeatureUnlock.IsOpen(FeatureUnlock.Feature.DeathShop));
    }

    // ホーム画面の見た目を整える係
    private HomeUIStyler styler;

    // タブを切り替える
    // ★ 2026-10-25：タブを移る時、開いていた画面（装備の変更・詳細・死神の店・ステージ詳細など）を閉じる。
    //   以前は、装備の画面などが別のタブの上に出たままになっていた
    void CloseOpenPopups()
    {
        if (shell != null) { shell.CloseAll(); return; }
        foreach (EquipmentPanelUI p in FindObjectsOfType<EquipmentPanelUI>(true))
            if (p.equipmentPanel != null && p.equipmentPanel.activeSelf) p.ClosePanel();
        OpenPopups.CloseDetails();   // ★ 2026-11-01 詳細と、その上の小さな画面（刻印・まとめて強化・ビルドなど）
        foreach (DeathShopPanelUI p in FindObjectsOfType<DeathShopPanelUI>(true))
            if (p.deathShopPanel != null && p.deathShopPanel.activeSelf) p.ClosePanel();
        foreach (StageSelectManager p in FindObjectsOfType<StageSelectManager>(true))
            if (p.stageDetailPanel != null && p.stageDetailPanel.activeSelf) p.OnCloseDetailButton();
    }

    public void SwitchTab(HomeTab tab)
    {
        // ★ 2026-10-29：まだ開いていないタブは開かず、いつ開くかを伝える
        FeatureUnlock.Feature? locked = FeatureOf(tab);
        if (locked != null && !FeatureUnlock.IsOpen(locked.Value))
        {
            StoryUI.Ensure();
            StoryUI.Whisper(FeatureUnlock.LockedMessage(locked.Value));
            return;
        }
        Sound.Play(Sound.UiTab, 0.8f);   // ★ 2026-10-26
        currentTab = tab;
        CloseOpenPopups();
        if (shell != null) { shell.SwitchTab(tab); return; }   // ★ 2026-11-04 新しいホームUI

        // 全パネルを非表示
        if (shopPanel != null)        shopPanel.SetActive(false);
        if (achievementPanel != null) achievementPanel.SetActive(false);
        if (expeditionPanel != null)  expeditionPanel.SetActive(false);
        if (strengthenPanel != null)  strengthenPanel.SetActive(false);
        if (encyclopediaPanel != null) encyclopediaPanel.SetActive(false);

        // ★ ステージ選択画面は討伐タブの中の画面なので、
        //   他のタブへ移る時は閉じておく
        if (stageSelectPanel != null && tab != HomeTab.Expedition)
            stageSelectPanel.SetActive(false);

        // 選択されたタブのみ表示
        switch (tab)
        {
            case HomeTab.Shop:
                if (shopPanel != null) shopPanel.SetActive(true);
                break;
            case HomeTab.Achievement:
                if (achievementPanel != null) achievementPanel.SetActive(true);
                break;
            case HomeTab.Expedition:
                if (expeditionPanel != null)
                {
                    expeditionPanel.SetActive(true);

                    // ★ タブを開くたびに、最新のセーブ状態で
                    //   ステージ選択画面を表示し直す
                    StageSelectManager stageSelect =
                        expeditionPanel.GetComponentInChildren<StageSelectManager>();
                    if (stageSelect != null)
                        stageSelect.RefreshCurrentView();
                }
                break;
            case HomeTab.Strengthen:
    if (strengthenPanel != null)
    {
        strengthenPanel.SetActive(true);
        // UpgradePanelUIを探して開く
        UpgradePanelUI upgradeUI =
            strengthenPanel.GetComponentInChildren<UpgradePanelUI>();
        if (upgradeUI != null)
            upgradeUI.OpenPanel();
    }
    break;
            case HomeTab.Encyclopedia:
                if (encyclopediaPanel != null) encyclopediaPanel.SetActive(true);
                break;
        }

        // 今いるタブが分かるように、下のタブの色を変える
        if (styler != null) styler.SetTab(tab);

        Debug.Log($"タブ切り替え：{tab}");
    }

    // ★ 図鑑などから、指定したステージを選択した状態で
    //   ステージ選択画面を開く
    public void OpenStageSelectAt(StageData stage)
    {
        if (shell != null) { shell.OpenStageSelectAt(stage); return; }
        SwitchTab(HomeTab.Expedition);

        if (stageSelectPanel != null)
            stageSelectPanel.SetActive(true);

        StageSelectManager stageSelect = expeditionPanel != null
            ? expeditionPanel.GetComponentInChildren<StageSelectManager>()
            : null;
        if (stageSelect != null)
            stageSelect.FocusStage(stage);
    }

    // ボタンから呼ぶ用
    public void OnShopButton()        => SwitchTab(HomeTab.Shop);
    public void OnAchievementButton() => SwitchTab(HomeTab.Achievement);
    public void OnExpeditionButton()  => SwitchTab(HomeTab.Expedition);
    public void OnStrengthenButton()  => SwitchTab(HomeTab.Strengthen);
    public void OnEncyclopediaButton() => SwitchTab(HomeTab.Encyclopedia);
}