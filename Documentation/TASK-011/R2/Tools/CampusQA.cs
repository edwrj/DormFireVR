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
        var result=BuildPipeline.BuildPlayer(new[]{CampusBuilder.Scene},"WinR2/DormBuilding.exe",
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
            foreach(float x in new[]{25.2f,-29.4f}){
                if(f<6)Ray(new(x,y+3.1f,z-s*7.5f),Vector3.back*s,2,"Glass");
                if(f==0)Ray(new(x+(x>0?1:-1),1,z-s*2.5f),Vector3.back*s,1,"Locked");
            }
            if(f!=1)Ray(new(12.6f,y+1.5f,z),Vector3.back*s,2,"Wet front");
            var level=GameObject.Find((s==1?"Dorm21/":"Dorm20/")+f+"F").transform;
            var numbers=level.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Hinge_")).Select(t=>int.Parse(t.name.Substring(6))).ToList();
            if(s==1&&f==4)numbers.Add(416);
            Check(numbers.Count==23,"Door count");
            for(int i=0;i<14;i++){
                float x=(i-7)*4.2f;
                foreach(int k in new[]{-1,1}){
                    if(k<0&&(i==0||i>9))continue;
                    int n=f*100+i*2+(k>0?2:1);
                    Check(numbers.Contains(n),"Number "+n);
                    if(s==1&&n==416)continue;
                    Ray(new(x,y+1,z),Vector3.forward*s*k,1.5f,"Door");
                    Ray(new(x,y+2.4f,z),Vector3.forward*s*k,1.5f,"Transom");
                    Ray(new(x+.67f,y+1,z),Vector3.forward*s*k,1.3f,k>0&&(i==0||i==8)?"Pier":"Reveal");
                }
            }
            foreach(float x in new[]{-28.06f,5.54f,23.86f})
                Ray(new(x,y+1,z),Vector3.forward*s,1.23f,"Hydrant");
            float m=f==1?18.9f:16.8f,w=f==1?2.8f:4.2f;
            foreach(int k in new[]{1,-1}){
                float x=m+k*w;
                Ray(new(x,y+1.6f,z-7.8f*s),Vector3.back*s,1.4f,"Glass");
                Ray(new(m,y+.65f,z-6*s),Vector3.right*k,2,"Basin");
                Ray(new(x,y+1,z-4.75f*s),Vector3.right*k,2,k==s?"Curtain":"Stall door");
            }
            for(int j=0;j<70;j++)Ray(new(m,y+.18f,z-(1.4f+j*.09f)*s),Vector3.down,.24f,"Wet floor");
            for(int j=0;j<580;j++)Ray(new(-31+j*.1f,y+.2f,z),Vector3.down,.25f,"Corridor");
        }
        for(int j=-66;j<=66;j++)Ray(new(13,4,-20+j*.1f),Vector3.right,1.4f,"Guard");
        Ray(new(0,14.5f,8),Vector3.forward,1.2f,"Railing");
        Debug.Log($"CAMPUS nodes={nodes.Length} meshes={meshes.Length} renderers={render.Length} materials={render.Select(r=>r.sharedMaterial).Distinct().Count()} triangles={meshes.Sum(m=>m.sharedMesh.triangles.Length/3)} boxes={boxes.Length} ramps={boxes.Count(b=>b.name=="Ramp")} rays={probes} failures={errors}");
        if(errors>0)throw new System.Exception("Review failed");
        Directory.CreateDirectory("R2Views");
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
            File.WriteAllBytes("R2Views/"+name+".jpg",tex.EncodeToJPG(92));
            DestroyImmediate(tex);cam.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);
        }
        Shot("01_Head",new(-26.9f,15.23f,.84f),new(-29.88f,14.98f,-.86f),78);
        Shot("02_HeadReturn",new(-29.58f,15.22f,-2.93f),new(-28.73f,15.06f,.1f),85);
        Shot("03_Tail",new(21.57f,15.23f,.01f),new(26,15.07f,-.32f),75);
        Shot("04_HeadWell",new(-29.4f,15.22f,-2.44f),new(-29.41f,14.69f,-6),79);
        Shot("05_TailWell",new(25.2f,15.22f,-2.44f),new(25.21f,14.66f,-6),79);
        Shot("06_Window",new(26.16f,14.16f,-4.83f),new(25.1f,13.17f,-8.94f),73);
        Shot("07_Base",new(-29.16f,1.59f,-1.92f),new(-29.63f,1.28f,-4),84);
        Shot("08_Down",new(24.24f,3.25f,-7.82f),new(24.82f,1.17f,-2.45f),71);
        Shot("09_Door",new(7.04f,15.15f,-.52f),new(8.34f,14.99f,1.42f),76);
        Shot("10_Transom",new(8.32f,15.23f,.18f),new(8.4f,15.95f,1.42f),57);
        Shot("11_Cabinet",new(-29.66f,15.18f,-.94f),new(-28.44f,14.89f,1.25f),74);
        Shot("12_Up",new(23.04f,1.61f,-16.88f),new(19.77f,1.68f,-12.5f),73);
        Shot("13_Down",new(13.59f,5.01f,-12.28f),new(21.4f,1.2f,-13.3f),69);
        Shot("14_Void",new(13.74f,5.11f,-20),new(24,1.23f,-20),76);
        Shot("15_Entrance",new(14.88f,15.2f,.98f),new(16.77f,14.98f,-1.42f),72);
        Shot("16_Laundry",new(16.79f,15.21f,-4.52f),new(17.1f,14.84f,-1.6f),78);
        Shot("17_Wash",new(16.8f,15.22f,-3.67f),new(16.8f,14.8f,-8.4f),72);
        Shot("18_Bath",new(19.5f,15.22f,-1.85f),new(20.75f,14.92f,-6.8f),80);
        Shot("19_WC",new(13.26f,15.22f,-8.47f),new(13.44f,14.86f,-3.03f),80);
        Shot("20_Compact",new(18.91f,5.02f,-2.66f),new(18.91f,4.56f,-7.4f),72);
        Shot("21_416",new(.7f,15.22f,-.96f),new(0,14.98f,1.35f),77);
        Shot("22_Lobby",new(26.42f,1.62f,-20),new(16,2.12f,-20),87);
        Shot("23_Link",new(12.5f,5,-.93f),new(12.6f,4.9f,-13));
        Shot("27_Stall",new(13.37f,15.21f,-2.21f),new(11.88f,14.9f,-4.3f),76);
        Shot("28_Shower",new(20.1f,15.21f,-4.22f),new(22.82f,15.22f,-3.53f),72);
        Shot("29_BaseTail",new(25.08f,1.64f,-1.94f),new(25.3f,1.31f,-4.16f),84);
        Shot("30_Under",new(16.78f,1.61f,-15.23f),new(19.89f,1.29f,-11.97f),80);
        // Temporary section caps and room keys, never saved in the scene.
        var cap=new Material(Shader.Find("Unlit/Color")){color=new Color(.17f,.24f,.27f)};
        foreach(int f in new[]{1,6}){
            float y=f*3.4f+1.68f;
            foreach(var b in boxes){
                var bounds=b.bounds;
                if(bounds.min.y>y||bounds.max.y<y||bounds.center.z< -10||b.transform.rotation!=Quaternion.identity)continue;
                var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.position=new(bounds.center.x,y,bounds.center.z);
                go.transform.localScale=new(bounds.size.x,.025f,bounds.size.z);
                go.GetComponent<Renderer>().sharedMaterial=cap;
            }
            foreach(var t in nodes.Where(t=>t.name.StartsWith("Hinge_")&&t.position.z> -5&&Mathf.Abs(t.position.y-y+1.68f)<.01f)){
                var key=new GameObject("Plan key").AddComponent<TextMesh>();
                key.transform.position=new(t.position.x+.515f,y,Mathf.Sign(t.position.z)*4.9f);
                key.transform.rotation=Quaternion.Euler(90,0,0);
                key.text=t.name.Substring(6);key.anchor=TextAnchor.MiddleCenter;key.fontSize=64;
                key.characterSize=.177f;key.color=cap.color;
            }
        }
        cam.orthographic=true;cam.orthographicSize=17.7f;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.09f,.14f,.17f);
        cam.nearClipPlane=3.25f;cam.farClipPlane=8.35f;GameObject.Find("Campus").GetComponent<Renderer>().enabled=false;
        Shot("24_6F",new(-2.1f,25.4f,0),new(-2.1f,20.4f,.001f));
        Shot("25_1F",new(-2.1f,8.4f,-3),new(-2.1f,3.4f,-2.999f));
        cam.orthographicSize=4.04f;
        Shot("26_Wet",new(16.8f,25.4f,-5.12f),new(16.8f,20.4f,-5.119f));
        Debug.Log("CAMPUS SHOTS DONE");
    }
}
