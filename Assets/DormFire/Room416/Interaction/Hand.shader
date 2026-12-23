Shader "DormFire/416/Hands"
{
    SubShader {
        Tags { "RenderType"="Opaque" }
        Pass {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct Input {float4 vertex:POSITION; float3 normal:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Output {float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 n:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO};
            float4 _Wrist;
            Output vert(Input v){
                Output o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.n=UnityObjectToWorldNormal(v.normal);
                return o;
            }
            half4 frag(Output i):SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 v=normalize(_WorldSpaceCameraPos-i.world),n=normalize(i.n);
                float d=dot(n,normalize(float3(-.45,.87,.32)));
                float z=dot(_Wrist.xyz,i.world)+_Wrist.w;
                float3 skin=lerp(float3(.90,.52,.33),float3(.79,.36,.24),smoothstep(.094,.165,z));
                float3 knit=lerp(float3(.052,.215,.22),float3(.49,.81,.70),step(abs(z+.013),.002));
                float3 col=lerp(knit,skin,step(-.005,z));
                float rim=pow(1-saturate(dot(n,v)),3);
                return half4(col*(.65+.28*d+.14*smoothstep(.22,.45,d))+
                    float3(.09,.12,.155)*rim+.04*pow(saturate(dot(reflect(-v,n),normalize(float3(.4,.9,.1)))),12),1);
            }
            ENDCG
        }
    }
}
