using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ★ 敵の小さな絵（EnemyBookHero.Icon）を、1 コマに 1 枚ずつ描いて出す（2026-12-27）
//   一覧を開いた時に全部を一度に描くと、画面が止まるため。描き終えた絵は使い回すので、2 回目からはすぐ出る
public class EnemyBookIcon : MonoBehaviour
{
    static readonly List<EnemyBookIcon> waiting = new List<EnemyBookIcon>();
    static int lastFrame = -1;

    EncyclopediaDatabase.EnemyEntry entry;
    Image image;

    public static void Set(Image image, EncyclopediaDatabase.EnemyEntry entry)
    {
        if (EnemyBookHero.IconReady(entry)) { image.sprite = EnemyBookHero.Icon(entry); return; }
        EnemyBookIcon i = image.gameObject.AddComponent<EnemyBookIcon>();
        i.entry = entry; i.image = image;
        image.enabled = false;
        waiting.Add(i);
    }

    void Update()
    {
        if (entry == null || lastFrame == Time.frameCount) return;
        lastFrame = Time.frameCount;
        // 先に頼まれた物（一覧の上の方）から
        while (waiting.Count > 0)
        {
            EnemyBookIcon i = waiting[0];
            waiting.RemoveAt(0);
            if (i == null || i.image == null) continue;
            i.image.sprite = EnemyBookHero.Icon(i.entry);
            i.image.enabled = true;
            i.entry = null;
            break;
        }
    }

    void OnDestroy() => waiting.Remove(this);
}
