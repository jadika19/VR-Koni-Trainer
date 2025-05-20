Shader "Custom/TribleTexture"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _MainTex ("Albedo (RGB) [0,1]", 2D) = "white" {}
        _SecondTex ("Second Texture [-1,0]", 2D) = "white" {}
        _ThirdTex ("Default Texture", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0, 1)) = 0.5
        _Metallic ("Metallic", Range(0, 1)) = 0.0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows

        #pragma target 3.0

        sampler2D _MainTex;
        sampler2D _SecondTex;
        sampler2D _ThirdTex; // Now used for default

        struct Input
        {
            float2 uv_MainTex;
        };

        half _Glossiness;
        half _Metallic;
        fixed4 _Color;

        UNITY_INSTANCING_BUFFER_START(Props)
        UNITY_INSTANCING_BUFFER_END(Props)

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 uv = IN.uv_MainTex;

            fixed4 finalColor;
            
            if (uv.x >= 0.0 && uv.x <= 1.0 && uv.y >= 0.0 && uv.y <= 1.0)
            {
                // If UV is in [0, 1], sample _MainTex
                finalColor = tex2D(_MainTex, uv);
            }
            
            else if (uv.x >= -1.0 && uv.x <= 0.0 && uv.y >= -1.0 && uv.y <= 0.0)
            {
                // If UV is in [0, 1], sample _SecondTex
                finalColor = tex2D(_SecondTex, uv);
            }
            else
            {
                // Use _ThirdTex for any other UV values
                 finalColor = tex2D(_ThirdTex, uv);
            }

            // Apply the global tint color
            finalColor *= _Color;

            // Set the final surface properties
            o.Albedo = finalColor.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = finalColor.a; // Use the alpha of the chosen texture sample
        }
        ENDCG
    }
    FallBack "Standard"
}