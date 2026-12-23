using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;

public static class InstallFinish {
    const string B="Assets/DormFire/Building/";
    public static void Door(){
        if(!Application.isBatchMode || !Directory.GetCurrentDirectory().Replace('\\','/').Contains("/.utmp/"))
            throw new Exception("Isolated copy only");
        var door=AssetDatabase.LoadAssetAtPath<Material>(B+"Meshes/StreamDoor.mat");
        var active=AssetDatabase.LoadAssetAtPath<Material>("Assets/DormFire/Natural606/Natural.mat");
        // The proxy shares the actual door mesh. UV0 now addresses detail, UV1 daylight.
        // Keep the instanced material GUID and the existing per-room origin overrides.
        EditorUtility.CopySerialized(active,door);
        door.name="StreamDoor";
        door.enableInstancing=true;
        EditorUtility.SetDirty(door);
        AssetDatabase.SaveAssets();
        if(door.shader!=active.shader || door.GetTexture("_Finish")!=active.GetTexture("_Finish"))
            throw new Exception("Door finish mismatch");
        Debug.Log("STREAM DOOR "+door.shader.name);
    }
    public static void Apply(){
        string folder=Environment.GetEnvironmentVariable("NATURAL_BUILDING");
        if(!Application.isBatchMode || string.IsNullOrEmpty(folder) || !Directory.GetCurrentDirectory().Replace('\\','/').Contains("/.utmp/"))
            throw new Exception("Use the isolated, verified production copy");
        var path=B+"Irradiance.png";
        File.Copy(Path.Combine(folder,"Irradiance.png"),path,true);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);
        imp.maxTextureSize=4096;
        imp.sRGBTexture=false;imp.mipmapEnabled=false;
        imp.wrapMode=TextureWrapMode.Clamp;
        imp.textureCompression=TextureImporterCompression.Uncompressed;
        var settings=imp.GetDefaultPlatformTextureSettings();
        settings.format=TextureImporterFormat.R8;
        settings.maxTextureSize=4096;
        imp.SetPlatformTextureSettings(settings);
        imp.SaveAndReimport();
        var irradiance=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        var finish=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/DormFire/Natural606/Finish.png");
        if(!irradiance||irradiance.width!=4096||!finish)throw new Exception("Missing finish");
        Debug.Log("FIELD "+irradiance.format+" "+irradiance.width);
        foreach(string key in new[]{"Campus","BridgeBay","BridgeFinish","EntryWall","WetInterior"}){
            var mat=AssetDatabase.LoadAssetAtPath<Material>(B+key+".mat");
            if(!mat.HasProperty("_Finish")||ShaderUtil.ShaderHasError(mat.shader))throw new Exception("Shader "+key);
            if(mat.HasProperty("_Irradiance"))mat.SetTexture("_Irradiance",irradiance);
            mat.SetTexture("_Finish",finish);
            EditorUtility.SetDirty(mat);
        }
        using var f=new BinaryReader(File.OpenRead(Path.Combine(folder,"finish.bin")));
        Vector3 V()=>new(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());
        int changed=0;
        while(f.BaseStream.Position<f.BaseStream.Length){
            string name=f.ReadString();
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(name);
            int n=f.ReadInt32(),count=f.ReadInt32();
            if(!name.StartsWith(B+"Meshes/") || mesh.vertexCount!=n || mesh.HasVertexAttribute(VertexAttribute.TexCoord1))
                throw new Exception("Require clean BuildingNatural606 base "+name);
            if(count>0){
                var uv=new List<Vector3>();mesh.GetUVs(0,uv);
                var positions=new List<Vector3>(mesh.vertices);
                var colors=new List<Color32>(mesh.colors32);
                var indices=new List<int>(mesh.triangles);
                for(int j=0;j<count;j++){
                    positions.Add(V());uv.Add(V());colors.Add(new(f.ReadByte(),f.ReadByte(),f.ReadByte(),f.ReadByte()));
                    if(j%4==0){int i=n+j;indices.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});}
                }
                mesh.SetVertices(positions);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();
            }
            var probes=new Vector2[n+count];
            for(int j=0;j<probes.Length;j++)probes[j]=new Vector2(f.ReadSingle(),f.ReadSingle());
            mesh.SetUVs(1,probes);
            EditorUtility.SetDirty(mesh);changed++;
        }
        Debug.Log("SURFACES "+changed);
        AssetDatabase.SaveAssets();
        Door();
        BuildingSurvey.After();
        CorridorBuild.Verify();
        CorridorBuild.VerifyFacades();
    }
}
