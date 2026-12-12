Shader "IsoBotSokoban/PortalEnergy"
{
    Properties
    {
        _BaseColor ("Energy Color", Color) = (0.35, 1.0, 0.68, 1)
        _CoreColor ("Core Color", Color) = (0.88, 1.0, 0.94, 1)
        _Intensity ("Emission Intensity", Range(0, 4)) = 2.0
        _Opacity ("Opacity", Range(0, 1)) = 0.82
        _Speed ("Scroll Speed", Float) = 1.4
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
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
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _CoreColor;
                float _Intensity;
                float _Opacity;
                float _Speed;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 p = IN.uv * 2.0 - 1.0;
                float t = _Time.y * _Speed;

                // Diamond hologram pulse inside the archway (matches the pic!)
                float diamond = abs(p.x) * 1.25 + abs(p.y) * 0.72;
                float outerRing = smoothstep(0.08, 0.0, abs(diamond - 0.62));
                float innerRing = smoothstep(0.06, 0.0, abs(diamond - 0.34));
                float wave = 0.5 + 0.5 * sin(diamond * 12.0 - t * 3.5);
                float edgeGlow = smoothstep(0.2, 1.0, max(abs(p.x), abs(p.y)));

                float energy = saturate(0.28 + outerRing * 0.95 + innerRing * 0.65 + wave * 0.22 + edgeGlow * 0.45);
                half3 col = lerp(_BaseColor.rgb, _CoreColor.rgb, saturate(outerRing + innerRing * 0.7));
                col *= _Intensity;

                float alpha = saturate(_Opacity * (0.35 + energy * 0.65));
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
