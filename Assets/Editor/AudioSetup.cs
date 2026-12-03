#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Topor.Audio.Infra;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Topor.Audio.EditorTools
{
    /// <summary>
    /// Deterministic, idempotent audio setup. Unity cannot be driven in batch here, so this is run
    /// once from the Editor after reopening the project (see docs/AUDIO-SETUP.md):
    ///   Topor/Setup/Audio Import Settings   -> per-folder import settings + catalog clip wiring
    ///   Topor/Setup/Build Audio Mixer       -> Assets/Audio/Resources/ToporMixer.mixer
    /// The mixer graph is built through Unity's internal AudioMixerController (there is no public
    /// API); if a future Unity renames it the menu item logs the exact manual fallback.
    /// </summary>
    public static class AudioSetup
    {
        private const string ClipsRoot = "Assets/Audio/Clips";
        private const string CatalogPath = "Assets/Audio/Resources/AudioCatalog.asset";
        private const string MixerPath = "Assets/Audio/Resources/ToporMixer.mixer";
        private const string InventoryJsonPath = "Assets/Audio/audio-inventory.json";

        private static readonly string[] GroupNames = { "Music", "SFX", "UI" };
        private static readonly string[] ExposedNames = { "MasterVolume", "MusicVolume", "SfxVolume", "UiVolume" };

        [MenuItem("Topor/Setup/Audio Import Settings")]
        public static void SetupImportSettings()
        {
            ApplyImportSettings();
            PopulateCatalog();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Topor.Audio] Import settings applied and AudioCatalog clips wired from the inventory.");
        }

        [MenuItem("Topor/Setup/Build Audio Mixer")]
        public static void BuildAudioMixer()
        {
            BuildMixer();
        }

        /// <summary>Batchmode entry point: -executeMethod Topor.Audio.EditorTools.AudioSetup.BatchSetup</summary>
        public static void BatchSetup()
        {
            SetupImportSettings();
            BuildAudioMixer();
        }

        // ---- import settings ---------------------------------------------

        private static void ApplyImportSettings()
        {
            ApplyFolder("Music", ConfigureMusic);
            ApplyFolder("Ambience", ConfigureAmbience);
            ApplyFolder("Sfx", ConfigureSfx);
            ApplyFolder("Ui", ConfigureSfx);
        }

        /// <summary>
        /// AssetDatabase only accepts project-relative paths with forward slashes. The inventory
        /// JSON stores Windows-style "dest" values, so normalise them (and strip an absolute
        /// project prefix if one ever appears) before every load.
        /// </summary>
        private static string NormalizeAssetPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return path;

            string normalized = path.Replace('\\', '/').Trim();

            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            if (!string.IsNullOrEmpty(projectRoot))
            {
                projectRoot = projectRoot.Replace('\\', '/').TrimEnd('/');
                if (normalized.StartsWith(projectRoot + "/", StringComparison.OrdinalIgnoreCase))
                    normalized = normalized.Substring(projectRoot.Length + 1);
            }
            return normalized;
        }

        private static void ApplyFolder(string category, Action<AudioImporter> configure)
        {
            string dir = NormalizeAssetPath(Path.Combine(ClipsRoot, category));
            if (!Directory.Exists(dir)) return;

            foreach (string file in Directory.GetFiles(dir, "*.wav", SearchOption.AllDirectories))
            {
                string assetPath = NormalizeAssetPath(file);
                if (AssetImporter.GetAtPath(assetPath) is not AudioImporter importer) continue;
                configure(importer);
                importer.SaveAndReimport();
            }
        }

        private static void ConfigureMusic(AudioImporter importer)
        {
            // Stems must be sample-accurate for PlayScheduled sync: PCM, decompressed, preloaded.
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            settings.quality = 1f;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = false;
            importer.loadInBackground = false;
        }

        private static void ConfigureAmbience(AudioImporter importer)
        {
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.7f;
            settings.preloadAudioData = false;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = false;
            importer.loadInBackground = true;
        }

        private static void ConfigureSfx(AudioImporter importer)
        {
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.8f;
            settings.preloadAudioData = false;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = false;
            importer.loadInBackground = false;
        }

        // ---- catalog wiring ----------------------------------------------

        [Serializable]
        private sealed class InventoryDto { public InventoryEvent[] events; }

        [Serializable]
        private sealed class InventoryEvent { public string id; public InventoryClip[] clips; }

        [Serializable]
        private sealed class InventoryClip { public string fileName; public float baseDb; public string layer; public string dest; }

        private static void PopulateCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>(CatalogPath);
            if (catalog == null)
            {
                Debug.LogWarning("[Topor.Audio] Catalog asset missing at " + CatalogPath);
                return;
            }
            if (!File.Exists(InventoryJsonPath))
            {
                Debug.LogWarning("[Topor.Audio] Inventory JSON missing at " + InventoryJsonPath);
                return;
            }

            InventoryDto inventory = JsonUtility.FromJson<InventoryDto>(File.ReadAllText(InventoryJsonPath));
            if (inventory?.events == null) return;

            var byId = new Dictionary<string, InventoryEvent>();
            foreach (InventoryEvent e in inventory.events) byId[e.id] = e;

            foreach (AudioCatalogEntry entry in catalog.Entries)
            {
                if (entry == null) continue;
                if (!byId.TryGetValue(entry.id, out InventoryEvent evt) || evt.clips == null) continue;

                var clips = new List<AudioClip>();
                var db = new List<float>();
                var layers = new List<string>();
                foreach (InventoryClip c in evt.clips)
                {
                    string clipPath = NormalizeAssetPath(c.dest);
                    AudioClip clip = string.IsNullOrEmpty(clipPath)
                        ? null
                        : AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
                    if (clip == null)
                    {
                        Debug.LogError("[Topor.Audio] Inventory clip not found at '" + clipPath +
                                       "' (entry '" + entry.id + "'); the catalog slot is left empty.");
                    }
                    clips.Add(clip);
                    db.Add(c.baseDb);
                    layers.Add(c.layer ?? string.Empty);
                }
                entry.clips = clips.ToArray();
                entry.clipBaseDb = db.ToArray();
                entry.layerIds = layers.ToArray();
            }

            EditorUtility.SetDirty(catalog);
        }

        // ---- mixer graph (internal AudioMixerController via reflection) ---

        private static void BuildMixer()
        {
            if (AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath) != null)
            {
                Debug.Log("[Topor.Audio] Mixer already exists at " + MixerPath + "; nothing to do.");
                return;
            }

            string dir = Path.GetDirectoryName(MixerPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            Assembly asm = typeof(UnityEditor.Editor).Assembly;
            Type controllerType = asm.GetType("UnityEditor.Audio.AudioMixerController");
            if (controllerType == null)
            {
                Debug.LogError("[Topor.Audio] AudioMixerController not found. Create the mixer manually via " +
                               "Assets > Create > Audio Mixer (see docs/AUDIO-SETUP.md).");
                return;
            }

            object controller;
            try
            {
                MethodInfo create = controllerType.GetMethod(
                    "CreateMixerControllerAtPath",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                controller = create.Invoke(null, new object[] { MixerPath });
            }
            catch (Exception ex)
            {
                Debug.LogError("[Topor.Audio] Could not create mixer: " + ex);
                return;
            }

            try
            {
                Type groupType = asm.GetType("UnityEditor.Audio.AudioMixerGroupController");
                object master = GetMember(controllerType, controller, "masterGroup");
                MethodInfo createGroup = controllerType.GetMethod("CreateNewGroup", new[] { typeof(string), typeof(bool) });
                MethodInfo addChild = controllerType.GetMethod("AddChildToParent");

                var groups = new Dictionary<string, object>();
                foreach (string name in GroupNames)
                {
                    object group = createGroup.Invoke(controller, new object[] { name, false });
                    addChild.Invoke(controller, new[] { group, master });
                    groups[name] = group;
                }

                ExposeVolume(asm, controller, controllerType, groupType, master, ExposedNames[0]);
                ExposeVolume(asm, controller, controllerType, groupType, groups["Music"], ExposedNames[1]);
                ExposeVolume(asm, controller, controllerType, groupType, groups["SFX"], ExposedNames[2]);
                ExposeVolume(asm, controller, controllerType, groupType, groups["UI"], ExposedNames[3]);

                CreateDuckSnapshot(asm, controller, controllerType, groupType, groups["Music"]);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[Topor.Audio] Built " + MixerPath + " (Master<-Music/SFX/UI, 4 exposed params, CinematicDuck).");
            }
            catch (Exception ex)
            {
                AssetDatabase.SaveAssets();
                Debug.LogError("[Topor.Audio] Mixer asset created but the graph is incomplete: " + ex.Message +
                               " — finish it in Window > Audio > Audio Mixer per docs/AUDIO-SETUP.md.");
            }
        }

        private static object GetMember(Type type, object instance, string name)
        {
            PropertyInfo property = type.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (property != null) return property.GetValue(instance);
            FieldInfo field = type.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            return field?.GetValue(instance);
        }

        private static void ExposeVolume(Assembly asm, object controller, Type controllerType, Type groupType, object group, string exposedName)
        {
            MethodInfo getGuid = groupType.GetMethod("GetGUIDForVolume");
            object guid = getGuid.Invoke(group, null);
            Type guidType = getGuid.ReturnType;

            Type pathType = asm.GetType("UnityEditor.Audio.AudioGroupParameterPath");
            ConstructorInfo pathCtor = pathType.GetConstructor(
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null,
                new[] { groupType, guidType }, null);

            object path = pathCtor.Invoke(new[] { group, guid });
            MethodInfo addExposed = controllerType.GetMethod("AddExposedParameter", new[] { pathType });
            addExposed.Invoke(controller, new[] { path });

            RenameExposedParameter(controllerType, controller, guid, exposedName);
        }

        private static void RenameExposedParameter(Type controllerType, object controller, object guid, string exposedName)
        {
            PropertyInfo exposedProperty = controllerType.GetProperty(
                "exposedParameters", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (exposedProperty == null) return;

            var exposed = (Array)exposedProperty.GetValue(controller);
            for (int i = 0; i < exposed.Length; i++)
            {
                object element = exposed.GetValue(i);
                Type elementType = element.GetType();
                FieldInfo guidField = elementType.GetField("guid", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                FieldInfo nameField = elementType.GetField("name", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (guidField == null || nameField == null) continue;

                if (guidField.GetValue(element).Equals(guid))
                {
                    nameField.SetValue(element, exposedName);
                    exposed.SetValue(element, i);
                }
            }
            exposedProperty.SetValue(controller, exposed, null);
        }

        private static void CreateDuckSnapshot(Assembly asm, object controller, Type controllerType, Type groupType, object musicGroup)
        {
            Type snapshotType = asm.GetType("UnityEditor.Audio.AudioMixerSnapshotController");
            MethodInfo clone = controllerType.GetMethod("CloneNewSnapshotFromTarget", new[] { typeof(bool) });
            if (clone == null || snapshotType == null) return;
            clone.Invoke(controller, new object[] { false });

            PropertyInfo snapshotsProperty = controllerType.GetProperty(
                "snapshots", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (snapshotsProperty == null) return;

            var snapshots = (Array)snapshotsProperty.GetValue(controller);
            object duck = null;
            foreach (object snapshot in snapshots)
            {
                var unityObject = snapshot as UnityEngine.Object;
                if (unityObject != null && unityObject.name == "Snapshot - Copy") { duck = snapshot; break; }
            }
            if (duck == null) return;

            var duckObject = (UnityEngine.Object)duck;
            duckObject.name = "CinematicDuck";

            MethodInfo getGuid = groupType.GetMethod("GetGUIDForVolume");
            object musicGuid = getGuid.Invoke(musicGroup, null);
            Type guidType = getGuid.ReturnType;

            MethodInfo setValue = null;
            foreach (MethodInfo candidate in snapshotType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                if (candidate.Name != "SetValue") continue;
                ParameterInfo[] parameters = candidate.GetParameters();
                if (parameters.Length == 2 && parameters[0].ParameterType == guidType && parameters[1].ParameterType == typeof(float))
                {
                    setValue = candidate;
                    break;
                }
            }
            setValue?.Invoke(duck, new object[] { musicGuid, -8f });
        }
    }
}
#endif
