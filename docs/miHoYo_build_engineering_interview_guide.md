# 米哈游游戏构建开发面试项目学习文档：Unity 轻量级构建保障原型

## 一、项目一句话定位

这个项目原本是一个 Unity 2D 生存收集小游戏，玩法包括移动、冲刺、星核收集、陨石障碍、道具、连击计分、难度递增和 UI 流程。

当前项目在不重构玩法的基础上，新增了一套个人项目体量的轻量级 Unity 构建保障原型，覆盖资源检查、Missing Script 检查、构建前校验、Unity batchmode 构建入口、Jenkins 流水线、日志分析和出包验证。

## 二、真实实现功能总览

| 模块名称 | 对应文件 | 已实现能力 | 是否已验证 | 面试中推荐表述 |
| --- | --- | --- | --- | --- |
| Unity Editor 资源检查工具 | `Assets/Editor/BuildTools/AssetValidator.cs` | 提供 `Tools/Build Tools/Run Asset Validation` 菜单；扫描 Prefab、Scene、Build Settings、路径风险、大文件、Resources 目录；输出 JSON/Markdown 报告 | 已实现代码；需要在 Unity Editor 中验证菜单和编译 | 我做了一个轻量级 Unity Editor 资源检查工具，用于构建前发现资源和配置风险 |
| Missing Script 检查 | `AssetValidator.cs` | 使用 `AssetDatabase.FindAssets` 查找 Prefab/Scene；用 `GameObjectUtility.GetMonoBehavioursWithMissingScriptCount` 检查 Missing Script | 已实现代码；需要 Unity 打开项目后验证 | 我把 Missing Script 作为 Error，作为构建前阻断项 |
| Missing Reference 检查 | 无独立实现 | 当前没有完整扫描 SerializedObject 引用字段；只覆盖 Missing Script | 未实现，仅可作为后续扩展 | 当前版本主要做 Missing Script，Missing Reference 我会作为后续扩展，不会说已经完整实现 |
| Build Settings 场景检查 | `AssetValidator.cs`、`ProjectSettings/EditorBuildSettings.asset` | 检查是否存在 enabled scene，并检查场景文件是否存在；当前 Build Settings 中有 `Assets/Scenes/Main.unity` | 代码已实现；已静态查看配置文件；Unity 内运行待验证 | 我检查了构建入口场景是否配置，避免 batchmode 构建时没有有效场景 |
| Python 构建前校验 | `tools/check_unity_project.py` | 检查 `Assets`、`ProjectSettings`、`Packages`、`.meta`、路径字符、大文件、Resources 目录；输出 `precheck_report` | 已本地运行，结果 0 error / 0 warning | Python 负责 Unity 外部的文件系统检查和 CI 前置校验 |
| Unity batchmode 构建入口 | `Assets/Editor/BuildTools/BuildCommand.cs` | 提供 `BuildCommand.ValidateOnly` 和 `BuildCommand.PerformBuild`；解析构建参数；构建前调用资源检查；调用 `BuildPipeline.BuildPlayer` | 已实现代码；Unity batchmode 未实际验证 | 我实现了可被 `-executeMethod` 调用的构建入口，后续需要在有 Unity 的机器上跑通 |
| Jenkins Pipeline | `Jenkinsfile` | 声明式 Pipeline；参数化 `BRANCH`、`BUILD_TARGET`、`VERSION`、`BUILD_NUMBER`、`UNITY_PATH`、`OUTPUT_PATH`、`DEVELOPMENT_BUILD`、`RUN_UNITY_BUILD`；包含预检查、Unity 校验、构建、日志解析、产物验证、归档 | 已落地文件；未在真实 Jenkins 服务器验证 | 我写了一个可展示的 Jenkinsfile，默认可以关闭 Unity 构建，适合无 Unity 节点先跑 Python 检查 |
| Unity 日志解析 | `tools/parse_unity_log.py` | 解析指定 log，提取 CS 编译错误、BuildFailedException、Missing Script、SDK/License/权限/Exception 等类别 | 已通过 Python 语法检查；已用现有日志轻量运行 | 我做了一个日志摘要器，把长 Editor.log 压缩成失败分类和关键行 |
| 出包产物验证 | `tools/verify_build_output.py` | 检查 artifact 是否存在、大小是否异常、文件名是否包含版本号或构建号；输出报告 | 已本地对 `BuildReports` 目录做轻量验证；真实构建产物待验证 | 我把构建成功后的产物验证作为闭环，避免只看 Unity 返回成功 |
| 构建报告输出 | `BuildReports/`、各工具脚本 | 约定输出 `precheck_report`、`asset_validation_report`、`log_summary`、`artifact_verify_report` | `BuildReports/.gitkeep` 已保留；Python 报告已生成过；Unity 资产报告待 Unity 运行生成 | 我用 BuildReports 统一承载检查、日志和产物验证报告，方便 Jenkins 归档 |

## 三、工程化目录结构说明

```text
Assets/
  Editor/
    BuildTools/
      AssetValidator.cs        # Unity Editor 资源检查；生成 asset_validation_report
      BuildCommand.cs          # batchmode 构建入口；供 -executeMethod 调用

tools/
  check_unity_assets.py        # 项目原有资源命名检查脚本；本次新增流程未直接替换它
  check_unity_project.py       # Python 构建前检查；检查目录、meta、路径、大文件
  parse_unity_log.py           # Unity 日志解析；输出 log_summary
  verify_build_output.py       # 出包产物验证；输出 artifact_verify_report

docs/
  build_pipeline.md            # 构建保障原型说明文档
  miHoYo_build_engineering_interview_guide.md
                                # 当前这份米哈游构建开发面试学习文档

BuildReports/
  .gitkeep                     # 保留报告目录
  precheck_report.*            # Python Precheck 运行后生成；被 .gitignore 忽略
  log_summary.*                # 日志解析后生成；被 .gitignore 忽略
  artifact_verify_report.*     # 产物验证后生成；被 .gitignore 忽略
  asset_validation_report.*    # Unity Asset Validation 运行后生成；待 Unity 环境验证

Jenkinsfile                    # 声明式 Jenkins Pipeline
.gitignore                     # 忽略 BuildReports 运行产物和 __pycache__
```

