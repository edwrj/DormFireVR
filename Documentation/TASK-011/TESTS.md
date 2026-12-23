# TASK-011 · 验证记录

2026-12-13　Windows 11，Unity 6000.3.21f1，Built-in / Linear，PICO Integration 3.4.0，XRI 3.7.0，Input System 1.20.0。隔离副本位于本机 %TEMP%/DFVR011。保留 [建筑说明](README.md) 和 [实际文件清单](Files.txt)。未使用主工程启动编辑器。

## 结果与边界

- [重开、截图与构建](Records/rebuild.txt) 已通过。3,483 节点，354 个 Renderer，83,046 个三角面，19 个材质，3,040 个建筑及单间 BoxCollider，含 50 段斜坡。8,546 条射线逐层检查走廊地面、端窗或端门、楼梯外窗和锁门、非连接层封闭门、挑空栏杆及阳台。未发现错误命中、空脚本、空材质、断裂 Prefab、残留临时边界或多余预览相机。此项是定向采样，不能排除所有细缝和视觉交叉。
- [桌面 Play Mode](Records/desktop.txt) 在隔离工程重开后 248/248，1,087.31 米，23,863 个移动采样，单帧最大升降均为 0.040 米，离地 0 帧。
- Win64 Development 构建成功，报告 0 错误，272,516,821 字节。直接从交付目录冷启动 [1280×720](Records/wina.txt)、[640×360](Records/winb.txt)、[再次 1280×720](Records/winc.txt)，各 248/248。每次 23,863 个移动采样帧，约 1,087.31 米，最大单帧升降均 0.040 米，移动采样未出现离地帧，结束时 Unity 已分配内存约 72 MiB。自动输入和隐藏窗口不能代替人工体验鼠标锁定、失焦和舒适度。
- Neo3 未构建本场景的 Android 包，未安装、冷启动或进行真机帧率测试。仍需检查 6DoF、手柄追踪和左右映射、脚底高度、坡面体感、贴栏侧身、双眼渲染与中文字、长时温升、72 fps、触觉。使用项目验收模板另记，不沿用单间 APK 结果。

## 方法

[Traverse.cs](Tools/Traverse.cs) 通过 Input System 注入键鼠，按下 W 并用鼠标增量转向。VR 使用 [CampusHands.cs](Tools/CampusHands.cs) 从 TASK-010 的模拟器初始化逻辑适配，注入 XRI 模拟头显和双控制器状态。玩家以原有 DesktopPlayer.Update 或 VRPlayer.LateUpdate 驱动 CharacterController.Move。测试脚本只读角色坐标，未禁用控制器、直接设位置、传送或切换场景。模拟按 30 Hz 时间步推进。每段判断三维落点，接触段持续向障碍施加输入并检查停靠坐标。日志中的距离累计移动采样的三维位移，未累计所有静止等待帧。

主线由 C_Ground 至中央通道，先走到阳台护栏再穿过 416，东梯 4F 上 6F，途中停止、折返再上，抵达尽端窗后下至 0F，回 1F 穿过挑空连廊抵达 20 栋。北梯下大厅，穿过大厅，南梯上再下，经玻璃主门至室外终点。桌面另经 20 栋西梯 1→6→0、东梯 0→6→1，返回 21 栋西梯 1→6→0→1，实际推碰楼层端门、梯底锁门、斜扶手、平台和边界。VR 只跑主线，并验证双手接触与撤回。各段仅表示几何连通性。

## 成本与风险

- RTX 4070 Laptop GPU，D3D11。在 [重开记录](Records/rebuild.txt) 中，23 个视图分别给出视锥相交对象、三角面与单次渲染加同步读回耗时。例为长廊 74 个对象 / 55,166 面，连廊 32 / 42,242，入口向内 348 / 80,430。包围盒相交统计包含被墙遮住的物体。1440×810 的单次相机渲染加读回约 5.58–76.23 ms，包含冷启动和 CPU 等待，无持续帧率意义。
- 全场几何量和材质数在 GDD 的 180k / 40 内。隐藏窗口抓取的 ProfilerRecorder Draw、Batch、Triangle 均为 0，视为无效。尚未验证 120 Draw Call、GPU 时间或真机预算。Win64 启动日志出现图形环形缓冲空间提示，编辑器退出有 XR Manager 未初始化的停止警告，构建中有 SDK HPE/Outline 警告。均未修改项目设置或 SDK。后续优先在真机 Frame Debugger 检查原单间小件、双面材质和跨楼可见性，再评估按楼层遮挡剔除。
- 楼群主体共用一个材质与符号图集，74 个分区网格。灰盒的玻璃、栏杆镂空和静态灯带简化。没有烘焙最终光照、动态门、手指抓取、完整卫生间内装或跨区加载。

