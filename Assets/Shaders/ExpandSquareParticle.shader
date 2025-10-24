Shader "Unlit/SquareHoleParticle_FixedPacking"
{
    Properties
    {
        _Color ("Color (RGBA)", Color) = (1,1,1,1)
        _EdgeSoftness ("Edge Softness", Range(0.0001, 0.2)) = 0.02
        _HoleStart ("Hole Start (0..1)", Range(0.0, 1.0)) = 0.0
        _UseAdd ("Additive (0=Alpha, 1=Add)", Range(0,1)) = 0
        _MainTex ("MainTex (Optional)", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _EdgeSoftness;
            float _HoleStart;
            float _UseAdd;

            // 注意：
            // - UV は TEXCOORD0.xy
            // - Custom1.xy は TEXCOORD0.zw に詰められる（Unity の自動割当）
            // - Custom1.zw は TEXCOORD1.xy に入ることが多い
            struct appdata
            {
                float4 vertex : POSITION;
                float4 uv01   : TEXCOORD0; // xy = UV, zw = (Custom1.x, Custom1.y)
                float2 c1zw   : TEXCOORD1; // = (Custom1.z, Custom1.w) ※未使用でも確保
                float4 color  : COLOR;
            };

            struct v2f
            {
                float4 pos   : SV_POSITION;
                float2 uv    : TEXCOORD0;
                fixed4 color : COLOR;
                float  t     : TEXCOORD1;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos   = UnityObjectToClipPos(v.vertex);
                o.uv    = TRANSFORM_TEX(v.uv01.xy, _MainTex);
                o.color = v.color * _Color;

                // 進行度は基本 TEXCOORD0.z（= Custom1.x）から取得
                float t_from_tc0z = v.uv01.z;

                // もし 0 しか入っていない環境があれば、TEXCOORD1.x（= Custom1.z）をフォールバックで参照
                // （どちらかに値が入っていれば OK）
                float t_fallback  = v.c1zw.x;
                float t           = (t_from_tc0z > 0.000001 || t_fallback <= 0.000001) ? t_from_tc0z : t_fallback;

                o.t = saturate(t);
                return o;
            }

            // 正方形の SDF ベースで「外枠 − 内側穴」のアルファを作る
            float ringAlpha(float2 uv, float hole, float edge)
            {
                float2 p = uv * 2.0 - 1.0;                 // -1..1
                float aOuter = max(abs(p.x), abs(p.y)) - 1.0;
                float aInner = max(abs(p.x), abs(p.y)) - hole;

                float outerA = 1.0 - smoothstep(0.0, edge, aOuter);
                float innerA = 1.0 - (1.0 - smoothstep(0.0, edge, aInner)); // = smoothstep(0,edge,aInner)
                // ↑読みやすさ優先。結果は smoothstep(0,edge,aInner)

                return saturate(outerA * smoothstep(0.0, edge, aInner));
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float hole = lerp(_HoleStart, 1.0, i.t);

                fixed4 tex = tex2D(_MainTex, i.uv);

                float a = ringAlpha(i.uv, hole, _EdgeSoftness);

                fixed4 col = i.color * tex;
                col.a *= a;

                if (_UseAdd >= 0.5)
                {
                    col.rgb *= col.a;
                }

                if (col.a <= 0.0001)
                {
                    col.rgb = 0;
                }

                return col;
            }
            ENDCG
        }
    }
}
