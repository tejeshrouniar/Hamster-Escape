// Kittu / Squeak Out — Single-pass mesh-shaped transparent Fresnel highlight (URP 3D + SRP Batcher + Android TBDR)
Shader "Kittu/MeshHighlightURP"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1.0, 0.78, 0.25, 0.18)
        _HighlightColor("Highlight Color", Color) = (1.0, 0.76, 0.18, 1.0)
        _OutlineWidth("Outline Width", Range(0.0, 0.12)) = 0.02
        _FresnelPower("Fresnel Power", Range(0.5, 8.0)) = 2.2
        _PulseSpeed("Pulse Speed", Range(0.0, 15.0)) = 6.0
        _Alpha("Alpha", Range(0.0, 1.0)) = 0.55
    }
    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma prefer_hlslcc gles
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _HighlightColor;
                half _OutlineWidth;
                half _FresnelPower;
                half _PulseSpeed;
                half _Alpha;
            CBUFFER_END

            Varyings Vert(Attributes v)
            {
                Varyings o;

                float3 safeNormalOS = SafeNormalize(v.normalOS);

                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 normalWS = SafeNormalize(TransformObjectToWorldNormal(safeNormalOS));

                // Gentle world-space extrusion keeps uniform shell thickness even on non-uniformly scaled props.
                posWS += normalWS * _OutlineWidth;
                o.positionCS = TransformWorldToHClip(posWS);

                // Vertex-stage Fresnel minimizes fragment ALU cost on Android Mali/Adreno TBDR GPUs.
                float3 viewDirWS = SafeNormalize(GetWorldSpaceViewDir(posWS));
                half ndv = saturate((half)dot(normalWS, viewDirWS));
                half fresnel = pow(max(1.0h - ndv, 1e-4h), max(_FresnelPower, 0.1h));
                float pulsePhase = frac(_Time.y * ((float)_PulseSpeed * 0.15915494)) * 6.2831853;
                half pulse = 0.72h + 0.28h * (half)sin(pulsePhase);

                half3 rgb = lerp(_BaseColor.rgb, _HighlightColor.rgb, saturate(fresnel * 1.15h + 0.15h));
                half alpha = saturate(lerp(_BaseColor.a * 0.45h, _HighlightColor.a, fresnel) * _Alpha * pulse);
                o.color = half4(rgb, alpha);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half alpha = i.color.a;
                if (DistanceFogAvailable() && IsFogEnabled())
                {
                    half fogT = (half)DistanceFogOcclusionFactor(DistanceFogNearToFarZ(i.positionCS));
                    alpha *= fogT;
                }
                return half4(i.color.rgb, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
