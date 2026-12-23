Shader "DormFire/WetInterior" {
 Properties {
   _Finish ("Natural606 detail", 2D)="gray"{}
   _MainTex ("Labels", 2D) = "white" {}
   _Contact ("Occlusion", 3D) = "white" {}
   _Reflection ("Washroom", 2D) = "white" {}
 }
 SubShader { Tags {"RenderType"="Opaque" "DisableBatching"="True"} Pass {
 Cull Off
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 #include "NaturalBuilding.cginc"
 sampler3D _Contact;
 sampler2D _MainTex, _Reflection;
 struct app {float4 vertex:POSITION; half4 color:COLOR; float3 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct vary {
   float4 pos:SV_POSITION;
   half3 color:COLOR;
   float4 uv:TEXCOORD0;
   float3 p:TEXCOORD1;
   float3 eye:TEXCOORD2;
   UNITY_VERTEX_OUTPUT_STEREO
 };
 vary vert(app v) {
   vary o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
   o.pos=UnityObjectToClipPos(v.vertex); o.color=v.color.rgb;
   // Determine atlas membership before rasterization. At an MSAA edge
   // a pixel center can lie outside a thin quad. Extrapolated UVs must
   // never send a plain surface into the transparent label cutout.
   float isLabel=(v.uv.y>.126 || v.uv.x<.874)?1:0;
   o.uv=float4(v.uv,isLabel); o.p=v.vertex.xyz;
   o.eye=mul(unity_WorldToObject,float4(_WorldSpaceCameraPos,1)).xyz-o.p;
   return o;
 }
 float grout(float2 t) {
   float2 w=max(fwidth(t),.0001);
   float2 s=saturate(.5+(.005-abs(frac(t+.5)-.5))/w)*saturate(.012/w);
   return max(s.x,s.y);
 }
 float hash(float v) { return frac(sin(v)*4375.137); }
 float grain(float t) {
   float f=frac(t);
   return lerp(hash(floor(t)),hash(floor(t)+1),f*f*(3-2*f));
 }
 half4 frag(vary i):SV_Target {
   float3 p=i.p, v=normalize(i.eye);
   float kind=i.uv.z;
   float3 n=normalize(cross(ddx(p),ddy(p)));
   if(dot(v,n)<0)n=-n;
   float3 r=reflect(-v,n);
   float2 finishUV=planarDF(p,n);
   half3 detail=surfaceDF(finishUV);
   float3 rgb=mineralDF(i.color,.60)*(1+detail.y*.65);
   if(i.uv.w>.5) {
     half4 label=tex2D(_MainTex,i.uv.xy);
     clip(label.a-.4);
     rgb=i.color*mineralDF(label.rgb,.91);
   }
   if(abs(kind-7)<.1)return half4(1,.996,.94,1);
   if(abs(kind-8)<.1){
     // Project into a fixed view down the wash aisle. The offset is bounded
     // at oblique angles, so this costs one texture fetch, no second camera.
     float2 q=(p.xy-float2(.86,1.6))/5.4+v.xy*float2(-1,-1)/max(.3,abs(v.z));
     float2 st=clamp(.5+q*.284,.005,.995);
     return half4(tex2D(_Reflection,st).rgb*.82+float3(.061,.096,.1),1);
   }
   if(abs(kind-9)<.1) return half4(lerp(float3(.59,.76,.83),float3(.96,.985,1),saturate(p.y-1.06)),1);
   float side=abs(p.x)>1.79 ? sign(p.x):0;
   float center=side>0?3.69:side<0?-3.37:0;
   float dx=abs(p.x-center);
   float depth=-p.z;
   float endDist=min(8.9-depth,depth-1.5);
   float wallDist=min(5.53-abs(p.x),abs(abs(p.x)-1.79));
   float sun=smoothstep(4.55,9.4,depth);
   float nearLamp=min(abs(depth-2.53),min(abs(depth-4.85),abs(depth-7.67)));
   float light=.81+.156*sun+.17/(1+dx*dx+nearLamp*nearLamp);
   light*=1-.15*(1-smoothstep(0,.32,p.y))-.12*(1-smoothstep(0,.37,2.6-p.y));
   float3 tc=((p+n*.084)*22+float3(128,3,203))/float3(256,64,176);
   float occlusion=tex3D(_Contact,tc).r;
   light*=lerp(.24,1.18,occlusion);
   light*=.89+.11*smoothstep(.02,.42,min(wallDist+.06,endDist+.1));
   float2 plane=abs(n.x)>.6?p.zy:p.xy;
   if(kind>.9 && kind<3.1) {
     float2 t=kind<1.5?p.xz/.4:kind<2.5?plane/float2(.8,.4):p.xz/.6;
     float lines=grout(t);
     rgb*=1-lines*(kind<1.5?.49:.21);
     if(kind<1.5){
       float aisle=side>0?.72:side<0?.74:1.12;
       float shade=smoothstep(aisle-.39,aisle+.08,dx)*smoothstep(2.91,3.66,depth);
       light*=1-shade*(side==0?.55:.34);
       light*=.73+.27*smoothstep(0,.31,min(wallDist,endDist)+.06);
       if(side==0)light*=1-.35*smoothstep(7.88,8.52,depth);
       if(side>0)light*=1-.31*(1-smoothstep(1.99,2.51,depth))*smoothstep(3.17,3.66,p.x);
       float ripple=sin(67*p.z+17*p.x)*.023+sin(43*p.x+39*p.z)*.025;
       float2 spot=p.xz+(r.xz+ripple)*2.6/max(r.y,.03);
       float l=min(abs(spot.y+2.53),min(abs(spot.y+4.85),abs(spot.y+7.67)));
       float2 d=float2(spot.x-center,l);
       rgb+=.26*exp(-dot(d,d)*6)+.15*exp(-abs(spot.x-center))*smoothstep(6.8,10,-spot.y);
     }else if(kind<2.5){
       float wipe=pow(saturate(dot(r,normalize(float3(center-p.x,2.6-p.y,-7.67-p.z)))),36);
       rgb+=wipe*.18;
       if(side==0)light*=1-.3*(1-smoothstep(.65,1.07,p.y))*smoothstep(3.1,3.41,depth);
     }
   }
   if(abs(kind-4)<.1 || abs(kind-10)<.1){
     float t=(kind>9?plane.y:plane.x)*120+.25*sin(plane.y*7+plane.x*3);
     rgb*=.87+.16*grain(t*.27)+.15*grain(t)*saturate(.8/max(fwidth(t),.01));
     light*=.88+.12*cos(p.y*3.5+2);
   }
   if(abs(kind-5)<.1)rgb=rgb*(.47+.52*r.y)+.61*pow(saturate(1-abs(r.y-.35)),12);
   if(abs(kind-6)<.1) {
     light*=.65+.32*n.x*n.x+.14*sin(8*p.z+3*p.y)+.16*p.y;
     rgb+=.147*pow(saturate(dot(r,normalize(float3(center-p.x,2.6-p.y,-5-p.z)))),9);
   }
   if(kind>.9 && kind<1.1)rgb*=stoneDF(finishUV,detail);
   if(abs(kind-4)<.1||abs(kind-10)<.1)rgb*=1+detail.r*.82;
   half3 white=lerp(half3(1,.969,.932),half3(.944,.981,1.028),sun);
   return half4(rgb*light*white,1);
 }
 ENDCG
 } }
}
