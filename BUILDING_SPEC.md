# DormFireVR — 构建与环境规范（BUILDING_SPEC）

> 版本：0.1 · 适用：PICO Neo 3 系列 · 引擎：Unity 6000.3.21f1
> 本文用于环境复现、构建和正式设备验收。日常建模和交互按 [GDD](GDD.md) 试玩，工程写入权限见 [AGENTS.md](AGENTS.md)。第 8、10 节仅适用于发版，暂不启动设备验收。
>
> **日常楼群构建**　按[当前交接](Documentation/TASKS.md)与[Windows 构建说明](Documentation/Unified/README.md)指定主线场景。下文的 Tools/Build.ps1 读取默认训练场景，仅用于对应的历史流程。当前只验收 Windows 键鼠，以下 PICO 要求待恢复 VR 时使用。无需重新 Setup 或改动默认列表。

---

## 0. 结论先行

| 问题 | 结论 |
|---|---|
| Unity 6 能不能配 PICO SDK？ | 能。**PICO Unity Integration SDK 3.1.0（2025-02-18）是第一个支持 Unity 6 的版本**（同时支持 XR Interaction Toolkit 3.x、AR Foundation 6.0、macOS 开发环境）。本机用的 3.4.0 在 6.3 上可导入、可编译。 |
| Action-based 手柄采用什么路径？ | 工程已配置 **Unity Input System + XR Interaction Toolkit 3.x Action-based** 和 Android `PXR_Loader`。Neo 3 设备枚举及手柄绑定响应待真机验证。 |
| Neo 3 是否在 3.4.0 的官方设备矩阵内？ | **不在。** 3.2.0 起官方要求设备 PUI ≥ 5.13.0 且声明设备为 PICO 4 Ultra 系列（Neo 3 / PICO 4「即将支持」）；Neo 3 系列系统上限约 **5.9.8（Neo 3 Pro 全球固件）/ 5.11.0（Neo 3 Link 国行）**。 |
| 本机已验证到哪一步？ | 编辑器配置和 APK 构建已有成功记录。Neo 3 安装、启动、显示、6DoF、双手柄与触觉均待真机验证。交付前按第 8 节验收。 |

### 0.1 三条路线（按设备 PUI 选）

| 路线 | Unity | PICO SDK | 设备要求 | 适用 |
|---|---|---|---|---|
| **A（本仓库当前）** | 6000.3.21f1 | 3.4.0 | 无官方矩阵保证，真机待验收 | Built-in Render Pipeline、XRI 3.x、Input System 1.20 |
| **B（Neo 3 Link 交付保险）** | 2022.3.62f1 | 3.0.0 | PUI ≥ 5.11.0（恰好覆盖 Neo 3 Link 国行 5.11.0） | 需要「官方声明支持 Neo 3」的验收/投标场景 |
| **C（Neo 3 Pro 最低风险）** | 2022.3.62f1 | 2.5.0 | PUI ≥ 5.9.0（覆盖 Neo 3 Pro 5.9.8） | 设备固件被锁在 4.x/5.9，且只做纯 VR |

当前采用 **Built-in Render Pipeline**，URP 尚未采用。若真机 PUI < 5.13 且路线 A 出现黑屏、无 6DoF 或手柄无输入，由执行者评估 B/C 路线。SDK 回退或升级须经项目负责人批准，并在具体任务授权后执行。工程隔离见第 9.3 节。

### 0.2 版本取值依据（可复核）

- SDK 3.1.0 支持 Unity 6 / XRI 3.x / AR Foundation 6.0 / 仅 64 位：`developer-cn.picoxr.com/document/updates-unity/release-notes-for-version-310/`
- 3.2.0 要求 PUI 5.13.0、声明设备为 PICO 4 Ultra 系列：`.../release-notes-for-version-320/`（本仓库 SDK 自带 README 同文）
- 3.4.0（2026-02-27）新增平面检测、`PXR_CameraImage`：官方 3.4.0 更新说明
- Neo 3 固件版本：社区记录 Neo 3 Pro 全球 5.9.8.0 / Neo 3 Link 国行 5.11.0（Reddit r/PicoXR），**必须在自己的设备上用第 8.1 节命令实测**

