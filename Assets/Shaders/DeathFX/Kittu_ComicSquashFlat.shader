// Kittu the Hamster v3 — D01 Flattened (PG-13 Comic Squash, URP 3D + SRP Batcher + Android TBDR)
Shader "Kittu/ComicSquashFlat"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _ScaleY("Squash Scale Y", Range(0.02, 1.0)) = 0.04
        _NormalFlatten("Normal Flatten", Range(0.0, 1.0)) = 1.0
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
                half _ScaleY;
                half _NormalFlatten;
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

            void DeformSquash(float3 posOS, float3 normalOS, out float3 outPosOS, out float3 outNormalOS)
            {
                float3 a = ToAnimSpace(posOS);
                float spread = lerp(1.65, 1.0, saturate(_ScaleY));
                a.y *= _ScaleY;
                a.xz *= spread;
                outPosOS = FromAnimSpace(a);

                float3 n = ToAnimSpace(normalOS);
                n = lerp(n, float3(0.0, 1.0, 0.0), _NormalFlatten);
                float nLen = length(n);
                n = nLen > 1e-5 ? (n / nLen) : float3(0.0, 1.0, 0.0);
                outNormalOS = FromAnimSpace(n);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 posOS;
                float3 normalOS;
                DeformSquash(v.positionOS.xyz, v.normalOS, posOS, normalOS);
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
                half3 lighting = half3(0.38h, 0.37h, 0.36h) + lightColor * (0.62h * ndl);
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
                half _ScaleY;
                half _NormalFlatten;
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

            void DeformSquash(float3 posOS, float3 normalOS, out float3 outPosOS, out float3 outNormalOS)
            {
                float3 a = ToAnimSpace(posOS);
                float spread = lerp(1.65, 1.0, saturate(_ScaleY));
                a.y *= _ScaleY;
                a.xz *= spread;
                outPosOS = FromAnimSpace(a);

                float3 n = ToAnimSpace(normalOS);
                n = lerp(n, float3(0.0, 1.0, 0.0), _NormalFlatten);
                float nLen = length(n);
                n = nLen > 1e-5 ? (n / nLen) : float3(0.0, 1.0, 0.0);
                outNormalOS = FromAnimSpace(n);
            }

            Varyings ShadowVert(Attributes v)
            {
                Varyings o;
                float3 posOS;
                float3 normalOS;
                DeformSquash(v.positionOS.xyz, v.normalOS, posOS, normalOS);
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
