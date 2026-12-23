// Apply to an isolated copy of 416 R5 after bake.py. Never rebuild the whole scene.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using DormFire.Room416;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class BatchProps416
{
    const string Scene="Assets/DormFire/Scenes/DormRoom_416.unity";
    const string Models="Assets/DormFire/Room416/Meshes/";
    [Serializable] sealed class Entry
    {
        public string source,name,kind;
        public int first,count,sign;
        public float mass,angle;
        public float[] c,size,minimum,maximum;
    }
    [Serializable] sealed class Catalog { public Entry[] items; public int[] mirror; }
    static Vector3 V(float[] v)=>new Vector3(v[0],v[1],v[2]);

    public static void Install()
    {
        if (!Application.isBatchMode) throw new Exception("Use a separate R5 copy");
        var scene=EditorSceneManager.OpenScene(Scene);
        var rig=UnityEngine.Object.FindFirstObjectByType<Interaction416>();
        if (rig.GetComponentsInChildren<FreeGrab416>().Length!=3) throw new Exception("Expected R5");
        var data=JsonUtility.FromJson<Catalog>(File.ReadAllText("catalog416.json"));
        var items=data.items;
        int[] counts=new int[items.Length];
        int[] reflected=new int[items.Length];
        foreach (var group in items.GroupBy(x=>x.source))
        {
            var source=rig.transform.Find(group.Key).GetComponent<MeshFilter>();
            var owners=Enumerable.Repeat(-1,source.sharedMesh.vertexCount/4).ToArray();
            foreach (var e in group)
                for(int i=e.first;i<e.first+e.count;++i) owners[i]=Array.IndexOf(items,e);
            Split(source,group.Key.Replace('/','_'),owners,items,counts,false);
        }
        Split(rig.transform.Find("Entry/Mirror/StaticRoomReflection").GetComponent<MeshFilter>(),
              "Reflection",data.mirror,items,reflected,true);
        if(!counts.SequenceEqual(reflected)||counts.Any(n=>n==0))
            throw new Exception("Mismatched extraction: "+string.Join(",",counts)+" / "+string.Join(",",reflected));
        // The entry cabinet's original solid ends below the decorative surface.
        var side=rig.transform.Find("Entry/Sideboard");
        Box(side,side.InverseTransformPoint(new(1.534f,.773f,.752f)),new(.643f,.030f,1.214f));
        // Bound the fixed row adjacent to each loose outer book.
        for(int i=1;i<=4;++i)
        {
            var study=rig.transform.Find("Bed"+i+"/Study");
            int sign=i<=2?1:-1, dir=i==1||i==4?1:-1;
            int n=i+3;
            var mid=new Vector3(sign*1.713f,1.375f,3.47f+dir*(.635f+(n-1)*.02f-2.11f));
            Box(study,study.InverseTransformPoint(mid),new(.152f,.22f,.04f*n-.003f));
        }
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene,Scene))throw new Exception("Scene save failed");
        Debug.Log($"R7EXTRACT count={counts.Length} exactly {counts.Sum()} visual and mirror triangles relocated, {rig.GetComponentsInChildren<FreeGrab416>().Length} free props");
        Studio416.Review();
    }

    static void Split(MeshFilter f,string key,int[] owners,Entry[] items,int[] counts,bool mirror)
    {
        var src=f.sharedMesh;
        if(src.vertexCount!=owners.Length*4)throw new Exception(key+" vertex order changed "+src.vertexCount+" vs "+owners.Length*4);
        var ids=src.triangles;
        var p=src.vertices; var n=src.normals; var c=src.colors32; var uv=src.uv;
        var keep=new List<int>();
        var tagged=new List<int>[items.Length];
        for(int i=0;i<ids.Length;i+=3)
        {
            int face=ids[i]/4;
            if(ids[i+1]/4!=face || ids[i+2]/4!=face)throw new Exception("Changed source topology");
            int k=owners[face];
            List<int> dst=keep;
            if(k>=0) { counts[k]++; dst=tagged[k]??=new List<int>(); }
            dst.Add(ids[i]);dst.Add(ids[i+1]);dst.Add(ids[i+2]);
        }
        // Compact the static vertices too. Preserve indices, flat normals, vertex tints & atlas UVs.
        Mesh Compact(List<int> tri,string name,Transform dest)
        {
            int[] map=Enumerable.Repeat(-1,src.vertexCount).ToArray();
            var unique=tri.Distinct().ToArray();
            for(int j=0;j<unique.Length;j++) map[unique[j]]=j;
            var mesh=new Mesh {name=name,indexFormat=unique.Length>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            var mat=dest.worldToLocalMatrix*f.transform.localToWorldMatrix;
            mesh.vertices=unique.Select(j=>mat.MultiplyPoint3x4(p[j])).ToArray();
            mesh.normals=unique.Select(j=>mat.MultiplyVector(n[j])).ToArray();
            mesh.colors32=unique.Select(j=>c[j]).ToArray();
            mesh.uv=unique.Select(j=>uv[j]).ToArray();
            mesh.triangles=tri.Select(j=>map[j]).ToArray(); mesh.RecalculateBounds();
            string path=Models+name+".asset";
            var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(old){EditorUtility.CopySerialized(mesh,old);EditorUtility.SetDirty(old);return old;}
            AssetDatabase.CreateAsset(mesh,path);
            return mesh;
        }
        for(int k=0;k<items.Length;k++)
        {
            var e=items[k]; var indices=tagged[k];
            if(indices==null)continue;
            var bounds=new Bounds(f.transform.TransformPoint(p[indices[0]]),Vector3.zero);
            foreach(int j in indices)bounds.Encapsulate(f.transform.TransformPoint(p[j]));
            Vector3 lo=V(e.minimum), hi=V(e.maximum);
            if(mirror)(lo.z,hi.z)=(.024f-hi.z,.024f-lo.z);
            if((bounds.min-lo).magnitude>.0001f || (bounds.max-hi).magnitude>.0001f)
                throw new Exception(key+"/"+e.name+" bounds "+bounds.ToString("F4"));
            if(mirror)continue;
            var g=new GameObject(e.name);
            var t=g.transform; t.SetParent(f.transform.parent,false);
            t.SetPositionAndRotation(V(e.c),Quaternion.Euler(0,e.angle,0));
            g.AddComponent<MeshFilter>().sharedMesh=Compact(indices,e.name,t);
            var r=g.AddComponent<MeshRenderer>(); r.sharedMaterial=f.GetComponent<MeshRenderer>().sharedMaterial;
            r.shadowCastingMode=ShadowCastingMode.Off; r.receiveShadows=false;
            var size=V(e.size);
            if(e.kind=="box")
            {
                if(size.x>.225f)size.x=.210f; // large archive backs intersect 6mm of timber
                Box(t,Vector3.zero,size);
            }
            else
            {
                Box(t,Vector3.zero,Vector3.Scale(size,new(1,1,.48f)));
                Box(t,Vector3.zero,Vector3.Scale(size,new(.48f,1,1)));
                Box(t,Vector3.zero,Vector3.Scale(size,new(.73f,1,.73f)));
                if(e.kind=="mug") Box(t,new(0,.003f,.066f*e.sign),new(.016f,.067f,.045f));
                if(e.kind=="plant") Box(t,new(0,size.y*.98f,0),Vector3.Scale(size,new(.62f,1.12f,.65f)));
                if(e.kind=="pens") Box(t,new(0,.099f,0),new(.04f,.085f,.055f));
            }
            var body=g.AddComponent<Rigidbody>();
            body.mass=e.mass;
            body.interpolation=RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            body.linearDamping=.085f; body.angularDamping=.38f;
            g.AddComponent<FreeGrab416>();
        }
        f.sharedMesh=Compact(keep,"R7_"+key,f.transform);
    }
    static void Box(Transform t,Vector3 center,Vector3 size)
    {
        var b=t.gameObject.AddComponent<BoxCollider>(); b.center=center;b.size=size;
    }
}

