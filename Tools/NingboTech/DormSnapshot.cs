using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// Static map preview. Keep shared dorm modules as instances in Blender.
public static class DormSnapshot
{
    public static void Export()
    {
        var sc=EditorSceneManager.OpenScene("Assets/DormFire/Scenes/DormBuilding_Corridor.unity");
        using var file=new BinaryWriter(File.Create("wings.bin"));
        var meshes=new Dictionary<Mesh,int>();
        foreach(var go in sc.GetRootGameObjects()){
            var fs=go.GetComponentsInChildren<MeshFilter>(true);
            var b=new Bounds(go.transform.position,Vector3.zero);
            foreach(var f in fs)b.Encapsulate(f.GetComponent<Renderer>().bounds);
            Debug.Log($"SITE root {go.name} {fs.Length} {go.transform.position} {b.min} to {b.max}");
            if(go.name=="Campus" || go.name=="21_6F_606")continue;
            bool map=go.name=="NingboTech";
            foreach(var f in fs){
                if(map && !f.name.EndsWith("1019041924") && f.name!="路灯.208")continue;
                var m=f.sharedMesh;
                var r=f.GetComponent<Renderer>();
                if(!m || !r || !r.enabled)continue;
                var mat=r.sharedMaterial;
                if(!meshes.TryGetValue(m,out int key)){
                    key=meshes.Count; meshes[m]=key;
                    var uv=m.uv; var colors=m.colors32; var faces=m.triangles;
                    var img=mat.HasProperty("_MainTex")?AssetDatabase.GetAssetPath(mat.mainTexture):"";
                    if(!img.EndsWith(".png",StringComparison.OrdinalIgnoreCase))img="";
                    Debug.Log($"SITE mesh {m.name} {m.vertexCount} {mat.shader.name} {img}");
                    file.Write(1);file.Write(m.name);file.Write(img);
                    file.Write(m.vertexCount);file.Write(faces.Length);
                    foreach(var p in m.vertices){file.Write(p.x);file.Write(p.y);file.Write(p.z);}
                    for(int j=0;j<m.vertexCount;j++){
                        var c=colors.Length>j?colors[j]:new Color32(255,255,255,255);
                        file.Write(c.r);file.Write(c.g);file.Write(c.b);file.Write(c.a);
                        var t=uv.Length>j?uv[j]:Vector2.zero;file.Write(t.x);file.Write(t.y);
                    }
                    foreach(int i in faces)file.Write(i);
                }
                file.Write(2);file.Write(key);
                string name=f.name;var parent=f.transform.parent;
                while(parent){name=parent.name+"/"+name;parent=parent.parent;}
                file.Write(name);
                var a=f.transform.localToWorldMatrix;
                for(int row=0;row<4;row++)for(int col=0;col<4;col++)file.Write(a[row,col]);
            }
        }
        file.Write(0);
    }
}