补充说明：`BuildReports/` 中除 `.gitkeep` 外的报告属于运行产物，当前 `.gitignore` 已配置忽略，适合 Jenkins 每次构建重新生成并归档。

## 四、完整构建保障流程

### 1. 开发者提交代码

目标：提交玩法代码、资源和工程化工具文件。

对应文件：整个 Unity 项目，重点是 `Assets/`、`ProjectSettings/`、`tools/`、`Jenkinsfile`。

失败时能发现什么问题：这一步本身不检查，但后续阶段可以发现资源路径、`.meta`、场景配置、脚本编译、产物缺失等问题。

面试中可以怎么讲：我把小游戏项目作为样例工程，提交后不直接认为它能构建，而是通过后续流水线做分层检查。

### 2. Jenkins 拉取代码

目标：在 Jenkins workspace 中拿到指定分支代码。

对应文件：`Jenkinsfile` 的 `Checkout` stage。

失败时能发现什么问题：仓库权限、分支配置、SCM 配置错误。

面试中可以怎么讲：我在 Jenkinsfile 里保留了 `BRANCH` 参数，但实际 checkout 仍依赖 Jenkins job 的 SCM 配置，这是个人原型中比较保守的写法。

### 3. Python Precheck 检查项目结构和资源路径

目标：在启动 Unity 前先发现低成本的文件系统问题。

对应文件：`tools/check_unity_project.py`。

失败时能发现什么问题：缺少 `Assets`/`ProjectSettings`、缺 `.meta`、路径包含空格/中文/特殊字符、大文件、Resources 目录滥用。

面试中可以怎么讲：Python 不依赖 Unity，适合放在流水线前面快速失败，减少 Unity 启动成本。

### 4. Unity Editor Asset Validation 检查资源和 Missing Script

目标：进入 Unity Editor API 层，检查 Python 无法准确判断的资源引用和场景配置问题。

对应文件：`Assets/Editor/BuildTools/AssetValidator.cs`、`BuildCommand.ValidateOnly`。

失败时能发现什么问题：Build Settings 没有有效场景、场景文件不存在、Prefab/Scene 中有 Missing Script。

面试中可以怎么讲：Unity 内部资源关系要通过 Editor API 检查，所以我把 Missing Script 和 Build Settings 检查放在 C# Editor 工具里。

### 5. Unity batchmode 执行自动构建

目标：通过命令行无界面调用 Unity 出包。

对应文件：`Assets/Editor/BuildTools/BuildCommand.cs`、`Jenkinsfile` 的 `Unity Batchmode Build` stage。

失败时能发现什么问题：C# 编译错误、平台切换失败、BuildPipeline 构建失败、输出路径异常、平台 SDK 配置问题。

面试中可以怎么讲：我实现了 `BuildCommand.PerformBuild`，支持构建目标、版本、构建号、输出路径和 Development Build 参数。

### 6. `parse_unity_log.py` 解析 Editor.log

目标：把冗长的 Unity 日志提炼成错误分类和关键行。

对应文件：`tools/parse_unity_log.py`。

失败时能发现什么问题：CS 编译错误、BuildFailedException、Missing Script、SDK/License/权限/Exception 等。

面试中可以怎么讲：构建开发不只是发起构建，也要降低失败排查成本，所以我做了一个轻量日志摘要器。

### 7. `verify_build_output.py` 验证构建产物

目标：确认构建后确实有可用产物。

对应文件：`tools/verify_build_output.py`。

失败时能发现什么问题：产物路径不存在、文件为空、大小异常过小、文件名没有版本号或构建号。

面试中可以怎么讲：Unity 返回成功不等于最终包一定有效，所以我把产物验证放在构建闭环最后。

### 8. 归档 BuildReports 和构建产物

目标：让每次构建的检查报告、日志摘要和产物可追踪。

对应文件：`Jenkinsfile` 的 `Archive Reports and Artifacts` stage 和 `post always`。

失败时能发现什么问题：归档路径错误、报告没有生成、产物路径与预期不一致。

面试中可以怎么讲：我把报告统一放在 `BuildReports`，把产物放在 `build`，方便 Jenkins 归档和回溯。

## 五、核心模块详解

### 1. Unity Editor 资源检查工具

【模块目标】

在 Unity Editor 内对项目资源和构建配置做自动检查，提前发现影响构建稳定性的资源问题。

【为什么和游戏构建开发相关】

游戏构建岗位经常要处理资源引用、场景配置、平台构建和构建失败问题。很多构建失败并不是玩法逻辑错，而是资源或配置不规范。

【当前项目中如何实现】

`AssetValidator.cs` 提供菜单 `Tools/Build Tools/Run Asset Validation`，并提供 `RunValidation` 给 batchmode 调用。它检查 Build Settings、Prefab/Scene Missing Script、资源路径风险、大文件和 Resources 目录。

【关键代码/关键逻辑概括】

核心逻辑是 `RunValidation` 依次调用 `CheckBuildSettingsScenes`、`CheckMissingScriptsInPrefabs`、`CheckMissingScriptsInScenes`、`CheckAssetPathRisks`、`CheckLargeFiles`、`CheckResourcesFolders`，最后统计 Error/Warning 并输出报告。

【面试中怎么讲】

我把资源检查做成 Editor 工具，是因为它能访问 `AssetDatabase`、`EditorBuildSettings` 和场景对象树，这些信息 Python 从文件层面很难可靠拿到。

【面试官可能追问】

为什么不用运行时脚本做检查？

【建议回答】

这些检查是开发期和构建期质量保障，不应该进入最终包体。放在 `Assets/Editor` 下可以只在 Editor 编译，既能用 UnityEditor API，也不会影响运行时代码。

