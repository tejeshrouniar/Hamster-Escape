// Kittu the Hamster v3 — D03 Orbital Splat (Smear Stretch Trail, URP 3D + SRP Batcher + Android TBDR)
Shader "Kittu/SmearStretchTrail"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _VelocityStretch("Velocity Stretch", Range(1.0, 4.0)) = 2.8
        _StretchDir("Stretch Direction", Vector) = (0, 1, 0, 0)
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
                half smear : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _VelocityStretch;
                float4 _StretchDir;
                half _UseZAsUp;
            CBUFFER_END

            float3 FromAnimSpace(float3 a)
            {
                return (_UseZAsUp > 0.5h) ? float3(a.x, -a.z, a.y) : a;
            }

            void DeformSmear(float3 posOS, float3 normalOS, out float3 outPosOS, out float3 outNormalOS, out half smear)
            {
                float dLen = length(_StretchDir.xyz);
                float3 visualDir = dLen > 1e-5 ? (_StretchDir.xyz / dLen) : float3(0.0, 1.0, 0.0);
                float3 dir = FromAnimSpace(visualDir);

                // Smoothly cap stretch so high velocities stay funny and readable instead of turning into thin spikes.
                float extra = max((float)_VelocityStretch - 1.0, 0.0);
                float stretch = 1.0 + (extra / (1.0 + extra * 0.45));
                float along = dot(posOS, dir);
                float3 perp = posOS - dir * along;
                float squash = rsqrt(max(stretch, 1.0));
                outPosOS = dir * (along * stretch) + perp * squash;

                // Inverse-transpose normal transform for stretched volume-preserving silhouettes.
                float nAlong = dot(normalOS, dir);
                float3 nPerp = normalOS - dir * nAlong;
                outNormalOS = SafeNormalize(dir * (nAlong / max(stretch, 1.0)) + nPerp / max(squash, 1e-4));
                smear = saturate((half)(abs(along) * (stretch - 1.0) * 1.4));
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                half smear;
                float3 posOS;
                float3 normalOS;
                DeformSmear(v.positionOS.xyz, v.normalOS, posOS, normalOS, smear);
                o.positionCS = TransformObjectToHClip(posOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.smear = smear;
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
                half3 col = lerp(c.rgb * lighting, half3(1.0h, 0.96h, 0.88h), i.smear * 0.25h);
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
                half _VelocityStretch;
                float4 _StretchDir;
                half _UseZAsUp;
            CBUFFER_END

            float3 FromAnimSpace(float3 a)
            {
                return (_UseZAsUp > 0.5h) ? float3(a.x, -a.z, a.y) : a;
            }

            void DeformSmear(float3 posOS, float3 normalOS, out float3 outPosOS, out float3 outNormalOS)
            {
                float dLen = length(_StretchDir.xyz);
                float3 visualDir = dLen > 1e-5 ? (_StretchDir.xyz / dLen) : float3(0.0, 1.0, 0.0);
                float3 dir = FromAnimSpace(visualDir);
                float extra = max((float)_VelocityStretch - 1.0, 0.0);
                float stretch = 1.0 + (extra / (1.0 + extra * 0.45));
                float along = dot(posOS, dir);
                float3 perp = posOS - dir * along;
                float squash = rsqrt(max(stretch, 1.0));
                outPosOS = dir * (along * stretch) + perp * squash;

                float nAlong = dot(normalOS, dir);
                float3 nPerp = normalOS - dir * nAlong;
                outNormalOS = SafeNormalize(dir * (nAlong / max(stretch, 1.0)) + nPerp / max(squash, 1e-4));
            }

            Varyings ShadowVert(Attributes v)
            {
                Varyings o;
                float3 posOS;
                float3 normalOS;
                DeformSmear(v.positionOS.xyz, v.normalOS, posOS, normalOS);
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
