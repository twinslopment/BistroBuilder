Shader "BistroBuilder/UI/MaterialSwatch"
{
    Properties
    {
        [PerRendererData] _MainTex("Published material texture", 2D) = "white" {}
        _StencilComp("Stencil Comparison", Float) = 8
        _Stencil("Stencil ID", Float) = 0
        _StencilOp("Stencil Operation", Float) = 0
        _StencilWriteMask("Stencil Write Mask", Float) = 255
        _StencilReadMask("Stencil Read Mask", Float) = 255
        _ColorMask("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct Attributes
            {
                float4 position : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1;
            };

            sampler2D _MainTex;
            float4 _ClipRect;

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.position);
                output.local = input.position.xy;
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float2 corner = abs(uv - .5) - .376;
                float edge = length(max(corner, 0)) + min(max(corner.x, corner.y), 0) - .106;
                float feather = max(fwidth(edge), .001);
                float coverage = 1.0 - smoothstep(-feather * .5, feather * .5, edge);

                float3 pigment = tex2D(_MainTex, uv).rgb * input.color.rgb;
                float2 light = (uv - float2(.28, .81)) * float2(1.5, 2.8);
                float diffuse = exp(-dot(light, light));
                float reflectionAxis = (uv.y - .73) + (uv.x - .3) * .23;
                float reflection = exp(-reflectionAxis * reflectionAxis * 50) * (1.0 - uv.x * .68);
                float bevel = smoothstep(-.064, -.008, edge);
                float grain = frac(sin(dot(floor(uv * 48), float2(12.9898, 78.233))) * 43758.5453) - .5;

                float3 surface = pigment * (.80 + .36 * diffuse + .07 * uv.y + .038 * grain);
                surface = lerp(surface, float3(.98, .93, .85), .105 * reflection);
                surface = lerp(surface, uv.y > .5 ? float3(.98, .92, .82) : pigment * .46, bevel * .42);
                float alpha = coverage * input.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                alpha *= UnityGet2DClipping(input.local, _ClipRect);
                #endif
                return float4(surface, alpha);
            }
            ENDCG
        }
    }
}
