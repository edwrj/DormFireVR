# 20、21 栋 · 全寝室按需加载

> 本页记录当时的画面和测试结果。旧包及回退副本已清理，Windows 试玩链接指向[当前版本](../TASKS.md)。

运行[当前版本](../../Builds/Windows/BuildingWestGate/DormBuilding.exe)，从 21 栋六楼 606 门内开始。两栋各 160 间，保留原 0F–6F 房号、楼梯、公共间及 1F 连廊。连廊不是宿舍。

**推荐试玩**：按住门内旋钮横拖解锁，再向下拖开门。先去同侧 608，按住外锁里的钥匙向右拖满 90°，松手回正，再抓银色拉手上推。两扇门都开好后，回 606 按住红本走进 608，放在地上。去对面 603 开抽屉、关灯，再回来看看本子。鼠标只有一只手，搬东西前适合先开好门。更多操作见[门锁](../Building606/README.md)和[室内](../Room416/README.md)。

[画廊](../../Refs/12_寝室走廊/截图_AllRooms_Gallery.jpg) · [对面 603](../../Refs/20_其他寝室/截图_AllRooms_21_6F_603-open.jpg) · [跨门携带](../../Refs/20_其他寝室/截图_AllRooms_Book-transfer.jpg) · [20 栋 503](../../Refs/20_其他寝室/截图_AllRooms_20_5F_503-interior.jpg) · [608 双手模拟](../../Refs/20_其他寝室/截图_AllRooms_XR-608.png)

## 运行边界

- 远处是楼体、外立面和每间独立的门。靠近时优先准备同层 6.5 米内最多 6 份内装视图，复用网格、材质和缓存；只有已开门的预览才绘制，不带交互脚本或物理。房门按实例合批。
- 全楼仅一套玩家、手和完整交互内装。接近目标门时先接通门锁；关门且人在外面时让散件休眠，开门或抵达门槛时激活物理。依据原楼朝向旋转室内，不翻转手和相机。离开后回收内装，不在后台模拟 320 份物理或持续注水。
- **只在本次运行内保存**。按楼栋、楼层、房号记住物件位姿、速度、门锁、抽屉、柜门、椅子、灯、阀和杯中水量。携出房间的实物单独保留；拿走的钥匙不会在原门重生。退出游戏后恢复初始布局。
- 单人模式。未测 Neo3 真机、Android 构建或人工手感，未改默认构建列表。测试耗时只适用于对应 Windows 回放，非设备帧率。

## 验收与续做

[验收日志](Results.txt)。Windows 发布版用模拟键鼠在每间走廊单独设起点，逐门开锁、推门、走入、检验地面与刚体 **320/320**，含跨房连续搬运、离开后复访共 66/66。另跑 606/楼梯/门锁 57/57、家具 81/81、内部状态往返 23/23。巡检最多 6 份预览、23 件活动散件（含跨房搬来的本子）；远离寝室至公共区域时活动内装、预览、散件均为零。编辑器 XRI 模拟 39/39，覆盖左右手、失追、606→608 开锁推门并返回。没有声称全程徒步走完 320 间。

扩展验收用隔离副本，只替换测试脚本（82/82，含上述 66 项，不重复计数），验证走廊 4.3 米处已有预览、关闭的 610 挡住玩家、开门进入与阳台往返，以及两间同时开门时保留 603 抽屉可见。结构构建另过 960 次门洞胶囊检测、2,560 处楼板支撑检测。

- 在 Unity 打开 [DormBuilding_AllRooms](../../Assets/DormFire/Scenes/DormBuilding_AllRooms.unity)。运行时看 `DormRoomAnchors/RoomStream416` 的 Current；源 606 根节点是唯一可复用的完整内装，不能靠它的名字判断当前房间。核心文件：[调度](../../Assets/DormFire/Building/RoomStream416.cs)、[实物迁移](../../Assets/DormFire/Room416/Interaction/RoomLease416.cs)、[房间状态](../../Assets/DormFire/Room416/Interaction/RoomState416.cs)、[楼体开洞](../../Assets/DormFire/Building/Editor/AllRoomsShell.cs)。
- 要复现构建，在独立工程副本中将 [AllRoomsBuild.cs](../../Tools/AllRooms/AllRoomsBuild.cs) 放入 `Assets/Editor/`，将同目录其余 .cs 与 `Tools/Building606/SuiteCheck.cs`、`Tools/Room416/FurnitureCheck.cs` 放至 `Assets/`。使用 Unity 6000.3.21f1 批处理，`-buildTarget Win64 -executeMethod AllRoomsBuild.Build -quit` 仅构建新场景到 `Windows/`。需要从 606 母版重生成楼体时才改成 `AllRoomsBuild.BakeBuild`，会重写副本里的新场景与 Stream* 资源。
- 在独立版分别传 `-batchmode -force-d3d11` 加 `-roomsProbe`、`-suiteCheck`、`-furnitureCheck` 或 `-stateProbe`，各用独立 `-logFile`。复现扩展用 `RoomsProbe-Extended.cs.txt` 代替 `RoomsProbe.cs` 重构独立测试包，再传 `-roomsProbe -roomsEdge`。双手验证使用 Unity 编辑器 `-batchmode -buildTarget Win64 -executeMethod AllRoomsBuild.Play -suiteVrCheck`，不加 `-quit`。测试入口均为显式参数启用。
