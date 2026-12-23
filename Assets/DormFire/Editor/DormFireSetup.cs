// DormFireVR — 一键项目配置
// 用法：
//   Unity.exe -batchmode -quit -nographics -projectPath <repo> -executeMethod DormFire.EditorTools.DormFireSetup.Run -logFile <log>
// 或在编辑器里执行菜单 DormFire/Setup Project。
//
// 该脚本只做「工程配置 + 场景骨架」，不产生任何美术资产。
// 所有跨版本可能变名的 API 都走反射，避免因为 XRI / Input System 小版本改名而编译失败。

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;
using UnityEngine.XR.Interaction.Toolkit;
using Unity.XR.CoreUtils;

namespace DormFire.EditorTools
{
    public static class DormFireSetup
    {
        const string ScenePath = "Assets/DormFire/Scenes/DormFire_Training.unity";
        const string BundleId = "com.dormfire.dormfirevr";
        const string AndroidMinSdk = "Android 10 (API 29)";

        // 只导入用得上的 XRI 样例，避免仓库被 70 MB 演示资产撑爆
        static readonly HashSet<string> WantedSamples = new HashSet<string>
        {
            "Starter Assets",
            "XR Device Simulator",
            "World Space UI"
        };

        [MenuItem("DormFire/Setup Project", false, 0)]
        public static void Run()
        {
            Debug.Log("==== DormFireSetup BEGIN ====");
            Debug.Log($"[DormFire] Unity {Application.unityVersion}  graphics={SystemInfo.graphicsDeviceType}");

            ConfigurePlayerSettings();
            ConfigureXrPlugin();
            EnsurePicoSettings();
            ImportXriSamples();
            BuildScene();
            ApplyBuildSettings();
            ConfigurePicoProject();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("==== DORMFIRE_SETUP_OK ====");
        }

        // ---------------------------------------------------------------- Player Settings
        static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "DormFire Studio";
            PlayerSettings.productName = "DormFireVR";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
            PlayerSettings.colorSpace = ColorSpace.Linear;

            // PICO SDK 3.1.0+ 只允许 64 位 + IL2CPP
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Release);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.runInBackground = true;
            PlayerSettings.stereoRenderingPath = StereoRenderingPath.Instancing;

