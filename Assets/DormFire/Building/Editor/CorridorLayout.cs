using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Vector3;
using Obj = UnityEngine.Object;

// Bake an isolated derivative of the AllRooms scene. Both the real streamed
// doors and the empty shells must move together; no runtime position hacks.
public static partial class CampusBuilder
{
    const float PassageCenter = 16.8f;
    const float PortalOffset = -.47f;

    public static void BakeCorridor()
    {
        if(!Application.isBatchMode) throw new InvalidOperationException("Bake in an isolated project");
        var scene=SceneManager.GetActiveScene();
        if(scene.name!="DormBuilding_AllRooms") throw new InvalidOperationException("Start with the original AllRooms scene");
        Transform Root(string s)=>scene.GetRootGameObjects().Single(go=>go.name==s).transform;
        var anchors=Root("DormRoomAnchors");
        var suite=Root(Suite);
        var commons=Root("Commons");
        mat=AssetDatabase.LoadAssetAtPath<Material>(A+"Campus.mat");
        if(!mat || anchors.childCount!=320) throw new InvalidOperationException("Unexpected source");
        Transform Room(int id,int floor,int side,int i)=>anchors.Find($"{id}_{floor}F_{StreamNumber(floor,side,i):000}");
        Vector3 Entry(Transform a)=>a.TransformPoint(PortalOffset,0,0);
        int paired=0;
        float maximumError=0;
        foreach(int id in new[]{21,20})
        {
            var wing=Root("Dorm"+id);
            int hand=id==21?1:-1;
            // The asymmetric 606 opening is offset to the left of each bay.
            // Aim the 603 *door* at 604; yaw flips this offset on the far row.
            float dx=(Entry(Room(id,6,1,12))-Entry(Room(id,6,-1,11))).x;
            if(Mathf.Abs(dx-(4.2f+hand*2*PortalOffset))>.001f)
                throw new InvalidOperationException("Unexpected source geometry");
            for(int f=0;f<=6;f++)
            {
                var level=wing.Find(f+"F");
                var old=level.Find("Even");
                int index=old.GetSiblingIndex();
                var p=old.localPosition;var q=old.localRotation;
                Obj.DestroyImmediate(old.gameObject);
                // Retain a single mid-gallery cabinet between 16 and 18. The
                // other two now live in their own wall recesses beyond 02/28.
                Begin(null,$"Corridor{id}_{f}F_Even");
                foreach(int i in StreamIndices(f,1))
                    StreamPortal(hand*BayCenter(i),StreamNumber(f,1,i),i==5?hand:0,f==6,f==0);
                End();
                group.name="Even";
                group.SetParent(level,false);
                group.SetSiblingIndex(index);
                group.SetLocalPositionAndRotation(p,q);

                level.Find("Odd_Public").localPosition+=right*dx;
                level.Find("WetRooms").localPosition+=right*dx;
                foreach(int i in StreamIndices(f,-1))
                {
                    var odd=Room(id,f,-1,i);
                    var even=Room(id,f,1,i+1);
                    odd.position+=level.TransformVector(right*dx);
                    var gap=Entry(odd)-Entry(even);
                    float error=new Vector2(gap.x,gap.y).magnitude;
                    maximumError=Mathf.Max(error,maximumError);
                    if(error>.001f || Dot(odd.forward,even.forward)>-.999f)
                        throw new InvalidOperationException($"Offset pair {odd.name}/{even.name} {gap}");
                    paired++;
                }
                // The reflected stair keeps its entrance on the occupied side
                // in both buildings; rotating it puts the opening at the window.
                var stair=level.Find("EastStair");
                index=stair.GetSiblingIndex();
                Obj.DestroyImmediate(stair.gameObject);
                Begin(null,$"Corridor{id}_{f}F_Head",default,hand);
                HeadStair(f,true);
                PlainHeadWall(hand);
                End();
                group.name="EastStair";group.SetParent(level,false);
                group.SetSiblingIndex(index);group.localPosition=right*dx;

                Begin(null,$"Corridor{id}_{f}F_Infill",default,hand);
                float x=-27.3f+dx/2;
                B(Wall,x,1.70f,-1.36f,dx,H,.28f,"Service return");
                B(Frame,x,.073f,-1.205f,dx,.146f,.03f);
                B(Red,x,1.70f,-8.98f,dx,H,.16f,"Service facade");
                B(Stone,x,-.1f,-5.2f,dx,.20f,7.7f);
                if(f==1)BridgeReveals(Link+dx);
                End();
                group.SetParent(level,false);group.name="ServiceReturn";
            }
            CorridorEnds(wing,id);
        }
        if(paired!=124)throw new InvalidOperationException("Incomplete pair count "+paired);
        // Keep the original atrium interior, lobby and stair flights together.
        // The bridge now spans the overlap of the two offset 1F link passages.
        commons.position+=right*(PassageCenter-Link);
        ClearLandscaping(Root("Campus"));
        Physics.SyncTransforms();
        CheckRoomShells(anchors,suite.Find("Entry/Door"));
        CheckBridge();
        Debug.Log($"CORRIDOR PAIRS {paired} including 2 legacy 103/104; max centre error {maximumError:F7} m");
    }

    static void PlainHeadWall(int hand)
    {
        // Hide only the former outer landing placard and poster. Reuse the
        // original HeadStair flights, colliders, inside floor sign and exit.
        int removed=0;
        for(int i=faces.Count-6;i>=0;i-=6)
        {
            bool onWall=true;
            for(int j=i;j<i+6;j++)
            {
                var p=vertices[faces[j]];
                if(p.x<21.5f || p.x>24.6f || p.y<.96f || p.y>2.1f ||
                    p.z*hand< -1.218f || p.z*hand> -1.12f){onWall=false;break;}
            }
            if(onWall){faces.RemoveRange(i,6);removed++;}
        }
        if(removed!=15)throw new InvalidOperationException("Unexpected landing plaques "+removed);
        B(Frame,24.27f,.073f,-1.205f,6.06f,.146f,.03f);
        B(Frame,19.05f,.073f,-1.205f,.30f,.146f,.03f);
    }

