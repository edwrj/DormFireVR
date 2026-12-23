Shader "DormFire/Natural606" {
 Properties {
  _MainTex ("Sky visibility", 2D) = "white" {}
  _Creases ("Fabric relief", 2D) = "gray" {}
  _Finish ("Ash, plaster, linen", 2D) = "gray" {}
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
  #pragma target 3.0
  #pragma multi_compile_fragment _ DF_CONTACT_TWO DF_CONTACT_OFF
  #include "UnityCG.cginc"
  sampler2D _MainTex, _Finish, _Creases;
  float4 _Seats606[4], _SeatLift606;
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
  struct App { float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR; float2 uv:TEXCOORD0; float2 probe:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
  struct Out { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 n:TEXCOORD1; float4 col:COLOR; float2 uv:TEXCOORD2; float4 frame:TEXCOORD3; float2 lights:TEXCOORD4; float2 probe:TEXCOORD5; UNITY_VERTEX_OUTPUT_STEREO };
  Out vert(App i){
   Out o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
   o.pos=UnityObjectToClipPos(i.vertex);
   o.frame=UNITY_ACCESS_INSTANCED_PROP(RoomViews,_Preview416);
   o.lights=UNITY_ACCESS_INSTANCED_PROP(RoomViews,_PreviewOff416).xy;
   o.world=mul(unity_ObjectToWorld,i.vertex).xyz;
   o.col=i.color; o.probe=i.probe; o.uv=i.uv; o.n=UnityObjectToWorldNormal(i.normal);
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
   
   // Physical scale in uv0. Separate uv1 holds an irradiance address or a vertex probe.
   half3 detail=tex2D(_Finish,i.uv).rgb-.5;
   half3 micro=tex2D(_Finish,i.uv*3.4).rgb-.5;
   float3 sampleLight=tex2D(_MainTex,i.probe).rgb;
   float ao=i.probe.x<0?-1-i.probe.x:sampleLight.x;
   float daylight=i.probe.x<0?i.probe.y:sampleLight.y+.10*sampleLight.z;
   float crease=0;
   if(style==14 || style==15 || style==16){
      half3 fold=tex2D(_Creases,i.uv*1.27).rgb-.5;
      n=normalize(n+float3(fold.r,.0,fold.g)*1.16);
      crease=fold.r*.25+fold.g*.46+fold.b*.51;
      // Twin piping close to the long edges of the duvet.
      float u=abs(i.uv.x-.45);
      float piping=abs(abs(u-.357)-.005);
      float seam=1-smoothstep(.001,.0025+fwidth(u),piping);
      col=lerp(col,float3(.83,.80,.73),seam*.50*saturate(1-fwidth(u)*55));
   }
   float occ=lerp(1,.10,saturate(ao*1.5));
   float along=smoothstep(.2,6.25,p.z);
   float windowLight=saturate(.30+.74*along);
   float incoming=saturate(n.z*.52+n.y*.31+.4);
   float3 light=lerp(float3(.79,.749,.70),float3(.87,.90,.94),along);
   light*=.376+.176*incoming+.155*windowLight+.155*n.y;
   float3 toWindow=normalize(float3(-p.x,1.79-p.y,max(.29,6.27-p.z)));
   float sideLight=saturate(dot(n,toWindow));
   float underDesk=1-smoothstep(.34,.97,p.y);
   float sideDepth=smoothstep(.67,1.86,abs(p.x));
   float belowBed=1-smoothstep(1.48,1.83,p.y);
   float alcove=smoothstep(1.16,1.63,p.z)*(1-smoothstep(5.44,5.72,p.z))*belowBed;
   light*=1-alcove*sideDepth*(.17+.29*underDesk);
   if(i.probe.y<0)
       daylight=.035+.33*along*sideLight;
   light+=float3(.93,1.04,1.18)*daylight*(.93+.31*windowLight);
   float exterior=smoothstep(5.85,6.8,p.z);
   light+=exterior*.13;
   float3 bounce=reflect(-view,n);
   float edge=pow(1-saturate(dot(view,n)),4);
   float window=smoothstep(.35,.98,bounce.z);
   float spec=0;
   if(style==1){
      // Wood pores, annual bands and a satin lacquer glint.
      col*=1+.405*detail.r+.165*micro.r+.045*detail.g;
      spec=(.019*window+.009*saturate(bounce.y)+.032*edge)*(.97+detail.r*.42);
   }else if(style==2 || style==3){
      float2 q=p.xz/(style==2?.535:.43)+float2(.5,0);
      float m=lineTile(q,.0032);
      float seam=lineTile(q,.006);
      col*=1-m*.52-.12*seam+.029*sin(dot(floor(q),float2(753.95,47.3)))+.078*detail.g+.055*micro.g;
      float2 at=(p+bounce*max(0,(6.0-p.z)/max(.001,bounce.z))).xy;
      float mask=(1-smoothstep(.90,1.98,abs(at.x)))*(1-smoothstep(1.76,3.12,at.y));
      spec=(mask*window*.22+.027*edge)*(.97+.11*detail.g)*(1-m);
   }else if(style==10 || style==11 || style==12){
      float metal=style==11?1.0:0;
      float reflection=pow(saturate(bounce.z),8)+.42*pow(saturate(bounce.y),5);
      float softbox=pow(saturate(dot(bounce,normalize(float3(-.32,.8,.55)))),24);
      col*=1+.124*detail.g+.079*micro.g;
      light*=.92+.20*sideLight;
      if(style==12)light+=.11*sideLight;
      spec=(.036+metal*.18)*reflection+.044*edge+.033*softbox;
      spec*=1+.21*detail.g;
      spec+=.075*pow(abs(dot(bounce,normalize(float3(.37,.11,1)))),12);
      if(style==10){
         col*=1+.115*micro.g;
         float worn=smoothstep(.31,.52,detail.g+.25*micro.r);
         col=lerp(col,float3(.24,.22,.19),.23*worn);
      }
      if(style==11)spec+=.085*saturate(n.y+.22);
   }else if(style==7||style==14||style==15||style==16){
      float2 weave=i.uv*1.6;
      float2 freq=max(fwidth(weave),.0001);
      float thread=(sin(weave.x*510)+.25*sin(weave.x*1020))*saturate(1-freq.x*110);
      float check=sin(weave.y*125)*saturate(1-freq.y*40);
      if(style==15)col*=1+.205*thread;
      if(style==16)col*=1+.055*(check+sin(weave.x*125)*saturate(1-freq.x*40));
      col*=1+.169*detail.b+.097*micro.b+.094*detail.g;
      spec=.036*edge;
      if(style!=7){
         float shape=dot(n,normalize(float3(-.33,.53,.91)));
         light*=max(.35,.80+.44*shape+crease);
      }
      if(style==7){
         occ=lerp(.71,1,occ);
         light+=float3(.29,.26,.22)*(.58+.42*abs(n.z));
      }
   }else if(style==17){
      light+=.13+.26*saturate(-n.z);spec=.027*edge;
      col*=1+.23*detail.g;
   }else{
      col*=1+.058*detail.g+.049*micro.g;
      spec=style==13?0:.018*window+.022*edge;
   }
   float3 rgb=(col*light+spec*float3(.90,.97,1))*occ;
   if(style==1 && p.y<1.79)
      rgb*=.84+.22*sideLight+.10*along;
   if(style==2)rgb*=.89+.20*along;
   if(style==2 && n.y>.94){
      float mask=1;
      [unroll]for(int seat=0;seat<4;++seat){
         float4 tr=_Seats606[seat];
         float lift=_SeatLift606[seat];
         if(preview||dot(tr.zw,tr.zw)<.1){
             tr=float4(seat<2?1.06:-1.06,(seat==0||seat==3)?2.612:4.328,1,0);
             lift=0;
         }
         float2 delta=p.xz-tr.xy;
         float2 local=abs(float2(dot(delta,tr.zw),dot(delta,float2(-tr.w,tr.z))));
         float d=length(local-float2(.216,.1635));
         float penumbra=1-smoothstep(.008,.095+lift,d);
         float drop=1-smoothstep(.02,.43+.25*lift,length(local));
         mask*=1-.24*drop-.48*penumbra*(1-saturate(lift*6));
      }
      rgb*=mask;
   }
   // Preserve the two independently switched fluorescent fixtures.
   float2 zdist=p.z-float2(1.78,4.962);
   float2 falloff=rcp(1+.41*zdist*zdist+.13*p.x*p.x);
   float shade=dot(falloff,offState)*.49*(1-.68*along);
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

