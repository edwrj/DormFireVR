using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
using System.IO;
using static UnityEngine.Object;
public static class CampusQA
{
    static void Open()=>EditorSceneManager.OpenScene(CampusBuilder.Scene);
    public static void Play(){
        Open();
        if(System.Environment.GetCommandLineArgs().Contains("-hands"))
            FindFirstObjectByType<DormFire.VR.VRSpawn>().simulateInEditor=true;
        EditorApplication.delayCall+=EditorApplication.EnterPlaymode;
    }
    public static void ReviewBuild(){Refresh();Build();}
    public static void Build(){
        var result=BuildPipeline.BuildPlayer(new[]{CampusBuilder.Scene},"WinQA/DormBuilding.exe",
            BuildTarget.StandaloneWindows64,BuildOptions.Development);
        Debug.Log($"CAMPUS BUILD {result.summary.result} errors={result.summary.totalErrors} bytes={result.summary.totalSize}");
        EditorApplication.Exit(result.summary.result==UnityEditor.Build.Reporting.BuildResult.Succeeded?0:1);
    }
    public static void CheckPlay(){Refresh();Play();}
    public static void Refresh(){CampusBuilder.BakeScene();Review();}
    public static void Review(){
        Open();Physics.SyncTransforms();
        var nodes=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        var meshes=FindObjectsByType<MeshFilter>(FindObjectsSortMode.None);
        var render=FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        var boxes=FindObjectsByType<BoxCollider>(FindObjectsSortMode.None);
        int errors=0;
        void Check(bool valid,string label){if(!valid){errors++;Debug.LogError("QA FAIL "+label);}}
        foreach(var t in nodes){
            Check(!t.GetComponents<Component>().Contains(null)&&PrefabUtility.GetPrefabInstanceStatus(t)!=PrefabInstanceStatus.MissingAsset,t.name);
            Check(t.name!="TemporaryCorridorLimits",t.name);
        }
        foreach(var m in meshes)Check(m.sharedMesh,m.name);
        foreach(var r in render)Check(r.sharedMaterial&&r.sharedMaterial.shader.isSupported&&!ShaderUtil.ShaderHasError(r.sharedMaterial.shader),r.name);
        foreach(var b in boxes)Check(!b.isTrigger&&b.gameObject.layer==0,b.name);
        var spawn=FindFirstObjectByType<DormFire.Desktop.DesktopSpawn>();
        var vr=FindFirstObjectByType<DormFire.VR.VRSpawn>();
        Check(spawn.playerPrefab&&vr.playerPrefab&&spawn.transform==vr.transform&&!vr.simulateInEditor,"Spawn");
        Check(FindObjectsByType<Camera>(FindObjectsSortMode.None).Length==1,"Camera");
        int probes=0;
        void Ray(Vector3 p,Vector3 dir,float length,string name){
            probes++;
            Check(Physics.Raycast(p,dir,out var h,length,1)&&h.collider.name==name,$"{name} {p} got {h.collider?.name}");
        }
        foreach(int s in new[]{1,-1})for(int f=0;f<=6;f++){
            float z=s==1?0:-40,y=f*3.4f;
            foreach(int end in new[]{1,-1})for(int j=-4;j<=4;j++)
                Ray(new(-2.1f+end*28,y+1.45f,z+j*.22f),Vector3.right*end,2,f==0?"End doors":"Glass");
            foreach(float x in new[]{21,-25.2f}){
                if(f<6)Ray(new(x,y+3.1f,z-s*7.5f),Vector3.back*s,2,"Glass");
                if(f==0)Ray(new(x-1,1,z-s*2.5f),Vector3.back*s,1,"Locked");
            }
            if(f!=1)Ray(new(12.6f,y+1.5f,z),Vector3.back*s,2,"Door");
            for(int j=0;j<580;j++)Ray(new(-31+j*.1f,y+.2f,z),Vector3.down,.25f,"Corridor");
        }
        for(int j=-66;j<=66;j++)Ray(new(13,4,-20+j*.1f),Vector3.right,1.4f,"Guard");
        Ray(new(0,14.5f,8),Vector3.forward,1.2f,"Railing");
        Debug.Log($"CAMPUS nodes={nodes.Length} meshes={meshes.Length} renderers={render.Length} materials={render.Select(r=>r.sharedMaterial).Distinct().Count()} triangles={meshes.Sum(m=>m.sharedMesh.triangles.Length/3)} boxes={boxes.Length} ramps={boxes.Count(b=>b.name=="Ramp")} rays={probes} failures={errors}");
        Directory.CreateDirectory("Views");
        var cam=Camera.main;
        void Shot(string name,Vector3 p,Vector3 target,float fov=68){
            cam.transform.SetPositionAndRotation(p,Quaternion.LookRotation(target-p));
            cam.fieldOfView=fov;
            var rt=RenderTexture.GetTemporary(1440,810,24);
            cam.targetTexture=rt;
            var planes=GeometryUtility.CalculateFrustumPlanes(cam);
            var visible=meshes.Where(m=>GeometryUtility.TestPlanesAABB(planes,m.GetComponent<Renderer>().bounds)).ToArray();
            var timer=System.Diagnostics.Stopwatch.StartNew();
            cam.Render();RenderTexture.active=rt;
            var tex=new Texture2D(1440,810,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,1440,810),0,0);tex.Apply();
            timer.Stop();
            Debug.Log($"VIEW {name} frustumObjects={visible.Length} frustumTris={visible.Sum(m=>m.sharedMesh.triangles.Length/3)} renderReadbackMs={timer.Elapsed.TotalMilliseconds:F2}");
            File.WriteAllBytes("Views/"+name+".jpg",tex.EncodeToJPG(92));
            DestroyImmediate(tex);cam.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);
        }
        Shot("01_Campus",new(52,42,30),new(0,7,-20),55);
        Shot("02_Court",new(44,12,-20),new(-6,9,-20),67);
        Shot("03_Entry",new(39,2,-19),new(26,3,-20),58);
        Shot("04_Room",new(0,15.2f,1.65f),new(0,14.95f,7),76);
        Shot("05_Spawn",spawn.transform.position+Vector3.up*1.62f,new(-.35f,15.22f,0));
        Shot("06_Door",new(-.69f,15.16f,-1),new(.15f,14.93f,1.6f),74);
        Shot("07_Gallery",new(-1,15.2f,.18f),new(15,15.04f,0),63);
        Shot("08_Window",new(23.3f,15.17f,-.28f),new(27,15.1f,0));
        Shot("09_Stair",new(19.6f,15.21f,1),new(21,14.94f,-1.65f),78);
        Shot("10_Flights",new(21,13.5f,-8.56f),new(21,12.46f,-3.5f),76);
        Shot("11_Landing",new(21.55f,15.22f,-2.12f),new(20.7f,14.38f,-7.5f),78);
        Shot("12_Link",new(11.5f,5.02f,1),new(12.9f,4.94f,-3.4f),72);
        Shot("13_Bridge",new(12.4f,5,-10.31f),new(13.25f,4.84f,-25));
        Shot("14_Void",new(13.84f,5.08f,-16.8f),new(20,1.2f,-21),81);
        Shot("15_North",new(24.6f,1.63f,-12.9f),new(17,2,-12));
        Shot("16_South",new(23,1.64f,-24.2f),new(17,1.9f,-28));
        Shot("17_Desk",new(21.3f,1.62f,-21.6f),new(16,1.52f,-20));
        Shot("18_Lobby",new(27.8f,1.64f,-20),new(15,2.56f,-20),83);
        Shot("19_Exit",new(18,1.62f,-20),new(27,2,-20));
        Shot("20_Finish",new(34,1.65f,-18),new(46,1,-20));
        Shot("21_Base",new(21,1.65f,-1.44f),new(20.85f,1.4f,-4),84);
        Shot("22_West",new(-23,8,-21),new(12,5,-21),66);
        Shot("23_Balcony",new(0,15.2f,8.42f),new(5,11,35));
        Debug.Log("CAMPUS SHOTS DONE");
    }
}
