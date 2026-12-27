using System.Collections.Generic;
using UnityEngine;
using System.Collections;

// ★ 猪：幻猪の突進（2026-10-22。2026-11-14 作り直し）
//   型：「弱いけど軽い」。役は「一直線に止める」（ダメージはおまけ）
//   プレイヤーが使う：狙った方向へ幻の猪を走らせる。通った敵にダメージ＋すくませる（はじき飛ばさない。プレイヤーは動かない）
//     ため 1.3 秒（2026-11-14 作り直し）：足元の魔法陣に加えて、使い手の後ろ 1.4 に赤い獣の魔法陣が 3 段階で現れ、合わせて幻の猪が 1/3 ずつせり上がる → 魔法陣が弾けて、魔法陣の位置から指の所へ突撃。2 頭なら魔法陣も矢印も 2 つ
//   ★ 2026-12-14 演出の作り直し（開発者「発動系は押したのに発動しなかったにならないように。突進のようなすくませるのが目的の物はすぐ出す」）
//     自分のため 1.3 → 0.3 秒。後ろに獣の魔法陣が一気に描かれ、その縁から猪の絵のかけら（3×2）が吸い寄せられて組み上がる（鷹と同じ組み上がり方を短く）
//     → 前足で地面を蹴って（土ぼこり・小さな揺れ・目が光る）すぐ突撃。敵の猪は今まで通り（猪本体が地面をかいて突っ込む）
//   敵が使う：猪本体が、かがんで地面をかき（0.8 秒）→ 赤い帯と足元の赤い輪で予告（1 秒。向きはここで決める）→ 突っ込む。
//     当たったら跳ね返って 1 秒ふらつく（反撃の時間）。予告の間に倒す・すくませると取りやめ（敵のスキルはプレイヤーの武器では防げない）
//   Lv3：幻猪 2 頭（±12 度）／敵は突進の距離 +30%　Lv5：2 回までためられる（SkillBase のストック。MaxStocks）
//   ★ 2026-12-08 プレイヤーの火力を抑え、押し返し＋すくみを主に（3 つ付けると適当に使うだけで倒し切れた）。
//     ダメージは前の約 4 割（SkillData）、通った敵を走る向きへ押し返す（PushFor。ボスは押されにくい）。CT 8〜7・MP 15〜11。
//     敵の猪の突進のダメージは前のまま（EnemyDamage の表）
public class BoarChargeSkill : DragSkillBase
{
    public override SkillChannel Channels => SkillChannel.Damage | SkillChannel.Status | SkillChannel.Range;   // ★ 2026-11-13 紋の経路（2026-11-14 Range を足す）
    protected override bool StunCancelsWindup => true;   // ★ 2026-11-14 §1-6 予告の間にすくんだら取りやめ
    protected override bool EnemyUsesCircle => false;    // ★ 2026-11-14 §1-4 動物は魔法陣を出さない

