Shader "UI/BistroBuilder/EditorialBlur"
{
 Properties
 {
  [PerRendererData] _MainTex("Texture",2D)="white"{}
  _Color("Tint",Color)=(1,1,1,1)
  _Inspector("Inspector foreground",Float)=0
  _StencilComp("Stencil Comparison",Float)=8
  _Stencil("Stencil ID",Float)=0
  _StencilOp("Stencil Operation",Float)=0
  _StencilWriteMask("Stencil Write Mask",Float)=255
  _StencilReadMask("Stencil Read Mask",Float)=255
  _ColorMask("Color Mask",Float)=15
 }
 SubShader
 {
  Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True"}
  Stencil {Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
  Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha ColorMask [_ColorMask]
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
   #include "UnityCG.cginc"
   #include "UnityUI.cginc"
   struct appdata {float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
   struct v2f {float4 vertex:SV_POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;float4 world:TEXCOORD1;};
   sampler2D _MainTex;float4 _MainTex_TexelSize;fixed4 _Color;float4 _ClipRect;float _Inspector;
   v2f vert(appdata v){v2f o;o.world=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color*_Color;return o;}
   fixed4 frag(v2f i):SV_Target
   {
    float2 d=_MainTex_TexelSize.xy*lerp(22,8,_Inspector);fixed3 c=0;
    for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){float weight=(x==0?2:1)*(y==0?2:1);c+=tex2D(_MainTex,i.uv+float2(x,y)*d).rgb*(weight/16.0);}
    float backdropLight=lerp(lerp(.52,.9,smoothstep(0,1,i.uv.x)),.96,_Inspector);
    c=lerp(c,fixed3(.40,.34,.26),lerp(.28,.10,_Inspector))*backdropLight;
    fixed4 result=fixed4(c,1)*i.color;
    #ifdef UNITY_UI_CLIP_RECT
    result.a*=UnityGet2DClipping(i.world.xy,_ClipRect);
    #endif
    return result;
   }
   ENDCG
  }
 }
}
