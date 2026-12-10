using UnityEngine;
using TMPro;
using System.Collections;

// 敵がスキルを発動した時に
// スキル名テキストと光エフェクトを表示するクラス
public static class EnemySkillEffect
{
    // ★ スキルの種類ごとの色（以前の敵のスキルの色と同じ）
    public static Color ColorFor(SkillData data)
    {
        if (data == null) return Color.white;
        switch (data.skillType)
        {
            case SkillType.Heal:
            case SkillType.AutoHeal: return new Color(0.2f, 1f, 0.2f);
            case SkillType.Barrier: return new Color(0.2f, 0.6f, 1f);
            case SkillType.AttackSpeed: return new Color(1f, 0.8f, 0.2f);
            case SkillType.Fireball:
            case SkillType.Explosion: return new Color(1f, 0.5f, 0.1f);
            case SkillType.Laser: return new Color(0.6f, 0.9f, 1f);
            case SkillType.SpiralLance: return new Color(0.8f, 0.2f, 1f);
            case SkillType.GigantSword: return new Color(1f, 0.9f, 0.2f);
            case SkillType.InterceptDrone: return new Color(0.2f, 0.8f, 1f);
            case SkillType.PetSummon: return new Color(0.6f, 0.4f, 0.2f);
            case SkillType.IaidoSlash: return Color.white;
            default: return Color.white;
        }
    }

    // スキル発動エフェクトを再生する
    // runner   : 以前はコルーチンを動かしていた（今は使わない。呼び出し側をそのままにするため残す）
    // position : エフェクトを出す位置（敵の位置）
    // skillName: 表示するスキル名
    // color    : テキストとエフェクトの色
    public static void Play(
        MonoBehaviour runner,
        Vector3 position,
        string skillName,
        Color color)
    {
        // テキスト演出
        ShowSkillNameText(position, skillName, color);

        // 光エフェクト
        ShowSkillActivateEffect(position, color);
    }

    // スキル名テキストをふわっと表示して消す
    // ★ 文字を動かす処理は、文字そのもの（TextMeshPro）の上で動かす。
    //   以前は敵（runner）の上で動かしていたので、スキルを使った直後に敵を倒すと処理が止まり、文字が残っていた
    static void ShowSkillNameText(
        Vector3 position,
        string skillName,
        Color color)
    {
        // テキスト用のGameObjectを作る
        GameObject obj = new GameObject("SkillNameText_Auto");

        // HPバーより少し上に表示する
        obj.transform.position =
            position + new Vector3(0f, 0.8f, 0f);

       TextMeshPro tmp = obj.AddComponent<TextMeshPro>();

        // ★ 日本語フォント（GameFonts：ゲーム共通の文字）
        TMP_FontAsset font = GameFonts.Japanese;

        if (font != null)
            tmp.font = font;

        tmp.text = skillName;
        tmp.fontSize = 3.6f;   // ★ 2026-10-22 読みやすく大きく
        tmp.outlineWidth = 0.25f;
        tmp.outlineColor = new Color32(20, 10, 30, 255);
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontStyle = FontStyles.Bold;

        // Sorting Layer を設定（UIより奥、敵より手前）
        MeshRenderer meshRenderer =
            obj.GetComponent<MeshRenderer>();
        if (meshRenderer != null)
        {
            RenderLayers.Set(meshRenderer, "Effect");
            meshRenderer.sortingOrder = 10;
        }

        tmp.StartCoroutine(AnimateSkillNameText(obj, tmp));
    }

    // ★ 表示中のスキル名（2026-10-22）。続けて出ると、前の文字を上へ押し上げて重ならないようにする
    //   （プレイヤーのスキルのバナーが積み上がるのと同じ考え方）
    class Label
    {
        public GameObject obj;
        public Vector3 basePos;
        public float push, pushTarget;
    }
    static readonly System.Collections.Generic.List<Label> labels = new System.Collections.Generic.List<Label>();
    const float LineHeight = 0.45f;

