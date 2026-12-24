// Low-poly 3D-in-2D shader for the supplied FBX models.
// Drawn by URP's 2D Renderer through its "Universal2D" LightMode pass, sorted like a sprite
// through the MeshRenderer's sorting order, with real depth writes so the facets of each mesh
// resolve against each other. Facet shading is a fixed "sun" baked into the shader (the 2D
// renderer has no 3D lights), which keeps the low-poly look readable without a directional light.
Shader "HamsterEscape/Model2D"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _ShadeColor("Shade Tint", Color) = (0.56, 0.52, 0.68, 1)
        _LightDir("Light Direction (to light)", Vector) = (-0.28, 0.56, -0.78, 0)
        _ShadeBias("Shade Bias", Range(-1, 1)) = 0.0
        _ShadeContrast("Shade Contrast", Range(0.1, 4)) = 1.2
        _Tint("Flash Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "Model2D"
            Tags { "LightMode" = "Universal2D" }

            Cull Off
            ZWrite On
            ZTest LEqual
            Blend One Zero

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
                half4 _ShadeColor;
                float4 _LightDir;
                half _ShadeBias;
                half _ShadeContrast;
                half4 _Tint;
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

            half4 Frag(Varyings input, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 base = tex.rgb * _BaseColor.rgb;

                float3 n = normalize(input.normalWS);
                // Cull Off: flip the normal on back faces so mirrored meshes (negative X scale) light consistently.
                n = IS_FRONT_VFACE(facing, n, -n);

                float3 l = normalize(_LightDir.xyz);
                half halfLambert = (half)dot(n, l) * 0.5h + 0.5h;
                half lit = saturate((halfLambert + _ShadeBias) * _ShadeContrast);
                half3 color = base * lerp(_ShadeColor.rgb, half3(1.0h, 1.0h, 1.0h), lit);
                color *= _Tint.rgb;
                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
