// Run only in a scratch project containing the R7 or R8 scene. Regenerate mesh data
// with the original GUIDs, then transplant just the changed assemblies.
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Object;

public static class Furnish416
{
    const string ScenePath="Assets/DormFire/Scenes/DormRoom_416.unity";
    const string Baseline="Assets/Baseline416.unity";

    public static void Upgrade()
    {
        if (!Application.isBatchMode) throw new Exception("Use an isolated project");
        if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Baseline) && !AssetDatabase.CopyAsset(ScenePath,Baseline))
            throw new Exception("R7 backup failed");
        Studio416.Make();
        FreeProps416.Install();
        BatchProps416.Install();
        var source=GameObject.Find("Room416").transform;
        var scene=EditorSceneManager.OpenScene(Baseline,OpenSceneMode.Additive);
        Transform root=null;
        foreach(var go in scene.GetRootGameObjects()) if(go.name=="Room416") root=go.transform;
        if(!root) throw new Exception("Expected the 416 scene");
        foreach(var key in new[]{"Balcony/GreenDoor","Balcony/Socket","Balcony/WindowWall",
                                  "Entry/WaterCooler"})
        {
            var old=root.Find(key);
            if(old) DestroyImmediate(old.gameObject);
            var part=source.Find(key);
            var t=Instantiate(part,root.Find(key.Substring(0,key.LastIndexOf('/'))),false);
            t.name=part.name;
        }
        var cup=Instantiate(root.Find("Bed3/Cup"),root.Find("Entry/WaterCooler"),true);
        cup.name="SpareCup";
        cup.position=new(1.006f,.578f,.532f);
        EditorSceneManager.CloseScene(source.gameObject.scene,true);
        if(!EditorSceneManager.SaveScene(scene,ScenePath)) throw new Exception("R8 save failed");
        Studio416.Review();
    }
}
