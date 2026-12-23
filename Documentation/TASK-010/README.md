# TASK-010 · Neo3 灰盒 VR 控制与双手碰撞

> 本页记录当时的画面和测试结果。旧包及回退副本已清理，Windows 试玩链接指向[当前版本](../TASKS.md)。

2026-12-12 · C03 手部碰撞，C00+ 玩家、集成、验证 · main 7464bd7 加当前本地资产 · 待负责人验收

**Android ARM64 构建成功，编辑器使用模拟设备。尚未在 Neo3 安装或运行。** 本机包为 Builds/Android/DormRoom-T010.apk，Git 忽略。与既有应用共用 com.dormfire.dormfirevr 和版本号，安装前核对设备上已有版本及数据。未覆盖历史 APK。

![XRI 模拟手柄，左青右橙](../../Refs/21_寝室原型/截图_TASK-010_Hands.png)

[床梯接触](../../Refs/21_寝室原型/截图_TASK-010_Ladder.png) · [桌板接触](../../Refs/21_寝室原型/截图_TASK-010_Desk.png) · [从阳台回望](../../Refs/21_寝室原型/截图_TASK-010_BalconyReturn.png) · [逐项日志](results.txt) · [APK 核验](android.txt)

## 启动与输入

[原灰盒](../../Assets/DormFire/Scenes/DormRoom_Graybox.unity) 只给 Anchors/C_Ground 新增 [VRSpawn](../../Assets/DormFire/VR/VRSpawn.cs)。Android 在 Awake 关闭预览相机及 DesktopSpawn，再从 (1.65, 0, 3.40) 实例化 [VRPlayer](../../Assets/DormFire/VR/VRPlayer.prefab)。Windows 独立版和默认编辑器继续使用 TASK-003。编辑器测试可在 Play 前临时勾选 Simulate In Editor 并提供 XRI 模拟设备，退出后取消勾选，勿保存该测试开关。仅勾选不会产生追踪数据。

- 左摇杆按头部水平朝向连续移动，默认 1.4 m/s，Prefab 的 Move Speed 可调。右摇杆左右拨动瞬转 30°，Snap Degrees 可调。水平量超过 0.7 且大于竖直量时触发，回到 0.3 内才可再次触发。按本任务优先验证连续移动，GDD 的传送方案未实施。
- [运动脚本](../../Assets/DormFire/VR/VRPlayer.cs) 配合 XR Origin、PXR_Manager、XR Interaction Manager、Input Action Manager 和三个 Tracked Pose Driver。请求 Floor，设备模式的 Camera Y Offset 为 1.62 m。首个位姿就绪后校准水平中心与朝向。头部平移和摇杆共同经过 CharacterController.Move，胶囊半径 0.28 m，随眼高调整高度，向上扩张前检查净空。左右手不参与身体位移计算。
- 直接引用 [XRI Default Input Actions](../../Assets/Samples/XR%20Interaction%20Toolkit/3.7.0/Starter%20Assets/XRI%20Default%20Input%20Actions.inputactions)，未修改共享绑定。XRI Head 的 Position、Rotation 取 centerEye，左右 XRI Left / Right 的 Position、Rotation 沿用 pointer 与 device 回退组合，各自读取 Tracking State、Is Tracked。XRI Left Locomotion/Move 及 XRI Right Locomotion/Snap Turn 对应左右 XRController 的 Primary2DAxis。Neo3 实际枚举及握持偏移待测。

## 双手

[VRHand](../../Assets/DormFire/VR/VRHand.cs) 分离了原始追踪点、触发球和 Visual 子模型。左青右橙，各由六个 Unity 原生简单形体组成，没有 MeshCollider、手指输入或抓取逻辑。Graphite、Ivory、Left、Right 四个材质与脚本、Prefab 及 .meta 均在 Assets/DormFire/VR/。未引用训练场景实例。

每手为 7.5 cm 半径触发球、无重力运动学刚体。玩家使用 Ignore Raycast 层，扫掠只查询 Default 层非触发建筑。上次安全点至目标球扫掠，留 2 mm，受阻最多再沿面扫一次，终点检查重叠。失追隐藏并停用球体，重获或安全点距胸口超过 1.2 m 时从胸口重新求解。受阻时模型会与真实控制器位置分离。动态物体、极端快速转身和长时间贴角尚未充分验证。

## 实测与复测

