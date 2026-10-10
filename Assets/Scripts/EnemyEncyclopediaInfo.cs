using UnityEngine;
using System.Collections.Generic;

// 撃破数に応じて解放される、敵のストーリー1話分
[System.Serializable]
public class EnemyStoryEntry
{
    [Tooltip("この話が解放される撃破数")]
    public int requiredKills = 1;

    [Tooltip("話のタイトル")]
    public string title = "";

    [TextArea(3, 10)]
    public string text = "";
}

// 敵の図鑑用の情報（EnemyControllerに持たせる）
[System.Serializable]
public class EnemyEncyclopediaInfo
{
    [Tooltip("図鑑に表示する名前（空欄ならPrefab名を使う）")]
    public string displayName = "";

    [Tooltip("図鑑用のアイコン（空欄なら敵の見た目のスプライトを使う）")]
    public Sprite icon;

    [Tooltip("図鑑の説明文（遭遇した時点で読める）")]
    [TextArea(2, 5)]
    public string description = "";

    [Tooltip("ボスとして扱うか（BossControllerが付いている敵は自動でボス扱い）")]
    public bool isBoss = false;

    [Tooltip("撃破数に応じて解放される話\n必要撃破数の少ない順に並べてください")]
    public List<EnemyStoryEntry> stories = new List<EnemyStoryEntry>();
}
