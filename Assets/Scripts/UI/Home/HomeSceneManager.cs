using System.Collections;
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

    // ★ 仮の色のままだった画面の見た目をここで整える（2026-11-14 試作の新しいホーム Home2 は消した）
    styler = HomeUIStyler.Apply(this);
    AchievementPanelUI.Attach(achievementPanel);   // ★ 2026-11-03 実績タブの中身（枠と統計）

    SwitchTab(HomeTab.Expedition);
    FeatureUnlock.InitIfNeeded();
    RefreshLocks();
    StartCoroutine(AfterResult());
}

    // ★ 2026-11-19 結果の画面のボタンから来た時の行き先（ResultReturn）：
    //   負けた画面の「装備」→ ビルドの画面（「もう一度」で同じステージへ）／「強化」→ 強化のタブ／勝った画面の「次へ」→ 次のステージの詳細（2026-11-22 開発者の決定で正式に）
    IEnumerator AfterResult()
    {
        if (!ResultReturn.Take(out ResultReturn.Kind kind, out StageData stage)) yield break;
        yield return null;   // ほかの画面の Start が済んでから
        switch (kind)
        {
            case ResultReturn.Kind.Build:
                EquipmentPanelUI equip = FindObjectOfType<EquipmentPanelUI>(true);
                if (equip == null) break;
                // ★ 2026-12-07 結果の画面の札・おすすめから来た時は、その物の種類で開いて、その物を選んでおく
                object pickData = ResultReturn.TakePick(out string goLabel);
                object pickItem = HomeKinds.OwnedOf(pickData);
                if (pickData is WeaponData) EquipSheets.Kind = 0;
                else if (pickData is SkillData) EquipSheets.Kind = 1;
                else if (pickData is AccessoryData) EquipSheets.Kind = 2;
                equip.OpenPanel();
                if (BuildScreen.Current != null)
                {
                    StageData go = stage;
                    if (go != null) BuildScreen.Current.ShowGo(string.IsNullOrEmpty(goLabel) ? "もう一度" : goLabel, () => StageInfo.Launch(go));
                    if (pickItem != null) BuildScreen.Current.Pick(pickItem);
                }
                break;
            case ResultReturn.Kind.Strengthen:
                SwitchTab(HomeTab.Strengthen);
                break;
            case ResultReturn.Kind.SlotLevel:   // ★ 2026-12-15 負けた画面の「強くなるには」：装備の画面（「もう一度」付き）の上に枠のレベルアップ
            {
                EquipmentPanelUI eq = FindObjectOfType<EquipmentPanelUI>(true);
                if (eq == null) break;
                EquipSheets.Kind = 0;
                eq.OpenPanel();
                if (BuildScreen.Current != null)
                {
                    StageData go = stage;
                    if (go != null) BuildScreen.Current.ShowGo("もう一度", () => StageInfo.Launch(go));
                    BuildScreen.Current.OpenSlotLevels();
                }
                break;
            }
            case ResultReturn.Kind.StageDetail:
                if (stage != null) OpenStageSelectAt(stage);
                break;
        }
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
        if (f == null || FeatureUnlock.IsOpen(f.Value)) return true;
        // ★ 2026-11-15 亡者の市のボタンは売買タブの中にある。亡者の市が先に開いていたら（前の決まりのセーブ）、売買タブも開ける
        return tab == HomeTab.Shop && FeatureUnlock.IsOpen(FeatureUnlock.Feature.DeathShop);
    }

    // 下のタブ：開いていない物は薄く。死神ショップのボタンは、開くまで出さない
    public void RefreshLocks()
    {
        // ★ 2026-11-25 下の帯のタブは無くなった。ホームのボタン（店・図鑑）を薄くするのは HomeMenuView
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
        if (locked != null && !IsTabOpen(tab))
        {
            StoryUI.Ensure();
            StoryUI.Whisper(FeatureUnlock.LockedMessage(locked.Value));
            return;
        }
        Sound.Play(Sound.UiTab, 0.8f);   // ★ 2026-10-26
        currentTab = tab;
        CloseOpenPopups();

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