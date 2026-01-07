Shader "UI/LightBlueSwirlPaintBackground"
{
    Properties
    {
        _PixelSizeFac ("Pixel Size Factor (higher = finer)", Range(200, 2000)) = 900
        _SpinEase     ("Spin Ease", Range(0, 2)) = 0.5
        _SpinAmount   ("Spin Amount", Range(0, 1)) = 0.55
        _Contrast     ("Contrast", Range(0.5, 3)) = 1.2
        _SpeedMul     ("Paint Speed", Range(0, 2)) = 1.0
        _UVScale      ("UV Paint Scale", Range(5, 60)) = 28

        _ColorA ("Light Base", Color)   = (0.82, 0.94, 1.00, 1)
        _ColorB ("Light Blue", Color)   = (0.62, 0.86, 1.00, 1)
        _ColorC ("Blue Accent", Color)  = (0.35, 0.70, 0.98, 1)

        _Brightness ("Brightness Lift", Range(0, 0.5)) = 0.18
        _Saturation ("Saturation", Range(0, 1.5)) = 0.9
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Overlay" }

        Pass
        {
            ZWrite Off
            ZTest Always
            Cull Off
            Blend Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _PixelSizeFac;
            float _SpinEase;
            float _SpinAmount;
            float _Contrast;
            float _SpeedMul;
            float _UVScale;

            float4 _ColorA;
            float4 _ColorB;
            float4 _ColorC;

            float _Brightness;
            float _Saturation;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv  : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv  = v.uv;
                return o;
            }

            float3 saturateColor(float3 c, float sat)
            {
                float l = dot(c, float3(0.2126, 0.7152, 0.0722));
                return lerp(l.xxx, c, sat);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Work in "fragCoord" like Shadertoy (pixel space)
                float2 fragCoord = i.uv * _ScreenParams.xy;
                float2 iResolution = _ScreenParams.xy;

                // --- Pixelation coordinate setup (adapted) ---
                float pixel_size = length(iResolution) / _PixelSizeFac;
                float2 uv = (floor(fragCoord * (1.0 / pixel_size)) * pixel_size - 0.5 * iResolution) / length(iResolution);

                float uv_len = length(uv);

                // --- Swirl / spin ---
                float t = _Time.y;
                float speed = (t * _SpinEase * 0.1) + 302.2;

                float ang = atan2(uv.y, uv.x);
                float new_ang = ang + speed - _SpinEase * 20.0 * ( (_SpinAmount * uv_len) + (1.0 - _SpinAmount) );

                float2 mid = (iResolution / length(iResolution)) * 0.5;
                uv = (float2(uv_len * cos(new_ang) + mid.x, uv_len * sin(new_ang) + mid.y) - mid);

                // --- Paint warp loop ---
                uv *= _UVScale;
                float paintSpeed = t * _SpeedMul;

                float2 uv2 = float2(uv.x + uv.y, uv.x + uv.y);

                [unroll]
                for (int k = 0; k < 5; k++)
                {
                    uv2 += uv + cos(length(uv));
                    uv  += 0.5 * float2(
                        cos(5.1123314 + 0.353 * uv2.y + paintSpeed * 0.131121),
                        sin(uv2.x - 0.113 * paintSpeed)
                    );
                    uv  -= 1.0 * cos(uv.x + uv.y) - 1.0 * sin(uv.x * 0.711 - uv.y);
                }

                // --- Convert to "paint amount" 0..2 (adapted) ---
                float contrast_mod = (0.25 * _Contrast + 0.5 * _SpinAmount + 1.2);
                float paint_res = min(2.0, max(0.0, length(uv) * 0.035 * contrast_mod));

                float c1p = max(0.0, 1.0 - contrast_mod * abs(1.0 - paint_res));
                float c2p = max(0.0, 1.0 - contrast_mod * abs(paint_res));
                float c3p = 1.0 - min(1.0, c1p + c2p);

                // --- Light-blue palette (no dark/black base) ---
                // Similar mixing structure, but all colors remain bright.
                float3 col =
                    (_ColorA.rgb * c1p) +
                    (_ColorB.rgb * c2p) +
                    (_ColorC.rgb * c3p);

                // Subtle spec-ish highlights (kept soft)
                col += 0.08 * max(c1p * 5.0 - 4.0, 0.0);
                col += 0.10 * max(c2p * 5.0 - 4.0, 0.0);

                // Normalize brightness slightly so it stays “light”
                col = lerp(_ColorA.rgb, col, 0.85);

                // Post adjustments: keep UI-friendly (bright, low-contrast)
                col = saturateColor(col, _Saturation);
                col = saturate(col + _Brightness);

                return float4(col, 1.0);
            }

            ENDHLSL
        }
    }
}
