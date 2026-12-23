using UnityEngine;
using UnityEditor;
using static UnityEngine.Vector3;

public static partial class CampusBuilder
{
    static void CourtPrint(int label,Vector3 p,Vector3 across,Vector3 high)
    {
        int start=uv.Count;
        Panel(p,across,high,63,White,Printed);
        for(int i=0;i<4;i++)
            uv[start+i]=new((label%4+(i==1||i==2?.992f:.008f))*.25f,
                1-(label/4+(i<2?.986f:.014f))*.25f,Printed);
    }

    static void CourtDetails(Transform wing,int id,float shift)
    {
        int s=id==21?1:-1;
        RemoveSection(wing,"Alley fittings");
        Begin(null,$"Bridge{id}_Services",default,s);
        // Mirroring a mesh also mirrors local Z. Compensate only text tangents.
        float end=27.46f+shift;
        if(id==20){
            B(0xe9e9df,end+.077f,4.93f,-7.64f,.11f,.68f,1.026f);
            CourtPrint(2,new(end+.140f,4.93f,-7.64f),back*.992f,up*.631f);
            B(0xf6faf7,end+.116f,1.77f,-7.53f,.21f,.70f,1.965f);
            CourtPrint(5,new(end+.228f,1.77f,-7.53f),back*1.923f,up*.658f);
            B(0x98a3a6,18.618f,3.486f,-11.52f,.217f,1.113f,3.131f);
            CourtPrint(1,new(18.739f,3.486f,-11.52f),back*3.109f,up*1.081f);
        }else{
            // Clear the projecting hood in the sightline from the alley mouth.
            const float fascia=3.51f;
            B(0xeeeae3,end+.071f,fascia,-9.01f,.095f,.797f,1.391f);
            CourtPrint(4,new(end+.128f,fascia,-9.01f),forward*1.372f,up*.761f);
        }
        // The closed service spaces beside the head stair have separate
        // windows. Do not cut holes into the working head-stair collision.
        for(int j=0;j<2;j++){
            float x=shift+20.98f+j*3.80f;
            for(int f=0;f<=6;f++)
                ServiceRecess(x,1.365f+H*f,j==0?2.21f:2.593f,1.847f,id==20&&f==0);
        }
        foreach(float x in new[]{shift+19.165f,shift+26.48f})
            Downpipe(x,-9.198f,23.66f);
        foreach(int f in new[]{1,3,5})
            Condenser(shift+22.802f,H*f-.014f,-9.127f,false);
        foreach(int i in new[]{0,2,4,6,8}){
            float x=BayCenter(i+3)+shift-.01f;
            Condenser(x-1.99f,i%4==2?.223f:.556f,-9.909f,true);
        }
        Vent(id==21);
        // Lightweight grille above the jamb, outside the view through the
        // window and outside the bedroom's stepped balcony.
        float g=id==21?16.681f:15.624f;
        for(int i=0;i<8;i++)B(Steel,g+.186f*i,8.257f,-10.094f,.018f,2.16f,.023f);
        foreach(float y in new[]{7.304f,8.246f,9.332f})
            B(Steel,g+.651f,y,-10.094f,1.329f,.025f,.031f);
        foreach(float x in new[]{g,g+1.3f})
            foreach(float y in new[]{7.37f,9.31f})
                B(Steel,x,y,-9.834f,.027f,.027f,.534f);
        // Bearing plates and two full-height stanchions tie the grille
        // to the concrete parapet, below the nearest balcony.
        foreach(float x in new[]{g,g+1.301f}){
            B(Iron,x,7.272f,-10.094f,.094f,.072f,.102f);
            B(Steel,x,8.301f,-10.094f,.032f,2.063f,.034f);
        }
        if(id==21){
            // Fan guard visible through the courtyard-facing end light.
            var c=new Vector3(14.887f,4.986f,-9.788f);
            B(Steel,c.x,c.y,c.z,.063f,1.743f,.063f);
            foreach(float y in new[]{4.161f,5.798f})B(Alloy,14.993f,y,-9.855f,.297f,.056f,.233f);
            Vector3 Pt(int i,float r)=>c+new Vector3(0,-Mathf.Cos(i*Mathf.PI/16),-Mathf.Sin(i*Mathf.PI/16))*r;
            for(int j=0;j<=16;j++){
                Rod(c,Pt(j,.812f),.018f,Alloy);
                if(j<16)Rod(Pt(j,.665f),Pt(j+1,.665f),.018f,Alloy);
            }
        }
        Attach(wing,"Alley fittings",bridgeFinish);
    }
    static void ServiceRecess(float x,float y,float w,float height,bool barred)
    {
        const float z=-9.106f;
        FinishBox(0xba8274,x,y,z-.038f,w+.467f,height+.352f,.164f,BrickFace);
        B(0x423b38,x,y,z-.136f,w+.164f,height+.159f,.026f);
        B(Pine,x,y,z-.157f,w+.061f,height+.056f,.054f);
        for(int i=0;i<4;i++){
            float m=x+(i-1.5f)*w*.25f;
            FinishBox(0x557577,m,y-.142f,z-.19f,w*.25f-.051f,height-.364f,.016f,SoftGlass);
            FinishBox(0x8aa7a6,m,y+height*.5f-.167f,z-.19f,w*.25f-.051f,.251f,.017f,SoftGlass);
            B(0x638685,m+.073f,y-.147f,z-.203f,.021f,height-.372f,.01f);
        }
        foreach(int k in new[]{1,-1}){
            FinishBox(0xce9986,x+k*(w+.231f)*.5f,y,z-.191f,.141f,height+.277f,.171f,BrickFace);
            FinishBox(0xc6917f,x,y+k*(height+.218f)*.5f,z-.191f,w+.46f,.146f,.172f,BrickFace);
        }
        B(0xc2a797,x,y-height*.5f-.052f,z-.225f,w+.258f,.072f,.22f);
        if(barred){
            for(int i=-6;i<=6;i++)
                B(0xabb3b4,x+i*w/13,y,z-.24f,.018f,height,.02f);
            for(int i=-4;i<=4;i++)
                B(0x9ca7a6,x,y+i*.20f,z-.24f,w,.019f,.024f);
        }
        Hit("Service sill",new(x,y,z-.162f),new(w+.45f,height+.35f,.306f));
    }
    static void Downpipe(float x,float z,float height)
    {
        var a=new Vector3(x,-.435f,z);
        Tube(a,new(x,height,z),.053f,0xdad1bf);
        Tube(new(x,height,z),new(x,height,z+.18f),.055f,0xdad1bf);
        foreach(float y in new[]{.22f,2.91f,6.16f,9.61f,13.08f,16.58f,19.36f,22.9f}){
            Tube(new(x,y,z),new(x,y+.073f,z),.067f,0x888783);
            B(0xa29687,x,y+.04f,z+.059f,.152f,.042f,.133f);
        }
    }
    static void Condenser(float x,float y,float z,bool low)
    {
        var c=new Vector3(x,y,z-.22f);
        B(0xe8e9df,c.x,y,c.z,.816f,.587f,.361f,"Outdoor unit");
        var p=c-right*.093f+back*.194f;
        Ring(p,right,up,.248f,0,0x44575e,16);
        Ring(p+back*.003f,right,up,.247f,.226f,0xc1cbc5,16);
        for(int i=-5;i<=5;i++){
            float r=.045f*i;
            B(0x9eacad,p.x,y+r,p.z-.011f,2*Mathf.Sqrt(.055f-r*r),.016f,.015f);
        }
        B(0x638a97,x+.293f,y+.154f,p.z,.15f,.061f,.017f);
        foreach(float k in new[]{-.298f,.298f}){
            B(Iron,x+k,y-.316f,z-.227f,.04f,.045f,.478f);
            Rod(new(x+k,y-.519f,z),new(x+k,y-.33f,z-.392f),.031f,Iron);
        }
        var start=c+right*.396f;
        var bend=new Vector3(x+.554f,y+.137f,z-.058f);
        Tube(start,bend,.026f,0xf1e9d3);
        var end=bend+up*(low?1.10f:.78f);
        Tube(bend,end,.025f,0xe4dfc8);
        Tube(end,end+forward*.198f,.026f,0xe4dfc8);
    }
    static void Vent(bool wing21)
    {
        // Continuous rings around each bend avoid open seams when seen
        // from below. The 20 side returns below the projecting balcony.
        const float y=2.29f,z=-10.288f,r=.315f;
        const int n=14;
        float inlet=wing21?17.61f:19.49f, riser=wing21?14.27f:15.56f, top=wing21?4.249f:2.99f;
        var rim=new Vector3[n];
        bool first=true;
        void Section(Vector3 p,Vector3 u,Vector3 v){
            Vector3 Point(int i){
                float a=i*2*Mathf.PI/n;
                return p+.243f*(u*Mathf.Cos(a)+v*Mathf.Sin(a));
            }
            var start=rim[0];
            for(int i=0;i<n;i++){
                int j=(i+1)%n;
                if(!first)Quad(0x849398,rim[i],j==0?start:rim[j],Point(j),Point(i),63,Metal,
                    .82f+.16f*Mathf.Cos((i+.5f)*4*Mathf.PI/n));
                rim[i]=Point(i);
            }
            first=false;
        }
        Section(new(inlet,y,-9.82f),right,down);
        var b=new Vector3(inlet-r,y,z);
        var c=new Vector3(riser+r,y,z);
        for(int i=0;i<=5;i++){
            var radial=Slerp(right,back,i/5f);
            Section(b+forward*r+radial*r,radial,down);
        }
        for(int i=0;i<=5;i++){
            var radial=Slerp(down,left,i/5f);
            Section(c+up*r+radial*r,back,radial);
        }
        for(int i=0;i<=5;i++){
            var radial=Slerp(back,up,i/5f);
            Section(new Vector3(riser,top-r,z+r)+radial*r,radial,left);
        }
        Section(new(riser,top,-9.79f),up,left);
        for(int j=0;j<=8;j++){
            var p=Lerp(b,c,j/8f);
            Tube(p+right*.014f,p+left*.014f,.252f,0x485b62,0,n);
        }
        foreach(float t in new[]{.21f,.84f}){
            var p=Lerp(b,c,t);
            B(Iron,p.x,p.y-.27f,p.z+.042f,.044f,.034f,.696f);
            Rod(p+down*.274f+back*.233f,p+down*.501f+forward*.306f,.035f,Iron);
        }
    }
}
