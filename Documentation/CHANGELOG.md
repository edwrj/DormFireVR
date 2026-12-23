# 重要修改记录

## 2026-12-23 · 西门与工程整理

- Windows 保留 [BuildingWestGate](TASKS.md)。本轮在交付目录复跑 623 项常规检查和 9 项西门检查，全部通过。Neo3 保留 [BuildingCorridorMetal](CorridorMetal/README.md)，核对 APK 与构建凭据，未做真机测试。
- 清理旧包、回退副本和构建缓存，独有的建模资料保留在 `D:\projects\DormFireVR-Backups`。实拍和截图按地点合并，[图册](../Refs/index.html)收录 491 张。

## 2026-12-15 至 23 日 · 楼群更新摘要

- 12 月 22–23 日接入[校园中轴](CampusAxis/README.md)，调整[门框与平灯](BuildingFlush/Results.txt)、[走廊吊顶](BuildingPlainCeiling/Results.txt)，完成[西门](WestGate/index.html)。
- 12 月 20–21 日支持[无人机](FlightShell/README.md)，完善 [606 寝室](Natural606/index.html)、[公共空间与外墙](NaturalBuilding/index.html)和[金属扶手](CorridorMetal/README.md)。
- 12 月 15–19 日从 [416 交互](Room416/README.md)扩展至[两栋 320 间](AllRooms/README.md)，完成[洗浴区](Corridor/WetRooms/index.html)、[入口与楼梯](Corridor/Entrances/index.html)、[连廊与内院](Bridge21/index.html)。

## 2026-12-14 · 重启制作方向

[当前设计](../GDD.md)聚焦宿舍建模和床位附近的自然交互。[旧设计](GDD-0.2.md)及旧任务保留供查阅。简化协作、更新工程现状和发版检查适用范围。本轮仅修改文档。

## 2026-12-13 · TASK-011-R3 · 平面与入口

按负责人确认的倒转平面修正编号，洗浴区移至尾梯旁并去门，头梯进门左转，0F 梯下开放。走廊向外拓宽一格，416 统一门体并清理重叠。[走查页](TASK-011/R3/走查.html)


## 2026-12-13 · TASK-011-R2 · 宿舍楼内部

按 6F 图补齐奇数房，头尾梯移至端部并改变上行方向。普通宿舍增加深门洞与格栅，消防柜入墙，新增可通行洗浴区，1F 保留双楼开口。大厅两侧直梯改为带平台的转角梯。保留校园、416 和玩家系统。[图文交付](TASK-011/R2/README.md)


## 2026-12-13 · TASK-011-CLI · 官方工具接入

增加 com.unity.pipeline 1.1.0 及两项锁依赖，用户级安装 CLI、Codex 官方插件和技能。见[验证与备份记录](UNITY_CLI_INSTALL.md)。未改旧场景、XR 或游戏逻辑。

## 2026-12-12 · TASK-010 · 灰盒 VR 与双手碰撞

- [VRPlayer](TASK-010/README.md) 复用 XRI Action 和 PXR_Manager，支持头手追踪、左摇杆连续移动、右摇杆瞬转、身体胶囊和双手球形扫掠。Android 与默认桌面入口互斥。
- 校准首帧追踪偏移，验证 XRI 模拟、桌面回归及 Android 专用包。Neo3 真机待测。TASK-003 负责人已体验，原路线候选顺延为 TASK-011。

## 2026-12-12 · TASK-003 · Windows 灰盒探索

- [桌面玩家](TASK-003/README.md)以 C_Ground 为起点，新增独立相机、CharacterController、重力和 Input System 键鼠操作。门外短接段新增临时防坠边界。
- 隔离 Play Mode、重开及 Win64 开发版自动验证通过，实际窗口锁鼠待验。保留训练场景、默认构建列表和 XR 配置。

## 2026-12-12 · TASK-008 · 环境准备

