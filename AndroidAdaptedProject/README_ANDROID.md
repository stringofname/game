# 我的星尘冲刺 - 安卓适配版

这是从 PC 版项目复制出来的独立 Unity 项目副本，路径为：

`C:\Users\25022\Documents\game\AndroidAdaptedProject`

原 PC 版项目未被修改。

## 已完成的安卓适配

- 增加手机触控输入：
  - 左下虚拟摇杆移动
  - 右下按钮冲刺
  - 右上按钮暂停
- 强制横屏游玩，仅允许 Landscape Left / Landscape Right。
- 保留键盘输入，方便在 Unity Editor 中测试。
- 标题页操作提示改为手机操作。
- Player Settings 已设置为安卓方向：
  - Company Name: `JiangNan`
  - Product Name: `我的星尘冲刺`
  - Package Name: `com.jiangnan.mystardustrush`
  - 横屏 1280 x 720 参考布局
  - Android Max Aspect Ratio: `2.4`
  - Android Target Architecture: `ARM64`
  - Scripting Backend: `IL2CPP`

## 如何打开

1. 打开 Unity Hub。
2. 点击 Add / Open。
3. 选择：

   `C:\Users\25022\Documents\game\AndroidAdaptedProject`

4. 等 Unity 导入完成。

## 如何构建 APK

1. 打开 `File > Build Settings...`
2. 选择 `Android`。
3. 点击 `Switch Platform`。
4. 确认 `Scenes In Build` 中有：

   `Assets/Scenes/Main.unity`

5. 如果只想本地安装测试，勾选 `Build App Bundle (Google Play)` 不需要打开；直接构建 APK 即可。
6. 点击 `Build`，建议输出到：

   `C:\Users\25022\Documents\game\AndroidAdaptedProject\Builds\Android`

## 手机测试建议

- 使用横屏游玩。
- 第一次安装 APK 时，手机可能需要允许“安装未知来源应用”。
- 如果构建时报 Android SDK / NDK / JDK 缺失，需要在 Unity Hub 中给 `2022.3.62f3c1` 安装 `Android Build Support`，并勾选 SDK、NDK、OpenJDK。
