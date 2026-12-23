# TASK-011-CLI · Unity 官方工具接入与验收

2026-12-13 · C00+ · 用户本次 TASK-011 在本仓库以 TASK-011-CLI 登记。既有 [TASK-011 楼群交付](TASK-011/README.md) 保持原编号与目录。

**通过。** Unity CLI 直连原工程 Editor 成功，当前项目和层级可读，Console 与编译检查通过。独立未保存场景中的对象创建、删除及原场景恢复均通过。未保存原场景，未改玩法，未执行 Setup、Fix All 或版本升级。

## 只读检查与保护

- main，HEAD 7464bd7。开始前 git status -uall 有 353 条未提交路径，含灰盒、Windows 控制、VR、楼群、XRI 示例材质、PXR 调试资源、项目设置与文档。未配置 Git remote，stash 为 0。不能依赖 HEAD 恢复未跟踪资产。
- 备份根目录 `D:\projects\DormFireVR-Backups\T011CLI-20261213`。安装前完成 history.bundle 全部引用备份及 git bundle verify；Before/ 包含 Assets、Packages、ProjectSettings、Documentation、Docs、Refs、Tools（不含 keys）、UserSettings 与根目录源文件。2,387 项逐文件 SHA-256 比对通过。未包含缓存、构建产物、密钥和生成的 IDE 工程。另保存 status-before.txt、sha256.txt 和包变更 pipeline.diff。此备份在同一台电脑。
- 检查时 PATH 和默认安装目录无独立 Unity CLI。Codex CLI 0.177.4 的初始插件列表、缓存、用户配置、工程依赖和源码中未发现 Unity 插件或旧 Unity MCP。MCP 清单有 node_repl、cua_repl，codex_app 禁用。存在独立 forma-3d 相关 npm 启动器，未发现其作为本项目 Unity MCP 的配置。未改这些工具。
- ProjectVersion.txt 与本机 `D:\edit\6000.3.21f1\Editor\Unity.exe` 一致，修订 c02631ffc030。官方插件及 Pipeline 均要求 Unity 6.0 或以上，本机版本符合要求。未使用 CLI 推荐的更新版本。

## 安装明细

