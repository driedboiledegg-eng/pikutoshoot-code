using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

public class EnemySpawner : MonoBehaviour
{
    [Tooltip("画面のどのくらい外から出すか")]
    public float spawnMargin = 6f;

    // Wave開始（StageScrollManagerから呼ばれる）
    // loop：一覧を出し終えたら、また最初から出し続ける（2026-10-30 勝利条件が「生き残れ」「壊せ」の Wave）
    public void StartWaveSpawn(
        WaveData waveData,
        Action onEnemySpawned,
        bool loop = false)
    {
        StopAllCoroutines();
        DismissReinforcements();
        StartCoroutine(SpawnLoop(waveData, onEnemySpawned, loop));
        if (waveData.reinforcements != null && waveData.reinforcements.Exists(p => p != null))
            StartCoroutine(ReinforceLoop(waveData));
    }

    // ━━━ 増援（2026-10-28）━━━
    //   Wave の間、一定の間隔で弱い敵を出し続ける。同時にいられる数まで。
    //   呼ばれた敵と同じ扱い（Wave の撃破数・奪取・お金に数えない）
    readonly List<GameObject> reinforced = new List<GameObject>();

    IEnumerator ReinforceLoop(WaveData wave)
    {
        yield return new WaitForSeconds(Mathf.Max(0f, wave.reinforceDelay));
        while (true)
        {
            while (TutorialHold.SpawnStopped || PlayerController.Downed) yield return null;
            reinforced.RemoveAll(g => g == null);
            if (reinforced.Count < Mathf.Max(1, wave.reinforceMax))
            {
                GameObject prefab = wave.reinforcements[UnityEngine.Random.Range(0, wave.reinforcements.Count)];
                GameObject obj = SpawnEnemy(prefab);
                if (obj != null)
                {
                    EnemyController e = obj.GetComponent<EnemyController>();
                    if (e != null) { e.isSummoned = true; e.goldDrop = 0; }
                    reinforced.Add(obj);
                }
            }
            yield return new WaitForSeconds(Mathf.Max(1f, wave.reinforceInterval));
        }
    }

    // Wave が終わったら増援を止め、残っている増援は消す（倒した扱いにはしない）
    public void StopReinforcements()
    {
        StopAllCoroutines();
        DismissReinforcements();
    }

    // ★ 2026-10-30：勝利条件を満たした時、残っている敵を消す（倒した扱いにはしない。奪取・お金も無し）
    public void DismissWaveEnemies()
    {
        StopReinforcements();
        foreach (EnemyController e in new List<EnemyController>(EnemyController.Active))
        {
            if (e == null || e.isObjective || e.IsDeadNow) continue;
            HitEffectManager.PlayKillEffect(e.transform.position);
            Destroy(e.gameObject);
        }
    }

    void DismissReinforcements()
    {
        foreach (GameObject g in reinforced)
        {
            if (g == null) continue;
            HitEffectManager.PlayKillEffect(g.transform.position);
            Destroy(g);
        }
        reinforced.Clear();
    }

