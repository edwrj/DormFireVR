using System;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Vector3;
using Obj=UnityEngine.Object;

public static partial class CampusBuilder
{
    const int Lagoon=0x227f83, Chalk=0xf2f1ea;
    static void BakeBayFronts()
    {
        var anchors=GameObject.Find("DormRoomAnchors").transform;
        var finish=Finish("BridgeBay");
        finish.mainTexture=mat.mainTexture;
        finish.enableInstancing=true;
        EditorUtility.SetDirty(finish);
        // Reuse two instanced imposter meshes. A resident who goes out onto
        // the balcony still sees the interactive room and its original fittings.
        Mesh NewFront(bool garden){
            // Mesh assets are keyed by their group name. BridgeGarden belongs
            // to the site planting, which is generated after these room bays.
            Begin(null,garden?"BridgeGroundBay":"BridgeTerrace");
            ProxyBay(garden);
            End();
            var mesh=group.GetComponent<MeshFilter>().sharedMesh;
            Obj.DestroyImmediate(group.gameObject);
            return mesh;
        }
        var outdoor=NewFront(false);
        var ground=NewFront(true);
        int barred=0,terraces=0;
        foreach(Transform a in anchors){
            var skin=a.Find("Exterior");
            if(!skin || a.childCount!=1 || skin.localPosition.sqrMagnitude>.0001f)
                throw new InvalidOperationException("Check proxy "+a.name);
            bool garden=a.position.y<.1f && (a.position.z+20)*a.forward.z<0;
            if(garden)barred++;else terraces++;
            skin.GetComponent<MeshFilter>().sharedMesh=garden?ground:outdoor;
            skin.GetComponent<MeshRenderer>().sharedMaterial=finish;
        }
        if(barred!=18 || terraces!=302)throw new InvalidOperationException("Unexpected elevations");
        Debug.Log($"BRIDGE facades {terraces} terraces + {barred} barred court bays");
    }

    static void ProxyBay(bool garden)
    {
        foreach(int k in new[]{-1,1})
            B(Frame,-.47f+k*.535f,1.032f,-.043f,.061f,2.064f,.049f);
        B(Frame,-.47f,2.088f,-.063f,1.12f,.067f,.099f);
        Panel(new(-.47f,2.383f,-.064f),right*1.052f,up*.555f,63,0xdcebee);
        Panel(new(0,1.54f,1.72f),right*4,up*3.34f,63,0x473e34);
        FinishBox(0xe6b4a1,0,1.6f,6.004f,3.74f,3.20f,.13f,BrickFace);
        Sign(16,0,1.63f,6.075f,2.94f,1.79f,-1);
        B(Pine,0,.36f,6.077f,1.048f,.72f,.026f);
        B(0xede5d5,0,-.059f,7.055f,3.82f,.12f,2.17f);
        B(0xd2cbc2,0,3.24f,7.045f,3.84f,.12f,2.01f);
        if(garden){
            // Keep a shaded inset behind the permanent glazing and window
            // guards. Only this infill disappears when the suite is occupied.
            Panel(new(0,1.59f,8.038f),right*3.93f,up*3.21f,63,0x53696c);
            for(int i=0;i<4;i++){
                float x=(i-1.5f)*.729f;
                Panel(new(x,1.122f,8.045f),right*.705f,up*.857f,63,0x719293);
                Panel(new(x,2.077f,8.045f),right*.705f,up*1.014f,63,0x597679);
            }
            return;
        }
        // Match the depth, centre return and X brace on the occupied balcony.
        B(0xd1d8d5,-1.672f,2.286f,6.706f,.366f,.588f,.877f);
        Panel(new(-1.485f,2.286f,6.706f),back*.84f,up*.55f,17);
        foreach(float z in new[]{6.44f,6.97f}){
            B(0x50565b,-1.677f,1.986f,z,.412f,.049f,.035f);
            Rod(new(-1.808f,1.736f,z),new(-1.528f,1.973f,z),.029f,0x50565b);
        }
        foreach(int k in new[]{-1,1})
        {
            FinishBox(0xd6a191,k*1.971f,1.59f,7.036f,.265f,3.2f,2.118f,BrickFace);
            FinishBox(0xd9ac94,k*1.421f,.314f,7.851f,.94f,.628f,.153f,BrickFace);
            B(Chalk,k*1.421f,.625f,7.851f,.94f,.05f,.19f);
            B(Chalk,k*.945f,.198f,8.006f,.145f,.64f,.449f);
            B(Chalk,k*.945f,.54f,8.023f,.161f,.05f,.453f);
            ForeRail(new(k*1.415f,.651f,7.851f),right*.941f,false);
            ForeRail(new(k*.94f,.565f,8.014f),forward*.338f,false);
            ForeRail(new(k*.632f,.565f,8.183f),right*.616f,false);
        }
        B(Chalk,0,.206f,8.182f,1.846f,.664f,.14f);
        B(0xfffef7,0,.54f,8.195f,1.96f,.055f,.194f);
        B(0xc8c3b8,0,-.13f,8.117f,1.959f,.033f,.286f);
        ForeRail(new(0,.565f,8.183f),right*.647f,true);
    }

