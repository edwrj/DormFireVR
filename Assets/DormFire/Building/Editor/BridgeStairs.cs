using UnityEngine;
using static UnityEngine.Vector3;

public static partial class CampusBuilder
{
    static void LobbyFlight(int s)
    {
        const float turn=21.23f, lower=2.43f, finish=4.45f;
        float landing=StairAxis*s;
        var corner=new Vector3(turn,.85f,landing);
        var top=new Vector3(14.20f,H,landing);
        Flight(new(turn,0,s*lower),new(turn,.85f,s*finish),2.16f,5,true);
        B(0xc9c7c2,turn,.75f,landing,2.16f,.20f,2.16f,"Corner",.54f);
        Flight(corner-right*1.08f,top,2.16f,15,true);
        RailRun(corner-right*1.06f+forward*(s*1.035f),corner+right*1.04f+forward*(s*1.035f),2);
        RailRun(corner+right*1.04f-forward*(s*1.04f),corner+right*1.04f+forward*(s*1.035f),2);
        // Close the two sides of the lower flight, keeping the upper turn free.
        B(0xbee3dc,turn,.325f,landing,2.12f,.65f,2.12f,"Plinth");
        B(0xbee3dc,turn,.174f,s*4.065f,2.12f,.348f,.776f,"Support");
        B(0xb6ded8,18.645f,.318f,landing,3.01f,.636f,2.097f,"Support");
        B(0xb6ded8,17.55f,1.07f,landing,.82f,.875f,2.097f,"Support");
        B(0xb6ded8,17.17f,.974f,landing,.07f,1.948f,2.104f,"Under stair");
        foreach(int face in new[]{-1,1}){
            float z=landing+face*1.058f;
            Quad(0xc6e4e0,new(17.13f,0,z),new(20.16f,0,z),new(20.16f,.66f,z),new(17.13f,1.96f,z));
            float x=turn+face*1.073f;
            Quad(0xc6e4e0,new(x,0,s*lower),new(x,0,s*finish),new(x,.69f,s*finish),new(x,0,s*lower));
        }
        // Retain both vending machines beside, not in front of, the flights.
        B(0xf8f5ee,19.22f,1.01f,s*3.86f,1.37f,2.02f,.92f,"Vending");
        B(0x2e4853,19.22f,1.25f,s*3.388f,1.22f,1.32f,.04f);
        B(Frame,19.22f,.32f,s*3.39f,.76f,.23f,.04f);
        for(int j=0;j<4;j++)for(int k=-3;k<=3;k++)
            B(new[]{Jade,Red,Cream,Stone}[(j+k+4)%4],19.22f+k*.16f,.84f+j*.28f,s*3.362f,.11f,.20f,.03f);
        foreach(float x in new[]{15.2f,23.7f}){
            float z=s*(x<20?3.43f:4.86f);
            B(0xb1e1db,x,3.28f,z,.75f,6.56f,.75f);
            B(0x30403d,x,.10f,z,.8f,.2f,.8f);
            Hit("Column",new(x,3.28f,z),new(.8f,6.56f,.8f));
            B(0xdfefea,x,6.47f,z,.84f,.18f,.84f);
        }
        B(0xbde2dc,15.07f,1.307f,landing,.58f,2.614f,1.92f,"Support");
        B(BaseTile,15.07f,.083f,landing,.61f,.166f,1.96f);
    }

    static void RailRun(Vector3 a,Vector3 b,int n)
    {
        var u=(b-a).normalized;
        var q=Quaternion.LookRotation(u);
        float len=Distance(a,b);
        Hit("Guard",(a+b)/2+up*.55f,new(.105f,1.1f,len+.045f),q);
        if(a.y>3)Box(BaseTile,(a+b)/2+up*.093f,new(.195f,.186f,len+.05f),q);
        foreach(float y in new[]{.254f,1.018f,1.104f})
            Box(y>1.06f?0x39343a:Iron,(a+b)/2+up*y,new(y>1.06f?.078f:.036f,y>1.06f?.055f:.031f,len+.045f),q);
        for(int j=0;j<=n;j++){
            var p=Lerp(a,b,(float)j/n);
            B(Iron,p.x,p.y+.55f,p.z,.046f,1.10f,.046f);
            if(j==n)break;
            var c=p+u*(len/(2*n));
            foreach(int k in new[]{-1,1}){
                var v=c+u*(k*len*.304f/n);
                Rod(v+up*.258f,v+up*1.015f,.027f,Iron);
                Vector3 Arch(int i)=>c+u*(len/n*(i*.125f-.5f))+up*(.635f+k*(.288f+.103f*Mathf.Pow((i-4)*.25f,2)));
                for(int i=0;i<8;i++)Rod(Arch(i),Arch(i+1),.021f,Iron);
            }
            Rod(c+up*.34f,c+up*.93f,.022f,Iron);
            Ring(c+up*.635f,u,up,.056f,.041f,0x675d51,10);
        }
    }

