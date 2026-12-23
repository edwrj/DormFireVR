using UnityEngine;
using static UnityEngine.Vector3;
using static UnityEngine.Mathf;
using System.IO;
using System;

public static partial class WestGate
{
    const string Rail="导流栏 · 方管与反光片",Grass="草坪与沿石",Court="广场 · 拉毛混凝土";
    static void EquipmentColliders(){
        Barrier(0,.75f,1.1f,5.98f,1.5f,.52f);
        Barrier(6.82f,.75f,1.1f,5.78f,1.5f,.51f);
        Barrier(-4.55f,.75f,1.1f,1.2f,1.5f,.58f);
        Barrier(-21.45f,.75f,2,4.3f,1.5f,.52f);
        Barrier(22.47f,.75f,2,2.20f,1.5f,.52f);
        Barrier(-7.41f,.92f,5.35f,3.25f,.19f,.13f);
        Barrier(19.68f,.91f,-.066f,3.43f,.19f,.16f);
        Barrier(3.66f,.53f,-6.5f,.69f,1.06f,3.78f);
        foreach(float z in new[]{-9.75f,-10.72f,-3.04f,-2.17f})Barrier(3.71f,.285f,z,.28f,.57f,.28f);
        Barrier(-8.98f,.37f,1,1.57f,.74f,.65f);
        foreach(int s in new[]{-1,1})Barrier(s*22.82f,.52f,.94f,1.1f,1.04f,.31f);
    }
    static void Fence(Vector3 a,Vector3 b,int count){
        bool along=Abs(a.x-b.x)<.01f;
        float w=Distance(a,b)/count;
        var dir=(b-a).normalized;
        var o=(a+b)/2;
        Barrier(o.x,.345f,o.z,along ? .082f : w*count,.69f,along ? w*count : .082f);
        void Bar(Vector3 p,float y,float width,float height,float thickness,string c)
            =>Box(Rail,p.x,y,p.z,along?thickness:width,height,along?width:thickness,c);
        for(int i=0;i<=count;i++){
            var p=a+i*w*dir;
            Bar(p,.014f,.237f,.028f,.31f,"687583");
            Bar(p,.041f,.178f,.03f,.232f,"9DABAF");
            Bar(p,.076f,.112f,.045f,.158f,"647889");
            Bar(p,.382f,.079f,.63f,.081f,"96A9B7");
            Bar(p,.11f,.083f,.027f,.09f,"785E4D");
            Bar(p,.702f,.081f,.022f,.083f,"CDD7E1");
            Bar(p,.722f,.067f,.018f,.069f,"C5CFD5");
            for(int k=-1;k<=1;k+=2){
                var q=p+(along?right:forward)*k;
                Bar(p+(q-p)*.043f,.388f,.039f,.24f,.007f,"566270");
                Bar(p+(q-p)*.047f,.392f,.029f,.21f,.003f,"CEB366");
                if(i==count)Bar(p+dir*.042f,.43f,.005f,.402f,.063f,"BC8C32");
            }
            if(i==count)continue;
            var mid=p+w*.5f*dir;
            bool shaded=mid.z>-9.45f;
            string color=shaded?"7C97B2":"BDCDDD";
            Bar(mid,.642f,w-.069f,.029f,.041f,color);
            Bar(mid,.625f,w-.069f,.009f,.038f,"5D7282");
            Bar(mid,.124f,w-.069f,.029f,.045f,color);
            int rods=RoundToInt(w/.155f);
            for(int j=1;j<rods;j++)Bar(p+dir*(w*j/rods),.383f,.024f,.495f,.026f,shaded?"6E889A":"9FAFBF");
        }
    }
    static void Forecourt(){
        Box(Court,0,-.023f,-6,64,.046f,36,"D1CACC",2);
        Barrier(0,-.074f,-6,64,.148f,36);
        Fence(new(-3.98f,0,-21.50f),new(-3.98f,0,-3.60f),7);
        Fence(new(3.98f,0,-21.77f),new(3.98f,0,-11.09f),4);
        Fence(new(-3.86f,0,-21.9f),new(3.86f,0,-21.90f),6);
        foreach(int s in new[]{-1,1}){
            float x=s*16.98f;
            Box(Grass,x,.23f,-8.57f,10.64f,.46f,10.78f,"847A78",7);
            Box(Grass,x,.455f,-8.57f,10.67f,.042f,10.811f,"AC9F93",7);
            Box(Grass,x,.486f,-8.57f,10.40f,.041f,10.57f,"789B29",3);
            Barrier(x,.25f,-8.57f,10.67f,.50f,10.811f);
            for(int j=0;j<=10;j++){
                Box(Grass,x,.224f,-13.89f+j*1.063f,10.649f,.451f,.009f,"595454");
                Box(Grass,x-5.275f+j*1.055f,.223f,-8.57f,.008f,.45f,10.797f,"575356");
            }
            Fence(new(s*22.41f,0,-14),new(s*22.41f,0,-3.2f),6);
            Fence(new(s*11.8f,0,-14.12f),new(s*11.8f,0,-21.65f),4);
            if(s<0)Fence(new(s*9.67f,0,-6.42f),new(s*9.67f,0,-.6f),3);
            // Steel-mounted warning boards stand at the ends of the paired railings.
            float u=s*4.14f;
            Box(Rail,u,.43f,-21.48f,.077f,.86f,.094f,"E9BB3D");
            Box(Rail,u,1.087f,-21.48f,.572f,.742f,.038f,"B9C1C3");
            Box(Rail,u,1.087f,-21.453f,.544f,.708f,.023f,"175692");
            var m=Part(Rail);
            void Mark(float f,string color,float z){
                int n=m.p.Count;
                foreach(var d in new[]{new Vector2(-.222f,.122f),new Vector2(.222f,.122f),new Vector2(0,-.219f)})
                    m.Add(new(u+d.x*f,1.251f+d.y*f,z),zero,Ink(color));
                m.Triangle(n,n+1,n+2);
            }
            Mark(1,"BB232D",-21.439f);Mark(.68f,"E6EBEA",-21.436f);
            // Dark hedge under the return canopy, modelled in small overlapping clusters.
            var rng=new System.Random(6521+s);
            float R()=>(float)rng.NextDouble();
            for(int j=0;j<38;j++){
                float q=s*(31.34f+j*.248f),y=1.33f+.062f*R();
                Box(Grass,q,y,1.2f,.35f,2*y,2.9f,"1E4027",3);
                for(int k=0;k<25;k++){
                    var center=new Vector3(q+.25f*R(),.13f+2.38f*R(),-.24f-.127f*R());
                    var l=new Vector3(.041f,.049f*R(),.019f);
                    var v=new Vector3(.043f-.084f*R(),.073f,-.024f);
                    Part(Grass).Face(center-v,center-l,center+v,center+l,Ink(k%2==0?"386036":"274728"),3);
                }
            }
            Barrier(35.85f*s,1.21f,1.19f,9.36f,2.42f,2.9f);
        }
    }
    static Texture2D Concrete(){
        var t=new Texture2D(2,2,TextureFormat.RGB24,false);
        if(!t.LoadImage(File.ReadAllBytes(Path.Combine(Environment.GetEnvironmentVariable("WEST_WORK"),"paving.jpg")))||t.width!=1440)throw new IOException("Paving sample");
        // The strip between joints is uncontaminated by posts and tire stops.
        var tile=new Texture2D(512,768,TextureFormat.RGB24,false);
        tile.SetPixels(t.GetPixels(163,364,512,768));tile.Apply();
        UnityEngine.Object.DestroyImmediate(t);
        return WriteMap("Broom finish",tile,false);
    }
    static Texture2D PavingShade(){
        // Ortho project all foreground geometry along the direction of the sun in 02.
        // 64x32m, 64 texels/m. Independent of the existing 1.15 km campus shadow map.
        const int W=4096,H=2048;
        var shadow=new byte[W*H];
        Vector2 Project(Vector3 p)=>new((32+p.x+.043f*p.y)*64,(22+p.z-.94f*p.y)*64);
        foreach(var pair in parts){
            if(pair.Key==Court)continue;
            var part=pair.Value;
            for(int i=0;i<part.tri.Count;i+=3){
                var a=part.p[part.tri[i]];var b=part.p[part.tri[i+1]];var c=part.p[part.tri[i+2]];
                if(Max(a.y,Max(b.y,c.y))<.023f)continue;
                var p=Project(a);var q=Project(b);var r=Project(c);
                var u=q-p;var v=r-p;
                float det=u.x*v.y-u.y*v.x;if(Abs(det)<.00001f)continue;
                int x0=Max(0,FloorToInt(Min(p.x,Min(q.x,r.x)))),x1=Min(W-1,CeilToInt(Max(p.x,Max(q.x,r.x))));
                int y0=Max(0,FloorToInt(Min(p.y,Min(q.y,r.y)))),y1=Min(H-1,CeilToInt(Max(p.y,Max(q.y,r.y))));
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                    float dx=x+.5f-p.x,dy=y+.5f-p.y;
                    float s=(dx*v.y-dy*v.x)/det,t=(u.x*dy-u.y*dx)/det;
                    if(s>=0 && t>=0 && s+t<=1)shadow[y*W+x]=255;
                }
            }
        }
        var tex=new Texture2D(W,H,TextureFormat.R8,false,true);
        tex.SetPixelData(shadow,0);tex.Apply();return WriteMap("Sun",tex,true);
    }
}
