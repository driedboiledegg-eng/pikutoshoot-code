using UnityEngine;
using TMPro;
using System.Collections;

// 敵がスキルを発動した時に
// スキル名テキストと光エフェクトを表示するクラス
public static class EnemySkillEffect
{
    // スキル発動エフェクトを再生する
    // runner   : コルーチンを動かす MonoBehaviour（EnemySkillController）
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
        runner.StartCoroutine(
            ShowSkillNameText(position, skillName, color));

        // 光エフェクト
        ShowSkillActivateEffect(position, color);
    }

    // スキル名テキストをふわっと表示して消す
    static IEnumerator ShowSkillNameText(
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

        // ★ 日本語フォントを設定する
        // Assets/Fonts フォルダの中の
        // "DelaGothicOne-Regular SDF" を読み込む
        TMP_FontAsset font = Resources.Load<TMP_FontAsset>(
            "DelaGothicOne-Regular SDF");

        // ★ もし見つからない場合は別の場所も探す
        if (font == null)
        {
            TMP_FontAsset[] allFonts =
                Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            foreach (TMP_FontAsset f in allFonts)
            {
                if (f.name.Contains("DelaGothic"))
                {
                    font = f;
                    break;
                }
            }
        }

        if (font != null)
            tmp.font = font;

        tmp.text = skillName;
        tmp.fontSize = 3f;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontStyle = FontStyles.Bold;

        // Sorting Layer を設定（UIより奥、敵より手前）
        MeshRenderer meshRenderer =
            obj.GetComponent<MeshRenderer>();
        if (meshRenderer != null)
        {
            meshRenderer.sortingLayerName = "Effect";
            meshRenderer.sortingOrder = 10;
        }

        // アニメーション設定
        float duration = 1.5f; // 表示時間
        float riseSpeed = 0.5f; // 上に浮く速さ
        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;
            float t = timer / duration;

            // 上にゆっくり浮き上がる
            obj.transform.position +=
                Vector3.up * riseSpeed * Time.deltaTime;

            // 最初は不透明、後半でフェードアウト
            if (t > 0.6f)
            {
                float fadeT = (t - 0.6f) / 0.4f;
                Color c = tmp.color;
                c.a = Mathf.Lerp(1f, 0f, fadeT);
                tmp.color = c;
            }

            yield return null;
        }

        Object.Destroy(obj);
    }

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
        renderer.sortingLayerName = "Effect";
        renderer.sortingOrder = 5;

        Material mat = new Material(
            Shader.Find("Particles/Standard Unlit"));
        renderer.material = mat;

        ps.Play();

        // 再生後に自動削除
        Object.Destroy(obj, 1f);
    }
}