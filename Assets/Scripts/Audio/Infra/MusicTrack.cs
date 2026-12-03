using Topor.Audio.Domain;
using UnityEngine;
using UnityEngine.Audio;

namespace Topor.Audio.Infra
{
    /// <summary>
    /// One music "track": a synchronized group of looping stem AudioSources. All stems start at the
    /// same dsp time so bar lines stay aligned. Per-stem gain (layer) is applied on top of the
    /// authored base gain; the service supplies the bus factor when no mixer group is available.
    /// </summary>
    internal sealed class MusicTrack
    {
        public readonly AudioSource[] Sources;
        public readonly float[] ClipBaseGain;
        public readonly string[] LayerIds;
        public readonly float[] LayerGain;

        public double OriginDsp;
        public float TrackGain = 1f;

        public MusicTrack(AudioCatalogEntry entry, Transform parent, AudioMixerGroup output, double originDsp)
        {
            OriginDsp = originDsp;
            int n = entry.clips != null ? entry.clips.Length : 0;
            Sources = new AudioSource[n];
            ClipBaseGain = new float[n];
            LayerIds = new string[n];
            LayerGain = new float[n];

            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("Music " + entry.id + " " + i);
                go.transform.SetParent(parent, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = true;
                src.spatialBlend = 0f;
                src.outputAudioMixerGroup = output;
                src.clip = entry.clips[i];
                src.volume = 0f;
                Sources[i] = src;

                float db = (entry.clipBaseDb != null && i < entry.clipBaseDb.Length) ? entry.clipBaseDb[i] : 0f;
                ClipBaseGain[i] = VolumeMath.DbToLinear(db);
                LayerIds[i] = (entry.layerIds != null && i < entry.layerIds.Length) ? entry.layerIds[i] : string.Empty;
                LayerGain[i] = 1f;
            }
        }

        public void Schedule(double dspTime)
        {
            for (int i = 0; i < Sources.Length; i++)
            {
                if (Sources[i].clip != null) Sources[i].PlayScheduled(dspTime);
            }
        }

        public void Apply(float busFactor)
        {
            for (int i = 0; i < Sources.Length; i++)
            {
                if (Sources[i] == null) continue;
                float gain = TrackGain * LayerGain[i] * ClipBaseGain[i] * busFactor;
                Sources[i].volume = gain < 0f ? 0f : (gain > 1f ? 1f : gain);
            }
        }

        public void Destroy()
        {
            for (int i = 0; i < Sources.Length; i++)
            {
                if (Sources[i] != null) Object.Destroy(Sources[i].gameObject);
            }
        }
    }
}
