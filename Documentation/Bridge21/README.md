# 21 幢连廊和内院 · BuildingBridge21

> 本页记录当时的画面和测试结果。旧包及回退副本已清理，Windows 试玩链接指向[当前版本](../TASKS.md)。

2026-12-19　[实拍对照与走查](index.html) · [验收记录](Results.txt) · [当前主线](../Mainline.json) · [楼群场景](../../Assets/DormFire/Scenes/DormBuilding_Corridor.unity)

![从 21 幢出发，经过连廊走向 20 幢的 Windows 画面](../../Refs/10_连廊/截图_Bridge21_Windows_BridgeStart.jpg)

## 试玩

- [从 21 幢连廊开始](../../Builds/Windows/BuildingWestGate/从21幢连廊开始.lnk) 后直行，左手边是大厅楼梯，右边是内院。一直向前可到 20 幢 106 门前。
- [从 21 幢桥下开始](../../Builds/Windows/BuildingWestGate/从21幢桥下开始.lnk) 后穿过两墙之间的夹道，在驿站前左转，再沿 20 幢夹道回到校道。
- [从 606 开始](../../Builds/Windows/BuildingWestGate/DormBuilding.exe) 保留原出生点。WASD 移动，鼠标环视，Shift 慢走。保留整个 Windows 目录。另有[校道、正门和四楼起点](../TASKS.md)。
- Neo3 独立 APK（旧包已清理） 与 Windows 采用同一份楼群。两个新起点只用作 Windows 快捷入口。头显仍从 606 开始。

## 建筑调整

楼层沿用工程编号，地面为 0F，实拍二层是 1F。11 张照片的顺序、朝向和新旧画面可在[本地对照页](index.html)查看。可在[地点图册](../../Refs/index.html)搜索 Bridge21 查看原图。对照页采用估计机位，隐藏面、进深和楼外尺寸按原地图及照片推断。

| 视角 | 对应调整 |
|---|---|
| [2](../../Refs/10_连廊/截图_Bridge21_Final_02.jpg) 和 [3](../../Refs/10_连廊/截图_Bridge21_Final_03.jpg) | 两栋 106 门中心横向错开 0.94 米。保留原门位，短墙垛分别收口。共用桥面沿 X = 16.80 米的直线贯通，标高 3.40 米。方格吊顶接筒灯顶面，两侧楼梯在平台转向。补齐黑色踢脚线、护栏、展板、消防柜和水桶。 |
| [7](../../Refs/07_21栋桥下夹道/截图_Bridge21_Final_07.jpg)、[5](../../Refs/07_21栋桥下夹道/截图_Bridge21_Final_05.jpg) 和 [1](../../Refs/07_21栋桥下夹道/截图_Bridge21_Final_01.jpg) | 从校道向内依次经过 21 幢入口、过梁、窗罩。收窄大厅侧墙，桥下留出连续夹道。补齐侧门、风管弯头、机架、井盖和停放车辆。洗衣店招高于雨棚。 |
| [4](../../Refs/08_20栋桥下夹道/截图_Bridge21_Final_04.jpg) | 另一侧对应开物 20 舍。保留不同的造型店门面和标牌，避开通行带移动原路灯及碰撞体。 |
| [8](../../Refs/10_连廊/截图_Bridge21_Final_08.jpg)、[9](../../Refs/10_连廊/截图_Bridge21_Final_09.jpg) 和 [11](../../Refs/10_连廊/截图_Bridge21_Final_11.jpg) | 两段桥跨共有四处四格窗。校道侧和内院侧视线相反。补青绿栏杆、白色挑沿和首层弧形窗罩。保留低屋面，在驿站与附房之间留院。只调整本场景的驿站和碰撞，独立校园资源保留。 |
| [6](../../Refs/04_宿舍正门与雨棚/截图_Bridge21_Final_06.jpg) 和 [10](../../Refs/11_楼梯间与平台/截图_Bridge21_Final_10.jpg) | 正门石材台阶、花坛和侧墙收边。半层平台补护栏、窗台和侧墙标志。坡道仍可通行。 |

从[鸟瞰](../../Refs/03_宿舍楼外立面与屋顶/截图_Bridge21_Final_Aerial.jpg)、[屋顶](../../Refs/03_宿舍楼外立面与屋顶/截图_Bridge21_Final_Roof.jpg)、[大厅](../../Refs/05_宿舍大厅/截图_Bridge21_Final_Foyer.jpg)和[两侧首层](../../Refs/07_21栋桥下夹道/截图_Bridge21_Final_Ground21.jpg)复查了开间、楼板和收口。不同楼层采用共用的阳台外观。进入寝室后切换到原可交互内装。室外车辆、设备、标牌和服务门属于静态外观，照片中的阴雨天气和临时杂物未做复刻。

## 本轮验收

- 编辑器保存后重开，桥面三条线 1,203 个支撑点通过。另查 7,055 个桥面、楼梯和桥下通路采样点、16 条窗线、42,675 个走廊与院路采样点，以及 320 间楼板、两栋屋面、窗前护栏、入口和 14 处洗浴区。详见[数据](Results.txt)。
- Windows 独立包和交付目录分别通过同一组 **562 项**。用模拟键鼠从 21 幢 606 连续走到 20 幢 606 并拿起本子。另按走廊分站逐间入门 320/320，检查外观隐藏与恢复，18 间朝院首层房间的玻璃碰撞均保留。
- XRI 编辑器模拟 **174 项通过**。模拟头显与双手柄经两条夹道、内院、正门、双侧转角楼梯和连廊两端。无真机帧率结论。
- 主工程保留 Unity 6000.3.21f1、PICO SDK 3.4.0 和原始配置。Neo3 使用现有 PICO 2.5.3 隔离环境，ARM64、IL2CPP，v2 验签通过，签名证书与 BuildingUnified 相同。两端构建前后比对 1,367 个源文件。场景 GUID 为 `ca29b67016c70774283827e7c8c25c6b`。
- Android 构建 0 错误、9 条警告，涉及平台 appID、手部轮廓着色器和 4 个原生库的 16 KB 对齐。Windows 日志也有现有着色器警告，编辑器退出时有 XR 子系统提示。详见[日志摘录](Results.txt)。本机两次 ADB 检查均未发现设备。Neo3 安装、双眼画面、6DoF、手柄、触觉、帧率及温升待真机验证。

## 制作记录

沿用[双端构建与交接流程](../Unified/README.md)，开工先查 Git 工作区，再运行 `pwsh -File Tools/Corridor/Mainline.ps1 -Products`。后续以当时的清单和工作区为准。复测已保存的场景，在同步过的 Windows 隔离副本中运行 `BridgeReview.After` 即可。仅在确需重生成建筑时使用 `BridgeReview.Bake`。这两个方法另需将 [BridgeReview.cs](../../Tools/Corridor/BridgeReview.cs) 和 [EntranceBuild.cs](../../Tools/Corridor/EntranceBuild.cs) 复制到隔离副本的 Assets/Editor。

本轮接续[暂停候选](Paused.md)。复查发现首层 18 个外观网格和院内绿化共用了同名资产。现将首层独立保存为 `BridgeGroundBay`。两端构建都检查 302 个阳台、18 个首层开间的相对位置、实际尺寸、网格引用及外墙接触阴影。相对 BuildingUnified 的[资产差异](Final/asset-delta.csv)共修改 23 项、新增 66 项，无删除。另有 [8 项工具差异](Final/tool-delta.csv)，其中测试与构建脚本不计入主线 Source。

地图数据 © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)，按 [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/) 提供。