### 2. Missing Script / Missing Reference 检查

【模块目标】

发现 Prefab 和 Scene 中丢失脚本的对象，避免构建后运行时功能缺失或异常。

【为什么和游戏构建开发相关】

Missing Script 是 Unity 项目里常见资源风险，通常由脚本删除、类名变化、GUID 丢失或合并冲突造成。构建前自动发现能减少人工排查。

【当前项目中如何实现】

当前项目真实实现了 Missing Script 检查，没有完整实现 Missing Reference 字段扫描。Prefab 通过 `AssetDatabase.FindAssets("t:Prefab")` 加载，Scene 通过 `EditorSceneManager.OpenScene` additive 打开，再遍历 GameObject 树。

【关键代码/关键逻辑概括】

`CheckMissingScriptsInGameObjectTree` 使用 `GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject)` 获取每个 GameObject 上的丢失脚本数量，发现后记录 `MISSING_SCRIPT` Error。

【面试中怎么讲】

我当前做的是 Missing Script 检查，作为资源校验的第一步。Missing Reference 更复杂，需要遍历 `SerializedObject` 字段引用，我会明确说这是后续扩展，不会说当前已经完整覆盖。

【面试官可能追问】

Missing Reference 要怎么进一步实现？

【建议回答】

可以遍历组件的 `SerializedObject`，用 `SerializedProperty` 查找 `ObjectReference` 字段，判断引用对象是否为空、实例 ID 是否异常，并结合 YAML 或 Unity API 输出具体字段路径。但这部分误报风险更高，需要白名单和规则分级。

### 3. Build Settings 场景检查

【模块目标】

确保自动构建时有 enabled scene，并且场景文件真实存在。

【为什么和游戏构建开发相关】

Unity batchmode 构建依赖 Build Settings 里的场景列表。没有场景、场景禁用或路径失效，会导致构建结果不完整或直接失败。

【当前项目中如何实现】

`AssetValidator.cs` 的 `CheckBuildSettingsScenes` 读取 `EditorBuildSettings.scenes`，检查 enabled scene 数量和文件存在性。当前 `ProjectSettings/EditorBuildSettings.asset` 里有 enabled 的 `Assets/Scenes/Main.unity`。

【关键代码/关键逻辑概括】

先筛选 `scene.enabled && !string.IsNullOrEmpty(scene.path)`，如果没有则记录 `NO_ENABLED_SCENE` Error；如果文件不存在则记录 `MISSING_BUILD_SCENE` Error。

【面试中怎么讲】

我把 Build Settings 场景检查作为构建前阻断项，因为它直接影响 batchmode 构建是否有有效入口。

【面试官可能追问】

为什么不直接扫描 `Assets/Scenes` 下所有场景？

【建议回答】

扫描目录只能知道有哪些场景文件，但构建真正使用的是 Build Settings 中 enabled 的场景。构建检查应该贴近真实构建输入，所以我检查 `EditorBuildSettings.scenes`。

### 4. Python 构建前校验

【模块目标】

在 Unity 启动前快速检查项目结构和文件系统层面的资源风险。

【为什么和游戏构建开发相关】

Python 适合做 CI 胶水脚本、文件扫描、报告生成和返回码控制，能在流水线前置阶段快速失败。

【当前项目中如何实现】

`tools/check_unity_project.py` 支持 `--project-root`、`--max-file-mb`、`--fail-on-warning`，检查 Unity 关键目录、`.meta`、路径字符、大文件和 Resources 目录，并生成 `precheck_report.json/md`。

【关键代码/关键逻辑概括】

脚本遍历项目目录，忽略 `.git`、`Library`、`Temp`、`Logs`、`BuildReports` 等目录；Error 包括缺少必要目录和缺 `.meta`；Warning 包括路径风险、大文件、Resources。

【面试中怎么讲】

Python Precheck 是最前置的一道低成本检查，不需要 Unity 环境，适合放在 Jenkins 最早阶段。

【面试官可能追问】

为什么 `.meta` 缺失是严重问题？

【建议回答】

Unity 用 `.meta` 保存 GUID，Prefab、Scene 等引用依赖 GUID。如果资源缺 `.meta`，不同机器导入时可能重新生成 GUID，导致引用丢失。

### 5. Unity batchmode 自动构建入口

【模块目标】

提供一个可以被命令行和 Jenkins 调用的 Unity 自动构建入口。

【为什么和游戏构建开发相关】

Unity 项目要接入 CI，核心就是通过 `-batchmode`、`-executeMethod` 调用 Editor 静态方法完成无界面构建。

【当前项目中如何实现】

`BuildCommand.cs` 提供 `ValidateOnly` 和 `PerformBuild`。`PerformBuild` 解析 `-buildTarget`、`-outputPath`、`-version`、`-buildNumber`、`-developmentBuild`，构建前调用 `AssetValidator.RunValidation`，再调用 `BuildPipeline.BuildPlayer`。

【关键代码/关键逻辑概括】

`ParseCommandLineArgs` 从 `Environment.GetCommandLineArgs()` 解析参数；`ResolveBuildTarget` 支持 `StandaloneWindows64` 和 Android 等枚举值；`ApplyVersionSettings` 写入 `PlayerSettings.bundleVersion`，Android 时尝试写 `bundleVersionCode`。

【面试中怎么讲】

我实现了 batchmode 入口，但当前还没有在本机完整跑 Unity 构建，所以会诚实说“代码已落地，Unity 环境下待验证”。

【面试官可能追问】

`BuildPipeline.BuildPlayer` 的输入是什么？

【建议回答】

核心输入是场景列表、目标平台、输出路径和构建选项。当前项目里通过 `BuildPlayerOptions` 设置 `scenes`、`target`、`locationPathName` 和 `options`。

### 6. Jenkins 参数化流水线

【模块目标】

