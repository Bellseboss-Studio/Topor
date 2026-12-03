using System;
using System.Collections.Generic;
using Topor.Audio.Domain;
using UnityEngine;

namespace Topor.Audio.Infra
{
    /// <summary>One catalog row: an id, its bus, and the clip variations that back it.</summary>
    [Serializable]
    public sealed class AudioCatalogEntry
    {
        public string id;
        public AudioBus bus;
        public bool loop;
        public float baseVolumeDb;
        public AudioClip[] clips = Array.Empty<AudioClip>();
        /// <summary>Per-clip base gain in dB, parallel to <see cref="clips"/>. Empty means 0 dB.</summary>
        public float[] clipBaseDb = Array.Empty<float>();
        /// <summary>Optional stem layer name per clip (music). Parallel to <see cref="clips"/>.</summary>
        public string[] layerIds = Array.Empty<string>();
    }

    /// <summary>
    /// Authorable clip catalog. Resolves id -> clip. Null/empty clips are a logged no-op,
    /// never an exception, so the game runs before the Editor populate step has assigned clips.
    /// </summary>
    [CreateAssetMenu(menuName = "Topor/Audio Catalog", fileName = "AudioCatalog")]
    public sealed class AudioCatalog : ScriptableObject
    {
        [SerializeField] private List<AudioCatalogEntry> entries = new List<AudioCatalogEntry>();

        public IReadOnlyList<AudioCatalogEntry> Entries => entries;

        public AudioCatalogEntry Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < entries.Count; i++)
            {
                AudioCatalogEntry e = entries[i];
                if (e != null && e.id == id) return e;
            }
            return null;
        }
    }
}
