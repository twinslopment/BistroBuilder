Shader "Bistro Builder/Weather/Road Rain"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" }
        Pass
        {
            Name "Droplets and impacts"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 centered = input.uv.xy * 2.0 - 1.0;
                float radius = length(centered);
                float shape;
                if (input.uv.z < .5)
                    shape = (1.0 - smoothstep(.07, .9, abs(centered.x))) *
                        smoothstep(-1.0, -.8, centered.y) * (1.0 - smoothstep(-.22, 1.0, centered.y));
                else if (input.uv.z < 1.5)
                    shape = .80 * (1.0 - smoothstep(.012, .15, abs(radius - .81))) +
                        .26 * (1.0 - smoothstep(.023, .12, abs(radius - .52)));
                else
                    shape = 1.0 - smoothstep(.08, .98, radius);
                return half4(input.color.rgb, input.color.a * shape);
            }
            ENDHLSL
        }
    }
}
