# 20、21 栋 · 当前交接

## Windows · BuildingWestGate

2026-12-23　[从西门正面开始](../Builds/Windows/BuildingWestGate/从西门正面开始.lnk) · [从 606 开始](../Builds/Windows/BuildingWestGate/DormBuilding.exe) · [打开完整目录](../Builds/Windows/BuildingWestGate/)

其他起点　[校道](../Builds/Windows/BuildingWestGate/从校道看宿舍.lnk) · [大厅正门](../Builds/Windows/BuildingWestGate/从大厅正门开始.lnk) · [四楼平台](../Builds/Windows/BuildingWestGate/上楼看四楼平台.lnk) · [21 幢连廊](../Builds/Windows/BuildingWestGate/从21幢连廊开始.lnk) · [21 幢桥下](../Builds/Windows/BuildingWestGate/从21幢桥下开始.lnk)

按《02_西门.jpg》重建西门正面、石刻、金字、门岗和广场。沿左侧护栏走到尽头，转入左车道后绕过道杆右端可进校园。按 F2 调整[视距、寝室加载和鼠标控制](CampusAxis/README.md)。[Windows 键鼠回放](WestGate/Results.txt)通过西门 9 项和原有 623 项，320 间寝室均已进入。

[西门同机位对照](WestGate/index.html) · [实机图](../Refs/01_校园西门/截图_WestGate_Front.jpg) · [按地点查图](../Refs/index.html) · [建模规范](NaturalBuilding/Style.md)

## VR · BuildingCorridorMetal

2026-12-21　[Neo3 APK](../Builds/Android/BuildingCorridorMetal-Neo3.apk) · [构建凭据](../Builds/Android/BuildingCorridorMetal-Neo3.apk.source) · [验证记录](CorridorMetal/README.md)

这是保留的最新 VR 包，早于校园中轴、走廊吊顶与西门更新。APK 哈希已核对，真机待测。VR 按需恢复。

## 继续制作

先核对 Git 工作区和[主线清单](Mainline.json)，从[完整楼群场景](../Assets/DormFire/Scenes/DormBuilding_Corridor.unity)继续。交付目录复测通过后清理已替代的版本。微调写入[更新日志](CHANGELOG.md)。

[构建与交接](Unified/README.md) · [工程入口](ARCHITECTURE.md) · [体验设计](../GDD.md) · [实拍索引](ASSET_LIST.md)

<details>
<summary>2026-12-13 及以前的任务台账（历史快照，原派发规则停用）</summary>

负责人可直接派发或续接任务。候选项等明确派发后再做。多人协作时注明分工、占用范围和验收目标。阶段目标见 [GDD](../GDD.md)。

