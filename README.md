# 浙大宁波理工学院粗糙建模

**DormFireVR** 是一个基于 Unity 的校园宿舍三维场景与基础交互原型。项目以浙大宁波理工学院宿舍区及校园环境为参考，用偏粗略的建模还原了 20、21 栋宿舍楼、公共走廊与楼梯、连廊、大厅、内院及西门周边，重点放在校园空间漫游和宿舍日常物件交互上。当前以 Windows PC 键鼠漫游为主，VR 适配暂时搁置；消防演练流程、评分与复盘尚未实现。

> 本项目为课程／学习性质的非官方原型，与学校官方无关。模型为粗略还原，仅用于展示与学习，不可作为真实疏散、测绘或施工依据。

![20、21 栋宿舍与连廊](Refs/03_宿舍楼外立面与屋顶/截图_Bridge21_Final_Aerial.jpg)

![校园西门](Refs/01_校园西门/截图_WestGate_Front.jpg)

## 已有内容

- **建筑与校园**：20、21 栋每栋 0–6 层，两栋共 320 间寝室；包含走廊、楼梯、洗衣与洗浴区、门厅、二层连廊、内院、校道、中轴和西门。
- **室内样板**：606（21 栋）与 416 两套内装样板，含床桌柜、门窗、阳台设备、照明和桌面陈设。
- **基础交互**：WASD 移动、鼠标环视、Shift 慢走；可转门锁、开关门、操作阳台插销与电灯，取放红色笔记本、拉抽屉与柜门，搬椅坐下、接水等。物品和房间状态只保留到本次运行结束。
- **制作记录**：`Refs/` 内保留了公开的建模对照截图；建模规范、测试记录和阶段说明在 `Documentation/` 中。

## 本地打开

仓库只包含工程源码、模型、场景和文档，**不包含**编译好的 Windows／Android 程序或 Unity 缓存。需要安装 **Unity 6000.3.21f1**。

1. 工程清单仍引用 **PICO Unity Integration SDK 3.4.0**。该 SDK 的许可不允许公开再分发，所以本仓库不包含 `Packages/com.unity.xr.picoxr`。请在首次打开前从 PICO 官方开发者平台获取同版本 SDK，并按原目录放入 `Packages/com.unity.xr.picoxr`；否则 Unity 可能提示缺少包或脚本。只体验 Windows 场景也建议先补齐该引用。
2. 用 Unity 打开工程，进入 [楼群主线场景](Assets/DormFire/Scenes/DormBuilding_Corridor.unity) 后切到 Game 视图并 Play。模型与贴图较多，首次导入需要等待。独立室内样板见 [416 场景](Assets/DormFire/Scenes/DormRoom_416.unity)。
3. 操作：WASD 移动，鼠标环视，Shift 慢走，Esc 释放鼠标，点击恢复；对准可交互物件按住左键拖动或操作，F2 打开视距、加载和鼠标设置。

如需在本机构建 Android／VR 版本，还要先设置调试签名环境变量 `DORMFIRE_KEYSTORE_PASS`（可选 `DORMFIRE_KEY_ALIAS`），再运行构建脚本；仓库不保存任何签名密钥或口令。

## 目录说明

| 路径 | 内容 |
|---|---|
| `Assets/DormFire/` | 自制场景、楼群与室内样板、交互脚本、材质和网格 |
| `Assets/Samples/`、`Assets/XRI/`、`Assets/XR/`、`Assets/Resources/` | 工程使用的 XR 配置、样例与资源 |
| `Tools/` | 建模、烘焙、构建与回归脚本 |
| `Documentation/`、`Docs/` | 设计、架构、截图对照和阶段验证记录 |
| `Refs/` | 随文档公开的建模对照截图（原始实拍不在仓库中） |
| `Packages/manifest.json`、`Packages/packages-lock.json` | Unity 包清单；第三方 PICO SDK 文件需按上文自行补齐 |

## 公开范围与许可

- 公开内容为工程源码、自制模型／材质／场景、文档和生成的对照截图。
- 不包含：PICO SDK 本体、未确认可再分发的原始实拍照片、编译出的 exe／apk、Unity 缓存、调试签名 keystore 或任何口令。
- `Builds/`、`Library/`、`Temp/`、`Logs/` 等是本地目录，克隆后不会存在；旧文档中指向 `Builds/` 或本机绝对路径的链接仅作历史记录，可能无法直接打开。
- XRI Samples 等第三方资源遵循各自的原许可。项目目前没有附加统一的开源许可证；如需允许他人自由复用、修改或分发，请由项目作者补充合适的 `LICENSE`。

更多内容：[工程入口](Documentation/ARCHITECTURE.md) · [体验设计](GDD.md) · [产品需求](PRD.md) · [更新日志](Documentation/CHANGELOG.md) · [建模规范](Documentation/NaturalBuilding/Style.md) · [416 样板间说明](Documentation/Room416/README.md) · [西门对照](Documentation/WestGate/index.html) · [构建规范](BUILDING_SPEC.md)
