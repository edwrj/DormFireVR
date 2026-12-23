using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using DormFire.Room416;
using DormFire.Desktop;
using DormFire.VR;
using static UnityEngine.Object;

// Isolated-project entry points. The original 606 scene and shared build list
// are not rewritten. Rebuild the streamed scene after changing the master.
public static class AllRoomsBuild
{
    const string Scene="Assets/DormFire/Scenes/DormBuilding_AllRooms.unity";
    public static void Bake()
    {
        var scene=EditorSceneManager.OpenScene(CampusBuilder.Scene);
        var source=FindFirstObjectByType<Interaction416>();
        AllRoomsShell.Bake();
        var loader=GameObject.Find("DormRoomAnchors").AddComponent<RoomStream416>();
        loader.suite=source;
        const string path="Assets/DormFire/Building/Meshes/StreamDoor.mat";
        var original=source.door.GetComponent<MeshRenderer>().sharedMaterial;
        var surface=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!surface)
        {
            surface=new Material(original);
            AssetDatabase.CreateAsset(surface,path);
        }
        else surface.CopyPropertiesFromMaterial(original);
        surface.name="StreamDoor";
        surface.enableInstancing=true;
        EditorUtility.SetDirty(surface);
        loader.doorSurface=surface;
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,Scene))throw new Exception("Save failed");
    }
    public static void Verify()
    {
        var scene=EditorSceneManager.OpenScene(Scene);
        var loader=FindFirstObjectByType<RoomStream416>();
        if(!loader || !loader.doorSurface || loader.transform.childCount!=320 || !loader.suite ||
            loader.suite.name!="21_6F_606" || !loader.suite.door.GetComponent<ExteriorLock606>())
            throw new Exception("Incomplete streaming set");
        if(FindObjectsByType<DesktopSpawn>(FindObjectsSortMode.None).Length!=1 ||
           FindObjectsByType<VRSpawn>(FindObjectsSortMode.None).Length!=1 ||
           FindObjectsByType<Interaction416>(FindObjectsSortMode.None).Length!=1)
           throw new Exception("Unexpected player or interaction count");
        var list=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).ToList();
        if(list.Any(c=>!c) || list.OfType<MeshFilter>().Any(m=>!m.sharedMesh) ||
           list.OfType<Renderer>().Any(r=>!r.sharedMaterial || !r.sharedMaterial.shader.isSupported ||
             ShaderUtil.ShaderHasError(r.sharedMaterial.shader)))throw new Exception("Missing scripts / meshes / materials / shaders");
        Debug.Log("ALLROOMS VERIFIED 320 addresses; one rig and paired spawns; renderer dependencies resolved");
    }
    public static void BakeBuild(){Bake();Build();}
    public static void Build()
    {
        Verify();
        var b=BuildPipeline.BuildPlayer(new[]{Scene},"Windows/DormBuilding.exe",
            BuildTarget.StandaloneWindows64,BuildOptions.Development);
        Debug.Log($"ALLROOMS BUILD {b.summary.result} errors={b.summary.totalErrors} bytes={b.summary.totalSize}");
        if(b.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Build failed");
    }
    public static void Play()
    {
        EditorSceneManager.OpenScene(Scene);
        FindFirstObjectByType<VRSpawn>().simulateInEditor=true;
        EditorApplication.delayCall+=EditorApplication.EnterPlaymode;
    }
}
