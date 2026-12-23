using UnityEngine;
using static UnityEngine.Vector3;

public static partial class CampusBuilder
{
    // Coordinates relative to Commons. The bridge is one storey above the road.
    const float Front=25.2f;
    const int Sandstone=0xdbaea1, Earth=0xc99583;
    static void EntryHall()
    {
        BridgeHall();
        foreach(int s in new[]{-1,1}){
            // Two pairs of high windows with ladder lights at their edges.
            foreach(float z in new[]{1.88f,5.50f})HallLight(z*s,4.94f,z<2?3.18f:2.76f,2.18f);
            HallLight(5.50f*s,1.56f,2.76f,2.96f);
            Glazing(new(Front,1.29f,2.435f*s),forward*2.43f,2.58f,2);
            Glazing(new(Front,2.82f,1.825f*s),forward*3.65f,.52f,3);
            B(Iron,Front,1.29f,1.22f*s,.137f,2.58f,.11f,"Door frame");
            // Leaves held open outwards. Keep the centre line free for both rigs.
            float edge=s*1.19f;
            Hit("Glass door",new(Front+.59f,1.275f,edge),new(1.18f,2.55f,.077f));
            foreach(float x in new[]{.032f,1.152f})B(Iron,Front+x,1.275f,edge,.064f,2.55f,.079f);
            foreach(float y in new[]{.045f,2.505f})B(Iron,Front+.59f,y,edge,1.18f,.09f,.079f);
            foreach(int k in new[]{-1,1}){
                B(Iron,Front+.985f,1.12f,edge+k*.099f,.038f,.77f,.04f);
                foreach(float h in new[]{.83f,1.41f})B(Iron,Front+.985f,h,edge+k*.054f,.038f,.04f,.102f);
            }
            B(0xc9ddd8,Front,1.17f,s*2.435f,.024f,.10f,2.41f);
        }
        B(0x41504e,Front-.75f,.004f,0,1.49f,.008f,3.15f);
        AtriumDesk();
    }

    static void HallLight(float z,float y,float w,float h)
    {
        Hit("Glass",new(Front,y,z),new(.09f,h,w));
        foreach(float u in new[]{-.5f,-.286f,0,.286f,.5f})
            B(Mullion,Front,y,z+w*u,.103f,h,.057f);
        foreach(int k in new[]{-1,1}){
            B(Mullion,Front,y+k*(h/2-.031f),z,.107f,.062f,w);
            for(int i=-1;i<=1;i++)
                B(Mullion,Front,y+i*h*.25f,z+k*.393f*w,.097f,.05f,w*.214f);
        }
    }

    static void HallPanes()
    {
        foreach(int s in new[]{-1,1}){
            Panel(new(Front,4.94f,s*1.88f),forward*3.18f,up*2.18f);
            Panel(new(Front,4.94f,s*5.50f),forward*2.76f,up*2.18f);
            Panel(new(Front,1.56f,s*5.50f),forward*2.76f,up*2.96f);
            Panel(new(Front,1.29f,s*2.435f),forward*2.43f,up*2.58f);
            Panel(new(Front,2.82f,s*1.825f),forward*3.65f,up*.52f);
            Panel(new(Front+.59f,1.275f,s*1.19f),right*1.15f,up*2.52f);
        }
        BridgePanes();
        for(int i=-2;i<=2;i++)Panel(new(Front+1.57f,3.54f,1.48f*i),right*3.11f,forward*1.466f);
    }

    static void HallMasonry()
    {
        B(Sandstone,Front,3.456f,0,.28f,.80f,14.73f,"Transom beam");
        B(Sandstone,Front,6.61f,0,.34f,1.17f,14.75f,"Parapet");
        B(0xbfa699,Front+.22f,6.97f,0,.27f,.44f,14.88f);
        B(Sandstone,Front,4.945f,0,.22f,2.22f,.58f,"Centre mullion");
        foreach(int s in new[]{-1,1}){
            B(Sandstone,Front,.04f,s*5.5f,.28f,.10f,2.76f,"Sill");
            B(Sandstone,Front,1.54f,s*3.54f,.22f,3.08f,.24f,"Door reveal");
            foreach(float z in new[]{3.87f,7.13f}){
                B(0xeee6d9,Front+.155f,3.54f,s*z,.72f,7.35f,.504f,"Brick pier");
                B(0xe0dbcd,Front+.549f,3.54f,s*z,.08f,7.36f,.34f);
                B(0xece4d5,Front+.626f,5.35f,s*z,.108f,6.45f,.20f);
            }
        }
        BridgeBrickwork();
    }

    static void EndBrick(bool laundry)
    {
        float back=TailWindowX-.08f-(laundry?3.26f:5.14f);
        B(0x8c7665,(27.46f+back)/2,-.33f,.647f,27.46f-back,.30f,19.42f,"Foundation");
        B(Earth,27.476f,11.9f,6.157f,.032f,23.80f,8.394f);
        B(Earth,27.477f,11.90f,-1.568f,.034f,23.8f,.416f);
        B(Earth,27.477f,11.90f,-7.45f,.034f,23.8f,3.22f);
        B(0xc58f7e,23.18f,11.70f,-9.08f,8.56f,24.26f,.04f);
        if(laundry){
            B(Earth,27.115f,11.70f,-9.45f,.746f,24.30f,.832f,"Corner return");
            B(0xb4877b,26.742f,11.70f,-9.452f,.09f,24.3f,.836f,"Corner");
        }
        for(int f=0;f<=6;f++){
            float y=H*f;
            float w=f==0?2.16f:2.32f;
            foreach(int k in new[]{-1,1})
                B(Earth,27.479f,y+1.7f,.30f+k*(w+3.32f)/4,.037f,H,(3.32f-w)/2);
            float lintel=f==0?2.58f:2.86f;
            B(Earth,27.479f,y+(H+lintel)/2,.30f,.037f,H-lintel,w);
            if(f>0)B(Earth,27.479f,y+.52f,.30f,.037f,1.04f,w);
        }
        B(0x9e6353,27.54f,11.84f,2.025f,.148f,23.96f,.188f);
    }

