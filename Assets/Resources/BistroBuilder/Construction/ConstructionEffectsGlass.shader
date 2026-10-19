Shader "BistroBuilder/Construction/GlassAndGuides"
{
    Properties { _Tint("Tint",Color)=(1,1,1,.1) _Parameters("Reveal Sweep Shell Kind",Vector)=(1,-5,1,0) _Dimensions("Dimensions",Vector)=(1,1,1,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint,_Parameters,_Dimensions;
            CBUFFER_END
            struct A{float4 p:POSITION;float3 n:NORMAL;};
            struct V{float4 p:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float3 local:TEXCOORD2;};
            V Vert(A i){V o;o.world=TransformObjectToWorld(i.p.xyz);o.p=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(i.n);o.local=i.p.xyz;return o;}
            half4 Frag(V i):SV_Target
            {
                float3 n=normalize(i.normal),view=GetWorldSpaceNormalizeViewDir(i.world);
                float fresnel=pow(1-saturate(abs(dot(n,view))),3);
                float footprint=max(length(ddx(i.world)),length(ddy(i.world)));
                float grain=lerp(.5,frac(sin(dot(i.world*1300,float3(12.989,78.233,46.112)))*43758.5453),saturate(1-footprint*180));
                if(_Parameters.w>1.5)
                {
                    clip(_Parameters.z-(i.local.y+.5)+(grain-.5)*.025);
                    float3 halfVector=normalize(GetMainLight().direction+view);float spec=pow(saturate(dot(n,halfVector)),96);
                    float haze=.5+.5*sin((i.world.x+i.world.z)*4.1+i.world.y*2.2);
                    float2 screen=GetNormalizedScreenSpaceUV(i.p);
                    float2 radius=float2(.0017,.0022);
                    float3 frosted=(SampleSceneColor(screen)+SampleSceneColor(screen+float2(radius.x,0))+SampleSceneColor(screen-float2(radius.x,0))+SampleSceneColor(screen+float2(0,radius.y))+SampleSceneColor(screen-float2(0,radius.y)))*.2;
                    float3 color=lerp(frosted,_Tint.rgb,.42+fresnel*.16)+spec*.5;
                    return half4(color,_Tint.a*(1.7+fresnel*1.6+grain*.20+haze*.12));
                }
                return half4(_Tint.rgb,_Tint.a*(.65+fresnel*.35));
            }
            ENDHLSL
        }
    }
}
