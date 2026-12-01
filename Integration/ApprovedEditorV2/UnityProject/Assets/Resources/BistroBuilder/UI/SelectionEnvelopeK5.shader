Shader "BistroBuilder/UI/SelectionEnvelopeK5"
{
    Properties
    {
        _Tint ("Satin tint", Color) = (0.95, 0.73, 0.22, 0.55)
        _Cull ("Cull", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+30" "RenderType"="Transparent" }
        Pass
        {
            Name "Envelope"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull [_Cull]
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; float3 smoothNormal:TEXCOORD3; };
            struct Varyings { float4 positionCS:SV_POSITION; float3 normalWS:TEXCOORD0; float3 positionWS:TEXCOORD1; };
            float4 _Tint;
            float _ShellPixels, _Lift, _Opacity, _Surface, _HasSmoothNormals;
            float4 _MicroShift;
            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 n = _HasSmoothNormals > .5 ? input.smoothNormal : input.normalOS;
                o.normalWS = TransformObjectToWorldNormal(n);
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz) + float3(0,_Lift,0);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                float3 normalVS = mul((float3x3)UNITY_MATRIX_V, o.normalWS);
                float2 direction = mul((float2x2)UNITY_MATRIX_P, normalVS.xy);
                direction /= max(length(direction), .001);
                o.positionCS.xy += (direction * _ShellPixels + _MicroShift.xy) * 2.0 / _ScreenParams.xy * o.positionCS.w;
                return o;
            }
            half4 Frag(Varyings input):SV_Target
            {
                float facing = saturate(dot(normalize(input.normalWS), GetWorldSpaceNormalizeViewDir(input.positionWS)));
                float rim = pow(1.0-facing, 3.0);
                // A nearly clear front membrane and a restrained satin silhouette.
                float alpha = _Surface > .5 ? lerp(.012,.095,rim) : _Tint.a;
                return half4(_Tint.rgb, alpha * _Opacity);
            }
            ENDHLSL
        }
    }
}