    IEnumerator SpawnLoop(
        WaveData waveData,
        Action onEnemySpawned,
        bool loop)
    {
        if (waveData.inOrder) { yield return SpawnInOrder(waveData, onEnemySpawned, loop); yield break; }

        // 敵のリストを順番通りに並べる
        // 例：EnemyA×3, EnemyB×2 → [A,A,A,B,B]
        List<GameObject> spawnList = new List<GameObject>();

        // ★ 2026-11-01 4章〜：陣形の印（rank）が付いた敵は、隊にまとめて別に出す
        List<List<SquadSlot>> squads = BuildSquads(waveData);
        foreach (EnemySpawnEntry entry in waveData.enemyEntries)
        {
            if (entry.enemyPrefab == null || entry.rank != FormationRank.None || entry.column) continue;
            for (int i = 0; i < entry.count; i++)
                spawnList.Add(entry.enemyPrefab);
        }

        // ★ 2026-10-26：武器もスキルも持たない敵（名もなき民・弱い動物など）は、続いている分を最大3体まとめて一度に出す
        //   （以前は1体ずつ。集団というより1体ずつ相手をしている感じだった）。武器・スキル持ちは今までどおり1体ずつ
        //   0章はチュートリアルの段取りがあるので、今までどおり1体ずつ
        List<List<GameObject>> groups = new List<List<GameObject>>();
        foreach (GameObject prefab in spawnList)
        {
            List<GameObject> last = groups.Count > 0 ? groups[groups.Count - 1] : null;
            bool pack = !Chapter0.IsPlaying && IsUnarmed(prefab);
            if (pack && last != null && last.Count < PackSize && IsUnarmed(last[0])) last.Add(prefab);
            else groups.Add(new List<GameObject> { prefab });
        }

        bool scatter = Scatter;
        if (groups.Count == 0 && squads.Count == 0) yield break;

        // ★ 2026-11-01 登場の演出があるボスは、出る場所を決めておく（斜めから来るか上から来るかで難しさが変わるため）
        //   この Wave に1体なら画面の上の真ん中、2体なら左上と右上
        int bossTotal = 0;
        foreach (GameObject prefab in spawnList) if (HasEntrance(prefab)) bossTotal++;

        // ★ 2026-12-08 登場の演出があるボスは、Wave の始めに全員まとめて出す。
        //   芝居のあるボスは出た瞬間から時間を止めるので、間隔を空けて出すと 2 体目が出るまで止まったまま待ち、
        //   カメラが一度戻ってからもう一度寄っていた（村長と聖職者）。まとめて出せば、登場を続けて見せられる
        if (bossTotal > 0)
        {
            List<GameObject> bosses = spawnList.FindAll(HasEntrance);
            List<GameObject> pair = bosses.FindAll(p => BossMoves.SpawnsSideBySide(p));
            bosses.RemoveAll(p => BossMoves.SpawnsSideBySide(p));
            // 2 人組のボス（樹の巫女と守り人）：横並びで
            for (int k = 0; k < pair.Count; k++)
            {
                Instantiate(pair[k], BossPosition(k, pair.Count, 1.8f), Quaternion.identity);
                onEnemySpawned?.Invoke();
            }
            GameObject caller = null;
            Vector3 callerAt = Vector3.zero;
            for (int k = 0; k < bosses.Count; k++)
            {
                Vector3 at = BossPosition(k, bosses.Count);
                GameObject go = Instantiate(bosses[k], at, Quaternion.identity);
                onEnemySpawned?.Invoke();
                EnemyController ec = go.GetComponent<EnemyController>();
                if (caller == null && ec != null && ec.profile != null && ec.profile.entranceAct == BossEntranceActKind.BeastCall) { caller = go; callerAt = at; }
            }
            foreach (List<GameObject> g in groups) g.RemoveAll(HasEntrance);
            groups.RemoveAll(g => g.Count == 0);
            // ★ 獣を呼ぶボス（獣使い）：同じ Wave の取り巻きを、ボスの周りに一緒に出す（芝居で呼び集める獣が最初からいるように）
            if (caller != null)
            {
                Vector3[] around = { new Vector3(-1.3f, 0.4f, 0f), new Vector3(1.3f, 0.4f, 0f), new Vector3(-0.8f, 1.0f, 0f), new Vector3(0.8f, 1.0f, 0f), new Vector3(0f, 1.4f, 0f) };
                int n = 0;
                foreach (List<GameObject> g in groups)
                    foreach (GameObject prefab in g)
                    {
                        Instantiate(prefab, callerAt + around[n % around.Length] + Vector3.up * (n / around.Length) * 0.6f, Quaternion.identity);
                        onEnemySpawned?.Invoke();
                        n++;
                    }
                groups.Clear();
            }
            if (groups.Count == 0 && squads.Count == 0) yield break;
        }

        // ★ 2026-10-30：壊す Wave は、置物の周りに護衛を最初から並べておく
        //   （上から出てくるのを待つ間に、置物を壊し切ってしまったため）。並べた分は一覧の先頭から使う
        int skip = 0;
        if (waveData.goal == WaveGoal.Destroy && ObjectiveTarget.Active.Count > 0)
        {
            List<GameObject> guards = new List<GameObject>();
            foreach (List<GameObject> g in groups)
            {
                if (guards.Count >= GuardMax(ObjectiveTarget.Active.Count)) break;
                guards.AddRange(g);
                skip++;
            }
            PlaceGuards(guards, onEnemySpawned);
        }

        // 隊を、一覧の途中に等しく挟む（隊 k 個なら、groups を k+1 等分した切れ目に入れる）
        List<int> squadAt = new List<int>();
        for (int k = 0; k < squads.Count; k++)
            squadAt.Add(Mathf.RoundToInt((k + 1) * (groups.Count - skip) / (float)(squads.Count + 1)) + skip);

        bool first = true;
        do
        {
        int nextSquad = 0;
        for (int gi = first ? skip : 0; gi <= groups.Count; gi++)
        {
            // ★ この切れ目に入る隊を出す
            while (nextSquad < squads.Count && squadAt[nextSquad] <= gi)
            {
                while (TutorialHold.SpawnStopped) yield return null;
                while (loop && AliveCount() >= LoopCap) yield return null;
                SpawnSquad(squads[nextSquad++], waveData, onEnemySpawned);
                yield return new WaitForSeconds(waveData.spawnInterval * (scatter ? UnityEngine.Random.Range(0.8f, 1.2f) : 1f));
            }
            if (gi >= groups.Count) break;
            List<GameObject> group = groups[gi];
            // ★ チュートリアルで止めている間は出さない
            while (TutorialHold.SpawnStopped) yield return null;
            // ★ 出し続ける Wave は、画面に敵が多すぎる間は待つ（増え続けないように）
            while (loop && AliveCount() >= LoopCap) yield return null;
            for (int i = 0; i < group.Count; i++)
            {
                // ★ 2026-11-13 1章：弾を撃つ敵（草刈りの娘・漁師・羊飼い・見張り番など）は同時に2体まで。
                //   既にいる Wave に足した分が重なり、5体から撃たれることがあった。減るまで待つ（最長 15 秒）
                if (RangedCapOn && IsRanged(group[i]) && !HasEntrance(group[i]))
                {
                    float until = Time.time + 15f;
                    while (AliveRanged() >= RangedCap && Time.time < until) yield return null;
                }
                GameObject spawned = SpawnEnemy(group[i], i, group.Count);
                if (spawned != null) spawned.GetComponent<EnemyController>()?.ApplySwarmShare(waveData.ShareOf(group[i]));   // ★ 2026-12-15 群れの取り分
                onEnemySpawned?.Invoke();
                // ★ 2026-10-28 2章から：まとめて出す敵も、少しずつずらして出す
                //   ★ 2026-11-13 1章も（0章以外）：同時に3体が重なって出ていたので、0.3〜0.6秒ずつずらす
                if (i < group.Count - 1 && !Chapter0.IsPlaying)
                    yield return new WaitForSeconds(scatter ? UnityEngine.Random.Range(0.1f, 0.45f) : UnityEngine.Random.Range(0.3f, 0.6f));
            }
            // ★ 2章から：出る間隔も少しばらつかせる（±35%）
            float wait = waveData.spawnInterval * (scatter ? UnityEngine.Random.Range(0.65f, 1.35f) : 1f);
            yield return new WaitForSeconds(wait);
        }
        first = false;
        } while (loop);
    }

