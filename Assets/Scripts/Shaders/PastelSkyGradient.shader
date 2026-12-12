Shader "IsoBotSokoban/PastelSkyGradient"
{
    Properties
    {
        _TopColor ("Top Sky Blue", Color) = (0.686, 0.855, 0.949, 1)
        _MidColor ("Horizon Mist", Color) = (0.894, 0.937, 0.961, 1)
        _BottomColor ("Warm Peach Glow", Color) = (0.988, 0.878, 0.776, 1)
        _SunColor ("Sun Bloom", Color) = (1.0, 0.955, 0.88, 1)
        _SunDir ("Sun Direction", Vector) = (-0.55, 0.25, -0.45, 0)
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 viewDirWS  : TEXCOORD0;
                float4 screenPos  : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _MidColor;
                half4 _BottomColor;
                half4 _SunColor;
                float4 _SunDir;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.viewDirWS = IN.positionOS.xyz;
                OUT.screenPos = ComputeScreenPos(OUT.positionCS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Works seamlessly for both Orthographic and Perspective cameras!
                float2 uv = IN.screenPos.xy / max(IN.screenPos.w, 0.0001);
                // Diagonal sunlit gradient: warm peach bottom-left -> airy pastel blue top-right
                float grad = saturate(uv.y * 0.72 + uv.x * 0.36 - 0.06);

                half3 lower = lerp(_BottomColor.rgb, _MidColor.rgb, smoothstep(0.0, 0.58, grad));
                half3 sky = lerp(lower, _TopColor.rgb, smoothstep(0.45, 1.0, grad));

                // Warm sunlit apricot glow cushion in lower-left like the illustration
                float glowDist = length((uv - float2(0.14, 0.14)) * float2(0.95, 1.25));
                float sunHalo = exp(-glowDist * glowDist * 1.9) * 0.24;
                sky = saturate(sky + _SunColor.rgb * sunHalo);

                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
