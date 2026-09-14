# 《U农场》游戏策划文档 (Game Design Document)

> **英文名**: Unity Farm

> **版本**: v0.6 (MVP1 P7 同步，长期愿景保留)  
> **最后更新**: 2026-09-12  
> **状态**: MVP1开发已收口，先验证与调整，再进入MVP2；后续章节为长期设计
> **MVP1 执行基线**: [MVP1-执行方案.md](MVP1-执行方案.md)；本 GDD 描述长期愿景，M1 的范围、数值与生命周期以执行基线为准

## MVP1 当前实现与验证边界（验证与调整期，2026-09-14）

**MVP1开发交付已收口，当前进行MVP1验证与调整；必要调整和复验完成、用户确认后才进入MVP2。** P7来源为用户整体技术手动确认，学习效果及未取得的自动／测量证据不伪装通过。原测试存档已有恢复落盘记录，当前依赖与历史基线分开记载。权威入口为[执行方案](MVP1-执行方案.md)、[验证与调整](MVP1-验证与调整.md)和[收口后证据](validation/P7/post-closeout-status-20260914.md)；后文长期愿景不是当前承诺，不开始MVP2。

- 首次新存档为两块成熟田（field_1/wheat、field_2/carrot）、一架外驱无人机、三个引用槽但仅0可赋值；只有Start/Update两个玩家代码槽。
- 每次Run创建快照并锁编辑，Start一次，Update按完整指令遍计数，目标周期一个缩放秒；动作逐条等待、超时不重入不追帧。停止保留世界；重置恢复本次进入检查点、回滚本次收益并保留指令/引用。
- 小麦30s、产量3、单价2g；胡萝卜20s、产量2、单价3g。成功收获分别结算6g，HUD是累计产量，不是库存。Water可选，湿润10s内固定+10%，重复只刷新不叠加。
- M1完成只读真实累计核心结果：两作物各至少两次成功收获且金币≥15g。没有点击奖励或完成补奖；第三田仅锁定15g预告，水井/自驱不解锁。
- 仅保存完成、累计金币/产量/次数与完成提示去重。不保存代码、引用、引导步骤或世界计时；未完成重进从步骤0重开，已收获过的作物从完整生长期重建，无离线收益。重置回滚当前完成/收益但不回滚提示去重；已完成进入基线保留。
- 相机固定位置(-20,20,-20)、旋转(35.264,45,0)、Size10；正式uGUI/EUI、参考2560×1440/Match0.5，必须实际验证1920×1080和2560×1440。
- 引导只提供目标。正式学习验证由至少三名未读策划案的真人独立完成；主持不得泄露MoveTo修正答案。[材料入口](validation/P7/README.md) 区分技术验收和真人结果。

---

## 一、项目概述

### 1.1 一句话描述

《U农场》是一款**卡通 3D 风格的编程学习增量游戏**，玩家通过编写代码（而非手动点击）来驱动农场自动化生产，在游戏中自然习得 C# 编程能力。

### 1.2 核心灵感

| 灵感来源 | 借鉴要素 |
|----------|----------|
| **《编程农场》(Python版，灵感原型)** | "编程驱动自动化"核心机制 |
| **Cookie Clicker / 点曲奇** | 增量游戏指数增长、解锁升级的乐趣循环 |
| **《星露谷物语》/《动物森友会》** | 农场题材、轻松明快的氛围 |
| **Human Resource Machine / 7 Billion Humans** | 用编程解谜的学习曲线设计 |

### 1.3 核心差异化

> 不是"在游戏里学编程"，而是**"编程本身就是游戏玩法"**。

- 传统增量游戏：点击 → 自动化（买建筑/升级）→ 更大数字
- 本游戏：编写代码 → 代码驱动自动化 → 更复杂的编程能力解锁 → 更聪明的代码

### 1.4 目标受众

**核心用户**：C# 零基础的新手（学生、转行者、编程兴趣者）

- 入门门槛：极低，无需任何编程前置知识
- 学习曲线：从"拼积木式指令"平滑过渡到"手写 C# 代码"
- 核心价值：在游戏中不知不觉掌握可迁移的真实 C# 编程技能

---

## 二、游戏体验

### 2.1 美术风格

| 维度 | 方案 |
|------|------|
| **渲染风格** | 卡通 3D 渲染 (Cel-shading / Toon shading) |
| **模型风格** | 低多边形 (Low-poly)，参考 Synty Studios 风格 |
| **色调** | 暖色调为主，饱和度高，明亮轻快 |
| **氛围参考** | 《动物森友会》的治愈感 +《星露谷物语》的农场温馨感 |
| **渲染管线** | Unity URP (通用渲染管线) |
| **后处理** | Bloom 辉光 + 轻微色彩分级，营造温暖日光氛围 |

### 2.2 情感目标

玩家应感受到：
- 😌 **轻松** — 没有时间压力，不惩罚错误
- 🧠 **聪明** — "我写的代码让它自动运行起来了！"
- 📈 **成长** — 从不会到会，从简单到复杂
- 🎨 **创造** — 代码是我的工具，农场是我的作品

---

## 三、核心游戏循环

### 3.1 主循环

```
┌──────────────────────────────────────────────────────┐
│                                                      │
│   编写/修改代码 ──→ 代码驱动农场自动化 ──→ 产出资源    │
│        ↑                                      │      │
│        │                                      ↓      │
│   解锁新语法/能力 ←── 科技树成长 ←── 资源积累/制造物品  │
│                                                      │
└──────────────────────────────────────────────────────┘
```

和 Cookie Clicker 的关键区别：**"点击"被"写代码"替代了**。

- Cookie Clicker：点击 → 获得饼干 → 买自动点击器 → 更多饼干
- 编程农场：写 `harvest wheat` → 获得小麦 → 解锁 `for` 循环 → 写 `for i in 1..5 { harvest wheat }` → 更多小麦

### 3.2 玩家每分钟体验

1. **观察**：看到农场有需要执行的任务（如小麦成熟了需要收获）
2. **思考**：我应该写什么代码来完成这些任务？
3. **编写**：在代码编辑器中输入指令
4. **观察反馈**：代码运行，角色/无人机执行指令，资源增长
5. **优化**：获得新语法能力后，回来改写更高效的代码
6. **重复**：面对更复杂的场景

---

## 四、核心系统设计

### 4.1 资源系统

#### 资源类型

| 类别 | 示例 | 用途 |
|------|------|------|
| **原材料** | 小麦、木材、石头、水 | 种植/采集获得，用于制造 |
| **加工品** | 面粉、木板、砖块 | 由原材料加工，价值更高 |
| **制品** | 面包、家具、工具 | 出售获得金币，推动进程 |
| **货币** | 金币 | 购买种子、升级、解锁 |

#### 资源增长模型

符合增量游戏的指数增长曲线：
- 初期：手动执行每步操作，资源增长缓慢
- 中期：循环/条件自动化，资源开始指数增长
- 后期：函数/模块化编程，管理多条自动化流水线

### 4.2 编程交互系统（核心）

#### 渐进式 DSL 设计

玩家接触的不是完整的 C#，而是一个**精心设计的 C# 真子集 DSL**（即 DSL 的每条语法都是合法 C# 语法），能力逐级解锁：

| 等级 | 解锁能力 | 代码形态 | 典型玩法示例 |
|------|----------|----------|-------------|
| **Lv 1** | 单步指令 | 按钮拼接/卡片拖拽 | `收获 小麦` |
| **Lv 2** | 顺序执行 | 简单文本命令 | `harvest wheat`<br>`plant wheat`<br>`water wheat` |
| **Lv 3** | 变量 | 引入变量存储数值 | `count = 5`<br>`harvest wheat count` |
| **Lv 4** | 循环 | `for` / `while` | `for (int i = 0; i < 5; i++) { harvest wheat; }` |
| **Lv 5** | 条件判断 | `if` / `else` | `if (wheat >= 10) { craft bread; }` |
| **Lv 6** | 函数定义 | 自定义函数 | `void FarmLoop() { ... }` |
| **Lv 7+** | 类型、类 | 完整 C# 脚本 | 接近真实 Unity C# 编程 |

#### 解释器架构

```
玩家输入文本
    ↓
┌──────────┐
│  Lexer   │  词法分析：文本 → Token 流
│ (词法分析)│  例："for i in 1..5" → [KW_FOR, ID("i"), KW_IN, NUM(1), DOT_DOT, NUM(5)]
└────┬─────┘
     ↓
┌──────────┐
│  Parser  │  语法分析：Token 流 → AST (抽象语法树)
│ (语法分析)│  例：ForLoop { variable: "i", range: 1..5, body: [HarvestCmd("wheat")] }
└────┬─────┘
     ↓
┌──────────┐
│ Executor │  运行时执行：遍历 AST，逐节点执行游戏行为
│ (执行器) │  例：调用 HarvestCommand.Execute("wheat") → 触发动画 + 资源更新
└────┬─────┘
     ↓
  反馈输出（控制台日志 + 资源变化 + 角色动画）
```

**渐近实现路线**：
- **MVP**：正则匹配的命令解析器（简单够用）
- **V2**：递归下降解析器（支持嵌套语法）
- **V3**：集成 Roslyn C# 脚本引擎（后期真 C# 语法）

### 4.3 科技树 / 成长系统

科技树的每个节点都是**编程概念的具象化**：

