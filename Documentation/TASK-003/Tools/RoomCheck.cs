using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class RoomCheck
{
    const string Scene = "Assets/DormFire/Scenes/DormRoom_Graybox.unity";
    public static void Play()
    {
        EditorSceneManager.OpenScene(Scene);
        EditorApplication.delayCall += EditorApplication.EnterPlaymode;
    }

    public static void Build()
    {
        var result = BuildPipeline.BuildPlayer(new[]{Scene},"Win/DormRoom.exe",
            BuildTarget.StandaloneWindows64, BuildOptions.Development);
        Debug.Log("RoomBuild " + result.summary.result + " errors=" + result.summary.totalErrors);
        EditorApplication.Exit(result.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }
}