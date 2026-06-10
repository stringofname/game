# Unity Build Pipeline Prototype

## 1. Goal

This project is a personal Unity 2D survival collection game. The build pipeline extension turns it into a lightweight engineering sample for a game build development internship interview.

The goal is not to build a production CI/CD system. The goal is to show a small but complete build quality loop:

1. Check project structure before Unity starts.
2. Validate Unity assets inside the Editor.
3. Run Unity batchmode build from command line.
4. Parse Unity build logs into a short failure summary.
5. Verify that the build artifact exists and looks sane.
6. Archive reports and artifacts in Jenkins.

## 2. Pipeline Overview

```mermaid
flowchart LR
    A["Checkout"] --> B["Python Precheck"]
    B --> C["Unity Asset Validation"]
    C --> D["Unity Batchmode Build"]
    D --> E["Parse Unity Log"]
    E --> F["Verify Build Artifact"]
    F --> G["Archive Reports and Artifacts"]
```

When `RUN_UNITY_BUILD=false` in Jenkins, the pipeline only runs checkout, Python precheck, and report archival. This keeps the job usable on machines without Unity installed.

## 3. C# Editor Tools

### `Assets/Editor/BuildTools/AssetValidator.cs`

This file runs checks that need Unity Editor APIs:

- Adds menu item `Tools/Build Tools/Run Asset Validation`.
- Scans Prefabs and Scenes.
- Finds Missing Script components.
- Checks whether Build Settings contains enabled and existing scenes.
- Warns about risky asset paths, such as spaces, Chinese characters, or special characters.
- Warns about large files under `Assets`.
- Warns when `Resources` folders exist.
- Writes:
  - `BuildReports/asset_validation_report.json`
  - `BuildReports/asset_validation_report.md`

Errors block automated builds. Warnings are shown in reports but do not block by default.

### `Assets/Editor/BuildTools/BuildCommand.cs`

This file is the Unity batchmode entry point:

- `BuildCommand.ValidateOnly`
  - Runs asset validation only.
  - Intended for Jenkins validation stage.
- `BuildCommand.PerformBuild`
  - Parses command line parameters.
  - Runs asset validation before building.
  - Applies version settings.
  - Calls `BuildPipeline.BuildPlayer`.
  - Exits Unity with non-zero code on validation or build failure.

Supported parameters:

- `-buildTarget`
- `-outputPath`
- `-version`
- `-buildNumber`
- `-developmentBuild`

The default target is `StandaloneWindows64`. Android is supported at the command structure level, but it still requires the local Unity Android module, SDK/JDK/NDK, and project settings to be configured.

## 4. Python Tools

### `tools/check_unity_project.py`

Runs before Unity starts. It checks file-system-level issues:

- Required directories: `Assets`, `ProjectSettings`.
- Optional directory: `Packages`.
- Missing `.meta` files under `Assets`.
- Orphan `.meta` files.
- Spaces, Chinese characters, or special characters in paths.
- Large files.
- `Resources` folder usage.

Reports:

- `BuildReports/precheck_report.json`
- `BuildReports/precheck_report.md`

Example:

```powershell
python tools\check_unity_project.py --project-root . --max-file-mb 50
```

Use `--fail-on-warning` if you want warnings to fail the pipeline:

```powershell
python tools\check_unity_project.py --project-root . --max-file-mb 50 --fail-on-warning
```

### `tools/parse_unity_log.py`

Parses Unity `Editor.log` or a log file passed by `-logFile`.

It extracts common failure types:

- `CSxxxx` C# compile errors.
- `BuildFailedException`.
- Missing Script messages.
- SDK/JDK/NDK/Gradle/Xcode errors.
- Unity license errors.
- Permission or access errors.
- Generic exceptions and errors.

Reports:

- `BuildReports/log_summary.json`
- `BuildReports/log_summary.md`

Example:

```powershell
python tools\parse_unity_log.py --project-root . --log BuildReports\unity_batchmode.log
```

### `tools/verify_build_output.py`

Checks whether the build output exists and is likely valid:

- Artifact path exists.
- Artifact size is not zero.
- Artifact size is above a minimum threshold.
- Artifact name contains the expected version or build number when possible.

Reports:

- `BuildReports/artifact_verify_report.json`
- `BuildReports/artifact_verify_report.md`

Example:

```powershell
python tools\verify_build_output.py --project-root . --artifact build\output --version 0.1.0 --build-number local --min-size-mb 1
```

## 5. Unity Batchmode Examples

Asset validation only:

```powershell
& "C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" `
  -batchmode -nographics -quit `
  -projectPath "C:\Users\25022\Documents\game" `
  -executeMethod BuildCommand.ValidateOnly `
  -logFile "C:\Users\25022\Documents\game\BuildReports\unity_asset_validation.log"
```

Standalone Windows build:

```powershell
& "C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" `
  -batchmode -nographics -quit `
  -projectPath "C:\Users\25022\Documents\game" `
  -executeMethod BuildCommand.PerformBuild `
  -logFile "C:\Users\25022\Documents\game\BuildReports\unity_batchmode.log" `
  -buildTarget StandaloneWindows64 `
  -outputPath build\output `
  -version 0.1.0 `
  -buildNumber local `
  -developmentBuild false
```

If `-outputPath` points to a directory, the build command creates a versioned artifact name such as:

```text
StarCoreSurvival_0.1.0_local.exe
```

## 6. Jenkins Pipeline

`Jenkinsfile` uses declarative Pipeline and exposes these parameters:

- `BRANCH`
- `BUILD_TARGET`
- `VERSION`
- `BUILD_NUMBER`
- `UNITY_PATH`
- `OUTPUT_PATH`
- `DEVELOPMENT_BUILD`
- `RUN_UNITY_BUILD`

Stages:

1. `Checkout`
   - Checks out source code.
   - Prints the requested branch parameter.
2. `Python Precheck`
   - Runs `tools/check_unity_project.py`.
   - Produces precheck reports.
3. `Unity Asset Validation`
   - Runs `BuildCommand.ValidateOnly` through Unity batchmode.
   - Skipped when `RUN_UNITY_BUILD=false`.
4. `Unity Batchmode Build`
   - Runs `BuildCommand.PerformBuild`.
   - Skipped when `RUN_UNITY_BUILD=false`.
5. `Parse Unity Log`
   - Parses `BuildReports/unity_batchmode.log`.
   - Skipped when `RUN_UNITY_BUILD=false`.
6. `Verify Build Artifact`
   - Runs artifact verification script.
   - Skipped when `RUN_UNITY_BUILD=false`.
7. `Archive Reports and Artifacts`
   - Archives `BuildReports/**/*` and `build/**/*`.

Recommended first Jenkins run:

- Set `RUN_UNITY_BUILD=false`.
- Confirm Python precheck and report archival work.
- Then configure `UNITY_PATH`.
- Set `RUN_UNITY_BUILD=true` on a node with Unity installed.

## 7. Common Failure Triage

### Python Precheck Fails

Start with `BuildReports/precheck_report.md`.

Common causes:

- Missing `Assets` or `ProjectSettings`.
- Newly added files under `Assets` do not have `.meta` files yet.
- Path contains spaces, Chinese characters, or special symbols.
- A large file was accidentally committed.

### Unity Asset Validation Fails

Start with:

- Unity Console output.
- `BuildReports/asset_validation_report.md`.
- `BuildReports/unity_asset_validation.log`.

Common causes:

- Build Settings has no enabled scene.
- A scene path is enabled but the `.unity` file is missing.
- Prefab or Scene contains Missing Script.

### Unity Batchmode Build Fails

Start with:

- `BuildReports/unity_batchmode.log`.
- `BuildReports/log_summary.md`.

Common categories:

- C# compile error.
- Missing Script or broken asset reference.
- Android SDK/JDK/NDK/Gradle configuration issue.
- Unity license issue on CI node.
- Output path permission problem.

### Artifact Verification Fails

Start with `BuildReports/artifact_verify_report.md`.

Common causes:

- Unity build failed before creating output.
- `OUTPUT_PATH` does not match the actual artifact path.
- Artifact is empty or too small.
- Artifact name does not include version or build number.

## 8. Interview Explanation

In an interview, describe this as a lightweight build assurance prototype built around a personal Unity game.

Suggested 1-minute version:

> My base project is a Unity 2D survival collection game. The player moves and dashes to collect star cores, avoids meteors, uses shield and heal items, and the difficulty increases over time through spawn rate and speed changes. Since I am applying for a game build development internship, I extended the project with a small engineering toolchain instead of only polishing gameplay. I added a Unity Editor asset validator to scan Build Settings scenes, Prefabs, Scenes, Missing Script issues, risky paths, large assets, and Resources usage. I also added a batchmode build entry that Jenkins can call with target, output path, version, build number, and development build parameters. Outside Unity, I added Python scripts for project precheck, Unity log parsing, and artifact verification. The Jenkinsfile connects these steps into checkout, precheck, asset validation, batchmode build, log summary, artifact verification, and archive stages. It is not a commercial CI/CD system, but it demonstrates that I understand Unity resource quality, automated builds, build failure triage, and output verification.

## 9. Scope Statement

This is a student-sized prototype. It intentionally avoids:

- Distributed build infrastructure.
- Real release signing.
- Multi-channel Android packaging.
- Enterprise permission systems.
- Large third-party dependencies.

The value of this extension is that it shows the core thinking of game build development in a small project:

- Build inputs should be checked.
- Unity asset problems should fail early.
- Batch builds should be parameterized.
- Long logs should become readable summaries.
- Build success should be followed by artifact validation.