```
                          ┌─────────────┐
                          │   类型系统   │ (Lv 7+)
                          │  class/struct│
                          └──────┬──────┘
                                 │
                          ┌──────┴──────┐
                          │   函数定义   │ (Lv 6)
                          │  void Func() │
                          └──────┬──────┘
                                 │
                    ┌────────────┴────────────┐
                    │                         │
              ┌─────┴─────┐            ┌──────┴──────┐
              │  for 循环  │            │  if 条件判断 │ (Lv 4-5)
              │  while     │            │  if/else    │
              └─────┬─────┘            └──────┬──────┘
                    │                         │
                    └────────────┬────────────┘
                                 │
                          ┌──────┴──────┐
                          │    变量      │ (Lv 3)
                          │  int count  │
                          └──────┬──────┘
                                 │
                          ┌──────┴──────┐
                          │  顺序指令    │ (Lv 2)
                          │  harvest... │
                          └──────┬──────┘
                                 │
                          ┌──────┴──────┐
                          │  按钮指令    │ (Lv 1)
                          │  拖拽卡片    │
                          └─────────────┘
```

解锁条件结合了 **游戏资源消耗 + 编程挑战验证**：
- 例：解锁 `for` 循环需要：500 金币 + 完成"顺序指令效率挑战"（证明玩家确实需要循环来减少重复代码）

### 4.4 制造系统

```
原材料 ──→ 加工站 ──→ 加工品 ──→ 制造台 ──→ 制品 ──→ 出售 → 金币
   │                                              │
   │          ┌─────────────────────┐             │
   └──────────│  玩家代码控制全流程  │─────────────┘
              └─────────────────────┘
```

例：`小麦 → 磨坊(面粉) → 烤炉(面包) → 市场(出售)`

玩家需要编程协调多种资源和多个生产设施之间的物流。

### 4.5 代码编辑器 UI

#### 设计要点

| 要素 | 方案 |
|------|------|
| **基础控件** | Unity UI Toolkit / uGUI 自制 |
| **语法高亮** | 基于正则的简单高亮（关键字着色） |
| **自动补全** | 基于已解锁能力的上下文提示 |
| **错误提示** | 友好的中文错误提示（非编译器原生英文报错） |
| **代码运行可视化** | 执行到的行高亮，关联的角色在 3D 场景中同步行动 |
| **代码模板/商店** | 提供可购买的代码片段模板，降低门槛 |

#### 编辑器布局

```
┌────────────────────────────────────────┐
│ 工具栏：[运行▶] [停止■] [速度x1▼] [重置] │
├──────────────────────┬─────────────────┤
│                      │                 │
│   代码编辑器区域      │   3D 农场场景    │
│   (语法高亮)         │   (角色执行代码) │
│                      │                 │
│   1 │ for (int i...  │   🤖 → 🌾      │
│   2 │   harvest...   │   无人机飞向     │
│   3 │   plant...     │   小麦并收获     │
│   4 │ }              │                 │
│                      │                 │
├──────────────────────┴─────────────────┤
│  控制台输出：                            │
│  > 收获小麦 x5 | 种植小麦 x5 | 循环完成   │
│  💰 +25 金币                            │
└────────────────────────────────────────┘
```

---

## 五、核心玩法与 C# 深度绑定

> **设计哲学："痛苦驱动学习"**  
> 不是"先学 for 循环，然后用它"；而是"先让玩家手写 10 遍重复指令痛不欲生，再递给 ta for 循环"。  
> 玩家不是在完成教学关卡，而是在解决自己眼前的效率问题——每个 C# 概念都在玩家"真正需要它"的时刻才出现。

### 5.1 "痛而后得"学习循环

这是本游戏区别于所有编程教学产品的核心体验，每一层都遵循：

```
  现有能力不够用了
        ↓
  玩家感受到"痛"（重复劳动、手动操作太多）
        ↓
  游戏抛出"这里好像有更好的办法……"（暗示但不剧透）
        ↓
  玩家主动解锁/研究新技术
        ↓
  获得新 C# 能力，旧痛点消失
        ↓
  新能力带来新复杂度（更多田、更多资源、更多并行任务）
        ↓
  循环
```

**具体例子——如何让玩家"求" for 循环**：

1. 玩家有 3 块田，手动写 3 行 `harvest`，**感觉还不错**
2. 游戏奖励 2 块新田（5 块），写 5 行还行，**稍微有点烦**
3. 完成里程碑后一次性解锁 5 块田（10 块），**玩家开始烦躁**
4. NPC 走过来："我注意到你在重复写同样的指令……农场协会发明了一种叫 '循环' 的技术，要不要了解一下？"
5. 科技树出现 "for 循环" 节点，需要 200 金币解锁
6. 玩家解锁——10 行代码变成 3 行，**Aha! 时刻**

### 5.2 C# 概念 → 游戏痛点 → 解锁能力 完整映射

#### 第一层：语句与方法调用（0 基础入门）

| 游戏场景 | 痛点 | 解锁的 C# 概念 |
|----------|------|---------------|
| M1两块初始田、一个无人机；先做单田练习 | 建立引用，理解调用与参数 | `drones[0].Harvest("field_1", "wheat");` |
| 农田多了，指令必须精确 | 打错字会失败 | **方法名、字符串参数、分号** |
| 不同作物需要不同处理 | 需要知道调用哪个方法 | **方法调用与参数** |
| 无人机有冷却时间 | 盲目执行会浪费 | **方法返回值**：`bool ok = drone.Harvest(...);` |

```csharp
// 玩家最初写的代码（3块田，硬扛）
drone.Harvest("field_1");
drone.Harvest("field_2");
drone.Harvest("field_3");
drone.Plant("field_1", "wheat");
drone.Plant("field_2", "wheat");
drone.Plant("field_3", "wheat");
// 6 行。玩家觉得"还行吧"……
```

#### 第二层：变量与类型（农场账本）

| 游戏场景 | 痛点 | 解锁的 C# 概念 |
|----------|------|---------------|
| 仓库满了还收获，资源浪费 | 不知道还剩多少库存 | **变量**：`int wheat = Storage.Get("wheat");` |
| 制造面包需要 5 小麦，不知道够不够 | 需要比较数量 | **int 类型 + 比较运算符** |
| 资源有小数（水分、成熟度） | int 不够用 | **float / double 类型** |
| 成熟/未成熟判断 | 需要状态标记 | **bool 类型** |
| 田名不能写错 | 字符串容易打错 | **string 变量引用** |

```csharp
// 玩家开始用变量做账本管理
int wheat = Storage.Get("wheat");
int capacity = Storage.Capacity;
int space = capacity - wheat;  // 还能装多少

if (space >= 5) {
    drone.Harvest("field_1");
    drone.Harvest("field_2");
}
```

#### 第三层：条件判断（智能决策）

| 游戏场景 | 痛点 | 解锁的 C# 概念 |
|----------|------|---------------|
| 有些作物熟了、有些没熟 | 无效 harvest 浪费体力 | **if / else** |
| 下雨天不需要浇水 | 雨天空转浇水浪费 | **if + bool 表达式** |
| 优先处理快腐烂的作物 | 需要优先级排序 | **else if 链** |
| 多种情况排列组合 | 嵌套 if 难读 | **switch**（后期引入） |

```csharp
// 痛点时刻：雨天 drone 白白转了一圈
drone.Water("field_1");  // ❌ 下雨天浪费体力

// 解锁 if 之后：
if (!Weather.IsRaining) {
    drone.Water("field_1");
}
// 玩家："代码可以自己判断！"
```

#### 第四层：循环（量变到质变）

| 游戏场景 | 痛点 | 解锁的 C# 概念 |
|----------|------|---------------|
| 扩展到 10 块田 | 10 行 harvest，开始怀疑人生 | **for 循环** |
| 田的数量随扩建变化 | 硬编码行数不灵活 | **数组 / .Count** |
| 收获时只要成熟的 | 不成熟不该收 | **for + if 嵌套** |
| 田列表动态变化 | 静态代码跟不上 | **foreach** |
| "只要没熟就一直浇水" | 等待型操作 | **while 循环** |

```csharp
// 痛点时刻：农场扩展到 20 块田
// 玩家写了 20 行 harvest + 20 行 plant……
// "我受够了，有没有办法只写一遍？"

// 解锁 for 循环之后：
for (int i = 0; i < Farm.Plots.Count; i++) {
    var plot = Farm.Plots[i];
    if (plot.IsReady) {
        drone.Harvest(plot.Name);
        drone.Plant(plot.Name, "wheat");
    }
}
// 20 块田，5 行代码。第一次感受到编程的威力。
```

#### 第五层：集合与 LINQ（数据处理思维）

| 游戏场景 | 痛点 | 解锁的 C# 概念 |
|----------|------|---------------|
| 50 块田中找出所有种小麦的 | for + if 写了很长 | **Where()** |
| 统计库存有多少种不同资源 | 手动数不过来 | **Count() / Distinct()** |
| 找出价格最高的制品 | 需要排序比较 | **OrderByDescending() / First()** |
| 只要成熟作物的名字 | 不需要全部数据 | **Select()** |
| 是否所有田都种满了 | 需要一个 bool | **All() / Any()** |