把 Python 检查、Unity 校验、自动构建、日志解析、产物验证和归档串成可重复的流程。

【为什么和游戏构建开发相关】

构建岗位不仅写工具，还要把工具接入 CI，让构建过程参数化、可重复、可追踪。

【当前项目中如何实现】

`Jenkinsfile` 使用声明式 Pipeline，参数包括 `BRANCH`、`BUILD_TARGET`、`VERSION`、`BUILD_NUMBER`、`UNITY_PATH`、`OUTPUT_PATH`、`DEVELOPMENT_BUILD`、`RUN_UNITY_BUILD`。当 `RUN_UNITY_BUILD=false` 时，只跑 Python 检查和报告归档。

【关键代码/关键逻辑概括】

Pipeline stages 包括 `Checkout`、`Python Precheck`、`Unity Asset Validation`、`Unity Batchmode Build`、`Parse Unity Log`、`Verify Build Artifact`、`Archive Reports and Artifacts`。Windows 用 PowerShell，Unix 用 sh。

【面试中怎么讲】

我把 Jenkinsfile 做成轻量原型，不假设我有真实 Jenkins 集群。它展示的是流水线拆分和参数设计思路。

【面试官可能追问】

为什么要有 `RUN_UNITY_BUILD`？

【建议回答】

个人环境或普通 Jenkins 节点可能没有 Unity。这个参数让流水线可以先跑 Python 检查和文档流程，有 Unity 节点时再打开完整构建，降低验证门槛。

### 7. Editor.log 日志解析

【模块目标】

把 Unity 长日志中的关键错误提取出来，形成简短摘要。

【为什么和游戏构建开发相关】

Unity 构建失败日志很长，构建开发需要快速判断是编译、资源、SDK、License 还是权限问题。

【当前项目中如何实现】

`tools/parse_unity_log.py` 读取 `--log` 指定的日志文件，用正则匹配 `CS_COMPILE_ERROR`、`BUILD_FAILED_EXCEPTION`、`MISSING_SCRIPT`、`SDK_ERROR`、`LICENSE_ERROR`、`PERMISSION_ERROR`、`EXCEPTION`、`GENERIC_ERROR`。

【关键代码/关键逻辑概括】

脚本逐行读取日志，匹配第一个命中的错误类别，去重后输出 `BuildReports/log_summary.json/md`。发现 Error 时返回非零退出码。

【面试中怎么讲】

这个脚本不是代替人工分析，而是做第一层分类，让 Jenkins 页面能快速看到失败方向。

【面试官可能追问】

为什么不能只看日志最后几行？

【建议回答】

Unity 构建失败后最后几行可能只是总结，真正原因往往出现在更早的第一个 Error 或 Exception，所以我会解析全日志并提取关键行。

### 8. 出包产物验证

【模块目标】

确认构建完成后，产物路径、大小和命名符合预期。

【为什么和游戏构建开发相关】

构建命令成功退出不一定代表产物可用。出包验证是构建闭环最后一步。

【当前项目中如何实现】

`tools/verify_build_output.py` 支持 `--artifact`、`--version`、`--build-number`、`--min-size-mb`、`--project-root`。它检查文件或目录是否存在、大小是否为 0、是否低于阈值、名称是否包含版本号或构建号。

【关键代码/关键逻辑概括】

如果 artifact 不存在，记录 `MISSING_ARTIFACT` Error；如果大小为 0，记录 `EMPTY_ARTIFACT`；如果小于阈值，记录 `ARTIFACT_TOO_SMALL`；版本命名不匹配作为 Warning。

【面试中怎么讲】

我把产物验证独立成脚本，因为它不依赖 Unity，可以复用于本地和 Jenkins。

【面试官可能追问】

真实项目里还会验证什么？

【建议回答】

Android 可以解析 packageName、versionCode、versionName，检查签名和安装启动；PC 包可以检查 exe、Data 目录、版本文件和必要资源。当前项目先做轻量检查。

### 9. BuildReports 报告体系

【模块目标】

统一保存构建前检查、Unity 资源检查、日志摘要和产物验证报告。

【为什么和游戏构建开发相关】

构建问题需要可追踪。报告能让失败原因、产物状态和检查结果留档，便于回溯。

【当前项目中如何实现】

Python 脚本会生成 `precheck_report`、`log_summary`、`artifact_verify_report`；Unity 资源检查会生成 `asset_validation_report`。`Jenkinsfile` 归档 `BuildReports/**/*` 和 `build/**/*`。

【关键代码/关键逻辑概括】

每个脚本都输出 JSON 和 Markdown：JSON 方便机器处理，Markdown 方便人阅读。`.gitignore` 忽略报告运行产物，只保留 `.gitkeep`。

【面试中怎么讲】

我把报告当成流水线的观察面，失败时先看报告，再深入看完整日志。

【面试官可能追问】

为什么同时输出 JSON 和 Markdown？

【建议回答】

JSON 适合 Jenkins 或后续脚本消费，Markdown 适合面试展示和人工阅读，两者成本不高，但能兼顾机器和人。

## 六、项目和米哈游游戏构建开发岗位的匹配点

