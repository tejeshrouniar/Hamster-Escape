// Kittu the Hamster v3 — D10 Blasted (Wind Stretch + Soot Rim, URP 3D + SRP Batcher + Android TBDR)
Shader "Kittu/WindStretchSoot"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _SootRim("Soot Rim", Range(0.0, 1.0)) = 0.4
        _EarFlap("Ear Flap Flutter", Range(0.0, 1.0)) = 1.0
        [ToggleUI] _UseZAsUp("Use Z As Up (Blender FBX)", Float) = 1.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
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
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 posWS : TEXCOORD2;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _SootRim;
                half _EarFlap;
                half _UseZAsUp;
            CBUFFER_END

            float3 ToAnimSpace(float3 v)
            {
                return (_UseZAsUp > 0.5h) ? float3(v.x, v.z, -v.y) : v;
            }

            float3 FromAnimSpace(float3 a)
            {
                return (_UseZAsUp > 0.5h) ? float3(a.x, -a.z, a.y) : a;
            }

            float3 DeformWind(float3 posOS)
            {
                float3 a = ToAnimSpace(posOS);
                float topMask = (_UseZAsUp > 0.5h)
                    ? (0.12 + 0.88 * smoothstep(0.05, 0.42, a.y))
                    : (0.35 + 0.65 * smoothstep(-0.10, 0.30, a.y));
                float windPhase = frac(_Time.y * 6.0478878) * 6.2831853;
                a.z -= sin(windPhase + a.y * 12.0) * 0.045 * (float)_EarFlap * topMask;
                a.x *= 1.0 + 0.12 * (float)_EarFlap;
                return FromAnimSpace(a);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs vp = GetVertexPositionInputs(DeformWind(v.positionOS.xyz));
                o.positionCS = vp.positionCS;
                o.posWS = vp.positionWS;
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                float3 n = SafeNormalize(i.normalWS);
                float3 v = SafeNormalize(GetWorldSpaceViewDir(i.posWS));

                Light mainLight = GetMainLight();
                half ndl = saturate((half)dot(n, mainLight.direction));
                half3 lightColor = min((half3)(mainLight.color * mainLight.distanceAttenuation), half3(1.5h, 1.5h, 1.5h));
                half3 lighting = half3(0.38h, 0.37h, 0.36h) + lightColor * (0.62h * ndl);

                half rim = pow(max(1.0h - saturate((half)dot(n, v)), 1e-4h), 2.0h);
                half3 col = lerp(c.rgb * lighting, half3(0.14h, 0.13h, 0.13h), rim * _SootRim);
                col = BlendDistanceFog(col, i.positionCS);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma prefer_hlslcc gles
            #pragma target 3.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _SootRim;
                half _EarFlap;
                half _UseZAsUp;
            CBUFFER_END

            float3 ToAnimSpace(float3 v)
            {
                return (_UseZAsUp > 0.5h) ? float3(v.x, v.z, -v.y) : v;
            }

            float3 FromAnimSpace(float3 a)
            {
                return (_UseZAsUp > 0.5h) ? float3(a.x, -a.z, a.y) : a;
            }

            float3 DeformWind(float3 posOS)
            {
                float3 a = ToAnimSpace(posOS);
                float topMask = (_UseZAsUp > 0.5h)
                    ? (0.12 + 0.88 * smoothstep(0.05, 0.42, a.y))
                    : (0.35 + 0.65 * smoothstep(-0.10, 0.30, a.y));
                float windPhase = frac(_Time.y * 6.0478878) * 6.2831853;
                a.z -= sin(windPhase + a.y * 12.0) * 0.045 * (float)_EarFlap * topMask;
                a.x *= 1.0 + 0.12 * (float)_EarFlap;
                return FromAnimSpace(a);
            }

            Varyings ShadowVert(Attributes v)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(DeformWind(v.positionOS.xyz));
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirWS = SafeNormalize(_LightPosition - positionWS);
                #else
                    float3 lightDirWS = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirWS));
                o.positionCS = ApplyShadowClamping(positionCS);
                return o;
            }

            half4 ShadowFrag(Varyings i) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Lit"
}
