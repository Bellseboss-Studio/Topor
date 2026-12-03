# CI release — Android (signed AAB)

The release pipeline is `.github/workflows/release-playstore.yml`. It builds the signed AAB on
GitHub's runners (no local Android Build Support needed), uploads it to Play, and publishes a
GitHub release carrying the same artifact.

This is the CI counterpart of the local path in [`RELEASE-SIGNING.md`](RELEASE-SIGNING.md). The
local path still works and is what you use for a fast smoke build; CI is the path that produces
store artifacts.

## 1. Cutting a release

Trigger manually from **Actions → Release PlayStore (Signed AAB) → Run workflow**, on `main`.

| Input | Use |
|---|---|
| `version` | Explicit `X.Y.Z`. Takes precedence over `bump`. Use it for the first CI release and for any release that must not follow the tag line. |
| `bump` | `patch` / `minor` / `major`, applied to the newest **lowercase** `vX.Y.Z` tag by creation date. Ignored when `version` is set. |

The current release line is **`1.5.0` / versionCode `1005000`**. Because the repository's only
existing tag is `V1.0.0` (uppercase, from before this pipeline), a `bump` run today would compute
`v0.0.1` — so the first run **must** pass `version: 1.5.0`. That run creates the `v1.5.0` tag and
every later bump is relative to it.

The job refuses to continue when the computed versionCode is lower than the
`AndroidBundleVersionCode` committed in `ProjectSettings/ProjectSettings.asset`. That guard exists
exactly to stop the `V1.0.0` tag from producing a release Play would reject (or, worse, a listing
that appears to go backwards). If it fires, pass an explicit `version`.

## 2. What each job does

| Job | What it does | Fails when |
|---|---|---|
| `validate` | Rejects any ref but `main`; fails when the pinned editor version differs from `ProjectVersion.txt`; computes `tag`, `version`, `versionCode` (`MAJOR*1000000 + MINOR*1000 + PATCH`); checks the versionCode is not behind the committed baseline; checks tag idempotency (a re-run is only allowed when a *draft* release already points at this commit). | Not `main`; editor version drift; malformed explicit version; versionCode regression; tag exists without a matching draft release. |
| `build-android` | Frees disk, runs `game-ci/unity-builder` (`Android`, `androidAppBundle`, keystore from secrets), normalises the output to `release/Topor-<version>.aab`, uploads it as the `android-aab` artifact (1 day retention). | No `.aab` produced; Unity licence or keystore rejected; timeout after 120 min. |
| `upload-play` | Sends the AAB to Play with the service account. Defaults to `track: beta` with `changesNotSentForReview: true`, so the artifact lands in Console and a human decides on promotion. | Service account lacks access to `com.Bellseboss.Topor`; versionCode already used on Play; Play API rejection. |
| `publish` | Creates the GitHub release named `Topor <tag>` and attaches the same AAB. Only runs after the Play upload succeeds, so the release marker never exists for an artifact Play refused. | Release already published for that tag (see the idempotency note below). |

`androidExportType: androidAppBundle` is intentional: Play App Signing is ON, so Google re-signs
the AAB with the app signing key. The keystore in secrets is the **upload key** only.

The Unity editor image is pinned in the workflow's top-level `env` (`UNITY_VERSION` /
`UNITY_IMAGE`). It must match `ProjectSettings/ProjectVersion.txt`; if the project is upgraded,
change both lines in the same commit. If the `unityci/editor:ubuntu-<version>-android-3` tag does
not exist yet, the build fails at image pull — check with
`docker manifest inspect unityci/editor:ubuntu-<version>-android-3` before assuming it does.

## 3. Required secrets

Repo → **Settings → Secrets and variables → Actions → New repository secret**. Values never belong
in the repository, in this file, or in a commit message.

| Secret | What it is | Where it goes |
|---|---|---|
| `UNITY_LICENSE` | Contents of the Unity licence file (`.ulf`) for the account that owns the editor seat | `game-ci/unity-builder` → `UNITY_LICENSE` env |
| `UNITY_EMAIL` | Unity account email | `game-ci/unity-builder` → `UNITY_EMAIL` env |
| `UNITY_PASSWORD` | Unity account password | `game-ci/unity-builder` → `UNITY_PASSWORD` env |
| `ANDROID_KEYSTORE_BASE64` | The **upload** keystore (`topor.keystore`) encoded with `base64 -w0 topor.keystore` | Materialised as `.github/release.keystore` inside the runner |
| `ANDROID_KEYSTORE_PASS` | Password of that keystore | `androidKeystorePass` |
| `ANDROID_KEYALIAS_NAME` | Key alias inside the keystore | `androidKeyaliasName` |
| `ANDROID_KEYALIAS_PASS` | Password of that alias | `androidKeyaliasPass` |
| `GOOGLE_PLAY_SERVICE_ACCOUNT_JSON` | Play Console service-account JSON with release access to `com.Bellseboss.Topor` | `r0adkll/upload-google-play` → `serviceAccountJsonPlainText` |

If the Unity licence expires or the seat moves, `UNITY_LICENSE` must be regenerated — `UNITY_EMAIL`
and `UNITY_PASSWORD` alone are not enough for the builder.

## 4. Notes and known divergences

- **Unity editor version must match the workflow pin.** `validate` compares the workflow's
  `UNITY_VERSION` with `m_EditorVersion` in `ProjectSettings/ProjectVersion.txt` and fails on a
  mismatch, because Unity batchmode silently upgrades an older project and the resulting AAB would
  not correspond to the committed project. If the project declares a different editor than
  `6000.5.1f1`, change `UNITY_VERSION` **and** `UNITY_IMAGE` in the same commit (or commit the
  editor upgrade to `ProjectVersion.txt` first).
- **Unity image availability is UNVERIFIED.** `unityci/editor:ubuntu-6000.5.1f1-android-3` must
  exist on Docker Hub before the first run; game-ci has no fallback. Check it with
  `docker manifest inspect unityci/editor:ubuntu-6000.5.1f1-android-3`.
- **Two version sources.** CI derives the version from the tag/input and passes it to the builder;
  the local build derives it from `PlayerSettings.bundleVersion` (`BuildAndroid.ComputeVersionCode`).
  Both use the same `MAJOR*1000000 + MINOR*1000 + PATCH` scale — do not diverge from it.
- **The CI build does not run `BuildAndroid`'s assertions** (scene order, IL2CPP, ARM64, minSdk 26,
  R8, package id, secret-leak scan). It builds whatever `ProjectSettings.asset` says at that commit.
  Run the local `-validateOnly` pre-flight when those settings change.
- **Retired workflow.** `.github/workflows/Android_Production_Playstore.yml` (Unity 2022.3 and a
  stale `packageName` input) was deleted in favour of this one. It had no remaining references.
- **Re-running a finished release.** The idempotency pre-check accepts a re-run only while a draft
  release for the tag points at the same commit. Once `publish` has created the released tag, a
  re-run aborts instead of clobbering it — bump the version to release again.
