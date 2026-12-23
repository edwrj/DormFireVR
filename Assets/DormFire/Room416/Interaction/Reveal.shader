Shader "DormFire/416/Reveal"
{
 SubShader { Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 struct Input {float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Output {float4 pos:SV_POSITION; float3 p:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO};
 Output vert(Input v){
    Output o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);
    o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
    return o;
 }
 half4 frag(Output i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 ray=normalize(i.p-_WorldSpaceCameraPos);
    float2 at=i.p.xy-ray.xy*i.p.z/ray.z;
    clip(float2(.56,1.06)-abs(at-float2(-.47,1.03)));
    float y=i.p.y+ray.y*.95/max(.01,-ray.z);
    float3 c=lerp(float3(.32,.41,.42),float3(.99,.94,.81),smoothstep(-.2,1.65,y));
    if(y<.08)c=float3(.24,.28,.29);
    if(y<0)c=float3(.59,.58,.52)*(.88+.18*saturate(-y));
    return half4(c,1);
 }
 ENDCG
 } }
}

