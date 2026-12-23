# Neo3 画面设置与桌面视角优化 · 2026-12-18

> 本页记录当时的画面和测试结果。旧包及回退副本已清理，Windows 试玩链接指向[当前版本](../../TASKS.md)。

[画面菜单](../../../Refs/23_设置与操作界面/截图_Corridor_Neo3Display_Display.png) · [书桌](../../../Refs/19_606寝室/截图_Corridor_Neo3Display_Desk.png) · [进门视角](../../../Refs/23_设置与操作界面/截图_Corridor_Neo3Display_Balanced.png) · [隔离测试记录](Results.txt)

本机交付在 `Builds/Android`。连接已授权 USB 调试的 Neo3 后双击 `Install-BuildingCorridor-Neo3-Display.cmd`，打开 DormFireVR Corridor。要回退可用同目录的 `Install-BuildingCorridor-Neo3-Grip.cmd`。请避开最初不兼容的 `BuildingCorridor.apk`。

本包在上一版 [Neo3 Grip](../Neo3Grip/README.md) 同一走廊场景上构建，方便比较。未合入后续洗浴区和宁理校园。主工程已有通用运行时代码，未替换已交付的校园 Windows 包。PICO 2.5.3 仅在隔离副本中使用。

## 调整画面

按右手 **B** 打开，右摇杆上下选行、左右切换，松回中间后再拨一下。再按 **B** 关闭并保存。菜单打开时摇杆不走路、不瞬转，头部和手部照常跟踪。PC 重新构建后用 F2 和方向键，默认高清，省略双眼清晰度。两种平台分开记忆。

| 预设 | 双眼清晰度 | 镜面 | 跟随物品的接触阴影 | 材质 |
| --- | --- | --- | --- | --- |
| 流畅 | 70% | 磨砂 | 关 | 简化 |
| 均衡（VR 默认） | 85% | 磨砂 | 最多 2 件 | 简化 |
| 高清 | 100% | 实时 | 最多 6 件 | 完整 |

可单独调整清晰度（65% 至 100%，每步 5%）、倒影、接触阴影、材质和帧率显示。切换清晰度会调整[双眼渲染纹理尺寸](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/XR.XRSettings-eyeTextureResolutionScale.html)，可能短暂停顿。简化材质去掉程序木纹、地面窗光反射和部分高光，保留烘焙光照、地砖缝、灯具开关和抓取提示。菜单始终显示最近约一秒的应用帧率，打开“帧率显示”可在关闭菜单后继续看。

## 已验证范围

- Android ARM64 构建 0 错误、5 警告（平台 appID 未配置、4 个旧 SDK 库的 Android 15 及以上 16 KB 对齐警告）。与 Grip 的包名和签名证书一致。SHA-256 为 `414DF0042098FEEEF799CB457965BCD19042DE203FFB16A8C1714FEEDB710523`。
- XRI 模拟 72 项通过，Windows 独立运行 60 项通过（含 F2 和方向键）。双眼视锥分别检查真实镜框，任一眼可见即保留倒影。室内通过门洞、门上方的气窗和阳台开口筛掉遮挡的楼层、门和外壳。离开房间恢复绘制。碰撞和房间状态不参与这次筛选。
- 固定视点、均衡档、模拟相机中，书桌方向的候选网格由 66 个降至 47 个，候选三角形从 62,066 降至 34,386。关门方向由 381 个降至 34 个，250,512 降至 29,026。计数比较同一帧内包围盒通过视锥测试的 MeshRenderer 与进一步筛选后的首个子网格。截图中的数字来自模拟器，以上数据不能换算成头显帧率。
- 头显重新连接后已覆盖安装并核对设备 APK 的 SHA-256。Android 冷启动后进入 606，600、1800、3600 帧均确认双眼、头部及两个手柄跟踪。新包进程未发现异常退出。菜单操作经过模拟测试，真机尚未验证各档切换。

## Neo3 真机均衡档

[首轮采样原文](Neo3.txt) 取自 com.dormfire.buildingcorridor，设备时间 09:58:10 至 09:59:29。系统报告 5.9.9，Android 10。每眼 1232 × 1360，目标 72 Hz，AppSW 关闭。旧包试玩日志已被覆盖，先前 5.6.4 的开场数据不作同条件对照。

| 应用内视线分类 | 秒级样本数 | 平均 FPS | 最低秒均 FPS | 最长单帧 |
| --- | ---: | ---: | ---: | ---: |
| 书桌 | 32 | 71.53 | 66.2 | 34.2 ms |
| 房门 | 39 | 71.82 | 71.4 | 24.6 ms |

书桌时段对应的 32 条 PxrMetric 平均 71.66 FPS，CPU 2.20 ms，GPU 7.62 ms。09:59:25 前后 GPU 用时一度到 18.67 ms，超过 72 Hz 的 13.89 ms 预算，仍有短时掉帧。两种统计按秒分窗的时间点不同。另 7 个未分类样本含首秒场景加载，首秒 48.7 FPS。数据来自自然转头，不包含固定路线或长时间热稳定性测试。

## 下次真机对照

在 606 固定站位，打开帧率显示并关闭菜单。分别看书桌与门各 15 秒，换流畅和高清重做。再试开门走到走廊、靠近镜面转头、从阳台回看室内。比较稳定帧率、长帧、是否突然漏景。用 PICO 日志时仅统计 `Pkg=com.dormfire.buildingcorridor` 的 PxrMetric，并核对 FrmGpu 与 FrmCpu。

此兼容 APK 在双眼渲染并有头部跟踪时按秒记录应用帧率、最长帧间隔、眼纹理尺寸和画质，菜单时间不计。按视线与桌面附近或门板包围盒相交粗分 desk / door / other，不判断遮挡。暂停或正常退出时在设备本地覆盖保存最近 120 个样本，强制结束进程可能丢失。调试连接后可读出。

```powershell
adb -d shell cat /sdcard/Android/data/com.dormfire.buildingcorridor/files/display-last.txt
adb -d logcat -d | Select-String 'DFVR sample|PxrMetric.*Pkg=com\.dormfire\.buildingcorridor,'
```

重建入口为本机 `Builds/Android/Neo3-Display-Build/Rebuild.ps1`。冷重建脚本使用届时主工程的走廊场景，可能包含后续变化。本次实际构建使用保留的兼容副本，冷重建脚本只做语法检查。Unity CLI 参考 `common-workflows.md` 和 `build-run-test.md`。
