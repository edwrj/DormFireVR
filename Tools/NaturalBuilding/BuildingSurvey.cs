using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using Obj=UnityEngine.Object;

public static class BuildingSurvey {
    static string PathOf(Transform t)=> t.parent ? PathOf(t.parent)+"/"+t.name:t.name;
    static string Output=>Environment.GetEnvironmentVariable("NATURAL_BUILDING");
    static void Open(){
        if(!Application.isBatchMode||string.IsNullOrEmpty(Output))throw new Exception("Use an isolated project");
        EditorSceneManager.OpenScene("Assets/DormFire/Scenes/DormBuilding_Corridor.unity");
    }
    public static void Before(){
        Open();
        using var index=new StreamWriter(Path.Combine(Output,"inventory.tsv"));
        using var f=new BinaryWriter(File.Create(Path.Combine(Output,"model.bin")));
        var seen=new HashSet<Mesh>();
        void Point(Vector3 v){f.Write(v.x);f.Write(v.y);f.Write(v.z);}
        foreach(var m in Obj.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None).OrderBy(x=>PathOf(x.transform))){
            var filter=m.GetComponent<MeshFilter>();
            if(!filter || !filter.sharedMesh || !m.sharedMaterial)continue;
            var mesh=filter.sharedMesh;
            string mat=m.sharedMaterial.name;
            index.WriteLine($"{PathOf(m.transform)}\t{mat}\t{mesh.name}\t{mesh.vertexCount}\t{m.bounds.min:F3}\t{m.bounds.max:F3}");
            if(!new[]{"Campus","BridgeBay","BridgeFinish","EntryWall"}.Contains(mat))continue;
            bool first=seen.Add(mesh);
            f.Write(first);f.Write(AssetDatabase.GetAssetPath(mesh));f.Write(mat);
            Point(m.transform.position);Point(m.transform.right);Point(m.transform.up);Point(m.transform.forward);
            if(!first)continue;
            var uv=new List<Vector3>();mesh.GetUVs(0,uv);
            var v=mesh.vertices;var col=mesh.colors32;var tr=mesh.triangles;
            f.Write(v.Length);f.Write(tr.Length);
            for(int j=0;j<v.Length;j++){Point(v[j]);Point(uv.Count>0?uv[j]:default);var c=col[j];f.Write(c.r);f.Write(c.g);f.Write(c.b);f.Write(c.a);}
            foreach(int id in tr)f.Write(id);
        }
        Views(Path.Combine(Output,"Before"));
    }
    public static void After(){Open();Views(Path.Combine(Output,"After"));}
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
        View("Hall",new(13.12f,21.97f,.04f),new(4,21.82f,.55f),60);
        View("Facade",new(15.4f,11.1f,16.6f),new(4.4f,11.5f,9f),60);
        View("Laundry",new(-20.74f,21.95f,-5.6f),new(-20.85f,21.80f,-1.8f),68);
        View("Wash",new(-20.66f,21.92f,-2.57f),new(-21.11f,21.45f,-7.9f),66);
        View("Steps",new(24f,11.70f,-4.76f),new(29.2f,12.94f,-5.15f),67);
        View("Service",new(25.6f,1.54f,-18.09f),new(20.28f,1.48f,-20),61);
        View("Doorway",new(17.95f,21.94f,-.83f),new(16.19f,21.85f,2.01f),68);
        Obj.DestroyImmediate(cam.gameObject);
    }
}