| 组件 | 结果与路径 |
|---|---|
| [Unity CLI](https://docs.unity.com/en-us/unity-cli/use-unity-cli) | 1.3.0，使用 [官方 PowerShell 安装器](https://unity.com/install.ps1)，校验下载哈希，Windows Authenticode 为 Valid，签名 Unity Technologies SF。安装于 `%LOCALAPPDATA%\Unity\bin\unity.exe`，用户 PATH 增加该目录，未进行全客户端自动设置 |
| [Unity 官方 Codex 插件](https://github.com/Unity-Technologies/unity-agent-plugin) | 使用 codex plugin marketplace add Unity-Technologies/unity-agent-plugin 后执行 codex plugin add unity@unity-agent-plugin。0.1.10-beta，installed 与 enabled 均为 true。缓存位于 `%USERPROFILE%\.codex\plugins\cache\unity-agent-plugin\unity\0.1.10-beta` |
| [Unity Skills](https://docs.unity.com/en-us/ai/unity-plugin/about-unity-plugin) | 插件以 using-unity 索引提供 35 个主题目录，包括 XR、物理和包管理。另用 unity skill install codex --skill 分别安装 unity-cli、unity-pipeline 至 `%USERPROFILE%\.agents\skills`，作为直接入口。没有重复平铺全部主题。现有 Codex 会话的技能菜单可能需新会话刷新 |
| [Unity Pipeline](https://docs.unity.com/en-us/unity-cli/unity-pipeline/unity-pipeline-package) | 负责人批准后执行 unity pipeline install --project-path D:/projects/DormFireVR --no-skill，技能按上行单独安装。manifest 新增 com.unity.pipeline 1.1.0，锁文件新增该包及 com.unity.nuget.mono-cecil 1.11.6、com.unity.nuget.newtonsoft-json 3.2.2，既有依赖版本未变 |
| 连接方式 | CLI 直接访问本机 Editor，不装第三方 Unity MCP。CLI 账号状态未登录，本次本地操作均可用。未进行账号授权、云服务或付费操作 |

## 原工程实测

本次通过 unity open 指定原版本路径打开。Editor 实例 11736，本地端口 7800，仅为本轮观测值。始终通过项目路径定位，后续不要写死 PID 和端口。编辑器留在编辑状态，未进入 Play Mode。

| 项目 | 观测 |
|---|---|
| 项目读取 | editor status 为 ready，6000.3.21f1。script eval 返回 D:/projects/DormFireVR/Assets |
| 场景 | 仅打开 Assets/DormFire/Scenes/DormRoom_Graybox.unity，isDirty=false。一个根 DormRoom_Graybox，含根共 421 个 GameObject |
| 直接子组 | Decor、Shell、Entrance、Balcony、Beds、Anchors、Lighting、Main Camera。Beds 下 4 个子项，Anchors 下 4 个 |
| 测试对象 | 首次临时场景前置检查过严，未创建对象即退出，清理后原层级不变。改用活动场景身份、空路径和空根校验。再次在全新 Additive 空场景创建 DFVR_T011_CLI_Transient_Probe，核实唯一根对象，立即删除，确认根数归零，关闭临时场景并恢复原活动场景 |
| 完整性 | createdInScratch、destroyed、scratchClosed、activeRestored 全部为 True，sceneCount=1、dirty=False。两次完整层级 JSON（不含组件列表）SHA-256 均为 7075DA7D81D179F008269BBABF75B6C450EB8EA31F6C3B41F75E532FD7E0F024 |
| Console 与编译 | 测试前后均 0 错误、135 警告、1 日志。135 条警告均指向 com.unity.xr.picoxr，其中 CS0618 占 77 条。脚本编译状态 idle、failed=false、compilationFailed=false，启动日志未见 error CS。未清空 Console，未修改 SDK。未做平台构建或真机验收 |

本机证据位于备份根目录 Work/ 下的 editor-result.json、compile-result.json、console-result.json、probe-result.txt、tree-before.json 和 tree-after.json。原始编辑器日志仅供本机诊断，不外发账户信息。

## 文件差异与遗留

- 原有 Assets、ProjectSettings、Packages 共 2,266 个文件，哈希仅两份获准的包文件变化。TASK-009、010、楼群、训练场景、XR、Input System、PICO SDK、XRI 均保留。未恢复覆盖任何原场景。
- 打开时已有 Temp/__Backupscenes/0.backup，先另存为 EditorRecovery/0.backup。Unity 恢复流程产生未跟踪的 Assets/_Recovery.meta、Assets/_Recovery/0.unity 与其 .meta。恢复场景与备份哈希均为 1B704C89398744FFA8ECB5C87A2A8520177E70443CFA8D10F80C462C5B8E631E。未纳入构建，保留待确认，勿随工具变更批量提交。
- Unity 自动更新本地 UserSettings/EditorUserSettings.asset 和 UserSettings/Layouts/default-6000.dwlt（Git 忽略）。本次文档为本报告及 TASKS、HANDOFF、CHANGELOG、TEST_REPORT。未暂存或提交。
- 后续多会话在台账登记写权限。只读检查可使用下列命令。对场景或资产有写入的命令仅由占用者执行。无需在仓库中存储端口或令牌。

```powershell
$cli = "$env:LOCALAPPDATA\Unity\bin\unity.exe"
$project = 'D:\projects\DormFireVR'
& $cli pipeline editors
& $cli command --project-path $project editor status
& $cli command --project-path $project scene list_open
& $cli command --project-path $project scene get_hierarchy --depth 1
& $cli command --project-path $project console status
& $cli command --project-path $project script recompile_status
```

命令依据为本机 unity-cli/SKILL.md、references/common-workflows.md、unity-pipeline/SKILL.md 和 Pipeline 1.1.0 Documentation~ 的 connectivity.md、commands/scripts.md、scenes.md、gameobjects-and-components.md、editor-lifecycle-and-observability.md、runtime.md、build-and-compilation.md。
