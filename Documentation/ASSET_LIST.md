# 资产清单

[按地点浏览图片](../Refs/index.html) · [打开图片目录](../Refs/)

实拍与参考图按拍摄地点存放，对应的运行截图放在同一目录。实拍图保留原编号，截图名包含原验证批次。西门建模用的 face.png 和 paving.jpg 见[校园西门](../Refs/01_校园西门/)。

## 走廊目标图

[613、614 门口](../Refs/12_寝室走廊/参考_613-614.jpg)是负责人指定的走廊参考图，原图仅在本地保存。门洞外侧为墙面，门扇、上亮窗和门牌嵌在洞内。平板灯与顶面齐平，墙顶直接相接。用该机位核对两侧和走廊远端。

## 416 制作入口

当前风格见 [GDD](../GDD.md)。用 REF-001、005 看床梯弯折、桌柜关系和板材厚度，REF-002、003 看通道与采光，REF-004 看房门。照片供内部建模对照，按图还原可见的结构、颜色、材质、使用痕迹和陈设。下方的旧角色和候选建议按当时记录保留。

[现有桌柜](../Refs/21_寝室原型/截图_TASK-009_Desk.png) · [416 门内](../Refs/17_416寝室/截图_TASK-011_R3_Views_03_Inside.jpg) · [门外](../Refs/17_416寝室/截图_TASK-011_R3_Views_02_416.jpg) · [可动部分制作注意点](ARCHITECTURE.md)

## 2026-12-13 · TASK-011-R3 · 楼层与门梯

两栋 Prefab、76 个既有网格、Campus.shader、CampusBuilder.cs 与楼群场景共 81 个工程文件。未新增或更换 .meta。沿用 Commons、校园网格和原图集。[清单](TASK-011/R3/Files.txt)


## 2026-12-13 · TASK-011-R2 · 建筑内装

Assets/DormFire/Building 下更新 Dorm20、Dorm21、Commons、Campus.shader、Editor/CampusBuilder.cs、73 份已有区域网格，新增两栋各 0F/1F 两份 WetRooms.asset 和对应 .meta。0F 版供标准层复用。沿用 Campus.mat、Signs.png 与校园网格。独立生成几何，23 张现场图只作本地参照。场景只更新预览相机变换。[清单](TASK-011/R2/Files.txt)


按现有来源登记，样例和 SDK 资源按包归组。授权信息以对应包的许可与发布条款为准。

| 类别 | 实际位置与内容 | 来源与状态 |
|---|---|---|
| 自有模型与材质 | [Graybox](../Assets/DormFire/Graybox/) 床组和材质、[Building](../Assets/DormFire/Building/) 楼群与生成工具、[VR](../Assets/DormFire/VR/) 手部模型。 | 已有灰盒，待细化。见[单间](TASK-009/README.md)和[楼群](TASK-011/R3/README.md)。 |
| 自有音效 | `Assets/DormFire` 下暂无音效文件。 | 火灾、警报和环境音待登记。 |
| XRI 样例 | `Assets/Samples/XR Interaction Toolkit/3.7.0`。含模型、材质、XR Origin、XR Device Simulator 和样例 UI。 | Unity XRI Starter Assets 等样例；主场景引用样例 XR Origin。 |
| PICO SDK（不随公开仓库分发） | 本公开仓库不包含 `Packages/com.unity.xr.picoxr` 的 SDK 文件；本地构建时从 PICO 官方渠道获取后放回该目录。 | PICO Integration SDK 3.4.0；许可与使用限制以官方包内 `LICENSE.md` 为准。 |

自制资产可按模块登记。引入外部素材时记录来源、许可和使用位置，发布前复核。

## TASK-005 · 2026-12-12 真实宿舍照片

来源为负责人本会话上传的五张 JPEG，编号按上传顺序。仅登记为内部设计参考，未确认对外发布或直接用作贴图的许可。下表是未来 Unity 模型建议，尚未创建资产或分配工程路径。

| 编号 | 本地路径（仓库根起） | 照片可见 | 候选模型与用途 |
|---|---|---|---|
| REF-001 | `Refs/17_416寝室/实拍_REF-001_bed-desk-wardrobe.jpg` | 黑色管架、护栏、弯折梯、木纹书架桌柜、抽屉、贴痕及漆面磨损 | C04 床桌柜组合与椅，C01 预留床梯落点 |
| REF-002 | `Refs/17_416寝室/实拍_REF-002_aisle-to-balcony.jpg` | 两侧床组夹中央通道，尽端门窗、两侧帘布、阳台栏杆，门上方可见室内挂机 | C01 房间和阳台连接，C04 玻璃门帘、栏杆与室内机 |
| REF-003 | `Refs/17_416寝室/实拍_REF-003_balcony-to-entry.jpg` | 反向看入口，床梯朝通道，入口旁墙镜，远处可见门外局部 | C01 入口与通道轴线，C04 镜面、吊扇及灯具 |
| REF-004 | `Refs/17_416寝室/实拍_REF-004_entry-transom.jpg` | 灰色房门、门上亮窗与格栅，邻近高柜和下方开放格 | C01 房门洞及开合空间，C04 门扇、锁具、高柜 |
| REF-005 | `Refs/17_416寝室/实拍_REF-005_adjacent-beds.jpg` | 同侧相邻床组、梯与桌椅的错位关系，板材色差、背板残胶 | C04 床组复用与磨损变体，C01 复核座椅和梯子占用 |

