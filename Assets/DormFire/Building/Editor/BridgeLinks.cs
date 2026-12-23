using System;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Vector3;
using Obj=UnityEngine.Object;

public static partial class CampusBuilder
{
    static void RemoveSection(Transform owner,string name){
        var t=owner.Find(name);
        if(t)Obj.DestroyImmediate(t.gameObject);
    }

    static void BakeLinks(Transform commons)
    {
        if(Distance(commons.position,new(4.20f,0,-20))>.002f)
            throw new InvalidOperationException("Check the position of the common lobby");
        var anchors=GameObject.Find("DormRoomAnchors").transform;
        // The imported lamp base stood in the 20 passage. Keep the lamp on
        // the same kerb, opposite the planting bed, including its collider.
        var lamp=GameObject.Find("NingboTech/07 Street/路灯.208");
        if(lamp){
            var delta=-26.23f-lamp.GetComponent<MeshRenderer>().bounds.center.z;
            if(Mathf.Abs(delta)>1.6f)throw new InvalidOperationException("Recheck lamp at Dorm20");
            lamp.transform.position+=forward*delta;
        }
        foreach(int id in new[]{21,20}){
            int s=id==21?1:-1;
            var wing=GameObject.Find("Dorm"+id).transform;
            var level=wing.Find("1F");
            var door=anchors.Find($"{id}_1F_106");
            if(!door || anchors.Find($"{id}_1F_105") || !level.Find("LinkPassage"))
                throw new InvalidOperationException("Unexpected bridge bay");
            // Remove just the old offset returns. Reuse this building's matching
            // service core at the opposite end; the wet rooms stay exactly put.
            var standard=wing.Find("0F/ServiceReturn");
            if(standard.GetComponent<MeshFilter>().sharedMesh.bounds.max.x>0)
                throw new InvalidOperationException("Service block changed");
            RemoveSection(level,"ServiceReturn");
            var patch=Obj.Instantiate(standard,level,false);
            patch.name="ServiceReturn";
            RemoveSection(level,"LinkPassage");
            float x=door.TransformPoint(PortalOffset,0,0).x;
            Begin(null,$"Bridge{id}_Passage",default,s);
            Passage(x,s);
            Attach(level,"LinkPassage",bridgeFinish);
        }
        RemoveSection(commons,"Water rack");
        Begin(null,"BridgeWater");
        WaterRow();
        Attach(commons,"Water rack",bridgeFinish);
    }
    static void Passage(float x,int hand)
    {
        const float half=1.46f, wall=.155f, near=1.36f, far=20-LinkEnd;
        float run=far-near,mid=-(near+far)*.5f;
        // Clear width is independent of the asymmetry of the 606 rooms.
        // Centre each throat on the actual opposite door, and resolve the
        // remaining offset with short rectangular piers against a level deck.
        float bay=x-.47f*hand;
        B(0xead1b6,bay,-.105f,mid,4.20f,.21f,run,"Link floor",BridgeFloor);
        B(Milk,bay,3.012f,mid,4.191f,.192f,run,"Link roof",CeilingGrid);
        B(0xe1dbd4,bay,3.15f,-9.368f,4.19f,.099f,.998f);
        B(Milk,x,2.843f,-1.351f,2*half,.298f,.262f,"Portal head");
        B(Iron,x,2.905f,-1.198f,.85f,.21f,.047f);
        Sign(28,x,2.902f,-1.17f,.64f,.18f,-1);
        for(int j=0;j<3;j++){
            float z=-2.79f-j*2.685f;
            B(0xa1a3a1,x,2.903f,z,.584f,.027f,.584f);
            Panel(new(x,2.884f,z),right*.549f,forward*.549f,63,Milk,Lamp);
        }
        for(int k=-1;k<=1;k+=2){
            float outer=bay+k*2.10f, edge=x+k*half, width=Mathf.Abs(outer-edge);
            if(width<wall)throw new InvalidOperationException("Too little space for bridge wall");
            float center=(outer+edge)*.5f;
            B(Milk,center,1.60f,-1.355f,width,3.20f,.27f,"Portal");
            B(BaseTile,center,.075f,-1.206f,width,.15f,.028f);
            B(0xfaf9f3,edge+k*wall*.5f,1.6f,mid,wall,3.2f,run,"Link wall");
            B(BaseTile,edge-k*.011f,.077f,mid,.024f,.154f,run);
            B(Milk,edge-k*.034f,1.454f,-1.53f,.068f,2.908f,.233f,"Link pier");
            B(BaseTile,edge-k*.045f,.076f,-1.53f,.091f,.152f,.266f);
            // Enclose both unused pockets before the actual daylit span starts.
            FinishBox(Porphyry,center,1.6f,-9.035f,width,3.2f,1.659f,BrickFace,"Reveal");
            B(Milk,edge-k*.033f,1.60f,-9.045f,.069f,3.2f,1.651f);
            B(BaseTile,edge-k*.076f,.078f,-9.045f,.025f,.156f,1.658f);
            float common=PassageCenter+1.50f*k;
            float strip=Mathf.Abs(edge-common),c=(edge+common)*.5f;
            B(Milk,c,1.575f,-far,strip+.022f,3.15f,.195f,"Bridge return");
            B(BaseTile,c,.079f,-far,strip+.03f,.158f,.224f);
            foreach(float z in new[]{-4.82f,-8.13f}){
                B(Milk,edge-k*.042f,1.457f,z,.09f,2.914f,.237f,"Post");
                B(BaseTile,edge-k*.056f,.075f,z,.116f,.15f,.267f);
            }
            for(int j=0;j<2;j++){
                float z=-3.28f-3.17f*j;
                bool wide=k*hand<0;
                B(0xede7d8,edge-k*.036f,1.526f,z,.067f,1.194f,2.18f);
                B(0x28485b,edge-k*.075f,1.526f,z,.028f,1.113f,2.091f);
                CourtPrint(wide?7:6,new(edge-k*.094f,1.526f,z),forward*(-k*hand*2.044f),up*1.061f);
            }
            if(k*hand>0){
                B(0x192522,edge-k*.03f,.40f,-2.34f,.041f,.192f,.511f);
                CourtPrint(8,new(edge-k*.054f,.403f,-2.34f),back*.475f,up*.154f);
            }
        }
        B(0xdad8ce,x,2.764f,-9.734f,2.91f,.312f,.237f);
        B(0xd2d2ce,x,.003f,-1.405f,2.9f,.006f,.066f);
    }

    static void WaterRow()
    {
        // Keep a straight accessible strip next to the jugs in the 21 span.
        Hit("Stored water",new(13.795f,3.686f,8.44f),new(.526f,.571f,2.59f));
        for(int j=0;j<9;j++)for(int k=0;k<2;k++){
            var p=new Vector3(13.666f+k*.257f,H,7.316f+j*.286f);
            int blue=(j+k)%3==0?0x75a9cb:0x6295bd;
            Tube(p+up*.022f,p+up*.413f,.119f,blue,0,10);
            foreach(float y in new[]{0,.094f,.26f,.36f})
                Tube(p+up*y,p+up*(y+.032f),.127f,0x8bb7cf,0,10);
            Ring(p+up*.415f,right,forward,.119f,0,0x90bbd6,10);
            Tube(p+up*.412f,p+up*.47f,.093f,0x9ec8de,0,10);
            Ring(p+up*.47f,right,forward,.093f,0,0xadcddd,10);
            Tube(p+up*.47f,p+up*.537f,.039f,0xa2cce8,0,8);
            Tube(p+up*.524f,p+up*.57f,.044f,0x3063a2,0,8);
            Ring(p+up*.57f,right,forward,.044f,0,0x4583b7,8);
        }
    }
}