| 能力点 | 当前项目对应内容 | 可以怎么说 |
| --- | --- | --- |
| Unity 工程结构理解 | `Assets`、`ProjectSettings`、`Packages`、`.meta` 检查 | 我知道 Unity 项目构建不仅依赖代码，也依赖工程目录和 GUID/meta 文件 |
| C# Editor 工具开发 | `AssetValidator.cs`、`BuildCommand.cs` | 我用 Editor API 做资源检查和 batchmode 入口 |
| Python 自动化脚本 | `tools/check_unity_project.py`、`parse_unity_log.py`、`verify_build_output.py` | 我用 Python 做 CI 前置检查、日志解析和产物验证 |
| Shell / PowerShell / Jenkins 流程意识 | `Jenkinsfile` 同时区分 `isUnix()` 和 Windows PowerShell | 我考虑了 Jenkins 节点可能是 Windows 或 Unix 的差异 |
| Unity batchmode 构建理解 | `BuildCommand.PerformBuild`、Jenkins `-executeMethod` | 我理解 Unity 自动构建需要 `-batchmode`、`-projectPath`、`-executeMethod`、`-logFile` |
| 资源质量保障 | Missing Script、路径风险、大文件、Resources 目录检查 | 我把资源问题前置到构建前，而不是等构建失败后再人工查 |
| 构建失败定位 | `parse_unity_log.py` 错误分类 | 我能把长日志按编译、SDK、License、权限等方向分类 |
| 出包验证 | `verify_build_output.py` | 我知道构建成功后还要检查产物是否存在、大小是否合理 |
| 多版本并行构建意识 | Jenkins 参数 `BRANCH`、`BUILD_TARGET`、`VERSION`、`BUILD_NUMBER`、`OUTPUT_PATH` | 当前只是参数化原型，但已经按分支、平台、版本、输出路径做了思考 |
| 工程化思维 | `BuildReports`、Error/Warning 分级、默认不强依赖 Unity 环境 | 我把流程拆成可单独验证的阶段，并保留报告用于回溯 |

## 七、1 分钟面试开场介绍

我这个项目原本是一个 Unity 2D 生存收集小游戏，玩家通过移动和冲刺收集星核、躲避陨石，同时有护盾、回血、连击计分和难度递增这些机制。因为我投的是游戏构建开发方向，所以我没有继续大幅改玩法，而是在这个项目上做了一个轻量级构建保障原型。

工程化部分我真实新增了 C# Editor 工具、Python 脚本和 Jenkinsfile。C# 侧主要做 Unity 内部检查，比如 Build Settings 场景、Prefab 和 Scene 里的 Missing Script，以及 batchmode 构建入口；Python 侧负责构建前检查、Unity 日志解析和出包产物验证；Jenkinsfile 则把这些步骤串成预检查、资源校验、自动构建、日志分析、产物验证和归档。这个项目不是商业级 CI/CD，但它让我能围绕 Unity 资源质量、自动化构建和构建失败排查来讲清楚自己对游戏构建开发岗位的理解。

## 八、30 秒、1 分钟、2 分钟三个版本

### 30 秒快速版

我做的是一个 Unity 2D 生存收集小游戏，玩法上有星核收集、陨石躲避、道具、连击和难度递增。为了贴合游戏构建开发岗位，我在项目上新增了轻量级构建保障原型：C# Editor 做资源检查和 Missing Script 检查，BuildCommand 提供 batchmode 构建入口，Python 做构建前检查、日志解析和产物验证，Jenkinsfile 把这些步骤串起来。当前 Python 部分已本地验证，Unity/Jenkins 全链路还需要在对应环境继续验证。

### 1 分钟标准版

我这个项目的基础是一个 Unity 2D 生存收集小游戏，玩家通过移动和冲刺收集星核、躲避陨石，并通过护盾、回血、连击计分和难度递增形成游戏循环。后来我为了准备游戏构建开发方向，在不重构玩法的前提下，加了一套轻量级构建保障原型。

具体来说，Unity Editor 侧我写了 `AssetValidator.cs`，检查 Build Settings 场景、Prefab/Scene 的 Missing Script、路径风险、大文件和 Resources 目录；`BuildCommand.cs` 提供 batchmode 构建入口，能解析构建目标、版本号、输出路径等参数。Python 侧有三个脚本，分别做构建前项目检查、Unity 日志解析和出包产物验证。Jenkinsfile 把它们组织成参数化流水线，并且支持在没有 Unity 环境时先只跑 Python 检查。

我不会把它说成生产级系统，它更像是个人 Unity 项目的构建开发原型，用来展示我对资源质量、自动化构建、失败定位和出包验证的理解。

### 2 分钟详细版

这个项目原本是一个 Unity 2D 生存收集小游戏，玩法包括玩家移动、冲刺、星核收集、陨石障碍、护盾和回血道具、连击计分、难度递增、游戏状态管理和 UI 流程。玩法部分是项目的真实基础。

因为我投递的是游戏构建开发实习生，所以我把项目扩展成了一个轻量级 Unity 构建保障原型。C# Editor 侧有两个核心文件：`AssetValidator.cs` 和 `BuildCommand.cs`。`AssetValidator` 提供 Unity 菜单入口，可以检查 Build Settings 是否有有效场景，扫描 Prefab 和 Scene 中的 Missing Script，同时检查资源路径、大文件和 Resources 目录，并输出 JSON 和 Markdown 报告。`BuildCommand` 提供给 Unity batchmode 调用的静态方法，支持 `-buildTarget`、`-outputPath`、`-version`、`-buildNumber`、`-developmentBuild` 这些参数，构建前会先调用资源检查，再通过 `BuildPipeline.BuildPlayer` 执行构建。

Python 侧我新增了三个脚本：`check_unity_project.py` 做 Unity 启动前的项目结构和路径检查；`parse_unity_log.py` 解析 Editor.log，把错误分成 C# 编译、BuildFailedException、Missing Script、SDK、License、权限等类别；`verify_build_output.py` 检查出包产物是否存在、大小是否合理、命名是否带版本信息。Jenkinsfile 把这些步骤串成流水线，并设计了参数化构建，同时用 `RUN_UNITY_BUILD` 支持没有 Unity 的环境先只跑 Python 检查。

目前 Python 脚本已经本地运行验证，Unity Editor 编译、batchmode 构建和 Jenkins 全链路还需要在对应环境继续验证。我会把它定位成个人项目的构建保障原型，而不是商业级 CI/CD。

## 九、简历项目描述

### 版本 1：保守真实版

