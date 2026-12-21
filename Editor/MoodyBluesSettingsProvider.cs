using UnityEditor;
using UnityEngine;

namespace MoodyBlues.EditorTools
{
    /// <summary>
    /// Project Settings > MoodyBlues (also MoodyBlues > Settings...). A UI Toolkit page (see
    /// <see cref="MoodyBluesSettingsPage"/>) with the project's two keys, the active scene's state and the MoodyBlues tools.
    ///
    /// Both keys are saved in the project's .env file (<see cref="MoodyBluesEnvFile"/>), unless the matching
    /// environment variable is set, which takes precedence.
    /// - The record connection string (<c>mbr_</c>) is included in builds by a generated asset (see MoodyBluesBuildKey).
    /// - The upload connection string (<c>mbu_</c>) never ships in a build.
    /// </summary>
    public static class MoodyBluesSettingsProvider
    {
        public const string SettingsPath = "Project/MoodyBlues";

        public static void Open() => SettingsService.OpenProjectSettings(SettingsPath);

        [SettingsProvider]
        public static SettingsProvider Create()
        {
            return new SettingsProvider(SettingsPath, SettingsScope.Project)
            {
                label = "MoodyBlues",
                activateHandler = (_, root) => MoodyBluesSettingsPage.Activate(root),
                deactivateHandler = MoodyBluesSettingsPage.Deactivate,
                keywords = new[] { "MoodyBlues", "connection", "record", "upload", "key", "server", "recording", "export" },
            };
        }

        /// <summary>MoodyBlues > Test Connection: tests both keys and reports in a dialog.</summary>
        public static void TestConnectionAndReport() => RunTests();

        /// <summary>Tests the record key and the upload key (whichever are set), one after the other, and shows the answers.</summary>
        private static async void RunTests()
        {
            string record = await TestOne(
                MoodyBluesProjectSettings.TryGetRecordConnection(out MoodyBluesConnection recordConnection, out string recordError),
                recordConnection, recordError, MoodyBluesConnection.RecordKeyPrefix, MoodyBluesEnvFile.Read(MoodyBluesEnvFile.RecordKeyName));
            string upload = await TestOne(
                MoodyBluesUploadKey.TryGetConnection(out MoodyBluesConnection uploadConnection, out string uploadError),
                uploadConnection, uploadError, MoodyBluesConnection.UploadKeyPrefix, MoodyBluesUploadKey.Read());

            EditorUtility.DisplayDialog("MoodyBlues", $"Record key: {record}\n\nUpload key: {upload}", "OK");
            MoodyBluesSettingsPage.RefreshOpenPage();
        }

        private static async System.Threading.Tasks.Task<string> TestOne(
            bool configured, MoodyBluesConnection connection, string notConfiguredError, string prefix, string connectionText)
        {
            string label = MoodyBluesConnection.KindName(prefix) + " key";
            if (!configured)
            {
                Debug.LogWarning($"MoodyBlues: {label} test failed. {notConfiguredError}");
                return notConfiguredError;
            }

            ConnectionTestResult result = await MoodyBluesKeyTester.TestAsync(connection, prefix, connectionText);
            string message = MoodyBluesKeyTester.Describe(result, connection, prefix);
            if (result.Ok) Debug.Log($"MoodyBlues: {label}: {message}");
            else Debug.LogWarning($"MoodyBlues: {label} test failed. {message}");
            return message;
        }
    }
}
