# 《我的星尘冲刺》项目全面总结

## 1. 项目一句话定位

《我的星尘冲刺》是一个基于 Unity 2022.3.62f3c1 LTS 的 2D 轻量街机生存收集游戏，同时配套了面向游戏构建开发岗位展示的轻量级构建保障原型。

项目由三部分组成：

- 可直接运行的 PC 版 Unity 小游戏。
- 从 PC 版复制出来的 Android 适配版项目副本。
- 围绕 Unity 项目的自动化检查、batchmode 构建、日志解析、产物验证和 Jenkins Pipeline 原型。

它的重点不是大体量内容堆叠，而是展示一个个人游戏项目从玩法闭环、运行时场景生成、UI 流程、工程目录、平台适配到构建质量保障的完整链路。

## 2. 项目基本信息

| 项目项 | 内容 |
| --- | --- |
| 项目名称 | 我的星尘冲刺 |
| 游戏类型 | 2D 街机 / 生存 / 收集 / 高分挑战 |
| 开发引擎 | Unity 2022.3.62f3c1 LTS |
| 开发语言 | C# |
| UI 技术 | Unity UGUI |
| 主要平台 | PC |
| 扩展平台 | Android 适配版副本 |
| 核心场景 | `Assets/Scenes/Main.unity` |
| 依赖包 | `com.unity.ugui` |
| 构建方向 | StandaloneWindows64 为默认目标，构建命令预留 Android 目标 |

## 3. 仓库结构

```text
.
├── Assets/
│   ├── Scenes/
│   │   └── Main.unity
│   ├── Scripts/
│   │   ├── AudioLibrary.cs
│   │   ├── Collectible.cs
│   │   ├── GameBootstrap.cs
│   │   ├── GameController.cs
│   │   ├── GameUi.cs
│   │   ├── Hazard.cs
│   │   ├── PlayerShip.cs
│   │   ├── PowerUp.cs
│   │   ├── ProceduralSprites.cs
│   │   └── Starfield.cs
│   └── Editor/
│       └── BuildTools/
│           ├── AssetValidator.cs
│           └── BuildCommand.cs
├── AndroidAdaptedProject/
│   └── 独立 Android 适配版 Unity 项目副本
├── docs/
│   ├── InterviewProjectDocument.md
│   ├── build_pipeline.md
│   ├── miHoYo_build_engineering_interview_guide.md
│   └── project_summary.md
├── tools/
│   ├── check_unity_assets.py
│   ├── check_unity_project.py
│   ├── parse_unity_log.py
│   └── verify_build_output.py
├── BuildReports/
│   └── .gitkeep
├── Jenkinsfile
├── Packages/
└── ProjectSettings/
```

目录设计分成四层：

- `Assets`：主 Unity 项目的运行时代码、场景和 Editor 工具。
- `AndroidAdaptedProject`：独立的 Android 适配副本，避免直接污染 PC 主项目。
- `tools` 和 `Jenkinsfile`：Unity 外部的构建保障工具链。
- `docs`：面试说明、构建流水线说明和本项目总览文档。

## 4. 游戏玩法总结

玩家控制飞船在限定时间内收集星核和宝石，躲避从屏幕边缘飞入的陨石，并利用道具提高得分和生存能力。

核心操作：

- 移动：WASD 或方向键。
- 冲刺：空格。
- 暂停：P 或 Esc。
- 静音：M。

核心目标：

- 在 90 秒倒计时内尽可能提高分数。
- 收集星核维持连击倍率。
- 躲避陨石，避免生命值耗尽。
- 使用护盾、磁吸、时间、修理道具改变局内节奏。

游戏包含标题页、HUD、暂停菜单、结算页、重新开始、回到标题、最高分保存等完整流程，因此它不是单个机制 Demo，而是一个小型完整可玩作品。

## 5. 核心循环

```mermaid
flowchart LR
    A["观察星核、陨石、道具"] --> B["移动或冲刺"]
    B --> C["收集星核/宝石得分"]
    C --> D["连击提升倍率"]
    D --> E["陨石压力随波次增加"]
    E --> F["使用道具提高容错或收益"]
    F --> G["倒计时结束或生命耗尽"]
    G --> H["结算并保存最高分"]
    H --> A
```

这个循环用较少机制形成了清晰的短局挑战：

- 风险来自陨石密度、速度和尺寸随波次提高。
- 收益来自星核、宝石、连击倍率和道具奖励分。
- 容错来自生命值、护盾、受击短暂无敌和修理道具。
- 重玩动力来自最高分保存。

