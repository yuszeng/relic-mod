# RelicArchive 项目开发与发布规范

## 1. 贴图与美术规范
- **像素网格基准**：游戏内 `1 格 = 16×16` 像素（`1×1 = 16×16`、`2×1 = 32×16`、`3×1 = 48×16`、`3×3 = 48×48`）。
- **加载方式**：`Textures/Items/{spriteKey}.png` 由 `ModContext.ApplySpriteWithFallback` 优先加载；每张 PNG 为单个静态精灵（不是多帧雪碧图）。代码中的 `gridWidth` / `gridHeight` 必须与 PNG 尺寸除以 `16` 一致。
- **旧存档贴图兼容**：原版 `SaveManager.Load` 会用旧存档的 `spriteAtlasPath` / `spritePath` 覆盖物品，但不会重置 `useSpriteFromMod`。为已有物品补加新 PNG 时，必须在 `RelicItemModule.NormalizeSavedModSprite` 中（且当 `identifier != spriteKey` 时显式处理）将旧路径切回模组贴图，避免读档出现 `unknownSprite` 错误。
- **仿原版改图/换色**：以 `vanilla_assets/items/` 中对应原版贴图为底图，严格保留原版像素尺寸、外轮廓、金手指/引脚与明暗层次，仅替换主体配色（如寒星冰青色、地脉琥珀古铜色，集成芯片采用平滑渐变过渡）。
- **NPC 立绘出图规范**：详见 `docs/art/NPC_PORTRAIT_GUIDE.md`（新建角色严格垫 2 张图：画风锚点 `relic_npc_sylvie.png` / `relic_npc_ruby.png` + 1 张原版服饰参考；表情/换魂变体严格只垫 1 张本尊图；`768×768` 透明底、底边对齐、顶部留白约 `28%`）。
- **预览对比图**：向用户展示像素图对比时使用 `NEAREST` 最近邻放大；更新预览图时更换文件名，避免界面按同路径缓存旧图。

## 2. 构建、扫描与部署规则
- **构建部署**：在仓库根目录执行 `dotnet build RelicArchive.csproj -c Release`，编译后会自动同步 `RelicArchive.dll` 及 `Textures/`、`Localization/`、`Books/` 等资源至 `C:\Program Files (x86)\Steam\steamapps\common\Probably Stolen\Mods\relic_archive`。
- **占用限制**：执行构建部署前**必须先关闭游戏**，否则 `Mods\relic_archive\RelicArchive.dll` 被占用会导致 `MSB3027` / `MSB3021` 复制失败。
- **模组安全扫描器限制**：禁止调用其他对象的 `MonoBehaviour.StartCoroutine`（例如 `CustomUIManager.Instance.StartCoroutine(...)` 会被扫描器拦截）。UI 布局刷新改用 `LayoutRebuilder.ForceRebuildLayoutImmediate(...)` 同步处理。

## 3. Steam 创意工坊更新与文案规则
- **上传流程**：确认已关闭游戏并完成 `Release` 构建部署后，运行 `upload_workshop.bat` 通过 `steamcmd` 读取 `workshop.vdf` 上传。
- **`workshop.vdf` 格式**：`"changenote"` 字段中**不要写 `\n` 转义**（`steamcmd` 会原样显示 `\n`），必须直接使用**真实换行**。
- **更新说明风格**：
  - 使用简洁的逐条列表（`•` 开头，每条一句话概括玩家可见的新增、平衡或修复内容，不写代码符号或文件路径）。
  - 数值范围统一用 `-`（如 `1-2`、`3-5`、`15%-20%`），避免同一行出现多个 `~` 触发 Markdown 删除线。
- **每次更新同步产出双端公告**：
  - 准备发布/更新时，除更新 `workshop.vdf` 的 `"changenote"` 外，需同步提供：① **Steam 创意工坊简介更新**（附带最新更新说明，并校验整篇 BBCode 严格控制在 `8000` UTF-8 字节以内、标签完整闭合）；② **社区发布更新公告**（如小黑盒公告：标题严格不超过 `30` 字，仅附本次新增配图/动图，不重复附带此前已发过的旧图）。
- **本地化文件**：`Localization/zh.csv` 与 `Localization/en.csv` 中的多行文本使用字面量 `\n` 表示换行。