```csharp
// 痛点：50 块田，找"所有种了小麦且已成熟"的
// 玩家用 for + if 写了 15 行，还经常漏条件

// 解锁 LINQ 之后：
var readyWheat = Farm.Plots
    .Where(p => p.Crop == "wheat" && p.IsReady)
    .Select(p => p.Name);

foreach (var plot in readyWheat) {
    drone.Harvest(plot);
}
// "代码读起来像英语一样自然"
```

#### 第六层：方法与函数（抽象与复用）

| 游戏场景 | 痛点 | 解锁的 C# 概念 |
|----------|------|---------------|
| 每次重写一遍收-种-浇流程 | 代码长，复制粘贴 | **方法定义 + 调用** |
| 不同作物需要不同处理 | 参数化 | **方法参数** |
| 想知道处理了多少块田 | 需要返回结果 | **return 语句** |
| 主循环调用多个子流程 | 拆解复杂任务 | **方法组合** |

```csharp
// 痛点：相同流程写了 3 遍，每遍 30 行，改一处要改 3 处

// 解锁方法之后：
void ProcessCrop(string cropName) {
    var plots = Farm.GetReadyPlots(cropName);
    foreach (var p in plots) {
        drone.Harvest(p);
        drone.Plant(p, cropName);
    }
    if (!Weather.IsRaining) {
        drone.WaterAll(cropName);
    }
}

// 主循环只要：
ProcessCrop("wheat");
ProcessCrop("corn");
ProcessCrop("tomato");
```

#### 第七层：类与面向对象（架构思维）

| 游戏场景 | 痛点 | 解锁的 C# 概念 |
|----------|------|---------------|
| 不同无人机行为不同（收割 vs 浇水） | 到处 if 判断类型 | **class 定义** |
| 新买不同类型的农场设施 | 行为不同但结构相似 | **继承** |
| 作物有不同生长规则 | 需要统一"作物"框架 | **基类 + virtual/override** |
| 不能直接改关键数据 | 防代码误破坏游戏状态 | **属性 { get; set; }** |
| 无人机电量等计算值 | 不需存储，需要时算 | **计算属性** |

```csharp
// 解锁类之后——玩家设计自己的农场架构：

class WheatFarm : FarmPlot {
    public int GrowthDays => 3;
    public override bool CanHarvest => Moisture > 0.5f && DaysPlanted >= GrowthDays;
}

class Greenhouse : FarmPlot {
    public override bool CanHarvest => DaysPlanted >= GrowthDays; // 不需水分
}

// 统一接口处理所有田地：
foreach (var plot in Farm.Plots) {
    if (plot.CanHarvest) drone.Harvest(plot);
}
```

#### 第八层：接口与抽象（高级设计）

| 游戏场景 | 痛点 | 解锁的 C# 概念 |
|----------|------|---------------|
| 收割机、浇水机、播种机都"会工作" | 想统一调度所有机器 | **interface** |
| 钓鱼竿和镰刀都是"工具" | 不同来源有共同契约 | **接口抽象** |
| 在已有代码上加功能不改原代码 | 开闭原则 | **扩展方法** |

```csharp
interface IFarmTool {
    bool CanUse(Plot plot);
    void Use(Plot plot);
}

class Harvester : IFarmTool {
    public bool CanUse(Plot p) => p.IsReady;
    public void Use(Plot p) => drone.Harvest(p);
}

class WateringCan : IFarmTool {
    public bool CanUse(Plot p) => p.Moisture < 0.5f;
    public void Use(Plot p) => drone.Water(p);
}

// 统一调度：
var tools = new IFarmTool[] { new Harvester(), new WateringCan() };
foreach (var tool in tools) {
    foreach (var plot in Farm.Plots) {
        if (tool.CanUse(plot)) tool.Use(plot);
    }
}
```

#### 第九层：事件与委托（响应式自动化）

| 游戏场景 | 痛点 | 解锁的 C# 概念 |
|----------|------|---------------|
| 不停轮询"作物熟了吗" | 轮询浪费，CPU 空转 | **事件 (event)** |
| 作物成熟时自动通知 | 被动等待不如主动通知 | **委托 (delegate)** |
| 不同作物成熟后做不同事 | 回调逻辑 | **Lambda 表达式** |
| 收获→入库→补种自动化 | 流水线 | **Action/Func 委托链** |

```csharp
// 解锁事件之后——从"轮询"到"响应"的思维飞跃：

// 之前（轮询——每帧都在检查）：
void Update() {
    foreach (var plot in Farm.Plots) {
        if (plot.IsReady) drone.Harvest(plot); // 每帧检查，低效
    }
}

// 解锁事件之后（响应——成熟时自动触发）：
Farm.OnCropReady += (plot) => {
    drone.Harvest(plot);
    Storage.Add(plot.Crop, plot.Yield);
    drone.Plant(plot, plot.Crop);  // 自动补种
};
// "收获→入库→补种" 全自动流水线，真正的自动化
```

#### 第十层：async/await（并发与时间管理）

| 游戏场景 | 痛点 | 解锁的 C# 概念 |
|----------|------|---------------|
| 无人机一次只能做一件事 | 串行效率低 | **Task / async/await** |
| 不同类型工作可以同时进行 | 浇水不耽误收获 | **Task.WhenAll** |
| "等 10 秒再检查" | 等待型操作 | **await Task.Delay** |
| 多架无人机并行 | 并发调度 | **Task 数组 + WhenAll** |

```csharp
// 解锁 async/await 之后：

async Task FarmRoutine() {
    var harvestTask = drone.HarvestAllAsync(Farm.Plots);
    var craftTask = workshop.CraftAsync("bread", 5);
    var sellTask = market.SellAsync("wheat", Storage.Get("wheat"));
    
    await Task.WhenAll(harvestTask, craftTask, sellTask);
    // 三件事同时进行，而不是先后等待
}
```

### 5.3 C# 独有的教学优势

为什么必须是 C#，而不是通用编程逻辑？

| C# 特性 | 游戏化价值 |
|----------|-----------|
| **强类型** (`int`, `string`, `bool`) | 错误在"编译时"就被游戏拦截，给出友好中文提示，培养类型意识 |
| **字符串插值** (`$"plot_{i}"`) | 直观看到变量如何融入字符串，比 `"plot_" + i` 更优雅 |
| **LINQ** (`.Where().Select()`) | 方法链可读性极强，像搭积木一样处理数据 |
| **属性** (`get; set;`) | 数据访问看起来很自然，同时保护内部逻辑 |
| **事件** (`+=`) | 游戏天然是事件驱动的，"当 X 发生做 Y"与 C# event 完美对应 |
| **async/await** | 游戏时间管理天然异步，`await Task.Delay(1000)` 比协程更直观 |

### 5.4 深度绑定的三个锚点

```
┌──────────────────────────────────────────────────────────┐
│                                                          │
│  锚点 1：语法 = 能力                                      │
│  for/if/LINQ 不是"知识点"，是解决眼前问题的工具             │
│                                                          │
│  锚点 2：C# 特性 = 游戏机制                                │
│  事件系统 → 农场自动化                                    │
│  async/await → 多无人机并行                               │
│  LINQ → 大规模资源管理与数据分析                           │
│                                                          │
│  锚点 3：编译错误 = 游戏反馈                               │
│  漏分号 → 无人机不动 + "这行末尾好像缺了什么……"            │
│  类型错误 → 红色下划线 + "收获数量需要是一个数字哦"         │
│  未声明变量 → "这个名称还没定义，先声明一个变量吧"          │
│                                                          │
└──────────────────────────────────────────────────────────┘
```

### 5.5 完整学习曲线设计

```
能力
 ↑
 │                                    ╱  接口/抽象
 │                              ╱   事件/委托
 │                          ╱   LINQ+方法
 │                      ╱    for+if
 │                  ╱   变量
 │              ╱  顺序指令
 │          ╱ 单步指令
 │      ╱
 └──────────────────────────────────────────────→ 游戏时间

  入门期      成长期              飞跃期
  (轻松)     (渐入佳境)          (质变)

  玩家心态变化：
  "我能行" → "我懂了" → "我变聪明了" → "我在设计系统"
```

每个拐点都对应一次"先痛后得"的 Aha! 时刻。曲线故意在解锁前制造一段平缓（甚至微微下降）的体验，让玩家积压足够的动力去突破。

---

## 六、Unity 组件模型与游戏机制绑定

> **设计理念："机器即 MonoBehaviour"**  
> 游戏中所有可编程设备都是 Unity MonoBehaviour 的拟物化呈现。  
> 机器的上电自检是 `Awake()`，工作循环是 `Update()`，休眠是 `OnDisable()`，报废回收是 `OnDestroy()`。  
> 玩家不是在"学习 Unity 生命周期"，而是在**操作一台真实的机器**——这些概念是机器自然的行为，不是抽象的知识点。

### 6.1 三阶段成长路线

```
  一台基础机器               多种专业机器              多机编队协作
  学习生命周期               学习继承/基类              学习事件/回调
  
  ┌──────────┐           ┌──────┐ ┌──────┐       ┌──────┐     ┌──────┐
  │ 基础无人机 │    →      │收割机│ │浇水机│   →   │收割机│────→│浇水机│
  │          │           └──┬───┘ └──┬───┘       └──┬───┘     └──┬───┘
  │ Awake()  │              │        │              │  事件通知  │
  │ Start()  │           ┌──┴────────┴──┐         ┌─┴───────────┴──┐
  │ Update() │           │  FarmMachine │         │ 回调链：        │
  └──────────┘           │  基类         │         │ 收完→浇水→播种  │
                         └──────────────┘         └────────────────┘
```

