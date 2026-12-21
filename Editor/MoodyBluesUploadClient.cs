using System;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace MoodyBlues.EditorTools
{
    /// <summary>POST /scenes/check (wire-protocol.md Section 13): does the backend hold an export matching this scene hash?</summary>
    [Serializable]
    public class SceneCheckRequest
    {
        public string sceneId;
        public string sceneHash;
    }

    [Serializable]
    public class SceneCheckResponse
    {
        public bool sceneUploadRequired;
        public string sceneUploadUrl;
    }

    /// <summary>GET /connection (wire-protocol.md Section 13.6): the project a key belongs to and what kind of key it is.</summary>
    [Serializable]
    public class ConnectionResponse
    {
        public string projectName;

        /// <summary>"record" or "upload".</summary>
        public string keyKind;
    }

    public enum ConnectionOutcome
    {
        /// <summary>The server accepted the key.</summary>
        Works = 0,

        /// <summary>The server answered and refused the key (or it is not a MoodyBlues server).</summary>
        Rejected = 1,

        /// <summary>No usable answer: the server is down, offline, or failed.</summary>
        Unreachable = 2,
    }

    /// <summary>What a connection test found. Serializable so the Editor can keep it for the session.</summary>
    [Serializable]
    public sealed class ConnectionTestResult
    {
        public ConnectionOutcome outcome;

        /// <summary>The dashboard project the key belongs to; empty unless it works.</summary>
        public string projectName = "";

        /// <summary>What to fix, in plain words; empty if the key works.</summary>
        public string reason = "";

        public bool Ok => outcome == ConnectionOutcome.Works;

        public static ConnectionTestResult Fail(ConnectionOutcome outcome, string reason) =>
            new ConnectionTestResult { outcome = outcome, reason = reason };
    }

    /// <summary>
    /// The Editor's HTTP calls that use the upload key (wire-protocol.md Section 13): scene check and scene
    /// upload, plus the connection test, which works with either key. Builds never call these; the
    /// running game only does the handshake (see MoodyBluesHttpClient).
    /// </summary>
    public static class MoodyBluesUploadClient
    {
        /// <summary>POSTs /scenes/check with the upload key. Returns null on failure, after logging why.</summary>
        public static Task<SceneCheckResponse> CheckSceneAsync(
            MoodyBluesConnection uploadConnection,
            SceneCheckRequest request,
            DateTime deadlineUtc)
        {
            return MoodyBluesHttpClient.PostJsonWithRetriesAsync<SceneCheckResponse>(
                $"{uploadConnection.BaseUrl}/scenes/check", uploadConnection.Key, JsonUtility.ToJson(request), "scene check", deadlineUtc, null);
        }

        /// <summary>
        /// GET /connection, once, no retries. Never throws. <paramref name="expectedPrefix"/> is the kind the
        /// key should be (record or upload). The result says whether the key works, the project it belongs
        /// to, and otherwise what to fix.
        /// </summary>
        public static async Task<ConnectionTestResult> TestConnectionAsync(
            MoodyBluesConnection connection, string expectedPrefix, int timeoutSeconds = 15)
        {
            string kind = MoodyBluesConnection.KindName(expectedPrefix);
            try
            {
                using UnityWebRequest req = UnityWebRequest.Get($"{connection.BaseUrl}/connection");
                req.timeout = timeoutSeconds;
                MoodyBluesHttpClient.SetKey(req, connection.Key);
                await MoodyBluesHttpClient.SendAsync(req);

                if (req.result == UnityWebRequest.Result.Success)
                {
                    ConnectionResponse body = JsonUtility.FromJson<ConnectionResponse>(req.downloadHandler.text);
                    if (body != null && !string.IsNullOrEmpty(body.keyKind) && body.keyKind != kind)
                    {
                        return ConnectionTestResult.Fail(ConnectionOutcome.Rejected,
                            $"The server says this is the {body.keyKind} key, but the {kind} key is needed here.");
                    }
                    return new ConnectionTestResult { outcome = ConnectionOutcome.Works, projectName = body?.projectName ?? "" };
                }

                if (req.responseCode == 404)
                {
                    return ConnectionTestResult.Fail(ConnectionOutcome.Rejected,
                        $"{connection.DisplayHost} answered, but it is not a MoodyBlues server (or an older version). Check the key.");
                }

                if (req.responseCode > 0)
                {
                    string rejection = MoodyBluesHttpClient.DescribeRejection(req.responseCode, req.downloadHandler.text);
                    bool refused = req.responseCode == 401 || req.responseCode == 403;
                    return ConnectionTestResult.Fail(refused ? ConnectionOutcome.Rejected : ConnectionOutcome.Unreachable,
                        rejection.Length > 0
                            ? $"{connection.DisplayHost} answered with HTTP {req.responseCode}. {rejection}"
                            : $"{connection.DisplayHost} answered with HTTP {req.responseCode}. Try again in a moment.");
                }

                return ConnectionTestResult.Fail(ConnectionOutcome.Unreachable, $"Could not reach {connection.DisplayHost}: {req.error}");
            }
            catch (Exception ex)
            {
                return ConnectionTestResult.Fail(ConnectionOutcome.Unreachable, $"The connection test failed unexpectedly: {ex.Message}");
            }
        }

        /// <summary>
        /// POSTs an exported scene's .glb to the backend's sceneUploadUrl (wire-protocol.md Section 13.3), gzipped
        /// because UnityGLTF has no export-side Draco support (see SceneGltfExporter). The URL came
        /// from the server, so it is checked against the connection first: the upload key is only
        /// ever sent to the connection string's own server. Returns false on failure, after logging why.
        /// </summary>
        public static async Task<bool> UploadSceneAsync(MoodyBluesConnection uploadConnection, string sceneUploadUrl, byte[] glb)
        {
            try
            {
                if (!uploadConnection.TryValidateServerUrl(sceneUploadUrl, webSocket: false, out Uri uploadUri, out string urlError))
                {
                    Debug.LogError($"MoodyBlues: scene upload refused, so the upload key was not sent: {urlError}.");
                    return false;
                }

                using UnityWebRequest req = new UnityWebRequest(uploadUri, UnityWebRequest.kHttpVerbPOST)
                {
                    uploadHandler = new UploadHandlerRaw(Gzip(glb)),
                    downloadHandler = new DownloadHandlerBuffer()
                };
                req.SetRequestHeader("Content-Type", "model/gltf-binary");
                req.SetRequestHeader("Content-Encoding", "gzip");
                MoodyBluesHttpClient.SetKey(req, uploadConnection.Key);

                await MoodyBluesHttpClient.SendAsync(req);

                if (req.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError($"MoodyBlues: scene upload to {uploadConnection.DisplayHost} failed ({req.responseCode}) - " +
                                   $"{req.error} {MoodyBluesHttpClient.DescribeRejection(req.responseCode, req.downloadHandler?.text)}");
                    return false;
                }

                Debug.Log($"MoodyBlues: scene upload complete ({glb.Length} bytes).");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"MoodyBlues: scene upload failed - {ex.Message}");
                return false;
            }
        }

        private static byte[] Gzip(byte[] data)
        {
            using var output = new MemoryStream();
            using (var gzip = new GZipStream(output, System.IO.Compression.CompressionLevel.Optimal, leaveOpen: true))
            {
                gzip.Write(data, 0, data.Length);
            }
            return output.ToArray();
        }
    }
}
