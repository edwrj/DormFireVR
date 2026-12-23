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
        var result=BuildPipeline.BuildPlayer(new[]{CampusBuilder.Scene},"WinR3/DormBuilding.exe",
            BuildTarget.StandaloneWindows64,BuildOptions.Development);
        Debug.Log($"CAMPUS BUILD {result.summary.result} errors={result.summary.totalErrors} bytes={result.summary.totalSize}");
        EditorApplication.Exit(result.summary.result==UnityEditor.Build.Reporting.BuildResult.Succeeded?0:1);
    }
    public static void CheckPlay(){CampusBuilder.BakeScene();Play();}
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
            if(f<6){
                Ray(new(-29.4f,y+3.1f,z-s*7.5f),Vector3.back*s,2,"Glass");
                if(s==1)Ray(new(26,y+3.1f,z-s*6),Vector3.right,2,"Glass");
                else Ray(new(20.11f,y+3.1f,z+7.5f),Vector3.forward,2,"Glass");
            }
            if(f==0){
                Ray(new(23,.3f,z-s*5),Vector3.down,.4f,"Underflight");
                Ray(new(-30.4f,.3f,z-s*4.86f),Vector3.down,.4f,"Underflight");
            }
            var level=GameObject.Find((s==1?"Dorm21/":"Dorm20/")+f+"F").transform;
            var numbers=level.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Hinge_")).Select(t=>int.Parse(t.name.Substring(6))).ToList();
            Check(numbers.Count==(f==1?22:23),"Door count");
            for(int i=0;i<14;i++){
                float x=(i-7)*4.2f;
                foreach(int k in new[]{-1,1}){
                    if(k<0&&(i<3||i>11||(f==1&&i==10)))continue;
                    int n=f*100+(k>0?28:25)-2*i;
                    Check(numbers.Contains(n),"Number "+n);
                    if(s!=1||n!=416)Ray(new(x,y+1,z),Vector3.forward*s*k,2.2f,"Door");
                    Ray(new(x,y+2.4f,z),Vector3.forward*s*k,2.2f,"Transom");
                    Ray(new(x+.67f,y+1,z),Vector3.forward*s*k,1.9f,k>0&&(i==0||i==8)?"Pier":"Reveal");
                }
            }
            foreach(float x in new[]{-28.06f,5.54f,23.86f})
                Ray(new(x,y+1,z),Vector3.forward*s,1.83f,"Hydrant");
            const float m=-23.1f,w=2.8f;
            foreach(float x in new[]{m,-29.4f,s==1?20.22f:25.98f,12.6f}){
                bool clear=x!=12.6f||f==1;
                for(int i=-3;i<=3;i++)for(int h=1;h<=4;h++){
                    probes++;
                    Check(Physics.Raycast(new Vector3(x+.15f*i,y+.5f*h,z),Vector3.back*s,2.6f,1)!=clear,$"Portal {x} {s} {f}");
                }
            }
            for(int j=0;j<5;j++)for(int i=0;i<58;i++)
                Ray(new(-31+i,y+.2f,z+s*(-1.22f+.608f*(j+.5f))),Vector3.down,.25f,"Corridor");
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
        Ray(new(-4.2f,14.5f,9),Vector3.forward,1.2f,"Railing");
        Check(!GameObject.Find("21_4F_416/Entrance"),"Old geometry");
        Check(boxes.Count(b=>b.name=="Open 416")==1,"Single 416 leaf");
        Check(!boxes.Any(b=>b.name=="Locked"||b.name=="Wet door"),"Removed doors");
        for(int j=-3;j<=3;j++){
            probes++;
            Check(!Physics.Raycast(new Vector3(-4.2f+.12f*j,14.6f,0),Vector3.forward,3.1f,1),"416 passage");
        }
        Ray(new(-4.2f,14.6f,2.52f),Vector3.left,.6f,"Open 416");
        Debug.Log($"CAMPUS nodes={nodes.Length} meshes={meshes.Length} renderers={render.Length} materials={render.Select(r=>r.sharedMaterial).Distinct().Count()} triangles={meshes.Sum(m=>m.sharedMesh.triangles.Length/3)} boxes={boxes.Length} ramps={boxes.Count(b=>b.name=="Ramp")} rays={probes} failures={errors}");
        if(errors>0)throw new System.Exception("Review failed");
        Directory.CreateDirectory("R3Views");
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
            File.WriteAllBytes("R3Views/"+name+".jpg",tex.EncodeToJPG(92));
            DestroyImmediate(tex);cam.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);
        }
        Shot("01_Hallway",new(-8,15.21f,.28f),new(6,14.59f,.34f),77);
        Shot("02_416",new(-5.48f,15.18f,-.79f),new(-4.17f,14.95f,2.07f),69);
        Shot("03_Inside",new(-3.84f,15.2f,4.92f),new(-4.26f,14.94f,2.03f),73);
        Shot("04_Hardware",new(-3.74f,15.06f,3.78f),new(-4.68f,14.86f,2.78f),78);
        Shot("05_HeadEntry",new(17.65f,15.2f,1.26f),new(20.2f,15,-1.38f),75);
        Shot("06_Straight",new(20.03f,15.2f,-1.23f),new(20.49f,14.96f,-6.9f),79);
        Shot("07_LeftTurn",new(19.46f,15.21f,-5.69f),new(24.12f,14.83f,-6.03f),80);
        Shot("08_Landing",new(23.34f,14.25f,-5.12f),new(27.25f,13.24f,-6.13f),69);
        Shot("09_BaseHead",new(19.57f,1.61f,-5.69f),new(24,1.1f,-5.94f),78);
        Shot("10_BaseTail",new(-29.23f,1.62f,-2.37f),new(-29.4f,1.14f,-6.4f),79);
        Shot("11_Tail",new(-29.31f,15.21f,-2.44f),new(-29.29f,14.84f,-6),77);
        Shot("12_WetEntry",new(-24.41f,15.2f,1.29f),new(-23.1f,14.96f,-1.25f),68);
        Shot("13_Wash",new(-23.1f,15.23f,-1.12f),new(-23.1f,14.8f,-6.82f),76);
        Shot("14_WC",new(-25.22f,15.22f,-8.42f),new(-25.4f,14.87f,-3.28f),78);
        Shot("15_Shower",new(-21.42f,15.24f,-1.98f),new(-20.88f,14.94f,-6.92f),75);
        Shot("16_Link",new(12.6f,5.02f,.98f),new(12.6f,4.88f,-9));
        Shot("17_Atrium",new(13.74f,5.11f,-20),new(24,1.23f,-20),76);
        Shot("18_DoorPair",new(-2.1f,15.2f,-.94f),new(-2.1f,14.92f,2),74);
        Shot("19_20Head",new(26.65f,15.21f,-34.31f),new(22.08f,14.83f,-33.97f),80);
        Shot("20_20Window",new(20.25f,13.52f,-35.79f),new(20.12f,13.18f,-31.06f),68);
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
        cam.orthographicSize=4.3f;
        Shot("27_Head",new(21.72f,15.2f,-5.1f),new(21.72f,10.2f,-5.099f));
        foreach(var label in FindObjectsByType<TextMesh>(FindObjectsSortMode.None))label.gameObject.SetActive(false);
        Shot("26_Wet",new(-23.1f,25.4f,-5.12f),new(-23.1f,20.4f,-5.119f));
        Debug.Log("CAMPUS SHOTS DONE");
    }
}
