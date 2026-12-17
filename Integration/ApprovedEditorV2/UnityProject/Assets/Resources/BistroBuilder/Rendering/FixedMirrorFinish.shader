Shader "BistroBuilder/Catalog/Fixed Mirror"
{
    Properties
    {
        [MainTexture] _BaseMap("Original frame and glass mask", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "Mirror"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 source = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                half glassMask = smoothstep(.075h, .19h, Luminance(source));
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                // The imported frame is thin on its local Z axis. Use the plane
                // of the mirror rather than the triangulated scan normals.
                half3 normal = TransformObjectToWorldDir(half3(0,0,1));
                normal *= dot(normal, view) < 0 ? -1 : 1;
                half3 reflected = GlossyEnvironmentReflection(reflect(-view, normal),
                    input.positionWS, .13h, 1.0h, GetNormalizedScreenSpaceUV(input.positionCS));
                half3 glass = half3(.12h,.15h,.17h) + reflected * .72h;
                half3 frame = half3(.016h,.016h,.016h) + source * .31h;
                return half4(lerp(frame, glass, glassMask) * _BaseColor.rgb, 1);
            }
            ENDHLSL
        }
    }
}
