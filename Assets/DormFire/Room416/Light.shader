Shader "DormFire/Room416" {
 Properties {
  _MainTex ("Occlusion, sun, sky", 2D) = "white" {}
  [Toggle(REFLECTED)] _Reflection ("Mirror image", Float) = 0
  [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Source blend", Float) = 1
  [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Destination blend", Float) = 0
  [Toggle] _Write ("Depth write", Float) = 1
 }
 SubShader { Tags {"RenderType"="Opaque" "Queue"="Geometry"}
 Pass {
  Cull Back
  Blend [_Src] [_Dst]
  ZWrite [_Write]
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile_instancing
  #pragma shader_feature_local _ REFLECTED
  #pragma multi_compile_fragment _ DF_ROOM_FAST
  #pragma multi_compile_fragment _ DF_CONTACT_TWO DF_CONTACT_OFF
  #include "UnityCG.cginc"
  sampler2D _MainTex;
  float _Accent;
  float4 _Room416Off, _Room416Origin;
  // Identical corridor leaves share one material and are GPU-instanced.
  UNITY_INSTANCING_BUFFER_START(RoomViews)
   UNITY_DEFINE_INSTANCED_PROP(float4, _Preview416)
   UNITY_DEFINE_INSTANCED_PROP(float4, _PreviewOff416)
  UNITY_INSTANCING_BUFFER_END(RoomViews)
  float4 _Pull;
  float _Room416ContactCount;
  float4 _Room416Bases[6], _Room416Axes[6];
  struct App { float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
  struct Out { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 n:TEXCOORD1; float4 col:COLOR; float2 uv:TEXCOORD2; float4 frame:TEXCOORD3; float2 lights:TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };
  Out vert(App i){
   Out o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
   o.pos=UnityObjectToClipPos(i.vertex);
   o.frame=UNITY_ACCESS_INSTANCED_PROP(RoomViews,_Preview416);
   o.lights=UNITY_ACCESS_INSTANCED_PROP(RoomViews,_PreviewOff416).xy;
   o.world=mul(unity_ObjectToWorld,i.vertex).xyz;
   o.col=i.color; o.uv=i.uv; o.n=UnityObjectToWorldNormal(i.normal);
   return o;
  }
  float lineTile(float2 p,float2 halfGap){
   float2 t=abs(frac(p+.5)-.5);
   float2 width=max(fwidth(p),.00001);
   float2 k=saturate((halfGap-t)/width+.5)*saturate(.1/width);
   return max(k.x,k.y);
  }
  half4 frag(Out i
   #ifdef REFLECTED
    ,out float depth:SV_Depth
   #endif
  ):SV_Target{
   UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
   // One real suite and a bounded set of mesh-only previews. Legacy
   // single-room scenes leave w at zero; the two banks face opposite ways.
   bool preview=abs(i.frame.w)>.5;
   float4 origin=preview?i.frame:_Room416Origin;
   float2 offState=preview?i.lights:_Room416Off.xy;
   float direction=origin.w<-.5?-1:1;
   float3 axis=float3(direction,1,direction);
   float3 p=(i.world-origin.xyz)*axis, n=normalize(i.n)*axis;
   float3 eye=(_WorldSpaceCameraPos-origin.xyz)*axis;
   #ifdef REFLECTED
    clip(min(eye.z-.012,.012-p.z));
    float2 at=lerp(eye.xy,p.xy,(eye.z-.012)/max(.00001,eye.z-p.z));
    clip(float2(.371,.874)-abs(at-float2(.838,1.275)));
    // Keep the virtual room just behind the silver. The real corridor
    // must neither occlude the image nor see it from the back.
    float3 behind=lerp(float3(at,.012),p,.009);
    float4 proj=UnityWorldToClipPos(behind*axis+origin.xyz);
    depth=proj.z/proj.w;
    #if defined(SHADER_API_GLCORE) || defined(SHADER_API_GLES3)
     depth=depth*.5+.5;
    #endif
    p.z=.024-p.z; n.z=-n.z; eye.z=.024-eye.z;
   #endif
   float3 view=normalize(eye-p);
   float3 baked=tex2D(_MainTex,i.uv).rgb;
   float3 col=i.col.rgb;
   int style=(int)round(i.col.a*255);
   if(style==9){
    float stripe=smoothstep(.64,.73,i.uv.y-.33*i.uv.x);
    return half4(lerp(half3(.45,.62,.68),half3(.77,.87,.88),.76*i.uv.y+.24*stripe),1);
   }
   if(style==4){
    float k=pow(1-saturate(dot(view,n)),3);
    return half4(.42,.74,.84,.091+.28*k);
   }
   if(style==5) {
    float off=p.y>3.0?(p.z<3.4?offState.x:offState.y):0;
    return half4(lerp(col*1.15,float3(.39,.43,.45),off),1);
   }
   if(style==8){
    // Narrow travelling highlights on the jets, soft ripples on cup surfaces.
    float wave=sin(133*p.y+88*p.x+41*p.z+_Time.y*17);
    float glint=smoothstep(.63,.995,wave+.17*n.x);
    float edge=1-saturate(dot(view,n));
    float3 liquid=lerp(float3(.18,.55,.73),float3(.87,.98,1),.09+.47*glint+.34*edge);
    #ifdef REFLECTED
     return half4(liquid,1);
    #else
     return half4(liquid,.47+.30*edge+.19*glint);
    #endif
   }
   
   #ifndef DF_ROOM_FAST
   if(style==1){
    float u=(abs(n.x)>.7?p.z:p.x)+.84*p.z*abs(n.y);
    if(abs(n.y)>.7)u=p.z;
    float v=abs(n.y)>.7?p.x:p.y;
    float a=u*141+sin(v*3.1+u*14)*.72;
    col*=1+.022*sin(a*1.11)+.015*sin(a*2.62)+.035*sin(a*.147+v*.7);
   }
   #endif
   if(style==2 || style==3){
    float2 q=p.xz/(style==2?.535:.43)+float2(.5,0);
    float m=lineTile(q,.0045);
    col*=1-m*.36+.029*sin(dot(floor(q),float2(753.95,47.3)));
   }
   if(style==6){
    float2 q=float2(abs(n.z)>.5?p.x:p.z,p.y)/float2(.21,.074);
    q.x+=.5*frac(floor(q.y)*.5)*2;
    col*=1-.44*lineTile(q,float2(.0095,.023));
   }
   float a=saturate(1-baked.r);
   float ao=.25+.75*a*a;
   if(style==7)ao=.76+.24*ao;
   float s=dot(normalize(float3(-.285,.5,1)),n);
   float sky=smoothstep(3.8,7.22,p.z);
   float3 light=lerp(float3(.895,.887,.877),float3(1.03,1.09,1.16),sky);
   light*=.91+.19*n.y+.09*n.z+.18*baked.b;
   light+=float3(.21,.22,.23)*baked.b;
   float3 rgb=col*light*ao;
   rgb+=col*float3(.94,.77,.51)*baked.g*saturate(s)*(.7+.3*a);
   #ifndef DF_ROOM_FAST
   if(style==2 || style==3){
    float3 refl=reflect(-view,n);
    float2 q=(p+refl*max(0,(6.0-p.z)/max(.001,refl.z))).xy;
    float k=smoothstep(-.35,.65,refl.z)*(1-smoothstep(1.02,1.85,abs(q.x)))*(1-smoothstep(1.98,2.96,q.y));
    rgb+=float3(.74,.91,1)*k*.26*ao;
   }else if(style==0){
    float3 bounce=reflect(-view,n);
    float glint=smoothstep(.75,.99,bounce.z)*.074+smoothstep(.7,1,bounce.y)*.044;
    rgb+=(glint+.021*pow(1-saturate(dot(view,n)),4))*a;
   }
   #endif
   // Daylight and direct sun survive independently switched ceiling fixtures.
   float2 zdist=p.z-float2(1.78,4.962);
   float2 falloff=rcp(1+.41*zdist*zdist+.13*p.x*p.x);
   float shade=dot(falloff,offState)*.46*(1-.68*sky)*(1-.65*baked.g);
   rgb*=1-shade*float3(1,.93,.81);
   #ifdef REFLECTED
     rgb=lerp(rgb*float3(.78,.90,.98),float3(.58,.77,.86),.13);
   #endif
   // A small, bounded set of contact shadows on upward-facing supports.
   // Fade as each collider leaves a desk, a shelf, the drawer or the floor.
   #if !defined(DF_CONTACT_OFF)
   #if defined(DF_CONTACT_TWO)
    #define CONTACT_LIMIT 2
   #else
    #define CONTACT_LIMIT 6
   #endif
   if(n.y>.91){
    [unroll] for(int j=0;j<CONTACT_LIMIT;j++){
     float4 basePoint=_Room416Bases[j];
     basePoint.xyz=(basePoint.xyz-origin.xyz)*axis;
     float h=basePoint.y-p.y;
     if(j<_Room416ContactCount && h>-.006 && h<.15){
      float4 axes=_Room416Axes[j];
      float2 v=p.xz-basePoint.xz;
      float2 q=abs(float2(dot(v,axes.xy),dot(v,float2(-axes.y,axes.x))))-axes.zw+basePoint.w;
      float d=length(max(q,0))-basePoint.w;
      float softness=.027+.3*max(h,0);
      rgb*=1-.34*(1-smoothstep(0,.15,h))*(1-smoothstep(-.005,softness,d));
     }
    }
   }
   #endif
   float emphasis=_Pull.x==0 && _Pull.w==0 ? _Accent : _Accent*(1-smoothstep(.047,.073,length(i.world-_Pull.xyz)));
   rgb+=emphasis*float3(.14,.32,.23)*(.48+.52*pow(1-abs(dot(view,n)),2));
   return half4(rgb,1);
  }
  ENDCG
 }
 }
}
