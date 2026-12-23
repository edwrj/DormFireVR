Shader "DormFire/DaySky" {
 SubShader { Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 struct app {float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct vary {float4 pos:SV_POSITION;float3 d:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO};
 vary vert(app v){vary o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.pos=UnityObjectToClipPos(v.vertex);o.d=v.vertex.xyz;return o;}
 half4 frag(vary i):SV_Target {
 float3 d=normalize(i.d);
 float3 c=lerp(float3(.905,.887,.839),float3(.401,.565,.716),smoothstep(-.12,.61,d.y));
 c=lerp(c,float3(.54,.618,.645),smoothstep(.0,.36,-d.y));
 return half4(c,1);
 }
 ENDCG
 }
 }
}
