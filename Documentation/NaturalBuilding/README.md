# 20、21 栋 · BuildingNaturalCampus

> 本页记录当时的画面和测试结果。旧包及回退副本已清理，Windows 试玩链接指向[当前版本](../TASKS.md)。

[同机位对照和运行截图](index.html) · [建模规范](Style.md) · [双端验证](Results.txt) · [变更清单](Changes.csv)

[Windows 从 606 起步](../../Builds/Windows/BuildingWestGate/DormBuilding.exe) · [从正门开始](../../Builds/Windows/BuildingWestGate/从大厅正门开始.lnk) · [从连廊开始](../../Builds/Windows/BuildingWestGate/从21幢连廊开始.lnk)

![走廊与门框，Windows 交付包](../../Refs/12_寝室走廊/截图_NaturalBuilding_Windows_Hall.jpg)

## 从寝室到室外

- 320 个房间地址继续共用 [606 内装](../Natural606/README.md)。保留四张空桌面和层架上的书、盆栽、杯子。近处开门与相邻房间预览都使用 Natural606 的门扇材质参数，修复旧光照图在远处房门下半部形成条纹的问题。
- 两栋楼各 0 至 6 层。走廊地面可见灯具反光。楼梯有踏步前缘和木扶手。服务台增加浅木竖条。[大厅](../../Refs/05_宿舍大厅/截图_NaturalBuilding_After_Foyer.jpg) · [服务台](../../Refs/05_宿舍大厅/截图_NaturalBuilding_After_Service.jpg) · [东梯](../../Refs/11_楼梯间与平台/截图_NaturalBuilding_After_Steps.jpg) · [连廊](../../Refs/10_连廊/截图_NaturalBuilding_Windows_BridgeStart.jpg) · [洗衣区](../../Refs/13_洗衣间与盥洗区/截图_NaturalBuilding_Windows_21-laundry.jpg)
- 阳台增加窗框、窗台和不同开度的帘影。庭院、雨棚、入口、山墙和屋顶统一为自然光下的暖灰砖石与深色金属。调整了楼周边的色彩、入口铺装和天空。[外墙](../../Refs/03_宿舍楼外立面与屋顶/截图_NaturalBuilding_After_Facade.jpg) · [正门](../../Refs/04_宿舍正门与雨棚/截图_NaturalBuilding_Windows_PorchStart.jpg) · [楼群](../../Refs/03_宿舍楼外立面与屋顶/截图_NaturalBuilding_After_Aerial.jpg)
- 图集上半部分是 14 个 Unity 编辑器同机位对照，静态机位不会生成所有运行时房门。下半部分是最终 Windows 独立包的 15 张截图，含运行时房门和物件。未用图片滤镜。

## 制作与验证

本次修改 98 个静态网格、6 个材质和 8 个着色器，另加公共材质函数、采光图及其两个 .meta。新几何并入 70 个现有网格，源模型共增加 41,820 个三角面。两种阳台外观继续实例化，覆盖 302 个普通阳台和 18 个底层开间。主场景文件及原有 .meta、交互、碰撞、出生点和飞行操作均保持原样。

[制作工具](../../Tools/NaturalBuilding)针对 BuildingNatural606 的隔离副本。BuildingSurvey.Before 导出局部网格和实例变换。bake.py 接收导出目录和采样数 112，使用 NumPy、Pillow、embreex 对 50,102 块表面计算双面遮挡和天空可见度。第二套 UV 对应 4096² 线性 R8 采光图，洗浴区和寝室继续用各自的采光。InstallFinish.Apply 绑定纹理，写入新增几何和 UV，更新代理门材质。该步骤仅对未修改的旧版执行一次，已有成品可直接用 BuildingSurvey.After 查看。运行时无需 Python。源数据在 `D:\projects\DormFireVR-Backups\BuildingNaturalCampus-authoring`。

- Windows 独立包的候选、交付及主线推进后各通过 612 项。自动回放逐间进入全部 320 间，并覆盖楼梯、连廊、飞行、换房和家具交互。两端各通过 14 处洗浴区的 8,029 个采样点。Win64 编辑器 XRI 模拟通过 185 项。
- 两份构建凭据与 1,571 个源文件的指纹一致。Neo3 沿用已有 PICO 2.5.3 隔离兼容环境，主工程仍为 3.4.0。ARM64 APK v2 验签通过，证书与上一版一致。未装机，双眼显示、帧率、内存和手柄手感待真机验证。
- Android 构建 0 错误、9 警告，涉及 AppID、4 个库的 16 KB 对齐和 4 条手部描边着色器警告。Windows 出现既有 PICO 手部描边与 o_com_shader_code 警告。Unity CLI 使用 common-workflows.md 与 build-run-test.md 的批处理流程。

