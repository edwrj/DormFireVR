# TASK-011 第三轮 · 验证记录

2026-12-13，Windows 11，Unity 6000.3.21f1，RTX 4070 Laptop。两份隔离工程使用相同的最终建筑、场景和玩家文件。Win64 指定场景构建，不改工程的构建列表。

| 项目 | 最终结果 | 证据摘录 |
|---|---|---|
| Editor 重开 | 16,235 条射线及引用、门号、出生组件等检查无失败。353 个渲染器、19 个材质、223,770 个三角形、4,869 个盒碰撞，含 52 段坡道 | [检查、相机及构建](Records/final.txt) |
| 桌面 Play | 287/287，1,405.51 米，18,494 移动采样帧，最高升 0.041 米、降 0.040 米 | [Editor](Records/desktop.txt) |
| Win64 开发构建 | Succeeded，0 错误，282,994,817 字节 | [Build](Records/final.txt) |
| 独立版 | 从交付目录启动，D3D11，1280 × 720。287/287，1,405.51 米，18,494 移动采样帧，最高升 0.041 米、降 0.040 米 | [Player](Records/player.txt) |
| VR 模拟 | XRI 无图形模式，147/147，832.68 米，18971 个移动采样帧。两栋头梯、20 栋尾梯和双手护栏接触与释放通过。三个最终路线测试均未记录离地帧。 | [XRI](Records/vr.txt) |
| PICO Neo3 | 未构建 Android，真机追踪、手柄操作、舒适度和帧率等待实验室设备 | 未验收 |

移动由原控制器和 CharacterController 执行。脚本只注入 Input System 键鼠或模拟头显和双手柄状态，按 30 Hz 模拟步长推进。没有直接写玩家位置或传送。覆盖出生与阳台、416 出入、普通门扇、柜边、两层洗浴总入口、淋浴隔间及厕所通道、端梯停走折返、端门和端窗、梯下空间、连廊、两座大厅梯及室外终点。桌面路线在两栋楼均走了头尾梯。验证限于所走路径，未做手动键鼠舒适度验收。

## 416 闪烁复核

第二轮旧门槛与走廊铺地同高，原门框正面与墙面齐平，原天花板与上层楼板底面也有共面区域。已拆除旧入口，调整楼板，改为单一门洞及门扇。初始闪烁未做逐面隔离归因。最终静态检查确认旧入口节点不存在，416 开门碰撞仅一份，门洞中心与两侧可通行。

在室内沿中线走向门口，脚点 Z 从 5.4 至 3.8 米时，每帧通过原桌面玩家相机渲染至 1280 × 720。追踪开启门扇、室内墙面及门框区域 126 个固定世界点，避开五金、边线与地砖缝。Editor 和独立版各取 20 帧，逐点相对首帧的最大 RGB 单通道差值均为 1/255。两端 19 张 JPEG 完全一致，另一张的差异局限于右上铺边缘。该路线未观察到明显门面闪烁，其他角度和头显双眼效果仍需实机确认。[独立版逐帧查看](走查.html)

## 过程和限制

- 早期奇数房间错位遮住头梯入口，修正为索引 3 至 11 后增加多高度入口检查。头梯最低层首次直线斜穿时走上相邻坡道，测试改为先退到楼层平台再绕开内栏杆。复看照片后封合上亮窗中缝，修正 20 栋头梯转向和平台侧墙重叠，重新出图、构建和回归。
- Windows 采样记录峰值 115 次绘制、82 批次、179,658 个三角形。含额外门口相机读回，未作为性能验收。构建记录有 o_com_shader_code 和 HPE/Outline 警告，Editor 有 XR Manager 未初始化时停止子系统提示。未更改 SDK、XR、输入或工程配置。
- [CampusQA.cs](Tools/CampusQA.cs) 放入隔离副本 Assets/Editor，[Traverse.cs](Tools/Traverse.cs) 和 [CampusHands.cs](Tools/CampusHands.cs) 放入副本 Assets。公共参数为 `-batchmode -projectPath <副本> -buildTarget Win64 -job-worker-count 6 -logFile <日志>`。重建验证和构建追加 `-force-d3d11 -executeMethod CampusQA.ReviewBuild`，桌面追加 `-force-d3d11 -executeMethod CampusQA.Play -traverse`，模拟追加 `-nographics -executeMethod CampusQA.Play -traverse -hands`。
- 独立版追加 `-traverse -force-d3d11 -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile <日志>`。若要导出门口帧，在测试进程环境中设置 DORM_R3_FRAMES 为已有的空目录。正常体验无须测试参数。
