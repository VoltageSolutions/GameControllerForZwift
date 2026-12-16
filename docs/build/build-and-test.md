# Build and test

!!! tldr "TL;DR"
    Install the .NET 10 SDK, clone the repo and run `dotnet build windows/GameControllerForZwift.sln` on Windows. The build downloads the native SDL2 library once and checks its SHA256 hash. Run the tests with `dotnet test`. Warnings are errors, and formatting is checked with `dotnet format`, so keep the build clean.

## What you need

- **Windows 10 or 11** for the full solution. The WPF app and its tests only build on Windows.
- **.NET 10 SDK.** `windows/global.json` asks for SDK `10.0.100` with `rollForward: latestFeature`, so any newer 10.0 feature band works.
- An editor such as Visual Studio 2026, Visual Studio Code or Rider. Visual Studio needs the ".NET desktop development" workload for WPF.

The `Core`, `Network` and `Gamepad` libraries, their tests and `ZwiftLanProbe` also build on Linux and macOS. CI uses that for the formatting check.

Everything that belongs to the app lives in `windows/`: the solution, `global.json`, `Directory.Build.props`, `build/`, `src/`, `tests/` and `tools/`. The commands on this page run from the repo root.

## Build

```powershell
git clone https://github.com/VoltageSolutions/GameControllerForZwift.git
cd GameControllerForZwift
dotnet build windows/GameControllerForZwift.sln
```

Run the app:

```powershell
dotnet run --project windows/src/Presentation/GameControllerForZwift
```

### SDL2 download

The app reads controllers through the native SDL2 library. `windows/build/Sdl2.targets` (imported by the `Gamepad` project) takes care of it:

1. On Windows only, before the build needs it, it downloads `SDL2-2.30.10-win32-x64.zip` from the official SDL GitHub releases into `windows/.cache/sdl2/`.
2. It checks the zip's **SHA256** hash against the value in the targets file. If the hash does not match, the zip is deleted and the build fails.
3. It unzips `SDL2.dll` and copies it next to the app in both build and publish output.

The download happens once. Later builds reuse `windows/.cache/sdl2/SDL2.dll`.

!!! tip "Building offline"
    Put `SDL2.dll` (version 2.30.10, win32-x64) into `windows/.cache/sdl2/` yourself and the build skips the download.

## Tests

| Project | Kind | What it covers | Runs on |
|---|---|---|---|
| `GameControllerForZwift.Core.UnitTests` | Unit | Mapping, profiles, JSON converters, analog values, `DataIntegrator` | Any OS |
| `GameControllerForZwift.Gamepad.UnitTests` | Unit | SDL power level mapping, USB device lookup | Any OS |
| `GameControllerForZwift.Network.UnitTests` | Unit | Direct Connect framing and sessions, UUIDs, keypad frames, analog input, mDNS profile, replies that match the known-good Zwift Ride presentation | Any OS |
| `GameControllerForZwift.Network.IntegrationTests` | Integration | `MdnsAdvertiser` and `ZwiftRideOutputService` over real sockets | Any OS |
| `GameControllerForZwift.UnitTests` | Unit (WPF) | App startup, view models, converters, controls, navigation | Windows |
| `GameControllerForZwift.UITests` | UI | Drives the real app with Appium and WinAppDriver (Settings, Credits, and Support screens). It marks first run finished in your settings file, because first run has no tabs | Windows, with WinAppDriver and Appium installed |

The tests use xUnit and NSubstitute. Run them all with:

```powershell
dotnet test windows/GameControllerForZwift.sln
```

Or run one project:

```powershell
dotnet test windows/tests/GameControllerForZwift.Network.UnitTests
```

### Screenshot catalog

I keep an opt-in test that renders every screen and state of the app to PNG files. I use it to compare screens with the mockups and the spec without clicking through the app. It carries the trait `Category=Screenshots`. It does nothing unless the environment variable `GCFZ_SCREENSHOTS` names an output folder, so a normal `dotnet test` passes it at once and writes nothing. Windows CI leaves it out.

```powershell
$env:GCFZ_SCREENSHOTS = "$PWD\.shots"
dotnet test windows/tests/GameControllerForZwift.UnitTests --filter Category=Screenshots
```

The test drives each state through the real view models, with fakes for the controller, the Zwift connection, and the dialogs. It renders every state in light and dark at three window sizes: phone (400 x 860, bottom bar), tablet (820 x 1100, rail), and desktop (1280 x 800, sidebar). A screen that scrolls also gets a full-height image. The output folder holds:

- one PNG per variant, named `{screen}-{state}-{theme}-{size}.png`;
- one contact sheet per state, `sheet-{screen}-{state}.png`, with light and dark as rows and the three sizes as columns;
- `index.md`, which lists every file, any state that was skipped with the reason, and any clipped content.

While it renders each variant, the test also walks the visual tree and looks for content that is larger than the space its parent gave it: the controller drawing, text, images, and viewboxes. For each one it reports the screen, the theme, the window size, the element, and the pixels clipped, and the test fails when it finds any (`UX-S-021`). The normal unit tests run the same check on the Buttons page at the desktop size.

The `.shots/` folder is git-ignored.

### String and accessibility checks

