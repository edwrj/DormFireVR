Shader "DormFire/Campus" {
 Properties {
   _Finish ("Natural606 detail", 2D)="gray"{}
   _Irradiance ("Building daylight", 2D)="white"{}
   _MainTex ("Signs", 2D) = "white" {} }
 SubShader { Tags {"RenderType"="Opaque"} Pass {
 Cull Off
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 #include "NaturalBuilding.cginc"
 sampler2D _MainTex;
 struct app {float4 vertex:POSITION; half4 color:COLOR; float3 uv:TEXCOORD0; float2 atlas:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct vary {float4 pos:SV_POSITION; half4 color:COLOR; float4 uv:TEXCOORD0; float3 world:TEXCOORD1; float2 atlas:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
 vary vert(app v){
   vary o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
   o.pos=UnityObjectToClipPos(v.vertex);o.color=v.color;
   o.uv=float4(v.uv,v.uv.y>.126 || v.uv.x<.874 ? 1:0);
   o.atlas=v.atlas; o.world=mul(unity_ObjectToWorld,v.vertex).xyz;return o;
 }
 half4 frag(vary i):SV_Target {
   UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
   float3 p=i.world;
   float3 v=normalize(_WorldSpaceCameraPos-p);
   float3 n=normalDF(p,v),r=reflect(-v,n);
   float2 st=planarDF(p,n);
   half3 detail=surfaceDF(st);
   half rim=pow(1-saturate(dot(n,v)),4);
   float kind=i.uv.z;
   float z=p.z < -20 ? -40-p.z : p.z;
   float h=frac((p.y+.14)/3.4)*3.4-.14;
   float dist=distance(p,_WorldSpaceCameraPos);
   half3 col=i.color.rgb;
   half occ=fieldDF(i.atlas);
   bool gallery=abs(kind-.608)<.0005;
   bool lamp=abs(kind-30)<.01 || (h>2.86 && h<2.91 && n.y<-.95 && col.r>.98);
   half3 rgb=mineralDF(col,.59)*(1+detail.y);
   if(i.uv.w>.5){
      half4 print=tex2D(_MainTex,i.uv.xy);
      clip(print.a-.44);
      rgb=mineralDF(print.rgb*col,.79);
      return half4(airDF(rgb*(.85+.09*n.y),dist),1);
   }
   if(lamp)return half4(1,.984,.935,1);
   float edge=abs(z-.30);
   float along=abs(p.x-4.2*round(p.x/4.2));
   float bulb=1/(1+along*along*.91+edge*edge*.7);
   float endLight=smoothstep(21,32,abs(p.x));
   float galleryMask=(1-smoothstep(1.50,1.93,edge))*step(p.y,23.55);
   half3 interior=lerp(half3(.837,.816,.787),half3(.815,.862,.898),endLight);
   interior*=.796+.107*n.y+.216*bulb+.089*endLight;
   half3 outside=half3(.834,.873,.901)*(.88+.19*n.y+.13*abs(n.x));
   half3 light=lerp(outside,interior,galleryMask);
   // Campus 31 is the corridor casing. BridgeFinish uses its own IDs for the desk.
   // The older stair batches identify their top rails by the baked tint.
   bool topRail=kind==0 && edge>1.95 && col.r>.041 && col.r<.10 && col.g<.64*col.r && col.b<.71*col.r;
   if(abs(kind-31)<.5 || topRail){
      rgb=metalDF(half3(.039,.049,.058),r,n,rim,detail.y);
   }else if(kind>31.5 && kind<32.5){
      rgb=metalDF(rgb,r,n,rim,detail.y);
   }else if(kind>32.5){
      rgb*=stoneDF(st,detail);
   }else if(kind!=0 || (p.y>23.79 && n.y>.91)){
      float grid=kind==0?2.1:kind<0?.4:kind;
      float2 q=(kind<0?st:p.xz)/grid;
      if(gallery)q.y=(z+1.22)/.608;
      float2 fw=max(fwidth(q),.0001);
      float2 k=saturate((.0037-abs(frac(q+.5)-.5))/fw+.5)*saturate(.19/fw);
      float seams=max(k.x,k.y);
      if(gallery && n.y>.92){
         float2 spot=p.xz+r.xz*2.96/max(.02,r.y);
         spot.y-=p.z< -20?-40.30:.30;
         spot.x-=4.2*round(spot.x/4.2);
         float2 diff=max(0,abs(spot)-.23);
         float glint=exp(-dot(diff,diff)*3.3)*saturate(r.y*5);
         rgb=half3(.675,.631,.554)*(.99+.038*frac(dot(floor(q),float2(.53,.26)))+.62*detail.y);
         rgb*=1-.17*smoothstep(1.09,1.51,edge);
         rgb+=half3(.98,.97,.93)*(.128*glint+.053*rim+.105*endLight);
      }else if(n.y>.65){
         rgb*=stoneDF(st,detail);
         rgb+=.064*rim;
      }
      rgb*=1-seams*(n.y>0?.55:.28);
   }else if(col.r>.19 && col.g<col.r*.61 && col.b>col.r*.24 && col.b<col.r*.48 && abs(n.y)<.3 && edge>6){
      rgb=brickDF(st,col,detail.y);
   }else if(luminanceDF(col)<.148){
      rgb=metalDF(rgb,r,n,rim,detail.y);
      if(edge<=1.68 && h<.18)rgb*=.66;
   }else if(n.y>.94 && !galleryMask){
      rgb*=stoneDF(st,detail);
      rgb+=.029*rim;
   }
   // Keep handheld keys and the cylinder independent of the gallery lighting.
   if(edge>2.1 && edge<8.5 && p.y<23.64){
      float window=smoothstep(24.35,30.06,p.x);
      light*=lerp(half3(.768,.753,.72),half3(1.16,1.19,1.23),window);
      rgb+=.062*pow(saturate(r.x),6)*window;
   }
   if(i.atlas.x==0 && edge<2.1 && h>.38 && h<1.68)light=lerp(light,1,.65);
   return half4(airDF(rgb*light*occ,dist),1);
 }
 ENDCG
 } }
}
