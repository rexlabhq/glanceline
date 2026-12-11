using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Glanceline.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Glanceline.EditorTools
{
    /// <summary>
    /// Reproducible project setup: player settings, the single bootstrap scene, and the default
    /// operator config file. Run from the menu or in batch mode:
    /// Unity -batchmode -projectPath Game -executeMethod Glanceline.EditorTools.ProjectSetup.Run -quit
    /// </summary>
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/Glanceline/Scenes/Main.unity";
        public const string ConfigPath = "Assets/StreamingAssets/" + "glanceline.json";

        [MenuItem("Glanceline/Setup Project")]
        public static void Run()
        {
            PlayerSettings.companyName = "Rex Lab";
            PlayerSettings.productName = "Glanceline";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.runInBackground = true;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.usePlayerLog = true;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.show = false;

            WriteDefaultConfig();
            CreateScene();
            AssetDatabase.SaveAssets();
            Debug.Log("Glanceline setup done.");
        }

        [MenuItem("Glanceline/Write Default Config")]
        public static void WriteDefaultConfig()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath) ?? "Assets/StreamingAssets");
            string json = JsonUtility.ToJson(GameConfig.CreateDefault(), true).Replace("\r\n", "\n");
            // JsonUtility prints float noise (1.600000023841858); round so the file is pleasant to hand-edit.
            json = Regex.Replace(json, @"-?\d+\.\d{4,}", m =>
                double.Parse(m.Value, CultureInfo.InvariantCulture).ToString("0.0##", CultureInfo.InvariantCulture));
            File.WriteAllText(ConfigPath, json + "\n");
            AssetDatabase.ImportAsset(ConfigPath);
        }

        private static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("Glanceline");
            go.AddComponent<Bootstrap>();
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath) ?? "Assets");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
