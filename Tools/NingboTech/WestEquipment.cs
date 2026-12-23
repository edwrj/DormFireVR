using UnityEngine;

// Geometry in the west facade's local coordinates. The plane of the granite
// facing is z=0. Positive z points through the gates towards the campus.
public static partial class WestGate
{
    static void Equipment()
    {
        const string center="中门 · 对开伸缩门", north="北车道 · 收拢门与道闸",
            south="南车道 · 伸缩门与道闸", sideL="北侧门 · 岗位", sideR="南侧门 · 岗位",
            portable="南车道 · 活动隔离架与路锥";
        const string steel="8394A0", dark="2B3640", rubber="171C23";
        const float line=1.1f;

        // Two motor heads meet in the middle. The north lane has its
        // telescopic leaves parked against the inner stone pier.
        Leaf(center,-2.99f,-.29f,line,9);
        Leaf(center, 2.99f, .29f,line,9);
        Motor(center,-.145f,line);
        Motor(center, .145f,line);
        Leaf(north,-3.97f,-4.86f,line,11);
        Motor(north,-5.005f,line);
        Leaf(south,3.96f,9.41f,line,15);
        Motor(south,9.555f,line);
        Leaf(sideL,-23.6f,-19.59f,2,19);
        Motor(sideL,-19.445f,2);
        Leaf(sideR,23.55f,21.65f,2,21);
        Motor(sideR,21.505f,2);

        void Leaf(string g,float x0,float x1,float z,int count)
        {
            for(int i=0;i<=count;i++){
                float x=Mathf.Lerp(x0,x1,(float)i/count);
                // U-shaped hoop on two rubber rollers, capped in brushed metal.
                Box(g,x,1.426f,z,.053f,.14f,.427f,"A6B1B9");
                Box(g,x,1.501f,z,.055f,.013f,.347f,"D4DFE4");
                Box(g,x,.116f,z,.039f,.036f,.472f,steel);
                foreach(int s in new[]{-1,1}){
                    float p=z+s*.215f;
                    Box(g,x,.764f,p,.037f,1.356f,.039f,dark);
                    Box(g,x-.010f,.764f,p+s*.021f,.012f,1.356f,.005f,steel);
                    Box(g,x,1.386f,p,.055f,.128f,.042f,"848F96");
                    Box(g,x,.196f,p,.042f,.153f,.045f,"7C8383");
                    Rod(g,new(x-.021f,.051f,p),new(x+.021f,.051f,p),.051f,rubber,8);
                }
                if(i==count)continue;
                float next=Mathf.Lerp(x0,x1,(i+1f)/count);
                // Stagger the pins and cross-braces on the two scissor planes.
                for(int j=0;j<2;j++){
                    float lo=.267f+j*.444f,hi=lo+.444f;
                    Beam(g,new(x,lo,z-.155f),new(next,hi,z-.155f),.025f,.025f,"B1B5B0");
                    Beam(g,new(x,hi,z-.116f),new(next,lo,z-.116f),.025f,.025f,"73706B");
                    Box(g,(x+next)/2,(hi+lo)/2,z-.141f,.038f,.038f,.092f,dark);
                }
            }
        }

        void Motor(string g,float x,float z)
        {
            Box(g,x,.199f,z,.318f,.202f,.588f,"657B8D");
            Box(g,x,.884f,z,.293f,1.201f,.475f,"60686D");
            Box(g,x,1.471f,z,.309f,.1f,.548f,"9BAEB7");
            foreach(int s in new[]{-1,1}){
                float p=z+s*.24f;
                Box(g,x,1.137f,p,.253f,.273f,.02f,"0C1B22");
                Box(g,x,1.284f,p,.273f,.023f,.028f,dark);
                Box(g,x,.657f,p,.255f,.67f,.02f,"B8B6A7");
                Box(g,x,.1f,p,.321f,.034f,.126f,dark);
                Box(g,x,.327f,p,.289f,.02f,.112f,dark);
                Rod(g,new(x-.139f,.06f,p),new(x+.139f,.06f,p),.061f,rubber);
                for(int i=0;i<6;i++){
                    float y=.382f+.099f*i;
                    for(int f=-1;f<=1;f+=2)
                        Beam(g,new(x,y,p+s*.014f),new(x+f*.126f,y+.083f,p+s*.014f),.047f,.009f,"841525");
                }
            }
        }

        // Stripe spacing follows the rectangular white arm and red tape.
        void Boom(string g,float x,float z,float length,bool raised)
        {
            Box(g,x,.554f,z,.254f,1.108f,.307f,"C07421");
            Box(g,x,.069f,z,.29f,.135f,.356f,"775329");
            Box(g,x,1.111f,z,.263f,.051f,.317f,steel);
            Box(g,x,.554f,z-.157f,.172f,.78f,.01f,"CB7720");
            Rod(g,new(x,.999f,z-.166f),new(x,.999f,z-.211f),.086f,"49575B");
            Vector3 start=new(x,1,z-.246f);
            Vector3 axis=raised?Vector3.up:Vector3.left;
            Box(g,x-.195f,.16f,z,.13f,.29f,.24f,dark);
            Beam(g,start,start+axis*length,.079f,.058f,"C5D0D4");
            for(float u=.18f;u+.18f<length;u+=.529f)
                Beam(g,start+axis*u,start+axis*(u+.18f),.082f,.061f,"A30F27");
        }
        Boom(south,4.83f,-.04f,3.19f,true);
        Boom(north,-5.78f,5.6f,3.24f,false);
        Boom(sideR,21.38f,.18f,3.39f,false);
        Box(sideR,18.45f,.298f,.79f,.382f,.596f,.423f,"EA910D");

        // Traffic indicator and rain hood over the camera in each inbound lane.
        void Signal(string g,float x,float z)
        {
            Rod(g,new(x,0,z),new(x,1.13f,z),.029f,"8C928C");
            Box(g,x,.042f,z,.207f,.084f,.207f,steel);
            Box(g,x,1.127f,z,.285f,.205f,.174f,"606B74");
            Box(g,x,1.117f,z-.091f,.229f,.168f,.015f,dark);
            Rod(g,new(x,1.117f,z-.097f),new(x,1.117f,z-.106f),.057f,"FF1434",14);
            Rod(g,new(x,1.117f,z-.107f),new(x,1.117f,z-.11f),.024f,"FF9070",12);
            Rod(g,new(x,1.23f,z),new(x,1.316f,z),.054f,"A8041E");
            Tube(g,new(x,1.316f,z),new(x,1.34f,z),.054f,.027f,"D32132");
            float u=x-.72f;
            Rod(g,new(u,0,z),new(u,1.257f,z),.025f,steel);
            Box(g,u,1.279f,z,.134f,.123f,.264f,"A4B7C7");
            Box(g,u,1.352f,z-.029f,.16f,.023f,.326f,"BCCEDC");
            Rod(g,new(u,1.27f,z-.129f),new(u,1.27f,z-.166f),.048f,"202F37");
        }
        Signal(south,5.172f,-.773f);
        Signal(sideR,23.289f,.112f);

        // Water-filled barriers. The three slots are true openings.
        void Water(string g,float x,float z,string c)
        {
            Box(g,x,.17f,z,.987f,.285f,.256f,c);
            Box(g,x,.057f,z,1.003f,.066f,.312f,c);
            Box(g,x,.555f,z,.987f,.131f,.187f,c);
            Box(g,x,.622f,z,.987f,.018f,.191f,c);
            for(int j=-3;j<=3;j+=2)
                Box(g,x+j*.143f,.4f,z,.128f,.178f,.187f,c);
            foreach(int s in new[]{-1,1}){
                Box(g,x+s*.341f,.021f,z,.177f,.042f,.28f,c);
                Rod(g,new(x+s*.315f,.63f,z),new(x+s*.315f,.654f,z),.042f,"820D22");
            }
        }
        Water(north,-8.975f,1.4f,"D30D20");
        Water(south,9.05f,.753f,"811027");
        Water(south,4.15f,.474f,"9F0A20");
        Water(south,9.14f,3.08f,"D10419");
        foreach(int s in new[]{-1,1}){
            // Only the end profile beside each jamb is visible from the road.
            Box(center,s*2.904f,.299f,.493f,.138f,.578f,.593f,"8F1627");
            Box(center,s*2.904f,.544f,.493f,.166f,.157f,.639f,"AC1425");
        }
        foreach(float x in new[]{-9.257f,-8.781f}){
            Tube(north,new(x,0,1.062f),new(x,.228f,1.062f),.091f,.124f,x<-9?"959FA4":"232328");
            Rod(north,new(x,.221f,1.062f),new(x,.241f,1.062f),.13f,"2B2B2B");
            for(int j=0;j<7;j++){
                float a=j*2.39996f;
                var end=new Vector3(x+.155f*Mathf.Cos(a),.368f+.058f*j,1.062f+.113f*Mathf.Sin(a));
                Rod(north,new(x,.22f,1.062f),end,.006f,"425130",5);
                Tube(north,end,end+Vector3.up*.047f,.055f,.016f,"697638",6);
            }
        }

        void Cone(string g,float x,float z,bool sun)
        {
            Box(g,x,.01f,z,.342f,.02f,.342f,"472931");
            Box(g,x,.022f,z,.339f,.012f,.339f,sun?"CE5549":"872A2A");
            float[] heights={.028f,.23f,.318f,.408f,.494f,.569f,.592f};
            float Radius(float h)=>.1115f-.145f*h;
            for(int i=0;i<6;i++){
                float a=heights[i],b=heights[i+1];
                var color=i==1||i==3 ? (sun?"D9D9DB":"B7BFC8") :
                    i==5?"EA2A39":i==0?"9F0F25":"CC1429";
                Tube(g,new(x,a,z),new(x,b,z),Radius(a),Radius(b),color,20);
            }
            Rod(g,new(x,.592f,z),new(x,.593f,z),.018f,"710F21");
        }
        Cone(portable,3.657f,-10.72f,true);
        Cone(portable,3.666f,-9.747f,true);
        Cone(portable,3.798f,-3.041f,false);
        Cone(portable,3.88f,-2.173f,false);
        Cone(north,-7.839f,1.846f,false);

        // Portable tubular steel barricade. Joined triangular frames ride on
        // four small casters and carry strips of retroreflective red tape.
        const float rackX=3.663f,near=-8.34f,far=-4.66f;
        void Rail(Vector3 a,Vector3 b,float r,int bands)
        {
            Rod(portable,a,b,r,"ADC7DB",12);
            for(int j=0;j<bands;j++){
                var t=(j+.5f)/bands;
                var half=(bands==1?.128f:.053f)/bands;
                Rod(portable,Vector3.Lerp(a,b,t-half),Vector3.Lerp(a,b,t+half),r+.0018f,"AF0C29",12);
            }
        }
        Rail(new(rackX,1.05f,near-.049f),new(rackX,1.05f,far+.049f),.036f,4);
        for(int s=-1;s<=1;s+=2){
            float x=rackX+s*.309f;
            Rail(new(x,.141f,near-.035f),new(x,.141f,far+.035f),.031f,4);
            for(int j=0;j<=4;j++){
                float z=Mathf.Lerp(near,far,j*.25f);
                Rail(new(x,.141f,z),new(rackX,1.05f,z),j==0||j==4?.036f:.024f,1);
                if(j>0 && j<4)continue;
                Box(portable,x,.092f,z,.064f,.053f,.059f,"798B96");
                Rod(portable,new(x-.015f,.043f,z),new(x+.015f,.043f,z),.043f,"4F606A");
                Rod(portable,new(x-.017f,.043f,z),new(x+.017f,.043f,z),.027f,"A6B3B4");
            }
        }
        foreach(float z in new[]{near,far})
            Rail(new(rackX-.309f,.141f,z),new(rackX+.309f,.141f,z),.032f,1);

        // The two recessed side openings contain guard equipment racks.
        for(int s=-1;s<=1;s+=2){
            string g=s<0?sideL:sideR;
            float x=s*22.828f;
            Box(g,x,1.014f,.967f,1.046f,.139f,.104f,"162932");
            for(int i=0;i<2;i++){
                Box(g,x+(i-.5f)*.937f,.503f,.96f,.031f,1.006f,.089f,"162530");
                Box(g,x,.386f+i*.398f,.96f,.982f,.038f,.092f,"18252C");
            }
            for(int i=0;i<3;i++){
                float u=x+.093f*(i-1);
                Rod(g,new(u,.059f,.776f),new(u+.148f,1.744f,.95f),.015f,i==1?dark:steel);
                for(int j=0;j<8;j++){
                    Vector3 Hook(int k)=>new(u+.148f+.119f*Mathf.Cos(k*Mathf.PI/8),1.872f-.128f*Mathf.Sin(k*Mathf.PI/8),.95f);
                    Rod(g,Hook(j),Hook(j+1),.013f,i==1?dark:steel,6);
                }
            }
        }
        // Convex road mirror on the wall in the south opening.
        Vector3 pivot=new(23.495f,2.106f,2.58f);
        Vector3 face=new Vector3(-.822f,-.145f,-.551f).normalized;
        Rod(sideR,pivot,pivot+.083f*face,.4f,"803B2D",36);
        Tube(sideR,pivot+.083f*face,pivot+.124f*face,.374f,.312f,"ADC1CB",36);
        Tube(sideR,pivot+.124f*face,pivot+.156f*face,.313f,.182f,"788A92",36);
        Tube(sideR,pivot+.156f*face,pivot+.165f*face,.182f,.062f,"53636A",36);
    }
}
