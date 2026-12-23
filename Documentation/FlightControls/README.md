# 无人机设置与倒飞

> 本页记录当时的画面和测试结果。旧包及回退副本已清理，Windows 试玩链接指向[当前版本](../TASKS.md)。

[连廊起飞](../../Builds/Windows/BuildingWestGate/从21幢连廊开始.lnk) · [606 室](../../Builds/Windows/BuildingWestGate/DormBuilding.exe) · [本轮结果](Results.txt) · [回到交接页](../TASKS.md)

## 从连廊试一次倒飞

1. 按 **F2** 打开游戏设置，按 **↑** 选中最后一行「无人机设置」，按 **→** 进入。此时仍在步行。
2. 在「迷你无人机」一行按 **→** 开机。按 **↓** 选中「速度上限」，用左右键调速。再按 **↓** 选中「视角限制」，用左右键切到「关」。按 **F2** 关闭菜单。
3. 向上或向下移动鼠标，越过垂直方向，直到地板出现在头顶。松开鼠标就会保持倒立。按住 **W** 向画面前方飞，**Shift** 加速，松开滑行，按住鼠标右键刹车。
4. 再转半圈即可回正。也可以在设置里重新打开视角限制，让视角在原地扶正。关闭「迷你无人机」会回到起飞点。

![速度设为 30 km/h，解锁俯仰](../../Refs/23_设置与操作界面/截图_FlightControls_FlightFree.jpg)

**速度上限**从 5 到 60 km/h，每档 5 km/h，默认 60 km/h。速度条按当前上限显示。**视角限制**默认开启，关闭后可以连续翻转。开菜单时悬停，关菜单时保存偏好。重新进入游戏仍从步行开始。

![连廊倒立悬停，速度表保持正向](../../Refs/10_连廊/截图_FlightControls_FlightInverted.jpg)

## 操作对照

| 动作 | Windows | Neo3 |
| --- | --- | --- |
| 打开或关闭菜单 | F2 | 右手 B |
| 选择并进入无人机设置 | ↑，再按 → 或回车 | 右摇杆向上，回中，再向右拨 |
| 选行、修改 | 上下选行，左右修改 | 右摇杆上下选行，左右修改，拨动后回中 |
| 返回上一级 | 选末行，按回车或左右键 | 选末行，左右拨动 |
| 移动 | WASD | 左摇杆，受限时水平飞行，解锁后跟随视线 |
| 转向 | 鼠标左右 | 右摇杆左右 |
| 解锁后翻转 | 鼠标上下 | 按住右握键，右摇杆上下 |
| 升降 | 空格上升，Ctrl 下降 | 松开右握键，右摇杆上下 |
| 加速、刹车 | Shift、鼠标右键 | 右扳机、左扳机 |

[主菜单](../../Refs/23_设置与操作界面/截图_FlightControls_FlightMenu.jpg) · [60 km/h 档](../../Refs/23_设置与操作界面/截图_FlightControls_FlightSettings.jpg) · [连廊加速](../../Refs/10_连廊/截图_FlightControls_FlightBridge.jpg) · [VR 模拟菜单](../../Refs/23_设置与操作界面/截图_FlightControls_VrSettings.png) · [VR 模拟倒立](../../Refs/19_606寝室/截图_FlightControls_VrInverted.png)

## 复测

按[双端流程](../Unified/README.md)构建，以 `Tools/Corridor/Regression.ps1` 测试交付目录。拍摄 Windows 截图时设置 `CORRIDOR_SHOTS`，从开发包运行 `-batchmode -force-d3d11 -corridorProbe -flightCheck -bridgeStart`。碰撞压力测试直接向位移检测传入 24 m/s，超过玩家设定的最高速度。

XRI 模拟使用 `CorridorBuild.Play -suiteVrCheck` 和 [FlightAudit.cs](../../Tools/Corridor/QA/FlightAudit.cs)。模拟画面来自 Win64 编辑器。Neo3 兼容包沿用隔离的 PICO 2.5.3，主工程仍为 3.4.0。本轮未连接头显，尚未验证真机手柄、翻转舒适度和性能。