### 0.3 本机实测结论（2026-12-12，无头显条件下的可验证部分）

已在 Unity 6000.3.21f1 + SDK 3.4.0 上完整跑通「配置 → 构建 → 产物校验」：

| 验证项 | 结果 |
|---|---|
| SDK 导入 | `Packages/com.unity.xr.picoxr` 3.4.0 解析成功，编辑器编译无错误 |
| XR 绑定 | `PXR_Loader` 已挂到 Android 组；仅 PICO 一条路线 |
| 构建 | `BUILD_OK`，耗时 4 分 30 秒，APK **42.3 MB** |
| 包信息 | `com.dormfire.dormfirevr` / versionName 0.1.0 / minSdk 29 / targetSdk 36 |
| 启动 Activity | `com.unity3d.player.UnityPlayerActivity`（= Activity，非 GameActivity）✔ |
| PICO meta-data | `use.pxr.sdk=1`、`pvr.sdk.version=XR Platform_3.4.0`、`pvr.app.type=vr`、`rendering_mode=0`、`display_rate=0`、`color_Space=1`、`enable_cpt=0` ✔ |
| 签名 | `CN=DormFire Studio, OU=Dev, O=DormFire, C=CN`（本机调试 keystore） |
| APK SHA256 | `FAA2ED49C2746546FB6F6AA57503F0051F466867BAD5C9458E7F69CDAAC0A0FD` |

**尚未验证**（必须有头显）：6DoF 追踪、手柄 Action-based 输入、触觉、场景切换屏变、帧率/温升、PUI 与 SDK 的实际兼容表现。这些正是第 8 节的门禁项。



---

## 1. 本机环境（实测，2026-12-12）

| 组件 | 路径 / 版本 |
|---|---|
| Unity Editor | `D:\edit\6000.3.21f1\Editor\Unity.exe`（6000.3.21f1，Unity 6.3） |
| Unity Hub | `D:\unityhub\Unity Hub\Unity Hub.exe`（3.15.2.0） |
| Android Build Support | 编辑器自带：`Editor\Data\PlaybackEngines\AndroidPlayer`（SDK + NDK + OpenJDK 齐全） |
| PICO SDK | 不随公开仓库分发；本地构建时从 PICO 官方获取 **3.4.0**，放到 `Packages/com.unity.xr.picoxr`（约 293 MB / 1463 文件） |
| XR Interaction Toolkit | 3.7.0（+ core-utils 2.6.0、xr.management 4.7.0、inputsystem 1.20.0） |
| adb | `D:\Tools\android\platform-tools\adb.exe` |
| Git | `D:\Tools\git\cmd\git.exe`（2.56.0） |
| GitHub Desktop | 4.0.0（`%LOCALAPPDATA%\GitHubDesktop\app-4.0.0`） |
| PowerShell | 7.7.1 Core（脚本一律 7.x） |

> **必装补件（本机已补）**：Unity 的 Android 模块默认**不带 CMake**，IL2CPP 构建会报 `UnityException: Missing CMake 3.22.1`。用编辑器自带 `sdkmanager` 补装：
> ```powershell
> $sdk='D:\edit\6000.3.21f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK'
> $env:JAVA_HOME='D:\edit\6000.3.21f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK'
> & "$sdk\cmdline-tools\latest\bin\sdkmanager.bat" --sdk_root="$sdk" "cmake;3.22.1"
> ```
> 校验：`Test-Path "$sdk\cmake\3.22.1\bin\cmake.exe"` 为 True。

> SDK 使用 **embedded package**（放在 `Packages/` 里，manifest 写 `"com.unity.xr.picoxr": "file:com.unity.xr.picoxr"`），版本固定为 3.4.0。PICO 的许可明确禁止未经许可再分发，因此本公开仓库只保留 manifest 引用和接入方式，不包含 SDK 文件。克隆后请从 PICO 官方渠道获取同版本 SDK 并解压到 `Packages/com.unity.xr.picoxr`，再打开工程。

---

## 2. 目录约定