- 基于 Unity/C# 实现 2D 生存收集小游戏，包含玩家移动、冲刺、星核收集、陨石障碍、道具、连击计分和 UI 流程。
- 新增 `Assets/Editor/BuildTools` 工具目录，编写 C# Editor 资源检查脚本，覆盖 Build Settings 场景和 Missing Script 检查逻辑。
- 编写 Python 构建前检查脚本，检查 Unity 项目结构、`.meta` 文件、路径风险、大文件和 Resources 目录，并输出 JSON/Markdown 报告。
- 编写 Unity 日志解析和产物验证脚本，用于生成构建失败摘要和出包检查报告。
- 整理 `docs/build_pipeline.md` 和面试学习文档，沉淀轻量级构建保障流程。

### 版本 2：岗位匹配版

- 基于个人 Unity 2D 小游戏，扩展轻量级构建保障原型，覆盖资源检查、构建前校验、日志分析和出包验证。
- 使用 C# Editor API 实现 `AssetValidator.cs`，检查 Build Settings 场景、Prefab/Scene Missing Script、路径风险、大文件和 Resources 目录。
- 实现 `BuildCommand.cs` 作为 Unity batchmode 构建入口，支持构建目标、输出路径、版本号、构建号和 Development Build 参数。
- 使用 Python 编写 `check_unity_project.py`、`parse_unity_log.py`、`verify_build_output.py`，分别负责预检查、日志分类和产物校验。
- 编写声明式 `Jenkinsfile`，设计参数化流水线阶段：Checkout、Python Precheck、Unity Asset Validation、Batchmode Build、Log Parse、Artifact Verify、Archive。

### 版本 3：强化版

- 围绕 Unity 个人游戏项目搭建轻量级构建保障原型，形成 C# Editor 工具、Python 自动化脚本、Jenkins Pipeline 和 BuildReports 报告闭环。
- 在 `AssetValidator.cs` 中使用 `AssetDatabase`、`EditorBuildSettings`、`EditorSceneManager` 和 `GameObjectUtility` 实现资源检查和 Missing Script 扫描。
- 在 `BuildCommand.cs` 中实现可由 `-executeMethod` 调用的 batchmode 构建入口，构建前执行资源校验，构建失败时返回非零退出码。
- 使用 Python 正则和文件系统扫描实现 Unity 项目预检查、Editor.log 错误分类、构建产物存在性/大小/命名验证。
- 设计 Jenkins 参数化流水线，支持无 Unity 节点先跑 Python 检查，有 Unity 节点再执行资源校验、构建、日志解析和产物归档。

## 十、高频面试问答

### 1. 你为什么做这个工程化扩展？

因为我投的是游戏构建开发方向，单纯玩法项目和岗位匹配度不够。我就基于已有 Unity 小游戏，补了一套轻量级构建保障原型，用来展示我对资源检查、自动化构建、日志分析和出包验证的理解。

### 2. 这个项目和游戏构建开发有什么关系？

玩法是载体，工程化部分才是重点。当前项目里有 C# Editor 资源检查、Unity batchmode 入口、Python 自动化脚本、Jenkinsfile 和 BuildReports，这些都对应构建开发常见工作。

### 3. 你真实做了哪些功能？

真实新增了 `AssetValidator.cs`、`BuildCommand.cs`、三个 Python 脚本、`Jenkinsfile` 和构建流程文档。Python 脚本已经本地跑过，Unity 和 Jenkins 相关代码已实现但还需要在对应环境完整验证。

### 4. 哪些功能只是原型或设计？

Jenkins 全链路、Unity batchmode 实际出包、Unity Editor 菜单运行属于已实现代码但待环境验证。Missing Reference 完整扫描没有实现，目前只做了 Missing Script。

### 5. 资源检查具体检查什么？

当前项目检查 Build Settings 场景、Prefab/Scene Missing Script、路径里的空格/中文/特殊字符、大文件、Resources 目录，以及 Python 层面的 `.meta` 和项目关键目录。

### 6. Missing Script 怎么检查？

Prefab 用 `AssetDatabase.FindAssets("t:Prefab")` 找到后加载，Scene 用 `EditorSceneManager.OpenScene` 打开，然后遍历 GameObject 树，用 `GameObjectUtility.GetMonoBehavioursWithMissingScriptCount` 统计 Missing Script。

### 7. Scene 和 Prefab 的检查有什么区别？

Prefab 可以直接通过 `AssetDatabase.LoadAssetAtPath<GameObject>` 加载。Scene 需要打开场景，遍历 root GameObject，检查完再关闭，避免污染当前编辑器状态。

### 8. Python 脚本负责什么？

Python 负责 Unity 外部的自动化，比如项目结构检查、`.meta` 检查、路径风险、大文件、日志解析、产物验证和报告生成。

### 9. C# Editor 工具负责什么？

C# Editor 工具负责 Unity 内部信息，比如 Build Settings、AssetDatabase、Scene 对象树、Prefab 结构和 BuildPipeline，这些不是纯文件扫描能可靠判断的。

### 10. 为什么不用 Python 做所有检查？

Python 看文件系统很方便，但看不到 Unity 导入后的真实资源关系。比如 Missing Script、Build Settings、Prefab/Scene 对象树，最好用 Unity Editor API。

### 11. Unity batchmode 怎么调用？

核心参数是 `-batchmode -nographics -quit -projectPath -executeMethod -logFile`。当前项目调用 `BuildCommand.PerformBuild`，再传 `-buildTarget`、`-outputPath`、`-version`、`-buildNumber` 等自定义参数。

### 12. `BuildPipeline.BuildPlayer` 怎么理解？

它是 Unity Editor 里执行构建的核心 API。当前项目用 `BuildPlayerOptions` 传入场景列表、目标平台、输出路径和构建选项，然后检查 `BuildReport.summary.result` 判断成功失败。

### 13. Jenkins Pipeline 怎么设计？

我拆成 Checkout、Python Precheck、Unity Asset Validation、Unity Batchmode Build、Parse Unity Log、Verify Build Artifact、Archive Reports and Artifacts。每个阶段只负责一类事情。

### 14. Jenkins 参数有哪些？

