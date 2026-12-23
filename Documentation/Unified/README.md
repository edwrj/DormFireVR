# BuildingUnified · 2026-12-19

> 本页前半段记录校园合并时的历史版本。当前入口见[交接页](../TASKS.md)，21 幢连廊与双端结果见[楼体复核](../Bridge21/README.md)。当前按下方 Windows 流程执行。

[当前版本](../TASKS.md) · [指纹与产物路径](../Mainline.json) · [测试摘要](Results.txt)

![从新大厅穿过雨棚看校道](../../Refs/05_宿舍大厅/截图_Unified_Lobby-to-campus.jpg)

Windows 实际运行截图　[正门](../../Refs/04_宿舍正门与雨棚/截图_Unified_PorchStart.jpg) · [从校道看楼群](../../Refs/02_校园与校道/截图_Unified_Campus-return.jpg) · [四楼平台](../../Refs/11_楼梯间与平台/截图_Bridge21_Windows_StairStart.jpg) · [洗衣间](../../Refs/13_洗衣间与盥洗区/截图_Corridor_WetRooms_21-laundry.jpg)

## 最近几次任务在哪里分开

本机 Git 只有 main 和一个工作区。HEAD 为 12 月 12 日的 7464bd7，后续楼群场景和大量脚本还未进入 Git。仅按 Git 提交或目录修改时间找版本会漏掉工作。

| 交付 | 版间差异 | 本次处理 |
|---|---|---|
| [走廊画面菜单](../Corridor/Neo3Display/README.md) | 旧 APK 缺洗浴区和校园，部分文档仍指向更早的双握姿包 | 保留双握姿、手碰撞和菜单。旧包帧率不套用到新版 |
| [洗浴区整合](../Corridor/WetRooms/Integrated/README.md) | 合入两端交互与洗浴区。回归工具仍默认启动此版 | 沿用 14 处洗浴区、320 间和 606 起点。默认回归改读清单 |
| [宁理校园](../NingboTech/README.md) | 独立场景和 Windows 包。Neo3 缓存缺少校园目录 | 仅迁移 NingboTech 场景根节点，移除旧 Campus 背景和碰撞，避免重复楼群 |
| [入口与头梯](../Corridor/Entrances/Results.txt) | 合并前的工程场景、Windows level0 和 APK 的 SHA-256 均符合当次记录。该场景仍用旧室外背景 | 用它保留最新建筑和场景 GUID，接入校园，修正地面及 VR 门槛 |

校园整体下移 0.38 米后，主路高度约 −0.465 米。降低旧门口铺装，给两侧入口补齐铺装碰撞。VR 地面采样覆盖门槛、台阶、平台、坡道及校园地面。旧校园场景和外部 Blender 文件保留作建模资料。

## 复测范围

- Windows 独立包共 539 项通过。键鼠模拟从 606 经侧门、校道、正门和连廊进入另一栋，另测三个快捷起点。320 间按分站逐间入门。交付目录再次运行同一组测试通过。
- 编辑器检查入口 3,373 个点、洗浴区 8,029 个点。XRI 模拟 142 项通过，包括从 6F 至 0F，经侧门走到校道，再上正门台阶、下坡道。首次实走卡在侧门门槛，修正后通过。
- Neo3 使用已有的 PICO 2.5.3 隔离兼容副本，主工程仍是 3.4.0。ARM64 构建 0 错误、5 警告，v2 签名与上一版证书一致。未装机，校园加入后的显示、帧率和手柄体验待真机验证。
- 两端构建前后分别比对 1,301 个工程文件。修正门槛时，构建检查实际拦下了仍用旧 VRPlayer.cs 的两个副本。另测过期基线、旧入口副本、缺少构建凭据的历史包，均被拒绝。

## Windows 日常构建与交接

1. 从工程根目录用 PowerShell 7 运行下列命令。保留本次读到的 Source，发生差异时先比较交接与工作区。默认检查只读，`-Products` 额外核对清单记录的全部产物，追加 -WindowsOnly 只检查 PC 包。没有本机包时可单独检查源文件。

   ```powershell
   git --no-optional-locks status --short --branch
   $start = & ./Tools/Corridor/Mainline.ps1
   $start | Format-List
   ```

2. 从清单 Scene 指向的工程文件继续。保留同名场景的 .meta。隔离制作回写前比较原文件是否被其他任务更新。确认已合入最新工作后，使用开工时的指纹构建候选。无改动复现时可省略 `-Base`。可用 `-Copy` 加隔离工程路径核对副本。

   ```powershell
   & ./Tools/Corridor/BuildAndTest.ps1 -Base $start.Source
   ```

   历史 VR 流程（按需恢复）使用 `& ./Tools/Corridor/Neo3/Rebuild.ps1 -Base $start.Source` 作为兼容环境的冷重建入口，本轮仅做语法检查。当时复用了兼容副本（现已清理），同步 Assets/DormFire、Neo3Startup.cs、CorridorAndroidBuild.cs、CorridorBuild.cs、WetBuild.cs 后运行 CorridorAndroidBuild.Build。Windows 用 CorridorBuild.Build。模拟运行在同版 Win64 验证工程中用 `-batchmode -executeMethod CorridorBuild.Play -suiteVrCheck`，由测试结束编辑器进程。Unity CLI 参考 common-workflows.md 和 build-run-test.md。

3. 两端构建时会检查场景结构，按路径排序并汇总 Assets/DormFire 下所有文件的 SHA-256，包括脚本、资源、场景和 .meta。Windows 的 level0.source 和 APK 旁的 .source 各记录源码指纹与对应文件哈希。平台 SDK、工程设置和外部测试脚本不在这份指纹里，保持现有配置并单独同步测试脚本。

4. Windows 候选包回归和键鼠试玩通过后，将完整 Windows 文件夹放到新的 `Builds/Windows/<版本名>`。版本名以 Building 开头。更新快捷方式目标。用开工指纹推进清单，更新 [TASKS](../TASKS.md) 顶部入口，再复测实际交付目录。确认新包通过后，清理已替代的 Windows 包和本次隔离副本。仅保留最新一份 Neo3 APK 和对应的 .source。微调只在[更新日志](../CHANGELOG.md)写日期、变更和验证结果。

   ```powershell
   & ./Tools/Corridor/Mainline.ps1 -Base $start.Source -Advance $version -WindowsOnly
   & ./Tools/Corridor/Regression.ps1
   ```

   `$version` 为本次新目录名。仅交付 PC 时清单 Android 和 ApkSHA256 为空。以后恢复双端交付时，把同源 APK 和凭据放在 `Builds/Android/<版本名>-Neo3.apk` 和同名 .apk.source，推进时去掉 -WindowsOnly。若已有其他任务推进主线，先将差异合回最新工程并重测。主线检查覆盖上述构建入口，直接在 Unity 使用默认训练场景构建不会经过这些检查。

地图数据 © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)，按 [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/) 提供。
