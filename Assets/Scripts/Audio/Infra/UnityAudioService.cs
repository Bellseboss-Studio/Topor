using System;
using System.Collections.Generic;
using Topor.Audio.Domain;
using UnityEngine;
using UnityEngine.Audio;

namespace Topor.Audio.Infra
{
    /// <summary>
    /// Unity-backed <see cref="IAudioService"/>. Fixed 8 SFX + 4 UI voice pools, PlayOneShot for
    /// polyphony, two-phase music crossfade implemented as synchronized stem tracks, and per-bus
    /// volume through an AudioMixer when one is assigned. Before ToporMixer.mixer exists the
    /// service falls back to per-source volume and logs once, so the project runs unmodified.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UnityAudioService : MonoBehaviour, IAudioService
    {
        public const int SfxVoices = 8;
        public const int UiVoices = 4;
        private const float LayerFadeSeconds = 0.25f;

        private static readonly string[] ParamNames = { "MasterVolume", "MusicVolume", "SfxVolume", "UiVolume" };
        private static readonly string[] PrefKeys = { "MasterVolume", "MusicVolume", "SfxVolume", "UiVolume" };

        private AudioCatalog _catalog;
        private AudioMixer _mixer;
        private AudioMixerGroup _musicGroup;
        private AudioMixerGroup _sfxGroup;
        private AudioMixerGroup _uiGroup;

        private AudioSourcePool _sfxPool;
        private AudioSourcePool _uiPool;
        private AudioSource _ambienceSource;

        private MusicTrack _currentMusic;
        private readonly float[] _linear = { 1f, 1f, 1f, 1f };
        private readonly Dictionary<string, int> _lastClip = new Dictionary<string, int>();
        private readonly List<TrackFade> _trackFades = new List<TrackFade>();
        private readonly List<LayerChange> _layerChanges = new List<LayerChange>();

        public bool IsInitialized { get; private set; }

        private sealed class TrackFade
        {
            public MusicTrack Track;
            public float From;
            public float To;
            public double Start;
            public float Duration;
            public bool DestroyAtEnd;
        }

        private sealed class LayerChange
        {
            public MusicTrack Track;
            public int Index;
            public float From;
            public float Target;
            public double Start;
            public float Duration;
        }

        public void Initialize(AudioCatalog catalog, AudioMixer mixer)
        {
            if (IsInitialized) return;
            _catalog = catalog;
            _mixer = mixer;

            ResolveGroups();
            _sfxPool = new AudioSourcePool(transform, "SfxVoice", SfxVoices, _sfxGroup);
            _uiPool = new AudioSourcePool(transform, "UiVoice", UiVoices, _uiGroup);
            CreateAmbienceSource();

            LoadVolumes();
            ApplyMixerVolumes();

            if (_mixer == null)
            {
                Debug.Log("[Topor.Audio] No AudioMixer assigned; using per-source volume fallback. " +
                          "Run Topor/Setup/Build Audio Mixer and reopen to enable the mixer.");
            }

            IsInitialized = true;
        }

        private void ResolveGroups()
        {
            if (_mixer == null) return;
            _musicGroup = FirstGroup("Music");
            _sfxGroup = FirstGroup("SFX") ?? FirstGroup("Sfx");
            _uiGroup = FirstGroup("UI") ?? FirstGroup("Ui");

            if (_musicGroup == null || _sfxGroup == null || _uiGroup == null)
            {
                Debug.LogWarning("[Topor.Audio] ToporMixer is missing one or more groups (Music/SFX/UI); " +
                                 "the affected bus uses the per-source volume fallback. Groups found: " +
                                 DescribeGroups() + " (mixer: " + _mixer.name + ").");
            }
        }

        private AudioMixerGroup FirstGroup(string name)
        {
            AudioMixerGroup[] groups = _mixer.FindMatchingGroups(name);
            if (groups != null && groups.Length > 0) return groups[0];

            // Prefix matching misses a group that was renamed; fall back to an exact,
            // case-insensitive scan so a rename degrades into a lookup, not a silent mute.
            AudioMixerGroup[] all = AllGroups();
            for (int i = 0; i < all.Length; i++)
            {
                AudioMixerGroup group = all[i];
                if (group != null && string.Equals(group.name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return group;
                }
            }

            return null;
        }

        private AudioMixerGroup[] AllGroups()
        {
            AudioMixerGroup[] all = _mixer.FindMatchingGroups(string.Empty);
            return all ?? new AudioMixerGroup[0];
        }

        private string DescribeGroups()
        {
            AudioMixerGroup[] all = AllGroups();
            if (all.Length == 0) return "(none)";

            string[] names = new string[all.Length];
            for (int i = 0; i < all.Length; i++)
            {
                names[i] = all[i] != null ? all[i].name : "null";
            }

            return string.Join(", ", names);
        }

        private AudioMixerGroup GroupFor(AudioBus bus)
        {
            switch (bus)
            {
                case AudioBus.Music: return _musicGroup;
                case AudioBus.Sfx: return _sfxGroup;
                case AudioBus.Ui: return _uiGroup;
                default: return null;
            }
        }

        private void CreateAmbienceSource()
        {
            var go = new GameObject("Ambience");
            go.transform.SetParent(transform, false);
            _ambienceSource = go.AddComponent<AudioSource>();
            _ambienceSource.playOnAwake = false;
            _ambienceSource.loop = true;
            _ambienceSource.spatialBlend = 0f;
            _ambienceSource.outputAudioMixerGroup = _sfxGroup;
        }

        private void LoadVolumes()
        {
            for (int i = 0; i < _linear.Length; i++)
            {
                _linear[i] = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefKeys[i], 1f));
            }
        }

