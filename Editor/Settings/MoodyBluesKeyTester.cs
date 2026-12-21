using System.Threading.Tasks;
using UnityEditor;

namespace MoodyBlues.EditorTools
{
    /// <summary>
    /// Tests a key against its server and remembers the answer for the Editor session, per key value, so that
    /// reopening the settings page does not call the server again. Only a hash of the key is used as the
    /// remembered name; the key itself is never stored here. A server that could not be reached is not
    /// remembered, so the next look asks again.
    /// </summary>
    public static class MoodyBluesKeyTester
    {
        private const string CachePrefix = "MoodyBlues.KeyTest.";

        public static bool TryGetCached(string connectionText, out ConnectionTestResult result)
        {
            result = null;
            string json = SessionState.GetString(CacheName(connectionText), "");
            if (json.Length == 0) return false;
            result = UnityEngine.JsonUtility.FromJson<ConnectionTestResult>(json);
            return result != null;
        }

        /// <summary>Tests the key (a network call, not on the main thread's time) and remembers a definite answer.</summary>
        public static async Task<ConnectionTestResult> TestAsync(MoodyBluesConnection connection, string expectedPrefix, string connectionText)
        {
            ConnectionTestResult result = await MoodyBluesUploadClient.TestConnectionAsync(connection, expectedPrefix);
            if (result.outcome != ConnectionOutcome.Unreachable)
            {
                SessionState.SetString(CacheName(connectionText), UnityEngine.JsonUtility.ToJson(result));
            }
            return result;
        }

        /// <summary>One sentence for the log and the Test Connection dialog.</summary>
        public static string Describe(ConnectionTestResult result, MoodyBluesConnection connection, string expectedPrefix)
        {
            string kind = MoodyBluesConnection.KindName(expectedPrefix);
            return result.Ok
                ? $"The {kind} key works: project \"{result.projectName}\" on {connection.DisplayHost}."
                : result.reason;
        }

        private static string CacheName(string connectionText) => CachePrefix + SceneHasher.HashText(connectionText.Trim());
    }
}