    // ━━━ 書いた順に出す（2026-12-27 1 章。docs/CHAPTER1_REWORK.md §38）━━━
    //   1 回に出す物＝連れ立った敵（follow）か、隊・列（squad）＋その後ろに付く敵（follow）
    class SpawnStep { public List<SquadSlot> squad; public readonly List<GameObject> follow = new List<GameObject>(); public bool column; }

    static List<SpawnStep> BuildSteps(WaveData wave)
    {
        List<SpawnStep> steps = new List<SpawnStep>();
        foreach (EnemySpawnEntry e in wave.enemyEntries)
        {
            if (e == null || e.enemyPrefab == null || e.count <= 0) continue;
            SpawnStep last = steps.Count > 0 ? steps[steps.Count - 1] : null;
            bool ranked = e.rank != FormationRank.None, column = e.column && !ranked;
            if (ranked || column)
            {
                if (column || last == null || last.squad == null || last.column || last.follow.Count > 0) steps.Add(last = new SpawnStep { squad = new List<SquadSlot>(), column = column });
                for (int i = 0; i < e.count; i++) last.squad.Add(new SquadSlot { prefab = e.enemyPrefab, rank = e.rank, column = column });
                continue;
            }
            if (!e.together || last == null) steps.Add(last = new SpawnStep());
            for (int i = 0; i < e.count; i++) last.follow.Add(e.enemyPrefab);
        }
        return steps;
    }

