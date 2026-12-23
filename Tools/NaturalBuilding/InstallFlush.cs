using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class InstallFlush
{
    const string Base = "Assets/DormFire/Building/";
    public static void Apply()
    {
        string folder=Environment.GetEnvironmentVariable("NATURAL_BUILDING");
        if(!Application.isBatchMode || !Directory.GetCurrentDirectory().Replace('\\','/').Contains("/.utmp/"))
            throw new Exception("Use a verified working copy");
        Mesh ReadMesh(BinaryReader reader){
            string path=reader.ReadString();
            if(!path.StartsWith(Base+"Meshes/"))throw new Exception(path);
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(mesh.vertexCount!=reader.ReadInt32())throw new Exception("Survey mismatch "+path);
            return mesh;
        }
        var changed=new HashSet<Mesh>();
        using(var r=new BinaryReader(File.OpenRead(Path.Combine(folder,"flush.bin")))){
            Vector3 V()=>new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            while(r.BaseStream.Position<r.BaseStream.Length){
                var mesh=ReadMesh(r);
                int n=r.ReadInt32(),nt=r.ReadInt32();
                var p=new Vector3[n];var uv=new List<Vector3>(n);var col=new Color32[n];
                for(int i=0;i<n;i++){
                    p[i]=V();uv.Add(V());col[i]=new(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
                }
                var tri=new int[nt];
                for(int i=0;i<nt;i++)tri[i]=r.ReadInt32();
                mesh.Clear(false);mesh.vertices=p;mesh.SetUVs(0,uv);mesh.colors32=col;mesh.triangles=tri;
                changed.Add(mesh);
            }
        }
        if(changed.Count!=14 && changed.Count!=42)throw new Exception("Incomplete gallery survey");
        using(var r=new BinaryReader(File.OpenRead(Path.Combine(folder,"finish.bin")))){
            while(r.BaseStream.Position<r.BaseStream.Length){
                var mesh=ReadMesh(r);
                if(r.ReadInt32()!=0)throw new Exception("Expected --flush");
                var uv=new Vector2[mesh.vertexCount];
                for(int i=0;i<uv.Length;i++)uv[i]=new(r.ReadSingle(),r.ReadSingle());
                mesh.uv2=uv;
                EditorUtility.SetDirty(mesh);
                changed.Remove(mesh);
            }
        }
        if(changed.Count!=0)throw new Exception("Missing daylight");
        var atlas=Base+"Irradiance.png";
        File.Copy(Path.Combine(folder,"Irradiance.png"),atlas,true);
        AssetDatabase.ImportAsset(atlas,ImportAssetOptions.ForceSynchronousImport);
        AssetDatabase.SaveAssets();
        BuildingSurvey.After();
        CorridorBuild.Verify();
        CorridorBuild.VerifyFacades();
        Debug.Log("FLUSH verified");
    }
}