```
DormFireVR/                     ← Git 仓库根 = Unity 工程根
├─ Assets/
│  ├─ DormFire/
│  │  ├─ Editor/                ← 仅编辑器脚本（DormFireSetup / BuildScript）
│  │  ├─ Scenes/                ← 训练、独立单间、楼群
│  │  ├─ Building/  Graybox/    ← 楼群和单间资产
│  │  └─ Desktop/  VR/          ← 两端的玩家脚本和预制体
│  ├─ XR/                       ← XRGeneralSettingsPerBuildTarget.asset（勿手改）
│  └─ Samples/                  ← XRI 样例（Starter Assets 等，可入版本库）
├─ Packages/
│  ├─ manifest.json
│  └─ com.unity.xr.picoxr/      ← PICO SDK 3.4.0（embedded）
├─ ProjectSettings/
├─ Documentation/               ← 当前进度、工程说明和历史证据
├─ Docs/                        ← 设备验收模板
├─ Tools/                       ← Build.ps1 等本机脚本
├─ Builds/                      ← 构建产物（忽略）
├─ Refs/                        ← 参考素材、第三方模型（忽略大文件）
├─ Logs/                        ← Unity 批处理日志（忽略）
├─ GDD.md
└─ BUILDING_SPEC.md
```

新增资产就近沿用所在模块的命名。保留既有资源引用和配套 `.meta`。

---

## 3. 首次装配（新机器复现）

1. **Unity**：Hub 装 `6000.3.21f1`，勾选模块 `Android Build Support`（含 OpenJDK、SDK & NDK Tools）。本机已就位，无需再装。
2. **克隆仓库**，`Packages/com.unity.xr.picoxr` 会随仓库一起来（不要单独去官网下 SDK，版本会漂）。
3. **首次打开**：Unity 会解析 manifest（首次会拉 XRI/Input System 等 registry 包）→ 等 Package Manager 完成 → 若弹出 PICO Portal 窗口，直接关闭。
4. **仅在具体任务明确授权时运行工程配置**。此操作会写入工程，日常启动已有工程可直接打开：

```powershell
pwsh -File Tools/Build.ps1 -Setup   # 内部先 executeMethod DormFire.EditorTools.DormFireSetup.Run
```

   或在编辑器里：菜单 **DormFire → Setup Project**。

   它做的事：Player Settings（IL2CPP/ARM64/minSdk 29/线性/OpenGLES3 优先）、XR Plug-in Management 绑 `PXR_Loader` 到 Android、导入 XRI Starter Assets、生成 `Assets/DormFire/Scenes/DormFire_Training.unity`（XR Interaction Manager + XR Origin + PXR_Manager + 占位地面）、写入 Build Settings。
5. **（需要平台服务时）** 去 PICO 开发者平台创建应用，拿 **App ID** 填进 `PICO → Platform → Platform Setting`；不填会导致真机安装后「版权校验不通过：签名非法」。纯离线训练可不接平台服务。

---

## 4. 工程配置基线

| 分类 | 项 | 值 |
|---|---|---|
| Player | Company / Product | DormFire Studio / DormFireVR |
| | Package Name | `com.dormfire.dormfirevr` |
| | Version | 0.1.0（构建号随提交递增） |
| | Minimum API | Android 10 (API 29) |
| | Target API | Automatic (highest installed) |
| | Scripting Backend | IL2CPP（**必须**） |
| | Target Architectures | ARM64 only（**必须**，SDK 3.1.0 起强制 64 位） |
| | Active Input Handling | Input System Package (New) |
| | Color Space | Linear |
| | Stereo Rendering | Single Pass Instanced |
| | Run In Background | ✔（Unity 6 下 Project Validation 会检查） |
| | Graphics API | OpenGLES3 优先，Vulkan 备选（见 9.1） |
| XR | Plug-in Management (Android) | 仅启用 **PICO**（PXR_Loader）；**不要**同时启用 OpenXR 插件 |
| | Init Manager On Start | ✔ |
| Quality | 目标帧率 | 72（Neo 3 默认），MSAA 4x，VSync 关 |
| 场景 | PICO XR 组件 | Neo 3 Android XR 运行场景（含进入 XR 的启动或加载场景）需有有效的 `PXR_Manager`。Windows 独立键鼠场景无需该组件，共用场景的 Windows 入口不激活该组件。 |
| | Build Settings | `DormFire_Training.unity` 在 index 0 |