## 6. 运行时架构

项目采用轻量级“全局控制器 + 组件对象 + 运行时生成 UI/美术”的结构。

`GameBootstrap` 使用 `RuntimeInitializeOnLoadMethod` 在场景加载后自动创建 `GameController`。因此打开 `Assets/Scenes/Main.unity` 后，即使场景里没有手工摆放完整对象，游戏也能在 Play 时生成摄像机、星空、UI、玩家和局内对象。

主要模块如下：

| 模块 | 文件 | 职责 |
| --- | --- | --- |
| 启动入口 | `GameBootstrap.cs` | 场景加载后自动创建游戏控制器 |
| 全局控制 | `GameController.cs` | 状态机、生成、计分、结算、难度、最高分 |
| 玩家飞船 | `PlayerShip.cs` | 输入、移动、冲刺、受击、护盾、磁吸状态 |
| 收集物 | `Collectible.cs` | 星核和宝石的得分、旋转、漂浮、磁吸行为 |
| 障碍物 | `Hazard.cs` | 陨石移动、旋转、伤害和视觉 |
| 道具 | `PowerUp.cs` | 护盾、磁吸、时间、修理四类道具 |
| UI | `GameUi.cs` | 标题、HUD、暂停、结算和按钮 |
| 程序化贴图 | `ProceduralSprites.cs` | 生成圆形、圆环、三角形、菱形、星形、陨石 |
| 背景 | `Starfield.cs` | 生成 96 个滚动闪烁星点 |
| 音频接口 | `AudioLibrary.cs` | 保留反馈调用点，当前为空实现以兼容无 AudioModule 环境 |

## 7. 状态机设计

`GameController` 使用 `GameState` 管理流程：

| 状态 | 含义 | 主要行为 |
| --- | --- | --- |
| `Title` | 标题界面 | 等待开始，展示最高分 |
| `Playing` | 游戏中 | 更新倒计时、生成对象、检测碰撞、刷新 HUD |
| `Paused` | 暂停 | `Time.timeScale = 0`，展示暂停菜单 |
| `GameOver` | 结算 | 展示分数、最高分、抵达波次，等待重开 |

状态机让输入、UI 和生成逻辑的边界比较清楚。例如暂停时不执行局内生成和碰撞检测，只响应继续或返回标题。

## 8. 生成与难度系统

局内对象由 `GameController` 通过三个计时器生成：

- `collectSpawnTimer`：生成星核或宝石。
- `hazardSpawnTimer`：从屏幕边缘生成陨石。
- `powerUpSpawnTimer`：生成随机道具。

难度由 `wave` 控制，每 15 秒提升一次，最高限制到 7 波。波次提升后：

- 星核生成间隔从约 0.75 秒逐步缩短到约 0.32 秒。
- 陨石生成间隔从约 1.35 秒逐步缩短到约 0.52 秒。
- 陨石速度和尺寸范围随波次提高。

这个设计让后期风险和收益同时上升，避免只有惩罚增长。

## 9. 计分和失败规则

收集物分为两类：

| 类型 | 基础分 | 半径 | 特点 |
| --- | --- | --- | --- |
| 星核 | 10 | 0.2 | 常规得分来源 |
| 宝石 | 35 | 0.24 | 稀有高分目标 |

计分公式使用当前连击作为倍率：

```csharp
int multiplier = Mathf.Max(1, combo);
int gained = collectible.PointValue * multiplier;
```

每次成功收集会增加连击，并重置 `ComboWindow`。受伤会清空连击。拾取道具会额外加 25 分。

失败和结算：

- 生命值降为 0：进入失败结算，标题显示“飞船失联”。
- 倒计时归 0 且玩家存活：进入完成结算，标题显示“航程完成”。
- 结算时如果本局分数超过最高分，则写入 `PlayerPrefs`。

## 10. 道具系统

项目实现了四类道具：

| 道具 | 代码枚举 | 效果 | 设计作用 |
| --- | --- | --- | --- |
| 护盾 | `Shield` | 8 秒内抵挡一次伤害 | 提供容错和冒险空间 |
| 磁吸 | `Magnet` | 8 秒内吸引半径内收集物 | 提升收集效率和爽感 |
| 时间 | `Time` | 最多增加 8 秒剩余时间，不超过初始时长 | 延长高分局机会 |
| 修理 | `Repair` | 恢复 1 点生命，不超过上限 | 给失误后的玩家回到局内的机会 |

