Shader "Hidden/DormFire/ProjectShade" {
 SubShader { Pass {
 Cull Off ZWrite Off ZTest Always
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct vary { float4 pos:SV_POSITION; float height:TEXCOORD0; };
 vary vert(float4 v:POSITION) {
    float3 p=mul(unity_ObjectToWorld,v).xyz;
    vary o;
    o.pos=float4((p.xz+float2(.48,-.39)*(p.y+.145)-float2(334,-61))/576,.5,1);
    o.height=p.y;
    return o;
 }
 half4 frag(vary i):SV_Target {clip(i.height-.22);return 0;}
 ENDCG
 } }
}
