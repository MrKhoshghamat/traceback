using System.Collections.Generic;
using System.IO;
using TMPro;
using Traceback.Presentation;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.SceneManagement;

namespace Traceback.EditorTools
{
    // Idempotent project setup. Every step creates something only when it is missing and sets a value only when it differs.
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/Traceback/Scenes/Traceback.unity";
        public const string FontFolder = "Assets/Traceback/Content/Resources/Fonts";
        public const string FontAssetPath = "Assets/Traceback/Content/Resources/Fonts/TracebackFont.asset";
        public const string SourceFontPath = "Assets/Traceback/Fonts/Vazirmatn-Regular.ttf";
        public const string ApplicationId = "com.traceback.game";
        private const string ProductName = "Traceback";
        private const string CompanyName = "Traceback";

        [MenuItem("Traceback/Setup Project")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Traceback setup skipped: exit play mode first.");
                return;
            }

            EnsureScene();
            EnsureBuildSettings();
            if (!EnsureTmpEssentials())
            {
                return;
            }

            EnsureFontAsset();
            EnsurePlayerSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("Traceback setup complete");
        }

        public static bool IsComplete()
        {
            if (!File.Exists(ScenePath))
            {
                return false;
            }

            if (!BuildSettingsHasScene())
            {
                return false;
            }

            return Resources.Load<TMP_Settings>("TMP Settings") != null
                && AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath) != null;
        }

        // TextMeshPro needs its Essential Resources (TMP Settings, shaders) before any font asset can be made.
        // The package import finishes after this call returns, so setup resumes when the import completes.
        private static bool EnsureTmpEssentials()
        {
            if (Resources.Load<TMP_Settings>("TMP Settings") != null) return true;
            AssetDatabase.importPackageCompleted += ResumeAfterImport;
            AssetDatabase.ImportPackage(Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage"), false);
            Debug.Log("Traceback setup: importing TMP Essential Resources; setup resumes when the import completes.");
            return false;
        }

        private static void ResumeAfterImport(string packageName)
        {
            AssetDatabase.importPackageCompleted -= ResumeAfterImport;
            EditorApplication.delayCall += Run;
        }

        private static bool BuildSettingsHasScene()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            return scenes.Length > 0 && scenes[0].path == ScenePath && scenes[0].enabled;
        }

        private static void EnsureScene()
        {
            if (File.Exists(ScenePath))
            {
                return;
            }

            EnsureFolder("Assets/Traceback/Scenes");

            // An additive empty scene leaves whatever scene the user has open untouched.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            var go = new GameObject("TracebackApp");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<GameApp>();
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            EditorSceneManager.CloseScene(scene, true);
            if (!saved)
            {
                Debug.LogError("Traceback setup could not save " + ScenePath);
            }

            AssetDatabase.Refresh();
        }

        private static void EnsureBuildSettings()
        {
            if (!File.Exists(ScenePath))
            {
                return;
            }

            EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
            int occurrences = 0;
            foreach (EditorBuildSettingsScene s in current)
            {
                if (s.path == ScenePath)
                {
                    occurrences++;
                }
            }

            if (occurrences == 1 && current[0].path == ScenePath && current[0].enabled)
            {
                return;
            }

            var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            foreach (EditorBuildSettingsScene s in current)
            {
                if (s.path != ScenePath)
                {
                    list.Add(s);
                }
            }

            EditorBuildSettings.scenes = list.ToArray();
        }

        private static void EnsureFontAsset()
        {
            // An existing file is never replaced, even when it fails to load.
            if (File.Exists(FontAssetPath))
            {
                if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath) == null)
                {
                    Debug.LogWarning("Traceback font asset exists but did not load; left untouched: " + FontAssetPath);
                }

                return;
            }

            var source = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            if (source == null)
            {
                Debug.LogError("Traceback setup: source font not found at " + SourceFontPath);
                return;
            }

            EnsureFolder(FontFolder);

            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(
                source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
            if (font == null)
            {
                Debug.LogError("Traceback setup: could not create the font asset from " + SourceFontPath);
                return;
            }

            font.name = "TracebackFont";
            if (font.atlasTexture != null)
            {
                font.atlasTexture.name = "TracebackFont Atlas";
            }

            if (font.material != null)
            {
                font.material.name = "TracebackFont Material";
            }

            AssetDatabase.CreateAsset(font, FontAssetPath);
            if (font.atlasTexture != null)
            {
                AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            }

            if (font.material != null)
            {
                AssetDatabase.AddObjectToAsset(font.material, font);
            }

            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
        }

        private static void EnsurePlayerSettings()
        {
            if (PlayerSettings.productName != ProductName)
            {
                PlayerSettings.productName = ProductName;
            }

            if (PlayerSettings.companyName != CompanyName)
            {
                PlayerSettings.companyName = CompanyName;
            }

            if (PlayerSettings.defaultInterfaceOrientation != UIOrientation.Portrait)
            {
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            }

            if (PlayerSettings.allowedAutorotateToLandscapeLeft)
            {
                PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            }

            if (PlayerSettings.allowedAutorotateToLandscapeRight)
            {
                PlayerSettings.allowedAutorotateToLandscapeRight = false;
            }

            NamedBuildTarget android = NamedBuildTarget.Android;
            if (PlayerSettings.GetApplicationIdentifier(android) != ApplicationId)
            {
                PlayerSettings.SetApplicationIdentifier(android, ApplicationId);
            }

            if (PlayerSettings.GetScriptingBackend(android) != ScriptingImplementation.IL2CPP)
            {
                PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            }

            if (PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64)
            {
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