护盾和受击无敌由 `PlayerShip` 内部计时器管理；磁吸由 `Collectible` 在 Update 中检测玩家状态并向玩家移动。

## 11. 碰撞方案

项目没有使用 Unity 2D Physics，而是使用圆形距离检测：

```csharp
Vector2.Distance(a, b) <= radiusA + radiusB
```

这样做的原因：

- 游戏对象数量少，手写检测足够。
- 不需要 Rigidbody2D、Collider2D 和 Layer 配置。
- 对个人小项目更直观，也便于面试时解释判定逻辑。

如果后续对象数量明显增加，建议引入对象池、空间分区或 Unity 2D Physics，减少全量遍历和频繁实例化销毁带来的压力。

## 12. UI 和表现方案

UI 完全在运行时用 UGUI 创建，包含：

- 标题页。
- 游戏 HUD。
- 暂停菜单。
- 游戏结束页。
- 分数脉冲反馈。
- 冲刺冷却条。
- 静音提示。

美术资源也由代码生成：

- `ProceduralSprites.Circle`：圆形、星点、核心光效。
- `ProceduralSprites.Ring`：护盾和道具环。
- `ProceduralSprites.Triangle`：玩家飞船和火焰。
- `ProceduralSprites.Diamond`：宝石和护盾图标。
- `ProceduralSprites.Star`：星核和时间道具。
- `ProceduralSprites.Asteroid`：带扰动轮廓的陨石。

`Starfield` 会创建 96 个星点，并使用不同速度、透明度和闪烁频率形成背景动感。

这种“无外部素材依赖”的实现适合个人作品快速交付，也能展示程序化生成能力。代价是视觉和音效表现仍偏占位，后续若要产品化，应逐步替换成正式美术、音效和 Prefab 化 UI。

## 13. 音频现状

`AudioLibrary` 保留了以下反馈接口：

- `PlayCollect`
- `PlayHit`
- `PlayShield`
- `PlayPowerUp`
- `PlayStart`
- `PlayGameOver`
- `PlayClick`

当前这些接口内部只检查静音状态，没有实际播放音频。这是为了兼容未启用 `UnityEngine.AudioModule` 的环境，优先保证项目编译稳定。后续接入音频时，可以集中在 `AudioLibrary` 中恢复 `AudioSource`、`AudioClip` 或程序化音效播放，不需要改动核心玩法模块。

## 14. Android 适配版

`AndroidAdaptedProject` 是从 PC 版复制出来的独立 Unity 项目副本，主项目未被直接修改。

Android 版主要变化：

- 新增 `MobileInput.cs` 作为移动端输入中转。
- `PlayerShip.cs` 支持虚拟摇杆移动和触屏冲刺。
- `GameController.cs` 支持触屏暂停。
- `GameUi.cs` 新增移动端控制层：
  - 左下虚拟摇杆。
  - 右下冲刺按钮。
  - 右上暂停按钮。
- 标题页操作提示改为手机操作。
- Player Settings 配置为横屏：
  - Company Name: `JiangNan`
  - Product Name: `我的星尘冲刺`
  - Package Name: `com.jiangnan.mystardustrush`
  - 参考分辨率：1280 x 720
  - 横屏方向：Landscape Left / Landscape Right
  - Android Target Architecture: ARM64
  - Scripting Backend: IL2CPP

Android 版适合后续在安装了 Android Build Support、SDK、NDK、OpenJDK 的 Unity 环境中构建 APK。

## 15. 构建保障工具链

项目在玩法之外增加了一套轻量级构建保障原型，目标是贴近游戏构建开发岗位的常见工作：

```mermaid
flowchart LR
    A["Python Precheck"] --> B["Unity Asset Validation"]
    B --> C["Unity Batchmode Build"]
    C --> D["Unity Log Parse"]
    D --> E["Artifact Verify"]
    E --> F["Archive Reports"]
```

### 15.1 Unity Editor 工具

`Assets/Editor/BuildTools/AssetValidator.cs` 提供 Unity 内部资源检查：

- 菜单入口：`Tools/Build Tools/Run Asset Validation`。
- 检查 Build Settings 是否存在 enabled scene。
- 检查 enabled scene 文件是否存在。
- 扫描 Prefab 和 Scene 中的 Missing Script。
- 检查资源路径中的空格、中文/CJK 字符和特殊字符。
- 检查大文件。
- 检查 `Resources` 目录使用。
- 输出 `BuildReports/asset_validation_report.json` 和 `.md`。

