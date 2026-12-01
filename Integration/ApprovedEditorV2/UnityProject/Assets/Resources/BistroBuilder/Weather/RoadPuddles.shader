Shader "Bistro Builder/Weather/Road Puddles"
{
    Properties
    {
        [NoScaleOffset] _ReflectionMap ("Planar reflection", 2D) = "gray" {}
        _Amount ("Wetness", Range(0, 1)) = 0
        _Rain ("Rain", Range(0, 1)) = 0
        _EffectTime ("Surface time", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-60" }
        Pass
        {
            Name "Puddle"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_ReflectionMap);
            SAMPLER(sampler_ReflectionMap);
            CBUFFER_START(UnityPerMaterial)
                float4x4 _ReflectionVP;
                float _Amount;
                float _Rain;
                float _EffectTime;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 uv : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                return output;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(125.6, 271.9))) * 14682.77);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x),
                            lerp(Hash(cell + float2(0, 1)), Hash(cell + 1.0), f.x), f.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 shape = input.uv.xy * 2.0 - 1.0;
                float2 ground = input.positionWS.xz;
                float seed = input.uv.z * 41.0;
                float breakup = (Noise(ground * 4.6 + seed) - .5) * .13;
                float outline = length(shape) + (Noise(shape * 2.3 + seed) - .5) * .32 + breakup;
                float extent = lerp(.43, .98, sqrt(_Amount));
                float edge = 1.0 - smoothstep(extent - .12, extent, outline);
                clip(edge - .002);

                float4 projected = mul(_ReflectionVP, float4(input.positionWS, 1));
                float2 uv = projected.xy / max(.001, projected.w) * .5 + .5;
                #if UNITY_UV_STARTS_AT_TOP
                    uv.y = 1.0 - uv.y;
                #endif
                float2 wave = float2(sin(ground.x * 28.0 + ground.y * 12.0 - _EffectTime * 12.0),
                                     cos(ground.y * 23.0 - ground.x * 6.0 + _EffectTime * 13.0));
                uv += wave * (.00055 + _Rain * .0011);
                float valid = step(0.0, projected.w) * step(0.0, min(uv.x, uv.y)) * step(max(uv.x, uv.y), 1.0);
                float loss = saturate(outline / max(extent, .02));
                float3 reflection = SAMPLE_TEXTURE2D_LOD(_ReflectionMap, sampler_ReflectionMap, saturate(uv),
                    .3 + loss * 1.6 + _Rain * .35).rgb;
                reflection = lerp(float3(.10, .13, .16), reflection, valid);

                float3 eye = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float fresnel = .21 + .77 * pow(1.0 - saturate(eye.y), 3.4);
                float opacity = edge * _Amount * lerp(.30, .85, fresnel);
                float3 color = lerp(float3(.050, .066, .081), reflection * .84, .34 + .60 * fresnel);
                return half4(color, opacity);
            }
            ENDHLSL
        }
    }
}
