using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Topor.Editor
{
    /// <summary>
    /// Signed Android release build driven exclusively by environment variables.
    ///
    /// Every PlayerSettings / EditorUserBuildSettings assignment happens in memory. Nothing is
    /// written to ProjectSettings.asset: the committed settings keep an empty AndroidKeystoreName
    /// so a GUI build fails closed instead of silently signing with a stale local keystore.
    ///
    /// Batch usage (never add -quit: Unity can exit 0 after a failed build):
    ///   Unity.exe -batchmode -projectPath . -executeMethod Topor.Editor.BuildAndroid.BuildRelease -logFile -
    ///   add -validateOnly to run the pre-build asserts without building.
    ///
    /// Required environment variables:
    ///   TOPOR_KEYSTORE_PATH, TOPOR_KEYSTORE_PASS, TOPOR_KEYALIAS, TOPOR_KEYALIAS_PASS
    ///
    /// Optional environment variable:
    ///   TOPOR_VERSION — MAJOR.MINOR.PATCH. Overrides PlayerSettings.bundleVersion in memory for this
    ///   build only, so a release can be cut without editing ProjectSettings.asset. The Android
    ///   versionCode is always DERIVED from the effective bundleVersion (see ComputeVersionCode).
    /// </summary>
    public static class BuildAndroid
    {
        // Case-sensitive: this is the identity the app has shipped with since the first commit.
        // Do not "normalise" it to lowercase — com.bellseboss.topor is a different app on Play.
        public const string ApplicationId = "com.Bellseboss.Topor";
        public const string ProjectVersionName = "1.5.0";
        public const int ProjectVersionCode = 1005000;
        public const string OutputPath = "Builds/topor-release.apk";

        private const string VersionVar = "TOPOR_VERSION";
        private const string KeystorePathVar = "TOPOR_KEYSTORE_PATH";
        private const string KeystorePassVar = "TOPOR_KEYSTORE_PASS";
        private const string KeyaliasVar = "TOPOR_KEYALIAS";
        private const string KeyaliasPassVar = "TOPOR_KEYALIAS_PASS";

        /// <summary>Effective identity for this run, resolved once in ApplyIdentity.</summary>
        private static string _versionName;
        private static int _versionCode;

        /// <summary>Committed values, captured before any in-memory override.</summary>
        private static string _originalVersionName;
        private static int _originalVersionCode;
        private static bool _versionRestoreNeeded;

        /// <summary>
        /// Design D9 build order. The three gameplay levels land in S6; until then the scene assert
        /// fails on purpose, which is the gate that keeps an incomplete APK from being built.
        /// </summary>
        private static readonly string[] RequiredScenes =
        {
            "Assets/Scenes/FinalScenes/SplashScreen.unity",
            "Assets/Scenes/FinalScenes/MainMenu.unity",
            "Assets/Scenes/FinalScenes/SelectorLevels.unity",
            "Assets/Scenes/FinalScenes/Levels/Base.unity",
            "Assets/Scenes/FinalScenes/Levels/LevelDay.unity",
            "Assets/Scenes/FinalScenes/Levels/LevelNight.unity",
        };

        /// <summary>Batch entry point: -executeMethod Topor.Editor.BuildAndroid.BuildRelease.</summary>
        public static void BuildRelease()
        {
            Run(interactive: false);
        }

        /// <summary>Editor entry point, same asserts, never closes the Editor.</summary>
        [MenuItem("Topor/Android/Build Signed Release APK")]
        public static void BuildReleaseFromMenu()
        {
            Run(interactive: true);
        }

        private static void Run(bool interactive)
        {
            bool validateOnly = HasArgument("-validateOnly");
            int exitCode;

            try
            {
                exitCode = Execute(validateOnly);
            }
            catch (Exception exception)
            {
                Debug.LogError("[BuildAndroid] FAILED: " + exception);
                exitCode = 1;
                if (interactive)
                {
                    EditorUtility.DisplayDialog("Android build failed", exception.Message, "OK");
                }
            }

            if (!NoSecretPersisted(out string offender))
            {
                Debug.LogError("[BuildAndroid] SECRET LEAK: a keystore password was written to " + offender
                               + ". Clear it and retire the credential.");
                exitCode = 1;
            }

            ClearCredentialsFromMemory();

            if (!interactive && Application.isBatchMode)
            {
                EditorApplication.Exit(exitCode);
            }
        }

        private static int Execute(bool validateOnly)
        {
            ApplyIdentity();
            ApplySigning();
            AssertAndroidModuleInstalled();
            AssertPreconditions();

            if (validateOnly)
            {
                Debug.Log("[BuildAndroid] -validateOnly: all pre-build asserts passed, no build performed.");
                return 0;
            }

            BuildReport report = Build();

            bool succeeded = report.summary.result == BuildResult.Succeeded && report.summary.totalErrors == 0;
            string message = string.Format(
                "[BuildAndroid] result={0} errors={1} size={2} bytes output={3}",
                report.summary.result, report.summary.totalErrors, report.summary.totalSize,
                report.summary.outputPath);

            if (succeeded)
            {
                Debug.Log(message);
                return 0;
            }

            Debug.LogError(message);
            return 1;
        }

        private static void ApplyIdentity()
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, ApplicationId);
            EditorUserBuildSettings.buildAppBundle = false;

            _originalVersionName = PlayerSettings.bundleVersion;
            _originalVersionCode = PlayerSettings.Android.bundleVersionCode;

            string versionOverride = Environment.GetEnvironmentVariable(VersionVar);
            bool overridden = !string.IsNullOrWhiteSpace(versionOverride);
            if (overridden)
            {
                PlayerSettings.bundleVersion = versionOverride.Trim();
                _versionRestoreNeeded = true;
            }

            _versionName = PlayerSettings.bundleVersion;
            _versionCode = ComputeVersionCode(_versionName);
            PlayerSettings.Android.bundleVersionCode = _versionCode;

            Debug.Log("[BuildAndroid] identity=" + ApplicationId
                      + " versionName=" + _versionName
                      + " versionCode=" + _versionCode
                      + (overridden ? " (version name from " + VersionVar + ")" : " (version name from ProjectSettings)"));
        }

        /// <summary>
        /// Android versionCode from a MAJOR.MINOR.PATCH name, using the scheme shared with the
        /// sibling Galaga project: major * 1_000_000 + minor * 1_000 + patch (1.5.0 -> 1005000).
        /// The code must be strictly greater than the version already published on Play; a lower
        /// value blocks every existing user from updating, so it is derived, never hand-picked.
        /// </summary>
        public static int ComputeVersionCode(string versionName)
        {
            string[] parts = (versionName ?? string.Empty).Trim().Split('.');

            if (parts.Length != 3 || parts.Any(part => part.Length == 0 || !part.All(IsAsciiDigit)))
            {
                throw new BuildFailedException(
                    "bundleVersion '" + versionName + "' is not MAJOR.MINOR.PATCH (three numeric parts, "
                    + "e.g. 1.5.0). Refusing to derive a versionCode from it.");
            }

            if (!int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int major)
                || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int minor)
                || !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out int patch))
            {
                throw new BuildFailedException(
                    "bundleVersion '" + versionName + "' has a part outside the Int32 range.");
            }

            if (minor > 999 || patch > 999)
            {
                throw new BuildFailedException(
                    "bundleVersion '" + versionName + "' uses minor or patch > 999; the parts would "
                    + "collide under major*1e6 + minor*1e3 + patch.");
            }

            long code = (long)major * 1_000_000L + (long)minor * 1_000L + patch;
            if (code <= 0 || code > 2100000000L)
            {
                throw new BuildFailedException(
                    "Derived versionCode " + code + " from '" + versionName + "' is outside the Android "
                    + "range 1..2100000000.");
            }

            return (int)code;
        }

        private static bool IsAsciiDigit(char value)
        {
            return value >= '0' && value <= '9';
        }

        private static void ApplySigning()
        {
            string keystorePath = RequireEnv(KeystorePathVar);
            if (!Path.IsPathRooted(keystorePath))
            {
                keystorePath = Path.Combine(ProjectRoot, keystorePath);
            }

            keystorePath = Path.GetFullPath(keystorePath);
            if (!File.Exists(keystorePath))
            {
                throw new BuildFailedException(
                    KeystorePathVar + " points at '" + keystorePath + "', but no keystore exists there.");
            }

            string keystorePass = RequireEnv(KeystorePassVar);
            string keyalias = RequireEnv(KeyaliasVar);
            string keyaliasPass = RequireEnv(KeyaliasPassVar);

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystorePath;
            PlayerSettings.Android.keystorePass = keystorePass;
            PlayerSettings.Android.keyaliasName = keyalias;
            PlayerSettings.Android.keyaliasPass = keyaliasPass;
        }

        /// <summary>
        /// In-memory only: neither the credential values nor the TOPOR_VERSION override may reach
        /// ProjectSettings.asset when Unity flushes settings on exit.
        /// </summary>
        private static void ClearCredentialsFromMemory()
        {
            PlayerSettings.Android.keystoreName = string.Empty;
            PlayerSettings.Android.keystorePass = string.Empty;
            PlayerSettings.Android.keyaliasPass = string.Empty;

            if (_versionRestoreNeeded)
            {
                PlayerSettings.bundleVersion = _originalVersionName;
                PlayerSettings.Android.bundleVersionCode = _originalVersionCode;
                _versionRestoreNeeded = false;
                Debug.Log("[BuildAndroid] restored committed version name/code (" + _originalVersionName
                          + " / " + _originalVersionCode + ") after the " + VersionVar + " override.");
            }
        }

        private static void AssertAndroidModuleInstalled()
        {
            string androidPlayer = Path.Combine(
                EditorApplication.applicationContentsPath, "PlaybackEngines", "AndroidPlayer");

            if (!Directory.Exists(androidPlayer))
            {
                throw new BuildFailedException(
                    "Android Build Support is not installed for this editor version (missing '"
                    + androidPlayer + "'). Install it with Unity Hub and re-run. See docs/RELEASE-SIGNING.md.");
            }
        }

        private static void AssertPreconditions()
        {
            var errors = new List<string>();

            string applicationId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            if (applicationId != ApplicationId)
            {
                errors.Add("applicationId is '" + applicationId + "', expected '" + ApplicationId + "'.");
            }

            if (!string.Equals(PlayerSettings.bundleVersion, _versionName, StringComparison.Ordinal))
            {
                errors.Add("bundleVersion is '" + PlayerSettings.bundleVersion
                           + "', expected the effective '" + _versionName + "'.");
            }

            if (PlayerSettings.Android.bundleVersionCode != _versionCode)
            {
                errors.Add("bundleVersionCode is " + PlayerSettings.Android.bundleVersionCode
                           + ", expected the derived " + _versionCode + " from '" + _versionName + "'.");
            }

            // Drift gate for the committed values. Skipped when TOPOR_VERSION overrides the version
            // name on purpose; the derived code is still validated above.
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(VersionVar)))
            {
                if (!string.Equals(_versionName, ProjectVersionName, StringComparison.Ordinal))
                {
                    errors.Add("committed bundleVersion is '" + _versionName + "', expected '"
                               + ProjectVersionName + "' (set " + VersionVar + " to cut a release without "
                               + "editing ProjectSettings).");
                }

                if (_versionCode != ProjectVersionCode)
                {
                    errors.Add("derived versionCode is " + _versionCode + ", expected " + ProjectVersionCode
                               + " for version " + ProjectVersionName + ".");
                }
            }

            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP)
            {
                errors.Add("scripting backend is not IL2CPP.");
            }

            if (PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64)
            {
                errors.Add("targetArchitectures is '" + PlayerSettings.Android.targetArchitectures
                           + "', expected ARM64 only.");
            }

            if (PlayerSettings.Android.minSdkVersion != AndroidSdkVersions.AndroidApiLevel26)
            {
                errors.Add("minSdkVersion is " + PlayerSettings.Android.minSdkVersion + ", expected 26.");
            }

            if (!PlayerSettings.Android.minifyRelease)
            {
                errors.Add("minifyRelease (R8) is disabled; the release build must be minified.");
            }

            if (EditorUserBuildSettings.buildAppBundle)
            {
                errors.Add("buildAppBundle is enabled; this entry point produces a signed APK.");
            }

            string[] enabledScenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (enabledScenes.Length != RequiredScenes.Length)
            {
                errors.Add("build list has " + enabledScenes.Length + " enabled scenes, expected "
                           + RequiredScenes.Length + ".");
            }

            for (int index = 0; index < RequiredScenes.Length; index++)
            {
                string actual = index < enabledScenes.Length ? enabledScenes[index] : "<missing>";
                if (actual != RequiredScenes[index])
                {
                    errors.Add("build scene #" + index + " is '" + actual + "', expected '"
                               + RequiredScenes[index] + "'.");
                }
            }

            foreach (string scene in RequiredScenes)
            {
                if (!File.Exists(Path.Combine(ProjectRoot, scene)))
                {
                    errors.Add("scene file does not exist: " + scene + ".");
                }
            }

            if (errors.Count > 0)
            {
                throw new BuildFailedException(
                    "Pre-build assertions failed (" + errors.Count + "):\n - " + string.Join("\n - ", errors));
            }
        }

        private static BuildReport Build()
        {
            string outputPath = Path.GetFullPath(Path.Combine(ProjectRoot, OutputPath));
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));

            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            };

            return BuildPipeline.BuildPlayer(options);
        }

        /// <summary>Returns false when either password shows up inside a ProjectSettings asset.</summary>
        private static bool NoSecretPersisted(out string offender)
        {
            offender = null;

            string[] secrets = new[] { Environment.GetEnvironmentVariable(KeystorePassVar),
                                       Environment.GetEnvironmentVariable(KeyaliasPassVar) }
                .Where(secret => !string.IsNullOrEmpty(secret) && secret.Length >= 4)
                .Distinct()
                .ToArray();

            if (secrets.Length == 0)
            {
                return true;
            }

            string settingsDirectory = Path.Combine(ProjectRoot, "ProjectSettings");
            foreach (string file in Directory.GetFiles(settingsDirectory, "*.asset", SearchOption.AllDirectories))
            {
                string contents = File.ReadAllText(file);
                foreach (string secret in secrets)
                {
                    if (contents.IndexOf(secret, StringComparison.Ordinal) >= 0)
                    {
                        offender = Path.GetFileName(file);
                        return false;
                    }
                }
            }

            return true;
        }

        private static string RequireEnv(string name)
        {
            string value = Environment.GetEnvironmentVariable(name);
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new BuildFailedException(
                    "Missing environment variable " + name + ". Signing credentials come only from the "
                    + "environment; there is no debug-signing fallback. See docs/RELEASE-SIGNING.md.");
            }

            return value;
        }

        private static bool HasArgument(string argument)
        {
            return Environment.GetCommandLineArgs()
                .Any(value => string.Equals(value, argument, StringComparison.OrdinalIgnoreCase));
        }

        private static string ProjectRoot
        {
            get { return Directory.GetParent(Application.dataPath).FullName; }
        }
    }
}
