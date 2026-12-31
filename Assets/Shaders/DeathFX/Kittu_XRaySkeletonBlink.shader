// Kittu the Hamster v3 — D05 Crispy Kittu (Cartoon X-Ray Blink + Soot, URP 3D + SRP Batcher + Android TBDR)
Shader "Kittu/XRaySkeletonBlink"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _XRayTex("X-Ray Skull/Ribs Texture", 2D) = "black" {}
        _FlickerHz("Flicker Hz", Range(1.0, 30.0)) = 14.0
        _SootTint("Soot Tint", Range(0.0, 1.0)) = 0.55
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
                float2 xrayUV : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float3 posWS : TEXCOORD3;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_XRayTex);
            SAMPLER(sampler_XRayTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _XRayTex_TexelSize;
                half4 _BaseColor;
                half _FlickerHz;
                half _SootTint;
                half _UseZAsUp;
            CBUFFER_END

            float3 ToAnimSpace(float3 v)
            {
                return (_UseZAsUp > 0.5h) ? float3(v.x, v.z, -v.y) : v;
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs vp = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = vp.positionCS;
                o.posWS = vp.positionWS;
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);

                // Pip FBX packs UVs into 4 atlas quadrants; project X-ray cleanly along anim-space (X width, Z nose-to-tail).
                float3 a = ToAnimSpace(v.positionOS.xyz);
                float2 projUV = clamp(float2(a.x / 0.54 + 0.5, a.z / 0.96 + 0.5), 0.005, 0.995);
                o.xrayUV = (_UseZAsUp > 0.5h) ? projUV : v.uv;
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

                // Compute flicker phase in float so binary16 half precision never freezes after ~64s.
                half blink = step(0.5h, (half)frac(_Time.y * (float)_FlickerHz));
                half3 soot = lerp(c.rgb * lighting, half3(0.11h, 0.10h, 0.10h) * (0.6h + 0.4h * ndl), _SootTint);

                // Unity built-in "black" fallback texture is 4x4; any real skull/ribs texture is > 8px wide.
                half hasXRayTex = (half)step(8.5, _XRayTex_TexelSize.z);
                half4 xr = SAMPLE_TEXTURE2D(_XRayTex, sampler_XRayTex, i.xrayUV);
                half texMask = saturate(max(max(xr.r, xr.g), xr.b) * xr.a);
                half3 texXray = lerp(half3(0.02h, 0.08h, 0.18h), xr.rgb * half3(0.90h, 1.02h, 1.08h), texMask);

                // Stylized fallback skull (with hollow eye sockets) + spine + torso-clipped rib bands when _XRayTex is unassigned.
                half2 ux = frac(i.xrayUV);
                half ribDist = abs(ux.x - 0.5h) * 2.0h;
                half torsoMask = smoothstep(0.14h, 0.24h, ux.y) * smoothstep(0.66h, 0.56h, ux.y);
                half ribWave = 0.5h + 0.5h * (half)sin(((float)ux.y * 9.0 - (float)ribDist * 0.55) * 6.2831853);
                half ribBand = smoothstep(0.45h, 0.70h, ribWave) * smoothstep(0.88h, 0.36h, ribDist) * torsoMask;
                half spine = (1.0h - smoothstep(0.03h, 0.08h, abs(ux.x - 0.5h))) * smoothstep(0.06h, 0.14h, ux.y) * smoothstep(0.76h, 0.64h, ux.y);
                half skullBody = 1.0h - smoothstep(0.20h, 0.26h, length((ux - half2(0.5h, 0.74h)) * half2(1.0h, 1.30h)));
                half eyeL = 1.0h - smoothstep(0.055h, 0.085h, length((ux - half2(0.41h, 0.76h)) * half2(1.0h, 1.15h)));
                half eyeR = 1.0h - smoothstep(0.055h, 0.085h, length((ux - half2(0.59h, 0.76h)) * half2(1.0h, 1.15h)));
                half skullMask = saturate(skullBody * (1.0h - max(eyeL, eyeR)));
                half procMask = saturate(max(max(ribBand, spine * 0.85h), skullMask));
                half3 procXray = lerp(half3(0.02h, 0.08h, 0.18h), half3(0.78h, 0.97h, 1.0h), procMask);

                half rim = pow(max(1.0h - saturate((half)dot(n, v)), 1e-4h), 2.5h);
                half3 xray = lerp(procXray, texXray, hasXRayTex) + half3(0.35h, 0.90h, 1.0h) * (rim * 0.55h);
                half3 col = lerp(soot, xray, blink * 0.88h);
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
            TEXTURE2D(_XRayTex);
            SAMPLER(sampler_XRayTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _XRayTex_TexelSize;
                half4 _BaseColor;
                half _FlickerHz;
                half _SootTint;
                half _UseZAsUp;
            CBUFFER_END

            Varyings ShadowVert(Attributes v)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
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