## 复测入口

在干净隔离副本中，拷贝 Tools/CampusQA.cs 到 Assets/Editor，Traverse.cs 和 CampusHands.cs 到 Assets。运行 Unity.exe，每次单独传入 `-batchmode -projectPath <副本> -buildTarget Win64 -force-d3d11 -logFile <独立路径>`，追加下表参数。工具不进入主工程编译。保留旧单间测试。

| 工作 | 追加参数 |
|---|---|
| 重开、采样与导出 Views | `-executeMethod CampusQA.Review -quit` |
| 重生成、检查与开发构建 | `-executeMethod CampusQA.ReviewBuild`，只在隔离副本使用，输出 WinQA |
| 仅构建现有场景 | `-executeMethod CampusQA.Build` |
| 桌面 Play | `-executeMethod CampusQA.Play -traverse` |
| VR 模拟 | `-executeMethod CampusQA.Play -traverse -hands -job-worker-count 4` |
| Windows 运行 | 将 WinQA 全目录移至独立交付位置，执行 DormBuilding.exe，追加 `-traverse -force-d3d11 -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile <日志>`。不加 -traverse 即正常体验 |

日志只摘录检查结果与相关警告。Tools/Verify.py 在仓库根目录接收本轮隔离副本路径，核对交付文件、GUID、图纸、链接及哈希，并抽取本次命名的日志。

## VR 与问题回归

[最终 VR Play](Records/vrpost.txt) 在 Windows 编辑器中通过 XRSimulatedHMD 与双 XRSimulatedController 实走 354.77 米，74/74，10,479 个移动采样帧，最大单帧升降 0.023 米，未记录离地。头部高度输入 1.62 米，手部从栏杆内侧降至相对地面 0.85 米后水平外伸。双手目标 X=14.497，实际均停在 X=14.048，栏内表面 X=14.125，相差 0.077 米，与 7.5 厘米球半径及 2 毫米余量一致。撤回后均解除阻挡。

| 过程证据 | 观察与处置 |
|---|---|
| [早期桌面](Records/final.txt) | 扩展路线在西梯 0F 的开门门扇旁无法到达指定转向点。将目标从 Z=−2.53 调至 −2.80，保留开门碰撞后通过。 |
| [首次触栏](Records/hands.txt) | 从栏顶上方斜伸的双手未同时受阻，实际可越过矮栏。改为先放低双手、再水平触栏。未把原斜向案例计为通过，越过栏顶后的真实手位仍需真机核查。 |
| [中间版本](Records/vrfinal.txt) | 74 项通过但在两根大厅柱脚各有一帧失去接地。以底座最大外缘贯通整根柱，包络比柱身每侧宽 0.05 米，复测消除两处跳动。 |
| [隐藏窗口一](Records/profile.txt)、[二](Records/repeat.txt) | 旧包加测时停在出生点，无法仅凭旧日志确认根因。隔离脚本加入失焦输入处理和必要时点击恢复。新包三次通过，运行开始均已捕获鼠标，未证明自动恢复分支已触发。 |
| 首轮场景导出 | 修正着色器保留字、树穿连廊、门牌朝向、相机埋入半平台及重复灯柱。复核导出图。 |

## 文件一致性

核对 167 个建筑资产及配套元数据文件，未发现新增 GUID 与 Assets 中其他资产冲突。交付测试包、23 张截图与隔离输出逐文件相同。原单间、Desktop、VR 和 Graybox 对照隔离输入一致。SHA-256 摘要如下。

- 建筑场景 `a115124537db13092afeadd3e3ccda525db8d513dc444d60167ea645a740ffc8`
- 原单间 `610c05dbbc8cccd216e8d6182d6c38d203d92bf357eb8bb3403b2a12c3321815`
