# 迷你无人机贴墙飞行

> 本页记录当时的画面和测试结果。旧包及回退副本已清理，Windows 试玩链接指向[当前版本](../TASKS.md)。

[从连廊起飞](../../Builds/Windows/BuildingWestGate/从21幢连廊开始.lnk) · [606 室](../../Builds/Windows/BuildingWestGate/DormBuilding.exe) · [测试记录](Results.txt)

按 **F2、↑、回车** 进入无人机设置。第一行按 **→** 开机，按 F2 关菜单。沿连廊按 W 飞到窗边，再按 A 或 D 侧移贴窗。镜头在直径 11 厘米的隐形球心，正撞会停，斜撞沿面滑行。关闭无人机回起飞点。

![Windows 实际贴窗画面](../../Refs/10_连廊/截图_FlightShell_WallClearance.jpg)

- 球半径 55 毫米，接触时额外留 1 毫米。12 厘米净缝与正门栏杆的实测位置可过，4 毫米缝会挡住机身。无独立碰撞体的装饰仍可能切入画面。
- 速度上限为 5–60 km/h。关闭视角限制后鼠标可连续上下翻转。WASD 移动，Shift 加速，右键刹车，空格和 Ctrl 升降。
- Neo3 用右手 B 和右摇杆操作菜单。左摇杆移动，右摇杆升降转向，解锁后按住右握键再上下拨杆翻转。右扳机加速，左扳机刹车。尚未上机验证。
- Windows 复测用 Tools/Corridor/Regression.ps1。单测使用 -batchmode -force-d3d11 -bridgeStart -corridorProbe -flightCheck，设置 CORRIDOR_SHOTS 可重取画面。XRI 使用 CorridorBuild.Play -suiteVrCheck 和 Tools/Corridor/QA/FlightAudit.cs。原始记录在 .utmp/FlightShell。
