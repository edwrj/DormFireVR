using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using DormFire.Desktop;
using DormFire.VR;
using static UnityEngine.Object;

public static class Studio416
{
    const string Folder="Assets/DormFire/Room416/";
    const string Scene="Assets/DormFire/Scenes/DormRoom_416.unity";
    static Transform parent;
    static readonly Dictionary<string, Transform> nodes=new();
    static Transform Node(string path)
    {
        if(nodes.TryGetValue(path,out var t))return t;
        int i=path.LastIndexOf('/');
        var p=i<0?parent:Node(path.Substring(0,i));
        t=new GameObject(path.Substring(i+1)).transform;
        t.SetParent(p,false);
        nodes[path]=t;
        return t;
    }
    static Material Mat(string name,Shader shader)
    {
        var path=Folder+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}
        m.shader=shader;EditorUtility.SetDirty(m);
        return m;
    }
    sealed class Part
    {
        public readonly List<Vector3> pos=new(), normals=new();
        public readonly List<Vector2> uv=new();
        public readonly List<Color32> colors=new();
        public readonly List<int> tri=new();
        public void Face(Vector3[] pts,Vector3[] ns,Vector2[] coords, Color32 col,bool mirror=false)
        {
            int j=pos.Count;
            for(int k=0;k<4;k++){
                var p=pts[k];var n=ns[k];
                if(mirror){p.z=.024f-p.z;n.z=-n.z;}
                pos.Add(p);normals.Add(n);uv.Add(coords[k]);colors.Add(col);
            }
            tri.Add(j);tri.Add(mirror?j+2:j+1);tri.Add(mirror?j+1:j+2);
            if((pts[3]-pts[0]).sqrMagnitude>1e-12f && (pts[3]-pts[2]).sqrMagnitude>1e-12f){
                tri.Add(j);tri.Add(mirror?j+3:j+2);tri.Add(mirror?j+2:j+3);
            }
        }
        public void Save(string key,Material m)
        {
            if(pos.Count==0)return;
            Transform t=Node(key);
            string path=Folder+"Meshes/"+key.Replace('/','_')+".asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}
            mesh.Clear();
            mesh.indexFormat=pos.Count>=65535?IndexFormat.UInt32:IndexFormat.UInt16;
            mesh.name=t.name;
            mesh.SetVertices(pos.Select(p=>p-t.position).ToList());
            mesh.SetNormals(normals);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);
            mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=m;
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        }
    }
    static string[] Line(BinaryReader br)
    {
        var s="";
        for(;;){var c=br.ReadChar();if(c=='\n')return s.Trim().Split(' ');s+=c;}
    }
    static float F(string s)=>float.Parse(s,System.Globalization.CultureInfo.InvariantCulture);
    static Vector3 Vec(string[] s,int i)=>new(F(s[i]),F(s[i+1]),F(s[i+2]));
    static Vector3 Point(BinaryReader br)=>new(br.ReadSingle(),br.ReadSingle(),br.ReadSingle());
    public static void Make()
    {
        if(!Application.isBatchMode)throw new Exception("Use the isolated batch project");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        parent=new GameObject("Room416").transform;nodes.Clear();
        if(!AssetDatabase.IsValidFolder(Folder+"Meshes"))AssetDatabase.CreateFolder(Folder.TrimEnd('/'),"Meshes");
        var imp=(TextureImporter)AssetImporter.GetAtPath(Folder+"Daylight.png");
        imp.sRGBTexture=false;imp.mipmapEnabled=false;imp.filterMode=FilterMode.Bilinear;
        imp.textureCompression=TextureImporterCompression.Uncompressed;imp.maxTextureSize=2048;
        imp.wrapMode=TextureWrapMode.Clamp;imp.SaveAndReimport();
        var lit=AssetDatabase.LoadAssetAtPath<Shader>(Folder+"Light.shader");
        var solid=Mat("Daylight",lit);
        solid.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"Daylight.png");
        var glass=Mat("Glazing",lit);glass.SetFloat("_Write",0);glass.SetFloat("_Dst",10);glass.renderQueue=3000;
        var mirror=Mat("Silver",lit);mirror.SetFloat("_Reflection",1);mirror.EnableKeyword("REFLECTED");mirror.mainTexture=solid.mainTexture;
        RenderSettings.skybox=Mat("Morning",AssetDatabase.LoadAssetAtPath<Shader>(Folder+"Sky.shader"));
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.81f,.86f,.91f);
        var data=new Dictionary<string,Part>();
        var refl=new Part();
        var moving=new HashSet<string>(File.ReadAllLines("moving.txt"));
        using(var br=new BinaryReader(File.OpenRead("model.bin"))){
            int num=int.Parse(Line(br)[0]);
            var keys=new string[num];
            for(int i=0;i<num;i++){
                var a=Line(br);keys[i]=a[0];
                Node(a[0]).position=Vec(a,1);
            }
            int cols=int.Parse(Line(br)[0]);
            for(int i=0;i<cols;i++){
                var a=Line(br);
                var t=Node(a[0]);
                var pivot=new GameObject(a[1]).transform;
                pivot.SetParent(t,false);pivot.position=Vec(a,2);pivot.rotation=Quaternion.Euler(0,F(a[8]),0);
                pivot.gameObject.AddComponent<BoxCollider>().size=Vec(a,5);
            }
            int count=int.Parse(Line(br)[0]);
            var info=new int[count,3];
            for(int i=0;i<count;i++)for(int j=0;j<3;j++)info[i,j]=br.ReadInt32();
            var points=new Vector3[4];var normals=new Vector3[4];var uv=new Vector2[4];
            for(int i=0;i<count;i++){
                string key=keys[info[i,0]];
                int c=info[i,1],style=info[i,2];
                var col=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
                col=((Color)col).linear;col.a=(byte)style;
                if(style==4)key+="/Glass";
                if(!data.TryGetValue(key,out var part))data[key]=part=new Part();
                for(int j=0;j<4;j++){
                    points[j]=Point(br);normals[j]=Point(br);uv[j]=new(br.ReadSingle(),br.ReadSingle());
                }
                // Keep the atlas layout. Turn the shallow lip into a rail with two return brackets.
                if(key=="Bed3/Drawer" && c==0xd99a51){
                    var pivot=nodes[key].position;
                    var local=points.Select(p=>p-pivot-new Vector3(.025f,.03074f,0)).ToArray();
                    for(int k=0;k<4;k++)
                        points[k]=pivot+new Vector3(.047f,.026f,0)+Vector3.Scale(local[k],new(.56f,1,1.12f));
                    foreach(float z in new[]{-.049f,.049f}){
                        var bracket=local.Select(q=>pivot+new Vector3(.028f,.026f,z)+Vector3.Scale(q,new(1.17f,.94f,.10f))).ToArray();
                        part.Face(bracket,normals,uv,col);
                    }
                }
                part.Face(points,normals,uv,col);
                if(style!=4 && key!="Entry/Mirror" && !moving.Contains(key) && points.All(p=>p.z>.018f || key=="Shell"))
                    refl.Face(points,normals,uv,col,true);
            }
            if(br.BaseStream.Position!=br.BaseStream.Length)throw new Exception("Bad packed vertex count");
        }
        foreach(var kv in data)kv.Value.Save(kv.Key,kv.Key.EndsWith("/Glass")?glass:solid);
        Node("Balcony/GreenDoor").localRotation=Quaternion.Euler(0,-82.62f,0);
        refl.Save("Entry/Mirror/StaticRoomReflection",mirror);
        var cam=new GameObject("Preview").AddComponent<Camera>();cam.tag="MainCamera";
        cam.nearClipPlane=.03f;cam.fieldOfView=70;
        cam.transform.SetPositionAndRotation(new(.08f,1.57f,.41f),Quaternion.Euler(4,-2,0));
        var spawn=new GameObject("C_Ground").transform;
        spawn.position=new(.08f,0,1.22f);spawn.rotation=Quaternion.Euler(0,-4,0);
        var d=spawn.gameObject.AddComponent<DesktopSpawn>();
        d.playerPrefab=AssetDatabase.LoadAssetAtPath<DesktopPlayer>("Assets/DormFire/Desktop/DesktopPlayer.prefab");
        d.previewCamera=cam.gameObject;
        var v=spawn.gameObject.AddComponent<VRSpawn>();
        v.playerPrefab=AssetDatabase.LoadAssetAtPath<VRPlayer>("Assets/DormFire/VR/VRPlayer.prefab");
        if(!d.playerPrefab || !v.playerPrefab)throw new Exception("Missing player");
        Attach(parent);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,Scene))throw new Exception("Scene not saved");
        Review();
    }
    public static void WireExisting()
    {
        var scene=EditorSceneManager.OpenScene(Scene);
        var root=GameObject.Find("Room416").transform;
        if(root.GetComponent<DormFire.Room416.Interaction416>()) throw new Exception("Already linked");
        Attach(root);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,Scene))throw new Exception("Scene not saved");
    }
    static void Attach(Transform room)
    {
        const string sub=Folder+"Interaction/";
        var imp=(TextureImporter)AssetImporter.GetAtPath(sub+"Cues.png");
        imp.textureCompression=TextureImporterCompression.Uncompressed;
        imp.maxTextureSize=4096;
        imp.npotScale=TextureImporterNPOTScale.None;
        imp.alphaIsTransparency=true;
        imp.SaveAndReimport();
        var rig=room.gameObject.AddComponent<DormFire.Room416.Interaction416>();
        rig.door=room.Find("Entry/Door");
        rig.knob=rig.door.Find("Turn");
        rig.drawer=room.Find("Bed3/Drawer");
        rig.journal=room.Find("Bed3/Journal");
        const string sdk="Packages/com.unity.xr.picoxr/Assets/Resources/Hand/Models/";
        rig.leftModel=AssetDatabase.LoadAssetAtPath<GameObject>(sdk+"Hand_L.fbx");
        rig.rightModel=AssetDatabase.LoadAssetAtPath<GameObject>(sdk+"Hand_R.fbx");
        rig.hands=Mat("Interaction/Hands",AssetDatabase.LoadAssetAtPath<Shader>(sub+"Hand.shader"));
        rig.labels=Mat("Interaction/Labels",AssetDatabase.LoadAssetAtPath<Shader>(sub+"Cue.shader"));
        rig.labels.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(sub+"Cues.png");
        rig.silver=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Silver.mat");
        if(!rig.leftModel || !rig.rightModel || !rig.knob || !rig.drawer || !rig.journal)
            throw new Exception("Missing 416 interaction asset");
        // A bright, shallow threshold closes the unmodelled space beyond the entry.
        var back=new GameObject("Threshold").transform;
        back.SetParent(room.Find("Entry"),false);
        back.position=new(-.47f,1.03f,-.074f);
        back.gameObject.AddComponent<BoxCollider>().size=new(1.04f,2.06f,.08f);
        var screen=GameObject.CreatePrimitive(PrimitiveType.Cube);
        DestroyImmediate(screen.GetComponent<Collider>());
        screen.name="Daylight reveal";
        screen.transform.SetParent(back,false);
        screen.transform.localPosition=new(0,0,-.08f);
        screen.transform.localScale=new(1.42f,3,.01f);
        screen.GetComponent<Renderer>().sharedMaterial=Mat("Interaction/Reveal",AssetDatabase.LoadAssetAtPath<Shader>(sub+"Reveal.shader"));
    }
    public static void Build()
    {
        EditorSceneManager.OpenScene(Scene);
        var objs=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true));
        foreach(var t in objs)
            if(t.GetComponents<Component>().Any(c=>!c))throw new Exception("Missing component "+t.name);
        foreach(var m in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            if(!m.sharedMaterial.shader.isSupported || ShaderUtil.ShaderHasError(m.sharedMaterial.shader))
                throw new Exception("Shader error "+m.name);
        var player=FindFirstObjectByType<DesktopSpawn>();
        var vr=FindFirstObjectByType<VRSpawn>();
        if(!player.playerPrefab||!vr.playerPrefab||vr.simulateInEditor||vr.transform!=player.transform)throw new Exception("bad spawn");
        var b=BuildPipeline.BuildPlayer(new[]{Scene},"Windows/Room416.exe",BuildTarget.StandaloneWindows64,BuildOptions.Development);
        Debug.Log($"416BUILD {b.summary.result} errors={b.summary.totalErrors} bytes={b.summary.totalSize}");
        if(b.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Build failed");
    }
    public static void Review()
    {
        EditorSceneManager.OpenScene(Scene);
        Physics.SyncTransforms();
        var meshes=FindObjectsByType<MeshFilter>(FindObjectsSortMode.None);
        foreach(var m in meshes)if(!m.sharedMesh || !m.GetComponent<Renderer>().sharedMaterial)throw new Exception("Invalid "+m.name);
        Debug.Log($"ROOM416 {meshes.Length} meshes {meshes.Sum(m=>m.sharedMesh.triangles.Length/3)} tris {FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Length} boxes");
        var cam=Camera.main;
        Directory.CreateDirectory("Views");
        void Capture(string name,Vector3 eye,Vector3 target,float fov=64){
            cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));
            cam.fieldOfView=fov;
            var rt=RenderTexture.GetTemporary(1600,1000,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            cam.targetTexture=rt;
            cam.Render();
            RenderTexture.active=rt;
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();
            File.WriteAllBytes("Views/"+name+".jpg",tex.EncodeToJPG(95));
            DestroyImmediate(tex);cam.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);
        }
        Capture("01_Room",new(.08f,1.59f,.39f),new(.0f,1.33f,4.2f),68);
        Capture("02_Entry",new(.15f,1.56f,2.49f),new(.01f,1.36f,.1f),68);
        Capture("03_Desk",new(.54f,1.39f,4.18f),new(-1.56f,1.14f,4.54f),67);
        Capture("04_Ladder",new(.49f,1.54f,2.76f),new(-1.58f,1.38f,3.62f),73);
        Capture("05_Door",new(.18f,1.61f,4.52f),new(-.10f,1.37f,6.22f),69);
        Capture("06_Terrace",new(.559f,1.54f,6.44f),new(-.62f,1.25f,7.36f),78);
        Capture("07_Return",new(.04f,1.69f,5.79f),new(.05f,1.29f,2.83f),74);
        Capture("08_Lock",new(.035f,1.24f,.65f),new(-.084f,1.09f,0),47);
        Capture("09_Slide",new(.278f,1.142f,6.87f),new(-.412f,.956f,6.955f),45);
        Capture("10_Cabinet",new(.697f,1.517f,1.743f),new(-1.104f,1.27f,.541f),74);
        Capture("11_Clearance",new(.05f,1.56f,5.12f),new(1.31f,1.25f,5.805f),69);
        Capture("12_BalconyRight",new(.07f,1.54f,6.88f),new(1.42f,.80f,6.62f),72);
        Debug.Log("CAPTURED ROOM416");
    }
}