---

### 6.2 第一阶段：启动机器 → 学习 MonoBehaviour 生命周期

> **MVP1 对齐说明（2026-09-08）**：本节描述的是跨 M1～M2 的完整生命周期学习旅程，不代表 M1 一次开放全部能力。M1 的玩家可编辑槽只有 `Start` 和教学慢速 `Update`；`Awake`、`GetComponent`、`FixedUpdate`、`LateUpdate`、`OnEnable`、`OnDisable`、`OnDestroy` 均延后到 M2 及后续。下方完整类结构是长期教学示意，不作为 M1 直接实现稿。M1 实施以 [MVP1-执行方案.md](MVP1-执行方案.md) 为准。

#### 场景设定

玩家获得第一台设备——**"基础农用无人机 MK-I"**。它看起来像一个可爱的低多边形小机器人，身上有一个电源指示灯和一个简易显示屏。

但问题是：**它不是写一行 `harvest` 就能动的**。它需要开机、充电、校准，然后才能工作。

#### 机器状态与生命周期的自然映射

| 机器行为 | Unity 生命周期 | 游戏中的表现 |
|----------|---------------|-------------|
| 🔌 **上电自检** | `Awake()` | 机器人的指示灯亮起，发出"滴滴"声，传感器和电机完成自检。代码中注册组件引用。 |
| 🚀 **首次启动** | `Start()` | 机器人第一次被激活，校准初始位置，检查任务列表。只在"开机后"执行一次。 |
| 🔄 **持续工作** | `Update()` | 每帧执行的主工作循环。机器人检查周围环境、执行任务。**这是玩家写最多代码的地方。** |
| ⚙️ **物理操作** | `FixedUpdate()` | 涉及移动、浇水（物理模拟水流）、搬运重物时使用。固定时间步长，不受帧率影响。 |
| 📸 **收尾处理** | `LateUpdate()` | 所有 Update 执行完后的收尾：统计本轮工作结果、更新 UI 显示、拍照记录。 |
| 💤 **休眠** | `OnDisable()` | 电量耗尽或玩家手动停用。保存当前进度和位置，关闭非必要传感器。 |
| ⚡ **重新激活** | `OnEnable()` | 充电完成或玩家重新启用。恢复之前保存的状态，重新校准。 |
| ♻️ **报废回收** | `OnDestroy()` | 机器被升级替换/拆解。清理内存、归还资源池、掉落可回收零件。 |

#### 玩家初次体验的代码

```csharp
// 玩家在游戏中第一次见到"完整的类结构"
// ——但这正是 Unity 中每个脚本的标准形态

public class BasicDrone : MonoBehaviour
{
    // ===== 第一阶段：开机 =====
    void Awake()
    {
        // 上电自检 — 游戏提示："你的机器正在检查各个零件……"
        battery = GetComponent<Battery>();
        motor = GetComponent<Motor>();
        sensor = GetComponent<CropSensor>();
        Debug.Log("MK-I 自检完成，所有系统正常。");
    }
    
    void Start()
    {
        // 首次启动 — 游戏提示："首次启动，无人机校准初始位置……"
        motor.MoveTo(transform.position);  // 记录初始位置
        motor.Calibrate();                  // 校准马达
        Debug.Log("MK-I 启动就绪，等待指令。");
    }
    
    // ===== 第二阶段：工作循环 =====
    void Update()
    {
        // 每帧执行的主逻辑 — 游戏提示："这是机器的大脑，每时每刻都在运行"
        if (battery.level < 10)
        {
            Debug.Log("电量不足，请求充电！");
            gameObject.SetActive(false);  // 触发 OnDisable
            return;
        }
        
        Crop nearestCrop = sensor.FindNearestReady();
        if (nearestCrop != null)
        {
            motor.MoveTowards(nearestCrop.transform.position);
            if (motor.HasArrived)
            {
                Harvest(nearestCrop);
            }
        }
    }
    
    // ===== 第三阶段：休眠与唤醒 =====
    void OnDisable()
    {
        // 休眠前保存状态 — 游戏提示："机器人进入省电模式……"
        savedPosition = transform.position;
        Debug.Log($"MK-I 休眠，已保存位置：{savedPosition}");
    }
    
    void OnEnable()
    {
        // 重新激活 — 游戏提示："充电完成，机器重新启动！"
        if (savedPosition != null)
        {
            motor.MoveTo(savedPosition);
        }
        Debug.Log("MK-I 重新激活，继续工作。");
    }
    
    // ===== 第四阶段：退役 =====
    void OnDestroy()
    {
        // 报废清理 — 游戏提示："MK-I 光荣退役"
        Debug.Log("MK-I 退役，感谢服务！");
        // 回收零件：返还一部分建造材料
        ResourceManager.Refund("iron", 5);
    }
}
```

#### "痛而后得"在这个阶段的体现

1. M1 中玩家先通过 `Start()` 与教学慢速 `Update()` 理解“一次”和“持续”的区别
2. M2 中机器升级出传感器后报告“未初始化”，由此自然引入 `Awake()` 与 `GetComponent`
3. **痛**：机器飞到一半突然没电，从半空掉下来，作物被砸坏
4. 系统提示："也许你需要在电量低时让机器自动休眠？试试 `OnDisable()`"
5. 玩家加上休眠逻辑，并发现 `OnEnable()` 可以自动恢复
6. **Aha**：玩家第一次理解了"生命周期"不是知识点，而是机器的物理规律

---

### 6.3 第二阶段：购买新机型 → 继承与基类

#### 场景设定

随着农场扩张，基础无人机不够用了——它只能做简单收获，不能浇水、不能精准播种、不能搬运重物。商店出现新机型：

| 机型 | 专长 | 价格 |
|------|------|------|
| **收割者 MK-II** | 高效收割，自带仓储 | 500 金币 |
| **灌溉者 W-1** | 自动浇水，检测土壤湿度 | 400 金币 |
| **播种者 S-1** | 精准播种，可设定间距 | 400 金币 |
| **搬运工 T-1** | 搬运资源到仓库/市场 | 600 金币 |

#### 玩家遇到的"痛"

每买一种新机型，玩家都要**重写一遍生命周期代码**：

```csharp
// 收割者 — 写了 Awake/Start/OnDisable/OnEnable
class HarvesterDrone : MonoBehaviour {
    void Awake() { battery = GetComponent<Battery>(); motor = GetComponent<Motor>(); }
    void Start() { /* 和基础机几乎一样 */ }
    void Update() { /* 收割逻辑 */ }
    void OnDisable() { /* 保存位置 — 和其他机一样 */ }
    void OnEnable() { /* 恢复位置 — 和其他机一样 */ }
}

// 灌溉者 — 又写了一遍！
class WateringDrone : MonoBehaviour {
    void Awake() { battery = GetComponent<Battery>(); motor = GetComponent<Motor>(); }  // 重复!
    void Start() { /* 又是几乎一样 */ }
    void Update() { /* 浇水逻辑 */ }
    void OnDisable() { /* 又来了 */ }
    void OnEnable() { /* 又来了 */ }
}

// 播种者 — 第三遍……玩家崩溃
```

当玩家买了第 3 种机型，代码里出现大量重复时，NPC 出现：

> *"嗨，我注意到你给每台机器都写了几乎一样的开机和休眠代码。农场工程师公会发明了一种叫「继承」的技术——把共同的部分放在一个「基类」里，每台机器只写自己独特的部分。"*

#### 解锁 `base class` 之后

```csharp
// 基类 — 所有机器的共同行为
public abstract class FarmMachine : MonoBehaviour
{
    protected Battery battery;
    protected Motor motor;
    private Vector3 savedPosition;
    
    void Awake()
    {
        battery = GetComponent<Battery>();
        motor = GetComponent<Motor>();
        Debug.Log($"{gameObject.name} 自检完成。");
    }
    
    void Start()
    {
        motor.Calibrate();
        OnMachineStart();  // 留给子类定制的初始化
    }
    
    void Update()
    {
        if (battery.level < 10)
        {
            gameObject.SetActive(false);
            return;
        }
        DoWork();  // ← 子类只需要实现这个方法！
    }
    
    void OnDisable()
    {
        savedPosition = transform.position;
        Debug.Log($"{gameObject.name} 进入休眠，位置已保存。");
    }
    
    void OnEnable()
    {
        if (savedPosition != null) motor.MoveTo(savedPosition);
        Debug.Log($"{gameObject.name} 重新激活！");
    }
    
    void OnDestroy()
    {
        ResourceManager.Refund(GetRecycleMaterial(), GetRecycleAmount());
        Debug.Log($"{gameObject.name} 退役回收。");
    }
    
    // ===== 子类只需要关心这些 =====
    protected virtual void OnMachineStart() { }           // 可选：自定义初始化
    protected abstract void DoWork();                      // 必须：每帧做什么
    protected abstract string GetRecycleMaterial();        // 必须：回收材料类型
    protected abstract int GetRecycleAmount();             // 必须：回收数量
}
```

