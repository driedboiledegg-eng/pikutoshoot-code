// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スプライトの見た目調整（ビルトインパイプライン用）
//
// ・彩度・明るさ：背景の地上物を敵や武器より目立たせないよう下げるのに使う
// ・シルエット化：敵を「魔物化フィルター」で単色の影にする（_Silhouette 0〜1）
//     0 = 元のフルカラー、1 = 完全なシルエット。途中の値でじわっと色が戻る
//     _SilhouetteDetail で内側の陰影をうっすら残し、形（職業の特徴）を読めるようにする
//     _RimColor で輪郭の内側をほのかに光らせ、魔物らしさを出す
//     _GlowKeep で、絵に描かれた赤い目はシルエットでも光ったまま残す
// 強さは敵ごとに MaterialPropertyBlock で変える（EnemyVisualController）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
Shader "Custom/SpriteColorAdjust"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Saturation ("彩度（0=白黒, 1=元のまま）", Range(0, 1.5)) = 1
        _Brightness ("明るさ", Range(0, 2)) = 1

        [Header(Silhouette)]
        _Silhouette ("シルエットの強さ（0=元の色, 1=影）", Range(0, 1)) = 0
        _SilhouetteColor ("シルエットの色", Color) = (0.07, 0.05, 0.11, 1)
        _SilhouetteDetail ("内側の陰影を残す量", Range(0, 1)) = 0.2
        _RimColor ("輪郭の光（αで強さ）", Color) = (0.55, 0.05, 0.1, 0.8)
        _RimWidth ("輪郭の光の幅（テクスチャのピクセル）", Range(0, 64)) = 40
        _GlowKeep ("絵に描かれた赤い目を光らせたまま残す", Range(0, 1)) = 1
        _GlowBoost ("残した目の明るさ", Range(1, 3)) = 1.6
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
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            half _Saturation;
            half _Brightness;

            half _Silhouette;
            fixed4 _SilhouetteColor;
            half _SilhouetteDetail;
            fixed4 _RimColor;
            half _RimWidth;
            half _GlowKeep;
            half _GlowBoost;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            // 周囲の透明度の最小値（輪郭の内側＝周りに透明がある場所ほど小さい）
            half MinNeighborAlpha (float2 uv, float2 step)
            {
                half a = 1;
                a = min(a, tex2D(_MainTex, uv + float2( step.x, 0)).a);
                a = min(a, tex2D(_MainTex, uv + float2(-step.x, 0)).a);
                a = min(a, tex2D(_MainTex, uv + float2(0,  step.y)).a);
                a = min(a, tex2D(_MainTex, uv + float2(0, -step.y)).a);
                a = min(a, tex2D(_MainTex, uv + step * 0.7).a);
                a = min(a, tex2D(_MainTex, uv - step * 0.7).a);
                a = min(a, tex2D(_MainTex, uv + float2(step.x, -step.y) * 0.7).a);
                a = min(a, tex2D(_MainTex, uv + float2(-step.x, step.y) * 0.7).a);
                return a;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.texcoord) * i.color;

                // 彩度・明るさ
                half gray = dot(c.rgb, half3(0.299, 0.587, 0.114));
                c.rgb = lerp(gray.xxx, c.rgb, _Saturation) * _Brightness;

                // シルエット化：単色に、陰影を少しだけ残す
                if (_Silhouette > 0.001)
                {
                    half shade = lerp(1.0, saturate(gray * 2.0), _SilhouetteDetail);
                    half3 sil = _SilhouetteColor.rgb * shade;

                    // 輪郭の内側をほのかに光らせる
                    if (_RimWidth > 0.01 && _RimColor.a > 0.001)
                    {
                        float2 stepUV = _MainTex_TexelSize.xy * _RimWidth;
                        half edge = c.a * (1 - MinNeighborAlpha(i.texcoord, stepUV));
                        sil = lerp(sil, _RimColor.rgb, saturate(edge) * _RimColor.a);
                    }

                    // ★ 絵に描かれた赤い目（鮮やかで明るい赤）は影にせず、光らせたまま残す
                    half redness = c.r - max(c.g, c.b);
                    half glow = saturate((redness - 0.35) * 5.0) * step(0.55, c.r) * _GlowKeep;
                    sil = lerp(sil, c.rgb * _GlowBoost, glow);

                    c.rgb = lerp(c.rgb, sil, _Silhouette);
                }

                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
