Shader "Particles/ExpandCircleParticle"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _TintColor ("Tint Color", Color) = (1,1,1,1)
        _EdgeSoftness ("Edge Softness", Range(0,0.5)) = 0.05
        _InnerFadePower ("Inner Fade Power", Range(0,4)) = 1.0
        _OuterRadius ("Outer Radius", Range(0.1,1.5)) = 1.0
        _InnerRadiusStart ("Inner Radius Start", Range(0,1)) = 0.0
        _InnerRadiusEnd ("Inner Radius End", Range(0,1.2)) = 1.0
        _Multiplier ("Color Multiplier", Range(0,4)) = 1.0
    }
    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        Lighting Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_particles
            #pragma multi_compile_fog

            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _TintColor;
            float _EdgeSoftness;
            float _InnerFadePower;
            float _OuterRadius;
            float _InnerRadiusStart;
            float _InnerRadiusEnd;
            float _Multiplier;

            struct appdata_t
            {
                float4 vertex    : POSITION;
                fixed4 color     : COLOR;

                // UV は TEXCOORD0.xy。残りの TEXCOORD0.zw に Custom1.x/y が入る可能性がある。
                float4 texcoord0 : TEXCOORD0;

                // 分割時は TEXCOORD1.xy に Custom1.z/w が入る。まとまっている環境でも安全のため受ける。
                float4 texcoord1 : TEXCOORD1;
            };

            struct v2f
            {
                float4 pos       : SV_POSITION;
                fixed4 color     : COLOR;
                float2 uv        : TEXCOORD0;
                float  progress  : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };

            v2f vert (appdata_t v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv  = TRANSFORM_TEX(v.texcoord0.xy, _MainTex);
                o.color = v.color * _TintColor;

                // Custom1.x は以下のいずれかに存在する:
                // 1) TEXCOORD1.x（Custom1 が 1 枠に収まる場合）
                // 2) TEXCOORD0.z（UV0.xy 使用により x/y が zw に押し出された場合）
                // どちらでも取得できるように合成する。
                float p_from_tc0 = v.texcoord0.z; // 想定: Custom1.x
                float p_from_tc1 = v.texcoord1.x; // 想定: Custom1.x（まとまっている場合）
                float p = max(p_from_tc0, p_from_tc1);
                o.progress = saturate(p);

                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv);

                float2 c = (i.uv - 0.5) * 2.0;
                float r = length(c);

                float outerR = _OuterRadius;
                float aOuter = 1.0 - smoothstep(outerR - _EdgeSoftness, outerR, r);

                float inner = lerp(_InnerRadiusStart, _InnerRadiusEnd, i.progress);
                float aInner = smoothstep(inner - _EdgeSoftness, inner, r);

                float thickness = max(outerR - inner, 0.0);
                float normThick = saturate(thickness / max(outerR, 1e-5));
                float fadeByThickness = pow(saturate(normThick), _InnerFadePower);

                float alpha = aOuter * aInner * fadeByThickness;

                fixed4 col = i.color * tex * _Multiplier;
                col.a *= alpha;

                clip(col.a - 0.001);

                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }
}
