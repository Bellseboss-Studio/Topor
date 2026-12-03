# Release signing — Android

Signed release APK, built locally, with the signing material kept out of the repository.

> Building on CI instead? See [`CI-RELEASE.md`](CI-RELEASE.md) for the workflow, its jobs and the
> required repository secrets. Both paths sign with the same upload key.

## 0. Release identity (read this first)

The app is **already live on Google Play** under `com.bellseboss.topor`. This is an update to that
listing, **not** a new app: the package name may never change, and the versionCode must always move
forward.

| Field | Value |
|---|---|
| Package (applicationId) | `com.bellseboss.topor` |
| Version name | `1.5.0` |
| Version code | `1005000` |
| Signing model | **Play App Signing ON** — the local keystore is the *upload key*; Google re-signs the AAB/APK with the app signing key it holds |

### versionCode formula

The version code is derived from the version name, never picked by hand:

```
versionCode = MAJOR * 1_000_000 + MINOR * 1_000 + PATCH
```

| Version name | versionCode |
|---|---|
| `1.5.0` | `1005000` |
| `0.5.1` | `5001` |
| `0.6.0` | `6000` |
| `1.0.2` | `1000002` |

`BuildAndroid.ComputeVersionCode` implements exactly this over `PlayerSettings.bundleVersion` and
fails the build when the name is not `MAJOR.MINOR.PATCH`. **The result must be strictly greater
than the versionCode already published on Play** (highest committed before this change: `400`); a
lower value blocks every existing user from updating.

## 1. Prerequisites

1. **Android Build Support for Unity 6000.5.1f1.** Unity Hub → Installs → the 6000.5.1f1 install →
   click the gear icon → *Add modules* → tick **Android Build Support** and both sub-items
   (**Android SDK & NDK Tools**, **OpenJDK**). Verify:

   ```bash
   ls "E:/Unity/6000.5.1f1/Editor/Data/PlaybackEngines/AndroidPlayer"
   ```

   Without it the build aborts with `Android Build Support is not installed for this editor version`.
   The build script checks this before touching any setting.

2. **The existing upload keystore — do NOT create a new one.**

   ```
   E:/Bellseboss/Keystores/Topor/topor.keystore
   ```

   It lives **outside the repository** and predates this document. Play App Signing is enabled, so
   this file is the upload key: Google keeps the app signing key and re-signs on ingest. Losing it
   does not lose the app, but uploading a different upload key requires a Play Console
   *Request upload key reset*; keep it backed up.

   Its password is **not** written anywhere in this repo — not in this file, not in
   `ProjectSettings.asset`, not in a commit message. It reaches the build only through the
   environment variables in §2.

   `*.keystore`, `*.jks`, `*.p12` and `/keystores/` are gitignored. If the file ever shows up in
   `git status`, stop and move it back outside the tree.

3. **The audio assets authored once in the Editor.** `Assets/Audio/Resources/ToporMixer.mixer` and a
   populated `AudioCatalog.asset` must exist (see `docs/AUDIO-SETUP.md`). Without them the build
   succeeds but the game is silent: `AudioBootstrap` logs a warning and never registers the service.
   Run `Topor/Setup/Audio Import Settings` and `Topor/Setup/Build Audio Mixer` once, commit the
   generated assets and their `.meta` files, and only then build a release.

There is **no** ads, EDM4U or Gradle-template prerequisite any more: AdMob and the External
Dependency Manager are gone, the custom `mainTemplate.gradle` / `settingsTemplate.gradle` /
`gradleTemplate.properties` are deleted (Unity regenerates stock defaults per build), and FMOD is
gone from the tree. Nothing needs to be downloaded or resolved before building.

## 2. Environment variables

Credentials come **only** from the environment. There is no `.env` file, no committed keystore and
no debug-signing fallback: a missing variable is a hard failure.

| Variable | Required | Meaning |
|---|---|---|
| `TOPOR_KEYSTORE_PATH` | yes | Absolute or project-relative path to the upload keystore (use `E:/Bellseboss/Keystores/Topor/topor.keystore`) |
| `TOPOR_KEYSTORE_PASS` | yes | Keystore password |
| `TOPOR_KEYALIAS` | yes | Key alias inside the keystore |
| `TOPOR_KEYALIAS_PASS` | yes | Key alias password |
| `TOPOR_VERSION` | no | `MAJOR.MINOR.PATCH`; overrides `PlayerSettings.bundleVersion` for this build only, without editing `ProjectSettings.asset`. The versionCode is derived from it |

PowerShell:

```powershell
$env:TOPOR_KEYSTORE_PATH   = "E:/Bellseboss/Keystores/Topor/topor.keystore"
$env:TOPOR_KEYSTORE_PASS   = "..."
$env:TOPOR_KEYALIAS        = "..."
$env:TOPOR_KEYALIAS_PASS   = "..."
# optional, only to cut a release without editing ProjectSettings
$env:TOPOR_VERSION         = "1.5.0"
```

Bash:

```bash
export TOPOR_KEYSTORE_PATH="E:/Bellseboss/Keystores/Topor/topor.keystore"
export TOPOR_KEYSTORE_PASS="..."
export TOPOR_KEYALIAS="..."
export TOPOR_KEYALIAS_PASS="..."
export TOPOR_VERSION="1.5.0"   # optional
```

