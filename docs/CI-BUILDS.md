# CI build matrix

Three manual workflows, one per destination. The AAB is the only one that touches the
repository's **Releases** page; the other two only push to itch.io.

| Workflow | Trigger | Artifact | Lands in | Secrets / vars |
|---|---|---|---|---|
| `release-playstore.yml` — **Release PlayStore (Signed AAB)** | `workflow_dispatch` (`version`, `bump`), **`main` only** | `Topor-<version>.aab`, signed with the upload key | **GitHub Release** `v<version>` (asset attached). Play Console upload stays manual. | `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`, `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS` |
| `build-webgl-itch.yml` — **Build WebGL (itch.io)** | `workflow_dispatch` (`version`, `channel`) | `build/WebGL` (directory, not a zip) | **itch.io**, channel **`html5`** (override with the `channel` input, e.g. `dev`) | `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`, `BUTLER_CREDENTIALS` + vars `ITCH_USER`, `ITCH_GAME` |
| `build-android-apk.yml` — **Build Android APK (itch.io)** | `workflow_dispatch` (`version`) | `Topor-<version>.apk`, signed with the upload key | **itch.io**, channel **`android`**. Run artifact `android-apk` (1 day) is a butler-outage fallback only — it is **not** a release and never appears on the Releases page. | `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`, `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS`, `BUTLER_CREDENTIALS` + vars `ITCH_USER`, `ITCH_GAME` |

All three pin the same editor: `UNITY_VERSION: 6000.5.1f1` and
`UNITY_IMAGE: unityci/editor:ubuntu-6000.5.1f1-<target>-3`, and all three refuse to run when
`ProjectSettings/ProjectVersion.txt` disagrees with the pin.

## Which one do I run?

- **Trying something in a browser** → `Build WebGL (itch.io)`. Push to `channel: dev` while
  iterating so the public `html5` channel keeps serving a known-good build.
- **Trying something on a phone** → `Build Android APK (itch.io)`. Install from the itch page
  (channel `android`) or, if butler is down, from the run's `android-apk` artifact.
- **Shipping** → `Release PlayStore (Signed AAB)`, then upload the AAB to Play by hand.

**First push to `html5`:** if the page's current HTML5 build was uploaded from the web UI, butler
creates a new channel instead of replacing it. After the first push: Edit game → delete the old
HTML5 upload, tick **"This file will be played in the browser"** on the new one, and set the page to
**Kind = HTML**. The `html5` channel name alone does not make a build playable.

`version` is optional on both test workflows. When omitted they read
`PlayerSettings.bundleVersion` from the checked-out ref (`1.5.0` today). `workflow_dispatch`
inputs cannot have a computed default, so the fallback lives in the `validate` job.

## itch.io channels and the butler key

`ITCH_USER` / `ITCH_GAME` are **repository variables** (Settings → Secrets and variables →
Actions → Variables), not secrets — the slug is public. They are the `<user>/<game>` half of
`butler push <path> <user>/<game>:<channel>`. The game must already exist on itch.io.

`BUTLER_CREDENTIALS` is a **secret** shared by both itch workflows (it holds the itch.io API key; butler reads it through the `BUTLER_API_KEY` environment variable):

```bash
butler login            # locally, once
butler status           # prints the stored key
```

or generate one at **itch.io → Settings → API keys → New API key** (upload scope). Then:

```bash
gh secret set BUTLER_CREDENTIALS --repo Bellseboss-Studio/Topor
```

Butler exits non-zero on a bad key, so a rotated key fails the workflow instead of shipping a
stale build. `butler push` creates the channel on first use — no manual channel setup needed.
Pushing a **directory** is what itch wants for HTML5; pushing a **single `.apk` file** is what
itch wants for Android. Neither is a zip: butler compresses on upload itself.

## WebGL and decompression fallback

itch.io serves files without the `Content-Encoding` headers Unity's loader expects, so a WebGL
build that relies on server-side gzip/brotli compression can hang on the loading bar. The usual
fix is Player Settings → WebGL → **Decompression Fallback** ON.

**Current state: OFF.** `ProjectSettings/ProjectSettings.asset` has
`webGLDecompressionFallback: 0` and `webGLCompressionFormat: 0` (disabled). The workflow does
**not** change PlayerSettings from CI — that would be an unreviewed project change — it only
prints a `::warning::` with the current value so the cause is visible in the run log. If the
itch build stalls, flip it once locally, commit `ProjectSettings.asset`, and re-run.

## APK vs AAB

Both use the same upload keystore, deliberately: an APK signed with a different key cannot be
installed over an install that came from Play, and testers would have to uninstall first. The
APK carries the same `versionCode` scale as the AAB (`MAJOR*1000000 + MINOR*1000 + PATCH`).
Unlike the AAB workflow, a `versionCode` below the committed `AndroidBundleVersionCode` is only a
**warning** here: a test APK from a branch whose settings were not bumped yet is legitimate, but
Android will refuse to install it over a higher one.

## Artifact retention

Run artifacts are short-lived by design: 1 day for `webgl-build` and `android-apk`. The
`delete_old_artifacts.yml` workflow sweeps anything older than 14 days daily at 01:00 UTC and
skips tags, so release assets are never touched.
