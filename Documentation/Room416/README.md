# 416 · 饮水机与阳台门栓 R9

> 本页记录当时的画面和测试结果。旧包及回退副本已清理，Windows 试玩链接指向[当前版本](../TASKS.md)。

[Unity 场景](../../Assets/DormFire/Scenes/DormRoom_416.unity) · [阳台加深 43 厘米](../../Refs/18_416阳台/截图_Room416_Views_06_Terrace.jpg) · [阳台右侧](../../Refs/18_416阳台/截图_Room416_Views_12_BalconyRight.jpg) · [看房与照片](看房.html)

**Windows 试玩**　运行 `Builds/Windows/Room416-R9/Room416.exe`，保留同目录文件。WASD 走动，Shift 慢走，鼠标环视，Esc 释放鼠标，点击恢复。出发时回头看门边的两只开关和饮水机，走到另一端试阳台门。本轮可先看 [接水区](../../Refs/17_416寝室/截图_Room416_R9_Recess.jpg)、[开阀](../../Refs/17_416寝室/截图_Room416_R9_Running.jpg)、[门框凹槽](../../Refs/18_416阳台/截图_Room416_R9_Socket.jpg) 与 [栓芯入槽](../../Refs/18_416阳台/截图_Room416_R9_Locked.jpg)，以及 [R9 验收](R9/Results.txt)。R8 照片与数据保留作为历史记录。

| 位置 | Windows 键鼠 | PICO 双手柄操作设计 |
|---|---|---|
| 阳台门 | 对准拨头，按住左键上下拖动整扇门；内侧上拖开、下拖关。外侧未锁时可抓门边，不另加把手。 | 从内侧握住门栓拨头，沿门的开合弧线推拉；外侧未锁时可抓门边。 |
| 插销 | 关严后仍对准同一拨头，横向右滑上锁、左滑解锁。 | 关严后横移同一拨头，让栓芯直接插入门框暗槽；锁上后推拉不会打开。 |
| 两组顶灯 | 点击房门与镜子之间的两个开关，分别控制前后灯管 | 靠近开关按握把。切换时有食指按压姿态 |
| 四把椅子 | 左键抓椅背，滚轮拉近推远，移动或转身搬运，Q/E 旋转。拉离桌沿放下，对准椅背按空格坐下，再按起身 | 握椅背移动、转腕，松开落地。手靠近椅背按扳机坐下，再按起身 |
| 14 扇柜门和 12 只抽屉 | 对准小把手按住左键上下拖。饮水机旁的两扇矮柜门用左右滑动 | 握住把手沿铰链或导轨移动。门边高柜上层把手已下移 |
| 饮水机 | 左键点白色压杆开阀，再点一次关阀；可先开着水，再用左键拿杯接；拿杯瞄准水嘴下方时，右键也可开关。 | 捏白色压杆切换开关，另一只手可自由拿杯。开阀即流，两阀独立；移杯或接满不会自动关阀。 |

[开灯](../../Refs/17_416寝室/截图_Room416_R8_LightsOn.jpg) · [关灯](../../Refs/17_416寝室/截图_Room416_R8_LightsOff.jpg) · [坐下](../../Refs/17_416寝室/截图_Room416_R8_Seated.jpg) · [高柜](../../Refs/17_416寝室/截图_Room416_R8_Locker.jpg) · [矮柜](../../Refs/17_416寝室/截图_Room416_R8_Sideboard.jpg) · [饮水机](../../Refs/17_416寝室/截图_Room416_R8_Cooler.jpg) · [接水](../../Refs/17_416寝室/截图_Room416_R8_Filling.jpg) 均为 R8 历史独立版回放。灯光保留窗外日光。椅子保持直立，只小幅抬离地面，座位附近受阻时先把椅子拉出来。R9 水流会落入杯口或滴水盘，可倾倒；不模拟温度、地面积水或水桶耗尽。柜门与抽屉这一轮验证开合，完整入屉关开取回仍以 C 床桌下小抽屉为准。

## 既有交互

从门内出生。回头看门上的小旋钮，或向阳台走，越过左侧床梯，找靠窗书桌上的红本子、白杯和绿色小收纳盒。杯子下方有黄铜拉手。键鼠和双手柄操作不变。

**原有 20 件物品，另加饮水机托盘备用杯**：四张书桌各一本平放的本子；每个上层书格靠衣柜一端最外侧的一本竖书和一个带标签的收纳箱；1、3 号桌的白杯；2 号桌的笔筒（连笔一起）；1、3 号书格、4 号桌和门边矮柜上的绿植；3 号桌的绿色小盒。书格里其余书、灯、固定配件不动。大件请在桌面或地面摆放，不必硬塞进小抽屉。