    static Label Register(GameObject obj)
    {
        labels.RemoveAll(l => l.obj == null);
        Vector3 p = obj.transform.position;
        // 近くに出ている文字（同じ敵・すぐ隣の敵）を1行ぶん上へ押し上げる
        foreach (Label l in labels)
        {
            Vector3 lp = l.basePos + Vector3.up * l.pushTarget;
            if (Mathf.Abs(lp.x - p.x) < 1.8f && lp.y - p.y > -0.3f && lp.y - p.y < LineHeight * 4f)
                l.pushTarget += LineHeight;
        }
        Label label = new Label { obj = obj, basePos = p };
        labels.Add(label);
        return label;
    }

    static IEnumerator AnimateSkillNameText(GameObject obj, TextMeshPro tmp)
    {
        // アニメーション設定
        // ★ 2026-10-22：読めるように、ゆっくり・長く（以前は1.5秒・0.5）
        float duration = 2.4f; // 表示時間
        float riseSpeed = 0.18f; // 上に浮く速さ
        float timer = 0f;
        float vis = StageCinematics.BossBusy ? 0f : 1f;
        Label label = Register(obj);

        while (timer < duration)
        {
            timer += Time.deltaTime;
            float t = timer / duration;

            // 出た瞬間だけ少し弾む
            float pop = t < 0.08f ? 1f + 0.4f * (t / 0.08f) : Mathf.Lerp(1.4f, 1f, Mathf.Clamp01((t - 0.08f) / 0.1f));
            obj.transform.localScale = Vector3.one * pop;

            // ゆっくり浮き上がる＋押し上げられた分（なめらかに）
            label.push = Mathf.Lerp(label.push, label.pushTarget, 1f - Mathf.Exp(-14f * Time.deltaTime));
            obj.transform.position = label.basePos + Vector3.up * (riseSpeed * timer + label.push);

            // 最初は不透明、後半でフェードアウト
            // ★ 2026-12-08 ボスの登場の演出の間は透明にし、終わったら戻す（芝居と名前の邪魔をしない）
            vis = Mathf.MoveTowards(vis, StageCinematics.BossBusy ? 0f : 1f, Time.unscaledDeltaTime * 8f);
            {
                Color c = tmp.color;
                c.a = (t > 0.75f ? Mathf.Lerp(1f, 0f, (t - 0.75f) / 0.25f) : 1f) * vis;
                tmp.color = c;
            }

            yield return null;
        }

        labels.Remove(label);
        Object.Destroy(obj);
    }

    // ★ 2026-12-09 名前の文字は出さず、光だけ（名前は SkillAnnounce のカード・帯で出す）
    public static void Burst(Vector3 position, Color color) => ShowSkillActivateEffect(position, color);

    // 光のパーティクルエフェクトをコードで生成する
    static void ShowSkillActivateEffect(
        Vector3 position, Color color)
    {
        GameObject obj =
            new GameObject("SkillActivateEffect_Auto");
        obj.transform.position = position;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop();

        // メイン設定
        var main = ps.main;
        main.duration = 0.8f;
        main.loop = false;
        main.startLifetime = 0.8f;
        main.startSpeed = 3f;       // ★ 速く広がる
        main.startSize = 0.5f;      // ★ 大きめ
        main.startColor = color;
        main.maxParticles = 20;     // ★ 多め
        main.simulationSpace =
            ParticleSystemSimulationSpace.World;

        // 一度にまとめてパーティクルを出す
        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[]
        {
            new ParticleSystem.Burst(0f, 20) // ★ 20個に増やす
        });

        // 円形に広がる
        var shape = ps.shape;
        shape.shapeType =
            ParticleSystemShapeType.Circle;
        shape.radius = 0.1f;

        // だんだん小さくなって消える
        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve();
        curve.AddKey(0f, 1f);
        curve.AddKey(1f, 0f);
        sizeOverLifetime.size =
            new ParticleSystem.MinMaxCurve(1f, curve);

        // 描画順を設定
        ParticleSystemRenderer renderer =
            obj.GetComponent<ParticleSystemRenderer>();
        RenderLayers.Set(renderer, "Effect");
        renderer.sortingOrder = 5;

        Material mat = new Material(
            Shader.Find("Particles/Standard Unlit"));
        renderer.material = mat;

        ps.Play();

        // 再生後に自動削除
        Object.Destroy(obj, 1f);
    }
}