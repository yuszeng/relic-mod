---
name: relic-release
description: >-
  RelicArchive 模组发版与发布标准流程：拉取代码核对改动、检查文案与本地化一致性、检查 Player.log 异常、
  更新 workshop.vdf 的 changenote、生成 Steam 创意工坊 BBCode 更新区块与社区公告、执行 Release 构建部署并提示上传。
---

# RelicArchive 发版与发布流程

当用户要求「准备发布 / 写更新公告 / 更新 `workshop.vdf` / 构建上传」时，按以下顺序执行：

## 1. 汇总本次发版改动
1. 执行 `git status -s`、`git fetch origin`，确认无冲突后按需 `git pull --ff-only origin main`（保留本地未提交的美术/资源文件）。
2. 读取 `workshop.vdf` 当前的 `"changenote"`，确定上次发布对应的提交点。
3. 运行 `git log --oneline <last_release>..HEAD` 整理自上次发布以来所有玩家可见的新增、调整、美术更新与修复。

## 2. 发布前核查
1. **文案与本地化一致性**：
   - 检查 `Localization/zh.csv`、`Localization/en.csv`、`Books/guide_relic.json` 及相关 C# 兜底字符串，确保数值、概率、解锁前置与最新代码一致。
   - 检查王尔德人脉标题保持简洁（不把物品清单或电话号码塞进括号标题）。
   - 检查是否存在重复 CSV 键（尤其是 UI 标题类键）。
   - 多行 CSV 文本使用字面量 `\n`。
2. **日志检查**（若用户刚运行过游戏）：
   - 检查 `C:\Users\yus\AppData\LocalLow\Questing Goose Studio\Probably Stolen\Player.log` 是否存在 `Init failed`、`Not loaded`、`Harmony` 报错或模组缺失键警告。

## 3. 生成三份发布文案
统一风格规则：
- 使用简洁逐条列表（`•` 开头），每条一句话概括玩家可见内容，**不写代码符号或文件路径**。
- 数值范围统一用 `-`（如 `1-2`、`3-5`、`60%`），避免同一行出现多个 `~` 触发 Markdown 删除线。

产出内容：
1. **`workshop.vdf` 的 `"changenote"`**：
   - 直接写入 `workshop.vdf`，**禁止使用 `\n` 转义**，必须使用真实换行。
   - 保留 `appid`、`publishedfileid`、`contentfolder`、`previewfile` 原样不动。
2. **Steam 创意工坊简介「最新更新」区块（BBCode）**：
   - 使用 `[h2]` / `[list]` / `[*]` / `[b]`，确保标签完整闭合。
   - 提醒用户整篇简介需控制在 `8000` UTF-8 字节以内。
   - 保留更新后重批/重订阅排查提示。
3. **社区公告（如小黑盒）**：
   - 标题严格不超过 `30` 字。
   - 正文简洁口语化，仅标注建议附带本次新增的配图/动图，不重复旧图。

## 4. 构建部署与上传提示
1. 检查游戏进程是否已关闭（避免 `MSB3027` / `MSB3021` 占用 `RelicArchive.dll`）。
2. 执行：
   ```powershell
   dotnet build RelicArchive.csproj -c Release
   ```
3. 确认 0 错误并已自动同步至 `C:\Program Files (x86)\Steam\steamapps\common\Probably Stolen\Mods\relic_archive`。
4. 提示用户运行 `upload_workshop.bat` 通过 `steamcmd` 上传。
