using System;
using System.Linq;
using System.IO;
using System.Security.Cryptography;
using DormFire.Room416;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using DormFire.VR;
using DormFire.EditorTools;
using Unity.XR.PXR;

public static class CorridorAndroidBuild {
    public static void Build() {
        const string scenePath = "Assets/DormFire/Scenes/DormBuilding_Corridor.unity";
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw new Exception("Android is not the active target");
        var scene = EditorSceneManager.OpenScene(scenePath);
        var idBefore=CorridorBuild.CheckMainline();
        // A warmed build project can still contain the previous scene under the
        // very same name. Validate the source and all its dependencies first.
        var root=Path.GetFullPath("../..");
        using(var sha=SHA256.Create())
        {
            int count=0;
            foreach(var path in AssetDatabase.GetDependencies(scenePath,true)
                .Where(p=>p.StartsWith("Assets/DormFire/",StringComparison.Ordinal))
                .Concat(new[]{"Assets/DormFire/Room416/Resources/RoomDisplay.shader",
                              "Assets/DormFire/Room416/Resources/RoomGlyphs.png"}))
            {
                foreach(var file in new[]{path,path+".meta"})
                {
                    using var original=File.OpenRead(Path.Combine(root,file));
                    using var local=File.OpenRead(file);
                    if(!sha.ComputeHash(original).SequenceEqual(sha.ComputeHash(local)))
                        throw new Exception("Stale or changed asset in isolated build: "+file);
                }
                count++;
            }
            Debug.Log($"WET source verified assets={count} scene={scene.path}");
        }
        var stream=UnityEngine.Object.FindFirstObjectByType<RoomStream416>();
        if(!stream || stream.transform.childCount!=320 || !stream.suite || stream.suite.name!="21_6F_606")
            throw new Exception("Expected 320 rooms with 21-606 as starting room");
        WetBuild.Survey();
        var wet=AssetDatabase.LoadAssetAtPath<Material>("Assets/DormFire/Building/WetInterior.mat");
        if(!wet || wet.shader.name!="DormFire/WetInterior" || !wet.mainTexture ||
            !wet.GetTexture("_Contact") || !wet.GetTexture("_Reflection") || ShaderUtil.ShaderHasError(wet.shader))
            throw new Exception("Wet room resources missing or shader failed");
        foreach(var id in new[]{20,21})
            for(int floor=0;floor<=6;floor++)
                foreach(var section in new[]{"Shell","Laundry","Showers","Restroom"})
                {
                    var part=GameObject.Find($"Dorm{id}/{floor}F/WetRooms/{section}");
                    if(!part || !part.GetComponent<MeshFilter>().sharedMesh ||
                       part.GetComponent<MeshRenderer>().sharedMaterial!=wet)
                        throw new Exception($"Missing section {id}/{floor}F/{section}");
                }
        Debug.Log("WET Android 320 rooms, 14 suites, 56 sections and maps verified");
        foreach (var side in new[] {"L", "R"}) {
            var hand = AssetDatabase.LoadAssetAtPath<GameObject>("Packages/com.unity.xr.picoxr/Assets/Resources/Hand/Models/Hand_" + side + ".fbx");
            var bones = hand.GetComponentInChildren<SkinnedMeshRenderer>(true).bones;
            Debug.Log($"DFVR hand {side} joints={bones.Length}");
            if (bones.Length != 26 || Array.Exists(bones, t => !t))
                throw new Exception("Use the room's 26-joint PICO bind pose");
        }
        var spawn = UnityEngine.Object.FindFirstObjectByType<VRSpawn>();
        if (!spawn || !spawn.playerPrefab ||
            !spawn.playerPrefab.GetComponentInChildren<PXR_Manager>(true))
            throw new Exception("Missing active VR spawn or PICO manager in player prefab");
        if (PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64 ||
            PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP)
            throw new Exception("Expected ARM64 and IL2CPP");
        if (!DormFireKeystore.Apply(false)) throw new Exception("Local signing unavailable");
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.dormfire.buildingcorridor");
        PlayerSettings.productName = "DormFireVR Corridor";
        // SDK 2.5's pre-build hook calls Trim even when no platform services are used.
        var platform = PXR_PlatformSetting.Instance;
        if (platform == null) throw new Exception("Missing PICO platform config");
        if (platform.appID == null) platform.appID = string.Empty;
        EditorUserBuildSettings.buildAppBundle = false;
        string output=Path.GetFullPath("Candidate-Neo3.apk");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { scene.path },
            target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android,
            locationPathName = output,
            options = BuildOptions.None
        });
        Debug.Log($"CORRIDOR APK {report.summary.result} errors={report.summary.totalErrors} warnings={report.summary.totalWarnings} bytes={report.summary.totalSize}");
        if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors > 0)
            throw new Exception("Android build failed");
        CorridorBuild.Receipt(idBefore,output);
    }
}





