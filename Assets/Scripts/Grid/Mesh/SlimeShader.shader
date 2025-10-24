Shader "Unlit/FireflyGlowWithAlpha"
{
    Properties
    {
        _MainTex ("Texture (Alpha)", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 1, 0.5, 1) // 基本となる光の色 (黄色っぽい白)
        _FlickerColor ("Flicker Color", Color) = (0.5, 1, 0.5, 1) // 変化先の光の色 (緑っぽい白)
        _Brightness ("Brightness", Range(1, 10)) = 2.0 // 全体の明るさ
        _GlowScale ("Glow Pattern Scale", Range(0.1, 10)) = 1.5 // 光の明滅パターンの大きさ
        _GlowSpeed ("Glow Speed", Range(0.1, 5)) = 1.0 // 明滅の速さ
        _ColorShiftSpeed ("Color Shift Speed", Range(0.1, 5)) = 0.7 // 色変化の速さ
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        LOD 100

        Pass
        {
            // 半透明をきれいに描画するためのおまじない
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
                float4 worldPos : TEXCOORD1; // ワールド座標を渡す
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _BaseColor;
            fixed4 _FlickerColor;
            float _Brightness;
            float _GlowScale;
            float _GlowSpeed;
            float _ColorShiftSpeed;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                // オブジェクトのローカル座標をワールド座標に変換
                o.worldPos = mul(unity_ObjectToWorld, v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // テクスチャから基本の色とアルファを取得
                fixed4 texColor = tex2D(_MainTex, i.uv);

                // もし完全に透明な部分なら描画しない (早期リターン)
                // この条件で完全に透明なピクセルは描画されなくなります。
                // ただし、Blend SrcAlpha OneMinusSrcAlphaがあるため、厳密には0.001など微妙な透明度は描画されます。
                // 完全に描画しない場合は 'clip(texColor.a - 0.001);' などを使用しますが、今回はスムーズなフェードを優先します。
                
                // --- ワールド座標と時間を使って、ゆらぎを生成 ---

                // 1. 明滅のためのノイズを生成 (sin波を利用)
                float glowNoise = sin(
                    (i.worldPos.x + i.worldPos.y) * _GlowScale + _Time.y * _GlowSpeed
                );
                glowNoise = glowNoise * 0.5 + 0.5;
                glowNoise = pow(glowNoise, 2.0);

                // 2. 色変化のためのノイズを生成 (明滅とは少しずらす)
                float colorNoise = sin(
                    i.worldPos.x * _GlowScale * 0.8 + i.worldPos.y * _GlowScale * 1.2 + _Time.y * _ColorShiftSpeed
                );
                colorNoise = colorNoise * 0.5 + 0.5;

                // 2つの色をノイズでブレンド
                fixed3 finalColor = lerp(_BaseColor.rgb, _FlickerColor.rgb, colorNoise);

                // 最終的な色とアルファを計算
                // 色に明るさを乗算
                // アルファは、テクスチャのアルファと明滅ノイズを乗算
                // 明滅の強さをテクスチャのアルファに依存させることで、透明な部分は光らないようにする
                fixed4 outputColor;
                outputColor.rgb = finalColor * _Brightness * texColor.a; // テクスチャのアルファが0なら光も0
                outputColor.a = texColor.a * glowNoise; // アルファもテクスチャに沿って明滅

                return outputColor;
            }
            ENDCG
        }
    }
}