```csharp
// 收割者 — 现在只需要写"收割"相关的代码
public class HarvesterDrone : FarmMachine
{
    public int harvestSpeed = 1;
    private CropSensor sensor;
    
    protected override void OnMachineStart()
    {
        sensor = GetComponent<CropSensor>();  // 收割者特有的传感器
    }
    
    protected override void DoWork()
    {
        Crop target = sensor.FindNearestReady();
        if (target != null)
        {
            motor.MoveTowards(target.transform.position);
            if (motor.HasArrived) Harvest(target);
        }
    }
    
    protected override string GetRecycleMaterial() => "iron";
    protected override int GetRecycleAmount() => 8;
}
```

```csharp
// 灌溉者 — 也只写浇水逻辑
public class WateringDrone : FarmMachine
{
    private MoistureSensor sensor;
    public float waterAmount = 10f;
    
    protected override void OnMachineStart()
    {
        sensor = GetComponent<MoistureSensor>();
    }
    
    protected override void DoWork()
    {
        Plot dry = sensor.FindDriestPlot();
        if (dry != null)
        {
            motor.MoveTowards(dry.transform.position);
            if (motor.HasArrived) Water(dry, waterAmount);
        }
    }
    
    protected override string GetRecycleMaterial() => "copper";
    protected override int GetRecycleAmount() => 5;
}
```

#### 后续解锁：`virtual` 与多态

当玩家的灌溉者需要对温室和露天田地采用不同浇水策略时：

```csharp
public class WateringDrone : FarmMachine
{
    // virtual = 提供默认行为，但允许子类修改
    protected virtual float GetWaterAmount(Plot plot)
    {
        return plot.IsGreenhouse ? 5f : 10f;  // 温室用水量减半
    }
    
    protected override void DoWork()
    {
        Plot dry = sensor.FindDriestPlot();
        if (dry != null)
        {
            float amount = GetWaterAmount(dry);  // 多态调用
            Water(dry, amount);
        }
    }
}

// 高级玩家可以为特殊场景创建子类
public class DesertIrrigator : WateringDrone
{
    protected override float GetWaterAmount(Plot plot)
    {
        return base.GetWaterAmount(plot) * 2;  // 沙漠需水量翻倍
    }
}
```

---

### 6.4 第三阶段：多机编队协作 → 事件系统与回调

#### 场景设定

玩家现在拥有多台机器，但它们各自为政——收割机在收割，灌溉者在浇水，播种者在播种，互相不知道对方在做什么。这导致：

- 收割机刚收完一块田，灌溉者就浇水（浪费，收完应该先播种再浇水）
- 播种者试图在还没收获的田里播种（直接覆盖了成熟的作物）
- 搬运工不知道收割机什么时候有货可搬

**玩家需要让它们协作起来**。

#### 玩家遇到的"痛"

没有事件时，玩家只能**每帧轮询**：

```csharp
void Update()
{
    // 每帧都检查收割机是不是干完了——低效！
    if (harvester.IsDone)
    {
        waterDrone.StartWatering();
        planterDrone.StartPlanting();
    }
    
    // 每帧检查搬运工有没有空
    if (transporter.IsIdle && storage.HasItems)
    {
        transporter.Load(storage.TakeAll());
    }
}
```

问题：
- 轮询浪费 CPU（游戏里体现为"电量消耗翻倍"）
- 时序混乱（不知道哪个先完成哪个后完成）
- 代码越来越长，嵌套越来越深

NPC 出现：
> *"你的机器现在每秒钟都在互相询问'你好了没？你好了没？'——这就像你的手机每秒钟刷新一次微信看有没有新消息，电池半天就没了。农场通讯部推出了一种叫「事件通知」的技术：当一件事发生，它会主动告诉关心这件事的人。"*

#### 解锁 `event` 之后

```csharp
public class HarvesterDrone : FarmMachine
{
    // 定义一个事件 — 当收获完成时广播
    public event Action<Crop> OnHarvestComplete;
    
    protected override void DoWork()
    {
        Crop target = sensor.FindNearestReady();
        if (target != null)
        {
            motor.MoveTowards(target.transform.position);
            if (motor.HasArrived)
            {
                Harvest(target);
                // 主动通知所有订阅者，而不是让它们来问我
                OnHarvestComplete?.Invoke(target);
            }
        }
    }
}
```

现在玩家可以在游戏里"连线"——把多台机器用事件串联：

```csharp
public class FarmCoordinator : MonoBehaviour
{
    public HarvesterDrone harvester;
    public PlanterDrone planter;
    public WateringDrone waterer;
    public TransporterDrone transporter;
    
    void Start()
    {
        // 建立流水线：收获 → 播种 → 浇水
        harvester.OnHarvestComplete += (crop) =>
        {
            Debug.Log($"收获完成：{crop.name}，通知播种者……");
            planter.Plant(crop.plot, crop.type);
        };
        
        planter.OnPlantComplete += (plot) =>
        {
            Debug.Log($"播种完成：{plot.name}，通知灌溉者……");
            waterer.Water(plot);
        };
        
        // 仓库满了通知搬运工
        Storage.OnFull += () =>
        {
            Debug.Log("仓库满了，呼叫搬运工！");
            transporter.TransportToMarket(Storage.TakeAll());
        };
    }
}
```

#### 继续解锁：`delegate`、`Func<T>`、内置回调

| 游戏场景 | 解锁的概念 | 代码示例 |
|----------|-----------|---------|
| 机器需要根据情况选择不同行为 | `delegate` | `delegate bool MachineCondition(FarmMachine m);` |
| 收割完成后需要返回统计数据 | `Func<T, TResult>` | `Func<Crop, int> calculateProfit = c => c.value * c.amount;` |
| 需要多步骤连续回调（链式处理） | `Action<T>` 链 | `Action<Crop> pipeline = Harvest → Store → Sell;` |
| 运输任务失败时需要回滚 | 带异常处理的回调 | `Action<Crop> onSuccess, Action<string> onFail` |

```csharp
// 完整的事件驱动农场流水线
public class AdvancedFarmCoordinator : MonoBehaviour
{
    void Start()
    {
        // 定义处理管线
        Action<Crop> harvestPipeline = crop =>
        {
            Debug.Log($"📦 {crop.name} 已收获 x{crop.amount}");
            Storage.Add(crop);
        };
        
        Func<Crop, bool> qualityCheck = crop =>
        {
            if (crop.quality < 0.5f)  // 品质不达标
            {
                Debug.Log($"⚠️ {crop.name} 品质不合格，转为饲料");
                Storage.AddFeed(crop);
                return false;  // 不进入下一环节
            }
            return true;
        };
        
        // 事件链：收获 → 质检 → 入库或转饲料
        harvester.OnHarvestComplete += crop =>
        {
            if (qualityCheck(crop))
            {
                harvestPipeline(crop);
            }
        };
    }
}
```

---

### 6.5 三阶段完整对照

```
┌─────────────────────────────────────────────────────────────────┐
│                      游戏进程 → Unity 技能树                      │
│                                                                 │
│  阶段一                   阶段二                  阶段三         │
│                                                                 │
│  Awake()      →──→    class FarmMachine    →──→  event Action   │
│  Start()               ↑       ↑       ↑         delegate       │
│  Update()              │       │       │         Func<T>        │
│  FixedUpdate()    Harvester Watering Planter    callback chain  │
│  LateUpdate()       :base   :base   :base       += / -=         │
│  OnEnable()         virtual override            异步通知         │
│  OnDisable()        abstract                    ?.Invoke()      │
│  OnDestroy()        {get;set;}                  解耦            │
│                                                                 │
│  "我会开机了"         "我不用重写6遍了"          "它们会互相通知了" │
└─────────────────────────────────────────────────────────────────┘
```

### 6.6 这一阶段的设计要点

1. **生命周期不是一次性教完的**。M1 只用主控中心的 `Start` + `Update` 建立“一次与持续”的直觉；M2 再让自驱无人机获得 `Awake`，并与 `GetComponent` 一起教学。`OnDisable` 在第一次电量耗尽时自然引入，`OnDestroy` 在第一次更换机器时自然引入。

2. **继承的教学顺序**：先让玩家感受到"重复代码的痛苦"（至少买 3 种机器），再给基类。基类不是先设计好的，是**重构出来的**——这和真实开发一样。

3. **事件系统的引入时机**：当玩家同时拥有 ≥3 台不同类型的机器，且手动轮询导致电量消耗暴增（游戏里出现"电费账单"提示），事件系统作为"节电技术"解锁。

4. **所有概念都是"技术升级"**：游戏里不叫"继承"叫"通用底盘技术"，不叫"事件"叫"无线电通知模块"，不叫"多态"叫"自适应工作模式"。技术名旁边小字标注真实的 C# 术语。

---

## 七、游戏内置 IDE 设计

> **设计核心：这不是 IDE，这是"机器的遥控器"**  
> 玩家不是在打开一个代码编辑器，而是在**给自己的机器人写工作指令**。  
> 界面应该像操作一台智能设备，而非运行 Visual Studio。  
> 但在这层"遥控器"皮肤之下，它必须具备真实 IDE 的核心能力——语法高亮、自动补全、错误提示、逐行执行可视化。

### 7.1 设计原则

