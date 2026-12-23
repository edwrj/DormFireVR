using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using DormFire.VR;

public static class RoomVR
{
    const string Room="Assets/DormFire/Scenes/DormRoom_Graybox.unity";
    public static void Play()
    {
        EditorSceneManager.OpenScene(Room);
        UnityEngine.Object.FindFirstObjectByType<VRSpawn>().simulateInEditor=true;
        EditorApplication.delayCall += EditorApplication.EnterPlaymode;
    }
    public static void Build()
    {
        if(!DormFire.EditorTools.DormFireKeystore.Apply(false)) throw new Exception("Missing local development key");
        var report=BuildPipeline.BuildPlayer(new[]{Room},"RoomVR.apk",BuildTarget.Android,BuildOptions.None);
        Debug.Log($"VRBUILD {report.summary.result} errors={report.summary.totalErrors} bytes={report.summary.totalSize}");
        EditorApplication.Exit(report.summary.result==UnityEditor.Build.Reporting.BuildResult.Succeeded?0:1);
    }
}
