// Transparent glossy crimson blood-red splat/decal shader for Squeak Out (itch.io edition).
// Compatible with URP 2D Renderer ("Universal2D" LightMode pass) and fast on Android.
Shader "HamsterEscape/BloodDecal2D"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Blood Color", Color) = (0.72, 0.035, 0.075, 0.96)
        _GlossColor("Gloss Highlight", Color) = (1.0, 0.28, 0.30, 1.0)
        _EdgeDarken("Edge Darken", Range(0, 1)) = 0.35
        _Alpha("Opacity", Range(0, 1)) = 0.96
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+20"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "BloodDecal2D"
            Tags { "LightMode" = "Universal2D" }

            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _GlossColor;
                half _EdgeDarken;
                half _Alpha;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positionInputs.positionCS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                float3 n = normalize(input.normalWS);
                half wetSpec = pow(saturate(dot(n, normalize(float3(-0.35, 0.85, -0.4)))), 14.0h);
                half edge = lerp(1.0h, 1.0h - _EdgeDarken, saturate(length(input.uv - 0.5) * 1.8));
                half3 col = tex.rgb * _BaseColor.rgb * edge + _GlossColor.rgb * wetSpec * 0.45h;
                return half4(col, tex.a * _BaseColor.a * _Alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
