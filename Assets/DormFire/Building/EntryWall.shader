Shader "DormFire/EntryWall" {
 Properties {
   _Finish ("Natural606 detail", 2D)="gray"{}
   _Irradiance ("Building daylight", 2D)="white"{}
    _Contact ("Local masonry shadows",3D)="white"{} }
 SubShader {
 Tags { "RenderType"="Opaque" }
 Cull Off
 Pass {
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 #include "NaturalBuilding.cginc"
 sampler3D _Contact;
 struct app { float4 pos:POSITION; half4 col:COLOR; float2 atlas:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct vary { float4 pos:SV_POSITION; float3 p:TEXCOORD0; half4 col:COLOR; float2 atlas:TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };
 vary vert(app v){
    vary o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.pos);o.atlas=v.atlas;
    o.p=mul(unity_ObjectToWorld,v.pos).xyz;
    o.col=v.col;
    return o;
 }
 half4 frag(vary i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 n=normalDF(i.p,normalize(_WorldSpaceCameraPos-i.p));
    float2 uv=planarDF(i.p,n);
    half3 detail=surfaceDF(uv);
    half3 rgb=brickDF(uv,i.col.rgb/max(.77,i.col.a),detail.y)*(.78+.22*smoothstep(-.45,.73,i.p.y));
    if(abs(n.y)>.73)rgb=mineralDF(i.col.rgb,.5)*stoneDF(uv,detail);
    rgb*=fieldDF(i.atlas)*(.902+.12*n.y+.095*max(0,n.x));
    float3 tc=(i.p+n*.159-float3(10,-1,-32))/float3(25.6,9.6,24);
    float3 edgeFade=saturate(min(tc,1-tc)*24);
    float occ=lerp(1,tex3D(_Contact,tc).r,min(min(edgeFade.x,edgeFade.y),edgeFade.z));
    float lane=abs(i.p.z+20);
    float apron=smoothstep(6.5,7.3,lane)*(1-smoothstep(11,11.2,lane));
    float low=(1-smoothstep(.4,6.7,i.p.y));
    rgb*=.68+.36*occ;
    rgb*=1-.21*apron*low;
    return half4(airDF(rgb,distance(i.p,_WorldSpaceCameraPos)),1);
 }
 ENDCG
 }
 }
}