用 **PICO → Project Validation** 检查 Required 项。发现问题先报告。只有具体任务明确授权后才可执行 **Fix All**，并核对变更范围。Required 项须在 Android 交付前通过。

---

## 5. 构建

### 5.1 命令行（推荐，CI 同款）

```powershell
# 构建 APK（默认输出 Builds/Android/DormFireVR-0.1.0.apk）
pwsh -File Tools/Build.ps1

# 指定产物路径
pwsh -File Tools/Build.ps1 -ApkPath D:\tmp\df-test.apk
```

底层就是：

```
Unity.exe -batchmode -quit -nographics -projectPath <repo> -buildTarget Android ^
  -executeMethod DormFire.EditorTools.BuildScript.Build -logFile Logs\build-<ts>.log
```

退出码非 0 或日志出现 `BUILD_FAILED` / `error CS` 即视为失败（`Build.ps1` 已做判定）。

### 5.2 编辑器内

`File → Build Settings`（平台 Android、场景已列）→ `Build`；或菜单 **DormFire → Build Android APK**。

### 5.3 首次构建耗时

IL2CPP 首次全量编译约 6–15 分钟（CPU 相关），之后增量 1–3 分钟。产物 ~90–160 MB（含 PICO 运行库），AAB 不用于一体机侧载。

---

## 6. 部署到 Neo 3

```powershell
adb devices -l                      # 确认设备在线（USB 调试需在头显「开发者选项」打开）
adb install -r -g Builds\Android\DormFireVR-0.1.0.apk
adb shell monkey -p com.dormfire.dormfirevr -c android.intent.category.LAUNCHER 1
adb logcat -s Unity PXR PXR_Loader AndroidRuntime   # 只看相关日志
```

- `-g` 预授全部运行期权限，省去头显内点授权。
- 启动黑屏先看 `adb logcat -s AndroidRuntime Unity`：`UnsatisfiedLinkError` 多为架构错（不是 ARM64）或 PUI 过低。
- 卸载：`adb uninstall com.dormfire.dormfirevr`。

---

## 7. 版本控制

- 仓库根就在 Unity 工程根；`.gitignore` 已排除 `Library/ Temp/ Obj/ Logs/ Builds/ UserSettings/ *.csproj *.sln`。
- `Packages/com.unity.xr.picoxr` **要提交**（embedded 包，~293 MB，首次 clone 慢但换来版本确定性）。若仓库体积成为问题，再迁 Git LFS 或改私有 UPM 源。
- 场景/预制体走 Unity YAML 文本合并：`.gitattributes` 已指定 `*.unity/*.prefab/*.asset merge=unityyamlmerge`；需要时用 `UnityYAMLMerge` 作为 merge driver（可选，不配也能正常提交）。
- 暂存、提交、推送和丢弃改动须负责人明确批准。
- 分支：`main` 保可构建；功能分支 `feat/…`；路线 B/C 各建 `release/neo3-sdk30`、`release/neo3-sdk25` 分支（见 9.3）。
- `Refs/` 用于本地参考图。场景依赖的模型、贴图、材质和 `.meta` 放在工程内，确保在其他机器上也能导入。大型源文件按实际需要安排版本管理。

---

## 8. 真机验收门禁

正式发版使用[设备验收模板](Docs/验收记录-模板.md)，注明实际场景和构建版本。按该版本提供的功能验证，范围外项目记为不适用，缺少验证条件的项目记为未测。

### 8.1 上机第一步：读设备身份

```powershell
adb shell getprop ro.product.model
adb shell getprop ro.build.display.id
adb shell getprop | Select-String -Pattern 'pui|PUI'
```

记录 PUI 版本 → 对照第 0.1 节选路线。PUI 是「装了 SDK 但功能不生效」的第一嫌疑。

### 8.2 功能清单（每次发版手测）

