using UnityEngine;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ステージごとの記録（2026-10-29。難しさを確かめるため）
//   挑戦した回数・負けた回数・クリアした回数・クリアにかかった時間（いちばん速い・最後）・クリアした時の残りHP（最後）。
//   端末の中だけ（PlayerPrefs）に持つ。デバッグの画面で一覧を見る（DebugPanel）。データの削除で消える。
//   苦戦の助け（FeatureGuide）が「同じステージで何回負けたか」に使う
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class StageStats
{
    const string Key = "stage_stats_v1";

    [System.Serializable]
    public class Entry
    {
        public string stage;
        public int attempts, defeats, clears;
        public float bestTime = -1f, lastTime = -1f, lastHp = -1f;
        public int defeatsInRow;   // 続けて負けた回数（クリアすると0に戻る）
        // ★ 2026-11-19 負けた時のいちばん良い所（負けた画面の「あと n%」と白い線。DefeatRecord）
        public int bestWave = -1;                          // いちばん進んだウェーブ（0 始まり。無ければ -1）
        public float bestLeft = -1f;                       // その時のボスの残りHPの平均（ボスのウェーブでなければ -1）
        public List<string> bestIds = new List<string>();  // その時のボス
        public List<float> bestHps = new List<float>();    // その時のボスごとの残りHP
    }

    [System.Serializable]
    class Store
    {
        public List<Entry> entries = new List<Entry>();
        public string lastStage;
        public bool lastWasDefeat;
    }

    static Store store;
    static float startTime;

    static Store Data
    {
        get
        {
            if (store != null) return store;
            string json = PlayerPrefs.GetString(Key, "");
            store = string.IsNullOrEmpty(json) ? new Store() : (JsonUtility.FromJson<Store>(json) ?? new Store());
            return store;
        }
    }

    static void Save()
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
        PlayerPrefs.Save();
    }

    public static Entry Get(StageData stage) => stage == null ? null : Get(stage.stageName);

    public static Entry Get(string stageName)
    {
        if (string.IsNullOrEmpty(stageName)) return null;
        Entry e = Data.entries.Find(x => x.stage == stageName);
        if (e == null) { e = new Entry { stage = stageName }; Data.entries.Add(e); }
        return e;
    }

    public static IReadOnlyList<Entry> All => Data.entries;
    public static string LastStage => Data.lastStage;
    public static bool LastWasDefeat => Data.lastWasDefeat;

    // 戦いの始め（StageScrollManager.Start）
    public static void OnStart(StageData stage)
    {
        Entry e = Get(stage);
        if (e == null) return;
        e.attempts++;
        startTime = Time.time;
        Save();
    }

    // 負けた（ResultManager.ShowGameOverResult）
    public static void OnDefeat(StageData stage)
    {
        Entry e = Get(stage);
        if (e == null) return;
        e.defeats++;
        e.defeatsInRow++;
        Data.lastStage = e.stage;
        Data.lastWasDefeat = true;
        Save();
    }

    // ★ 2026-11-19 倒れた所を記録する（DefeatRecord.Capture）。
    //   返す値＝これまでのいちばん良い時の、ボスごとの残りHP（同じウェーブ・同じ顔ぶれの時だけ。無ければ null）。
    //   より進んだ（ウェーブが先／同じウェーブで残りHPの平均が少ない）時だけ書きかえる
    public static List<float> NoteProgress(StageData stage, int wave, List<string> ids, List<float> hps)
    {
        Entry e = Get(stage);
        if (e == null) return null;
        if (e.bestIds == null) e.bestIds = new List<string>();
        if (e.bestHps == null) e.bestHps = new List<float>();

        List<float> before = null;
        bool same = e.bestWave == wave && ids.Count > 0 && e.bestIds.Count == ids.Count && e.bestHps.Count == ids.Count;
        for (int i = 0; same && i < ids.Count; i++) if (e.bestIds[i] != ids[i]) same = false;
        if (same) before = new List<float>(e.bestHps);

        float left = -1f;
        if (hps.Count > 0)
        {
            float sum = 0f;
            foreach (float h in hps) sum += h;
            left = sum / hps.Count;
        }
        bool better = wave > e.bestWave
            || (wave == e.bestWave && left >= 0f && (e.bestLeft < 0f || !same || left < e.bestLeft));
        if (better)
        {
            e.bestWave = wave;
            e.bestLeft = left;
            e.bestIds = new List<string>(ids);
            e.bestHps = new List<float>(hps);
            Save();
        }
        return before;
    }

    // クリアした（ResultManager.ShowClearResult）
    public static void OnClear(StageData stage)
    {
        Entry e = Get(stage);
        if (e == null) return;
        float t = Time.time - startTime;
        e.clears++;
        e.defeatsInRow = 0;
        e.lastTime = t;
        if (e.bestTime < 0f || t < e.bestTime) e.bestTime = t;
        PlayerController p = PlayerController.Current;
        e.lastHp = p != null ? p.HPRatio : -1f;
        Data.lastStage = e.stage;
        Data.lastWasDefeat = false;
        Save();
    }

    public static void Clear()
    {
        store = new Store();
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }

    // デバッグの画面の一覧（挑戦の多い順ではなく、記録した順）
    public static string Report()
    {
        if (Data.entries.Count == 0) return "まだ記録がありません";
        System.Text.StringBuilder b = new System.Text.StringBuilder();
        b.AppendLine("ステージ　挑戦／負け／クリア　最速・最後の時間　最後の残りHP");
        foreach (Entry e in Data.entries)
        {
            string best = e.bestTime >= 0f ? $"{e.bestTime:0}秒" : "-";
            string last = e.lastTime >= 0f ? $"{e.lastTime:0}秒" : "-";
            string hp = e.lastHp >= 0f ? $"{e.lastHp * 100f:0}%" : "-";
            string mark = e.defeats > 0 ? $"<color=#C0392B>{e.defeats}</color>" : "0";
            b.AppendLine($"{e.stage}　{e.attempts}／{mark}／{e.clears}　{best}・{last}　{hp}");
        }
        return b.ToString();
    }
}
