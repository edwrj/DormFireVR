# 21 栋走廊与连廊 · 2026-12-17

> 本页记录当时的画面和测试结果。旧包及回退副本已清理，Windows 试玩链接指向[当前版本](../TASKS.md)。

> 历史记录。最新楼群见[当前交接](../TASKS.md)。不要用下方旧版 AllRooms 转换流程重建现有场景。

2026-12-18　[Windows 与 Neo3 同场景整合版、回退及验证](WetRooms/Integrated/README.md)已更新。下面保留原版布局和历史测试说明。

运行 `Builds/Windows/BuildingWetRooms/DormBuilding.exe`。[12 组照片对照](WetRooms/index.html) · [洗浴区复测](WetRooms/Results.txt)。上版 `BuildingCorridor` 仍可运行。从 21 栋 606 出门正对 605。面向 605 时，左转看 602 端，右转看 628 端。原有[钥匙](../Building606/README.md)、[寝室交互](../Room416/README.md)、[按需加载与房间状态](../AllRooms/README.md)保持不变。

[606→605](../../Refs/12_寝室走廊/截图_Corridor_21-606-to-605.jpg) · [正对门洞](../../Refs/12_寝室走廊/参考_613-614.jpg) · [628 端](../../Refs/12_寝室走廊/截图_Corridor_21-628-wide.jpg) · [双电门](../../Refs/12_寝室走廊/截图_Corridor_21-628-near.jpg) · [602 端](../../Refs/12_寝室走廊/截图_Corridor_21-602-wide.jpg) · [白墙与楼梯](../../Refs/11_楼梯间与平台/截图_Corridor_21-602-stair.jpg) · [1F 连廊](../../Refs/10_连廊/截图_Corridor_21-1F-Link.jpg) · [跨栋](../../Refs/10_连廊/截图_Corridor_Bridge.jpg) · [20 栋低层](../../Refs/12_寝室走廊/截图_Corridor_20-1F-102-near.jpg)

## 洗浴区

从 606 出门右转，沿走廊到 624 对面。面向窗户，左边经洗衣机、磨砂门和更衣柜进入两排淋浴，右边通向厕所。站在厕所里朝窗看，左侧为小便池，右侧为木纹隔间，拖把池在 1 号隔间和走廊侧墙之间。

[生成脚本](../../Assets/DormFire/Building/Editor/CorridorWet.cs)利用尾梯旁原有封闭空间，将洗浴区从 8.40 米拓宽到 11.30 米。21 栋入口中心 X 从 −19.84 移至 −22.08 米，20 栋从 −17.96 移至 −20.50 米，仍在各层 24 号房对侧。入口净宽 1.68 米，宿舍、楼梯及连廊锚点不动。20 栋转向后同样为左浴右厕。两栋 0F 至 6F 复用同一套模型。每处 13 个洗漱龙头、双排各 5 个淋浴位、7 扇厕门、6 个小便池，尺寸及看不全的数量按照片估算。洗衣机、浴帘、柜门、厕门和水龙头均为静态陈设。镜面为预渲染近似，未做人物反射。现场照片只在本地的 `Refs/13_洗衣间与盥洗区 至 16_卫生间` 供对照页读取，不进游戏包。

## 对照口径

- 21 栋以提供的 6F、1F 图和走廊照片为准。普通层 603↔604、605↔606，依次至 619↔620，其他层换楼层号。1F 从 107↔108 到 119↔120，106 对面是连廊，不设 105；旧版 103 对应 104，图上未标明，属推断。0F 沿用原有封闭端门。20 栋复用镜像规则，不代表实测。两栋合计 320 间。
- 21 栋朝 628 端窗看，左边楼梯口，窗边两侧各一扇电门，右边消防柜位于 628 和电门之间。朝 602 端窗看，左侧从窗往回依次是电门、消防柜、602；右侧保留白墙和楼梯口。电门是静态装饰。中部消防柜移到 616 和 618 之间。
- 保持 606 和双数寝室不动，以门洞而非房间中心对齐；单数侧连同实物锚点、公共间、楼梯和连廊衔接调整。20 与 21 楼体因单侧门偏心而位移不同。新建独立走廊、屋顶及室外网格，树冠与树干碰撞体一起避让。

## 验收与继续开发

[走廊前版记录与发布哈希](Results.txt)。Windows 连续模拟键鼠 222/222：实际门扇与通道检测 124 对（122 对按图模板、2 对旧版 103/104），经过两栋楼、两端楼梯和连廊，共 18 次跨层、另开 3 间房，抵达 20 栋 606 抓书。全量 320/320 为分站开门步入，不是逐间连续徒步。多房间 66/66、门锁楼梯 57/57、家具 81/81、状态往返 23/23；Unity 编辑器 XRI 双手模拟 39/39。未做 Neo3 真机验证，未改 APK。

在 Unity 打开 [新场景](../../Assets/DormFire/Scenes/DormBuilding_Corridor.unity)。母版：[AllRooms](../../Assets/DormFire/Scenes/DormBuilding_AllRooms.unity)。[布局](../../Assets/DormFire/Building/Editor/CorridorLayout.cs) 与 [端部](../../Assets/DormFire/Building/Editor/CorridorEnds.cs) 只在隔离副本烘焙，旧版可玩包已清理。

重现：独立复制工程，把 [CorridorBuild.cs](../../Tools/Corridor/CorridorBuild.cs) 和 [WetBuild.cs](../../Tools/Corridor/WetBuild.cs) 放进 `Assets/Editor/`，把同目录其他 .cs 及 `Tools/AllRooms/{StateProbe,SuiteVRCheck}.cs`、`Tools/Room416/FurnitureCheck.cs` 放进 `Assets/`。用 Unity 6000.3.21f1 批处理，`-buildTarget Win64 -executeMethod CorridorBuild.Build -quit` 构建既有新场景至 `Windows/`；仅需从 AllRooms 母版重新生成时改为 `CorridorBuild.BakeBuild`。独立包以 `-batchmode -force-d3d11` 分次加 `-corridorProbe`、`-roomsProbe`、`-suiteCheck`、`-stateProbe` 或 `-furnitureCheck`，各用独立 `-logFile`。双手模拟用编辑器 `-batchmode -buildTarget Win64 -executeMethod WetBuild.Play -suiteVrCheck`，不加 `-quit`。
