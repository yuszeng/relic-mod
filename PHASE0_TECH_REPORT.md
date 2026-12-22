# 阶段 0：源码审查与技术方案（v0.46D）

> 审查基准：`C:\Program Files (x86)\Steam\steamapps\common\Probably Stolen\Probably Stolen_Data\Managed\Assembly-CSharp.dll`（2026-12-11，反编译至 `D:\gitProject\_decompiled_046D`）
> 参考项目：`D:\gitProject\MyFirstMod`（`counterfeit_press`）及经验库 `D:\gitProject\MyFirstMod\docs\modding-knowledge\`
> 设计基准：[MOD_PLAN.md](MOD_PLAN.md)

---

## 一、工程与 Mod 入口结构（参考 `MyFirstMod`）

- **目标框架**：`netstandard2.1`，引用游戏 `Managed` 目录下的 `Assembly-CSharp.dll`、`0Harmony.dll`、`UnityEngine*.dll`、`Unity.TextMeshPro.dll`（`Private=false`），编译后自动复制到 `<GameDir>\Mods\relic_archive\`。
- **Mod 入口（`IMod`）**：
  - `Init(ModManifest)`：初始化 `ModLog` 与 `ModConfig`（配置项必须在 `Init` 定义）。
  - `OnEnable()`：订阅 `ModHook`（`OnModItemDirectoryInit`、`OnModAssetsLoaded`、`OnPlaceInventorInventoryItemEarly`、`OnGameLoadedNormal`、`OnNewGameStarted`、`OnGenerateCustomerNormal`、`OnGoingSleepEarly`/`Late` 等），安装 Harmony 补丁（唯一 Harmony ID：`com.relicarchive.*`）。
  - `OnDisable()`：成对退订所有静态事件，防止场景重载重复执行。
- **双 Mod 共存隔离**：
  - 原版不存在 `Sam Gao`（`0` 匹配），仅 `MyFirstMod` 中有 `counterfeit_sam_gao`（电话 `8813`，ID `900421001L`，人脉分组 `UndergroundMint`）。
  - 本模组所有物品 ID、NPC ID、人脉分组键（`CardSubtitle`）、电话号码、ModData 键统一使用 `relic_` 前缀，确保与 `counterfeit_press` 同时启用时零冲突。

---

## 二、核心类与方法清单（均已在 `_decompiled_046D` 核实）

| 模块 | 原版类 / 方法 | 位置 | 用途 |
|---|---|---|---|
| 物品注册 | `ModItemDirectory.InitDirectory` / `ModHook.OnModItemDirectoryInit` / `DirectoryMaster.Item` | `ModItemDirectory.cs:3-6` | 注册物品工厂与实例化（禁止对 `DirectoryMaster.Item` 打补丁） |
| 物品状态与存档 | `GameItem.state` (`TagSystem`), `ModifyTag`, `SaveManager.EncodeNode`, `SaveItemNode` | `GameItem.cs:62-64`, `SaveItemNode.cs:5-79` | 自动序列化所有非默认 `TagState`、`unitValue`、`lateUnitValue` |
| 定价公式 | `GameItem.GetCurrentValue`, `ComposeStagedValue`, `GetItemMiscValue` | `GameItem.cs:1818-1944, 1998-2010` | `Round(((unitValue+complexe)*(1+innate/100)+container)*(1+market/100)+misc)*finalFactor` |
| 零售加价 | `PlayerStore.retailMarkup` (`15`), `Difficulty.Rules.retailMarkup`, `ItemFeatureList.RetailMarkUp` | `PlayerStore.cs:103`, `Difficulty.cs:269+`, `ItemFeatureList.cs:170-182` | 正常难度默认 15%（`ValueStage.Market`） |
| 原版材料 | `MaterialDirectory` | `MaterialDirectory.cs:47,60,212,360,430,442` | 见下表实际 ID 与单价 |
| 机器与进度 | `MachineHelper`, `MachineryHelper`, `MachineProgressHelper`, `MachineryPanelRow` | `MachineHelper.cs`, `MachineProgressHelper.cs`, `MachineryPanelRow.cs` | 电池(idx 0)、模组区(idx 1)、业务面板(idx 2+，只追加不重排) |
| 3D 打印机 | `MachinePrinter.Printer`, `FinishPrinting`, `ModuleDirectory` | `MachinePrinter.cs:76-274`, `ModuleDirectory.cs:103-143` | 芯片 `PRINTER_CHIP_TAG`、工作量、耗电、模组加成 |
| 陈化/做旧 | `MachineWineRack.AgeWell`, `AgableHelper.OnAge` | `MachineWineRack.cs:21-91`, `AgableHelper.cs:3-48` | 按晚累计经验参考（`lateUnitValue` 适合平加 +5） |
| 模组效果 | `ModuleHelper.ComputeModuleEffect`, `MachineryHelper.GetCurrentQualityBonus`, `MachineHelper.GetModules` | `ModuleHelper.cs:17-37,242-287`, `ModuleDirectory.cs:169-277` | 检测高级质量模组（`system_module_fineness` 等） |
| 集水器限制 | `MachineMoistureFarm.ApplySharedAir`, `GetSharedAirPercent` | `MachineMoistureFarm.cs:7,113-123` | `1f + 0.25f * (runningFarms - 1)` 共享空气惩罚 |
| 橱窗统计 | `ShowcaseHelper` (`GetTypeCount`, `GetTypeTotalValue`, `GetDisplayCaseType`, `GetDisplayCasePrediction`) | `ShowcaseHelper.cs:96-133,253-308,422-438` | 仅遍历 `showcaseElement.childItems` 直接子物品，不递归容器 |
| 星期与生成 | `StoreStation.Instance.dayCounter`, `StoreCalendar.GetDayOfWeek`, `StoreClientManager.GenerateClient` | `StoreCalendar.cs:47-60`, `StoreClientManager.cs:152-196` | `dayCounter % 7 == 3` 为周三；`ModHook.OnGenerateCustomerNormal` 加客 |
| 拾荒客货池 | `StoreClientList.CreateScavGeneral`, `AddScavGeneralStock` | `StoreClientList.cs:1697-2025` | 供货商拾荒客上架入口 |
| 水交易防伪 | `ItemFeature` (`fakeCondition`, `realCondition`, `IsFeatureMatch`, `ExposeFeature`), `StoreClient.canClientExposeFeature` | `ItemFeature.cs:59,487-675`, `StoreClient.cs:570-596,723-813` | 柜台摆放时检测真伪并触发对质/扣声望/揭露 |
| 人脉与请求 | `ModHelper.AddNetworkUpgrade`, `IsNetworkUpgradeUnlocked`, `StoreRequest` | `ModHelper.cs:318-365`, `StoreRequest.cs:4-325` | 王尔德人脉（需在读档/新档后注册）；`StoreRequest` 仅单步配送 |
| 资源与本地化 | `ModLoader.cs`, `ModHelper.GetLocalized`, `ModHelper.PlaySound`, `LocHelper.cs` | `ModLoader.cs:1996-2263`, `LocHelper.cs:23-415` | `Textures/Items/`, `Sounds/`, `Localization/zh.csv` & `en.csv` |

---

## 三、原版材料 ID 与单价核对

| 中文名 | 原版 ID | 原版 `unitValue` | `MOD_PLAN` 原估值 | 备注 |
|---|---|---:|---:|---|
| 废金属 | `scrap_metal` | 10 | 10 | 一致 |
| 金属线 | `wire` | 16 | 16 | 一致 |
| 普通电子零件 | `common_electronic` | 33 | 33 | 一致 |
| 金属锭 | `metal_ingot` | 50 | 50 | 一致 |
| 打印耗材 | `printer_plastic` | 12 | 12 | 一致 |
| 玻璃碎片 | `glass_cullet` | **15** | 2 | **差异点**：原版实际为 15 |

---

## 四、高风险待验证项核查结论（对应 `MOD_PLAN.md` §十六）

1. **水交易防伪与仿制品挂载**：原版通过 `ItemFeature`（`fakeCondition` vs `realCondition`、`isExposable = true`）和 `StoreClient.CanClientExposeThisFeature` 判定。但 `ClientCanExposeFunc` 只硬编码识别水/酒类别。**方案**：遗物仿制品挂载自定义 `ItemFeature`（类别 `"CATEGORY_RELIC_AUTHENTICITY"`），并通过 Harmony 补丁 `StoreClient.CanClientExposeThisFeature`（或包装 `canClientExposeFeature`），按 NPC 是否携带「鉴定机」属性决定是否识破。
2. **橱窗是否统计容器内部物品**：**否**。`ShowcaseHelper` 只遍历 `showcaseElement.childItems`。**方案**：对 `ShowcaseHelper.GetTypeCount`、`GetTypeTotalValue`、`GetDisplayCaseType`、`HasMerchandise`（以及 `PlayerStore.GetTypesByValue` 如必要）打 Harmony 补丁，当直接子物品为 `relic_showcase` 时展开其内部 5×5 容器物品参与统计与价值计算。
3. **灯牌吸引顾客**：`ShowcaseHelper.GetDisplayCasePrediction()` 硬编码检查 `IsShowcaseContainItemById("sign_*")`。**方案**：Harmony Postfix 挂钩 `GetDisplayCasePrediction`（及 `HasShowcaseSpecialItem`），检测到 `relic_sign` 时按概率生成遗物相关顾客。
4. **3D 打印机复用**：`MachinePrinter` 单次仅支持 1 枚芯片槽 + 1 个输入网格 + 1 个输出网格，无多任务队列；且原版性能模组为 +16%、效率模组为 +16%（`MOD_PLAN` 制作机设计为 ±25%）。**方案**：复用 `MachineProgressHelper` + `MachineryHelper` + `PRINTER_CHIP_TAG`（或专属芯片 tag）实现单槽芯片制造，并在制作机内部按设计比例（或读取模组槽后按 ±25% 缩放）计算速度与耗电。
5. **做旧机与酿酒机复用**：原版 `MachineWineRack` 硬编码限制酒瓶，但 `AgableHelper` 逻辑极简。**方案**：参考 `MachineWineRack` 结构自建 6×4（或自定义大小）做旧机，每晚扣电后将容器内遗物自定义做旧晚数 tag `+1`、并直接 `item.lateUnitValue += 5`（因 `lateUnitValue` 在 `GetCurrentValue` 中不乘 `marketMult`，严格满足「每晚直接 +5 信用点、不乘品质倍率、取出保留、无上限」）。
6. **拾荒客商品池扩展**：Harmony Postfix 挂钩 `StoreClientList.AddScavGeneralStock()`，直接按概率向 `PlayerStore.Instance.AddDirectSellingItemToTable(...)` 追加冰块/土块，不改动原版 `packedFoodTable` 与刷新权重。
7. **顾客预算、上层区顾客、收藏家/研究家**：原版无收藏家/研究家类，需用 `StoreClient` 工厂构建（`SetBudget` + `willAcceptItem` / `clientBuyingTagList`），通过 `ModHook.OnGenerateCustomerNormal` 注入。
8. **集水器限制与九头蛇过滤器配方**：Harmony 补丁 `MachineMoistureFarm.ApplySharedAir` 与 `GetSharedAirPercent` 解除惩罚；九头蛇过滤器原版无 3D 打印芯片，需新建 `PRINTER_CHIP_TAG` 芯片物品（产出 `hydroreed_filter` 或 `water_filter_adv`，以实际物品确认后为准）并在研究任务解锁后开放购买。
9. **品质、真伪、做旧晚数存档**：全部写入 `GameItem.state`（`ModifyTag`）+ `unitValue`（基础价值×品质倍率）+ `lateUnitValue`（`5 × 做旧晚数`）。`SaveItemNode` 原生完整序列化，不改存档结构。
10. **与 `MyFirstMod` 冲突排查**：已核对 `Victor.cs` 与 `WildeNetwork.cs`，使用独立 ID 前缀与独立电话/人脉分组键即可完全隔离。
11. **Windows 编译与安装**：本机游戏位于 `C:\Program Files (x86)\Steam\steamapps\common\Probably Stolen`，`dotnet build` 可直接编译 `netstandard2.1` 并安装至 `Mods\relic_archive\`。

---

## 五、美术与音效资源复用清单

- **优先复用原版图集**（`Items/itematlas`、`Items/items_tool`、`Items/items_tool2`、`Items/items_winemaking`、`Items/items_sign`、`Items/items_amenities`、`SpriteDict` 现成 NPC 立绘等），可极大减少初期贴图工作量；
- 冰块（4 种外观）、土块（4 种外观）、20 种遗物、展示柜、切开机、翻新机、遗物灯牌、专属芯片底图（共用 1 套底图 + 颜色/角标区分）及 3 名新 NPC 头像/立绘，可在阶段 1~8 分批用 `Textures/Items/*.png` 补齐，前期原型可先占位原版贴图跑通逻辑。
- 音效直接复用 `AudioDirectory` 原版音效，必要时再补 `Sounds/*.wav`。

---

## 六、分阶段实施路线（严格按 `MOD_PLAN.md` 阶段 1 → 9 推进）

1. **阶段 1：工程骨架 + 基础物品系统**（`.csproj`、`manifest.xml`、`ModEntry`、`ModConfig`、8 种封存块 + 20 种遗物 + 品质/做旧数据与 Tooltip + 存档验证）。
2. **阶段 2：封存物品供应**（拾荒客 Postfix、周三遗物挖掘师、王尔德雇佣矿工后台 2 天结算）。
3. **阶段 3：切开机**（机器窗口、面板顺序锁定、空块/档次/品质/损坏判定、3 级升级）。
4. **阶段 4：翻新机与做旧机**（残缺→普通→完美 + 高级质量模组限制；每晚 `lateUnitValue += 5` 累计）。
5. **阶段 5：制作机**（20 种芯片 + 8 套配方 + 仿制品质 + 性能/效率模组 + 山姆路线门控）。
6. **阶段 6：交易与鉴定**（`ItemFeature` 仿制品防伪、NPC 鉴定机属性、普通/上层区/收藏家/研究家买家与预算）。
7. **阶段 7：展示柜与灯牌**（3×3 展示柜内含 5×5 空间、橱窗递归统计 Harmony 补丁、遗物灯牌吸引补丁）。
8. **阶段 8：NPC、任务与剧情**（挖掘师、收藏家 3 阶段委托、研究家 3 阶段任务 + 集水器/九头蛇解锁、山姆·高保护/出卖分支、本地化文本）。
9. **阶段 9：整合测试与 Release 构建**（新档/旧档回归测试、清单核验）。
