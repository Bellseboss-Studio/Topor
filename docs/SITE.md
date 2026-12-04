# Game site

The public site for **Topor — Frenesí en la Granja** lives in `web/` and is published straight to
GitHub Pages by `.github/workflows/static.yml`. No framework, no build step, no CDN: the files in
`web/` are the site.

**Last updated:** 2026-12-04

That date is the single source of truth. It is repeated as `<time datetime="2026-12-04">` in
`web/PrivacyPolicyForTOPOR.html` and `web/TermsOfUse.html`, and `check_site.sh` fails when the three
values disagree. Change all three in one commit, or none.

## What ships

| Path | Served at | Purpose |
|---|---|---|
| `web/index.html` | `https://bellseboss-studio.github.io/Topor/` | Spanish landing page, the only store CTA |
| `web/PrivacyPolicyForTOPOR.html` | `…/Topor/PrivacyPolicyForTOPOR.html` | Privacy policy (URL kept from the Play listing) |
| `web/TermsOfUse.html` | `…/Topor/TermsOfUse.html` | Terms of use |
| `web/404.html` | any miss under `…/Topor/` | Spanish 404 |
| `web/assets/site.css` | — | the only stylesheet, shared by all four pages |
| `web/assets/img/*.webp` | — | cropped game art, never upscaled |

`web/.nojekyll` is intentionally absent: Pages serves the uploaded artifact directly and does not run
Jekyll, so the marker is a no-op for artifact deploys. Re-add it only if the deploy ever switches back
to branch mode.

`static.yml` uploads `path: 'web'`, so **the artifact root is the URL root**. Everything outside
`web/` — `Assets/`, `Builds/`, `Library/`, `docs/`, the Unity plumbing — stops being published.

## URL contract

| URL | Repo path | Who depends on it |
|---|---|---|
| `…/Topor/` | `web/index.html` | humans, the itch link-out |
| `…/Topor/PrivacyPolicyForTOPOR.html` | `web/PrivacyPolicyForTOPOR.html` | **Google Play Console listing** — never change the path |
| `…/Topor/TermsOfUse.html` | `web/TermsOfUse.html` | linked from every footer |
| anything else under `…/Topor/` | `web/404.html` | new |

Internal links are **relative** so forks and `file://` work. An absolute `/Topor/…` link is allowed on
**any** page: a link to the site's own file is correct at any depth, and `check_site.sh` maps it back
into `web/`. `404.html` uses them because a miss is served at an arbitrary depth.

## Store URL — one occurrence

The itch page is `https://peryloth.itch.io/topor`. It is written **exactly once** in the whole
published tree, in `web/index.html`, and `check_site.sh` asserts the count case-insensitively (so a
second `ITCH.IO` link cannot hide) plus the exact string. If the game moves, change that one line and
nothing else. No legal page may name the store, because a second occurrence breaks the check.

## Publishing

```bash
bash .github/workflows/scripts/check_site.sh   # must exit 0 before you push
```

The checker is **not** wired into `static.yml` on purpose: it gates the commit, not the deploy, so a
false positive can never leave the site stuck on an old build. Run it by hand before every push that
touches `web/`.

The deploy workflow publishes `main` on every push. `web/` intentionally contains no JavaScript, no
cookies and no third-party requests, so the policy and terms stay true.

### Rolling back

```bash
git revert <deploy-sha>   # one commit, one Pages run, back to the previous site
```

Zip downloads of the built game are not part of this site; they live on the store.

## Regenerating the art

The published WebP files are derived from the sprite sources; the originals stay unpublished.
Pipeline (Pillow): crop to the alpha bounding box, premultiplied LANCZOS downscale, WebP quality 82,
**abort on any upscale**, per-asset size caps.

| Output | Source | Cap |
|---|---|---|
| `jossie-320.webp`, `jossie-640.webp` | `Assets/Sprites/V2/UI/UI_IN_GAME/Sprites Jossie/Jossie01.png` | 32 KB / 90 KB |
| `mole.webp` | `Assets/Sprites/V2/Topo/NormalTopo/ArribaV2/final-0013.png` | 20 KB |
| `tomate.webp` | `Assets/Sprites/Production/Fruits/Tomate/final-0001.png` | 25 KB |
| `bellseboss.webp` | `Assets/Sprites/Logos/Logo.png` | 20 KB |

`check_site.sh` enforces the 300 KB budget for the whole tree, not the per-file caps.

## Verification

Local, before committing:

```bash
bash .github/workflows/scripts/check_site.sh          # refs, banned strings, date, size, one <h1>
cd web && python -m http.server 8080                  # then:
curl -s -o /dev/null -w '%{http_code}\n' http://localhost:8080/PrivacyPolicyForTOPOR.html
```

Every `href`, `src` and `srcset` candidate is resolved against `web/`; a relative reference may not
climb out with `..`, an absolute `/Topor/…` is allowed on any page, and `srcset` may never use one.
Attributes are read with `python3`'s `html.parser`, so both quote styles and uppercase tags count;
`python3` must be on `PATH`.

After the commit is pushed and Pages redeploys (replaces `/Topor/` with the real mount):

```bash
for u in "" PrivacyPolicyForTOPOR.html TermsOfUse.html; do
  curl -s -o /dev/null -w '%{http_code} ' "https://bellseboss-studio.github.io/Topor/$u"
done
curl -s https://bellseboss-studio.github.io/Topor/PrivacyPolicyForTOPOR.html | grep -o '<time datetime="[^"]*"'
```

Expect `200 200 200` and `datetime="2026-12-04"`. A miss must render the Spanish 404.

## Facts the legal pages rely on

Changing any of these means editing the policy in the same commit.

| Claim | Evidence |
|---|---|
| Offline single player | the game runs from local assets; nothing in `Assets/Scripts/` performs network I/O |
| One Android permission, `INTERNET` | `unzip -p Builds/430.aab base/manifest/AndroidManifest.xml \| tr -c '[:print:]' '\n' \| grep permission` → only `android.permission.INTERNET` (plus AndroidX's internal `DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION`, which is signature-level and not user-facing) |
| Only the audio volume is stored | `grep -rn PlayerPrefs Assets` → `UnityAudioService.cs` only |
| No analytics is sent at runtime | `Packages/manifest.json` ships Unity's standard module manifest, `com.unity.modules.unityanalytics` included, but no analytics API is initialised: `ProjectSettings/ProjectSettings.asset` has an empty `cloudProjectId` and `cloudServicesEnabled: {}`, and no `.cs` file under `Assets/` mentions Analytics, UnityServices or any HTTP client. |
| Site sets no cookies / runs no scripts | `grep -rIil '<script' web/` → empty |

**Residual risk:** the live claim rests on *no analytics initialised*, not on *no analytics module declared*. If a future package or a `UnityServices` call starts sending data, the policy sentence changes in the same commit.

The words used by the removed integrations are banned from `web/` by the checker. Naming them would
force the policy to narrate history a player does not need; the policy describes only what ships.

## Human decisions still open

- **Legal entity and jurisdiction.** The terms deliberately name no company, address or jurisdiction;
  they say the applicable law is provided on request by email. Fill the gap only when a human
  supplies the real data. Tracked by spec T3.
- **Store URL stability.** `https://peryloth.itch.io/topor` was verified by hand; the checker asserts
  it is written once, not that it resolves.
