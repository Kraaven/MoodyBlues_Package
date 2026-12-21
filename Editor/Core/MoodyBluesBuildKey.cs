using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MoodyBlues.EditorCore
{
    /// <summary>
    /// Gives Player builds the record key. The .env file is not part of a build, so before the build this writes a
    /// <see cref="MoodyBluesProjectSettings"/> asset holding the record key and nothing else into
    /// <see cref="MoodyBluesProjectSettings.GeneratedFolder"/>, and removes it when the build ends. If the Editor
    /// is closed mid-build, the asset is removed the next time the Editor loads. The folder holds its own
    /// .gitignore that ignores everything in it, so it cannot be committed in the meantime.
    ///
    /// The upload key is never read here: it cannot reach a build through this step.
    /// </summary>
    [InitializeOnLoad]
    public sealed class MoodyBluesBuildKey : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        static MoodyBluesBuildKey()
        {
            EditorApplication.delayCall += () =>
            {
                if (!BuildPipeline.isBuildingPlayer) Remove();
            };
        }

        public int callbackOrder => int.MinValue;

        public void OnPreprocessBuild(BuildReport report)
        {
            Remove();
            if (!MoodyBluesProjectSettings.TryGetRecordConnection(out _, out _)) return;

            string folder = MoodyBluesProjectSettings.GeneratedFolder;
            AssetDatabase.CreateFolder("Assets", Path.GetFileName(folder));
            AssetDatabase.CreateFolder(folder, "Resources");
            File.WriteAllText(Path.Combine(folder, ".gitignore"), "# Generated for the build and deleted after it. Never commit.\n*\n");

            MoodyBluesProjectSettings settings = ScriptableObject.CreateInstance<MoodyBluesProjectSettings>();
            settings.SetRecordConnectionString(MoodyBluesEnvFile.Read(MoodyBluesEnvFile.RecordKeyName));
            AssetDatabase.CreateAsset(settings, MoodyBluesProjectSettings.AssetPath);
            AssetDatabase.SaveAssets();

            // A build that fails or is cancelled gets no postprocess call, so also clean up once it is over.
            EditorApplication.update += RemoveWhenBuildEnds;
        }

        public void OnPostprocessBuild(BuildReport report) => Remove();

        private static void RemoveWhenBuildEnds()
        {
            if (BuildPipeline.isBuildingPlayer) return;
            EditorApplication.update -= RemoveWhenBuildEnds;
            Remove();
        }

        /// <summary>Deletes the generated folder and its .meta file, if present.</summary>
        public static void Remove()
        {
            string folder = MoodyBluesProjectSettings.GeneratedFolder;
            if (!Directory.Exists(folder) && !File.Exists(folder + ".meta")) return;
            if (!AssetDatabase.DeleteAsset(folder))
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
                if (File.Exists(folder + ".meta")) File.Delete(folder + ".meta");
                AssetDatabase.Refresh();
            }
        }
    }
}