Never echo these values into a log, a commit message or `ProjectSettings.asset`. The build script
scans `ProjectSettings/*.asset` for both passwords after the build and exits non-zero if one leaked.

## 3. Build command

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
- The log prints the resolved identity before building:
  `[BuildAndroid] identity=com.bellseboss.topor versionName=1.5.0 versionCode=1005000`.
- Exit code: `0` only when `BuildReport.summary.result == Succeeded` **and** `totalErrors == 0`.
  The script calls `EditorApplication.Exit` itself — do **not** append `-quit`, Unity can exit 0
  after a failed build with `-quit`.
- Android Build Support missing → exit `1`, message names the missing module.

### Pre-flight without building

Add `-validateOnly` to run every assertion (scene list, package id, version name/code, IL2CPP,
ARM64, minSdk 26, R8, keystore reachable) and exit without building:

```bash
"E:/Unity/6000.5.1f1/Editor/Unity.exe" -batchmode -nographics \
  -projectPath "D:/Unity/Topor" \
  -executeMethod Topor.Editor.BuildAndroid.BuildRelease \
  -validateOnly -logFile "build-android.log"
```

The same checks run from the Editor menu **Topor → Android → Build Signed Release APK**
(it shows a dialog instead of closing the Editor).

## 4. What the build asserts

| Setting | Expected |
|---|---|
| applicationId | `com.bellseboss.topor` |
| bundleVersion | `1.5.0` (or the `TOPOR_VERSION` override) |
| bundleVersionCode | derived: `MAJOR*1_000_000 + MINOR*1_000 + PATCH` → `1005000` for `1.5.0` |
| Scripting backend | IL2CPP |
| Target architecture | ARM64 only |
| minSdkVersion | 26 |
| Minify release (R8) | on |
| Build scenes | SplashScreen, MainMenu, SelectorLevels, Base, LevelDay, LevelNight (in that order) |

The version assertions split in two: the *effective* name/code must match what was derived for this
run, and — when `TOPOR_VERSION` is **not** set — the committed `ProjectSettings.asset` must still be
`1.5.0` / `1005000`. That is the drift gate; pass `TOPOR_VERSION` to release a different version without
editing the project.

The six scenes are committed in `ProjectSettings/EditorBuildSettings.asset`, enabled, with their own
`guid:` values. Index matters at runtime: `SelectorLevels` loads the level by **build index**, and the
shared level config (`Assets/SO/Game/Levels/LevelConfig/LevelConfigSO.asset`, field `levelIndex`)
points at index `3` — `Base`. If you ever insert a scene, re-check `levelIndex`, otherwise the level
button silently loads the wrong scene.

`Assets/link.xml` preserves only the `Topor.Audio` types (domain, infra, bootstrap). It is not a
blanket preserve: Medium stripping still applies to the rest of the game. Do not turn it into an
assembly-wide allow-list to "fix" a missing-script warning — fix the missing reference and confirm
with the smoke run.

## 5. Verify the artifact

```bash
aapt2 dump badging Builds/topor-release.apk | head -3
apksigner verify --print-certs Builds/topor-release.apk
unzip -l Builds/topor-release.apk | grep -Ei 'libfmod|libfmodstudio|googlemobileads'
```

Expected: `package: name='com.bellseboss.topor' versionCode='1005000' versionName='1.5.0'`, the
**upload** certificate (the one in `E:/Bellseboss/Keystores/Topor/topor.keystore`, never the Unity
debug key), and an empty native-lib grep. `aapt2` also reports `native-code: 'arm64-v8a'` only.

When the APK/AAB reaches Play, Google re-signs it with the app signing key; the certificate users
see in the store is **not** the upload certificate above. That is expected with Play App Signing ON.

Then install and walk the menu path — Splash → MainMenu → SelectorLevels → Base — with
`adb logcat -s Unity`. The pass criteria are in `docs/SMOKE-TEST.md`: no missing-scene, no
missing-script, no "type not found" line, audio audible through the sliders, and `Base` reachable
from the level button.

## 6. Troubleshooting

| Symptom | Cause |
|---|---|
| `Missing environment variable TOPOR_*` | The variable is not exported in the shell that launched Unity |
| `no keystore exists there` | `TOPOR_KEYSTORE_PATH` typo or a relative path resolved against the wrong directory |
| `is not MAJOR.MINOR.PATCH` | `bundleVersion` (or `TOPOR_VERSION`) is not three numeric parts; fix the name, do not bypass the derivation |
| `minor or patch > 999` | The version name would collide under the `MAJOR*1e6 + MINOR*1e3 + PATCH` scheme |
| `Play rejects the upload: version code already used` | The derived code is not greater than the published one; bump the version name |
| `Android Build Support is not installed` | Prerequisite 1 |
| `Pre-build assertions failed` | The listed settings drifted from the table in section 4; fix the project settings, do not relax the assert |
| `AudioCatalog not found in a Resources folder` in `build-android.log` or logcat | Prerequisite 3 — the manual audio setup step did not run or was not committed |
| `SECRET LEAK` | A password reached `ProjectSettings/*.asset`; clean it out and rotate the credential |
