// Run once against an R4 scene copy in the isolated project after adding the
// runtime components. Preserve every existing scene object's identity and atlas.
using System;
using System.Collections.Generic;
using System.Linq;
using DormFire.Room416;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class FreeProps416
{
    const string Scene = "Assets/DormFire/Scenes/DormRoom_416.unity";
    const string Folder = "Assets/DormFire/Room416/Meshes/";
    static readonly Vector3 CupCenter = new(-1.43f,.8305f,4.80f);

    public static void Install()
    {
        if (!Application.isBatchMode) throw new Exception("Use the isolated R4 copy");
        var scene = EditorSceneManager.OpenScene(Scene);
        var rig = UnityEngine.Object.FindFirstObjectByType<Interaction416>();
        var bed = rig.journal.parent;
        if (rig.journal.GetComponent<FreeGrab416>()) throw new Exception("Already wired");
        AddBody(rig.journal,.24f);
        var study = bed.Find("Study").GetComponent<MeshFilter>();
        var mirror = rig.transform.Find("Entry/Mirror/StaticRoomReflection").GetComponent<MeshFilter>();
        var mug = Extract(study,false);
        Extract(mirror,true);
        var material = study.GetComponent<Renderer>().sharedMaterial;
        var cup = Add(bed,"Cup",new(-1.43f,.818f,4.8f),mug,material);
        // 8.6 cm enamel cup. Flat bottom, a stepped 12-sided barrel and an ear.
        Box(cup,Vector3.zero,new(.070f,.086f,.036f));
        Box(cup,Vector3.zero,new(.036f,.086f,.070f));
        Box(cup,Vector3.zero,new(.051f,.086f,.051f));
        Box(cup,new(0,.002f,-.051f),new(.012f,.048f,.032f));
        AddBody(cup,.165f);
        var storage = Add(bed,"StorageBox",new(-1.338f,.811f,4.085f),
            MakeCase(rig.journal.GetComponent<MeshFilter>().sharedMesh),material);
        Box(storage,Vector3.zero,new(.178f,.072f,.126f));
        AddBody(storage,.34f);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene,Scene)) throw new Exception("No scene saved");
        Debug.Log("FREEINSTALL preserved R4; Journal, Cup, StorageBox share FreeGrab416.");
    }

    static Transform Add(Transform parent,string name,Vector3 p,Mesh mesh,Material material)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent,false);
        go.transform.position = p;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return go.transform;
    }

    static void AddBody(Transform t,float mass)
    {
        var body = t.gameObject.AddComponent<Rigidbody>();
        body.mass = mass;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.linearDamping = .085f;
        body.angularDamping = .38f;
        t.gameObject.AddComponent<FreeGrab416>();
    }

    static void Box(Transform t,Vector3 center,Vector3 size)
    {
        var b=t.gameObject.AddComponent<BoxCollider>(); b.center=center; b.size=size;
    }

    static Mesh Save(Mesh mesh,string name)
    {
        mesh.name = name;
        mesh.RecalculateBounds();
        string path=Folder+"R5_"+name+".asset";
        var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(old){EditorUtility.CopySerialized(mesh,old);EditorUtility.SetDirty(old);return old;}
        AssetDatabase.CreateAsset(mesh,path);
        return mesh;
    }

    static Mesh Extract(MeshFilter filter,bool reflected)
    {
        var original=filter.sharedMesh;
        var center=CupCenter;
        if (reflected) center.z=.024f-center.z;
        var range=new Bounds(center,new(.102f,.12f,.19f));
        var pos=original.vertices;
        var tri=original.triangles;
        var keep=new List<int>(tri.Length);
        var mug=new List<int>();
        for (int i=0;i<tri.Length;i+=3)
        {
            bool inside=true;
            for(int k=0;k<3;k++)
                inside &= range.Contains(filter.transform.TransformPoint(pos[tri[i+k]]));
            var dst=inside ? mug : keep;
            for(int k=0;k<3;k++) dst.Add(tri[i+k]);
        }
        if(mug.Count/3!=216) throw new Exception("Expected one R4 cup; found "+mug.Count/3+" triangles");
        var room=UnityEngine.Object.Instantiate(original);
        room.triangles=keep.ToArray();
        filter.sharedMesh=Save(room,reflected ? "Reflection" : "Study");
        if (reflected) return null;
        var ns=original.normals; var colors=original.colors32; var uv=original.uv;
        var result=new Mesh {
            vertices=mug.Select(i=>(filter.transform.TransformPoint(pos[i])-center)*.76f).ToArray(),
            normals=mug.Select(i=>ns[i]).ToArray(),
            colors32=mug.Select(i=>colors[i]).ToArray(),
            uv=mug.Select(i=>uv[i]).ToArray(),
            triangles=Enumerable.Range(0,mug.Count).ToArray()
        };
        return Save(result,"Cup");
    }

    static Mesh MakeCase(Mesh book)
    {
        // Match the adjacent book's atlas illumination by surface normal.
        var bn=book.normals; var buv=book.uv;
        var points=new List<Vector3>(); var tri=new List<int>();
        var color=new List<Color32>(); var uv=new List<Vector2>();
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int rgb)
        {
            Vector3 n=Vector3.Cross(b-a,c-a).normalized;
            int light=Enumerable.Range(0,bn.Length).OrderByDescending(i=>Vector3.Dot(n,bn[i])).First();
            var tint = new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            tint = ((Color)tint).linear; tint.a=0;
            int start=points.Count;
            foreach (var p in new[]{a,b,c,d}) {points.Add(p); color.Add(tint);uv.Add(buv[light]);}
            tri.AddRange(new[]{start,start+1,start+2});
            if (d!=a) tri.AddRange(new[]{start,start+2,start+3});
        }
        void Slab(Vector3 mid,float x,float z,float h,float bevel,int rgb)
        {
            var origin=mid-Vector3.up*(h*.5f);
            var up=Vector3.up*h;
            Vector3 P(float a,float b)=>origin+new Vector3(a,0,b);
            float r=bevel;
            Vector3[] ring={P(-x+r,-z),P(x-r,-z),P(x,-z+r),P(x,z-r),P(x-r,z),P(-x+r,z),P(-x,z-r),P(-x,-z+r)};
            for(int i=0;i<8;i++)
            {
                var a=ring[i]; var b=ring[(i+1)%8];
                Quad(a,a+up,b+up,b,rgb);
                Quad(origin,a,b,origin,rgb);
                Quad(origin+up,b+up,a+up,origin+up,rgb);
            }
        }
        Slab(new(0,-.009f,0),.086f,.060f,.054f,.011f,0x478f8d);
        Slab(new(0,.019f,0),.085f,.059f,.002f,.010f,0x254c53);
        Slab(new(0,.026f,0),.089f,.063f,.012f,.011f,0x96cfbd);
        Slab(new(0,.0335f,0),.083f,.057f,.003f,.011f,0x73baa8);
        Slab(new(0,.0355f,0),.035f,.018f,.001f,.004f,0xffefce);
        for (int i=0;i<3;i++) Slab(new(-.009f+i*.009f,.0362f,0),.0016f,.010f,.0006f,.0005f,0x406964);
        Slab(new(.088f,.019f,0),.004f,.016f,.016f,.002f,0xe5aa5b);
        var mesh=new Mesh{vertices=points.ToArray(),colors32=color.ToArray(),uv=uv.ToArray(),triangles=tri.ToArray()};
        mesh.RecalculateNormals();
        return Save(mesh,"StorageBox");
    }
}