当前 Jenkinsfile 有 `BRANCH`、`BUILD_TARGET`、`VERSION`、`BUILD_NUMBER`、`UNITY_PATH`、`OUTPUT_PATH`、`DEVELOPMENT_BUILD`、`RUN_UNITY_BUILD`。

### 15. 构建失败怎么排查？

先看失败阶段。如果是 Python Precheck，看 `precheck_report.md`；如果是 Unity 阶段，看 `unity_batchmode.log` 和 `log_summary.md`；如果是产物阶段，看 `artifact_verify_report.md`。

### 16. Editor.log 怎么看？

CI 中最好用 `-logFile` 指定日志路径。看日志时不要只看最后一行，要找最早出现的有效 Error、Exception 或 BuildFailedException。

### 17. `parse_unity_log.py` 怎么分类错误？

它用正则匹配 CS 编译错误、BuildFailedException、Missing Script、SDK/JDK/Gradle/Xcode、License、权限和通用 Exception/Error，然后输出 JSON 和 Markdown 摘要。

### 18. 出包验证验证什么？

当前验证 artifact 是否存在、是否为空、是否低于最小大小阈值，以及文件名是否包含版本号或构建号。

### 19. BuildReports 有什么作用？

它统一保存各阶段报告，比如 precheck、asset validation、log summary、artifact verify。Jenkins 可以归档这些报告，方便构建失败后回溯。

### 20. Error 和 Warning 怎么区分？

会直接影响构建正确性的作为 Error，比如没有有效场景、Missing Script、缺 `.meta`、产物不存在。路径风格、大文件、Resources 目录这类先作为 Warning。

### 21. 为什么构建成功不代表出包有效？

因为可能输出路径不对、产物为空、文件太小、版本命名不符合预期，甚至某些平台还需要安装启动验证。所以构建后还要做产物检查。

### 22. 如果本地能构建，Jenkins 不能构建，怎么排查？

先比对 Unity 版本、Unity 模块、SDK/JDK/NDK、环境变量、路径权限、工作区路径、分支和 `.meta` 是否完整。当前项目可以先看 Jenkins 的 `BuildReports` 和 Unity log。

### 23. 如果 Jenkins 能构建，本地不能构建，怎么排查？

说明代码大概率没问题，本地可能是 Unity 版本、平台模块、缓存、SDK 或路径权限问题。可以先跑 Python Precheck，再看本地 Editor.log。

### 24. 多版本并行构建要注意什么？

要注意 workspace 隔离、输出路径隔离、版本号和构建号命名、Unity 版本一致性，以及 Library 缓存不要互相污染。当前项目通过参数化体现了这个思路。

### 25. Unity Library 为什么不能随便共用？

Library 是 Unity 导入缓存，和平台、Unity 版本、项目状态有关。多个构建任务共用可能产生缓存污染或文件锁问题，尤其是并行构建时。

### 26. 如何防止资源检查误报？

要做 Error/Warning 分级，并支持白名单或规则配置。当前项目先用简单规则，真实项目里需要让规则逐步沉淀，不要一上来阻断所有 Warning。

### 27. 项目体量小怎么回应？

我会承认它是个人项目，不是商业项目。但小项目适合把构建链路完整讲清楚，重点是展示资源检查、自动构建、日志定位和产物验证的工程化思路。

### 28. 你对游戏构建开发岗位的理解？

我理解它不是单纯点一下打包，而是保障 Unity 项目能稳定、可重复、可追踪地构建，涉及资源质量、构建工具、CI 流水线、日志排查和出包验证。

### 29. 如果进入真实项目，你会怎么扩展？

我会先接入真实 Jenkins 节点和 Unity 版本管理，再补充 Addressables/AssetBundle 检查、包体分析、版本对比、通知机制和更完整的平台产物验证。

### 30. 这个项目最大的难点是什么？

难点不是玩法，而是把职责边界拆清楚：哪些检查放 Python，哪些放 Unity Editor，哪些放 Jenkins 阶段，以及失败时怎么通过报告定位。

### 31. 当前项目有没有完整 Missing Reference 检查？

没有。我当前只实现了 Missing Script 检查。Missing Reference 需要更细地遍历 SerializedObject 引用字段，我会把它作为后续扩展讲，不会说已经完整实现。

### 32. 为什么检查 Resources 目录？

`Resources` 下资源通常会被打进包里，容易导致包体不可控。当前项目只是 Warning，提醒自己不要滥用。

### 33. 为什么路径中空格和中文要警告？

Unity 本身不一定失败，但 CI、Shell、外部 SDK 或打包脚本里，空格、中文和特殊字符更容易引发路径转义或编码问题。

### 34. 你怎么证明 Python 脚本能运行？

我本地跑过 `python -m py_compile`，也跑过 `check_unity_project.py`，结果是 0 error / 0 warning。日志解析和产物验证也做过轻量运行，但真实 Unity 构建日志和真实产物还需要后续验证。

### 35. Jenkins 没跑过会不会影响可信度？

我会诚实说这是 Jenkinsfile 原型，重点展示阶段拆分和参数设计。真实 Jenkins 环境还需要配置 Unity 路径、节点环境和 SCM，再验证完整链路。

## 十一、风险控制表

| 类别 | 可以使用的具体表述 |
| --- | --- |
| 可以放心说“我做过” | 我做过 Unity 2D 生存收集小游戏；我新增了 C# Editor 资源检查脚本；我新增了 Python 构建前检查、日志解析、产物验证脚本；我写了 Jenkinsfile 原型；我整理了 BuildReports 报告目录和构建流程文档 |
| 更适合说“我设计过 / 做过原型” | 我设计了 Unity batchmode 自动构建入口；我设计了 Jenkins 参数化流水线；我做了轻量级构建保障原型；我设计了多版本并行构建的参数和输出路径思路；我预留了 Android 构建参数支持但未做完整平台验证 |
| 不建议说成真实经历 | 我维护过商业 Jenkins 集群；我支撑过大型游戏多版本发布；我处理过线上发布事故；我做过完整生产级 CI/CD；我完整实现了 Missing Reference 全量扫描；我已经在真实 Jenkins 和 Unity 环境完整跑通所有阶段 |

