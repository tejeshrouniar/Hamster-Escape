// Kittu the Hamster — #8 Smoothie (Swirl vortex respecting _BaseColor, URP 3D + SRP Batcher + Android TBDR)
Shader "Kittu/SwirlSilhouetteMask"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (0.86, 0.05, 0.11, 1)
        _AngularVel("Angular Velocity (deg/s)", Float) = 960.0
        _SwirlAmount("Swirl Amount", Range(0.0, 1.0)) = 0.85
        _GoreBlend("Gore Blend", Range(0.0, 1.0)) = 1.0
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
                half swirlY : TEXCOORD2;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _AngularVel;
                half _SwirlAmount;
                half _GoreBlend;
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

            void DeformSwirl(float3 posOS, float3 normalOS, out float3 outPosOS, out float3 outNormalOS, out half swirlY)
            {
                float3 a = ToAnimSpace(posOS);
                float spinCycles = frac(_Time.y * (_AngularVel / 360.0));
                float ang = (spinCycles * 6.2831853 + a.y * 5.0) * (float)_SwirlAmount;
                float s = sin(ang);
                float cs = cos(ang);
                a.xz = float2(a.x * cs - a.z * s, a.x * s + a.z * cs);
                outPosOS = FromAnimSpace(a);

                float3 n = ToAnimSpace(normalOS);
                n.xz = float2(n.x * cs - n.z * s, n.x * s + n.z * cs);
                outNormalOS = FromAnimSpace(n);
                swirlY = (_UseZAsUp > 0.5h) ? saturate((half)(a.y * 1.72)) : saturate((half)(a.y + 0.5));
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 posOS;
                float3 normalOS;
                half swirlY;
                DeformSwirl(v.positionOS.xyz, v.normalOS, posOS, normalOS, swirlY);
                o.positionCS = TransformObjectToHClip(posOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.normalWS = TransformObjectToWorldNormal(normalOS);
                o.swirlY = swirlY;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                float3 n = SafeNormalize(i.normalWS);
                Light mainLight = GetMainLight();
                half ndl = saturate((half)dot(n, mainLight.direction));
                half3 lightColor = min((half3)(mainLight.color * mainLight.distanceAttenuation), half3(1.5h, 1.5h, 1.5h));
                half3 lighting = half3(0.38h, 0.37h, 0.36h) + lightColor * (0.62h * ndl);

                // Compute frac in float so half precision never freezes the swirl stripes over long sessions.
                half swirl = smoothstep(0.35h, 0.65h, (half)frac((float)i.swirlY * 6.0 + _Time.y * 4.5));
                half3 brightTint = saturate(_BaseColor.rgb * 1.15h);
                half3 darkTint = _BaseColor.rgb * 0.42h;
                half3 gore = lerp(darkTint, brightTint, swirl) * (0.48h + 0.52h * lighting);
                half3 normalCol = tex * _BaseColor.rgb * lighting;
                half3 col = lerp(normalCol, gore, _GoreBlend);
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
                float _AngularVel;
                half _SwirlAmount;
                half _GoreBlend;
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

            void DeformSwirl(float3 posOS, float3 normalOS, out float3 outPosOS, out float3 outNormalOS)
            {
                float3 a = ToAnimSpace(posOS);
                float spinCycles = frac(_Time.y * (_AngularVel / 360.0));
                float ang = (spinCycles * 6.2831853 + a.y * 5.0) * (float)_SwirlAmount;
                float s = sin(ang);
                float cs = cos(ang);
                a.xz = float2(a.x * cs - a.z * s, a.x * s + a.z * cs);
                outPosOS = FromAnimSpace(a);

                float3 n = ToAnimSpace(normalOS);
                n.xz = float2(n.x * cs - n.z * s, n.x * s + n.z * cs);
                outNormalOS = FromAnimSpace(n);
            }

            Varyings ShadowVert(Attributes v)
            {
                Varyings o;
                float3 posOS;
                float3 normalOS;
                DeformSwirl(v.positionOS.xyz, v.normalOS, posOS, normalOS);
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
