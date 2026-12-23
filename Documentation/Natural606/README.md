# 606 四人寝 · BuildingNatural606

> 本页记录当时的画面和测试结果。旧包及回退副本已清理，Windows 试玩链接指向[当前版本](../TASKS.md)。

[Windows 从 606 起步](../../Builds/Windows/BuildingWestGate/DormBuilding.exe) · [画面对照](index.html) · [验证记录](Results.txt) · [主线](../Mainline.json)

![Windows 独立运行，门口看阳台](../../Refs/19_606寝室/截图_Natural606_Entrance.jpg)

## 看室内和试交互

从门口往阳台走，左边靠窗的桌子上方有一本红本子、白杯和绿植。这张桌子的抽屉能拉出，椅子能抬起、放回或坐下。红本子可以带进另一间寝室。书架上的装饰书成组固定，原有可拿的书本、杯子和盆栽保留交互。四张书桌留白，桌上的穿线孔和背板插座属于家具。笔筒、档案盒等原交互物件收在柜内，台灯和便签从新家具中移除。

[书桌](../../Refs/19_606寝室/截图_Natural606_Desk.jpg) · [书架](../../Refs/19_606寝室/截图_Natural606_Detail.jpg) · [上铺](../../Refs/19_606寝室/截图_Natural606_Loft.jpg) · [回望门厅](../../Refs/19_606寝室/截图_Natural606_Door.jpg) · [拉开抽屉](../../Refs/19_606寝室/截图_Natural606_Drawer.jpg) · [饮水机与镜面](../../Refs/19_606寝室/截图_Natural606_Mirror.jpg)

前五个机位可切换改造前、改造后和 Blender。旧图取自原始 BuildingFlightStick 场景的编辑器相机，1600 × 1000。新图取自 Windows 交付包运行时的辅助相机，1280 × 800。回望门厅的辅助相机没有改变玩家视线，所以不会触发镜面剔除逻辑更新。镜面近景取自玩家看向饮水机时的 Cooler 截图。Blender 使用单独的 Cycles 布光，1600 × 1000，窗外未布置校园。

## 后续修改

- Unity 主场景为 [DormBuilding_Corridor.unity](../../Assets/DormFire/Scenes/DormBuilding_Corridor.unity)，宿舍节点为 `21_6F_606`。沿用原来的 320 个房间地址和共用内装机制。切换房间时保留各自的物件状态。无人机和校园沿用 BuildingFlightStick。
- 房间原点位于门口，Unity 单位为米，+Z 朝向阳台。从门口看，Bed1 在右近端、Bed2 在右窗边、Bed3 在左窗边、Bed4 在左近端。每个床位的 Woodwork 是桌柜主体，Study 是固定书组，Linen 是寝具。抽屉、柜门、椅子及活动物件保留各自的枢轴和引用。
- [Unity 资源](../../Assets/DormFire/Natural606)包含 90 个可见部件网格和 1 个静态镜面网格。主材质按米使用木纹、织物和褶皱贴图。大面使用 2048² 采光图，小件采用顶点采样。椅子接触阴影跟随实际位置。静态家具或窗洞改变后需要重算采光及镜面。
- [整间 Blender 拆件模型](../../Tools/Room606/Natural606.blend)来自保存后的 Unity 场景。用 Blender 5.2.1 打开，时间轴第 1 至 5 帧分别切换全景、书桌、上铺、门厅和书架。四个床位按集合分组，装饰书可逐本移动。贴图已内嵌。另有 [床品源文件](../../Tools/Room606/Linen.blend)。两份文件均放在 Tools 下。编辑 Blender 文件不会自动覆盖 Unity 资源。回写时单独替换目标网格，重新核对轴向、碰撞体及可抓取物的初始位置。
- [制作脚本](../../Tools/Room606)针对隔离工程。Inspect606.Before 从原版提取几何与枢轴，linen.py 在 Blender 中生成床品，room.py 调用 light.py 生成房间与采光，本次参数为 192。Install606.Apply 在放有新着色器和椅子阴影脚本的原版场景副本中执行一次。现有主线已经应用，请勿叠加执行。Inspect606.Assembly 和 assembly.py 可从成品导出 Blender 文件。中间数据另存于 `D:\projects\DormFireVR-Backups\BuildingNatural606-authoring`。
- 开工时旧清单停在 BuildingFlightShell。原始场景未变，Flight416.cs、DisplayPanel416.cs 两处飞行操作更新与 BuildingFlightStick 的 Windows 和 APK 凭据一致，均予保留。Unity CLI 工作流参考 common-workflows.md 和 build-run-test.md。

## 验证范围

| 环境 | 结果 |
| --- | --- |
| Windows 独立包 | 候选和实际交付目录分别通过 612 项。覆盖全部 320 间、跨房间拿书、家具、门锁、座椅、阳台和飞行。两次均为自动回放。 |
| 编辑器 XRI | Win64 验证工程完成 185 项模拟，零失败。 |
| Neo3 | 沿用既有隔离兼容环境 PICO 2.5.3，主工程保持 3.4.0。两端 1,567 个源文件的汇总指纹相同。ARM64 APK 的 v2 验签通过，证书与上版一致。未安装到设备，真机帧率、画质、双眼显示和手柄手感待测。 |
| 构建警告 | Android 报告 9 条，包括 AppID、4 条库对齐和 4 条 PICO 手部描边着色器警告。Windows 日志有 PICO 手部描边及 o_com_shader_code 警告。新宿舍着色器未报错。 |
| Blender | 重新打开并校验 139 个网格对象与两张打包纹理，五个机位均渲染完成。模型含 107,018 个三角面，其中包括门锁、玻璃和离线镜面。 |