- 新增[环境检查及实测记录](ENVIRONMENT_AUDIT.md)，当前安装满足 Windows 控制开发。隔离工程验证 Win64 开发构建、独立启动、模拟键鼠和胶囊碰撞。
- 原 TASK-008 路线候选顺延为 TASK-010。未增装工具、未改 MCP 或主工程，无 Git 提交。

## 2026-12-12 · TASK-009 · 独立四人间灰盒

- 负责人结束 TASK-004 方案讨论，采用 4.00 × 6.20 × 3.20 m 基线与 1.50 m 阳台。解除对 TASK-008 的前置依赖。后续开场采用独立过场到 C 床梯旁地面，不做攀爬。
- 新增 [DormRoom_Graybox.unity](../Assets/DormFire/Scenes/DormRoom_Graybox.unity)、[Graybox 资源](../Assets/DormFire/Graybox/)及对应 .meta。双向床组复用，房门与推拉门预置开启，分离 Collisions 与可视对象。
- [证据与尺寸](TASK-009/README.md)。未加入构建列表，训练场景和工程设置不变。

## 2026-12-12 · TASK-004 · 四人间方案送审

- C01 交付[房间提案](TASK-004/ROOM.md)，C00+ 复核并绘制[平面](../Refs/21_寝室原型/截图_TASK-004_plan.png)、[横剖面](../Refs/21_寝室原型/截图_TASK-004_section.png)、[轴测](../Refs/21_寝室原型/截图_TASK-004_axon.png)，同目录保留 SVG。
- 增补 [REF-006 至 012](ASSET_LIST.md)。根据新照片采用阳台侧墙高挂机位，后续路线保留首层室内过渡。未变更 Unity 工程、Git 忽略规则或已批准尺寸。

## 2026-12-12 · TASK-005 · 冲突清理记录（待审核）

| 范围 | 修订前 | 修订后 |
|---|---|---|
| README、GDD §§1–5 | 日间主动巡视，分关执行固定处置 | 深夜上铺闻烟惊醒，A–H 自主行动至室外，事后复盘 |
| GDD §§3–5、8、DECISIONS D008 | 旧床位数、固定房间面积和走廊长度 | 四套上床下桌，学习储物独立，独立阳台、玻璃门与帘、阳台外机。撤销旧尺寸，最终平面待审 |
| GDD §§6–7、9、11–12 | 强制动作、失败阈值、权重与矛盾的成绩示例、常驻目标条 | 分开记录事实与评价，双端操作草案，教学和评分待专项审核 |
| BUILDING_SPEC、README | 旧关卡判分提交示例、真机验收时点混杂、初始化可重复执行的表述 | 中性复盘示例，区分设备基线和发版测试，提示初始化覆盖风险 |
| AGENT_ROLES、TASKS、DECISIONS | 旧调度称谓、建筑方案与制作混合、编号冲突 | C00+ 统筹，C04 候选转 007，路线 008、灰盒 009 单列，保留 002 设备阻塞 |
| ASSET_LIST、Refs/ | 缺真实图片与模型关联 | REF-001 至 005 归档，记录证据缺口、哈希与 Git 边界 |

保留技术版本、性能预算、历史构建与交接证据。AGENTS.md、ARCHITECTURE.md、验收模板检查后未修改。未删除任何文件。

## 2026-12-12 · TASK-001

- 增加仓库级 Codex 协作规范、六角色分工、任务和交接记录。
- 汇总工程基线、已批准决策、已有构建证据及资产来源。
- 此次变更范围为九份管理文档。等待总控审核，尚未提交 Git。

## 2026-12-13 · TASK-011 · 楼群灰盒

负责人直接授权独立开发。新增 Assets/DormFire/Building/、Scenes/DormBuilding_Graybox.unity 与 .meta，复用 416、双平台入口及锚点。实现两栋七层住宅、四座折返梯、1F 连接、双梯大厅和校园。修复连廊树木穿插、标牌朝向和柱脚接地。新增 [说明与图纸](TASK-011/README.md)、[实测](TASK-011/TESTS.md) 和本地 Builds/Windows/TASK-011 开发包。原单间和配置未改。
