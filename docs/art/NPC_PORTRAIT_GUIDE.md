# NPC 立绘出图规范（Nano 像素风统一指南）

本文档沉淀项目内自定义 NPC 半身立绘（`Textures/Items/relic_npc_*.png`）的统一生成规范，确保所有新旧 NPC 在像素颗粒度、眼型比例、描边、配色和画布对齐上与原版角色保持一致。

---

## 1. 通用画风前缀（每次出图直接拼接在最前面）

```text
16-bit pixel art character bust portrait, strictly matching the exact pixel grid size, eye shape, eye size, facial proportions, crisp 1px dark outline, muted cyberpunk wasteland color palette, and framing of the reference portrait. Centered front-facing bust up from chest to head, bottom-aligned to the bottom edge of a 768x768 canvas with ~28% empty space at the top, pure transparent background, no anti-aliasing, no blur, no smooth gradients, no soft airbrush blush, no text, no UI.
```

---

## 2. 垫图与工作流铁律

### 2.1 新建角色（严格只垫 2 张，避免多图打架）
- **图 1（画风 / 眼型 / 头身比锚点）**：
  - 上层区 / 精致气质角色：垫 `Textures/Items/relic_npc_sylvie.png`
  - 下层区 / 废土赛博角色：垫 `Textures/Items/relic_npc_ruby.png`
- **图 2（服饰与主色盘参考）**：
  - 从 `vanilla_assets/characters/` 中只选 **1 张**最贴合服饰类型的原版角色图（如 `femaleUpper_1.png`、`femaleSci_0.png`、`maleBM_0.png` 等）。
  - **主色盘交由垫图决定**，提示词里不要强行堆砌与垫图冲突的颜色词。

### 2.2 同角色表情 / 灵魂互换变体（严格只垫 1 张）
- **只放刚生成的本尊图**，切勿混入第二张原版参考图。
- 提示词在通用前缀后直接拼接以下锁定模板：

```text
Exact pixel-for-pixel match of the character in the reference image: keep the exact same body, posture, arms, hair, accessories, and outfit completely unchanged. ONLY change the facial expression: [在此填写目标表情描述].
```

### 2.3 追问修改 vs 重跑分界
- **适合原对话追问**：仅微调表情、去掉某个小配饰、微调发饰等局部改动。
- **必须新开一轮重跑**：一旦出现**像素颗粒偏细、眼型跑写实、柔和渐变腮红、或衣服大轮廓跑偏**（例如礼服画成夹克/维多利亚古装），直接新开对话重新垫图生成，不要继续在歪图上耗次数。

---

## 3. 避雷清单（已踩坑总结）

- **防跑偏复古 / 奇幻 RPG 风**：
  - 避免使用 `ruffles`（荷叶边）、`capelet`（小斗篷）、`brooch`（宝石胸针）、`gold embroidery`（金绣）等词，极易把模型拉出赛博废土像素风并带出柔边渐变腮红。
- **防跑偏写实细长眼**：
  - 避免使用 `sharp cool eyes` 这类写实眼型词；改为明确要求：
    `Strictly copy the exact pixel eye style and shading from the reference portrait (do not draw narrow realistic eyes).`
- **防上层区裙装画成硬朗赛博夹克**：
  - 画上层区礼服/裙装时明确写 `elegant upper-district evening dress`，并显式排除 `NO jacket, NO tactical seams`。
- **防阴影过糊 / 像插画而非像素**：
  - 必要时在末尾补强：`flat cel-shaded 3-tone skin shading, strict low-resolution pixel clusters matching the reference portrait.`
- **防姿势与裁切高度漂移**：
  - 固定写 `Arms relaxed naturally at her/his sides`，底边贴齐 `768x768` 画布底部、顶部留白约 `28%`，确保进游戏后经 `RelicPortraitRegistry.FitClientSprite` 处理仍与所有 NPC 站在同一水平线。

---

## 4. 工程接入速查
- **存放路径**：`Textures/Items/relic_npc_{key}.png`（透明底 PNG，建议 `768×768`）。
- **代码注册**：在 `Story/RelicPortraitRegistry.cs` 中添加常量并加入 `AllKeys` 数组。
