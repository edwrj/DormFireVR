# TASK-003 · Windows 宿舍探索

2026-12-12 · C02 实施，C00+ 集成与验证 · main 7464bd7 加本地灰盒 · 待负责人验收

## 进入与操作

用 Unity 6000.3.21f1 打开[灰盒场景](../../Assets/DormFire/Scenes/DormRoom_Graybox.unity)，若已打开请确认载入磁盘新版，保留尚未保存的个人编辑。确认 Anchors/C_Ground 上有 DesktopSpawn，按 Play 并点击 Game 视图。Windows 编辑器和 Win64 独立版启用此入口。无需 Setup 或改构建列表。本机临时开发版位于 %TEMP%\DFVR003\Win\DormRoom.exe，直接运行即可手动体验，临时目录可能由系统清理。

- WASD 前后左右移动，按住任一 Shift 慢走，鼠标左右转身、上下环视。Esc 释放光标并停止水平移动，左键重新捕获。离开窗口后回到游戏也可左键恢复。
- 从 C 梯旁面向房门出生。向左平移约 0.35 米对准中央，再转身走到阳台。回头沿通道穿过开启的房门，后退回屋。门外只有 0.70 米短接段，Entrance/TemporaryCorridorLimits 的三个 BoxCollider 防止走出地面，接走廊时需移除或调整。
- 未实现开关门、跳跃、蹲下、动画或交互。门外空景属于灰盒范围。

![Play Mode 出生](../../Refs/21_寝室原型/截图_TASK-003_Spawn.png)

[通道](../../Refs/21_寝室原型/截图_TASK-003_Aisle.png) · [阳台](../../Refs/21_寝室原型/截图_TASK-003_Balcony.png) · [转身回望](../../Refs/21_寝室原型/截图_TASK-003_Return.png) · [门前](../../Refs/21_寝室原型/截图_TASK-003_Door.png)。图像由 Play Mode 中的玩家相机实时渲染，1280 × 720，不含编辑器界面。

## 改动清单与参数

- [DesktopSpawn.cs](../../Assets/DormFire/Desktop/DesktopSpawn.cs) 在 Start 停用预览相机，按定位节点世界位置和旋转实例化[DesktopPlayer.prefab](../../Assets/DormFire/Desktop/DesktopPlayer.prefab)。场景原有 69 个碰撞体及原相机保留。
- [DesktopPlayer.cs](../../Assets/DormFire/Desktop/DesktopPlayer.cs) 直接读取 Input System 1.20.0 的 Keyboard 和 Mouse，绑定见 Update 与 ReadMovement。无需额外 inputactions 或全局设置。以上三项含各自 .meta 及 Desktop.meta。场景 .meta 未变。
- 本轮试用值为普通 2.4、慢走 1.0 米/秒，斜向归一化，0.1 度/像素，俯仰 ±85°，眼高 1.62 米。CharacterController 高 1.70、半径 0.28、中心 Y 0.878、皮肤宽 0.028、台阶 0.05 米。每帧合并水平速度与重力调用一次 Move，通过 isGrounded 判断接地。
- Documentation/TASK-003/ 含本说明、五张 PNG、[结果摘录](results.txt)、[编辑器工具](Tools/RoomCheck.cs)与[行走测试](Tools/WalkCheck.cs)。同步 TASKS、HANDOFF、CHANGELOG、TEST_REPORT。

## 实测结果

Windows x64，Unity 6000.3.21f1，D3D11，复制当前 Assets、Packages、ProjectSettings 到隔离目录。最终 Play Mode、退出并用新编辑器进程重开、Win64 Mono 开发版独立进程各 29/29 项通过，构建报告 0 错误，重开、构建及独立进程退出码均为 0。未在主工程运行 Play Mode。

| 验证 | 观测 |
|---|---|
| 出生、视角 | 唯一活动相机，眼点 (1.650, 1.620, 3.400)，朝 −Z。注入鼠标增量后转向 +Z、低头约 10°，前进方向随水平朝向变化。 |
| WASD、左右 Shift | A 9 帧向 +X 走 0.36 米，D 加左 Shift 6 帧返回 0.10 米，右 Shift 加 A 回中央，S 10 帧后退 0.40 米。 |
| 连续通行 | 从出生到阳台 Z=7.120，外沿止于 7.272。转身穿门至 −0.392，再退回 1.688。全程通过实际 Move，无重定位。 |
| 独立接触用例 | 各用例开始时重置位置，随后以键鼠驱动。侧撞墙、C 床梯、床柱、椅背、衣柜和书桌均受阻。桌柜处还记录到床板接触。普通斜向擦椅、慢速沿梯和桌柜移动、门框受阻后斜移通过，测试路径可脱离。 |
| 高度与卡边 | 每轮 1,020 个采样帧，离地 0，脚点最大绝对 Y 显示 0.00000 米。未发现持续卡死。固定模拟步长 1/60 秒，未覆盖所有夹角、不同帧率或主观抖动。 |
| Esc、左键 | Esc 后按 W 位置不变，左键后 Captured 恢复且可移动。批处理 Cursor.lockState 一直为 None，系统光标实际锁定、失焦切回及实体键鼠手感待窗口验收。 |

调试时发现初始胶囊受皮肤宽影响上浮 0.028 米，床下接触还引起约 0.008 米高度偏差。调整中心与高度后复测如上。批处理自动输入更新未可靠送达事件，改为测试进程手动更新，在控制器中兼顾按键状态和按下沿。早期编辑器启动出现 SearchDatabase 索引异常，延后一轮进入 Play 后最终两次日志未再出现。SDK 既有编译警告未处理。

## 如何复测

仅在隔离副本内复制 Tools/RoomCheck.cs 到 Assets/Editor/、Tools/WalkCheck.cs 到 Assets/。使用交付场景。Unity 命令公共参数为 -batchmode -force-d3d11 -projectPath <副本绝对路径> -buildTarget Win64，分别使用独立 -logFile，勿加 -quit。

1. 追加 -executeMethod RoomCheck.Play -walkCheck，进程退出后重复一次。测试仅在带 -walkCheck 时启动，使用临时键鼠设备和输入更新模式，按帧注入状态并记录真实碰撞回调。查看项目根目录截图和日志 WALK END。
2. 追加 -executeMethod RoomCheck.Build 单独构建灰盒。运行 Win\DormRoom.exe -batchmode -force-d3d11 -walkCheck -logFile <日志路径>。正常手玩省略这些参数。
3. 人工验收时确认 Esc 可移出窗口、左键重新锁定、切换窗口后可恢复，并以不同速度斜擦床柱、桌角及门框，观察镜头稳定性。

## 平台边界

对照任务前 2,075 份工程文件，仅灰盒场景变化，新增 Desktop 相关 7 项。训练场景、XR、SDK、包及设置未改。TASK-009 的历史校验表对应接入前场景。未验证 Android 或 Neo3。后续建议由 C03 独立使用 XR Origin 的地面定位与头追，共用 C_Ground 和空间碰撞数据，按实测头高验证传送落点、门洞净空和瞬转。保留双手柄 Action-based 配置，避免复用固定眼高、鼠标旋转和光标逻辑。
