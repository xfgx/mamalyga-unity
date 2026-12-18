#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Mamalyga.EditorTools
{
    /// <summary>Меню «Мамалыга»: создать сцену/настройки и собрать APK. Также для CI: -executeMethod Mamalyga.EditorTools.BuildAndroid.Build</summary>
    public static class BuildAndroid
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Мамалыга/1. Создать сцену и настройки Android")]
        public static void Setup()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(sc, ScenePath); // пустая сцена: всё создаёт GameRoot при запуске
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.companyName = "Mamalyga";
            PlayerSettings.productName = "Мамалыга";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.mamalyga.prototype");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            // Используется классический Input Manager (Input.touches). Если в проекте включён только новый Input System — переключаем на «Both».
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (ps != null && ps.Length > 0)
            {
                var so = new SerializedObject(ps[0]); var prop = so.FindProperty("activeInputHandler");
                if (prop != null && prop.intValue == 1) { prop.intValue = 2; so.ApplyModifiedProperties(); Debug.LogWarning("Active Input Handling переключён на Both — перезапустите редактор."); }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Мамалыга: сцена и настройки готовы. Нажмите Play в сцене " + ScenePath);
        }

        /// <summary>Linux-плеер для автопрогона в CI (портретное окно, программный рендер под xvfb).</summary>
        [MenuItem("Мамалыга/3. Собрать Linux-плеер для автотестов")]
        public static void BuildLinuxAutotest()
        {
            Setup();
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.defaultScreenWidth = 582; PlayerSettings.defaultScreenHeight = 1280;
            PlayerSettings.resizableWindow = false; PlayerSettings.runInBackground = true;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneLinux64)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneLinux64);
            Directory.CreateDirectory("Builds/linux");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = "Builds/linux/Mamalyga.x86_64", target = BuildTarget.StandaloneLinux64, options = BuildOptions.None
            });
            Debug.Log("Сборка Linux: " + report.summary.result);
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        [MenuItem("Мамалыга/2. Собрать APK (Builds/mamalyga.apk)")]
        public static void Build()
        {
            Setup();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            Directory.CreateDirectory("Builds");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = "Builds/mamalyga.apk", target = BuildTarget.Android, options = BuildOptions.None
            });
            Debug.Log("Сборка: " + report.summary.result + ", " + report.summary.totalSize / (1024 * 1024) + " МБ");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
#endif