| 原则 | 说明 |
|------|------|
| **像游戏，不像工具** | 圆角、暖色、大字体、有趣的动画。拒绝黑底白字程序员审美。 |
| **渐进式复杂度** | 编辑器的功能随玩家能力解锁。Lv1 只有 3 个按钮，Lv10 才像完整 IDE。 |
| **所见即所得** | 代码运行的效果在右侧 3D 场景中实时可见。高亮当前执行行 → 机器人同步移动。 |
| **错误是朋友** | 编译错误不弹红框警告，而是机器人脸上冒出"？"表情气泡，附带可读的中文提示。 |
| **触感反馈** | 键盘敲击有声，代码执行有节奏，机器人的动作与代码行一一对应。 |

### 7.2 编辑器三阶段进化

```
┌──────────────────────────────────────────────────────────────────┐
│                                                                  │
│  阶段一：卡片拼接                    阶段三：完整 IDE             │
│  (Lv 1-2)             阶段二：      (Lv 6+)                      │
│                       辅助文本                                │
│  ┌──────┐             (Lv 3-5)       ┌─────────────────────┐    │
│  │收获🌾│              harvest wheat  │ 1│void FarmLoop() { │    │
│  └──────┘  +  ┌────┐  for 3 times    │ 2│  var plots = ... │    │
│  ┌──────┐     │小麦 │  ↓             │ 3│  foreach(...)    │    │
│  │移动到│  +  └────┘  智能补全提示    │  │     ...          │    │
│  └──────┘                           │  │}                 │    │
│  拖拽拼接                            │  完整语法高亮       │    │
│                                     │  多文件 自动缩进    │    │
└──────────────────────────────────────────────────────────────────┘
```

---

### 7.3 阶段一：卡片式编程界面（Lv 1-2）

**适用场景**：玩家刚进入游戏，还不知道什么是"代码"。

#### 视觉设计

```
┌─────────────────────────────────────────────────────────┐
│                                                         │
│   🤖 机器指令面板                          ⚡电量 ████   │
│                                                         │
│  ┌─────────────────────────────────────────────────┐   │
│  │                 指令序列                          │   │
│  │  ┌──────────────┐  ┌──────────────┐             │   │
│  │  │  🚶 移动到    │  │  🌾 收获      │             │   │
│  │  │  田地 #1     │  │  小麦         │             │   │
│  │  └──────────────┘  └──────────────┘             │   │
│  │  ┌──────────────┐                               │   │
│  │  │  💧 浇水      │                               │   │
│  │  │  田地 #1     │                               │   │
│  │  └──────────────┘                               │   │
│  │                      [+] 添加指令                │   │
│  └─────────────────────────────────────────────────┘   │
│                                                         │
│  ┌─────────────────────────────────────────────────┐   │
│  │  指令工具箱：                                     │   │
│  │  [🚶 移动到▼] [🌾 收获▼] [💧 浇水▼] [🌱 种植▼]   │   │
│  │  [⏸ 等待▼]   [🔄 重复]                           │   │
│  └─────────────────────────────────────────────────┘   │
│                                                         │
│  [▶ 执行]  [🐢x1▶]  [🗑 清空]                          │
│                                                         │
└─────────────────────────────────────────────────────────┘
```

#### 交互方式

- **拖拽拼接**：从工具箱拖动指令卡片到序列面板
- **下拉选择参数**：点击卡片上的"田地 #1"，弹出地图选点
- **顺序调整**：拖拽卡片改变执行顺序
- **执行可视化**：点击"执行"，当前卡片依次高亮，3D 场景中的机器人同步行动

#### 暗藏的"代码"概念

| 卡片表现 | 暗中教学的 C# 概念 |
|----------|-------------------|
| 卡片从上到下排列 | **顺序执行**（语句按序执行） |
| 下拉选择"田地 #1" | **参数**（方法接受不同参数） |
| 紫色 `🔄 重复` 卡片包裹其他卡片 | **循环**（代码块的视觉表达） |
| 卡片之间的小箭头 | **控制流**（程序指针的移动） |
| 执行时高亮当前卡片 | **调试器**（断点与单步执行的概念雏形） |

#### 关键细节：卡片到文本的平滑过渡

当玩家解锁"文本模式"时，已有的卡片序列自动转换为文本：

```
卡片序列：                       转换后的文本：
┌──────────┐                    harvest("field_1", "wheat");
│🌾 收获    │
│田地#1 小麦│  ──→              move_to("field_2");
└──────────┘                    water("field_2");
┌──────────┐
│🚶 移动到  │                    plant("field_2", "corn");
│田地 #2   │
└──────────┘                    // 玩家第一次看到自己"写"的代码
┌──────────┐                    // ——但实际上它是从卡片翻译过来的
│💧 浇水    │
│田地 #2   │
└──────────┘
```

这让玩家第一次接触文本代码时**不是从零开始**，而是看到了熟悉的卡片的"另一种样子"。

---

### 7.4 阶段二：辅助文本编辑器（Lv 3-5）

**适用场景**：玩家已解锁变量、`for`、`if`，开始手写代码。

#### 视觉设计

```
┌──────────────────────────────────────────────────────────────┐
│  📝 工作台                               💾保存  ▶运行  ■停止│
│                           速度: [🐢x1] [🐇x2] [🚀x5]        │
├────────────────────────────┬─────────────────────────────────┤
│                            │                                 │
│  1 │ int wheat = Storage.  │  🤖 3D 农场场景                 │
│  2 │     Get("wheat");     │                                 │
│  3 │                       │  ████████████████████████████   │
│  4 │ for (int i = 0;       │  ██        🌽          🌾██   │
│  5 │      i < 5; i++)      │  ██    🌾     🤖→      ██   │
│  6 │ {                     │  ██        🌽          🌾██   │
│  7 │   drone.Harvest(      │  ████████████████████████████   │
│  8 │     "field_" + i);    │                                 │
│  9 │ }                     │  📊 仓库: 🌾12 🌽8 💧50 🪙320  │
│                            │                                 │
│  当前行高亮 ←→ 机器人移动   │  当前执行: 第7行                 │
│                            │  drone.Harvest("field_3")       │
│                            │  机器人正在飞向田地#3...         │
├────────────────────────────┴─────────────────────────────────┤
│  📟 控制台                                                  ▲│
│  > [12:03] 收获 field_1: 小麦 x3                            █│
│  > [12:03] 收获 field_2: 小麦 x3                            █│
│  > [12:04] 收获 field_3: 小麦 x3  ← 当前                    █│
│  > 循环 3/5 完成                                           █│
│                                                             █│
│  🤖 提示：按 Tab 可以自动补全哦！                            █│
└─────────────────────────────────────────────────────────────┘
```

#### 核心功能

##### 1. 语法高亮

```csharp
// 游戏内颜色方案（暖色农场主题，非暗色 IDE）
for (int i = 0; i < 5; i++)    // for = 橙色关键词
{                               // int = 蓝色类型
    drone.Harvest(              // drone = 紫色对象
        "field_" + i);          // "field_" = 绿色字符串
}                               // i = 白色变量
                                // 0, 5 = 金色数字
```

| Token 类型 | 颜色 | 含义暗示 |
|-----------|------|---------|
| 关键词 (`for`, `if`, `void`) | 🟠 橙色 | "这是有特殊魔力的词" |
| 类型 (`int`, `string`, `float`) | 🔵 蓝色 | "这是在描述东西是什么" |
| 对象/变量 | 🟣 紫色 | "这是你创建的东西" |
| 字符串 (`"field_1"`) | 🟢 绿色 | "这是一段文本" |
| 数字 (`5`, `3.14`) | 🟡 金色 | "这是一个数值" |
| 注释 (`//`) | ⚪ 灰色斜体 | "这是你写给自己的悄悄话" |
| 错误 | 🔴 红色波浪下划线 | "这里有问题，点击查看" |

##### 2. 智能补全——"助手猫头鹰"

补全面板不是一个冰冷的列表，而是一只叫"🦉 Ollie"的猫头鹰助手弹出提示：

```
   drone.Har|
            ┌─────────────────────────┐
            │ 🦉 你可能想写：          │
            │                         │
            │ 📋 Harvest(plotName)    │ ← 当前解锁的方法
            │    🌾 收获指定田地的作物  │
            │                         │
            │ 📋 HarvestAll()         │
            │    🌾🌽 收获所有成熟作物  │
            │                         │
            │ [Tab] 选择  [Esc] 关闭   │
            └─────────────────────────┘
```

补全的智能程度逐级解锁：

| 解锁阶段 | 补全能力 |
|----------|---------|
| Lv 2 | 补全已解锁的命令名 |
| Lv 3 | 补全变量名 |
| Lv 4 | 补全 `for` / `while` 代码块模板 |
| Lv 5 | 补全 `if` / `else` 代码块模板 |
| Lv 6 | 补全自定义函数名 |
| Lv 7+ | 补全类成员、方法参数提示 |

##### 3. 错误提示——"友好的机器人表情"

```
┌──────────────────────────────────────────┐
│  5 │ drone.Harvest(field_1)              │
│    │            ~~~~~~~                  │
│    │ 🤖💬 "field_1" 需要加引号哦！       │
│    │      字符串参数要用双引号包起来       │
│    │      👆 点击自动修复                 │
│    │                                    │
│  6 │ fo (int i = 0; i < 5; i++)  // ⚠️  │
│    │ ~~                                 │
│    │ 🤖💬 "fo" 是什么？你是不是想写      │
│    │      "for" 循环？                   │
│    │      👆 点击自动修复                 │
└──────────────────────────────────────────┘
```

错误等级设计：

