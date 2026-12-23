# 20、21 栋入口与头梯 · 2026-12-19

> 本页记录当时的画面和测试结果。旧包及回退副本已清理，Windows 试玩链接指向[当前版本](../../TASKS.md)。

> 合并前的入口版本。请从[当前交接](../../TASKS.md)继续。下方场景链接指向持续更新的工程文件。

[十组实拍对照](index.html) · [全景](../../../Refs/03_宿舍楼外立面与屋顶/截图_Corridor_Entrances_Overview.jpg) · [Windows 正门起步](../../../Builds/Windows/BuildingWestGate/从大厅正门开始.lnk) · [Windows 上四楼](../../../Builds/Windows/BuildingWestGate/上楼看四楼平台.lnk) · [606 起步](../../../Builds/Windows/BuildingWestGate/DormBuilding.exe)

从正门起步时，直走上台阶，或从右边的坡道上平台。进门后右侧楼梯上到 1F 连廊，向右进 21 栋。也可从室外沿右侧楼体绕过小门和玻璃梯间，走三阶台阶直接进入 0F 走廊。用第二个快捷方式从三楼半往上走，迎面是 4F，右边进走廊，左边能看到双人寝门。键鼠操作沿用 WASD 和鼠标。快捷方式指向本机目录，移动后可在 exe 后加 `-porchStart` 或 `-landingStart`。

## 对照范围

- 图 1、7 是同一侧门。图 2、3、4 分别从平台、门洞和上行梯段看头梯。图 5、6、8 对照正门平台、玻璃雨棚及坡道。图 9、10 串起右手边 21 栋、连廊下通道和玻璃梯间。照片保留在本机 `Refs/04_宿舍正门与雨棚、06_宿舍侧门、07_21栋桥下夹道、11_楼梯间与平台`，不打包。
- 沿用楼层编号 0F 至 6F 和层高 3.4 米。按照片估算门洞墙厚 0.30 米、椭圆牌中心距平台 2.23 米、室内外高差 0.46 米。两栋的头梯按镜像处理，1F 至 6F 双人寝只做门和上亮窗。洗衣房仅在 21 栋外侧做门、短檐和台阶。走廊尽端侧门与大厅玻璃门固定敞开，尾梯端沿用旧版。楼内原有洗浴区不变。

## 验证与复现

[Windows 起步画面](../../../Refs/04_宿舍正门与雨棚/截图_Corridor_Entrances_PorchStart.jpg) · [四楼起步画面](../../../Refs/11_楼梯间与平台/截图_Bridge21_Windows_StairStart.jpg) · [测试摘要](Results.txt)

Windows 独立包常规 505 项、快捷入口另 10 项通过。包含模拟键鼠连续上下楼、走两栋楼的侧门、走正门台阶和坡道、从大厅上连廊进 21 栋。320 间逐间入门按分站验证。编辑器另测入口、桥下通道、连廊和公共洗浴区。XRI 模拟 108 项通过，含 6F 与 5F 头梯往返。Neo3 沿用已有隔离兼容副本，同步后核对 236 项资源及元数据。ARM64 构建 0 错误、9 警告，APK v2 签名通过。未安装、未测真机帧率和显示。

- 以 [Corridor 场景](../../../Assets/DormFire/Scenes/DormBuilding_Corridor.unity) 为准。Windows 使用 [BuildAndTest.ps1](../../../Tools/Corridor/BuildAndTest.ps1)，Neo3 使用 [Rebuild.ps1](../../../Tools/Corridor/Neo3/Rebuild.ps1)。本次使用既有 Neo3 隔离环境，冷重建脚本仅做语法检查。主工程 SDK 仍为 3.4.0。
- 需要重做入口时，在已同步的隔离副本把 [EntranceBuild.cs](../../../Tools/Corridor/EntranceBuild.cs)、CorridorBuild.cs 和 WetBuild.cs 放到 Assets/Editor，Unity 6000.3.21f1 Win64 批处理执行 `EntranceBuild.Bake`。它会重建入口并校验，在副本 Entries 下出图。只有已含新版洗浴区及连廊的 Corridor 场景才适用。保留原 Commons prefab、AllRooms 母版、独立校园场景及 BuildingWetRooms 旧包。
