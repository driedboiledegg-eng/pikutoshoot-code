using UnityEngine;

// ★ 2026-12-09 鷹の部品の絵（急降下の光の鷹を羽ばたかせる。LightHawk が組む）
//   位置はドット（上が +）。無い部品は丸ごとの絵（DiveStrikeSkill.hawkSprite）で代わりにする
//   ★ 2026-12-10 関節のある鷹（assets/enemies/hawk/spirit。Tools/build_spirit_hawk.py が作る）：羽を内（腕）と外（手）に分け、
//     肩と手首で動かす（開発者「羽が内側と外側で関節で分かれていて、そこの動きが大事」）。左の羽は右の左右反転。
//     folded：羽をたたんだ姿（突進）。位置の数字は rig.json（右の羽の値。左は x を反対に）
[System.Serializable]
public class HawkParts
{
    public Sprite body, head, tail, wingL, wingR;
    public bool Complete => body != null && head != null && tail != null && wingL != null && wingR != null;

    [Header("関節のある鷹（2026-12-10）")]
    public Sprite wingInL, wingInR, wingOutL, wingOutR, folded;
    public Vector2 shoulder = new Vector2(8.33f, 7.5f);   // 肩（右）
    public Vector2 wrist = new Vector2(44.17f, 10.83f);   // 手首（右）
    public Vector2 headAt = new Vector2(0f, 19.58f), tailAt = new Vector2(0f, -29f);
    public Vector2 innerAt = new Vector2(29.58f, -5.42f), outerAt = new Vector2(57.67f, -3.42f);
    public bool Jointed => body != null && head != null && tail != null && wingInL != null && wingInR != null && wingOutL != null && wingOutR != null;
}
