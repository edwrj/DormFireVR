# 21 幢连廊与楼体复核 · 暂停交接

> 本页记录当时的画面和测试结果。旧包及回退副本已清理，Windows 试玩链接指向[当前版本](../TASKS.md)。

> 历史快照。负责人已要求恢复，本轮工作已完成。当前版本见[交接页](README.md)。本页以下内容描述暂停时的文件和待办。

2026-12-19 按负责人要求暂停。**停在隔离副本通过编辑器检查、完成差异盘点之后，尚未回写场景。** 在负责人明确要求继续之前，不做后续开发、构建或版本推进。

## 原始目标

> 以调整宿舍楼结构为主，尽量还原图片中的建筑元素，理解这些图片视角，上次改动让连廊变形了以及一些其它问题。基本围绕21幢进行拍摄，这次建模还原后检查整个楼体建筑，明显不合理的地方做一些保守的合理性修改

保持两栋、320 间、606 起点、公共洗浴区、校园和既有交互。11 张实拍按用户发送顺序保存在本机 [按地点查图](../../Refs/index.html)，该目录由 Git 忽略，照片不进入游戏包。

## 三处文件要分清

| 位置 | 暂停时的实际内容 |
|---|---|
| [唯一主线](../Mainline.json) | BuildingUnified，主工程场景和上一次 Windows、Neo3 可玩包均保留。开始时 Git 为 main，HEAD 为 `7464bd7`。楼群有大量未跟踪资产，不可只靠 Git 回退。 |
| 制作副本（已清理） | 候选场景、建筑生成脚本、网格、材质、图集、着色器和 .meta 均在 `.utmp/Bridge21/Assets/DormFire`。已保存，未合入主工程。相对基线修改 23 项、新增 64 项、删除 0 项。[逐文件清单](asset-delta.csv) 的路径相对 `Assets/DormFire`，包含 .meta。 |
| 主工程 Tools | [7 项工具差异](tool-delta.csv) 已写入工作区。新增 BridgeReview.cs、BridgeSigns.ps1，修改 CorridorBuild.cs、CorridorProbe.cs、EntranceBuild.cs、Regression.ps1 和 AllRooms/SuiteVRCheck.cs。它们不在 Mainline 的 Source 计算范围内。**新构建检查要求新桥，回归脚本也已包含新起点，不能直接拿这些工具测试旧主线。** |

两份场景相对路径均为 `Assets/DormFire/Scenes/DormBuilding_Corridor.unity`，GUID 均为 `ca29b67016c70774283827e7c8c25c6b`。指纹按工程 Mainline.ps1 的路径排序和 SHA-256 算法计算。

| 指纹 | SHA-256 |
|---|---|
| BuildingUnified 开工 Source | `F37F26488ECCF4BCBF6306F08273929A2557E5FA327F2B026FADF5A74095979F` |
| BuildingUnified 场景 | `FB961F8CD0131330847E3BC06445C3436DB20967B90B2EB12E8A2C0B50E8D163` |
| 暂停候选 Source | `DF75490D19B00D036E1662DEAFA790543B15DF56F434092F10A149B7AC875788` |
| 暂停候选场景 | `90961350B8C1F88919FFBF00C13C7B8C1B23C96273A9B9A6CF21175544C123BD` |

## 已做的结构调整与依据

改前和候选的 Unity 编辑器截图已归入[地点图册](../../Refs/index.html)，搜索 Bridge21_Before 或 Bridge21_Views 即可查看。部分机位和视角在校准时调整过，适合比较布局，不作像素级对齐。楼层沿用工程编号，街面为 0F，实拍二层连廊在 1F。