| 错误等级 | 视觉表现 | 说明 |
|----------|---------|------|
| **语法错误**（漏分号、关键词拼错） | 红色波浪线 + 机器人头上冒 `？` | 代码无法运行 |
| **类型警告**（int 赋了 string） | 黄色波浪线 + 机器人头上冒 `⚠️` | 代码可运行但可能出错 |
| **建议**（变量未使用、可简化） | 灰色虚线 + 猫头鹰眨眼 `💡` | 最佳实践提示 |

---

### 7.5 阶段三：完整代码编辑器（Lv 6+）

**适用场景**：玩家已解锁函数、类、接口，能编写完整 C# 脚本。

#### 新增功能

```
┌────────────────────────────────────────────────────────────┐
│ 📁 FarmLoop.cs  📁 Harvester.cs  📁 Storage.cs  [+]        │
│ ────────────────────────────────────────────────────────── │
│  1 │ using Farm.Unity;                                    │
│  2 │                                                      │
│  3 │ /// <summary>                                         │
│  4 │ /// 农场主工作循环                                     │
│  5 │ /// </summary>                                        │
│  6 │ public class FarmController : FarmMachine             │
│  7 │ {                                                    │
│  8 │     [SerializeField]                                  │
│  9 │     private float cycleInterval = 5f;                 │
│ 10 │                                                      │
│ 11 │     protected override void DoWork()                  │
│ 12 │     {                                                │
│ 13 │         var readyCrops = Farm.Plots                   │
│ 14 │             .Where(p => p.IsReady)                    │
│ 15 │             .OrderBy(p => p.GrowthProgress);          │
│ 16 │                                                      │
│ 17 │         foreach (var crop in readyCrops)              │
│ 18 │         {                                            │
│ 19 │             harvester.Process(crop);                  │
│ 20 │         }                                            │
│ 21 │     }                                                │
│ 22 │ }                                                    │
│ 23 │                                                      │
├────────────────────────────────────────────────────────────┤
│ 📟 终端  │ 📊 变量监视  │ 🔍 参考文档  │ 📈 性能分析        │
└────────────────────────────────────────────────────────────┘
```

| 新增功能 | 说明 | 解锁条件 |
|----------|------|---------|
| **多文件标签页** | 管理多个 `.cs` 文件 | 解锁函数定义 |
| **代码折叠** | 折叠函数体/代码块 | 解锁函数定义 |
| **变量监视** | 实时查看运行中的变量值 | 解锁变量 |
| **参考文档面板** | 游戏内 API 文档，猫头鹰风格 | 始终可用 |
| **代码模板商店** | 金币购买预设代码片段 | 解锁科技树"代码市场" |
| **自动缩进/格式化** | 美化代码布局 | 解锁循环 |
| **查找替换** | Ctrl+F | 解锁变量 |
| **性能分析** | 显示每行代码的"耗电量" | 解锁事件系统 |

---

### 7.6 编辑器与 3D 场景的同步可视化

这是游戏区别于任何 IDE 的**核心体验**——代码执行和场景动画的实时绑定。

#### 执行模式

| 模式 | 速度 | 用途 |
|------|------|------|
| 🐢 **逐行执行** | 1 行/秒 | 调试、学习、观察行为 |
| 🐇 **快速执行** | 5 行/秒 | 日常运行 |
| 🚀 **极速模式** | 瞬间完成 | 验证逻辑，跳过动画 |

#### 可视化效果

```
  代码编辑器                          3D 场景
  ──────────                         ──────
  
  17 │ foreach (var crop in          🤖 无人机切换到
     │     readyCrops)               "编队巡航" 模式
  18 │ {                             
  19 │   harvester.Process(crop);    🤖 飞到田地 #3
     │   ████████████ ← 高亮         绿色激光扫描作物
  20 │                              📦 收获动画播放
  21 │   if (crop.IsPremium)         ✨ 品质判定: 金色粒子
  22 │   {                           
  23 │     Storage.AddGold(crop);    🪙 +5 金币飘字
  24 │   }                           
  25 │ }                             🤖 飞向下一块田
```

关键交互：
- 点击代码行的行号 → **设置断点**（🚩 小旗子图标），执行到此处暂停
- 执行中点击变量名 → 3D 场景中**高亮对应的物体/数据**
- 3D 场景中点击田地/机器人 → 编辑器**跳转到相关代码**

---

### 7.7 编辑器主题系统

提供多套视觉主题，但默认是**温暖的农场风格**（而非程序员暗色主题）：

| 主题 | 描述 | 解锁 |
|------|------|------|
| 🌅 **农场日光**（默认） | 奶油色背景 + 暖色调语法色 | 初始 |
| 🌙 **夜巡模式** | 深蓝背景 + 柔和暖色，夜间自动切换 | 游戏内天黑自动切换 |
| 🤖 **机器人终端** | 黑底绿字，致敬经典终端 | 购买"复古终端机" |
| 🏭 **工业面板** | 灰底橙字，工厂风格 | 解锁自动化车间 |

**注意**：即使是"夜巡模式"也不是纯黑 `#000000`，而是深蓝 `#1a1a2e`，保持游戏氛围。

---

### 7.8 编辑器 UI 的技术实现方案

#### 方案对比

| 方案 | 优点 | 缺点 | 推荐度 |
|------|------|------|--------|
| **UI Toolkit + UXML/USS** | Unity 官方推荐，类似 Web 开发，CSS 灵活 | TextField 功能有限，需大量自定义 | ⭐⭐⭐⭐ |
| **uGUI + 自定义 Text Mesh** | 成熟稳定，大量参考资料 | 实现语法高亮复杂 | ⭐⭐⭐ |
| **第三方 Rich Text 插件** | 开箱即用 | 依赖外部，可能不兼容 | ⭐⭐ |
| **内嵌 WebView + Monaco Editor** | 功能完整 | 性能差，与 Unity 交互复杂 | ⭐（不推荐） |

#### 推荐方案：UI Toolkit + 自定义语法高亮

```
┌─────────────────────────────────────────┐
│             CodeEditorView               │
│  ┌───────────────────────────────────┐  │
│  │  LineNumberBar   │  CodeTextArea  │  │
│  │  (独立 ScrollView)│  (主编辑区)     │  │
│  │                  │               │  │
│  │  1               │  void Start() │  │
│  │  2               │  {            │  │
│  │  3 ██←断点       │    Harv...    │  │
│  │  4               │  }            │  │
│  └──────────────────┴───────────────┘  │
│  ┌───────────────────────────────────┐  │
│  │  AutocompletePopup (猫头鹰助手)    │  │
│  └───────────────────────────────────┘  │
└─────────────────────────────────────────┘
```

核心组件：

```csharp
// 语法高亮引擎（简化示意）
public class SyntaxHighlighter
{
    // 在玩家输入时增量更新高亮
    public List<ColoredSpan> Highlight(string code, PlayerLevel level)
    {
        var spans = new List<ColoredSpan>();
        
        // 只高亮玩家已解锁的语法元素
        if (level >= Level.KeywordFor)
            spans.AddRange(MatchKeywords(code, "for", "while", "if"));
        if (level >= Level.TypeInt)
            spans.AddRange(MatchTypes(code, "int", "string", "float"));
        
        spans.AddRange(MatchStrings(code));     // 字符串始终高亮
        spans.AddRange(MatchComments(code));    // 注释始终高亮
        spans.AddRange(MatchNumbers(code));     // 数字始终高亮
        
        return spans;
    }
}
```

```csharp
// 自动补全引擎
public class AutoCompleteEngine
{
    public List<Suggestion> GetSuggestions(string code, int cursorPos, PlayerLevel level)
    {
        var word = GetWordAtCursor(code, cursorPos);
        var suggestions = new List<Suggestion>();
        
        // 基于已解锁能力过滤补全项
        // 基于上下文推断（在字符串位置不提示关键词等）
        // 优先级：最近使用 > 同类型 > 字母序
        
        return suggestions
            .OrderByDescending(s => s.RecencyScore)
            .ThenBy(s => s.Name)
            .Take(5)
            .ToList();
    }
}
```

---

### 7.9 用户体验流程图

```
  玩家打开工作台
        │
        ▼
  ┌─────────────┐
  │ 观察任务面板 │ ← 显示当前需要完成的任务（"12块田需要收获"）
  └──────┬──────┘
         │
         ▼
  ┌─────────────┐
  │ 编写/修改代码│ ← 在编辑器中写指令
  │ (核心循环)   │
  └──────┬──────┘
         │
         ▼
  ┌─────────────┐    有错误    ┌──────────────┐
  │ 点击 ▶ 运行  │ ──────────→ │ 猫头鹰提示错误 │
  └──────┬──────┘              │ 点击自动修复   │
         │                     └──────┬───────┘
         │ 编译通过                   │
         ▼                            │
  ┌─────────────┐                     │
  │ 逐行可视化执行│ ←──────────────────┘
  │ 机器人行动    │
  │ 资源变化飘字  │
  └──────┬──────┘
         │
         ▼
  ┌─────────────┐
  │ 查看运行结果 │ ← 控制台输出 + 资源变化 + 统计数据
  └──────┬──────┘
         │
         ▼
  ┌─────────────┐
  │ 优化代码     │ ← "还能更高效吗？试试用循环？"
  │ 或进行新任务 │
  └─────────────┘
```

---