        private void ApplyMixerVolumes()
        {
            if (_mixer == null) return;
            for (int i = 0; i < _linear.Length; i++)
            {
                _mixer.SetFloat(ParamNames[i], VolumeMath.LinearToDb(_linear[i]));
            }
        }

        // ---- volume -------------------------------------------------------

        public float GetVolume(AudioBus bus)
        {
            int i = (int)bus;
            return i >= 0 && i < _linear.Length ? _linear[i] : 1f;
        }

        public void SetVolume(AudioBus bus, float value01)
        {
            int i = (int)bus;
            if (i < 0 || i >= _linear.Length) return;

            _linear[i] = Mathf.Clamp01(value01);
            PlayerPrefs.SetFloat(PrefKeys[i], _linear[i]);

            if (_mixer != null)
            {
                _mixer.SetFloat(ParamNames[i], VolumeMath.LinearToDb(_linear[i]));
            }
            else
            {
                // No mixer: re-apply running loops so the change is audible immediately.
                if (_currentMusic != null) _currentMusic.Apply(SourceBusFactor(AudioBus.Music));
                if (_ambienceSource != null && _ambienceSource.isPlaying)
                {
                    _ambienceSource.volume = SourceBusFactor(AudioBus.Sfx);
                }
            }
        }

        /// <summary>True when the bus is handled by the mixer (source volume must exclude bus gain).</summary>
        private bool BusViaMixer(AudioBus bus)
        {
            if (_mixer == null) return false;
            if (bus == AudioBus.Master) return true;
            return GroupFor(bus) != null;
        }

        private float SourceBusFactor(AudioBus bus)
        {
            if (BusViaMixer(bus)) return 1f;
            return _linear[(int)bus] * _linear[(int)AudioBus.Master];
        }

        private float GainFor(AudioBus bus, float extra, float baseDb)
        {
            float g = Mathf.Clamp01(extra) * VolumeMath.DbToLinear(baseDb) * SourceBusFactor(bus);
            return g < 0f ? 0f : (g > 1f ? 1f : g);
        }

        // ---- one-shots ----------------------------------------------------

        public void PlaySfx(string soundId, float volume01 = 1f, float pitch = 1f)
        {
            PlayOneShot(soundId, _sfxPool, AudioBus.Sfx, volume01, pitch);
        }

        public void PlayUi(string soundId)
        {
            PlayOneShot(soundId, _uiPool, AudioBus.Ui, 1f, 1f);
        }

        private void PlayOneShot(string soundId, AudioSourcePool pool, AudioBus bus, float volume01, float pitch)
        {
            if (pool == null) return;

            AudioCatalogEntry entry = _catalog != null ? _catalog.Find(soundId) : null;
            if (entry == null)
            {
                Debug.LogWarning("[Topor.Audio] Id '" + soundId + "' not found in the audio catalog; no-op.");
                return;
            }
            if (entry.clips == null || entry.clips.Length == 0)
            {
                Debug.LogWarning("[Topor.Audio] Id '" + soundId + "' has no clip assigned yet; no-op.");
                return;
            }

            int index = PickClipIndex(entry);
            AudioClip clip = entry.clips[index];
            if (clip == null)
            {
                Debug.LogWarning("[Topor.Audio] Id '" + soundId + "' clip slot is empty; no-op.");
                return;
            }

            float baseDb = entry.clipBaseDb != null && index < entry.clipBaseDb.Length ? entry.clipBaseDb[index] : 0f;
            AudioSource source = pool.Next();
            if (source == null) return;

            source.pitch = Mathf.Clamp(pitch, 0.1f, 3f);
            source.volume = GainFor(bus, volume01, baseDb);
            source.PlayOneShot(clip);
        }

        private int PickClipIndex(AudioCatalogEntry entry)
        {
            int n = entry.clips.Length;
            if (n <= 1) return 0;

            _lastClip.TryGetValue(entry.id, out int last);
            int next = (last + 1) % n;
            _lastClip[entry.id] = next;
            return next;
        }

        // ---- music --------------------------------------------------------

        public void PlayMusic(string musicId, float fadeSeconds = 0.5f)
        {
            AudioCatalogEntry entry = _catalog != null ? _catalog.Find(musicId) : null;
            if (entry == null || entry.clips == null || entry.clips.Length == 0)
            {
                Debug.LogWarning("[Topor.Audio] Music id '" + musicId + "' has no clip; no-op.");
                return;
            }

            StopCurrentMusic(fadeSeconds);

            double startDsp = AudioSettings.dspTime + 0.1;
            var track = new MusicTrack(entry, transform, _musicGroup, startDsp);
            track.TrackGain = 0f;
            track.Apply(SourceBusFactor(AudioBus.Music));
            track.Schedule(startDsp);
            _currentMusic = track;
            BeginTrackFade(track, 0f, 1f, fadeSeconds, false);
        }

