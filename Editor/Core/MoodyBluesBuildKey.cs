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
    /// A build that cannot record gets no key: a WebGL build, or one where no scene has a recorder with
    /// recording switched on (see <see cref="MoodyBluesRecorderScenes.AnyRecords"/>).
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

        /// <summary>The scenes of the build being made, noted by <see cref="MoodyBluesBuildScenes"/>.</summary>
        internal static string[] BuildScenes;

        public int callbackOrder => int.MinValue;

        public void OnPreprocessBuild(BuildReport report)
        {
            Remove();
            if (report != null && report.summary.platform == BuildTarget.WebGL) return;
            if (!MoodyBluesProjectSettings.TryGetRecordConnection(out _, out _)) return;

            string[] scenes = BuildScenes;
            BuildScenes = null;
            // An empty list builds the open scene, so there is nothing to go by: include the key.
            if (scenes != null && scenes.Length > 0 && !MoodyBluesRecorderScenes.AnyRecords(scenes))
            {
                Debug.Log(
                    "MoodyBlues: no scene in this build has a recorder with recording switched on, so the record key " +
                    "is left out. A recorder that only arrives at run time (added from code, an AssetBundle or " +
                    "Addressables) needs a recorder in a scene of the build list.");
                return;
            }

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

    /// <summary>Notes which scenes a build is made of; the pre-build callbacks are not told.</summary>
    internal sealed class MoodyBluesBuildScenes : BuildPlayerProcessor
    {
        public override void PrepareForBuild(BuildPlayerContext context) =>
            MoodyBluesBuildKey.BuildScenes = context.BuildPlayerOptions.scenes;
    }
}
