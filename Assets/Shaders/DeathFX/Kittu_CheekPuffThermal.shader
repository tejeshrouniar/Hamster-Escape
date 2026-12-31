// Kittu the Hamster v3 — D07 Forbidden Snack (Cheek Puff Thermal, URP 3D + SRP Batcher + Android TBDR)
Shader "Kittu/CheekPuffThermal"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _CheekScale("Cheek Puff Scale", Range(1.0, 2.5)) = 2.1
        _BlushColor("Blush Red", Color) = (0.784, 0.243, 0.216, 1)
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
                half _CheekScale;
                half4 _BlushColor;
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

            float3 DeformCheeks(float3 posOS)
            {
                float3 a = ToAnimSpace(posOS);
                // Measured Pip FBX bounds in anim space: X [-0.25,0.25], Y [0,0.58] (feet=0), Z [-0.46,+0.46] (nose=+0.46).
                float headY = (_UseZAsUp > 0.5h) ? smoothstep(0.06, 0.32, a.y) : smoothstep(-0.15, 0.35, a.y);
                float headZ = (_UseZAsUp > 0.5h) ? (0.25 + 0.75 * smoothstep(-0.12, 0.24, a.z)) : 1.0;
                float headMask = headY * headZ;
                float cheekBias = 0.65 + 0.55 * saturate(abs(a.x) * 3.5);
                float extra = max((float)_CheekScale - 1.0, 0.0) * headMask;
                a.x *= 1.0 + extra * 0.36 * cheekBias;
                if (_UseZAsUp > 0.5h)
                {
                    a.z += max(a.z, 0.0) * extra * 0.16;
                }
                else
                {
                    a.z *= 1.0 + extra * 0.20;
                }
                return FromAnimSpace(a);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(DeformCheeks(v.positionOS.xyz));
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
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

                half pulse = 0.5h + 0.5h * (half)sin(frac(_Time.y * 1.5915494) * 6.2831853);
                half3 col = lerp(c.rgb, _BlushColor.rgb, saturate((_CheekScale - 1.0h) * 0.45h) * (0.6h + 0.4h * pulse));
                col = BlendDistanceFog(col * lighting, i.positionCS);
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
                half _CheekScale;
                half4 _BlushColor;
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

            float3 DeformCheeks(float3 posOS)
            {
                float3 a = ToAnimSpace(posOS);
                // Measured Pip FBX bounds in anim space: X [-0.25,0.25], Y [0,0.58] (feet=0), Z [-0.46,+0.46] (nose=+0.46).
                float headY = (_UseZAsUp > 0.5h) ? smoothstep(0.06, 0.32, a.y) : smoothstep(-0.15, 0.35, a.y);
                float headZ = (_UseZAsUp > 0.5h) ? (0.25 + 0.75 * smoothstep(-0.12, 0.24, a.z)) : 1.0;
                float headMask = headY * headZ;
                float cheekBias = 0.65 + 0.55 * saturate(abs(a.x) * 3.5);
                float extra = max((float)_CheekScale - 1.0, 0.0) * headMask;
                a.x *= 1.0 + extra * 0.36 * cheekBias;
                if (_UseZAsUp > 0.5h)
                {
                    a.z += max(a.z, 0.0) * extra * 0.16;
                }
                else
                {
                    a.z *= 1.0 + extra * 0.20;
                }
                return FromAnimSpace(a);
            }

            Varyings ShadowVert(Attributes v)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(DeformCheeks(v.positionOS.xyz));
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