## 十二、面试官深挖时的兜底回答

### 1. 如果问“这是你真实做的吗？”

玩法项目和工程化文件是真实做的。工程化部分包括 C# Editor 工具、Python 脚本、Jenkinsfile 和文档。当前 Python 脚本本地验证过，Unity Editor 和 Jenkins 全链路我会明确说还需要在对应环境继续验证。

### 2. 如果问“你这个是不是只是包装？”

它不是只改描述，项目里确实新增了工具代码和流水线文件。但我也不会把它包装成商业系统，它是基于个人 Unity 项目做的轻量级构建保障原型，用来展示我对构建开发流程的理解。

### 3. 如果问“项目规模这么小，有什么意义？”

小项目不适合吹规模，但适合把链路跑清楚。我关注的是构建开发的关键动作：资源检查、batchmode、日志分析、出包验证和报告归档，这些思路在大项目里也是成立的。

### 4. 如果问“你 Jenkins 真跑过吗？”

目前没有在真实 Jenkins 服务器完整跑通。我写了声明式 Jenkinsfile，设计了参数和阶段，并且让 `RUN_UNITY_BUILD=false` 时可以先只跑 Python 检查。后续有 Jenkins 环境后，我会先验证 Python 阶段，再配置 Unity 节点跑完整构建。

### 5. 如果问“你 Unity batchmode 真构建成功了吗？”

目前我完成的是 batchmode 构建入口代码和调用方式设计，还没有在本机完整跑 Unity batchmode 出包。我会把它标成“已实现但待 Unity 环境验证”，不会说已经成功发布包。

### 6. 如果问“你怎么证明这个项目和构建开发相关？”

因为新增内容不是玩法，而是构建保障链路：Unity Editor 资源检查、batchmode 构建入口、Python 预检查、日志解析、产物验证、Jenkins 参数化流程和 BuildReports 报告。这些都直接对应构建开发的日常工作。

## 十三、学习路线

> 说明：你原需求里写“1天突击”，但又要求“第 1 天 / 第 2 天”。这里按两天压缩复习写；如果只有一天，就上午做第 1 天内容，下午和晚上做第 2 天内容。

### 第 1 天：理解项目文件、构建流程、脚本职责

| 时间段 | 要看哪些文件 | 要掌握什么 | 要能讲清楚什么 |
| --- | --- | --- | --- |
| 09:00-10:30 | `docs/build_pipeline.md`、本文件前四章 | 整体定位、真实实现列表、完整流程 | 用 1 分钟讲清楚“小游戏 + 构建保障原型” |
| 10:30-12:00 | `AssetValidator.cs` | Editor 菜单、Build Settings、Missing Script、报告生成 | 为什么 Unity 内部检查要用 C# Editor |
| 14:00-15:30 | `BuildCommand.cs` | 参数解析、`ValidateOnly`、`PerformBuild`、`BuildPipeline.BuildPlayer` | Unity batchmode 怎么调用，为什么构建前要跑校验 |
| 15:30-17:00 | `check_unity_project.py` | 目录检查、`.meta`、路径风险、大文件、返回码 | Python 和 C# Editor 的职责边界 |
| 19:00-20:30 | `parse_unity_log.py`、`verify_build_output.py` | 日志分类、产物存在性和大小检查 | 构建失败怎么排查，为什么构建成功后还要验包 |
| 20:30-21:30 | `Jenkinsfile` | 参数、stage、`RUN_UNITY_BUILD`、归档 | Jenkins Pipeline 怎么设计 |

### 第 2 天：背项目介绍、练 Q&A、准备现场追问

| 时间段 | 要背哪些回答 | 要练什么 | 要避免什么 |
| --- | --- | --- | --- |
| 09:00-10:00 | 30 秒、1 分钟、2 分钟版本 | 不看稿说三遍 | 不要说商业级、生产级 |
| 10:00-12:00 | 高频问答 1-15 | Missing Script、Python/C# 分工、batchmode | 不要把 Missing Reference 说成已实现 |
| 14:00-16:00 | 高频问答 16-35 | Editor.log、产物验证、Jenkins、Library、多版本 | 不要说 Jenkins 已完整跑通 |
| 16:00-17:00 | 风险控制表和兜底回答 | 练诚实回答 | 不要回避“待验证” |
| 19:00-20:00 | 最推荐背诵稿 | 控制在 1 分钟内 | 不要背得像论文摘要 |
| 20:00-21:00 | 手写流程图 | 从提交代码到归档报告 | 要能说出每个阶段失败能发现什么 |

## 十四、最后输出一版“最推荐背诵稿”

我这个项目原本是一个 Unity 2D 生存收集小游戏，玩家通过移动和冲刺收集星核、躲避陨石，并通过护盾、回血、连击和难度递增形成循环。因为我投的是游戏构建开发方向，所以我在不重构玩法的基础上，新增了一套轻量级构建保障原型。

工程化部分我真实做了几块：C# Editor 工具负责检查 Build Settings 场景、Prefab 和 Scene 里的 Missing Script、路径风险和大文件；`BuildCommand` 提供 Unity batchmode 构建入口，支持构建目标、版本号、输出路径等参数；Python 脚本负责构建前检查、Editor.log 错误分类和出包产物验证；Jenkinsfile 把这些阶段串成参数化流水线，并统一归档 BuildReports。

我不会把它说成商业级 CI/CD，目前 Python 部分已经本地验证，Unity batchmode 和 Jenkins 全链路还需要在对应环境继续验证。这个项目主要体现的是我对游戏构建开发的理解：构建前检查资源，构建中保证流程可重复，失败后能定位日志，构建后还要验证产物。
