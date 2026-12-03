# Release smoke test — Android

Authoritative gate for the `android-release-resign` change. Everything else in the release
pipeline is static or scripted; this run is what proves the APK is playable and that stripping did
not eat a type.

## Play Console pre-upload checklist

The app (`com.Bellseboss.Topor`) is already published; this is an **update**. Play Console keeps the
upload blocked until both declarations are answered, so do them first:

- [ ] **Advertising ID declaration** — complete it and answer that the app does **not** use an
      advertising ID. AdMob was removed: there is no ads SDK and no advertising identifier in the
      build (`unzip -l … | grep -i googlemobileads` must be empty).
- [ ] **EU trader-status declaration** — complete it (DSA requirement; the listing stays limited
      until it is answered).
- [ ] **Confirm the next versionCode is strictly greater than the published one.** The APK/AAB must
      carry a code above the one already live — `1005000` for `1.5.0` (`aapt2 dump badging` shows it;
      formula in `docs/RELEASE-SIGNING.md` §0). A lower value blocks every existing user's update.

**Status: the procedure is committed, the run is pending.** Android Build Support is not installed
for Unity 6000.5.1f1, so no APK exists yet. See `docs/RELEASE-SIGNING.md` §1.

## 0. Preconditions

| Item | Check |
|---|---|
| APK | `Builds/topor-release.apk`, produced with the Release certificate (not the debug key) |
| Device | API 26+ (`minSdkVersion = 26`), ARM64 |
| Audio assets | `ToporMixer.mixer` + populated `AudioCatalog.asset` committed (`docs/AUDIO-SETUP.md`) |
| Logs | `adb logcat -c` before install, then capture with `adb logcat -s Unity:V` |

## 1. Static checks (before installing)

```bash
aapt2 dump badging Builds/topor-release.apk | grep -E "^(package|sdkVersion|native-code):"
apksigner verify --print-certs Builds/topor-release.apk
unzip -l Builds/topor-release.apk | grep -Ei 'libfmod|libfmodstudio|googlemobileads'
```

| Expectation | Fail means |
|---|---|
| `package: name='com.Bellseboss.Topor' versionCode='1005000' versionName='1.5.0'` | Identity drifted from `BuildAndroid.ApplyIdentity` / `ComputeVersionCode` |
| `native-code: 'arm64-v8a'` only | Target architectures drifted (ARMv7 or x86 still enabled) |
| `Signer #1 … DN: …` not the debug key | Signing fell back to debug; the env vars were not used |
| Empty lib/ad grep output | FMOD or AdMob residue is still being packaged |

## 2. Runtime checks

Install and follow the menu path without skipping a step:

```bash
adb install -r Builds/topor-release.apk
adb shell am start -n com.Bellseboss.Topor/com.unity3d.player.UnityPlayerActivity
```

| # | Step | Pass condition |
|---|---|---|
| 1 | Splash screen | Boots, no `NullReferenceException` in logcat |
| 2 | Splash → MainMenu | Menu renders; UI sounds on hover/click |
| 3 | MainMenu → SelectorLevels | Selector renders; music and ambience audible |
| 4 | Press the level button | **`Base` loads** — not `MainMenu` and not a black screen. This is the `levelIndex = 3` contract |
| 5 | Gameplay | Enemies spawn, hammer/vegetable SFX fire, no missing-script slot |
| 6 | Finish the level (end-game panel → continue) | `GameLoop.nextScene + 1` loads index 2 = `SelectorLevels`, not the level itself |
| 7 | Settings → SFX slider to 0, then 0.8 | Silent at 0, audible again at 0.8 (no stuck mute) |
| 8 | Music slider to 0 | Music fades out; SFX/UI keep playing (separate buses) |

## 3. Logcat gates

Grep the captured log for these — any hit is a failure:

```bash
adb logcat -d -s Unity:V > smoke.log
grep -Ei "missing script|missing scene|type not found|TypeLoadException|Could not load|Assembly-CSharp.*not found" smoke.log
grep -Ei "AudioCatalog not found|ToporMixer" smoke.log
```

| Line | Meaning |
|---|---|
| `missing script` / `TypeLoadException` / `type not found` | Stripping removed a type. Add the **specific** missing type to `Assets/link.xml`; do not widen the preserve to whole assemblies |
| `AudioCatalog not found in a Resources folder` | The manual audio setup step never ran (prerequisite 3 of the signing runbook) |
| `Audio mixer … not assigned` (single warning) | `ToporMixer.mixer` missing; the service fell back to per-source volume — a soft fail, but not shippable |

## 4. Record the result

Append a short block to the apply/verify artifact with: device model, Android version, APK size,
signature DN, the static-check output, the step table above with pass/fail, and the count of logcat
gate hits (target `0`).