    static void ForeRail(Vector3 origin,Vector3 span,bool brace){
        float h=1.31f-origin.y;
        B(Lagoon,origin.x,1.31f,origin.z,span.x+.056f,.054f,span.z+.056f);
        if(!brace){
            for(int j=1;j<4;j++)
                B(Lagoon,origin.x,origin.y+h*j/4,origin.z,span.x+.027f,.027f,span.z+.027f);
        }else{
            foreach(int k in new[]{-1,1})Rod(origin-span*.5f*k,origin+span*.5f*k+up*h,.034f,Lagoon);
        }
        if(span.z!=0 || brace)return;
        foreach(float u in new[]{-.5f,.5f}){
            var foot=origin+span*u;
            B(Lagoon,foot.x,foot.y+h/2,foot.z,.049f,h,.049f);
            B(0x206767,foot.x,foot.y+.018f,foot.z,.094f,.036f,.091f);
        }
    }

    static void CourtElevation(Transform wing,int id)
    {
        int s=id==21?1:-1;
        float shift=id==21?3.26f:5.14f;
        RemoveSection(wing,"Court wall");
        Begin(null,$"Bridge{id}_Wall",default,s);
        // The corridor slab and the adjacent bathroom finish stop behind
        // the old brick end. Close the two exposed sides of the projecting bays.
        float west=-18.9f+shift,east=18.9f+shift;
        foreach(float end in new[]{west,east}){
            FinishBox(Porphyry,end,11.70f,-9.332f,.171f,24.24f,.925f,BrickFace,"Party return");
        }
        // Close the visible 70 cm shoulders where a slab formerly ended
        // in open air next to the terminal and the washroom.
        foreach(int k in new[]{-1,1}){
            float edge=k<0?-31.50f:27.30f;
            FinishBox(Porphyry,edge,11.706f,10.22f,.164f,24.288f,.397f,BrickFace);
        }
        for(int floor=0;floor<=6;floor++){
            float y=1.70f+H*floor;
            FinishBox(0xd39e8b,-33.846f,y,-5.21f,.032f,H,7.69f,BrickFace);
            FinishBox(0xd39e8b,-33.846f,y,6.17f,.032f,H,8.41f,BrickFace);
            // Preserve 0F double doors and the upper gallery end windows.
            if(floor>0){
                FinishBox(0xd39e8b,-33.846f,y-1.23f,.30f,.032f,.94f,3.32f,BrickFace);
                FinishBox(0xd39e8b,-33.846f,y+1.46f,.30f,.032f,.48f,3.32f,BrickFace);
            }
        }
        // End the bottom of each gable on the pavement, not at the -0.2 slab.
        B(0x94857c,(west+east)*.5f,-.318f,-9.433f,east-west,.388f,.942f,"Foundation");
        for(int i=0;i<=9;i++){
            float x=west+4.2f*i;
            FinishBox(0xd4a292,x,13.44f,-9.664f,.354f,20.65f,.079f,BrickFace);
            for(int f=1;f<7;f++){
                if(f==1 && (i==7||i==8))continue;
                B(0xb08e81,x,H*f-.089f,-9.69f,.36f,.136f,.076f);
            }
        }
        // The white apron wraps the slab outside the rail. Keep it on the
        // building when a resident enters a room, with no extra walkable step.
        for(int f=1;f<=6;f++)for(int i=0;i<9;i++){
            if(f<=2 && i==7)continue; // passage at 105, roof coping below 205
            float x=west+(i+.5f)*4.2f,y=H*f;
            B(0xe8e9e5,x,y+.137f,-9.914f,1.918f,.764f,.341f);
            B(Chalk,x,y+.544f,-9.937f,1.983f,.065f,.381f);
            B(0xaca6a0,x,y-.247f,-9.939f,1.893f,.026f,.274f);
        }
        // Balcony ends meet the party wall with a real vertical return.
        foreach(float x in new[]{west,east})B(0xb9b1a4,x,23.775f,-9.366f,.279f,.09f,1.118f);
        Attach(wing,"Court wall",bridgeFinish);

        RemoveSection(wing,"Ground windows");
        Begin(null,$"Bridge{id}_Garden",default,s);
        for(int i=0;i<9;i++)
        {
            float x=BayCenter(i+3)+shift;
            GardenBay(x,i);
        }
        Attach(wing,"Ground windows",bridgeFinish);
        RemoveSection(wing,"Ground panes");
        Begin(null,$"Bridge{id}_GardenGlass",default,s);
        for(int i=0;i<9;i++)Panel(new(BayCenter(i+3)+shift,1.633f,-9.849f),right*2.94f,up*1.947f);
        Attach(wing,"Ground panes",entryGlass);
        CourtDetails(wing,id,shift);
    }

