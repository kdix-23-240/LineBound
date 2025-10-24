Shader "Custom/SpriteRendererFillAmount"
{
    Properties
    {
        [NoScaleOffset]
        _MainTex ("Texture", 2D) = "white" {}
        _FillAmount ("FillAmount", Range(0, 1)) = 0
        [MaterialToggle]
        _Reverse ("Reverse", float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color  : COLOR;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float4 color  : COLOR;
                float2 uv     : TEXCOORD0;
            };

            sampler2D _MainTex;
            float     _FillAmount;
            float     _Reverse;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv     = v.uv;
                o.color  = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // 元色取得
                fixed4 col = tex2D(_MainTex, i.uv) * i.color;

                // スプライト中心からのベクトル（UV基準）
                float2 d = i.uv - float2(0.5, 0.5);

                // 角度を取得（-PI..PI, 0は+X方向、反時計回りに増加）
                float ang = atan2(d.y, d.x);

                // 起点を12時方向にするため -PI/2 で回転し、[0,1) に正規化
                // top(12時)=0, left=0.25, bottom=0.5, right=0.75
                float t = frac((ang - (UNITY_PI * 0.5)) / (2.0 * UNITY_PI));

                // 進行方向の切替（_Reverse=0: 反時計回りで t <= Fill、=1: 時計回りで t >= 1-Fill）
                float fill = saturate(_FillAmount);
                float mask = lerp(fill - t, t - (1.0 - fill), _Reverse);

                // 角度マスクでクリップ
                clip(mask);

                return col;
            }
            ENDCG
        }
    }
}
