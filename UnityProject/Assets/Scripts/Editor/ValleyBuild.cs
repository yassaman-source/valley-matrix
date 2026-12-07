// Cloud/CLI build entry points for Valley Matrix (iOS first). Written WITHOUT Unity available: UNVERIFIED until a real build runs.
// Unity Build Automation: set "Pre-export method" (iOS) to  Valley.EditorTools.ValleyBuild.PrepareForCloud
//   - it builds the map scene if Assets/Scenes/ValleyTest.unity is missing, registers it in Build Settings, and sets iOS player settings.
// Local/CLI:  Unity -batchmode -quit -projectPath UnityProject -executeMethod Valley.EditorTools.ValleyBuild.BuildIos
// Optional env vars: VALLEY_BUNDLE_ID (default com.valleymatrix.game), VALLEY_TEAM_ID (Apple team id), VALLEY_BUILD_NUMBER.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Valley.EditorTools
{
    public static class ValleyBuild
    {
        private const string ScenePath = "Assets/Scenes/ValleyTest.unity";

        public static void PrepareForCloud()
        {
            ConfigureIos();
            EnsureScene();
        }

        public static void BuildIos()
        {
            PrepareForCloud();
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/iOS",
                target = BuildTarget.iOS,
                options = BuildOptions.None
            };
            BuildReport r = BuildPipeline.BuildPlayer(opts);
            Debug.Log("Valley iOS build: " + r.summary.result + ", " + r.summary.totalErrors + " errors");
            if (r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        private static void EnsureScene()
        {
            if (!File.Exists(ScenePath)) ValleyMapBuilder.BuildForCloud();
            if (!File.Exists(ScenePath)) throw new Exception("Map scene could not be built; see the log above (ValleyMapBuilder).");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void ConfigureIos()
        {
            string id = Env("VALLEY_BUNDLE_ID", "com.valleymatrix.game");
            PlayerSettings.companyName = "ValleyMatrix";
            PlayerSettings.productName = "Valley AI";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, id);
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.buildNumber = Env("VALLEY_BUILD_NUMBER", "1");
            PlayerSettings.bundleVersion = "0.1.0";
            string team = Environment.GetEnvironmentVariable("VALLEY_TEAM_ID");
            if (!string.IsNullOrEmpty(team)) PlayerSettings.iOS.appleDeveloperTeamID = team;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            AssetDatabase.SaveAssets();
        }

        private static string Env(string k, string d)
        {
            string v = Environment.GetEnvironmentVariable(k);
            return string.IsNullOrEmpty(v) ? d : v;
        }
    }
}
