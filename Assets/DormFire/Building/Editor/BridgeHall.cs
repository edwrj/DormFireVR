using System;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Vector3;
using Obj=UnityEngine.Object;

public static partial class CampusBuilder
{
    // Commons origin is (4.2, 0, -20). The reference looking from 21 to 20
    // faces -Z. The stairs and the forecourt are on the left (+X).
    const float ShellEdge=6.80f, LinkEnd=10.13f, StairAxis=5.53f;
    const float BayGlass=2.60f, GlassHeight=1.36f, GlassMid=4.98f;
    const float LinkMid=(ShellEdge+LinkEnd)*.5f, LinkRun=LinkEnd-ShellEdge;
    const float SillY=GlassMid-GlassHeight*.5f, LintelY=GlassMid+GlassHeight*.5f;
    const int Porphyry=0xd09d8e, Milk=0xfdfcf7, Pine=0x194f46, BaseTile=0x28282b;
    const int BridgeFloor=20, CeilingGrid=21, Lamp=22, Metal=23, Paving=24, Granite=25,
              SoftGlass=26, BrickFace=27, Printed=28, PorchTile=29, DarkFloor=30;
    static Material bridgeFinish;
    static void BridgeMaterials()
    {
        bridgeFinish=Finish("BridgeFinish");
        bridgeFinish.mainTexture=mat.mainTexture;
        var print=AssetDatabase.LoadAssetAtPath<Texture2D>(A+"BridgeSigns.png");
        if(!print)throw new InvalidOperationException("Court signage atlas missing");
        bridgeFinish.SetTexture("_Print",print);
        bridgeFinish.enableInstancing=true;
        EditorUtility.SetDirty(bridgeFinish);
    }
    static void BridgeHall()
    {
        // Each change of section ends on a wall, never in the stair opening.
        B(0xd5d5d0,16.9f,-.1f,0,11.8f,.2f,13.60f,"Hall",.8f);
        B(0xd5d5d0,24,-.1f,0,2.4f,.2f,14.70f,"Hall",.8f);
        B(Milk,16.9f,6.68f,0,11.80f,.24f,13.60f,"Roof");
        B(Milk,24,6.68f,0,2.4f,.24f,14.7f,"Roof");
        Panel(new(16.9f,6.805f,0),right*11.803f,forward*13.58f,63,0x959996);
        Panel(new(24,6.805f,0),right*2.399f,forward*14.66f,63,0x959996);
        B(0xe9cdb0,12.6f,3.29f,0,3.2f,.22f,2*LinkEnd,"Bridge",BridgeFloor);
        B(0x514943,14.18f,3.235f,0,.10f,.11f,2*ShellEdge);
        B(0xece6de,12.6f,3.065f,0,3.2f,.23f,2*ShellEdge);
        B(Milk,11.075f,1.59f,0,.15f,3.18f,13.6f,"Service wall");
        B(Milk,11.075f,3.85f,0,.15f,.90f,13.6f,"Sill");
        B(Milk,11.075f,6.11f,0,.15f,.90f,13.6f,"Lintel");
        B(BaseTile,11.163f,3.48f,0,.032f,.16f,13.6f);
        B(Milk,11.075f,GlassMid,0,.15f,GlassHeight,.90f,"Wall pier");
        for(int s=-1;s<=1;s+=2)
        {
            // Double-height lobby, largely unbroken exterior side walls.
            B(Milk,16.9f,1.59f,s*6.69f,11.8f,3.18f,.18f,"Side");
            B(Milk,18.5f,4.87f,s*6.69f,8.60f,3.38f,.18f,"Upper");
            B(BaseTile,16.9f,.075f,s*6.587f,11.8f,.15f,.026f);
            B(Milk,22.72f,3.28f,s*6.98f,.16f,6.56f,.74f,"Side return");
            B(Milk,24f,3.28f,s*7.26f,2.4f,6.56f,.18f,"Reveal");
            B(Milk,11.075f,GlassMid,s*3.14f,.15f,GlassHeight,.94f,"Wall pier");
            B(Milk,11.075f,GlassMid,s*6.315f,.15f,GlassHeight,.97f,"Wall pier");
            foreach(float z in new[]{.06f,3.15f,6.37f}){
                B(Milk,11.206f,4.98f,s*z,.124f,3.16f,z==.06f?.12f:.245f,"Column");
                B(BaseTile,11.214f,3.48f,s*z,.145f,.16f,z==.06f?.12f:.268f);
            }
            foreach(float z in new[]{1.56f,4.72f})CrossWindow(11.06f,s*z,2.22f,false);
            B(0xc84739,11.23f,4.46f,s*3.15f,.235f,1.70f,.762f,"Fire cabinet");
            B(0x9caaa9,11.354f,4.46f,s*3.15f,.025f,1.65f,.725f);
            B(0x465455,11.371f,4.57f,s*3.15f,.013f,1.14f,.61f);
            foreach(int j in new[]{-1,1})B(0xbe493f,11.383f,4.43f,s*3.15f+j*.146f,.015f,.82f,.203f);
            CourtPrint(10,new(11.394f,4.76f,s*3.15f),forward*.56f,up*.276f);
            B(Iron,11.395f,4.41f,s*3.15f+.307f,.043f,.21f,.026f);
            BridgeSpan(s);
            LobbyFlight(s);
        }
        RailRun(new(14.135f,H,-4.42f),new(14.135f,H,4.42f),8);
        foreach(float x in new[]{16.10f,19.54f,23.84f}){
            foreach(float z in new[]{-4.46f,-1.46f,1.46f,4.46f})Downlight(x,6.55f,z);
        }
        for(int j=-5;j<=5;j++)
            foreach(float x in new[]{11.86f,13.42f})Downlight(x,6.55f,j*1.852f);
        foreach(float z in new[]{0,6.37f,-6.37f})SuspendedExit(12.62f,z,6.54f);
    }

