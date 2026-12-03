using UnityEngine;
using UnityEngine.Audio;

namespace Topor.Audio.Infra
{
    /// <summary>
    /// Fixed pool of AudioSources created at boot. Round-robin selection plus PlayOneShot keeps
    /// repeated one-shots polyphonic (they mix on the same source and never truncate a neighbour).
    /// Never allocates at runtime.
    /// </summary>
    public sealed class AudioSourcePool
    {
        private readonly AudioSource[] _sources;
        private PoolCursor _cursor;

        public int Count => _sources.Length;

        public AudioSourcePool(Transform parent, string name, int count, AudioMixerGroup output)
        {
            _sources = new AudioSource[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject(name + " " + i);
                go.transform.SetParent(parent, false);
                var source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0f;
                source.outputAudioMixerGroup = output;
                _sources[i] = source;
            }
        }

        public AudioSource Next()
        {
            int index = _cursor.Next(_sources.Length);
            return index < 0 ? null : _sources[index];
        }
    }
}
