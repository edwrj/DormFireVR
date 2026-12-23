using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Vector3;
using Obj=UnityEngine.Object;

public static class Kaiwu
{
    const string Folder="Assets/DormFire/NingboTech/";
    const string Scene="Assets/DormFire/Scenes/DormBuilding_NingboTech.unity";
    static void Require(bool ok,string msg){if(!ok)throw new Exception(msg);}
    static T Save<T>(T obj,string file) where T:Obj {
        string path=Folder+file;
        var old=AssetDatabase.LoadAssetAtPath<T>(path);
        if(old){
            EditorUtility.CopySerialized(obj,old);Obj.DestroyImmediate(obj);
            EditorUtility.SetDirty(old);return old;
        }
        AssetDatabase.CreateAsset(obj,path);return obj;
    }
    static void Place(Transform parent,Material daylight,bool axis=false){
        using var f=new BinaryReader(File.OpenRead("site.bin"));
        int I()=>f.ReadInt32();
        float F()=>f.ReadSingle();
        string Text()=>Encoding.UTF8.GetString(f.ReadBytes(I()));
        var lib=new List<Mesh>();
        var names=new List<string>();
        var sections=new Dictionary<string,Transform>();
        while(true){
            int tag=I();
            if(tag==0)break;
            if(tag==1){
                var mesh=new Mesh{name=Text()};
                names.Add(mesh.name);
                int n=I(),count=I();
                if(n>65535)mesh.indexFormat=IndexFormat.UInt32;
                var vertices=new Vector3[n];var colors=new Color32[n];var indices=new int[count];
                for(int i=0;i<n;i++)vertices[i]=new Vector3(F(),F(),F());
                for(int i=0;i<n;i++)colors[i]=new Color32(f.ReadByte(),f.ReadByte(),f.ReadByte(),f.ReadByte());
                Buffer.BlockCopy(f.ReadBytes(count*4),0,indices,0,count*4);
                mesh.vertices=vertices;mesh.colors32=colors;mesh.triangles=indices;
                var stored=Save(mesh,(axis?"Axis_":"")+$"Site_{lib.Count:000}.asset");
                if(axis && stored.name!=names[^1]){
                    stored.name=names[^1];
                    EditorUtility.SetDirty(stored);
                }
                lib.Add(stored);
                continue;
            }
            Require(tag==2,"Invalid map record");
            int index=I();var shape=lib[index];var kind=names[index];string name=Text(),section=Text();
            if(!sections.TryGetValue(section,out var group)){
                sections[section]=group=new GameObject(section).transform;
                group.SetParent(parent,false);
            }
            var m=new Matrix4x4();
            for(int i=0;i<4;i++)for(int j=0;j<4;j++)m[i,j]=F();
            var go=new GameObject(name);var t=go.transform;
            t.SetParent(group,false);t.SetPositionAndRotation(m.GetColumn(3),m.rotation);t.localScale=m.lossyScale;
            go.AddComponent<MeshFilter>().sharedMesh=shape;
            var r=go.AddComponent<MeshRenderer>();
            r.sharedMaterial=daylight;r.shadowCastingMode=ShadowCastingMode.Off;
            r.receiveShadows=false;r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            bool tree=kind.StartsWith("Tree ") || kind.StartsWith("AX 林木"),lamp=kind=="Avenue lamps";
            bool prop=tree || kind.StartsWith("AX 杜鹃") || kind.StartsWith("AX 麦冬") || section.StartsWith("06") || section.StartsWith("07")&&kind.StartsWith("City cycle");
            if(tree || lamp){
                var col=go.AddComponent<CapsuleCollider>();col.radius=tree?.205f:.14f;
                col.height=3.4f;col.center=up*1.68f;
            }else if(name.StartsWith("Car ") || name.StartsWith("Bench ")){
                var col=go.AddComponent<BoxCollider>();col.size=shape.bounds.size;col.center=shape.bounds.center;
            }else if(!prop && !section.StartsWith("09")){
                go.AddComponent<MeshCollider>().sharedMesh=shape;
            }
            if(prop||lamp||name.StartsWith("Car ")){
                var lod=go.AddComponent<LODGroup>();
                lod.SetLODs(new[]{new LOD(tree?.034f:.019f,new Renderer[]{r})});
                lod.RecalculateBounds();
            }
        }
        Debug.Log($"KAIWU map unique {lib.Count} objects {parent.GetComponentsInChildren<MeshFilter>().Length}");
    }
    static void Shadows(Material mat){
        const int N=4096;
        var prev=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(N,N,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
        var pass=new Material(Shader.Find("Hidden/DormFire/ProjectShade"));
        RenderTexture.active=rt;GL.Clear(false,true,Color.white);
        pass.SetPass(0);
        foreach(var filter in Obj.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)){
            var r=filter.GetComponent<MeshRenderer>();
            if(!r || r.bounds.max.y<.2f || r.bounds.min.y>30 || r.name=="鄞州 · skyline studies")continue;
            Graphics.DrawMeshNow(filter.sharedMesh,filter.transform.localToWorldMatrix);
        }
        var tex=new Texture2D(N,N,TextureFormat.RGBA32,false,true);
        tex.ReadPixels(new Rect(0,0,N,N),0,0);tex.Apply();
        RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);Obj.DestroyImmediate(pass);
        var pixels=tex.GetRawTextureData<byte>();var mask=new byte[N*N];
        for(int j=0;j<mask.Length;j++)mask[SystemInfo.graphicsUVStartsAtTop ? (N-1-j/N)*N+j%N : j]=pixels[4*j];
        var shade=new Texture2D(N,N,TextureFormat.R8,true,true){name="Campus shade",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
        shade.SetPixelData(mask,0);shade.Apply();Obj.DestroyImmediate(tex);
        Debug.Log("KAIWU shadow pixels "+mask.Count(a=>a<128));
        mat.SetTexture("_Shade",Save(shade,"Shade.asset"));EditorUtility.SetDirty(mat);
    }
    public static void BakeBuild(){Bake();Build();}
    public static void Axis(){
        Require(Application.isBatchMode && File.Exists("site.bin"),"Use prepared isolated project");
        CorridorBuild.Verify();
        var sc=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var old=GameObject.Find("NingboTech").transform;
        var site=new GameObject("NingboTech").transform;
        var mat=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Daylight.mat");
        AssetDatabase.StartAssetEditing();
        try{Place(site,mat,true);}
        finally{AssetDatabase.StopAssetEditing();}
        site.position=old.position;
        // Preserve the current bridge registration, parcel mesh and passage clearance.
        foreach(string path in new[]{"03 Institutes/菜鸟驿站_1019041924","07 Street/路灯.208"}){
            var keep=old.Find(path);
            var replace=site.Find(path);
            Require(keep && replace,path);
            keep.SetParent(replace.parent,true);
            Obj.DestroyImmediate(replace.gameObject);
        }
        Obj.DestroyImmediate(old.gameObject);
        Require(site.Find("AX · 01 西门与钟楼") && site.Find("N26 · 08 科研大楼"),"Missing Axis");
        Shadows(mat);
        EditorSceneManager.MarkSceneDirty(sc);
        AssetDatabase.SaveAssets();
        Require(EditorSceneManager.SaveScene(sc),"Axis save failed");
        CorridorBuild.Verify();
        DormSnapshot.Export();
        AxisLeaves.Install();
    }
    public static void Bake(){
        Require(Application.isBatchMode,"Use isolated batch project");
        CorridorBuild.Verify();
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var old=scene.GetRootGameObjects().Single(o=>o.name=="Campus");
        Require(old.GetComponent<MeshFilter>().sharedMesh.name=="CorridorCampus","Wrong exterior");
        Obj.DestroyImmediate(old);
        var site=new GameObject("NingboTech");
        var mat=Save(new Material(Shader.Find("DormFire/NingboTech")){name="Daylight",enableInstancing=true},"Daylight.mat");
        AssetDatabase.StartAssetEditing();
        try{Place(site.transform,mat);}
        finally{AssetDatabase.StopAssetEditing();}
        Shadows(mat);
        EditorSceneManager.MarkSceneDirty(scene);AssetDatabase.SaveAssets();
        Require(EditorSceneManager.SaveScene(scene,Scene),"Could not save");
        Check();
    }

