Shader "Custom/InGame_Background"
{
    Properties
    {
        _BackgroundColor ("Background Color", Color) = (0.94, 0.97, 0.95, 1)
        _GridColor       ("Grid / Fill Color", Color) = (0.18, 0.22, 0.20, 1)
        _Alpha           ("Alpha", Range(0,1)) = 1.0

        // 正六角形の外接半径（ワールド）。ポイントトップ配置。
        _HexRadius       ("Hex Radius (World, circumradius)", Float) = 0.5
        // グリッド線の太さ（ワールド）
        _LineWidth       ("Line Width (World)", Float) = 0.04
        // エッジのソフトさ（AA幅、ワールド）
        _EdgeSoft        ("Edge Softness (World)", Float) = 0.01

        // 各セルを塗る確率（0..1）
        _FillProbability ("Fill Probability (0..1)", Range(0,1)) = 0.35
        // 乱数シード
        _Seed            ("Random Seed", Float) = 0.0
        // 線の下に潜らせないための内側オフセット（0で無効）
        _FillInset       ("Fill Inset (World)", Float) = 0.0

        // グリッドの回転（度）と回転原点（ワールド）
        _RotationDeg     ("Rotation (Degrees)", Float) = 0.0
        _RotationOriginWS("Rotation Origin (World XY)", Vector) = (0,0,0,0)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        ZWrite Off
        Cull Back
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "UnlitHexGrid"
            CGPROGRAM
            #pragma vertex   vert
            #pragma fragment frag
            #pragma target   3.0

            #include "UnityCG.cginc"

            fixed4 _BackgroundColor;
            fixed4 _GridColor;
            float  _Alpha;

            float  _HexRadius;
            float  _LineWidth;
            float  _EdgeSoft;

            float  _FillProbability;
            float  _Seed;
            float  _FillInset;

            float  _RotationDeg;
            float4 _RotationOriginWS;

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 pos     : SV_Position;
                float2 worldXY : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float4 w = mul(unity_ObjectToWorld, v.vertex);
                o.pos     = UnityObjectToClipPos(v.vertex);
                o.worldXY = w.xy;
                return o;
            }

            // 簡易ハッシュ（0..1）
            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            // d<=0 を1、外側へ滑らかに0
            float aaFill(float d, float soft)
            {
                float w = max(soft, fwidth(d));
                return 1.0 - smoothstep(0.0, w, d);
            }

            // 2D回転（原点指定）
            float2 rotate2D(float2 p, float2 origin, float s, float c)
            {
                float2 q = p - origin;
                float2 r = float2(c * q.x - s * q.y, s * q.x + c * q.y);
                return r + origin;
            }

            // ポイントトップ正六角形のSDF（外接半径 r）
            float sdHexPointy(float2 p, float r)
            {
                // 0.5 = cos(60°), 0.8660254 = sin(60°)
                p = abs(p);
                return max(dot(p, float2(0.5, 0.8660254)), p.x) - r;
            }

            // Axial座標（ポイントトップ）へ変換（Red Blobの式に準拠）
            // size = 外接半径
            float2 worldToAxial_Pointy(float2 x, float size)
            {
                float q = (0.57735027 * x.x - 0.33333334 * x.y) / size; // sqrt(3)/3, 1/3
                float r = (0.66666667 * x.y) / size;                    // 2/3
                return float2(q, r);
            }

            // Axial→Cube丸め（最近の整数六角）
            float3 cubeRound(float3 c)
            {
                float3 rc = round(c);
                float3 d  = abs(rc - c);
                if (d.x > d.y && d.x > d.z)
                {
                    rc.x = -rc.y - rc.z;
                }
                else if (d.y > d.z)
                {
                    rc.y = -rc.x - rc.z;
                }
                else
                {
                    rc.z = -rc.x - rc.y;
                }
                return rc;
            }

            // Axial→ワールド（ポイントトップ）
            float2 axialToWorld_Pointy(float2 qr, float size)
            {
                float q = qr.x;
                float r = qr.y;
                float x = size * 1.7320508 * (q + 0.5 * r); // sqrt(3)
                float y = size * 1.5 * r;
                return float2(x, y);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // 回転適用
                float ang = _RotationDeg * (UNITY_PI / 180.0);
                float s = sin(ang);
                float c = cos(ang);
                float2 X = rotate2D(i.worldXY, _RotationOriginWS.xy, s, c);

                // 六角のサイズ
                float R = max(_HexRadius, 1e-5);

                // ワールド→Axial（小数）
                float2 qr_f = worldToAxial_Pointy(X, R);

                // Axial→Cube→丸め→整数Axial
                float qf = qr_f.x;
                float rf = qr_f.y;
                float xf = qf;
                float zf = rf;
                float yf = -xf - zf;
                float3 cFrac = float3(xf, yf, zf);
                float3 cRound = cubeRound(cFrac);
                float2 qr_i = float2(cRound.x, cRound.z); // (q, r)

                // セル中心（ワールド）
                float2 C = axialToWorld_Pointy(qr_i, R);

                // ローカル座標
                float2 p = X - C;

                // グリッド線マスク（境界帯）
                float halfW = 0.5 * _LineWidth;
                float dBorder = abs(sdHexPointy(p, R)) - halfW;
                float gridMask = aaFill(dBorder, _EdgeSoft);

                // セル塗り判定（決定論的）
                float r = hash21(qr_i * 37.2 + _Seed * 11.1);
                float fillYes = step(r, _FillProbability);

                // 線の内側にオフセットした塗り
                float inset = max(_FillInset, 0.0) + halfW;
                float dFill = sdHexPointy(p, R - inset);
                float fillMask = fillYes * aaFill(dFill, _EdgeSoft);

                // 合成（線と塗りは同色）
                float mask = saturate(max(gridMask, fillMask));
                float3 col = lerp(_BackgroundColor.rgb, _GridColor.rgb, mask);
                return fixed4(col, _Alpha);
            }
            ENDCG
        }
    }

    Fallback Off
}
