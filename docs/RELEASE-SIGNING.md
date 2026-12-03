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

The scene assert passes only after the gameplay levels are added to the build list (S6 of the
`android-release-resign` change). Until then a release build stops there on purpose.

## 4. Verify the artifact

```bash
aapt2 dump badging Builds/topor-release.apk | head -3
apksigner verify --print-certs Builds/topor-release.apk
unzip -l Builds/topor-release.apk | grep -Ei 'libfmod|googlemobileads'
```

Expected: `package: name='com.bellseboss.studio.topor' versionCode='1'`, the release certificate
(not the debug key), and an empty native-lib grep.

## 5. Troubleshooting

| Symptom | Cause |
|---|---|
| `Missing environment variable TOPOR_*` | The variable is not exported in the shell that launched Unity |
| `no keystore exists there` | `TOPOR_KEYSTORE_PATH` typo or a relative path resolved against the wrong directory |
| `Android Build Support is not installed` | Prerequisite 1 |
| `Pre-build assertions failed` | The listed settings drifted from the table in section 3; fix the project settings, do not relax the assert |
| `SECRET LEAK` | A password reached `ProjectSettings/*.asset`; clean it out and rotate the credential |
