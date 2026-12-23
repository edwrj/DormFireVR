using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Linq;
using System.Text;

public static class AxisLeaves
{
    public static void Install()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        CorridorBuild.Verify();
        const string dir="Assets/DormFire/NingboTech/";
        var meshes=GameObject.Find("NingboTech").GetComponentsInChildren<MeshFilter>()
            .Select(m=>m.sharedMesh).Distinct().ToDictionary(m=>Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(m)));
        using var input=new BinaryReader(File.OpenRead("leaves.bin"));
        int I()=>input.ReadInt32();
        float F()=>input.ReadSingle();
        int count=I();
        var atlas=new Texture2DArray(512,512,count,TextureFormat.RGBA32,true,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
        for(int i=0;i<count;i++)
        {
            var tile=new Texture2D(2,2);
            if(!tile.LoadImage(input.ReadBytes(I())) || tile.width!=512 || tile.height!=512)
                throw new IOException("Axis leaf image");
            atlas.SetPixels32(tile.GetPixels32(),i);
            UnityEngine.Object.DestroyImmediate(tile);
        }
        atlas.Apply();
        string file=dir+"AxisLeaves.asset";
        var previous=AssetDatabase.LoadAssetAtPath<Texture2DArray>(file);
        if(previous){EditorUtility.CopySerialized(atlas,previous);atlas=previous;EditorUtility.SetDirty(atlas);}
        else AssetDatabase.CreateAsset(atlas,file);
        var mat=AssetDatabase.LoadAssetAtPath<Material>(dir+"Daylight.mat");
        mat.SetTexture("_Leaves",atlas);EditorUtility.SetDirty(mat);
        int total=0;
        for(int len=I();len>0;len=I())
        {
            string name=Encoding.UTF8.GetString(input.ReadBytes(len));
            int n=I();
            var verts=new Vector3[n];var uv=new Vector3[n];var col=new Color32[n];
            for(int i=0;i<n;i++)
            {
                verts[i]=new Vector3(F(),F(),F());
                uv[i]=new Vector3(F(),F(),F());
                col[i]=new Color(Mathf.Sqrt(F()),Mathf.Sqrt(F()),Mathf.Sqrt(F()),0);
            }
            var tri=new int[I()];
            Buffer.BlockCopy(input.ReadBytes(tri.Length*4),0,tri,0,tri.Length*4);
            if(!meshes.TryGetValue(name,out var mesh))throw new Exception("Missing "+name);
            if(mesh.triangles.Length!=tri.Length)throw new Exception("Mismatch "+name);
            mesh.Clear();mesh.vertices=verts;mesh.colors32=col;mesh.SetUVs(0,uv);mesh.triangles=tri;
            EditorUtility.SetDirty(mesh);
            total++;
        }
        Debug.Log("AXIS updated foliage meshes "+total);
        AssetDatabase.SaveAssets();
    }
}