    static void BridgeSpan(int s)
    {
        float z=LinkMid*s;
        // The occupied storey alone crosses the alley. Both window openings
        // are voids through plaster and masonry, with a single glass collider.
        B(Milk,12.6f,6.67f,z,3.34f,.23f,LinkRun,"Link roof");
        Panel(new(12.6f,6.79f,z),right*3.29f,forward*LinkRun,63,0x929897);
        B(0xe3dfd6,12.6f,3.025f,z,3.38f,.31f,LinkRun,"Soffit");
        foreach(int k in new[]{-1,1})
        {
            float x=12.6f+k*1.57f;
            B(Milk,x,(H+SillY)*.5f,z,.14f,SillY-H,LinkRun,"Sill");
            B(Milk,x,(6.56f+LintelY)*.5f,z,.14f,6.56f-LintelY,LinkRun,"Lintel");
            float jamb=(LinkRun-BayGlass)*.5f;
            foreach(int j in new[]{-1,1}){
                B(Milk,x,GlassMid,z+j*(BayGlass+jamb)*.5f,.14f,GlassHeight,jamb,"Link pier");
                float post=z+j*(LinkRun-.183f)/2;
                B(Milk,x-k*.09f,4.98f,post,.136f,3.16f,.185f,"Link trim");
                B(BaseTile,x-k*.096f,3.477f,post,.16f,.154f,.197f);
            }
            B(BaseTile,x-.083f*k,3.477f,z,.028f,.154f,LinkRun);
            CrossWindow(x+k*.056f,z,BayGlass,true);
            B(0xd6d1c6,12.6f+k*1.53f,2.765f,z,.33f,.21f,LinkRun,"Edge beam");
            B(0xebebe8,12.60f,6.47f,z+k*1.55f,3.18f,.184f,.213f);
        }
        B(0x55585b,12.6f,H+.006f,s*9.991f,2.91f,.012f,.114f);
        // Low utility door with vertical vision lights at street level.
        B(Iron,12.64f,1.025f,6.857f*s,1.63f,2.77f,.047f);
        foreach(int k in new[]{1,-1}){
            float x=12.64f+k*.388f;
            B(0x39454f,x,1.014f,s*6.894f,.758f,2.662f,.042f);
            B(0x19292e,x-.16f*k,1.31f,s*6.919f,.195f,.934f,.014f);
            B(0xc9ebe0,x-.16f*k,1.31f,s*6.930f,.142f,.877f,.012f);
            B(Iron,x,2.243f,s*6.946f,.206f,.086f,.081f);
        }
        B(0x9bafb1,12.81f,.605f,s*6.956f,.218f,.039f,.083f);
        B(0x858584,12.64f,-.379f,s*6.98f,1.73f,.145f,.319f,"Threshold");
        B(Iron,12.69f,2.525f,s*6.96f,.56f,.218f,.224f);
        B(0xf5eedd,12.69f,2.51f,s*7.078f,.497f,.148f,.021f);
        Tube(new(11,2.721f,s*6.887f),new(14.24f,2.721f,s*6.887f),.019f,0x716459);
        Tube(new(11.46f,2.752f,s*6.84f),new(11.46f,2.752f,s*10.02f),.022f,0x716459);
    }

    static void CrossWindow(float x,float z,float w,bool bridge)
    {
        Hit(bridge?"Link glass":"Glass",new(x,GlassMid,z),new(.075f,GlassHeight,w));
        foreach(int k in new[]{-1,1}){
            B(0xe7e5dc,x,GlassMid+k*(GlassHeight*.5f+.002f),z,.36f,.04f,w+.076f);
            B(Pine,x,GlassMid+k*(GlassHeight*.5f-.044f),z,.113f,.069f,w);
            B(Pine,x,GlassMid,z+k*(w*.5f-.027f),.113f,GlassHeight,.054f);
            B(Pine,x,GlassMid,z+k*w*.25f,.11f,GlassHeight-.106f,.054f);
            B(0x255b52,x+.014f*k,GlassMid,z+k*.032f,.063f,GlassHeight-.121f,.058f);
            foreach(int j in new[]{1,-1})
                B(0xc2aa84,x+j*.061f,GlassMid-.12f,z+k*w*.25f,.031f,.118f,.034f);
        }
    }

    static void BridgePanes()
    {
        foreach(int s in new[]{1,-1})
        {
            foreach(float z in new[]{1.56f,4.72f})
                Panel(new(11.06f,GlassMid,s*z),forward*2.22f,up*GlassHeight);
            foreach(int k in new[]{1,-1})
                Panel(new(12.6f+1.626f*k,GlassMid,s*LinkMid),forward*BayGlass,up*GlassHeight);
        }
    }
}

