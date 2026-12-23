Shader "DormFire/WestGate" {
 Properties { _Panels("Stone surfaces",2D)="white"{} _Paving("Broom finish",2D)="white"{} _Cast("Local sunlight",2D)="black"{} }
 SubShader {Tags { "RenderType"="Opaque" "DisableBatching"="True" } Pass {
    Cull Off
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #pragma target 3.5
    #include "UnityCG.cginc"
    sampler2D _Panels,_Cast,_Paving;
    struct V { float4 p:POSITION; float4 tint:COLOR; float3 tile:TEXCOORD0; };
    struct F { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 tile:TEXCOORD1; half3 tint:COLOR; };
    F vert(V a){
        F o;
        o.p=a.p.xyz;o.pos=UnityObjectToClipPos(a.p);
        o.tile=a.tile;o.tint=a.tint.rgb;
        return o;
    }
    float hash21(float2 p){
        float3 v=frac(p.xyx*float3(.1031,.103,.0973));
        v+=dot(v,v.yzx+33.33);
        return frac((v.x+v.y)*v.z);
    }
    float noise(float2 p){
        float2 a=floor(p),b=frac(p); b=b*b*(3-2*b);
        return lerp(lerp(hash21(a),hash21(a+float2(1,0)),b.x),lerp(hash21(a+float2(0,1)),hash21(a+1),b.x),b.y);
    }
    float seams(float2 p,float width){
        float2 w=max(fwidth(p),.00005);
        float2 f=saturate((width-abs(frac(p+.5)-.5))/w+.5)*saturate(.19/w);
        return max(f.x,f.y);
    }
    float2 mirrorTile(float2 st){return .003+.994*abs(frac(.5*st)*2-1);}
    half4 frag(F i):SV_Target {
        float3 p=i.p;
        float d=length(_WorldSpaceCameraPos-mul(unity_ObjectToWorld,float4(p,1)).xyz);
        float3 n=normalize(cross(ddy(p),ddx(p)));
        float3 v=normalize(mul(unity_WorldToObject,float4(_WorldSpaceCameraPos,1)).xyz-p);
        if(dot(v,n)<0)n=-n;
        float2 st=abs(n.y)>.65?p.xz:(abs(n.x)>.65?p.zy:p.xy);
        float sun=saturate(dot(n,normalize(float3(-.081,1,.94))));
        float scale=length(fwidth(st));
        float speckle=(hash21(floor(st*185))-.5)*saturate(.01/scale);
        float cloud=noise(st*2.4)*.6+noise(st*10)*.32+noise(st*42)*.08-.5;
        float3 base=GammaToLinearSpace(i.tint);
        int type=int(i.tile.z+.5);
        float3 color=base*(.87+.41*sun+.10*n.y);
        if(type==1 || type==6){
            color=tex2D(_Panels,i.tile.xy).rgb;
            if(type==6)color*=lerp(.50+.19*sun,1,abs(n.z));
            color*=1+.18*speckle+.05*cloud;
        }else if(type==2){
            float2 uv=(p.xz+float2(32,22))/float2(64,32);
            float cast=tex2D(_Cast,uv).r;
            float2 q=float2(p.x*.48,p.z*.326);
            float3 stone=tex2D(_Paving,mirrorTile(q)).rgb;
            float3 grain=tex2D(_Paving,mirrorTile(q.yx*.735+1.72)).rgb;
            float mottling=.275*cloud+.16*(noise(p.xz*.85)-.5)+.132*speckle;
            color=lerp(stone,grain,.29)*(float3(1.076,1.078,1.095)+mottling);
            float border=smoothstep(2.37,2.58,abs(p.x))*(1-smoothstep(3.87,4.22,abs(p.x)));
            color*=1-.18*border;
            float groove=saturate((.009-abs(p.z+18.135+.023*cloud))/max(.001,fwidth(p.z))+.5);
            color*=1-.64*groove;
            color*=1-.37*saturate((.009-abs(abs(p.x)-2.50))/max(.001,fwidth(p.x))+.5);
            float edge=seams((p.xz+float2(0,2.1))/float2(5.35,4.02),.00118);
            float centerJoint=saturate((.009-abs(p.x+.006*cloud))/max(.001,fwidth(p.x))+.5);
            color*=1-max(.29*edge,.65*centerJoint);
            color*=lerp(1,float3(.192,.284,.425),cast);
            color*=.78+.22*smoothstep(0,1,abs(abs(p.x)-3.98)+step(-10,p.z));
            color*=1-.3*saturate((p.z+.77)*1.1)*(1-smoothstep(5.7,7,p.z));
            color=lerp(color,float3(.59,.546,.47),smoothstep(8,12,p.z));
        }else if(type==3){
            color=base*(.98+.66*cloud+.51*speckle+.15*sun);
        }else if(type==4){
            float f=pow(1-saturate(dot(n,v)),3);
            color=base*(1.035+.09*cloud+.42*sun)+float3(.14,.105,.036)*f;
        }else if(type==5){
            float2 g=st/.61;
            float k=hash21(floor(g));
            color=base*(.814+.13*k+.29*sun+.16*cloud+.23*speckle);
            if(p.z>.15 && p.z<5.6 && abs(n.x)>.9){
                color*=float3(1.03,.90,.82)*(.7+.3*smoothstep(0,1,abs(p.z-3)));
                if(abs(p.x)>23)color*=.77;
            }
            color*=1-.52*seams(g,.009);
            if(abs(p.x)>24.95 && p.z>.035 && p.z<5.60)
                color*=float3(.28,.33,.37)+.1*sun;
            color*=.79+.21*smoothstep(0,.59,p.y);
            color*=.83+.17*smoothstep(0,.48,5.24-p.y)+.17*step(5.24,p.y);
        }else if(type==7){
            color=base*float3(.97,1.04,1.15)*(1.05+.8*speckle+.67*cloud+.18*sun);
        }else{
            color*=1+.09*cloud+.16*speckle;
            if(p.y<.81 && abs(abs(p.x)-3.98)<.22)
                color*=.66+.20*n.y+.25*sun+.14*dot(n,v);
            if(p.y>4.7 && p.y<5.8 && p.z>.09)color*=.87;
            if(p.y>7.4 && abs(p.x)<10 && p.z>.19)color*=1.33;
            if(p.y<5.4 && p.z>.15 && p.z<5.6 && abs(p.x)<24)color*=.88;
            color*=.74+.26*smoothstep(0,.16,p.y);
            if(p.y<2 && p.z>-9.3 && p.z<5.9)color*=float3(.77,.85,.95);
        }
        color=lerp(color,float3(.776,.824,.872),1-exp2(-max(d-44,0)*.0016));
        return half4(color,1);
    }
    ENDCG
 } }
}
