// Kittu the Hamster v3 — D04 Into the Void (Fade To Depth Fog, URP 3D + SRP Batcher + Android TBDR)
Shader "Kittu/FadeToDepthFog"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _ClipFade("Clip Fade", Range(0.0, 1.0)) = 0.85
        _FogColor("Void Fog Color", Color) = (0.76, 0.75, 0.72, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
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
                float3 normalWS : TEXCOORD1;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _ClipFade;
                half4 _FogColor;
            CBUFFER_END

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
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
                half3 lighting = half3(0.42h, 0.41h, 0.40h) + lightColor * (0.58h * ndl);

                half3 targetFog = (DistanceFogAvailable() && IsFogEnabled())
                    ? lerp(_FogColor.rgb, half3(unity_FogColor.rgb), 0.5h)
                    : _FogColor.rgb;
                half3 col = lerp(c.rgb * lighting, targetFog, _ClipFade);
                col = BlendDistanceFog(col, i.positionCS);
                return half4(col, saturate(1.0h - _ClipFade * 0.85h));
            }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Unlit"
}
