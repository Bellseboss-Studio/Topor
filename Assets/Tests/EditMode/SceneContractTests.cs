using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Topor.SceneAudit.Tests
{
    /// <summary>
    /// Test A: the selector points at three distinct level configs with raw levelIndex 3/4/5,
    /// and 3/4/5 resolve to Base/LevelDay/LevelNight in the build list.
    ///
    /// Pure System.IO: it reads the .asset/.meta/.unity YAML as text. No AssetDatabase and no
    /// selector/transition assembly reference are needed, so the existing asmdef is untouched.
    /// </summary>
    public class SceneContractTests
    {
        private const string SceneRelativePath = "Scenes/FinalScenes/SelectorLevels.unity";
        private const string BuildSettingsRelativePath = "ProjectSettings/EditorBuildSettings.asset";

        private static readonly Regex GuidRegex =
            new Regex(@"(?m)^guid:\s*([0-9a-f]{32})\s*$", RegexOptions.Compiled);

        private static readonly Regex DocHeaderRegex =
            new Regex(@"^--- !u!(\d+) &(\d+)[^\r\n]*\r?\n", RegexOptions.Multiline | RegexOptions.Compiled);

        private static readonly Regex LevelConfigRegex =
            new Regex(@"levelConfig:\s*\{fileID:\s*11400000,\s*guid:\s*([0-9a-f]{32}),\s*type:\s*2\}",
                RegexOptions.Compiled);

        private static readonly Regex GameObjectRefRegex =
            new Regex(@"m_GameObject:\s*\{fileID:\s*(\d+)\}", RegexOptions.Compiled);

        private static readonly Regex NameRegex =
            new Regex(@"(?m)^\s*m_Name:\s*(.+?)\s*$", RegexOptions.Compiled);

        private static readonly Regex LevelIndexRegex =
            new Regex(@"(?m)^\s*levelIndex:\s*(-?\d+)\s*$", RegexOptions.Compiled);

        private static string AssetsRoot => UnityEngine.Application.dataPath;

        private static string ProjectRoot => Directory.GetParent(AssetsRoot).FullName;

        [Test]
        public void SelectorLevels_ReferencesThreeDistinctConfigs_WithRawIndices3To5()
        {
            var guidToAsset = BuildGuidToAssetIndex();

            var sceneDocs = ParseDocuments(File.ReadAllText(Path.Combine(AssetsRoot, SceneRelativePath)));

            var buttons = new Dictionary<string, string>(); // GameObject name -> config guid
            var configGuids = new List<string>();

            foreach (var doc in sceneDocs.Values)
            {
                var config = LevelConfigRegex.Match(doc.Text);
                if (!config.Success)
                    continue;

                var goRef = GameObjectRefRegex.Match(doc.Text);
                Assert.That(goRef.Success, Is.True, "A levelConfig reference has no m_GameObject.");

                var goAnchor = goRef.Groups[1].Value;
                Assert.That(sceneDocs.ContainsKey(goAnchor), Is.True,
                    "The levelConfig owner GameObject " + goAnchor + " is missing from the scene.");

                var nameMatch = NameRegex.Match(sceneDocs[goAnchor].Text);
                Assert.That(nameMatch.Success, Is.True, "GameObject " + goAnchor + " has no m_Name.");

                var buttonName = nameMatch.Groups[1].Value;
                var guid = config.Groups[1].Value;

                Assert.That(buttons.ContainsKey(buttonName), Is.False,
                    "Duplicate selector button name: " + buttonName);
                buttons[buttonName] = guid;
                configGuids.Add(guid);
            }

            Assert.That(configGuids.Count, Is.EqualTo(3), "SelectorLevels must carry exactly three levelConfig references.");
            Assert.That(configGuids.Distinct().Count(), Is.EqualTo(3),
                "All three selector buttons must point at distinct config assets.");

            var configs = new Dictionary<string, (string Name, int LevelIndex)>();
            foreach (var guid in configGuids.Distinct())
            {
                Assert.That(guidToAsset.ContainsKey(guid), Is.True,
                    "Config guid " + guid + " does not resolve to any asset under Assets/.");

                var assetText = File.ReadAllText(guidToAsset[guid]);
                var name = NameRegex.Match(assetText);
                var index = LevelIndexRegex.Match(assetText);

                Assert.That(name.Success, Is.True, "Config " + guidToAsset[guid] + " has no m_Name.");
                Assert.That(index.Success, Is.True, "Config " + guidToAsset[guid] + " has no levelIndex.");

                configs[guid] = (name.Groups[1].Value.Trim(), int.Parse(index.Groups[1].Value));
            }

            var indices = configs.Values.Select(c => c.LevelIndex).OrderBy(i => i).ToArray();
            Assert.That(indices, Is.EqualTo(new[] { 3, 4, 5 }),
                "The three configs must use raw levelIndex 3, 4 and 5 (0/1/2 are SplashScreen/MainMenu/SelectorLevels).");

            // The design's button order: Level1 -> Base(3), Level2 -> Day(4), Level3 -> Night(5).
            Assert.That(buttons, Does.ContainKey("Level1"));
            Assert.That(buttons, Does.ContainKey("Level2"));
            Assert.That(buttons, Does.ContainKey("Level3"));
            Assert.That(configs[buttons["Level1"]].LevelIndex, Is.EqualTo(3));
            Assert.That(configs[buttons["Level2"]].LevelIndex, Is.EqualTo(4));
            Assert.That(configs[buttons["Level3"]].LevelIndex, Is.EqualTo(5));

            var buildScenes = ReadBuildScenePaths();

            // 3/4/5 must resolve to Base/Day/Night, never to the selector or menu.
            Assert.That(Path.GetFileName(buildScenes[3]), Is.EqualTo("Base.unity"));
            Assert.That(Path.GetFileName(buildScenes[4]), Is.EqualTo("LevelDay.unity"));
            Assert.That(Path.GetFileName(buildScenes[5]), Is.EqualTo("LevelNight.unity"));

            // The raw-index trap: 0/1/2 map to SplashScreen/MainMenu/SelectorLevels, so no config may use them.
            Assert.That(Path.GetFileName(buildScenes[0]), Is.EqualTo("SplashScreen.unity"));
            Assert.That(Path.GetFileName(buildScenes[1]), Is.EqualTo("MainMenu.unity"));
            Assert.That(Path.GetFileName(buildScenes[2]), Is.EqualTo("SelectorLevels.unity"));

            foreach (var config in configs.Values)
            {
                var resolvedScene = Path.GetFileName(buildScenes[config.LevelIndex]);
                var expectedScene = config.Name switch
                {
                    "LevelConfigSO_Base3" => "Base.unity",
                    "LevelConfigSO_Day4" => "LevelDay.unity",
                    "LevelConfigSO_Night5" => "LevelNight.unity",
                    _ => null
                };

                Assert.That(expectedScene, Is.Not.Null, "Unexpected config asset name: " + config.Name);
                Assert.That(resolvedScene, Is.EqualTo(expectedScene),
                    config.Name + " (levelIndex " + config.LevelIndex + ") must resolve to " + expectedScene);
            }
        }

        private static Dictionary<string, string> BuildGuidToAssetIndex()
        {
            var index = new Dictionary<string, string>();
            foreach (var metaPath in Directory.GetFiles(AssetsRoot, "*.meta", SearchOption.AllDirectories))
            {
                var guidMatch = GuidRegex.Match(File.ReadAllText(metaPath));
                if (!guidMatch.Success)
                    continue;

                var assetPath = metaPath.Substring(0, metaPath.Length - ".meta".Length);
                index[guidMatch.Groups[1].Value] = assetPath;
            }

            return index;
        }

        private static string[] ReadBuildScenePaths()
        {
            var text = File.ReadAllText(Path.Combine(ProjectRoot, BuildSettingsRelativePath));
            var start = text.IndexOf("m_Scenes:", StringComparison.Ordinal);
            Assert.That(start, Is.GreaterThanOrEqualTo(0), "EditorBuildSettings has no m_Scenes block.");

            var end = text.IndexOf("m_configObjects:", start, StringComparison.Ordinal);
            var block = end > start ? text.Substring(start, end - start) : text.Substring(start);

            return Regex.Matches(block, @"(?m)^\s*path:\s*(.+?)\s*$")
                .Select(m => m.Groups[1].Value.Replace('\\', '/'))
                .ToArray();
        }

        private static Dictionary<string, SceneDocument> ParseDocuments(string sceneText)
        {
            var headers = DocHeaderRegex.Matches(sceneText);
            var docs = new Dictionary<string, SceneDocument>();

            for (var i = 0; i < headers.Count; i++)
            {
                var anchor = headers[i].Groups[2].Value;
                var bodyStart = headers[i].Index + headers[i].Length;
                var bodyEnd = i + 1 < headers.Count ? headers[i + 1].Index : sceneText.Length;

                docs[anchor] = new SceneDocument(
                    headers[i].Groups[1].Value,
                    sceneText.Substring(bodyStart, bodyEnd - bodyStart));
            }

            return docs;
        }

        private sealed class SceneDocument
        {
            public SceneDocument(string classId, string text)
            {
                ClassId = classId;
                Text = text;
            }

            public string ClassId { get; }

            public string Text { get; }
        }
    }
}
