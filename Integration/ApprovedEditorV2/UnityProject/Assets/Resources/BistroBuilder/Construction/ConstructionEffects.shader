Shader "BistroBuilder/Construction/Presentation"
{
    Properties
    {
        _Tint("Tint",Color)=(.85,.81,.73,1)
        _Dimensions("Dimensions",Vector)=(1,1,1,0)
        _Parameters("Reveal Sweep Shell Kind",Vector)=(1,-5,1,0)
        _Metallic("Metal",Float)=0
        _Smoothness("Smoothness",Float)=.24
        _PlasterDetail("Plaster detail",2D)="gray" {}
        _BaseMap("Canonical base map",2D)="white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+5" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Tint, _Dimensions, _Parameters,_BaseMap_ST;
            float _Metallic, _Smoothness;
        CBUFFER_END
        TEXTURE2D(_PlasterDetail);SAMPLER(sampler_PlasterDetail);
        TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
        float hash31(float3 p){p=frac(p*.1031);p+=dot(p,p.yzx+33.33);return frac((p.x+p.y)*p.z);}
        float noise3(float3 p)
        {
            float3 b=floor(p),f=frac(p);f=f*f*(3-2*f);
            return lerp(lerp(lerp(hash31(b),hash31(b+float3(1,0,0)),f.x),lerp(hash31(b+float3(0,1,0)),hash31(b+float3(1,1,0)),f.x),f.y),lerp(lerp(hash31(b+float3(0,0,1)),hash31(b+float3(1,0,1)),f.x),lerp(hash31(b+float3(0,1,1)),hash31(b+1),f.x),f.y),f.z);
        }
        float fillField(float3 local,float3 world,float4 dimensions,float4 parameters)
        {
            float irregular=(noise3(world*13)-.5)*.13+(noise3(world*41)-.5)*.025;
            float gap=(1-parameters.x)*dimensions.x*.5;
            return abs(local.x)*dimensions.x-gap+irregular*sin(saturate(parameters.x)*3.14159);
        }
        void clipFill(float3 local,float3 world,float4 dimensions,float4 parameters){if(parameters.w>.5&&parameters.x<.999)clip(fillField(local,world,dimensions,parameters));}
        struct Attributes{float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 color:COLOR;float3 dimensions:TEXCOORD0;float4 parameters:TEXCOORD1;float3 local:TEXCOORD2;float2 surfaceUV:TEXCOORD3;};
        struct Varyings{float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;float3 normalWS:TEXCOORD1;float3 local:TEXCOORD2;float4 dimensions:TEXCOORD3;float4 parameters:TEXCOORD4;float4 tint:COLOR;float2 surfaceUV:TEXCOORD5;};
        Varyings Vert(Attributes i)
        {
            Varyings o;o.positionWS=TransformObjectToWorld(i.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.positionWS);
            o.normalWS=TransformObjectToWorldNormal(i.normalOS);o.local=i.positionOS.xyz;o.dimensions=_Dimensions;o.parameters=_Parameters;o.tint=_Tint;o.surfaceUV=i.dimensions.xy;
            #if _EFFECTS_BATCH
            o.local=i.local;o.dimensions=float4(i.dimensions,0);o.parameters=i.parameters;o.tint=i.color;o.surfaceUV=i.surfaceUV;
            #endif
            return o;
        }
        ENDHLSL
        Pass
        {
            Name "LitPlaster" Tags { "LightMode"="UniversalForwardOnly" }
            Cull Back ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma multi_compile_local _ _EFFECTS_BATCH
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            half4 Frag(Varyings i):SV_Target
            {
                clipFill(i.local,i.positionWS,i.dimensions,i.parameters);
                float3 n=normalize(i.normalWS),an=abs(n);
                float2 uv=an.y>.65?i.positionWS.xz:an.x>.65?i.positionWS.zy:i.positionWS.xy;
                float3 detail=SAMPLE_TEXTURE2D(_PlasterDetail,sampler_PlasterDetail,uv*5).rgb;
                float grain=detail.r-.5;
                float3 tangent=normalize(abs(n.y)<.95?cross(float3(0,1,0),n):cross(float3(1,0,0),n));
                n=normalize(n+(tangent*(detail.g-.5)+cross(n,tangent)*(detail.b-.5))*.06*(1-_Metallic));
                InputData input=(InputData)0;input.positionWS=i.positionWS;input.normalWS=n;input.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.positionWS);
                input.shadowCoord=TransformWorldToShadowCoord(i.positionWS);input.bakedGI=SampleSH(n);input.shadowMask=half4(1,1,1,1);input.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);
                SurfaceData s=(SurfaceData)0;s.albedo=i.tint.rgb*SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.surfaceUV*_BaseMap_ST.xy+_BaseMap_ST.zw).rgb*(1+grain*.025);s.metallic=_Metallic;s.smoothness=_Smoothness;s.occlusion=1;s.alpha=1;s.normalTS=half3(0,0,1);s.specular=half3(.04,.04,.04);
                float sweep=exp(-pow(((i.local.x+.5)-i.parameters.y)*i.dimensions.x/.09,2));
                s.emission=float3(1.0,.71,.33)*sweep*.42;
                if(i.parameters.w>.5){float edge=exp(-abs(fillField(i.local,i.positionWS,i.dimensions,i.parameters))/.055)*(1-smoothstep(.91,1,i.parameters.x));s.emission+=float3(.36,.25,.12)*edge;}
                half4 color=UniversalFragmentPBR(input,s);color.rgb=MixFog(color.rgb,ComputeFogFactor(i.positionCS.z));return color;
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma multi_compile_local _ _EFFECTS_BATCH
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection, _LightPosition;
            Varyings ShadowVert(Attributes i)
            {
                Varyings o=Vert(i);
                float3 lightDirection=_LightDirection;
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                lightDirection=normalize(_LightPosition-o.positionWS);
                #endif
                o.positionCS=TransformWorldToHClip(ApplyShadowBias(o.positionWS,normalize(o.normalWS),lightDirection));
                #if UNITY_REVERSED_Z
                o.positionCS.z=min(o.positionCS.z,UNITY_NEAR_CLIP_VALUE*o.positionCS.w);
                #else
                o.positionCS.z=max(o.positionCS.z,UNITY_NEAR_CLIP_VALUE*o.positionCS.w);
                #endif
                return o;
            }
            half4 ShadowFrag(Varyings i):SV_Target{clipFill(i.local,i.positionWS,i.dimensions,i.parameters);return 0;}
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull Back
            HLSLPROGRAM
            #pragma multi_compile_local _ _EFFECTS_BATCH
            #pragma vertex Vert
            #pragma fragment FragDepth
            half4 FragDepth(Varyings i):SV_Target{clipFill(i.local,i.positionWS,i.dimensions,i.parameters);return 0;}
            ENDHLSL
        }
    }
}