    // ★ 2026-10-31 選んでいる間に白く点滅させる相手（SkillTargetHighlight）
    public override void CollectHighlights(System.Collections.Generic.List<Component> into)
    {
        // 魔法陣の位置から狙った所へ走る帯に入る相手（魔法陣の数だけ）
        float len = LeveledRadius(distance);
        Vector2 d = DirToTarget;
        Vector3 target = Target;
        Vector3[] offs = SpotOffsets(d, BoarCount);
        foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, len + hitRadius + 1.5f))
        {
            foreach (Vector3 off in offs)
            {
                Vector2 o = CasterPosition + off;
                Vector2 l = ((Vector2)(target - (Vector3)o)).normalized;
                Vector2 p = (Vector2)c.transform.position - o;
                float along = Vector2.Dot(p, l);
                if (along < -hitRadius || along > len + hitRadius) continue;
                if (Mathf.Abs(l.x * p.y - l.y * p.x) <= hitRadius + 0.45f) { into.Add(c); break; }
            }
        }
    }

    // ★ 2026-11-14 ための演出：共通の魔法陣を獣の魔法陣にし（Emerge 側の魔法陣は出さない）、光の柱・光の線は出さない
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Beast;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override bool BodyOnly => IsEnemyCast && DrawnCaster != null && DrawnCaster.IsBoar;   // ★ 2026-12-26 コードで描く猪：光の輪を出さない
    public override bool PlayerUsesRange => true;      // 強化の画面に「範囲」を出す

    // ★ 敵が使う時の「ため」とモーション
    protected override float DefaultEnemyWindup => 0f;  // 自分で予告する／ためは無し
    [Header("=== 幻猪の突進 ===")]
    [Tooltip("幻の猪の絵（猪の組み上げた姿）")]
    public Sprite phantomSprite;
    [Tooltip("幻の猪の大きさ（ワールド単位の幅。魔法陣の縁に収まるくらい）")]
    public float phantomSize = 1.0f;
    [Tooltip("走る速さ")]
    public float speed = 11f;
    [Tooltip("走る距離（レベルの rangeMultiplier を掛ける）")]
    public float distance = 8f;
    [Tooltip("当たり判定の半径")]
    public float hitRadius = 0.6f;
    // ★ 2026-11-13 通った敵をすくませる秒数（Lv1-2 1.2、Lv3-4 1.5、Lv5 1.8。ボスは半分）。「一直線に止める」役
    static float StunFor(int level) => level >= 5 ? 1.8f : level >= 3 ? 1.5f : 1.2f;
    static int Boars(int level) => level >= 3 ? 2 : 1;
    // ★ 2026-12-08 通った敵を走る向きへ押し返す強さ（SkillEffects.Push の倍率。8 ≒ 1.1 マス）
    static float PushFor(int level) => level >= 5 ? 10f : level >= 3 ? 9f : 8f;
    // ★ 2026-12-08 敵の猪のダメージは、プレイヤーの火力を下げる前の表のまま（1 章の難しさを変えない）
    static readonly float[] EnemyBase = { 20f, 24f, 28f, 32f, 36f };
    static readonly float[] EnemyAttackRef = { 0.8f, 0.9f, 1f, 1.1f, 1.2f };
    float EnemyDamage()
    {
        int i = Mathf.Clamp(currentLevel, 1, 5) - 1;
        float attack = caster != null ? caster.AttackPower : 0f;
        return (EnemyBase[i] + attack * EnemyAttackRef[i]) * slotMul;
    }
    protected override int MaxStocks => !IsEnemyCast && currentLevel >= 5 ? 2 : 1;   // ★ 2026-11-14 Lv5：2 回までためられる
    public Color phantomColor = new Color(1f, 0.6f, 0.3f, 0.75f);

    [Header("=== 敵が使う時（猪本体が突っ込む） ===")]
    [Tooltip("かがんで地面をかく時間（秒）")]
    public float chargeWindup = 0.8f;
    [Tooltip("赤い予告の時間（秒）。向きはこの始めに決める")]
    public float warnDuration = 1.0f;
    [Tooltip("突っ込む距離")]
    public float enemyDistance = 5f;
    [Tooltip("突っ込む速さ")]
    public float enemySpeed = 9f;
    [Tooltip("プレイヤーに当たった後、ふらつく秒数（反撃の時間）")]
    public float staggerTime = 1f;

    // ━━━ プレイヤーのため（1.3 秒）★ 2026-11-14 作り直し ━━━
    //   プレイヤーの後ろ（狙う向きの反対）に赤い獣の魔法陣が 3 段階（外の輪 → 星形 → 芯）で現れ、それに合わせて幻の猪が 1/3 ずつ「どん・どん・どん」とせり上がる。
    //   でき上がると魔法陣が弾けて突撃。2 頭（Lv3）なら魔法陣を 2 つ同時に（左右にずらして）。狙いの矢印も魔法陣の数だけ、魔法陣の位置から指の所へ
    protected override float PlayerChargeTime => 0.3f;   // ★ 2026-12-14 1.3 → 0.3（すくませるのが目的なので、押したらすぐ走る）
    protected override Vector2 CastAim => fireDirection.sqrMagnitude > 0.0001f ? fireDirection : base.CastAim;
    readonly List<SkillCastFx.Emerging> emergings = new List<SkillCastFx.Emerging>();
    readonly List<MagicCircleFx> circles = new List<MagicCircleFx>();
    Coroutine windup;
    // ★ 2026-12-26 自分が使う時は、淡い青の光の猪と青い魔法陣（赤は敵の攻撃の色）。絵はコードで描く（PhantomBoarArt）
    static Color Red => PhantomBoarArt.On ? PhantomBoarArt.Tone : new Color(1f, 0.25f, 0.2f, 0.9f);
    Color BodyColor => PhantomBoarArt.On ? PhantomBoarArt.Body : phantomColor;
    Sprite BodySprite(Vector2 dir) => PhantomBoarArt.On ? PhantomBoarArt.Brace(dir) : phantomSprite;

    static Vector2[] LanesOf(Vector2 d, int level) => level >= 3 ? new[] { Rotate(d, 12f), Rotate(d, -12f) } : new[] { d };
    Vector2[] Lanes(Vector2 d) => LanesOf(d, currentLevel);
    Vector2 AimDir => fireDirection.sqrMagnitude > 0.0001f ? fireDirection.normalized : Vector2.up;
    int BoarCount => Boars(currentLevel);

    // 魔法陣の場所：使い手の後ろ（狙う向きの反対）0.9。2 頭は左右に 0.5 ずらす
    static Vector3[] SpotOffsets(Vector2 d, int n)
    {
        Vector2 back = -d.normalized, side = new Vector2(-d.y, d.x).normalized;
        Vector3[] r = new Vector3[n];
        for (int i = 0; i < n; i++)
            r[i] = (Vector3)(back * 1.9f + side * (n > 1 ? (i == 0 ? -0.6f : 0.6f) : 0f));   // 2026-11-14 0.9 → 1.4 → 1.9（もう少し後ろ）
        return r;
    }
    Vector3 Target => dragWorldSet ? AimWorld : (NearestOpponent() != null ? NearestOpponent().position : CasterPosition + (Vector3)(AimDir * 4f));
    Vector2 DirToTarget => ((Vector2)(Target - CasterPosition)).sqrMagnitude > 0.0001f ? ((Vector2)(Target - CasterPosition)).normalized : Vector2.up;

    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = base.BeginChargeFx(duration);   // 足元の魔法陣は残す（2026-11-14）
        if (IsEnemyCast) return c;
        if (windup != null) StopCoroutine(windup);
        windup = StartCoroutine(PlayerWindup(duration));
        return c;
    }
    protected override void OnChargeCancelled()
    {
        if (windup != null) { StopCoroutine(windup); windup = null; }
        foreach (var e in emergings) if (e != null) e.Vanish();
        emergings.Clear();
        foreach (var b in bodies) if (b != null) Destroy(b.gameObject);
        bodies.Clear();
        ClearShards();
        foreach (var m in circles) if (m != null) m.Close();
        circles.Clear();
    }

    // 猪が使い手の後ろ（画面の下寄り）に出る時は手前（Effect 層）、上寄りに出る時は使い手の後ろ（Player 層・体より下の順）
    void SortingFor(Vector2 spotDir, out string layer, out int order)
    {
        if (spotDir.y > 0.2f && CasterTransform != null)
        {
            int min = int.MaxValue;
            foreach (SpriteRenderer r in CasterTransform.GetComponentsInChildren<SpriteRenderer>())
                if (r != null && r.enabled && RenderLayers.GetName(r) == "Player") min = Mathf.Min(min, r.sortingOrder);
            layer = "Player";
            order = (min == int.MaxValue ? 1 : min) - 1;
            return;
        }
        layer = "Effect";
        order = 4;
    }

    // ★ 2026-11-14 召喚のモーション：魔法陣の真ん中に、赤い影 → 形 → 本物、の 3 段で猪が「実体になる」
    //   1 段目：魔法陣が白く光り、赤い粒が中心に集まって、猪の赤い影（薄い）がゆらめく
    //   2 段目：影に形が入り（半分の濃さ）、赤い光の柱が立ち、輪が 2 つ広がる。猪が小刻みに震える
    //   3 段目：本物の色になって地面に降り立ち（どん）、土ぼこり・輪 3 つ・揺れ。頭を下げて目が光る
    // ★ 2026-12-14 組み上がり（短い）：後ろの魔法陣が一気に描かれ、縁から猪の絵のかけらが吸い寄せられてくっつく → 地面を蹴る
    readonly List<SpriteRenderer> bodies = new List<SpriteRenderer>();
    readonly List<GameObject> shards = new List<GameObject>();
    IEnumerator PlayerWindup(float duration)
    {
        Vector2 d = DirToTarget;
        int n = BoarCount;
        Vector3[] offs = SpotOffsets(d, n);
        SortingFor(-d, out string layer, out int order);
        emergings.Clear(); circles.Clear(); bodies.Clear(); ClearShards();
        Vector3 target = Target;
        Vector3[] spots = new Vector3[n];
        float build = duration * 0.75f;
        List<(SpriteRenderer sr, Vector3 from, Vector3 to, float at)> flying = new List<(SpriteRenderer, Vector3, Vector3, float)>();
        for (int i = 0; i < n; i++)
        {
            spots[i] = CasterPosition + offs[i];
            circles.Add(MagicCircleFx.Spawn(spots[i], phantomSize * 1.7f, Red, MagicCircleTextures.Style.Beast, duration + 1f, null, "Shadow", 3, buildTime: build));
            Vector2 toward = (Vector2)(target - spots[i]);
            Sprite art = BodySprite(toward);
            SpriteRenderer body = SkillFx.Make("PhantomBoarBody", art != null ? art : SkillFx.Glow, spots[i], phantomSize, SkillFx.A(BodyColor, 0f), layer, order);
            if (PhantomBoarArt.On) body.transform.localScale = Vector3.one;   // 1 ドットの大きさを敵とそろえる
            body.flipX = toward.x < 0f;
            bodies.Add(body);
            // 絵を 3×2 のかけらに分けて、魔法陣の縁から飛ばす
            if (art != null)
            {
                Rect r = art.textureRect;
                float wPx = r.width / 3f, hPx = r.height / 2f;
                float scale = body.transform.localScale.x;   // 絵の 1 単位 → 世界
                int k = 0;
                for (int gy = 0; gy < 2; gy++)
                    for (int gx = 0; gx < 3; gx++, k++)
                    {
                        Rect sub = new Rect(r.x + gx * wPx, r.y + gy * hPx, wPx, hPx);
                        Sprite sp = Sprite.Create(art.texture, sub, new Vector2(0.5f, 0.5f), art.pixelsPerUnit);
                        Vector3 local = new Vector3((sub.center.x - r.center.x) / art.pixelsPerUnit, (sub.center.y - r.center.y) / art.pixelsPerUnit, 0f) * scale;
                        if (body.flipX) local.x = -local.x;
                        SpriteRenderer sr = SkillFx.Make("BoarShard", sp, spots[i], 1f, SkillFx.A(Red, 0f), layer, order);
                        sr.transform.localScale = Vector3.one * scale;
                        sr.flipX = body.flipX;
                        shards.Add(sr.gameObject);
                        float ang = (k * 60f + i * 30f + 15f) * Mathf.Deg2Rad;
                        Vector3 from = spots[i] + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang) * 0.55f, 0f) * phantomSize * 0.95f;
                        float at = build * 0.25f + k * build * 0.08f;   // 魔法陣が描かれ始めてから順に
                        flying.Add((sr, from, spots[i] + local, at));
                    }
            }
            SkillParticles.Gather(spots[i] + Vector3.up * 0.2f, Red, 1.2f, build);
        }
        if (PlayerSlimeVisual.Current != null) PlayerSlimeVisual.Current.Swell(0.4f);
        const float Fly = 0.11f;
        bool[] stuck = new bool[flying.Count];
        for (float t = 0f; t < build + 0.01f; t += Time.deltaTime)
        {
            for (int j = 0; j < flying.Count; j++)
            {
                var f = flying[j];
                if (f.sr == null) continue;
                float q = Mathf.Clamp01((t - f.at) / Fly);
                float e = q * q * q;   // 磁石に引かれるように、最後に速く
                f.sr.transform.position = Vector3.LerpUnclamped(f.from, f.to, e);
                f.sr.color = SkillFx.A(Color.Lerp(Color.white, PhantomBoarArt.On ? BodyColor : Red, q), q > 0f ? Mathf.Lerp(0.6f, 0.95f, q) : 0f);
                if (q >= 1f && !stuck[j]) { stuck[j] = true; SkillParticles.Burst(f.to, Red, 2, 0.8f, 0.2f, 0.05f); }
            }
            yield return null;
        }
        // くっついた：かけらを本物の体に替え、白く光る → 前足で地面を蹴る（土ぼこり・小さな揺れ・目が光る）
        ClearShards();
        for (int i = 0; i < n; i++)
        {
            SpriteRenderer body = bodies[i];
            if (body == null) continue;
            body.color = BodyColor;
            if (i < circles.Count && circles[i] != null) circles[i].Flash();
            SkillFx.Burst(spots[i], 0.3f, phantomSize * 1.8f, SkillFx.A(Color.white, 0.6f), 0.15f, SkillFx.Glow, "Effect", 10);
            Bounds b = body.bounds;
            float side = body.flipX ? -1f : 1f;
            Vector3 eye = b.center + new Vector3(side * b.size.x * 0.3f, b.size.y * 0.15f, 0f);
            SkillFx.Burst(eye, 0.05f, 0.32f, SkillFx.A(Color.white, 0.95f), 0.15f, SkillFx.Glow, "Effect", 13);
            SkillParticles.Burst(spots[i] - new Vector3(side * phantomSize * 0.3f, 0.2f, 0f), new Color(0.7f, 0.6f, 0.45f, 0.8f), 10, 2f, 0.35f, 0.14f, -0.2f);   // 蹴った土ぼこり
        }
        CameraShake.Shake(0.05f, 0.1f);
        Sound.Play(Sound.EnemyWindup, 0.6f, null, 0.05f);
        float rest = Mathf.Max(0f, duration - build);
        for (float t = 0f; t < rest; t += Time.deltaTime)
        {
            float k = t / Mathf.Max(0.01f, rest);
            for (int i = 0; i < n; i++)
                if (bodies[i] != null)
                {
                    float side = bodies[i].flipX ? -1f : 1f;
                    bodies[i].transform.position = spots[i] + new Vector3(-side * 0.08f * Mathf.Sin(k * Mathf.PI), 0f, 0f);   // ぐっと後ろへ溜める
                }
            yield return null;
        }
        windup = null;
    }
    void ClearShards()
    {
        foreach (GameObject g in shards)
            if (g != null)
            {
                SpriteRenderer sr = g.GetComponent<SpriteRenderer>();
                if (sr != null && sr.sprite != null) Destroy(sr.sprite);
                Destroy(g);
            }
        shards.Clear();
    }

    // 敵が使う時：プレイヤーが突進の届く所にいる時だけ
    protected override bool AIWantsToCast() => NearestOpponent(enemyDistance * 1.2f) != null;

    // ─── ★ 狙いの補助：魔法陣の位置から指の所へ、魔法陣の数だけ矢印（帯）───
    public override void ShowAimPreview(bool on)
    {
        if (!on || !CasterAlive) { base.ShowAimPreview(false); return; }
        RefreshLanes();
    }
    void RefreshLanes()
    {
        if (!CasterAlive) return;
        Vector3 target = Target;
        AimPreview.ShowLanesTo(CasterTransform, SpotOffsets(DirToTarget, BoarCount), target, LeveledRadius(distance), hitRadius * 2f);
    }
    protected override void OnDragging(Vector2 currentPos) { RefreshLanes(); }
    public override void UpdateAimPreview(Vector2 screenDirection) { if (dragWorldSet) RefreshLanes(); }

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float damage = lv != null ? CalculateDamage(lv) : 20f;
        float range = lv != null ? lv.rangeMultiplier : 1f;

        if (IsEnemyCast)
        {
            StartCoroutine(EnemyCharge(EnemyDamage(), enemyDistance * range * (currentLevel >= 3 ? 1.3f : 1f)));
            return;
        }

        float len = distance * range;
        if (windup != null) { StopCoroutine(windup); windup = null; }
        ClearShards();
        Vector2 d = DirToTarget;
        int n = BoarCount;
        Vector3[] offs = SpotOffsets(d, n);
        SortingFor(-d, out string layer, out int order);
        Vector3 target = Target;
        PhantomBoar.Run run = new PhantomBoar.Run();
        for (int i = 0; i < n; i++)
        {
            Vector3 spot = CasterPosition + offs[i];
            // 魔法陣が弾ける
            SkillFx.Burst(spot, phantomSize * 1.2f, phantomSize * 3f, SkillFx.A(Red, 0.9f), 0.3f, null, "Effect", 11);
            SkillFx.Burst(spot, phantomSize * 0.8f, phantomSize * 2f, SkillFx.A(Color.white, 0.6f), 0.2f, SkillFx.Glow, "Effect", 10);
            SkillParticles.Burst(spot, Red, 16, 3f, 0.4f, 0.1f);
            if (i < circles.Count && circles[i] != null) circles[i].Close();
            // 実体になった猪をそのまま、魔法陣から指の所へ走らせる（まだなら体を作る）
            SpriteRenderer body = i < bodies.Count && bodies[i] != null ? bodies[i] : null;
            if (body != null) { body.color = BodyColor; body.transform.localRotation = Quaternion.identity; }
            Vector2 dir = ((Vector2)(target - spot)).sqrMagnitude > 0.0001f ? ((Vector2)(target - spot)).normalized : d;
            Launch(dir, damage, len, body, run, layer, order, spot);
        }
        emergings.Clear(); circles.Clear(); bodies.Clear();
    }

    static Vector2 Rotate(Vector2 v, float deg)
    {
        float r = deg * Mathf.Deg2Rad;
        return new Vector2(v.x * Mathf.Cos(r) - v.y * Mathf.Sin(r), v.x * Mathf.Sin(r) + v.y * Mathf.Cos(r));
    }

    void Launch(Vector2 dir, float damage, float len, SpriteRenderer body, PhantomBoar.Run run, string layer, int order, Vector3 spot)
    {
        GameObject obj = new GameObject("PhantomBoar_Auto");
        obj.transform.position = body != null ? body.transform.position : spot + Vector3.up * (phantomSize * 0.3f);
        PhantomBoar boar = obj.AddComponent<PhantomBoar>();
        boar.Setup(caster, dir, speed, len, hitRadius, damage, body, BodySprite(dir), phantomSize, BodyColor,
            StunFor(currentLevel), run, layer, order, PushFor(currentLevel));
    }

    // ━━━ 敵：猪本体が、かがんで地面をかき → 赤い予告 → 突っ込む ━━━
    static readonly Color Dust = new Color(0.7f, 0.6f, 0.45f, 0.7f);
    static readonly Color Warn = new Color(1f, 0.25f, 0.2f, 0.7f);
    float bandWobble;
    protected override void OnWindupExtended(float seconds) { base.OnWindupExtended(seconds); bandWobble = 0.3f; }
    static bool StunnedNow(EnemyController e) => e != null && e.Status != null && e.Status.Stunned;

    IEnumerator EnemyCharge(float damage, float len)
    {
        if (!(caster is EnemySkillCaster ec) || ec.Enemy == null) yield break;
        EnemyController enemy = ec.Enemy;
        float dashTime = len / Mathf.Max(0.1f, enemySpeed);
        float cw = chargeWindup * EnemyWindupMul;   // ★ 2026-11-14 敵のための倍率
        CodeFigureView drawn = DrawnCaster; if (drawn != null && !drawn.IsBoar) drawn = null;   // ★ 2026-12-26 コードで描く猪：後ずさり・土・踏ん張り
        Transform near = NearestOpponent();
        if (drawn != null && near != null)
        {
            // 0. 助走を取る：自機から後ずさる。突進が届かなくなる所までは下がらない
            Vector2 off = enemy.transform.position - near.position; float room = Mathf.Min(BackStep, len - 0.6f - off.magnitude);
            if (room > 0.25f)
            {
                Vector2 away = off.sqrMagnitude > 0.01f ? off.normalized : Vector2.up; float bt = BackTime * room / BackStep;
                enemy.PauseMovement(bt + 0.2f); drawn.Back(bt); Vector3 from = enemy.transform.position;
                for (float b = 0f; b < bt; b += Time.deltaTime)
                {
                    if (enemy == null) yield break;
                    if (StunnedNow(enemy)) { drawn.Back(0f); CancelCharge(enemy, null); yield break; }
                    float k = Mathf.Clamp01(b / bt); enemy.transform.position = from + (Vector3)(away * room * (k * k * (3f - 2f * k)));
                    yield return null;
                }
            }
        }
        enemy.PauseMovement(cw + warnDuration + dashTime + 0.3f);

        // 1. 身をかがめて足で地面をかく
        EnemyPartsVisual parts = enemy.GetComponent<EnemyPartsVisual>();
        Transform aimAt = NearestOpponent();
        if (parts != null)
            parts.PlaySkillPose(EnemyPartsVisual.SkillPose.Charge, cw + warnDuration + 0.3f,
                aimAt != null ? aimAt.position : enemy.transform.position);
        windupParts = parts;
        float t = 0f, rakeIn = 0.2f;
        BeginWindup(cw);   // ★ 2026-11-14 黒羽の群れなどで外から延ばせる（DelayWindup）
        while (WindupRunning)
        {
            if (enemy == null) { EndWindup(); yield break; }
            if (StunnedNow(enemy)) { EndWindup(); CancelCharge(enemy, parts); yield break; }   // すくんだら取りやめ
            if (drawn != null) Rake(drawn, enemy, ref rakeIn);
            else if (Random.value < 0.15f)
                SkillParticles.Burst(enemy.transform.position + Vector3.down * 0.3f, Dust, 4, 1.5f, 0.5f, 0.18f, -0.2f);
            if (drawn == null && Random.value < 0.5f)
                SkillFx.Burst(enemy.transform.position + (Vector3)(Random.insideUnitCircle * 0.3f) + Vector3.down * 0.3f,
                    0.2f, 0.7f, Dust, 0.4f, SkillFx.Glow, "Shadow", 4);
            t += Time.deltaTime;
            yield return null;
        }

        // 2. 赤い予告：向きはここで決めて、取り直さない
        Transform target = NearestOpponent();
        if (enemy == null) yield break;
        Vector2 dir = target != null ? ((Vector2)(target.position - enemy.transform.position)).normalized : Vector2.down;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.down;
        SpriteRenderer band = SkillFx.Make("BoarWarn_Auto", SkillFx.Square, enemy.transform.position, 1f, Warn, "Shadow", 3);
        band.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        float bandNative = band.sprite != null ? band.sprite.bounds.size.x : 1f;
        SpriteRenderer ring = target != null
            ? SkillFx.Make("BoarWarnRing_Auto", SkillFx.TargetRing, target.position + Vector3.down * 0.3f, 1.1f, Warn, "Shadow", 3)
            : null;
        float bandLen = drawn != null && target != null ? Mathf.Min(len, Vector2.Distance(target.position, enemy.transform.position) + 0.5f) : len;   // ★ 2026-12-26 自機の少し先まで
        t = 0f;
        BeginWindup(warnDuration);
        while (WindupRunning)
        {
            if (enemy == null) { EndWindup(); Clean(band, ring); yield break; }
            if (StunnedNow(enemy)) { EndWindup(); Clean(band, ring); CancelCharge(enemy, parts); yield break; }
            t += Time.deltaTime;
            // 帯：猪からプレイヤーへ伸びながら点滅。妨害された時は一瞬ぶれて縮み、また伸びる
            float grow = Mathf.Clamp01(t / 0.3f);
            if (bandWobble > 0f) { bandWobble -= Time.deltaTime; grow *= 1f - 0.35f * Mathf.Sin(Mathf.Clamp01(bandWobble / 0.3f) * Mathf.PI); }
            float blink = 0.45f + 0.4f * Mathf.Abs(Mathf.Sin(t * 10f));
            float L = bandLen * grow; if (drawn != null) Rake(drawn, enemy, ref rakeIn);
            band.transform.position = enemy.transform.position + (Vector3)(dir * L * 0.5f) + (bandWobble > 0f ? (Vector3)(Random.insideUnitCircle * 0.06f) : Vector3.zero);
            band.transform.localScale = new Vector3(Mathf.Max(0.01f, L) / bandNative, 0.55f / bandNative, 1f);
            band.color = SkillFx.A(Warn, Warn.a * blink * 0.55f);   // ★ 2026-12-26 共通の光の絵がほぼ透明で、帯が見えていなかった
            if (ring != null)
            {
                if (target != null) ring.transform.position = target.position + Vector3.down * 0.3f;
                SkillFx.SetDiameter(ring, 1.1f + 0.15f * Mathf.Sin(t * 10f));
                ring.color = SkillFx.A(Warn, Warn.a * blink);
            }
            yield return null;
        }
        Clean(band, ring);

        // 3. 突進（距離・速さは今のまま）
        bool hit = false;
        t = 0f;
        while (t < dashTime)
        {
            if (enemy == null) yield break;
            enemy.transform.position += (Vector3)(dir * enemySpeed * Time.deltaTime);
            if (drawn != null) { if ((rakeIn -= Time.deltaTime) <= 0f) { rakeIn = 0.035f; WildDots.Kick(drawn.Feet + (Vector3)(-dir * 0.2f), -dir, 5, 3f, 0.45f); } }
            else if (Random.value < 0.6f)
                SkillFx.Burst(enemy.transform.position + Vector3.down * 0.3f, 0.2f, 0.6f, Dust, 0.3f, SkillFx.Glow, "Shadow", 4);
            foreach (Component c in SkillEffects.OpponentsIn(caster, enemy.transform.position, hitRadius + 0.2f))
            {
                // 4. プレイヤーに当たった：少し跳ね返って 1 秒ふらつく（反撃の時間）
                SkillEffects.Damage(caster, c, damage);
                hit = true; if (drawn != null) drawn.Daze(staggerTime);
                yield return Recoil(enemy, -dir, staggerTime);
                break;
            }
            if (hit) break;
            t += Time.deltaTime;
            yield return null;
        }
        if (!hit && enemy != null && drawn != null)
        {
            // 外れた：前足で踏ん張り、土を前へ押しながら滑って止まる
            enemy.PauseMovement(SkidTime + 0.35f); drawn.Skid(SkidTime + 0.25f); float dustIn = 0f;
            for (float s = 0f; s < SkidTime; s += Time.deltaTime)
            {
                if (enemy == null) yield break;
                if (StunnedNow(enemy)) yield break;
                float v = enemySpeed * 0.45f * (1f - s / SkidTime); enemy.transform.position += (Vector3)(dir * v * Time.deltaTime);
                if ((dustIn -= Time.deltaTime) <= 0f) { dustIn = 0.05f; WildDots.Kick(drawn.Feet + (Vector3)(dir * 0.35f), dir, 5, 2.4f, 0.6f); }
                yield return null;
            }
            yield break;
        }
        if (!hit && enemy != null) SkillParticles.Burst(enemy.transform.position, Dust, 12, 2f, 0.5f, 0.2f);
    }

    const float BackStep = 1.5f, BackTime = 0.4f, SkidTime = 0.35f;
    // 前足で地面をかくたびに、土が後ろへ飛ぶ（BoarFigure の構えの足と同じ速さ）
    static void Rake(CodeFigureView drawn, EnemyController enemy, ref float next)
    {
        if ((next -= Time.deltaTime) > 0f) return;
        next = 0.7f; WildDots.Kick(drawn.Feet + new Vector3(drawn.FacingX * 0.25f, 0.02f, 0f), new Vector2(-drawn.FacingX, 0.2f), 14, 2.8f, 0.4f);
    }

    // 当たった後：少し跳ね返り、ふらつく（SkillStatus のすくみ → 頭の上に星）
    IEnumerator Recoil(EnemyController enemy, Vector2 back, float stagger)
    {
        if (enemy == null) yield break;
        enemy.PauseMovement(stagger + 0.3f);
        SkillStatus.Of(enemy).Stun(stagger);
        Vector3 p = enemy.transform.position;
        if (BodyOnly) WildDots.Kick(DrawnCaster.Feet - (Vector3)(back * 0.25f), back * 0.5f, 18, 3f, 0.9f);   // ぶつかった土けむり
        else SkillFx.Burst(p + Vector3.up * 0.2f, 0.3f, 1.1f, SkillFx.A(Color.white, 0.8f), 0.2f, SkillFx.Ring);
        float t = 0f, dur = 0.15f, dist = 0.5f;
        while (t < dur)
        {
            if (enemy == null) yield break;
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            enemy.transform.position = p + (Vector3)(back * dist * (1f - (1f - k) * (1f - k)));
            yield return null;
        }
    }

    void CancelCharge(EnemyController enemy, EnemyPartsVisual parts)
    {
        if (enemy == null) return;
        enemy.PauseMovement(0f);
        if (parts != null) parts.PlaySkillPose(EnemyPartsVisual.SkillPose.None, 0.1f, enemy.transform.position);
        SkillParticles.Burst(enemy.transform.position + Vector3.down * 0.3f, Dust, 8, 1.5f, 0.4f, 0.16f, -0.2f);
    }

    static void Clean(SpriteRenderer band, SpriteRenderer ring)
    {
        if (band != null) Destroy(band.gameObject);
        if (ring != null) Destroy(ring.gameObject);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("幻猪", $"{Boars(level)}頭"));
        o.Add(("距離", $"{distance * Rng(lv):0.#}"));
        o.Add(("押し返す", $"{PushFor(level) * 0.14f:0.#}マス"));
        o.Add(("すくむ", Sec(StunFor(level))));
        if (level >= 5) o.Add(("Lv5", "2回までためられる"));
    }
}
