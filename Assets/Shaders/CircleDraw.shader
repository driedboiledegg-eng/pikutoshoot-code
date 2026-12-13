// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-13 魔法陣が「描かれていく」ための描き方（MagicCircleFx。docs/MAGIC_CIRCLE_PLAN.md「組み上がって出す」）
//   絵の真ん中からの向き・距離で、_Prog（0〜1）まで出来ている所だけを見せる。出来たての縁はペン先のように白く光る
//   _Mode 0：一周なぞる（_Start から時計回り。_Dir -1 で反時計回り）
//         1：左右から同時に（_Start から両側へ半周ずつ）
//         2：_Steps 個に分けて 1 つずつ灯る（_Start から）
//         3：外から内へ刻まれる　4：内から外へ広がる
//   色は SpriteRenderer の色を掛ける。コードで Shader.Find するので Assets/Editor/AlwaysIncludedShaders.cs の一覧に入れてある
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
Shader "Custom/CircleDraw"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Prog ("Progress", Range(0, 1)) = 1
        _Mode ("Mode", Float) = 0
        _Start ("Start (deg)", Float) = 90
        _Dir ("Direction", Float) = 1
        _Steps ("Steps", Float) = 6
        _Edge ("Pen edge", Float) = 0.08
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Prog, _Mode, _Start, _Dir, _Steps, _Edge;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
                float2 d = i.uv - 0.5;
                float r = saturate(length(d) * 2.0);
                float ang = degrees(atan2(d.y, d.x));
                // _Start からの角度（_Dir の向きに 0〜360）
                float rel = fmod((_Start - ang) * _Dir + 720.0, 360.0);
                float key;
                if (_Mode < 0.5) key = rel / 360.0;
                else if (_Mode < 1.5) key = min(rel, 360.0 - rel) / 180.0;
                else if (_Mode < 2.5) key = floor(rel / 360.0 * _Steps) / _Steps;
                else if (_Mode < 3.5) key = 1.0 - r;
                else key = r;
                if (_Prog < 0.999 && key >= _Prog) discard;
                // 出来たての縁はペン先のように白く光る
                float edge = _Mode > 1.5 && _Mode < 2.5 ? 1.0 / _Steps : _Edge;
                float hot = _Prog < 0.999 ? saturate(1.0 - (_Prog - key) / edge) : 0.0;
                c.rgb = lerp(c.rgb, float3(1.0, 1.0, 0.95), hot * 0.85);
                c.a = saturate(c.a * (1.0 + hot * 0.6));
                return c;
            }
            ENDCG
        }
    }
}
