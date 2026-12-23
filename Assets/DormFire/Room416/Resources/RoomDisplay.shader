Shader "DormFire/416/Display" {
 Properties { _MainTex ("Glyphs", 2D) = "white" {} }
 SubShader {
  Tags { "Queue"="Overlay+50" "RenderType"="Transparent" "DisableBatching"="True" }
  Pass {
   ZTest Always ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   struct app { float4 pos:POSITION; float2 uv:TEXCOORD0; half4 col:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct vary { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 col:COLOR; UNITY_VERTEX_OUTPUT_STEREO };
   vary vert(app i) {
    vary o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(i.pos); o.uv=i.uv; o.col=i.col;
    return o;
   }
   half4 frag(vary i):SV_Target { return half4(i.col.rgb, i.col.a*tex2D(_MainTex,i.uv).a); }
   ENDCG
  }
 }
}
