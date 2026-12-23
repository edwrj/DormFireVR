// Editor-only. Run on an isolated copy after Inspect606.Before, linen.py and room.py.
// Keep the original suite hierarchy (including colliders, serialized references and pivots).
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using DormFire.Room416;
using System.IO;
using System.Collections.Generic;
using System;
using static UnityEngine.Object;

public static class Install606
{
    const string dir="Assets/DormFire/Natural606/";
    static string ReadKey(BinaryReader b) {
        var s=new System.Text.StringBuilder();
        char c;
        while((c=b.ReadChar())!='\n') s.Append(c);
        return s.ToString();
    }
    static Vector3 V(BinaryReader b)=>new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
    static Texture2D Map(string name,bool tile) {
        var path=dir+name+".png";
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);
        imp.sRGBTexture=false;imp.mipmapEnabled=tile;imp.maxTextureSize=2048;
        imp.textureCompression=TextureImporterCompression.Uncompressed;
        imp.wrapMode=tile?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
        imp.filterMode=tile?FilterMode.Trilinear:FilterMode.Bilinear;
        imp.anisoLevel=tile?4:1;imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static T Save<T>(T asset,string filename) where T:UnityEngine.Object {
        var prior=AssetDatabase.LoadAssetAtPath<T>(dir+filename);
        if(!prior){AssetDatabase.CreateAsset(asset,dir+filename);return asset;}
        EditorUtility.CopySerialized(asset,prior);
        EditorUtility.SetDirty(prior);DestroyImmediate(asset);return prior;
    }
    sealed class Batch {
        readonly List<Vector3> points=new(),normals=new();
        readonly List<Vector2> uvs=new(),light=new();
        readonly List<Color32> colors=new();
        readonly List<int> ids=new();
        public void Append(Vector3 p,Vector3 n,Vector2 uv,Vector2 probe,Color32 c){
            points.Add(p);normals.Add(n);uvs.Add(uv);light.Add(probe);colors.Add(c);
        }
        public int Count=>points.Count;
        public void Tri(int a,int b,int c) {
            if(Vector3.Cross(points[b]-points[a],points[c]-points[a]).sqrMagnitude>1e-19f){
                ids.Add(a);ids.Add(b);ids.Add(c);
            }
        }
        public int Assign(Transform tr, Material mat,string name){
            var mesh=new Mesh{name=name, indexFormat=Count>65534?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.SetVertices(points);mesh.SetNormals(normals);mesh.SetColors(colors);
            mesh.SetUVs(0,uvs);mesh.SetUVs(1,light);mesh.SetTriangles(ids,0);mesh.RecalculateBounds();
            var target=tr.GetComponent<MeshFilter>();
            target.sharedMesh=Save(mesh,"Meshes/"+name+".asset");
            tr.GetComponent<Renderer>().sharedMaterial=mat;
            return ids.Count/3;
        }
    }
    public static void Apply(){
        if(!Application.isBatchMode || !File.Exists("natural.bin") || !File.Exists("existing.bin"))
            throw new Exception("Run in the isolated authoring copy");
        var sc=EditorSceneManager.OpenScene(Inspect606.scene);
        var suite=FindFirstObjectByType<Interaction416>();var root=suite.transform;
        if(suite.name!="21_6F_606")throw new Exception("Unexpected suite");
        if(!AssetDatabase.IsValidFolder(dir+"Meshes"))AssetDatabase.CreateFolder(dir.TrimEnd('/'),"Meshes");
        var shader=AssetDatabase.LoadAssetAtPath<Shader>(dir+"Natural.shader");
        if(!shader || ShaderUtil.ShaderHasError(shader))throw new Exception("Invalid material");
        var mat=new Material(shader){name="Natural",mainTexture=Map("Skylight",false),enableInstancing=true};
        mat.SetTexture("_Finish",Map("Finish",true));
        mat.SetTexture("_Creases",Map("Creases",true));
        mat=Save(mat,"Natural.mat");
        var silver=new Material(mat){name="Reflection"};silver.EnableKeyword("REFLECTED");silver.SetFloat("_Reflection",1);
        silver=Save(silver,"Reflection.mat");
        suite.silver=silver;
        if(root.TryGetComponent<ChairShadows606>(out _))throw new Exception("Start from the archived FlightStick scene");
        var seats=root.gameObject.AddComponent<ChairShadows606>();
        var so=new SerializedObject(seats);
        var refs=so.FindProperty("chairs");
        refs.arraySize=4;
        for(int i=1;i<=4;i++)refs.GetArrayElementAtIndex(i-1).objectReferenceValue=root.Find("Bed"+i+"/Chair");
        so.ApplyModifiedPropertiesWithoutUndo();
        foreach(int i in new[]{2,4}) {
            var t=root.Find("Bed"+i+"/Study");
            var c=t.gameObject.AddComponent<BoxCollider>();
            int sign=i==2?-1:1;
            c.center=new Vector3(sign*.18f,1.382f,sign*(i==2?1.436f:1.4205f));
            c.size=new Vector3(.162f,.236f,i==2?.155f:.124f);
        }
        int parts=0,triangles=0,relocated=0;
        var mirror=new Batch();
        using(var f=new BinaryReader(File.OpenRead("natural.bin"))) {
            while(f.BaseStream.Position<f.BaseStream.Length) {
                var key=ReadKey(f);
                var tr=root.Find(key);
                if(!tr)throw new Exception("Missing "+key);
                int count=f.ReadInt32(),length=f.ReadInt32();
                bool reflect=f.ReadBoolean(),shift=f.ReadBoolean();
                var place=V(f);
                var xf=tr.worldToLocalMatrix*root.localToWorldMatrix;
                var data=new Batch();
                int offset=mirror.Count;
                for(int i=0;i<count;++i){
                    var p=V(f);var n=V(f);
                    var uv=new Vector2(f.ReadSingle(),f.ReadSingle());
                    var probe=new Vector2(f.ReadSingle(),f.ReadSingle());
                    var color=new Color(f.ReadSingle()/255,f.ReadSingle()/255,f.ReadSingle()/255).linear;
                    Color32 packed=color;packed.a=(byte)f.ReadSingle();
                    // Meshes exported before repositioning remain in their native prop space.
                    var authoredAtShelf=key.EndsWith("_Aloe")||key=="Bed3/Cup"||key.EndsWith("_Mug");
                    var v=shift&&authoredAtShelf?p-place:xf.MultiplyPoint3x4(p);
                    data.Append(v,xf.MultiplyVector(n),uv,probe,packed);
                    if(reflect)mirror.Append(new(p.x,p.y,.024f-p.z),new(n.x,n.y,-n.z),uv,probe,packed);
                }
                for(int i=0;i<length;i+=3){
                    int a=f.ReadInt32(),b=f.ReadInt32(),c=f.ReadInt32();
                    data.Tri(a,b,c);if(reflect)mirror.Tri(offset+a,offset+c,offset+b);
                }
                if(shift){
                    tr.position=root.TransformPoint(place);
                    if(tr.TryGetComponent<Rigidbody>(out var body))body.position=tr.position;
                    relocated++;
                }
                triangles+=data.Assign(tr,mat,key.Replace('/','_'));parts++;
            }
        }
        int reflected=mirror.Assign(root.Find("Entry/Mirror/StaticRoomReflection"),silver,"Reflection");
        if(parts!=90 || relocated!=15)throw new Exception($"Check part count {parts} / {relocated}");
        Debug.Log($"NATURAL606 {parts} pieces {triangles} triangles + {reflected} mirror, {relocated} props stowed");
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(sc);
        if(!EditorSceneManager.SaveScene(sc))throw new Exception("Save failed");
        CorridorBuild.Verify();
    }
    public static void Review(){
        CorridorBuild.Verify();
        var rig=FindFirstObjectByType<Interaction416>();
        Inspect606.Photos(rig.transform,"After");
    }
}