            // Neo 3（XR2 Gen1）先走 OpenGLES3：Vulkan 在该代 PUI 上崩溃面更大，验证通过后再切
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[]
            {
                GraphicsDeviceType.OpenGLES3,
                GraphicsDeviceType.Vulkan
            });

            // 新版输入系统（XRI action-based 必需）
            TrySetActiveInputHandler(1);

            // Unity 6 默认 GameActivity，PICO SDK 的 Required 校验要求 Activity（否则构建直接失败）
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;

            DormFireKeystore.Apply();

            Debug.Log($"[DormFire] PlayerSettings: pkg={BundleId} IL2CPP/ARM64 minSdk={AndroidMinSdk} linear={PlayerSettings.colorSpace} entry={PlayerSettings.Android.applicationEntry}");
        }

        static void TrySetActiveInputHandler(int value)
        {
            try
            {
                var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
                if (assets == null || assets.Length == 0) return;
                var so = new SerializedObject(assets[0]);
                var prop = so.FindProperty("activeInputHandler");
                if (prop == null) { Debug.LogWarning("[DormFire] activeInputHandler not found; 手工设 Player > Active Input Handling = Input System Package"); return; }
                prop.intValue = value; // 0=旧, 1=新, 2=both
                so.ApplyModifiedProperties();
                Debug.Log("[DormFire] Active Input Handling = Input System Package");
            }
            catch (Exception e) { Debug.LogWarning("[DormFire] SetActiveInputHandler failed: " + e.Message); }
        }

        // ---------------------------------------------------------------- XR Plug-in Management
        static void ConfigureXrPlugin()
        {
            try
            {
                var buildTargetSettings = AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget")
                    .Select(guid => AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(AssetDatabase.GUIDToAssetPath(guid)))
                    .FirstOrDefault();

                if (buildTargetSettings == null)
                {
                    buildTargetSettings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                    Directory.CreateDirectory("Assets/XR");
                    AssetDatabase.CreateAsset(buildTargetSettings, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                }

                var general = buildTargetSettings.SettingsForBuildTarget(BuildTargetGroup.Android);
                if (general == null)
                {
                    general = ScriptableObject.CreateInstance<XRGeneralSettings>();
                    AssetDatabase.AddObjectToAsset(general, buildTargetSettings);
                    buildTargetSettings.SetSettingsForBuildTarget(BuildTargetGroup.Android, general);

                    var manager = ScriptableObject.CreateInstance<XRManagerSettings>();
                    AssetDatabase.AddObjectToAsset(manager, buildTargetSettings);
                    general.Manager = manager;
                    EditorUtility.SetDirty(buildTargetSettings);
                    AssetDatabase.SaveAssets();
                }

                if (general.Manager == null)
                {
                    var manager = ScriptableObject.CreateInstance<XRManagerSettings>();
                    AssetDatabase.AddObjectToAsset(manager, buildTargetSettings);
                    general.Manager = manager;
                }

                while (general.Manager.activeLoaders.Count > 0)
                {
                    var loaderName = general.Manager.activeLoaders[0].GetType().FullName;
                    XRPackageMetadataStore.RemoveLoader(general.Manager, loaderName, BuildTargetGroup.Android);
                }

                bool ok = XRPackageMetadataStore.AssignLoader(general.Manager, "PXR_Loader", BuildTargetGroup.Android);
                SetMember(general, new[] { "InitManagerOnStart", "m_InitManagerOnStart" }, true);
                SetMember(general.Manager, new[] { "automaticLoading", "m_AutomaticLoading" }, true);
                SetMember(general.Manager, new[] { "automaticRunning", "m_AutomaticRunning" }, true);
                EditorUtility.SetDirty(general.Manager);
                EditorUtility.SetDirty(general);

                Debug.Log($"[DormFire] XR loader 'PXR_Loader' assigned to Android: {ok}");
                if (!ok) Debug.LogError("[DormFire] AssignLoader(PXR_Loader) returned false — 检查 com.unity.xr.picoxr 是否正确解析");
            }
            catch (Exception e)
            {
                Debug.LogError("[DormFire] ConfigureXrPlugin failed: " + e);
            }
        }

        // ---------------------------------------------------------------- PICO settings asset
        // PICO 的 build hook 通过 EditorBuildSettings config object "Unity.XR.PXR.Settings" 取设置；
        // 没有这个 asset 时，构建阶段会在 PXR_BuildProcessor 里抛 NullReferenceException，
        // 结果就是 AndroidManifest 里缺失 use.pxr.sdk / pvr.sdk.version / rendering_mode 等 meta-data。
        static void EnsurePicoSettings()
        {
            try
            {
                var t = FindType("PXR_Settings");
                if (t == null) { Debug.LogWarning("[DormFire] PXR_Settings 类型未找到"); return; }

                const string path = "Assets/XR/PXR_Settings.asset";
                Directory.CreateDirectory("Assets/XR");

                var asset = AssetDatabase.LoadAssetAtPath(path, t);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance(t);
                    AssetDatabase.CreateAsset(asset, path);
                    Debug.Log("[DormFire] created " + path);
                }

                SetEnumMember(asset, new[] { "stereoRenderingModeAndroid", "m_StereoRenderingModeAndroid" }, "Instancing");
                SetEnumMember(asset, new[] { "systemDisplayFrequency", "m_SystemDisplayFrequency" }, "Default");
                SetMember(asset, new[] { "optimizeBufferDiscards", "m_OptimizeBufferDiscards" }, true);
                SetMember(asset, new[] { "enableAppSpaceWarp", "m_EnableAppSpaceWarp" }, false);
                EditorUtility.SetDirty(asset);

                EditorBuildSettings.AddConfigObject("Unity.XR.PXR.Settings", asset, true);
                AssetDatabase.SaveAssets();
                Debug.Log("[DormFire] PXR_Settings registered as build config object (Instancing / refresh Default / buffer discard on)");
            }
            catch (Exception e)
            {
                Debug.LogError("[DormFire] EnsurePicoSettings failed: " + e);
            }
        }

        static void SetEnumMember(object target, string[] candidateNames, string enumValue)
        {
            if (target == null) return;
            var t = target.GetType();
            foreach (var name in candidateNames)
            {
                var member = (MemberInfo)t.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                             ?? t.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (member == null) continue;
                var memberType = member is PropertyInfo pi ? pi.PropertyType : ((FieldInfo)member).FieldType;
                if (!memberType.IsEnum) continue;
                try
                {
                    var v = Enum.Parse(memberType, enumValue);
                    if (member is PropertyInfo p2) p2.SetValue(target, v); else ((FieldInfo)member).SetValue(target, v);
                    return;
                }
                catch { }
            }
        }

        // ---------------------------------------------------------------- XRI samples
        static void ImportXriSamples()
        {
            // 反射调用 Package Manager 的 Sample API，避免编辑器模块引用差异导致编译失败
            try
            {
                var sampleType = FindType("Sample");
                if (sampleType == null) { Debug.LogWarning("[DormFire] Sample type not found"); return; }
                var find = sampleType.GetMethod("FindByPackage", BindingFlags.Public | BindingFlags.Static, null,
                    new[] { typeof(string), typeof(string) }, null);
                if (find == null) { Debug.LogWarning("[DormFire] Sample.FindByPackage not found"); return; }

                var samples = find.Invoke(null, new object[] { "com.unity.xr.interaction.toolkit", "3.7.0" }) as Array;
                if (samples == null || samples.Length == 0) { Debug.LogWarning("[DormFire] XRI samples not found"); return; }

                var optionsType = sampleType.GetNestedType("ImportOptions");
                var import = sampleType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .FirstOrDefault(m => m.Name == "Import" && m.GetParameters().Length == 1);

                foreach (var s in samples)
                {
                    var name = (string)(sampleType.GetProperty("displayName")?.GetValue(s)) ?? "?";
                    if (!WantedSamples.Contains(name)) { Debug.Log($"[DormFire] skip sample: {name}"); continue; }
                    try
                    {
                        var opt = optionsType != null ? Enum.Parse(optionsType, "OverridePreviousImports") : null;
                        import?.Invoke(s, new[] { opt });
                        Debug.Log($"[DormFire] imported sample: {name}");
                    }
                    catch (Exception e) { Debug.LogWarning($"[DormFire] sample {name} import failed: {e.Message}"); }
                }
                AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[DormFire] ImportXriSamples failed (non fatal): " + e.Message);
            }
        }

        // ---------------------------------------------------------------- Scene
        static void BuildScene()
        {
            Directory.CreateDirectory("Assets/DormFire/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // XR Interaction Manager（全场景只能有一个）
            var managerGo = new GameObject("XR Interaction Manager");
            managerGo.AddComponent<XRInteractionManager>();

            GameObject rig = InstantiateXrOriginPrefab();
            if (rig == null)
            {
                Debug.LogWarning("[DormFire] Starter Assets prefab 不可用，退回手搭 XR Origin（仅位姿追踪，交互器需手工加）");
                rig = BuildManualRig();
            }
            else
            {
                Debug.Log($"[DormFire] 使用 XRI Starter Assets 预制体: {rig.name}（action-based 交互组织已内置）");
            }

            rig.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            // 每个场景都必须挂 PXR_Manager（Project Validation 的 Required 项）
            AddComponentByTypeName(rig, "Unity.XR.PXR.PXR_Manager");

            // 占位地与参考物，保证空场景也有可站立的地面和深度参照
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "DormFloor_Placeholder";
            floor.transform.localScale = new Vector3(1f, 1f, 1f);
            floor.transform.position = Vector3.zero;

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[DormFire] scene saved: {ScenePath}");
        }

        static GameObject InstantiateXrOriginPrefab()
        {
            try
            {
                var guids = AssetDatabase.FindAssets("t:Prefab XR Origin");
                var candidates = guids
                    .Select(g => AssetDatabase.GUIDToAssetPath(g))
                    .Where(p => p.Contains("/Samples/") && p.EndsWith(".prefab"))
                    .Where(p => !p.Contains(" AR ") && !Path.GetFileName(p).Contains("AR"))
                    // 首选 Starter Assets 里的 XR Origin (XR Rig)：标准 action-based 组织 + 传送 + 双手柄
                    .OrderByDescending(p => p.Contains("Starter Assets"))
                    .ThenByDescending(p => Path.GetFileName(p).Contains("XR Rig"))
                    .ToList();

                foreach (var path in candidates)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (prefab == null) continue;
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    if (inst != null) { Debug.Log($"[DormFire] prefab path = {path}"); return inst; }
                }
            }
            catch (Exception e) { Debug.LogWarning("[DormFire] InstantiateXrOriginPrefab: " + e.Message); }
            return null;
        }

        static GameObject BuildManualRig()
        {
            var root = new GameObject("XR Origin");
            var origin = root.AddComponent<XROrigin>();

            var offset = new GameObject("Camera Offset");
            offset.transform.SetParent(root.transform, false);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(offset.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 100f;
            camGo.AddComponent<AudioListener>();
            AddTrackedPose(camGo, "HMD", "<XRHMD>/centerEyePosition", "<XRHMD>/centerEyeRotation");

            foreach (var hand in new[] { "LeftHand", "RightHand" })
            {
                var c = new GameObject(hand + " Controller");
                c.transform.SetParent(offset.transform, false);
                AddTrackedPose(c, hand, $"<XRController>{{{hand}}}/devicePosition", $"<XRController>{{{hand}}}/deviceRotation");
            }

            SetMember(origin, new[] { "Camera", "m_Camera" }, cam);
            SetMember(origin, new[] { "CameraFloorOffsetObject", "m_CameraFloorOffsetObject" }, offset);
            return root;
        }

        static void AddTrackedPose(GameObject go, string label, string posBinding, string rotBinding)
        {
            var tpdType = Type.GetType("UnityEngine.InputSystem.XR.TrackedPoseDriver, Unity.InputSystem");
            if (tpdType == null) { Debug.LogWarning("[DormFire] TrackedPoseDriver type not found"); return; }
            var tpd = go.AddComponent(tpdType);

            var pos = MakeActionProperty(label + "_pos", "Value", posBinding, "Vector3");
            var rot = MakeActionProperty(label + "_rot", "Value", rotBinding, "Quaternion");

            bool okPos = SetMember(tpd, new[] { "positionInput", "m_PositionInput", "positionAction", "m_PositionAction" }, pos);
            bool okRot = SetMember(tpd, new[] { "rotationInput", "m_RotationInput", "rotationAction", "m_RotationAction" }, rot);
            if (!okPos || !okRot) Debug.LogWarning($"[DormFire] {label}: TrackedPoseDriver 字段名不匹配，需在编辑器手工指动作");
        }

        // 反射构造 InputAction + InputActionProperty（Input System 1.x 内签名稳定，但仍走反射以免属性改名）
        static object MakeActionProperty(string name, string actionType, string binding, string expectedControlType)
        {
            try
            {
                var tAction = Type.GetType("UnityEngine.InputSystem.InputAction, Unity.InputSystem");
                var tProp = Type.GetType("UnityEngine.InputSystem.InputActionProperty, Unity.InputSystem");
                var tEnum = Type.GetType("UnityEngine.InputSystem.InputActionType, Unity.InputSystem");
                if (tAction == null || tProp == null || tEnum == null) return null;

                // InputAction(string name, InputActionType type, string binding, string interactions, string processors, string expectedControlType)
                var action = Activator.CreateInstance(tAction,
                    name, Enum.Parse(tEnum, actionType), binding, null, null, expectedControlType);
                return Activator.CreateInstance(tProp, action);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[DormFire] MakeActionProperty: " + e.Message);
                return null;
            }
        }

        static void ApplyBuildSettings()
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[DormFire] Build Settings scenes = " + string.Join(", ", EditorBuildSettings.scenes.Select(s => s.path)));
        }

        // ---------------------------------------------------------------- PICO project state
        static void ConfigurePicoProject()
        {
            try
            {
                var psType = FindType("PXR_ProjectSetting");
                if (psType == null) { Debug.LogWarning("[DormFire] PXR_ProjectSetting not found"); return; }
                var getCfg = psType.GetMethod("GetProjectConfig", BindingFlags.Public | BindingFlags.Static);
                if (getCfg == null) return;
                var cfg = getCfg.Invoke(null, null);
                if (cfg == null) return;
                SetMember(cfg, new[] { "portalInited", "m_PortalInited" }, true);
                if (cfg is UnityEngine.Object so) EditorUtility.SetDirty(so);
                Debug.Log("[DormFire] PXR_ProjectSetting.portalInited = true（阻止首次打开弹 Portal 窗）");
            }
            catch (Exception e) { Debug.LogWarning("[DormFire] ConfigurePicoProject: " + e.Message); }
        }

        // ---------------------------------------------------------------- helpers
        static Type FindType(string simpleName)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = asm.GetTypes(); } catch { continue; }
                var t = types.FirstOrDefault(x => x.Name == simpleName);
                if (t != null) return t;
            }
            return null;
        }

        static void AddComponentByTypeName(GameObject go, string fullName)
        {
            var t = Type.GetType(fullName + ", Unity.XR.PICO") ?? FindType(fullName.Split('.').Last());
            if (t == null) { Debug.LogWarning("[DormFire] component not found: " + fullName); return; }
            if (go.GetComponent(t) == null) go.AddComponent(t);
            Debug.Log($"[DormFire] added {t.FullName} to {go.name}");
        }

        static bool SetMember(object target, string[] candidateNames, object value)
        {
            if (target == null || value == null) return false;
            var t = target.GetType();
            foreach (var name in candidateNames)
            {
                var p = t.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (p != null && p.CanWrite && p.PropertyType.IsInstanceOfType(value))
                {
                    try { p.SetValue(target, value); return true; } catch { }
                }
                var f = t.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (f != null && f.FieldType.IsInstanceOfType(value))
                {
                    try { f.SetValue(target, value); return true; } catch { }
                }
            }
            return false;
        }
    }
}