    IEnumerator SpawnInOrder(WaveData wave, Action onEnemySpawned, bool loop)
    {
        List<SpawnStep> steps = BuildSteps(wave);
        if (steps.Count == 0) yield break;
        do
        {
            foreach (SpawnStep s in steps)
            {
                while (TutorialHold.SpawnStopped) yield return null;
                while (loop && AliveCount() >= LoopCap) yield return null;
                // 弾を撃つ敵が多すぎる間は、連れごと待つ（連れがばらばらにならないように）
                int guns = 0;
                foreach (GameObject g in s.follow) if (IsRanged(g)) guns++;
                if (s.squad != null) foreach (SquadSlot q in s.squad) if (IsRanged(q.prefab)) guns++;
                for (float until = Time.time + 15f; RangedCapOn && guns > 0 && Time.time < until && AliveRanged() > 0 && AliveRanged() + guns > RangedCap;) yield return null;

                float back = 0f;
                if (s.squad != null) { SpawnSquad(s.squad, wave, onEnemySpawned); if (s.column) back = 0.9f + (EnemyTuning.StyleOf(s.squad[0].prefab.name) == EnemyMoveStyle.Row ? 0f : (s.squad.Count - 1) * ColumnGap); }
                bool flip = UnityEngine.Random.value < 0.5f;   // 左右のどちらから来るかは毎回変わる
                for (int i = 0; i < s.follow.Count; i++)
                {
                    int lane = s.squad != null ? 0 : flip ? s.follow.Count - 1 - i : i;
                    GameObject o = SpawnEnemy(s.follow[i], lane, s.squad != null ? 1 : s.follow.Count);
                    if (o != null)
                    {
                        if (s.squad != null) o.transform.position = new Vector3(squadX + (i - (s.follow.Count - 1) * 0.5f) * 1.2f, o.transform.position.y + back, 0f);   // 列のすぐ後ろ
                        o.GetComponent<EnemyController>()?.ApplySwarmShare(wave.ShareOf(s.follow[i]));
                    }
                    onEnemySpawned?.Invoke();
                    if (s.squad == null && i < s.follow.Count - 1) yield return new WaitForSeconds(UnityEngine.Random.Range(0.15f, 0.4f));
                }
                yield return new WaitForSeconds(wave.spawnInterval);
            }
        } while (loop);
    }

    // ━━━ 陣形（2026-11-01 4章〜。Formation）━━━
    float squadX;   // 最後に出した隊・列の、横の真ん中
    struct SquadSlot { public GameObject prefab; public FormationRank rank; public bool column; }

    // rank の付いた敵を、formationSquads 個の隊へ順に配る（同じ列の敵がどの隊にも行き渡るように）
    static List<List<SquadSlot>> BuildSquads(WaveData wave)
    {
        List<List<SquadSlot>> squads = new List<List<SquadSlot>>();
        int n = Mathf.Max(1, wave.formationSquads);
        int dealt = 0;
        foreach (EnemySpawnEntry entry in wave.enemyEntries)
        {
            if (entry.enemyPrefab == null || entry.rank == FormationRank.None) continue;
            for (int i = 0; i < entry.count; i++)
            {
                int k = dealt++ % n;
                while (squads.Count <= k) squads.Add(new List<SquadSlot>());
                squads[k].Add(new SquadSlot { prefab = entry.enemyPrefab, rank = entry.rank });
            }
        }
        // ★ 2026-12-15 隊列：行ごとに 1 本の列（隊と同じく、一覧の途中に挟んで出す）
        foreach (EnemySpawnEntry entry in wave.enemyEntries)
        {
            if (entry.enemyPrefab == null || !entry.column || entry.rank != FormationRank.None || entry.count <= 0) continue;
            List<SquadSlot> col = new List<SquadSlot>();
            for (int i = 0; i < entry.count; i++) col.Add(new SquadSlot { prefab = entry.enemyPrefab, column = true });
            squads.Add(col);
        }
        return squads;
    }