| 操作 | PICO 双手柄 | Windows 键鼠 |
|---|---|---|
| 开门 | 靠近提示亮起，握住同侧握把，向任一方向轻转约 16°，再向自己拉 | 对准旋钮，按住左键横拖约 32 像素，再向下拖 |
| 反向或暂停 | 松手停住，半开时可换手推回 | 松开左键，再次对准后按住上拖 |
| 抽屉 | 握住拉手推拉，可以保持抓握，另一手拿本子 | 按住拉手下拖拉开，上拖推回 |
| 抓取与转动 | 靠近物体，按住握把，从触点拿起，转手腕即可翻面 | 准星对准物体，按住左键拿起。滚轮调远近，Q/E 转向，Z/X 翻转，C/V 侧转 |
| 换手、共持 | 另一手握住同一物体的另一处，可双手转动；任意一手松开即可交接 | 单鼠标模拟一只手 |
| 放下与投掷 | 在支撑面上方松手，或挥动后松手抛出 | 松开左键放下；按住时按 F 向前抛 |
| 收纳和取回 | 拉开抽屉，在开口内放低松手，等物品落稳再关。拉开后从上方取回 | 先拉到底。移到开口上方，配合滚轮调距，松手落下；关好再打开取回 |

[靠近旋钮](../../Refs/17_416寝室/截图_Room416_Interaction_Near.png) · [握住](../../Refs/17_416寝室/截图_Room416_Interaction_Hold.png) · [拉开](../../Refs/17_416寝室/截图_Room416_Interaction_Open.png) · [双手收纳](../../Refs/17_416寝室/截图_Room416_Interaction_Both.png) · [放好](../../Refs/17_416寝室/截图_Room416_Interaction_Stored.png) 是 R3 编辑器的历史参考图，后两张为旧辅助模式。

- 没有新版 Android 包。旧 R3 APK 已归档（解压后原路径 `Builds/Android/Room416-R3.apk`），左摇杆移动，右摇杆瞬转。PICO SDK 原始 Hand_L、Hand_R 每只 26 骨，握把读取现有 XRI Select Value。手柄握取时，根据触点、薄厚、边缘和复合曲面逐指计算弯曲与拇指对握，松手后过渡回放松姿势。手指外观仅在 VR 或 Unity 双手模拟中可见；不是裸手追踪，不给物件施加额外力。
- 门向内最多开 38°，遇到身体停住，门外不通行。关严松手后重新上锁。门和抽屉仍由先握住的单手控制，可动物件支持双手握持。失焦、失追或手离开过远后需松开再握。
- 默认按物理落下，不吸附、不自动归位。物体未完全放入或仍被拿住时，抽屉会停下以防夹住。重新进场景恢复初始摆放。
- 仅需旧红本子体验时，进入 Play 前在 Room416 → Interaction416 勾选 **Assisted Return**。其余物件仍自由抓取。新增同类物件复用 [FreeGrab416](../../Assets/DormFire/Room416/Interaction/FreeGrab416.cs)、Rigidbody、本地网格和简单实体碰撞体，无需按名字编写交互。

## 还原取舍

- 对照房间照片搭建四套上床下桌，两侧各一架共用弯管梯。保留曲边桌板、键盘托、左右相反的书格和衣柜、门边四扇高柜与开放鞋架、饮水机、长镜、门上双开气窗和内锁。
- 阳台有外开的绿色单扇门、横插销、固定窗、上亮窗、系起的窗帘、空调内外机、小砖墙和带交叉撑的栏杆。房门初始关闭，阳台门初始打开，可手动关上并插销上锁。室外只显示天空。
- 依据照片估算室内约 3.72 × 6.00 米、净高 3.18 米。两侧床柜至窗墙约留 38 厘米，阳台右侧已腾空。床品、收纳盒、绿植、灯和文具为设计补充。镜中同步活动物件，未加入玩家手模。原杯子从静态网格拆出并缩成可直立放入抽屉的小杯，使用复合碰撞体。R7 将原场景的 17 件道具转为独立物体，真实网格和镜像网格分别移出 1,632 个静态三角面，并按旧 UV 重烘静态遮蔽。保留 6 个近场接触阴影名额，按视线、距离与持握状态选取，远处物件不保证逐个有接触阴影。
- 首轮九张参考原图按上传顺序保存在本机 `Refs/17_416寝室、Refs/18_416阳台`，仅内部对照。看房页有两处另用先前的通道照片。原图未作贴图，参考图与可执行文件不随 Git 分发。

## 复测与制作

2026-12-15 R9：本机独立版、Unity 双手模拟与几何检查详见 [R9 验收](R9/Results.txt)。未测 Neo3 真机，未更新 APK。

2026-12-15 R8　Windows 独立运行 204/204，其中新交互 68 项、漫游 24 项、自由抓取 12 项、21 件道具回放 66 项、三件入屉各 8 项、旧辅助 10 项。交付目录另复跑 68 项通过。Unity 编辑器 XRI 双手柄模拟两轮共 57/57，其中既有 41 项，新交互路线 16 项（含手模检查）。[逐项记录](R8/Results.txt)。没有 Neo3 真机、实际触觉或设备性能结论，未更新 APK。R7 的手指贴合与批量道具继续保留，完成度以试玩反馈为准。

2026-12-15 R6/R7：Windows 独立版回放 133/133（原 70 项、新增 63 项），Unity XRI 双手柄模拟与场景检查 204/204（原 41 项、新增 163 项）。记录见本机 .utmp/R67Work 与 .utmp/R67Acceptance。以手部网格到碰撞体的距离检验握姿，仍可能遇到轻微穿插。没有头显真机测试，Android 包未更新。

