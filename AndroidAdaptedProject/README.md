# 我的星尘冲刺

这是一个完整的 Unity 2D 小游戏项目。打开 Unity 后运行 `Assets/Scenes/Main.unity`，或直接按 Play，游戏会自动生成完整场景。

## 玩法

- 移动：方向键或 WASD
- 冲刺：空格
- 暂停：P 或 Esc
- 静音：M

目标是在倒计时结束前收集尽可能多的星核，躲开陨石，并利用护盾、磁吸和时间道具冲高分。游戏包含开始菜单、HUD、暂停、结算、高分保存和程序化美术。

## 个性化

主要配置在 `Assets/Scripts/GameController.cs` 的 `GameSettings` 类中：

- `OwnerName`
- `GameTitle`
- `PrimaryColor`
- `AccentColor`
- `RunSeconds`
- 玩家速度、生命、生成频率等数值

你可以先把标题、颜色和道具数值改成自己的风格，再逐步替换美术资源。

## 面试项目文档

面向游戏行业面试展示的项目说明见 `docs/InterviewProjectDocument.md`，其中包含游戏设计、开发流程、技术实现、项目亮点和后续优化计划。

## 安卓适配

当前文件夹是安卓适配版时，请优先查看 `README_ANDROID.md`。该版本增加了虚拟摇杆、冲刺按钮和手机暂停按钮，并配置了 Android 构建参数。