    // 隊を画面の上の外に並べて出す。前衛がいちばん手前（下）、後衛がいちばん奥（上）。いない列は詰める
    void SpawnSquad(List<SquadSlot> slots, WaveData wave, Action onEnemySpawned)
    {
        if (slots == null || slots.Count == 0) return;
        if (slots[0].column) { SpawnColumn(slots, wave, onEnemySpawned); return; }
        float top = spawnMargin;
        Camera cam = Camera.main;
        float halfW = 2.8f;
        CameraAutoZoom zoom = cam != null ? cam.GetComponent<CameraAutoZoom>() : null;
        if (zoom != null) top = zoom.BaseViewTop(cam) + (spawnMargin - 5f);
        if (cam != null && cam.orthographic) halfW = cam.orthographicSize * cam.aspect;
        float cx = (cam != null ? cam.transform.position.x : 0f) + UnityEngine.Random.Range(-halfW * 0.45f, halfW * 0.45f);

        FormationSquad squad = new FormationSquad(wave.formationRowGap);
        squadX = cx;
        int row = 0;
        for (int r = (int)FormationRank.Front; r <= (int)FormationRank.Back; r++)
        {
            List<SquadSlot> line = slots.FindAll(sl => (int)sl.rank == r);
            if (line.Count == 0) continue;
            float y = top + row * wave.formationRowGap;
            for (int j = 0; j < line.Count; j++)
            {
                float x = cx + (j - (line.Count - 1) * 0.5f) * wave.formationColGap;
                GameObject obj = Instantiate(line[j].prefab, new Vector3(x, y + UnityEngine.Random.Range(0f, 0.15f), 0f), Quaternion.identity);
                EnemyController e = obj != null ? obj.GetComponent<EnemyController>() : null;
                if (e != null) { e.ApplySwarmShare(wave.ShareOf(line[j].prefab)); squad.Add(e, line[j].rank); e.formationOffsetX = x - cx; if (e.moveStyle == EnemyMoveStyle.None) e.moveStyle = EnemyMoveStyle.March; }   // ★ 隊はみんな行進して下りる（形を保つ）
                onEnemySpawned?.Invoke();
            }
            row++;
        }
    }

    // ★ 2026-12-15 隊列：画面の上の外に縦一列に並べて出す。先頭がいちばん手前（下）。
    //   FormationSquad で、後ろの敵は前の敵より ColumnGap 分うしろで止まる（追い越さない）。先頭が倒れれば次が先頭になる
    const float ColumnGap = 0.75f;
    void SpawnColumn(List<SquadSlot> slots, WaveData wave, Action onEnemySpawned)
    {
        float top = spawnMargin;
        Camera cam = Camera.main;
        float halfW = 2.8f;
        CameraAutoZoom zoom = cam != null ? cam.GetComponent<CameraAutoZoom>() : null;
        if (zoom != null) top = zoom.BaseViewTop(cam) + (spawnMargin - 5f);
        if (cam != null && cam.orthographic) halfW = cam.orthographicSize * cam.aspect;
        float cx = (cam != null ? cam.transform.position.x : 0f) + UnityEngine.Random.Range(-halfW * 0.35f, halfW * 0.35f);
        FormationSquad squad = new FormationSquad(ColumnGap);
        // ★ 2026-12-26 1 章の農民は、縦ではなく横一列（畝を耕す並び。EnemyFolkMoves）
        if (EnemyTuning.StyleOf(slots[0].prefab.name) == EnemyMoveStyle.Row)
        {
            const float RowGap = 0.95f; float half = (slots.Count - 1) * 0.5f * RowGap, mid = cam != null ? cam.transform.position.x : 0f, room = Mathf.Max(0f, halfW - half - 0.5f);
            squadX = cx = Mathf.Clamp(cx, mid - room, mid + room);
            for (int j = 0; j < slots.Count; j++)
            {
                float off = j * RowGap - half;
                GameObject o = Instantiate(slots[j].prefab, new Vector3(cx + off, top, 0f), Quaternion.identity);
                EnemyController w = o != null ? o.GetComponent<EnemyController>() : null;
                if (w != null) { w.ApplySwarmShare(wave.ShareOf(slots[j].prefab)); squad.Add(w, FormationRank.Front); w.formationOffsetX = off; }
                onEnemySpawned?.Invoke();
            }
            return;
        }
        squadX = cx;
        for (int j = 0; j < slots.Count; j++)
        {
            GameObject obj = Instantiate(slots[j].prefab, new Vector3(cx, top + j * ColumnGap, 0f), Quaternion.identity);
            EnemyController e = obj != null ? obj.GetComponent<EnemyController>() : null;
            if (e != null) { e.ApplySwarmShare(wave.ShareOf(slots[j].prefab)); squad.Add(e, (FormationRank)(j + 1)); }
            onEnemySpawned?.Invoke();
        }
    }

