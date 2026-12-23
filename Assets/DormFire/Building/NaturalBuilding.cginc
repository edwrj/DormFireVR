// Natural606 finish library. Work in linear RGB, lengths in metres.
// R is long-grain ash, G mineral pores and B fabric in the shared Finish texture.
#ifndef DF_NATURAL_BUILDING
#define DF_NATURAL_BUILDING
sampler2D _Finish, _Irradiance;
half luminanceDF(half3 c) { return dot(c,half3(.24,.68,.08)); }
half3 mineralDF(half3 c,half chroma) {
    half y=luminanceDF(c);
    return lerp(y*half3(1.016,1,.976),c,chroma);
}
float2 planarDF(float3 p,float3 n) {
    return abs(n.y)>.70?p.xz:float2(abs(n.x)>.62?p.z:p.x,p.y);
}
float3 normalDF(float3 p,float3 v) {
    float3 a=cross(ddx(p),ddy(p));
    a*=rsqrt(max(1e-24,dot(a,a)));
    return dot(a,v)<0?-a:a;
}
half3 surfaceDF(float2 st) {
    half3 grain=tex2D(_Finish,st).rgb-.5;
    half3 fine=tex2D(_Finish,st*3.52).rgb-.5;
    return half3(grain.r*.39+fine.r*.16,grain.g*.127+fine.g*.069,grain.b*.14+fine.b*.08);
}
half fieldDF(float2 uv) {
    half a=tex2D(_Irradiance,uv).r;
    return uv.x>0 ? clamp(.235+1.02*a,.31,1.28):.95;
}
half3 skyDF(float3 r) {
    return lerp(half3(.15,.189,.19),half3(.82,.875,.924),smoothstep(-.37,.36,r.y));
}
half3 airDF(half3 c,float d) {
    return lerp(c,half3(.675,.738,.773),.43*smoothstep(28,137,d));
}
half3 metalDF(half3 c,float3 r,float3 n,half rim,half pore) {
    half reflection=.028+.071*rim+.047*pow(saturate(r.y),6);
    return c*(.86+.15*n.y+pore*.63)+reflection*skyDF(r);
}
half3 stoneDF(float2 st,half3 grain) {
    // Fine aggregate sits below the broad cloudy variation in the slab.
    half3 fleck=tex2D(_Finish,st*.54).rgb-.5;
    return 1+grain.y+.10*fleck.g-.19*smoothstep(.31,.48,fleck.g)+.10*smoothstep(.34,.47,fleck.b);
}
half3 brickDF(float2 st,half3 c,half pore) {
    float2 q=st/float2(.235,.078);
    float2 fw=max(.00001,fwidth(q));
    q.x+=.5*frac(floor(q.y)*.5)*2;
    float2 k=abs(frac(q+.5)-.5);
    float2 joint=saturate((float2(.012,.034)-k)/fw+.5);
    half fade=saturate(1.12-fw.y);
    float v=frac(dot(floor(q),float2(.383,.817)));
    half3 tile=mineralDF(c,.61)*half3(.91,.875,.863);
    tile*=1+pore*1.37+(.17*v-.085)*fade;
    half3 grout=mineralDF(c,.15)*.58;
    return lerp(tile,grout,max(joint.x,joint.y)*fade);
}
#endif
