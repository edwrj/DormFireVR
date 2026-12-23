# BuildingWetRooms 同场景整合 · 2026-12-18

> 本页记录当时的画面和测试结果。旧包及回退副本已清理，Windows 试玩链接指向[当前版本](../../../TASKS.md)。

[Windows](../../../../Builds/Windows/BuildingWestGate/DormBuilding.exe) · [入口场景](../../../../Assets/DormFire/Scenes/DormBuilding_Corridor.unity) · [验证记录](Results.txt)

从 21 栋 606 出门右转，到 624 对面进入洗浴区。保留新版洗浴区布局与静态陈设，寝室沿用[双握姿与移动](../../Neo3Grip/README.md)和[画面菜单](../../Neo3Display/README.md)。右手 B 打开，右摇杆上下选择、左右调整，B 关闭保存。Windows 用 F2 和方向键。单独的校园融合场景保持原样。

## 核对与运行

- 原 Windows 包的 level0 与洗浴区构建副本逐字节一致。主工程、原洗浴区副本和本轮两端构建的场景 SHA-256 均为 `8DFC2AC5F8E5B2DD7D746216194841E596907F663B71014A2A4C669C4224F9F0`。Android 构建检查了 224 项源资源与元数据、14 处洗浴区的 56 个网格分区和贴图、双手各 26 骨。两栋楼各层共 8,029 个地面和通行采样通过。
- Windows 独立包发布后复测通过 494 项，含交互 60、状态 23、家具 81、跨栋 264、多房间 66。分站开门进入 320/320。原 Windows 包保留在同级目录 `BuildingWetRooms-20261217`。
- Unity XRI 模拟 108 项通过。从 606 走到 624 对面，经过[洗衣间](../../../../Refs/13_洗衣间与盥洗区/截图_Corridor_WetRooms_Integrated_WetLaundry.png)、[淋浴区](../../../../Refs/15_淋浴间/截图_Corridor_WetRooms_Integrated_WetShowers.png)与[厕所](../../../../Refs/16_卫生间/截图_Corridor_WetRooms_Integrated_WetRestroom.png)，返回并上下楼。截图均来自模拟。
- Neo3 ARM64 构建 0 错误、9 警告。签名通过，包名沿用 `com.dormfire.buildingcorridor`，头显内显示 DormFireVR Corridor。已覆盖安装，设备哈希与本机一致，为 `B583CDD05DAAE4A25859C1CACA65ED07FB8748C7A482E9DB46DF8E098D1780CC`。Android 返回冷启动成功，设备休眠，未确认游戏画面、追踪或帧率。重新佩戴后可查日志 `DFVR WetRooms suites=14 start=21_6F_606` 及 `DFVR sample`。回退使用 `Builds/Android/BuildingCorridor-Neo3-Display.apk`。

## 续做

默认以[交接入口](../../../TASKS.md)标明的最新场景为准。Windows 构建入口为 [BuildAndTest.ps1](../../../../Tools/Corridor/BuildAndTest.ps1)，已发布版本可用 [Regression.ps1](../../../../Tools/Corridor/Regression.ps1) 直接复测。Neo3 使用 [Rebuild.ps1](../../../../Tools/Corridor/Neo3/Rebuild.ps1) 在独立目录构建，沿用 PICO 2.5.3 与 26 骨手模。主工程保持 SDK 3.4.0。本次使用现有隔离副本同步后增量构建，冷重建脚本只做语法检查。Unity CLI 参考 common-workflows.md 和 build-run-test.md。
