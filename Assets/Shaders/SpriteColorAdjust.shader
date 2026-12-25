// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スプライトの見た目調整（ビルトインパイプライン用）
//
// ・彩度・明るさ：背景の地上物を敵や武器より目立たせないよう下げるのに使う
// ・魔物化フィルター（_Silhouette 0〜1）：敵の正体を隠す見せ方
//     0 = 元のフルカラー、1 = 完全に魔物化。途中の値でじわっと色が戻る
//     元の絵の明暗を「暗い色→明るい色」の濃淡に置き換える（単色化）。
//     人の肌や服の色は消えるが、陰影は残るので職業の特徴（甲冑・帽子・弓）は読める
//   _OutlineColor：絵の外側1ドットに輪郭を描き、暗い地面の上でも形を浮かせる
//     （外側に描くため、スプライトは周りに透明な余白があり、メッシュがFull Rectであること）
//   _GlowKeep：絵に描かれた赤い目は、魔物化しても光ったまま残す
//   _KeepMask：本当の色で残す部分（ランタンなど持ち物の光）。Spriteのセカンダリテクスチャで渡す
//     R＝本当の色で残す量、G＝暖かく光らせる量（色は _KeepGlowColor）。無い敵は黒（何も残さない）
//     素材の隣に「名前_keep.png」を置くと、取り込み時に自動で結びつく（PixelArtImportPostprocessor）
// ・崩れて消える（_Dissolve 0〜1）：撃破時に、下からドット単位でばらばらに消える
// ・表示の乱れ（_Glitch 0〜1）：予兆（7〜8章）で、ときどき横帯がずれる
// 強さ・輪郭の明滅は敵ごとに MaterialPropertyBlock で変える（EnemyVisualController）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
Shader "Custom/SpriteColorAdjust"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Saturation ("彩度（0=白黒, 1=元のまま）", Range(0, 1.5)) = 1
        _Brightness ("明るさ", Range(0, 2)) = 1
        _Contrast ("明暗の差（1=元のまま。小さいほど _Pivot に寄る。背景用）", Range(0, 1.5)) = 1
        _Pivot ("明暗の差を縮める時の真ん中の明るさ", Range(0, 1)) = 0.45
        _Soften ("細かさを減らす（隣のドットとならす。背景用）", Range(0, 1)) = 0
        _AreaMask ("1＝明暗の差・ならす・薄くするを、遊ぶ所（_CalmCenter の円）だけに効かせる", Range(0, 1)) = 0
        _KeepDarks ("1＝暗い所は持ち上げず、明るい所だけ下げる（暗い面の雰囲気を残す）", Range(0, 1)) = 0
        _DecorFade ("遊ぶ所の中で細かい飾りを薄くする量", Range(0, 1)) = 0

        [Header(Monster Filter)]
        _Silhouette ("魔物化の強さ（0=元の色, 1=魔物化）", Range(0, 1)) = 0
        _ShadowColor ("濃淡の暗い色", Color) = (0.07, 0.05, 0.12, 1)
        _LightColor ("濃淡の明るい色", Color) = (0.59, 0.47, 0.75, 1)
        _ToneGain ("濃淡の明るさ（大きいほど明るい部分が増える）", Range(0.5, 2.5)) = 1.25
        _OutlineColor ("外側の輪郭の色（αで強さ）", Color) = (0.78, 0.16, 0.27, 0.86)
        _OutlineWidth ("外側の輪郭の太さ（テクスチャのピクセル）", Range(0, 4)) = 1
        _OutlineGlow ("輪郭の明滅（敵ごとに変える）", Range(0, 2)) = 1
        _OutlineOn ("魔物化していなくても輪郭を出す（スキルの構えの光）", Range(0, 1)) = 0
        _GlowKeep ("絵に描かれた赤い目を光らせたまま残す", Range(0, 1)) = 1
        _GlowBoost ("残した目の明るさ", Range(1, 3)) = 1.6
        [NoScaleOffset] _KeepMask ("本当の色で残す部分（R=残す, G=光らせる）", 2D) = "black" {}
        _KeepStrength ("本当の色で残す強さ", Range(0, 1)) = 1
        _KeepBoost ("残した部分の明るさ", Range(0.5, 2)) = 1.15
        _KeepGlowColor ("光らせる部分の色", Color) = (1, 0.72, 0.35, 1)
        _KeepGlow ("光らせる強さ", Range(0, 2)) = 0.6

        [Header(Hit)]
        _Flash ("白く光る（近接攻撃を受けた瞬間）", Range(0, 1)) = 0

        [Header(Glitch)]
        _Glitch ("表示の乱れ（予兆：横ずれのノイズ）", Range(0, 1)) = 0

        [Header(Dissolve)]
        _Dissolve ("崩れて消える進み具合（0=そのまま, 1=消えた）", Range(0, 1)) = 0
        _DissolveEdgeColor ("崩れる縁の色", Color) = (0.25, 0.08, 0.3, 1)
        _DissolveEdgeWidth ("崩れる縁の幅", Range(0, 0.3)) = 0.08
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float2 wpos : TEXCOORD1;
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            half _Saturation;
            half _Brightness;
            half _Contrast;
            half _Pivot;
            half _Soften;
            half _AreaMask;
            half _DecorFade;
            half _KeepDarks;
            float4 _CalmCenter;   // xy＝遊ぶ所の中心（自機）。BackgroundCalm が毎フレーム入れる
            float4 _CalmRadius;   // x＝内側（ここまで全部効く）、y＝外側（ここで元の絵）

            half _Silhouette;
            fixed4 _ShadowColor;
            fixed4 _LightColor;
            half _ToneGain;
            fixed4 _OutlineColor;
            half _OutlineWidth;
            half _OutlineGlow;
            half _OutlineOn;
            half _GlowKeep;
            half _GlowBoost;
            sampler2D _KeepMask;
            half _KeepStrength;
            half _KeepBoost;
            fixed4 _KeepGlowColor;
            half _KeepGlow;

            half _Dissolve;
            fixed4 _DissolveEdgeColor;
            half _DissolveEdgeWidth;
            half _Glitch;
            half _Flash;

            // ドット1つごとに決まる乱数（崩れ方をドット単位にする）
            float PixelHash (float2 p)
            {
                return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
            }

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }

            // 周囲8方向の不透明度の最大値（外側の輪郭：自分は透明で、隣に絵がある場所）
            half MaxNeighborAlpha (float2 uv, float2 step)
            {
                half a = 0;
                a = max(a, tex2D(_MainTex, uv + float2( step.x, 0)).a);
                a = max(a, tex2D(_MainTex, uv + float2(-step.x, 0)).a);
                a = max(a, tex2D(_MainTex, uv + float2(0,  step.y)).a);
                a = max(a, tex2D(_MainTex, uv + float2(0, -step.y)).a);
                a = max(a, tex2D(_MainTex, uv + step).a);
                a = max(a, tex2D(_MainTex, uv - step).a);
                a = max(a, tex2D(_MainTex, uv + float2(step.x, -step.y)).a);
                a = max(a, tex2D(_MainTex, uv + float2(-step.x, step.y)).a);
                return a;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // ⓪ 表示の乱れ（予兆）：2ドットごとの横帯を、ときどき横へずらす
                if (_Glitch > 0.001)
                {
                    float row = floor(i.texcoord.y * _MainTex_TexelSize.w * 0.5);
                    float frame = floor(_Time.y * 24.0);
                    if (PixelHash(float2(row, frame)) < _Glitch * 0.6)
                        i.texcoord.x += (PixelHash(float2(row + 17.0, frame)) - 0.5) * _Glitch * 8.0 * _MainTex_TexelSize.x;
                }

                fixed4 c = tex2D(_MainTex, i.texcoord);

                // ★ 2026-12-21 遊ぶ所だけ（docs/BACKGROUND_READABILITY_PLAN.md 案 b）：中は 1、外へ行くほど 0
                half area = 1;
                if (_AreaMask > 0.5)
                    area = 1 - smoothstep(_CalmRadius.x, max(_CalmRadius.y, _CalmRadius.x + 0.01), distance(i.wpos, _CalmCenter.xy));

                // ★ 2026-12-21 細かさを減らす（docs/BACKGROUND_READABILITY_PLAN.md 案 A）：上下左右のドットと色をならす（形・透明はそのまま）
                if (_Soften > 0.001)
                {
                    float2 t = _MainTex_TexelSize.xy;
                    fixed4 n1 = tex2D(_MainTex, i.texcoord + float2(t.x, 0));
                    fixed4 n2 = tex2D(_MainTex, i.texcoord - float2(t.x, 0));
                    fixed4 n3 = tex2D(_MainTex, i.texcoord + float2(0, t.y));
                    fixed4 n4 = tex2D(_MainTex, i.texcoord - float2(0, t.y));
                    half3 sum = c.rgb * c.a * 2 + n1.rgb * n1.a + n2.rgb * n2.a + n3.rgb * n3.a + n4.rgb * n4.a;
                    half w = c.a * 2 + n1.a + n2.a + n3.a + n4.a;
                    if (w > 0.001) c.rgb = lerp(c.rgb, sum / w, _Soften * area);
                }
                c *= i.color;
                c.a *= 1 - _DecorFade * area;

                // 彩度・明るさ
                half gray = dot(c.rgb, half3(0.299, 0.587, 0.114));
                c.rgb = lerp(gray.xxx, c.rgb, _Saturation) * _Brightness;
                // ★ 2026-12-21 明暗の差を縮める（背景を中くらいの明るさの帯に寄せる）
                if (abs(_Contrast - 1) > 0.001)
                {
                    half g0 = dot(c.rgb, half3(0.299, 0.587, 0.114));
                    half k = lerp(1, _Contrast, area);
                    if (_KeepDarks > 0.5 && g0 < _Pivot) k = 1;
                    c.rgb = saturate(c.rgb + (_Pivot + (g0 - _Pivot) * k - g0));   // 色味はそのまま、明るさだけ寄せる
                }

                if (_Silhouette > 0.001 || _OutlineOn > 0.001)
                {
                    // ① 単色化：元の明暗を「暗い色→明るい色」の濃淡に置き換える
                    half t = pow(saturate(gray * _ToneGain), 0.9);
                    half3 tone = lerp(_ShadowColor.rgb, _LightColor.rgb, t);

                    // ② 絵に描かれた赤い目（鮮やかで明るい赤）は、光らせたまま残す
                    half redness = c.r - max(c.g, c.b);
                    half glow = saturate((redness - 0.35) * 5.0) * step(0.55, c.r) * _GlowKeep;
                    tone = lerp(tone, c.rgb * _GlowBoost, glow);

                    // ②' 持ち物の光（ランタンなど）は本当の色で残し、暖かく光らせる
                    fixed4 keepMask = tex2D(_KeepMask, i.texcoord);
                    tone = lerp(tone, c.rgb * _KeepBoost, saturate(keepMask.r * _KeepStrength));
                    tone += _KeepGlowColor.rgb * (keepMask.g * _KeepGlow * _KeepStrength);

                    c.rgb = lerp(c.rgb, tone, _Silhouette);

                    // ③ 外側の輪郭：自分が透明で、隣に絵がある画素を輪郭の色で塗る
                    // ★ 2026-12-15 透けている時（召喚で現れる途中など）は、輪郭も同じだけ透ける。絵の中を輪郭の色で塗らない
                    if (c.a / max(i.color.a, 0.001) < 0.5 && _OutlineWidth > 0.01 && _OutlineColor.a > 0.001)
                    {
                        float2 stepUV = _MainTex_TexelSize.xy * _OutlineWidth;
                        half edge = MaxNeighborAlpha(i.texcoord, stepUV);
                        half a = saturate(edge * 2 - 1) * _OutlineColor.a * saturate(_OutlineGlow) * max(_Silhouette, _OutlineOn) * i.color.a;
                        half3 col = _OutlineColor.rgb * max(_OutlineGlow, 0.0);
                        c.rgb = lerp(c.rgb, col, a);
                        c.a = max(c.a, a);
                    }
                }

                // ③' 近接攻撃を受けた瞬間に白く光る
                c.rgb = lerp(c.rgb, half3(1, 1, 1), _Flash);

                // ④ 崩れて消える（撃破時）：下から順に、ドット単位でばらばらに消えていく
                if (_Dissolve > 0.001)
                {
                    float2 texel = floor(i.texcoord * _MainTex_TexelSize.zw);
                    half value = lerp(PixelHash(texel), i.texcoord.y, 0.55);
                    half cut = _Dissolve * (1 + _DissolveEdgeWidth);
                    if (value < cut - _DissolveEdgeWidth)
                        c.a = 0;
                    else if (value < cut)
                        c.rgb = _DissolveEdgeColor.rgb;
                }

                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
