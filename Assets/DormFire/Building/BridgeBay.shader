Shader "DormFire/BridgeBay" {
 Properties {
   _Finish ("Natural606 detail", 2D)="gray"{}
   _Irradiance ("Building daylight", 2D)="white"{}
    _MainTex("Signs",2D)="white"{} }
 SubShader {
 Tags { "RenderType"="Opaque" "DisableBatching"="True" }
 Pass {
 Cull Off
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 #include "NaturalBuilding.cginc"
 sampler2D _MainTex;
 struct app {float4 pos:POSITION; float3 uv:TEXCOORD0; half4 col:COLOR; float2 atlas:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct vary {float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 world:TEXCOORD1; float4 uv:TEXCOORD2; half3 col:COLOR; float2 atlas:TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO};
 vary vert(app v){
    vary o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.pos);o.atlas=v.atlas;
    o.world=mul(unity_ObjectToWorld,v.pos).xyz;
    o.p=v.pos.xyz;
    o.uv=float4(v.uv,frac(dot(unity_ObjectToWorld._m03_m13_m23,float3(.139,.283,.201))));
    o.col=v.col.rgb;
    return o;
 }
 half4 frag(vary i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 view=normalize(_WorldSpaceCameraPos-i.world);
    float3 n=normalDF(i.world,view);
    float3 r=reflect(-view,n);
    float2 st=planarDF(i.world,n);
    half3 grain=surfaceDF(st);
    half4 decal=tex2D(_MainTex,i.uv.xy);
    clip(decal.a-.44);
    half rim=pow(1-saturate(dot(n,view)),4);
    half3 rgb=mineralDF(decal.rgb*i.col,.49)*(1+grain.y);
    float field=fieldDF(i.atlas);
    float3 local=i.p;
    bool window=abs(local.z-6.075)<.002 && abs(local.x)<1.475 && local.y>.731 && local.y<2.53;
    if(window){
        // Lightweight recessed glazing. Vary the opening, not the frame dimensions.
        float x=local.x+view.x*sign(n.z)*.10;
        float phase=frac(x*7.36);
        float folded=.75+.23*sin(phase*6.283)*saturate(1-fwidth(x)*15);
        float fabric=smoothstep(.015,.057,abs(x)-.23-i.uv.w*1.02);
        float3 room=lerp(float3(.073,.088,.093),float3(.54,.50,.418)*folded,fabric);
        rgb=lerp(room,skyDF(r),.29+.44*rim)*(.72+.23*local.y);
    }else if(abs(i.uv.z-27)<.1)rgb=brickDF(st,i.col,grain.y);
    else if(luminanceDF(i.col)<.24)rgb=metalDF(rgb,r,n,rim,grain.y);
    else if(n.y>.8)rgb*=stoneDF(st,grain);
    float3 p=i.p;
    float dist=distance(_WorldSpaceCameraPos,i.world);
    if(p.z>5){
        float side=min(1.91-abs(p.x),min(p.y,3.21-p.y));
        float sun=smoothstep(6.08,8.20,p.z);
        float occ=lerp(.54,1,sun);
        occ*=1-.32*(1-sun)*(1-smoothstep(.0,.39,side));
        occ*=1-.14*(1-smoothstep(.03,.23,abs(abs(p.x)-1.92)))*(1-sun);
        rgb*=lerp(float3(.84,.884,.938),float3(.984,.964,.939),sun);
        rgb*=lerp(.38,1,occ)*(.91+.115*n.y+.08*saturate(dot(n,float3(-.6,.65,.46))));
        rgb*=.81+.19*smoothstep(1,11,i.world.y);
        float headroom=3.22-p.y;
        float inset=saturate((8.13-p.z)*.62);
        rgb*=1-inset*(.18+.27*(1-smoothstep(.12,.79,headroom)));
    }else rgb*=.79;
    return half4(airDF(rgb*field,dist),1);
 }
 ENDCG
 }
 }
}
