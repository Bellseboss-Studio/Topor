# Release signing — Android

Signed release APK, built locally, with the signing material kept out of the repository.

## 0. Prerequisites

1. **Android Build Support for Unity 6000.5.1f1.** Unity Hub → Installs → the 6000.5.1f1 install →
   click the gear icon → *Add modules* → tick **Android Build Support** and both sub-items
   (**Android SDK & NDK Tools**, **OpenJDK**). Verify:

   ```bash
   ls "E:/Unity/6000.5.1f1/Editor/Data/PlaybackEngines/AndroidPlayer"
   ```

   Without it the build aborts with `Android Build Support is not installed for this editor version`.
   The build script checks this before touching any setting.

2. **A keystore outside the repository.** Create one (once per release identity):

   ```bash
   keytool -genkeypair -v \
     -keystore "$HOME/keystores/topor-release.keystore" \
     -alias topor \
     -keyalg RSA -keysize 4096 -validity 10000
   ```

   `*.keystore`, `*.jks`, `*.p12` and `/keystores/` are gitignored. If the file ever shows up in
   `git status`, stop and rotate the key.

3. **The audio assets authored once in the Editor.** `Assets/Audio/Resources/ToporMixer.mixer` and a
   populated `AudioCatalog.asset` must exist (see `docs/AUDIO-SETUP.md`). Without them the build
   succeeds but the game is silent: `AudioBootstrap` logs a warning and never registers the service.
   Run `Topor/Setup/Audio Import Settings` and `Topor/Setup/Build Audio Mixer` once, commit the
   generated assets and their `.meta` files, and only then build a release.

There is **no** ads, EDM4U or Gradle-template prerequisite any more: AdMob and the External
Dependency Manager are gone, the custom `mainTemplate.gradle` / `settingsTemplate.gradle` /
`gradleTemplate.properties` are deleted (Unity regenerates stock defaults per build), and FMOD is
gone from the tree. Nothing needs to be downloaded or resolved before building.

## 1. Environment variables

Credentials come **only** from the environment. There is no `.env` file, no committed keystore and
no debug-signing fallback: a missing variable is a hard failure.

| Variable | Meaning |
|---|---|
| `TOPOR_KEYSTORE_PATH` | Absolute or project-relative path to the `.keystore` file |
| `TOPOR_KEYSTORE_PASS` | Keystore password |
| `TOPOR_KEYALIAS` | Key alias (`topor`) |
| `TOPOR_KEYALIAS_PASS` | Key alias password |

PowerShell:

```powershell
$env:TOPOR_KEYSTORE_PATH   = "C:\Users\me\keystores\topor-release.keystore"
$env:TOPOR_KEYSTORE_PASS   = "..."
$env:TOPOR_KEYALIAS        = "topor"
$env:TOPOR_KEYALIAS_PASS   = "..."
```

Bash:

```bash
export TOPOR_KEYSTORE_PATH="$HOME/keystores/topor-release.keystore"
export TOPOR_KEYSTORE_PASS="..."
export TOPOR_KEYALIAS="topor"
export TOPOR_KEYALIAS_PASS="..."
```

Never echo these values into a log, a commit message or `ProjectSettings.asset`. The build script
scans `ProjectSettings/*.asset` for both passwords after the build and exits non-zero if one leaked.

## 2. Build command

Run from the project root. The credentials are already in the environment of the shell.

```bash
"E:/Unity/6000.5.1f1/Editor/Unity.exe" \
  -batchmode \
  -nographics \
  -projectPath "D:/Unity/Topor" \
  -executeMethod Topor.Editor.BuildAndroid.BuildRelease \
  -logFile "build-android.log"
```

- Output: `Builds/topor-release.apk` (already gitignored).
- Exit code: `0` only when `BuildReport.summary.result == Succeeded` **and** `totalErrors == 0`.
  The script calls `EditorApplication.Exit` itself — do **not** append `-quit`, Unity can exit 0
  after a failed build with `-quit`.
- Android Build Support missing → exit `1`, message names the missing module.

### Pre-flight without building

Add `-validateOnly` to run every assertion (scene list, package id, versionCode, IL2CPP, ARM64,
minSdk 26, R8, keystore reachable) and exit without building:

```bash
"E:/Unity/6000.5.1f1/Editor/Unity.exe" -batchmode -nographics \
  -projectPath "D:/Unity/Topor" \
  -executeMethod Topor.Editor.BuildAndroid.BuildRelease \
  -validateOnly -logFile "build-android.log"
```

The same checks run from the Editor menu **Topor → Android → Build Signed Release APK**
(it shows a dialog instead of closing the Editor).

## 3. What the build asserts

| Setting | Expected |
|---|---|
| applicationId | `com.bellseboss.studio.topor` |
| bundleVersionCode | `1` |
| Scripting backend | IL2CPP |
| Target architecture | ARM64 only |
| minSdkVersion | 26 |
| Minify release (R8) | on |
| Build scenes | SplashScreen, MainMenu, SelectorLevels, Base, LevelDay, LevelNight (in that order) |

The six scenes are committed in `ProjectSettings/EditorBuildSettings.asset`, enabled, with their own
`guid:` values. Index matters at runtime: `SelectorLevels` loads the level by **build index**, and the
shared level config (`Assets/SO/Game/Levels/LevelConfig/LevelConfigSO.asset`, field `levelIndex`)
points at index `3` — `Base`. If you ever insert a scene, re-check `levelIndex`, otherwise the level
button silently loads the wrong scene.

`Assets/link.xml` preserves only the `Topor.Audio` types (domain, infra, bootstrap). It is not a
blanket preserve: Medium stripping still applies to the rest of the game. Do not turn it into an
assembly-wide allow-list to "fix" a missing-script warning — fix the missing reference and confirm
with the smoke run.

## 4. Verify the artifact

```bash
aapt2 dump badging Builds/topor-release.apk | head -3
apksigner verify --print-certs Builds/topor-release.apk
unzip -l Builds/topor-release.apk | grep -Ei 'libfmod|libfmodstudio|googlemobileads'
```

Expected: `package: name='com.bellseboss.studio.topor' versionCode='1'`, the release certificate
(not the debug key), and an empty native-lib grep. `aapt2` also reports `native-code: 'arm64-v8a'`
only.

Then install and walk the menu path — Splash → MainMenu → SelectorLevels → Base — with
`adb logcat -s Unity`. The pass criteria are in `docs/SMOKE-TEST.md`: no missing-scene, no
missing-script, no "type not found" line, audio audible through the sliders, and `Base` reachable
from the level button.

## 5. Troubleshooting

| Symptom | Cause |
|---|---|
| `Missing environment variable TOPOR_*` | The variable is not exported in the shell that launched Unity |
| `no keystore exists there` | `TOPOR_KEYSTORE_PATH` typo or a relative path resolved against the wrong directory |
| `Android Build Support is not installed` | Prerequisite 1 |
| `Pre-build assertions failed` | The listed settings drifted from the table in section 3; fix the project settings, do not relax the assert |
| `AudioCatalog not found in a Resources folder` in `build-android.log` or logcat | Prerequisite 3 — the manual audio setup step did not run or was not committed |
| `SECRET LEAK` | A password reached `ProjectSettings/*.asset`; clean it out and rotate the credential |