`Assets/Editor/BuildTools/BuildCommand.cs` 提供 batchmode 入口：

- `BuildCommand.ValidateOnly`：只运行资源校验。
- `BuildCommand.PerformBuild`：解析命令行参数、运行校验、应用版本、切换构建目标、调用 `BuildPipeline.BuildPlayer`。

支持参数：

- `-buildTarget`
- `-outputPath`
- `-version`
- `-buildNumber`
- `-developmentBuild`

默认产物命名类似：

```text
StarCoreSurvival_0.1.0_local.exe
```

### 15.2 Python 工具

`tools/check_unity_project.py` 负责 Unity 启动前的文件系统检查：

- 必要目录：`Assets`、`ProjectSettings`。
- 可选目录：`Packages`。
- `.meta` 缺失和孤儿 `.meta`。
- 路径空格、中文/CJK 字符、特殊字符。
- 大文件。
- `Resources` 目录。
- 输出 `precheck_report.json/md`。

`tools/parse_unity_log.py` 负责从 Unity 日志中提取常见失败类型：

- C# 编译错误。
- `BuildFailedException`。
- Missing Script。
- SDK/JDK/NDK/Gradle/Xcode 类错误。
- Unity license 错误。
- 权限错误。
- 通用 Exception/Error。
- 输出 `log_summary.json/md`。

`tools/verify_build_output.py` 负责构建产物检查：

- 产物路径是否存在。
- 文件或目录大小是否非零。
- 是否低于最小体积阈值。
- 产物名是否包含版本号或构建号。
- 输出 `artifact_verify_report.json/md`。

`tools/check_unity_assets.py` 是更偏资源命名规范的检查脚本：

- Assets 路径和文件名规范。
- 扩展名白名单。
- 大小写冲突。
- `.meta` 配套关系。

### 15.3 Jenkins Pipeline

`Jenkinsfile` 是声明式 Pipeline，主要参数包括：

- `BRANCH`
- `BUILD_TARGET`
- `VERSION`
- `BUILD_NUMBER`
- `UNITY_PATH`
- `OUTPUT_PATH`
- `DEVELOPMENT_BUILD`
- `RUN_UNITY_BUILD`

流水线阶段：

1. `Checkout`
2. `Python Precheck`
3. `Unity Asset Validation`
4. `Unity Batchmode Build`
5. `Parse Unity Log`
6. `Verify Build Artifact`
7. `Archive Reports and Artifacts`

当 `RUN_UNITY_BUILD=false` 时，只跑无需 Unity 的前置检查和归档，适合没有 Unity 环境的 Jenkins 节点先验证脚本链路。

## 16. 文档体系

现有文档分工如下：

| 文档 | 作用 |
| --- | --- |
| `README.md` | 最短项目说明、玩法和入口 |
| `docs/InterviewProjectDocument.md` | 面试展示角度的游戏项目说明 |
| `docs/build_pipeline.md` | 构建流水线和工具链说明 |
| `docs/miHoYo_build_engineering_interview_guide.md` | 面向构建开发岗位的复习和讲述材料 |
| `AndroidAdaptedProject/README_ANDROID.md` | Android 适配版打开、构建和手机测试说明 |
| `docs/project_summary.md` | 本文档，作为整个仓库的综合总览 |

## 17. 当前验证状态

从仓库内容看，当前可以明确确认：

- 主项目存在 Unity 关键目录：`Assets`、`Packages`、`ProjectSettings`。
- `ProjectSettings/ProjectVersion.txt` 指向 Unity `2022.3.62f3c1`。
- Build Settings 中启用了 `Assets/Scenes/Main.unity`。
- 主项目依赖非常轻量，仅显式依赖 UGUI。
- 玩法脚本、Editor 构建工具、Python 工具、Jenkinsfile 均已落地到仓库。
- Android 适配版作为独立副本存在，并包含移动输入和横屏配置。

需要谨慎表述的内容：

- Unity Editor 菜单、Unity batchmode 构建和 Jenkins 全链路需要在安装并配置好 Unity/Jenkins 的环境中实际验证。
- Android APK 构建需要 Unity Android Build Support、SDK、NDK、OpenJDK 等本地环境。
- `AudioLibrary` 当前是反馈接口占位，并未实际播放音效。
- Missing Reference 的完整字段级扫描尚未实现，当前重点是 Missing Script 检查。

## 18. 项目亮点

### 18.1 小而完整

项目有标题、游玩、暂停、结算、重开、高分保存，不是单功能 Demo。

