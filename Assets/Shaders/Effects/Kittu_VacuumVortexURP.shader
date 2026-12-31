// Kittu / Squeak Out — Swirling translucent suction cone/funnel shader (URP 3D + SRP Batcher + Android TBDR)
Shader "Kittu/VacuumVortexURP"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (0.72, 0.90, 1.0, 0.65)
        _RingColor("Ring Color", Color) = (0.95, 0.99, 1.0, 1.0)
        _ScrollSpeed("Scroll Speed", Range(-10.0, 10.0)) = 3.5
        _SwirlTurns("Swirl Turns", Range(0.0, 12.0)) = 3.0
        _Intensity("Intensity", Range(0.0, 4.0)) = 1.2
        _Alpha("Alpha", Range(0.0, 1.0)) = 0.42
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
            Cull Off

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
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half edgeSoft : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _RingColor;
                half _ScrollSpeed;
                half _SwirlTurns;
                half _Intensity;
                half _Alpha;
            CBUFFER_END

            Varyings Vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs vp = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = vp.positionCS;
                o.uv = v.uv;

                float3 safeNormalOS = SafeNormalize(v.normalOS);
                float3 normalWS = SafeNormalize(TransformObjectToWorldNormal(safeNormalOS));
                float3 viewDirWS = SafeNormalize(GetWorldSpaceViewDir(vp.positionWS));
                // Soften grazing cone silhouettes so there are zero hard plastic edges.
                half ndv = abs((half)dot(normalWS, viewDirWS));
                o.edgeSoft = pow(max(ndv, 1e-4h), 0.55h);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half u = (half)i.uv.x;
                half v = saturate((half)i.uv.y);

                // Smoothly fade both ends (nozzle mouth v=0 and far intake v=1).
                half endFade = smoothstep(0.0h, 0.22h, v) * smoothstep(1.0h, 0.72h, v);

                // Quantize turns to nearest integer to prevent a UV seam where u wraps 1 -> 0.
                half turns = (_SwirlTurns < 0.5h) ? 0.0h : floor(_SwirlTurns + 0.5h);
                float t = _Time.y;

                // Positive +t*speed moves constant-phase bands toward v=0 (pulled into the nozzle).
                float spiralPhase = frac((float)u * (float)turns + (float)v * 2.5 + t * ((float)_ScrollSpeed * 0.35)) * 6.2831853;
                half spiral = smoothstep(0.35h, 0.92h, (half)(0.5 + 0.5 * sin(spiralPhase)));

                float ringPhase = frac((float)v * 4.0 + t * ((float)_ScrollSpeed * 0.55)) * 6.2831853;
                half rings = smoothstep(0.55h, 0.98h, (half)(0.5 + 0.5 * sin(ringPhase)));

                half pattern = saturate(spiral * 0.65h + rings * 0.85h);
                half nozzleBoost = lerp(1.25h, 0.75h, v);

                half3 col = lerp(_BaseColor.rgb, _RingColor.rgb, saturate(rings * 0.80h + spiral * 0.30h));
                col = min(col * (_Intensity * nozzleBoost), half3(3.0h, 3.0h, 3.0h));

                half alpha = saturate((0.18h + pattern * 0.82h) * endFade * _BaseColor.a * _Alpha * i.edgeSoft);
                if (DistanceFogAvailable() && IsFogEnabled())
                {
                    half fogT = (half)DistanceFogOcclusionFactor(DistanceFogNearToFarZ(i.positionCS));
                    alpha *= fogT;
                }
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