相同的 20 件物品场景、相同输入路线，优化前后对比固定瞄准时的 Interaction416.LateUpdate。Windows 每组预热后计时 38,400 次，中位数 18.789 → 4.118 微秒，P95 20.444 → 5.159 微秒；编辑器双手柄模拟每组 24,000 次，中位数 43.143 → 15.331 微秒，P95 46.972 → 21.816 微秒。两条测试路径的计时段均未测出托管分配。仅是交互脚本局部耗时，不等于整帧、首次握取或 Neo3 性能。对照日志：.utmp/R67Work/R7-win-{base,final}-profile416.log 和 .utmp/R67Acceptance/{Fit2,FinalXR}.log。

独立复测中，20 件物品共 23 次单手姿态采样，36,294 个手部网格顶点样本相对碰撞体的最深重叠不足 4 毫米。另在 9 件代表物品上，左右手各取 54 个触点，共 972 个静态姿态，最深重叠 4.97 毫米。

2026-12-15 R5：Windows x64 构建成功。独立运行自动回放通过 70/70（漫游 24、键鼠抓放旋转抛掷等 12、三件入屉与遮挡 24、旧辅助回归 10）；Unity 6000.3.21f1 编辑器 XRI 双手柄模拟 41/41，包含双手交接、挥抛重拾、失追释放和三件分别入屉关开取回。日志在本机 `.utmp/R5Work/R5-release-*.log` 和 `.utmp/R5RootQA/R5-VR-final.log`。未验证 Neo3 真机手感、触觉或性能，未重打 Android 包。

[R4 Windows 独立版](TerraceChecks.txt) 漫游 24 项、鼠标交互 10 项通过。中段栏杆阻挡位置由 7.382 米变为 7.812 米。门窗、外机、管道及室内保持原位。R4 未重跑 VR 模拟或 Android 构建。

[R3 记录](Interaction/Results.txt) 中，Unity 6000.3.21f1 编辑器 XRI 模拟 21 项、Windows 独立版模拟鼠标 10 项与键鼠漫游 18 项通过。Android IL2CPP ARM64 构建通过，核对了 UnityPlayerActivity 和 PICO 3.4.0 标记。尚未验证人工操作手感、Neo3 真机追踪、触觉与性能。

以下操作只在隔离工程执行。[工具目录](../../Tools/Room416/) 内脚本按需复制。普通试玩直接打开现有场景，保持默认构建列表。

- **Windows** 把 Studio416.cs 放入副本 Assets/Editor，Check416.cs、FurnitureCheck.cs、BatchPropCheck.cs、FreePointerCheck.cs、DrawerPointer416.cs、PointerCheck.cs 和 AssistRegression416.cs 放入副本 Assets。执行 `unity run <副本> -- -buildTarget Win64 -force-d3d11 -executeMethod Studio416.Build`。用 `-furnitureCheck`（R8 常规交互，设置环境变量 ROOM416_SHOTS 指定截图目录）、`-profile416`（交互脚本计时）、`-batchPropCheck`（21 件起始位置抓取）、`-roomCheck`、`-freePointerCheck`、`-drawerPointer Journal`（另测 Cup、StorageBox）、`-pointerCheck`（仅此开关启用旧辅助）分别启动 Windows/Room416.exe。常规启动不执行测试。
- **模拟双手** 把 RoomVR.cs 放入副本 Assets/Editor，FreeVRCheck.cs 放入副本 Assets。使用 Unity.exe 加 `-batchmode -projectPath <副本> -buildTarget Win64 -force-d3d11 -executeMethod RoomVR.Play -freeVrCheck`。不加 -quit，测试结束自行退出。另跑一次同时带 `-freeVrCheck -fixtureVrCheck` 测试新交互，设置 DFVR_R5_QA_DIR 输出截图。
- **静态握姿扫描** 将 GripSweep.cs 放入副本 Assets，执行 `unity run <副本> -- -buildTarget Win64 -force-d3d11 -executeMethod GripSweep.Run`，查看副本根目录 sweep.tsv。
- **Android** 副本沿用本机调试签名，使用同一个 RoomVR.cs，执行 `unity run <副本> -- -buildTarget Android -nographics -executeMethod RoomVR.Build`，单独指定 416。
- **重建模型** 仅在隔离副本中使用 Python 3.12、NumPy、embreex、Pillow 运行 `Tools/Room416/bake.py <副本> 68 110` （catalog416.py 与 model.py 须和 bake.py 同目录）和 `Tools/Room416/labels.py <副本>`，保留所有 .meta。把 Studio416.cs、FreeProps416.cs、BatchProps416.cs、Furnish416.cs 放入全新隔离副本的 Assets/Editor，执行 `Furnish416.Upgrade`，使用该副本首次备份的 Baseline416.unity 保留其他场景对象。烘焙同时生成 moving.txt、model.bin 和 catalog416.json。日常打开 R8 场景无须重建。

