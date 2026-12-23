using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using DormFire.Room416;
using System.IO;
using System.Linq;
using static UnityEngine.Object;

public static class Inspect606
{
    public const string scene="Assets/DormFire/Scenes/DormBuilding_Corridor.unity";
    public static string Key(Transform t,Transform root) => AnimationUtility.CalculateTransformPath(t,root);
    public static void Before()
    {
        EditorSceneManager.OpenScene(scene);
        var room=FindFirstObjectByType<Interaction416>().transform;
        using var txt=new StreamWriter("parts.txt");
        using var file=new BinaryWriter(File.Create("existing.bin"));
        txt.WriteLine($"{room.position:F4} / {room.rotation:F3}");
        foreach(var f in room.GetComponentsInChildren<MeshFilter>(true)){
            var key=Key(f.transform,room);
            var m=f.sharedMesh;
            var mat=f.GetComponent<Renderer>().sharedMaterial;
            var matrix=room.worldToLocalMatrix*f.transform.localToWorldMatrix;
            txt.WriteLine($"{key} {matrix.MultiplyPoint3x4(Vector3.zero):F4} {f.transform.localEulerAngles:F1} {m.name} {mat.name} {m.vertexCount} {m.bounds.size:F3}");
            if(mat.name!="Daylight") continue;
            var ids=m.triangles;
            file.Write(System.Text.Encoding.UTF8.GetBytes(key+"\n"));
            file.Write(m.vertexCount);file.Write(ids.Length);
            var v=m.vertices;var n=m.normals;var c=m.colors32;
            for(int i=0;i<v.Length;i++){
                var a=matrix.MultiplyPoint3x4(v[i]);var b=matrix.MultiplyVector(n[i]);
                file.Write(a.x);file.Write(a.y);file.Write(a.z);file.Write(b.x);file.Write(b.y);file.Write(b.z);
                var col=c.Length>0?c[i]:new Color32(255,255,255,0);
                file.Write(col.r);file.Write(col.g);file.Write(col.b);file.Write(col.a);
            }
            foreach(int i in ids)file.Write(i);
        }
        Photos(room,"Before");
    }
    // Read back the saved, playable meshes for Blender, with the real pivots
    // and final locations. The runtime mirror duplicate is replaced by a mirror.
    public static void Assembly()
    {
        if (!Application.isBatchMode) throw new System.InvalidOperationException();
        EditorSceneManager.OpenScene(scene);
        var room=FindFirstObjectByType<Interaction416>().transform;
        using var file=new BinaryWriter(File.Create("assembly.bin"));
        int count=0;
        void V(Vector3 v){file.Write(v.x); file.Write(v.y); file.Write(v.z);}
        foreach(var f in room.GetComponentsInChildren<MeshFilter>(true)){
            var k=Key(f.transform,room);
            if (k=="Entry/Mirror/StaticRoomReflection") continue;
            var m=f.sharedMesh;
            var matrix=room.worldToLocalMatrix*f.transform.localToWorldMatrix;
            bool glass=k.EndsWith("/Glass");
            bool hardware=f.GetComponent<Renderer>().sharedMaterial.name=="Campus";
            var vs=m.vertices; var ns=m.normals; var cs=m.colors32; var uv=m.uv;
            var tris=m.triangles;
            file.Write(System.Text.Encoding.UTF8.GetBytes(k+"\n"));
            file.Write(vs.Length); file.Write(tris.Length);
            V(matrix.MultiplyPoint3x4(Vector3.zero));
            for(int i=0;i<vs.Length;i++){
                V(matrix.MultiplyPoint3x4(vs[i]));V(i<ns.Length?matrix.MultiplyVector(ns[i]).normalized:Vector3.zero);
                var tex=uv.Length>0?uv[i]:Vector2.zero;
                file.Write(tex.x);file.Write(tex.y);
                var c=cs.Length>0?cs[i]:new Color32(212,215,214,0);
                file.Write(c.r);file.Write(c.g);file.Write(c.b);
                file.Write((byte)(glass?4:hardware?11:c.a));
            }
            foreach(int i in tris) file.Write(i);
            count++;
        }
        Debug.Log($"ASSEMBLY {count} source objects");
    }
    public static void Photos(Transform t,string folder){
        Directory.CreateDirectory(folder);
        Shader.SetGlobalVector("_Room416Origin",new Vector4(t.position.x,t.position.y,t.position.z,t.forward.z));
        var cam=new GameObject("Review").AddComponent<Camera>();
        cam.nearClipPlane=.024f;cam.farClipPlane=1250f;
        cam.clearFlags=CameraClearFlags.Skybox;
        var rt=RenderTexture.GetTemporary(1600,1000,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,4);
        cam.targetTexture=rt;
        var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        void Shot(string name,Vector3 from,Vector3 to,float fov){
            cam.transform.position=t.TransformPoint(from);
            cam.transform.LookAt(t.TransformPoint(to));cam.fieldOfView=fov;
            cam.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();
            File.WriteAllBytes(folder+"/"+name+".jpg",tex.EncodeToJPG(95));
            RenderTexture.active=null;
        }
        Shot("Entrance",new(0,1.53f,.47f),new(0,1.47f,5),65);
        Shot("Desk",new(.05f,1.36f,4.23f),new(-1.52f,1.12f,4.49f),66);
        Shot("Door",new(.02f,1.53f,5.93f),new(0,1.42f,.16f),68);
        Shot("Loft",new(-1.22f,2.62f,1.82f),new(.72f,1.41f,4.14f),68);
        Shot("Detail",new(-.65f,1.21f,4.31f),new(-1.57f,1.11f,4.66f),60);
        cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);DestroyImmediate(cam.gameObject);DestroyImmediate(tex);
    }
}
