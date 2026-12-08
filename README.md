# RhythmPulse

English | [简体中文](README.SCH.md)

A humble collection of rhythm game styles inspired by popular titles, aiming to bring diverse musical gameplay experiences together in one place.

## Progress

- [x] Application lifetime pipeline
- [x] Map selection screen
- [x] MapInfo Editor
- [x] Media processor (Flutter)
- [ ] Gameplay
- [ ] Gameplay Beatmap Editor
- [ ] Localization

## Build

Build profiles are stored below `Client/RhythmPulse/Assets/RhythmPulse/Editor/Build/Profiles/`:

| Profile | Use |
| --- | --- |
| `Release_Player.asset` | Clean source; build Addressables content, then build the Player |
| `Development_Player.asset` | Local development; allow a dirty workspace for Development builds |
| `Focused_Content.asset` | Build Addressables content without a Player |
| `Local_ReleasePreview.asset` | Full local Release-like build for a dirty or non-version-controlled workspace |

The Addressables step uses `Client/RhythmPulse/Assets/RhythmPulse/Editor/Build/BuildStep_Addressables.asset`. The project uses local Addressables Build and Load paths, so Remote Catalog generation is disabled and the Player receives its local catalog and bundles.

Run a saved profile from its Inspector or use `Build/Pipeline/Run Selected Recipe`. For local iteration, prefer `Local_ReleasePreview.asset`; it executes the complete enabled recipe, writes to `Build/LocalPreview`, and cannot be used as distributable release evidence.

A direct batch Release build from the repository root uses:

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

`RunCommandLine` exits Unity after the build. Do not add `-quit`. Batch builds require verified-clean source. Player output is written below `Build/Windows/Release/`; the Addressables publication tree is written below `Build/Bundles/asset-content/`.

The Build package's CI, evidence, and recovery documentation is in [Assets/Build/README.md](Client/RhythmPulse/Assets/Build/README.md).

## Screenshots

![GameplayMapSelection](./Client/DocumentAssets/Screenshot_GameplayMapSelection.png)