Some unit tests keep the app equal to the specs. They carry the trait `Category=Localization` or `Category=Accessibility`. The string checks compare the English text in `Strings.resx` with the **Quoted strings** table of each screen spec, and they check every `Strings.<culture>.resx` for missing keys and changed placeholders. The accessibility check looks for every ID in the **Accessibility IDs** table of each screen spec. Run only these checks with:

```powershell
dotnet test windows/tests/GameControllerForZwift.UnitTests --filter "Category=Localization|Category=Accessibility"
```

On a pull request, the Localization CI workflow runs them as their own check, **Localization and Accessibility Results**, for changes under `docs/spec` or `windows`. Windows CI leaves them out of **Unit Test Results**.

!!! note "UI tests need extra tools"
    The UI tests need WinAppDriver and an Appium server with the Windows driver. CI installs both. Locally, you can skip that project and run the others.

## Code quality

`windows/Directory.Build.props` applies to every project:

| Setting | Effect |
|---|---|
| `AnalysisLevel` = `latest-recommended` | The recommended set of .NET code analyzers is on. |
| `EnableNETAnalyzers` = `true` | Analyzers run during the build. |
| `TreatWarningsAsErrors` = `true` | Any warning fails the build. |

`.editorconfig` only adjusts analyzer severities. For example, test projects may use underscores in test method names. Formatting follows the `dotnet format` defaults. Check it before you push:

```powershell
dotnet format windows/src/Infrastructure/GameControllerForZwift.Network --verify-no-changes --severity error
```

The `Lint` job in Windows CI runs this check on `Core`, `Network`, `Gamepad`, the portable test projects and `ZwiftLanProbe`.

## ARM smoke test

The `ARM smoke test` job in Windows CI runs the x64 builds from the `Build` job (framework-dependent and standalone) on a `windows-11-arm` runner. `.github/scripts/smoke-test-app.ps1` starts the app under x64 emulation and checks that its log shows SDL2 initialized and devices enumerated. The `Build` job also uploads both builds as the `app-win-x64` and `app-win-x64-standalone` artifacts (kept for 14 days), so you can copy them to a real ARM device.

## Installer

The installer is built with [Inno Setup](https://jrsoftware.org/isinfo.php) 7 from `windows/installer/GameControllerForZwift.iss` (see the [installer spec](../spec/features/installer.md)). `.github/scripts/installer.ps1` builds it from a standalone publish folder. `-Install` installs the pinned Inno Setup version for the current user when it is missing, after it checks the download's signature.

```powershell
dotnet publish windows/src/Presentation/GameControllerForZwift/GameControllerForZwift.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o artifacts/standalone
pwsh .github/scripts/installer.ps1 -InputDir artifacts/standalone -Install
```

The setup file lands in `artifacts/installer`. The `Installer` job in Windows CI builds it for every pull request, uploads it as an artifact for 30 days, and runs `windows/tests/installer/installer-smoke.ps1`. That test installs, upgrades over the running app, starts the app minimized, starts it a second time, and uninstalls, then reports each check as **Installer Test Results**. It writes to your real data folder and registry, so on your own PC it refuses to run unless you pass `-Force`, and only when `%LOCALAPPDATA%\GameControllerForZwift` does not exist yet.

## Workflows

The GitHub Actions workflows live in `.github/workflows/`.

| Workflow | File | When it runs | What it does |
|---|---|---|---|
| Windows CI | `windows-ci.yml` | Every pull request | Builds and publishes the app, builds and tests the installer, runs the unit, integration and UI tests, runs the string and accessibility checks as their own check, checks formatting, the version, CodeQL and vulnerable packages, and uploads coverage. |
| Windows CD | `windows-cd.yml` | Push to `main` (not for docs-only changes) | Publishes the installer and both zips, creates the GitHub release, and opens the next release branch with its pull request into `main`. |
| Windows CodeQL and Coverage | `windows-codeql-and-coverage.yml` | Push to `main` (not for docs-only changes) | Refreshes the CodeQL alerts and Codecov coverage that pull requests compare against. |
| Docs CI | `docs-ci.yml` | Pull requests that change the docs | Builds the docs site with `--strict`. |
| Docs CD | `docs-cd.yml` | Push to `main` that changes the docs | Builds and deploys the docs site to GitHub Pages. |
| Release Branch | `release-branch.yml` | A `release/vX.Y.Z` branch is created | Sets `<Version>` in `windows/Directory.Build.props` to match the branch name. |

## Optional: the build watcher

`windows/tools/dev/build-watcher.ps1` is a small helper for driving builds on a Windows machine from somewhere else, for example a remote session that can write files but has no shell there. Start it from the repo root:

```powershell
powershell -ExecutionPolicy Bypass -File windows\tools\dev\build-watcher.ps1
```

It checks every 2 seconds for a file called `.build-request` in the repo root.

- An empty request runs `build`, `test-network` and `test-unit`.
- Otherwise list one keyword per line: `build`, `test`, `test-network`, `test-unit`, `clean`, or a custom line that starts with `dotnet `.

While it works it renames the request to `.build-running`. It writes one log per step (`build.log`, `test-network.log`, `test-unit.log`, or `step-N.log` for custom lines) and finishes with `.build-done`, which lists the exit code and duration of each step. A failed build stops the sequence. The marker files are ignored by git.
