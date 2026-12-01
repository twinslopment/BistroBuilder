Shader "BistroBuilder/Construction/PrecisionGuide"
{
    Properties { _Focus("Construction cursor",Vector)=(0,0,0,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+10" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Focus;
            CBUFFER_END
            struct A { float3 position:POSITION; };
            struct V { float4 position:SV_POSITION; float3 world:TEXCOORD0; };
            V Vert(A input){V output;output.world=TransformObjectToWorld(input.position);output.position=TransformWorldToHClip(output.world);return output;}
            float2 CellDistance(float2 position){return abs(frac(position+.5)-.5);}
            half4 Frag(V input):SV_Target
            {
                float2 position=input.world.xz;
                float2 pixel=max(fwidth(position),.0001);
                float2 distance=CellDistance(position)/pixel;
                float gridLine=1-smoothstep(.35,1.35,min(distance.x,distance.y));
                float2 inset=CellDistance(position+pixel*.9)/pixel;
                float shadow=1-smoothstep(.5,2.2,min(inset.x,inset.y));
                float2 quarter=CellDistance(position*4)/(pixel*4);
                float dotDistance=length(quarter);
                float dotMask=1-smoothstep(.65,1.65,dotDistance);
                float node=1-smoothstep(1.0,2.4,length(distance));
                float radius=length(position-_Focus.xy);
                float focus=exp(-radius*radius/16)*_Focus.w;
                float detail=saturate((.25/max(pixel.x,pixel.y)-3)/9);
                float ring=(1-smoothstep(.8,1.8,abs(radius-.32)/max(pixel.x,pixel.y)))*_Focus.w;
                float guide=gridLine*(.085+focus*.20)+dotMask*detail*(.04+focus*.32)+node*(.12+focus*.24);
                float halo=exp(-min(distance.x,distance.y)*.65)*focus*.035;
                float alpha=saturate(guide+halo+ring*.5+shadow*.05);
                float3 bronze=float3(.68,.49,.27),ivory=float3(1,.86,.61);
                float3 color=lerp(bronze,ivory,saturate(guide*2+ring));
                color=lerp(color,float3(.19,.14,.09),shadow*.35*(1-saturate(guide*3)));
                return half4(color,alpha);
            }
            ENDHLSL
        }
    }
}
