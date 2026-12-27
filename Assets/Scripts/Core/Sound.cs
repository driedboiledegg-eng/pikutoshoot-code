using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 名前で鳴らす音（2026-10-26）
//   置き場所：Assets/Resources/Audio/BGM/<名前>.mp3（.wav・.ogg も可）、Assets/Resources/Audio/SE/<名前>.mp3
//   ファイルを置くだけで鳴る（コードを変えなくてよい）。置いていない音は鳴らない
//   （AudioManager に入れてある前の音があれば、そちらを鳴らす）。名前の一覧と鳴る場面は docs/SOUND_LIST.md
//   音量は設定画面の BGM・効果音の音量に従う。同じ音が短い間に重なりすぎないよう、間を空ける
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Sound
{
    // ━━━ BGM ━━━
    public const string BgmHome = "bgm_home";               // ホーム
    public const string BgmTitle = "bgm_title";             // タイトル画面（2026-11-13。無ければホームの曲）
    public const string BgmStory = "bgm_story";             // ストーリーの画面（プロローグ・ボス前会話・章の終わり。2026-11-13。無ければ今の曲のまま）
    public const string BgmBattle = "bgm_battle";           // 戦闘（章ごとの物が無い時）
    public const string BgmBattleCh0 = "bgm_battle_ch0";    // 0章の戦闘
    public const string BgmBattleCh1 = "bgm_battle_ch1";    // 1章の戦闘
    public const string BgmBoss = "bgm_boss";               // ボス・中ボスの Wave

    // ━━━ 画面・操作 ━━━
    public const string UiTap = "ui_tap";                   // ボタンを押した
    public const string UiTab = "ui_tab";                   // ホームの下のタブを切り替えた
    public const string UiEquip = "ui_equip";               // 装備した
    public const string UiUnequip = "ui_unequip";           // 外した
    public const string UiUpgrade = "ui_upgrade";           // 強化できた
    public const string UiDecompose = "ui_decompose";       // 分解した
    public const string UiBuy = "ui_buy";                   // ショップで買った
    public const string UiStamp = "ui_stamp";               // ステージに「討伐済」の判子が押される
    public const string UiUnlock = "ui_unlock";             // ステージが解放される（裏返った瞬間）

    // ━━━ プレイヤーの武器 ━━━
    public const string MeleeSwing = "melee_swing";         // 近接武器を振る
    public const string RangedShot = "ranged_shot";         // 弓などで撃つ
    public const string Throw = "throw";                    // 鍬・槍などを投げる
    public const string ChargeFull = "charge_full";         // 長押しの溜めが満タンになった
    public const string Release = "release";                // 長押しを離して放つ
    public const string Block = "block";                    // 盾・防御武器が弾や攻撃を防いだ（敵の盾も）
    public const string BulletFall = "bullet_fall";         // はじかれた弾が床に落ちる

    // ━━━ 当たる・倒す ━━━
    public const string EnemyHit = "enemy_hit";             // 敵に当たった
    public const string EnemyHitCrit = "enemy_hit_crit";    // 会心で当たった（無ければ enemy_hit）
    public const string HitCombined = "hit_combined";       // 効き目が重なった一撃（2026-11-21。無ければ enemy_hit_crit）
    public const string EnemyDeath = "enemy_death";         // 敵が倒れた
    public const string BossDeath = "boss_death";           // ボス・中ボスが倒れた（無ければ enemy_death）
    public const string EnemyWindup = "enemy_windup";       // 武器を持たない敵が、ひっかく・かみつく前にためる

    // ━━━ プレイヤー ━━━
    public const string PlayerHurt = "player_hurt";         // ダメージを受けた
    public const string PlayerHeal = "player_heal";         // 回復した
    public const string PlayerDeath = "player_death";       // 倒れた（コアが砕ける）

    // ━━━ スキル ━━━
    public const string SkillCast = "skill_cast";           // スキルを使った
    public const string SkillAuto = "skill_auto";           // 自動のスキルが発動した（無ければ skill_cast）
    public const string GateSlam = "gate_slam";             // 門番：槍を地面に叩きつける（登場）
    public const string BellToll = "bell_toll";             // 門番：石突きで自分の鐘を打つ（登場・大技の合図）
    public const string BellChoke = "bell_choke";           // 門番：大技を止められて、鐘の響きがつぶれる
    public const string EnemySkill = "enemy_skill";         // 敵がスキルを使った

    // ━━━ 戦闘の流れ ━━━
    public const string WaveStart = "wave_start";           // Wave が始まる
    public const string BossAppear = "boss_appear";         // ボス・中ボスの Wave が始まる（旗が降りてくる時。ふつうの Wave は wave_start）
    public const string BossName = "boss_name";             // ボスが現れて名前が出る（登場の演出・2.6秒）
    public const string BossNameMid = "boss_name_mid";      // 中ボスが現れて名前が出る（1.7秒。無ければ boss_name）
    public const string Steal = "steal";                    // 敵から奪った
    public const string Pickup = "pickup";                  // 落ちている武器・物を拾った
    public const string Gold = "gold";                      // お金が入った
    public const string JingleClear = "jingle_clear";       // ステージクリア
    public const string JingleGameOver = "jingle_gameover"; // ゲームオーバー

    // ━━━ 戦闘の BGM を選ぶ（2026-11-09）━━━
    // 「ステージ専用 → 舞台 → 章 → 1章 → 全体の共通」の順に、置いてある物を使う。
    //   ステージ専用：bgm_battle_ch<章>_s<何番目>（例：bgm_battle_ch0_s1 は0章の1つ目のステージ）
    //   舞台：bgm_battle_ch<章>_<舞台>（下の StageGroups。例：1章の1〜3は wild）
    //   章の曲が無い章（2〜4章など）は、1章の曲（bgm_battle_ch1）
    static readonly Dictionary<int, string[]> StageGroups = new Dictionary<int, string[]>
    {
        // 1章：1〜3 砂浜・荒れた森・けもの道 ／ 4〜8 村（章の基本の曲 bgm_battle_ch1）／ 9〜11 森 ／ 12 獣のねぐら
        { 1, new[] { "wild", "wild", "wild", null, null, null, null, null, "forest", "forest", "forest", "den" } },
        // 2章：1〜4 草原と川（森の外の草原・花の丘・河原・浅瀬の渡し）／ 5〜7 エルフの森（章の基本の曲 bgm_battle_ch2）／ 8 樹上の里 ／ 9〜11 光る森 ／ 12 世界樹
        { 2, new[] { "meadow", "meadow", "meadow", "meadow", null, null, null, "village", "glow", "glow", "glow", "tree" } },
        // 3章：1〜4・11 渓谷と鉱山（章の基本の曲 bgm_battle_ch3）／ 5〜6 洞窟 ／ 7〜8・10 鍛冶の街 ／ 9・12 溶鉱炉
        { 3, new[] { null, null, null, null, "cave", "cave", "town", "town", "furnace", "town", null, "furnace" } },
        // 4章：1〜2・9 雪原 ／ 3〜5 蒸気の街（章の基本の曲 bgm_battle_ch4）／ 6〜8 鉄道と工場 ／ 10〜12 研究所
        { 4, new[] { "snow", "snow", null, null, null, "rail", "rail", "rail", "snow", "lab", "lab", "lab" } },
        // 5章：1〜2 街道 ／ 3〜4 宿場町 ／ 5〜8 王都と学院（章の基本の曲 bgm_battle_ch5）／ 9 城下町 ／ 10〜12 城
        { 5, new[] { "road", "road", "town", "town", null, null, null, null, "city", "castle", "castle", "castle" } },
        // 6章：1 港 ／ 2〜4 市場・倉庫・酒場（章の基本の曲 bgm_battle_ch6）／ 5〜6 運河の街 ／ 7〜9 裏通り（金庫の地下・裁きの広場・闇市）／ 10〜12 商会の屋敷
        { 6, new[] { "port", null, null, null, "canal", "canal", "alley", "alley", "alley", "mansion", "mansion", "mansion" } },
        // 7章：1 浜 ／ 2〜4・8 密林と毒沼 ／ 5・11・12 戦士の村と広場（章の基本の曲 bgm_battle_ch7）／ 6〜7 火山 ／ 9〜10 採石場と監獄
        { 7, new[] { "beach", "jungle", "jungle", "jungle", null, "volcano", "volcano", "jungle", "prison", "prison", null, null } },
        // 8章：1〜3 国境と巡礼の道 ／ 4・6 修練院と鍛冶の修練場 ／ 5・7 岩場の町と巨獣の骨の谷（章の基本の曲 bgm_battle_ch8）／ 8・11・12 大聖堂 ／ 9〜10 血の泉と聖杯の間
        { 8, new[] { "road", "road", "road", "training", null, "training", null, "cathedral", "blood", "blood", "cathedral", "cathedral" } },
        // 9章：1〜2 巨木の森と草原 ／ 3・5 角の谷と大猿の岩山 ／ 6・8 雷の高原と嵐の断崖 ／ 7・10・11 竜の民の村・竜の参道・竜の門 ／ 4・9・12 古亀の湖・巨獣の墓場・竜の巣（章の基本の曲 bgm_battle_ch9）
        { 9, new[] { "forest", "forest", "canyon", null, "canyon", "storm", "dragon", "storm", null, "dragon", "dragon", null } },
        // 10章：1・6・9 魔力の森・星降る湿原・星の小道 ／ 2・5 朽ちた集落 ／ 3・7・10 繭の洞・根の炉・古い研究所跡 ／ 11 日の社の参道 ／ 4・8・12 双子の沼・環の庭・日の社（章の基本の曲 bgm_battle_ch10）
        { 10, new[] { "forest", "village", "roots", null, "village", "forest", "roots", null, "forest", "roots", "shrine", null } },
        // 11章：1・2・9 錆びた剣の野・骨の原・封印の戦場 ／ 3・5 崩れた砦・塹壕の跡 ／ 6・10 霧の墓地・呪いの鐘楼 ／ 7 廃墟の村 ／ 11 英雄の霊廟 ／ 4・8・12 将軍の陣跡・魔導士の塔跡・大戦の中心（章の基本の曲 bgm_battle_ch11）
        { 11, new[] { "field", "field", "fort", null, "fort", "grave", "ruins", null, "field", "grave", "tomb", null } },
        // 12章（3ステージ）：1 雲の古道 ／ 2・3 精霊の神殿・封印の祭壇（章の基本の曲 bgm_battle_ch12）
        { 12, new[] { "road", null, null } },
    };

    // 今のステージの章（0〜）と何番目（1〜）。分からなければ (-1, 0)
    static (int chapter, int stage) CurrentStage()
    {
        StageData st = GameManager.Instance != null ? GameManager.Instance.currentStageData : null;
        if (st == null) return (-1, 0);
        if (Chapter0.IsPlaying && Chapter0.Continent != null) return (0, Chapter0.Continent.stages.IndexOf(st) + 1);
        ContinentData c = StageInfo.ContinentOf(st);
        return c == null ? (-1, 0) : (c.continentNumber, StageInfo.IndexIn(c, st) + 1);
    }

    public static string[] BattleBgmNames()
    {
        var (ch, no) = CurrentStage();
        List<string> names = new List<string>();
        if (ch >= 0)
        {
            string chName = $"bgm_battle_ch{ch}";
            names.Add($"{chName}_s{no}");
            if (StageGroups.TryGetValue(ch, out string[] g) && no >= 1 && no <= g.Length && g[no - 1] != null) names.Add($"{chName}_{g[no - 1]}");
            names.Add(chName);
        }
        if (ch != 0) names.Add(BgmBattleCh1);
        names.Add(BgmBattle);
        return names.ToArray();
    }

    // ボスの曲：「ステージ専用 → 章 → 全体の共通」（例：bgm_boss_ch1_s4 は1章4つ目の門番）
    public static string[] BossBgmNames()
    {
        var (ch, no) = CurrentStage();
        return ch >= 0 ? new[] { $"bgm_boss_ch{ch}_s{no}", $"bgm_boss_ch{ch}", BgmBoss } : new[] { BgmBoss };
    }

    // 戦闘の BGM を流す。その曲に重ねる音「<曲の名前>_boss」があれば、音量0で同じ瞬間から一緒に流しておく（ボスの Wave で上げる）
    public static void PlayBattleBgm(AudioClip fallback)
    {
        if (AudioManager.Instance == null) return;
        foreach (string n in BattleBgmNames())
        {
            AudioClip c = Clip("BGM", n);
            if (c != null) { AudioManager.Instance.PlayBGMWithLayer(c, Clip("BGM", n + "_boss")); return; }
        }
        AudioManager.Instance.PlayBGM(fallback);
    }

    // ボスの Wave：今の曲に重ねる音があれば 2秒で上げる（曲は変えず、重厚にする。0章）。
    //   無ければボスの曲（BossBgmNames の順）に切り替える。どれも無ければ false
    public static bool StartBossBgm()
    {
        if (AudioManager.Instance == null) return false;
        if (AudioManager.Instance.RaiseLayer(2f)) return true;
        foreach (string n in BossBgmNames())
        {
            AudioClip c = Clip("BGM", n);
            if (c != null) { AudioManager.Instance.CrossfadeBGM(c, 2f); return true; }   // 2秒で入れ替える（急に変わらないように）
        }
        return false;
    }

    // ボスの第2形態：「<ボスの曲>_p2」（例：bgm_boss_ch12_s3_p2）があれば 2秒で切り替える。無ければ今の曲のまま（false）
    public static bool StartPhase2Bgm()
    {
        if (AudioManager.Instance == null) return false;
        var (ch, no) = CurrentStage();
        if (ch < 0) return false;
        AudioClip c = Clip("BGM", $"bgm_boss_ch{ch}_s{no}_p2");
        if (c == null) return false;
        AudioManager.Instance.CrossfadeBGM(c, 2f);
        return true;
    }

    // ━━━ 読み込み ━━━
    static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    static readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();

    public static AudioClip Clip(string folder, string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        string key = folder + "/" + name;
        if (cache.TryGetValue(key, out AudioClip c)) return c;
        c = Resources.Load<AudioClip>("Audio/" + key);
        cache[key] = c;   // 無い物も覚える（毎回探さない）
        return c;
    }

    public static bool Has(string name) => Clip("SE", name) != null;

    // ━━━ 効果音 ━━━
    // fallback：名前の音が無い時に鳴らす前の音（AudioManager の物）。minInterval：同じ音を続けて鳴らす間隔
    // ★ 2026-11-09：分解の音（ui_decompose）は最後にお金の「ティン」が入っているので、同じフレームのお金の音は鳴らさない
    //   （分解とお金が入るのは同じ瞬間。お金の音が先に来る画面もあるので、その時は鳴り始めたお金の音を止める）
    static int decomposeFrame = -1, goldFrame = -1;
    static AudioSource goldSource;

    public static void Play(string name, float volume = 1f, AudioClip fallback = null, float minInterval = 0.05f, float pitchJitter = 0.06f)
    {
        if (name == Gold && Time.frameCount == decomposeFrame) return;
        AudioClip clip = Clip("SE", name);
        if (clip == null) clip = fallback;
        if (clip == null) return;
        float now = Time.unscaledTime;
        if (lastPlayed.TryGetValue(name, out float t) && now - t < minInterval) return;
        lastPlayed[name] = now;
        // ★ 2026-11-09：ジングル（jingle_ で始まる音）は曲なので高さを揺らさない（揺らすと前の音と音程がずれて濁る）。
        //   鳴らす時は、鳴っている他の効果音をすばやく小さくする（ボスが倒れる音などと重なって音が割れないように）
        bool jingle = name.StartsWith("jingle_");
        // 倒れる音は演出（1.3秒で砕ける）に時間を合わせてあるので、ずれないよう揺れを小さく
        if (name == PlayerDeath) pitchJitter = Mathf.Min(pitchJitter, 0.02f);
        AudioSource used = Player.Instance.PlayOneShot(clip, volume, jingle ? 0f : pitchJitter);
        if (jingle) Player.Instance.DuckOthers(used, 0.25f, 0.08f);
        // 判子は Wave の始まりで角笛（wave_start・boss_appear）と重なって埋もれるので、鳴る瞬間だけ他の音を 1/3（-9dB）にし、0.15秒後から 0.2秒で戻す
        if (name == UiStamp) Player.Instance.DuckBriefly(used, 0.355f, 0.15f, 0.2f);
        if (name == Gold) { goldFrame = Time.frameCount; goldSource = used; }
        if (name == UiDecompose && clip.name == UiDecompose)
        {
            decomposeFrame = Time.frameCount;
            if (goldFrame == Time.frameCount && goldSource != null) goldSource.Stop();
        }
    }

    // 1つ目が無ければ2つ目（会心の音 → ふつうの音、など）
    public static void PlayFirst(string first, string second, float volume = 1f, AudioClip fallback = null, float minInterval = 0.05f)
        => Play(Has(first) ? first : second, volume, fallback, minInterval);

    // ━━━ BGM ━━━
    // names の中で最初に見つかった物を流す。どれも無ければ fallback（ステージに設定してある物など）
    public static void PlayBgm(AudioClip fallback, params string[] names)
    {
        if (AudioManager.Instance == null) return;
        foreach (string n in names)
        {
            AudioClip c = Clip("BGM", n);
            if (c != null) { AudioManager.Instance.PlayBGM(c); return; }
        }
        AudioManager.Instance.PlayBGM(fallback);
    }

    // ★ 2026-11-13 ストーリーの画面の曲：開く時に StartStoryBgm、閉じる時に EndStoryBgm（元の曲に戻る）。bgm_story が無ければ何もしない
    public static void StartStoryBgm()
    {
        if (AudioManager.Instance == null) return;
        AudioClip c = Clip("BGM", BgmStory);
        if (c != null) AudioManager.Instance.PlayStoryBGM(c);
    }

    public static void EndStoryBgm()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.EndStoryBGM();
    }

    // ━━━ 鳴らす係（音を重ねて鳴らせるよう、いくつかの AudioSource を順に使う）━━━
    class Player : MonoBehaviour
    {
        static Player instance;
        readonly List<AudioSource> sources = new List<AudioSource>();
        int next;
        const int Count = 10;
        float listenerCheck;

        void Update()
        {
            // 同じシーンの中でカメラ（AudioListener）が入れ替わった時も、リミッターを付け直す
            listenerCheck -= Time.unscaledDeltaTime;
            if (listenerCheck <= 0f) { listenerCheck = 1f; AttachLimiter(); }
        }

        public static Player Instance
        {
            get
            {
                if (instance != null) return instance;
                GameObject g = new GameObject("SoundPlayer");
                DontDestroyOnLoad(g);
                instance = g.AddComponent<Player>();
                for (int i = 0; i < Count; i++)
                {
                    AudioSource s = g.AddComponent<AudioSource>();
                    s.playOnAwake = false;
                    instance.sources.Add(s);
                }
                g.AddComponent<UiTapListener>();
                return instance;
            }
        }

        public AudioSource PlayOneShot(AudioClip clip, float volume, float pitchJitter)
        {
            AudioSource s = sources[next];
            next = (next + 1) % sources.Count;
            s.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            s.volume = Mathf.Clamp01(volume) * GameSettings.SeVolume;
            s.PlayOneShot(clip);
            return s;
        }

        // except 以外の、鳴っている音を time 秒で今の大きさの to 倍にする（次にその場所で鳴らす時に大きさは戻る）
        public void DuckOthers(AudioSource except, float to, float time)
        {
            foreach (AudioSource s in sources)
                if (s != except && s.isPlaying) StartCoroutine(Duck(s, to, time));
        }

        // except 以外の、鳴っている音をすぐ to 倍にし、hold 秒後から release 秒で元へ戻す（その間に別の音で使われたら戻さない）
        public void DuckBriefly(AudioSource except, float to, float hold, float release)
        {
            foreach (AudioSource s in sources)
                if (s != except && s.isPlaying) StartCoroutine(DuckBack(s, to, hold, release));
        }

        // 下げている途中の元の大きさと、何回目の下げか（続けて下げた時も、最初の大きさへ戻すため）
        static readonly Dictionary<AudioSource, float> duckFrom = new Dictionary<AudioSource, float>();
        static readonly Dictionary<AudioSource, int> duckId = new Dictionary<AudioSource, int>();

        static IEnumerator DuckBack(AudioSource s, float to, float hold, float release)
        {
            float from = duckFrom.TryGetValue(s, out float f) ? f : s.volume;
            int id = (duckId.TryGetValue(s, out int i) ? i : 0) + 1;
            duckFrom[s] = from; duckId[s] = id;
            float v = from * to;
            s.volume = v;
            for (float t = 0f; t < hold + release; t += Time.unscaledDeltaTime)
            {
                yield return null;
                // 新しく下げ直された・別の音で使われて大きさが変わった時は、ここでやめる
                if (duckId[s] != id) yield break;
                if (!Mathf.Approximately(s.volume, v)) { duckFrom.Remove(s); yield break; }
                v = t < hold ? from * to : Mathf.Lerp(from * to, from, (t - hold) / release);
                s.volume = v;
            }
            s.volume = from;
            duckFrom.Remove(s);
        }

        static IEnumerator Duck(AudioSource s, float to, float time)
        {
            float from = s.volume;
            for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
            {
                s.volume = Mathf.Lerp(from, from * to, t / time);
                yield return null;
            }
            s.volume = from * to;
        }
    }

    // ━━━ ボタンを押した音：どの画面のボタンでも、押した瞬間に ui_tap ━━━
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        _ = Player.Instance;
        AttachLimiter();
        SceneManager.sceneLoaded += (s, m) => AttachLimiter();
    }

    // ━━━ 出口のリミッター（2026-11-09）━━━
    // 全部の音（BGM も効果音も）が最後に通る AudioListener に付け、-1dB を超えそうな瞬間だけ素早く小さくして 0.1秒で戻す。
    // 音がたくさん重なった時（ボスの登場の音に判子が重なる、など）に「バリッ」と割れないように。普段の大きさは変わらない
    public static bool LimiterOn = true;

    static void AttachLimiter()
    {
        AudioListener l = Object.FindObjectOfType<AudioListener>();
        if (l != null && l.GetComponent<OutputLimiter>() == null) l.gameObject.AddComponent<OutputLimiter>();
    }

    class OutputLimiter : MonoBehaviour
    {
        const float Ceiling = 0.891f;      // -1dB
        const float ReleaseSec = 0.1f;
        float gain = 1f, release;
        bool on = true;

        void Awake() { release = 1f - Mathf.Exp(-1f / (Mathf.Max(8000, AudioSettings.outputSampleRate) * ReleaseSec)); }
        void Update() { on = LimiterOn; }   // 音の処理は別の場所で動くので、ここで写しておく

        // 音の処理（Unity の音の流れの中で呼ばれる。Unity の他の機能は使わない）
        void OnAudioFilterRead(float[] data, int channels)
        {
            if (!on) return;
            for (int i = 0; i < data.Length; i += channels)
            {
                float peak = 0f;
                for (int c = 0; c < channels; c++) { float a = Mathf.Abs(data[i + c]); if (a > peak) peak = a; }
                float want = peak * gain > Ceiling ? Ceiling / peak : 1f;
                if (want < gain) gain = want;                 // 超えそうなら、すぐ下げる
                else gain += (1f - gain) * release;           // 戻す時はゆっくり
                for (int c = 0; c < channels; c++)
                {
                    float v = data[i + c] * gain;
                    // 念のため、上限の近くは柔らかく丸める（急に切ると音が濁る）
                    if (v > 0.95f) v = 0.95f + 0.05f * (float)System.Math.Tanh((v - 0.95f) / 0.05f);
                    else if (v < -0.95f) v = -0.95f - 0.05f * (float)System.Math.Tanh((-v - 0.95f) / 0.05f);
                    data[i + c] = v;
                }
            }
        }
    }

    class UiTapListener : MonoBehaviour
    {
        static readonly List<RaycastResult> hits = new List<RaycastResult>();

        void Update()
        {
            bool down = Input.touchCount > 0 ? Input.GetTouch(0).phase == TouchPhase.Began : Input.GetMouseButtonDown(0);
            if (!down || EventSystem.current == null) return;
            if (!Has(UiTap)) return;
            Vector2 pos = Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
            hits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = pos }, hits);
            if (hits.Count == 0) return;
            Selectable sel = hits[0].gameObject.GetComponentInParent<Selectable>();
            if (sel != null && sel.interactable && sel is Button) Play(UiTap, 0.8f);
        }
    }
}