### 18.2 无外部素材依赖

飞船、星核、宝石、陨石、道具、星空、UI 都由代码生成或运行时创建，降低了个人项目对美术资源的依赖。

### 18.3 架构边界清晰

全局控制、玩家、物体、UI、程序化贴图、背景和音频接口分离，便于讲清楚模块职责。

### 18.4 面向构建岗位扩展

项目不只停留在玩法层，还扩展出 Editor 校验、Python 检查、日志摘要、产物验证和 Jenkins Pipeline，能体现对游戏构建开发流程的理解。

### 18.5 Android 适配思路清楚

移动端适配没有直接侵入主项目，而是放在独立副本中，通过 `MobileInput` 把触屏输入与玩家控制解耦。

## 19. 当前不足

项目仍是个人作品和原型级工程，主要不足包括：

- 没有对象池，星核、陨石、道具仍使用 `Instantiate`/`Destroy` 风格的创建销毁。
- 配置写在 `GameSettings` 代码类中，还没有迁移为 `ScriptableObject`。
- UI 运行时创建，适合小项目，但不如 Prefab 工作流适合团队协作和视觉迭代。
- 音频接口为空实现，缺少真实音效反馈。
- 没有正式自动化测试用例。
- Jenkins 和 Unity batchmode 全链路仍依赖外部环境验证。
- Android 版是复制副本，长期维护时可能与主项目产生代码分叉成本。

## 20. 后续优化建议

优先级较高的改进：

1. 引入对象池，复用星核、陨石、道具对象。
2. 将 `GameSettings` 改为 `ScriptableObject` 配置，便于调参。
3. 给核心计分、道具和生成规则补充 Unity Test Framework 测试。
4. 完成 Unity batchmode 和 Jenkins 全链路实机验证。
5. 接入真实音效，并让 `AudioLibrary` 承担统一播放职责。
6. 将 Android 适配从复制项目逐步整理为可配置的平台差异层。

中长期扩展：

- 增加敌人类型，例如追踪陨石、分裂陨石、激光障碍。
- 增加局外成长、皮肤、技能选择。
- 增加本地排行榜或在线排行榜。
- 制作正式 UI Prefab 和动画。
- 输出 WebGL 版本，方便在线投递和面试演示。
- 增加 Addressables/AssetBundle 检查、包体分析、版本对比和构建通知。

## 21. 面试讲述建议

可以用三层结构介绍这个项目：

第一层，玩法作品：

> 这是一个 Unity 2D 生存收集小游戏，玩家控制飞船收集星核、躲避陨石，通过连击和道具冲高分，项目包含完整开始、游玩、暂停、结算和最高分保存流程。

第二层，技术实现：

> 项目用 `GameController` 管理状态机、生成、计分和结算，`PlayerShip` 处理输入和玩家状态，收集物、陨石、道具、UI、星空和 Sprite 生成分别拆成独立模块。视觉资源主要通过 `Texture2D` 程序化生成，UI 也在运行时创建。

第三层，工程化扩展：

> 因为目标方向是游戏构建开发，我在玩法项目上增加了轻量级构建保障链路，包括 Unity Editor 资源校验、batchmode 构建入口、Python 前置检查、日志摘要、产物验证和 Jenkinsfile。它不是商业级 CI/CD，但能展示我对资源质量、自动构建、失败定位和产物闭环的理解。

需要诚实说明：

- Python 工具可以在普通环境运行。
- Unity Editor 校验和 batchmode 构建需要 Unity 环境。
- Jenkinsfile 是可展示的 Pipeline 原型，需要真实 Jenkins 节点继续验证。
- 当前已实现 Missing Script 检查，但没有宣称完整实现 Missing Reference 全量扫描。

## 22. 总结

《我的星尘冲刺》是一个小型但链路完整的 Unity 项目。它一方面提供了可玩的 2D 街机生存收集体验，另一方面把个人游戏作品延伸到了平台适配和构建保障方向。

从项目内容看，它最适合作为求职或学习展示项目：既能演示基础游戏开发能力，也能讲清楚模块拆分、状态机、程序化资源、UI 流程、数据保存、移动端适配、Unity Editor 工具、Python 自动化脚本和 Jenkins 构建流水线这些工程能力。

如果继续投入，下一步最值得做的是把“原型可展示”推进到“可稳定交付”：补齐对象池、配置化、真实音频、自动化测试、Unity/Jenkins 实机验证和 Android 构建验证。
