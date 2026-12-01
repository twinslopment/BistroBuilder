Shader "BistroBuilder/UI/WorkshopControl"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata { float4 vertex:POSITION; float4 color:COLOR; float4 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex:SV_POSITION; float4 color:COLOR; float4 uv:TEXCOORD0; float2 local:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            float4 _ClipRect;
            v2f vert(appdata v)
            {
                v2f o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.local=v.vertex.xy;o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color;o.uv=v.uv;return o;
            }
            float roundedBox(float2 p,float2 halfSize,float radius)
            {
                float2 q=abs(p)-halfSize+radius;return length(max(q,0))+min(max(q.x,q.y),0)-radius;
            }
            float4 frag(v2f i):SV_Target
            {
                float2 size=abs(i.uv.zw),p=(i.uv.xy-.5)*size;
                float radius=min(5.5,min(size.x,size.y)*.5-.5);
                float d=roundedBox(p,size*.5,radius);
                float aa=max(fwidth(d),.45),alpha=saturate(.5-d/aa);
                float chosen=step(i.uv.z,0),t=saturate(i.uv.y);
                float3 paper=lerp(float3(.951,.908,.831),float3(1,.989,.957),t);
                float3 gold=lerp(float3(.902,.657,.201),float3(1,.922,.704),smoothstep(0,1,t));
                float3 body=lerp(paper,gold,chosen);
                float3 edge=lerp(float3(.46,.285,.128),float3(.73,.529,.264),t);
                float3 glint=lerp(float3(.75,.548,.294),float3(1,.957,.805),t);
                float inside=smoothstep(-1.55-aa*.5,-1.55+aa*.5,d);
                float rim=smoothstep(-.82-aa*.35,-.82+aa*.35,d);
                float3 rgb=lerp(body,glint,inside);rgb=lerp(rgb,edge,rim);
                // Stable sub-LSB dither breaks gradient bands without animated noise.
                float noise=frac(52.9829189*frac(dot(i.vertex.xy,float2(.06711056,.00583715))))-.5;
                rgb=saturate(rgb+noise/255.0);
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb=GammaToLinearSpace(rgb);
                #endif
                float4 result=float4(rgb*i.color.rgb,alpha*i.color.a);
                #ifdef UNITY_UI_CLIP_RECT
                result.a*=UnityGet2DClipping(i.local,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(result.a-.001);
                #endif
                return result;
            }
            ENDCG
        }
    }
}
