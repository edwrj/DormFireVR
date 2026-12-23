# 宁理校园融合版 · 2026-12-18

> 本页记录当时的画面和测试结果。旧包及回退副本已清理，Windows 试玩链接指向[当前版本](../TASKS.md)。

> 校园外景已并入[楼群主线](../TASKS.md)。本页保留原独立场景、Blender 外景及当时的验证记录。

[Unity 场景](../../Assets/DormFire/Scenes/DormBuilding_NingboTech.unity) · [楼外起步](../../Builds/Windows/BuildingWestGate/从校道看宿舍.lnk) · [21 栋 606 起步](../../Builds/Windows/BuildingWestGate/DormBuilding.exe) · [双楼渲染](../../Refs/03_宿舍楼外立面与屋顶/截图_NingboTech_Blender.png) · [全校](../../Refs/02_校园与校道/截图_NingboTech_Campus.jpg) · [东区](../../Refs/02_校园与校道/截图_NingboTech_District.jpg) · [大门](../../Refs/04_宿舍正门与雨棚/截图_NingboTech_StreetStart.jpg) · [阳台](../../Refs/19_606寝室/截图_NingboTech_606.jpg)

原地图和 Blender 融合版分别位于 D:\gptproject\NingboTech\deliver 和其子目录 Dorm20-21。静态 Blender 场景使用与游戏相同的 320 个外壳，Windows 版按需加载室内。默认仍从 21 栋 606 开始，启动参数 -kaiwuEntrance 可从校道面向宿舍正门开始。

## 定位与取舍

使用地图开物园 20 舍 744188626 和 21 舍 744188625 的中心及长轴。校园局部米制中点为 (374.5135, 25.3375)，长轴约为 −6°。Unity 沿用本地宿舍坐标，21 栋在 Z=0，20 栋在 Z=−40，楼层、房间与连廊均不缩放。删除新场景中原 Campus 网格及其树木、地面和街区碰撞，地图内移除两栋占位楼。为保留较长的宿舍楼，局部修改校道、学府路及树灯位置，菜鸟驿站沿进深缩为 78%。周边楼宇保留地图原有外景功能。

## 构建及验证

- 在独立副本按[走廊说明](../Corridor/README.md)配置测试脚本。仅构建现有场景时，将 Tools/NingboTech/Kaiwu.cs 放进副本 Assets/Editor，Unity 6000.3.21f1 批处理指定 Win64、D3D11 和 Kaiwu.Build，输出 CampusWindows。无需修改构建列表。
- 从原地图重做时，设置环境变量 DORM_WORK 指向副本根目录，DORM_OUT 指向新的输出目录。将 Tools/NingboTech 的两个 C# 文件和 ProjectShade.shader 放到副本 Assets/Editor。先执行 DormSnapshot.Export。在副本根目录使用 NingboTech 的 .venv 运行 roads.py 并传入 NingboTech 根目录。用 Blender 5.2 后台打开原版 NingboTech.blend 并执行 fuse.py，再回到 Unity 副本运行 Kaiwu.BakeBuild。保留已有的 Daylight.shader 与 KaiwuEntrance.cs。用 Blender 打开融合版执行 check_blend.py 可复验并渲染。
- [复测记录](Results.txt) 来自独立包的 -corridorProbe、-corridorProbe -kaiwuEntrance 和 -roomsProbe。首条路线从 21 栋 606 经楼梯到连廊，下到门厅穿出校道，再原路返回并进 20 栋 606 抓书。第二条从街边进大厅上楼。320 间开门使用分站测试。未遍历全部校园路线，未测本版 XRI 或 Neo3，未修改 APK。

地图数据 © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)，按 [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/) 提供。
