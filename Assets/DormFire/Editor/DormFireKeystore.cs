// DormFireVR — 本机调试签名配置（PICO Project Validation 的 Required 项）
// 注意：批量模式（-batchmode）下 Unity 不保留 keystore/alias 密码，两个入口都要重新应用一次，
// 否则会出现 "Unable to sign the application; please provide passwords!"。
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;

namespace DormFire.EditorTools
{
    public static class DormFireKeystore
    {
        public const string PasswordEnvironmentVariable = "DORMFIRE_KEYSTORE_PASS";
        public const string AliasEnvironmentVariable = "DORMFIRE_KEY_ALIAS";
        public const string DefaultAlias = "dormfire";

        public static string Alias =>
            Environment.GetEnvironmentVariable(AliasEnvironmentVariable) ?? DefaultAlias;

        public static string KeystorePath => Path.Combine(Directory.GetCurrentDirectory(), "Tools", "keys", "dormfire-dev.keystore");

        /// <summary>生成（若缺失）并应用本机调试 keystore 到 PlayerSettings。仅调试/内部测试使用。</summary>
        public static bool Apply(bool createIfMissing = true)
        {
            try
            {
                var ks = KeystorePath;
                var alias = Alias;
                var pass = Environment.GetEnvironmentVariable(PasswordEnvironmentVariable);
                if (string.IsNullOrWhiteSpace(pass))
                {
                    Debug.LogError($"[DormFire] 未设置 {PasswordEnvironmentVariable}，无法应用本机调试 keystore。请在启动 Unity 前设置该环境变量；变量值不会写入仓库。");
                    return false;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(ks));

                if (!File.Exists(ks) && createIfMissing) Generate(ks, alias);
                if (!File.Exists(ks))
                {
                    Debug.LogError("[DormFire] keystore 缺失：" + ks);
                    return false;
                }

                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = ks;
                PlayerSettings.Android.keystorePass = pass;
                PlayerSettings.Android.keyaliasName = alias;
                PlayerSettings.Android.keyaliasPass = pass;
                Debug.Log($"[DormFire] keystore applied: {ks} (alias={alias})");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[DormFire] DormFireKeystore.Apply failed: " + e);
                return false;
            }
        }

        static void Generate(string ks, string alias)
        {
            var keytool = Path.Combine(EditorApplication.applicationContentsPath,
                "PlaybackEngines", "AndroidPlayer", "OpenJDK", "bin", "keytool.exe");
            if (!File.Exists(keytool))
            {
                Debug.LogError("[DormFire] keytool 未找到：" + keytool);
                return;
            }

            // keytool 从环境变量读取口令，避免把口令写进源码或命令行参数。
            var args = $"-genkeypair -v -keystore \"{ks}\" -alias {alias} -keyalg RSA -keysize 2048 " +
                       $"-validity 10000 -storepass:env {PasswordEnvironmentVariable} -keypass:env {PasswordEnvironmentVariable} " +
                       "-dname \"CN=DormFire Studio, OU=Dev, O=DormFire, C=CN\"";
            var psi = new ProcessStartInfo(keytool, args)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using (var p = Process.Start(psi))
            {
                p.WaitForExit(60000);
                Debug.Log($"[DormFire] keytool exit={p.ExitCode}");
            }
        }
    }
}