| 参考图与候选视角 | 空间关系与决定 |
|---|---|
| [7](../../Refs/07_21栋桥下夹道/截图_Bridge21_Views_07.jpg)、[5](../../Refs/07_21栋桥下夹道/截图_Bridge21_Views_05.jpg)、[1](../../Refs/07_21栋桥下夹道/截图_Bridge21_Views_01.jpg) | 由校道进入 21 幢夹道，左为大厅，右为宿舍，向内院看。收回过宽的大厅侧墙，楼板下留通道，补梁底、双扇侧门、风管、排水管、井盖和停放车辆。 |
| [4](../../Refs/08_20栋桥下夹道/截图_Bridge21_Views_04.jpg) | 标牌为开物 20 舍，位于大厅另一边。保留不同的入口和招牌，移开挡路的路灯及其碰撞体。 |
| [2](../../Refs/10_连廊/截图_Bridge21_Views_02.jpg)、[3](../../Refs/10_连廊/截图_Bridge21_Views_03.jpg) | 从 21 幢沿负 Z 走向 20 幢，楼梯在左。保持 3.40 米层高和原寝室门位。两栋 106 门中心 X 相差 0.94 米，两个入口分别对准本栋门，偏移由短墙垛吸收。中间楼板沿 X 16.80 米直通，重接大厅双侧梯段、栏杆、踢脚线、吊顶、灯、展板和窗边水桶。 |
| [8](../../Refs/10_连廊/截图_Bridge21_Views_08.jpg)、[9](../../Refs/10_连廊/截图_Bridge21_Views_09.jpg)、[11](../../Refs/10_连廊/截图_Bridge21_Views_11.jpg) | 8 朝校道，9 和 11 朝内院。桥两侧做真实四分格窗洞与玻璃碰撞。院侧首层 18 个窗罩，其他 302 个开间使用带白色挑台和青绿栏杆的外观网格，保留原动态寝室。只在当前候选场景重塑驿站占位网格和碰撞，近处低屋面，远处卷帘门，中间留院。背面、进深和不可见尺寸按照片及原地图估算。 |
| [6](../../Refs/04_宿舍正门与雨棚/截图_Bridge21_Views_06.jpg)、[10](../../Refs/11_楼梯间与平台/截图_Bridge21_Final_10.jpg) | 正门台阶补石材侧墙和花坛压顶，保留坡道。楼梯半层平台修正黑色栏杆、窗台和侧墙出口牌。 |
| [鸟瞰](../../Refs/03_宿舍楼外立面与屋顶/截图_Bridge21_Views_Aerial.jpg)、[屋面](../../Refs/03_宿舍楼外立面与屋顶/截图_Bridge21_Views_Roof.jpg)、[院内](../../Refs/09_内院与驿站/截图_Bridge21_Views_Court.jpg)、[大厅](../../Refs/05_宿舍大厅/截图_Bridge21_Views_Foyer.jpg) | 复查双楼体、屋面和接缝，保守补齐山墙、支座、基础与转角。用静态遮蔽贴图表现近处接触阴影。车辆、标牌、设备等为静态外观。 |

制作入口为副本的 `Building/Editor/CorridorEntrances.cs` 和 `CorridorPorch.cs`，以及 BridgeHall、BridgeLinks、BridgeStairs、BridgeFacade、BridgeCourt、BridgeDetails、BridgeParking、BridgeLighting 八个模块。已烘焙的结果在候选场景和 Building/Meshes 内。**无需从旧 AllRooms 转换，也无需重做建模或重跑 Bake 才能查看。**

## 已验证与未完成

[最终日志摘录](verified.txt) 来自 `.utmp/Bridge21/verify1.log`。上一轮 `BridgeReview.Bake` 保存后重新开场景，Unity 批处理退出码 0。暂停时再次核对了文件、哈希和日志，没有重跑开发任务。

- 320 个房间锚点、唯一玩家及引用检查通过。桥面三线支撑 1,203 点，五线桥面、楼梯和桥下通道 7,055 点，另有 16 条窗格视线。
- 走廊和院路 42,675 点、楼板 2,880 点、屋面 3,052 点、护栏 36 点、吊顶 98 点。入口 3,373 点，14 处洗浴区 8,029 点。早期检查发现墙垛、水桶、路灯阻碍，已修正。侧门按实宽分段测，606 同时命中吊顶和屋顶。
- **未完成**主工程合入、候选 Windows 构建与独立运行、XRI 编辑器模拟、Neo3 APK 构建与验签、真机检查、双端交接。已有的 539 项 Windows 和 142 项 XRI 成绩属于 BuildingUnified。新起点 `-bridgeStart`、`-courtStart` 和新增路线仅写好，尚未实际跑通。

## 负责人恢复任务后的顺序

1. 先在根目录运行 `git --no-optional-locks status --short --branch` 和 `pwsh -File Tools/Corridor/Mainline.ps1 -Products`，记录当时 Source。若主线或工作文件有新变化，以当时最新版本为准，与 Baseline、Candidate 三方合入。不要用老哈希跳过检查。
2. 先核对两份差异清单及候选场景哈希。只复核已有结果时使用隔离副本中的 `BridgeReview.After`。如还要改几何，仅在隔离工程运行 `BridgeReview.Bake`，重新生成后重新比较差异。
3. 确认主工程未被并发改动后，仅合入核实过的差异及配套 .meta。核对 `Tools` 下七个文件。按[双端流程](../Unified/README.md)用开工指纹校验制作和构建副本，禁止直接使用未同步的 Neo3Compat。
4. 运行 Windows 独立包全回归及新增的两个起点，走 21 幢 → 连廊 → 20 幢和桥下往返，复查走近时外观与可进入寝室的切换。再跑 XRI 模拟，检查两侧转角楼梯、平台、门槛和院路。沿用现有 Neo3 隔离环境构建并验签，明确记录是否真机测试。
5. 仅在两端凭据一致且验证通过后，以新版本目录交接，更新快捷方式、Mainline 清单和 TASKS 顶部。之前保留 BuildingUnified 可玩包。
