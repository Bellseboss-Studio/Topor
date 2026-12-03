# Audio setup (android-release-resign — S3)

S3 replaces FMOD with a first-class **Topor.Audio** feature module, but the Editor could not be
driven during the apply phase (a `Unity.exe` instance holds the Library lock; batchmode is
forbidden here). Everything committed is **valid by construction**; the two Editor operations that
need Unity are scripted and run exactly once, manually.

FMOD is intentionally **still present** through S3. It is removed in S5 only after the gate in
`Assets/Audio/audio-inventory.md` passes.

## The single required manual step

1. **Close Unity** (so the Editor can reimport the new assets and release the Library lock).
2. Reopen the project and wait for the import to finish.
3. Run **`Topor/Setup/Audio Import Settings`** — applies per-folder import settings and wires the
   catalog clips from `Assets/Audio/audio-inventory.json`.
4. Run **`Topor/Setup/Build Audio Mixer`** — creates `Assets/Audio/Resources/ToporMixer.mixer` with
   `Master <- Music / SFX / UI`, exposed parameters `MasterVolume / MusicVolume / SfxVolume /
   UiVolume`, and the `CinematicDuck` snapshot (Music −8 dB).
5. Commit the generated `ToporMixer.mixer`, its `.meta`, the updated `AudioCatalog.asset`, and the
   generated `.wav.meta` files.

From this point `Resources.Load<AudioMixer>("ToporMixer")` resolves at boot and the
per-source volume fallback is no longer used.

> The mixer graph is created through Unity's internal `AudioMixerController` (there is no public
> API). If a future Unity renames those internals, the menu item logs the exact manual fallback and
> you finish the graph in **Window > Audio > Audio Mixer** — still the same single manual step.

## What the import step does

| Folder | Load type | Compression | Preload | Load in background | Note |
|---|---|---|---|---|---|
| `Clips/Music` | DecompressOnLoad | PCM | yes | no | Stems must be sample-accurate for `PlayScheduled` sync (D1). |
| `Clips/Ambience` | Streaming | Vorbis 0.7 | no | yes | Long beds, memory-light. |
| `Clips/Sfx` | DecompressOnLoad | Vorbis 0.8 | no | no | One-shots. |
| `Clips/Ui` | DecompressOnLoad | Vorbis 0.8 | no | no | One-shots. |

Looping is **not** an import setting. The service sets `AudioSource.loop = true` for music and
ambience, and uses `PlayOneShot` (never looping) for SFX/UI.

## What the catalog step does

`AudioCatalog` entries are authored with ids/bus/loop and empty clip arrays. The import menu item
reads `Assets/Audio/audio-inventory.json` (the machine-readable companion of the inventory) and
assigns `clips`, `clipBaseDb` and `layerIds` per id, preserving the inventory order. Ids are kept in
sync with `Topor.Audio.Domain.AudioInventoryIds` by an EditMode test.

## Paths

- Clips: `Assets/Audio/Clips/{Music,Ambience,Sfx,Ui}/<id>/<file>.wav` (26 files, referenced only).
- Catalog: `Assets/Audio/Resources/AudioCatalog.asset` (Resources so the bootstrap can load it
  without scene wiring during S3).
- Mixer: `Assets/Audio/Resources/ToporMixer.mixer` (Resources, same reason).
- Inventory (contract): `Assets/Audio/audio-inventory.md` + `Assets/Audio/audio-inventory.json`.

> The design file map lists `Assets/Audio/AudioCatalog.asset` and `Assets/Audio/ToporAudio.mixer`.
> They were moved under `Assets/Audio/Resources/` so `AudioBootstrap` can resolve them with
> `Resources.Load` before S4/S6 scene wiring exists.

## Volume mapping

`VolumeMath.LinearToDb` is `20 * log10(clamp(v, 1e-4, 1))` clamped to `[-80, 0]`; `v == 0 -> -80`.
This is the resolved decision **"Resolved volume mapping conflict: 20log10, not squared"**:
0.5 → −6.02 dB, not −12.04 dB.

## Runtime behaviour before the manual step

`AudioBootstrap` runs `RuntimeInitializeOnLoadMethod` before the first scene. If the catalog is
absent it logs a warning and registers nothing. If the catalog exists but the mixer does not,
`UnityAudioService` uses per-source volume and logs once. Missing ids/clips are logged no-ops, never
exceptions. This keeps the project playable before `ToporMixer.mixer` exists.

## Deferred / unverified

- EditMode tests (`VolumeMath`, inventory/catalog equality) compile now and first run during the
  manual step. They cannot execute without Unity.
- `PlayScheduled` + `loop = true` stem seam and audible output are proven on device in S6, not here.
- The three FMOD C# call sites (`InitializeFMODSettings`, `SettingsVolumeController`,
  `UIController`) and the 19 serialized emitters are migrated in **S4**, not S3.
- Ambience layering is flattened to the first clip in S3 (the inventory JSON keeps every clip and
  its authored base dB); full bed layering can be added when S4 wires the menu/level scenes.
