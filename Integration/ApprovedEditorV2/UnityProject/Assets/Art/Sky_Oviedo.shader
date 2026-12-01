Shader "BistroBuilder/Cielo de Oviedo"
{
    Properties
    {
        _Exposure ("Exposure", Range(0, 2)) = 1
        _Zenith ("Zenith", Color) = (0.56, 0.61, 0.66, 1)
        _Horizon ("Horizon", Color) = (0.83, 0.84, 0.83, 1)
        _Cloud ("Cloud", Color) = (0.91, 0.90, 0.87, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            half _Exposure;
            half4 _Zenith;
            half4 _Horizon;
            half4 _Cloud;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(float4 vertex : POSITION)
            {
                Varyings result;
                result.position = UnityObjectToClipPos(vertex);
                result.direction = vertex.xyz;
                return result;
            }

            float Hash(float2 cell)
            {
                return frac(sin(dot(cell,float2(127.1,311.7)))*43758.5453);
            }

            float Noise(float2 position)
            {
                float2 cell = floor(position);
                float2 blend = frac(position);
                blend = blend*blend*(3-2*blend);
                float south = lerp(Hash(cell),Hash(cell+float2(1,0)),blend.x);
                float north = lerp(Hash(cell+float2(0,1)),Hash(cell+float2(1,1)),blend.x);
                return lerp(south,north,blend.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float altitude = saturate(direction.y);
                float2 plane = direction.xz * 2.6 / (max(direction.y,0)+0.22);
                float density = Noise(plane)*0.67 + Noise(plane*2.17+float2(9,2))*0.33;
                half3 baseColor = lerp(_Horizon.rgb,_Zenith.rgb,smoothstep(0,0.93,altitude));
                half cover = smoothstep(0.33,0.71,density)*smoothstep(-0.08,0.15,direction.y);
                half3 sky = lerp(baseColor,_Cloud.rgb,cover*.79);
                return half4(sky*_Exposure,1);
            }
            ENDCG
        }
    }
}