| 编号 | 任务与负责人 | 状态 | 修改范围与依赖 | 验收标准 |
|---|---|---|---|---|
| TASK-011-CLI | [Unity 官方工具接入](UNITY_CLI_INSTALL.md) · C00+ | 待审核 | 与既有楼群 TASK-011 分开。负责人已批准备份、安装 Pipeline 必需包、打开原工程和未保存临时场景测试。仅占用 Packages/manifest.json、packages-lock.json 及本任务报告与管理记录。 | CLI、插件、技能、层级、Console、临时对象和编译通过，释放工具接入占用。 |
| TASK-001 | 建立管理与多会话协作体系 · C00 | 待最终验收 | 九份管理文档及 README、GDD、BUILDING_SPEC 的局部口径修订。 | 文档齐全，权限与占用规则明确，相对链接有效，Git 差异仅含本任务文档。 |
| TASK-002 | Neo3 基线验收 · C03，C05 协助 | 阻塞 | 等实验室设备及 C00+ 派发。使用现有 APK，暂未授权工程修改。 | 记录设备和 PUI，实测安装、独立冷启动、6DoF、双手柄和触觉，提交带证据的验收结论。 |
| TASK-003 | Windows 第一人称灰盒验证 · C02 / C00+ | 已验收 | 负责人批准，008 环境就绪、009 已验收。C02 独占 Assets/DormFire/Desktop/ 的运行脚本，C00+ 整合该目录 Prefab、Scenes/DormRoom_Graybox.unity 及相关 .meta，独占 Documentation/TASK-003/（含隔离测试工具）与四份管理记录。负责人已体验，释放占用。 | [交付与实测](TASK-003/README.md)。Play Mode、重开和 Win64 各 29/29，XR 配置未变，负责人体验暂未发现明显问题。 |
| TASK-004 | 四人间建筑方案 · C01，C00+ 复核 | 已验收 | 负责人本轮启动，引用 TASK-005 五图。C01 独占 Documentation/TASK-004/ROOM.md，C00+ 负责同目录图纸、Refs/ 本轮新增 REF-006 至 012、ASSET_LIST 和共享 TASKS、HANDOFF、CHANGELOG、TEST_REPORT。 | 交平面、三维关系、尺寸与通行推算、开场、模块工具分工、路线接口和待决项。审核通过后释放，不含 Unity。 |
| TASK-005 | 设计统一、冲突清理与照片归档 · C00+ | 待审核 | 负责人本轮指令及五张原图。独占 README.md、GDD.md、BUILDING_SPEC.md、Documentation/*.md、Refs/ 本批照片。 | 旧目标退出有效规范，A–H 及分工齐全，五图 SHA-256 核验，清理记录及 Git 范围复查后交审。 |
| TASK-006 | A–H 系统与测试 · C05 | 候选 | 依赖路线和双端操作方案，消防与评分需专项审核。 | 分列火烟、声光、行为事件、复盘及双平台测试用例，未审规则不得用于判分。 |
| TASK-007 | 首批美术资产 · C04 | 候选 | 承接原 TASK-005 美术候选，旧派发口径作废。等空间和资产范围批准。 | 床桌柜、帘、阳台设备等逐项关联参考、许可、材质与性能预算。 |
| TASK-008 | 开发环境检查与工具补全 · C00+ | 待审核 | 负责人新指令，TASK-009 已交付。Documentation/ENVIRONMENT_AUDIT.md、TASKS、HANDOFF、CHANGELOG、TEST_REPORT，隔离临时工程与必要本机工具。 | [审计报告](ENVIRONMENT_AUDIT.md)已交。Win64 测试构建、启动与输入碰撞通过，灰盒哈希一致。环境检查结束，无工程占用。 |
| TASK-010 | PICO Neo3 VR 控制与双手碰撞 · C03 / C00+ | 待审核 | 负责人批准，依赖 003、009。C03 独占 Assets/DormFire/VR/VRHand.cs，C00+ 整合该目录其他资产、Scenes/DormRoom_Graybox.unity 与配套 .meta、Documentation/TASK-010/、本地 Builds/Android/DormRoom-T010.apk 和四份管理文档。审核后释放。 | [交付](TASK-010/README.md)。模拟头手、摇杆、出生及碰撞 24/24，桌面两轮各 29/29，Android ARM64 构建通过。真机待验。 |
| TASK-011-R3 | [平面与门梯修正](TASK-011/R3/README.md) · 独立 Agent | 待审核 | 负责人直接批准，沿用 R2 建筑与交付范围。保留大厅、连廊、控制器、校园、原单间。 | 反向编号、尾部无门洗浴区、五格走廊、头梯转向、0F 通行与 416 门口复核，桌面、模拟与 Win64 走查。 |
| TASK-011-R2 | [内部结构修正](TASK-011/R2/README.md) · 独立 Agent | 待审核 | 负责人直接批准，依赖 TASK-011。沿用建筑、场景及元数据、专项文档工具和管理条目范围，另存 Windows 包，冻结校园和控制系统。 | 标准层、头尾梯、门柜、洗浴、折梯、连廊与完整路线经 Unity、Win64、模拟 VR 走查并提供截图。 |
| TASK-011 | [完整宿舍楼群与通行](TASK-011/README.md) · 独立 Agent | 待审核 | 负责人直接授权，依赖 004、009、003、010。Assets/DormFire/Building/、Scenes/DormBuilding_Graybox.unity 及 .meta、Documentation/TASK-011/、五份管理文档本任务条目、隔离验证与 Win64 测试包。 | 双楼七层、1F 连廊、挑空大厅、室外终点，连续碰撞实测、截图图纸及分平台交接。 |
| TASK-009 | 四人间独立灰盒 · C01，C00+ 验证 | 已验收 | 负责人已采用 TASK-004 基线，不依赖路线任务。C01 独占 .utmp/T009/Assets/Editor/MakeRoom.cs 及其生成的 DormFire/Scenes/DormRoom_Graybox.unity、DormFire/Graybox/ 与 .meta。C00+ 运行隔离 Unity、核验并原样导入 Assets/ 同路径，维护 Documentation/TASK-009/ 及管理记录。 | [已交场景、截图和复测数据](TASK-009/README.md)。独立场景重开与几何验证通过，负责人确认完成，释放占用。 |

需要交接时，执行会话可更新本任务条目或链接到[交接记录](HANDOFF.md)。共享文件串行编辑，负责人确认后标记已验收。

</details>
