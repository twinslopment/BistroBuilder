Shader "BistroBuilder/UI/WorkshopA"
{
    Properties
    {
        [PerRendererData] _MainTex ("Approved artwork",2D)="white"{}
        _BackgroundMask ("Background coverage",2D)="black"{}
        _BackgroundRamps ("Ivory / gold",2D)="white"{}
        _StencilComp ("Stencil Comparison",Float)=8
        _Stencil ("Stencil ID",Float)=0
        _StencilOp ("Stencil Operation",Float)=0
        _StencilWriteMask ("Stencil Write Mask",Float)=255
        _StencilReadMask ("Stencil Read Mask",Float)=255
        _ColorMask ("Color Mask",Float)=15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip",Float)=0
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False"}
        Stencil {Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata {float4 vertex:POSITION;float4 color:COLOR;float4 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct v2f {float4 vertex:SV_POSITION;float4 color:COLOR;float4 uv:TEXCOORD0;float4 local:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
            sampler2D _MainTex,_BackgroundMask,_BackgroundRamps;
            float4 _ToolbarUv,_ClipRect;
            v2f vert(appdata v)
            {
                v2f o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.local=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                float4 art=tex2D(_MainTex,i.uv.xy);
                float2 localUv=(i.uv.xy-_ToolbarUv.xy)/_ToolbarUv.zw;
                float coverage=tex2D(_BackgroundMask,localUv).r;
                float3 target=tex2D(_BackgroundRamps,float2(.25+.5*i.uv.z,localUv.y)).rgb;
                float3 baked=tex2D(_BackgroundRamps,float2(.25+.5*i.uv.w,localUv.y)).rgb;
                float shade=min(dot(art.rgb,float3(.2126,.7152,.0722))/max(dot(baked,float3(.2126,.7152,.0722)),.02),1.015);
                art.rgb=lerp(art.rgb,saturate(target*shade),coverage*abs(i.uv.z-i.uv.w));
                art*=i.color;
                #ifdef UNITY_UI_CLIP_RECT
                art.a*=UnityGet2DClipping(i.local.xy,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(art.a-.001);
                #endif
                return art;
            }
            ENDCG
        }
    }
}
