#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Mamalyga.EditorTools
{
    /// <summary>Меню «Мамалыга» и методы для CI: -executeMethod Mamalyga.EditorTools.BuildAndroid.Build</summary>
    public static class BuildAndroid
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Мамалыга/1. Создать сцену и настройки Android")]
        public static void Setup()
        {
            if (!File.Exists(ScenePath)) { Directory.CreateDirectory("Assets/Scenes"); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); EditorSceneManager.SaveScene(sc, ScenePath); }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.companyName = "Mamalyga"; PlayerSettings.productName = "Мамалыга"; PlayerSettings.bundleVersion = "2.0";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.mamalyga.runner"); // новый id: ставится рядом со старым прототипом
            var run = System.Environment.GetEnvironmentVariable("BUILD_NUMBER"); if (int.TryParse(run, out int n) && n > 0) PlayerSettings.Android.bundleVersionCode = n;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait; PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP); PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.colorSpace = ColorSpace.Gamma; PlayerSettings.SplashScreen.backgroundColor = new Color(0.18f, 0.64f, 0.96f); PlayerSettings.Android.renderOutsideSafeArea = true;
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon/icon.png");
            if (icon) PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { icon }); else Debug.LogWarning("Иконка не найдена");
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset"); // нужен классический Input Manager
            if (ps != null && ps.Length > 0) { var so = new SerializedObject(ps[0]); var prop = so.FindProperty("activeInputHandler"); if (prop != null && prop.intValue == 1) { prop.intValue = 2; so.ApplyModifiedProperties(); } }
            AssetDatabase.SaveAssets(); Debug.Log("Мамалыга: сцена и настройки готовы. Нажмите Play в сцене " + ScenePath);
        }

        [MenuItem("Мамалыга/2. Собрать APK (Builds/mamalyga.apk)")]
        public static void Build()
        {
            Setup(); if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android) EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            Player("Builds/mamalyga.apk", BuildTarget.Android);
        }

        /// <summary>Linux-плеер для автопрогона в CI (портретное окно, программный рендер под xvfb).</summary>
        [MenuItem("Мамалыга/3. Собрать Linux-плеер для автотестов")]
        public static void BuildLinuxAutotest()
        {
            Setup(); PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.defaultScreenWidth = 582; PlayerSettings.defaultScreenHeight = 1280; PlayerSettings.resizableWindow = false; PlayerSettings.runInBackground = true;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x); if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneLinux64) EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneLinux64);
            Player("Builds/linux/Mamalyga.x86_64", BuildTarget.StandaloneLinux64);
        }

        static void Player(string path, BuildTarget target)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)); var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = path, target = target, options = BuildOptions.None });
            Debug.Log("Сборка: " + r.summary.result + ", " + r.summary.totalSize / (1024 * 1024) + " МБ"); if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
#endif
