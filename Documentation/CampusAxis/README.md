# 宁理校园与 20、21 栋

> 本页记录当时的画面和测试结果。旧包及回退副本已清理，Windows 试玩链接指向[当前版本](../TASKS.md)。

[606 开始](../../Builds/Windows/BuildingWestGate/DormBuilding.exe) · [校道开始](../../Builds/Windows/BuildingWestGate/从校道看宿舍.lnk) · [宿舍楼](../../Refs/02_校园与校道/截图_CampusAxis_DormAxis.jpg) · [校园](../../Refs/02_校园与校道/截图_CampusAxis_CampusAxis.jpg) · [视距与加载](../../Refs/23_设置与操作界面/截图_CampusAxis_Distances.jpg) · [鼠标控制](../../Refs/23_设置与操作界面/截图_CampusAxis_Mouse.jpg)

用 WASD 走动，鼠标环视，Shift 慢走。按 F2 打开设置，点击左右箭头或在选项上滚动滚轮，也可用方向键选择和调整。关闭菜单时保存。要从空中看校园，在「无人机设置」打开迷你无人机，F2 退出菜单后用 WASD 飞行、鼠标转向、Shift 加速、右键刹车。关闭无人机回到原地。

| 选项 | 默认 | 可调范围与作用 |
| --- | --- | --- |
| 远景视距 | 800 米 | 100–2,000 米，控制相机最远可见距离 |
| 植被与街具加载距离 | 250 米 | 50–1,000 米。按 24 米网格开关树木、路灯和街具渲染，保留碰撞与常驻网格。受远景视距限制 |
| 寝室预加载距离 | 6.5 米 | 3.5–12 米。按所在楼层和门口距离加载相邻寝室预览，最多六间。实际进门沿用原有交互和物件状态 |
| 垂直视野 | 70° | 55–95°。飞行时随速度在此基础上扩大 |
| 鼠标 | 100% | 水平、垂直、拖动物件、无人机独立调节，10%–300%。上下反转仅用于环视和飞行 |

## 制作说明

校园取自本机 `D:\gptproject\NingboTech\deliver\Campus_Axis\NingboTech_Axis.blend`。剔除旧 05 Kaiwu 宿舍壳和 05B 参考集合，保留 Corridor 主线的连廊、驿站、通道路灯和 320 个房间入口。Unity 使用共享网格、顶点色、五种叶片贴图和重新烘焙的地面阴影。Blender 合并版放在同级 Campus_Axis_Dorm 目录，供查看静态建筑与原校园材质。可操作的室内和动态加载以 Windows 版为准。

日常构建沿用[主线流程](../Unified/README.md)，无需重做校园。若更新外部校园，先同步隔离工程，使用 [Tools/NingboTech](../../Tools/NingboTech/) 中的转换工具。

1. 设置 DORM_WORK 为隔离 Unity 工程根目录，DORM_OUT 为新的 Blender 输出目录。AXIS_MODE 设为 site，Blender 后台打开源场景，依次执行 fuse.py 和 axis_leaves.py 生成 site.bin 和 leaves.bin。
2. 在隔离工程准备常用的 CorridorBuild、WetBuild、回归脚本，并将 Kaiwu.cs、DormSnapshot.cs、AxisLeaves.cs 放入 Assets/Editor，ProjectShade.shader 放入 Assets。以 D3D11 运行 Kaiwu.Axis。确认来源与主线未分叉后回写场景、Axis 资产和材质、阴影，保留原 GUID。
3. 将 AXIS_MODE 设为 blend，重新打开源场景运行 fuse.py，读取 wings.bin 生成静态合并版。check_blend.py 检查每栋 160 个外立面并渲染。请保留原始校园文件。

地图数据 © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)，按 [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/) 提供。

## 验证

2026-12-22　Windows 候选包及[交付包](Windows.txt)分别通过 12 组共 623 项自动化检查。独立进程模拟键鼠，逐间进入 320 间寝室，并检查跨楼、无人机、设置读写、鼠标轴向和细节开关。校园视图为测试相机取景。未逐路走查全校，未测不同硬件帧率。未构建 VR。
