Shader "DormFire/BridgeFinish" {
 Properties {
   _Finish ("Natural606 detail", 2D)="gray"{}
   _Irradiance ("Building daylight", 2D)="white"{}
   
    _MainTex("Campus signs", 2D)="white"{}
    _Print("Court signs", 2D)="white"{}
    _Contact("Baked daylight", 3D)="white"{}
 }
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
 sampler2D _MainTex, _Print;
 sampler3D _Contact;
 struct app { float4 pos:POSITION; half4 col:COLOR; float3 uv:TEXCOORD0; float2 atlas:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct vary { float4 pos:SV_POSITION; float3 p:TEXCOORD0; half4 col:COLOR; float4 uv:TEXCOORD1; float2 atlas:TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };
 vary vert(app v){
    vary o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.pos);o.atlas=v.atlas;
    o.p=mul(unity_ObjectToWorld,v.pos).xyz;
    o.col=v.col;
    o.uv=float4(v.uv,(v.uv.y>.126 || v.uv.x<.874)?1:0);
    return o;
 }
 float lines(float2 p,float2 w){
    float2 fw=max(fwidth(p),.0001);
    float2 edge=abs(frac(p+.5)-.5);
    float2 seams=saturate((w-edge)/fw+.5)*saturate(2*w/fw);
    return max(seams.x,seams.y);
 }
 float cells(float2 q) {
    return frac(dot(floor(q),float2(.387,.913)));
 }
 half4 frag(vary i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 p=i.p;
    float3 v=normalize(_WorldSpaceCameraPos-p);
    float3 n=normalize(cross(ddx(p),ddy(p)));
    if(dot(n,v)<0)n=-n;
    float3 r=reflect(-v,n);
    float az=abs(p.z+20), type=i.uv.z;
    float2 st=planarDF(p,n);
    half3 grain=surfaceDF(st);
    float3 rgb=mineralDF(i.col.rgb,.54)*(1+grain.y);
    half field=fieldDF(i.atlas);
    half rim=pow(1-saturate(dot(n,v)),4);
    bool safety=i.col.r>.30 && i.col.g<i.col.r*.26;
    if(safety)rgb=mineralDF(i.col.rgb,.82);
    if(abs(type-22)<.1)return half4(1,1,.98,1);
    if(abs(type-28)<.1){
        half4 sign=tex2D(_Print,i.uv.xy);
        clip(sign.a-.46);
        rgb*=sign.rgb;
    }else if(i.uv.w>.5){
        half4 icon=tex2D(_MainTex,i.uv.xy);
        clip(icon.a-.46);
        rgb*=icon.rgb;
    }
    float3 tc=(p+n*.15-float3(10,-1,-32))/float3(25.6,9.6,24);
    float3 inside=saturate(min(tc,1-tc)*20);
    float occ=lerp(1,tex3D(_Contact,tc).r,min(min(inside.x,inside.y),inside.z));
    float dist=distance(_WorldSpaceCameraPos,p);
    float3 light=(.56+.49*occ)*lerp(.98,field,.84)*float3(.952,.953,.962);
    light*=.92+.12*n.y+.085*saturate(n.x);
    if(type>27.9 && type<28.1 || i.uv.w>.5)light=lerp(light,1,.53);
    float x=p.x-16.8;
    float3 sky=skyDF(r);
    if(abs(type-27)<.1){
        rgb=brickDF(st,i.col.rgb/max(.77,i.col.a),grain.y);
        rgb*=.69+.31*smoothstep(-.54,.37,p.y);
    }else if(abs(type-20)<.1){
        float2 g=(p.xz-float2(16.8,-20))/.4;
        rgb=half3(.735,.664,.575)*(.96+.74*grain.y);
        rgb*=1-.51*lines(g,.005)-.038*cells(g)*saturate(1-fwidth(g.x));
        float side=smoothstep(.80,1.51,abs(x));
        float lightwell=.21*exp(-.44*abs(az-8.45))+.13*exp(-.24*az);
        light*=1+.63*lightwell-.205*side;
        float2 spot=(p.xz+r.xz*3.15/max(.10,r.y))-float2(16.8,-20);
        float2 d=float2(abs(spot.x)-.78,spot.y-1.852*round(spot.y/1.852));
        float shine=exp(-7*dot(d,d))*saturate(11-abs(spot.y));
        rgb+=.127*shine+lightwell*.32*exp(-.56*abs(spot.x));
    }else if(abs(type-21)<.1){
        float2 uv=(p.xz-float2(16.8,-20))/.6;
        rgb*=1-.39*lines(uv,.009)-.035*cells(uv);
    }else if(abs(type-23)<.1)rgb=.52*rgb+.44*sky;
    else if(abs(type-24)<.1){
        float2 g=(p.xz+.07)/2.75;
        rgb*=1-.3*lines(g,.0017)-.058*cells(g);
        float shade=smoothstep(1.65,2.97,abs(x));
        float ribbon=exp(-.94*abs(az-8.38))*(1-smoothstep(13,20,abs(x)));
        rgb*=stoneDF(st,grain)*(.78+.28*ribbon);
        rgb*=lerp(.6,1,shade);
        rgb+=sky*ribbon*.105*shade;
        rgb*=1-.31*smoothstep(9.2,10.15,az);
    }else if(abs(type-25)<.1 || abs(type-29)<.1){
        rgb*=1-.34*lines(p.xz/.61,.004);
        rgb=rgb*stoneDF(st,grain)+sky*(.029+.033*rim);
    }else if(abs(type-26)<.1)rgb=lerp(rgb,sky,.26+.19*abs(r.y));
    else if(type>.1 && type<1)rgb*=1-.43*lines(p.xz/type,.005);
    float soffit=(1-smoothstep(1.59,2.73,abs(x)))*smoothstep(6.33,7.02,az)*(1-smoothstep(10,10.53,az));
    if(p.y<3.1) light*=1-.23*soffit;
    // Interpolated surface ids can fall either side of 27 on one brick face.
    if(abs(type-27)<.1)light*=1-.26*smoothstep(6.4,7.4,az)*(1-smoothstep(.15,4,p.y));
    if(p.y>3.19 && p.y<6.61 && abs(x)<1.69 && type<22)light*=type>19?.90:1.13;
    // The front desk shares the suite ash. Keep ink, indicator stripes and signs intact.
    if(abs(type-31)<.1)rgb=i.col.rgb*(1+grain.r);
    else if(abs(type-32)<.1 || (type==0 && i.uv.w<.5 && luminanceDF(rgb)<.11))
        rgb=metalDF(rgb,r,n,rim,grain.y);
    else if(abs(type-33)<.1)rgb*=stoneDF(st,grain);
    if(abs(type-.8)<.001 && n.y>.9){
        float2 q=p.xz+r.xz*6.5/max(.04,r.y);
        float spill=smoothstep(25,32,q.x)*(1-smoothstep(3,6.6,abs(q.y+20)));
        rgb+=half3(.136,.142,.151)*spill+.036*rim;
        rgb*=stoneDF(st,grain);
    }
    if(abs(type-21)<.1)light*=1.16;
    if(type==0 && i.uv.w<.5 && p.x>29.34 && p.x<35.3 && az<7.32 && n.y>.82 && p.y<.026){
        // Bush-hammered granite on the outside stair and sloped approach.
        rgb*=stoneDF(st,grain)*(1-.32*lines(p.xz/float2(.60,.90),.005));
    }
    if(type==0 && az<6.7 && p.x>15 && p.x<29.38 && i.uv.w<.5){
        float inward=1-smoothstep(20,29,p.x);
        light*=1-.16*inward;
        if(n.y>.9)rgb*=stoneDF(st,grain);
    }
    if(type==0 && i.uv.w<.5 && i.col.g>1.22*i.col.r && i.col.b<.92*i.col.g)
        rgb*=1+grain.z+grain.y;
    rgb*=light;
    return half4(airDF(rgb,dist),1);
 }
 ENDCG
 }
 }
}