> 📁 **参考实现代码**：见 [EditorImplementation/](EditorImplementation/) 目录，包含 6 个可直接导入 Unity 的 C# 文件：
> - `EditorCore.cs` — 文本缓冲区与光标管理
> - `SyntaxHighlighter.cs` — 增量语法高亮引擎
> - `AutoCompleteEngine.cs` — 猫头鹰智能补全
> - `CodeExecutionBridge.cs` — 代码到 3D 场景执行桥接
> - `ErrorDiagnostics.cs` — 友好的中文错误提示
> - `EditorManager.cs` — MonoBehaviour 集成入口
>
> 🛠 **编辑器工具**：见 [UIPrefabManager/](UIPrefabManager/) 目录 —— 可视化 EditorWindow「UI 预制体管理器」，
> 一键扫描 / 搜索 / 分类 / 定位 / 打开 / 实例化 / 导出项目中的所有 UI 预制体（菜单：`U农场 → UI 预制体管理器`，快捷键 `Ctrl+Shift+U`）。

---

## 八、技术架构总览

### 8.1 技术选型

| 层次 | 技术 | 说明 |
|------|------|------|
| **引擎** | Unity 2021 LTS+ | 稳定版本，URP 渲染管线 |
| **语言** | C# (.NET Standard 2.1) | 游戏逻辑全 C# 实现 |
| **渲染** | URP + Toon Shader | 卡通 cel-shading 风格 |
| **数据配置** | ScriptableObject | 资源、配方、科技树节点配置 |
| **存档** | JsonUtility / Newtonsoft.Json | 游戏进度序列化 |
| **脚本解释器** | 自定义递归下降解析器 | 渐进式演进到 Roslyn |
| **UI** | UI Toolkit (推荐) 或 uGUI | 代码编辑器界面 |
| **事件系统** | 自定义 EventBus / C# event | 系统间解耦通信 |
| **依赖注入** | 可选：Zenject/Extenject | 大型项目架构管理 |

### 8.2 系统架构图

```
┌─────────────────────────────────────────────────────────┐
│                     GameManager (入口)                    │
│                                                         │
│  ┌──────────┐  ┌──────────┐  ┌──────────────────────┐  │
│  │ Resource │  │ Crafting │  │   Progression        │  │
│  │ System   │  │ System   │  │   (Tech Tree)        │  │
│  │          │  │          │  │                      │  │
│  │ - 资源池 │  │ - 配方表 │  │ - 节点解锁条件       │  │
│  │ - 增长率 │  │ - 制造站 │  │ - 语法能力映射       │  │
│  │ - 指数模型│  │ - 物流链 │  │ - 挑战关卡           │  │
│  └────┬─────┘  └────┬─────┘  └──────────┬───────────┘  │
│       │             │                   │              │
│  ┌────┴─────────────┴───────────────────┴────────────┐  │
│  │              EventBus (事件总线)                    │  │
│  │  OnResourceChanged / OnCraftComplete / OnLevelUp   │  │
│  └──────────────────────┬────────────────────────────┘  │
│                         │                               │
│  ┌──────────────────────┴────────────────────────────┐  │
│  │            Script Runtime (脚本运行时)              │  │
│  │  ┌────────┐  ┌───────────┐  ┌──────────────────┐  │  │
│  │  │ Lexer  │→ │  Parser   │→ │ Command Executor │  │  │
│  │  │ Token  │  │  AST 构建 │  │ 游戏行为执行      │  │  │
│  │  └────────┘  └───────────┘  └──────────────────┘  │  │
│  └────────────────────────────────────────────────────┘  │
│                                                         │
│  ┌──────────────┐  ┌──────────────┐  ┌───────────────┐ │
│  │ Code Editor  │  │  Farm View   │  │  Save System  │ │
│  │ UI           │  │  (3D 场景)   │  │               │ │
│  │              │  │              │  │ - 序列化/反序  │ │
│  │ - 语法高亮   │  │ - 角色/无人机 │  │ - 云存档(后期) │ │
│  │ - 自动补全   │  │ - 农田/建筑   │  │ - 防作弊(后期) │ │
│  │ - 错误友好提示│  │ - 天气/昼夜   │  │               │ │
│  └──────────────┘  └──────────────┘  └───────────────┘ │
└─────────────────────────────────────────────────────────┘
```

---

## 九、开发路线图

### 第一阶段：MVP1「外驱入门」

目标：两块成熟田（小麦+胡萝卜）、一架外驱无人机，通过卡片建立引用、编排Start/Update、观察并独立修正、形成双田持续收种。使用Primitive场景和正式uGUI/EUI；结构化指令直接驱动同一核心Runner，不实现正则解析器或文本输入。

P0～P7开发交付按各阶段证据与用户确认收口。按2026-09-14决定，真人学习验证移到MVP1开发后；结果尚未取得，不宣称学习效果通过。完整任务、用户验收来源与补档待办在执行方案和P7收口记录维护。

后续阶段为候选路线；先完成MVP1验证、必要调整与复验，取得用户转阶段确认，再从M2 Backlog裁剪，不自动承诺完整编辑器。

### 第二阶段：代码交互（编辑器 + 指令系统）
**目标**：玩家能输入代码，看到执行效果

- [ ] 多行代码编辑器 UI
- [ ] 基础语法高亮
- [ ] 递归下降解析器（支持嵌套语法）
- [ ] 代码逐行执行 + 3D 场景可视化同步
- [ ] 错误友好提示系统
- [ ] 多种资源（木材、石头、水）
- [ ] 基础制造作坊（磨坊）

### 第三阶段：成长系统（科技树 + 渐进式解锁）
**目标**：完整的编程能力解锁链条

- [ ] 科技树系统（ScriptableObject 驱动）
- [ ] 变量语法支持
- [ ] `for` / `while` 循环支持
- [ ] `if` / `else` 条件支持
- [ ] 每个语法解锁的教学关卡
- [ ] 代码模板商店

### 第四阶段：内容与打磨
**目标**：丰富内容，优化体验

- [ ] 更多作物、地形、建筑
- [ ] 多种代理（无人机、机器人、动物助手）
- [ ] 函数定义支持
- [ ] 类/类型系统支持（接近真 C#）
- [ ] 可选 Roslyn 引擎集成（高级玩家）
- [ ] 完整 UI/UX 打磨
- [ ] 音效与音乐
- [ ] 性能优化

---

## 十、关键技术决策记录

### 决策 1：DSL 作为 C# 真子集（而非完整 Roslyn）

| 维度 | 说明 |
|------|------|
| **决定** | 前期使用自定义 DSL 解析器，DSL 语法为 C# 真子集 |
| **理由** | 零基础用户无法直接应对 C# 编译器报错；DSL 可提供中文友好的错误提示 |
| **迁移路径** | DSL 语法 = 合法 C# 语法，后期可切换 Roslyn 脚本引擎 |
| **代价** | 需要维护自定义解析器 |

### 决策 2：课程式渐进解锁（而非一次性开放）

| 维度 | 说明 |
|------|------|
| **决定** | 语法能力通过科技树逐级解锁 |
| **理由** | 避免认知过载，每个新语法都在"玩家确实需要它"的时刻引入 |
| **参考** | 任天堂式关卡设计："先给一个问题，再给解决它的工具" |

### 决策 3：卡通低多边形 3D 风格

| 维度 | 说明 |
|------|------|
| **决定** | URP + Cel-shading + 低多边形模型 |
| **理由** | 视觉轻松友好，降低编程学习的严肃感；低多边形利于性能也便于独立开发 |
| **参考** | 动物森友会、星露谷物语、Synty Studios 资源包 |

---

## 十一、开放问题与待讨论

以下问题需要后续决策确定：

1. **脚本执行模型**：代码是"立即执行"还是"提交后排期执行"？（推荐：提交后逐行可视化执行，可调速）
2. **多人/社交**：是否需要好友农场互访、代码分享？（MVP 阶段不做）
3. **移动端**：是否考虑手机版？（代码输入在小屏幕上体验较差，建议优先 PC）
4. **付费模式**：买断制 / 免费+内购 / 订阅制？（待定）
5. **资源包选择**：自己建模还是购买 Asset Store 资源包？（推荐 MVP 阶段用免费/商用素材快速验证）

---

## 十二、附录

### A. 参考游戏

| 游戏 | 参考价值 |
|------|----------|
| Cookie Clicker | 增量游戏核心循环设计 |
| 编程农场 (Python) | 编程+农场的核心理念 |
| Human Resource Machine | 编程解谜的渐进式关卡设计 |
| 7 Billion Humans | 多代理并行编程 |
| Shenzhen I/O | 编程游戏的深度与硬核感（目标比它更友好） |
| Autonauts | 编程驱动机器人自动化 |
| Stardew Valley | 农场经营的游戏节奏与氛围 |

### B. 术语表

| 术语 | 定义 |
|------|------|
| DSL | Domain Specific Language，领域特定语言，这里指游戏内玩家使用的编程语言 |
| AST | Abstract Syntax Tree，抽象语法树，代码解析后的中间表示 |
| Cel-shading | 卡通渲染，一种非真实感渲染技术，让 3D 模型看起来像 2D 手绘 |
| URP | Universal Render Pipeline，Unity 的通用渲染管线 |
| MVP | Minimum Viable Product，最小可行产品 |

---

> 📝 **文档维护说明**：本文档随项目开发持续更新。每次重大设计变更需更新此文档并记录历史版本。
