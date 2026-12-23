# v0.1 回归测试记录

2026-12-17 · Unity 6000.3.21f1 · DormBuilding_Corridor · [逐项结果](Checks.txt) · [发布文件 SHA-256](SHA256SUMS.txt)

回归测试是在每次修改后重跑以前通过的用例，看改动是否破坏了原来可用的行为。以 F2 为例，如果调过钥匙捏持位置，只试“现在能抓住”会漏掉松手、回正和二次开门的问题。

## 本轮结果

| 需求 | 运行环境与用例 | 实测 | 检查内容 |
|---|---|---|---|
| F1、F2 | Win64 D3D11 · suiteCheck | 57/57 | 门锁、关门碰撞、五六楼往返、回房 |
| F2 | Win64 · stateProbe | 23/23 | 恢复物品、杯中水量与钥匙归属 |
| F2 | Win64 · furnitureCheck | 81/81 | 桌柜、抽屉、椅子和饮水机 |
| F1 | Win64 · corridorProbe | 222/222 | 124 对门、18 次跨层、跨栋行走 |
| F1、F2 | Win64 · roomsProbe | 66/66 | 分站步入 320/320 个入口，回来能再次拿起迁移的本子 |
| F1、F2 | 编辑器 XRI · suiteVrCheck | 62/62 | 双手、地面拾取、换握、插回钥匙和楼梯往返 |

Windows 五组共 449 个检查点，均为独立程序中的自动输入或状态断言。320 个入口使用分站测试，相邻站之间重定位，未计作额外 320 个检查点。开发版构建报告 0 错误。交付 ZIP 完整性检查后解压重跑 suiteCheck，57/57 通过，未重复计数。XRI 使用模拟设备，头显手感和帧率见[单独验收记录](验收记录-20261217-v0.1.0.md)。

## 一条可重复的回归用例

| 操作 | 预期 |
|---|---|
| 走到门外，拉银色把手关门，再单独拉把手 | 锁扣生效，门保持关闭 |
| 反转钥匙，松手，再向右转 89° | 门仍关闭，钥匙松手回正 |
| 向右转满 90° 后松手 | 门开约 10°，钥匙回正，门缝保留 |
| 推门进屋，关门，再从屋内开门 | 能正常通过，没有卡门或重复生成钥匙 |

## 怎样重跑

在仓库根目录使用 PowerShell 7。改过源码后，第一条命令在新的隔离目录重建并跑五组。只需要快速核对门锁与楼梯时，在命令末尾加 `-Quick`。

~~~powershell
pwsh -File Tools/Corridor/BuildAndTest.ps1
~~~

已有本版解压包时，可在包含 DormFireVR 子目录的位置指定程序路径，单独验证已交付的二进制。

~~~powershell
pwsh -File Tools/Corridor/Regression.ps1 -Player ./DormFireVR/DormBuilding.exe
~~~

查看输出目录下的 summary.txt 和对应 .log。退出码异常、超时、缺少结束行、断言失败或检查数量不足都会报错。出现失败时记录版本、操作、预期、实际和首个 FAIL，修复后重跑失败组再跑全套。新增缺陷补上对应反例。当前为本地自动化，未配置云端持续集成。

在上面生成的隔离目录中，用 Unity 编辑器程序运行以下参数，等待脚本自行退出。检查 VR.log 出现 62 条 SUITEVR PASS 和 SUITEVR END failures=0。此步骤不加 -quit。

~~~text
-batchmode -projectPath "<隔离工程绝对路径>" -buildTarget Win64 -force-d3d11 -executeMethod CorridorBuild.Play -suiteVrCheck -logFile "<日志绝对路径>/VR.log"
~~~

另在空目录从官方固定版本恢复 PICO 依赖，对齐平台脚本引用后重新构建，Windows 五组再次通过 449/449。见逐项结果末尾。发布 ZIP 采用本机原有 SDK 构建，两次结果分别记录。
