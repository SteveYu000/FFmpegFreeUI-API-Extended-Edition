# Queue and Preset Regression Checks

LakeUI is restored from NuGet with the solution.

Run the Agent presentation and queue preset tool checks separately:

```powershell
dotnet run --project tests/FFmpegFreeUI.RegressionTests -- --agent-only
```

## Optional Ext plugin loading

A small VB fixture contains both the exact official `{AssemblyName}.Entry` and a
real SDK interface implementation. Each loader case runs in a separate process
and directory with neither Ext DLL, only the SDK, only the Host, or both. Checks
verify official callback injection, actual fallback entry execution, complete Ext
initialization order, and honest reporting of required-dependency / initialization
failures. The test does not install plugins into the user's application or reuse
an SDK already loaded by another case. Fixture outputs stay in `PluginLoadFixture/`.

## Ext theme controls and background mapping

The full run starts the `FFmpegFreeUI.ThemedControlsTests` fixture in a separate
STA process. It compares factory styles with reviewed values and actual host
controls, checks delayed selection events during preset restore, exercises narrow
layouts, mixed parameter and toolbar controls, and verifies local background
fallback and cleanup. It also checks option values and unavailable entries,
table selection by key, overview highlighting, secondary page ownership and
nested popup menus. The menu fixture covers insertion before and after LocateInput,
replacement and preservation of LocateOutput. Visual checks of DX11 and DX12 still require running the
compiled application with personalization off and on.

## VMAF AUTO contract

- New/empty selections default to AUTO; saved explicit selections remain manual.
- Resolution follows the reference video: longest side >= 3840 is 4K, including
  cropped widescreen, portrait and 8K inputs.
- Prefer same-resolution V1, with HFR first at >= 48 fps. Prefer 1.5H for 4K and
  3H otherwise; newest version breaks ties.
- Without a matching V1, use same-resolution V0 NEG. Missing both fails only VMAF
  with an actionable message; AUTO never silently crosses resolution families.
- Unknown dimensions fail AUTO; unknown frame rate uses normal models with a note.
  Above 60 fps, continue with a visible/exported calibration warning.
- AUTO uses CPU. Manual CUDA entries are limited to compatible V0 NEG models.
- Resolve once per run, storing the actual model and note with each result.

## Running checks

Run on Windows with .NET 11; LakeUI is restored automatically from NuGet:

```powershell
dotnet run --project tests/FFmpegFreeUI.RegressionTests/FFmpegFreeUI.RegressionTests.csproj
```

Include real media generation, preset trimming, and FFprobe verification:

```powershell
dotnet run --project tests/FFmpegFreeUI.RegressionTests/FFmpegFreeUI.RegressionTests.csproj -- --ffmpeg C:/Tools/ffmpeg/bin/ffmpeg.exe
```

The executable serves as its own short-lived stdout/stderr fixture. It covers preset
copy isolation, failed file replacement, queue ordering and lookup, cache restoration,
task cancellation and reset, multi-selection, numeric progress boundaries, and scheduler
recovery. No test framework package is required. Test data lives in temporary folders
or the test build output; the application's working settings and presets are not used.

The final measurements compare 1,000 legacy JSON copies with the batch clone factory
after warmup. Timings are diagnostic, not pass/fail thresholds.

## Ownership

- `编码队列_v6.vb`: queue membership, immutable task IDs, lookup, scheduling and output reservations.
- `编码任务_v6.vb`: execution lifecycle, processes, stage data and logs.
- `编码进度_v6.vb`: FFmpeg output parsing and display formatting.
- `预设存储_v6.vb`: preset copying, migration and persistence.

Queue membership changes must go through queue methods. `队列` is a read-only snapshot;
`获取队列快照` returns a detached list. A terminal status does not imply cleanup has
finished: reset, removal and reorder also require `正在执行 = False`. Process output
streams finish before the next stage starts, and process startup shares the task state
lock with cancellation. Queue events may arrive on background threads. Queue membership
and task state changes request a coalesced update on the next UI turn; only progress
and log output wait for the configured refresh timer.
