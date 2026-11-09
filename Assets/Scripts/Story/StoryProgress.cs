using UnityEngine;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ストーリーの進行状況（docs/STORY_IMPL.md §1）
//
// ・到達した章：解放済みの大陸の番号から計算する（章＝大陸の番号。0章はチュートリアル）
// ・知覚の状態：9章のボスを倒すまでは章から自動で決まり、倒したら「崩壊」で固定（章を戻っても戻らない）
// ・一回きりの出来事（ボス前会話を見た、など）
// StageProgress・EncyclopediaProgress と同じく、ここで一元管理して SaveManager が保存する。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class StoryProgress
{
    // 予兆（Unstable）が始まる章
    public const int UnstableFromChapter = 7;

    static bool broken;
    static bool tutorialDone;
    static readonly HashSet<string> seenBossDialogues = new HashSet<string>();
    static readonly HashSet<string> flags = new HashSet<string>();

    static List<ContinentData> continents;

    // ─── 到達した章（解放済みの一番先の大陸の番号）───
    public static int ReachedChapter
    {
        get
        {
            StorySettings s = StorySettings.Instance;
            if (s.debugOverride) return s.debugChapter;

            List<ContinentData> list = GetContinents();
            int reached = 0;
            for (int i = 0; i < list.Count; i++)
                if (ContinentData.IsUnlocked(list, i))
                    reached = Mathf.Max(reached, list[i].continentNumber);
            return reached;
        }
    }

    // ─── クリアした章の数（1章以降の大陸で、ステージを全部クリアした数。章をクリアするごとの強化に使う）───
    public static int ClearedChapters
    {
        get
        {
            StorySettings s = StorySettings.Instance;
            if (s.debugOverride) return Mathf.Max(0, s.debugChapter - 1);

            int n = 0;
            foreach (ContinentData c in GetContinents())
                if (c != null && c.continentNumber >= 1 && c.IsCleared) n++;
            return n;
        }
    }

    // ─── 知覚の状態（図鑑など、どのステージにもいない時の見え方）───
    public static PerceptionState Perception => PerceptionForChapter(ReachedChapter);

    // あるステージ（章）での見え方。崩壊後はどの章でも崩壊のまま
    public static PerceptionState PerceptionForChapter(int chapter)
    {
        StorySettings s = StorySettings.Instance;
        if (s.debugOverride) return s.debugPerception;
        if (broken) return PerceptionState.Broken;
        return chapter >= UnstableFromChapter ? PerceptionState.Unstable : PerceptionState.Intact;
    }

    public static bool IsBroken => Perception == PerceptionState.Broken;

    // ─── 今いるステージの章と、そこでの見え方（戦闘中に使う）───
    //   選んでいるステージがどの大陸にも入っていない時（テスト用のシーンなど）は、到達した章とみなす
    //   確認用（StorySettings.debugOverride）がONの時は、確認用の章にする
    static StageData cachedStage;
    static int cachedStageChapter = -1;

    public static int CurrentStageChapter
    {
        get
        {
            if (StorySettings.Instance.debugOverride) return StorySettings.Instance.debugChapter;

            StageData stage = GameManager.Instance != null ? GameManager.Instance.currentStageData : null;
            if (stage == null) return ReachedChapter;
            if (Chapter0.Contains(stage)) return 0;   // 0章の大陸は Resources/StageData の外にある
            if (stage == cachedStage && cachedStageChapter >= 0) return cachedStageChapter;

            cachedStage = stage;
            cachedStageChapter = ReachedChapter;
            foreach (ContinentData c in GetContinents())
            {
                if (c != null && c.stages.Contains(stage))
                {
                    cachedStageChapter = c.continentNumber;
                    break;
                }
            }
            return cachedStageChapter;
        }
    }

    public static PerceptionState CurrentStagePerception => PerceptionForChapter(CurrentStageChapter);

    // 今いるステージがチュートリアル（0章）か
    public static bool IsTutorialStage => CurrentStageChapter == 0;

    // 9章のボスを倒した時に呼ぶ（一度きり）
    public static void MarkBroken() => broken = true;

    // ─── チュートリアル（0章）───
    public static bool TutorialDone => tutorialDone;
    public static void MarkTutorialDone() => tutorialDone = true;

    // ─── ボス前会話（初回の一度だけ）───
    public static bool HasSeenBossDialogue(string bossId)
        => !string.IsNullOrEmpty(bossId) && seenBossDialogues.Contains(bossId);

    public static void MarkBossDialogueSeen(string bossId)
    {
        if (!string.IsNullOrEmpty(bossId)) seenBossDialogues.Add(bossId);
    }

    // ─── エンディング（12章の終わりの画面）を見たか（2026-11-03。人間視点モードの鍵）───
    public const string EndingFlag = "ending_seen";
    public static bool EndingSeen => HasFlag(EndingFlag);

    // ─── 一回きりの出来事 ───
    public static bool HasFlag(string flag) => !string.IsNullOrEmpty(flag) && flags.Contains(flag);

    // 印を消す（不具合で付いてしまった印を直す時だけ使う）
    public static void ClearFlag(string flag) { if (!string.IsNullOrEmpty(flag)) flags.Remove(flag); }

    public static void SetFlag(string flag)
    {
        if (!string.IsNullOrEmpty(flag)) flags.Add(flag);
    }

    // 大陸の一覧（番号順）。章の計算に使う
    static List<ContinentData> GetContinents()
    {
        if (continents != null) return continents;
        continents = new List<ContinentData>(Resources.LoadAll<ContinentData>("StageData"));
        continents.Sort((a, b) => a.continentNumber.CompareTo(b.continentNumber));
        return continents;
    }

    // ─── セーブ・ロード用 ───
    public static bool IsBrokenSaved => broken;
    public static List<string> GetSeenBossDialogues() => new List<string>(seenBossDialogues);
    public static List<string> GetFlags() => new List<string>(flags);

    // セーブデータを取り込む（進行は戻さない）
    public static void Restore(bool savedBroken, bool savedTutorialDone,
                               List<string> savedBossDialogues, List<string> savedFlags)
    {
        broken |= savedBroken;
        tutorialDone |= savedTutorialDone;
        if (savedBossDialogues != null)
            foreach (string id in savedBossDialogues) MarkBossDialogueSeen(id);
        if (savedFlags != null)
            foreach (string f in savedFlags) SetFlag(f);
    }

    public static void ResetAll()
    {
        broken = false;
        tutorialDone = false;
        seenBossDialogues.Clear();
        flags.Clear();
    }
}
