# 全寝室、606 与独立寝室的工程入口

## 现在能用什么

| 位置 | 状态与用途 |
|---|---|
| [DormRoom_416](../Assets/DormFire/Scenes/DormRoom_416.unity) | **内装样板**。模型存于 [Room416](../Assets/DormFire/Room416/)，出生点在入口内侧，沿用 DesktopSpawn 与 VRSpawn。[Interaction416](../Assets/DormFire/Room416/Interaction/Interaction416.cs) 在移动后读取双手或鼠标，通过 Fittings416 驱动阳台门、插销、开关、柜门和椅子，通过 Seating416、Dispenser416 处理坐起和接水。Study416 保留 C 床抽屉与辅助收纳。[制作和验证](Room416/README.md) |
| [DormBuilding_Corridor](../Assets/DormFire/Scenes/DormBuilding_Corridor.unity) | **唯一楼群主线**。320 间、共用交互、洗浴区、连廊、正侧门、头梯和宁理校园。[试玩与交接](TASKS.md) · [Windows 构建](Unified/README.md) |
| [DormBuilding_NingboTech](../Assets/DormFire/Scenes/DormBuilding_NingboTech.unity) | 旧校园融合场景，仅用于核对地图来源。校园已合入上面的主线。 |
| [DormBuilding_AllRooms](../Assets/DormFire/Scenes/DormBuilding_AllRooms.unity) | **全寝室母版**。两栋 320 间，RoomStream416 复用 606，最多 6 份预览，一套玩家。房间状态与跨房物品保留至本次运行结束。[试玩、验收与重建](AllRooms/README.md) |
| [DormBuilding_Graybox](../Assets/DormFire/Scenes/DormBuilding_Graybox.unity) | **606 母版与旧楼群对照**。21 栋 6F 的 `21_6F_606` 内有唯一的 `C_Ground`，门内外连通，沿用 R9 室内交互和现有双端玩家。[试玩与更新方式](Building606/README.md) |
| [DormRoom_Graybox](../Assets/DormFire/Scenes/DormRoom_Graybox.unity) | 单间对照，保留原入口和临时走廊边界。楼群内的 416 已移除旧 Entrance，单间改动不会自动同步到楼群 |
| [DormFire_Training](../Assets/DormFire/Scenes/DormFire_Training.unity) | [默认构建列表](../ProjectSettings/EditorBuildSettings.asset)唯一启用场景。[Android 脚本](../Assets/DormFire/Editor/BuildScript.cs)读取该列表。楼群试包可沿用 R3 指定场景构建的做法 |
| [Desktop](../Assets/DormFire/Desktop/) | 默认 Windows 与编辑器通过 DesktopSpawn 启动。支持移动、慢走、鼠标环视与光标捕获。恢复焦点的首次点击要避免误抓 |
| [VR](../Assets/DormFire/VR/) | Android 的 VRSpawn 关闭桌面入口，启用带 PXR 和 XRI 的 VRPlayer。当前左摇杆连续移动、右摇杆瞬转。VRHand 做手部阻挡，抓取与可见手模由 416 单间单独接入。[单间构建和模拟](TASK-010/README.md)与楼群模拟分开看，Neo3 真机仍待验证 |

## 原灰盒与楼群的注意点

以下仅适用于旧场景。新单间独立制作，无需改楼群生成器。

1. **床位复用与柜体。** [Loft_C](../Assets/DormFire/Graybox/Loft_C.prefab) 供 B、C 两床共用。先在 C 床位验证差异，避免试做改动波及 B 和原单间。[层级](TASK-009/tree.txt)中的 `Wardrobe/Drawer` 目前只是外观，[碰撞记录](TASK-009/bounds.txt)中衣柜整块封闭。做出内腔和抽屉盒，给抽屉独立运动范围，让手和笔记本能真正进出。用桌前的椅子和侧面的床梯检验可达性。
2. **门与建筑生成。** [CampusBuilder](../Assets/DormFire/Building/Editor/CampusBuilder.cs) 对 21 栋 606 单独生成走廊侧门洞，活动门与五金来自室内，单间的封口在组装时移除。其他宿舍用固定门扇。原 416 走查资料见[历史记录](TASK-011/R3/TESTS.md)。
3. **拿放和受阻。** 先在单个物件上校准抓取点、支撑面和释放行为。桌面以指向操作，VR 以可达的手部位置操作，避免隔墙抓取。两端复用物件状态，分别验证松手、遮挡、失焦或失追。按[体验设计](../GDD.md)检查连续动作，再决定哪些逻辑值得复用。

技术基线与权限见 [AGENTS.md](../AGENTS.md)。本轮未改输入配置、共享接口或构建列表。
