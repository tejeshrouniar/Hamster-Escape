// Kittu / Squeak Out — Translucent glossy rippling water shader for #2 Bottle Diversion (URP 3D + SRP Batcher)
Shader "Kittu/WaterRippleURP"
{
    Properties
    {
        _ShallowColor("Shallow Color", Color) = (0.38, 0.78, 0.94, 0.75)
        _DeepColor("Deep Color", Color) = (0.08, 0.36, 0.62, 0.95)
        _RippleSpeed("Ripple Speed", Range(0.0, 8.0)) = 1.8
        _RippleScale("Ripple Scale", Range(1.0, 32.0)) = 8.0
        _Alpha("Alpha", Range(0.0, 1.0)) = 0.72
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
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 posWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half _RippleSpeed;
                half _RippleScale;
                half _Alpha;
            CBUFFER_END

            Varyings Vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs vp = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = vp.positionCS;
                o.posWS = vp.positionWS;
                o.uv = v.uv;

                float3 safeNormalOS = SafeNormalize(v.normalOS);
                o.normalWS = TransformObjectToWorldNormal(safeNormalOS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv - 0.5;
                float2 p2 = p + float2(0.14, -0.10);
                float r = length(p * 2.0);
                float r2 = length(p2 * 2.0);
                float t = _Time.y * (float)_RippleSpeed;
                float scale = (float)_RippleScale;

                float phaseA = frac((r * scale * 2.2 - t * 3.0) * 0.15915494) * 6.2831853;
                float phaseB = frac((r2 * scale * 1.7 - t * 2.3 + 1.3) * 0.15915494) * 6.2831853;
                float wave = 0.5 + 0.5 * (sin(phaseA) * 0.6 + sin(phaseB) * 0.4);

                // Orientation-independent surface tangent perturbation for glossy ripple sheen.
                float3 baseN = SafeNormalize(i.normalWS);
                float3 upRef = abs(baseN.y) > 0.9 ? float3(1.0, 0.0, 0.0) : float3(0.0, 1.0, 0.0);
                float3 tWS = SafeNormalize(cross(upRef, baseN));
                float3 bWS = cross(baseN, tWS);

                float2 dirA = p / max(length(p), 1e-4);
                float2 dirB = p2 / max(length(p2), 1e-4);
                float centerFadeA = smoothstep(0.0, 0.08, r);
                float centerFadeB = smoothstep(0.0, 0.08, r2);
                float2 grad = dirA * (cos(phaseA) * 0.16 * centerFadeA) + dirB * (cos(phaseB) * 0.11 * centerFadeB);
                float3 nWS = SafeNormalize(baseN + tWS * grad.x + bWS * grad.y);

                Light mainLight = GetMainLight();
                half3 lightColor = min((half3)(mainLight.color * mainLight.distanceAttenuation), half3(1.5h, 1.5h, 1.5h));
                float3 viewDirWS = SafeNormalize(GetWorldSpaceViewDir(i.posWS));
                float3 halfVec = SafeNormalize(mainLight.direction + viewDirWS);

                half ndv = saturate((half)dot(nWS, viewDirWS));
                half fresnel = pow(max(1.0h - ndv, 1e-4h), 3.0h);
                half spec = pow(max((half)dot(nWS, halfVec), 1e-4h), 48.0h) * 0.95h;

                half rH = (half)r;
                half waveH = (half)wave;
                half outerMask = 1.0h - smoothstep(0.84h, 1.02h, rH);
                half depthFactor = saturate((1.0h - rH) * 0.85h + (0.5h - waveH) * 0.25h);

                half3 waterCol = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthFactor);
                half foamRim = smoothstep(0.68h, 0.84h, rH) * (0.60h + 0.40h * waveH) * outerMask;
                half crest = smoothstep(0.76h, 0.98h, waveH) * 0.35h;

                half3 col = waterCol + half3(0.82h, 0.94h, 1.0h) * (fresnel * 0.28h + crest) + lightColor * spec;
                col = lerp(col, half3(0.94h, 0.98h, 1.0h), saturate(foamRim * 0.78h));
                col = BlendDistanceFog(col, i.positionCS);

                half baseAlpha = lerp(_ShallowColor.a, _DeepColor.a, depthFactor) * _Alpha;
                half alpha = saturate((baseAlpha + fresnel * 0.16h + foamRim * 0.28h + spec * 0.35h) * outerMask);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
