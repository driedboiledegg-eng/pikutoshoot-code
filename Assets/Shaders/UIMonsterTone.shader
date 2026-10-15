// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ UI用の魔物化フィルター（図鑑・ステージ詳細の敵のアイコン）
//
// 戦闘中の敵（Custom/SpriteColorAdjust）と同じ「紫の濃淡」で、正体の色を隠しつつ形は読めるようにする。
//   _Silhouette：0＝元の色、1＝紫の濃淡（崩壊後は図鑑Lvで段階的に下げて色を戻す）
// UI標準のシェーダー（UI/Default）と同じく、スクロールの切り抜き（RectMask2D）とマスクに対応する。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
Shader "Custom/UIMonsterTone"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _Silhouette ("魔物化の強さ（0=元の色, 1=紫の濃淡）", Range(0, 1)) = 1
        _ShadowColor ("濃淡の暗い色", Color) = (0.07, 0.05, 0.12, 1)
        _LightColor ("濃淡の明るい色", Color) = (0.59, 0.47, 0.75, 1)
        _ToneGain ("濃淡の明るさ", Range(0.5, 2.5)) = 1.25

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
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

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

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
                float4 worldPosition : TEXCOORD1;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;

            half _Silhouette;
            fixed4 _ShadowColor;
            fixed4 _LightColor;
            half _ToneGain;

            v2f vert (appdata v)
            {
                v2f o;
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = (tex2D(_MainTex, i.texcoord) + _TextureSampleAdd) * i.color;

                // 元の明暗を「暗い紫→明るい紫」の濃淡に置き換える（戦闘中の敵と同じ計算）
                half gray = dot(c.rgb, half3(0.299, 0.587, 0.114));
                half t = pow(saturate(gray * _ToneGain), 0.9);
                half3 tone = lerp(_ShadowColor.rgb, _LightColor.rgb, t);

                // 絵に描かれた赤い目は光らせたまま残す
                half redness = c.r - max(c.g, c.b);
                half glow = saturate((redness - 0.35) * 5.0) * step(0.55, c.r);
                tone = lerp(tone, c.rgb * 1.6, glow);

                c.rgb = lerp(c.rgb, tone, _Silhouette);

                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(c.a - 0.001);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
