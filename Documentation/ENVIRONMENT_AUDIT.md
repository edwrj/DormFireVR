# TASK-008 · 开发环境检查与工具补全

2026-12-12 · C00+ · Windows x64 · DormFireVR main，7464bd7 加当前工作区

**满足 TASK-003 开发条件。** 已用项目当前依赖在隔离副本中完成 C# 编译、空白测试场景保存和重开、Windows x64 开发构建及独立进程测试。未实现玩家，未在灰盒中走动，未运行 TASK-009 生成器。本轮新增软件 0、MCP 0，无持久 PATH、系统或账号变更。

## Windows 开发证据

复制 Assets、Packages、ProjectSettings 至新建的 `%TEMP%\DFVR008`，只在副本内创建 ToolProbe。使用 Unity 6000.3.21f1，Win64 目标，BuildPipeline 显式传入唯一测试场景，Development + AllowDebugging。场景含相机、测试脚本和运行时创建的标准方块。未启用 XR 头显，也未将原工程任何场景加入构建。

| 实测 | 结果 |
|---|---|
| Unity Editor 批处理 | 退出码 0，Input System 1.20.0，构建报告 Succeeded，264,534,700 字节，0 个错误。有 PICO 包 CS0618 旧 API、CS0162 不可达代码等警告，未修改 SDK |
| C# 调试准备 | 生成 Assembly-CSharp.dll 和 .pdb，boot.config 确认 player-connection-debug=1。未实际连接 VS 断点 |
| Windows 独立启动 | ProbeOut/DFCheck.exe，Mono x64，批处理模式、Direct3D 11，退出码 0 |
| 输入 | Input System 创建临时 Keyboard 和 Mouse，注入 W 和鼠标增量 (9, −3)，读取均匹配。实际键鼠焦点、光标锁定、视角手感待 TASK-003 |
| 碰撞 | CharacterController 半径 0.30、高 1.80，沿 +Z 移动 3 m，墙近面 Z=1.90，检测到侧碰并停在 Z=1.52。仅为工具检查参数 |

本机临时目录保留 `Assets/ToolProbe/Editor/ToolchainBuild.cs`、`Assets/ToolProbe/InputProbe.cs`、`build.log`（3731、9686、9699 行）、`player.log`（45 行）及测试产物。临时副本约 1 GiB，本轮自动清理被执行策略拦截。临时文件不入库，系统清理后可能失效。关键输出如下。

```text
TOOLCHECK input=1.20.0
Build Finished, Result: Success.
TOOLCHECK result=Succeeded bytes=264534700 errors=0
TOOLCHECK player=6000.3.21f1 platform=WindowsPlayer keyboard=True mouse=True capsule=True z=1.52 gfx=Direct3D11
```

## 本机工具

以下路径均为本轮解析结果。WindowsApps 中的版本目录会随应用更新变化，日常优先用命令名。

| 工具与实测版本 | 路径 | 核验 |
|---|---|---|
| PowerShell 7.7.0（Codex 当前进程） | `C:\Program Files\WindowsApps\OpenAI.CodexPrimaryRuntime.v26-1209-1414-0_26.1209.1414.0_x64__3k8sg7r9htsxt\dependencies\native\powershell\pwsh.exe` | 实际执行审计脚本 |
| 系统 PowerShell 7.7.1 | `%LOCALAPPDATA%\Microsoft\WindowsApps\pwsh.exe` → `C:\Program Files\WindowsApps\Microsoft.PowerShell_7.7.1.0_x64__8wekyb3d8bbwe\pwsh.exe` | 无配置启动，核对 PSHOME |
| Windows PowerShell 5.1.26100.10248 | `C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe` | 并存，启动通过 |
| Git 2.56.0.windows.3 | `D:\Tools\git\cmd\git.exe` | 仓库状态、HEAD、差异 |
| Python 3.15.1、pip 26.2.2 | `%LOCALAPPDATA%\Python\pythoncore-3.15-64\python.exe` | python 别名解析正常，导入 venv、ssl、tomllib，python -m pip 可用 |
| Node.js v24.21.0、npm 11.19.0 | `C:\Program Files\nodejs\node.exe`、同目录 npm.cmd 和 npm.ps1 | node 表达式和 npm 版本通过 |
| Codex CLI 0.177.1 | `C:\Program Files\WindowsApps\OpenAI.Codex_26.1209.2770.0_x64__2p2nqsd0c76g0\app\resources\codex.exe` | codex --version、mcp list、终端执行可用。未新建付费会话 |
| Unity 6000.3.21f1 (c02631ffc030) | `D:\edit\6000.3.21f1\Editor\Unity.exe` | Win64 Mono 实测；有 IL2CPP 模块，未测 IL2CPP |
| Visual Studio Community 2026 18.12.12412.261 | `D:\Microsoft Visual Studio\2026\Community\Common7\IDE\devenv.exe` | vswhere 确认 Unity 组件，Visual Studio Tools for Unity 18.12.0.0，未启动 IDE |
| MSBuild 18.12.3.55912、.NET SDK 11.0.100 | `D:\Microsoft Visual Studio\2026\Community\MSBuild\Current\Bin\MSBuild.exe`、`C:\Program Files\dotnet\dotnet.exe` | 命令通过，Unity 使用自身编译链 |
| Blender 5.2.1 LTS | `D:\blender\blender.exe` | 后台工厂设置禁用自动脚本，bpy 读取默认场景 3 个对象，正常退出。未测试 FBX 导入 |

