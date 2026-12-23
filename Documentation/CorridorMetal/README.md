# 走廊金属收边 · BuildingCorridorMetal

> 本页记录当时的画面和测试结果。旧包及回退副本已清理，Windows 试玩链接指向[当前版本](../TASKS.md)。

[Neo3 APK](../../Builds/Android/BuildingCorridorMetal-Neo3.apk) · [验证记录](Results.txt)

| Windows 运行截图 | 调整前 | 调整后 |
| --- | --- | --- |
| 21 栋门框 | [旧图](../../Refs/12_寝室走廊/截图_NaturalBuilding_Windows_Hall.jpg) | [新图](../../Refs/12_寝室走廊/截图_CorridorMetal_Hall.jpg) |
| 20 栋门框 | [旧图](../../Refs/12_寝室走廊/截图_NaturalBuilding_Windows_20-gallery.jpg) | [新图](../../Refs/12_寝室走廊/截图_CorridorMetal_Hall20.jpg) |
| 栏杆扶手 | [旧图](../../Refs/11_楼梯间与平台/截图_NaturalBuilding_Windows_StairStart.jpg) | [新图](../../Refs/11_楼梯间与平台/截图_CorridorMetal_Stair.jpg) |

20、21 栋走廊门框及楼梯栏杆扶手改用深灰哑光金属。寝室家具与服务台保留木纹。核对原始几何对应 320 套门框、48 段扶手。

游戏资源仅改动 [Campus.shader](../../Assets/DormFire/Building/Campus.shader)。走廊材质编号 31 与大厅服务台的编号分属不同着色器。另同步调整了离线制作脚本的门框底色，未重新生成网格或采光。

Windows 独立运行自动回放覆盖全部 320 间。XRI 为编辑器模拟。Neo3 复用原有 PICO 2.5.3 兼容副本，主工程保持 3.4.0。APK 为 ARM64，v2 验签通过。构建报告 9 条既有警告，涉及 AppID、4 个库的 16 KB 对齐和手部描边。未装机，真机显示和操作待测。Unity CLI 批处理参考 common-workflows.md、build-run-test.md。
