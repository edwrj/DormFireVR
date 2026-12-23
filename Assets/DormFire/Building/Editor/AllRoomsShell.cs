using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Vector3;
using Obj = UnityEngine.Object;

// Call on the opened Building606-Key scene, before attaching the streamer.
// Do not save over the 606 source. The caller owns the destination scene.
public static class AllRoomsShell
{
    public static void Bake() => CampusBuilder.BakeRoomShells();
}

public static partial class CampusBuilder
{
    // Relative to the finished entrance in 606. The asymmetric reveal belongs
    // to the building; the moving door and the inner lining belong to the room.
    static void StreamPortal(float x, int number, int cabinetSide, bool top, bool ground)
    {
        float center=x-.47f;
        const float opening=.56f;
        foreach (int k in new[]{-1,1})
        {
            float edge=x+k*2.10f, jamb=center+k*opening;
            float width=Mathf.Abs(edge-jamb), mid=(edge+jamb)*.5f;
            void Reveal(float a,float b)
            {
                B(Wall,(a+b)*.5f,1.60f,-.224f,Mathf.Abs(a-b),3.2f,.192f,"Reveal");
                B(Frame,(a+b)*.5f,.073f,-.335f,Mathf.Abs(a-b),.146f,.03f);
            }
            if(k==cabinetSide)
            {
                // Keep the three existing service cabinets per level. The
                // hand of the offset entry changes on the opposite facade.
                float cx=x+k*(k<0?1.562f:1.34f);
                Reveal(edge,cx+k*.405f);
                Reveal(jamb,cx-k*.405f);
                B(Wall,cx,.126f,-.224f,.81f,.252f,.192f,"Plinth");
                B(Frame,cx,.073f,-.335f,.81f,.146f,.03f);
                B(Wall,cx,2.58f,-.224f,.81f,1.24f,.192f,"Head");
                // Cabinet() was authored at row z=1.54. The shared atlas and
                // geometry stay intact; the back plate sits within this wall.
                int from=vertices.Count, first=group.childCount;
                Cabinet(cx);
                for(int i=from;i<vertices.Count;i++)
                {
                    var p=vertices[i];
                    p.z=Mathf.Min(p.z-1.54f,-.012f);
                    vertices[i]=p;
                }
                for(int i=first;i<group.childCount;i++)
                    group.GetChild(i).localPosition-=forward*1.54f;
            }
            else Reveal(edge,jamb);

            B(Frame,center+k*.536f,1.353f,-.116f,.057f,2.706f,.10f);
            // Fill the 260 mm construction joint between 606 modules (4.2 m
            // pitch). The finished side walls stay with the detailed room.
            B(0xb65f4d,x+k*2.030f,1.60f,3.972f,.14f,3.2f,8.207f,"Party wall");
        }

        B(Wall,center,2.95f,-.224f,1.12f,.50f,.192f,"Head");
        B(Frame,center,2.104f,-.137f,1.10f,.11f,.105f);
        B(Frame,center,2.677f,-.124f,1.10f,.063f,.094f);
        for(int j=-2;j<=2;j++)B(Frame,center+j*.174f,2.4f,-.124f,.019f,.48f,.026f);
        Number(number,center,2.104f,-.214f,1);
        // The gallery edge is -180 mm, the active room floor starts at
        // -24 mm. A flush bridge, not a step or the original dummy door.
        B(Stone,x,-.10f,-.100f,4.2f,.20f,.16f);
        Hit("Threshold",new(x,-.10f,-.100f),new(4.2f,.20f,.17f));
        B(Frame,center,.002f,-.098f,1.075f,.004f,.164f);
        // Continuous structural slab. Its backup collision top is 2 cm below
        // the finish, never floating above the room or doubling its floor.
        B(0xe4d5bc,x,-.16f,4.087f,4.2f,.08f,8.235f);
        Hit("Slab",new(x,-.110f,4.112f),new(4.2f,.18f,8.302f));
        if(ground) Hit("Garden parapet",new(x,.259f,8.27f),new(4.20f,.52f,.042f));
        if(top) B(Stone,x,3.30f,7.998f,4.2f,.194f,.625f);
    }