| # | 项 | 通过标准 |
|---|---|---|
| 1 | 启动 | 8 s 内进主场景，无黑屏、无 PICO 启动闪屏残留 |
| 2 | 6DoF 头追 | 快速转头无延迟/漂移，边界不丢失 |
| 3 | 双手柄追踪 | 两只手柄位置/朝向正确，无左右互换 |
| 4 | Action-based 输入 | 左摇杆移动、右摇杆瞬转，按版本检查选择、抓放与推拉 |
| 5 | 触觉 | 选择与操作反馈分别测试脉冲（`PXR_Input` 振动族已废弃，走 XRI/XRI Haptics 通道） |
| 6 | 移动与碰撞 | 能通过打开的门，不能穿墙或穿过关闭的门 |
| 7 | 场景切换 | 涉及场景切换时屏变（`PXR_ScreenFade`）不闪、不黑死 |
| 8 | 物件交互 | 按交付范围复测拿放、抽屉收纳、房门开合和中断恢复 |
| 9 | 长时间稳定性 | 连续 30 min 无 OOM/掉帧崩溃（`adb logcat` 无 `FATAL`） |

### 8.3 性能门禁

| 指标 | 阈值 | 采集 |
|---|---|---|
| 帧率 | ≥ 72 fps，1% low ≥ 65 | Unity Profiler（Development Build）/ PDC 实时监测 |
| CPU 主线程 | ≤ 11 ms | Profiler Timeline |
| GPU | ≤ 13 ms | RenderDoc / PICO 性能面板 |
| Draw call | ≤ 120 | Frame Debugger |
| 内存（PSS） | ≤ 1.6 GB | `adb shell dumpsys meminfo com.dormfire.dormfirevr` |
| 温升 | 20 min 不触发降频 | 手感 + `adb shell dumpsys thermalservice` |

低于阈值优先降：实时光 → 烘焙、阴影距离、后处理、贴图尺寸、粒子数量。**不要**靠降分辨率掩盖。

---

## 9. 已知问题与陷阱

### 9.1 图形 API
Neo 3（XR2 Gen1）在旧 PUI 上 Vulkan 有崩溃报告；本工程默认把 OpenGLES3 放首位。若性能验收显示 GPU 瓶颈，再切 Vulkan，并**必须**勾 `Optimize Buffer Discards`（3.2.0 起 Project Validation 会报错）。

### 9.2 不能同时启用两条 XR 路线
PICO XR 插件与 Unity OpenXR 插件同时启用时**只有 PICO 生效**，且容易出现「编辑器预览正常、真机无输入」。本工程只装 PICO XR 路线；要转 OpenXR 需 SDK ≥ 3.3.0 并改查另一套文档。

### 9.3 路线 B/C 的工程隔离
SDK 2.5.0 / 3.0.0 不支持 Unity 6（Unity 6 支持自 3.1.0 起）。经项目负责人批准 SDK 回退并获得具体任务授权后：
1. 新建分支 `release/neo3-sdk30`；
2. `Packages/com.unity.xr.picoxr` 换成对应版本（官方只公开最新版，历史版本需向 PICO 企业支持申请）；
3. Unity 降到 2022.3.62f1，XRI 降到 2.x（XRI 3.x 的 API 在 2022.3 上不可用）；
4. 复用现有场景与交互逻辑，单独验证 SDK 差异对玩家控制和物件操作的影响。

### 9.4 已废弃接口清单（写代码时避开）
`PXR_Input` 的振动/触觉流族（`SetControllerVibration`、`StartVibrateByPHF`、`*HapticStream*` 等 30 项）、`PXR_MotionTracking` 的面部/体感追踪族（27 项）在 **3.2.0 被标记废弃**；`PXR_System` 的 `EnableFaceTracking`、`SetEyeFOV` 等在 changelog 里被列为「不支持」但 API 页仍能搜到 —— 不看不带标记的坑。本工程不依赖这些。

### 9.5 签名与版权校验
PICO 真机安装会校验签名与 App ID 绑定；未在平台登记的应用可能出现「版权校验不通过：签名非法」。解决：平台建应用 → 填 App ID → 用登记过的 keystore 签名（`Player → Publishing Settings` 自定义 keystore，**不要**用 Unity 默认 debug keystore 发交付版）。