    static void Porch()
    {
        const float depth=2.2f;
        Steps(Front,-.675f,5.83f,depth,4);
        B(0x9a9d99,Front+depth/2,Street/2,2.915f,depth,-Street,1.35f,"Porch deck",.55f);
        Panel(new(Front+1.14f,.004f,0),right*2.126f,forward*7.12f,63,0xaaaaa9,PorchTile);
        const float z=2.91f;
        var start=new Vector3(Front+depth,0,z);
        var end=start+new Vector3(3.58f,Street,0);
        var q=Quaternion.LookRotation(end-start);
        Box(0x909d9c,(start+end)/2-q*up*.075f,new(1.36f,.15f,Distance(start,end)),q,"Porch ramp");
        foreach(int k in new[]{-1,1}){
            float edge=z+k*.663f;
            Quad(0x707c7d,new(start.x,Street,edge),new(end.x,Street,edge),new(end.x,Street,edge),new(start.x,0,edge));
        }
        var p=start+forward*.64f;
        var b=end+forward*.64f;
        var a=p-right*depth;
        foreach(var span in new[]{(a,p),(p,b)}){
            Rod(span.Item1+up,span.Item2+up,.055f,Alloy);
            Rod(span.Item1+up*.1f,span.Item2+up*.1f,.027f,Alloy);
            int n=Mathf.CeilToInt(Distance(span.Item1,span.Item2)/.17f);
            for(int i=0;i<=n;i++){
                var post=Lerp(span.Item1,span.Item2,(float)i/n);
                Rod(post,post+up,i%6==0?.043f:.022f,Alloy);
            }
            Hit("Ramp guard",(span.Item1+span.Item2)/2+up*.5f,new(.055f,1.03f,Distance(span.Item1,span.Item2)),
                Quaternion.LookRotation(span.Item2-span.Item1));
        }
        for(int i=0;i<=5;i++){
            float u=(i-2.5f)*1.48f;
            B(0x7d8d8c,Front+1.475f,3.315f,u,2.95f,.158f,.09f,"Canopy arm");
            B(0xc2ceca,Front+1.475f,3.386f,u,2.95f,.038f,.152f);
            foreach(float x in new[]{.42f,1.52f,2.68f})
                foreach(int k in new[]{-1,1}){
                    if(i==0&&k<0||i==5&&k>0)continue;
                    var tip=new Vector3(Front+x,3.543f,u+k*.142f);
                    Rod(new(Front+x,3.405f,u),tip,.021f,Iron);
                    B(Iron,tip.x,tip.y,tip.z,.073f,.036f,.073f);
                }
        }
        B(0x758684,Front+2.98f,3.333f,0,.084f,.11f,7.57f);
        B(0x46847f,Front+3.134f,3.54f,0,.021f,.036f,7.4f);
        foreach(int s in new[]{-1,1}){
            B(0xddd8c7,Front+1.64f,-.23f,s*5.49f,3.18f,.46f,3.47f,"Planter");
            B(0xe8e3d8,Front+3.185f,.038f,s*5.49f,.151f,.077f,3.48f);
            B(0xe8e3d8,Front+1.64f,.038f,s*7.159f,3.18f,.077f,.14f);
            if(s<0){
                B(0x959697,Front+1.434f,-.070f,-3.689f,2.841f,.78f,.226f,"Granite cheek");
                B(0xc0c1c2,Front+1.434f,.355f,-3.689f,2.884f,.091f,.274f,null,Granite);
            }
            B(0xeeeade,Front+.156f,1.65f,s*3.515f,.123f,.62f,.311f);
            CourtPrint(9,new(Front+.222f,1.65f,s*3.515f),forward*.309f,up*.589f);
            B(0x394444,Front+.166f,1.237f,s*3.515f,.12f,.083f,.073f);
            B(0xe96351,Front+.235f,1.244f,s*3.515f,.021f,.023f,.032f);
            for(int j=0;j<3;j++){
                var petal=new Vector3(Front+.079f,1.36f+j*.268f,s*(5.25f+j*.356f));
                float radius=j==0?.25f:.137f;
                Ring(petal,forward,up,radius,.015f,0xbe383a,20);
                Ring(petal+right*.004f,forward,up,radius*.81f,radius*.68f,0xe0aa6c,20);
            }
            B(0x6a8654,Front+1.64f,.008f,s*5.49f,2.98f,.044f,3.26f);
            for(int j=0;j<5;j++){
                var pos=new Vector3(Front+(j%2==0?.94f:2.31f),.21f,s*(4.45f+j*.52f));
                float r=j%2==0?.79f:.64f;
                Vector3 Leaf(int n,int h){
                    float l=n*.785398f+h*.32f;
                    return pos+r*((right*Mathf.Cos(l)+forward*Mathf.Sin(l))*(h==2?.48f:h==1?1:.88f)+up*(h==2?.87f:h==1?.31f:-.36f));
                }
                for(int n=0;n<8;n++){
                    for(int h=0;h<2;h++)Quad(h==0?0x3e7259:0x599060,Leaf(n,h),Leaf(n+1,h),Leaf(n+1,h+1),Leaf(n,h+1),63,0,.87f+.07f*(n%3));
                    Quad(0x7ba565,Leaf(n,2),Leaf(n+1,2),pos+up*r,pos+up*r);
                }
            }
        }
    }
}

