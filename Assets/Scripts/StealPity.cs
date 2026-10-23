using UnityEngine;

// ★ 奪う確率の「天井」（2026-10-22、docs/DESIGN.md の決まり）
//   同じ物を奪い損ねるたびに確率が少しずつ上がり、奪えたら元に戻る。物ごとに数える（端末に保存）
//   「データを削除」で消す（ResetAll。数えている物の名前を一覧で覚えておく）
public static class StealPity
{
    const string Prefix = "StealPity_";
    const string IndexKey = "StealPity__index";
    const float PerMiss = 0.02f;    // 1回外れるごとに +2%【仮】
    const float MaxBonus = 0.3f;    // 上がるのは最大 +30%

    public static float Bonus(string itemName) =>
        Mathf.Min(MaxBonus, PlayerPrefs.GetInt(Prefix + itemName, 0) * PerMiss);

    public static void Record(string itemName, bool success)
    {
        string key = Prefix + itemName;
        if (success) { PlayerPrefs.DeleteKey(key); return; }
        PlayerPrefs.SetInt(key, PlayerPrefs.GetInt(key, 0) + 1);
        string index = PlayerPrefs.GetString(IndexKey, "");
        if (!("\n" + index + "\n").Contains("\n" + itemName + "\n"))
            PlayerPrefs.SetString(IndexKey, index.Length == 0 ? itemName : index + "\n" + itemName);
    }

    // 「データを削除」の時に呼ぶ
    public static void ResetAll()
    {
        foreach (string n in PlayerPrefs.GetString(IndexKey, "").Split('\n'))
            if (n.Length > 0) PlayerPrefs.DeleteKey(Prefix + n);
        PlayerPrefs.DeleteKey(IndexKey);
        PlayerPrefs.Save();
    }
}
