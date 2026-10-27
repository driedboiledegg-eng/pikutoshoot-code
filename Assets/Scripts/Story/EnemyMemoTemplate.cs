using UnityEngine;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ システムメモの共通テンプレ（Cクラスなど、複数の敵で使い回す）
//
// EnemyProfile.memoTemplate から参照する。各敵は差分の1行だけを自分のメモに書く。
// 情報量は少なめにして、プレイヤーの想像の余白を残す。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[CreateAssetMenu(fileName = "EnemyMemoTemplate", menuName = "Game/Story/EnemyMemoTemplate")]
public class EnemyMemoTemplate : ScriptableObject
{
    public List<EnemyMemo> memos = new List<EnemyMemo>();
}