    public static void Check(){
        var scene=EditorSceneManager.OpenScene(Scene);
        var map=GameObject.Find("NingboTech");
        Require(map && !GameObject.Find("Campus"),"Duplicate backdrop");
        var parts=map.GetComponentsInChildren<MeshRenderer>();
        Require(parts.Length==5496 && parts.All(r=>!r.name.Contains("744188625")&&!r.name.Contains("744188626")),"Duplicate dorms / map incomplete");
        Require(scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).All(c=>c),"Missing script");
        Require(Obj.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None).All(f=>f.sharedMesh&&f.sharedMesh.name!="CorridorCampus"),"Mesh check");
        Require(parts.All(r=>r.sharedMaterial && r.sharedMaterial.shader.isSupported),"Material check");
        Require(GameObject.Find("DormRoomAnchors").transform.childCount==320,"Lost rooms");
        Require(GameObject.Find("Dorm21").transform.position==zero && GameObject.Find("Dorm20").transform.position==back*40,"Wrong axis");
        WetBuild.Survey();
        int samples=0;
        void Walk(Vector3 a,Vector3 b){
            int n=Mathf.CeilToInt(Distance(a,b)*8);
            for(int i=0;i<=n;i++){
                var p=Lerp(a,b,i/(float)n);
                Require(Physics.Raycast(p+up*.23f,down,out var hit,.44f,1,QueryTriggerInteraction.Ignore),"Gap "+p);
                var hits=Physics.OverlapCapsule(hit.point+up*.32f,hit.point+up*1.56f,.265f,1,QueryTriggerInteraction.Ignore);
                Require(hits.Length==0,"Obstacle "+p+" "+string.Join(",",hits.Select(h=>h.name)));samples++;
            }
        }
        Walk(new(25.45f,0,-20),new(38,0,-20));
        Walk(new(38,0,-20),new(38,0,15));
        Walk(new(38,0,15),new(17,0,15));
        Debug.Log($"KAIWU verified map and entrance path {samples}");
        Photos();
    }

    static void Photos(){
        var cam=new GameObject("Site camera").AddComponent<Camera>();
        cam.enabled=false;cam.clearFlags=CameraClearFlags.Skybox;cam.farClipPlane=2200;
        Directory.CreateDirectory("SitePhotos");
        void Shot(string name,Vector3 eye,Vector3 target,float angle,bool plan=false){
            cam.nearClipPlane=eye.y>40?1:.045f;
            cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye,plan?back:up));
            cam.orthographic=plan;cam.orthographicSize=116;cam.fieldOfView=angle;
            int width=1600,height=1000;
            var prev=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            cam.aspect=1.6f;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
            var tex=new Texture2D(width,height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();
            File.WriteAllBytes($"SitePhotos/{name}.jpg",tex.EncodeToJPG(95));
            cam.targetTexture=null;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);Obj.DestroyImmediate(tex);
        }
        Shot("Approach",new(52,3,-18),new(12,8,-20),56);
        Shot("Kaiwu",new(92,62,50),new(0,8,-20),41);
        Shot("East",new(-76,60,60),new(5,6,-20),48);
        Shot("District",new(60,235,-22),new(60,0,-22),50,true);
        Shot("Campus",new(299,946,338),new(330,0,24),52);
        Shot("606",new(16.9f,22,9.3f),new(13,14,30),71);
        Shot("Lobby",new(27,1.6f,-20),new(39,1.5f,-20),69);
        Shot("Street",new(38,1.54f,-4),new(29,5,-27),68);
        Obj.DestroyImmediate(cam.gameObject);
    }
    public static void Build(){
        Check();
        var b=BuildPipeline.BuildPlayer(new[]{Scene},"CampusWindows/DormBuilding.exe",BuildTarget.StandaloneWindows64,BuildOptions.Development);
        Debug.Log($"KAIWU build {b.summary.result} errors={b.summary.totalErrors} bytes={b.summary.totalSize}");
        Require(b.summary.result==UnityEditor.Build.Reporting.BuildResult.Succeeded,"Build failed");
    }
}

