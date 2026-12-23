# TASK-011 第二轮 · 验证记录

2026-12-13，Unity 6000.3.21f1，Windows 11，D3D11，RTX 4070 Laptop。隔离工程位于 %TEMP%/DFVR011R2，以工作区 Assets、Packages、ProjectSettings 副本为输入，含本次已接入的 Pipeline。原始日志留在隔离工程，下表链接到结果摘录。

| 检查 | 实测 | 证据 |
|---|---|---|
| 编辑器重开与物理 | 10,615 条射线及引用、房号、出生组件等检查零失败。全场 368 个渲染器、19 个材质、209,168 三角形、4,819 个 BoxCollider，含 52 段斜坡 | [检查和取景](Records/views.txt) |
| 桌面 Play | 287/287，1,190.22 米，16,358 移动采样帧，单帧升降绝对值最高 0.040 米 | [桌面记录](Records/desk.txt) |
| Windows x64 开发构建 | Succeeded，0 错误，281,958,949 字节 | [构建](Records/build.txt) |
| Windows 独立运行 | 从第二轮交付目录启动，1280 × 720，287/287，1,190.22 米，16,358 移动采样帧，最高 0.040 米 | [独立记录](Records/player.txt) |
| XRI 编辑器模拟 | 129/129，568.82 米，13,700 移动采样帧，最高 0.023 米。两手目标 X = 14.497，接触点 X = 14.048，收回后均解除阻挡 | [模拟记录](Records/vr.txt) |
| 头显 | 实验室 Neo3 待提供，未构建 Android，真机帧率、追踪、手柄触感和舒适度未知 | 未验收 |

三次最终移动测试均未采到离地帧。用 Input System 驱动原玩家控制器，30 Hz 模拟步长，未传送或直接写玩家坐标。桌面覆盖 416、阳台、门扇和柜体受阻、沿墙移动、两套洗浴区的水池通道、首间淋浴、浴帘与厕所通道、两栋头尾梯跨层、斜坡停走折返、0F 锁门、端窗、连廊护栏、大厅左右平台、正门和室外终点。VR 路线覆盖 21 栋尾梯、20 栋头梯、两套洗浴区、大厅两梯及双手护栏接触。实测结论限于所走路线，尚未做人手键鼠体验和每一处边缘的穷举检查。

初检沿用了旧楼梯与封闭服务房坐标，40 条结果不匹配。改按新平面检查，另有 56 条打在柜旁墙墩和隔板交界，细分预期及调整隔间采点后复验。实景复核发现 418 旁公告栏遮柜，已移位并重新出图。按楼层重用洗浴网格，仍需上机评估可见三角形、开销和分区裁剪。批模式 Profiler 的绘制计数为零，不能用作性能数据。编译有 PICO 包示例警告、o_com_shader_code 和 HPE/Outline 警告，编辑器有 XR Manager 未初始化时停止子系统提示。未改 SDK、XR 和工程配置。

## 复测

在隔离副本中把 [CampusQA.cs](Tools/CampusQA.cs) 放入 Assets/Editor，把 [Traverse.cs](Tools/Traverse.cs) 和 [CampusHands.cs](Tools/CampusHands.cs) 放入 Assets。每项用 Unity.exe 单独运行，公共参数为 `-batchmode -projectPath <副本> -buildTarget Win64 -force-d3d11 -job-worker-count 6 -logFile <独立日志>`。

- 已保存场景检查与截图追加 `-executeMethod CampusQA.Review -quit`。R2Views 中 01–23、27–30 为相机视角。24–26 临时隐藏校园渲染器并显示剖切标注，不保存。
- 桌面追加 `-executeMethod CampusQA.Play -traverse`。VR 再加 `-hands`。
- 构建追加 `-executeMethod CampusQA.Build`。WinR2 整目录复制到交付目录后，独立程序测试参数为 `-traverse -force-d3d11 -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile <独立日志>`。正常体验不要加参数。测试脚本保存在专项文档，不进入主工程 Assets。开发包内只有使用测试开关才会注入路线输入。
