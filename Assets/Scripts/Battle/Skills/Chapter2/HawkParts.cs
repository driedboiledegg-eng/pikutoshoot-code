using UnityEngine;

// ★ 2026-12-09 鷹の部品の絵（assets/enemies/hawk/parts。急降下の光の鷹を羽ばたかせる。LightHawk が組む）
//   位置は layout.json と同じ（ドット。上が +）。無い部品は丸ごとの絵（DiveStrikeSkill.hawkSprite）で代わりにする
[System.Serializable]
public class HawkParts
{
    public Sprite body, head, tail, wingL, wingR;
    public bool Complete => body != null && head != null && tail != null && wingL != null && wingR != null;
}
