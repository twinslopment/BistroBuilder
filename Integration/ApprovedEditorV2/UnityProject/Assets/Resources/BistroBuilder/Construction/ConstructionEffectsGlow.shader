Shader "BistroBuilder/Construction/Filaments"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+20" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One One ZWrite Off Cull Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A{float4 p:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;float4 data:TEXCOORD1;};
            struct V{float4 p:SV_POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;float4 data:TEXCOORD1;};
            V Vert(A i){V o;o.p=TransformObjectToHClip(i.p.xyz);o.uv=i.uv;o.color=i.color;o.data=i.data;return o;}
            half4 Frag(V i):SV_Target
            {
                float2 q=i.uv*2-1;float mask=0,core=0;
                if(i.data.x<.5)
                {
                    core=exp(-q.y*q.y*220);float halo=exp(-q.y*q.y*8)*.65;
                    float ends=saturate((1-abs(q.x))*i.data.y);mask=(core+halo)*ends;
                    if(i.data.z>.5)mask*=smoothstep(.14,.30,frac(i.uv.x*i.data.z));
                }
                else if(i.data.x<1.5)
                {
                    float r2=dot(q,q);core=exp(-r2*48);mask=core+exp(-r2*7)*.52+exp(-pow((sqrt(r2)-.25)*48,2))*.20;
                }
                else if(i.data.x<2.5)
                {
                    float r=length(q);core=exp(-pow((r-.66)*60,2));mask=core*.65+exp(-pow((r-.66)*12,2))*.15;
                }
                else if(i.data.x<3.5)
                {
                    float r2=dot(q,q);core=exp(-r2*300);
                    mask=core+exp(-r2*11)*.28+(exp(-abs(q.x)*80)*exp(-abs(q.y)*3)+exp(-abs(q.y)*80)*exp(-abs(q.x)*3))*.6;
                }
                else
                {
                    mask=smoothstep(0,.3,1-abs(q.x))*smoothstep(0,.3,1-abs(q.y))*.10;
                }
                float3 warm=i.color.rgb*mask;float3 white=core*float3(3.0,2.5,1.6)*i.color.a;
                return half4((warm+white)*i.color.a,0);
            }
            ENDHLSL
        }
    }
}
