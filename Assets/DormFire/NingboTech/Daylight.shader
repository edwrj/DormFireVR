Shader "DormFire/NingboTech" {
 Properties { _Leaves ("Axis foliage", 2DArray)=""{}
  _Shade ("Campus ground shade", 2D)="white"{} }
 SubShader { Tags {"RenderType"="Opaque"} Pass {
 Cull Off
 CGPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 sampler2D _Shade;
 UNITY_DECLARE_TEX2DARRAY(_Leaves);
 struct app { float4 vertex:POSITION; half4 tint:COLOR; float3 leaf:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct vary { float4 pos:SV_POSITION; half4 tint:COLOR; float3 p:TEXCOORD0; float3 leaf:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
 vary vert(app v) {
   vary o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
   o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
   o.pos=UnityObjectToClipPos(v.vertex);
   o.tint=v.tint; o.leaf=v.leaf;
   return o;
 }
 half4 frag(vary i):SV_Target {
   UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
   float3 normal=normalize(cross(ddy(i.p),ddx(i.p)));
   float3 ray=i.p-_WorldSpaceCameraPos;
   float dist=length(ray);
   if(dot(ray,normal)>0)normal=-normal;
   float sun=saturate(dot(normal,normalize(float3(-.48,1,.39))));
   float3 base=i.tint.rgb*i.tint.rgb;
   if(i.leaf.z>.5) {
     half4 foliage=UNITY_SAMPLE_TEX2DARRAY(_Leaves,float3(i.leaf.xy,i.leaf.z-1));
     clip(foliage.a-lerp(.38,.23,smoothstep(15,100,dist)));
     base=foliage.rgb;
     sun=.42+.58*sun;
   }
   float luma=dot(base,float3(.24,.68,.08));
   float localSite=1-smoothstep(46,103,length(i.p.xz-float2(0,-20)));
   base=lerp(luma*float3(.975,.991,.944),base,1-.48*localSite);
   float3 sky=lerp(float3(.887,.872,.831),float3(.586,.707,.793),saturate(-ray.y/dist*2.2));
   float3 tint=base*(float3(.58,.65,.74)+float3(.61,.55,.43)*sun+.085*normal.y);
   float3 r=reflect(ray/dist,normal);
   tint=lerp(tint,base*.68+sky*(.055+.22*saturate(r.y+.15)),i.tint.a);
   if(i.p.y<.17) {
     if(i.p.x>31.56 && i.p.x<36 && abs(i.p.z+20)<7.9 && normal.y>.92){
        float2 g=(i.p.xz-float2(31.65,-20))/.6;
        float2 w=max(fwidth(g),.00001);
        float2 seam=saturate((.004-abs(frac(g+.5)-.5))/w+.5)*saturate(.24/w);
        float apron=(1-smoothstep(35.14,35.69,i.p.x))*(1-smoothstep(7.17,7.65,abs(i.p.z+20)));
        tint*=1-apron*(.4*max(seam.x,seam.y)+.095*frac(dot(floor(g),float2(.73,.23))));
     }
     float2 uv=(i.p.xz-float2(334,-61))/1152+.5;
     half shade=tex2D(_Shade,uv).r;
     float2 edge=abs(uv-.5);
     shade=lerp(shade,1,smoothstep(.47,.5,max(edge.x,edge.y)));
     tint*=lerp(float3(.52,.61,.73),1,shade);
     tint*=.95+.05*smoothstep(-.13,.16,i.p.y);
   }
   float aerial=smoothstep(36,210,_WorldSpaceCameraPos.y);
   float haze=lerp(1-exp2(-dist*(.0015+.0000036*dist)),.14*smoothstep(0,1600,dist),aerial);
   sky=lerp(sky,float3(.705,.768,.805),aerial);
   return half4(lerp(tint,sky,haze),1);
 }
 ENDCG
 } }
}