    static void BridgeReveals(float throat)
    {
        // Keep the common 2.06 m clear passage. Close only the unmatched
        // margins on either side so neither an exterior gap nor a false portal
        // is left at the junction with the bridge.
        foreach(int k in new[]{-1,1})
        {
            // Thin interior finish bridges the brick reveal at the facade;
            // the original plaster return and link wall retain collision.
            B(Wall,throat+k*1.497f,1.6f,-8.98f,.007f,3.195f,.20f);
            B(Frame,throat+k*1.485f,.073f,-5.505f,.03f,.146f,8.57f);
            B(Frame,throat+k*1.80f,.073f,-1.205f,.60f,.146f,.03f);
        }
        float d=throat-PassageCenter;
        int s=d>0?1:-1;
        float width=Mathf.Abs(d);
        float x=PassageCenter+d*.5f;
        B(Wall,x-s*1.50f,1.60f,-9.919f,width,3.2f,.154f,"Bridge reveal");
        B(Frame,x-s*1.50f,.073f,-10.004f,width,.146f,.025f);
        B(Wall,x+s*1.50f,1.6f,-9.909f,width,3.2f,.18f,"Bridge return");
        B(Frame,x+s*1.50f,.073f,-9.808f,width,.146f,.025f);
    }

    static void ClearLandscaping(Transform campus)
    {
        // Campus batches trunks, crowns and buildings into one static mesh.
        // Work on a derived mesh only. Match each trunk top to its collider;
        // move the whole 6-quad trunk + 16-quad crown as one, not just its tip.
        var mf=campus.GetComponent<MeshFilter>();
        const string path=A+"Meshes/CorridorCampus.asset";
        var copy=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!copy)
        {
            copy=Obj.Instantiate(mf.sharedMesh);
            AssetDatabase.CreateAsset(copy,path);
        }
        else EditorUtility.CopySerialized(mf.sharedMesh,copy);
        copy.name="CorridorCampus";
        var v=copy.vertices;
        int moved=0;
        foreach(Transform tr in campus)
        {
            if(tr.name!="Tree")continue;
            Vector3 c=tr.localPosition;
            var shift=zero;
            if(Mathf.Abs(Mathf.Abs(c.x)-33)<.01f && c.z> -50 && c.z<10)
                shift=right*(Mathf.Sign(c.x)*5);
            if(Mathf.Abs(c.x)<=7.1f && (Mathf.Abs(c.z-13)<.01f || Mathf.Abs(c.z+53)<.01f))
                shift=forward*(Mathf.Sign(c.z)*.8f);
            if(shift==zero)continue;
            var top=c+up*(tr.GetComponent<BoxCollider>().size.y*.5f);
            bool found=false;
            for(int i=0;i+88<=v.Length;i+=4)
            {
                if(((v[i]+v[i+2])*.5f-top).sqrMagnitude>.000001f)continue;
                for(int j=i;j<i+88;j++)
                {
                    var d=v[j]-c;
                    if(Mathf.Abs(d.x)>3 || Mathf.Abs(d.z)>3 || v[j].y>8 || v[j].y<-.01f)
                        throw new InvalidOperationException("Unexpected tree batch at "+c);
                    v[j]+=shift;
                }
                tr.localPosition+=shift;
                moved++;found=true;break;
            }
            if(!found)throw new InvalidOperationException("Tree mesh not found: "+c);
        }
        // Every exterior quad, not only tree collider centres. Exclude the
        // continuous ground plate underneath both wings.
        for(int i=0;i<v.Length;i+=4)
        {
            var b=new Bounds(v[i],zero);
            for(int j=1;j<4;j++)b.Encapsulate(v[i+j]);
            var a=b.min;var z=b.max;
            if(z.y<=.02f)continue;
            bool wing=a.x<32.72f && z.x> -34 && ((a.z< -30.15f && z.z> -50.44f) ||
                (a.z<10.44f && z.z> -9.85f));
            bool hall=a.x<34.45f && z.x>15.1f && a.z< -9.85f && z.z> -30.15f && a.y<6.81f;
            if(wing||hall)throw new InvalidOperationException("Campus intrudes at "+b);
        }
        copy.vertices=v;copy.RecalculateBounds();EditorUtility.SetDirty(copy);
        mf.sharedMesh=copy;
        Debug.Log($"CORRIDOR SITE PASS shifted={moved} trees, cleared={v.Length/4} outdoor quads");
    }

    static void CheckBridge()
    {
        // Sweep the actual aligned lane through both corridor-to-atrium joints.
        int supports=0;
        foreach(float x in new[]{PassageCenter-.14f,PassageCenter,PassageCenter+.14f})
        {
            if(Physics.CapsuleCast(new Vector3(x,H+.335f,0),new Vector3(x,H+1.55f,0),
                .28f,back,out var hit,40,1,QueryTriggerInteraction.Ignore))
                throw new InvalidOperationException("Blocked bridge "+PathOf(hit.transform));
            for(int j=0;j<=400;j++)
            {
                if(!Physics.Raycast(new Vector3(x,H+.10f,-j*.1f),down,out hit,.11f,1,QueryTriggerInteraction.Ignore))
                    throw new InvalidOperationException("Missing bridge deck at "+x+" "+j);
                supports++;
            }
        }
        Debug.Log("CORRIDOR BRIDGE PASS 3 clear lanes, floor probes="+supports);
    }
}
