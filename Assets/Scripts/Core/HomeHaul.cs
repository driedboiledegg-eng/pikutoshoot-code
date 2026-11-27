using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 持ち帰り（2026-11-27。docs/UI_REBUILD.md §4 拠点）
//   戦いで手に入れた物を、拠点で見せるまで覚えておく所。
//   ・入れる：結果の画面が報酬を渡す時（ResultManager.GrantRewards）
//   ・出す：拠点のホームが見えた時（HomeHaulShow がコインと物を飛ばして見せる）
//   見せる前にもう 1 回戦ったら、足して覚える。保存はしない（アプリを閉じたら演出が無いだけ）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class HomeHaul
{
    public struct Item
    {
        public Sprite icon;
        public int rarity;
        public string name;
    }

    public static int Gold { get; private set; }
    public static int Medals { get; private set; }
    public static readonly List<Item> Items = new List<Item>();

    public static bool Pending => Gold > 0 || Medals > 0 || Items.Count > 0;

    public static void Add(int gold, int medals)
    {
        Gold += Mathf.Max(0, gold);
        Medals += Mathf.Max(0, medals);
    }

    public static void AddItem(Sprite icon, int rarity, string name)
    {
        Items.Add(new Item { icon = icon, rarity = rarity, name = name });
    }

    public static void Clear()
    {
        Gold = 0;
        Medals = 0;
        Items.Clear();
    }
}