    static void GardenBay(float x,int bay)
    {
        const float plane=-9.84f;
        FinishBox(Porphyry,x,.088f,plane,4.2f,1.064f,.104f,BrickFace,"Garden base");
        FinishBox(Porphyry,x,2.958f,plane,4.2f,.63f,.104f,BrickFace,"Garden head");
        foreach(int k in new[]{-1,1})
            FinishBox(Porphyry,x+k*1.791f,1.629f,plane,.618f,2.038f,.104f,BrickFace,"Garden pier");
        B(0xb29689,x,.633f,plane-.046f,3f,.065f,.169f);
        Hit("Garden glass",new(x,1.639f,plane),new(2.98f,2.06f,.105f));
        // A transparent pane is batched separately so the live terrace still looks out.
        for(int j=-2;j<=2;j++)
            B(Pine,x+j*.729f,1.635f,plane-.038f,.056f,1.973f,.063f);
        foreach(float y in new[]{.694f,1.55f,2.196f,2.60f})
            B(Pine,x,y,plane-.043f,2.974f,.056f,.062f);
        Hit("Garden guard",new(x,1.1f,-10.006f),new(2.981f,.92f,.329f));
        const int black=0x30363b;
        foreach(float y in new[]{.694f,1.55f,1.654f,2.589f})
            B(black,x,y,plane-.127f,2.978f,.028f,.026f);
        for(int j=-9;j<=9;j++){
            float u=x+j*.162f;
            Vector3 Bend(int i)=>new(u,.697f+i*.171f,plane-.127f-.205f*Mathf.Sin(i*Mathf.PI/5));
            for(int i=0;i<5;i++)Rod(Bend(i),Bend(i+1),.021f,black);
            Rod(Bend(5),new(u,2.59f,plane-.127f),.018f,black);
            if(j%2==0 && j<9){
                Vector3 c=new(u+.081f,2.035f,plane-.13f);
                foreach(int k in new[]{-1,1})Rod(c+up*.172f+right*k*.08f,c-up*.172f-right*k*.08f,.012f,black);
            }
        }
    }
}
