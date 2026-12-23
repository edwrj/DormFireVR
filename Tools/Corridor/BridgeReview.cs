using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using static UnityEngine.Vector3;
using Obj=UnityEngine.Object;

// Copy to Assets/Editor only in the isolated authoring project. Every photograph
// has a fixed camera; no clipping, substitute interiors or moved scenery for QA.
public static class BridgeReview
{
    const string Scene="Assets/DormFire/Scenes/DormBuilding_Corridor.unity";
    public static void Bake()
    {
        if(!Application.isBatchMode || !File.Exists("../../Documentation/Mainline.json"))
            throw new InvalidOperationException("Use .utmp/<isolated project>");
        var scene=EditorSceneManager.OpenScene(Scene);
        CampusBuilder.BakeEntrances();
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene))throw new Exception("Bridge save failed");
        After();
    }
    public static void After()
    {
        CorridorBuild.Verify();
        Survey();
        Views("After");
        CheckStructure();
        EntranceBuild.Review();
    }
    public static void CheckStructure()
    {
        CorridorBuild.VerifyFacades();
        Physics.SyncTransforms();
        int hits=0;
        void Lane(Vector3 from,Vector3 to)
        {
            int total=Mathf.CeilToInt(Distance(from,to)/.065f);
            for(int i=0;i<=total;i++){
                var p=Lerp(from,to,(float)i/total);
                if(!Physics.Raycast(p+up*.21f,down,out var ground,.38f,1,QueryTriggerInteraction.Ignore)
                    ||Mathf.Abs(ground.point.y-p.y)>.10f || ground.normal.y<.70f)
                    throw new Exception($"Discontinuous surface {p:F3} {ground.point:F3}");
                var blockers=Physics.OverlapCapsule(ground.point+up*.355f,ground.point+up*1.57f,.28f,1,QueryTriggerInteraction.Ignore);
                if(blockers.Length!=0)throw new Exception($"Blocked {p:F3} by {PathOf(blockers[0].transform)}");
                hits++;
            }
        }
        foreach(float x in new[]{16.20f,16.5f,16.8f,17.10f,17.4f})
            Lane(new(x,3.4f,.3f),new(x,3.4f,-40.3f));
        foreach(int s in new[]{-1,1}){
            float Z(float z)=>-20+s*z;
            foreach(float dz in new[]{-.48f,0,.48f}){
                Lane(new(25.43f+dz,0,-20),new(25.43f+dz,0,Z(2.43f)));
                Lane(new(25.43f+dz,0,Z(2.43f)),new(25.43f+dz,.85f,Z(4.45f)));
                Lane(new(25.43f+dz,.85f,Z(4.45f)),new(25.43f+dz,.85f,Z(5.53f+dz)));
                Lane(new(25.43f+dz,.85f,Z(5.53f+dz)),new(24.35f,.85f,Z(5.53f+dz)));
                Lane(new(24.35f,.85f,Z(5.53f+dz)),new(18.40f,3.4f,Z(5.53f+dz)));
                Lane(new(18.40f,3.4f,Z(5.53f+dz)),new(16.8f,3.4f,Z(5.53f+dz)));
                Lane(new(34,-.45f,Z(8.45f+dz)),new(7,-.45f,Z(8.45f+dz)));
            }
            foreach(float z in new[]{7.52f,8.14f,8.78f,9.4f})foreach(int k in new[]{1,-1}){
                var eye=new Vector3(16.8f,5.02f,Z(z));
                if(!Physics.Raycast(eye,right*k,out var h,2f,1,QueryTriggerInteraction.Ignore) ||
                   h.collider.name!="Link glass" || Mathf.Abs(h.distance-1.59f)>.02f)
                    throw new Exception($"Wrong window at {eye:F3} direction {k}, got {h.collider?.name}");
                if(Physics.Raycast(eye+right*k*1.72f,right*k,out h,6.1f,1,QueryTriggerInteraction.Ignore))
                    throw new Exception($"Blocked lookout {eye:F3} by {PathOf(h.transform)}");
            }
        }
        Debug.Log($"BRIDGE SURVEY PASS {hits} points on five deck lanes, stairs, underpasses and 16 window rays");
        int start=hits,slabs=0,roof=0,landings=0,headroom=0;
        foreach(int id in new[]{21,20}){
            var wing=GameObject.Find("Dorm"+id).transform;
            int hand=id==21?1:-1;
            float end=id==21?30.64f:32.52f;
            Vector3 WingPoint(float x,float y,float z)=>wing.TransformPoint(x,y,hand*z);
            for(int f=0;f<=6;f++){
                var level=wing.Find(f+"F");
                foreach(float z in new[]{-.44f,.3f,1.04f})
                    Lane(WingPoint(-33.24f,3.4f*f,z),WingPoint(end-(f==0?1.4f:.5f),3.4f*f,z));
                // The open steel leaves at street level give a 1.98m opening.
                if(f==0)foreach(float z in new[]{-.33f,.30f,.93f})
                    Lane(WingPoint(end-1.5f,0,z),WingPoint(end+.37f,0,z));
                foreach(float x in new[]{-33.16f,-26f,-5,6,11,20,end-.55f}){
                    if(!Physics.Raycast(WingPoint(x,f*3.4f+.8f,.3f),up,out var h,2.31f,1,QueryTriggerInteraction.Ignore)
                        || h.distance<1.7f || h.collider.name!="Ceiling")
                        throw new Exception($"Missing corridor cover {id}/{f}F x={x}");
                    headroom++;
                }
                if(f<6){
                    var t=level.Find("EastStair");
                    foreach(float z in new[]{-5.25f,-3.78f,-2.25f}){
                        var eye=t.TransformPoint(26.2f,2.51f,z*hand);
                        if(!Physics.Raycast(eye,right,out var h,2,1,QueryTriggerInteraction.Ignore)
                            || h.collider.name!="Window guard")
                            throw new Exception($"Unguarded opening {id}/{f}F at {eye}");
                        landings++;
                    }
                }
            }
            foreach(float z in new[]{-9.73f,-8.03f,-2.01f,.3f,1.98f,6.3f,10.38f})
                for(float x=-33.73f;x<=end;x+=.30f){
                    // The live 606 suite has its own ceiling fittings below the roof.
                    var caps=Physics.RaycastAll(WingPoint(x,23.45f,z),up,.50f,1,QueryTriggerInteraction.Ignore);
                    if(!caps.Any(h=>h.collider.name=="Roof"&&Mathf.Abs(h.point.y-23.60f)<.005f))
                        throw new Exception($"Roof gap {id} at {x}, {z}, hit {string.Join(",",caps.Select(h=>h.collider.name))}");
                    if(caps.Length>1&&id==21&&x>14.85f&&x<14.9f&&z>6.29f&&z<6.31f)
                        Debug.Log("BRIDGE overhead 606 "+string.Join(",",caps.Select(h=>h.collider.name)));
                    roof++;
                }
            float lane=id==21?-11.55f:-28.45f;
            Lane(new(-14.8f,-.44f,lane),new(7,-.44f,lane));
        }
        Lane(new(-8,-.44f,-11.55f),new(-8,-.44f,-28.45f));
        foreach(Transform a in GameObject.Find("DormRoomAnchors").transform){
            if(!a.Find("Exterior")||a.Find("Exterior").GetComponent<MeshRenderer>().sharedMaterial.shader.name!="DormFire/BridgeBay")
                throw new Exception("Mismatched room facade "+a.name);
            foreach(float x in new[]{-1.51f,0,1.51f})foreach(float z in new[]{.29f,4.11f,7.82f}){
                var p=a.TransformPoint(x,.065f,z);
                if(!Physics.RaycastAll(p,down,.18f,1,QueryTriggerInteraction.Ignore)
                    .Any(h=>h.collider.name=="Slab" && Mathf.Abs(h.point.y-a.position.y+.02f)<.002f))
                    throw new Exception($"Missing slab {a.name} at {p:F3}");
                slabs++;
            }
        }
        Debug.Log($"BRIDGE ENVELOPE PASS {hits-start} gallery and yard samples, {slabs} slab, {roof} roof, {landings} window guard, {headroom} ceiling checks");
    }
    public static void Before()
    {
        CorridorBuild.Verify();
        CorridorBuild.CheckMainline();
        Survey();
        Views("Before");
    }
    static string PathOf(Transform t)=>!t.parent?t.name:PathOf(t.parent)+"/"+t.name;
    static void Survey()
    {
        Physics.SyncTransforms();
        var lines=new List<string>();
        foreach(var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            lines.Add(root.name+" "+root.transform.position.ToString("F3"));
            if(root.name=="NingboTech"){
                var post=root.transform.Find("03 Institutes/菜鸟驿站_1019041924");
                lines.Add($"Parcel {post.position:F2} {post.eulerAngles:F2} {post.lossyScale:F2} {string.Join(",",post.GetComponents<Component>().Select(c=>c.GetType().Name))}");
            }
            foreach(var m in root.GetComponentsInChildren<MeshRenderer>(true)){
                var b=m.bounds;
                if(root.name=="NingboTech"){
                    if(!b.Intersects(new Bounds(new(0,5,-20),new(76,12,70))))continue;
                }else if(root.name=="DormRoomAnchors" && (!m.transform.parent.name.StartsWith("21_0")&&!m.transform.parent.name.StartsWith("21_1")))continue;
                else if(root.name.StartsWith("Dorm")&&m.transform.parent.name.EndsWith("F")&&m.transform.parent.name[0]>'1')continue;
                else if(root.name=="21_6F_606")continue;
                lines.Add($"{PathOf(m.transform)} {b.min:F3} {b.max:F3} {m.sharedMaterial.name} {m.GetComponent<MeshFilter>()?.sharedMesh?.name}");
            }
        }
        foreach(float x in new[]{34,31,29,27,25,23,21,19,18,17,16,15,14,13,11,9,7,5,0,-5,-10,-15,-20,-25,-30,-33,-35}){
            foreach(float y in new[]{-.1f,1.1f,4.97f}){
                var o=new Vector3(x,y,-11f);
                string Hit(Vector3 d) => Physics.Raycast(o,d,out var h,12,1,QueryTriggerInteraction.Ignore)?$"{h.point.z:F3} {PathOf(h.transform)}":"clear";
                lines.Add($"SLICE {x} {y} |{Hit(forward)}|{Hit(back)}");
            }
        }
        File.WriteAllLines("layout.txt",lines);
    }

    static void Views(string folder)
    {
        Directory.CreateDirectory(folder);
        var cam=new GameObject("Architectural survey").AddComponent<Camera>();
        cam.enabled=false;
        cam.nearClipPlane=.023f;
        cam.farClipPlane=260;
        cam.backgroundColor=new(.57f,.79f,.96f);
        cam.clearFlags=CameraClearFlags.Skybox;
        void View(string tag,Vector3 from,Vector3 to,float angle,bool vertical=false)
        {
            int w=vertical?960:1280,h=vertical?1280:960;
            cam.transform.SetPositionAndRotation(from,Quaternion.LookRotation(to-from));
            cam.aspect=(float)w/h;
            cam.fieldOfView=angle;
            var prev=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
            try{
                cam.targetTexture=rt;
                cam.Render();
                RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
                File.WriteAllBytes(Path.Combine(folder,tag+".jpg"),tex.EncodeToJPG(95));
            }finally{
                cam.targetTexture=null;RenderTexture.active=prev;
                RenderTexture.ReleaseTemporary(rt);Obj.DestroyImmediate(tex);
            }
        }
        View("01",new(17.62f,1.16f,-11.56f),new(5.9f,1.02f,-10.31f),60);
        View("02",new(16.03f,5.03f,-.30f),new(16.74f,4.78f,-10),67);
        View("03",new(16.64f,5.01f,-9.70f),new(16.78f,4.86f,-21),66);
        View("04",new(38.60f,1.14f,-30.65f),new(20,5.12f,-29.50f),65,true);
        View("05",new(22.24f,1.15f,-11.35f),new(16.93f,3.21f,-11.39f),87,true);
        View("06",new(30.85f,1.57f,-21.49f),new(31.85f,.47f,-24.72f),66);
        View("07",new(35.26f,1.14f,-11.57f),new(20,4.46f,-11.91f),65,true);
        View("08",new(16.64f,4.99f,-11.3f),new(31,5.04f,-11.1f),58);
        View("09",new(15.34f,5.02f,-11.89f),new(4.8f,1.84f,-10.56f),56);
        View("10",new(29.82f,13.48f,-4.82f),new(31.15f,12.43f,-5.31f),72);
        View("11",new(16.99f,5.04f,-11.26f),new(5.92f,4.56f,-11.37f),56);
        View("Entrance",new(41,1.27f,-19.62f),new(28,3.32f,-20),59);
        View("Foyer",new(29,1.6f,-20),new(17,2.05f,-20),74);
        View("Gallery",new(16.65f,4.98f,-14.8f),new(16.85f,4.66f,-32),62);
        View("Under",new(6,1.18f,-11.75f),new(24,2.07f,-11.9f),68);
        View("Rear",new(13.63f,2.07f,-12.53f),new(20,2.64f,-20),65);
        View("Court",new(-14,6,-23),new(19,7,-19),62);
        View("Stair",new(25.34f,2.37f,-14.1f),new(17.45f,4.37f,-14.46f),63);
        View("North",new(0,18,32),new(0,11,0),64);
        View("West",new(-65,15,-20),new(-25,8,-20),76);
        View("South",new(-9,10,-76),new(-1,11,-40),67);
        View("East",new(65,11,-19),new(17,10,-20),73);
        View("Aerial",new(65,48,-14),new(9,8,-19),61);
        View("Roof",new(5,52,-21),new(0,3,-20),70);
        View("Tail",new(-31.62f,18.74f,.30f),new(-10,18.5f,.30f),64);
        View("Drain",new(-1,1.19f,-12),new(-20,1.45f,-12),72);
        View("Ground21",new(10.53f,1.27f,-12.33f),new(12.38f,1.54f,-9.84f),67);
        View("Ground20",new(-4.63f,1.24f,-27.15f),new(1.08f,1.37f,-30.2f),63);
        View("Outlook20",new(16.7f,5.04f,-28.9f),new(16.7f,4.93f,-18),65);
        Obj.DestroyImmediate(cam.gameObject);
    }
}
