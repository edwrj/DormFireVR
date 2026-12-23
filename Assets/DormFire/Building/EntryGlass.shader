Shader "DormFire/EntryGlass" {
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off
 Cull Off
 Pass {
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 struct app { float4 pos:POSITION; half4 col:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct vary { float4 pos:SV_POSITION; float3 p:TEXCOORD0; half4 col:COLOR; UNITY_VERTEX_OUTPUT_STEREO };
 vary vert(app v){
    vary o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.pos);
    o.p=mul(unity_ObjectToWorld,v.pos).xyz;
    o.col=v.col;
    return o;
 }
 half4 frag(vary i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 n=normalize(cross(ddx(i.p),ddy(i.p)));
    float3 v=normalize(_WorldSpaceCameraPos-i.p);
    half grazing=1-abs(dot(n,v));
    half sky=saturate(.55-v.y);
    float t=frac((i.p.z+i.p.x-i.p.y*.39)*.29);
    half stripe=smoothstep(.18,.19,t)*(1-smoothstep(.27,.28,t));
    return half4(lerp(half3(.126,.17,.183),half3(.64,.706,.731),sky)+stripe*.025,
                 .14+.32*grazing+.025*stripe+.10*abs(n.y));
 }
 ENDCG
 }
 }
}