    // 置物1つにつき2体、全部で4体まで
    static int GuardMax(int objectives) => Mathf.Min(4, objectives * 2);

    // 置物の周り（プレイヤーの側）に、土ぼこりと一緒に置く
    void PlaceGuards(List<GameObject> guards, Action onEnemySpawned)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        Vector3 me = player != null ? player.transform.position : Vector3.zero;
        for (int i = 0; i < guards.Count; i++)
        {
            ObjectiveTarget o = ObjectiveTarget.Active[i % ObjectiveTarget.Active.Count];
            if (o == null || guards[i] == null) continue;
            Vector3 c = o.Home;
            Vector3 toMe = (me - c); toMe.z = 0f;
            float baseAngle = toMe.sqrMagnitude > 0.01f ? Mathf.Atan2(toMe.y, toMe.x) : -Mathf.PI * 0.5f;
            // 1体目は置物の左前、2体目は右前（プレイヤーとの間に立つ）
            int side = (i / ObjectiveTarget.Active.Count) % 2 == 0 ? -1 : 1;
            float a = baseAngle + side * UnityEngine.Random.Range(0.5f, 0.9f);
            Vector3 pos = c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * UnityEngine.Random.Range(1.1f, 1.5f);
            GameObject obj = Instantiate(guards[i], pos, Quaternion.identity);
            if (obj == null) continue;
            SkillParticles.Burst(pos, new Color(0.8f, 0.68f, 0.55f, 0.85f), 14, 2.5f, 0.5f, 0.12f, 4f);
            onEnemySpawned?.Invoke();
        }
    }

    const int PackSize = 3;
    const int LoopCap = 10;

    static int AliveCount()
    {
        int n = 0;
        foreach (EnemyController e in EnemyController.Active)
            if (e != null && !e.isObjective && !e.isSummoned && !e.IsDeadNow) n++;
        return n;
    }

    // ★ 2026-11-13 1章は、弾を撃つ敵を同時に RangedCap 体まで
    const int RangedCap = 2;
    static bool RangedCapOn => !Chapter0.IsPlaying && StoryProgress.CurrentStageChapter == 1;
    static bool IsRanged(GameObject prefab)
    {
        if (prefab == null) return false;
        EnemyWeapon w = prefab.GetComponentInChildren<EnemyWeapon>(true);
        return w != null && w.IsRangedAttack;
    }
    static int AliveRanged()
    {
        int n = 0;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.isObjective || e.isSummoned || e.IsDeadNow) continue;
            EnemyWeapon w = e.GetComponentInChildren<EnemyWeapon>(true);
            if (w != null && w.IsRangedAttack) n++;
        }
        return n;
    }

    static bool IsUnarmed(GameObject prefab) =>
        prefab != null && prefab.GetComponentInChildren<EnemyWeapon>(true) == null
        && prefab.GetComponentInChildren<EnemyMeleeWeapon>(true) == null
        && prefab.GetComponent<EnemySkillController>() == null;

    // index / count：まとめて出す時の何体目か（横に散らして、重ならないように）
    // ★ 2026-10-28：2章からは、敵の出る場所をばらけさせる（上の端から端まで・高さもばらばら。2026-10-29 横からはやめた）
    static bool Scatter => !Chapter0.IsPlaying && StoryProgress.CurrentStageChapter >= 2;

    // ★ 2026-12-16 塊で動く敵（鴉・蛙）は、少し前に出た同じ種類のそばに出す（はじめから塊で来る）
    GameObject lastPackPrefab;
    Vector3 lastPackPos;
    float lastPackTime = -99f;
    GameObject SpawnEnemy(GameObject prefab, int index = 0, int count = 1)
    {
        GameObject go = SpawnEnemyAt(prefab, index, count);
        if (go == null || EnemyTuning.StyleOf(prefab.name) != EnemyMoveStyle.Pack && EnemyTuning.StyleOf(prefab.name) != EnemyMoveStyle.Huddle) return go;
        if (prefab == lastPackPrefab && Time.time - lastPackTime < 2.5f)
            go.transform.position = lastPackPos + (Vector3)(UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(0.45f, 0.75f));
        else lastPackPos = go.transform.position;
        lastPackPrefab = prefab;
        lastPackTime = Time.time;
        return go;
    }

    GameObject SpawnEnemyAt(GameObject prefab, int index, int count)
    {
        if (prefab == null) return null;
        if (Scatter) return Instantiate(prefab, ScatterPosition(), Quaternion.identity);

        float x = UnityEngine.Random.Range(-2.5f, 2.5f);
        if (count > 1)
        {
            float lane = 5f / count;
            x = -2.5f + lane * (index + 0.5f) + UnityEngine.Random.Range(-lane * 0.3f, lane * 0.3f);
        }
        // ★ 縦長の画面ではカメラが上下に広く写すので、広がった分だけ上から出す（画面の中に急に現れないように）
        // ★ 2026-10-30：カメラを少し上へずらし、引き気味にしたので、画面の上の辺から測る（spawnMargin 6 は、以前の上の辺 5 の 1 上）
        float y = spawnMargin;
        CameraAutoZoom zoom = Camera.main != null ? Camera.main.GetComponent<CameraAutoZoom>() : null;
        if (zoom != null)
            y = zoom.BaseViewTop(Camera.main) + (spawnMargin - 5f);

        if (count > 1) y += UnityEngine.Random.Range(0f, 0.8f);   // 横一列にならないよう少しずらす
        Vector3 spawnPos = new Vector3(x, y, 0);
        return Instantiate(prefab, spawnPos, Quaternion.identity);
    }

    static bool HasEntrance(GameObject prefab)
    {
        if (prefab == null || Chapter0.IsPlaying) return false;   // 0章は段取りどおり
        EnemyController e = prefab.GetComponent<EnemyController>();
        return e != null && e.profile != null && e.profile.entranceCinematic;
    }

    // 登場の演出があるボスの出る場所：画面の上の辺の少し外。1体なら真ん中、2体なら左右（3体以上は左から右へ等間隔）
    //   gap を渡すと、真ん中に寄せて gap ずつ空けて並べる（2 人組が横並びで出る）
    Vector3 BossPosition(int index, int total, float gap = -1f)
    {
        Camera cam = Camera.main;
        float top = spawnMargin;
        float halfW = 2.8f;
        CameraAutoZoom zoom = cam != null ? cam.GetComponent<CameraAutoZoom>() : null;
        if (zoom != null) top = zoom.BaseViewTop(cam) + (spawnMargin - 5f);
        if (cam != null && cam.orthographic) halfW = cam.orthographicSize * cam.aspect;
        float cx = cam != null ? cam.transform.position.x : 0f;
        float side = halfW * 0.6f;
        float x = total <= 1 ? 0f : Mathf.Lerp(-side, side, index / (float)(total - 1));
        if (gap > 0f) x = (index - (total - 1) * 0.5f) * gap;
        if (total == 1 && StageScenery.BossSpot(out float spot)) top = Mathf.Min(top, spot + 0.35f);
        return new Vector3(cx + x, top, 0f);
    }

    // 画面の外の上から出す（広い幅・高さもばらばら）
    // ★ 2026-10-29：横から出すのはやめた（上からだけ）。そのかわり上の幅を広げた（画面の端より外まで）
    Vector3 ScatterPosition()
    {
        float top = spawnMargin;
        Camera cam = Camera.main;
        float halfW = 2.8f;
        CameraAutoZoom zoom = cam != null ? cam.GetComponent<CameraAutoZoom>() : null;
        if (zoom != null) top = zoom.BaseViewTop(cam) + (spawnMargin - 5f);
        if (cam != null && cam.orthographic) halfW = cam.orthographicSize * cam.aspect;
        Vector3 center = cam != null ? new Vector3(cam.transform.position.x, 0f, 0f) : Vector3.zero;

        float x = UnityEngine.Random.Range(-(halfW + 1.0f), halfW + 1.0f);
        return center + new Vector3(x, top + UnityEngine.Random.Range(0f, 2.5f), 0f);
    }
}