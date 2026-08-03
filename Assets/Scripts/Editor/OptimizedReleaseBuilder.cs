using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BhopGame.EditorTools
{
    [InitializeOnLoad]
    public static class OptimizedReleaseBuilder
    {
        private const string OutputPath = "Builds/Windows/BhopProtocol.exe";
        private const string ReleaseZipPath = "Release/BhopProtocol-Windows-v1.0.0.zip";
        private const string BuildRequestPath = "Release/.build-request";

        static OptimizedReleaseBuilder()
        {
            if (!File.Exists(BuildRequestPath)) return;
            File.Delete(BuildRequestPath);
            EditorApplication.delayCall += BuildWindowsRelease;
        }

        [MenuItem("BHOP PROTOCOL/Build Optimized Windows Release")]
        public static void BuildWindowsRelease()
        {
            PreserveRuntimeShaders();
            PlayerSettings.SetManagedStrippingLevel(
                NamedBuildTarget.Standalone,
                ManagedStrippingLevel.Medium);
            // Maps use primitives created at runtime, so their engine components must survive stripping.
            PlayerSettings.stripEngineCode = false;
            PlayerSettings.stripUnusedMeshComponents = false;
            PlayerSettings.usePlayerLog = false;

            string outputDirectory = Path.GetDirectoryName(OutputPath);
            if (!string.IsNullOrEmpty(outputDirectory)) Directory.CreateDirectory(outputDirectory);

            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.CompressWithLz4HC | BuildOptions.StrictMode
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                File.Copy("Release/Itch/README-WINDOWS.txt", "Builds/Windows/README.txt", true);
                File.Copy("Release/Itch/PRIVACY_NOTICE.md", "Builds/Windows/PRIVACY_NOTICE.md", true);
                string releaseDirectory = Path.GetDirectoryName(ReleaseZipPath);
                if (!string.IsNullOrEmpty(releaseDirectory)) Directory.CreateDirectory(releaseDirectory);
                if (File.Exists(ReleaseZipPath)) File.Delete(ReleaseZipPath);
                ZipFile.CreateFromDirectory("Builds/Windows", ReleaseZipPath,
                    System.IO.Compression.CompressionLevel.Optimal, false);

                Debug.Log(string.Format(
                    "Optimized release complete: {0:F1} MB | itch.io ZIP: {1}",
                    report.summary.totalSize / (1024f * 1024f),
                    ReleaseZipPath));
                EditorUtility.RevealInFinder(ReleaseZipPath);
                return;
            }

            throw new BuildFailedException("Optimized release build failed. Check the Console for details.");
        }

        private static void PreserveRuntimeShaders()
        {
            Object[] graphicsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (graphicsAssets == null || graphicsAssets.Length == 0) return;

            SerializedObject graphicsSettings = new SerializedObject(graphicsAssets[0]);
            SerializedProperty includedShaders = graphicsSettings.FindProperty("m_AlwaysIncludedShaders");
            if (includedShaders == null) return;

            string[] shaderNames =
            {
                "Universal Render Pipeline/Lit",
                "Universal Render Pipeline/Unlit",
                "Standard"
            };

            foreach (string shaderName in shaderNames)
            {
                Shader shader = Shader.Find(shaderName);
                if (shader == null) continue;

                bool alreadyIncluded = false;
                for (int i = 0; i < includedShaders.arraySize; i++)
                {
                    if (includedShaders.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                    {
                        alreadyIncluded = true;
                        break;
                    }
                }

                if (alreadyIncluded) continue;
                int index = includedShaders.arraySize;
                includedShaders.InsertArrayElementAtIndex(index);
                includedShaders.GetArrayElementAtIndex(index).objectReferenceValue = shader;
            }

            graphicsSettings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }
    }
}
