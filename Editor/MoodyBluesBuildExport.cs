using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MoodyBlues.EditorTools
{
    /// <summary>
    /// Before a Player build, for every recorded scene in the build (wire-protocol.md Section 13.3):
    /// - scenes with Export Scene on Build are exported in the Editor and uploaded, with the upload
    ///   key, if the backend lacks that version (the upload finishes after the build returns; in
    ///   batch mode the build waits for it, up to <see cref="BatchUploadLimit"/>);
    /// - scenes with export switched off get a warning.
    ///
    /// Nothing here can fail the build. A failed export, or a missing upload key, only warns, and
    /// anything not uploaded stays in Library/MoodyBlues/Exports for MoodyBlues > Upload Pending
    /// Exports. The build itself carries only the record key.
    ///
    /// A pre-build step rather than a per-scene build callback: Unity skips per-scene callbacks for
    /// scenes it has cached from an earlier build.
    /// </summary>
    public sealed class MoodyBluesBuildExport : IPreprocessBuildWithReport
    {
        /// <summary>The longest a batch mode build waits for its scene uploads.</summary>
        private static readonly TimeSpan BatchUploadLimit = TimeSpan.FromMinutes(10);

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            try
            {
                Run(report.summary.platform);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"MoodyBlues: build-time scene export failed - {ex}. Export later from the MoodyBlues menu.");
            }
        }

        internal static void WarnIfCannotRecord(BuildTarget target)
        {
            if (target == BuildTarget.WebGL)
            {
                Debug.LogWarning("MoodyBlues: WebGL builds cannot record, so this build records nothing.");
            }
        }

        private static void Run(BuildTarget target)
        {
            List<string> scenes = MoodyBluesSceneExport.FindRecorderScenesInBuild();
            if (scenes.Count == 0) return;
            WarnIfCannotRecord(target);

            if (!MoodyBluesProjectSettings.TryGetRecordConnection(out _, out string connectionError))
            {
                Debug.LogWarning($"MoodyBlues: {connectionError} This build has no record key, so it will not record.");
            }

            var toExport = new List<string>();
            foreach (string path in scenes)
            {
                MoodyBluesClientConfig config = MoodyBluesSceneExport.PeekSettings(path);

                if (!config.ExportSceneOnBuild)
                {
                    Debug.LogWarning(
                        $"MoodyBlues: '{path}' has Export Scene on Build switched off. Its recordings wait on the backend until " +
                        "you export it with MoodyBlues > Export This Scene.");
                }
                else
                {
                    toExport.Add(path);
                }
            }

            if (toExport.Count == 0) return;

            bool canUpload = MoodyBluesUploadKey.TryGetConnection(out MoodyBluesConnection upload, out string uploadError);
            if (!canUpload)
            {
                // Exports are still made and saved; Upload Pending Exports sends them once the key is set.
                Debug.LogWarning(
                    $"MoodyBlues: the scene(s) in this build cannot be uploaded. {uploadError} " +
                    "The exports are kept; once the key is set, use MoodyBlues > Upload Pending Exports. " +
                    "Until the server has the scene, recordings from this build wait and cannot be replayed.");
            }

            var exported = new List<MoodyBluesSceneExport.SavedExport>();
            MoodyBluesSceneExport.WithEachSceneOpen(toExport, scene =>
            {
                MoodyBluesSceneExport.SavedExport saved = MoodyBluesSceneExport.ExportOpenScene(scene);
                if (saved != null) exported.Add(saved);
            }, "Build-time scene export");

            if (exported.Count == 0 || !canUpload) return;
            if (Application.isBatchMode) MoodyBluesSceneExport.UploadAndWait(exported, upload, BatchUploadLimit);
            else MoodyBluesSceneExport.UploadInBackground(exported);
        }
    }
}