    static void Downlight(float x,float y,float z){
        var p=new Vector3(x,y,z);
        Ring(p,right,forward,.089f,0,0xa7aeac);
        Ring(p+down*.003f,right,forward,.074f,0,Milk,16,Lamp);
    }
    static void SuspendedExit(float x,float z,float ceiling)
    {
        float y=ceiling-.26f;
        foreach(float k in new[]{-.176f,.176f})B(Iron,x+k,y+.179f,z,.009f,.202f,.009f);
        B(0x202d2a,x,y,z,.458f,.198f,.054f);
        foreach(int k in new[]{-1,1})CourtPrint(8,new(x,y,z-k*.029f),right*(k*.425f),up*.166f);
    }

    static void BridgeBrickwork()
    {
        B(0x978478,16.9f,-.32f,0,11.8f,.33f,13.6f,"Foundation");
        B(0x978478,24,-.32f,0,2.4f,.33f,14.70f,"Foundation");
        B(Porphyry,11.0f,1.30f,0,.06f,3.28f,13.6f);
        B(Porphyry,11.0f,3.61f,0,.06f,1.38f,13.6f);
        B(Porphyry,11.0f,6.305f,0,.06f,1.29f,13.6f);
        B(Porphyry,11.0f,GlassMid,0,.06f,GlassHeight,.90f);
        foreach(int s in new[]{-1,1}){
            B(Porphyry,11,GlassMid,s*3.14f,.06f,GlassHeight,.94f);
            B(Porphyry,11,GlassMid,s*6.315f,.06f,GlassHeight,.97f);
            B(Porphyry,24.02f,3.16f,s*7.375f,2.58f,7.24f,.05f);
            B(Porphyry,22.647f,3.17f,s*7.049f,.06f,7.22f,.672f);
            B(Porphyry,16.9f,1.201f,s*6.806f,11.80f,3.294f,.052f);
            B(Porphyry,18.54f,4.874f,s*6.806f,8.61f,4.10f,.052f);
            B(Porphyry,24,6.85f,s*7.30f,2.47f,.33f,.19f);
            B(Porphyry,18.56f,6.89f,s*6.735f,8.50f,.25f,.18f);
            B(0xbdb5a7,18.52f,7.014f,s*6.735f,8.44f,.048f,.222f);
            // The roof slab ends below the attic cap, with a coping over the step.
            B(0xbeb7ad,22.691f,6.901f,s*7.025f,.158f,.241f,.685f);
            // A shallow concrete shade over each pair of high lights.
            B(0xaeaca3,Front+.435f,6.343f,5.50f*s,1.02f,.099f,2.927f);
            foreach(int k in new[]{1,-1}){
                float x=12.6f+k*1.664f;
                float z=s*LinkMid;
                const float bottom=2.653f, top=7.24f;
                B(Porphyry,x,(SillY+bottom)/2,z,.112f,SillY-bottom,LinkRun+.032f);
                B(Porphyry,x,(top+LintelY)/2,z,.112f,top-LintelY,LinkRun+.032f);
                float w=(LinkRun-BayGlass)*.5f;
                foreach(int j in new[]{-1,1})
                    B(Porphyry,x,GlassMid,z+j*(BayGlass+w)*.5f,.112f,GlassHeight,w+.005f);
                B(0xbab2a8,x,top+.008f,z,.15f,.052f,LinkRun+.064f);
            }
            B(Porphyry,12.6f,7.004f,s*10.085f,3.31f,.466f,.12f);
            B(0xbab2a8,12.6f,7.248f,s*10.085f,3.31f,.052f,.15f);
        }
        B(0xaeaca3,Front+.42f,6.343f,0,1.03f,.099f,7.36f);
    }
}