        public void StopMusic(float fadeSeconds = 0.5f)
        {
            StopCurrentMusic(fadeSeconds);
        }

        private void StopCurrentMusic(float fadeSeconds)
        {
            MusicTrack track = _currentMusic;
            if (track == null) return;
            _currentMusic = null;
            BeginTrackFade(track, track.TrackGain, 0f, fadeSeconds, true);
        }

        public void SetMusicLayer(string layerId, float volume01, bool quantizeToBar = true)
        {
            MusicTrack track = _currentMusic;
            if (track == null) return;

            double start = AudioSettings.dspTime;
            if (quantizeToBar) start = BarGrid.NextBarBoundary(track.OriginDsp, start);

            float target = Mathf.Clamp01(volume01);
            for (int i = 0; i < track.LayerIds.Length; i++)
            {
                if (track.LayerIds[i] != layerId) continue;
                RemoveLayerChanges(track, i);
                _layerChanges.Add(new LayerChange
                {
                    Track = track,
                    Index = i,
                    From = track.LayerGain[i],
                    Target = target,
                    Start = start,
                    Duration = LayerFadeSeconds
                });
            }
        }

        private void RemoveLayerChanges(MusicTrack track, int index)
        {
            for (int i = _layerChanges.Count - 1; i >= 0; i--)
            {
                LayerChange c = _layerChanges[i];
                if (c.Track == track && c.Index == index) _layerChanges.RemoveAt(i);
            }
        }

        private void BeginTrackFade(MusicTrack track, float from, float to, float duration, bool destroyAtEnd)
        {
            if (duration <= 0f)
            {
                track.TrackGain = to;
                track.Apply(SourceBusFactor(AudioBus.Music));
                if (destroyAtEnd) track.Destroy();
                return;
            }

            _trackFades.Add(new TrackFade
            {
                Track = track,
                From = from,
                To = to,
                Start = AudioSettings.dspTime,
                Duration = duration,
                DestroyAtEnd = destroyAtEnd
            });
        }

        // ---- ambience -----------------------------------------------------

        public void PlayAmbience(string ambienceId, float fadeSeconds = 1f)
        {
            AudioCatalogEntry entry = _catalog != null ? _catalog.Find(ambienceId) : null;
            if (entry == null || entry.clips == null || entry.clips.Length == 0 || entry.clips[0] == null)
            {
                Debug.LogWarning("[Topor.Audio] Ambience id '" + ambienceId + "' has no clip; no-op.");
                return;
            }

            _ambienceSource.clip = entry.clips[0];
            _ambienceSource.loop = true;
            _ambienceSource.volume = GainFor(AudioBus.Sfx, 1f, entry.baseVolumeDb);
            _ambienceSource.Play();
        }

        public void StopAmbience(float fadeSeconds = 1f)
        {
            if (_ambienceSource != null) _ambienceSource.Stop();
        }

        // ---- update -------------------------------------------------------

        private void Update()
        {
            double now = AudioSettings.dspTime;
            ProcessTrackFades(now);
            ProcessLayerChanges(now);
        }

        private void ProcessTrackFades(double now)
        {
            for (int i = _trackFades.Count - 1; i >= 0; i--)
            {
                TrackFade fade = _trackFades[i];
                float t = fade.Duration <= 0f ? 1f : (float)((now - fade.Start) / fade.Duration);
                t = t < 0f ? 0f : (t > 1f ? 1f : t);

                fade.Track.TrackGain = Mathf.Lerp(fade.From, fade.To, t);
                fade.Track.Apply(SourceBusFactor(AudioBus.Music));

                if (t >= 1f)
                {
                    _trackFades.RemoveAt(i);
                    if (fade.DestroyAtEnd)
                    {
                        RemoveLayerChangesFor(fade.Track);
                        fade.Track.Destroy();
                    }
                }
            }
        }

        private void RemoveLayerChangesFor(MusicTrack track)
        {
            for (int i = _layerChanges.Count - 1; i >= 0; i--)
            {
                if (_layerChanges[i].Track == track) _layerChanges.RemoveAt(i);
            }
        }

        private void ProcessLayerChanges(double now)
        {
            for (int i = _layerChanges.Count - 1; i >= 0; i--)
            {
                LayerChange change = _layerChanges[i];
                if (now < change.Start) continue;

                float t = change.Duration <= 0f ? 1f : (float)((now - change.Start) / change.Duration);
                t = t < 0f ? 0f : (t > 1f ? 1f : t);

                change.Track.LayerGain[change.Index] = Mathf.Lerp(change.From, change.Target, t);
                change.Track.Apply(SourceBusFactor(AudioBus.Music));

                if (t >= 1f) _layerChanges.RemoveAt(i);
            }
        }
    }
}