Unity 6000.3.21f1、PICO Integration SDK 3.4.0、XRI 3.7.0、Input System 1.20.0、Built-in。隔离副本使用项目当前 Assets、Packages、ProjectSettings。Windows D3D11 编辑器 Play Mode 运行 XRI 的 XRSimulatedHMD 与两只 XRSimulatedController。通过 InputState.Change 注入设备状态，经过实际 Action、追踪驱动、角色移动及手部扫掠，固定模拟步长 1/60 秒。图片为运行时相机单眼输出，不代表头显画质。

| 项目 | 最终结果 |
|---|---|
| VR Play Mode | 24/24。模拟眼点初始横向偏移 (0.11, 0.08)，校准后世界眼点 (1.650, 1.620, 3.400)。单活动相机，无 DesktopPlayer。头转、横移、手柄旋转、失追重获、左右瞬转及长按防连转通过。 |
| 实际行走 | 从出生点平移至中央，后退到阳台 Z=7.272，再前进穿门至 −0.392，返回室内。身体另测床梯和侧墙。 |
| 手部 | 独立用例在测试开始时重定位身体。床梯受阻时身体未动，床柱前右手球心 X=1.076，另一手自由。手柄快速穿越桌板目标时球心 Y=0.827，左手门框 Z=0.077，右手墙面 X=0.077。沿墙滑动与抽回通过。809 个采样帧，手球重叠帧和身体离地帧均为 0。 |
| 桌面回归 | TASK-003 测试在同一新版场景执行，Play Mode 和新构建的 Win64 Mono 独立进程各 29/29。批处理未测系统锁鼠或实体键鼠。 |
| Android | 仅指定灰盒构建，0 错误。APK 43,318,687 字节，IL2CPP、仅 arm64-v8a、最低 API 29、目标 36、签名 v2 验证通过。包内 globalgamemanagers 和 level0 检出灰盒名称。 |

起初批处理事件队列未触发 Action，改用模拟设备状态更新。去掉额外 Action 重启后发现追踪标记比首帧位姿早到，导致出生水平偏移。增加一帧等待后重测并重新构建。Windows 日志出现 XR Manager 未初始化时调用 StopSubsystems 的警告，桌面回归也有记录。Windows 未启动 Android PXR Loader。未执行 Fix All。

仅在隔离副本中将 [RoomVR.cs](Tools/RoomVR.cs) 放入 Assets/Editor，将 [VRCheck.cs](Tools/VRCheck.cs) 放入 Assets。下列为 Unity.exe 参数，每项独立进程，追加 -projectPath 指向副本及独立 -logFile。测试脚本会自动退出，不加 -quit。

- 模拟使用 -batchmode -force-d3d11 -buildTarget Win64 -executeMethod RoomVR.Play -vrCheck。检查 VR END 和副本根目录四张 PNG。
- 桌面按 [TASK-003](../TASK-003/README.md) 工具与参数复测。
- Android 使用 -batchmode -buildTarget Android -executeMethod RoomVR.Build，沿用本机开发签名工具及既有密钥，输出副本根目录 RoomVR.apk。主工程默认构建列表仍指向训练场景，常规构建菜单不会自动选中灰盒。

对照主工程任务前 2,082 个文件，仅灰盒场景变化，新增 VR 相关 17 项。场景与新增文件对照两个副本一致。Desktop、训练场景、Starter Assets、XR、SDK、Packages 和 ProjectSettings 未改。管理变更限本目录及 TASKS、HANDOFF、CHANGELOG、TEST_REPORT。

## 实验室验收清单

以下各项均待验证，按[设备模板](../../Docs/验收记录-模板.md)记录。

- [ ] 记录设备型号、PUI、APK 哈希。安装冷启动，核对 PXR Loader、双眼显示、音频和暂停恢复。
- [ ] 站立校准，核对地面模式、头高、初始朝向、重定位、失追恢复、低头与实体横移。观察床板下抬头及贴墙时镜头边界。
- [ ] 确认左右手不互换，位置、握持角度、摇杆死区、延迟与追踪丢失符合预期。分别测试慢推、快速越过薄桌板、双手同时触墙、沿门框滑动和撤回。
- [ ] 完成阳台与房门往返，评估身高变化、连续移动、分段转向和舒适度。确认手部被挡不造成身体滑动。
- [ ] 复核 72 fps、帧时间、持续运行温升与电量。扳机、握键、触觉及传送仍需另行验收。
