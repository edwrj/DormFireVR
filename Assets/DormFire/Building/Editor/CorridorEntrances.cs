using System;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using static UnityEngine.Vector3;
using Obj=UnityEngine.Object;

// The photographed wing faces +X. Local -Z looks into the courtyard.
// Work only on the Corridor derivative. Keep the source prefab and earlier bakes usable.
public static partial class CampusBuilder
{
    const int Iron=0x273036, Steel=0x58636a, Plaster=0xf8f6ef, Mullion=0x254647;
    const float Street=-.46f;
    static Material entryGlass,entryWall;

    static Material Finish(string name)
    {
        string path=A+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m)AssetDatabase.CreateAsset(m=new Material(Shader.Find("DormFire/"+name)),path);
        return m;
    }

    public static void BakeEntrances()
    {
        if(!Application.isBatchMode || SceneManager.GetActiveScene().name!="DormBuilding_Corridor")
            throw new InvalidOperationException("Bake entrances in an isolated Corridor project");
        mat=AssetDatabase.LoadAssetAtPath<Material>(A+"Campus.mat");
        entryGlass=Finish("EntryGlass");
        entryWall=Finish("EntryWall");
        BridgeMaterials();
        var campus=GameObject.Find("Campus");
        if(!campus && !GameObject.Find("NingboTech/00 Ground"))
            throw new InvalidOperationException("Missing outdoor ground");
        var commons=GameObject.Find("Commons").transform;
        if(!GameObject.Find("Dorm21/6F/WetRooms/Showers") || Mathf.Abs(commons.position.x-4.2f)>.001f)
            throw new InvalidOperationException("Expected aligned WetRooms");
        // Lower the ground, planting and outdoor colliders together. All existing
        // floor elevations, room anchors and the bridge remain in world space.
        if(campus)campus.transform.position=up*(Street+.01f);
        if(PrefabUtility.IsPartOfPrefabInstance(commons))
            PrefabUtility.UnpackPrefabInstance(commons.gameObject,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        void Remove(Transform parent,string name){
            var item=parent.Find(name);
            if(item)Obj.DestroyImmediate(item.gameObject);
        }
        foreach(string name in new[]{"Atrium","Brickwork","Glass","Porch"})Remove(commons,name);
        Begin(null,"EntryAtrium");
        EntryHall();
        Attach(commons,"Atrium",bridgeFinish);
        Begin(null,"EntryPorch");
        Porch();
        Attach(commons,"Porch",bridgeFinish);
        Begin(null,"EntryBrickwork");
        HallMasonry();
        Attach(commons,"Brickwork",entryWall);
        Begin(null,"EntryGlazing");
        HallPanes();
        Attach(commons,"Glass",entryGlass);

        foreach(int id in new[]{21,20})
        {
            int hand=id==21?1:-1;
            var wing=GameObject.Find("Dorm"+id).transform;
            float dx=wing.Find("6F/EastStair").localPosition.x;
            CorridorEnds(wing,id,true);
            for(int f=0;f<=6;f++)
            {
                var level=wing.Find(f+"F");
                Remove(level,"EastStair");
                Begin(null,$"Entry{id}_{f}F_Head",default,hand);
                PhotoHead(f);
                Attach(level,"EastStair");
                group.localPosition=right*dx;
            }
            foreach(string name in new[]{"Gable finish","Stair glass","Street steps"})Remove(wing,name);
            Begin(null,$"Entry{id}_Gable",default,hand);
            EndBrick(id==21);
            Attach(wing,"Gable finish",entryWall);
            group.localPosition=right*dx;
            Begin(null,$"Entry{id}_Steps",default,hand);
            StreetSteps(id==21);
            Attach(wing,"Street steps");
            group.localPosition=right*dx;
            Begin(null,$"Entry{id}_Windows",default,hand);
            for(int f=0;f<7;f++){
                Panel(new(28.10f,f*H+1.7f,-3.79f),forward*4.04f,up*H);
                foreach(int k in new[]{-1,1})
                    Panel(new(27.70f,f*H+1.7f,-3.79f+k*2.02f),right*.80f,up*H);
                if(f>0)Panel(new(27.39f,f*H+1.95f,.30f),forward*2.30f,up*1.80f);
            }
            Attach(wing,"Stair glass",entryGlass);
            group.localPosition=right*dx;
        }
        BakeLinks(commons);
        BakeBayFronts();
        foreach(int id in new[]{21,20})CourtElevation(GameObject.Find("Dorm"+id).transform,id);
        BakeCourt(commons);
        BridgeLight(commons);
        Physics.SyncTransforms();
        CheckBridge();
    }

    static void Attach(Transform parent,string name,Material finish=null)
    {
        if(vertices.Count>=65535)throw new InvalidOperationException(name+" exceeds 16 bit mesh");
        End();
        group.SetParent(parent,false);
        group.name=name;
        if(finish)group.GetComponent<MeshRenderer>().sharedMaterial=finish;
    }

    static void Rod(Vector3 a,Vector3 b,float w,int color)
        =>Box(color,(a+b)/2,new(w,w,Distance(a,b)),Quaternion.LookRotation(b-a,Mathf.Abs((b-a).normalized.y)>.98f?right:up));

    static void PhotoHead(int f)
    {
        const float d=20.22f;
        B(Stone,20.19f,-.1f,-5.21f,2.58f,.2f,7.7f,"Landing",.5f);
        B(Plaster,18.98f,1.7f,-5.21f,.16f,H,7.7f,"Stair wall");
        B(Iron,19.07f,.075f,-5.21f,.024f,.15f,7.7f);
        B(Plaster,24.39f,1.7f,-1.65f,5.82f,H,.26f,"Stair wall");
        // 300 mm reveal. The steel frame sits on the stair side of the plaster.
        B(Plaster,24.25f,1.7f,-1.37f,6.10f,H,.30f,"Jamb");
        B(Plaster,19.07f,1.7f,-1.37f,.34f,H,.30f,"Jamb");
        B(Plaster,d,2.96f,-1.37f,1.96f,.88f,.30f,"Head");
        B(Iron,24.27f,.073f,-1.205f,6.06f,.146f,.03f);
        B(Iron,19.05f,.073f,-1.205f,.30f,.146f,.03f);
        B(Iron,21.47f,.075f,-1.65f,.025f,.15f,.26f);
        foreach(int k in new[]{-1,1}){
            float x=d+k*.935f;
            B(Iron,d+k*.98f,1.26f,-1.493f,.076f,2.52f,.105f);
            B(Steel,x,1.244f,-2.024f,.065f,2.476f,.94f,"Open door");
            B(Iron,x-k*.039f,1.08f,-2.35f,.018f,.20f,.079f);
            B(Alloy,x-k*.077f,1.10f,-2.31f,.038f,.037f,.18f);
            foreach(float y in new[]{.22f,1.22f,2.27f})
                B(Iron,x, y,-1.55f,.074f,.135f,.047f);
            B(Iron,x,2.438f,-1.94f,.092f,.077f,.28f);
            Rod(new(x,2.49f,-1.98f),new(x-k*.26f,2.49f,-1.53f),.017f,Iron);
            foreach(int side in new[]{-1,1}){
                float xx=x+side*.035f;
                Panel(new(xx,2.17f,-2.23f),forward*.31f,up*.145f,63,White);
                Panel(new(xx+side*.002f,2.17f,-2.23f),forward*.295f,up*.128f,63,0xb94839);
                foreach(float y in new[]{2.15f,2.19f})
                    Panel(new(xx+side*.004f,y,-2.23f),forward*.20f,up*.011f,63,White);
            }
        }
        B(Iron,d,2.512f,-1.49f,2.03f,.07f,.105f);
        B(Iron,d,.004f,-1.37f,1.96f,.008f,.31f);
        Sign(33,d,2.76f,-1.208f,.60f,.2f,-1);
        B(Iron,22.52f,1.16f,-1.804f,.43f,.195f,.045f);
        Panel(new(22.52f,1.16f,-1.829f),right*(.404f*mirror),up*.168f,33);
        // The landing faces the ascending walker. Text stays upright after reflection.
        FloorOval(f);
        B(Plaster,20.19f,1.7f,-6.32f,2.58f,H,.16f,"End wall");
        B(Plaster,24.39f,1.7f,-7.45f,5.82f,H,3.22f,"Stair wall");
        B(Iron,20.19f,.075f,-6.228f,2.58f,.15f,.024f);
        B(Iron,21.492f,.075f,-6.04f,.026f,.15f,.4f);
        B(Plaster,27.38f,1.7f,-1.58f,.16f,H,.44f,"Gable");
        B(Plaster,27.38f,1.7f,-7.45f,.16f,H,3.22f,"Gable");
        B(Plaster,20.19f,1.7f,-8.98f,2.58f,H,.16f,"Back wall");
        if(f>0)TwinDoor();
        B(0xe2ded5,21.365f,3.075f,-3.79f,.23f,.25f,4.09f);
        foreach(float z in new[]{-2.84f,-5.54f}){
            Ring(new(20.18f,3.151f,z),right,forward,.21f,0,Alloy);
            Ring(new(20.18f,3.146f,z),right,forward,.187f,0,White);
        }
        if(f<6){
            IronFlight(new(21.48f,0,-4.8f),new(24.88f,1.7f,-4.8f),1);
            IronFlight(new(24.88f,1.7f,-2.8f),new(21.48f,H,-2.8f),-1);
            B(Stone,26.49f,1.6f,-3.79f,3.22f,.20f,4.10f,"Half landing",.5f);
            B(0x303238,27.883f,1.783f,-3.79f,.376f,.166f,4.04f);
            B(0x48494c,27.888f,1.869f,-3.79f,.398f,.022f,4.04f);
            B(0x282931,27.888f,2.116f,-3.79f,.061f,.055f,4.04f);
            for(int j=-13;j<=13;j++)
                B(0x282931,27.888f,2.463f,-3.79f+j*.148f,.032f,.693f,.032f);
            B(0x282931,27.888f,2.824f,-3.79f,.066f,.063f,4.04f,"Window rail");
            Hit("Window guard",new(27.888f,2.343f,-3.79f),new(.06f,.966f,4.04f));
            foreach(int j in new[]{-1,1})
                B(0x282931,27.888f,2.337f,-3.79f+j*1.978f,.065f,.963f,.055f);
            // From the half landing the egress light is on the return wall,
            // beyond the handrail, leaving the leafy view uninterrupted.
            B(Iron,26.974f,2.119f,-5.807f,.536f,.21f,.045f);
            Panel(new(26.974f,2.119f,-5.78f),left*(.401f*mirror),up*.17f,33);
            B(0x10654e,26.758f,2.119f,-5.78f,.116f,.176f,.013f);
            foreach(float k in new[]{1,-1})Rod(new(26.714f,2.119f,-5.767f),new(26.781f,2.119f+k*.041f,-5.767f),.013f,0xc4ffcf);
            Rod(new(26.716f,2.119f,-5.767f),new(26.808f,2.119f,-5.767f),.013f,0xc4ffcf);
            Guard(new(24.88f,1.7f,-3.8f),forward*.26f);
        }
        if(f==0)B(Stone,24.79f,-.1f,-3.8f,6.62f,.20f,4.08f,"Underflight",.5f);
        if(f==6)Guard(new(21.48f,0,-4.8f),forward*1.99f);
        Guard(new(21.48f,0,-3.8f),forward*.26f);
        // Wrap the half landing with a continuous projecting three-sided window.
        Hit("Glass",new(28.10f,1.7f,-3.79f),new(.09f,H,4.1f));
        for(int k=-2;k<=2;k++)B(Mullion,28.10f,1.70f,-3.79f+k*1.01f,.116f,H,.082f);
        foreach(float y in new[]{.02f,1.635f,2.96f}){
            B(Mullion,28.10f,y,-3.79f,.123f,.095f,4.12f);
            foreach(int k in new[]{-1,1})B(Mullion,27.7f,y,-3.79f+k*2.02f,.80f,.095f,.10f);
        }
        foreach(int k in new[]{-1,1}){
            float z=-3.79f+k*2.02f;
            Hit("Glass",new(27.70f,1.70f,z),new(.80f,H,.08f));
            B(Mullion,27.42f,1.70f,z,.12f,H,.10f);
            if(f<6)B(0x282931,26.49f,1.78f,z-k*.045f,3.22f,.16f,.025f);
        }
    }

    static void TwinDoor()
    {
        const float x=20.64f;
        Node("Twin dorm door",group,Flip(new(x,0,-6.240f)));
        B(Iron,x,1.33f,-6.221f,1.102f,2.66f,.045f);
        B(Steel,x,1.054f,-6.185f,.976f,2.08f,.046f);
        B(0x385675,x,2.365f,-6.190f,.976f,.473f,.026f);
        for(int j=-2;j<=2;j++)B(Iron,x+.163f*j,2.365f,-6.168f,.016f,.47f,.021f);
        B(0xdce0da,x,2.111f,-6.175f,.16f,.045f,.016f);
        B(Alloy,x,1.50f,-6.156f,.018f,.018f,.012f);
        B(Iron,x+.42f,.94f,-6.143f,.07f,.23f,.04f);
        Rod(new(x+.422f,.99f,-6.100f),new(x+.30f,.951f,-6.100f),.029f,Alloy);
        B(White,x-.736f,1.33f,-6.218f,.097f,.097f,.044f);
        B(Iron,x-.736f,1.378f,-6.192f,.097f,.019f,.012f);
    }

    static void FloorOval(int f)
    {
        Vector3 p=new(19.07f,2.23f,-3.157f),u=forward*mirror;
        Node("Floor "+f+"F",group,Flip(p));
        Ring(p,u,up*.55f,.218f,0,Alloy,32);
        Ring(p+right*.003f,u,up*.55f,.209f,0,White,32);
        Ring(p+right*.005f,u,up*.55f,.195f,.191f,0x767f79,32);
        // Stroked digits avoid a dark square behind the numeral on the white enamel.
        Vector2[] xy={new(-1,1),new(1,1),new(1,0),new(-1,0),new(-1,-1),new(1,-1)};
        void Line(float x,float y,float a,float b){
            var start=p+right*.009f+u*x+up*y;
            var v=u*(a-x)+up*(b-y);
            Panel(start+v/2,v+v.normalized*.012f,Cross(right,v.normalized)*.016f,63,Iron);
        }
        string[] paths={"0125430","15","012345","0123 254","032 15","103254","1032543"};
        var path=paths[f];
        for(int j=1;j<path.Length;j++){
            if(path[j]==' '||path[j-1]==' ')continue;
            Vector2 a=xy[path[j-1]-'0'],b=xy[path[j]-'0'];
            Line(a.x*.039f-.048f,a.y*.057f,b.x*.039f-.048f,b.y*.057f);
        }
        Line(.035f,-.053f,.035f,.034f);
        Line(.035f,.034f,.094f,.034f);
        Line(.035f,-.005f,.082f,-.005f);
        foreach(int k in new[]{-1,1})Ring(p+right*.007f+u*(k*.163f),u,up,.006f,0,Steel,8);
    }

    static void IronFlight(Vector3 a,Vector3 b,int dir)
    {
        var delta=b-a;
        var q=Quaternion.LookRotation(delta);
        Box(0xe3e1d9,(a+b)/2-q*up*.105f,new(1.84f,.21f,delta.magnitude),q,"Ramp");
        var inside=forward*(dir*.875f);
        for(int j=0;j<10;j++){
            var p=a+delta*(j*.1f);
            var tread=p+right*(dir*.17f)+up*.17f;
            Panel(tread,forward*1.84f,right*.34f,63,0xc8c8c2);
            Panel(p+up*.085f,forward*1.84f,up*.17f,63,0x888e8b);
            foreach(float x in new[]{.036f,.056f})
                Panel(p+right*(dir*x)+up*.172f,forward*1.84f,right*.009f,63,0x737875);
            B(0x555d60,p.x+dir*.17f,p.y+.03f,p.z-dir*.981f,.34f,.28f,.143f);
            var side=p+forward*(dir*.92f);
            Quad(Steel,side,side+up*.17f,side+delta*.1f,side);
        }
        var origin=a+inside;
        Hit("Handrail",origin+delta/2+up*.48f,new(.095f,1.06f,delta.magnitude+.12f),q);
        Rod(origin+up*1.04f,origin+up*1.04f+delta,.079f,0x503c39);
        foreach(float h in new[]{.22f,.97f})Rod(origin+up*h,origin+up*h+delta,.033f,Iron);
        Rod(a-inside*1.073f+up*.22f,b-inside*1.073f+up*.22f,.136f,Iron);
        for(int j=0;j<=4;j++){
            var post=origin+delta*(j/4f);
            Rod(post,post+up*1.04f,.043f,Iron);
            if(j==4)break;
            var mid=post+delta*.125f+up*.595f;
            Ring(mid,right,up,.324f,.293f,Iron,20);
            foreach(int k in new[]{-1,1})
                Rod(mid-right*.402f-up*(.201f*dir+k*.349f),mid+right*.402f+up*(.201f*dir+k*.349f),.022f,Iron);
        }
    }

    static void StreetDoor(float end)
    {
        B(Plaster,end,2.99f,.30f,.16f,.82f,3.32f,"Exit head");
        B(Iron,end,2.565f,.30f,.21f,.07f,2.21f);
        foreach(int k in new[]{-1,1}){
            B(Plaster,end,1.29f,.30f+k*1.37f,.16f,2.58f,.58f,"Exit pier");
            B(Iron,end,1.29f,.30f+k*1.08f,.21f,2.58f,.074f);
            float z=.30f+k*1.021f;
            B(Steel,end-.47f,1.252f,z,1.018f,2.49f,.062f,"Open street leaf");
            foreach(int face in new[]{-1,1}){
                B(Iron,end-.50f,1.72f,z+face*.035f,.241f,.61f,.015f);
                B(0xa3bec2,end-.50f,1.72f,z+face*.044f,.202f,.571f,.007f);
                B(Alloy,end-.84f,1.07f,z+face*.081f,.18f,.037f,.04f);
            }
        }
        B(Stone,end,-.086f,.30f,.23f,.18f,2.12f,"Exit threshold");
    }

    static void StreetSteps(bool laundry)
    {
        Steps(27.46f,.30f,2.20f,.44f,3);
        float pathEnd=laundry?31.74f:29.86f;
        B(0xb8b29e,(pathEnd+28.50f)*.5f,Street-.04f,.30f,pathEnd-28.50f,.08f,2.12f,"Ground",.55f);
        B(0x856e59,27.48f,-.23f,.65f,.039f,.46f,19.44f);
        B(0x66594e,27.78f,-.22f,-3.79f,.82f,.48f,4.18f,"Window base");
        B(Stone,27.81f,.075f,-3.79f,.88f,.14f,4.21f);
        B(0x716967,27.69f,23.79f,-3.79f,1.22f,.24f,4.36f);
        B(Cream,27.68f,23.99f,-3.79f,1.26f,.18f,4.40f);
        if(!laundry)return;
        const float z=-9.02f;
        Node("Laundry door",group,new(27.48f,0,z));
        B(Iron,27.50f,1.12f,z,.078f,2.24f,1.05f,"Laundry door frame");
        B(0x788784,27.545f,1.083f,z,.054f,2.16f,.93f);
        B(Iron,27.602f,1.04f,z-.36f,.072f,.16f,.054f);
        B(Alloy,27.66f,1.04f,z-.30f,.05f,.033f,.18f);
        B(0x968374,27.87f,2.44f,z,1.18f,.148f,1.79f,"Small canopy");
        B(Stone,27.87f,2.53f,z,1.22f,.052f,1.85f);
        Steps(27.46f,z,1.47f,.75f,3);
    }

    static void Steps(float x,float z,float width,float deck,int count)
    {
        B(0x9a9d99,x+deck/2,Street/2,z,deck,-Street,width,"Porch deck",.55f);
        const float run=.34f;
        for(int j=1;j<count;j++){
            float t=Street*j/count;
            float cx=x+deck+run*(j-.5f);
            B(0x636969,cx,(Street+t-.044f)/2,z,run,t-Street-.044f,width);
            B(0xa0a5a5,cx,t-.022f,z,run+.025f,.044f,width+.015f);
        }
        var slope=new Vector3(run*(count-1),Street,0);
        var rot=Quaternion.LookRotation(slope);
        Hit("Approach",new Vector3(x+deck,0,z)+slope*.5f-rot*up*.065f,
            new(width,.13f,slope.magnitude),rot);
    }
}

