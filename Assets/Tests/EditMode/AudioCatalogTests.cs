using System.Linq;
using NUnit.Framework;
using Topor.Audio.Domain;
using Topor.Audio.Infra;
using UnityEditor;
using UnityEngine;

namespace Topor.Audio.Tests
{
    /// <summary>
    /// Guards the inventory/catalog contract: the authored catalog must cover exactly the ids in the
    /// generated inventory, with no duplicates. The inventory ids are mirrored in
    /// <see cref="AudioInventoryIds"/>; regenerating the inventory must update both.
    /// </summary>
    public class AudioCatalogTests
    {
        private const string CatalogPath = "Assets/Audio/Resources/AudioCatalog.asset";

        [Test]
        public void Catalog_AssetExists()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>(CatalogPath);
            Assert.IsNotNull(catalog, "Missing audio catalog at " + CatalogPath);
        }

        [Test]
        public void CatalogIds_MatchInventoryIds()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>(CatalogPath);
            Assert.IsNotNull(catalog, "Missing audio catalog at " + CatalogPath);

            string[] catalogIds = catalog.Entries
                .Where(e => e != null)
                .Select(e => e.id)
                .OrderBy(id => id)
                .ToArray();

            string[] inventoryIds = AudioInventoryIds.All
                .OrderBy(id => id)
                .ToArray();

            CollectionAssert.AreEquivalent(inventoryIds, catalogIds);
            CollectionAssert.AllItemsAreUnique(catalogIds);
        }
    }
}