    // One lightweight, instanced exterior for far rooms. The stepped central
    // rail, piers and fan line up with the detailed terrace, not the old 7.56 m
    // painted facade. The entire proxy is hidden before showing a live room.
    static GameObject StreamExterior()
    {
        Begin(null,"StreamExterior");
        B(0xffeac8,0,1.6f,6.004f,3.74f,3.20f,.13f);
        Sign(16,0,1.63f,6.075f,2.94f,1.79f,-1);
        B(Deep,0,.36f,6.077f,1.048f,.72f,.026f);
        B(0xf8e2c5,0,-.059f,7.055f,3.82f,.12f,2.17f);
        B(0xffecd6,0,3.24f,7.045f,3.84f,.12f,2.01f);
        B(0xd5dcdb,-1.672f,2.286f,6.706f,.366f,.588f,.877f);
        Panel(new(-1.485f,2.286f,6.706f),back*.84f,up*.55f,17);
        foreach(int k in new[]{-1,1})
        {
            B(0xe5b780,k*1.931f,1.59f,7.036f,.142f,3.2f,2.08f);
            B(0xf5d4a0,k*1.421f,.314f,7.851f,.94f,.628f,.153f);
            B(Cream,k*1.421f,.625f,7.851f,.94f,.05f,.19f);
            Panel(new(k*1.421f,.99f,7.851f),right*.94f,up*.67f,15);
            B(0x135c55,k*1.421f,1.306f,7.851f,.94f,.05f,.055f);
            B(0xf3d6aa,k*.945f,.265f,8.006f,.145f,.53f,.449f);
            Panel(new(k*.945f,.926f,8.008f),forward*.39f,up*.77f,15);
        }
        B(0xf7d8a3,0,.205f,8.182f,1.812f,.65f,.127f);
        B(Cream,0,.54f,8.182f,1.84f,.043f,.17f);
        Panel(new(0,.926f,8.183f),right*1.90f,up*.77f,15);
        B(0x135c55,0,1.306f,8.183f,1.93f,.051f,.055f);
        // Continue the fixed stop up to the back of the leaf. Without this
        // return, grazing views through a closed proxy see the party-wall paint
        // in the last four centimetres of the absent detailed room frame.
        foreach(int k in new[]{-1,1})
            B(Frame,-.47f+k*.535f,1.032f,-.043f,.061f,2.064f,.049f);
        B(Frame,-.47f,2.088f,-.063f,1.12f,.067f,.099f);
        // Opaque transom tint and a subtle recess behind a far open doorway;
        // there is no collision here and no second leaf when the door swings.
        Panel(new(-.47f,2.383f,-.064f),right*1.052f,up*.555f,63,0xdcebee);
        Panel(new(0,1.54f,1.72f),right*4.0f,up*3.34f,63,0x473e34);
        End();
        const string path=A+"Meshes/StreamExterior.mat";
        var instanced=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!instanced)
        {
            instanced=new Material(mat){name="StreamExterior",enableInstancing=true};
            AssetDatabase.CreateAsset(instanced,path);
        }
        group.GetComponent<MeshRenderer>().sharedMaterial=instanced;
        return group.gameObject;
    }

    // The two link passages have a short roof nib directly under room 205.
    // Recess its upper face so it cannot fight the new balcony tile.
    static void StreamLink(Transform wing,int building)
    {
        var wet=wing.Find("1F/WetRooms");
        var roof=wet.Find("Link roof").GetComponent<BoxCollider>();
        var filter=wet.GetComponent<MeshFilter>();
        string path=A+"Meshes/Stream"+building+"_Link.asset";
        if(AssetDatabase.GetAssetPath(filter.sharedMesh)==path)return;
        var local=roof.transform.localPosition;
        var half=roof.size*.5f;
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!mesh)
        {
            mesh=Obj.Instantiate(filter.sharedMesh);
            AssetDatabase.CreateAsset(mesh,path);
        }
        else EditorUtility.CopySerialized(filter.sharedMesh,mesh);
        var points=mesh.vertices;
        int trim=0;
        // Bay(passage) emits six wall boxes, then the deck and this cap.
        // Inspect this block only: adjacent reveals share some corner positions.
        for(int i=7*24;i<8*24;i++)
        {
            var offset=points[i]-local;
            if(Mathf.Abs(Mathf.Abs(offset.x)-half.x)>.001f ||
               Mathf.Abs(Mathf.Abs(offset.y)-half.y)>.001f ||
               Mathf.Abs(Mathf.Abs(offset.z)-half.z)>.001f)continue;
            points[i].y-=offset.y>0?.046f:.012f;
            trim++;
        }
        if(trim!=24)throw new InvalidOperationException("Unexpected link roof "+trim);
        mesh.vertices=points;
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        filter.sharedMesh=mesh;
        roof.transform.localPosition-=up*.029f;
        roof.size-=up*.034f;
    }

    static IEnumerable<int> StreamIndices(int floor,int side)
    {
        // Preserve the authored stair, laundry and first-storey bridge voids.
        for(int i=0;i<14;i++)
            if(side==1 || (i>=3 && i<=11 && (floor!=1 || i!=10)))yield return i;
    }
    static int StreamNumber(int floor,int side,int i)=>floor*100+(side==1?28:25)-2*i;

    public static void BakeRoomShells()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Bake in the isolated project only");
        var scene=SceneManager.GetActiveScene();
        Transform Root(string name)=>scene.GetRootGameObjects().SingleOrDefault(o=>o.name==name)?.transform;
        var source=Root(Suite);
        if(!source || !source.Find("Entry/Door/Outside"))throw new InvalidOperationException("Open the 606 key scene first");
        mat=AssetDatabase.LoadAssetAtPath<Material>(A+"Campus.mat");
        if(!mat) throw new InvalidOperationException("Missing Campus.mat");
        var anchors=Root("DormRoomAnchors");
        bool rebake=anchors && anchors.childCount==320;
        if(!anchors)anchors=Node("DormRoomAnchors",null);
        else if(!rebake)throw new InvalidOperationException("Unexpected room-anchor hierarchy");
        if(rebake)for(int i=anchors.childCount-1;i>=0;i--)Obj.DestroyImmediate(anchors.GetChild(i).gameObject);
        var template=StreamExterior();
        var ids=new HashSet<string>();
        foreach(int building in new[]{21,20})
        {
            var wing=Root("Dorm"+building);
            if(!wing)throw new InvalidOperationException("Missing Dorm"+building);
            // Keep both original source prefabs and all their generated meshes
            // untouched. Only the destination scene gets the new openings.
            if(PrefabUtility.IsAnyPrefabInstanceRoot(wing.gameObject))
                PrefabUtility.UnpackPrefabInstance(wing.gameObject,PrefabUnpackMode.OutermostRoot,InteractionMode.AutomatedAction);
            StreamLink(wing,building);
            int hand=building==21?1:-1;
            for(int f=0;f<=6;f++)
            foreach(int side in new[]{1,-1})
            {
                var level=wing.Find(f+"F");
                string row=side==1?"Even":"Odd_Public";
                var old=level.Find(row);
                int order=old.GetSiblingIndex();
                var indices=StreamIndices(f,side).ToArray();
                if(!rebake)
                {
                    var hinges=old.Cast<Transform>().Where(c=>c.name.StartsWith("Hinge_",StringComparison.Ordinal))
                        .Select(c=>int.Parse(c.name.Substring(6))).ToHashSet();
                    if(building==21 && f==6 && side==1)hinges.Add(606);
                    if(!hinges.SetEquals(indices.Select(i=>StreamNumber(f,side,i))))
                        throw new InvalidOperationException("Source bay layout changed at "+building+"/"+f+"/"+row);
                }
                Obj.DestroyImmediate(old.gameObject);
                int facing=side*hand;
                var rotation=facing<0?new Quaternion(0,1,0,0):Quaternion.identity;
                var origin=forward*(facing*(side==1?2.14f:1.54f));
                Begin(null,"Stream"+building+"_"+f+"F_"+row);
                foreach(int i in indices)
                {
                    float x=BayCenter(i);
                    int number=StreamNumber(f,side,i);
                    string name=$"{building}_{f}F_{number:000}";
                    if(!ids.Add(name))throw new InvalidOperationException("Duplicate room "+name);
                    var anchor=Node(name,anchors);
                    anchor.SetPositionAndRotation(level.TransformPoint(origin+right*x),level.rotation*rotation);
                    var skin=Obj.Instantiate(template,anchor,false);
                    skin.name="Exterior";
                    if(name==Suite)
                    {
                        if((source.position-anchor.position).sqrMagnitude>1e-7f ||
                            Quaternion.Angle(source.rotation,anchor.rotation)>.01f)throw new InvalidOperationException("606 mismatch");
                        anchor.gameObject.SetActive(false);
                    }
                    int cabinet=side==1?(i==0||i==8?1:i==13?-1:0):0;
                    StreamPortal(facing*x,number,cabinet*facing,f==6,f==0);
                }
                End();
                group.name=row;
                group.SetParent(level,false);
                group.SetSiblingIndex(order);
                group.SetLocalPositionAndRotation(origin,rotation);
            }
        }
        Obj.DestroyImmediate(template);
        if(ids.Count!=320)throw new InvalidOperationException("Unexpected room count: "+ids.Count);
        Physics.SyncTransforms();
        CheckRoomShells(anchors,source.Find("Entry/Door"));
        AssetDatabase.SaveAssets();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
    }

    static void CheckRoomShells(Transform anchors,Transform realLeaf)
    {
        int apertures=0, bearings=0;
        var hits=new RaycastHit[32];
        foreach(Transform bay in anchors)
        {
            Vector3 Point(float x,float y,float z)=>bay.TransformPoint(new Vector3(x,y,z));
            foreach(float offset in new[]{-.13f,0,.13f})
            {
                int n=Physics.CapsuleCastNonAlloc(Point(-.47f+offset,.35f,-.86f),
                    Point(-.47f+offset,1.56f,-.86f),.28f,bay.forward,hits,1.53f,1,QueryTriggerInteraction.Ignore);
                if(n==hits.Length)throw new InvalidOperationException("Too many aperture hits "+bay.name);
                for(int j=0;j<n;j++)
                    if(!hits[j].transform.IsChildOf(realLeaf))
                        throw new InvalidOperationException("Blocked "+bay.name+" by "+PathOf(hits[j].transform));
                apertures++;
            }
            foreach(float z in new[]{-.51f,-.17f,-.08f,-.031f,.03f,.58f,4.0f,7.63f})
            {
                if(!Physics.Raycast(Point(-.47f,.125f,z),down,out var floor,.155f,1,QueryTriggerInteraction.Ignore)
                    || (z<-.021f && Mathf.Abs(floor.point.y-bay.position.y)>.004f))
                    throw new InvalidOperationException("Missing support "+bay.name+" @"+z);
                bearings++;
            }
        }
        Debug.Log($"ROOM SHELL PASS count={anchors.childCount} clearCapsules={apertures} floorProbes={bearings}");
    }
}