REF-002 与 REF-003 可对照入口和阳台两端，镜中物体不重复计数。两侧各两套作为平面候选。四套床桌、独立阳台、带帘玻璃门和阳台外机来自负责人要求。首批五图未清晰拍到外机本体，不能用室内白色设备替代证据。C01 待核阳台净空与机位，C04 待补外机、支架和管线近照。本批缺走廊全景、楼梯、楼层出口与室外连续资料，补充情况见下方 TASK-004。所有尺寸未知，不以砖缝、家具或透视推算准确值。

### 原件核对

源文件名为 `codex-clipboard-<标识>.jpg`。Refs/ 下的实拍图受 .gitignore 忽略，克隆后不会带回照片。保留忽略规则，另行备份原件。若需入库，确认权限后仅对下列五个精确路径单独强制添加，另行授权，禁止批量添加目录。

| 编号 | 标识 | SHA-256 |
|---|---|---|
| REF-001 | `9bf2a99b-c293-4fb8-99c1-c5d21653a61b` | `6F1BD5AC0F8498D56DBD62E276C85B830DF0DDF068F432DBE13BCF21E91F6ADA` |
| REF-002 | `8160d326-5923-486f-b138-cbc263f1d073` | `16246BF394CE6E71ECE2CF82D9EDF8AA0B4E57B22475EE0C7E3389A827A445A2` |
| REF-003 | `edb96829-9ad6-4bef-a8b6-ca997da52f06` | `4B7692434E4C5783866D12F8B28ABF0CDDB99641EBFC22095FCEE6EC75962591` |
| REF-004 | `cedac89e-9455-4670-a75a-36990fc3a620` | `81DE10E5E8FBF50818551A099049D00BCF10AF299716EE4A8E9542723C366A5C` |
| REF-005 | `3bf4b33c-b356-4ef1-90c4-89fb1eb5892a` | `273D34CDD5328B573F80A78568D91568805DC14BACBCD413E72A4FFA32625627` |

## TASK-004 · 2026-12-12 负责人补图

沿用原件命名和内部参考用途，归档 JPEG 与上传件 SHA-256 一致，实拍图仍被忽略。REF-006 补足外机形态，007–012 补充走廊与楼梯，未获得现场尺寸、完整楼层关系或室外出口。详见[空间提案](TASK-004/ROOM.md)。

| 归档路径 | 可见特征与后续模型 | 原文件标识 | SHA-256 |
|---|---|---|---|
| `Refs/18_416阳台/实拍_REF-006_balcony-ac.jpg` | C04 阳台侧墙高挂外机、支架、立管、白小砖与青绿栏杆，C01 预留侧墙 | `3d9a0915-10ec-4fed-8f38-004f37816d43` | `E3D07AE1ADED236BC4396E077364858BCCDB4D4E7639098EFF1C6915CB5D17F1` |
| `Refs/12_寝室走廊/实拍_REF-007_corridor.jpg` | C01 双侧门廊道，C04 浅色砖、黑踢脚、吊顶灯具 | `7d6b2395-a0bd-4fa0-8aa5-b0d8bf04db49` | `290633D6AC7D815F3D7F37A38DC4B71208481475F48F8BBDE033B8D6012AFCC2` |
| `Refs/11_楼梯间与平台/实拍_REF-008_floor-door.jpg` | C01 楼梯间双扇门，C04 楼层牌。6F 仅为可见标记 | `f6efc3e2-2518-4ce8-bfbe-c1abbee25fc7` | `27E362571C6FE5BF1655878E2EF76339534B58CAB0D53B5658682708A950ABE0` |
| `Refs/11_楼梯间与平台/实拍_REF-009_landing-window.jpg` | C01 中间平台，C04 青绿框窗、金属栏杆 | `456cbc60-2ce1-4fbe-84e7-56e2c0e5b495` | `3032A6EFC0F0511B2CE75C99F5F4D76919E778335E4F7014A4CEADC2E96C5623` |
| `Refs/11_楼梯间与平台/实拍_REF-010_return-flight.jpg` | C01 折返梯段，C04 灰色踏步和深色扶手 | `a9327e30-2a4f-40fd-a4ee-e41c283eb208` | `6868EEF4365AA9DC3A1C79430A94BF6FF773435F7A1111EB4BFB5A7711D842F2` |
| `Refs/11_楼梯间与平台/实拍_REF-011_night-landing.jpg` | C04 邻楼夜景和标识反光。标识方向不作为游戏路线依据 | `a2dea190-a5d0-4d81-a318-39e3d9a38fea` | `D51946867DF16442F3C97A7A192396627FB5A0DD9B40B2C93AB6B60EAFDDCD60` |
| `Refs/11_楼梯间与平台/实拍_REF-012_first-floor.jpg` | C01 首层平台接室内过渡，C04 双扇门与楼层牌 | `e34d848f-ab56-483c-aeb3-af671e11a034` | `D07497876077B8E4CD77AB07AABAA7572CD1AD16030089ADDB3A73029BBE0439` |

## TASK-011 · 2026-12-13 · 双楼建筑灰盒

独立 Agent 自制 [Building](../Assets/DormFire/Building/) 的 Dorm20、Dorm21、Commons 三份 Prefab、74 个分区网格、Campus 材质与 Built-in 着色器、Signs 图集、Editor/CampusBuilder.cs 及对应 .meta，供 [DormBuilding_Graybox](../Assets/DormFire/Scenes/DormBuilding_Graybox.unity) 使用。复用 009 床组与材质、003 桌面和 010 VR 玩家。图集自绘并用本机微软雅黑粗体栅格化文字，未分发字体文件，正式发布前核对字形授权。未导入第三方模型或新增照片。原 REF-001–012 只作视觉参考，新 11 图仅取得文字描述。[设计图、实景与来源](TASK-011/README.md) · [清单](TASK-011/Files.txt)。
