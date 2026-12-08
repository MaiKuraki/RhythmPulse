# RhythmPulse

[English](README.md) | 简体中文

这是一个节奏玩法合集，借鉴流行节奏游戏的不同玩法，目标是在同一个项目中提供多样的音乐游戏体验。

## 进度

- [x] 应用生命周期管线
- [x] 选曲界面
- [x] MapInfo 编辑器
- [x] 媒体处理器（Flutter）
- [ ] 玩法
- [ ] 玩法谱面编辑器
- [ ] 本地化

## 构建

Build Profile 位于 `Client/RhythmPulse/Assets/RhythmPulse/Editor/Build/Profiles/`：

| Profile | 用途 |
| --- | --- |
| `Release_Player.asset` | 干净源码；构建 Addressables 内容，再构建 Player |
| `Development_Player.asset` | 本地开发；Development 构建允许 Dirty Workspace |
| `Focused_Content.asset` | 只构建 Addressables 内容，不构建 Player |
| `Local_ReleasePreview.asset` | 在 Dirty Workspace 或非版本控制环境中执行完整本地 Release-like 构建 |

Addressables Step 使用 `Client/RhythmPulse/Assets/RhythmPulse/Editor/Build/BuildStep_Addressables.asset`。项目使用本地 Addressables Build Path 和 Load Path，因此不生成 Remote Catalog，Player 会包含本地 Catalog 和 Bundles。

在 Profile Inspector 或 `Build/Pipeline/Run Selected Recipe` 中选择已保存的 Profile。本地迭代优先使用 `Local_ReleasePreview.asset`；它执行完整的已启用 Recipe，输出到 `Build/LocalPreview`，不能作为可分发 Release 证据。

在仓库根目录执行 Batch Release 构建：

```powershell
& "<UnityEditorPath>" `
  -batchmode `
  -nographics `
  -projectPath "<RepositoryPath>/Client/RhythmPulse" `
  -buildTarget StandaloneWindows64 `
  -executeMethod Build.Pipeline.Editor.BuildEntryPoints.RunCommandLine `
  -pipelineProfile "Assets/RhythmPulse/Editor/Build/Profiles/Release_Player.asset" `
  -pipelineScriptingBackend IL2CPP `
  -logFile "<RepositoryPath>/artifacts/unity-editor.log"
```

`RunCommandLine` 会在构建结束后退出 Unity，不要再添加 `-quit`。Batch 构建始终要求 verified-clean 源码。Player 输出到 `Build/Windows/Release/`，Addressables 发布树输出到 `Build/Bundles/asset-content/`。

Build 包的 CI、Evidence 和恢复说明见 [Assets/Build/README.SCH.md](Client/RhythmPulse/Assets/Build/README.SCH.md)。

## 截图

![GameplayMapSelection](./Client/DocumentAssets/Screenshot_GameplayMapSelection.png)
