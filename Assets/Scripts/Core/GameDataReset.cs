using UnityEngine;
using UnityEngine.SceneManagement;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ セーブデータを消して、最初から遊べる状態に戻す（設定画面の「データを削除」）
//
// ① savedata.json と、メモリ上の進行状況（ステージ・図鑑・チュートリアル・物語）を消す（SaveManager.DeleteSave）
// ② 持ち物・お金などを持ったままシーンをまたいで残る係（ホームのシーンに置いてある）を消す。
//    ホームに戻った時に、まっさらな状態で作り直される
// ③ タイトルからやり直す
// 設定（音量など。GameSettings）は端末の設定なので消さない。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class GameDataReset
{
    const string TitleScene = "Title";

    public static void DeleteAllAndRestart()
    {
        if (SaveManager.Instance != null)
            SaveManager.Instance.DeleteSave();
        StealPity.ResetAll();   // ★ 奪う確率の天井の数えも消す（2026-10-22）
        StageStats.Clear();     // ★ ステージごとの記録も消す（2026-10-29）
        SavedBuilds.Clear();    // ★ 保存したビルドも消す（2026-11-01）
        Engravings.ClearFragments();   // ★ 刻印のカケラ（2026-11-01）
        SkillEngravings.ClearFragments();   // ★ スキルの紋のカケラ（2026-11-13）
        SlotLevels.Clear();            // ★ 装備の枠のレベル（2026-11-09）
        AutoDecompose.Reset();         // ★ 自動分解の条件（2026-11-15）

        DestroyIfAlive(InventoryManager.Instance);
        DestroyIfAlive(GameManager.Instance);
        DestroyIfAlive(ShopManager.Instance);
        DestroyIfAlive(DeathShopManager.Instance);
        DestroyIfAlive(SaveManager.Instance);

        Time.timeScale = 1f;
        SceneManager.LoadScene(TitleScene);
    }

    static void DestroyIfAlive(MonoBehaviour manager)
    {
        if (manager != null) Object.Destroy(manager.gameObject);
    }
}