### 9.6 中文路径 / 长路径
工程路径保持纯 ASCII（本仓库 `D:\projects\DormFireVR` 已满足）。Unity 对中文路径在 IL2CPP/gradle 阶段偶发失败；`.gitattributes` 与 `core.longpaths=true` 已开长路径。

### 9.7 PICO 的 Required 校验会直接拦构建（实测踩过的三个）
| 报错 | 原因 | 处理 |
|---|---|---|
| `Please use Activity instead of GameActivity!` | Unity 6 默认 GameActivity，PICO 只认 Activity | `PlayerSettings.Android.applicationEntry = Activity`（setup 已设） |
| `Project Keystore needs to be set up.` / `Project Key` | PICO 把自定义 keystore 列为 Required | 启动 Unity 前设置 `DORMFIRE_KEYSTORE_PASS`（可选 `DORMFIRE_KEY_ALIAS`），setup 会在本地生成 `Tools/keys/dormfire-dev.keystore`（仅调试用，已 gitignore，口令不写入仓库） |
| `Unable to sign the application; please provide passwords!` | **批量模式下 Unity 不保留 keystore/alias 密码**，只在当时进程有效 | 构建入口 `BuildScript.Build()` 里重新调用 `DormFireKeystore.Apply(false)`（已实现） |

### 9.8 PXR_Settings 缺失 → AndroidManifest 少 meta-data
PICO 的 build hook 通过 `EditorBuildSettings` config object `Unity.XR.PXR.Settings` 取设置。该 asset 不存在时会抛 `NullReferenceException`（构建仍"成功"），但产物缺 `use.pxr.sdk`、`pvr.sdk.version`、`rendering_mode`、`display_rate` 等 meta-data，真机可能被系统当成非 PICO 应用（黑屏/无手柄）。setup 的 `EnsurePicoSettings()` 会创建 `Assets/XR/PXR_Settings.asset` 并注册，默认 Instancing + 刷新率 Default + buffer discard。验收时用下面命令确认 meta-data 在：

```powershell
$bt='D:\edit\6000.3.21f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\build-tools\36.0.0\aapt2.exe'
& $bt dump xmltree --file AndroidManifest.xml Builds\Android\DormFireVR-0.1.0.apk |
  Select-String -Pattern 'use.pxr.sdk|pvr.sdk.version|rendering_mode|display_rate|gameActivity|activity'
```

### 9.9 版本控制客户端
GitHub Desktop 已装（4.0.0，`%LOCALAPPDATA%\GitHubDesktop`），但**从自动化会话里启动 GUI 进程会被宿主回收**（`notepad` 同样立刻退出），必须在桌面手动打开。仓库本身已就绪：

1. 打开 GitHub Desktop → `File → Add local repository` → 选 `D:\projects\DormFireVR`。
2. 确认当前分支，并查看是否有未提交改动。
3. 获得项目负责人授权后可在此提交或推送。`Tools/SetupGit.ps1` 已配置仓库级身份（`edwrj`）与 Unity SmartMerge。


---

## 10. Neo3 正式发版校验清单

- [ ] `ProjectSettings/ProjectVersion.txt` = 6000.3.21f1 且团队一致
- [ ] `Packages/manifest.json` 中 `com.unity.xr.picoxr` 指向 `file:com.unity.xr.picoxr`，包内 `package.json` 版本 = 3.4.0
- [ ] XR Plug-in Management (Android) 只勾 PICO；Init Manager On Start ✔
- [ ] IL2CPP + ARM64 + minSdk 29 + Linear + Input System
- [ ] Neo 3 Android XR 运行场景有有效的 `PXR_Manager`，Windows 独立入口不激活该组件，Build Settings 场景顺序正确
- [ ] Project Validation：Required 全绿
- [ ] `pwsh -File Tools/Build.ps1` 退出码 0，日志含 `BUILD_OK`
- [ ] 第 8.2 节适用项真机手测通过，其他项目注明原因
- [ ] 第 8.3 节性能门禁达标，数据记入当次设备验收记录
- [ ] 真机 PUI 版本、设备型号记入验收记录（决定路线 A/B/C 的依据）
