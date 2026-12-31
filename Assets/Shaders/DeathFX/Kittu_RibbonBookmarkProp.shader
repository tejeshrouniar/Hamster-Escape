// Kittu the Hamster v3 — D12 Bookmarked (Paper-Thin Front-to-Back Squash, URP 3D + SRP Batcher + Android TBDR)
Shader "Kittu/RibbonBookmarkProp"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (0.431, 0.078, 0.137, 1)
        _SquashZ("Squash Z", Range(0.04, 1.0)) = 0.08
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
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _SquashZ;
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

            void DeformRibbon(float3 posOS, float3 normalOS, out float3 outPosOS, out float3 outNormalOS)
            {
                float3 a = ToAnimSpace(posOS);
                float flat = saturate(_SquashZ);
                a.z *= _SquashZ;
                a.y *= lerp(1.35, 1.0, flat);
                a.x *= lerp(1.12, 1.0, flat);
                outPosOS = FromAnimSpace(a);

                float3 n = ToAnimSpace(normalOS);
                float3 flatDir = float3(0.0, 0.0, (n.z >= 0.0) ? 1.0 : -1.0);
                n = lerp(flatDir, n, flat);
                float nLen = length(n);
                n = nLen > 1e-5 ? (n / nLen) : flatDir;
                outNormalOS = FromAnimSpace(n);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 posOS;
                float3 normalOS;
                DeformRibbon(v.positionOS.xyz, v.normalOS, posOS, normalOS);
                o.positionCS = TransformObjectToHClip(posOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.normalWS = TransformObjectToWorldNormal(normalOS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                float3 n = SafeNormalize(i.normalWS);
                Light mainLight = GetMainLight();
                half ndl = saturate((half)dot(n, mainLight.direction));
                half3 lightColor = min((half3)(mainLight.color * mainLight.distanceAttenuation), half3(1.5h, 1.5h, 1.5h));
                half3 lighting = half3(0.42h, 0.41h, 0.40h) + lightColor * (0.58h * ndl);
                half3 col = BlendDistanceFog(c.rgb * lighting, i.positionCS);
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
                half _SquashZ;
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

            void DeformRibbon(float3 posOS, float3 normalOS, out float3 outPosOS, out float3 outNormalOS)
            {
                float3 a = ToAnimSpace(posOS);
                float flat = saturate(_SquashZ);
                a.z *= _SquashZ;
                a.y *= lerp(1.35, 1.0, flat);
                a.x *= lerp(1.12, 1.0, flat);
                outPosOS = FromAnimSpace(a);

                float3 n = ToAnimSpace(normalOS);
                float3 flatDir = float3(0.0, 0.0, (n.z >= 0.0) ? 1.0 : -1.0);
                n = lerp(flatDir, n, flat);
                float nLen = length(n);
                n = nLen > 1e-5 ? (n / nLen) : flatDir;
                outNormalOS = FromAnimSpace(n);
            }

            Varyings ShadowVert(Attributes v)
            {
                Varyings o;
                float3 posOS;
                float3 normalOS;
                DeformRibbon(v.positionOS.xyz, v.normalOS, posOS, normalOS);
                float3 positionWS = TransformObjectToWorld(posOS);
                float3 normalWS = TransformObjectToWorldNormal(normalOS);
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