## Android 与 PICO

下表相对路径基于 `D:\edit\6000.3.21f1\Editor\Data\PlaybackEngines\AndroidPlayer`。项目包另以仓库根为基准。

| 组件 | 位置与验证 |
|---|---|
| Android SDK | `SDK\platforms\android-36`，`SDK\build-tools\36.0.0`。aapt2 2.20-13193326 可解析已有 APK，apksigner 验证 v2 签名通过 |
| NDK r27c 27.2.12479018 | `NDK\source.properties`，`NDK\toolchains\llvm\prebuilt\windows-x86_64\bin\clang.exe` 返回 18.0.3 |
| CMake | `SDK\cmake\3.22.1\bin\cmake.exe` 返回 3.22.1 |
| Temurin OpenJDK | `OpenJDK\bin\java.exe`、`javac.exe` 均为 17.0.21.1，本轮 JAVA_HOME 仅子进程有效 |
| Unity ADB | `SDK\platform-tools\adb.exe`，1.0.41 / 37.0.3-16887417。启动本机服务、host-features 查询、设备列表 0 行，随后停止本次启动的服务 |
| PATH 另两份 ADB | `D:\Tools\android\platform-tools\adb.exe`（优先）和 `D:\Tools\android\scrcpy\adb.exe` 均为 1.0.41 / 37.0.1-15733141。版本可读，后续 Unity 调试建议固定使用上行完整路径，避免切换版本 |
| PICO / XRI / 输入 | `Packages/com.unity.xr.picoxr/package.json` 为 3.4.0。`Packages/manifest.json` 和 Library/PackageCache 对应包确认 XRI 3.7.0、Input System 1.20.0。未改依赖 |

既有 `Builds/Android/DormFireVR-0.1.0.apk` 为 arm64-v8a、minSdk 29、targetSdk 36，SHA-256 与 BUILDING_SPEC 历史记录一致。本轮未重建 APK，未验证 Neo3 安装、PUI、输入与性能。实验室设备仍是 TASK-002 的依赖，不阻塞 Windows。

## MCP 与安装决策

只提取 `%USERPROFILE%\.codex\config.toml` 和 CLI 清单中的服务名、启用状态，不记录参数、环境变量或凭据。用户配置显式列出 node_repl。CLI 列出 node_repl、cua_repl 已启用，codex_app 已禁用。node_repl 实测 7 × 6 返回 42。启用状态不等于所有服务已连接。未改配置。

- Unity 开发与资料查询可使用本机包源码、编辑器日志和按需查阅官方手册。当前不需要 Unity MCP。
- Blender 后台 bpy 已通。TASK-003 不依赖实时建模，暂不安装 Blender MCP。
- 本地 Git 与文件操作已验证，无远程协作任务，不安装 GitHub、文件管理 MCP，不进行账号授权。
- 未发现阻塞 TASK-003 的缺失或损坏工具，不重复安装 Python、PowerShell、IDE、SDK、插件。

## 工程保护与下一步

开始时 main 已有未提交文档和灰盒、两份 XRI 样例材质修改（Grab Handle Material、Telport Anchor）、未跟踪 PXR 调试资源、Assets/XRI 设置和 ProjectSettings/PackageManagerSettings.asset。保留原样，日后提交前单独确认归属。Assets、Packages、ProjectSettings 共 2,075 个文件前后路径及 SHA-256 比对无差异，灰盒 [43 项清单](TASK-009/assets.sha256) 全部一致。

TASK-003 具备开发条件。待正式派发后验证真实键鼠、视角旋转、C_Ground 起点、门洞与阳台通行、独立版及调试器附加。本轮没有派发 C02 或授权改动玩家、输入和构建配置。
