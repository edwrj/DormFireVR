// DormFireVR — Android 构建入口（供 Tools/Build.ps1 与本机命令行调用）
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DormFire.EditorTools
{
    public static class BuildScript
    {
        [MenuItem("DormFire/Build Android APK", false, 20)]
        public static void Build()
        {
            DormFireKeystore.Apply(false); // 批量模式下密码不持久化，构建前必须重设
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) throw new Exception("[DormFire] Build Settings 里没有启用的场景");

            var outDir = Path.GetFullPath("Builds/Android");
            Directory.CreateDirectory(outDir);

            var apk = Environment.GetEnvironmentVariable("DORMFIRE_APK");
            if (string.IsNullOrWhiteSpace(apk))
                apk = Path.Combine(outDir, "DormFireVR-" + PlayerSettings.bundleVersion + ".apk");
            else
                apk = Path.GetFullPath(apk);

            var opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = apk,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            Debug.Log($"[DormFire] building -> {apk}");
            var report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            Debug.Log($"[DormFire] result={s.result} size={s.totalSize / 1024f / 1024f:F1}MB time={s.totalTime} errors={s.totalErrors} warnings={s.totalWarnings}");

            if (s.result != BuildResult.Succeeded)
            {
                Debug.LogError("[DormFire] BUILD_FAILED");
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log($"[DormFire] BUILD_OK {apk}");
        }
    }
}

