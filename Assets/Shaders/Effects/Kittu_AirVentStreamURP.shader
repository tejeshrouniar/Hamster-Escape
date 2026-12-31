// Kittu / Squeak Out — Rising wavy airflow ribbon/column shader for heat vents & hair dryer (URP 3D + SRP Batcher)
Shader "Kittu/AirVentStreamURP"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color (Bottom)", Color) = (1.0, 0.30, 0.08, 0.90)
        _TipColor("Tip Color (Top)", Color) = (1.0, 0.78, 0.25, 0.65)
        _ScrollSpeed("Scroll Speed", Range(-8.0, 8.0)) = 2.6
        _WaveAmp("Wave Amplitude", Range(0.0, 0.4)) = 0.08
        _Alpha("Alpha", Range(0.0, 1.0)) = 0.48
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
                half viewFade : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _TipColor;
                half _ScrollSpeed;
                half _WaveAmp;
                half _Alpha;
            CBUFFER_END

            Varyings Vert(Attributes v)
            {
                Varyings o;

                float3 safeNormalOS = SafeNormalize(v.normalOS);

                float vCoord = saturate(v.uv.y);
                float anchor = smoothstep(0.0, 0.30, vCoord);
                float t = _Time.y;
                float speed = (float)_ScrollSpeed;
                float wavePhase = frac(vCoord * 1.5 - t * (speed * 0.2546479) + v.uv.x) * 6.2831853;
                float billowPhase = frac(vCoord * 1.4323945 - t * (speed * 0.3342254)) * 6.2831853;
                float wave = sin(wavePhase);
                float billow = sin(billowPhase);

                float3 p = v.positionOS.xyz;
                p.x += wave * (float)_WaveAmp * anchor;
                p += safeNormalOS * (billow * ((float)_WaveAmp * 0.35) * anchor);

                VertexPositionInputs vp = GetVertexPositionInputs(p);
                o.positionCS = vp.positionCS;
                o.uv = v.uv;

                float3 normalWS = SafeNormalize(TransformObjectToWorldNormal(safeNormalOS));
                float3 viewDirWS = SafeNormalize(GetWorldSpaceViewDir(vp.positionWS));
                half ndv = abs((half)dot(normalWS, viewDirWS));
                o.viewFade = lerp(0.55h, 1.0h, pow(max(ndv, 1e-4h), 0.5h));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half u = (half)i.uv.x;
                half v = saturate((half)i.uv.y);
                float t = _Time.y;

                // Softly lift off the vent grate at v=0 and dissolve smoothly at the top v=1.
                half vFade = smoothstep(0.0h, 0.14h, v) * smoothstep(1.0h, 0.56h, v);

                // Negative -t*speed pushes constant-phase waves upward (+v).
                float vF = (float)v;
                float uF = (float)u;
                float speed = (float)_ScrollSpeed;
                float wobble = sin(frac(vF * 1.5915494 - t * (speed * 0.2228169)) * 6.2831853) * 0.08;
                float sway = 0.15 * sin(frac(vF - t * (speed * 0.15915494)) * 6.2831853);
                float streamA = sin(frac((uF + wobble) * 3.0 + sway) * 6.2831853);
                float streamB = sin(frac(vF * 3.2 - t * (speed * 0.85) + uF * 2.0) * 6.2831853);

                half streakA = smoothstep(0.28h, 0.90h, (half)(0.5 + 0.5 * streamA));
                half streakB = (half)(0.5 + 0.5 * streamB);
                half ribbons = streakA * (0.45h + 0.55h * streakB);

                // Smoothly shifts from fiery red-orange to warm golden-amber when _BaseColor/_TipColor change.
                half3 gradCol = lerp(_BaseColor.rgb, _TipColor.rgb, smoothstep(0.05h, 0.88h, v));
                half3 col = min(gradCol * (0.85h + 0.55h * ribbons), half3(3.0h, 3.0h, 3.0h));
                half colAlpha = lerp(_BaseColor.a, _TipColor.a, v);

                half alpha = saturate((0.20h + ribbons * 0.80h) * vFade * colAlpha * _Alpha * i.viewFade);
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
